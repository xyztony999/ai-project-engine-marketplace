# engine-gui Windows 原生客户端 — 14 分期设计：P5 技术栈与向导（D-P5-1 ~ D-P5-14）

| 属性 | 值 |
|------|-----|
| 版本 | v1.2（v1.0 初稿；同日对齐轮修订 v1.1：按并行会话落盘的 `11-design-p2.md` / `12-design-p3.md` 的定稿契约对齐复用件的成员名、串表键与窗口标题，补栈资产正文里相对链接的处理——首版漏了这一块；同日评审修订轮 v1.2：逐条核对评审的三条意见（§10）——第 1 条属实，本文「点对话框外的遮罩不关闭」的立场不变，登记 R-P5-19（评审时 P2 / P3 写的是反面；收尾复读时两份已改成同向，总览 D-WN-16 / D-WN-17.8 也已写明定稿）；第 2、3 条与本文无关，不改） |
| 日期 | 2026-12-11 |
| 形态 | 分期设计（短决策：决策表 + 逐区映射 + 接口 + 冒烟断言面 + 真机验收清单）。范围=路线总纲 §6（`00-roadmap.md:72-74`）：技术栈页签（栈卡 / 栈详情 / 文件查看编辑）+ 新建技术栈向导 + 添加页恢复双模式并并入孵化向导（含想法文件导入） |
| 上位文档 | 同目录 `10-design-overview.md`（D-WN-12 ~ D-WN-22）。本文只写 P5 内部的东西；与它冲突的地方登记在 §0.3 与 §7，不改它 |
| 输入（全部本轮实读，行号以当前工作区为准） | Vue：`engine/gui/src/views/StacksView.vue`、`StackDetailView.vue`、`AddView.vue`，`components/StackWizardModal.vue`、`WizardSteps.vue`、`ConfirmDialog.vue`、`DocsSection.vue`，`ideaImport.mjs`、`store.js`、`App.vue`、`router.js`、`i18n.mjs`、`lang/zh-CN.mjs`、`lang/en.mjs`、`styles.css` 相关段、`test/idea-import.test.js`。服务端：`engine/gui/server.js` 全文、`lib/stack-scaffold.js`、`scaffold.js`、`docs.js`、`registry.js`、`engine.js`、`engine/cli/lib/core.js` 的相关函数、`engine/cli/lib/lang/{zh-CN,en}.js` 的 `srv.*`。原生：`engine/gui-winui/` 现有全部页面、外壳、`EngineApi.cs`、`NativePickers.cs`、串表、`tools/smoke-ui/Program.cs` 与两个冒烟脚本 |
| 实跑 | 在 `%LOCALAPPDATA%\Temp` 的临时目录里复制引擎闭包、以隔离 HOME/TEMP 和端口 47790 起本机服务，对本期全部端点做了真实请求（§9）。**没有**构建、没有启动原生壳、没有做任何界面操作 |
| 后端 | **零变更**（§8）。`engine/gui/server.js`、`engine/gui/lib/`、`engine/cli` 一个字不动 |
| 本轮改动 | 只写本文。未改任何代码、串表、脚本 |

---

## 0. 怎么用这份文档

- **实现者**：按 §1 → §4 的次序落地；串表按 §2 逐行搬；`EngineApi` 按 §3 建；冒烟按 §5 加断言；交接到 §6 的清单给独立验收员。
- **验收员**：只看 §6；每条都能观察、能判定。
- 文中「**未实证**」= 本轮没有条件运行验证、需要实施者在真机确认的事实；「**实测**」= 本轮在隔离实例上跑出来的结果（§9 有命令与输出）。
- 代码引用写成「文件:行」。表格里和紧随某文件之后的 `:行号` 省略了文件名，指的是该行开头（或该表标题、上一句）点名的那个文件；不带目录的文件名按下面的约定找：`server.js`、`lib/*.js` 在 `engine/gui/`；`*.vue`、`ideaImport.mjs`、`styles.css` 在 `engine/gui/src/`（视图在 `views/`，向导与对话框在 `components/`）；`Views/*`、`Infrastructure/*`、`ViewModels/*`、`tools/*` 在 `engine/gui-winui/`；`02-impl-pages.md`、`00-roadmap.md`、`10-design-overview.md` 与本文同目录。
- 引用同期设计时只引编号与成员名、不引行号：`10-design-overview.md` 的 D-WN-x 与 R-x、`11-design-p2.md` 的节号、`12-design-p3.md` 的 D-P3-x。那几份文档在本文落笔期间还在被各自的作者修改，行号会对不上。

### 0.1 依赖的前期交付件（P1 已交付 / P2–P4 尚未交付）

写本文时原生工程只有 P1 的四个页面（`Views/` 下 14 个文件，`NavigationRegistry.cs:22-29` 四条登记），P2–P4 的代码都还不存在。本文落笔期间，P2、P3 的分期设计陆续落盘（同目录 `11-design-p2.md`、`12-design-p3.md`），**其中已经把 P5 要用的几件复用件定死了**：下表「契约」一列凡写「P2 设计 §x」「P3 设计 D-P3-x」的，就是照它们的定稿抄的成员名；其余仍是按 `10-design-overview.md` D-WN-13 / D-WN-16 / D-WN-19 的契约名引用。那两份设计还可能被各自的作者修改，所以这里只引决策号与成员名、不引行号；**最终以各期实施落地的签名为准**。P5 开工时逐条核对，缺哪条由 P5 补上并在实施记录「实施期修正」登记。

| 件 | 谁交付 | P5 用在哪 | P5 对它的具体要求 |
|----|--------|-----------|-------------------|
| 页面基类 `PageBase`（`Views/PageBase.cs:18-66`） | P1 | 三个页面 | 不改 |
| `AdaptiveGridLayout`（`Views/AdaptiveGridLayout.cs:12-17`）、`WrapLayout`（`Views/WrapLayout.cs:12`） | P1 | 栈卡网格、芯片行、使用方行 | 不改 |
| `ChipVm` 与 `ChipTemplate`（`ViewModels/ProjectListViewModel.cs:17-37`、`Views/ProjectListPage.xaml:16-23`） | P1 | 栈卡与栈详情的芯片 | 直接复用，不复制第二份。`ChipTemplate` 此刻还在 `ProjectListPage.Resources`；P2 设计 §4.12 已把它原样移进 `App.xaml`（「芯片模板上提」），P5 届时直接引用；P2 若尚未落地，P5 做同一次搬移 |
| `ProjectCardButtonStyle`、`CardBorderStyle`、`SectionBorderStyle`、`QuietButtonStyle`、`AccentButtonStyle`、`ChoiceCardButtonStyle` / `ChoiceCardSelectedStyle`、`HintTextBlockStyle`、`MonoCaptionStyle`（`App.xaml:18-239`） | P1 | 全部新界面 | 只引用，不新增样式键 |
| 向导页脚范式：步骤指示 + 面板切换 + 自绘页脚 + 回车=下一步（`Views/OnboardingDialog.xaml:16-29,101-120`、`Views/OnboardingDialog.xaml.cs:81-133`） | P1 | 两个向导 | 照做 |
| `NativePickers.PickFolderAsync`（`Infrastructure/NativePickers.cs:11-18`） | P1 | 孵化向导「创建位置」 | 不改；P5 在同文件加文件选择 |
| `Services.SetPendingNotice / TakePendingNotice`（`Infrastructure/Services.cs:14-24`） | P1 | 跨页消息接力 | 不改 |
| `Api.AddProjectAsync(root, note)`（`Infrastructure/EngineApi.cs:105-110`） | P1 | 栈详情「立即注册」 | 不改 |
| 导航外壳改造（D-WN-13） | P2 | 技术栈页签与栈详情的进出 | P2 设计 §1.5 的五条（`NavItem.OwnerTag`、带参导航、`ItemInvoked`、无参重建回放 `page.CaptureState()`、窗口标题）落地后，P5 只加两条登记和一个 `NavigateToStack`。P2 设计 §1.3 的登记表写明 P5 的两条「届时插入，本文不占位」 |
| `ProjectNavState` 与 `NavigateToProject(state)`（D-WN-13.2） | P2 | 栈卡使用方链接、栈详情使用方链接、孵化成功跳详情 | P2 设计定为 `record ProjectNavState(string ProjectId, IReadOnlyDictionary<string, object?>? Sections = null)`（放 `ViewModels/ProjectDetailViewModel.cs`），调用写法 `NavigateToProject(new ProjectNavState(id))`；详情页的标题元素是 `DetailTitle`、消息条是 `DetailMsgBar`（标题名称 = 备注或路径）。**P2 设计只让列表页在 `Loaded` 时取 `Services.TakePendingNotice()`（见 P2 设计 §4.12「列表页消费待显消息」那一行），没有给详情页加**——孵化结果的消息要落到详情页，这一行由 P5 补 |
| 窗口标题按页覆盖（D-WN-13.6） | P2 | 技术栈两页、添加页 | P2 设计 §1.9：`PageBase` 增虚属性 `WindowTitle`（缺省 `null` = 应用名）与 `RefreshWindowTitle()`，外壳在 `RootFrame.Navigated` 与 `ApplyShellStrings` 里取。P5 覆写 `WindowTitle`，返回 `PageStacks.WindowTitle` / `StackDetail.WindowTitle`（§2）；添加页的 `PageAdd.WindowTitle` 由 P2 交付。标题必须含应用名，原因见 D-P5-1 |
| `StatePanel`（D-WN-16） | P2 | 技术栈页、栈详情的态 | P2 设计 §4.10：属性 `Prefix`、`State`、`Text`、`SubText`；加载态文案缺省 `Common.Loading`，空与失败文案由调用方给；AutomationId `{Prefix}State`、`{Prefix}StateText`；失败态不加「重试」钮 |
| `SectionBox`（D-WN-16） | P2 | 栈详情「资产文件」分区 | P2 设计 §4.10：属性 `Prefix`、`Title`、`Tools`、`Content`；标题的 AutomationId 是 `{Prefix}Title` |
| `ConfirmDialog` 多选形态（D-WN-16） | P2 | 想法导入「替换 / 追加 / 取消」三选 | P2 设计 §4.9：两种形态一起交付；多选形态的入口是「标题、正文、若干『标签 + 值』」，返回 `Task<string?>`（取消为 `null`），Esc = 取消、不绑回车；页脚只有选项钮、没有独立的取消钮——取消是调用方给出的选项之一；`XamlRoot` 由调用方传入；Id `ConfirmTitle` `ConfirmMessage` `ConfirmChoices`。点对话框外的遮罩**不关闭**（总览 D-WN-16 / D-WN-17.8 的定稿，P2 设计修订后 §4.9 也是这么写的；它修订前的「点遮罩 = 取消」已作废——原生 `ContentDialog` 没有这个能力，见 R-P5-19）；**本文用到这个对话框的断言与验收只走 Esc 和「取消」选项钮，不依赖遮罩**。P2 自己只用二选，并写明多选「没有调用方，没有 UIA 覆盖」——P5 的导入三选是它第一个调用方，§5.3 的 P5-H 是它第一份 UIA 覆盖 |
| 消息条上提到 `PageBase`（D-WN-16） | P2 | 三个页面的成功 / 错误消息 | P2 设计 §4.10：实例方法 `ShowMsg(InfoBar bar, InfoBarSeverity severity, string message, bool autoClose = false)`，`autoClose` 时 4 秒后收起（成功类传 `true`，错误类手动关） |
| `NativeClipboard`（D-WN-16） | P2 | 栈详情「复制 profile 路径」 | P2 设计 §4.10：`TrySetText(text) → bool`，任何异常记日志并返回 `false`；返回 `false` 时宿主显示 `StackDetail.CopyFailed` |
| `FileViewPane`（D-WN-16） | P3 | 栈资产文件查看编辑 | 公开面照 P3 设计 D-P3-6，见 §4.2。P3 设计已书面回应本文首版的四条要求（D-P3-6 第 9 点）：搜索与引用本来就不在面板里，不填插槽即可；`CanEdit` 只在读成功且 `editable` 为真时置真，读失败就没有「编辑」钮；面板自己不发消息，保存反馈由宿主发；元素角色名与本文一致，「无需回改」 |
| `MarkdownView`（D-WN-16） | P3 | 栈规则 / 技能文件渲染 | P3 设计 D-P3-5：公开面 `Markdown`（原文）、`IdPrefix`、`LinkRequested` 事件；链接点击不自己处理、上抛宿主。P5 作为 `FileViewPane` 的宿主要接它——随发栈的资产文件里有 27 个相对链接（§4.2） |
| `Common.Saved` / `Common.Edit` 两个串表键 | P3 | 栈文件保存成功的消息、「编辑」钮文字 | P3 设计的串表对账写明这两个键由它新增。P5 复用，不计入本期增量（§2.3） |
| `EngineApi` 改 `partial`（D-WN-18.1） | P2 | `EngineApi.Stacks.cs` | P5 开工时 `EngineApi` 必须已是 `partial`（现为 `sealed class`，`Infrastructure/EngineApi.cs:65`） |
| 读 / 写文档的端点方法（`EngineApi.Docs.cs`） | P3 | 栈文件读原文与保存 | P3 设计 §5 的两个方法，P5 直接调、不另写：`GetDocRawAsync`（`DocRaw(string? Path, string? Title, string Raw, bool Editable)`）、`SaveDocAsync`（`DocSaved(string? Path, int Bytes)`）；路径参数一律 `Uri.EscapeDataString`。P5 的宿主逻辑见 §4.2 |
| `DocLinks.Resolve(string fromPath, string href)`（`Infrastructure/DocLinks.cs`，静态纯函数） | P3 | 栈资产正文里相对链接的解析 | P3 设计 D-P3-5 第 7 点指定它是「唯一的实现，谁都不抄第二份」，并点名 P5 的栈详情页要用（P3 设计 §14 移交清单「给 P5」第 ① 点）。返回项目根相对路径，越出项目根返回空。P5 照 P3 文档分区同一条策略用（§4.2「正文里的链接」），不加第二条规则 |

### 0.2 本期新增与改动面

| 类型 | 文件 | 内容 |
|------|------|------|
| 新增页面 | `Views/StacksPage.xaml(.cs)` | 技术栈页签本页 |
| 新增页面 | `Views/StackDetailPage.xaml(.cs)` | 技术栈详情（二级页） |
| 新增对话框 | `Views/StackWizardDialog.xaml(.cs)` | 新建技术栈向导 |
| 新增控件 | `Views/Controls/IncubateWizard.xaml(.cs)` | 孵化向导面板（添加页私有，`UserControl`，`IdPrefix="AddWiz"`） |
| 新增控件 | `Views/Controls/KvPanel.xaml(.cs)` | 两向导预览共用的「键 / 值」表（P5 内部件，不列跨期件；自身不设 AutomationId） |
| 新增 VM | `ViewModels/StacksViewModel.cs`（含 `StackCardVm`、`UsedByVm`）、`StackDetailViewModel.cs`、`StackWizardViewModel.cs`、`IncubateWizardViewModel.cs` | 行级小 VM 与页面 VM 同文件（D-WN-20.1） |
| 新增 | `Infrastructure/EngineApi.Stacks.cs` | 本期端点与 DTO（§3.9） |
| 新增 | `Infrastructure/IdeaImport.cs` | 想法文件校验与字段建议的纯函数（§4.7） |
| 改 | `Views/NavigationRegistry.cs` | 两条登记、两个常量 |
| 改 | `MainWindow.xaml.cs` | `NavigateToStack`；技术栈两页的标题接入 |
| 改 | `Views/AddProjectPage.xaml(.cs)` | 恢复双模式；并入孵化向导；页头描述；页级消息条 |
| 改 | `Infrastructure/NativePickers.cs` | 加 `PickIdeaFileAsync` |
| 改 | `App.xaml` | 仅当 P2 尚未把 `ChipTemplate` 上提时做同一次搬移（P2 设计 §4.12 已含这一步） |
| 改 | `Views/ProjectDetailPage.xaml.cs`（P2 的页面） | `Loaded` 时取一次 `Services.TakePendingNotice()` 并显示——P2 设计只给列表页加了这一行，P5 补详情页的 |
| 改 | `Strings/{zh-CN,en-US}/Resources.json` | §2 的增量（121 键；另有 3 键由 P2 / P3 交付，P5 只引用） |
| 改 | `tools/smoke-ui/Program.cs` | §5 的断言段与辅助函数；`LoadResw` 的键清单（`:553-560`）；末尾通过语（`:97`） |
| 改 | `engine/gui-winui/README.md` | 工程结构段（`:13-39`，`Infrastructure/`、`ViewModels/`、`Views/`、串表、`tools/` 各行）与元素级冒烟说明（`:57-61`）同步 |

冒烟脚本本体（`tools/smoke.ps1`、`tools/smoke-ui.ps1`）与串表校验脚本（`tools/check-res-keys.mjs`）不改（D-WN-19 影响面）。期完成定义（D-WN-21.3）里的另两样交接物——实施记录与追平判定表——不在本表内，按 D-WN-21.5 写。

### 0.3 与总体设计（10-design-overview）的差异登记

没有硬冲突。下面五点是细化或出入，以本文为准，并请主会话回写 overview：

| # | overview 句面 | 本文 | 说明 |
|---|---------------|------|------|
| 1 | D-WN-20.3：`Shell.*` 对应 `gui.app.*` | `Shell.NavStacks` 的 zh 值取 `gui.stacks.title`「技术栈」 | 字典里没有 `gui.app.navStacks`；Vue 的「技术栈」页签本来就取 `gui.stacks.title`（`App.vue:130`） |
| 2 | D-WN-16：`ReportPanel` 的后来者含「P5（向导被拒后的报告）」 | P5 不宿主 `ReportPanel` | Vue 的孵化被拒后只提示并跳项目详情页（`WizardSteps.vue:117-120`），向导自身不渲染报告 |
| 3 | R-10(a)：「是否让详情页落地直达激活分区由 P5 设计定」 | **不做直达** | 对齐 Vue：只带项目 id 跳转（`AddView.vue:41-43`）。被拒提示里说的「详情页报告面板」在 Vue 现状并不自动展开，这是已登记的 Vue 现状缺口（overview R-10），原生不新增行为 |
| 4 | R-9：「添加页默认模式交给 P5 设计定」 | **默认「从想法新建」** | 见 D-P5-6 |
| 5 | D-WN-13.6：「技术栈两键 P5 加」，未定前缀 | `PageStacks.WindowTitle`、`StackDetail.WindowTitle` | 跟 P2 设计 §1.9 的命名走：页面标题键都放在各页自己的前缀下（`PageDetail.WindowTitle`、`PageAdd.WindowTitle` 等），不另立 `Shell.TitleStacks`；值仍逐字取 `gui.app.titleStacks` / `gui.app.titleStackDetail` |

### 0.4 决策速查

| 编号 | 决策 | 一句话 |
|------|------|--------|
| D-P5-1 | 导航登记与进出路径 | 「技术栈」第二个页签；栈详情是它的二级页；返回一律页内链接 |
| D-P5-2 | 技术栈列表页组成 | 头行（标题 + 引擎版本 / 右端新建钮）+ 栈卡自适应网格 |
| D-P5-3 | 栈详情页组成与三态 | 头部 + 「资产文件」分区；存在 / 不存在 / 引擎目录未注册三态 |
| D-P5-4 | 栈文件查看编辑复用 `FileViewPane` | 宿主管树 / 读 / 存；五处不照搬 Vue 现状（含正文里的相对链接可点） |
| D-P5-5 | 新建技术栈向导 | `ContentDialog` 两步；不激活；自带关闭钮 |
| D-P5-6 | 添加页双模式 | 默认「从想法新建」；两面板常驻、`Visibility` 切换 |
| D-P5-7 | 孵化向导 | 页内三步；成功带项目 id 跳详情 |
| D-P5-8 | 想法文件导入三态 | 为空直接填 / 已有内容三选 / 校验不过报错；纯函数逐函数平移 |
| D-P5-9 | 数据、状态与异步 | 页面自取、写后自刷新、过期响应丢弃、失败留痕 |
| D-P5-10 | 后端客户端建模 | 清单 / 目录 / 向导结果强类型；`manifest`、`check`、`report` 用 `JsonElement` |
| D-P5-11 | 错误呈现 | 一律显示服务端短句；503 = 引擎不可用；栈详情 404 = 不存在 |
| D-P5-12 | 观感与布局 | 沿 P1 样式；三个图标码位已在本机字体渲染核对 |
| D-P5-13 | AutomationId | 前缀 `Stacks*` / `StackDetail*` / `StackWiz*` / `AddMode*` / `AddWiz*` |
| D-P5-14 | 隔离验证安全纪律 | 创建位置守卫、端口归属核对（本轮有一次事故，见 §9.2） |

---

## 1. 信息架构与导航

### D-P5-1 导航登记与进出路径

- **决策**：
  1. 「技术栈」是一级页签第二个，插在「项目」之后（D-WN-12.1）。`NavigationRegistry.Default => Items[0]`（`Views/NavigationRegistry.cs:36`）不受影响。
  2. 技术栈详情是「技术栈」页签下的二级页：`Frame` 进入、带归属页签、不进页签栏（D-WN-12.2）。
  3. 返回一律显式导航：页面内「← 技术栈列表」→ `Services.Window.NavigateToTag(NavigationRegistry.StacksTag)`。不启用后退栈（D-WN-13.5）。
  4. 新建技术栈向导是对话框，不在导航层级内。
  5. 悬浮加号规则不变：只在项目列表页显示（`MainWindow.xaml.cs:178-180`），技术栈两页与添加页都隐藏。

- **登记表**（`NavigationRegistry.Items` 现四条，`Views/NavigationRegistry.cs:22-29`，P2 先加 `project` 并给 `NavItem` 加 `OwnerTag`；P5 追加两条）：

  | Tag | TitleKey | PageType | IsTab | OwnerTag | 位置 |
  |-----|----------|----------|-------|----------|------|
  | `stacks`（新常量 `StacksTag`） | `Shell.NavStacks` | `StacksPage` | 是 | `stacks` | `projects` 之后、`settings` 之前 |
  | `stack-detail`（新常量 `StackDetailTag`） | `Shell.NavStacks` | `StackDetailPage` | 否 | `stacks` | 末条 |

  非页签页的 `TitleKey` 不显示（`BuildNavItems` 只遍历 `Tabs`，`MainWindow.xaml.cs:125-133`），填归属页签的标题键。

- **带参导航**：`internal sealed record StackNavState(string Name);`。外壳加 `public void NavigateToStack(StackNavState state)`，照 `NavigateToProject` 的写法（`MainWindow.xaml.cs:160-170`）：`NavigationRegistry.Find(StackDetailTag)` → `RootFrame.Navigate(entry.PageType, state)`。

- **页面读参与重建回放**：`StackDetailPage.OnNavigatedTo` 读 `e.Parameter`：是 `StackNavState` → 记下栈名；不是（无参重建）→ 直接落「技术栈不存在」态。`CaptureState()`（D-WN-13.3，P2 在 `PageBase` 加的虚方法）返回 `new StackNavState(栈名)`——语言切换重建时栈名不丢。

- **进出路径表**：

  | 页面 | 归属页签 | 进入点 | 返回点 |
  |------|----------|--------|--------|
  | 技术栈列表 | 技术栈 | 点「技术栈」页签；栈详情的「← 技术栈列表」与「回技术栈列表」 | 点其它页签 |
  | 技术栈详情 | 技术栈 | 栈卡整卡点击；新建技术栈成功（对话框关闭后直达） | 「← 技术栈列表」；栈不存在时的「回技术栈列表」 |
  | 项目详情（P2 页面） | 项目 | 栈卡或栈详情里的使用方链接（`StacksView.vue:53`、`StackDetailView.vue:145`）；孵化成功（`AddView.vue:41-43`） | 由 P2 定义 |
  | 添加项目（P1 页面，P5 恢复双模式） | 项目 | 悬浮加号；项目列表空态按钮 | 「← 项目列表」；手动添加成功回列表（`AddProjectPage.xaml.cs:79`）。**孵化成功不回列表，跳新项目详情** |
  | 设置 | 设置 | 技术栈页失败态的「到设置页检查引擎位置」（`StacksView.vue:42`） | 点其它页签 |

- **窗口标题**（D-WN-13.6，机制归 P2）：两个页面各自覆写 `PageBase.WindowTitle`（P2 设计 §1.9 的虚属性）——技术栈列表返回 `PageStacks.WindowTitle` 代入应用名（`Shell.WindowTitle`）；栈详情返回 `StackDetail.WindowTitle` 代入栈名与应用名。两键都必须含应用名——单实例二启聚焦先按 `Shell.WindowTitle` 的两个语言值找精确标题，找不到才回退到「窗口标题包含该值」的枚举（`Infrastructure/SingleInstance.cs:47-63`，overview R-8）；页面标题一旦不含应用名，二启就聚焦不到。

- **理由**：Vue 的路由表就是「四个页签 + 栈详情独立页 + 新建栈弹窗」（`router.js:2`、`StacksView.vue:2-3`），用户已认可。
- **证据**：`App.vue:128-134`（页签与高亮）、`router.js:12-13`（栈详情路由）、`StacksView.vue:24-31`、`StackDetailView.vue:123-127`。

---

## 2. 逐区文案映射（串表增量）

### 2.1 规则（承 D-WN-5.1、D-WN-20.3、D-WN-20.4）

1. **zh 值 = `engine/gui/src/lang/zh-CN.mjs` 同键值逐字；en 值 = `en.mjs` 同键值逐字**。两文件同名键行号相同，表里「来源」列只写一个行号。
2. Vue 模板里没走字典的字面量同样搬：中文的以模板为 zh 事实源，en 侧补译并在 §2.10 标「补译」。
3. **前缀对应**：`PageStacks.*` ← `gui.stacks.*`；`StackDetail.*` ← `gui.stackDetail.*`；`StackWiz.*`、`AddWiz.*` ← `gui.wiz.*`（两个向导各自的键）；`Wizard.*` ← `gui.wiz.prev` / `next` 与两处都用的向导通用词。
4. **占位符** `{n1}` `{n2}` … 与 `PageBase.S(key, args)` 的顺序替换同义（`Views/PageBase.cs:21-27`）。
5. **值首 / 值尾的空格是文案的一部分，必须保留**（表里在「注」列标出）。JSON 里换行写 `\n`。
6. **`gui.wiz.step2Body` 的值里有一个换行加 8 个空格**（源文件排版遗留，`zh-CN.mjs:295`、`en.mjs:295`）。Vue 在 HTML 里把它折叠成一个空格显示。原生串表**逐字保留**，显示前做一次折叠：把「换行后紧跟的空格或制表符」换成单个空格（正则 `\r?\n[ \t]+`）。`AddWiz.ImportConfirm` 的三行换行后面紧跟文字，不受这条影响，照常换行显示。两个向导预览区不涉及。
7. 服务端给出的显示串不在客户端重造（§3.10）。
8. 既有键直接复用、不重加：`Common.Cancel` / `Common.Ok` / `Common.Save` / `Common.Saving` / `Common.Loading` / `Common.Close` / `Common.None`（`Strings/zh-CN/Resources.json:16-22`）、`PageAdd.*` 15 键（`:56-70`）、`Wizard.Prev` / `Wizard.Next`（`:142-143`）、`Shell.WindowTitle`（`:2`）。
9. 键集校验 `node engine/gui-winui/tools/check-res-keys.mjs` 照跑；该脚本只校验键集相等与空值（`tools/check-res-keys.mjs:23-34`），**不校验占位符**，所以占位符要靠冒烟里代入真实值来验（§5）。

### 2.2 `Shell.*`（1 键）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `Shell.NavStacks` | `gui.stacks.title`（98） | `技术栈` | `Stacks` | 页签文字；值来源见 §0.3 #1 |

### 2.3 `Common.*`（本期 0 键）

栈文件保存成功的 `Common.Saved`（← `gui.common.saved`，70）与「编辑」钮的 `Common.Edit`（← `gui.common.edit`，86）P5 要用，但它们由 P3 交付——P3 设计的串表对账写明这两个键记在它名下、文字与上面两个字典值逐字一致。P5 复用、不重加；P3 若因故没交付这两个键，P5 按同一来源补建。

### 2.4 `PageStacks.*`（14 键）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `PageStacks.Title` | `gui.stacks.title`（98） | `技术栈` | `Stacks` | 页标题（`StacksView.vue:37`） |
| `PageStacks.WindowTitle` | `gui.app.titleStacks`（376） | `技术栈 — {n1}` | `Stacks — {n1}` | 窗口标题，`{n1}` = 应用名；前缀跟 P2 设计 §1.9 走（§0.3 #5） |
| `PageStacks.EngineVersion` | `gui.stacks.engineVersion`（41） | `· 引擎 {n1}` | `· engine {n1}` | 页标题后的弱化文字，`{n1}` = `engine.version` |
| `PageStacks.NewBtn` | `gui.stacks.newBtn`（45） | `+ 新建技术栈` | `+ New stack` | 头行右端主按钮 |
| `PageStacks.Empty` | `gui.stacks.empty`（43） | `引擎目录暂无技术栈——点右上「+ 新建技术栈」创建第一个。` | `No stacks in the engine directory yet — click "+ New stack" (top right) to create the first one.` | 文案说「右上」，所以新建钮必须在头行最右端 |
| `PageStacks.OpenDetail` | `gui.stacks.openDetail`（44） | `进入技术栈详情` | `Open stack details` | 栈卡提示 |
| `PageStacks.AssetCountTip` | `gui.stacks.assetCountTip`（46） | `rules/skills/agents 资产数` | `rules/skills/agents asset counts` | 资产计数芯片提示 |
| `PageStacks.AssetCounts` | `gui.stacks.assetCounts`（47） | `规则 {n1} · 技能 {n2} · 代理 {n3}` | `rules {n1} · skills {n2} · agents {n3}` | `{n1}`=`assets.rules`、`{n2}`=`assets.skills`、`{n3}`=`assets.agents` |
| `PageStacks.UsedBy` | `gui.stacks.usedBy`（99） | `使用：` | `Used by: ` | en 值尾有一个空格 |
| `PageStacks.NoUsedBy` | `gui.stacks.noUsedBy`（48） | `暂无项目使用` | `Not used by any project` | 栈卡使用方行 |
| `PageStacks.EnvChip` | 模板字面量（`StacksView.vue:49`） | `env {n1}` | `env {n1}` | `{n1}` = `requiresEnv.length`；非中文字面量，zh/en 同值 |
| `PageStacks.ParseFailedPrefix` | `gui.stacks.parseFailedPrefix`（100） | `manifest 解析失败：` | `manifest parse failed: ` | en 值尾有一个空格 |
| `PageStacks.ParseFailed` | `gui.stacks.parseFailed`（79） | `manifest 解析失败：{n1}` | `manifest parse failed: {n1}` | 只被栈详情用（`StackDetailView.vue:141`），按前缀规则仍归 `PageStacks` |
| `PageStacks.CheckEngineSettings` | `gui.stacks.checkEngineSettings`（42） | `到设置页检查引擎位置` | `check the engine location in Settings` | 失败态里的链接 |

