# engine-stack-market — 12 WinUI 客户端与冒烟驱动/脚本实施记录

> 📎 **文件级参考示例（demo）声明**：本文是 `engine/design/engine-stack-market/` 的实施记录（WinUI 子交付）。文中仓库名与所有者（`xyztony999/ai-project-engine-stacks`、`xyztony999/ai-project-engine`）是公开约定的常量与示例链接；测试栈名（`p5-smoke-*`、`sm-*`、`react-vite-web` 等夹具）、版本号（`0.1.0`、`0.9.0`、`1.0.0`、`9.9.9`）、stub 响应、临时目录（`E:\Temp\...`）与隔离 home 路径都是中性示例或占位说明，只帮助理解规则与断言，不参与执行。真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。文中不包含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 批次 | engine-stack-market（第二段 · WinUI 客户端与冒烟子交付，目标版本 v1.2612.3） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md`（v1.5）D-SM-11（客户端消费面）、D-SM-12、D-SM-13、D-SM-14、D-SM-15、D-SM-16、D-SM-17.4、§2.1、§3.1、§3.2、§3.3 |
| 日期 | 2026-12-26 |
| 执行范围 | 只改 `engine/gui-winui/**` 与 `.github/workflows/build-winui.yml`；不碰 `engine/cli/**`、`engine/gui/**`、`engine/workflows/**`、根 README/RELEASING、engine manual/website、`engine/INDEX.md`；不 git commit/push（工作区并行含后端实施者改动与主会话的 `engine/INDEX.md`） |
| 工作区状态 | 与并行后端实施者（`engine/cli/lib/{core,stack,stack-store,stack-market,pack}.js`、`engine/gui/{server.js,lib/stack-files.js,lib/stack-scaffold.js}`、CLI/GUI 测试）同工作区并行；**运行期实跑是在该后端工作树已落地的状态下做的**（未提交），`smoke-ui.ps1 -SmOnly` 与一份无头契约脚本据此通过（见 §3） |

## 1. 落点（文件级）

### 1.1 串表与校验（D-SM-15）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Strings/zh-CN/Resources.json`、`Strings/en-US/Resources.json` | 逐字落 69 行（62 新 + 7 改值），删 7 键（`StackDetail.NotRegistered/Registering/RegisterNow/Registered/RegisterFailed/EngineNote/PickFile`）；键数 530 → **585 成对**。改值 7 键：`PageStacks.Empty`、`StackDetail.GuideSub`、`StackWiz.NameHint`、`StackWiz.PathPreview`、`AddWiz.BundledStack`、`AddWiz.CatalogEmpty`、`AddWiz.CatalogFailed`；新增含 `PageStacks.TabInstalled/TabMarket/Market*/Missing*/VersionChip/AuthorChip/Source*/InstallBtn/UpdateBtn/Installing/Updating/InstalledChip/InstalledToast/UpdateToast/UpdateToastInUse/ActionFailed`、`StackDetail.Remove*/ReadOnlyHint`、`Activate.OriginLibrary/MissingStacks/MissingInstallBtn`、`PageDetail.MissingStacks/MissingInstallBtn/MissingMarketLink`、`PageList.MissingStacksChip`、`StackMarket.*`（44 个）、`AddWiz.LegacyStack`。 |
| `engine/gui-winui/tools/check-res-keys.mjs` | `ZH_NATIVE_ONLY` 追加 67 条（61 新原生独有 + 6 条改值；`PageStacks.MarketRefresh` 走 R6 不列白名单），出处统一 `engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）`；`StackWiz.PathPreview` 仅更新出处注释；`KEY_PREFIX` 追加 `StackMarket`。 |

### 1.2 API 客户端与模型（D-SM-11 / §3.1）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Infrastructure/EngineApi.Stacks.cs` | `StackSummary` 追加 `description/author/maintainers/version/minEngine/minEngineVerdict/source/location/installedAt/editable`（带缺省尾参）；`StacksEngine` 加 `stacksDir`；`StacksList` 加 `missing:[{name,projects:[{id,root,note}]}]`；`StackDetail` 加 `description/author/maintainers/version/source/location/minEngine/minEngineVerdict/installedAt/editable/dir`（`engineProjectId` 保留）；`CatalogStack` 加 `location/source/author/version`；`CreateStackResult` 加 `source/location/version/author`；新增 DTO `StackMissingProject/StackMissing/StackFileContent/StackFileSaved/StackRemoveProject/StackRemoveWarning/StackRemoveResult/StackMarketSource/StackMarketItem/StackMarketList/StackMarketFile/StackMarketDetail/StackMarketFileContent/StackInstallResult`；新增方法 `GetStackFileAsync`、`SaveStackFileAsync`、`RemoveStackAsync`、`GetStackMarketAsync(refresh)`、`GetStackMarketDetailAsync`、`GetStackMarketFileAsync`、`InstallStackAsync`。 |
| `engine/gui-winui/Infrastructure/EngineApi.Project.cs` | `ProfilesResult` 追加 `MissingStacks`（新 `MissingStack(name, why)`）；`ProfileItem` 注释同步 origin 三值域。 |
| `engine/gui-winui/Infrastructure/EngineApi.cs` | `ProjectOverviewRow` 追加 `MissingStacks: string[]?`（缺省 null，消费端按空数组防御）。 |

