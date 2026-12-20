# Gate 2 验证报告 — 代码→交付门控

> 📎 **全文级参考示例（demo）声明**：本报告里出现的项目名、夹具名（`os-mit`、`os-apache`、`demo`、`stack-a`、`os-open`、`os-pkg`、`os-plain`、`os-lic`、`os-nolic`、`os-ui`、`os-plain2`、`Example Holder` 等）、路径、版权人与仓库地址一律是中性示例、测试夹具或占位符，不对应任何真实项目配置；不记录本机 git 用户名的真实值。

| 项 | 值 |
|----|-----|
| 模块 | engine-gui-project-opensource（项目开源标记 + 开源架子 + 文档树第一节） |
| 检查对象 | `engine/design/engine-gui-project-opensource/00-decisions.md` v1.2；复核记录 `01-gate1-recheck.md`、`01-design-v1.2-recheck.md`；实施记录 `10-impl-backend.md`~`13-impl-docs.md`；Gate 1 报告 `01-gate1-report.md`；工作区全部改动（只读核对） |
| 扫描路径 | `engine/gui/`（`server.js`、`lib/`、`src/`、`test/`）、`engine/gui-winui/`（`Infrastructure/`、`ViewModels/`、`Views/`、`Strings/`、`tools/`、`README.md`）、`engine/cli/lib/lang/`、根 `README.md`、`engine/manual/`、`engine/design/engine-gui-project-opensource/` |
| 检查时间 | 2026-12-20 |
| 执行者 | Gate 2 检查员（只查不改：未改任何源码、测试、字典与文档；本报告除外） |
| 依据 | `.claude/skills/validation/SKILL.md` Gate 2 节；`.claude/rules/engine-rules.md` GR-01~GR-06、ER-04、ER-05、DR-03；本次任务书八项必查 |
| 门禁输入 | 脚本已执行八项门禁全部 exit 0、修复轮数 3（任务给定，见 §3）；本次复核实跑 `gui npm test`、`cli npm test`、`check-res-keys`、`opensource.test.js`、两项 v2 测试与多组 `node` 探针，结果见 §3 |
| **判定** | **WARN**（GR-01~GR-06 机制层全部 PASS，无 CRITICAL、无 FAIL；3 条低级别待确认项见 §4，按用户既定策略暂停等确认后再交付） |

## 0. Profile 绑定（SKILL 第 0 步）

- 实读 `.claude/settings.json`：`env.ACTIVE_PROFILE = ""`、`env.ACTIVE_STACKS = ""`，未激活 profile，没有栈级 / 业务级规则可叠加。
- 按引擎机制层检查：引擎核心规则 ER-01~ER-05、GR-01~GR-06、DR-01~DR-04，加本模块任务书八项必查与 SKILL Gate 2「结果判定」语义。SKILL 的 BE-xx（Java 后端）与 FE-xx（业务表单 PageSpec）清单在本模块不适用（本仓是引擎自带本机工具，无激活栈；与 `01-gate1-report.md:14-16` 的口径一致）。**如实登记**：未激活 profile，因此没有跑任何栈级扫描命令。

## 1. 门控判定（GR-01~GR-06 机制层）

| 编号 | 规则要点 | 判定 | 证据 |
|------|----------|------|------|
| GR-01 | 提交前必须执行激活层规则扫描，CRITICAL 必须修复 | PASS（机制层） | 无 CRITICAL 违规。本次实跑 `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：507 键成对 · 14 条规则通过`（exit 0，含 R9 代码/ XAML 中文字面量扫描）；ER-04 文案与设计逐字一致（§2 第 6 项）；ER-05 敏感信息扫描 0 命中（§2 第 6 项）；新增引擎文本无 profile 专名（`engine/gui/lib/opensource.js:1-4`、`engine/gui/test/opensource.test.js:1-4` 等，仅新增测试文件与设计记录带/无需 demo 声明，其余为代码注释）。未激活栈规则，栈级扫描不适用 |
| GR-02 | 代码变更必须编译通过 | PASS | `vite build` exit 0（任务给定门禁输出；`11-impl-vue.md:93` 记录 3 次通过）；`dotnet build engine/gui-winui -c Release` exit 0、0 警告 0 错误（任务给定门禁输出；`12-impl-winui.md:87,141`）。本次未重跑两个构建（任务说明已给出门禁输出、且构建会写 `www-dist`/`bin`/`obj`） |
| GR-03 | 新增 / 修改接口必须补 E2E 测试 | PASS | 新增/改动接口全部有真实服务 E2E 断言：`GET/POST/PATCH /api/projects`、`GET /api/overview`、`GET /api/projects/detect-open-source`、`POST /api/projects/wizard`、`GET /api/engine/catalog`、`GET /api/projects/:id/docs` 与 `search`，落点 `engine/gui/test/opensource.test.js:214-843`（BT-OS-09~37；本次实跑 37/37 通过） |
| GR-04 | 测试代码必须编译通过且可运行 | PASS | 本次实跑 `cd engine/gui && npm test` → `# tests 101 / # pass 101 / # fail 0`；`node --test test/opensource.test.js` → 37/37；`node --test test/modules.test.js test/settings.test.js` → 18/18；`cd engine/cli && npm test` → 102/102 |
| GR-05 | 前后端契约逐一对齐 | PASS | 总览 `openSource` 对象、登记表可选布尔、识别端点、向导四字段、`gitUserName` 在服务端、Vue、WinUI 三处字段名与取值一致（§2 第 3 项）；D-OS-16/21/25 三张字典/串表逐行与设计对照 0 差异（§2 第 6 项） |
| GR-06 | 前后端对齐检查在标记前端完成前执行并记录结果 | PASS | `11-impl-vue.md:13-86`（§1 落地证据逐文件）与 `12-impl-winui.md:15-81`（§1 证据 + §2 设计条款对照自检）均有对齐记录；`10-impl-backend.md:12-97` 记录后端契约落点；`13-impl-docs.md` 记录文档同步 |

## 2. 八项必查逐项结果

### 1) 设计条目逐条有落地证据 — 通过（附 1 条低级别文档出入，见 §4 W-1）

D-OS-1~D-OS-31 每条均在代码中能指到位置；实施记录里的主要引用回源码核对一致（个别记录的行区间包含紧邻辅助函数，如 `10-impl-backend.md:44` 写 `scaffold.js:550-593`，实际 `normalizeOpenSourceRequest` 起于 `engine/gui/lib/scaffold.js:562`、`echoValue`/`wizError` 在 `:550-560`，范围覆盖合理）。

