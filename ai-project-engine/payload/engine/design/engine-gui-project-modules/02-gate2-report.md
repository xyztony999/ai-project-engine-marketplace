# Gate 2 验证报告 — 代码→交付门控（engine-gui-project-modules）

> 📎 参考示例（demo）——文件级声明：本报告及所引用实施记录中的项目名（`smoke-pm`、`demo`、`demo-app`）、模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12` 等）与夹具 profile 名全部是中性示例，只用来说明规则、夹具与验证，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-gui-project-modules（engine-gui 功能模块列表与完成状态，Vue 与 WinUI 两端客户端） |
| 检查对象 | 定稿设计 `00-decisions.md` v1.5、三份实施记录 `10-impl-backend.md` / `11-impl-vue.md` / `12-impl-winui.md`、两份 Gate 1 报告、工作区改动（git status / git diff，只读）、七项门禁输出与留档 |
| 扫描时间 | 2026-12-20 |
| 执行者 | Gate 2 检查员（只读：未改任何源码/串表/测试；临时核对脚本只写在仓外 `E:/Temp/g2-verify/`） |
| 规则层 | 引擎机制层 GR-01~GR-06（`.claude/rules/engine-rules.md:50-55`）；`.claude/settings.json` 的 `ACTIVE_PROFILE` / `ACTIVE_STACKS` 均为空 → 无激活 profile，BE-xx / FE-xx / AL-xx 栈级清单不适用（沿本仓历轮口径）；同时按 ask 的必查 1~7 逐项核对 |
| **判定** | **WARN**（无 CRITICAL 失败；2 条需用户确认的建议项 + 3 条提示，见 §8） |

## 0. Profile 绑定与检查口径

- `.claude/settings.json`：`{"env":{"ACTIVE_PROFILE":"","ACTIVE_STACKS":""}}` → 未激活 profile。按 ask 指令执行机制层 GR-01~GR-06 与必查 7 项；引擎层 ER-01~ER-05 也做了只读核对。
- 七项门禁由脚本执行并给出输出（见 §7.1）；本次**重跑**了 `npm test`、`check-res-keys.mjs` 及仓外 `node` 对拍/标题/字典核对；**未重跑**会写工作区的 `vite build`、`dotnet build`、两级冒烟与 `verify-vue.mjs`（改读其门禁输出与日志）。
- 判定语义：PASS = 通过；WARN = 非 CRITICAL 项有问题/建议项，按用户既定策略暂停等用户确认；FAIL = CRITICAL 阻断。

## 1. 结论先行

实现主体与设计、Gate 1 两轮发现高度一致：后端完成口径经本次独立实跑对拍 0 不一致；两端三种形态、设置项两处入口与同步、25 键双语文案、测试/冒烟/反向验证都有对应证据；范围没有发现实现越界，也没有 git 提交。需要用户确认的两件事**都不阻断代码本身**：

| 编号 | 级别 | 一句话 |
|------|------|--------|
| W-1 | WARN（需用户确认处置） | 设计 §4「文档同步（DR-03）」列出的 6 个文件未做：`engine/gui/README.md`、`engine/manual/04-workbench.md`、根 `README.md`、`15-design-p6.md`（4 处登记）及 `26-impl-p6.md` / `29-summary-p2-p6.md` 补注；三份实施记录均声明不在各自归属内 |
| W-2 | WARN（低，需确认） | `engine/gui/server.js:568` 的向导兜底 `pipe` 仍是四字段对象，缺 `modules` / `moduleSummary`（D-PM-4 说向导响应的 pipeline 对象也带新字段；`10-impl-backend.md:472` 已登记请主会话定） |
| 提示-1 | 提示 | 后端反向验证只在仓外留档保留到 RV-1 的复跑结果（`rv-result.log`）；其余 10 条首轮目标行变红的输出未找到留存日志，记录已如实登记「修正标记后的复跑只完成 RV-1 就被中断」 |
| 提示-2 | 提示 | 工作区仍有设计前/并行工作留下的 `M engine/INDEX.md`（+12 行）、`M .gitignore`（+2 行）与未跟踪 `engine/design/engine-gui-project-opensource/`；三份实施记录声明未改，非本交付实现越界，但按「相对 HEAD 零改动」字面口径需主会话提交前确认分账 |
| 提示-3 | 提示 | 七项门禁中 `vite build` / `dotnet build` / 两级冒烟 / `verify-vue.mjs` 本次未重跑，依据 ask 给定门禁输出 + 留档日志复核（见 §7.1） |

## 2. 机制层逐项判定（GR-01~GR-06）

| 编号 | 检查项 | 判定 | 证据 |
|------|--------|------|------|
| GR-01 | 代码提交前必须执行激活层规则扫描 | **通过（附注）** | 无激活 profile → 栈级清单不适用；引擎层：新代码无 profile 分支/项目路径硬编码、无新依赖（`package.json` / `csproj` / `package-lock.json` 未变，`git status` 无条目）；ER-04 新文案 25 键与 `server.js:28-29` 短句均直白、无 emoji/感叹号堆叠/系统腔（脚本检查 0 可疑）；ER-05 新增文件无凭据/生产地址；设计/报告/实施记录均有文件级 📎 声明（`00-decisions.md:3`、`10/11/12` 文首、本报告第 1 行） |
| GR-02 | 代码变更必须编译通过 | **通过（依脚本门禁输出）** | ask 给定：`vite build` exit 0、`dotnet build（Release）` exit 0；`12-impl-winui.md:36` 记录 Release 构建 `0 个警告 0 个错误`。本次未重跑构建（会写 `www-dist` / `bin` / `obj`） |
| GR-03 | 新增/修改接口必须补 E2E | **通过** | 修改 `GET /api/projects/:id/pipeline` → `engine/gui/test/modules.test.js:552-597` V11（进程内实例 + `POST /api/projects` + 覆写 INDEX + GET / PUT lang）；修改 `PUT/GET /api/settings` → `engine/gui/test/settings.test.js:50-188` V12–V17（PUT 合法/非法、落盘、保留式写入、坏文件、GET 回读）；既有 `improvements.test.js` 的 wizard/pipeline e2e 仍过（`npm test` 64/64） |
| GR-04 | 测试代码必须编译通过并运行 | **通过** | 本次实跑 `cd engine/gui && npm test` → `# tests 64 / # pass 64 / # fail 0`（1.7s）；再单独跑 `node --test test/modules.test.js test/settings.test.js` → V1–V17 共 18 条全过（`# tests 18 / # pass 18 / # fail 0`） |
| GR-05 | 前后端契约必须逐一对齐 | **通过（附 W-2）** | 字段名/类型/取值三处一致（见 §4）；设置键三处同名同值（见 §4.3）；25 键 Vue/ WinUI 逐字一致（脚本 0 mismatch）；老设置文件/老服务端/老消费者兼容已核对（§4.4） |
| GR-06 | 对齐检查在标记前端完成前执行并记录 | **通过** | 实施记录已记录对账：`11-impl-vue.md:42-43`（25 键与设计表逐字对账 `mismatches: 0`、`npm test` `/ build`）、`12-impl-winui.md:37-40`（串表 467 键、文案表 25 行 0 mismatch、与 Vue 同键同值 0 mismatch）、`10-impl-backend.md:37-44`（单测/对拍/夹具）；本报告 §3~§6 是 Gate 2 独立复核记录 |

