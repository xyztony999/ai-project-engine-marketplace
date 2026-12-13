# engine-gui WinUI3 原生客户端 — 22 第三期（文档中心）实施记录

> 分工：§0–§10「实现」部分由 P3 实现者写（2026-12-11）；§11「冒烟与反向验证」由冒烟工程师补。
> 设计：同目录 `12-design-p3.md`（v1.2），总览 `10-design-overview.md`；前期记录 `01-impl-skeleton.md` /
> `02-impl-pages.md`（§10–§11）/ `21-impl-p2.md`。

## 0. 结论先行

- 文档分区（树 / 阅读 / 全文搜索 / 引用反链 / 就地编辑保存）+ 四个跨期件（`MarkdownView`、`FileViewPane`、
  `DocLinks`、`NativeLauncher`）+ `EngineApi.Docs.cs` 按 `12-design-p3.md` 落地；登记表落「docs」行（末位），
  锚点胶囊两枚变三枚。`dotnet build` 0 警告 0 错误；`check-res-keys` 265 键成对（142(P1)→242(P2)→265，+23）；
  **后端零变更**。
- **本轮隔离实例实机验证（自建 dev 探针，不入仓）跑通文档分区全链路**：树装配、五类块渲染（标题/引用/嵌套与有序
  列表/管道表格/围栏代码/front matter/任务项/HTML 字面/行内样式）、链接四路（相对打开/越界报错/非 .md 警告/
  页内锚点滚动）、搜索（命中/无命中/单字符静默）、反链（两列随文档刷新/条目打开）、编辑保存（含中文引号反斜杠
  表情的逐字回读）、放弃修改确认两路、超限保存 E-DOC-2、空文档态、不可读态。终轮 **73 项断言过 71 败 2**
  （败的两条是探针自身的链接定位问题，见 §8.1，产品侧行为已由相邻断言覆盖）。
- **实施期抓到并修掉 9 个根因**（§5），其中两个是会直接砸到用户脸上的：换文档后第一个块显示成上一篇的旧元素
  （ContentPresenter 回收池不重绑 Content，§5.6，截图取证）；管道表格整个不渲染（Markdig 1.6.0 的
  `TableCell.ColumnIndex` 恒 -1，§5.8）。另有 4 处 Markdig 1.6.0 API 与设计句面的出入（§5.1–§5.4，设计按
  旧版 API 写的成员名，R-3 的编译核对如实兑现了它的预警）。
- **没有做的**：`tools/smoke-ui/Program.cs` 的 P3-xx 断言与反向验证（留给冒烟工程师，同 21-impl-p2.md §0 的分工
  先例；§7 给全量 AutomationId 清单、§8 给 §8.4 三项 UIA 未知的一手结论）；真实滚轮/键盘复验（真机清单）；
  引擎不可用分支（P3-24）未在探针里跑（§1 如实列出）。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q`（终版代码） | `已成功生成。0 个警告 0 个错误` |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs`（仓库根） | `串表键集一致: 265 键成对（zh-CN = en-US，无空值）`，exit 0 |
| Markdig 版本核对 | `curl -s https://api.nuget.org/v3-flatcontainer/markdig/index.json` + 临时反射工程（`%TEMP%/p3-apidump`，net8.0 + Markdig 1.6.0） | 最新稳定 1.6.0（与设计 §1.4 一致，BSD-2-Clause、net8.0 零传递依赖）；成员签名核对结果见 §5.1 |
| 隔离实例实机验证 | 自建 FlaUI/UIA3 探针（`%LOCALAPPDATA%/Temp/p3-patch/driver/`，dev-only 不入仓）；发布到 `%LOCALAPPDATA%/Temp/p3-impl/publish`（未碰标准发布目录）；端口 47792、Mutex `Global\engine-gui-winui-p3-impl`、隔离 HOME/TEMP（`Temp/p3-impl/home|work`）；壳进程按启动时记录的 PID 收 | 终轮 73 项断言过 71 败 2（§8.1）；夹具=F1 随发引擎根 / F2 孵化+激活 / F3 写三篇 / F4 空项目 / F5 删目录，全部经真实端点、落在隔离目录 |

没有跑的（如实）：完整门禁脚本（按分工在冒烟工程师之后由脚本执行）；`smoke.ps1`；`smoke-ui.ps1`（其 P3-xx 断言
尚未入 Program.cs，§11 由冒烟工程师补）；gui `npm test` / `vite build`（后端与 Vue 零改动，门禁脚本会跑）；
引擎不可用分支（P3-24）；真实滚轮 / 键盘 / Esc / 遮罩（§10）。

## 2. 产物清单（全部在 `engine/gui-winui/`，未 commit）

新增：

| 文件 | 内容 |
|------|------|
| `Views/Controls/MarkdownView.xaml(.cs)` | Markdown 渲染面（跨期件）：公开面 = `Markdown`(DP) / `IdPrefix` / `LinkRequested` / `RenderCompleted` / `ScrollToAnchor`；解析 Task.Run + 版本号 + 静态管线 lock 串行 |
| `Views/Controls/MarkdownView.Render.cs` | 渲染半边：Markdig AST → XAML 块（§4 块级/行内映射）+ 锚点滚入视口 |
| `Views/Controls/FileViewPane.xaml(.cs)` | 文件查看面（跨期件）：左树 + 右正文 + 编辑保存 + 未保存保护；接口宿主注入，事件上抛 |
| `ViewModels/DocsSectionViewModel.cs` | 文档分区取数与状态：五端点、序号保护、错误分流、404 出口、快照比对、树分组纯逻辑、`DocsSectionState` |
| `Views/Sections/DocsSection.xaml(.cs)` | 文档分区本体：编排 + 搜索/引用面板 + 链接策略（实现 `IProjectSection`） |
| `Infrastructure/EngineApi.Docs.cs` | 五端点 + 六个 DTO（强契约 record） |
| `Infrastructure/DocLinks.cs` | `resolveDocHref` 逐行平移（静态纯函数，P5 共用一份） |
| `Infrastructure/NativeLauncher.cs` | 外链统一出口（http/https/mailto 白名单 + `IsAllowedScheme` 渲染级过滤复用同一份） |
| `engine/design/engine-gui-winui-native/22-impl-p3.md` | 本记录 |

改动：`EngineGuiWinUI.csproj`（+Markdig 1.6.0，本期唯一新依赖）、`Views/Sections/DetailSectionRegistry.cs`
（落 docs 行）、`Views/AboutPage.xaml.cs`（私有 LaunchAsync 删除，改调 NativeLauncher）、
`Strings/{zh-CN,en-US}/Resources.json`（242 → 265 键，+23）、`README.md`（结构段同步）。
未动：`MainWindow*`、`PageBase`、P2 各分区与复用件、`tools/smoke-ui/Program.cs`。

## 3. 做了什么（按设计章节）

- **§0.1 / D-P3-2 登记与层级**：`DetailSectionRegistry` 末位落 `new("docs", "Docs.Title", "Docs.Title",
  typeof(DocsSection), InAnchorNav: true, "P3")`；分区实现 `IProjectSection`（`SectionId="docs"`、
  `AnchorTarget=Box.TitleElement`）；回放状态 `DocsSectionState(ActivePath, RefsOpen)`——`SetRow` 首个非空行取树，
  恢复 `ActivePath` 时只读重开、`RefsOpen` 展开重取；每次下发比对 `(Active, Stacks)` 快照，变了才重取树且不动
  当前文档/引用面板/编辑框；不可读行只出 `DocsUnreadableText`、不渲染工具条、不发请求（且作废在途结果）；
  文档族 404 → `host.RequestRefresh(ProjectChange.Overview)`、自己不显示任何东西；保存成功只发 `Common.Saved`
  并重读，不上抛 RequestRefresh。
- **D-P3-3 取数**：`EngineApi.Docs.cs` 五方法（`GetDocTreeAsync` / `GetDocRawAsync` / `SaveDocAsync` /
  `SearchDocsAsync` / `GetRefsAsync`），路径参数一律 `Uri.EscapeDataString`；VM 里取树/打开/编辑读/搜索/反链
  五个独立序号 + Alive 判定；错误分流复用 `FailureText.Panel`（503 → 引擎不可用+短句；服务端短句原样；
  非服务端 → `Common.RequestFailed`），保存失败非服务端错误给 `Docs.SaveFailed`；404 单独标记给分区转页面。
- **D-P3-4/5 MarkdownView**：管线只开五个扩展（管道表格 / `UseAutoIdentifiers(GitHub)` / YAML front matter /
  删除线 / 任务列表）；解析 `Task.Run` + 版本号丢弃 + 静态管线 `lock` 串行；块级映射照 §6 表（标题 1–6 带
  `AutomationProperties.HeadingLevel`、一级加分隔线；连续段落合成一个 RichTextBlock；引用块左 3px 强调描边；
  列表两列 Grid + 嵌套递归缩进 16 + 任务项图标不可点；围栏/缩进代码、YAML、HTML 块 = 等宽块；管道表格 =
  描边色网格底 + 实底单元格，列宽按列最长纯文本 ≤12 → Auto MaxWidth=160、否则星号；分隔线；图片=图标+替代
  文字；链接引用定义与空段落不渲染）；行内映射（文本/行内代码等宽/粗体斜体删除线/硬换行/软换行 CJK 规则）；
  链接一律 `Hyperlink` 上抛 `LinkRequested`，协议样式的非白名单目标照字面渲染。
  （实施缺口：`LinkInline` 分支当初漏了这道过滤、可点——独立验收 D8 抓到，§12.1 已修。）
- **D-P3-6 FileViewPane**：`IdPrefix` / `TreeItems`（`FileTreeRow`）/ 树四态 / `ActivePath` / `CanEdit` /
  编辑态四项 / `Content` / `ToolLeading` `ExtraPanels` 双插槽 / `TreeWidth` `ViewMaxHeight`（缺省 300/560）/
  `ConfirmDiscard` + 三文案 / `EnterEdit` `ExitEdit` `ShowEditError` / 四事件；未保存保护三处照设计
  （取消改过才确认且保存失败过也照样确认、切文档先确认、离开页面不拦截）。
- **D-P3-7 搜索与反链**：占位/回车/搜索钮；<2 字符不发请求（Vue 同款静默，R-5 默认）；结果面板计数行 + 命中
  按钮（名称=路径:行号）；搜索失败显示服务端短句（纠错 Vue 的「无命中」）；引用钮选中态换名换样式；两列等宽、
  空列「无」；条目打开并随新文档刷新。
- **D-P3-8 布局**：`SectionBox Prefix="Docs"`；内滚全部 `ScrollView ContentOrientation="Vertical"` +
  `HorizontalScrollBarVisibility="Hidden"`（新 ScrollView 的枚举没有 Disabled，见 §5.7）；状态面四态照 §6 表
  （StatePanel 前缀 DocsTree / DocsState / DocsRefs / DocsSearch）；不可读行 = 文档分区独有。
- **D-P3-9 保存**：`JsonContent.Create` 缺省编码器（纯 ASCII 体）；失败两路都进 `DocsEditBar`、留在编辑态、
  内容不丢；无体积预检。
- **D-P3-10 NativeLauncher**：白名单一处；关于页三链接改调、私有方法删除；打不开静默记日志。
- **§4 文案**：23 键 zh/en 成对逐字（19 个 `Docs.*` 搬运 + `Common.Saved` `Common.Edit` 新增 Common +
  `Docs.SaveFailed` `Docs.Unreadable` 两个客户端键）。

## 4. AutomationId 清单（36 个，冒烟工程师用）

与设计 §7 表逐项一致（`Docs` 前缀；P2 的 `Confirm*` 四个沿用不计）：

- 分区壳（3）：`DocsSection` / `DocsTitle` / `DocsUnreadableText`
- FileViewPane（17）：`DocsToolbar` ｜ 树 `DocsTree` `DocsTreeList` `DocsTreeState` `DocsTreeStateText`
  `DocsTreeSection` `DocsTreeGroup` `DocsTreeItem` ｜ 正文 `DocsContent` `DocsState` `DocsStateText`
  `DocsMarkdown` ｜ 编辑 `DocsEditor` `DocsEditBar` ｜ 按钮 `DocsEditBtn` `DocsSaveBtn` `DocsCancelBtn`
- 分区独有（16）：搜索 `DocsSearchBox` `DocsSearchBtn` `DocsSearchList` `DocsSearchCount` `DocsSearchState`
  `DocsSearchStateText` `DocsSearchHit` ｜ 引用 `DocsRefsBtn` `DocsRefsPanel` `DocsRefsState` `DocsRefsStateText`
  `DocsRefsByHead` `DocsRefsByList` `DocsRefsToHead` `DocsRefsToList` `DocsRefsItem`