| 决策 | 落地证据（文件:行） |
|------|--------------------|
| D-OS-1 | `engine/gui/lib/opensource.js:57-84`；`engine/gui/server.js:379-382`（手动标注优先于自动识别）；`engine/gui/src/views/ListView.vue:122`、`engine/gui-winui/ViewModels/ProjectListViewModel.cs:109-119`（仅 `isOpen` 为真显示） |
| D-OS-2 | `engine/gui/lib/opensource.js:10-14`（六词闭源表、词干/扩展名次序、1 MB）、`:21-37`（根目录 `package.json`、去 BOM、1 MB）、`:39-55`（只读根目录、常规文件、非空、真实文件名）、`:57-84`（求值次序与 `try/catch` 永不抛）；本次 node 探针 70 条断言全过（§3） |
| D-OS-3 | `engine/gui/lib/registry.js:3,38-54,74-83,98`（可选布尔、`null` 删键、保留条目其它键、`version:1`）；`engine/gui/server.js:287-288,331-334` |
| D-OS-4 | `engine/gui/src/views/ListView.vue:122`、`DetailView.vue:179,182-208`；`ProjectListViewModel.cs:109-119`、`ProjectDetailViewModel.cs:138-160`（手动/自动/无信号三态与「开源标注 · 手动」文字） |
| D-OS-5 | `engine/gui/server.js:379-392`（正常行追加 `{isOpen, source, detail}`，错误行 `:391` 为 `openSource: null`，其余字段不动）；`EngineApi.cs:56-71`；`EngineApi.Project.cs:67-69`；`opensource.test.js:304-333`（BT-OS-12 八现有字段逐一在） |
| D-OS-6 | `engine/gui/server.js:278-293`（POST 校验与 `osFlag`）、`:308-337`（PATCH 扩键、三键至少一项、类型 400、`null` 清除）；`registry.js:38-54,75-83`；`EngineApi.cs:127-134`；`EngineApi.Project.cs:82-94`；`AddView.vue:89-97`；`DetailView.vue:124-139`；`opensource.test.js:214-302,361-382` |
| D-OS-7 | `engine/gui/server.js:294-302`（缺/空白 `root` 400、`trim()+path.resolve`、200 形状）；`EngineApi.Project.cs:96-103`；`AddView.vue:41-60`；`opensource.test.js:335-359,822-843`（BT-OS-13、37） |
| D-OS-8 | `engine/gui/server.js:583-592`（落盘前校验、仅表单版权人为空才起 git）；`engine/gui/lib/scaffold.js:562-593`（`normalizeOpenSourceRequest`、`E-WIZ-5~8`、`statusCode=400`）；`WizardSteps.vue:141-172`；`EngineApi.Stacks.cs:55-57,135-159`；`opensource.test.js:476-495`（BT-OS-18 含「目标目录未创建」） |
| D-OS-9 | `engine/gui/lib/scaffold.js:596-611`（家目录、`git config --get user.name`、默认 3000ms 超时、失败 `null` 不抛）；`engine/gui/server.js:544`（catalog 顶层 `gitUserName`）；`EngineApi.Stacks.cs:50-53,91-101`；`WizardSteps.vue:27-79`（挂载取 catalog 回填）；`opensource.test.js:529-554,571-581`（BT-OS-20 含 `.exe` 替身 + `elapsed >= 50`，BT-OS-22） |
| D-OS-10 | `engine/gui/server.js:603`（`registry.add` 两参，不带手动标注）；`opensource.test.js:425,767-780`（登记无键 + 总览来源 `license-file`） |
| D-OS-11 | `engine/gui/lib/scaffold.js:441-451`（`makeWriter` 根边界断言）、`:455-504`（`scaffoldProject` 可选 `openSource`，写完 `CLAUDE.md` 后调用）、`:507-547`（`scaffoldOpenSource`：已有文件跳过记 `skipped`、不写 `.gitignore`、LF 归一、返回 `{files, skipped}`）；本次 node 探针 31 条断言全过（含不覆盖、非开源不生成、单遍替换） |
| D-OS-12 | `engine/gui/lib/scaffold.js:29-40`（MIT 9 行）、`:41-245`（Apache-2.0 202 行）；本次从 `00-decisions.md:373-385,389-594` 取出两段重算并生成对比：MIT 9 行/1075 字节/SHA-256 `aaa72659…b3544`、第 5/7/9 行 436/126/464 字节与三段指纹一致；Apache 202 行/11358 字节/SHA-256 `cfc7749b…5d30`、无 CR 无 BOM 首行空，生成结果与设计**逐字节相等** |
| D-OS-13 | `engine/gui/lib/scaffold.js:246-278`；生成产物与设计 `00-decisions.md:605-636` 逐字节相等（本次复算 `true`，1430 字节） |
| D-OS-14 | `engine/gui/lib/scaffold.js:279-303`；MIT 版与设计逐字节相等；Apache 版徽章行与 License 节两处替换与设计逐字节相等（本次复算 `true`） |
| D-OS-15 | `engine/gui/lib/scaffold.js:305-357`；生成产物与设计 `00-decisions.md:693-745` 逐字节相等（本次复算 `true`） |
| D-OS-16 | `engine/cli/lib/lang/zh-CN.js:302-306,321-324,334` 与 `en.js` 同键；本次解析设计表 9 行逐键比对：0 差异；`cd engine/cli && npm test` 102/102 |
| D-OS-17 | `engine/gui/src/format.js:31-38`；`ListView.vue:9,122`；`DetailView.vue:7,179`；复用既有 `.chip.plain`，未加新颜色/变量（`styles.css:191-200` 未改） |
| D-OS-18 | `engine/gui/src/views/AddView.vue:16-78`（六态、`osTouched`、序号防竞态、400ms 防抖）、`:89-114`（只在 `复选框 !== (osDetected ?? false)` 时带 `openSource`）、`:169-172`（`add-os-check` / `add-os-hint`）；`styles.css:808-809` |
| D-OS-19 | `engine/gui/src/components/WizardSteps.vue:27-79`（步骤 id 列表、四步标签、版权人校验、`gitUserName` 默认值）、`:141-172`（四字段载荷、两个成功分支都接 `createdOs`）、`:175-277`（步骤条、`wiz-os-check`、许可证步、预览两行）；`styles.css:808-811` |
| D-OS-20 | `engine/gui/src/views/DetailView.vue:102-145`（三选预选、同值收起、成功/失败/重拉、Esc）、`:182-208`（`detail-os-btn`、`detail-os-edit`、三单选、保存/取消、状态行）；`styles.css:812-815` |
| D-OS-21 | `engine/gui/src/lang/zh-CN.mjs:452-491` 与 `en.mjs:452-491` 共 40 键，本次逐行对照设计表 40 行 0 差异；21 个 `id`/类钩子逐个在 Vue 模板中命中（本次脚本 `missing []`）；键集 zh/en 相等（各 488 键） |
| D-OS-22 | `EngineApi.cs:52-54,56-71,127-134`；`EngineApi.Project.cs:67-69,91-103`；`EngineApi.Stacks.cs:50-57,91-101,135-159`；原有重载与既有方法签名均未动（只加不改） |
| D-OS-23 | `ProjectListViewModel.cs:69-121`（`BuildChips` 追加开源芯片与三种悬停说明）；`ProjectDetailViewModel.cs:96-160,247-266`（`OsEditing`/`OsSaving`/`ToolsEnabled`/`OsBtnText`/`OsStateText`/`SaveOpenSourceAsync`）；`ProjectDetailPage.xaml:179-184,247-299`；`ProjectDetailPage.xaml.cs:71-75,453-503` |
| D-OS-24 | `AddProjectPage.xaml:144-145,164-176`；`AddProjectPage.xaml.cs:30-36,50-54,58-61,128,206-278,293-298`（同 Vue 状态机与提交规则）；`IncubateWizard.xaml:40-54,176-255`；`IncubateWizard.xaml.cs:91,129-143,157-166,179-213,232-283`；`IncubateWizardViewModel.cs:60-104,125-140,155-177,205-215` |
| D-OS-25 | `Strings/zh-CN/Resources.json:469-508` 与 `en-US/Resources.json:469-508` 共 507 键成对；本次按设计表解析 40 对机械映射与值：0 差异，且 WinUI zh/en 值逐字等于 Vue 对应键；22 个新增 AutomationId 全部在 XAML 命中（本次脚本 `missing []`）；`LeakDataIds` 追加四 Id 在 `Program.cs:9169-9172`；布局约定逐条核对（列宽 760 在 `ProjectDetailPage.xaml:258`、`AutomationStackPanel` 容器在 `:249` 与 `IncubateWizard.xaml:191`、未新增资源键） |
| D-OS-26 | 新增 `engine/gui/test/opensource.test.js` 37 条（37 个 `test(`、180 处 `assert`，BT-OS-01~37 编号齐全）；本次实跑 37/37；`docs.test.js` 未改且全过（GUI 101/101）；门禁命令与基线见 §3。测试放置偏离见 §5 |
| D-OS-27 | `engine/design/engine-gui-project-opensource/verify-vue.mjs` 存在（单文件，仅 `node:` 内建 + 本地字典导入，`:8-15`；`import.meta.url` 上溯三级 `:17-20`；临时目录 + 预写 `settings.json` `:626-633`；`--port 0` 按 PID `netstat` 查端口并拒 47730 `:111-124,649-658`；无头 Edge 参数与 `DevToolsActivePort` `:679-702`；按 URL 选 page 目标 `:707-715`；`Fetch.enable/fulfillRequest/continueResponse` `:257-302,728-733`；夹具经向导接口 `:582-600`；期望值取字典/回读 `:38-43`；OSV-19 只输出相等/不相等且先换占位符再截图 `:1001-1032`；收尾按 PID `Browser.close`+`kill()`+删临时目录 `:125-153`；27 张截图自检 `:1219-1227`；exit 0/1 `:1231-1239`）；任务给定门禁输出 exit 0；本次未重跑 |
| D-OS-28 | `tools/smoke-ui/Program.cs:181-195`（第八期头注）、`:10996-11961`（OS 段实现，13 个 `SegOs*` 函数共 233 处 `r.Is/Eq/Done` 断言）、`:11010-11015`（`OSRows` OS-01…OS-30）、`:273,324-336,496-501,1374`（`--osonly` 与预写 settings）、`:9172`（LeakDataIds 四 Id）、`:11656-11680`（OS-22 隐私：只写相等/不相等，断言后换占位符）；任务给定整包冒烟 exit 0（`12-impl-winui.md:144-145` 记 OS 30/30）；本次未重跑 |
| D-OS-29 | DR-03 逐项核对见 §2 第 7 项；`13-impl-docs.md` 记录的 19 项与实文件一致（`README.md:31`、`engine/gui/README.md:10-12,22-23,36-44,54-56,63,80-81`、`engine/gui-winui/README.md:25-33,55-59,69-70,108-109,140,149-158`、`engine/manual/04-workbench.md:16-17,35-39,49-51,62`、`engine/manual/05-new-project.md:15-17,58`、`docs.js:4`、`EngineApi.Docs.cs:15-20`、`Program.cs:181-195`）；两处如实登记的出入见 §5 |
| D-OS-30 | 边界与不做的事均已遵守：只生四份文件、不生成 `.gitignore`/`NOTICE`（`scaffold.js:529-534`；本次探针 `no .gitignore: true`）；`private: true` 不参与判定（`opensource.test.js:149-158`）；标注不入历史（`server.js:322-336` 未调 `history`）；风险与已知误报/漏判如实登记（`00-decisions.md:1276-1305`） |
| D-OS-31 | `engine/gui/lib/docs.js:4`（头注）、`:19-20`（`ROOT_DOC_NAMES`）、`:62-70`（`rootDocFiles`）、`:81-92`（第一节「项目文档（根目录）」排引擎手册之前，空则不出节；引擎手册只来自 `collectMd(root,'engine')`）、`:196-202`（搜索共用名单）；`engine/cli/lib/lang/zh-CN.js:334` / `en.js:334` 标题键；`opensource.test.js:665-781`（BT-OS-29~34 本次 37/37 中全过）；`docs.test.js:117-119` 既有断言仍过（GUI 101/101）；WinUI 冒烟 P3-02 `Program.cs:3508-3531` 与 P3-04 `:3590-3599` 判据未改，整包冒烟 exit 0（任务给定）；手册 `04-workbench.md:35-39`、`05-new-project.md:58` 已同步 |

