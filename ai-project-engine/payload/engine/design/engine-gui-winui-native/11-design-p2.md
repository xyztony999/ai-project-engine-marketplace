# engine-gui Windows 原生客户端 — 11 分期设计：P2 项目详情

| 属性 | 值 |
|------|-----|
| 版本 | v1.1（评审后修订，见文末「修订记录」） |
| 日期 | 2026-12-11 |
| 形态 | 第二期（P2 项目详情）设计文档：信息架构与导航、逐区文案映射、消费的接口、原生实现选型、冒烟断言面、真机验收清单、风险与未决项 |
| 输入 | `10-design-overview.md`（D-WN-12~22，以它为准）、`00-roadmap.md` §3、`00-decisions.md`（D-WN-1~11）、`02-impl-pages.md` §10–§11、`engine/gui-winui/README.md`（布局约定 / 冒烟断言的边界）；本轮实读的 Vue 过渡客户端、`server.js`、`gui/lib/*`、`cli/lib/core.js` 与原生工程（清单见 §10） |
| 决策编号 | `P2-01` ~ `P2-27`（只在本文件内有效；跨期决策引用 D-WN 编号） |
| 本轮改动 | 只写这一份文档。未改任何代码、未构建、未发布、未启动原生实例；为核对接口字段，在隔离 HOME + 隔离端口 47791 上起过 `node engine/gui/server.js` 取样并按 PID 收掉（§10.2） |
| 后端 | 零变更（§8） |

## 0. 读法、依赖与边界

- **依赖的前期交付件**（P1 已交付，直接复用，不改公共接口）：`PageBase`（`Views/PageBase.cs:18-66`）、卡片 / 芯片 / 标题 / 按钮族样式（`App.xaml:18-305`）、`WrapLayout`（`Views/WrapLayout.cs:12`）、`ChipVm`（`ViewModels/ProjectListViewModel.cs:17-37`）、`Services.PendingNotice`（`Infrastructure/Services.cs:14-24`）、`EngineApi` 的既有方法（`Infrastructure/EngineApi.cs:84-140`）、冒烟驱动辅助函数（`tools/smoke-ui/Program.cs:420-580`）。
- **本期新增的跨期件**（按 D-WN-16 归属，P3 / P4 / P5 直接用）：详情页壳与分区契约（§1.6、§1.7）、`SectionBox`、`StatePanel`、`ConfirmDialog`、`ReportPanel`、`NativeClipboard`、本地化时间、消息条上提到 `PageBase`、`EngineApi.Project.cs`。
- **本期明确不做**：文档分区与领域分区（P3 / P4，零占位）；技术栈页签（P5）；`POST .../{id}/use` 端点（Vue 与原生都不消费，`server.js:306-310`）；`index-board`、`/dc/api/*`。
- **范围里两句话与代码实况的对应**（先说清，免得实现者按字面去找）：
  - 「列表页项目卡点击进详情（接上 `MainWindow.NavigateToProject`）」——点击**已经接通**：整卡是 Button，`Click="OnCardClick"`（`Views/ProjectListPage.xaml:162-167`）调 `Services.Window?.NavigateToProject(card.Id)`（`Views/ProjectListPage.xaml.cs:54-59`）；`NavigateToProject` 在注册表里找不到 `project` 时只记日志（`MainWindow.xaml.cs:160-170`）。P2 真正缺的是**注册表里那条登记**、带参状态与外壳的导航事件改造（§1.3–§1.5）。
  - 「空组合 = 摘除」——真实语义是：空组合时「应用激活」禁用并提示等价 off，**清空走 off 按钮**；服务端对空组合的激活请求直接拒绝（400，「空组合等价 off——请直接使用 off（E-CMB-4）」，`engine/cli/lib/core.js:1017`、`engine/cli/lib/lang/zh-CN.js:219`；本轮实跑见 §10.2 第一轮）。界面从不发空组合请求（`components/ActivateSection.vue:46`、`:110`）。

- **路径简写**：全文路径相对仓库根。`views/…`、`components/…`、`lang/…`、`store.js`、`format.js`、`timefmt.mjs`、`App.vue`、`styles.css` 相对 `engine/gui/src/`；`MainWindow…`、`Views/…`、`ViewModels/…`、`Infrastructure/…`、`Strings/…`、`tools/…`、`App.xaml` 相对 `engine/gui-winui/`；`server.js` = `engine/gui/server.js`；`lib/…` = `engine/gui/lib/…`；`core.js` = `engine/cli/lib/core.js`；`cli/lib/…` 相对 `engine/`；`00-roadmap.md`、`00-decisions.md`、`02-impl-pages.md`、`10-design-overview.md`、`12-design-p3.md`、`13-design-p4.md`、`14-design-p5.md`、`15-design-p6.md` 相对 `engine/design/engine-gui-winui-native/`；`zh-CN.mjs`、`en.mjs` = `engine/gui/src/lang/` 下的两份字典（串表里两列行号一一对应）。同一段里紧跟其后的裸行号（如 `:110`）属于前一个路径。

## 1. 信息架构与导航

### 1.1 页面层级（承 D-WN-12、D-WN-14）

```
一级页签「项目」（高亮随归属页签）
├─ 项目列表页（页签本页）                                   [P1]
├─ 添加项目页（二级页）                                     [P1]
└─ 项目详情页（二级页，参数 = 项目 id）                      [P2]
    ├─ 页头导航行：← 项目列表 ｜ 锚点胶囊
    ├─ 项目头：标题 / 路径与版本尾注 / 芯片 / 工具钮 / 内联编辑
    ├─ 分区·流水线条                                         [P2]
    ├─ 分区·领域视图                                         [P4，插在流水线条之后]
    ├─ 分区·状态与操作（含报告面板、E-07 修复表单）            [P2]
    ├─ 分区·激活（含报告面板）                                [P2]
    ├─ 分区·历史                                             [P2]
    └─ 分区·文档                                             [P3，末尾]
对话框（不在导航层级内）：首启向导 [P1]、确认对话框 [P2]
```

详情页是**一条可滚的长页 + 锚点导航**（总设计 R-2 的默认值）：分区不是页签、不进导航栈；报告面板开合、历史行展开都是分区内状态。

### 1.2 现状基线（本轮实读）

| 面 | 现状 | 证据 |
|----|------|------|
| 注册表 | `NavItem` 四字段（Tag / TitleKey / PageType / IsTab），四条登记；`ProjectTag` 常量已留但未登记 | `Views/NavigationRegistry.cs:6`、`:14-19`、`:22-29` |
| 页签导航 | 只处理 `SelectionChanged`；早退条件是「页签页类型 == 当前内容类型」 | `MainWindow.xaml:22`、`MainWindow.xaml.cs:135-142` |
| 二级页进入 | `NavigateToProject(string)` 无登记即返回 | `MainWindow.xaml.cs:160-170` |
| 无参重建 | 语言切换与向导完成后 `RootFrame.Navigate(page.GetType())`，不带参数 | `MainWindow.xaml.cs:307`、`:445` |
| 悬浮加号 | `RootFrame.Navigated` 里按「当前内容是否 `ProjectListPage`」显隐 | `MainWindow.xaml.cs:178-180` |
| 窗口标题 | 恒为 `Shell.WindowTitle`，不随页变 | `MainWindow.xaml.cs:252-253` |
| 页面基类 | `OnNavigatedTo` 只调 `ApplyStrings`，不读 `e.Parameter` | `Views/PageBase.cs:62-66` |
| 跨页消息 | `PendingNotice` 取一次即清；目前只有设置页消费 | `Infrastructure/Services.cs:14-24`、`Views/SettingsPage.xaml.cs:74-75` |

### 1.3 导航登记表（P2-01，承 D-WN-13.1）

`NavItem` 增一个字段 `OwnerTag`（页签页填自己的 tag，非页签页填归属页签的 tag）。P2 完成后的登记（P5 的 `stacks`、`stack-detail` 届时插入，本文不占位）：

| Tag | TitleKey | PageType | IsTab | OwnerTag | 期 |
|-----|----------|----------|-------|----------|----|
| `projects` | `Shell.NavProjects` | `ProjectListPage` | 是 | `projects` | P1（补 OwnerTag） |
| `settings` | `Shell.NavSettings` | `SettingsPage` | 是 | `settings` | P1（补 OwnerTag） |
| `about` | `Shell.NavAbout` | `AboutPage` | 是 | `about` | P1（补 OwnerTag） |
| `add` | `PageAdd.Title` | `AddProjectPage` | 否 | `projects` | P1（补 OwnerTag） |
| `project` | `Shell.NavProjects` | `ProjectDetailPage` | 否 | `projects` | **P2 新增** |

约束：「项目」保持第一条（`NavigationRegistry.Default => Items[0]`，`Views/NavigationRegistry.cs:36`）；`BuildNavItems` 只遍历 `Tabs`（`MainWindow.xaml.cs:125-133`），非页签页的 TitleKey 不显示。

### 1.4 进出路径（承 D-WN-13.8）

| 页面 | 归属页签（高亮） | 进入点 | 返回点 | 悬浮加号 |
|------|------------------|--------|--------|----------|
| 项目详情 | 项目 | 列表卡（`Views/ProjectListPage.xaml.cs:54-59`） | 「← 项目列表」链接；项目不存在时提示并回列表 | 隐藏（既有规则） |

返回后不保留滚动位置与分区内状态（页面无缓存）。

### 1.5 导航改造要点

| 编号 | 决策 | 要点 |
|------|------|------|
| P2-01 | 登记表扩展 | 见 §1.3。列表卡点击改传状态对象：`NavigateToProject(new ProjectNavState(card.Id))` |
| P2-02 | 带参导航 | `MainWindow.NavigateToProject` 签名改为接 `ProjectNavState`（D-WN-13.2 明令改现签名）；页面在 `OnNavigatedTo` 里读 `e.Parameter`；不是该类型时只记日志并记下「项目不存在」状态，等到 `Loaded` 再走 §1.8 的项目不存在分支（导航进行中不发第二次导航，这种重入在 WinUI 里不稳） |
| P2-03 | 页签点击改走 `ItemInvoked`，高亮在 `RootFrame.Navigated` 里同步（D-WN-13.4） | `MainWindow.xaml:22` 的事件改名；处理器从 `args.InvokedItemContainer` 取 tag 调 `NavigateTo`。`Navigated` 里把 `Nav.SelectedItem` 设为「当前页归属页签」的项——程序化改选中不触发 `ItemInvoked`，不需要抑制标志。`NavigateTo(tag)` 对页签页：页签项不是当前选中项 → 置 `SelectedItem`；已是当前页签 → 直接 `RootFrame.Navigate`（同页签再入 = 新实例重建，沿 `MainWindow.xaml.cs:154-157` 的既有语义，「再点一次项目页签回列表」因此成立） |
| P2-04 | 无参重建改为回放（D-WN-13.3） | `PageBase` 增虚方法 `CaptureState()`（缺省 `null`）；`MainWindow.xaml.cs:307` 与 `:445` 两处改为 `RootFrame.Navigate(page.GetType(), page.CaptureState())`。详情页返回 `ProjectNavState`（含各分区状态，§1.7） |
| P2-05 | 窗口标题按页覆盖（D-WN-13.6） | 见 §1.9 |

不做的事（承 D-WN-13.5）：不启用 `Frame` 后退栈与返回钮（`MainWindow.xaml:18` 维持折叠），不接鼠标后退键与 Alt+Left。

### 1.6 详情页组成与分区登记表（P2-06）

单页纵向堆叠，自上而下：① 页头导航行 ② 项目头 ③ 由登记表生成的分区列 ④ 页级状态面板（加载 / 失败时替换掉项目头与分区列，只留返回链接）。消息条放在滚动区之外常驻顶部（沿列表页做法，`Views/ProjectListPage.xaml:33-40`）。页头随页滚动、不吸顶。

`DetailSectionRegistry`（新文件 `Views/Sections/DetailSectionRegistry.cs`）每条含：分区 id、**标题键**（分区自己的标题，可空）、**胶囊键**（锚点胶囊上的文字；缺省 = 标题键）、控件类型、是否进锚点导航、所属期。堆叠次序 = 登记次序；锚点胶囊 = 登记表中「进锚点导航」的条目按次序生成，**胶囊文字取胶囊键**。

标题键与胶囊键是两个字段（修订 2；总览 v1.1 的 D-WN-14.2 已改成同样的两个字段，`10-design-overview.md:196`）。评审时 D-WN-14.2 列的字段里只有一个「标题键」，不够用：Vue 的胶囊文字与分区标题并不总是同一个串——「激活」胶囊是 `gui.rp.badgeActive`「激活」，分区标题是 `gui.act.title`「激活（业务可选、技术栈多选）」（`lang/zh-CN.mjs:262`、`:156`）；「领域」胶囊是 `gui.detail.navDomains`「领域」，分区标题是另一个串（`13-design-p4.md:136`）。只留一个键，这两种情况必有一种显示错。

| 次序 | Id | 标题键（分区标题） | 胶囊键（锚点胶囊文字） | 控件 | 进锚点导航 | 期 |
|------|----|--------------------|------------------------|------|------------|----|
| 1 | `pipeline` | （无标题） | — | `PipelineBarSection` | 否 | P2 |
| — | `domains` | `Domains.Title` | `PageDetail.NavDomains` | `DomainsSection` | 是 | P4（届时登记，见下） |
| 2 | `ops` | `Ops.Title` | `Ops.Title` | `OpsSection` | 是 | P2 |
| 3 | `activate` | `Activate.Title` | `Report.BadgeActive` | `ActivateSection` | 是 | P2 |
| 4 | `history` | `History.Title` | — | `HistorySection` | 否 | P2 |
| — | `docs` | `Docs.Title` | `Docs.Title` | `DocsSection` | 是 | P3 |

- P2 交付后页面上只有两枚锚点胶囊：**状态与操作**、**激活**。这与 Vue 的四枚（领域 / 状态与操作 / 激活 / 文档，`views/DetailView.vue:108-111`）差两枚，是 D-WN-14.2 规定的「未交付的分区不渲染任何占位」；P4、P3 各自登记后自动补齐。Vue 现在的「激活」胶囊取的键是 `gui.rp.badgeActive` 而不是 `gui.detail.navActivate`（`DetailView.vue:110`；后者在 Vue 界面零使用）。
- **后续期登记新分区的随动清单**（修订 2；P3、P4 各自做，漏一项冒烟就会红或漏检）：
  1. 登记行的两个键都填。分区标题与胶囊文字不同的（P4 的领域）必须另填胶囊键——只填标题键，胶囊就显示成分区标题。
  2. 胶囊键还没入串表的，由登记的这一期入表（P2 没有渲染点的键不提前入表）。`PageDetail.NavDomains`（← `gui.detail.navDomains`，「领域」/「Domains」，`lang/zh-CN.mjs:371`、`en.mjs:371`）**归 P4 入表**。缺键时取串原样返回键名（`Infrastructure/LocalizationService.cs:76-93`），页头会直接露出 `PageDetail.NavDomains` 这串字。
  3. 在自己的冒烟里加一条「胶囊名称 = 串表值、点它后本分区标题滚入视口」的断言（总览 D-WN-19.5 的随动规则第 ② 件，`10-design-overview.md:345`）。I-4 这条断言本身不用改，但要做随动规则的第 ① 件——确认自己的胶囊键在驱动 `LoadResw` 的键清单里：本文的 I-4 是「期望清单自维护、按串表取值」那一种写法，不是手工追加的清单（§5.3）。
- 页面 XAML 里分区列是一个空的 `StackPanel`；页面按登记表逐条实例化分区控件并追加——**加分区 = 一条登记 + 一个分区控件**，P3 / P4 不碰页头与彼此。
- 锚点胶囊 = 滚动定位，不改可见性（D-WN-14.4）：点击把该分区标题滚到视口顶部附近。实现见 §4.2。

### 1.7 分区契约（P2-07，定稿 D-WN-14.3 留给 P2 的签名）

分区是带统一契约的独立控件（`UserControl`，放 `Views/Sections/`）。下面是契约面（只有签名，实现见 §4）：

```
interface IProjectSection
{
    string SectionId { get; }                         // = DetailSectionRegistry.Id
    FrameworkElement? AnchorTarget { get; }           // 锚点滚动目标：分区标题；无标题给根元素
    void Init(IDetailSectionHost host, string projectId, object? restoredState);
    void SetRow(ProjectOverviewRow? row, ProjectChange reason);   // 页面每次拿到/重拉总览后下发
    object? CaptureState();
}
interface IDetailSectionHost                        // 由 ProjectDetailPage 实现
{
    void ShowMsg(InfoBarSeverity severity, string text, bool autoClose = false);
    void RequestRefresh(ProjectChange reason);      // 分区做了写操作 → 页面重拉总览
}
enum ProjectChange { Overview, ActivationOff }
```

| 规则 | 说明 |
|------|------|
| 输入是总览行 | 分区只拿 `ProjectOverviewRow`，不拿页面 VM 的引用；分区之间零引用、零共享可变状态 |
| 自己取数、自己管四态 | 加载 / 空 / 失败 / 不可读，各自管；第一次拿到非空 `row` 时开始取数 |
| 自己发消息 | 经 `host.ShowMsg`；规则见 §4.10（成功 4 秒自动收、错误手动关） |
| 写后上抛 | 写操作成功 → `host.RequestRefresh(reason)` → 页面重拉总览 → `SetRow(row, reason)` 下发给页头与全部分区（对齐 Vue 的 `emit('refresh')`，`components/OpsSection.vue:25`、`components/ActivateSection.vue:57`） |
| 过期响应丢弃 | 页面每次进入一个加载序号；`await` 之后序号不符或已 `Unloaded` 即丢弃（D-WN-15.6） |
| `reason` 的取值 | 一般写操作（doctor / check / sync / activate / fix / 备注 / 改绑 / 重新激活）发 `Overview`；`off` 成功发 `ActivationOff`。**只有激活分区对 `ActivationOff` 有反应**（重新取 profiles，选择复位，§4.7）；其余分区忽略 reason |
| 状态回放 | `CaptureState()` 返回可用于重建本分区的对象，页面收进 `ProjectNavState.Sections`；重建时经 `Init` 的 `restoredState` 还原 |

`ProjectNavState`（放 `ViewModels/ProjectDetailViewModel.cs`，外壳与页面共用）：

```
record ProjectNavState(string ProjectId, IReadOnlyDictionary<string, object?>? Sections = null)
```

### 1.8 页面生命周期与数据流

```
OnNavigatedTo   读 e.Parameter → ProjectNavState；base（ApplyStrings）
Loaded          启动 LoadAsync（幂等：只启动一次）；Unloaded 取消并丢弃在途结果
LoadAsync       GET /api/overview 与 GET /api/settings 并行
                ├ 找不到该 id → SetPendingNotice(PageDetail.GoneToast) → NavigateToTag(projects)      （P2-08）
                ├ 找到       → 页头套用行 → 刷新窗口标题 → 各分区 SetRow(row, Overview)
                └ 失败       → 页级失败态（引擎不可用 / 服务端短句 / PageDetail.LoadFailed）          （P2-09）
RequestRefresh  分区写操作后：重拉 /api/overview → 页头 → 各分区 SetRow(row, reason)；在途时合并为再拉一次
                └ 重拉后找不到该 id（期间项目被删）→ 同「项目不存在」分支（P2-08）
```

- **数据源**：页头用 `GET /api/overview` 按 id 过滤（没有单项目端点，D-WN-15.2）；不引入 store。
- **settings 并行取**是为了版本尾注的「当前引擎版本」（对齐 `store.js:91-102` 的 `refreshOverview`）并顺带回填 `Shell.NoteSettings`（导航条引擎信息保持最新，`ViewModels/ShellViewModel.cs:100-104`）。settings 失败不致命：记日志，版本取 `Shell.CurrentSettings?.EngineVersion`。Vue 这里是 `Promise.all` 一损俱损，随后因为找不到项目而报「项目已不存在」（`views/DetailView.vue:22-30`）——原生把三种情况分开（§9 差异 V-9）。
- **返回即新鲜**：列表页 `Loaded` 就重拉（`Views/ProjectListPage.xaml.cs:20`），详情改完备注 / 路径 / 激活态回列表自然最新。

**项目不存在**（P2-08）：`Services.SetPendingNotice(S("PageDetail.GoneToast"))` 后 `NavigateToTag(ProjectsTag)`；列表页 `Loaded` 时取一次并显示为错误消息（手动关）。列表页为此补一行「取 `TakePendingNotice()`」——既有通道，不新增状态层。首次加载与写后重拉找不到 id 时都走这一支（`12-design-p3.md:747` 第 ① 条向本文要求的就是后者）；写后重拉因别的原因失败（引擎不可用、服务端短句）时按 §3.5 显示失败、记诊断日志，页面上已有的内容不动。

### 1.9 窗口标题（P2-05，承 D-WN-13.6）

| 页面 | 标题 | 键 |
|------|------|----|
| 项目列表 | 应用名 | `Shell.WindowTitle`（现状） |
| 项目详情 | `{备注或路径} — {应用名}` | `PageDetail.WindowTitle`（新；来源 `App.vue:33` 的字面量格式） |
| 添加 / 设置 / 关于 | `添加项目 — {应用名}` / `设置 — {应用名}` / `关于 — {应用名}` | `PageAdd.WindowTitle` / `PageSettings.WindowTitle` / `PageAbout.WindowTitle`（新；来源 `gui.app.titleAdd` `titleSettings` `titleAbout`） |

机制：`PageBase` 增虚属性 `WindowTitle`（缺省 `null` = 应用名）与 `RefreshWindowTitle()`；`MainWindow` 在 `RootFrame.Navigated` 与 `ApplyShellStrings` 里按当前页取标题，同时写 `Title` 与 `_appWindow.Title`（现状只写应用名，`MainWindow.xaml.cs:252-253`）。详情页在总览到达后与每次刷新后调 `RefreshWindowTitle()`。

代价（承总设计 R-8，默认采用）：二启聚焦从「精确标题」落到「含标题」回退分支（`Infrastructure/SingleInstance.cs:58-62`），仍能命中。

## 2. 逐区文案映射

### 2.1 规则（承 D-WN-20.3、D-WN-20.4）

- zh 值 = `engine/gui/src/lang/zh-CN.mjs` 同键值**逐字**；en 值 = `engine/gui/src/lang/en.mjs` 同键值**逐字**。Vue 模板里没走字典的字面量同样逐字搬运（以模板字符串为 zh 事实源，en 当期补译）。
- 占位符 `{n1}` `{n2}` … 与 Vue 的 `t(key, {n1,n2})` 同义（`Views/PageBase.cs:21-27`）。
- 服务端给出的显示串不在客户端重造（历史摘要、检查标题与说明、阶段名、错误短句、状态词）。
- 本轮用脚本把 100 个新键逐值对回两份字典（含首尾空格），零不符；zh / en 占位符集合零不一致（§10.3）。

### 2.2 逐区映射（Vue 元素 → 原生元素 → 串表键）

