'use strict';
// 工作流模式 pipeline-generic.dwf.ts 内嵌 RESOLVER（W-1/D-SM-6/D-SM-17.2）：
// 栈资产解析走 core.resolveStackFile：项目仓 → 本地用户栈库 → 旧引擎根（legacy 只读回退）。
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { spawnSync } = require('node:child_process');

const REPO_ROOT = path.resolve(__dirname, '..', '..', '..');
const WORKFLOW = path.join(REPO_ROOT, 'engine', 'workflows', 'pipeline-generic.dwf.ts');

function writeFile(file, content) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, content);
}

function loadResolver() {
  const text = fs.readFileSync(WORKFLOW, 'utf8');
  const m = text.match(/const RESOLVER = ("(?:\\.|[^"\\])*");/);
  assert.ok(m, '未在 pipeline-generic.dwf.ts 找到 RESOLVER 字面量');
  return new Function(`return ${m[1]};`)();
}

function runResolver(repoDir, engineRoot, env) {
  const resolver = loadResolver();
  const r = spawnSync(process.execPath, ['-e', resolver, repoDir, engineRoot], {
    encoding: 'utf8',
    env: { ...process.env, APE_ENGINE_ROOT: engineRoot, ...env },
    maxBuffer: 4 * 1024 * 1024,
  });
  return r;
}

const BUSINESS_YAML = `apiVersion: 1
profile:
  name: demo
  type: business
  title: 演示业务
  depends: [stack-lib]

knowledge:
  inject: CLAUDE.md
  sections:
    a: knowledge/a/index.md

workspace:
  root: workspace
  index: workspace/INDEX.md
  stages:
    architecture: workspace/00-architecture
    prd: workspace/02-detailed/prd
    api: workspace/02-detailed/api
    interaction: workspace/02-detailed/interaction
    reports: workspace/05-reports
  conventions:
    enum_pool: workspace/01-solution/enum-pool.md
    common_enums: workspace/01-solution/common-enums.md
    select_pool: workspace/01-solution/select-pool.md

assets:
  rules:
    - rules/business.md
`;

function mkProject(stackNames) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pg-proj-'));
  writeFile(path.join(dir, '.claude/settings.json'), JSON.stringify({
    env: { ACTIVE_PROFILE: 'demo', ACTIVE_STACKS: stackNames.join(',') },
  }, null, 2));
  writeFile(path.join(dir, 'profiles/demo/profile.yaml'), BUSINESS_YAML.replace('depends: [stack-lib]', `depends: [${stackNames.join(', ')}]`));
  writeFile(path.join(dir, 'profiles/demo/CLAUDE.md'), '# demo\n');
  writeFile(path.join(dir, 'profiles/demo/rules/business.md'), '# business rule\n');
  writeFile(path.join(dir, 'profiles/demo/workspace/INDEX.md'), '---\nmodules: []\n---\n');
  writeFile(path.join(dir, 'CLAUDE.md'), '# project\n');
  return dir;
}

const STACK_YAML = `apiVersion: 1
profile:
  name: stack-lib
  type: techstack
  title: 本地库栈
  depends: []

stack:
  layers: [backend, frontend]
  codegen:
    orchestrator_agent: agents/orchestrator.md
    frontend_agent: agents/frontend.md
    specs: skills/stack-specs/SKILL.md
    api_spec: specs/api.md
  validation:
    rules: [rules/r.md, rules/r2.md]

assets:
  agents: [agents/orchestrator.md, agents/frontend.md]
  skills: [skills/stack-specs]
  rules: [rules/r.md, rules/r2.md]
`;

function mkStackFiles(dir, name) {
  const yaml = STACK_YAML.replace('name: stack-lib', `name: ${name}`);
  writeFile(path.join(dir, 'profile.yaml'), yaml);
  writeFile(path.join(dir, 'agents/orchestrator.md'), '# orchestrator\n');
  writeFile(path.join(dir, 'agents/frontend.md'), '# frontend\n');
  writeFile(path.join(dir, 'skills/stack-specs/SKILL.md'), '# specs\n');
  writeFile(path.join(dir, 'specs/api.md'), '# api\n');
  writeFile(path.join(dir, 'rules/r.md'), '# r\n');
  writeFile(path.join(dir, 'rules/r2.md'), '# r2\n');
}

