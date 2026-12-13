# engine-gui Windows 原生客户端第一期 — 02 页面与冒烟实施记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-12-10 |
| 形态 | 页面实施记录（本期 ask 范围=D-WN-6 四页+首启向导+菜单接通、D-WN-4 复核、D-WN-8 Vue 清理、D-WN-9 两级冒烟） |
| 输入 | 00-decisions.md（D-WN-1~11）+ 01-impl-skeleton.md（骨架交付面：PageBase/NavigationRegistry/EngineApi/隔离参数）+ 本轮 ask |
| 工程基址 | `engine/gui-winui/`（骨架之上填充业务；骨架壳件零结构性改动） |
| 门禁 | 五项全绿：dotnet build 0 错 0 警｜smoke.ps1 exit 0｜**smoke-ui.ps1 exit 0（元素级）**｜npm test 46/46｜vite build 过；另 check-res-keys 144 键成对 |

## 0. 门禁与验证（本轮实跑记录，命令逐字）

| 项 | 命令 | 结果 |
|----|------|------|
| dotnet 构建（ask 门禁） | `"C:/Program Files/dotnet/dotnet.exe" build D:/Project/ai-project-engine/engine/gui-winui -c Release` | **已成功生成。0 个警告 0 个错误** |
| 隔离冒烟（ask 门禁） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | **exit 0**；断言 3~9 全过（含本轮新增 onboarded=false 断言）：进程存活 pid/端口 47799 就绪 4ms/source=auto/effectiveRoot==engine-root 闭包根/settings.ok=true（engine-cli 1.0.4）/onboarded=false/projects 空/overview 200/隔离家目录 settings.json theme=dark/用户真实 settings.json hash 未触碰/node 64016 强杀 ≤5s 回收/壳日志负面断言零命中；闭包 213.2 MB |
| **元素级冒烟（ask：按设计手段执行）** | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（FlaUI UIA3，独立目录/端口 47797/Mutex `Global\engine-gui-winui-smoke-ui`/隔离家目录） | **exit 0**，10 项断言全过：窗口标题=「engine 工作台」（=串表值）；首启向导弹出（onboarded=false）→**三步 UIA 走通（下一步→下一步→完成）**→隔离家目录 settings.json `onboarded:true` 落盘；ListSummary=「0 个项目 · 0 活跃 · 引擎 1.0.4」；ListEmptyText=空态文案逐字命中；MenuBar 三菜单=文件/视图/帮助；页签切换设置（SettingsEngineBox/SaveEngineBtn/LangAutoBtn/ThemeDarkBtn 在档）→关于（AboutClientVer/AboutRepoLink/AboutInfoHead 在档）→切回项目列表重建 |
| gui 测试零回归 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | `# tests 46 # pass 46 # fail 0`（exit 0） |
| vite build 零回归 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui run build"` | `✓ built in 2.19s`（exit 0） |
| 双语键集 | `node engine/gui-winui/tools/check-res-keys.mjs` | `串表键集一致: 144 键成对（zh-CN = en-US，无空值）`，exit 0 |
| 后端零变更核对 | `git status --porcelain engine/gui engine/gui/src-tauri .github/workflows/desktop-client.yml` | gui 恰 4 个条目=上轮既有 4 文件 + 本轮 ask 明令的 D-WN-8 清理（App.vue/native.js 两文件的实际改动，startup.html/styles.css 保持上轮状态未触碰）；**src-tauri 与 yml 零条目**；server.js/engine/cli 零条目 |
| 全程 | 本轮未执行任何 git commit/push（纪律遵守） | — |

## 1. 产物清单（本轮新落地/重写，全部实存）