| 区 | Vue 源 | 原生落点 | 键 / 组装 |
|----|--------|----------|-----------|
| 页头导航行 | 返回链接 `DetailView.vue:105` | `DetailBackLink`（HyperlinkButton） | `PageDetail.Back` |
| | 锚点胶囊 `:108-111` | `DetailNavPills`（ItemsRepeater + `WrapLayout`） | 由分区登记表的胶囊键生成（§1.6）：`Ops.Title`、`Report.BadgeActive` |
| 项目头 | 标题 `:116` | `DetailTitle` | `note \|\| root`（无键） |
| | 副行与版本尾注 `:117-119`、`format.js:9-29` | `DetailSub`（两个 Run：路径、尾注） | 尾注 `engine-cli {ver}`（字面量，`format.js:21`）；落后时 `PageList.FmtStaleTitle` + 提示 `PageList.FmtStaleDetail`；否则提示三选一 `PageList.FmtCreatedWithTitle` / `FmtManifestVersionTitle` / `FmtCliVersionTitle` |
| | 不可读芯片 + 错误消息 `:121-124` | `DetailChips` 内一枚 `ChipFail` 芯片 + `DetailErrorText` | `PageList.Unreadable`；错误消息 = `row.Error` 原样 |
| | doctor 芯片 `:126` | `DetailChips` | `doctor {verdict}`（无键；详情页这枚芯片没有悬停提示） |
| | 激活芯片 `:127-131` | `DetailChips` | 与列表卡同构（`ViewModels/ProjectListViewModel.cs:133-137`）：已激活 `PageList.ActiveLabel` + 激活名；仅有栈 `PageList.StacksOnly`；否则 `PageList.Inactive` |
| | 栈芯片 `:132` | `DetailChips` | `PageList.StacksChips`，提示 `PageList.StacksTip` |
| | 工具钮 `:136-138` | `DetailNoteBtn` / `DetailRebindBtn` / `DetailReactivateBtn` | `PageDetail.NoteBtn` ↔ `NoteCollapse`；`PageDetail.RebindBtn`；`PageDetail.ReactivateBtn` ↔ `Replaying`，提示 `PageDetail.StaleTip` |
| | 备注内联编辑 `:140-144` | `DetailNoteEdit` | 占位 `PageDetail.NotePlaceholder`；`Common.Save`；`Common.Cancel` |
| | 改绑面板 `:145-149` | `DetailRebindEdit` | 占位 `PageDetail.RebindPlaceholder`；`PageDetail.RebindApply`；`Common.Cancel` |
| 流水线条 | `PipelineBar.vue:38-55` | `PipelineBarSection` | 无索引行 `Pipeline.BarPrefix` + `Pipeline.NoIndex` / `Pipeline.BadYaml`；标签 `Pipeline.Label`；当前芯片 `Pipeline.Current`；已交付 `Pipeline.Delivered`；复制钮 `Pipeline.CopyBtn`；复制成功 `Pipeline.Copied`；降级 `Pipeline.ManualCopy` |
| 状态与操作 | `OpsSection.vue:41-54` | `OpsSection` | 标题 `Ops.Title`；不可读 `Ops.Unreadable`；按钮字面量 `doctor` `check` `off` `sync`；失败 `Ops.KindFailed` |
| 激活 | `ActivateSection.vue:85-115` | `ActivateSection` | 标题 `Activate.Title`；不可读 `Activate.Unreadable`；组标题 `Activate.BusinessTitle` / `Activate.StacksTitle`；不选业务 `Activate.NoBusiness`；来源 `Activate.OriginEngine` / `Activate.OriginLocal`；当前激活后缀 `Activate.CurrentlyActive`；链内 `Activate.InChain`；预览 `Activate.EmptyCombo` / `Activate.ChainPreview`；应用 `Activate.ApplyBtn` ↔ `Activate.Applying`，禁用提示 `Activate.EmptyComboTitle`；off 钮字面量 `off` |
| 历史 | `HistorySection.vue:41-58` | `HistorySection` | 标题 `History.Title`；空 `History.Empty`；动作 `History.ActionWizard` / `ActionActivate` / `ActionOff` / `ActionSync` / `ActionFix` / `ActionDocEdit`；更多 `History.More`；图例 `History.Legend` |
| 报告面板 | `ReportPanel.vue:105-205` | `ReportPanel`（宿主前缀 `OpsReport` / `ActivateReport`） | 报告标题 `Ops.ReportTitle` / `Activate.ReportTitle`；关闭 `Common.Close`；其余见 §2.3 的 `Report.*` |
| 确认对话框 | `ConfirmDialog.vue:31-47`、`store.js:18-31` | `ConfirmDialog` | 标题 / 正文 / 确认钮由调用方给；缺省标题 `Confirm.DefaultTitle`；取消 `Common.Cancel`；缺省确认 `Common.Ok` |

### 2.3 串表增量（100 个新键；142 → 242）

以下九张表就是实施记录「串表增量表」的 P2 部分。来源列给 Vue 键与两份字典的行号；「字面量」= Vue 模板里没走字典的文字；「原生新增」= Vue 没有的文案（理由见 §7 R-6）。

值两侧的反引号只是定界，不属于文案。**有 6 个键的值首尾带空格，原样有效**：`Activate.CurrentlyActive`、`History.LegacyActivated`、`Report.ChainLine`、`Report.StackJoin` 以一个空格开头，`History.LegacySyncPrefix` 与 `Pipeline.BarPrefix` 以一个空格结尾。入表时按「来源」列的 Vue 键从字典取值，不要手抄表里的字；入表后按键做一次全等核对（本轮的核对办法见 §10.3）。

**PageDetail（19 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `PageDetail.GoneToast` | `项目已不存在，已返回列表` | `The project no longer exists; back to the list` | `gui.detail.goneToast`（zh-CN.mjs:355 / en.mjs:355） |
| `PageDetail.ReactivatedToast` | `已重新激活（当前引擎版本）` | `Re-activated with the current engine version` | `gui.detail.reactivatedToast`（zh-CN.mjs:356 / en.mjs:356） |
| `PageDetail.ReactivateFailed` | `重激活失败：{n1}` | `Re-activation failed: {n1}` | `gui.detail.reactivateFailed`（zh-CN.mjs:357 / en.mjs:357） |
| `PageDetail.NoteSaved` | `备注已更新` | `Note updated` | `gui.detail.noteSaved`（zh-CN.mjs:358 / en.mjs:358） |
| `PageDetail.NoteFailed` | `备注更新失败：{n1}` | `Failed to update the note: {n1}` | `gui.detail.noteFailed`（zh-CN.mjs:359 / en.mjs:359） |
| `PageDetail.RebindSaved` | `路径已更新（备注保持不变）` | `Path updated (note kept unchanged)` | `gui.detail.rebindSaved`（zh-CN.mjs:360 / en.mjs:360） |
| `PageDetail.RebindFailed` | `改绑失败：{n1}` | `Rebind failed: {n1}` | `gui.detail.rebindFailed`（zh-CN.mjs:361 / en.mjs:361） |
| `PageDetail.StaleTip` | `状态由 {n1} 写入，当前引擎 {n2}——原组合幂等重放` | `State written by {n1}; current engine {n2} — re-apply replays the same combo idempotently` | `gui.detail.staleTip`（zh-CN.mjs:362 / en.mjs:362） |
| `PageDetail.Replaying` | `重放中…` | `Replaying…` | `gui.detail.replaying`（zh-CN.mjs:363 / en.mjs:363） |
| `PageDetail.NoteCollapse` | `收起备注` | `Hide note` | `gui.detail.noteCollapse`（zh-CN.mjs:364 / en.mjs:364） |
| `PageDetail.NoteBtn` | `备注` | `Note` | `gui.detail.noteBtn`（zh-CN.mjs:365 / en.mjs:365） |
| `PageDetail.RebindBtn` | `修改路径` | `Change path` | `gui.detail.rebindBtn`（zh-CN.mjs:366 / en.mjs:366） |
| `PageDetail.RebindApply` | `应用改绑` | `Apply rebind` | `gui.detail.rebindApply`（zh-CN.mjs:367 / en.mjs:367） |
| `PageDetail.NotePlaceholder` | `备注（留空清除）` | `Note (leave empty to clear)` | `gui.detail.notePlaceholder`（zh-CN.mjs:368 / en.mjs:368） |
| `PageDetail.RebindPlaceholder` | `新的项目文件夹路径（已初始化过引擎的项目）` | `New project folder path (a project initialized with the engine)` | `gui.detail.rebindPlaceholder`（zh-CN.mjs:369 / en.mjs:369） |
| `PageDetail.Back` | `← 项目列表` | `← Project list` | `gui.detail.back`（zh-CN.mjs:370 / en.mjs:370） |
| `PageDetail.ReactivateBtn` | `重新激活` | `Reactivate` | 字面量（`DetailView.vue:138`）；en 补译 |
| `PageDetail.WindowTitle` | `{n1} — {n2}` | `{n1} — {n2}` | 字面量格式（`App.vue:33`） |
| `PageDetail.LoadFailed` | `项目详情加载失败——回项目列表点「刷新总览」重试；如果一直出现，详情见诊断日志。` | `Failed to load the project detail — go back to the project list and click "Refresh overview" to retry; if it keeps happening, see the diagnostic log.` | 原生新增 |

`PageDetail.Back` 与既有 `PageAdd.Back` 同值同源（都来自 `gui.detail.back`；P1 只有添加页一个消费者，把它记在了 `PageAdd` 前缀下）。按前缀对应规则给详情页单独设键，两个键并存是有意的。

**Ops（7 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `Ops.OffConfirmTitle` | `摘除激活` | `Remove activation` | `gui.ops.offConfirmTitle`（zh-CN.mjs:9 / en.mjs:9） |
| `Ops.OffConfirmMsg` | `摘除 {n1} 的激活？` | `Remove the activation of {n1}?` | `gui.ops.offConfirmMsg`（zh-CN.mjs:10 / en.mjs:10） |
| `Ops.OffConfirmBtn` | `摘除` | `Remove` | `gui.ops.offConfirmBtn`（zh-CN.mjs:11 / en.mjs:11） |
| `Ops.KindFailed` | `{n1} 失败：{n2}` | `{n1} failed: {n2}` | `gui.ops.kindFailed`（zh-CN.mjs:12 / en.mjs:12） |
| `Ops.Title` | `状态与操作` | `Status & actions` | `gui.ops.title`（zh-CN.mjs:13 / en.mjs:13） |
| `Ops.Unreadable` | `项目仓不可读——检查路径或 doctor 后重试` | `Project repo unreadable — check the path or run doctor and retry` | `gui.ops.unreadable`（zh-CN.mjs:14 / en.mjs:14） |
| `Ops.ReportTitle` | `{n1} · {n2}` | `{n1} · {n2}` | 字面量格式（`OpsSection.vue:21`） |

**Activate（21 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `Activate.LoadFailed` | `读取 profiles 失败：{n1}` | `Failed to load profiles: {n1}` | `gui.act.loadFailed`（zh-CN.mjs:145 / en.mjs:145） |
| `Activate.RefusedToast` | `激活被门禁拒绝——见激活区报告` | `Activation denied by the gate — see the report in the activation section` | `gui.act.refusedToast`（zh-CN.mjs:146 / en.mjs:146） |
| `Activate.DoneToast` | `激活完成；重启会话后生效` | `Activation complete; takes effect after restarting the session` | `gui.act.doneToast`（zh-CN.mjs:147 / en.mjs:147） |
| `Activate.FailedToast` | `激活失败：{n1}` | `Activation failed: {n1}` | `gui.act.failedToast`（zh-CN.mjs:148 / en.mjs:148） |
| `Activate.OffToast` | `已回到未激活；重启会话后生效` | `Deactivated; takes effect after restarting the session` | `gui.act.offToast`（zh-CN.mjs:149 / en.mjs:149） |
| `Activate.OffFailed` | `off 失败：{n1}` | `off failed: {n1}` | `gui.act.offFailed`（zh-CN.mjs:150 / en.mjs:150） |
| `Activate.OriginEngine` | `引擎` | `engine` | `gui.act.originEngine`（zh-CN.mjs:151 / en.mjs:151） |
| `Activate.OriginLocal` | `本仓` | `local` | `gui.act.originLocal`（zh-CN.mjs:152 / en.mjs:152） |
| `Activate.CurrentlyActive` | ` · 当前激活` | ` · currently active` | `gui.act.currentlyActive`（zh-CN.mjs:153 / en.mjs:153） |
| `Activate.EmptyComboTitle` | `空组合等价 off（E-CMB-4）` | `Empty combo equals off (E-CMB-4)` | `gui.act.emptyComboTitle`（zh-CN.mjs:154 / en.mjs:154） |
| `Activate.Applying` | `应用中…` | `Applying…` | `gui.act.applying`（zh-CN.mjs:155 / en.mjs:155） |
| `Activate.Title` | `激活（业务可选、技术栈多选）` | `Activation (optional business, multiple stacks)` | `gui.act.title`（zh-CN.mjs:156 / en.mjs:156） |
| `Activate.Unreadable` | `项目仓不可读` | `Project repo unreadable` | `gui.act.unreadable`（zh-CN.mjs:157 / en.mjs:157） |
| `Activate.BusinessTitle` | `业务 profile（单选，可不选）` | `Business profile (single choice, optional)` | `gui.act.businessTitle`（zh-CN.mjs:158 / en.mjs:158） |
| `Activate.NoBusiness` | `不选业务（仅技术栈）` | `No business (stacks only)` | `gui.act.noBusiness`（zh-CN.mjs:159 / en.mjs:159） |
| `Activate.StacksTitle` | `技术栈（多选；勾选业务后其 depends 自动标「链内」）` | `Stacks (multi-select; after picking a business, its depends are auto-marked "in chain")` | `gui.act.stacksTitle`（zh-CN.mjs:160 / en.mjs:160） |
| `Activate.InChain` | `链内` | `in chain` | `gui.act.inChain`（zh-CN.mjs:161 / en.mjs:161） |
| `Activate.EmptyCombo` | `空组合（如需清空请用 off）` | `Empty combo (use off to clear)` | `gui.act.emptyCombo`（zh-CN.mjs:162 / en.mjs:162） |
| `Activate.ChainPreview` | `将应用链：engine → {n1}` | `Chain to apply: engine → {n1}` | `gui.act.chainPreview`（zh-CN.mjs:163 / en.mjs:163） |
| `Activate.ApplyBtn` | `应用激活` | `Apply activation` | `gui.act.applyBtn`（zh-CN.mjs:164 / en.mjs:164） |
| `Activate.ReportTitle` | `激活 · {n1}` | `Activate · {n1}` | `gui.act.reportTitle`（zh-CN.mjs:209 / en.mjs:209） |

**History（14 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `History.ActionWizard` | `孵化` | `Wizard` | `gui.hist.actionWizard`（zh-CN.mjs:27 / en.mjs:27） |
| `History.ActionActivate` | `激活` | `Activate` | `gui.hist.actionActivate`（zh-CN.mjs:28 / en.mjs:28） |
| `History.ActionOff` | `摘除` | `Off` | `gui.hist.actionOff`（zh-CN.mjs:29 / en.mjs:29） |
| `History.ActionSync` | `同步` | `Sync` | `gui.hist.actionSync`（zh-CN.mjs:30 / en.mjs:30） |
| `History.ActionFix` | `修复` | `Fix` | `gui.hist.actionFix`（zh-CN.mjs:31 / en.mjs:31） |
| `History.ActionDocEdit` | `改文档` | `Doc edit` | `gui.hist.actionDocEdit`（zh-CN.mjs:32 / en.mjs:32） |
| `History.LegacyNone` | `（无）` | `(none)` | `gui.hist.legacyNone`（zh-CN.mjs:33 / en.mjs:33） |
| `History.LegacyActivated` | ` · 已生效` | ` · activated` | `gui.hist.legacyActivated`（zh-CN.mjs:34 / en.mjs:34） |
| `History.LegacySyncPrefix` | `同步 · ` | `Sync · ` | `gui.hist.legacySyncPrefix`（zh-CN.mjs:35 / en.mjs:35） |
| `History.Title` | `历史` | `History` | `gui.hist.title`（zh-CN.mjs:36 / en.mjs:36） |
| `History.Empty` | `暂无写操作记录` | `No write actions recorded yet` | `gui.hist.empty`（zh-CN.mjs:38 / en.mjs:38） |
| `History.More` | `展开更多（{n1} 条）` | `Show more ({n1} entries)` | `gui.hist.more`（zh-CN.mjs:39 / en.mjs:39） |
| `History.Legend` | `仅记写操作（wizard/activate/off/sync/fix/doc-edit）；只读检查不入史，修复联动的复检结果记入 fix 条目` | `Only write actions are recorded (wizard/activate/off/sync/fix/doc-edit); read-only checks stay out of history, and re-checks triggered by a fix are recorded in the fix entry` | `gui.hist.legend`（zh-CN.mjs:40 / en.mjs:40） |
| `History.LegacyStackJoin` | `，技术栈 {n1}` | `, stacks {n1}` | `gui.hist.legacyStackJoin`（zh-CN.mjs:103 / en.mjs:103） |

**Pipeline（10 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `Pipeline.Delivered` | `已交付` | `Delivered` | `gui.pipeline.delivered`（zh-CN.mjs:17 / en.mjs:17） |
| `Pipeline.Copied` | `命令已复制：{n1}——到项目会话中执行` | `Command copied: {n1} — run it in the project session` | `gui.pipeline.copied`（zh-CN.mjs:18 / en.mjs:18） |
| `Pipeline.ManualCopy` | `下一步命令：{n1}（请手动复制）` | `Next command: {n1} (copy it manually)` | `gui.pipeline.manualCopy`（zh-CN.mjs:19 / en.mjs:19） |
| `Pipeline.BadYaml` | `INDEX 无法解析（可 /design 重建）` | `INDEX unparseable (/design can rebuild it)` | `gui.pipeline.badYaml`（zh-CN.mjs:20 / en.mjs:20） |
| `Pipeline.NoIndex` | `无流水线索引（向导新建自动生成，或 /design 后生成）` | `No pipeline index (generated by the wizard, or after /design)` | `gui.pipeline.noIndex`（zh-CN.mjs:21 / en.mjs:21） |
| `Pipeline.Label` | `流水线` | `Pipeline` | `gui.pipeline.label`（zh-CN.mjs:23 / en.mjs:23） |
| `Pipeline.Current` | `当前 {n1}` | `Current {n1}` | `gui.pipeline.current`（zh-CN.mjs:24 / en.mjs:24） |
| `Pipeline.CopyBtn` | `复制` | `Copy` | `gui.pipeline.copyBtn`（zh-CN.mjs:25 / en.mjs:25） |
| `Pipeline.BarPrefix` | `流水线：` | `Pipeline: ` | `gui.pipeline.barPrefix`（zh-CN.mjs:26 / en.mjs:26） |
| `Pipeline.StageTip` | `{n1} · {n2}` | `{n1} · {n2}` | 字面量格式（`PipelineBar.vue:46`） |

Vue 的 `gui.pipeline.noIndexBar` 不搬，理由见 §2.5。

**Report（24 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `Report.ChainLine` | ` · 链 {n1}` | ` · chain {n1}` | `gui.rp.chainLine`（zh-CN.mjs:234 / en.mjs:234） |
| `Report.Combo` | `组合` | `Combo` | `gui.rp.combo`（zh-CN.mjs:235 / en.mjs:235） |
| `Report.ComboValue` | `业务 {n1} · 栈 {n2}` | `business {n1} · stacks {n2}` | `gui.rp.comboValue`（zh-CN.mjs:236 / en.mjs:236） |
| `Report.None` | `（无）` | `(none)` | `gui.rp.none`（zh-CN.mjs:237 / en.mjs:237） |
| `Report.Chain` | `链` | `Chain` | `gui.rp.chain`（zh-CN.mjs:238 / en.mjs:238） |
| `Report.Activation` | `激活` | `Activation` | `gui.rp.activation`（zh-CN.mjs:239 / en.mjs:239） |
| `Report.StacksOnlyList` | `仅技术栈：{n1}` | `stacks only: {n1}` | `gui.rp.stacksOnlyList`（zh-CN.mjs:240 / en.mjs:240） |
| `Report.StackJoin` | ` · 栈 {n1}` | ` · stacks {n1}` | `gui.rp.stackJoin`（zh-CN.mjs:241 / en.mjs:241） |
| `Report.Reason` | `原因` | `Reason` | `gui.rp.reason`（zh-CN.mjs:242 / en.mjs:242） |
| `Report.Gate` | `门禁` | `Gate` | `gui.rp.gate`（zh-CN.mjs:243 / en.mjs:243） |
| `Report.CopyUpdated` | `复制更新` | `Copied updates` | `gui.rp.copyUpdated`（zh-CN.mjs:244 / en.mjs:244） |
| `Report.CopyUpdatedValue` | `{n1} 项（变化 {n2}）· 链接校验 {n3}（重连 {n4}）` | `{n1} entries (changed {n2}) · symlink checks {n3} (relinked {n4})` | `gui.rp.copyUpdatedValue`（zh-CN.mjs:245 / en.mjs:245） |
| `Report.Cleaned` | `清理旧挂载` | `Cleaned old mounts` | `gui.rp.cleaned`（zh-CN.mjs:246 / en.mjs:246） |
| `Report.CountItems` | `{n1} 项` | `{n1} entries` | `gui.rp.countItems`（zh-CN.mjs:247 / en.mjs:247） |
| `Report.FixDone` | `修复完成：{n1}` | `Fixed: {n1}` | `gui.rp.fixDone`（zh-CN.mjs:248 / en.mjs:248） |
| `Report.FixFailed` | `修复失败：{n1}` | `Fix failed: {n1}` | `gui.rp.fixFailed`（zh-CN.mjs:249 / en.mjs:249） |
| `Report.EnvPlaceholder` | `填写 {n1} 的绝对路径` | `Enter the absolute path for {n1}` | `gui.rp.envPlaceholder`（zh-CN.mjs:250 / en.mjs:250） |
| `Report.Writing` | `写入中…` | `Writing…` | `gui.rp.writing`（zh-CN.mjs:251 / en.mjs:251） |
| `Report.ApplyFix` | `落盘并复检` | `Save & re-check` | `gui.rp.applyFix`（zh-CN.mjs:252 / en.mjs:252） |
| `Report.MountsBlock` | `挂载 {n1} 项` | `{n1} mounts` | `gui.rp.mountsBlock`（zh-CN.mjs:265 / en.mjs:265） |
| `Report.OverridesBlock` | `跨层覆盖 {n1} 项` | `{n1} cross-layer overrides` | `gui.rp.overridesBlock`（zh-CN.mjs:266 / en.mjs:266） |
| `Report.WarnsBlock` | `告警 {n1} 项` | `{n1} warnings` | `gui.rp.warnsBlock`（zh-CN.mjs:267 / en.mjs:267） |
| `Report.RawJson` | `原始 JSON 报告` | `Raw JSON report` | `gui.rp.rawJson`（zh-CN.mjs:268 / en.mjs:268） |
| `Report.BadgeActive` | `激活` | `active` | `gui.rp.badgeActive`（zh-CN.mjs:262 / en.mjs:262） |

**Confirm（1 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `Confirm.DefaultTitle` | `确认操作` | `Confirm` | `gui.confirm.defaultTitle`（zh-CN.mjs:422 / en.mjs:422） |

**窗口标题（3 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `PageSettings.WindowTitle` | `设置 — {n1}` | `Settings — {n1}` | `gui.app.titleSettings`（zh-CN.mjs:375 / en.mjs:375） |
| `PageAdd.WindowTitle` | `添加项目 — {n1}` | `Add project — {n1}` | `gui.app.titleAdd`（zh-CN.mjs:378 / en.mjs:378） |
| `PageAbout.WindowTitle` | `关于 — {n1}` | `About — {n1}` | `gui.app.titleAbout`（zh-CN.mjs:396 / en.mjs:396） |

**Common（1 键）**

| 原生键 | zh 值 | en 值 | 来源 |
|---|---|---|---|
| `Common.RequestFailed` | `本机服务没有在限定时间内响应——请稍后重试；如果一直出现，详情见诊断日志。` | `The local service did not respond in time — try again later; if it keeps happening, see the diagnostic log.` | 原生新增 |

### 2.4 复用的既有键（不改）

`Common.Cancel` `Common.Ok` `Common.Save` `Common.Close` `Common.Loading`（`gui.confirm.cancel` / `gui.confirm.ok` / `gui.common.save` / `gui.common.close` / `gui.common.loading` 的 P1 落点）；`PageList.Unreadable` `PageList.ActiveLabel` `PageList.StacksOnly` `PageList.Inactive` `PageList.StacksTip` `PageList.StacksChips`；`PageList.Fmt*` 五键；`PageList.EngineDown`（文案是通用词「引擎不可用」，键名带 `PageList` 前缀——不为改名去动 P1 的键，直接引用；P6 术语走查时再统一）；`Shell.WindowTitle`。

### 2.5 P2 不搬的 Vue 键（都有理由，实施记录的「与 Vue 对照的差异登记」照此写）

| Vue 键 | 为什么不搬 |
|--------|-----------|
| `gui.detail.navDomains` | 「领域」胶囊的文字（原生键名 `PageDetail.NavDomains`）。P2 页面上没有这枚胶囊（领域分区 P4 才交付），键不提前入表，**归 P4 入表**（§1.6 的随动清单；修订 2） |
| `gui.detail.navActivate` | Vue 界面零使用（胶囊用的是 `gui.rp.badgeActive`） |
| `gui.docs.title` | 「文档」胶囊随 P3 |
| `gui.rp.listActive` | Vue 界面零使用（连清单形态模板都没引用） |
| `gui.rp.pureEngine` `listStacks` `totalProfiles` `thName` `thType` `thTitle` `bundledTip` `listLegend` | 只在报告面板的「清单形态」模板里用（`ReportPanel.vue:138-170`）；现行 Vue 没有任何调用方会传入清单报告（§4.6、§7 R-1）。`gui.rp.thDepends` 领域分区也用（`components/DomainsSection.vue`），留给 P4 |
| `gui.pipeline.noIndexBar` | Vue 只在「加载中 / 取数失败」时拿它顶替显示（`PipelineBar.vue:38`）；原生这两种情况走状态面板，没有显示点 |