## 3. 必查七项逐项对照

| # | 必查 | 判定 | 证据 |
|---|------|------|------|
| 1 | 设计条目逐条有落地证据（D-PM-1~D-PM-11；附带 D-PM-12/13） | **通过** | 逐条见 §5；实施记录引用回源码核对命中（后端 `pipeline.js` / `engine.js` / `server.js` 行号，Vue `ModulesSection.vue` / `SettingsView.vue` / `store.js` / `styles.css`，WinUI `ModulesSection.xaml(.cs)` / `EngineApi*.cs` / `ShellViewModel.cs` / `SettingsPage.xaml(.cs)`） |
| 2 | 范围零越界 | **通过（附注，见提示-2）** | `git diff --name-only` 只有 23 个文件（`.gitignore`、`engine/INDEX.md` 为设计前/并行工作所留，其余均为设计 §4 影响面内文件）；`git diff --name-only -- engine/cli engine/gui/src/components/PipelineBar.vue engine/gui-winui/Views/Sections/PipelineBarSection.xaml engine/gui-winui/Views/Sections/PipelineBarSection.xaml.cs engine/gui/src/views/ListView.vue engine/gui-winui/Views/ProjectListPage.xaml engine/gui-winui/ViewModels/ProjectListViewModel.cs` 为空；`server.js` diff 只有 import `lang`、本地 400 短句、`engineInfo` 一行、PUT `moduleLayout` 分支（`server.js:20,22-31,102,413-419`）；`git log --oneline -1` 仍是 `3151299`（无新提交） |
| 3 | 前后端契约对齐 | **通过（附 W-2）** | §4：`pipeline.js:193-200` ↔ `ModulesSection.vue` ↔ `EngineApi.Project.cs:46-65`；设置键 `moduleLayout` 三处一致；`engine.js:38,41` 老文件/坏值回 `cards`；Vue `store.js:81`、WinUI `EngineApi.cs:49` 老服务端回 `cards`；老消费者只读既有字段/忽略未知键 |
| 4 | 完成口径 + 阶段标题 | **通过（实跑）** | §4.2：3000 组随机 + 固定夹具共 9183 个模块，项目级段状态 == 各模块段状态（忽略 null）再聚合，`parityBad: 0`、`modBad: 0`；`zh legacy diffs: 0`；zh 标题与改造前逐字相等，en 标题 = `en` 字典三值 |
| 5 | 三种形态与设置 | **通过** | Vue `ModulesSection.vue:114-159`（cards / list / board）、`SettingsView.vue:159-167`（三选一）；WinUI `ModulesSection.xaml:71-133 / 136-208 / 212-464`、`SettingsPage.xaml:161-192`；两处入口同步：Vue 共用 `store.moduleLayout`（`store.js:112`、`SettingsView.vue:62`、`ModulesSection.vue:26,72-75`），WinUI 共用 `Shell.CurrentModuleLayout` + `ModuleLayoutChanged`（`ShellViewModel.cs:32-35,107-130`、`SettingsPage.xaml.cs:23-29,208-243`、`ModulesSection.xaml.cs:142,352-376`）；缺省 `cards`（`engine.js:38,41`、`EngineApi.cs:49`、`ShellViewModel.cs:35`、`store.js:81`）；走查/冒烟日志见 §7 |
| 6 | 文案与双语（ER-04） | **通过** | §6：25 键设计表 ↔ Vue 字典 ↔ WinUI 串表逐字 0 mismatch；Vue 448/448 键、WinUI 467/467 键成对；`check-res-keys` exit 0（467 键 · 14 规则）；新 `.cs` 中文字面量均带 `i18n-ignore` 或在 `ServerHost.Log`（`ModulesSection.xaml.cs:192,197,374,396`） |
| 7 | 测试与断言、冒烟新行、反向验证记录 | **通过（附提示-1）** | §7：新增 18 条单测在跑且有断言；`verify-vue.mjs` 39 个 WV 行号、183 处 `check()`，日志 `286 [ok] / 0 [FAIL]`；`Program.cs:9199-9205` `PMRows` 29 项，26 条 `new Row("PM-…")` + 3 条 `PmNotCovered`（`:10881-10883`）；Vue 35 份 evidence 全红/绿/hashOk；WinUI 30 条 run 全 `targetsAllRed` + 9 条 skipped 有原因；后端 11 条脚本在 `E:/Temp/pm-backend-8DoZtl/rv-run.js`，记录登记了复跑中断 |

## 4. 契约、完成口径与设置项核对

### 4.1 接口字段三处一致

