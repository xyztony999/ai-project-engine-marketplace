'use strict';
// DSH 工作流模板（engine/workflows/dsh-design.js、dsh-code.js、dsh-fix.js）控制流测试：
// 模板是 workflow 工具的脚本函数体，这里用桩钩子包住执行，验证顺序、并行、失败时的提前返回与提示词交接。
// 约定出处：DSH 官方仓库 docs/tool-catalog.md 的 workflow 一节；适配说明见 engine/05-workflow-adapter.md §9。
const { test } = require('node:test');
const nodeAssert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const WORKFLOWS_DIR = path.join(__dirname, '..', '..', 'workflows');
const DESIGN = 'dsh-design.js';
const CODE = 'dsh-code.js';
const FIX = 'dsh-fix.js';

// 模板 = 头部 // 注释块 + 空行 + 脚本函数体
function bodyOf(file) {
  const lines = fs.readFileSync(path.join(WORKFLOWS_DIR, file), 'utf8').split(/\r?\n/);
  let i = 0;
  while (lines[i].startsWith('//')) i++;
  return lines.slice(i).join('\n');
}

// META = 头部注释里 "// META" 到收尾 "// }" 之间的 JSON（提交 workflow 工具时原样作为 meta）
function metaOf(file) {
  const lines = fs.readFileSync(path.join(WORKFLOWS_DIR, file), 'utf8').split(/\r?\n/);
  const start = lines.indexOf('// META');
  nodeAssert.notStrictEqual(start, -1, `${file} 头部缺少 // META 块`);
  const out = [];
  for (const line of lines.slice(start + 1)) {
    out.push(line.replace(/^\/\/ ?/, ''));
    if (line.trim() === '// }') break;
  }
  return JSON.parse(out.join('\n'));
}

// 桩钩子：failLabels 里的 label 模拟子代理失败（agent() 返回 null）
function harness(failLabels = []) {
  const calls = [];
  const agent = (prompt, opts) => {
    calls.push({ prompt, opts });
    return Promise.resolve(failLabels.includes(opts.label)
      ? null
      : { summary: `${opts.label} 完成`, artifacts: [`{ws.x}/${opts.label}.md`] });
  };
  const parallel = async (thunks) => Promise.all(thunks.map((t) => t()));
  const run = (file, args) => new Function('agent', 'parallel', 'pipeline', 'phase', 'log', 'args', `return (async () => {\n${bodyOf(file)}\n})()`)(
    agent, parallel, () => { throw new Error('模板不应使用 pipeline()'); }, () => {}, () => {}, args,
  );
  return { calls, run };
}

test('DSH 模板：META 可解析，name 为短横线命名', () => {
  for (const file of [DESIGN, CODE, FIX]) {
    const meta = metaOf(file);
    nodeAssert.match(meta.name, /^[a-z][a-z0-9-]*$/);
    nodeAssert.ok(meta.description, `${file} 缺 description`);
    nodeAssert.strictEqual(meta.phases.length, 1);
  }
});

test('DSH 设计段：四步顺序执行，后一步提示词带前一步摘要与产物路径', async () => {
  const h = harness();
  const r = await h.run(DESIGN, { module: 'order', requirement: '做一个订单' });
  nodeAssert.strictEqual(h.calls.map((c) => c.opts.label).join(','), '设计-架构,设计-PRD,设计-API,设计-交互');
  nodeAssert.ok(h.calls[0].prompt.includes('需求澄清摘要：做一个订单'));
  nodeAssert.ok(!h.calls[0].prompt.includes('上一步摘要'));
  nodeAssert.ok(h.calls[1].prompt.includes('上一步摘要：设计-架构 完成'));
  nodeAssert.ok(h.calls[1].prompt.includes('{ws.x}/设计-架构.md'));
  nodeAssert.strictEqual(r.ok, true);
  nodeAssert.strictEqual(r.stoppedAt, null);
  nodeAssert.strictEqual(r.d4.summary, '设计-交互 完成');
  // schema 只用 DSH 允许的关键字，且至少要求 summary
  for (const c of h.calls) {
    nodeAssert.deepStrictEqual(Object.keys(c.opts.schema).sort(), ['properties', 'required', 'type']);
    nodeAssert.deepStrictEqual(c.opts.schema.required, ['summary']);
  }
});

