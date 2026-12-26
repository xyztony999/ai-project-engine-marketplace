'use strict';
// stack 命令 e2e（D-SM-9/D-SM-10/D-SM-17.2）：list 三源 / scaffold 落本地库（E-STK-1）/ adopt move（E-STK-6）/
// remove 真删（--yes E-STK-15、关联拒绝 E-STK-13、legacy E-STK-4、forget 弃用别名）/ 非项目 cwd 可用。
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const bin = require('../bin/engine-cli.js');
const i18n = require('../lib/i18n');
const core = require('../lib/core');
const store = require('../lib/stack-store');
const registry = require('../../gui/lib/registry');
const { mkRepo, write } = require('./helper');

function runCli(argv) {
  const collected = { out: [], err: [] };
  const code = bin.main(argv, { out: (s) => collected.out.push(s), err: (s) => collected.err.push(s) });
  return { code, stdout: collected.out.join('\n'), stderr: collected.err.join('\n') };
}

function mkLib() {
  return fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-lib-'));
}

function withEnv(env, fn) {
  const prev = {};
  for (const k of Object.keys(env)) {
    prev[k] = process.env[k];
    if (env[k] === undefined) delete process.env[k]; else process.env[k] = env[k];
  }
  try { return fn(); } finally {
    for (const k of Object.keys(env)) {
      if (prev[k] === undefined) delete process.env[k]; else process.env[k] = prev[k];
    }
  }
}

const STACK_YAML = (name, extra = '') => `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: 测试栈 ${name}
  depends: []
${extra}
stack:
  layers: [backend]
  requires_env: [BACKEND_ROOT]
  codegen:
    orchestrator_agent: agents/orchestrator.md
    specs: skills/stack-specs/SKILL.md
  validation:
    rules: [rules/stack-rules.md]

assets:
  agents: [agents/orchestrator.md]
  skills: [skills/stack-specs]
  rules: [rules/stack-rules.md]
`;

function mkStackAt(dir, name, yamlText) {
  write(path.join(dir, 'profile.yaml'), yamlText || STACK_YAML(name));
  write(path.join(dir, 'agents/orchestrator.md'), `---\nname: orchestrator\ndescription: t\n---\n`);
  write(path.join(dir, 'skills/stack-specs/SKILL.md'), `---\nname: stack-specs\ndescription: t\n---\n`);
  write(path.join(dir, 'rules/stack-rules.md'), '# 本栈规则\n');
}

function seedLibStack(libRoot, name, opts = {}) {
  const dir = path.join(libRoot, name);
  mkStackAt(dir, name, opts.yaml);
  const data = store.readInstalledTolerant(libRoot).data;
  const now = '2026-12-26T00:00:00.000Z';
  data.stacks[name] = {
    source: opts.source || 'local',
    repo: opts.source && opts.source !== 'local' ? 'xyztony999/ai-project-engine-stacks' : null,
    version: opts.version || '1.0.0',
    installedAt: now,
    updatedAt: now,
    files: store.computeFiles(dir),
  };
  store.writeInstalledRaw(libRoot, data);
  return dir;
}

