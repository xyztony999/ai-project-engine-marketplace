# engine-gui WinUI3 原生客户端（当前正式发布的主产物）

Windows 客户端：全原生 XAML 应用（WebView2 承载页已随第一期骨架改造移除），本机 Node 服务只经 HTTP 接口消费。
设计：`engine/design/engine-gui-winui-native/00-decisions.md`（D-WN-1~11）+ `00-roadmap.md`（P1~P6 分期）+
`10-design-overview.md`（P2–P6 共用总体设计，D-WN-12~22）；分期设计 11~15 号、逐期实施记录 01/02/21/22/23/24/26 号；
功能模块区设计 `engine/design/engine-gui-project-modules/00-decisions.md`（D-PM-1~13，WinUI 实施记录同目录 12 号）。
版本检查与启动失败分因设计 `engine/design/engine-gui-update-check/00-decisions.md`（D-UC-1~15，WinUI 实施记录同目录 12 号）。
**P2–P6 交付总览与逐期真机验收清单：同目录 `29-summary-p2-p6.md`**（Gate 2 四轮终态 PASS）。
发布主产物已于 v1.1.0 切换到本客户端，并走独立版本线：版本真源 = 本目录 `EngineGuiWinUI.csproj` 的 `<Version>`（当前 1.2612.3.2），
`client-v*` tag（`client-vA.YYMM.C.D`）生成正式 Release，`main` 推送与手动触发只构建并上传 Actions 构建产物（不建 Release，见 `RELEASING.md`）；
Tauri 壳（`engine/gui/src-tauri/`）已于 2026-12-21 移除，Vue 浏览器工作台已于 2026-12-25 退役（`engine/gui/src`、构建配置与仅前端测试一并删除）；`engine/gui/` 只保留本机服务 `server.js` + `lib/**`。

## 工程结构（D-WN-1）

