# engine-gui 能力增强文档集

> 起因：客户端经 redesign + Vue3/Tauri 两轮演进后，定位仍是"已存在项目的看板与操作台"——
> 项目生命周期前后两端（新想法起步、设计过程中的编辑/修复/回看）均不覆盖。
> 用户原话："对于我有新想法，现在不是得在这个工作区里先建立好最初的文档，再在管项目的文件夹
> 里面新建吗？这个能否在客户端里实现一套流程？然后，讨论下还能改进哪些方面？"
> 三项范围决策经选择题当面确认（独立仓直建 / 到开跑 / 附加改进四项全做），见 00 §3。

| # | 文档 | 阶段 | 内容 |
|---|------|------|------|
| 1 | [00-requirement-clarification.md](00-requirement-clarification.md) | D0 | 痛点 P1~P5、决策 D-W1~7/D-H1、FR-W/D/C/F/H、非目标、完备性自检 |
| 2 | [01-architecture-design.md](01-architecture-design.md) | D1 | 五特性落位、向导落地序列与骨架模板（D-W7 摆位）、驾驶舱/编辑/修复/历史机制、影响面与风险 |
| 3 | [02-api-contract.md](02-api-contract.md) | D2+D3 | 领域模型四实体、六新端点契约、命令映射表、错误码 E-WIZ/E-DOC/E-FIX、测试规划 |
| 4 | [03-interaction-design.md](03-interaction-design.md) | D4 | 向导三步 PageSpec、驾驶舱流水线条、修复表单、历史时间线、文档编辑态、反馈总表 |
| 5 | [04-gate1-report.md](04-gate1-report.md) | Gate 1 | 门控自检：PASS（W-1/W-2 当场收敛；适用子集执行，业务建模项 N/A 有因） |

**与既有资产的关系**：engine-gui-redesign（三视图/组合激活/引擎设置）行为全部保留，本轮纯增量；
core.js 契约零变更（复用 activateCombo/srcRootFor/readManifests）；04-asset-migration 降级为
存量项目工具（新项目走独立仓直建，迁出环节消失）。