| 路径 | 内容 |
|------|------|
| `Views/ProjectListPage.xaml(.cs)` | D-WN-6.1 全量：升级横幅（FontIcon 警示+一键升级钮）+引擎不可用 InfoBar+汇总带（N 项目·M 活跃·引擎 ver｜添加项目/刷新总览）+空态（文案+页内添加钮）+卡片列表（DataTemplate：正常形态=标题/root+版本尾注/doctor+激活+栈 chips；错误形态=标题+「不可读」chip+错误消息；hover 显现移除钮） |
| `ViewModels/ProjectListViewModel.cs` | 列表数据逻辑：RefreshAsync（settings+overview→卡片/汇总/横幅/引擎不可用态）、RemoveAsync、UpgradeAllAsync（sync 静默→activate 原组合；refused 记门禁短句截 80 字）；显示投影（Visibility/Style）经 [NotifyPropertyChangedFor] |
| `Views/AddProjectPage.xaml(.cs)` | D-WN-6.3：「← 项目列表」back 链接+页题+「接入已有项目」单模式卡+表单（路径 TextBox+FolderPicker 钮+备注+提交钮+错误 InfoBar）；Enter 提交；成功回列表 |
| `Views/SettingsPage.xaml(.cs)` | D-WN-6.4 四节：引擎位置（TextBox+选择钮+保存/恢复自动探测+未保存提示+校验错误 InfoBar+当前生效/来源/版本显示）；样式风格（深/浅双钮，选中=AccentButtonStyle）；语言（跟随系统[含当前系统后缀]/中文/English 三钮）；新建项目默认位置（TextBox+保存/恢复默认+平台默认显示）。全部 PUT 逐键 |
| `Views/AboutPage.xaml(.cs)` | D-WN-6.5：品牌头（渐变 logo SVG→XAML Path/Canvas 重绘+标题+版本+tagline）+信息四行（客户端版本=程序集 1.0.4/引擎 CLI/引擎位置/运行方式，值区 IsTextSelectionEnabled）+开源五行（仓库=裸域名/发布/问题反馈=HyperlinkButton+**Launcher.LaunchUriAsync 直开**；MIT/操作手册） |
| `Views/OnboardingDialog.xaml(.cs)` | D-WN-6.6 首启向导：ContentDialog 三步（引擎位置[自动探测推荐+探测结果句/手动指定+FolderPicker]→创建位置[预填 defaultParentDirEffective]→主题[即时预览]）；完成 PUT `{onboarded,theme,engineRoot?,defaultParentDir?}`；ESC 关闭一律取消（Vue modal 无关闭口同语义）；XamlRoot 就绪等待 |
| `ViewModels/ShellViewModel.cs` | 扩：CurrentSettings 留存（向导触发条件+预填）、ApplyThemeLocal/SetThemeAsync（主题状态收敛 VM：CurrentTheme 唯一事实源，菜单/设置页/向导三入口共用）、NoteOnboarded |
| `Views/MainWindow.xaml(.cs)` | 扩：文件菜单+「添加项目」项+分隔线（D-WN-6.1 菜单入口）；刷新总览路由到 ProjectListPage.RefreshFromMenuAsync（非列表页先切回项目页签）；boot→MaybeOnboardingAsync；**sync-ctx 安装**、SafeActualTheme/UiWrite/FinalizeBootUi/ScheduleBootFinalizeRetry（§6 根因修复） |
| `Infrastructure/EngineApi.cs` | 扩：SyncAsync（POST sync）；ActivateAsync 返回 result 载荷（refused/reason 判定，server.js projectAction 形状 :184-197 实读） |
| `Infrastructure/Services.cs` | 扩：Window 引用（导航入口+选择器宿主）、PendingNotice（跨页面重建的消息接力，语言保存提示） |
| `Infrastructure/LocalizationService.cs` | **机制替换**：MRT resw→进程内 JSON 串表（EmbeddedResource）；键/取值/切换语义不变（§5） |
| `Strings/{zh-CN,en-US}/Resources.json` | 144 键双语串表（zh 逐字搬运 zh-CN.mjs+模板硬编码中文；en 逐字取 en.mjs+补译）；resw 删除 |
| `Strings/*/Resources.resw`（删除） | 迁移入 JSON（§5） |
| `tools/check-res-keys.mjs` | 键集校验随迁 JSON（键集严格相等+空值检查）；`tools/check-resw-keys.mjs` 删除 |
| `tools/smoke-ui.ps1` + `tools/smoke-ui/SmokeUi.csproj`+`Program.cs` | D-WN-9.3 元素级冒烟：FlaUI.UIA3 5.0.0（dev-only，主 csproj `Compile Remove="tools\**"`）；发布独立目录→隔离启动→UIA 断言→taskkill 收尾（§3） |
| `tools/smoke.ps1` | 扩：断言 5 增 `onboarded=false`（全新用户向导将触发的服务端口径）；日志负面断言增 `GET/PUT /api/settings 失败` |
| `EngineGuiWinUI.csproj` | `<Version>1.0.4</Version>`（关于页客户端版本；与 gui 过渡客户端同值）；`Compile Remove="tools\**"`；`EmbeddedResource Strings\**\Resources.json` |
| `README.md` | 同步：四页/向导/列表 VM/串表 JSON/smoke-ui 工具链/根因修复两则 |
| engine/gui/src/App.vue、src/native.js | D-WN-8 清理（§4） |

## 2. 逐决策落地证据

### D-WN-6 第一期页面 IA（文案逐字对齐 zh-CN.mjs，逐条）

