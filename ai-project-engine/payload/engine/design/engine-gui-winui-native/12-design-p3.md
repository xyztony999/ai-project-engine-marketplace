# engine-gui Windows 原生客户端 — 12 分期设计：P3 文档中心

| 属性 | 值 |
|------|-----|
| 版本 | v1.2（v1.0 初稿；同日自检轮修订为 v1.1：对齐并行会话落盘的 P2 / P5 设计、补附录 A.8 / A.9、修正四处附录错引；同日评审轮修订为 v1.2：不再把「点遮罩 = 取消」写进依赖、I-4 随动改成按名称包含、登记 R-16 / R-17，逐条见文末「修订记录」） |
| **v1.3** | 2026-12-12 | /fix 修订：表格窄列由 `Width="Auto" MaxWidth="160"` 改为固定 `Width=120`——Auto 列按内容度量、单元格换行高度又依赖列宽，滚动虚拟化重测下构成度量反馈环，触发 XAML「Layout cycle detected」布局死循环（Microsoft.UI.Xaml.dll 0xc000027b failfast，用户技术栈阅读器滚动实炸，WER+实例日志双证）；窄列分类规则（≤12 字符）不变，实现 MarkdownView.Render.cs AddTable |
| **v1.4** | 2026-12-13 | /fix 修订：MarkdownView 根由 `ItemsRepeater`+`StackLayout`（块级虚拟化）改为普通 `StackPanel`——虚拟化的高度估算与视口偏移记账在块高参差 + 快速重渲染下不收敛，每轮布局经 `LayoutUpdated` 自请求度量，XAML 250 轮 failfast（0xc000027b）连坐 node 后端；布局环追踪 102 行实证、稳定用例修复前 14/14 崩、修复后 14+ 遍不崩；`TryBringIntoView` 的估算回退随虚拟化一并作废；首开耗时实测进 R-11。详见 fix-2026-12-13-md-layout-cycle.md，实现 MarkdownView.xaml / .Render.cs BuildBlocks |
| 日期 | 2026-12-11 |
| 形态 | 分期设计（第三期）：项目详情页内的「文档」分区——文档树、阅读、全文搜索、引用反链、就地编辑保存；跨期复用件 `MarkdownView`、`FileViewPane`、`NativeLauncher`、`DocLinks`；`EngineApi.Docs.cs`。形式沿第一期「短决策」：决策 + 逐区映射 + 验收清单 |
| 上位文档 | 同目录 `10-design-overview.md`（D-WN-12~22：导航骨架与共享约定，**以它为准**）；`00-roadmap.md` §4（P3 范围与 Markdown 选型要点） |
| 输入 | 本期 ask；`engine/gui-winui/README.md`「布局约定」「冒烟断言的边界」；`02-impl-pages.md` §10–§11；Vue `DocsSection.vue` `DetailView.vue` `StackDetailView.vue` `lang/zh-CN.mjs` `lang/en.mjs`；服务端 `server.js` `lib/docs.js` `lib/doccenter.js` `lib/md.js` `engine/cli/lib/lang/*`；原生工程接入点；本轮隔离实例实跑的端点取证（§1.2，原始输出摘录见附录 A）；并行会话的 `11-design-p2.md`（P2 设计，本轮写作过程中落盘，自检轮对齐）与 `14-design-p5.md`（P5 设计对 `FileViewPane` 的要求） |
| 决策编号 | D-P3-1 ~ D-P3-12。D-WN 连续编号由总体设计声明为该文件唯一事实源（`10-design-overview.md:9`），分期设计不占号，本期用期次前缀 |
| 依赖 | P2 交付的详情页壳、分区契约与复用件。**本轮开始实读时同目录还没有 P2 的设计文档**；写初稿的过程中并行会话落盘了 `11-design-p2.md`，自检轮已按它对齐分区契约（`IProjectSection` / `IDetailSectionHost`）、`SectionBox` `StatePanel` `ConfirmDialog` 的成员名与 AutomationId 规则。P2 的实施记录仍然不存在，成员签名以 P2 实际交付为准（R-1） |
| 本轮改动 | 只写本文档。未改任何代码、串表、脚本；未构建、未发布、未跑冒烟；为取证起过隔离的 node 服务实例（§13），全部按自己记下的 PID 收掉 |
| 后端 | 零变更、零申请。本轮实跑发现四处服务端既有缺陷，登记在「后端变更」节供拍板，均不构成 P3 改服务端的理由 |

## 0. 怎么用这份文档

- **实施者**：按 §3 决策 → §4 文案 → §5 接口 → §6 控件与布局 → §7 AutomationId → §8 冒烟 的次序做；§9 是给你自测用的真机清单。开工前按 D-WN-21.4 读完 README 两节、`02-impl-pages.md` §10–§11、总体设计 §2 与 §4、P2 的设计文档与实施记录（D-WN-21.1 规定 P3 在 P2 之后串行开工）。本文写到的行号都是本轮实读到的位置，代码改动后以实读为准。
- **验收员**：只看 §9。每条都可观察、可判定，写了怎么判、判不过算什么。
- **引用并行会话的设计文档时只引节号与成员名、不引行号**：`11-design-p2.md`（P2 设计）与 `14-design-p5.md`（P5 设计）在本文落笔期间一直被各自的作者修改，行号对不上（R-15）；本文里的「P2 设计 §x」「P5 设计 §x」都按节号找。代码与 Vue、服务端、原生工程的引用仍是 `路径:行号`，都是本轮实读到的位置。
- **与总体设计的关系**：导航骨架、命名、分区契约一律沿用 `10-design-overview.md`。本文与它的差异集中在 §10 末尾的「与总体设计的差异」小节；需要用户或主会话拍板的集中在 §12。
- **设计方法与槽位落点**：按 `.claude/skills/design/SKILL.md` 的第 0 步，本仓没有激活 profile，槽位一律落引擎仓实际路径——归档路径就是本文（ask 指定，不占 `{ws.architecture}` 等业务系统槽位）；`{ws.index}` 对应 `engine/INDEX.md` 的条目追加**未做**（该文件有别的会话的未提交改动，且不在本 ask 交付面内，留给主会话，见 §14）；SKILL.md「领域视图同步」一步不适用（无激活 profile，本文不改领域文档）。

### 0.1 依赖的前期交付件与本期新增的跨期件

| 类别 | 件 | 本文怎么用 |
|------|----|------------|
| 依赖 P2 | `ProjectDetailPage`；登记表与分区契约 `Views/Sections/DetailSectionRegistry.cs`（`IProjectSection`：`SectionId` `AnchorTarget` `Init` `SetRow` `CaptureState`；`IDetailSectionHost`：`ShowMsg` `RequestRefresh`） | 文档分区是详情页里最后一个分区；P2 的登记表设计里已给它留了一行，本期落成正式登记。成员名照 P2 设计 §1.7（分区契约） |
| 依赖 P2 | `SectionBox`（`Prefix` `Title` `Tools` `Content`）、`StatePanel`（`Prefix` `State` `Text` `SubText`）、`ConfirmDialog` 二选形态、消息条上提 | 分区外壳、四态面板、放弃修改确认、保存成功 / 链接提示。成员名照 P2 设计 §4.10（跨期复用件） |
| 依赖 P2 | `EngineApi` 已改 `partial`（D-WN-18.1） | 本期加 `Infrastructure/EngineApi.Docs.cs` |
| 依赖 P2 | 冒烟驱动里 P2 追加的辅助函数 `ClickCard` `SetValue` `WaitGone` `Http`（P2-26）与串表键 `Common.RequestFailed` | 本期断言直接用，不重复写（P2 设计 §5.4 与 §2.3） |
| **本期新增** | `MarkdownView`（`Views/Controls/MarkdownView.xaml(.cs)` + `MarkdownView.Render.cs`） | 文档正文渲染；P5 栈文件查看直接用 |
| **本期新增** | `FileViewPane`（`Views/Controls/FileViewPane.xaml(.cs)`） | 左树 + 右内容 + 编辑保存；P5 栈资产文件查看直接用 |
| **本期新增** | `NativeLauncher`（`Infrastructure/NativeLauncher.cs`） | 外链统一出口；关于页的私有方法提炼进来，关于页改调它 |
| **本期新增** | `DocLinks`（`Infrastructure/DocLinks.cs`，一个静态纯函数 `Resolve`） | 相对链接解析成项目根相对路径；文档分区与 P5 的栈详情页共用这一份（D-P3-5 第 7 条） |
| **本期新增** | `DocsSection`（`Views/Sections/DocsSection.xaml(.cs)`）、`DocsSectionViewModel`（`ViewModels/DocsSectionViewModel.cs`） | 分区本体 |

## 1. 实读基线

### 1.1 Vue 文档分区（信息架构与文案的事实源）

| 面 | 事实 | 证据 |
|----|------|------|
| 位置 | 详情页纵向堆叠的最后一个分区；锚点胶囊第四枚「文档」滚到它 | `DetailView.vue:152-157`（`:157` 是 `<DocsSection>`）、`DetailView.vue:108-111` |
| 自上而下 | 标题 → 工具条 → 引用面板（展开时）→ 搜索结果（有结果时）→ 两栏（树 300px + 正文） | `DocsSection.vue:198-262` |
| 工具条 | 搜索框（占位「全文搜索（≥2 字符）」，回车即搜）+「搜索」；选中文档后出现「引用」/「收起引用」；非编辑且文档可编辑时出现「编辑」；编辑态换成「保存」/「保存中…」+「取消」 | `DocsSection.vue:200-213` |
| 引用面板 | 两列：「引用本文件（n）」列 `refedBy`、「被本文件引用（n）」列 `refs`；空列显示「无」；条目点击打开该文档 | `DocsSection.vue:214-229` |
| 搜索结果 | 计数行（「无命中」或「{n1} 个文件命中」）+ 命中条目（`path:line` + 单行片段）；点击条目清空结果并打开文档 | `DocsSection.vue:230-239`、`:109-112` |
| 文档树 | 三层平铺：节标题（服务端给）→ 组（目录路径，根目录文件不显示组）→ 文件项（只显示文件名，提示为完整路径，当前文档高亮） | `DocsSection.vue:241-253`、分组函数 `:33-42` |
| 状态 | 树：加载中 / 错误短句 / 「无文档」；正文未选文档时「左侧选择文档」；打开失败时正文显示错误短句 | `DocsSection.vue:242-244`、`:13`、`:54-57` |
| 高度 | 树与正文各自限高 560px 内滚；引用面板限高 220px；搜索结果限高 200px；编辑框最小高 320px | `styles.css:308`、`:315`、`:659`、`:301`、`:391` |
| 分区数据来源 | 只吃一个 `project`（总览行），自己取数；挂载时取一次树 | `DocsSection.vue:9`、`:30` |
| 写后 | 保存成功发「已保存」消息并重读当前文档；**不上抛**刷新事件 | `DocsSection.vue:83-85` |

### 1.2 服务端契约与真实载荷（本轮隔离实例实跑）

统一口径不变：项目类端点经 `projectAction` 包裹，成功 `{ok:true,result}`，失败 `{ok:false,error}` 带状态码（`server.js:184-202`）；项目 id 正则 `[0-9a-f]+`。下表的「实跑」列是本轮在隔离实例上取到的真实返回，不是从代码推的。

| 端点（`server.js` 行） | 请求 | 成功载荷 `result` | 实跑样例 |
|----|----|----|----|
| `GET .../{id}/docs`（:321） | 无 | `{active, sections:[{title, files:[...]}]}`（`lib/docs.js:61-90`） | 未激活的孵化项目：`{"active":"","sections":[{"title":"引擎手册（engine/）","files":["CLAUDE.md"]}]}`；激活后两节，第二节标题 `p3-docs（业务·激活）`、10 个文件 |
| `GET .../{id}/doc?path=&raw=1`（:322） | `path` 项目根相对路径，`raw=1` | `{path, title, raw, editable}`（`lib/docs.js:119`） | `{"path":"profiles/p3-docs/workspace/00-architecture/idea.md","title":"idea","raw":"# 想法（孵化种子）\n\n一个用来验证文档中心的临时项目\n","editable":true}` |
| `PUT .../{id}/doc`（:581） | `{path, content}` | `{path, bytes}`（`lib/docs.js:143`）；成功后记史 `doc-edit` | `{"path":"profiles/p3-docs/workspace/c.md","bytes":12}` |
| `GET .../{id}/search?q=`（:329） | `q` 至少 2 字符 | `{query, hits:[{path,line,snippet}], truncated}`，每文件只取首个命中，最多 100 条（`lib/docs.js:195-204`） | 8 条命中、`"truncated":false`；造到 101 个文件时 `hits` 100 条、`"truncated":true` |
| `GET .../{id}/refs?path=`（:331） | `path` 项目根相对 `.md` 路径 | `{path, refs:[...], refedBy:[...]}`（`lib/doccenter.js:327-336`） | `{"path":"…/knowledge/design-decisions/index.md","refs":["…/business-concepts/index.md","…/workspace/00-architecture/idea.md"],"refedBy":[]}` |
| `GET .../{id}/index-board`（:323） | 无 | `{active, boards:[{title, path, pipeline, reference, modules}]}`（`lib/docs.js:146-178`） | 一块板：`"title":"profiles/p3-docs 工作区 INDEX"`（标题模板是 `profiles/{n1} 工作区 INDEX`，英文 `profiles/{n1} workspace INDEX`，`engine/cli/lib/lang/zh-CN.js:337`、`engine/cli/lib/lang/en.js:337`）。**P3 不消费**，见 D-P3-1 |

服务端行为里直接影响客户端设计的几条（全部实跑确认，样例见附录 A）：

1. **反链有 10 秒进程内缓存**（`lib/doccenter.js:326`、`:289-290`）：先取过一次反链、再保存一篇带新链接的文档，立刻再取仍是旧值，10.5 秒后才更新。
2. **请求体超过 1<<20 个 UTF-16 码元时服务端直接断开连接**（`server.js:130` 的 `req.destroy()`），客户端拿到的是连接错误而不是错误短句。内容在 512KB 上限之内也可能触发：524,288 个换行符的文档，JSON 转义后请求体 1,048,634 码元。
3. **服务端按 TCP 分块逐块解码请求体**（`server.js:127-131` 的 `data += c`）：原始 UTF-8 请求体里一个 300,000 字节的纯中文文档，保存后回读出现 7 个 U+FFFD、多出 4 个字符；同一内容改成 `\uXXXX` 转义的纯 ASCII 请求体则逐字相等。Vue 客户端发的正是原始 UTF-8（`api.js:4-7`）。
4. **`PUT .../doc` 是同族里唯一不调 `getCore()` 的路由**（`server.js:581`，对照 `:321` `:322` `:329` `:331`）：服务进程冷启动后第一个文档族请求若是它，返回 500「Cannot read properties of null (reading 'validateRoot')」；先调过任一 `getCore()` 路由后恢复正常。引擎不可用时读全部 503，它却仍能写成功。
5. **读侧的「只收 .md」「文件过大」「搜索词太短」是没有错误码的普通错误，落 500**；写侧 `E-DOC` 系才落 400（`server.js:198-199`）。文件不存在时返回的是 Node 原始的 `ENOENT: no such file or directory, stat '<绝对路径>'`。
6. **树的范围与搜索的范围不同**：树只列根 `README.md` `CLAUDE.md`、`engine/**` 与激活链上的 profile（`lib/docs.js:69-87`）；搜索扫根两文件 + `engine/**` + 整个 `profiles/**`（`:185-189`）。搜索可能命中树里没有的文件。两边都**不扫 `.claude/`**（收集函数跳过点目录与 `node_modules`，`lib/docs.js:27`）：带栈孵化的项目，栈的文件（agent、规则、技能）被挂在 `.claude/` 下，项目的 `profiles/` 里只有业务 profile，所以树里没有栈那一节，搜索也搜不到这些文件（实跑，附录 A.9）。节标题有三种形态：`引擎手册（engine/）`、`<业务>（业务·激活）`、`<栈>（技术栈·链内）`；第三种只在项目自己的 `profiles/<栈>/` 下有 `.md` 时出现，节次序是栈在前、业务在后（`lib/docs.js:78`）。
7. **可编辑白名单**（`lib/docs.js:93-96`、`:99-104`）：`workspace/` `knowledge/` `profiles/` `engine/design/` 四个前缀或恰好 `CLAUDE.md`，扩展名 `.md` `.yaml`。`engine/INDEX.md`、`engine/manual/**`、根 `README.md` 不可编辑。

### 1.3 原生工程接入点（`engine/gui-winui/`，本轮实读）

| 面 | 现状 | 证据 |
|----|------|------|
| 导航登记 | `NavItem` 四字段；四条登记（项目 / 设置 / 关于页签 + 添加项目）；`ProjectTag` 常量已留、未登记 | `Views/NavigationRegistry.cs:6`、`:19`、`:22-29` |
| 进详情 | `NavigateToProject(string projectId)`：未登记时记日志返回 | `MainWindow.xaml.cs:160-170`；列表卡已接线 `Views/ProjectListPage.xaml.cs:54-59` |
| 无参重建 | 语言切换后 `RootFrame.Navigate(page.GetType())` 不带参数 | `MainWindow.xaml.cs:302-309`、`:445` |
| 页面基类 | `S()` 取串、`Api`、`Shell`、`ApplyStrings()`、InfoBar 三件套；`OnNavigatedTo` 只调 `ApplyStrings` | `Views/PageBase.cs:18-27`、`:30`、`:36`、`:40-60`、`:62-66` |
| 消息条 | 两页各一份私有 `ShowMsg`（成功 4 秒自动收、错误手动关） | `Views/ProjectListPage.xaml.cs:103-117` |
| 失败留痕 | `catch` 里异常类型 + 消息写 `ServerHost.Log`，界面只给人话 | `ViewModels/ProjectListViewModel.cs:257-271` |
| 503 分流 | `StatusCode == 503` 显示「引擎不可用」 | `ViewModels/ProjectListViewModel.cs:261` |
| 对话框 | 自绘页脚 + 拦 `Closing` 留放行标志 | `Views/OnboardingDialog.xaml.cs:81-96`、`:135-146` |
| 外链 | 关于页私有方法直调 `Launcher.LaunchUriAsync` | `Views/AboutPage.xaml.cs:80-84` |
| 后端客户端 | 单文件 `sealed class`；`WebOpts = JsonSerializerDefaults.Web`；统一 `SendAsync` 抛 `EngineApiException(Message, StatusCode)`；超时 30 秒 | `Infrastructure/EngineApi.cs:65`、`:67`、`:144-163`、`:12-15`、`:77` |
| 既有样式 | `CardBorderStyle` `SectionBorderStyle` `Chip*` `SectionHeadStyle` `HintTextBlockStyle` `MonoCaptionStyle`（`Cascadia Mono, Consolas`）`QuietButtonStyle` | `App.xaml:18-29`、`:67-76`、`:148-150` |
| 自写布局 | `AdaptiveGridLayout`、`WrapLayout` 都是 `NonVirtualizingLayout` | `Views/AdaptiveGridLayout.cs:12`、`Views/WrapLayout.cs:12` |
| 串表 | JSON 双语 142 键；已有 `Common.Cancel` `Common.Ok` `Common.Save` `Common.Saving` `Common.Loading` `Common.Close` `Common.None`；**没有** `Common.Saved` `Common.Edit` 与任何 `Docs.*` | `Strings/zh-CN/Resources.json:16-22`；`tools/check-res-keys.mjs:23-34` |
| 冒烟驱动 | 辅助函数：`WaitFor` `TryInvoke`（Invoke → SelectionItem → Click 三级降级）`FindInOurWindows` `FindButtonInOurWindows` `FindInOurWindowsById` `SafeValue` `DumpTree` `LoadResw`；对话框按「本进程全部顶层窗口」域找 | `tools/smoke-ui/Program.cs:530-548`、`:420-498`、`:441-445`、`:551-571`、`:121-123` |
| 既有夹具 | 把发布闭包自带的 `engine-root` 注册成临时项目 | `tools/smoke-ui/Program.cs:233-241` |