详情头的 doctor 芯片不引用 `PageList.DoctorTip`——Vue 详情头这枚芯片没有悬停提示（`DetailView.vue:126`），列表卡才有。列表页升级横幅用到的键（`PageList.UpgradeBanner` 等）P1 已入表，不属于本期增量。

### 2.6 字面量与符号（不是文案，照 Vue 写在代码里）

命令名 `doctor` `check` `off` `sync`（`OpsSection.vue:47-50`、`ActivateSection.vue:111`）；类型词 `business` `techstack` 与名称后的全角空格（U+3000；`ActivateSection.vue:95`、`:102`）；链的连接符（空格、箭头、空格）与栈列表的连接符 `、`（`ActivateSection.vue:108`、`ReportPanel.vue:31-32`）；报告键值行的字面量键名 `profile`（`ReportPanel.vue:29`、`:55`）；`REFUSED` 缺省判定词与 `?`（`ReportPanel.vue:25`）；修复行的等号两侧各一个空格（`ReportPanel.vue:132`）。Vue 模板里的字形符号（流水线点 `PipelineBar.vue:47`、状态符 `format.js:5`、历史行 `▾` `▸` `HistorySection.vue:50`）**不照搬成文案字符**，用图标或系统控件表达（§4.11）。

## 3. 消费的接口

### 3.1 统一口径（`engine/gui/server.js:184-202`）

项目类端点经 `projectAction` 包裹：项目未注册 → 404 `{ok:false,error:"项目不在注册表中"}`；成功 → 200 `{ok:true,result}`；失败 → `{ok:false,error}` 带状态码——`RootError` / `CheckUsageError` 与 `E-DOC` / `E-FIX` / `E-WIZ` 系是 400，其余 500；引擎不可用是 503（`getCore`，`server.js:104-115`）。项目 id 路由正则 `[0-9a-f]+`。请求体上限 1MB（`server.js:130`）。带 `histAction` 的端点在**成功返回时记史**——包括被门禁拒绝的激活（它是 200，§10.2 的历史文件里实测有 `result:"refused"` 的 activate 条目）。

### 3.2 端点表

| 端点 | `server.js` 行 | 请求体 | 响应 `result` | 记史 |
|------|----------------|--------|---------------|------|
| `GET /api/overview` | :333-355 | — | `{ok, projects:[行]}` | — |
| `PATCH /api/projects/{id}` | :281-302 | `{note}` 或 `{root}` | `{ok, project:{id,root,note,addedAt}}` | — |
| `GET /api/projects/{id}/profiles` | :303 | — | `{activation, profilesDirExists, profiles:[…]}` | — |
| `POST /api/projects/{id}/doctor` | :304 | 无 | doctor 报告 | — |
| `POST /api/projects/{id}/check` | :305 | 无（可选 `{name}`） | check 报告 | — |
| `POST /api/projects/{id}/activate` | :312-316 | `{business, stacks}` | 激活报告（`activated` / `refused`） | `activate` |
| `POST /api/projects/{id}/off` | :317 | 无 | off 报告 | `off` |
| `POST /api/projects/{id}/sync` | :318 | 无 | sync 报告 | `sync` |
| `POST /api/projects/{id}/fix` | :584-591 | `{code:"E-07", payload:{key,value}}` | `{fixed:{code,note}, report}` | `fix` |
| `GET /api/projects/{id}/history?limit=n` | :594 | — | **数组**，倒序 | — |
| `GET /api/projects/{id}/pipeline` | :558-578 | — | `{current, nextCommand, stages, reason}` | — |

P2 **不消费**：`POST .../{id}/use`（`server.js:306-310`；Vue 也未用）、`docs` 族（P3）、`funcview`（P4）。

### 3.3 各端点的字段（按实读 + 本轮实跑，样本见附录 A）

**总览行**（`server.js:336-353`；类型化 DTO `ProjectOverviewRow` 已有，`Infrastructure/EngineApi.cs:44-56`）

| 字段 | 类型 | 说明 |
|------|------|------|
| `id` `root` `note` | string | `note` 空串表示没有备注 |
| `engineVersion` | string \| null | 三级回退：仓内清单 → 仓内 cli 包 → 挂载文件的 `created_with`（`core.js:1218-1235`） |
| `engineVersionSource` | `"manifest"` \| `"cli"` \| `"created_with"` \| null | 只有 `created_with` 可能「落后」 |
| `active` | string | 激活的业务名；未激活是 `""` |
| `stacks` | string[] | |
| `doctor` | `{verdict, summary:{pass,warn,fail}}` | 计数对象，不是字符串（第一期教训） |
| `error` | string | **不可读项目只有** `id` `root` `note` `error` 四个字段 |

**PATCH**（`server.js:281-302`、`lib/registry.js:62-82`）：`note` 与 `root` 至少一项，否则 400；`root` 走 `validateRoot`（须存在且含 `.claude/` 或 `profiles/`，`core.js:31-41`）；新路径被别的注册项占用 → 400；改绑只换 `root` 指针，`id` / `note` / `addedAt` 不变。服务端**不 trim** 备注本轮实跑确认：发 `"   "` 存的就是三个空格——客户端先 trim（Vue 同款，`DetailView.vue:71`）。

**profiles**（`core.js:553-585`）

| 字段 | 类型 | 说明 |
|------|------|------|
| `activation.active` | string | 以 settings 为准；未激活 `""` |
| `activation.stacks` | string[] | |
| `profiles[].name` | string | 目录名（向导新建的名字规则是 `^[a-z][a-z0-9-]{1,31}$`，`lib/scaffold.js:109`） |
| `profiles[].type` | `"business"` \| `"techstack"` \| null | 解析失败时 null |
| `profiles[].title` | string \| null | |
| `profiles[].depends` | string[] | |
| `profiles[].active` / `inStack` | bool | `active` = 是当前业务；`inStack` = 在当前栈集里 |
| `profiles[].parseOk` / `parseError` | bool / string \| null | |
| `profiles[].origin` | `"project"` \| `"engine"` | `engine` = 引擎随发栈（项目仓没有的 techstack 从引擎根合并） |
| `profiles[].selectableAsStack` | bool | = `type === "techstack"` |

界面取数口径（`ActivateSection.vue:19-20`）：业务 = `parseOk && type==="business"`；栈 = `parseOk && type==="techstack" && selectableAsStack`。随发布包发的引擎根被注册成项目时，四个随发栈的 `origin` 是 `project`（它自己就是引擎根，不发生合并，`core.js:137`）。

**doctor 报告**（`core.js:524-539`）：`tool` `command:"doctor"` `version` `root` `ts` `verdict`（`PASS` / `WARN` / `FAIL`）`summary{pass,warn,fail}` `activation{active,stacks,mountsFileExists,recordCount}` `checks[{id,title,status,detail}]`（14 条，D-01 ~ D-14；`status` ∈ `pass` / `warn` / `fail`）。

**check 报告**（`core.js:905-916`）：同上头部 + `profile{name,type,chain}` `gate` `checks`（11 条，C-01 ~ C-11）。当前无激活项时抛 400：`未指定 profile 名且当前无激活项（E-02）：用法 check <name> 或先 /profile use`（`core.js:682`、`cli/lib/lang/zh-CN.js:160`）。

**激活报告**（`core.js:1034-1045`、`:1072-1080`、`:1133-1136`）三种结局：

| 结局 | 判别 | 字段 |
|------|------|------|
| 门禁拒绝 | `status:"refused"` + `verdict` + `summary` + `checkSummary` + `checks` + `reason`；`profile{name,type,chain:[]}`；**没有** `chain` | `core.js:1038-1042` |
| 挂载名冲突拒绝 | `status:"refused"` + `combo` + `chain` + `reason`；没有 `verdict` / `checks` | `core.js:1078-1079` |
| 成功 | `status:"activated"` | `combo{business,stacks}`（`stacks` = depends ∪ 直选，去重保序）`chain` `profile{name,type,chain}` `mode`（win32 缺省 `copy`）`mounts`（字符串数组，`src → dst (mode)`）`mountsRaw[{layer,src,dst,mode}]` `overrides[{dst,from,to}]` `cleaned` `claudemd` `warns[{code,msg}]` `note` |

参数错误在门禁之前就抛（400）：重复栈（E-CMB-3）、超过 8 个（E-CMB-3）、空组合（E-CMB-4）、业务名是技术栈（E-CMB-1）、栈名与业务同名（E-CMB-2）（`core.js:1015-1031`）。

**off 报告**（`core.js:1178`）：`status:"off"` `cleaned` `claudemd`（`created` / `rewritten`）`note`。
**sync 报告**（`core.js:1186`、`:1210-1211`）：有挂载记录 → `status:"synced"` `updated` `changed` `relinked` `symlinkChecked` `note`；无记录 → `status:"noop"` + `note`。
**fix 结果**（`server.js:584-591`、`lib/fixes.js:35-59`）：`{fixed:{code:"E-07",note}, report}`——`report` 是修完后对「当前业务或首个栈」的 **check 报告**（没有激活项时是 doctor 报告）。只认 `E-07` 一个码；`key` 必须在「当前缺失清单」里，否则 `E-FIX-2`（400）。

**history**（`lib/history.js:33-40`、`server.js:143-181`）：`limit` 缺省或非法 → 50，夹在 1 ~ 200；返回数组，新的在前；元素 `{ts, action, combo, result, summary, detail}`：

| action | combo | result | detail |
|--------|-------|--------|--------|
| `wizard` | `{business,stacks}` \| null | `activated` / `refused` / `scaffold-only` | `{git, mounts, warns, reason}` |
| `activate` | `{business,stacks}` \| null | `activated` / `refused` | `{chain, mounts, warns, reason}` |
| `off` | null | `off` | `{cleaned}` |
| `sync` | null | `synced` / `noop` | `{updated, changed, relinked}` |
| `fix` | null | `fixed` | `{code, note}` |
| `doc-edit` | null | `saved` | `{path, bytes}` |

`ts` 是 UTC ISO（`lib/history.js:24`）。`summary` 由服务端按语言生成。**引擎不可用时 history 照常可读**（它不经过 `getCore`，本轮实跑，§10.2 第四轮）。落盘的旧行可能是更早的格式——Vue 专门有旧摘要改写逻辑（`HistorySection.vue:31-36`），所以 `detail` / `combo` / `result` 的历史形态无法在隔离实例里采全，**历史条目按弱契约读**（§3.4）。

**pipeline**（`lib/pipeline.js:87-108`）

| 字段 | 类型 | 说明 |
|------|------|------|
| `current` | 阶段 id \| `"delivered"` \| null | null = 无索引或不可解析 |
| `nextCommand` | string \| null | 首个未完成阶段的命令 |
| `stages` | `[{id,title,status,command}]` | 固定五段：`design` / `gate1` / `backend` / `frontend` / `gate2`；`status` ∈ `complete` / `in_progress` / `pending`；无索引时是空数组 |
| `reason` | `null` \| `"no-index"` \| `"bad-yaml"` \| `"no-modules"` | 界面只区分前两种（`PipelineBar.vue:39`）；`no-modules` 时 `current` 并不为 null，不显示 |

阶段标题是服务端文案：`设计 D0-D4`、`Gate 1`、`后端 B1-B7`、`前端 F1-F4`、`Gate 2`（`cli/lib/lang/zh-CN.js:346-348`）；命令 `/design` `/validate` `/feature`。数据源先读仓根 `workspace/INDEX.md`，再读激活业务的 `workspace.index`（`server.js:568-577`）。**项目目录不存在时它不报错**，返回 `current:null, reason:"no-index"`（§10.2 第二轮）。

### 3.4 `Infrastructure/EngineApi.Project.cs`（P2-11）

`EngineApi` 改 `partial`（现为单文件 `sealed class`，`Infrastructure/EngineApi.cs:65`）；新端点方法与 DTO 同放 P2 的分域文件；**既有方法签名不动**（`EngineApi.cs:84-140`）。

| 方法 | HTTP | 返回 | 说明 |
|------|------|------|------|
| `PatchProjectNoteAsync(id, note)` | PATCH `api/projects/{id}` `{note}` | `ProjectEntry` | 既有 DTO（`EngineApi.cs:41`） |
| `PatchProjectRootAsync(id, root)` | PATCH 同上 `{root}` | `ProjectEntry` | |
| `GetProfilesAsync(id)` | GET `.../profiles` | `ProfilesResult`（强类型） | |
| `GetPipelineAsync(id)` | GET `.../pipeline` | `PipelineResult`（强类型） | |
| `PostProjectActionAsync(id, action)` | POST `.../{doctor\|check\|off\|sync}` | `JsonElement` | `action` 在方法内对四个值做白名单校验，不拿自由文本拼 URL。既有 `SyncAsync`（`EngineApi.cs:128-131`）丢弃结果，不改它，新方法供需要报告的调用方用 |
| `ActivateAsync(id, business, stacks)` | POST `.../activate` | `JsonElement?` | **既有**（`EngineApi.cs:136-140`），直接复用 |
| `FixAsync(id, code, key, value)` | POST `.../fix` | `JsonElement` | |
| `GetHistoryAsync(id, limit)` | GET `.../history?limit=` | `List<JsonElement>` | 弱契约 |

DTO（强类型的两个——形状稳定、每次由现行代码现算，本轮实跑取样确认）：

```
record ProfilesResult(ProfilesActivation Activation, List<ProfileItem> Profiles)
record ProfilesActivation(string Active, string[] Stacks)
record ProfileItem(string Name, string? Type, string? Title, string[] Depends, bool Active, bool InStack,
                   bool ParseOk, string? ParseError, string Origin, bool SelectableAsStack)
record PipelineResult(string? Current, string? NextCommand, List<PipelineStage> Stages, string? Reason)
record PipelineStage(string Id, string Title, string Status, string Command)
```

**弱契约用 `JsonElement` + 容错读取**（D-WN-18.2）：doctor / check / activate / off / sync / fix 的结果与历史条目。`Deserialize<T>` 遇到形状不符会整体转成契约异常（`EngineApi.cs:171-185`），第一期把计数对象建成字符串导致「有项目即整页空白」（`02-impl-pages.md:139-141`）——报告类一律不强类型化。读 `JsonElement` 时的统一口径：`TryGetProperty` + `ValueKind` 判别，缺键或类型不符按缺省值（对象 → 无、数组 → 空、字符串 → null、数字 → 0），不抛。

**每个新方法与新 DTO 都要用真实形态数据验证**（D-WN-18.3）：由冒烟的夹具覆盖（§5），验证方式写进实施记录。

### 3.5 错误短句怎么呈现（P2-12）

| 来源 | 判别 | 呈现 |
|------|------|------|
| 服务端拒绝 | `EngineApiException`（`EngineApi.cs:12-15`），`Message` 是服务端按当前语言给的短句 | **原样显示、不翻译、不截断**（D-WN-15.10），套在上下文键里 |
| 引擎不可用 | `EngineApiException.StatusCode == 503` | 状态面板文本 = `PageList.EngineDown`，副文本 = 服务端短句（沿列表页口径，`ViewModels/ProjectListViewModel.cs:257-263`） |
| 本机服务无响应 / 超时 / 载荷契约异常 | 其它异常 | 原始异常（类型、消息、栈首帧）写 `ServerHost.Log`；界面给 `Common.RequestFailed` 套在上下文键里（D-WN-15.9：不得静默，也不让英文堆栈消息直达界面） |

各场景的落点（短句为本轮隔离实例实测原文，`engine/gui/server.js` 行见 §3.2）：

| 场景 | HTTP | 服务端短句（zh） | 落点 |
|------|------|------------------|------|
| 未激活项目点 check | 400 | `未指定 profile 名且当前无激活项（E-02）：用法 check <name> 或先 /profile use` | 就地红字 + 错误消息条：`Ops.KindFailed`（`check`，短句） |
| 改绑到不存在的路径 | 400 | `--root 路径不存在：<绝对路径>` | 错误消息条 `PageDetail.RebindFailed`；改绑面板**保持展开** |
| 改绑到非引擎目录 | 400 | `--root 不是引擎仓（既无 .claude/ 也无 profiles/）：<路径>` | 同上 |
| 改绑到已被占用的路径 | 400 | `该路径已被其他注册项占用：<路径>` | 同上 |
| 备注保存失败 | 400 / 404 | 如 `项目不在注册表中` | 错误消息条 `PageDetail.NoteFailed` |
| 重新激活被拒 | **200** | result 里 `reason`：`check(<名>) 存在 FAIL，禁止激活（engine-cli check <名> 查看明细）` | 错误消息条 `PageDetail.ReactivateFailed`（原因）——**Vue 这里仍报成功**，见 §9 V-1 |
| 重新激活遇到空组合（项目落后但未激活） | 400 | `空组合等价 off——请直接使用 off（E-CMB-4）` | 同上，短句直显 |
| 激活被门禁拒绝 | **200** | result `status:"refused"` | 报告面板（`REFUSED` + 原因 + 检查明细）+ 错误消息条 `Activate.RefusedToast` |
| 激活请求本身出错 | 400 | `stacks 含重复项（E-CMB-3）` 等 | 错误消息条 `Activate.FailedToast` |
| off / sync / doctor 失败 | — | 服务端短句 | `Activate.OffFailed` / `Ops.KindFailed` |
| 修复键不在缺失清单 | 400 | `E-FIX-2：<键> 不在当前缺失清单（缺失项：<清单或「无」>）` | 错误消息条 `Report.FixFailed` |
| 修复码不在白名单 | 400 | `未知修复码：<码>（白名单：E-07）` | 同上 |
| 修复载荷非法 | 400 | `E-07 payload 需要 {key: 大写环境变量名, value: 字符串}` | 同上 |
| 引擎不可用 | 503 | `路径不存在或非目录：<路径>（E-ROOT-1）` 或 `自动探测失败：…（E-ROOT-2）` | 见上表 |

## 4. 原生实现选型

### 4.1 文件计划（P2-13；命名承 D-WN-20.1，命名空间只有 `EngineGuiWinUI` 一个）

| 文件 | 内容 |
|------|------|
| `Views/ProjectDetailPage.xaml(.cs)` | 详情页壳：页头导航行、项目头、分区列、消息条、页级状态面板 |
| `ViewModels/ProjectDetailViewModel.cs` | 页头投影（标题 / 副行 / 芯片 / 工具钮 / 内联面板状态）、`ProjectNavState`、`ProjectChange` |
| `Views/Sections/DetailSectionRegistry.cs` | 分区登记表 + `IProjectSection` + `IDetailSectionHost` |
| `Views/Sections/PipelineBarSection.xaml(.cs)` | 流水线条（分区 VM 同文件） |
| `Views/Sections/OpsSection.xaml(.cs)` | 状态与操作 |
| `Views/Sections/ActivateSection.xaml(.cs)` | 激活 |
| `Views/Sections/HistorySection.xaml(.cs)` | 历史 |
| `Views/Controls/SectionBox.xaml(.cs)` | 分区容器 |
| `Views/Controls/StatePanel.xaml(.cs)` | 加载 / 空 / 失败面板 |
| `Views/Controls/ReportPanel.xaml(.cs)` | 报告面板（形态判定与 E-07 修复表单） |
| `Views/ConfirmDialog.xaml(.cs)` | 确认对话框（二选 + 多选） |
| `Infrastructure/EngineApi.Project.cs` | §3.4 |
| `Infrastructure/NativeClipboard.cs` | 剪贴板 |
| `Infrastructure/LocalTime.cs` | 本地化时间 |
| `Views/NavigationRegistry.cs`、`MainWindow.xaml(.cs)`、`Views/PageBase.cs`、`Views/ProjectListPage.xaml(.cs)`、`ViewModels/ProjectListViewModel.cs`、`Views/SettingsPage.xaml.cs`、`App.xaml`、`Strings/{zh-CN,en-US}/Resources.json` | 外壳改造与等价重构（§4.12），串表 +100 键 |

工程结构变了，`engine/gui-winui/README.md` 的结构段要同步（D-WN-21.3）。

### 4.2 页面骨架与布局（遵守 README「布局约定」，`engine/gui-winui/README.md:69-79`）

```
ProjectDetailPage
└ Grid（Padding 24,10,24,0）两行：Auto 消息条 ｜ * 内容区
  ├ InfoBar      DetailMsgBar            滚动区之外常驻（沿 Views/ProjectListPage.xaml:33-40）
  ├ ScrollViewer DetailScroll            HorizontalScrollMode=Disabled、HorizontalScrollBarVisibility=Disabled
    └ Grid       DetailContent           同一格子里两块，按页级状态切 Visibility
      ├ StackPanel DetailNormal          Spacing=16、Padding 0,6,0,24（加载完成才有内容）
      │ ├ Grid     DetailTop             返回链接（左）｜ DetailNavPills（右，ItemsRepeater + WrapLayout）
      │ ├ Border   DetailHead            CardBorderStyle
      │ └ StackPanel SectionsHost        分区列（按登记表生成）
      └ StackPanel DetailFailed          加载态 / 失败态：DetailBackLink + StatePanel（DetailState）
```

- 页头不吸顶，整页只有一个滚动容器；分区内部不嵌套滚动（D-WN-17.2）。
- **锚点滚动**（P2-06）：点胶囊 → 目标 = `DetailScroll.VerticalOffset` + 分区标题左上角相对 `DetailScroll` 的纵坐标 − 8 像素，夹到不小于 0 → `DetailScroll.ChangeView(null, 目标, null)`（重载与返回值语义见 WinUI 文档：返回 `true` 表示视图已改，`false` 表示未改；本机 XML 文档行号见 §10.3）。返回 `false` 时记一条日志。页面内容不够高时滚到头为止（与 `scrollIntoView` 的钳制一致，`DetailView.vue:38-41`）。
- 锚点胶囊每枚是一个 Button（套芯片样式），`AutomationProperties.Name` = 胶囊文字（取自分区登记表的胶囊键，§1.6）；返回链接是 `HyperlinkButton`（AutomationId `DetailBackLink`，名称 = `PageDetail.Back`）。
- 加载态与失败态：内容区里只放返回链接和页级状态面板，项目头与分区列不渲染——失败时仍能点「← 项目列表」回去，返回链接的位置与正常态相同。
- `SectionsHost` 之外不放任何占位；P3 / P4 的分区届时由登记表带进来。

### 4.3 项目头（P2-14）

对照 `views/DetailView.vue:115-150`：

| 行 | 内容 | 控件与约定 |
|----|------|-----------|
| 1 | 标题 | `DetailTitle`：`BodyStrongTextBlockStyle`，`note` 为空用路径；单行省略；悬停提示 = 路径 |
| 2 | 副行 | `DetailSub`：`MonoCaptionStyle`，可选中文本；Run 1 = 路径；Run 2 = ` · {尾注}`（不可读行、或总览行没有 `engineVersion` 时不出现，`format.js:10`、`DetailView.vue:118`）。落后时尾注用 `SystemFillColorCautionBrush`，悬停提示同列表卡（`ViewModels/ProjectListViewModel.cs:91-105`） |
| 3 | 芯片 | `DetailChips`：ItemsRepeater + `WrapLayout`，用与列表卡同一个 `ChipTemplate`、`ChipVm` 和同一套芯片组装函数（§4.12），所以文本与列表卡逐字相同：doctor 判定（`doctor <verdict>`，按判定选 ok / warn / fail 芯片样式）；已激活 → `激活: <业务名>`，仅有栈 → `仅技术栈`，否则 `未激活`（§7 R-17）；有栈时再一枚 `栈 <a, b>`（`PageList.StacksChips`，提示 `PageList.StacksTip`）。不可读行 = 一枚 `ChipFail`（`PageList.Unreadable`）+ 其后 `DetailErrorText`（`CaptionTextBlockStyle`、`SystemFillColorCriticalBrush`、可换行） |
| 4 | 工具钮 | `DetailTools`：`DetailNoteBtn`、`DetailRebindBtn`（系统默认 Button）；`DetailReactivateBtn`（`QuietButtonStyle`，对应 Vue 的 `ghost`，`DetailView.vue:138`）——**仅当版本落后时出现**（判定 = `engineVersionSource == "created_with"` 且版本与当前引擎不同，`format.js:11-12`、`ViewModels/ProjectListViewModel.cs:87-90`） |
| 5 | 备注编辑 | `DetailNoteEdit`（默认折叠）：Grid 三列——输入列 `Width="*" MaxWidth="760"`、保存钮、取消钮 |
| 6 | 改绑面板 | `DetailRebindEdit`（默认折叠）：同上三列 |

