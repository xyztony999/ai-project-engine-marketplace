'use strict';
// release 命令（引擎仓发版助手）单测：只服务引擎仓两条版本线（engine / client）。
const test = require('node:test');
const nodeAssert = require('node:assert');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const rel = require('../lib/release');
const bin = require('../bin/engine-cli.js');

function write(dir, relPath, content) {
  const p = path.join(dir, relPath);
  fs.mkdirSync(path.dirname(p), { recursive: true });
  fs.writeFileSync(p, content);
  return p;
}
function gitRun(dir, args) {
  const r = spawnSync('git', args, { cwd: dir, encoding: 'utf8' });
  if (r.status !== 0) throw new Error(`git ${args.join(' ')}: ${r.stderr}`);
  return r.stdout.trim();
}
function mkEngineRepo() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-rel-'));
  write(dir, 'engine-manifest.json', JSON.stringify({ apiVersion: 1, engine: { name: 'ai-project-engine', version: '1.2612.0' } }, null, 2) + '\n');
  write(dir, 'engine/cli/package.json', JSON.stringify({ name: 'ai-project-engine-cli', version: '1.2612.0' }, null, 2) + '\n');
  write(dir, 'engine/gui/package.json', JSON.stringify({ name: 'ai-project-engine-gui', version: '1.2612.0' }, null, 2) + '\n');
  write(dir, 'engine/gui-winui/EngineGuiWinUI.csproj', '<Project>\n  <PropertyGroup>\n    <Version>1.2612.0</Version>\n  </PropertyGroup>\n</Project>\n');
  write(dir, '.github/workflows/publish-marketplace.yml', 'name: publish-marketplace\n');
  write(dir, '.claude/skills/.keep', '');
  write(dir, 'RELEASING.md', [
    '# 发版规定',
    '> 适用范围：ai-project-engine（引擎本体、统一插件市场、WinUI 桌面客户端）。',
    '- 当前基线：`1.2612.0`（此前 1.0.0 ~ 1.2.2 是语义化旧规则下的版本号）',
    '- 当前基线：`1.2612.0`（客户端独立版本线从 1.2.0 起）',
  ].join('\n') + '\n');
  write(dir, 'README.md', [
    '![engine](https://img.shields.io/badge/engine-1.2612.0-blue)',
    '![client](https://img.shields.io/badge/client-1.2612.0-blue)',
    'engine `v*` (plugins & marketplace, current baseline `1.2612.0`) and desktop',
    'client `client-v*` (current baseline `1.2612.0`).',
    '- **引擎**：`1.2612.0`（三处同步）',
    '- **桌面客户端**：`1.2612.0`（csproj）',
  ].join('\n') + '\n');
  write(dir, 'README.en.md', [
    '![engine](https://img.shields.io/badge/engine-1.2612.0-blue)',
    '![client](https://img.shields.io/badge/client-1.2612.0-blue)',
    'engine `v*` (plugins & marketplace, current baseline `1.2612.0`) and desktop',
    'client `client-v*` (current baseline `1.2612.0`).',
  ].join('\n') + '\n');
  gitRun(dir, ['init', '-q']);
  gitRun(dir, ['config', 'user.name', 't']);
  gitRun(dir, ['config', 'user.email', 't@example.invalid']);
  gitRun(dir, ['add', '-A']);
  gitRun(dir, ['commit', '-q', '-m', 'init']);
  return dir;
}
const read = (dir, relPath) => fs.readFileSync(path.join(dir, relPath), 'utf8');

