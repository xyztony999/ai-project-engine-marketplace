'use strict';
// lib/yaml 极简 YAML 子集解析器：固定夹具（D-SM-17.2：不再读引擎仓 profiles/）+ 边界与报错
const test = require('node:test');
const assert = require('node:assert');
const path = require('node:path');
const yaml = require('../lib/yaml');

const REPO_ROOT = path.resolve(__dirname, '..', '..', '..');
const FIXTURES = path.join(__dirname, 'fixtures', 'yaml');

test('夹具 profile.yaml：node-nestjs-mongo（流式数组/引号值/键后注释）', () => {
  const m = yaml.parseFile(path.join(FIXTURES, 'node-nestjs-mongo.yaml'));
  assert.deepStrictEqual(m.stack.layers, ['backend']);
  assert.deepStrictEqual(m.stack.requires_env, ['BACKEND_ROOT']);
  assert.strictEqual(m.stack.build.command, 'npm run build');
  assert.strictEqual(m.stack.build.module_pattern, '{service}');
  assert.strictEqual(m.stack.scaffold.params.app_name, '{profile}-core');
  assert.strictEqual(m.stack.scaffold.params.npm_scope, '@{profile}');
  assert.strictEqual(m.stack.scaffold.params.service_dir, 'server');
  assert.deepStrictEqual(m.stack.validation.rules, ['rules/node-rules.md']);
  // 键后直接跟注释（`params:   # ...`）应视为无值进入子块
  assert.ok(m.stack.scaffold && m.stack.scaffold.params);
  assert.deepStrictEqual(m.assets.agents, [
    'agents/orchestrator.md',
    'agents/init.md',
  ]);
  assert.deepStrictEqual(m.assets.skills, ['skills/node-specs']);
  assert.deepStrictEqual(m.assets.rules, ['rules/node-rules.md']);
});

test('夹具 profile.yaml：vue3-engine（值后注释）', () => {
  const m = yaml.parseFile(path.join(FIXTURES, 'vue3-engine.yaml'));
  assert.strictEqual(m.profile.name, 'vue3-engine');
  assert.strictEqual(m.stack.build.command, 'pnpm typecheck'); // 引号值 + 尾注释
  assert.deepStrictEqual(m.stack.validation.rules, ['rules/frontend-rules.md', 'rules/selfcheck.md']);
  assert.strictEqual(m.stack.codegen.frontend_agent, 'agents/frontend-orchestrator.md');
});

test('标量类型：整数/布尔/null/空数组', () => {
  const m = yaml.parse('a: 1\nb: true\nc: false\nd: null\ne: []\nf:\n');
  assert.strictEqual(m.a, 1);
  assert.strictEqual(m.b, true);
  assert.strictEqual(m.c, false);
  assert.strictEqual(m.d, null);
  assert.deepStrictEqual(m.e, []);
  assert.strictEqual(m.f, null);
});

test('流式数组中的引号项与空项', () => {
  const m = yaml.parse('list: ["a, b", \'c\', d]\n');
  assert.deepStrictEqual(m.list, ['a, b', 'c', 'd']);
});

test('整行注释与空行被忽略', () => {
  const m = yaml.parse('# 头注释\n\nkey: value\n   # 缩进注释\n');
  assert.deepStrictEqual(m, { key: 'value' });
});

test('块式标量列表与嵌套 map', () => {
  const m = yaml.parse('top:\n  mid:\n    leaf: v\n  items:\n    - one\n    - two\n');
  assert.strictEqual(m.top.mid.leaf, 'v');
  assert.deepStrictEqual(m.top.items, ['one', 'two']);
});

test('列表项为 map（- key: v）+ 流式 map 值', () => {
  const m = yaml.parse('modules:\n  - name: engine\n    domain: platform\n    stages:\n      api: { status: complete, note: "契约 v1" }\n');
  assert.strictEqual(m.modules.length, 1);
  assert.strictEqual(m.modules[0].name, 'engine');
  assert.strictEqual(m.modules[0].domain, 'platform');
  assert.strictEqual(m.modules[0].stages.api.status, 'complete');
  assert.strictEqual(m.modules[0].stages.api.note, '契约 v1');
});

test('真实 INDEX.md frontmatter（dash-map 条目 + 流式 map）回归', () => {
  const fs = require('node:fs');
  const md = fs.readFileSync(path.join(REPO_ROOT, 'engine', 'INDEX.md'), 'utf8');
  const m = md.match(/^---\r?\n([\s\S]*?)\r?\n---/);
  const data = yaml.parse(m[1]);
  assert.ok(Array.isArray(data.modules));
  assert.ok(data.modules.length >= 2);
  assert.ok(data.modules.every((mo) => mo.name && (mo.stages || mo.gates)));
  const engineMod = data.modules.find((mo) => mo.name === 'engine');
  assert.strictEqual(engineMod.stages.requirement.status, 'complete');
});

test('报错：tab 缩进', () => {
  assert.throws(() => yaml.parse('a:\n\tb: 1\n'), /tab/);
});

test('报错：block scalar', () => {
  assert.throws(() => yaml.parse('a: |\n  text\n'), /block scalar/);
});

test('报错：引号未闭合', () => {
  assert.throws(() => yaml.parse('a: "unclosed\n'), /引号/);
});

test('块式列表的流式 map 项：INDEX pipeline 条目形态（- {k: v, …} 整条对象化）', () => {
  const d = yaml.parse([
    'pipeline:',
    '  - { id: a-1, title: 需求澄清, status: complete, path: 05-reports/D0.md, note: 说明：含中文冒号、顿号与（括号） }',
    '  - { id: a-2, title: 架构设计, status: complete }',
    'modules:',
    '  - { name: mod-a, domain: core, stages: { requirement: { status: complete } } }',
  ].join('\n'));
  assert.strictEqual(d.pipeline.length, 2);
  assert.strictEqual(d.pipeline[0].id, 'a-1');
  assert.strictEqual(d.pipeline[0].title, '需求澄清');
  assert.strictEqual(d.pipeline[0].status, 'complete');
  assert.ok(d.pipeline[0].note.includes('说明：含中文冒号'));
  assert.strictEqual(d.pipeline[1].id, 'a-2');
  assert.strictEqual(d.modules[0].domain, 'core');
  assert.strictEqual(d.modules[0].stages.requirement.status, 'complete');
});
