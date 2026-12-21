# engine-gui 桌面客户端新版本检查与启动失败提示分因 — 00 决策记录

> 📎 **全文级参考示例（demo）声明**：本文是 `engine/design/` 下的设计过程记录。文中出现的版本号（`1.2.0`、`9.9.9` 等）、测试标签、夹具名、本地 stub 响应与示例路径一律是中性示例或占位说明，只帮助理解规则与断言，不参与执行；真实版本以 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 与 `engine-manifest.json` 的 `engine.version` 为准。

| 属性 | 值 |
|------|-----|
| 版本 | v1.1 |
| 日期 | 2026-12-20 |
| 模块 | engine-gui-update-check（增量轮，短决策轨） |
| 形态 | 短决策文档（单特性增量，冷启动）；每条决策 = 决策 + 理由 + 备选 + 影响面 |
| 输入源 | 用户需求原文 + 2026-12-20 入口选择题定案（七条）+ 入口默认假设（七条）+ 当前仓库代码实读（行号见 §0.5）+ Gate 1 报告同目录 `01-gate1-report.md`（判定 WARN：W-1、W-2 与 I-1~I-7）+ 用户「先按检查意见修订设计，再定稿」的指示 |
| 修订状态 | v1.1 按 Gate 1 报告的 W-1、W-2 与 I-1~I-7 逐条修订（回应见 §4.3）；不含客户端代码改动 |
| 决策人 | 引擎维护者（定案见 §0.1）；定案没写到的细节由设计执行者按本文定，拿不准的列在 §3 并给默认选择 |
| 排期 | 两段式；本轮第一段（设计决策 + Gate 1）只写 `engine/design/engine-gui-update-check/` 目录，不写客户端代码。实现段在 Gate 1 通过、用户确认后开始 |
| 门控 | Gate 判 WARN 也暂停，等用户确认后再往下走（`.claude/rules/engine-rules.md:59`） |
| 共同改动约束 | 另一会话在并行改 `engine-manifest.json`（ownership）与 `profiles/dotnet-*`；本设计不碰这些路径，也不改 `engine/INDEX.md`（主会话维护） |

## 0. 需求与现状（D0 澄清摘要）

### 0.1 用户定案（2026-12-20 入口选择题，逐条照录要点）

1. **做在哪端**：WinUI 桌面客户端（`engine/gui-winui`）；Vue 过渡客户端不动。
2. **客户端自身检查新版本**：对照 GitHub Releases 上的 `client-v*` 正式版本（`client-latest` 预发布不计，历史 `v1.x` 共版 Release 不计）；发现比当前新的版本就提示更新并给下载入口。
3. **引擎线也查（两线都查）**：同时查引擎线最新 `v*`（GitHub tags；引擎 `v*` 不发 GitHub Release）；关于页显示内置引擎版本（引擎 CLI 行）与最新引擎版本；引擎线比内置新 → 提示「内置引擎落后，建议更新客户端」；有比当前新的 client 版本 → 提示更新并给下载入口。
4. **发版约定**：把「动到 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`）的引擎改动必须随 `client-v*` 发版；只改 `.claude/` 的引擎发布不需要客户端发版」写进 `RELEASING.md`。
5. **顺手修（用户报的 bug）**：构建输出目录（`bin/…`）里的 `EngineGuiWinUI.exe` 启动失败时显示「本机服务启动失败——请确认已安装 Node.js（v18+）且在 PATH 中」；真因是构建输出不带 `engine-root`（引擎闭包只在 publish 时拷入）；改为按原因分开报：缺 `engine-root` → 提示用发布产物/安装包，不要直接运行构建输出目录里的 exe；缺 node / 端口超时 → 原 Node 文案。
6. **讨论定案**：不做引擎热更新（客户端内置引擎随 client 版本走）；不拆引擎与客户端两仓（插件与客户端是同一引擎代码的两个包裹副本，各有自己的更新渠道）。
7. **门控与排期**：Gate 判 WARN 也暂停等用户确认；排期两段式，本轮第一段只出设计（设计决策 + Gate 1），只写设计目录，不写客户端代码。

### 0.2 入口默认假设的复核结果

| 入口假设 | 复核 | 说明 |
|---------|------|------|
| 仓库目前是 private：匿名访问 GitHub API 会失败（404）；失败要静默（不弹错、不打扰，关于页可显示轻声态如「暂时查不到」）；仓库公开后自然生效；不做 token 登录（ER-05 不存凭据） | 成立，照用 | 不发送 `Authorization` 头、不存 token；404 / 403 / 429 / 网络失败 / 超时 / JSON 坏全部归为「查不到」，只写诊断日志（D-UC-3、D-UC-5、D-UC-7） |
| GitHub 常量（owner/repo）与 API 地址怎么放、要不要可覆盖（便于冒烟用本地 stub） | 成立，已定 | 常量收在 `UpdateCheckCore.cs` 一处；本机测试用环境变量 `ENGINE_GUI_UPDATE_API_BASE` 覆盖 API 基址（D-UC-4） |
| 客户端当前版本 = 程序集版本（csproj `<Version>`，关于页「客户端版本」） | 成立（实读） | `AboutPage.xaml.cs:27-34` 读 `typeof(AboutPage).Assembly.GetName().Version` 并格式化成 `Major.Minor.Build`；`EngineGuiWinUI.csproj:32` `<Version>1.2.0</Version>` |
| 内置引擎版本 = 服务端 engineInfo 的 engine version（关于页「引擎 CLI」行，`engine-manifest.json` 的 `engine.version`） | 成立（实读） | `AboutPage.xaml.cs:65-79` 调 `GET /api/settings` 取 `s.EngineVersion` 填 `EngineCliValue`；DTO 在 `EngineApi.cs:30-42`；`engine-manifest.json:6` `"version": "1.2.0"`。注意：若用户在设置页手动改绑了别的引擎目录，这一行显示的是当前生效引擎的版本而非发布包内置副本——见 D-UC-15 风险表 |
| 现有界面：关于页四行（客户端版本 / 引擎 CLI / 引擎位置 / 运行方式）+「开源」段（仓库 / 发布下载 / 问题反馈链接，Launcher.LaunchUriAsync 打开）；新增检查的入口与呈现由设计定并给默认 | 成立（实读） | `AboutPage.xaml:57-116`（信息段）、`:119-179`（开源段）；`AboutPage.xaml.cs:36-63`（串表装配）、`:65-79`（引擎信息）、`:82-86`（外链经 `NativeLauncher.OpenAsync`；`NativeLauncher.cs:26` 走 `Launcher.LaunchUriAsync`） |
| WinUI 串表规则：R5 中文值须能在 Vue 字典 `engine/gui/src/lang/zh-CN.mjs` 的值集合里找到或列 `ZH_NATIVE_ONLY`；R6 en 值同样须对上 Vue `en.mjs` 或列 `EN_OVERRIDES`；R9 `.cs` 中文字面量须 `// i18n-ignore` 或有理由；Vue 本轮不改——新键怎么过 R5/R6 由设计照既有白名单做法写清 | 成立（实读），已落 D-UC-7 | `tools/check-res-keys.mjs:114-232`（R5/R6 与两个白名单：`ZH_NATIVE_ONLY` 在 `:129-185`，`EN_OVERRIDES` 在 `:188-196`）；`:214-216` 一行关键规则：zh 原生独有且在 `ZH_NATIVE_ONLY` 里就 `continue`，R6 的 en 不再对账；`:226-229` 会反过来抓白名单冗余。新键全部进 `ZH_NATIVE_ONLY`，zh 值逐字核对不与 Vue 字典值撞车（见 D-UC-7 实跑记录） |
| 规则：ER-04 人话文案、ER-05 敏感信息零明文、DR-03 同步 README 与手册、WinUI README 的工程结构 / 布局约定 / 冒烟边界 | 成立，已纳入 | ER-04 / ER-05 在 `.claude/rules/engine-rules.md:26-27`；DR-03 在 `:66`；WinUI README 布局约定 `engine/gui-winui/README.md:168-216`、冒烟边界 `:218-245`；文案逐字定稿与文档清单在 D-UC-7、D-UC-14 |
| 另一会话在并行改 `engine-manifest.json`（ownership）与 `profiles/dotnet-*` | 成立，已避开 | 本轮只写 `engine/design/engine-gui-update-check/`；引用 `engine-manifest.json:6` 只读，不修改 |

### 0.3 场景清单

只有一种角色：工作台使用者（本机单人工具）。

| 编号 | 场景 | 期望结果 |
|------|------|---------|
| S-UC-1 | 仓库已公开、线上有比当前新的 `client-v*` 正式 Release | 关于页「版本检查」显示最新客户端版本与「发现客户端新版本…」；出现「下载新版本」按钮；壳层顶部出现可关闭的更新提示条 |
| S-UC-2 | 线上没有比当前新的客户端正式版 | 关于页显示「客户端已是最新版本」；不出现下载按钮，不出现壳层提示条 |
| S-UC-3 | 线上有更新的 `client-latest` 预发布，或只有 draft / prerelease 的 `client-v*` Release | 都不计入正式版；按 S-UC-2 处理 |
| S-UC-4 | 历史 `v1.x` 共版 Release / 引擎线 `v*` tag 出现在列表里 | 不作为客户端版本；只进引擎线比较 |
| S-UC-5 | 引擎线最新 `v*` 高于内置引擎版本（无更新客户端正式版） | 关于页显示最新引擎版本与「内置引擎落后：内置 X，最新 Y，建议更新客户端」；壳层顶部出现 Warning 提示条 |
| S-UC-6 | 客户端线与引擎线都更高 | 两行状态同时如实显示；壳层提示条优先提示客户端新版本；下载按钮指向该客户端正式 Release |
| S-UC-7 | 仓库仍是 private（匿名 API 404）、断网、超时、403/429 限流、返回非 JSON | 不弹错、不打断启动；关于页各行显示 `—` 与「暂时查不到最新版本，稍后可以再试」；诊断日志记原因；「检查更新」按钮可重试 |
| S-UC-8 | 用户打开关于页（启动检查结果仍在 30 分钟内） | 直接显示内存里的上次结果，不再发请求 |
| S-UC-9 | 用户点「检查更新」 | 进入「正在检查更新…」态（按钮禁用、显示进度环）；完成后刷新状态；并发点击不重复发请求 |
| S-UC-10 | 用户点「下载新版本」 | 经 `NativeLauncher.OpenAsync` 用系统浏览器打开该 Release 的 `html_url`（无效或缺失时回退到仓库 Releases 页） |
| S-UC-11 | 用户把界面切成英文 | 版本检查段与壳层提示条的全部文案切英文，英文界面无 CJK / 全角标点 / 越界 |
| S-UC-12 | 启动时发现新版本，用户关闭壳层提示条后再切页 | 本次会话不再自动弹出；关于页仍可查看与手动检查 |
| S-UC-13 | 直接运行构建输出目录（`bin/…`）里的 exe，缺 `engine-root` | 启动失败页提示「找不到内置引擎（engine-root）——请运行发布目录或安装包里的客户端，不要直接运行构建输出目录里的 exe」 |
| S-UC-14 | 发布目录正常但 PATH 没有 node，或 node 启动后端口 20s 内没就绪 | 启动失败页保持原文案「本机服务启动失败——请确认已安装 Node.js（v18+）且在 PATH 中」 |
| S-UC-15 | 已装旧客户端的用户 | 不受影响：本模块不改服务端接口、不新增设置键、不改引擎闭包内容；旧客户端继续按旧行为工作 |

### 0.4 入口假设与代码不一致或需补充的事实

1. **关于页当前把外链常量写在私有字段里**：`AboutPage.xaml.cs:12` 的 `RepoUrl` 与本次 GitHub API 需要的 owner/repo 是同一仓库；设计把它迁到 `UpdateCheckCore` 的公共常量，避免两处漂移（D-UC-4）。
2. **启动失败当前只有一条文案且会被语言切换重写**：`ShellViewModel.BootAsync` 失败时写死 `Shell.BootFailed`（`ShellViewModel.cs:66-70`）；`MainWindow.ApplyShellStrings` 又无条件把 `BootErrorBar.Message` 设成 `S("Shell.BootFailed")`（`MainWindow.xaml.cs:334`）。只改 `ServerHost` 返回值不够：失败原因必须存在 `ShellViewModel` 里，语言切换时按原因重取对应文案（D-UC-10）。
3. **`ServerHost.EnsureServerAsync` 目前只返回 `bool`**（`ServerHost.cs:44`）：三种失败（`server.js` 缺失 `:54-59`、spawn 失败 `:69-78`、端口等待超时 `:89-100`）被压成同一个 `false`；需改成能区分原因的返回值（D-UC-10）。
4. **WinUI 冒烟当前没有网络隔离**：`smoke-ui` 的 `StartShell` 只设隔离 HOME/TEMP（`tools/smoke-ui/Program.cs:1402-1432`）。实现新检查后若不给测试进程注入本地 stub，冒烟会去打真实 GitHub（private 下 404，虽静默但不确定）。设计在冒烟驱动 `Main` 的第一次 `StartShell` 之前起本地 `HttpListener` stub，并由 `StartShell` 默认把 stub 地址写入每个子壳的 `ENGINE_GUI_UPDATE_API_BASE`（既有调用自然覆盖；D-UC-12）。
5. **关于页的自动化键名有两种来源**：关键值元素显式写 `AutomationProperties.AutomationId`（如 `AboutClientVer` 在 `AboutPage.xaml:71`），而 `ClientVerKey` 等没有显式 AutomationId 的元素在 UIA 里按 `x:Name` 也能被 `FindId` 命中（`tools/smoke-ui/Program.cs:8769-8779` 的 P6-B8 就是这样断言的）。新元素一律显式给 AutomationId，避免依赖隐式行为（D-UC-6）。
6. **关于页已有内容会被英文泄漏/越界扫描覆盖**：P6-B8 切 en 后对关于页做 `ScanLeaksPage` / `ScanOutOfBoundsPage`（`Program.cs:8779`、扫描实现 `:9115-9295`）。新文案 en 值必须纯 ASCII、空格规则合规；新行不得把按钮/文本挤出窗口（D-UC-7、D-UC-12）。

### 0.5 考古结论（按当前代码，引用带行号）

**关于页与壳**