### 1.4 WinUI 元数据、主题键与 NuGet 事实（本轮实查）

- **元数据**（`Microsoft.WindowsAppSDK.WinUI/1.8.260803003`，解析版本见 `engine/gui-winui/obj/project.assets.json`；在 `Microsoft.UI.Xaml.winmd` 上 `grep -a -o` 计数）：`RichTextBlock` 20、`RichTextBlockOverflow` 10、`InlineUIContainer` 3、`Hyperlink` 20、`UnderlineStyle` 6、`TextDecorations` 5、`IsTextSelectionEnabled` 5、`LineHeight` 12、`LineStackingStrategy` 5、`HeadingLevel` 6、`RichTextBlockAutomationPeer` 5、`ScrollView` 52、`ContentOrientation` 8、`VerticalScrollChainMode` 7、`ItemsRepeater` 22、`StackLayout` 7、`DataTemplateSelector` 6、`StartBringIntoView` 3、`IsSpellCheckEnabled` 5、`AcceptsReturn` 5、`ColumnSpan` 的取值器 2、`IsHeader` 4。**不存在**：`IndentMargin` 0（`Paragraph` 没有缩进边距）、`HyperlinkAutomationPeer` 0、`GridSplitter` 0、`TextControlThemeFontFamily` 0、`ControlContentThemeFontFamily` 0、`MarkdownTextBlock` 0；名为 `FlowLayout` 的类 0（只有 `LinedFlowLayout`）；`get_LineHeight` 只有 2 处取值器——按 `TextBlock` 与 `RichTextBlock` 各一计，`TextBox` 没有行高属性（归属是推断，实施时以编译为准）。
- **主题键**（对 `Microsoft.UI.Xaml.Controls.pri` 做 UTF-16LE 搜索，手法同 `02-impl-pages.md:190` 记载）：本文用到的键全部实存——`TextFillColor{Primary,Secondary,Tertiary,Disabled}Brush`、`AccentTextFillColorPrimaryBrush`、`AccentFillColorDefaultBrush`、`CardBackgroundFillColor{Default,Secondary}Brush`、`CardStrokeColorDefaultBrush`、`LayerFillColorDefaultBrush`、`SubtleFillColorSecondaryBrush`、`DividerStrokeColorDefaultBrush`、`ControlStrokeColorDefaultBrush`、`SystemFillColorCriticalBrush`、`ControlCornerRadius`、`OverlayCornerRadius`、`ContentControlThemeFontFamily`、`SymbolThemeFontFamily`、`Caption/Body/BodyStrong/Subtitle/TitleTextBlockStyle`。**不实存、本文不引用**：`CardStrokeColorSecondaryBrush`、`ControlContentThemeFontHeight`（README 已记，`engine/gui-winui/README.md:79`）。
- **Markdig**（nuget.org，本轮 WebFetch 读取 flat container 索引与 nuspec）：最新稳定版 **1.6.0**，近五个稳定版 1.6.0 / 1.5.1 / 1.5.0 / 1.4.2 / 1.4.1；许可 BSD-2-Clause；`net8.0` 依赖组为空（引入它不带来任何传递依赖）。本机 NuGet 缓存里没有这个包，**设计轮不安装，成员签名未做编译核对**。
- **CommunityToolkit.Labs.WinUI.Controls.MarkdownTextBlock**（同法读取）：只有三个预览版 `0.1.251021-build.2365` `0.1.251030-build.2370` `0.1.251217-build.2433`；最新版 nuspec 声明的最低依赖是 Markdig **0.38.0**、Microsoft.WindowsAppSDK **1.6.250108002**、HtmlAgilityPack 1.11.71、Roman-Numerals 2.0.1。本工程用的是 WinAppSDK 1.8.260921001（`EngineGuiWinUI.csproj:42`）。

## 2. 范围裁决

| 项 | 结论 | 依据 |
|----|------|------|
| 文档树、阅读、全文搜索、引用反链、就地编辑保存 | **做** | ask 范围；`00-roadmap.md:51` |
| Markdown 原生渲染：Markdig 解析 → 自研渲染器 | **做**（主选） | `00-roadmap.md:53`、`10-design-overview.md:255` |
| 不嵌 WebView2 | 不嵌 | `00-roadmap.md:55`、`:15` |
| Community Toolkit Labs 的 `MarkdownTextBlock` | **只作备选与参考，不引入** | `00-roadmap.md:54`；理由见 D-P3-4 |
| **INDEX 板（`GET .../index-board`）** | **不做**。与 ask 范围句冲突，登记 R-2 | ask 把它列进范围（引自 `00-roadmap.md:51`）；总体设计已裁决 P3 不消费（`10-design-overview.md:306`、`:128`、`:434`）且 ask 规定「以总体设计为准」；Vue 零消费点（全 `engine/gui/src` grep 只在测试 `test/docs.test.js:139` 出现）；端点真实形状记在 §1.2 与附录 A.6，翻案时可直接用 |
| 语法高亮、远程图片、mermaid 渲染、`/dc/api/*` | 不做 | `10-design-overview.md:434` |
| 本地图片显示 | 不做：没有取非 `.md` 项目文件的端点（`lib/doccenter.js:211`、`:249-255` 只放行 `.md` `.sql` 且返回文本）。图片按替代文本占位显示 | 见 D-P3-5 |
| roadmap §4「保存前确认（放弃修改对话框）」 | 按 Vue 实况做成**取消 / 放弃前确认**，保存不确认 | `DocsSection.vue:92-96`；`00-roadmap.md:57` 句面与 Vue 实况不一致，以代码为准 |

## 3. 决策

### D-P3-1 范围裁决：做五件事，不碰 INDEX 板

- **决策**：P3 交付「文档」分区一个，内含文档树、阅读、全文搜索、引用反链、就地编辑保存；另交付四个跨期件（`MarkdownView` `FileViewPane` `NativeLauncher` `DocLinks`）与 `EngineApi.Docs.cs`。不消费 `index-board`，不做语法高亮、图片、mermaid，不嵌 WebView2，不引第三方界面库。
- **理由**：总体设计对 `index-board` 的裁决有完整证据链（roadmap 句面与代码不符，Vue 从未消费；INDEX 的模块信息经 `funcview` 进 P4 的领域视图，阶段进度经 `pipeline` 进 P2 的流水线条）。P3 若单做一块 Vue 没有的板子，就破坏了「与 Vue 逐区对齐」的验收口径。
- **影响面**：`00-roadmap.md:51` 的句面需要主会话决定是否修订（总体设计 §4 R-1 已提）。

### D-P3-2 文档分区是详情页里的页内分区：怎么登记、怎么进、怎么回、怎么回放

- **决策**：
  1. **层级**：项目（页签）→ 项目详情页（二级页，P2）→ 页内分区·文档。不是页签、不是独立页、不进导航栈（D-WN-12.3、D-WN-12.4）。
  2. **登记**：`NavigationRegistry` 本期零改动（最终七条登记没有 P3 的行，`10-design-overview.md:155-163`）。P2 的登记表设计里已经给 P3 留了一行（`docs` / 标题键「P3 定」/ `DocsSection` / 进锚点导航 / P3，排在表末，P2 设计 §1.6 的登记表）；本期把这一行落成正式登记：分区 id `docs`、标题键 `Docs.Title`、控件类型 `DocsSection`、进锚点导航、所属期 P3。不新增第二行，也不动别的行。锚点胶囊由登记表生成，不设 AutomationId，按名称找（名称 = 胶囊文字，容器是 P2 的 `DetailNavPills`，P2 设计 §4.13）；「文档」排第四（`DetailView.vue:108-111` 的次序：领域 / 状态与操作 / 激活 / 文档）。P3 落地后页面上从两枚胶囊变成三枚（P4 落地后四枚），P2 冒烟里数枚数的那条断言要随动改成按名称「包含」（§8.2 末）。同一张登记表上 P4 那一行的标题键与 P2 的表对不上、胶囊的键还没有人定义——不属本期，但与本期共用同一套机制，登记在 R-17；本期这一行没有这个问题（见该条末尾）。
  3. **进**：列表卡点击（已接线）→ 详情页 → 点锚点胶囊「文档」或滚到页底。
  4. **回**：页头「← 项目列表」（P2）。分区自己不放返回入口，不启用 `Frame` 后退栈（D-WN-13.5）。
  5. **高亮与加号**：「项目」页签保持高亮；悬浮加号在详情页隐藏（D-WN-13.7）。窗口标题沿用 P2 的详情页标题。
  6. **分区内部状态**：当前文档路径、引用面板开合、编辑态、搜索词与结果都是分区内部状态，不是导航状态。
  7. **回放**：`CaptureState()` 返回不可变记录 `DocsSectionState(string ActivePath, bool RefsOpen)`，页面收进 `ProjectNavState.Sections`；重建时经 `Init` 的 `restoredState` 还原（P2 的契约没有单独的恢复方法，P2 设计 §1.7 规则表的「状态回放」一行）：`SetRow` 第一次拿到非空行时重新取树，`ActivePath` 非空就重新打开该文档（只读态），`RefsOpen` 为真就展开并重取反链。**编辑框内容、搜索词与结果、滚动位置不回放**（页面重建粒度的固有代价，R-11）。今天重建只在语言切换时发生，入口只在设置页，编辑态下到不了。
  8. **总览行下发时怎么办**（`SetRow(row, reason)`，D-WN-14.3）：分区只吃总览行。每次下发都比较 `Active` 与 `Stacks` 两个值，与上次取树时相同就不做任何事；变了才重取树。`reason` 文档分区一律忽略（只有激活分区对 `ActivationOff` 有反应）。重取树不动当前文档、引用面板与编辑框。
  9. **不可读项目**（总览行 `Error` 非空）：分区不发任何请求，工具条不渲染，只显示 `Docs.Unreadable` 空态（文本元素 `DocsUnreadableText`，与 P2 的 `OpsUnreadableText` / `ActivateUnreadableText` 同一种做法，P2 设计 §4.13）。Vue 在这个分支的树里显示「加载中…」且永远不结束（`DocsSection.vue:23` 置空后直接返回，模板 `:242`），原生不照搬这个缺口。
  10. **保存成功后不调 `host.RequestRefresh`**（即不上抛「项目数据已变」），与 Vue 一致（`DocsSection.vue:83-85` 只发消息并重读）。实测改 `profiles/<激活>/CLAUDE.md` 前后总览行的 doctor 判定不变（PASS 14/0/0，附录 A.5），文档保存不改变页头需要的任何信息。代价是同页的「历史」分区要等下次进页才出现这条「改文档」记录，Vue 现状如此。
- **理由**：堆叠模型下加一个分区就是一条登记加一个控件，不碰页头与别的分区（D-WN-14 的设计意图）；回放只保「看哪篇」，够用且不引入编辑态的恢复难题。
- **影响面**：`DetailSectionRegistry` 里留给 P3 的那一行落成正式行；P2 的详情页壳与 `MainWindow` 本期不改。**404 的出口**：文档族任一端点回 404（项目被移除）时，分区调 `host.RequestRefresh(ProjectChange.Overview)`、自己不显示任何东西——页面重拉总览后找不到该 id，走 P2-08 的「项目已不存在」流程（提示并回列表，P2 设计 §1.8）。这要求 P2 的 `RequestRefresh` 重拉路径与首次加载一样判「找不到 id」；P2 的设计只对首次加载明写了这一步，列入 §14 对 P2 的两条要求。

### D-P3-3 取数与状态：五个端点方法、过期丢弃、错误分流

- **决策**：
  1. `Infrastructure/EngineApi.Docs.cs` 新增五个方法与各自 DTO，同文件。请求与响应字段照 §5。路径参数一律 `Uri.EscapeDataString`（树里会出现带空格、`#`、`+`、中文的文件名，实跑确认百分号编码可正确读取）。
  2. 类型化 record，可选字段用可空类型；反序列化沿用既有 `WebOpts` 与 `Deserialize<T>`（形状不符会转成 `EngineApiException` 并记日志，`EngineApi.cs:171-185`）。`line` `bytes` 是数字、`truncated` `editable` 是布尔，按实跑样例建类型。
  3. **过期响应丢弃**（D-WN-15.6，照 P2 的做法：页面每次进入一个加载序号，`await` 之后序号不符或已 `Unloaded` 即丢弃，P2 设计 §1.7 规则表的「过期响应丢弃」一行）：打开文档与取反链各带一个请求序号，返回时序号不是当前值就丢掉不落 UI。快速连点两篇文档，最后留在屏上的一定是最后点的那篇。
  4. **错误分流**，只分三类，其余一律原样显示服务端短句：

     | 情形 | 判定 | 呈现 |
     |----|------|------|
     | 服务端错误（含形状不符转成的契约异常） | `EngineApiException` 且 `StatusCode` 不是 503、404 | 短句原样，不翻译不截断；写进 `ServerHost.Log` |
     | 引擎不可用 | `EngineApiException.StatusCode == 503` | 状态面板主文本 `PageList.EngineDown`「引擎不可用」、副文本 = 服务端短句（与 P2 各分区同口径，P2 设计 §3.5）；短句同时进日志 |
     | 非服务端错误（连接中断、超时等） | 其它异常 | 读侧四个动作显示人话键 `Common.RequestFailed`（P2 新增的通用键，P2 设计 §2.3；P2 实际交付若没有这个键，本期按 P2 设计里的文字补建）；保存显示 `Docs.SaveFailed`。原始异常类型、消息、栈首帧写日志 |

     页面已卸载导致的取消不显示任何东西。404 按 D-P3-2 影响面的写法经 `RequestRefresh` 交给页面。
  5. **线程**：请求经 `EngineApi`；Markdown 解析放 `Task.Run`，解析结果回 UI 线程再建元素（D-WN-15.7）。分区卸载时取消未完成的请求。
- **理由**：第一期「有项目即整页空白」的教训是形状错配加静默；这里每个 DTO 都有本轮实跑的真实样例对照，失败一律留痕。
- **影响面**：`Infrastructure/EngineApi.Docs.cs`（新）；`EngineApi.cs` 本身本期不改（P2 已加 `partial`）。

### D-P3-4 Markdown 渲染：Markdig 解析 + 自研 `MarkdownView`，不引 Labs 的 `MarkdownTextBlock`

- **决策**：
  1. NuGet 引 **Markdig**，版本写死（按 §1.4 本轮查到的最新稳定版是 1.6.0；开工时重新核对后把确切版本写进 csproj 与实施记录）。
  2. `MarkdownView` 是本期新写的复用控件：输入 Markdown 原文（`raw=1` 的 `raw`），**不消费服务端的 `html`**，输出一列不自带滚动的富文本块（D-WN-16 的契约）。
  3. 解析器只开五个扩展：管道表格、自动标题标识（取 GitHub 风格，用来做页内锚点）、YAML front matter、删除线、任务列表。其余扩展一律不开（裸网址自动链接、脚注、图表、自定义容器、表情等）。不开 `UsePreciseSourceLocation`。
  4. 解析在 `Task.Run`，带版本号：新文档先到就丢旧结果。解析用一条静态管线、串行执行。
  5. **Labs 的 `MarkdownTextBlock` 不引入**，只作对照参考。若日后确要引入：版本锁 `0.1.251217-build.2433`，并在实施记录登记四条风险——它声明的 WinAppSDK 最低版本是 1.6 而本工程是 1.8（兼容性没人验证过）、它会带进 Markdig 0.38.0 与另外两个依赖、0.1.x 预览版 API 会漂、它的行为与 Vue 的简化渲染器的差异面不可控。
- **理由**：路线总纲已定主选（`00-roadmap.md:53`）。Markdig 1.6.0 在 `net8.0` 上零传递依赖；Labs 包是预览版且钉在旧依赖上，省下的渲染器工作量换来的是版本与行为两处不可控。真实文档里 95 个文件 94 个有表格（附录 A.8），表格渲染是硬需求，自己写才能保证列宽换行与主题色可控。
- **备选**：全用 `TextBlock` 而不是 `RichTextBlock`——UIA 下 `TextBlock` 的名称就是文本（既有驱动靠这一点读卡片芯片，`tools/smoke-ui/Program.cs:276`），冒烟好写；但跨段落的文字选择就没了。不采用，路线总纲写明用 `RichTextBlock`。
- **影响面**：`EngineGuiWinUI.csproj` 加一个 `PackageReference`（本期唯一的新依赖）；`Views/Controls/MarkdownView*`。

### D-P3-5 `MarkdownView` 渲染规则与链接策略