```
engine/gui-winui/
  Program.cs / App.xaml(.cs)          # 入口（--port/--mutex-name 解析）+ 单实例前置
  app.manifest                        # PerMonitorV2 DPI + UTF-8 代码页
  packages.lock.json                  # NuGet 锁定还原（CI 步骤 5 --locked-mode；改 PackageReference 后须
                                      #   restore --force-evaluate 重生成并入库，否则 CI 以 NU1004 失败）
  EngineGuiWinUI.csproj               # 版本真源 <Version>（关于页「客户端版本」与更新检查比较基准；client-v* tag 须与之一致）
  Infrastructure/
    LaunchOptions.cs                  # --port（缺省 47730）/ --mutex-name（缺省 Global\engine-gui-winui）
    ServerHost.cs                     # 探活→复用｜spawn node server.js →轮询≤20s；优雅 Kill；
                                      #   启动失败分因 ServerStartResult（缺 engine-root / node spawn 失败 / 端口超时）
    JobObject.cs                      # Win32 Job KILL_ON_JOB_CLOSE（144B 结构体修正版，强杀兜底）
    SingleInstance.cs                 # 命名 Mutex + 二启聚焦（Mutex 名参数化，冒烟隔离）
    EngineApi.cs                      # 本机服务 HTTP 客户端（HttpClient+System.Net.Http.Json）；
                                      #   开源：ProjectEntry.OpenSource / ProjectOverviewRow.OpenSource + 带 openSource 的登记重载
    EngineApi.Project.cs              # 项目域端点与 DTO（第二期：profiles/流水线/历史/项目动作 doctor·check·sync·off·activate/fix/改备注·改绑；
                                      #   开源：OpenSourceInfo / PatchProjectOpenSourceAsync / 识别端点 DetectOpenSourceAsync）
    EngineApi.Docs.cs                 # 文档域端点与 DTO（第三期：docs 树 / doc?raw=1 / PUT doc / search / refs；
                                      #   树四种形态：项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile（业务·激活）/ 链内 profile（技术栈））
    EngineApi.Stacks.cs               # 技术栈域端点与 DTO（第五期：栈清单/详情/引擎目录/新建栈/孵化向导；
                                      #   manifest/report/check 是弱契约 JsonElement，只读 verdict/status 等少量值；
                                      #   开源：引擎目录 gitUserName + 向导开源载荷 WizardOpenSource 重载；
                                      #   engine-stack-market：StackSummary/StackDetail/CatalogStack/Missing* 新字段 + 栈文件读写
                                      #   GetStackFileAsync/SaveStackFileAsync/RemoveStackAsync + 广场 GetStackMarketAsync/
                                      #   GetStackMarketDetailAsync/GetStackMarketFileAsync/InstallStackAsync）
    EngineApi.Domains.cs              # 领域域端点与 DTO（第四期：GET …/funcview 唯一端点 + FuncViewParser
                                      #   弱契约容错解析——纯函数、永不抛，形状告警按类别合并记日志）
    Win32FileDialog.cs                # 经典 Win32 文件对话框（GetOpenFileNameW/SHBrowseForFolder 纯 P/Invoke，
                                      #   *.* 兜底、失败大声抛由调用方记日志；第五期验收修复实装——WinRT 选择器
                                      #   无包身份不可用，NativePickers 委托它，返回形状不变）
    IdeaImport.cs                     # 想法文件校验与字段建议（第五期；ideaImport.mjs 四函数逐函数平移，
                                      #   JS trim 语义含 ﻿、toFixed(1) 用 AwayFromZero；NAME_RE 全工程一份）
    DocLinks.cs                       # 文档相对链接解析（第三期跨期件，resolveDocHref 逐行平移的静态纯函数）
    NativeLauncher.cs                 # 外链统一出口（第三期跨期件；http/https/mailto 白名单收在一处，关于页同路）
    UpdateCheckCore.cs                # 版本检查纯逻辑（无 WinUI 依赖）：仓库常量 / SemVer 解析比较 /
                                      #   GitHub 载荷 snake_case 显式映射与解析 / 过滤取大 / 状态判定（engine-gui-update-check）
    BootFailure.cs                    # 纯 C#（无 WinUI 依赖）：ServerStartResult 枚举与文案键映射 BootFailure.KeyFor
    UpdateCheckService.cs             # GitHub REST releases/tags 并行取数、8s 超时、分页≤5、失败静默、
                                      #   内存缓存 30 分钟 + 单飞；测试用 ENGINE_GUI_UPDATE_API_BASE 覆盖基址（匿名、不存凭据）
    JsonRead.cs                       # 弱契约 JSON 读取（报告类载荷容错读，第二期）
    LocalTime.cs                      # UTC ISO → 本地时区 + 界面语言短格式（历史行时间，第二期）
    NativeClipboard.cs                # 剪贴板写入（流水线「复制」；窗口不在前台等失败时返回 false 由调用方降级，第二期；
                                      #   第五期加 TrySetText(text, out error) 可选重载——CopyFailed 带失败原因）
    LocalizationService.cs            # 双语 JSON 串表（实施期 resw→JSON 替换，头注有据）
    NativePickers.cs                  # FolderPicker + InitializeWithWindow（壳内直调无桥）；
                                      #   第五期加 PickIdeaFileAsync（.md/.markdown/.txt 过滤 + 「所有文件」兜底）
    WindowIcon.cs                     # 标题栏/任务栏品牌图标（WM_SETICON——窗口类不自动取 exe 图标）
    Services.cs                       # ShellViewModel/EngineApi/UpdateCheckService 取用点 + 跨页待显消息接力（第二期）；
                                      #   第五期加 severity 重载与 TakePendingNoticeFull（孵化被拒不误标成功）
  Assets/engine-gui.ico                # 应用图标（csproj ApplicationIcon；品牌六尺寸）
  ViewModels/ShellViewModel.cs        # 启动状态机 + 主题/语言/功能模块显示形态 + 设置变更通知（CommunityToolkit.Mvvm）
  ViewModels/ProjectListViewModel.cs  # 列表页 VM（汇总带/卡片芯片/升级横幅/移除/一键升级）
                                      #   + 芯片与版本尾注投影 ProjectRowProjection（列表卡与详情页头共用，第二期提炼；
                                      #   开源芯片按依据来源的悬停说明也在这里；缺失栈警示文本 ProjectCardMissingStacks 按个数）
  ViewModels/ProjectDetailViewModel.cs  # 详情页头 VM（第二期：标题/副行/芯片/工具钮/内联面板 + 页头四个写操作：
                                      #   备注 / 改绑 / 重新激活 / 开源标注；OsEditing / OsSaving 与状态说明行；
                                      #   engine-stack-market：缺失栈面板文本/可见性（PageDetail.MissingStacks）与 ProjectChange.StackInstalled）
  ViewModels/DocsSectionViewModel.cs  # 文档分区取数与状态（第三期：五端点序号保护/过期丢弃、404 出口、
                                      #   总览行快照比对、树分组纯逻辑、可回放状态）
  ViewModels/DomainsSectionViewModel.cs # 领域分区状态机与取数（第四期：七态状态机/激活签名静默重取/迟到丢弃、
                                      #   funcview 弱契约容错消费、域/层/边纯逻辑投影、可回放状态）
  ViewModels/DomainsGraphLayout.cs    # 领域视图两张图的纯布局函数与调色板（第四期：域间依赖图分层正交路由
                                      #   I1–I7 不变量、对象关系图按深度分列+成环改挂聚合根；无 UI 依赖，§12.4 式自查可独立编译）
  ViewModels/StacksViewModel.cs       # 技术栈列表 VM（第五期：StackCardVm/UsedByVm 行投影 + StackNavState 带参导航状态；
                                      #   engine-stack-market：两段式 StacksNavState(Market)、MissingStackVm、MarketCardVm（安装/更新/已安装/
                                      #   不兼容/进行中状态机）、BuildChips 作者/版本/来源芯片固定序、BuildMarket/FilterMarket 纯函数）
  ViewModels/StackDetailViewModel.cs  # 栈资产文件分组/树/引导直达的纯投影 StackFileProjection（第五期）
  ViewModels/StackWizardViewModel.cs  # 新建技术栈向导 VM（第五期：NAME_RE/ENV_RE 校验、预览五行、CreateStackAsync；
                                      #   engine-stack-market：落点改本地栈库，E-STK-1 提示随服务端语言）
  ViewModels/StackMarketViewModel.cs  # 技术栈广场详情投影（engine-stack-market D-SM-12.4：MarketActionState 与
                                      #   StackMarketProjection.Action/MaintainersText/LogicalFiles/RelPath 纯投影）
  ViewModels/IncubateWizardViewModel.cs # 孵化向导 VM（第五期：字段校验、引擎目录、预览五行、字段建议、RunWizardAsync；
                                      #   开源：三步，开源时四步——版权人校验与一句话简介、预览追加开源文件 / 许可证版权人两行、开源载荷）
  Views/
    MainWindow.xaml(.cs)              # 自绘 40px 顶栏（2026-12-25 /fix，Vue 同款：渐变品牌砖 +「engine 工作台」+
                                      #   顶栏右侧主题钮；extend-into-titlebar，系统 caption 按钮透过）+ 左侧 NavigationView
                                      #   窗格（项目/技术栈；底部菜单项：设置/关于——展开带文字、收起只剩图标）+ 窗格脚的
                                      #   引擎信息行（窗格没拉开时隐藏）+ Frame + 顶部更新提示条 + Mica 降级链；
                                      #   新建入口在「项目」页头行（2026-12-13 方案 B）；导航页签走 ItemInvoked（第二期，
                                      #   D-WN-13.2）+ 带参导航 NavigateToProject；UpdateBar（客户端新版本 / 内置引擎落后，
                                      #   可关闭，D-UC-8）；系统不支持标题栏定制时回退系统标题栏
    PageBase.cs                       # 可复用页面基类（S()/ApplyStrings()/Api/Shell + InfoBar 开关
                                      #   + CaptureState/WindowTitle/ShowMsg，第二期）
    NavigationRegistry.cs             # 导航注册单一事实源（页签/非页签页；项目详情页归属「项目」页签，第二期）
    AdaptiveGridLayout.cs / WrapLayout.cs   # 自写 NonVirtualizingLayout：卡片自适应等宽网格（末行靠左）/ 换行排布
                                      #   （卡片芯片行、详情页锚点胶囊行与芯片行）
    ProjectListPage / AddProjectPage / SettingsPage / AboutPage   # 四页（D-WN-6 已实现；设置页五节：引擎位置 /
                                      #   样式风格 / 功能模块显示形态 / 语言 / 新建项目默认位置，engine-gui-project-modules；
                                      #   关于页加版本检查段：客户端/引擎最新版本、检查更新、下载入口，engine-gui-update-check）
    ProjectDetailPage.xaml(.cs)       # 项目详情页（第二期）：页头导航行 + 项目头 + 分区列 + 消息条 + 页级状态面板
    OnboardingDialog.xaml(.cs)        # 首启向导三步（ContentDialog 自绘页脚；onboarded=false 触发）
    ConfirmDialog.xaml(.cs)           # 应用内确认对话框（第二期跨期复用件；自绘页脚）
    FailureText.cs                    # 失败短句的呈现口径（引擎不可用 / 服务端短句 / 兜底文案；详情页壳、分区、报告面板共用）
    Controls/                         # 第二期跨期复用件：SectionBox（分区卡）/ StatePanel（加载·空·失败）/
                                      #   ReportPanel（报告：判定/元信息/检查行/修复表单/块正文/原始 JSON）/
                                      #   AutomationContainer（带自动化对等项的 Grid/StackPanel/ContentControl）/ ChipElement（代码侧建芯片）
                                      # 第三期跨期复用件（12-design-p3.md D-P3-4~6，P5 直接用）：
                                      #   MarkdownView.xaml(.cs)+MarkdownView.Render.cs（Markdig 解析→XAML 块；条目即元素、
                                      #   不设 ItemTemplate——ContentPresenter 回收池换文档不重绑会留残影，实施期实证）/
                                      #   FileViewPane.xaml(.cs)（左树+右正文+编辑保存；接口由宿主注入，两个插槽给搜索/引用）
    Sections/                         # 详情页分区（页面按 DetailSectionRegistry 逐条生成）：
                                      #   PipelineBarSection（流水线条）/ ModulesSection.xaml(.cs)（功能模块：三种显示形态
                                      #   [进度卡片/清单表/状态看板] 一个分区、标题行切换 + 设置页同步，engine-gui-project-modules）/
                                      #   OpsSection（状态与操作）/ ActivateSection（激活）/ HistorySection（历史）
                                      #   + DetailSectionRegistry.cs（登记表 + 分区契约）/
                                      #   DocsSection.xaml(.cs)（文档：树/阅读/搜索/反链/就地编辑，第三期）/
                                      #   DomainsSection.xaml(.cs)（领域视图：L1 全景[层框+域间依赖图+图例] ↔
                                      #   L2 域详情[对象清单/鱼骨/聚合根实体卡/关联行]，第四期；Canvas 由布局输出铺元素，
                                      #   条目容器走 FillRepeater「每实例一次赋值」模式——见布局约定）
    StacksPage.xaml(.cs)              # 技术栈列表页（第五期，页签第二位）：头行 + 两分段按钮（已安装 / 技术栈广场）+
                                      #   已安装段（缺栈面板 StacksMissingPanel + 栈卡自适应网格 + 态区）+ 广场段（搜索框/层筛选/
                                      #   刷新 + StacksMarketStatePanel 三态 + 广场卡网格）；两段切换只切 Visibility，广场首次切入
                                      #   才懒加载 GET /api/stack-market；安装/更新走 POST /api/stack-market/install；新建走
                                      #   StackWizardDialog（成功 SetPendingNotice + 直达详情）；StacksNavState(Market) 可直达广场段
    StackDetailPage.xaml(.cs)         # 技术栈详情页（第五期，二级页）：双请求并行、存在/不存在/失败三态（引擎目录注册面板已删）、
                                      #   始终 FileViewPane（IdPrefix=StackDetailFile；自建栈 .md 可编辑保存、yaml/json 只读原文，
                                      #   官方/社区/legacy 只读并显示 StackDetailReadOnlyHint）；头行复制本地栈目录与删除钮
                                      #   （确认框区分来源；被引用显示 RemoveBlockedPanel + 跳项目；legacy 不显示删除钮）
    StackMarketDetailPage.xaml(.cs)   # 技术栈广场详情页（engine-stack-market D-SM-12.4，新二级页）：覆写 WindowTitle、
                                      #   只读信息区（作者/维护者/版本/最低引擎/仓库链接）+ 安装/更新操作钮 + 只读 FileViewPane
                                      #   文件预览（IdPrefix=StackMarketFile，按 index size/sha256 校验）；不存在/失败态可重试，返回落广场段
    StackWizardDialog.xaml(.cs)       # 新建技术栈向导（第五期，ContentDialog 两步；自绘页脚与关闭钮，不拦 Closing；落本地栈库）
    Controls/KvPanel.xaml(.cs)        # 两向导预览共用的「键/值」表（第五期 P5 内部件；自身不设 AutomationId）
    Controls/IncubateWizard.xaml(.cs) # 孵化向导面板（第五期，添加页内三步，开源时四步：基本信息/[选许可证]/选栈/预览确认 +
                                      #   想法文件导入三态；开源开关与许可证步（MIT / Apache-2.0、版权人、一句话简介）；创建成功跳新项目详情；
                                      #   选栈行来源文案按 /api/engine/catalog 的 origin：library→AddWiz.BundledStack（本地栈库）、
                                      #   engine→AddWiz.LegacyStack（旧版内置））
  Strings/{zh-CN,en-US}/Resources.json  # 双语串表（D-WN-5；实施期 resw→JSON 替换，见 LocalizationService.cs 头注）
  tools/
    check-res-keys.mjs                 # 双语串表校验 v2（键集/占位符/en纯净度/与冻结 Vue 字典快照对账/引用完备/零死键/
                                      #   代码硬编码/术语锁定等 14 条规则，D-P6-6；快照在 tools/vue-lang-baseline/，node 运行，exit 0=通过）
    smoke.ps1                         # 发布态隔离冒烟（D-WN-9 契约，exit 0=通过）
    smoke-ui.ps1                      # 元素级冒烟（FlaUI/UIA3 驱动隔离实例，D-WN-9.3，exit 0=通过）
    smoke-ui/SmokeUi.csproj           # ↑ 的 dev-only 驱动工程（不进应用编译面/发布闭包）
```

