# 05 — 工作流适配（Workflow Adapter）

> ZCode 动态工作流（CreateWorkflow 工具链）与引擎流水线的适配规范：环境探测、双轨选择、启动模式映射、Gate 语义映射。执行注册表（{engine.doc.pipeline-definition} §6）中 `mode: workflow` 的阶段按本手册执行；脚本参考模板：`{engine.root}/engine/workflows/pipeline.dwf.ts`（端到端）与 `{engine.root}/engine/workflows/design.dwf.ts`（设计阶段单跑）。

## 1. 环境探测

进入工作流轨前探测：

| 探测项 | 方法 | 不满足时 |
|--------|------|---------|
| 当前 CLI 是否 ZCode | 会话内 CreateWorkflow 工具可用 | 降级：会话编排轨（subagent/session），并向用户说明 |
| dynamic-workflows 技能 | 调用 CreateWorkflow 前须已加载（工具拒绝未加载调用） | 先 Skill(dynamic-workflows) |

## 2. 双轨选择协议（/pipeline 与 /design 入口第 1 步）

向用户呈现执行模式选择题（两个入口同一协议）：

- **工作流模式**（ZCode 可用时默认推荐）：D1-D4/Gate/B/F 编排为动态工作流后台执行，B/F 并行，Gate 暂停等确认，可中途修订（AmendWorkflow）。/design 用 design.dwf.ts（止步 Gate 1 与设计交付，无 B/F/Gate 2/编译门控）
- **会话编排模式**（回退轨）：现有会话内编排（/pipeline 经 pipeline agent，/design 直接按 design skill 步骤），行为与历史版本一致

> 边界：/validate 不设工作流轨——单 Gate 检查是单次委派场景，用 Agent 工具委派 validation 执行即可。

选择结果只影响**执行方式**；阶段输入/产物/落点、`{ws.index}` 状态写回协议两轨完全一致。

## 3. 启动模式 ↔ 工作流机制映射

| 引擎启动模式（{engine.doc.pipeline-definition} §3） | 工作流机制 |
|------|-----------|
| 冷启动 | 新 run：**D0 需求澄清在主会话完成**（对话式澄清不适合无人值守），工作流脚本从 D1 起编排 |
| 断点续跑 | 优先 `ResumeWorkflowRun` 恢复该项目既有 run（`ListWorkflowRuns` 查找）；无可恢复 run 或工作区已偏离时按 `{ws.index}` 剩余阶段构建新脚本 |
| 增量 | `AmendWorkflow`：编辑既有 run 脚本按变更裁剪阶段后修订（命名的子代理缓存导入，未变阶段零 token 重放） |

**事实源纪律**：`{ws.index}` 是断点续跑唯一事实源；工作流 run 状态（completed/stopped/errored）仅是执行层视图，两者冲突时以 `{ws.index}` 为准重新裁剪。/design 单跑的断点续跑/增量同样按 `{ws.index}` 的 stages（requirement/api/interaction）裁剪，只用 design.dwf.ts 的对应阶段。

## 4. 脚本构建规则

按入口选模板——/pipeline 用 `engine/workflows/pipeline.dwf.ts`，/design 用 `engine/workflows/design.dwf.ts`——并按以下顺序实例化：

1. **注册表 persona 注入**：解析执行注册表后，将各阶段 asset（SKILL.md 分册 / agent 文件）正文作为子代理 system/persona；`mode: session` 的阶段不进工作流（留主会话执行）
2. **槽位替换**：模板中的 {ws.*}/{stack.*}/{conv.*} 等槽位按激活 profile 解析为实际路径
3. **args 声明**：`module`（必填）与 `requirement`（D0 澄清摘要）作为脚本参数
4. **编译验证**：固定逻辑（files/world 部分）可先经 `EvalWorkflowSnippet` 验证；完整脚本提交 `CreateWorkflow`，诊断时**编辑草稿文件后以 path 重交**，不整段重贴

## 5. Gate 语义映射

| 门控语义 | 工作流实现 |
|---------|-----------|
| PASS → 继续 | 门控子代理 typed result `verdict: "PASS"`，直接进入下一 phase |
| WARN → 用户确认后继续 | `hole()` 暂停，呈现 WARN 建议项；用户确认 proceed 后继续，确认记录由门控子代理写入报告 |
| FAIL → 阻断修复 | `hole()` 暂停；修复路径二选一——a) 用户指派修复后在同 run 内有界循环重跑本 Gate；b) 用户叫停（run 置 stopped），修复后 Resume 或 Amend |
| 门控报告 | 门控子代理按 validation skill 报告模板写 `{ws.reports}/{gate}-{module}-{date}.md` |

子代理执行中被门控/矛盾指令卡死时走 escalation（`ResolveWorkflowQuestion` 回答，脚本本身的缺陷走 AmendWorkflow）。

## 6. 状态回写与交付

- **每阶段归档即回写**：各阶段 ask 的指令中明确包含"产物归档后立即按 §5 协议更新 {ws.index} 对应 stage/gates"（断电安全，run 中断不丢进度）
- **看板**：`artifact.board` 声明流水线阶段看板，每阶段 `report({stage, status}, ...)` 投射
- **交付**：run 结束发布交付报告 `artifact.markdown`（primary），`return` 按 dynamic-workflows 的 WorkflowReport 形态（conclusion / findings / verified / notCovered）
- **复用**：用户认可某次实例化脚本后可建议 `SaveWorkflow` 存为项目级 `.zcode/workflows/engine-pipeline.dwf.ts`（先征得同意）

## 7. 模型纪律

- `subagent_model` / persona `model` **仅在用户明示时设置**（写用户给的名字）；不主动跨 provider 选模型
- 轻量判定类子代理若想换更轻模型，先问用户（模型/provider/节省量），得到肯定再写

## 8. 边界与降级

- **Codex / Claude Code 环境**：无 CreateWorkflow → 工作流轨不可用，一律会话编排轨（codex 路由技能已注明）
- **注册表 mode: workflow 但环境不支持**：按 pipeline agent 的降级规则改 session 执行并向用户说明
- **工作流子代理不得调用 CreateWorkflow**（无嵌套）；需要拆分的子任务在脚本内以更多子代理表达