- **决策**：
  1. **渲染按 CommonMark 加上面五个扩展的标准语义**，不以服务端简化渲染器的输出为准。`lib/md.js` 是逐行手写的小渲染器，不支持嵌套列表、删除线、任务列表、front matter、图片，还把每个列表拍平（`lib/md.js:107-116`）。原生与 Vue 在渲染上的差异是预期内的，逐项登记在 §10；逐区对齐的是信息与交互，不是 HTML 等价。
  2. **结构**：根是普通 `StackPanel`，块元素在 `BuildBlocks` 里整体换进 `Children`（2026-12-13 /fix 修订；初版为
     `ItemsRepeater` + `StackLayout` 块级虚拟化——块高参差时它的「按已实体化块估算平均高度 → 定锚 → 视口偏移记账」
     会不收敛，每轮布局都在 `LayoutUpdated` 里把自己再标成需要度量，XAML 250 轮后以 `Layout cycle detected`
     failfast（0xc000027b，客户端连 node 后端一起没）；布局环追踪 102 行实证与稳定复现见
     fix-2026-12-13-md-layout-cycle.md，README「布局约定」新增同款纪律）。连续的文本块（段落、引用、列表）合成一个
     `RichTextBlock` 的多个 `Paragraph`，让选择能跨段；代码块与表格是独立元素，把文本组隔开。所有文字元素 `IsTextSelectionEnabled="True"`。
  3. **块级映射**（度量对齐 `styles.css:316-326`）：

     | Markdown 块 | XAML | 要点 |
     |----|----|----|
     | 标题 1–6 | 独立 `RichTextBlock`，设 `AutomationProperties.HeadingLevel` | 1 级：`SubtitleTextBlockStyle` 加下方 1px 分隔线，上 18 下 10；2 级：14 号基座上 `FontSize=16` 半粗，上 16 下 8；3 级：`BodyStrongTextBlockStyle`，上 12 下 6；4–6 级：`BodyStrongTextBlockStyle` 加次级前景。2 级的 16 号是字阶里没有的一档，写死字号，先例是 `App.xaml:142` |
     | 段落 | 文本组里的一个 `Paragraph` | `BodyTextBlockStyle`，段后 10 |
     | 引用块 | `Border`（左侧 3px 强调色描边、左内距 12）裹一个 `RichTextBlock` | 次级前景，上下留白 10 |
     | 列表项 | 每项一个两列 `Grid`：符号列（定宽 20）+ 内容列（`RichTextBlock`）；嵌套列表在内容列里递归，每层缩进 16 | 无序用「•」，有序用「序号.」，起始号照原文；紧凑列表项距 2，松散列表项距 6。`Paragraph` 没有缩进边距（元数据 `IndentMargin` 为 0），所以悬挂缩进只能靠两列布局做 |
     | 任务列表项 | 符号列换成勾选图标（已勾 / 未勾两个 `FontIcon`），不可点 | 只读呈现，不回写文档 |
     | 围栏代码块 | `Border`（次级卡片底、1px 描边、圆角 8、内距 12,10）裹等宽 `TextBlock`，自动换行 | 字体栈同 `MonoCaptionStyle`（基于它派生，不另起一套），13 号、行高 20。mermaid 块也按代码块显示。不显示语言标签（Vue 同款）。不提供横向滚动（README 关横向滚动的纪律），长行换行 |
     | 缩进代码块 | 同围栏代码块 | |
     | 管道表格 | `Grid`：`Background` 与 1px 的 `Padding` / 行列间距取描边色，单元格铺实底，得到 1px 网格线 | 表头行次级卡片底加半粗；单元格是 `RichTextBlock`，自动换行，按列对齐方式设 `TextAlignment`；内距 5,10；上下留白 10。列宽规则见下 |
     | 分隔线 | 高 1px 的 `Rectangle` | 上下留白 10 |
     | YAML front matter | 代码块（不标语言） | 实际文档常见：`INDEX.md` 与 profile 下的 `SKILL.md`、agent 文件都以它开头。Vue 把它画成一条横线加几段文字（`lib/md.js:98`），原生按代码块完整显示 |
     | HTML 块与行内 HTML | 原样输出源文本的等宽块 / `Run` | 真实文档里的「HTML」几乎都是 `<name>` `<exeDir>` 这类占位符与 Vue 组件标签（附录 A.8），照字面显示才对；也等于 Vue 的整体转义（`lib/md.js:36-42`）。原生不解析、不渲染任何 HTML |
     | 图片 | 一个图片图标 `FontIcon` + 替代文本的 `Run`，不是链接 | 不加载任何远程或本地图片：文档里的外链图片不应在用户没点的情况下发起网络请求；本地图片没有端点可取 |
     | 链接引用定义、空段落 | 不渲染 | |

     **表格列宽**：不量文本宽度。按列的最长纯文本长度（上限 80 个字符）定类：不超过 12 个字符的列算窄列，用 `Width="Auto" MaxWidth="160"`（README `:72` 的列定义限宽手法）；其余列 `Width="*"` 均分剩余宽度。真实文档里引擎手册范围最多 8 列、profile 文档里最多 12 列，最长单行 7163 个字符（附录 A.8），靠换行收敛，不出现横向滚动。
  4. **行内映射**：普通文本 → `Run`；行内代码 → 等宽 `Run`（不加底色：`RichTextBlock` 的行内没有背景，放 `InlineUIContainer` 会带来基线对不齐的问题，不值得）；粗体 → `Bold`；斜体 → `Italic`；删除线 → `Span` 加删除线装饰；硬换行 → `LineBreak`。
  5. **软换行规则**：换行符两侧只要有一侧是 ASCII，就插入一个空格；两侧都是中日韩文字或全角标点，什么都不插。Vue 的渲染器把段落各行用空格拼接（`lib/md.js:143`），中文段落每个硬换行处都会多出一个空格；浏览器也是这样。原生这里不照搬。
  6. **链接**：
     - 链接一律渲染成 `Hyperlink`，点击不自己处理，把 `href` 上抛给宿主。
     - **页内锚点**（`#` 开头，后面不是 `/`）：在文档内找自动标识相同的标题并滚到视口；标识大小写不敏感再试一次；找不到不动。带路径加锚点的相对链接先打开目标文档，渲染完再滚到锚点。
     - **外链**：只有 `http:` `https:` `mailto:` 三个协议交给 `NativeLauncher`；其余带协议样式的目标（`javascript:` `file:` `vscode:` 等）渲染成普通文字，不给点击。服务端渲染器也是这个口径（`lib/md.js:49`）。
     - **相对链接**：宿主用共用函数 `DocLinks.Resolve(fromPath, href)` 解析成项目根相对路径——它是 `resolveDocHref` 的逐行平移（`DocsSection.vue:116-129`：先去掉 `#` 与 `?` 之后的部分并做一次百分号解码，解码失败按原文；以 `/` 开头按项目根相对，否则按当前文档所在目录；`..` 越出项目根返回空）。解析结果为空（越出项目根）发错误消息 `Docs.LinkEscapes`；目标不是 `.md` 发警告消息 `Docs.NotMarkdown`；否则打开目标文档。
     - `#/` 开头的路由形态链接：不处理（原生没有 hash 路由）。本轮在真实文档里没找到这种链接（附录 A.8）。
  7. **公开面**：`Markdown`（依赖属性）、`IdPrefix`（根元素 AutomationId 用）、`LinkRequested` 事件、把指定锚点滚入视口的方法。控件自己不滚动，滚动由宿主给。另交付一个不属于任何控件的静态纯函数 `DocLinks.Resolve(string fromPath, string href)`（放 `Infrastructure/DocLinks.cs`，不依赖 UI 类型）：文档分区与 P5 的栈详情页都要解析相对链接，这一份是唯一的实现，谁都不抄第二份（D-WN-16 的「不抄第二份」）。
- **理由**：见各条括注。链接这一块的安全口径是「只放行三个协议 + 只在宿主解析相对路径」，与服务端 `safeHref` 的意图一致，但比它宽一点：服务端只把 `.md` 结尾的相对目标做成链接（`lib/md.js:50`），原生把所有相对链接都做成链接，点非文档目标会得到现成的「非 Markdown 文档，未打开」提示。
- **影响面**：`Views/Controls/MarkdownView.xaml(.cs)`、`MarkdownView.Render.cs`；`Infrastructure/DocLinks.cs`（新，静态纯函数）。

### D-P3-6 `FileViewPane`：左树 + 右内容 + 编辑保存，未保存修改有保护

- **决策**：
  1. **分工**：`FileViewPane` 只管界面与确认对话框，不调任何接口；取树、读原文、保存三个动作由宿主注入（D-WN-16 的契约）。宿主是 `DocsSection`，P5 是栈详情页。
  2. **`FileViewPane` 的公开面**（本期定稿，P5 只能加可选成员）：

     | 成员 | 含义 |
     |----|----|
     | `IdPrefix` | 所有 AutomationId 的前缀；文档分区传 `Docs`，P5 传 `StackDetailFile` |
     | `TreeItems` | 平铺的节点列表，节点有三种：节标题、组标题、文件项（显示名、完整路径、是否当前）。没有节的一层就不传节标题节点（P5 是这种） |
     | 树四态 | 加载中 / 空（空文案由宿主给）/ 失败（文本与副文本由宿主给）/ 就绪 |
     | `ActivePath`、`CanEdit` | 当前文档；`CanEdit` 为真且有当前文档且不在编辑态时才出现「编辑」钮。读失败时宿主不要把 `CanEdit` 置真，于是没有「编辑」钮 |
     | `IsEditing`、`IsSaving`、`EditText`、`EditError` | 编辑态四项 |
     | `Content` | 宿主给的阅读视图（`MarkdownView` 或状态面板） |
     | `ToolLeading`、`ExtraPanels` | 两个插槽：工具条最前面、工具条与两栏之间。搜索框、搜索钮、引用钮、引用面板与搜索结果面板都是宿主放进插槽的东西，**不是面板自带的**——宿主不填插槽就等于没有搜索与引用 |
     | `TreeWidth`、`MaxHeight` | 左栏宽度与两栏限高，宿主给（总体设计要求宿主给它有限高度，`10-design-overview.md:256`）。缺省 300 与 560，即文档分区的值；P5 传 280 与 420 |
     | `ConfirmDiscard` 与三个对话框文案 | 是否在丢弃未保存修改前确认；标题、正文、确认钮文案 |
     | `EnterEdit(raw)`、`ExitEdit()`、`ShowEditError(text)` | 宿主驱动编辑态的三个入口 |
     | 事件 `FileClick`、`EditClick`、`SaveClick`、`CancelClick` | 上抛给宿主。面板自己不调接口、不发消息：保存由宿主执行，成功与失败的反馈也由宿主发 |

  3. **树**：左侧滚动盒，宽度 `TreeWidth`（文档分区 300；边框、圆角 8、内距 8），限高 `MaxHeight`（文档分区 560）。里面是一个 `ItemsRepeater` + `StackLayout`——每一节最多收 800 个文件（`lib/docs.js:17`、`:22` 按节的累计数截断，超出的静默丢掉、没有截断标记，Vue 同样不提示），节数是 1 加链上的 profile 数，必须虚拟化，不能用 `AdaptiveGridLayout` 或 `WrapLayout`（二者不虚拟化，D-WN-17.7）。节标题用强调色半粗，组标题用次级说明文字并缩进 10，文件项是按钮：只显示文件名、提示给完整路径、单行省略；当前文档用次级底色加强调色文字。按钮带 `AutomationProperties.Name` = 文件名。节点列表由宿主按 Vue 的分组逻辑生成（纯逻辑平移，`DocsSection.vue:33-42`），分组顺序取首次出现顺序。
  4. **正文区**：右侧滚动盒，同样限高 `MaxHeight`、内距 16,20。两栏等高：取两栏中较高者，上限 `MaxHeight`。
  5. **编辑**：
     - 点「编辑」：宿主重新取一次原文（拿磁盘上的最新内容，Vue 同款 `DocsSection.vue:71`），成功后 `EnterEdit`；失败时把短句发到页面消息条。Vue 这里什么都不显示（`:74-76` 只赋值给一个只在编辑态才渲染的变量，`:256-257`），原生不照搬。
     - 编辑框：多行 `TextBox`，等宽字体栈（与 `MonoCaptionStyle` 同一族）、13 号、自动换行、关闭拼写检查、最小高 320、随右栏撑满。`TextBox` 没有行高属性，行距取系统缺省。
     - 「保存」：保存中禁用并显示 `Common.Saving`；成功后发 `Common.Saved`（成功类 4 秒自动收）并重读当前文档；失败时编辑框上方出一条错误 `InfoBar` 原样显示短句，**留在编辑态，内容不丢**（Vue 同款 `:86-87`）。「取消」是安静钮样式，保存中同样禁用。
  6. **未保存修改的保护**（三处，都是对 Vue 的改进，登记在 §10）：
     - 「取消」：内容与进入编辑时不同才弹确认；没改过直接退出，不打扰。**保存失败过也照样确认**——Vue 在有保存错误时跳过确认直接丢弃（`DocsSection.vue:93` 的条件），这是个会丢修改的缺口，不照搬。
     - 编辑态下点树、点搜索命中、点反链条目切换文档：先弹同一个确认；取消则不切换。Vue 是直接丢弃（`DocsSection.vue:46`）。
     - 离开页面（返回链接、切页签）：**不拦截**，与 Vue 和 P1 一样会丢未保存修改。拦截要动外壳的导航取消逻辑，不在本期范围（R-8）。
  7. **确认对话框**：用 P2 的 `ConfirmDialog` 二选形态（`ContentDialog`，标题、正文、确认钮文字，返回是否确认，P2 设计 §4.9），标题 `Docs.DiscardTitle`、正文 `Docs.DiscardMsg`、确认钮 `Docs.DiscardBtn`。页脚照 P2 的统一样式：左列取消钮（`Common.Cancel`），右列确认钮是红色前景——P2 自己就对齐了 Vue 的默认红色确认钮，本期直接用，不需要任何开关。Esc = 取消、回车 = 确认（总览 D-WN-16 的契约原文，`10-design-overview.md:251`；Vue 同款，`engine/gui/src/components/ConfirmDialog.vue:21-24`；页脚次序「取消」在左、确认在右，`:41-44`）。`XamlRoot` 由调用方显式传入。**本文不把「点对话框外的遮罩」写进依赖**：原生 `ContentDialog` 没有轻消失（上游提议 microsoft/microsoft-ui-xaml#2122「Add light dismiss option to ContentDialogs」，本轮 `gh issue view` 复核仍是 OPEN），总览契约也没写这一项；「点遮罩即关」是 Vue 的行为（`engine/gui/src/components/ConfirmDialog.vue:31` 的 `@click.self`），不是原生现成能力。本期关闭对话框的三条路径——点「取消」、按 Esc、点「放弃」——没有一条经过遮罩，所以无论 P2 的 `ConfirmDialog` 最终做不做遮罩点击，本期都不用改；口径归 R-16。AutomationId 用 P2 的 `ConfirmTitle` `ConfirmMessage` `ConfirmCancelBtn` `ConfirmOkBtn`（P2 设计 §4.13）。
  8. 「编辑」钮的提示是 `Docs.EditTip`；不可编辑的文档不出「编辑」钮（Vue 同款，`:206`）。
  9. **给 P5 的对照**（P5 设计 §0.1 对 `FileViewPane` 提了四条要求；它在 §4.2 写明「P3 定稿若有出入，以 P3 为准并回改」；自检轮看到 P5 已按本条回改了它的 §0.1）：
     - 「能关掉搜索与引用面板」：搜索与引用本来就不在面板里，P5 不填 `ToolLeading` / `ExtraPanels` 插槽即可。
     - 「读取失败时内容区显示服务端短句、且不显示编辑钮」：`CanEdit` 只在读成功且 `editable` 为真时置真，读失败不置真。
     - 「保存成功有反馈（自带或上抛）」：面板不发消息，P5 在自己的消息条显示 `Common.Saved`。
     - 「元素角色名」：P5 列的 `<前缀>Tree` `TreeGroup` `TreeItem` `Content` `EditBtn` `SaveBtn` `CancelBtn` `Editor` 与 §7 完全一致，无需回改；P5 传 `IdPrefix="StackDetailFile"`、`TreeWidth=280`、`MaxHeight=420`、`ConfirmDiscard=true`。
- **理由**：树、工具条、编辑框这套东西 P5 要原样再用一遍（`StackDetailView.vue:151-194` 与文档分区是同一个形态），分成宿主管接口、面板管界面，两处不会各走各的。三处保护都是零新文案的改动。
- **影响面**：`Views/Controls/FileViewPane.xaml(.cs)`（新）。

### D-P3-7 搜索与反链

- **决策**：
  1. **搜索框**：单行 `TextBox`，定宽 240，占位 `Docs.SearchPlaceholder`，回车等同点「搜索」。旁边是「搜索」钮。
  2. **不足 2 个字符不发请求、没有任何提示**，与 Vue 一致（`DocsSection.vue:99-100`）。这是个会让人以为搜索坏了的静默行为，要不要改成照发请求并显示服务端的「搜索词至少 2 个字符」，列入 R-5。
  3. **搜索结果面板**：出现在工具条与两栏之间，限高 200 内滚，是 `ItemsRepeater` + `StackLayout`（服务端最多给 100 条，有界）。第一行是计数：无命中显示 `Docs.SearchNoHits`，否则 `Docs.SearchHits`。每个命中是一个按钮，两行：`路径:行号`（强调色、等宽）与片段（等宽、单行省略）；按钮带 `AutomationProperties.Name` = `路径:行号`。点击后结果面板消失并打开该文档（不滚到命中行，Vue 同款）。
  4. **搜索失败时结果面板显示服务端短句**。Vue 把任何搜索错误都变成空数组，于是显示「无命中」（`DocsSection.vue:104-106`、`:231`），有误导，不照搬。
  5. 结果面板的生命周期：只在一次搜索之后出现；重取树或点击命中后消失。搜索被截断在 100 条时不提示（Vue 同款；`truncated` 字段照实建模但不上屏）。
  6. **引用面板**：只在选中文档后才有「引用」钮（`Docs.RefsBtn`，提示 `Docs.RefsTip`），展开时钮名变 `Docs.HideRefs`、带选中态。面板限高 220 内滚，左右等宽两列：左列标题 `Docs.RefedBy`（数量 = `refedBy` 条数）列 `refedBy`，右列标题 `Docs.RefsTo` 列 `refs`；空列显示 `Common.None`；条目是按钮，显示完整路径、可换行、带名称。点条目打开该文档，面板保持展开并随新文档刷新。
  7. 反链的加载态显示 `Common.Loading`，失败显示短句；`Docs.NoData` 对应「面板已展开但还没发请求」这个过渡态，实际到不了，照搬保底（Vue 同样到不了，`:216`）。
  8. 反链的 10 秒缓存（§1.2 第 1 条）原生绕不开：保存后立刻展开或刷新引用面板，最多 10 秒内可能还是旧的反链。如实呈现，不加载入指示去掩盖，列入 R-6。
- **理由**：结构与生命周期照 Vue；失败态不显示「无命中」是纠错，不是新功能。
- **影响面**：`Views/Sections/DocsSection.xaml(.cs)`。

### D-P3-8 布局、滚动与状态面

- **决策**：
  1. **分区外壳**用 P2 的 `SectionBox`（`Prefix="Docs"`、`Title=Docs.Title`）：分区控件根的 AutomationId `DocsSection`，标题 `DocsTitle`。分区内容自上而下：工具条 → `ExtraPanels` 插槽里的引用面板与搜索结果 → 两栏。不分栏、不限宽，整宽铺满（README `:69-72`）。
  2. **内滚只用 `ScrollView`**：树、正文、引用面板、搜索结果四个面都是 `ScrollView` 加 `ContentOrientation="Vertical"`，横向滚动条隐藏（D-WN-17.2）。「限高 + 内滚」靠给 `ScrollView` 设 `MaxHeight` 实现——它按内容报期望高度，到了上限才滚。P2 设计的页面骨架里写着「分区内部不嵌套滚动」（P2 设计 §4.2），那说的是 P2 自己的四个分区；文档面这一族是 D-WN-17.2 明文允许的唯一例外（`10-design-overview.md:283`），两处不矛盾。
  3. **滚动链接必须用真实滚轮复验**（总体设计 R-3 原样承接）：鼠标停在正文上滚到底后继续滚，外层页面应接着滚；树、引用面板、搜索结果、编辑框各验一遍；`ScrollView.VerticalScrollChainMode` 的取值与缺省本轮未验证，实施时以实测为准并写进实施记录。不链的退路是把详情页根也换成 `ScrollView`（P2 的件，需要跨期协调）。
  4. **状态面**（每个面四种状态，文案全部来自串表或服务端）。加载 / 空 / 失败三态都渲染成 P2 的 `StatePanel`，它的 AutomationId 是「面板 `{前缀}State` + 文本 `{前缀}StateText`」两个（P2 设计 §4.10 的 `StatePanel` 行）；不可读是一行文本，Id 照 P2 的 `{前缀}UnreadableText`：

     | 面 | 前缀 | 加载 | 空 | 失败 | 引擎不可用 |
     |----|------|------|----|------|------------|
     | 分区整体（项目不可读） | `Docs`（文本 `DocsUnreadableText`） | — | `Docs.Unreadable`，工具条不渲染 | — | — |
     | 文档树 | `DocsTree` | `Common.Loading` | `Docs.NoDocs` | 服务端短句 | `PageList.EngineDown`，副文本 = 服务端短句 |
     | 正文（未选文档） | `DocsState` | — | `Docs.PickDoc` | 服务端短句 | `PageList.EngineDown`，副文本 = 服务端短句 |
     | 正文（打开中） | `DocsState` | 进度环 + `Common.Loading` | — | — | — |
     | 引用面板 | `DocsRefs` | `Common.Loading` | 每列各显示 `Common.None` | 服务端短句 | `PageList.EngineDown`，副文本 = 服务端短句 |
     | 搜索结果 | `DocsSearch` | 搜索钮禁用 | `Docs.SearchNoHits`（计数行，不是状态面板） | 服务端短句 | `PageList.EngineDown`，副文本 = 服务端短句 |

     失败态不加「重试」钮（P2 的 `StatePanel` 缺省如此，Vue 也没有，D-WN-16）。引擎不可用态在文档分区里**只在页面已经拿到总览行之后才到得了**：树只在首次拿到行或激活链变化时取，之后引擎掉线，点文档 / 搜索 / 引用才会撞到 503；若此时页面重拉总览，先看到的是页级的引擎不可用态（P2 的 N-5）。文件被外部删掉后点开，会看到服务端的原始 `ENOENT` 句子（带绝对路径），按「原样显示」处理，登记在「后端变更」节。
  5. **颜色**只用 §1.4 核实过的主题键。Vue 的 `--accent` 文字对应 `AccentTextFillColorPrimaryBrush`、描边对应 `AccentFillColorDefaultBrush`；`--panel-2` 对应 `CardBackgroundFillColorSecondaryBrush`。
  6. **图标**用 `FontIcon`（`SymbolThemeFontFamily`）：引用钮、编辑钮、勾选图标、图片占位。具体字形码实施时选并真机确认，本期不指定。
