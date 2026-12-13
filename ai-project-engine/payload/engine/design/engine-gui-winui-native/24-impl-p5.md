# engine-gui WinUI3 原生客户端 — 24 第五期（技术栈与向导）实施记录

> 分工：§0–§10「实现」部分由 P5 实现者写（2026-12-11）；「冒烟与反向验证」由冒烟工程师补。
> 设计：同目录 `14-design-p5.md`（v1.2）；总览 `10-design-overview.md`；前期记录 `21-impl-p2.md` / `22-impl-p3.md` / `23-impl-p4.md`（开工前已读）与 `02-impl-pages.md` §10–§11（必读，已读）。

## 0. 结论先行

- 技术栈页签（列表页 + 栈详情二级页）、新建技术栈向导对话框、添加页恢复双模式并入孵化向导（含想法导入三态）、
  `EngineApi.Stacks.cs` / `IdeaImport.cs` / 四个 VM / KvPanel / IncubateWizard 按 `14-design-p5.md` 落地；
  `dotnet build` 0 警告 0 错误，`check-res-keys` 435 键成对（314 → 435，+121），**后端零变更**。
- **隔离实例 UIA 探针 67 项全过**（发布到 `%LOCALAPPDATA%\Temp\p5-impl-run\publish`、隔离 HOME/TEMP、端口 47792、
  独立 Mutex；创建链路只写 TEMP 发布闭包的 engine-root 副本；进程按自记 PID 收尾；收尾核对端口释放、
  `D:\Project` 无新增）。探针抓获并修复三处产品缺陷（§5）：引导面板挂载崩溃（进程级）、向导 backend 复选框初值、
  读失败后上一文件的「编辑」钮残留；另按 README 布局约定修掉四处容器自动化对等项缺失（§5.4）。
- **`tools/smoke-ui/Program.cs` 本轮未改**——P5 断言段与反向验证按 P2/P3/P4 四期一致的分工先例留给冒烟工程师
  （设计 §0.2 把它列进本期改动面，见 §4-A 的偏离登记）；§6 给出全部 AutomationId、UIA 实测事实与探针可复用的走查清单。
- 我这边**没有**做的：全套门禁脚本（按分工由脚本在冒烟工程师之后执行）、`smoke.ps1` / 官方 `smoke-ui.ps1`、
  真实鼠标/键盘输入复验（设计 §5.5 清单）、英文界面断言、明暗主题目检（§7.2 逐条列明）。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建（终版代码，最后一轮） | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q`（仓库根） | `已成功生成。0 个警告 0 个错误` |
| 双语键集 | `node engine/gui-winui/tools/check-res-keys.mjs`（跑过三轮：+121 键后、最终代码复跑） | `串表键集一致: 435 键成对（zh-CN = en-US，无空值）`，exit 0 |
| IdeaImport 平移验收（设计 §4.7） | 一次性控制台工程 `%LOCALAPPDATA%\Temp\p5-impl-work\ideatest`（`<Compile Include="…IdeaImport.cs" Link>` 引**真实交付源文件**，LocalizationService 用桩按仓内 zh-CN/Resources.json 取值），`dotnet run -c Release` | idea-import.test.js 八组用例在 C# 实现上 38 项断言**全部 PASS**、退出码 0（组 1 类型白名单 / 组 2 超限与恰好 1MB 放行 / 组 3 空白与 BOM-only / 组 4 toKebab 七例 / 组 5 firstHeading 七例 / 组 6–7 suggestFromImport 五例 / 组 8 建议名必过 NAME_RE） |
| 隔离实例探针 | 发布 `"C:/Program Files/dotnet/dotnet.exe" publish engine/gui-winui -c Release -o %LOCALAPPDATA%\Temp\p5-impl-run\publish`；驱动 = 一次性 FlaUI.UIA3 探针工程 `%LOCALAPPDATA%\Temp\p5-impl-work\probe`（壳以 `--port 47792 --mutex-name Global\engine-gui-winui-p5impl`、`USERPROFILE/HOME/TEMP/TMP` 全指向隔离目录启动；探针先以 JSON 序列化预写 `settings.json {onboarded:true, defaultParentDir:<隔离目录>\projects}`，boot 后 `GET /api/settings` 核对 `defaultParentDirEffective` 与 `onboarded`，不符即中止——D-P5-14 第 1/2 条） | 67 项全 PASS、`探针全部通过`、壳按自记 PID 结束；终轮核对：端口 47792 只剩 TIME_WAIT、无 EngineGuiWinUI.exe 残留、`D:\Project` 无新增目录、诊断日志无未处理异常（仅 profile.yaml 读取的预期服务端拒绝留痕） |
| 后端零变更 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` | 零条目（exit 0） |

没有跑的：`tools/smoke.ps1`、`tools/smoke-ui.ps1`（官方脚本；并行门禁与冒烟工程师执行）、gui `npm test` / `vite build`
（过渡客户端本轮零改动）、真实滚轮/键盘/Esc/遮罩输入、英文界面与明暗主题切换（§7.2）。

隔离验证期间用户会话在前台：探针窗口会短暂出现在用户屏幕上（纪律允许的隔离实例）；每次探针收尾都按 PID 立即关闭。

### 1.1 复验（2026-12-12，P5 实现者会话重跑；对象 = 本记录 §0–§11 与 §12 冒烟工程师修复/断言之后的最终盘面）

上一会话的结果已全部在盘（代码、串表、本记录含 §12）；本轮按 ask 只做核对与两条指定检查的重跑，未改任何产品代码：

- `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` → `已成功生成。0 个警告 0 个错误`（含 §12.4 缺陷 1 的 EnvOk 修复在内的当前盘面——§1 首行的那次构建在冒烟修复之前，此处补上修复后的记录）。
- `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 435 键成对（zh-CN = en-US，无空值）`，exit 0。
- `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` → 零条目（后端零变更在当前盘面仍成立）。
- 交付件盘点（只读 grep）：§2 清单的全部交付文件在盘（P5 代码 11 件 2041 行）；§6.1 的 Id 抽 29 个（Stacks/StackDetail/StackWiz/AddMode/AddWiz 各代表）全部命中 XAML；§5 与 §12.4 的全部修复在码——`StackWizardViewModel.cs:27` EnvOk=`EnvList.All(...)`、`StackWizardDialog.xaml.cs:122` 页脚 `_step < 2` 两步本意、`StackDetailPage.xaml.cs:304` GuidePanel 挂载前 DetachFromParent、`:351` OpenFileAsync 先摘 CanEdit、`AddProjectPage.xaml.cs:18` 默认模式 wizard、`StackWizardDialog.xaml.cs:32` backend 复选框初值勾选。
- 本轮**没有**重跑隔离实例探针、`smoke-ui` 驱动与两个官方冒烟脚本（门禁归脚本）；未发布、未 commit、未触碰 `NativePickers.cs`（§12.2 的文件选择器缺陷维持上报主会话处置的现状）。

### 1.2 门禁失败复盘（2026-12-12 02:0x，P5 实现者；两项失败均非 P5 交付面问题）

门禁报「dotnet build exit=1 + check-res-keys exit=1」后复盘：**根因是并发 P6 会话正在共享工程上跑其 i18n 迁移（15-design-p6.md D-P6-6）**，其迁移工具间歇性损坏文件再逐个自修，门禁与我重跑的两项检查截到的都是它的中间态（§12.2 的 2026-12-12 补记：冒烟续会话自 01:26 起同样被这批并行 WIP 阻断，互相印证）。时间线（mtime 与实跑输出为证）：

- **构建失败链（每轮快照不同，P6 在建态）**：① `FileViewPane.xaml.cs`（01:52:11 版）注释里的文字 `\r` 被换成真实 LF → `//` 注释截断、`）——` 落入代码（CS1056/CS1519/CS1585；App.xaml 的 WMC0110/WMC9999 是 C# 编译失败的连锁——WMC1509 已言明 MarkupCompilePass2 无 LocalAssembly）；**01:56:58 已由 P6 重写修复**（`（含 \r\n）` 成为文字、全文件重排，`_crlfSource`/`RestoreEndings` 机制完好，现 ：79/:375/:396）。② `ViewModels/ProjectDetailViewModel.cs`（01:29:44 版）行被折叠——`// namespace EngineGuiWinUI;using …` 起整段代码落进注释 → 消费方 `MainWindow.xaml.cs:165`/`DetailSectionRegistry.cs:32,45` 报 CS0246（ProjectNavState/ProjectChange 找不到）；**02:00:39 已由 P6 重写修复**（173 行正常格式）。③ 再跑得 471 错误，新破口 `Views/Sections/HistorySection.xaml.cs`（CS1513/CS0106；02:01:26 版，P6 该时刻批量写入 Sections/*）——P6 仍在逐文件推进。三轮快照的错误**没有一个落在 P5 命名的文件**。
- **check-res-keys 失败链**：门禁时点是 v1 脚本报 `Common.WideSpace` 空值——该键按 P6 设计（`15-design-p6.md:431`）就是纯空白值（zh=U+3000/en=U+0020），v1 的 trim 空值判据天然容不下，属 P6 迁移的过渡面；01:56:30 P6 已换上 D-P6-6 的 v2（14 规则）。v2 当前失败面 = 其迁移中间态（本会话实跑两次：140 条 → 约 5 分钟后 64 条，正在收敛；其设计 A16 终态是 exit 0）。其中含对 P5 键的**误报**（归 P6 的扫描器/白名单调优，P5 不代改）：`Shell.NavStacks` 实被 `Views/NavigationRegistry.cs:32,39` 引用、`AddWiz.FileReadFailed` 实被 `Views/Controls/IncubateWizard.xaml.cs:267` 引用，仍报 R8 死键；R9 把 `FailureText.LogUnexpected(…)` 日志行当显示串（其豁免匹配不到 LogUnexpected）。
- **P5 面完好性（每轮快照后重核）**：P5 行为守卫在 P6 重写 P5 code-behind 之后逐一核对原样——`StackWizardViewModel.cs:38` EnvOk=`EnvList.All(...)`、`StackDetailPage.xaml.cs` DetachFromParent ×2、`:295` 打开文件先摘 CanEdit、`StackWizardDialog.xaml.cs:31` backend 复选框初值勾选、`AddProjectPage.xaml.cs:18` 默认模式 wizard。**AutomationId 清单无变化**：今日零 `.xaml` 改动（两次 find 验证为空），四个 P5 XAML 的 Id 计数与 §6.1 一致（StacksPage 10 / StackDetailPage 21 / StackWizardDialog 15 / IncubateWizard 19），P5 code-behind 里没有 `AutomationId =` 赋值语句（全部 Id 住 XAML，P6 的 code-behind 重写不触及）。
- **处置与上报**：两项检查在本窗口**无法由我修到通过**——失败面全部是并发会话的在建中间态，且正以其自己的节奏收敛；按并发纪律（不踩别人正在写的文件）不代修、不造假「通过」。已升级上报：**门禁应排在 P6 落地之后重跑**；若门禁必须在 P6 之前全绿，需要主会话指定由谁接手 P6 的迁移余项（v2 白名单补 R5 的各期原生新增键——含 P5 §2.10 的 8 条仍在表外、R8 误报的扫描口径、R9 的 LogUnexpected 豁免）。P5 本轮除本小节外未改任何产品文件。
- **收口（02:07–02:08 实测，主会话指示的限时轮询被框架提前收口，但 P6 的收敛在其后一分钟内完成）**：check-res-keys 失败计数轨迹 **140 → 64 → 4 → 2 → 0**，全程由 P6 自己的迁移推进（我未代改任何 P6 文件）。最后一轮门禁快照的余项 2 条 R9（`ViewModels/DomainsSectionViewModel.cs:309` 全角分隔符字符集、`:329` 全角括注提取正则——解析用模式而非显示串）在门禁快照后约一分钟内由 P6 修改同文件与其 v2 脚本消除。终轮两条指定检查本会话实跑逐字：① `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：440 键成对 · 14 条规则通过`，exit 0（02:07:59 与 02:08:22 连跑两遍均过；键数 435→440 为 P6 迁移净增 5 键）；② `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` → `0 个警告 0 个错误`（02:07:59）。**AutomationId 清单终核无变化**（收敛后再验：四个 P5 XAML 的 Id 计数仍为 10/21/19/15、今日零 `.xaml` 改动、守卫五项原样）。如实注明：02:05 后三分钟内共享树仍有 P6 的写入（含 `DomainsSectionViewModel.cs` 与 v2 脚本），本轮绿色是 02:08:22 时点的快照；P6 落地后的 Gate 2 全量重跑（无并发写者）仍为权威判定。

