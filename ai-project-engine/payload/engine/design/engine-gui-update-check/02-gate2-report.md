# Gate 2 验证报告 — engine-gui-update-check（代码→交付门控）

> 📎 **参考示例（demo）——文件级声明**：本报告中出现的版本号（如 `1.2.0`、`9.9.9`、`10.0.0` 等）、tag 名、测试标签（`UC-01`…`UC-15`）、夹具与 stub 响应、示例 URL 一律是中性示例或占位说明，只用于指称设计文档、源码与验证证据的位置，不对应真实发布内容；真实版本以 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 与 `engine-manifest.json` 的 `engine.version` 为准。本报告不记录真实令牌、账号、凭据或私密地址。
>
> 📎 全文级参考实现声明：正文「文件改动清单」里出现的 `dotnet-core`、`dotnet-desktop` 等目录名，是 Gate 2 对当时工作区现状的事实记录（另一会话的未跟踪目录），不是本模块的示例，按 C-09 文件级声明约定放行。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-update-check（WinUI 桌面客户端两线版本检查 + 启动失败提示分因） |
| 检查对象 | 设计 `00-decisions.md` v1.1、实施记录 `12-impl-winui.md` / `13-impl-docs.md`、Gate 1 `01-gate1-report.md` / `01-gate1-recheck.md`、工作区改动（`git status --short` / `git diff`，只读） |
| 检查时间 | 2026-12-21 |
| 执行者 | Gate 2 检查员（只查不改；除本报告外未改任何文件） |
| 依据 | `.claude/rules/engine-rules.md` GR-01~GR-06、DR-01~DR-04、ER-04/ER-05；`.claude/skills/validation/SKILL.md` Gate 2 节；`00-decisions.md` v1.1 |
| **判定** | **WARN**（7 项必查均已落地并有证据、无 CRITICAL 阻断；发现 1 条低风险建议项 W-1 与 1 条已登记的文档观察项 I-1，按用户策略 WARN 暂停等用户确认） |

## 0. Profile 绑定与门禁输入

- `.claude/settings.json`：`env.ACTIVE_PROFILE=""`、`env.ACTIVE_STACKS=""` → **未激活 profile**。本轮无栈级/业务级规则可叠加，按任务指定的**机制层**（`.claude/rules/engine-rules.md` GR-01~GR-06 与 ER/DR）执行；未伪造栈级规则扫描，若需栈级规则（如 `profiles/dotnet-desktop/rules/`）需先 `/profile use`。
- 外层脚本已执行的门禁（任务给定输入，修复轮数 0）：gui `npm test` exit 0；cli `npm test` exit 0；vite build exit 0；`dotnet build`（Release）exit 0；`check-res-keys` exit 0；`smoke.ps1` exit 0；`smoke-ui.ps1`（整包）exit 0。
- **本检查员本轮独立实跑/复算**（与上述脚本门禁分开记录）：
  1. `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：523 键成对 · 14 条规则通过`，exit 0。
  2. `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo` → `已成功生成。 0 个警告 0 个错误`，exit 0。
  3. `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release --nologo` → `已成功生成。 0 个警告 0 个错误`，exit 0（验证链接的两个纯文件在驱动工程编译面可编译）。
  4. 临时目录（仓库外，运行后已删除）新建 `net10.0` 控制台工程链接 `UpdateCheckCore.cs` + `BootFailure.cs`，跑 19 项纯函数断言（解析/比较/过滤/snake_case 解析/URL 回退/两线各态/`KeyFor`/`Freshness`）→ `failures=0`；额外边界测试输出 `EDGE [null] releases threw NullReferenceException` / `EDGE [null] tags threw NullReferenceException`（见 W-1）。
  5. Node 脚本对照 `00-decisions.md` D-UC-7 表与两份 `Resources.json`：设计行 16、zh 键 523 / en 键 523、键集相等、逐字差异 `[]`；`check-res-keys.mjs` 新白名单 16 条、理由集合唯一且全部命中。
  6. Node 脚本核对 `RELEASING.md` 中 D-UC-11 的 9 段逐字引文 → `found 9/9`，两条旧句（「两条线互不强制」「关于页分两行显示『客户端版本 / 引擎版本』」）不存在；`git diff --check` exit 0。
  7. 逐行读取/检索源码与文档（见各节引用的 `文件:行号`）。
- **本轮未独立重跑**：`npm test`（gui）、`node --test`（cli）、vite build、`smoke.ps1`、`smoke-ui.ps1` 全量与 `-UcOnly`（这些由外层脚本门禁与实施记录 §6 提供结果，本报告如实标注来源，未冒充为本人重跑）。

## 1. GR-01 ~ GR-06 逐条判定