- **影响面**：`Views/Sections/DocsSection.xaml`、`Views/Controls/FileViewPane.xaml`、`Views/Controls/MarkdownView.xaml`。

### D-P3-9 保存请求体用缺省编码器，失败兜底不丢内容

- **决策**：
  1. **`SaveDocAsync` 不做任何特殊序列化**，沿用既有 `JsonContent.Create(body, options: WebOpts)`。.NET 缺省编码器会把非 ASCII 字符转义成 `\uXXXX`，请求体是纯 ASCII。
  2. 保存失败分两路，都显示在编辑框上方的错误条（`DocsEditBar`）里：`EngineApiException` 显示服务端短句；其它异常（连接被断、超时）显示 `Docs.SaveFailed` 并记日志。两种都留在编辑态，编辑框内容不动。
  3. 不做发送前的体积预检。
- **理由**：服务端逐块解码请求体的缺陷（§1.2 第 3 条）对纯 ASCII 请求体不成立——本轮实测同一个 300,000 字节的中文文档，原始 UTF-8 体保存后出现 7 个 U+FFFD，转义体逐字相等。缺省编码器正好落在安全的一侧，不需要为此加代码。代价是请求体的码元数变多：一个中文字符从 1 个变成 6 个，服务端 1<<20 的请求体上限会在文档接近 512KB 字节上限且几乎纯中文时先一步触发，结果是连接被断而不是 `E-DOC-2` 短句。这种边缘情况由第 2 条的兜底接住，用户看到的是「保存失败——修改还在编辑框里」。换成与 Vue 逐字节一致的 UTF-8 体能避开这个边缘，但会把分块解码缺陷引进原生客户端，不值。
- **影响面**：`Infrastructure/EngineApi.Docs.cs`、`ViewModels/DocsSectionViewModel.cs`。

### D-P3-10 外链封装 `NativeLauncher`

- **决策**：新增 `Infrastructure/NativeLauncher.cs`，一个静态方法：参数是 URL，只放行 `http:` `https:` `mailto:`，调 `Windows.System.Launcher.LaunchUriAsync`，结果与失败写 `ServerHost.Log`；打不开时静默（与 Vue 的默认行为一致），不加提示文案。关于页的三个外链改调它，私有方法删除。
- **理由**：D-WN-16 的约定；协议白名单收在一处，文档里的链接与关于页走同一条路。
- **影响面**：`Infrastructure/NativeLauncher.cs`（新）、`Views/AboutPage.xaml.cs`（改调）。

### D-P3-11 冒烟断言面与夹具

见 §8。

### D-P3-12 真机验收清单

见 §9。

## 4. 逐区文案映射

zh 值是 `engine/gui/src/lang/zh-CN.mjs` 同键值逐字，en 值是 `engine/gui/src/lang/en.mjs` 同行同键值逐字（两文件行号一致）。原生键前缀按 D-WN-20.3：`gui.docs.*` → `Docs.*`，`gui.common.*` → `Common.*`。

| 原生键 | Vue 键 | 行 | zh | en | 用在哪 |
|----|----|----|----|----|----|
| `Docs.Title` | `gui.docs.title` | 222 | 文档 | Docs | 分区标题（登记表里的标题键）、锚点胶囊 |
| `Docs.PickDoc` | `gui.docs.pickDoc` | 214 | 左侧选择文档 | Pick a document on the left | 正文未选文档 |
| `Docs.SearchPlaceholder` | `gui.docs.searchPlaceholder` | 223 | 全文搜索（≥2 字符） | Full-text search (≥2 chars) | 搜索框占位 |
| `Docs.SearchBtn` | `gui.docs.searchBtn` | 224 | 搜索 | Search | 搜索钮 |
| `Docs.RefsBtn` | `gui.docs.refsBtn` | 221 | 引用 | Refs | 引用钮（收起时） |
| `Docs.HideRefs` | `gui.docs.hideRefs` | 220 | 收起引用 | Hide refs | 引用钮（展开时） |
| `Docs.RefsTip` | `gui.docs.refsTip` | 225 | 引用本文件 / 被本文件引用（md 相对链接） | Referring files / files referred to (md relative links) | 引用钮提示 |
| `Docs.EditTip` | `gui.docs.editTip` | 226 | 就地编辑保存（白名单内 .md） | Edit in place and save (whitelisted .md) | 编辑钮提示 |
| `Docs.NoData` | `gui.docs.noData` | 227 | 无数据 | No data | 引用面板过渡态 |
| `Docs.RefedBy` | `gui.docs.refedBy` | 228 | 引用本文件（{n1}） | Referring files ({n1}) | 引用面板左列标题 |
| `Docs.RefsTo` | `gui.docs.refsTo` | 229 | 被本文件引用（{n1}） | Files referred to ({n1}) | 引用面板右列标题 |
| `Docs.SearchNoHits` | `gui.docs.searchNoHits` | 231 | 无命中 | No hits | 搜索结果计数行 |
| `Docs.SearchHits` | `gui.docs.searchHits` | 232 | {n1} 个文件命中 | {n1} files matched | 搜索结果计数行 |
| `Docs.NoDocs` | `gui.docs.noDocs` | 233 | 无文档 | No documents | 文档树空态 |
| `Docs.LinkEscapes` | `gui.docs.linkEscapes` | 218 | 链接越出项目根：{n1} | Link escapes the project root: {n1} | 点越界链接的错误消息 |
| `Docs.NotMarkdown` | `gui.docs.notMarkdown` | 219 | 非 Markdown 文档，未打开：{n1} | Not a Markdown document; not opened: {n1} | 点非文档链接的警告消息 |
| `Docs.DiscardTitle` | `gui.docs.discardTitle` | 215 | 放弃修改 | Discard changes | 确认对话框标题 |
| `Docs.DiscardMsg` | `gui.docs.discardMsg` | 216 | 放弃未保存的修改？ | Discard unsaved changes? | 确认对话框正文 |
| `Docs.DiscardBtn` | `gui.docs.discardBtn` | 217 | 放弃 | Discard | 确认对话框确认钮 |
| `Common.Saved`（**新增**） | `gui.common.saved` | 70 | 已保存 | Saved | 保存成功的消息 |
| `Common.Edit`（**新增**） | `gui.common.edit` | 86 | 编辑 | Edit | 编辑钮 |
| `Common.Save`（已存在） | `gui.common.save` | 72 | 保存 | Save | 保存钮 |
| `Common.Saving`（已存在） | `gui.common.saving` | 71 | 保存中… | Saving… | 保存中 |
| `Common.Cancel`（已存在） | `gui.confirm.cancel` | 15 | 取消 | Cancel | 取消钮、确认对话框取消钮 |
| `Common.Loading`（已存在） | `gui.common.loading` | 37 | 加载中… | Loading… | 各加载态 |
| `Common.None`（已存在） | `gui.common.none` | 230 | 无 | none | 引用面板空列 |

**不搬运的 Vue 文案**：`gui.docs` 19 键全部搬，无遗漏；`DocsSection.vue` 模板里没有绕过字典的硬编码中文。

**新增的客户端键**（Vue 里没有，属于人话兜底；先例是 P1 的 `PageList.LoadFailed`，`Strings/zh-CN/Resources.json:31`）。文字按 ER-04 写，请主会话过目：

| 原生键 | zh | en | 用在哪 |
|----|----|----|----|
| `Docs.SaveFailed` | 保存失败——修改还在编辑框里，没有丢失。请重试；如果一直失败，详情见诊断日志。 | Failed to save — your edits are still in the editor. Try again; if it keeps failing, see the diagnostic log. | 保存遇到非服务端错误（连接被断、超时）。这一句要告诉用户「修改没丢」，所以不用通用键 |
| `Docs.Unreadable` | 项目仓不可读——检查路径或 doctor 后重试 | Project repo unreadable — check the path or run doctor and retry | 项目不可读时的分区空态。文字逐字取 `gui.ops.unreadable`（`zh-CN.mjs:14`、`en.mjs:14`）；P2 给每个分区各建一个同句或近句的键（`Ops.Unreadable` `Activate.Unreadable`，P2 设计 §2.3），这里照同一做法 |

读侧（取树 / 读文档 / 搜索 / 反链）遇到非服务端错误不另建键，直接用 P2 新增的通用键 `Common.RequestFailed`（P2 设计 §2.3）。

与 P2、P5 串表的对账（自检轮核对）：P2 设计 §2.3 的串表增量表里没有 `Common.Saved` `Common.Edit`，所以这两个键由本期新增；P5 设计 §2.3 写明这两个键「由 P3 交付……P5 复用、不重加」，三份文档一致。本期串表净增 **23 键**：19 个 `Docs.*` 搬运键、`Common.Saved` `Common.Edit`、新增的 `Docs.SaveFailed` `Docs.Unreadable`。

消息严重度（经 `host.ShowMsg(severity, text, autoClose)`，P2 的规则是成功类 `autoClose: true` 4 秒自动收、错误类手动关，P2 设计 §4.10 的「消息条上提」行）：保存成功是成功类；`Docs.LinkEscapes` 是错误类（手动关）；`Docs.NotMarkdown` 是警告类，`autoClose: true`，**按页面统一的 4 秒收**。Vue 的 warning 寿命是 6 秒（`store.js:84`），原生不为这一条消息向 P2 的消息条要「自定义时长」，差 2 秒登记在 §10。

## 5. 消费的接口（照 `server.js` 与 `lib/` 的真实实现）

全部在 `Infrastructure/EngineApi.Docs.cs`。响应信封 `{ok:true,result}`，DTO 从 `result` 取；失败时 `SendAsync` 抛 `EngineApiException`（既有口径，`Infrastructure/EngineApi.cs:153-160`）。

| 方法 | 端点 | 请求字段 | 响应字段（类型） |
|----|----|----|----|
| `GetDocTreeAsync` | `GET api/projects/{id}/docs` | — | `DocTree(string? Active, List<DocSection>? Sections)`；`DocSection(string Title, List<string> Files)`。`Title` 是服务端按当前语言给的显示串，客户端不重造。三种形态（实跑，附录 A.1 / A.9）：「引擎手册（engine/）」、「p3-docs（业务·激活）」、「node-nestjs-mongo（技术栈·链内）」；英文是「Engine manual (engine/)」「p3-docs (business · active)」「node-nestjs-mongo (techstack · in chain)」。拼法在 `lib/docs.js:84`，字典 `engine/cli/lib/lang/zh-CN.js:326-329` |
| `GetDocRawAsync` | `GET api/projects/{id}/doc?path={转义}&raw=1` | `path` | `DocRaw(string? Path, string? Title, string Raw, bool Editable)`。`Title` 是去掉 `.md` 的文件名 |
| `SaveDocAsync` | `PUT api/projects/{id}/doc` | `{path, content}` | `DocSaved(string? Path, int Bytes)` |
| `SearchDocsAsync` | `GET api/projects/{id}/search?q={转义}` | `q` | `SearchResult(string? Query, List<SearchHit>? Hits, bool Truncated)`；`SearchHit(string Path, int Line, string? Snippet)`。`Line` 从 1 起；`Snippet` 是命中行去首尾空白后截到 160 个字符 |
| `GetRefsAsync` | `GET api/projects/{id}/refs?path={转义}` | `path` | `DocRefs(string? Path, List<string>? Refs, List<string>? RefedBy)`。两个列表都是项目根相对路径，顺序照服务端 |

**不消费**：`GET .../{id}/doc` 不带 `raw=1` 的形态（返回 `html`）、`GET .../{id}/index-board`、`/dc/api/*`。

### 5.1 错误短句（除注明「未实跑」的一行外全部本轮实跑取得；客户端原样显示，不翻译）

| 场景 | 状态码 | zh | en | 界面上怎么到 |
|----|----|----|----|----|
| 项目未注册或已移除 | 404 | 项目不在注册表中 | Project not in the registry | 分区不显示；调 `RequestRefresh` 交给页面走 P2-08（D-P3-2 影响面） |
| 引擎不可用 | 503 | 自动探测失败：GUI 所在位置无 engine-manifest.json，请在设置页配置引擎位置（E-ROOT-2） | Auto-detection failed: no engine-manifest.json next to the GUI — configure the engine location in Settings (E-ROOT-2) | 状态面板主文本「引擎不可用」、副文本 = 这一句（与 P2 各分区同口径） |
| 项目根目录不存在 | 400 | --root 路径不存在：{绝对路径} | --root path does not exist: {绝对路径} | 界面到不了：这种项目的总览行带 `error`，分区走不可读态、不发请求（附录 A.6 里的 400 是直接调接口取到的） |
| 读非 `.md` 文件 | 500 | 仅支持 .md 文档 | Only .md documents are supported | 正文失败态 |
| 读到的路径是目录（未实跑，代码读到：`lib/docs.js:113`，字典 `engine/cli/lib/lang/zh-CN.js:333`、`engine/cli/lib/lang/en.js:333`） | 500 | 不是文件 | Not a file | 界面到不了：树只列文件，搜索命中的也只是文件 |
| 读非 `.md` 文件 | 500 | 仅支持 .md 文档 | Only .md documents are supported | 正文失败态 |
| 文件过大（超过 524,288 字节） | 500 | 文档过大（{n1} 字节 > {n2}） | Document too large ({n1} bytes > {n2}) | 正文失败态。这个状态造不出来：保存上限与读取上限是同一个数 |
| 文件不存在 | 500 | ENOENT: no such file or directory, stat '{绝对路径}' | 同左（Node 原始英文） | 正文失败态 |
| 路径越界 | 500 | 路径越界：{n1} | Path escapes the root: {n1} | 正文失败态 |
| 搜索词不足 2 个字符 | 500 | 搜索词至少 2 个字符 | Search term must be at least 2 characters | 按默认决策到不了（客户端不发）；见 R-5 |
| 反链缺 `path` | 400 | 需要 path（项目根相对 .md 路径） | path is required (a .md path relative to the project root) | 界面到不了 |
| 反链路径越界 / 非 `.md` | 400 | 路径越界：{n1} / 仅支持 .md 文档 | Path escapes the root: {n1} / Only .md documents are supported | 界面到不了 |
| **保存·白名单外路径** | 400 | 白名单外路径（workspace/ knowledge/ profiles/ engine/design/ CLAUDE.md）（E-DOC-1） | Path outside the whitelist (workspace/ knowledge/ profiles/ engine/design/ CLAUDE.md)（E-DOC-1） | 编辑框上方错误条。界面到不了（不可编辑的文档没有「编辑」钮），服务端与既有测试兜底（`engine/gui/test/improvements.test.js:190`） |
| **保存·扩展名不符** | 400 | 仅支持 .md / .yaml（E-DOC-3） | Only .md / .yaml are supported（E-DOC-3） | 同上 |
| **保存·缺参数** | 400 | 需要 path（相对路径）与 content（字符串） | path (relative path) and content (string) are required | 同上 |
| **保存·内容超限** | 400 | 内容超限：{n1} 字节 > {n2}（E-DOC-2） | Content too large: {n1} bytes > {n2} (E-DOC-2) | 编辑框上方错误条，**界面可达**：粘贴超过 524,288 字节的内容再保存 |
| 保存·路径越界 | 500 | 路径越界：{n1} | Path escapes the root: {n1} | 界面到不了 |
| 请求体不是合法 JSON | 400 | 请求体不是合法 JSON | Request body is not valid JSON | 界面到不了 |
| 请求体超限 | 无响应（连接被断） | — | — | 显示 `Docs.SaveFailed` |

英文短句里 `E-DOC-1` `E-DOC-3` 后面跟的全角括号是服务端字典的原样，不改。

## 6. 原生实现选型：逐区控件与布局

| 区 | 控件与布局 | AutomationId | 串键 / 数据 | 备注 |
|----|----|----|----|----|
| 分区外壳 | P2 `SectionBox`（`Prefix="Docs"`） | `DocsSection` / `DocsTitle` | `Docs.Title` | 登记表生成锚点胶囊；胶囊不设 Id，按名称（= `Docs.Title`）找，容器是 P2 的 `DetailNavPills` |
| 不可读行 | 一行 `TextBlock`，项目不可读时才有，此时工具条与两栏都不渲染 | `DocsUnreadableText` | `Docs.Unreadable` | 与 P2 的 `OpsUnreadableText` 同一种做法 |
| 工具条 | 横向 `StackPanel`，间距 8：`FileViewPane.ToolLeading` 插槽（搜索框、搜索钮、引用钮）+ 面板自己的编辑 / 保存 / 取消 | `DocsToolbar` | — | 选中文档前只有搜索框与搜索钮 |
| 搜索框 | `TextBox`，宽 240，占位文字 | `DocsSearchBox` | `Docs.SearchPlaceholder` | 回车触发 |
| 搜索钮 | 默认钮 | `DocsSearchBtn` | `Docs.SearchBtn` | 请求进行中禁用 |
| 引用钮 | 安静钮，展开时换选中样式 | `DocsRefsBtn` | `Docs.RefsBtn` / `Docs.HideRefs`，提示 `Docs.RefsTip` | 选中文档后才出现 |
| 编辑 / 保存 / 取消钮 | 编辑钮与保存钮是默认钮，取消是安静钮 | `DocsEditBtn` / `DocsSaveBtn` / `DocsCancelBtn` | `Common.Edit`（提示 `Docs.EditTip`）/ `Common.Save`·`Common.Saving` / `Common.Cancel` | 保存中保存与取消都禁用 |
| 引用面板 | `Border`（描边、圆角 8、内距 8,10、限高 220）裹 `ScrollView`，里头两列等宽 `Grid`，每列一个标题 + `ItemsRepeater`；加载与失败换成 P2 `StatePanel`（`Prefix="DocsRefs"`） | `DocsRefsPanel`；`DocsRefsState` / `DocsRefsStateText`；`DocsRefsByHead` `DocsRefsByList` `DocsRefsToHead` `DocsRefsToList`；条目 `DocsRefsItem` | `Docs.RefedBy` `Docs.RefsTo` `Common.None` `Common.Loading` | 条目的名称是完整路径 |
| 搜索结果 | `Border`（描边、圆角 8、限高 200）裹 `ScrollView`，里头计数行 + `ItemsRepeater`；失败换成 `StatePanel`（`Prefix="DocsSearch"`） | `DocsSearchList`；`DocsSearchCount`；`DocsSearchState` / `DocsSearchStateText`；条目 `DocsSearchHit` | `Docs.SearchHits` `Docs.SearchNoHits` | 条目的名称是「路径:行号」 |
| 两栏 | `Grid` 两列 `Auto`（`TreeWidth`，300）与 `*`，列间距 14，上留白 10 | — | — | 两个滚动盒各自 `MaxHeight`（560），同一行里自动等高 |
| 文档树 | `Border`（描边、圆角 8、内距 8）裹 `ScrollView` 裹 `ItemsRepeater` + `StackLayout`；节标题与组标题是 `TextBlock`，文件项是按钮；加载 / 空 / 失败换成 `StatePanel`（`Prefix="DocsTree"`） | `DocsTree`；`DocsTreeState` / `DocsTreeStateText`；列表 `DocsTreeList`；`DocsTreeSection` `DocsTreeGroup` `DocsTreeItem` | `Common.Loading` `Docs.NoDocs` | 文件项名称是文件名 |
| 正文阅读 | `Border`（描边、圆角 8、内距 16,20）裹 `ScrollView` 裹 `MarkdownView`；未选 / 加载 / 失败换成 `StatePanel`（`Prefix="DocsState"`） | `DocsContent`；`DocsState` / `DocsStateText`；`DocsMarkdown` | `Docs.PickDoc` `Common.Loading` | |
| 编辑框 | 同一个右侧盒子里换成多行 `TextBox` | `DocsEditor` | — | 上方的错误条是 `InfoBar`，Id `DocsEditBar` |
| 确认对话框 | P2 `ConfirmDialog` 二选形态 | `ConfirmTitle` `ConfirmMessage` `ConfirmCancelBtn` `ConfirmOkBtn` | `Docs.DiscardTitle` `Msg` `Btn`、`Common.Cancel` | 必须消失于 UIA 树（§8） |

