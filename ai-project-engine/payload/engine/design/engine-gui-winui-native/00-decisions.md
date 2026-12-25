# engine-gui Windows 原生客户端第一期 — 00 决策记录（D-WN-1~11）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-12-10 |
| 形态 | 短决策文档（原生客户端重写第一期：全原生 XAML 窗口骨架 + 项目列表 + 添加已有项目 + 设置 + 关于） |
| 输入 | D0 需求澄清摘要（六期分期、保留 Node 引擎后端只调接口、过渡期保留 Tauri+Vue、WARN/FAIL 关口口径）+ 上轮三缺陷根治 mandate |
| 路线总纲 | 同目录 `00-roadmap.md`（P1~P6 分期、图表/Markdown 选型要点、跨平台路线、退役时点） |

## 0. 考古基线（本轮实读实跑，三缺陷根因全部实证）

### 0.1 现状文件清单（全部本轮实读）

| 文件 | 关键事实 |
|------|---------|
| `engine/gui-winui/EngineGuiWinUI.csproj`（52 行） | TFM net8.0-windows10.0.22000.0 / SupportedOSPlatformVersion 17763 / Platforms x64 / RuntimeIdentifier win-x64 / WindowsPackageType=None / WindowsAppSDKSelfContained+SelfContained=true / PublishSingleFile=false / DISABLE_XAML_GENERATED_MAIN（自定义 Main 供单实例前置）；NuGet 仅 Microsoft.WindowsAppSDK 1.8.260921001（WebView2 托管包装经此传递）；publish 闭包 ItemGroup（:40-50）=gui/{server.js,lib,www-dist}+mermaid/dist+highlight.js+cli/lib/{i18n.js,yaml.js}+cli/lib/lang/+doc-center/**——**无 engine-manifest.json、无 engine/cli/**、无 profiles/**（缺陷1 布局根因） |
| `engine/gui-winui/ServerHost.cs`（180 行） | 47730 常量端口；TcpClient 400ms 探活→复用｜spawn `node gui/server.js --port 47730`（CreateNoWindow）→150ms 轮询≤20s；日志 %TEMP%/engine-gui-winui.log；Shutdown()=Kill(entireProcessTree)；**JobObject.AssignKillOnClose（:167-179）——结构体（:127-150）三处错误：IoInfo 排在 BasicLimitInformation 之前（原生 winnt.h 基本限止结构在前）、ProcessMemoryLimit/JobMemoryLimit 误用 IoCounters(48B)（原生 SIZE_T 8B）、UELimitFlags 误用 UIntPtr（原生 DWORD）→ SetInformationJobObject 以 cbSize=232 调 144B 结构必败 → :173 在 AssignProcessToJobObject(:176) 之前 return false → 子进程从未入任何 job（缺陷2 根因）** |
| `engine/gui-winui/MainWindow.xaml(.cs)`（44/273 行） | WebView2 承载页 + 桥接（pickDirectory/openExternal/setTitle）+ MenuBar 命令分发 + Mica 降级链（22621→22000→纯色）+ 标题栏主题配色——**:192 `idEl.TryGetInt64` 只认数字 id；页侧 native.js:22 发的是 `c1` 形字符串 id → id 恒落 -1 → Respond(-1) 页侧 pending map（键 "cN"）永不命中 → 全部桥调用 5s 超时 → 文件选择落 {native:false}、外链静默丢弃（缺陷3 根因，真机日志三处 Number/String 错位吻合）**；PickDirectoryAsync（:213-220）=FolderPicker+InitializeWithWindow——该 WinRT 形态真机已可用，原生期直接复用 |
| `engine/gui-winui/SingleInstance.cs`（95 行） | `Global\engine-gui-winui` 命名 Mutex + FindWindowW 精确标题优先 + EnumWindows 含标题回退聚焦——复用，Mutex 名需参数化（冒烟隔离） |
| `engine/gui-winui/Program.cs`（18 行）/`App.xaml(.cs)` | DISABLE_XAML_GENERATED_MAIN 自定义入口；UnhandledException→日志——复用 |
| `engine/gui-winui/app.manifest` | PerMonitorV2 DPI + UTF-8 代码页——复用 |
| `engine/gui-winui/README.md` | 上轮部署布局说明（本轮随改造更新，实施轮动作） |
| `engine/gui/server.js`（745 行） | ROUTES 全表实读（:261-650）：projects CRUD+五操作+docs 族+domains/funcview+overview+settings GET/PUT+stacks 三端点+engine/catalog+wizard+pipeline+fix+history+dc/api/* 六端点；`--port`（:722）缺省 47730（:720）；EADDRINUSE→exit 1（:730-733）；三静态层 www-dist//vendor/mermaid//doc-center；settings PUT 键集=engineRoot/defaultParentDir/theme/onboarded/lang（:361-412，保留式写入+core 热更新）；**本轮零变更** |
| `engine/gui/lib/engine.js`（109 行） | SETTINGS_FILE=~/.ai-project-engine/settings.json（os.homedir→USERPROFILE，冒烟隔离可用）；**selfRoot()（:20-23）=resolve(__dirname,'..','..','..')——publish 布局下 =<exeDir>，无 engine-manifest.json → resolveEngine ok:false（:95-107）→ /api/overview 503（server.js:333-335）→ 项目 0/引擎不可用（缺陷1 行为链）**；validateEngineRoot（:51-72）三闸=目录/engine-manifest.json/engine/cli/package.json+createRequire('./lib/core') |
| `engine/gui/lib/registry.js`（85 行） | projects.json 同目录 ~/.ai-project-engine；id=sha256(root)[:12]——冒烟隔离同经 USERPROFILE |
| `engine/gui/src/views/ListView.vue`（128 行） | 汇总带（N 项目·M 活跃·引擎版本·刷新总览）+卡（note||root/root 副行/doctor chip/激活 chip/栈 chips/hover 移除）+空态（"还没有项目——点右下角的 + 号…"）+升级横幅+一键重放（sync→activate 幂等）+错误卡形态 |
| `engine/gui/src/views/SettingsView.vue`（182 行） | 四节：引擎位置（输入+选择+保存+恢复自动探测+当前生效/来源/版本）/样式风格（深浅双卡）/语言（跟随系统/中文/English 三卡）/新建项目默认位置（输入+保存/恢复默认）——PUT /api/settings 每键独立提交 |
| `engine/gui/src/views/AboutView.vue`（49 行） | 品牌头+信息四行（客户端版本/引擎 CLI/引擎位置/运行方式）+开源五行（仓库/发布/问题反馈外链/MIT/操作手册） |
| `engine/gui/src/views/AddView.vue`（105 行） | 双模式卡（接入已有项目/从想法新建）+手动表单（路径+FolderPicker 钮+备注+添加）+back 链接 |
| `engine/gui/src/components/OnboardingModal.vue`（113 行） | 三步首启向导（引擎位置[自动探测推荐/手动指定]/创建位置/主题）→finish PUT {onboarded:true,theme,engineRoot?,defaultParentDir?} |
| `engine/gui/src/lang/zh-CN.mjs`（427 行） | 第一期全部文案事实源（gui.list.*/gui.add.*/gui.settings.*/gui.about.*/gui.onboard.*/gui.confirm.* 等键逐字搬运） |
| `engine/gui/src/native.js`（123 行）/`App.vue`（179 行） | 上轮桥接适配（isShell 三态/桥协议/命令分发/currentTitle 遮蔽修复）——过渡期处置见 D-WN-8 |