行为（逐条对齐 `DetailView.vue:62-99`、`:44-59`）：

| 操作 | 行为 |
|------|------|
| 点「备注」 | 面板未开：预填当前备注、展开、按钮文字变「收起备注」。已开：收起（不保存） |
| 保存备注 | 请求体 `{note: 输入.trim()}`（空串 = 清除）。成功：收起、成功消息 `PageDetail.NoteSaved`（4 秒自动收）、`RequestRefresh`。失败：错误消息 `PageDetail.NoteFailed`，面板保持展开 |
| 输入框回车 = 保存，Esc = 收起不保存 | 既例 `Views/AddProjectPage.xaml.cs:38-45` |
| 点「修改路径」 | 面板未开：预填当前路径、展开。已开：收起。按钮文字不变 |
| 应用改绑 | 输入 trim 后与当前路径相同 → 直接收起，不发请求。否则请求体 `{root}`。成功：收起、成功消息 `PageDetail.RebindSaved`、`RequestRefresh`。失败：错误消息 `PageDetail.RebindFailed`，面板保持展开 |
| 点「重新激活」 | 请求体 `{business: row.Active \|\| null, stacks: row.Stacks \|\| []}`（原组合幂等重放）。进行中：禁用、文字 `PageDetail.Replaying`。成功（`status != "refused"`）：成功消息 `PageDetail.ReactivatedToast`、`RequestRefresh(Overview)`。**被拒**（`status == "refused"`）：错误消息 `PageDetail.ReactivateFailed`（`reason`）——与 Vue 的差异见 §9 V-1。请求抛错：错误消息 `PageDetail.ReactivateFailed`（短句） |
| 两个面板互相独立 | 可以同时展开（Vue 是两个独立的开关） |
| 进行中互斥 | 页头的三个写操作（保存备注 / 应用改绑 / 重新激活）任一进行中时，页头的其余写钮一并禁用（D-WN-15.5） |

「重新激活」**不弹报告面板、不先 sync**：Vue 详情页这条路径就是一次 activate（`DetailView.vue:51`），与列表页升级横幅的「sync → activate」是两条路径（`ListView.vue:42-43`）。

### 4.4 流水线条（P2-15）

对照 `components/PipelineBar.vue:38-55`。容器 `SectionBox`（无标题，`Prefix=Pipeline`），内含一行 Grid 三列（`Auto ｜ * ｜ Auto`，列距 10）：

| 状态 | 呈现 | 条件 |
|------|------|------|
| 加载 | `StatePanel` 加载态（`Common.Loading`） | 取数在途 |
| 失败 | `StatePanel` 失败态（短句 / 引擎不可用 / `Common.RequestFailed`，§3.5） | 取数抛错；不发消息条（Vue 也不发） |
| 无索引 | 一行次级色文字 `PipelineNoIndexText` = `Pipeline.BarPrefix` + （`reason == "bad-yaml"` ? `Pipeline.BadYaml` : `Pipeline.NoIndex`） | 成功且 `current == null` |
| 已交付 | `PipelineLabel` + `PipelineTrack` + 一枚 `ChipOk` 芯片（`Pipeline.Delivered`） | `current == "delivered"` |
| 进行中 | `PipelineLabel` + `PipelineTrack` + 一枚 plain 芯片 `PipelineCurrent`（`Pipeline.Current`，阶段标题）+ 命令 `PipelineCommand`（`MonoCaptionStyle`、可选中文本）+ `PipelineCopyBtn`（`QuietButtonStyle`） | 其它 |

- **阶段点** `PipelineTrack`：横向 StackPanel，列距 7，每段一个 `FontIcon`（`SymbolThemeFontFamily`、14 号）。图标与颜色见 §4.11（三态三形三色，对应 Vue 的 `●` `◉` `○`，`PipelineBar.vue:47`）。每个点的 `AutomationProperties.Name` = `Pipeline.StageTip`（阶段标题，`status` 原词），同时作悬停提示——与 Vue 的 `:title` 同文（`PipelineBar.vue:46`）。当前阶段（`id == current`）外加一圈 1.5 像素强调色圆环（`Border`），不只靠颜色区分；已交付时没有当前阶段，不出圆环。
- 阶段标题、状态、命令全部是服务端数据，客户端不重造；`currentTitle()` 的回退是「找不到对应阶段时显示已交付」（`PipelineBar.vue:20-23`）。
- **复制**：`NativeClipboard.TrySetText(命令)`。成功 → 成功消息 `Pipeline.Copied`（4 秒自动收）；失败 → 成功消息 `Pipeline.ManualCopy`（Vue 的降级分支也是普通消息，`PipelineBar.vue:31-33`）。命令为空时不显示命令与复制钮。
- Vue 把「加载中」和「取数失败」都显示成无索引行（`pipe === null`，`PipelineBar.vue:38`）；原生分成三态（§9 V-3）。
- 取数时机：第一次拿到非空 `row` 时取一次；**不可读行也取**（Vue 不看 `project.error`；项目目录没了服务端返回无索引，§3.3）。之后的刷新不重取。

### 4.5 状态与操作（P2-16）

对照 `components/OpsSection.vue:40-54`。容器 `SectionBox`（`Prefix=Ops`，标题 `Ops.Title`）：

| 状态 | 呈现 |
|------|------|
| 不可读 | 只显示 `OpsUnreadableText`（`Ops.Unreadable`，`SystemFillColorCriticalBrush`），没有按钮 |
| 正常 | `OpsActions`：`OpsDoctorBtn` `doctor`、`OpsCheckBtn` `check`、`OpsOffBtn` `off`（默认 Button + `SystemFillColorCriticalBrush` 前景，对应 `danger`）、`OpsSyncBtn` `sync`；其后 `OpsBusy`（`ProgressRing`，18 像素，默认折叠）；`OpsErrText`（就地错误，默认折叠） |
| 报告 | `ReportPanel` 一份，`IdPrefix = "OpsReport"`，没有报告时不在树上 |

`run(kind)`（对齐 `OpsSection.vue:16-37`）：

1. `kind == "off"` 先弹确认对话框：标题 `Ops.OffConfirmTitle`、正文 `Ops.OffConfirmMsg`（路径）、确认钮 `Ops.OffConfirmBtn`。取消则什么也不做。
2. 清就地错误；**进行中**：四个按钮一起禁用、`OpsBusy` 显示（Vue 没有进行中态，D-WN-15.5 要求补上；§9 V-6）。
3. 成功：报告标题 = `Ops.ReportTitle`（`kind`，路径）；报告面板显示；`RequestRefresh(kind == "off" ? ActivationOff : Overview)`。doctor / check 是只读的，但 Vue 也刷新总览（`OpsSection.vue:23-25` 的注释写明是修过的缺陷），照做。
4. 失败：就地文本 = 错误消息 = `Ops.KindFailed`（`kind`，短句），错误消息手动关（Vue 两处都显示，`OpsSection.vue:26-30`、`:51`）。
5. 报告面板里做了修复：面板把 `report` 换成修复返回的新报告，分区再 `RequestRefresh(Overview)`（`OpsSection.vue:34-37`）。

关闭报告：`OpsReportCloseBtn` → 面板从树上消失。

### 4.6 报告面板 `ReportPanel`（P2-17；`components/ReportPanel.vue:18-101` 逐函数平移）

属性：`IdPrefix`（字符串）、`Title`、`Report`（`JsonElement?`）、`ProjectId`。事件：关闭；已修复（带新报告）。所有 AutomationId 在赋 `IdPrefix` 后统一拼装（§4.13）。面板是分区里的一块内嵌卡（`CardBackgroundFillColorSecondaryBrush` 底、圆角 8、内边距 12、上边距 10）：头行 = 标题（`BodyStrongTextBlockStyle`）+ 右侧关闭钮（`QuietButtonStyle`，`Common.Close`）。

**形态判定**（照 `ReportPanel.vue:18-71` 平移；真值判定按 JS 语义——`0`、空串、`null` 为假）：

| 顺序 | 条件 | 形态 |
|------|------|------|
| 1 | `r` 不是对象（含数组、`null`） | 兜底 |
| 2 | `r.checks` 是数组，或 `r.status == "refused"` | **逐项检查** |
| 3 | `r.command == "list"` | **清单**（见下） |
| 4 | `r.command` ∈ `use` `activate` `off` `sync` | **写操作** |
| 5 | 其余 | 兜底 |

- **逐项检查**：判定芯片 = `r.verdict`，没有则 `status == "refused"` 时给 `REFUSED`，否则给 `status` 或 `?`；样式按 `verdictClass`（`PASS` 绿、`WARN` 琥珀、其余红，`format.js:4`）。计数 = `r.summary` 或 `r.checkSummary`（没有就不显示）：三个「图标 + 数字」——对勾 + `pass`、警告 + `warn`、叉 + `fail`，中间以「空格·空格」相连。键值行按顺序：`profile`（`名称（类型）` + 可选的 ` · 链 …`，`Report.ChainLine`）→ 组合（`Report.Combo`：`Report.ComboValue`，业务为空给 `Report.None`，栈用 `、` 连接）→ 链（`Report.Chain`，仅当有 `chain` 且没有 `combo`）→ 激活（`Report.Activation`：业务 + 可选 `Report.StackJoin`，或 `Report.StacksOnlyList`）→ 原因（`Report.Reason`）→ 门禁（`Report.Gate`）。检查行：图标 + 编号（等宽、强调色）+ 标题（加粗）+ 说明（次级色、可换行、可选中）；`warn` 行底色 `SystemFillColorCautionBackgroundBrush`、`fail` 行 `SystemFillColorCriticalBackgroundBrush`。
- **写操作**：状态芯片 = `r.status` 原词（plain 样式；`actionStatusClass` 只认 `ok` / `fail`，实际取值 `activated` / `off` / `synced` / `noop` 都落 plain，`ReportPanel.vue:73`）。键值行按顺序：原因（值用 `SystemFillColorCautionBrush`）→ 组合 → 链 → `profile`（这一形态下值只有名称，`ReportPanel.vue:55`）→ 复制更新（`r.updated` 存在时；`Report.CopyUpdated`：`Report.CopyUpdatedValue`，四个数依次 `updated` `changed` `symlinkChecked` `relinked`）→ 清理旧挂载（`r.cleaned` 为真时；`Report.Cleaned`：`Report.CountItems`）。块：挂载（`Report.MountsBlock`，体用等宽）、跨层覆盖（`Report.OverridesBlock`，每行 `dst: from → to`）、告警（`Report.WarnsBlock`，每行 `[code] msg`，标题与正文用 `SystemFillColorCautionBrush`）；每块 = 标题行（次级色）+ 正文（可换行、可选中）。末尾若有 `note`，一行次级色说明。
- **清单形态**：判定逻辑照搬（能识别出 `list`），但 **P2 不渲染表格**，与兜底一样显示原始 JSON。理由：现行 Vue 里没有任何调用方会传清单报告——`ReportPanel` 只有两个宿主（`OpsSection.vue:53`、`ActivateSection.vue:113`），都只传 doctor / check / activate / off / sync 的结果；`command === 'list'` 只出现在判定函数自己（本轮 grep，§10.3）。这与 D-WN-16 的字面「三形态」不同，登记在 §7 R-1。
- **兜底**：原始 JSON 文本。
- **原始 JSON 折叠**：`Expander`，标题 `Report.RawJson`；内容 = 两格缩进的 JSON 文本（等宽、可换行、可选中）。序列化用 `WriteIndented` + `UnsafeRelaxedJsonEscaping`（否则中文会被转成 `\uXXXX`，与 JS 的 `JSON.stringify(x, null, 2)` 不一致）。
- **E-07 修复表单**（`ReportPanel.vue:77-101`）：在逐项检查形态里，找 `id == "C-08"` 且 `status != "pass"` 且说明含 `E-07` 的那一条；从它的 `detail` 里用正则 `\b[A-Z][A-Z0-9_]{2,}\b` 取环境变量名，按首次出现的次序去重（这是 `ReportPanel.vue:81` 的意图写法；仓里这一行实际写坏了，见 §7 R-16——原生按意图写法实现）。每个键一行：键名（等宽）+ 等号（两侧各一个空格）+ 输入框（占位 `Report.EnvPlaceholder`）+ 按钮（`Report.ApplyFix`，写入中变 `Report.Writing`；输入 trim 后为空或写入中时禁用）。点按钮：请求体 `{code:"E-07", payload:{key, value}}`；成功 → 成功消息 `Report.FixDone`（`fixed.note`，4 秒自动收）+ 上抛新报告；失败 → 错误消息 `Report.FixFailed`。输入框回车等同点按钮。
- Vue 面板里的内滚（表格 380、块体 220、原始 JSON 320 像素上限，`styles.css:267`、`:282`、`:288`）不随迁：原生整块撑开（D-WN-17.2 不嵌套滚动）。

### 4.7 激活区（P2-18）

对照 `components/ActivateSection.vue:84-115`。容器 `SectionBox`（`Prefix=Activate`，标题 `Activate.Title`）：

| 状态 | 呈现 |
|------|------|
| 不可读 | 只显示 `ActivateUnreadableText`（`Activate.Unreadable`，`SystemFillColorCriticalBrush`） |
| 加载 | `StatePanel` 加载态 |
| 取数失败 | `StatePanel` 失败态（文本 = `Activate.LoadFailed`（短句 / 引擎不可用 / `Common.RequestFailed`））**并且**发同文错误消息条（Vue 只发消息、分区停在「加载中…」，`ActivateSection.vue:39-41`、`:88`；§9 V-5） |
| 已加载 | 业务组 + 技术栈组 + 底部行 + 报告面板 |

| 部件 | 内容 |
|------|------|
| 业务组 | 组标题 `Activate.BusinessTitle`；`ActivateBizList`：首项 `ActivateBizNone`（`RadioButton`，「不选业务（仅技术栈）」），其后每个业务一枚 `RadioButton`（`GroupName` 统一，沿 `Views/OnboardingDialog.xaml:34-42` 的做法）。可见文字 = `名称　来源 · business` + （当前激活 ? `Activate.CurrentlyActive`）；来源 = `origin == "engine"` ? `Activate.OriginEngine` : `Activate.OriginLocal`。`AutomationProperties.Name` = 档案名 |
| 技术栈组 | 组标题 `Activate.StacksTitle`；`ActivateStackList`：每个可选栈一枚 `CheckBox`。可见文字 = `名称　来源 · techstack`，命中「链内」时追加一枚 plain 芯片（`Activate.InChain`）。`AutomationProperties.Name` = 档案名 |
| 底部行 | `ActivatePreviewText`（空组合 → `Activate.EmptyCombo`；否则 `Activate.ChainPreview`，链以「空格、箭头、空格」连接）；`ActivateApplyBtn`（`AccentButtonStyle`；进行中文字 `Activate.Applying`，否则 `Activate.ApplyBtn`；空组合或进行中时禁用，空组合时悬停提示 `Activate.EmptyComboTitle`）；`ActivateOffBtn`（默认 Button + 危险色前景，字面量 `off`） |
| 报告 | `ReportPanel` 一份，`IdPrefix = "ActivateReport"` |

**选择与链推演**（`ActivateSection.vue:19-28`；「本地链预演为展示用途，权威以 core 返回为准」）：

- 初值来自 `/profiles`：业务 = `activation.active`（没有则不选）；勾选 = `activation.stacks` 的全部。
- 最终栈 = 业务的 `depends` 在前 ⊕ 勾选增量，保序去重；链 = 最终栈 + （业务，若选了）。
- 「链内」芯片：选了业务、且该栈在业务的 `depends` 里。
- 边界（与 Vue 一致）：`activation` 里有、但不在可选清单里的名字（业务解析失败、栈不可选）——界面上没有对应的单选 / 复选项，但它仍在选择集合里，预览与应用请求都带着它。

| 操作 | 行为 |
|------|------|
| 应用激活 | 空组合或进行中直接返回。请求体 `{business: 业务或 null, stacks: 勾选}`。成功：报告标题 `Activate.ReportTitle`（路径）；`status == "refused"` → 错误消息 `Activate.RefusedToast`，否则成功消息 `Activate.DoneToast`（4 秒自动收）；`RequestRefresh(Overview)`。失败：错误消息 `Activate.FailedToast` |
| off | 确认对话框（标题 / 正文 / 确认钮用 `Ops.OffConfirm*` 三键，`ActivateSection.vue:66`）→ 请求成功 → 成功消息 `Activate.OffToast` → `RequestRefresh(ActivationOff)`。**不弹报告面板**（Vue 这条路径不设报告）。失败：错误消息 `Activate.OffFailed` |
| 收到 `SetRow(row, ActivationOff)` | 清掉本区报告面板（对齐 Vue 的 `load()`，`ActivateSection.vue:31`），重新取 `/profiles`，选择复位为服务端现状。覆盖两种来源：本区 off、状态与操作区的 off。Vue 在后者之后不复位（选择仍显示旧值，§9 V-7） |
| 收到 `SetRow(row, Overview)` | 不动选择与报告面板（用户正在选的组合不被刷新冲掉，与 Vue 一致），只更新不可读态与报告标题里的路径。还没取过数而此刻行已可读（例如改绑成功之后）时在这时取数——Vue 只在项目 id 变化时取一次（`ActivateSection.vue:43`），改绑后不会重取 |
| 报告面板里做了修复 | 换成新报告 + `RequestRefresh(Overview)` |

### 4.8 历史（P2-19）

对照 `components/HistorySection.vue:40-58`。容器 `SectionBox`（`Prefix=History`，标题 `History.Title`）：

| 状态 | 呈现 |
|------|------|
| 加载 | `StatePanel` 加载态 |
| 失败 | `StatePanel` 失败态（短句；不发消息条）。Vue 是按空列表显示（`HistorySection.vue:17-18`），§9 V-4 |
| 空 | `StatePanel` 空态（`History.Empty`） |
| 有条目 | `HistoryList` + `HistoryMoreBtn`（够数才出现）+ `HistoryLegend` |

- **行** = 一个 `Expander`（系统折叠控件；默认模板自带箭头与键盘 / 读屏支持，D-WN-17.9）。头行 Grid 四列 `96 ｜ 74 ｜ * ｜ 自动`：时间（次级色）、动作芯片、摘要、系统箭头。展开内容 = `HistoryDetailText`：两格缩进的 `detail` JSON（等宽、可换行、可选中）。同一时刻只有一行展开（`openKey` 语义，`HistorySection.vue:46`）。
- **列表宿主**：`ItemsRepeater` + `StackLayout`。它放在页面的纵向 `StackPanel` 里拿到的是无限高，**实际不虚拟化**；上限 200 行、每行五六个轻量元素，可接受——与 D-WN-17.7 的字面不同，登记在 §7 R-2。
- **时间**（`timefmt.mjs:17-27` 的对应物，`Infrastructure/LocalTime.cs`）：UTC ISO → 本地时区 → 界面语言短格式。空值 → 空串；解析不了 → 原串。格式按两种界面语言各钉一条（与 JS `Intl.DateTimeFormat(locale, {dateStyle:'short', timeStyle:'short'})` 的输出逐字对齐，本轮两边的实测输出见 §10.3）：`zh-CN` → `yyyy/M/d HH:mm`，中间一个空格；`en` → `M/d/yy` + 逗号 + 空格 + `h:mm tt`（`timefmt.mjs:14` 的注释给的样例「2026/11/12 16:30」「11/12/26, 4:30 PM」与这两条一致）。取本地时间用 `DateTimeOffset.ToLocalTime()`——不要直接截 UTC 串（Vue 修过的 8 小时偏差，`HistorySection.vue:37`）。
- **动作芯片**（`HistorySection.vue:28-30`）：孵化（`History.ActionWizard`）/ 激活（`History.ActionActivate`）= `ChipOk*`；摘除（`History.ActionOff`）/ 修复（`History.ActionFix`）= `ChipWarn*`；同步（`History.ActionSync`）/ 改文档（`History.ActionDocEdit`）/ 其它 = plain；芯片悬停提示 = `action` 原码；标签不认识的动作直接显示原码。
- **旧格式摘要改写**（`HistorySection.vue:32-36`，纯逻辑平移）：依次 ① ` ⊕ […]` → `History.LegacyStackJoin`（方括号里按逗号拆开、去空白、`、` 连接）② `∅` → `History.LegacyNone` ③ 结尾的 ` · activated` → `History.LegacyActivated` ④ 开头的 `sync · ` → `History.LegacySyncPrefix`。.NET 正则的 `^` `$` 不带 `Multiline` 时在末尾换行前也能匹配，要写成 `\A` 与 `\z` 才等于 JS 不带 `m` 标志的 `^` `$`。
- **展开更多**：条目数 ≥ 当前 `limit` 时显示，文字 `History.More`（`limit` 是 20 给 50，否则给 200）；点击把 `limit` 置为该数并重取。初次取 20 条。
- **刷新**：每次 `SetRow` 都重取（保留当前 `limit`，不保留展开行）。Vue 只在挂载时取一次，页面上做完操作历史不动（`HistorySection.vue:21`；§9 V-2）。

### 4.9 确认对话框 `ConfirmDialog`（P2-20；`components/ConfirmDialog.vue`、`store.js:18-48`）

`ContentDialog` 实现，两种形态一起交付（D-WN-16）：

| 形态 | 入口 | 结果 | 关闭途径 |
|------|------|------|----------|
| 二选 | 标题、正文、确认钮文字 | `Task<bool>` | 取消钮 = 取消；**Esc = 取消**；**回车 = 确认**；**点对话框外的遮罩不关闭** |
| 多选 | 标题、正文、若干「标签 + 值」 | `Task<string?>`（选中值；取消为 null） | 各选项钮；**Esc = 取消**；**不绑回车**（防误触，`store.js:34`）；**点遮罩不关闭** |

约定（README 与 D-WN-17.8 的对话框四条）：

- `XamlRoot` 由调用方显式传入（调用方是页面或分区控件，传自己的 `XamlRoot`，既例 `Views/ProjectListPage.xaml.cs:82`）。
- **页脚自绘**：不用 `ContentDialog` 的内置按钮（内置固定主钮在左、次钮在右，`02-impl-pages.md:196`）。二选形态的页脚 Grid：左列取消钮（默认 Button，`Common.Cancel`），右列确认钮（默认 Button + `SystemFillColorCriticalBrush` 前景——对齐 Vue 的红色确认钮 `.confirm-ok`，`styles.css:701`、`store.js:17` 的注释「默认红色确认钮」）。多选形态的页脚只有各选项钮的横排，没有独立的「取消」钮（取消是调用方给出的选项之一，`ConfirmDialog.vue:38-40`、`store.js:34`）。沿 `Views/OnboardingDialog.xaml:101-120` 的页脚做法。
- 回车 = 确认的做法：在对话框内容根上接**隧道**的 `PreviewKeyDown`——焦点在哪个页脚钮上回车都是确认，且 `e.Handled = true` 防止钮自己再响应；忽略自动重复（`KeyStatus.WasKeyDown` 为真时不处理），避免「回车打开对话框、按住不放又立刻确认」。对齐 Vue 在 document 上捕获阶段监听 keydown（`ConfirmDialog.vue:21-27`）。
- 本对话框**不拦 `Closing`**：Esc 是 `ContentDialog` 自带的关闭途径（关掉即取消；P1 的向导就是在 `Closing` 里拦 Esc 的，`Views/OnboardingDialog.xaml.cs:141-146`），所以不需要放行标志；确认 / 取消钮各自记下结果后 `Hide()`。
- **点对话框外的遮罩不关闭**（修订 1）。WinAppSDK 1.8 的 `ContentDialog` 没有轻消失：本机 1.8.260803003 的文档里 `ContentDialog` 没有任何带 `LightDismiss` 的成员（带它的只有 `Popup`、`FlyoutBase`、`TeachingTip` 等），上游「Add light dismiss option to ContentDialogs」（microsoft-ui-xaml #2122）仍是未关闭的提案；现有工程里的对话框也都没有遮罩点击处理。Vue 是点遮罩即关（`ConfirmDialog.vue:31` 在遮罩上接 `@click.self`），登记为差异（§9 V-20）。这与首启向导、P5 的新建技术栈对话框（`14-design-p5.md:710`）一致，也是总览 v1.1 定下的全应用口径（D-WN-16 `10-design-overview.md:251`、D-WN-17.8 `:289`）。本文不自己造遮罩层；日后要改成点遮罩即关，按总览 R-14（`:497`）须用户拍板后由 P2 先做可行性验证（§7 R-18）。
- 冒烟按「本进程全部顶层窗口」域找元素并断言消失（§5）。