### 1.3 独立验收三修（2026-12-12 上午，P5 实现者；验收清单三项逐一处置，主会话两轮拍板）

**问题 1：文件选择器不可用（想法导入 H1–H9 全阻断）→ 实装换轨 + 改判「代理链环境不可验证，留真机验收」（主会话拍板 A）**

- 根因链（三轮实装、每轮隔离探针）：原 `Windows.Storage.Pickers`（验收实证 COMException「某个异步操作没有正常启动」）；候选一 `Microsoft.Windows.Storage.Pickers`（WinAppSDK 1.8，首装实装）在隔离实例**静默返回 null**——点「导入文件」「创建位置」「设置页选择钮」20 秒无对话框、无日志、无异常（FolderPicker 不设过滤器也同症，排除过滤器因素；比旧实现的更差之处在于静默，弃用）；候选二 **Win32 IFileOpenDialog** 实装（新增 `Infrastructure/Win32FileDialog.cs`：CoCreateInstance + Show(所有者 hwnd)、过滤下拉含 `*.*` 兜底、取消返回 null、失败 `Marshal.ThrowExceptionForHR` 大声抛出并由调用方记日志）→ 隔离实例抛 InvalidCastException：`CoCreateInstance` 对 IID_IUnknown 直接 E_NOINTERFACE。
- 深挖证据链（全部本会话实跑）：E_NOINTERFACE **不是互操作写法问题**——raw ole32 `CoCreateInstance` 在 .NET 8 / .NET Framework、沙箱/非沙箱、交互 STA / 计划任务脱离会话**四种组合**下，对经典 vtable shell 类（FileOpenDialog/comdlg32、对照 ShellLink/shell32）一律 E_NOINTERFACE（连 IID_IUnknown 都拒）；**IDispatch 自动化对象全部可用**（FSO / Shell.Application / WScript.Shell 在 PowerShell .NET FW 与 WSH 非 .NET 宿主均成功）；`comdlg32!DllGetClassObject` 直调**成功**拿到 IClassFactory，拒发生在 `IClassFactory::CreateInstance`——即 ole32 路由层/类工厂被「只放行 IID_IDispatch」的策略拦截，作用面=代理链产生的进程（另一判据：`New-Object -ComObject Shell.Application`（IDispatch 路径）同进程成功，同 CLSID 的 raw CoCreateInstance(IID_IUnknown) 失败）。
- 推论与改判：P1 期记录「PickDirectoryAsync 同形态真机可用」——真实用户自启的实例（不经代理链）选择器大概率本就可用；冒烟工程师 §12.2 与验收员「无对话框」的观测与我的探针失败同源，很可能是环境拦截而非（或不仅是）产品缺陷。主会话处置：**保留 IFileOpenDialog 实装**（健康机器上的 canonical 解，失败大声记日志，优于候选一静默 null；不回退旧 API）；**验收问题 1 从「产品缺陷阻断」改判为「代理链环境不可验证，留真机验收」**；真机验收清单增补必查项——真实自启发布实例 → 想法创建「导入文件」走完 H1–H9 全链路（验收员夹具 `%LOCALAPPDATA%/Temp/p5-accept-P5/idea/` 可直接用），顺带设置页「浏览」与创建位置选择器（写进交付总览归主会话）；复检员口径——FIX-2/3 按 UIA 断言验，FIX-1 只验代码面（实装存在、`*.*` 兜底、失败路径记日志），「对话框不弹」记 notCovered（代理链环境限制），不算未修复项。如实旁证（主会话指示留档）：用户早前真实输入复测时段在屏幕上见过一次选择框弹出——与「代理链一律拒」存在张力（可能来自不同启动方式或不同候选实现轮次），不改变改判结论，真机那一次点击是权威判定。
- 验证（隔离实例 UIA 探针 16 项，`%LOCALAPPDATA%/Temp/p5-fix-verify/` 一次性探针工程）：FIX-2/3 + 归属守卫 + 日志 13 项全过；3 项（对话框弹出/选文件走 H1 主链路/设置页判别）按改判记 notCovered。

**问题 2：AdaptiveTrigger 从不激活（窄窗折行落空，F5 不过）→ 换确定性折行**

- 根因：`Views/AddProjectPage.xaml` 与 `Views/Controls/IncubateWizard.xaml` 的两处 AdaptiveTrigger（宽态 MinWindowWidth=900/860 + 窄态 MinWindowWidth=0——声明式写法本身是标准模式）在本壳从不评估（验收 F5/F5b：720px 下旧页并排、窄态新建页也并排；本会话复测同）。**WinAppSDK 1.8 内部为何不评估未探明**，处置=换确定性机制：XAML 默认=窄态（单列、第二行），宽态两列由 code-behind 切（`ApplyModeBandLayout` / `ApplyNameRowLayout`）——触发源=元素 SizeChanged + 外壳 Window.SizeChanged（Loaded/Unloaded 成对订阅），变更本体经 `DispatcherQueue.TryEnqueue` 推迟一拍。首轮实装曾直接在 SizeChanged 回调里改 ColumnDefinitions：窄→宽把该子树布局楔住（band 宽冻结 470、复宽不恢复，探针实测），按 README 布局约定（「重建自身所在容器的交互推迟到下一拍」同族）改推迟一拍后修复。
- 验证（探针实测）：1400 并排（模式卡同行、向导卡在右；项目名/显示名同行）→ 720 上下排（向导卡下一行左对齐；两输入框上下排）→ 复宽 1400 恢复并排，全 PASS（探针读数 `[resize-720] band=470 → [resize-1400] band=871`，窗宽 GetWindowRect 复核 720/1400 实际生效）。
- 与设计出入登记：机制从 AdaptiveTrigger 改为 code-behind SizeChanged（设计 §4.4/§4.5 写 AdaptiveTrigger 900/860；阈值与窗宽语义保持——窗宽取 XamlRoot.Size.Width 有效像素，与 AdaptiveTrigger 同口径）。**AutomationId 零增删改**（折行只用 x:Name 引用既有元素；`AddModeWizardBtn` 等的 Id 原样）。

**问题 3：引擎不可用时栈列表不显示服务端短句（I4/§4.9 不符）→ 主会话拍板 A（短句进 SubText）**

- 根因：`Views/StacksPage.xaml.cs` 失败分支丢弃 FailureText.Panel 元组第二项（503 时=服务端短句），ShowState 从不赋 `StacksStatePanel.SubText`（验收实测 StacksStateSubText=null）。
- 修复（最小改动）：ShowState 加 sub 参数并赋 SubText；主文本保持 `PageList.EngineDown`（跨期契约不破，P3-24 断言口径不动）。设计 §4.9 已按主会话授权补修订行（「StacksStateText=短句原文」作废，Gate 2 对照不再算偏差）。
- 验证（隔离实例夹具按设计 §6 I3/I4 次序：先 PUT 合法副本引擎根、再删 `engine\cli\package.json`、PUT 主题丢缓存）：`GET /api/stacks`=503 且 error 含 E-ROOT-3 → 栈页主文本=「引擎不可用」、**SubText=服务端短句逐字一致**、去设置链接在档；`PUT engineRoot:null` 还原后栈卡恢复。全 PASS。