### 1.3 技术栈页两段式（D-SM-12 / §3.2 / §3.3）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Views/StacksPage.xaml` | 顶部加 `StacksMsgBar`；头行下两枚分段按钮 `StacksTabInstalled`/`StacksTabMarket`；已安装段 = `StacksMissingPanel`（`StacksMissingTitle` + Repeater `StacksMissingRow`/`StacksMissingRowText`/`StacksMissingInstallBtn`）+ 原态区与 `StacksGrid` 卡网格；广场段 = 搜索框 `StacksMarketSearchBox` + 层筛选 `StacksMarketLayerFilter` + 刷新钮 `StacksMarketRefreshBtn` + 三态 `StacksMarketStatePanel(Prefix=StacksMarket)` + `StacksMarketRetryBtn` + 卡网格 `StacksMarketGrid`（卡 `StacksMarketCard` / `StacksMarketCardTitle` / `StacksMarketCardSub` / `StacksMarketCardDesc`（Wrap·MaxLines=2·CharacterEllipsis）/ `StacksMarketCardChips` / 内层操作钮 `StacksMarketCardActionBtn`）。 |
| `engine/gui-winui/Views/StacksPage.xaml.cs` | 两段切换只切 `InstalledPanel`/`MarketPanel` Visibility（不重建页面）；`ApplyStrings` 设分段/筛选/占位/刷新文案与 `AutomationProperties.Name`；`StacksTab*` 选中 `AccentButtonStyle`、未选中 `QuietButtonStyle`；广场首次切入才 `GET /api/stack-market`（懒加载）；搜索 `TextChanged` 本地过滤、层筛选（全部层/backend/frontend）、刷新 `?refresh=1`、重试；安装/更新统一 `POST /api/stack-market/install {name}`（按钮 Busy 禁用 + 进行中文案 → 成功消息条 `InstalledToast`/`UpdateToast`/`UpdateToastInUse` → 重拉广场（命中 60s 缓存）+ 重拉已安装清单；失败 Error InfoBar 服务端短句/`PageStacks.ActionFailed` 兜底）；缺栈行一键安装（成功重拉已安装段、失败 InfoBar 短句）；广场卡整卡按钮用视觉树 `ButtonBase` 判定排除内层操作钮；`OnNavigatedTo` 读 `StacksNavState(Market)`、`CaptureState` 回放当前段；`OnPageLoaded` 消费跨页待显消息（删除成功回列表的 `RemoveToast`）；`OnMarketCardClick` → `NavigateToMarketStack(StackMarketNavState)`。 |
| `engine/gui-winui/ViewModels/StacksViewModel.cs` | 新增 `StacksNavState(bool Market)`、`StackMarketNavState(string Name)`、`MissingStackVm`、`MarketCardVm`（ObservableObject：`Busy`/`ActionText`/`ActionEnabled`/`ActionTipOrNull` 按 installed/updateAvailable/compatible 出状态机文案与禁态；芯片按 来源+层+v版本+作者）；`StackCardVm.BuildChips` 按 D-SM-12.2 固定顺序扩为 layers → EnvChip → AssetCounts → AuthorChip（有才加）→ VersionChip → Source 芯片（`SourceText` 映射 official/community/local/legacy）；`StacksViewModel.Fill` 同步缺栈行与 `EngineVersionRaw`；新增纯函数 `BuildMarket`/`FilterMarket`（name/title/description/author 子串大小写不敏感 + 层任一层命中）与 `MarketLayers`。 |