test('RESOLVER：本地用户栈库栈的 orchestrator/frontendAgent/specs/apiSpec/rules 解析到真实绝对路径（非 null）', () => {
  const lib = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pg-lib-'));
  mkStackFiles(path.join(lib, 'stack-lib'), 'stack-lib');
  const repo = mkProject(['stack-lib']);
  const r = runResolver(repo, REPO_ROOT, { APE_STACKS_DIR: lib });
  assert.strictEqual(r.status, 0, `${r.stderr}\n${r.stdout}`);
  const slots = JSON.parse(r.stdout);
  assert.strictEqual(slots.stacks.length, 1);
  const st = slots.stacks[0];
  assert.strictEqual(st.name, 'stack-lib');
  const expect = (rel) => path.join(lib, 'stack-lib', rel);
  assert.strictEqual(st.orchestrator, expect('agents/orchestrator.md'));
  assert.strictEqual(st.frontendAgent, expect('agents/frontend.md'));
  assert.strictEqual(st.specs, expect('skills/stack-specs/SKILL.md'));
  assert.strictEqual(st.apiSpec, expect('specs/api.md'));
  assert.deepStrictEqual(st.rules, [expect('rules/r.md'), expect('rules/r2.md')]);
  for (const p of [st.orchestrator, st.frontendAgent, st.specs, st.apiSpec, ...st.rules]) {
    assert.ok(p && path.isAbsolute(p), `应为绝对路径：${p}`);
    assert.ok(fs.existsSync(p), `解析出的资产应真实存在：${p}`);
  }
  // 业务 profile 槽位仍在项目仓
  assert.strictEqual(slots.profileDir, path.join(repo, 'profiles/demo'));
  assert.deepStrictEqual(slots.productRules, [path.join(repo, 'profiles/demo/rules/business.md')]);

  // 项目仓同名资产优先（项目 profiles/stack-lib/agents/orchestrator.md 存在时覆盖库内）
  writeFile(path.join(repo, 'profiles/stack-lib/agents/orchestrator.md'), '# project orchestrator\n');
  const r2 = runResolver(repo, REPO_ROOT, { APE_STACKS_DIR: lib });
  assert.strictEqual(r2.status, 0, r2.stderr);
  const st2 = JSON.parse(r2.stdout).stacks[0];
  assert.strictEqual(st2.orchestrator, path.join(repo, 'profiles/stack-lib/agents/orchestrator.md'));
  assert.strictEqual(st2.frontendAgent, expect('agents/frontend.md'), '其余资产仍回退本地库');
});

test('RESOLVER：旧引擎根 legacy 只读回退仍解析到真实资产路径', () => {
  // 构造临时旧引擎根（manifest + engine/cli 运行时副本 + profiles/legacy-stack）
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pg-legacy-'));
  writeFile(path.join(er, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'legacy-engine', version: '1.2612.3' } }));
  fs.mkdirSync(path.join(er, 'engine/cli'), { recursive: true });
  fs.copyFileSync(path.join(REPO_ROOT, 'engine/cli/package.json'), path.join(er, 'engine/cli/package.json'));
  fs.cpSync(path.join(REPO_ROOT, 'engine/cli/lib'), path.join(er, 'engine/cli/lib'), { recursive: true });
  const legacyName = 'stack-legacy';
  mkStackFiles(path.join(er, 'profiles', legacyName), legacyName);
  // 清空本地库（只让 legacy 成为源）
  const emptyLib = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pg-empty-'));
  const repo = mkProject([legacyName]);
  const r = runResolver(repo, er, { APE_STACKS_DIR: emptyLib });
  assert.strictEqual(r.status, 0, `${r.stderr}\n${r.stdout}`);
  const st = JSON.parse(r.stdout).stacks[0];
  const expect = (rel) => path.join(er, 'profiles', legacyName, rel);
  assert.strictEqual(st.orchestrator, expect('agents/orchestrator.md'));
  assert.strictEqual(st.frontendAgent, expect('agents/frontend.md'));
  assert.strictEqual(st.specs, expect('skills/stack-specs/SKILL.md'));
  assert.strictEqual(st.apiSpec, expect('specs/api.md'));
  assert.deepStrictEqual(st.rules, [expect('rules/r.md'), expect('rules/r2.md')]);
  for (const p of [st.orchestrator, st.frontendAgent, st.specs, st.apiSpec, ...st.rules]) {
    assert.ok(fs.existsSync(p), `legacy 资产应真实存在：${p}`);
  }
});

test('RESOLVER：栈未安装（项目/库/legacy 均无 manifest）→ 非 0 退出并说明 manifest 不可读', () => {
  const lib = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pg-empty2-'));
  const repo = mkProject(['ghost-stack']);
  const r = runResolver(repo, REPO_ROOT, { APE_STACKS_DIR: lib });
  assert.notStrictEqual(r.status, 0);
  assert.ok(r.stderr.includes('manifest 不可读'), r.stderr);
});