**门禁（最终盘面实跑）**：`dotnet build engine/gui-winui -c Release` → 0 警 0 错；`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0（442 为 P6 迁移后的键数，非 P5 增量）。后端零变更未被触碰（本 ask 只动 `engine/gui-winui/` 与 14 号设计、24 号实施记录）。

**交付件增改**：新增 `Infrastructure/Win32FileDialog.cs`；改写 `Infrastructure/NativePickers.cs`（委托 Win32FileDialog；返回形状不变——`Task<string?>` / `Task<PickedFile?>`，三个调用方零改动）；`Views/AddProjectPage.xaml(.cs)` 与 `Views/Controls/IncubateWizard.xaml(.cs)`（折行重构，VSG 移除）；`Views/StacksPage.xaml.cs`（SubText）。探针工程在 `%LOCALAPPDATA%/Temp/p5-fix-verify/`（临时目录不入仓；验收夹具 `%LOCALAPPDATA%/Temp/p5-accept-P5/idea/` 未动）。

## 2. 产物清单（全部在 `engine/gui-winui/`，未 commit）

新增：

| 文件 | 内容 |
|------|------|
| `Infrastructure/EngineApi.Stacks.cs` | §3.9 的 10 个 DTO 与 5 个方法（GetStacksAsync / GetStackAsync / GetEngineCatalogAsync / CreateStackAsync / RunWizardAsync；manifest/report/check 弱契约 JsonElement） |
| `Infrastructure/IdeaImport.cs` | ideaImport.mjs 四函数逐函数平移（ValidateFile / ToKebab / FirstHeading / SuggestFromImport）+ JsTrim（JS trim 语义含 \uFEFF）+ 全工程唯一 `NameRe` |
| `ViewModels/StacksViewModel.cs` | StacksViewModel（卡投影/引擎版本尾注）+ StackCardVm + UsedByVm + `StackNavState` |
| `ViewModels/StackDetailViewModel.cs` | StackFileProjection（分组/树数据/引导直达三个纯投影） |
| `ViewModels/StackWizardViewModel.cs` | 新建栈向导字段/校验/预览/CreateAsync（check 只读 verdict 与 summary.warn） |
| `ViewModels/IncubateWizardViewModel.cs` | 孵化向导字段/校验/引擎目录/预览/字段建议/CreateAsync（report.status 分流） |
| `Views/StacksPage.xaml(.cs)` | 技术栈列表页 |
| `Views/StackDetailPage.xaml(.cs)` | 技术栈详情页（双请求并行、四态、FileViewPane 宿主、链接策略、复制路径、注册） |
| `Views/StackWizardDialog.xaml(.cs)` | 新建技术栈向导对话框（两步、自绘页脚与关闭钮） |
| `Views/Controls/KvPanel.xaml(.cs)` | 两向导预览共用的键/值表（P5 内部件，不设 AutomationId） |
| `Views/Controls/IncubateWizard.xaml(.cs)` | 孵化向导面板（页内三步 + 想法导入） |
| `engine/design/engine-gui-winui-native/24-impl-p5.md` | 本记录 |

改动：

| 文件 | 内容 |
|------|------|
| `Views/NavigationRegistry.cs` | `StacksTag`/`StackDetailTag` 两常量 + 两条登记（stacks 插在 projects 后、stack-detail 末条，D-P5-1） |
| `MainWindow.xaml.cs` | `NavigateToStack(StackNavState)`（照 NavigateToProject 写法） |
| `Views/AddProjectPage.xaml(.cs)` | 恢复双模式（模式带两卡 + 两面板常驻 Visibility 切换、默认「从想法新建」）+ AddMsgBar 页级消息条；手动表单与 Id 原样 |
| `Views/ProjectDetailPage.xaml.cs` | `OnPageLoaded` 取一次 `TakePendingNoticeFull()` 并按严重度显示（P5 补的一行，设计 §0.1） |
| `Infrastructure/NativePickers.cs` | 加 `PickIdeaFileAsync`（三扩展名过滤 + 「所有文件」兜底） |
| `Infrastructure/NativeClipboard.cs` | 加 `TrySetText(text, out error)` 可选重载（冻结规则允许；CopyFailed 的 {n1} 需要原因，原 bool 接口带不出） |
| `Infrastructure/Services.cs` | 加 `SetPendingNotice(msg, severity)` 重载与 `TakePendingNoticeFull()`（冻结规则允许；孵化被拒的 Warning 不误标成功；既有两个签名不动） |
| `Views/Controls/FileViewPane.xaml.cs` | 加 `ScrollContentToTop()` 可选成员（冻结规则允许；新 ScrollView 没有 ChangeView，用 ScrollTo——MarkdownView.Render.cs:656 先例） |
| `Strings/{zh-CN,en-US}/Resources.json` | +121 键（435 成对）；唯一占位符修正 `AddWiz.SkeletonValue` en `{{name}}`→`{n1}`（设计 §2.11 #1） |
| `engine/gui-winui/README.md` | 工程结构段同步（本节交付件逐行） |
| `engine/INDEX.md` | 定点一处：interaction 行 P4 之后插入第五期一句（其余字不动） |

## 3. 做了什么（按设计章节，逐决策证据）

- **D-P5-1 导航**：`NavigationRegistry.cs:26-27`（StacksTag/StackDetailTag 常量）与 `:34-37`（两条登记；
  stacks 在 projects 之后、settings 之前；stack-detail 末条带 OwnerTag=stacks）；`MainWindow.xaml.cs:177-188`
  `NavigateToStack`；`StacksPage.xaml.cs:120`（WindowTile→`PageStacks.WindowTitle` 代应用名）、
  `StackDetailPage.xaml.cs:41-45`（`StackDetail.WindowTitle` 代栈名与应用名 + `CaptureState()` 回放 StackNavState）、
  `:66-73`（OnNavigatedTo 读参，非 StackNavState 落不存在态）。悬浮加号规则零改动（外壳按页面类型显隐）。
- **D-P5-2 列表页**：`StacksPage.xaml` 头行（标题+引擎版本弱化尾注+右端强调色新建钮+底部细线）；
  `StacksGrid` ItemsRepeater + AdaptiveGridLayout MinItemWidth=420（间距缺省 14）；整卡 Button
  （ProjectCardButtonStyle、Tag=栈名、悬停提示 PageStacks.OpenDetail、键盘可达）；芯片行复用 App.xaml
  ChipTemplate + ChipVm（`StackCardVm.BuildChips` 供卡与详情页头两处共用——「不抄第二份」）；使用方行
  **数据条目 + 模板**（首项文本 + HyperlinkButton，无使用方给「暂无项目使用」——条目形态的选择见 §4-E）；
  解析失败行照契约保留（`StackCardVm.ParseErrorText`）。态区：StatePanel Prefix=Stacks + 失败态下的
  StacksSettingsLink（任何失败都给链接，对齐 Vue `StacksView.vue:42`）。VM 在 `StacksViewModel.cs`，
  卡文本构造期用 S() 生成（P1 既例）。加载/空/失败三态 `StacksPage.xaml.cs:41-72`。
- **D-P5-3 / D-P5-4 栈详情页**：`StackDetailPage.xaml.cs` —— 并行双请求 `LoadAsync()`（:85-134）；
  组合表五分支逐条落地（404→ShowMissing；detail 其它失败→分区失败态；summary 失败→头部只显示栈名、
  分区失败短句、**不显示注册钮**；503→附 StackDetailSettingsLink；任一非服务端异常→FailureText.Panel→
  Common.RequestFailed + 日志）；头部（标题/显示名/复制钮[仅 engine.root 非空]/芯片/解析失败行/使用方行/无使用方提示）；
  分区内容三选一（StatePanel + 去设置链接｜未注册面板[不实例化 FileViewPane]｜FileViewPane）。
  FileViewPane 接法逐项照设计表（IdPrefix=StackDetailFile、TreeWidth=280、ViewMaxHeight=420、ConfirmDiscard=true、
  DiscardDialogTexts=Docs.Discard 三键、ApplyButtonTexts=Common.Edit/Save/Saving/Cancel）；树数据
  `StackFileProjection.TreeData`（分组规则 Vue :38-47 逐行：rel=去前两段、含 / 取首段否则字面量 profile、
  组序=排序后 files 首现序）；引导直达 `GuideEntries`（每组第一个文件、≤6 个）；读写只用
  GetDocRawAsync/SaveDocAsync 且 `engineProjectId == null` 不发（:330 守卫）；保存成功 ShowMsg(Common.Saved,
  autoClose) 并重读、失败 ShowEditError 留编辑态、进编辑失败发页面消息条不进编辑态——面板不发消息全由页发。
  链接策略与 P3 文档分区同一份（:460-499：锚点→ScrollToAnchor；#/ 不处理；协议守卫+白名单外链 NativeLauncher；
  相对→DocLinks.Resolve；null→Docs.LinkEscapes 错误手动关；非 .md→Docs.NotMarkdown 警告 4 秒收；.md→当作点树项
  在同一面板打开，带锚点先开再滚）。复制路径（root 去尾分隔符 + `\profiles\` + 栈名 → NativeClipboard →
  Copied/CopyFailed）；注册（AddProjectAsync(root, EngineNote) → Registered 4 秒收 + 重拉清单[出入 #3]）；
  消息条 `StackDetailMsgBar` 在滚动区外、Loaded 取待显消息（:75-81）。
- **D-P5-5 新建栈向导**：`StackWizardDialog.xaml(.cs)`——ContentDialog 两步；标题面板（StackWizTitle + 自绘关闭钮
  E8BB/名称与提示 Common.Cancel）；两枚步骤胶囊（到达过=强调描边+弱底+半粗，三画刷全部走 ThemeResource 的
  Border 样式、代码侧切 Style——直接赋画刷会停在旧主题，App.xaml 约定）；第 1 步四字段与校验逐函数平移
  `StackWizardViewModel`（NAME_RE=IdeaImport.NameRe 一份、ENV 照 `[,，\s]+` 切分、Step1Ok=NameOk&&EnvOk、
  EffLayers 空则 backend）；第 2 步 KvPanel 五行（PreviewRows 与 Vue :80-86 逐行）；页脚自绘（左上一步、
  右下一步/确认创建——**两步本意**，不抄 Vue `step < 3` 的重复下一步，设计 §4.3 出入按设计落地）；
  创建进行中双钮禁用、右钮 Wizard.Creating；单行输入框回车=下一步；创建成功 CreatedStackName/CreatedNotice
  由宿主（StacksPage.OnNewClick）接力 SetPendingNotice + NavigateToStack（ShowAsync 返回后导航）；失败
  StackWizErrBar 内联服务端短句留当前步可改可重试；**不拦 Closing**（Esc 即关、点遮罩不关，D-WN-17.8 全应用口径）。
- **D-P5-6 / D-P5-7 添加页双模式与孵化向导**：`AddProjectPage.xaml(.cs)` —— AddMsgBar 两行 Grid + 原内容列限宽
  1000 靠左不动；AddHeadDesc；AddModeBand（AutomationGrid，两等分列 + AdaptiveTrigger 900 折单列 + 辅助名称
  PageAdd.ModeBandLabel）；两模式卡（ChoiceCardButtonStyle/ChoiceCardSelectedStyle、图标 E8B7/F4A5、
  辅助名称=模式标题）；**默认「从想法新建」**（D-P5-6/overview R-9）；两面板常驻 Visibility 切换、输入不丢
  （探针 E11/E12 实证）；手动表单原样（ErrorBar 不动、成功回列表）；页面 Loaded 一次性
  `Wizard.InitializeAsync()`（settings 预填 + 引擎目录，与当前模式无关）。`IncubateWizard.xaml(.cs)` 页内三步：
  步骤胶囊 AddWizStep1-3；第 1 步项目名/显示名两列（AdaptiveTrigger 860）+ 创建位置[FolderPicker] +
  想法描述[导入文件 E896] + 注册备注；三个单行框回车=下一步、想法框回车=换行不绑；第 2 步说明段（折叠
  `\r?\n[ \t]+`→单空格，§2.1 第 6 条）+ 目录空/失败说明（CatalogEmpty 代「：」+CatalogFailed）+ 栈复选列表
  （数据条目+模板、Tag 回传勾选、可零选）；第 3 步 KvPanel 五行（目标路径/骨架/将激活[Combo 或 None]/
  将注册[NoteSuffix 代未裁剪原文]/引擎目录）；页脚 AddWizPrevBtn/AddWizNextBtn（Vue 页脚条件平移：step1 校验、
  末步 creating||!step1Ok 禁用）；创建成功 SetPendingNotice(消息+严重度) + NavigateToProject（refused→
  CreatedRefused Warning 手动关；否则 Created 代 AndActivated/SkeletonOnly）；失败 AddWizErrBar 内联短句停在当前步。
- **D-P5-8 想法导入**：`IncubateWizard.OnImportClick`（:323-400）——PickIdeaFileAsync → File.ReadAllTextAsync
  （默认 BOM 识别，Vue 的 UTF-16 乱码属改善不照搬）→ FileInfo.Length → IdeaImport.ValidateFile（顺序不能换）
  → 错误三键、不动原文 → 框已有内容弹 ConfirmDialog.ChooseAsync 三选（标题 ImportTitle、正文 ImportConfirm 代
  文件名/导入字数/现有字数；选项 ImportReplace/ImportAppend/Common.Cancel；Esc 与取消都不动原文）→ 应用
  （replace=覆盖、append=现有裁剪后+两换行+导入裁剪后）→ 消息 Imported（填入后字数）+（有建议时）Suggested
  合并为一条换行分隔（Vue 两条 toast 的单消息位形态）；建议只填空字段、标题转不出合法名时显示名仍取标题原文、
  项目名落回文件名（IdeaImport.Suggest + idea-import.test.js:67-71 用例验证）。字段名建议用本地化名
  （AddWiz.ProjectName / Wizard.DisplayName 用「、」连接）。
- **§3 接口**：五个端点方法与 DTO 照 §3.9 逐条（`EngineApi.Stacks.cs`；RunWizardAsync 六字段发送前全部 Trim；
  report 照 ActivateAsync 写法「有且是对象才 Clone」；CreateStackResult.Check 弱契约，向导只取 verdict 与
  summary.warn，取不到落空串/0 不抛）。
- **§4.8 图标**：四个码位（E8B7/F4A5/E896/E8BB）按设计取用，FontIcon + SymbolThemeFontFamily。
- **§4.9 状态面**：逐格落地（列表 StatePanel Stacks；详情分区 StatePanel StackDetail + 去设置链接仅在引擎不可用；
  对话框/向导错误条；向导第 2 步目录未返回显示 Common.Loading——`IncubateWizardViewModel.CatalogLine()`，
  CatalogLoaded 只在响应到达后置真）。
- **§4.10 异步纪律**：页面/控件自取无 store；写后自刷新（注册→重拉清单、保存→重读当前文件、创建→直达详情）；
  过期丢弃（`_seq` 序号：详情页两请求与文件读/编辑读共用，迟到的响应不落值）；写操作互斥（创建/注册/保存各有
  进行中态）；静态事件零新增订阅；UI 线程同步上下文由外壳安装（第一期既成）。

## 4. 与设计的出入及理由（全部如实登记）

- **A. `tools/smoke-ui/Program.cs` 未由实现者改**（设计 §0.2 列了「§5 的断言段与辅助函数；LoadResw 键清单；末尾通过语」）。
  P2（21-impl-p2.md §0）、P3（22-impl-p3.md §10）、P4（23-impl-p4.md）三期先例一致：实现者交付 AutomationId 清单
  与 UIA 实测事实，断言段由冒烟工程师按设计 §5 落地、反向验证由其执行并回填本记录「冒烟与反向验证」节。
  本期沿用该分工；设计 §5 的断言面（A3 B8 C15 D15 E3 F9 G7 H9）与 §5.2 的三个新辅助（IsEnabled/AssertText/
  LoadResw 键清单追加）原样可用——P2 交付的 IsEnabled 已存在（`tools/smoke-ui/Program.cs:1078`），P5 实际只需补
  AssertText 与键清单。
- **B. `StackNavState` 为 public**（设计 §1 只给了 record 形状）：外壳公开方法 `NavigateToStack(StackNavState)` 以它
  为参，internal 会 CS0051；与 P2 的 `ProjectNavState`（public）一致。
- **C. `Services` 待显消息加 severity**（设计 §0.1 只要求详情页 Loaded 取 `TakePendingNotice()`）：孵化被拒的
  CreatedRefused 是 Warning、不该按成功类 4 秒自动收——新增 `SetPendingNotice(msg, severity)` 重载与
  `TakePendingNoticeFull()`，既有 `SetPendingNotice(msg)` / `TakePendingNotice()` 签名与行为不动（冻结规则允许加
  可选成员；两个既有调用方 SettingsPage/ProjectListPage 不受影响）。详情页消费处 autoClose 仅对非 Warning。
- **D. `NativeClipboard.TrySetText(text, out error)` 可选重载**：设计 §4.2 让 CopyFailed 的 {n1} 代入「失败原因」，
  但 P2 交付的 bool 接口带不出原因。重载带出异常消息（OS 按系统语言给的短句），原始类型与栈照旧进日志；
  原 `TrySetText(text)` 签名不动并委托新重载。
- **E. 卡片/详情使用方行走「数据条目 + 模板」**（设计 §4.1/§4.2 只写「ItemsRepeater + WrapLayout」未指明条目形态）：
  UIElement 直挂条目 + NonVirtualizing 布局的 ItemsSource 重赋是 AccessViolation 面（23-impl-p4.md §5.2、README
  布局约定），数据模板形态重赋安全。首项文本与链接行在同一模板内按 IsLabel 互斥可见，Id 与可读名照 §4.11。
- **F. 带锚点的相对链接**：设计 §4.2 链接表写「读原文、正文滚回顶部」，未提锚点；P3 的策略（DocsSection）对
  「打开文档 + 锚点」是先开再滚。P5 照同一策略实现（OpenFileAsync(path, anchor) + RenderCompleted 后
  ScrollSettled：有锚点滚锚点、否则回顶部）——链接策略「与 P3 同一份」的另一面。
- **G. 引导面板直达钮行容器**：设计 §4.11 只给 StackDetailGuideBtn（每钮）；实现另给行容器一个 Id
  `StackDetailGuideBtnRow`（ItemsRepeater，AccessibilityView=Control）——容器 Id 给冒烟一个稳定锚点，
  具体钮仍按名称找（约定不变）。
- **H. StatePanel 的第三个 Id**：`StacksStateSubText` / `StackDetailStateSubText`（及 FileViewPane 带前缀形态）由
  StatePanel 自带——与 P2 实施记录「设计表之外的 *StateSubText」同一性质，非本期新增控件面。
- **I. 导入文件对话框加「所有文件」兜底**：设计 §4.6 说过滤三扩展名，而设计自己的 H8 夹具要求 doc.pdf 经
  「所有文件」筛可选到（Vue 的 accept 是提示、对话框可切全部）。FileOpenPicker FileTypeFilter 在三扩展名外加
  `*`——注意 **未实测**：WinRT FileOpenPicker 对混合过滤下拉的实际形态（是否真有「所有文件」项）本轮没有
  UIA/肉眼证据；doc.pdf 选择路径归 §5.5 真实输入复验，走不通时冒烟改用改扩展名的等效夹具。
- **J. 导入校验返回取好串的 Message**（JS validateFile 返回 t() 后的文案）：C# 同语义经 LocalizationService 取串，
  调用方零拼接；验收用例对 ok/fail 与文案片段断言（§1 第 3 行）。
- **K. KvPanel 键列样式用 MonoCaptionStyle**：设计只说值区首行等宽；键列用等宽弱化（Vue .rp-kv-k 的 muted 小字
  观感）——纯观感项，真机 K1 可否决。
- **L. 步骤胶囊样式实现为控件私有 Border 样式两枚**（WizStepOnBorder/WizStepOffBorder + 文字两枚）：设计 §4.3 给
  了三画刷名；照 App.xaml「代码侧只切 Style 不直接赋画刷」约定落成 ThemeResource 样式、代码按到达态切。

## 5. 实施期修正的根因（隔离实例探针与编译实证，按发现先后）

### 5.1 引导面板挂进 FileViewPane 正文区 = 进程级崩溃（探针 C7b 后 E_UNEXPECTED）

- **现象**：点「立即注册」后 UIA 树查询抛 E_UNEXPECTED；诊断日志 `未处理异常（继续运行）: Element is already the
  child of another element.`。
- **根因**：GuidePanel（含 StackDetailFileGuide Id）声明在页面 XAML 树里（SectionBox 内容 Grid 的孩子、Collapsed）；
  `ShowGuide()` 直接 `_pane.Content = GuidePanel` 时它仍有父级——WinUI 不允许带父元素再挂到新父级。注册成功重拉
  清单走到 ShowGuide 即触发。
- **修法**：挂载前 `DetachFromParent`（Panel/ContentControl/Border 三种父级形态都处理）；已在面板正文区
  （ReferenceEquals(_pane.Content, GuidePanel)）不重复赋值。探针修复后 67 项全过、日志无未处理异常。
- **沉淀**：「XAML 声明的元素搬进复用件内容区必须先摘父级」——与 P4 FillRepeater「宿主重建」同族的搬移纪律。

### 5.2 新建栈向导 backend 复选框初值没勾（探针 F3 抓获）

- **现象**：`StackWizLayerBackendCheck` ToggleState=Off，而 VM 缺省 LayerBackend=true——UI 与 VM 不一致。
- **根因**：只在 CheckBox 的 Checked/Unchecked 事件里同步 VM，构造期没人勾控件。
- **修法**：构造器 `LayerBackendCheck.IsChecked = true`（事件同步补上）。探针 F3=True/False 复跑通过。

### 5.3 读失败后上一文件的「编辑」钮残留（探针 C18 抓获）

- **现象**：点 profile.yaml（读失败）后 `StackDetailFileEditBtn` 仍在档——C11/C18 是设计 §5.3 的显式断言。
- **根因**：CanEdit 只在「读成功且 editable」路径赋值；从可编辑文件切到不可读文件时保留旧值。FileViewPane 是
  冻结件、CanEdit 语义就是「当前文件读结果」——**宿主**在打开文件时应先摘钮。
- **修法**：`OpenFileAsync` 开始时 `_pane.CanEdit = false`（成功且 editable 再置真）。探针 C18 通过。
- **连带观察（不改，报主会话/冒烟）**：P3 的 DocsSection.OpenDocAsync 失败路径存在同形缺口（失败时保留上一篇的
  CanEdit，编辑钮可见但点了只会重取失败）；P3-xx 断言未覆盖此序。是否随设计「读失败不置真」口径修，归 P3/
  冒烟工程师判断，P5 未动 P3 文件。

### 5.4 容器自动化对等项缺失四处（探针首轮 C5/C7 全线 null 的另一半根因）

按 README 布局约定（Panel/Border/ContentControl 缺省没有对等项，光设 Id 查不到）：`StackDetailChips`
（ItemsRepeater 补 AccessibilityView=Control）；`StackDetailFileGuide`（Border → AutomationContentControl 包一层）；
`AddModeBand`（Grid → AutomationGrid）；`AddManualPanel` / `AddWizardPanel`（Border → AutomationContentControl 包一层，
内部 Border 样式与内容不动）。

### 5.5 编译期两处（非产品）

- `ScrollView` 没有 `ChangeView`（FileViewPane.ScrollContentToTop 首版照 ScrollViewer 写）——`ScrollTo(0,0)`，
  MarkdownView.Render.cs:656 的既有先例注释「新 ScrollView 没有 ChangeView」在写代码时没翻到，编译器拦住了。
- `BuildChips` 在 `StackCardVm` 上而详情页误写 `StacksViewModel.BuildChips`（CS0117 改对类名）。

## 6. AutomationId 清单、冒烟断言清单与 UIA 实测事实（冒烟工程师用）

### 6.1 本期新增与改动（既有 55+P2/P3/P4 的 Id 不改名；括号内是可读名）

- `Stacks*`（12）：`StacksTitle`（技术栈）`StacksEngineVersion`（· 引擎 x.y.z）`StacksNewBtn`（+ 新建技术栈）
  `StacksState` / `StacksStateText`（+`StacksStateSubText`）`StacksSettingsLink`（到设置页检查引擎位置）
  `StacksGrid`（容器，无名）`StacksCard`（多张共用容器，名=栈名）`StacksCardTitle`（栈名文本）`StacksCardSub`
  （显示名）`StacksCardParseError` `StacksUsedByLink`（多枚共用，名=note||root，ToolTip=root）
- `StackDetail*`（24）：`StackDetailBackLink`（← 技术栈列表）`StackDetailBackToListLink`（回技术栈列表）
  `StackDetailMissingText` `StackDetailTitle`（栈名）`StackDetailSub`（显示名）`StackDetailChips`（容器，无名；
  芯片文本按名找）`StackDetailParseError` `StackDetailCopyPathBtn`（复制 profile 路径）`StackDetailUsedByText`
  `StackDetailUsedByLink`（名=note||root）`StackDetailNoUsedByText` `StackDetailState` / `StackDetailStateText`
  （+`StackDetailStateSubText`）`StackDetailSettingsLink`（到设置页检查引擎位置）`StackDetailNotRegisteredText`
  `StackDetailRegisterBtn`（名随文案：立即注册/注册中…）`StackDetailPickFileText` `StackDetailFileGuide`
  `StackDetailGuideTitle`（选一个文件开始）`StackDetailGuideSub` `StackDetailGuideBtn`（多枚共用，名=文件名；
  设计外容器 `StackDetailGuideBtnRow`）`StackDetailMsgBar`（消息正文=其下 AutomationId=Message 的 Text）
  `StackDetailFilesSection` / `StackDetailFilesTitle`（SectionBox 前缀 StackDetailFiles）
- `StackDetailFile*`（16，FileViewPane 带 IdPrefix=StackDetailFile，不计入本期新增）：Toolbar / Tree / TreeList /
  TreeState(Text) / TreeGroup / TreeItem / Content / Markdown / State(Text) / Editor / EditBar / EditBtn /
  SaveBtn / CancelBtn；`…TreeSection` 在栈详情页不出现（无节标题）。`…TreeStateSubText`/`…StateSubText` 随 StatePanel 自带。
- `StackWiz*`（15）：`StackWizTitle` `StackWizCloseBtn`（名=取消）`StackWizStep1` `StackWizStep2`
  `StackWizNameBox` `StackWizNameErr` `StackWizTitleBox` `StackWizLayerBackendCheck`（名=backend（后端））
  `StackWizLayerFrontendCheck`（名=frontend（前端））`StackWizEnvBox` `StackWizEnvErr` `StackWizPreview`（容器）
  `StackWizErrBar` `StackWizPrevBtn` `StackWizNextBtn`（名随文案：下一步 →/确认创建/创建中…）；预览表键值按文本找。
- `AddMode*` / `Add*`（7）：`AddHeadDesc` `AddModeBand`（AutomationGrid 容器，辅助名=添加方式）
  `AddModeManualBtn`（名=接入已有项目）`AddModeWizardBtn`（名=从想法新建）`AddManualPanel` `AddWizardPanel`
  （AutomationContentControl 容器）`AddMsgBar`；手动表单既有 Id（AddRootBox/AddPickBtn/AddNoteBox/AddSubmitBtn/
  AddBackLink/AddTitle）不动。
- `AddWiz*`（20）：`AddWizStep1` `AddWizStep2` `AddWizStep3` `AddWizNameBox` `AddWizNameErr` `AddWizTitleBox`
  `AddWizParentBox` `AddWizParentPickBtn`（名=选择目录）`AddWizIdeaBox` `AddWizNoteBox` `AddWizImportBtn`
  （名=导入文件）`AddWizStep2Body` `AddWizCatalogEmptyText` `AddWizStackList`（容器）`AddWizStackCheck`
  （多枚共用，名=栈名）`AddWizPreview`（AutomationStackPanel 容器）`AddWizErrBar` `AddWizPrevBtn`
  `AddWizNextBtn`（名随文案）。
- **改动既有**：无 Id 改名/删除。`AddTitle` 的页面根从单 ScrollViewer 改为两行 Grid（AddMsgBar + 滚动区）——
  元素层级深了一层，既有按「主窗口后代」找的断言不受影响（探针 E2 实证 AddTitle/AddBackLink 可达）。

### 6.2 什么时候在树里、什么时候不在（P5 面探针实证）

- 加载期：`StacksState`/`StackDetailState` 在；卡片/树/引导/未注册面板都不在。数据到达后 StatePanel 收起。
- 未注册态：`StackDetailNotRegisteredText`/`StackDetailRegisterBtn`/`StackDetailPickFileText` 在，
  `StackDetailFileTree` 与 `StackDetailFileGuide` 不在；点注册后三件消失、树+引导出现、`StackDetailMsgBar`
  出现「引擎目录已注册——栈文件可查看/编辑」（4 秒自动收——**点完先查消息再做别的**，P2 已有同条注意）。
- 详情 404：`StackDetailMissingText`/`StackDetailBackToListLink` 在，`StackDetailTitle`/分区不在。
- 清单失败（含引擎不可用）：`StackDetailTitle` 在（只有栈名）、`StackDetailChips`/`Sub`/使用方行不在、
  `StackDetailStateText` = 短句、引擎不可用时 `StackDetailSettingsLink` 在。
- 向导对话框：`StackWiz*` 全族在「本进程全部顶层窗口」域与主窗口后代**都**可达（探针即从主窗口后代按 Id 取到；
  与 README「ContentDialog 元素仍在主窗口子树里（主窗口下一个 Window(Popup) 节点的孩子）」口径一致；
  21-impl-p2.md §6.3「不在主窗口的后代里」与本轮实测相反，以 README 与本轮实测为准）。关闭后 `StackWizTitle`/
  `StackWizNextBtn` 必须消失（F12/G2 实证可断言）。
- 创建成功直达详情后：对话框三件（Title/PrevBtn/NextBtn）消失、`StackDetailTitle`=新栈名、`StackDetailMsgBar`
  =CreatedToast 代入（G2/G3 实证：WARN 分支文本 =「已创建 p5-probe-stack · check WARN（1 WARN：requires_env 到
  项目侧按 E-07 补）」）。
- 读侧文本：`AddWizStep2Body` 的 Name 是**折叠后**的串（E8 实证与设计 §2.1 第 6 条折叠结果逐字一致）；
  Markdown 正文经 RichTextBlock 子 Text 元素暴露（C12 实证「Go 后端规则（backend-rules）」可按文本找到——
  P3 §8.1 的结论在栈详情同样成立）；编辑框值经 ValuePattern 读/写都可用（E6/E7/F5 实证）。
- CheckBox：`Patterns.Toggle.Pattern.ToggleState` 读 On/Off（F3 实证）；探针偶发 UIA `PropertyNotSupportedException`
  「Name not supported」——元素随页面重建失效的窗口期，驱动侧统一 SafeName 兜底即可（smoke-ui 既有做法）。

### 6.3 探针走查清单（67 项，可直接当作断言面草稿；设计 §5.3 的正式断言以设计为准）

A 段壳 boot/页签次序/onboarding 核对（6）→ B 段列表（9）→ C 段详情（23：含未注册→点注册→树/引导/消息条/
复制钮、分组序、13 行、Markdown 真渲染、编辑框、profile.yaml 短句与无编辑钮）→ D 段返回（1）→ E 段添加页
双模式与向导步进校验（12）→ F 段新建栈对话框步进/校验/预览/上一步/关闭（13）→ G 段创建链路（6：WARN 分支
toast、直达详情、服务端回读、列表 5 卡、新卡芯片）。探针源码在 `%LOCALAPPDATA%\Temp\p5-impl-work\probe`
（临时目录，不入仓）；夹具口径见 §1。

### 6.4 反向验证

按分工归冒烟工程师（设计 §5.4 七组）。本轮探针期间的三处产品缺陷（§5.1–§5.3）各自构成「修复前失败/修复后
通过」的实证：修复前 C7b 后进程崩溃、F3 False/False、C18 编辑钮在档；修复后各自通过——但这是探针面对缺陷的
偶然抓获，不替代按 §5.4 的正式反向验证。

## 7. 隔离实例验证清单

### 7.1 已验证（终版代码；探针读数）

§1 第 4 行的 67 项全过（两轮：无创建链路版 61 项 + 加创建链路版 67 项）。亮点逐条：四态切换（未注册→注册→
正常）、13 行树与四组序、Markdown 真渲染与编辑框原文、profile.yaml 短句且无编辑钮、添加页默认向导模式与
创建位置=隔离目录、向导校验联动与回车外全部按钮路径、对话框步进往返与输入保留、预览五行逐字、关闭钮消失
断言、创建 WARN 分支 toast 与直达详情、列表 5 卡与新卡芯片。

### 7.2 没有验证的（如实）

- 官方两级冒烟脚本与全量门禁（分工）；gui `npm test`/`vite build`（过渡客户端零改动）。
- 真实输入复验（设计 §5.5 全部七项）：真实键盘打字的错误行随动、回车步进、想法框回车换行、系统文件对话框的
  真实操作（含 doc.pdf 能否经「所有文件」选到——见 §4-I）、Esc 关对话框、点遮罩不关、滚轮链接滚动、复制后
  粘贴核对、明暗主题观感。
- 英文界面（串表 en 值逐字搬运 + 双语键集锁回归；J1–J4 归真机）。
- `parseOk=false` 行、`manifest=null` 详情、栈详情引擎不可用态（设计 §5.6 已列不可达/不覆盖）。
- B8 铺满量测与 B3 页签矩形次序（探针只断言 TabItem 名称数组次序；几何量测归冒烟/真机）。
- 使用方链接进项目详情（需要先孵化项目再回看使用方行——归冒烟 E 段）。

## 8. 留给真机验收的项

设计 §6 的 A–K 71 条全部保留（本记录 §7.2 的未验项都在其中）。补充两条实现侧提示：
- 探针未覆盖「同一面板内点正文链接」（设计 §6 C10/D4）——UIA InvokeLink 已被 P3 探明可行（22-impl-p3.md §8.1），
  P5 的链接策略与 P3 同份；C13–C15 断言可自动化。
- 新增的 `ScrollContentToTop` 在打开文件后把正文滚回顶部（设计 §4.2）；真机长文滚轮手感仍按 §6 C 系人工项。

## 9. 后端变更

**无。** `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json
engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` → 零条目
（本轮实跑核对，§1）。设计 §8 登记的两个「端点形状不够用」项（.yaml/.json 看不了、清单含点目录）都按客户端
现状照搬，未申请变更。设计 §8 之外没有新的后端摩擦点。

## 10. 与 Vue 对照的差异登记（IA 与文案微调、Vue 现状缺口）

- 设计 §2.11 的四条（SkeletonValue en 占位符修正、NotRegistered 取字典键、Step2Body 显示折叠、非服务端错误
  兜底人话）全部按设计落地；§2.10 的 11 条原生新增文案入表（zh 逐字、en 补译）。
- 设计 §4.2/§4.3 的五处 Vue 缺口纠错（读失败不出编辑钮、取消编辑确认、注册后立刻刷新、清单失败不显示注册钮、
  相对链接可点）+ 两步本意的页脚——全部按设计落地（探针各有对应项）。
- 本轮新增差异三条：① 待显消息带严重度（Warning 手动关）——Vue 的 refused toast 与成功 toast 同位同态，
  原生按严重度区分（§4-C）；② 复制失败原因带异常消息（§4-D）；③ 想法导入对话框的「所有文件」兜底（§4-I，
  未实测形态）。
- 观感微调：失败态的「到设置页检查引擎位置」链接 Vue 是「短句——链接」同行，原生放短句下一行（StatePanel
  下方）；KvPanel 键列等宽（§4-K）。真机 K1 可否决。

## 11. 留给冒烟工程师与后续期

- **Program.cs P5 段**：按设计 §5 落；§6.1 的 77 个新 Id、§6.2 的在树/不在树口径、§6.3 的探针清单是全部输入；
  `LoadResw` 键清单追加本期 121 键 + P3 交付的 Docs.Discard*/LinkEscapes/NotMarkdown/SaveFailed、Common.Saved、
  P2 的 Common.RequestFailed/PageAdd.WindowTitle（设计 §5.2 表）。
- **IdeaImport 验收工程**在 `%LOCALAPPDATA%\Temp\p5-impl-work\ideatest`（临时目录不入仓）；若要复核，重跑
  `dotnet run -c Release` 即可（真实源文件经 Link 引用）。
- **给 P6**：串表 435 键；`AddWiz.SkeletonValue` en 的 `{{name}}`→`{n1}` 已按设计修正（Vue 侧 en.mjs 未动，
  R-P5-7 的修源决定归主会话）；`PageAdd.HeadDesc`/`ModeBandLabel` 等 4 条补译与 `Wizard.CreateFailed` 人工话
  待 P6 en 走查复核。
- 风险回访：无新增 WARN；R-P5-1（隔离安全）的「创建位置守卫」已在探针与门禁脚本两侧都有实装样板
  （探针 A0b/A0c：GET 核对 + 不符即中止）。

## 12. 冒烟与反向验证（冒烟工程师补，2026-12-11）

### 12.1 交付了什么

- **`tools/smoke-ui/Program.cs` P5 段落地**（设计 §5 的断言面 A–H）：行号 `P5-A1…P5-H9` 共 72 行入
  `RunP5Segments`（接在第四期 S 段之后），每行一个 `[ok]/[FAIL]`；`LoadResw` 无需改（整表读入，设计 §5.2 的
  「追加键清单」天然满足）；驱动加 `--p5only` 通道（反向验证专用，settings.json 预写 `onboarded=true` +
  `defaultParentDir`）。新辅助：`FindIdAnyWindow`（对话框双域查找）、`CloseStrayDialog`（段首清场）、
  `P5ImportProbe`/`P5DialogPick`（文件选择器驱动）、`StackMsgAfter/AddMsgAfter/ErrBarText/P5MdTexts(All)/
  P5ClickMdLink/P5TreeRowPasses/P5ExpectedTreeRows/RunWizardToPreview/WizardParentSafe` 等。
- **执行次序与设计一致**（A→H）；期望值全部运行时取（串表 `L()` 代入 + 服务端回读 + 按同一规则自算），
  驱动里不硬编码文案；创建位置守卫按 D-P5-14 实装（段首 PUT+回读；每次「下一步/确认创建」前核对输入框，
  第 3 步输入框不在树上时改核服务端 `defaultParentDirEffective`——D3 已核过输入框显示值与它逐字相等）。

### 12.2 跑了什么、看到什么（全部本会话实跑，命令与输出留档）

- 常驻实例：发布 `%LOCALAPPDATA%\Temp\p5-smoke-run\publish`、端口 **47791**、Mutex
  `Global\engine-gui-winui-p5smoke`、隔离 HOME/TEMP（`%LOCALAPPDATA%\Temp\p5-smoke-run\{home,tmp}`）；
  进程按驱动自记 PID 收尾。**A3 收尾对照过**：profiles/ 新增全部 `p5-smoke-*`、`D:\Project` 无泄漏。
- **标准跑（改回后终轮）`--p5only`：`[P5 段结束] 72 行，过 60，败 0，不覆盖 12`，0 个 `[FAIL]`，exit 0**。
  60 过覆盖设计 A–G 全部断言（含 H 以外全部 ★消失断言、逐字文案、回读核对、守卫）。
- **H 段（想法导入三态与错误四文件）按设计 §5.3 的预授权条款降级「不覆盖」**：点「导入文件」后系统文件
  选择对话框不弹出——三轮实证（置前台 `SetForegroundWindow` 后再点、双探测=类名含 32770 / 标题「打开·Open」、
  20s 等待、失败时枚举本进程顶层窗口），窗口清单只有主窗口 + 两个 IME 辅助窗，诊断日志零异常。
  **这是产品缺陷，不是驱动缺陷**：`Windows.Storage.Pickers`（NativePickers.cs 的 FileOpenPicker，与 P1 的
  FolderPicker 同类）在无包身份的 unpackaged WinAppSDK 发布形态不可用（MS Learn：桌面应用需包身份才能用
  WinRT 选择器）。**上报主会话处置**（候选：换 WinAppSDK 1.6+ 的 `Microsoft.Windows.Storage.Pickers` 或
  Win32 IFileOpenDialog；属产品实现变更，超出冒烟工程师权限）。修复后本段 12 行断言原样可用（探测通过即
  走正式流程）。设计 §5.5 第 2 项（真实鼠标/键盘的导入复验）同样受此缺陷阻塞，一并留待修复后真机执行。
- **全包官方脚本：`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47794`**
  → 独立目录发布 + 隔离 HOME + 全链路（首启向导/列表/详情 I–N/P3/S/P5）。**补记（2026-12-12，冒烟工程师续会话实跑，两轮）：**
  - **终局全绿：第二轮 exit 0**，终行 `smoke-ui 通过：…（含 备注·改绑·重新激活·不可读/项目不存在/引擎不可用）+ … + 技术栈与向导（…）全部成立`；
    P5 段小结 `72 行，过 60，败 0，不覆盖 12，用时 61s`，P5-A3 收尾对照过（profiles/ 只多 p5-smoke-*、`D:\Project` 无本期目录），
    壳按自记 PID 强杀（pid=101596）；工作目录 `E:\Temp\engine-gui-smokeui-20261212-010219`（脚本自清）。
  - **第一轮非全绿（2 项，均在 P2 段、不在 P5）**：同一命令、工作目录 `…-005622`、壳 pid=26872——P5 段同样
    `60 过/0 败/12 不覆盖（62s）`，但 M-6「改绑」红：`DetailRebindBox` 在 `SetValue` 成功（该子项过）与点应用之间被写成
    `…\publish\engine-root\engine\gui\y` + 目标路径的拼接坏值 → 服务端按 `E-ROOT 路径不存在` 拒绝、改绑面板保持展开；
    N-1「不可读态」红是其下游（驱动随后无条件把 `_f2Root` 指向 engine-root-2 并改名该目录，而注册项仍指旧路径，旧目录健在 → 不可读态不出现）。
    当时桌面上有并行独立验收会话的实例在跑（`p3v-final`，端口 47792，壳 PID 105356 全程存活），坏值形态符合 UIA 跨实例串扰/竞态。
  - **判定 = 环境事件，非产品/驱动回归**：① 同一产品代码与同一驱动在更早的同日全量跑 exit 0（23-impl-p4.md §11.7 表第 3 行，
    `[FAIL] 0`、P5 段小结同为 60/0/12）；② P5 改动面不涉及改绑流程（ProjectDetailPage 仅加 Loaded 取待显消息一行，Program.cs:71）；③ 换口重跑（同命令同端口 47794）即全绿。
    两轮日志均以 `tail` 缓冲捕获，第一轮失败清单与第二轮终行逐字留档于会话日志。按 23-impl-p4.md §11.7 的并行事故先例如实登记，不做产品改动。
  - **门禁复验红（2026-12-12 ~01:05，续会话收到门禁输出）与本会话复现（01:13 rerun1，`-Keep`，工作目录
    `E:\Temp\engine-gui-smokeui-20261212-011328`）——同形态、留档**：全包跑在 S 段尾部起异常——
    P3-14（rerun1 一红）/S11 实体卡的矛盾读数（「已消失 仍在树上」）→ app 诊断日志
    `[未处理异常（继续运行）: Layout cycle detected.  Layout could not complete.]`（时序在 S21 引擎不可用恢复之后、P5 段开始处）→
    壳在 P5-C6 与 C7 之间死亡（exit=-1073741189=0xC000027B，WinRT stowed exception；node 子服务随壳被 Job 回收，
    其后 C7 起全部 `127.0.0.1:<端口> 连接拒绝`、「页签未命中：项目 ～ Projects」、P5-D…H 全部「进不了添加页」未执行——门禁 50 项 / rerun1 51 项）。
  - **判定 = 未定因，先登记如实在案**：① 同一代码 00:56 / 01:02 两轮全绿（上方补记）与同日更早 23-impl-p4.md §11.7 全绿，
    崩溃两轮都在并行独立验收会话活跃期（`p3v-final` doc2 实例 00:46 起、doc3 实例 01:25 起）；② 产品代码 00:29 后至 01:30 前零改动
    （mtime 逐一核对），排除本轮引入回归；③ 本驱动窗口查找全为进程级（`OurWindows` 按 `_shellPid` 过滤 EnumWindows，
    tools/smoke-ui/Program.cs），无桌面级搜索误伤他窗。候选机制（未证实，留主会话定夺）：并行驱动的桌面级 UIA 流量把本 app 的
    UI 线程拖入布局环（矛盾读数→布局环→延迟 stowed 崩溃），或并发构建产出不一致发布产物。rerun1 诊断日志在保留目录
    `…-011328\tmp\engine-gui-winui.log`（末行即 Layout cycle）；驱动全量输出在会话日志 `E:\Temp\smoke-gate-rerun1.log`。
  - **全包验证自 01:26 起被并行 WIP 阻断（如实）**：01:18 / 01:29 两批另一会话对共享产品树的大幅在编
    （IncubateWizard(+VM)/DomainsSectionViewModel/ProjectDetailPage/ConfirmDialog/FailureText/EngineApi.Project/ReportPanel/
    MarkdownView(+Render)/FileViewPane/NativeLauncher/DocsSectionViewModel 等，mtime 留档）使树编译不过——干净 obj/bin 重建稳定
    4 错（`AddProjectPage.xaml.cs(27/60) CS1061` + `App.xaml(118) WMC0110 Unknown target type 'vm:SectionBox'` + WMC9999），
    01:13 rerun1 发布成功证明 01:15 前树完好。按纪律不动他会话在编文件；轮询至 **01:55 树复编译（错误数 592→14→0，对方收敛完成）**；
    01:56:22 的验证跑快照又撞上对方持续在编（01:56:58–01:58:20 仍在改 FileViewPane/DocsSection/MarkdownView/DomainsSection/IncubateWizard），
    该轮 S04/S05 领域视图整页不渲染（域卡几何全 0、`Name▲属性不支持`）+ I-8 升级横幅夹具红 = 中途态快照、不作定论；已改用
    「源码安静 10 分钟」判据的看护（最长等 45 分钟）再跑最终全包。**在编会话身份已由 §12.7 确证 = P6 会话的 i18n 迁移
    （15-design-p6.md D-P6-6，主会话 02:08 留档）**——P6 建树期间持续编辑至 ~02:43（本看护 45 分钟窗内未停笔，超时退出）；
    其间 02:48–03:02 一次 `smoke-ui.ps1 -Port 47794` 完整重跑（非本会话发起，壳 76844/工作目录 024826，14 分钟全包后脚本自清，
    其输出不对我可见）；03:07:56 本会话快照跑（二进制 = 对方 ~03:07 源状态，其 03:09:17 仍在改 IncubateWizard(+VM)）——
    I-8/M-7 升级夹具红、P3-18/19/20 文档编辑流程大面积坏（`DocsEditor` 写不进、Cancel 点不动、确认框不出现）+
    **P3-21 处壳再次死亡（其后 47794 连接拒绝）**，计 135 项。01:56 / 03:07 两轮均为 P6 在建态快照，不作定论、不再续跑；
    全包全绿的最终核对须待 P6 迁移落定后的安静窗执行（已按「冒烟断言的边界」上报主会话处置）。
- 没跑的：`tools/smoke.ps1`（按分工归门禁）；英文界面、明暗主题、真实滚轮/Esc/遮罩输入（设计 §5.5/§6
  人工项）；复制 profile 路径的剪贴板核对（设计 §5.6 不覆盖项）。

### 12.3 与设计的出入（冒烟执行面，全部如实登记）

- **G5 断言口径改按既有契约**：设计句面「StacksStateText 文本 = 直接请求 GET /api/stacks 得到的 error」与
  P2 交付、P3-24 已断言过的 `FailureText` 契约冲突（503 → 主文本 = `PageList.EngineDown`「引擎不可用」，
  服务端短句走 SubText——栈列表页 `ShowState` 只传主文本，服务端短句不下屏）。断言按 P3-24 同一口径核对
  主文本 + 去设置链接；服务端短句在栈列表页不下屏这一点随本记录上报（是否要把短句传进副文本由主会话定，
  D-P5-11「503 = 引擎不可用」与现实现同向）。
- **D10 的「idea.md 以填入的想法开头」按「包含」核对**：脚手架实写 `# 想法（孵化种子）\n\n<想法>\n`
  （`lib/scaffold.js:138`），想法在种子标题之后——设计句面与落盘实情不符，意图（想法落 idea.md）不变。