### 0.2 上轮三缺陷根因（本轮实证，含真机日志）

真机日志 `%TEMP%/engine-gui-winui.log` 尾部（本轮实读）：

```
[1796906267] server 已 spawn: node ...\publish\gui\server.js (pid 79440)
[1796906267] Job Object 绑定失败——强杀父进程时子进程可能残留（优雅关闭不受影响）
[1796906336] 桥调用处理失败: The requested operation requires an element of type 'Number', but the target element has type 'String'.
[1796906415] 桥调用处理失败: ...（同上，共三处）
[1796906872] Job Object 绑定失败——...
```

| 缺陷 | 根因（证据） | 第一期根治（对应决策） |
|------|--------------|------------------------|
| ① 发布目录自动探测失败，项目显示 0 | publish 布局无 engine-manifest.json/engine/cli/profiles（本轮只读清点 publish 目录实证）→ engine.js selfRoot() 落 <exeDir> 探测失败 → resolveEngine ok:false → /api/overview 503 | D-WN-4：发布闭包补全为引擎闭包 |
| ② 强杀壳后服务子进程残留 | Job Object 限止结构体 marshal 232B ≠ 原生 144B（本轮 PowerShell Add-Type 实测现壳结构体=232、修正布局=144；MS Learn winnt.h 核对原生成员顺序与类型）→ SetInformationJobObject 必败 → 子进程未入任何 job | D-WN-3：结构体重写+Child.Handle 绑定+Win32 错误码日志+smoke 强杀回收断言 |
| ③ 文件选择与外链失效 | 桥 id 类型错位（页发字符串 "cN"、壳只收数字）→ 桥调用全超时（真机日志三处 Number/String） | 全原生重写后桥不复存在（D-WN-1）——文件选择/外链为壳内直接 WinRT 调用，无跨进程消息面 |

### 0.3 环境基线（本轮实跑）

- `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` → `# tests 46 # pass 46 # fail 0`（过渡期 Vue 客户端冻结基线）。
- `C:/Program Files/dotnet/dotnet.exe --list-sdks` → `8.0.428` + `10.0.405` 并存（ask 假设"8.0.428 已装"属实；另装 10.0.405，`dotnet --version` 缺省返回 10.0.405——net8.0 TFM 两代 SDK 均可构建，门禁命令不变）。
- 用户实例观察：`netstat` 47730 设计时无监听（上轮实例似已退出，日志尾有优雅收尸记录）——**隔离纪律不因此放宽**（不 terminate、不向其 publish 目录发布、不读写其设置）。
- 官方文档核对（本轮检索）：winnt.h JOBOBJECT_EXTENDED_LIMIT_INFORMATION 布局、WinAppSDK 1.7+ TitleBar 控件、XAML theme resources（Segoe UI Variable/画刷结构）、MRT Core localize-strings（unpackaged 语义）、WindowsAppSDK #1687（unpackaged PrimaryLanguageOverride 不可靠）、WCT8 MarkdownTextBlock=Labs alpha——引用散见下列各决策。

## D-WN-1 工程形态：原地改造 + 移除 WebView2 面 + 分层 + CommunityToolkit.Mvvm + MenuBar/NavigationView 导航

- **决策**：
  1. **原目录 `engine/gui-winui/` 原地改造**为全原生 XAML 应用，不另起新目录。csproj 核心形态保留：unpackaged 自包含（WindowsPackageType=None / WindowsAppSDKSelfContained=true / SelfContained=true / RuntimeIdentifier win-x64 / PublishSingleFile=false）、TFM net8.0-windows10.0.22000.0、SupportedOSPlatformVersion 17763、Platforms x64 归一、DISABLE_XAML_GENERATED_MAIN + Program.cs 自定义入口（单实例须在窗口创建前执行——沿用上轮实证结构）。
  2. **WebView2 依赖面移除的口径**：删除 XAML/代码中的 WebView2 控件、CoreWebView2 调用、注入标记与桥（MainWindow 全重写）；NuGet 仍用 Microsoft.WindowsAppSDK 单包——WebView2 托管投影 dll 经该包传递落入发布目录（上轮 publish 实证存在 Microsoft.Web.WebView2.Core.dll），原生代码零引用、运行时不加载。不做剥离微优化（无官方裁剪口，收益仅几 MB，如实记录）。
  3. **分层结构**：
     ```
     engine/gui-winui/
       Program.cs / App.xaml(.cs)          # 入口/单实例（复用，Mutex 名参数化）
       app.manifest / .gitignore / README.md
       Infrastructure/
         ServerHost.cs                     # 复用改造：--port/--mutex-name 参数化 + Job 修复
         JobObject.cs                      # 新拆分：修正后的 P/Invoke（144B 结构体）
         SingleInstance.cs                 # 复用改造：Mutex 名参数化
         EngineApi.cs                      # 新：server.js HTTP 客户端（HttpClient + System.Net.Http.Json）
         LocalizationService.cs            # 新：MRT Core 封装（D-WN-5）
       ViewModels/                         # Shell/ProjectList/AddProject/Settings/About/Onboarding
       Views/
         MainWindow.xaml(.cs)              # 窗口骨架：标题栏带 + MenuBar + NavigationView + Frame
         ProjectListPage / AddProjectPage / SettingsPage / AboutPage
         OnboardingDialog（ContentDialog 序）
       Strings/zh-CN/Resources.resw + en-US/Resources.resw   # D-WN-5
       tools/smoke.ps1 / tools/smoke-ui.ps1                  # D-WN-9
     ```
  4. **引入 CommunityToolkit.Mvvm（8.x）**：ObservableObject/[ObservableProperty]/RelayCommand 源生成——纯 MVVM 库无 UI 控件，不违背"不引第三方 UI 库"约束（Microsoft 官方维护）；CommunityToolkit.WinUI.*（UI 组件族）仍不引。
  5. **导航模型**：MenuBar（文件[退出]/视图[刷新总览·切主题]/帮助[关于]）承载命令面（菜单命令直接调 ViewModel 方法，无桥无分发协议）；主导航用 **NavigationView PaneDisplayMode=Top**（页签：项目/设置/关于；不开汉堡与返回钮），内容区 Frame。第五期加「技术栈」页签零结构改动；第二期详情页走列表卡点击 Frame.Navigate 进入（非页签项）。