**本期不用的东西**：`AdaptiveGridLayout`（树、结果、反链都是纵向列表，不是卡片网格）；`WrapLayout`（引用面板是固定两列）；`ChipVm`（文档分区没有芯片）。`ListView` 与 `TreeView` 也不用：树是三层平铺的结构，不是可展开的层级，`TreeView` 的展开折叠与选择模型都用不上。

**用到的既有样式**：`CardStrokeColorDefaultBrush`（盒边框）、`CardBackgroundFillColorSecondaryBrush`（当前文件项底、代码块底、表头底）、`SubtleFillColorSecondaryBrush`（按钮悬停，已在 `QuietButtonStyle` 里）、`AccentTextFillColorPrimaryBrush`（节标题、链接、命中路径、反链条目）、`TextFillColorSecondaryBrush`（组标题、引用块、各种说明文字）、`DividerStrokeColorDefaultBrush`（标题下分隔线）、`SystemFillColorCriticalBrush`（不直接用，错误走 `InfoBar`）。新加的样式只有三个，都 `BasedOn` 既有键：树当前项按钮样式（基于 `QuietButtonStyle`）、代码块文字样式（基于 `MonoCaptionStyle`）、二级标题样式（基于 `BodyStrongTextBlockStyle`）。

## 7. 新增 AutomationId 清单（36 个，前缀 `Docs`；P2 的 `Confirm*` 四个是沿用，不计入）

| Id | 元素 | 名称属性 |
|----|----|----|
| `DocsSection` / `DocsTitle` | 分区根 / 标题 | 标题文字 |
| `DocsUnreadableText` | 项目不可读时的一行文本 | = `Docs.Unreadable` |
| `DocsToolbar` | 工具条容器 | — |
| `DocsSearchBox` / `DocsSearchBtn` | 搜索框 / 搜索钮 | 搜索钮名称 = `Docs.SearchBtn` |
| `DocsSearchList` / `DocsSearchCount` | 搜索结果容器 / 计数行 | 计数行文字 |
| `DocsSearchState` / `DocsSearchStateText` | 搜索失败的状态面板 / 其文本 | 服务端短句，或「引擎不可用」加副文本 |
| `DocsSearchHit` | 搜索命中按钮 | `路径:行号` |
| `DocsRefsBtn` | 引用钮 | 名称 = `Docs.RefsBtn` 或 `Docs.HideRefs` |
| `DocsRefsPanel` | 引用面板容器 | — |
| `DocsRefsState` / `DocsRefsStateText` | 引用面板加载或失败的状态面板 / 其文本 | 状态文字 |
| `DocsRefsByHead` / `DocsRefsByList` / `DocsRefsToHead` / `DocsRefsToList` | 两列的标题与列表 | 标题文字带数量 |
| `DocsRefsItem` | 反链条目按钮 | 完整路径 |
| `DocsTree` / `DocsTreeList` | 树容器 / 列表 | — |
| `DocsTreeState` / `DocsTreeStateText` | 树的状态面板 / 其文本 | 状态文字 |
| `DocsTreeSection` / `DocsTreeGroup` / `DocsTreeItem` | 节标题 / 组标题 / 文件项按钮 | 节标题文字 / 组路径 / 文件名 |
| `DocsContent` / `DocsMarkdown` | 正文容器 / `MarkdownView` 根 | — |
| `DocsState` / `DocsStateText` | 正文的状态面板 / 其文本 | 状态文字 |
| `DocsEditor` / `DocsEditBar` | 编辑框 / 保存错误条 | — |
| `DocsEditBtn` / `DocsSaveBtn` / `DocsCancelBtn` | 三个按钮 | 按钮文字 |

36 个的构成：分区外壳 3、`FileViewPane` 17（工具条 1、树 7、正文 4、编辑 2、三个按钮 3）、文档分区独有 16（搜索 7、引用 9）。状态面板一律是「面板 + 文本」两个 Id，照 P2 `StatePanel` 的 `{前缀}State` / `{前缀}StateText`（P2 设计 §4.10）。`FileViewPane` 的 17 个 Id 跟着 `IdPrefix` 走；P5 传别的前缀就能同页共存（D-WN-20.2），代入后即 `StackDetailFileTree`、`StackDetailFileTreeItem`……与 P5 设计列的角色名一致（P5 设计 §4.2）。列表项统一用容器 Id，靠名称找具体一项。

## 8. 冒烟断言面（`tools/smoke-ui/Program.cs` 追加一段）

### 8.1 总则

- 追加在既有断言之后，标号 `P3-xx`（不用字母顺延：P2 追加的是 I–N 段，P2 设计 §5.1；P5 用 `P5-x`）。本期排在 P2 的段之后。冒烟脚本本体（`smoke-ui.ps1`）不改。
- 期望文案一律运行时从串表读（`LoadResw` 的键清单加上本期新键），服务端短句一律运行时调接口取，驱动里零硬编码文案。
- 「关掉 / 切走 / 保存」类交互必须断言原元素已从 UIA 树消失或新元素已上屏（`engine/gui-winui/README.md:83-84`）。对话框在「本进程全部顶层窗口」域里找并断言消失，直接用 P2 抽出的通用等待 `WaitGone`（P2 设计 §5.4；做法源自 `tools/smoke-ui/Program.cs:398-418`）。
- **驱动辅助函数不重复写**：P2 落地的 `ClickCard(window, title)`、`SetValue(el, text)`、`WaitGone(probe, ms)`、`Http(method, path, body)`（P2 设计 §5.4）本期直接用。P3 自己需要新增的只有一个：按 TextPattern 取 `RichTextBlock` 文本的查找函数——且仅当 §8.4 第一项探明的结论是「名称读不到文本」时才写。
- **消息条文字的断言有一处依赖**：`InfoBar.Message` 是否以文本元素暴露。这与 P2 的 R-5 ② 是同一个未知（P2 设计 §7），P2 先落地、先见分晓；退路与 P2 相同——只断言 `DetailMsgBar` 在档，加服务端回读。
- **实例归属守卫**：驱动发第一个请求之前，先确认自己启动的实例真的在应答（§12 R-9 的教训）。壳的启动语义是「端口探活 → 占用即复用」（`engine/gui-winui/README.md:106`），端口被占时应用会直接用别人的服务，所以这一步不能省：`smoke-ui.ps1:31-36` 已有「端口空闲」前置，驱动侧再加一道「`GET /api/settings` 的 `effectiveRoot` 等于本次发布目录下的 `engine-root`」的核对。
- 加载态不做冒烟断言：本地请求毫秒级完成，UIA 轮询抓不到；归代码审阅与真机肉眼。

### 8.2 夹具（全部落在隔离工作目录；状态经服务端真实端点构造）

| 编号 | 构造 | 用途 | 证据 |
|----|----|----|----|
| F1 | 既有 F 段注册的「随发引擎根」项目，不动 | 文档树恰好一节一文件 `engine/doc-center/NOTICE.md`，**不可编辑**（不在白名单内） | 附录 A.6：`{"active":"","sections":[{"title":"引擎手册（engine/）","files":["engine/doc-center/NOTICE.md"]}]}` |
| F2 | `POST /api/projects/wizard`：`name=p3-docs`、`note=p3-docs-fixture`、`parentDir=<隔离 tmp>\p3-inc`（驱动先建目录）、`idea=<一句固定的中文>`；再 `POST .../{id}/activate` `{business:"p3-docs", stacks:[]}` | 有内容、全部可编辑的文档树。零栈孵化后项目是未激活的，树只有根 `CLAUDE.md` 一节；激活业务 profile 后才有第二节 10 个文件 | 附录 A.1；激活返回 `status:"activated"`，激活后 doctor PASS 14/0/0 |
| F3 | 对 F2 项目 `PUT .../doc` 两篇：`profiles/p3-docs/knowledge/service-pool/index.md` 写入指向 `../architecture-choices/index.md` 的链接；`profiles/p3-docs/knowledge/business-concepts/index.md` 写入「渲染样例」（标题、引用块、嵌套列表、有序列表、管道表格、围栏代码、粗体、斜体、行内代码、删除线、任务项、front matter 以外的全部块；链接覆盖：相对 `.md`、根相对 `/CLAUDE.md`、页内锚点、非 `.md`、越界、外链；另含中文、引号、反斜杠、表情） | 渲染与链接断言的数据源；反链非空 | 附录 A.3 |
| F4 | 驱动建 `<隔离 tmp>\p3-empty-proj\.claude\` 空目录后 `POST /api/projects` | 「无文档」空态 | 附录 A.6：`{"active":"","sections":[]}` |
| F5 | 驱动建 `<隔离 tmp>\p3-gone-proj\profiles\` 后 `POST /api/projects`，再删掉该目录 | 项目不可读 | 附录 A.6：总览行带 `error`；文档族全部 400 |
| F6 | **放在最后一步**，照 P2 的可逆做法（P2 设计 §5.2 的「引擎不可用」一行）：把 `<发布目录>/engine-root` 整目录复制到 `<隔离 tmp>/engine-tmp`；`PUT /api/settings {engineRoot:<engine-tmp>}`；删掉 `engine-tmp`；再 `PUT /api/settings {theme:<当前值>}`——**第四步不能省**，服务端缓存着已加载的引擎，只有再一次 PUT 才重新解析。恢复是 `PUT {engineRoot:null}` | 引擎不可用态 | 附录 A.6：文档族读全部 503 |

F4、F5 是「手写目录」的两处例外，理由分别是：没有任何端点能造出零文档的项目（孵化必写 `CLAUDE.md`）、没有端点会删项目目录。两者动的都是隔离工作目录里的临时副本。F6 不写项目仓文件、不破坏发布闭包，可逆。F2 的激活结果不得预设：门禁结果是 PASS、WARN 还是被拒，实施时在隔离实例实跑后写进实施记录（D-WN-19.3）。

**与 P2 夹具的关系**：编号 F1 与 P2 的 F1 是同一个项目（既有 F 段注册的随发引擎根）。P2 的 F2（`smoke-wiz`）在它自己的 N 段里被逐个破坏（删目录、`DELETE`），本期跑到时已经不在，所以本期另起 F2。不必特意用「带栈孵化」当夹具：带栈孵化的项目文档树同样只有两节（栈的文件挂在 `.claude/` 下，附录 A.9），多不出断言面。

**反链缓存时序**：F3 的 `PUT` 必须排在驱动或界面第一次调 `.../refs` 之前——先取过反链再保存，10 秒内拿到的是旧值（附录 A.4）。

**P2 既有断言的随动修改**（本期落地时一并做，否则 P2 的冒烟会红）：P2 的 I-4 断言「`DetailNavPills` 下有两枚胶囊」（P2 设计 §5.3）在文档分区登记后变成三枚。随动的改法是**按名称「包含」，不再数枚数**：断言胶囊名称包含 `Ops.Title`、`Report.BadgeActive`、`Docs.Title`。不写成「恰好三枚」的理由：P4 的设计全文没有提到 I-4，冒烟 18 条里也没有胶囊断言（评审复核时用脚本数的）——写成「恰好三枚」，P4 落地时这条断言会再红一次而没有谁认领；写成「包含」，后来者各自断言自己那一枚（本期是 P3-01）就够了，不必再动 I-4。「恰好」换成「包含」少的是「没有多出未知胶囊」这层保证，换来的是后来者不必再改，覆盖面由各期自己的断言补上。更省事的做法是 P2 一开始就把 I-4 写成「包含」，那样连本期这次随动都不需要，列入 §14 对 P2 的要求。P2 的其余断言按设计看不受影响（它们的夹具都走接口，不经过文档分区）——这是读 P2 设计得出的判断，没有实跑；本期首跑若连带变红，逐条登记进实施记录。

### 8.3 断言（24 条）

记号：**上屏** = 元素在树上且文本正确；**消失** = `WaitGone` 确认；**回读** = 服务端状态核对（`Http`）。

| 编号 | 操作 | 断言 |
|----|----|----|
| P3-01 | F2 做完后回列表页点刷新，`ClickCard(…, "p3-docs-fixture")` | 详情页头上屏（P2 的 Id）；`DetailNavPills` 下有一枚名称 = 串表 `Docs.Title` 的胶囊；点它后 `DocsSection` 的上沿进入窗口可视范围 |
| P3-02 | 等树就绪 | `DocsTreeList` 里 `DocsTreeSection` 恰好 2 个，第一个的名称 = 运行时 `GET docs` 的 `sections[0].title`；`DocsTreeItem` 的个数 = 运行时 `sections` 全部文件数之和；名称为 `idea.md` 的项存在；`DocsTreeState` 不在树上 |
| P3-03 | 点 `idea.md` | 正文里能读到标题「想法（孵化种子）」与 F2 传入的那句 `idea`；`DocsRefsBtn` 与 `DocsEditBtn` 上屏，名称分别等于串表 `Docs.RefsBtn`、`Common.Edit`；`DocsState` 不在树上 |
| P3-04 | 回列表进 F1 那个项目的详情，点 `NOTICE.md` | `DocsRefsBtn` 在、**`DocsEditBtn` 不在树上** |
| P3-05 | 回 F2 详情，点 `business-concepts/index.md` | 渲染样例逐块在屏：标题文字、引用块文字、两个无序项与一个嵌套项、两个带序号的有序项、表格四个单元格文字、代码块里的整行代码逐字相等、粗体 / 斜体 / 行内代码 / 删除线 / 任务项的文字；`<name>` 按字面显示 |
| P3-06 | 点样例里指向 `../design-decisions/index.md` 的链接 | 正文换成目标文档的标题；原链接文字从树上消失 |
| P3-07 | 点越界链接 | 页面消息条文字 = 串表 `Docs.LinkEscapes` 代入该 `href`；正文不变 |
| P3-08 | 点非 `.md` 链接 | 消息条文字 = 串表 `Docs.NotMarkdown` 代入解析出的目标路径；正文不变 |
| P3-09 | 点页内锚点链接 | 目标标题的上沿在正文盒的可视范围内；**`ListSummary` 不在树上**（应用没有被踢回列表） |
| P3-10 | 搜索框写入「占位」后点搜索 | `DocsSearchList` 上屏；`DocsSearchCount` 文字 = 串表 `Docs.SearchHits` 代入运行时 `GET search` 的命中数；第一条 `DocsSearchHit` 的名称 = 运行时结果第一条的 `路径:行号` |
| P3-11 | 点一个命中 | `DocsSearchList` 从树上消失；正文换成该文档 |
| P3-12 | 搜索一个肯定不存在的词 | `DocsSearchCount` 文字 = 串表 `Docs.SearchNoHits` |
| P3-13 | 搜索框只写一个字符后点搜索 | `DocsSearchList` **不出现**（与 Vue 一致的静默） |
| P3-14 | 打开 `architecture-choices/index.md`，点引用钮 | `DocsRefsPanel` 上屏；`DocsRefsByHead` 文字 = 串表 `Docs.RefedBy` 代入运行时 `GET refs` 的 `refedBy` 条数；`DocsRefsItem` 的名称等于 `refedBy[0]`；`DocsRefsToHead` 代入 `refs` 条数，为 0 时 `DocsRefsToList` 里能读到串表 `Common.None`；引用钮名称变成 `Docs.HideRefs` |
| P3-15 | 点那个反链条目，再点引用钮 | 点条目后正文换成目标文档标题且 `DocsRefsPanel` 仍在；再点引用钮后 `DocsRefsPanel` 从树上消失 |
| P3-16 | 打开 `idea.md`，点编辑 | `DocsEditor` 上屏，`DocsEditBtn` 消失，`DocsSaveBtn` `DocsCancelBtn` 上屏；编辑框的值与运行时 `GET doc raw=1` 的 `raw` **逐字相等** |
| P3-17 | 编辑框改成一段含中文、引号、反斜杠、换行、表情的新文本后点保存 | 双重确认：服务端回读 `GET doc raw=1` 与写入文本逐字相等；界面上 `DocsEditor` `DocsSaveBtn` `DocsCancelBtn` 消失，正文能读到新文本，消息条文字 = 串表 `Common.Saved` |
| P3-18 | 再进编辑、改一个字、点取消 | 「本进程全部顶层窗口」域里出现对话框：`ConfirmTitle` = 串表 `Docs.DiscardTitle`、`ConfirmMessage` = `Docs.DiscardMsg`、`ConfirmCancelBtn` 名称 = `Common.Cancel`、`ConfirmOkBtn` 名称 = `Docs.DiscardBtn`，且取消钮在确认钮左侧；点取消后对话框消失、`DocsEditor` 仍在且值未变；再点取消、点 `ConfirmOkBtn` 后**对话框消失且 `DocsEditor` 消失**，正文是上次保存的内容 |
| P3-19 | 进编辑不改任何字，点取消 | 1 秒内没有出现对话框，`DocsEditor` 消失 |
| P3-20 | 进编辑并改字，然后点树里另一个文件 | 出现确认对话框；点取消后对话框消失，`DocsEditor` 仍在、值未变，正文标题没变 |
| P3-21 | 进编辑，把值设成 600,000 个 `a`，点保存 | `DocsEditBar` 上屏，文字 = 驱动用同样内容调 `PUT` 拿到的 `error`（含 `E-DOC-2` 与字节数）；`DocsEditor` 仍在且值的长度仍是 600,000 |
| P3-22 | 进 F4（空文档项目）的详情 | `DocsTreeStateText` 文字 = 串表 `Docs.NoDocs`；`DocsSearchBox` 在；`DocsTreeItem` 不在树上 |
| P3-23 | 进 F5（目录已删）的详情 | `DocsUnreadableText` 文字 = 串表 `Docs.Unreadable`；**`DocsToolbar` `DocsTree` `DocsState` 都不在树上**（没有发请求、没有一直转的加载态）；回读：该项目的 `GET docs` 是 400 |
| P3-24 | **放最后**：先进 F2 详情、等树就绪；驱动做 F6 的四步；再点树里任一文件 | `DocsStateText` 文字 = 串表 `PageList.EngineDown`；`DetailState` **不在树上**（是分区级的态，不是页级的）；恢复引擎位置后回读 `GET /api/settings` 的 `ok` 为真 |

P3-17 的逐字相等同时验证了 D-P3-9：保存后的磁盘内容与用户输入一致，没有出现替换字符。P3-24 之所以要先开页再破坏引擎，见 D-P3-8 第 4 条末尾：页面若在这时重拉总览，先出现的是页级的引擎不可用态，分区级的态就到不了。

**可选加做**（不计入通过线，做了记进实施记录）：P3-21 之后把值设成 524,288 个换行再保存，断言 `DocsEditBar` 文字 = 串表 `Docs.SaveFailed` 且编辑框值未变（请求体超限、连接被断的兜底路径）。

**不自动化、转真实输入**：点外链（会真的拉起用户机器上的浏览器或邮件客户端，冒烟不碰）；滚轮与滚动链接；对话框的 Esc、回车与遮罩点击（遮罩那一条的判法见 §9 的 G10）。

### 8.4 开工第一件事：把三个 UIA 未知项探明

下面三项本轮没有实证，实施者在写断言之前先用一个样例文档 dump UIA 树（`DumpTree`，`tools/smoke-ui/Program.cs:319-337`）看清楚，结论写进实施记录。前两项是 `RichTextBlock` 特有的，只有 P3 会碰到；第三项与 P2 共用：

| 未知项 | 影响 | 探明后的两条路 |
|----|----|----|
| `RichTextBlock` 的文本在 UIA 里怎么读（名称是否等于文本，还是只能走 TextPattern） | P3-03、05、06、11、15、17 的「正文里能读到…」 | 名称可读就沿 `FindByName`；否则给驱动加一个按 TextPattern 取文本再比对的查找函数 |
| `RichTextBlock` 里的 `Hyperlink` 在 UIA 里怎么暴露、能不能 Invoke（元数据里没有 `HyperlinkAutomationPeer`） | P3-06 ~ 09 | 能 Invoke 就自动化；到不了就按 TextPattern 取范围的子元素；都不行则这四条转真实输入复验，并把树 dump 作为「UIA 不可达」的证据记下 |
| `TextBox` 的值能不能经 ValuePattern 写入 | P3-10、13、17 ~ 21、24 | 这一项与 P2 共用：P2 先落地 `SetValue` 辅助函数，R-5 ① 已把「WinUI 各控件实际支持哪些 UIA 模式」列为未实证（P2 设计 §5.4 的 `TrySelect` 行与 §7 的 R-5）。P2 探明后直接沿用它的结论；P2 若走了「聚焦后真实键盘输入」的退路，本期照做 |

### 8.5 反向验证

对每一组断言做一次「故意弄坏 → 同一驱动 → 恰好失败在这一组」。弄坏的手法与预期失败项：

| 弄坏什么 | 应当恰好失败的断言 |
|----|----|
| 树节点生成时丢掉第二个节之后的内容 | P3-02 |
| 可编辑判定取反 | P3-04（出现「编辑」钮）、P3-16 |
| 链接点击不上抛 | P3-06、07、08、09 |
| 搜索命中后不隐藏结果面板 | P3-11 |
| 引用钮切换时不收起面板 | P3-15 |
| 保存时不发 `PUT` | P3-17（服务端回读不等） |
| 「取消」不弹确认 | P3-18、P3-20；P3-19 不受影响 |
| 确认后不退出编辑态 | P3-18（对话框消失了但编辑框还在） |
| 保存失败后清空编辑框 | P3-21 |
| 不可读分支照搬 Vue（照常发请求、显示加载态） | P3-23 |
| 空文档项目的空态文案取错键 | P3-22 |
| 503 不分流成「引擎不可用」、原样显示短句 | P3-24 |
| 锚点胶囊没有带上文档分区 | P3-01，以及 P2 的 I-4（随动改成「包含」之后） |

反向验证的构建只发到 `%LOCALAPPDATA%/Temp/` 下的临时目录，验证完即弃；记录每组「弄坏的构建失败在哪几条、正常构建全过」。

## 9. 真机验收清单（给独立验收员）

前置：用一个**副本**项目（复制到任意临时目录再接入工作台），不要拿真实项目仓做写操作。每条写了怎么判；判不过就记 FAIL 并写明现象。

**A. 进出与结构**

| # | 操作 | 通过标准 |
|----|----|----|
| A1 | 列表里点一个已激活的项目 | 进入详情页，「项目」页签高亮，右下没有悬浮加号 |
| A2 | 点页头的锚点胶囊「文档」 | 页面滚到「文档」分区，标题「文档」在视口顶部 |
| A3 | 从上往下看文档分区 | 依次是工具条、两栏；左栏约 300 宽、右栏铺满剩余宽度；整区铺满页面宽度，没有整体偏右 |
| A4 | 点页头「← 项目列表」 | 回到列表，列表重建 |

**B. 文档树**

| # | 操作 | 通过标准 |
|----|----|----|
| B1 | 看树 | 每节有标题（如「引擎手册（engine/）」「某项目（业务·激活）」；项目自己的 `profiles/` 下有栈目录时还多一节「某栈（技术栈·链内）」，排在业务那一节之前），下面按目录分组，文件只显示文件名 |
| B2 | 鼠标停在文件项上 | 提示显示完整路径 |
| B3 | 点一个文件 | 正文显示该文档；树里这一项高亮；同一文件名出现在多个目录时高亮的是点的那一个 |
| B4 | 找一个白名单外的文档（如 `engine/INDEX.md` 或根 `README.md`）打开 | 有「引用」钮，**没有**「编辑」钮 |
| B5 | 找一个 `profiles/` 下的文档打开 | 有「编辑」钮，提示是「就地编辑保存（白名单内 .md）」 |
| B6 | 一个没有任何 `.md` 的项目（或零栈孵化未激活的项目对照看） | 前者树里显示「无文档」 |
| B7 | 项目目录被移走后再打开它的详情 | 文档区显示「项目仓不可读——检查路径或 doctor 后重试」，没有搜索框，没有一直转的「加载中…」 |

**C. 阅读**

| # | 操作 | 通过标准 |
|----|----|----|
| C1 | 打开一篇长文档 | 标题分级清楚（一级最大、下面有分隔线；二级其次）；段落、引用块（左侧竖线）、代码块（等宽、浅底）、表格（有网格线、表头有底色）都在 |
| C2 | 看表格 | 单元格文字换行、整张表不超出右栏、没有横向滚动条；窄列（序号、状态）不被撑得很宽 |
| C3 | 看长代码行 | 自动换行，不出横向滚动条；文字可选中 |
| C4 | 找一篇带 YAML front matter 的文档（`INDEX.md`） | 开头的 YAML 以等宽块完整显示 |
| C5 | 找嵌套列表、有序列表、任务列表、删除线 | 嵌套层级有缩进；序号从原文的起始号开始；任务项有勾选图标；删除线有横线 |
| C6 | 找含 `<name>` 这类占位符的文档 | 按字面显示，没有被当成标签吞掉 |
| C7 | 找含图片语法的文档 | 显示图片图标加替代文字；没有发起任何图片请求（断网也能正常显示） |
| C8 | 选一段跨多段的文字复制 | 能跨相邻段落连续选中；遇到代码块或表格处选择中断属于已知限制 |
| C9 | 中文段落里有硬换行 | 换行处不多出空格 |
| C10 | 明暗主题各看一遍 | 文字、底色、描边随主题变；没有刺眼的硬编码色 |

**D. 链接**

| # | 操作 | 通过标准 |
|----|----|----|
| D1 | 点指向另一篇 `.md` 的相对链接 | 就地打开目标文档 |
| D2 | 点「`路径.md#锚点`」形式的链接 | 打开目标文档并滚到对应标题 |
| D3 | 点页内锚点链接 | 当前文档滚到对应标题；**应用还在详情页**，没有被踢回列表 |
| D4 | 点 `http(s)` 外链 | 系统浏览器打开新标签；应用界面不变 |
| D5 | 点 `mailto:` 链接 | 系统邮件应用被唤起或提示选择应用；应用界面不变 |
| D6 | 点一个越出项目根的链接 | 顶部出现红色消息「链接越出项目根：…」，手动可关 |
| D7 | 点一个指向非 `.md` 文件的相对链接 | 顶部出现警告「非 Markdown 文档，未打开：…」，约 4 秒自动消失（与成功消息同一时长） |
| D8 | 含 `javascript:` 等其它协议的「链接」 | 显示为普通文字，不可点 |