P2 只用到二选形态（两处 off）。多选形态没有调用方，**没有 UIA 覆盖**（§7 R-7）。Esc 关闭与点遮罩不关闭这两条冒烟驱动不了，由真机清单 #33 / #33a 覆盖（§7 R-7 ④）。

### 4.10 跨期复用件（P2-21）

| 件 | 契约 |
|----|------|
| `SectionBox` | `Border`（`CardBorderStyle`）+ 内容 StackPanel：可选标题行（标题 `TextBlock`，`SectionHeadStyle`，AutomationId `{Prefix}Title`；右侧可选工具区）+ `Content`。属性 `Prefix`、`Title`、`Tools`、`Content`。标题为空则不出标题行 |
| `StatePanel` | 加载（`ProgressRing` + 缺省 `Common.Loading`）/ 空（调用方给文案）/ 失败（调用方给文本，可选副文本，`SystemFillColorCriticalBrush`）。属性 `Prefix`、`State`、`Text`、`SubText`；AutomationId `{Prefix}State`、`{Prefix}StateText`。失败态**不默认加「重试」钮**（Vue 没有） |
| 消息条上提 | `PageBase` 已有静态的 `WireInfoBar` / `OpenInfoBar` / `CloseInfoBar`（`Views/PageBase.cs:40-60`，都接 `InfoBar` 参数）。P2 只补一个实例方法 `ShowMsg(InfoBar bar, InfoBarSeverity severity, string message, bool autoClose = false)`：打开，`autoClose` 时 4 秒后收起。列表页与设置页的两份私有 `ShowMsg`（`Views/ProjectListPage.xaml.cs:103-117`、`Views/SettingsPage.xaml.cs:279-293`）改为调它（等价重构）。分区经 `IDetailSectionHost.ShowMsg`，详情页的实现转给 `ShowMsg(DetailMsgBar, …)`；成功类调用时 `autoClose: true`，错误类手动关 |
| `NativeClipboard` | `TrySetText(text) → bool`：`DataPackage.SetText` + `Clipboard.SetContent`；任何异常记日志并返回 false。文档原文：「Call this method only when the application is in the foreground, or when a debugger is attached… If the content cannot be set to the clipboard (for example, because the application is not in the foreground), the method throws an exception.」（§10.3）。调用方据此降级 |
| `LocalTime` | `Format(string? iso) → string`，规则见 §4.8 |

### 4.11 图标与主题键（P2-22）

图标一律 `FontIcon` + `{ThemeResource SymbolThemeFontFamily}`。下表码位来自官方字形表，并在本机已安装的「Segoe Fluent Icons」上逐个出图核对过形状（§10.3）：

| 用途 | 名称 | 码位 | 颜色 |
|------|------|------|------|
| 检查行 / 计数：通过 | CheckMark | `E73E` | `SystemFillColorSuccessBrush` |
| 检查行 / 计数：警告 | Warning | `E7BA`（P1 已在用，`Views/ProjectListPage.xaml:72`） | `SystemFillColorCautionBrush` |
| 检查行 / 计数：失败 | Cancel | `E711` | `SystemFillColorCriticalBrush` |
| 流水线点：已完成 | Completed（圆圈对勾） | `E930` | `SystemFillColorSuccessBrush` |
| 流水线点：进行中 | CircleFill | `EA3B` | `AccentFillColorDefaultBrush` |
| 流水线点：待办 | CircleRing | `EA3A` | `TextFillColorSecondaryBrush` |
| 流水线点：当前阶段 | 同上三种，外加强调色圆环 | — | 圆环 `AccentFillColorDefaultBrush` |

历史行的展开箭头由 `Expander` 模板提供，不另设图标。

主题资源键必须在 WinAppSDK 1.8 实存（README 约定）。P2 新引入的键只有一个：`AccentTextFillColorPrimaryBrush`（检查行编号用）；本轮在 Release 构建产物的 PRI 里按 UTF-16LE 检索确认它在（同法检 `ControlContentThemeFontHeight` 不在，与方法本身的已知结论一致，§10.3）。其余用到的键 P1 都已引用：`SystemFillColorSuccess/Caution/Critical*Brush`（`App.xaml:38-59`）、`AccentFillColorDefaultBrush`（`App.xaml:162`）、`CardBackgroundFillColor*` / `CardStrokeColorDefaultBrush`（`App.xaml:18-29`）。

文字选择（D-WN-17.6）：路径、命令、报告说明、块正文、原始 JSON、历史 JSON 一律 `IsTextSelectionEnabled="True"`（用 `TextBlock` 的该属性，既例 `Views/AboutPage.xaml` 的信息行与 `Views/ProjectListPage.xaml:177-182`；`SelectableTextBlock` 这个类型在 1.8 元数据里不存在，§10.3）。

### 4.12 既有代码的等价重构（都在 P1 文件里；改完立刻复跑既有 32 项冒烟）

| 改动 | 原位置 | 做法 | 护栏 |
|------|--------|------|------|
| 芯片模板上提 | `Views/ProjectListPage.xaml:14-24` 的 `ChipTemplate` | 原样移进 `App.xaml` 的资源字典，列表页的引用不变 | 列表卡 doctor 芯片断言（`tools/smoke-ui/Program.cs:276-278`） |
| 版本尾注逻辑提炼 | `ViewModels/ProjectListViewModel.cs:86-109`（`ProjectCardVm` 构造器内） | 抽成静态函数：给总览行与当前引擎版本，返回「尾注文本 / 提示 / 是否落后」；`ProjectCardVm` 改调它，详情页头调同一个（D-WN-16：不抄第二份） | 列表页落后尾注此前**没有**冒烟覆盖；§5 的 I-8 用落后夹具补上（卡片尾注 + 升级横幅文本） |
| 芯片组装提炼 | `ViewModels/ProjectListViewModel.cs:111-142` | 同法抽成静态函数，带一个「doctor 芯片要不要悬停提示」的参数（列表卡要，详情头不要） | 同上一行 |
| 消息条上提 | 见 §4.10 | | 设置页消息断言 |
| 导航事件 | `MainWindow.xaml:22`、`MainWindow.xaml.cs:135-170`、`:178-180`、`:307`、`:445` | 见 §1.5 | 页签往返、加号进出添加页（§7 R-3） |
| `PageBase` | `Views/PageBase.cs` | 加 `CaptureState`、`WindowTitle`、`RefreshWindowTitle`、`ShowMsg`（页的归属页签从登记表按页类型查，不在页面上另设属性）；`OnNavigatedTo` 仍只调 `ApplyStrings`（读参数交给子类在重写里先调基类再做） | — |
| 列表页消费待显消息 | `Views/ProjectListPage.xaml.cs:20` | `Loaded` 里取一次 `TakePendingNotice()`，有则 `ShowMsg(Error, …)` | §5 的 N-2 |

### 4.13 新增 AutomationId 清单（P2-23；前缀承 D-WN-20.2，既有 Id 不改名）

列表项一律「容器 Id + 可读名放 `AutomationProperties.Name`」；同页两份的复用控件带宿主前缀。

| 前缀 | Id |
|------|----|
| `Detail` | `DetailContent` `DetailNormal` `DetailFailed` `SectionsHost` `DetailMsgBar` `DetailScroll` `DetailState` `DetailStateText` `DetailBackLink` `DetailNavPills` `DetailHead` `DetailTitle` `DetailSub` `DetailChips` `DetailErrorText` `DetailTools` `DetailNoteBtn` `DetailRebindBtn` `DetailReactivateBtn` `DetailNoteEdit` `DetailNoteBox` `DetailNoteSaveBtn` `DetailNoteCancelBtn` `DetailRebindEdit` `DetailRebindBox` `DetailRebindApplyBtn` `DetailRebindCancelBtn` |
| `Pipeline` | `PipelineSection` `PipelineState` `PipelineStateText` `PipelineBar` `PipelineLabel` `PipelineTrack` `PipelineNoIndexText` `PipelineCurrent` `PipelineCommand` `PipelineCopyBtn` |
| `Ops` | `OpsSection` `OpsTitle` `OpsUnreadableText` `OpsActions` `OpsDoctorBtn` `OpsCheckBtn` `OpsOffBtn` `OpsSyncBtn` `OpsBusy` `OpsErrText` |
| `Activate` | `ActivateSection` `ActivateTitle` `ActivateState` `ActivateStateText` `ActivateUnreadableText` `ActivateBizGroup` `ActivateBizGroupTitle` `ActivateBizList` `ActivateBizNone` `ActivateStackGroup` `ActivateStackGroupTitle` `ActivateStackList` `ActivateFoot` `ActivatePreviewText` `ActivateApplyBtn` `ActivateOffBtn` |
| `History` | `HistorySection` `HistoryTitle` `HistoryState` `HistoryStateText` `HistoryList` `HistoryDetailText` `HistoryMoreBtn` `HistoryLegend` |
| `{前缀}Report`（两份：`OpsReport` / `ActivateReport`） | `Panel` `Title` `CloseBtn` `Verdict` `PassCount` `WarnCount` `FailCount` `StatusChip` `MetaList` `Checks` `FixRows` `FixBox` `FixBtn` `Blocks` `RawExpander` `RawText` |
| `Confirm` | `ConfirmTitle` `ConfirmMessage` `ConfirmCancelBtn` `ConfirmOkBtn` `ConfirmChoices` |

可读名（不设 Id）：锚点胶囊（名称 = 胶囊文字）、阶段点（`Pipeline.StageTip`）、业务单选与技术栈复选（档案名）、检查行（编号 / 标题 / 说明各自文本）、键值行（各自文本）、历史行（时间 / 动作 / 摘要各自文本）。

### 4.14 四态总表

| 区 | 加载 | 空 | 失败 | 不可读 / 引擎不可用 |
|----|------|----|------|---------------------|
| 页面 | 内容区 = 返回链接 + `DetailState` 加载态（总览在途） | 无此态 | 内容区 = 返回链接 + `DetailState` 失败态：引擎不可用（`PageList.EngineDown` + 短句）/ 服务端短句 / `PageDetail.LoadFailed`（§3.5）；项目头与分区列不渲染 | 同左；项目不存在不落在本页（P2-08） |
| 页头 | 随页面 | — | 写操作失败走消息条；内联面板保持展开 | 不可读行照常显示（标题 / 路径 / 芯片 / 工具钮） |
| 流水线 | `PipelineState` | 无索引行（`PipelineNoIndexText`） | `PipelineState` 失败态 | 不可读行照常取数（结果是无索引行） |
| 状态与操作 | 随页面 | — | 就地 `OpsErrText` + 错误消息 | `OpsUnreadableText` |
| 激活 | `ActivateState` 加载态 | 无此态（空组合是正常态） | `ActivateState` 失败态 + 错误消息 | `ActivateUnreadableText` |
| 历史 | `HistoryState` 加载态 | `History.Empty` | `HistoryState` 失败态 | 照常（history 不依赖引擎） |
| 报告面板 | 无（同步出结果） | 无 | 修复失败走消息条 | — |

## 5. 冒烟断言面

### 5.1 总则

- 在 `tools/smoke-ui/Program.cs` 现有 A–H 段之后追加 I–N 段；`smoke-ui.ps1` 本体不改（D-WN-19）。
- **期望值三类来源**：① 客户端文案 → 运行时从 `Strings/{zh-CN,en-US}/Resources.json` 读（`LoadResw` 的键清单要扩，`tools/smoke-ui/Program.cs:551-571`）；② 服务端文案与数据（历史摘要、检查标题与说明、阶段名、状态词、错误短句）→ 驱动自己发 HTTP 回读同一端点，拿服务端的值当期望；③ 驱动自算（缩进 JSON、本地化时间），算法与被测端相同。驱动里不硬编码任何文案。
- **「关掉 / 切走 / 保存」类断言直接查元素消失或新元素上屏**（README「冒烟断言的边界」，`engine/gui-winui/README.md:83-87`）：对话框元素从「本进程全部顶层窗口」域消失（沿 `WaitWizardGone` 的做法，`tools/smoke-ui/Program.cs:401-418`）；页头编辑面板、报告面板、详情页头各有消失断言。
- **写操作 = 服务端回读 + 界面元素切换双重确认**（D-WN-19.5）。
- 断言分两级：**最低集**（必须做）与**扩展**（应做；首跑若因 UIA 行为不确定而不稳，可降为真机清单项并在实施记录登记）。

### 5.2 测试数据：在隔离 HOME 里怎么构造（P2-25）

原则（D-WN-19.3）：状态一律经服务端真实端点构造。下表每一行的构造手段都在本轮的隔离实例上实跑验证过（§10.2 的步号）；写操作全部落在冒烟自己的工作目录与隔离 HOME 里。

| 夹具 | 构造 | 得到的状态（本轮实测） | 轮次 |
|------|------|------------------------|------|
| **F1 随发引擎根** | 既有做法：`POST /api/projects {root:<发布目录>/engine-root}`（`tools/smoke-ui/Program.cs:235-241`） | 纯引擎态；四个随发栈可选、没有业务；无流水线索引；历史空。发布闭包的 `engine-root` 只有清单 + `engine/` + `profiles/`、没有 `.claude/`（本轮 `ls` 标准发布目录确认），doctor 判定是 FAIL（D-01「settings.json 缺失」败 + D-13 警；同布局临时夹具实测 12 过 1 警 1 败）——**判定以回读为准，不写死** | 第一轮 |
| **F2 带栈孵化项目** | `POST /api/projects/wizard {name:"smoke-wiz", parentDir:<工作目录>/smoke-parent, note:"smoke-wiz", stacks:["node-nestjs-mongo"]}`；`parentDir` 须是已存在的目录（否则 400，`server.js:512-514`），目标目录 `<parentDir>/smoke-wiz` 须不存在（`server.js:516-518`），栈名须在引擎目录内（`server.js:529-534`） | 业务档案 `smoke-wiz`（depends `node-nestjs-mongo`，本仓）+ 四个随发栈（引擎）；已激活；流水线五段全待办、`current:"design"`、`nextCommand:"/design"`；历史一条 `wizard`。**激活结果是 `activated`**（门禁只拦 FAIL；C-08 是 WARN）——这是本轮在当前引擎 1.0.4 上的实测，实施时须在隔离实例上复跑确认后写进实施记录（D-WN-19.3「不得预设」） | 第一轮 |
| **流水线进行中 / 已交付** | `PUT /api/projects/{id}/doc {path:"profiles/smoke-wiz/workspace/INDEX.md", content:<改了阶段状态的原文>}`（先 `GET …/doc?path=…&raw=1` 取原文） | 进行中：`current:"backend"`、`next:"/feature"`、`complete,complete,in_progress,pending,pending`；全完成：`current:"delivered"`、`next:null`。该端点收 `.md`、白名单含 `profiles/`（`lib/docs.js:93-96`） | 第二轮 |
| **版本落后（重新激活）** | ① 把 `<发布目录>/engine-root` 整目录复制到 `<工作目录>/engine-old`（约 4 MB），只改其中 `engine/cli/package.json` 的 `version` 为 `1.0.3`；② `PUT /api/settings {engineRoot: engine-old}`；③ `POST /api/projects/{F2}/activate {business:"smoke-wiz", stacks:[]}`；④ `PUT /api/settings {engineRoot:null}` | F2 行变成 `engineVersion:"1.0.3"`、`engineVersionSource:"created_with"`（落后）；再激活一次回到 `1.0.4`。全程经端点，改的是**引擎副本**的一个文件，不碰项目仓文件 | 第二轮 |
| **被门禁拒绝** | `PUT /api/projects/{F2}/doc {path:"profiles/smoke-wiz/profile.yaml", content:<可解析但缺文件的清单>}`——保留 `name` / `type: business`，把 `knowledge.inject` 指向不存在的文件、去掉 `workspace` 节 | 档案仍 `parseOk:true`、类型仍是 business（业务单选还在）；`check` 判 FAIL（C-01 等）；激活 `status:"refused"`。注意：GET doc 只收 `.md`（`lib/docs.js:108`），写坏的 yaml 读不回来——这一步放在 F2 流程靠后的位置，不需要还原 | 第五轮 |
| **不可读** | 删掉 F2 的项目目录 | 总览行只剩 `id` `root` `note` `error`（`error` = `--root 路径不存在：<路径>`） | 第二轮 |
| **项目已不存在** | `DELETE /api/projects/{F2}`（界面还留着旧卡片） | 下次总览里没有这个 id | —（端点见 `server.js:277-279`） |
| **引擎不可用** | ① 复制 `engine-root` 到 `<工作目录>/engine-tmp`；② `PUT /api/settings {engineRoot: engine-tmp}`；③ 删掉 `engine-tmp`；④ 再 `PUT /api/settings {theme:<当前值>}`——**第 ④ 步不能省**：服务端缓存着已加载的引擎，只有再一次 PUT 才重新解析（没有 ④ 时全部照常，第三轮实测） | `settings.ok:false`；`/api/overview`、`/profiles`、`/doctor` → 503；`/history` → 200。恢复：`PUT {engineRoot:null}`。直接 PUT 一个不存在的路径是不行的——服务端会校验并拒绝（400，第二轮实测） | 第三、四轮 |
| **改绑的目标目录** | 复制 `engine-root` 到 `<工作目录>/engine-root-2` | 一个合法的引擎仓根（含 `profiles/`） | — |

驱动启动壳时把环境变量 `BACKEND_ROOT` 从子进程环境里剔除（`psi.EnvironmentVariables`，`tools/smoke-ui/Program.cs:60-70`）：C-08 的缺失判定会看进程环境（`core.js:871`、`lib/fixes.js:28`），机器上碰巧设了这个变量时 E-07 修复表单就不出现。

### 5.3 新增断言清单（P2-24）

记号：**上屏** = 元素在树上且文本正确；**消失** = 元素已从树上消失；**回读** = 服务端状态核对。「F1」「F2」见 §5.2。

**I 段——导航外壳与详情页头（最低集；夹具 F1，接在现有 G 段之后）**

| 编号 | 操作 | 断言 | 期望来源 |
|------|------|------|----------|
| I-1 | 点 F1 卡片（按 `ControlType.Button` + 名称找） | 上屏：`DetailTitle` = 卡片标题；`DetailSub` = `<路径> · engine-cli <版本>`；doctor 芯片 = `doctor <verdict>`；激活芯片 = `PageList.Inactive`（F1 未激活；与列表卡同文） | 回读 `/api/overview`、`/api/settings` |
| I-2 | — | 消失：`ListSummary`、`AddFab` 不在树上 | — |
| I-3 | — | 「项目」页签的 `IsSelected` 为真（`SelectionItemPattern`）；窗口标题 = `PageDetail.WindowTitle`（标题，应用名） | 串表 |
| I-4 | — | 上屏：`DetailBackLink` 名称 = `PageDetail.Back`；`DetailNavPills` 下胶囊名称的有序清单 = 期望清单（算法见下；P2 交付时是两枚：`Ops.Title`、`Report.BadgeActive`）；`DetailNoteBtn` = `PageDetail.NoteBtn`；`DetailRebindBtn` = `PageDetail.RebindBtn` | 串表 |
| I-5 | — | 消失：`DetailReactivateBtn`（F1 不落后）；`DetailNoteEdit`、`DetailRebindEdit` | — |
| I-6 | 点返回链接 | 消失：`DetailTitle`；上屏：`ListSummary`、`AddFab`；窗口标题回到 `Shell.WindowTitle` | 串表 |
| I-7 | 再进详情，点「项目」页签 | 消失：`DetailTitle`；上屏：`ListSummary`——验证 D-WN-13.4 的 ItemInvoked 改造（§7 R-3） | — |
| I-8 | 构造 F2 落后（§5.2），回列表刷新 | 上屏：F2 卡片副行尾注 = `PageList.FmtStaleTitle`（旧版本）；升级横幅文本 = `PageList.UpgradeBanner`（当前版本，1，旧版本）——顺带补上 P1 落后尾注的冒烟空白 | 串表 + 回读 |

**I-4 的胶囊期望清单是自维护的**（修订 2；回应 `12-design-p3.md:473`、`:747` 第 ② 条）：期望 = 登记表的四个胶囊键 `PageDetail.NavDomains`、`Ops.Title`、`Report.BadgeActive`、`Docs.Title`（按登记次序）里、在串表里有值的那些键的值。驱动用现成的 `LoadResw`（`tools/smoke-ui/Program.cs:551-571`）读串表——它的键清单要加上这四个；不在串表里的键它给出空表，就不算进期望。于是 P2 交付时期望是两枚，P3 落地后自动变三枚，P4 落地后四枚（领域 / 状态与操作 / 激活 / 文档），后续期不用改这条断言。与总览 D-WN-19.5（`10-design-overview.md:345`）两句要求的关系：①「该键不在串表里时断言必须判失败，不得跳过」——驱动分不清一个键是「还没轮到」还是「忘了入表」，所以不写成「缺键即失败」，写成实际清单与期望清单不等即失败；上屏的胶囊缺键时页头露出的是键名（§1.6），这个键名不在期望清单里，断言失败。它比「按名称包含」多出来的保证就在这里。② 随动规则第 ① 件（期望清单在后来者落地后包含它那一枚）在这种写法下不用动断言，只要后来者的胶囊键在驱动读的键清单里、并且入了串表（§1.6 的随动清单第 3 条）。各期仍要在自己的冒烟里断言「点自己的胶囊 → 本分区标题滚入视口」（随动规则第 ② 件）。

**J 段——流水线与历史（夹具 F2）**

| 编号 | 操作 | 断言 | 期望来源 | 级别 |
|------|------|------|----------|------|
| J-1 | 进 F2 详情 | 上屏：`PipelineCurrent` = `Pipeline.Current`（阶段标题）；`PipelineCommand` = `nextCommand`；`PipelineCopyBtn` = `Pipeline.CopyBtn`；`PipelineTrack` 下五个点的名称 = 阶段标题 + 「空格·空格」+ `status` | 回读 `/pipeline` | 最低 |
| J-2 | 点复制钮 | 上屏：存在一个文本元素，名称等于 `Pipeline.Copied` 或 `Pipeline.ManualCopy`（代入命令）二者之一——**不断言剪贴板内容**（隔离窗口未必在前台，§7 R-5） | 串表 + 回读 | 最低 |
| J-3 | 经 PUT doc 把 INDEX 改成进行中，回列表再进 | 上屏：`PipelineCurrent`、`PipelineCommand`、五个点名称随回读变化 | 回读 | 扩展 |
| J-4 | 同上改成全完成 | 上屏：芯片 = `Pipeline.Delivered`；消失：`PipelineCommand`、`PipelineCopyBtn` | 串表 + 回读 | 扩展 |
| J-5 | — | 上屏：`HistoryTitle` = `History.Title`；首行的时间、动作芯片、摘要与回读的第一条逐项对应（只做过孵化时动作芯片 = `History.ActionWizard`）；时间文本 = 驱动按同一格式串算出的值 | 串表 + 回读 + 自算 | 最低 |
| J-6 | 展开历史首行（最新一条） | 上屏：`HistoryDetailText` = 驱动自算的缩进 JSON（首条的 `detail`）；收起后消失 | 回读 + 自算 | 最低 |
| J-7 | 经 PUT doc 反复写 `CLAUDE.md`，把历史凑到 20 条以上（每写一次记一条 `doc-edit`；扩展） | 上屏：`HistoryMoreBtn` 名称 = `History.More`（50）；点击后行数 = 50、按钮文字变 200；再点后 200 行、按钮消失（服务端单次最多给 200 条，`lib/history.js:36`） | 串表 + 回读 | 扩展 |

**K 段——状态与操作与报告面板（夹具 F2；C-08 修复在 K-3）**

