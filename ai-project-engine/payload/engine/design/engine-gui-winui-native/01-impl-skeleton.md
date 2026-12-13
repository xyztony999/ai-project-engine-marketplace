# engine-gui Windows 原生客户端第一期 — 01 骨架实施记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-12-10 |
| 形态 | 骨架实施记录（本期 ask 范围=D-WN-1/2/3/5/7 + 导航注册与页面基类 + 后端客户端封装；业务页面 D-WN-6 留下一实施者） |
| 输入 | 00-decisions.md（D-WN-1~11，含 gate1-report.md WARN 修订）+ 本轮 ask |
| 工程基址 | `engine/gui-winui/`（原目录原地改造，WebView2 承载形态全量移除） |
| 门禁 | 三重全绿：`dotnet build -c Release` 0 错误 0 警告｜gui `npm test` 46/46｜vite build 过；另 resw 键集校验过、smoke.ps1 exit 0 |

## 0. 门禁与验证（本轮实跑记录）

| 项 | 命令 | 结果 |
|----|------|------|
| dotnet 构建（ask 门禁） | `"C:/Program Files/dotnet/dotnet.exe" build D:/Project/ai-project-engine/engine/gui-winui -c Release` | **0 错误 0 警告**（"已成功生成。0 个警告 0 个错误"） |
| gui 测试零回归 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | `# pass 46 # fail 0`（exit 0） |
| vite build 零回归 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui run build"` | `✓ built in 1.67s` |
| resw 键集 | `node engine/gui-winui/tools/check-resw-keys.mjs` | `resw 键集一致: 17 键成对（zh-CN = en-US）`，exit 0 |
| 隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine\gui-winui\tools\smoke.ps1` | **exit 0**，断言 3~9 全过（详见 §5） |
| 后端零变更核对 | `git status --porcelain engine/gui engine/gui/src-tauri .github/workflows/desktop-client.yml` | gui 仅 4 个**上轮既有**未提交文件（App.vue/native.js/styles.css/startup.html，与会话开始快照逐字一致，本轮零触碰）；src-tauri 与 yml **零条目** |
| 未运行（如实） | 真机观感（Mica/明暗/字体/滚动主观项）、FlaUI 元素冒烟（smoke-ui.ps1，四页空容器期无元素可断言）、语言切换真机操作 | 归业务轮与用户真机清单（D-WN-9.3/9.4） |

## 1. 产物清单（本轮新落地，全部实存）

| 路径 | 内容 |
|------|------|
| `engine/gui-winui/EngineGuiWinUI.csproj` | 改造：社区 MVVM 包 + D-WN-4 引擎闭包 publish（§4） |
| `engine/gui-winui/Program.cs` | 启动参数解析前置（LaunchOptions→ServerHost/SingleInstance Configure） |
| `engine/gui-winui/Infrastructure/LaunchOptions.cs` | 新：`--port`/`--mutex-name` 参数化（D-WN-3.4） |
| `engine/gui-winui/Infrastructure/ServerHost.cs` | 重写：端口参数化 + server.js 定位 engine-root + 传 Process 给 JobObject |
| `engine/gui-winui/Infrastructure/JobObject.cs` | 新：144B 结构体修正版 + Child.Handle 绑定 + Win32 错误码日志（缺陷2 根治） |
| `engine/gui-winui/Infrastructure/SingleInstance.cs` | 重写：Mutex 名参数化 + zh/en 双语言窗口标题候选 |
| `engine/gui-winui/Infrastructure/EngineApi.cs` | 新：HTTP 客户端（D-WN-3.1）+ DTO + 统一错误口径 |
| `engine/gui-winui/Infrastructure/LocalizationService.cs` | 新：MRT Core 显式 ResourceContext（D-WN-5.2） |
| `engine/gui-winui/Infrastructure/NativePickers.cs` | 新：FolderPicker+InitializeWithWindow（无桥直调） |
| `engine/gui-winui/Infrastructure/Services.cs` | 新：ShellViewModel/EngineApi 取用点 |
| `engine/gui-winui/ViewModels/ShellViewModel.cs` | 新：启动状态机 + 菜单命令 + 主题/语言（CommunityToolkit.Mvvm 8.4.2 partial 属性） |
| `engine/gui-winui/Views/MainWindow.xaml(.cs)` | 重写：MenuBar + NavigationView Top + Frame + 启动遮罩 + Mica 降级链 + 标题栏配色 |
| `engine/gui-winui/Views/PageBase.cs` | 新：可复用页面基类（ask 交付面） |
| `engine/gui-winui/Views/NavigationRegistry.cs` | 新：导航注册单一事实源（ask 交付面） |
| `engine/gui-winui/Views/{ProjectList,AddProject,Settings,About}Page.xaml(.cs)` | 新：四页空容器（D-WN-6 留业务轮） |
| `engine/gui-winui/App.xaml(.cs)` | 注释重写 + 未处理异常日志（XamlControlsResources 单字典保留） |
| `engine/gui-winui/Strings/zh-CN/Resources.resw` + `en-US/Resources.resw` | 新：双语骨架 17 键成对（D-WN-5.1） |
| `engine/gui-winui/tools/check-resw-keys.mjs` | 新：键集严格相等校验（D-WN-5.1） |
| `engine/gui-winui/tools/smoke.ps1` | 新：发布态隔离冒烟契约（D-WN-9；本轮实施并跑绿） |
| `engine/gui-winui/README.md` | 重写：新形态/新结构/新布局/新参数（D-WN-11 待办 6 同步） |
| 删除 | 根级 `ServerHost.cs`、`SingleInstance.cs`（迁 Infrastructure/ 重写） |

## 2. 逐决策落地证据

### D-WN-1 工程形态：原地改造 + WebView2 面移除 + 分层 + MVVM + 导航模型

- 分层结构逐文件落地：§1 清单中 Infrastructure/ViewModels/Views/Strings/tools 全在档（`engine/gui-winui/` 目录树，`ls` 实证）。
- WebView2 面移除：全仓 `grep -rn "WebView2\|CoreWebView2" engine/gui-winui --include=*.cs --include=*.xaml` → **0 命中**（本轮实跑）；NuGet 仍单包 WindowsAppSDK（WebView2 投影 dll 传递落入发布目录不做剥离，D-WN-1.2 原样保留——publish 目录含 Microsoft.Web.WebView2.*.dll，冒烟发布实证）。
- CommunityToolkit.Mvvm 8.4.2 落 csproj（:36-38）：ShellViewModel 用 `[ObservableProperty]` partial 属性 + `[RelayCommand]`。
  - **实施发现（有档）**：8.4.0 下 partial 属性报 CS9248（分析器变体不生成分部属性实现，roslyn4.0/4.3 变体问题），升 8.4.2 后 0 警告——下一位实施者的 VM 照 8.4.2 书写即可。
- MenuBar（文件[退出]/视图[刷新总览·切主题]/帮助[关于]）+ NavigationView `PaneDisplayMode="Top"`（IsBackButtonVisible/IsPaneToggleButtonVisible/IsSettingsVisible 三关）+ 内容区 Frame：`Views/MainWindow.xaml:17-52`；菜单命令直调 ShellViewModel（`MainWindow.xaml.cs` WireShellCommands），无桥无分发协议。

### D-WN-2 窗口外观：标准标题栏 + MenuBar 带 + Mica 降级链 + 明暗跟随

- 标准系统标题栏（非 extendContentIntoTitleBar）+ 明暗前景配色 + 背景留 null：`MainWindow.xaml.cs` `ApplyTitleBarThemeColors()`（上轮 :65-73 语义平移，含 ActualThemeChanged 联动）。
- Mica 降级链 22621/22000/纯色：`ApplyBackdrop()`（上轮真机验证分支原样平移；全原生后 Mica 整窗可见）。
- 明暗跟随：App 不设 RequestedTheme；外壳 `RootGrid.RequestedTheme` 即时切换（`ApplyTheme()`）+ `PUT /api/settings {theme}` 落库（`ShellViewModel.PersistThemeAsync()`，双客户端同键事实源）；菜单切主题标签动态取 gui.app.toDark/toLight 逐字键。
- WinAppSDK 1.7+ TitleBar 控件维持"第一期不引入"（决策不变）。

### D-WN-3 后端对接与生命周期（含强杀回收根治）+ 冒烟隔离

- HTTP 直调：`Infrastructure/EngineApi.cs`——六个第一期端点（settings GET/PUT、projects GET/POST/DELETE、overview、activate）+ 统一错误口径（非 2xx 或 `{ok:false}` → `EngineApiException` 携服务端中文短句）；骨架期 BootAsync 消费 GetSettingsAsync 应用语言/主题。
- ServerHost 参数化：`--port` 缺省 47730（`LaunchOptions.cs` + `ServerHost.Configure()`）；探活→复用｜spawn `node <exeDir>/engine-root/engine/gui/server.js --port <p>`→150ms 轮询 ≤20s 语义原样；**server.js 零变更**（其 `--port` 既有，git 核对零触碰）。
- **强杀回收根治（缺陷2，gate1 WARN 修订已并入）**：`Infrastructure/JobObject.cs` 结构体=Basic（含 LimitFlags）在前 + IoCounters 第二 + 四 SIZE_T，**无 UELimitFlags 成员**（修订句面；IDL/官方成员表一致）→ x64 自然对齐 marshal **144 字节**；绑定用 `Process.Handle`（全权限句柄）；失败路径记 `Marshal.GetLastWin32Error` 进日志（`LogWin32`）；job 句柄刻意不关。
  - **冒烟实证**：壳日志无任何"绑定失败/失败 (Win32"行（144B 布局被内核接受）；`taskkill /F` 壳 PID 后 node 子进程（79104）**≤5s 内退出**——KILL_ON_JOB_CLOSE 兜底端到端生效（smoke.ps1 断言 6，exit 0）。CREATE_SUSPENDED 兜底路径按决策维持"记录不实施"（本轮已无需要）。
- 冒烟隔离三参数：`--port`/`--mutex-name`（壳侧）+ 隔离 USERPROFILE/HOME/TEMP（smoke.ps1 环境注入，子进程继承 → server.js/registry.js `os.homedir()` 落隔离家目录）；Mutex 缺省 `Global\engine-gui-winui-smoke`、端口缺省 47799 与用户实例（47730/`Global\engine-gui-winui`）正交。隔离断言实证：settings.json 落隔离 home 且 theme=dark；**用户真实 settings.json hash 前后一致**（未触碰）。
- 单实例：`SingleInstance.Configure(mutexName)`；二启聚焦按窗口标题匹配——标题随语言可变，候选=zh-CN/en-US 双值（`GetStringIn`），精确命中优先、枚举含标题回退（历轮语义）。

### D-WN-5 双语骨架

- resw 成对：`Strings/zh-CN/Resources.resw`（17 键）+ `Strings/en-US/Resources.resw`（17 键），键按前缀命名（Shell.*/PageAdd.*）；zh 值逐字搬运 zh-CN.mjs 现键（映射表见 resw 头注：WindowTitle←gui.app.title、NavProjects←gui.app.navProjects、MenuRefresh←gui.app.refreshAll、ToDark/ToLight←gui.app.toDark/toLight 等）；壳自用文案（boot/按钮）沿用上轮壳内字面 + 英译；en 侧 gui 键逐字取 en.mjs。
- 键集校验：`tools/check-resw-keys.mjs`（含重复键检查），本轮实跑 `17 键成对` exit 0；每期随跑。
- 切换机制：**落地口径修正（与设计句面有 API 级差异，如实记录）**——设计句写 `resourceContext.Languages = new[]{...}`，该属性属 UWP 形 ResourceContext；MRT Core 的 ResourceContext **无 Languages 成员**（WindowsAppSDK foundation 1.8.260505001 IDL 实读：仅 `QualifierValues`）。官方 unpackaged 取指定语言形态=CreateResourceContext() 后设 **`QualifierValues[KnownResourceQualifierName.Language]`** 再 `GetValue(key, context)`（MS Learn mrtcore/localize-strings + #1687 官方 workaround 同形，本轮 WebSearch 核对）。语义等价：显式上下文锁语言，仍绕开 #1687。实现：`LocalizationService.cs` `CreateContext()`。
- 语言三值=服务端 settings.lang（auto|zh-CN|en，server.js engine.js:37 同键）；auto=系统显示语言归一 zh*→zh-CN、其余→en-US（对齐 cli i18n normalizeLang 语义，`Normalize()`）；BootAsync 后 GET settings 应用语言（`SetLanguage`）→ LanguageChanged → 外壳重装配 chrome 文案 + Frame 重新 Navigate 当前页（页面重建粒度）。
- PRI 链路：resw 经 MSBuild PRIResource 自动并入（publish 目录 EngineGuiWinUI.pri 实证在产）。

### D-WN-7 观感规范

- 字体：全工程零自定义 FontFamily（`grep -n "FontFamily" Views/*.xaml` → 仅默认模板引用），主题缺省=Segoe UI Variable 栈；字阶用官方 TextBlockStyle（启动遮罩 BodyTextBlockStyle、AddProjectPage 页题 TitleTextBlockStyle）。
- 画刷：页面 XAML 零硬编码色（全 {ThemeResource} 系统控件默认模板，无自定义画刷无 ThemeDictionaries 需求——骨架期卡片层未落，业务轮按 CardBackgroundFillColorDefaultBrush/CardStrokeColorDefaultBrush 引用）；AppWindow.TitleBar 前景色为 WinRT Color（AppWindow API 不收画刷，沿用上轮已验证形态，非 XAML 画刷面）。
- 滚动：四页容器原生 ScrollViewer（`ProjectListPage.xaml` 等）。
- 文字选择：骨架期正文区未落（业务轮路径值区 IsTextSelectionEnabled=true——页面容器注释已注记）。

### D-WN-8 过渡期处置（核对项）

- `git status --porcelain engine/gui engine/gui/src-tauri .github/workflows/desktop-client.yml`：gui 4 个改动文件=上轮既有未提交态（会话开始快照同名单），**本轮零触碰**；src-tauri/yml 零条目。gui 门禁 46/46 + vite build 过（本轮实跑）。

### D-WN-9 冒烟契约（骨架期可断言部分已交付并跑绿）

- `tools/smoke.ps1` 按契约九项实现（独立目录发布守卫拒绝 bin/obj、隔离环境启动、存活/端口/全新用户路径/强杀回收/隔离/日志负面断言、-Keep 收尾）；本轮三次迭代实跑，最终 **exit 0**（§5 全记录）。
- `smoke-ui.ps1`（FlaUI）**未实施**——四页空容器无业务元素可断言，属业务轮交付（如实留待）。

## 3. ask 交付面（页面骨架的复用接口）

- **页面基类**：`Views/PageBase.cs`——`S(key)`（resw 取串）/`ApplyStrings()` 虚方法（导航进入自动装配）/`Api`（EngineApi）/`Shell`（ShellViewModel）。业务轮：继承 PageBase + XAML 根元素 `<views:PageBase>`（四页容器已是此形态）。
- **导航注册**：`Views/NavigationRegistry.cs` 单一事实源——加页=一条 `new NavItem(tag, titleKey, pageType, isTab)`；页签自动生成（MainWindow BuildNavItems）；非页签页（如添加项目）`IsTab=false` 由列表页 `Frame.Navigate` 进入；第五期「技术栈」页签零结构并入。P2 详情页接入即在此注册 + 恢复列表卡点击。
- **后端客户端封装**：`Infrastructure/EngineApi.cs`——第一期六端点全类型化（DTO camelCase 对齐 server.js 输出；错误统一抛 `EngineApiException` 直显服务端短句）；文件/目录选择 `NativePickers.PickFolderAsync(window)`；外链 `Windows.System.Launcher.LaunchUriAsync` 壳内直调（About 页业务轮用）。

## 4. 实施期修正（与设计文档句面的差异，全部如实登记）

1. **D-WN-4 布局修正（本轮最重要发现，冒烟断言 5 抓获）**：设计生效链句「publish 下 selfRoot()=resolve(gui/lib,'../../..')=<exeDir>」**算术不成立**——`engine/gui/lib` 在仓库是引擎根下三级（root/engine/gui/lib），发布平铺 `<exeDir>/gui/lib` 只有两级，三级上溯=exeDir 的**父目录**，engine-manifest.json 永不命中（首轮冒烟实证：source=auto 但 effectiveRoot 空、overview 503）。修正=闭包包一层 `engine-root/`（充当引擎根）+ 内层 `engine/`（模块目录）忠实镜像仓库结构：
   ```
   <exeDir>/engine-root/
     engine-manifest.json
     engine/{cli/{package.json,lib/**}, gui/{server.js,lib/**}, doc-center/**}
     profiles/**
   ```
   三级上溯=engine-root ✓、gui→cli 相对 require（`../../cli/lib/i18n`）与仓库同构 ✓、DC_DIR（gui/lib 二级上溯+doc-center=engine/doc-center）✓、core engineSelfRoot()（engine/cli/lib 三级上溯）✓——单镜像全落点，**无任何重复拷贝**（上轮"cli/lib 两份 i18n"的必要重复在此布局下消失）。ServerHost 同步改 spawn 路径 `engine-root/engine/gui/server.js`。终轮冒烟实证：`source=auto`、`effectiveRoot==engine-root 闭包根`、settings.ok=true（engine-cli 1.0.4）、overview 200。
   - 勘误连带：D-WN-4「doc-center 随仓根分发」句——仓库实况 doc-center 在 `engine/doc-center`（仓根无 doc-center，上轮 csproj 的 `..\..\doc-center\**` glob 实际零命中）；本轮闭包取 `..\doc-center`（=engine/doc-center）为真源。
   - D-WN-9 断言 5 句「effectiveRoot==<publishDir>」随之修正为「effectiveRoot==<publishDir>/engine-root」（断言意图=自动探测命中随发引擎闭包，回归力不变）。
2. **D-WN-5 API 修正**：`resourceContext.Languages` 为 UWP 形；MRT Core 用 `QualifierValues["Language"]`（官方同语义形态，见 §D-WN-5）。语义等价（显式上下文、绕开 #1687），机制与持久化面照决策全落。
3. **CommunityToolkit.Mvvm 锁 8.4.2**（设计写 8.x）：8.4.0 分析器变体不生成 partial 属性实现（CS9248），8.4.2 零警告。VM 书写形态=partial 属性（非字段），实施记录已示例（ShellViewModel）。
4. gate1 次要勘误落实：doccenter.js require 实为 `../../cli/lib/i18n`（本轮镜像布局据此同构）；JobObject 无 UELimitFlags 成员（WARN 修订并入）。

## 5. smoke.ps1 终轮实录（exit 0，2026-12-10）

```
发布闭包 213.1 MB（独立目录 E:\Temp\engine-gui-smoke-...\publish，-WorkDir 可换）
壳进程存活 (pid 68572)
127.0.0.1:47799 就绪（2ms）
GET /api/settings ok:true ｜ source=auto ｜ effectiveRoot==engine-root 闭包根
settings.ok=true（engine-cli 版本 1.0.4）
GET /api/projects → ok:true, projects:[] ｜ GET /api/overview → 200 ok:true（不再 503）
settings.json 落隔离家目录且 theme=dark ｜ 用户真实 settings.json 未被触碰（hash 前后一致）
node 子进程: 79104 → taskkill /F 壳 → node ≤5s 全部回收（job 兜底生效，缺陷2 根治）
壳日志无失败类行（绑定失败/spawn 失败/未就绪/Win32 错误码全零命中）
清理完成
```

前两轮迭代如实记录：首轮暴露 D-WN-4 布局缺陷（§4.1，正是冒烟契约的设计目的）；二轮（engine-root 平层）仍差一级（三级上溯=exeDir），终轮（engine-root/engine 双层镜像）全绿。

## 6. 留给业务轮（下一位实施者）

1. D-WN-6 四页内容（列表 IA/添加表单/设置四节/关于外链）+ 首启向导——页面容器/基类/注册表/EngineApi 已备（§3）。
2. resw 键扩页（PageList.*/PageSettings.*/PageAbout.*/Onboard.*），键集校验脚本随跑。
3. `smoke-ui.ps1`（FlaUI 元素冒烟）随四页内容落地。
4. 真机清单（D-WN-9.4）：Mica 观感/明暗切换/菜单逐项/FolderPicker 真机/首启向导/三缺陷真机复核。
5. 语言切换 UI（设置页语言三卡）→ `LocalizationService.SetLanguage` + `PUT lang`，机制已通（切换即重建页面）。
6. 索引条目（INDEX.md engine-gui-winui-native）随业务轮追加式更新。

## 7. 风险回访（承 D-WN-11，本轮无新增）

- 语言切换后 x:Uid 面刷新粒度：骨架期全代码侧取串（无 x:Uid 面），页面重建粒度够用；若业务轮引入 x:Uid 静态面发现不刷新 → 升级应用级重载（决策既定回访项）。
- 发布体积 213.1 MB 实测（设计估 ~230M，内含 doc-center 3.4M 为上轮未随发的真源——净减结论不变）。
- D-WN-11 其余行照设计生效；Job 修复残余风险已被冒烟断言 6 实证兜底（本轮不再挂待办复核项的"如仍失败"分支）。