读侧遇到非服务端错误（连接中断、超时）不另建键，用 P2 新增的通用键 `Common.RequestFailed`（P2 设计的串表，文字「本机服务没有在限定时间内响应——请稍后重试；如果一直出现，详情见诊断日志。」）；P2 实际交付若没有这个键，按 P2 设计里的文字补建。

### 2.5 `StackDetail.*`（19 键）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `StackDetail.WindowTitle` | `gui.app.titleStackDetail`（377） | `{n1} — 技术栈 — {n2}` | `{n1} — Stacks — {n2}` | 窗口标题，`{n1}` = 栈名，`{n2}` = 应用名 |
| `StackDetail.Back` | `gui.stackDetail.back`（76） | `← 技术栈列表` | `← Stack list` | 返回链接 |
| `StackDetail.Missing` | `gui.stackDetail.missing`（77） | `技术栈不存在——可能已被移除。` | `Stack not found — it may have been removed.` | 不存在态 |
| `StackDetail.BackToList` | `gui.stackDetail.backToList`（78） | `回技术栈列表` | `Back to the stack list` | 不存在态里的链接 |
| `StackDetail.CopyPath` | `gui.stackDetail.copyPath`（88） | `复制 profile 路径` | `Copy profile path` | 头部右侧安静钮（兼提示） |
| `StackDetail.Copied` | `gui.stackDetail.copied`（89） | `路径已复制` | `Path copied` | 成功消息 |
| `StackDetail.CopyFailed` | `gui.stackDetail.copyFailed`（90） | `复制失败：{n1}` | `Copy failed: {n1}` | 失败消息，`{n1}` = 失败原因 |
| `StackDetail.UsedByLine` | `gui.stackDetail.usedByLine`（91） | `被 {n1} 个项目使用：` | `Used by {n1} projects:` | `{n1}` = 使用方个数 |
| `StackDetail.NoUsedByHint` | `gui.stackDetail.noUsedByHint`（85） | `暂无项目使用——到项目详情页激活区勾选本栈。` | `Not used by any project — tick this stack in the activation area of a project's detail page.` | 无使用方时 |
| `StackDetail.FilesTitle` | `gui.stackDetail.filesTitle`（80） | `资产文件` | `Asset files` | 分区标题 |
| `StackDetail.NotRegistered` | `gui.stackDetail.notRegistered`（81） | `引擎目录未注册到工作台——栈文件查看/编辑需经引擎目录注册项。` | `The engine directory is not registered in the workbench — viewing/editing stack files goes through the engine directory's registration entry.` | Vue 模板没用这个键，硬编码了同一句（`StackDetailView.vue:164`）；原生用字典键，文字相同 |
| `StackDetail.Registering` | `gui.stackDetail.registering`（82） | `注册中…` | `Registering…` | 注册钮进行中 |
| `StackDetail.RegisterNow` | `gui.stackDetail.registerNow`（83） | `立即注册` | `Register now` | 注册钮 |
| `StackDetail.Registered` | `gui.stackDetail.registered`（74） | `引擎目录已注册——栈文件可查看/编辑` | `Engine directory registered — stack files can be viewed/edited` | 注册成功消息 |
| `StackDetail.RegisterFailed` | `gui.stackDetail.registerFailed`（75） | `注册失败：{n1}` | `Registration failed: {n1}` | 注册失败消息 |
| `StackDetail.EngineNote` | `gui.stackDetail.engineNote`（73） | `引擎工作台（本仓）` | `Engine workbench (this repo)` | 注册引擎目录时写入的项目备注（`StackDetailView.vue:86`） |
| `StackDetail.GuideTitle` | `gui.stackDetail.guideTitle`（92） | `选一个文件开始` | `Pick a file to begin` | 右栏引导面板 |
| `StackDetail.GuideSub` | `gui.stackDetail.guideSub`（93） | `rules / skills / profile.yaml 都可以看，也能直接编辑` | `View any asset file — rules, skills, profile.yaml — and edit it in place` | 右栏引导面板；这句与后端现状不符，见 §7 R-P5-8 |
| `StackDetail.PickFile` | `gui.stackDetail.pickFile`（87） | `左侧选择资产文件查看（rules / skills / profile.yaml）` | `Pick an asset file on the left to view (rules / skills / profile.yaml)` | 引擎目录未注册时右栏的文字（Vue 现状如此，`StackDetailView.vue:190`） |

非服务端错误同 §2.4 末段，用 `Common.RequestFailed`。

未搬：`gui.stackDetail.usedByCount`（`zh-CN.mjs:84`）——Vue 任何模板都没用（本轮 grep 全客户端零引用）。

### 2.6 `Wizard.*`（新增 6 键；`Wizard.Prev` / `Wizard.Next` 既有）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `Wizard.DisplayName` | `gui.wiz.displayName`（206） | `显示名` | `Display name` | 两个向导共用（`StackWizardModal.vue:66`、`WizardSteps.vue:144`） |
| `Wizard.DisplayPlaceholder` | `gui.wiz.displayPlaceholder`（185） | `人类可读名` | `Human-readable name` | 两个向导共用 |
| `Wizard.WillCreate` | `gui.wiz.willCreate`（191） | `将创建` | `Will create` | 两个向导预览首行 |
| `Wizard.Creating` | `gui.wiz.creating`（181） | `创建中…` | `Creating…` | 两个向导创建进行中 |
| `Wizard.ConfirmCreate` | `gui.wiz.confirmCreate`（213） | `确认创建` | `Create` | 两个向导末步按钮 |
| `Wizard.CreateFailed` | 原生新增 | `创建请求没有得到结果——请先到目标位置确认是否已经创建，再决定要不要重试；详情见诊断日志。` | `The create request returned no result — check the target location to see whether it was created before you retry; see the diagnostic log.` | 只用于非服务端错误（连接中断、超时）。创建是有落盘副作用的写操作，请求超时不等于没建成——这句话要用户先去看一眼再重试，不能只说「失败」；原始异常进日志 |

### 2.7 `StackWiz.*`（30 键）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `StackWiz.StackTitle` | `gui.wiz.stackTitle`（199） | `新建技术栈` | `New stack` | 对话框标题 |
| `StackWiz.StepInfo` | `gui.wiz.stepInfo`（423） | `① 信息` | `① Info` | 步骤一 |
| `StackWiz.StepPreview` | `gui.wiz.stepPreview2`（424） | `② 预览确认` | `② Preview & confirm` | 步骤二 |
| `StackWiz.NameLabel` | `gui.wiz.nameLabel`（205） | `栈名` | `Stack name` | |
| `StackWiz.NameHint` | `gui.wiz.nameHint`（182） | `（kebab-case，兼作 profiles/ 目录名）` | `(kebab-case; also the profiles/ directory name)` | |
| `StackWiz.NamePlaceholder` | `gui.wiz.namePlaceholder`（211） | `如 my-stack` | `e.g. my-stack` | |
| `StackWiz.NameErr` | `gui.wiz.nameErr`（183） | `需 ^[a-z][a-z0-9-]{1,31}$` | `Must match ^[a-z][a-z0-9-]{1,31}$` | 栈名非空且不合法时 |
| `StackWiz.DisplayHint` | `gui.wiz.displayHint`（184） | `（可空 = 用栈名）` | `(optional; defaults to the stack name)` | 只属新建栈向导 |
| `StackWiz.LayersLabel` | `gui.wiz.layersLabel`（207） | `分层` | `Layers` | |
| `StackWiz.LayersHint` | `gui.wiz.layersHint`（186） | `（rules 模板按层生成；全不选默认 backend）` | `(rules templates are generated per layer; none selected defaults to backend)` | |
| `StackWiz.LayerBackend` | `gui.wiz.layerBackend`（187） | `backend（后端）` | `backend (server side)` | 复选框 |
| `StackWiz.LayerFrontend` | `gui.wiz.layerFrontend`（188） | `frontend（前端）` | `frontend (UI)` | 复选框 |
| `StackWiz.EnvLabel` | `gui.wiz.envLabel`（208） | `环境变量` | `Environment variables` | |
| `StackWiz.EnvHint` | `gui.wiz.envHint`（189） | `（可选，逗号分隔大写下划线；激活时按 E-07 补值）` | `(optional; comma-separated UPPERCASE_WITH_UNDERSCORES; values filled per E-07 at activation)` | |
| `StackWiz.EnvPlaceholder` | `gui.wiz.envPlaceholder`（212） | `如 BACKEND_ROOT, FRONTEND_ROOT` | `e.g. BACKEND_ROOT, FRONTEND_ROOT` | |
| `StackWiz.EnvErr` | `gui.wiz.envErr`（190） | `每项需 ^[A-Z][A-Z0-9_]*$` | `Each entry must match ^[A-Z][A-Z0-9_]*$` | 环境变量非空且不合法时 |
| `StackWiz.NoRequiresEnv` | `gui.wiz.noRequiresEnv`（192） | `（无 requires_env）` | `(no requires_env)` | |
| `StackWiz.RequiresEnvLine` | `gui.wiz.requiresEnvLine`（193） | ` · requires_env=[{n1}]` | ` · requires_env=[{n1}]` | zh、en 值首各有一个空格；`{n1}` = 环境变量逗号连接 |
| `StackWiz.AssetTemplates` | `gui.wiz.assetTemplates`（194） | `资产模板` | `Asset templates` | |
| `StackWiz.TemplateWording` | `gui.wiz.templateWording`（195） | `模板措辞` | `Template wording` | |
| `StackWiz.SlotizedNote` | `gui.wiz.slotizedNote`（196） | `槽位化（零栈专名）——创建即过 C-09 纯净性` | `Slotted (zero stack proper names) — passes the C-09 purity check on creation` | |
| `StackWiz.NotActivated` | `gui.wiz.notActivated`（197） | `不激活` | `Not activated` | |
| `StackWiz.NotActivatedNote` | `gui.wiz.notActivatedNote`（198） | `仅落骨架 + 即刻 check 校验；到项目激活区选用` | `Only the skeleton is written + an immediate check; pick it in a project's activation section` | |
| `StackWiz.CreatedToast` | `gui.wiz.createdToast`（178） | `已创建 {n1} · check {n2}{n3}` | `Created {n1} · check {n2}{n3}` | `{n1}` = 栈名，`{n2}` = `check.verdict`，`{n3}` = 下面两键之一 |
| `StackWiz.CheckWarnNote` | `gui.wiz.checkWarnNote`（179） | `（{n1} WARN：requires_env 到项目侧按 E-07 补）` | ` ({n1} WARN: fill requires_env on the project side per E-07)` | en 值首有一个空格；`{n1}` = `check.summary.warn` |
| `StackWiz.CheckAllGreen` | `gui.wiz.checkAllGreen`（180） | ` 全绿` | ` all green` | zh、en 值首各有一个空格 |
| `StackWiz.PathPreview` | 模板字面量（`StackWizardModal.vue:81`） | `…/profiles/{n1}/` | `…/profiles/{n1}/` | `{n1}` = 栈名；非中文字面量，zh/en 同值 |
| `StackWiz.ManifestKey` | 模板字面量（`StackWizardModal.vue:82`） | `profile.yaml` | `profile.yaml` | 预览第二行的键 |
| `StackWiz.ManifestValue` | 模板字面量（`StackWizardModal.vue:82`） | `type=techstack · layers=[{n1}]{n2}` | `type=techstack · layers=[{n1}]{n2}` | `{n1}` = 分层逗号连接，`{n2}` = `StackWiz.RequiresEnvLine` 或 `StackWiz.NoRequiresEnv` |
| `StackWiz.AssetTemplatesValue` | 模板字面量（`StackWizardModal.vue:83`） | `{n1} + skills/stack-specs/SKILL.md` | `{n1} + skills/stack-specs/SKILL.md` | `{n1}` = 每个分层 `rules/<分层>-rules.md` 用 ` + ` 连接 |

### 2.8 `AddWiz.*`（47 键）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `AddWiz.StepBasic` | `gui.wiz.stepBasic`（282） | `① 基本信息` | `① Basics` | |
| `AddWiz.StepStacks` | `gui.wiz.stepStacks`（283） | `② 选技术栈` | `② Pick stacks` | |
| `AddWiz.StepPreview` | `gui.wiz.stepPreview`（284） | `③ 预览确认` | `③ Preview & confirm` | |
| `AddWiz.ProjectName` | `gui.wiz.projectName`（276） | `项目名` | `Project name` | 也是字段建议消息里的字段名 |
| `AddWiz.ProjectNameHint` | `gui.wiz.projectNameHint`（285） | `（kebab-case，兼作仓目录名）` | `(kebab-case; also the repo directory name)` | |
| `AddWiz.NamePlaceholder` | 模板字面量（`WizardSteps.vue:141`） | `如 demo-app` | `e.g. demo-app` | en 补译 |
| `AddWiz.ProjectNameErr` | `gui.wiz.projectNameErr`（286） | `需 ^[a-z][a-z0-9-]{1,31}$（小写字母开头，2-32 位）` | `Must match ^[a-z][a-z0-9-]{1,31}$ (starts with a lowercase letter, 2-32 chars)` | 项目名非空且不合法时 |
| `AddWiz.DisplayNameHint` | `gui.wiz.displayNameHint`（287） | `（可空 = 用项目名）` | `(optional; defaults to the project name)` | |
| `AddWiz.LocationLabel` | `gui.wiz.locationLabel`（352） | `创建位置` | `Creation location` | |
| `AddWiz.LocationHint` | `gui.wiz.locationHint`（288） | `（新项目将建于该位置下的同名文件夹）` | `(the new project is created in a same-named folder under this location)` | |
| `AddWiz.ParentPlaceholder` | 模板字面量（`WizardSteps.vue:150`） | `D:\Project` | `D:\Project` | 仅占位提示 |
| `AddWiz.IdeaLabel` | `gui.wiz.ideaLabel`（353） | `想法描述` | `Idea description` | |
| `AddWiz.IdeaHint` | `gui.wiz.ideaHint`（289） | `（可选——将作为设计阶段 D0 种子落 idea.md）` | `(optional — saved as idea.md, the D0 seed for the design phase)` | |
| `AddWiz.ImportBtn` | `gui.wiz.importBtn`（291） | `导入文件` | `Import file` | 想法描述标签行右侧的钮 |
| `AddWiz.ImportTip` | `gui.wiz.importTip`（290） | `导入 .md / .markdown / .txt 文件填充（1MB 上限）` | `Import a .md / .markdown / .txt file to fill it (1MB max)` | 导入钮提示 |
| `AddWiz.ImportTitle` | 脚本字面量（`WizardSteps.vue:76`） | `导入文件` | `Import file` | 三选确认对话框的标题；en 补译 |
| `AddWiz.IdeaPlaceholder` | `gui.wiz.ideaPlaceholder`（292） | `一两句话描述这个项目想做什么…` | `Describe in a sentence or two what this project wants to do…` | |
| `AddWiz.NoteLabel` | `gui.wiz.noteLabel`（354） | `注册备注` | `Registration note` | |
| `AddWiz.NoteHint` | `gui.wiz.noteHint`（293） | `（可选）` | `(optional)` | |
| `AddWiz.NotePlaceholder` | `gui.wiz.notePlaceholder`（294） | `工作台卡片备注` | `Workbench card note` | |
| `AddWiz.Step2Body` | `gui.wiz.step2Body`（295） | `栈资产将由当前引擎挂载进新仓；此处不选业务（新仓自身即业务 profile）。\n        可零选（=仅建骨架不激活，落地后为未激活）。` | `Stack assets will be mounted into the new repo by the current engine; no business is picked here (the new repo itself is the business profile).\n        You may pick none (= skeleton only without activation; it lands deactivated).` | 值内 `\n` 后有 8 个空格，显示时按 §2.1 第 6 条折叠 |
| `AddWiz.CatalogEmpty` | `gui.wiz.catalogEmpty`（296） | `引擎目录为空或不可读{n1}` | `The engine directory is empty or unreadable{n1}` | `{n1}` = 空串，或目录读取失败时的 `：` 加失败短句 |
| `AddWiz.BundledStack` | `gui.wiz.bundledStack`（297） | `{n1} · 引擎随发` | `{n1} · engine-bundled` | `{n1}` = 目录里该栈的 `title` |
| `AddWiz.CatalogFailed` | `gui.wiz.catalogFailed`（269） | `引擎目录读取失败：{n1}` | `Failed to read the engine directory: {n1}` | |
| `AddWiz.Skeleton` | `gui.wiz.skeleton`（298） | `骨架` | `Skeleton` | |
| `AddWiz.SkeletonValue` | `gui.wiz.skeletonValue`（299） | `.claude/ · profiles/{n1}/（profile + knowledge 四节 + workspace 含 INDEX，D0 起步）· CLAUDE.md · git init` | `.claude/ · profiles/{n1}/ (profile + four knowledge sections + workspace with INDEX, ready for D0) · CLAUDE.md · git init` | **en 不是逐字**：`en.mjs:299` 的占位符是 `{{name}}`，代入 `{n1}` 不会生效，原生改成 `{n1}`（§7 R-P5-7） |
| `AddWiz.WillActivate` | `gui.wiz.willActivate`（300） | `将激活` | `Will activate` | |
| `AddWiz.ActivateCombo` | `gui.wiz.activateCombo`（301） | `业务 {n1}，技术栈 {n2}` | `business {n1}, stacks {n2}` | `{n1}` = 项目名，`{n2}` = 所选栈用 `、` 连接 |
| `AddWiz.ActivateNone` | `gui.wiz.activateNone`（302） | `不激活（纯骨架，未激活）` | `no activation (skeleton only, left inactive)` | |
| `AddWiz.WillRegister` | `gui.wiz.willRegister`（303） | `将注册` | `Will register` | |
| `AddWiz.RegisterValue` | `gui.wiz.registerValue`（304） | `工作台{n1}，落地即可复制 /design 开跑` | `Workbench{n1} — copy /design to start once it lands` | `{n1}` = `AddWiz.NoteSuffix` 或空串 |
| `AddWiz.NoteSuffix` | `gui.wiz.noteSuffix`（305） | `（备注：{n1}）` | ` (note: {n1})` | en 值首有一个空格；`{n1}` = 备注原文（不裁剪） |
| `AddWiz.EngineDir` | `gui.wiz.engineDir`（306） | `引擎目录` | `Engine directory` | |
| `AddWiz.EngineDirNote` | `gui.wiz.engineDirNote`（307） | `不驻留任何业务文件（独立仓直建）` | `holds no business files (created as a standalone repo)` | |
| `AddWiz.FileReadFailed` | `gui.wiz.fileReadFailed`（271） | `文件读取失败——请重试或改用复制粘贴` | `Failed to read the file — retry or paste the content instead` | |
| `AddWiz.ImportConfirm` | `gui.wiz.importConfirm`（272） | `已读取「{n1}」（{n2} 字）。\n想法描述已有内容（{n3} 字）。\n替换 = 覆盖现有内容；追加 = 保留现有内容，空一行后接上导入内容。` | `Read "{n1}" ({n2} chars).\nThe idea description already has content ({n3} chars).\nReplace = overwrite the current content; Append = keep the current content and add the imported text after a blank line.` | 三行，保留换行；`{n1}` = 文件名，`{n2}` = 导入文本裁剪后字数，`{n3}` = 现有文本裁剪后字数 |
| `AddWiz.ImportReplace` | `gui.wiz.importReplace`（273） | `替换现有内容` | `Replace existing content` | 三选之一 |
| `AddWiz.ImportAppend` | `gui.wiz.importAppend`（274） | `追加到末尾` | `Append to the end` | 三选之二 |
| `AddWiz.Imported` | `gui.wiz.imported`（275） | `已导入 {n1}（{n2} 字）→ 已填入想法描述` | `Imported {n1} ({n2} chars) → filled into the idea description` | `{n1}` = 文件名，`{n2}` = 填入后想法文本裁剪后的字数 |
| `AddWiz.Suggested` | `gui.wiz.suggested`（277） | `已按导入内容建议{n1}——可修改` | `Suggested {n1} from the imported content — feel free to edit` | `{n1}` = 被建议的字段名用 `、` 连接 |
| `AddWiz.FileTypeUnsupported` | `gui.wiz.fileTypeUnsupported`（419） | `仅支持 .md / .markdown / .txt 文本文件` | `Only .md / .markdown / .txt text files are supported` | |
| `AddWiz.FileTooLarge` | `gui.wiz.fileTooLarge`（420） | `文件超过 1MB 上限（约 {n1}MB）——请删减后再导入` | `The file exceeds the 1MB limit (~{n1}MB) — trim it before importing` | `{n1}` = 字节数换算 MB 保留一位小数 |
| `AddWiz.FileEmpty` | `gui.wiz.fileEmpty`（421） | `文件内容为空——没有可导入的文字` | `The file is empty — nothing to import` | |
| `AddWiz.CreatedRefused` | `gui.wiz.createdRefused`（278） | `仓已创建，但激活被门禁拒绝——详情页报告面板有修复指引` | `The repo was created, but activation was denied by the gate — the report panel on the detail page has fix guidance` | `report.status` 为 `refused` 时 |
| `AddWiz.Created` | `gui.wiz.created`（279） | `已创建{n1}：{n2}` | `Created{n1}: {n2}` | `{n1}` = 下面两键之一，`{n2}` = `project.root` |
| `AddWiz.AndActivated` | `gui.wiz.andActivated`（280） | `并激活` | ` & activated` | en 值首有一个空格；有 `report` 时 |
| `AddWiz.SkeletonOnly` | `gui.wiz.skeletonOnly`（281） | `（纯骨架）` | ` (skeleton only)` | en 值首有一个空格；`report` 为 `null` 时 |

未搬：`gui.wiz.pickParentTitle`「选择项目创建位置」（`zh-CN.mjs:270`）——它是 Tauri 目录选择对话框的标题；原生 `FolderPicker` 没有标题参数，选择钮的提示沿用既有的 `PageAdd.PickTip` 与 `PageAdd.PickLabel`。

### 2.9 `PageAdd.*`（新增 4 键；其余 15 键 P1 已有）

| 原生键 | Vue 键（行号） | zh-CN 值 | en-US 值 | 注 |
|--------|----------------|----------|----------|----|
| `PageAdd.ModeWizardTitle` | `gui.add.modeWizardTitle`（96） | `从想法新建` | `Start from an idea` | 模式卡标题 |
| `PageAdd.ModeWizardDesc` | `gui.add.modeWizardDesc`（97） | `描述你的想法，向导会建独立仓、预激活并注册到工作台，一步到位。` | `Describe your idea — the wizard creates a standalone repo, pre-activates it and registers it here.` | 模式卡说明 |
| `PageAdd.HeadDesc` | 模板硬编码（`AddView.vue:53`） | `把已有的引擎项目仓接入工作台，或从一个想法直接孵化新仓。` | `Connect an existing engine project repo to the workbench, or incubate a new repo straight from an idea.` | 页头描述；en 补译。P1 单模式时没搬这句（`02-impl-pages.md:111`），双模式恢复后补上 |
| `PageAdd.ModeBandLabel` | `aria-label` 硬编码（`AddView.vue:57`） | `添加方式` | `How to add` | 模式卡带的辅助名称；en 补译 |

### 2.10 原生新增文案清单（没有 Vue 字典来源，请用户过目）

共 11 条：10 条是把 Vue 模板 / 脚本里的字面量搬进串表（其中 4 条 Vue 没有英文可搬，同时补了 en 译），1 条是原生兜底人话（`Wizard.CreateFailed`）。`Shell.NavStacks` 与两个 `*.WindowTitle` 不在此列——它们取自字典，只是换了前缀。

| 键 | zh | en | 性质 |
|----|----|----|------|
| `PageStacks.EnvChip` | env {n1} | env {n1} | 模板字面量搬运 |
| `Wizard.CreateFailed` | 创建请求没有得到结果——请先到目标位置确认是否已经创建，再决定要不要重试；详情见诊断日志。 | The create request returned no result — check the target location to see whether it was created before you retry; see the diagnostic log. | 原生兜底人话 |
| `StackWiz.PathPreview` | …/profiles/{n1}/ | 同 zh | 模板字面量搬运 |
| `StackWiz.ManifestKey` | profile.yaml | 同 zh | 模板字面量搬运 |
| `StackWiz.ManifestValue` | type=techstack · layers=[{n1}]{n2} | 同 zh | 模板字面量搬运 |
| `StackWiz.AssetTemplatesValue` | {n1} + skills/stack-specs/SKILL.md | 同 zh | 模板字面量搬运 |
| `AddWiz.NamePlaceholder` | 如 demo-app | e.g. demo-app | 模板字面量 + en 补译 |
| `AddWiz.ParentPlaceholder` | D:\Project | D:\Project | 模板字面量搬运 |
| `AddWiz.ImportTitle` | 导入文件 | Import file | 脚本字面量 + en 补译 |
| `PageAdd.HeadDesc` | 把已有的引擎项目仓接入工作台，或从一个想法直接孵化新仓。 | Connect an existing engine project repo to the workbench, or incubate a new repo straight from an idea. | 模板硬编码 + en 补译 |
| `PageAdd.ModeBandLabel` | 添加方式 | How to add | aria-label 硬编码 + en 补译 |

没有搬的 Vue 键共 2 个：`gui.stackDetail.usedByCount`（没有任何代码引用）、`gui.wiz.pickParentTitle`（Tauri 选择器的标题，原生选择器没有标题参数）。另外，页签文字没有 `gui.app.navStacks` 这个键可取，见 §0.3 #1。其余相关前缀下的键都已在表里，或是 P1 既有键（`PageAdd.ModeManualTitle`、`PageAdd.ModeManualDesc`、`Wizard.Prev`、`Wizard.Next`）。

### 2.11 与 Vue 的文案差异登记

| # | 差异 | 原因 |
|---|------|------|
| 1 | `AddWiz.SkeletonValue` 的 en 值占位符由 `{{name}}` 改为 `{n1}` | Vue 的 en 值代不进去（`en.mjs:299`），原生不照搬这个缺陷 |
| 2 | `StackDetail.NotRegistered` 取字典键，不取模板硬编码 | 两处文字相同（`zh-CN.mjs:81` 与 `StackDetailView.vue:164` 逐字一致） |
| 3 | `AddWiz.Step2Body` 显示时把「换行 + 缩进」折叠成一个空格 | 与 Vue 在 HTML 里的显示效果一致；串表值本身逐字保留 |
| 4 | 兜底人话是 Vue 没有的：读侧用 P2 的 `Common.RequestFailed`，创建用 `Wizard.CreateFailed` | Vue 对非服务端错误直接显示异常原文；原生沿 D-WN-15.9「界面只给人话键、原文进日志」。创建这一句还多说了一步「先到目标位置确认是否已经创建」——创建是有落盘副作用的写操作，请求超时不等于没建成 |

**本期新增串表键合计 121**：Shell 1、PageStacks 14、StackDetail 19、Wizard 6、StackWiz 30、AddWiz 47、PageAdd 4。其中 110 个的值来自 Vue 字典，11 个是 §2.10 的原生新增；另有 3 个本期要用的键由前期交付、不重加（`Common.Saved`、`Common.Edit` 归 P3，`Common.RequestFailed` 归 P2）。§9.6 有逐字比对脚本的结果。

---

## 3. 消费的接口

统一口径（`engine/gui/server.js:117-123` `sendJson`）：成功 `{ok:true,…}`，失败 `{ok:false,error}`，`error` 是服务端按 `settings.lang` 给的短句。请求体上限 1MB（`:130`）。`EngineApi.SendAsync` 已把非 2xx 或 `ok:false` 统一转成带状态码的 `EngineApiException`（`Infrastructure/EngineApi.cs:144-163`）。

### 3.1 端点总表（状态码为本轮隔离实例实测，§9.3）

| # | 端点（`server.js` 行） | 用途 | 成功 | 失败 |
|---|------------------------|------|------|------|
| S1 | `GET /api/stacks`（`:416-425`） | 栈清单 + 引擎信息 | 200 | 引擎不可用 503 |
| S2 | `GET /api/stacks/{name}`（`:427-460`；路由正则 `[a-z0-9-]+`） | 栈详情 | 200 | 目录不存在 404「技术栈不存在：{name}」；名字不合正则 404「无此路由：…」（`:713`）；引擎不可用 503 |
| S3 | `GET /api/engine/catalog`（`:484-498`） | 孵化向导选栈 | 200（清单读不出来时 `stacks` 是空数组，`:489-496`） | 引擎不可用 503 |
| S4 | `POST /api/stacks`（`:463-479`） | 新建技术栈（只落骨架 + check，不激活） | 200 | `E-STK-*` 400；引擎不可用 503；请求体不是 JSON 400 |
| S5 | `POST /api/projects/wizard`（`:501-555`） | 孵化：校验→骨架→git→激活→注册→记史 | 200 | `E-WIZ-*` 400（`:504-519`、`:533`、`:544`）；引擎不可用 503 |
| S6 | `POST /api/projects`（`:265-276`） | 把引擎目录注册进工作台（栈文件查看的前置） | 200 | 400（缺 `root`、不是引擎仓）；引擎不可用 503 |
| S7 | `GET /api/projects/{id}/doc?path=&raw=1`（`:322`） | 读栈文件（经引擎目录注册项） | 200 `{ok,result}` | **500**「仅支持 .md 文档」（非 `.md`）；**500** `ENOENT: no such file…`（文件不存在）；项目未注册 404；引擎不可用 503 |
| S8 | `PUT /api/projects/{id}/doc`（`:581`） | 保存栈文件 | 200 `{ok,result:{path,bytes}}` | 白名单外 400 `E-DOC-1`；缺 `path` / `content` 400 `E-DOC-3`；体积超限 400 `E-DOC-2` |