- **理由**：原地改造保住真机验证过的壳件（ServerHost 生命周期、SingleInstance、Mica 降级链、app.manifest、自定义入口）；分层与 MVVM 使六期渐进可维护；NavigationView Top 是官方控件（UIA 自动化/键盘支持齐备）且与既有 Vue 顶栏页签 IA 对齐。
- **备选**：新目录并行（两工程并存徒增维护，弃）；SelectorBar 自绘页签（WinAppSDK 1.5+ 可用但选择模型/自动化弱于 NavigationView，弃）；WPF（非 WinUI，Mica/观感弱，D0 已定 WinUI3，弃）。
- **影响面**：`engine/gui-winui/` 全量重写（10 文件 → 约 20+ 文件）；`engine/gui/` 与 `src-tauri/` 零变更；csproj publish 闭包改造见 D-WN-4；新 NuGet 引用 CommunityToolkit.Mvvm 一个。

## D-WN-2 窗口外观：标准原生标题栏 + MenuBar 带 + Mica 降级链 + 明暗主题跟随（全窗透出）

> **2026-12-25 /fix 修订**：用户反馈「WinUI 客户端把 Vue 版客户端那个巨好看的顶部栏给弄没了，变成类似 UWP 的窗口栏」——第 1 条「标准系统标题栏」改回 extend-into-titlebar 自绘 40px 顶栏（渐变品牌砖 +「engine 工作台」+ 顶栏右侧主题切换；系统 caption 按钮透过、保留贴靠/读屏/关闭红悬停），左侧 NavigationView 窗格保留；第 2 条 MenuBar 带已于 2026-12-11 移除；第 5 条 TitleBar 控件仍为后续备选。见 `30-design-shell-left-pane.md` §3.1 与 `fix-2026-12-25-title-bar.md`。

- **决策**：
  1. **标准系统标题栏**（非 extendContentIntoTitleBar）：AppWindow.TitleBar 前景随明暗主题配色、背景留 null 交给 backdrop——沿用上轮真机验证过的实现（MainWindow.xaml.cs:65-73 语义平移）。
  2. **MenuBar 带**：标题栏下 MenuBar（Transparent 底）承载命令（文件/视图/帮助，条目见 D-WN-1）。
  3. **Mica 及降级链**：`SystemBackdrop = MicaBackdrop()`（build≥22621）→ `DesktopAcrylicBackdrop`（22000..22620）→ 纯色窗底（<22000）——沿用上轮 ApplyBackdrop 分支（真机日志实证 Mica 生效：`backdrop=Mica（build>=22621）`）。**全原生的直接收益如实记入：整窗（含内容区）都在 XAML 下，Mica 从上轮"仅 chrome 带可见"变为整窗可见**——卡片层用主题画刷浮于其上（D-WN-7）。
  4. **明暗主题跟随**：Application.RequestedTheme 不设（跟随系统）；设置页主题选择 → RootFrame（或根 Grid）RequestedTheme 即时切换 + `PUT /api/settings {theme}` 持久化（服务端 settings.theme 为事实源，与 Vue 过渡客户端共用同一键，两客户端观感一致）；标题栏配色挂 ActualThemeChanged 联动（上轮逻辑平移）。
  5. WinAppSDK 1.7+ 新增的 **TitleBar 控件**（本轮官方文档核对：Microsoft.UI.Xaml.Controls.TitleBar，XamlContract 524288，1.7/1.8/2.0 均在列——Title/Subtitle/IconSource/LeftHeader/RightHeader + IsDragRegion）记录为后续期观感升级备选（extend-into-titlebar 的官方化路径）；**第一期不引入**（改动面最小、已验证形态优先）。
- **理由**：上轮真机已验证的组合零新平台风险；Mica 全窗透出是本期相对上轮最大的观感增益；菜单/页签全部系统控件。
- **备选**：extendContentIntoTitleBar + TitleBar 控件（更融合但第一期风险不成比例，列备选）；自绘标题栏（=Tauri 痛点复刻，弃）。
- **影响面**：MainWindow.xaml(.cs) 重写；App.xaml 主题资源字典（XamlControlsResources + 自定义画刷层）；无前端改动。

## D-WN-3 后端对接与生命周期：HTTP 直调 + ServerHost 参数化 + Job Object 结构体根治 + 冒烟隔离参数