**E. 全文搜索**

| # | 操作 | 通过标准 |
|----|----|----|
| E1 | 输入一个确定存在的词，回车 | 工具条下方出现结果面板，首行「N 个文件命中」，N 与在项目目录里搜到的文件数一致；每条显示路径、行号与片段 |
| E2 | 点一个命中 | 结果面板消失，打开该文档 |
| E3 | 输入肯定不存在的词，回车 | 显示「无命中」 |
| E4 | 只输入一个字符，回车或点搜索 | 没有任何反应（与 Vue 一致） |
| E5 | 与 Vue 客户端开同一个项目搜同一个词 | 两边命中的文件与行号一致 |

**F. 引用反链**

| # | 操作 | 通过标准 |
|----|----|----|
| F1 | 没选文档时看工具条 | 没有「引用」钮 |
| F2 | 打开一篇被别的文档链接的文档，点「引用」 | 面板出现，左列「引用本文件（N）」列出引用它的文件，右列「被本文件引用（M）」列出它引用的文件；没有的一列显示「无」 |
| F3 | 点面板里一个条目 | 打开那篇文档，面板还在，两列内容随新文档更新 |
| F4 | 再点「收起引用」 | 面板消失，钮名变回「引用」 |
| F5 | 打开面板 → 编辑当前文档加一个指向另一篇的链接 → 保存 | 保存成功；引用面板最多 10 秒内更新出新链接（服务端有 10 秒缓存，10 秒内仍是旧值不算失败） |

**G. 就地编辑与保存**

| # | 操作 | 通过标准 |
|----|----|----|
| G1 | 打开可编辑文档，点「编辑」 | 出现等宽编辑框，内容与磁盘原文一致；「编辑」钮消失，出现「保存」「取消」 |
| G2 | 改几个字点「保存」 | 顶部出现「已保存」并约 4 秒后消失；编辑框消失；正文显示新内容；到磁盘上确认文件已更新，中文与表情没有变成乱码 |
| G3 | 进编辑、改字，点「取消」 | 弹出「放弃修改 / 放弃未保存的修改？」，页脚「取消」在左、「放弃」在右；点「取消」留在编辑态，内容还在；再点一次「取消」后点「放弃」，对话框关闭、编辑框消失、正文是上次保存的内容 |
| G4 | 进编辑、不改任何字、点「取消」 | 不弹对话框，直接退出编辑 |
| G5 | 进编辑、改字，然后点树里另一篇 | 弹出确认；点「取消」留在当前文档，编辑内容还在；点「放弃」切到新文档 |
| G6 | 进编辑，粘贴一大段超过 512KB 的文字，点「保存」 | 编辑框上方出现红色错误「内容超限：… 字节 > 524288（E-DOC-2）」；**仍在编辑态，内容一字未少** |
| G7 | 把磁盘上的文件用外部编辑器改掉，再在应用里点「编辑」 | 编辑框里是磁盘上的最新内容，不是打开时的旧内容 |
| G8 | 保存一个不可编辑的文档 | 界面没有入口（与 B4 一致）；用接口工具直接 `PUT` 白名单外路径，返回「白名单外路径（…）（E-DOC-1）」 |
| G9 | 进编辑后点页头「← 项目列表」 | 直接离开（未保存修改会丢，已知限制） |
| G10 | 进编辑、改字、点「取消」，再点对话框外的遮罩 | 关或不关以 R-16 的定稿为准，两种都算通过：关了必须等同取消（编辑框还在、内容未变）；不关则对话框还在。出现第三种——对话框关了且编辑框也没了，等于替用户确认了「放弃」——记 FAIL |

**H. 状态与滚动**

| # | 操作 | 通过标准 |
|----|----|----|
| H1 | 把文档目录里一个文件删掉，再在应用里点它 | 正文显示一行错误文字（文件不存在），应用不崩 |
| H2 | 鼠标停在正文上滚到底，继续滚 | 正文滚到头后页面接着往下滚，不卡住 |
| H3 | 对树、引用面板、搜索结果、编辑框各做一遍 H2 | 同上 |
| H4 | 打开一篇很长的文档时盯着看 | 先是转圈的加载提示，随后内容出现，不闪白 |
| H5 | 在设置页把语言切到 English，再进详情的文档分区 | 分区标题、占位、按钮、空态全部是英文；服务端的错误句子也是英文 |

**I. 与 Vue 对照**

| # | 操作 | 通过标准 |
|----|----|----|
| I1 | 同一个项目，两边各看文档树 | 节、组、文件的次序与数量一致 |
| I2 | 两边各做一次全文搜索 | 命中的文件与行号一致 |
| I3 | 两边各看同一篇的反链 | 两列内容一致 |

**I 系里允许的差异**（不算失败）：原生多渲染了嵌套列表、删除线、任务列表、front matter；原生把非 `.md` 的相对链接也显示成链接；原生的中文硬换行处没有多余空格；原生不显示语法高亮、不画 mermaid 图。

## 10. 与 Vue 对照的差异登记

| # | 面 | Vue 现状（证据） | 原生 | 性质 |
|----|----|----|----|----|
| 1 | 不可读项目的树 | 永远「加载中…」（`DocsSection.vue:23`、`:242`） | 显示不可读空态，不发请求 | 纠错 |
| 2 | 搜索失败 | 显示「无命中」（`DocsSection.vue:104-106`、`:231`） | 显示服务端短句 | 纠错 |
| 3 | 点「编辑」时读原文失败 | 无任何显示（`DocsSection.vue:74-76`、`:256-257`） | 消息条显示短句 | 纠错 |
| 4 | 有保存错误时点「取消」 | 不确认直接丢弃（`DocsSection.vue:93`） | 改过就确认 | 防丢失 |
| 5 | 编辑态下切换文档 | 直接丢弃修改（`DocsSection.vue:46`） | 先确认 | 防丢失 |
| 6 | 未修改时点「取消」 | 也弹确认 | 直接退出 | 少打扰 |
| 7 | 页内锚点链接 | 改了地址栏 hash，被路由当成未知地址**推断会退回列表**（`router.js:18-20`、`:23`；静态推断，未在浏览器实跑） | 文档内滚到标题 | 纠错 |
| 8 | 相对链接的可点范围 | 只有 `.md` 结尾的相对目标是链接（`lib/md.js:50`） | 全部相对链接都是链接 | 范围变宽，非文档目标有现成提示 |
| 9 | 渲染 | 简化渲染器：列表拍平、无删除线 / 任务列表 / front matter、HTML 字面（`lib/md.js:66-146`） | CommonMark 加五个扩展 | 预期差异 |
| 10 | 中文段落的硬换行 | 多一个空格（`lib/md.js:143`） | 不多空格 | 改进 |
| 11 | 语法高亮、mermaid | 装了依赖就有 | 都没有，mermaid 按代码块显示 | 路线总纲明确不做（`00-roadmap.md:55`、`:66`） |
| 12 | 图片 | 显示成一个感叹号加替代文字 | 图标加替代文字 | 都不显示图片 |
| 13 | 文字选择 | 整篇连续 | 相邻段落间连续，代码块与表格处中断 | 限制 |
| 14 | 链接的键盘访问 | 可 Tab 到 | `RichTextBlock` 的行内链接不可聚焦 | 限制 |
| 15 | 离开页面时的未保存修改 | 丢 | 丢 | 一致，已知缺口 |
| 16 | 保存后同页的「历史」分区 | 不刷新 | 不刷新 | 一致 |
| 17 | 告警类消息 | 6 秒自动消失 | 4 秒自动消失（与 P2 消息条的成功类是同一个时长口径，不为一条消息另开时长） | 微小差异 |
| 18 | 激活组合变了之后 | 树不重取，要到重进页面 | 总览行的激活链变了就重取树 | 改进（由 P2 的分区契约带来） |
| 19 | 引擎不可用时正文显示什么 | 直接显示服务端那一句（`DocsSection.vue:54-57`） | 主文本「引擎不可用」、副文本才是那一句（沿 P1 既例与 P2 各分区的口径） | 一致性：同一页各分区口径一致 |
| 20 | 确认对话框点对话框外的遮罩 | 点遮罩即关，等同取消（`engine/gui/src/components/ConfirmDialog.vue:31`） | 本期不依赖：按 `ContentDialog` 的原生行为是点遮罩不关闭；P2 的 `ConfirmDialog` 若实现了遮罩点击，则与 Vue 一致 | 待定，口径见 R-16 |

**与总体设计的差异**（须上报）：

| # | 项 | 总体设计怎么说 | 本文怎么做 |
|----|----|----|----|
| a | INDEX 板 | P3 不消费（D-WN-18.5） | 与总体设计一致；与 ask 的范围句冲突，登记 R-2 |
| b | 分区契约里的「做了写操作就上抛」 | `10-design-overview.md:200` | 文档保存是写操作但不上抛，理由是实测它不改总览行、Vue 也不上抛；登记 R-4 请确认 |
| c | `MarkdownView`「输出富文本块」 | `10-design-overview.md:255` | 根是块级列表而不是单个 `RichTextBlock`（表格与代码块进不了行内集合），文本块仍是 `RichTextBlock` |

## 11. 后端变更

**本期不申请任何后端变更。** 下面四处是本轮在隔离实例上实跑发现的服务端既有问题，Vue 客户端今天同样受影响；第五条是范围事实。登记下来供主会话与用户决定是否另开修复；P3 按下面的客户端侧处理，不依赖修复。

| # | 位置 | 现象（实跑） | 对客户端的影响 | 客户端侧处理 |
|----|----|----|----|----|
| S1 | `engine/gui/server.js:127-131` 请求体按 TCP 分块逐块解码 | 原始 UTF-8 请求体里，300,000 字节的纯中文文档保存后出现 7 个 U+FFFD（附录 A.5）。多字节字符跨分块边界时被拆坏 | **Vue 客户端保存较大的中文文档会静默损坏内容**；损坏概率随请求体超过 64KB 的分块数上升 | 原生用纯 ASCII 的转义请求体，天然不受影响（D-P3-9） |
| S2 | `engine/gui/server.js:581` `PUT .../doc` 不调 `getCore()` | 冷启动后第一个文档族请求是它时返回 500 的 `TypeError` 英文句子；引擎不可用时读全 503 而它仍写成功 | 应用的正常启动顺序总会先调 `/api/overview`，界面上到不了；直接用接口的人会撞上 | 冒烟与隔离验证都先调一次读端点再 `PUT` |
| S3 | `engine/gui/lib/docs.js:112` 读不存在的文件 | 返回 Node 原始的 `ENOENT` 句子，带服务器绝对路径 | 界面上看得到（H1） | 原样显示 |
| S4 | `engine/gui/lib/doccenter.js:326` 反链缓存 10 秒 | 保存后的 10 秒内反链可能是旧的 | 面板短暂显示旧值（F5） | 如实呈现 |
| S5（范围事实，不是缺陷） | `engine/gui/lib/docs.js:73`、`:81` 的取树范围与 `:185-189` 的搜索范围 | 两边都只看根两文件、`engine/**`、`profiles/**`。带栈孵化的项目，栈的 agent / 规则 / 技能文档被挂在项目的 `.claude/` 下，`profiles/` 里只有业务 profile——所以文档树里没有栈那一节，全文搜索也搜不到栈的技能文档（实跑，附录 A.9） | 用户在文档中心里找不到栈的技能与规则文档；这与 Vue 现状一致 | 不处理。要支持得改服务端的取树与搜索范围，本期不申请 |

如果决定修：S1 是把分块攒齐再解码或改用字符串解码器的一处小改；S2 是在该路由里补一次 `getCore()`；S3 是给「文件不存在」补一条字典短句；S4 是在 `PUT .../doc` 成功后让该项目的反链缓存失效。四处都改在 `server.js` 或 `lib/`，属于「后端变更显式决策」，不在 P3 范围。

顺带看到、不属于 P3 的一条（留给 P2 与主会话判断，本文未深究）：对一个已带栈的项目 `POST .../activate {business:<同一业务>, stacks:[]}`，返回 `status:"activated"`，但总览行的 `stacks` 没有被清空（附录 A.9）。

