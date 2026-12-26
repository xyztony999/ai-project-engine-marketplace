# Gate 1 复核记录 — engine-stack-market（v1.1 设计修订）

> 📎 **参考示例（demo）——全文级声明**：本复核记录中出现的仓库名/所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）、测试栈名（`demo-stack`、`p5-smoke-*` 等）、版本号（`0.1.0`、`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是公开常量、中性示例或占位说明，只用于指称设计里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-stack-market（独立技术栈仓库 · 技术栈广场 · 本地用户栈库；目标版本 v1.2612.3） |
| 复核对象 | `engine/design/engine-stack-market/00-decisions.md` v1.1（2026-12-25，987 行） |
| 对照报告 | `engine/design/engine-stack-market/01-gate1-report.md`（v1.0 检查，W-1~W-13、I-1~I-6） |
| 复核时间 | 2026-12-25 |
| 执行者 | Gate 1 复核员（只读核对；除本复核记录外未改任何文件） |
| 判定 | **FAIL**（大部分 W/I 已解决，但仍有 3 处会让实现做错/自相矛盾的硬问题：W-2 夹具 `requires_env` 与 K-2/K-3 断言冲突、`Activate.OriginLibrary` 无绑定落点、E-STK-1/E-STK-6 对 `stack scaffold` 自相矛盾；另有 5 项遗漏/边界问题，见 §4） |

## 0. 结论先行

v1.1 的修订面很广，绝大多数 Gate 1 发现都真正读代码后补上了：W-1 工作流 RESOLVER、W-4 `.gitkeep`/体量、W-5 扩展名、W-6 空库 E-WIZ-4、W-7 四键落点与 `RemoveBlockedMsg`、W-12 正则与 JSON 错误出口、W-13 计数口径、W-10 文档清单与 website 事实都已对上真实代码/行号；D-SM-15 的 65 行表、17 个占位符键、63 条白名单追加、584 键数经本次脚本复核一致；`check-res-keys.mjs` 基线 530 键通过。**但下列问题仍未解决或由本次修订新引入，会把实现者引向错误实现或与现有冒烟/串表规则冲突**：

- **F-1（阻断）** D-SM-17.4 `SeedHomeStacks()` 规定 `node-nestjs-mongo` 夹具 `requires_env 空`，与现有 L/K 段断言直接冲突：K-2/K-3 依赖该栈 `requires_env: [BACKEND_ROOT]` 使 C-08 为告警（含 `E-07`）并出现修复表单。
- **F-2（阻断）** 新枚举 `origin:'library'` + 新串键 `Activate.OriginLibrary` 没有落到任何代码改动点：`ActivateSection.xaml.cs:178` 仍是 `engine ? OriginEngine : OriginLocal`；若照 D-SM-14 只加缺栈行，R8 判 `Activate.OriginLibrary` 死键；若改了 UI，冒烟驱动 `Program.cs:3100 Muted()` 未列入改写清单，L-1 必红。
- **F-3（阻断）** E-STK-1 与 E-STK-6 对 `stack scaffold` 同名冲突的归属自相矛盾（D-SM-10.3/§2.3 说 E-STK-6 含 scaffold，D-SM-17.2 又断言 `stack scaffold` 产出 E-STK-1/`srv.stackScaffold.nameTaken`），且 `cli.stack.scaffoldNameTaken` 的引用点未落定。
- **F-4（阻断）** 项目孵化向导的 `AddWiz.BundledStack`（`{n1} · 引擎随发` / `engine-bundled`）仍对**每个**目录栈行显示「引擎随发」，设计全文未提改该键/该控件/对应的 P5-D7 断言；去内置后这是用户可见的错误文案。
- **F-5 ~ F-8（需修，不单独阻断）** catalog `origin` 与 §2.1 同名两值域、W-2 旧段依赖映射/空态测试细节不实、W-11 崩溃恢复仍有第二个窗口、API 状态码列表把 E-STK-7/10 写进 400 与 404 自相矛盾。

## 1. 本次复核实跑与未跑

**实跑（只读；除写入本记录外未改仓库）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → 输出 `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`，`EXIT=0`。
- `git status --short` → ` M engine/INDEX.md`、`?? engine/design/engine-stack-market/`。
- `git ls-files profiles | wc -l` → `97`；`git ls-files -z profiles | xargs -0 wc -c` → `444230 total`；`git ls-files profiles/vue3-engine/skills/frontend-specs/.gitkeep` 有输出（已跟踪，0 字节）；`find profiles -type f | wc -l` → `101`（多出的 4 个为 gitignored `.mimosa/` 下的 JSON）；按栈统计：`android-java 8 文件 103625`、`go-vue3 13 文件 57778`、`vue3-engine 11 文件 86780`。
- `git check-ignore -v website/content/stacks.md` → `website/.gitignore:9:content/stacks.md`；`git ls-files website/content/stacks.md | wc -l` → `0`。
- 只读 Node 脚本解析本文 D-SM-15 表格（第 537-601 行）并与冻结快照 `vue-lang-baseline/zh-CN.mjs` 比对 → 65 行（新 61 / 改 4）、无重复键、17 条占位符键 zh/en 集合一致且序号连续、仅 `PageStacks.MarketRefresh`（zh「刷新」）命中快照且 en 同为 `Refresh`、不在快照 64 条、需追加白名单 63 条（`StackWiz.PathPreview` 原已在白名单）、R4/R14 0 命中、预期键数 `530-7+61=584`、7 个删除键当前都存在。
- 只读阅读与 `grep -n`/`sed -n`/`nl -ba` 对照：`engine/workflows/pipeline-generic.dwf.ts`、`engine/05-workflow-adapter.md`、`engine/cli/lib/{core,stack,pack}.js`、`engine/cli/bin/engine-cli.js`、`engine/gui/{server.js,lib/stack-scaffold.js,lib/registry.js,lib/docs.js}`、`engine/gui-winui/Views/Sections/ActivateSection.xaml.cs`、`Views/StacksPage.xaml.cs`、`Views/StackDetailPage.xaml.cs`、`Views/Controls/IncubateWizard.xaml.cs`、`Infrastructure/EngineApi.Stacks.cs`、`tools/smoke-ui/Program.cs` 相关段、`tools/smoke-ui.ps1`、`tools/smoke.ps1`、`Strings/{zh-CN,en-US}/Resources.json`、`engine/cli/lib/lang/{zh-CN,en}.js`、`engine/cli/test/{cli,stack,i18n}.test.js`、`engine/gui/test/{improvements,gui,opensource}.test.js`、文档/CI 行号（详见各条证据）。
- 本记录未运行 `node --test`、`pnpm test`、`dotnet build`、`smoke.ps1`/`smoke-ui.ps1`、栈仓脚本或任何网络访问；这些仍属第二段验证，本复核不伪造结果。

## 2. W-1 ~ W-13 逐条复核

| 编号 | 结果 | 证据与说明 |
|------|------|------------|
| W-1 | **已解决** | 设计把 `engine/workflows/pipeline-generic.dwf.ts` 的 RESOLVER 落到具体行（设计 `:81,134,303,396,640,826,855`）：`:151` 字符串内已 `require` core（源码 `pipeline-generic.dwf.ts:151` 确有 `core.readManifests(repo)`），改调 `core.resolveStackFile(repo, name, rel)` 的签名与 D-SM-6 新导出 `:292` 一致；`:35` 注释、`:165` 调用行与 `engine/05-workflow-adapter.md:84` 实读吻合；D-SM-17.2 `:681` 新增 `workflow-templates.test.js`（或新测试）的本地库解析用例，并覆盖 legacy 回退；`workflow-templates.test.js` 现有 137 行只测 DSH 三模板，设计描述属实。D-SM-10.5/16 文档面也同步。 |
| W-2 | **未解决（F-1/F-4/F-5 及 F-2 的 L 段部分）** | 可执行性骨架成立：`Main` 在 `smoke-ui/Program.cs:305-398` 先处理参数/夹具再 `StartShell()`（`:1496-1516` 把 `USERPROFILE/HOME` 指向 `_home`），`SeedHomeStacks()` 插在第一次 `StartShell()` 前可行；P5 路径改写也逐处列了 `:6133-6136,6893,7219-7220,7239`，反向验证拆成 `①a`/`①b` 并新增 `⑨`（设计 `:691-701`）。但：① 夹具 `node-nestjs-mongo` 写 `requires_env 空` 与 K-2/K-3 冲突（F-1）；② 旧段依赖表把 S 段错写成 `node-nestjs-mongo`（F-5）；③ 未覆盖 `AddWiz.BundledStack`/P5-D7 与 `Muted()`/L 段（F-2/F-4）；④ P5-G4 空态「换空库 home/清空库 + 刷新」未交代如何保住 P6/PM 复用的三夹具栈（F-5）；⑤ `p5-smoke-std` 只列了三个文件，未写明 `SKILL.md` 需含指向 `backend-01-architecture.md` 的相对链接才能过 P5-C13（`Program.cs:7217-7235`；默认模板 `stack-scaffold.js:75-93` 无该链接）。 |
| W-3 | **已解决（附注）** | `engine/cli/test/cli.test.js:50-60` 实读确为 `.claude/`-only 仓断言 `profiles.some(p => p.origin === 'engine')`；设计 `:43,133,330,678,681` 把 `:33-36` 与 `:50-60` 都列入改写并规定先播种本地库断言 `origin==='library'`；`registry.js:10-11` 在 require 时 `os.homedir()` 求值属实，新增 `engine/cli/test/isolate-home.js` 早于 `bin`/`stack`/`helper` require，并规定 `stack.js` 延迟 require registry，方向正确。附注：D-SM-17.2 括号里只点名 `cli.test.js` 中调用 stack 的用例，但 `cli.test.js` 的 `core.listProfiles` 用例及 `combo/use/check/doctor` 测试也会经 `readManifests` 读本地库，实现时建议全部加 `isolate-home`（或在 `isolate-home.js` 同时设 `APE_STACKS_DIR`）。 |
| W-4 | **已解决** | 本次实测 `git ls-files profiles`=97、字节和 444,230、唯一被跟踪隐藏文件 `profiles/vue3-engine/skills/frontend-specs/.gitkeep`（0 字节）、`.mimosa/` 仅存在于本机 ignored 目录；设计 `:135,148,246,255,269,273,702,881,950` 统一为「只取 Git 跟踪文件、排除 `.mimosa/`、删 `.gitkeep` → 96 文件 444,230 字节」，D-SM-5 不再要求「保留 .gitkeep 原始字节」，冲突消除。 |
| W-5 | **已解决** | 全文 `grep` 仅有「不收 `.yml/.txt`」与测试矩阵的 `.txt/.yml` 负例（`:255,414,684`），D-SM-4③/8.3/11.5/12.4/13.2 统一 `.md/.yaml/.json`；`server.js:451` 实读正则确为 `\.(md\|yaml\|json)$`。 |
| W-6 | **已解决** | `server.js:537` 实读确为 `if (catalog.length) {`（`:528-543`）；设计 `:409,424,790,831,967` 明确去掉该条件，空库走新键 `srv.wizard.stackCheckNoStacks`（`{n1}`=未知栈名），非空沿用 `srv.wizard.stackCheckFailed` 并说明 `{n2}` 不会为空串；D-SM-17.3 `:684` 补空库/非空库两条断言。 |
| W-7 | **原 4 项已解决；新增键落点仍缺（F-2）** | `StackDetail.RemoveBlockedMsg` 在 D-SM-9.5 `:373` 与 D-SM-13.4 `:506` 都统一为 `S("StackDetail.RemoveBlockedMsg", name, projects.Count)`；`result.error` 只留 CLI/API/日志；`PageStacks.UpdateAvailableChip` 已从表与正文删除（仅 `:609` 解释）；`StackMarket.WindowTitle` 绑 `StackMarketDetailPage.WindowTitle`（`:492,609`）；`StackMarket.InstalledNote` 绑 `StackMarketDetailInstalledNote`、`StackMarket.LoadFailed` 绑失败态主文案（`:492,609`）；脚本复核 65 行表/584 键/63 白名单正确。**但**本次为 W-9 新增的 `Activate.OriginLibrary`（`:576`）没有对应代码绑定点（见 F-2），违反 `:609` 自己的「每个新键至少一个代码引用点」自检。 |
| W-8 | **原两项已解决；新引入 E-STK 归属矛盾（F-3）** | `§3.1 :781`、D-SM-11.4 `:413` 与短句表 `:443` 统一为 `srv.stacks.notInstalled`，全文已无 `srv.market.notInstalled` 的使用（仅 `:969` 回应句提到已删）；`srv.stackScaffold.nameTaken` 已入表 `:423`；`stack-scaffold.js:2` 本来就有 `const { t } = require('../../cli/lib/i18n')`，`:117` 确为硬编码中文 `E-STK-1 已存在：${dir}`；`StackWizardViewModel.cs:80` 旧注释行号属实；D-SM-11.2 `:408`、D-SM-13.5 `:508`、D-SM-17.2 `:682` 都已改。**但** E-STK-1 与 E-STK-6 对 `stack scaffold` 的冲突见 F-3。 |
| W-9 | **部分解决（F-2/F-6）** | §2.1 `:719-736` 新增 `location`（project/library/legacy）、`source`（official/community/local/legacy）、`origin`（project/library/engine，legacy 投影）、`minEngineVerdict` 三值与 `compatible` 映射（unknown→true+warn）、update `status` 含 `mixed`；D-SM-10.1 `:385` 改为同一套 `location/source` 并删 `kind`/`bundled`；D-SM-17 测试清单同步。**但** `/api/engine/catalog` 仍用同名字段 `origin:'library'|'legacy'`（`:409,789`），与 §2.1 的 `origin: project|library|engine` 两套值域（F-6）；且 `origin:'library'` 在 WinUI 激活区/冒烟 L 段没有落点（F-2）。 |
| W-10 | **已解决** | `website/content/stacks.md` 事实已改正（`:121,132,652,910`），本次实测 `git check-ignore` 命中 `website/.gitignore:9`、`git ls-files` 为 0；Q13 `:910` 写明 `website/data/stacks.json` 由 `website/scripts/update-stacks-data.mjs` 手工从 index 生成、构建期不联网、`deploy-website.yml:19` 改触发路径；D-SM-16 表 `:628-653` 补齐 Gate 1 列出的 `engine/README.md:7`、`manual/02-concepts.md:21`、`05-workflow-adapter.md:84`、`manual/03-commands.md:22`、`07-profile-command-spec.md:40,66`、`.claude/commands/{profile:42,validate:22,feature:15}`、`engine/cli/README.md:34,36`、`engine/gui/README.md:43-56`（逐处实读行号与内容对得上）；D-SM-2.3 `:174` 补 DR-02 的 License + validate CI 徽章与 `MAINTAINERS`（`engine-rules.md:65` 实读 DR-02 确要求 README 顶部开源 badge）。**注意**：用户可见串 `AddWiz.BundledStack` 不在文档清单内，见 F-4。 |
| W-11 | **部分解决（F-7）** | ② D-SM-10.2 `:393` 明确 `list/search/install/update/remove/scaffold` 不调 `core.validateRoot`、任意 cwd 可用、`--root` 仅可选项目上下文、`adopt` 才要求合法根；实读 `stack.js:98,129,151,190` 目前确有 4 处 `validateRoot`；③ D-SM-8.6 `:343` 与 §3.1 `:781` 已补 legacy 更新 400 `srv.stacks.legacyReadOnly` / CLI E-STK-4 `cli.stack.legacyReadOnly`。① 原窗口（旧目录已 rename 走、暂存未换入即被杀）已按「取锁后先恢复 `.staging/old-*` 再清 >1h」补齐（`:341`），D-SM-17.2 `:680` 加了崩溃恢复测试；**但**「目标目录已存在 + old-* 备份存在」的情况被一律当上次成功备份清理，存在第二个崩溃窗口（F-7）。 |
| W-12 | **已解决** | `engine-cli.js:262` 实读确为 `if (/^E-STK-\d$/.test(e.code \|\| ''))`；D-SM-10.3 `:394`、§3.4 `:828`、§2.3 注 `:768` 都写明改 `/^E-STK-\d+$/`，按 `E-STK-11/12/13/14→2`、其余→3 决定退出码，且 `--json` 下所有错误走 stdout `{ok:false,error:{code,message}}`、refused 走 `{status:'refused',...}` 退出 2；与 `:250-279` 现行分发结构对得上。 |
| W-13 | **已解决** | 全文无「纯 ASCII」残留（`grep` 无命中）；D-SM-15 `:533` 改为「无 CJK/全角标点（em dash/省略号/箭头沿用既有 en 惯例）」，引用 `check-res-keys.mjs:94-95` 实读正则是 `CJK=/[\u4e00-\u9fff]/`、`FULLWIDTH=/[\u3000-\u303f\uff01-\uff60]/`；计数全文统一为 61 新（60 原生独有 + 1 条 `MarketRefresh` 走 R6）+ 4 改 = 65 行、64 条不在快照、白名单追加 63、584 键（`:533,605,608,611,669,703,835-836,847,947-948,974` 等）；本次脚本实核一致。 |

## 3. I-1 ~ I-6 逐条复核

| 编号 | 结果 | 证据 |
|------|------|------|
| I-1 | 已解决 | 抽查修正后的行号：`engine-cli.js:19`（`--version`）、`:250-279`（stack 分发）、`ConfirmDialog.xaml:46`（见设计 `:353`）、`build-winui.yml:102-107`（实读 `:102` 起是 mustExist 遍历与目录检查）、`registry.js:10-11`、`stack.js:14`（EXCLUDE_DIRS 见设计 `:79`）、`docs.js:122-137/140-160`、`i18n.test.js:20-29`、`smoke-ui/Program.cs:6102-6118/6606-6625`；`engine/gui/README.md:43-56` 实读端点表确无 `/api/stacks*` 与 `/api/engine/catalog` 行，设计 `:649` 已补。 |
| I-2 | 已解决 | 实测 97/444,230 字节、删 `.gitkeep` 后 96 文件同字节；`android-java` 8 文件 103,625 字节、`go-vue3` 13 文件 57,778 字节、`vue3-engine` 11 文件 86,780 字节与设计 `:976` 一致；`647K` 仅作为磁盘占用表述保留。 |
| I-3 | 已解决 | 设计 `:415` D-SM-11.6 与 `:879` 边界写明 `docs.js:94-103` 只收项目仓 `profiles/<name>`，本地库栈在项目文档树为空属预期收缩、栈文件去技术栈页看；`docs.js:94-103` 实读一致。 |
| I-4 | 已解决（F-8 小瑕） | §2.3 `:758` E-STK-7 行已无问句并给退出码/状态码；`--stack-version` 不存在改 E-STK-10 + `cli.stack.versionNotFound`（`:127,343,387,465,909`）；legacy 更新 400 已写（`:343,781`）；广场文件预览已补按 index `size/sha256` 校验及 `srv.market.filePreviewFailed`/`srv.market.badPayload`（`:414,785`）。剩余 D-SM-11.4 状态码列表小矛盾见 F-8。 |
| I-5 | 已解决 | `engine/cli/README.md:34`（sync 源缺失）与 `:36`（stack 整行七动词/本地库/独立仓/E-STK-4~15/无 ownership）实读正是这两行，设计 `:648,979` 改为确定项。 |
| I-6 | 已解决 | 设计 `:653,980` 与 §7.1 `G1-10` 明确历史归档不改、`engine/INDEX.md` 由主会话维护；本次 `git status` 也仍只有 `M engine/INDEX.md` 与设计目录。 |

## 4. 仍未解决或新引入的问题

### F-1（阻断，属 W-2）`SeedHomeStacks()` 的 `node-nestjs-mongo` 夹具 `requires_env 空` 会让 K-2/K-3 必红

- 设计 `00-decisions.md:688` 规定夹具：`node-nestjs-mongo`（layers `[backend]`，**requires_env 空**，rules/backend-rules.md + skills/stack-specs/SKILL.md 最小资产，C-01/C-02/C-07 通过、激活/doctor PASS）。
- 但现有冒烟 K 段明确以该栈的 `requires_env: [BACKEND_ROOT]` 未配置为前提：`engine/gui-winui/tools/smoke-ui/Program.cs:2714` 注释「夹具 F2：已激活 node-nestjs-mongo、BACKEND_ROOT 未配置 → check 的 C-08 为告警」；`:2741-2749` 的 K-2 断言 `c08.status !== 'pass'`、`c08.detail` 含 `E-07`、`EnvKeys(detail).Count > 0`；`:3055-3066,3080-3082` 的 K-3 依赖 `OpsReportFixRows` 与 `OpsReportFixBox`，填 `_f2Root` 后断言 C-08 变 `pass`。
- 代码事实：`engine/cli/lib/core.js:884-898` 的 C-08 遍历 `manifest.stack.requires_env`；空数组 → `missing.length===0` → `status='pass'`、`detail=allSet`、无 `E-07`、无修复行。`doctor` 不看 `requires_env`，因此夹具保留 `[BACKEND_ROOT]` 不会破坏设计要求的「doctor PASS」。
- 建议：把 D-SM-17.4 `:688` 的 `node-nestjs-mongo` 夹具改为 `requires_env: [BACKEND_ROOT]`（并说明 K 段依赖它），不要按现状播种空数组。

### F-2（阻断，属 W-7/W-9 新枚举）`Activate.OriginLibrary` 没有代码落点，且 L-1 冒烟驱动未纳入改写面

- 设计新增 `origin:'library'`（`:295,410,726`）并新增 WinUI 串键 `Activate.OriginLibrary`（`:576`）；§2.1 `:726` 甚至写「UI 文案 `Activate.OriginLocal`/`OriginLibrary`/`OriginEngine`（`core.js:586`、`ActivateSection.xaml.cs:178-181`）」，但 `ActivateSection.xaml.cs:178` 的真实代码是 `item.Origin == "engine" ? S("Activate.OriginEngine") : S("Activate.OriginLocal")`，对 `library` 会显示「本仓」；D-SM-14 激活区 `:521` 只安排新增 `ActivateMissingRow`，没有要求改 `MutedPart`/origin 映射，D-SM-13 也没有。
- 后果二选一都出问题：① 若按设计不明确改 `MutedPart`，`Activate.OriginLibrary` 无任何代码引用 → `check-res-keys.mjs` 的 R8 零死键失败（与设计 `:609` 的自检「每个新键至少一个代码引用点」矛盾）；② 若改了 `MutedPart` 让 `library→Activate.OriginLibrary`，冒烟驱动 `engine/gui-winui/tools/smoke-ui/Program.cs:3099-3101` 的 `Muted()` 仍按 `origin == "engine" ? OriginEngine : OriginLocal` 算期望，而 L-1（`:2960-3000`，会列出播种后的本地库栈）会因文字不符而红；设计 D-SM-17.4 的改写清单没有 `:3100` 也没有 L 段。
- 建议：在 D-SM-14（激活区）或 D-SM-13 增写「`ActivateSection.MutedPart` 按 `origin` 映射：`project→OriginLocal`、`library→OriginLibrary`、`engine→OriginEngine`」；D-SM-17.4 把 `Program.cs:3099-3101` 与 L-1 期望计算列入改写；相应 `Activate.OriginLibrary` 的引用点就成立。

### F-3（阻断，属 W-8/W-12）`stack scaffold` 同名冲突：E-STK-1 与 E-STK-6 自相矛盾，`cli.stack.scaffoldNameTaken` 去处不明

- D-SM-10.3 `:394` 写「E-STK-1/2/3（骨架校验，GUI/CLI 共用；E-STK-1 改走 `t('srv.stackScaffold.nameTaken')`）」，同段又写「E-STK-6（本地栈库同名冲突：install 遇本地栈、scaffold/adopt 重名）」；§2.3 `:752` E-STK-1 为「本地栈库已有同名栈」，`:757` E-STK-6 同为「本地栈库同名冲突（install 遇 local / scaffold / adopt）」——同一场景由两个错误码覆盖。
- D-SM-17.2 `:682` 又断言 CLI 「`stack scaffold` E-STK-1 经 `t('srv.stackScaffold.nameTaken')` 产出且 `--lang en` 下为英文」；而 D-SM-11 表 `:446` 仍保留并改写 `cli.stack.scaffoldNameTaken`（文本不含 「E-STK-1」前缀，按现状是 `stack.js:135` 在调 `scaffoldStack` 前抛 E-STK-6 用），若 CLI scaffold 走 scaffoldStack 的 E-STK-1/`srv.*` 键，这个改键将没有明确引用点；若 CLI scaffold 仍先查库抛 E-STK-6/`cli.stack.scaffoldNameTaken`，则 `:682` 的 E-STK-1 测试必失败。
- 建议：定死一张「GUI 新建 / CLI scaffold / adopt / install」×（目标已存在/本地库同名/非 techstack）的错误码与键名表，例如：GUI `POST /api/stacks` 与 CLI `stack scaffold` 都从 `scaffoldStack` 抛 E-STK-1 + `srv.stackScaffold.nameTaken`；E-STK-6 只留给 `install` 遇本地栈和 `adopt` 同名（对应 `cli.stack.scaffoldNameTaken` 改名或明确用于 adopt）；同步删除另一处重复定义，并更新 `§2.3 :752/:757`、D-SM-10.3、D-SM-17.2。

### F-4（阻断，属 W-2/W-9 新界面文案）`AddWiz.BundledStack` 仍把所有目录栈标成「引擎随发」，设计与 P5-D7 都没有处理

- `engine/gui-winui/Views/Controls/IncubateWizard.xaml.cs:21,30` 的 `CatalogRowVm`：`Bundled = S("AddWiz.BundledStack", s.Title ?? "")`，对 `/api/engine/catalog` 返回的每一行无条件渲染「{title} · 引擎随发」；`Strings/zh-CN/Resources.json:416` 为 `"{n1} · 引擎随发"`、`Strings/en-US/Resources.json:416` 为 `"{n1} · engine-bundled"`。
- 去内置后 `/api/engine/catalog` 改为从本地栈库/legacy 取（设计 `:409,789`），代码里不再有「引擎随发」栈；项目孵化向导第 2 步把所有本地已装栈显示成「引擎随发」是用户可见的事实错误（英文「engine-bundled」同样错）。
- 设计全文 `grep -n 'BundledStack\|IncubateWizard\|CatalogRowVm'` = 0 命中；D-SM-15 65 行表没有改/删该键；D-SM-16 `engine/gui-winui/README.md` 行也没提；D-SM-17.4 没提 P5-D7。现有冒烟 `Program.cs:7373-7381` 的 P5-D7 反而逐字断言每行含 `AddWiz.BundledStack`（「引擎随发」串逐字），若只改 UI 不改驱动会使 P5-D7 红，若都不改则产品文案错。
- 同类残留：`cli.list.legend`（`engine/cli/lib/lang/zh-CN.js:42` / `en.js:42`：「# = 引擎随发栈[origin:engine]」，`engine-cli.js:72-75` 只按 `origin==='engine'` 打 `#`）与 `cli.check.c07.assetMissing`（`zh-CN.js:203` / `en.js:203`：「项目仓与引擎随发资产均未找到」）未进 D-SM-11 的改写键表；而 D-SM-16 `:639` 已把 manual 03 的 list 图例改成 `#`=legacy/`+`=本地栈库，CLI 实际输出会与文档不一致。
- 建议：在 D-SM-12/13/15 增补 `AddWiz.BundledStack` 改值（如「本地栈」/「本地栈库」或按 `origin` 显示）或新键，修改 `CatalogRowVm` 使用 `origin/source`，把 P5-D7 列入 D-SM-17.4 改写并重算白名单/键数；同时把 `cli.list.legend` 与 `cli.check.c07.assetMissing` 纳入 D-SM-11 键表并明确 `/profile list` 对 `library` 的标记。

### F-5（需修，属 W-2）D-SM-17.4 旧段依赖映射与 P5 空态/夹具细节不实

- 行号/段落归属错误：D-SM-17.4 `:688` 写「F2/K/S 用 `node-nestjs-mongo`（`:2377,2461,2481`）」；实读 `Program.cs:2377`（CreateF2）、`:2461`/`:2481`（I-8）都是 F2/I-8 的 `node-nestjs-mongo`，而 S 段 `:4651-4654` 四项目孵化与 `:5167` 仅栈激活用的是 `vue3-engine`（设计 §0.2 `:131` 与 §0.4 `:113` 自己列对了 `:4651-4654,5167`）。三枚夹具都播种所以不立刻坏，但「逐段依赖行清单」不准确，应改为 F2/I-8/K 用 `node-nestjs-mongo`、S 用 `vue3-engine`、P6 用 `vue3-engine`、PM 用 `node-nestjs-mongo`。
- P5-G4 空态：设计 `:689` 写「临时换一个空库 home/清空库 + 刷新（不能删掉 F2 等旧段夹具）」，但 P5 之后的 P6（`Program.cs:8773,9054`）与 PM（`:10229`）仍复用隔离 home 的三枚夹具；直接清空库会把它们删掉，而 `StartShell` 的 `USERPROFILE/HOME` 在子进程启动时固定（`:1510-1516`），进程内无法靠「换空库 home」即时生效。需写明具体做法（例如把 `<isoHome>\.ai-project-engine\stacks` 改名备份→建空目录→刷新断言→还原并刷新；或重启壳时另设 `APE_STACKS_DIR`），否则实现者容易写出必坏后续段的 P5-G4。
- `p5-smoke-std` 内容：设计 `:689` 只说额外写三个文件供 C 段用；P5-C7/C13（`Program.cs:6893,7217-7235`）要求 `rules/backend-rules.md`、`skills/stack-specs/SKILL.md` 有可渲染的一级标题，且 `SKILL.md` 正文含指向 `backend-01-architecture.md` 的相对链接并点得中；默认 `stack-scaffold.js:75-93` 的 `skillTemplate()` 没有该链接、只有「待补充」章节。应把「SKILL.md 含 `[backend-01-architecture.md](backend-01-architecture.md)` 链接 + 各文件一级标题」写进夹具规格。

### F-6（需修，属 W-9）`origin` 在 `/api/engine/catalog` 与 `/api/projects/:id/profiles` 同名两套值域

- §2.1 `:726` 定义 `origin`（`listProfiles`/`/profiles`）为 `project | library | engine`（`location=legacy→engine` 投影）；D-SM-11.2 `:409` 与 §3.1 `:789` 又让 `/api/engine/catalog` 每项输出 `origin:'library'|'legacy'`（「旧值 `engine` 不再产生」）。同一个字段名在两处取值集不同（catalog 用 `legacy`，profiles 用 `engine`；profiles 有 `project`，catalog 没有），而 §7.1 G1-07 `:929` 声称「枚举统一无冲突」。建议 catalog 也采用 `origin: 'library'|'engine'`（legacy 投影）并把 `location` 保留用来区分，或在 §2.1 明确把 catalog `origin` 作为独立枚举列出并更名（如 `location` 已足够，去掉 catalog 的 `origin`）。

### F-7（需修，属 W-11① 残留窗口）取锁恢复把「目标存在 + 备份存在」一律当成功备份，仍会留下陈旧 `installed.json`

- 设计 D-SM-8.4/5 `:341-342`：取得 `.lock` 后先扫 `.staging/old-<name>-*`；目标缺失则 rename 最新备份回目标；「若 `<stacks>/<name>` 已存在则视为上次成功后的旧备份」，随后清理 >1h 残留（只清不再需要的）。
- 另一处崩溃窗口：流程是「暂存目录 rename 为目标 → 原子写 installed.json → 成功后删备份」。若进程在「rename 暂存目录为 `<stacks>/<name>`」成功之后、`installed.json` 原子写之前被强杀：目标存在（新文件，已通过校验）且备份存在（旧文件）、`installed.json` 仍是旧条目（旧 version/files/source）。按设计恢复会判目标为成功、1h 后清掉备份，最终出现磁盘文件与 `installed.json` 不一致（且若目标是更新版本，清单/版本号落后于实际文件）。
- 建议：恢复时若目标与备份同时存在，先比对目标文件与 `installed.json` 条目（或比较 `.tmp` 遗留与目标/元数据版本戳）；不一致时二选一（保留旧备份回滚，或按目标重算 files 重写 installed.json）并把该窗口加入 `stack-store.test.js` 崩溃恢复用例（D-SM-17.2 `:680` 目前只测「目标缺失 + old-* 存在」）。

### F-8（需修，属 I-4/API 状态码）D-SM-11.4 把 E-STK-7/E-STK-10 列进通用 400，与同段 404 冲突

- `00-decisions.md:413`：「参数/契约错误 400 `{ok:false,error}`（E-STK-1/2/3/4/5/6/7/8/9/10/14/15、E-DOC-2/3）」；同一段后半又说「栈未安装（update）404 `srv.stacks.notInstalled`；广场无此栈 404 `srv.market.notFound`」，§2.3 `:758,:761` 也分别写 404。实现者照前者会把 E-STK-7/10 做成 400。建议把 7/10 从 400 括号列表移除（仅保留真正 400 的 1/2/3/4/5/6/8/9/14/15，并注明 7→404、10→404）。
- 同类小出入：§2.3 `:755` E-STK-4 新含义只列「update 对 local/legacy」，未列 D-SM-9.2 `:353` 与 CLI 的「remove 遇 legacy 返回 E-STK-4/`cli.stack.legacyReadOnly`」；建议补进 `:755`，避免 remove legacy 的退出口径只能从正文推。

## 5. 放行建议

- **判定：FAIL**。W-1/W-3/W-4/W-5/W-6/W-10/W-12/W-13 与 I-1~I-6 已解决或已修正；但 F-1~F-4 是照 v1.1 实现就会与现有冒烟/串表规则或自身文档相撞的硬矛盾，必须再修一版（可只改 `00-decisions.md`）后再进第二段：
  1. F-1 改写 `node-nestjs-mongo` 夹具 `requires_env: [BACKEND_ROOT]`；
  2. F-2 明确 `ActivateSection.MutedPart` 的 `library→Activate.OriginLibrary` 映射并补冒烟 `Program.cs:3099-3101`/L 段改写；
  3. F-3 统一 `stack scaffold` 的 E-STK-1/E-STK-6 与 `cli.stack.scaffoldNameTaken` 归属；
  4. F-4 处理 `AddWiz.BundledStack`（含 P5-D7 与白名单/键数重算）及 `cli.list.legend`/`cli.check.c07.assetMissing`；
  5. F-5~F-8 随同批并入（旧段依赖清单/空态 P5-G4/p5-smoke-std 内容、catalog `origin` 词表、崩溃恢复第二窗口、状态码列表）。
- 复核员未改任何源码/仓库/设计文档；`git status --short` 仅 `M engine/INDEX.md`（既有主会话改动）与设计目录（含本记录）。