- `Views/AboutPage.xaml`：根部 `ScrollViewer` 关横向滚动、内容列 `MaxWidth="760"` 居中（`:14-20`）；信息四行在 `SectionBorderStyle` 卡内（`:57-116`，四行按键名 `x:Name` 为 `ClientVerKey / EngineCliKey / EngineRootKey / RuntimeKey`，值 `AutomationId` 为 `AboutClientVer / AboutEngineCli / AboutEngineRoot / AboutRuntime`）；开源五行（`:119-179`，外链 `AboutRepoLink / AboutReleasesLink / AboutIssuesLink`）。值区有 `IsTextSelectionEnabled="True"`（`:73` 等）。
- `Views/AboutPage.xaml.cs`：`RepoUrl` 私有常量 `https://github.com/xyztony999/ai-project-engine`（`:12`）；`AppVersion` 读程序集版本并输出 `Major.Minor.Build`（`:27-34`）；`ApplyStrings` 装配全部文案后 `_ = LoadEngineInfoAsync()`（`:36-63`）；`LoadEngineInfoAsync` 调 `Api.GetSettingsAsync()` 取 `EngineVersion` / `EffectiveRoot`（`:65-79`）；外链点击走 `NativeLauncher.OpenAsync`（`:82-86`）。
- `Infrastructure/NativeLauncher.cs`：`OpenAsync` 校验绝对 URL 后调 `Launcher.LaunchUriAsync`，打不开只记日志 `外链打开: …` / 失败（`:26` 起）；协议白名单 http/https/mailto（`:15-17` 附近）。
- `App.xaml` 现有可复用样式/资源键：`SectionBorderStyle`（`:28-30`）、`SectionHeadStyle`（`:99`）、`HintTextBlockStyle`（`:100-103`）、`CriticalTextBlockStyle`（`:107-109`）、`CautionTextBlockStyle`（`:110-112`）、`QuietButtonStyle`（`:240-242`）；强调色按钮用系统 `{ThemeResource AccentButtonStyle}`（`MainWindow.xaml:88`、`SettingsPage.xaml:68`）。卡片/芯片等已有资源，无硬编码色约定见 README `:212-214`。
- `MainWindow.xaml`：`NavigationView` 内容只有 `<Frame x:Name="RootFrame" />`（`:68`）；启动遮罩 `BootPanel` 里 `InfoBar x:Name="BootErrorBar"`（`:82-86`），下接 `BootRetry` / `BootExit`（`:87-90`）。
- `MainWindow.xaml.cs`：`ApplyShellStrings` 在 `:321-340`（其中 `:334` 无条件设 `BootErrorBar.Message = S("Shell.BootFailed")`）；`BootAsyncCore` 失败分支打开 `BootErrorBar` 与动作区（`:425-436`）；`FinalizeBootUi`（`:447-458`）；语言切换会 `ApplyShellStrings` 并重建当前页（`:371-375`）；`UiWrite` 逐写兜底（`:96-106`）与 `DispatcherQueueSynchronizationContext` 安装（`:29-46`）。
- `ViewModels/ShellViewModel.cs`：`BootAsync` 调 `ServerHost.EnsureServerAsync(ct)`（`:54-73`），失败时 `SetBootState(ShellBootState.Failed, LocalizationService.GetString("Shell.BootFailed"))`（`:66-70`）；`CurrentSettings` 与 `NoteSettings`（`:37-38`、`:107-112`）供壳读取当前引擎版本。

**启动链路与三种失败**

- `Infrastructure/ServerHost.cs`：`EnsureServerAsync` 先探活端口占用即复用（`:44-50`）；“exe 所在目录/engine-root/engine/gui/server.js” 不存在 → 记日志并 `return false`（`:54-59`）；`Process.Start("node", …)` 抛异常 → 记日志并 `return false`（`:69-78`）；`WaitPortAsync` 20s 轮询（`:89-100`）超时 → 记日志并 `return false`（`:98-99`）。`AppContext.BaseDirectory` 相对定位意味着 构建输出目录没有 `engine-root/`（csproj 只在 `CopyToPublishDirectory` 拷贝，`EngineGuiWinUI.csproj:65-86`）时必然走到第 1 种失败。
- `Infrastructure/EngineApi.cs`：`SettingsInfo` 含 `EngineVersion`（`:30-42`）；`GetSettingsAsync` 走 `GET api/settings`（`:99-103`）；本机服务 HttpClient 禁代理、30s 超时（`:86-94`）——该 HttpClient 只给本机服务用，不用于 GitHub 请求。
- 现有启动失败文案：zh `Shell.BootFailed` =「本机服务启动失败——请确认已安装 Node.js（v18+）且在 PATH 中」、en =「Failed to start the local service — make sure Node.js (v18+) is installed and on PATH」（`Strings/zh-CN/Resources.json:13`、`Strings/en-US/Resources.json:13`）。

**版本与发版**

- 客户端版本：`EngineGuiWinUI.csproj:32` `<Version>1.2.0</Version>`（注释写明与发版 tag 一致）；`build-winui.yml:42-61` 校验 `client-v*` tag 与 csproj `<Version>` 一致；`RELEASING.md:45-51`。
- 引擎版本：`engine-manifest.json:6` `engine.version` = `1.2.0`；三处同步（manifest、`engine/cli/package.json:3`、`engine/gui/package.json:3`，均 1.2.0）；`build-winui.yml:62-67` 读 manifest 引擎版本并写入 Release 标题/正文（`:138`、`:141`）。
- 客户端发布闭包拷贝项（`EngineGuiWinUI.csproj:79-85`）：`engine-manifest.json`、`engine/cli/package.json`（`:80`）、`engine/cli/lib/**`（`:81`）、`engine/gui/server.js`（`:82`）、`engine/gui/lib/**`（`:83`）、`engine/doc-center/**`（`:84`）、`profiles/**`（`:85`）——`engine/cli/package.json` 不在 `engine/cli/lib/**` 里，`engine/gui` 只拷 `server.js` 与 `lib/**`；`RELEASING.md` 里定案文字逐字照抄不动（D-UC-11）。
- 正式客户端 Release 形态（`build-winui.yml:133-146`）：仅 `client-v*` tag 触发；资产 `engine-gui-winui-X.Y.Z-win-x64.zip` 与 `engine-gui-winui-X.Y.Z-setup-win-x64.exe`；标题 `engine-gui client vX.Y.Z（WinUI 原生客户端 · 内置引擎 内置引擎版本）`。
- `client-latest` 预发布（`build-winui.yml:147-163`）：`main` 推送时删除重建，`--prerelease`，tag 为 `client-latest`，客户端版本 `0.0.0-短 sha`——不匹配 `client-vX.Y.Z` 且带 prerelease 标记。（2026-12-21 用户定案：main 推送不再建 `client-latest` 预发布，只传 Actions 构建产物，Releases 只留正式版；客户端的过滤规则不变——仍排除草稿/预发布/非 `client-v*` 标签。）
- 历史共版 Release：`RELEASING.md:94` 写明 `v1.0.0` ~ `v1.1.5` 是拆分前共版 Release，其 tag 是 `v*` 而非 `client-v*`。
- `RELEASING.md`：核心原则在 `:3-7`（`:7` 现写「两条线互不强制：改引擎不必发客户端，改客户端不必发引擎」——与新约定冲突，必须改）；引擎发版节 `:11-17`；客户端发版节 `:19-23`；不发版节 `:25-29`；版本号方案 `:31-51`；checklist A 引擎 `:61-72`、B 客户端 `:74-84`；安装升级口径 `:96-99`。

**串表与冒烟**

- `tools/check-res-keys.mjs` 头注 14 条规则 `:1-18`；R5/R6 实现 `:114-232`；原生白名单 `ZH_NATIVE_ONLY` `:129-185`（现有 `Shell.BootFailed` 已在 `:132`）；`EN_OVERRIDES` `:188-196`；R5 冗余检查 `:226-229`；`KEY_PREFIX` 含 `Shell` 与 `PageAbout`（`:305`）；R9 代码硬编码扫描 `:332-346`；R14 术语锁定 `:348-368`。
- `tools/smoke-ui/Program.cs`：头注断言面 A–H `:1-25`；E 段关于页断言（`AboutClientVer`、`AboutRepoLink`、`AboutInfoHead`）`:603-610`；P6-B8 en 关于页三键 `:8769-8779`；泄漏/越界扫描 `:9115-9295`（`LeakDataIds` 排除表 `:9140-9176`）；`StartShell` `:1402-1432`；命令行参数 `:1361-1375`（已有 `--p3only/--p4only/--p5only/--p6only/--pmonly/--osonly`，按 `--osonly` 形状加 `--uconly`）。
- `tools/smoke.ps1`：健康路径发布并起壳（`:70-151`）；日志负面断言匹配 `绑定失败|spawn 失败|未在 20s 内就绪|失败 (Win32 |GET /api/settings 失败|PUT /api/settings 失败`（`:186-192`）。
- `tools/smoke-ui.ps1`：独立发布目录 + 构建 FlaUI 驱动 + `dotnet run --project`（`:38-57`）；目前无透传 only 参数，需加 `-UcOnly`（D-UC-12）。
- Vue 字典 `gui.about.*` 在 `engine/gui/src/lang/zh-CN.mjs:396-411` 与 `en.mjs:396-411`；现有 WinUI 键与值逐字对应 `Strings/{zh-CN,en-US}/Resources.json` 的 `PageAbout.*`（如 zh `:119-133`、en `:119-133`）。本轮 Vue 不改。

## 1. 决策

### D-UC-1 需求范围：WinUI 客户端两线版本检查 + 启动失败提示分因

- **决策**：
  1. 本模块只改 `engine/gui-winui/`（WinUI 桌面客户端）与文档 `RELEASING.md` / README / 手册；不改 `engine/gui/`（Vue 过渡客户端）、不改 `engine/cli/`、不改 `engine/gui/server.js`、不改 `engine-manifest.json`、不改 `profiles/`。
  2. 做三件事：① 客户端线更新检查（GitHub Releases 的 `client-v*` 正式版）；② 引擎线版本检查（GitHub tags 的 `v*`）与关于页/壳层提示；③ 启动失败提示按原因区分（缺 `engine-root` vs 缺 node/端口超时）。
  3. 明确不做：引擎热更新；拆引擎与客户端两仓；客户端登录 GitHub / 存 token；自动下载/静默安装；插件/市场版本检查；Vue 界面任何改动；`client-latest` 预发布通道纳入正式更新判断。
  - **2026-12-21 增量（用户选定「能力增量」方向）：应用内下载安装包（手动触发，仍不做自动下载 / 静默安装）**——有新的客户端正式版且 Release 带合格资产时，关于页多出一个「下载并打开安装包」按钮：`UpdateCheckCore.PickUpdateAsset` 取资产（`*-setup-win-x64.exe` 优先、回落 `*-win-x64.zip`，URL 须过 `IsAllowedAssetUrl`＝https + host github.com），`UpdateCheckService.DownloadUpdateAssetAsync` 流式下载到 `%TEMP%/engine-gui-updates/<文件名>`（文件名白名单 `.exe/.zip` 基名、先写 `.part` 再改名、无总超时靠取消令牌），完成后 `.exe` 直接启动安装程序、`.zip` 打开所在文件夹；进度/失败/取消只改状态文案并记日志。原「下载新版本」按钮（开浏览器）保留，无合格资产时只显示它。
- **理由**：用户定案第 1、2、3、6 条与入口假设；客户端是独立发布线（`RELEASING.md:4-6`、`engine/gui-winui/README.md:8-10`），内置引擎随 `client-v*` 安装包走（`EngineGuiWinUI.csproj:65-86`），两线检查都在客户端本地完成最直接，不需要服务端新增端点或改引擎闭包。启动失败提示 bug 的根因在客户端壳的 `ServerHost`（构建输出不带 `engine-root`），顺手修也只在客户端壳内。
- **备选**：① 把检查放到服务端 `server.js` 提供 `/api/update-check` —— 需要改引擎闭包与服务端，Vue 也会经过，违背「Vue 不动」且扩大发布面；② 拆引擎与客户端两仓 —— 用户已讨论定案不做（背景：插件与客户端是同一引擎代码的两个包裹副本）；③ 让 `client-latest` 也参与提示 —— 预发布是主干滚动构建，不是正式版（`RELEASING.md:99`），用户定案不计。
- **影响面**：`engine/gui-winui/Infrastructure/` 新增三个文件（`UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs`）、`Views/AboutPage.xaml(.cs)`、`MainWindow.xaml(.cs)`、`ViewModels/ShellViewModel.cs`、`Infrastructure/ServerHost.cs`、`Infrastructure/Services.cs`、`Strings/{zh-CN,en-US}/Resources.json`、`tools/check-res-keys.mjs`、`tools/smoke-ui/`、`tools/smoke-ui.ps1`、`RELEASING.md`、根 README、`engine/gui-winui/README.md`、`engine/manual/04-workbench.md`、`engine/manual/08-maintenance.md`。不影响本机服务 API 与既有项目数据。

### D-UC-2 版本真源与语义化比较规则

- **决策**：
  1. **客户端当前版本**：沿用关于页现有取法——`typeof(AboutPage).Assembly.GetName().Version` 的 `Major.Minor.Build`（`AboutPage.xaml.cs:27-34`）；实现时提取成 `UpdateCheckCore` 可复用的取法/解析函数，关于页「客户端版本」与检查比较用同一份值，不另读 `package.json` 或设置。
  2. **内置引擎当前版本**：沿用关于页「引擎 CLI」行的来源——`GET /api/settings` 的 `settings.engineVersion`（`AboutPage.xaml.cs:65-79`、`EngineApi.cs:30-42`）；服务端 settings 失败时按 `—` 显示，且不参与比较。
  3. **版本格式**：两条线都只认严格三段语义化版本 `MAJOR.MINOR.PATCH`（十进制数字，非负，int 范围内）；客户端 tag 正则 `^client-v(\d+)\.(\d+)\.(\d+)$`，引擎 tag 正则 `^v(\d+)\.(\d+)\.(\d+)$`；当前版本字符串按 `^v?(\d+)\.(\d+)\.(\d+)$` 容忍前导 `v`（现有值不带）。带预发布后缀（`-rc.1`）、构建后缀（`+...`）、少段/多段、非数字一律不认。
  4. **比较**：按 `Major` → `Minor` → `Patch` 数值比较（`1.10.0 > 1.9.9`）；`latest > current` 才算有新版本；`latest == current` 或 `latest < current`（例如本地开发构建高于线上正式版）一律按「已是最新」显示，不提示降级。
  5. **显示**：界面只显示不带前缀的 `X.Y.Z`（与现有 `AboutClientVer` / `AboutEngineCli` 的显示口径一致，`AboutPage.xaml.cs:32`、`:70`）；`v` / `client-v` 前缀只用于解析 tag，不上屏。
- **理由**：用户定案与入口假设明确两个真源；`client-v1.2.0` 与 `v1.2.0` 形态在 workflow 与 RELEASING 已固定（`build-winui.yml:47-50`、`RELEASING.md:40-49`）；严格三段解析能自然排除 `client-latest`、`0.0.0-短 sha`、历史 `v*` 误入客户端线，也排除带后缀的测试 tag。
- **备选**：① 用 NuGet `NuGetVersion` / 第三方 semver 库 —— 需要新依赖或引入不必要解析面，本仓 WinUI 不引第三方 UI 库且新包要动 `packages.lock.json`（README `:15-19`），不选；② 客户端版本从 `engine-manifest.json` 或新增设置键读 —— 会多一个事实源且改动引擎闭包，不选；③ 接受预发布 tag 并按 semver 预发布规则排序 —— 用户定案只认正式版，且 `client-latest` 根本不是 semver 三段，不选。
- **影响面**：`Infrastructure/UpdateCheckCore.cs` 纯函数（`SemVer`、`TryParseClientTag`、`TryParseEngineTag`、`TryParseCurrentVersion`、`Compare`）；`UpdateCheckService` 调用；冒烟 UC-01 直接测；关于页显示值不变。

### D-UC-3 GitHub REST 取数规则（两线并行、分页、过滤与静默）