S7、S8 是 P3 文档面已经在用的端点，P5 不新增调用代码，经 `FileViewPane` 注入（§4.2）。

### 3.2 `GET /api/stacks`（S1）

服务端在 `stackSummaries`（`server.js:207-251`）里读引擎根 `profiles/*/profile.yaml`，只收 `profile.type === "techstack"` 的条目（`:236-237`），按名字排序（`:250`）；`usedBy` 是各已注册项目激活态的并集（`:209-220`）；资产计数是 `profiles/<name>/{rules,skills,agents}` 下**直接子项**的个数，文件与目录都算 1（`:221-233`）。`engine.projectId` 是「根路径等于当前生效引擎根」的那个注册项的 id，没有就 `null`（`:254-259`）。

实测（随发闭包、全新用户、引擎目录未注册）：

```json
{
  "ok": true,
  "engine": { "version": "1.0.4", "root": "<发布目录>\\engine-root", "projectId": null },
  "stacks": [
    {
      "name": "go-vue3",
      "title": "Go + Vue3 全栈（Go 1.22 / gin / log-slog / Vue 3.4 / TypeScript 5 / Vite 5 / Naive UI / Pinia）",
      "layers": ["backend", "frontend"],
      "requiresEnv": ["BACKEND_ROOT", "FRONTEND_ROOT"],
      "assets": { "rules": 2, "skills": 1, "agents": 2 },
      "usedBy": [], "parseOk": true, "parseError": null
    }
  ]
}
```

四个随发栈的实测值（写冒烟期望值时对照用，但期望值应当运行时从服务端取，不写死）：

| name | layers | requiresEnv | assets（rules/skills/agents） |
|------|--------|-------------|-------------------------------|
| `go-vue3` | backend, frontend | BACKEND_ROOT, FRONTEND_ROOT | 2 / 1 / 2 |
| `node-nestjs-mongo` | backend | BACKEND_ROOT | 1 / 1 / 2 |
| `react-vite-web` | frontend | （空） | 1 / 1 / 0 |
| `vue3-engine` | frontend | FRONTEND_ROOT | 2 / 1 / 1 |

`usedBy` 有内容时的元素：`{ "id": "20069c9a0d94", "note": "", "root": "C:\\…\\work\\projects\\p5-go" }`。

**一个要知道的事实**：`parseOk: false` 在当前服务端**产生不出来**——清单函数在 `:236-237` 把清单解析失败的目录直接跳过了（`manifest` 为 `null` → `p` 为空 → `continue`）。本轮实测：往 `profiles/` 放一个 YAML 坏掉的目录，清单条数不变。所以 Vue 的「manifest 解析失败」卡内行（`StacksView.vue:55`）与详情页的错误行（`StackDetailView.vue:141`）目前都是走不到的分支。原生照契约保留字段与这一行界面，但冒烟无法用真实数据覆盖，如实记为「不可达，无断言」（§7 R-P5-11）。

### 3.3 `GET /api/stacks/{name}`（S2）

实测（`go-vue3`，引擎目录未注册时）：

```json
{
  "ok": true,
  "stack": {
    "name": "go-vue3",
    "manifest": {
      "apiVersion": 1,
      "profile": { "name": "go-vue3", "type": "techstack", "title": "…", "depends": [] },
      "stack": { "layers": ["backend", "frontend"], "requires_env": ["BACKEND_ROOT", "FRONTEND_ROOT"], "build": {…}, "codegen": {…}, "validation": {…} },
      "assets": { "agents": ["agents/backend-orchestrator.md", "agents/frontend-orchestrator.md"], "skills": ["skills/stack-specs"], "rules": ["rules/backend-rules.md", "rules/frontend-rules.md"] }
    },
    "files": [
      "profiles/go-vue3/agents/backend-orchestrator.md",
      "profiles/go-vue3/agents/frontend-orchestrator.md",
      "profiles/go-vue3/profile.yaml",
      "profiles/go-vue3/rules/backend-rules.md",
      "profiles/go-vue3/rules/frontend-rules.md",
      "profiles/go-vue3/skills/stack-specs/SKILL.md",
      "profiles/go-vue3/skills/stack-specs/backend-01-architecture.md",
      "profiles/go-vue3/skills/stack-specs/backend-02-api-conventions.md",
      "profiles/go-vue3/skills/stack-specs/backend-03-patterns.md",
      "profiles/go-vue3/skills/stack-specs/backend-04-validation-checklist.md",
      "profiles/go-vue3/skills/stack-specs/frontend-01-architecture.md",
      "profiles/go-vue3/skills/stack-specs/frontend-02-code-templates.md",
      "profiles/go-vue3/skills/stack-specs/frontend-03-ui-ux-specs.md"
    ],
    "usedBy": [],
    "engineProjectId": null
  }
}
```

- `files`：栈目录下递归收集的 `.md` / `.yaml` / `.json`（`server.js:437-446`，扩展名过滤在 `:443`），已排序（`:455`），路径是相对引擎根的 `/` 分隔形式。
- `manifest`：解析后的 `profile.yaml` 对象；目录存在但清单解析不了时是 `null`（本轮实测：坏 YAML 目录返回 `"manifest": null`，`files` 只有 `profile.yaml`）。**它是弱契约**（不同栈键不同）。
- `usedBy`：取清单里的同一条（`:434-435,456`）；栈不在清单里（比如清单坏了）就是 `[]`。
- `engineProjectId`：与 S1 的 `engine.projectId` 同义（`:457`）。
- **本机真实形态**：`profiles/` 下有被 git 忽略的 `.mimosa/` 钩子状态目录（`.gitignore:6`），而发布闭包按 `profiles\**\*` 整目录拷（`EngineGuiWinUI.csproj:81`），遍历又不排除点目录——所以本机发布产物里 `vue3-engine` 的 `files` 第一项是 `profiles/vue3-engine/.mimosa/hook-state/sess_….json`（本轮实测）。处置见 §7 R-P5-6。

### 3.4 `GET /api/engine/catalog`（S3）

```json
{ "ok": true, "engine": { "version": "1.0.4", "root": "<…>\\engine-root" },
  "stacks": [ { "name": "go-vue3", "title": "…", "origin": "engine" } ], "templates": [] }
```

只收解析成功且 `type === "techstack"` 的（`server.js:493-494`）；`templates` 恒为空（注释 `:483`）。引擎根下没有 `profiles/` 时 `stacks` 是空数组、仍是 200（实测）。

### 3.5 `POST /api/stacks`（S4）

请求体 `{ name, title, layers, requiresEnv }`，`normalizeRequest`（`lib/stack-scaffold.js:19-38`）归一：`name` 过 `^[a-z][a-z0-9-]{1,31}$`；`layers` 只认 `backend` / `frontend`，空数组落 `["backend"]`，去重；`requiresEnv` 每项过 `^[A-Z][A-Z0-9_]*$`，去重；`title` 去首尾空白，空则落栈名（`:36`）。落盘只有 `profile.yaml`、每个分层一份 `rules/<层>-rules.md`、`skills/stack-specs/SKILL.md`（`:129-131`），建在**引擎根**的 `profiles/<name>/`（`lib/stack-scaffold.js:115`；引擎根取自 `server.js:468`），目录已存在报 `E-STK-1`（`lib/stack-scaffold.js:116-117`）。**不激活、不碰任何项目仓**（`server.js:462` 注释、`lib/stack-scaffold.js:112`）。

实测（带环境变量）：

```json
{
  "ok": true,
  "stack": {
    "name": "p5-probe-stack",
    "dir": "<…>\\engine-root\\profiles\\p5-probe-stack",
    "files": ["profile.yaml", "rules/backend-rules.md", "rules/frontend-rules.md", "skills/stack-specs/SKILL.md"],
    "check": { "verdict": "WARN", "summary": { "pass": 10, "warn": 1, "fail": 0 } }
  },
  "check": { "tool": "engine-cli", "command": "check", "version": "1.0.4", "root": "<…>\\engine-root", "ts": "…",
             "verdict": "WARN", "summary": { "pass": 10, "warn": 1, "fail": 0 },
             "profile": { "name": "p5-probe-stack", "type": "techstack", "chain": [] },
             "gate": "允许激活（/profile use）", "checks": [ { "id": "C-01", "title": "…", "status": "pass", "detail": "字段齐全" }, … ] }
}
```

- `check` 是 `core.checkProfile` 的完整报告（`engine/cli/lib/core.js:905-916`），形态随命令变化——**弱契约**，只读 `verdict` 与 `summary.warn`。
- 实测：不带环境变量 → `PASS {11,0,0}`；带 `BACKEND_ROOT` → `WARN {10,1,0}`，`stack.check` 的告警项是 C-08「缺失（E-07）：… 需要 BACKEND_ROOT…」。路线总纲的验收口径「新建栈真机 check PASS」对不带环境变量的栈成立；带环境变量得到 WARN 是服务端预期行为（`server.js:470` 注释）。

错误短句（均为 400，实测）：

| 情形 | `error` |
|------|---------|
| 栈已存在 | `E-STK-1 已存在：<绝对目录>` —— **这句没有走 i18n**，是 `lib/stack-scaffold.js:117` 的硬编码中文 |
| 栈名非法 | `E-STK-2 栈名非法：Bad_Name（需 ^[a-z][a-z0-9-]{1,31}$）` |
| 分层非法 | `E-STK-3 layers 含未知分层：fullstack（可用：backend, frontend）` |
| 环境变量非法 | `E-STK-3 requiresEnv 含非法项：back-end（需大写字母+下划线）` |
| 请求体不是 JSON | `请求体不是合法 JSON` |

### 3.6 `POST /api/projects/wizard`（S5）

请求体 `{ name, title, parentDir, idea, note, stacks }`（Vue 原样，`WizardSteps.vue:108-115`）。服务端序列（`server.js:501-555`）：校验项目名（`:504-507`）→ 定父目录（`:508-510`）→ 父目录必须已存在且是目录（`:511-515`）→ 目标 `<父目录>/<name>` 不存在或为空（`:516-519`）→ 栈白名单（`:520-535`）→ 落骨架（`:536`）→ `git init`（`:537`；git 不可用不阻塞，`lib/scaffold.js:152-158`）→ 选了栈就激活，业务恒为新仓自身（`server.js:538-546`）→ 注册（`server.js:547`）→ 记史（`server.js:548`）→ 流水线条（`server.js:549-550`）。

**父目录的缺省值是硬编码的平台默认，Windows 上是 `D:\Project`**（`lib/engine.js:75-79`；`server.js:508-510` 在 `parentDir` 为空时用它）。本轮隔离实例实测：`parentDir` 给空串 → 项目落到了当时设置里的 `defaultParentDir`；`settings.defaultParentDir` 未设时 `defaultParentDirEffective` 就是 `D:\Project`。隔离 HOME **隔离不了它**（§7 R-P5-1）。

响应：`{ ok, project, report, pipeline, git, scaffold }`。

| 字段 | 实测形态 | 客户端用到的 |
|------|----------|--------------|
| `project` | `{ "id": "4b897f727b4a", "root": "<…>\\p5-react", "note": "", "addedAt": "…" }` | `id`（跳详情）、`root`（消息）、`note` |
| `report` | 零栈时 `null`；选了栈是激活报告对象 | `status`（`activated` / `refused`） |
| `pipeline` | `{ "current": "design", "nextCommand": "/design", "stages": […], "reason": null }` | 不用（详情页自己取） |
| `git` | `{ "initialized": true }` 或 `{ "initialized": false, "reason": "…" }` | 不用 |
| `scaffold` | 相对路径字符串数组 | 不用 |

`report` 的三种实测形态：

- **激活成功**（`react-vite-web`）：`status: "activated"`，`combo: { business: "p5-react", stacks: ["react-vite-web"] }`，`chain`，`mode: "copy"`，`mounts`（字符串数组），`overrides: []`，`warns: []`。
- **激活成功但有告警**（`vue3-engine` / `go-vue3` / `node-nestjs-mongo`）：`status: "activated"`，`warns: [{ "code": "E-07", "msg": "环境变量 FRONTEND_ROOT 未配置（vue3-engine 需要）— settings.json env 节添加 \"FRONTEND_ROOT\": \"<路径>\"" }]`。四个随发栈孵化全部 `activated`，没有被拒的（实测）。
- **激活被门禁拒绝**（用「资产文件被删掉的栈」构造）：`status: "refused"`，`verdict: "FAIL"`，`summary: { "pass": 10, "warn": 0, "fail": 1 }`，`reason: "check(p5-refused) 存在 FAIL，禁止激活（engine-cli check p5-refused 查看明细）"`，`checkSummary`，`checks[]`。此时**仓已建、git 已 init、项目已注册，只是没激活**（`project` 有 id，`activation` 为空——实测）。注意 `reason` 里写的是业务名，而失败项（C-07）实际落在栈上——服务端现状（`engine/cli/lib/core.js:1035-1047`），如实显示。

`report` 整体是弱契约。

错误短句（均为 400，实测）：

| 情形 | `error` | 落盘副作用 |
|------|---------|------------|
| 项目名非法 | `E-WIZ-2 项目名非法：Bad Name（需 ^[a-z][a-z0-9-]{1,31}$）` | 无 |
| 父目录不存在或非目录 | `E-WIZ-3 父目录不存在或非目录：<绝对路径>` | 无 |
| 目标已存在且非空 | `E-WIZ-1 目标目录已存在且非空：<绝对路径>` | 无 |
| 栈不在目录里 | `E-WIZ-4 栈校验失败：未知技术栈 no-such-stack（可用：go-vue3, …）` | 无 |
| 激活抛错 | `E-WIZ-4 激活失败：stacks 无效：react-vite-web 与 business 同名（E-CMB-2）` | **有**：仓已建、git 已 init，但没注册 |

最后一行是可达的坑：项目名与所选栈同名（比如项目叫 `react-vite-web` 又勾了它）就会落到这里。界面显示这句、用户改名或换目录可以重试；残留的半成目录原生没有办法清理（没有端点），与 Vue 一致（§7 R-P5-9）。

### 3.7 `POST /api/projects`（S6，P1 已封装）

请求体 `{ root, note }`。`validateRoot` 要求目录里有 `.claude/` 或 `profiles/`（`engine/cli/lib/core.js:37-39`）。**同路径重复注册是幂等的**：返回已有条目；`note` 非空才会覆盖备注（`lib/registry.js:38-51`；实测空备注不覆盖）。栈详情的「立即注册」用它把 `engine.root` 注册进来，备注 `StackDetail.EngineNote`（`StackDetailView.vue:82-89`）。

### 3.8 栈文件的读与写（S7、S8）

读取端点**只收 `.md`**（`lib/docs.js:108`），在白名单检查之前就拦了。所以栈资产里的 `.yaml` / `.json` 点开只会得到「仅支持 .md 文档」——Vue 现状如此，原生相同（§7 R-P5-8）。`.md` 文件在 `profiles/` 下，`editable: true`（白名单 `lib/docs.js:93-95`）。

- `GET …/doc?path=profiles/go-vue3/rules/backend-rules.md` → `{ ok: true, result: { path, title: "backend-rules", html: "…", editable: true } }`
- 同一路径加 `&raw=1` → `{ ok: true, result: { path, title, raw: "<Markdown 原文>", editable: true } }`——原生只用这一种（`MarkdownView` 吃原文，D-WN-16）。
- `PUT …/doc`，请求体 `{ path, content }` → `{ ok: true, result: { path, bytes: 55 } }`（实测）。

### 3.9 后端客户端建模（`Infrastructure/EngineApi.Stacks.cs`，D-P5-10）

承 D-WN-18：强契约用类型化 record，弱契约用 `JsonElement`。P1 的教训是「把计数对象建成 `string`，有项目即整页空白」（`02-impl-pages.md:141`），所以下面每个 DTO 的字段类型都对准 §3.2–3.6 的实测形态。

| 类型 | 字段（camelCase 载荷 → PascalCase） | 强 / 弱 |
|------|-----------------------------------|---------|
| `StackAssetCounts` | `Rules` `Skills` `Agents`（int，缺省 0） | 强 |
| `StackUsedBy` | `Id`、`Root`（string）、`Note`（string，可为空串） | 强 |
| `StackSummary` | `Name`、`Title`（string，解析失败时为空串）、`Layers`、`RequiresEnv`（string[]）、`Assets`、`UsedBy`（List）、`ParseOk`（bool）、`ParseError`（string?，正常时 `null`） | 强 |
| `StacksEngine` | `Version`（string?）、`Root`（string?）、`ProjectId`（string?，**未注册时 `null`**） | 强 |
| `StacksList` | `Engine`、`Stacks` | 强 |
| `StackDetail` | `Name`、`Manifest`（**`JsonElement?`**：对象，或 `null`）、`Files`（List\<string\>）、`UsedBy`、`EngineProjectId`（string?） | `Manifest` 弱，其余强 |
| `CatalogStack` | `Name`、`Title`、`Origin` | 强 |
| `EngineCatalog` | `Version`、`Root`（取自顶层 `engine`）、`Stacks`（取自顶层 `stacks`）；顶层 `templates` 不建模 | 强 |
| `WizardResult` | `Project`（既有 `ProjectEntry`，`addedAt` 被忽略）、`Report`（**`JsonElement?`**：`null` 或激活报告） | `Report` 弱，其余强 |
| `CreateStackResult` | `Name`、`Dir`、`Files`（List\<string\>）、`Check`（**`JsonElement`**：响应里 `stack.check` 的 `{verdict, summary{pass,warn,fail}}`）。响应顶层另有一份完整报告 `check`，界面不用，不建模 | `Check` 弱，其余强 |

方法（命名沿 P1 风格 `XxxAsync(…, CancellationToken ct = default)`；内部走既有私有 `SendAsync`（`Infrastructure/EngineApi.cs:144-163`）与静态 `Deserialize` / `Required`（`:171-191`），写法照 `AddProjectAsync`（`:105-110`））：

| 方法 | 端点 | 组装 |
|------|------|------|
| `GetStacksAsync()` | S1 | 响应顶层两个字段各取一次：`Required<StacksEngine>(root, "engine")`、`Required<List<StackSummary>>(root, "stacks")`，组装成 `StacksList` |
| `GetStackAsync(name)` | S2 | `Required<StackDetail>(root, "stack")`。`name` 进 URL 前不必转义（路由只认 `[a-z0-9-]`）；404 直接抛 `EngineApiException(404)` |
| `GetEngineCatalogAsync()` | S3 | 顶层 `engine` 与 `stacks` 两个字段，组装成 `EngineCatalog` |
| `CreateStackAsync(name, title, layers, requiresEnv)` | S4 | 请求体四个字段原样；`Required<CreateStackResult>(root, "stack")` |
| `RunWizardAsync(name, title, parentDir, idea, note, stacks)` | S5 | 请求体六个字段；发送前**全部裁剪首尾空白**（`WizardSteps.vue:109-113`）。`Project` = `Required<ProjectEntry>(root, "project")`；`Report` 照 `ActivateAsync` 的写法取（`Infrastructure/EngineApi.cs:139`：有且是对象才 `Clone()`，否则 `null`） |

读 `Report` 与 `Check` 里的值用 `TryGetProperty` + `ValueKind` 判断，照 `ActivateAsync` 之后的用法（`ProjectListViewModel.cs:311-317`）：

- 激活状态：`report` 为 `null` → 零栈；否则取字符串属性 `status`。
- 新建栈的 check：取字符串 `verdict`、数字 `summary.warn`；取不到时 `verdict` 落空串、`warn` 落 0，不抛。

### D-P5-11 错误呈现

- `EngineApiException.Message` 是服务端短句，**原样显示、不翻译、不截断**（D-WN-15.10）。
- **503 = 引擎不可用**（`getCore`，`server.js:104-110`）：本期五个端点在引擎不可用时全部返回 503、同一句 `error`（实测，例：`缺少 engine/cli/package.json：<绝对路径>（E-ROOT-3）`）。界面显示短句并给去设置的入口（§4.9）。`GET /api/settings` 此时仍是 200（外层 `ok: true`），但 `settings.ok` 为 `false`、`settings.error` 是同一句（实测，§9.3）。
- **栈详情 404 = 技术栈不存在**（`server.js:433`；名字不合正则的路由 404 也归这一类，§3.1）。
- 读栈文件的 500（「仅支持 .md 文档」「ENOENT…」）是普通错误，显示在内容区，不进引擎不可用态（D-WN-18.4：其余状态码不分流）。
- 非服务端错误（载荷解析、网络）：原始异常写 `ServerHost.Log`（带类型与栈首帧），界面显示兜底人话——读侧 `Common.RequestFailed`（P2 的键，§2.4 末段）、创建 `Wizard.CreateFailed`（§2.6）。

### 3.10 错误短句在哪里显示

| 场景 | 服务端短句（zh，`engine/cli/lib/lang/zh-CN.js` 行） | 显示位置 |
|------|---------------------------------------------------|----------|
| 技术栈页加载失败 | 引擎类 `srv.root.*`（`:278-283`）或任意 | `StacksStateText` + 其下「到设置页检查引擎位置」链接 |
| 栈详情不存在 | `技术栈不存在：<name>`（`srv.stacks.notFound`，`:312`）或 `无此路由：GET …`（`srv.http.noRoute`，`:318`） | 不显示短句，显示 `StackDetail.Missing`（Vue 现状，`StackDetailView.vue:31-34`） |
| 新建栈失败 | `E-STK-1/2/3 …`（`:351-354`；`E-STK-1` 是未本地化的硬编码） | 对话框内 `StackWizErrBar` |
| 孵化失败 | `E-WIZ-1/2/3/4 …`（`srv.wizard.*`，`:313-317`） | 向导页脚上方 `AddWizErrBar`，停在当前步 |
| 引擎目录注册失败 | `--root 不是引擎仓（既无 .claude/ 也无 profiles/）：<路径>`（`cli.root.notEngineRepo`）等 | 栈详情消息条，前缀 `StackDetail.RegisterFailed` |
| 栈文件读失败 | `仅支持 .md 文档`（`srv.docs.mdOnly`，`:332`）；`ENOENT: no such file…`（Node 原文） | 文件面内容区 |
| 栈文件保存失败 | `白名单外路径（…）（E-DOC-1）`（`:330`）；`需要 path（相对路径）与 content（字符串）`（`srv.docs.pathContentRequired`） | 文件面编辑态的错误条（P3 的面） |
| 选栈目录读不到 | 引擎类 | 第 2 步 `AddWizCatalogEmptyText`，前缀 `AddWiz.CatalogFailed` |

---

## 4. 原生实现选型

通用约束（D-WN-17，全部是硬约束）：页面根 `ScrollViewer` 关横向滚动（`engine/gui-winui/README.md:69`）；窄表单用列定义或既有限宽写法限宽；卡片网格用 `AdaptiveGridLayout`、换行用 `WrapLayout`；`ContentDialog` 需要自定按钮次序时自绘页脚；已关闭的 `InfoBar` 用 `PageBase` 三件套；`{ThemeResource}` 键必须在 WinAppSDK 1.8 实存——**本期只引用 `App.xaml` 里已经在用的键，不新增**；系统控件 + 默认模板，不引第三方界面库；颜色零硬编码；路径、命令等宽文本用既有 `MonoCaptionStyle`（`App.xaml:73-76`），不另起第二套。

### 4.1 / D-P5-2 技术栈列表页（`StacksPage`）

**逐区映射**（Vue `StacksView.vue:34-61` → 原生）：

| Vue 区 | 原生 | 说明 |
|--------|------|------|
| `.stacks-head`（`:36-39`；h2 左、主按钮右） | 头行 `Border`（下边线，照列表页汇总带 `Views/ProjectListPage.xaml:93-121`）：左 `StacksTitle`（`TitleTextBlockStyle`，P1 对页题 h2 的既例 `Views/AddProjectPage.xaml:20`）+ 同行 `StacksEngineVersion`（`CaptionTextBlockStyle` + `TextFillColorSecondaryBrush`，对应 Vue 的 13px 弱化 `span`，`StacksView.vue:37`）；右 `StacksNewBtn`（`AccentButtonStyle`） | 引擎版本拿不到时该文本为空（Vue `engine ? … : ''`） |
| 加载 / 失败 / 空三个分支（`:41-43`） | 状态区（§4.9） | |
| `.stack-grid`（`styles.css:591` `minmax(420px,1fr)` gap 14） | `ItemsRepeater`（`StacksGrid`）+ `AdaptiveGridLayout MinItemWidth="420"`（间距取缺省 14，`Views/AdaptiveGridLayout.cs:15-17`） | 与项目列表同节奏 |
| `.card.clickable`（`:45`；`:title` 为「进入技术栈详情」） | 整卡一个 `Button`，`Style=ProjectCardButtonStyle`，`AutomationId=StacksCard`，`AutomationProperties.Name`=栈名，提示 `PageStacks.OpenDetail`（`App.xaml:169-239`；既例 `Views/ProjectListPage.xaml:162-167`） | 键盘可达 |
| `.card-title`：栈名加粗 + 弱化的 title（`:46`） | 横向 `StackPanel`：`StacksCardTitle`（`BodyStrongTextBlockStyle`，省略号）+ `StacksCardSub`（`CaptionTextBlockStyle` + 次级画刷，省略号） | |
| `.chips`：各分层、`env N`、资产计数（`:47-51`） | `ItemsRepeater` + `WrapLayout` + `ChipTemplate`，数据是 `IReadOnlyList<ChipVm>` | 三类芯片都用 `ChipBorderStyle` + `ChipPlainStyle`；资产计数带提示 `PageStacks.AssetCountTip`。`ChipVm` 直接复用（`ViewModels/ProjectListViewModel.cs:17-37`） |
| `.card-sub`：使用方（`:52-56`） | `ItemsRepeater` + `WrapLayout`：有使用方 → 首项文本 `PageStacks.UsedBy`（`MonoCaptionStyle`），其后每项一个 `HyperlinkButton`（`FontSize=12`，`AutomationId=StacksUsedByLink`，名称 = 备注或路径，提示 = 路径）；没有 → 一项文本 `PageStacks.NoUsedBy`（`MonoCaptionStyle`） | Vue 这一行是不换行加省略号；原生换行（P1 芯片行同款做法），不截断 |
| 解析失败行（`:55`） | `StacksCardParseError`（`CaptionTextBlockStyle` + `SystemFillColorCriticalBrush`，自动换行） | 当前不可达（§3.2） |
| `StackWizardModal`（`:60`） | §4.3 的对话框 | |

- **点击**：整卡点击 → `Services.Window.NavigateToStack(new StackNavState(栈名))`。卡内链接的点击不冒泡到整卡——照 `ProjectListPage.OnCardClick` 用 `ReferenceEquals(e.OriginalSource, sender)` 区分（`Views/ProjectListPage.xaml.cs:54-59`）。使用方链接 → `NavigateToProject(...)`（P2 的带参入口）。
- **取数**：`Loaded` 一次 `GetStacksAsync()`。页面无缓存，每次进入都是新实例（D-WN-15.1），从详情返回自然是最新的。
- **VM**：`StacksViewModel`（`Stacks` 集合、`EngineVersionText`、态位）与行级 `StackCardVm`（`Name`、`Title`、`Chips`、`UsedByItems`、`ParseErrorText`）。芯片文本在 VM 构造时用 `S()` 生成（P1 既例 `ProjectListViewModel.cs:111-142`）。

### 4.2 栈详情页（`StackDetailPage`）—— D-P5-3 组成与三态、D-P5-4 复用 `FileViewPane`

**取数**（对齐 `StackDetailView.vue:24-35`）：进入时**并行**发两个请求——`GetStacksAsync()` 取本栈的清单摘要（标题、分层、环境变量、资产计数）和 `engine.projectId`；`GetStackAsync(name)` 取文件清单。两者互不阻塞：

| 清单请求 | 详情请求 | 页面 |
|----------|----------|------|
| 成功 | 成功 | 正常态 |
| 成功 | 失败（`StatusCode == 404`） | 「技术栈不存在」态 |
| 成功 | 失败（其它） | 不存在态之外：分区里显示失败短句（`StackDetailState` 失败态） |
| 失败（`EngineApiException`） | 成功 | 头部只显示栈名，不显示芯片；分区里显示清单失败短句。**不显示「立即注册」**（Vue 此时会显示一个点了没反应的注册钮，`StackDetailView.vue:83`——原生不照搬） |
| 任一非服务端异常 | — | 记日志（类型、消息、栈首帧），显示 `Common.RequestFailed`（§2.4 末段） |

**逐区映射**（Vue `StackDetailView.vue:122-196`）：