在树里的时机（写「上屏/消失」断言前看）：`DocsTreeState(Text)`、`DocsState(Text)`、`DocsSearchState(Text)`
只在对应态出现（加载/空/失败），就绪后整块收起；`DocsMarkdown` 只在阅读态在树上（编辑态被 `DocsEditor` 顶替、
未选文档时被状态面板顶替——折叠子树整块不在树）；`DocsRefsPanel`/`DocsSearchList` 开了才有；`DocsEditBtn` 仅
`CanEdit && 有当前文档 && 非编辑态`；`DocsRefsBtn` 仅选中文档后出现（名称随开合换 `Docs.RefsBtn`/`Docs.HideRefs`）；
`DocsUnreadableText` 仅不可读行，此时 `DocsToolbar`/`DocsTree`/`DocsState` 整块不在树。空引用列的「无」是
`DocsRefsByList`/`DocsRefsToList` 容器里的一个 Text（容器 Id 挂在含 Repeater 与「无」文本的 StackPanel 上，
冒烟按「容器里能读到 Common.None」断言）。

## 5. 实施期修正的根因（隔离实例与编译/反射实证，按类别）

### 5.1 Markdig 1.6.0 API 与设计句面的出入（R-3 编译核对兑现，4 处）

用 `%TEMP%/p3-apidump` 反射工程逐成员核对（设计按 0.x 旧 API 写）：

| 设计句面 | 1.6.0 实际 | 处置 |
|----------|------------|------|
| `UseAutoIdentifier(AutoIdentifierOptions)` | 扩展方法名是复数 `UseAutoIdentifiers`；枚举在 `Markdig.Extensions.AutoIdentifiers`，`GitHub=4`（独立标志，`Default=3` 不含它） | 照实调用 |
| 任务项内联类型 `TaskListInline` | 类型名是 `TaskList`（`Markdig.Extensions.TaskLists`，`Checked` 属性） | 照实匹配 |
| 自动标识经 `TryGetHtmlAttributes(out …)` | `HtmlAttributesExtensions.TryGetAttributes(obj)` 直接返回 `HtmlAttributes`（无则 null） | 照实调用 |
| `TableCell.ColumnIndex` 可作列位 | **恒为 -1**（其 HTML 渲染器才赋值）——按它放单元格会把整张表跳空（§5.8） | 按出现次序推列位 |
| 另核得（未入设计）：`HtmlInline` 的原文属性叫 `Tag`；`HtmlEntityInline` 是独立 `LeafInline`（`Original`/`Transcoded` 两条，不是 LiteralInline 子类）；`AutolinkInline` 用 `IsEmail`（无 `AutolinkType`）；`Table` 没有 `ColumnCount`（用 `ColumnDefinitions.Count`）；`TableColumnAlign`（非 TableAlignment）；`StringLineGroup` 只实现非泛型 `IEnumerable`（按 `Lines` 数组 + `StringLine.Slice` 取行）；`HyperlinkClickEventArgs` 没有 `Handled` | 逐条照实 | 

### 5.2 TextBlockStyle 字阶套不上 RichTextBlock（运行期实证）

设计 §6 的标题样式写「SubtitleTextBlockStyle」「BodyStrongTextBlockStyle」等——这些字阶样式全部
`TargetType=TextBlock`，套到 RichTextBlock 上运行期即抛 `Cannot apply a Style with TargetType
'TextBlock' to an object of type 'RichTextBlock'`（首开文档即崩，隔离实例日志抓获）。修法：
MarkdownView.xaml 就地定义 RichTextBlock 版样式，把字阶取值按值搬过来（Body=14 Regular、BodyStrong=14
SemiBold、Subtitle=20 SemiBold）——观感不变，编译期查不出这类错（TargetType 匹配是运行期检查）。

### 5.3 代码侧 `Resources[key]` 不回退应用级（P2 已知坑的第三次现身）

`UpdateRefsButton` 里 `Resources["QuietButtonStyle"]` 查的是分区自身字典 → 找不到 → 打开文档即抛
`Cannot find a resource with the given key: QuietButtonStyle`（隔离实例日志抓获，整条打开链路中断）。
修法：安静钮基样式查 `Application.Current.Resources`、选中态样式（本控件资源）查 `Resources`——两处各查各的。

### 5.4 新 ScrollView 的滚动条枚举没有 `Disabled`

`HorizontalScrollMode/HorizontalScrollBarVisibility="Disabled"` 在新 `ScrollView` 上编译报
WMC0055（`ScrollingScrollBarVisibility` 只有 Auto/Hidden/Visible）。修法：`ContentOrientation="Vertical"`
本身已关横向滚动，横向滚动条设 `Hidden`。

### 5.5 record 公开属性被 XamlTypeInfo 生成器写入 → CS8852

`FileTreeRow` 用 record（init-only 属性）后，XamlTypeInfo.g.cs 对它逐属性赋值编译失败（它经 UserControl
公开属性 `TreeItems` 进入 XAML 类型面）。修法：改普通类（构造器 + get;set）。`TreeRowVm` 同理改 public。

### 5.6 换文档后第一个块显示成上一篇的旧元素（会砸到用户，截图取证）

现象：点相对链接打开 architecture-choices 后，正文标题仍是旧文档的「渲染样例」（`shot-06.png` 截图）；
保存重开后正文第一屏混着旧列表符号。根因：条目经 `<DataTemplate><ContentPresenter Content="{Binding}"/>
</DataTemplate>` 呈现，WinAppSDK 1.8 的回收池在 ItemsSource 换新后对**第一个**槽位复用的 ContentPresenter
不重绑 Content（旧元素留在槽里，新元素无槽可进）——P2 §5.9 回收池缺陷的同族（那次是跨 Repeater 池崩溃，
这次是单 Repeater 内不重绑）。修法：**不设 ItemTemplate**——条目构建时本来就是 UIElement，ItemsRepeater 对
UIElement 条目原样呈现，无池可复用，残影消失；块级虚拟化行为不变（折叠外的块依旧不实体化，见 §8.1 探明）。
复验：修复后换文档首块即新文档标题（P3-06/17d 断言过）。

### 5.7 其余四处小修正

- 工具条竖排：FileViewPane 的 Toolbar 与 DocsSection 的 ToolLeading 两个 StackPanel 都漏了
  `Orientation="Horizontal"`（截图对照 Vue 修正）。
- `OnHitClick` 顺序缺陷：`HideSearchPanel()` 清空 `_hits` 之后才 `_hits[index].Path`——点击命中必抛
  ArgumentOutOfRangeException（async void 打穿应用，隔离实例日志抓获）。修法：取 path 提前到清空之前。
- Markdown 渲染与全部 async void 入口补 try/catch + `FailureText.LogUnexpected`（此前渲染异常会以
  「未处理异常（继续运行）」打穿应用且无栈）——本轮靠它抓到 §5.6/上一条的栈，也是「失败不得静默」的要求。
- 渲染结果为空（原文非空）记一条诊断日志（区分「空文档」与「异常空」）。

### 5.8 管道表格整个不渲染（§5.1 第 4 条的实害）

列位全按 `ColumnIndex=-1` 被跳过 → 表格 Grid 一个单元格都没挂 → 有序列表与代码块之间直接是空的
（`shot-05b.png` 截图）。修法见 §5.1 第 4 行；修复后表头/单元格文本全部上屏（探针 P3-05b/c 过）。

## 6. 与设计的出入及理由（全部如实登记）

- **A. `ViewMaxHeight`（设计表叫 `MaxHeight`）**：与 `FrameworkElement.MaxHeight` 撞名，UserControl 上无法
  同名新增语义清晰的同名属性；改名并在头注注明。P5 按新名传参（设计 §4.2 的 `MaxHeight=420` →
  `ViewMaxHeight=420`）。
- **B. `DocsSectionViewModel` 只做取数与纯逻辑**：设计 §0.1 列了它，未定分工。现状沿 P2「VM 取数 + 页面装配」
  （ProjectDetailViewModel 同款）：VM 持五端点调用、序号保护、错误分流、快照比对、树分组纯函数与回放状态；
  异步编排与界面装配在分区 code-behind——与周围四个分区的写法一致。
- **C. 公开面新增成员**（都是实现所需、P5 只增不减的冻结面内）：`FileViewPane.ConfirmLoseEditsAsync()`
  （D-P3-6 第 6 条要求搜索命中/反链条目切换前走同一确认，面板必须对外提供这个入口）、`ApplyButtonTexts(...)`
  与 `DiscardDialogTexts`（宿主注入文案，面板不查串表）、`EditTip`（§4.8 的编辑钮提示）、
  `MarkdownView.RenderCompleted`（大文档解析可见期不闪空，H4 的支撑）。
- **D. 新样式多于设计说的「三个」**：全部 BasedOn 既有键、页内作用域（不进 App.xaml）——MarkdownView 8 个
  （含 RichTextBlock 专用版，§5.2 所迫）、FileViewPane 3 个、DocsSection 1 个（`QuietButtonSelectedStyle`，
  引用钮展开态——系统 ToggleButton 的 UIA 形态会绕开既有驱动的 Invoke 降级链，故用 Button 换样式）。
- **E. 行内代码用等宽 `Run`（FontSize 13）**：设计未定字号，取与代码块一致。
- **F. 空引用列的「无」**：渲染成列容器（`DocsRefsByList`/`DocsRefsToList`）内的 TextBlock，与条目 Repeater
  同容器——冒烟「容器里能读到 Common.None」的断言按此落。
- **G. 保存行尾逐字保存（不归一）**：~~与 Vue 一致（textarea 值原样 PUT）。探针里见到的 `\r` 来自 UIA
  ValuePattern 的行尾约定（§8.1），非应用行为。~~ **独立验收推翻了本条的后半句**：`\r` 是应用行为——WinUI
  TextBox 把 `\n`（与 `\r\n`）归一为内部 `\r`，原样保存把用户没碰的行改写成孤立 CR（§12.2 问题二，已修）。
  修正后的口径：编辑框内的归一是平台行为，判 dirty 与保存载荷两个边界做补偿（归一 + 按原文件行尾风格还原），
  保存效果回到「与 Vue textarea 一致」的本意——用户看到/编辑的 `\n` 形态就是落盘形态，未碰的行逐字不变。
- **H. 开工四件事（设计 §14.3）逐条落实**：① 对 P2 实际交付——`SectionBox`/`StatePanel`/`ConfirmDialog`/
  `IProjectSection`/`IDetailSectionHost`/登记表成员名与 Id 规则全部核对一致，无一句对不上；② Markdig 编译核对——
  1.6.0 锁版 + 反射工程逐成员核对（§5.1，设计按旧 API 写的六处成员名全部在编译/运行期实证后修正）；
  ③ §8.4 三项 UIA 未知——全部探明，结论在 §8.1；④ I-4 随动——无需改 Program.cs——P2 冒烟的
  `ExpectedPills()` 按串表自维护且键清单已含 `Docs.Title`
  （Program.cs:1349），`Docs.Title` 入表后自动期望三枚（探针实跑确认三枚：状态与操作｜激活｜文档）。

## 7. 串表增量表（142(P1)→242(P2)→265，+23）

| 原生键 | 来源 | zh | en |
|--------|------|----|----|
| `Docs.Title` | `gui.docs.title`（zh-CN.mjs:222） | 文档 | Docs |
| `Docs.PickDoc` | `gui.docs.pickDoc`（:214） | 左侧选择文档 | Pick a document on the left |
| `Docs.SearchPlaceholder` | `gui.docs.searchPlaceholder`（:223） | 全文搜索（≥2 字符） | Full-text search (≥2 chars) |
| `Docs.SearchBtn` | `gui.docs.searchBtn`（:224） | 搜索 | Search |
| `Docs.RefsBtn` | `gui.docs.refsBtn`（:221） | 引用 | Refs |
| `Docs.HideRefs` | `gui.docs.hideRefs`（:220） | 收起引用 | Hide refs |
| `Docs.RefsTip` | `gui.docs.refsTip`（:225） | 引用本文件 / 被本文件引用（md 相对链接） | Referring files / files referred to (md relative links) |
| `Docs.EditTip` | `gui.docs.editTip`（:226） | 就地编辑保存（白名单内 .md） | Edit in place and save (whitelisted .md) |
| `Docs.NoData` | `gui.docs.noData`（:227） | 无数据 | No data |
| `Docs.RefedBy` | `gui.docs.refedBy`（:228） | 引用本文件（{n1}） | Referring files ({n1}) |
| `Docs.RefsTo` | `gui.docs.refsTo`（:229） | 被本文件引用（{n1}） | Files referred to ({n1}) |
| `Docs.SearchNoHits` | `gui.docs.searchNoHits`（:231） | 无命中 | No hits |
| `Docs.SearchHits` | `gui.docs.searchHits`（:232） | {n1} 个文件命中 | {n1} files matched |
| `Docs.NoDocs` | `gui.docs.noDocs`（:233） | 无文档 | No documents |
| `Docs.LinkEscapes` | `gui.docs.linkEscapes`（:218） | 链接越出项目根：{n1} | Link escapes the project root: {n1} |
| `Docs.NotMarkdown` | `gui.docs.notMarkdown`（:219） | 非 Markdown 文档，未打开：{n1} | Not a Markdown document; not opened: {n1} |
| `Docs.DiscardTitle` | `gui.docs.discardTitle`（:215） | 放弃修改 | Discard changes |
| `Docs.DiscardMsg` | `gui.docs.discardMsg`（:216） | 放弃未保存的修改？ | Discard unsaved changes? |
| `Docs.DiscardBtn` | `gui.docs.discardBtn`（:217） | 放弃 | Discard |
| `Common.Saved`（新增 Common 键） | `gui.common.saved`（:70） | 已保存 | Saved |
| `Common.Edit`（新增 Common 键） | `gui.common.edit`（:86） | 编辑 | Edit |
| `Docs.SaveFailed`（客户端键，ER-04） | 本期新写 | 保存失败——修改还在编辑框里，没有丢失。请重试；如果一直失败，详情见诊断日志。 | Failed to save — your edits are still in the editor. Try again; if it keeps failing, see the diagnostic log. |
| `Docs.Unreadable`（客户端键） | 逐字取 `gui.ops.unreadable`（:14，同 P2 的 Ops/Activate 做法） | 项目仓不可读——检查路径或 doctor 后重试 | Project repo unreadable — check the path or run doctor and retry |

