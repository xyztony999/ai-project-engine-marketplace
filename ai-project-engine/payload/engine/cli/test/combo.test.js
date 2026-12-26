'use strict';
// 组合激活（engine-gui-redesign 01 §4.2 / 02 §3.5）：纯栈态 / 业务⊕直选叠加 / E-CMB 参数族 / D-05·D-06 三态与包含
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const core = require('../lib/core');
const bin = require('../bin/engine-cli.js');
const { mkRepo, write } = require('./helper');
const { home } = require('./isolate-home');

const LIB_DIR = path.join(home, '.ai-project-engine', 'stacks');

const readJson = (dir, rel) => JSON.parse(fs.readFileSync(path.join(dir, rel), 'utf8'));

const STACK_B_YAML = `apiVersion: 1
profile:
  name: stack-b
  type: techstack
  title: 测试栈 B（直选）
  depends: []

stack:
  layers: [backend]

assets:
  rules:
    - rules/sb.md
`;

function addStackB(dir) {
  write(path.join(dir, 'profiles/stack-b/profile.yaml'), STACK_B_YAML);
  write(path.join(dir, 'profiles/stack-b/rules/sb.md'), '# sb\n栈 B 规则\n');
}

function runCli(argv) {
  const collected = { out: [], err: [] };
  const code = bin.main(argv, {
    out: (s) => collected.out.push(s),
    err: (s) => collected.err.push(s),
  });
  return { code, stdout: collected.out.join('\n'), stderr: collected.err.join('\n') };
}

test('activateCombo：纯栈激活 → ACTIVE_PROFILE 空 + 栈挂载 + CLAUDE.md 纯栈态 + doctor 全绿', () => {
  const dir = mkRepo({ active: '' });
  const r = core.activateCombo(dir, { business: null, stacks: ['stack-a'] });
  assert.strictEqual(r.status, 'activated');
  assert.deepStrictEqual(r.chain, ['stack-a']);
  assert.deepStrictEqual(r.combo, { business: null, stacks: ['stack-a'] });
  const mounts = readJson(dir, '.claude/.profile-mounts.json');
  assert.strictEqual(mounts.active, '');
  assert.deepStrictEqual(mounts.stacks, ['stack-a']);
  assert.strictEqual(mounts.mounts.length, 2);
  const settings = readJson(dir, '.claude/settings.json');
  assert.strictEqual(settings.env.ACTIVE_PROFILE, '');
  assert.strictEqual(settings.env.ACTIVE_STACKS, 'stack-a');
  const md = fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8');
  assert.ok(md.includes('无业务（纯栈态），技术栈：stack-a'));
  const d = core.doctor(dir);
  assert.strictEqual(d.verdict, 'PASS', JSON.stringify(d.checks.filter((c) => c.status !== 'pass')));
  // D-05/D-06 纯栈态判定
  const d05 = d.checks.find((c) => c.id === 'D-05');
  const d06 = d.checks.find((c) => c.id === 'D-06');
  assert.ok(d05.detail.includes('纯栈态'));
  assert.ok(d06.detail.includes('纯栈态'));
});

test('activateCombo：业务 + 直选叠加 → depends 在前 ⊕ 直选增量（保序去重），D-06 判包含叠加', () => {
  const dir = mkRepo({ active: '' });
  addStackB(dir);
  const r = core.activateCombo(dir, { business: 'demo', stacks: ['stack-b'] });
  assert.strictEqual(r.status, 'activated');
  assert.deepStrictEqual(r.chain, ['stack-a', 'stack-b', 'demo']); // stack-a 来自 depends 在前
  assert.strictEqual(readJson(dir, '.claude/.profile-mounts.json').stacks.length, 2);
  assert.ok(fs.existsSync(path.join(dir, '.claude/rules/sb.md')));
  const d = core.doctor(dir);
  assert.strictEqual(d.verdict, 'PASS', JSON.stringify(d.checks.filter((c) => c.status !== 'pass')));
  const d06 = d.checks.find((c) => c.id === 'D-06');
  assert.strictEqual(d06.status, 'pass');
  assert.ok(d06.detail.includes('直选叠加'), d06.detail);
});