1. **项目列表**：汇总带文本=`{count} 个项目 · {active} 活跃 · 引擎 {ver}`（PageList.CountLabel/ActiveCount/EngineLabel 组装，空引擎段省略——ListView.vue:89-99 同构）；卡片=note||root 标题、root+版本尾注副行（stale=「engine-cli X ⚠旧，建议重新激活」警示文本+gui.fmt.staleDetail tooltip，verLabel 同口径）、doctor chip（PASS 绿/WARN 琥珀/FAIL 红=verdictClass 同口径，ChipOk/Warn/Fail 样式裹 ThemeResource SystemFillColor{Success,Caution,Critical}Brush——键名经 Microsoft.UI.Xaml.Controls.pri 二进制检索实证）、激活 chip（激活: X｜仅技术栈｜未激活）、栈 chip（栈 a, b）；错误卡=标题+「不可读」chip+错误消息（ListView.vue:104-108）；hover 移除→ContentDialog 确认（gui.list.removeTitle/Msg/Btn）→DELETE→重拉；**升级横幅**=created_with 落后清单（gui.list.upgradeBanner 逐字）+「全部升级（n）」幂等重放 sync（静默失败，ListView.vue:42 同语义）→activate（原 active/stacks 组合；refused=「门禁拒绝」+reason 截 80 字）——**含入第一期**（D-WN-6 决策）；空态=PageList.Empty（IA 微调见 §7.1）。
2. **列表卡点击**：整卡不注册任何点击/Tapped 手势、无占位页（D-WN-6.2 显式留空；代码注释标注 P2 接入点）。
3. **添加已有项目**：back 链接（gui.detail.back「← 项目列表」）+页题+单模式卡（gui.add.modeManualTitle/Desc 逐字）+路径 TextBox（placeholder=D:\Path\To\MyProject 同 AddView）+FolderPicker（NativePickers.PickFolderAsync(Services.Window)，取消=null 静默）+备注（gui.wiz.notePlaceholder「工作台卡片备注」）+「添加项目」→POST /api/projects→成功回列表；空路径=本地校验提示；服务端 E-ROOT 系短句直显（gui.add AddFailed 包装）。
4. **设置页四节**：引擎位置（gui.settings.engine*/unsavedHint/verifyFailed/currentEffective/sourceLabel/sourceAuto/sourceManual/unavailable(Paren) 逐字；保存钮=changed&&非空才可用，恢复自动探测=source==manual 才可用——SettingsView.vue:126-127 同口径）；样式风格（gui.settings.style*/themeDarkDefault/themeLight 逐字；即时应用 Shell.SetThemeAsync+落库）；语言（gui.settings.lang* 逐字；auto 钮带「（当前系统：中文/英文）」后缀同 SettingsView.vue:156；PUT lang→SetLanguage 即重建页面）；默认创建位置（gui.settings.parent* 逐字；留空保存=恢复默认双钮同 Vue 语义）。
5. **关于页**：品牌头渐变 logo（AboutView.vue nav-logo SVG 的 XAML Canvas/Polyline 重绘，#3b6fd4→#7c5cd6+白形——品牌识别色豁免登记 §7.4）；信息四行 gui.about.info* 逐字（客户端版本=程序集 Version 1.0.4，csproj `<Version>` 与 gui package.json 同值）；开源五行 gui.about.open* 逐字（仓库行显示裸域名同 Vue；三外链 Click→Launcher.LaunchUriAsync 壳内直开——缺陷3 根治面，无 NavigateUri 双路径）。
6. **首启向导**：onboarded!==true 触发（boot 后 MaybeOnboardingAsync，CurrentSettings 来自启动 GET）；三步文案 gui.onboard.step*/step1Intro 组合句（含「——当前探测到：{root}（engine-cli {ver}）」）/step2Body（{n1}=当前 defaultParentDirEffective 实时联动）/step3Body 逐字；完成 PUT 四键（onboarded/theme/engineRoot?/defaultParentDir?）=OnboardingModal.vue:40-44 同构；失败留向导（服务端短句 ErrBar）；ESC/空白关闭一律 args.Cancel（向导必须完成）。
7. **明确不含**：详情页/技术栈页签/文档中心/领域视图/孵化模式/托盘——零实现零占位。

### D-WN-4 发布态引擎位置策略

骨架期已落地（engine-root/engine 双层镜像闭包），本轮改动仅两处：smoke.ps1 断言 5 增 `settings.onboarded=false`（全新用户向导将触发的服务端口径，D-WN-4.3）；元素冒烟以 UIA 端到端实证首启向导在「空家目录+发布闭包」下触发并完成（onboarded 落隔离家目录）。冒烟复核结果：source=auto、effectiveRoot==engine-root、engine-cli 1.0.4——生效链全绿。