## 构建与发布

```bash
# 构建（门禁命令，零错误）
"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release

# 发布（单目录自包含；旧 Vue 前端已退役，闭包只带 engine-manifest.json + engine/cli/{package.json,lib/**} +
#   engine/gui/{server.js,lib/**} + engine/doc-center/**；不含 profiles/** 技术栈，也不新增 .claude/**）
"C:/Program Files/dotnet/dotnet.exe" publish engine/gui-winui -c Release -o <独立目录>

# 隔离冒烟（独立目录/端口/Mutex/家目录，绝不触碰用户实例）
powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1 [-Port 47799] [-WorkDir <dir>] [-Keep]

# 双语键集校验
node engine/gui-winui/tools/check-res-keys.mjs

# 元素级冒烟（UIA3：窗口标题/单排导航（无菜单栏·主题钮·引擎信息钮·悬浮加号）/首启向导三步/列表文案/
#   设置主题选项卡文字/关于/页签切换/加号进添加页/非空列表卡片/列表铺满与末行靠左）
#   - 末段注册一个临时项目后断言汇总带文本与卡片必须上屏——有项目行的解析只有这条断言覆盖
#   - 向导段逐步断言页脚按钮次序、第 2 步说明句占位符、点「完成」后对话框必须消失（断言面 A–H 见 Program.cs 头注）
#   - 第二期起同驱动覆盖「项目详情」（断言面 I–N 见 Program.cs 头注，共 49 行）：详情页头/流水线/历史/状态与操作/
#     报告面板与 E-07 修复/激活区/备注改绑/落后与不可读等特殊态；夹具 = 随发引擎根（无 profiles/，凭 engine-manifest.json
#     仍可注册为项目根）+ 隔离 home 播种的夹具栈 + 向导孵化的临时项目，
#   - 第三期起各期断言段逐期追加（行级清单以 Program.cs 头注与 P3Rows/SRows/P5Rows/P6Rows/PMRows/OSRows/UCRows/PFRows 行表为单一事实源）：
#     P3-01…28（文档分区）、S01–S27（领域视图含 S22–S27 像素采样回归）、P5-A1…H9+D16/D17/D18/G5（栈与向导；
#     engine-stack-market 改写：栈目录改本地栈库并做逻辑前缀映射 P5LibraryPath、P5-A2 引擎根作纯引擎态项目 fixture、
#     P5-C4 芯片精确序列 layers→env→assets→作者→版本→来源、P5-C7…C15 走 /api/stacks/:name/file、P5-D7 选栈行文案
#     按 origin、P5-G2 官方只读用播种夹具 react-vite-web（📎）、P5-G3 自建可编辑、P5-G4 移开本地栈库做空态并 try/finally 还原；
#     H 段想法导入 13 行因本机文件对话框对 UIA 不可驱动按机器自适应记不覆盖）、P6 段 34 行（en 精确相等/泄漏扫描/
#     越界扫描，26-impl-p6.md §13）+ F 段 F-RC/F-RC-P 真实鼠标点击回归断言；
#   - 第七期起追加 PM 段（功能模块，engine-gui-project-modules 00-decisions D-PM-10；`--pmonly` 反向验证专用）：
#     PM-01…PM-26（进度卡片/清单表/状态看板三种形态、设置页三选一与标题行切换两处同步、四态与折叠、en 逐字与
#     泄漏扫描；夹具 smoke-pm 经向导孵化、INDEX 改写走 PUT doc；PM-27…PM-29 为可选桩项，未做桩时按设计记
#     不覆盖不计 ok/fail）；段首先定窗口尺寸（1440×1700 逻辑 × 系统缩放）；--pmonly 预写 onboarded=true +
#     defaultParentDir=<home>\pm-projects，不写 moduleLayout；
#   - 第八期追加 OS 段（开源标记与开源架子，engine-gui-project-opensource 00-decisions v1.2 D-OS-28；`--osonly`
#     反向验证专用）：OS-01…OS-30（列表卡与详情页头开源芯片、详情「开源标注」三选面板与手动优先、添加页开关与
#     按识别结果预勾、向导开源开关与许可证步、界面向导孵化开源/非开源两路、文档树第一节四个根文档、切 en 与
#     切回中文、不可读行、收尾；夹具 os-open/os-pkg/os-plain/os-lic/os-nolic/os-ui/os-plain2 全部建在隔离目录；
#     不覆盖：悬停说明（UIA 不暴露）、添加页识别中/失败两态（本机回环毫秒级完成，原由 Vue 走查覆盖，旧客户端已退役；服务端识别逻辑由 gui 测试覆盖））；段首先定
#     窗口尺寸（1440×1700 逻辑 × 系统缩放）；--osonly 预写 onboarded=true + defaultParentDir=<home>\os-projects +
#     lang=zh-CN；
#   - 第九期追加 UC 段（版本检查与启动失败分因，engine-gui-update-check 00-decisions v1.1 D-UC-12；`--uconly`
#     反向验证专用 / `smoke-ui.ps1 -UcOnly` 透传）：UC-01…UC-15（纯函数解析/比较/过滤/状态/KeyFor/载荷解析；
#     本地 HttpListener stub 默认 404 静默 + 启动检查 2 次请求与 30 分钟缓存；手动检查逐态（已是最新/新客户端过滤/
#     引擎落后/两线都新/分页 Link/检查中防重入/限流与坏 JSON/下载 URL 回退）；启动自动检查与壳层提示条；
#     PUT en 重启后关于页与提示条 en 逐字 + 泄漏/越界扫描 0 + 切回中文；复制发布目录分别验缺 engine-root 与
#     缺 Node（PATH=隔离空目录）两类启动失败文案，独立端口（47793–47799 空闲）与 Mutex，按 PID 结束；收尾停 stub、
#     PID 核对、清临时目录、恢复语言/设置与隔离核对；StartShell 默认把 stub 地址写入全部子壳的
#     ENGINE_GUI_UPDATE_API_BASE，产品默认匿名访问 GitHub API、不带 Authorization）；段首先定窗口
#     （1440×1700 逻辑 × 系统缩放）；--uconly 预写 onboarded=true + defaultParentDir=<home>\uc-projects + lang=zh-CN；
#   - 顶栏 /fix（2026-12-25）重写 PF 段（engine-gui-winui-native 30-design-shell-left-pane.md §4；`--pfonly`
#     反向验证专用 / `smoke-ui.ps1 -PfOnly` 透传）：PF-01…PF-03（自绘顶栏横跨窗口顶端、品牌名 engine + 品牌词取自
#     串表、主题钮在顶栏右侧且名称随主题切换；窗格收起不改变顶栏几何、收起态引擎信息行隐藏；UIA 与真实鼠标点击各
#     切一次主题、不抢页签高亮；窗格底部不得再有旧主题项；展开复原）；同一判据并入 A–H 段的「窗格折叠回归」，全量跑
#     也覆盖；--pfonly 预写 onboarded=true + defaultParentDir=<home>\pf-projects + lang=zh-CN；整包结果见
#     fix-2026-12-25-title-bar.md；
#     P6 终态全量 237 ok / 0 FAIL（Gate 2 第 3/4 轮，2026-12-12 记载）；PM 段并入后本次整包实跑 265 ok / 0 FAIL
#     （基线 239 + PM-01…PM-26 的 26 行；PM-27…PM-29 可选桩项未做桩记不覆盖 3 行，不计 ok/fail）；OS 段并入后
#     整包实跑见下方实施记录 `engine/design/engine-gui-project-opensource/12-impl-winui.md`（OS-01…OS-30 共 30 行）；
#     UC 段并入后的整包实跑与反向验证结果见 `engine/design/engine-gui-update-check/12-impl-winui.md`（UC-01…UC-15）；
#   - engine-stack-market 追加 SM 段（`--smonly` 反向验证专用 / `smoke-ui.ps1 -SmOnly` 透传）：SM-01…SM-16（两分段/已安装卡
#     芯片固定序与回读、广场卡与搜索/层筛选/空结果/刷新、安装与更新落库校验、广场失败态与已安装段互不影响、广场详情
#     窗口标题/元信息/仓库链接/只读文件预览、不兼容禁用与详情安装、已安装详情自建可编辑 + 官方只读 + 删除确认/成功/
#     被引用拒绝并列出项目、缺栈四处入口与一键安装/失败短句、en 逐字与泄漏/越界扫描、收尾）；夹具与桩：Main 在第一次
#     StartShell 前向隔离 home 的 `.ai-project-engine/stacks/` 播种三枚最小夹具栈（📎 node-nestjs-mongo、vue3-engine 为
#     local，react-vite-web（📎）为 official 并钉死 files/sha256），本地 `StackMarketStub`（HttpListener）默认空 index，
#     StartShell 给全部子壳注入 `APE_STACKS_BASE_URL`（默认各段不访问真实栈仓）；旧段 L 的 `Muted()` 按 origin 三分支
#     （engine/library/其余）且既有段期望同步更新，F2/K/S/P5-D/E/G/P6/PM 复用三夹具栈；全部写操作落在隔离 HOME/TEMP
#     （21-impl-p2.md §11）；SM 段实跑结果见 `engine/design/engine-stack-market/12-impl-winui.md`（SM-01…SM-16 + 整包 330 ok）
powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 [-Port 47797] [-WorkDir <dir>] [-Keep] [-UcOnly] [-PfOnly] [-SmOnly]
```