- C13 的 SKILL.md 打开改为树行点击（引导钮点击同效，组内二选一）；C10 确认对话框四元素**先读文案再点确认**
  （点掉再读必然「不在树上」，首轮实施教训）。
- 不覆盖项之外新增一条如实登记：**A3 基线的 profiles/ 现含 `.mimosa`（仓内 gitignore 的钩子状态目录，
  csproj `profiles\**\*` 整目录拷带入闭包）**——A3 的「新增目录都是 p5-smoke-*」按前后差集对照，不受影响；
  设计 §3.3/R-P5-6 已有登记。

### 12.4 冒烟抓获并修复的产品缺陷（修复=本会话实施，均经反向验证）

- **缺陷 1（新栈向导「不填环境变量」流程走不通）**：`StackWizardViewModel.EnvOk` 写成
  `EnvList.Count > 0 && EnvList.All(...)`——`Count > 0` 是错误行可见性条件（v-if="envList.length && !envOk"），
  误并进合法性判定 → 不填环境变量时 Step1Ok 恒假、下一步点不动。Vue 原文是 `envList.every(...)`（空集为真，
  `StackWizardModal.vue:23`），不填环境变量是正常路径。**修复 = `EnvOk => EnvList.All(...)`**（错误行可见性
  的非空条件本就在对话框 `UpdateValidation` 里单独承担）。反向验证：F7（两层全绿分支）先红后绿，
  `tools/smoke-ui` run4/run5（修复前 F7 红：step2 进不去）→ run13 全绿。
