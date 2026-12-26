'use strict';
// use/off/sync：八步激活序列代码化（幂等/门禁/冲突/原子性；D-SM-17.2：sync 回退源改本地库并保留 legacy 用例）
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const core = require('../lib/core');
const { mkRepo, write, RULE_V1, SKILL_V1 } = require('./helper');
const { home } = require('./isolate-home');

const LIB_DIR = path.join(home, '.ai-project-engine', 'stacks');

const readJson = (dir, rel) => JSON.parse(fs.readFileSync(path.join(dir, rel), 'utf8'));
const readMounts = (dir) => readJson(dir, '.claude/.profile-mounts.json');
const writeMounts = (dir, mounts) => write(path.join(dir, '.claude/.profile-mounts.json'), JSON.stringify(mounts, null, 2));
// 符号链接探针：环境不支持时相关用例跳过（与 doctor.test.js 同口径）
const symlinkUnsupported = (() => {
  try {
    const probe = path.join(fs.mkdtempSync(path.join(os.tmpdir(), 'sym-')), 'p');
    fs.symlinkSync(probe + '-target', probe);
    return false;
  } catch { return '环境不支持符号链接'; }
})();

test('use：拒绝技术栈（use 仅接受 business；栈随业务 depends 激活）', () => {
  const dir = mkRepo();
  assert.throws(() => core.useProfile(dir, 'stack-a'), core.CheckUsageError);
  // 状态不被触碰
  assert.strictEqual(JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8')).env.ACTIVE_PROFILE, 'demo');
});

test('use：全新激活 → 挂载/settings/CLAUDE.md/mounts 全部就位，doctor 随即全绿', () => {
  const dir = mkRepo({ active: '' });
  // 先手工清空到纯引擎态的挂载副本（helper 在 active='' 时不写副本，但 mounts 记录也为空）
  const r = core.useProfile(dir, 'demo');
  assert.strictEqual(r.status, 'activated');
  assert.deepStrictEqual(r.profile.chain, ['stack-a', 'demo']);
  assert.strictEqual(r.mountsRaw.length, 2);
  assert.ok(fs.existsSync(path.join(dir, '.claude/rules/r.md')));
  assert.ok(fs.existsSync(path.join(dir, '.claude/skills/sk-a/SKILL.md')));
  const mounts = readJson(dir, '.claude/.profile-mounts.json');
  assert.strictEqual(mounts.apiVersion, 1);
  assert.strictEqual(mounts.active, 'demo');
  assert.deepStrictEqual(mounts.stacks, ['stack-a']);
  assert.deepStrictEqual(mounts.claudemd_imports, ['@profiles/demo/CLAUDE.md']);
  const settings = readJson(dir, '.claude/settings.json');
  assert.strictEqual(settings.env.ACTIVE_PROFILE, 'demo');
  assert.strictEqual(settings.env.ACTIVE_STACKS, 'stack-a');
  assert.strictEqual(settings.env.BACKEND_ROOT, '/tmp/demo-backend'); // 其余 env 键保留
  const md = fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8');
  assert.ok(md.includes('当前激活：**demo**'));
  assert.ok(md.includes('@profiles/demo/CLAUDE.md'));
  // doctor 全绿（apiVersion 已写入，D-02 也 pass）
  const d = core.doctor(dir);
  assert.strictEqual(d.verdict, 'PASS', JSON.stringify(d.checks.filter((c) => c.status !== 'pass')));
});

test('use：幂等重跑 → 状态一致（先清理后重建）', () => {
  const dir = mkRepo();
  const r1 = core.useProfile(dir, 'demo');
  assert.strictEqual(r1.status, 'activated');
  const mounts1 = readJson(dir, '.claude/.profile-mounts.json');
  const r2 = core.useProfile(dir, 'demo');
  assert.strictEqual(r2.status, 'activated');
  assert.strictEqual(r2.cleaned, 2);
  const mounts2 = readJson(dir, '.claude/.profile-mounts.json');
  assert.deepStrictEqual(mounts2.mounts, mounts1.mounts);
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('use：无 .claude/ 目录的仓（插件模式项目仓形态）→ 自动创建状态目录并激活', () => {
  const dir = mkRepo({ active: '' });
  fs.rmSync(path.join(dir, '.claude'), { recursive: true, force: true }); // 只留 profiles/ 的轻仓
  const r = core.useProfile(dir, 'demo');
  assert.strictEqual(r.status, 'activated');
  assert.ok(fs.existsSync(path.join(dir, '.claude/settings.json')));
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('use：check 门禁 FAIL → refused，且不改动任何状态（原子性）', () => {
  const dir = mkRepo();
  const before = {
    mounts: fs.readFileSync(path.join(dir, '.claude/.profile-mounts.json'), 'utf8'),
    settings: fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8'),
    md: fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8'),
  };
  fs.rmSync(path.join(dir, 'profiles/demo/CLAUDE.md')); // C-04 FAIL
  const r = core.useProfile(dir, 'demo');
  assert.strictEqual(r.status, 'refused');
  assert.ok(r.reason.includes('check'));
  // 与 doctor/check 报告同形（消费方免特判）
  assert.strictEqual(r.verdict, 'FAIL');
  assert.strictEqual(typeof r.summary.fail, 'number');
  assert.ok(r.summary.fail >= 1);
  assert.strictEqual(
    fs.readFileSync(path.join(dir, '.claude/.profile-mounts.json'), 'utf8'), before.mounts,
  );
  assert.strictEqual(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8'), before.settings);
  assert.strictEqual(fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8'), before.md);
});

test('use：E-06 冲突（dst 被非挂载产物占位）→ refused，不动状态', () => {
  const dir = mkRepo({ active: '' });
  write(path.join(dir, '.claude/rules/r.md'), '# 引擎常驻占位\n');
  const r = core.useProfile(dir, 'demo');
  assert.strictEqual(r.status, 'refused');
  assert.ok(r.reason.includes('E-06'));
  assert.strictEqual(readJson(dir, '.claude/settings.json').env.ACTIVE_PROFILE, '');
  assert.strictEqual(fs.readFileSync(path.join(dir, '.claude/rules/r.md'), 'utf8'), '# 引擎常驻占位\n');
});

test('use：E-07 requires_env 缺失 → 激活成功但带 WARN', () => {
  const dir = mkRepo({ active: '' });
  const s = { env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: '' } };
  write(path.join(dir, '.claude/settings.json'), JSON.stringify(s, null, 2));
  const saved = process.env.BACKEND_ROOT;
  delete process.env.BACKEND_ROOT;
  try {
    const r = core.useProfile(dir, 'demo');
    assert.strictEqual(r.status, 'activated');
    assert.ok(r.warns.some((w) => w.code === 'E-07' && w.msg.includes('BACKEND_ROOT')));
  } finally {
    if (saved !== undefined) process.env.BACKEND_ROOT = saved;
  }
});

test('use：切换 profile → 旧挂载清理、新挂载就位', () => {
  const dir = mkRepo();
  // 造第二个业务 profile（demo-b，依赖同栈，assets 不同）
  write(path.join(dir, 'profiles/demo-b/profile.yaml'),
    'apiVersion: 1\nprofile:\n  name: demo-b\n  type: business\n  title: B\n  depends: [stack-a]\nknowledge:\n  inject: CLAUDE.md\n  sections:\n    a: knowledge/a/index.md\nworkspace:\n  root: workspace\n  index: workspace/INDEX.md\n  stages:\n    architecture: workspace/00-architecture\n    prd: workspace/02-detailed/prd\n    api: workspace/02-detailed/api\n    interaction: workspace/02-detailed/interaction\n    reports: workspace/05-reports\n  conventions:\n    enum_pool: workspace/01-solution/enum-pool.md\n    common_enums: workspace/01-solution/common-enums.md\n    select_pool: workspace/01-solution/select-pool.md\nassets:\n  rules:\n    - rules/b.md\n');
  write(path.join(dir, 'profiles/demo-b/CLAUDE.md'), '# demo-b 注入\n');
  write(path.join(dir, 'profiles/demo-b/knowledge/a/index.md'), '# a\n');
  write(path.join(dir, 'profiles/demo-b/rules/b.md'), '# b 规则\n');
  for (const st of ['00-architecture', '02-detailed/prd', '02-detailed/api', '02-detailed/interaction', '05-reports']) {
    write(path.join(dir, `profiles/demo-b/workspace/${st}/.gitkeep`), '');
  }
  for (const c of ['enum-pool.md', 'common-enums.md', 'select-pool.md']) {
    write(path.join(dir, `profiles/demo-b/workspace/01-solution/${c}`), '# 占位\n');
  }

  assert.strictEqual(core.useProfile(dir, 'demo').status, 'activated');
  const switchR = core.useProfile(dir, 'demo-b');
  assert.strictEqual(switchR.status, 'activated');
  assert.strictEqual(switchR.cleaned, 2, '旧挂载（栈+业务）先全清');
  const mounts = readJson(dir, '.claude/.profile-mounts.json');
  assert.strictEqual(mounts.active, 'demo-b');
  assert.ok(fs.existsSync(path.join(dir, '.claude/skills/sk-a')), '栈资产按层序重建（demo-b 同依赖 stack-a）');
  assert.ok(fs.existsSync(path.join(dir, '.claude/rules/r.md')), '栈资产重建');
  assert.ok(fs.existsSync(path.join(dir, '.claude/rules/b.md')), '新业务资产挂载');
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('off：摘除 → 纯引擎态，doctor PASS', () => {
  const dir = mkRepo();
  const r = core.offProfile(dir);
  assert.strictEqual(r.status, 'off');
  assert.strictEqual(r.cleaned, 2);
  assert.ok(!fs.existsSync(path.join(dir, '.claude/rules/r.md')));
  assert.ok(!fs.existsSync(path.join(dir, '.claude/skills/sk-a')));
  const mounts = readJson(dir, '.claude/.profile-mounts.json');
  assert.strictEqual(mounts.active, '');
  assert.deepStrictEqual(mounts.mounts, []);
  assert.strictEqual(readJson(dir, '.claude/settings.json').env.ACTIVE_PROFILE, '');
  const md = fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8');
  assert.ok(md.includes('纯引擎态'));
  assert.ok(!md.includes('@profiles/demo/CLAUDE.md'));
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('off：纯引擎态重跑 → 幂等无副作用', () => {
  const dir = mkRepo({ active: '' });
  const r = core.offProfile(dir);
  assert.strictEqual(r.status, 'off');
  assert.strictEqual(r.cleaned, 0);
});

test('sync：copy 漂移修复 → 内容恢复一致', () => {
  const dir = mkRepo();
  fs.appendFileSync(path.join(dir, '.claude/rules/r.md'), '手工篡改\n');
  assert.strictEqual(core.doctor(dir).verdict, 'FAIL');
  const r = core.syncMounts(dir);
  assert.strictEqual(r.status, 'synced');
  assert.strictEqual(r.updated, 1, '只有被改过的那条重写');
  assert.strictEqual(r.changed, 1);
  assert.strictEqual(r.unchanged, 1, '内容本来一致的记录不重写');
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('sync：再次同步（内容已一致）→ 不重写任何文件', () => {
  const dir = mkRepo();
  const target = path.join(dir, '.claude/rules/r.md');
  const before = fs.statSync(target).mtimeMs;
  // 保证 mtime 可区分：把修改时间拨到过去
  const past = new Date(Date.now() - 3600_000);
  fs.utimesSync(target, past, past);
  const r = core.syncMounts(dir);
  assert.strictEqual(r.status, 'synced');
  assert.strictEqual(r.updated, 0);
  assert.strictEqual(r.unchanged, 2);
  // 文件系统时间戳精度不一（Linux ext4 实测回读为 .999 的亚毫秒舍入）：容差 2ms 内算没被动过
  assert.ok(Math.abs(fs.statSync(target).mtimeMs - past.getTime()) <= 2, `文件没被动过（mtime=${fs.statSync(target).mtimeMs}）`);
});

test('仅换行符不同（LF 源 / CRLF 副本）→ D-11 不算漂移，sync 也不重写', () => {
  const dir = mkRepo();
  const target = path.join(dir, '.claude/rules/r.md');
  fs.writeFileSync(target, RULE_V1.replace(/\n/g, '\r\n'));
  assert.strictEqual(core.doctor(dir).verdict, 'PASS', '换行符差异不算内容漂移');
  const bytes = fs.readFileSync(target);
  const r = core.syncMounts(dir);
  assert.strictEqual(r.updated, 0);
  assert.strictEqual(r.unchanged, 2);
  assert.ok(fs.readFileSync(target).equals(bytes), '副本的换行符保持原样');
});

test('sync：纯引擎态 → noop', () => {
  const dir = mkRepo({ active: '' });
  assert.strictEqual(core.syncMounts(dir).status, 'noop');
});

test('sync：源文件不存在 → 跳过该记录、已挂载目标原样保留（不再先删后崩）', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true }); // 栈不在这份引擎副本里
  fs.appendFileSync(path.join(dir, '.claude/rules/r.md'), '手工篡改\n');
  const r = core.syncMounts(dir);
  assert.strictEqual(r.status, 'partial');
  assert.strictEqual(r.skipped, 1);
  assert.deepStrictEqual(r.missing, ['profiles/stack-a/skills/sk-a']);
  assert.strictEqual(r.updated, 1, '源还在的记录照常同步');
  assert.ok(fs.existsSync(path.join(dir, '.claude/skills/sk-a/SKILL.md')), '源缺失记录的目标没被删');
  assert.strictEqual(fs.readFileSync(path.join(dir, '.claude/rules/r.md'), 'utf8'), RULE_V1);
  assert.ok(r.note.includes('D-08'), '提示指向 doctor 的 D-08');
});

test('sync：symlink 记录源缺失 → 链接原样保留', { skip: symlinkUnsupported }, () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, '.claude/skills/sk-a'), { recursive: true });
  fs.symlinkSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), path.join(dir, '.claude/skills/sk-a'));
  const mounts = readMounts(dir);
  mounts.mounts[1].mode = 'symlink';
  writeMounts(dir, mounts);
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true });
  const r = core.syncMounts(dir);
  assert.strictEqual(r.status, 'partial');
  assert.deepStrictEqual(r.missing, ['profiles/stack-a/skills/sk-a']);
  assert.ok(fs.lstatSync(path.join(dir, '.claude/skills/sk-a')).isSymbolicLink(), '链接没被动');
});

test('sync：symlink 记录重连 → 项目仓没有时回退本地用户栈库，与 D-10 期望指向一致', { skip: symlinkUnsupported }, () => {
  // 项目仓没有该栈资产、本地库有：栈装进本地用户栈库后的形态
  write(path.join(LIB_DIR, 'stack-a', 'profile.yaml'), fs.readFileSync(path.join(mkRepo({ active: '' }), 'profiles/stack-a/profile.yaml'), 'utf8'));
  write(path.join(LIB_DIR, 'stack-a', 'skills/sk-a/SKILL.md'), SKILL_V1);
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true });
  const mounts = readMounts(dir);
  mounts.mounts[1].mode = 'symlink'; // 目标当前是降级留下的普通副本
  writeMounts(dir, mounts);
  const r = core.syncMounts(dir);
  assert.strictEqual(r.status, 'synced');
  assert.strictEqual(r.relinked, 1);
  assert.strictEqual(fs.readlinkSync(path.join(dir, '.claude/skills/sk-a')), path.join(LIB_DIR, 'stack-a', 'skills/sk-a'));
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});