### 1.4 广场详情页（D-SM-12.4 / §3.2）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Views/StackMarketDetailPage.xaml`（新） | 返回链接 `StackMarketDetailBackLink`；不存在态 `StackMarketDetailMissingText`/`StackMarketDetailBackToListLink`；态区 `StatePanel Prefix=StackMarketDetail` + `StackMarketDetailRetryBtn`；正常态 = 标题 `StackMarketDetailTitle`/副行 + 操作钮 `StackMarketDetailActionBtn` + `StackMarketDetailInstalledNote` + `StackMarketDetailIncompatible` + 信息行（标签键 `StackMarket.Author/Maintainers/Source/Version/MinEngine/Description`，值元素 `StackMarketDetailAuthor/Maintainers/SourceLink/Version/MinEngine/Desc`）+ `SectionBox Prefix=StackMarketFiles`（文件预览，内嵌 `PaneHost` 与 `GuidePanel StackMarketFileGuide`）。 |
| `engine/gui-winui/Views/StackMarketDetailPage.xaml.cs`（新） | `WindowTitle => S("StackMarket.WindowTitle", _name, S("Shell.WindowTitle"))`；`CaptureState` 回放栈名；`GET /api/stack-market/:name` + `GET /api/settings`（取当前引擎版本供 minEngine 提示）；404 → `StackMarket.Missing`/`BackToList`；其它失败 → `StatePanel.Fail(S("StackMarket.LoadFailed"), 服务端短句)` + 重试；信息区逐字绑回读；只读 `FileViewPane`（`IdPrefix=StackMarketFile`，`CanEdit=false`，`ConfirmDiscard=false`）：树来自 `files` 相对路径（`StackMarketProjection.LogicalFiles` 复用 `StackFileProjection.TreeData`），点文件 `GET /api/stack-market/:name/file?path=<rel>`（剥离逻辑前缀 `StackMarketProjection.RelPath`），.md 经 `MarkdownView` 渲染、yaml/json 等宽只读原文；单文件失败正文区 `StackMarket.PreviewFailed`+服务端短句；未选文件引导 `StackMarket.GuideTitle`/`StackMarket.PickFile`；安装/更新 `POST /api/stack-market/install`（成功消息条 InstalledToast/UpdateToast/UpdateToastInUse → 重拉详情；失败 Error InfoBar、按钮恢复）；栈仓库链接 tooltip `StackMarket.OpenRepo`、点击 `NativeLauncher.OpenAsync(repoUrl)`（不硬编码仓库常量）；返回 → `MainWindow.NavigateToStacksMarket()`（`StacksNavState(Market:true)`）。 |
| `engine/gui-winui/ViewModels/StackMarketViewModel.cs`（新） | `MarketActionState` + `StackMarketProjection.Action/MaintainersText/LogicalFiles/RelPath` 纯投影。 |

### 1.5 已安装详情、删除/拒绝、新建与来源文案（D-SM-13）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Views/StackDetailPage.xaml`、`.xaml.cs` | 删「引擎目录未注册」面板与 `RegisterBtn`/`PickFileText`/`NotRegisteredText` 相关 XAML、`OnRegisterClick`、`_engineProjectId`/注册依赖；始终 `FileViewPane`（`IdPrefix=StackDetailFile`）；文件读/写改走 `GetStackFileAsync`/`SaveStackFileAsync`（.md 渲染可编辑、yaml/json 等宽原文只读无编辑钮）；头行标题右侧加 `StackDetailRemoveBtn`（危险色 `SystemFillColorCriticalBrush`）与 `StackDetailCopyPathBtn`（复制本地栈目录 `dir`，缺省 `<stacksDir>\<name>`）；头下 `StackDetailRemoveBlockedPanel`（`StackDetailRemoveBlockedText` + Repeater `StackDetailRemoveBlockedLink` 点击 `NavigateToProject`）；`StackDetailReadOnlyHint`（source≠local 可见）；`legacy` 不显示删除钮；删除确认 `ConfirmDialog.ConfirmAsync`（local → `RemoveConfirmLocal`；其它 → `RemoveConfirmOfficial` 代版本）；`removed` → 待显 `RemoveToast` + `NavigateToTag(StacksTag)`；`refused` → Warning InfoBar `RemoveBlockedMsg` + 阻止面板（不跳走、栈仍在）；其它错误 Error InfoBar（服务端短句 / `RemoveFailed` 兜底）；进行中禁用删除钮。`GuideSub` 改值后仍从串表取。 |
| `engine/gui-winui/ViewModels/StackWizardViewModel.cs` | 仅改 `CreateStackAsync` 的 E-STK-1 注释（E-STK-1 走 `srv.stackScaffold.nameTaken`，中英随服务端语言）；创建仍原样显示 `EngineApiException.Message`。向导文案 `NameHint`/`PathPreview` 由串表改值落本地栈库。 |
| `engine/gui-winui/Views/Controls/IncubateWizard.xaml.cs` | `CatalogRowVm.Bundled` 按 `CatalogStack.Origin` 取文案：`origin=="engine"` → `AddWiz.LegacyStack`（旧版内置）；其余 → `AddWiz.BundledStack`（本地栈库，值已改）。 |