| 编号 | 操作 | 断言 | 期望来源 | 级别 |
|------|------|------|----------|------|
| K-1 | 点 `check` | 上屏：`OpsReportTitle` = `Ops.ReportTitle`（`check`，路径）；`OpsReportVerdict` = 判定；`OpsReportPassCount` / `WarnCount` / `FailCount` = 三个数；门禁行文本 = `gate`；存在文本 `C-08`，其说明文本 = 回读的 `detail` | 串表 + 回读 `POST check` | 最低 |
| K-2 | — | 上屏：修复行里有文本 `BACKEND_ROOT`、`OpsReportFixBox` 在档、`OpsReportFixBtn` 禁用 | 回读 | 最低 |
| K-3 | 输入框填绝对路径，点 `OpsReportFixBtn` | 上屏：消息 = `Report.FixDone`（`fixed.note`）；`OpsReportVerdict` 与三个计数 = 回读 `POST check` 的 `verdict` 与 `summary`（探针里是 `PASS` 11 / 0 / 0）；消失：修复行里的 `BACKEND_ROOT`；回读：同一次 check 里 C-08 为 `pass` | 串表 + 回读 | 最低 |
| K-4 | 点 `doctor` | 上屏：报告标题 = `Ops.ReportTitle`（`doctor`，路径）；`OpsReportChecks` 下有 14 个编号文本（D-01 … D-14）；激活键值行文本随回读 | 串表 + 回读 | 最低 |
| K-5 | 点关闭 | 消失：`OpsReportTitle`、`OpsReportCloseBtn` | — | 最低 |
| K-6 | 点 `sync` | 上屏：`OpsReportStatusChip` = `synced`；`Report.CopyUpdated` 行的值 = `Report.CopyUpdatedValue`（四个数随回读）；`Report.MountsBlock` 块不在（sync 报告没有 `mounts`） | 串表 + 回读 | 最低 |
| K-7 | 点 `off` → 取消 | 上屏：对话框标题 = `Ops.OffConfirmTitle`、正文 = `Ops.OffConfirmMsg`（路径）、按钮 = `Common.Cancel` / `Ops.OffConfirmBtn`，且取消钮在确认钮左侧；点取消后**对话框元素全部消失**；回读：项目仍激活；`OpsReportTitle` 未出现 | 串表 + 回读 | 最低 |
| K-8 | 点 `off` → 摘除 | 对话框元素消失；上屏：`OpsReportTitle` = `Ops.ReportTitle`（`off`，路径）、`OpsReportStatusChip` = `off`；页头激活芯片变 `PageList.Inactive`、栈芯片消失；回读：`active` 为空 | 串表 + 回读 | 最低 |
| K-9 | 进 F1 详情点 `check` | 上屏：`OpsErrText` = `Ops.KindFailed`（`check`，服务端短句）；消息条同文；回读：`POST check` 的 400 短句 | 串表 + 回读 | 最低 |
| K-10 | 报告开着时点原始 JSON 折叠 | 上屏：`OpsReportRawText` = 驱动自算的缩进 JSON | 自算 | 扩展 |

**L 段——激活区（夹具 F2；先经 K-8 置为未激活）**

| 编号 | 操作 | 断言 | 期望来源 | 级别 |
|------|------|------|----------|------|
| L-1 | 进 F2 详情 | 上屏：`ActivateTitle` = `Activate.Title`；`ActivateBizNone` 名称 = `Activate.NoBusiness` 且选中；业务单选名称 = `smoke-wiz`（可见文字含「空格·空格」与 `business`）；技术栈复选名称与回读的可选栈清单一一对应；`ActivatePreviewText` = `Activate.EmptyCombo`；`ActivateApplyBtn` 禁用 | 串表 + 回读 `/profiles` | 最低 |
| L-2 | 选中业务 `smoke-wiz` | 上屏：`ActivatePreviewText` = `Activate.ChainPreview`（`node-nestjs-mongo → smoke-wiz`）；`node-nestjs-mongo` 行上出现文本 `Activate.InChain`；`ActivateApplyBtn` 可用 | 串表 + 回读 | 最低 |
| L-3 | 再勾 `react-vite-web`，点应用 | 上屏：`ActivateReportTitle` = `Activate.ReportTitle`（路径）；`ActivateReportStatusChip` = `activated`；`Report.WarnsBlock` 标题里的数 = 回读 `warns` 的条数，块内有一行以 `[E-07]` 开头（机器没设 `BACKEND_ROOT` 时）；`Report.MountsBlock` 标题里的数 = 回读 `mounts` 的条数；消息 = `Activate.DoneToast`；页头芯片 = `PageList.ActiveLabel` + 业务名、栈芯片 = `PageList.StacksChips`（两个栈）；回读：`active` / `stacks` | 串表 + 回读 | 最低 |
| L-4 | 关闭报告；点激活区 `off` → 摘除 | 对话框消失；消息 = `Activate.OffToast`；`ActivateBizNone` 重新选中、所有复选未勾；回读：`active` 为空 | 串表 + 回读 | 最低 |
| L-5 | 经 PUT doc 写坏清单（§5.2），回列表再进，选业务，点应用 | 上屏：`ActivateReportTitle` 在；`ActivateReportVerdict` = `REFUSED`；原因行文本 = 回读的 `reason`；消息 = `Activate.RefusedToast`；回读：仍未激活 | 串表 + 回读 | 最低 |
| L-6 | 在状态与操作区 off 之后 | 激活区选择复位（§9 V-7） | — | 扩展 |

**M 段——备注与改绑（夹具 F2；放在 L-5 之前做，或改用 F1）**

| 编号 | 操作 | 断言 | 期望来源 | 级别 |
|------|------|------|----------|------|
| M-1 | 点「备注」 | 上屏：`DetailNoteBox` 在档、值 = 当前备注；`DetailNoteBtn` 名称 = `PageDetail.NoteCollapse` | 回读 | 最低 |
| M-2 | 改值，点保存 | 消失：`DetailNoteEdit`；上屏：消息 = `PageDetail.NoteSaved`、`DetailTitle` = 新备注、窗口标题随新备注；回读：`GET /api/projects` 的 `note` | 串表 + 回读 | 最低 |
| M-3 | 点备注，改值，点取消 | 消失：`DetailNoteEdit`；`DetailTitle` 不变；回读：备注未变 | 回读 | 最低 |
| M-4 | 点「修改路径」 | 上屏：`DetailRebindBox` 值 = 当前路径 | 回读 | 最低 |
| M-5 | 填另一个注册项的路径，点应用改绑 | 消失之外：`DetailRebindEdit` **仍在**（失败保持展开）；消息 = `PageDetail.RebindFailed`（服务端短句）；回读：路径未变 | 串表 + 回读 | 最低 |
| M-6 | 填 `engine-root-2` 的路径，点应用改绑 | 消失：`DetailRebindEdit`；上屏：消息 = `PageDetail.RebindSaved`、`DetailSub` 含新路径；回读：`root` | 串表 + 回读 | 最低 |
| M-7 | 构造 F2 落后，进 F2 详情 | 上屏：`DetailSub` 尾注 = `PageList.FmtStaleTitle`；`DetailReactivateBtn` 名称 = `PageDetail.ReactivateBtn`、悬停提示 = `PageDetail.StaleTip` | 串表 + 回读 | 最低 |
| M-8 | 点重新激活 | 消失：`DetailReactivateBtn`；上屏：消息 = `PageDetail.ReactivatedToast`、`DetailSub` 尾注 = ` · engine-cli <当前版本>`；回读：`engineVersion` 变回当前版 | 串表 + 回读 | 最低 |

**N 段——特殊态（放在最后，逐个破坏 F2）**

| 编号 | 操作 | 断言 | 期望来源 | 级别 |
|------|------|------|----------|------|
| N-1 | 删掉 F2 目录，回列表刷新，点 F2 卡片（不可读卡的标题是路径，`ViewModels/ProjectListViewModel.cs:78-84`） | 上屏：`DetailChips` 下有 `PageList.Unreadable`、`DetailErrorText` = 回读的 `error`、`DetailSub` = 路径（无尾注）、`OpsUnreadableText` = `Ops.Unreadable`、`ActivateUnreadableText` = `Activate.Unreadable`；消失：`OpsDoctorBtn`、`ActivateBizList` | 串表 + 回读 | 最低 |
| N-2 | `DELETE` F2，不刷新，点 F2 旧卡片 | 上屏（回到列表页）：文本 = `PageDetail.GoneToast`、`ListSummary` 在档；消失：`DetailTitle` | 串表 + 回读 | 最低 |
| N-3 | 经 HTTP 构造引擎不可用（§5.2），**不点列表的刷新**（卡片是引擎可用时拉的），直接点 F1 卡片 | 上屏：`DetailStateText` = `PageList.EngineDown`、`DetailBackLink`；消失：`DetailTitle`、`DetailHead`。备选走法（壳若已先把列表刷成引擎不可用态、卡片没了）：先进 F1 详情 → 经 HTTP 构造 → 保存一次备注触发页内重拉 → 断言同上 | 串表 + 回读 `/api/settings` | 最低 |
| N-4 | 恢复引擎位置，点返回链接 | 上屏：`ListSummary`；回读：`/api/settings` 的 `ok` 为真 | — | 最低 |

实施顺序建议：先把 I 段与导航外壳做完并复跑既有 32 项（§7 R-3 的疑点在这一步见分晓），再做其余段。

### 5.4 驱动要新增的辅助函数（P2-26；都是往既有辅助函数区里加，不改既有函数签名）

| 函数 | 作用 | 依据 |
|------|------|------|
| `ClickCard(window, title)` | 按 `ControlType.Button` + 名称找卡片并 Invoke | 卡片没有 AutomationId，名称 = 标题（`Views/ProjectListPage.xaml:167`） |
| `TrySelect(el)` | 选中单选 / 切换复选：`SelectionItem.Select()` → `Toggle.Toggle()` → 点击，逐级降级，并**打印命中的是哪一级** | FlaUI 5.0 的 `ISelectionItemPattern.Select()`、`ITogglePattern.Toggle()`（本轮反射核对，§10.3）；WinUI 各控件实际支持哪个模式**未实证**（§7 R-5） |
| `SetValue(el, text)` | 输入框赋值：ValuePattern 的 `SetValue(string)` | 反射核对 `IValuePattern.SetValue(System.String)`；读值沿既有 `SafeValue`（`tools/smoke-ui/Program.cs:441-445`） |
| `IsSelected(el)` | 读单选 / 复选状态：`IsSelected` 或 `ToggleState` | 同上 |
| `FindExpandableAncestor(el)` | 从摘要文本向上找到支持展开 / 折叠的祖先后 `Expand()` / `Collapse()` | `IExpandCollapsePattern`（反射核对） |
| `WaitGone(probe, ms)` | 把 `WaitWizardGone` 的「消失后再确认一次」推广成通用等待 | `tools/smoke-ui/Program.cs:401-418` |
| `Http(method, path, body)` | 统一的回读客户端（现在有两处各建一个 `HttpClient`，`tools/smoke-ui/Program.cs:239-244`、`:309-313`） | — |
| `PrettyJson(el)` | 两格缩进 + 不转义中文的 JSON 文本（历史明细、原始 JSON 的期望值） | 被测端用同一套选项 |

### 5.5 反向验证（P2-27）

1. **先写断言后写实现**：P2 开工时先把当前（P1）源码发布到 `%LOCALAPPDATA%/Temp/` 下的独立目录留作基线，新驱动对基线跑一遍——既有 32 项应全过，新增的 I–N 段应**恰好**失败在「点卡片不进详情」及其后各项上。这是最干净的一次反向验证（旧构建 × 新驱动）。
2. **定点破坏各做一次**（改完即还原，每次只破坏一处，记下恰好失败的新增断言编号）：
   - 确认对话框的确认钮不调 `Hide()` → K-7 / K-8 / L-4 的「对话框消失」失败（第一期漏检的同类缺陷）；
   - 把 `PipelineResult.Current` 临时改成不兼容的类型 → J-1 失败（载荷形状不符这一类，`02-impl-pages.md:139-141`）；
   - 激活成功后不 `RequestRefresh` → L-3 的「页头芯片」与 K-8 的「未激活」失败；
   - 页签仍走 `SelectionChanged`（不改 `ItemInvoked`）→ I-7 失败。
3. 每次破坏后的输出（失败项编号）记进实施记录的反向验证记录。

### 5.6 隔离与纪律（不变）

自起实例用 47790–47796；`smoke-ui.ps1` 自带 47797、`smoke.ps1` 自带 47799；不碰 47730 与 47798；不向标准发布目录发布；进程只按自己记下的 PID 结束。隔离实例的窗口会弹在用户屏幕上——界面被不是自己做的操作改变时重起一个实例再验。

## 6. 真机验收清单

给独立验收员：每条可观察、可判定。除标「主会话 / 用户」的条目外，一律在**隔离实例**上做（独立发布目录 + 隔离 HOME + 47790–47796 端口 + 独立 Mutex），数据用 §5.2 的夹具构造（孵化一个带栈项目即可）；写类操作只对临时目录里的项目副本做。

| # | 操作 | 期望 | 判定 |
|---|------|------|------|
| **进入与返回** | | | |
| 1 | 列表点一张项目卡 | 出现详情页：标题（备注，没备注是路径）、路径行、芯片行（doctor 判定、激活态，有栈时再加一枚）、工具钮；列表汇总带与右下角悬浮加号消失 | 四样齐全、两样消失 |
| 2 | 详情页上看顶部页签 | 「项目」页签保持高亮 | 是 / 否 |
| 3 | 再点一次「项目」页签 | 回到项目列表，列表重新拉取 | 是 / 否 |
| 4 | 点「← 项目列表」 | 同上；悬浮加号回来 | 是 / 否 |
| 5 | 详情页上切到「设置」「关于」再点「项目」 | 各页正常；回列表 | 是 / 否 |
| 6 | 看窗口标题栏与任务栏 | 详情页是「<备注或路径> — engine 工作台」；列表页是「engine 工作台」；设置 / 添加 / 关于分别是「设置 — …」「添加项目 — …」「关于 — …」 | 五个标题逐一对 |
| **项目头** | | | |
| 7 | 找一个目录已被删的注册项目（隔离实例里删掉副本目录）点进去 | 标题是路径；路径行没有版本尾注；芯片「不可读」；其下一行红色错误消息 | 四样 |
| 8 | 点「备注」 | 展开输入框并预填当前备注；按钮文字变「收起备注」；再点收起，内容不保存 | 是 / 否 |
| 9 | 改备注后点「保存」 | 输入行消失；出现「备注已更新」约 4 秒后自动收起；标题与窗口标题变成新备注；回列表卡片标题也是新备注 | 四处一致 |
| 10 | 备注清空后保存 | 标题回落成路径 | 是 / 否 |
| 11 | 改备注后点「取消」或按 Esc | 输入行消失，备注不变 | 是 / 否 |
| 12 | 输入框里按回车 | 等同保存 | 是 / 否 |
| 13 | 点「修改路径」 | 展开输入框并预填当前路径 | 是 / 否 |
| 14 | 路径不改，点「应用改绑」 | 输入行直接收起，没有任何提示，也没有请求（诊断日志无 PATCH 记录） | 是 / 否 |
| 15 | 改成另一个引擎仓目录后点「应用改绑」 | 「路径已更新（备注保持不变）」；路径行更新；备注不变 | 三样 |
| 16 | 分别填：不存在的目录 / 普通目录 / 已被别的注册项占用的目录 | 三次都出现「改绑失败：<服务端短句>」；输入行保持展开；路径不变 | 三次 |
| 17 | 版本落后的项目（§5.2 手段构造） | 路径行尾注是「engine-cli <旧版本> ⚠旧，建议重新激活」且是琥珀色；出现「重新激活」钮；悬停提示是「状态由 <旧版本> 写入，当前引擎 <当前版本>——原组合幂等重放」 | 三样 |
| 18 | 点「重新激活」 | 钮短暂变「重放中…」；出现「已重新激活（当前引擎版本）」；尾注变「engine-cli <当前版本>」的普通灰色；「重新激活」钮消失；回列表升级横幅里不再有它 | 四样 |
| 19 | 版本不落后的项目 | 没有「重新激活」钮 | 是 / 否 |
| **流水线** | | | |
| 20 | 没有流水线索引的项目 | 一行灰字：「流水线：无流水线索引（向导新建自动生成，或 /design 后生成）」 | 逐字 |
| 21 | 带栈孵化的项目 | 「流水线」标签 + 五个空心圆（全待办）+「当前 设计 D0-D4」+ 等宽的 `/design` +「复制」；第一个点外套强调色圆环 | 五样 |
| 22 | 把 INDEX 改成部分完成后重进 | 已完成的点是绿色圆圈对勾、进行中的是强调色实心圆、待办的是灰色空心圆；命令变成 `/feature` | 逐个点对 |
| 23 | 鼠标悬停某个点 | 提示「<阶段标题> · <状态>」 | 是 / 否 |
| 24 | 全部完成后重进 | 绿色「已交付」芯片；没有命令也没有复制钮 | 是 / 否 |
| 25 | 前台点「复制」，到记事本粘贴 | 粘贴出该命令；出现「命令已复制：<命令>——到项目会话中执行」 | 粘贴内容一致 |
| 26 | 命令文字 | 可以用鼠标选中 | 是 / 否 |
| **状态与操作** | | | |
| 27 | 点 `doctor` | 出现报告面板「doctor · <路径>」：判定芯片；对勾 / 警告 / 叉三个计数；键值行；14 行检查（编号、标题、说明） | 逐项对 |
| 28 | 点 `check`（已激活项目） | 「check · <路径>」；检查 11 行；`warn` 行有琥珀底色 | 是 / 否 |
| 29 | 未激活项目点 `check` | 按钮行下就地红字「check 失败：未指定 profile 名且当前无激活项（E-02）：用法 check <name> 或先 /profile use」；顶部错误消息同文 | 两处同文 |
| 30 | 点 `sync` | 「sync · <路径>」；状态芯片 `synced`；有「复制更新」键值行 | 三样 |
| 31 | 请求在途时看按钮行 | 四个按钮全部灰掉、有转圈；完成后恢复 | 是 / 否 |
| 32 | 点 `off` | 弹出确认框：标题「摘除激活」、正文「摘除 <路径> 的激活？」、左「取消」右「摘除」 | 四样 |
| 33 | 对话框里点「取消」，或按 Esc | 两种都关掉对话框；项目仍激活 | 两次 |
| 33a | 对话框开着时点对话框外的遮罩 | 对话框**不关闭**（与首启向导一致；Vue 是点遮罩即关，§9 V-20）；再按 Esc 才关 | 是 / 否 |
| 34 | 对话框里按回车 | 等同点「摘除」 | 是 / 否 |
| 35 | 点 `off` 后选「摘除」 | 对话框消失；「off · <路径>」报告；芯片变「未激活」、栈芯片消失 | 三样 |
| 36 | 点报告右上「关闭」 | 报告面板消失 | 是 / 否 |
| 37 | `check` 报告里 C-08 为警告且说明含 E-07 | 报告底部出现「BACKEND_ROOT = [输入框] [落盘并复检]」；输入框为空时按钮灰 | 两样 |
| 38 | 填绝对路径点「落盘并复检」 | 「修复完成：已写入 BACKEND_ROOT（…）」；报告就地变成复检结果（C-08 变通过、修复行消失）；项目副本的 `.claude/settings.json` 里多了这个 env | 三样 |
| 39 | 不可读项目 | 本区只有一行「项目仓不可读——检查路径或 doctor 后重试」，没有任何按钮 | 是 / 否 |
| 40 | 点「原始 JSON 报告」 | 展开出两格缩进的 JSON，中文没有被转义成 `\uXXXX`，可选中 | 是 / 否 |
| **激活** | | | |
| 41 | 已激活项目进详情 | 业务单选里当前业务被选中并带「 · 当前激活」；它的 depends 栈被勾选；来源标注是「引擎」或「本仓」 | 是 / 否 |
| 42 | 未激活项目 | 选的是「不选业务（仅技术栈）」，没有任何勾选；预览「空组合（如需清空请用 off）」；「应用激活」是灰的，悬停提示「空组合等价 off（E-CMB-4）」 | 三样 |
| 43 | 选一个业务 | 预览「将应用链：engine → <栈…> → <业务>」；业务 depends 的栈行上出现「链内」芯片；「应用激活」变可用 | 三样 |
| 44 | 再勾一个不在 depends 里的栈 | 预览里多出这个栈，「链内」芯片不落在它身上 | 是 / 否 |
| 45 | 点「应用激活」 | 钮变「应用中…」；报告「激活 · <路径>」：状态芯片、组合 / 链键值行、「挂载 N 项」块、「告警 1 项」块（机器没设 `BACKEND_ROOT` 时；一行以 `[E-07]` 开头）；「激活完成；重启会话后生效」约 4 秒后收起；页头芯片同步 | 逐项对 |
| 46 | 用 §5.2 的坏清单构造后选业务点应用 | 报告判定芯片 `REFUSED`、有「原因」行和失败的检查明细；错误消息「激活被门禁拒绝——见激活区报告」；页头不变 | 三样 |
| 47 | 激活区点 `off` 并确认 | 对话框消失；「已回到未激活；重启会话后生效」；单选回到「不选业务」、复选全部清空 | 三样 |
| 48 | 先选一个组合，再去状态与操作区点 `off` 并确认 | 激活区的选择同样被复位 | 是 / 否 |
| 49 | 不可读项目 | 本区只有一行「项目仓不可读」 | 是 / 否 |
| **历史** | | | |
| 50 | 没有写操作的项目 | 「暂无写操作记录」 | 逐字 |
| 51 | 做过操作的项目 | 最新的在最上面；每行：本地时间、动作芯片、摘要 | 是 / 否 |
| 52 | 同一条历史与 Vue 客户端对照（主会话 / 用户，只读） | 时间显示一致（含时区）；摘要逐字一致 | 一致 |
| 53 | 看动作芯片颜色 | 孵化 / 激活绿、摘除 / 修复琥珀、同步 / 改文档灰 | 逐个对 |
| 54 | 点一行再点一次 | 展开出两格缩进的等宽 JSON；再点收起；展开另一行时上一行自动收起 | 是 / 否 |
| 55 | 做一次 `sync` 后不离开页面 | 历史最上面多出一条同步 | 是 / 否 |
| 56 | 历史到 20 条以上 | 出现「展开更多（50 条）」；点后 50 条、按钮变「展开更多（200 条）」；再点后 200 条、按钮消失；滚动不卡 | 三步 |
| 57 | 看历史底部 | 一行图例（「仅记写操作…」） | 逐字 |
| **通用** | | | |
| 58 | 点「状态与操作」「激活」胶囊 | 页面滚到对应分区标题贴近顶部 | 是 / 否 |
| 59 | 详情页上点导航条主题钮切深 / 浅 | 页面所有配色跟随，没有刺眼的硬编码色 | 是 / 否 |
| 60 | 把窗口拉到约 800 宽再拉到最宽 | 没有横向滚动条；页头输入行最宽约 760；流水线行的命令不被截断；芯片行自动换行 | 四样 |
| 61 | 只用键盘：Tab 走遍页头按钮、单选、复选、四个操作钮 | 全部可达；空格 / 回车能触发 | 是 / 否 |
| 62 | 路径、命令、检查说明、JSON | 都能用鼠标选中复制 | 是 / 否 |
| 63 | 经本机服务接口让引擎不可用（§5.2 的四步；应用停在列表页时不要点刷新），点列表上的卡片 | 详情页显示「引擎不可用」和返回链接「← 项目列表」，没有页头；点返回链接能回列表；恢复后重进正常 | 三步 |
| 64 | 列表停留在旧卡片上时，经接口删掉该项目，再点该卡片 | 回到列表并出现错误消息「项目已不存在，已返回列表」 | 是 / 否 |

## 7. 风险与未决项

「需拍板」= 需要主会话或用户决定；本文件都给了默认值，P2 按默认值实施，被否决时按「回退成本」处理。