| Vue 区 | 原生 | 说明 |
|--------|------|------|
| 返回链接（`:123-125`） | `StackDetailBackLink`（`HyperlinkButton`，文案 `StackDetail.Back`）→ `NavigateToTag(StacksTag)` | 既例 `Views/AddProjectPage.xaml:13-16` |
| 不存在态（`:127`） | `StackDetailMissingText` + 同行 `StackDetailBackToListLink` → 回列表 | Vue 在句末还有一个句号「。」（模板字面量）；原生显示「提示 + 链接」两段，不另加句号 |
| 标题行（`:130-135`） | `Grid[*｜Auto]`：左 `StackDetailTitle`（栈名，`TitleTextBlockStyle`）+ `StackDetailSub`（清单里的 `title`，非空才显示；`CaptionTextBlockStyle` + 次级画刷）；右 `StackDetailCopyPathBtn`（`QuietButtonStyle`，`FontSize=12`，文案与提示都是 `StackDetail.CopyPath`） | 复制钮只在拿到 `engine.root` 且非空时显示 |
| 芯片（`:136-140`） | `StackDetailChips`：`ItemsRepeater` + `WrapLayout` + `ChipTemplate`，内容与栈卡相同 | 清单里没有本栈时不显示 |
| 解析失败行（`:141`） | `StackDetailParseError`（错误色，自动换行），文案 `PageStacks.ParseFailed` 代入 `parseError` | 当前不可达 |
| 使用方行（`:142-148`） | `ItemsRepeater` + `WrapLayout`：有 → 首项 `StackDetailUsedByText`（`StackDetail.UsedByLine`）+ `StackDetailUsedByLink`（同栈卡链接，进项目详情）；没有 → `StackDetailNoUsedByText` | 详情请求回来之前这一行不显示 |
| 分区（`:151-194`） | `SectionBox`，`Prefix="StackDetailFiles"`，`Title` = `StackDetail.FilesTitle`（标题 Id `StackDetailFilesTitle`，根元素 Id `StackDetailFilesSection`） | P2 的复用件 |
| 加载（`:152`） | 分区内容 = `StatePanel`（`Prefix="StackDetail"`）加载态，文案 `Common.Loading` | 瞬态 |
| 左栏资产树（`:156-162`） | `FileViewPane` 的左栏，条目由宿主算好注入（分组规则 §4.7） | Vue `styles.css:625` 左栏 280px、间距 14 |
| 未注册（`:163-166`） | 左：`StackDetailNotRegisteredText`（`StackDetail.NotRegistered`，`HintTextBlockStyle`）+ `StackDetailRegisterBtn`（文案 `StackDetail.RegisterNow` / 进行中 `StackDetail.Registering` 且禁用）；右：`StackDetailPickFileText`（`StackDetail.PickFile`） | 条件：清单请求成功且 `engine.projectId` 为 `null`。此时不实例化 `FileViewPane` |
| 右栏文件面（`:168-191`） | 整个分区内容就是 `FileViewPane`（左树 + 右内容 + 工具条），`IdPrefix="StackDetailFile"` | 已注册时 |
| 未选文件的引导（`:183-189`） | `StackDetailFileGuide`（`CardBorderStyle`，内距 28,24）：`StackDetailGuideTitle`（`BodyStrongTextBlockStyle`）、`StackDetailGuideSub`（`HintTextBlockStyle`）、按钮行 `ItemsRepeater`+`WrapLayout`，每项 `StackDetailGuideBtn`（`QuietButtonStyle`，名称 = 文件名） | 规则 §4.7 的「直达入口」。它作为宿主给的 `Content` 放进面板的正文区 |

**`FileViewPane` 的接法**（公开面照 P3 设计 D-P3-6：取树、读原文、保存三个动作由宿主注入，面板只管界面与放弃确认的对话框，自己不调接口、不发消息）：

| 成员 | P5 传什么、怎么接 |
|------|-------------------|
| `IdPrefix` | `"StackDetailFile"` |
| `TreeWidth`、`MaxHeight` | 280 与 420（P3 设计 D-P3-6 第 9 点给 P5 的值；对应 Vue `styles.css:625`、`:629`） |
| `TreeItems` | 平铺的节点列表，只有两种节点：组标题与文件项（栈资产没有「节」这一层，不传节标题）。由 `detail.files` 按 §4.7 的分组规则算出：组顺序 = 排序后的 `files` 里首次出现的顺序，组内保持 `files` 的顺序；文件项的显示名 = 文件名（最后一段）、完整路径 = `files` 里的整条相对路径 |
| 树四态 | 详情请求回来之前走加载态；`files` 为空走空态，空文案用既有的 `Common.None`；详情请求失败走失败态，文本 = 服务端短句 |
| `ActivePath`、`CanEdit` | 当前文件 = 用户点的文件项或链接目标。`CanEdit` 只在「读原文成功且 `result.editable` 为真」时置真——读失败不置真，于是没有「编辑」钮（这是本文首版向 P3 提的第二条要求，P3 设计 D-P3-6 第 9 点已照办） |
| `Content` | 宿主给的阅读视图，三选一：已注册且未选文件 → 引导面板 `StackDetailFileGuide`；选中并读成功 → `MarkdownView`（`Markdown` = `result.raw`）；读取中 / 读失败 → `StatePanel`（前缀 `StackDetailFileState`，做法同 P3 文档分区的 `DocsState`） |
| `ToolLeading`、`ExtraPanels` | 不填。搜索与引用是宿主放进插槽的东西，栈资产不需要（P3 设计 D-P3-6 第 9 点） |
| `ConfirmDiscard` 与三个对话框文案 | `true`；文案沿用 P3 的 `Docs.DiscardTitle` / `Docs.DiscardMsg` / `Docs.DiscardBtn`（← `gui.docs.discardTitle` / `discardMsg` / `discardBtn`，215–217），不另建键。对话框是 P2 的 `ConfirmDialog` 二选形态 |
| `IsEditing`、`IsSaving`、`EditText`、`EditError`、`EnterEdit(raw)`、`ExitEdit()`、`ShowEditError(text)` | 宿主在「编辑」事件里重新取一次原文，成功后 `EnterEdit(result.raw)`，失败把短句发到页面消息条；保存成功后 `ExitEdit()` 并重读当前文件；保存失败 `ShowEditError(服务端短句)`、留在编辑态 |
| 事件 `FileClick`、`EditClick`、`SaveClick`、`CancelClick` | `FileClick` → 读原文并切 `ActivePath`；`EditClick` → 见上一行；`SaveClick` → `PUT /api/projects/{engineProjectId}/doc`，请求体 `{ path = 当前文件的完整路径, content = EditText }`，成功后栈详情页在自己的消息条发 `Common.Saved`（成功类，4 秒自动收）并重读；`CancelClick` 的确认与退出由面板自己做完再把事件上抛，宿主收到后不再另做确认 |

读与写只用两个端点（原生只取原文，不取服务端的 `html`）：`GET /api/projects/{engineProjectId}/doc?path=<完整路径的 URL 编码>&raw=1` 取 `result.raw` 与 `result.editable`；`PUT /api/projects/{engineProjectId}/doc` 写回。`engineProjectId` 为 `null`（引擎目录未注册）时任何读 / 存都不发（Vue 的守卫 `StackDetailView.vue:50`）。

**元素 Id**（前缀 `StackDetailFile`，把 P3 设计 §7 的 `FileViewPane` 17 个 Id 的前缀 `Docs` 换掉即是；P3 已书面确认「与 P5 设计列的角色名一致，无需回改」）：`StackDetailFileToolbar`（工具条容器）、`StackDetailFileTree`（树容器）、`StackDetailFileTreeList`（列表）、`StackDetailFileTreeState` / `StackDetailFileTreeStateText`（树的状态面板）、`StackDetailFileTreeGroup`（组标题，名称 = 组名）、`StackDetailFileTreeItem`（文件项按钮，名称 = 文件名）、`StackDetailFileContent`（正文容器）、`StackDetailFileMarkdown`（`MarkdownView` 根）、`StackDetailFileState` / `StackDetailFileStateText`（正文的状态面板）、`StackDetailFileEditor`（编辑框）、`StackDetailFileEditBar`（保存错误条）、`StackDetailFileEditBtn` / `StackDetailFileSaveBtn` / `StackDetailFileCancelBtn`（三个按钮）。P5 不传节标题节点，所以 `StackDetailFileTreeSection` 在栈详情页不会出现。树里的文件项靠名称找具体一项（P3 的约定：列表项统一用容器 Id）。

**正文里的链接**（首版漏了这一块；Vue 现状也没有处理）：随发栈的资产文件里有 27 个链接，全部是相对链接、全部指向同目录下的另一个 `.md`——`profiles/go-vue3/skills/stack-specs/SKILL.md:19-22`、`:28-30`、`:34-39`，`profiles/node-nestjs-mongo/skills/node-specs/SKILL.md:14`，`profiles/vue3-engine/skills/frontend-specs/SKILL.md:14-18`、`:22-29`（本轮脚本清点：`profiles/` 下 28 个 `.md`，链接 27 个）。Vue 把服务端 `html` 直接 `v-html` 进去，链接是裸 `<a>`，点了没有任何处理（`StackDetailView.vue:181`）。原生由 `MarkdownView` 把 `href` 经 `LinkRequested` 上抛，栈详情页照 P3 的链接策略（D-P3-5 第 6 点）处理，相对路径用 P3 交付的 `DocLinks.Resolve(fromPath, href)` 解析（`fromPath` = 当前文件的完整相对路径，如 `profiles/go-vue3/skills/stack-specs/SKILL.md`），不自己写第二份：

| `href` 形态 | 处理 |
|-------------|------|
| 页内锚点；`http:` / `https:` / `mailto:` 外链；其它协议 | `MarkdownView` 自己处理或渲染成普通文字（P3 D-P3-5），宿主不用管 |
| 相对路径 | `DocLinks.Resolve` 返回空（越出项目根）→ 错误消息 `Docs.LinkEscapes`（← `gui.docs.linkEscapes`，218）代入该 `href`，手动关。有返回值但不以 `.md` 结尾（指到 `profile.yaml` 或某个 `.json`）→ 警告消息 `Docs.NotMarkdown`（← `gui.docs.notMarkdown`，219）代入解析出的目标路径，4 秒自动收。以 `.md` 结尾 → 当作点了那个文件项：`ActivePath` 切成解析出的路径、读原文、正文滚回顶部；该路径在本栈的树里就高亮，不在（链接指到引擎仓里别的白名单目录，如 `engine/design/…md`）就不高亮，正文照常显示。严重度与代入值都照 P3 设计 §4 的约定，不另定 |
| `#/` 开头的路由形态 | 不处理（同 P3） |

两个消息键都是 P3 的，P5 不重加；这条策略与 P3 文档分区是同一份（P3 的 P3-07 / P3-08 两条断言覆盖的也是它），P5 不加「只能引到本栈目录」之类的第二条规则。随发资产里的 27 个链接都落在「打开」这一支；另两支的界面要靠自造的链接来验（§5.1「带自造链接的栈」、§5.3 的 C14 / C15、§5.5 第 7 项）。**未实证**：`MarkdownView` 里的 `Hyperlink` 在 UIA 树里能不能按名称找到并 `Invoke`——P3 设计 §8.4 已把这一项列为它开工第一件事要探明的未知项，P3 先落地，P5 沿用它的结论与辅助函数（§5.2）；P3 若转了真实输入复验，P5 的 C13–C15 同样降为不覆盖并登记。

**与 Vue 现状的五处出入**（都是 Vue 的缺口，原生不照搬；用户可否决，见 §7）：
1. **读取失败不显示「编辑」**。Vue 不论读没读到都显示「编辑」，点了再报同一句（`StackDetailView.vue:177`）。原生：内容区显示服务端短句，工具条不出现「编辑」（`CanEdit` 不置真）。
2. **取消编辑要确认放弃**。Vue 栈详情的「取消」直接丢弃修改（`:175`），而文档区同一动作有确认（`DocsSection.vue:92-96`）。原生沿用 `FileViewPane` 统一的未保存放弃确认（`ConfirmDiscard=true`）。
3. **注册成功后立刻出现文件树**。Vue 注册成功后不重取清单，`engine.projectId` 仍是旧值，要刷新页面才看得到树（`StackDetailView.vue:82-89`）。原生注册成功后重拉 `GetStacksAsync()`。
4. **清单请求失败时不显示注册钮**（上表）。
5. **正文里的相对链接可以点，并在同一个面板里打开目标文件**。Vue 没有处理（见上「正文里的链接」）。

**其它行为**：

- 复制 profile 路径：路径 = `engine.root` 去掉尾部连续的 `\` 或 `/`，接 `\profiles\` 与栈名（`StackDetailView.vue:94`）。调 `NativeClipboard.TrySetText(path)`（P2 的件）：返回 `true` → 成功消息 `StackDetail.Copied`；返回 `false` → 错误消息 `StackDetail.CopyFailed` 代入原因（剪贴板被占用或窗口不在前台，P2 设计 §4.10 写明它在前台之外会抛异常）。
- 立即注册：`Api.AddProjectAsync(engine.root, S("StackDetail.EngineNote"))` → 成功：消息 `StackDetail.Registered` + 重拉清单；失败：`StackDetail.RegisterFailed` 代入服务端短句。
- 页级消息条 `StackDetailMsgBar` 放在滚动区之外常驻顶部（列表页做法，`Views/ProjectListPage.xaml:33-40`），成功 4 秒自动收、错误手动关（P2 设计 §4.10 的 `ShowMsg` 约定）。进入页面时在 `Loaded` 里取一次 `Services.TakePendingNotice()` 并显示（新建栈成功的消息靠它，§4.3；既例 `Views/SettingsPage.xaml.cs:74-75`）。
- **面板不发消息，反馈全由栈详情页发**（P3 设计 D-P3-6 第 2 点的事件行）：保存成功 → `ShowMsg(StackDetailMsgBar, Success, Common.Saved, autoClose: true)` 并重读当前文件；保存失败 → `ShowEditError(服务端短句)`（面板把它显示在编辑框上方的错误条 `StackDetailFileEditBar`，留在编辑态）；「编辑」时重取原文失败 → 页面消息条显示短句，不进入编辑态；保存遇到非服务端异常（超时、连接断）→ `ShowEditError(S("Docs.SaveFailed"))`（P3 的键，§3.10）。
- 重建回放见 D-P5-1。

### 4.3 / D-P5-5 新建技术栈向导（`StackWizardDialog`）

- **形态**：`ContentDialog`，两步（信息 → 预览确认），对应 `StackWizardModal.vue:56-95`。由 `StacksPage` 在点击 `StacksNewBtn` 后创建并 `await ShowAsync()`；`XamlRoot` 必须显式设置（D-WN-17.8；既例 `MainWindow.xaml.cs:430-433`）。
- **关闭途径**：ESC（`ContentDialog` 默认行为，官方页原文「The dialog's close button is also invoked when the user performs a Cancel action, like pressing the ESC key」，本轮 WebFetch 核对）和标题行右侧自绘的关闭钮 `StackWizCloseBtn`。**不拦 `Closing`**，所以不需要首启向导那个放行标志（`Views/OnboardingDialog.xaml.cs:139-146`）。点对话框外的遮罩**不关闭**——原生 `ContentDialog` 没有轻消失：官方 API 页（windows-app-sdk-1.8）的属性、方法、事件里没有任何一项是「点遮罩关闭」，WinUI 主线仓库的 issue #2122「Proposal: Add light dismiss option to ContentDialogs」从 2020 年开到现在，本轮 `gh issue view` 查到仍是 OPEN（§9.4）。Vue 是点遮罩即关（`StackWizardModal.vue:50`、`ConfirmDialog.vue:31`，都是遮罩上的 `@click.self`），登记为差异。
- **跨文档口径（R-P5-19，已定稿）**：评审时 P2 设计 §4.9 的两种形态与 P3 设计 D-P3-6 第 7 条写的是反面「Esc / 点遮罩 = 取消」，与本对话框相反。本轮收尾复读时三处都已收口（各文档的版本与行号见 §9.1）：总览 D-WN-16 与 D-WN-17.8 写明「全应用的对话框都不做点遮罩关闭」，点名适用于本对话框，D-WN-19.4 把「Esc 关、点遮罩不关」列进 P5 的真实输入清单；P2 设计把 §4.9 改成不关闭，真机清单 #33 改成两种途径，另加 #33a「点遮罩不关闭」；P3 设计不再把遮罩写进依赖。同一个应用里不该一半对话框点遮罩关、一半不关——现在全应用一个口径，就是上一条的做法，本文的断言与验收不用改。
- **为什么要自绘关闭钮**：WinUI 的默认模板里没有 ✕ 字形元素——`microsoft/microsoft-ui-xaml` 仓库 `controls/dev/CommonStyles/ContentDialog_themeresources.xaml`（main 分支，文件最近提交 `8463f45162`，本轮 `gh api` 读取）里 `FontIcon` / `SymbolIcon` / `Path` 零命中；内置的只有三颗文字按钮。不自绘就没有可见的关闭口。
- **内置按钮一律不用**（主左次右，同一模板的列次序 `PrimaryColumn` → `SecondaryColumn` → `CloseColumn`；P1 真机教训 `02-impl-pages.md:196`）。页脚自绘在内容区，照 `Views/OnboardingDialog.xaml:101-120`：左 `StackWizPrevBtn`（第 1 步折叠）、中弹性、右 `StackWizNextBtn`（`AccentButtonStyle`）。
- **标题**：`Title` 设成一个面板——左 `StackWizTitle`（`StackWiz.StackTitle`）、右 `StackWizCloseBtn`（图标 E8BB，名称与提示 `Common.Cancel`）。
- **尺寸**：内容 `MinWidth=440`、`MaxWidth=560`（Vue `min(560px, …)`，`StackWizardModal.vue:51`；P1 对话框 `Views/OnboardingDialog.xaml:14`）。
- **步骤指示**：两枚胶囊文字 `StackWizStep1`（`StackWiz.StepInfo`）、`StackWizStep2`（`StackWiz.StepPreview`）。到达过的步骤（序号 ≤ 当前步）用强调色描边、弱底色、半粗；其余次级描边（Vue `.wizard-steps span.on`，`styles.css:354-356`）。做法照 `Views/OnboardingDialog.xaml:16-29` 与 `Views/OnboardingDialog.xaml.cs:86-91`，描边与底色用 `AccentFillColorDefaultBrush` / `SubtleFillColorSecondaryBrush` / `CardStrokeColorDefaultBrush`。
- **第 1 步字段**（`StackWizardModal.vue:61-77`）：

  | 字段 | 控件 | 文案 | 校验 |
  |------|------|------|------|
  | 栈名 | `TextBox`（`StackWizNameBox`） | 标签 `StackWiz.NameLabel` + 提示 `StackWiz.NameHint`；占位 `StackWiz.NamePlaceholder` | 非空且不合法 → 其下 `StackWizNameErr`（错误色）显示 `StackWiz.NameErr` |
  | 显示名 | `TextBox`（`StackWizTitleBox`） | 标签 `Wizard.DisplayName` + 提示 `StackWiz.DisplayHint`；占位 `Wizard.DisplayPlaceholder` | 无 |
  | 分层 | 两个 `CheckBox`（`StackWizLayerBackendCheck`、`StackWizLayerFrontendCheck`） | 标签 `StackWiz.LayersLabel` + 提示 `StackWiz.LayersHint`；项 `StackWiz.LayerBackend` / `StackWiz.LayerFrontend` | `backend` 初始勾选 |
  | 环境变量 | `TextBox`（`StackWizEnvBox`） | 标签 `StackWiz.EnvLabel` + 提示 `StackWiz.EnvHint`；占位 `StackWiz.EnvPlaceholder` | 列表非空且有非法项 → `StackWizEnvErr` 显示 `StackWiz.EnvErr` |

  校验逐函数平移 `StackWizardModal.vue:19-25`（§4.7）。「下一步」在第 1 步 `Step1Ok` 为假时禁用。

- **第 2 步预览**：`KvPanel`（宿主容器 `StackWizPreview`；表内的键值文本不设 Id，按文本找）五行，逐行对照 `StackWizardModal.vue:80-86`：

  | 键 | 值 |
  |----|----|
  | `Wizard.WillCreate` | `StackWiz.PathPreview` 代入栈名（等宽字体） |
  | `StackWiz.ManifestKey` | `StackWiz.ManifestValue` 代入「分层逗号连接」与（`StackWiz.RequiresEnvLine` 代入环境变量，或 `StackWiz.NoRequiresEnv`） |
  | `StackWiz.AssetTemplates` | `StackWiz.AssetTemplatesValue` 代入「每个分层 `rules/<层>-rules.md` 用 ` + ` 连接」 |
  | `StackWiz.TemplateWording` | `StackWiz.SlotizedNote` |
  | `StackWiz.NotActivated` | `StackWiz.NotActivatedNote` |

- **页脚**：第 1 步只有「下一步 →」；第 2 步左「← 上一步」右「确认创建」（`Wizard.Prev` / `Wizard.Next` / `Wizard.ConfirmCreate`，既有键 + §2.6）。创建进行中：右钮禁用并显示 `Wizard.Creating`，左钮禁用（`StackWizardModal.vue:91-94`）。单行输入框里按回车 = 「下一步」（D-WN-16 向导范式；`Views/OnboardingDialog.xaml.cs:128-133`）。
- **与 Vue 的一处出入**：Vue 在预览步点的仍是「下一步 →」，再点一次、界面没有任何变化才出现「确认创建」——页脚的条件是 `step < 3`（`StackWizardModal.vue:93`），是从三步的孵化向导抄来的，而步骤胶囊只有两枚（`:56-59`）。原生按头注「两步」的本意做（`:2`）：第 2 步的右钮就是「确认创建」。
- **创建**：`CreateStackAsync(name.Trim(), title.Trim(), effLayers, envList)`（`:32-37`）。成功 → `Services.SetPendingNotice(消息)` → `Hide()` → `NavigateToStack(new StackNavState(返回的栈名))`。消息 = `StackWiz.CreatedToast` 代入「栈名、`check.verdict`、`StackWiz.CheckWarnNote`（`warn` > 0）或 `StackWiz.CheckAllGreen`」（`:38-40`）。
- **失败**：`StackWizErrBar`（`InfoBar`，错误，不可由用户关闭，进行下一动作时收起）显示服务端短句，留在当前步可改可重试（`:42`「弹层内联重试」）。做法照 `Views/OnboardingDialog.xaml.cs:151-152,168-171`（`IsClosable=False`，代码里同时切 `Visibility` 与 `IsOpen`）。
- **第 1 步 → 第 2 步 → 返回**：两个面板 `Visibility` 切换（`Views/OnboardingDialog.xaml.cs:83-85` 的做法；首启向导是三个面板）。

### 4.4 / D-P5-6 添加页双模式（改 `AddProjectPage`）

- **决策**：页首两张模式卡——「接入已有项目」「从想法新建」——单选，下方只渲染选中模式的面板（`AddView.vue:2-4` 注释、`:56-76`）。**默认选中「从想法新建」**（`AddView.vue:12`，源码注释写的就是「旗舰动线优先：默认『从想法新建』」；overview R-9 的建议值）。
- **理由**：Vue 是用户已认可的信息架构；overview R-9 建议对齐 Vue。首屏选中态是唯一与 P1 现状的差别（P1 只有单模式卡，`Views/AddProjectPage.xaml:22-28`），回退成本是改一个初始值。
- **逐区映射**：

  | Vue 区（`AddView.vue`） | 原生 | 说明 |
  |------------------------|------|------|
  | 返回链接（`:48-50`） | `AddBackLink`（既有） | 不变 |
  | 页题 + 描述（`:51-54`） | `AddTitle`（既有）+ 新增 `AddHeadDesc`（`PageAdd.HeadDesc`，`HintTextBlockStyle`） | |
  | `.mode-band`（`:57-76`；两等分列，窄于 900 折单列，`styles.css:734-735`） | `AddModeBand`（`Grid` 两列 `Width="*"`、列间距 14；`AdaptiveTrigger MinWindowWidth=900`，低于它第二列宽 0、第二张卡换到第二行）；辅助名称 `PageAdd.ModeBandLabel` | |
  | 模式卡（`:58-66` 手动 / `:67-75` 向导） | 两颗 `Button`：`AddModeManualBtn`、`AddModeWizardBtn`；内容 = 左图标 + 两行文字（标题 `BodyStrongTextBlockStyle`、说明 `HintTextBlockStyle`），左对齐、内距 14,16。辅助名称 = 模式标题。选中 = `ChoiceCardSelectedStyle`，未选 = `ChoiceCardButtonStyle`（P1 设置页主题 / 语言选项卡的既例：`Views/SettingsPage.xaml.cs:208-210` 的 `ChoiceStyle`，样式定义在 `App.xaml:154-165`——选中是强调色描边 + 次级底色 + 半粗） | 图标：手动 E8B7（文件夹，与既有选择钮同一码位 `Views/AddProjectPage.xaml:58`）、向导 F4A5（四角星，§4.8） |
  | 手动表单（`:79-98`） | `AddManualPanel`：P1 现有表单原样（`Views/AddProjectPage.xaml:31-77`），去掉 P1 那张单模式卡 | 控件 Id 与行为不变 |
  | 向导区（`:101-103`） | `AddWizardPanel`，内含 `IncubateWizard` | §4.5 |

- **两个面板常驻、`Visibility` 切换**：切换模式不丢已输入内容和已加载的目录。Vue 是切换即卸载重建、输入全丢（`v-if` / `v-else`，`AddView.vue:79`、`:101`），原生不照搬这个缺口。
- **取数时机**：页面 `Loaded` 时一次性发 `GetSettingsAsync()`（取 `DefaultParentDirEffective` 预填创建位置）与 `GetEngineCatalogAsync()`，与当前选的是哪个模式无关（对应 `WizardSteps.vue:32-41`）。
- **页级消息条**：`AddMsgBar` 放在滚动区之外（页面根由 `ScrollViewer` 改成「两行 `Grid`：消息条 + 原 `ScrollViewer`」，内容列限宽 1000 靠左的写法不动，`Views/AddProjectPage.xaml:10-12`）。孵化向导的上抛消息在这里显示；手动表单原有的 `ErrorBar` 不动。

### 4.5 / D-P5-7 孵化向导（`IncubateWizard`，页内三步）

对应 `WizardSteps.vue:129-204`。不是对话框（Vue 已页内化，`:2-6` 注释）。

- **步骤指示**：三枚胶囊 `AddWizStep1` / `2` / `3`（`AddWiz.StepBasic` / `StepStacks` / `StepPreview`），样式规则同 §4.3。
- **第 1 步**（`:138-174`）：

  | 字段 | 控件 | 文案 | 校验 / 预填 |
  |------|------|------|-----------|
  | 项目名 | `AddWizNameBox` | 标签 `AddWiz.ProjectName` + 提示 `AddWiz.ProjectNameHint`；占位 `AddWiz.NamePlaceholder` | 非空且不合法 → `AddWizNameErr` 显示 `AddWiz.ProjectNameErr` |
  | 显示名 | `AddWizTitleBox` | 标签 `Wizard.DisplayName` + 提示 `AddWiz.DisplayNameHint`；占位 `Wizard.DisplayPlaceholder` | 无 |

  这两项并排两列（`.fld-2col`，`styles.css:358-359`；窄于 860 折单列 → `AdaptiveTrigger MinWindowWidth=860`）。

  | 字段 | 控件 | 文案 | 校验 / 预填 |
  |------|------|------|-----------|
  | 创建位置 | `AddWizParentBox` + 右侧 `AddWizParentPickBtn`（文件夹图标 E8B7；提示 `PageAdd.PickTip`、名称 `PageAdd.PickLabel`，与手动表单同一对键） | 标签 `AddWiz.LocationLabel` + 提示 `AddWiz.LocationHint`；占位 `AddWiz.ParentPlaceholder` | 预填 `settings.defaultParentDirEffective`，取不到留空（`WizardSteps.vue:34`）。选择钮走 `NativePickers.PickFolderAsync`，取消不动（`WizardSteps.vue:43-50`） |
  | 想法描述 | 标签行：`AddWiz.IdeaLabel` + 提示 `AddWiz.IdeaHint`，行右 `AddWizImportBtn`（图标 E896 + 文字 `AddWiz.ImportBtn`，提示 `AddWiz.ImportTip`）；下方多行 `TextBox` `AddWizIdeaBox`（`AcceptsReturn`、自动换行、约三行高，占位 `AddWiz.IdeaPlaceholder`） | | 导入见 D-P5-8 |
  | 注册备注 | `AddWizNoteBox` | 标签 `AddWiz.NoteLabel` + 提示 `AddWiz.NoteHint`；占位 `AddWiz.NotePlaceholder` | 无 |

  「下一步」在第 1 步 `Step1Ok`（项目名合法且创建位置非空，`WizardSteps.vue:28-30`）为假时禁用（`:201`）。三个单行输入框（项目名、显示名、创建位置）里回车 = 下一步；**想法描述框里回车是换行**，不绑。

- **第 2 步**（`:177-184`）：说明段 `AddWizStep2Body`（`AddWiz.Step2Body`，折叠后显示）。目录为空 → `AddWizCatalogEmptyText` 显示 `AddWiz.CatalogEmpty` 代入（目录请求失败时 `：` + `AddWiz.CatalogFailed` 代入短句，否则空串）（`:39`、`:179`）。否则 `AddWizStackList`（`ItemsRepeater` + `StackLayout`），每行一个 `CheckBox`（`AddWizStackCheck`，辅助名称 = 栈名），行文字 = 栈名 + 弱化的 `AddWiz.BundledStack` 代入该栈 `title`（`:180-183`）。可零选。
- **第 3 步预览**（`:187-195`）：`KvPanel`（容器 `AddWizPreview`）五行：

  | 键 | 值 |
  |----|----|
  | `Wizard.WillCreate` | 创建位置去掉尾部连续的 `\` 或 `/`，接 `\` 与项目名（等宽字体） |
  | `AddWiz.Skeleton` | `AddWiz.SkeletonValue` 代入项目名 |
  | `AddWiz.WillActivate` | 选了栈：`AddWiz.ActivateCombo` 代入项目名与「所选栈用 `、` 连接」；没选：`AddWiz.ActivateNone` |
  | `AddWiz.WillRegister` | `AddWiz.RegisterValue` 代入（备注非空时 `AddWiz.NoteSuffix` 代入备注**未裁剪**的原文，否则空串） |
  | `AddWiz.EngineDir` | `AddWiz.EngineDirNote` |

- **页脚**：`AddWizPrevBtn`（第 2、3 步显示）、`AddWizNextBtn`（第 1、2 步「下一步 →」；第 3 步「确认创建」；进行中禁用并显示 `Wizard.Creating`）。末步按钮在 `Step1Ok` 为假时也禁用（`:202`）。
- **创建**（`:103-126`）：`RunWizardAsync(...)`，六个字段全部裁剪首尾空白。成功 → `Services.SetPendingNotice(消息)` → `NavigateToProject(...)`（P2 的带参入口，项目 id 取自返回的 `project.id`）。消息：`report.status == "refused"` → `AddWiz.CreatedRefused`；否则 `AddWiz.Created` 代入（`report` 非空 ? `AddWiz.AndActivated` : `AddWiz.SkeletonOnly`）与 `project.root`（`:117-119`）。
- **失败**：`AddWizErrBar`（同 §4.3 的错误条）显示服务端短句，停在当前步（`:122`「页内内联，可改名 / 换目录重试」）。`E-WIZ-1`（目标已存在）是最常见的一种——用户得改名或换创建位置。

### 4.6 / D-P5-8 想法文件导入三态

「三态」取原始决策的口径（`engine/design/engine-gui-wizard-import/00-decisions.md:38-43`，D-WI-2 的交互表）：

| 想法描述框现状 | 行为 |
|----------------|------|
| 为空 | 直接填入，提示 `AddWiz.Imported` |
| 已有内容 | 三选确认：替换现有内容 / 追加到末尾 / 取消 |
| 校验不过 | 报错，不动原文 |

- **入口**：`AddWizImportBtn` → `NativePickers.PickIdeaFileAsync(window)`。文件选择器过滤 `.md`、`.markdown`、`.txt`（`ideaImport.mjs:6` 的 `IMPORT_ACCEPT`），写法照 `PickFolderAsync`（`Infrastructure/NativePickers.cs:11-18`：`FileOpenPicker` + `InitializeWithWindow`）。用户取消返回 `null`，静默（`WizardSteps.vue:43-50` 的目录选择同语义：没有路径就什么都不做）。
- **读取**：`File.ReadAllText(路径)`（默认带 BOM 识别）。抛异常 → 记日志 + 错误消息 `AddWiz.FileReadFailed`（`WizardSteps.vue:60-64`）。
- **校验**（`IdeaImport.ValidateFile(fileName, byteSize, text)`，逐函数平移 `ideaImport.mjs:17-28`，顺序不能换）：扩展名不匹配 `(?i)\.(md|markdown|txt)$` → `AddWiz.FileTypeUnsupported`；字节数 > 1 048 576 → `AddWiz.FileTooLarge`（`{n1}` = 字节数 ÷ 1024 ÷ 1024，保留一位小数，**四舍五入远离零**——JS 的 `toFixed(1)` 行为，.NET 要显式 `MidpointRounding.AwayFromZero`）；裁剪后为空 → `AddWiz.FileEmpty`。三条都是错误消息（手动关）。「为空」的判定要和 JS 的 `trim()` 一致：.NET 的 `string.Trim()` 不去 BOM 字符 `\uFEFF`，而 JS 去——所以空白集要显式加上 `\uFEFF`（只有 BOM 的文件应当判为空）。
- **三选**：想法框已有内容时弹 `ConfirmDialog` 多选形态——标题 `AddWiz.ImportTitle`，消息 `AddWiz.ImportConfirm` 代入「文件名、导入文本裁剪后字数、现有文本裁剪后字数」，选项依序 `AddWiz.ImportReplace`、`AddWiz.ImportAppend`、`Common.Cancel`（`WizardSteps.vue:75-83`）。替换 → 框内 = 导入文本裁剪后；追加 → 现有文本裁剪后 + 两个换行 + 导入文本裁剪后（`WizardSteps.vue:84-85`）；取消或 Esc → 不动。三选形态不绑回车（防误触替换，`store.js:33-34` 注释）。
- **成功提示**：`AddWiz.Imported` 代入「文件名、填入后想法文本裁剪后的字数」（`WizardSteps.vue:90`）。字数按 UTF-16 码元计（与 JS 的 `.length` 相同，.NET 的 `string.Length`）。
- **字段建议**（`IdeaImport.SuggestFromImport(fileName, text)`，逐函数平移 `ideaImport.mjs:60-65`；调用处 `WizardSteps.vue:94-101`）：项目名为空且建议出了合法名 → 填入；显示名为空且首行标题非空 → 填入标题原文；已填的字段一律不动。有建议时提示 `AddWiz.Suggested` 代入「被建议的字段名用 `、` 连接」。注意标题转不出合法名时**显示名仍取标题原文**、项目名落回文件名（`engine/gui/test/idea-import.test.js:67-71`）。
- **空输入的防御**：`toKebab(null)`、`firstHeading(null)` 在 JS 里都返回空串（`engine/gui/test/idea-import.test.js:46-47`、`:58`），C# 版对 `null` 同样返回空串，不抛。
- **两条提示的显示**：Vue 是两条堆叠的 toast（`store.js:79-89`）。原生是单条消息位，两条同时出现时合成一条、中间换行，两句各自逐字。
- **选择对话框的标题**：原生 `FileOpenPicker` 没有标题参数，`AddWiz.ImportTitle` 只用于三选确认对话框。
- **编码差异（登记）**：Vue 用浏览器的 `file.text()`，一律按 UTF-8 解码，UTF-16 文件会乱码；原生 `File.ReadAllText` 能识别 UTF-16 的 BOM。属改善，不照搬。

### 4.7 纯逻辑平移清单（D-WN-16 表的 P5 部分；以 Vue 源为规范逐函数照搬）

| 函数 | Vue 源 | 原生落点 | 要点 |
|------|--------|----------|------|
| 栈资产文件分组 | `StackDetailView.vue:38-47` | `StackDetailViewModel`（或 `FileGroups` 静态方法） | `rel` = 路径按 `/` 切开后去掉前两段；`rel` 含 `/` → 组名是第一段，否则组名是字面量 `profile`。**组的顺序 = 排序后的 `files` 里首次出现的顺序**，不保证 `profile.yaml` 靠前（Vue 注释 `:111` 说「天然靠前」，实际 `agents` 排在它前面） |
| 直达入口 | `StackDetailView.vue:112-118` | 同上 | 每组取第一个文件，标签 = 文件名（最后一段），最多 6 个 |
| 新建栈表单校验 | `StackWizardModal.vue:19-25` | `StackWizardViewModel` | `NAME_RE`、`ENV_RE`；环境变量按 `[,，\s]+` 切分（**中文逗号也算分隔符**）、裁剪、去空；`Step1Ok = NameOk && EnvOk`；`EffLayers` 空则 `["backend"]` |
| 孵化向导校验 | `WizardSteps.vue:28-30` | `IncubateWizardViewModel` | `Step1Ok = NameOk && 创建位置非空` |
| 想法文件校验 | `ideaImport.mjs:17-28` | `Infrastructure/IdeaImport.cs` | §4.6 |
| `toKebab` | `ideaImport.mjs:34-41` | 同上 | 裁剪 → 小写 → 非 `[a-z0-9]` 连续段换成 `-` → 去首尾 `-` → 截 32 个字符 → 再去尾部 `-` → 过 `NAME_RE` 才返回，否则空串 |
| `firstHeading` | `ideaImport.mjs:46-53` | 同上 | 先去掉文本开头的 `\uFEFF`，按 `\r?\n` 行切，首个匹配 `^\s*#{1,6}\s+(.+?)\s*$` 的行取捕获组 |
| `suggestFromImport` | `ideaImport.mjs:60-65` | 同上 | `name` = 标题转 kebab，不行再文件名（去扩展名）转 kebab，都不行 `null`；`title` = 首行标题原文，没有 `null` |