| 字段 | `pipeline.js`（服务端） | Vue（`ModulesSection.vue`） | WinUI（`EngineApi.Project.cs`） |
|------|--------------------------|-----------------------------|---------------------------------|
| `modules` | `:193-200`，追加在四字段之后 | `:48-57` 取 `result.modules`，非数组 → `legacy` 隐藏 | `PipelineResult(..., List<ModuleState>? Modules = null, ...)` `:46-52`；`null` → 收起（`ModulesSection.xaml.cs:206-214`） |
| `moduleSummary` | `:165-168,199` `{total, complete, inProgress, pending}`；`degraded` `:172-174` 给四个 0 | `:34,103` 用 `summary.total/complete/inProgress/pending` | `ModuleSummary(int Total, int Complete, int InProgress, int Pending)` `:65`；Web 缺省 camelCase 反序列化（`EngineApi.cs:79`） |
| `ModuleState` | `:153-160` `{name, domain, status, counted, done, stages}`（键序经 V1 `modules.test.js:355-360` 断言） | `m.name/domain/status/counted/done/stages/index`（`:28-32,77-91,115-155`） | `ModuleState(string? Name, string? Domain, string Status, int Counted, int Done, List<ModuleStage> Stages)` `:59` |
| `ModuleStage` | `:148-151,150` `{id, status}` 固定五项，`status: null` = 不计 | `m.stages` / `countedStages` `:89`；`cellClass(null) → na` `:79` | `ModuleStage(string Id, string? Status)` `:62`；`StageStatus:508-517` / `IsCounted:519` |
| `stages[].title` | `:24-35,188` 取值时 `t()`；zh/en 表 | `stageTitleOf` `:80-83` 取同响应顶层 stages | `StageSlots` `:493-506` 取同响应顶层 stages |
| `settings.moduleLayout` | `server.js:102` 回读；`:413-419` 校验；`engine.js:20,38,41` 归一 | `store.js:13,80-92,112`；`SettingsView.vue:12-17,62,159-167`；`ModulesSection.vue:26,72-75` | `SettingsInfo(..., string? ModuleLayout = null)` `EngineApi.cs:42` + `ModuleLayoutOrCards:49`；`ShellViewModel.cs:110,115-130`；`SettingsPage.xaml.cs:208-243`；`ModulesSection.xaml.cs:263,343,366` |

- 老消费者：`PipelineResult` 末尾两个可选参数（全仓仅两处 `new SettingsInfo(` 11 参构造，`OnboardingDialog.xaml.cs:68`、`SettingsPage.xaml.cs:92`，编译通过）；Vue `PipelineBar.vue` / WinUI `PipelineBarSection` 未动（`git diff` 空）；旧服务端响应缺 `modules` / `moduleLayout` 时两端分别回 `legacy` 隐藏与 `cards`（Vue `ModulesSection.vue:50-54`、`store.js:81-82,112`；WinUI `ModulesSection.xaml.cs:206-214`、`EngineApi.cs:49`）。
- `server.js:568` 向导兜底对象四字段未补 → 见 W-2。

### 4.2 完成口径与阶段标题（本次实跑）

命令：`node E:/Temp/g2-verify/check1.js`（仓外临时脚本；从 `git show HEAD:engine/gui/lib/pipeline.js` 在内存编译旧实现，与当前 `parsePipeline` 对拍；旧代码/新代码共享当前 `engine/cli/lib/i18n.js`）输出：

```
zh legacy diffs: 0
zh titles: ["设计 D0-D4","Gate 1","后端 B1-B7","前端 F1-F4","Gate 2"]
zh dict: ["设计 D0-D4","Gate 1","后端 B1-B7","前端 F1-F4","Gate 2"]
en titles: ["Design D0-D4","Gate 1","Backend B1-B7","Frontend F1-F4","Gate 2"]
en dict: ["Design D0-D4","Gate 1","Backend B1-B7","Frontend F1-F4","Gate 2"]
en titles match dict: true
en empty modules titles: ["Design D0-D4","Gate 1","Backend B1-B7","Frontend F1-F4","Gate 2"]
en no-index stages: [] bad-yaml stages: []
random/fixed parityBad: 0 modBad: 0 totalMods: 9183
F-PM6 summary: {"total":6,"complete":2,"inProgress":3,"pending":1} statuses: auth:complete:5/5 | order-entry:in_progress:2/5 | reports:in_progress:0/5 | settings:pending:0/5 | import-slice:complete:1/1 | read-model:in_progress:2/3
```

- 覆盖 F-PM6 + 五种降级输入（`modules: []` / `modules:` null / 标量条目 / 坏 YAML / 无 frontmatter）+ `null`；随机 3000 组（模块数 0–6，`validation` 等额外 key、n/a 族大小写变体、缺失 stages/gates），共 9183 个模块；模块级输出与独立参考实现逐项一致（`modBad: 0`），项目级五段状态 == 各模块段状态忽略 null 再聚合（`parityBad: 0`）。
- zh 四字段与 HEAD 旧实现逐字相等（`legacy` 对拍 `current/nextCommand/stages/reason`）；en 三段可译标题 = `en.js` 字典 `srv.pipeline.stageDesign/stageBackend/stageFrontend`，两个门为字面量；`no-index` / `bad-yaml` 两处降级 `stages: []`；`no-modules` 仍出 5 行且标题跟语言（与 Gate 1 I2-6 一致）。
- 代码位置：`pipeline.js:108-112 threeWay`、`:115-133 moduleParts`、`:146-162 moduleStates`、`:172-174 degraded`、`:179-201 parsePipeline`；`normStatus:52-58`、`aggregateStageKeys:67-82`、`aggregateGate:85-98` 与改造前逐字相同（旧实现回放未出现差异）。

### 4.3 设置键三处一致与老设置兼容

- 服务端：`engine/gui/lib/engine.js:20` `MODULE_LAYOUTS = ['cards','list','board']`；`readSettings` 文件分支 `:38`、整份缺省 `:41`；`server.js:414-419` 校验（非法 400 不落盘），`:102` 回读，`:423` 走既有 `writeSettings`（保留式写入 `engine.js:46-53` 未改）。
- Vue：`store.js:80-92`（`MODULE_LAYOUTS` / `normalizeModuleLayout` / `applyModuleLayout` / `saveModuleLayout`），`refreshOverview:112`、`SettingsView.vue:62` 合流。
- WinUI：`EngineApi.cs:42,49`（`ModuleLayout` 缺省 null + `ModuleLayoutOrCards`），`ShellViewModel.cs:107-130`（`NoteSettings` 合流、`ApplyModuleLayoutLocal` 值不变不发事件、`SetModuleLayoutAsync` 先 PUT 后 `NoteSettings`），`ModulesSection.xaml.cs:263,343-376`、`SettingsPage.xaml.cs:208-243`。
- 老设置文件实跑（仓外临时家目录，未触碰真实用户设置）：`{"engineRoot":"C:/x","theme":"light","lang":"en","onboarded":true,"defaultParentDir":"C:/p"}` → `readSettings()` = `{... "theme":"light","lang":"en",...,"moduleLayout":"cards"}`；`board` 保留；`"LIST"` 回 `cards`。
- 非法值/回显/保留式写入/坏文件由 V12–V17 覆盖（本次 `npm test` 全过）。