- **决策**：
  1. **HTTP 调本机服务**：`Infrastructure/EngineApi.cs` 用 HttpClient（System.Net.Http.Json）直连 `http://127.0.0.1:<port>/api/*`；非 2xx 或 `{ok:false}` 抛带服务端 error 消息的异常，UI 层以 InfoBar/ContentDialog 呈现服务端中文短句（服务端 i18n 是错误文案事实源，客户端不重造）。第一期消费端点见 roadmap §9（projects 清单/添加/删除、overview、settings GET/PUT、activate 幂等重放）。
  2. **ServerHost 复用 + 参数化**：探活→复用｜spawn `node gui/server.js --port <p>`→轮询≤20s 语义原样保留；两处改造——端口从 const 47730 改为解析启动参数 `--port`（缺省 47730）；单实例 Mutex 名同步参数化 `--mutex-name`（缺省 `Global\engine-gui-winui`）。**server.js 零变更**（其 `--port` 已存在，server.js:722 实读）。
  3. **强杀回收根治（缺陷2）**：
     - 结构体按 winnt.h 重写：`BasicLimitInformation` 在前、`IoInfo` 第二、`ProcessMemoryLimit/JobMemoryLimit/PeakProcessMemoryUsed/PeakJobMemoryUsed` 为 SIZE_T（C# UIntPtr）、`UELimitFlags` 为 DWORD（C# uint）——修正后 marshal 144 字节（x64），本轮 PowerShell Add-Type 已实测该布局尺寸=144（现壳错误布局=232，实测差 88 字节恰为两个 IoCounters 误用）。MS Learn 官方页核对成员顺序与类型（BasicLimitInformation 第一、IoInfo 第二、四个 SIZE_T 成员）。
     - 绑定改用 `Process.Handle`（CreateProcess 返回的全权限句柄）替代 OpenProcess-by-PID（消除句柄权限面这一失败源）；`SetInformationJobObject`/`AssignProcessToJobObject` 失败路径记录 `Marshal.GetLastWin32Error` 数字进日志（冒烟可断言、真机可诊断）。
     - 优雅路径保留：Window.Closed → `Kill(entireProcessTree)`；Job（KILL_ON_JOB_CLOSE，句柄刻意不关）兜强杀/崩溃。
     - 兜底升级路径（记录不实施）：若真机仍现绑定失败，改 CREATE_SUSPENDED 启动→入 job→ResumeThread 的顺序保证。
  4. **冒烟隔离参数**：`tools/smoke.ps1` 以 `--port 47799`（参数化可换）+ `--mutex-name Global\engine-gui-winui-smoke` + 独立发布目录 + 隔离 USERPROFILE/HOME/TEMP 环境启动壳——与用户实例（47730 + `Global\engine-gui-winui`）完全正交：端口不同不会探活复用其服务，Mutex 不同不会触发聚焦退出。隔离原理：server.js/registry.js 读 `os.homedir()`（→USERPROFILE 环境变量），子进程继承壳的环境即落在隔离家目录（engine.js:16、registry.js:10 实读）。
  5. 失败错误态：20s 未就绪/node 缺失 → 壳原生错误态（InfoBar+重试/退出钮，startup.html 职责已在壳侧的形态保持）。
- **理由**：生命周期语义经 Tauri→WinUI 两轮实测打磨，只修实证损坏点（结构体）与冒烟必需点（参数化）；EngineApi 直调替代桥后缺陷3 类问题结构性消失。
- **备选**：嵌 node 运行时进发布包（+50MB+，维持"本机需 Node 18+ 在 PATH"现状，D-WS-10 已记录的权衡不变）；Job 换 PDEATHSIG 类机制（Windows 无等价物，弃）。
- **影响面**：ServerHost/JobObject/SingleInstance/Program 改造；EngineApi 新增；smoke 脚本新增；server.js/engine/cli 零 diff。

## D-WN-4 发布态引擎位置策略：发布闭包补全为引擎闭包 + 全新用户首启零配置

- **决策**：
  1. **发布闭包改造**（csproj publish ItemGroup，目标布局）：
     ```
     <exeDir>/
       EngineGuiWinUI.exe + WinAppSDK/.NET 自包含运行时（pri 含）
       engine-manifest.json                      # 新增：selfRoot() 引擎根标记
       engine/cli/package.json + lib/**（含 lang/）# 新增：core 闭包（1.1M，零 npm 依赖——cli package.json 实读无 dependencies）
       profiles/**                               # 新增：随发栈资产（237K）
       cli/lib/{i18n.js,yaml.js} + lang/         # 保留：server.js:20 与 gui/lib/doccenter.js:2 的 require('../cli/lib/i18n') 落点
       gui/server.js + lib/**                    # 保留：本机服务
       doc-center/**                             # 保留：doccenter.js DC_DIR
       （移除）www-dist/**、mermaid/dist、highlight.js  # 原生客户端不消费；上轮 publish 356M 中约 126M 为此三类
     ```
     两份 i18n.js（cli/lib 与 engine/cli/lib 各一份，同文件）是 server.js require 布局在零变更约束下的必要重复，如实记录。
  2. **生效链**（静态推演 + 冒烟断言双落）：publish 下 `selfRoot()`=resolve(gui/lib,'../../..')=<exeDir> → engine-manifest.json 命中 → validateEngineRoot 三闸过（清单/engine.cli 包/core 可加载）→ `resolveEngine` source=auto ok=true → `GET /api/settings` ok:true、`GET /api/overview` 200 → 列表正常显示空态而非"引擎不可用"。
  3. **全新用户首启路径**（隔离冒烟覆盖，全程无需手动指定引擎位置）：空 USERPROFILE 首启 → settings.json 缺失（engineRoot=null）→ auto 探测命中发布引擎闭包 → `onboarded=false` → 原生首启向导（D-WN-6：引擎位置[默认自动探测已生效]/默认创建位置/主题三步）→ 完成 PUT `{onboarded:true,...}` → 列表空态文案（zh-CN.mjs:59 逐字）。手动指定引擎位置仅保留给多引擎/自定义引擎场景（设置页）。
  4. **dev 形态如实**：闭包仅 publish 拷贝（PreserveNewest）→ 裸 `dotnet build` 输出目录不含引擎，直接跑 bin 下 exe 落"引擎不可用"错误态——开发循环=publish+smoke（D-WN-9），不提供裸 build 运行支持。