| 编号 | 判定 | 证据与结论 |
|------|------|-----------|
| **GR-01** 代码提交前必须执行激活层规则扫描 | **PASS（机制层；附 W-1 建议）** | `.claude/settings.json` 未激活 profile，无栈级规则可扫；按机制层逐条核对 ER-01/02/04/05、DR-01~04 与本次 7 项必查：`git status --short` 显示无提交、无 `engine/gui/**`、`engine/cli/**`、`profiles/**`、`.claude/**` 的代码/规则改动；新代码中文仅在 `ServerHost.Log(...)`/`Log(...)` 诊断日志行或注释中（`check-res-keys.mjs` R9 exit 0）；无 token/凭据/Authorization（`UpdateCheckService.cs:250-257` 仅匿名头，全文检索仅注释提到 Authorization）；无 CRITICAL 违规。发现 W-1（见 §9），非阻断建议。 |
| **GR-02** 代码变更必须编译通过 | **PASS** | 外层门禁 `dotnet build`（Release）exit 0；本检查员实跑主工程 `dotnet build engine/gui-winui -c Release --nologo` → 0 警 0 错，exit 0（`EngineGuiWinUI -> …\EngineGuiWinUI.dll`）。未新增 NuGet 包（`git status` 无 `packages.lock.json`/csproj 变更）。 |
| **GR-03** 新增/修改接口必须补 E2E 测试 | **N/A（无新增/修改服务端接口）；客户端能力按 D-UC-12 有 UC-01~UC-15** | 本模块不新增/修改本机服务 `/api/*` 或 CRUD 资源接口，只消费外部 GitHub REST 只读端点（`UpdateCheckService.cs:162-248`）；`EngineApi.cs` 未改。WinUI 侧端到端行为由 `smoke-ui` 第九期 UC-01~UC-15 覆盖（`Program.cs:12052-12312`、各行 `12314-12960`）：本地 loopback stub 覆盖 releases/tags 两线、404 静默、缓存、分页 Link、检查中、403/500/坏 JSON、启动失败两类文案。外层 `smoke-ui.ps1` 整包 exit 0；`12-impl-winui.md:170` 记录 `UC 段结束：15 行，过 15，败 0`。 |
| **GR-04** 测试代码必须编译通过 | **PASS** | `SmokeUi.csproj:21-26` 以 `<Compile Include="..\..\Infrastructure\UpdateCheckCore.cs" />` 与 `BootFailure.cs` 链接两个纯文件；本检查员实跑 `dotnet build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release --nologo` → 0 警 0 错，exit 0。测试断言路径与 `Program.cs` 的 `LeakDataIds`/`StartShell`/`UCRows` 一致（§8）。 |
| **GR-05** 前后端契约必须逐一对齐 | **PASS** | 无 `EngineApi`/服务端契约变更（`EngineApi.cs` 未改，`SettingsInfo.EngineVersion` 沿用）；界面文案键与双语串表逐字对齐（脚本差异 `[]`）；`BootFailure.KeyFor` 映射与 `Shell.BootFailedNoEngine`/`Shell.BootFailed` 串表键一致（`BootFailure.cs:17-29`、`Resources.json:13,524`）；AutomationId 与 UC 断言一致（`AboutPage.xaml:119-194` 对照 `Program.cs:12448-12526` 等）；无前后端字段/路径错位。 |
| **GR-06** 前后端对齐检查必须在标记完成前执行并记录 | **PASS** | 实施记录 `12-impl-winui.md:93-101`（设计条款对照自检）、`:154-161`（实现差异登记）、`13-impl-docs.md:14-25`（文档清单逐项核对）与 `Program.cs:203-210` 头注均记录对齐与验证结果；本报告 §2~§8 复核对齐证据。 |

## 2. 必查项 1：D-UC-1~D-UC-15 逐条落地证据