### 1.6 缺栈提示四处 + 一键安装（D-SM-14 / §3.2）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/ViewModels/ProjectListViewModel.cs`、`Views/ProjectListPage.xaml` | `ProjectCardVm.MissingText/MissingVis`（`PageList.MissingStacksChip` 代个数）；卡片正常形态芯片下方加 `ProjectCardMissingStacks` 警示文本（无按钮，`IsHitTestVisible=False`）。 |
| `engine/gui-winui/ViewModels/ProjectDetailViewModel.cs`、`Views/ProjectDetailPage.xaml`、`.xaml.cs` | `ProjectChange` 追加 `StackInstalled`；VM 加 `MissingStacksText/MissingStackNames/MissingStacksVis`（`PageDetail.MissingStacks` 代逗号连接栈名，Apply/ReapplyTexts 同步）；`DetailNormal` 项目头下、分区列前插 `DetailMissingStacksPanel`（文本 `DetailMissingStacksText`、按钮 `DetailMissingInstallBtn`、链接 `DetailMissingMarketLink` → `NavigateToStacksMarket()`）；按钮逐个 `POST /api/stack-market/install`（首个失败停并显示服务端短句；成功消息条 + `RequestRefresh(StackInstalled)`）；`RequestRefresh` 合并规则扩为 ActivationOff > StackInstalled > 其它。 |
| `engine/gui-winui/Views/Sections/ActivateSection.xaml`、`.xaml.cs` | `MutedPart` 按 origin 三分支（engine→OriginEngine、library→OriginLibrary、其它→OriginLocal，F-2）；`LoadedPanel` 顶部加 `ActivateMissingRow`（`ActivateMissingText` = `Activate.MissingStacks` 代名字 + `ActivateMissingInstallBtn`）；一键安装逻辑（成功 `LoadAsync()` 重取 `/profiles`，失败上抛 `ShowMsg` Error）；`SetRow` 对 `ProjectChange.StackInstalled` 重取 `/profiles`（不改 ActivationOff 语义）。 |

### 1.7 导航（§3.3）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Views/NavigationRegistry.cs` | 新增 `StackMarketDetailTag = "stack-market-detail"`（非页签，`OwnerTag=StacksTag`，`TitleKey="Shell.NavStacks"`），注册表末条追加 `typeof(StackMarketDetailPage)`。 |
| `engine/gui-winui/MainWindow.xaml.cs` | 新增 `NavigateToMarketStack(StackMarketNavState)`（带参导航）与 `NavigateToStacksMarket()`（`RootFrame.Navigate(typeof(StacksPage), new StacksNavState(Market:true))`）。 |

