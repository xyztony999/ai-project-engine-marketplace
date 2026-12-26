'use strict';
// core.listProfiles + bin 薄壳（进程内调用 main(argv, io)，退出码为返回值）
// D-SM-17.2：本地库/注册表隔离（isolate-home 必须先于 bin/helper require）；库栈断言 origin='library'，
// legacy 旧引擎根才投影 origin='engine'；validateRoot 接受 engine-manifest.json 作为引擎根标志（R-1）。
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const core = require('../lib/core');
const bin = require('../bin/engine-cli.js');
const { mkRepo, write } = require('./helper');
const { home } = require('./isolate-home');

const LIB_DIR = path.join(home, '.ai-project-engine', 'stacks');

function seedLibraryStack(name, yamlText) {
  write(path.join(LIB_DIR, name, 'profile.yaml'), yamlText || `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: 库栈 ${name}
  depends: []

stack:
  layers: [backend]
`);
}

function runCli(argv) {
  const collected = { out: [], err: [] };
  const code = bin.main(argv, {
    out: (s) => collected.out.push(s),
    err: (s) => collected.err.push(s),
  });
  return { code, stdout: collected.out.join('\n'), stderr: collected.err.join('\n') };
}

test('list：健康仓 → 项目 profile + 本地库栈（origin=library）；legacy 旧引擎根才投影 origin=engine', () => {
  seedLibraryStack('lib-stack');
  const dir = mkRepo();
  const data = core.listProfiles(dir);
  const local = data.profiles.filter((p) => p.origin === 'project');
  assert.strictEqual(local.length, 2);
  const demo = data.profiles.find((p) => p.name === 'demo');
  const stack = data.profiles.find((p) => p.name === 'stack-a');
  assert.ok(demo.active && !demo.inStack);
  assert.strictEqual(demo.type, 'business');
  assert.deepStrictEqual(demo.depends, ['stack-a']);
  assert.ok(stack.inStack && !stack.active);
  assert.strictEqual(stack.type, 'techstack');
  assert.strictEqual(stack.selectableAsStack, true);
  // 本地用户栈库合并列出（origin=library、location=library）
  const lib = data.profiles.find((p) => p.name === 'lib-stack');
  assert.ok(lib, '本地库栈应列出');
  assert.strictEqual(lib.origin, 'library');
  assert.strictEqual(lib.location, 'library');
  assert.strictEqual(lib.selectableAsStack, true);

  // legacy（旧引擎根）只在旧引擎根夹具下投影 origin=engine
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-cli-legacy-'));
  write(path.join(er, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'er', version: '0.0.1' } }));
  write(path.join(er, 'profiles/legacy-stack/profile.yaml'), `apiVersion: 1
profile:
  name: legacy-stack
  type: techstack
  title: 旧内置栈
  depends: []
stack:
  layers: [backend]
`);
  const prev = process.env.APE_ENGINE_ROOT;
  process.env.APE_ENGINE_ROOT = er;
  try {
    const data2 = core.listProfiles(dir);
    const legacy = data2.profiles.find((p) => p.name === 'legacy-stack');
    assert.ok(legacy, '旧引擎根栈应回退列出');
    assert.strictEqual(legacy.origin, 'engine');
    assert.strictEqual(legacy.location, 'legacy');
    assert.ok(data2.profiles.every((p) => ['project', 'library', 'engine'].includes(p.origin)));
  } finally {
    if (prev === undefined) delete process.env.APE_ENGINE_ROOT; else process.env.APE_ENGINE_ROOT = prev;
  }
});

test('list：坏 manifest 不影响其余 profile 列出', () => {
  const dir = mkRepo();
  write(path.join(dir, 'profiles/bad/profile.yaml'), 'a:\n\tb: 1\n'); // tab → 解析报错
  const data = core.listProfiles(dir);
  const local = data.profiles.filter((p) => p.origin === 'project');
  assert.strictEqual(local.length, 3);
  const bad = data.profiles.find((p) => p.name === 'bad');
  assert.strictEqual(bad.parseOk, false);
  assert.ok(bad.parseError);
});

test('list：非引擎目录 → RootError（新文案含 engine-manifest.json）；.claude-only 与仅 manifest 根均列出 library', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'empty-'));
  let err = null;
  try { core.listProfiles(dir); } catch (e) { err = e; }
  assert.ok(err instanceof core.RootError);
  assert.ok(err.message.includes('不是项目仓或引擎根'), err.message);
  assert.ok(err.message.includes('engine-manifest.json'), err.message);

  // 只有 .claude/ 的轻仓：项目侧为空，本地库栈仍合并列出
  fs.mkdirSync(path.join(dir, '.claude'), { recursive: true });
  const data = core.listProfiles(dir);
  assert.strictEqual(data.profilesDirExists, false);
  assert.strictEqual(data.profiles.filter((p) => p.origin === 'project').length, 0);
  assert.ok(data.profiles.some((p) => p.origin === 'library' && p.name === 'lib-stack'));

  // 只放 engine-manifest.json 的目录：validateRoot 通过（R-1）、profilesDirExists=false、不抛
  const man = fs.mkdtempSync(path.join(os.tmpdir(), 'manifest-only-'));
  write(path.join(man, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'x', version: '0.0.1' } }));
  const data2 = core.listProfiles(man);
  assert.strictEqual(data2.profilesDirExists, false);
  assert.ok(data2.profiles.some((p) => p.origin === 'library'));
  // 仍缺项目的目录继续 RootError
  const none = fs.mkdtempSync(path.join(os.tmpdir(), 'none-'));
  assert.throws(() => core.listProfiles(none), core.RootError);
});