| 决定 | 判定 | 代码/文档落地位置（已回源码核实） |
|------|------|-----------------------------------|
| **D-UC-1** 范围：WinUI 两线检查 + 启动失败分因 | PASS | 新增 `engine/gui-winui/Infrastructure/UpdateCheckCore.cs`（303 行）、`BootFailure.cs`（30 行）、`UpdateCheckService.cs`（292 行）；改 `Services.cs:12`、`ServerHost.cs:47-101`、`ShellViewModel.cs:24-26,50,63-80`、`MainWindow.xaml(.cs)`、`AboutPage.xaml(.cs)`、串表、`check-res-keys.mjs`、冒烟与 README；未改 `engine/gui/**`、`engine/cli/**`、`engine/gui/server.js`、`engine-manifest.json`、`profiles/**`（见 §3）。 |
| **D-UC-2** 版本真源与语义化比较 | PASS | `UpdateCheckCore.cs:12-24` `SemVer` 数值比较；`:103-138` 三条正则（ASCII 数字、int 范围、容忍前导 `v`/前导零）、`CurrentClientVersion`（`:108`）与 `FormatVersion`（`:111`）；`:262-302` `EvaluateClient/EvaluateEngine` 的 `latest > current` 判定；`AboutPage.xaml.cs:47` 客户端版本改用同一取法；引擎当前版本来自 `AboutPage.xaml.cs:93-99` 的 `GET /api/settings` `EngineVersion`；纯函数实跑相等/低版本→UpToDate、高版本→UpdateAvailable/Behind 均通过。 |
| **D-UC-3** GitHub REST 两线取数/过滤/分页/静默 | PASS（附 W-1） | 端点与查询串 `UpdateCheckService.cs:172,217`；请求头 `:254-257`（Accept、X-GitHub-Api-Version、User-Agent，无 Authorization）；8s 行超时 `:164-165,209-210`，10s 兜底 `:32`；两线并行 `:105-107`；分页 `:272-278`；过滤与取大 `UpdateCheckCore.cs:188-236`；DTO 显式 `[JsonPropertyName]` `:27-50`，默认选项解析 `:143-182`；失败分类与静默日志 `UpdateCheckService.cs:174-202,219-246,280-281`；代理 `:28-33,142-158`。 |
| **D-UC-4** 常量单一事实源 + 测试环境变量 | PASS | 常量 `UpdateCheckCore.cs:93-98`（`RepoOwner/RepoName/RepoUrl/ReleasesUrl/DefaultApiBase/ApiBaseEnvVar`）；`ResolveApiBase` `UpdateCheckService.cs:142-158` 解析 `ENGINE_GUI_UPDATE_API_BASE`（绝对 http/https，去末尾 `/`，非法回退并记日志）；`AboutPage.xaml.cs:74,236,239-243` 改用 `UpdateCheckCore` 常量、私有 `RepoUrl` 已移除；下载 URL `UpdateCheckCore.cs:247-256`；冒烟注入 `Program.cs:1482-1484`、stub 路径 `:12997-12998`。 |
| **D-UC-5** 请求时机、30 分钟缓存、单飞与静默 | PASS | 启动自动查一次 `MainWindow.xaml.cs:535-559`（`_updateCheckStarted` 守卫，`FinalizeBootUi` 后 fire-and-forget）；关于页 `force:false` `AboutPage.xaml.cs:84,114-129`；缓存/单飞 `UpdateCheckService.cs:62-99`（30 分钟 `UpdateCheckCore.cs:101`；进行中复用 `_inFlight`；缓存含失败结果）；手动 `force:true` `AboutPage.xaml.cs:228-233`；`NoteSettings` 回填 `AboutPage.xaml.cs:99` 与 `MainWindow.xaml.cs:254-256` 订阅；失败静默 `UpdateCheckService.cs:174-202,219-246` 与关于页轻声态 `AboutPage.xaml.cs:152-177,193-217`；订阅/退订 `AboutPage.xaml.cs:21-26,36-40`、`MainWindow.xaml.cs:67-73`。 |
| **D-UC-6** 关于页版本检查卡片/各态/AutomationId | PASS | `AboutPage.xaml:119-194` 新增卡片位于信息四行与开源五行之间，10 个 AutomationId 全部在位（`AboutUpdateHead:125`、`AboutClientLatestKey:134`、`AboutClientLatest:139`、`AboutEngineLatestKey:152`、`AboutEngineLatest:157`、`AboutUpdateStatus:165`、`AboutEngineStatus:169`、`AboutCheckUpdateBtn:175`、`AboutUpdateRing:180`、`AboutDownloadUpdateBtn:188`）；布局（`Grid ColumnSpacing=16`、`MinWidth=140`、`TextWrapping=Wrap`、`IsTextSelectionEnabled`）沿用既有写法；`AboutPage.xaml.cs:63-70` 装配按钮/进度环无障碍名；`:132-219` 按状态表渲染（Checking 禁用+环、保留旧值、下载钮隐藏；引擎落后切 `CautionTextBlockStyle`；其余 `HintTextBlockStyle`；Download HelpText `:181-185`）；`:220-236` 下载 URL 与交互；未新增硬编码色/应用级样式。 |
| **D-UC-7** 16 条中英逐字定稿 + R5/R6 白名单 | PASS | `Strings/zh-CN/Resources.json:509-524` 与 `Strings/en-US/Resources.json:509-524` 各追加 16 键，与 `00-decisions.md` D-UC-7 表逐字相等（脚本差异 `[]`）；`check-res-keys.mjs:185-201` 16 条 `ZH_NATIVE_ONLY` 理由均为 `engine-gui-update-check 00-decisions D-UC-7（原生独有，Vue 本轮不改）`；`EN_OVERRIDES` 未动；2026 脚本实跑 `523 键成对 · 14 条规则通过` exit 0（含 R5/R6/R9/R3/R4/R14/R7/R8）。 |
| **D-UC-8** 壳层 UpdateBar | PASS | `MainWindow.xaml:68-93` 两行 Grid + `InfoBar UpdateBar`（`ShellUpdateBar`，初始折叠/可关闭/Informational）+ `UpdateBarBtn`（`ShellUpdateBarBtn`）+ 原 `RootFrame`；`MainWindow.xaml.cs:355-387` 关闭态隐藏、客户端新版本优先（Informational）、否则引擎落后（Warning，且读取内置版本）、否则隐藏；`:389-416` 打开/关闭/防误置关闭标志/导航到关于页；`:344,350` 语言切换重算；`:254-256` 订阅 `SettingsChanged` 与 `UpdateCheck.Changed`。 |
| **D-UC-9** 代码结构/状态模型/测试可注入性 | PASS | 三文件与 `Services.cs:12` 单例在位；纯函数无 WinUI 依赖（`UpdateCheckCore.cs:6-8` 仅 BCL、`BootFailure.cs:1-3`）；状态枚举/快照 `UpdateCheckCore.cs:56-88`；`SmokeUi.csproj:21-26` 链接两个纯文件；`StartShell` 默认注入 stub 地址 `Program.cs:1482-1484`（`ShellDebugger` 分支经同一 env 字典 `:1495-1501`）；主工程 `EngineGuiWinUI.csproj` 未改，无新 NuGet。 |
| **D-UC-10** 启动失败按原因区分 | PASS | `ServerHost.cs:47-101` 返回 `ServerStartResult`（缺 `server.js`→`EngineRootMissing` `:57-61`；spawn 异常→`NodeFailed` `:73-82`；20s 超时→`PortTimeout` `:92-103`；端口复用/成功→`Started`）；`BootFailure.cs:6-29` 枚举与 `KeyFor`；`ShellViewModel.cs:24-26,50,63-80` `BootFailureKey` 存储与按结果取文案；`MainWindow.xaml.cs:344` `ApplyShellStrings` 按原因键重取、`:501-512` 失败分支显式刷新文案；`MainWindow.xaml:108-109` `BootErrorBar` 加 AutomationId；`Resources.json:13` 原 `Shell.BootFailed` 原句保留、`:524` 新增 `Shell.BootFailedNoEngine`；`smoke.ps1` 未改（既有失败日志模式不受新日志影响，脚本门禁 exit 0）。 |
| **D-UC-11** RELEASING.md 逐字改动 | PASS（附 I-1 观察） | Node 引文核对 `found 9/9`：`RELEASING.md:7` 核心原则替换；`:18` 引擎发版新增闭包硬约定；`:24-25` 客户端发版新增判定并改写旧句；`:53-54` 行名对齐「客户端版本 / 引擎 CLI」+ 新增客户端发版判定；`:69-76` A 清单新步骤 4 与原 A.4~A.10 顺延至 A.5~A.11；`:82-89` B 清单新步骤 3 与原 B.3~B.9 顺延至 B.4~B.10；`:104` WinUI 安装升级追加检查更新说明。旧句检索不存在。`:88` 遗留词见 I-1。 |
| **D-UC-12** 门禁命令、UC-01~UC-15、stub 与 --uconly | PASS | `Program.cs:196-211` 第九期头注；`:291,355-400` `_ucOnly`/预写隔离 settings/读 csproj 版本/先起 stub 再首次 `StartShell`；`:548-553` 与 `:992` 分发；`:12052-12312` `UCRows` 与 15 行 `Guard`；`:12314-12960` 各行段体；`:12984-13227` `UpdateStub`（12 种 Mode、记录请求头/查询串、Link 分页）；`StartShell :1463-1510` 默认注入 + `extraEnv` 覆盖；`smoke-ui.ps1:8-14,52-62` `-UcOnly` 透传；窗口尺寸 `UcTallWindow :12200-12216` 在每次 `UcStartShell :12218-12226` 调用（1440×1700 逻辑 × 系统缩放），UC-02 首行即重启壳后套用。 |
| **D-UC-13** 反向验证清单 | PASS（按记录；偏差已如实登记） | `12-impl-winui.md:175-201` 逐条记录 1、2a/2b、3、4a/4b、5、6a/6b/6c、7、8、9、10、11、12a~12d 的注入、实测红行与复绿；设计预期偏差（2a 未触发 UC-03/05 后补 2b；4a/4b 拆分；旧构建 UC-13/14 改源码层旧行为注入；旧构建仅跑 `--uconly`）均在表中/§8 如实说明；§8 `:203-210` 登记未做项（真实浏览器点击、20s PortTimeout 慢路径、真机手工走查、PM-27~29 既有不覆盖、驱动 2 条既有 CS8604 警告）。 |
| **D-UC-14** DR-03 文档同步清单 | PASS | `13-impl-docs.md:16-25` 逐项对照：`RELEASING.md`（D-UC-11）；`engine/gui-winui/README.md:7,21,24-25,46-50,59,83,91,166-180,183-187,283-285,307-310,323-324` 全部在位；根 `README.md:31,61`（版本节 `:94-95` 按设计未改）；`engine/manual/04-workbench.md:9,20,59-67,71-72`；`engine/manual/08-maintenance.md:12,32,42,90-91,102`；`Program.cs` 头注/参数/UC 行表/通过语 `:412`；`smoke-ui.ps1`；各代码文件头注。 |
| **D-UC-15** 风险、边界与不做的事 | PASS | 匿名访问无 token（`UpdateCheckService.cs:250-257`）；只存内存、不写 settings/缓存文件（`UpdateCheckService.cs:19-24`，无持久化）；不查 `client-latest`/不查非 `vX.Y.Z`（`UpdateCheckCore.cs:103-105,188-236`）；不做热更新/下载安装/自更新；不改服务端接口、设置键、引擎闭包（`git status` 仅允许路径与本轮改动）；关于页仅显示/检查，提示条会话内可关闭；启动失败只两类文案。 |