test('activateCombo：直选栈与 depends 重复 → 去重保序，幂等重跑一致', () => {
  const dir = mkRepo({ active: '' });
  const r1 = core.activateCombo(dir, { business: 'demo', stacks: ['stack-a'] }); // stack-a 双来源
  assert.deepStrictEqual(r1.chain, ['stack-a', 'demo']);
  const r2 = core.activateCombo(dir, { business: 'demo', stacks: ['stack-a'] });
  assert.strictEqual(r2.status, 'activated');
  assert.strictEqual(r2.cleaned, r1.mountsRaw.length);
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('activateCombo：E-CMB 参数族（4/1/2/3）', () => {
  const dir = mkRepo();
  addStackB(dir);
  assert.throws(() => core.activateCombo(dir, { business: null, stacks: [] }), /E-CMB-4/);
  assert.throws(() => core.activateCombo(dir, { business: 'stack-a', stacks: [] }), /E-CMB-1/);
  assert.throws(() => core.activateCombo(dir, { business: null, stacks: ['demo'] }), /E-CMB-2/);
  assert.throws(() => core.activateCombo(dir, { business: 'demo', stacks: ['demo'] }), /E-CMB-2/);
  assert.throws(() => core.activateCombo(dir, { business: null, stacks: ['stack-a', 'stack-a'] }), /E-CMB-3/);
  // 参数错误零变更
  assert.strictEqual(JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8')).env.ACTIVE_PROFILE, 'demo');
});

test('activateCombo：不存在的 business → refused（C-01 FAIL 门禁，零变更）', () => {
  const dir = mkRepo();
  const r = core.activateCombo(dir, { business: 'nope', stacks: [] });
  assert.strictEqual(r.status, 'refused');
  assert.strictEqual(r.verdict, 'FAIL');
  assert.ok(r.checks.some((c) => c.id === 'C-01' && c.status === 'fail'));
  assert.strictEqual(JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8')).env.ACTIVE_PROFILE, 'demo');
});

test('activateCombo：本地库 fixture 栈纯栈激活 → 挂载经 srcRootFor 解析到本地库，doctor 全绿', () => {
  const name = 'combo-lib-stack';
  write(path.join(LIB_DIR, name, 'profile.yaml'), `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: 本地库组合栈
  depends: []

stack:
  layers: [backend]

assets:
  rules:
    - rules/cl.md
`);
  write(path.join(LIB_DIR, name, 'rules/cl.md'), '# combo lib rule\n');
  const dir = mkRepo({ active: '' });
  const libEntry = core.listProfiles(dir).profiles.find((p) => p.name === name);
  assert.ok(libEntry);
  assert.strictEqual(libEntry.origin, 'library');
  assert.strictEqual(libEntry.location, 'library');
  const r = core.activateCombo(dir, { business: null, stacks: [name] });
  assert.strictEqual(r.status, 'activated');
  assert.ok(r.mountsRaw.length >= 1, '库栈应带 assets 挂载');
  assert.strictEqual(fs.readFileSync(path.join(dir, '.claude/rules/cl.md'), 'utf8'), '# combo lib rule\n');
  assert.deepStrictEqual(r.missingStacks, []);
  const d = core.doctor(dir);
  assert.strictEqual(d.verdict, 'PASS', JSON.stringify(d.checks.filter((c) => c.status !== 'pass')));
});

test('activateCombo：引用未安装栈 → 门禁 refused 且报告带 missingStacks', () => {
  const dir = mkRepo({ active: '' });
  const r = core.activateCombo(dir, { business: null, stacks: ['ghost-stack'] });
  assert.strictEqual(r.status, 'refused');
  assert.ok(Array.isArray(r.missingStacks) && r.missingStacks.includes('ghost-stack'));
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('bin：use --stacks 纯栈形态 → 退出码 0，输出含组合信息；use --stacks --with 业务叠加', () => {
  const dir = mkRepo({ active: '' });
  addStackB(dir);
  const r1 = runCli(['use', '--stacks', 'stack-a', '--root', dir]);
  assert.strictEqual(r1.code, 0, r1.stderr);
  assert.ok(r1.stdout.includes('business=∅'));
  assert.ok(r1.stdout.includes('stacks=[stack-a]'));
  const r2 = runCli(['use', '--stacks', 'stack-b', '--with', 'demo', '--root', dir]);
  assert.strictEqual(r2.code, 0, r2.stderr);
  assert.deepStrictEqual(readJson(dir, '.claude/.profile-mounts.json').stacks, ['stack-a', 'stack-b']);
  assert.strictEqual(readJson(dir, '.claude/.profile-mounts.json').active, 'demo');
});

test('doctor：业务态缺 depends 栈 → D-06 warn（提示组合激活重跑）', () => {
  const dir = mkRepo({ active: '', stacks: [] });
  addStackB(dir);
  // 手工构造：激活 demo 但 stacks 只有 stack-b（缺 depends 的 stack-a）
  core.activateCombo(dir, { business: null, stacks: ['stack-b'] });
  const settings = readJson(dir, '.claude/settings.json');
  settings.env.ACTIVE_PROFILE = 'demo';
  write(path.join(dir, '.claude/settings.json'), JSON.stringify(settings));
  const d = core.doctor(dir);
  const d06 = d.checks.find((c) => c.id === 'D-06');
  assert.strictEqual(d06.status, 'warn');
  assert.ok(d06.detail.includes('depends 中未激活：stack-a'));
  assert.ok(d06.detail.includes('组合激活重跑'));
});