**v1.2 对 R-1~R-5 的修正核对**：

- R-1（反向验证四行）：`00-decisions.md:1251`（闭源词表 10 处）、`:1257`（指纹两处断言）、`:1258`（文档树三类断言）已改；`:1250`（识别函数）仍保留「BT-OS-03、05、07 全是反向断言，仍绿」的旧错（BT-OS-07 含 BOM 正向断言，`00-decisions.md:1099`、`opensource.test.js:160-190`；实现记录 `10-impl-backend.md:125` 如实写了 BT-OS-07 红）——复核记录 `01-design-v1.2-recheck.md:97` 的 F-1 未见回改，见 §4 W-1。
- R-2（BT-OS-29 夹具）：测试实作 `opensource.test.js:668` `mkRepo({ active: 'demo', stacks: [] })`，预期三节（`:676-678`），通过。**已落地**。
- R-3（BT-OS-20 替身 git）：`opensource.test.js:532-544` 复制 `process.execPath` 为 `git.exe` + `NODE_OPTIONS=--require` 卡住脚本 + `timeout: 50` + `elapsed >= 50` 断言，通过。**已落地**。
- R-4（文档树措辞与 `SEE LICENSE IN` 大小写）：`00-decisions.md:66,1288,1321` 措辞已改；`opensource.js:74` 转大写比较；`opensource.test.js:166-167` 大小写成对断言，通过。**已落地**（v1.1 更新记录 `:1441` 旧措辞仍在，见 §4 W-1）。
- R-5（WinUI 夹具标签）：`Program.cs:185-188,11129,11903,11912` 使用 WF-A~E、WF-G、WF-H 七个；`12-impl-winui.md:131-134` 与冒烟跑通。**已落地**。

