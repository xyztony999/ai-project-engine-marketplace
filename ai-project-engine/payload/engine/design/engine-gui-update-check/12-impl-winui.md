# engine-gui 桌面客户端新版本检查与启动失败提示分因 — WinUI 客户端实施记录（第一、二步）

> 📎 **全文级参考示例（demo）声明**：本记录里的版本号（如 `1.2.0`、`9.9.9`）、测试标签与夹具名一律是中性示例或占位说明，不对应真实仓库状态或发布版本；真实版本以 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 与 `engine-manifest.json` 的 `engine.version` 为准。本记录不记录真实令牌、账号或仓库地址（仓库常量见 `UpdateCheckCore` 的既有公开链接，不在此重复）。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-update-check（WinUI 客户端实施段） |
| 依据 | 同目录 `00-decisions.md` v1.1（D-UC-1~D-UC-15） |
| 日期 | 2026-12-20（第一步）/ 2026-12-21（第二步） |
| 阶段 | 第一、二步：关于页版本检查卡片、壳层更新提示条、启动失败按原因区分、串表与白名单、README 工程结构；WinUI 冒烟 UC 段（UC-01…UC-15）、本地 stub、`--uconly` 与 D-UC-13 反向验证 |
| 改动文件 | 第一步：新增 `engine/gui-winui/Infrastructure/UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs`；修改 `engine/gui-winui/Infrastructure/Services.cs`、`ServerHost.cs`、`ViewModels/ShellViewModel.cs`、`MainWindow.xaml(.cs)`、`Views/AboutPage.xaml(.cs)`、`Strings/{zh-CN,en-US}/Resources.json`、`tools/check-res-keys.mjs`、`engine/gui-winui/README.md`。第二步：`engine/gui-winui/tools/smoke-ui/Program.cs`、`tools/smoke-ui/SmokeUi.csproj`、`tools/smoke-ui.ps1`、`engine/gui-winui/README.md`（冒烟说明）与 `engine/gui-winui/tools/smoke-ui/Program.cs` 头注。均含本记录 |
| 未改文件 | `Infrastructure/EngineApi.cs`（`SettingsInfo.EngineVersion` 已存在，取 engineVersion 无需改动）；`tools/smoke.ps1`（既有负面日志模式不受新日志影响，回归通过）；`RELEASING.md`、根 README、手册（「同步文档」步）；`engine/gui/**`、`engine/cli/**`、`profiles/**`、`.claude/**`、`engine/INDEX.md` |

> 注：设计 D-UC-8 / D-UC-10 写作 `Views/MainWindow.xaml(.cs)`、`Views/MainWindow.xaml.cs:334`，仓库实际路径是 `engine/gui-winui/MainWindow.xaml(.cs)`（根目录），本次按实际文件落地。`Services.cs` 虽不在任务括号清单里逐名列出，但属 `engine/gui-winui/**` 且 D-UC-9 第 4 条明确要求加 `UpdateCheck` 单例，已按设计加。

## 1. 第一步落地证据（文件:行）

### 1.1 纯逻辑与新文件（D-UC-2 / D-UC-3 / D-UC-4 / D-UC-9）

- **`Infrastructure/UpdateCheckCore.cs`（新增，纯 C#，无 WinUI `using`、无 IO/HTTP）**
  - `:12-24` `SemVer` 只读记录结构（`CompareTo` 按 Major→Minor→Patch 数值比较；`ToString()` 输出 `X.Y.Z`）。
  - `:27-43` `GitHubReleaseDto`：`TagName` / `Draft` / `Prerelease` / `HtmlUrl` / `PublishedAt` 分别用 `[JsonPropertyName("tag_name")]`（`:29`）/`("draft")`（`:32`）/`("prerelease")`（`:35`）/`("html_url")`（`:38`）/`("published_at")`（`:41`）显式映射；`GitHubTagDto.Name` 标 `[JsonPropertyName("name")]`（`:48`，类 `:46-50`），`commit` 等未知字段忽略。
  - `:53-64` `ReleaseCandidate(TagName, Draft, Prerelease, HtmlUrl, PublishedAt)` 与 `UpdateCheckSnapshot(CheckedAt, ClientCheckOk, LatestClient, LatestClientTag, LatestClientUrl, EngineCheckOk, LatestEngine, LatestEngineTag)`。
  - `:66-88` 枚举池：`UpdateClientState`（Checking/Unavailable/UpToDate/UpdateAvailable/CurrentUnknown）与 `UpdateEngineState`（Checking/Unavailable/UpToDate/Behind/CurrentUnknown），与 §2 枚举池一致。
  - `:93-101` 仓库常量单一事实源：`RepoOwner` / `RepoName` / `RepoUrl` / `ReleasesUrl` / `DefaultApiBase` / `ApiBaseEnvVar`；`:101` `Freshness = TimeSpan.FromMinutes(30)`。
  - `:103-111` 版本正则（客户端 tag `^client-v([0-9]+)\.([0-9]+)\.([0-9]+)$`、引擎 tag `^v…$`、当前版本 `^v?…$`，ASCII 数字、int 范围、容忍前导 v/前导零）；`CurrentClientVersion`（`:108`）取程序集版本格式化成 `Major.Minor.Build`（关于页「客户端版本」与检查比较同一份值，D-UC-2）。
  - `:116-138` `TryParseClientTag` / `TryParseEngineTag` / `TryParseCurrentVersion`（拒绝 `client-latest`、`v1.2.0-rc.1`、少段/多段/非数字）。
  - `:143-161` `TryParseReleasesJson(string, out List<ReleaseCandidate>)`、`:164-182` `TryParseTagsJson(string, out List<string>)`：`System.Text.Json` 默认选项反序列化（不设 Web 命名策略），坏 JSON / 根非数组 / 字段类型不符（`JsonException`）返回 false 不抛。
  - `:188-219` `SelectLatestClientRelease`：排除 `draft` / `prerelease` / 非 `client-vX.Y.Z`，取 SemVer 最大，同版本取 `published_at` 较晚者（解析不了保留先出现者）。
  - `:222-238` `SelectLatestEngineTag`：只认 `vX.Y.Z` 取最大。
  - `:247-256` `PickReleaseUrl`：`html_url` 为绝对 `https` URL 才采用，否则回退 `ReleasesUrl`。
  - `:262-282` `EvaluateClient` / `:284-303` `EvaluateEngine`：输出状态与要显示的版本（含无快照→Checking、线失败→Unavailable、当前版本解析不了→CurrentUnknown、落后→Behind）。