（`Common.Save` `Common.Saving` `Common.Cancel` `Common.Loading` `Common.None` 均已存在，未动；`Common.None`
的 zh/en 值与 `gui.common.none` 逐字一致，核对过。）

## 8. UIA 实测事实（§8.4 三项未知全部探明 + 冒烟工程师必读的三条）

### 8.1 §8.4 三项

1. **RichTextBlock 的文本**：控件自身 `Name` 不可读（空）；`TextPattern` 在 WinAppSDK 1.8 上取不到
   （FlaUI 抛不支持）；**文本经它的子 `Text` 元素暴露，`Name` = 该段文字**——按「后代 Text 聚合」读
   （探针函数已验证）。注意两条：① 块级虚拟化下**视口外的块不实体化、不进 UIA 树**（长文档断言要先滚动，
   本探针用「顶/底/顶三趟合并读」）；② 换文档后 UIA 树里有**短暂残影**（旧渲染的无矩形元素），
   聚合断言务必按 `BoundingRectangle` 非空过滤，否则会读到旧文档文字（P3-06「原链接文字消失」类断言同此）。
2. **Hyperlink**：RichTextBlock 的行内链接**进树**，`ControlType=Hyperlink`，支持 `Invoke`（还有
   LegacyIAccessible）——P3-06~09 可自动化，无需转真实输入。同样受「未实体化不进树 + 残影」影响：
   点击前按名称 + 非空矩形定位（本探针的 ClickLink 即此做法，含分档滚动）。
3. **TextBox ValuePattern**：读、写都可用（与 P2 结论一致）。**注意行尾约定**：应用侧 `\n` 经 UIA 读出是
   `\r`；反向 `SetValue("\n")` 落进 TextBox 会变成 `\r`——冒烟的 P3-16d/17a 逐字比较必须行尾归一
   （`\r`→`\n`）后再比，否则恒败（探针实证：UIA 注入的 `\r` 会被原样保存、服务端回读带 `\r`）。

### 8.2 其余给冒烟的观察

- 消息条文字按「`DetailMsgBar` 子树里 AutomationId=Message 的 Text」读；InfoBar 的图标也带 Name
  （「“成功”图标」），按第一个非空文本读会读错。
- 锚点胶囊点击后分区滚到视口顶附近——分区上沿可能在视口上沿之上约 30px（SectionBox 内距 + 标题行），
  「分区上沿进入窗口」类断言建议按「分区与窗口相交且可见高度足够」判（探针 P3-01b 用 `Top ≥ 窗口Top-4`
  在页面短时可通过、页面变长后偶发，冒烟请用相交判定）。
- 编辑态下内容区被编辑框顶替，`DocsMarkdown` 不在树上——设计 P3-20 的「正文标题没变」只能在退出编辑后断言，
  或改断树中当前项（高亮样式 UIA 读不到，建议退出后读正文）。
- 引用面板空列的「无」在 `DocsRefsToList` 容器**内**（见 §4）。
- 反链有服务端 10 秒缓存（设计 S4）：夹具 PUT 必须排在第一次 `.../refs` 之前。

## 9. 后端变更

**无。** `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/cli`
零条目（本轮实跑核对）。设计 §11 登记的 S1–S5 均未动，客户端侧处理照设计（纯 ASCII 保存体、原样短句、如实
呈现缓存）。

## 10. 留给冒烟工程师与真机验收的项

- **P3-xx 断言与反向验证**：§11 由冒烟工程师按设计 §8 落 Program.cs；§4/§8 是全部输入（36 个 Id、三项 UIA
  未知已探明、四条实操注意）。探针 73 条断言可作为断言面清单参考（探针源码在
  `%LOCALAPPDATA%/Temp/p3-patch/driver/`，临时目录，不入仓）。
- **真实输入复验**（D-WN-19.4 / 设计 §9）：滚轮链接（H2/H3——`ScrollView.VerticalScrollChainMode` 缺省值
  本轮未验证，探针未测滚轮）；对话框 Esc / 回车 / 遮罩点击（G10：遮罩不关=通过，替用户放弃=FAIL）；
  外链真开（D4/D5，冒烟不碰）；文字选中（C8/C3）。
- **引擎不可用分支（P3-24）**：未跑（探针未含 F6 四步）。代码路径与 P2 各分区的 503 分流同源
  （`FailureText.Panel` + StatePanel），风险低，但按纪律如实记为未验证。
- **极端文档**（R-11）：接近 512KB / 数千块的渲染耗时未实测（探针夹具最大 600KB 走的是编辑框，未走渲染）。
- **英文界面**（H5）与明暗主题（C10）未在探针里切换验证；串表 en 值逐字搬运 + 主题键全部经 ThemeResource，
  风险低，如实记为未跑。
- **`ScrollToAnchor` 的视口外远跳**是「估算偏移 + 三拍重试」的近似实现（锚点在视口内时精确）；冒烟夹具文档
  短、全部实体化，不受影响；长文档的远锚点归真机肉眼（D2/D3）。

## 10A. 复核（实现者重入轮，2026-12-11）

本轮是同一 ask 的第二次进场：上一轮已交付 §0–§10 的全部产物。本轮**零代码改动、未起任何实例、未做写操作**，
做的是独立复核与门禁复跑，结论：交付完整、无需要修复的问题。

- **门禁复跑（本轮实跑，命令逐字）**：
  - `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` → `已成功生成。0 个警告 0 个错误`；
  - `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 265 键成对（zh-CN = en-US，无空值）`，exit 0。
- **审计范围（下列文件全部实读）**：`DocsSection.xaml(.cs)`、`DocsSectionViewModel.cs`、`FileViewPane.xaml(.cs)`、
  `MarkdownView.xaml(.cs)`、`MarkdownView.Render.cs`、`EngineApi.Docs.cs`、`DocLinks.cs`、`NativeLauncher.cs`、
  `DetailSectionRegistry.cs`（docs 行在末位、胶囊键 = 标题键 = `Docs.Title`）、`AboutPage.xaml.cs`（NativeLauncher 三处调用、
  私有方法已删）、`Strings/{zh-CN,en-US}/Resources.json`（21 个 `Docs.*` + `Common.Saved`/`Common.Edit` 与
  `engine/gui/src/lang/{zh-CN,en}.mjs` 214–233 行逐字比对一致）、`EngineGuiWinUI.csproj`（Markdig 1.6.0）。
  与 12-design-p3.md §3 决策、§6 控件表、§7 的 36 个 AutomationId 逐项对上；设计的关键行为点逐条核到位：
  不可读分支不发请求（DocsSection.xaml.cs:92-97）、五序号 + Alive 过期丢弃（DocsSectionViewModel.cs:122-227）、
  保存纯 ASCII 体 + 失败两路留编辑态（EngineApi.Docs.cs:61-68 / DocsSectionViewModel.cs:171-195）、
  未保存保护三处（FileViewPane.xaml.cs:277-286、:397-402、:433-443）、链接四路策略（DocsSection.xaml.cs:456-486）、
  软换行 CJK 规则与管道表格列宽（MarkdownView.Render.cs:394-399、:304-335）。
- **依赖件核对（本轮实读）**：P2 交付的 `SectionBox`（`{Prefix}Section`/`{Prefix}Title`）、`StatePanel`
  （`Load`/`Empty`/`Fail`/`State`/`SubText`）、`ConfirmDialog.ConfirmAsync(XamlRoot,…)`、`FailureText.Panel/LogUnexpected`、
  `Services.Api`、`ProjectDetailPage` 的分区状态回放接线（ProjectDetailPage.xaml.cs:145、:330）全部实存，
  签名与 §0.1 的引用一致。
- **P2 冒烟兼容性（本轮实读 tools/smoke-ui/Program.cs:1348-1352）**：`ExpectedPills()` 的键清单已含 `Docs.Title`——
  文档分区登记后自动期望三枚胶囊，无需随动改断言（§6.H ④ 的结论复核成立）。
- **共享文件状态（本轮实读）**：`tools/smoke-ui/Program.cs` 2322 行，尚无 P3-xx 段（分工照旧：断言与反向验证
  归 §11 冒烟工程师）；`engine/INDEX.md` 已有 P3 实施条目；后端零 diff（`git status --porcelain -- engine/gui/server.js
  engine/gui/lib engine/gui/package.json engine/cli engine/gui/src-tauri` 零条目）。
- **本轮没跑的**：全部冒烟（分工 + 并行门禁由脚本执行）、真机操作、引擎不可用分支（P3-24）、真实滚轮 / 键盘 /
  Esc / 遮罩、英文界面与明暗主题切换——沿用 §1 与 §10 的「没有跑的」清单。

## 10B. 复核（实现者再入轮，2026-12-11）

第三次进场：前两轮的交付（§0–§10 实现、§10A 复核）与后续轮（§11 冒烟、§12 验收修复）全部在档。本轮
**零代码改动、未起任何实例、未做写操作**，对现行工作区做完整性复核，结论：P3 交付完整无损，无需要修复的问题。

- **门禁复跑（本轮实跑，命令逐字）**：
  - `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` →
    `已成功生成。0 个警告 0 个错误`；
  - `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 435 键成对（zh-CN = en-US，无空值）`，exit 0
    （314 → 435：并行会话在共享串表追加了后续期次的键；本期 23 键经脚本逐键核对原样在档且 zh/en 成对，
    抽查 `Docs.Title` = 文档/Docs、`Docs.SaveFailed` en 与 §7 表逐字一致）。
- **交付面完整性（本轮实读核对）**：
  - `DetailSectionRegistry.cs:81` docs 行原样（`InAnchorNav: true, "P3"`，标题键 = 胶囊键 = `Docs.Title`）；
  - 36 个 AutomationId 全部在档：XAML 字面 13 枚（DocsSection.xaml）+ `FileViewPane` 的 `p + "…"` 前缀拼接
    （FileViewPane.xaml.cs:132-144）+ 树行三 Id 经 `TreeRowVm` 计算属性 x:Bind（FileViewPane.xaml.cs:276-278、
    FileViewPane.xaml:117/125/138）+ `SectionBox.cs:82-83` 的 `{Prefix}Section/Title` + `MarkdownView` 根
    `{IdPrefix}Markdown`；
  - §11.3 两处冒烟修复原样：`ContentState.Prefix = p`（FileViewPane.xaml.cs:139）、引用两列容器
    `AutomationStackPanel`（DocsSection.xaml:88、:130）；
  - §12 两处验收修复原样：`IsSchemeStyleButDisallowed`（NativeLauncher.cs:22 定义、MarkdownView.Render.cs:449
    渲染过滤、DocsSection.xaml.cs:469 宿主守卫，三处齐）、`NormalizeLf`/`RestoreEndings`/`_crlfSource`
    （FileViewPane.xaml.cs:78、:372-374、:381-395）；
  - 关键行为点：不可读分支不发请求并作废在途（DocsSection.xaml.cs:92-97）、五请求序号 + Alive 过期丢弃
    （DocsSectionViewModel.cs:32-34、:56、:119 起）、AboutPage 三外链经 `NativeLauncher.OpenAsync`
    （AboutPage.xaml.cs:82-86）、`EngineApi.Docs.cs` 五方法与 `DocLinks.Resolve` 静态纯函数在档
    （DocLinks.cs:12）；
  - `tools/smoke-ui/Program.cs` 的 P3 段原样（P3-01…27，117 处 `P3-` 引用）。
- **共享文件与后端（本轮实跑）**：`git status --porcelain -- engine/gui/server.js engine/gui/lib
  engine/gui/package.json engine/cli engine/gui/src-tauri` → 零条目（后端零变更保持）；`engine/INDEX.md` 的
  P3 实施条目已在档（该文件有并行会话的未提交改动，本轮未触碰）；未 commit、未 publish 到任何标准目录。
- **本轮没跑的（如实）**：全套元素级冒烟与反向验证（完整门禁由脚本在本轮之后执行）；真机滚轮 / 键盘 / Esc /
  遮罩 / 外链 / 英文界面 / 明暗主题（沿用 §10 留给真机验收的清单；P3-24 引擎不可用分支已由 §11.2 的
  全量冒烟覆盖，本轮未复跑）。

## 10C. 复核（实现者第四次进场，2026-12-11）

