# Gate 2 交付检查报告 — engine-gui-winui-native（第一期实施产物）

**模块**：engine-gui（Windows 原生客户端重写第一期）
**检查时间**：2026-12-10
**检查对象**：`engine/gui-winui/`（38 个源文件，本轮逐目录实读）+ `engine/gui/` 过渡面（native.js / App.vue 现状实读）+ 实施记录 `01-impl-skeleton.md` / `02-impl-pages.md`
**依据**：`00-decisions.md` D-WN-1~11 + `00-roadmap.md` P1 验收口径 + gate1-report.md（WARN 修订项）
**输入门禁（脚本已执行，按 ask 不重跑）**：dotnet build exitCode=0｜发布态冒烟 exitCode=0（尾部输出随 ask 附，本轮与脚本逐行格式核对一致）｜npm test exitCode=0｜vite build exitCode=0（修复 0 轮后）
**检查性质**：只查不改；本轮全部判定证据为检查员本人实读/实跑（标注命令），ask 自带材料单独标注

## 总判定：**PASS（继续）**

九项必查全过（G2-01~09，见下表）。三缺陷根治行为面全部由本轮 ask 附带的隔离冒烟输出实证；两条设计→实施机制偏差（D-WN-4 布局、D-WN-5 串表机制）均有完整证据链并已登记于实施记录，属"证据修正"非"证据缺失"。两条非阻塞观察项记入文末（冒烟工程残留文件清理、smoke-ui 本轮未复跑）。

## 逐项检查（ask 九必查）