- **理由**：engine/cli 零 npm 依赖（package.json 实读）+ profiles 仅 237K → 引擎闭包 ~1.4M，发布目录反而从 356M 净减（移除 www-dist/mermaid/highlight 约 126M）——根治缺陷1 的同时瘦身；发布自包含 = 全新用户双击即用，符合历轮"便携 exe 双击即用"心智。
- **备选**：首启向导强制手动指定引擎目录（=被 ask 明令禁止的"靠手动指定绕过"，弃）；CI 时把引擎仓 clone 进发布目录（不如源仓拷贝直给——同一仓内 Publish 拷贝天然与引擎版本同步，弃）。
- **影响面**：csproj ItemGroup 改造；发布目录布局变化（README 实施轮同步）；smoke 断言新增 `source=auto` 检查；engine-manifest.json 的 docs.ownership 语义不受影响（发布闭包是运行时副本，非仓变更）。

## D-WN-5 双语骨架：resw zh-CN/en-US 成对 + 显式 ResourceContext 切换（绕开 #1687）

- **决策**：
  1. **资源文件成对**：`Strings/zh-CN/Resources.resw`（缺省语言）+ `Strings/en-US/Resources.resw`；键按页面前缀命名（`PageList.*`/`PageAdd.*`/`PageSettings.*`/`PageAbout.*`/`Shell.*`/`Onboard.*`），第一期值=zh-CN.mjs 现键逐字搬运（映射表实施记录留档）。键集一致性校验脚本（比对两 resw 键集相等）随实施落地——对齐 gui 字典 node --test 强制键集相等的既有纪律（zh-CN.mjs:2 头注）。
  2. **语言切换机制**：**不依赖 `ApplicationLanguages.PrimaryLanguageOverride`**——官方文档明示 unpackaged 用系统显示语言解析（MS Learn MRT Core localize-strings「Loading strings in unpackaged applications」节），且 WindowsAppSDK issue #1687 实证 override 在 unpackaged 不可靠（本轮调研核对）。实现=`Infrastructure/LocalizationService.cs` 封装 `ResourceManager.MainResourceMap.GetSubtree("Resources")` + `CreateResourceContext()`，切换时 `resourceContext.Languages = new[]{ "zh-CN" | "en-US" }`（官方文档给出的显式上下文取串形态），代码侧字符串全经 `LocalizationService.GetString(key)` 取值；x:Uid 静态绑定仅用于不随切换变化的面，切换后经 Frame 重新 Navigate 当前页刷新 x:Uid 面（第一期页面少，页面重建成本可接受）。
  3. **持久化与联动**：语言三选（跟随系统/中文/English）→ `PUT /api/settings {lang}`（服务端既有键 auto|zh-CN|en）；「跟随系统」=resw 侧系统语言归一（zh*→zh-CN、en*→en-US，对齐 gui i18n normalizeLang 语义）；服务端 API 错误消息语言随 settings.lang 热更新（server.js:405-408 已有），原生端天然受益。
  4. PRI 链路：工程已是 WindowsAppSDK MSBuild 形态（上轮 publish 目录实证 EngineGuiWinUI.pri 在产），resw 经 PRIResource 自动并入，无需手动 MakePri（官方文档的手动 MakePri 指引针对非 MSBuild 场景，如实区分）。
  5. 后续期沿用：只加键不改机制；每期键集校验脚本必须绿。
- **理由**：第一期即建立双语骨架是 ask 明定；显式 ResourceContext 是 unpackaged 下唯一可靠切换路径（调研实证）；文案事实源逐字搬运守住"用户认可文案一致"定案。
- **备选**：自建字典类平移 i18n.mjs 模式（绕开 resw/MRT，快但放弃 MRT 生态与 x:Uid，弃）；PrimaryLanguageOverride（unpackaged 不可靠 #1687，弃）；运行时热切所有 x:Uid 面（需重建整树或重设语言后重载应用，第一期用页面重建粒度，整应用重载列为后续优化）。
- **影响面**：新增 Strings/ 与 LocalizationService；所有页面文本取串走服务；键集校验脚本新增；gui 字典零改动。

## D-WN-6 第一期页面信息架构：四页 + 首启向导；列表卡点击行为显式留空

- **决策**（页面集与文案对齐 zh-CN.mjs，IA 对齐 Vue 版）：
  1. **项目列表页**（默认页）：汇总带（`{n} 个项目 · {n} 活跃 · 引擎 {ver}` + 「刷新总览」钮，ListView.vue:89-99 IA）；卡片列表（标题=note||root、副行=root、doctor chip、激活 chip、栈 chips、错误卡形态[不可读 chip+错误消息，ListView.vue:104-108]）；hover 显现「移除」钮 → 应用内 ContentDialog 确认（`gui.list.removeTitle/Msg/Btn` 文案）→ DELETE → 刷新；空态=「还没有项目——点右下角的 + 号，添加已有项目或从想法新建」（zh-CN.mjs:59；第一期无 FAB，+ 号入口=页内「添加项目」按钮+菜单，文案微调在实施记录登记）；升级横幅（stale 清单显示 + 「全部升级（n）」一键幂等重放 sync→activate，ListView.vue:31-58 行为）——属列表页自带行为，第一期含。
  2. **列表卡点击行为（显式决策）**：**第一期整卡点击不导航**——不注册点击手势、不做占位页/占位提示（避免二次返工）；第二期交付详情页后接入 `Frame.Navigate(DetailPage)` 并恢复整卡可点（ListView.vue:60-62 `enter()` 语义顺延）。
  3. **添加已有项目页**：页题「添加项目」+「← 项目列表」back 链接（AddView.vue:48-54 IA）；**第一期只渲染「接入已有项目」单模式**（`gui.add.modeManualTitle/Desc` 文案；「从想法新建」模式卡第五期随孵化向导并入，恢复 AddView 双模式带）；表单=路径 TextBox + 原生文件夹选择钮（**FolderPicker + InitializeWithWindow 绑 hwnd**——上轮壳 PickDirectoryAsync 同形态真机可用，直接壳内调用无桥）+ 备注 TextBox（可选）+「添加项目」钮 → `POST /api/projects {root,note}` → 成功回列表；失败直显服务端短句（validateRoot 的 E-ROOT 系错误）。
  4. **设置页**：四节与 SettingsView.vue 一一对应——引擎位置（TextBox+选择钮+「保存」+「恢复自动探测」+当前生效/来源[自动检测/手动设置]/engine-cli 版本显示）；样式风格（深/浅双卡，即时生效+落库）；语言（跟随系统/中文/English 三卡，切换即时生效+落库）；新建项目默认位置（TextBox+保存/恢复默认）。全部 `PUT /api/settings` 逐键提交（服务端保留式写入语义一致）。
  5. **关于页**：品牌头（渐变 logo SVG→XAML Path 重绘）+「engine 工作台」+客户端版本（读程序集版本）+信息四行（客户端版本/引擎 CLI/引擎位置/运行方式=「本机运行——服务仅绑定 127.0.0.1，项目数据不出本机」）+开源五行（仓库/发布下载/问题反馈外链 → **`Launcher.LaunchUriAsync` 壳内直开**——桥已死，直接调用根治缺陷3；MIT/操作手册两行）。
  6. **首启向导**：`settings.onboarded !== true` 时弹 ContentDialog 三步（引擎位置[自动探测推荐，显示探测结果 root+version/手动指定+FolderPicker]/默认创建位置[预填 defaultParentDirEffective]/主题[深浅即时预览]）→「完成」PUT `{onboarded:true, theme, engineRoot?, defaultParentDir?}`（OnboardingModal.vue:40-44 同构）。
  7. **明确不含**：项目详情（P2）、技术栈页签（P5）、文档中心（P3）、领域视图（P4）、孵化向导模式（P5）、托盘（WARN 待办承接上轮）。
