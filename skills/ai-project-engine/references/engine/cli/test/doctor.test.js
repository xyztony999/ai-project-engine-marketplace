'use strict';
// core.doctor：健康态 + 各类漂移态对账
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const core = require('../lib/core');
const { mkRepo, write, RULE_V1 } = require('./helper');

const byId = (report, id) => report.checks.find((c) => c.id === id);
const readMounts = (dir) => JSON.parse(fs.readFileSync(path.join(dir, '.claude/.profile-mounts.json'), 'utf8'));
const writeMounts = (dir, data) => write(path.join(dir, '.claude/.profile-mounts.json'), JSON.stringify(data, null, 2));
const readSettings = (dir) => JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8'));
const writeSettings = (dir, data) => write(path.join(dir, '.claude/settings.json'), JSON.stringify(data, null, 2));

test('健康态（copy 挂载，双记录一致）→ PASS，全部检查 pass', () => {
  const dir = mkRepo();
  const report = core.doctor(dir);
  assert.strictEqual(report.verdict, 'PASS');
  assert.strictEqual(report.summary.fail, 0);
  assert.strictEqual(report.summary.warn, 0);
  assert.strictEqual(report.activation.active, 'demo');
  assert.strictEqual(report.activation.recordCount, 2);
  for (const c of report.checks) assert.strictEqual(c.status, 'pass', `${c.id} 应为 pass：${c.detail}`);
});

test('纯引擎态（未激活）→ PASS', () => {
  const dir = mkRepo({ active: '' });
  const report = core.doctor(dir);
  assert.strictEqual(report.verdict, 'PASS');
  assert.strictEqual(report.activation.active, '');
});

test('settings 与 mounts 的 active 不一致 → D-03 FAIL', () => {
  const dir = mkRepo();
  const s = readSettings(dir);
  s.env.ACTIVE_PROFILE = 'other';
  writeSettings(dir, s);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-03').status, 'fail');
  assert.strictEqual(report.verdict, 'FAIL');
});

test('stacks 不一致（settings 侧被改）→ D-04 FAIL', () => {
  const dir = mkRepo();
  const s = readSettings(dir);
  s.env.ACTIVE_STACKS = '';
  writeSettings(dir, s);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-04').status, 'fail');
});

test('copy 内容漂移（挂载副本被手改）→ D-11 FAIL', () => {
  const dir = mkRepo();
  fs.appendFileSync(path.join(dir, '.claude/rules/r.md'), '手工追加\n');
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-11').status, 'fail');
  assert.ok(byId(report, 'D-11').detail.includes('内容与源不一致'));
});

test('目录型挂载内容漂移 → D-11 FAIL', () => {
  const dir = mkRepo();
  write(path.join(dir, '.claude/skills/sk-a/EXTRA.md'), '多余文件\n');
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-11').status, 'fail');
});

test('仅换行符不同（LF 源 / CRLF 副本）→ D-11 PASS；二进制文件里的 CRLF 不归一', () => {
  const dir = mkRepo();
  fs.writeFileSync(path.join(dir, '.claude/rules/r.md'), RULE_V1.replace(/\n/g, '\r\n'));
  assert.strictEqual(byId(core.doctor(dir), 'D-11').status, 'pass');
  // 含 NUL 的按二进制逐字节比：源与副本只差一个 CR 也算漂移
  const bin = Buffer.from([0x41, 0x00, 0x0d, 0x0a, 0x42]);
  fs.writeFileSync(path.join(dir, 'profiles/stack-a/rules/r.md'), bin);
  fs.writeFileSync(path.join(dir, '.claude/rules/r.md'), Buffer.from([0x41, 0x00, 0x0a, 0x42]));
  assert.strictEqual(byId(core.doctor(dir), 'D-11').status, 'fail');
});

test('dst 缺失（挂载被删）→ D-09 FAIL', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, '.claude/skills/sk-a'), { recursive: true });
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-09').status, 'fail');
});

