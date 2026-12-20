# engine-gui 功能模块列表与完成状态 — 13 文档同步记录

> 📎 参考示例（demo）——文件级声明：本文与所引文档里出现的项目名（`smoke-pm`、`demo`、`demo-app`）、模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12` 等）与夹具 profile 名全部是中性示例，只用来说明规则与文档同步，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

> 设计：同目录 `00-decisions.md`（v1.5）§4「文档同步（DR-03）」与 I2-11（追平登记并入文档同步清单）。Gate 2 报告 `02-gate2-report.md` 的 W-1 指出这些文档未同步；用户决定在本交付内补齐。
> 范围：只改 `.md` 文档，不改代码、测试与串表；不改 `engine/INDEX.md`；没有 git commit。`engine/gui-winui/README.md` 已由 WinUI 实施者在第二步同步过（见 `12-impl-winui.md` 与 `git diff -- engine/gui-winui/README.md`），本次不重复改，也不用改。
> 基线：git `3151299`；开工时工作区已有前序实现改动（后端、Vue、WinUI）与未跟踪设计目录，本记录只登记本次文档改动。

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-12-20 |
| 状态 | 设计 §4 清单全部完成；另补 1 处同文件一致性修正（见 §2.4） |

## 1. 改动总表

| # | 文件 | 改了哪一节 / 位置（改后行号） | 改了什么 |
|---|------|------------------------------|----------|
| 1 | `engine/gui/README.md` | 「用法」的详情页 / 设置页功能说明（`:35-42`） | 详情页加「功能模块区」（功能模块列表、进度卡片 / 清单表 / 状态看板三种显示形态、标题行切换）；设置页加「功能模块显示形态」（三种选项、默认进度卡片、所有项目共用、与详情页功能模块区标题行同步） |
| 2 | `engine/gui/README.md` | 「API（本机）」表 `GET/PUT /api/settings` 行（`:53`） | 键从 `{engineRoot}` 补成 `{engineRoot, moduleLayout}`；说明 `moduleLayout` 取 `cards` / `list` / `board`，缺省 `cards`，非法值 400 不落盘 |
| 3 | `engine/manual/04-workbench.md` | 「界面导览」表（`:17`、`:19`） | 项目详情一行加「功能模块」；设置一行加「功能模块显示形态」 |
| 4 | `README.md`（根） | 「核心特性」的跨项目工作台一条（`:31`） | 功能清单补「功能模块列表（进度卡片 / 清单表 / 状态看板三种显示形态）」 |
| 5 | `engine/design/engine-gui-winui-native/15-design-p6.md` | §1.2 en 泄漏来源表 ④（`:54`） | 「流水线阶段标题恒为中文」标注「已修（engine-gui-project-modules，W-1 修法 a）」 |
| 6 | 同上 | §5.3 第 6 点（`:568`） | 同一条缺口标注「已修（engine-gui-project-modules，W-1 修法 a）」 |
| 7 | 同上 | §10 后端变更候选段（`:825`） | 保留原文，补一句「已批准并修掉（engine-gui-project-modules，W-1 修法 a）」及落地事实 |
| 8 | 同上 | §12 风险表 R-8（`:904`） | 处置从「默认不改后端……需批准」改成「已修（engine-gui-project-modules，W-1 修法 a）；修法见 §10」 |
| 9 | 同上 | §8.3 泄漏扫描规则 DATA_IDS 理由（`:746`） | 全文检索发现的同主题旧话：把「阶段名恒为中文」改为「阶段名随服务端语言；命令与阶段名是数据，仍豁免」（豁免本身不变） |
| 10 | `engine/design/engine-gui-winui-native/26-impl-p6.md` | §12「风险回访与追平判定表更新」表（`:155-156`） | 原登记行原文不改，紧接其后补一行「后续已修」 |
| 11 | `engine/design/engine-gui-winui-native/29-summary-p2-p6.md` | §7「本轮明确没做」第 4 条及其后的注（`:462`、`:464`） | 原句原文不改，其后补一段「后续已修」注 |

## 2. 逐项说明

### 2.1 README / 手册（第 1–4 项）

- `engine/gui/README.md`：照设计 §4「详情页 / 设置页的功能说明加『功能模块区与显示形态』；接口表 `PUT /api/settings` 的键加 `moduleLayout`」。文案用界面上的实际叫法（功能模块、进度卡片、清单表、状态看板），并写明默认进度卡片与两处入口同步；接口说明与 `engine/gui/server.js:102,413-419`、`engine/gui/lib/engine.js` 的校验、回读、落盘行为一致。
- `engine/manual/04-workbench.md`：「界面导览」表只补设计点名的两个词，不扩写其他内容。
- 根 `README.md`：照设计 §4「功能清单（`:31`）补一句功能模块列表」；写进原有的跨项目工作台特性条目，与旁边的状态板、孵化向导、技术栈管理并列。

### 2.2 15-design-p6.md 的四处登记（第 5–8 项）

- 照设计 §4 与 I2-11：§1.2 差异表 ④、§5.3 第 6 点、R-8 的处置都标成「已修（engine-gui-project-modules，W-1 修法 a）」。§5.3 第 6 点保留 P6 当时的实测记录，只把状态改成已修；差异表 ④ 同样保留原缺口名称再标状态。
- §10「一处候选，需用户批准，未获批不做」一段按设计原文保留，句末补「已批准并修掉（engine-gui-project-modules，W-1 修法 a）」，并写明修法已落地：三处 `t()` 挪到生成行处，阶段标题随服务端当前语言给出（对应当前 `engine/gui/lib/pipeline.js:24-35,188`，以及单测 V9b / V11）。
- R-8 的「类别 / 内容」两列保留，只把「默认处置」改成已修并指向 §10。

### 2.3 26-impl-p6.md 与 29-summary-p2-p6.md 的注（第 10–11 项）

- 两份都是历史记录，按设计 §4「原文不改，各补一条『后续已修』的注」处理。
- `26-impl-p6.md`：§12 表原行 `:155` 一字未动，在它后面新增一行「后续已修」；同文件 `:13`、`:136` 是当轮实施结论，不在设计点名的追平判定表登记行内，按历史原文保留不改。
- `29-summary-p2-p6.md`：§7 第 4 条 `:462` 一字未动，在列表之后另起一段引用块补「后续已修」，原「未获批不做」的字面保留在历史句里。

### 2.4 15-design-p6.md §8.3 的一致性修正（第 9 项，清单外）

- 用全文检索检查「恒为中文」时，除了设计 §4 点名的 `:54`、`:568`、`:825`、`:904`，还发现 §8.3 泄漏扫描规则里 DATA_IDS 的豁免理由写着「阶段名恒为中文，§5.3 第 6 点」（原 `:746`）。
- 设计 §4 的清单没有列这一行；但它陈述的是同一个已修事实，不改会与同文件其他几处矛盾。因此只把这句理由改成与 D-PM-11 一致的「阶段名随服务端语言；命令与阶段名是数据，仍豁免」，不改豁免表本身，也不动规则。此处作为清单外的一致性修正如实登记。

## 3. 回读核对（本次实跑）

1. `grep -n "功能模块\|moduleLayout" engine/gui/README.md` → `:37`、`:40`、`:53` 命中（改前 0 命中，同 Gate 2 W-1 记录）。
2. `grep -n "功能模块" engine/manual/04-workbench.md` → `:17`、`:19`。
3. `grep -n "功能模块" README.md` → `:31`。
4. `grep -n "阶段标题\|恒为中文\|未获批\|已批准并修掉\|已修（engine-gui-project-modules" engine/design/engine-gui-winui-native/15-design-p6.md` → 命中 `:54`、`:568`、`:746`、`:825`、`:904`；`恒为中文` 只作为已标「已修」的历史缺口名称出现，`未获批不做` 只留在 §10 原句里并紧跟「已批准并修掉」。
5. `grep -n "后续已修\|恒中文\|阶段标题" engine/design/engine-gui-winui-native/26-impl-p6.md` → `:156` 新增「后续已修」行；`:13`、`:136`、`:155` 保留原文。
6. `grep -n "后续已修\|恒中文\|阶段标题" engine/design/engine-gui-winui-native/29-summary-p2-p6.md` → `:464` 新增「后续已修」注；`:462` 保留原文。
7. `git diff --stat -- engine/gui/README.md engine/manual/04-workbench.md README.md engine/design/engine-gui-winui-native/15-design-p6.md engine/design/engine-gui-winui-native/26-impl-p6.md engine/design/engine-gui-winui-native/29-summary-p2-p6.md` → `6 files changed, 17 insertions(+), 11 deletions(-)`；没有触碰代码、测试、串表与 `engine/INDEX.md`，没有 git commit。