- **理由**：四页+向导恰为"骨架可用"闭环（接项目→看状态→配置引擎/语言/主题→关于），文案逐字搬运守住用户认可的 IA；点击留空是唯一的信息架构豁免，显式记录防止实施轮擅自加占位页。
- **备选**：第一期连升级横幅也不做（横幅行为自洽于列表页且 API 零新增，含入不扩面，弃"减法"选项）；列表卡点击弹"详情待后续版本"提示（占位噪音，弃）。
- **影响面**：四个 Page + OnboardingDialog + 对应 ViewModel；EngineApi 首批端点；无 Vue 侧改动。

## D-WN-7 原生观感规范：主题字体/画刷全走 WinUI 资源，滚动与文字选择原生

- **决策**：
  1. **字体**：不设自定义 FontFamily——WinUI 主题字体即 Segoe UI Variable（官方 XAML theme resources 文档实证：BaseRichTextBlockStyle `FontFamily="Segoe UI Variable"`，控件缺省字体同源）；CJK 经 DirectWrite 原生回退链落系统字体（Win11 为 Microsoft YaHei UI）。零打包字体（上轮 Vue 打包 Noto Sans SC 12MB 的负担消失）；文字栅格化走 DirectWrite 原生——上轮记录的"~20% Chromium 栅格化差距"项结构性根治。字阶用官方 TextBlockStyle 族（Title/Subtitle/Body Strong/Body/Caption），不手写字号。
  2. **Mica 上的卡片层级（全 {ThemeResource} 引用，零硬编码色）**：窗底=Mica；内容层=`LayerFillColorDefaultBrush`；卡片=`CardBackgroundFillColorDefaultBrush` 底 + `CardStrokeColorDefaultBrush` 1px 描边（圆角 4px 级）；交互态 hover=`SubtleFillColorSecondaryBrush`、pressed=`SubtleFillColorTertiaryBrush`；分隔=`DividerStrokeColorDefaultBrush`；文本三级=`TextFillColorPrimaryBrush/SecondaryBrush/TertiaryBrush`。键名以 WinUI Common theme resources（microsoft-ui-xaml 仓 Common_themeresources_any.xaml，官方 XAML theme resources 文档引用的源文件）为实施依据，个别键名版本差异在实施记录登记后取实际 generic.xaml 键名。自定义画刷一律挂 ThemeDictionaries（Light/Dark/HighContrast 三字典显式，官方排障指引）。
  3. **滚动**：页面容器 ScrollViewer/ScrollView 原生（惯性/触控/滚轮/滚动条全系统行为），不做自定义滚动条皮肤——上轮 CSS 调优项在原生期不再需要。
  4. **文字选择**：正文/报告/路径值区 `TextBlock.IsTextSelectionEnabled=true`；chrome 区（标题栏/页签/按钮）保持不可选——语义对应上轮 user-select 收敛。
  5. **控件纪律**：Button/TextBox/MenuFlyout/InfoBar/ContentDialog/ProgressRing/NavigationView 全系统控件与默认模板（圆角/亚纹理/动效自带）；禁止自绘模仿控件。
- **理由**：D0 痛点四项（背景质感/菜单/字体/文字滚动）在原生架构下的收口：Mica 整窗、MenuBar+页签、Segoe UI Variable 栈、原生栅格化与滚动——逐项对齐且余量如实（高对比主题三字典显式支持为新增收益）。
- **备选**：打包 Noto Sans SC（CJK 一致性更强但 12MB 打包+违背"系统字体引用"先例，弃——系统回退链在中文 Win11 观感一致）；自绘卡片样式硬编码色（明暗两份维护+高对比不可达，弃）。
- **影响面**：App.xaml 主题资源字典与少量 Style；页面 XAML 全按本规范写；无额外依赖。

## D-WN-8 过渡期处置：Tauri+Vue 保留；Vue 桥接面本期冻结、退役期清理；真缺陷修复永久保留