## 3. 必查项 2：范围零越界

- **无 git 提交**：`git log -1 --format='%h %ci %s'` → `6b80e73 2026-12-20 21:39:43 +0800 chore(release): v1.2.0…`，早于本模块设计与实现时间；工作区改动均未提交。
- **文件改动清单**（`git status --short`）：
  - 本模块改动：`README.md`、`RELEASING.md`、`engine/manual/04-workbench.md`、`engine/manual/08-maintenance.md`（D-UC-14 清单内，任务路径清单的省略项）、`engine/gui-winui/**`（含 3 个新文件与冒烟/串表工具）、`engine/design/engine-gui-update-check/`。
  - 声称属其他会话/主会话的条目：`engine-manifest.json`（`git diff` 仅 `ownership.engine` 追加 `profiles/dotnet-core/`、`profiles/dotnet-desktop/`，mtime `2026-12-20 21:44:11`）、未跟踪 `profiles/dotnet-core/`、`profiles/dotnet-desktop/`（mtime 2026-12-19~20 21:45）、`engine/INDEX.md`（新增本模块条目，mtime `2026-12-20 22:54:29`，在实现开始 `23:02` 之前，且 `01-gate1-report.md:89-90` 与 `01-gate1-recheck.md:60` 已记载该未提交改动由主会话维护）——**本轮实现/文档步骤未触碰这些文件**，与 `12-impl-winui.md:12,209`、`13-impl-docs.md:10-12,33` 声明一致。
