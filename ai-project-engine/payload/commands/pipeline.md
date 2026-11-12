---
description: 启动端到端流水线（双轨：ZCode 工作流 / 会话编排），从需求到代码的全流程自动化。
---

启动端到端流水线，从需求到代码的全流程自动化。

参数: $ARGUMENTS（模块名或需求描述）

执行步骤:
1. 调用 pipeline agent（完成其 Profile 绑定第 0 步与执行注册表读取；未激活 profile 时引导 /profile use）
2. pipeline agent 自动判断启动模式（冷启动/断点续跑/增量）
3. **双轨选择**（{engine.doc.workflow-adapter} §2）：
   - 环境探测：当前 CLI 为 ZCode 且 CreateWorkflow 可用 → 推荐**工作流模式**；否则仅提供会话编排模式
   - 向用户呈现执行模式选择题；工作流模式下按 `engine/workflows/pipeline.dwf.ts` 模板实例化脚本启动（冷启动时 D0 在主会话完成后再启动工作流）
4. 按流水线阶段执行，Gate 检查时暂停等待确认（工作流轨经 hole 暂停；会话轨对话确认）
5. 每阶段完成后更新 {ws.index}；两条轨的产物落点与状态协议一致

回退规则：工作流模式运行中用户叫停或环境失效 → 转会话编排轨从 `{ws.index}` 断点继续，不重复已完成阶段。