### 1.8 打包 / CI 脚本（D-SM-16）

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/EngineGuiWinUI.csproj` | `<Version>1.2612.2</Version>` → `1.2612.3`；删 `..\..\profiles\**\*` 的 publish `None Include`；头注与闭包注释同步「发布闭包不含 profiles/**，也不新增 .claude/**」。 |
| `.github/workflows/build-winui.yml` | verify output：必需目录只留 `engine-root/engine/doc-center`（去掉 `engine-root/profiles`）；把 `engine-root/profiles` 并入「未预期输出」禁止存在列表（与 `www-dist`/`node_modules` 同列）。 |
| `engine/gui-winui/tools/smoke.ps1` | 发布后新增「发布闭包无 `engine-root/profiles`」断言（存在即 Fail）；全新用户路径新增 `GET /api/stacks → ok:true 且 stacks:[]` 断言。 |
| `engine/gui-winui/tools/smoke-ui.ps1` | 新增 `-SmOnly` 开关，向驱动透传 `--smonly`；用法注释同步。 |

### 1.9 冒烟驱动（D-SM-17.4）

`engine/gui-winui/tools/smoke-ui/Program.cs`（全部在既有驱动内增量改写，不新建驱动工程）：

- **种子夹具 `SeedHomeStacks(home)`**：`Main` 在第一次 `StartShell()` 前向隔离 home 的 `.ai-project-engine/stacks/` 播种三枚最小夹具栈并写 `installed.json`：`node-nestjs-mongo`（layers `[backend]`、`requires_env: [BACKEND_ROOT]`、rules/backend-rules.md + skills/stack-specs/SKILL.md，source `local`）、`vue3-engine`（layers `[frontend]`、`requires_env: []`、最小 frontend rules + stack-specs，source `local`）、`react-vite-web`（layers `[frontend]`、`requires_env: []`、固定三文件 `profile.yaml`+`rules/frontend-rules.md`+`skills/frontend-specs/SKILL.md`、`profile.description/author: xyztony999/maintainers: [xyztony999]/version: 1.0.0/tier: official`、`min_engine` 省略；installed.json 条目钉死 `source:'official'`、`repo:'xyztony999/ai-project-engine-stacks'`、`version:'1.0.0'`、与三文件一致的 `files(path/size/sha256)`、固定 `installedAt/updatedAt`）。已在隔离 home 存在 `installed.json` 时不覆盖（重启/复用 home 持久）。
- **`StackMarketStub`**（`System.Net.HttpListener`，独立端口）：`Main` 在第一次 `StartShell()` 前启动；`StartShell` 默认把 `APE_STACKS_BASE_URL` 写入全部子壳环境；默认模式 `Empty`（空 index，其余各段不访问真实栈仓）；`Normal` 4 条角色夹具（已装最新 `react-vite-web`、已装旧版 `sm-old`（0.9.0 索引 1.0.0）、未装 `sm-new`、minEngine 过高 `sm-incompat`(community, 9.9.9)）、`NormalDetail`（+ `sm-detail`，供 SM-07 详情安装）、`Fail500`、`FileFail500`（index 正常 5 条、文件下载 500）、`Slow`、`BadPayload`、`BadIndexPath`；记录请求（路径/方法/query/UA/是否带 Authorization/Accept）。
- **SM 段（`--smonly` 只跑；全量在 UC 之后追加）**：`SMRows = SM-01…SM-16`；`RunSMSegments` 分发 + `SegSmFixtures`（自播 `sm-old` 0.9.0 + stub Normal + 预热索引缓存）；SM-01 两分段/默认已安装/已安装卡芯片固定序 = 回读；SM-02 广场 4 条角色卡字段与操作钮、搜索/层筛选/空结果/刷新钮；SM-03 安装 `sm-new`（stub 请求 index+3 文件、UA 含 engine-cli、无 Authorization、库目录 sha256、installed.json、按钮变已安装、toast）；SM-04 更新 `sm-old`（toast `UpdateToast`、按钮、磁盘替换且 `rules/old-only.md` 不残留、installed.json 1.0.0）；SM-05 广场失败态（stub 500 → 刷新 → `StacksMarketStateText=PageStacks.MarketFailed`、副文本=服务端短句、重试钮、网格不在档；已安装段仍可用；恢复后重载/重试回网格）；SM-06 广场详情（窗口标题 `StackMarket.WindowTitle`、元信息逐字 = 回读、仓库链接 = repoUrl、`InstalledNote`、`FilesTitle`、点 `backend-rules.md` 只读渲染且无编辑钮、返回落广场段）；SM-07 `sm-incompat` 详情 `StackMarket.Incompatible` 禁用 + `sm-detail` 详情安装（toast/已安装文本/按钮/磁盘/元数据）；SM-08 已安装详情（`sm-local` 新建 = 本地自建：芯片/无只读提示/可编辑保存且服务端回读含追加行；`profile.yaml` 原文只读无编辑钮/编辑框/无错误态；`react-vite-web` official 只读提示 + 无编辑钮 + 删除钮在档）；SM-09 删除本地自建栈（确认框四要素 = local 文案、取消不删、确认回列表 `RemoveToast`、卡/目录/installed.json 消失）；SM-10 删除官方栈 `sm-old`（official 文案代版本）+ 广场重装；SM-11 删除被引用拒绝（`sm-ref-proj` 的 ACTIVE_STACKS=sm-new：Warning InfoBar=`RemoveBlockedMsg`、阻止面板文本与项目链接、不跳走/目录仍在、直接请求拒绝结构 `status=refused/code=E-STK-13/projects[why=active]`、点链接跳项目详情、清空 ACTIVE_STACKS 后再删成功）；SM-12 缺栈四处入口（API 三处回读 + 列表卡 `ProjectCardMissingStacks` + 详情 `DetailMissingStacksPanel` 三件 + 激活区 `ActivateMissingRow` + 栈页 `StacksMissingPanel`；点详情一键安装 → 面板消失、profiles 含 `sm-new`、卡警示消失、栈页缺栈面板消失）；SM-13 一键安装失败（404 无此栈 / 502 文件下载失败 → 详情 InfoBar 与服务端短句逐字一致、按钮恢复、无半装目录与 `.tmp` 残留）；SM-14 已安装段离线不受广场失败影响（stub 500 下已安装段与详情照常、广场刷新失败、切回、恢复）；SM-15 en 通道（设置页切 en：技术栈页/两分段/引擎版本/已安装卡芯片/en 广场卡与操作钮/en 广场详情窗口标题/返回/不兼容提示/操作钮/本地栈删除确认框四要素/en 缺栈提示列表卡/详情/激活区/栈页逐字；四页 `ScanLeaksPage`/`ScanOutOfBoundsPage` 0 命中；切回中文）；SM-16 收尾（停 stub、按 PID 确认壳退出、隔离 settings.json lang=zh-CN、`D:\Project` 无 `p5-smoke-*` 与本期 `sm-*` 夹具泄漏）。`LeakDataIds` 追加广场卡/广场详情/只读文件预览等数据元素（文案元素不豁免）。
- **P5 改写**：`SafeProfiles()` 改列 `<isoHome>\.ai-project-engine\stacks` 下非 `.` 开头且含 `profile.yaml` 的目录；`P5LibraryPath(logicalRel)` 剥 `profiles/` 前缀再拼库目录；`P5MakeStack` 建 `p5-smoke-broken/links/vanish/std` 四栈，`p5-smoke-std` 经 `PUT /api/stacks/p5-smoke-std/file` 补第三文件 `skills/stack-specs/backend-01-architecture.md` 并把相对链接追加进 `SKILL.md`；`P5-A2` 保留引擎根注册并赋 `_f1Id/_f1Root` 与 `Roots[_f1Id]`，改断言 `_f1Id` 非空、`GET /api/stacks` 200、`engine.stacksDir = _stacksDir`（不再断言 `engine.projectId` 非空）；`P5-A3` 对照本地库基线；`P5-C4` 芯片精确序列按 `P5ExpectedCardChips` 自算（layers → env → assets → 作者（非空才加）→ 版本 → 来源）；`P5-C7..C15` 文件读写改走 `/api/stacks/:name/file`（`StackFileRaw`/`StackFileSave`），`C11` 改为 `profile.yaml` 原文只读显示、无编辑钮；`C13/C14` 磁盘路径改 `P5LibraryPath`；`P5-D7` 行文案按 catalog `origin` 自算（library=`AddWiz.BundledStack` / engine=`AddWiz.LegacyStack`）；`P5-D11/12/14` 钉死 `react-vite-web`；`P5-F6` 磁盘路径改 `P5LibraryPath`；`P5-G1` 删库目录；`P5-G2` 改「官方只读」用播种 `react-vite-web`（source/location/editable 回读、`StackDetailReadOnlyHint`、删除钮在档、无编辑钮、直接 PUT 403 且磁盘字节不变）；`P5-G3` 改「本地自建可编辑」用 `p5-smoke-std`（无只读提示、编辑钮在档、editable=true）；`P5-G4` 改「移开本地栈库 + 建空目录」空态与 try/finally 还原（三夹具与 `p5-smoke-*` 回库、`StacksGrid` 回屏、`stacks.bak-p5g4` 无残留）；`P5-G5` 自建 `_emptyEngine` 四步（PUT `engineRoot=_emptyEngine` 200 且 `effectiveRoot=_emptyEngine` → 删 `cli/package.json` → PUT theme 丢缓存 → 直连非 200 + UI 失败态）；`P5-G7` 还原后补断言三夹具/保留 `p5-smoke-*`/`vanish` 已不在/`engine.stacksDir`/`StacksGrid` 回屏/`stacks.bak-p5g4` 无残留；`P5-G2` 之后不再有未注册/注册面板段。
- **旧段**：`Muted()` 按 origin 三分支（engine→`Activate.OriginEngine`、library→`Activate.OriginLibrary`、其它→`Activate.OriginLocal`）；头注新增 SM 段断言面，收尾成功摘要追加「技术栈广场（SM-01…SM-16 …）」；`--smonly` 参数解析与 `Main` 预写（onboarded=true + defaultParentDir=`<home>\sm-projects` + lang=zh-CN）。
- **测试夹具与驱动同步修正**（实跑中抓获，全部落在驱动侧）：UIA 下 `ItemsRepeater` 子项实体化/元素重建/属性可读存在异步窗口——广场卡名集、层筛选结果、操作钮文案按等待就绪再读；`WindowTitle`/`_lang`/按钮名等值在导航或切换语言前就地捕获，不在最后统一断言时迟读。

## 2. 自验（本会话实跑命令与输出）

| # | 命令 | 输出 / 结果 |
|---|------|-------------|
| 1 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过`（exit 0） |
| 2 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | `已成功生成。 0 个警告 0 个错误` |
| 3 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` | `已成功生成。 0 个警告 0 个错误` |
| 4 | `dotnet publish engine/gui-winui/EngineGuiWinUI.csproj -c Release -o E:\Temp\winui-pub-check`（辅助核闭包） | `engine-root` 仅含 `engine/`、`engine-manifest.json`；`no engine-root/profiles (OK)` |
| 5 | PowerShell Parser 语法检查 `smoke.ps1` / `smoke-ui.ps1` | `errors=0` / `errors=0` |
| 6 | 反向验证⑦（串表）：临时加 `Views/ZzTmpReverse.cs` 含硬编码中文 → `check-res-keys.mjs` | `[R9] Views/ZzTmpReverse.cs:2: ...` exit 1；删文件后恢复通过 |
| 7 | 反向验证⑦（白名单）：临时从 `ZH_NATIVE_ONLY` 去掉 `StackMarket.GuideTitle` → `check-res-keys.mjs` | `[R5] zh 值在 Vue 字典里找不到且未列 ZH_NATIVE_ONLY: StackMarket.GuideTitle ...` exit 1；还原后 `585 键成对 · 14 条规则通过` exit 0 |
| 8 | 无头契约脚本（临时 `E:\Temp\smoke-int.mjs`，非入库；起发布态 `server.js` + 本地 index stub + 隔离 home + 同夹具） | 37 项断言全 ok：`GET /api/stacks`/详情/文件（md markdown、yaml raw、official PUT 403、local PUT 200）、`POST /api/stacks` 落库与重名 400、catalog origin/location/source、广场 4 条状态映射（installed/updateAvailable/incompatible）、广场详情与文件预览、install/update 落盘与旧文件不残留、NormalDetail 详情安装、被引用删除 refused（`E-STK-13`/`projects[why=active]`）、解除后 removed、缺栈 profiles/aggregate/overview、`sm-absent` 404、stub 500→502、本地自建 removed（`reinstallable:false`） |
| 9 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -SmOnly`（基于当前后端工作树） | `SM 段结束：过 16，败 0，用时 39s`；`smoke-ui 通过：…` exit 0（SM-01…SM-16 全 ok） |
| 10 | 整包 `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（全量：A–H/I–N/P3/S/P5 改写/P6/PM/OS/UC/SM） | `smoke-ui 通过：…全部成立。` exit 0；共 330 条 `[ok]`、0 条 `[FAIL]`；段结：P5 75 行（过 62 / 败 0 / 不覆盖 13）、P6 34/34、PM 26 过 + 3 不覆盖、OS 30/30、UC 15/15、SM 16/16（+SM-00 = 17 条 `[ok]`） |
| 11 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1`（发布态隔离冒烟） | exit 0；含新增断言 `发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）` 与 `全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）`；其余既有断言（端口/Mutex/隔离家目录/强杀回收/日志负面）全过 |