test('release：非引擎仓一律拒绝（普通目录 / 别的 manifest / 缺发布工作流 / RELEASING 不是引擎版）', () => {
  const plain = fs.mkdtempSync(path.join(os.tmpdir(), 'rel-plain-'));
  nodeAssert.strictEqual(rel.planRelease(plain, { line: 'engine' }).code, 'notEngine');
  const other = mkEngineRepo();
  write(other, 'engine-manifest.json', JSON.stringify({ apiVersion: 1, engine: { name: 'other-engine', version: '1.2612.0' } }));
  nodeAssert.strictEqual(rel.planRelease(other, { line: 'engine' }).code, 'notEngine');
  const noFlow = mkEngineRepo();
  fs.rmSync(path.join(noFlow, '.github/workflows/publish-marketplace.yml'));
  nodeAssert.strictEqual(rel.planRelease(noFlow, { line: 'engine' }).code, 'notEngine');
  const projPolicy = mkEngineRepo();
  write(projPolicy, 'RELEASING.md', '# 发版规定\n\n> 这是本项目的发版规定（推送 main 即部署）。\n');
  nodeAssert.strictEqual(rel.planRelease(projPolicy, { line: 'engine' }).code, 'notEngine');
  nodeAssert.strictEqual(rel.planRelease(mkEngineRepo(), { line: 'vue' }).code, 'line');
});

test('release：版本号解析与下一版号（同月小修复 D+1 / --feature C+1 / 跨月归 1.0 / 年月倒退 / 非法格式）', () => {
  nodeAssert.deepStrictEqual(rel.parseVersion('1.2612.3'), { major: 1, yymm: '2612', feature: 3, fix: 0, fourPart: false });
  nodeAssert.deepStrictEqual(rel.parseVersion('1.2612.3.1'), { major: 1, yymm: '2612', feature: 3, fix: 1, fourPart: true });
  nodeAssert.strictEqual(rel.parseVersion('1.2.3'), null);
  nodeAssert.strictEqual(rel.parseVersion('1.2613.0.0'), null); // 13 月
  nodeAssert.strictEqual(rel.parseVersion('1.2612'), null);
  nodeAssert.strictEqual(rel.parseVersion('1.2612.3.1.2'), null);
  nodeAssert.strictEqual(rel.nextVersion('1.2612.3', new Date(2026, 11, 21)).version, '1.2612.3.1'); // 旧三段起：D+1
  nodeAssert.strictEqual(rel.nextVersion('1.2612.3.1', new Date(2026, 11, 21)).version, '1.2612.3.2');
  nodeAssert.strictEqual(rel.nextVersion('1.2612.3.1', new Date(2026, 11, 21), { feature: true }).version, '1.2612.4.0');
  nodeAssert.strictEqual(rel.nextVersion('1.2612.3.1', new Date(2027, 0, 5)).version, '1.2701.1.0');
  nodeAssert.strictEqual(rel.nextVersion('1.2612.4.0', new Date(2027, 0, 5)).version, '1.2701.1.0');
  nodeAssert.strictEqual(rel.nextVersion('1.2612.3.1', new Date(2026, 10, 30)).error, 'month-earlier');
});