注：构建输出（`bin/`）不带 `engine-root`（发布闭包只在 `publish` 时拷入），直接运行构建输出目录里的 exe 会提示
「找不到内置引擎（engine-root）」（`Shell.BootFailedNoEngine`，engine-gui-update-check D-UC-10）——请用
`dotnet publish` 输出目录或安装包运行。
更新检查的 GitHub API 基址可用仅供测试的环境变量 `ENGINE_GUI_UPDATE_API_BASE` 覆盖（绝对 http/https URL；回环地址
禁用代理，产品界面不暴露、不写配置文件）；产品默认匿名访问 GitHub API，不发送 `Authorization`、不保存凭据。

NuGet：Microsoft.WindowsAppSDK 1.8.260921001 + CommunityToolkit.Mvvm 8.4.2。本机运行依赖：PATH 需 Node.js 18+。
构建依赖 .NET SDK 10.0.405（仓库根 global.json 钉版，rollForward=disable；D-P6-10）——.NET 8 SDK 编译不了本工程
（LangVersion=latest 在 SDK 8 只到 C# 12，partial 属性（C# 13）报 CS8703/CS9248；勘误：早先把 CS9248 归因于
CommunityToolkit.Mvvm 8.4.0 的 Roslyn 分析器变体不对，见 15-design-p6.md §11.3 第 3 条）。