- **平移的验收**：`IdeaImport.cs` 的四个函数以 `engine/gui/test/idea-import.test.js` 的 8 组用例为验收用例，逐条在 C# 实现上跑过（一个放在 `%LOCALAPPDATA%\Temp` 下的一次性控制台工程即可，不进仓库），输出记入实施记录。8 组用例分别在 `:12`（类型白名单）、`:24`（超限与恰好 1MB 放行）、`:32`（空白内容）、`:39`（`toKebab`）、`:50`（`firstHeading`）、`:61`、`:74`、`:87`（`suggestFromImport` 三组，末组断言建议出的名字必过 `NAME_RE`）。
- 正则用 .NET 的 `Regex` 同模式即可。`\s` 在 JS 与 .NET 对个别字符（如 `\u0085`、`\u200B`）的分类不同，属可接受偏差，不作验收项。`firstHeading` 用「按行切再匹配」的做法，不用多行模式。
- 新建栈与孵化两个向导的 `NAME_RE` 相同（`^[a-z][a-z0-9-]{1,31}$`）：`StackWizardModal.vue:19`、`WizardSteps.vue:28`、`lib/stack-scaffold.js:10`、`lib/scaffold.js:12`、`ideaImport.mjs:11` 五处一致（前两处是客户端校验，中间两处是服务端校验），原生只定义一份常量。

### 4.8 图标（D-WN-12 的一部分）

用 `FontIcon` + `SymbolThemeFontFamily`（D-WN-17.5）。码位在本机 `C:\Windows\Fonts\SegoeIcons.ttf`（字体族名 Segoe Fluent Icons，1638 个字形、字符映射 2036 项）上用 WPF 渲染成图后目视核对过（§9.4）：

| 用途 | 码位 | 核对结果 |
|------|------|----------|
| 模式卡「接入已有项目」 | `\uE8B7` | 文件夹；与 P1 选择钮同一码位（`Views/AddProjectPage.xaml:58`） |
| 模式卡「从想法新建」 | `\uF4A5` | 四角星（一大一小两枚）；Vue 是单枚四角星（`AddView.vue:69-71`），取最接近的 Fluent 字形 |
| 「导入文件」钮 | `\uE896` | 下箭头落入托盘；与 Vue 的图标形状一致（`WizardSteps.vue:162-164`） |
| 新建栈对话框关闭钮 | `\uE8BB` | 粗体 ✕ |

这四枚在 Segoe Fluent Icons 里都有，形状以它为准：应用面向 Windows 11（`net8.0-windows10.0.22000.0`），`SymbolThemeFontFamily` 在它上面解析到的就是这张字体。本轮还查了本机的另一张系统图标字体 Segoe MDL2 Assets（`C:\Windows\Fonts\segmdl2.ttf`）：四枚码位在它里面也都有（两处都是用 WPF `GlyphTypeface` 查字符映射，§9.4），所以这四个图标不挑系统图标字体的版本。更早的 Windows 10 版本没查，也不作依据——应用的最低版本就是 22000。

### 4.9 状态面：空 / 加载 / 失败 / 引擎不可用

| 页面 | 加载 | 空 | 失败（服务端短句） | 引擎不可用（503） |
|------|------|----|--------------------|---------------------|
| 技术栈列表 | `StatePanel`（`Prefix="Stacks"`）加载态，文案 `Common.Loading` | `StatePanel` 空态，`StacksStateText` = `PageStacks.Empty`；头行与新建钮照常显示 | `StatePanel` 失败态，`StacksStateText` = 短句原文；其下 `StacksSettingsLink`（`PageStacks.CheckEngineSettings`）→ 设置页 | 同左（短句即引擎类错误）。**不加「重试」钮**（Vue 没有） |
| 栈详情 | 分区里 `StatePanel` 加载态（`Prefix="StackDetail"`） | 不适用（文件清单为空就是空树） | 详情 404 → 不存在态；其余失败 → 分区里失败态 + 短句 | 两个请求都 503 时：头部只有栈名，分区里失败态 + 短句 + `StackDetailSettingsLink`（去设置）。**不落「不存在」态**——那是 404 才有的含义（Vue 对任何详情错误都显示「不存在」，`StackDetailView.vue:31-34`，原生不照搬） |
| 新建栈对话框 | 创建进行中按钮禁用 + 「创建中…」 | 不适用 | `StackWizErrBar` | 同左（服务端短句） |
| 添加页向导 | 目录请求未返回时进了第 2 步 → 选栈区显示 `Common.Loading` | `AddWizCatalogEmptyText`（`n1` 为空） | `AddWizCatalogEmptyText`（`n1` = `：` + `AddWiz.CatalogFailed` 代入短句） | 同左 |
| 添加页手动表单 | 不变 | 不适用 | P1 的 `ErrorBar` | 同左 |

> **修订（2026-12-12，独立验收问题 3 处置，主会话拍板）**：上表「技术栈列表」失败态的「`StacksStateText` = 短句原文」一句**作废**——实施按跨期 FailureText 契约执行：503 主文本 = `PageList.EngineDown`「引擎不可用」，**服务端短句传进 `StacksStateSubText` 下屏**。与 P2/P3 已交付并被 P3-24 断言钉住的口径全应用一致（P5 冒烟 §12.3 的 G5 断言按同口径改写，方向正确保持）。字面原文会让栈列表成为唯一的例外页，且短句放主文本槽破坏「短标题 + 长解释」层级。

- 技术栈列表的引擎不可用不另做专门横幅：Vue 是「短句 + 链接」一行（`StacksView.vue:42`），原生同形。导航条的引擎信息钮在引擎不可用时本来就显示「引擎不可用」并可点进设置（`MainWindow.xaml.cs:286-290`、`:183`）。
- `StatePanel` 一律是「面板 + 文本」两个 Id：`{Prefix}State` 与 `{Prefix}StateText`（P2 设计 §4.10）。技术栈页传 `Prefix="Stacks"`，得到 `StacksState` / `StacksStateText`；栈详情的分区传 `Prefix="StackDetail"`，得到 `StackDetailState` / `StackDetailStateText`。空、失败两种态共用同一个文本元素，靠内容区分。
- 非服务端错误（连接中断、超时、载荷契约异常）一律显示兜底人话并记日志：读侧用 P2 的 `Common.RequestFailed`（§2.4 末段），创建用 `Wizard.CreateFailed`（§2.6）；原始异常（类型、消息、栈首帧）写 `ServerHost.Log`，不让英文堆栈消息直达界面（P2 设计 §3.5 的口径）。

### 4.10 / D-P5-9 数据、状态与异步（承 D-WN-15）

- 页面自取，不引入常驻 store，不从别的页面拿 VM。
- 写后自刷新：注册引擎目录 → 重拉清单；保存栈文件 → 宿主重读当前文件并刷新面板；新建栈 → 直达详情（详情页自取）；孵化 → 跳详情（详情页自取）。
- 过期响应丢弃：栈详情两个请求各带请求序号，页面已离开或已重建时迟到的响应不落值。
- 写操作互斥：创建、注册、保存各有进行中态（禁用 + 「…中」文案）。
- 静态事件成对订阅：`IncubateWizard` 若订阅 `Shell` 事件，`Loaded` 订阅、`Unloaded` 退订（`Views/SettingsPage.xaml.cs:21-22`）。
- 线程：UI 线程同步上下文已由外壳安装（`MainWindow.xaml.cs:27-39`），`await` 续体回 UI 线程。

### 4.11 / D-P5-13 AutomationId 清单（D-WN-20.2；既有 55 个不改名）

| 前缀 | Id | 元素 | 名称（`AutomationProperties.Name`） |
|------|----|------|------------------------------------|
| `Stacks*` | `StacksTitle` / `StacksEngineVersion` / `StacksNewBtn` | 头行三件 | 按钮名称 = `PageStacks.NewBtn` |
| | `StacksState` / `StacksStateText` / `StacksSettingsLink` | 态区（前两项来自 `StatePanel`） | 链接名称 = `PageStacks.CheckEngineSettings` |
| | `StacksGrid` | 卡片网格容器 | |
| | `StacksCard` | 每张栈卡（容器 Id，多张共用） | 栈名 |
| | `StacksCardTitle` / `StacksCardSub` / `StacksCardParseError` | 卡内文本 | 文本本身 |
| | `StacksUsedByLink` | 使用方链接（多枚共用） | 备注或路径 |
| `StackDetail*` | `StackDetailBackLink` / `StackDetailBackToListLink` | 返回链接 | 链接文字 |
| | `StackDetailTitle` / `StackDetailSub` / `StackDetailChips` / `StackDetailParseError` | 头部 | |
| | `StackDetailCopyPathBtn` | 复制钮 | `StackDetail.CopyPath` |
| | `StackDetailUsedByText` / `StackDetailUsedByLink` / `StackDetailNoUsedByText` | 使用方行 | 链接名称 = 备注或路径 |
| | `StackDetailMissingText` | 不存在态 | |
| | `StackDetailState` / `StackDetailStateText` / `StackDetailSettingsLink` | 分区内的态与去设置的链接 | 链接名称 = `PageStacks.CheckEngineSettings` |
| | `StackDetailNotRegisteredText` / `StackDetailRegisterBtn` | 未注册态 | 按钮名称 = 当前文案 |
| | `StackDetailPickFileText` | 未注册态右栏 | |
| | `StackDetailFileGuide` / `StackDetailGuideTitle` / `StackDetailGuideSub` / `StackDetailGuideBtn` | 引导面板 | 按钮名称 = 文件名 |
| | `StackDetailMsgBar` | 页级消息条 | |
| | `StackDetailFilesSection` / `StackDetailFilesTitle` | `SectionBox` 带前缀 | |
| | `StackDetailFileToolbar` / `StackDetailFileTree` / `StackDetailFileTreeList` / `StackDetailFileTreeState` / `StackDetailFileTreeStateText` / `StackDetailFileTreeGroup` / `StackDetailFileTreeItem` / `StackDetailFileContent` / `StackDetailFileMarkdown` / `StackDetailFileState` / `StackDetailFileStateText` / `StackDetailFileEditor` / `StackDetailFileEditBar` / `StackDetailFileEditBtn` / `StackDetailFileSaveBtn` / `StackDetailFileCancelBtn` | P3 的 `FileViewPane` 带着 `IdPrefix="StackDetailFile"` 出现的 16 个 Id（它共 17 个，Id 跟着前缀走；节标题 `…TreeSection` 在栈详情页不出现，P3 设计 §7）。**不计入本期新增** | 按钮名称 = 按钮文字；文件项名称 = 文件名；组标题名称 = 组名 |
| `StackWiz*` | `StackWizTitle` / `StackWizCloseBtn` / `StackWizStep1` / `StackWizStep2` | 对话框头与步骤 | 关闭钮名称 = `Common.Cancel` |
| | `StackWizNameBox` / `StackWizNameErr` / `StackWizTitleBox` / `StackWizLayerBackendCheck` / `StackWizLayerFrontendCheck` / `StackWizEnvBox` / `StackWizEnvErr` | 第 1 步 | 复选框名称 = 各自文字 |
| | `StackWizPreview` | 第 2 步预览容器 | |
| | `StackWizErrBar` / `StackWizPrevBtn` / `StackWizNextBtn` | 错误条与页脚 | 按钮名称 = 当前文案 |
| `AddMode*` / `Add*` | `AddHeadDesc` / `AddModeBand` / `AddModeManualBtn` / `AddModeWizardBtn` / `AddManualPanel` / `AddWizardPanel` / `AddMsgBar` | 添加页新增 | 模式钮名称 = 模式标题 |
| `AddWiz*` | `AddWizStep1` / `AddWizStep2` / `AddWizStep3` | 步骤指示 | |
| | `AddWizNameBox` / `AddWizNameErr` / `AddWizTitleBox` / `AddWizParentBox` / `AddWizParentPickBtn` / `AddWizIdeaBox` / `AddWizNoteBox` | 第 1 步输入 | 选择钮名称 = `PageAdd.PickLabel` |
| | `AddWizImportBtn` | 导入钮 | `AddWiz.ImportBtn` |
| | `AddWizStep2Body` / `AddWizCatalogEmptyText` / `AddWizStackList` / `AddWizStackCheck` | 第 2 步 | 复选框名称 = 栈名 |
| | `AddWizPreview` | 第 3 步预览容器 | |
| | `AddWizErrBar` / `AddWizPrevBtn` / `AddWizNextBtn` | 错误条与页脚 | 按钮名称 = 当前文案 |

约定：容器共用一个 Id 时（卡、链接、文件行、复选框），按名称找具体某一项（既例 `tools/smoke-ui/Program.cs:262`）。预览表里的键值文本不设 Id，按文本找。

---

## 5. 冒烟断言面

### D-P5-14 隔离验证安全纪律（先于一切断言）

本轮设计探针出过一次事故（§9.2），根因是服务端的缺省创建位置不受隔离 HOME 约束。下面四条是硬纪律：

1. **创建位置守卫**。孵化向导的「创建位置」预填自 `settings.defaultParentDirEffective`；全新用户在 Windows 上它是 `D:\Project`（`lib/engine.js:75-79`），而且首启向导会把它原样写进设置：第 ② 步的输入框预填的就是它（`Views/OnboardingDialog.xaml.cs:74`），点完成时有什么就提交什么（`:158`）。**冒烟驱动必须在进入任何孵化向导界面之前**先 `PUT /api/settings { defaultParentDir: <隔离目录> }`，把缺省改到隔离工作目录里；并且在每次点「下一步」「确认创建」之前读一遍创建位置输入框的值，不以隔离根路径开头的就判失败并中止该段，绝不继续点。
2. **端口归属核对**。并行会话都在 47790–47796 里挑端口，撞上了就是「探活→复用」别人的服务。设置文件在 `<HOME>\.ai-project-engine\settings.json`（`lib/engine.js:16`，按 `USERPROFILE` 定位）。冒烟驱动在**启动壳之前**先往隔离 HOME 写好这个文件（带上 `defaultParentDir` = 自己的隔离目录），壳起来后、发第一个写请求前，核对 `GET /api/settings` 的 `defaultParentDirEffective` 等于自己预置的值——不等就说明连到的不是自己的服务，立即中止。
3. **进程只按自己记下的 PID 结束**；临时目录只放 `%LOCALAPPDATA%\Temp` 下（`tools/smoke-ui.ps1:21` 的缺省做法）。
4. **让服务端重新解析引擎的办法**是提交一次不含 `engineRoot` 的设置（主题或语言：`ViewModels/ShellViewModel.cs:118` 只发 `theme`；服务端收到任何设置 PUT 都会丢掉缓存的引擎，`server.js:409`）。**不要**用「保存引擎位置」去做这件事：目录已经坏掉时那次保存会被校验拒绝（`server.js:369-370` → 400），缓存也就不会重置。

### 5.1 夹具（全部在隔离实例里，经服务端真实端点或对临时发布目录的文件操作构造）