test('list：missingStacks 扫 settingsStacks / depends / mounts（安装后消失）', () => {
  const dir = mkRepo({ active: '', stacks: [] });
  // settingsStacks 直选不在清单的栈；mounts 记录引用 profiles/ghost-mount/...
  const settingsFile = path.join(dir, '.claude/settings.json');
  const s = JSON.parse(fs.readFileSync(settingsFile, 'utf8'));
  s.env.ACTIVE_STACKS = 'ghost-active';
  write(settingsFile, JSON.stringify(s, null, 2));
  const mountsFile = path.join(dir, '.claude/.profile-mounts.json');
  const mounts = JSON.parse(fs.readFileSync(mountsFile, 'utf8'));
  mounts.mounts = [{ layer: 'ghost-mount', src: 'profiles/ghost-mount/rules/g.md', dst: '.claude/rules/g.md', mode: 'copy' }];
  write(mountsFile, JSON.stringify(mounts, null, 2));

  const data = core.listProfiles(dir);
  const names = Object.fromEntries(data.missingStacks.map((m) => [m.name, m.why]));
  assert.deepStrictEqual(names['ghost-active'], ['active']);
  assert.ok(names['ghost-mount'] && names['ghost-mount'].includes('mounts'));
  assert.ok(data.missingStacks.every((m) => !m.name.startsWith('stack-a')));

  // depends 口径：demo depends [stack-a] 而项目/库/legacy 都无 stack-a（需 active business demo）
  const dir2 = mkRepo({ active: '', stacks: [] });
  fs.rmSync(path.join(dir2, 'profiles/stack-a'), { recursive: true, force: true });
  const s2file = path.join(dir2, '.claude/settings.json');
  const s2 = JSON.parse(fs.readFileSync(s2file, 'utf8'));
  s2.env.ACTIVE_PROFILE = 'demo';
  s2.env.ACTIVE_STACKS = '';
  write(s2file, JSON.stringify(s2, null, 2));
  const data2 = core.listProfiles(dir2);
  const dep = data2.missingStacks.find((m) => m.name === 'stack-a');
  assert.ok(dep && dep.why.includes('depends'), JSON.stringify(data2.missingStacks));

  // 库内安装后缺栈消失
  seedLibraryStack('ghost-active');
  const data3 = core.listProfiles(dir);
  assert.ok(!data3.missingStacks.some((m) => m.name === 'ghost-active'));
});

test('bin：doctor 健康仓 → 退出码 0，人类可读输出含判定行', () => {
  const dir = mkRepo();
  const r = runCli(['doctor', '--root', dir]);
  assert.strictEqual(r.code, 0);
  assert.ok(r.stdout.includes('判定: PASS'));
});

test('bin：doctor 漂移仓 → 退出码 2（FAIL）', () => {
  const dir = mkRepo();
  const s = JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8'));
  s.env.ACTIVE_PROFILE = 'other';
  write(path.join(dir, '.claude/settings.json'), JSON.stringify(s));
  const r = runCli(['doctor', '--root', dir]);
  assert.strictEqual(r.code, 2);
});

test('bin：doctor 旧版 mounts（无 apiVersion）→ 退出码 1（WARN）', () => {
  const dir = mkRepo();
  const mountsFile = path.join(dir, '.claude/.profile-mounts.json');
  const mounts = JSON.parse(fs.readFileSync(mountsFile, 'utf8'));
  delete mounts.apiVersion;
  write(mountsFile, JSON.stringify(mounts, null, 2));
  const r = runCli(['doctor', '--root', dir]);
  assert.strictEqual(r.code, 1);
});

test('bin：doctor --json → 可解析、字段齐全', () => {
  const dir = mkRepo();
  const r = runCli(['doctor', '--root', dir, '--json']);
  const report = JSON.parse(r.stdout);
  assert.strictEqual(report.tool, 'engine-cli');
  assert.strictEqual(report.command, 'doctor');
  assert.ok(Array.isArray(report.checks) && report.checks.length === 14);
  assert.ok(report.summary && report.activation);
  assert.ok(Array.isArray(report.activation.missingStacks));
});

test('bin：list --json → 可解析', () => {
  const dir = mkRepo();
  const data = JSON.parse(runCli(['list', '--root', dir, '--json']).stdout);
  assert.strictEqual(data.command, 'list');
  assert.strictEqual(data.profiles.filter((p) => p.origin === 'project').length, 2);
});

test('bin：--version / help / 未知命令 / 缺 --root 值 → 0 / 0 / 3 / 3', () => {
  assert.match(runCli(['--version']).stdout, /^\d+\.\d+\.\d+\.\d+$/);
  assert.strictEqual(runCli(['help']).code, 0);
  assert.strictEqual(runCli(['frobnicate']).code, 3);
  assert.strictEqual(runCli(['doctor', '--root']).code, 3);
});

test('版本一致性：cli/manifest/gui 三处声明同步（防再犯——created_with 取 cli 版本）', () => {
  const cliPkg = require('../package.json');
  const manifest = require('../../../engine-manifest.json');
  const guiPkg = require('../../gui/package.json');
  assert.strictEqual(cliPkg.version, manifest.engine.version,
    `engine/cli/package.json(${cliPkg.version}) 与 engine-manifest(${manifest.engine.version}) 不同步——created_with 将写出旧版本号`);
  assert.strictEqual(guiPkg.version, manifest.engine.version,
    `engine/gui/package.json(${guiPkg.version}) 与 engine-manifest(${manifest.engine.version}) 不同步`);
});