| # | 类别 | 内容 | 默认处置 / 回退成本 |
|---|------|------|---------------------|
| R-1 | 需拍板（与 D-WN-16 字面不同） | 报告面板的「清单形态」P2 不渲染表格，落原始 JSON；对应 9 个 Vue 键不搬。依据：Vue 里清单形态没有任何调用方（§4.6） | 默认不实现。若要做：补一张表 + 9 个键，约半天；因为没有数据来源，仍然只能代码走查 |
| R-2 | 需拍板（与 D-WN-17.7 字面不同） | 历史列表不虚拟化：页面是单列堆叠，列表拿到的是无限高 | 默认接受（上限 200 行的轻量行）。真机清单第 56 条若卡顿：给历史列表一个固定高度加内滚——这需要解除 D-WN-17.2「不嵌套滚动」的约束，届时上报 |
| R-3 | 承总设计 R-4（未实证） | 页签导航改走 `ItemInvoked` 后，冒烟的 UIA 点击是否仍能触发页签未实证 | 外壳改造完成后立刻复跑既有 32 项（页签往返、加号进出添加页）与 I-7；失效则保留 `SelectionChanged` 并加抑制标志（D-WN-13 备选） |
| R-4 | 需拍板（行为修正） | 「重新激活」被门禁拒绝时 Vue 仍报「已重新激活」（`DetailView.vue:51-52` 不看 `status`）；原生按真实结果显示失败与原因（§3.5） | 默认采用修正。回退成本：改回一行判断 |
| R-5 | 未实证 | UIA 驱动面五项没有在本轮实跑：① WinUI 的 `RadioButton` / `CheckBox` / `Expander` 实际支持哪些 UIA 模式（决定 `TrySelect`、`FindExpandableAncestor` 走哪一级）；② `InfoBar.Message` 的文本是否以 Text 元素暴露（冒烟的「消息文本」断言依赖它；退路是只断言 `DetailMsgBar` 在档 + 服务端回读）；③ 隔离窗口不在前台时 `Clipboard.SetContent` 是否抛异常（文档说会，§4.10；所以 J-2 不断言剪贴板）；④ `ScrollViewer.ChangeView` 带动画时的落点手感；⑤ `Expander` 放在 `ItemsRepeater` 里的观感 | 实施时首跑若不稳，按 §5.1 把对应断言降为真机清单项并在实施记录登记原因 |
| R-6 | 原生新增文案 | 6 个键没有 Vue 字典源：`PageDetail.ReactivateBtn`（en 补译）、`PageDetail.WindowTitle`、`PageDetail.LoadFailed`、`Ops.ReportTitle`、`Pipeline.StageTip`、`Common.RequestFailed`（后两类是格式串，中英相同）。zh 文案由本设计给出，实施记录的串表增量表逐条登记，P6 的 en 走查再审 | — |
| R-7 | 无 UIA 覆盖的四处 | ① 确认对话框的多选形态（P2 无调用方，P5 首次使用）；② 无参重建的状态回放（语言切换入口只在设置页，详情页上到不了，D-WN-13.3 已说明此刻不可达；回放的封堵是防御性的）；③ 剪贴板真实内容（见 R-5 ③）；④ 确认对话框的 Esc 关闭与点遮罩不关闭（现有驱动没有发按键、点坐标的辅助函数） | 前两项代码走查；①在 P5 用到时补断言；③在真机清单第 25 条；④在真机清单 #33 / #33a |
| R-8 | 真实数据护栏 | P1 的「版本落后」渲染（卡片尾注、升级横幅）此前没有冒烟覆盖；P2 要对它做等价重构（§4.12） | I-8 用落后夹具补上。用户真实数据上有 6 个 1.0.3 写入的项目（`02-impl-pages.md:162`）——重构前后由主会话在真实数据上目视比对一次（只读） |
| R-9 | 与路线总纲的口径冲突 | roadmap §3 的验收写「激活/摘除/同步在真机项目仓实测」（`00-roadmap.md:47`）；本轮纪律是写类操作只能对临时目录里的项目副本做 | 按本轮纪律：隔离副本上实测（§5、§6）；对用户真实项目的写操作留给用户验收后自行执行。**请主会话确认是否修订 roadmap 句面** |
| R-10 | 夹具新手段（请主会话知情） | 「版本落后」用「改了版本号的引擎副本 + PUT settings + activate」构造，「引擎不可用」用「删掉引擎副本 + 再 PUT settings」构造，「被门禁拒绝」用 PUT doc 写坏清单构造（§5.2）。都不写项目仓文件，符合 D-WN-19.3；但它们是新手段，本轮只在源码树起的隔离实例上验证过，**没有在发布闭包上验证** | 实施时在 `smoke-ui.ps1` 的发布闭包上首跑确认；不成立则该断言降为真机清单项并上报 |
| R-11 | 环境相关 | ① 带栈孵化能否激活取决于随发栈的 check 结果（当前是 `activated`）；② E-07 表单取决于环境变量（§5.2 末）；③ 服务端文案语言取决于机器语言（冒烟用回读对账，不受影响） | 实施记录写明首跑时的实测值 |
| R-12 | 承 R-8（总设计） | 窗口标题按页覆盖后，二启聚焦走「含标题」回退分支 | 默认采用 |
| R-13 | 承 R-10（总设计，补充一条） | Vue 现状缺口清单里再加四条原生已修正的：历史写后不刷新、流水线加载 / 失败显示成无索引、激活区取数失败停在加载中、状态与操作区的 off 之后激活区不复位（§9 V-2 ~ V-5、V-7） | 进追平判定表 |
| R-14 | 未运行 | 本轮没有构建、没有跑两级冒烟、没有起原生实例；§10.3 的元数据与字形结论来自本机文件核对，不是编译验证 | 实施开工时以实跑为准 |
| R-15 | 冒烟规模 | 新增 43 条断言行（I–N 六段，其中「扩展」级 5 条），驱动一轮的时长会明显变长（多了一次孵化、十几次 UIA 往返） | 首跑记录耗时；超过可接受范围时把「扩展」级断言拆到 `-Extended` 开关后 |
| R-16 | **Vue 现状缺陷（上报，不在本期修）** | `engine/gui/src/components/ReportPanel.vue:81` 的正则字面量首尾是两个退格控制符（U+0008），不是 `\b`：`od -c` 与码位读取都可见（首末码位都是 `8`），`git show HEAD:` 同样字节（自初始提交 `8b05f58` 起）；`engine/gui`、`engine/cli/lib`、`engine/gui-winui` 的源码里含这个字节的只有这一行。后果：`fixKeys` 恒为空，**Vue 详情页的 E-07 修复行从不出现**——本轮拿真实的 C-08 说明文本实测：仓内写法得 `null`，意图写法得 `[ 'BACKEND_ROOT' ]`（§10.3）。原生按意图写法实现，修复行可用（§9 V-17） | Vue 侧的修法是把那两个字节换成 `\b`（一行）。按本轮纪律 `engine/gui` 零变更，是否单独修由主会话定 |
| R-17 | 需拍板（沿 P1 既有口径） | 详情头的激活芯片与列表卡共用同一套组装：已激活「激活: <名>」、仅有栈「仅技术栈」、未激活「未激活」。Vue 的详情头与列表卡在非激活态是「激活: 仅技术栈」「激活: 未激活」——`gui.list.activeLabel` 在 Vue 里是芯片的固定前缀（`DetailView.vue:127-131`）；P1 列表卡已按不带前缀实现（`ViewModels/ProjectListViewModel.cs:133-137`） | 默认沿 P1 口径（两处同构优先，不在 P2 翻 P1 的案）。要对齐 Vue 就列表卡与详情头两处一起改，各一行 |
| R-18 | 需拍板（跨期口径已统一，修订 1；用户可否决） | 确认对话框点遮罩不关闭（§4.9）：WinUI 1.8 的 `ContentDialog` 没有轻消失，Vue 是点遮罩即关。评审后口径已统一：总览 v1.1 把它定为全应用口径——D-WN-16 的契约句（`10-design-overview.md:251`）与 D-WN-17.8（`:289`）都写「点对话框外的遮罩不关闭，登记为与 Vue 的差异」，R-14（`:497`）记了统一经过；P3 设计 v1.2 不再把遮罩写进依赖（`12-design-p3.md:238`、R-16 `:722`）；P5 设计 v1.2 已结案（`14-design-p5.md:43`、`:711`、R-P5-19 `:1295`，后两处标了已定稿） | 默认按本文实施（Esc = 取消、点遮罩不关闭，登记差异 V-20），进追平判定表。用户要另一边时，按总览 R-14：由 P2 先做可行性验证（在 `ContentDialog` 的遮罩上自己接点击事件，依赖模板内部结构，本文没有可行性证据），再回写 D-WN-17.8，并让首启向导与列表页的移除确认一起跟进 |
| R-19 | 跨期口径，已定稿（修订 2） | 分区登记表带「标题键 / 胶囊键」两个字段（§1.6），`PageDetail.NavDomains` 归 P4 入表。评审时总览 D-WN-14.2 只列「标题键」一个键，P4 设计写「该键属 P2」、串表增量里没有这个键、冒烟没有胶囊断言；评审后两份都已对齐——总览 v1.1 的 D-WN-14.2（`10-design-overview.md:196`）与 D-WN-20.3（`:400`），P4 设计 v1.1 的登记行与入表归属（`13-design-p4.md:136-137`）、串表增量（`:241`）、冒烟 S19 / S20（`:831-832`）、验收项 A42（`:912`） | 按本文实施（P2 交付带胶囊键的登记表），没有要主会话再定的事。P4 设计的随动说明（`13-design-p4.md:138`、`:841`）已按本文的写法写明：I-4 的期望清单自维护，P4 不改它，只保证 `PageDetail.NavDomains` 既在串表里、也在驱动读的键清单里 |

## 8. 后端变更

**无。** 本设计消费的端点全部现成，字段够用。已知摩擦点都在客户端侧解决：没有单项目端点（D-WN-15.2）；历史旧行格式无法在隔离实例采样（按弱契约读）；GET doc 不收 `.yaml`（只影响冒烟夹具的还原，不影响功能）；`created_with` 只能由引擎写入（用引擎副本构造落后态）。

## 9. 与 Vue 对照的差异登记（实施记录第 8 项照此写）

| # | 差异 | 性质 |
|---|------|------|
| V-1 | 「重新激活」被拒时显示失败与原因；Vue 显示成功 | 行为修正（R-4） |
| V-2 | 历史分区在页内写操作之后自动重取；Vue 只在挂载时取一次（`HistorySection.vue:21`） | 修正 Vue 现状缺口 |
| V-3 | 流水线分加载 / 失败 / 无索引三态；Vue 把加载中与取数失败都显示成无索引行（`PipelineBar.vue:38`） | 修正 Vue 现状缺口 |
| V-4 | 历史取数失败显示失败态；Vue 按空列表显示（`HistorySection.vue:17-18`） | 修正 Vue 现状缺口 |
| V-5 | 激活区取数失败：就地失败态 + 消息；Vue 只发消息、分区停在「加载中…」 | 修正 Vue 现状缺口 |
| V-6 | 状态与操作的四个按钮有进行中态；Vue 没有 | D-WN-15.5 要求 |
| V-7 | 任何一处 off 之后激活区选择都复位；Vue 只有激活区自己的 off 会复位 | 修正 Vue 现状缺口 |
| V-8 | 报告面板不实现清单形态（无调用方） | 不搬死代码（R-1） |
| V-9 | 进入详情时总览取数失败：原生分「引擎不可用 / 其它失败 / 项目确实不在」；Vue 一律报「项目已不存在，已返回列表」 | 修正 Vue 现状缺口 |
| V-10 | 锚点胶囊 P2 只有两枚（状态与操作、激活）；Vue 四枚 | D-WN-14.2 规定 |
| V-11 | 历史行用系统 `Expander`，不用自绘的 `▾` `▸` 字符 | D-WN-17.5、D-WN-17.9 |
| V-12 | 报告面板内部不内滚，整块撑开 | D-WN-17.2 |
| V-13 | 详情页 doctor 芯片没有悬停提示（对齐 Vue 详情）；列表卡有 | 对齐 |
| V-14 | 窗口标题随页变化（D-WN-13.6） | 新增 |
| V-15 | 本地化时间用固定格式串对齐 JS Intl 的输出（§4.8） | 对齐手段不同，结果逐字相同 |
| V-16 | 剪贴板写失败时降级为「请手动复制」消息——与 Vue 相同；但 Vue 的降级只在浏览器拒绝剪贴板权限时发生，原生还会在窗口不在前台时发生 | 平台差异 |
| V-17 | E-07 修复表单在原生可用；Vue 现状因正则写坏从不显示（R-16） | 修正 Vue 现状缺陷 |
| V-18 | 流水线阶段点：Vue 是 `●`（已完成）`◉`（进行中）`○`（待办）三个字符，轨道对读屏隐藏；原生是圆圈对勾 / 实心圆 / 空心圆三个图标 + 三种颜色 + 当前阶段圆环，每个点对读屏报「阶段标题 · 状态」 | 手段不同，三态更好分辨 |
| V-19 | 详情头非激活态芯片不带「激活:」前缀（沿 P1 列表卡口径；Vue 是「激活: 未激活」「激活: 仅技术栈」） | 沿 P1 既有口径（R-17，需拍板） |
| V-20 | 确认对话框点遮罩不关闭；Vue 点遮罩即关（`ConfirmDialog.vue:31`） | 平台差异（WinUI 1.8 的 `ContentDialog` 没有轻消失；R-18） |

## 10. 验证记录（本轮实读实跑；未运行项如实列出）

### 10.1 实读清单

只列本轮确实读过的文件；行区间以正文引用为准——这些引用行在成文后用脚本逐条打出首末行复读过一遍（§10.3）。

| 面 | 已读 |
|----|------|
| 设计方法与前期文档 | `.claude/skills/design/SKILL.md`、`.claude/skills/design/d4-interaction.md`；`engine/gui-winui/README.md`；`02-impl-pages.md`；`10-design-overview.md`；`00-roadmap.md` |
| Vue 过渡客户端（`engine/gui/src/`） | `views/DetailView.vue` 全文；`views/ListView.vue`、`App.vue`、`api.js`、`i18n.mjs`、`router.js` 的相关段；`components/` 下 `OpsSection.vue`、`ActivateSection.vue`、`HistorySection.vue`、`PipelineBar.vue`、`ConfirmDialog.vue` 全文与 `ReportPanel.vue` :1-205；`store.js` :1-106；`format.js`、`timefmt.mjs` 全文；`lang/zh-CN.mjs`、`lang/en.mjs`（脚本逐键读）；`styles.css` 的详情、报告、激活、流水线、历史行、确认钮各段 |
| 服务端 | `engine/gui/server.js` 的 `getCore`、请求体上限、`historyDigest` / `projectAction`、注册表的增删改、总览、向导、流水线、文档写入、修复、历史各段；`engine/gui/lib/history.js`、`lib/pipeline.js` 全文，`lib/fixes.js` 的缺失清单与修复码，`lib/docs.js` 的白名单与读写，`lib/registry.js` 的改备注与改绑，`lib/scaffold.js` 的向导骨架；`engine/cli/lib/core.js` 的 `validateRoot`、`readEngineVersionDetail`、`doctor` 返回块、`listProfiles`、`checkProfile` 的 E-02 与返回块、`activateCombo`、`offProfile`、`syncMounts`；`engine/cli/lib/lang/zh-CN.js` 只按本文引用的几条短句查过（`en.js` 没读） |
| 原生工程（`engine/gui-winui/`） | `MainWindow.xaml`、`MainWindow.xaml.cs` 的导航、壳上按钮、标题、语言切换、首启向导各段；`App.xaml` 的样式段；`Views/` 下 `NavigationRegistry.cs`、`PageBase.cs`、`WrapLayout.cs`、`ProjectListPage.xaml(.cs)`、`AddProjectPage.xaml(.cs)`、`SettingsPage.xaml.cs`、`OnboardingDialog.xaml(.cs)`，`AboutPage.xaml` 只查了文本可选的写法；`ViewModels/ProjectListViewModel.cs` 的卡片投影与错误分支、`ViewModels/ShellViewModel.cs` 的 `NoteSettings`；`Infrastructure/EngineApi.cs`、`Services.cs`、`LocalizationService.cs`、`SingleInstance.cs`；`Strings/` 两份串表（脚本逐键读）；`EngineGuiWinUI.csproj`；`tools/smoke-ui/Program.cs` 的壳启动、注册夹具、向导消失等待、取值、串表读取、收尾各段 |

本文没有引用、也不依赖其内容的：`engine/gui-winui/tools/` 下的 `smoke.ps1`、`smoke-ui.ps1`、`check-res-keys.mjs` 与 `tools/smoke-ui/SmokeUi.csproj`（冒烟与门禁的跑法以 `02-impl-pages.md` §11.5 的记录为准）、`Infrastructure/` 下的 `ServerHost.cs` 正文、`JobObject.cs`、`WindowIcon.cs`、`NativePickers.cs`、`LaunchOptions.cs`、`Views/AdaptiveGridLayout.cs`。涉及它们的只有一句「`smoke-ui.ps1` 本体不改」（D-WN-19）。

### 10.2 隔离实例取样（本轮实跑）

- **命令形态**：`USERPROFILE` / `HOME` / `TEMP` / `TMP` 指到 `%LOCALAPPDATA%/Temp/p2-design-probe/` 下的独立目录，`node engine/gui/server.js --port 47791`（后台起、等端口就绪、跑取样脚本、`kill $PID`）；取样脚本是只发 HTTP 的 Node 脚本，放在同一临时目录（不在仓库里）。服务端日志确认注册表落在隔离家目录。写操作全部落在该临时目录内的项目副本；用户真实的 `~/.ai-project-engine` 没有读写（只在最后 `ls -la` 看了一眼 `settings.json` 的修改时间，未变）。
- **一次自找的失误**：第五轮里我把 `cd` 和 `node … &` 写在同一行，`$!` 拿到的是子壳的 PID，node 成了孤儿并继续监听 47791。当即用 `Get-CimInstance` 核对 PID 69600 的命令行是 `node.exe engine/gui/server.js --port 47791`（本会话自己的实例）后 `taskkill /F /PID 69600` 结束；复查 47791–47796 无残留、47730 / 47798 无监听（本来就没有）。没有触碰任何用户进程。
- **五轮的结论**（§5.2 夹具表「轮次」列指这里的轮次）：
  - 第一轮（S 系列）：wizard / profiles / doctor / check / 被拒与成功的 activate / sync（`synced` 与 `noop`）/ off / fix / history（`limit` 边界）/ PATCH（成功、路径不存在、路径被占、空体、未注册 404）/ 各端点未注册 404。隔离家目录里的历史文件证实**被拒的激活也记史**。
  - 第二轮（T 系列）：PUT doc 改 INDEX 得到进行中 / 已交付的流水线；旧版本引擎副本构造落后态并还原；PUT doc 写坏 `profile.yaml` 后 check FAIL、激活被拒；删项目目录得到不可读行，此时 pipeline 仍返回 200 的无索引；**直接 PUT 不存在的 `engineRoot` 被 400 拒绝**。
  - 第三轮（U 系列）：删掉引擎副本之后服务端仍照常服务（引擎已加载在内存里）。
  - 第四轮（V 系列）：再 PUT 一次 settings 才重新解析 → `settings.ok:false`；overview / profiles / doctor 503；history 200；PATCH 备注成功；恢复后正常。
  - 第五轮（W 系列）：可解析但缺文件的 `profile.yaml` 经 PUT doc 写入后，check 的失败项是 schema 检查（说明档案解析成功、`parseOk` 为真）；激活被拒；改绑到非引擎目录的短句；空白备注不被服务端 trim。
  - 时间与格式：`Intl.DateTimeFormat('zh-CN', {dateStyle:'short', timeStyle:'short'})` 对 `2026-12-10T18:25:14.346Z` 输出 `2026/12/11 02:25`，`en` 输出 `12/11/26, 2:25 AM`（本机时区 Asia/Shanghai）；.NET 同一时刻 `zh-CN` 的短日期 + 短时间 = `2026/12/11 02:25`，`en-US` = `12/11/2026 2:25 AM`（年份是四位、中间没有逗号——所以 en 要用固定格式串）。.NET 一侧是在 pwsh 7.6（.NET 10）上试的，应用跑在 .NET 8 上；两者的 ICU 文化数据同源，但**没有在 .NET 8 上复跑**。

### 10.3 元数据、字形与文档核对（本轮实跑）

| 项 | 动作 | 结果 |
|----|------|------|
| WinAppSDK 版本 | 读 `EngineGuiWinUI.csproj:42` 与 `engine/gui-winui/obj/project.assets.json` | 工程引用 `Microsoft.WindowsAppSDK/1.8.260921001`，解析出的界面包是 `Microsoft.WindowsAppSDK.WinUI/1.8.260803003`；下面两行读的就是这个包里的元数据与文档 |
| WinUI 类型与成员 | 用 `System.Reflection.Metadata` 读该包的 `metadata/Microsoft.UI.Xaml.winmd` | 实存：`Expander`（及 `ExpanderAutomationPeer`）、`ProgressBar`、`ProgressRing`、`RadioButtons`、`RadioButton`、`CheckBox`、`ListView`、`ItemsRepeater`、`StackLayout`、`HyperlinkButton`、`FontIcon`、`InfoBar`、`ContentDialog`、`TextBox`、`ScrollViewer`、`ScrollView`、`Primitives.ToggleButton`、`Shapes.Ellipse`、`BringIntoViewOptions`、`AutomationProperties`。声明成员：`ScrollViewer.ChangeView` / `VerticalOffset` / `ScrollableHeight` / `ViewChanged`、`UIElement.StartBringIntoView` / `BringIntoViewRequested` / `XamlRoot`、`BringIntoViewOptions.AnimationDesired` / `VerticalAlignmentRatio` / `VerticalOffset`、`Expander.IsExpanded` / `Header` / `Expanding` / `Collapsed`、`TextBlock.IsTextSelectionEnabled`、`RadioButton.GroupName`、`ToggleButton.IsChecked` / `Checked` / `Unchecked`、`ContentDialog.Closing` / `Closed` / `ShowAsync`、`InfoBar.IsOpen` / `Severity` / `Message` / `Title` / `IsClosable`、`TextBox.Text` / `PlaceholderText` / `TextChanged`、`ProgressRing.IsActive`、`FontIcon.Glyph` / `FontFamily`。**不存在**：`SelectableTextBlock`；`ScrollViewer` 没有 `ScrollTo`。`Microsoft.UI.Xaml.xml` 文档：`ChangeView` 返回「true if the view is changed; otherwise false」（:22290-22306），`StartBringIntoView`（:5301-5306） |
| 主题资源键 | 在 Release 构建产物（`bin/x64/Release/…/win-x64/` 的 `*.pri` 与 XAML 相关 dll）里按 UTF-16LE 检索 | §4.11 列出的键全部命中（`AccentTextFillColorPrimaryBrush` 在 `Microsoft.UI.Xaml.Controls.pri`）；对照项 `ControlContentThemeFontHeight` 不命中 |
| 图标字形 | 官方字形表（WebFetch）取码位；再用本机已安装的「Segoe Fluent Icons」把 17 个候选码位逐个渲染成图目视核对 | E73E 对勾、E711 叉、E7BA 警告三角、E70D / E70E / E76C / E76B 四个箭头、E8C8 复制、EA3A 空心圆、EA3B 实心圆、EA39 圆圈叉、E930 圆圈对勾、E81C 历史、E72C 刷新、E946 信息。另两个按记忆猜的码位是错的（E71C 是漏斗、E734 是星形）——所以 §4.11 的码位以这次出图为准 |
| 剪贴板 | WebFetch `Clipboard.SetContent` 文档 | 「Call this method only when the application is in the foreground, or when a debugger is attached.」不满足时抛异常（§4.10） |
| FlaUI 5.0 | 用反射读 NuGet 缓存里 `flaui.core/5.0.0/lib/net48/FlaUI.Core.dll` | `ITogglePattern.Toggle()` 与 `ToggleState`（Off / On / Indeterminate）；`IExpandCollapsePattern.Expand()` / `Collapse()` 与 `ExpandCollapseState`；`IValuePattern.SetValue(string)` 与 `Value`；`ISelectionItemPattern.Select()` 与 `IsSelected`；`IInvokePattern.Invoke()` |
| 串表映射 | 脚本生成 §2.3（Vue 键 → 原生键，带两份字典行号）；成文后再用脚本把表里 100 个键逐值对回两份字典，并查重名、占位符、两份字典里的控制符与非常规空白 | 字典来源 94 键零不符（含 6 个首尾带空格的值），字面量 / 原生新增 6 键；与既有 142 键零重名；zh / en 占位符集合零不一致；两份字典里只有 `gui.wiz.*` 两个值含换行（不在本期范围）。迁移后 242 键 |
| Vue 缺陷实证 | `od -c` 看 `ReportPanel.vue:81`；脚本取该行正则字面量的码位，分别按「仓内原样」与「意图写法」对真实的 C-08 说明文本跑 `match`；`git show HEAD:engine/gui/src/components/ReportPanel.vue` 同行对比 | 字面量首末码位都是 `8`（U+0008）；仓内原样得 `null`，意图写法 `\b[A-Z][A-Z0-9_]{2,}\b` 得 `[ 'BACKEND_ROOT' ]`；HEAD 与工作区同字节（§7 R-16） |
| 引用复核 | 脚本从本文抽出全部「路径:行号」引用，解析文件、校验行号范围并打出首末行，逐条目视核对；字典行号改为逐值比对 | 可解析的引用文件都存在、行号都在范围内；复核中改掉 1 处路径笔误（`ViewModels/` 写成了 `Views/`）。裸行号（`:110` 这种）不单独抽，随所在句一起读 |
| Vue 侧引用面 | grep `engine/gui/src` | `ReportPanel` 只有两个宿主；`command === 'list'` 只在判定函数里；`gui.detail.navActivate`、`gui.rp.listActive`、`gui.list.activeVal`、`gui.detail.staleTip` 在字典外零使用（后者的同文以字面量形式出现在 `DetailView.vue:138`）；清单形态的 9 个键只出现在 `ReportPanel.vue` 的清单模板里（`gui.rp.thDepends` 另被 `DomainsSection.vue` 用，归 P4） |
| 发布闭包布局 | `ls` 标准发布目录的 `engine-root`（只读）与 `du` | `engine-manifest.json` + `engine/` + `profiles/`，约 4.0 MB，没有 `.claude/` |
| **未运行（如实）** | `dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、gui `npm test`、`vite build`、`check-res-keys`、任何原生实例 | 本轮是设计轮、未改代码，故未跑。现状基线以 `02-impl-pages.md:207-209` 的记录为准（构建 0 警 0 错、smoke.ps1 14 项、smoke-ui 32 项、gui 46/46、vite build 过、串表 142 键），**不是本轮复跑的结果** |

## 附录 A：真实载荷样本（本轮隔离实例实测，路径已替换为 `<临时目录>`）

**总览行（三种形态）**

```
{"id":"7e30…","root":"<临时目录>\\engine-root","note":"probe-engine","engineVersion":"1.0.4","engineVersionSource":"manifest","active":"","stacks":[],"doctor":{"verdict":"FAIL","summary":{"pass":12,"warn":1,"fail":1}}}
{"id":"3b3b…","root":"<临时目录>\\probe-app","note":"probe-wiz","engineVersion":"1.0.4","engineVersionSource":"created_with","active":"probe-app","stacks":["node-nestjs-mongo"],"doctor":{"verdict":"PASS","summary":{"pass":14,"warn":0,"fail":0}}}
{"id":"3b3b…","root":"<临时目录>\\probe-app","note":"probe-wiz","error":"--root 路径不存在：<临时目录>\\probe-app"}
```

**profiles（节选）**

```
{"tool":"engine-cli","command":"list","version":"1.0.4","root":"…","ts":"2026-12-10T18:25:14.373Z",
 "activation":{"active":"probe-app","stacks":["node-nestjs-mongo"]},"profilesDirExists":true,
 "profiles":[
  {"name":"go-vue3","type":"techstack","title":"Go + Vue3 全栈（…）","depends":[],"active":false,"inStack":false,"parseOk":true,"parseError":null,"origin":"engine","selectableAsStack":true},
  {"name":"node-nestjs-mongo","type":"techstack","title":"Node/TS/NestJS 单服务栈（…）","depends":[],"active":false,"inStack":true,"parseOk":true,"parseError":null,"origin":"engine","selectableAsStack":true},
  {"name":"probe-app","type":"business","title":"Probe App","depends":["node-nestjs-mongo"],"active":true,"inStack":false,"parseOk":true,"parseError":null,"origin":"project","selectableAsStack":false}]}
