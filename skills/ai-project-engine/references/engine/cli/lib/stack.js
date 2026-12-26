'use strict';
// stack.js — 技术栈管理（/stack 命令族的确定性部分，D-SM-9/D-SM-10）：
//   list      项目本地栈 + 本地用户栈库 + 旧引擎根（legacy）合并视图（--root 只提供可选项目上下文）
//   search    搜技术栈广场（独立栈仓 index）
//   install   从栈仓下载到本地栈库（幂等/不降级/min_engine）
//   update    更新已装官方/社区栈（指定或全部；local/legacy 跳过）
//   remove    本地栈库真删（关联校验拒绝；需 --yes；别名 delete/uninstall；forget 为弃用别名）
//   scaffold  本地栈库生成槽位化骨架（复用 gui/lib/stack-scaffold；E-STK-1）
//   adopt     项目内栈迁入本地栈库（move：原件归档 .archived/；库内同名 E-STK-6）
// 错误码（E-STK-1~15）：engine/design/engine-stack-market/00-decisions.md §2.3。

const fs = require('node:fs');
const path = require('node:path');
const core = require('./core');
const store = require('./stack-store');
const market = require('./stack-market');
const yaml = require('./yaml');
const { t } = require('./i18n');

const EXCLUDE_DIRS = new Set(['node_modules', '.git', '.mimosa', 'dist', 'target']);

function stackErr(code, message, extra) {
  return Object.assign(new Error(message), { code }, extra || {});
}

const version = () => require('../package.json').version;
const nowIso = () => new Date().toISOString();
const ts = () => nowIso().replace(/[:.]/g, '-');

// ---------- 市场错误 → CLI 短句 ----------

function mapMarketErr(e, name, opts) {
  if (!e || !e.reason) return e;
  const n = name || '';
  switch (e.reason) {
    case 'notFound': return stackErr('E-STK-10', t('cli.stack.notInMarket', { n1: n }), { cause: e });
    case 'versionNotFound':
      return stackErr('E-STK-10', t('cli.stack.versionNotFound', { n1: n, n2: e.currentVersion, n3: e.requestedVersion }), { cause: e });
    case 'localNameTaken': return stackErr('E-STK-6', t('cli.stack.installNameTaken', { n1: n }), { cause: e });
    case 'minEngine':
      return stackErr('E-STK-14', t('cli.stack.minEngine', { n1: n, n2: e.minEngine, n3: e.currentVersion }), {
        minEngine: e.minEngine, currentVersion: e.currentVersion, cause: e,
      });
    case 'localNotManaged': return stackErr('E-STK-4', t('cli.stack.notManaged', { n1: n }), { cause: e });
    case 'legacy': return stackErr('E-STK-4', t('cli.stack.legacyReadOnly'), { cause: e });
    case 'notInstalled':
      return stackErr('E-STK-7', opts && opts.forget ? t('cli.stack.forgetMissing', { n1: n }) : t('cli.stack.notInstalled', { n1: n }), { cause: e });
    case 'badName': return stackErr('E-STK-4', t('cli.stack.badNamePattern', { n1: n }), { cause: e });
    case 'indexFetch':
    case 'download':
      return stackErr('E-STK-11', t('cli.stack.downloadFailed', { n1: n || 'index.json' }), { cause: e });
    case 'indexBad':
    case 'badPayload':
      return stackErr('E-STK-12', t('cli.stack.badPayload', { n1: n || 'index.json' }), { cause: e });
    default:
      return e;
  }
}

// ---------- 项目上下文（--root 可选；无效只产生 warnings，不报 RootError） ----------

function projectContext(rootArg) {
  if (rootArg === undefined || rootArg === null || rootArg === '') {
    return { root: null, act: null, manifests: null, warnings: [] };
  }
  try {
    const root = core.validateRoot(rootArg);
    const act = core.readActivation(root);
    const manifests = core.readManifests(root);
    return { root, act, manifests, warnings: [] };
  } catch (e) {
    if (e instanceof core.RootError) {
      return {
        root: null, act: null, manifests: null,
        warnings: [{ code: 'E-STK-CTX', message: t('cli.stack.rootIgnored', { n1: rootArg }) }],
      };
    }
    throw e;
  }
}

