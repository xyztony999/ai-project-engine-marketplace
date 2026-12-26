'use strict';
// core.js — 引擎 profile 管理核心库（UI 无关，CLI 与未来 GUI 的唯一逻辑层）。
// 事实源：
//   .claude/.profile-mounts.json  挂载记录（active/stacks/mounts）
//   .claude/settings.json         env.ACTIVE_PROFILE / ACTIVE_STACKS
//   CLAUDE.md「Profile 绑定」节    @import 注入行
//   profiles/*/profile.yaml       profile 清单
// 约定：mounts 记录中的 src/dst 均为仓库根相对路径；
//       本库只读诊断（doctor/list），use/off/sync 的写操作在后续里程碑加入。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const yaml = require('./yaml');
const { t } = require('./i18n');
const stackStore = require('./stack-store');

const MOUNTS_REL = path.join('.claude', '.profile-mounts.json');
const SETTINGS_REL = path.join('.claude', 'settings.json');
const CLAUDE_MD_REL = 'CLAUDE.md';
const ASSET_KINDS = ['skills', 'agents', 'rules', 'commands'];
const MOUNT_MODES = ['symlink', 'copy'];

// ---------- 基础读取 ----------

class RootError extends Error {
  constructor(message) { super(message); this.name = 'RootError'; }
}

// --root 边界锚定：必须是存在的目录，且具备项目仓或引擎根标志（.claude/、profiles/ 或 engine-manifest.json 文件之一）。
// doctor/list 的全部文件访问都以该已验证根派生；记录级路径另有 isWithinRoot 防越界。
function validateRoot(raw) {
  const abs = path.resolve(raw === null || raw === undefined || raw === '' ? process.cwd() : raw);
  let st = null;
  try { st = fs.statSync(abs); } catch { /* 不存在 */ }
  if (!st) throw new RootError(t('cli.root.notExists', { n1: abs }));
  if (!st.isDirectory()) throw new RootError(t('cli.root.notDir', { n1: abs }));
  if (!fs.existsSync(path.join(abs, '.claude'))
    && !fs.existsSync(path.join(abs, 'profiles'))
    && !fs.existsSync(path.join(abs, 'engine-manifest.json'))) {
    throw new RootError(t('cli.root.notEngineRepo', { n1: abs }));
  }
  return abs;
}

// 兼容旧名（内部解析用）
function resolveRoot(root) {
  return path.resolve(root || process.cwd());
}

// 仓库内路径解析的唯一入口：拒绝任何解析后越出 root 的相对路径（防目录穿越）。
// 返回绝对路径；调用方仅可对该返回值做文件系统访问。
function within(root, rel) {
  const abs = path.resolve(root, rel);
  const back = path.relative(root, abs);
  if (back === '' || back.startsWith('..') || path.isAbsolute(back)) {
    throw new Error(t('cli.root.pathEscapes', { n1: rel }));
  }
  return abs;
}

function readJsonSafe(file) {
  try {
    return { exists: true, data: JSON.parse(fs.readFileSync(file, 'utf8')), error: null };
  } catch (e) {
    if (e.code === 'ENOENT') return { exists: false, data: null, error: null };
    return { exists: true, data: null, error: `${e.message}` };
  }
}

function readTextSafe(file) {
  try {
    return { exists: true, text: fs.readFileSync(file, 'utf8'), error: null };
  } catch (e) {
    if (e.code === 'ENOENT') return { exists: false, text: null, error: null };
    return { exists: true, text: null, error: `${e.message}` };
  }
}

// 引擎自身根（含 engine-manifest.json）：CLI 所在目录向上定位。
// 布局不变量：引擎仓 = <root>/engine/cli/lib；插件 payload = <payload>/engine/cli/lib —— 同一相对深度。
// APE_ENGINE_ROOT 显式覆盖（测试注入 / 多引擎场景）：须含 engine-manifest.json，非法值回退自动定位。
function engineSelfRoot() {
  const envRoot = process.env.APE_ENGINE_ROOT;
  if (envRoot) {
    const abs = path.resolve(envRoot);
    try {
      fs.accessSync(path.join(abs, 'engine-manifest.json'));
      return abs;
    } catch { /* 覆盖值无效 → 回退 */ }
  }
  const candidate = path.resolve(__dirname, '..', '..', '..');
  try {
    fs.accessSync(path.join(candidate, 'engine-manifest.json'));
    return candidate;
  } catch {
    return null;
  }
}

// 本地用户栈库根：%USERPROFILE%/.ai-project-engine/stacks；APE_STACKS_DIR 绝对路径覆盖（非法抛 E-STK-9）
function libraryRoot() {
  return stackStore.libraryRoot();
}

function relWithinSafe(base, rel) {
  try {
    const abs = path.resolve(base, rel);
    const back = path.relative(base, abs);
    if (back === '' || back.startsWith('..') || path.isAbsolute(back)) return null;
    return abs;
  } catch {
    return null;
  }
}

// 逻辑路径 profiles/<name>/<rest> 解析（返回 { name, rest } 或 null）
function parseProfileRel(rel) {
  const s = String(rel === undefined || rel === null ? '' : rel).replace(/\\/g, '/');
  const m = /^profiles\/([^/]+)\/(.+)$/.exec(s);
  if (!m) return null;
  if (m[1] === '.' || m[1] === '..') return null;
  if (m[2].split('/').some((seg) => !seg || seg === '.' || seg === '..')) return null;
  return { name: m[1], rest: m[2] };
}

// 三层栈资产解析（D-SM-6）：项目仓 → 本地用户栈库 → 旧引擎根（legacy 只读回退）。
// 返回 { abs, rootKind: 'project'|'library'|'legacy' } 或 null；路径包含校验失败返回 null。
function resolveStackFile(root, name, rel) {
  const n = String(name === undefined || name === null ? '' : name);
  if (!n || n === '.' || n === '..' || /[\\/]/.test(n)) return null;
  const r = String(rel === undefined || rel === null ? '' : rel);
  if (!r) return null;
  const candidates = [];
  if (root) candidates.push({ base: path.join(path.resolve(root), 'profiles', n), rootKind: 'project' });
  const lib = libraryRoot();
  candidates.push({ base: path.join(lib, n), rootKind: 'library' });
  const er = engineSelfRoot();
  if (er && (!root || path.resolve(er) !== path.resolve(root))) {
    candidates.push({ base: path.join(er, 'profiles', n), rootKind: 'legacy' });
  }
  for (const c of candidates) {
    const abs = relWithinSafe(c.base, r);
    if (!abs) continue;
    if (fs.existsSync(abs)) return { abs, rootKind: c.rootKind };
  }
  return null;
}

// 资产源根回退：项目仓有则项目仓，否则本地用户栈库（profiles/<name>/<rest> 映射），再旧引擎根。
// 注意：本地栈库的目录布局是 <stacks>/<name>/<rest>（没有 profiles/ 中间层），需要真实绝对路径的调用方
// 用 resolveAssetAbs（下面）而不是 within(srcRootFor(...), rel)。
function srcRootFor(root, rel) {
  if (fs.existsSync(within(root, rel))) return root;
  const pr = parseProfileRel(rel);
  if (pr) {
    const lib = libraryRoot();
    const libAbs = relWithinSafe(path.join(lib, pr.name), pr.rest);
    if (libAbs && fs.existsSync(libAbs)) return lib;
  }
  const er = engineSelfRoot();
  if (er && path.resolve(er) !== path.resolve(root)) {
    try {
      if (fs.existsSync(within(er, rel))) return er;
    } catch { /* 越界/非法 rel 按原逻辑回落 root */ }
  }
  return root;
}

// 逻辑资产路径 → 真实绝对路径：项目仓 → 本地栈库（<stacks>/<name>/<rest>）→ 旧引擎根；不存在时回落项目仓路径
function resolveAssetAbs(root, rel) {
  if (fs.existsSync(within(root, rel))) return within(root, rel);
  const pr = parseProfileRel(rel);
  if (pr) {
    const lib = libraryRoot();
    const libAbs = relWithinSafe(path.join(lib, pr.name), pr.rest);
    if (libAbs && fs.existsSync(libAbs)) return libAbs;
  }
  const er = engineSelfRoot();
  if (er && path.resolve(er) !== path.resolve(root)) {
    try {
      const abs = within(er, rel);
      if (fs.existsSync(abs)) return abs;
    } catch { /* ignore */ }
  }
  return within(root, rel);
}

function existsInEither(root, name, rel) {
  return resolveStackFile(root, name, rel) !== null;
}

// 扫描合并清单 → Map<name, {dir, ok, manifest, error, location: 'project'|'library'|'legacy', bundled?}>。
// 优先级：项目仓 profiles/* → 本地用户栈库（仅 techstack）→ 旧引擎根 profiles/*（仅 techstack，legacy 回退）。
// profiles/ 不存在（.claude/-only 轻仓）时项目侧为空，仍合并本地栈库与旧引擎根。
function readManifests(root) {
  const profilesDir = path.join(root, 'profiles');
  const result = new Map();
  let entries = [];
  try {
    entries = fs.readdirSync(profilesDir, { withFileTypes: true });
  } catch {
    entries = [];
  }
  for (const ent of entries) {
    if (!ent.isDirectory()) continue;
    try {
      const manifestRel = within(root, path.join('profiles', ent.name, 'profile.yaml'));
      if (!fs.existsSync(manifestRel)) continue;
      const manifest = yaml.parse(fs.readFileSync(manifestRel, 'utf8'));
      result.set(ent.name, { dir: ent.name, ok: true, manifest, error: null, location: 'project' });
    } catch (e) {
      result.set(ent.name, { dir: ent.name, ok: false, manifest: null, error: e.message, location: 'project' });
    }
  }
  // 本地用户栈库（仅 techstack；项目仓同名优先）
  const lib = stackStore.scanLibrary();
  for (const ent of lib.entries) {
    if (result.has(ent.name)) continue;
    if (ent.ok) {
      const type = ent.manifest && ent.manifest.profile && ent.manifest.profile.type;
      if (type !== 'techstack') continue;
    }
    result.set(ent.name, {
      dir: ent.name, ok: ent.ok, manifest: ent.manifest, error: ent.error,
      location: 'library', bundled: false,
    });
  }
  // 旧引擎根 profiles/（legacy 只读回退，仅 techstack；与项目/库同名不覆盖）
  const er = engineSelfRoot();
  if (er && path.resolve(er) !== path.resolve(root)) {
    let legacy = [];
    try { legacy = fs.readdirSync(path.join(er, 'profiles'), { withFileTypes: true }); } catch { /* 无 */ }
    for (const ent of legacy) {
      if (!ent.isDirectory() || result.has(ent.name)) continue;
      try {
        const p = path.join(er, 'profiles', ent.name, 'profile.yaml');
        if (!fs.existsSync(p)) continue;
        const manifest = yaml.parse(fs.readFileSync(p, 'utf8'));
        const type = manifest && manifest.profile && manifest.profile.type;
        if (type !== 'techstack') continue; // 旧引擎根只回退技术栈，业务 profile 不回退
        result.set(ent.name, { dir: ent.name, ok: true, manifest, error: null, bundled: true, location: 'legacy' });
      } catch { /* 坏清单不合并 */ }
    }
  }
  return result;
}