- **禁止路径核对**：`git status --short` 无 `engine/gui/**`、`engine/cli/**`、`.claude/**` 的改动；`profiles/**` 仅另一会话未跟踪目录；无 `engine-manifest.json` 之外的引擎闭包改动；`engine/gui-winui/EngineApi.cs`、`packages.lock.json`、`smoke.ps1`、`EngineGuiWinUI.csproj` 均未改。工作区 `engine/gui/www-dist/` 文件 mtime 变化来自外层 `vite build` 构建产物，未出现在 `git status`（非本模块源码改动）。

## 4. 必查项 3：串表与白名单

- **成对与逐字**：脚本解析 `00-decisions.md` D-UC-7 表 16 行，与 `Strings/zh-CN/Resources.json`、`Strings/en-US/Resources.json` 比对：zh 523 键、en 523 键、键集完全相等、逐字差异 `[]`；4 条占位符键 `{n1}`/`{n2}` 与设计一致。
- **白名单出处**：`tools/check-res-keys.mjs:185-201` 16 条均在 `ZH_NATIVE_ONLY`，理由逐字为 `engine-gui-update-check 00-decisions D-UC-7（原生独有，Vue 本轮不改）`（16 条缺失数 0、理由集合唯一）；`EN_OVERRIDES`（`:205-212`）未增删；新键前缀 `PageAbout`/`Shell` 已在 `KEY_PREFIX`（`:305`）。
- **R9**：新 `.cs` 无 `// i18n-ignore` 行；中文仅出现在注释与 `ServerHost.Log(...)`/`Log(...)` 行内（如 `UpdateCheckService.cs:130,154,281`、`AboutPage.xaml.cs:104,126,170`、`MainWindow.xaml.cs:555`、`ServerHost.cs:60,78`），命中脚本 R9 的 `Log(` 豁免；XAML 新内容仅注释含中文。
- **实跑**：`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：523 键成对 · 14 条规则通过`，exit 0（507+16=523；R5 白名单无冗余）。