### 4.4 老服务端 / 老消费者

- 老服务端：Vue `result.modules` 非数组 → `legacy=true` 根不渲染（`ModulesSection.vue:50-54,100`）；`refreshOverview` 对 `undefined` → `cards`（`store.js:81-82,112`）；设置 PUT 非法/未知键由老服务返回 400 → `saveModuleLayout` 发 `gui.modules.layoutSaveFailed` toast、`store.moduleLayout` 不变（`store.js:83-92`）。WinUI `PipelineResult.Modules == null` → `Visibility = Collapsed`（`ModulesSection.xaml.cs:206-214`）；`SettingsInfo.ModuleLayoutOrCards` → `cards`（`EngineApi.cs:49`）；PUT 抛 `EngineApiException` → 设置页错误消息、形态不变（`SettingsPage.xaml.cs:225-243`、`ModulesSection.xaml.cs:364-376`）。
- 老消费者：只增字段/只增键；旧 `PipelineResult` 4 字段、`SettingsInfo` 11 参数构造不改仍编译（`dotnet build` 门禁 exit 0，记录 0 警 0 错）。

## 5. 设计条目 D-PM-1~D-PM-11（附 D-PM-12/13）落地证据

| 条目 | 设计要点 | 代码落地位置（实读核对） | 结论 |
|------|----------|--------------------------|------|
| D-PM-1 | 数据源 = 流水线条同份 INDEX 的 `modules` 节 | `pipeline.js:184` 只取 `data.modules`；`server.js:577-597` 既有 INDEX 候选读取未动；`ModulesSection.vue:48` 与 `ModulesSection.xaml.cs:182` 都走既有 `/pipeline` | 通过 |
| D-PM-2 | 五段三路规则对齐项目级；缺 key / n/a 不计；fail/pending/todo → pending；零计入 → 未开始 | `pipeline.js:108-162`；`normStatus:52-58`、`aggregateStageKeys:67-82`、`aggregateGate:85-98` 未改；`modules.test.js:348-550`（V1–V8、V10）；本次 9183 模块对拍 0 不一致 | 通过 |
| D-PM-3 | 无 INDEX / 坏 YAML / 空 modules / 请求失败 / 老服务端五类降级 | `pipeline.js:172-174,181,183,197`；Vue `ModulesSection.vue:50-54,92,109-112`；WinUI `ModulesSection.xaml.cs:171-202,206-214,221-227,241-246` | 通过 |
| D-PM-4 | `pipeline` result 追加 `modules` / `moduleSummary`，只增不改；`title` 取值时按语言求值 | `pipeline.js:24-35,136-138,146-168,172-174,188,193-203`；`V1` 键序/字段断言（`modules.test.js:350-360`）；`V7` 降级汇总零（`:454-478`）；`V9a/V9b/V11`（`:501-622`）；本次标题/对拍实跑见 §4.2；WinUI DTO `EngineApi.Project.cs:46-65`；Vue 取数 `ModulesSection.vue:48-58` | 通过（向导兜底见 W-2） |
| D-PM-5 | 新分区自己取数、随总览刷新重取、切换不重取、老服务端收起 | Vue `ModulesSection.vue:45-75`（`onMounted`/`watch(props.project)`/`seq`/`openKey` 重取后收起/失败保留内容发 toast/`setLayout` 不重取）；WinUI `ModulesSection.xaml.cs:127-131`（每次 `SetRow` 取数）、`:171-202`（四态与失败分支）、`:352-357`（壳事件只重排）、`:364-376`（切换只 PUT 设置）；走查 WV-13/14/20/30/35、冒烟 PM-10/16 通过 | 通过 |
| D-PM-6 | 状态优先排序；>10 折叠前 10 + 展开全部；看板列头真实计数 + 空列句 / 折叠句 / 有可见条目三选一 | Vue `ModulesSection.vue:19,28-43,36,156-160`；WinUI `ModulesSection.xaml.cs:81,217-238,271,286,408-455`（`ApplyColumn` 三路分支）；`modules.test.js` V10；走查 WV-03/10/11/12/32/34/35、冒烟 PM-04/08/09/17/18/19 通过；`verify-vue.mjs` 日志 286 ok | 通过 |
| D-PM-7 | Vue 一个组件三种形态 + 设置页三选一 + 样式/定位符/无障碍 | `ModulesSection.vue:1-163`（模板与 `:33-35` 状态机；`:136` 的 `v-if="openKey === m.index"` 为满足 WV-27/28 的已登记实现解读，见 `11-impl-vue.md:123-125`）；`DetailView.vue:13,154`；`store.js:13,78-92,112`；`SettingsView.vue:5,11-17,62,159-167`；`styles.css:756-804`；`zh-CN.mjs:427-451` / `en.mjs:427-451`；`i18n.test` 与 `npm test` 通过 | 通过 |
| D-PM-8 | WinUI 一个分区三种形态 + 设置页同步 + AutomationId / 无障碍 / 样式 | `DetailSectionRegistry.cs:74-76`；`ModulesSection.xaml:1-477`（页内资源 `:13-59`、卡片 `:71-133`、清单 `:136-208`、看板 `:212-464`、展开全部 `:468-474`；芯片 `IsTabStop="False"` `:101,193`）；`ModulesSection.xaml.cs:76-708`（四态/排序/折叠/切换条/行互斥/看板窄窗/投影）；`EngineApi.Project.cs:45-65`；`EngineApi.cs:30-49`；`ShellViewModel.cs:31-35,105-130`；`SettingsPage.xaml:161-192` + `SettingsPage.xaml.cs:23-29,51-56,68,85,208-243`；`App.xaml:45-48,59-61`（仅芯片样式）；`check-res-keys.mjs:305` 加 `Modules`；`12-impl-winui.md:44` 记录 `StrokeDashArray` 构建通过、`:167` 记录运行期通过 | 通过 |
| D-PM-9 | 三种形态都做、设置项选择、缺省进度卡片 | Vue `ModulesSection.vue:20-26,114-159`；WinUI `ModulesSection.xaml.cs:260-288` + XAML 三容器；缺省见 §4.3；走查 WV-26/27/31/32/33/34、冒烟 PM-02/11/12/16/17/18/19/20/21 通过 | 通过 |
| D-PM-10 | 后端单测 V1–V17、Vue 走查 WV-00…WV-38、WinUI 冒烟 PM-01…PM-29、反向验证 RV-1…RV-39 | 见 §7；单测/走查/冒烟/反向验证逐项有对应落地与日志/证据 | 通过（附提示-1） |
| D-PM-11 | 风险、边界与不做的事 | 列表卡未动（`ListView.vue` / `ProjectListPage.xaml` / `ProjectListViewModel.cs` 零 diff）；`PipelineBar.vue` / `PipelineBarSection.*` 零 diff；`engine/cli/**` 零 diff；不新增端点、不改 INDEX schema；`srv.settings.someKeyRequired` 未加 `moduleLayout`（`server.js:420-421` 走原键，V17 只断言状态码，记录 `10-impl-backend.md:474`）；文档同步未做见 W-1；向导兜底见 W-2 | 通过（见 W-1/W-2） |
| D-PM-12 | 设置项 `moduleLayout` 全局一份、两处入口同步、缺省 `cards`、失败有提示 | 三处键名/值与合流点见 §4.3；Vue `SettingsView.vue:13-17,159-167` 成功 toast `moduleLayoutSaved`、失败由 `store.js:88-90` 发 `layoutSaveFailed`；WinUI `SettingsPage.xaml.cs:225-243` 成功/失败消息、`ShellViewModel.cs:115-130` 值没变不发事件；走查 WV-25/26/30/36、冒烟 PM-11/12/16/21 通过 | 通过 |
| D-PM-13 | 服务端校验 + 400 短句 + `engineInfo` 回读 + 保留式写入 | `server.js:20,22-31,102,413-419,423`；`engine.js:20,38,41,114`；V12–V17 全过；本次实跑旧设置文件兼容见 §4.3 | 通过 |