- **决策**：

  | 项 | 客户端线 | 引擎线 |
  |----|----------|--------|
  | 端点 | `GET {apiBase}/repos/{owner}/{repo}/releases?per_page=100&page={n}` | `GET {apiBase}/repos/{owner}/{repo}/tags?per_page=100&page={n}` |
  | 使用字段 | `tag_name`（string）、`draft`（bool）、`prerelease`（bool）、`html_url`（string）、`published_at`（可选 string） | `name`（string）；`commit.sha` 不读取 |
  | 过滤 | `draft == false` 且 `prerelease == false` 且 `tag_name` 匹配 `^client-v(\d+)\.(\d+)\.(\d+)$` | `name` 匹配 `^v(\d+)\.(\d+)\.(\d+)$` |
  | 取值 | 取过滤后 `SemVer` 最大的一条；同版本多条时取 `published_at` 较晚者（无法解析时保留先出现者）；`LatestClientReleaseUrl` 取该条 `html_url`（必须是绝对 `https` URL，否则回退 `ReleasesUrl`） | 取过滤后 `SemVer` 最大者；不做 Release 查询（引擎 `v*` 不发 GitHub Release） |

  1. **分页**：`per_page=100`；从 `page=1` 起，最多 5 页（500 条）；每页响应若带 RFC 5988 `Link` 头且含 `rel="next"` 则继续下一页；没有 `Link` 时若本页返回条数 == 100 也继续下一页（上限 5 页）；返回少于 100 条或到上限即停。必须遍历收集后再比大小，不依赖 API 默认排序（`/tags` 不保证按版本排序）。
  2. **请求头**：`Accept: application/vnd.github+json`、`X-GitHub-Api-Version: 2022-11-28`、`User-Agent: engine-gui-winui/当前客户端版本`（GitHub REST 要求非空 UA）；**不发送** `Authorization`，不读任何 token/环境变量凭据（ER-05）。
  3. **超时与并发**：两线各自独立请求、并行发出（`Task.WhenAll`），每条线的整体超时 8 秒（`CancellationTokenSource` 计时 + `HttpClient.Timeout` 兜底）；一条失败不影响另一条出结果。GitHub 请求使用系统默认代理（与 `EngineApi.cs:88-93` 本机服务 `UseProxy=false` 不同）；若 `apiBase` 是回环地址（`127.0.0.1` / `localhost` / `::1`，本地 stub）则禁用代理，避免系统代理截走。
  4. **错误静默分类**：非 2xx（含私有仓库匿名访问的 **404**、403、429、5xx）、`HttpRequestException`、超时 `TaskCanceledException`、响应非 JSON / 数组形状不符 / 字段类型不符 → 该线结果记为「查不到」；只写一行诊断日志（如 `ServerHost.Log($"更新检查失败: releases HTTP 404")`，日志前缀不得命中 `smoke.ps1:189` 的既有失败模式），不抛到界面、不弹窗、不生成 InfoBar 错误条、不自动重试。两线都失败也不影响启动。
  5. **结果 DTO 与 JSON 解析（写死为 `[JsonPropertyName]` 显式映射，不用 `JsonSerializerDefaults.Web`）**：GitHub Releases 返回 snake_case 字段，必须显式映射——`GitHubReleaseDto` 的 `TagName` / `Draft` / `Prerelease` / `HtmlUrl` / `PublishedAt` 分别标 `[JsonPropertyName("tag_name")]` / `[JsonPropertyName("draft")]` / `[JsonPropertyName("prerelease")]` / `[JsonPropertyName("html_url")]` / `[JsonPropertyName("published_at")]`；`GitHubTagDto.Name` 标 `[JsonPropertyName("name")]`（`commit` 等未知字段忽略、不强类型）。解析统一由 `UpdateCheckCore.TryParseReleasesJson(string json, out List<ReleaseCandidate>)` 与 `TryParseTagsJson(string json, out List<string>)` 完成：`System.Text.Json.JsonSerializer.Deserialize` 默认选项（不设 Web 命名策略），根不是数组、JSON 坏、字段类型不符（`JsonException`）→ 返回 false，该线按「查不到」处理；解析成功后再过滤与取最大。内存结果记录仍为 `UpdateCheckSnapshot(CheckedAt, ClientCheckOk, LatestClient, LatestClientTag, LatestClientUrl, EngineCheckOk, LatestEngine, LatestEngineTag)`。
- **理由**：GitHub 的 releases 列表与 tags 列表是公开 REST 资源，匿名可读（仓库公开后）；`client-latest` 与历史共版 Release 靠前缀/标记双保险排除；分页上限与 8s 超时保证离线/限流时不会拖慢；静默符合入口假设与 ER-04（不把网络噪音推给用户）。
- **备选**：① 用 `releases/latest` 端点 —— 它按创建时间取最新且会把预发布/草稿条件混进来（且 `client-latest` 是 prerelease 也不合适），无法同时做客户端线与引擎线；② 只用第一页不翻页 —— 当前数量少，但 100 条以后会静默漏掉旧版本，加上翻页成本很低；③ 用 GraphQL API —— 需要 token，违背 ER-05；④ 显示具体错误原因（404 = 私有仓） —— 用户定案失败要静默，原因只进日志。
- **影响面**：`UpdateCheckCore.cs`（解析/过滤/状态枚举）、`UpdateCheckService.cs`（HttpClient、分页、日志）；不新增服务端路由与依赖包；`packages.lock.json` 不变。

### D-UC-4 仓库常量与冒烟可注入：单一事实源 + 测试环境变量

- **决策**：
  1. 新建 `Infrastructure/UpdateCheckCore.cs`（无 WinUI 依赖），顶部集中常量：
     - `RepoOwner = "xyztony999"`、`RepoName = "ai-project-engine"`
     - `RepoUrl = "https://github.com/xyztony999/ai-project-engine"`、`ReleasesUrl = RepoUrl + "/releases"`
     - `DefaultApiBase = "https://api.github.com"`
     - `ApiBaseEnvVar = "ENGINE_GUI_UPDATE_API_BASE"`
  2. `ApiBase` 解析：环境变量非空且是绝对 `http`/`https` URL 时使用它（去掉末尾 `/`），否则用 `DefaultApiBase`；非法值回退默认并记日志（仅诊断，不上屏）。该变量只用于本地/冒烟把请求指到 stub，产品界面不暴露，不写入任何配置文件。
  3. `AboutPage.xaml.cs:12` 的私有 `RepoUrl` 迁到引用 `UpdateCheckCore.RepoUrl`（关于页仓库链接、发布下载链接 `RepoUrl + "/releases"` 也改用 `ReleasesUrl` / 拼 `/issues`），保持现有链接与 AutomationId 不变；下载按钮目标 URL 由 `UpdateCheckCore.PickReleaseUrl(latestRelease)` 统一生成：`html_url` 是绝对 `https` URL 就用它，否则回退 `ReleasesUrl`。
  4. 不引入任何真实凭据、token、账号配置；owner/repo 是仓库既有公开链接常量（`AboutPage.xaml.cs:12`），不属于 ER-05 敏感信息。
- **理由**：常量一处定义，关于页链接与更新检查同源；冒烟要在不访问真实 GitHub、不依赖仓库公开状态的前提下稳定测各态，环境变量是最小注入面，不改 `LaunchOptions` 启动参数面（`LaunchOptions.cs` 只有 `--port` / `--mutex-name`），也不污染用户设置。
- **备选**：① 加命令行参数 `--update-api-base` —— 也能注入，但会新增公开启动参数并要同步 README/冒烟启动器；② 写在设置文件里 —— 客户端设置是服务端 `settings.json` 的键，会动引擎闭包与 Vue 共用契约，不选；③ 硬编码不可覆盖 —— 冒烟只能打真实 GitHub，无法测私有仓以外的各态。
- **影响面**：`UpdateCheckCore.cs`、`AboutPage.xaml.cs`、`UpdateCheckService.cs`、冒烟驱动启动壳时设置环境变量（`Program.cs:1402-1432` 的 `StartShell` 默认从驱动已启动的 stub 取地址写入 `ENGINE_GUI_UPDATE_API_BASE`，既有调用自然覆盖；可选参数只用于额外覆盖）；README 说明该测试用变量。

### D-UC-5 请求时机、缓存频率与静默策略

- **决策**：
  1. **启动后自动检查一次**：`MainWindow` 在启动流程就绪后（`FinalizeBootUi` 之后，`MainWindow.xaml.cs:447-458`）触发一次后台 `CheckAsync(force: false)`；不阻塞启动遮罩、不等待结果、失败静默。每次进程启动最多自动发起一轮（两线各 1 次请求，正常单页一轮共 2 个请求）；不设定时轮询。
  2. **打开关于页**：`AboutPage` 进入/重建（`PageBase.cs:105-109` 调 `ApplyStrings`）时调用 `CheckAsync(force: false)`：内存里没有结果或距 `CheckedAt` 超过 **30 分钟**才重新请求；30 分钟内直接复用缓存（含上次失败结果）；同时读 `GET /api/settings` 取当前内置引擎版本用来比较；读到 settings 后调用 `Shell.NoteSettings(s)`（与设置页/列表页同一入口，`ShellViewModel.cs:107-112`）让 `Services.Shell.CurrentSettings` 带上 `EngineVersion`，壳层 `ApplyUpdateBar` 统一从 `CurrentSettings` 取内置引擎版本并订阅 `SettingsChanged`——即使启动那次 settings 失败、后来关于页才读到版本，壳层提示条也能拿到；关于页 settings 读取失败则不调 `NoteSettings`，引擎当前版本按未知处理（`EngineVersionUnknown`）。
  3. **手动「检查更新」按钮**：`CheckAsync(force: true)` 强制新请求；进行中禁用按钮并显示进度，防重入。
  4. **单飞与缓存范围**：`UpdateCheckService` 用锁/共享 `Task` 保证同一时刻只跑一轮；结果只存进程内存（`Snapshot`），重启即清空；不写 `settings.json`、不写本地缓存文件、不记住凭据；`CheckedAt` 为 `DateTimeOffset.UtcNow`。
  5. **静默策略**：失败（404/403/429/超时/断网/坏 JSON）不弹任何对话框/错误 InfoBar/toast，只在 `ServerHost.Log` 留一行；关于页显示轻声态「暂时查不到最新版本，稍后可以再试」，按钮可重试；壳层提示条不出现。仓库私有期间整条链路自然保持安静，仓库公开后无需改代码即可生效。
  6. **线程与页面生命周期**：`CheckAsync` 的续体回 UI 线程（`MainWindow.xaml.cs:29-46` 已安装同步上下文）；`MainWindow` / `AboutPage` 写控件统一经 `UiWrite` 或 `IsLoaded` 守卫；`AboutPage` 离开后迟到的结果不写已卸载元素；`UpdateCheckService` 提供 `Changed` 事件，壳层与关于页订阅后刷新，并各自在 `Unloaded` 时退订（页面重建不泄漏）。
- **理由**：启动自动查保证用户不用先点关于页就能看到壳层提示；30 分钟缓存 + 单飞避免每次切页/点按钮都打 GitHub（匿名 API 60 次/小时/IP，`RELEASING.md` 与 GitHub 文档口径）；只存内存符合 ER-05 零凭据与最小持久化面。
- **备选**：① 只在关于页打开时查、不做启动自动查 —— 无法满足「发现新版本提示更新」的主动触达，用户不打开关于页就不知道；② 每次打开关于页都查 —— 切换标签页/语言重建会重复请求，易触限流；③ 把上次检查时间存进设置或本地文件 —— 引入持久化与跨版本清理问题，本轮不必要；④ 失败弹错误条/提示 —— 违背静默定案。
- **影响面**：`UpdateCheckService.cs`、`Services.cs` 增 `UpdateCheck` 单例、`MainWindow.xaml.cs` 启动后触发与提示条、`AboutPage.xaml.cs` 进入时刷新；冒烟 UC-02/UC-08/UC-11 覆盖请求次数与缓存。

### D-UC-6 关于页「版本检查」交互规格（新增卡片、各态、AutomationId、布局与无障碍）

- **决策**：
  1. **位置与结构**：在 `AboutPage.xaml` 的信息四行卡片（`:57-116`）与开源五行卡片（`:119-179`）之间新增第三个 `Border Style="{StaticResource SectionBorderStyle}"`，内部 `StackPanel Spacing="8"`，沿用现有信息行的 `Grid ColumnSpacing="16"` 两列布局（标签列 `Auto`、`MinWidth="140"`；值列 `*`；`TextWrapping="Wrap"`；版本值 `IsTextSelectionEnabled="True"`，照 `AboutPage.xaml:68-114` 的写法）。关于页根 `ScrollViewer` 已禁横向滚动、内容列 `MaxWidth="760"` 居中（`:14-20`），内容变高时竖向滚动，不动 `OnAboutScrollSizeChanged`。
  2. **元素清单（新增）**：

     | 元素 | 类型 | AutomationId | 说明 / 各态 |
     |------|------|--------------|-------------|
     | 段标题 | TextBlock `SectionHeadStyle` | `AboutUpdateHead` | `PageAbout.UpdateTitle` |
     | 客户端最新版本标签 | TextBlock | `AboutClientLatestKey` | `PageAbout.ClientLatest` |
     | 客户端最新版本值 | TextBlock，可选中 | `AboutClientLatest` | 最新正式版 `X.Y.Z`；无结果/检查中/查不到显示 `—` |
     | 引擎最新版本标签 | TextBlock | `AboutEngineLatestKey` | `PageAbout.EngineLatest` |
     | 引擎最新版本值 | TextBlock，可选中 | `AboutEngineLatest` | 最新 `v*` tag 的 `X.Y.Z`；无结果/检查中/查不到显示 `—` |
     | 客户端状态行 | TextBlock `HintTextBlockStyle` | `AboutUpdateStatus` | 见下方状态表 |
     | 引擎状态行 | TextBlock，落后时切 `CautionTextBlockStyle`、其余 `HintTextBlockStyle` | `AboutEngineStatus` | 见下方状态表；检查中时 `Collapsed` |
     | 检查更新按钮 | Button `QuietButtonStyle` | `AboutCheckUpdateBtn` | `PageAbout.CheckBtn`；检查中禁用 |
     | 进度环 | ProgressRing `Width=16 Height=16` | `AboutUpdateRing` | 仅检查中 `IsActive=True` + `Visible`，其余 `IsActive=False` + `Collapsed`；`AutomationProperties.Name` = `PageAbout.Checking` |
     | 下载新版本按钮 | Button `AccentButtonStyle` | `AboutDownloadUpdateBtn` | `PageAbout.UpdateDownload`；仅客户端有新版本时可见；`AutomationProperties.HelpText` = 目标 URL（便于无障碍与冒烟核对，不额外显示 URL） |

  3. **状态表**（`Checking` = 服务单飞进行中；`Unavailable` = 该线取数失败；`CurrentUnknown` 仅引擎有专门文案）：

     | 状态 | 客户端行 `AboutUpdateStatus` | 客户端最新值 `AboutClientLatest` | 下载按钮 | 引擎行 `AboutEngineStatus` | 引擎最新值 `AboutEngineLatest` |
     |------|------------------------------|----------------------------------|----------|----------------------------|--------------------------------|
     | 检查中 | `PageAbout.Checking` | 保留上次值；无则为 `—` | 隐藏（避免旧目标误导） | `Collapsed` | 保留上次值；无则为 `—` |
     | 已是最新 | `PageAbout.ClientUpToDate` | 最新正式版 `X.Y.Z` | 隐藏 | `PageAbout.EngineUpToDate` | 最新 `v*` 的 `X.Y.Z` |
     | 有新的客户端版本 | `PageAbout.ClientNewAvailable`（`n1`=最新客户端，`n2`=当前客户端） | 最新正式版 `X.Y.Z` | 可见 | 独立按引擎结果（同上行规则） | 最新 `v*` 或 `—` |
     | 内置引擎落后 | 独立按客户端结果 | 最新正式版或 `—` | 按客户端结果 | `PageAbout.EngineBehind`（`n1`=内置引擎，`n2`=最新引擎），`CautionTextBlockStyle` | 最新 `v*` 的 `X.Y.Z` |
     | 查不到（客户端线失败） | `PageAbout.UpdateUnavailable` | `—` | 隐藏 | 若引擎线成功仍按成功显示；若也失败显示 `PageAbout.UpdateUnavailable` | 成功则最新值，否则 `—` |
     | 引擎当前版本读不到（settings 失败/值为 `—`） | 按客户端结果 | 按客户端结果 | 按客户端结果 | `PageAbout.EngineVersionUnknown` | 引擎线成功则显示，否则 `—` |

     说明：客户端线与引擎线相互独立，一行失败不掩盖另一行结果；引擎落后且客户端也新时，两行同时显示各自状态；下载按钮只看客户端线结果。
  4. **交互**：
     - 「检查更新」点击 → 进入检查中（按钮 `IsEnabled=false`，进度环显示，状态行 `PageAbout.Checking`）→ 两线结果回来后恢复按钮并按状态表刷新；按钮期间重复点击不触发新请求。
     - 「下载新版本」点击 → `NativeLauncher.OpenAsync(UpdateCheckCore.PickReleaseUrl(snapshot.LatestClientRelease))`（`NativeLauncher.cs:26` 同一出口、同一协议白名单；打不开只记日志）；打开目标写入按钮 `AutomationProperties.HelpText`。
     - 页面每次重建（语言切换/首启向导完成）都重新 `ApplyStrings` 并调用刷新逻辑；有缓存立即渲染，无缓存显示检查中；不因重建清空 `UpdateCheckService` 内存缓存。
  5. **布局与无障碍约定**：不新增任何硬编码颜色或应用级样式，只用现有 `SectionBorderStyle`、`SectionHeadStyle`、`HintTextBlockStyle`、`CautionTextBlockStyle`、`QuietButtonStyle`、`AccentButtonStyle`（`App.xaml:28/99/100/110/240` 与 `MainWindow.xaml:88`）；状态行切换样式通过 `Style` 属性而非直接赋 `Foreground`（README `:212-214`）；按钮文字由 `Content` 给出可读名（`AutomationProperties.SetName` 可显式同步）；所有带文字的控件保证 `MaxWidth` 内换行，不越出主窗口（P6 越界扫描）。