test('sync：symlink 记录重连 → 旧引擎根 legacy 只读回退仍可用', { skip: symlinkUnsupported }, () => {
  write(path.join(LIB_DIR, 'stack-a', 'profile.yaml'), fs.readFileSync(path.join(mkRepo({ active: '' }), 'profiles/stack-a/profile.yaml'), 'utf8'));
  fs.rmSync(path.join(LIB_DIR, 'stack-a', 'skills/sk-a'), { recursive: true, force: true }); // 让 legacy 成为唯一可用源
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-cli-er-'));
  write(path.join(er, 'engine-manifest.json'), '{"apiVersion":1,"engine":{"name":"er","version":"0.0.1"}}');
  write(path.join(er, 'profiles/stack-a/skills/sk-a/SKILL.md'), SKILL_V1);
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true });
  const mounts = readMounts(dir);
  mounts.mounts[1].mode = 'symlink';
  writeMounts(dir, mounts);
  const prev = process.env.APE_ENGINE_ROOT;
  process.env.APE_ENGINE_ROOT = er;
  try {
    const r = core.syncMounts(dir);
    assert.strictEqual(r.status, 'synced');
    assert.strictEqual(r.relinked, 1);
    assert.strictEqual(fs.readlinkSync(path.join(dir, '.claude/skills/sk-a')), path.join(er, 'profiles/stack-a/skills/sk-a'));
    assert.strictEqual(core.doctor(dir).verdict, 'PASS');
  } finally {
    if (prev === undefined) delete process.env.APE_ENGINE_ROOT; else process.env.APE_ENGINE_ROOT = prev;
  }
});