// 栈库/旧引擎根清单（服务端列表/catalog 与 CLI stack list 用；避免 readManifests(root) 的歧义）
// 返回 { library: Map<name, entry>, legacy: Map<name, entry>, legacyRoot }
function readStackInventory(engineRoot) {
  const library = new Map();
  const legacy = new Map();
  const libScan = stackStore.scanLibrary();
  for (const ent of libScan.entries) {
    if (ent.ok) {
      const p = ent.manifest && ent.manifest.profile;
      if (!p || p.type !== 'techstack') continue;
    }
    library.set(ent.name, {
      name: ent.name, dir: ent.dir, ok: ent.ok, manifest: ent.manifest, error: ent.error,
      meta: ent.meta, source: ent.source, version: ent.version, installedAt: ent.installedAt,
      location: 'library',
    });
  }
  const er = engineRoot === undefined ? engineSelfRoot() : engineRoot;
  if (er) {
    let entries = [];
    try { entries = fs.readdirSync(path.join(er, 'profiles'), { withFileTypes: true }); } catch { entries = []; }
    for (const ent of entries) {
      if (!ent.isDirectory()) continue;
      try {
        const p = path.join(er, 'profiles', ent.name, 'profile.yaml');
        if (!fs.existsSync(p)) continue;
        const manifest = yaml.parse(fs.readFileSync(p, 'utf8'));
        const prof = manifest && manifest.profile;
        if (!prof || prof.type !== 'techstack') continue;
        legacy.set(ent.name, {
          name: ent.name, dir: path.join(er, 'profiles', ent.name), ok: true, manifest, error: null,
          meta: null, source: 'legacy', version: prof.version || null, installedAt: null,
          location: 'legacy',
        });
      } catch { /* 坏清单/非 techstack 不列 */ }
    }
  }
  return { library, legacy, legacyRoot: er || null, metaError: libScan.metaError || null };
}

// 单栈目录定位：library → legacy（只读回退）；找不到返回 null
function resolveStackDir(name) {
  if (typeof name !== 'string' || !/^[a-z][a-z0-9-]{1,31}$/.test(name)) return null;
  const lib = libraryRoot();
  const libDir = path.join(lib, name);
  try {
    if (fs.statSync(path.join(libDir, 'profile.yaml')).isFile()) return { dir: libDir, location: 'library' };
  } catch { /* 不在本地栈库 */ }
  const er = engineSelfRoot();
  if (er) {
    const legDir = path.join(er, 'profiles', name);
    try {
      if (fs.statSync(path.join(legDir, 'profile.yaml')).isFile()) return { dir: legDir, location: 'legacy' };
    } catch { /* 不在旧引擎根 */ }
  }
  return null;
}

// ---------- 激活态推导 ----------

function normalizeStacks(raw) {
  return String(raw === undefined || raw === null ? '' : raw)
    .split(',')
    .map((s) => s.trim())
    .filter(Boolean);
}

// 读取两处激活态（mounts 文件 / settings env），供一致性比对
function readActivation(root) {
  const mounts = readJsonSafe(within(root, MOUNTS_REL));
  const settings = readJsonSafe(within(root, SETTINGS_REL));
  const mountsActive = mounts.exists && mounts.data ? String(mounts.data.active || '') : '';
  const mountsStacks = mounts.exists && mounts.data && Array.isArray(mounts.data.stacks)
    ? mounts.data.stacks.map(String)
    : [];
  const env = settings.exists && settings.data && settings.data.env ? settings.data.env : {};
  return {
    mounts,
    settings,
    mountsActive,
    mountsStacks,
    settingsActive: String(env.ACTIVE_PROFILE || ''),
    settingsStacks: normalizeStacks(env.ACTIVE_STACKS),
  };
}

// 期望挂载记录：激活链（栈们 + 业务）manifest 的 assets 并集
function expectedMounts(active, stacks, manifests) {
  const out = [];
  for (const name of [...stacks, active]) {
    if (!name) continue;
    const m = manifests.get(name);
    const assets = m && m.ok && m.manifest && m.manifest.assets ? m.manifest.assets : {};
    for (const kind of ASSET_KINDS) {
      for (const rel of assets[kind] || []) {
        out.push({ src: `profiles/${name}/${rel}`, dst: path.join('.claude', kind, path.basename(rel)) });
      }
    }
  }
  return out;
}

// 期望注入行：激活链中声明了 knowledge.inject 的 profile（当前契约：仅业务 profile）
// 返回裸路径（不带 @ 前缀），与 D-13 捕获口径一致
function expectedImports(active, stacks, manifests) {
  const out = [];
  for (const name of [...stacks, active]) {
    if (!name) continue;
    const m = manifests.get(name);
    const inject = m && m.ok && m.manifest && m.manifest.knowledge
      ? m.manifest.knowledge.inject
      : null;
    if (inject) out.push(`profiles/${name}/${inject}`);
  }
  return out;
}

// ---------- 文件/目录指纹（copy 模式内容比对） ----------

// 去掉文本文件里 CRLF 中的 CR：git 的 autocrlf 让同一份文件在不同环境换行符不同
// （本机工具写出 LF、CI 构建机检出 CRLF），逐字节比对会把"只是换行符不同"当成内容漂移。
// 含 NUL 字节的按二进制处理，原样返回。
function stripCrBeforeLf(buf) {
  const parts = [];
  let start = 0;
  for (let i = 0; i + 1 < buf.length; i++) {
    if (buf[i] === 0x0d && buf[i + 1] === 0x0a) { parts.push(buf.subarray(start, i)); start = i + 1; }
  }
  if (!parts.length) return buf;
  parts.push(buf.subarray(start));
  return Buffer.concat(parts);
}

function hashEntry(abs) {
  const st = fs.lstatSync(abs);
  if (st.isDirectory()) {
    const h = crypto.createHash('sha256');
    const names = fs.readdirSync(abs).sort();
    for (const nm of names) h.update(nm + '\0' + hashEntry(path.join(abs, nm)));
    return 'dir:' + h.digest('hex');
  }
  const buf = fs.readFileSync(abs);
  return 'file:' + crypto.createHash('sha256').update(buf.includes(0) ? buf : stripCrBeforeLf(buf)).digest('hex');
}

function fingerprintSafe(abs) {
  try {
    return { ok: true, fp: hashEntry(abs) };
  } catch (e) {
    return { ok: false, fp: null, error: e.message };
  }
}

// 逐条探查挂载记录的磁盘事实（doctor 的 D-08~D-11 数据来源）。
// 越界/形状非法记录不做任何文件系统访问（D-07 已报）。
function auditMountRecords(root, records) {
  const missingSrc = [], missingDst = [], badForm = [], contentDiff = [];
  for (let i = 0; i < records.length; i++) {
    const r = records[i];
    if (!r || !r.src || !r.dst || !MOUNT_MODES.includes(r.mode)) continue; // D-07 已报
    if (!isWithinRoot(root, r.src) || !isWithinRoot(root, r.dst)) continue; // D-07 已报（越界）
    const tag = `${r.src} → ${r.dst}`;
    const srcRel = canonicalSrc(root, r.src);
    const srcAbs = resolveAssetAbs(root, srcRel);
    const dstAbs = within(root, r.dst);
    if (!fs.existsSync(srcAbs)) { missingSrc.push(t('cli.doctor.probeSrcMissing', { n1: tag })); continue; }
    const dstLstat = fs.lstatSync(dstAbs, { throwIfNoEntry: false });
    if (!dstLstat) { missingDst.push(t('cli.doctor.probeDstMissing', { n1: tag })); continue; }
    if (r.mode === 'symlink') {
      if (!dstLstat.isSymbolicLink()) {
        badForm.push(t('cli.doctor.probeNotSymlink', { n1: tag }));
        continue;
      }
      const target = fs.readlinkSync(dstAbs);
      const resolved = path.resolve(path.dirname(dstAbs), target);
      if (resolved !== srcAbs) badForm.push(t('cli.doctor.probeWrongTarget', { n1: tag, n2: resolved, n3: srcAbs }));
    } else {
      if (dstLstat.isSymbolicLink()) { badForm.push(t('cli.doctor.probeSymlinkForCopy', { n1: tag })); continue; }
      const a = fingerprintSafe(srcAbs);
      const b = fingerprintSafe(dstAbs);
      if (!a.ok || !b.ok) contentDiff.push(t('cli.doctor.probeFingerprintFailed', { n1: tag, n2: a.error || b.error }));
      else if (a.fp !== b.fp) contentDiff.push(t('cli.doctor.probeContentDiff', { n1: tag }));
    }
  }
  return { missingSrc, missingDst, badForm, contentDiff };
}