同一 ask 的第四次进场：前几轮的交付（§0–§10 实现、§10A/§10B 复核、§11/§11.8 冒烟、§12 验收修复）全部在档。
本轮**零代码改动、未起任何实例、未做写操作**，对现行工作区做完整性与门禁复核，结论：P3 交付完整无损，
与 §10B 的结论一致，无需要修复的问题。

- **门禁复跑（本轮实跑，命令逐字）**：
  - `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` →
    `已成功生成。0 个警告 0 个错误`；
  - `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 435 键成对（zh-CN = en-US，无空值）`，exit 0
    （并行会话的后续期次键仍为 435，与 §10B 时一致；本期 23 键逐键核对 zh/en 恰好各出现一次、无缺漏，
    抽查 `Docs.Title`=`文档`/`Docs`、`Docs.SaveFailed`/`Common.Saved`/`Common.Edit` zh=en 与 §7 表逐字一致）。
- **交付面完整性（本轮实读核对）**：
  - `DetailSectionRegistry.cs:81` docs 行原样（`InAnchorNav: true, "P3"`，标题键 = 胶囊键 = `Docs.Title`）；
  - `EngineGuiWinUI.csproj:48` Markdig 1.6.0 原样（本期唯一新依赖）；
  - 36 个 AutomationId 全部在档：XAML/代码字面 30 枚 + 组合 6 枚（`DocsTitle` 由 `SectionBox.cs:82-83` 的
    `Prefix+"Title"` 从 `DocsSection.xaml:23` 的 `Prefix="Docs"` 生成；`DocsTreeState(Text)`/`DocsState(Text)` 由
    `FileViewPane.xaml.cs:135/:139` 的 `TreeState.Prefix=p+"Tree"`/`ContentState.Prefix=p` 经 `StatePanel.xaml.cs:84-85`
    拼接；`DocsRefsState(Text)`/`DocsSearchState(Text)` 由 `DocsSection.xaml.cs:44-45` 同路径拼接）——
    与 §4 清单与 §11.3 修复①（`ContentState.Prefix=p` 而非 `p+"State"`）完全一致；
  - §11.3 两处冒烟修复原样：`ContentState.Prefix = p`（FileViewPane.xaml.cs:139）、引用两列容器
    `AutomationStackPanel`（DocsSection.xaml:88、:130）；
  - §12 两处验收修复原样：`IsSchemeStyleButDisallowed` 三处齐（NativeLauncher.cs:22、MarkdownView.Render.cs:449、
    DocsSection.xaml.cs:469 宿主守卫）、行尾补偿五点齐（`NormalizeLf` :372、`RestoreEndings` :374、
    `EditText` getter :381、`IsDirty` 归一比较 :388、`_crlfSource` 记录 :395/:78）；
  - 关键行为点抽核：不可读分支不发请求（DocsSection.xaml.cs:81-94 `row.IsError` → `ShowUnreadable`）、
    回放状态 `DocsSectionState(ActivePath, RefsOpen)`（DocsSectionViewModel.cs:13/:43）、AboutPage 三外链经
    `NativeLauncher.OpenAsync`（AboutPage.xaml.cs:82-86）。
- **冒烟段完整性（本轮实读）**：`tools/smoke-ui/Program.cs` 的 `P3Rows`（:2569）为 P3-01…P3-27 连续 27 行，
  无缺行；`engine/INDEX.md` 的 P3 实施条目在档（:181，含 §11.8 与 27 行断言的记载；该文件有并行会话的
  未提交改动，本轮未触碰）。
- **共享文件与后端（本轮实跑）**：`git status --porcelain -- engine/gui/server.js engine/gui/lib
  engine/gui/package.json engine/cli engine/gui/src-tauri` → 零条目（后端零变更保持）；`engine/gui/src` 与
  `engine/gui/public` 的四个改动文件（startup.html/App.vue/native.js/styles.css）是本轮开场前就存在的
  未提交态（对话起始的 git 快照同款），本轮未触碰。未 commit、未 publish 到任何目录、未起实例。
- **本轮没跑的（如实）**：全套元素级冒烟与反向验证（完整门禁由脚本在本轮之后执行；最近一次全绿是
  §11.8 的 109 项 exit 0，本轮未复跑）；真机滚轮 / 键盘 / Esc / 遮罩 / 外链 / 英文界面 / 明暗主题
  （沿用 §10 的真机清单）。

## 11. 冒烟与反向验证（冒烟工程师，2026-12-11）

### 11.1 交付了什么

- `tools/smoke-ui/Program.cs` 追加 P3 段（`P3Rows` 首轮 = P3-01…P3-24，接在 N 段之后；头注断言面清单同步），
  按设计 §8.3 的 24 条逐条落地；`--p3only` 开关（反向验证专用：预写隔离 `settings.json`
  `onboarded=true` 跳过 A–N 段直接跑 P3，F1 缺失时自行注册）；实例归属守卫 P3-00（设计 §8.1：第一个请求前
  核对 `GET /api/settings` 的 `effectiveRoot` = 本次发布目录的 engine-root）。
- **第二轮补测（独立验收阻断项 D8 与行尾损坏，§11.8）**：`P3Rows` 增至 P3-01…P3-27——P3-25 插在 P3-05 之后、
  P3-26/27 排在 P3-21 之后；F3 夹具扩为五篇（新增 `knowledge/line-endings/index.md` 多行 LF 文件，§11.8）。
- **P2 断言的两处随动**（本期页面变长的连带，不改断言口径只改实现手段）：
  ① `I-4b` 的胶囊枚数从写死 2 改为按串表期望清单自维护（`ExpectedPills()` 同款——文档分区入表后 2 变 3，
  P4 入表自动变 4，不再随动）；② J-7/J-7b/J-7c 的历史尾部核对：P2 时代「滚到底」就是历史贴视口底，P3 的
  文档分区接在历史下面之后，滚到底历史只剩视口顶上一条缝——尾部核对按「已实体化行序列与回读逐字对应、
  收在第 shown 条、下一条不在树上」判（设计 J-7 原话本来就没要求最后一行可见）。
- **夹具按设计 §8.2**：F1 = F 段的 smoke-proj；F2 = 向导孵化 `p3-docs`（隔离 `tmp/p3-inc`，
  `idea="用元素级冒烟驱动验证文档中心的临时项目"`）+ `POST activate {business:"p3-docs", stacks:[]}`
  ——**实跑结果 status=activated**（门禁放行，doctor PASS，设计 §8.2「激活结果不得预设」的实跑记录）；
  F3 = 经 PUT doc 写四篇（service-pool / architecture-choices / design-decisions / business-concepts 渲染样例）
  ——比设计写的「两篇」多两篇，理由：P3-06 与 P3-14 的链接目标文档必须真实存在才能验「正文换成目标文档」
  与反链两列；四篇全是 PUT，排在第一次 `.../refs` 之前（服务端反链 10 秒缓存）；F4 = 手写 `.claude/` 空目录
  注册零文档项目；F5 = 注册后删目录；F6 = 引擎不可用四步（第④步再 PUT 一次 theme 不能省，与 P2 的 N-3 同源）。
  P3-24 最后跑，恢复引擎位置在行内完成。

### 11.2 门禁（实跑命令与结果）

| 检查 | 命令 | 结果 |
|------|------|------|
| 应用构建 | `dotnet build engine/gui-winui -c Release --nologo -v q` | 0 警告 0 错误 |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs`（本轮未动串表，跑通） | 265 键成对，exit 0 |
| 全量元素级冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47794`（与并行门禁错开端口） | **exit 0，106 项断言全过 0 败**（P1–P2 段 82 行 + P3 段 24 行；断言修复轮与反向验证收尾轮各跑一次全绿） |
| 全量元素级冒烟（第二轮补测后） | 同上命令复跑 | **exit 0，109 项断言全过 0 败**（+P3-25/26/27；§11.8 收尾轮实跑） |
| 反向验证运行 | 隔离发布 `%LOCALAPPDATA%/Temp/p3-smoke/pub`、端口 47793、Mutex `Global\engine-gui-winui-p3-smoke`、隔离 HOME/TEMP；代码级弄坏用 build 后换 `EngineGuiWinUI.dll`、XAML 级弄坏整包 publish，跑 `--p3only` | 见 §11.4（20 组，B1–B21 缺 B3）与 §11.8（2 组），22 组全部「恰好红在新增项」，改回后读回全绿 |

没有跑的（如实）：真机滚轮/键盘/Esc/遮罩点击/外链真开/文字选中（§10 的真机清单）；英文界面与明暗主题切换；
P3-21 的可选加做（524,288 个换行触发连接被断的兜底路径）；`--p3only` 下的 P2 段（全量跑覆盖）；B18 弄坏时
P2 段 I-4 的连带红（未实跑全量，按代码读证：`ExpectedPills()` 的键清单含 `Docs.Title`，登记行
`InAnchorNav=false` 后实际胶囊 2 枚、期望 3 枚，I-4 必红——12-design-p3.md §8.2 预期的连带）。

### 11.3 冒烟抓到并修掉的产品缺陷（2 处，都是元素级冒烟才抓得到的）

| # | 缺陷 | 抓它的断言 | 根因与修法 | 反向验证 |
|---|------|-----------|-----------|---------|
| ① | 正文状态面板的 AutomationId 是 `DocsStateState`/`DocsStateStateText`（双 State）——设计 §7 与实现者
   §4 清单声明的是 `DocsState`/`DocsStateText`，引擎不可用态（P3-24）整个断言打空 | P3-24：连续多轮 `DocsStateText` 读到空（dump
   出 `id=DocsStateStateText name=引擎不可用` 定位） | `FileViewPane.AssignIds()` 把 `ContentState.Prefix` 拼成了
   `p + "State"`（StatePanel 自己会再拼 `State`/`StateText`）。修法：`ContentState.Prefix = p`；P5 代入
   `StackDetailFile` 后得到 `StackDetailFileState(Text)`，与设计 §7 的规则一致 | 修复前 P3-24 连续三轮红（runs 2–4）、修复后绿；
   弄坏方向 B17（503 不分流）另行验证了断言本身能红 |
| ② | 引用面板两列容器 `DocsRefsByList`/`DocsRefsToList` 挂在普通 `StackPanel` 上——普通 Panel 没有自动化
   对等项，容器与空列的「无」整个不在 UIA 树（README 布局约定第 8 条的同族坑，实现者 §4 预期的「容器里能读到
   Common.None」断言落空） | P3-14：`TextsUnder("DocsRefsToList")` 返回空 | `DocsSection.xaml` 两列容器改用
   `AutomationStackPanel`（工程里现成的 AutomationContainer 件） | B21：把两个容器临时换回普通 `StackPanel` →
   恰好 P3-14 红（`空列显示「无」 实际=[]`）；改回后绿 |

### 11.4 反向验证（20 组弄坏：B1–B21 缺 B3，每组独立构建独立跑）

弄坏手法全部落在应用代码/登记表/XAML，逐组 build（或 publish）后用隔离实例跑 `--p3only`，记录实际红掉的行；
验证完逐处改回，收尾跑一次全量冒烟确认全绿（§11.2 末行）。「连带」= 断言的夹具数据/前置状态被上一处弄坏
破坏后的诚实级联，全部仍是本期新增行，没有旧行被误伤。

| 弄坏什么（位置） | 实际恰好红的行 | 与设计 §8.5 预期对照 |
|------|------|------|
| B1 树装配丢掉第二个节之后的内容（`BuildTreeData` break） | P3-02；P3-03 起 F2 树相关行连带红（夹具数据被砍），
   **P3-04（F1 树）不受影响照常过** | 设计预期 P3-02 ✓ |
| B2 可编辑判定取反（`ShowMarkdownRaw`） | P3-03/04/16 + P3-17…21（编辑类行连带：编辑钮不存在） | 预期 P3-04/16 ✓（P3-03 按钮面同断言组） |
| B4 管道表格整个不渲染（`AddTable` 提前 return） | 恰好 P3-14 之外的 P3-05（表格格文本、其余块全过） | 预期 P3-05 ✓ |
| B5 链接点击不上抛（`OnMarkdownLink` 提前 return） | 恰好 P3-06/07/08/09 | 预期一致 ✓ |
| B6 搜索命中后不隐藏结果面板（`OnHitClick` 去掉 `HideSearchPanel`） | 恰好 P3-11 | 预期一致 ✓ |
| B7 命中可读名分隔符改「-」（`SearchHitVm.Display`） | P3-10（首条命中名）+ P3-11（按名点不中） | 设计未单列，补做；两行都是新增行 |
| B8 无命中也用命中模板（`ShowSearchHits`） | 恰好 P3-12 | 设计未单列，补做 ✓ |
| B9 不足 2 字符照发请求（`RunSearch` 去掉 guard） | 恰好 P3-13 | 设计未单列，补做 ✓ |
| B10 引用钮切换时不收面板（`OnRefsClick` 去掉 `HideRefsPanel`） | 恰好 P3-15 | 预期一致 ✓ |
| B11 保存时不发 PUT（`SaveDocAsync` 对样例内容直接回成功） | P3-17（服务端回读不等）+ P3-18/19/20
   （「正文是上次保存的内容」类前提连带） | 预期 P3-17 ✓ |