test('stack list：项目本地 + 本地栈库 + 旧引擎根三源 location/source；inChain/usedByProjects；无效 --root 只 warnings', () => {
  const lib = mkLib();
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-eng-'));
  write(path.join(er, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'test-engine', version: '1.2612.3' } }));
  mkStackAt(path.join(er, 'profiles/legacy-one'), 'legacy-one');
  seedLibStack(lib, 'lib-one');
  const dir = mkRepo({ active: 'demo' });
  const settingsFile = path.join(dir, '.claude/settings.json');
  const s = JSON.parse(fs.readFileSync(settingsFile, 'utf8'));
  s.env.ACTIVE_STACKS = 'stack-a,lib-one';
  write(settingsFile, JSON.stringify(s, null, 2));
  registry.add(dir, '演示项目');

  withEnv({ APE_STACKS_DIR: lib, APE_ENGINE_ROOT: er }, () => {
    const r = runCli(['stack', 'list', '--root', dir, '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    const list = JSON.parse(r.stdout);
    const byName = Object.fromEntries(list.stacks.map((s2) => [s2.name, s2]));
    assert.strictEqual(byName['stack-a'].location, 'project');
    assert.strictEqual(byName['stack-a'].source, 'local');
    assert.match(byName['stack-a'].inChain, /链内/);
    assert.ok(byName['stack-a'].usedByProjects.some((p) => p.id === registry.idForRoot(dir)));
    assert.strictEqual(byName['lib-one'].location, 'library');
    assert.strictEqual(byName['lib-one'].source, 'local');
    assert.match(byName['lib-one'].inChain, /链内/);
    assert.ok(byName['lib-one'].usedByProjects.some((p) => p.id === registry.idForRoot(dir)));
    assert.strictEqual(byName['legacy-one'].location, 'legacy');
    assert.strictEqual(byName['legacy-one'].source, 'legacy');

    // 无效 --root：不报 RootError，项目上下文为空 + warnings
    const bad = runCli(['stack', 'list', '--root', os.tmpdir(), '--json']);
    assert.strictEqual(bad.code, 0, bad.stderr);
    const blist = JSON.parse(bad.stdout);
    assert.strictEqual(blist.root, null);
    assert.ok(blist.warnings && blist.warnings.length >= 1);
    assert.ok(!blist.stacks.some((s2) => s2.location === 'project'));
    assert.ok(blist.stacks.some((s2) => s2.name === 'lib-one'));
  });
});