function isWithinRoot(root, rel) {
  const abs = path.resolve(root, rel);
  const relToRoot = path.relative(root, abs);
  return relToRoot !== '' && !relToRoot.startsWith('..') && !path.isAbsolute(relToRoot);
}

// 记录 src 的规范化：兼容 LLM 手写时代可能出现的「profile 内相对路径」写法，
// 若 profiles/<某 profile>/<src> 存在则归一到该形态，否则原样返回。
// src 来自 mounts 记录（外部数据）：越界值不做任何文件系统探测，直接原样返回交 D-07/D-08 报错。
function canonicalSrc(root, src) {
  if (typeof src !== 'string' || src === '') return src;
  const back = path.relative(root, path.resolve(root, src));
  if (back === '' || back.startsWith('..') || path.isAbsolute(back)) return src;
  if (fs.existsSync(path.join(root, src))) return src;
  // 本地用户栈库：逻辑 profiles/<name>/<rest> 映射到 <stacks>/<name>/<rest>
  const pr = parseProfileRel(src);
  if (pr) {
    const lib = libraryRoot();
    const libAbs = relWithinSafe(path.join(lib, pr.name), pr.rest);
    if (libAbs && fs.existsSync(libAbs)) return src;
  }
  const er0 = engineSelfRoot();
  if (er0 && er0 !== root && fs.existsSync(path.join(er0, src))) return src;
  const profilesDir = path.join(root, 'profiles');
  let dirs = [];
  try {
    dirs = fs.readdirSync(profilesDir, { withFileTypes: true }).filter((d) => d.isDirectory()).map((d) => d.name);
  } catch { /* profiles/ 不存在则直接原样 */ }
  for (const d of dirs) {
    const cand = path.join('profiles', d, src).split(path.sep).join('/');
    if (fs.existsSync(path.join(root, cand))) return cand;
  }
  return src;
}

// 缺栈检测（D-SM-14，不联网）：扫 settingsStacks / mountsStacks / 已激活业务 depends / mounts 记录的 src，
// 凡不在合并清单（项目→本地栈库→legacy）的名字去重列出 [{ name, why: ['active'|'depends'|'mounts'] }]
function computeMissingStacks(manifests, act) {
  const why = new Map();
  const add = (name, w) => {
    const n = String(name || '').trim();
    if (!n || manifests.has(n)) return;
    if (!why.has(n)) why.set(n, []);
    if (!why.get(n).includes(w)) why.get(n).push(w);
  };
  for (const s of act.settingsStacks || []) add(s, 'active');
  for (const s of act.mountsStacks || []) add(s, 'active');
  if (act.settingsActive) {
    const m = manifests.get(act.settingsActive);
    const deps = m && m.ok && m.manifest && m.manifest.profile ? m.manifest.profile.depends : null;
    if (Array.isArray(deps)) for (const d of deps) add(d, 'depends');
  }
  const records = act.mounts && act.mounts.exists && act.mounts.data && Array.isArray(act.mounts.data.mounts)
    ? act.mounts.data.mounts : [];
  for (const r of records) {
    if (!r || !r.src) continue;
    const pr = parseProfileRel(r.src);
    if (pr) add(pr.name, 'mounts');
  }
  return [...why.entries()]
    .sort((a, b) => (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0))
    .map(([name, reasons]) => ({ name, why: reasons }));
}

// ---------- doctor ----------