## 3. 实跑中发现并修复的客户端缺陷

1. **`StackMarketDetailPage` 打开时 `XamlParseException: Element is already the child of another element`**（首次 `-SmOnly` 实跑抓获；客户端日志落 `未处理异常（继续运行）`，壳随后 0xC000027B）：`SectionBox` 模板尚未应用时 `GuidePanel.Parent == null`，`DetachFromParent` 按 `Parent` 分派落空，元素仍在宿主 `Grid.Children` 里就被挂进 `FileViewPane` 正文区。修复：两个详情页 XAML 给 `SectionBox` 内容 Grid 命名 `FilesHost`，`DetachFromParent(el, fallbackHost)` 在 Parent 分派后补 `fallbackHost.Children.Remove(el)`。修复后 SM-06/07/08… 全绿。
2. **`StacksPage` 新增待显消息消费**：`StackDetailPage` 删除成功 `Services.SetPendingNotice(RemoveToast)` 后回 `StacksPage`，`StacksPage.OnPageLoaded` 原先不取待显消息；补 `Services.TakePendingNoticeFull()` → `ShowMsg(MsgBar, …)`（SM-09/10/11 实测 `RemoveToast` 上屏）。
3. **整包跑时 SM 段接在 UC-15 之后**：UC-15 收尾会 `StopShell()`（壳按 PID 结束）并停 `UpdateStub`，SM 段启动时端口已拒绝连接。修复（驱动侧）：`RunSMSegments` 检测 `_shell == null || _shell.HasExited` → 在同一隔离 home `StartShell()` 并 `AcquireWindow(automation)` 重取主窗口（夹具库/项目/设置持久；`--smonly` 下壳由 `Main` 启好，不重启）。整包第二次运行的 SM-01…SM-08 实测通过。
4. 驱动侧（非产品，均为 UIA 异步窗口的等待/取值口径修正）：`SM-02` 卡名实体化等待与 `JStr`→`JStrArr` 修 layers 断言、`SM-03` 刷新记录 index 请求（服务端 60s 缓存下安装只发文件请求）、`SM-13/SM-14` 按「缓存/强制刷新」语义调整 404 与 502 场景、`SM-15` `_lang`/窗口标题/按钮名就地捕获；`StackDetailTitle` 在加载态就上屏，而 `StackDetailRemoveBtn`（以及 `StackDetailChips` 芯片行）要等详情到达才出现——SM-09/10/11/15 点删除钮前补 `WaitFor(FindId("StackDetailRemoveBtn"))`、SM-08 读芯片前等 `TextsUnder("StackDetailChips")` 非空（整包第二/三次运行抓获的竞态，`--smonly` 下未触发）；SM-12/SM-15 列表卡警示文本 `ProjectCardMissingStacks` 与 SM-01 已安装卡芯片行改为等到子项实体化/文本齐备再断言（整包第三次运行在 SM-12 抓获）；`ProjectCardMissingStacks` 改为按 UIA 元素名匹配而不要求 `HasRect`（整包第四轮 SM-12：项目卡多、卡在视口外时 UIA 子元素矩形被裁剪成 0，但 AutomationId 与文案仍在树上）。