| B12 「取消」不弹确认直接丢弃（`OnCancelClick`） | 恰好 P3-18 + P3-20；**P3-19 不受影响** | 预期「P3-18、P3-20；P3-19
   不受影响」逐字兑现 ✓ |
| B13 确认放弃后不退出编辑态（`OnPaneCancelClick` 按脏态条件退出） | P3-18 + P3-19/20/21 连带（编辑态卡死毁掉
   后续前置） | 预期 P3-18 ✓（连带比设计预期多，如实记） |
| B14 保存失败后清空编辑框（`OnPaneSaveClick` 失败分支） | 恰好 P3-21 | 预期一致 ✓ |
| B15 空文档态文案取错键（`ShowTreeEmpty(S("Docs.PickDoc"))`） | 恰好 P3-22 | 预期一致 ✓ |
| B16 不可读分支照搬 Vue 照常取树（`SetRow` 忽略 IsError） | 恰好 P3-23 | 预期一致 ✓ |
| B17 503 不分流成「引擎不可用」（`DocFailure` 原样短句） | 恰好 P3-24（`DocsStateText` = 服务端 E-ROOT-1 短句 ≠
   引擎不可用） | 预期一致 ✓ |
| B18 锚点胶囊没有带上文档分区（登记行 `InAnchorNav: false`） | 恰好 P3-01（p3only）；P2 I-4 连带红按代码读证（§11.2
   「没有跑的」） | 预期「P3-01，以及 P2 的 I-4」——I-4 未实跑，如实记 |
| B19 引用列标题计数多加一（`RefByHead`） | 恰好 P3-14 | 设计未单列，补做 ✓ |
| B20 没改过也弹确认（`OnCancelClick` 去掉 IsDirty 条件） | 恰好 P3-19（+P3-20 连带：P3-19 卡在编辑态毁掉其前置） | 设计未单列，补做 ✓ |
| B21 引用列容器换回普通 StackPanel（缺自动化对等项） | 恰好 P3-14 | §11.3 缺陷 ② 的本体复验 ✓ |

### 11.5 驱动侧的三处实现修正（本轮 UIA 实测换来的，都有翻车记录）

1. **树行必须单条 Or 查询**：按 `DocsTreeSection/Group/Item` 三个 Id 分三次 `FindAllDescendants` 再拼接，
   得到的是「按种类分组」的序列而不是文档次序（P3-02 连续翻车）；换成一条
   `ByAutomationId("DocsTreeSection").Or(...).Or(...)` 单查询，UIA 子树次序即文档次序。
2. **RichTextBlock 的段落 Text 自带尾 `\n`**：实现者 §8.1 说「子 Text 元素 Name = 该段文字」——实测该文字带
   段尾换行（渲染器逐段 `\n` 收尾），逐字比对前必须 `TrimEnd('\r','\n')`，相邻序号比对同样；「包含」类比对不受影响。
3. **自动收起类消息（成功 4 秒/警告约 4 秒）用「点击后同步轮询」读**：沿用 P2 的独立线程轮询（`CaptureMsg`）
   两次翻车（消息收走了才读到/没读到）；P3 的消息条断言改用点击后同线程轮询（`MsgAfter`），错误类（手动关）
   兜底再直读一次。P2 段的 `CaptureMsg` 未动（其场景点击后服务端往返数秒，线程轮询有窗口）。

### 11.6 滚动与虚拟化的实测事实（写给后续期的冒烟作者）

- **新 ScrollView 的 UIA ScrollPattern**：`SetScrollPercent` 只认 0/100 两档（设 63% 实测仍在 99–100%）；
  `Scroll(增量)` 提供者不响应。页面级滚动只能「顶/底」两跳。
- **历史列表尾部**（J-7 的翻车三连）：滚到底后视口只给历史尾部留 ~64px 缝，尾行实体化不稳定，且视口外的
  已实体化行被虚拟化丢弃后 UIA 子树里残留 **矩形 0~0 的行**——尾部核对按「已实体化行序列与回读对应、收在
  第 shown 条、下一条不在树上」判，矩形可见性只进诊断。
- **文档分区的实体化跟「有效视口」走**：页滚到别处时树顶行/正文头块不实体化、不在 UIA 树——所有树点击前先
  把分区弄回视口（点胶囊「文档」，不行再页滚 0/100），正文多块断言用「页 0/100 × 内容 0/100」四趟采集；
  页内锚点的精确滚动（`StartBringIntoView`）只对已实体化的块生效且「已可见就不动」——样例文档把锚点链接放在
  顶部、目标小节隔十四段填充放在一屏开外，点击前断言标题不在树上、点击后断言上沿进入可视范围。
- **ItemsRepeater 行不可分三次按 Id 查**（§11.5 第 1 条）；**TryInvoke 的真实鼠标兜底在 P3 段禁用**——元素
  矩形过期时 `Click()` 会把真实鼠标点到页面别处（P3-20 连锁翻车一次），P3 段一律 Invoke/SelectionItem，
  失败如实报。
- **Hyperlink 的对等项残留 0~0 矩形影子（P3-25 的翻车）**：滚动/重建后 Hyperlink 元素可以在树上但矩形为空——
  「存在性」类断言（渲染成不可点文字、链接在不在）按名字跨趟收集、**不做矩形过滤**；「点击」类仍按
  名字 + 非空矩形定位（残影不可点）。与 §8.1 第 1 条的「残影按矩形过滤」惯例相反，链接类要反着来。

### 11.7 与设计 §8 的出入（全部如实登记）

- **断言数 24 条与设计一致**；每条的操作与断言面照 §8.3，三处因实测调整：P3-01 的「分区上沿进入可视范围」按
  实现者 §8.2 建议改「相交高度 ≥ 200px」判；P3-02 的「文件项个数」并入「行序列 = 回读」断言（虚拟化下逐趟
  核对）；P3-09 按 §10 的已知近似实现改判「点击前不在树上 → 点击后上屏且上沿进入可视范围」。
- **F3 四篇而非两篇**（§11.1）；**P3-13 前重进一次详情页**——设计次序里 P3-12 已把结果面板打开，「不出现」
  断言需要面板关闭的初始态，回列表再进详情是最短的复位路径（分区回放状态不含搜索词与结果，与设计 §D-P3-2
  第 7 条一致）。
- **消息条断言改同步轮询**（§11.5 第 3 条）；**P3-20 点树里 service-pool 的 index.md**——设计写「NOTICE.md」，
  但 F2 的树里没有 NOTICE.md（那是 F1 的文件），换成同组唯一可定位的 service-pool/index.md，「另一个文件」
  语义不变。
- 其余照设计：确认对话框四元素与钮序（P3-18）、E-DOC-2 错误条逐字比对（P3-21，60 万字符长度复核）、
  引擎不可用分区级（P3-24）、不可读不发请求回读 400（P3-23）、保存逐字回读行尾归一（P3-16/17，实现者 §8.1
  的行尾约定实测成立）。

### 11.8 第二轮补测：独立验收阻断项 D8 与行尾损坏（冒烟工程师，2026-12-11）

验收方指出两个产品缺陷并要求逐条核对现有断言能否抓住、抓不住就补断言并反向验证。实现者的修复已在
`MarkdownView.Render.cs`（LinkInline 分支走 `NativeLauncher.IsSchemeStyleButDisallowed` 过滤）与
`FileViewPane.xaml.cs`（`NormalizeLf`/`RestoreEndings` 补偿两个边界）落盘（§12）——本轮核对断言面、补
断言、对修复本体做反向验证，改回后全量复跑全绿。

**逐条核对结论（现有 24 条断言抓不住这两个缺陷）**：

- **D8（协议样式链接渲染成可点 Hyperlink）**：零覆盖。样例文档没有协议样式链接（P3-05 的渲染块清单里没有
  这一项）；P3-06/07/08/09 点的全部是相对链接与页内锚点；设计 §8.5 的弄坏表也没有「渲染层协议过滤」这一组。
  §12.1「对冒烟断言的影响：零……不自动化」的结论被验收 ask 推翻——按本轮指令补自动化（P3-25）。
- **行尾（误弹确认 + 保存改写行尾）**：没有字节级行尾断言。P3-16/17 都在 `Norm()` 归一口径下比对——归一
  恰好把损坏盖住；P3-19 的「无改动取消」绿在 CR 文件上（P3-17 的 UIA `SetValue` 已把 idea.md 写成 \r——
  §12.2 的分析，本轮照此复核成立），在 LF 文件上抓不住误弹。→ 补 P3-26/27，夹具换成保证 LF 的专用文件。

**补的三条断言**：

- **P3-25（D8）**：样例文档（business-concepts）加一行 `[危险点击](javascript:alert(1))`；断言「任意滚动趟次
  下 DocsMarkdown 子树里没有名为『危险点击』的 Hyperlink（不可点）」+「链接文字以普通文本上屏」。
- **F3 扩为五篇**：新增 `profiles/p3-docs/knowledge/line-endings/index.md`，驱动 PUT 的 content 全 \n
  （服务端按字节落盘 → 磁盘保证多行 LF）。idea.md 不行——它的行尾被 P3-17 注入过 \r，会把两个缺陷掩盖掉。
- **P3-26（误弹）**：打开该文件进编辑、不改任何字点取消：编辑框值 = 回读 raw（行尾归一）；1.2 秒内无
  `ConfirmTitle`；DocsEditor 消失。
- **P3-27（行尾保真）**：同一文件进编辑、一字不改直接保存：服务端回读与保存前的 raw **逐字相等（字节级、
  不归一）**且回读无任何 `\r`——未触碰的行没有被改写。

**断言实现的第一版翻车（新 UIA 事实）**：P3-25 首版按「矩形有效的 Hyperlink」判——弄坏构建上仍然绿。
诊断 dump 显示 DocsMarkdown 下 5 个 Hyperlink（含「危险点击」）**矩形全部为空**（Hyperlink 的自动化对等项
在滚动/重建后残留 0~0 矩形影子，与 §8.1 的「残影按矩形过滤」惯例相反——链接类元素按矩形过滤会漏检）。
改为「四趟滚动扫描（页 0/100 × 内容 0/100）里任意一趟出现名为危险点击的 Hyperlink 即红」（`MdContentScan`，
不滤矩形）后，同一弄坏构建恰好红。该事实已补进 §11.6。

**反向验证（修复本体，每组独立构建独立跑 `--p3only`）**：

| 弄坏什么（位置） | 实际恰好红的行 | 改回后 |
|------|------|------|
| Break-D8：LinkInline 分支的 `IsSchemeStyleButDisallowed` 过滤短路（`if (false && …)`） | **恰好 P3-25**（其余 26 行全过）——首版矩形过滤断言在同一构建上绿（漏检，见上） | 改回过滤 → `--p3only` 27/27 全绿 |
| Break-EOL：`EditText` getter 去掉补偿（`get => Editor.Text`）+ `IsDirty` 去掉行尾归一（直接逐字比较） | **恰好 P3-26 + P3-27**（P3-26 报「未改动却弹了放弃确认」；P3-27 报「回读与原文不等、含 \r」）。P3-16/17/19 仍绿——正是 §12.2 说的「归一口径掩盖」；P3-19 现在也真判 LF 文件（修复后 P3-17 落盘为 LF），若再把 P3-17 的注入史剥掉它也会红，如实记 | 改回补偿 → `--p3only` 27/27 全绿 |

**门禁复跑（本轮实跑，命令逐字）**：`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1
-Port 47794` → **exit 0，109 项断言全过 0 败**（P1–P2 段 82 行 + P3 段 27 行；P3-25/26/27 全绿在列）；
两处弄坏各自的 `--p3only` 运行 exit 1 且失败行如上表。构建 `dotnet build engine/gui-winui -c Release` 0 错误。

### 11.9 复入轮：现行树复核、全量复跑与代表性反向验证重演（冒烟工程师，2026-12-11）

背景：§11/§11.8 与 §12 之后，并行会话在同一驱动上追加了 P4 段（S01–S21）与 P5 段（P5-A1–H9）。本轮**零产品行为改动**
（唯一触碰的应用源码是下文 B15 重演的临时弄坏，已改回并读回确认），做的是现行树复核、门禁与全量复跑、P3 行级证据补强
与本记录的数字勘误。

- **现行树复核（实读）**：`tools/smoke-ui/Program.cs` 的 P3 段原样——`P3Rows` 仍为 P3-01…P3-27 连续 27 行（:2569），
  夹具与断言实现与 §11.1/§11.8 记载一致（P3-25 的「不滤矩形」判定 :2903-2914、LF 行尾夹具 :2585-2588、
  P3-16…21 编辑保存段 :3096 起、P3-24 分区级引擎不可用 :3292 起）；`DetailSectionRegistry.cs:81` docs 行原样
  （`InAnchorNav: true, "P3"`，标题键 = 胶囊键 = `Docs.Title`）。
- **门禁复跑（命令逐字）**：
  - `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` →
    `已成功生成。0 个警告 0 个错误`；
  - `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 435 键成对（zh-CN = en-US，无空值）`，exit 0
    （本期 23 键零改动）。
