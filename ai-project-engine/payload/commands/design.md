---
description: 仅执行设计阶段（D0-D4 + Gate 1，双轨：ZCode 工作流 / 会话编排），不生成代码。
---

仅执行设计阶段（D0-D4 + Gate 1），不生成代码。

参数: $ARGUMENTS（模块名或需求描述）

执行步骤:
1. 调用 design skill（先完成其 Profile 绑定第 0 步；未激活 profile 时引导 /profile use）
2. 读取执行注册表（{engine.doc.pipeline-definition} §6，含 profile execution: 覆盖）确定 design/gate1 阶段的执行方式；subagent 委派或工作流方式均按注册表分派
3. **双轨选择**（{engine.doc.workflow-adapter} §2）：
   - 环境探测：当前 CLI 为 ZCode 且 CreateWorkflow 可用 → 推荐**工作流模式**；否则仅提供会话编排模式
   - 向用户呈现执行模式选择题；工作流模式下按 `engine/workflows/design.dwf.ts` 模板实例化脚本启动（冷启动时 D0 在主会话完成后再启动工作流）
4. 从D0开始，执行到D4（D1-D4 方法论在 design skill 的 d1~d4 分册，按需加载）
5. 执行Gate 1门控检查（validation skill；编号源 engine-rules.md G1-01~G1-11）
6. 输出设计文档到激活工作区（{ws.architecture}/{ws.prd}/{ws.api}/{ws.interaction}）
7. 更新状态索引 {ws.index}

回退规则：工作流模式运行中用户叫停或环境失效 → 转会话编排轨从 `{ws.index}` 断点继续，不重复已完成阶段。

下一步：设计完成后运行 /feature 生成后端代码，或 /pipeline 继续端到端流水线。
