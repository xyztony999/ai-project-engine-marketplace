'use strict';
// stack.js — 技术栈管理（/stack 命令族的确定性部分）：
//   list      本地栈 + 引擎随发栈（bundled）合并视图，含 ownership 分发标记与激活链占用
//   scaffold  引擎仓生成槽位化骨架 + ownership 登记（复用 gui/lib/stack-scaffold，新建即 check PASS）
//   adopt     项目内栈 → 引擎仓纳管（move 语义：原件移入项目仓 .archived/ 备份，单一事实源=引擎仓）
//   forget    逆向：引擎仓去登记 + 栈目录移入引擎仓 archived/（不删除）
// 语义与错误码（E-STK-4~8）：engine/design/stack-mgmt/00-decisions.md；栈契约：engine/03-extension-guide.md §4。

const fs = require('node:fs');
const path = require('node:path');
const core = require('./core');
const { t } = require('./i18n');

const EXCLUDE_DIRS = new Set(['node_modules', '.git', '.mimosa', 'dist']);
const STACKS_ERR = (code, message) => Object.assign(new Error(message), { code });

function stackErr(code, message) { throw STACKS_ERR(code, message); }

// ---- 引擎根定位 ----
// scaffold：定位即可（引擎仓自身建新栈是正当用法——GUI 栈向导同目标）
function locateEngineRoot() {
  const er = core.engineSelfRoot();
  if (!er) stackErr('E-STK-5', t('cli.stack.engineRootNotFound'));
  return path.resolve(er);
}
// adopt：额外拒绝引擎仓自身（项目→引擎仓的搬运在引擎仓跑无意义）
function requireEngineRoot(root) {
  const er = locateEngineRoot();
  if (er === path.resolve(root)) {
    stackErr('E-STK-5', t('cli.stack.adoptSelfRepo', { n1: er }));
  }
  return er;
}

// ---- 目录复制（排除清单与 pack 一致） ----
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

// ---- 目录归档（move 语义：先 rename，跨盘降级 copy+rm；绝不直接删除） ----
function archiveDir(srcAbs, dstAbs) {
  fs.mkdirSync(path.dirname(dstAbs), { recursive: true });
  try {
    fs.renameSync(srcAbs, dstAbs);
  } catch {
    copyDirDeep(srcAbs, dstAbs);
    fs.rmSync(srcAbs, { recursive: true, force: true });
  }
}

// ---- ownership.engine 登记/去登记（原子写，保持 2 空格 + 尾换行） ----
function upsertOwnership(engineRoot, entry, add) {
  const manifestPath = path.join(engineRoot, 'engine-manifest.json');
  const manifest = JSON.parse(fs.readFileSync(manifestPath, 'utf8'));
  if (!manifest.ownership || !Array.isArray(manifest.ownership.engine)) {
    stackErr('E-STK-8', t('cli.stack.ownershipMissing', { n1: manifestPath }));
  }
  const list = manifest.ownership.engine;
  const has = list.includes(entry);
  if (add && !has) list.push(entry);
  if (!add && has) list.splice(list.indexOf(entry), 1);
  const tmp = manifestPath + '.tmp';
  fs.writeFileSync(tmp, JSON.stringify(manifest, null, 2) + '\n');
  fs.renameSync(tmp, manifestPath);
  return { changed: add ? !has : has };
}

function ownershipHas(engineRoot, name) {
  try {
    const manifest = JSON.parse(fs.readFileSync(path.join(engineRoot, 'engine-manifest.json'), 'utf8'));
    return (manifest.ownership && manifest.ownership.engine || []).includes(`profiles/${name}/`);
  } catch { return false; }
}

// ---- 激活链占用检查：栈在链内（直选或被激活业务 depends） ----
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

const ts = () => new Date().toISOString().replace(/[:.]/g, '-');

// ---- stack list ----
function stackList(rootArg) {
  const root = core.validateRoot(rootArg);
  const act = core.readActivation(root);
  const manifests = core.readManifests(root);
  const er = core.engineSelfRoot();
  const stacks = [];
  for (const [name, m] of manifests) {
    const type = m.ok && m.manifest.profile && m.manifest.profile.type;
    if (type !== 'techstack') continue;
    const layers = (m.ok && m.manifest.stack && m.manifest.stack.layers) || [];
    stacks.push({
      name,
      ok: m.ok,
      source: m.bundled ? 'bundled' : 'local',
      distributed: er ? ownershipHas(er, name) : false,
      layers,
      inChain: chainUses(root, name) || undefined,
      ...(m.ok ? {} : { error: m.error }),
    });
  }
  stacks.sort((a, b) => a.source.localeCompare(b.source) || a.name.localeCompare(b.name));
  return {
    tool: 'engine-cli', command: 'stack list', version: require('../package.json').version,
    root, ts: new Date().toISOString(),
    activation: { active: act.settingsActive || null, stacks: act.settingsStacks },
    engineRoot: er,
    stacks,
  };
}