## 12. 风险与未决项

「需拍板」= 要用户或主会话决定；本文给了默认值，P3 按默认值实施。

| # | 类别 | 内容 | 默认处置 / 回退成本 |
|----|----|----|----|
| R-1 | 依赖未到位 | P2 尚未实施。本轮开始时 P2 的设计文档不存在；并行会话随后落盘了 `11-design-p2.md`，自检轮已按它对齐分区契约、三个复用件与 AutomationId 规则。但那是**设计**不是交付：P2 实施时成员名仍可能变。**P3 必须等 P2 交付后才能开工**（D-WN-21.1 的串行次序） | 开工第一步是拿 P2 的实际交付对一遍 §0.1、§3、§6、§7 里引用的成员名与 Id，对不上的在实施记录的「实施期修正」里逐条登记 |
| R-2 | 范围冲突 | ask 把「INDEX 板」列进 P3 范围；总体设计裁决不消费，ask 又规定以总体设计为准 | 默认不做。**请主会话确认**，并决定是否修订 `00-roadmap.md:51` 的句面。若翻案：在文档分区里加一块 Vue 没有的板，端点形状见 §1.2 与附录 A.6，回退成本是一期的增量 |
| R-3 | 未实证 | Markdig 1.6.0 的成员签名没有做编译核对（本机没有这个包，设计轮不安装）；自动标题标识选项、列表起始号、表格单元格类型的成员名都按旧版本的公开 API 写的 | 开工第一步用锁定的版本编译一个最小解析样例，把用到的类型与成员核对一遍，结果写进实施记录 |
| R-4 | 需确认 | 文档保存后不调 `RequestRefresh`（D-P3-2 第 10 条），与分区契约的字面有出入 | 默认不上抛。若主会话要求一致：加上抛即可，代价是每次保存触发一次全项目 doctor 的总览重拉，且同页各分区会跟着重载 |
| R-5 | 需拍板 | 搜索词不足 2 个字符时没有任何提示（Vue 同款）。改成照发请求、显示服务端的「搜索词至少 2 个字符」不需要新文案，搜索结果面板的失败态本来就有 | 默认照搬 Vue。回退成本是一个判断条件；P3-13 的断言方向随之反转 |
| R-6 | 已知限制 | 反链 10 秒缓存：保存后立刻看引用面板可能是旧的 | 如实呈现；要根治得改服务端（S4） |
| R-7 | 未实证 | `RichTextBlock` 的文本与行内链接在 UIA 下的暴露方式（§8.4 前两项，只有 P3 会碰到）。`TextBox` 能否经 ValuePattern 写入与 P2 共用同一未知，P2 先见分晓 | 开工先探明；探明前不要写断言。最坏情况是四条链接断言转真实输入复验 |
| R-8 | 已知缺口 | 离开页面会丢未保存的修改（与 Vue、P1 一致）。拦截需要外壳支持可取消的异步导航，属 P2 的外壳层 | 不做。承接总体设计 R-11 的约束：不得在设置页以外新增语言切换入口 |
| R-9 | 流程风险 | **47790–47796 端口池是并行会话共用的。** 本轮有一次自起服务没绑上端口，随后的探针请求打到了别的会话正在跑的实例上（发了一个改语言的 `PUT /api/settings` 和一个读项目清单的 `GET`，对方是隔离实例，未见损害）。壳的探活复用语义意味着端口被占时应用会直接用别人的服务 | 自起实例一律加「归属守卫」：服务日志里出现本会话隔离目录名之后才发第一个请求。建议主会话给并行会话分配互不相同的端口。冒烟脚本自带的前置检查（`smoke-ui.ps1:31-36`）保留 |
| R-10 | 渲染差异 | 原生与 Vue 的渲染输出不会逐像素一致（§10 第 9 项） | 验收只判 §9 的可观察项，不做 HTML 对照 |
| R-11 | 性能已实测（2026-12-13 /fix 去虚拟化后） | 初版应对是「块级虚拟化 + 后台解析」；去虚拟化后首开代价如实测得：同机同探针逐篇装载（解析+构建+首趟布局 = 首开合计），5.2K/17 块→125ms、80K/205 块→466ms、134K/347 块→816ms、合成 403K/1044 块→2359ms；虚拟化基线同期 86/170/474/1023ms | 大文档首开多 0.3–1.3s、内存占用升高（403K 时私有 756 vs 426MB）——换来布局确定性与崩溃根除，且虚拟化的估算总高本就偏差很大（134K 文档估 21636 vs 实际 44325，滚动条长度一直是错的）；后台解析保留。数字出自 fix-2026-12-13-md-layout-cycle.md |
| R-12 | 未验证 | 嵌套滚动的滚轮链接（承接总体设计 R-3）；对话框 Esc / 回车 / 遮罩；真实鼠标键盘下的全部交互 | §9 的 H2、H3、G10 与 D-WN-19.4 的真实输入复验 |
| R-13 | 依赖 | 本期新增一个 NuGet 依赖（Markdig），违反「零新依赖」的字面但不违反「不引第三方界面库」的约束（它是纯解析库，不是界面库），路线总纲已指定 | 版本写死；实施记录登记版本、许可与依赖树 |
| R-14 | 未运行 | 本轮没有构建、没有跑两级冒烟、没有跑 gui 测试、没有真机操作（§13） | 基线以 `02-impl-pages.md:209` 的记录为准，不是本轮复跑的结果 |
| R-15 | 并行写作 | P2、P4、P5 的设计文档与本文由并行会话同时写成，且在本轮自检期间仍在被各自的作者修改（二十分钟里 P2 设计的同一行内容下移了 1–8 行，P5 设计改写了 §0.1 与 §2.3）。所以本文引用这两份时**只引节号与成员名、不引行号**；对方之后仍可能改掉本文依赖的内容 | 开工时重读两份的现行版本，逐条核对本文章节里出现的「P2 设计 §x」「P5 设计 §x」；本文对 P2 提的两条要求（404 的重拉出口、I-4 断言随动）与给 P5 的对照（D-P3-6 第 9 条）若对方不认，由主会话裁决，回退成本都是几行 |
| R-16 | 需拍板（跨期口径相反） | **确认对话框点对话框外的遮罩。** P2 设计 §4.9 的形态表与它的真机清单第 33 条写「Esc / 点遮罩 = 取消」「三种都关掉对话框」；本文 v1.1 的 D-P3-6 第 7 条照抄了这一句。P5 设计 §4.3 与它的真实输入清单第 3 项写的是反面：「点对话框外的遮罩不关闭——原生 `ContentDialog` 没有轻消失」（那是 P5 自己的新建栈向导；它在 §0.1 转述 P2 的 `ConfirmDialog` 时仍写「Esc 与点遮罩 = 取消」，所以 P5 自己两处也不一致）。复核过的事实：① `gh issue view 2122 --repo microsoft/microsoft-ui-xaml` → 标题「Proposal: Add light dismiss option to ContentDialogs」，state: OPEN；② `engine/gui-winui` 下 `grep -rnE 'Tapped\|PointerPressed\|LightDismiss\|遮罩\|空白'`，命中的全是注释与启动遮罩，没有任何对话框的遮罩点击处理；③ 总览 D-WN-16 的契约只写「Esc = 取消，回车 = 确认」（`10-design-overview.md:251`）；④ Vue 是在遮罩上用 `@click.self` 调 `dismiss`（`engine/gui/src/components/ConfirmDialog.vue:31`）。照 P2 的字面做不出它的第 33 条：要么验收挂，要么 P2 自造遮罩层，而自造又与本工程既有的两个对话框（首启向导、P5 的新建栈向导）相反 | 本文 v1.2 已把这一句从依赖里拿掉：P3 的三条关闭路径不经遮罩，两种口径下都不用改代码。**P3 的建议是取「Esc = 取消，点遮罩不关闭」并登记为与 Vue 的差异**（§10 第 20 项）——零新代码、与本工程既有对话框一致；回退成本是日后要做时只改 P2 的 `ConfirmDialog` 一处。请主会话在总览 D-WN-16 补一句定稿，P2（§4.9、真机第 33 条）与 P5（§0.1 的转述）各自回改 |
| R-17 | 需拍板（P2 与 P4 之间；不属 P3，但与本期共用同一张登记表） | **「领域」锚点胶囊的键没有人定义。** P2 设计 §1.6 给 `domains` 行写的标题键是「领域」并注明「P4（届时登记，键取 `gui.detail.navDomains`）」，§2.5 又写明本期不搬这个键；P4 设计 §3.1 写的是「标题键 `Domains.Title`」，同一段又说胶囊文字是 `gui.detail.navDomains`「领域」、不是分区标题「领域视图」，该键「属 P2 的 `PageDetail.NavDomains`」。复核：`grep -n -o 'NavDomains\|navDomains'` 在 10–15 号六份设计里只命中 P2 的两行与 P4 的一行；P4 文中没有定义任何 `PageDetail.*` 键，它自己的键数核对是 142 + 41 + 7 = 190；`Strings/{zh-CN,en-US}/Resources.json` 现各 142 键、都没有这个键；取不到键时 `LocalizationService.GetStringIn` 原样返回键名（`Infrastructure/LocalizationService.cs:92`），页头会裸露 `PageDetail.NavDomains`。根因是登记表一行只有一个标题键、胶囊由它生成（`10-design-overview.md:196`），而 Vue 的领域分区里分区标题（「领域视图」）与胶囊文字（「领域」，`engine/gui/src/lang/zh-CN.mjs:371`）是两个键。另：P4 的冒烟 18 条里没有一条胶囊断言（脚本数的） | 文档分区没有这个问题：Vue 的分区标题与胶囊用的是同一个键 `gui.docs.title`（`engine/gui/src/components/DocsSection.vue:199`、`engine/gui/src/views/DetailView.vue:111`），本期照搬为 `Docs.Title`，所以本文只登记、不替 P4 定。两条出路由主会话选：P2 给登记行加一个可选的胶囊键（保持 Vue 的「标题 = 领域视图、胶囊 = 领域」），或 P4 接受胶囊显示「领域视图」并登记差异；无论选哪条，都请定下键的归属（建议 P4 新增 `PageDetail.NavDomains`，或让它的登记行与 P2 的表一致），并请 P4 在冒烟里补一条「胶囊名称 = 领域」的断言 |

## 13. 验证记录（本轮实读实跑；未运行项如实列出）

| 项 | 动作 / 命令 | 结果 |
|----|----|----|
| 必读材料 | Read：`engine/gui-winui/README.md` 全文、`10-design-overview.md` 全文、`00-roadmap.md` 全文、`02-impl-pages.md` 全文（含 §10–§11）、`00-decisions.md` 全文、`.claude/skills/design/SKILL.md` 与 `d4-interaction.md` 全文；`d1` `d2` `d3` 三册读了标题与槽位行 | 已读 |
| Vue | Read：`DocsSection.vue` `DetailView.vue` `StackDetailView.vue` `router.js` `store.js` `api.js` `i18n.mjs` `ConfirmDialog.vue` `zh-CN.mjs` 全文；`en.mjs` 的 214–233 行与 14、37、70–72、86 行；`styles.css` 的 299–326、388–391、657–666 行 | 已读 |
| 服务端 | Read：`server.js` `lib/docs.js` `lib/doccenter.js` `lib/md.js` `lib/scaffold.js` `lib/registry.js` `lib/history.js` `engine/cli/lib/i18n.js` 全文；`engine/cli/lib/core.js:20-194`；`engine/cli/lib/lang/zh-CN.js:278-359` 与 `engine/cli/lib/lang/en.js:278-359`；`test/docs.test.js` 全文；`test/improvements.test.js` 的 183–192 行 | 已读 |
| 原生工程 | Read：`NavigationRegistry.cs` `PageBase.cs` `AdaptiveGridLayout.cs` `WrapLayout.cs` `MainWindow.xaml(.cs)` `ProjectListPage.xaml(.cs)` `ProjectListViewModel.cs` `AboutPage.xaml.cs` `OnboardingDialog.xaml.cs` `EngineApi.cs` `Services.cs` `LocalizationService.cs` `App.xaml` `Strings/{zh-CN,en-US}/Resources.json` `EngineGuiWinUI.csproj` `tools/smoke.ps1` `tools/smoke-ui.ps1` `tools/smoke-ui/Program.cs` `tools/check-res-keys.mjs` | 已读 |
| 端点取证 | 在 `%LOCALAPPDATA%/Temp/p3-design-probe` 下起隔离的 node 服务（隔离 `USERPROFILE` `HOME` `TEMP` `TMP`；端口先试 47790，被别的会话占用后改 47796，见 R-9），用六个探针脚本逐个打文档族端点；每次服务都按启动时记下的 PID 收掉 | 原始输出只留在那个临时目录里，自检结束后已清理；与设计相关的片段全部摘在附录 A.1–A.9。第五个探针跑在一份「发布闭包同构」的临时副本上（按 `EngineGuiWinUI.csproj:75-81` 的拷贝清单复制），所以引擎不可用的分支是在副本上造的，没有动仓库与标准发布目录。第六组三个探针取证带栈项目的文档树形态 |
| 消费点核对 | `grep -rn "index-board\|indexBoard" engine/gui/src engine/gui/test` | `engine/gui/src` 零命中；只在 `engine/gui/test/docs.test.js:139` |
| 元数据 | `grep -a -o <名字> Microsoft.UI.Xaml.winmd \| wc -l`，包 `microsoft.windowsappsdk.winui/1.8.260803003` | 见 §1.4 |
| 主题键 | 自写脚本对 NuGet 缓存里 44 个资源二进制做 UTF-16LE 搜索（脚本不在仓库内，随临时目录清理） | 自检轮对本文点名的 27 个主题键复跑：23 个实存；`CardStrokeColorSecondaryBrush` `ControlContentThemeFontFamily` `TextControlThemeFontFamily` `ControlContentThemeFontHeight` 四个不实存，本文已注明不引用 |
| NuGet | WebFetch nuget.org 的 flat container 索引与 nuspec（Markdig、CommunityToolkit.Labs.WinUI.Controls.MarkdownTextBlock） | 见 §1.4。读取结果经摘要模型转述，版本号以实施时重新查询为准 |
| 真实文档普查 | 初稿阶段对仓库文档子集的临时副本统计（树内 95 个 `.md`）；自检轮对现行仓库只读复跑（树内 99 个、profile 28 个——并行的设计文档在这期间多了四个） | 两次的数字与差别见附录 A.8 |
| 并行设计对齐 | Read（两遍，中间对方改过）：P2 设计 `11-design-p2.md` 的 §1.6–§1.9、§2.3–§2.6、§3.4–§3.5、§4.1–§4.2、§4.9–§5.6、§7，串表键名另经脚本整表列出，终检前用脚本按短语重取了本文依赖的每一处现行原文；P5 设计 `14-design-p5.md` 的 §0、§2.2–§2.3、§4.2 的文件面、§5.3 开头；P4 设计 `13-design-p4.md` 只读了 §7 的开头几行（确认冒烟段号与本文不撞）。其余部分没有读 | 已读并对齐（§0.1、D-P3-2、D-P3-3、D-P3-6、D-P3-8、§4、§6、§7、§8）。引用一律用节号与成员名，不用行号（R-15） |
| 自检 | `citecheck`：抽出本文全部带行号的代码引用，逐条打印被引用行原文目检；`copycheck`：§4 映射表与 §5.1 短句对照两份 Vue 字典与服务端字典逐字比对；`themekeys`：见上一行 | 终稿上：带行号的代码引用 117 处全部解析到被引文件、行号在范围内、原文与引用意图一致（脚本另把附录里一个网址误计为引用，已人工排除）；承接上文的省略行号引用 57 处逐条目检过；§4 表 26 行的 zh / en 与字典逐字相等、行号正确；字典短句 88 处全部命中；§7 的 AutomationId 数出 36 个，与标题一致。三个脚本都不在仓库内，随临时目录清理。**v1.2（评审修订后）复跑同样两个脚本**：带行号的代码引用 125 处、省略行号引用 58 处，同样只有那个网址被误计；§4 表 26 行仍逐字相等；字典短句 90 处全部命中（核对清单加了 `srv.docs.notAFile` 的两条）。AutomationId 仍是 36 个 |
| 评审复核（v1.2） | `gh issue view 2122 --repo microsoft/microsoft-ui-xaml`；`grep -rnE 'Tapped\|PointerPressed\|LightDismiss\|遮罩\|空白' engine/gui-winui --include=*.xaml --include=*.cs`（再排除 bin 与 obj）；`grep -n -o 'NavDomains\|navDomains'` 于 10–15 号六份设计；脚本数 P4 设计含「I-4」的行数、冒烟 S 行数与其中的胶囊断言；node 解析两份 `Resources.json` 数键；Read 的文件与行见文末「修订记录」 | issue 2122 仍是 OPEN，标题「Proposal: Add light dismiss option to ContentDialogs」；gui-winui 命中 11 行，全是注释与启动遮罩；NavDomains 只命中 P2 两行与 P4 一行；P4 含「I-4」0 行，冒烟 S 行 18 条中胶囊断言 0 条；两份串表各 142 键、无该键。逐条结论见「修订记录」 |
| **未运行（如实）** | `dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、gui `npm test`、`vite build`、真机操作、Vue 客户端实跑、Markdig 编译核对 | 设计轮只写文档，都没有跑。§10 第 7 项对 Vue 行为的描述是读代码的推断 |

## 14. 移交清单

1. **给主会话**：(a) R-2「INDEX 板」的范围冲突需要一句确认，并决定是否修订 `00-roadmap.md:51`；(b) R-4 保存后是否上抛；(c) R-5 搜索词不足 2 个字符要不要给提示；(d) §4 两个新增客户端键（`Docs.SaveFailed` `Docs.Unreadable`）与两个搬运的 `Common.*` 键的文字过目；(e) R-9 端口池的并行分配；(f)「后端变更」节的 S1 建议尽快另开修复——它今天就在影响 Vue 客户端保存较大的中文文档；S5 与「顺带看到」那一条请知情并转给 P2；(g) `engine/INDEX.md` 的条目追加本文未做，留给主会话定点编辑；(h) R-16 确认对话框「点遮罩」的口径——P2 的设计做不出它自己的真机第 33 条，P3 建议取「Esc = 取消，点遮罩不关闭」并登记差异；(i) R-17「领域」胶囊键的归属——P2 与 P4 的登记行对不上、键没有人定义，请统一并让 P4 补一条胶囊断言。
2. **给 P2**（实施时请满足两条，都是 P2 自己件上的事）：① `RequestRefresh` 重拉总览后若找不到当前项目 id，也要走 P2-08 的「项目已不存在」流程——P2 的设计只对首次加载明写了这一步，文档分区的 404 出口靠它；② I-4 断言请按名称「包含」写（P2 起手就这么写最好；若仍写「两枚」，P3 落地时随动改，见 §8.2 末）。早先初稿里向 P2 提的三条（警告消息的自定义时长、确认钮的危险样式开关、`StatePanel` 接受调用方文案）自检轮对齐后**全部撤回**：按 P2 现有设计就够了。
3. **给 P3 实施者**：按 §0 的次序；开工四件事——对 P2 的实际交付（R-1）、编译核对 Markdig（R-3）、探明两项 `RichTextBlock` 的 UIA 未知（§8.4）、随动修改 P2 的 I-4 断言（§8.2 末）。
4. **给 P5**：`FileViewPane` 与 `MarkdownView` 的公开面在 D-P3-5、D-P3-6，P5 四条要求的逐条对照在 D-P3-6 第 9 条。两点提醒：① 相对链接的解析用本期交付的共用函数（D-P3-5 第 7 条的静态解析函数），不要在栈详情页抄第二份；② 栈资产里非 `.md` 文件点开是服务端的「仅支持 .md 文档」短句，读取端点只收 `.md`。
5. **给验收员**：§9。

---

## 附录 A：隔离实例实跑输出摘录

全部来自本轮在 `%LOCALAPPDATA%/Temp/p3-design-probe/` 下起的隔离实例的探针输出（那个临时目录在自检结束后已清理，这里留下的是与设计直接相关的片段）。除 A.8、A.9 另有说明外，项目是经 `POST /api/projects/wizard` 在临时目录里孵化的 `p3-docs`（零栈，带一句 `idea`），之后经 `POST .../activate` 激活业务 profile；写操作全部落在这个临时副本上。

### A.1 文档树（激活前 / 后）

```json
{"active":"","sections":[{"title":"引擎手册（engine/）","files":["CLAUDE.md"]}]}
```

```json
{"active":"p3-docs","sections":[
 {"title":"引擎手册（engine/）","files":["CLAUDE.md"]},
 {"title":"p3-docs（业务·激活）","files":["profiles/p3-docs/CLAUDE.md","profiles/p3-docs/knowledge/architecture-choices/index.md","profiles/p3-docs/knowledge/business-concepts/index.md","profiles/p3-docs/knowledge/design-decisions/index.md","profiles/p3-docs/knowledge/service-pool/index.md","profiles/p3-docs/workspace/00-architecture/idea.md","profiles/p3-docs/workspace/01-solution/03-common-enums.md","profiles/p3-docs/workspace/01-solution/04-business-enum.md","profiles/p3-docs/workspace/01-solution/05-select-service-pool.md","profiles/p3-docs/workspace/INDEX.md"]}]}
