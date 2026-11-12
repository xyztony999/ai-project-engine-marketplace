# engine-gui 交互重设计文档集

> 起因：2026-09-27 客户端实测（web 壳 + Electron 壳全链路）确认功能健全但交互与能力有缺口——
> 用户原话："应该是点击每个项目，进去再确认 doctor 等功能，要不然操作太乱了。然后还得可以设置引擎的
> 位置，各个项目的位置，各个项目可以自由选择引擎内的技术栈"。
> 两项契约级决策（引擎位置语义 / 栈选择语义）经用户当面确认，见 00 §3。

| # | 文档 | 阶段 | 内容 |
|---|------|------|------|
| 1 | [00-requirement-clarification.md](00-requirement-clarification.md) | D0 | 现状痛点 P1~P5、决策 D-1/D-2（含派生 D-2a~c）、FR-R1~R5、完备性自检 |
| 2 | [01-architecture-design.md](01-architecture-design.md) | D1 | 两级导航 + 全局设置、引擎位置解耦（lib/engine.js）、激活模型演进（组合激活/engine:// 双锚/doctor 三态）、影响面 |
| 3 | [02-api-contract.md](02-api-contract.md) | D2+D3 | 领域模型、settings/PATCH-root/activate 端点契约、错误码 E-ROOT/E-CMB、测试规划 |
| 4 | [03-interaction-design.md](03-interaction-design.md) | D4 | 三页 PageSpec（列表/详情/设置）、激活区交互细则、关键交互流、反馈总表 |
| 5 | [04-gate1-report.md](04-gate1-report.md) | Gate 1 | 门控自检：PASS 附 W-1/W-2（适用子集执行，业务建模项 N/A 有因） |

## 核心结论速览

| 需求 | 方案 |
|------|------|
| 操作太乱 | 列表页卡片只读化（整卡进入 + hover 移除），操作全部收进详情页三分区（状态操作/激活/文档） |
| 设置引擎位置 | `#/settings` + `~/.ai-project-engine/settings.json`（engineRoot 单项，默认自动探测）；GUI 与 `../cli` 静态依赖解除 |
| 各项目的位置 | 详情页"改绑路径"（PATCH root，validateRoot 锚定，id 不变） |
| 自由选择技术栈 | 详情页激活区：业务单选（可空）+ 栈多选（引擎/本仓来源标注）→ 组合激活；core 新增 activateCombo + `engine://` 挂载双锚 + doctor D-05/D-06 三态/包含判定 |

## 与既有资产的关系

- **承接计划⑤**（engine/gui/README.md 路线 1-4 增量）：全部能力保留（FR-R5），本设计是其交互层重构与配置能力补齐
- **core 契约演进**：`engine-cli use <business>` 语义不变（薄封装）；新增组合激活——实施时同步修订 `engine/02-profile-spec.md` §1（影响面 01 §8）
- **P3 打包链衔接**：引擎位置解耦后，GUI 双壳可指向任意引擎仓分发（plugin-ization 遗留项"双壳装机试点"的前置）

## 实施影响面（设计先行，实施另排期）

详见 [01-architecture-design.md](01-architecture-design.md) §8——www/ 三视图重构、server settings API、
lib/engine.js 新增、core.js 组合激活与双锚、02-profile-spec 增补、双侧测试用例。