| 需要的状态 | 构造方式 | 依据 |
|------------|----------|------|
| 引擎目录已注册 | 沿用 F 段：它已把 `<exeDir>\engine-root` 注册成临时项目（`tools/smoke-ui/Program.cs:235-241`） | P5 段排在 F 段之后 |
| 创建位置指向隔离目录 | 启动壳之前先写好 `<home>\.ai-project-engine\settings.json`（`defaultParentDir` = `<home>\p5-projects`，目录由驱动先建好）；壳起来后再 `PUT /api/settings { defaultParentDir: "<home>\p5-projects" }` 兜一次 | D-P5-14 第 1、2 条 |
| 被门禁拒绝的栈 | `POST /api/stacks` 建 `p5-smoke-broken`（`layers:["backend"]`），再删掉临时发布目录里 `engine-root\profiles\p5-smoke-broken\rules\backend-rules.md` 与 `skills\stack-specs\SKILL.md` | 本轮实测：孵化选它 → `report.status == "refused"`，失败项 C-07（§9.3） |
| 引擎目录未注册 | `GET /api/projects` 找到根路径等于 `<exeDir>\engine-root` 的条目，`DELETE /api/projects/{id}` | |
| 已消失的栈 | `POST /api/stacks` 建 `p5-smoke-vanish` → 切到技术栈页让卡片上屏 → 驱动删掉 `engine-root\profiles\p5-smoke-vanish` → 再点那张还在屏上的卡 | |
| 空栈清单 | 把 `<exeDir>\engine-root\engine-manifest.json`、`engine\cli\package.json`、`engine\cli\lib\**` 复制成 `<tmp>\p5-engine-empty`（没有 `profiles`），`PUT /api/settings { engineRoot: 该目录 }` | 本轮实测返回 `stacks: []` |
| 引擎不可用 | 删掉 `p5-engine-empty\engine\cli\package.json`，再 `PUT /api/settings { theme: <当前值> }` 一次（让服务端丢掉缓存的引擎，`server.js:409`；不能带 `engineRoot`，D-P5-14 第 4 条） | 本轮实测：不先改一次设置，服务端仍用启动时加载的引擎，拿不到 503 |
| 想法文件 | 驱动在 `<tmp>\p5-idea\` 下写 8 个文件（§5.3 P5-H） | 文件名与期望值照搬 `engine/gui/test/idea-import.test.js` 的用例 |
| 带自造链接的栈 | `POST /api/stacks` 建 `p5-smoke-links`（`layers:["backend"]`），再往临时发布目录里 `engine-root\profiles\p5-smoke-links\skills\stack-specs\SKILL.md` 的末尾追加两行：`[out](../../../../../no-such.md)`、`[yaml](../../profile.yaml)`（该文件在引擎根下 4 层目录里，`../../../../../` 必定越出项目根） | 随发栈的 27 个链接全是「打开」这一支（§4.2），另两支只能自造。骨架里确有这个文件（`lib/stack-scaffold.js:131`）；读取端点每次读盘，追加后不用重启服务 |

**期望值一律运行时取**：文案取自串表（`LoadResw`，既例 `tools/smoke-ui/Program.cs:551-571`），数据取自服务端回读；不在驱动里写死栈名、个数、路径或服务端短句。

### 5.2 驱动的辅助函数（`tools/smoke-ui/Program.cs`；前期交付的直接用，P5 只补两样半）

P2、P3 先于 P5 落地，它们给冒烟驱动加的辅助函数 P5 直接用、不重写（D-WN-16「不抄第二份」）。下表前七行照 P2 设计 §5.4 与 P3 设计 §8.1、§8.4 的名字列出，是别人的交付；后三行是 P5 自己要加的：

| 辅助 | 谁交付 | 作用 | P5 用在哪 |
|------|--------|------|-----------|
| `Http(method, path, body)` | P2 | 统一的回读客户端（F 段里内联的 `HttpClient` 用法收拢成一个函数，既例 `:239-244`） | 夹具构造与全部「服务端回读」断言 |
| `SetValue(el, text)` | P2 | 输入框赋值；读值沿既有的 `SafeValue`（`:441-445`） | 两个向导的输入框。WinUI `TextBox` 支不支持 UIA 的 `ValuePattern`，P2 列为未实证（它的 R-5）；P2 先落地、先见分晓，它若退回「聚焦 + 键盘输入」，P5 照做 |
| `TrySelect(el)`、`IsSelected(el)` | P2 | 勾选复选 / 选中单选（`SelectionItem.Select()` → `Toggle.Toggle()` → 点击，逐级降级并打印命中的是哪一级）；读选中态 | 新建栈向导的分层复选框、孵化向导的栈复选框、添加页的模式卡。既有的 `TryInvoke` 只依次试 Invoke、SelectionItem、Click（`:542-548`），读不了「已勾选」 |
| `WaitGone(probe, ms)` | P2 | 通用的「原元素已从 UIA 树消失」：把 `WaitWizardGone`（`:401-418`）的「消失后再确认一次」推广成通用等待，对话框与页面都能用 | 全部带 ★ 的消失断言 |
| `ClickCard(window, title)` | P2 | 按名称找卡片并 Invoke | 栈卡：`StacksCard` 是多张共用的容器 Id，靠名称找具体一张 |
| 读窗口标题、读页签选中态 | P2 | P2 的 I-3 断言与 D-WN-19.5 要用 | B3、B4、C2、D1 |
| 点正文里的链接 | P3 | P3 设计 §8.4 把「`RichTextBlock` 里的 `Hyperlink` 在 UIA 里怎么暴露、能不能 `Invoke`」列为它开工第一件事要探明的未知项，并给了三条出路（能 `Invoke` 就自动化；到不了就按 TextPattern 取子元素；都不行就转真实输入复验）。探明的结论与辅助函数都留在 P3 | C13–C15。下文写的 `InvokeLink(链接文字)` 是本文给「点正文链接」这个动作起的**代称**，不是要 P5 另写一个函数；P3 若走了「转真实输入」那条路，P5 的这三条同样降为不覆盖（§5.6） |
| `IsEnabled(el)` | **P5 新增** | 读 `IsEnabled`（断言按钮禁用） | D4、F1、F2、F8 |
| `AssertText(id 或名称, 期望)` | **P5 新增** | 「元素在档且文本正确」的收拢写法 | 全程 |
| `LoadResw` 的键清单（`:553-560`） | **P5 追加** | 追加本期全部文案键，连同 P5 要用而由别人交付的键（P3 的 `Docs.DiscardTitle` / `DiscardMsg` / `DiscardBtn` / `LinkEscapes` / `NotMarkdown` / `SaveFailed`、`Common.Saved`；P2 的 `Common.RequestFailed`、`PageAdd.WindowTitle`） | 期望值一律运行时取 |

### 5.3 断言清单（P5 段，追加在 `RunAssertions` 末尾；P2–P4 的段在前）

记号：「上屏」= 元素在 UIA 树里；「消失」= `WaitGone` 确认。凡标 ★ 的是「关掉 / 切走 / 保存」类，必须做消失断言（README「冒烟断言的边界」）。

**P5-A 夹具与安全**

| # | 断言 |
|---|------|
| A1 | **端口归属核对 + 创建位置**：壳起来后回读 `GET /api/settings`，`defaultParentDirEffective` 必须等于驱动启动前预置在隔离 HOME 里的路径——不等就说明连到的不是自己的服务，本段到此为止、一个写请求都不发。相等则再 `PUT /api/settings { defaultParentDir: <同一隔离目录> }` 兜一次并回读确认 |
| A2 | `GET /api/stacks` 成功、`engine.projectId` 非空（引擎目录已注册；F 段的前置成立）。不成立则本段全部判失败并说明原因 |
| A3 | 发第一个写请求之前先扫一遍隔离发布目录：`engine-root\profiles\` 下的目录名都记下来，收尾时对照——本期冒烟只允许在里面多出 `p5-smoke-*` 几个栈 |

**P5-B 技术栈页签与列表**

| # | 断言 |
|---|------|
| B1 | 点「技术栈」页签后 `StacksTitle` 上屏，文本 = `PageStacks.Title` |
| B2 | `StacksEngineVersion` 文本 = `PageStacks.EngineVersion` 代入服务端回读的 `engine.version` |
| B3 | 页签次序：「技术栈」页签的左缘大于「项目」、小于「设置」（按名称取三个页签的 `BoundingRectangle`） |
| B4 | `StacksNewBtn` 上屏，名称 = `PageStacks.NewBtn`；窗口标题 = `PageStacks.WindowTitle` 代入应用名 |
| B5 | `StacksCard` 的个数 = 服务端回读的栈个数；全部卡的名称集合 = 服务端的栈名集合 |
| B6 | 取服务端清单里的第一个栈（随发闭包下是 `go-vue3`）：卡内芯片文本包含它的每个 `layers` 元素、`PageStacks.EnvChip` 代入 `requiresEnv.length`、`PageStacks.AssetCounts` 代入三个资产数；`StacksCardSub` 文本 = 该栈 `title`；`usedBy` 为空时卡内文本 = `PageStacks.NoUsedBy` |
| B7 | 技术栈页上没有 `AddFab` |
| B8 | 铺满：`StacksTitle` 左缘到窗口左缘、`StacksNewBtn` 右缘到窗口右缘，两个留白都不超过 80 像素且相差不超过 40（G 段同款量测，`tools/smoke-ui/Program.cs:283-300`）；第一张卡左缘与 `StacksTitle` 左缘相差不超过 4（末行靠左） |

**P5-C 栈详情**

| # | 断言 |
|---|------|
| C1 | 点名为 `go-vue3` 的 `StacksCard` → `StackDetailTitle` 上屏且文本 = `go-vue3`；★ `StacksGrid` 消失 |
| C2 | 窗口标题 = `StackDetail.WindowTitle` 代入栈名与应用名；「技术栈」页签处于选中态（归属页签高亮） |
| C3 | `StackDetailBackLink` 文本 = `StackDetail.Back`；`StackDetailCopyPathBtn` 名称 = `StackDetail.CopyPath` |
| C4 | 头部芯片文本与 B6 相同；`usedBy` 为空 → `StackDetailNoUsedByText` 文本 = `StackDetail.NoUsedByHint`，且 `StackDetailUsedByText` 不在档 |
| C5 | 分区：`StackDetailFilesTitle` 文本 = `StackDetail.FilesTitle`；树在档。分组标题的名称序列 = 用服务端回读的 `files` 按 §4.7 规则算出的组名序列；`StackDetailFileTreeItem` 个数 = `files.length`；每个文件行的名称 = 其文件名（最后一段） |
| C6 | 未选文件时 `StackDetailFileGuide` 上屏，`StackDetailGuideTitle` / `StackDetailGuideSub` 文本正确；`StackDetailGuideBtn` 个数 = 组数（上限 6），每个名称 = 该组第一个文件的文件名 |
| C7 | 点名称为 `backend-rules.md` 的文件行 → ★ `StackDetailFileGuide` 消失；内容区里有一个文本恰为「Go 后端规则（backend-rules）」的元素（该文件的一级标题——证明 Markdown 真渲染了，不是空壳） |
| C8 | 点 `StackDetailFileEditBtn` → `StackDetailFileEditor` 上屏，值 = 服务端 `GET …/doc?path=…&raw=1` 的 `result.raw` |
| C9 | 在编辑框末尾追加一行后点 `StackDetailFileSaveBtn` → ★ 编辑框消失；内容区出现追加的那一行；服务端回读 `raw` 以追加内容结尾；随后用 `PUT …/doc` 把文件写回原内容 |
| C10 | 再进编辑、改一个字、点 `StackDetailFileCancelBtn` → 确认对话框出现（在「本进程全部顶层窗口」域里找）：`ConfirmTitle` 文本 = `Docs.DiscardTitle`、`ConfirmMessage` 文本 = `Docs.DiscardMsg`、`ConfirmOkBtn` 名称 = `Docs.DiscardBtn`、`ConfirmCancelBtn` 名称 = `Common.Cancel` → 点确认 → ★ 对话框元素消失、★ 编辑框消失；服务端回读内容不变。只点按钮，不按回车（回车 = 确认是 P2 / P3 的行为，归它们的断言） |
| C11 | 点名称为 `profile.yaml` 的文件行 → 内容区文本 = 直接请求服务端得到的错误短句；`StackDetailFileEditBtn` 不在档 |
| C12 | 点 `StackDetailBackLink` → `StacksGrid` 上屏；★ `StackDetailTitle` 消失 |
| C13 | 正文里的链接：点 `skills/stack-specs/SKILL.md`（`go-vue3`）→ `InvokeLink("backend-01-architecture.md")`（该文件里同名链接有两处，`profiles/go-vue3/skills/stack-specs/SKILL.md:19`、`:34`，取第一处）→ 名称为 `backend-01-architecture.md` 的 `StackDetailFileTreeItem` 上屏；内容区里有一个文本恰为「backend-01 — 分层架构（Go）」的元素（该文件的一级标题，`profiles/go-vue3/skills/stack-specs/backend-01-architecture.md:1`）；没有消息条 |
| C14 | 链接的另两支（§5.1「带自造链接的栈」）：进 `p5-smoke-links` 详情，点 `SKILL.md` → `InvokeLink("out")` → 消息条文本 = 串表 `Docs.LinkEscapes` 代入 `../../../../../no-such.md`，内容区仍是 `SKILL.md` 的正文（「编辑」钮还在档） |
| C15 | `InvokeLink("yaml")` → 消息条文本 = 串表 `Docs.NotMarkdown` 代入 `profiles/p5-smoke-links/profile.yaml`，正文不变 |

C7–C15 依赖 P3 的 `FileViewPane` 与 `MarkdownView`（Id 前缀 `StackDetailFile`）、P2 的 `ConfirmDialog`（二选形态的四个 Id）。C13–C15 依赖「点正文里的链接」在 P3 那里探得通（§5.2）；探不通就把这三条降为「不覆盖」、如实登记，由 §5.5 第 7 项的真实输入复验承担。

**P5-D 添加页双模式与孵化全链路**

| # | 断言 |
|---|------|
| D1 | 点 `AddFab` → `AddTitle` 上屏；`AddHeadDesc` 文本 = `PageAdd.HeadDesc`；`AddModeManualBtn` / `AddModeWizardBtn` 上屏，名称分别是两个模式标题；两张卡的说明文本各自正确；窗口标题 = `PageAdd.WindowTitle`（P2 交付的键）代入应用名 |
| D2 | **默认选中「从想法新建」**：`AddWizNameBox`、`AddWizParentBox` 上屏；`AddRootBox` 不在档 |
| D3 | `AddWizParentBox` 的值 = 服务端回读的 `settings.defaultParentDirEffective`（= A1 设的隔离路径）。值不以隔离根开头 → 判失败并中止本段其余向导步骤 |
| D4 | 往 `AddWizNameBox` 写 `Bad Name` → `AddWizNameErr` 文本 = `AddWiz.ProjectNameErr`，`AddWizNextBtn` 禁用；改写 `p5-smoke-skel` → ★ `AddWizNameErr` 消失，`AddWizNextBtn` 可用 |
| D5 | 点 `AddModeManualBtn` → `AddRootBox` 上屏、`AddWizNameBox` 消失；点 `AddModeWizardBtn` → `AddWizNameBox` 上屏、`AddRootBox` 消失；且 `AddWizNameBox` 的值仍是 `p5-smoke-skel`（切换不丢输入） |
| D6 | 页脚次序：点 `AddWizNextBtn` 进第 2 步 → `AddWizPrevBtn` 在、其左缘小于 `AddWizNextBtn` 左缘；`AddWizStep2Body` 文本 = `AddWiz.Step2Body` 折叠后的串；`AddWizNameBox` 消失 |
| D7 | 第 2 步：`AddWizStackCheck` 个数 = 服务端 `GET /api/engine/catalog` 的栈个数，名称集合一致；每行文本含 `AddWiz.BundledStack` 代入该栈 `title` 的串。不勾任何栈直接进第 3 步 |
| D8 | 第 3 步预览：「将创建」的值 = 创建位置去尾分隔符 + `\` + 项目名；「将激活」的值 = `AddWiz.ActivateNone`；其余三行的值各自正确 |
| D9 | ★ 点 `AddWizNextBtn`（确认创建）→ `AddTitle` 与 `AddWizNextBtn` 消失；P2 详情页的标题元素 `DetailTitle` 上屏且文本 = 备注里填的名字（这一步在注册备注里填 `p5-smoke-skel-note`）；详情页消息条 `DetailMsgBar` 文本 = `AddWiz.Created` 代入 `AddWiz.SkeletonOnly` 与 `project.root` |
| D10 | 服务端与落盘回读：`GET /api/projects` 有根路径为 `<隔离创建位置>\p5-smoke-skel`、备注相符的条目；该目录下 `.git` 存在、`profiles\p5-smoke-skel\workspace\00-architecture\idea.md` 存在且内容以填入的想法开头、`.claude\.profile-mounts.json` **不存在或没有激活记录**（零栈不激活）；`GET /api/overview` 对应行 `active` 为空串；`GET …/history` 首条 `action == "wizard"`、`result == "scaffold-only"` |
| D11 | 第二遍，带栈：向导走 `p5-smoke-app`（备注 `p5-smoke-note`），第 2 步勾 `react-vite-web`，第 3 步「将激活」的值 = `AddWiz.ActivateCombo` 代入项目名与 `react-vite-web`；★ 确认后跳详情（`DetailTitle` 文本 = `p5-smoke-note`）；`DetailMsgBar` 文本 = `AddWiz.Created` 代入 `AddWiz.AndActivated` 与 `project.root` |
| D12 | 回读：`.git` 存在；`.claude\.profile-mounts.json` 的 `active` = `p5-smoke-app`、`stacks` = `["react-vite-web"]`；`GET /api/overview` 对应行 `active` = `p5-smoke-app`、`doctor.verdict` = `PASS`（本轮实测单栈 `react-vite-web` 是 `PASS {14,0,0}`）；历史首条 `result == "activated"` |
| D13 | 第三遍，被拒：向导走 `p5-smoke-refused`，勾 `p5-smoke-broken`；★ 确认后跳详情；`DetailMsgBar` 文本 = `AddWiz.CreatedRefused`；回读：项目已注册、`.git` 存在、`GET …/profiles` 的 `activation.active` 为空串 |
| D14 | 内联错误且不离开：再走一遍 `p5-smoke-app`（同名）到第 3 步点确认 → `AddWizErrBar` 上屏，文本 = 用同一请求体直接请求服务端得到的 `error`；`AddWizNextBtn` 仍在档并恢复可用（没有跳走） |
| D15 | ★ 点 `AddBackLink` → 回项目列表（`ListSummary` 上屏），`AddTitle` 消失 |

`RunWizard(项目名, 备注, 想法, 所选栈)` 写成驱动里的一个函数，三遍复用。

**P5-E 使用方联动**

| # | 断言 |
|---|------|
| E1 | 技术栈页：名为 `react-vite-web` 的卡内有文本 `PageStacks.UsedBy`，且有一枚 `StacksUsedByLink` 名称 = `p5-smoke-note` |
| E2 | 进 `react-vite-web` 详情：`StackDetailUsedByText` 文本 = `StackDetail.UsedByLine` 代入 1；`StackDetailUsedByLink` 名称 = `p5-smoke-note` |
| E3 | 点它 → P2 详情页的 `DetailTitle` 上屏（文本 = `p5-smoke-note`）；★ `StackDetailTitle` 消失 |

**P5-F 新建技术栈向导（对话框；元素都在「本进程全部顶层窗口」域里找，`FindInOurWindows` 系，`tools/smoke-ui/Program.cs:458-498`）**

| # | 断言 |
|---|------|
| F1 | 技术栈页点 `StacksNewBtn` → `StackWizTitle` 上屏，文本 = `StackWiz.StackTitle`；`StackWizNameBox` / `StackWizTitleBox` / `StackWizEnvBox` 在档；`StackWizLayerBackendCheck` 已勾选、`StackWizLayerFrontendCheck` 未勾选（`TogglePattern` 的状态，或元素名不可读时记为未覆盖）；没有「← 上一步」；`StackWizNextBtn` 禁用 |
| F2 | 写栈名 `Bad_Name` → `StackWizNameErr` 文本 = `StackWiz.NameErr`，下一步仍禁用；改 `p5-smoke-stack` → 错误消失；写环境变量 `back-end` → `StackWizEnvErr` 文本 = `StackWiz.EnvErr`，下一步禁用；改 `BACKEND_ROOT` → 错误消失、下一步可用 |
| F3 | 下一步 → 第 2 步：`StackWizPrevBtn` 在左、`StackWizNextBtn`（此时名称 = `Wizard.ConfirmCreate`）在右；`StackWizNameBox` 消失；预览里「将创建」的值 = `StackWiz.PathPreview` 代入栈名，`profile.yaml` 行的值 = `StackWiz.ManifestValue` 代入 `backend` 与 `StackWiz.RequiresEnvLine` 代入 `BACKEND_ROOT`，「资产模板」的值 = `StackWiz.AssetTemplatesValue` 代入 `rules/backend-rules.md` |
| F4 | 上一步 → 第 1 步输入框都回来；再下一步 → 预览值不变（输入保留） |
| F5 | ★ 确认创建 → `StackWizTitle`、`StackWizPrevBtn`、`StackWizNextBtn` 全部消失；`StackDetailTitle` 上屏且文本 = `p5-smoke-stack`；详情消息条文本 = `StackWiz.CreatedToast` 代入栈名、`WARN`、`StackWiz.CheckWarnNote` 代入 1 |
| F6 | 回读：`GET /api/stacks` 含 `p5-smoke-stack`（`layers = ["backend"]`、`requiresEnv = ["BACKEND_ROOT"]`、`assets` = 1/1/0）；`GET /api/stacks/p5-smoke-stack` 的 `files` 有 3 项；临时发布目录下 `engine-root\profiles\p5-smoke-stack\profile.yaml` 存在 |
| F7 | 第二遍：名 `p5-smoke-stack2`、两层都勾、不填环境变量 → 消息条文本 = `StackWiz.CreatedToast` 代入栈名、`PASS`、`StackWiz.CheckAllGreen`；回读 `assets` = 2/1/0（「全绿」分支） |
| F8 | 重名：再开对话框写 `p5-smoke-stack` 走到确认 → `StackWizErrBar` 上屏，文本 = 用同一请求体直接请求服务端得到的 `error`；对话框仍在（`StackWizTitle` 在档）；改名后可成功 |
| F9 | 关闭：开对话框点 `StackWizCloseBtn` → ★ `StackWizTitle` / `StackWizNextBtn` 消失；服务端栈个数不变 |

**P5-G 不存在、未注册、注册、空、不可用**

| # | 断言 |
|---|------|
| G1 | 已消失的栈（§5.1 夹具）：点那张卡 → `StackDetailMissingText` 文本 = `StackDetail.Missing`；`StackDetailBackToListLink` 名称 = `StackDetail.BackToList`；点它 → `StacksGrid` 上屏且卡里已无该栈名；★ `StackDetailMissingText` 消失 |
| G2 | 引擎目录未注册：删掉引擎目录的注册项后进 `react-vite-web` 详情 → `StackDetailNotRegisteredText` 文本 = `StackDetail.NotRegistered`；`StackDetailRegisterBtn` 名称 = `StackDetail.RegisterNow`；`StackDetailFileTree` 不在档；`StackDetailPickFileText` 文本 = `StackDetail.PickFile` |
| G3 | ★ 点 `StackDetailRegisterBtn` → `StackDetailFileTree` 上屏；`StackDetailNotRegisteredText`、`StackDetailRegisterBtn`、`StackDetailPickFileText` 消失；消息条文本 = `StackDetail.Registered`；回读：`GET /api/stacks` 的 `engine.projectId` 非空，`GET /api/projects` 里引擎目录那条的备注 = `StackDetail.EngineNote` |
| G4 | 空态：换成没有 `profiles` 的引擎根后切走再切回技术栈页 → `StacksStateText` 文本 = `PageStacks.Empty`；`StacksGrid` 不在档；`StacksNewBtn` 仍在 |
| G5 | 不可用：删 `package.json` 并改一次设置后切走再切回 → `StacksStateText` 文本 = 直接请求 `GET /api/stacks` 得到的 `error`；`StacksSettingsLink` 名称 = `PageStacks.CheckEngineSettings`；点它 → `SettingsEngineBox` 上屏，★ `StacksStateText` 消失 |
| G6 | 同一状态下进添加页向导第 2 步 → `AddWizCatalogEmptyText` 文本 = `AddWiz.CatalogEmpty` 代入「`：` + `AddWiz.CatalogFailed` 代入直接请求 `GET /api/engine/catalog` 得到的 `error`」 |
| G7 | 还原：`PUT /api/settings { engineRoot: null }` 后 `GET /api/stacks` 恢复 200 |

**P5-H 想法文件导入**（主路径：UIA 驱动真实的系统文件选择对话框——它由壳进程承载，是本进程的另一个顶层窗口；定位与写入方式**未实证**，实施者先在本机试通。试不通就整段降级为「不覆盖」，如实登记，改由 §5.5 的真实输入复验承担）

夹具（驱动写在 `<tmp>\p5-idea\`）。前七个文件照搬 `engine/gui/test/idea-import.test.js` 的用例，行号见末列：

| 文件 | 内容 | 期望 | 用例来源 |
|------|------|------|----------|
| `realtime-board.md` | 首行 `# Realtime Whiteboard`，下一行 `需求正文` | 想法为空 → 直接填入；项目名、显示名均为空 → 被建议为 `realtime-whiteboard` / `Realtime Whiteboard` | `:64-65` |
| `whiteboard-req.md` | 首行 `# 实时白板需求文档`，下一行 `正文` | 标题转不出合法名 → 项目名落回文件名 `whiteboard-req`；显示名仍取标题原文 `实时白板需求文档` | `:69-70` |
| `my-idea.txt` | `正文没有标题` | 只建议项目名 `my-idea`；显示名不动 | `:77-78` |
| `需求文档.md` | `只有正文` | 不建议任何字段，`AddWiz.Suggested` 不出现 | `:82-83` |
| `doc.pdf` | `x` | 错误消息 = `AddWiz.FileTypeUnsupported`，想法框不变 | `:17-19` |
| `big.md` | 1 048 577 个字节的 `x` | 错误消息 = `AddWiz.FileTooLarge` 代入 `1.0`，想法框不变（恰好 1 048 576 字节则放行，不测） | `:26-29` |
| `blank.txt` | 4 个字节：空格、回车、换行、制表符 | 错误消息 = `AddWiz.FileEmpty`，想法框不变 | `:35` |
| `bom-only.txt` | 只有 3 个字节的 UTF-8 BOM | 错误消息 = `AddWiz.FileEmpty`。这一条 JS 用例里没有，是平移专属的回归面：.NET 的 `Trim()` 不去 BOM，照抄会把它当成「有内容」 | 无（原生新增） |

| # | 断言 |
|---|------|
| H1 | 想法为空、项目名与显示名都空时导入 `realtime-board.md` → `AddWizIdeaBox` 值 = 文件内容裁剪后；`AddWizNameBox` = `realtime-whiteboard`、`AddWizTitleBox` = `Realtime Whiteboard`；消息条文本 = `AddWiz.Imported` 与 `AddWiz.Suggested`（代入「`AddWiz.ProjectName`、`Wizard.DisplayName`」）两句逐字、中间一个换行 |
| H2 | 想法已有内容时再导入 `my-idea.txt` → 确认对话框出现（「本进程全部顶层窗口」域；P2 `ConfirmDialog` 的多选形态）：`ConfirmTitle` 文本 = `AddWiz.ImportTitle`，`ConfirmMessage` 文本 = `AddWiz.ImportConfirm` 代入「`my-idea.txt`、6、现有想法裁剪后的字数」；`ConfirmChoices` 下有三枚按钮，名称依次是替换、追加、取消 |
| H3 | 选「追加」→ ★ 对话框消失；想法框值 = 原文裁剪后 + 两个换行 + `正文没有标题`；`AddWizNameBox` 没被改动；消息条文本 = `AddWiz.Imported` 一句，不含 `AddWiz.Suggested` |
| H4 | 选「取消」→ ★ 对话框消失；想法框值不变 |
| H5 | 选「替换」→ ★ 对话框消失；想法框只剩 `正文没有标题` |
| H6 | 在一个新打开的添加页上（点返回链接再点加号）、项目名与显示名都空时导入 `whiteboard-req.md` → `AddWizNameBox` = `whiteboard-req`、`AddWizTitleBox` = `实时白板需求文档` |
| H7 | 同样新开添加页，导入 `需求文档.md` → 想法框 = `只有正文`；两个输入框都不动，消息条里没有 `AddWiz.Suggested` |
| H8 | 四个错误文件（`doc.pdf`、`big.md`、`blank.txt`、`bom-only.txt`）依次导入 → 各自给出对应消息；想法框与两个输入框四次都不变 |
| H9 | ★ 文件对话框里点取消 → 文件对话框消失；没有任何消息，想法框不变 |

### 5.4 反向验证（README「冒烟断言的边界」；每条都要「拿破坏后的构建跑同一驱动，必须恰好失败在新增项上」）

至少做下面七组，逐组记入实施记录（破坏方式 → 失败的断言编号 → 恢复后全过）：

| 组 | 破坏 | 应恰好失败在 |
|----|------|--------------|
| 1 | 把添加页默认模式改回「接入已有项目」 | D2、D3（D3 因向导不在屏上而取不到值；D3 失败后驱动补点一次 `AddModeWizardBtn` 再往下走，后面的断言照常能跑到） |
| 2 | 新建栈创建成功后不调 `Hide()` | F5 的消失断言、F9（P1 同类缺陷的回归面） |
| 3 | 注册引擎目录成功后不重拉清单 | G3（文件树不出现、未注册提示不消失） |
| 4 | 创建位置输入框不接 `settings.defaultParentDirEffective`（预填留空） | D3；同时守卫应当拦住、没有向 `D:\Project` 写任何东西（跑完查 `D:\Project` 下没有本期名字的目录） |
| 5 | `IdeaImport` 的空白集漏掉 `\uFEFF`（照抄 .NET `Trim()`） | H8 里 `bom-only.txt` 那一次（被当成有内容，不报 `AddWiz.FileEmpty`） |
| 6 | 新建栈向导的页脚条件抄成 Vue 的 `step < 3` | F3（第 2 步的右钮仍是「下一步 →」，不是「确认创建」） |
| 7 | 栈详情页不接 `MarkdownView` 的 `LinkRequested`（或接了不调 `DocLinks.Resolve`） | C13（正文不换、树里没有成为当前的那一项）；C14、C15（没有消息）——这三条若因链接在 UIA 里点不到而降级，本组随之不做并登记 |

### 5.5 UIA 之外的真实输入复验清单（隔离实例；每次点击前核对目标窗口在前台且位于点击点最上层）

1. 孵化向导：真实键盘在项目名框打字，错误提示随输入出现与消失；回车进第 2 步；想法框里回车换行；把窗口拉窄到 900 以下看模式卡折行、860 以下看两列折行。
2. 文件导入：真实鼠标点「导入文件」→ 系统文件选择对话框弹出、只列三种扩展名 → 选 `.md` → 想法框被填入；再导入一次 → 三选对话框；分别验证替换、追加、Esc 取消。
3. 新建技术栈对话框：Esc 关闭、✕ 关闭、回车下一步；点对话框外的遮罩**不**关闭（§4.3 登记的差异；口径见 R-P5-19，总览 D-WN-19.4 也把这一条列进了 P5 的真实输入清单）。
4. 栈详情：点 `profile.yaml` 看到服务端短句；真实滚轮在长文件里滚动，内层滚到底后链到外层（P3 的面，P5 复验栈详情这一处）。
5. 复制 profile 路径后粘贴到记事板核对。
6. 明暗两种主题下看栈卡芯片、步骤胶囊、文件树选中态、引导面板。
7. 栈详情正文里的链接（C13–C15 的真实输入版）：在 `go-vue3` 的 `skills/stack-specs/SKILL.md` 里用真实鼠标点一个链接，目标文件在同一个面板里打开、树里那一项成为当前；在 `p5-smoke-links` 里点 `out` 与 `yaml` 两个链接，分别看到「链接越出项目根」与「非 Markdown 文档，未打开」两条消息，正文不变。

### 5.6 如实登记的不覆盖项

| 项 | 原因 |
|----|------|
| 复制 profile 路径的结果 | 断言剪贴板要读写系统剪贴板，会覆盖用户正在用的内容；归 §5.5 与 §6 的人工项 |
| `parseOk: false` 的界面行 | 服务端当前产生不出这个形态（§3.2） |
| 加载态 | 本机请求是瞬态，UIA 抓不稳 |
| 非 `.md` 文件的保存 | 读取端点先拦了，进不了编辑态 |
| `manifest: null` 的详情 DTO 解析 | 这种目录不进清单，界面上没有入口能点到它 |
| 栈详情的引擎不可用态（`StackDetailSettingsLink`） | 列表页此时已经失败、点不到卡片；只有语言切换重建才进得去，UIA 驱动不稳。界面按 §4.9 实现，归 §6 的人工项 |
| EN 下的全部断言 | 冒烟期望值应同时备好两种语言的串（各读一份串表），但隔离实例跑的是系统语言；英文界面靠 §6 的双语条目 |
| 文件大小恰好等于 1MB 的放行 | 边界值属于纯函数验收（§4.7 的 8 组用例已含），不在界面上重复 |
| 链接指到本栈目录之外、但在引擎仓白名单里的 `.md`（树里不高亮、正文照常显示） | 与 C13 走的是同一条代码路径（`DocLinks.Resolve` → 打开），差别只在树里有没有那一项；要构造得往随发栈资产里写越出本栈目录的链接，不值得。归 §6 的人工项 |
| 栈详情页的链接点击，若 P3 探明的结论是 UIA 里点不到 `Hyperlink` | C13–C15 整体降为不覆盖，由 §5.5 第 7 项承担；实施记录里写明 |

---

## 6. 真机验收清单（给独立验收员）

**前置（逐条做到再开始，缺一条结果作废）**

1. 用隔离实例：临时发布目录（`%LOCALAPPDATA%\Temp` 下）、端口 47790–47796 之一、独立 Mutex 名、隔离的 `USERPROFILE` / `HOME` / `TEMP`。不碰 47730 与 47798，不向标准发布目录发布。
2. **开工第一步——把「新建项目默认位置」指到临时目录**（例如 `%LOCALAPPDATA%\Temp\p5-accept\projects`，先建好这个目录）。**原因**：全新用户的缺省值是 `D:\Project`，那是用户真实的项目目录；孵化向导一按「确认创建」就会往那里写。两个时机都要做：
   - 首启向导第 ② 步「项目创建位置」的「默认创建位置」输入框预填的就是 `D:\Project`——**先改成临时目录再点「完成」**（点完成时框里是什么就存成什么）。
   - 如果已经点过完成：到设置页「新建项目默认位置」改成临时目录，点「保存」，确认「当前生效」一行显示的是临时目录。
   - 之后每次进孵化向导，先看「创建位置」一栏是不是临时目录；不是就停，不要点「确认创建」。
3. 全程记下自己启动的进程 PID，只按 PID 结束。
4. 开工前看一眼 `D:\Project` 下有哪些目录，收尾时对照——不应多出任何东西。

每条的判定标准都写成「看到什么算过」。A–K 共 71 条。

**A. 导航（5 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| A1 | 启动后看顶部页签 | 四个页签，次序：项目、技术栈、设置、关于 |
| A2 | 点「技术栈」 | 进入技术栈列表；窗口标题变为「技术栈 — engine 工作台」；右下角没有悬浮加号 |
| A3 | 再点「项目」 | 回项目列表；悬浮加号回来 |
| A4 | 进任一栈详情，看「技术栈」页签 | 它保持高亮；此时点它回到技术栈列表 |
| A5 | 把窗口拉到很宽和很窄 | 列表内容铺满窗口宽度，两侧留白大致相等，内容不整体偏右；窄到放不下两张卡时变成一列，卡片左对齐 |

**B. 技术栈列表（6 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| B1 | 看头行 | 左边「技术栈」，紧跟一行小字「· 引擎 1.0.4」（版本号是实际值，不是 `{n1}` 或空白）；最右端有强调色按钮「+ 新建技术栈」 |
| B2 | 数卡片 | 卡片个数等于引擎里的技术栈个数（随发闭包是 4：`go-vue3`、`node-nestjs-mongo`、`react-vite-web`、`vue3-engine`，按名字排序） |
| B3 | 看 `go-vue3` 卡 | 标题 `go-vue3`，后面小字是它的显示名；三枚芯片：「backend」「frontend」「env 2」「规则 2 · 技能 1 · 代理 2」；下方「暂无项目使用」 |
| B4 | 鼠标悬停资产计数芯片 | 提示「rules/skills/agents 资产数」 |
| B5 | 悬停卡片 | 卡片描边变强调色；提示「进入技术栈详情」 |
| B6 | 只用键盘：Tab 到一张卡按回车 | 进入该栈详情 |

**C. 栈详情（10 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| C1 | 点 `go-vue3` 卡 | 页头：返回链接「← 技术栈列表」；标题 `go-vue3` + 小字显示名；右侧「复制 profile 路径」；芯片与卡上相同；「暂无项目使用——到项目详情页激活区勾选本栈。」；窗口标题「go-vue3 — 技术栈 — engine 工作台」 |
| C2 | 引擎目录还没注册时（全新隔离实例就是）进栈详情 | 「资产文件」分区左侧：「引擎目录未注册到工作台——栈文件查看/编辑需经引擎目录注册项。」+ 按钮「立即注册」；右侧「左侧选择资产文件查看（rules / skills / profile.yaml）」；没有文件列表 |
| C3 | 点「立即注册」 | 按钮先变成禁用的「注册中…」；随后文件列表出现、上面两句和按钮都不见了；顶部出现「引擎目录已注册——栈文件可查看/编辑」，约 4 秒后自动收起 |
| C4 | 看文件列表 | 分四组，组名与次序：`agents`（2 个）、`profile`（1 个）、`rules`（2 个）、`skills`（8 个）；共 13 行，显示文件名，悬停能看到完整路径 |
| C5 | 还没选文件时看右栏 | 「选一个文件开始」「rules / skills / profile.yaml 都可以看，也能直接编辑」，下面一排小按钮：`backend-orchestrator.md`、`profile.yaml`、`backend-rules.md`、`SKILL.md` |
| C6 | 点 `rules` 组里的 `backend-rules.md` | 引导消失；该行呈选中态；右侧渲染出文档，一级标题是「Go 后端规则（backend-rules）」，有表格与代码块，文字可选中 |
| C7 | 点「编辑」 | 出现等宽字体编辑框，内容是 Markdown 原文；按钮变成「保存」「取消」 |
| C8 | 在末尾加一行，点「保存」 | 按钮先显示「保存中…」并禁用；随后编辑框消失、文档重新渲染且能看到新加的那行；出现「已保存」。**然后把这一行删掉再保存一次，还原文件** |
| C9 | 点「编辑」，改一个字，点「取消」 | 弹出「放弃修改」的确认（正文「放弃未保存的修改？」，按钮「取消」「放弃」）；选放弃 → 编辑框消失，文档是未改的内容；再试一次选取消 → 留在编辑态，修改还在 |
| C10 | 点 `skills` 组里的 `SKILL.md`，再点正文表格第一行的 `backend-01-architecture.md` 链接 | 右栏换成目标文件（一级标题「backend-01 — 分层架构（Go）」）；左侧 `backend-01-architecture.md` 那一行呈选中态；没有跳到别的页面，也没有打开浏览器或外部程序 |