## 布局约定（2026-12-11 真机整改定案，后续各期页面一律遵守）

- **页面根 `ScrollViewer` 必须 `HorizontalScrollMode="Disabled" HorizontalScrollBarVisibility="Disabled"`，全宽区块不再限宽。**
  首期「主页整体偏右」的根因：根 ScrollViewer 用默认的可横向滚动模式 + 内容限宽 860——WinUI 按内容自然宽度
  给限宽子项定位却按 860 渲染，内容越窄整列越往右偏。
- 窄表单需要限宽时用列定义 `<ColumnDefinition Width="*" MaxWidth="760"/>`（Grid 左对齐时星号列会收缩）。
- `ItemsRepeater` 在 WinAppSDK 1.8 没有 FlowLayout；`UniformGridLayout` 做不到「撑满 + 末行靠左」→ 卡片网格用
  `AdaptiveGridLayout`、换行排布用 `WrapLayout`。
- `ContentDialog` 内置按钮固定「主按钮在左、次按钮在右」；需要自定次序时在内容区自绘页脚。
- `ContentDialog.Hide()` 同样触发 `Closing`（`Result` 也是 None）：在 `Closing` 里拦 ESC 的对话框，必须给自己
  的 `Hide()` 留放行标志（见 `OnboardingDialog.xaml.cs` `_completed`）。