// ---------- 关联校验（CLI 与 API 共用） ----------

function normalizeRelPath(p) {
  return String(p === undefined || p === null ? '' : p).replace(/\\/g, '/');
}

// 单个项目对某栈的引用口径（D-SM-9.3）：
// 项目本地同名栈 → localShadow（不算阻止项）；不可读 → unreadable；否则 why = active|depends|mounts
function projectReferences(coreMod, projectRoot, name) {
  const out = { why: null, localShadow: false, unreadable: false, error: null };
  const localManifest = path.join(projectRoot, 'profiles', name, 'profile.yaml');
  if (fs.existsSync(localManifest)) {
    out.localShadow = true;
    return out;
  }
  let rootAbs;
  try {
    rootAbs = coreMod.validateRoot(projectRoot);
  } catch (e) {
    out.unreadable = true;
    out.error = e.message;
    return out;
  }
  let act;
  try {
    act = coreMod.readActivation(rootAbs);
  } catch (e) {
    out.unreadable = true;
    out.error = e.message;
    return out;
  }
  if (act.mounts.error || act.settings.error) {
    out.unreadable = true;
    out.error = act.mounts.error || act.settings.error;
    return out;
  }
  if ((act.settingsStacks || []).includes(name) || (act.mountsStacks || []).includes(name)) {
    out.why = 'active';
    return out;
  }
  if (act.settingsActive) {
    let manifests;
    try {
      manifests = coreMod.readManifests(rootAbs);
    } catch (e) {
      out.unreadable = true;
      out.error = e.message;
      return out;
    }
    const m = manifests.get(act.settingsActive);
    const deps = m && m.ok && m.manifest && m.manifest.profile ? m.manifest.profile.depends : null;
    if (Array.isArray(deps) && deps.includes(name)) {
      out.why = 'depends';
      return out;
    }
  }
  const records = act.mounts.exists && act.mounts.data && Array.isArray(act.mounts.data.mounts)
    ? act.mounts.data.mounts : [];
  const prefix = `profiles/${name}/`;
  for (const r of records) {
    if (!r || !r.src) continue;
    if (normalizeRelPath(r.src).startsWith(prefix)) {
      out.why = 'mounts';
      return out;
    }
  }
  return out;
}

function registryEntries() {
  let registry = null;
  try { registry = require('../../gui/lib/registry.js'); } catch { registry = null; }
  const out = [];
  if (registry) {
    try {
      for (const p of registry.list()) out.push({ id: p.id, root: p.root, note: p.note || '' });
    } catch { /* 注册表不可读按空 */ }
  }
  return out;
}

// 关联项目列表 + 警告（local-shadow / unreadable）；注册表延迟 require，避免 require 顺序错位
function findAssociations(name, opts) {
  const o = opts || {};
  const coreMod = o.core || core;
  const projects = [];
  const warnings = [];
  const seen = new Set();
  const entries = [];
  for (const p of registryEntries()) {
    const key = path.resolve(p.root).toLowerCase();
    if (seen.has(key)) continue;
    seen.add(key);
    entries.push(p);
  }
  if (o.root !== undefined && o.root !== null && o.root !== '') {
    let rootAbs = null;
    try { rootAbs = coreMod.validateRoot(o.root); } catch { rootAbs = null; }
    if (rootAbs) {
      const key = path.resolve(rootAbs).toLowerCase();
      if (!seen.has(key)) {
        let id = null;
        try { id = require('../../gui/lib/registry.js').idForRoot(rootAbs); } catch { id = null; }
        entries.push({ id, root: rootAbs, note: '' });
      }
    }
  }
  for (const p of entries) {
    const ref = projectReferences(coreMod, p.root, name);
    if (ref.localShadow) {
      warnings.push({ id: p.id, root: p.root, note: p.note, why: 'local-shadow' });
      continue;
    }
    if (ref.unreadable) {
      warnings.push({ id: p.id, root: p.root, note: p.note, why: 'unreadable', error: ref.error || null });
      continue;
    }
    if (ref.why) projects.push({ id: p.id, root: p.root, note: p.note, why: ref.why });
  }
  return { projects, warnings };
}