**D. 栈详情的边界（4 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| D1 | 点 `profile.yaml` | 右栏显示「仅支持 .md 文档」；没有「编辑」按钮 |
| D2 | 停在技术栈列表页，用资源管理器删掉临时发布目录里其中一个栈的目录（只删副本），再点那张还显示着的卡 | 显示「技术栈不存在——可能已被移除。」和「回技术栈列表」；点它回到列表，列表里已没有这个栈 |
| D3 | 在 `go-vue3` 详情点「复制 profile 路径」，再粘贴到记事板 | 粘贴出 `<发布目录>\engine-root\profiles\go-vue3`，末尾没有多余的反斜杠；出现过「路径已复制」 |
| D4 | 事先用 E 段的向导再建一个栈 `accept-links`（环境变量可以不填），用记事本在临时发布目录里它的 `profiles\accept-links\skills\stack-specs\SKILL.md` 末尾加两行 `[out](../../../../../no-such.md)` 与 `[yaml](../../profile.yaml)`（只改副本）。进它的详情，点 `SKILL.md`，依次点这两个链接 | 点 `out` → 顶部出现红字「链接越出项目根：../../../../../no-such.md」，要手动关；点 `yaml` → 出现「非 Markdown 文档，未打开：profiles/accept-links/profile.yaml」，约 4 秒后自动收起；两次右栏都还是 `SKILL.md` 的正文 |

**E. 新建技术栈向导（9 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| E1 | 列表页点「+ 新建技术栈」 | 弹出对话框，标题「新建技术栈」，右上角有 ✕；步骤「① 信息」「② 预览确认」，第一个高亮；第 1 步没有「← 上一步」；「下一步 →」是灰的（栈名为空）；`backend` 已勾选 |
| E2 | 栈名填 `Bad_Name` | 下方红字「需 ^[a-z][a-z0-9-]{1,31}$」；下一步仍是灰的 |
| E3 | 栈名改成 `accept-stack`，环境变量填 `back-end` | 栈名红字消失；环境变量下方出现「每项需 ^[A-Z][A-Z0-9_]*$」；下一步仍是灰的 |
| E4 | 环境变量改成 `BACKEND_ROOT`，按回车 | 红字消失，进入第 2 步；「← 上一步」在左、「确认创建」在右 |
| E5 | 看预览 | 五行：「将创建」→ `…/profiles/accept-stack/`；`profile.yaml` → `type=techstack · layers=[backend] · requires_env=[BACKEND_ROOT]`；「资产模板」→ `rules/backend-rules.md + skills/stack-specs/SKILL.md`；「模板措辞」「不激活」两行文字与 §2.7 一致 |
| E6 | 点「确认创建」 | 按钮变「创建中…」并禁用；对话框消失；直达 `accept-stack` 详情；顶部出现「已创建 accept-stack · check WARN（1 WARN：requires_env 到项目侧按 E-07 补）」 |
| E7 | 回技术栈列表 | 多了 `accept-stack` 卡：芯片「backend」「env 1」「规则 1 · 技能 1 · 代理 0」 |
| E8 | 再开向导，栈名仍填 `accept-stack`，走到确认 | 对话框不关，页脚上方出现红字「E-STK-1 已存在：…」；把名字改成别的就能创建 |
| E9 | 开向导后按 Esc；再开后点 ✕；再开后点对话框外的遮罩 | 前两种都关闭对话框，列表里没有多出栈；点遮罩那一次对话框不关、仍在第 1 步（口径见 R-P5-19） |

**F. 添加页双模式（5 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| F1 | 项目列表点右下角加号 | 页题「添加项目」下面有一句「把已有的引擎项目仓接入工作台，或从一个想法直接孵化新仓。」；两张并排的卡片「接入已有项目」「从想法新建」，各带图标和一句说明 |
| F2 | 直接看下方 | **选中的是「从想法新建」**（强调色描边），下方是孵化向导第 1 步 |
| F3 | 点「接入已有项目」 | 选中态换过去；下方变成原来的表单（项目文件夹路径、备注、添加项目） |
| F4 | 在向导里填个项目名，切到「接入已有项目」再切回来 | 选区跟着变；回来后刚才填的项目名还在 |
| F5 | 把窗口拉窄 | 两张模式卡上下排列；项目名与显示名两栏也上下排列；没有横向滚动条 |

**G. 孵化向导全链路（10 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| G1 | 看第 1 步 | 步骤「① 基本信息」「② 选技术栈」「③ 预览确认」；字段：项目名、显示名（并排）、创建位置、想法描述（右上角「导入文件」）、注册备注；创建位置已预填成前置第 2 步设的临时目录；栈名为空时下一步是灰的 |
| G2 | 项目名填 `Bad Name` | 红字「需 ^[a-z][a-z0-9-]{1,31}$（小写字母开头，2-32 位）」；改成 `accept-app` 后消失，下一步可点 |
| G3 | 想法描述填两句，备注填 `验收备注`，点「下一步 →」 | 第 2 步：说明是一段连续文字（中间没有断行和缩进）；下面每行一个复选框：栈名 + 小字「<显示名> · 引擎随发」 |
| G4 | 勾 `react-vite-web`，点下一步 | 第 3 步五行：「将创建」→ `<创建位置>\accept-app`；「骨架」→ `.claude/ · profiles/accept-app/（…）· CLAUDE.md · git init`；「将激活」→「业务 accept-app，技术栈 react-vite-web」；「将注册」→「工作台（备注：验收备注），落地即可复制 /design 开跑」；「引擎目录」→「不驻留任何业务文件（独立仓直建）」 |
| G5 | 点「← 上一步」 | 回到第 2 步，勾选还在；再下一步预览不变 |
| G6 | 点「确认创建」 | 按钮变「创建中…」；随后跳到新项目的详情页，标题是「验收备注」；顶部出现「已创建并激活：<创建位置>\accept-app」 |
| G7 | 到临时目录里看 `accept-app` | 有 `.git` 目录；有 `profiles\accept-app\profile.yaml`、`CLAUDE.md`、`workspace\INDEX.md`、`workspace\00-architecture\idea.md`（内容是刚才填的两句）；有 `.claude\.profile-mounts.json` |
| G8 | 打开 `.claude\.profile-mounts.json` | `"active": "accept-app"`，`"stacks": ["react-vite-web"]` |
| G9 | 回项目列表 | 有「验收备注」这张卡，显示激活 `accept-app`；技术栈页 `react-vite-web` 卡上出现「使用：」和「验收备注」链接，点它进这个项目的详情 |
| G10 | 再孵化一个不勾任何栈的项目 `accept-skel` | 跳详情，提示「已创建（纯骨架）：…」；详情页显示未激活；`.claude\.profile-mounts.json` 不存在或没有激活记录 |

**H. 想法文件导入（9 条）**

事先在临时目录准备 §5.3 P5-H 的 8 个文件。导入会弹系统的文件选择对话框；`doc.pdf` 要把对话框的文件类型筛选改成「所有文件」才选得到。

| # | 操作 | 通过标准 |
|---|------|----------|
| H1 | 新开添加页（项目名、显示名、想法都空），点「导入文件」，选 `realtime-board.md` | 系统文件对话框弹出；选后想法框是文件内容；项目名自动变成 `realtime-whiteboard`、显示名变成 `Realtime Whiteboard`；提示「已导入 realtime-board.md（N 字）→ 已填入想法描述」和「已按导入内容建议项目名、显示名——可修改」 |
| H2 | 手工把项目名改成别的，再导入 `my-idea.txt` | 弹出标题「导入文件」的三选对话框，三行说明里的三个数对得上；选「追加到末尾」后想法框 = 原内容 + 空一行 + `正文没有标题`；项目名没被改动；显示名也不变；也没有再出现「已按导入内容建议」 |
| H3 | 再导入一次，选「替换现有内容」 | 想法框只剩新内容 |
| H4 | 再导入一次，按 Esc | 对话框关闭，想法框一个字没变 |
| H5 | 依次导入 `doc.pdf`、`big.md`、`blank.txt`、`bom-only.txt` | 四条提示分别是「仅支持 .md / .markdown / .txt 文本文件」「文件超过 1MB 上限（约 1.0MB）——请删减后再导入」「文件内容为空——没有可导入的文字」「文件内容为空——没有可导入的文字」；想法框四次都不变 |
| H6 | 文件对话框里点取消 | 什么都不发生，没有提示 |
| H7 | 新开添加页，导入 `whiteboard-req.md`（首行是中文标题） | 想法框被填入；项目名变成 `whiteboard-req`（取自文件名）；显示名变成标题原文 `实时白板需求文档` |
| H8 | 新开添加页，导入 `需求文档.md`（文件名和内容都转不出合法项目名） | 想法框被填入；项目名、显示名都没动，也没有「已按导入内容建议」的提示 |
| H9 | 回到 H1 的那个添加页（或重做一遍 H1），走完向导 | 新仓的 `workspace\00-architecture\idea.md` 内容就是导入的文件内容 |

**I. 失败与不可用（6 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| I1 | 孵化时项目名填一个已经用过的名字（如 `accept-app`） | 停在第 3 步，页脚上方红字「E-WIZ-1 目标目录已存在且非空：…」；没有跳走；改名后能成功 |
| I2 | 创建位置填一个不存在的目录，走到确认 | 红字「E-WIZ-3 父目录不存在或非目录：…」 |
| I3 | 把发布目录里的 `engine-root` 整个复制到临时目录，删掉副本里的 `profiles`；设置页「引擎位置」填这个副本并点「保存」；再切到技术栈页 | 空态一句话「引擎目录暂无技术栈——点右上「+ 新建技术栈」创建第一个。」；「+ 新建技术栈」按钮还在 |
| I4 | 再删掉那份副本里的 `engine\cli\package.json`；**用顶栏的主题钮切换一次主题**（不要点「保存」引擎位置——会被校验拒绝）；再切到技术栈页 | 显示红字「缺少 engine/cli/package.json：…（E-ROOT-3）」和链接「到设置页检查引擎位置」；点链接进设置页；没有「重试」按钮 |
| I5 | 同一状态下进添加页向导第 2 步 | 「引擎目录为空或不可读：引擎目录读取失败：缺少 engine/cli/package.json：…（E-ROOT-3）」 |
| I6 | 设置页「引擎位置」点「恢复自动探测」，再切到技术栈页 | 技术栈页恢复出卡片 |

**J. 双语（4 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| J1 | 设置页切到 English 后逐屏看 | 技术栈列表、栈详情、新建栈对话框、添加页、孵化向导三步全部是英文，没有键名（如 `StackDetail.Back`）或 `{n1}` 原样露出 |
| J2 | 英文下看栈卡 | 芯片「rules 2 · skills 1 · agents 2」「env 2」；「Used by: 」后紧跟链接，冒号后有一个空格 |
| J3 | 英文下走孵化向导到第 3 步 | 「Skeleton」一行是 `.claude/ · profiles/accept-app/ (profile + four knowledge sections …)`——路径里是实际项目名，不是 `{{name}}` |
| J4 | 英文下新建一个不带环境变量的栈 | 提示「Created … · check PASS all green」 |

**K. 收尾（3 条）**

| # | 操作 | 通过标准 |
|---|------|----------|
| K1 | 明暗主题各看一遍技术栈列表、栈详情、两个向导 | 文字都看得清；芯片、步骤胶囊、选中文件行在两种主题下都能分辨；没有刺眼的硬编码颜色 |
| K2 | `%TEMP%\engine-gui-winui.log`（隔离实例的） | 没有「载荷解析失败」「RPC_E_WRONG_THREAD」「列表刷新失败」类失败行 |
| K3 | 对照前置第 4 条 | `D:\Project` 下没有多出任何目录；真实用户目录下的 `.ai-project-engine` 没被改动 |

---

## 7. 风险与未决项

「需拍板」= 本文给了默认值，P5 按默认值实施；被否决时按「回退成本」处理。

| # | 类别 | 内容 | 默认处置 / 回退成本 |
|---|------|------|---------------------|
| R-P5-1 | **隔离安全（高）** | 孵化向导的创建位置缺省是 `D:\Project`（`lib/engine.js:75-79`），首启向导还会把它写进设置（`Views/OnboardingDialog.xaml.cs:158`）。隔离 HOME 管不到它；本轮设计探针因此真的在 `D:\Project` 下建过一个目录（§9.2） | D-P5-14 的四条硬纪律 + §6 前置。**产品侧不改**（真实用户就该落在自己的项目目录）。请主会话把这条写进后续各期的隔离纪律 |
| R-P5-2 | 跨期依赖 | P2 / P3 / P4 的**代码**都还没落地；P2、P3 的**设计**已在本文落笔期间落盘（同目录 `11-design-p2.md`、`12-design-p3.md`），本文 §0.1 的「契约」列已按它们的现行版本对齐：带参导航与 `ProjectNavState`、`StatePanel`、`SectionBox`、`ConfirmDialog` 两种形态、消息条上提 `ShowMsg`、`NativeClipboard.TrySetText`、窗口标题机制、`FileViewPane` 与 `MarkdownView` 的公开面、`DocLinks.Resolve`、`EngineApi.Docs.cs` 的 `GetDocRawAsync` / `SaveDocAsync`、`Common.Saved` / `Common.Edit` 归 P3。P3 已书面回应本文首版对 `FileViewPane` 的四条要求（D-P3-6 第 9 点），结论是无需回改。仍有两件是 P5 自己补的：① 详情页 `Loaded` 里取 `TakePendingNotice()`（P2 只给列表页加了这一行）；② 两个向导的预览表按文本取值（P5 内部件 `KvPanel`，§0.2） | 设计对齐不等于代码已交付，那两份设计也还可能被各自的作者改。P5 开工第一件事仍是逐条核对 §0.1，缺的由 P5 补并在实施记录登记。回退成本低（都是小件），但**开工顺序不能提前** |
| R-P5-3 | 未实证（多数由 P2 / P3 先探明） | UIA：WinUI `TextBox` 能否用 `ValuePattern` 写入、复选框用哪个模式切换（P2 的 R-5）；`MarkdownView` 里的 `Hyperlink` 能否按名称找到并 `Invoke`（P3 设计 §8.4）；系统文件选择对话框能否用 UIA 驱动（只有 P5 用，没人先探）。现有驱动从不往输入框打字、从不勾复选框、不点富文本里的链接 | 前两项 P2、P3 先落地、先见分晓，P5 沿用它们的结论与辅助函数（§5.2），不自己再试一遍；它们若退回真实键盘输入或真实点击，P5 照做。文件对话框那一项由 P5 的实施者在隔离实例上先试通再写断言，试不通就把导入段登记为不覆盖 |
| R-P5-4 | 需拍板 | 添加页默认模式：本文定「从想法新建」（与 Vue 一致），P1 现状是只有「接入已有项目」 | 默认照 Vue。否决的话回退成本=改一个初始值 + 改 D2 断言 |
| R-P5-5 | 需拍板 | 栈文件「取消」编辑是否要确认放弃：本文定要确认（与文档区一致），Vue 的栈详情是静默丢弃 | 默认确认。P3 的 `FileViewPane` 已带开关 `ConfirmDiscard`（P3 设计 D-P3-6）；否决的话 P5 传 `false` 即可，不动 P3 的件，只改 C10 断言与 §6 的 C9 |
| R-P5-6 | 需拍板 | 栈详情的文件清单会列出点目录里的文件。本机的 `profiles/vue3-engine/.mimosa/` 是被 git 忽略的钩子状态目录，但会被整目录拷进发布闭包（`EngineGuiWinUI.csproj:81`），服务端遍历也不排除点目录（`server.js:437-446`）——本轮实测 `vue3-engine` 的 `files` 第一项就是 `.mimosa/hook-state/sess_….json`。干净检出的发布产物里没有它，本机构建的才有 | 默认**不过滤**，与 Vue 现状一致。两个改法都要另行拍板：(a) 客户端滤掉以 `.` 开头的路径段——只改原生；(b) 服务端遍历时跳过点目录——双客户端一致，属后端变更 |
| R-P5-7 | Vue 现状缺口 | `en.mjs:299`（`gui.wiz.skeletonValue`）的占位符写成了 `{{name}}`，代入 `{n1}` 不生效，英文界面会原样显示 `{{name}}` | 原生 en 值改为 `{n1}`（已登记为差异）。**`en.mjs` 本轮不改**（过渡客户端不在改动面内）；请主会话决定是否另行修 |
| R-P5-8 | Vue 现状缺口 | 栈资产里的 `.yaml` / `.json` 在界面上看不了：读取端点只收 `.md`（`lib/docs.js:108`）。影响面：文件树里点 `profile.yaml` 只得到「仅支持 .md 文档」；引导面板的直达按钮里有它；而且 `StackDetail.GuideSub`、`StackDetail.PickFile` 两句文案都说 profile.yaml「可以看，也能直接编辑」 | 默认照 Vue：文案不改、清单与直达按钮不过滤、点了显示服务端短句。根治要后端放行（§8 的可选项），需用户拍板 |
| R-P5-9 | Vue 现状缺口 | (a) Vue 注册引擎目录后不刷新，文件树要重开页面才出现——原生已改成刷新（D-P5-4）。(b) 孵化时项目名与所选栈同名会得到 `E-WIZ-4 激活失败…`，且仓已建、没注册，留下一个半成目录；原生和 Vue 一样只能提示，没有办法清理（没有端点）。(c) Vue 的新建栈向导在预览步要多点一次没有可见变化的「下一步 →」才出现「确认创建」（页脚条件 `step < 3` 抄自三步向导，`StackWizardModal.vue:93`）——原生按两步做（§4.3）。(d) Vue 的栈详情对任何详情错误（含引擎不可用）都显示「技术栈不存在」（`StackDetailView.vue:31-34`）——原生只在 404 时这么显示（§4.9） | (a)(c)(d) 已处置。(b) 如实呈现；要不要在向导里提前拦「项目名 = 栈名」属新增功能，本期不做，请主会话定 |
| R-P5-10 | 引擎行为（如实呈现） | 本轮实测到的三个现象，都不是客户端能改的：① 新建项目时勾两个有同名资产的栈（`react-vite-web` + `vue3-engine`）→ 激活报告是 `activated` 且有 `overrides`，但之后 doctor 报 `FAIL`（D-12「期望挂载缺记录」）；② 零栈孵化的项目 doctor 是 `WARN`（D-14「仓根无引擎清单」）；③ 激活被拒时 `reason` 里写的是业务名，失败项却落在栈上 | 原生不解释、不加工，照服务端给的显示。①② 建议主会话另开引擎侧议题 |
| R-P5-11 | 不可达分支 | `parseOk: false` 服务端当前产生不出（§3.2）；随发闭包下技术栈列表不会为空（空态要靠换引擎根才看得到） | 界面照契约保留解析失败行，冒烟不覆盖、如实登记；空态用 §5.1 的夹具覆盖 |
| R-P5-12 | 并行会话 | 端口 47790–47796 是各会话共用的区间，壳的「探活→复用」会连到别人的服务上。本轮探针期间，隔离设置的 `lang` 被改过一次 `zh-CN`，而唯一写入口是 `PUT /api/settings`（`server.js:404`），我的脚本从不发这个键——来源没查明，时间上只可能是别的进程连到了我的实例。对已记录的载荷形状没有影响，但说明撞端口是真实会发生的 | §5 的 D-P5-14 第 2 条（归属核对）。建议主会话给各会话分配互不相同的端口 |
| R-P5-13 | 文案 | 原生新增 11 条文案没有 Vue 字典来源（§2.10）：10 条是把 Vue 模板 / 脚本里的字面量搬进串表，其中 4 条 Vue 没有英文可搬、en 译是本轮写的（`AddWiz.NamePlaceholder`、`AddWiz.ImportTitle`、`PageAdd.HeadDesc`、`PageAdd.ModeBandLabel`）；1 条兜底人话（`Wizard.CreateFailed`）中英都是本轮写的 | 请用户过目；措辞可改，键名不变 |
| R-P5-14 | 与 overview 的出入 | §0.3 的五点 | 请主会话回写 overview |
| R-P5-15 | 不覆盖 | 剪贴板结果、`parseOk: false`、加载态、栈详情的引擎不可用态、链接指到本栈目录之外的白名单 `.md`、英文界面的自动化断言（§5.6） | 归 §5.5 与 §6 的人工项 |
| R-P5-16 | 未运行 | 本轮没有构建、没有跑两个冒烟脚本、没有启动原生壳。§4 的控件结论来自代码阅读、官方文档与本机字体渲染；§5 的断言是设计，不是跑过的结果。§4.7 的平移验收（8 组用例在 C# 上跑）要等有了 `IdeaImport.cs` 才能做 | 实施期以实跑为准 |
| R-P5-17 | 服务端细节（读码结论，本轮未实测） | §3.6 记了一个服务端细节：栈白名单只在引擎目录里**有栈**时才生效（`server.js:529` 的 `if (catalog.length)`）；引擎目录为空时任意栈名都能过预检，到激活那一步才以 `E-WIZ-4 激活失败…` 报错，而此时仓已经建好（`:536` 在 `:538-546` 之前） | 原生界面的选栈列表来自目录，目录为空就没有可勾的，走不到这条路；只影响直接调端点的调用方。如实登记，不建议本期处理 |
| R-P5-18 | 补漏（如实交代） | 栈资产正文里的相对链接：首版设计没有处理这一块，对齐轮补上（§4.2「正文里的链接」）。随发栈 28 个 `.md` 里有 27 个链接，全部是同目录相对链接；Vue 现状点了没有任何反应。原生靠 P3 的 `MarkdownView.LinkRequested` 与 `DocLinks.Resolve`，策略与 P3 文档分区同一条，不新增串表键 | 界面、断言与验收见 §4.2、§5.3 的 C13–C15、§6 的 C10 / D4。首版因此多了一条「与 Vue 的出入」（第五条）；UIA 里点不到链接时三条断言降为不覆盖（R-P5-3） |
| R-P5-19 | **跨文档口径（已定稿，与本文一致）** | 「点对话框外的遮罩」评审时两边要求相反。本文 v1.1 的 §4.3 写新建栈对话框**不关闭**，依据是原生 `ContentDialog` 没有轻消失（官方 API 页没有这项能力；WinUI 主线仓库的 issue #2122「Add light dismiss option to ContentDialogs」仍是 OPEN，§9.4）。评审时 P2 设计 §4.9 给共享的 `ConfirmDialog` 写的是「Esc / 点遮罩 = 取消」，它的真机验收 #33 要求「点取消 / 按 Esc / 点遮罩，三种都关掉」；P3 设计 D-P3-6 第 7 条照此写；总览 D-WN-16 的 `ConfirmDialog` 契约只写了 Esc 与回车两项。「点遮罩即关」是 Vue 的行为（`ConfirmDialog.vue:31`、`StackWizardModal.vue:50` 的 `@click.self`），原生工程里现有的两个对话框（首启向导、列表页的移除确认 `Views/ProjectListPage.xaml.cs:80-89`）都没有遮罩点击处理（本轮在 `engine/gui-winui` 下检索 `Tapped`、`PointerPressed`、`LightDismiss`，源码里零命中；§10）。点遮罩在真机上是什么表现，本轮没有条件试，依据的是平台文档与这个开着的 issue。**收尾复读时三处都已收口**（各文档的版本与行号见 §9.1）：总览 D-WN-16 与 D-WN-17.8 写明「全应用的对话框都不做点遮罩关闭」，点名适用于本对话框，登记为与 Vue 的差异（它的 R-14；移交清单写明本文这一条可以结案），D-WN-19.4 把「Esc 关、点遮罩不关」列进 P5 的真实输入清单；P2 设计把 §4.9 两种形态改成不关闭、#33 改成两种途径、新增 #33a「点遮罩不关闭」；P3 设计不再把遮罩写进依赖（P3 的 G10 两种定稿都算通过）。 | 没有待办。定稿就是本文一直写的做法：§4.3、§5.5 第 3 项、§6 的 E9 都不用改，实施时照做；本文这一轮只改了 §0.1 对 `ConfirmDialog` 的转述（P2 修订前的「点遮罩 = 取消」已作废）。登记这条是为了留痕：日后若要改成「点遮罩即关」，按总览 R-14 须用户拍板、由 P2 先做可行性验证——要在 `ContentDialog` 的遮罩上自己接点击事件，属于依赖模板内部结构的做法，**未实证**——并让首启向导、移除确认、本文的新建栈对话框一起跟进；本文那时改 §5.5 第 3 项与 §6 的 E9，回退成本是几句话加一条验收。P2 的 #33a 与本文 §5.5 第 3 项能不能自动化是另一回事（UIA 能不能点到遮罩，未实证），总览 D-WN-19.4 也把这一条默认归真实输入 |

---

## 8. 后端变更

**无。** `engine/gui/server.js`、`engine/gui/lib/`、`engine/cli` 本期不改，门禁的后端零变更核对须零条目（D-WN-19.1）。

本轮（设计轮）对当前工作区实跑了这条核对：`git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` → 零条目（退出码 0）。工作区里别的会话对 `engine/gui/public/`、`engine/gui/src/` 的未提交改动不在这条核对的路径内，也不是本文产生的。P5 实施期的同一条核对要在实施记录里再跑一次。

登记两个「端点形状不够用」的地方，本期都在客户端侧按现状处理、不申请变更；若用户拍板要改，再单独立项：

| 项 | 现状 | 若要根治需要动的地方 |
|----|------|----------------------|
| 栈资产里的 `.yaml` / `.json` 看不了（R-P5-8） | `readDoc` 在 `lib/docs.js:108` 只放行 `.md` | 让 `raw=1` 对白名单目录（`profiles/` 等）下的 `.yaml` / `.json` 也返回原文；写侧 `editableInfo` 其实已经认 `.yaml`（`lib/docs.js:95`） |
| 栈详情文件清单含点目录（R-P5-6） | `server.js:437-446` 的遍历不排除以 `.` 开头的条目 | 遍历时跳过点目录（文档树那边已经这么做了，`lib/docs.js:27`） |

---

## 9. 验证记录（本轮实读实跑；未运行项如实列出）

### 9.1 实读

| 面 | 文件 |
|----|------|
| 必读 | `engine/gui-winui/README.md`（全文）、`02-impl-pages.md` §1–§11、`10-design-overview.md`（全文）、`00-roadmap.md`（全文）、`.claude/skills/design/SKILL.md` 与 `d4-interaction.md`；另读了 `engine/design/engine-gui-wizard-import/00-decisions.md`（导入三态的原始口径） |
| 原生 | `MainWindow.xaml(.cs)`、`App.xaml`、`NavigationRegistry.cs`、`PageBase.cs`、`AdaptiveGridLayout.cs`、`WrapLayout.cs`、`ProjectListPage.xaml(.cs)`、`AddProjectPage.xaml(.cs)`、`OnboardingDialog.xaml(.cs)`、`SettingsPage.xaml(.cs)`、`ProjectListViewModel.cs`、`ShellViewModel.cs`、`EngineApi.cs`（全文）、`NativePickers.cs`、`Services.cs`（全文）、`SingleInstance.cs`（全文）、`LocalizationService.cs`、两份 `Resources.json`、`EngineGuiWinUI.csproj`、`tools/smoke-ui/Program.cs`、`SmokeUi.csproj`、`smoke-ui.ps1`、`smoke.ps1`、`check-res-keys.mjs` |
| Vue | `StacksView.vue`、`StackDetailView.vue`、`AddView.vue`、`StackWizardModal.vue`、`WizardSteps.vue`（五个全文）、`ConfirmDialog.vue`、`DocsSection.vue`、`ideaImport.mjs`（全文）、`App.vue`、`store.js`、`router.js`、`api.js`、`i18n.mjs`、`native.js`、`test/idea-import.test.js`（全文）、`lang/zh-CN.mjs`、`lang/en.mjs`（全文）；`styles.css` 只读了相关段 |
| 服务端 | `server.js`（全文通读；落笔前又复核了 `:80-138`、`:184-259`、`:318-412`、`:462-600` 各段）；`lib/stack-scaffold.js`、`scaffold.js`、`docs.js`、`registry.js`、`engine.js`；`engine/cli/lib/core.js` 的 `:1-300`、`:613-642`、`:677-1000`、`:1000-1250`；`engine/cli/lib/i18n.js`；`lang/{zh-CN,en}.js` 的 `srv.*` 行 |
| 其它 | `profiles/*/profile.yaml` 四份、`.gitignore:6`、标准发布目录下 `engine-root/profiles/` 的只读清点 |
| 同期设计（对齐轮） | `10-design-overview.md`（首版通读全文；对齐轮复核 D-WN-13 / 16 / 17 / 19 / 21 与 R-8 / R-9 / R-10 的现行原文）；`11-design-p2.md`（对齐轮读了 §1.5–§1.9、§3.5、§4.9–§4.13、§5.4 与串表里的 `Common.*`、页面标题各行，另按短语重取了本文依赖的几处现行原文）；`12-design-p3.md`（对齐轮读了 D-P3-5、D-P3-6、§5 与 §5.1、§7、§8.1、§14 的「给 P5」）；`13-design-p4.md`、`15-design-p6.md` 只检索了提到 P5 的行，没有通读。那几份在本文收笔时还可能被各自的作者改，所以本文引用它们一律只引节号与成员名 |
| 对齐轮补读的代码 | `server.js` 的 `:198-261`、`:424-463`、`:572-600`；`lib/docs.js:90-125`；`lib/stack-scaffold.js:100-135`；`EngineGuiWinUI.csproj:66-84`（发布闭包那一段）；`profiles/` 下 28 个 `.md` 的链接清点（脚本）；原生 `ServerHost.Log` 的签名（`Infrastructure/ServerHost.cs:21`）；`Views/` 下 14 个文件与既有 55 个 AutomationId 的清点（脚本） |
| 评审修订轮（v1.2）补读 | 为答复评审三条意见重读与补读。**第一次读**（同期设计都还没修订时）的位置：`engine/gui/src/components/ConfirmDialog.vue`（全文 48 行）、`Views/OnboardingDialog.xaml.cs:100-155`、`Views/ProjectListPage.xaml.cs:74-92`、`Infrastructure/LocalizationService.cs:88-94`；`10-design-overview.md` 的 `:251`、`:464`、`:467`；`11-design-p2.md` 的 `:102`、`:373`、`:733-734`、`:741`、`:855`、`:992`；`12-design-p3.md` 的 `:238`、`:473`；`13-design-p4.md` 的 `:136`；`15-design-p6.md` 的 `:30`、`:607`。**收尾复读**（04:53 前后；这几份在本轮期间一直被各自的作者改着，下面的行号是这个时刻的，之后仍可能再动）：`10-design-overview.md` 的 `:196`、`:251`、`:289`、`:340`、`:346`、`:400`、`:464`、`:467`、`:497`、`:498`、`:527` 与文末「修订记录」（`:529-594`）；`11-design-p2.md` 的登记表（`:97-114`）、`navDomains` 行（`:380`）、I-4（`:863`、`:869`）、§4.9（`:734-752`）、R-18（`:1062`）、真机 #33 / #33a（`:1002-1003`）、「修订记录」（`:1248-1289`）；`12-design-p3.md` 的 D-P3-6 第 7 条（`:238`）、P3 的 G10（`:630`）、R-16 / R-17（`:722-723`）、「v1.2：评审三条的核对与处置」（`:906-922`）；`13-design-p4.md` 的登记行与随动两条（`:136-138`）；`15-design-p6.md` 的 D-P6-9 / D-P6-11（`:28`、`:30`）与 §7.1（`:598-604`）。检索命令与输出见 §10 |