### 5.1 Gate 1 两轮发现是否落地

| 编号 | 发现 | 实现落地核对 | 结论 |
|------|------|--------------|------|
| 首轮 W-1 | 阶段标题在 en 下恒中文；选修法 a | `pipeline.js:24-35,188`；V9b `modules.test.js:599-622`、V11 `:552-597`；WV-22 / PM-26 日志通过；RV-29 evidence；本次实跑 en 标题 = en 字典 | 已落地 |
| 首轮 W-2 | 冒烟窗口高度与滚入视口；理由更正 | `Program.cs:9761` `TallWindowForPM`、`:9976` 段首调用；PM-06/08/17/20 前 `TryScrollIntoView`（`:9815,10350,10434,10500,10633`）；记录 `12-impl-winui.md:198,225` | 已落地 |
| 首轮 W-3 | 芯片 `ContentControl` 补 `IsTabStop="False"` | `ModulesSection.xaml:101`（卡片）、`:193`（清单行） | 已落地 |
| 首轮 W-4 | 加载态补断言或不覆盖登记 | 可选 PM-27 + `PmNotCovered("PM-27", …)` `Program.cs:10881`（日志 `PM-27…PM-29 不覆盖`） | 已落地（如实不覆盖） |
| 首轮 W-5 | 设计文末自查表语义 | 设计 `00-decisions.md:1960-1974` 已按 G1-01~11 语义重填（文档侧） | 已落地 |
| 首轮 I-1 | 引用行号/版本号更正 | 设计侧已改（文档侧，代码无影响） | 已落地 |
| 首轮 I-2 | V7 补降级 `moduleSummary` 断言 | `modules.test.js:466,472` 断言 `NO_SUMMARY`；V7 全过 | 已落地 |
| 二轮 W2-1 | Vue 切换钮 `opacity: 1` 压淡化 | `styles.css:764` `button.mod-switch-btn { opacity: 1; }`；`verify-vue.mjs:1064` 断言三钮计算值 `1`；RV-38 evidence | 已落地 |
| 二轮 W2-2 | `ModuleViewOnStyle` 归属/取法 | `ModulesSection.xaml:35-40` 页内资源；`ModulesSection.xaml.cs:292` `(Style)Resources["ModuleViewOnStyle"]`；`App.xaml` diff 只有 `ChipAttentionBorderStyle/Style`；`12-impl-winui.md:60` | 已落地 |
| 二轮 W2-3 | 看板折叠截空列文案打脸 | Vue `ModulesSection.vue:156-157`；WinUI `ModulesSection.xaml.cs:433-454`；文案 `colFolded`（zh `还有 {n1} 个已折叠` / en `{n1} more folded`，`zh-CN.mjs:448` / `en-US/Resources.json:465`）；WV-32/34、PM-17/18/19 日志通过 | 已落地 |
| 二轮 I2-1 | F-PM8 看板三列期望 3/3/2 | 设计表 `00-decisions.md:1572` 已更正；测试/分流输出与 `parsePipeline` 实算一致（F-PM8 汇总 `(8,2,3,3)`，见 V10） | 已落地 |
| 二轮 I2-2 | 反向验证补加载/出错态等 | 设计 RV-31…RV-39 均有实现证据（Vue RV-31/32/33/34/35/36/37/38；WinUI RV-31/32/33/34/35/36/37/38/39；见 §7.4） | 已落地（按设计不适用/可选处如实登记） |
| 二轮 I2-3 | 页面取到设置时合流 | WinUI `ShellViewModel.cs:110` `NoteSettings` 合流，调用点 `ShellViewModel.cs:81,103,129`、`ProjectListViewModel.cs:263`、`ProjectDetailPage.xaml.cs:233`、`SettingsPage.xaml.cs:78,151,315`；Vue `SettingsView.vue:62`、`store.js:112`；WV-30/PM-16 日志通过 | 已落地 |
| 二轮 I2-4 | `Index` 定义、R14、Tag 顺序、展开态保持 | WinUI `ModuleRowVm.Index:50`、`BuildRowVms:633` 可见行号；`ModulesSection.xaml:150-151` Tag 在 IsExpanded 前；`ModulesSection.xaml.cs:387-404` 行事件；PM-15/16、WV-34/35 日志通过 | 已落地 |
| 二轮 I2-5 | 两处行号引用更正 | 设计侧已改（`server.js:560-565` ReadFirst、`DomainsSection.vue:343`） | 已落地 |
| 二轮 I2-6 | V9b 只对两种降级写空数组 | `modules.test.js:606-610`；本次实跑 `en no-index stages: [] bad-yaml stages: []`、`empty` 出 5 行 en 标题 | 已落地 |
| 二轮 I2-7 | `StrokeDashArray` XAML 样式未编译验证 | `ModulesSection.xaml:31-33`；`12-impl-winui.md:44` 记录 Release 构建 0 警 0 错、运行期加载通过（本次未重跑构建，依门禁输出） | 已落地（依门禁输出） |
| 二轮 I2-8 | 宽态看板空行可能吃 `RowSpacing` | `ModulesSection.xaml:216` 初值 `RowSpacing="0"`；`ModulesSection.xaml.cs:486` `Board.RowSpacing = wide ? 0 : 12`；冒烟 PM-17/20 通过 | 已落地 |
| 二轮 I2-9 | en 双否定 | `en.mjs` / `en-US/Resources.json` `No modules waiting to start`（本次脚本 0 mismatch） | 已落地 |
| 二轮 I2-10 | 设置页三卡文字取设置失败为空壳 | `SettingsPage.xaml.cs:51-56` `ApplyStrings` 赋三句 `Content`，`:208-217` 只切 Style/ItemStatus | 已落地 |
| 二轮 I2-11 | 追平表/R-8 改「已修」 | 设计 §4 `:1946` 列了清单，但实际未改 `15-design-p6.md` 等 → 见 W-1 | **未落地（W-1）** |
| 二轮 I2-12 | 措辞按视口宽 | 设计侧已改（文档侧；Vue `@media (max-width: 720px)` `styles.css:792`、`verify-vue.mjs:1639-1657`） | 已落地 |