- **理由**：关于页已有「版本 / 来源」信息结构，新增卡片紧邻信息段最自然；两行状态分开能诚实表达两线独立结果，避免把「查不到」与「已是最新」混成一句；自定义 AutomationId 与现有关于页命名风格一致（`About*`）。
- **备选**：① 只加一行「检查更新」链接到浏览器，不在应用内显示状态 —— 不满足用户定案「关于页显示内置引擎版本与最新引擎版本、提示落后」；② 把版本检查放设置页 —— 关于页已有版本语义，且用户定案明确提到关于页；③ 用一个状态行拼合所有组合 —— 组合文案多、易掩盖部分失败，两行更直白。
- **影响面**：`AboutPage.xaml` 新增一个卡片与 10 个命名元素；`AboutPage.xaml.cs` 增刷新/渲染逻辑；`AboutPage.xaml:7-10` 头注更新；冒烟 UC-02~UC-12 按 AutomationId 断言。

### D-UC-7 中英文案逐字定稿与 `check-res-keys.mjs` 过关方式

- **决策**：

  1. **新增 16 个串表键（zh-CN / en-US 逐字）**：

     | 键 | zh-CN | en-US |
     |----|-------|-------|
     | `PageAbout.UpdateTitle` | 版本检查 | Update check |
     | `PageAbout.ClientLatest` | 客户端最新版本 | Latest client version |
     | `PageAbout.EngineLatest` | 引擎最新版本 | Latest engine version |
     | `PageAbout.CheckBtn` | 检查更新 | Check for updates |
     | `PageAbout.Checking` | 正在检查更新… | Checking for updates… |
     | `PageAbout.ClientUpToDate` | 客户端已是最新版本 | The client is up to date |
     | `PageAbout.ClientNewAvailable` | 发现客户端新版本 {n1}（当前 {n2}） | Client update {n1} is available (current {n2}) |
     | `PageAbout.EngineUpToDate` | 内置引擎已是最新版本 | The bundled engine is up to date |
     | `PageAbout.EngineBehind` | 内置引擎落后：内置 {n1}，最新 {n2}，建议更新客户端 | The bundled engine is behind: bundled {n1}, latest {n2}; update the client to get the latest engine |
     | `PageAbout.UpdateUnavailable` | 暂时查不到最新版本，稍后可以再试 | Could not check for updates right now; try again later |
     | `PageAbout.EngineVersionUnknown` | 没读到内置引擎版本，无法比较 | Could not read the bundled engine version to compare |
     | `PageAbout.UpdateDownload` | 下载新版本 | Download update |
     | `Shell.UpdateAvailable` | 发现客户端新版本 {n1}（当前 {n2}）——打开「关于」页下载 | Client update {n1} is available (current {n2}) — open About to download |
     | `Shell.EngineBehind` | 内置引擎落后：内置 {n1}，最新 {n2}——建议更新客户端，详情见「关于」页 | The bundled engine is behind: bundled {n1}, latest {n2} — update the client; see About for details |
     | `Shell.ViewAbout` | 查看 | View |
     | `Shell.BootFailedNoEngine` | 找不到内置引擎（engine-root）——请运行发布目录或安装包里的客户端，不要直接运行构建输出目录（bin）里的 exe | The bundled engine (engine-root) was not found — run the client from the release folder or installer instead of the exe in the build output folder (bin) |

     原有 `Shell.BootFailed`（zh「本机服务启动失败——请确认已安装 Node.js（v18+）且在 PATH 中」/ en「Failed to start the local service — make sure Node.js (v18+) is installed and on PATH」）保留不改，供缺 node/端口超时使用。
  2. **过关方式（Vue 本轮不改）**：在 `tools/check-res-keys.mjs` 的 `ZH_NATIVE_ONLY`（`:129-185`）追加这 16 条，每条附出处：
     - 所有 16 条：`'…': 'engine-gui-update-check 00-decisions D-UC-7（原生独有，Vue 本轮不改）'`
     - 理由：R5 规则（脚本 `:214-216`）规定 zh 值不在 Vue `zh-CN.mjs` 值集合里时必须列 `ZH_NATIVE_ONLY`，列了之后 `continue`，R6 的 en 对账自动跳过（脚本 `:216`；R6 头注 `:7` 也写明「zh 原生独有的键 en 自由」）。不新增 `EN_OVERRIDES` 条目（用不到）。
     - 新增键不得与 Vue 字典任意 zh 值撞车：撞车会走 R6 且可能触发 `ZH_NATIVE_ONLY 冗余`（脚本 `:226-229`）。设计阶段实跑核对（node 读 `engine/gui/src/lang/zh-CN.mjs` 的 488 个值，逐一比对 16 个 zh 新值）：**全部不撞车，0 冗余**；实现时保持上表 zh 值逐字不变即可。
     - 键前缀 `PageAbout.*` / `Shell.*` 已在 `KEY_PREFIX`（脚本 `:305`）内；所有新键在代码里以字面量出现在 `S("…")` 或 dotted 字面量中（`BootFailure.NoEngineKey = "Shell.BootFailedNoEngine"` 也命中 `KEY_PREFIX` 规则 `:314`），过 R7；每个新键至少一个引用点，过 R8（无死键）。
     - R9：新代码里中文只出现在串表与诊断日志（`ServerHost.Log(...)` 同行或行尾 `// i18n-ignore: 诊断日志`）；XAML 注释外不得出现中文/全角标点。
     - R4/R14/泄漏扫描：16 条 en 值全部纯 ASCII，不含 CJK/全角标点，不含 `Deactivated`/`inactive`/`activation area`/`Reactivate`/`Off` 禁用写法；`(` 前有空格、冒号后有空格、em dash 两侧有空格（P6 `LeakWhy` 规则 `Program.cs:9204-9214`），满足 en 界面泄漏扫描。
     - R3：带占位符的 4 条键 zh/en 均为 `{n1}`、`{n2}` 且序号连续；无 `{{`。
  3. **Vue 侧**：本轮不改 `engine/gui/src/lang/zh-CN.mjs`、`en.mjs`；R5/R6 的依赖登记原本就写明 Vue 退役轮再处理（脚本头注 `:16-17`），本模块不动它。
- **理由**：用户定案「Vue 过渡客户端不动」与 R5/R6 机制冲突时，既有白名单就是官方出口（`Shell.BootFailed` 等原生独有键已在 `:129-185` 先例）；新增键全部原生独有且值集合不撞车，过规则而不扩脚本规则。
- **备选**：① 把 16 条先加进 Vue 两份字典再对账 —— 违背「Vue 不动」，且 Vue 已退出发布线（README `:10`）；② 改 `check-res-keys.mjs` 跳过整个 `PageAbout`/`Shell` 前缀 —— 扩大豁免面、会掩盖既有键回归，不选；③ 复用现有 Vue 键凑文案 —— 没有语义对应（Vue 无版本检查文案），会造出误导值。
- **影响面**：两份 `Resources.json` 各追加 16 键；`check-res-keys.mjs` 的 `ZH_NATIVE_ONLY` 追加 16 行；`AboutPage.xaml.cs`、`MainWindow.xaml.cs`、`UpdateCheckCore.cs`/`BootFailure.cs` 引用这些键；无其他文件。

### D-UC-8 壳层更新提示条（MainWindow 顶部 InfoBar）

- **决策**：
  1. **位置**：`MainWindow.xaml:68` 把 `NavigationView` 内容从裸 `<Frame x:Name="RootFrame" />` 改为一个两行 `Grid`：`RowDefinition Height="Auto"` 放 `InfoBar x:Name="UpdateBar" AutomationProperties.AutomationId="ShellUpdateBar"`，`RowDefinition Height="*"` 放原 `RootFrame`；`UpdateBar` 初始 `IsOpen="False"`、`Visibility="Collapsed"`、`IsClosable="True"`、`Severity="Informational"`；`InfoBar.ActionButton` 内放 `Button x:Name="UpdateBarBtn" AutomationProperties.AutomationId="ShellUpdateBarBtn"`（内容 `Shell.ViewAbout`），点击导航到关于页（`NavigateTo(NavigationRegistry.AboutTag)`）。
  2. **显示条件与优先级**（`ApplyUpdateBar`，在启动检查完成、手动检查完成、语言切换、`Shell.SettingsChanged` 时调用）：
     - 若用户本次会话已关闭提示条（`UpdateCheckService.DismissShellNotice()`，关闭 `UpdateBar` 的 `Closed` 事件里置位）→ 保持隐藏，不再自动弹出；关于页不受影响。
     - 客户端有新版本 → `Severity=Informational`，`Message = S("Shell.UpdateAvailable", latestClient, currentClient)`，`ActionButton` 显示。
     - 否则若引擎线比内置引擎新（且能读到内置引擎版本）→ `Severity=Warning`，`Message = S("Shell.EngineBehind", builtIn, latestEngine)`，`ActionButton` 显示。
     - 否则隐藏（`IsOpen=false` + `Visibility=Collapsed`）。
  3. **打开/关闭**：打开时 `Visibility=Visible` + `IsOpen=true`；`Closed` 事件里 `Visibility=Collapsed` 并 `DismissShellNotice()`；`ApplyShellStrings` 在语言切换时若 `UpdateBar` 正开着，重算 `Message` 与 `UpdateBarBtn.Content`（用当前语言和缓存快照）。不弹模态对话框、不阻塞任何页面。
  4. **加载时机**：`MainWindow.FinalizeBootUi` 之后（`_bootReady` 后）调一次 `Services.UpdateCheck.CheckAsync(force:false)`，完成后 `UiWrite(() => ApplyUpdateBar(), "UpdateBar")`；未设过 `ENGINE_GUI_UPDATE_API_BASE` 时真实请求失败也不出条。
- **理由**：关于页是详情入口，但启动后用户默认停在项目列表/详情；顶部一条可关闭 InfoBar 能主动提示更新又可忽略，不打断操作；复用现有 `InfoBar`/系统样式、`Shell.*` 串表键，符合壳层现有 InfoBar 用法（`MainWindow.xaml:82-86`、`PageBase.cs:42-56` 的收起约定）。
- **备选**：① 不做壳层提示，只在关于页显示 —— 启动自动查的意义打折，用户不点关于不知道；② 用 `ContentDialog` 模态提示 —— 打扰用户且打断启动/操作，与「不打扰」静默口径相反；③ 在导航条「关于」项加红点 —— 需要自定义 NavigationView 模板与额外自动化断言，观感/风险更大。
- **影响面**：`MainWindow.xaml`、`MainWindow.xaml.cs`、`UpdateCheckService`（关闭标志与事件）、`Services.cs`；既有页面（项目列表/设置/关于）只在有新版本时顶部多一条 InfoBar，其余时刻 `Collapsed` 不占高度；`smoke-ui` 默认 stub 404 时壳层条不出现，P6 泄漏/越界扫描不受影响。

### D-UC-9 代码结构、状态模型与测试可注入性