### 2) 范围零越界 — 通过

- **没有 git 提交**：`git log --oneline -1` → `6a213a2 feat(engine-gui): 项目功能模块列表……`（HEAD 未动）；`git diff --cached --name-only` 0 行（无暂存）；全部改动为工作区 `M` 与未跟踪 `??`（`git status --short` 实查 44 项，加本报告 45 项）。
- **`engine/INDEX.md` 没动**：`git status --porcelain -- engine/INDEX.md` 空；`git diff --quiet -- engine/INDEX.md` exit 0。
- **`engine/cli` 只动了语言字典**：`git status --porcelain -- engine/cli` 只有 `M engine/cli/lib/lang/en.js`、`M engine/cli/lib/lang/zh-CN.js`；`engine/cli/test/i18n.test.js` 未改（两语言键集同步新增，自动覆盖）；`engine/cli` 102 测试全过。
- **未动功能模块列表（v2）代码，v2 测试仍全绿**：v2 专属文件（`engine/gui/lib/pipeline.js`、`engine/gui/lib/engine.js`、`engine/gui/src/components/ModulesSection.vue`、`engine/gui/src/views/SettingsView.vue`、`engine/gui-winui/Views/Sections/ModulesSection.*` 等）不在 `git status` 中；共享文件的改动全为追加（`ProjectDetailViewModel.cs`、`server.js`、`DetailView.vue`、`ListView.vue` 等的 diff 新增行，无 v2 逻辑被删改；`Program.cs` 的 PM 段未改）。本次实跑 `node --test test/modules.test.js test/settings.test.js` → `# tests 18 / # pass 18 / # fail 0`；`cd engine/gui && npm test` 全量 101/101 通过。整包 `smoke-ui.ps1` exit 0（任务给定；`12-impl-winui.md:144` 记 PM 26 过 0 败）。
- **`engine/gui/src-tauri` 没动**：不在 `git status`；`git diff --quiet -- engine/gui/src-tauri` exit 0。
- 其它：`package.json` / `package-lock.json` 未动（verify-vue 零新依赖）；`.gitignore` 未动（`:13` 忽略条目已在 HEAD）；`engine/design/*/verify-shots/` 不入库。
- 说明：`engine/gui-winui/tools/smoke-ui/Program.cs` 除 OS 段外有 3 处既有驱动健壮性/锁屏自适应修改（`Program.cs:244-265,640-645,756-777,797-801,7456-7473`），全在 `12-impl-winui.md:119-121,153` 登记；不触碰 v2 功能代码与 PM 行表。

### 3) 前后端契约对齐 — 通过

| 契约面 | 服务端 | Vue | WinUI | 核对结果 |
|--------|--------|-----|-------|----------|
| 总览行 `openSource` 对象 `{isOpen, source, detail}` | `server.js:379-392`（手动优先 `{isOpen: p.openSource, source:'manual', detail:null}`，否则 `detectOpenSource`；错误行 `:391` `openSource: null`；现有字段只增不改） | `ListView.vue:122`、`DetailView.vue:179,102-116`（`p.openSource && p.openSource.isOpen`、`?.` 防御） | `EngineApi.cs:58-68`（`OpenSourceInfo? OpenSource = null`）；`EngineApi.Project.cs:67-69`；`ProjectListViewModel.cs:109-119`；`ProjectDetailViewModel.cs:138-160`（可空防御） | 三处形状/字段名/取值一致；`opensource.test.js:304-333`（BT-OS-12）实跑通过；老服务端缺键 Vue/WinUI 均按无信号/空处理 |
| 登记表可选布尔 `openSource`（`true/false` 手动、缺键自动、`null` 删键） | `registry.js:38-54,74-83`；`server.js:282-288`（POST 布尔/`null`/其它 400）、`:308-337`（PATCH 三键校验、`null` 删键、404） | `AddView.vue:89-97`（仅改过开关才发布尔）；`DetailView.vue:124-139`（`auto/open/closed` → `null/true/false`） | `EngineApi.cs:127-134`（新重载 `{root,note,openSource}`）；`EngineApi.Project.cs:91-94`（`PatchProjectOpenSourceAsync` 走既有 PATCH）；`AddProjectPage.xaml.cs:293-298` | 一致；老登记表无键走自动识别（`opensource.test.js:267-302` BT-OS-11 实跑通过）；`version:1` 与既有字段保留（BT-OS-09） |
| 识别端点 `GET /api/projects/detect-open-source?root=…` | `server.js:294-302`（去空白 + `path.resolve`；缺/空白 400；不存在路径 200 无信号） | `AddView.vue:41-60`（`encodeURIComponent`，400ms 防抖，序号防竞态） | `EngineApi.Project.cs:96-103`（`Uri.EscapeDataString`）；`AddProjectPage.xaml.cs:246-278` | 一致；`opensource.test.js:335-359,822-843`（BT-OS-13/37）实跑通过 |
| 向导四字段 `openSource/license/copyrightHolder/tagline` 与 `E-WIZ-5~8` | `server.js:583-592`；`scaffold.js:562-593`（默认 MIT、`SEE LICENSE IN` 之外校验、`E-WIZ-5~8` + `statusCode=400`、单行/控制字符/200 字上限）；`E-WIZ` 短句 `cli/lang/zh-CN.js:321-324` / `en.js:321-324` | `WizardSteps.vue:141-172`（仅开源时追加四字段；两个成功分支都接 `createdOs`）；`WizardSteps.vue:27-79`（版权人校验与默认值） | `EngineApi.Stacks.cs:55-57,135-159`（`WizardOpenSource`、新重载，`Enabled=false` 走原七参）；`IncubateWizardViewModel.cs:205-215`；`IncubateWizard.xaml.cs:232-283` | 一致；`opensource.test.js:386-527`（BT-OS-15~19）实跑通过；E-WIZ-5/6/8 断言含目标目录未创建 |
| 引擎目录 `gitUserName` | `server.js:544`（顶层追加，不缓存） | `WizardSteps.vue:66-75`（取 catalog 顶层 `gitUserName` 回填版权人） | `EngineApi.Stacks.cs:50-53,91-101`（`EngineCatalog.GitUserName` 可空防御）；`IncubateWizardViewModel.cs:125-140`；`IncubateWizard.xaml.cs:157-166` | 一致；`opensource.test.js:571-581`（BT-OS-22）实跑通过 |
| 老消费者不受影响 | 总览只增键、错误行加 `openSource:null`、PATCH 旧 `note/root` 语义保留、POST 缺省行为不变 | `openSource` 全程按可选防御 | `ProjectOverviewRow` 末尾加可选参数、原方法签名不动 | `opensource.test.js:304-333` 断言八现有字段仍在；`gui.test.js` 全量通过（101 项含既有全链路/总览新鲜度） |