- **缺陷 2（放弃确认对话框在 UIA 下偶发不可达并卡死后续段）**：run4 实证 C10 的 ConfirmDialog 弹出后
  主窗口子树查不到（README 与 24-impl §6.2 对「ContentDialog 在不在主窗口子树」两份记录各执一词，两态
  都实测出现过），未点掉的对话框令 F1 的新建栈向导 `ShowAsync` 抛「Only a single ContentDialog can be
  open」（诊断日志留痕）。**修复 = 驱动侧 `FindIdAnyWindow` 双域查找（主窗口后代 + 本进程全部顶层窗口）+
  段首 `CloseStrayDialog` 清场**（清场时大声记 Info，不为遮掩缺陷而静默）。修复后 C10/F 段全绿（run13）。
  「两种 UIA 形态都会出现」这条沉淀建议补进 README「冒烟断言的边界」（归主会话，本会话未改 README）。

### 12.5 反向验证（设计 §5.4 七组；每组「改坏 → 发布 → `--p5only` 全段跑 → 恰好失败在目标行 → 改回读回」）

| 组 | 破坏（临时改坏，已全部改回并逐处 grep 读回） | 实际失败（本会话实跑日志） | 判定 |
|----|----------------------------------------------|------------------------------|------|
| 1 | `AddProjectPage` 构造器加 `SelectMode("manual")` | **恰好 P5-D2 红**（AddWizNameBox/AddWizParentBox 缺、AddRootBox 在）；恢复路径补点模式卡后 D3+ 全绿，`smoke-ui 失败（1 项）` | ✓ |
| 2 | `StackWizardDialog.CreateAsync` 注释 `Hide()` | **恰好 P5-F5 红**（对话框三件仍在、无 toast、未直达详情）；F6 起驱动按预案中止（卡死模态下硬闯只会产生噪声红） | ✓ |
| 3 | `StackDetailPage.OnRegisterClick` 注释 `await LoadAsync()` | **恰好 P5-G3 红**（文件树不出现、未注册三件套不消失）；设计句面逐字命中 | ✓ |
| 4 | `IncubateWizard.InitializeAsync` 注释 `ParentBox.Text = _vm.ParentDir` | **恰好 P5-D3 红**（输入框空 ≠ 回读值）+ 守卫拦住、D4+ 记「未执行」；**`D:\Project` 无泄漏**（`ls -d D:/Project/p5-smoke-*` → 无） | ✓ |
| 5 | `IdeaImport.JsTrim` 去掉 `.Trim('\uFEFF')` | **H 段已按 12.2 降级不覆盖，界面层无从观察**；改在实现者留的纯函数验收工程（`%LOCALAPPDATA%\Temp\p5-impl-work\ideatest`，Link 引真实源文件）跑：**恰好「3 :: 只有 BOM 拒（平移专属回归面）」1 项失败**，改回后 `全部通过`；另经 PowerShell 实测 `[IO.File]::ReadAllText` 对 BOM-only 文件返回 len=0（UI 读路径已剥 BOM，`ReadAllTextAsync` 同源）——界面层对该缺陷天然不敏感，H8d 的 FileEmpty 断言两种实现下都会过，如实登记 | ✓（函数级） |
| 6 | `StackWizardDialog.RefreshNextButton` `_step < 2` → `_step < 3` | **恰好 P5-F3 红**：右钮名=「下一步 →」≠「确认创建」（诊断串逐字命中设计预言） | ✓ |
| 7 | `StackDetailPage` 注释 `_markdown.LinkRequested += OnMarkdownLink` | **恰好 P5-C13/C14/C15 红**（正文不换、LinkEscapes/NotMarkdown 两条消息都没有） | ✓ |