- **决策**：
  1. 新建 `engine/gui-winui/Infrastructure/UpdateCheckCore.cs`（纯 C#，无 WinUI `using`、无 IO/HTTP）：常量（D-UC-4）、`SemVer` 记录结构（`CompareTo`、`ToString()` 输出 `X.Y.Z`）、`TryParseClientTag` / `TryParseEngineTag` / `TryParseCurrentVersion`、GitHub 载荷 DTO 与解析——`GitHubReleaseDto`（`[JsonPropertyName("tag_name")]` / `[JsonPropertyName("draft")]` / `[JsonPropertyName("prerelease")]` / `[JsonPropertyName("html_url")]` / `[JsonPropertyName("published_at")]` 显式映射）、`GitHubTagDto`（`[JsonPropertyName("name")]`），以及 `TryParseReleasesJson(string json, out List<ReleaseCandidate>)` / `TryParseTagsJson(string json, out List<string>)`（`System.Text.Json` 默认选项反序列化，坏 JSON/根非数组/字段类型不符返回 false，不抛）、`ReleaseCandidate(TagName, Draft, Prerelease, HtmlUrl, PublishedAt)`、`SelectLatestClientRelease(IEnumerable<ReleaseCandidate>)`、`SelectLatestEngineTag(IEnumerable<string>)`、`PickReleaseUrl(ReleaseCandidate?)`、`UpdateCheckSnapshot` 记录、`UpdateClientState` / `UpdateEngineState` 枚举、`EvaluateClient` / `EvaluateEngine` 纯函数（输入快照 + 当前版本，输出状态与要显示的版本）、`Freshness = TimeSpan.FromMinutes(30)`。
  2. 新建 `engine/gui-winui/Infrastructure/BootFailure.cs`（纯 C#）：`enum ServerStartResult { Started, EngineRootMissing, NodeFailed, PortTimeout }` 与 `BootFailure.KeyFor(ServerStartResult)`：`EngineRootMissing` → `"Shell.BootFailedNoEngine"`，`NodeFailed` / `PortTimeout` → `"Shell.BootFailed"`，`Started` → `""`（调用方不该取）；常量 `NoEngineKey` / `NodeKey`。
  3. 新建 `engine/gui-winui/Infrastructure/UpdateCheckService.cs`：持有一个专用 `HttpClient`（按 D-UC-3 的头、超时、代理规则构造；不碰本机服务的 `EngineApi` HttpClient）；`CheckAsync(bool force, CancellationToken ct = default)` 单飞 + 缓存 30 分钟 + 并行两线取数 + 失败静默日志；公开 `Snapshot`、`IsChecking`、`Changed` 事件、`DismissShellNotice()` / `ShellNoticeDismissed`；析构/应用退出不强求释放（进程级单例）。
  4. `Services.cs` 新增 `public static UpdateCheckService UpdateCheck { get; } = new();`（现有 `Shell` / `Api` / `Window` 旁边，`:6-12`）。
  5. 不新增 NuGet 包（只用 BCL `System.Net.Http`、`System.Text.Json`）；`packages.lock.json` 不改。
  6. 冒烟可测性：`tools/smoke-ui/SmokeUi.csproj` 以 `<Compile Include="..\..\Infrastructure\UpdateCheckCore.cs" Link="UpdateCheckCore.cs" />` 与 `..\..\Infrastructure\BootFailure.cs` 链接两个纯文件（dev-only 驱动工程，不发布），驱动可直接在 UC-01 调纯函数断言；`UpdateCheckService` 的 API 基址经环境变量 `ENGINE_GUI_UPDATE_API_BASE` 指向驱动 `Main` 先起好的本地 loopback `HttpListener` stub（D-UC-12）。`StartShell`（`Program.cs:1402-1432`）默认从已启动的 stub 取地址写入 `psi.EnvironmentVariables["ENGINE_GUI_UPDATE_API_BASE"]`（`ShellDebugger` 分支也写进传出的 env 字典），既有调用（含 P6 的重启用壳）自然覆盖全部子壳；可选参数只用于额外的环境变量覆盖（如 UC-14 的 `PATH`）。
- **理由**：把「能不能更新」的判定与 HTTP 取数分开，纯函数可独立测、不依赖 WinUI 宿主；`BootFailure` 把启动失败原因映射做成纯函数，端口超时这种 20s 慢路径也能在单元行覆盖；服务单例与现有 `Services` 静态定位一致；不进主 csproj 的 tools 编译面（`EngineGuiWinUI.csproj:54-56` `Compile Remove="tools\**"`）。
- **备选**：① 把解析/比较写在 `AboutPage.xaml.cs` 里 —— 无法独立测版本边界，且壳层也要用同一逻辑会重复；② 新建独立 xUnit 测试工程 —— 本仓 WinUI 没有测试工程、会引入新 NuGet 包与 lock 变化；链接纯文件到 dev-only 驱动的做法与 F5 驱动现有模式一致；③ 用依赖注入容器 —— 本仓壳是静态 `Services` 定位，过度设计。
- **影响面**：新增 3 个文件、改 `Services.cs`、`SmokeUi.csproj`、`smoke-ui/Program.cs`；主项目产物不变（新文件随主项目编译，纯文件随 SmokeUi 编译）。

### D-UC-10 启动失败提示按原因区分（顺手修）

- **决策**：
  1. `ServerHost.EnsureServerAsync` 返回类型从 `Task<bool>` 改为 `Task<ServerStartResult>`（`BootFailure.cs` 枚举）：端口已占用复用 → `Started`（`ServerHost.cs:46-50` 不变）；`server.js` 不存在 → `EngineRootMissing`（`:54-59`）；`node` spawn 抛异常 → `NodeFailed`（`:69-78`）；`WaitPortAsync` 20s 超时 → `PortTimeout`（`:89-100`）；成功 → `Started`。日志保留并写清楚：缺 `server.js` 的日志补一句「（发布闭包损坏，或直接运行了构建输出目录？）」。
  2. `ShellViewModel` 新增 `[ObservableProperty] public partial string BootFailureKey { get; set; }`（构造器初始化为 `"Shell.BootFailed"`）；`BootAsync` 拿到结果后：非 `Started` 时 `BootFailureKey = BootFailure.KeyFor(result)`，`SetBootState(ShellBootState.Failed, LocalizationService.GetString(BootFailureKey))`（替换 `ShellViewModel.cs:66-70` 的写死键）；成功时按现状 Ready。
  3. `MainWindow`：`ApplyShellStrings` 的 `BootErrorBar.Message = S("Shell.BootFailed")`（`MainWindow.xaml.cs:334`）改为 `S(Services.Shell.BootFailureKey)`；`BootAsyncCore` 失败分支打开错误条前也显式设 `BootErrorBar.Message = S(Services.Shell.BootFailureKey)`（因为失败分支不经过 `ApplyShellStrings` 的 `:450` 调用，旧代码靠构造器里的一次赋值，必须显式刷新）；语言切换时 `ApplyShellStrings` 会按当前语言重取对应原因文案。`MainWindow.xaml:82-86` 的 `BootErrorBar` 加 `AutomationProperties.AutomationId="BootErrorBar"` 便于冒烟定位。
  4. 界面文案：缺 `engine-root` 用新增键 `Shell.BootFailedNoEngine`（zh/en 见 D-UC-7 表：提示用发布目录/安装包里的客户端，不要直接运行构建输出目录（bin）里的 exe）；缺 node / 端口超时继续用原 `Shell.BootFailed`（zh/en 原句保留），不动现有英文串。
  5. **现有冒烟影响**：
     - `tools/smoke.ps1:186-192` 的日志负面断言模式不含新日志「server.js 缺失」与新文案相关字样；健康发布形态下不会触发新失败分支；启动时后台更新检查若网络失败写入 `更新检查失败: …` 不命中既有模式（`绑定失败|spawn 失败|未在 20s 内就绪|失败 (Win32 |GET /api/settings 失败|PUT /api/settings 失败`），因此不需改 `smoke.ps1` 的断言，只需新增启动失败测试（D-UC-12 UC-13/UC-14）。
     - `tools/smoke-ui/Program.cs:603-610` 的关于页既有断言（`AboutClientVer / AboutRepoLink / AboutInfoHead`）与 P6-B8（`:8769-8779`）仍成立，因为不删旧元素；`BootErrorBar` 只在失败启动时出现，正常冒烟不受影响。
  6. **可测性与反向验证**：`BootFailure.KeyFor` 三种结果在 UC-01 纯函数行直接断言（含 `PortTimeout`）；缺 `engine-root` 在 UC-13 用发布目录副本去掉 `engine-root` 启动隔离实例，断言 `BootErrorBar` 显示 `Shell.BootFailedNoEngine` 且不含原 Node 文案；缺 node 在 UC-14 用空 `PATH` 启动带 `engine-root` 的副本，断言显示原 `Shell.BootFailed`；把 `ShellViewModel`/`MainWindow` 退回旧写死键，UC-13 应恰好红、UC-14 仍绿；把 `NodeFailed` 错映射到 `Shell.BootFailedNoEngine`，UC-01 与 UC-14 红。
  7. **README**：`engine/gui-winui/README.md` 的「壳生命周期」节（`:277-282`）补三种失败与两类文案；「构建与发布」（`:119-165`）补一句直接运行 `bin` exe 会缺 `engine-root`、请用 `dotnet publish` 输出或安装包。
- **理由**：用户报的 bug 根因就是三种失败共用一个 `bool` 与一条 Node 文案（`ServerHost.cs:44`、`ShellViewModel.cs:68`、`MainWindow.xaml.cs:334`）；改成枚举 + 状态字段能把原因传到界面并随语言重取；node/端口超时按用户定案保持原文案，不引入第三句新文案。
- **备选**：① 在 `ServerHost` 直接返回文案键字符串 —— 混合了逻辑与 i18n，且 `ServerHost` 不是 UI 层；② 在 `MainWindow` 里重新 `File.Exists(server.js)` 判断 —— 把判定从真源搬到 UI、重试/复用端口时可能不一致；③ 缺 node/超时也拆成两条新文案 —— 用户定案明确保持原 Node 文案，不扩。
- **影响面**：`ServerHost.cs`、`ShellViewModel.cs`、`MainWindow.xaml(.cs)`、`BootFailure.cs`、`Resources.json`（1 个新键）、`smoke-ui` UC 段；无服务端/引擎闭包改动。

### D-UC-11 `RELEASING.md` 逐字改动