### 4) 识别规则与架子 — 通过

本次用 `node` 实跑（§3 命令 1、2）覆盖：六个闭源词（大小写/首尾空白、带与不带 `LICENSE` 均盖过）12×2 组；许可证文件名清单（`LICENSE`、`license`、`License.MD`、`licence`、`LICENCE`、`license.markdown`、`LICENSE.txt`、`COPYING`、`COPYING.rst`、`COPYING.md` 等）与固定求值次序（无扩展名优先于 `.md`，`.md` 优先于 `.markdown`，`.txt` 优先于 `.rst`）；子目录/同名目录/0 字节/`LICENSE-MIT` 不命中；`package.json` 的 `license` 值（`MIT`/小写保留原值、BOM 可识别、`SEE LICENSE IN` 大小写成对无信号、非字符串/空/数组/对象/坏 JSON/目录/1 MB 边界精确通过、1 MB+1 无信号）；`private:true` 不参与；不存在/文件根/空参数不抛。共 70 条断言全过。

架子：`scaffoldOpenSource` 预置 `LICENSE` 保留原内容并记 `skipped`、其余三份写入（BT-OS-21 对应探针过）；四份全预置全跳过；`scaffoldProject` 不带 `openSource` 四文件与 `.gitignore` 都不生成，带 `openSource` 生成四份且不生成 `.gitignore`；`normalizeOpenSourceRequest` 的 `E-WIZ-5~8` / 缺省 MIT / git 名兜底 / tagline 首行截断；单遍替换（版权人与简介互为 `{{…}}` 不二次替换）；生成文件无 CR、无 BOM、全 LF。两份 `LICENSE` 与 `CONTRIBUTING.md`/`README.md`/`RELEASING.md` 模板与设计全文逐字节相等（MIT `aaa72659…`、Apache `cfc7749b…`；三段指纹与 D-OS-12 表一致）。

### 5) 文档树（D-OS-31） — 通过

- 实现：`docs.js:19-20` 名单封闭四项；`:62-70` 按固定次序只收仓根实测常规文件；`:81-92` 第一节「项目文档（根目录）」在「引擎手册（engine/）」之前、空则不出节、引擎手册节只来自 `collectMd(root,'engine')`；`:196-202` 搜索复用同名单；`EDIT_EXACT`/`EDIT_PREFIXES`（`:109-110`）未动（`CLAUDE.md` 可改、`README/CONTRIBUTING/RELEASING` 只读 `E-DOC-1`）。
- 标题双语：`zh-CN.js:334`「项目文档（根目录）」/`en.js:334`「Project docs (repo root)」；`docs.js:84` 经 `t('srv.docs.projectDocs')` 取当前语言；BT-OS-31 实跑通过。
- 新增测试：BT-OS-29（三节次序 + 第一节四项 + 第二节仅 `engine/README.md` + 夹具 `mkRepo({active:'demo',stacks:[]})`）、BT-OS-30、31、32（搜索到 `CONTRIBUTING.md`/`RELEASING.md`）、33（白名单）、34（向导开源项目第一节四项、`LICENSE` 不进树）全部在 `opensource.test.js:665-781`，本次 37/37 通过。BT-OS-30 的一处断言偏弱见 §4 W-3。
- 既有受影响的测试：`engine/gui/test/docs.test.js:115-119` 未改，夹具写了 `engine/README.md`（`:108-109`），「引擎手册」节仍在；GUI 全量 101/101 通过（含 `doc-center.test.js`）。
- WinUI 冒烟 P3-02/P3-04：`Program.cs:3508-3531`（节标题恰好 2 个、第一个 = 回读 `sections[0].title`、行序列 = 回读；F2 是向导孵化 + 激活，改后仍两节）、`:3590-3599`（F1 的 `NOTICE.md` 只读断言）判据未改，头注 `:54` 仍成立；整包冒烟 exit 0（任务给定）。Vue OSV-27、WinUI OS-27 断言分别见 `verify-vue.mjs:1185-1217`、`Program.cs:11793-11829`。
- 手册同步：`engine/manual/04-workbench.md:35-39` 三组分组与可改边界、`:16-17,49-51,62`；`engine/manual/05-new-project.md:15-17,58`。

### 6) 文案与双语 — 通过

- **ER-04**：D-OS-16 的 9 条服务端短句、D-OS-21 的 40 条 Vue 键、四份模板逐字来自设计；文案直白、说清结果与下一步，无装饰符堆叠与空泛套话；设计 v1.2 §4.3 的口径与本次实读一致。
- **三处字典成对且同值**（本次脚本解析设计表并比对）：
  - 服务端 `zh-CN.js`/`en.js`：D-OS-16 9 行 0 差异；键集相等（`npm test` 102/102 含 `i18n.test.js`）。
  - Vue `zh-CN.mjs`/`en.mjs`：D-OS-21 40 行 0 差异；键集相等各 488 键；en 新键无 CJK；`i18n.test.mjs`（键集/引用完备）在 GUI 101 项内通过。
  - WinUI `Strings/{zh-CN,en-US}/Resources.json`：D-OS-25 40 对机械映射与值 0 差异、与 Vue 对应键值逐字相等；507 键成对；`check-res-keys.mjs` 实跑通过（14 条规则）。
- **`.cs` 中文字面量**：`check-res-keys.mjs` R9 实跑通过（exit 0）；抽查新增/修改处 `ProjectDetailViewModel.cs:219,239,260,289`、`AddProjectPage.xaml.cs:276`、`IncubateWizardViewModel.cs:137,218,222` 等均带 `// i18n-ignore: 诊断日志（不上屏）`，XAML 新控件文案全部走串表键。
- **ER-05**：模板中版权人/仓库地址为占位符（`{{版权人}}`、`<仓库地址>`），BT-OS-23 测试断言不含 profile 专名、真实地址、家目录路径（实跑通过）；本次扫描改动/新增 44 个文件中无真实密钥/令牌/私钥/口令/wrangler 配置（0 命中，IP 命中全是 `127.0.0.1` 回环或设计文档说明）；27 张走查截图二进制中不含本机 git 用户名；本机 git 用户名只出现在根 `README.md` 的既有版权行（HEAD 已存在、本次 diff 仅改 `:31`，未新增）；设计与实施记录均未记录其真实值。