反向验证期间的两次执行事故（如实登记，均已即时纠正）：① rv1b 与 rv1 的实例同端口同 Mutex 重叠 →
二启聚焦无窗口、驱动 30s 超时；② 由此产生的 `SmokeUi.exe` 文件锁令一次驱动构建静默失败（`build | grep` 管
道吞了错误行）、后续两轮跑的是旧二进制——已改为构建输出直达日志、每轮跑前核对 `[FAIL]` 分布与段小结。

### 12.6 全绿口径与遗留

- **「全绿」= 全部已覆盖断言通过（60 过 / 0 败）+ H 段 12 行按设计条款登记不覆盖（产品缺陷已上报）**。
  P5 段行数 72 = 过 60 + 不覆盖 12。
- **官方全包 `smoke-ui.ps1 -Port 47794` 已跑（2026-12-12 续会话，两轮）**：第二轮 exit 0 全绿（P5 段同口径 60/0/12）；
  第一轮 P2 段 M-6/N-1 两红经重跑与同代码同日全量跑佐证判为并行会话 UIA 串扰的环境事件——详见 §12.2 补记，未改产品。
- 遗留给主会话/后续期：① 文件选择器缺陷（12.2，阻塞 H 段与 §5.5 第 2 项）；② G5 的服务端短句是否应下屏
  （12.3）；③ README「冒烟断言的边界」补 ContentDialog 双域形态一条（12.4 缺陷 2 的沉淀）；
  ④ `--p5only` 预写 `defaultParentDir` 与探针 A0b/A0c 同为 D-P5-14 的实装样板，归档备用。