### 菜单命令接通（D-WN-1.5+D-WN-6.1）

- 文件[添加项目｜—｜退出]、视图[刷新总览｜切到深色/浅色]、帮助[关于]——全部直调壳内方法（无桥无分发协议）。
- 刷新总览：MainWindow→`ProjectListPage.RefreshFromMenuAsync()` 直拉（非列表页先 NavigateTo 项目页签再拉）；OnboardingDialog 完成后当前页重建拉数据。
- 添加项目：文件菜单+列表页汇总带钮+空态钮，三入口同一导航。

### D-WN-8 过渡期处置（ask 本期明令执行；决策文档句面为「退役期清理」——以 ask 为准，此处登记差异）

| 文件 | 清理内容 | 保留内容 |
|------|---------|---------|
| `src/native.js` | 删 isShell 探测、bridgeCall、message 监听、dispatchCommand、onShellCommand、pickDirectory/openExternal 的 isShell 分支、setTitle 导出（整体恢复二态：isTauri/浏览器） | isTauri 分支（Tauri 回滚形态仍为发布客户端）、浏览器降级、调用方契约 `{native, path}` |
| `src/App.vue` | 删 isShell import、syncTitle 的 isShell 分支、bindShellCommands/unbindShellCommand、F5/右键门控回落 isTauri | **currentTitle() 抽取=真缺陷修复永久保留**（上轮 syncTitle 局部变量遮蔽 t() 函数的修复，D-WN-8 表格明令不得回退）；Tauri setTitle 原路径 |
| `src/styles.css`、`public/startup.html` | 不动（上轮 Segoe 字体栈+chrome 区 user-select=永久保留项，本轮零触碰） | 同左 |

清理后 Vue 界面浏览器模式行为=上轮之前形态（无壳分支死代码）；npm test 46/46+vite build 实证零回归。**与 D-WN-8.3「本期冻结不动 gui/」句面的差异如实登记**：ask 明令本期清理，清理范围严格限于桥接面，永久保留项逐一核对未动。

## 3. smoke-ui.ps1（FlaUI 元素级冒烟，D-WN-9.3）实施说明

- **契约**：与 smoke.ps1 同隔离纪律（独立目录发布守卫拒 bin/obj、独立端口缺省 47797、Mutex `Global\engine-gui-winui-smoke-ui`、隔离 USERPROFILE/HOME/TEMP），驱动 FlaUI.UIA3 5.0.0 控制台工程（`tools/smoke-ui/SmokeUi.csproj`，主 csproj `Compile Remove="tools\**"` 排除出应用编译面；FlaUI 不进发布闭包）。
- **断言面**（期望值全部运行时从 `Strings/*/Resources.json` 解析，驱动零硬编码文案）：A 窗口标题=Shell.WindowTitle；B 全新用户向导弹出+三步走通（按钮名=resw）+隔离家目录 settings.json `onboarded:true`；C 列表汇总带/空态文案=resw；D MenuBar 三菜单名=resw；E 页签切换设置（SettingsEngineBox 等 4 AutomationId）/关于（AboutClientVer 等 3）/切回项目重建；F taskkill 强杀收尾。失败路径打印元素树 dump（逐元素 try 包裹）。
- **搜索域**：向导断言在「本进程全部顶层窗口」域搜索（desktop 按 ByProcessId 过滤 children）——ContentDialog 宿主独立 popup HWND 不在主窗口子树内；不做 desktop 全域走查（会扫到同机其它应用窗口，慢且可能命中受保护窗口）。
- **运行实录**（本轮终轮，exit 0）：见 §0 门禁表第二行；10 项断言逐条 [ok]。
- **覆盖边界**（D-WN-9.3 如实）：视觉项（Mica 观感/明暗切换观感/字体渲染）与对话框交互细节不入 UIA 断言，归真机清单（D-WN-9.4）。

## 4. D-WN-8 清理 diff 摘要（engine/gui 仅两文件实际改动）

- `src/native.js`：85 行三态桥→24 行二态桥（-61 行）；`pickDirectory`/`openExternal` 保持 Tauri+浏览器双分支语义不变。
- `src/App.vue`：import 回二态；syncTitle 回 Tauri 直调（保 currentTitle()）；onMounted 门控回 isTauri；删 bindShellCommands 块与 unbind。
- `git diff` 复核：startup.html/styles.css 无新 diff（保持上轮状态）；测试/build 全绿。

## 5. 串表机制替换：MRT resw → 进程内 JSON（实施期最重要的机制勘误，证据链完整）