- 已关闭的 `InfoBar` 放在 `StackPanel` 里仍会被 `Spacing` 计入缝隙——用 `PageBase.WireInfoBar/OpenInfoBar/CloseInfoBar`。
- `{ThemeResource …}` 引用的键必须在 WinAppSDK 1.8 实存（`ControlContentThemeFontHeight` 就不存在，运行期才崩）。
- **带 `x:DataType` 的 DataTemplate，ItemsRepeater 不给模板根设 `DataContext`**（x:Bind 经 `IDataTemplateExtension` 直送数据项；
  只有纯 `{Binding}` 模板才被设）。模板根上的点击/悬停等事件处理不能按 `DataContext` 找视图模型——用 `Tag="{x:Bind …}"`
  带索引或 id（第二期实证：列表卡的进详情/移除/悬停三个交互自首期起一律静默失效）。
- **一个 `DataTemplate` 实例不能给多个 `ItemsRepeater` 当 `ItemTemplate`**：WinAppSDK 1.8 按 DataTemplate 实例挂回收池
  （`ItemTemplateWrapper` → `RecyclePool`），共用实例 = 元素跨 Repeater 转用；某一行的项数变少后池里留下失效条目，
  下一个来取元素的行在首趟布局抛 `ItemsRepeater's child not found in its Children collection`（E_FAIL）。应用级的
  `ChipTemplate` 因此只当 `ContentPresenter.ContentTemplate` 用；各芯片行的 `ItemTemplate` 是各自内联的包装模板。
- **UIElement 条目的 ItemsRepeater + NonVirtualizing 布局，重赋 `ItemsSource` 会 AccessViolation**（进程级崩溃，
  2026-12-11 第四期隔离实例两条路径实证：宽度重排重分带、实体卡展开重建；`ItemsSource = null` 先行同样崩）。
  条目即元素的模式下改用 DomainsSection 的 `FillRepeater`「宿主重建」：清空宿主面板、整体换新 Repeater、
  对每个实例只赋一次条目；容器 Id 挂当前实例，UIA 树里同一时刻只有一个。数据条目 + 模板（芯片行）的重赋不受影响。
  （MarkdownView 曾是「UIElement 条目 + 虚拟化 StackLayout」，2026-12-13 起根已改成普通 `StackPanel`，见下一条。）
- **高度参差的富文本块不要放进虚拟化 `ItemsRepeater`（`StackLayout`）；文档这类内容直接用普通面板**。虚拟化靠
  「已实体化块的平均高度」估算布局原点与滚动范围，块高参差（段落 / 列表项 / 代码块 / 表格混排）时估算随实体化集合
  变来变去，布局原点跟着跳；`ItemsRepeater` 自己的视口偏移记账（期望偏移 → 滚动器没兑现 → 记成「兑不了的偏移」→
  再度量）一旦每轮都算出新的待兑现量，它就在 `LayoutUpdated` 里把自己再标成需要度量——XAML 布局管理器把这算进同一轮
  计数，250 轮后 `Layout cycle detected` failfast（0xC000027B，整个客户端连同后端一起没）。2026-12-13 的布局环追踪
  实证：最后 8 轮迭代里每轮都是 `ItemsRepeater` 的 `LayoutUpdated` → `Measure`；稳定用例 = 打开文档后紧接着进编辑、赋值、
  保存重渲染（修复前 14/14 崩，改根后 14/14 不崩）。WinAppSDK 1.8 的 `StackLayout` 只有 `Spacing` / `Orientation`，没有关虚拟化的
  开关。行高一致的列表（文件树）不受影响，照旧用 Repeater。细节见
  `engine/design/engine-gui-winui-native/fix-2026-12-13-md-layout-cycle.md`。
- **点击会重建自身所在容器的交互，把重建推迟到下一拍**（`DispatcherQueue.TryEnqueue`）：在 Click 处理器栈里
  把点中的元素连同其容器摘出树，WinAppSDK 1.8 不稳（第四期与上一条同源实证后一并收敛）。
- **`Line` 要横向跟随容器宽，用 `Stretch="Fill"`（配固定 Height），不要用 SizeChanged 回填 X2**——回填会形成
  「X2 → 期望宽 → 容器宽 → X2」的布局环（`Layout cycle detected`，第四期隔离实例实证）。
- **容器要进 UIA 树必须自带自动化对等项**：`Panel` / `Border` / `ContentControl` / `UserControl` 缺省没有对等项，光设
  `AutomationProperties.AutomationId`（乃至 `AccessibilityView`）查不到。带 Id 的容器用 `Views/Controls/AutomationContainer.cs`
  的 `AutomationGrid` / `AutomationStackPanel` / `AutomationContentControl`；`ItemsRepeater` 设 `AccessibilityView="Control"` 即可。
- **XAML 里声明的元素搬进复用件内容区（`SectionBox.Content`、`FileViewPane.Content` 等）前必须先摘父级**
  （`DetachFromParent`）：WinUI 不允许带父元素再挂到新父级，否则进程级崩溃 `Element is already the child of another
  element`（第五期实证：引导面板挂进 FileViewPane）。
- **代码侧生成的元素要跟随明暗切换：只切 Style、把 `{ThemeResource}` 写进 Style**；直接赋画刷会停在取值时的主题——
  `Application.Current.Resources[key]` 索引解析的是应用级主题，不跟随元素级 `RequestedTheme` 覆盖（第四期实证 +
  DictProbe 五项复证；分区主题画刷声明在分区自己 XAML 的 `ThemeDictionaries` 里、按 `ActualTheme` 显式取字典）。
