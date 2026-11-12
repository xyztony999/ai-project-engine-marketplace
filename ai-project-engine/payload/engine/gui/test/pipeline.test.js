'use strict';
// pipeline 多模块聚合单测（2026-11-11 修复）：项目级状态聚合全部 modules，
// 缺 key / n/a 模块不拖累；单模块项目行为与旧版一致。

const test = require('node:test');
const assert = require('node:assert');
const { parsePipeline } = require('../lib/pipeline.js');

const md = (modules) => `---\nmodules:\n${modules.map((m) => `  - name: ${m.name}\n    stages:\n${Object.entries(m.stages || {}).map(([k, v]) => `      ${k}: {status: '${v}'}`).join('\n')}\n    gates:\n${Object.entries(m.gates || {}).map(([k, v]) => `      ${k}: {status: '${v}'}`).join('\n')}`).join('\n')}\n---\n`;

const done = () => ({ requirement: 'complete', api: 'complete', interaction: 'complete', backend: 'complete', frontend: 'complete' });

test('单模块：全 complete → delivered（行为与旧版一致）', () => {
  const r = parsePipeline(md([
    { name: 'm', stages: done(), gates: { gate1: 'pass', gate2: 'pass' } },
  ]));
  assert.strictEqual(r.current, 'delivered');
  assert.strictEqual(r.reason, null);
});

test('modules[0] 是引导切片时不再锁死 design（多模块聚合）', () => {
  const r = parsePipeline(md([
    { name: 'onboarding', stages: { requirement: 'complete', validation: 'complete' }, gates: { gate1: 'not_applicable', gate2: 'not_applicable' } },
    { name: 'm1', stages: done(), gates: { gate1: 'pass', gate2: 'pass' } },
  ]));
  assert.strictEqual(r.current, 'delivered');
  assert.strictEqual(r.stages.find((s) => s.id === 'design').status, 'complete');
});

test('任一声明模块 in_progress → 段 in_progress；current 指向首个开放段', () => {
  const r = parsePipeline(md([
    { name: 'a', stages: { requirement: 'complete', api: 'complete', interaction: 'complete' }, gates: { gate1: 'pass', gate2: 'pass' } },
    { name: 'b', stages: { requirement: 'complete', api: 'complete', interaction: 'partial', backend: 'pending', frontend: 'pending' }, gates: { gate1: 'pass', gate2: 'pending' } },
  ]));
  assert.strictEqual(r.current, 'design');
  assert.strictEqual(r.stages.find((s) => s.id === 'design').status, 'in_progress');
  assert.strictEqual(r.stages.find((s) => s.id === 'gate2').status, 'in_progress');
});

test('缺 key 模块不拖累；全部声明模块 complete → 段 complete', () => {
  const r = parsePipeline(md([
    { name: 'rec', stages: { validation: 'complete' }, gates: {} },
    { name: 'core', stages: done(), gates: { gate1: 'pass', gate2: 'pass' } },
  ]));
  for (const s of r.stages) assert.strictEqual(s.status, 'complete', s.id);
  assert.strictEqual(r.current, 'delivered');
});

test('warn 归一为 in_progress；n/a 族归一为不参与', () => {
  const r = parsePipeline(md([
    { name: 'a', stages: done(), gates: { gate1: 'warn', gate2: 'pass' } },
    { name: 'b', stages: { validation: 'complete' }, gates: { gate1: 'n/a' } },
  ]));
  assert.strictEqual(r.current, 'gate1');
  assert.strictEqual(r.stages.find((s) => s.id === 'gate1').status, 'in_progress');
});

test('无 modules → no-modules；无 frontmatter → no-index', () => {
  assert.strictEqual(parsePipeline('---\nmodules: []\n---\n').reason, 'no-modules');
  assert.strictEqual(parsePipeline('no frontmatter').reason, 'no-index');
});