- **全量元素级冒烟复跑**：`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47794 -Keep`
  （独立发布闭包与隔离 HOME/TEMP 由脚本自建）→ **exit 0**；驱动收尾打印五个断言面「全部成立」的成功总结句
  （文档中心全条目在列）；可见尾段含「P5 段结束：72 行，过 60，败 0，不覆盖 12（H 段——文件选择器不弹，
  24-impl-p5.md §12 同款预授权降级）」与「壳进程已强杀（pid=103244）」。按驱动语义（Program.cs:225-229：
  任一断言失败打印失败项并 exit 1），exit 0 = 全部计入行 0 败（P1–P2 82 + P3 27 + P4 21 + P5 计入 60）。
  **取证瑕疵如实记**：本轮启动命令把脚本输出接了 `tail -80`，P1–P4 段的逐行 [ok] 未落盘——P3 的行级证据由
  下一条的 p3only 复跑补足。
- **P3 行级证据复跑（`--p3only`，同一发布闭包、端口 47796、Mutex `Global\engine-gui-winui-p3-recheck`、隔离 HOME/TEMP）**：
  - 第一次用**全新 HOME**：P3-00 归属守卫与夹具全过（F2 激活 status=activated），27 行全记
    「未执行——回不到列表」、exit 1。**根因（读码定位，非产品缺陷）**：p3only 冷 HOME 下壳首启只渲染启动总览
    （0 项目），P3-01 的 GoList→ListReady 等 F1 卡片 10 秒必超时——驱动的 ListRefreshBtn 点击排在 GoList
    之后（Program.cs:2740-2742），经 API 登记进注册表的项目不刷新不上屏。§11.4 的 20 组反向验证当时跑在共享
    HOME（已含 F1 登记）上，没有暴露这条冷启动路径；全量跑在完全相同构建上全绿佐证非产品问题。**结论如实记为
    驱动夹具次序局限：冷 HOME 跑 p3only 需要预登记过 F1 的 HOME 才能过 P3-01。**
  - 第二次**复用同一 HOME**（注册表已含 F1；tmp 换新目录，避开向导 E-WIZ-1「目标已存在」）：
    **「P3 段结束：27 行，过 27，败 0，用时 60s」**，P3-01…P3-27 逐行 [ok]（含 P3-25/26/27），驱动收尾
    「smoke-ui 通过…全部成立」。
- **代表性反向验证重演（B15，验证 §11.4 的机制在现行树上仍成立——P4/P5 并入驱动与 §12 两处修复之后）**：
  - 弄坏：`Views/Sections/DocsSection.xaml.cs:142` 空态键 `S("Docs.NoDocs")` → `S("Docs.PickDoc")`（B15 原手法）；
    build 0 警 0 错后按 §11.2 记载的手法把 `EngineGuiWinUI.dll` 换进隔离发布闭包（不碰任何标准发布目录）；
  - 结果：**恰好红在 P3-22**——`[FAIL] [P3-22] 进 F4（零文档项目）详情：DocsTreeStateText = Docs.NoDocs……
    空态文本出现 实际=「左侧选择文档」`，「P3 段结束：27 行，过 26，败 1」，驱动 exit 1，其余 26 行全过
    （与 §11.4 B15 行「恰好 P3-22」一致）；
  - 改回：源码复原 → build 0 警 0 错 → 换回 dll → p3only 复跑 **「27 行，过 27，败 0，用时 59s」** exit 0
    （读回确认，驱动收尾「smoke-ui 通过…全部成立」）。
- **本轮其余改动（全是记录/注释维护，零产品行为）**：
  - 本记录内部勘误：§11.4 标题「19 组弄坏」与 §11.2「21 组/23 组」互相不一致且与表格不符——表实有 20 行
    （B1–B21 缺 B3），两处已改为与表格一致（20 组 + §11.8 的 2 组 = 22 组）；
  - `engine/INDEX.md` engine-gui 条目三处「反向验证 21 组」同步改为 22 组（注明 20+2 构成；定点编辑，
    未动并行会话的行）；
  - `tools/smoke-ui/Program.cs` 头注 P3 范围标记「P3-01…P3-24」→「P3-01…P3-27」（注释级，行为零变更）。
- **本轮没跑的（如实）**：§11.4/§11.8 其余 21 组反向验证未重演（记录保持原状，机制由 B15 重演佐证）；
  真机滚轮/键盘/Esc/遮罩点击/外链真开/文字选中、英文界面与明暗主题切换（§10 清单不变）；P3-21 的可选加做
  （524,288 个换行触发连接被断的兜底路径）。

### 11.10 第三轮补测核对：链内图片（徽章）渲染崩溃的断言覆盖与独立反向验证（冒烟工程师，2026-12-12）

验收 ask：链内图片（徽章语法 `[![alt](img)](link)`）渲染抛 ArgumentException、整篇正文静默空白无失败态
（§13 的缺陷）。逐条核对 `tools/smoke-ui/Program.cs` 的结论与处置如下。

- **覆盖审计（修复前 = 零覆盖）**：既有 27 行的夹具文档（渲染样例/服务池/架构抉择/设计抉择/行尾/idea/NOTICE）
  全部不含图片与徽章语法，没有任何断言打开过含链内图片的文档；渲染异常路径也无断言驱动（`DocsTreeState` 等失败态
  断言走的是服务端失败路径，不是渲染异常）——与 §13.1「既有冒烟全绿」的分析一致。**P3-28（实现者按 §13.5 加入，
  P3Rows 24→28 行口径）补上了这两个缺陷面**，逐条核读其断言面：打开 badges/index.md（两枚链内徽章：
  LICENSE 白名单外目标 + README.md 相对目标）断言标题「徽章样例」、图标字形 `\uE8B9`、两枚替代文字、徽章后的
  正文行全部上屏 + `DocsState` 不在树上——崩溃层（渲染报废 = 内容全缺）与静默层（正常路径无失败态）都在断言面内。
- **独立反向验证（实现者 §13.7 跑过一组「弄坏渲染分支」之外，本轮独立再跑三组弄坏 + 基线 + 读回，全部
  `--p3only`、隔离发布 `%LOCALAPPDATA%/Temp/p3-badge-smoke/pub`、端口 47796、Mutex
  `Global\engine-gui-winui-p3-badge`、隔离 HOME/TEMP，按启动记录收壳）**：

  | 轮次 | 构建 | 结果（P3 段） |
  |------|------|------|
  | 绿基线（**冷 HOME**） | 修复态（marker 清单 §13.4 六项全对上；`check-res-keys` 442 键 exit 0；build 0 警 0 错） | **28 行过 28 败 0（60s）exit 0**，P3-28 [ok] 在档；冷 HOME 一次通过——§13.6 的 `if (_p3Only) ClickIdU("ListRefreshBtn");` 竞态修复经此独立验证（§11.9 登记过的冷 HOME 局限由此收敛） |
  | Break-A：图片分支退回 `InlineUIContainer`（marker `target.Add(new Run` 1→0，build 0 错换 dll） | 旧缺陷形态，失败态层在位 | **恰好红 P3-28**（26 过 2 败）：P3-28 的六个子断言全红（标题/两枚替代文字/图标字形/徽章后正文行五项内容 + 「失败态在树上」，DocsStateText = `Docs.RenderFailed` 句）——失败态层在弄坏构建上如期工作；隔离日志两条异常栈与验收证据同形（`[System.ArgumentException] Value does not fall within the expected range @ …InlineCollection.Add ← AddInlineSequence（递归）` + `Markdown 渲染结果为空（原文 181 字符）`）。**连带如实记**：P3-10 一并红一次（DocsSearchList 已上屏、DocsSearchCount 读时 `<不在树上>`）——实现者的弄坏轮（§13.7，27 过 1 败）与两次绿跑均无此条，判读为弄坏构建失败态布局下的读点时序连带，读回升轮复核回绿（见下行），并把读法修成「先等后读」（见本节末） |
  | 读回升（marker 0→1，build 0 错换回 dll） | 修复态 | **28 行过 28 败 0（63s）exit 0**，P3-28 与 P3-10 都回绿 |
  | Break-A+B：再弄坏宿主失败态接线（`OnMarkdownRenderFailed` 不调 `ShowContentFailed`） | 崩溃 + 宿主不切失败态 | **恰好红 P3-28 一行（27 过 1 败）**：内容断言全红 + 「DocsState 在树上」——正文卡在加载态（`ShowContentLoading` 之后无人切换），带加载面板的无内容形态 |
  | Break-C：再弄坏事件层（`RenderAsync` catch 不发 `RenderFailed`/不置 `LastRenderFailed`） | 崩溃 + 事件不上抛（**验收描述的静默空白老形态**：RenderCompleted 把阅读态盖在空控件上） | **恰好红 P3-28 一行（27 过 1 败）**：五项内容断言全红、**「DocsState 不在树上」转绿（通过）**——正文空白且无任何提示，正是验收复现的形态；证明六项内容断言独立抓住这一形态，不依赖失败态可见 |

  三组弄坏全部「恰好红在 P3-28 一行」（Break-A 的 P3-10 连带一次除外，已读回复核），改回后读回全绿。
  弄坏落点：`MarkdownView.Render.cs` 图片分支、`Views/Sections/DocsSection.xaml.cs:211-216` 失败态接线、
  `Views/Controls/MarkdownView.xaml.cs` catch 事件上抛——验证后逐处改回，marker 清单复核
  （`target.Add(new Run`=1、`RenderFailed?.Invoke`=2、`ShowContentFailed(S("Docs.RenderFailed"))`=1、无「反向验证」注释残留）。
- **同步**：Program.cs 头注第三期范围标记「P3-01…P3-27」→「P3-01…P3-28」（P3-28 条目行 §13.5 已加，范围标记未随动——本轮补）；
  `engine/INDEX.md` 的 P3-01~27 字样三处定点更新为 P3-01~28。
- **全量套件（收尾门禁，结果如实、分域归属）**：官方 `smoke-ui.ps1` 三次尝试均被并行会话占用挡下（47794 被并行
  门禁占用 exit 2；第二次脚本的壳因默认 Mutex `Global\engine-gui-winui-smoke-ui` 被并行冒烟会话持有而二启聚焦
  立即退场 exit 1；第三次改 47793 又撞上另一会话占用的手工 node 服务 + P6 新增端口守卫抛未处理异常致壳孤儿
  〔孤儿壳按启动记录的 PID 收掉；47793 的 node 非我方进程，未动〕）→ 改为**驱动直跑等价门禁**（同一断言面、
  同一发布闭包与退出码契约，Windows 风格路径、自 Mutex、端口池内 47796、隔离 HOME/TEMP）。此前两轮直跑各暴露
  一处环境/驱动问题并处置：① 正斜杠 `--tmp` 直跑产生 M-6/N-1 路径分隔符假红（期望=驱动登记串 `C:/…`、
  实际=服务端归一 `C:\…`，非产品问题；官方脚本的 Join-Path 传参无此形态），换 Windows 风格路径后消失；
  ② P3-10 两次偶发「DocsSearchCount=〈不在树上〉」（同构建 p3only 绿跑无此条）→ 该行（我段）读法修正为
  `WaitName` 先等后读（断言语义不变，等的就是 Eq 本来期望的串；同段 P3-12 早已是此读法）。
  **最终门禁轮（03:00）逐段**：A–H 与 I–N **49/49 全绿**、**P3 段 28/28 全绿（61s，含 P3-28 与 P3-10 修正后
  读法）**、S 段 9/21（12 红）、P5 段 47/71（24 红，H 段本轮未按预授权降级而是失败）、P6 段 33 行整段记
  「未执行——前面的段中断，环境不可信」（P5 中断级联，未实际运行）→ 整体 exit 1（69 项 = S 12 + P5 24 + P6 33）。**S/P5/P6 的红全部发生在 P3 段之后，且与 P6 会话的活跃迭代（其自身多轮冒烟、手工实例、共享
  文件与串表改写）时间重叠**——不属 P3 范围，归 P4/P5/P6 的冒烟工程师与实现会话核对（P4 §11.7 与 P5 §12.2
  均有「并行会话串扰环境事件」的同类先例与判例）；我段 28 行与反向验证结论不受影响。收尾后 marker 清单复核
  全对上、`check-res-keys` 442 键 exit 0（实跑）。
- **本轮没跑的（如实）**：§11.4/§11.8/§11.9 的历史组未重演（除 §11.9 的 B15 重演外）；真机项（徽章观感、
  滚轮/Esc/遮罩/外链、英文界面与明暗主题）沿 §10/§13.8 清单；S/P5/P6 段红的归因复跑（属各自期次的冒烟工程师）。

## 12. 独立验收问题修复（实现者，2026-12-11）

独立验收（隔离实例：publish 自 `%LOCALAPPDATA%/Temp/p3v-docs/publish`、端口 47795、Mutex
`Local\engine-gui-verify-P3`、隔离 HOME/TEMP）发现两个必须修的问题，本轮逐条修复（含根因）。
**时序说明**：§11 的 106 项全绿（§11.2）跑在本节修复**之前**的构建上；本节只复跑 build / 串表 / 修复逻辑套件，
全套元素级冒烟的复跑归门禁脚本与冒烟工程师。两处修复都不新增 AutomationId，P3-01…P3-24 的期望值不变
（逐条核对过受影响面，见各问题的「对冒烟断言的影响」）。与冒烟工程师 §11.3 的两处修复
（`ContentState.Prefix`、引用列容器 `AutomationStackPanel`）在同一批文件上无冲突共存（本轮实读核对）。