- **`Infrastructure/BootFailure.cs`（新增，纯 C#）**：`:6-12` `ServerStartResult { Started, EngineRootMissing, NodeFailed, PortTimeout }`；`:17` `NoEngineKey = "Shell.BootFailedNoEngine"`；`:20` `NodeKey = "Shell.BootFailed"`；`:23-29` `KeyFor`：`EngineRootMissing` → `NoEngineKey`，`NodeFailed` / `PortTimeout` → `NodeKey`，`Started` → `""`。
- **`Infrastructure/UpdateCheckService.cs`（新增）**
  - `:26-35` 专用 `HttpClient`（不与 `EngineApi` 的本机客户端共用）；`ResolveApiBase`（`:142-159`）读 `ENGINE_GUI_UPDATE_API_BASE`，合法绝对 http/https 才用并去末尾 `/`，非法回退默认并写一行诊断日志；回环地址禁代理、其余走系统默认代理；`Timeout` 10s 为兜底。
  - `:62-99` `CheckAsync(bool force, CancellationToken ct = default)`：`_inFlight` 单飞（并发/连点复用同一轮）；`!force` 且 30 分钟内复用缓存（含上次失败结果）；`force` 强制新请求；开始时置 `IsChecking=true` 并触发 `Changed`。
  - `:101-139` `RunRoundAsync`：两线 `Task.WhenAll` 并行、一条失败不影响另一条；写 `Snapshot`（`CheckedAt = DateTimeOffset.UtcNow`）、清 `IsChecking`、触发 `Changed`；取消/未预期异常静默兜底。
  - `:162-204` 客户端线：`GET {apiBase}/repos/{owner}/{repo}/releases?per_page=100&page={n}`，非 2xx / 坏 JSON → 该线失败；`:207-248` 引擎线：`.../tags?per_page=100&page={n}`；两线各自 8 秒 `CancellationTokenSource` 整体超时（`:165`、`:210`）。
  - `:252-270` `GetPageAsync`：请求头 `Accept: application/vnd.github+json`、`X-GitHub-Api-Version: 2022-11-28`、`User-Agent: engine-gui-winui/{当前客户端版本}`；**不发送 `Authorization`**；读 `Link` 头判 `rel="next"`。
  - `:273-278` 分页规则：`per_page=100`、最多 5 页；有 `Link` 按 `rel="next"`，无 `Link` 时满 100 条继续、少于 100 条停。
  - `:280-281` `LogFailure` 统一写 `更新检查失败: releases|tags <原因>`（含 `HTTP 404` 等，不命中 `smoke.ps1` 既有失败日志模式）；`:37-58` 公开 `Snapshot` / `IsChecking` / `ShellNoticeDismissed`、`Changed` 事件、`DismissShellNotice()`。
- **`Infrastructure/Services.cs:12`**：新增 `public static UpdateCheckService UpdateCheck { get; } = new();`（进程级单例）。
- `Infrastructure/EngineApi.cs` 未改：`SettingsInfo.EngineVersion` 与 `GetSettingsAsync` 已存在；`packages.lock.json` 未改（无新 NuGet 包）。

### 1.2 关于页版本检查卡片与交互（D-UC-4 / D-UC-5 / D-UC-6）

- **`Views/AboutPage.xaml`**
  - `:7-10` 头注更新：新增版本检查段说明。
  - `:119-194` 信息四行卡与开源五行卡之间新增第三个 `Border Style="{StaticResource SectionBorderStyle}"`；内容 `StackPanel Spacing="8"`；两行版本沿用 `Grid ColumnSpacing="16"` 两列（标签列 `Auto`+`MinWidth="140"`，值列 `*`+`TextWrapping="Wrap"`+`IsTextSelectionEnabled="True"`）。
  - 元素与 AutomationId：段标题 `AboutUpdateHead`（`:125`）、`AboutClientLatestKey`（`:134`）、`AboutClientLatest`（`:139`，初值 `—`）、`AboutEngineLatestKey`（`:152`）、`AboutEngineLatest`（`:157`，初值 `—`）、`AboutUpdateStatus`（`:165`，`HintTextBlockStyle`）、`AboutEngineStatus`（`:168`，默认 `HintTextBlockStyle`、初值 `Collapsed`）、`AboutCheckUpdateBtn`（`:175`，`QuietButtonStyle`）、`AboutUpdateRing`（`:180`，`ProgressRing Width=16 Height=16`，初值 `IsActive=False`+`Collapsed`）、`AboutDownloadUpdateBtn`（`:188`，`AccentButtonStyle`，初值 `Collapsed`）。只引用现有样式键，无新硬编码色/应用级样式。
- **`Views/AboutPage.xaml.cs`**
  - `:21-26` 构造器订阅 `Services.UpdateCheck.Changed`；`:36-40` `Unloaded` 时 `_alive = false` 并退订（页面重建不泄漏）；`:47` `AppVersion` 改用 `UpdateCheckCore.CurrentClientVersion`（与检查比较同源）。
  - `:49-87` `ApplyStrings`：装配 16 键中的文案（`:63-69`）、`AutomationProperties.SetName`（检查/下载按钮与进度环 `PageAbout.Checking`）；`:84-86` 进入/重建时 `RefreshUpdateCheckAsync(force: false)` + `RenderUpdate()` + `LoadEngineInfoAsync()`。
  - `:89-112` `LoadEngineInfoAsync`：成功读到 settings 后 `Shell.NoteSettings(s)`（`:99`，壳层 `ApplyUpdateBar` 由 `CurrentSettings` 取内置引擎版本）；`s.Ok` 为假时 `_engineVersion = null`；异常分支不调 `NoteSettings`、引擎版本按未知处理；两分支均 `_settingsLoaded = true` 后重渲染。
  - `:114-129` `RefreshUpdateCheckAsync`：调用 `CheckAsync(force)`，取消/异常不抛到界面（异常写 `ServerHost.Log`），完成后 `RenderUpdate`。
  - `:132-219` `RenderUpdate` 按 D-UC-6 状态表：
    - 检查中：状态行 `PageAbout.Checking`（`:154`），`CheckBtn.IsEnabled = false`、进度环 `IsActive=true`+`Visible`（`:148-150`），下载按钮隐藏（`:182-190`），引擎状态行 `Collapsed`（`:193-196`），两个最新值保留快照上次值/无则 `—`（`:145-146`）。
    - 客户端线：`ClientNewAvailable` 代入最新与当前（`:161`）、`ClientUpToDate`（`:164`）、`UpdateUnavailable`（`:172`/`:175`，含 `CurrentUnknown` 归类且只记一次诊断日志 `:166-170`）；`UpdateAvailable` 时 `_downloadUrl = PickDownloadUrl(snapshot)`、下载按钮 `Visible`、`AutomationProperties.SetHelpText` 写目标 URL（`:183-185`）。
    - 引擎线：`Behind` 切 `CautionTextBlockStyle` 并代入内置/最新（`:202-203`）；其余切回 `HintTextBlockStyle`（`:206`/`:210`/`:214`），分别显示 `EngineUpToDate` / `EngineVersionUnknown` / `UpdateUnavailable`；settings 未回来前不先报「未知」，引擎状态行暂收起（`:141-142`）。
  - `:220-225` `PickDownloadUrl` 经 `UpdateCheckCore.PickReleaseUrl` 统一生成回退；`:228-232` 「检查更新」按钮强制刷新并防重入；`:235-236` 「下载新版本」经 `NativeLauncher.OpenAsync`（同一出口/协议白名单）。
  - `:74`、`:239-243` 私有 `RepoUrl` 常量移除，仓库/发布/问题反馈链接改引用 `UpdateCheckCore.RepoUrl` / `ReleasesUrl`（AutomationId 不变）。