- **行内 `//` 注释与语句同行会吞掉其后的赋值/语句**（`a = 1, // 注释… b = 2` 里 `b` 从未编译进程序，编译器零告警）——
  第四期独立验收五缺陷中三处同根因；注释一律单独成行。

## 冒烟断言的边界

- **UIA `Invoke` 能隔着没关的对话框点到底下的页面**：后面的页面断言全过不能证明对话框关了。凡是「关掉/切走」
  类的交互，必须直接断言原元素已从 UIA 树消失（首启向导「完成点了没反应」因此漏了整整一期）。
- 隔离冒烟是全新用户、恒为 0 个项目；有数据才走的分支要专门构造（见上「非空列表卡片」）。
- 新断言要反向验证：拿修复前的构建跑同一驱动，必须恰好失败在新增项上。
- UIA 之外，涉及真实点击的改动另用真实鼠标/键盘输入复验（隔离实例；每次点击前核对目标窗口在前台且位于点击点最上层）。
- **「元素在 UIA 树里」只在它可见时成立**：折叠（`Visibility=Collapsed`）的子树整块不在树里，所以「消失」类断言用
  `exists == false` 即可；反过来，加载态 / 失败态才出现的 `*State` 面板、报告面板等要先把它等出来再断言。
- UIA 形态（第二期实测，WinAppSDK 1.8）：`InfoBar.Message` 报成它下面一个 `Text#Message`；`RadioButton` / `CheckBox` /
  `Expander` 分别走 SelectionItem / Toggle / ExpandCollapse 模式（`Expander` 报成 Button，名字 = 可读名）；
  顶部页签报成 `TabItem`，`SelectionItem.Select()` 即触发 `ItemInvoked`；`ContentDialog` 里的元素**两种形态都实测出现过**
  ——主窗口子树的 `Window`（类名 Popup）节点的孩子、或独立顶层窗口（P2 与 P5 的记录各执一词，P5 冒烟两态都见过）
  ——驱动按「主窗口后代 + 本进程全部顶层窗口」双域查找，段首清场流浪对话框（未点掉的模态对话框会让后续
  `ShowAsync` 抛 Only a single ContentDialog can be open）；`ItemsRepeater` 的行按视口实体化——UIA 树里只有滚到
  附近的十几行，「行数」数不了树（21-impl-p2.md §11.3 的 J-7 改为滚到底后比对最后一行）；tooltip（`ToolTipService`）
  不经 UIA HelpText 暴露，悬停提示断言不了。MarkdownView 的块不是 Repeater 了（2026-12-13 去虚拟化）：块元素全部
  在树上，UIA 文本查询能数到视口外的块。
- **模态对话框/首启向导开着时，真实鼠标输入被其全窗遮罩吞掉**（UIA Invoke 与键盘 Enter 不经鼠标管线，不受影响）
  ——「真实点击全灭、UIA 对照正常」先查是不是向导/对话框开着（第六期验收复测根因：验收 HOME 的 settings.json
  预置损坏[PowerShell UTF8 带 BOM / 参数传 JSON 剥内层引号]→onboarded=false→向导误弹；预置必须用 node 写
  UTF-8 无 BOM 合法 JSON 并断言 onboarded==true 再发点击）。
- **真实鼠标点击断言的两个驱动侧坑**（F-RC-P 六轮红的根因，26-impl-p6.md §13.6）：① SendInput 绝对坐标必须带
  `MOUSEEVENTF_VIRTUALDESK` 且驱动声明 PerMonitorV2，否则落点按主屏缩放错位；② Frame 返回栈会保活已离场页面的
  自动化节点（几何冻结在拆离那一刻）——「返回后马上点击」要对**新查到的**元素矩形重试（≤4 次），按冻结坐标点会落在活卡片外。
- **本机（验证机）上经典 Win32 文件对话框对 UIA 不可见不可驱动**（#32770 不进 UIA 树、点击 Invoke 抛
  E_UNEXPECTED）——文件选择类断言按「UIA 可见→全量断言；不可见→RAW 关掉残留模态后记不覆盖」机器自适应
  （24-impl-p5.md §12.8）；真实鼠标复验归真机清单。

## CI 构建（D-P6-9，15-design-p6.md §7；发布切换轮已改版）

- **`build-winui` workflow**（`.github/workflows/build-winui.yml`，独立文件）：`client-v*` tag → 正式 Release
  （先校验 tag 与 csproj `<Version>` 一致；WinUI 自包含 zip + Inno Setup 安装包，标题
  `engine-gui client vX（WinUI 原生客户端 · 内置引擎 Y）`）；push `main` / `workflow_dispatch` 手动触发 →
  只构建并上传 Actions 构建产物（保留 90 天），不建任何 Release（2026-12-21 起；Releases 只留正式版）。
  引擎版本 `v*` tag 不触发本工作流（只走 publish-marketplace）。
- 流程：检出 → setup-dotnet（读仓库根 `global.json`，NuGet 缓存按 `packages.lock.json` 哈希）→ setup-node →
  `check-res-keys.mjs`（14 条规则）→ `restore --locked-mode` → 自包含 `publish` → 产物存在性检查
  （`EngineGuiWinUI.pri` 缺失即失败；不得用 `-p:EnableMsixTooling=false` 绕过——产物启动即崩）→ Inno Setup 安装包
  → zip → upload-artifact（保留 90 天）→ Release（仅 `client-v*` tag）。
- 发版硬约定（见仓库根 `RELEASING.md`）：动到 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、
  `engine/cli/package.json`、`engine/doc-center/**`、`engine-manifest.json`）的引擎改动必须随一次 `client-v*` 发版；
  只改 `.claude/` 的引擎发布不需要客户端发版（CI 自动拦截列为后续增量，engine-gui-update-check D-UC-11 / D-UC-15）。
