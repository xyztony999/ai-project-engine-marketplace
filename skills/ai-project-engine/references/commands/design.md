---
description: 仅执行设计阶段（D0-D4 + Gate 1，工作流 / 多代理 / 会话编排三种执行方式），不生成代码。
---

仅执行设计阶段（D0-D4 + Gate 1），不生成代码。

参数: $ARGUMENTS（模块名或需求描述）

> 能力探测、执行方式选择题都在主会话完成，不委派给子代理。

执行步骤:
1. 调用 design skill（先完成其 Profile 绑定第 0 步；未激活 profile 时引导 /profile use——纯引擎态引擎仓自身维护除外，不要求 profile）
2. 读取执行注册表（{engine.doc.pipeline-definition} §6，含 profile execution: 覆盖）确定 design/gate1 阶段的执行方式
3. **能力探测**（{engine.doc.workflow-adapter} §1）：本会话有没有工作流、有没有子代理
4. **执行方式选择题**（{engine.doc.workflow-adapter} §2），只给探测通过的选项：有工作流时给"工作流模式 / 多代理模式 / 会话编排模式"，只有子代理时给"多代理模式 / 会话编排模式"。说明默认推荐项；某项探测不过时说明是哪一项、怎么恢复。有提问工具就用，没有就把选项作为本轮回复
5. 执行 D0-D4（D1-D4 方法论在 design skill 的 d1~d4 分册，按需加载）：
   - **D0 在任何模式下都由主会话（入口）按 design skill 的 D0 节完成**（对话式澄清不适合交给子代理/工作流），下面三种方式从 D1 起跑
   - **工作流模式**：ZCode 先加载 dynamic-workflows 技能，按 `engine/workflows/design.dwf.ts` 实例化并启动；DSH 按 `engine/workflows/dsh-design.js` 提交
   - **多代理模式**：主会话按 {engine.doc.workflow-adapter} §10 编排——设计派一个子代理连续做完 D1-D4，Gate 1 另派一个只读子代理
   - **会话编排模式**：在主会话按 design skill 逐步执行
6. 执行 Gate 1 门控检查（validation skill；编号源 engine-rules.md G1-01~G1-11）。ZCode 工作流模式里由脚本内的门控阶段完成并暂停等你确认；其余方式在主会话执行，把判定告诉用户
7. 输出设计文档到激活工作区（{ws.architecture}/{ws.prd}/{ws.api}/{ws.interaction}）
8. 更新状态索引 {ws.index}；领域划分/领域模型有变更时运行 `node {engine.cli} doccenter` 刷新 doc-center.json（engine-rules DR-04）

回退规则：工作流模式运行中用户叫停或环境失效 → 转多代理模式或会话编排，从 `{ws.index}` 断点继续，不重复已完成阶段。

下一步：设计完成后运行 /feature 生成后端代码，或 /pipeline 继续端到端流水线。