test('stack scaffold：落本地库（version 0.1.0/installed.json）；同名 E-STK-1（zh/en）；不写引擎根/ownership', () => {
  const lib = mkLib();
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-eng-'));
  write(path.join(er, 'engine-manifest.json'), JSON.stringify({
    apiVersion: 1, engine: { name: 'test-engine', version: '1.2612.3' },
    ownership: { engine: ['engine-manifest.json', 'engine/'], project: [] },
  }, null, 2));
  const manifestBefore = fs.readFileSync(path.join(er, 'engine-manifest.json'), 'utf8');
  withEnv({ APE_STACKS_DIR: lib, APE_ENGINE_ROOT: er }, () => {
    const r = runCli(['stack', 'scaffold', 'fresh-stack', '--title', '新栈', '--layers', 'backend', '--env', 'BACKEND_ROOT', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    const rep = JSON.parse(r.stdout);
    assert.strictEqual(rep.status, 'scaffolded');
    assert.strictEqual(rep.source, 'local');
    assert.strictEqual(rep.location, 'library');
    assert.strictEqual(rep.version, '0.1.0');
    assert.strictEqual(rep.dir, path.join(lib, 'fresh-stack'));
    assert.ok(fs.existsSync(path.join(lib, 'fresh-stack/profile.yaml')));
    const yamlText = fs.readFileSync(path.join(lib, 'fresh-stack/profile.yaml'), 'utf8');
    assert.match(yamlText, /version: 0\.1\.0/);
    assert.match(yamlText, /requires_env: \[BACKEND_ROOT\]/);
    if (rep.author) assert.match(yamlText, new RegExp(`author: ${rep.author.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}`));
    assert.notStrictEqual(rep.check.verdict, 'FAIL');
    // installed.json 条目 source local / version 0.1.0 / files
    const installed = JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8'));
    assert.strictEqual(installed.stacks['fresh-stack'].source, 'local');
    assert.strictEqual(installed.stacks['fresh-stack'].version, '0.1.0');
    assert.ok(installed.stacks['fresh-stack'].files.some((f) => f.path === 'profile.yaml'));
    // 引擎根与 ownership 零改动、无 profiles 写入
    assert.strictEqual(fs.readFileSync(path.join(er, 'engine-manifest.json'), 'utf8'), manifestBefore);
    assert.ok(!fs.existsSync(path.join(er, 'profiles')));
    assert.ok(!fs.existsSync(path.join(lib, 'profiles')));

    // 同名冲突 → E-STK-1（srv.stackScaffold.nameTaken zh）
    const dup = runCli(['stack', 'scaffold', 'fresh-stack', '--json']);
    assert.strictEqual(dup.code, 3, dup.stderr);
    const dupJson = JSON.parse(dup.stdout);
    assert.strictEqual(dupJson.ok, false);
    assert.strictEqual(dupJson.error.code, 'E-STK-1');
    assert.match(dupJson.error.message, /E-STK-1/);
    assert.match(dupJson.error.message, /本地栈库已存在同名栈/);
    assert.ok(dupJson.error.message.includes('fresh-stack'));
    // --lang en：文案随语言（不再硬编码中文）
    const en = runCli(['--lang', 'en', 'stack', 'scaffold', 'fresh-stack', '--json']);
    i18n.initLang();
    assert.strictEqual(en.code, 3);
    const enJson = JSON.parse(en.stdout);
    assert.strictEqual(enJson.error.code, 'E-STK-1');
    assert.ok(enJson.error.message.includes('local stack library'), enJson.error.message);
    assert.ok(!/本地栈库/.test(enJson.error.message));
  });
});

test('stack adopt：项目栈 → 本地库 move + 归档原件；库回退激活 doctor 绿；占用 refused；同名 E-STK-6；错误 E-STK-4', () => {
  const lib = mkLib();
  withEnv({ APE_STACKS_DIR: lib }, () => {
    // 1) 项目未激活业务（stack-a 不在链内）：adopt stack-a → 本地库；原 depends 引用经库回退激活成功
    const dir = mkRepo({ active: '' });
    mkStackAt(path.join(dir, 'profiles/stack-a'), 'stack-a');
    const r = runCli(['stack', 'adopt', 'stack-a', '--root', dir, '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    const rep = JSON.parse(r.stdout);
    assert.strictEqual(rep.status, 'adopted');
    assert.strictEqual(rep.movedTo, path.join(lib, 'stack-a'));
    assert.ok(fs.existsSync(path.join(lib, 'stack-a/profile.yaml')));
    assert.ok(!fs.existsSync(path.join(dir, 'profiles/stack-a')), '项目仓原件应已移走');
    const archived = fs.readdirSync(path.join(dir, '.archived/profiles')).find((n) => n.startsWith('stack-a-'));
    assert.ok(archived, '应有归档备份');
    assert.strictEqual(rep.archivedTo, path.join(dir, '.archived/profiles', archived));
    const installed = JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8'));
    assert.strictEqual(installed.stacks['stack-a'].source, 'local');
    assert.notStrictEqual(rep.check.verdict, 'FAIL');
    // 库回退激活：demo.depends=[stack-a] 仍在，readManifests 从本地库找到 stack-a
    const use = core.useProfile(dir, 'demo');
    assert.strictEqual(use.status, 'activated');
    assert.ok(fs.existsSync(path.join(dir, '.claude/rules/stack-rules.md')));
    assert.strictEqual(fs.readFileSync(path.join(dir, '.claude/rules/stack-rules.md'), 'utf8'), '# 本栈规则\n');
    const d = core.doctor(dir);
    assert.strictEqual(d.verdict, 'PASS', JSON.stringify(d.checks.filter((c) => c.status !== 'pass')));

    // 2) adopt 链内占用 → refused（exit 2），文件不动
    const dir2 = mkRepo({ active: 'demo' });
    const used = runCli(['stack', 'adopt', 'stack-a', '--root', dir2, '--json']);
    assert.strictEqual(used.code, 2);
    assert.strictEqual(JSON.parse(used.stdout).status, 'refused');
    assert.ok(fs.existsSync(path.join(dir2, 'profiles/stack-a/profile.yaml')), '占用拒绝不得动文件');

    // 3) adopt 库内同名 → E-STK-6 / cli.stack.adoptNameTaken（exit 3）
    const dir3 = mkRepo({ active: '' });
    mkStackAt(path.join(dir3, 'profiles/stack-a'), 'stack-a');
    const clash = runCli(['stack', 'adopt', 'stack-a', '--root', dir3, '--json']);
    assert.strictEqual(clash.code, 3);
    const clashJson = JSON.parse(clash.stdout);
    assert.strictEqual(clashJson.error.code, 'E-STK-6');
    assert.ok(clashJson.error.message.includes('本地栈库已存在同名栈'), clashJson.error.message);

    // 4) 错误分支 E-STK-4：不存在 / 非 techstack
    const ghost = runCli(['stack', 'adopt', 'ghost', '--root', dir3, '--json']);
    assert.strictEqual(ghost.code, 3);
    assert.strictEqual(JSON.parse(ghost.stdout).error.code, 'E-STK-4');
    const wrong = runCli(['stack', 'adopt', 'demo', '--root', dir3, '--json']);
    assert.strictEqual(wrong.code, 3);
    assert.strictEqual(JSON.parse(wrong.stdout).error.code, 'E-STK-4');
    // 无效 --root → RootError 退出 3（--json 错误统一出口）
    const badRoot = runCli(['stack', 'adopt', 'x-stack', '--root', path.join(dir3, 'no-such-dir'), '--json']);
    assert.strictEqual(badRoot.code, 3);
    assert.strictEqual(JSON.parse(badRoot.stdout).ok, false);
  });
});

test('stack remove：缺 --yes E-STK-15（local/repo 文案）；legacy E-STK-4；未装 E-STK-7；forget 弃用别名', () => {
  const lib = mkLib();
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-eng-'));
  write(path.join(er, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'er', version: '1.2612.3' } }));
  mkStackAt(path.join(er, 'profiles/legacy-one'), 'legacy-one');
  seedLibStack(lib, 'local-one', { source: 'local' });
  seedLibStack(lib, 'official-one', { source: 'official' });
  withEnv({ APE_STACKS_DIR: lib, APE_ENGINE_ROOT: er }, () => {
    // local 缺 --yes → E-STK-15 且提示不可恢复
    let r = runCli(['stack', 'remove', 'local-one', '--json']);
    assert.strictEqual(r.code, 3);
    let j = JSON.parse(r.stdout);
    assert.strictEqual(j.ok, false);
    assert.strictEqual(j.error.code, 'E-STK-15');
    assert.ok(j.error.message.includes('不可恢复'), j.error.message);
    assert.ok(fs.existsSync(path.join(lib, 'local-one')));

    // official 缺 --yes → E-STK-15 且提示可从广场重装
    r = runCli(['stack', 'remove', 'official-one', '--json']);
    assert.strictEqual(r.code, 3);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.error.code, 'E-STK-15');
    assert.ok(j.error.message.includes('重装'), j.error.message);

    // legacy → E-STK-4 / legacyReadOnly
    r = runCli(['stack', 'remove', 'legacy-one', '--yes', '--json']);
    assert.strictEqual(r.code, 3);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.error.code, 'E-STK-4');
    assert.ok(j.error.message.includes('旧版内置栈'), j.error.message);
    assert.ok(fs.existsSync(path.join(er, 'profiles/legacy-one/profile.yaml')));

    // 未安装 → E-STK-7（remove: cli.stack.notInstalled；forget: cli.stack.forgetMissing）
    r = runCli(['stack', 'remove', 'ghost', '--yes', '--json']);
    assert.strictEqual(r.code, 3);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-7');
    r = runCli(['stack', 'forget', 'ghost', '--yes', '--json']);
    assert.strictEqual(r.code, 3);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.error.code, 'E-STK-7');
    assert.ok(j.error.message.includes('旧版 forget 目标不存在'), j.error.message);

    // 删除成功（真删目录与 installed.json 条目）
    r = runCli(['stack', 'remove', 'official-one', '--yes', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'removed');
    assert.strictEqual(j.source, 'official');
    assert.strictEqual(j.reinstallable, true);
    assert.ok(!fs.existsSync(path.join(lib, 'official-one')));
    assert.ok(!JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8')).stacks['official-one']);

    // forget 弃用别名：等同 remove（仍需 --yes）
    r = runCli(['stack', 'forget', 'local-one', '--json']);
    assert.strictEqual(r.code, 3);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-15');
    r = runCli(['stack', 'forget', 'local-one', '--yes', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'removed');
    assert.strictEqual(j.deprecated, true);
    assert.ok(j.deprecatedNote.includes('forget 已改为 remove'), j.deprecatedNote);
    assert.strictEqual(j.reinstallable, false);
    assert.ok(!fs.existsSync(path.join(lib, 'local-one')));
  });
});

test('stack delete / uninstall 别名：等同 remove（缺 --yes E-STK-15；成功真删；关联拒绝 E-STK-13）', () => {
  const lib = mkLib();
  seedLibStack(lib, 'alias-del', { source: 'local' });
  seedLibStack(lib, 'alias-un', { source: 'official' });
  seedLibStack(lib, 'alias-busy', { source: 'official' });
  const pBusy = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-alias-'));
  write(path.join(pBusy, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: 'alias-busy' } }));
  write(path.join(pBusy, 'CLAUDE.md'), '# p\n');
  registry.add(pBusy, '别名拒绝项目');
  withEnv({ APE_STACKS_DIR: lib }, () => {
    // delete 缺 --yes → E-STK-15（local 文案）
    let r = runCli(['stack', 'delete', 'alias-del', '--json']);
    assert.strictEqual(r.code, 3);
    let j = JSON.parse(r.stdout);
    assert.strictEqual(j.ok, false);
    assert.strictEqual(j.error.code, 'E-STK-15');
    assert.ok(j.error.message.includes('不可恢复'), j.error.message);
    assert.ok(fs.existsSync(path.join(lib, 'alias-del')));

    // uninstall 缺 --yes → E-STK-15（official 文案）
    r = runCli(['stack', 'uninstall', 'alias-un', '--json']);
    assert.strictEqual(r.code, 3);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-15');

    // delete 别名成功真删（等同 remove）
    r = runCli(['stack', 'delete', 'alias-del', '--yes', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'removed');
    assert.strictEqual(j.source, 'local');
    assert.strictEqual(j.reinstallable, false);
    assert.ok(!fs.existsSync(path.join(lib, 'alias-del')));
    assert.ok(!JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8')).stacks['alias-del']);

    // uninstall 别名成功真删（文本输出走 remove 渲染）
    r = runCli(['stack', 'uninstall', 'alias-un', '--yes']);
    assert.strictEqual(r.code, 0, r.stderr);
    assert.ok(r.stdout.includes('已删除 alias-un'), r.stdout);
    assert.ok(!fs.existsSync(path.join(lib, 'alias-un')));

    // delete 别名同样走关联校验拒绝（exit 2 / status=refused / E-STK-13 / 目录仍在）
    r = runCli(['stack', 'delete', 'alias-busy', '--yes', '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'refused');
    assert.strictEqual(j.code, 'E-STK-13');
    assert.ok(fs.existsSync(path.join(lib, 'alias-busy/profile.yaml')), '拒绝不得动文件');
    registry.remove(registry.idForRoot(pBusy));

    // 解除关联后 uninstall 别名可删
    r = runCli(['stack', 'uninstall', 'alias-busy', '--yes', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).status, 'removed');
    assert.ok(!fs.existsSync(path.join(lib, 'alias-busy')));
  });
});

test('stack remove：关联校验 refusal（registry 项目 + --root 项目；active/depends/mounts；local-shadow/unreadable warnings）', () => {
  const lib = mkLib();
  seedLibStack(lib, 'busy-stack', { source: 'official' });
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-assoc-'));
  // active 项目：settings ACTIVE_STACKS 含 busy-stack
  const pActive = path.join(tmp, 'p-active');
  write(path.join(pActive, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: 'busy-stack' } }));
  write(path.join(pActive, 'CLAUDE.md'), '# p\n');
  // depends 项目：active business demo depends busy-stack
  const pDepends = path.join(tmp, 'p-depends');
  write(path.join(pDepends, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: 'demo', ACTIVE_STACKS: '' } }));
  write(path.join(pDepends, '.claude/.profile-mounts.json'), JSON.stringify({ apiVersion: 1, active: 'demo', stacks: [], mounts: [] }));
  write(path.join(pDepends, 'profiles/demo/profile.yaml'), 'apiVersion: 1\nprofile:\n  name: demo\n  type: business\n  title: D\n  depends: [busy-stack]\n');
  write(path.join(pDepends, 'CLAUDE.md'), '# p\n');
  // mounts 项目：mounts 记录 src 以 profiles/busy-stack/ 开头
  const pMounts = path.join(tmp, 'p-mounts');
  write(path.join(pMounts, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: '' } }));
  write(path.join(pMounts, '.claude/.profile-mounts.json'), JSON.stringify({ apiVersion: 1, active: '', stacks: [], mounts: [{ layer: 'busy-stack', src: 'profiles/busy-stack/rules/stack-rules.md', dst: '.claude/rules/stack-rules.md', mode: 'copy' }] }));
  write(path.join(pMounts, 'CLAUDE.md'), '# p\n');
  // local-shadow 项目：项目本地同名栈（不算阻止项，记 warning）
  const pShadow = path.join(tmp, 'p-shadow');
  write(path.join(pShadow, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: 'busy-stack' } }));
  mkStackAt(path.join(pShadow, 'profiles/busy-stack'), 'busy-stack');
  // unreadable 项目：注册表指向不存在目录
  const pMissing = path.join(tmp, 'p-missing');

  registry.add(pActive, '激活项目');
  registry.add(pDepends, '依赖项目');
  registry.add(pMounts, '挂载项目');
  registry.add(pShadow, '遮蔽项目');
  registry.add(pMissing, '不可读项目');
  // --root 额外项目（未注册）：mounts 引用
  const pRoot = path.join(tmp, 'p-root');
  write(path.join(pRoot, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: '' } }));
  write(path.join(pRoot, '.claude/.profile-mounts.json'), JSON.stringify({ apiVersion: 1, active: '', stacks: [], mounts: [{ src: 'profiles/busy-stack/rules/stack-rules.md', dst: '.claude/rules/stack-rules.md', mode: 'copy' }] }));
  write(path.join(pRoot, 'CLAUDE.md'), '# p\n');

  withEnv({ APE_STACKS_DIR: lib }, () => {
    const r = runCli(['stack', 'remove', 'busy-stack', '--yes', '--root', pRoot, '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    const rep = JSON.parse(r.stdout);
    assert.strictEqual(rep.status, 'refused');
    assert.strictEqual(rep.code, 'E-STK-13');
    assert.ok(rep.error.includes('还能') || rep.error.includes('还在被'), rep.error);
    const whyById = Object.fromEntries(rep.projects.map((p) => [p.id, p.why]));
    assert.strictEqual(whyById[registry.idForRoot(pActive)], 'active');
    assert.strictEqual(whyById[registry.idForRoot(pDepends)], 'depends');
    assert.strictEqual(whyById[registry.idForRoot(pMounts)], 'mounts');
    assert.strictEqual(whyById[registry.idForRoot(pRoot)], 'mounts');
    assert.ok(rep.warnings.some((w) => w.id === registry.idForRoot(pShadow) && w.why === 'local-shadow'));
    assert.ok(rep.warnings.some((w) => w.id === registry.idForRoot(pMissing) && w.why === 'unreadable'));
    assert.ok(fs.existsSync(path.join(lib, 'busy-stack/profile.yaml')), '拒绝不得动文件');

    // 解除关联后可删
    registry.remove(registry.idForRoot(pActive));
    registry.remove(registry.idForRoot(pDepends));
    registry.remove(registry.idForRoot(pMounts));
    const ok = runCli(['stack', 'remove', 'busy-stack', '--yes', '--json']); // pRoot 未注册且未传 --root
    assert.strictEqual(ok.code, 0, ok.stderr);
    assert.strictEqual(JSON.parse(ok.stdout).status, 'removed');
    assert.ok(!fs.existsSync(path.join(lib, 'busy-stack')));
  });
});

test('stack 命令在非项目 cwd、不带 --root 下可用（list/scaffold/remove）', () => {
  const lib = mkLib();
  const cwd = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-cwd-'));
  const prevCwd = process.cwd();
  withEnv({ APE_STACKS_DIR: lib }, () => {
    try {
      process.chdir(cwd);
      const list = runCli(['stack', 'list', '--json']);
      assert.strictEqual(list.code, 0, list.stderr);
      assert.strictEqual(JSON.parse(list.stdout).root, null);
      const sc = runCli(['stack', 'scaffold', 'cwd-stack', '--json']);
      assert.strictEqual(sc.code, 0, sc.stderr);
      assert.ok(fs.existsSync(path.join(lib, 'cwd-stack/profile.yaml')));
      const rm = runCli(['stack', 'remove', 'cwd-stack', '--yes', '--json']);
      assert.strictEqual(rm.code, 0, rm.stderr);
      assert.ok(!fs.existsSync(path.join(lib, 'cwd-stack')));
    } finally {
      process.chdir(prevCwd);
    }
  });
});