test('bin：sync 有源缺失 → 列出跳过的记录、退出码 2', () => {
  const bin = require('../bin/engine-cli.js');
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true });
  const c = { out: [], err: [] };
  const code = bin.main(['sync', '--root', dir], { out: (s) => c.out.push(s), err: (s) => c.err.push(s) });
  assert.strictEqual(code, 2);
  assert.ok(c.out.join('\n').includes('profiles/stack-a/skills/sk-a'));
});

test('bin：sync 内容已一致 → 提示无需重写、退出码 0', () => {
  const bin = require('../bin/engine-cli.js');
  const dir = mkRepo();
  const c = { out: [], err: [] };
  const code = bin.main(['sync', '--root', dir], { out: (s) => c.out.push(s), err: (s) => c.err.push(s) });
  assert.strictEqual(code, 0);
  assert.ok(c.out.join('\n').includes('没有文件需要重写'));
});

test('bin：use/off/sync 退出码与输出', () => {
  const bin = require('../bin/engine-cli.js');
  const runCli = (argv) => {
    const c = { out: [], err: [] };
    const code = bin.main(argv, { out: (s) => c.out.push(s), err: (s) => c.err.push(s) });
    return { code, stdout: c.out.join('\n'), stderr: c.err.join('\n') };
  };
  const dir = mkRepo({ active: '' });
  const use = runCli(['use', 'demo', '--root', dir]);
  assert.strictEqual(use.code, 0);
  assert.ok(use.stdout.includes('activated'));
  assert.ok(use.stdout.includes('@'.slice(0, 0) + 'profiles/stack-a/rules/r.md'));
  assert.strictEqual(runCli(['off', '--root', dir]).code, 0);
  assert.ok(runCli(['sync', '--root', dir]).stdout.includes('noop'));
  // 门禁拒绝 → 2；缺名 → 3
  const dir2 = mkRepo({ active: '' });
  write(path.join(dir2, '.claude/rules/r.md'), '占位\n');
  assert.strictEqual(runCli(['use', 'demo', '--root', dir2]).code, 2);
  assert.strictEqual(runCli(['use', '--root', dir2]).code, 3);
});

test('use：无 CLAUDE.md 时自动创建绑定区', () => {
  const dir = mkRepo({ active: '' });
  fs.rmSync(path.join(dir, 'CLAUDE.md'));
  const r = core.useProfile(dir, 'demo');
  assert.strictEqual(r.status, 'activated');
  assert.strictEqual(r.claudemd, 'created');
  const md = fs.readFileSync(path.join(dir, 'CLAUDE.md'), 'utf8');
  assert.ok(md.includes('## Profile 绑定'));
  assert.ok(md.includes('@profiles/demo/CLAUDE.md'));
  assert.strictEqual(core.doctor(dir).verdict, 'PASS');
});