**发现路径**：元素级冒烟首轮窗口标题=键名回退（"Shell.WindowTitle"）→ 检查发布 `EngineGuiWinUI.pri`（二进制 ASCII/UTF-16 双形态检索）→ 键全缺 → `makepri dump` 应用 pri：只有框架资源与应用 XBF，无任何 resw 键 → 定位 PRI 索引环节。

**根因实证（四份 makepri 逐一复现）**：最小 resw（教科书形态单键）+最小 priconfig（RESW indexer）经 buildtools 10.0.26100.3916/.4654/.7705 与 Windows Kits 10.0.26100.0 四份 makepri 全部产出 `Named Resources: 0`；同 harness 换 RESFILES indexer 正常产出 1 项——**RESW/RESJSON indexer（mrmsupport.dll 承载）在本机静默失效**（环境级工具链缺陷，非工程配置问题；骨架期 resw 从未真正生效，全部界面文案实为键名回退——骨架期只有文件级键集校验无运行时断言，故未暴露）。

**替换方案**（语义等价，机制降依赖）：`Strings/{zh-CN,en-US}/Resources.json`（144 键，内容自 resw 逐字迁移+XML 实体反转义）→ csproj `EmbeddedResource` → LocalizationService 静态构造器读 `GetManifestResourceStream`（资源名 `EngineGuiWinUI.Strings.zh_CN.Resources.json`——目录段连字符转下划线，本机 GetManifestResourceNames 实证）→ `GetString/GetStringIn/SetLanguage/Normalize` API 与键集校验纪律全保留。语义收益不变：显式语言切换（本就绕开 #1687）、auto 归一、缺键回退键名。**设计句面差异如实登记**：D-WN-5.2 的「MRT Core 显式 ResourceContext」口径废弃（机制不可用），键集校验/成对/逐字搬运三纪律原样保留。

## 6. 根因修复两则（元素级冒烟抓获——正是 D-WN-9 设计的回归力）

1. **UI 线程缺 SynchronizationContext（本轮最重要发现）**：症状=boot 完成后一切元素读写抛空消息 COMException（get_ActualTheme/set_RequestedTheme/set_Text/Window.set_Title 全命中），诊断日志（异常类型+栈首帧增补）抓到真身 **`RPC_E_WRONG_THREAD`「应用程序调用一个已为另一线程整理的接口」**——自定义入口（DISABLE_XAML_GENERATED_MAIN）下 UI 线程无 SynchronizationContext，`_ = BootAsync()` 的 await 续体落线程池，之后所有元素访问跨线程。**修复**：MainWindow 构造器显式 `SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()))`（WinUI3 官方形态；实测「已安装 DispatcherQueueSynchronizationContext」入日志）。修复后整链归位：GET settings 成功、汇总带带引擎版本、向导弹出、全部断言可过。骨架期从未暴露=骨架期无 UI 断言面（本条即 D-WN-9「上轮自验桩形状掩盖契约断裂」教训的直接复现与闭环）。
2. **boot 收尾顺序缺口**：向导触发早于窗口首帧 → `RootGrid.XamlRoot=null` → ContentDialog.ShowAsync ArgumentException（fire-and-forget 任务链异常不可观测——已加显式 catch 落日志）。**修复**：MaybeOnboardingAsync 等待 `XamlRoot` 就绪（≤15s 轮询）后再弹。连带硬化（真实防御，健康会话零触发）：boot 收尾三步（收遮罩/装配/导航/向导）抽 `FinalizeBootUi`+DispatcherTimer 每秒重试 ≤15 次；元素写统一 `UiWrite`（逐写 try/catch+按调用点节流日志，不熔断——树瞬断可自愈）；元素读统一 `SafeActualTheme`（降级 dark）。

## 7. IA/文案微调登记（D-WN-6 决策允许的登记项，全部逐条）