test('release engine：计划不改文件；--set 指定四段；--feature；三处不一致/脏工作区/tag 已存在分别报错', () => {
  const dir = mkEngineRepo();
  const plan = rel.planRelease(dir, { line: 'engine', date: new Date(2026, 11, 21) });
  nodeAssert.strictEqual(plan.ok, true);
  nodeAssert.strictEqual(plan.next, '1.2612.0.1');
  nodeAssert.strictEqual(plan.kind, 'fix');
  nodeAssert.strictEqual(plan.tag, 'v1.2612.0.1');
  nodeAssert.strictEqual(plan.edits.length, 8);
  nodeAssert.ok(read(dir, 'engine-manifest.json').includes('"version": "1.2612.0"'), '干跑不得改文件');

  const feat = rel.planRelease(dir, { line: 'engine', date: new Date(2026, 11, 21), feature: true });
  nodeAssert.strictEqual(feat.ok, true);
  nodeAssert.strictEqual(feat.next, '1.2612.1.0');
  nodeAssert.strictEqual(feat.kind, 'feature');
  nodeAssert.strictEqual(feat.tag, 'v1.2612.1.0');

  nodeAssert.strictEqual(rel.planRelease(dir, { line: 'engine', set: '2.2701.9.0' }).next, '2.2701.9.0');
  nodeAssert.strictEqual(rel.planRelease(dir, { line: 'engine', set: '1.2612.9' }).code, 'setInvalid', '新版本必须四段');
  nodeAssert.strictEqual(rel.planRelease(dir, { line: 'engine', set: '1.2.3' }).code, 'setInvalid');
  nodeAssert.strictEqual(rel.planRelease(dir, { line: 'engine', date: new Date(2026, 9, 1) }).code, 'monthEarlier');

  const dirty = mkEngineRepo();
  write(dirty, 'scratch.txt', 'x');
  nodeAssert.strictEqual(rel.planRelease(dirty, { line: 'engine' }).code, 'dirty');

  const tagged = mkEngineRepo();
  gitRun(tagged, ['tag', 'v1.2612.0.1']);
  nodeAssert.strictEqual(rel.planRelease(tagged, { line: 'engine' }).code, 'tagExists');

  const mm = mkEngineRepo();
  write(mm, 'engine/gui/package.json', JSON.stringify({ name: 'ai-project-engine-gui', version: '1.2612.9' }, null, 2) + '\n');
  gitRun(mm, ['add', '-A']);
  gitRun(mm, ['commit', '-q', '-m', 'drift']);
  const r = rel.planRelease(mm, { line: 'engine' });
  nodeAssert.strictEqual(r.code, 'mismatch');
  nodeAssert.strictEqual(r.detail.gui, '1.2612.9');
});

test('release engine --apply：三处 + README 中英徽章/版本节 + RELEASING 基线全部 bump 并提交', () => {
  const dir = mkEngineRepo();
  const plan = rel.planRelease(dir, { line: 'engine', date: new Date(2026, 11, 21) });
  const applied = rel.applyRelease(dir, plan);
  nodeAssert.strictEqual(applied.ok, true);
  nodeAssert.strictEqual(applied.changed.length, 6); // README.md 两处算一个文件
  nodeAssert.ok(read(dir, 'engine-manifest.json').includes('"version": "1.2612.0.1"'));
  nodeAssert.ok(read(dir, 'engine/cli/package.json').includes('"version": "1.2612.0.1"'));
  nodeAssert.ok(read(dir, 'engine/gui/package.json').includes('"version": "1.2612.0.1"'));
  nodeAssert.ok(read(dir, 'README.md').includes('badge/engine-1.2612.0.1-blue'));
  nodeAssert.ok(read(dir, 'README.md').includes('- **引擎**：`1.2612.0.1`'));
  nodeAssert.ok(read(dir, 'README.en.md').includes('badge/engine-1.2612.0.1-blue'));
  nodeAssert.ok(read(dir, 'README.en.md').includes('engine `v*` (plugins & marketplace, current baseline `1.2612.0.1`)'));
  nodeAssert.ok(read(dir, 'RELEASING.md').includes('- 当前基线：`1.2612.0.1`（此前'));
  nodeAssert.ok(read(dir, 'RELEASING.md').includes('- 当前基线：`1.2612.0`（客户端'), '客户端基线不该被动');
  nodeAssert.ok(!read(dir, 'README.md').includes('badge/client-1.2612.0.1'), '客户端徽章不该被动');

  const done = rel.commitRelease(dir, plan, { tag: false });
  nodeAssert.strictEqual(done.ok, true);
  nodeAssert.strictEqual(gitRun(dir, ['status', '--porcelain']), '');
  nodeAssert.strictEqual(gitRun(dir, ['log', '-1', '--format=%s']), 'chore(release): v1.2612.0.1');
  const again = rel.planRelease(dir, { line: 'engine', date: new Date(2026, 11, 22) });
  nodeAssert.strictEqual(again.current, '1.2612.0.1');
  nodeAssert.strictEqual(again.next, '1.2612.0.2');
  const againFeature = rel.planRelease(dir, { line: 'engine', date: new Date(2026, 11, 22), feature: true });
  nodeAssert.strictEqual(againFeature.next, '1.2612.1.0');
});