### 7) 文档同步（DR-03） — 通过（两处如实登记的出入见 §5）

设计 `00-decisions.md:1261-1274` 的清单逐项核对：

| 清单项 | 实读结果 |
|--------|----------|
| 根 `README.md:31` 核心特性 | 已补「孵化向导（可生成开源架子）」「开源标记（自动识别 + 手动标注）」「文档树（按项目文档 / 引擎手册 / profile 分组）」；版本/徽章未动（diff 仅 1 行） |
| `engine/gui/README.md` | `:10` 注册表加「开源手动标注」；`:11` docs 加「根目录约定文档单独成节」；`:12` 新增 `lib/opensource.js`；`:22-23` 注册表定位补手动标注；`:36-44` 列表/详情说明加开源标签与三选「开源标注」；`:54-56` API 表 `{root,note?,openSource?}` / `{note?,root?,openSource?}` / 识别端点；`:63` 四端点树分组；`:80-81` 测试例数 101 / 102 |
| `engine/gui-winui/README.md` | 工程结构八处：`:25-26` `EngineApi.cs`、`:27-28` `EngineApi.Project.cs`、`:29-30` `EngineApi.Docs.cs`（树四种形态）、`:31-33` `EngineApi.Stacks.cs`、`:55-57` `ProjectListViewModel`、`:58-59` `ProjectDetailViewModel`（页头四个写操作）、`:69-70` `IncubateWizardViewModel`、`:108-109` `Controls/IncubateWizard`；`:140` `OSRows` 行表；`:149-158` 第八期 OS-01…OS-30 段 |
| `engine/manual/04-workbench.md` | `:16-17` 列表/详情导览加开源标签与「开源标注」；`:35-39` 文档分组改三组并写 README/CONTRIBUTING/RELEASING 只读、CLAUDE.md 可改、空则不出节；`:49-51` 向导开源开关、许可证步与四份文件；`:62` 排障加开源标注一条（四份→三份可读的措辞出入见 §5） |
| `engine/manual/05-new-project.md` | `:15-17` 路线 A 开源选项；`:58` 已有项目文档检查加自动识别与手动标注 |
| `engine/gui/lib/docs.js:4` | 头注已改为「项目文档（根目录）一节 + 引擎手册 + 激活链 profiles」 |
| `engine/gui-winui/Infrastructure/EngineApi.Docs.cs:15-20` | 两处注释已更新为四种形态并引 `lib/docs.js:73-92` |
| `engine/gui-winui/tools/smoke-ui/Program.cs:181-195` | 头注第八期已补；`:54` P3 段头注「树两节与全部文件项 = 回读」未改、仍成立 |
| 清单「不改」项 | `CONTRIBUTING.md`、`RELEASING.md`、`engine/manual/README.md`、`02-concepts.md`、`08-maintenance.md`、历史设计文档、`engine/INDEX.md` 均未在 `git status` 中 |

### 8) 测试与断言 — 通过（附 2 条低级别待确认项，见 §4 W-2/W-3）

- **新增测试确实在跑且有断言**：`opensource.test.js` 37 个 `test(`（BT-OS-01~37 连续无缺号）、180 处 `assert`；本次 `node --test test/opensource.test.js` → `# tests 37 / # pass 37 / # fail 0`；GUI 全量 101/101、CLI 102/102。
- **冒烟 OS 段入表**：`Program.cs:11010-11015` `OSRows` 恰 30 项（OS-01…OS-30）；13 个 `SegOs*` 函数共 233 处断言调用；`--osonly` 开关与预写 settings `Program.cs:273,324-336,496-501,1374`；四个新增数据 Id 在 `LeakDataIds:9172`；整包 `smoke-ui.ps1` exit 0（任务给定），发布态 `smoke.ps1` exit 0（任务给定）。
- **走查脚本**：`verify-vue.mjs` 存在、机制与断言落点逐项核过（§2 第 1 项 D-OS-27 行）；27 个 OSV 行齐全（脚本对账 `OSV-01`~`OSV-27` 各至少一处）；任务给定门禁 exit 0（`11-impl-vue.md:148` 记 141 条 `[ok]`、0 条 `[FAIL]`）；本次未重跑。
- **走查截图**：`engine/design/engine-gui-project-opensource/verify-shots/` 实有 27 张非空 PNG（`OSV-01-list-ready.png` … `OSV-27-docs-tree.png`，每行一张、文件名带行号）；`git check-ignore -v engine/design/engine-gui-project-opensource/verify-shots/OSV-19-license-step.png` → `.gitignore:13:engine/design/*/verify-shots/`，`git status` 不显示该目录。
- **反向验证记录**：后端 `10-impl-backend.md:119-133`（9 种变异，临时改后还原、SHA-256 比对一致，列实际红用例）；Vue `11-impl-vue.md:166-183`（RV-1 + M2~M11，记录实际红行、还原 SHA-256、复绿 141/0）；WinUI `12-impl-winui.md:127-135`（改动前发布目录 `--osonly` 1 过 29 败不崩、串表 R6 红/复绿、手动优先 OS-07 等 6 行红、文档树仅 OS-27 红）；WinUI 整包/`--osonly`/`--p5only` 复绿 `12-impl-winui.md:143-146`。**缺 1 处红行实测**：设计 D-OS-28「文档树新节」要求 OSV-27 红，但记录里没有跑过（详见 §4 W-2）。
- **记录里没做的如实登记**：见 §5（BT-OS-29~33 文件位置、BT-OS-08 Windows 权限、手册四份→三份、Vue 走查先实现后补脚本、OSV-22/23 仅零栈分支、锁屏 3 条真实鼠标断言、M7 偶发超时）。这些均已写入实施记录，不隐去。

## 3. 本次实际执行的命令与结果