### 1.3 壳层更新提示条与启动自动检查（D-UC-5 / D-UC-8）

- **`MainWindow.xaml`**：`:68-93` `NavigationView` 内容改为两行 `Grid`（`Auto` 放 `InfoBar x:Name="UpdateBar"`，AutomationId `ShellUpdateBar`，`IsOpen=False`/`Visibility=Collapsed`/`IsClosable=True`/`Severity=Informational`/`Closed="OnUpdateBarClosed"`；`*` 放原 `RootFrame`），`InfoBar.ActionButton` 内 `Button x:Name="UpdateBarBtn"`（AutomationId `ShellUpdateBarBtn`）；`:107-111` `BootErrorBar` 加 `AutomationProperties.AutomationId="BootErrorBar"`。
- **`MainWindow.xaml.cs`**
  - `:10-12` 头注补版本检查与启动失败分因职责；`:28-29` `_updateCheckStarted` / `_closingUpdateBar`。
  - `:67-73` `Closed` 里退订 `Services.UpdateCheck.Changed`（`:70`）。
  - `:250-260` `WireShell`：订阅 `Shell.SettingsChanged` → `ApplyUpdateBar`、`Services.UpdateCheck.Changed` → `ApplyUpdateBar`（经 `UiWrite`）。
  - `:344` `ApplyShellStrings` 把 `BootErrorBar.Message` 从写死 `Shell.BootFailed` 改为 `S(Services.Shell.BootFailureKey)`（`:344`）；`:350` 语言切换时重算更新提示条（用当前语言与缓存快照）。
  - `:355-387` `ApplyUpdateBar`：已关闭（`ShellNoticeDismissed`）保持隐藏；客户端有新版本 → `Informational` + `Shell.UpdateAvailable`（`:368-372`）；否则内置引擎落后且能读到内置版本 → `Warning` + `Shell.EngineBehind`（`:379-383`）；否则隐藏。按钮内容 `Shell.ViewAbout` 并同步 `AutomationProperties.SetName`。
  - `:389-407` `ShowUpdateBar` / `HideUpdateBar`（程序化开关用 `_closingUpdateBar` 防误置「用户已关闭」）；`:409-414` `OnUpdateBarClosed` → `DismissShellNotice()` + 收起；`:416` `OnUpdateBarAction` → `NavigateTo(NavigationRegistry.AboutTag)`。
  - `:501-512` 启动失败分支打开 `BootErrorBar` 前显式重设 `BootErrorBar.Message = S(Services.Shell.BootFailureKey)`（`:508`），语言切换再经 `ApplyShellStrings` 按原因重取。
  - `:524-539` `FinalizeBootUi` 在 `_bootReady` 后只触发一次 `StartupUpdateCheckAsync`（`_updateCheckStarted` 守卫，重试定时器不重复请求）；`:543-559` 后台 `CheckAsync(force:false)` 不阻塞启动，取消/异常静默，完成后 `UiWrite(ApplyUpdateBar)`。

### 1.4 启动失败按原因区分（D-UC-10）

- **`Infrastructure/ServerHost.cs`**：`:47` `EnsureServerAsync` 返回类型改为 `Task<ServerStartResult>`；`:57-61` `server.js` 缺失 → `EngineRootMissing`（日志补「发布闭包损坏，或直接运行了构建输出目录？」）；`:73-82` `node` spawn 抛异常 → `NodeFailed`；`:92-103` `WaitPortAsync` 20s 超时 → `PortTimeout`（轮询 150ms/20s 不变）；端口占用复用与成功 → `Started`（`:49-53`、`:96`）。
- **`ViewModels/ShellViewModel.cs`**：`:24-26` 新增 `[ObservableProperty] public partial string BootFailureKey { get; set; }`；`:50` 构造器初始化为 `BootFailure.NodeKey`；`:62-84` `BootAsync` 非 `Started` 时 `BootFailureKey = BootFailure.KeyFor(result)` 并按该键取当前语言文案置 Failed（替换写死 `Shell.BootFailed`）。
- 文案沿用/新增见 1.5：缺 `engine-root` 用 `Shell.BootFailedNoEngine`；缺 node / 端口超时保留原 `Shell.BootFailed` 中英原句不动。

### 1.5 双语串表与白名单（D-UC-7）

- **`Strings/zh-CN/Resources.json:509-524`** 与 **`Strings/en-US/Resources.json:509-524`**：按 D-UC-7 表逐字追加 16 键（`PageAbout.UpdateTitle / ClientLatest / EngineLatest / CheckBtn / Checking / ClientUpToDate / ClientNewAvailable / EngineUpToDate / EngineBehind / UpdateUnavailable / EngineVersionUnknown / UpdateDownload` + `Shell.UpdateAvailable / EngineBehind / ViewAbout / BootFailedNoEngine`），键集 507 → 523 成对；4 条带占位符键 zh/en 均为 `{n1}`/`{n2}` 且序号连续；en 值无 CJK/全角/禁用术语，括号/冒号/em dash 空格规则满足泄漏扫描 `LeakWhy`。
- **`tools/check-res-keys.mjs:185-201`**：在 `ZH_NATIVE_ONLY` 追加 16 条，理由均逐字为 `engine-gui-update-check 00-decisions D-UC-7（原生独有，Vue 本轮不改）`；`KEY_PREFIX`（`:305`）已含 `PageAbout` / `Shell`，无需改前缀；`EN_OVERRIDES` 未动。
- 新代码中中文只出现在串表与诊断日志（诊断日志都在 `ServerHost.Log(...)`/`LogFailure` 的 `Log(` 行内），R9 通过；XAML 新内容仅注释含中文。

### 1.6 README（D-UC-14 的 WinUI README 部分）