## 6. 文案、双语与规则检查

- 本次实跑 `node --input-type=module E:/Temp/g2-verify/check2.js`（动态 import 两个 Vue 字典 + 读 WinUI JSON + 解析设计 `00-decisions.md:654-678` 文案表）：
  ```
  zh keys 448 en keys 448 same keyset true
  winui zh keys 467 en keys 467 same keyset true
  design table rows: 25
  design table mismatches: 0
  ER-04 suspicious new values: 0
  placeholder mismatches: 0
  ```
- 25 键位置：Vue `zh-CN.mjs:427-451` / `en.mjs:427-451`；WinUI `zh-CN/Resources.json:444-468` / `en-US/Resources.json:444-468`；`gui.modules.*` 22 键 + `gui.settings.*` 3 键 ↔ `Modules.*` 22 键 + `PageSettings.*` 3 键，值逐字等于设计表。
- 本次实跑 `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：467 键成对 · 14 条规则通过`，exit 0；R9 对新增 `.cs` 中文字面量的检查包含 `ModulesSection.xaml.cs:192,197,374`（行尾 `// i18n-ignore: 诊断日志（不上屏）`）与 `:396`（`ServerHost.Log(` 诊断行）；新增 XAML 注释外无 CJK。
- ER-04：25 键无 emoji / 感叹号堆叠 / 「操作成功完成」式套话，en 无 CJK/全角标点（`check-res-keys` R4 通过），占位符集合 zh = en 且从 1 连续（脚本 0 mismatch）；`server.js:28-29` 本地中英短句与设计 D-PM-13 表逐字一致（V14 `settings.test.js:104,112` 逐字断言）。
- ER-05：新增/改动文件未发现明文敏感信息（无服务器地址/密码/token/密钥/wrangler 配置）。

## 7. 测试、冒烟、走查与反向验证

### 7.1 七项门禁（ask 给定 + 日志复核；标明是否重跑）

| 门禁 | 结果 | 本次执行/复核 |
|------|------|---------------|
| `cd engine/gui && npm test` | exit 0 | **本次重跑**：`# tests 64 / # pass 64 / # fail 0`（1.7s）；另单独跑 `node --test test/modules.test.js test/settings.test.js` → 18/18 |
| `vite build` | exit 0 | ask 给定；本次未重跑（会重写 `www-dist`）；`11-impl-vue.md:31,42` 记录 `✓ built in 1.77s` |
| `dotnet build（Release）` | exit 0 | ask 给定；本次未重跑（会写 `bin`/`obj`）；`12-impl-winui.md:36` 记录 `0 个警告 0 个错误` |
| `node engine/gui-winui/tools/check-res-keys.mjs` | exit 0 | **本次重跑**：`双语串表校验通过（v2）：467 键成对 · 14 条规则通过` |
| `node engine/design/engine-gui-project-modules/verify-vue.mjs` | exit 0 | ask 给定；本次读 `E:/Temp/pm-vue-rv/final-verify.log`：`verify-vue 完成：286 条 [ok]，0 条 [FAIL]`（`grep -c "^\[ok\]"` = 286；唯一 `[FAIL]` 字样在汇总行） |
| `smoke.ps1 -Port 47799` | exit 0 | ask 给定；本次读 `E:/Temp/pm-winui-step2/smoke-ps1.log` 末尾「冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立」 |
| `smoke-ui.ps1 -Port 47797`（整包） | exit 0 | ask 给定；本次读 `E:/Temp/pm-winui-step2/smoke-ui-full5.log`：`[ok]` 265 条、`[FAIL]` 0 条、`PM 段结束：29 行，过 26，败 0，不覆盖 3，用时 59s`、`exit=0`；另有 `final-baseline-pm2.log` 同 29/26/0/3 |

