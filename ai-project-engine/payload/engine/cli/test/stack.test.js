'use strict';
// stack 命令 e2e：list 合并视图 / scaffold 骨架+登记 / adopt move 语义与占用拒绝 / forget 归档去登记。
// APE_ENGINE_ROOT 注入临时引擎根（core.engineSelfRoot 覆盖），与项目仓隔离。
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const bin = require('../bin/engine-cli.js');
const { mkRepo, write } = require('./helper');

function runCli(argv) {
  const collected = { out: [], err: [] };
  const code = bin.main(argv, { out: (s) => collected.out.push(s), err: (s) => collected.err.push(s) });
  return { code, stdout: collected.out.join('\n'), stderr: collected.err.join('\n') };
}

// 临时引擎根：engine-manifest.json（ownership.engine 数组）+ profiles/
function mkEngineRoot() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-stk-eng-'));
  write(path.join(dir, 'engine-manifest.json'), JSON.stringify({
    apiVersion: 1, kind: 'ai-project-engine-manifest',
    engine: { name: 'test-engine', version: '0.0.1' },
    ownership: { engine: ['engine-manifest.json', 'engine/'], project: [], shared: [] },
  }, null, 2));
  fs.mkdirSync(path.join(dir, 'profiles'), { recursive: true });
  return dir;
}

const STACK_YAML_TPL = (name) => `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: 测试栈 ${name}
  depends: []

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

function mkStack(dir, name) {
  write(path.join(dir, `profiles/${name}/profile.yaml`), STACK_YAML_TPL(name));
  write(path.join(dir, `profiles/${name}/agents/orchestrator.md`), `---\nname: orchestrator\ndescription: t\n---\n`);
  write(path.join(dir, `profiles/${name}/skills/stack-specs/SKILL.md`), `---\nname: stack-specs\ndescription: t\n---\n`);
  write(path.join(dir, `profiles/${name}/rules/stack-rules.md`), '# 本栈规则\n');
}

test('stack list/scaffold/adopt/forget 全链（APE_ENGINE_ROOT 隔离引擎根）', () => {
  const prev = process.env.APE_ENGINE_ROOT;
  const dir = mkRepo();
  const er = mkEngineRoot();
  process.env.APE_ENGINE_ROOT = er;
  try {
    // 1) list：本地 stack-a + 引擎随发 my-bundled（登记 ownership → distributed）
    mkStack(er, 'my-bundled');
    write(path.join(er, 'engine-manifest.json'), JSON.stringify({
      ...JSON.parse(fs.readFileSync(path.join(er, 'engine-manifest.json'), 'utf8')),
      ownership: { engine: ['engine-manifest.json', 'engine/', 'profiles/my-bundled/'], project: [], shared: [] },
    }, null, 2));
    let r = runCli(['stack', 'list', '--root', dir, '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    let list = JSON.parse(r.stdout);
    const byName = Object.fromEntries(list.stacks.map((s) => [s.name, s]));
    assert.strictEqual(byName['stack-a'].source, 'local');
    assert.strictEqual(byName['my-bundled'].source, 'bundled');
    assert.strictEqual(byName['my-bundled'].distributed, true);
    assert.strictEqual(byName['stack-a'].distributed, false);
    assert.match(byName['stack-a'].inChain, /链内/); // stack-a 在激活链（直选或业务 depends）

    // 2) scaffold：引擎仓骨架 + ownership 登记
    r = runCli(['stack', 'scaffold', 'fresh-stack', '--root', dir, '--title', '新栈', '--layers', 'backend', '--env', 'BACKEND_ROOT', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    let rep = JSON.parse(r.stdout);
    assert.strictEqual(rep.status, 'scaffolded');
    assert.strictEqual(rep.ownershipRegistered, 'registered');
    assert.ok(fs.existsSync(path.join(er, 'profiles/fresh-stack/profile.yaml')));
    const manifest = JSON.parse(fs.readFileSync(path.join(er, 'engine-manifest.json'), 'utf8'));
    assert.ok(manifest.ownership.engine.includes('profiles/fresh-stack/'));
    assert.notStrictEqual(rep.check.verdict, 'FAIL');

    // 3) adopt：项目内栈 → 引擎仓（move：归档原件）
    mkStack(dir, 'legacy-stack');
    write(path.join(dir, 'profiles/legacy-stack/extra.txt'), 'x');
    write(path.join(dir, 'profiles/legacy-stack/node_modules/junk.txt'), '应被排除');
    r = runCli(['stack', 'adopt', 'legacy-stack', '--root', dir, '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    rep = JSON.parse(r.stdout);
    assert.strictEqual(rep.status, 'adopted');
    assert.ok(fs.existsSync(path.join(er, 'profiles/legacy-stack/extra.txt')));
    assert.ok(!fs.existsSync(path.join(er, 'profiles/legacy-stack/node_modules')), 'node_modules 应被排除');
    assert.ok(!fs.existsSync(path.join(dir, 'profiles/legacy-stack')), '项目仓原件应已移走');
    const archived = fs.readdirSync(path.join(dir, '.archived/profiles')).find((n) => n.startsWith('legacy-stack-'));
    assert.ok(archived, '应有归档备份');
    assert.ok(JSON.parse(fs.readFileSync(path.join(er, 'engine-manifest.json'), 'utf8')).ownership.engine.includes('profiles/legacy-stack/'));

    // 4) adopt 占用（stack-a 在激活链内）→ refused（exit 2），文件不动
    r = runCli(['stack', 'adopt', 'stack-a', '--root', dir, '--json']);
    assert.strictEqual(r.code, 2);
    assert.strictEqual(JSON.parse(r.stdout).status, 'refused');
    assert.ok(fs.existsSync(path.join(dir, 'profiles/stack-a/profile.yaml')), '占用拒绝不得动文件');

    // 5) forget：fresh-stack（不在链内）→ 归档 + 去登记
    r = runCli(['stack', 'forget', 'fresh-stack', '--root', dir, '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    rep = JSON.parse(r.stdout);
    assert.strictEqual(rep.status, 'forgotten');
    assert.strictEqual(rep.ownershipRegistered, 'deregistered');
    assert.ok(!fs.existsSync(path.join(er, 'profiles/fresh-stack')));
    assert.ok(fs.readdirSync(path.join(er, 'archived')).some((n) => n.startsWith('fresh-stack-')));
    assert.ok(!JSON.parse(fs.readFileSync(path.join(er, 'engine-manifest.json'), 'utf8')).ownership.engine.includes('profiles/fresh-stack/'));

    // 6) 用法/不存在 → exit 3
    assert.strictEqual(runCli(['stack', 'adopt', 'ghost', '--root', dir, '--json']).code, 3);
    assert.strictEqual(runCli(['stack', 'bogus', '--root', dir]).code, 3);
    assert.strictEqual(runCli(['stack', 'adopt', 'demo', '--root', dir, '--json']).code, 3); // business 非 techstack
  } finally {
    if (prev === undefined) delete process.env.APE_ENGINE_ROOT; else process.env.APE_ENGINE_ROOT = prev;
  }
});