### 12.7 门禁误报证据（P5 实现者转交，2026-12-12 02:0x，主会话指示留档；供 P6 冒烟工程师与 Gate 2 复核）

2026-12-12 门禁两项（dotnet build / check-res-keys）的失败全部来自并发 P6 会话 i18n 迁移（15-design-p6.md D-P6-6）的在建中间态，P5 交付面在三轮构建快照中零错误（时间线与全程证据在 §1.2）。以下为已核实的 v2 校验误报证据，P5 不代改 v2 判定逻辑，留给 P6 调优对照：

- **R8 死键误报两例**（键实际在引用，仍报「工程内零引用」）：`Shell.NavStacks` 被 `Views/NavigationRegistry.cs:32` 与 `:39` 以 TitleKey 字符串字面量引用（`new(StacksTag, "Shell.NavStacks", typeof(StacksPage), …)`）；`AddWiz.FileReadFailed` 被 `Views/Controls/IncubateWizard.xaml.cs:267` 以 `S("AddWiz.FileReadFailed")` 引用。
- **R9 日志行误报一例类**：`FailureText.LogUnexpected(…)` / `FailureText.Panel(…, "…")` 等诊断日志与兜底短句行被当显示串报出（如 `Views/StackWizardDialog.xaml.cs:155`、`Views/StackDetailPage.xaml.cs` 多处）——v2 的豁免是「所在行是 Log( 调用」，匹配不到 `LogUnexpected(`（`Log` 后不是 `(`）；这类行属 D-WN-15.9 的「原文进日志」口径，不是界面串。
- **v1 脚本与纯空白值键的冲突**（门禁时点的失败）：`Common.WideSpace` 按 P6 设计就是纯空白值（`15-design-p6.md:431`，zh=U+3000/en=U+0020），v1 的 `trim()` 空值判据天然容不下；01:56:30 P6 已换 v2，该失败形态随之消失。
- **R5 白名单余项**（收敛中的在建态，非误报）：P5 §2.10 的原生新增键中 8 条（`PageStacks.EnvChip`、`StackWiz.PathPreview`、`StackWiz.ManifestKey`、`StackWiz.ManifestValue`、`StackWiz.AssetTemplatesValue`、`AddWiz.NamePlaceholder`、`AddWiz.ParentPlaceholder`，及 P2/P4 的 `Ops.ReportTitle`、`Pipeline.StageTip`、`Domains.RibTip/RibTipNoDesc/ChildRelation`）仍在 ZH_NATIVE_ONLY 表外（02:0x 快照），P6 按 §2.10 出处补表即应消除。
- v2 脚本失败计数轨迹（P5 会话实跑，`node engine/gui-winui/tools/check-res-keys.mjs`）：01:56 快照 140 条 → 约 02:02 快照 64 条，P6 在建收敛中。

### 12.8 独立验收三阻断项的断言覆盖核对、修复与反向验证（冒烟工程师补，2026-12-12 午）

独立验收报三阻断项：①文件选择器全面失效（清单 H1–H9 全阻断，NativePickers 的 WinRT 选择器 unpackaged 不可用）；②窄窗折行从未生效（清单 F5——AdaptiveTrigger 在本壳从不激活，两处窄态 Setter 从未应用）；③引擎不可用时栈列表页不显示服务端短句（清单 I4；实现记录 §12.3 已登记的偏差）。逐条核对与处置（全部本会话实跑，`--p5only` 隔离实例 47793、发布目录与 home/tmp 每轮新建）：

- **断言覆盖核对**：①选择器：既有 H 段 12 行 + 探针本就覆盖全流程，但自交付以来从未真实执行过（弹不出即降级）——修复后首轮执行即**拦下新修复自身的缺陷**（见下）；另补 **P5-D16**（创建位置 FolderPicker 真弹出 + 取消值不变，验收同根因的另一半）。②窄窗折行：**无既有断言**（D/B 段全在宽窗断言）——补 **P5-D17**（窗宽 720：宽态基线两卡并排 → 模式带上下排）/ **P5-D18**（向导第 1 步两框上下排；窄态下新开添加页[全新构造，验收 F5b 甄别口径]仍上下排；还原宽窗复排两列）。③短句：既有 P5-G5 只断主文本+链接——扩 G5 增「**StacksStateSubText = 直接请求 GET /api/stacks 的服务端短句原文**」（主会话拍板 A 的断言化）。
- **①选择器的修复走了三步**（每步都有实证）：实现者先落 IFileOpenDialog COM 互操作（Win32FileDialog.cs）——**冒烟首轮执行即拦下修复自身缺陷**：[ComImport] coclass 上「new + 强转」在本运行时不触发 CoCreateInstance，QI 直接 E_NOINTERFACE（诊断日志 InvalidCastException 留档，rv1）；改 Type.GetTypeFromCLSID + Activator.CreateInstance 后 **CoCreateInstance 成功但对象 QI 任何对话框接口仍 E_NOINTERFACE**（rv2）——进一步独立探针（%TEMP%/p5-com-probe，五激活策略 + STA 线程 + OleInitialize + .NET Framework 交叉验证 + 双 coclass QI 面探测）证实**这是机器级 COM 类失效**：{DC1C5A9C…}（comdlg32 InprocServer32，注册表正常）激活出的对象连 IUnknown 之外全不暴露，与运行时/线程/调用方无关，应用代码无从修复；第三候选 = 老式 GetOpenFileNameW/SHBrowseForFolderW 纯 P/Invoke（**探针实证对话框真弹出**，见真窗「P5 probe」）——已落地为 Win32FileDialog 最终实现（经典样式对话框，调用方语义零改动）。
- **②选择器对话框对 UIA 不可驱动的机器级发现**：经典对话框在应用内真实弹出（人类可用），但点击的 UIA Invoke 直接抛 E_UNEXPECTED（0x8000FFFF 灾难性故障）、打开的 #32770 不进 UIA 树（独立探针 RAW 枚举 vs UIA 枚举对照）——**本机 UIA 无法驱动任何文件对话框**。D16/H 段因此机器自适应：UIA 可见（健康机器）→ 全量真实断言；不可见（本机）→ RAW Win32 关掉残留模态对话框让应用恢复 → 按 §5.3 条款记「不覆盖」（真实鼠标复验归验收清单，夹具已备于 %LOCALAPPDATA%/Temp/p5-accept-P5/idea/）。此前 rv3/rv4/rv5 三轮「D14 后全树假死」即此机制：模态对话框开着，后续所有 UIA 全部失败。
- **②窄窗折行修复验证**：p5only **D17/D18 全绿**（宽态基线并排 → 720px 上下排；窄态新开页仍上下排；还原复排）。
- **③短句修复验证**：p5only **G5 全绿**（主文本 EngineDown + 副文本 = 服务端短句原文逐字）。
- **反向验证**（p5only 三轮，每轮「改坏 → 发布 → 恰好红在目标行 → 改回 grep 读回」）：
  | 轮 | 破坏 | 实际红 | 判定 |
  |----|------|--------|------|
  | RV1+2 | 两处窗宽切阈值恒真（`wide = true`） | **恰好 P5-D17/P5-D18 两红**（75 行 = 60 过/2 败/13 不覆盖）：窄窗下模式带仍并排 手=(4224,335) 智=(4560,335)、两框 名=(4245,502) 显=(4558,502)、窄态新开页亦并排——正是修复前症状 | ✓ |
  | RV3 | StacksPage 失败态不传 sub | **恰好 P5-G5 一红**（副文本子项），61 过/1 败/13 不覆盖 | ✓ |
  | 选择器 | 本机不可反向（对话框对 UIA 不可驱动，见上）；修复有效性证据 = 探针见真窗 + 验收真实鼠标复验（夹具已备） | — | 本机不可行（如实） |
- **全包官方脚本（47794，三修复全部在位）**：**P6 段 34/34 全绿**（en 通道）；A–N/P3/S01–S22/P5 全绿（P5 段 62 过/0 败/13 不覆盖[机器原因]）；**仅 S26 一项确定性红**——S22–S27 为渲染属性回归会话 2026-12-12 新增的 PrintWindow 像素采样断言（缺陷 5 括注灰字：灰阶 ±14 像素数 ≥550，定标 891/256）：隔离 `--p4only` 复跑同样红（26 过/1 败）——**确定性**；且本轮实测值 = **-1**（采样器有效性哨兵：attempt2「窗=[40,40] 有效行标签矩形不足：<10」、三轮取最大仍 -1）——即 P6 在建态下**实体卡展开区未渲染出可采样内容**（与 03:07 快照跑 S04/S05「领域视图整页不渲染」同族），不是括注变白的定标内失败（被吞定标 256）。S23 同族断言全包跑红但隔离跑**绿**（全包负载下的采样抖动）。S26 归属 P6 迁移 ×「渲染属性回归」修复的接口差异（DomainsSection 域 01:39–01:58 大改），**归属 P6/渲染属性会话处置，冒烟工程师不越界代改**；`--p4only` 可随时复跑取径。
- **未覆盖口径更新**：H1–H9/D16 的不覆盖原因由「选择器缺陷未修」更新为「**修复已落地（经典对话框，人类可用），但本机 COM/UIA 类级失效使对话框对 UIA 不可见不可驱动，UIA 验证在本机不可能**；真实鼠标复验归验收清单」。健康机器上本段断言全量生效（断言体已就位但**未在本机真实执行过**，如实登记）。
