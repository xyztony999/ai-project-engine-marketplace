// DSH 工作流模板：修复模式（Step 4 只改受影响项）。/fix 在 DSH 上点名工作流时用。
// 用法（engine/05-workflow-adapter.md §9）：注释块之后的内容作为 workflow 工具的 script，
// 下面的 META 作为 meta，args 传 { "module": "<模块名>", "problem": "<问题陈述与根因>", "scope": "<受影响面与验证项，可省>" }。
// 定位、受影响面判定与修复计划确认已在主会话完成（fix skill Step 1–3）；DSH 工作流不能跑命令、不能暂停，
// 所以轻量验证（Step 5）与写回 / 交付（Step 6）回主会话做。
// 只有一端受影响时：把对应的 agent 调用删掉（或让它返回「无改动」）。
//
// META
// {
//   "name": "engine-fix",
//   "description": "引擎修复模式：只改受影响项（文档小节、后端、前端），轻量验证回主会话做",
//   "whenToUse": "/fix 在 DSH 上以工作流方式执行时",
//   "phases": [
//     { "title": "修复：只改受影响项", "detail": "文档与后端、前端各一个子代理；没有改动的分支返回「无改动」" }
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
const problem = String(args.problem)
const scope = args.scope === undefined ? '' : String(args.scope)
const HEAD = '模块「' + moduleName + '」。问题陈述与根因：' + problem + '。' + (scope ? '受影响面与验证项：' + scope + '。' : '')
const COMMON = '只改受影响项，不做范围外的顺手改；设计文档只改受影响的小节并写更新记录版本号，不重生成整篇、不做 Gate 1。' +
  '文案与指引/警告按人话写（ER-04），代码/文档/测试不写敏感信息（ER-05）。完成后更新 {ws.index} 受影响 stage 的 note（status 不回退）。' +
  '不要向用户提问，需要裁决的事写进 summary。'

phase('修复：只改受影响项')
log('开始修复：' + moduleName)

const results = await parallel([
  () => agent(
    HEAD + '按 {engine.root}/skills/fix/SKILL.md 的 Step 4 执行文档与后端部分：设计文档受影响节、后端代码出错处与测试、需要同步的项目文档（DR-03）；改了什么与文件路径写进 summary / artifacts。' + COMMON,
    { label: '修复-文档与后端', schema: STAGE },
  ),
  () => agent(
    HEAD + '按 {engine.root}/skills/fix/SKILL.md 的 Step 4 执行前端部分：只改前端受影响处并补测试；没有前端改动时 summary 写「无前端改动」、artifacts 返回空数组。' + COMMON,
    { label: '修复-前端', schema: STAGE },
  ),
])

const docBackend = results[0]
const frontend = results[1]

return {
  ok: Boolean(docBackend && frontend),
  docBackend: docBackend || '未完成',
  frontend: frontend || '未完成',
  next: '主会话：按 fix skill Step 5 做轻量验证（编译 + 受影响的测试 + 范围规则扫描 + 契约核对，最多 3 轮）→ Step 6 写回与交付',
}