test('src 缺失 + stale 记录（指向已移除 profile）→ D-08/D-12 FAIL', () => {
  const dir = mkRepo();
  const mounts = readMounts(dir);
  mounts.mounts.push({ src: 'profiles/gone/rules/x.md', dst: '.claude/rules/x.md', mode: 'copy' });
  writeMounts(dir, mounts);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-08').status, 'fail');
  assert.strictEqual(byId(report, 'D-12').status, 'fail');
  assert.ok(byId(report, 'D-12').detail.includes('stale'));
});

test('期望挂载缺记录（记录漏登一条）→ D-12 FAIL', () => {
  const dir = mkRepo();
  const mounts = readMounts(dir);
  mounts.mounts = mounts.mounts.filter((r) => !r.src.endsWith('r.md'));
  writeMounts(dir, mounts);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-12').status, 'fail');
  assert.ok(byId(report, 'D-12').detail.includes('缺记录'));
});

test('记录形状不合法（mode 缺失/dst 越界）→ D-07 FAIL', () => {
  const dir = mkRepo();
  const mounts = readMounts(dir);
  mounts.mounts[0].mode = 'hardlink';
  mounts.mounts[1].dst = '../outside';
  writeMounts(dir, mounts);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-07').status, 'fail');
  assert.ok(byId(report, 'D-07').detail.includes('mode'));
  assert.ok(byId(report, 'D-07').detail.includes('越出仓库根'));
});

test('CLAUDE.md 注入行缺失 → D-13 FAIL', () => {
  const dir = mkRepo();
  const md = fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8').replace('@profiles/demo/CLAUDE.md\n', '');
  fs.writeFileSync(path.join(dir, 'CLAUDE.md'), md);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-13').status, 'fail');
  assert.ok(byId(report, 'D-13').detail.includes('缺失注入行'));
});

test('CLAUDE.md 残留非激活 profile 注入行 → D-13 FAIL', () => {
  const dir = mkRepo({ active: '' });
  const md = fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8')
    .replace('当前激活：无（纯引擎态）', '当前激活：无（纯引擎态）\n\n@profiles/demo/CLAUDE.md');
  fs.writeFileSync(path.join(dir, 'CLAUDE.md'), md);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-13').status, 'fail');
  assert.ok(byId(report, 'D-13').detail.includes('纯引擎态'));
});

test('旧式 profile 内相对 src 记录 → canonicalSrc 归一后 PASS（LLM 手写时代兼容）', () => {
  const dir = mkRepo();
  const mounts = readMounts(dir);
  mounts.mounts = [
    { src: 'rules/r.md', dst: '.claude/rules/r.md', mode: 'copy' },
    { src: 'skills/sk-a', dst: '.claude/skills/sk-a', mode: 'copy' },
  ];
  writeMounts(dir, mounts);
  const report = core.doctor(dir);
  assert.strictEqual(report.verdict, 'PASS', JSON.stringify(report.checks.filter((c) => c.status !== 'pass')));
});

test('缺 apiVersion 的旧版 mounts 文件 → D-02 WARN，整体 WARN', () => {
  const dir = mkRepo();
  const mounts = readMounts(dir);
  delete mounts.apiVersion;
  writeMounts(dir, mounts);
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-02').status, 'warn');
  assert.strictEqual(report.verdict, 'WARN');
});

test('mounts 文件 JSON 损坏 → D-01 FAIL', () => {
  const dir = mkRepo();
  write(path.join(dir, '.claude/.profile-mounts.json'), '{ broken');
  const report = core.doctor(dir);
  assert.strictEqual(byId(report, 'D-01').status, 'fail');
  assert.strictEqual(report.verdict, 'FAIL');
});