### 12.1 问题一（D8 违反设计）：非白名单协议链接渲染成可点 Hyperlink，点击后被当相对路径解析

- **现象（验收证据）**：样例文档含 `[危险点击](javascript:alert(1))`；UIA 列出的 9 个 Hyperlink 里
  「危险点击」在列；Invoke 点击后消息条显示「非 Markdown 文档，未打开：profiles/p3-docs/knowledge/
  business-concepts/javascript:alert(1)」——href 被当相对路径解析、给出误导警告（截图 08-jslink-click.png）。
  设计 D-P3-5 第 6 条与 §9 D8 要求这类目标「渲染成普通文字，不可点」，本文 §3 也写明了这一意图。
- **根因**：`MarkdownView.Render.cs` 的 `LinkInline` 分支（修复前 ：446-454）无条件 `new Hyperlink` 并上抛，
  与 `AutolinkInline` 分支（:456-470，正确用 `NativeLauncher.IsAllowedScheme` 过滤）不一致；宿主点击处理器
  （`DocsSection.xaml.cs` `OnMarkdownLink`）随后把非白名单 href 落进相对路径解析分支。
- **修法（3 处）**：
  1. `Infrastructure/NativeLauncher.cs` 新增 `IsSchemeStyleButDisallowed(href)`：带协议样式但协议不在白名单
     → true。**不能直接拿 `IsAllowedScheme` 当「可点否」**——它对无协议目标（相对链接、页内锚点）也返回
     false，直接套用会把相对链接打成普通文字（破坏设计的相对链接策略与 P3-06/07/08）；过滤条件必须是
     「有协议样式且不在白名单」。与 `IsAllowedScheme` 共用同一份白名单（协议口径仍收在这一处）。
  2. `MarkdownView.Render.cs` `LinkInline` 分支：命中该判定改走 `AddInlineSequence` 按普通行内内容渲染
     （链接文字照常显示、粗斜删除线保留，只是不可点）；未命中才建 `Hyperlink`。
  3. `DocsSection.OnMarkdownLink` 加守卫：该判定为真直接 return（渲染层已过滤、正常到不了这里）——防渲染层
     回归，杜绝「当相对路径解析出误导警告」的路径。
- **对冒烟断言的影响**：零。P3-06/07/08/09 走的全部是相对链接与页内锚点（无协议样式，判定为 false 照常可点）；
  24 条断言没有点非白名单协议链接的行（D8 属设计 §9 真机清单，不自动化）。
- **验证**：修复逻辑套件 13 项协议判定全过（见 §12.3）——`javascript:alert(1)` / `file:///` / `vscode:` /
  `ftp:` → 普通文字；`http` / `https` / `mailto` 照常可点；`../design-decisions/index.md`、
  `business-concepts/index.md`、`/CLAUDE.md`、`index.md#section-2`、`#anchor`、空 href 全部照常可点/不炸。
  真机点击复验（含「显示为普通文字、不可点」的肉眼判）归验收员 §9 D8。

### 12.2 问题二：编辑器行尾损坏 + 未改动误弹放弃确认（同一根因）

- **现象（验收证据）**：(a) 多行文档进编辑不改任何字点「取消」，100% 弹「放弃修改/放弃未保存的修改？」
  （UIA `ConfirmTitle` 证实）；单行文档正常直接退出。(b) 把 idea.md 恢复为 80 字节 LF 原文后，真实鼠标进
  编辑框、Ctrl+End 输入「追加行」、点保存，磁盘 hexdump 变为 `# 想法（孵化种子）\r\r一个用来独立验收文档
  中心的临时项目\r追加行`——全文 3 个 CR、0 个 LF、无 CRLF，用户没碰的行全部被改写成孤立 CR。与本文 §6.G
  「保存行尾逐字保存（与 Vue textarea 一致）」相悖（浏览器 textarea 归一为 \n、不改写行尾），也违反设计
  P3-16「编辑框的值与 raw 逐字相等」。
- **根因（一处，两个表象）**：WinUI `TextBox` 把 `\n`（与 `\r\n`）归一为内部 `\r`；`FileViewPane` 在两个边界
  直接使用 `Editor.Text`、未补偿——`IsDirty`（修复前 :368）`string.Equals(Editor.Text, _enterText, Ordinal)`：
  `EnterEdit` 把服务端 LF 原文存入 `_enterText` 并赋给 TextBox，读回已是 `\r` 版本，多行文件未改动也不相等
  （表象 a）；保存取 `Pane.EditText`（修复前 = `Editor.Text` 原样，表象 b）把 `\r` 落盘。**§6.G 的判断被验收
  推翻**：探针里见到的 `\r` 不是「UIA 读侧约定」，而是应用行为（TextBox 归一）——已更正（见 §6.G）。
- **冒烟为何没拦住**：P3-17 经 UIA `SetValue` 注入 `\r`（§8.1 的 UIA 行尾约定），保存后夹具文件行尾已是 CR；
  此后 P3-18…21 进编辑时 `_enterText` 与 `Editor.Text` 同为 `\r` 形态，未改动的比较恰好相等——P3-19 绿在
  CR 文件上，掩盖了 LF 文件上的缺陷（验收方的分析，本轮照此复核成立）。修复后 P3-19 在 LF / CR / CRLF
  文件上都因「归一后相等」而不弹，是按正确理由通过；冒烟工程师 B20（去掉 `IsDirty` 条件）的反向验证手法
  不受影响（弄坏点在 `OnCancelClick`，比 `IsDirty` 更上游）。
- **修法（都在 `FileViewPane.xaml.cs`，比较与保存两个边界补偿）**：
  1. `NormalizeLf`（私有）：`\r\n` → `\n`、孤立 `\r` → `\n`。
  2. `IsDirty`：两侧都 `NormalizeLf` 后逐字比较——未改动（LF / CRLF / 混合行尾）不判「改过」，真改动
     （末尾追加、改单字）仍判得出。
  3. `EditText` getter：`RestoreEndings(NormalizeLf(Editor.Text))`——先归一为 \n，再按进入编辑时的文件行尾
     风格还原（`EnterEdit` 记 `_crlfSource = raw.Contains("\r\n")`）：LF 文件保持 LF、CRLF 文件保持 CRLF、
     混合行尾按 CRLF 归一。保存（`DocsSection.OnPaneSaveClick` 取 `Pane.EditText`）由此拿到补偿后的载荷，
     用户没碰的行不再被改写。
  4. 设计 P3-16「编辑框的值与 raw 逐字相等」的口径不变：TextBox 内部形态必是 \r（平台行为），UIA 读侧按
     §8.1 的约定行尾归一后仍逐字相等；补偿只发生在「判 dirty」与「保存载荷」两个边界，编辑框呈现不变。
- **对冒烟断言的影响**：P3-16/17/18/19/20/21 全部逐条核对过——P3-16 编辑框 UIA 读值路径不变；P3-17 保存
  载荷经归一后与服务端回读在 Norm() 口径下逐字相等（且现在 LF 夹具也成立）；P3-19 不弹从「碰巧相等」变
  「归一相等」；P3-18/20 的「改过」判定不变；P3-21 无行尾、长度断言不变。
- **验证**：修复逻辑套件 8 项行尾用例全过（见 §12.3）。真实鼠标/键盘复验（G2/G4 的真机判）归验收员。

### 12.3 验证记录（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | `已成功生成。0 个警告 0 个错误` |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | `串表键集一致: 314 键成对（zh-CN = en-US，无空值）`，exit 0（265 → 314：并行会话在共享串表追加了后续期次的键；本期 23 键实读核对原样在档，本期零新增） |
| 修复逻辑套件 | `dotnet run --project %LOCALAPPDATA%/Temp/p3-fix-verify/verify.csproj`（临时工程不入仓：逐字复制修复后的 `IsAllowedScheme` / `IsSchemeStyleButDisallowed` / `NormalizeLf`，按 `RestoreEndings(NormalizeLf(Editor.Text))` 管道复刻取值路径，TextBox 归一按「\r\n 与 \n → \r」从强模拟） | 21 项全过，exit 0（13 项协议判定 + 8 项行尾用例，含验收场景 (b) 的整链复现：LF 原文 → TextBox → 保存载荷 = 原文逐字 + 追加行、0 个 \r） |
| **没跑的（如实）** | 全套元素级冒烟复跑（§11.2 的 106 项绿跑在本节修复之前——复跑归门禁脚本与冒烟工程师）；隔离实例 UIA 复验两个修复（点击 javascript 链接、LF 文件编辑保存的真机操作）；真实滚轮/键盘/Esc | — |

套件是「复制源码纯函数 + 模拟」的逻辑验证，不是被编译应用的测试：应用路径的验证 = 上行 build + 冒烟侧复跑；
.URI 语义（`javascript:`/`file:`/`vscode:` 解析为绝对 URI、相对路径与锚点不解析）在本机 .NET 8 上经套件实证。
套件开发过程中修掉自身两处建模错误（先漏了 NormalizeLf 步骤、后把 CR 计数写错为 3），均非被测代码问题。

## 13. 独立验收问题修复（链内图片渲染崩溃）+ 并行写入冲突（实现者，2026-12-12）

> 验收 ask：链内图片（徽章语法 `[![alt](img-url)](link-url)`）渲染时 `InlineUIContainer` 进 `Hyperlink.Inlines`
> 抛 ArgumentException，整篇正文报废且**静默空白、无失败态**——仓库根 README（3587 字节 3 枚徽章）与 88 字节
> 最小样例必现，验收日志两处异常栈；修法要求「链内图片退化为替代文字或图标占位（InlineUIContainer 换 Run）」
> 且「渲染异常应在正文区显示失败态」。本节按两层根因各修一层，并如实登记本轮撞上的并行写入冲突。

### 13.1 根因（两层）

1. **崩溃层**：`MarkdownView.Render.cs` 的 `case LinkInline link when link.IsImage:` 分支无条件
   `target.Add(new InlineUIContainer{Child=new FontIcon…})`。徽章语法让图片成为**链接的孩子**——`case LinkInline`
   分支递归 `AddInlineSequence(link.ToList(), hl.Inlines, …)` 时 target 已是 `Hyperlink.Inlines`，它只收文本元素
   （Run/Span/Bold 等），WinUI 对 `Add(InlineUIContainer)` 抛 `ArgumentException: Value does not fall within the
   expected range` → `BuildBlocks` 整体抛出。顶层图片（`Paragraph.Inlines`）不受影响——所以既有冒烟（P3-05
   渲染样例无图、P3-04 NOTICE.md 无图）全绿，这正是 02-impl-pages.md §10「自动化能过、真实数据下一片空白」的同类。
2. **静默层**：`MarkdownView.xaml.cs RenderAsync` 的 `catch` 只清块集合 + 写日志，`RenderCompleted` 照发——
   宿主 `DocsSection.OnMarkdownRendered` 收到后 `Pane.ShowReading()`，把「阅读态」盖在一块**空控件**上；
   `_renderPending` 复位后无任何失败呈现。且 `ShowMarkdownRaw` 的「同一篇无需重新解析」短路（`_markdown.Markdown == raw`）
   在失败后重开同一篇时直接走短路——空白固化，连重渲染的机会都没有。

### 13.2 修法（两层四处 + 串表 + checker，行号为终态实读）

| # | 位置 | 内容 |
|---|------|------|
| 1 | `Views/Controls/MarkdownView.Render.cs:445-459` | 图片分支图标改用**字形 Run**（`\uE8B9` Picture + Segoe Fluent Icons，14 号）替代 `InlineUIContainer`——Run 在 `Paragraph.Inlines` 与 `Hyperlink.Inlines` 两种目标里都能放，链内图片退化为「图标字形 + 替代文字」且仍随外层 Hyperlink 可点；顶层图片观感不变（图标 + 替代文字）。替代文字照旧 `PlainTextOf(link)`，无替代文字只落图标 |
| 2 | `Views/Controls/MarkdownView.xaml.cs:87/:91` | 新增公开面成员：`RenderFailed` 事件（本轮渲染失败上抛，失败时与 `RenderCompleted` 都发、RenderFailed 在前）+ `LastRenderFailed` 属性（最近一轮渲染是否失败——「同一篇短路」的排除依据）。D-WN-16 冻结规则允许加可选成员，P5 复用不受影响 |
| 3 | `Views/Controls/MarkdownView.xaml.cs:130-160` | `RenderAsync` 重构：解析失败不再「按空文档呈现」——版本 guard 之后置 `LastRenderFailed=true`、发 `RenderFailed`、补发 `RenderCompleted` 收加载态后返回；构建 catch 同样置位 + 发事件（清场逻辑不变）；成功路径 `LastRenderFailed=false` |
| 4 | `Views/Sections/DocsSection.xaml.cs:57/:211-216` | 订阅 `_markdown.RenderFailed` → `OnMarkdownRenderFailed`：`_renderPending` 为真时复位并 `Pane.ShowContentFailed(S("Docs.RenderFailed"))`——正文区换 `DocsState`/`DocsStateText` 失败态（D-P3-8 状态面表的正口径），不再静默留白。异常细节只在日志，界面给人话键 |
| 5 | `Views/Sections/DocsSection.xaml.cs:189/:286` | 「同一篇」短路两处加 `&& !_markdown.LastRenderFailed`（`ShowMarkdownRaw` 与 `OnPaneCancelClick`）——失败篇重开/取消编辑回读走重渲染，不再把「阅读态」盖在空白上 |
| 6 | `Strings/{zh-CN,en-US}/Resources.json:270` | 新键 `Docs.RenderFailed`（zh「渲染失败——这篇文档没有显示出来。请重新打开它；如果一直失败，详情见诊断日志。」/ en 同义）——自写兜底句，句式对齐 `Docs.SaveFailed`（ER-04）；zh 值不在 Vue 字典，按 P6 v2 规则登记 `ZH_NATIVE_ONLY`（`tools/check-res-keys.mjs`，注明出处本节） |

