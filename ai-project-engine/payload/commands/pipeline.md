---
description: 启动端到端流水线，从需求到代码的全流程自动化（工作流 / 多代理 / 会话编排三种执行方式）。
---

启动端到端流水线，从需求到代码的全流程自动化。

参数: $ARGUMENTS（模块名或需求描述）

> **入口在主会话完成，不委派给子代理**：能力探测、执行方式选择题、计划确认都只在这里做——子代理不能启动工作流，也不该向用户提问。pipeline agent 只负责会话编排模式下的执行。

## A. 入口（主会话）

1. Profile 绑定第 0 步（未激活 profile → 引导 /profile use）；读执行注册表（{engine.doc.pipeline-definition} §6，含 profile `execution:` 覆盖）
2. 判定启动模式（冷启动 / 断点续跑 / 增量，算法见 {engine.doc.pipeline-definition} §3），列出待执行阶段与各阶段的 mode / asset
3. **能力探测**（{engine.doc.workflow-adapter} §1）：本会话有没有工作流、有没有子代理
4. **执行方式选择题**（{engine.doc.workflow-adapter} §2），只给探测通过的选项：
   - 有工作流、有子代理：工作流模式 / 多代理模式 / 会话编排模式（ZCode 默认推荐工作流，DSH 默认推荐多代理）
   - 只有子代理：多代理模式 / 会话编排模式
   - 两项都没有：会话编排模式
   - 某项探测不过时不提供对应方式，并说明是哪一项不过、怎么恢复
5. **计划确认**（一道选择题问完）：阶段清单可增删、阶段 mode 可临时改（不回写 profile）；Gate 判定为 WARN 时怎么处理（继续并记录 / 暂停等我确认）
6. 冷启动：D0 需求澄清在主会话完成，得到需求澄清摘要

第 4、5 步有提问工具就用提问工具；没有就把选项作为本轮回复，用户答复后下一轮接着走，不重复已完成的入口步骤。

## B. 执行

- **工作流模式**：
  - ZCode：主会话先加载 dynamic-workflows 技能；执行注册表为引擎默认时直接运行通用脚本 `engine/workflows/pipeline-generic.dwf.ts`（参数 `repo` / `module` / `requirement` 等，槽位运行时解析，见 {engine.doc.workflow-adapter} §4.1），入口计划改过阶段的 mode / asset / model 时再按 `engine/workflows/pipeline.dwf.ts` 模板实例化
  - DSH：按 `engine/workflows/dsh-design.js` 与 `engine/workflows/dsh-code.js` 分两段提交，Gate 1、编译与测试、Gate 2 在两段之间和之后由主会话执行
- **多代理模式**：主会话自己编排，按 {engine.doc.workflow-adapter} §10 每个阶段组派一个子代理；门控与命令检查留在主会话
- **会话编排模式**：把「启动模式 + 确认后的阶段计划 + WARN 策略 + 需求澄清摘要」交给 pipeline agent——插件模式下用 Agent 工具委派（subagent_type `ai-project-engine:pipeline`）；没有 Agent 工具的环境读取 `.claude/agents/pipeline.md`，在当前会话执行同一职责

## C. 收尾

- 每阶段完成后更新 {ws.index}；三种执行方式的产物落点与状态协议一致
- 领域划分/领域模型有变更时运行 `node {engine.cli} doccenter` 刷新 doc-center.json（DR-04）；功能/用法有变化的交付同步更新 README 等项目文档（DR-03）
- Gate 检查：ZCode 工作流模式经暂停机制等确认；多代理模式与 DSH 工作流模式在主会话执行、把判定告诉用户；会话编排模式按入口确认的 WARN 策略处理
- 回退：工作流运行中用户叫停或环境失效 → 转多代理模式或会话编排，从 `{ws.index}` 断点继续，不重复已完成阶段