- `engine/gui-winui/README.md:7` 设计清单补本模块；`:21` 工程结构加 `EngineGuiWinUI.csproj`（版本真源同时是更新检查比较基准）；`:24-25` `ServerHost.cs` 行补启动失败分因；`:46-50` 结构加 `UpdateCheckCore.cs` / `BootFailure.cs` / `UpdateCheckService.cs`；`:59` `Services.cs` 取用点补 `UpdateCheckService`；`:83` `MainWindow` 行补顶部更新提示条 `UpdateBar`；`:89-91` `AboutPage` 行补版本检查段；`:173-177` 「构建与发布」补构建输出 `bin/` 不带 `engine-root` 的提示与 `ENGINE_GUI_UPDATE_API_BASE` 测试用变量说明；`:273-275` CI 节已知取舍改为指向 `RELEASING.md` 的 `engine-root` 闭包硬约定；`:297-300` 「壳生命周期」写明三种失败与两类文案、20s 轮询不变；`:313-314` 「本地化」补 16 新键进 `ZH_NATIVE_ONLY`（Vue 本轮不改）。
- 冒烟说明中的第九期 UC 行表 / `--uconly` / 本地 stub 描述与 `Program.cs`、`smoke-ui.ps1` 的改动同属第二步，未在本步改。

## 2. 设计条款对照自检（第一步范围）

- **D-UC-2 / D-UC-3 / D-UC-9**：版本真源（程序集 `Major.Minor.Build` + `GET /api/settings` 的 `EngineVersion`）、严格三段解析与数值比较、snake_case DTO 显式 `[JsonPropertyName]` 与 `TryParse*` 显式映射、两线并行 8s 超时 + 分页 ≤5 + 静默分类、内存快照与 `Freshness`，均已按条款落地（1.1）。
- **D-UC-4 / D-UC-5**：仓库常量与下载 URL 统一由 `UpdateCheckCore` 生成，`RepoUrl` 私有常量已迁出；启动自动查一次、关于页 `force:false` 按 30 分钟缓存、手动 `force:true` 单飞防重入、`NoteSettings` 回填与 `SettingsChanged` 联动均已接好（1.1–1.3）。
- **D-UC-6**：卡片位置/布局/10 个新增 AutomationId/各态文案与样式切换/下载按钮可见性与 `HelpText`/进度环与按钮禁用均已落地；引擎 `Behind` 切 `CautionTextBlockStyle`、其余 `HintTextBlockStyle`；不新增硬编码色或应用级样式（1.2）。
- **D-UC-7**：16 键中英逐字、白名单出处、`523 键成对 · 14 条规则通过`（1.5）。
- **D-UC-8**：壳层 `UpdateBar`（Informational 客户端新版本优先 / Warning 引擎落后 / 可关闭本次会话记住 / 「查看」进关于页 / 语言切换重算）已落地（1.3）。
- **D-UC-10**：`ServerStartResult` 枚举 + `BootFailure.KeyFor` + `ShellViewModel.BootFailureKey` + `MainWindow` 失败分支/语言切换重取文案，缺 engine-root 用新键，缺 node/超时保留原键原句（1.4）。
- **ER-05**：GitHub 请求匿名（无 `Authorization`）、不存凭据、不写设置/本地缓存文件；代码与记录不含真实令牌/账号/仓库地址。**ER-04**：16 条新文案照 D-UC-7 逐字定稿，未新造文案。

## 3. 自验（第一步）