1. **PageList.Empty**：由「点右下角的 + 号」→「点「添加项目」按钮」（第一期无 FAB，入口=页内按钮+文件菜单——D-WN-6.1 预授权微调）；en 侧同步改写。
2. **添加页页头描述段**（AddView「把已有的引擎项目仓接入工作台，或从一个想法直接孵化新仓。」）未搬：句中「从想法孵化」为双模式带文案，第一期单模式不渲染该句——单模式卡自带 gui.add.modeManualDesc；「从想法新建」模式卡按决策 P5 并入时恢复。
3. **添加成功 toast**（AddView「已添加」）：不随迁——添加成功即导航回列表（页面即刻重建），瞬时提示无渲染窗；服务端失败短句照直显。
4. **品牌渐变 hex（#3b6fd4/#7c5cd6/白形）**：D-WN-7「零硬编码色」的品牌识别色豁免（D-WN-6.5 明令 SVG→XAML 重绘保留品牌色；非界面色板）。
5. **选中态卡片样式**（SettingsView theme-card/lang-card）：以系统 AccentButtonStyle/DefaultButtonStyle 切换表达选中（不重模板控件——D-WN-7.5 纪律）；双卡/三卡布局以横向 Button 组呈现。
6. **kv 行值区字体**：Vue `.mono`（等宽）未随迁——D-WN-7.1「零自定义 FontFamily」纪律优先，值区保留 Segoe 主题字体+IsTextSelectionEnabled（D-WN-7.4 落实）。
7. **设置/列表的保存反馈 toast**：InfoBar（成功 4s 自动收/错误手动关）承载；语言切换的「已保存语言偏好」经 Services.PendingNotice 接力到重建后的页面显示一次。
8. **菜单「添加项目」**：文件菜单首项（D-WN-1.5 菜单表未含此键，D-WN-6.1「+ 号入口=页内按钮+菜单」明令补入；resw 键 Shell.MenuAdd）。

## 8. 留给后续期

1. **真机清单复核**（D-WN-9.4，本会话已尽最大程度前置自动化）：Mica 整窗观感/明暗切换观感/字体渲染主观项；FolderPicker 真机选目录；向导真机操作手感；三缺陷真机复核（发布闭包双击首启/强杀无残留/文件选择与外链）。元素级断言已由 smoke-ui 自动化（含向导三步），真机只剩观感与手感。
2. P2 详情页：列表卡点击接入（NavigationRegistry 注册+恢复 Tapped——D-WN-6.2 留空点）。
3. 语言切换 x:Uid 面：全代码侧取串（无 x:Uid 面），页面重建粒度已验证充分；整应用重载优化仍列回访。
4. 发布流水线（D-WN-10）：维持 WARN 挂 P6。

## 9. 风险回访（承 D-WN-11，本轮变化）

- ~~Job 结构体真机复核~~：smoke 断言 6 持续绿（本轮复跑）。
- ~~MRT Core unpackaged 语言切换~~：机制替换为 JSON 串表后该风险整体消失；新风险（EmbeddedResource 命名规则——目录段连字符转下划线）已实证并在代码注释登记。
- UI 线程 sync-ctx：自定义入口形态下的结构性坑已修并有根因档（§6.1）；后续期新增异步 UI 链路自动受益（上下文全局安装）。
- 会话瞬断防御（UiWrite/SafeActualTheme/FinalizeBootUi 重试）：健康会话零触发；锁屏/断连期壳保持服务宿主能力（进程/端口/API 全保）。

## 10. 交付后真机复核：缺陷、修复与冒烟补强（主会话，2026-12-10）

工作流 Gate 2 判 PASS、四项门禁全绿之后，主会话在用户真实数据上启动发布产物复核，发现**项目列表一片空白**（接口返回 8 个项目，界面汇总带为空、无卡片、无任何错误提示）。Gate 2 与两级冒烟均未拦住，原因与修复如下。

### 10.1 根因（三处叠加）

| # | 位置 | 问题 | 修复 |
|---|------|------|------|
| 1 | `Infrastructure/EngineApi.cs` `DoctorSummary` | `Summary` 建模为 `string?`，而 `GET /api/overview` 的 `doctor.summary` 是计数对象 `{pass,warn,fail}`（server.js :351）——**只要有一个项目**，`Deserialize` 即抛 `JsonException` | 改为 `DoctorCounts? Summary`（`record DoctorCounts(int Pass, int Warn, int Fail)`） |
| 2 | `ProjectListViewModel.RefreshAsync` | `catch (Exception)` 只把异常消息赋给横幅文本、不记日志——失败无任何痕迹 | 原始异常写 `ServerHost.Log`；界面改显示人话 `PageList.LoadFailed`（双语新键，串表 144→145） |
| 3 | 同文件 `EngineDownText` | 缺 `[NotifyPropertyChangedFor(nameof(EngineDownOpen))]`，`InfoBar.IsOpen` 的绑定源永不通知——出错时横幅也不亮 | 补通知 |

连带加固：`EngineApi` 的 `HttpClient` 改 `HttpClientHandler { UseProxy = false }`（本机回环不走系统/环境变量代理）；`Deserialize<T>` 把 `JsonException` 转成带类型名的 `EngineApiException` 并记日志（不让英文堆栈消息直达界面）。

### 10.2 为什么没被测到

隔离冒烟是全新用户，**恒为 0 个项目**——项目行的解析代码从未执行；界面冒烟对汇总带只断言「元素在档」（`smoke-ui/Program.cs` 原 :128），不看文本内容。这与本项目此前的同类教训同源：自编夹具与实现互相印证，真实数据形态没人验证。