// 展示用 usedBy（含 local-shadow，不区分阻止）
function usedByFor(coreMod, name, opts) {
  const o = opts || {};
  const out = [];
  const seen = new Set();
  const entries = [];
  for (const p of registryEntries()) {
    const key = path.resolve(p.root).toLowerCase();
    if (seen.has(key)) continue;
    seen.add(key);
    entries.push(p);
  }
  if (o.root !== undefined && o.root !== null && o.root !== '') {
    let rootAbs = null;
    try { rootAbs = coreMod.validateRoot(o.root); } catch { rootAbs = null; }
    if (rootAbs) {
      const key = path.resolve(rootAbs).toLowerCase();
      if (!seen.has(key)) {
        let id = null;
        try { id = require('../../gui/lib/registry.js').idForRoot(rootAbs); } catch { id = null; }
        entries.push({ id, root: rootAbs, note: '' });
      }
    }
  }
  for (const p of entries) {
    const ref = projectReferences(coreMod, p.root, name);
    if (ref.localShadow || ref.why) out.push({ id: p.id, root: p.root, note: p.note });
  }
  return out;
}

// ---------- list ----------

function readLegacyStacks(engineRoot) {
  const out = new Map();
  if (!engineRoot) return out;
  let entries = [];
  try { entries = fs.readdirSync(path.join(engineRoot, 'profiles'), { withFileTypes: true }); } catch { return out; }
  for (const ent of entries) {
    if (!ent.isDirectory()) continue;
    try {
      const p = path.join(engineRoot, 'profiles', ent.name, 'profile.yaml');
      if (!fs.existsSync(p)) continue;
      const manifest = yaml.parse(fs.readFileSync(p, 'utf8'));
      const prof = manifest && manifest.profile;
      if (!prof || prof.type !== 'techstack') continue;
      out.set(ent.name, {
        name: ent.name,
        title: prof.title || ent.name,
        author: prof.author || null,
        version: prof.version || null,
        layers: manifest.stack && Array.isArray(manifest.stack.layers) ? manifest.stack.layers : [],
        source: 'legacy',
        location: 'legacy',
        ok: true,
      });
    } catch { /* 坏清单跳过 */ }
  }
  return out;
}

function stackList(opts) {
  const o = typeof opts === 'string' ? { root: opts } : (opts || {});
  const ctx = projectContext(o.root);
  const warnings = [...ctx.warnings];
  const chosen = new Map();

  // 1) 项目本地栈（仅 --root 项目上下文）
  if (ctx.root && ctx.manifests) {
    for (const [name, m] of ctx.manifests) {
      if ((m.location || 'project') !== 'project') continue;
      const prof = m.ok && m.manifest && m.manifest.profile ? m.manifest.profile : {};
      if (prof.type !== 'techstack') continue;
      chosen.set(name, {
        name,
        title: prof.title || name,
        author: prof.author || null,
        version: prof.version || null,
        layers: m.ok && m.manifest && m.manifest.stack && Array.isArray(m.manifest.stack.layers) ? m.manifest.stack.layers : [],
        source: 'local',
        location: 'project',
        ok: m.ok,
        ...(m.ok ? {} : { error: m.error }),
      });
    }
  }

  // 2) 本地用户栈库
  const lib = store.scanLibrary();
  if (lib.metaError) warnings.push({ code: 'E-STK-8', message: lib.metaError });
  for (const ent of lib.entries) {
    if (chosen.has(ent.name)) continue;
    const prof = ent.ok && ent.manifest && ent.manifest.profile ? ent.manifest.profile : {};
    if (ent.ok && prof.type !== 'techstack') continue;
    chosen.set(ent.name, {
      name: ent.name,
      title: prof.title || ent.name,
      author: prof.author || null,
      version: prof.version || ent.version || null,
      layers: ent.ok && ent.manifest && ent.manifest.stack && Array.isArray(ent.manifest.stack.layers) ? ent.manifest.stack.layers : [],
      source: ent.source,
      location: 'library',
      ok: ent.ok,
      ...(ent.ok ? {} : { error: ent.error }),
    });
  }

  // 3) 旧引擎根（legacy 只读回退）
  const er = core.engineSelfRoot();
  for (const [name, s] of readLegacyStacks(er)) {
    if (!chosen.has(name)) chosen.set(name, s);
  }

  const activeDepends = (() => {
    if (!ctx.act || !ctx.act.settingsActive || !ctx.manifests) return [];
    const m = ctx.manifests.get(ctx.act.settingsActive);
    return m && m.ok && m.manifest && m.manifest.profile && Array.isArray(m.manifest.profile.depends)
      ? m.manifest.profile.depends : [];
  })();

  const stacks = [...chosen.values()]
    .sort((a, b) => (a.name < b.name ? -1 : a.name > b.name ? 1 : 0))
    .map((s) => {
      let inChain = null;
      if (ctx.act) {
        if ((ctx.act.settingsStacks || []).includes(s.name)) inChain = t('cli.stack.usedByDirect');
        else if (activeDepends.includes(s.name)) inChain = t('cli.stack.usedByDepends', { n1: ctx.act.settingsActive });
      }
      return { ...s, inChain, usedByProjects: usedByFor(core, s.name, { root: ctx.root || null }) };
    });

  return {
    tool: 'engine-cli',
    command: 'stack list',
    version: version(),
    root: ctx.root,
    ts: nowIso(),
    activation: ctx.act
      ? { active: ctx.act.settingsActive || null, stacks: ctx.act.settingsStacks || [] }
      : { active: null, stacks: [] },
    warnings,
    metaError: lib.metaError || null,
    engineRoot: er,
    stacks,
  };
}

