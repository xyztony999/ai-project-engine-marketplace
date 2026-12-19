// DSH 工作流模板：设计四阶段（D1→D4 串行）。/design 用它；/pipeline 把它作为第一段。
// 用法（engine/05-workflow-adapter.md §9）：注释块之后的内容作为 workflow 工具的 script，
// 下面的 META 作为 meta，args 传 { "module": "<模块名>", "requirement": "<D0 澄清摘要，可省>" }。
// 实例化时替换槽位：{ws.*} 按激活 profile 解析为实际路径；{engine.cli} 是 engine-cli 入口的实际路径；
// {engine.root} 是含 skills/ 与 engine/ 的目录（DSH 技能形态下是技能目录里的 references/）。
// 门控不在这里：脚本返回后由主会话执行 Gate 1（DSH 工作流不能跑命令、不能暂停等用户）。
// 断点续跑与增量：按 {ws.index} 只保留未完成阶段的 agent() 调用。
//
// META
// {
//   "name": "engine-design",
//   "description": "引擎流水线设计阶段：架构、PRD、API、交互四步串行",
//   "whenToUse": "/design，或 /pipeline 的设计段，在 DSH 上以工作流方式执行",
//   "phases": [
//     { "title": "设计：架构、PRD、API、交互", "detail": "四步串行，后一步读前一步的产物" }
//   ]
// }

const STAGE = {
  type: 'object',
  properties: {
    summary: { type: 'string' },
    artifacts: { type: 'array', items: { type: 'string' } },
  },
  required: ['summary'],
}

const moduleName = String(args.module)
const requirement = args.requirement === undefined ? '' : String(args.requirement)
const HEAD = '模块「' + moduleName + '」。' + (requirement ? '需求澄清摘要：' + requirement + '。' : '')
const COMMON = '产物归档后立即更新 {ws.index} 对应的 stage 状态。不要向用户提问，需要裁决的事写进 summary。'

// 把上一步的结果交代给下一步（子代理之间不共享上下文，只传摘要与产物路径）
function after(prev) {
  const paths = prev.artifacts || []
  return '上一步摘要：' + prev.summary + '。上一步产物：' + (paths.length ? paths.join('、') : '无') + '。'
}

phase('设计：架构、PRD、API、交互')
log('开始设计四阶段：' + moduleName)

const d1 = await agent(
  HEAD + '按 {engine.root}/skills/design/d1-architecture.md 执行 D1 架构设计：BA/AA/FL 三文档联动，归档到 {ws.architecture}/。' +
    '定义或变更了业务域、DDD 域归类时，运行 node {engine.cli} doccenter。' + COMMON,
  { label: '设计-架构', schema: STAGE },
)
if (!d1) return { ok: false, stoppedAt: 'D1', note: '架构设计未完成，后续阶段未开始；已归档的产物与状态有效' }

const d2 = await agent(
  HEAD + after(d1) + '按 {engine.root}/skills/design/d2-prd.md 执行 D2：先做 PRD 完备性检查，再做 DDD 领域建模，产物归档到 {ws.prd}/。' +
    '领域划分或领域对象有变时，运行 node {engine.cli} doccenter。' + COMMON,
  { label: '设计-PRD', schema: STAGE },
)
if (!d2) return { ok: false, stoppedAt: 'D2', note: 'PRD 未完成，D3、D4 未开始；已归档的产物与状态有效', d1 }

const d3 = await agent(
  HEAD + after(d2) + '按 {engine.root}/skills/design/d3-api.md 执行 D3 API 设计：功能类型判定、逐章生成、机械自检与逐条核查、变更摘要，' +
    '接口规约按 {stack.api_spec}，归档到 {ws.api}/。' + COMMON,
  { label: '设计-API', schema: STAGE },
)
if (!d3) return { ok: false, stoppedAt: 'D3', note: 'API 设计未完成，D4 未开始；已归档的产物与状态有效', d1, d2 }

const d4 = await agent(
  HEAD + after(d3) + '按 {engine.root}/skills/design/d4-interaction.md 执行 D4 交互设计：读取 API 文档推断页面结构，输出 PageSpec 到 {ws.interaction}/。' +
    '文案与指引/警告按人话写（ER-04），文档与示例不写敏感信息（ER-05）。' + COMMON,
  { label: '设计-交互', schema: STAGE },
)

return {
  ok: Boolean(d4),
  stoppedAt: d4 ? null : 'D4',
  d1,
  d2,
  d3,
  d4: d4 || '未完成',
  next: '主会话：执行 Gate 1 并把判定告诉用户',
}