test('DSH 设计段：某步失败 → 立即返回，不再派生后续阶段，保留已完成步骤', async () => {
  const h = harness(['设计-PRD']);
  const r = await h.run(DESIGN, { module: 'order' });
  nodeAssert.strictEqual(h.calls.length, 2);
  nodeAssert.strictEqual(r.ok, false);
  nodeAssert.strictEqual(r.stoppedAt, 'D2');
  nodeAssert.strictEqual(r.d1.summary, '设计-架构 完成');
  nodeAssert.strictEqual(r.d2, undefined);
});

test('DSH 设计段：最后一步失败 → ok=false 且 d4 标注未完成', async () => {
  const h = harness(['设计-交互']);
  const r = await h.run(DESIGN, { module: 'order' });
  nodeAssert.strictEqual(h.calls.length, 4);
  nodeAssert.strictEqual(r.ok, false);
  nodeAssert.strictEqual(r.stoppedAt, 'D4');
  nodeAssert.strictEqual(r.d4, '未完成');
});

test('DSH 代码段：后端与前端各派生一个子代理，提示词分别指向两端资产', async () => {
  const h = harness();
  const r = await h.run(CODE, { module: 'order' });
  nodeAssert.strictEqual(h.calls.length, 2);
  nodeAssert.ok(h.calls[0].prompt.includes('{stack.codegen.orchestrator_agent}') && h.calls[0].prompt.includes('{stack.code_root}'));
  nodeAssert.ok(h.calls[1].prompt.includes('{stack.frontend_orchestrator_agent}') && h.calls[1].prompt.includes('{stack.frontend_root}'));
  nodeAssert.strictEqual(r.ok, true);
  nodeAssert.strictEqual(r.backend.summary, '后端编排 完成');
  nodeAssert.strictEqual(r.frontend.summary, '前端编排 完成');
});

test('DSH 代码段：一端失败 → 另一端结果保留，ok=false', async () => {
  const h = harness(['前端编排']);
  const r = await h.run(CODE, { module: 'order' });
  nodeAssert.strictEqual(r.ok, false);
  nodeAssert.strictEqual(r.frontend, '未完成');
  nodeAssert.strictEqual(r.backend.summary, '后端编排 完成');
});

test('DSH 修复段：文档与后端、前端各派生一个子代理，提示词带问题陈述与受影响面，指向 fix skill', async () => {
  const h = harness();
  const r = await h.run(FIX, { module: 'order', problem: '下单失败报 500', scope: '改后端校验 + 修一个单测' });
  nodeAssert.strictEqual(h.calls.map((c) => c.opts.label).join(','), '修复-文档与后端,修复-前端');
  nodeAssert.ok(h.calls[0].prompt.includes('问题陈述与根因：下单失败报 500'));
  nodeAssert.ok(h.calls[0].prompt.includes('受影响面与验证项：改后端校验 + 修一个单测'));
  nodeAssert.ok(h.calls[0].prompt.includes('skills/fix/SKILL.md'));
  nodeAssert.ok(h.calls[1].prompt.includes('没有前端改动时 summary 写「无前端改动」'));
  nodeAssert.strictEqual(r.ok, true);
  nodeAssert.strictEqual(r.docBackend.summary, '修复-文档与后端 完成');
  nodeAssert.strictEqual(r.frontend.summary, '修复-前端 完成');
  for (const c of h.calls) nodeAssert.deepStrictEqual(c.opts.schema.required, ['summary']);
});

test('DSH 修复段：一端失败 → 另一端结果保留，ok=false', async () => {
  const h = harness(['修复-前端']);
  const r = await h.run(FIX, { module: 'order', problem: 'x' });
  nodeAssert.strictEqual(r.ok, false);
  nodeAssert.strictEqual(r.frontend, '未完成');
  nodeAssert.strictEqual(r.docBackend.summary, '修复-文档与后端 完成');
});
