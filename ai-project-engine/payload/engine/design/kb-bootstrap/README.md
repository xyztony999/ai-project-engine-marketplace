# /profile kb 冷启动机制设计文档集

> 📎 **全文级参考示例声明（exms，历史项目考古）**：本文中出现的 EXMS/ai-exms-engine 及其产物（PRD 三件套、Q1-Q9 等）均为 git 历史中的参考实现示例，仅助理解机制来源，不参与执行。

> 业务侧没有现成知识库时，用需求文档/痛点清单等原始材料替代，由引擎提取生成 knowledge 四类 + workspace 初始化，复刻 ai-exms-engine 时期"只有痛点也能生成全套文档"的体验。

| # | 文档 | 阶段 | 内容 |
|---|------|------|------|
| 1 | [00-requirement-clarification.md](00-requirement-clarification.md) | D0+D2 | EXMS 考古、现状堵点、KB-01~03 决策、FR-K1~K7、完备性自检 |
| 2 | [01-mechanism-design.md](01-mechanism-design.md) | D1 | 三阶段机制、材料分类、提取映射表、增量合并、分级缺口、溯源 |
| 3 | [02-command-contract.md](02-command-contract.md) | D3 | /profile kb 命令契约、产物 schema、错误码、与 check/use 衔接 |
| 4 | [03-interaction-flow.md](03-interaction-flow.md) | D4 | 首跑/增量/澄清循环交互流、报告模板 |
| 5 | [04-gate1-report.md](04-gate1-report.md) | Gate 1 | 设计门控自检报告 |

## 与引擎既有资产的关系

- **复用 D0 方法论**（0.1 解析业务概念 / 0.4 逐项澄清），输出目标从"单次设计输入"变为"沉淀进 profiles/{name}/knowledge/"
- **对齐 03-extension-guide §2**：四类 knowledge 的生成格式即其"必须回答的问题"
- **挂载 /profile 命令族**（07-profile-command-spec）：kb 为 create 与 check 之间的可重复阶段
- **不越权**：不生成 D1 三文档（/design 职责）；激活后的单需求 D0 澄清照常执行

## 实施影响面（设计先行，实施另排期）

| 资产 | 改动 |
|------|------|
| .claude/skills/profile/SKILL.md（或 commands/profile.md） | 新增 kb 子命令节 |
| engine/07-profile-command-spec.md（§8） | 增补 §kb 规格引用本设计集 |
| engine/03-extension-guide.md §1 | 七步表第 2 步改为"填 knowledge（或 /profile kb 从材料生成）" |
| CLAUDE.md 入口命令表 | /profile 行补 kb 说明 |
| engine/INDEX.md | 实施完成后登记模块状态 |