| 命令 | 结果 |
|------|------|
| `"C:/Program Files/dotnet/dotnet.exe" restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` | 退出码 0（`已还原 EngineGuiWinUI.csproj`，`packages.lock.json` 未变） |
| `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 退出码 0；`已成功生成。 0 个警告 0 个错误`（`EngineGuiWinUI -> …\EngineGuiWinUI.dll`） |
| `node engine/gui-winui/tools/check-res-keys.mjs` | 退出码 0；`双语串表校验通过（v2）：523 键成对 · 14 条规则通过`（含 R7/R8/R9 与 R5 白名单无冗余） |
| `cd engine/gui && npm test` | 退出码 0；`tests 101 / pass 101 / fail 0` |
| `cd engine/cli && node --test` | 退出码 0；`tests 102 / pass 102 / fail 0` |
| 临时目录（仓库外）新建控制台工程链接编译 `UpdateCheckCore.cs` + `BootFailure.cs` 跑 UC-01 同口径纯函数断言（正反例解析/比较/过滤/取大/URL 回退/两线各态/`KeyFor`/snake_case 解析/坏 JSON） | `ALL PURE CHECKS PASS`，退出码 0（临时工程已删，未进仓库；非第二步冒烟驱动的正式断言） |

第一步阶段未运行 `tools/smoke.ps1`、`tools/smoke-ui.ps1`（当时未加 UC 段/stub/`--uconly`）；第二步已补跑，结果见 §6。

## 4. 第二步范围回顾（已完成，详见 §5–§8）

- `tools/smoke-ui/SmokeUi.csproj` 链接 `UpdateCheckCore.cs` / `BootFailure.cs`（D-UC-9 第 6 条）。
- `tools/smoke-ui/Program.cs`：`--uconly`、UC-01…UC-15 行表、本地 `HttpListener` stub、`StartShell` 默认注入 `ENGINE_GUI_UPDATE_API_BASE`、启动失败夹具（UC-13/UC-14）与收尾（UC-15）。
- `tools/smoke-ui.ps1` 加 `-UcOnly`；WinUI README 补第九期 UC 说明与 stub/环境变量行。
- D-UC-13 反向验证逐条红绿记录与全量 `smoke.ps1` / `smoke-ui.ps1` 实跑结果。

## 5. 第二步落地证据（文件:行）

### 5.1 `tools/smoke-ui/Program.cs`：UC 段、stub 与 `--uconly`（D-UC-9 第 6 条 / D-UC-12）

- **头注**：`:196-211` 第九期 UC 段说明（段开关、stub 默认 404 与 `ENGINE_GUI_UPDATE_API_BASE` 注入、UC-01 纯函数、UC-02…UC-10 各态、UC-11/12 重启段、UC-13/14 启动失败夹具与独立端口/Mutex、UC-15 收尾、UC-05 因关闭标志按会话记忆而重启壳一次、段首窗口尺寸）。
- **`--uconly` 与 Main 预置**：`:291` `_ucOnly` 字段；`ParseArgs` `:1429` 认 `--uconly`；Main `:355-367` 预写隔离 home 的 `onboarded=true` + `defaultParentDir=<home>\uc-projects` + `lang=zh-CN`；`:371` 读 `EngineGuiWinUI.csproj` 的 `<Version>` 作当前客户端版本夹具（`UcReadCsprojVersion` `:12076-12087`）；`:374` 在第一次 `StartShell()` 前 `UpdateStub.Start()`（失败即退出码 1），`:383` 打印 stub 地址；Main finally `:400` 停 stub（任何退出路径不留监听）。
- **`RunAssertions` 分发**：`:548-553` `_ucOnly` 直接 `RunUCSegments(...)` 后返回（跳过前面各期）；`:992` 全量跑在 `RunOSSegments` 之后追加 `RunUCSegments`。
- **`StartShell` 泛化** `:1463-1509`：签名加可选 `exe/port/mutex/temp/extraEnv`（既有调用不变）；默认把 `UpdateCheckCore.ApiBaseEnvVar`（`ENGINE_GUI_UPDATE_API_BASE`）写成 `UpdateStub.BaseUrl`（`:1482-1484`，`ShellDebugger` 分支经同一 `psi.EnvironmentVariables` 字典 `:1495-1501` 自然覆盖）；`:1487-1494` 额外环境变量覆盖（UC-14 的 `PATH`）；`PortBusy(port)` / `WaitPortFree(port)` 参数化（`:1441-1461`）。`StopShell`/`KillShell` 仍只按 PID 结束。
- **UC 行表与段体**：`:12052-12056` `UCRows` UC-01…UC-15；`:12042-12050` 段头注释；`:12271-12312` `RunUCSegments`（段首守卫、14 个 `Guard`、未走到 `Done` 的行补失败、小结）。各行函数：
  - UC-01 `SegUc01` `:12314-12425`：正反例解析、比较、snake_case 载荷解析（`[JsonPropertyName]` 映射）/坏 JSON/根非对象/字段类型不符、过滤取大与 `published_at` 同版本取舍、`SelectLatestEngineTag`、`PickReleaseUrl`、`EvaluateClient/Engine` 各态、`BootFailure.KeyFor`、`Freshness=30min`；同时登记 `_ucOrigLang` 与真实用户 settings 快照（UC-15 隔离核对用）。
  - UC-02 `SegUc02` `:12427-12476`：stub 404 重启壳（stub 请求清零 + 隔离日志偏移采集）→ 列表就绪 → 启动检查 2 次请求且 `ShellUpdateBar` 不在树 → 进关于页验三键名/两行 `—`/两线 `UpdateUnavailable`/检查钮可用/下载钮不在/无对话框/两请求 headers（UA 前缀 `engine-gui-winui/`、无 `Authorization`）→ 切页再进关于页请求仍 2（缓存）→ 日志新增含 `更新检查失败` 与 `404`。
  - UC-03 `SegUc03` `:12478-12501`：stub `UpToDate` → 点检查 → 两线 UpToDate、最新值 = 当前客户端（csproj 版本）/当前引擎（`settings.engineVersion`）、无下载钮、无壳层条、请求 +2；`AboutClientVer` = csproj 版本夹具。
  - UC-04 `SegUc04` `:12503-12537`：stub `NewClient`（含 `client-v9.9.10` prerelease / `client-v9.9.11` draft / `client-latest` / `client-v0.0.1` 干扰项）→ 9.9.9 选中、状态/下载钮名/`HelpText`=9.9.9 的 `html_url`、引擎 UpToDate、`ShellUpdateBar` 消息 `Shell.UpdateAvailable`+按钮 `Shell.ViewAbout`、请求 +2；点 InfoBar `CloseButton` 后条消失、切项目页再回关于页条不再自动弹出且仍命中缓存。
  - UC-05 `SegUc05` `:12539-12575`：UC-04 关闭提示条后重启壳（新会话，D-UC-8 关闭标志按会话记忆）→ stub `EngineBehind`（当前客户端正式版 + `v9.9.9`/`v9.9.10-rc.1`）→ 引擎 9.9.9、ClientUpToDate、无下载钮、`ShellUpdateBar` = `Shell.EngineBehind`；切项目页后点 `ShellUpdateBarBtn` → 关于页 `AboutClientVer` 在树。
  - UC-06 `SegUc06` `:12577-12603`：stub `BothNew`（releases 9.9.9 / tags 10.0.0）→ 两线状态同时显示、下载钮在树、壳层条优先 `Shell.UpdateAvailable`、请求 +2。
  - UC-07 `SegUc07` `:12605-12634`：stub `Paginated`（第 1 页 100 条无效 + `Link: rel="next"`，第 2 页 8.8.8 / 8.8.9）→ 最新值 8.8.8 / 8.8.9；按查询参数精确断言 stub 收到两线 `page=1` 与 `page=2` 且 `per_page=100`、本轮 4 个请求（`UcQueryIs` `:12254-12263`）。
  - UC-08 `SegUc08` `:12636-12665`：stub `Slow`（延迟 3000ms）→ 点检查后状态 `PageAbout.Checking`、按钮禁用、`AboutUpdateRing` 在树且可见（实测 UIA 暴露，未走「不覆盖」分支）；期间重复 `Invoke` 不新增请求；结束后两线 UpToDate、按钮恢复、请求只 +2、环退出可见树。
  - UC-09 `SegUc09` `:12667-12711`：① `PartialFail`（releases 403 + `x-ratelimit-remaining: 0`，tags 正常 `v9.9.9`）→ 客户端 UpdateUnavailable、引擎 EngineBehind，日志含 `releases HTTP 403`；② `BadJsonThen500`（releases 200 非 JSON，tags 500）→ 两线 UpdateUnavailable、最新值 `—`、下载钮与 `ShellUpdateBar` 不在、无弹窗、按钮恢复、请求 +2、日志含 `releases bad-json` 与 `tags HTTP 500`。
  - UC-10 `SegUc10` `:12713-12733`：`FallbackEmptyUrl` / `FallbackHttpUrl` 两态 → 下载钮 `HelpText` = `UpdateCheckCore.ReleasesUrl`（不点按钮）；合法 https 的 `HelpText` = stub URL 已在 UC-04 覆盖。
  - UC-11 `SegUc11` `:12735-12761`：stub 先设 `NewClient`、清请求后重启壳，未打开关于页时 `ShellUpdateBar` 自动上屏 `Shell.UpdateAvailable`、启动请求 = 2；点 `ShellUpdateBarBtn` 进关于页状态与最新值已填充、请求次数仍 2。
  - UC-12 `SegUc12` `:12763-12815`：PUT `lang=en` 后重启（stub `ClientNewAndEngineBehind`）→ 关于页标题/两键名/两行状态/下载钮与检查钮 en 逐字、壳层条 en `Shell.UpdateAvailable`、请求仍 2；`ScanLeaksPage` / `ScanOutOfBoundsPage` 对关于页命中均 0（计数增量断言）；设置页点 `SettingsLangZhBtn` 切回中文并回读 `lang=zh-CN`。
  - UC-13 `SegUc13` `:12817-12876`：停止主壳 → `UcCopyDir`（robocopy `/E`，`:12147-12164`）把发布目录复制到 `<tmp>\uc-boot\publish-copy` → 把副本 `engine-root` 改名移开（等价去掉，供 UC-13；UC-14 再还原）→ 从 47793–47799 挑空闲端口（`UcPickFreePort` `:12137-12145`，避开主端口）与独立 Mutex `_mutex + "-uc13"`、隔离 HOME/TEMP 启动副本 exe → `BootErrorBar` 消息 = zh `Shell.BootFailedNoEngine`、原 `Shell.BootFailed` 与 `Node.js` 文本不在任何 UIA 文本里、隔离日志含 `server.js 缺失` → `StopShell()` 按 PID 结束并确认退出、还原 `engine-root`。
  - UC-14 `SegUc14` `:12878-12923`：保留 `engine-root` 的副本 + 隔离空 `PATH` 目录 + 独立端口/Mutex/HOME/TEMP → `BootErrorBar` 消息 = zh `Shell.BootFailed`（原 Node 文案）、`Shell.BootFailedNoEngine` 不在树上、隔离日志含 `server spawn 失败` → 按 PID 结束。
  - UC-15 `SegUc15` `:12925-12960`：`StopShell()`、`UpdateStub.Stop()` 并确认已停；按 `_ucSpawnedPids`（`:12058`，每次 `UcStartShell` 追加）逐个 PID 核对已退出；删除 `<tmp>\uc-boot` 并确认不存在；读隔离 `settings.json` 的 `lang` = UC-01 捕获的原值（UC-12 已在服务端回读 `zh-CN`）；隔离家目录 `settings.json` 存在；真实用户 `settings.json` SHA-256 与 UC-01 快照一致；发布目录未写 `.ai-project-engine`。
- **本地 stub** `UpdateStub` `:12984-13227`：`HttpListener` 监听 `127.0.0.1` 系统分配端口（TcpListener `listen(0)` 取空闲端口）；只响应 `/repos/<owner>/<repo>/releases` 与 `/tags`（路径由 `UpdateCheckCore.RepoUrl` 推出）；12 种 Mode（NotFound 默认 / UpToDate / NewClient / EngineBehind / BothNew / ClientNewAndEngineBehind / Paginated / Slow / PartialFail / BadJsonThen500 / FallbackEmptyUrl / FallbackHttpUrl）；记录每次请求（方法/路径/查询串/UA/是否带 Authorization/Accept/API 版本），提供 `Count` / `Snapshot` / `Reset` / `SetMode`；失败状态与 `Link` 头按 D-UC-12 构造；成功载荷用中性示例版本（9.9.9 / 10.0.0 / 8.8.8 / 8.8.9）与 `example.com` URL。
- **泄漏扫描数据豁免**：`LeakDataIds` `:9253-9255` 追加 `AboutClientLatest`、`AboutEngineLatest`（版本号=运行时数据）；状态行/壳层条名字是文案，不豁免；`LeakWhy` 未改（16 条 en 文案与壳层 en 文案均符合既有 L1/L2 启发式，无新豁免）。
- **通过语** `:412` 追加「版本检查与启动失败分因（UC-01…UC-15 …）」。
- **`tools/smoke-ui/SmokeUi.csproj:21-26`**：链接 `..\..\Infrastructure\UpdateCheckCore.cs` 与 `BootFailure.cs`（dev-only 驱动工程，不进发布闭包）。
- **`tools/smoke-ui.ps1`**：`:8-14` 用法与 `[switch]$UcOnly`；`:52-62` 以数组组装 `dotnet run` 参数，`-UcOnly` 时追加 `--uconly`（其余参数次序不变）。
- **`engine/gui-winui/README.md`**：`:150` 行表单一事实源补 `UCRows`；`:166-178` 第九期 UC 段说明（UC-01…UC-15、stub 默认 404、`ENGINE_GUI_UPDATE_API_BASE`、`--uconly` / `-UcOnly`、启动失败夹具与收尾、指向本记录）；`:180` 命令补 `[-UcOnly]`。

### 5.2 与设计的实现差异（如实登记）

- **UC-02 重启壳**：按 D-UC-12 行文「启动隔离壳」在 UC-02 开头停止并重启隔离壳、清零 stub 请求记录，使「启动检查 2 次请求 / 30 分钟内再进仍 2 次」在 `--uconly` 与全量跑里都不依赖前序段的缓存状态。
- **UC-05 重启壳一次**：D-UC-8 的「本次会话已关闭提示条」是进程内存标志，UC-04 关闭后同一会话不再弹条（这正是 UC-04 断言），因此 UC-05 在新会话（`StopShell` + `StartShell`）验引擎落后的 Warning 条；D-UC-12 第 3 条「一只壳上测完各态」在「关闭提示条」与「再弹条」不可兼得，故仅此一处重启，已在 Program.cs 头注与本节登记。
- **UC-13/14 端口与副本**：端口从 47793–47799 内确认空闲的端口选取（遵守环境纪律：临时实例用系统分配端口或 47793–47799 空闲端口；且失败夹具必须用空闲端口，否则 `ServerHost` 的「端口占用即复用」会让它误判成功）；副本只复制一次（`<tmp>\uc-boot\publish-copy`），UC-13 把 `engine-root` 改名移开、UC-14 前还原，与「robocopy /XD engine-root 另复制一份」等价且省一次 215MB 复制。Mutex 用 `_mutex + "-uc13"` / `"-uc14"`，与主壳及彼此独立；结束时只按记下的 PID（`StopShell` → `taskkill /F /T /PID`）结束。
- **UC-13/14 期望文案为 zh**：失败发生在读服务端 settings 之前（`BootAsync` 先启动服务），`LocalizationService.CurrentLang=auto` 按本机系统显示语言归一；本机系统语言 `zh-CN`（`Get-UICulture`/`Get-Culture` 实读），故按 zh 串表值断言（与 D-UC-12 一致）。
- **UC-08 进度环**：`AboutUpdateRing`（ProgressRing）在 UIA 树可见（`FindId` 非空且 `IsOffscreen=false`），已作为断言覆盖，未触发设计预留的「UIA 不暴露→登记不覆盖」分支。
- **UC-12 泄漏/越界扫描**：用 `_leakHits`/`_outHits` 的增量判断本页命中 0（P6 段全量跑时已在 P6 收尾汇总过前段扫描，追加 UC 扫描不影响 P6 行）；`--uconly` 下同样独立成立。

## 6. 自验（第二步，均为本轮实跑）

| 命令 | 结果 |
|------|------|
| `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 退出码 0；`已成功生成。 0 个警告 0 个错误` |
| `node engine/gui-winui/tools/check-res-keys.mjs` | 退出码 0；`双语串表校验通过（v2）：523 键成对 · 14 条规则通过` |
| `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1`（独立 WorkDir） | 退出码 0；隔离发布（215.1 MB）/端口 47799/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言全部成立（`[ok]` 项含 `settings.source=auto`、`effectiveRoot==engine-root`、`settings.ok=true`、`onboarded=false`、真实 settings 未触碰、node 强杀后 ≤5s 回收、壳日志无失败类行） |
| `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（全量，独立 WorkDir） | 退出码 0；`310 [ok] / 0 [FAIL]`；分段：`P6 段结束：34 行，过 34，败 0`、`PM 段结束：29 行，过 26，败 0，不覆盖 3`（PM-27…29 既有可选桩项）、`OS 段结束：30 行，过 30，败 0`、`UC 段结束：15 行，过 15，败 0，用时 45s`；UC-12 两项扫描 `0 处命中` |
| `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -UcOnly`（独立 WorkDir） | 退出码 0；`UC 段结束：15 行，过 15，败 0，用时 46s`；`[FAIL]` 0 行 |
| 驱动工程 `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` | 退出码 0；0 错误（2 条既有 CS8604 可空警告，来自原 F-RC 段的 `MoveShellWindowOffScreen(_shell)` 调用，不在本步新增代码内） |
| 结束核对 | `47793–47799` 全部空闲；各脚本自身按 PID 收尾；UC-15 核对本段启动壳 PID 全部退出、`<tmp>\uc-boot` 已删；真实用户 `~/.ai-project-engine/settings.json` 哈希不变。全量跑之后驱动里仅删除了一个未使用的私有方法 `UcInfoBarMessage`（行为不变），随后 `-UcOnly` 已按最终文件复跑 15/15、`smoke.ps1` 复跑 exit 0、主工程构建 0 警 0 错 |

## 7. 反向验证（D-UC-13，逐条「埋坏 → 跑 → 改回 → 复绿」）

做法：产品文件先备份到仓库外临时目录，按条注入故障后用 `smoke-ui.ps1 -UcOnly`（重新 publish + 构建驱动）跑；读取失败行后 `cp` 还原备份并用 `cmp` 确认逐字节一致；末条之后重跑全量 `smoke-ui.ps1`（310 ok / 0 FAIL）与 `smoke-ui.ps1 -UcOnly`（15/15）复绿。下表「实测红行」为驱动打印 `[FAIL]` 的行集合。

| # | D-UC-13 对象 / 注入 | 实测红行 | 其余行 / 备注 |
|---|----------------------|----------|----------------|
| 1 | 旧构建跑新驱动：`git archive HEAD` 提取到仓库外临时目录并 `dotnet publish`，用新驱动 `--uconly` 跑旧发布目录 | `UC-02`（`Count=0`、`AboutUpdateHead/Key/Latest/Status/Btn` 等新 AutomationId 全缺）；`UC-03`…`UC-15` 记为未执行（UC-02 关于页未打开即中止） | `UC-01` 绿（链接编译的新纯函数不依赖旧壳）；既有 A–H/P2–P6/PM/OS 行绿由本轮全量跑证明（310 ok / 0 FAIL） |
| 2a | 版本比较字面 `>`→`!= 0`（`EvaluateClient` + `EvaluateEngine`） | `UC-01`（「小于 → UpToDate」子断言） | 14 绿；**`UC-03`/`UC-05` 仍绿**——与 D-UC-13 预期不符：`CompareTo != 0` 在等于时仍为 0，不会把相等当新版本（如实记录设计预期偏差） |
| 2b | 复现设计预期的「相等也当有新版本」：只在 `EvaluateClient` 把 `> 0` 改为 `>= 0` | `UC-01`、`UC-03`、`UC-05`（`ClientUpToDate` 期望变 `UpdateAvailable`），另 `UC-08`（慢检查以等于当前版本为终态） | 11 绿；设计目标行 UC-01/03/05 命中，UC-08 是同一等值分支的正常连带 |
| 3 | 去掉 `SelectLatestClientRelease` 的 `Draft/Prerelease` 过滤 | `UC-01`（过滤取大断言）、`UC-04`（最新值变 9.9.11 等）、`UC-11`（同为 NewClient 夹具，最新值/提示不符） | 12 绿；设计列出的 UC-01/UC-04 命中，UC-11 连带命中 |
| 4a | 只看第 1 页（`ShouldContinue` 恒 false，漏翻页） | `UC-07` | 14 绿（与设计预期一致） |
| 4b | 跳过 tags 请求（`CheckEngineLineAsync` 直接返回 Failed） | `UC-02`…`UC-12`（11 行） | 绿 4 行（UC-01/UC-13/UC-14/UC-15）；设计预期 UC-05/06/07 红命中，其余因各状态行/两请求数断言同受引擎线影响而连带红 |
| 5 | 不显示引擎落后提示（`EvaluateEngine` 把 Behind 映射为 UpToDate） | `UC-01`、`UC-05`、`UC-06`、`UC-07`、`UC-09`、`UC-12` | 9 绿；设计预期 UC-05/06/09① 红命中，另 UC-01/07/12 含引擎落后断言连带红 |
| 6a | 壳层提示条不出现（`ApplyUpdateBar` 直接 `HideUpdateBar(); return;`） | `UC-04`（含关闭断言）、`UC-05`（含跳转断言）、`UC-06`、`UC-11`、`UC-12` | 10 绿 |
| 6b | 提示条按钮不导航（`OnUpdateBarAction` 空实现） | `UC-05`、`UC-11`（UC-11 也点 `ShellUpdateBarBtn` 进关于页） | 13 绿 |
| 6c | 提示条关不掉（`DismissShellNotice` 空实现） | `UC-04` | 14 绿 |
| 7 | 失败不静默（`ApplyUpdateBar` 在快照有失败线时打开 Error `InfoBar`） | `UC-02`、`UC-09` | 13 绿 |
| 8 | 缓存失效（`Freshness = TimeSpan.Zero`，每次重查） | `UC-01`、`UC-02`、`UC-04`、`UC-11`、`UC-12` | 10 绿；设计预期 UC-02/11 红命中，UC-04/12 因缓存复用断言连带红，UC-01 因 `Freshness=30min` 断言连带红 |
| 9 | `ENGINE_GUI_UPDATE_API_BASE` 不生效（`ResolveApiBase` 忽略环境变量、回默认地址） | `UC-02`…`UC-12`（11 行） | 绿 4 行（UC-01/UC-13/UC-14/UC-15）；与设计预期一致 |
| 10 | 启动失败退回旧文案（修复前行为：`ShellViewModel` 恒用 `BootFailure.NodeKey`，不经 `KeyFor`） | `UC-13`（显示 Node 文案而非 `Shell.BootFailedNoEngine`） | 14 绿（`UC-14` 保持绿，与设计预期一致）。注：用源码层旧行为注入验证，而非旧发布产物——旧产物因 #1 在 UC-02 即中止，到不了 UC-13/14 |
| 11 | Node 失败错误映射到缺引擎文案（`BootFailure.KeyFor(NodeFailed)` 改回 `NoEngineKey`） | `UC-01`（映射断言）、`UC-14` | 13 绿（`UC-13` 保持绿，与设计预期一致） |
| 12a | 串表白名单：删除 `ZH_NATIVE_ONLY` 的 `PageAbout.UpdateTitle` | `node check-res-keys.mjs` exit 1：`[R5] zh 值在 Vue 字典里找不到且未列 ZH_NATIVE_ONLY: PageAbout.UpdateTitle (版本检查)` | 还原后复跑 exit 0 |
| 12b | en 文案回归：`PageAbout.UpdateTitle` en 值加 CJK | exit 1：`[R4] en 含 CJK: PageAbout.UpdateTitle (Update check 版本)` | 还原后复跑 exit 0 |
| 12c | `.cs` 中文界面字面量：`AboutPage.xaml.cs` 加 `var probe = "中文硬编码";` | exit 1：`[R9] Views/AboutPage.xaml.cs:237: "var probe = \"中文硬编码\";"` | 还原后复跑 exit 0 |
| 12d | 删一个引用点：去掉 `UpdateHead.Text = S("PageAbout.UpdateTitle");` | exit 1：`[R8] 死键（工程内零引用）: PageAbout.UpdateTitle` | 还原后复跑 exit 0（523 键成对 · 14 条规则通过） |

所有注入均已还原（备份文件 `cmp` 一致；`git status` 只含本模块应改文件），随后末次 `--uconly`（15/15）、全量 `smoke-ui.ps1`（310 ok / 0 FAIL）、`smoke.ps1`（exit 0）、主工程 `dotnet build -c Release`（0 警 0 错）、`check-res-keys.mjs`（exit 0）均复绿。

## 8. 没做到的事 / 未验证项（如实登记）

- **下载按钮未点开真实浏览器**：按 D-UC-12 UC-10 明确不点按钮，只断言 `HelpText` 目标 URL（合法 https / 空 / http 回退三态）；`NativeLauncher.OpenAsync` 的真实系统浏览器拉起属真机验收项，本轮未做。
- **端口超时的 20s 慢路径**：UC-14 只覆盖 `NodeFailed` 的启动失败页（PATH=隔离空目录）；`PortTimeout` → `Shell.BootFailed` 由 UC-01 `BootFailure.KeyFor` 纯函数断言覆盖，未另跑 20 秒慢路径（与 D-UC-12 口径一致）。
- **真机手工点击/视觉走查**：全部断言走 UIA 模式（与既有 smoke-ui 同口径），未另做人工界面视觉与真实鼠标复验；UIA Invoke 与真实鼠标的差异按既有真机清单覆盖。
- **全量跑里的既有不覆盖项**：PM-27…PM-29（可选桩项）仍按既有设计记 3 行「不覆盖」，不是本模块引入；UC 段无「不覆盖」项。
- **文档分工边界**：`RELEASING.md`、根 README、`engine/manual/04-workbench.md` / `08-maintenance.md` 属「同步文档」步骤，本步按任务归属未动；`engine/INDEX.md` 由主会话维护未动；`engine/gui/**`、`engine/cli/**`、`profiles/**`、`.claude/**` 未动。`tools/smoke.ps1` 未改（回归通过）。
- **驱动工程 2 条既有 CS8604 警告**：来自原 F-RC 段的 `MoveShellWindowOffScreen(_shell)` 调用（`Program.cs:852`、`:947`），不在本步新增代码内；主工程构建仍 0 警 0 错。

## 9. Gate 2 W-1 修复（2026-12-21）

- **根因**：`JsonSerializer.Deserialize<List<GitHubReleaseDto>>("[null]")` / `List<GitHubTagDto>` 会返回含 `null` 元素的列表；两个解析纯函数的 `foreach` 直接取 `d.TagName` / `d.Name`，在合法 JSON 数组 `[null]` 上抛 `NullReferenceException`，与 `TryParse*` 头注「任意坏输入返回 false，不抛」口径不一致（Gate 2 报告 `02-gate2-report.md` §9 W-1 与 §0 实跑记录）。
- **修复**（`engine/gui-winui/Infrastructure/UpdateCheckCore.cs`）：`TryParseReleasesJson` 的 `foreach` 内 `:154` 与 `TryParseTagsJson` 的 `foreach` 内 `:178` 加 `if (d is null) continue;`，跳过数组里的 `null` 元素；XML 文档 `:142`、`:166` 同步注明「数组里的 null 元素跳过」。`[null]` 两函数均返回 `true` 且输出空列表（跳过 null，不抛）。
- **回归断言**（`engine/gui-winui/tools/smoke-ui/Program.cs:12363-12381`，UC-01 坏 JSON 断言组之后）：
  - `TryParseReleasesJson("[null]")` 跳过 null 元素不抛（`true` + 空列表，`:12368-12372`）。
  - `TryParseTagsJson("[null]")` 跳过 null 元素不抛（`true` + 空列表，`:12377-12381`）。
  - 两例各自 `try/catch`，异常类型写进失败详情（`Guard` 之外也能看出是「抛出」）。
- **构建告警清理（同文件 Program.cs，行为不变）**：`SmokeUi.csproj` 全量重建暴露原 F-RC 段两处既有 CS8604 警告（`MoveShellWindowOffScreen(_shell)`，实参为 `Process?`），为满足本次「tools/smoke-ui/SmokeUi.csproj 0 警 0 错」要求，在 `Program.cs:852`、`:947` 改为 `MoveShellWindowOffScreen(_shell!)`（与 `:777` 既有写法一致，不改运行逻辑）；未新增/删减断言。
- **自验（本轮实跑）**：
  - `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo --no-incremental` → 退出码 0；`已成功生成。 0 个警告 0 个错误`。
  - `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release --nologo --no-incremental` → 退出码 0；`已成功生成。 0 个警告 0 个错误`。
  - `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -UcOnly -WorkDir <独立临时目录>` → 退出码 0；`[ok] [UC-01] …`；`UC 段结束：15 行，过 15，败 0，用时 44s`；`[FAIL]` 0 行；结束后端口 47793–47799 全部空闲、临时目录已清理。
  - `node engine/gui-winui/tools/check-res-keys.mjs` → 退出码 0；`双语串表校验通过（v2）：523 键成对 · 14 条规则通过`（顺手复跑）。
- **本轮未跑**：全量 `smoke-ui.ps1` 与 `smoke.ps1`（W-1 改动不涉及界面/服务端；任务要求「能跑就跑一遍 UC 段」，全量由返回后脚本门禁重跑）。改动范围仅 `UpdateCheckCore.cs`、`tools/smoke-ui/Program.cs` 与本记录。
