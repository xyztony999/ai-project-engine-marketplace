'use strict';
// core.listProfiles + bin 薄壳（进程内调用 main(argv, io)，退出码为返回值）
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const core = require('../lib/core');
const bin = require('../bin/engine-cli.js');
const { mkRepo, write } = require('./helper');

function runCli(argv) {
  const collected = { out: [], err: [] };
  const code = bin.main(argv, {
    out: (s) => collected.out.push(s),
    err: (s) => collected.err.push(s),
  });
  return { code, stdout: collected.out.join('\n'), stderr: collected.err.join('\n') };
}

test('list：健康仓 → 业务/栈两行，激活标记正确；引擎随发栈合并列出（origin 标注）', () => {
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
  // 引擎随发栈（bundled 回退合并）必须出现在清单且 origin=engine（engine-gui-redesign 02 §3.4）
  const bundled = data.profiles.filter((p) => p.origin === 'engine');
  assert.ok(bundled.length >= 1);
  assert.ok(bundled.every((p) => p.type === 'techstack' && p.selectableAsStack === true));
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

test('list：引擎仓但无 profiles/ → profilesDirExists=false；非引擎目录 → RootError', () => {
  const dir = fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'empty-'));
  // 无 .claude/ 与 profiles/ → 拒绝（root 锚定校验）
  assert.throws(() => core.listProfiles(dir), core.RootError);
  fs.mkdirSync(path.join(dir, '.claude'), { recursive: true });
  const data = core.listProfiles(dir);
  assert.strictEqual(data.profilesDirExists, false);
  // 本仓 profile 为空；引擎随发栈仍合并列出（.claude/-only 轻仓可直选引擎栈）
  assert.strictEqual(data.profiles.filter((p) => p.origin === 'project').length, 0);
  assert.ok(data.profiles.some((p) => p.origin === 'engine'));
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
});

test('bin：list --json → 可解析', () => {
  const dir = mkRepo();
  const data = JSON.parse(runCli(['list', '--root', dir, '--json']).stdout);
  assert.strictEqual(data.command, 'list');
  assert.strictEqual(data.profiles.filter((p) => p.origin === 'project').length, 2);
});

test('bin：--version / help / 未知命令 / 缺 --root 值 → 0 / 0 / 3 / 3', () => {
  assert.match(runCli(['--version']).stdout, /^\d+\.\d+\.\d+$/);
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