// ---------- search ----------

async function stackSearch(opts) {
  const o = typeof opts === 'string' ? { query: opts } : (opts || {});
  const query = typeof o.query === 'string' ? o.query.trim().toLowerCase() : '';
  const engineVer = market.currentEngineVersion(o.core || core);
  let idx;
  try {
    idx = await market.getIndex({ useCache: !!o.useCache });
  } catch (e) {
    throw mapMarketErr(e, 'index.json', {});
  }
  const lib = store.scanLibrary();
  const byName = new Map();
  for (const ent of lib.entries) byName.set(ent.name, ent);
  const match = (v) => String(v === undefined || v === null ? '' : v).toLowerCase().includes(query);
  const stacks = idx.index.stacks
    .filter((s) => {
      if (!query) return true;
      return match(s.name) || match(s.title) || match(s.description) || match(s.author)
        || (Array.isArray(s.layers) && s.layers.some(match));
    })
    .map((s) => {
      const inst = byName.get(s.name) || null;
      const installed = !!inst;
      const instMeta = inst && inst.meta ? inst.meta : null;
      const instVersion = inst
        ? ((instMeta && instMeta.version) || (inst.ok && inst.manifest && inst.manifest.profile && inst.manifest.profile.version) || null)
        : null;
      const instSource = inst ? inst.source : null;
      const verdict = market.minEngineVerdict(s.minEngine, engineVer);
      return {
        name: s.name,
        title: s.title,
        description: s.description,
        author: s.author,
        maintainers: Array.isArray(s.maintainers) ? s.maintainers : [],
        version: s.version,
        tier: s.tier,
        minEngine: s.minEngine || null,
        minEngineVerdict: verdict,
        layers: s.layers || [],
        requiresEnv: s.requiresEnv || [],
        installed,
        installedVersion: instVersion,
        updateAvailable: installed && instSource !== 'local' && market.compareVersion(s.version, instVersion) > 0,
        compatible: verdict !== 'incompatible',
        ...(verdict === 'unknown' ? { minEngineWarning: true } : {}),
      };
    });
  return {
    tool: 'engine-cli',
    command: 'stack search',
    version: version(),
    ts: nowIso(),
    query: o.query || '',
    engineVersion: engineVer,
    base: idx.base,
    repo: market.STACK_REPO,
    warnings: [],
    stacks,
  };
}

// ---------- install / update ----------

function attachRecovery(out, r) {
  if (r && r.recovery && (r.recovery.actions.length || r.recovery.warnings.length || r.recovery.cleaned.length)) {
    out.recovery = r.recovery;
  }
  return out;
}