## 4. 整包冒烟与反向验证

- **整包 `smoke-ui.ps1`**：实跑通过（exit 0，330 `[ok]` / 0 `[FAIL]`；含改写后的 P5 全段、旧段 F2/K/S/P5-D/E/G/P6/PM 在三夹具栈播种下、以及 SM-01…SM-16）。首轮整包在 SM 段暴露出两处驱动侧环境问题并已修复（UC-15 停壳后 SM 需在同一隔离 home 重启壳；若干 UIA 异步实体化/取值时机），修复后第五轮整包 0 FAIL。**说明**：整包实跑基于并行后端实施者当前未提交工作树（`engine/gui`、`engine/cli`），后端如再改响应字段/文案需随之复跑。
- **反向验证（D-SM-17.4）**：
  - 已做：⑦ 串表 R9 硬编码中文、R5 缺白名单（见 §2 第 6/7 项）——均按预期失败、还原后通过。
  - 计划（未做，需旧发布目录/临时改动产品代码，本子交付内不做）：①a/①b 旧发布跑新驱动（全量/SM 段对照）；② 去掉 `APE_STACKS_BASE_URL` 注入 → SM-02/03/04/06/07 打真实网络/失败红；③ 去掉删除关联校验 → SM-11 红；④ 允许 official 编辑 → SM-08 红；⑤ 不写 `installed.json`/不校验和 → SM-03 磁盘/元数据断言红；⑥ 关掉缺栈检测 → SM-12 红；⑧ 发布闭包加回 profiles → `smoke.ps1`/`build-winui` 断言红；⑨ 去掉 `SeedHomeStacks()` → 旧段 F2/K/S/P6/PM 与 P5-D/E 缺夹具栈红；⑩ 去掉 `validateRoot` 的 `engine-manifest.json` 分支 → F1/P3 回退/P6-B0/P5-A2 注册 400 级联红；⑪ 去掉 P5-A2 引擎根注册只跑 `--p5only` → `_f1Id` 空、P5-D1 abort；⑫ 把 P5-C4 芯片期望改回旧三项 → P5-C4/SM-01 精确序列失败。