```

英文环境下标题是 `Engine manual (engine/)` 与 `p3-docs (business · active)`。仓库文档子集注册成项目时是另一种真实形态：一节 95 个文件、28 个目录组（如 `· (2)`、`engine (8)`、`engine/design/engine-gui-domains (9)`、`engine/manual (9)`）。

### A.2 单篇原文、搜索、保存

```json
{"path":"profiles/p3-docs/workspace/00-architecture/idea.md","title":"idea","raw":"# 想法（孵化种子）\n\n一个用来验证文档中心的临时项目\n","editable":true}
```

```json
{"query":"占位","hits":[{"path":"profiles/p3-docs/CLAUDE.md","line":3,"snippet":"> 占位骨架——由 /profile kb 蒸馏填充业务概念与决策。"},{"path":"profiles/p3-docs/workspace/01-solution/03-common-enums.md","line":1,"snippet":"# 占位"}],"truncated":false}
```

（这次共 8 条命中，其余 6 条略。）`PUT` 的返回是 `{"path":"profiles/p3-docs/workspace/c.md","bytes":12}`；空内容保存后 `bytes` 为 0。带 BOM 与 CRLF 的文件读回时开头的 BOM 被去掉、CRLF 原样保留。

### A.3 反链

一篇文档里写了指向 `../business-concepts/index.md` 与 `../../workspace/00-architecture/idea.md` 的链接、一个指向不存在文件的链接、一个带 `#锚点` 的链接、一个指向自己的链接、一个外链：

```json
{"path":"…/knowledge/service-pool/index.md","refs":["profiles/p3-docs/knowledge/architecture-choices/index.md"],"refedBy":[]}
{"path":"…/knowledge/architecture-choices/index.md","refs":[],"refedBy":["profiles/p3-docs/knowledge/service-pool/index.md"]}
```

带 `#锚点` 的链接不计入（服务端的匹配式要求 `.md` 后面直接跟右括号，`lib/doccenter.js:296`）；目标不存在的与指向自己的也不计。

### A.4 反链的 10 秒缓存

| 步骤 | `refedBy` |
|----|----|
| 先取一次某文档的反链（缓存写入） | `[]` |
| 另一篇文档写入指向它的链接 | — |
| 立刻再取 | `[]`（旧值） |
| 10.5 秒后再取 | `["…/knowledge/business-concepts/index.md"]` |

### A.5 请求体的两个问题

| 探针 | 结果 |
|----|----|
| 内容 830,000 字节（JSON 体 1,060,058 码元） | 连接被断，客户端 `UND_ERR_SOCKET`，没有拿到错误短句 |
| 内容恰好 524,288 字节的全换行文档（JSON 体 1,048,634 码元） | 同上——内容没超上限，请求体先超了 |
| 内容 410,000 字节 | 保存成功 |
| 100,000 个中文字符（300,000 字节），原始 UTF-8 体 | 返回的 `bytes` 是 300,012；回读 100,004 个字符、7 个 U+FFFD、与原文不等 |
| 同一内容，`\uXXXX` 转义体 | 返回的 `bytes` 是 300,000；回读与原文逐字相等 |
| 中英混排 90,370 字节 | 两种请求体都逐字相等（这一次分块边界没落在多字节字符上） |
| 改 `profiles/<激活>/CLAUDE.md` 前后的总览行 | doctor 前后都是 PASS 14/0/0 |

### A.6 三种状态的端点返回

| 状态 | `GET docs` | 其它 |
|----|----|----|
| 发布闭包的 `engine-root` 注册成项目 | `{"active":"","sections":[{"title":"引擎手册（engine/）","files":["engine/doc-center/NOTICE.md"]}]}` | — |
| 只有空 `.claude/` 目录的项目 | `{"active":"","sections":[]}` | 搜索返回空命中；反链返回两个空列表 |
| 注册后目录被删的项目 | 400「--root 路径不存在：{绝对路径}」 | 总览行带同句的 `error`；读文档、搜索、反链、保存全部同句 400 |
| 删掉清单后的引擎不可用 | 503「自动探测失败：GUI 所在位置无 engine-manifest.json，请在设置页配置引擎位置（E-ROOT-2）」 | 读文档、搜索、反链、`index-board` 同句 503；**`PUT doc` 仍返回 200** |
| 冷启动后第一个请求是 `PUT doc` | — | 500「Cannot read properties of null (reading 'validateRoot')」；调一次读端点后恢复 |
| `index-board`（不消费，留档） | — | `{"active":"p3-docs","boards":[{"title":"profiles/p3-docs 工作区 INDEX","path":"profiles/p3-docs/workspace/INDEX.md","pipeline":[],"reference":[3 项],"modules":[1 个]}]}` |

### A.7 写侧三闸与其余错误句

| 请求 | 状态码 | 句子 |
|----|----|----|
| `PUT` 路径 `README.md` | 400 | 白名单外路径（workspace/ knowledge/ profiles/ engine/design/ CLAUDE.md）（E-DOC-1） |
| `PUT` 路径 `foo/a.md` | 400 | 同上 |
| `PUT` 路径 `profiles/p3-docs/workspace/a.txt` | 400 | 仅支持 .md / .yaml（E-DOC-3） |
| `PUT` 缺 `content`，或 `content` 是数字 | 400 | 需要 path（相对路径）与 content（字符串） |
| `PUT` 内容 524,289 字节 | 400 | 内容超限：524289 字节 > 524288（E-DOC-2） |
| `PUT` 路径 `profiles/../../escape.md` | 500 | 路径越界：profiles/../../escape.md |
| `GET doc` 路径是 `profile.yaml` | 500 | 仅支持 .md 文档 |
| `GET doc` 路径是手工造的 600KB 文件 | 500 | 文档过大（614400 字节 > 524288） |
| `GET doc` 路径 `../outside.md` | 500 | 路径越界：../outside.md |
| `GET doc` 路径 `nope.md` | 500 | ENOENT: no such file or directory, stat 'C:\…\nope.md' |
| `GET search?q=单` | 500 | 搜索词至少 2 个字符 |
| `GET refs` 不带路径 | 400 | 需要 path（项目根相对 .md 路径） |
| 未注册的项目 id | 404 | 项目不在注册表中 |

英文环境逐句对照过：`Only .md documents are supported`、`Search term must be at least 2 characters`、`Path outside the whitelist (…)（E-DOC-1）`、`Only .md / .yaml are supported（E-DOC-3）`、`Content too large: 524289 bytes > 524288 (E-DOC-2)`（这一句的括号是半角）、`path (relative path) and content (string) are required`、`path is required (a .md path relative to the project root)`、`Path escapes the root: ../outside.md`、`Project not in the registry`。

保存成功后的历史条目：`{"action":"doc-edit","result":"saved","summary":"保存 profiles/p3-docs/knowledge/design-decisions/index.md（262B）","detail":{"path":"…","bytes":262}}`。

各端点在小项目上的耗时：取树 3–14ms、读文档 2–5ms（75KB 的文档 5ms）、搜索 32–57ms、反链首次全仓扫描 39–61ms、命中缓存 1–2ms。

### A.8 真实文档普查（只读，决定渲染器要覆盖到什么程度）

范围：文档树会列到的文件 = 根 `README.md` `CLAUDE.md` + `engine/**` 下的 `.md`（跳过构建与壳目录）；另对 `profiles/**` 单独统计，因为搜索会扫到它。做过两次：初稿阶段的探针对仓库子集的临时副本统计（树内 95 个文件）；自检轮对现行仓库只读复跑（树内 99 个——并行会话的四份设计文档在这期间落盘；profile 28 个）。两次用的匹配式不完全相同，下表只并列两次都数过的项；没有并列的以自检轮为准。

| 特征 | 初稿（树内 95） | 自检轮（树内 99） | 自检轮（profile 28） |
|----|----|----|----|
| 含表格行 | 94 | 98 | 19 |
| 含围栏代码块 | 34 | 38 | 17 |
| 含引用块 | 53 | 53 | 23 |
| 含嵌套列表 | 6 | 10 | 3 |
| 含 4 空格缩进代码块 | 18 | 22 | 10 |
| 含删除线 | 3 | 3 | 0 |
| 含 front matter | 1 | 1（`engine/INDEX.md`） | 10（`SKILL.md` 与 agent 文件为主） |
| 含任务列表 | 0 | 0 | 3（`go-vue3/agents/backend-orchestrator.md`、`go-vue3/skills/stack-specs/backend-04-validation-checklist.md`、`vue3-engine/rules/frontend-rules.md`） |
| 含图片语法 | 1 | 1 | 0 |
| 含 mermaid 代码块 | 0 | 0 | 0 |
| 代码外出现 HTML 样式标签的文件 | 46 | 50 | 8 |
| 相对 `.md` 链接 | 87 条（带锚点 3、含 `..` 5） | 84 条纯路径 + 3 条带锚点 | 27 条 |
| 页内锚点链接（`#…` 开头） | 0 | 0 | 0 |
| `#/` 路由形态链接 | 0 | 0 | 0 |
| 最宽表格 | 8 列（`gate2-report.md`） | 8 列（`engine-gui-improvements/02-api-contract.md`） | 12 列（`go-vue3/rules/frontend-rules.md`） |
| 最长单行 | 7163 字符（`engine/INDEX.md`） | 7163 字符（同左） | 274 字符 |

围栏代码的语言（初稿）：yaml 6、json 6、markdown 6、powershell 3、bash 1。HTML 样式标签的分布（自检轮）：树内以占位符为主——`<name>` 74 次、`<exeDir>` 15、`<T>` 8、`<string>` 7、`<publishDir>` 7、`<business>` 5、`<path>` 5；profile 里是 Vue 组件标签——`<script>` 7、`<template>` 2、`<a-modal>` 2、`<a-drawer>` 2，以及若干组件名。全范围（128 个文件）里尖括号自动链接 0 条，裸网址 2 处（都是正文里提到的 `http://127.0.0.1:47730`）。

对应的设计结论：表格是硬需求；任务列表、删除线在项目文档里少见但在 profile 文档里存在；front matter 是 `INDEX.md` 与 profile 文档的常态；HTML 按字面显示才对（D-P3-5）；页内锚点与路由形态链接在现有文档里没有，链接策略里对它们的规定是为手写文档准备的。

### A.9 带栈项目的文档树（探针 6、6b、6c）

配方照 P2 设计的 F2：`POST /api/projects/wizard {name:"p3-stack", parentDir:<临时目录>, note:"p3-stack-fixture", stacks:["node-nestjs-mongo"], idea:<一句>}`。

| 步骤 | 结果 |
|----|----|
| 孵化 | 返回 200、`ok:true`；流水线 `current:"design"`、`nextCommand:"/design"` |
| 总览行 | `active:"p3-stack"`、`stacks:["node-nestjs-mongo"]`、doctor PASS 14/0/0 |
| 文档树（zh） | **两节**：`引擎手册（engine/）` 1 个文件（`CLAUDE.md`）；`p3-stack（业务·激活）` 10 个文件 |
| 文档树（en） | `Engine manual (engine/)`；`p3-stack (business · active)` |
| 项目目录 | `profiles/` 下只有 `p3-stack`；栈的文件在 `.claude/` 下（`agents/init.md`、`agents/orchestrator.md`、`rules/node-rules.md`、`skills/node-specs/`）；`.claude/settings.json` 的 env 是 `ACTIVE_PROFILE:"p3-stack"`、`ACTIVE_STACKS:"node-nestjs-mongo"` |
| `POST .../sync` | `status:"synced"`，历史摘要「同步 · 复制 4（变化 0）/ 链接 0」；`profiles/` 仍只有 `p3-stack`；文档树仍是两节 |
| 搜索 `skill`（en） | 1 条命中（`CLAUDE.md`）——栈的技能文档搜不到 |
| 往临时副本里手工放一份 `profiles/node-nestjs-mongo`（5 个 `.md`，只为取证标题拼法） | 文档树变**三节**，次序：`引擎手册（engine/）` → `node-nestjs-mongo（技术栈·链内）`（5 个文件，首个 `profiles/node-nestjs-mongo/agents/init.md`）→ `p3-stack（业务·激活）`（10 个文件）；en 标题 `node-nestjs-mongo (techstack · in chain)` |
| `POST .../activate {business:"p3-stack", stacks:[]}` | 返回 `status:"activated"`；总览行的 `stacks` 仍是 `["node-nestjs-mongo"]`；文档树不变 |

最后一行是顺带看到的：`stacks` 传空数组并没有把栈从链上去掉。它属于激活端点的语义，不在 P3 范围，本文没有继续追（见「后端变更」节末）。

---

## 修订记录

| 版本 | 日期 | 触发 | 内容 |
|------|------|------|------|
| v1.0 | 2026-12-11 | 本期 ask | 初稿 |
| v1.1 | 2026-12-11 | 自检轮 | 对齐并行落盘的 P2 / P5 设计（分区契约、三个复用件、AutomationId 规则）；引用并行设计只用节号不用行号；AutomationId 31 → 36、断言 21 → 24；补附录 A.8 / A.9；修正四处附录错引 |
| v1.2 | 2026-12-11 | 评审提出的三条「必须在实施前解决」 | 逐条见下。前两条属实，已修；第三条不涉及本文 |

### v1.2：评审三条的核对与处置

**第一条（确认对话框点遮罩，P2 / P3 与 P5 要求相反）——属实，已修。**

- 原文：D-P3-6 第 7 条写「Esc 与点遮罩 = 取消，回车 = 确认」，括注引的是 `engine/gui/src/components/ConfirmDialog.vue:21-24`——那几行只实现了 Esc 与回车，遮罩点击在 `engine/gui/src/components/ConfirmDialog.vue:31`；并且把 P2 设计里的一句当成了原生现成能力。
- 复核：Read `10-design-overview.md:251`（D-WN-16 的契约只有「Esc = 取消，回车 = 确认」）；Read `engine/gui/src/components/ConfirmDialog.vue` 全文（`:31` 是 `@click.self="dismiss()"`）；`gh issue view 2122 --repo microsoft/microsoft-ui-xaml` → `{"number":2122,"state":"OPEN","title":"Proposal: Add light dismiss option to ContentDialogs",…}`；`grep -rnE 'Tapped\|PointerPressed\|LightDismiss\|遮罩\|空白' engine/gui-winui`（排除 bin 与 obj）→ 命中 11 行，全是注释与启动遮罩，没有对话框的遮罩点击处理。P2 设计 §4.9 与真机第 33 条、P5 设计 §4.3 与真实输入第 3 项的相反写法，本轮重读确认仍然如此。
- 处置：D-P3-6 第 7 条改为只依赖总览契约里的 Esc 与回车，写明本期三条关闭路径不经遮罩；§8.3 的「不自动化」、R-12 加上遮罩；§9 新增 G10（遮罩点击的两种定稿都算通过，唯独「替用户确认了放弃」记 FAIL）；§10 新增第 20 项差异；§12 新增 R-16（含 P3 的建议：取「Esc = 取消，点遮罩不关闭」并登记差异）；§14 移交主会话。P3 自身不再站在冲突的任何一边。

**第二条（「领域」锚点胶囊的串表键与登记行，P2 对 P4）——涉及本文的部分属实，已修；其余是 P2 与 P4 之间的事，本文只登记。**

- 涉及本文的只有一句：§8.2 写「P4 落地时它会（I-4）再变一次」，而 P4 的设计全文没有 I-4——本文把一件后续改动推给了并没有接下它的一期；并且本文给的改法「按名称断言三枚」会把同一个坑留给 P4。
- 复核：脚本数 P4 设计全文含「I-4」的行数为 0，冒烟 S 行 18 条中提到胶囊 / `DetailNavPills` / `NavDomains` 的为 0；`grep -n -o 'NavDomains\|navDomains'` 在 10–15 号六份设计里只命中 `11-design-p2.md` 的两行与 `13-design-p4.md` 的一行；Read `13-design-p4.md` 的 §3.1（标题键 `Domains.Title`、胶囊另取 `gui.detail.navDomains`、该键「属 P2 的 `PageDetail.NavDomains`」）与 `11-design-p2.md` §1.6 的 `domains` 行；两份 `Resources.json` 各 142 键、无此键；Read `Infrastructure/LocalizationService.cs:85-93`（缺键返回键名）；Read `10-design-overview.md:196`（登记表每条一个标题键、胶囊由它生成）。
- 处置：§8.2 的随动改法改成「按名称包含、不再数枚数」，写明理由，并把它列为对 P2 的要求（P2 起手就写成「包含」最好）；D-P3-2 第 2 条、§8.5 的相应措辞同步；§12 新增 R-17，把根因（一行只有一个标题键，而 Vue 的领域分区标题与胶囊是两个键）、两条出路与「请 P4 补胶囊断言」移交主会话。本文自己的那一行不受影响：Vue 的分区标题与胶囊用的是同一个键 `gui.docs.title`（`engine/gui/src/components/DocsSection.vue:199`、`engine/gui/src/views/DetailView.vue:111`）。

**第三条（发布流水线落点与 client-latest 的资产构成，P6 对总览）——不涉及本文，不修。**

- 理由：本文没有一句话谈发布流水线、`client-latest`、`.github/workflows/desktop-client.yml`、Tauri 或 NSIS，也不引用 D-WN-22。在本文里 `grep` `client-latest|desktop-client\.yml|D-WN-22|Release|发布流水线|NSIS|Tauri` 零命中；「发布」出现 8 处，逐条看过，全是冒烟与探针用的「发布闭包 / 发布目录」与「未发布」，指的是本机 `dotnet publish` 出来的目录，不是 CI 的 Release。本文引用的 D-WN 条目里没有 D-WN-22 下的任何一条（v1.1 全文「D-WN-22」零命中，v1.2 也只在本节作为讨论对象出现）；与开工次序有关的只有 D-WN-21.1 与 D-WN-21.4。这一条该由 `15-design-p6.md` 与 `10-design-overview.md` 的负责人处理，本文不替任何一方判定；P6 所引 ask 的原文本文同样看不到。