## 5. 必查项 4：更新检查逻辑

- **JSON 解析**：`UpdateCheckCore.cs:27-50` `GitHubReleaseDto` 的 `TagName`/`Draft`/`Prerelease`/`HtmlUrl`/`PublishedAt` 分别显式 `[JsonPropertyName("tag_name")]`/`("draft")`/`("prerelease")`/`("html_url")`/`("published_at")`，`GitHubTagDto.Name` 显式 `("name")`；`TryParseReleasesJson`/`TryParseTagsJson`（`:143-182`）用默认 `JsonSerializer.Deserialize`（不设 Web 命名策略），snake_case 载荷可解析；坏 JSON/根非数组/字段类型不符捕获 `JsonException` 返回 false。
- **过滤口径与语义化比较**：`ClientTagRe = ^client-v([0-9]+)\.([0-9]+)\.([0-9]+)$`、`EngineTagRe = ^v([0-9]+)\.([0-9]+)\.([0-9]+)$`（`:103-105`）；`SelectLatestClientRelease` 排除 `Draft`/`Prerelease` 与非匹配 tag，按 `SemVer` 最大、同版本取 `published_at` 较晚者、无法解析保留先出现者（`:188-219`）；`SelectLatestEngineTag` 只认 `vX.Y.Z` 取最大（`:222-236`）；`SemVer.CompareTo` 按 Major→Minor→Patch（`:12-24`）；独立临时工程实跑全部通过（19 项 `failures=0`），含 snake_case 解析、过滤、比较、URL 回退、两线各态。
- **静默与缓存**：两线失败各自静默返回 Failed、不影响另一线（`UpdateCheckService.cs:174-202,219-247`）；日志 `更新检查失败: releases|tags <原因>`（`:280-281`）不命中 `smoke.ps1` 既有失败正则；`CheckAsync(force)` 单飞/30 分钟缓存/force 新请求（`:62-99`）；无持久化、无 token（`:250-257` 仅匿名头）；`EvaluateClient/EvaluateEngine` 输出各态（`UpdateCheckCore.cs:262-302`）与 D-UC-6 状态表一致。
- **边界缺陷 W-1**：`TryParseReleasesJson`/`TryParseTagsJson` 对合法 JSON 数组中的 `null` 元素（`[null]`）会抛 `NullReferenceException`（`UpdateCheckCore.cs:152-153,173-174` 未判 `d is null`），与 `:142,163` 注释及设计「不抛」口径不符；产品调用点 `UpdateCheckService.cs:198-202,243-247` 捕获 `Exception` 后按线失败处理，用户可见行为仍静默。详见 §9 W-1。

## 6. 必查项 5：启动失败分因

- **ServerHost 区分三类**：`ServerHost.cs:47-101`：端口占用复用→`Started`（`:49-53`）；`engine-root/engine/gui/server.js` 缺失→`EngineRootMissing`（`:57-61`，日志补「发布闭包损坏，或直接运行了构建输出目录？」）；`Process.Start("node")` 异常→`NodeFailed`（`:73-82`）；`WaitPortAsync` 20s 超时→`PortTimeout`（`:92-103`）；成功→`Started`（`:96`）。全仓 `EnsureServerAsync` 唯一调用点 `ShellViewModel.cs:68`（`grep` 核对）。
- **传到界面**：`BootFailure.cs:6-29` 枚举 + `KeyFor`（缺 engine-root→`Shell.BootFailedNoEngine`；缺 node/超时→`Shell.BootFailed`；Started→空串）；`ShellViewModel.cs:24-26,50,63-80` 新增 `BootFailureKey`、构造器初始化为 `NodeKey`、`BootAsync` 失败按结果键取文案；`MainWindow.xaml.cs:344,501-512` 语言切换与失败分支均按 `BootFailureKey` 刷新 `BootErrorBar.Message`；`MainWindow.xaml:108-109` 加 `AutomationId="BootErrorBar"`。
- **文案键一致**：`Shell.BootFailedNoEngine` 中英在 `Resources.json:524`（逐字等于 D-UC-7 表）；原 `Shell.BootFailed` 中英 `:13` 原句未改（git diff 仅追加）。
- **既有断言不受影响**：`smoke.ps1` 未改（外层门禁 exit 0）；`smoke-ui.ps1` 整包外层门禁 exit 0（`12-impl-winui.md:170` 记录 `310 [ok] / 0 [FAIL]`、PM 段既有 3 条不覆盖、UC 段 15/15）；关于页既有元素 `AboutClientVer`/`AboutRepoLink`/`AboutInfoHead` 未删（`AboutPage.xaml` 保留原信息/开源卡）；`BootErrorBar` 仅在失败启动出现。