| # | 命令 | 结果 |
|---|------|------|
| 1 | `node` 探针：`detectOpenSource` 规则（闭源词/大小写/空白、许可证文件名与次序、子目录/目录/0 字节、`package.json` 各种写法、BOM、`SEE LICENSE IN`、`private`、1 MB 边界 1048576 与 1048577、不存在/文件根/空参数） | `detectOpenSource assertions passed: 70`（全部通过） |
| 2 | `node` 探针：`scaffoldOpenSource` / `scaffoldProject` / `normalizeOpenSourceRequest`（非覆盖+`skipped`、非开源不生成、无 `.gitignore`、单遍替换、E-WIZ-5~8、缺省 MIT、git 名兜底、tagline 截断） | `scaffold assertions passed: 31`（全部通过） |
| 3 | `node` 探针：从 `00-decisions.md` 提取 `LICENSE-MIT`/`LICENSE-APACHE`/`CONTRIBUTING`/`README`/`RELEASING` 与 `scaffoldOpenSource` 产物逐字节比较 + 指纹重算 | MIT 9 行/1075 字节/`aaa72659945b72c5bb3d7af76e7238993203a2571b3d0103243aa0218f5b3544`，第 5/7/9 行 436/126/464 字节及三段 SHA-256 与 D-OS-12 全同；Apache 202 行/11358 字节/`cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30`、无 CR 无 BOM 首行空；四份生成物与设计逐字节相等；`no .gitignore: true`；四文件 `hasCR false BOM false` |
| 4 | `node` 探针：解析设计 D-OS-16/21/25 三张表并与 `engine/cli/lib/lang/{zh-CN,en}.js`、`engine/gui/src/lang/{zh-CN,en}.mjs`、`engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json` 比对 | D-OS-16 9 键 0 差异；D-OS-21 40 键 0 差异；D-OS-25 40 对 0 差异；机械映射 0 差异；Vue 488/488、WinUI 507/507 键集相等；en 新键无 CJK |
| 5 | `node` 探针：WinUI 22 个新 AutomationId、Vue 21 个新 id/类、`LeakDataIds` 四 Id、`OSRows` 与 `SegOs*` 断言计数 | AutomationIds expected 22 missing []；Vue ids expected 21 missing []; LeakDataIds 四项均 true；OSRows 覆盖 OS-01…OS-30；13 个 SegOs 函数断言 6+16+7+13+11+30+48+39+25+5+12+6+5=233 |
| 6 | `cd engine/gui && npm test` | `# tests 101 / # pass 101 / # fail 0`（3.6s） |
| 7 | `cd engine/gui && node --test test/modules.test.js test/settings.test.js` | `# tests 18 / # pass 18 / # fail 0`（v2 测试全绿） |
| 8 | `cd engine/gui && node --test test/opensource.test.js` | `# tests 37 / # pass 37 / # fail 0` |
| 9 | `cd engine/cli && npm test` | `# tests 102 / # pass 102 / # fail 0` |
| 10 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：507 键成对 · 14 条规则通过`（exit 0） |
| 11 | `git status --short` / `git diff --name-only` / `git diff --cached --name-only` / `git log --oneline -1` / `git diff --quiet -- engine/INDEX.md engine/gui/src-tauri` | HEAD=`6a213a2`；暂存 0；受保护路径 diff exit 0；工作区 44 项改动均为本模块或设计记录 |
| 12 | `git check-ignore -v .../verify-shots/OSV-19-license-step.png`；`ls verify-shots` | 命中 `.gitignore:13`；27 张非空 PNG；`git status` 不显示该目录 |
| 13 | `node` 探针：ER-05（读取本机 `git config --get user.name` 仅做比对、不打印；扫描改动文件与 27 张截图的 UTF-8 字节；扫描私钥/云 key/token/wrangler/硬编码口令/IP 模式） | 改动文件中仅根 `README.md` 既有版权行命中（HEAD 已存在，本次未改该行）；截图 0 命中；敏感模式 0 命中（IP 命中 27 处全部 `127.0.0.1` 回环/文档说明） |
| 14 | 通读/抽查：设计 v1.2、两份复核记录、Gate 1 报告、四份实施记录、全部 diff（`engine/gui/lib/*`、`server.js`、Vue 源码与字典、WinUI 13 个源文件+串表+`Program.cs`、手册/README、`.cs` i18n-ignore、`verify-vue.mjs`） | 证据行号见 §2 |
| 15 | 任务给定门禁输出（**本次未重跑**）：`vite build` exit 0；`dotnet build (Release)` exit 0；`verify-vue.mjs` exit 0；`smoke.ps1` exit 0；`smoke-ui.ps1` 整包 exit 0；修复轮数 3 | 与本次复跑项（`gui npm test`、`cli npm test`、`check-res-keys`）一致；构建与冒烟输出另见 `11-impl-vue.md:92-93,148-151`、`12-impl-winui.md:86-89,140-146` |

## 4. 发现与待确认项（WARN）

无 CRITICAL、无 FAIL。以下 3 条为低级别（文档 / 记录 / 断言强度），按用户既定策略列 WARN 等确认：

**W-1（低，设计文档遗留）`00-decisions.md` v1.2 的反向验证「识别函数」一行仍未与实际红行对齐，另有 3 处已在复核记录登记的小出入未回改。**
- 证据：`00-decisions.md:1250` 写「BT-OS-03、05、07 全是反向断言，仍绿」；但 `00-decisions.md:1099` 规定 BT-OS-07 含正向 BOM 断言（带 BOM 的 `package.json` 仍判开源、来源 `package-json`），测试实作在 `opensource.test.js:160-190`，`10-impl-backend.md:125` 也如实记录该行实际会红。`01-design-v1.2-recheck.md:97` 已把此记作 F-1，但 v1.2 文件未再修订（文件 mtime 11:11 早于复核 11:20）。
- 同时 F-2（`00-decisions.md:1289,1432` 把「重新激活」条件钮与想法导入叙述为 v2 新增）、F-3（`:46` `require('../../cli/lib/i18n')` 路径笔误，实为 `../cli/lib/i18n`）、F-4（`:1441` v1.1 更新记录仍是旧行为措辞「所有仓根有 README.md / CLAUDE.md 的项目都会多出第一节」）仍在；均见 `01-design-v1.2-recheck.md:99-103`。
- 影响：仅设计记录文字；实现、测试与实施记录（`10-impl-backend.md:125`、`11-impl-vue.md`、`12-impl-winui.md`）均按实际行为记录，断言按 `00-decisions.md:1099/1251/1257/1258` 正确落地。建议把 `:1250` 改成「BT-OS-03、05 全是反向断言仍绿；BT-OS-07 的 BOM 正向断言红」，顺手修 F-2~F-4，或由你确认接受这 4 处已知低级别文档出入后进入交付。

**W-2（低，反向验证记录覆盖不全/一句表述失实）设计 D-OS-28「文档树新节」要求 OSV-27 也红，但没有任何记录跑过 OSV-27 的红行。**
- 证据：`00-decisions.md:1258` 预期「BT-OS-29、31、34 与 OSV-27、OS-27 红」；`10-impl-backend.md:133` 只记录 BT-OS-29/31/34（跑 `node --test`）；`12-impl-winui.md:134` 记录只有 OS-27 红；`11-impl-vue.md:163,187-188` 说明后端文件变异未在 Vue 走查上重跑、OSV-27 在 RV-1「前端未改」态是绿。但 `12-impl-winui.md:134` 又写「OSV-27 由 Vue 记录覆盖」，与 Vue 记录实际内容不符。
- 影响：无功能缺陷（OSV-27 断言直接读取 `sections[0].title` 与四个根文档，`verify-vue.mjs:1185-1217`；同源断言 OS-27 已在 WinUI 侧证明会红）。建议二选一：在还原 `lib/docs.js` 旧行为（配 `npm run build` + 跑 `verify-vue.mjs`，再恢复复绿）补记一条 OSV-27 实际红行；或把 `12-impl-winui.md:134` 的「OSV-27 由 Vue 记录覆盖」改成「OSV-27 的红行未在 Vue 走查复跑，已由 Vue 记录 §5 如实登记」。

**W-3（低，单条测试断言强度）BT-OS-30 没有直接断言「仓根无名单内文件时不出空节」。**
- 证据：设计 `00-decisions.md:1122` 要求「仓根没有名单内的文件 → 不出这一节」；`opensource.test.js:690-694` 只检查 `tree2.sections.every((s) => !s.files.includes('CLAUDE.md'))`，若实现回归为产出一个 `files: []` 的「项目文档（根目录）」空节，这条断言仍会通过。实现 `docs.js:81-85` 已正确用 `rootFiles.length` 守卫（BT-OS-30 其余子断言与 GUI 全量测试均通过）。
- 建议：给 BT-OS-30 补一条显式断言（如 `sections` 中不存在 `files` 为空的项目文档节，或直接断言目录 2 的节标题列表不含 `项目文档（根目录）`）；属测试加固，不改产品代码。

## 5. 已如实登记的限制、偏离与未执行项（不单独阻断，记录在案）

1. **测试文件位置偏离设计 D-OS-26**：设计写 BT-OS-29~33 放进既有 `docs.test.js`（`00-decisions.md:1089`），实际 37 条全在新增 `engine/gui/test/opensource.test.js`（`10-impl-backend.md:137` 说明本轮任务要求新文件、既有测试尽量不改）；`docs.test.js` 未改且仍全过。可接受。
2. **BT-OS-08 Windows 无权限分支未实测**：`10-impl-backend.md:138` 如实登记；测试 `opensource.test.js:192-210` 覆盖根不存在、根是文件与 POSIX `chmod 000` 分支，Windows 上无不可读目录构造；实现 `opensource.js:57-83` 整体 `try/catch` 兜底。
3. **手册 04 措辞偏离 D-OS-29 字面**：设计写「点明这四份在详情页『文档』里能直接读」，实际 `04-workbench.md:51` 写成三份 Markdown 可直接读、`LICENSE` 不进树（`13-impl-docs.md:46-48` 说明与 D-OS-11「`LICENSE` 不是 `.md` 不进树」、D-OS-31 封闭四名单及 `docs.js:122-126` `readDoc` 只认 `.md` 一致）；按「不写没实现的」处理，可接受。
4. **Vue 走查先实现后写脚本**：设计 D-OS-28 要求脚本先于 Vue 实现；实际以 RV-1 用 `HEAD` 六文件恢复模拟「前端未改态」跑红（`11-impl-vue.md:188`；M2~M11 变异记录 `:166-183`），再还原复绿 141/0；如实登记。
5. **OSV-22/23 分支覆盖**：走查用零栈夹具，只触发 `gui.wiz.created` + `skeletonOnly`（带/不带 `createdOs`），`createdRefused` 与 `andActivated` 分支未触发（`11-impl-vue.md:189`）；属既有向导实现。
6. **锁屏下 3 条既有真实鼠标冒烟断言未执行**：整包 `smoke-ui.ps1` exit 0（任务给定）但输出 2 处 `[info] 不覆盖`（下拉「接入已有项目」真点击、F-RC/F-RC-P，共 3 条既有断言），因桌面为 Windows 锁屏（`12-impl-winui.md:153`；`Program.cs:244-265,640-645,797-801` 的 `DesktopIsLocked` 守卫只在锁屏时跳过，解屏仍走原判据）。属本模块外的既有断言，登记为需解屏/真机复验项。
7. **M7 反向变异一次偶发超时**：`11-impl-vue.md:191` 记录 OSV-23 一次等待超时，独立复跑只红目标 OSV-22，后续 3 次连续全绿未复现，登记为测试机瞬时抖动。
8. **真机视觉/悬停提示**：UIA 不暴露 `ToolTipService`，悬停文案（`gui.list.osTip*` / `PageList.OsTip*`）与明暗外观归真机清单（`12-impl-winui.md:154-156`）。

## 6. 挑不出毛病的部分核对了什么（汇总）

1. **31 条决策逐条定位**：§2 第 1 项表内每行至少 1 处代码/测试/文档落点，均实读命中；实施记录引用与源码核对一致。
2. **契约三端一致**：总览对象、登记表布尔、识别端点、向导四字段、`gitUserName`、错误短句与 HTML/XAML 自动化钩子全部同名同值；三套字典与设计表逐行 0 差异。
3. **识别与生成规则边界**：70 + 31 条 node 探针实跑全过，覆盖闭源词 6×大小写/空白、文件名大小写与次序、只看根目录、0 字节、1 MB 精确边界、BOM、`SEE LICENSE IN` 大小写、`private` 不参与、`openSource:false` 忽略后三字段、不覆盖、不生成 `.gitignore`、单遍替换。
4. **许可证与模板**：两份 `LICENSE` 与 `CONTRIBUTING.md`/`README.md`（MIT/Apache 两版）/`RELEASING.md` 从设计提取后与生成物逐字节相等；指纹表复算一致；生成物无 CR、无 BOM、LF。
5. **文档树**：D-OS-31 六条决策全部落地；新增 6 条测试通过；既有 `docs.test.js` 与冒烟 P3-02/P3-04 判据未改且任务门禁整包通过；两份手册与 README 同步。
6. **范围与脏工作区纪律**：无提交、无暂存、`engine/INDEX.md` / `engine/gui/src-tauri` / v2 专属文件 / `package*.json` / `.gitignore` 均未动；v2 单测 18/18 与 GUI 101/101 全绿；截图 27 张被 `.gitignore:13` 忽略。
7. **文案与敏感信息**：ER-04 文案逐字取自设计；R9 中文字面量扫描通过；ER-05 无真实凭据、无本机 git 用户名进入新增内容或截图。
8. **验证脚本与记录**：`verify-vue.mjs` 九条硬要求逐条核过（内建模块、三级定位、隔离实例/端口、settings 预写、无头 Edge + CDP、按 URL 选目标、夹具经向导接口、期望取字典/回读、隐私输出、按 PID 收尾、27 张截图自检）；反向验证后端 9 组、Vue 11 组、WinUI 4 组均有「埋坏→红→改回→复绿」或如实登记。