### 9.2 事故（如实记录）

设计探针第一版有一条请求故意不带 `parentDir`，想看服务端的缺省行为。服务端把项目落到了平台缺省的 `D:\Project`——那是用户真实的项目目录——建出了 `D:\Project\p5-noparent`（孵化骨架 + `git init`）。发现后核对三件事（出生时间等于探针请求时刻、内容与响应里的 `scaffold` 清单一致、是独立的空仓库）才删除，并复核 `D:\Project` 下最近 30 分钟没有其它变动；之后每一版探针收尾都自动复核一次，全部干净。用户真实注册表与设置未被触碰（探针的服务进程一直用隔离 HOME）。

这件事直接变成了 D-P5-14 与 §6 的前置第 2 条。

### 9.3 隔离实例实测（端口 47790；临时目录 `%LOCALAPPDATA%\Temp\p5-design-probe2-20261211-022707`；引擎闭包手工镜像自 `EngineGuiWinUI.csproj:75-81` 的发布布局，`server.js` 与仓库副本 md5 相同；环境变量 `HOME` / `USERPROFILE` / `TEMP` / `TMP` 全部指向该目录；进程按 PID 结束，结束时端口已释放）

| 请求 | 结果 |
|------|------|
| `GET /api/settings`（全新） | 200；`defaultParentDirEffective: "D:\\Project"`、`source: "auto"`、`onboarded: false` |
| `GET /api/stacks`（全新） | 200；4 个栈（§3.2 表）；`engine.projectId: null` |
| `POST /api/projects`（注册引擎根） | 200；之后 `GET /api/stacks` 的 `engine.projectId` 是该条目 id |
| `GET /api/stacks/go-vue3` | 200；`files` 13 项（§3.3） |
| `GET /api/stacks/does-not-exist` | 404 `技术栈不存在：does-not-exist` |
| `GET /api/stacks/Bad_Name` | 404 `无此路由：GET /api/stacks/Bad_Name` |
| `GET …/doc?path=profiles/go-vue3/profile.yaml`（含 `raw=1`） | **500** `仅支持 .md 文档` |
| `GET …/doc?path=…/rules/nope.md` | **500** `ENOENT: no such file or directory, stat '…'` |
| `GET …/doc`（未注册的项目 id） | 404 `项目不在注册表中` |
| `GET …/doc?path=…/backend-rules.md` / `&raw=1` | 200；`html` / `raw` 两种形态，`editable: true` |
| `POST /api/stacks`（`backend`+`frontend`，`BACKEND_ROOT`） | 200；`check.verdict: WARN`、`summary {10,1,0}`，C-08 告警 |
| `POST /api/stacks`（空分层、无环境变量） | 200；`PASS {11,0,0}`；`files` 三项 |
| `POST /api/stacks` 重名 / 坏名 / 坏分层 / 坏环境变量 / 非 JSON | 400，短句见 §3.5 |
| `POST /api/projects/wizard` 零栈 | 200；`report: null`；`git.initialized: true`；目录含 `.git`、`idea.md` 内容与所填一致 |
| 同上，选 `react-vite-web` / `vue3-engine` / `go-vue3` / `node-nestjs-mongo` | 200；全部 `status: "activated"`；`warns` 依次是 0 / 1 / 2 / 1 条 `E-07` |
| 同上，选两个栈（`react-vite-web` + `vue3-engine`） | 200；`activated`；`overrides` 两项；该项目事后 `doctor` = `FAIL {13,0,1}`（D-12） |
| 同上，选一个资产文件被删的栈 | 200；`status: "refused"`、`verdict: FAIL`；项目已注册、未激活 |
| 同上，项目名与栈同名 | 400 `E-WIZ-4 激活失败：stacks 无效：react-vite-web 与 business 同名（E-CMB-2）`；目录已建、未注册 |
| 同上，坏名 / 坏父目录 / 目标已存在 / 未知栈 | 400，短句见 §3.6 |
| 同上，`parentDir` 给空串（当时设置里的缺省已指向临时目录） | 200；落在设置的缺省目录里 |
| 落盘回读：零栈的 `p5-skel` | `.claude/settings.json` 是 `{"env":{}}`，**没有** `.claude/.profile-mounts.json`；`profiles/p5-skel/workspace/00-architecture/idea.md` 是所填的想法 |
| 落盘回读：激活了的 `p5-react` | `.claude/.profile-mounts.json` 是 `{apiVersion:1, active:"p5-react", stacks:["react-vite-web"], mounts:[{layer,src,dst,mode}], …}`；`.claude/settings.json` 是 `{"env":{"ACTIVE_PROFILE":"p5-react","ACTIVE_STACKS":"react-vite-web"}}` |
| `GET …/profiles`（孵化后的项目） | 激活了的：`activation: {active:"p5-react", stacks:["react-vite-web"]}`；零栈的与被拒的：`activation: {active:"", stacks:[]}` |
| `GET …/history`（孵化后的项目） | 首条 `{ts, action:"wizard", combo, result, summary, detail:{git:{initialized}, mounts:<个数>, warns:<个数>, reason}}`；`result` 是 `activated` 或 `scaffold-only`，零栈时 `combo` 为 `null` |
| `GET /api/overview`（孵化后的行） | 单栈激活的项目 `active` = 项目名、`doctor` = `PASS {14,0,0}`、`engineVersionSource` = `created_with`；零栈与被拒的 `active` 为空串、`doctor` = `WARN {13,1,0}`、`engineVersion` 为 `null` |
| `PUT …/doc`（栈的 `.md`） | 200 `{ path, bytes: 55 }`；回读一致 |
| `PUT …/doc`（白名单外 / 缺 `content`） | 400 `白名单外路径（…）（E-DOC-1）` / `需要 path（相对路径）与 content（字符串）` |
| 引擎根换成没有 `profiles` 的合法闭包 | `GET /api/stacks` 200、`stacks: []`；`GET /api/engine/catalog` 200、`stacks: []` |
| 再删掉 `engine/cli/package.json` 并改一次设置 | `GET /api/stacks`、`GET /api/engine/catalog`、`GET /api/stacks/go-vue3`、`POST /api/projects/wizard`、`POST /api/stacks`、`POST /api/projects`、`GET /api/overview`、`GET …/pipeline` **全部 503**，同一句 `缺少 engine/cli/package.json：…（E-ROOT-3）`；`GET /api/settings` 200（外层 `ok: true`）但 `settings.ok: false`、`settings.error` 是同一句；两个写端点没有留下任何目录 |
| 往 `profiles/` 放一个坏 YAML 的目录 | `GET /api/stacks` 条数不变；`GET /api/stacks/<它>` 200、`manifest: null` |
| `profiles/vue3-engine/.mimosa/hook-state/*.json` 存在时 | `GET /api/stacks/vue3-engine` 的 `files` 第一项是该 json |
| 中文正文走文件发送 | `title`、`idea` 落盘与回读都是正确的 UTF-8（`idea.md` = `# 想法（孵化种子）\n\n# 实时白板\n\n两句话描述：协同编辑与画板导出\n`） |

两个由探针手法造成的假象，已排除、不是服务端问题：经 Git Bash 命令行传中文会被转换成 GBK，导致两次请求的中文显示名落盘成乱码（改用文件传正文后正常）；`jqn` 辅助函数里的正则被 MSYS 当成路径改写，导致一版里几个回读请求打到了空 id 上（下一版已改正）。

### 9.4 字形与模板核对

- 用 WPF `GlyphTypeface` 读 `C:\Windows\Fonts\SegoeIcons.ttf`：字体族名 Segoe Fluent Icons、`GlyphCount` 1638、`CharacterToGlyphMap` 2036 项；把全部码位渲染成带标签的 PNG（`%LOCALAPPDATA%\Temp\p5-design-probe-20261211-022408\icons\`）后目视确认 §4.8 的四个码位。**对齐轮更正**：首版把 2036 写成「字形数」，它其实是字符映射的项数，字形数是 1638；首版还写「这四个都是 Segoe Fluent Icons 才有的」「P1 也已在用 Fluent 专有的码位」，对齐轮用同一办法查了本机的 `C:\Windows\Fonts\segmdl2.ttf`（Segoe MDL2 Assets，`GlyphCount` 1543、字符映射 1833 项、Version 1.86）：E8B7、F4A5、E896、E8BB 四枚与 P1 用的 E706 / E708 在两张字体里**都有**，那两句不成立，§4.8 已改。
- `gh api` 读取 `microsoft/microsoft-ui-xaml` 仓库 main 分支的 `controls/dev/CommonStyles/ContentDialog_themeresources.xaml`（20018 字节）：`FontIcon` / `SymbolIcon` / `<Path` / `ChromeClose` 零命中；按钮列 `PrimaryColumn` → `SecondaryColumn` → `CloseColumn`。
- WebFetch MS Learn 的 `ContentDialog` API 页（windows-app-sdk-1.8）：ESC 属于 Cancel 动作、结果为 `None`；页面没有提到任何自带的 ✕。
- **v1.2 为答复评审又查了两处，结论是原生 `ContentDialog` 没有轻消失（R-P5-19 的依据）**：① 同一个 API 页（`view=windows-app-sdk-1.8`）重取并列出全部属性、方法、事件——没有任何一项的名字或说明提到 light dismiss、点遮罩或点对话框外部；原文「If the user presses ESC, the system back arrow, or Gamepad B, the result of this method will be `None`.」② `gh issue view 2122 --repo microsoft/microsoft-ui-xaml`：`title: Proposal: Add light dismiss option to ContentDialogs`、`state: OPEN`（加 `--json` 取到 `createdAt` 2020-03-17、`updatedAt` 2020-04-02、24 条评论、`closedAt: null`）；正文写明现在要做轻消失的开发者「need to either make use of implementation details or re-build the entire dialog using other controls」。

### 9.5 未运行（如实）

`dotnet build`、`tools/smoke.ps1`、`tools/smoke-ui.ps1`、gui 的 `npm test` 与 `vite build`、`node engine/gui-winui/tools/check-res-keys.mjs`（本期键还没加，跑了也只说明现状）、任何原生壳的启动与界面操作、§5.3 的任何一条断言、UIA 的几项能力（往输入框写值、勾复选框、点富文本里的链接、驱动系统文件对话框、读页签选中态，R-P5-3）、§4.7 的平移验收（要有 `IdeaImport.cs` 才能跑）。本文是设计轮，没有改代码，所以没有跑。

### 9.6 串表逐字比对与引用回核（文档落笔后跑的脚本）

两个脚本放在临时目录（`%LOCALAPPDATA%\Temp\p5-design-revcheck-20261211\verify.mjs` 与 `structure.mjs`；另有两个小的：`linecheck.mjs` 按「行号 + 应包含的子串」核对 §9.1 与 §10 里引同期设计的那几十行，`count-ranges.mjs` 数改动行上的引用条数），不进仓库，收尾时随临时目录一起删除。它们的输入只有本文、两份 Vue 字典、被引用的源文件、P2 / P3 的设计稿和原生串表，不改任何东西。

命令：`node %LOCALAPPDATA%\Temp\p5-design-revcheck-20261211\verify.mjs`、`node …\structure.mjs`。

**方法先交代清楚**：首版那一对脚本（带一份 445 条「文件 + 行区间 + 应包含子串」的手写清单）已经随当时的临时目录一起删掉了；对齐轮（v1.1）重建了一对，做法不一样——引用的内容核对不再靠手写清单，改成「自动匹配 + 人工过目」两步；v1.1 收尾时那两个也随临时目录删掉了，评审修订轮（v1.2）用同一做法再重建一对。所以下面的数字与首版记录过的数字不可比，都是 v1.2 改完之后跑出来的，以这一节为准。

| 检查 | 做法 | 结果 |
|------|------|------|
| 串表值逐字 | 解析 §2.2–§2.9 的表，把每行的 zh / en 值与 `zh-CN.mjs` / `en.mjs` 同名键的值做全等比较（表里写的 `\n` 按换行还原后再比）；核对「来源」列的行号就是该键在两份字典里的真实行；核对占位符集合一致 | `rows=121 dictSourced=110 literal/authored=11 anomalies=0`。110 条字典来源的值**全部逐字一致**；唯一的不一致是登记在案的 `AddWiz.SkeletonValue` en 占位符（`{{name}}` → `{n1}`，§2.11 #1）。各表行数与标题一致：1 / 14 / 19 / 6 / 30 / 47 / 4；§2.10 清单的 11 条与表里的原生新增是同一个集合 |
| 漏搬检查 | 字典里 `gui.stacks.*`、`gui.stackDetail.*`、`gui.wiz.*`、`gui.add.*` 四个前缀下的键逐个找去处：在 §2 的表里、是 P1 既有键（对应的原生键在原生串表里实存）、或是本文明说「未搬」的 | 共 113 个键：107 个在表里（另有 3 行取自 `gui.app.*`），4 个是 P1 既有键（`gui.add.modeManualTitle`、`gui.add.modeManualDesc`、`gui.wiz.prev`、`gui.wiz.next`），2 个明说未搬（`gui.stackDetail.usedByCount`、`gui.wiz.pickParentTitle`），没有下落不明的。正文引用的 `gui.*` 键里只有 `gui.app.navStacks` 不在字典里——§0.3 #1 说的就是它 |
| 字面量来源 | 把 §2 里标了「模板字面量 / 脚本字面量 / 硬编码」的 10 行所指的源文件行取出来，在其中找表里 zh 值的片段 | 9 行自动对上；剩下 1 行（`StackWiz.PathPreview` ← `StackWizardModal.vue:81`）目视对上——源行是 `…/profiles/{{ name }}/`，表里写成 `…/profiles/{n1}/` |
| `path:line` 范围 | 抽出全文所有「文件:行」引用；不带文件名的 `:行号` 按 §0 的约定归到「同行、表标题或上文点名的文件」，端点小节里没有点名的归 `server.js`；核对行号不超过文件行数、区间首尾不倒置 | `occurrences=487 distinct(file+range)=392 unresolved=0 outOfRange=0`，没有解析不到的文件 |
| 引用内容 | 两步。自动：同一行的标识符、原生键对应的 Vue 键与字典值、6 个字以上的中文片段，出现在被引用的行区间里就算对上。人工：其余的逐条把被引用的源码行打印出来，对着本文的陈述看 | 自动对上 298 条；其余 189 条人工看完，行号与陈述一致（其中 v1.2 为答复评审改动的行上共 87 处引用：63 条自动对上、24 条人工看过，看的就是评审答复里引的那些行；落在 v1.1 就有的行上的 165 条，本轮用重建的脚本重新列了一遍，逐条又看过）。人工过目中改正了正文：`WizardSteps.vue:45-49` → `:43-50`（「取消不动」在 `:50` 那一行）；§4.8 关于图标字体的两句话（§9.4）。另有 20 处不带文件名的 `:行号` 按约定读得通、但容易被读岔（同一行或上一行还点了别的文件），改成了带文件名的写法（`server.js:538-546` 起的一串、`WizardSteps.vue:75-83` 起的一串等） |
| 跨期键 | 正文用到的 147 个串表键逐个找归属：本文 §2 新增、P1 既有串表、P2 设计、P3 设计 | 没有无主的键。其中 `PageDetail.NavDomains` 不是 P5 用的键，只是 §9.1 与 §10 把评审第 2 条当讨论对象时提到了它（它归 P4 入表，总览 D-WN-14.2）。只在 P2 设计里出现的有 2 个（`PageAdd.WindowTitle`、`PageDetail.WindowTitle`），只在 P3 设计里出现的有 7 个（`Common.Saved`、`Common.Edit`、`Docs.DiscardTitle` / `DiscardMsg` / `DiscardBtn`、`Docs.LinkEscapes`、`Docs.NotMarkdown`）——都是本文依赖的前期交付，P5 开工时要逐个确认已落地（§0.1） |
| AutomationId | 正文里像 Id 的记号逐个找去处：§4.11 的清单、P1 源码里已有的、或本文明说不是 Id 的 | 99 个里 93 个在 §4.11 的清单里（其中 16 个是 P3 的 `FileViewPane` 带前缀出现的，本期新增是 77 个），4 个是 P1 既有（`AddBackLink`、`AddTitle`、`AddRootBox`、`AddFab`），2 个不是 Id（`StackDetailFile` 是前缀值、`StackDetailFileTreeSection` 明说不出现）。清单里的 Id 正文都用到了；与 P1 既有的 55 个 Id（XAML 里 `AutomationProperties.AutomationId` 的去重计数）没有重名 |
| 结构（`structure.mjs`） | 表格列数与分隔行、代码围栏成对、§6 各段条数与标称、§5.3 断言编号连续且全文引用都找得到、`§x.y` 节号都有标题、`D-P5-n` / `R-P5-n` 都有定义、几处计数声明互相吻合 | 70 个表格 768 行零问题；围栏成对；§6 共 11 段 71 条，与标称一致；§5.3 共 69 条断言（A3 B8 C15 D15 E3 F9 G7 H9）编号连续，§6 之外引用断言编号的地方都找得到；节号引用没有悬空的（指向别的文档的节号已排除）；D-P5-1 ~ 14、R-P5-1 ~ 19 齐全，没有被引用而未定义的编号；§10 修订记录三条齐全；§2.11 的合计（121 = 1 + 14 + 19 + 6 + 30 + 47 + 4 = 110 + 11）、§2.10 首句（11 = 10 + 1，其中 4 条补了 en 译）、§5.4 的「七组」、D-P5-14 的「四条」都吻合 |

回核过程中发现并改正的正文错误（都在落笔之后、提交之前）：

1. `engine/gui/test/idea-import.test.js` 的用例行号：我的工作摘要把它们记成了 9 组（`:11` … `:90`），实际是 8 组（`:12`、`:24`、`:32`、`:39`、`:50`、`:61`、`:74`、`:87`）。连带发现 §5.3 P5-H 原先那条 `req.md` 夹具的期望写反了——按 `engine/gui/test/idea-import.test.js:67-71`，标题转不出合法名时**显示名仍取标题原文**、项目名落回文件名。夹具已全部改成照搬该文件的用例。
2. `StackWizardModal.vue` 的页脚：Vue 在预览步显示的仍是「下一步 →」（条件 `step < 3`，`:93`），与头注的「两步」不符；原生按两步做，并登记为差异（§4.3、R-P5-9(c)）。
3. 计数标错：§2.5 / §2.7 的键数（20 / 29 → 19 / 30）、§6 的总条数（62 → 69 → 71）。
4. 引用标错：选中卡样式的既例原引 `02-impl-pages.md:114`（那里写的是早期做法），代码实际用的是 `ChoiceCard*` 两式（`App.xaml:154-165`）；`OnboardingDialog.xaml.cs` 的两处简写补成了完整路径。
5. 对齐轮（按 P2 / P3 设计改写之后）：§2.2 标题的键数（3 → 1）、§2.5 表后少的一个空行、§4.9 里 `StatePanel` 的属性名（`IdPrefix` → `Prefix`）、§4.6 引的 `WizardSteps.vue:45-49`（→ `:43-50`）、§4.8 关于图标字体的两句（§9.4）。
6. 评审修订轮（v1.2）：§10 第 1 条的检索结果起初凭印象写成「18 行、全是启动遮罩」，重数后改成实数「11 行，含 `Tapped` / `PointerPressed` / `LightDismiss` 的是 0 行，都是注释、日志或失败文案里的字样，其中一行是首启向导里提到「空白处关闭」的注释」；同一条里「不关闭」的依据也写清了——真机上没有试过，依据是平台文档与开着的 issue。
7. 评审修订轮收尾（v1.2）：§0.1、§4.3、R-P5-19、§9.1、§10 里引同期设计的地方，起初按第一次核对时的行号写（那时它们都还没修订）。收尾复读发现五份在本轮期间都被各自的作者改过、行号都动了，而且总览已把「点遮罩」定成与本文一致的一边——这几处按复读到的现行版本重写，两套行号在 §9.1 分「第一次读 / 收尾复读」各记各的。

**这一节不等于**「设计已被验证」：脚本只证明文档里的引用、文案和计数与源码一致；§4 的控件行为、§5 的断言能否跑通，都要等实施期在真机上实跑（§9.5）。

---

## 10. 修订记录（评审修订轮，v1.2）

评审对六份设计提出了三条「必须在实施前解决」的问题。逐条核对本文件的结果如下；「核对」一列的命令都是 v1.2 这一轮实跑的，输出是当时的原样或摘录。本轮期间总览与另外四份分期设计也被各自的作者改着（都出了修订版），所以每条除评审时的事实外，另记了收尾复读（04:53 前后）时的状态；引它们的行号以 §9.1 为准。

| # | 评审意见 | 核对 | 对本文件的结论与处置 |
|---|----------|------|---------------------|
| 1 | 【P2/P3 对 P5：确认对话框点遮罩，两边要求相反】本文写点遮罩不关闭，P2 / P3 写点遮罩 = 取消 | **属实（评审时两边确实相反）；收尾复读时总览已按本文这一边定稿。** (a) `gh issue view 2122 --repo microsoft/microsoft-ui-xaml` → `title: Proposal: Add light dismiss option to ContentDialogs`、`state: OPEN`；加 `--json` 再取：`createdAt` 2020-03-17、`updatedAt` 2020-04-02、24 条评论、`closedAt: null`。(b) WebFetch MS Learn 的 `ContentDialog` API 页（`view=windows-app-sdk-1.8`）：属性、方法、事件里没有一项提到 light dismiss 或点遮罩；原文「If the user presses ESC, the system back arrow, or Gamepad B, the result of this method will be `None`.」(c) `engine/gui/src/components/ConfirmDialog.vue:31` 是 `<div class="modal-mask confirm-mask" @click.self="dismiss()">`，`StackWizardModal.vue:50` 是 `<div class="modal-mask" @click.self="emit('close')">`——「点遮罩即关」是 Vue 自己写的。(d) 在 `engine/gui-winui` 下用 `grep -rnE` 检索 `Tapped`、`PointerPressed`、`LightDismiss`、`遮罩`、`空白` 五个词（`--include=*.xaml --include=*.cs`，剔除 bin / obj）→ 11 行，其中含前三个词的是 **0 行**；11 行都是注释、日志或失败文案里的字样（启动遮罩、「列表空白」之类），唯一落在对话框上的是 `Views/OnboardingDialog.xaml.cs:108` 的一句注释「ESC/空白处关闭一律取消」——代码里没有任何处理空白处点击的分支，它的 `OnClosing`（`:139-146`）拦的是 ESC 触发的关闭。另一个现有对话框是 `Views/ProjectListPage.xaml.cs:80-89`（移除确认，stock `ContentDialog`），同样没有。**点遮罩在真机上到底怎样，本轮没有条件试**；「不关闭」依据的是 (a)(b) 的平台证据和这份检索。(e) 评审时（本文 v1.1）的句面：`10-design-overview.md:251` 只写 Esc 与回车两项；`11-design-p2.md` 当时的 `:733-734`、`:741`、`:992` 与 `12-design-p3.md:238` 写「点遮罩 = 取消」；本文 §4.3、§5.5 第 3 项写不关闭。(f) **收尾复读时已收口**：总览 D-WN-16（`10-design-overview.md:251`）写明「点对话框外的遮罩不关闭（两种形态都是；全应用的对话框一个口径，见 D-WN-17.8），登记为与 Vue 的差异」，D-WN-17.8（`:289`）把「全应用的对话框都不做点遮罩关闭」写成对话框四条之外的另一条口径、点名适用于 P5 的 `StackWizardDialog`，D-WN-19.4（`:340`）把「P5 向导步进（Esc 关、点遮罩不关）」列进真实输入清单，R-14（`:497`）记了这次统一、移交清单（`:527`）写明 R-P5-19 可以结案；P2 设计把 §4.9 两种形态改成不关闭（`11-design-p2.md:740-741`、`:749`），真机 #33 改成「点取消 / 按 Esc」两种、新增 #33a「点遮罩不关闭」（`:1002-1003`）；P3 设计不再把遮罩写进依赖（`12-design-p3.md:238`），P3 的 G10（`:630`）两种定稿都算通过 | **本文的依据成立，立场不改（不关闭），定稿与本文一致。** 留痕登记 R-P5-19（已定稿，无待办）：§4.3 补上 (a)–(c) 的证据并指向它；§0.1 的 `ConfirmDialog` 行按 P2 修订后的句面改成「点遮罩不关闭」——P2 的 R-18 与 P3 的 R-16 都点名本文这一行要收口，已收口；§5.5 第 3 项与 §6 的 E9 的写法不变。本文没有改总览、P2、P3 的任何字 |
| 2 | 【P2 对 P4：「领域」锚点胶囊的串表键与登记行】 | **与本文无关。** `grep -n -e '领域' -e 'NavDomains' -e 'navDomains' -e 'Domains\.' -e 'NavPills' -e 'I-4' engine/design/engine-gui-winui-native/14-design-p5.md` → v1.1 正文零命中；现在命中的三行（§9.1 的「收尾复读」、§9.6 的「跨期键」与本行）是把这条意见当讨论对象提到，不是定义或引用。顺带复核了评审给的证据（同期设计都还没修订时的行号）：`grep -n -e 'NavDomains' -e 'navDomains'` 于 10–15 号设计，只命中 `13-design-p4.md:136`、`11-design-p2.md:102`、`:373`；`grep -c NavDomains` 于两份 `Resources.json` 各为 0（收尾复跑仍为 0，两份各 142 键）；`Infrastructure/LocalizationService.cs:92` 缺键时 `return key;`。收尾复读时这一条已收口：总览 D-WN-14.2（`10-design-overview.md:196`）把登记表拆成「标题键 / 胶囊键」两个字段并写明 `PageDetail.NavDomains` **由 P4 入表**；P2 的登记表照此（`11-design-p2.md:104`、`:113`）；P4 的登记行补了胶囊键、入表归属与随动的两条（`13-design-p4.md:136-138`）——总览的修订 2 记的是它的冒烟与验收也已补上，本文没有自己核对那几行；P3 登记了 R-17（`12-design-p3.md:723`） | P5 不在详情页登记任何分区、不碰锚点胶囊、没有胶囊条数一类的断言；这个键与这一行登记在本文里既没有定义也没有引用。评审说的事实本身核对无误，归属在 P2 与 P4，**本文不改** |
| 3 | 【P6 对总览：发布流水线落点与 client-latest 的资产构成，两份设计指令相反】 | **与本文无关。** `grep -n -e 'client-latest' -e 'desktop-client' -e 'Release' -e '发布流水线' -e 'build-winui' -e 'P6' -e 'D-WN-22' engine/design/engine-gui-winui-native/14-design-p5.md` → v1.1 正文只有两处：表头的「D-WN-12 ~ D-WN-22」，和 §8 里照 D-WN-19.1 抄的后端零变更核对命令（命令含 `.github/workflows/desktop-client.yml`；该命令 v1.1 实跑零条目，本轮收尾复跑仍零条目）；v1.2 另命中 §9.1 与本节，是把这条意见当讨论对象提到。顺带看了评审引的原文：第一次读时（P6 修订前）`10-design-overview.md:464`、`:467` 与 `15-design-p6.md:30` 确实是两个口径；收尾复读时总览 D-WN-22（`10-design-overview.md:464`、`:467`）与 P6 设计 §7.1（`15-design-p6.md:598-604`）都是「新增独立的 `build-winui.yml`、`desktop-client.yml` 零 diff、`client-latest` 不碰」。评审引的 ask 原文与 `.github/workflows/desktop-client.yml` 本身本文没有读 | 本文对发布流水线不置一词，不在冲突的任何一边，**不改**。§8 那条核对是 P5 实施期自己的门禁，P5 先于 P6 实施，不受这条冲突的影响。只记一个过程：04:49 前后头一次复读时，P6 的决策表 D-P6-11 那一行（`15-design-p6.md:30`）还写着修订前的「zip 以第三件资产进 `client-latest`」，与它自己的 §7.1 不是一边（总览的修订 3 也记了这一处）；04:53 再读，那一行已改成与总览同一边（「只出 CI 构建产物……不碰任何 Release」）。评审引的 ask 原文本轮始终没有读到 |

本轮没有改 §2 的串表，也没有改 §3–§6 里与上面三条无关的内容；§9.6 的数字是 v1.2 改完之后重跑脚本得到的。收尾复读时把 §0.1 的 `ConfirmDialog` 行、§4.3、R-P5-19 按总览与 P2 / P3 的现行句面改了一遍：第 1 条从「两边相反、待拍板」变成「已按本文这一边定稿」，§5.5 第 3 项与 §6 的 E9 里「口径反过来时怎么改」的两句随之删掉。