## 5. 未做到 / 未验证项（gaps，如实登记）

1. **反向验证 ①a/①b/②~⑥/⑧~⑫ 未做**（§4 计划；需旧发布目录或临时修改产品代码）。仅⑦的两条串表反向做了实测（R9 硬编码中文、R5 缺白名单）。
2. **`--p5only` / `--p6only` 等单段反向入口未单独实跑**；P5 改写、旧段播种与 P6/PM 复用由整包冒烟覆盖（§2 第 10 项：P5 75 行过 62 / 不覆盖 13、P6 34/34、PM 26 过 + 3 不覆盖、OS 30/30、UC 15/15、SM 16/16）。
3. **`P5-H` 段想法导入仍按既有机器自适应口径（本机文件对话框对 UIA 不可见时记不覆盖，13 行）**，本交付未改变其判据。
4. **`StackMarketStub` 的 `Slow`/`BadPayload`/`BadIndexPath` 模式已实现但 SM 段未单独断言**（设计列出的可选模式；SM-13 用 `FileFail500` 覆盖 502 路径、SM-05/14 用 `Fail500` 覆盖上游 500）。
5. **整包/`-SmOnly`/`smoke.ps1` 实跑依赖并行后端实施者当前未提交工作树**；后端最终落定后若改响应字段/错误文案或版本号，SM/P5 断言与 `smoke.ps1` 需随之复跑。
6. **`engine/gui-winui/README.md` 未改**（与设计 D-SM-16 DR-03 清单中的 gui-winui README 条目相关，但该文件归文档同步/主会话；本子交付按“只动 engine/gui-winui/** 与相关冒烟/工作流脚本”范围未碰 README 文档面，除了 `tools/` 与工程本体）。严格说 `engine/gui-winui/README.md` 位于我的文件归属内但任务备注写明「README 归文档同步」，故留待文档同步。
7. 未做 `git commit/push`（任务禁止）；未改 `engine/cli/**`、`engine/gui/**`、`engine/workflows/**`、根 README/RELEASING、engine manual/website、`engine/INDEX.md`。
