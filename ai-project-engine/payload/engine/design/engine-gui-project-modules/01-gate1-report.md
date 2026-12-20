# Gate 1 验证报告 — 设计→代码门控

> 📎 **全文级参考示例声明（demo）**：本报告正文里出现的项目名（`demo-app`、`smoke-pm`、`smoke-wiz`、`p1`、`mod-a` 等）与模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12`）全部是中性示例，只为指称夹具与断言行，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-gui-project-modules（engine-gui 项目功能模块列表与完成状态，Vue 与 WinUI 两端客户端） |
| 检查对象 | `engine/design/engine-gui-project-modules/00-decisions.md` v1.3（2026-12-19，按候选 B 进度卡片定稿） |
| 检查时间 | 2026-12-19 |
| 执行者 | Gate 1 检查员（只读：未改任何仓内文件；临时脚本放在仓外 `E:\Temp\g1-pm-check\`） |
| 编号源 | `.claude/rules/engine-rules.md` G1-01~G1-11（唯一编号源）；执行清单按 `.claude/skills/validation/SKILL.md`「Gate 1」节 |
| **判定** | **WARN**（无 CRITICAL 失败；5 条需用户确认的建议项 + 2 条提示，见 §4） |

## 0. Profile 绑定（SKILL 第 0 步）

`.claude/settings.json`：`ACTIVE_PROFILE` 为空、`ACTIVE_STACKS` 为空 → 未激活 profile，按 SKILL「未激活 → Gate 1 可对裸工作区执行」处理：检查项 = 引擎机制规则（ER/GR + G1-01~G1-11），无栈级/业务级规则可叠加。

## 1. 结论先行

设计的主体是站得住的：完成口径、接口追加字段、两端规格、文案、验证计划我逐条回源码核过，并做了实跑对拍。需要用户确认的是下面几条，其中 **W-1 必须先定**（它决定 WV-22 / PM-16 怎么写，以及要不要顺手修一个登记在册的后端缺口）：

| 编号 | 级别 | 一句话 |
|------|------|--------|
| W-1 | WARN（需用户决定） | 段标题在服务端恒为中文，设计却按「en 段标题 = `Design D0-D4`」写断言；en 下每张卡的悬停提示与读屏名称会中英混排 |
| W-2 | WARN | WinUI 冒烟的几何断言依赖窗口高度，设计没写窗口尺寸；「历史区同形不虚拟化」这句理由与仓内实证相反 |
| W-3 | WARN（低） | WinUI 骨架里的芯片 `ContentControl` 没写 `IsTabStop="False"`，与「唯一 Tab 停靠点」的自述和仓内惯例不一致 |
| W-4 | WARN（低） | WinUI 冒烟对「加载态」没有正向断言，也没列进不覆盖项 |
| W-5 | WARN（低） | 文末「Gate 1 自查对照」表给 G1-01~G1-08 填的是另一套语义，与它自己声明的编号源不符 |
| I-1 | 提示 | 三处引用行号/版本号有小偏差（不影响结论） |
| I-2 | 提示 | 单测 V7 建议补一句降级分支的 `moduleSummary` 断言 |

## 2. 逐项检查（G1-01 ~ G1-11）

### G1-01 架构文档是否与模块设计一致 — **PASS**（附 W-5）

- 本设计没有独立架构文档，架构决策自含在 D-PM-1 / D-PM-2 / D-PM-4：判定全部放服务端 `pipeline.js`，两端只排版不计数。与源码对得上：`engine/gui/server.js:577` 的 pipeline 路由直接 `return pipelineLib.parsePipeline(...)`，所以 §4「`server.js` 不动」成立；`engine/gui/lib/pipeline.js:110` 目前只导出 `parsePipeline`，§4「`module.exports` 多导出一项」是必要的。
- §0 概览与正文的数字一致：13 个文案键（D-PM-7 `:357-375` 与 D-PM-8 `:599-617` 两张表各 13 行）、WV-00…WV-24（`:853-879` 共 25 行）、PM-01…PM-17（`:885-903`）、RV-1…RV-17（`:910-928`）、V1–V11（`:807-819`）。
- §4 影响面与各决策的「影响面」一致；新 XAML / .cs 走默认通配（`EngineGuiWinUI.csproj` 无显式 `Page Include` / `Compile Include`，已 grep），不列 csproj 是对的。
- 出入一处：文末自查表（`:1005-1019`）声明编号源是 `engine-rules.md`，但 G1-01~G1-08 的内容对不上（见 W-5）。

### G1-02 PRD 是否覆盖所有业务场景和角色 — **PASS**

- 场景齐：有内容（三态模块、未声明段、n/a）、>10 折叠（D-PM-6）、无 INDEX / 坏 YAML / 空 modules（D-PM-3 表）、请求失败、老服务端、零计入 / 未命名 / 无域模块（F-PM8 `:766-781`）、项目目录被移走（`:96`）、引擎不可用（`:95`）、极窄窗口（R4 `:941`）。
- 角色：单一（引擎使用者，只读展示），没有权限与审批面；设计没有假装有。
- 用户决定全部落在 §3 表（`:963-973`）：候选 B、排序状态优先、Q2–Q7 全按默认、门控策略，与入口给出的拍板摘要逐条对得上。

### G1-03 API 设计是否完整（路径/请求/响应/错误码） — **PASS**（附 I-2）

- 路径 / 方法不变：`GET /api/projects/:id/pipeline`（`engine/gui/server.js:558`），无请求体。
- 响应追加字段表（D-PM-4 `:155-171`）：`modules` / `moduleSummary` / `ModuleState` / `ModuleStage` 的字段、类型、取值逐项写明。
- 错误：复用 `projectAction` 包装（`server.js:184-202`：未注册 404 `:187`、引擎不可用 503 经 `getCore()` `:104-110`、其余 `:199`）+ `reason` 三值（`pipeline.js:90` / `:93` / `:106`），不加新码。
- 示例 JSON（`:175-206`）与我用真实解析器实跑 F-PM6 的输出逐字段相同（§5 命令 3）。
- 提示：降级分支（`pipeline.js:90` / `:93` 两处提前返回）现在是没有 `stages` 行的四字段对象，实施要在两处都补 `modules` / `moduleSummary`；V7（`:815`）只断言了 `modules` 是空数组，见 I-2。

### G1-04 交互设计是否覆盖所有页面类型 — **PASS**

- 用户定案①：只在详情页，列表卡不动。设计照办：Vue 只在 `DetailView.vue` 的 `:152` 与 `:153` 之间插一行、`:12-13` 加一行 import（现状核对 `engine/gui/src/views/DetailView.vue:152-157`、`:8-13`）；WinUI 只在 `DetailSectionRegistry.cs:73` 后插一行（现状 `engine/gui-winui/Views/Sections/DetailSectionRegistry.cs:71-82`，登记行写法与 `:79` 同款，位置参数与具名参数混用合法）。
- 分区六态各有触发条件与两端落法（Vue `:316-327`、WinUI `:554-563`）；定位符清单（`:338-355`）与 AutomationId 清单（`:565-574`）齐；唯一的操作是「展开全部」（`:331-336`）。
- 表单页 / 审批页：不适用（只读展示，无写操作）。

### G1-05 API 字段与交互规格字段是否对齐 — **PASS**

逐字段对照：

| API 字段（D-PM-4） | Vue（D-PM-7 模板） | WinUI（`ModuleCardVm`，D-PM-8） |
|--------------------|--------------------|---------------------------------|
| `name` | `.mod-name`、`:title` | `Name` / `NameTip` |
| `domain` | `.mod-domain` | `Domain` / `DomainVis` |
| `status` | 芯片类 + 状态词 | `Status`（`ChipVm`） |
| `counted` / `done` | `.mod-seg` 段完成数 | `SegCount` / `SegCountVis` |
| `stages[].status`（含 `null`） | `.mod-seg-cell` 四类 | `Cells[].Style` |
| `stages[].id` → 顶层 `stages[].title` | `cellTitle` / `trackName` | `Cells[].Tip` / `TrackName` |
| `moduleSummary` | `gui.modules.summary` n1–n4 | `Modules.Summary` n1–n4 |
| `reason` | `unreadableText()` | `State.Empty(S("Modules.Unreadable", …))` |

没有字段是规格里用了而接口没给的，也没有接口给了而两端口径不同的。两端的汇总 n1–n4 顺序都是 total / complete / inProgress / pending。

### G1-06 状态机定义是否完整 — **PASS**

- 模块三态与段四值（`complete` / `in_progress` / `pending` / `null`）的归并规则在 D-PM-2 表（`:123-131`）逐条挂到源码行：`STAGE_MAP`（`pipeline.js:14-20`）、`normStatus`（`:37-43`，n/a 族 `:39`、兜底 `:42`）、`aggregateStageKeys`（`:52-67`，缺 key `:57`、空集 `:63`）、`aggregateGate`（`:70-83`，`:74` / `:79`）——行号全部核对无误。
- 「对齐的机械保证」（项目级段状态 ≡ 各模块段状态忽略 null 再聚合）我独立复跑成立（§5 命令 3）。
- 分区态的进入 / 退出写清了：首次取数在途 → 加载；零模块且 `reason` 为 null / `no-modules` → 空；其余 `reason` → 读不到；首次失败 → 出错；`modules` 非数组 → 不显示；已有内容时的重取不进加载态、失败只发消息（`:307`、`:546`）。`showAll` 的进入 / 退出也写了（`:229`、`:549`：重进分区回折叠、页内刷新保持）。

### G1-07 枚举定义是否统一且无冲突 — **PASS**

- 不新增枚举。`status` 三值沿用 `pipeline.js` 既有取值；`reason` 三值沿用（`:90` / `:93` / `:106`）。两端文案表里三枚状态词一一对应。
- code+label 格式与枚举池：不适用（未激活 profile，无枚举池；本设计不定义枚举类型）。

### G1-08 接口路径是否符合规范（/domain/resource/action） — **N/A（复用既有端点）**

不新增端点。既有路径 `/api/projects/:id/pipeline`（`server.js:558`）是本机 GUI 的 REST 约定（GET + 资源路径），本来就不是三级 POST 规范，本轮不改它。设计的取舍理由成立：WinUI 壳会复用端口上已有服务（`engine/gui-winui/Infrastructure/ServerHost.cs:43-50`），追加字段对老服务是 200 少两个字段，新端点对老服务是 404。

### G1-09 设计文档 changelog 是否已填写 — **PASS**

`00-decisions.md:1021-1028`：v1.0 / v1.1 / v1.2 / v1.3 四行，日期与文档头（`:7-8`）同为 2026-12-19，v1.3 一行写明了相对上一版的全部改动。

### G1-10 状态索引模块状态是否已更新 — **PASS（附注）**

`engine/INDEX.md:142-146` 已有 `engine-gui-project-modules` 条目（工作区未提交改动：`git status` 显示 `M engine/INDEX.md`），`path` 指向本设计文档，`status: partial`。条目的 `note` 还停在「v1.2 / 第一段完成」。设计明写本轮不动 `engine/INDEX.md`、由主会话维护（`:1001`、`:1018`），所以这不算设计的缺陷；**本次 Gate 1 的结果需要主会话写进该条目**。

### G1-11 跨阶段模型一致性 — **PASS（附 W-1）**

- API 领域对象 ↔ 两端模型：见 G1-05 对照表；WinUI 三个 record 的字段名与 camelCase 反序列化（`engine/gui-winui/Infrastructure/EngineApi.cs:76` `JsonSerializerDefaults.Web`）对得上；`PipelineResult` 只在 `EngineApi.Project.cs:45` 定义、全仓没有 `new PipelineResult(` 调用点，末尾加两个可空参数不会破坏任何现有代码。
- 两端调用面 ↔ API：两端都只调既有 `GET /api/projects/:id/pipeline`（Vue `engine/gui/src/api.js:2-11`；WinUI `Services.Api.GetPipelineAsync`，`EngineApi.Project.cs:85-89`）。
- 13 个文案键两张表逐字相同（脚本比对，0 行差异）；进度条可达名称两端定义同一句。
- 出入一处：段标题语言（W-1）。

## 3. 必查六项对照

| # | 必查 | 结论 | 证据 |
|---|------|------|------|
| 1 | 约束守住 | **PASS** | 只动详情页（G1-04）；完成口径与 `pipeline.js` 逐条一致且实跑对拍（G1-06、§5 命令 3）；Vue 与 WinUI 各有一份对等规格（D-PM-7 / D-PM-8） |
| 2 | 可行性（Vue） | **PASS** | 类与变量全部实存：`--accent` / `--ok` / `--muted` / `--border` / `--font-mono`（`engine/gui/src/styles.css:1-45`）、`.detail-section` / `h3` / `.detail-head`（`:231-236`）、`.empty`（`:165`）、`.err-msg`（`:203`）、`.chip` / `.chip.ok`（`:192-200`）、`button.ghost`（`:144`）、焦点环（`:58`）、`.pipe-dot`（`:376-378`）、`.ent-grid`（`:545`）；`engine/gui/src` 内无 `.mod-*` / `.chip.info` / `id="modules"`（grep 为空）；复用键 `gui.pipeline.noIndex` / `badYaml` / `gui.common.loading` 在字典里（`zh-CN.mjs:20-21`、`:37`）；`i18n.test.mjs:29-45` 的引用完备性正则能认出 `t('…')` 字面量；toast 选择器 `.toast.error .toast-text` 成立（`App.vue:138-140`） |
| 2 | 可行性（WinUI） | **PASS** | 样式键实存：`CardBorderStyle`（`App.xaml:19-25`）、`ChipBorderStyle` / `ChipOkBorderStyle` / `ChipOkStyle` / `ChipPlainStyle`（`:34-60`）、`ChipTemplate`（`:82-89`）、`HintTextBlockStyle`（`:93-96`）、`SectionBox` 模板与工具区（`:118-161`、`:149-153`）、`QuietButtonStyle`（`:233-235`）；芯片样式必须放应用级（`ViewModels/ProjectListViewModel.cs:25-26`、`:36`）与设计一致；`SectionBox` 的 `Prefix` / `Tools` / `TitleElement`（`Views/Controls/SectionBox.cs:47-55`、`:79-89`）、`StatePanel.Load/Empty/Fail`（`StatePanel.xaml.cs:57-80`、`:102`）、`AutomationGrid` / `AutomationContentControl`（`Views/Controls/AutomationContainer.cs:27-49`）、`AdaptiveGridLayout`（`Views/AdaptiveGridLayout.cs:12-17`）、`FailureText.Panel/Short`（`Views/FailureText.cs:14-25`）全部对得上；画刷键在 WinUI 包的 PRI 里全部命中（§5 命令 5）；README 布局约定逐条有落法（`engine/gui-winui/README.md:142-190`） |
| 3 | 接口 | **PASS** | 只增字段；示例 JSON 与实跑一致；两端类型对得上（G1-03、G1-05、G1-11） |
| 4 | 文案（ER-04） | **PASS** | 13 键 zh / en 成对逐字定稿、两张表零差异；无 emoji / 感叹号堆叠、无空洞夸赞、无「操作成功完成」式系统腔；en 无 CJK / 全角标点、不命中术语锁定五条（`check-res-keys.mjs:357-363`）、占位符集合 zh = en（脚本检查） |
| 5 | 验证计划 | **WARN** | 门禁命令全部真实存在，两条只读命令本次实跑通过（§5）；Vue 断言覆盖四态 + 老服务端 + 重取失败，反向验证 17 条逐条有目标行；WinUI 侧见 W-2 / W-4；en 段标题前提见 W-1 |
| 6 | 文档自身 | **WARN（低）** | 无占位符（扫描 `TBD` / `TODO` / `待补` / `待填` / `xxx` 零命中；`{{ }}` 是 Vue 模板语法）；用户决定都在 §3；引用与源码的出入见 W-1 / W-2 / W-5 / I-1 |

## 4. 发现清单

### W-1（WARN，需用户决定）段标题在服务端恒为中文，设计的 en 断言与可达名称前提不成立

**设计怎么写的**

- `00-decisions.md:171`：「段标题不重复下发——客户端按 `id` 到同一次响应的顶层 `stages[].title` 取」。
- `:310-311`、`:533`：每格提示、进度条可达名称 =「段标题 · 状态词」，段标题取自 `stages[].title`。
- `:877` WV-22：「`aria-label` / 格 `title` 逐字 = en 字典 + **en 段标题（`Design D0-D4` 等，`engine/cli/lib/lang/en.js:346-348`）**」。
- `:902` PM-16：「卡可读名 / 进度条可读名逐字 = en 串表与 **en 段标题**」。

**源码与实测**

- `engine/gui/lib/pipeline.js:14-20`：`STAGE_MAP` 是模块级常量，三处 `title: t('srv.pipeline.stage…')` 在模块加载时就求值。
- `engine/gui/server.js:14` 先 `require('./lib/pipeline')`，`initLang` 在 `:726`（启动）和 `:407`（PUT lang）才调用——晚于求值。
- 本次实跑（§5 命令 4，隔离家目录、与真实进程相同的加载顺序）：`lang=en` 启动 → `GET /pipeline` 的 `stages[].title` = `["设计 D0-D4","Gate 1","后端 B1-B7","前端 F1-F4","Gate 2"]`；再 `PUT {lang:"en"}` → 不变；对照组（先 `initLang('en')` 再首次加载 `pipeline.js`）→ `["Design D0-D4","Gate 1","Backend B1-B7","Frontend F1-F4","Gate 2"]`。
- 这是仓内**已登记**的缺口：`engine/design/engine-gui-winui-native/15-design-p6.md:568`「流水线阶段标题恒为中文（既有缺口）」；`:825`「一处候选，需用户批准，未获批不做：…修法是把这三处的 `t()` 调用挪到取值时…客户端不得按阶段 id 自行重造标题（D-WN-20.4）」；`:904` R-8；`26-impl-p6.md:13`、`:155`。冒烟的泄漏扫描也因此把流水线条列进数据豁免（`engine/gui-winui/tools/smoke-ui/Program.cs:8958-8967`「流水线阶段名恒中文」）。

**后果**

- en 界面下，每张卡 5 格的悬停提示、进度条的 `aria-label` / 读屏名称会是「设计 D0-D4 · In progress · Gate 1 · …」这种中英混排；模块越多，暴露面越大（流水线条只有 5 个点，这里是 5 × 模块数）。
- WV-22 / PM-16 按字面无法成立。如果脚本照设计「标题取回读 `stages[].title`」自算，断言会通过，但 `:877` 括号里那句「en 段标题」是错的；如果脚本把 `Design D0-D4` 写死，会红。
- 本设计的 §1.2 考古与 §3 待定事项都没有提到这个已登记、待用户批准的候选。

**请用户在两条里选一条**

- (a) 批准 `15-design-p6.md:825` 的既有修法（`pipeline.js:15` / `:17` / `:18` 的 `t()` 挪到 `parsePipeline` 生成行处）。文件本来就在 §4 影响面内；zh 取值不变，en 从中文变英文（属于修复）。设计要同步补：§4 pipeline.js 一行说明、V9 加一条「en 下标题 = `en.js:346-348`」、WV-22 / PM-16 保持现写法。
- (b) 不修。把 `:877` / `:902` 的「en 段标题」改成不断言标题语言；D-PM-11 登记一条「en 下悬停提示 / 读屏名称混排（沿用既有缺口）」；§3 补一行让用户知道这个候选仍挂着。

### W-2（WARN）WinUI 冒烟的几何断言依赖窗口高度，设计没写窗口尺寸；「不虚拟化」的理由写反了

**设计怎么写的**

- `:627`：「卡是几行定高文字；网格在页面的纵向 StackPanel 里实际不虚拟化（历史区同形，`HistorySection.xaml:11-12`）」；`:949` R12 同一句。
- `:892` PM-06：「读各卡矩形，按 Top 相同分行…每行首卡 Left = `ModulesTitle` Left…同一行的卡 Bottom 相等」。
- `:894` PM-08：「10 张卡…几何复核 PM-06 的几条（10 张卡在 3 列或 4 列下末行都不满：末行首卡贴左、卡等宽）」。
- 段落位（`:883`）只写了 `--pmonly` 开关与预写设置，没有窗口尺寸。

**仓内实证**

- `engine/gui-winui/README.md:206-207`：「`ItemsRepeater` 的行按视口实体化——UIA 树里只有滚到附近的十几行，『行数』数不了树」；`Program.cs:2282-2283`（J-7 的注释）同义；`:1613-1617`、`:4346-4348` 是同一件事的三次记录。`HistorySection.xaml:11-12` 的注释说「实际不虚拟化」，与上述实证相反——以实证为准。
- 已实体化但被视口裁掉的元素，UIA 矩形会退化成 0×0（`Program.cs:1627`）。
- 驱动里已有两次为同一问题加高窗口的先例：`TallWindowForL1`（`Program.cs:4349-4367`）、`TallWindowForP5`（`:5810-5825`）。

**分析**

- 本网格不会被视口回收，原因是对的但理由写错了：`AdaptiveGridLayout` 是 `NonVirtualizingLayout`（`Views/AdaptiveGridLayout.cs:12`，`MeasureOverride` 遍历全部子项 `:42-51`），不是因为外面套了 StackPanel。所以 PM-04 / 07 / 08 / 09 / 10 数卡、读可读名没有问题。
- 有风险的是**读矩形**的那几条：PM-08 在 3 列下是 4 排、4 列下是 3 排。按卡片约 130–150 逻辑像素高粗估（未实测），第 4 排大致在页面内容区顶下 850–900 处；冒烟窗口高度不够时末行被视口裁掉，矩形退化，PM-08 的几何复核会假红。全量跑时窗口沿用 P5 段加高后的尺寸、`--pmonly` 时是应用缺省尺寸，两种模式下能否放下并不一致。
- 这一条我**没有实测**（本机未跑 WinUI 冒烟），是按仓内记录推出来的风险。

**建议**：PM 段首先把窗口尺寸定下来（沿 `TallWindowFor*` 先例加高），或对末行卡片先滚入视口再量；`:627` / `:949` 的理由改成「`AdaptiveGridLayout` 是非虚拟化布局」。

### W-3（WARN，低）芯片 `ContentControl` 没写 `IsTabStop="False"`

- 骨架 `00-decisions.md:478-482`：`<ContentControl Grid.Column="1" Content="{x:Bind Status}" ContentTemplate="{StaticResource ChipTemplate}" …/>`，没有 `IsTabStop`。它引的先例 `HistorySection.xaml:68-72` 也没有。
- 设计自述（`:639`）：「分区里唯一的 Tab 停靠点是『展开全部』钮」。
- 仓内惯例是给每个 `ContentControl` 宿主显式关掉：`App.xaml:149-153`（工具区）、`Views/StackDetailPage.xaml:212-214`、`Views/Controls/FileViewPane.xaml:48-50`；`AutomationContentControl` 的构造函数专门设了 `IsTabStop = false`（`Views/Controls/AutomationContainer.cs:44`）。
- `ContentControl` 缺省是否进 Tab 序我没有运行验证；但 Tab 序在冒烟的不覆盖项④里（`:906`），冒烟拦不住。加一句 `IsTabStop="False"` 没有副作用，建议写进骨架。

### W-4（WARN，低）WinUI 冒烟没有「加载态」的正向断言，也没列进不覆盖项

- PM 行表（`:887-903`）里没有一行断言 `ModulesState` 以加载态出现（`Common.Loading`）；`:896` PM-10 只反向断言了「`ModulesState` 全程不在」。
- 不覆盖项（`:906`）列了分区级出错态，没列加载态。
- Vue 侧是覆盖的（`:870` WV-15 用拖住响应）。建议：做了 PM-17 的桩代理就顺手拖住一次响应断言加载态；不做就把加载态补进不覆盖项，如实登记。

### W-5（WARN，低）文末自查表的编号语义与编号源不符

`00-decisions.md:1005` 写「编号源 `engine-rules.md` G1-01~G1-11」，但 `:1009-1016` 给 G1-01~G1-08 填的是另一套内容（例：把 G1-03 写成「穷举五种坏输入」，规则里 G1-03 是「API 设计是否完整」；把 G1-07 写成「验证口径先行」，规则里 G1-07 是「枚举定义是否统一且无冲突」）。`engine-rules.md:31` 明写它是唯一编号源、两套编号不混用。本报告 §2 是按规则原文填的，可以直接替换。

### I-1（提示）引用行号 / 版本号的小偏差

| 设计位置 | 设计写的 | 实际 |
|----------|----------|------|
| `:63`、`:208`、`:939` | `ServerHost.cs:41-46` | 复用逻辑在 `:43-50`（`:46` 是 `if (IsPortInUse())`） |
| `:592`、`:595` | 画刷「在 PRI 里扫描命中（WinAppSDK 1.8.260921001，`EngineGuiWinUI.csproj:43`）」 | `csproj:43` 钉的是元包；PRI 实际来自 `microsoft.windowsappsdk.winui/1.8.260803003`（`packages.lock.json:31`）。我在那个文件上重扫，画刷键全部命中（§5 命令 5） |
| `:803` | 坏索引夹具「`improvements.test.js:89` 同款输入」 | 测试输入是 `'---\nmodules: [未闭合'`，没有闭合栏；设计的夹具多了 `\n---\n`。两种输入实跑都是 `bad-yaml`，结论不变 |

### I-2（提示）V7 建议补一句

`:815` V7 只断言「此时 `modules` 为空数组」。降级分支（`pipeline.js:90` / `:93`）是两处独立的提前返回，建议同时断言 `moduleSummary` = `{total:0, complete:0, inProgress:0, pending:0}`，WinUI 的 `ModuleSummary?` 才不会在「无索引」时拿到 null。

## 5. 执行记录

| # | 命令 | 结果 |
|---|------|------|
| 1 | `cd engine/gui && npm test`（= `node --test`，`engine/gui/package.json:18`） | `# tests 46 / pass 46 / fail 0`，exit 0（1.9s）——与设计基线一致 |
| 2 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0——与设计基线一致 |
| 3 | `node E:\Temp\g1-pm-check\fixtures2.js` 与 `fixtures6.js`（仓外临时脚本：直接从设计文档按行号取夹具文本，喂给真实 `engine/gui/lib/pipeline.js` 的 `parsePipeline`，另按 D-PM-2 表写了一个模块级原型） | F-PM6：排序后 order-entry（进行中 2/5）、reports（进行中 0/5）、read-model（进行中 2/3）、settings（未开始 0/5）、auth（已完成 5/5）、import-slice（已完成 1/1），汇总 (6,2,3,1)；F-PM8：汇总 (8,2,3,3)，audit-notes 计入 0 段五段全 null，未命名模块 0/1；F-PM12：汇总 (12,2,3,7)，前 10 张到 mod-12；F-PM12b：mod-07 升到进行中组、汇总 (12,2,4,6)。**全部与设计 `:764` / `:781` / `:799` / `:801` 的期望逐项相等**。对拍：随机 1200 组（300 × 4 轮，4220 个模块，其中 606 个零计入模块）mismatch = 0 |
| 4 | `node E:\Temp\g1-pm-check\lang.js en`（仓外临时脚本：隔离家目录，先 `require('engine/gui/server.js')` 再 `main(['--port','0'])`，与真实进程同序；注册一个 `mkRepo()` 项目） | 启动日志 `http://127.0.0.1:0/`（印证 `:99`）；`GET /api/settings` 的 `ok` / `effectiveRoot` 在 `settings` 对象里（印证 `:99`）；`stages[].title` 在 `lang=en` 启动、`PUT lang=en` 之后都是中文（见 W-1） |
| 5 | node 读 `%USERPROFILE%\.nuget\packages\microsoft.windowsappsdk.winui\1.8.260803003\runtimes-framework\win-x64\native\Microsoft.UI.Xaml.Controls.pri`，按 UTF-16 查键 | `ControlStrongStrokeColorDefaultBrush`、`SystemFillColorAttentionBackgroundBrush`、`AccentTextFillColorPrimaryBrush`、`AccentFillColorDefaultBrush`、`SystemFillColorSuccessBrush`、`CardBackgroundFillColorDefaultBrush`、`CardStrokeColorDefaultBrush`、`OverlayCornerRadius`、`SubtleFillColorSecondaryBrush`、`TextFillColorSecondaryBrush` 全部命中 |
| 6 | 只读核对：`engine-rules.md`、SKILL.md、`00-decisions.md` 全文（1028 行）；上表各节引用的全部源码行；13 键两张表的脚本比对（0 差异）；`engine/gui/src` 命名冲突扫描（空）；设计文档占位符扫描（无） | 见 §2、§3 |

**未执行（如实登记）**

- `cd engine/gui && npm run build`：会重写 `www-dist`，检查员只读，不跑。
- `dotnet build engine/gui-winui -c Release`：会写 bin/obj，不跑。
- `engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1`：要发布闭包与隔离实例，不属于 Gate 1，不跑；README 记录的基线「237 ok / 0 FAIL」（`README.md:132`）本次未复跑。
- `engine/design/engine-gui-project-modules/verify-vue.mjs`：尚不存在（按设计由实施者编写），无从跑。
- W-2 的窗口高度风险、W-3 的 `ContentControl` 缺省 Tab 行为：需要真机，未实测。

## 6. 挑不出毛病的部分核对了什么

- **夹具期望**：四份夹具 + 五种坏输入（空 / 坏 YAML 两种写法 / 无 frontmatter / `modules:` 为 null / 条目是标量）全部用真实解析器跑过，落点与 D-PM-3、V7 一致。
- **冒烟驱动的行号**：设计引用的 `Program.cs` 行（`:255-263`、`:358-362`、`:391-414`、`:819`、`:1248-1253`、`:1395-1415`、`:1432`、`:1469`、`:1876`、`:1969`、`:2116-2119`、`:2121-2136`、`:2243-2279`、`:2306`、`:2334-2335`、`:3089-3121`、`:3905-3924`、`:4394`、`:5726`、`:8134-8199`、`:8667`）逐处打开核对，全部对得上；驱动里没有既有的 `PM-` 行号，`gui-winui` 里没有任何 `Modules*` 标识，无冲突。
- **AutomationId**：PM 行用到的 `DetailNoteBtn` / `DetailNoteBox` / `DetailNoteSaveBtn` / `OpsDoctorBtn` / `DetailBackLink` / `DetailNavPills` / `SettingsLangEnBtn` / `PipelineNoIndexText` / `PipelineBar` 在 XAML 里都有；`DetailStateText` / `DetailStateSubText` / `DomainsSection` / `PipelineSection` 由 `StatePanel` / `SectionBox` 按 Prefix 拼出。
- **串表规则**：`check-res-keys.mjs` 的 R4（`:93-100`）、R5（`:114-124`、`:129`）、R6（`:188-195`）、R7/R8（`:302-330`）、R9（`:332-346`、`:95-96`）、`KEY_PREFIX`（`:305`，确实没有 `Modules`）、术语锁定（`:357-363`）与设计的读法一致；`Pipeline.StageTip` = `{n1} · {n2}`（两种语言都是），`Pipeline.BadYaml` / `NoIndex` 的 zh 值与 Vue 字典同值；13 个新 zh 值在两张表里都没有同值的既有键，不会触发 R5 / R6 的歧义。
- **冒烟脚本**：`smoke-ui.ps1:10` / `:30-37` / `:53`、`smoke.ps1:19-20` / `:56-62` 的端口、探测、Mutex 与设计一致。
- **工具可用性**：Node v22.22.3（全局 `WebSocket` / `fetch` 都在）、`C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe`、`C:/Program Files/dotnet/dotnet.exe`、`engine/gui/www-dist/index.html` 都存在。
- **环境干净**：检查结束后 `git status` 仍只有 `M engine/INDEX.md` 与 `?? engine/design/engine-gui-project-modules/`（加上本报告）。

## 7. 汇总

- 通过：G1-01 ~ G1-07、G1-09 ~ G1-11（10 项，其中 3 项附注）
- 不适用：G1-08（1 项，已说明）
- WARN：W-1 ~ W-5（5 条；W-1 需用户决定）
- 提示：I-1、I-2（2 条）
- CRITICAL 违规：0
- **判定：WARN**——按用户既定策略，暂停等用户确认后再进入实现