竞态防护：`OnMarkdownRenderFailed` 只在 `_renderPending` 为真时动作（与 `OnMarkdownRendered` 同守卫）——过期渲染
失败不落 UI；`FileViewPane.UpdateContentArea` 的编辑态分支优先级最高，失败态不会覆盖编辑框。

### 13.3 P5 页面的同类隐患（不改，登记）

`Views/StackDetailPage.xaml.cs:326/:420` 的「同一篇短路」与本文同一模式（`_markdown.Markdown == raw`），若栈资产
文档日后出现徽章，P5 页面同样遇到「失败后重开走短路显示空白」。**徽章崩溃本身在共享件 `MarkdownView` 层已修，
P5 直接受益**；短路守卫是 P5 页面自己的三行改动，本 ask 不越期改 P5 文件——登记给 P5 采纳（`&& !_markdown.LastRenderFailed`
两处 + 可选订阅 `RenderFailed`）。

### 13.4 并行写入冲突（如实登记，含证据与时间线）

**开工即发现**：本轮实读四个 P3 文件发现 §12 两处修复消失——`IsSchemeStyleButDisallowed` 在三处（NativeLauncher /
Render / DocsSection）与 `NormalizeLf/RestoreEndings/_crlfSource` 在 FileViewPane 全部 grep 零命中（mtime 2026-12-12
01:29:43-44 一批五文件：NativeLauncher / Render / FileViewPane / DocsSection / VM），而 §11.3 两处修复
（`ContentState.Prefix`、引用列 `AutomationStackPanel`）与 `tools/smoke-ui/Program.cs` 的 P3-25/26/27 原样在档。

**全程时间线**（mtime + 内容核对）：

| 时间（2026-12-12） | 并行会话动作（推断） | 对本期的影响 |
|------|------|------|
| 01:14 | Strings 双语一轮（435→441 键） | 无损害，本期 21 键在档 |
| 01:29:43-44 | 五文件一批重写到「无 §12」的旧态 | **§12 两处修复丢失**（回退） |
| 01:40-01:53 | 向 Render/FileViewPane/NativeLauncher 补回 §12（补丁器把行拼进注释：`_textGroup`/`_crlfSource` 声明并入注释行、FileViewPane `}` 并入注释、缩进大面积损毁——**不编译**）；NativeLauncher 补回干净 | 我以自己上一轮全文快照为基重写 Render/FileViewPane（含并行会话保留的 P5 `ScrollContentToTop` 与 i18n-ignore 注解），NativeLauncher 采其干净版 |
| 01:55-01:58 | 对我已写的 Render/FileViewPane/IncubateWizard/StacksPage 等再各写一轮（加 i18n-ignore 注解 + 个别行拼接） | Render/FileViewPane 逻辑保留；StacksPage catch 内 `FailureText.Panel`/`ShowState` 一度并入注释（CS0168）、IncubateWizard LogUnexpected 重复行（CS0162）——其一随后被并行会话自修（终态 build 0 警 0 错） |
| 02:01/02:04 | DocsSection/VM/MarkdownView.xaml.cs 各写一轮：加 i18n-ignore 注解；02:04 从 stale buffer 回退了我刚落的 §13 接线（RenderFailed 归零），DocsSection LoadRefsAsync 区一度把 `RefByHead.Text`/`FillRefColumn` 等语句并进注释（R8 报 Docs.RefedBy/RefsTo 死键的实因——**运行期引用列会整个不填**） | 我用 perl 快补重放 §13 接线；其 02:04:55 的下一轮自修了 LoadRefsAsync 拼接 |
| 02:09 | Strings 一轮（删了 `Docs.NoData`） | **恢复**该键（设计 §4 的 gui.docs 19 键全搬口径/D-P3-7 第 7 条过渡态），并按 P6 v2 R8 规则挂 `RESERVED`（注明出处） |

**处置与协作方式**：无法识别/联系并行会话——改为「等静默 → 重放 → 立即 build/publish 快照 → 基于快照验证」。
验证发布快照 `%LOCALAPPDATA%/Temp/p3-imgfix/pub`（02:15:53）之后并行会话若再回退源码，**不影响已完成的验证**，
但会影响门禁跑时的树态——门禁跑前请按下面的 marker 清单复核：

```bash
cd engine/gui-winui
grep -c 'target.Add(new Run' Views/Controls/MarkdownView.Render.cs   # =1（徽章修复在）
grep -c 'IsSchemeStyleButDisallowed' Views/Controls/MarkdownView.Render.cs Views/Sections/DocsSection.xaml.cs Infrastructure/NativeLauncher.cs   # =1 1 1
grep -c 'RenderFailed' Views/Sections/DocsSection.xaml.cs Views/Controls/MarkdownView.xaml.cs   # =5 10
grep -c 'NormalizeLf' Views/Controls/FileViewPane.xaml.cs            # =3
grep -c '"Docs.RenderFailed"\|"Docs.NoData"' Strings/zh-CN/Resources.json Strings/en-US/Resources.json  # =2 2
node tools/check-res-keys.mjs                                        # 442 键 14 规则 exit 0
```

**给主会话**：本轮与一个并发会话在同一批文件上往返写了一小时+（01:29-02:09，九批次）。它做了三类事：回退（stale
buffer）、按 §12/§13 重放（带行拼接 bug）、P6 的 i18n-ignore 注解补漏与死键清理（删 `Docs.NoData`）。终态内容与
22-impl-p3.md 的记录一致（本轮逐项核对过），但**建议主会话确认该会话身份并收束**——同一 ask 若还有第二个实例在跑，
门禁期间的任何回退都会让上面的 marker 清单失真。

### 13.5 冒烟断言（P3-28 新增，P3Rows 24→28 行口径 = P3-01…27 + P3-28）

- **夹具**：F3 加第六篇 `profiles/p3-docs/knowledge/badges/index.md`（`P3BadgePath`/`P3BadgeDoc`）——两枚徽章
  `[![License: MIT](…)](LICENSE)`（白名单外目标）与 `[![构建通过](…)](README.md)`（相对 .md 目标）+ 徽章后正文行；
  PUT 仍在第一次 `.../refs` 之前（反链 10 秒缓存纪律）。其余夹具不受影响（P3-10 搜索词「占位」不在新篇里；
  P3-02 行序列按回读运行时计算）。
- **断言行**（`SegP3ReadAndLinks` 段末、P3-09 之后——本行会切走当前文档，不影响 P3-06…09 的链接断言）：打开
  badges 组的 index.md，断言标题「徽章样例」、图片图标字形（`\uE8B9`，在段落文本里）、两枚替代文字、徽章后的
  正文行全部上屏 + `DocsState` 不在树上（不是失败态）。头注断言面清单已同步 P3-28。
- **不点链接**：点 LICENSE 会触发 NotMarkdown 警告（属链接策略断言的既有人格），P3-28 只验渲染。

### 13.6 p3only 的 F1 卡片竞态（本轮实测三连翻车后实修一行，给冒烟工程师）

- **现象**：恢复后复跑三次（c/c2/c3）全部 28 行「未执行——回不到列表」（10-11s 全程）；而同 `Program.cs` 的
  run-a（修复构建）28/28、run-b（弄坏构建）27 过 1 败——**与本期代码无关**。
- **根因**：`p3only` 的 P3-01 流程是 `GoList()`（= ListReady 等 F1 卡片 10 秒）**先于** `ClickIdU("ListRefreshBtn")`；
  列表页不自动轮询（23-impl-p4.md §11 实测），F1 经 API 注册后卡片只在新 overview 回来后上屏——应用首屏 overview
  若在 F1 注册**之前**返回（机器不忙时引擎核心初始化快），卡片永不出现，10 秒超时。完整跑不受影响（A–N 的 F 段
  注册后自己点过刷新）；此前 21+ 次反向验证全过，是因为弄坏构建的编译/发布churn 拖慢了首屏 overview，恰好落在
  注册之后——竞态两侧都见过。
- **修法**：`SegP3FixtureAndTree` 的 P3-01 前加一行 `if (_p3Only) ClickIdU("ListRefreshBtn");`（仅 p3only 生效，
  完整跑零改动；注释注明根因与本节）。修后 c4 一次通过。

### 13.7 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q`（终态源码） | 0 警告 0 错误 |
| 串表 | `node tools/check-res-keys.mjs`（gui-winui 目录下） | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0（441 + `Docs.RenderFailed` + 恢复的 `Docs.NoData`；本轮曾报 96 条——R5 缺 `Docs.RenderFailed` 登记、R8 死键与 R9 缺 i18n-ignore 注解全是并行会话行拼接损坏的回声，其自修 + 本期补登记后归零） |
| 修复构建冒烟 | `dotnet run --project tools/smoke-ui/SmokeUi.csproj -c Release -- --exe …/p3-imgfix/pub/EngineGuiWinUI.exe --port 47793 --mutex Global\engine-gui-winui-p3-imgfix --home …/home --tmp …/tmp --strings … --p3only`（发布快照 02:15:53） | **P3 段 28 行全过 0 败（65s），exit 0**——P3-01…24 + 25/26/27（§12 修复随行验证）+ **P3-28（徽章渲染）** |
| 反向验证 | 图片分支经 `%TEMP%/p3-imgfix/break-badge.js break` 换回 `InlineUIContainer`（旧缺陷形态）→ 重发布 `pub-broken` → 同驱动 `--p3only`（port 47792） | **恰好 P3-28 一行红（27 过 1 败，79s）**，五项内容断言全红 + 「DocsState 不在树上 → 失败态在树上」——**失败态层在弄坏构建上如期工作**（正文不再是静默空白，而是 DocsState/DocsStateText 失败面）；隔离日志复现验收证据：`[System.ArgumentException] Value does not fall within the expected range @ …InlineCollection.Add ← AddInlineSequence …Render.cs:line 438 ← :line 463` + `Markdown 渲染结果为空（原文 181 字符）`（与验收 ask 的两处异常栈同形） |
| 恢复复跑 | `break-badge.js restore`（marker 核对 `target.Add(new Run`=1）→ 重发布 → `--p3only`（port 47793） | **28 行全过 0 败（60s），exit 0**（P3-28 绿在列）——终态源码 = 已验证源码 |
| 后端 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/cli engine/gui/src-tauri` | 零条目（后端零变更保持） |

发布与实例纪律：三次冒烟全部发布到 `%LOCALAPPDATA%/Temp/p3-imgfix/{pub,pub-broken}`（不在标准发布目录）；实例
由驱动 spawn/收（run-a 壳 pid=83708、run-b 壳 pid=92356、run-c4 由驱动按启动记录收），隔离 HOME/TEMP
（home*/tmp* 独立目录）、端口 47793/47792（47790-47796 池内，47794 让给并行门禁）；弄坏/恢复补丁脚本
`break-badge.js` 在临时目录不入仓。

### 13.8 没跑的（如实）

- **全套元素级冒烟**（A–N + P3 + S + P5 一把跑）：本轮六次 `--p3only`（a 绿 / b 弄坏红 / c·c2·c3 竞态未执行 / c4 绿）
  只覆盖 P3 段 28 行；全套复跑归门禁脚本
  与冒烟工程师。P4/P5 段与并行会话对它们文件的多轮改写（StacksPage/IncubateWizard 等）之间的交互未在本轮验证。
- **真机项**：徽章文档的肉眼渲染观感（图标字形对齐、替代文字与链接的点击）、滚轮/Esc/遮罩、英文界面与明暗主题
  下的徽章渲染（字形 Run 走 ThemeResource 无硬编码色，风险低）——沿用 §10 真机清单，叠加本条的徽章场景。
- **失败态的 UIA 直证**：修复构建上无法再触发渲染异常（唯一的已知触发源已被修），失败态层的直接证据来自弄坏
  构建（P3-28 的「失败态在树上」失败项）——修复构建上的失败态路径由代码审阅 + `_renderPending` 守卫分析背书。
- **P5 页面的短路守卫**（13.3）：登记未改，归 P5。