- 发布闭包不含栈（`profiles/**`）也不新增 `.claude/**`：官方/社区栈在独立栈仓 `ai-project-engine-stacks`，按需装到
  本地用户栈库；`engine-root` 作为纯引擎态项目 fixture 由 `engine-manifest.json` 标志（`validateRoot` R-1）。CI 的
  产物存在性检查把 `engine-root/profiles` 纳入「不得存在」断言（`build-winui.yml`），`smoke.ps1` 同样断言其不存在。
- 改了 `PackageReference` 后：本地 `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --force-evaluate`
  并入库 `packages.lock.json`，否则 CI 在锁定还原处以 NU1004 失败（已实测）。

## 部署布局（D-WN-4，实施期修正版）

```
<exeDir>/
  EngineGuiWinUI.exe + WinAppSDK/.NET 自包含运行时（pri 含）
  engine-root/                        # 引擎根镜像（引擎根=此目录，非 exeDir 本体，见 01-impl-skeleton.md §D-WN-4）
    engine-manifest.json              # 同时是 validateRoot 认引擎根作项目根的标志（R-1）
    engine/cli/package.json + lib/**  # 引擎 core 闭包（零 npm 依赖）
    engine/gui/server.js + lib/**     # 本机服务（gui→cli 相对 require 与仓库同构）
    engine/doc-center/**              # doccenter.js DC_DIR（仓库源=engine/doc-center）
```

发布闭包无 `profiles/**`（技术栈不随客户端分发，按需装进本地用户栈库），也不新增 `.claude/**`。
全新用户首启零配置：空 `~/.ai-project-engine` → 自动探测命中随发引擎闭包（`source=auto`）；首次打开技术栈页本地栈库为空
（`GET /api/stacks` 返回 `stacks:[]`），到「技术栈广场」按需安装官方栈。

## 壳生命周期（D-WN-3）

- 端口探活（400ms）→ 占用复用｜spawn `node engine-root/engine/gui/server.js --port <p>` → 150ms 轮询 ≤20s。
- 启动失败按原因分两类文案（engine-gui-update-check D-UC-10；`ServerHost.EnsureServerAsync` 返回 `ServerStartResult`）：
  缺 `engine-root/engine/gui/server.js` → `Shell.BootFailedNoEngine`（请运行发布目录或安装包里的客户端，不要直接运行
  构建输出目录（`bin`）里的 exe）；`node` spawn 失败或 20s 端口未就绪 → 原 `Shell.BootFailed`（Node.js v18+ / PATH 提示）。
  20s 轮询不变；失败文案随语言切换按原因键重取（`ShellViewModel.BootFailureKey`）。
- 收尸双保险：优雅 `Kill(entireProcessTree)`（Window.Closed）+ Job Object `KILL_ON_JOB_CLOSE` 兜强杀/崩溃
  （结构体按 winnt.h 布局 marshal 144B，gate1 实证内核唯一接受值；绑定失败记 Win32 错误码进日志）。
- 单实例：命名 Mutex（参数化）+ 二启聚焦退出（窗口标题 zh/en 双语言候选匹配）。

## 本地化（D-WN-5，实施期机制替换版）

- 双语 JSON 串表成对（zh-CN 缺省 + en-US，EmbeddedResource 随程序集分发），键集校验脚本锁回归；
  文案底稿=已冻结的 Vue 字典快照（原 zh-CN.mjs，2026-12-25 随旧客户端退役固化在 `tools/vue-lang-baseline/`）。resw→JSON 的替换缘由（本机 makepri RESW indexer 失效）见
  LocalizationService.cs 头注与 02-impl-pages.md §5。
- 语言三值=服务端 settings.lang（auto|zh-CN|en），auto=系统显示语言归一（zh*→zh-CN、其余→en-US）；
  语言切换显式 SetLanguage（不依赖 PrimaryLanguageOverride，#1687 语义不变）。
- 切换后外壳重建当前页刷新文案（页面重建粒度，整应用重载列为后续优化）。
- 版本检查与启动失败缺引擎的 16 条新键（engine-gui-update-check D-UC-7）全部列进 `tools/check-res-keys.mjs` 的
  `ZH_NATIVE_ONLY`（zh 原生独有的键 en 自由）。R5/R6 原先读 Vue 字典，Vue 浏览器客户端 2026-12-25 退役后改读
  `tools/vue-lang-baseline/{zh-CN,en}.mjs` 冻结快照（15-design-p6.md §4.7 的 R-13 兑现），14 条规则不变。
- engine-stack-market 本批（D-SM-15）：69 行（62 新增 + 7 改值）、删 7 旧键，键数 530 → **585 键成对**；`ZH_NATIVE_ONLY`
  再追加 **67 条**（`PageStacks.MarketRefresh` 走 R6 快照不列白名单）；`KEY_PREFIX` 追加 `StackMarket`。
  2026-12-26 /fix 增「安装全部官方栈」5 条原生键（`PageStacks.InstallAll*`，追加 `ZH_NATIVE_ONLY` 5 条），
  当前 **590 键成对**；`check-res-keys.mjs` 实跑输出 `双语串表校验通过（v2）：590 键成对 · 14 条规则通过`。

## 实施期根因修复（元素级冒烟抓获，02-impl-pages.md §6）

- **UI 线程同步上下文**：自定义入口（DISABLE_XAML_GENERATED_MAIN）下 UI 线程缺 SynchronizationContext，
  await 续体落线程池——后续元素读写抛 `RPC_E_WRONG_THREAD`（空消息 COMException）。MainWindow 构造器
  显式安装 `DispatcherQueueSynchronizationContext` 后全链路归位。
- **boot 收尾重试**：遮罩收起/导航/向导触发经 `FinalizeBootUi`+每秒重试（内容树瞬断期自愈）；
  元素写统一 `UiWrite` 兜底、元素读经 `SafeActualTheme` 降级——健康会话零触发。

诊断日志：`%TEMP%/engine-gui-winui.log`（隔离冒烟经 TEMP 注入自然落隔离目录）。