- 七项门禁修复轮数 1（ask 给定）：对应第 1 轮 `smoke-ui` M-8 的 UIA 瞬态读空，`12-impl-winui.md:228` + `10-impl-backend.md:489-500` 记录根因与复跑全绿；本次读日志复核。

### 7.2 新增测试（确实在跑且有断言）

- `engine/gui/test/modules.test.js`：12 条 V1–V9a、V10、V11、V9b（`test('V1…` 起逐条见 `:348-622`），断言 `assert.deepStrictEqual` / `strictEqual` 覆盖三态、字段/键序、缺 key、n/a、fail、零计入、name/domain、降级汇总、对齐（含独立参考实现 `:278-317`）、E2E、标题语言。
- `engine/gui/test/settings.test.js`：6 条 V12–V17（`:50-188`），断言缺省回读、合法值、九种非法值 400 + 中英短句、落盘、保留式写入逐键核对、坏文件/空提交。
- 既有 46 条测试文件零改动（`git diff --name-only -- engine/gui/test` 无已跟踪文件；`git status --short` 只多两个 `??` 新测试文件），全量 64/64 通过。

### 7.3 冒烟新行入表与走查断言

- `engine/gui-winui/tools/smoke-ui/Program.cs`：`PMRows` 29 项（`:9199-9205`）；`RunPMSegments` 分发 14 个子段（`:9953-9993`）；全量 run 尾调用 `:845`、`--pmonly` 分支 `:433-437`、`--pmonly` 解析 `:1280`、预写设置 `:274-281`；26 条 `new Row("PM-01"…)`…`PM-26`（`:9997-10878`）+ 3 条 `PmNotCovered`（`:10881-10883`）；PM 段日志实际产出 26 过 / 0 败 / 3 不覆盖。
- 既有断言随动（`Program.cs` diff 非 PM 段）：J-5/6/7 滚动（`:2218,2356,2499`）、`FindId`/`FindTyped` 60ms 重探（`:1684-1715`）、M-8/I-8 `WaitFor`（`:2981,2266-2268`）、`FirstStack` 选带标准栈资产的栈（`:5899-5915`）、`LeakDataIds` 加 5 数据容器 + 流水线条注释更新（`:9038-9043`）；均记录在 `12-impl-winui.md:220-228`，断言口径未见放宽（本次只读 diff 核对，未重跑 smoke）。
- `engine/design/engine-gui-project-modules/verify-vue.mjs`：1808 行、只用 `node:` 内建 + 本地字典 + 无头 Edge（`:1-25`）；出现了 WV-00…WV-38 全部 39 个行号，`check(` 调用 183 处；`final-verify.log` 286 条 `[ok]`；`verify-shots/` 24 张 PNG（`ls` 计数 24，被 `.gitignore` 忽略）。

### 7.4 反向验证记录核对

- **Vue**：`E:/Temp/pm-vue-rv/evidence/` 35 份 JSON（RV-1…RV-39 中 Vue 列有目标行的 34 条 + RV-8a/8b），审计结果 35/35 `red.status=1`、`green.status=0`、`green.failLines=0`、`hashesOk=true`；`target` 未命中仅记录已如实登记的 4 处：RV-1 未红 WV-31、RV-12 未红 WV-08、RV-8a 未红 WV-12、RV-8b 未红 WV-11（`11-impl-vue.md:219-222` 登记，审计输出一致）；Vue 列为「—」的 RV-15/17/19/20/39 未做（记录 §5.1/§6 已登记）。
- **WinUI**：`E:/Temp/pm-winui-step2/rv_evidence/` 39 份 JSON：30 条 `status=run` 全部 `targetsAllRed=true`、`missedTargets=[]`、`driverExit=1`；9 条 `status=skipped` 各有原因（RV-10/24/31 可选桩未做、RV-16/17/19/20/32/38 设计列为「—」），与 `12-impl-winui.md:234-274` 表逐条一致；记录同时给出 `E:/Temp/pm-winui-step2/rv_rerun*.log` 与 `rv_run_all.log`（`rv_run_all exit=127` 的旧日志仍在，最终整包 PM 复绿见 §7.1）。
- **后端**：`E:/Temp/pm-backend-8DoZtl/rv-run.js:13-25` 列 11 条（RV-1/2/3/4/5/14/17/18/19/20/29）及目标行；`rv-result.log` 只留 `[ok] RV-1 … tests 64 / pass 54 / 失败 10 … 目标行 V1：全部变红`；仓外目录内 `grep -rl "RV-2" … --include="*.log"` 无命中，其余 10 条首轮记录只在 `10-impl-backend.md:419-438` 表内，且该记录已如实写明「第一轮驱动标记计数写法错、修正标记后的复跑只完成 RV-1 就被中断」。本次不对该缺口作通过性推断，如实记在提示-1。
- 「改回」：Vue/WinUI 证据的 `hashesOk` 与备份还原一致；后端埋坏为仓外内存/镜像钩子，工作区 `engine/gui/lib/*.js` 未被写盘（本次 `git status` 与开工一致）。

## 8. 发现清单

### W-1（WARN，需用户确认处置）设计 §4「文档同步（DR-03）」未执行

**设计怎么写的**：`00-decisions.md:1939-1946`（§4 文档同步）列出：
1. `engine/gui/README.md`：详情页/设置页功能说明（`:35-39`）加「功能模块区与显示形态」；接口表（`:50`）`PUT /api/settings` 的键加 `moduleLayout`；
2. `engine/manual/04-workbench.md`：项目详情一行（`:17`）加「功能模块」；设置一行（`:19`）加「功能模块显示形态」；
3. 根 `README.md`：功能清单（`:31`）补功能模块列表；
4. `engine/design/engine-gui-winui-native/15-design-p6.md`：§5.3 第 6 点（`:568`）、R-8（`:904`）、差异表 ④（`:54`）改「已修」；`:825`「一处候选，需用户批准，未获批不做」补「已批准并修掉」；`26-impl-p6.md:155` 与 `29-summary-p2-p6.md:462` 各补「后续已修」注。