## 7. 必查项 6：文档同步

- **RELEASING.md 逐字照 D-UC-11**：9 段引文全部命中（`found 9/9`），旧冲突句已消失；行号落点与 `13-impl-docs.md:18,60` 一致（`:7`、`:18`、`:24-25`、`:53-54`、`:69`、`:70-76`、`:82`、`:83-89`、`:104`）。
- **DR-03 清单逐项**：
  - `engine/gui-winui/README.md`：`:7` 设计清单；`:21` csproj `<Version>` 基准；`:24-25` `ServerHost.cs` 启动失败分因；`:46-50` 三个新文件与职责；`:59` `Services.cs`；`:83` `UpdateBar`；`:91` 关于页版本检查段；`:166-180` UC 段/`--uconly`/`-UcOnly`/stub；`:183-187` `bin/` 无 `engine-root` 与测试环境变量；`:283-285` CI 指向 RELEASING 硬约定；`:307-310` 壳生命周期三类失败两类文案（20s 不变）；`:323-324` 16 键进 `ZH_NATIVE_ONLY`。
  - 根 `README.md:31,61` 已补；版本节 `:94-95` 未 bump（按 D-UC-14）。
  - `engine/manual/04-workbench.md:9,20,59-67,71-72` 全部在位（启动提示、界面导览关于行、版本检查与更新节、排障拆分）。
  - `engine/manual/08-maintenance.md:12,32,42,90-91,102` 全部在位（拓扑、引擎/客户端发版判定、FAQ、版本与兼容）。
  - `Program.cs` 头注/参数/行表/通过语、`smoke-ui.ps1` 用法/`-UcOnly`、各代码文件头注均已在位（§2 D-UC-14 行）。
- **I-1（文档观察）**：`RELEASING.md:88`（B.9 验证步骤）仍写「关于页『客户端版本』显示 X.Y.Z、『引擎版本』显示内置引擎版本」，而 `:53` 已对齐为「客户端版本 / 引擎 CLI」并新增最新版本两行；`13-impl-docs.md:52` 已如实登记为 D-UC-11「不改其它节」下的遗留观察。不构成阻断。

## 8. 必查项 7：冒烟与反向验证

- **Program.cs UC 段**：`UCRows` UC-01…UC-15（`Program.cs:12052-12056`）；`--uconly`（`:291,1429`）；Main 预写隔离 home（`:355-370`）；先起 `UpdateStub`（`:374`）再由 `StartShell` 默认注入 `ENGINE_GUI_UPDATE_API_BASE`（`:1482-1484`，`ShellDebugger` 分支同 env 字典 `:1495-1501`）；段首/每次重启后窗口尺寸 `UcTallWindow`（`:12200-12226`，1440×1700 逻辑 × 系统缩放）；`RunUCSegments` 15 个 `Guard`（`:12271-12312`）；stub 12 种模式与请求记录（`:12984-13227`）；`LeakDataIds` 追加 `AboutClientLatest`、`AboutEngineLatest`（`:9253-9255`）。`SmokeUi.csproj:21-26` 链接 `UpdateCheckCore.cs`/`BootFailure.cs`。
- **UC-01 断言与设计对照**：`:12314-12425` 覆盖解析正反例、数值比较、snake_case 载荷解析与坏 JSON/根非数组/字段类型不符、过滤/同版本 `published_at`、引擎 tag、URL 回退、两线状态、`KeyFor`、`Freshness=30min`。UC-02~UC-15 各行断言与 D-UC-12 行表逐条对应（`:12427-12960`；包括 404 两请求/无 UA 缺失/无 Authorization/缓存、新客户端过滤、引擎落后与壳层提示、分页两线 page=1/2 + `per_page=100`、检查中防重入、403/500/坏 JSON、URL 回退、启动自动检查、en 逐字与泄漏/越界 0 并切回中文、缺 engine-root 与缺 Node 两类启动失败文案、收尾 PID/临时目录/真实用户 settings 哈希不变）。
- **反向验证记录**：`12-impl-winui.md:175-201` 覆盖 D-UC-13 全部对象（旧构建、版本比较、过滤、翻页/引擎线、引擎落后提示、提示条不出现/不导航/关不掉、失败不静默、缓存失效、环境变量失效、启动失败旧行为、Node 错映射、串表 R5/R4/R9/R8），逐条给出「实测红行 → 还原 → 复绿」及末轮全量/`-UcOnly`/`smoke.ps1`/build/串表复绿记录；与设计预期不一致处（2a、4b 连带红、旧构建仅 `--uconly`、UC-13 用源码层旧行为）已如实说明；`§8 :203-210` 登记未做项（真实浏览器点击、20s PortTimeout 慢路径、真机手工走查、PM 既有 3 项不覆盖、2 条既有 CS8604 警告）。本检查员未重放这些历史注入，仅核对记录完整性与当前工作区无注入残留（`git status` 干净于本模块应改文件、当前构建/串表/纯函数实跑均绿）。