async function stackInstall(opts) {
  const o = opts || {};
  try {
    const r = await market.installFromMarket({
      core: o.core || core,
      name: o.name,
      stackVersion: o.stackVersion,
      useCache: !!o.useCache,
      root: o.root,
    });
    const out = {
      tool: 'engine-cli',
      command: 'stack install',
      version: version(),
      ts: nowIso(),
      status: r.status,
      name: r.name,
      version: r.version,
      source: r.source,
      location: r.location || 'library',
      dir: r.dir,
      warnings: r.warnings || [],
    };
    if (r.from) out.from = r.from;
    if (r.status === 'updated') {
      const assoc = findAssociations(r.name, { root: o.root });
      if (assoc.projects.length) out.usedBy = assoc.projects;
    }
    return attachRecovery(out, r);
  } catch (e) {
    throw mapMarketErr(e, o.name, {});
  }
}

async function stackUpdate(opts) {
  const o = opts || {};
  const name = o.name || null;
  try {
    const r = await market.updateFromMarket({
      core: o.core || core,
      name,
      useCache: !!o.useCache,
      root: o.root,
    });
    const out = {
      tool: 'engine-cli',
      command: 'stack update',
      version: version(),
      ts: nowIso(),
      status: r.status,
      warnings: r.warnings || [],
    };
    if (name) {
      out.name = r.name || name;
      out.version = r.version;
      out.from = r.from;
      out.to = r.to;
      out.source = r.source;
      out.location = r.location || 'library';
      out.dir = r.dir;
      if (r.status === 'updated') {
        const assoc = findAssociations(name, { root: o.root });
        if (assoc.projects.length) out.usedBy = assoc.projects;
      }
    } else {
      out.results = Array.isArray(r.results) ? r.results : [];
    }
    return attachRecovery(out, r);
  } catch (e) {
    throw mapMarketErr(e, name || '', {});
  }
}

// ---------- remove / forget ----------

function locateRemovable(name) {
  const libRoot = store.libraryRoot();
  const libDir = path.join(libRoot, name);
  let libExists = false;
  try { libExists = fs.statSync(path.join(libDir, 'profile.yaml')).isFile(); } catch { libExists = false; }
  if (libExists) {
    const inst = store.readInstalledTolerant(libRoot);
    const meta = inst.data.stacks[name] || null;
    const source = meta && ['official', 'community', 'local'].includes(meta.source) ? meta.source : 'local';
    return { kind: 'library', root: libRoot, dir: libDir, source, meta };
  }
  const er = core.engineSelfRoot();
  if (er) {
    const legDir = path.join(er, 'profiles', name);
    try {
      if (fs.statSync(path.join(legDir, 'profile.yaml')).isFile()) {
        return { kind: 'legacy', root: er, dir: legDir, source: 'legacy', meta: null };
      }
    } catch { /* not legacy */ }
  }
  return { kind: null, root: libRoot, dir: null, source: null, meta: null };
}