// ---- stack scaffold：引擎仓骨架 + ownership 登记 ----
function stackScaffold(rootArg, req) {
  const root = core.validateRoot(rootArg);
  const engineRoot = locateEngineRoot();
  const { validName, normalizeRequest, scaffoldStack } = require('../../gui/lib/stack-scaffold.js');
  const r = normalizeRequest({ name: req.name, title: req.title, layers: req.layers, requiresEnv: req.requiresEnv });
  if (fs.existsSync(path.join(engineRoot, 'profiles', r.name))) {
    stackErr('E-STK-6', t('cli.stack.scaffoldNameTaken', { n1: r.name, n2: r.name }));
  }
  scaffoldStack(engineRoot, r);
  const reg = upsertOwnership(engineRoot, `profiles/${r.name}/`, true);
  const check = core.checkProfile(engineRoot, r.name);
  return {
    tool: 'engine-cli', command: 'stack scaffold', version: require('../package.json').version,
    root, ts: new Date().toISOString(), engineRoot,
    status: 'scaffolded', name: r.name, title: r.title, layers: r.layers, requiresEnv: r.requiresEnv,
    ownershipRegistered: reg.changed ? 'registered' : 'already',
    check: { summary: check.summary, verdict: check.verdict },
    next: t('cli.stack.scaffoldNext'),
  };
}

// ---- stack adopt：项目内栈 → 引擎仓纳管（move） ----
function stackAdopt(rootArg, name) {
  const root = core.validateRoot(rootArg);
  if (!name || !/^[a-z][a-z0-9-]{1,31}$/.test(name)) stackErr('E-STK-4', t('cli.stack.badNamePattern', { n1: name }));
  const localDir = path.join(root, 'profiles', name);
  if (!fs.existsSync(path.join(localDir, 'profile.yaml'))) {
    stackErr('E-STK-4', t('cli.stack.adoptMissing', { n1: name }));
  }
  const m = core.readManifests(root).get(name);
  const type = m && m.ok && m.manifest.profile && m.manifest.profile.type;
  if (type !== 'techstack') stackErr('E-STK-4', t('cli.stack.adoptWrongType', { n1: name, n2: type || t('cli.stack.unknownType') }));
  const engineRoot = requireEngineRoot(root);
  if (fs.existsSync(path.join(engineRoot, 'profiles', name))) {
    stackErr('E-STK-6', t('cli.stack.adoptNameTaken', { n1: name, n2: name }));
  }
  const usedBy = chainUses(root, name);
  if (usedBy) {
    return {
      tool: 'engine-cli', command: 'stack adopt', version: require('../package.json').version,
      root, ts: new Date().toISOString(), status: 'refused',
      reason: t('cli.stack.adoptInUse', { n1: usedBy, n2: name }),
    };
  }
  copyDirDeep(localDir, path.join(engineRoot, 'profiles', name));
  const reg = upsertOwnership(engineRoot, `profiles/${name}/`, true);
  const archivedTo = path.join(root, '.archived', 'profiles', `${name}-${ts()}`);
  archiveDir(localDir, archivedTo);
  const check = core.checkProfile(engineRoot, name);
  return {
    tool: 'engine-cli', command: 'stack adopt', version: require('../package.json').version,
    root, ts: new Date().toISOString(), engineRoot, status: 'adopted', name,
    movedTo: path.join(engineRoot, 'profiles', name),
    archivedTo,
    ownershipRegistered: reg.changed ? 'registered' : 'already',
    check: { summary: check.summary, verdict: check.verdict },
    next: t('cli.stack.adoptDoneNote'),
  };
}

// ---- stack forget：引擎仓移除纳管（归档不删除） ----
function stackForget(rootArg, name) {
  const root = core.validateRoot(rootArg);
  if (!name || !/^[a-z][a-z0-9-]{1,31}$/.test(name)) stackErr('E-STK-7', t('cli.stack.badName', { n1: name }));
  const engineRoot = core.engineSelfRoot();
  if (!engineRoot) stackErr('E-STK-5', t('cli.stack.engineRootNotFoundShort'));
  const stackDir = path.join(engineRoot, 'profiles', name);
  if (!fs.existsSync(path.join(stackDir, 'profile.yaml'))) {
    stackErr('E-STK-7', t('cli.stack.forgetMissing', { n1: name }));
  }
  const usedBy = chainUses(root, name);
  if (usedBy) {
    return {
      tool: 'engine-cli', command: 'stack forget', version: require('../package.json').version,
      root, ts: new Date().toISOString(), status: 'refused',
      reason: t('cli.stack.forgetInUse', { n1: usedBy }),
    };
  }
  const wasRegistered = ownershipHas(engineRoot, name);
  if (wasRegistered) upsertOwnership(engineRoot, `profiles/${name}/`, false);
  const archivedTo = path.join(engineRoot, 'archived', `${name}-${ts()}`);
  archiveDir(stackDir, archivedTo);
  return {
    tool: 'engine-cli', command: 'stack forget', version: require('../package.json').version,
    root, ts: new Date().toISOString(), engineRoot, status: 'forgotten', name,
    archivedTo,
    ownershipRegistered: wasRegistered ? 'deregistered' : 'was-not-registered',
    next: t('cli.stack.forgetDoneNote'),
  };
}

module.exports = { stackList, stackScaffold, stackAdopt, stackForget };