function doctor(rootArg) {
  const root = validateRoot(rootArg);
  const manifests = readManifests(root);
  const act = readActivation(root);
  const checks = [];

  const add = (id, title, status, detail, extra) => {
    checks.push({ id, title, status, detail, ...(extra ? { extra } : {}) });
  };
  const summarize = () => {
    const s = { pass: 0, warn: 0, fail: 0 };
    for (const c of checks) s[c.status === 'pass' ? 'pass' : c.status === 'warn' ? 'warn' : 'fail']++;
    return s;
  };

  // D-01 状态文件可读性
  {
    const problems = [];
    if (act.mounts.error) problems.push(t('cli.doctor.d01.mountsParseError', { n1: act.mounts.error }));
    if (act.settings.error) problems.push(t('cli.doctor.d01.settingsParseError', { n1: act.settings.error }));
    if (!act.settings.exists) problems.push(t('cli.doctor.d01.settingsMissing'));
    if (act.mounts.exists && act.mounts.data && !Array.isArray(act.mounts.data.mounts)) {
      problems.push(t('cli.doctor.d01.mountsNotArray'));
    }
    add('D-01', t('cli.doctor.d01.title'), problems.length ? 'fail' : 'pass',
      problems.length ? problems.join('；') : t('cli.doctor.d01.detailOk'));
  }

  // D-02 mounts 文件 apiVersion（08 §6 schema：apiVersion 字段）
  {
    if (!act.mounts.exists || !act.mounts.data) {
      add('D-02', t('cli.doctor.d02.title'), act.mountsActive || act.mountsStacks.length ? 'fail' : 'pass',
        t('cli.doctor.d02.noFile'));
    } else if (act.mounts.data.apiVersion === undefined) {
      add('D-02', t('cli.doctor.d02.title'), 'warn',
        t('cli.doctor.d02.missingField'));
    } else if (act.mounts.data.apiVersion !== 1) {
      add('D-02', t('cli.doctor.d02.title'), 'fail', t('cli.doctor.d02.unsupported', { n1: act.mounts.data.apiVersion }));
    } else {
      add('D-02', t('cli.doctor.d02.title'), 'pass', `apiVersion = ${act.mounts.data.apiVersion}`);
    }
  }

  // D-03/D-04 激活态一致性（mounts ↔ settings）
  {
    const sameActive = act.mountsActive === act.settingsActive;
    const sameStacks = JSON.stringify(act.mountsStacks) === JSON.stringify(act.settingsStacks);
    add('D-03', t('cli.doctor.d03.title'), sameActive ? 'pass' : 'fail',
      sameActive
        ? act.mountsActive ? t('cli.doctor.d03.both', { n1: act.mountsActive }) : t('cli.doctor.d03.bothEmpty')
        : `mounts=${act.mountsActive || '∅'} ≠ settings=${act.settingsActive || '∅'}`);
    add('D-04', t('cli.doctor.d04.title'), sameStacks ? 'pass' : 'fail',
      sameStacks
        ? act.mountsStacks.length ? t('cli.doctor.d04.both', { n1: act.mountsStacks.join(', ') }) : t('cli.doctor.d04.bothEmpty')
        : `mounts=[${act.mountsStacks.join(', ')}] ≠ settings=[${act.settingsStacks.join(', ')}]`);
  }

  // 以 settings 为准的有效激活态（两者不一致时后续检查按 settings 走，同时已在 D-03/04 报错）
  const active = act.settingsActive;
  const stacks = act.settingsStacks;

  // D-05 激活链 manifest 有效性（三态：纯引擎态 / 纯栈态 / 业务态——engine-gui-redesign 01 §4.6）
  {
    const problems = [];
    if (!active && !stacks.length) {
      // 纯引擎态：无链可查
    } else {
      for (const name of [...stacks, active]) {
        if (!name) continue;
        const m = manifests.get(name);
        if (!m) { problems.push(t('cli.doctor.d05.missing', { n1: name, n2: name })); continue; }
        if (!m.ok) { problems.push(`${name}: ${m.error}`); continue; }
        const p = m.manifest.profile || {};
        if (m.manifest.apiVersion !== 1) problems.push(t('cli.doctor.d05.unsupported', { n1: name, n2: m.manifest.apiVersion }));
        if (p.name !== name) problems.push(t('cli.doctor.d05.nameMismatch', { n1: name, n2: p.name }));
        if (name === active && p.type !== 'business') problems.push(t('cli.doctor.d05.activeType', { n1: name, n2: p.type }));
        if (name !== active && p.type !== 'techstack') problems.push(t('cli.doctor.d05.stackType', { n1: name, n2: p.type }));
      }
    }
    add('D-05', t('cli.doctor.d05.title'), problems.length ? 'fail' : 'pass',
      problems.length ? problems.join('；')
        : active ? t('cli.doctor.d05.chainOk', { n1: ['engine', ...stacks, active].join(' → ') })
        : stacks.length ? t('cli.doctor.d05.stackOnlyOk', { n1: stacks.join(', ') }) : t('cli.doctor.d05.pureEngine'));
  }

  // D-06 business.depends ↔ ACTIVE_STACKS（包含判定：depends ⊆ stacks；直选叠加合法——01 §4.6）
  {
    if (!active && !stacks.length) {
      add('D-06', t('cli.doctor.d06.title'), 'pass', t('cli.doctor.d06.pureEngine'));
    } else if (!active) {
      add('D-06', t('cli.doctor.d06.title'), 'pass', t('cli.doctor.d06.stackOnly', { n1: stacks.join(', ') }));
    } else {
      const m = manifests.get(active);
      const dep = m && m.ok && m.manifest.profile ? m.manifest.profile.depends || [] : null;
      if (dep === null) {
        add('D-06', t('cli.doctor.d06.title'), 'fail', t('cli.doctor.d06.unreadable', { n1: active }));
      } else {
        const missing = dep.filter((d) => !stacks.includes(d));
        const extra = stacks.filter((s) => !dep.includes(s));
        if (!missing.length && !extra.length) {
          const sameOrder = JSON.stringify(dep) === JSON.stringify(stacks);
          if (sameOrder) add('D-06', t('cli.doctor.d06.title'), 'pass', t('cli.doctor.d06.match', { n1: dep.join(', ') }));
          else add('D-06', t('cli.doctor.d06.title'), 'warn', t('cli.doctor.d06.orderDiff', { n1: dep.join(', '), n2: stacks.join(', ') }));
        } else if (!missing.length && extra.length) {
          add('D-06', t('cli.doctor.d06.title'), 'pass', t('cli.doctor.d06.extraSelected', { n1: dep.join(', '), n2: extra.join(', ') }));
        } else {
          const parts = [];
          if (missing.length) parts.push(t('cli.doctor.d06.missing', { n1: missing.join(', ') }));
          if (extra.length) parts.push(t('cli.doctor.d06.extra', { n1: extra.join(', ') }));
          add('D-06', t('cli.doctor.d06.title'), 'warn', parts.join('；') + t('cli.doctor.d06.rerunHint'));
        }
      }
    }
  }

  // D-07 ~ D-11 挂载记录对账
  const records = act.mounts.exists && act.mounts.data && Array.isArray(act.mounts.data.mounts)
    ? act.mounts.data.mounts : [];
  {
    // D-07 记录形状
    const problems = [];
    records.forEach((r, i) => {
      const tag = t('cli.doctor.recordTag', { n1: i + 1 });
      if (!r || typeof r !== 'object') { problems.push(t('cli.doctor.d07.notObject', { n1: tag })); return; }
      if (!r.src || !r.dst) problems.push(t('cli.doctor.d07.missingFields', { n1: tag }));
      else {
        if (!isWithinRoot(root, r.src)) problems.push(t('cli.doctor.d07.srcEscapes', { n1: tag, n2: r.src }));
        if (!isWithinRoot(root, r.dst)) problems.push(t('cli.doctor.d07.dstEscapes', { n1: tag, n2: r.dst }));
        if (!String(r.dst).startsWith('.claude')) problems.push(t('cli.doctor.d07.dstOutsideClaude', { n1: tag, n2: r.dst }));
      }
      if (!MOUNT_MODES.includes(r.mode)) problems.push(t('cli.doctor.d07.badMode', { n1: tag, n2: r.mode, n3: MOUNT_MODES.join('|') }));
    });
    add('D-07', t('cli.doctor.d07.title'), problems.length ? 'fail' : 'pass',
      problems.length ? problems.join('；') : records.length ? t('cli.doctor.d07.allValid', { n1: records.length }) : t('cli.doctor.d07.noRecords'));

    // D-08/D-09/D-10/D-11 逐条对账（文件系统探查全部下沉在 auditMountRecords 内）
    const audit = auditMountRecords(root, records);
    const { missingSrc, missingDst, badForm, contentDiff } = audit;
    add('D-08', t('cli.doctor.d08.title'), missingSrc.length ? 'fail' : 'pass', missingSrc.length ? missingSrc.join('；') : t('cli.doctor.d08.allExist'));
    add('D-09', t('cli.doctor.d09.title'), missingDst.length ? 'fail' : 'pass', missingDst.length ? missingDst.join('；') : t('cli.doctor.d09.allExist'));
    add('D-10', t('cli.doctor.d10.title'), badForm.length ? 'fail' : 'pass', badForm.length ? badForm.join('；') : records.length ? t('cli.doctor.d10.allMatch') : t('cli.doctor.noRecords'));
    add('D-11', t('cli.doctor.d11.title'), contentDiff.length ? 'fail' : 'pass', contentDiff.length ? contentDiff.join('；') : records.length ? t('cli.doctor.d11.allMatch') : t('cli.doctor.noRecords'));
  }

  // D-12 记录集 ↔ 期望集（激活链 assets 推导）
  {
    const expected = expectedMounts(active, stacks, manifests);
    const expectedKeys = new Set(expected.map((e) => `${e.src}::${e.dst.split(path.sep).join('/')}`));
    const recordKeys = new Set();
    const stale = [];
    for (const r of records) {
      if (!r || !r.src || !r.dst) continue;
      const src = canonicalSrc(root, r.src).split(path.sep).join('/');
      const dst = String(r.dst).split(path.sep).join('/');
      const key = `${src}::${dst}`;
      recordKeys.add(key);
      if (!expectedKeys.has(key)) stale.push(`${r.src} → ${r.dst}`);
    }
    const missing = expected.filter((e) => !recordKeys.has(`${e.src}::${e.dst.split(path.sep).join('/')}`))
      .map((e) => `${e.src} → ${e.dst}`);
    const problems = [];
    if (missing.length) problems.push(t('cli.doctor.d12.missingRecords', { n1: missing.join('；') }));
    if (stale.length) problems.push(t('cli.doctor.d12.stale', { n1: stale.join('；') }));
    add('D-12', t('cli.doctor.d12.title'), problems.length ? 'fail' : 'pass',
      problems.length ? problems.join('；') : t('cli.doctor.d12.equal', { n1: expected.length, n2: recordKeys.size }));
  }

  // D-13 CLAUDE.md 绑定区
  {
    const md = readTextSafe(within(root, CLAUDE_MD_REL));
    if (!md.exists) {
      add('D-13', t('cli.doctor.d13.title'), active ? 'fail' : 'warn', t('cli.doctor.d13.noFile'));
    } else if (md.error) {
      add('D-13', t('cli.doctor.d13.title'), 'fail', t('cli.doctor.d13.readError', { n1: md.error }));
    } else {
      const lines = md.text.split(/\r?\n/);
      const start = lines.findIndex((l) => /^##\s*Profile 绑定/.test(l.trim()));
      if (start === -1) {
        add('D-13', t('cli.doctor.d13.title'), active ? 'fail' : 'warn',
          active ? t('cli.doctor.d13.sectionMissingActive', { n1: active }) : t('cli.doctor.d13.sectionMissingPure'));
      } else {
        const section = [];
        for (let i = start + 1; i < lines.length && !/^##\s/.test(lines[i]); i++) section.push(lines[i]);
        const importLines = section
          .map((l) => { const m = l.trim().match(/^@(\S+)\s*$/); return m ? m[1] : null; })
          .filter(Boolean);
        const expected = expectedImports(active, stacks, manifests);
        const extraImports = importLines.filter((p) => !expected.includes(p));
        const missingImports = expected.filter((p) => !importLines.includes(p));
        const activeLine = section.find((l) => l.includes('当前激活')) || '';
        const problems = [];
        if (extraImports.length) problems.push(t('cli.doctor.d13.extraImports', { n1: extraImports.map((p) => '@' + p).join(' ') }));
        if (missingImports.length) problems.push(t('cli.doctor.d13.missingImports', { n1: missingImports.map((p) => '@' + p).join(' ') }));
        if (!active && importLines.length) problems.push(t('cli.doctor.d13.injectsInPure'));
        if (active && activeLine && !activeLine.includes(active)) problems.push(t('cli.doctor.d13.lineMissesActive', { n1: active }));
        if (active && !activeLine) problems.push(t('cli.doctor.d13.lineMissing'));
        add('D-13', t('cli.doctor.d13.title'), problems.length ? 'fail' : 'pass',
          problems.length ? problems.join('；') : t('cli.doctor.d13.importsMatch', { n1: importLines.length }));
      }
    }
  }

  // D-14 引擎清单（P1-2：引擎根标记 + 手册逻辑名表 + 分发所有权）
  {
    const m = readEngineManifest(root);
    if (!m.exists) {
      // 模式感知：插件模式（版本来源=created_with，清单随引擎 payload 分发）属正常 → pass；
      // 复制模式/无信号（仓内 engine/cli 实装却缺清单，{engine.*} 槽位解析依赖它）→ 保留 warn 补齐建议。
      // （修复历史残废三元 active||stacks?'warn':'warn'——曾致全部插件模式项目误报 WARN）
      if (readEngineVersionDetail(root).source === 'created_with') {
        add('D-14', t('cli.doctor.d14.title'), 'pass',
          t('cli.doctor.d14.pluginMode', { n1: readEngineVersion(root) || '?' }));
      } else {
        add('D-14', t('cli.doctor.d14.title'), 'warn',
          t('cli.doctor.d14.suggestAdd'));
      }
    } else if (!m.ok) {
      add('D-14', t('cli.doctor.d14.title'), 'fail', t('cli.doctor.d14.invalid', { n1: m.error }));
    } else {
      add('D-14', t('cli.doctor.d14.title'), 'pass',
        t('cli.doctor.d14.summary', { n1: m.data.engine.version || '?', n2: Object.keys(m.data.docs || {}).length, n3: m.data.ownership?.engine?.length || 0, n4: m.data.ownership?.project?.length || 0 }));
    }
  }

  const summary = summarize();
  const verdict = summary.fail > 0 ? 'FAIL' : summary.warn > 0 ? 'WARN' : 'PASS';
  return {
    tool: 'engine-cli',
    command: 'doctor',
    version: require('../package.json').version,
    root,
    ts: new Date().toISOString(),
    verdict,
    summary,
    activation: {
      active,
      stacks,
      mountsFileExists: act.mounts.exists,
      recordCount: records.length,
      missingStacks: computeMissingStacks(manifests, act),
    },
    checks,
  };
}

// ---------- list ----------

// fs 访问统一经 helper 下沉（命令函数体内不做直接路径文件操作）
function profilesDirExists(root) {
  try {
    return fs.statSync(within(root, 'profiles')).isDirectory();
  } catch {
    return false;
  }
}

function listProfiles(rootArg) {
  const root = validateRoot(rootArg);
  const manifests = readManifests(root);
  const act = readActivation(root);
  const profiles = [];
  // origin 投影（§2.1）：location project→project、library→library、legacy→engine（旧客户端兼容）
  for (const [name, m] of [...manifests.entries()].sort((a, b) => a[0].localeCompare(b[0]))) {
    const p = m.ok && m.manifest ? m.manifest.profile || {} : {};
    const location = m.location || (m.bundled ? 'legacy' : 'project');
    const origin = location === 'library' ? 'library' : location === 'legacy' ? 'engine' : 'project';
    profiles.push({
      name,
      type: p.type || null,
      title: p.title || null,
      depends: Array.isArray(p.depends) ? p.depends : [],
      active: name === act.settingsActive,
      inStack: act.settingsStacks.includes(name),
      parseOk: m.ok,
      parseError: m.error,
      origin,
      location,
      selectableAsStack: p.type === 'techstack',
    });
  }
  return {
    tool: 'engine-cli',
    command: 'list',
    version: require('../package.json').version,
    root,
    ts: new Date().toISOString(),
    activation: { active: act.settingsActive, stacks: act.settingsStacks },
    profilesDirExists: profilesDirExists(root),
    profiles,
    missingStacks: computeMissingStacks(manifests, act),
  };
}

// ---------- check（/profile check 契约校验，C-01~C-11：engine/02-profile-spec.md §6） ----------

class CheckUsageError extends Error {
  constructor(message) { super(message); this.name = 'CheckUsageError'; }
}

const NAME_RE = /^[a-z][a-z0-9-]*$/;
const WORKSPACE_STAGE_KEYS = ['architecture', 'prd', 'api', 'interaction', 'reports'];
const CONVENTION_KEYS = ['enum_pool', 'common_enums', 'select_pool'];

// profile 内路径的唯一取用方式：拼接与根目录边界校验同处一地（防目录穿越）
function pWithin(root, name, rel) {
  return within(root, path.join('profiles', String(name), String(rel)));
}

function existsWithin(root, name, rel) {
  try { pWithin(root, name, rel); } catch { return false; }
  return fs.existsSync(pWithin(root, name, rel));
}

// C-09 文本扫描：.claude/ 与 engine/ 下文本文件逐行找 profile 专名。
// 白名单两级（对齐 02-spec §3.3 既定约定）：
//   1) 文档级：文件头部含「📎 … 全文级 …（参考示例/参考实现）」声明 → 该文件命中全部放行
//   2) 行级：含 📎 / 示例来自 / 参考实现 的行放行
// 排除：激活态文件（settings.json/.profile-mounts.json 合法记录 ACTIVE_PROFILE）
//       与 engine/cli/test/（其夹具名与真实 profile 无关）
//       与构建产物目录（bin/obj/www-dist，.gitignore 已忽略）——本机编译过客户端后，
//       obj/**/PublishOutputs.*.txt 会逐行列出 profiles/<栈>/… 全路径，扫了必误报；
//       engine/cli/bin 是源码目录（薄壳脚本），不在排除之列
function scanEnginePurity(root, name) {
  const hits = [];
  const re = new RegExp(`\\b${name}\\b`);
  const STATE_FILES = new Set(['.claude/settings.json', '.claude/.profile-mounts.json']);
  const BUILD_OUT_DIRS = new Set(['bin', 'obj', 'www-dist']);
  const DOC_LEVEL_DECL = /📎[^\n]*全文级[^\n]*(参考示例|参考实现)/;
  const walk = (relDir) => {
    let entries;
    try { entries = fs.readdirSync(within(root, relDir), { withFileTypes: true }); } catch { return; }
    for (const ent of entries) {
      if (ent.name === 'node_modules' || ent.name === '.git') continue;
      const childRel = relDir ? `${relDir}/${ent.name}` : ent.name;
      if (ent.isDirectory() && BUILD_OUT_DIRS.has(ent.name) && childRel !== 'engine/cli/bin') continue;
      if (STATE_FILES.has(childRel)) continue;
      if (childRel === 'engine/cli/test') continue;
      // engine/design 是设计/报告归档：历史记录（会引用真实栈名与项目名），不随挂载进项目仓，不扫（2026-12-21）
      if (childRel === 'engine/design') continue;
      if (ent.isDirectory()) { walk(childRel); continue; }
      if (!/\.(md|json|js|cjs|mjs|yaml|yml|html|txt)$/.test(ent.name)) continue;
      let text;
      try { text = fs.readFileSync(within(root, childRel), 'utf8'); } catch { continue; }
      const docLevelDeclared = DOC_LEVEL_DECL.test(text.split(/\r?\n/).slice(0, 40).join('\n'));
      if (docLevelDeclared) continue; // 文档级声明覆盖：全文件按参考实现放行
      text.split(/\r?\n/).forEach((line, i) => {
        if (!re.test(line)) return;
        if (line.includes('📎') || line.includes('示例来自') || line.includes('参考实现')) return; // 行级白名单
        hits.push(`${childRel}:${i + 1} ${line.trim().slice(0, 80)}`);
      });
    }
  };
  walk('.claude');
  walk('engine');
  return hits;
}

// C-10：workspace/INDEX.md 松校验（开头 --- fence 的 yaml 体；闭合 fence 可选，两种 INDEX 实态都接受）
function checkIndexSchema(root, name, rel) {
  let md;
  try { md = readTextSafe(pWithin(root, name, rel)); } catch (e) { return { status: 'warn', detail: t('cli.check.c10.pathInvalid', { n1: e.message }) }; }
  if (!md.exists) return { status: 'pass', detail: t('cli.check.c10.notExists') };
  const text = md.text.replace(/^\uFEFF/, '');
  let body = null;
  const withClose = text.match(/^---\r?\n([\s\S]*?)\r?\n---\s*$/);
  if (withClose) body = withClose[1];
  else if (/^---\r?\n/.test(text)) body = text.replace(/^---\r?\n/, '');
  if (body === null) return { status: 'warn', detail: t('cli.check.c10.noFence') };
  let data;
  try { data = yaml.parse(body); } catch (e) { return { status: 'warn', detail: t('cli.check.c10.yamlError', { n1: e.message }) }; }
  if (!data || !Array.isArray(data.modules)) return { status: 'warn', detail: t('cli.check.c10.noModules') };
  const bad = data.modules.filter((mo) => !mo || !mo.name || !(mo.stages || mo.gates));
  if (bad.length) return { status: 'warn', detail: t('cli.check.c10.badEntries', { n1: bad.length }) };
  return { status: 'pass', detail: t('cli.check.c10.valid', { n1: data.modules.length }) };
}

// C-11：knowledge/source-index.md 松校验（⚠️假设 行须带 已确认 标记）
function checkSourceIndexAssumptions(root, name, rel) {
  let md;
  try { md = readTextSafe(pWithin(root, name, rel)); } catch (e) { return { status: 'warn', detail: t('cli.check.c11.pathInvalid', { n1: e.message }) }; }
  if (!md.exists) return { status: 'pass', detail: t('cli.check.c11.notExists') };
  const pending = [];
  md.text.split(/\r?\n/).forEach((line, i) => {
    if (line.includes('⚠️') && !line.includes('已确认')) pending.push(i + 1);
  });
  return pending.length
    ? { status: 'warn', detail: t('cli.check.c11.pending', { n1: pending.join(', ') }) }
    : { status: 'pass', detail: t('cli.check.c11.none') };
}

function checkProfile(rootArg, nameArg, opts) {
  const libraryMode = !!(opts && opts.library);
  const root = libraryMode ? libraryRoot() : validateRoot(rootArg);
  const manifests = readManifests(root);
  const act = readActivation(root);
  const name = nameArg || act.settingsActive;
  if (!name) throw new CheckUsageError(t('cli.check.e02NoName'));

  const checks = [];
  const add = (id, title, status, detail) => checks.push({ id, title, status, detail });

  // C-01 manifest 可解析 + schema
  let entry = manifests.get(name) || null;
  let manifest = entry && entry.ok ? entry.manifest : null;
  let profile = manifest && manifest.profile ? manifest.profile : {};
  {
    const problems = [];
    if (!entry) problems.push(t('cli.check.c01.missing', { n1: name }));
    else if (!entry.ok) problems.push(entry.error);
    else {
      if (manifest.apiVersion !== 1) problems.push(t('cli.check.apiVersionUnsupported', { n1: manifest.apiVersion }));
      for (const k of ['name', 'type', 'title']) if (!profile[k]) problems.push(t('cli.check.c01.fieldMissing', { n1: k }));
      if (profile.type && !['business', 'techstack'].includes(profile.type)) problems.push(t('cli.check.c01.badType', { n1: profile.type }));
      if (!Array.isArray(profile.depends)) problems.push(t('cli.check.c01.dependsInvalid'));
      if (profile.type === 'business') {
        const k = manifest.knowledge || {};
        if (!k.inject) problems.push(t('cli.check.c01.injectMissing'));
        if (!k.sections || typeof k.sections !== 'object') problems.push(t('cli.check.c01.sectionsMissing'));
        const w = manifest.workspace || {};
        for (const key of ['root', 'index']) if (!w[key]) problems.push(t('cli.check.c01.workspaceKeyMissing', { n1: key }));
        if (!w.stages || typeof w.stages !== 'object') problems.push(t('cli.check.c01.stagesMissing'));
        else for (const key of WORKSPACE_STAGE_KEYS) if (!w.stages[key]) problems.push(t('cli.check.c01.stageKeyMissing', { n1: key }));
        if (!w.conventions || typeof w.conventions !== 'object') problems.push(t('cli.check.c01.conventionsMissing'));
        else for (const key of CONVENTION_KEYS) if (!w.conventions[key]) problems.push(t('cli.check.c01.conventionKeyMissing', { n1: key }));
      }
      if (profile.type === 'techstack') {
        const st = manifest.stack || {};
        if (!Array.isArray(st.layers) || !st.layers.length) problems.push(t('cli.check.c01.layersMissing'));
        if (st.min_engine !== undefined && (typeof st.min_engine !== 'string' || !/^\d+\.\d+\.\d+$/.test(st.min_engine))) {
          problems.push(t('cli.check.c01.minEngineInvalid'));
        }
      }
      // 可选元数据字段（D-SM-3）：出现时才校验类型/格式，不设必填
      if (profile.description !== undefined) {
        const desc = typeof profile.description === 'string' ? Array.from(profile.description).length : 0;
        if (typeof profile.description !== 'string' || desc < 1 || desc > 200) problems.push(t('cli.check.c01.descriptionInvalid'));
      }
      if (profile.author !== undefined) {
        const author = typeof profile.author === 'string' ? Array.from(profile.author).length : 0;
        if (typeof profile.author !== 'string' || author < 1 || author > 80) problems.push(t('cli.check.c01.authorInvalid'));
      }
      if (profile.maintainers !== undefined) {
        if (!Array.isArray(profile.maintainers) || !profile.maintainers.every((x) => typeof x === 'string' && x.length > 0)) {
          problems.push(t('cli.check.c01.maintainersInvalid'));
        }
      }
      if (profile.version !== undefined && (typeof profile.version !== 'string' || !/^\d+\.\d+\.\d+$/.test(profile.version))) {
        problems.push(t('cli.check.c01.versionInvalid'));
      }
      if (profile.tier !== undefined && !['official', 'community'].includes(profile.tier)) {
        problems.push(t('cli.check.c01.tierInvalid'));
      }
    }
    add('C-01', t('cli.check.c01.title'), problems.length ? 'fail' : 'pass', problems.join('；') || t('cli.check.c01.fieldsOk'));
  }

  // C-02 命名
  {
    const problems = [];
    if (!NAME_RE.test(name)) problems.push(t('cli.check.c02.dirNameMismatch', { n1: name }));
    if (manifest && profile.name !== name) problems.push(t('cli.check.c02.nameMismatch', { n1: profile.name }));
    add('C-02', t('cli.check.c02.title'), problems.length ? 'fail' : 'pass', problems.join('；') || t('cli.check.c02.consistent'));
  }

  // C-03 depends 链（口径：business depends 可为空 = 无栈依赖；非空时全部可达、类型 techstack、无环）
  let chain = [];
  {
    const problems = [];
    if (manifest && profile.type === 'business' && Array.isArray(profile.depends)) {
      if (!profile.depends.length) {
        // 空 = 无栈依赖（如纯 CLI 业务），不视为错误
      } else {
        const seen = new Set();
        const queue = [...profile.depends];
        while (queue.length) {
          const dep = queue.shift();
          if (dep === name) { problems.push(t('cli.check.c03.selfDepends', { n1: dep })); continue; }
          if (seen.has(dep)) continue;
          seen.add(dep);
          const dm = manifests.get(dep);
          if (!dm) { problems.push(t('cli.check.c03.unreachable', { n1: dep })); continue; }
          if (!dm.ok) { problems.push(t('cli.check.c03.unparseable', { n1: dep, n2: dm.error })); continue; }
          const dp = dm.manifest.profile || {};
          if (dp.type !== 'techstack') { problems.push(t('cli.check.c03.notTechstack', { n1: dep, n2: dp.type })); continue; }
          if (Array.isArray(dp.depends)) queue.push(...dp.depends);
          if (seen.size > 64) { problems.push(t('cli.check.c03.suspectedCycle')); break; }
        }
        chain = [...seen];
        // 环检测：三色 DFS——依赖闭包内任何环（含纯栈间环，如 A→B→A）都视为非法
        const hasCycleFrom = (start) => {
          const color = new Map();
          const dfs = (n) => {
            color.set(n, 1);
            const nm = manifests.get(n);
            const deps = nm && nm.ok && Array.isArray(nm.manifest.profile.depends) ? nm.manifest.profile.depends : [];
            for (const d of deps) {
              const c = color.get(d) || 0;
              if (c === 1) return true;
              if (c === 0 && dfs(d)) return true;
            }
            color.set(n, 2);
            return false;
          };
          return dfs(start);
        };
        const cyclic = profile.depends.filter((dep) => hasCycleFrom(dep));
        if (cyclic.length) problems.push(t('cli.check.c03.cycle', { n1: cyclic.join(', ') }));
      }
    }
    add('C-03', t('cli.check.c03.title'), problems.length ? 'fail' : 'pass',
      problems.join('；') || (profile.depends && profile.depends.length ? t('cli.check.c03.chain', { n1: chain.join(' → ') }) : t('cli.check.c03.noStackDeps')));
  }

  const isBusiness = profile.type === 'business';

  // C-04 知识注入与分节（business）
  {
    if (!isBusiness) {
      add('C-04', t('cli.check.c04.title'), 'pass', t('cli.check.c04.skip'));
    } else {
      const problems = [];
      if (manifest.knowledge && manifest.knowledge.inject) {
        if (!existsWithin(root, name, manifest.knowledge.inject)) problems.push(t('cli.check.c04.injectMissing', { n1: manifest.knowledge.inject }));
      }
      const sections = manifest.knowledge && manifest.knowledge.sections || {};
      for (const [k, rel] of Object.entries(sections)) {
        if (!existsWithin(root, name, rel)) problems.push(t('cli.check.c04.sectionMissing', { n1: k, n2: rel }));
      }
      add('C-04', t('cli.check.c04.title'), problems.length ? 'fail' : 'pass',
        problems.join('；') || t('cli.check.c04.allExist', { n1: Object.keys(sections).length }));
    }
  }

  // C-05 workspace 目录
  {
    if (!isBusiness) {
      add('C-05', t('cli.check.c05.title'), 'pass', t('cli.check.c05.skip'));
    } else {
      const w = manifest.workspace || {};
      const problems = [];
      const warns = [];
      const idxRel = String(w.index || '').replace(/\\/g, '/');
      const rootRel = String(w.root || '').replace(/\\/g, '/');
      if (idxRel && rootRel && !idxRel.startsWith(rootRel.endsWith('/') ? rootRel : rootRel + '/')) {
        problems.push(t('cli.check.c05.indexOutside', { n1: idxRel, n2: w.root }));
      }
      const missing = [];
      for (const key of WORKSPACE_STAGE_KEYS) {
        const rel = w.stages && w.stages[key];
        if (rel && !existsWithin(root, name, rel)) missing.push(`${key}`);
      }
      if (missing.length) warns.push(t('cli.check.c05.stagesMissing', { n1: missing.join('、') }));
      if (problems.length) add('C-05', t('cli.check.c05.title'), 'fail', problems.join('；'));
      else if (warns.length) add('C-05', t('cli.check.c05.title'), 'warn', warns.join('；'));
      else add('C-05', t('cli.check.c05.title'), 'pass', t('cli.check.c05.allOk'));
    }
  }

  // C-06 conventions（business）
  {
    if (!isBusiness) {
      add('C-06', t('cli.check.c06.title'), 'pass', t('cli.check.c06.skip'));
    } else {
      const conv = (manifest.workspace && manifest.workspace.conventions) || {};
      const missing = Object.entries(conv).filter(([, rel]) => !existsWithin(root, name, rel));
      add('C-06', t('cli.check.c06.title'), missing.length ? 'fail' : 'pass',
        missing.length ? t('cli.check.c06.missing', { n1: missing.map(([k]) => k).join('、') }) : t('cli.check.c06.allExist'));
    }
  }

  // C-07 assets 存在 + 同层冲突 / 跨层覆盖
  {
    const problems = [];
    const warns = [];
    const dstByOwner = new Map(); // dst -> [profileName,...]
    const layers = isBusiness ? [...chain, name] : [name];
    for (const owner of layers) {
      const m = manifests.get(owner);
      const assets = m && m.ok && m.manifest.assets ? m.manifest.assets : {};
      for (const kind of ASSET_KINDS) {
        const seenBasenames = new Set();
        for (const rel of assets[kind] || []) {
          if (!existsInEither(root, owner, rel)) problems.push(t('cli.check.c07.assetMissing', { n1: owner, n2: rel }));
          const base = path.basename(String(rel));
          if (seenBasenames.has(base)) problems.push(t('cli.check.c07.sameLayerDup', { n1: owner, n2: kind, n3: base }));
          seenBasenames.add(base);
          const dst = `.claude/${kind}/${base}`;
          if (!dstByOwner.has(dst)) dstByOwner.set(dst, []);
          dstByOwner.get(dst).push(owner);
        }
      }
    }
    for (const [dst, owners] of dstByOwner) {
      if (owners.length > 1) warns.push(t('cli.check.c07.overridden', { n1: dst, n2: owners.join(' → ') }));
    }
    add('C-07', t('cli.check.c07.title'), problems.length ? 'fail' : warns.length ? 'warn' : 'pass',
      problems.join('；') || warns.join('；') || t('cli.check.c07.noConflicts'));
  }

  // C-08 requires_env（business=依赖链；直接 check techstack=其自身）
  {
    const missing = [];
    const envChain = isBusiness ? chain : [name];
    const settingsEnv = act.settings.exists && act.settings.data && act.settings.data.env ? act.settings.data.env : {};
    for (const s of envChain) {
      const m = manifests.get(s);
      const req = m && m.ok && m.manifest.stack ? m.manifest.stack.requires_env : null;
      for (const envKey of req || []) {
        if (!(envKey in settingsEnv) && !(envKey in process.env)) missing.push(t('cli.check.c08.requires', { n1: s, n2: envKey }));
      }
    }
    add('C-08', t('cli.check.c08.title'), missing.length ? 'warn' : 'pass',
      missing.length ? t('cli.check.c08.missing', { n1: missing.join('、') }) : t('cli.check.c08.allSet'));
  }

  // C-09 引擎纯净性（库上下文跳过扫描）
  {
    if (libraryMode) {
      add('C-09', t('cli.check.c09.title'), 'pass', t('cli.check.c09.skip'));
    } else {
      const hits = scanEnginePurity(root, name);
      add('C-09', t('cli.check.c09.title'), hits.length ? 'fail' : 'pass',
        hits.length ? t('cli.check.c09.hits', { n1: hits.length, n2: hits.slice(0, 8).join('；') }) : t('cli.check.c09.clean'));
    }
  }

  // C-10 workspace INDEX schema
  {
    if (!isBusiness) {
      add('C-10', 'INDEX.md schema', 'pass', t('cli.check.c05.skip'));
    } else {
      const rel = (manifest.workspace && manifest.workspace.index) || path.join('workspace', 'INDEX.md');
      const r = checkIndexSchema(root, name, rel);
      add('C-10', 'INDEX.md schema', r.status, r.detail);
    }
  }

  // C-11 source-index 假设复核
  {
    const r = checkSourceIndexAssumptions(root, name, path.join('knowledge', 'source-index.md'));
    add('C-11', t('cli.check.c11.title'), r.status, r.detail);
  }

  const summary = { pass: 0, warn: 0, fail: 0 };
  for (const c of checks) summary[c.status]++;
  const verdict = summary.fail > 0 ? 'FAIL' : summary.warn > 0 ? 'WARN' : 'PASS';
  return {
    tool: 'engine-cli',
    command: 'check',
    version: require('../package.json').version,
    root,
    ts: new Date().toISOString(),
    verdict,
    summary,
    profile: { name, type: profile.type || null, chain },
    gate: summary.fail === 0 ? t('cli.check.gateAllow') : t('cli.check.gateDeny'),
    checks,
  };
}

// ---------- use/off/sync（写操作，08-profile-command-spec §4/§6/§7） ----------
// 幂等与一致性：mounts 文件最后写（中断 → 下次 use 视为全新挂载，无半挂载态）；
// 所有文件访问经 within()/isWithinRoot 边界校验。

function writeFileAtomic(abs, content) {
  fs.mkdirSync(path.dirname(abs), { recursive: true }); // 插件模式项目仓可能无 .claude/ 目录
  const tmp = `${abs}.tmp-${process.pid}`;
  fs.writeFileSync(tmp, content);
  fs.renameSync(tmp, abs);
}

function mountModeDefault() {
  return process.env.ENGINE_CLI_MOUNT_MODE || (process.platform === 'win32' ? 'copy' : 'symlink');
}

// 删除一个挂载产物（symlink 删链接本身；copy 删文件/目录）
function removeMounted(root, dstRel) {
  const abs = within(root, dstRel);
  const st = fs.lstatSync(abs, { throwIfNoEntry: false });
  if (!st) return false;
  if (st.isSymbolicLink()) fs.unlinkSync(abs);
  else fs.rmSync(abs, { recursive: true, force: true });
  return true;
}

// 挂载单个资产；symlink 失败降级 copy（E-09），返回实际 mode
function mountAsset(root, srcRel, dstRel, mode) {
  const srcAbs = resolveAssetAbs(root, srcRel);
  const dstAbs = within(root, dstRel);
  fs.mkdirSync(path.dirname(dstAbs), { recursive: true });
  if (mode === 'symlink') {
    try {
      fs.symlinkSync(srcAbs, dstAbs);
      return 'symlink';
    } catch {
      fs.cpSync(srcAbs, dstAbs, { recursive: true });
      return 'copy';
    }
  }
  fs.cpSync(srcAbs, dstAbs, { recursive: true });
  return 'copy';
}

// 「Profile 绑定」节规范文本（use/off 由 CLI 维护的唯一形态）
function bindingSectionLines({ active, stacks, imports }) {
  if (!active && stacks.length) {
    return [
      `当前激活：无业务（纯栈态），技术栈：${stacks.join(', ')}`,
      '',
      `> 引擎各阶段执行前按激活栈完成槽位替换（组合激活：engine-gui-redesign 01 §4.2）。`,
      '> 切换/摘除：/profile use <name> / /profile off',
    ];
  }
  if (!active) return ['当前激活：无（纯引擎态）', '', '> 激活：/profile use <name>'];
  return [
    `当前激活：**${active}**（business，${stacks.length ? `depends: ${stacks.join(', ')}` : '无技术栈依赖'}）`,
    '',
    ...imports.map((p) => `@${p}`),
    '',
    `> 引擎各阶段执行前，按 skills 内「Profile 绑定」节完成槽位替换（manifest：profiles/${active}/profile.yaml）。`,
    '> 切换/摘除：/profile use <name> / /profile off',
  ];
}

function rewriteBindingSection(root, state) {
  const file = within(root, CLAUDE_MD_REL);
  const text = fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '';
  const lines = text.split(/\r?\n/);
  const start = lines.findIndex((l) => /^##\s*Profile 绑定/.test(l.trim()));
  const canonical = bindingSectionLines(state);
  if (start === -1) {
    writeFileAtomic(file, text.replace(/\s*$/, '') + '\n\n## Profile 绑定\n\n' + canonical.join('\n') + '\n');
    return 'created';
  }
  let end = lines.length;
  for (let i = start + 1; i < lines.length; i++) {
    if (/^##\s/.test(lines[i])) { end = i; break; }
  }
  const next = [...lines.slice(0, start + 1), '', ...canonical, '', ...lines.slice(end)];
  writeFileAtomic(file, next.join('\n'));
  return 'rewritten';
}

function mountsRecords(act) {
  return act.mounts.exists && act.mounts.data && Array.isArray(act.mounts.data.mounts)
    ? act.mounts.data.mounts : [];
}

function activateCombo(rootArg, combo) {
  const root = validateRoot(rootArg);
  const base = { tool: 'engine-cli', command: 'activate', version: require('../package.json').version, root, ts: new Date().toISOString() };

  // 0. 参数规范化 + E-CMB 校验（engine-gui-redesign 02 §5）。
  //    「不存在」不在此抛错——交 check 门禁产 refused 报告（与 use 对不存在名的既有形态一致）。
  const business = combo && typeof combo.business === 'string' && combo.business ? combo.business : null;
  const direct = combo && Array.isArray(combo.stacks) ? combo.stacks.map(String) : [];
  if (direct.some((s, i) => direct.indexOf(s) !== i)) throw new CheckUsageError(t('cli.combo.duplicateStacks'));
  if (direct.length > 8) throw new CheckUsageError(t('cli.combo.tooManyStacks', { n1: direct.length }));
  if (!business && !direct.length) throw new CheckUsageError(t('cli.combo.emptyCombo'));
  let missingStacks0 = [];
  {
    const manifests0 = readManifests(root);
    const typeOf = (n) => {
      const e = manifests0.get(n);
      return e && e.ok && e.manifest.profile ? e.manifest.profile.type : null;
    };
    if (business !== null && typeOf(business) !== null && typeOf(business) !== 'business') {
      throw new CheckUsageError(t('cli.combo.invalidBusiness', { n1: business, n2: typeOf(business) }));
    }
    for (const s of direct) {
      if (s === business) throw new CheckUsageError(t('cli.combo.nameClash', { n1: s }));
      const tv = typeOf(s); // 局部名避让 i18n 的 t（engine-i18n）
      if (tv !== null && tv !== 'techstack') throw new CheckUsageError(t('cli.combo.notTechstack', { n1: s, n2: tv }));
    }
    const dep0 = business !== null && manifests0.get(business) && manifests0.get(business).ok
      && Array.isArray(manifests0.get(business).manifest.profile.depends)
      ? manifests0.get(business).manifest.profile.depends : [];
    missingStacks0 = [...new Set([...dep0, ...direct])].filter((n) => !manifests0.has(n));
  }

  // 1. check 门禁：business 与每个直选栈逐项 check，存在 FAIL 拒绝激活（02-spec 接入门禁语义）
  const gate = (name) => {
    const c = checkProfile(root, name);
    if (c.summary.fail > 0) {
      return { ...base, combo: { business, stacks: direct }, status: 'refused',
        profile: { name: business || '', type: business ? 'business' : 'none', chain: [] },
        verdict: 'FAIL', summary: c.summary, // 与 doctor/check 报告同形，消费方免特判
        reason: t('cli.combo.gateRefused', { n1: name, n2: name }),
        missingStacks: missingStacks0,
        checkSummary: c.summary, checks: c.checks };
    }
    return null;
  };
  if (business !== null) { const r = gate(business); if (r) return r; }
  for (const s of direct) { const r = gate(s); if (r) return r; }

  // 2. 链构造（engine-gui-redesign 01 §4.3）：业务 depends 在前 ⊕ 直选增量（保序去重）；纯栈态链 = 直选栈
  const manifests = readManifests(root);
  const dep = business !== null && manifests.get(business) && manifests.get(business).ok
    && Array.isArray(manifests.get(business).manifest.profile.depends)
    ? manifests.get(business).manifest.profile.depends : [];
  const stacks = [...new Set([...dep, ...direct])];
  const chain = business !== null ? [...stacks, business] : [...stacks];
  const missingStacks = [...new Set([...dep, ...direct])].filter((n) => !manifests.has(n));

  // 3. 挂载计划：层序（栈→业务），跨层同名 = 覆盖（后者胜，记入报告）；同层同名已被 C-07 拦截
  const plan = new Map(); // dst -> {src, owner}
  const overrides = [];
  for (const pname of chain) {
    const assets = (manifests.get(pname).manifest || {}).assets || {};
    for (const kind of ASSET_KINDS) {
      for (const rel of assets[kind] || []) {
        const src = `profiles/${pname}/${rel}`.split('/').join('/');
        const dst = path.join('.claude', kind, path.basename(rel));
        if (plan.has(dst)) overrides.push({ dst: dst.split(path.sep).join('/'), from: plan.get(dst).owner, to: pname });
        plan.set(dst, { src, owner: pname });
      }
    }
  }

  // 4. E-06 冲突预检（在任何变更之前）：dst 已存在且非旧挂载产物 → 拒绝
  const oldOwned = new Set(mountsRecords(readActivation(root)).map((r) => (r && r.dst ? String(r.dst).split(path.sep).join('/') : null)).filter(Boolean));
  const conflicts = [...plan.keys()]
    .filter((dst) => !oldOwned.has(dst.split(path.sep).join('/')))
    .filter((dst) => fs.existsSync(within(root, dst)));
  if (conflicts.length) {
    return { ...base, combo: { business, stacks: direct }, chain, status: 'refused',
      reason: t('cli.combo.e06Conflict', { n1: conflicts.map((c) => c.split(path.sep).join('/')).join('、') }) };
  }

  // 5. 清理旧挂载（依记录）
  let cleaned = 0;
  for (const r of mountsRecords(readActivation(root))) {
    if (r && r.dst && isWithinRoot(root, r.dst) && removeMounted(root, r.dst)) cleaned++;
  }

  // 6. 层序挂载（E-09：symlink 失败降级 copy 并记录；栈资产经 srcRootFor 解析：项目仓 → 本地栈库 → 旧引擎根）
  const mode = mountModeDefault();
  const mounts = [];
  const degraded = [];
  for (const [dst, p] of plan) {
    const actual = mountAsset(root, p.src, dst, mode);
    if (mode === 'symlink' && actual === 'copy') degraded.push(dst.split(path.sep).join('/'));
    mounts.push({ layer: p.owner, src: p.src, dst: dst.split(path.sep).join('/'), mode: actual });
  }

  // 7. settings.json（保留其余键；仅写 ACTIVE_PROFILE/ACTIVE_STACKS；纯栈态 ACTIVE_PROFILE 置空）
  const settingsFile = within(root, SETTINGS_REL);
  const settings = readJsonSafe(settingsFile).data || {};
  settings.env = settings.env || {};
  settings.env.ACTIVE_PROFILE = business || '';
  settings.env.ACTIVE_STACKS = stacks.join(',');
  writeFileAtomic(settingsFile, JSON.stringify(settings, null, 2) + '\n');

  // 8. CLAUDE.md 绑定区
  const imports = expectedImports(business || '', stacks, manifests);
  const claudemd = rewriteBindingSection(root, { active: business || '', stacks, imports });

  // 9. mounts 文件最后写（无半挂载态，08 §7）
  const mountsData = {
    apiVersion: 1,
    active: business || '',
    stacks,
    mounts,
    claudemd_imports: imports.map((p) => `@${p}`),
    created_with: `engine-cli ${require('../package.json').version}`,
    ts: new Date().toISOString(),
  };
  writeFileAtomic(within(root, MOUNTS_REL), JSON.stringify(mountsData, null, 2) + '\n');

  // 10. 收集 WARN：E-09 降级 + E-07 requires_env 缺失
  const warns = degraded.map((d) => ({ code: 'E-09', msg: t('cli.combo.e09Degraded', { n1: d }) }));
  for (const s of stacks) {
    const req = ((manifests.get(s).manifest || {}).stack || {}).requires_env || [];
    for (const k of req) {
      if (!(k in settings.env) && !(k in process.env)) {
        warns.push({ code: 'E-07', msg: t('cli.combo.e07EnvMissing', { n1: k, n2: s, n3: k }) });
      }
    }
  }

  return { ...base, combo: { business, stacks }, chain, status: 'activated',
    profile: business ? { name: business, type: 'business', chain } : { name: '', type: 'none', chain },
    mode, mounts: mounts.map((m) => `${m.src} → ${m.dst} (${m.mode})`), mountsRaw: mounts,
    overrides, cleaned, claudemd, warns, missingStacks, note: t('cli.combo.doneNote') };
}

// use = 组合激活的业务直选形态（stacks 恒为业务 depends，无直选增量——行为与历史版本一致）
function useProfile(rootArg, nameArg) {
  const root = validateRoot(rootArg);
  if (!nameArg) throw new CheckUsageError(t('cli.use.e02NoName'));

  // use 的对象只能是 business profile（02-spec §1）；技术栈直选/叠加走 use --stacks（组合激活）
  {
    const manifests0 = readManifests(root);
    const entry0 = manifests0.get(nameArg);
    const type0 = entry0 && entry0.ok && entry0.manifest.profile ? entry0.manifest.profile.type : null;
    if (type0 === 'techstack') {
      throw new CheckUsageError(t('cli.use.businessOnly', { n1: nameArg }));
    }
  }

  const report = activateCombo(root, { business: nameArg, stacks: [] });
  // 兼容形态：use 报告保留 command:'use'（其余字段为超集）
  return { ...report, command: 'use' };
}

function offProfile(rootArg) {
  const root = validateRoot(rootArg);
  const base = { tool: 'engine-cli', command: 'off', version: require('../package.json').version, root, ts: new Date().toISOString() };

  let cleaned = 0;
  for (const r of mountsRecords(readActivation(root))) {
    if (r && r.dst && isWithinRoot(root, r.dst) && removeMounted(root, r.dst)) cleaned++;
  }
  const settingsFile = within(root, SETTINGS_REL);
  const settings = readJsonSafe(settingsFile).data || {};
  settings.env = settings.env || {};
  settings.env.ACTIVE_PROFILE = '';
  settings.env.ACTIVE_STACKS = '';
  writeFileAtomic(settingsFile, JSON.stringify(settings, null, 2) + '\n');
  const claudemd = rewriteBindingSection(root, { active: '', stacks: [], imports: [] });
  writeFileAtomic(within(root, MOUNTS_REL), JSON.stringify({
    apiVersion: 1, active: '', stacks: [], mounts: [], claudemd_imports: [],
    created_with: `engine-cli ${require('../package.json').version}`, ts: new Date().toISOString(),
  }, null, 2) + '\n');
  return { ...base, status: 'off', cleaned, claudemd, note: t('cli.off.doneNote') };
}

function syncMounts(rootArg) {
  const root = validateRoot(rootArg);
  const base = { tool: 'engine-cli', command: 'sync', version: require('../package.json').version, root, ts: new Date().toISOString() };
  const records = mountsRecords(readActivation(root));
  if (!records.length) {
    return { ...base, status: 'noop', note: t('cli.sync.noopNote') };
  }
  let updated = 0, changed = 0, relinked = 0, symlinkChecked = 0, unchanged = 0;
  const missing = []; // 源不存在的记录：跳过，已挂载的目标原样保留
  for (const r of records) {
    if (!r || !r.src || !r.dst) continue;
    if (!isWithinRoot(root, r.src) || !isWithinRoot(root, r.dst)) continue;
    // 先确认源在（项目仓或引擎根）再动目标：源缺失时先删后复制会删掉已挂载文件再抛错，留下半残状态
    const srcRel = canonicalSrc(root, r.src);
    const srcAbs = resolveAssetAbs(root, srcRel);
    if (!fs.existsSync(srcAbs)) { missing.push(r.src); continue; }
    if (r.mode === 'symlink') {
      symlinkChecked++;
      const dstAbs = within(root, r.dst);
      const st = fs.lstatSync(dstAbs, { throwIfNoEntry: false });
      if (!st || !st.isSymbolicLink()) {
        removeMounted(root, r.dst);
        try { fs.symlinkSync(srcAbs, dstAbs); relinked++; } catch { /* 保持缺失，交 doctor 报告 */ }
      }
      continue;
    }
    const before = fingerprintSafe(within(root, r.dst));
    const source = fingerprintSafe(srcAbs);
    // 内容已一致（换行符差异不算）就不重写：免得同步一次只是把项目文件的换行符翻一遍
    if (before.ok && source.ok && before.fp === source.fp) { unchanged++; continue; }
    removeMounted(root, r.dst);
    mountAsset(root, srcRel, r.dst, 'copy');
    const after = fingerprintSafe(within(root, r.dst));
    updated++;
    if (before.ok && after.ok && before.fp !== after.fp) changed++;
  }
  const partial = missing.length > 0;
  return { ...base, status: partial ? 'partial' : 'synced', updated, changed, relinked, symlinkChecked, unchanged,
    skipped: missing.length, missing,
    note: partial ? t('cli.sync.srcMissingNote', { n1: missing.length })
      : symlinkChecked && !updated ? t('cli.sync.symlinkNote')
      : !updated ? t('cli.sync.upToDateNote') : t('cli.sync.copyNote') };
}

// 目标仓的引擎版本——优先级：engine-manifest（分发版本）> engine/cli/package.json（复制模式）>
// mounts.created_with（插件模式项目仓，最近一次写状态的工具版本）。
// detail 版本带 source：manifest/cli = 仓内实装；created_with = 状态写入者（非实装，
// GUI 据此区分展示——插件模式项目仓由 GUI 当前引擎实际驱动）。
function readEngineVersionDetail(root) {
  try {
    const m = readEngineManifest(root);
    if (m.ok && m.data.engine && m.data.engine.version) return { version: m.data.engine.version, source: 'manifest' };
  } catch { /* 继续回退 */ }
  try {
    const pkg = JSON.parse(fs.readFileSync(within(root, path.join('engine', 'cli', 'package.json')), 'utf8'));
    if (pkg.version) return { version: pkg.version, source: 'cli' };
  } catch { /* 继续回退 */ }
  try {
    const mounts = readJsonSafe(within(root, MOUNTS_REL));
    const cw = mounts.data && mounts.data.created_with;
    const m = String(cw || '').match(/engine-cli\s+(\S+)/);
    return m ? { version: m[1], source: 'created_with' } : { version: null, source: null };
  } catch {
    return { version: null, source: null };
  }
}

function readEngineVersion(root) {
  return readEngineVersionDetail(root).version;
}

// 引擎清单（仓根 engine-manifest.json）：引擎根标记 + 手册逻辑名表 + 分发所有权（P1-2）
function readEngineManifest(root) {
  const r = readJsonSafe(within(root, 'engine-manifest.json'));
  if (!r.exists) return { exists: false, ok: false, data: null, error: null };
  if (r.error) return { exists: true, ok: false, data: null, error: r.error };
  const d = r.data;
  const problems = [];
  if (d.apiVersion !== 1) problems.push(t('cli.check.apiVersionUnsupported', { n1: d.apiVersion }));
  if (!d.engine || !d.engine.name) problems.push(t('cli.manifest.nameMissing'));
  if (!d.docs || typeof d.docs !== 'object') problems.push(t('cli.manifest.docsMissing'));
  if (!d.tools || !d.tools.cli) problems.push(t('cli.manifest.cliMissing'));
  return { exists: true, ok: problems.length === 0, data: d, error: problems.join('；') || null };
}

module.exports = { doctor, listProfiles, checkProfile, useProfile, activateCombo, offProfile, syncMounts, readManifests, readStackInventory, resolveStackDir, resolveStackFile, libraryRoot, engineSelfRoot, srcRootFor, readActivation, expectedMounts, expectedImports, resolveRoot, validateRoot, readEngineVersion, readEngineVersionDetail, readEngineManifest, RootError, CheckUsageError };