function stackRemove(opts) {
  const o = opts || {};
  const name = o.name;
  const forget = !!o.forget;
  const cmd = forget ? 'stack forget' : 'stack remove';
  if (typeof name !== 'string' || !store.STACK_NAME_RE.test(name)) {
    throw stackErr('E-STK-4', t('cli.stack.badNamePattern', { n1: name }));
  }
  const ctx = projectContext(o.root);
  const loc = locateRemovable(name);
  if (loc.kind === 'legacy') throw stackErr('E-STK-4', t('cli.stack.legacyReadOnly'));
  if (loc.kind === null) {
    throw stackErr('E-STK-7', forget ? t('cli.stack.forgetMissing', { n1: name }) : t('cli.stack.notInstalled', { n1: name }));
  }
  // 元数据损坏/不可写：写操作先暴露 E-STK-8
  store.readInstalledStrict(loc.root);
  if (!o.yes) {
    const msg = loc.source === 'local'
      ? t('cli.stack.confirmRemoveLocal', { n1: name })
      : t('cli.stack.confirmRemoveRepo', { n1: name });
    throw stackErr('E-STK-15', msg);
  }
  const assoc = findAssociations(name, { root: ctx.root || null });
  const warnings = [...assoc.warnings];
  for (const w of ctx.warnings) {
    warnings.push({ id: null, root: o.root, note: '', why: 'unreadable', code: w.code, message: w.message });
  }
  if (assoc.projects.length) {
    const refused = {
      tool: 'engine-cli',
      command: cmd,
      version: version(),
      ts: nowIso(),
      status: 'refused',
      code: 'E-STK-13',
      error: t('cli.stack.removeInUse', {
        n1: assoc.projects.length,
        n2: assoc.projects.map((p) => p.root || p.id).join(', '),
      }),
      stack: name,
      projects: assoc.projects,
      warnings,
    };
    if (forget) {
      refused.deprecated = true;
      refused.deprecatedNote = t('cli.stack.forgetDeprecated');
    }
    return refused;
  }
  let recovery = null;
  store.withLibraryLock((root, rec) => {
    recovery = rec;
    if (!fs.existsSync(path.join(root, name, 'profile.yaml'))) {
      throw stackErr('E-STK-7', forget ? t('cli.stack.forgetMissing', { n1: name }) : t('cli.stack.notInstalled', { n1: name }));
    }
    return store.removeInstalledFromDisk(root, name);
  }, { root: loc.root });
  const out = {
    tool: 'engine-cli',
    command: cmd,
    version: version(),
    ts: nowIso(),
    status: 'removed',
    name,
    source: loc.source,
    reinstallable: loc.source !== 'local',
    warnings,
  };
  if (forget) {
    out.deprecated = true;
    out.deprecatedNote = t('cli.stack.forgetDeprecated');
  }
  return attachRecovery(out, { recovery });
}

function stackForget(opts) {
  return stackRemove({ ...(opts || {}), forget: true });
}

// ---------- scaffold ----------

function stackScaffold(opts) {
  const o = opts || {};
  const { normalizeRequest, scaffoldStack, gitUserName } = require('../../gui/lib/stack-scaffold.js');
  const req2 = normalizeRequest({
    name: o.name,
    title: o.title,
    layers: o.layers,
    requiresEnv: o.requiresEnv,
    author: o.author !== undefined ? o.author : gitUserName(),
  });
  let sc = null;
  const root = store.withLibraryLock((libRoot) => {
    const data = store.readInstalledStrict(libRoot);
    sc = scaffoldStack(libRoot, req2);
    try {
      const now = nowIso();
      data.stacks[req2.name] = {
        source: 'local',
        repo: null,
        version: '0.1.0',
        installedAt: now,
        updatedAt: now,
        files: store.computeFiles(sc.dir),
      };
      store.writeInstalledRaw(libRoot, data);
    } catch (e) {
      try { fs.rmSync(sc.dir, { recursive: true, force: true }); } catch { /* ignore */ }
      throw e;
    }
    return libRoot;
  });
  const check = core.checkProfile(root, req2.name, { library: true });
  return {
    tool: 'engine-cli',
    command: 'stack scaffold',
    version: version(),
    ts: nowIso(),
    status: 'scaffolded',
    name: req2.name,
    title: req2.title,
    layers: req2.layers,
    requiresEnv: req2.requiresEnv,
    author: req2.author || null,
    version: '0.1.0',
    source: 'local',
    location: 'library',
    dir: sc.dir,
    files: sc.files,
    check: { summary: check.summary, verdict: check.verdict },
    next: t('cli.stack.scaffoldNext'),
  };
}

// ---------- adopt ----------

function copyDirDeep(srcAbs, dstAbs) {
  fs.mkdirSync(dstAbs, { recursive: true });
  for (const ent of fs.readdirSync(srcAbs, { withFileTypes: true })) {
    if (EXCLUDE_DIRS.has(ent.name)) continue;
    const s = path.join(srcAbs, ent.name);
    const d = path.join(dstAbs, ent.name);
    if (ent.isDirectory()) copyDirDeep(s, d);
    else if (ent.isFile()) fs.copyFileSync(s, d);
  }
}

