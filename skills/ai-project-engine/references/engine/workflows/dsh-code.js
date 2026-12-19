// DSH 工作流模板：代码生成（后端与前端并行）。/pipeline 的第二段，Gate 1 通过后提交。
// 用法（engine/05-workflow-adapter.md §9）：注释块之后的内容作为 workflow 工具的 script，
// 下面的 META 作为 meta，args 传 { "module": "<模块名>" }。
// 实例化时替换槽位：{ws.*} 按激活 profile 解析为实际路径；{engine.root} 是含 skills/ 与 engine/ 的目录；
// {stack.codegen.orchestrator_agent} 与 {stack.frontend_orchestrator_agent} 解析为子代理能读到的实际文件路径；
// {stack.code_root} 与 {stack.frontend_root} 是两端的代码输出目录。
// 门控与命令检查不在这里：脚本返回后由主会话跑编译与测试、执行 Gate 2。
// 断点续跑：按 {ws.index} 只保留未完成那一端的 agent() 调用（parallel 里留一个也可以）；
// 激活链没有前端栈时，删掉前端那一个。
//
// META
// {
//   "name": "engine-code",
//   "description": "引擎流水线代码生成阶段：后端与前端并行",
//   "whenToUse": "/pipeline 的代码生成段，在 DSH 上以工作流方式执行",
//   "phases": [
//     { "title": "后端与前端代码生成", "detail": "两端各一个子代理，同时进行" }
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
const COMMON = '遵循 {engine.root}/rules/engine-rules.md 与激活栈的规则；文案与指引/警告按人话写（ER-04），代码/文档/测试不写敏感信息（ER-05）。' +
  '完成后立即更新 {ws.index} 对应的 stage 状态。不要向用户提问，需要裁决的事写进 summary。'

phase('后端与前端代码生成')
log('开始代码生成：' + moduleName)

const results = await parallel([
  () => agent(
    '模块「' + moduleName + '」。按 {stack.codegen.orchestrator_agent} 这个文件（后端代码生成编排 agent）执行 B1-B7：' +
      '读取 {ws.api}/ 下的设计文档，把代码与测试生成到 {stack.code_root}。' + COMMON,
    { label: '后端编排', schema: STAGE },
  ),
  () => agent(
    '模块「' + moduleName + '」。按 {stack.frontend_orchestrator_agent} 这个文件（前端代码生成编排 agent）执行 F1-F4：' +
      '读取 {ws.interaction}/ 下的 PageSpec，把页面、组件、路由与 Mock 生成到 {stack.frontend_root}。' + COMMON,
    { label: '前端编排', schema: STAGE },
  ),
])

const backend = results[0]
const frontend = results[1]

return {
  ok: Boolean(backend && frontend),
  backend: backend || '未完成',
  frontend: frontend || '未完成',
  next: '主会话：跑编译与测试，按退出码判断 → 执行 Gate 2 → 交付',
}