### 10.3 冒烟补强与反向验证

- `smoke-ui` 新增 F 段：注册一个临时项目（指向发布闭包自带的 `engine-root`，随发布包恒在、不依赖源码仓）→ 触发刷新 → 断言汇总带文本（`PageList.CountLabel` 的 zh/en 值）与卡片标题、doctor 标签必须上屏。
- **反向验证**：把 `DoctorSummary.Summary` 临时改回 `string?` 后重跑，新断言三项全 FAIL、退出码 1；而旧的「汇总带元素在档」仍显示通过。恢复后退出码 0。新断言确能抓住该缺陷。
- 修复后真实数据验证：启动即显示「8 个项目 · 7 活跃 · 引擎 1.0.4」（UIA 读取 `ListSummary` + 截图）。

### 10.4 同次复核的其它修复与观察

- **应用图标**：csproj 未设 `ApplicationIcon`，标题栏左上角是系统默认白方块。补 `Assets/engine-gui.ico`（品牌图标副本，源 `gui/src-tauri/icons/icon.ico`）与 `<ApplicationIcon>` 后，资源管理器图标已对但**标题栏仍是 WinUI 默认窗口图标**——窗口类不自动取 exe 图标，新增 `Infrastructure/WindowIcon.cs` 显式 `WM_SETICON`，真机截图确认品牌图标上屏。
- 清理 `engine/gui-winui/` 根部 7 个 makepri 调查残留（Gate 2 非阻塞观察 1）。
- ~~未处理、留用户判断：列表内容限宽 860 居中（`ProjectListPage.xaml` :13），宽屏下两侧留白较多。~~（2026-12-11 用户定为铺满，且查出它正是「主页偏右」的一半根因——见 §11.2）
- 复核时看到的真实状态（非客户端缺陷）：Deck Loop 当前 doctor FAIL（13 过 1 败），另有 6 个项目的挂载清单仍由 engine-cli 1.0.3 写入。

### 10.5 修复后门禁（主会话实跑）

dotnet build 0 警告 0 错误 ｜ smoke.ps1 exit 0（14 项）｜ smoke-ui.ps1 exit 0（14 项，含新增 3 项）｜ npm test 46/46 ｜ vite build 通过 ｜ 串表 145 键成对。

## 11. 第一期真机整改（主会话，2026-12-11）：主页偏右、菜单冗余、向导三处缺陷

第一期交付后用户真机试用，逐条反馈并当场定案。本节记根因、修法与冒烟补强；门禁命令同 §0。

### 11.1 用户反馈与处置

| 反馈 | 处置 |
|------|------|
| 「主页 WinUI 版整体偏右，以往客户端那个主页很好看」 | 按旧版（Vue/Tauri）主页观感重做：内容铺满、卡片自适应等宽网格（§11.2） |
| 「为啥有 6 个菜单（3+3？）」 | 顶部「文件/视图/帮助」菜单栏与「项目/设置/关于」页签冗余——菜单栏移除，入口归并为：主题切换钮 + 引擎信息钮（导航条右端）、右下角悬浮加号；退出走窗口关闭 |
| 「样式风格这里按钮没出来」 | 主题钮此前只切 Style、从未赋内容——改为带色样与文字的选项卡（`ChoiceCardButtonStyle`） |
| 「没有右下角 + 号」→ 加上 | 悬浮加号（`AddFab`，仅列表页显示），点进添加页 |
| 「内容区限宽 860 居中」→ 铺满 | §10.4 的遗留项就此了结 |
| 折中壳设计目录 `engine/design/engine-gui-winui-shell/` → 不保留 | 已删除，INDEX 与本目录设计文档的引用同步 |

### 11.2 根因与修法

- **主页偏右**（隔离实例量测六组数据吻合）：页面根 `ScrollViewer` 用默认的「可横向滚动」模式，内容列又限宽 `MaxWidth=860`——WinUI 按内容**自然宽度**（不换行、不限宽）给限宽子项定位，却按 860 渲染，面板左缘 = (视口宽 − 自然宽) / 2；内容越窄整列越往右偏（8 个项目约 180 逻辑像素，设置页文字长只偏约 70）。
  **布局规则（后续各期页面一律遵守）：页面根 `ScrollViewer` 必须 `HorizontalScrollMode="Disabled" HorizontalScrollBarVisibility="Disabled"`；全宽区块不再限宽，窄表单用列定义 `Width="*" MaxWidth="760"` 限宽**（Grid 左对齐时星号列会收缩）。