- **决策**：按下表改（行号按当前 `RELEASING.md` 实读；实现段逐字照抄，不改其它节）：

  | 位置 | 动作 | 逐字内容 |
  |------|------|----------|
  | 开头核心原则 `:7`（现句「两条线互不强制：改引擎不必发客户端，改客户端不必发引擎。纯设计记录与文档改动随下次发版带走，不单独发版。」） | 整句替换 | 「两条线各自打 tag，但客户端必须带上客户端发布闭包的最新引擎：**动到 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`）的引擎改动必须随 `client-v*` 发版**；只改 `.claude/` 的引擎发布不需要客户端发版。改客户端不必发引擎。纯设计记录与文档改动随下次发版带走，不单独发版。」 |
  | 一、引擎发版（`v*` tag → 插件 / 市场）`:11-17` | 在现有第 3 条（「这些改动可以攒批…」`:17`）之后新增一条 | 「- 动到 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`）的引擎改动，除了发引擎版本，**还必须随一次 `client-v*` 发版**把新闭包装进桌面客户端——否则客户端内置引擎停在旧版本；只改 `.claude/` 的引擎发布不需要客户端发版。」 |
  | 一、客户端发版（`client-v*` tag → WinUI 桌面客户端）`:19-23` | 在 `:22` 后新增一条，并把 `:23` 的「客户端与引擎各自发版、节奏互不影响；…」一句改写 | 新增：「- 本次改动区间里动过 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`）——即使没改 `engine/gui-winui/`——就要发 `client-v*`，把最新引擎闭包一起带走；只改 `.claude/` 的引擎发布不需要客户端发版。」<br>改写 `:23`：「- 客户端与引擎各自打 tag；客户端安装包里内置的引擎版本 = 发版 commit 上的 `engine.version`；动到 `engine-root` 闭包就必须让客户端跟着发一版（见上一条）。」 |
  | 二、客户端版本（独立线）`:45-51` | 在 `:51` 之后新增一条，并把 `:51` 现句的关于页行名对齐 | 「- 客户端发版判定：自上一条 `client-v*` 以来只要动过 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`），就必须 bump 客户端版本并发 `client-v*`；只改 `.claude/` 的引擎发布不需要发客户端。」<br>把 `:51` 的「关于页分两行显示『客户端版本 / 引擎版本』」对齐为「客户端版本 / 引擎 CLI」（现有行键 `PageAbout.EngineCli`，即内置引擎版本），本模块另增「客户端最新版本 / 引擎最新版本」两行 |
  | 四、A. 引擎发版 checklist `:61-72` | 在 A.3（版本三处同步 bump）之后插入新步骤，原 A.4~A.10 顺延为 A.5~A.11（或使用不重号子项，保持编号连续） | 「4. **判断要不要客户端发版**：看本次发布是否动到 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`）——动了就按 B 同步发一个 `client-v*`（客户端版本号未 bump 则一并 bump），把新引擎闭包装进 zip/安装包；只改 `.claude/` 就不需要客户端发版。」 |
  | 四、B. 客户端发版 checklist `:74-84` | 在 B.2（查最新客户端 Release）之后插入新步骤，原 B.3~B.9 顺延为 B.4~B.10 | 「3. **确认 `engine-root` 闭包变更随本版带走**：看上一条 `client-v*` 以来是否动到 `engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`——动了就必须包含在本版；只改 `.claude/` 的引擎发布不需要为它发客户端。」 |
  | 六、安装与升级口径 `:96-99` | 在 WinUI 一条（`:99`）末尾追加 | 「客户端「关于」页会自动对照 GitHub Releases 的 `client-v*` 正式版（`client-latest` 预发布不计）与引擎线 `v*` tag 检查更新：有更新的客户端版本时给出下载入口；引擎线比内置引擎新时提示内置引擎落后、建议更新客户端。」 |

- **闭包描述补充（不改定案原文）**：用户定案与上表在 `RELEASING.md` 中逐字保留「`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`」原文不动。按 `EngineGuiWinUI.csproj:79-85` 的实际拷贝清单：闭包还包括 `engine/cli/package.json`（`:80`，不属于 `engine/cli/lib/**`），而 `engine/gui` 实际只拷 `server.js` 与 `lib/**`（`:82-83`）。实现与复核时以实际拷贝清单为准（`engine/cli/package.json` 随三处版本同步一起 bump，通常不会单独漏）。
- **理由**：用户定案第 4 条的逐字落点；现 `RELEASING.md:7` 和两节措辞与「动到 `engine-root` 闭包必须随 `client-v*` 发版」直接冲突，必须改掉原句而不是只追加一句；checklist 两边都加判定，引擎发版和客户端发版都能看到。
- **备选**：① 只在 §一 加一句、不改 `:7` —— 读者先看到「互不强制」会被误导；② 用 CI 强制（检测两次 client tag 之间的 engine-root 改动）—— 需要额外工作流逻辑与基线记录，本轮先写进发版规定，CI 校验列入后续（见 D-UC-15）。
- **影响面**：仅 `RELEASING.md`（文档）；`engine/manual/08-maintenance.md` 流程摘要同步（D-UC-14）；不影响代码。

### D-UC-12 验证计划：门禁命令、纯函数与本地 stub、WinUI 冒烟行表 UC-01…UC-15

- **决策**：

  1. **门禁命令（实现段必须实跑并在实施记录登记结果）**：

     | # | 命令 | 关注点 |
     |---|------|--------|
     | 1 | `node engine/gui-winui/tools/check-res-keys.mjs` | 必须 exit 0；键数从 507 增至 **523** 键成对；16 条新键都进 `ZH_NATIVE_ONLY` 且无冗余；R9 无新增硬编码中文 |
     | 2 | `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` | 不改 `packages.lock.json`，锁定还原通过（CI 第 6 步同款，`build-winui.yml:71-73`） |
     | 3 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 0 错误（README `:121-123`；注意仓库根 `global.json` 钉 .NET SDK 10，README `:164-166`） |
     | 4 | `cd engine/cli && node --test` | 引擎 CLI 既有测试全过（本模块不改 CLI，作回归） |
     | 5 | `cd engine/gui && npm test` | GUI 服务既有测试全过（本模块不改 server，作回归） |
     | 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | 发布态隔离冒烟 exit 0；日志负面断言不受新日志影响；启动失败不发生在健康路径 |
     | 7 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` | 全量元素级冒烟 exit 0（含既有 A–H、P2–P6、PM、OS 与新第九期 UC 段）；`smoke-ui.ps1` 增加可选 `-UcOnly` 透传 `--uconly` 供反向验证快速跑本段 |

     说明：本设计阶段只实跑了第 1 项基线（`507 键成对 · 14 条规则通过`，exit 0）与 D-UC-7 的 zh 撞车核对脚本；第 2–7 项在实现段跑（设计阶段未改代码，不伪造结果）。

  2. **纯函数测试**：`smoke-ui` 驱动链接 `UpdateCheckCore.cs` 与 `BootFailure.cs`（D-UC-9），以 UC-01 行断言版本解析/比较/过滤/状态判定/失败键映射；不新引测试框架。

  3. **本地 stub HTTP 服务（冒烟用）**：`smoke-ui` 驱动进程在 `Main` 启动壳之前起一个 `System.Net.HttpListener` 监听 `127.0.0.1` 上的临时空闲端口；`StartShell`（`Program.cs:1402-1432`）默认从驱动已启动的 stub 取地址写入 `psi.EnvironmentVariables["ENGINE_GUI_UPDATE_API_BASE"]`（`ShellDebugger` 分支同样写进 env 字典），既有调用自然覆盖全部子壳，可选参数只用于额外环境变量覆盖（如 UC-14 的 `PATH`）；stub 只响应 `/repos/xyztony999/ai-project-engine/releases` 与 `/tags`，按驱动当前 `Mode` 返回 JSON（含 `tag_name` / `draft` / `prerelease` / `html_url` / `name` 字段，支持 `Link` 分页头与错误码/延迟/坏 JSON）；默认模式 = 404，保证全量冒烟其余各段不访问真实 GitHub、关于页保持静默；驱动记录请求次数与请求头以断言 UA/无 Authorization/缓存命中。UC 段内切换 Mode 后点「检查更新」即可在一只壳上测完各态。驱动同时从 `--strings` 上级目录读 `EngineGuiWinUI.csproj` 的 `<Version>` 与 `GET /api/settings` 的 `engineVersion` 作为当前版本夹具期望值，避免硬编码版本号；stub 的成功响应是中性示例（如 `9.9.9`），不写进产品代码。
  4. **WinUI 冒烟行表（接在第八期 OS 之后作为第九期；UC 段段首先定窗口尺寸——复用 `TallWindowForOS` 或同款 1440×1700 逻辑 × 系统缩放，保证 `--uconly` 跳过前面各期后 UC-12 的 `ScanOutOfBoundsPage` 结论稳定；`--uconly` 反向验证专用：预写隔离 home 的 `onboarded=true`、`lang=zh-CN`，`defaultParentDir` 指向隔离目录，跳过前面各期只跑 UC）**：

     | 行 | 断言（「上屏」= 元素在树上且文本正确，「消失」= 已从树上消失） |
     |----|------------------------------------------------------------------|
     | UC-01 | 纯函数（driver 内）：`TryParseClientTag` / `TryParseEngineTag` / `TryParseCurrentVersion` 正反例（`client-v1.2.0`、`v1.2.0`、拒绝 `client-latest` / `client-v1.2` / `v1.2.0-rc.1` / 多段 / 非数字）；比较（`1.10.0 > 1.9.9`、相等、小版本）；`SelectLatestClientRelease` 排除 `draft`/`prerelease`/非 `client-v*`、取最大；`SelectLatestEngineTag` 只认 `vX.Y.Z`、取最大；`PickReleaseUrl` 合法 https 取 `html_url`、非法/缺失回退 `ReleasesUrl`；`EvaluateClient/Engine` 各态；`BootFailure.KeyFor`：`EngineRootMissing`→`Shell.BootFailedNoEngine`，`NodeFailed` 与 `PortTimeout`→`Shell.BootFailed`；snake_case 载荷解析：`TryParseReleasesJson` 解析含 `tag_name` / `draft` / `prerelease` / `html_url` / `published_at` 的 JSON 数组得到正确 `ReleaseCandidate`，`TryParseTagsJson` 解析 `[{"name":"v1.2.0","commit":{"sha":"deadbeef"}}]` 得到 `v1.2.0`，坏 JSON/根非数组/`tag_name` 非字符串返回 false |
     | UC-02 | 启动暴露 404 静默：stub Mode=404，启动隔离壳；`ShellUpdateBar` 不在树上；进关于页：`AboutUpdateHead/AboutClientLatestKey/AboutEngineLatestKey` 在档且文字 = zh 串表值；`AboutClientLatest` 与 `AboutEngineLatest` = `—`；`AboutUpdateStatus` = `PageAbout.UpdateUnavailable`；`AboutEngineStatus` = `PageAbout.UpdateUnavailable`（两线都失败各显示轻声态）；`AboutCheckUpdateBtn` 可用；`AboutDownloadUpdateBtn` 不在树上；无错误对话框；stub 收到 2 次请求（releases/tags 各 1，均带非空 `User-Agent`、无 `Authorization` 头）；30 分钟内再进关于页请求次数仍为 2（缓存）；隔离日志含 `更新检查失败` 与 `404` |
     | UC-03 | 已是最新 + 手动检查：stub Mode 按当前客户端版本返回 `client-v` 前缀正式版、按当前引擎版本返回 `v` 前缀 tag（两者都与当前相等）；点 `AboutCheckUpdateBtn`：等待结束后 `AboutClientLatest` = 当前版本、`AboutEngineLatest` = 当前引擎版本、`AboutUpdateStatus` = `PageAbout.ClientUpToDate`、`AboutEngineStatus` = `PageAbout.EngineUpToDate`；下载按钮不在树上；`ShellUpdateBar` 不在树上；请求次数 +2 |
     | UC-04 | 有新的客户端版本 + 过滤：stub releases 同时放 `client-v9.9.9`（正式）、`client-v9.9.10`（`prerelease:true`）、`client-v9.9.11`（`draft:true`）、`client-latest`（`prerelease:true`）、`client-v0.0.1`；tags 返回当前引擎版本。点检查：`AboutClientLatest` = `9.9.9`；`AboutUpdateStatus` = `PageAbout.ClientNewAvailable` 代入 `9.9.9` 与当前版本；`AboutDownloadUpdateBtn` 上屏、名称 = `PageAbout.UpdateDownload`、`HelpText` = `9.9.9` 那条的 `html_url`；`AboutEngineStatus` = `PageAbout.EngineUpToDate`；`ShellUpdateBar` 上屏且消息 = `Shell.UpdateAvailable` 代入 `9.9.9` 与当前版本，`ShellUpdateBarBtn` 名称 = `Shell.ViewAbout`；点 `ShellUpdateBar` 关闭钮后条消失、切页再回仍不自动弹出 |
     | UC-05 | 内置引擎落后：stub releases 返回当前客户端版本（正式），tags 返回 `v9.9.9` 正式 + `v9.9.10-rc.1`（正则不认）；点检查：`AboutEngineLatest` = `9.9.9`；`AboutEngineStatus` = `PageAbout.EngineBehind` 代入当前引擎版本与 `9.9.9`；下载按钮不在树上；`AboutUpdateStatus` = `PageAbout.ClientUpToDate`；`ShellUpdateBar` 上屏且消息 = `Shell.EngineBehind` 代入当前引擎版本与 `9.9.9`，点 `ShellUpdateBarBtn` → 关于页 `AboutClientVer` 在树上 |
     | UC-06 | 两线都新：stub releases `9.9.9`、tags `10.0.0`；点检查：客户端状态 = `ClientNewAvailable`、引擎状态 = `EngineBehind`、下载按钮在树；`ShellUpdateBar` 消息优先 = `Shell.UpdateAvailable`（客户端新版本优先于引擎落后） |
     | UC-07 | 分页与 `Link` 头：stub releases 第 1 页 100 条无有效正式版 + `Link: …page=2; rel="next"`，第 2 页有 `client-v8.8.8`；tags 第 1 页 100 条非版本名 + `Link`，第 2 页 `v8.8.9`；点检查：结果 `8.8.8` / `8.8.9`，stub 收到 `page=1` 与 `page=2` 请求（`per_page=100` 在查询串里） |
     | UC-08 | 检查中态与防重入：stub 延迟 3000ms；点检查后轮询：`AboutUpdateStatus` = `PageAbout.Checking`、`AboutCheckUpdateBtn` 不可用（进度环 `AboutUpdateRing` 由代码置可见，若 UIA 不暴露该控件则在实施记录登记不覆盖，以状态行 + 按钮禁用为准）；等待结束后状态更新、按钮恢复可用；期间请求次数只增加 2（没有重复并发） |
     | UC-09 | 限流/部分失败/坏 JSON：① stub releases 返回 403 + `x-ratelimit-remaining: 0`、tags 返回 `v9.9.9`：`AboutUpdateStatus` = `PageAbout.UpdateUnavailable`、`AboutEngineStatus` = `PageAbout.EngineBehind`；② 改为 releases 200 非 JSON、tags 500：点检查后 `AboutUpdateStatus` 与 `AboutEngineStatus` 都是 `PageAbout.UpdateUnavailable`、两最新值 `—`、下载按钮与 `ShellUpdateBar` 不在树上、无弹窗、按钮恢复可用；日志有对应失败行 |
     | UC-10 | 下载 URL 回退：stub 正式 release 的 `html_url` 为空或 `http://` 非 https；点检查后有新客户端版本，`AboutDownloadUpdateBtn` 的 `HelpText` = `https://github.com/xyztony999/ai-project-engine/releases`（不点按钮，避免拉起真实浏览器）；stub 返回合法 https `html_url` 时应等于该值（并入 UC-04） |
     | UC-11 | 启动自动检查 + 壳层提示 + 缓存：stub 提前设为有新的客户端版本，启动壳后**不打开关于页**，等待 `ShellUpdateBar` 上屏且消息 = `Shell.UpdateAvailable` 代入最新与当前版本；点 `ShellUpdateBarBtn` 进关于页：状态与最新值已填充；stub 请求次数仍为 2（证明关于页复用启动缓存，没有再请求） |
     | UC-12 | 英文通道与泄漏/越界：切 en（沿用 P6 做法 PUT `lang=en` 后重启壳）并让 stub 返回新客户端 + 引擎落后；关于页：`AboutUpdateHead` = `En(PageAbout.UpdateTitle)`、`AboutClientLatestKey` / `AboutEngineLatestKey` = en 值、`AboutUpdateStatus` = `En(PageAbout.ClientNewAvailable, 9.9.9, 当前版本)`、`AboutEngineStatus` = `En(PageAbout.EngineBehind, 当前引擎, 9.9.9)`、下载按钮名 = `En(PageAbout.UpdateDownload)`、检查按钮名 = `En(PageAbout.CheckBtn)`；`ScanLeaksPage` 与 `ScanOutOfBoundsPage` 命中 0；切回中文 |
     | UC-13 | 启动失败·缺 `engine-root`：驱动把发布目录复制到隔离临时目录并去掉 `engine-root/`（或 `robocopy /XD engine-root`），用独立端口（如 `_port + 31`）与独立 Mutex 启动 exe（隔离 HOME/TEMP）；等启动失败页：`BootErrorBar` 消息 = `Shell.BootFailedNoEngine`（zh 值逐字）；原 `Shell.BootFailed` 文案不在任何 UIA 文本里；隔离日志含 `server.js 缺失`；按启动时记下的 PID 结束并清理临时目录（只按 PID 结束，绝不按进程名） |
     | UC-14 | 启动失败·缺 Node（旧文案保持）：同样复制发布目录但保留 `engine-root/`，子进程环境把 `PATH` 设为隔离空目录；独立端口/Mutex 启动；等启动失败页：`BootErrorBar` 消息 = `Shell.BootFailed`（原 Node 文案）；`Shell.BootFailedNoEngine` 不在树上；按 PID 结束并清理（端口超时与 Node 失败共用 `Shell.BootFailed` 由 UC-01 映射断言覆盖，20s 慢路径不在此行重复跑） |
     | UC-15 | 收尾：停掉 stub；按 PID 确认本段启动的壳全部退出；清掉临时复制目录与夹具；恢复语言/设置；启动位置与家目录隔离核对无残留写用户目录 |

- **理由**：门禁命令全取自 README/CI 实际条目（README `:119-160`、`build-winui.yml:68-76`）；纯函数 + loopback stub 让版本边界、私有仓/限流/坏 JSON、分页、缓存、壳层提示、语言和启动失败分因全部可重复、离线可测，不依赖仓库公开；行表逐态可反向验证。
- **备选**：① 只测 UI 不测纯函数 —— 版本边界（前导 0、越界、预发布）难穷尽；② 用公共 GitHub 真实响应做测试夹具 —— 依赖外网与仓库可见性，结果不稳定；③ 把启动失败测试放 `smoke.ps1` —— `smoke.ps1` 只走健康 HTTP 路径、没有 UIA；UIA 读 `BootErrorBar` 归 `smoke-ui` 驱动更自然。
- **影响面**：`tools/smoke-ui/Program.cs` 头注补第九期说明、`UC` 段实现、`--uconly` 参数、stub 与启动失败辅助；`tools/smoke-ui.ps1` 加 `-UcOnly`；`SmokeUi.csproj` 链接两个纯文件；`engine/gui-winui/README.md` 冒烟说明同步。

### D-UC-13 反向验证清单（README「冒烟断言的边界」：新断言拿改动前的构建跑同一驱动，必须恰好失败在新增项上）

- **决策**：

  | 对象 / 注入的故障 | 做法 | 预期红行（其余绿） |
  |--------------------|------|--------------------|
  | 旧构建跑新驱动 | 用改动前的发布目录跑新驱动的 `--uconly`（驱动内链接的新纯函数与 stub 已就位） | UC-01 绿（纯函数不依赖旧壳）；UC-02 起全部因新 AutomationId 缺失而红；既有 A–H/P2–P6/PM/OS 行仍绿 |
  | 把版本比较 `>` 改成 `!=` | 临时改 `EvaluateClient/EvaluateEngine` | UC-03（等于当前版本应「已是最新」）与 UC-05 的 `ClientUpToDate` 红；UC-01 的比较断言红 |
  | 不过滤 `prerelease`/`draft`/`client-latest` | 临时去掉过滤条件 | UC-04 最新值变成 `9.9.11`/`9.9.10` 红；UC-01 过滤断言红 |
  | 引擎线不认 `v*` 或漏翻页 | 临时跳过 tags 请求或只看第 1 页 | UC-05/UC-06 引擎行红；UC-07 红 |
  | 不显示引擎落后提示 | 临时把 `EngineBehind` 映射成 `UpToDate` | UC-05/UC-06/UC-09① 红 |
  | 壳层提示条不出现 / 不导航 / 关不掉 | 临时关掉 `ApplyUpdateBar` 或 `OnUpdateBarAction` 或 `DismissShellNotice` | UC-11、UC-04 关闭断言、UC-05 跳转断言红 |
  | 失败不静默（弹错误条/弹窗） | 临时在 404 分支打开 `InfoBar` 或 `ContentDialog` | UC-02、UC-09 红 |
  | 缓存失效/每次重查 | 临时把 30 分钟 TTL 设为 0 | UC-02（About 打开后请求次数应仍为 2）与 UC-11 红 |
  | `ENGINE_GUI_UPDATE_API_BASE` 不生效 | 临时忽略环境变量 | UC-02~UC-12 全部红（请求打真实 GitHub，私有下 404 或公网结果不符） |
  | 启动失败退回旧文案（修复前行为） | 用修复前的构建跑 UC-13/UC-14 | UC-13 红（显示的是 Node 文案而非 `Shell.BootFailedNoEngine`）；UC-14 仍绿 |
  | Node 失败错误映射到缺引擎文案 | 临时改 `BootFailure.KeyFor` | UC-01 映射断言与 UC-14 红；UC-13 仍绿 |
  | 串表白名单/文案回归 | 临时不把新键加进 `ZH_NATIVE_ONLY`、或把 en 改出 CJK、或在 `.cs` 里写中文界面字面量、或删一个引用点 | 分别触发 `check-res-keys.mjs` 的 R5 / R4 / R9 / R8 失败并列出对应键 |
- **理由**：README `:223-224` 明确要求新断言反向验证；逐条对应目标行，避免「全绿但没测到」。其中旧构建不可重跑启动失败新文案的 UC-14 是「旧行为仍绿」的对照，UC-13 证明新区分有效。
- **备选**：只做「旧构建全红」粗验证 —— 无法证明各分支真的被覆盖，也不满足逐条对应要求。
- **影响面**：实现段实施记录（`engine/design/engine-gui-update-check/` 下实施报告）逐条记红绿；本决策不改产品代码。

### D-UC-14 DR-03 文档同步清单（同一交付内完成）

- **决策**：

  | 文件 | 要改的地方 |
  |------|-----------|
  | `RELEASING.md` | 按 D-UC-11 表逐字改（核心原则 `:7`、§一引擎/客户端两节、§二客户端版本、§四 A/B checklist、§六 WinUI 条目） |
  | `engine/gui-winui/README.md` | ① 工程结构（`:20-52`）：`NativeLauncher.cs` 之后按 D-UC-9 的三个文件名依次加 `UpdateCheckCore.cs`（仓库常量/版本解析比较/GitHub 载荷 snake_case 解析/过滤/状态判定，无 WinUI 依赖）、`BootFailure.cs`（纯 C#：`ServerStartResult` 枚举与文案键映射 `BootFailure.KeyFor`，无 WinUI 依赖）、`UpdateCheckService.cs`（GitHub REST releases/tags 并行取数、8s 超时、分页≤5、静默、内存缓存 30 分钟、`ENGINE_GUI_UPDATE_API_BASE` 测试覆盖）；`:72-74` 的 MainWindow 行补「顶部更新提示条 UpdateBar」；`:80` 的 AboutPage 行补「版本检查段（客户端/引擎最新版本、检查更新、下载入口）」；②「构建与发布」（`:119-161`）补一句：构建输出（`bin/`）不带 `engine-root`，直接运行会提示缺内置引擎，请用 `dotnet publish` 输出/安装包；冒烟说明（`:134-160`）补第九期 `UC-01…UC-15`、`--uconly`/`-UcOnly`、本地 stub 与 `ENGINE_GUI_UPDATE_API_BASE`，并更新整包若干行的说明；③「壳生命周期」（`:277-282`）把「失败」改成三类原因两类文案（缺 `engine-root` → `Shell.BootFailedNoEngine`；spawn 失败/端口超时 → `Shell.BootFailed`），注明 20s 轮询不变；④「CI 构建」已知取舍（`:257-258`）改为指向 `RELEASING.md` 的硬约定（动到 `engine-root` 闭包必须随 `client-v*` 重发）；⑤ 本地化说明（`:284-291`）补两句：新 16 键进 `ZH_NATIVE_ONLY`（Vue 本轮不改）；⑥ 结构里 `EngineGuiWinUI.csproj` 一行可在 `<Version>` 说明旁注明版本号同时是更新检查比较基准 |
  | `README.md`（仓库根） | 「核心特性」桌面客户端那条（`:31`）补「客户端检查新版本（客户端线 + 引擎线提示）与内置引擎版本提示」；「引擎组成」桌面客户端行（`:61`）补一句「关于页可检查更新并给出下载入口」；「版本」节（`:92-95`）不改数值（实现段不 bump 版本，发版时按 `RELEASING.md` 走） |
  | `engine/manual/04-workbench.md` | ①「启动」（`:8-9`）桌面客户端句补「用发布目录或安装包里的客户端，别直接运行构建输出目录（`bin/`）里的 exe」；②「界面导览」表（`:12-19`）加一行「关于 | 左侧窗格「关于」 | 客户端与引擎版本信息、版本检查（最新客户端/引擎版本、检查更新、下载入口）、开源链接」；③ 新增「版本检查与更新」一节（放在「操作历史」后、「排障速查」前）：启动自动查一次、关于页打开按需刷新（30 分钟内复用）、可点「检查更新」；有更新的 `client-v*` 正式版时显示「下载新版本」打开该版本 Release 页（`client-latest` 不计）；引擎线最新 `v*` 高于内置引擎时提示「内置引擎落后，建议更新客户端」（客户端不做引擎热更新）；仓库未公开或网络不通时显示「暂时查不到最新版本」不弹错；壳层顶部更新提示条点「查看」到关于页；④「排障速查」（`:58-61`）把「工作台打不开」一条拆成两句：缺内置引擎（`engine-root`）= 用了构建输出 exe，改用发布目录/安装包；提示 Node.js = 装 Node ≥18 并检查 PATH |
  | `engine/manual/08-maintenance.md` | ①「仓库与分发拓扑」表 GitHub Releases 行（`:12`）可补「客户端关于页会检查 `client-v*` 正式版与 `v*` 引擎 tag」；②「发版流程」（`:16-42`）引擎发版代码块后补一句硬约定（动到 `engine-root` 闭包必须随 `client-v*` 发版；只改 `.claude/` 不需要客户端发版），客户端发版代码块补同样判定；③ FAQ（`:68-90`）加一条「Q：桌面客户端关于页显示『暂时查不到最新版本』？」——仓库尚未公开或匿名 GitHub API 失败/限流时会静默显示这句，公开后自然生效，不配置 token；④「版本与兼容」（`:92-98`）客户端版本一条补更新检查规则与 30 分钟缓存/`v*` 引擎提示 |
  | `engine/gui-winui/tools/smoke-ui/Program.cs` | 头注（`:1-200`）补第九期 UC 说明、stub/环境变量/启动失败夹具；参数解析加 `--uconly`；`UC` 行表加入并更新通过语 |
  | `engine/gui-winui/tools/smoke-ui.ps1` | 参数加 `[switch]$UcOnly`，为真时向 `dotnet run` 追加 `--uconly`；头注/用法同步 |
  | `engine/gui-winui/ViewModels/ShellViewModel.cs`、`ServerHost.cs`、`AboutPage.xaml(.cs)`、`MainWindow.xaml(.cs)` 头注 | 各自文件头注释同步新职责（代码注释，随实现交付） |

  不改：`engine/gui/README.md`、`engine/gui/src/**`（Vue 不动）、`engine/cli/**` 文档、`engine/manual/01-quick-start.md`（安装步骤未变；桌面客户端下载口径在 04 章）、`CONTRIBUTING.md`、历史设计文档、`engine/INDEX.md`（主会话维护，本模块不写）。

- **理由**：DR-03（`.claude/rules/engine-rules.md:66`）要求功能调整同一交付同步 README 与手册；本模块新增用户可见能力（版本检查/提示/下载）与行为修正（启动失败提示），且发版规则变化要写进维护者读的 08 章与根 README。
- **备选**：只在 `engine/gui-winui/README.md` 写 —— 普通用户读根 README 与手册，看不到；等发版再补 —— 违反 DR-03「同一交付内」。
- **影响面**：文档与注释改动，不改运行逻辑；行号以当前仓库为准，实施时若前置提交改动需以实施时实际行号为准并记录。

### D-UC-15 风险、边界与不做的事

- **决策**：

  **风险与应对**

  | 风险 | 应对 |
  |------|------|
  | 仓库仍为 private：匿名 GitHub API 返回 404，功能看起来「没生效」 | 静默处理，关于页显示「暂时查不到最新版本，稍后可以再试」；诊断日志留 HTTP 404；仓库公开后无需改代码自然生效（S-UC-7、D-UC-3） |
  | 匿名 GitHub API 限流（60 次/小时/IP，共享出口 IP 更容易触发） | 每进程启动最多一轮（2 个请求）+ 30 分钟缓存 + 单飞；失败不自动重试；手动按钮才强制刷新（D-UC-5） |
  | 用户在设置页手动改绑了引擎位置：`GET /api/settings` 的 `engineVersion` 是「当前生效引擎」而非严格意义的「发布包内置引擎」，落后文案可能对不上「内置」二字 | 按用户定案仍以关于页「引擎 CLI」行为比较基准（入口假设明确）；文案如实显示内置/最新两个版本号；后续若要把「内置」做成读发布目录 `engine-root/engine-manifest.json` 另立增量（§3 Q12 备选） |
  | 当前客户端是本地开发构建或高于线上正式版：`latest < current` | 按「已是最新」显示，不提示降级（D-UC-2；§3 Q9） |
  | 启动检查的 8 秒超时在后端线程继续，不影响启动 | 启动只 fire-and-forget，不等待；关闭窗口时 `OperationCanceledException`/Task 丢弃不阻塞收尾 |
  | 壳层 InfoBar 出现时让内容区顶移一行，可能影响既有像素/几何断言 | 冒烟驱动默认 stub 返回 404，`UpdateBar` 全程 `Collapsed` 零高度；UC 段单独在隔离实例验证提示条；真机首次出现提示条有轻微下移属预期 |
  | `engine/gui-winui/README.md` 的 CI 说明与 `RELEASING.md` 新规可能被后续读者忽略；CI 目前没有自动拦截「漏发客户端」 | 本轮把约定写进 `RELEASING.md` 两节 + checklist 两边（D-UC-11），并在 README CI 节指向它；CI 自动校验（比较两次 `client-v*` 间是否动到闭包）列为后续增量（§3 Q13） |
  | `engine-manifest.json` / `profiles/dotnet-*` 由另一会话并行修改 | 本设计只读引用 `engine-manifest.json:6`，不修改；实现段开工前复核 `engine.version` 与文件行号；不把并行改动卷进本模块提交 |
  | 关于页文字变多：窄窗口/英文溢出或泄漏扫描红 | 状态文案全走串表、英文纯 ASCII、`TextWrapping="Wrap"`、`MaxWidth=760`；UC-12 跑泄漏/越界扫描；`HelpText` 不放可见文本 |
  | `check-res-keys` 新白名单条目撞车（zh 值与 Vue 字典同值）导致 R5 冗余红 | 设计阶段已实跑核对 16 条 zh 值 0 撞车；若实现段有微调必须重跑 `node engine/gui-winui/tools/check-res-keys.mjs` 并保持值不改 |
  | 下载按钮无法打开浏览器（无系统处理器 / 被拦截） | 沿用 `NativeLauncher.OpenAsync` 静默记日志（`NativeLauncher.cs:26` 起已有行为），不新增提示；真机验收清单覆盖可点击性 |
  | 语言切换时主窗口 `UpdateBar` 仍显示旧语言 | `ApplyShellStrings` 用缓存快照重算 `UpdateBar.Message` 与按钮文字（D-UC-8）；UC-12 断言 en 值 |
  | 端口被别的进程占用时 `ServerHost` 走「复用既有服务」直接 `Started`，不会报缺 `engine-root` | 现有语义保持不变（`ServerHost.cs:46-50`）；属于测试/复用场景边界，不在本 bug 范围 |

  **边界**

  - 只检查两个公开 GitHub 端点；不查插件市场版本、不查 `client-latest`、不查 npm/其他源、不查引擎线非 `vX.Y.Z` tag。
  - 只比三段数字版本；不带预发布、构建元数据、版本范围表达式。
  - 只提示与给下载链接；不下载文件、不校验签名、不自动替换 exe、不重启应用（用户定案：不做引擎热更新）。
  - 只存进程内存：不写 `settings.json`、不新增设置页开关、不写缓存文件、不存凭据，无 `Authorization` 头。
  - 关于页只负责显示与手动检查；壳层提示条只在有新客户端或内置引擎落后时出现，且可在本次会话关闭。
  - 启动失败只区分两类文案：缺 `engine-root` vs 缺 node/端口超时；不细分具体 Node 版本、不自动安装 Node、不修复 `engine-root`。
  - 客户端线版本显示与比较基准是程序集版本（`csproj <Version>`）；引擎线显示基准是 `GET /api/settings` 的 `engineVersion`。

  **不做的事（后续增量再议）**

  设置页的「自动检查」开关与检查频率配置；把检查结果持久化到下次启动；`client-latest` 预发布/测试通道；自动下载安装包或应用内自更新；GitHub token / 登录 / 私有仓库读取；引擎热更新；拆仓库；Vue 过渡客户端任何改动；插件市场版本提示；CI 自动拦截漏发 `client-v*`；下载页镜像/加速源；启动失败页提供「打开 Releases 下载」按钮或自动跳转浏览器。

- **理由**：用户定案第 5、6 条与入口假设（私有仓静默、不存凭据）定了硬边界；把风险与不做的事写到决策层，避免实现段擅自扩面（如加 token、做自更新、改设置契约），也把「并行会话改 manifest」「手动改绑引擎」等易踩点提前留给验收和后续增量。
- **备选**：① 本轮就加设置开关、持久化结果与自动更新 —— 需要动服务端 settings 契约并引入下载/校验/替换链路，范围远超定案；② 把 CI 发版校验与引擎内置版本来源一并做完 —— 需要额外工作流与基线设计，列入 §3 Q12/Q13 后续增量；③ 只写代码不登记风险 —— 私有仓静默、手动改绑引擎等边界后续会被当成 bug 反复报，不选。
- **影响面**：本文件风险表/边界/不做清单作为实现、验收、发版检查的共同依据；不新增代码改动；后续增量从「不做的事」与 §3 待定事项接续。

## 2. 枚举池

| 枚举 | code | 含义 / 对应文案 | 出处 |
|------|------|-----------------|------|
| `ServerStartResult` | `Started` | 端口占用复用或 node 服务就绪 | `BootFailure.cs`、`ServerHost.cs:44-100` |
| `ServerStartResult` | `EngineRootMissing` | “exe 所在目录/engine-root/engine/gui/server.js” 缺失 → `Shell.BootFailedNoEngine` | 同上 |
| `ServerStartResult` | `NodeFailed` | `Process.Start("node")` 抛异常 → `Shell.BootFailed` | 同上 |
| `ServerStartResult` | `PortTimeout` | 20s 内端口未就绪 → `Shell.BootFailed` | 同上 |
| `UpdateClientState` | `Checking` | `PageAbout.Checking` | `UpdateCheckCore.cs` |
| `UpdateClientState` | `Unavailable` | `PageAbout.UpdateUnavailable` | 同上 |
| `UpdateClientState` | `UpToDate` | `PageAbout.ClientUpToDate` | 同上 |
| `UpdateClientState` | `UpdateAvailable` | `PageAbout.ClientNewAvailable`（`{n1}` 最新、`{n2}` 当前） | 同上 |
| `UpdateClientState` | `CurrentUnknown` | 归类到 `Unavailable`（当前客户端版本解析失败只记日志） | 同上 |
| `UpdateEngineState` | `Checking` | 状态行隐藏（检查中） | `UpdateCheckCore.cs` |
| `UpdateEngineState` | `Unavailable` | `PageAbout.UpdateUnavailable` | 同上 |
| `UpdateEngineState` | `UpToDate` | `PageAbout.EngineUpToDate` | 同上 |
| `UpdateEngineState` | `Behind` | `PageAbout.EngineBehind`（`{n1}` 内置、`{n2}` 最新） | 同上 |
| `UpdateEngineState` | `CurrentUnknown` | `PageAbout.EngineVersionUnknown` | 同上 |
| 端侧 tag 类型 | 客户端正式版 | `client-vX.Y.Z` 且非 draft 非 prerelease | `UpdateCheckCore.SelectLatestClientRelease` |
| 端侧 tag 类型 | 引擎线 | `vX.Y.Z`（GitHub tags） | `UpdateCheckCore.SelectLatestEngineTag` |

## 3. 待定事项（都给了默认选择）

| 编号 | 拿不准的点 | 默认选择 | 备选 |
|------|-----------|---------|------|
| Q1 | 启动时是否自动查，还是只在打开关于页时查 | **启动后后台自动查一次**（D-UC-5），失败静默；关于页 30 分钟内复用、超过再查；另有手动按钮 | 只在关于页打开时查：少一次启动网络请求，但用户不打开关于页就不知道有新版本 |
| Q2 | 是否做壳层顶部更新提示条 | **做**（D-UC-8）：可关闭、非模态、点「查看」进关于页；客户端新版本优先于引擎落后 | 只在关于页显示提示：实现更小，但主动触达弱 |
| Q3 | 「检查更新」入口放关于页还是设置页 | **关于页版本检查段**（D-UC-6）：与版本信息同处，用户定案也点名关于页 | 设置页增加一节「更新」：设置页已有五节，且版本信息在关于页会造成两处分散 |
| Q4 | 下载按钮打开具体 Release 页还是 Releases 列表页 | **具体 `html_url`，无效/缺失回退 Releases 列表**（D-UC-4） | 一律打开 `https://github.com/xyztony999/ai-project-engine/releases`：更简单但用户要多点一次找对应版本 |
| Q5 | 引擎落后是否也在壳层提示条显示 | **是**：没有新客户端版本且引擎落后时用 Warning 条（D-UC-8） | 只在关于页显示：减少打扰，但引擎落后用户感知不到 |
| Q6 | 私有仓库期间关于页要不要点明「仓库未公开」 | **不点明原因**，只显示「暂时查不到最新版本，稍后可以再试」（D-UC-5、D-UC-7） | 显示「仓库尚未公开或无法访问」：多一个仅内部阶段有意义的状态，公开后文案还要删 |
| Q7 | 要不要提供关闭自动检查的设置开关 | **本轮不做**（D-UC-15） | 设置页加开关并落到服务端 settings：要动引擎闭包与 Vue 共用契约，范围外 |
| Q8 | 预发布/测试版通道是否纳入 | **不纳入**：只认 `client-v*` 正式版与 `v*` tags（D-UC-3） | 支持 `client-latest` 或 prerelease 通道：用户定案明确不计，且预发布没有可比版本号 |
| Q9 | 当前版本高于线上最新正式版（例如本地开发构建）显示什么 | **「已是最新」**（`latest <= current` 不提示，D-UC-2） | 显示「当前版本高于线上正式版」：需要新增串表键与额外状态，收益低 |
| Q10 | 冒烟注入 API 地址用环境变量还是启动参数 | **环境变量 `ENGINE_GUI_UPDATE_API_BASE`**（D-UC-4），只测试用 | 启动参数 `--update-api-base`：要扩 `LaunchOptions` 与文档，增公开参数面 |
| Q11 | 启动失败判定只认 `server.js` 缺失还是同时认 `engine-manifest.json` 缺失 | **只看 `server.js` 缺失**（沿用 `ServerHost.cs:54-59` 现有检测点），归为缺 `engine-root` | 同时检查 `engine-manifest.json`：能把半残闭包也归到同一提示，但需定义新的判定顺序（当前服务端 settings 能给出 `ok:false` 而不算启动失败） |
| Q12 | 「内置引擎」比较基准要不要改为直接读 `engine-root/engine-manifest.json` 而不是 `GET /api/settings` 的 `engineVersion` | **按用户定案与入口假设用 `settings.engineVersion`**（关于页引擎 CLI 行，D-UC-2） | 直接读发布目录 `engine-root/engine-manifest.json`：能区分「用户改绑了别的引擎」，但构建输出/多引擎场景与现有关于页行可能不一致，留作后续增量 |
| Q13 | `RELEASING.md` 的「动到闭包必须随 `client-v*` 发版」要不要上 CI 强制 | **本轮只写进文档与 checklist**（D-UC-11），不新增工作流逻辑 | 加 CI 校验比较相邻 `client-v*` tag 间的改动路径：需要设计基线、例外与失败恢复，另立增量 |
| Q14 | 壳层提示条关闭后要不要跨重启记住 | **只在本次会话记住**（进程内存，D-UC-8） | 写本地记录记住已关闭版本：要新增持久化文件与清理策略，本轮不做 |
| Q15 | 版本解析是否接受前导零（如 `v01.2.0`） | **数值解析容忍前导零（按 1.2.0 处理）**（D-UC-2） | 严格拒绝前导零（按 semver 规范）：更严格，但仓内 tag 规范未写此条，收益小 |

## 4. Gate 1 对照（设计侧自检，不代替 validation 技能的正式报告）

### 4.1 G1-01 ~ G1-11 与 S1 ~ S8 对照

| 项 | 结果 | 证据 |
|----|------|------|
| S1 / G1-01 架构与模块设计一致 | 通过 | 本模块无独立架构文档；新增逻辑在 WinUI 客户端 `Infrastructure/` 两个纯文件 + 一个服务文件，沿用现有分层（`engine/gui-winui/README.md:12-52`）；不改服务端/引擎闭包，不触发 DR-04（无业务域/聚合根/库表映射变化） |
| S2 / G1-02 PRD 覆盖场景与角色 | 通过 | §0.3 S-UC-1~15 覆盖有更新/无更新/预发布/历史共版/引擎落后/两线都新/私有仓与网络失败/缓存/手动刷新/下载/英文/关闭提示/启动失败两类/旧客户端；角色只有工作台使用者 |
| S4 / G1-03 API 设计完整 | 通过 | D-UC-3 给出两个 GitHub REST 端点的路径、方法、查询参数、请求头、响应字段、过滤、分页、超时、错误分类；D-UC-4 给下载 URL 规则；不新增自有 API |
| S6 / G1-04 交互覆盖页面类型 | 通过 | 关于页（详情信息页）D-UC-6 各态与控件表、AutomationId 清单；壳层非模态 InfoBar D-UC-8；启动失败页 D-UC-10；无列表/表单/审批页 |
| G1-05 API 字段与交互规格对齐 | 通过 | 表：`releases[].tag_name/draft/prerelease/html_url/published_at`、`tags[].name`、`GET /api/settings` 的 `engineVersion` 与界面行/状态/DTO 一一对应（D-UC-2、D-UC-3、D-UC-6） |
| G1-06 状态机完整 | 通过 | 检查生命周期：启动/关于页/手动 → 单飞缓存（D-UC-5）；客户端 5 态、引擎 5 态（§2、D-UC-6 状态表）；启动失败 4 结果（§2、D-UC-10） |
| S8 / G1-07 枚举统一无冲突 | 通过 | §2 枚举池：`ServerStartResult` 4 值、`UpdateClientState` 5 值、`UpdateEngineState` 5 值，code 唯一、与串表键成对映射 |
| S3 领域模型分离 | 不适用 | 新增 DTO/记录是纯客户端取数载体，无业务领域聚合根/领域对象/库表 |
| G1-08 接口路径规范 | 通过 | 无自建接口路径；外部 GitHub REST 路径固定为 GitHub 官方形态；本机服务路径不变 |
| S5 / G1-09 设计文档 changelog 已填 | 通过 | 文末「更新记录」填 v1.0、v1.1 |
| G1-10 状态索引模块状态已更新 | 待主会话 | `engine/INDEX.md:154-158` 已由主会话登记本模块；按纪律本设计不修改 `engine/INDEX.md`，Gate 1 结果由主会话回写 |
| S7 / G1-11 跨阶段模型一致性 | 通过 | 无 D2 领域模型/库表；界面 Action（检查更新、下载、查看提示、启动重试）↔ 服务/映射全部对上：检查→D-UC-3 两线取数，下载→D-UC-4 URL 规则，提示→D-UC-8，重试→`ServerHost.EnsureServerAsync` 返回枚举（D-UC-10） |
| ER-01 / ER-02 | 通过 | 文件头有 📎 全文级参考示例（demo）声明；正文无 profile 专名与项目绝对路径 |
| ER-04 | 通过 | D-UC-7 的 16 条新文案与原有 `Shell.BootFailed` 全部逐字定稿，说结果与下一步，无 emoji/感叹号堆叠/空洞夸赞/系统腔 |
| ER-05 | 通过 | 不存 token、不发 Authorization、无敏感地址/账号；GitHub 仓库 URL 是既有公开常量（`AboutPage.xaml.cs:12`）；冒烟夹具版本号为中性示例 |
| DR-03 | 通过 | D-UC-14 列明 README、WinUI README、操作手册 04/08 的具体改动点；实现段同一交付完成 |
| DR-01 | 通过 | D-UC-11 逐字给出 `RELEASING.md` 改动，满足发版机制同步 |

### 4.2 设计阶段实跑与未跑项

**已实跑（本设计阶段，只读命令，不修改仓库）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：507 键成对 · 14 条规则通过`，exit 0（基线）。
- node 读 `engine/gui/src/lang/zh-CN.mjs` 的 488 个值，逐一比对 D-UC-7 的 16 条 zh 新值 → 全部不撞车（0 `ZH_NATIVE_ONLY` 冗余风险）。
- node 校验 4 条带占位符的键 zh/en `{n1}`、`{n2}` 集合与顺序一致 → 4/4 通过；node 脚本按 R4/R14 与 `LeakWhy` 三条启发式核对 16 条 en 新值 → 16/16 通过（纯 ASCII、无禁用术语、括号/冒号/em dash 空格规则均满足）。
- 代码实读核对：`AboutPage.xaml(.cs)`、`NativeLauncher.cs`、`MainWindow.xaml(.cs)`、`ShellViewModel.cs`、`ServerHost.cs`、`EngineApi.cs`、`EngineGuiWinUI.csproj`、`engine-manifest.json`、`RELEASING.md`、`.github/workflows/build-winui.yml`、`check-res-keys.mjs`、`smoke-ui/Program.cs` 关键段、`smoke.ps1`、`smoke-ui.ps1`、WinUI README、根 README、手册 04/08、engine-rules、design SKILL/d4。

**未跑（设计阶段不做代码改动，不伪造结果）**

- `dotnet build`、`dotnet restore --locked-mode`、`engine/cli` 测试、`engine/gui` 测试、`smoke.ps1`、`smoke-ui.ps1` —— 实现段按 D-UC-12 跑并在实施记录登记。
- 正式 Gate 1 验证报告（`01-gate1-report.md`）—— 由 validation 检查员按 engine-rules G1-01~G1-11 出具，不在本文件内伪造。

### 4.3 对 Gate 1 发现的逐条回应

Gate 1 报告（`01-gate1-report.md`，判定 WARN）的 W-1、W-2 与 I-1~I-7 全部采纳，没有不同意而保留原样的条目。

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| W-1 | JSON 解析写死为 ①：`GitHubReleaseDto` / `GitHubTagDto` 的 snake_case 字段全部显式 `[JsonPropertyName(...)]`，由 `TryParseReleasesJson` / `TryParseTagsJson` 用 `System.Text.Json` 默认选项反序列化（删掉「与 `JsonSerializerDefaults.Web` 同口径」的说法）；UC-01 补 snake_case 载荷解析断言 | D-UC-3 第 5 条、D-UC-9 第 1 条、UC-01 |
| W-2 | D-UC-1 影响面改为「新增三个文件（`UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs`）」；D-UC-14 的 README 工程结构补 `BootFailure.cs`，三个文件名与 D-UC-9 / README 清单对齐 | D-UC-1、D-UC-9、D-UC-14 |
| I-1 | 请求数改为「正常单页一轮共 2 个请求」 | D-UC-5 第 1 条 |
| I-2 | UC 段段首先定窗口尺寸（复用 `TallWindowForOS` 或同款 1440×1700 逻辑 × 系统缩放），保证 `--uconly` 与 UC-12 越界扫描稳定 | D-UC-12 第 4 条 |
| I-3 | 写明 `StartShell` 默认从驱动已启动的 stub 取地址写入 `psi.EnvironmentVariables`（`ShellDebugger` 分支同样写进 env 字典），既有调用自然覆盖；可选参数只用于额外覆盖（如 UC-14 的 `PATH`） | D-UC-9 第 6 条、D-UC-12 第 3 条、§0.4 第 4 条 |
| I-4 | 闭包描述补明 csproj 还拷贝 `engine/cli/package.json`（`EngineGuiWinUI.csproj:80`）、`engine/gui` 只拷 `server.js` 与 `lib/**`（`:82-83`）；定案文字在 RELEASING 中逐字保留不动 | §0.5 版本与发版、D-UC-11 闭包描述补充 |
| I-5 | 行号更正为 `StartShell` `:1402-1432`、`LeakDataIds` `:9140-9176`、`LeakWhy` `:9204-9214`；`RELEASING.md:51` 关于页行名对齐为「客户端版本 / 引擎 CLI」并注明新增「引擎最新版本」行 | §0.4、§0.5、D-UC-4、D-UC-7、D-UC-9、D-UC-11 |
| I-6 | 写明 `AboutPage` 读到 settings 后调 `Shell.NoteSettings(s)`，壳层 `ApplyUpdateBar` 统一从 `CurrentSettings` 取内置引擎版本并订阅 `SettingsChanged`；settings 读取失败不调、引擎版本按未知处理 | D-UC-5 第 2 条 |
| I-7 | 反向验证末行改为「UC-13 仍绿」 | D-UC-13 |

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-12-20 | 初稿：D0 定案与入口假设复核、D-UC-1~D-UC-15 决策（版本取数/比较、GitHub REST 与静默、关于页交互与 16 键逐字文案、壳层提示、启动失败分因、RELEASING 逐字改动、验证计划与 UC-01~UC-15 冒烟行表、反向验证、DR-03 清单、风险与不做）、枚举池、待定事项 Q1~Q15、Gate 1 设计侧自检 |
| v1.1 | 2026-12-20 | 按 Gate 1 报告（WARN）修订：W-1 写死 `[JsonPropertyName]` 显式映射并补 snake_case 载荷解析断言；W-2 文件数改为三个并在 README 结构补 `BootFailure.cs`；I-1~I-7 逐条并入（请求数、UC 段窗口尺寸、stub 环境变量默认注入、闭包拷贝清单说明、行号与 RELEASING:51 行名、AboutPage `NoteSettings` 口径、反向验证措辞）。不含客户端代码改动 |