function archiveDir(srcAbs, dstAbs) {
  fs.mkdirSync(path.dirname(dstAbs), { recursive: true });
  try {
    fs.renameSync(srcAbs, dstAbs);
  } catch {
    copyDirDeep(srcAbs, dstAbs);
    fs.rmSync(srcAbs, { recursive: true, force: true });
  }
}

function chainUses(root, name) {
  const act = core.readActivation(root);
  if (act.settingsStacks.includes(name)) return t('cli.stack.usedByDirect');
  if (act.settingsActive) {
    const m = core.readManifests(root).get(act.settingsActive);
    const depends = m && m.ok && m.manifest.profile && m.manifest.profile.depends || [];
    if (depends.includes(name)) return t('cli.stack.usedByDepends', { n1: act.settingsActive });
  }
  return null;
}

function stackAdopt(opts) {
  const o = opts || {};
  const name = o.name;
  const root = core.validateRoot(o.root); // 必须合法项目根（RootError → exit 3）
  if (typeof name !== 'string' || !/^[a-z][a-z0-9-]{1,31}$/.test(name)) {
    throw stackErr('E-STK-4', t('cli.stack.badNamePattern', { n1: name }));
  }
  const localDir = path.join(root, 'profiles', name);
  if (!fs.existsSync(path.join(localDir, 'profile.yaml'))) {
    throw stackErr('E-STK-4', t('cli.stack.adoptMissing', { n1: name }));
  }
  const m = core.readManifests(root).get(name);
  const type = m && m.ok && m.manifest && m.manifest.profile && m.manifest.profile.type;
  if (type !== 'techstack') {
    throw stackErr('E-STK-4', t('cli.stack.adoptWrongType', { n1: name, n2: type || t('cli.stack.unknownType') }));
  }
  const usedBy = chainUses(root, name);
  if (usedBy) {
    return {
      tool: 'engine-cli', command: 'stack adopt', version: version(), root, ts: nowIso(),
      status: 'refused',
      reason: t('cli.stack.adoptInUse', { n1: usedBy, n2: name }),
    };
  }
  const libRoot0 = store.libraryRoot();
  if (fs.existsSync(path.join(libRoot0, name))) {
    throw stackErr('E-STK-6', t('cli.stack.adoptNameTaken', { n1: name }));
  }
  let libDir = null;
  let archivedTo = null;
  let recovery = null;
  store.withLibraryLock((libRoot, rec) => {
    recovery = rec;
    const data = store.readInstalledStrict(libRoot);
    if (fs.existsSync(path.join(libRoot, name)) || data.stacks[name]) {
      throw stackErr('E-STK-6', t('cli.stack.adoptNameTaken', { n1: name }));
    }
    libDir = path.join(libRoot, name);
    copyDirDeep(localDir, libDir);
    const now = nowIso();
    data.stacks[name] = {
      source: 'local',
      repo: null,
      version: (m.manifest.profile && m.manifest.profile.version) || '0.1.0',
      installedAt: now,
      updatedAt: now,
      files: store.computeFiles(libDir),
    };
    store.writeInstalledRaw(libRoot, data);
    archivedTo = path.join(root, '.archived', 'profiles', `${name}-${ts()}`);
    try {
      archiveDir(localDir, archivedTo);
    } catch (e) {
      try { fs.rmSync(libDir, { recursive: true, force: true }); } catch { /* ignore */ }
      delete data.stacks[name];
      try { store.writeInstalledRaw(libRoot, data); } catch { /* ignore */ }
      throw e;
    }
    return libRoot;
  }, { root: libRoot0 });
  const check = core.checkProfile(store.libraryRoot(), name, { library: true });
  const out = {
    tool: 'engine-cli',
    command: 'stack adopt',
    version: version(),
    root,
    ts: nowIso(),
    status: 'adopted',
    name,
    movedTo: libDir,
    archivedTo,
    check: { summary: check.summary, verdict: check.verdict },
    next: t('cli.stack.adoptDoneNote'),
  };
  return attachRecovery(out, { recovery });
}

module.exports = {
  stackList,
  stackSearch,
  stackInstall,
  stackUpdate,
  stackRemove,
  stackForget,
  stackScaffold,
  stackAdopt,
  findAssociations,
  projectReferences,
  usedByFor,
};