- **卡片网格**：WinAppSDK 1.8 的 `ItemsRepeater` 没有 `FlowLayout`（XAML 编译器报 Unknown type）；`UniformGridLayout` 做不到「撑满 + 末行靠左」（`ItemsJustification` 无 Fill，其余取值把末行分散/居中，真机截图 8 个项目 3 列时末行两张卡被摆到两侧）→ 自写 `Views/AdaptiveGridLayout.cs`（CSS `repeat(auto-fill, minmax(420px,1fr))` 的对应物）与 `Views/WrapLayout.cs`（芯片行换行）。
- **导航条右端工具区**：`NavigationView.Top` 的 `PaneCustomContent` 紧贴页签、推不到最右端 → 做成 RootGrid 上的覆盖层（`NavTools`）。
- **已关闭的 InfoBar** 高度为零，但放在 `StackPanel` 里仍被 `Spacing` 计入缝隙 → `PageBase.WireInfoBar/OpenInfoBar/CloseInfoBar`（关闭即 Collapsed）。
- **`ControlContentThemeFontHeight` 在 WinAppSDK 1.8 不是 ThemeResource**（运行期崩溃 `Cannot find a Resource`）→ `FontSize` 写死；其余主题资源键用 `prikeys.mjs`（UTF-16LE 搜 publish 目录 `*.pri/*.dll`，ASCII grep 对 pri 无效）逐一核对实存。

### 11.3 首启向导三处缺陷（用户两次真机反馈）

| # | 现象 | 根因 | 修复 |
|---|------|------|------|
| 1 | 第 2、3 步「下一步」在左、「上一步」在右 | `ContentDialog` 内置按钮固定「主按钮在左、次按钮在右」，而「下一步」被设为主按钮 | 去掉内置按钮，内容区自绘页脚（左 `PrevBtn`、右 `NextBtn`，与 `OnboardingModal.vue` `.modal-foot` 同序）；回车=下一步自己接 |
| 2 | 第 2 步「现在先用默认（）」括号为空 | 说明句在 `ApplyStrings()` 里就拼好，那时输入框还没预填；`TextChanged` 也在赋值之后才挂 | 预填后再 `UpdateStep2Text()`，并随输入实时更新 |
| 3 | **点「完成」没反应**（设置已落库，向导留在第 3 步） | `OnClosing` 为拦 ESC 把所有 `Result=None` 的关闭一律取消，而 `ContentDialog.Hide()` 同样触发 `Closing`——把自己的 `Hide()` 也拦掉了。首期两个构建都有 | 保存成功后置 `_completed` 标志，`OnClosing` 据此放行 |

### 11.4 为什么没被测到、怎么补的

- 向导缺陷 3 从首期起就在：冒烟只断言 `settings.json onboarded=true`，没查对话框是否消失。**UIA `Invoke` 能隔着没关的对话框点到底下的页面**——后面所有页面断言照常通过，掩盖了「对话框没关」。与 §10.2 同源：断言查的是自己关心的那一个值，没查界面真的到位。
- `smoke-ui` C 段补四条：第 1 步无「上一步」；第 2、3 步「上一步」左缘 < 「下一步/完成」左缘；第 2 步说明句 = 串表 `Onboard.Step2Body` 代入输入框的值；**点「完成」后向导元素（标题/上一步/完成钮）必须从本进程窗口里消失**。按钮按「名称」找而不是按 AutomationId，旧构建也能被同一条断言判到。
- **反向验证**：只改了次序的中间构建恰好 1 项 FAIL（对话框仍在）；标准目录旧构建 5 项 FAIL（次序×2、占位符、末行未靠左、对话框仍在）；修复后 32 项全过。
- **真实输入复验**（UIA 之外单独一轮）：真实鼠标点击 + 真实键盘输入走完向导——输入框真打字说明句实时跟随、回车进第 3 步、第 3 步 ESC 关不掉、点「完成」对话框消失、之后真实点击悬浮加号能进添加页。

### 11.5 门禁（主会话实跑）

dotnet build 0 警告 0 错误 ｜ smoke.ps1 exit 0（14 项）｜ smoke-ui.ps1 exit 0（32 项）｜ gui `npm test` 46/46 ｜ `vite build` 通过 ｜ 串表 142 键成对（删菜单 7 键、增 4 键、改名 2 键）。已发布到标准目录，并以隔离 HOME 对同一产物复核 32 项全过。

### 11.6 事故记录

排查端口占用时执行了 `taskkill /F /IM node.exe`（本意只结束自己的临时服务），误杀用户正在运行的 47730 后端与其它会话的全部 node 进程。当即用发布闭包同一份 `server.js` 在 47730 起代管服务恢复用户环境，发布新版前按 PID 收掉。**此后一律只按 PID 结束自己启动的进程。**