test('release client --apply：只动 csproj / 客户端徽章与版本节 / 客户端基线，引擎版本不动', () => {
  const dir = mkEngineRepo();
  const plan = rel.planRelease(dir, { line: 'client', date: new Date(2026, 11, 21) });
  nodeAssert.strictEqual(plan.next, '1.2612.0.1');
  nodeAssert.strictEqual(plan.tag, 'client-v1.2612.0.1');
  nodeAssert.strictEqual(rel.applyRelease(dir, plan).ok, true);
  nodeAssert.ok(read(dir, 'engine/gui-winui/EngineGuiWinUI.csproj').includes('<Version>1.2612.0.1</Version>'));
  nodeAssert.ok(read(dir, 'README.md').includes('badge/client-1.2612.0.1-blue'));
  nodeAssert.ok(read(dir, 'README.md').includes('- **桌面客户端**：`1.2612.0.1`'));
  nodeAssert.ok(read(dir, 'README.md').includes('badge/engine-1.2612.0-blue'), '引擎徽章不该被动');
  nodeAssert.ok(read(dir, 'README.en.md').includes('badge/client-1.2612.0.1-blue'));
  nodeAssert.ok(read(dir, 'README.en.md').includes('client `client-v*` (current baseline `1.2612.0.1`)'));
  nodeAssert.ok(read(dir, 'RELEASING.md').includes('- 当前基线：`1.2612.0.1`（客户端'));
  nodeAssert.ok(read(dir, 'RELEASING.md').includes('- 当前基线：`1.2612.0`（此前'));
  const done = rel.commitRelease(dir, plan, { tag: false });
  nodeAssert.strictEqual(done.ok, true);
  nodeAssert.strictEqual(gitRun(dir, ['log', '-1', '--format=%s']), 'chore(release): client-v1.2612.0.1');
});

test('release CLI（bin）：缺线名 / --tag 不带 --apply 是用法错误（3）；干跑 JSON 返回计划不改文件；--feature', () => {
  const io = () => { const buf = { out: '', err: '' }; return { out: (s) => { buf.out += s; }, err: (s) => { buf.err += s; }, buf }; };
  let c = io();
  nodeAssert.strictEqual(bin.main(['release'], c), 3);
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'engine', '--tag'], c), 3);
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'client', '--set'], c), 3, '--set 缺值走用法错误');

  const dir = mkEngineRepo();
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'client', '--set', 'bad', '--root', dir], c), 2, '--set 格式不对是运行错误（2）');
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'client', '--set', '1.2612.9', '--root', dir], c), 2, '--set 必须四段');
  const plain = fs.mkdtempSync(path.join(os.tmpdir(), 'rel-plain-cli-'));
  write(plain, '.claude/skills/.keep', '');
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'engine', '--root', plain], c), 2, '非引擎仓拒绝（2）');
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'client', '--set', '1.2612.9.0', '--json', '--root', dir], c), 0);
  let out = JSON.parse(c.buf.out);
  nodeAssert.strictEqual(out.next, '1.2612.9.0');
  nodeAssert.strictEqual(out.tag, 'client-v1.2612.9.0');
  nodeAssert.ok(read(dir, 'engine/gui-winui/EngineGuiWinUI.csproj').includes('<Version>1.2612.0</Version>'), '干跑不改文件');
  c = io();
  nodeAssert.strictEqual(bin.main(['release', 'client', '--feature', '--json', '--root', dir], c), 0);
  out = JSON.parse(c.buf.out);
  nodeAssert.strictEqual(out.next, '1.2612.1.0');
  nodeAssert.strictEqual(out.kind, 'feature');
  nodeAssert.strictEqual(out.tag, 'client-v1.2612.1.0');
});