```

**pipeline（三种形态）**

```
{"current":null,"nextCommand":null,"stages":[],"reason":"no-index"}
{"current":"design","nextCommand":"/design","reason":null,"stages":[
  {"id":"design","title":"设计 D0-D4","status":"pending","command":"/design"},
  {"id":"gate1","title":"Gate 1","status":"pending","command":"/validate"},
  {"id":"backend","title":"后端 B1-B7","status":"pending","command":"/feature"},
  {"id":"frontend","title":"前端 F1-F4","status":"pending","command":"/feature"},
  {"id":"gate2","title":"Gate 2","status":"pending","command":"/validate"}]}
{"current":"backend","nextCommand":"/feature","reason":null,"stages":[… design:complete, gate1:complete, backend:in_progress, frontend:pending, gate2:pending …]}
```

**check 报告（节选，C-08 警告）**

```
{"tool":"engine-cli","command":"check","version":"1.0.4","root":"…","ts":"…","verdict":"WARN","summary":{"pass":10,"warn":1,"fail":0},
 "profile":{"name":"probe-app","type":"business","chain":["node-nestjs-mongo"]},"gate":"允许激活（/profile use）",
 "checks":[{"id":"C-01","title":"manifest 可解析且符合 schema","status":"pass","detail":"字段齐全"}, …
           {"id":"C-08","title":"requires_env 已配置","status":"warn","detail":"缺失（E-07）：node-nestjs-mongo 需要 BACKEND_ROOT；写入 .claude/settings.json env 或系统环境变量"}, …]}
```

**激活报告（成功，节选）**

```
{"tool":"engine-cli","command":"activate","version":"1.0.4","root":"…","ts":"…","combo":{"business":"probe-app","stacks":["node-nestjs-mongo","react-vite-web"]},
 "chain":["node-nestjs-mongo","react-vite-web","probe-app"],"status":"activated",
 "profile":{"name":"probe-app","type":"business","chain":["node-nestjs-mongo","react-vite-web","probe-app"]},
 "mode":"copy","mounts":["profiles/node-nestjs-mongo/skills/node-specs → .claude/skills/node-specs (copy)", …],
 "mountsRaw":[{"layer":"node-nestjs-mongo","src":"profiles/node-nestjs-mongo/skills/node-specs","dst":".claude/skills/node-specs","mode":"copy"}, …],
 "overrides":[],"cleaned":4,"claudemd":"rewritten",
 "warns":[{"code":"E-07","msg":"环境变量 BACKEND_ROOT 未配置（node-nestjs-mongo 需要）— settings.json env 节添加 \"BACKEND_ROOT\": \"<路径>\""}],
 "note":"激活完成；重启会话后生效"}
```

**激活报告（门禁拒绝）**

```
{"tool":"engine-cli","command":"activate","version":"1.0.4","root":"…","ts":"…","combo":{"business":"no-such-profile","stacks":[]},"status":"refused",
 "profile":{"name":"no-such-profile","type":"business","chain":[]},"verdict":"FAIL","summary":{"pass":10,"warn":0,"fail":1},
 "reason":"check(no-such-profile) 存在 FAIL，禁止激活（engine-cli check no-such-profile 查看明细）","checkSummary":{"pass":10,"warn":0,"fail":1},
 "checks":[{"id":"C-01","title":"manifest 可解析且符合 schema","status":"fail","detail":"profiles/no-such-profile/profile.yaml 不存在"}, …]}
```

**off / sync / fix**

```
{"tool":"engine-cli","command":"off","version":"1.0.4","root":"…","ts":"…","status":"off","cleaned":6,"claudemd":"rewritten","note":"已回到纯引擎态；重启会话后生效"}
{"tool":"engine-cli","command":"sync","version":"1.0.4","root":"…","ts":"…","status":"synced","updated":4,"changed":0,"relinked":0,"symlinkChecked":0,"note":"copy 挂载已全量重复制"}
{"tool":"engine-cli","command":"sync","version":"1.0.4","root":"…","ts":"…","status":"noop","note":"无挂载记录（纯引擎态或未激活），无需同步"}
{"fixed":{"code":"E-07","note":"已写入 BACKEND_ROOT（node-nestjs-mongo 需要，.claude/settings.json env）"},"report":{…check 报告，verdict PASS，summary {pass:11,warn:0,fail:0}…}}
```

**history（一条 wizard 与一条 fix）**

```
{"ts":"2026-12-10T18:25:14.346Z","action":"wizard","combo":{"business":"probe-app","stacks":["node-nestjs-mongo"]},"result":"activated","summary":"创建 <临时目录>\\probe-app · 已生效","detail":{"git":{"initialized":true},"mounts":4,"warns":1,"reason":null}}
{"ts":"2026-12-10T18:25:14.489Z","action":"fix","combo":null,"result":"fixed","summary":"修复 E-07 · 已写入 BACKEND_ROOT（node-nestjs-mongo 需要，.claude/settings.json env）","detail":{"code":"E-07","note":"已写入 BACKEND_ROOT（node-nestjs-mongo 需要，.claude/settings.json env）"}}
```

**引擎不可用时的 503**

```
HTTP 503 {"ok":false,"error":"路径不存在或非目录：<临时目录>\\engine-tmp（E-ROOT-1）"}
```

## 附录 B：追平判定表的 P1 + P2 行（P2 实施记录首次建表时取用；D-WN-21.2）

列：期 ｜ 功能区 ｜ Vue 对应物 ｜ 原生落点 ｜ 结论 ｜ 证据（实施记录填）。P2 各行的「结论」只有两种填法——**追平**，或**追平并有登记差异**（差异编号指 §9）。

| 期 | 功能区 | Vue 对应物 | 原生落点 | 结论 |
|----|--------|-----------|----------|------|
| P1 | 项目列表（汇总带 / 卡片 / 空态 / 升级横幅 / 移除） | `ListView.vue` | `ProjectListPage` | 实施记录既有结论 |
| P1 | 添加已有项目 | `AddView.vue` 单模式 | `AddProjectPage` | 同上 |
| P1 | 设置 / 关于 / 首启向导 | `SettingsView.vue` `AboutView.vue` `OnboardingModal.vue` | 三页一对话框 | 同上 |
| P2 | 列表卡进详情、返回、页签高亮 | `ListView.vue:60-62`、`DetailView.vue:105` | §1.3–§1.5 | 追平并有登记差异（窗口标题，V-14） |
| P2 | 项目头：标题 / 路径与版本尾注 / 芯片 | `DetailView.vue:115-134` | §4.3 | 追平并有登记差异（V-13、V-19） |
| P2 | 备注内联编辑、改绑 | `DetailView.vue:62-99`、`:140-149` | §4.3 | 追平 |
| P2 | 重新激活（幂等重放） | `DetailView.vue:44-59`、`:138` | §4.3 | 追平并有登记差异（V-1） |
| P2 | 流水线驾驶舱与复制命令 | `PipelineBar.vue` | §4.4 | 追平并有登记差异（V-3、V-18） |
| P2 | 状态与操作四钮 | `OpsSection.vue` | §4.5 | 追平并有登记差异（V-6） |
| P2 | 报告面板（逐项检查 / 写操作 / 原始 JSON / E-07 修复） | `ReportPanel.vue` | §4.6 | 追平并有登记差异（V-8、V-12、V-17） |
| P2 | 确认对话框 | `ConfirmDialog.vue`、`store.js:18-48` | §4.9 | 追平并有登记差异（V-20；多选形态 P2 无调用方） |
| P2 | 激活区 | `ActivateSection.vue` | §4.7 | 追平并有登记差异（V-5、V-7） |
| P2 | 操作历史 | `HistorySection.vue`、`timefmt.mjs` | §4.8 | 追平并有登记差异（V-2、V-4、V-11、V-15） |
| P2 | 锚点导航 | `DetailView.vue:38-41`、`:106-112` | §1.6、§4.2 | 追平并有登记差异（V-10，P3 / P4 后消除） |
| P2 | 引擎不可用 / 项目不存在 / 不可读 / 加载失败四态 | `DetailView.vue:22-30`、`:121-124`、`:159` | §4.14 | 追平并有登记差异（V-9） |
| — | 未追平（后续期） | 文档分区（P3）、领域视图（P4）、技术栈页签与向导（P5） | — | 待后续期 |

## 修订记录

评审提出三条须在实施前解决的问题。逐条核对结论：第 1、2 条属实，本文已改；第 3 条不涉及本文，未改。下文的「修订前行号」指 v1.0（本次修订前）的行号。并行会话的四份分期设计与总览在本次修订期间一直被各自的作者改着，文中对它们的引述以 04:54 读到的版本为准：总览 v1.1（04:51）、P3 v1.2（04:35）、P4 v1.1（04:53）、P5 v1.2（04:52）、P6 v1.2（04:53）；它们之后仍可能再改，引行号时请连同决策号、风险号一起看。总览 v1.1 保证第 490 行以前的行号不变，本文引它的 `:196`、`:251`、`:289`、`:345`、`:400` 都在这一段；`:497` 以后是它表尾与文末新增的行，以 04:51 读到的为准。P5 把本文这一版称作「v1.2」，本文的版本号是 v1.1。总览 v1.1 落盘后，本文照它回改了五处过期句面（§1.6、§4.9、§5.3、R-18、R-19），都是行内改、不增删行；兄弟文档引本文的行号（本轮统计 26 处，最大到 `:1049`）不受影响。

### 修订 1　确认对话框点遮罩（评审：P2/P3 对 P5，两边要求相反）——属实，已改

- **原文**：§4.9 两种形态都写「Esc / 点遮罩 = 取消」（修订前 `:733-734`），并写「Esc 与遮罩点击就是取消，所以不需要放行标志」（`:741`）；真机清单 #33 要求「点取消 / 按 Esc / 点对话框外的遮罩，三种都关掉」（`:992`）。
- **核对**（本轮实读实跑）：
  - `gh issue view 2122 --repo microsoft/microsoft-ui-xaml --json number,title,state,createdAt,closedAt` → `{"closedAt":null,"createdAt":"2020-03-17T15:26:44Z","number":2122,"state":"OPEN","title":"Proposal: Add light dismiss option to ContentDialogs"}`。
  - WinUI 1.8.260803003 的文档 `…/microsoft.windowsappsdk.winui/1.8.260803003/metadata/Microsoft.UI.Xaml.xml`：`grep -a -o '[PME]:Microsoft\.UI\.Xaml\.Controls\.ContentDialog\.[A-Za-z]*'` 列出的 `ContentDialog` 成员里，名字带 `LightDismiss` 的是 0 个；带它的成员只出现在 `AppBar`、`AutoSuggestBox`、`CalendarDatePicker`、`ComboBox`、`DatePicker`、`Primitives.FlyoutBase`、`Primitives.Popup`、`SplitView`、`TeachingTip`、`TimePicker`。
  - `grep -rnE "Tapped|PointerPressed|LightDismiss|遮罩|空白" engine/gui-winui --include=*.cs --include=*.xaml`（去掉 bin/obj）没有一处是对话框的遮罩点击处理；相关的只有注释 `Views/OnboardingDialog.xaml.cs:108`「ESC/空白处关闭一律取消」和它下面只拦 `Closing` 的 `:139-146`。
  - Vue 出处 `engine/gui/src/components/ConfirmDialog.vue:31`：`<div class="modal-mask confirm-mask" @click.self="dismiss()">`——点遮罩即关是 Vue 在遮罩上自己接的。
  - 总览 v1.0 的 `10-design-overview.md:251`（`ConfirmDialog` 契约）只写「Esc = 取消」，没有遮罩一项；评审后总览 v1.1 在这一行与 D-WN-17.8（`:289`）补上了「点对话框外的遮罩不关闭」。
- **改动**：§4.9 两种形态改为「Esc = 取消；点对话框外的遮罩不关闭」并写明依据；真机清单 #33 改成「点取消 / 按 Esc 两种都关」，新增 #33a「点遮罩不关闭」；§9 新增 V-20，附录 B 的确认对话框一行同步；§7 新增 R-18，R-7 补第 ④ 处。
- **口径取哪一条**：取评审给的第一条——本文与 P5 的新建技术栈对话框（`14-design-p5.md:710`、`:1104`）、首启向导一致。第二条「做成点遮罩即关」本文拿不出可行性证据（1.8 没有现成能力），又要改首启向导的既有行为，不取。
- **并行会话的现状**：P3 设计 v1.2 已不把遮罩写进依赖并建议取这一条（`12-design-p3.md:238`、R-16 `:722`）；P5 设计 v1.2 已结案（`14-design-p5.md:43`、`:711`、R-P5-19 `:1295`，后两处标了已定稿）。三份设计都取「Esc = 取消，点遮罩不关闭」。
- **还差的**：没有。总览 v1.1 已定稿——D-WN-16（`10-design-overview.md:251`）、D-WN-17.8（`:289`）、R-14（`:497`）与它 §7 的修订 1（`:543-560`）写的都是这一条，并说明没有必须改的文档；本文 §4.9、§7 R-18 与本条据此结案。P3 的 R-16（`12-design-p3.md:722`）在 04:35 的版本里还写着「请主会话在总览 D-WN-16 补一句定稿」，那一句可以由 P3 负责人结案。
- **没有验证的**：没有起原生实例实测点遮罩；结论来自上游议题状态、1.8 文档的成员表和现有工程代码。

### 修订 2　「领域」锚点胶囊的串表键与登记行（评审：P2 对 P4）——属实，已改

- **原文**：登记表只有一个「标题键」字段并规定胶囊文字取自它（修订前 `:97`、`:583`）；`domains` 行写的是「标题键『领域』、P4（届时登记，键取 `gui.detail.navDomains`）」（`:102`）；§2.5 写「`gui.detail.navDomains` 随 P4 的领域分区登记」而没说谁入表（`:373`）。
- **核对**（本轮实读实跑）：
  - 一个键不够用：本文自己的 `activate` 行填的其实是胶囊键 `Report.BadgeActive`，而 §4.7 的分区标题是 `Activate.Title`——Vue 里这两个就是不同的串（`lang/zh-CN.mjs:262`「激活」、`:156`「激活（业务可选、技术栈多选）」）。`13-design-p4.md:136` 按本文的字段登记「标题键 `Domains.Title`」，胶囊就会显示成分区标题。
  - 键无人定义：`grep -n "NavDomains\|navDomains"` 于 10–15 号六份设计（本文按修订前的版本），只命中 `11-design-p2.md:102`、`:373` 与 `13-design-p4.md:136`；`13-design-p4.md:260` 的键数核对是 142 + 41 + 7 = 190，里面没有这个键；脚本读 `engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json`，各 142 键，都没有 `PageDetail.NavDomains`。
  - 缺键的后果：`Infrastructure/LocalizationService.cs:78-82` → `:85-93`，缺键时回退键名本身（`:92` `return key;`）。
  - 漏检：`grep -c "I-4" engine/design/engine-gui-winui-native/13-design-p4.md` → `0`；它的冒烟 S01–S18（`:804-823`）没有胶囊断言。评审时 `12-design-p3.md:473` 把 P4 落地时 I-4 的随动指给了 P4；P3 v1.2 已改掉这句，转而要求本文把 I-4 写成按名称包含（`:473`、`:747` 第 ② 条）。
  - Vue 字典：`gui.detail.navDomains` = 「领域」/「Domains」（`lang/zh-CN.mjs:371`、`en.mjs:371`）；`gui.docs.title` = 「文档」/「Docs」（`:222`）。
- **改动**：§1.6 登记表拆成「标题键 / 胶囊键」两列（胶囊键缺省 = 标题键），各行按 Vue 实际取键重填；写明 `PageDetail.NavDomains` **归 P4 入表**；新增「后续期登记新分区的随动清单」；§2.2、§2.5、§4.2 同步；§5.3 把 I-4 的胶囊期望清单改成从串表推出来（自维护，后续期不用改这条断言）；§7 新增 R-19。P3 落地时不必再改 I-4 的断言——`12-design-p3.md:473`、`:748` 里说的那次随动可以不做，P3 只需保留自己的 P3-01，并确认 `Docs.Title` 在驱动读的键清单里（总览 D-WN-19.5 的随动规则对自维护写法的要求就是这一句，`10-design-overview.md:345`）。
- **归属怎么定的**：键由第一个渲染它的期入表。P2 页面上没有「领域」胶囊，提前入表就是一个当期没有任何断言覆盖的键；这也是评审建议的第一种（P4 新增）。P3 的登记行（`12-design-p3.md:129`，标题键 `Docs.Title`）在新字段下不用改——文档的分区标题与胶囊是同一个串。P3 设计 v1.2 的 R-17（`12-design-p3.md:723`）给了两条出路，本文取第一条（P2 给登记行加一个胶囊键，保持 Vue 的「标题 = 领域视图、胶囊 = 领域」），键的归属也同它的建议。总览 v1.1 核对后定的是同一个做法（D-WN-14.2 `10-design-overview.md:196`、D-WN-20.3 `:400`、R-15 `:498`、§7 修订 2），并在 `:576` 写明不取另一种的理由（胶囊显示「领域视图」会与 Vue 不同）。
- **并行会话的现状**（按读到的时间先后）：P4 设计 v1.1 在 04:43 读到的版本已按本文对齐——`13-design-p4.md:136` 的登记行填了标题键 `Domains.Title` 与胶囊键 `PageDetail.NavDomains`，`:137` 写明由 P4 入表，`:112`（D-P4-13）的键数核对改成 142 → 191（含 `gui.detail.navDomains`），串表增量 `:241` 有这个键的一行。那一版 `:138` 还写着「把 `PageDetail.NavDomains` 追加进 I-4 的期望胶囊清单」，冒烟表里也没有 S19 / S20。04:53 再读，这两处都已补上：冒烟表有 S19（`:831`，胶囊名称断言：名为「领域」的 Button 恰好 1 个，不是分区标题也不是裸键名；键不在串表里时判失败、不得跳过）与 S20（`:832`，扩展级，点胶囊后本分区标题滚回视口），真机清单有 A42（`:912`），键数核对在 `:263`（191）。`:138`、`:841` 写了 I-4 的随动，已经按本文的写法写明：I-4 的期望清单自维护，P4 不改它，只保证 `PageDetail.NavDomains` 既在两份串表里、也在驱动读的键清单里（`:846`）——与本文 §1.6 的随动清单第 3 条一致。总览 R-15（`10-design-overview.md:498`）也记了 P4 已补上这几处。

### 修订 3　发布流水线落点与 client-latest 资产构成（评审：P6 对总览）——不涉及本文，未改

- **核对**：`grep -n "client-latest\|desktop-client\|D-WN-22\|Tauri\|NSIS\|Release\|workflows" engine/design/engine-gui-winui-native/11-design-p2.md` 只命中两行（修订前 `:772`、`:1113`），都是「Release 构建产物」里的主题资源键核对，与发布流水线无关。本文没有任何关于发布落点、`client-latest` 或 `desktop-client.yml` 的指令，无从修改。
- 评审所引各行本轮复读属实：`.github/workflows/desktop-client.yml:10`（paths 只有 `engine/gui/**` 与该 yml）、`:62-75`（client-latest 现为两件资产）；`00-decisions.md:231-232`；`00-roadmap.md:80-83`；`10-design-overview.md:464`、`:467`、`:490`、`:326`（其中 `:464`、`:467`、`:490` 三行已被总览 v1.1 在原行改写，句意不变，见下一条）。`15-design-p6.md` 在我复读之后被它的作者改过两次：04:37 的版本仍是相反的做法——`:28`（D-P6-9，job 加在 `desktop-client.yml`）、`:30`（D-P6-11，zip 进 `client-latest`）、`:673`（追加 `paths` 与在文件末尾加 job 的做法）、`:832-833`（与 D-WN-22.3 的差异登记）、`:893`（R-1 需拍板）、`:961`（移交主会话），这些行号已随它 v1.2 的改写失效；04:53 的 v1.2 已按总览口径重写（见下一条）。
- 两边怎么统一不在本文职权内，本文不替任何一边背书；P6 所引的 ask 原文本轮同样看不到。
- **成文后的变化**（04:53 复读）：两边已经对齐。总览 v1.1 改写了 D-WN-22.2 / 22.3（`10-design-overview.md:464`、`:467`）与 R-7（`:490`），口径不变（独立的 workflow、只出 CI 产物、不动任何 Release），写清了范围边界与触发条件（手动触发 + 推送到 `main` 且改动落在 `engine/gui-winui/**`）；P6 设计 v1.2 为这一条调用 `escalate`，按主会话的答复把 §7 重写成独立的 `build-winui` workflow、只出 CI 产物（`:600`、`:832-833`、R-1 `:895`、它的修订记录 `:979`）。总览在 04:51 读到的版本里，`:527` 的 (c) 与 `:593` 还写着 P6 的 §0 决策速查、§11.1、R-1、§14 是修订前的句面——那是总览修订时读到的情况，按 04:53 的 P6 v1.2 这几处都已改（`:28`、`:30`、`:832-834`、`:895`、`:967`）。本文照旧不涉及、未改。

### 附：顺带处理的一条（不在评审三条里）

`12-design-p3.md:747` 代表 P3 向本文提了两条要求。第 ② 条（I-4 按名称包含）已并入修订 2，按更强的做法改了；第 ① 条核对属实——本文只在首次加载写了「项目不存在」分支，写后重拉没写。已在 §1.8 补上：写后重拉找不到 id 走同一分支；重拉因别的原因失败按 §3.5 显示、页面已有内容不动。