- **决策**：
  1. **保留**：`engine/gui/src-tauri/` 全目录与 `engine/gui`（Vue）为过渡期发布客户端（用户定案），第一期零改动；gui 门禁（npm test 46/46 本轮实跑基线 + vite build）每期保持绿。
  2. **Vue 侧上轮桥接适配清单与处置**：
     | 文件 | 内容 | 处置 |
     |------|------|------|
     | `src/native.js` | 三态探测（isShell/isTauri/浏览器）+ 桥协议 bridgeCall/onShellCommand | **退役期清理**：随 Tauri 删除那一期（roadmap P6 退役段）删 isShell 分支与桥（isTauri 分支与 src-tauri 同生共死） |
     | `src/App.vue` | bindShellCommands 命令分发 + isShell 门控（F5/右键拦截扩面） | **退役期清理**（同上行）；其中 **currentTitle() 遮蔽修复为真缺陷修复，永久保留**（上轮修复的 syncTitle 局部变量遮蔽 t() 函数——纯前端 bug，与任何壳无关，任何清理不得回退） |
     | `src/styles.css` / `public/startup.html` | Segoe UI Variable 字体栈 + chrome 区 user-select:none | **永久保留**（浏览器/Tauri 形态自身受益，非壳专属适配） |
  3. **第一期冻结不动 gui/** 的理由：原生客户端不再注入 `__ENGINE_SHELL__` → native.js isShell 自本期起恒 false 死代码，但死代码无害（浏览器/Tauri 分支不受影响）；过渡期最小改动面纪律优先，清理动作集中在退役期一次性执行并以 npm test+vite build 护航。
  4. 上轮「WinUI webview 壳」形态随原地改造消失：用户现行 publish 实例目录不受影响（纪律：不向该目录发布、不 terminate）；第一期验收通过后由用户决定日常客户端迁移时点。
- **理由**：用户定案的过渡期双客户端策略 + 历轮"最小改动面"纪律；桥接面清理与 Tauri 删除绑定同一时点（isShell/isTauri 两分支同源同命），避免两次清理两份回归。
- **备选**：第一期即删 isShell 分支（可做但触碰过渡期客户端源，收益为零——死代码无害，弃）；保留 webview 壳形态作第三客户端（维护面翻倍，弃）。
- **影响面**：本期 `engine/gui/`、`engine/gui/src-tauri/`、`.github/workflows/desktop-client.yml` 全部零 diff（门禁核对项）；清理动作记入 P6 范围。

## D-WN-9 验证与门禁：三重门禁 + smoke.ps1 契约 + FlaUI 元素冒烟 + 真机清单

- **决策**：
  1. **门禁（每轮必过，绝对路径命令）**：
     - `cmd.exe /c "npm --prefix D:/Project/ai-project-engine/engine/gui test"`（过渡期客户端零回归，基线 46/46）；
     - `npm --prefix D:/Project/ai-project-engine/engine/gui run build`（vite build）；
     - `"C:/Program Files/dotnet/dotnet.exe" build D:/Project/ai-project-engine/engine/gui-winui -c Release`（0 错误）。
  2. **`engine/gui-winui/tools/smoke.ps1` 契约**（发布态隔离冒烟；**退出码 0=通过**，任一断言失败非零退出并打印失败项）：
     1. `dotnet publish` 到独立目录（`-WorkDir` 参数，绝不用用户 publish 目录）；
     2. 创建临时空 USERPROFILE/HOME/TEMP；启动 exe：`--port 47799`（`-Port` 参数）+ `--mutex-name Global\engine-gui-winui-smoke` + 隔离环境变量；
     3. **进程存活断言**：壳进程持续存活（无自发退出）；
     4. **服务端口就绪断言**：≤20s 内 127.0.0.1:47799 可连；
     5. **全新用户路径断言（缺陷1 回归）**：`GET /api/settings` → `ok:true` 且 `source:"auto"` 且 `effectiveRoot==<publishDir>`；`GET /api/projects` → `{ok:true,projects:[]}`；`GET /api/overview` → 200 `{ok:true}`（不再 503）；
     6. **强杀回收断言（缺陷2 回归）**：定位壳 spawn 的 node 子进程 PID → `taskkill /F` 壳 PID → ≤5s 内该 node PID 退出（job 兜底生效）；
     7. **隔离断言**：隔离 USERPROFILE 下 `~/.ai-project-engine/settings.json` 状态符合设计（onboarded 由 UI 写、冒烟层仅断言文件落在隔离目录而非用户真实家目录）；
     8. **壳日志断言**：本次会话日志段无失败类行（`绑定失败`/`spawn 失败`/`未在 20s 内就绪`）；
     9. 收尾清理临时目录与发布目录（`-Keep` 保留排障）。
  3. **界面元素级冒烟手段**：`tools/smoke-ui.ps1` 用 **FlaUI（UIA3）** 驱动隔离实例：断言窗口标题、MenuBar 三菜单存在、列表页空态文案=resw 中文值、页签切换到设置/关于后关键控件（TextBox/按钮/文本）存在。FlaUI 为 dev-only 工具依赖（不进发布闭包）。**如实记录覆盖边界**：UIA 冒烟不覆盖视觉项（Mica/明暗观感）与对话框交互细节，这些归真机清单。
  4. **用户真机验收清单（第一期）**：
     - Mica 整窗观感（明暗两主题）；明暗切换即时跟随（设置页+菜单命令双入口）；
     - MenuBar 三菜单逐项有效（退出/刷新总览/切主题/关于）；NavigationView 页签切换；
     - 列表页：空态文案/汇总带/刷新总览/卡片 chips/hover 移除+确认框/升级横幅（如有 stale 项目）；
     - 添加项目：FolderPicker 真机选目录→路径回填→保存成功回列表；无效路径服务端错误提示；
     - 设置四节：引擎位置保存/恢复自动探测/来源与版本显示；主题；语言切换即时生效；默认创建位置；
     - 关于页外链走系统浏览器；
     - 首启向导三步（干净 `~/.ai-project-engine` 场景）；
     - **三缺陷真机复核**：发布目录解压后双击首启 → 项目列表正常（引擎自动探测命中）；任务管理器强杀壳 → node 无残留；文件夹选择与外链真机可用；
     - 字体渲染（DirectWrite）与滚动观感主观验收。
  5. **纪律**：冒烟一律隔离（D-WN-3）；不 terminate 用户实例；不读写用户真实 settings/注册表；不向用户 publish 目录发布。
- **理由**：上轮教训=自验桩形状掩盖契约断裂（gate2 FAIL 的掩盖机制）——smoke 断言直接对准三缺陷的行为面（探测命中/强杀回收/无桥），并对壳日志做负面断言；FlaUI 提供元素级回归锚点，视觉项诚实留给真机。
- **备选**：仅手动验收（回归无锚点，弃）；Appium/WinAppDriver（维护态不佳，弃）； Copilot 式截图断言（本环境 headless 不可行——历轮实证无法带窗口跑桌面进程，真机项归用户）。
- **影响面**：tools/ 两脚本新增；publish 流程新增冒烟步骤（CI 期挂 P6）。

## D-WN-10 发布：第一期不切换发布，Tauri 仍是发布客户端；WinUI 流水线挂待办

- **决策**：
  1. 第一期**不切换发布**：`.github/workflows/desktop-client.yml` 零 diff，发布客户端仍为 Tauri 便携 exe + NSIS（现行 client-latest/v* 链路）。
  2. WinUI 版发布流水线（四步方案：setup-dotnet + NuGet cache + `dotnet publish` 自包含 + zip 进 client-latest）**继续挂 WARN 待办**，在 roadmap P6（打包发布期）随发布切换实施；触发 paths 增 `engine/gui-winui/**` 亦同期。
  3. 用户的日常使用过渡：第一期实施期间不向用户 publish 目录发布（纪律既有），用户现有实例不受影响；第一期验收通过后迁移时点由用户决定（此时其可用产物=自发布目录 zip 或 Tauri 便携 exe）。
- **理由**：发布切换须以"功能追平+真机长跑"为前提（用户定案），第一期仅骨架不可切换；发布链零触碰保证任一期回滚安全（Tauri 产物始终可重发）。
- **备选**：第一期即双产物并行发布（CI 体积/维护翻倍且骨架期产物无用户价值，弃）。
- **影响面**：yml 零 diff（门禁核对项）；发布切换动作整体后移 P6。

## D-WN-11 风险与回滚

| 风险 | 对策/如实记录 |
|------|--------------|
| Job 结构体修复后真机仍绑定失败 | 修复直指实证根因（232≠144B）；失败路径记录 Win32 错误码（冒烟+真机可诊断）；兜底升级路径=CREATE_SUSPENDED→入 job→ResumeThread（D-WN-3，记录不预实施） |
| MRT Core unpackaged 语言切换 | 已绕开 #1687（显式 ResourceContext）；「跟随系统」在 unpackaged 语义=系统显示语言（官方文档明示，与 user preferred list 的差异如实记录进实施）；切换后 x:Uid 面靠页面重建，若发现个别控件不刷新→升级为应用级重载（记录为实施期回访项） |
| NavigationView Top / WinRT 控件行为差异 | 第一期页面集简单；控件全系统默认模板；真机清单覆盖 |
| 发布体积仍偏大 | 移除 web 闭包约 126M 后估 ~230M（估算值，实施实测为准）；zip 收窄；framework-dependent 缩容方案维持 D-WS-10 记录（默认自包含不变） |
| 引擎闭包漂移 | Publish 拷贝自源仓（PreserveNewest）天然与引擎版本同步；engine/cli 新增运行时依赖（现为零）时闭包自动含 lib/**，风险低 |
| 冒烟与用户实例同机并行 | 隔离三参数（端口/Mutex/家目录）正交；smoke 前置断言端口空闲 |
| 首启向导与服务端 onboarded 键竞态（双客户端同机） | settings.json 为唯一事实源 + 保留式写入（server.js:401-412），两客户端写同键兼容；主题/语言/引擎位置三键双客户端共享为设计收益 |
| 回滚 | 本轮设计轮不产码；实施轮全程不 commit/push——删改即净；发布链未动（D-WN-10），任一期失败 Tauri 产物可重发；用户 publish 实例与目录全程不受影响 |

## 验证（本轮实跑记录）

| 项 | 命令 | 结果 |
|----|------|------|
| gui 测试基线 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | `# tests 46 # pass 46 # fail 0`（exit 0） |
| dotnet SDK | `"C:/Program Files/dotnet/dotnet.exe" --list-sdks`（另 `--version` → 10.0.405） | 8.0.428 与 10.0.405 并存；net8.0 TFM 可构建 |
| Job 结构体尺寸（缺陷2 根因实证） | PowerShell Add-Type 复刻现壳结构体与修正布局 | 现壳=232 字节、修正布局=144 字节（SetInformationJobObject 必败的定量证据） |
| 原生结构布局核对 | WebFetch learn.microsoft.com JOBOBJECT_EXTENDED_LIMIT_INFORMATION | BasicLimitInformation 在前、IoInfo 第二、四 SIZE_T 成员——与现壳结构体三处偏差吻合 |
| 用户 publish 布局（缺陷1 实证） | 只读 `ls` publish 目录 | 含 gui/、cli/、doc-center/、www-dist/；无 engine-manifest.json、无 engine/、无 profiles/；356M；Microsoft.Web.WebView2.Core.dll 在列（传递依赖实证）；EngineGuiWinUI.pri 在列（MRT 链路实证） |
| 真机日志（三缺陷实证） | 读 %TEMP%/engine-gui-winui.log | 两处「Job Object 绑定失败」+ 三处「桥调用处理失败 Number/String」+ spawn/收尸记录 |
| 桥类型错位静态实证 | 实读 native.js:22 vs MainWindow.xaml.cs:192 | 页发字符串 id（`c1`）↔ 壳 TryGetInt64 只认数字 → Respond(-1) → pending 永不命中 |
| 官方文档核对 | WebSearch/WebFetch（MRT Core localize-strings、TitleBar 控件、XAML theme resources、WindowsAppSDK #1687、WCT8 MarkdownTextBlock） | 各决策引用在档；unpackaged PrimaryLanguageOverride 不可靠、MarkdownTextBlock=Labs alpha 两项为选型关键 |
| 未运行（如实） | dotnet build/publish（设计轮不产码，工程仍为上轮 webview 形态——改造属实施轮）；smoke.ps1（本期尚未存在）；真机观感 | 分别属实施轮 Gate 项与用户验收 |

## WARN/待办清单（移交实施轮）

1. （WARN）托盘：承接上轮 D-WS-6 待办（WinAppSDK 无内置 API，做则优先 H.NotifyIcon.WinUI）——非第一期范围。
2. （WARN）WinUI 发布流水线 job：D-WN-10 挂 P6。
3. （待办）Job 修复真机复核（强杀断言）与 CREATE_SUSPENDED 兜底路径（如仍失败）。
4. （待办）语言切换后 x:Uid 面刷新粒度回访（页面重建→必要时应用重载）。
5. （待办）WinAppSDK TitleBar 控件（1.7+）观感升级回访（extend-into-titlebar 官方化路径）。
6. （待办）实施轮同步 gui-winui/README.md（新布局/新启动参数/工具链）。