test('D-14 引擎清单：健康 pass / 插件模式 pass / 复制模式与无信号 warn / 坏清单 fail', () => {
  const ok = mkRepo();
  assert.strictEqual(byId(core.doctor(ok), 'D-14').status, 'pass');
  assert.ok(byId(core.doctor(ok), 'D-14').detail.includes('0.0.1'));

  // 插件模式：无根清单 + mounts.created_with 带版本 → pass（清单随引擎 payload，修复历史一律 warn 的误报）
  const plugin = mkRepo();
  fs.rmSync(path.join(plugin, 'engine-manifest.json'));
  const pm = readMounts(plugin);
  pm.created_with = 'engine-cli 0.5.1';
  writeMounts(plugin, pm);
  const rp = core.doctor(plugin);
  assert.strictEqual(byId(rp, 'D-14').status, 'pass');
  assert.ok(byId(rp, 'D-14').detail.includes('插件模式'));
  assert.ok(byId(rp, 'D-14').detail.includes('0.5.1'));

  // 复制模式：无根清单 + 仓内 engine/cli 实装（{engine.*} 槽位解析依赖清单）→ warn 补齐建议
  const copy = mkRepo();
  fs.rmSync(path.join(copy, 'engine-manifest.json'));
  write(path.join(copy, 'engine/cli/package.json'), JSON.stringify({ name: 'engine-cli', version: '1.2.3' }));
  const rc = core.doctor(copy);
  assert.strictEqual(byId(rc, 'D-14').status, 'warn');
  assert.ok(byId(rc, 'D-14').detail.includes('补齐'));

  // 无版本信号（夹具 created_with 无版本号）：保持 warn
  const missing = mkRepo();
  fs.rmSync(path.join(missing, 'engine-manifest.json'));
  const r2 = core.doctor(missing);
  assert.strictEqual(byId(r2, 'D-14').status, 'warn');
  assert.strictEqual(r2.verdict, 'WARN');

  const bad = mkRepo();
  write(path.join(bad, 'engine-manifest.json'), '{"apiVersion": 9}');
  assert.strictEqual(byId(core.doctor(bad), 'D-14').status, 'fail');
});

test('D-05 缺栈（本地栈库未安装）→ FAIL 且带 stack install 引导；activation.missingStacks 列出', () => {
  const dir = mkRepo({ active: '', stacks: [] });
  fs.rmSync(path.join(dir, 'profiles/stack-a'), { recursive: true, force: true });
  const s = readSettings(dir);
  s.env.ACTIVE_PROFILE = 'demo';
  s.env.ACTIVE_STACKS = 'stack-a';
  writeSettings(dir, s);
  const report = core.doctor(dir);
  const d05 = byId(report, 'D-05');
  assert.strictEqual(d05.status, 'fail');
  assert.ok(d05.detail.includes('stack install stack-a'), d05.detail);
  assert.ok(report.activation.missingStacks.some((m) => m.name === 'stack-a' && m.why.includes('depends')));
});

test('D-08 源缺失文案带 stack install 引导（旧引擎根/库内都没有该栈资产）', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true });
  const report = core.doctor(dir);
  const d08 = byId(report, 'D-08');
  assert.strictEqual(d08.status, 'fail');
  assert.ok(d08.detail.includes('stack install'), d08.detail);
});

test('symlink 模式：形态与指向正确 → PASS（环境不支持符号链接时跳过）', { skip: (() => {
  try {
    const probe = path.join(fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'sym-')), 'p');
    fs.symlinkSync(probe + '-target', probe);
    return false;
  } catch { return '环境不支持符号链接'; }
})() }, () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, '.claude/skills/sk-a'), { recursive: true });
  fs.symlinkSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), path.join(dir, '.claude/skills/sk-a'));
  const mounts = readMounts(dir);
  mounts.mounts[1].mode = 'symlink';
  writeMounts(dir, mounts);
  const report = core.doctor(dir);
  assert.strictEqual(report.verdict, 'PASS');
  // 断开指向 → D-10 FAIL
  fs.rmSync(path.join(dir, '.claude/skills/sk-a'));
  fs.symlinkSync(path.join(dir, 'profiles/stack-a/skills/WRONG'), path.join(dir, '.claude/skills/sk-a'));
  const report2 = core.doctor(dir);
  assert.strictEqual(byId(report2, 'D-10').status, 'fail');
});