**实际状态（本次只读核对）**：
- `git status --short` / `git diff --name-only` 中 `engine/gui/README.md`、`engine/manual/04-workbench.md`、根 `README.md`、`15-design-p6.md`、`26-impl-p6.md`、`29-summary-p2-p6.md` 全部无改动；`grep -n "功能模块\|moduleLayout" engine/gui/README.md`、`grep -n "功能模块\|moduleLayout" engine/manual/04-workbench.md`、`grep -n "功能模块\|moduleLayout" README.md` 均无命中；`15-design-p6.md:54/568/825/904` 仍是「恒为中文 / 未获批不做」旧话；`26-impl-p6.md:13,136,155`、`29-summary-p2-p6.md:462` 无「后续已修」。
- 三份实施记录均声明文档同步不在本轮归属：`10-impl-backend.md:6,473`（「文档同步……不在本轮文件归属内」）、`11-impl-vue.md:6,14,46,230`（「文档同步不在本记录内」「没跑」）；`12-impl-winui.md:6` 的第二步范围只列 WinUI 客户端与 README 同步，`:179` 声明未碰 `engine/gui/**` 等工作区文件。唯一已同步的文档是 `engine/gui-winui/README.md`（`:6,50,73-74,86-89,137-143`）。

**后果**：README / 手册 / 追平表仍描述旧行为（设置只能改引擎位置、详情页没有功能模块、阶段标题仍是已知缺口），与代码和设计 v1.5 不一致，违反 `engine-rules.md:66` 的 DR-03「同一交付内同步更新」。

**建议**：由主会话在本交付内指派补齐上述 6 个文件（措辞照设计 §4）；或在用户明确确认下把文档同步作为独立后续交付并写入实施记录。该项不改不影响代码运行与已过门禁。

### W-2（WARN，低）`server.js:568` 向导兜底 `pipeline` 缺新字段

- `engine/gui/server.js:568`：`let pipe = { current: null, nextCommand: null, stages: [], reason: 'no-index' };`；`:569` 读取/解析 `INDEX.md` 失败时响应仍用该四字段对象。设计 D-PM-4（`00-decisions.md:275`）写明 `POST /api/projects/wizard` 的 `pipeline` 对象「同步多出这两个字段」；V7 要求降级结果都带 `modules: []` 与 `moduleSummary` 四个 0。
- `10-impl-backend.md:472` 已登记：「只在 `profiles/<name>/workspace/INDEX.md` 读盘抛错这条注释写着『不该发生』的路径上出现……按设计『pipeline 路由不动』与本轮 `server.js` 归属没有动。要补的话是在这个对象字面量上加 `modules: [], moduleSummary: { total: 0, complete: 0, inProgress: 0, pending: 0 }`，请主会话定」。
- 影响面：当前 Vue/WinUI 向导代码不读 `pipeline.modules`（仅 `improvements.test.js:153` 断言 `pipeline.current`），无实际消费者受影响；但接口形状在异常分支不一致。建议补上两键，或由用户确认维持现状并保留登记。

### 提示-1：后端反向验证留档只有 RV-1 复跑结果

- 详见 §7.4；`10-impl-backend.md:435-438` 已如实登记第一轮标记错误与复跑中断；其余 10 条的「首轮目标行变红」无独立日志可复核。若用户要求完整留档，可重跑 `rv-run.js` 并保存 11 条输出（会写仓外文件，需用户同意）。

### 提示-2：工作区预存/并行改动不算本交付越界，但按字面「零改动」需确认

- 起始 `git status --short` 就有 `M .gitignore`（新增 `engine/design/*/verify-shots/` 两行，mtime 2026-12-19 23:13，设计 v1.5 `:16` 记为别的工作所留）、`M engine/INDEX.md`（新增 `engine-gui-project-modules` 与 `engine-gui-project-opensource` 两段 pipeline 条目，+12 行；Gate 1 两轮报告已记该文件为未提交改动，`00-decisions.md:16` 说明非本设计所改）、`?? engine/design/engine-gui-project-opensource/`。三份实施记录均明确未改这些文件；实现相关 diff 不含 `engine/INDEX.md` / `engine/cli` / 列表卡 / `PipelineBar*`。

### 提示-3：未重跑的门禁

- `vite build`、`dotnet build（Release）`、`verify-vue.mjs`、`smoke.ps1`、`smoke-ui.ps1` 本次未重跑（只读检查员；脚本门禁输出由 ask 给定，并读外部日志复核）；`npm test` 与 `check-res-keys` 已实跑。`verify-vue.mjs` 与两级冒烟会写 `verify-shots/`、发布/临时目录与 `bin/obj`，本次未触碰。

## 9. 未执行 / 未验证事项（如实登记）

- 上述 §7.1 中未重跑的构建与冒烟、§7.4 后端 10 条 RV 无留存日志、WinUI 9 条 RV 按设计不适用/可选桩不覆盖（PM-27/28/29 及真机视觉项，记录 `12-impl-winui.md:281-282`）。
- `00-decisions.md` 提到的真机视觉项（悬停 tooltip 不经 UIA、明暗主题观感、讲述人播报/Tab 序、极窄窗截断）仍归真机清单，Gate 2 只读不启动客户端。
- 无激活 profile，因此没有执行 BE-xx / FE-xx / AL-xx 栈级扫描（引擎自身开发模式，历轮同口径）。

## 10. 汇总与判定

- 机制层 GR-01~GR-06：6/6 通过（GR-01/02/03/05 附注，无 CRITICAL 失败）。
- 必查 1~7：7/7 通过（第 2/3/7 项附注；设计条目 D-PM-1~D-PM-11 全部有落地证据，D-PM-12/13 同样落地）。
- WARN：2 条（W-1 文档同步未做；W-2 向导兜底缺两字段）；提示：3 条。
- **判定：WARN** —— 代码与门禁本身无阻断项；按用户既定策略暂停等确认：请确认 W-1 的文档同步由主会话在本交付内补齐还是另行处理，以及 W-2 是否现在补 `server.js:568` 的两个字段。确认后即可进入提交/交付；建议提交前主会话一并处理提示-2 的工作区分账并更新 `engine/INDEX.md` 状态。