| 编号 | 检查项 | 结果 | 判定依据（本轮实读/实跑） |
|------|--------|------|--------------------------|
| G2-01 | 设计决策逐条有落地证据（引用真实路径与行） | **PASS** | D-WN-1~11 逐条核对全命中，见「G2-01 逐决策证据」节；两处实施期修正（布局算术、resw→JSON）证据链完整且已登记 |
| G2-02 | 第一期范围内无网页承载（WebView2 页面与桥接已移除，非界面保留项有说明） | **PASS** | `grep -rniE "webview2|corewebview2|ExecuteScriptAsync|bridgeCall|__ENGINE_SHELL__" engine/gui-winui --include=*.cs --include=*.xaml --include=*.csproj` → 仅 3 处**注释**（MainWindow.xaml:9 / MainWindow.xaml.cs:2 / csproj:2,37）零代码命中；MainWindow.xaml 无任何 web 控件（内容=MenuBar+NavigationView+Frame+启动遮罩）；发布闭包无 www-dist/mermaid/highlight（csproj:70 注释明记移除、:71-79 ItemGroup 无此类目）；保留的非界面项两条均有说明：① WebView2 托管投影 dll 经 WindowsAppSDK 传递落入发布目录——原生代码零引用、运行时不加载、无官方裁剪口（csproj:37-38 说明，D-WN-1.2 原样保留）；② doc-center/** 为服务端 doccenter.js DC_DIR 数据文件（csproj:68），非界面承载 |
| G2-03 | 三缺陷根治证据（首启隔离冒烟／强杀回收／无网页桥接） | **PASS** | ①缺陷1+全新用户首启：ask 附冒烟输出 [4/6] 全绿——`source=auto`、`effectiveRoot==engine-root 闭包根`、`settings.ok=true（engine-cli 1.0.4）`、`onboarded=false（首启向导将触发）`、projects 空、overview 200 不再 503、settings.json 落隔离家目录且用户真实 settings.json 未触碰；②缺陷2：ask 输出 [5/6]——`node 子进程 79664`→`taskkill /F` 壳→`≤5s 全部回收（job 兜底生效）`；机制面 JobObject.cs:34-52 结构体（Basic 前+IoInfo 第二+四 UIntPtr，**无 UELimitFlags**=gate1 WARN 修订已并入）、:83 `child.Handle` 全权限句柄绑定、:92-93 失败记 `Marshal.GetLastWin32Error`；③缺陷3：桥不存在——gui-winui 零桥代码（G2-02 grep）+ gui 侧 native.js 现为 24 行二态（isTauri/浏览器，`__ENGINE_SHELL__`/bridgeCall/onShellCommand 全删，仅历史注注释）+ App.vue 无 bindShellCommands/isShell（grep 零命中） |
| G2-04 | 冒烟脚本真实断言设计契约、未靠手动指定引擎位置绕过（读脚本逐条核对） | **PASS** | smoke.ps1 全文 190 行实读：启动仅传 `--port $Port --mutex-name "$MutexName"`（:73），隔离家目录=新建空目录（:37-41），**未植入任何 settings.json/engineRoot**；断言 5 硬性要求 `source=auto`（:105）且 `effectiveRoot==<publishDir>\engine-root`（:109-113）——在任何 PUT 之前执行（唯一次 PUT=`{"theme":"dark"}` :125，在 :103-116 断言之后，且 theme 键不涉引擎位置）；壳侧也不存在绕过通道：LaunchOptions.cs:15-21 只解析 `--port/--mutex-name`，无引擎位置参数；smoke-ui/Program.cs 同核对（:47 仅 --port/--mutex-name，:50-53 隔离环境，向导断言期望值运行时读 `Strings/*/Resources.json` :334-335 零硬编码，onboarded=true 落盘断言 :117-124）。断言与退出码契约：Fail() 聚合 :29-30，任一失败 exit 1 :183-187，全过 exit 0 :189 |
| G2-05 | 后端零变更或变更已显式决策 | **PASS** | `git status --porcelain engine/gui engine/gui/src-tauri .github/workflows/desktop-client.yml engine/cli`（本轮实跑）：`engine/gui/server.js`、`engine/gui/lib/**`、`engine/cli/**`、`src-tauri/**`、desktop-client.yml **零条目**；gui 恰 4 个改动文件（startup.html/App.vue/native.js/styles.css）——其中 App.vue/native.js 含本轮 ask 明令的 D-WN-8 桥接面清理（显式决策，02-impl §4 登记与设计句面「退役期清理」的差异），startup.html/styles.css 保持上轮永久保留项原状；server.js `--port` 既有能力被消费（gate1 实读 :722），零后端新增 |
| G2-06 | Vue 界面过渡期仍可用 | **PASS** | 门禁（ask 记录，未重跑）：npm test exitCode=0（46 基线）+ vite build exitCode=0；现状实读：native.js 二态桥完整（isTauri→Tauri 插件直调 :9-19/:23-34、浏览器降级 :10/:24-26），App.vue currentTitle() 真缺陷修复保留（:27-45）、syncTitle 门控 isTauri（:43-45）、F5/右键拦截门控回落 isTauri——清理后 Vue 界面=上轮之前浏览器形态+Tauri 形态双可用，零壳依赖残留 |
| G2-07 | Tauri 壳保留 | **PASS** | `engine/gui/src-tauri/` 全目录实存（Cargo.toml/Cargo.lock/build.rs/capabilities/gen/icons/src/target/tauri.conf.json，src/main.rs 在档，本轮 ls 实证）；git status 零条目=零触碰；native.js isTauri 分支保留=回滚形态可用（G2-06） |
| G2-08 | 双语资源成对 | **PASS** | 本轮实跑 `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 144 键成对（zh-CN = en-US，无空值）` exit 0；文案逐字抽查 10 键（临时脚本对拍 zh-CN.mjs 双引号值）：9/10 逐字一致，唯一差异 `PageList.Empty`（「点右下角的 + 号」→「点「添加项目」按钮」）= D-WN-6.1 预授权微调且已在 02-impl §7.1 登记，en 侧同步改写——合规 |
| G2-09 | 脚本已执行的四项门禁（读输出核对，不重跑） | **PASS（按 ask 记录）** | ask 本轮明确给出全部四项 exitCode=0：dotnet build／发布态冒烟／npm test／vite build（修复 0 轮后）；冒烟尾部输出与 smoke.ps1 自身打印格式逐行吻合（`[1/6]..[6/6]` 结构、`[ok]` 行逐条对应 Pass() 调用 :84/:99/:104-116/:119/:122/:129-133/:143/:153/:162、结束语= :188 逐字）——输出与脚本自洽，无篡改疑点；pid 79664/闭包 213.2MB 为独立一轮运行值（与 02-impl 的 79104/213.2 各自成轮，不矛盾） |

## G2-01 逐决策证据（D-WN-1~11，全部本轮实读；路径均相对 `engine/gui-winui/`）

| 决策 | 落地证据（本轮实读行号） |
|------|--------------------------|
| D-WN-1 工程形态 | ✅ 原地改造实存：csproj:11-33（net8.0-windows10.0.22000.0 / WindowsPackageType=None / WindowsAppSDKSelfContained+SelfContained / win-x64 / PublishSingleFile=false / DISABLE_XAML_GENERATED_MAIN）；:39-42 WindowsAppSDK 1.8.260921001 + CommunityToolkit.Mvvm **8.4.2**；:47-49 `Compile Remove="tools\**"`（FlaUI dev-only 不进编译面）；分层目录树实存（Infrastructure 7 文件/ViewModels 2/Views 13/Strings 2/tools 4，find 清点）；MainWindow.xaml:20-33 MenuBar（文件[添加·退出]/视图[刷新·切主题]/帮助[关于]）+:37-47 NavigationView `PaneDisplayMode="Top"` 三关+Frame；菜单直调 ShellViewModel（MainWindow.xaml.cs:158-166 WireShellCommands，事件→窗口，无桥无分发协议） |
| D-WN-2 窗口外观 | ✅ 标准标题栏+明暗配色+背景不设（MainWindow.xaml.cs:111-119，`BackgroundColor 一律不设` :118）；Mica 降级链 22621/22000/纯色（:62-80 ApplyBackdrop）；明暗跟随=RootGrid.RequestedTheme 即时切+PUT 落库（:190-224 + ShellViewModel.cs:117-134 SetThemeAsync/PersistThemeAsync，双客户端同键）；:204-223 Loaded 后补应用兜底 |
| D-WN-3 后端对接与生命周期 | ✅ HTTP 直调：EngineApi.cs:60-176（HttpClient BaseAddress=127.0.0.1:Port :70、非 2xx 或 ok:false 抛 EngineApiException 携服务端短句 :148-154、六端点+sync :78-134）；参数化：LaunchOptions.cs:6-23（缺省 47730/`Global\engine-gui-winui`）+Program.cs:10-16（窗口创建前 Configure+TryAcquire）；ServerHost.cs:31-41 探活 400ms→:44-51 复用｜:61-86 spawn `node engine-root/engine/gui/server.js --port <p>`（CreateNoWindow）→:89-100 150ms 轮询≤20s；强杀根治=JobObject.cs（见 G2-03）；优雅收尸=ServerHost.cs:103-117 Kill(entireProcessTree)（MainWindow.Closed :53-58 挂接）；失败错误态=MainWindow.xaml:49-71 BootPanel（InfoBar+重试/退出） |
| D-WN-4 发布态引擎闭包 | ✅ csproj:71-79 ItemGroup=engine-root 镜像（engine-manifest.json+engine/cli/{package.json,lib/**}+engine/gui/{server.js,lib/**}+engine/doc-center/**+profiles/**，PreserveNewest）；闭包源实存（本轮 ls：仓根 engine-manifest.json ✓、profiles/{go-vue3,node-nestjs-mongo} ✓、engine/cli/package.json ✓、engine/doc-center ✓）；**实施期修正已登记**（01-impl §4.1：设计句平铺布局三级上溯落 exeDir 父目录永不命中——冒烟断言 5 首轮抓获，修正为 engine-root/engine 双层镜像与仓库同构）；生效链由冒烟实证（G2-03①）；dev 裸 build 无引擎=设计既定（闭包仅 publish 拷入，csproj:58 注释） |
| D-WN-5 双语骨架 | ✅ 成对串表：Strings/{zh-CN,en-US}/Resources.json 144 键（本轮校验脚本实跑成对，G2-08）；**机制替换已登记**（LocalizationService.cs:1-12 头注：本机 makepri 四份 RESW indexer 静默失效的最小复现证据链→EmbeddedResource JSON 进程内串表；csproj:51-56；02-impl §5 全记录）；切换机制=显式 SetLanguage 绕开 #1687（LocalizationService.cs:55-63）+auto 归一（:66-74 GlobalizationPreferences）+语言切换外壳重建当前页（MainWindow.xaml.cs:264-271）；语言三值 PUT 逐键（SettingsPage.xaml.cs:205-223）；PRI 链路句面随机制替换一并废弃（如实） |
| D-WN-6 四页+向导 | ✅ 列表页：ProjectListPage.xaml.cs:24-32 文案装配/:61-86 hover 移除+ContentDialog 确认→DELETE/:89-94 一键升级；ProjectListViewModel.cs:63-116 卡片投影（note‖root 标题/doctor chip verdictStyle :44-51/激活·栈 chip :101-113/错误卡 :66-74/stale 口径 :76-79）+升级重放 sync 静默→activate（VM 后半段+EngineApi.cs:122-134 result 载荷）；**整卡点击留空零占位**（本轮 grep ProjectListPage.xaml：卡片 DataTemplate 内零 Tapped/PointerPressed 手势，仅页内按钮 Click；ProjectListPage.xaml.cs:3 注释标注 P2 接入点）；添加页 AddProjectPage.xaml.cs:19-98（back 链接/单模式卡/FolderPicker :46-60/POST :64-92/服务端短句直显 :82）；设置页 SettingsPage.xaml.cs:20-288 四节全量（引擎位置保存/恢复自动探测使能口径 :74-137、主题双钮 :156-183、语言三钮含系统后缀 :186-203、默认位置 :225-266，全部 PUT 逐键）；关于页 AboutPage.xaml.cs:29-86（品牌渐变 logo XAML 重绘 AboutPage.xaml:21-29、信息四行值区 IsTextSelectionEnabled :59-98、三外链 Launcher.LaunchUriAsync :75-85 壳内直开）；向导 OnboardingDialog.xaml.cs:16-195（三步 :73-88、ESC 一律取消 :120-125、完成 PUT 四键 :127-152=OnboardingModal 同构、XamlRoot 就绪等待 MainWindow.xaml.cs:376-408）；明确不含项零实现零占位（Views 目录清单核对） |
| D-WN-7 观感规范 | ✅ 零自定义 FontFamily（grep Views+App+MainWindow：仅 4 处 `{ThemeResource SymbolThemeFontFamily}` FontIcon 图标字体=主题资源引用）；硬编码色仅品牌渐变一处（AboutPage.xaml:21-29 #3b6fd4/#7c5cd6/#ffffff=D-WN-6.5 SVG 重绘品牌识别色豁免，02-impl §7.4 登记）；卡片描边走 ThemeResource（ProjectListPage.xaml:96-97 DividerStrokeColorDefaultBrush）；滚动原生 ScrollViewer；正文可选 AboutPage.xaml:59-98；控件全系统默认模板（选中态=AccentButtonStyle/DefaultButtonStyle 切换 SettingsPage.xaml.cs:156-165，不重模板） |
| D-WN-8 过渡期处置 | ✅ 本期执行 ask 明令的桥接面清理（与决策句面「退役期清理」差异已在 02-impl §2/§4 登记）：native.js 现 24 行二态（历史注 :3-4）、App.vue 现 currentTitle 修复保留（:27 注释「D-WN-8 永久保留项」）；styles.css/startup.html 零触碰（git status 与上轮同名单）；src-tauri/yml 零条目（G2-05/07）；currentTitle 修复逐行核对未回退 |
| D-WN-9 验证与门禁 | ✅ smoke.ps1 九项断言齐备且本轮 ask 附输出全绿（G2-04 逐行核对）；smoke-ui.ps1+smoke-ui/ 驱动工程实存（FlaUI.UIA3，隔离同构 47797/`Global\engine-gui-winui-smoke-ui`），断言面 10 项与页面 AutomationId 清单一一对应（本轮 grep Views：ListSummary/ListEmptyText/SettingsEngineBox/SettingsSaveEngineBtn/SettingsLangAutoBtn/SettingsThemeDarkBtn/AboutClientVer/AboutRepoLink/AboutInfoHead 全在档）；元素冒烟上轮 exit 0（02-impl §0），本轮未复跑（见「未运行项」）；真机清单归用户验收（设计口径） |
| D-WN-10 发布不切换 | ✅ desktop-client.yml 零 diff（git status 无条目+`git diff --stat` 空输出，本轮实跑）；发布客户端仍 Tauri |
| D-WN-11 风险回滚 | ✅ 全程未 commit/push（git status 与会话快照同构：新增文件全在未跟踪目录内）；Job 修复已由冒烟断言 6 端到端实证（风险行 1 的"如仍失败"分支销项）；MRT 风险随机制替换消失（02-impl §9 如实）；sync-ctx 结构坑已修（MainWindow.xaml.cs:21-38 显式安装 DispatcherQueueSynchronizationContext，RPC_E_WRONG_THREAD 根因档 02-impl §6.1） |

## 本轮实跑命令清单（检查员执行）

| 命令 | 结果 |
|------|------|
| `grep -rniE "webview2|corewebview2|bridgeCall|onShellCommand|__ENGINE_SHELL__|SendScriptAsync|ExecuteScriptAsync" engine/gui-winui --include=*.cs --include=*.xaml --include=*.csproj --include=*.ps1 --include=*.mjs` | 仅 4 行注释命中，零代码 |
| `node engine/gui-winui/tools/check-res-keys.mjs` | `144 键成对（zh-CN = en-US，无空值）`，exit 0 |
| `git status --porcelain engine/gui engine/gui/src-tauri .github/workflows/desktop-client.yml engine/cli engine/workflows …` + 全仓 porcelain | gui 恰 4 文件；server.js/lib/cli/src-tauri/yml 零条目（详见 G2-05） |
| `git diff --stat .github/workflows/desktop-client.yml` | 空输出（零 diff） |
| 文案对拍临时脚本（node，zh-CN.mjs ↔ Strings/zh-CN/Resources.json 10 键） | 9 MATCH / 1 预授权差异（PageList.Empty） |
| `grep` 系列：FontFamily／硬编码色／Tapped／IsTextSelectionEnabled／AutomationId／www-dist/mermaid/highlight | 结果见 G2-01/02/07 各行 |
| 闭包源存在性 `ls engine-manifest.json profiles engine/cli/package.json engine/doc-center` | 全实存 |
| bin 产物污染检查 `find engine/gui-winui/bin -name "cfg-*.xml" -o -name "*.resfiles"` | 零命中（makepri 调查残留未进编译/发布面） |

## 未运行项（如实）

1. **四项门禁未重跑**（dotnet build/发布态冒烟/npm test/vite build）——ask 明示脚本已执行且给出全部 exitCode，按 Gate 2 口径读输出核对（G2-09）。
2. **smoke-ui.ps1（FlaUI 元素级冒烟）本轮未复跑**——不在 ask 四门禁之列；最近一次实跑为页面实施轮 exit 0 十断言全过（02-impl §0/§3，含向导三步走通+onboarded=true 落盘）。本轮核对其脚本与断言目标静态成立。
3. **真机观感与手感项**（Mica 明暗观感/字体渲染/FolderPicker 真机操作/任务管理器强杀复核/向导手感）——D-WN-9.4 用户真机验收清单既定范围，本环境 headless 不可执行，历轮口径如实留用户。

## 非阻塞观察项（记录，不改变判定）

1. **冒烟调查残留文件**：`engine/gui-winui/` 根部存有 makepri RESW indexer 失效调查的过程产物（cfg-b.xml/cfg-f.xml/log-b.txt/rf-back.resfiles/rf-fwd.resfiles/resources-mini.resfiles/resources-rel.resfiles）；已实证不进编译面与发布闭包（find bin 零命中、csproj 无引用），但 .gitignore（bin/obj/.vs/*.user）未覆盖之——该目录整体未跟踪，**首次 commit 前应删除**，避免调查残留入库。
2. **工作树内 gui 范围外的未提交改动**（.claude/commands/pipeline.md、engine/05-workflow-adapter.md、engine/manual/07-workflows.md、engine/workflows/pipeline-generic.dwf.ts、engine/INDEX.md）：属 pipeline 工作流模块改动，不在 engine-gui 第一期交付面与后端零变更约束（server.js/engine/gui/lib/engine/cli）之列，本轮仅登记不判罚。

## 判定

**PASS — 继续。** 九必查全过：设计决策 11 条逐条有真实路径/行级落地证据（两处实施期修正有完整证据链并登记）；第一期交付面零网页承载且保留项有说明；三缺陷根治行为面由本轮隔离冒烟输出+代码静态实证闭环（全新用户 source=auto+onboarded=false 首启路径、强杀壳 node ≤5s 回收、桥面零存在）；两冒烟脚本全文核对无手动指定引擎位置绕过（壳参数面只有 --port/--mutex-name，隔离家目录空启动，断言在任何 PUT 之前硬性要求 source=auto）；后端零变更、Vue 过渡客户端双形态可用、Tauri 壳与发布链完整保留、双语 144 键成对且逐字抽查合规。INDEX.md 已按追加式记录本判定。

## 主会话交付复核补记（2026-12-10，Gate 2 之后）

本报告的 PASS **没有拦住一个真实数据下必现的缺陷**：主会话在用户真实数据（8 个项目）上启动发布产物，项目列表一片空白。根因是 `DoctorSummary.Summary` 被建成字符串而真实载荷是计数对象——只要有项目就解析失败，再叠上异常不进日志、错误横幅漏变更通知，表现为无任何痕迹的空白。已修复并补强冒烟（含反向验证），详见 `02-impl-pages.md` §10；修复后六项门禁主会话实跑全绿，真实数据列表正常上屏。

本报告漏判的原因，如实记录：

- G2-03 以「全新用户首启路径的隔离冒烟输出」作为缺陷根治证据，该路径恒为 0 个项目，**有项目时的行为没有任何证据**；
- G2-09 对四项门禁只读输出核对，未重跑；smoke-ui 未复跑（见「未运行项」2）；
- 双语键逐字对拍、设计条目逐条落地等检查都在，唯独缺「拿真实数据跑一遍」这一条。

后续各期的 Gate 2 必查项应加一条：**发布产物必须在真实（非空）数据上运行过，且界面冒烟覆盖非空形态**。同次复核另修复应用图标缺失（标题栏默认白方块 → 品牌图标），并删除「非阻塞观察项」1 所列 7 个残留文件。