## 9. 发现明细

### W-1（WARN，低风险）`TryParseReleasesJson` / `TryParseTagsJson` 对含 `null` 元素的数组会抛异常，与「不抛」口径不符

- **位置**：`engine/gui-winui/Infrastructure/UpdateCheckCore.cs:149-154`（`foreach (var d in dtos) list.Add(new ReleaseCandidate(d.TagName ?? "", ...))`）与 `:170-175`（`list.Add(d.Name ?? "")`）；契约见 `UpdateCheckCore.cs:142,163` 方法注释，以及 `00-decisions.md:149,279`「坏 JSON/根非数组/字段类型不符返回 false，不抛」。
- **证据（本轮实跑）**：在仓库外临时 `net10.0` 工程链接两个纯文件运行，输出：
  - `EDGE [null] releases threw NullReferenceException`
  - `EDGE [null] tags threw NullReferenceException`
  （其余 19 项纯函数断言 `failures=0`。）
- **影响**：GitHub 正常响应不会出现 `null` 数组元素；即使出现，`UpdateCheckService.cs:198-202,243-247` 的 `catch (Exception)` 会把该线判为失败并静默记日志，产品界面与既有 UC 断言不受影响。因此定为低风险建议项，不阻断交付。
- **建议**：在 `foreach` 内跳过 `d is null`（或把 `null` 元素映射为空 DTO），保证公开纯函数在任意 JSON 数组输入下不抛；顺带在 UC-01 的「坏 JSON」断言组补 `[null]` 两例回归。

### I-1（提示/文档观察，非本轮引入）`RELEASING.md:88` 仍称「引擎版本」

- **位置**：`RELEASING.md:88`（B.9 验证步骤）对 `RELEASING.md:53`（本模块对齐为「客户端版本 / 引擎 CLI」并新增「客户端最新版本 / 引擎最新版本」）。
- **证据**：`13-impl-docs.md:52` 已登记该遗留；D-UC-11 只要求改 `:51` 且「不改其它节」，故实现按设计未动其它节。属既有文案与新行名不一致，留待后续文档统一轮处理，不影响功能与 DR-03 本轮清单。

### I-2（覆盖边界，已如实登记）反向验证第 1 条的既有段与 20s 慢路径

- `12-impl-winui.md:181` 旧构建只在 `--uconly` 下跑（UC-02 因缺新 AutomationId 中止，UC-03~UC-15 未执行），既有 A–H/P2–P6/PM/OS 的绿由新构建全量跑（`310 ok / 0 FAIL`）证明而非旧构建；`12-impl-winui.md:206` 已登记 `PortTimeout` 20s 慢路径未单独跑（由 UC-01 `KeyFor` 纯函数覆盖）。记录如实，不另立缺陷。

## 10. 总结

- **判定：WARN**。
- 7 项必查全部核对：D-UC-1~D-UC-15 均有可定位落地证据且实施记录引用与源码吻合；范围零越界（无提交，禁止路径未动，其他会话的 `engine-manifest.json`/`profiles/dotnet-*` 与主会话 `engine/INDEX.md` 有 mtime/内容/前序报告佐证非本轮所为）；16 条新键逐字成对、白名单有出处、R9 通过（523 键成对 · 14 条规则通过 exit 0）；JSON 显式 `[JsonPropertyName]` 映射与过滤/语义化比较正确、静默与缓存符合设计；启动失败三类原因传至界面且原断言保持；RELEASING 逐字 9/9、DR-03 清单齐全；UC 段/`--uconly`/stub/窗口尺寸/链接文件/LeakDataIds 均在位，反向验证记录齐全且偏差如实登记。
- **发现统计**：WARN 建议项 1 条（W-1，低风险纯函数边界）；提示/观察 2 条（I-1 文档遗留、I-2 覆盖边界已登记）；无 CRITICAL 失败。按用户门控策略 WARN 暂停等用户确认。
- **未独立重跑项**：gui `npm test`、cli `npm test`、vite build、`smoke.ps1`、`smoke-ui.ps1`（整包与 `-UcOnly`）沿用任务给定的外层门禁退出码与实施记录结果；本检查员已独立实跑 `check-res-keys.mjs`、`dotnet build`（主工程与 SmokeUi）、临时纯函数工程、串表/RELEASING 逐字脚本与 `git diff --check`。
