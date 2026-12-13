# engine-gui WinUI3 原生客户端 — 21 第二期（项目详情）实施记录

> 分工：§0–§10「实现」部分由 P2 实现者写（2026-12-11）；§11「冒烟与反向验证」由冒烟工程师补。
> 设计：同目录 `11-design-p2.md`（逐节对照见 §3），总览 `10-design-overview.md`，前期记录 `01-impl-skeleton.md` / `02-impl-pages.md`。

## 0. 结论先行

- 项目详情页（页头导航行 + 项目头 + 四个分区 + 消息条 + 页级状态面板）与六个跨期复用件按 `11-design-p2.md` 落地；
  `dotnet build` 0 警告 0 错误，`check-res-keys` 242 键成对，既有元素级冒烟 32 项全过，**后端零变更**。
- **有一处设计做不到，已按最小偏离处理并在此上报（§4.B）**：设计 §4.12 要求把 `ChipTemplate` 放进 `App.xaml`
  并让列表卡与详情页头直接拿它当 `ItemTemplate`。WinAppSDK 1.8 给每个 `DataTemplate` 实例挂一个回收池，
  应用级的同一个实例被所有芯片行共用一个池——隔离实例必现整页布局崩溃（根因与证据见 §5.9）。现在的做法：
  芯片的样式仍只有 `App.xaml` 这一份定义，但各芯片行的 `ItemTemplate` 是各自内联的一层包装模板。
- 实施中修掉 9 个自己这期引入或暴露的根因（§5），其中两个是**首期遗留**：列表卡「进详情 / 移除 / 悬停显隐」
  三个交互自首期起一直静默失效（§5.1），`WrapLayout` 排列误断行（§5.3）。
- 我这边**没有**做的：新增 I–N 冒烟断言（留给冒烟工程师，§6 给了 AutomationId 清单与 UIA 实测事实）、
  真实鼠标/键盘输入复验、窄窗 / 剪贴板成功支 / 语言切换回放（§7.2 逐条列明）。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build --nologo -v q`（在 `engine/gui-winui/`，终版代码） | `已成功生成。0 个警告 0 个错误`（00:00:17.76） |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs`（仓库根） | `串表键集一致: 242 键成对（zh-CN = en-US，无空值）`，exit 0 |
| 既有元素级冒烟（A–H，未改断言） | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File engine\gui-winui\tools\smoke-ui.ps1 -WorkDir %LOCALAPPDATA%\Temp\p2-impl\smokeui` | exit 0；输出 32 行 `[ok]`、无失败行；末行 `smoke-ui 通过：…全部成立`（跑了两遍，结果相同）。R-3 判结：页签点击改走 `ItemInvoked` 后「页签往返 / 加号进出添加页」仍通 |
| 隔离实例真数据验证 | 自己的实例：端口 47790、独立 HOME/USERPROFILE/TEMP、发布到 `%LOCALAPPDATA%\Temp\p2-impl\run1\publish`（未碰标准发布目录）；驱动 = 自写 FlaUI 探针（临时目录，不入仓），只用 UIA 模式 + `PrintWindow` 截图 | 清单见 §7.1 |

没有跑的：完整门禁脚本（按分工由脚本在冒烟工程师之后执行）；`smoke.ps1`（发布态启动冒烟）。

隔离验证期间用户会话处于锁屏：`Clipboard.SetContent` 恒失败（只验到降级支）、无法做真实鼠标/键盘输入。

## 2. 产物清单（全部在 `engine/gui-winui/`，未 commit）

新增：

| 文件 | 内容 |
|------|------|
| `Views/ProjectDetailPage.xaml(.cs)` | 详情页壳（§4.2）；实现 `IDetailSectionHost` |
| `ViewModels/ProjectDetailViewModel.cs` | 页头 VM + `ProjectNavState` / `ProjectChange` / `HeadOutcome` |
| `Views/Sections/DetailSectionRegistry.cs` | 分区登记表 + `IProjectSection` / `IDetailSectionHost`（D-WN-14） |
| `Views/Sections/PipelineBarSection.xaml(.cs)` / `OpsSection.xaml(.cs)` / `ActivateSection.xaml(.cs)` / `HistorySection.xaml(.cs)` | 四个分区 |
| `Views/Controls/SectionBox.cs` | 分区容器（无 .xaml，见 §4.C） |
| `Views/Controls/StatePanel.xaml(.cs)` / `ReportPanel.xaml(.cs)` | 状态面板 / 报告面板 |
| `Views/Controls/AutomationContainer.cs` / `ChipElement.cs` | 带自动化对等项的容器 / 代码侧建芯片（设计未列，见 §4.G） |
| `Views/ConfirmDialog.xaml(.cs)` | 应用内确认对话框（二选 + 多选） |
| `Views/FailureText.cs`、`Infrastructure/JsonRead.cs` | §3.5 错误短句口径 / 弱契约 JSON 读取（设计未列为文件，见 §4.G） |
| `Infrastructure/EngineApi.Project.cs` / `NativeClipboard.cs` / `LocalTime.cs` | §3.4 项目域端点与 DTO / 剪贴板 / 本地化时间 |
| `engine/design/engine-gui-winui-native/21-impl-p2.md` | 本记录 |

改动：`App.xaml`（`ChipTemplate`、`SectionBox` 类型样式）、`App.xaml.cs`（无净改动）、`MainWindow.xaml(.cs)`（`ItemInvoked`、
带参导航、无参重建回放）、`Views/PageBase.cs`（`CaptureState` / `WindowTitle` / `ShowMsg`）、`Views/NavigationRegistry.cs`
（`OwnerTag`、详情页登记）、`Views/ProjectListPage.xaml(.cs)`（§5.1 / §5.9）、`Views/SettingsPage.xaml.cs`、
`ViewModels/ProjectListViewModel.cs`（`ProjectRowProjection` 提炼、`ProjectCardVm.AutomationId`）、`Views/WrapLayout.cs`、
`Infrastructure/EngineApi.cs`（`EngineApiException.Local`）、`Strings/{zh-CN,en-US}/Resources.json`（142 → 242 键）、
`README.md`（结构段同步 + 三条布局约定 + 两条冒烟边界；设计 D-WN-21.3 要求同步结构段）。

## 3. 做了什么（按设计章节）

- **§1.5–§1.9 导航与生命周期**：页签点击改走 `ItemInvoked`（`MainWindow.xaml:22`），页签高亮按「归属页签」
  （`NavigationRegistry.OwnerTag`，详情页归属「项目」）；带参导航 `NavigateToProject(ProjectNavState)`；
  无参重建时按 `CaptureState()` 回放；详情页首次加载 `GET /api/overview` 与 `GET /api/settings` 并行，
  在途结果按加载序号丢弃；「项目不存在」走待显消息接力回列表（P2-08）。
- **§4.2–§4.3 页面与页头**：一条可滚长页（根 `ScrollViewer` 关横向滚动，遵 README 布局约定）；返回链接 + 锚点胶囊行
  两种页级状态共用；页头六行（标题 / 副行 / 芯片 / 工具钮 / 备注内联编辑 / 改绑面板）；窗口标题 = `{备注或路径} — {应用名}`。
- **§4.4–§4.8 四个分区**：流水线条（四态）、状态与操作（doctor / check / off / sync + 确认框 + 报告面板）、
  激活（业务单选 ⊕ 栈多选 → 组合激活，含链内标记与预览）、历史（本地时间短格式、动作芯片、旧摘要改写、
  同一时刻只展开一行、展开更多 20 → 50 → 200）。
- **§4.6 / §4.9 / §4.10 跨期复用件**：`ReportPanel`（判定 / 三组计数 / 元信息 / 检查行 / E-07 修复表单 / 块正文 /
  原始 JSON 折叠）、`ConfirmDialog`（自绘页脚：取消在左、确认在右，确认钮危险色）、`SectionBox`、`StatePanel`、
  `NativeClipboard`、`LocalTime`、消息条上提到 `PageBase.ShowMsg`。
- **§4.12 既有代码等价重构**：版本尾注与芯片组装提炼为 `ProjectRowProjection`（列表卡与详情页头共用）；
  芯片模板上提到 `App.xaml`；消息条上提；列表页消费待显消息。
- **§4.13**：新增与改动的 AutomationId 见 §6。

## 4. 与设计的出入及理由（全部如实登记）

- **A. `ChipTemplate` 不能「原样」移进 `App.xaml`。** 首期它是带 `x:DataType` 的模板；这类模板放在 `App.xaml` 里
  XAML 编译器报 WMC0612。改为纯 `{Binding}`（使用点的 `DataContext` 就是 `ChipVm`；`ChipVm` 属性只读，不需要通知）。
- **B. `ChipTemplate` 不直接当 `ItemsRepeater.ItemTemplate`（设计做不到，上报）。** 设计 §4.12 的字面是
  「原样移进 `App.xaml`，列表页的引用不变」、§4.3「`DetailChips` 用与列表卡同一个 `ChipTemplate`」。按字面做之后
  隔离实例必现崩溃：卡片芯片数变少（激活 3 枚 → 摘除 2 枚）后点任意卡片进详情，详情页首趟布局抛
  `ItemsRepeater's child not found in its Children collection`（根因 §5.9）。现在：`App.xaml:82` 的 `ChipTemplate`
  是芯片样式的唯一定义，但只当 `ContentPresenter.ContentTemplate` 用；三处芯片行（`ProjectListPage.xaml:184`、`:201`、
  `ProjectDetailPage.xaml:137`）各内联一层一行的包装模板
  `<DataTemplate x:DataType="vm:ChipVm"><ContentPresenter Content="{x:Bind}" ContentTemplate="{StaticResource ChipTemplate}"/></DataTemplate>`。
  芯片的视觉与 UIA 形态不变（UIA 树里仍是 `ItemsRepeater → Text`，中间的 `ContentPresenter` 没有对等项）；
  §4.12 给这条重构定的护栏「列表卡 doctor 芯片断言」照过。设计若坚持字面做法，需要换 WinAppSDK 版本或等框架修回收池。
- **C. `SectionBox` 是 `ContentControl`，没有 `.xaml`。** 设计文件计划写 `SectionBox.xaml(.cs)`、契约写「`Border` +
  内容 `StackPanel`」。实际是 `Views/Controls/SectionBox.cs`（partial，无 XAML），模板是 `App.xaml` 里的类型样式：
  模板部件（标题行可见性、`AutomationId`）要在代码里取，内容要能放任意 XAML，根上要带 AutomationId 与自动化对等项
  （`Border` 是密封类）。`Tools` 用嵌套 `ContentControl` 而不是裸 `ContentPresenter`（原因见 §5.2）。
- **D. 带 Id 的容器换成有自动化对等项的子类。** 设计 §4.13 假定给容器设 `AutomationId` 就能在 UIA 树里查到。
  实测 `Panel` / `Border` / `ContentControl` / `UserControl` 缺省没有对等项，光设 `AutomationId`（乃至
  `AccessibilityView`）一律查不到。于是 `DetailContent` / `DetailHead` / `DetailTools` / `ActivateBizList` /
  `OpsActions` / `ConfirmChoices` 等用 `AutomationGrid` / `AutomationStackPanel` / `AutomationContentControl`
  （`Views/Controls/AutomationContainer.cs`）；`ReportPanel` 的根从 `Border` 换成 `AutomationContentControl`；
  `SectionBox` / `StatePanel` 重写 `OnCreateAutomationPeer`；`ItemsRepeater` 设 `AccessibilityView="Control"`。
- **E. 历史时间列宽 116（设计 §4.8 与 `styles.css:380` 是 96）。** 96 只够中文短格式；英文短格式
  「12/11/26, 8:31 AM」在 96 下被裁成「12/11/26, 8:31 A…」，上下午读不出来（英文界面截图实证）。116 = 英文最宽形态
  （两位月日、下午）也放得下；保持列宽固定是为了各行芯片对齐（`HistorySection.xaml:57`）。
- **F. 历史行 `Expander` 加了可读名**（时间 + 动作 + 摘要，`HistorySection.xaml:47`）。`Expander` 缺省拿正文
  （展开后的 JSON）当名字，读屏与 UIA 里读出来是一串 JSON。设计只写了「历史行不设 Id、按各自文本找」，这里是补可读名，不影响按文本找。
- **G. 设计文件计划之外的四个文件**：`Infrastructure/JsonRead.cs`（弱契约读取的落点）、`Views/FailureText.cs`
  （§3.5 的判别与兜底集中一处）、`Views/Controls/ChipElement.cs`（报告面板 / 流水线 / 激活区里单枚的芯片由代码建，
  与模板同一观感）、`Views/Controls/AutomationContainer.cs`（见 D）。
- **H. `EngineApiException.Local`**（`Infrastructure/EngineApi.cs:23`）：客户端自产的契约错误（非 2xx 且服务端没给
  `error`、载荷缺字段、参数错误）标 `Local = true`。§3.5 规定这类「原始异常写日志、界面给 `Common.RequestFailed`」，
  不该把客户端英文消息当「服务端短句」直显。
- **I. 首期行为的两处修正（不在 §4.12 的等价重构之内）**：列表卡三个交互修复并给卡片加 `AutomationId`
  `ProjectCard_<项目 id>`（§5.1）；`WrapLayout` 排列断行修正（§5.3）。
- **J. `README.md`**：结构段同步（D-WN-21.3），并在「布局约定」「冒烟断言的边界」各补几条本期实证的平台事实。

## 5. 实施期修正的根因（隔离实例抓获，按发现先后）

1. **列表卡「进详情 / 移除 / 悬停显隐」自首期起静默失效（首期遗留）。** 三个处理函数都按 `DataContext` 取
   `ProjectCardVm`，但 `ItemsRepeater` 不给带 `x:DataType` 的模板根设 `DataContext`（x:Bind 经
   `IDataTemplateExtension` 直送数据项，只有纯 `{Binding}` 模板才被设），取到的恒为 null。修法：id / 索引走
   `Tag="{x:Bind …}"`（`ProjectListPage.xaml:161`、`:218`；处理函数 `ProjectListPage.xaml.cs:62-86`）。
   历史行的「同一时刻只展开一行」是同一个根因（按 `Tag` 取行号后才生效）。
2. **进详情页首趟布局即崩：`Value does not fall within the expected range`。** `SectionBox` 模板里工具区原是裸
   `ContentPresenter`，它的 `Content`（`Tools`）为 null 时会退回显示「模板父级 `ContentControl` 的 `Content`」
   （WinUI 的隐式内容回退）——分区正文被挂了两个父级。改为嵌套 `ContentControl`（`App.xaml:149`）。
3. **锚点胶囊上下叠放（应为同一行）。** `WrapLayout` 排列时拿排列宽度当行宽上限；右对齐的 `ItemsRepeater`
   排列宽度是期望宽度经布局取整（155 对 155.33），量得下的一行被拆开。改为沿用测量时的行宽上限
   （`WrapLayout.cs:43`、`:55`）。
4. **报告面板样式取不到。** 代码侧 `Resources[key]` 只查元素自己的资源，不回退到应用级；`ChipOkStyle` 等在
   `App.xaml`。`ReportPanel.Res<T>` 先查元素、再查 `Application.Current.Resources`。
5. **报告面板 AutomationId 前缀重复**（`OpsReportReportTitle`）。`IdPrefix` 改为宿主前缀 `Ops` / `Activate`，
   全部 Id = `IdPrefix + "Report" + 角色`，与 §4.13 一致。
6. **§4.13 的容器 Id 在 UIA 树里查不到**，「消失」类断言因此恒真。见 §4.D。
7. **历史分区取到条目后「加载中…」不收。** 有条目分支漏了把状态面板切回无。
8. **英文界面历史时间被裁。** 见 §4.E。
9. **共享 `ChipTemplate` 的回收池跨 Repeater 崩溃（设计做不到的那一条，§4.B）。**
   - 现象：列表里某张卡的芯片数经刷新变少后（激活 3 枚 → 摘除 2 枚），点**任意**卡片进详情，详情页首趟布局在
     `WrapLayout.MeasureOverride` 枚举 `context.Children` 时抛 `COMException 0x80004005`
     `ItemsRepeater's child not found in its Children collection`。诊断日志定位到失败的是 `DetailChips`
     （2 项，`GetAt(1)` 抛；异常处理里再把两项取出来都成功）；摘除后点 **f1** 的卡同样崩（08:19:15）——与 f2 的数据无关。
     「激活后刷新（2 → 3 枚）再进详情」「稳态刷新再进详情」都不崩。
   - 机制（读 microsoft-ui-xaml 源码 `controls/dev/Repeater/ItemTemplateWrapper.cpp`、`RecyclePool.cpp:68-122`、
     `VirtualLayoutContextAdapter.h`）：`ItemTemplateWrapper` 按 **DataTemplate 实例**取回收池
     （`RecyclePool::GetPoolInstance(template)`）；回收的元素连同「属主」（原 `ItemsRepeater`）入池；别的属主来取且池里
     没有无属主 / 同属主条目时拿最后一条，并把它从旧属主的 `Children` 里摘掉——`IndexOf` 找不到就抛这条消息
     （条目在抛之前已出池，所以一条失效条目恰好崩一次）。
   - 失效条目的成因是**推断**（没有反汇编已安装的 1.8.260921001）：`main` 分支的 `OnItemsSourceChanged` 专门
     「不带属主回收、再清 `Children`」来避免这种崩溃，已安装版本在项数变少时显然留下了带旧属主的条目。
     推断与全部观察一致：当且仅当「共用该模板的某一行项数变少」且「随后另一个属主需要元素」时崩。
   - 修法：见 §4.B。各芯片行的包装模板随所在模板 / 页面实例各建各的，池不跨行共用；同一行自己留下的条目
     仍由同一属主取回，不触发摘除。
   - 验证：修前 2/2 必现（点 f2、点 f1）；修后 5 轮「激活 → 刷新 → 进详情 → 返回 → 摘除 → 刷新 → 进详情」
     （含终版构建上的 2 轮）0 次异常。首期把芯片模板放在页面资源里、所有卡片共用，理论上有同样的潜在触发条件
     （某卡芯片变少后另一卡芯片变多），这次一并消除。

## 6. AutomationId 清单（供冒烟工程师用）

### 6.1 相对首期的新增与改动

- **改动（首期既有元素）**：列表卡片按钮新增 `AutomationId = ProjectCard_<项目 id>`（`ProjectCardVm.AutomationId`），
  原有 `Name`（= 标题）不变；备注可重复，按它定位到确定的卡。
- **新增**：与设计 §4.13 的表一致，逐个实存——
  - `Detail`：`DetailContent` `DetailNormal` `DetailFailed` `SectionsHost` `DetailMsgBar` `DetailScroll`
    `DetailBackLink` `DetailNavPills` `DetailHead` `DetailTitle` `DetailSub` `DetailChips` `DetailErrorText`
    `DetailTools` `DetailNoteBtn` `DetailRebindBtn` `DetailReactivateBtn` `DetailNoteEdit` `DetailNoteBox`
    `DetailNoteSaveBtn` `DetailNoteCancelBtn` `DetailRebindEdit` `DetailRebindBox` `DetailRebindApplyBtn`
    `DetailRebindCancelBtn`；页级状态面板 `DetailState` `DetailStateText` `DetailStateSubText`
  - `Pipeline`：`PipelineSection` `PipelineBar` `PipelineLabel` `PipelineTrack` `PipelineNoIndexText`
    `PipelineCurrent` `PipelineCommand` `PipelineCopyBtn` `PipelineState` `PipelineStateText` `PipelineStateSubText`
  - `Ops`：`OpsSection` `OpsTitle` `OpsUnreadableText` `OpsActions` `OpsDoctorBtn` `OpsCheckBtn` `OpsOffBtn`
    `OpsSyncBtn` `OpsBusy` `OpsErrText`
  - `Activate`：`ActivateSection` `ActivateTitle` `ActivateUnreadableText` `ActivateBizGroup`
    `ActivateBizGroupTitle` `ActivateBizList` `ActivateBizNone` `ActivateStackGroup` `ActivateStackGroupTitle`
    `ActivateStackList` `ActivateFoot` `ActivatePreviewText` `ActivateApplyBtn` `ActivateOffBtn`
    `ActivateState` `ActivateStateText` `ActivateStateSubText`
  - `History`：`HistorySection` `HistoryTitle` `HistoryList` `HistoryDetailText` `HistoryMoreBtn` `HistoryLegend`
    `HistoryState` `HistoryStateText` `HistoryStateSubText`
  - 报告面板两份（`{前缀}` = `OpsReport` / `ActivateReport`）：`{前缀}Panel` `{前缀}Title` `{前缀}CloseBtn`
    `{前缀}Verdict` `{前缀}PassCount` `{前缀}WarnCount` `{前缀}FailCount` `{前缀}StatusChip` `{前缀}MetaList`
    `{前缀}Checks` `{前缀}FixRows` `{前缀}FixBox` `{前缀}FixBtn` `{前缀}Blocks` `{前缀}RawExpander` `{前缀}RawText`
  - `Confirm`：`ConfirmTitle` `ConfirmMessage` `ConfirmCancelBtn` `ConfirmOkBtn` `ConfirmChoices`
- **设计表之外的**：`*StateSubText`（`StatePanel` 的副文本，三个前缀各一）。其余与设计表逐项对过，没有缺项。
- **可读名、不设 Id**（按名字或文本找）：锚点胶囊（名字 = 胶囊文字）、流水线阶段点（名字 =
  `Pipeline.StageTip`）、业务单选与技术栈复选（名字 = 档案名及类型）、检查行 / 键值行（各自文本）、
  历史行（行的名字 = 时间 + 动作 + 摘要；行内时间 / 动作 / 摘要各自是文本）。

### 6.2 什么时候在树里、什么时候不在（写「上屏 / 消失」断言前先看）

- 折叠（`Visibility=Collapsed`）的子树整块不在 UIA 树里，`exists == false` 即「已消失」；**但下面这些 Id 本来就只在
  特定状态下出现**，断言「消失」之前要先把它等出来：
  - `*State` / `*StateText`：只在加载态 / 失败态（历史分区的空态）出现；拿到数据后收起。
  - `{前缀}Report*`：报告面板打开后才有；关闭、或换一次操作重开时消失再出现。
  - `DetailNoteEdit` / `DetailRebindEdit`：面板展开时才有。`DetailReactivateBtn`：仅版本落后时。
  - `DetailErrorText` / `OpsUnreadableText` / `ActivateUnreadableText`：仅不可读行。
  - `PipelineCommand` / `PipelineCopyBtn`：有下一步命令时才有（已交付时没有）。`PipelineCurrent` 仅进行中；
    已交付是一枚文本为「已交付」的芯片。`PipelineNoIndexText` 仅无索引 / INDEX 无法解析。
  - `DetailFailed` 及其下的 `DetailState*`：仅页级失败态；此时 `DetailHead` / `DetailTitle` / `DetailNormal` 不在树里，
    `DetailBackLink` 与 `DetailNavPills` 仍在。
  - `Confirm*`：对话框开着时在；确认 / 取消后消失。
- `DetailMsgBar` 只在消息条打开时才在树里（关着时查不到）；消息正文是它下面的 `Text#Message`。成功类消息
  4 秒自动收起（每次 UIA 查找约 2.5 秒，连查几项就可能错过，点完先查消息再做别的）；错误类手动关。

### 6.3 UIA 实测形态（WinAppSDK 1.8）

- `RadioButton` → SelectionItem（`Select()`）；`CheckBox` → Toggle；`Expander` → 报成 Button、ExpandCollapse 模式
  （`HistoryList` 下按序号取）；顶部页签 → `TabItem`，`SelectionItem.Select()` 即触发 `ItemInvoked`。
- `ConfirmDialog`（`ContentDialog`）里的元素在**另一个顶层窗口**下，不在主窗口的后代里。
- 容器（`AutomationGrid` 等、带 `AccessibilityView` 的 `ItemsRepeater`）报成 `Group`，没有 Name——按 AutomationId 找。
- `ScrollViewer.ChangeView` 的返回值不是失败信号（目标被夹到可滚范围内时滚到位也返回 false）；
  「滚到了没有」按目标元素在视口里的位置断言。
- 历史行的名字现在是「时间 + 动作 + 摘要」（§4.F）；正文 JSON 在 `HistoryDetailText`。

### 6.4 构造测试数据时的两个坑（隔离实例实测）

- **引擎不可用**：按设计 §5.2 的四步做，第 ④ 步（再 PUT 一次 settings）不能少。注意从详情页返回列表时列表会自己
  刷新，引擎不可用后卡片就没了——N-3 的主走法要在「列表上有卡片」时经 HTTP 构造，然后**不点刷新**直接点卡片；
  否则只能走备选走法（先进详情 → 构造 → 保存一次备注触发页内重拉：实测显示错误消息条、页面已有内容不动）。
- **版本落后夹具**：「改了版本号的引擎副本 + PUT settings + activate」里，副本若已被本机服务加载过一次，之后再改
  `engine/cli/package.json` 的版本号**不生效**（实测 activate 结果里的 `version` 仍是 1.0.4；推断是 Node 的模块缓存）。
  要在服务第一次加载这份副本之前改好，或改完重启应用。我这轮验证「重新激活」用的是另一种办法：直接把隔离项目副本的
  `.claude/.profile-mounts.json` 里 `created_with` 改成 `engine-cli 1.0.3`（只在我的临时副本上做过；
  冒烟夹具按 D-WN-19.3 不写项目仓文件，请自行取舍）。

## 7. 隔离实例验证清单

### 7.1 已验证（终版代码或其前一版；探针读数 + 截图）

- 导航与页头：卡片 → 详情；窗口标题 `<备注> — engine 工作台`；「项目」页签保持高亮；返回链接与页签都能回列表；
  锚点胶囊同一行、点击后目标分区滚到视口顶部附近。
- 备注与改绑：备注保存 / 取消（标题、窗口标题、服务端备注同步）；改绑的「路径未改 / 已被占用 / 不存在 / 非引擎目录 /
  取消 / 成功」（成功后副行换成新路径、备注不变）。
- 状态与操作：doctor 报告（判定 / 三组计数 / 检查行 / 告警与失败的底色）；未激活时 check 被拒（就地红字 + 错误消息条
  同文）；E-07 修复表单 → 修复 → PASS 11 / 0 / 0 且临时副本里 `.claude/settings.json` 写入；sync 报告；
  原始 JSON 折叠展开。
- 激活与摘除：摘除确认框（取消在左、确认在右）取消 / 确认后对话框元素全部消失；组合激活（成功消息条、块正文、元信息）；
  摘除（成功消息条 4 秒自动收、选择复位、页头芯片更新）。
- 流水线：无索引 / INDEX 无法解析 / 进行中（当前阶段芯片 + 下一步命令 + 复制钮；复制在锁屏下走降级支，消息
  「下一步命令：/feature（请手动复制）」）/ 已交付（无命令无复制钮）。数据是 `<项目>/workspace/INDEX.md` frontmatter
  的真实形态（服务端 `parsePipeline` 解析）。
- 历史：本地时间、动作芯片配色、图例、展开 / 收起、同一时刻只展开一行。
- 版本落后：卡片尾注与详情副行带「⚠旧，建议重新激活」（告警色）、列表升级横幅出现、`DetailReactivateBtn` 出现；
  点击后成功消息条「已重新激活（当前引擎版本）」、按钮消失、尾注回到当前版本。
- 不可读行（项目目录被删）：列表错误卡（标题 = 路径 + 「不可读」芯片 + 服务端短句）；详情 = 一枚「不可读」芯片 +
  `DetailErrorText`（服务端短句原样）、无版本尾注。
- 项目不存在（卡片还在时经 HTTP 删项目再点卡）：回到列表、错误消息「项目已不存在，已返回列表」、卡片消失。
- 引擎不可用：启动即不可用 → 列表横幅 `EngineDownBar` + 导航条徽标；列表上有卡片时经 HTTP 构造后点卡片 →
  详情页级失败态（`DetailStateText` =「引擎不可用」、副文本 = 服务端短句；无页头；返回链接与锚点胶囊仍在，
  点返回能回列表）；在详情页内触发重拉 → 错误消息条「引擎不可用」、页面已有内容不动；恢复后列表与详情恢复正常。
- 英文界面（设置页切换后进详情）：返回链接 / 按钮 / 分区标题 / 图例 / 页签 / 窗口标题均为英文；历史时间完整显示（§4.E）。
- 浅色主题：详情页头、流水线条、激活区、历史行配色正常；流水线阶段标题与历史摘要是服务端数据、保持服务端语言。

### 7.2 没有验证的（如实）

- 窄窗口下锚点胶囊与芯片行的换行（没有改窗口尺寸的手段；换行逻辑只由 §5.3 那次的错误形态间接见过）。
- 剪贴板成功支「命令已复制」（锁屏下 `Clipboard.SetContent` 恒失败）。
- 语言切换时详情页的无参重建回放（`CaptureState`，如历史分区的条数上限）：语言只能在设置页切换，切换时重建的是
  设置页；现有界面下走不到「在详情页上切语言」。代码按设计写了，未经运行验证。
- 激活被门禁拒绝（报告面板 `REFUSED` + 原因）在界面上的呈现（只在 HTTP 层见过 `status:"refused"` 的响应）。
- 历史「展开更多」（20 → 50 → 200；隔离项目的历史条目不够 20 条，按钮不出现）。
- doctor 判定为 WARN 的报告形态；流水线分区自身的失败态；修复失败各支（`E-FIX` 系）；备注保存失败。
- 确认框的 Esc / 点遮罩关闭、键盘可达性（Tab / Enter / Esc 进详情、开内联编辑）、悬停态与提示、文本选中、读屏实际朗读。
- 上面这些里，前两组属于设计 §6 的真机清单；中间几组适合做成冒烟断言（见 §11）。

## 8. 留给真机验收的项

设计 §6 清单照旧。另加：
- **整卡点击的真实鼠标形态**：卡片是「按钮套按钮」，卡内还有可选中的路径文本与芯片。我这边只经 UIA `Invoke`
  验过（点卡片进详情、点「移除」弹确认框且不会误进详情）；鼠标点在卡内文字 / 芯片 / 可选中路径上时是否同样进详情、
  「移除」钮的点击是否只弹确认框，要用真实点击看（代码按 `OriginalSource` 区分，`Views/ProjectListPage.xaml.cs:62-66`）。
- 英文界面下历史时间列（§4.E）；详情页在明暗切换瞬间的尾注颜色（尾注前景是代码侧赋的画刷，已挂
  `ActualThemeChanged` 重取，未在真机上看过）；长路径 / 长备注下副行省略与悬停提示。

## 9. 后端变更

**无。** `engine/gui/server.js`、`engine/gui/lib/`、`engine/cli` 本轮零改动（`git status` 核对）。

## 10. 给主会话的观察（未改，请判断）

- `App.xaml.cs` 的 `UnhandledException` 处理器只记日志、不设 `e.Handled`，日志文案却写「未处理异常（继续运行）」。
  我排查 §5.9 时是临时把 `Handed` 设为 true 才让实例带着异常继续跑的；终版已还原成首期原样。未处理的异常在终版上
  到底是继续运行还是退出，我没有测。
- `ScrollViewer`、`ItemsRepeater` 这类框架行为上的坑（§4.B、§4.D、README 新增的三条）后续各期会反复遇到，
  建议设计轮把「容器 Id 用 `Automation*` 容器」「`DataTemplate` 实例不跨 Repeater 共用」写成硬约定。

## 11. 冒烟与反向验证（冒烟工程师补，2026-12-11）

交付物：`tools/smoke-ui/Program.cs`（A–H 保留原样，新增 I–N 共 49 行断言；头注同步断言面）。
本节如实记录跑了什么、看到什么。**结论先行：驱动在修复前的产品代码上 81 项断言过 75 败 6，6 个红行全部
由两个产品缺陷造成（§11.5，冒烟后已修复并登记）；修复后官方 smoke-ui.ps1 全量 81/81 全绿（exit 0）；
49 个新行全部做了反向验证（临时改坏 → 驱动恰好败在目标行），两处修复本身也做了未修 ↔ 已修成对验证。**

### 11.1 断言清单与口径

- **49 行 = 设计 §5.3 的 43 行 + 自补 6 行**：I-8b（升级钮文字 = UpgradeAll（落后数））、I-8c（还原后横幅消失）、
  I-4b（锚点胶囊滚动到位）、J-7b / J-7c（「展开更多」的第二、三步）、M-2b（成功消息条约 4 秒自动收起）。
  行号沿用设计编号；「上屏」= 元素在 UIA 树上且文本/属性与期望一致，「消失」= 从树上消失且隔 350ms 复确认，
  「回读」= 驱动自己发 HTTP 核对同一端点。
- 期望值三类来源（设计 §5.1 的落实）：客户端文案 = 运行时读 `Strings/{zh-CN,en-US}/Resources.json` 当前
  界面语言那一枚（语言从顶部页签名认出）；服务端文案与数据 = 驱动 HTTP 回读；缩进 JSON / 本地化时间 =
  驱动按与被测端相同的算法自算（`JsonSerializer.WriteIndented` + `UnsafeRelaxedJsonEscaping`；`yyyy/M/d HH:mm`）。
  驱动里不硬编码文案。
- **执行次序与设计 §5.3 的差异**（行号不变，只挪次序）：J-5 / J-6 紧跟 F2 建成（此时历史只有孵化一条，
  首行断言才成立）；I-8 / I-8b / I-8c 随后（落后夹具 → 列表 → 还原）；K-3 排在 L-3 之后（修复表单要先让
  L-3 拿到带告警的激活报告，修复会写掉 C-08）；M-7 / M-8 排在 L-4 / L-5 之前（重新激活要项目已激活且清单完好）；
  M-6（改绑到新引擎根副本）最后——N 段要删的就是这份新路径。
- 设计 J-7 的字面（「再点后 200 行」）与实现/合同不符：条目只有 20/50/全部三档（`HistorySection.xaml.cs:7`、
  `lib/history.js` 单次上限 200）。夹具凑到 55 条，三步断言 = 20 条 → 50 条 → 全部 + 按钮消失；N ≥ 200 的
  分支未覆盖（§11.7）。
- 设计 L-5 写「判定 = REFUSED」，实现按 Vue 同口径 `r.verdict || (refused ? 'REFUSED' : r.status)`
  （`Views/Controls/ReportPanel.xaml.cs:125-128` ↔ `engine/gui/src/components/ReportPanel.vue:25`）；
  服务端 refused 报告自带 `verdict:"FAIL"`，界面显示 FAIL。驱动改为断言 `VerdictOf`（同一条规则自算），
  不是放宽——b4 批次反向验证了芯片真的跟着回读走（§11.6）。设计字面要不要改，留给设计轮。

### 11.2 夹具（全部落在隔离 HOME 与 `--tmp` 目录，绝不碰用户项目仓）

- F1 = F 段注册的随发引擎根（note=`smoke-proj`；未激活、无 INDEX、不落后）。
- F2 = `POST /api/projects/wizard {name:"smoke-wiz", parentDir:<tmp>/fixtures/smoke-parent, stacks:[node-nestjs-mongo]}`
  孵化，带真实 manifest / mounts / INDEX / CLAUDE.md。
- 落后夹具：发布闭包 `engine-root` 整目录复制为 `<tmp>/fixtures/engine-old-<tag>` 后**先**改
  `engine/cli/package.json` 版本号，再 `PUT settings` 指过去 → activate → 切回。每次换新目录名，绕开
  §6.4 的「服务加载过一次再改不生效」（Node 模块缓存）。
- 历史 55 条：`PUT doc` **累加**写 CLAUDE.md（每次字节数不同 → 每行的可读名唯一）。第一版固定后缀两条
  655B 的行可读名相同，滚到底比对撞车——夹具改为累加后解决。
- INDEX 状态夹具：`SetIndexStatus` 只把 status 词换掉。第一版 `\S+` 把 YAML 行内逗号一起吞掉
  （`status: complete note: …`）→ INDEX 解析成 bad-yaml，J-3 / J-4 全灭；修订为 `[^\s,]+` 后通过。
- 引擎不可用（N-3）：`PUT settings` 指向不存在的路径（第 ④ 步再 PUT 一次还原，§6.4 的坑）；在列表还有
  卡片时构造、**不点刷新**直接点卡。

### 11.3 UIA 实测事实（补充 §6）

- 按进程枚举桌面窗口（`FindAllDesktop`）≈2.4s 一次（慢在等树稳定）；驱动改用 `EnumWindows` +
  `GetWindowThreadProcessId` + `FromHandle` 直取主窗口（≈2ms，集合含 IME 等无关窗口，按标题过滤）。
- **历史行被 ItemsRepeater 按视口实体化**：UIA 树里永远只有滚到附近的十几行，「行数」数不了树。
  J-7 / J-7b / J-7c 改为：`ScrollPattern.SetScrollPercent(NoScroll, 100)` 滚到底后，核对「已实体化的行
  （依次）= 回读前 limit 条里连续的一段、收在第 limit 条、最后一行上屏且可读名逐字相同」。设计
  §7 R-2「不虚拟化」指的是不裁剪数据，UIA 树仍然只看得到实体化行。
- `ContentDialog` 的元素在主窗口子树的 `Window(Popup)` 节点下（不是独立顶层窗口），`FindFirstDescendant`
  按 AutomationId 直接可达。
- tooltip 不经 UIA HelpText 暴露 → M-7 的悬停提示子句不可断言（如实未写，§11.7）。
- 控制台 936 代码页编不出 U+2420/U+23CE：失败信息里的空格 / 换行显示成 `□` / `▼`。

### 11.4 跑了什么、看到什么（命令与结果）

| # | 命令 / 构建物 | 结果 |
|---|---|---|
| 1 | 改驱动前基线：`powershell -ExecutionPolicy Bypass -File engine\gui-winui\tools\smoke-ui.ps1 -WorkDir %LOCALAPPDATA%\Temp\p2-smoke\ui-base` | exit 0；32 行 `[ok]`（A–H 未改） |
| 2 | dev3：原始产品源码的临时发布（`%LOCALAPPDATA%\Temp\p2-smoke\dev\publish`）× 新驱动，端口 47791、隔离 HOME（`run.sh` 封装） | `I–N 段结束：49 行，过 43，败 6`；总 81 断言行 = 75 `[ok]` / 6 `[FAIL]`，败的恰是 §11.5 的缺陷行 |
| 3 | p1x：**P1 标准发布目录的只读副本**（`bin/.../publish` 整目录拷到 `%LOCALAPPDATA%\Temp\p2-smoke\p1\publish`，原目录未运行、未写入，`EngineGuiWinUI.dll` sha256 拷贝前后一致）× 新驱动 | A–H 32 项全过；`[FAIL] [I-1] …卡片点击后详情页没有出现`，I-2…N-4 共 48 行打印「未执行」后短路——旧构建没有详情页，符合「新增项恰好全败」的预期 |
| 4 | c0 对照构建：原始源码 + §11.5 两个一行临时修复（`fixA` 两个 Run 相邻、`fixB` 补一行 OnPropertyChanged）→ publish → 同驱动 | **81 `[ok]` / 0 `[FAIL]`，全绿**（49/49 + 32/32）——证明 6 个红行全部由缺陷 A / B 造成 |
| 5 | **官方全量（门禁指定检查，修复前的代码）**：`powershell -ExecutionPolicy Bypass -File engine\gui-winui\tools\smoke-ui.ps1`（脚本自己发布到独立目录，端口 47797、隔离 HOME） | **exit 1；75 `[ok]` / 6 `[FAIL]`（I-1、I-8b、M-6、M-7、M-8、N-1）**——6 个红行即缺陷 A（5 行）+ 缺陷 B（1 行），据实上报后按门禁要求修复（§11.5） |
| 6 | **官方全量（修复后的代码，终态）**：同一命令重跑（2026-12-11 11:07，工作目录 `E:\Temp\engine-gui-smokeui-20261211-110732`） | **exit 0；81 `[ok]` / 0 `[FAIL]`，末行「smoke-ui 通过：…+ 项目详情（…）」——门禁通过** |

### 11.5 冒烟抓获的两个产品缺陷（已修复并登记）

**缺陷 A（P2，详情页副行两个空格）**——波及 I-1、M-6、M-7、M-8、N-1：

- 现象（dev3 `[FAIL] [I-1]` 原文，□=空格）：`DetailSub 实际=「C:\…\engine-root□□·□engine-cli□1.0.4」
  期望=「C:\…\engine-root□·□engine-cli□1.0.4」`；不可读行（N-1）还多一个尾随空格
  （`…engine-root-2□`）。
- 根因：`Views/ProjectDetailPage.xaml` 副行两个 `<Run>` 元素标签之间的缩进换行进了文本流。
  同一投影在列表卡（`ProjectRowProjection.VersionTail` + 字符串拼接）没有这个空格——两处副行不一致。
- **已修复（2026-12-11 冒烟后，应用代码修复）**：两个 `<Run>` 写成同一行相邻
  （`Views/ProjectDetailPage.xaml:124`：`<Run Text="{x:Bind Vm.Path, Mode=OneWay}" /><Run x:Name="TailRun" Text="{x:Bind Vm.TailRun, Mode=OneWay}" />`），
  元素内加注释说明约束。注意 XBF 生成器挑形式：「换行对齐但零空白」报 `0xc00cee23/0xc00cee2f`，
  `<!-- -->` 连接同样报错；只有同行相邻可编译（修复构建 0 警告 0 错误）。

**缺陷 B（P1 遗留，升级钮文字不随 StaleCount 刷新）**——波及 I-8b：

- 现象（dev3 `[FAIL] [I-8b]`）：升级横幅文字是「…1 个项目…」，按钮却是 `UpgradeBtn 实际=「全部升级（0）」
  期望=「全部升级（1）」`。
- 根因：`ViewModels/ProjectListViewModel.cs` `StaleCount` 是普通属性（非 `[ObservableProperty]`）；
  `UpgradeLabel` 只在 `Upgrading` 变更时被通知（`[NotifyPropertyChangedFor]`）。刷新落账后没人通知按钮重算。
- **已修复（2026-12-11 冒烟后，应用代码修复）**：`RefreshAsync` 里 `StaleCount = stale.Count;` 之后补
  `OnPropertyChanged(nameof(UpgradeLabel));`（含注释，`ViewModels/ProjectListViewModel.cs:281-284`）。

**两处修复的反向验证（未修 ↔ 已修成对，驱动与断言零改动）**：

- 未修：官方 smoke-ui.ps1 于原始代码（§11.4 第 5 行）→ exit 1，75 `[ok]` / 6 `[FAIL]`，败的恰是
  I-1、I-8b、M-6、M-7、M-8、N-1（缺陷 A 五行 + 缺陷 B 一行）。
- 已修：同一驱动、同一官方脚本重跑 → `exit=0`，81 `[ok]` / 0 `[FAIL]`，末行「smoke-ui 通过」（2026-12-11
  11:07，`E:\Temp\engine-gui-smokeui-20261211-110732`；日志在冒烟工程师 Temp 下 `official-smoke-fixed.log`）。
  中间态对照：临时发布 + 同两处修复先行跑过一遍（c0）也是 81/81 全绿——修复内容与全绿之间的因果成立。

### 11.6 反向验证（每条新断言：临时改坏 → 驱动必须恰好败在目标行）

方法：开工前对 `engine/gui-winui` 全部产品源码做 SHA256 快照（65 文件清单）；每个破坏构建 =
`mkbuild.py` 临时套改动 → `dotnet publish` 到 `%LOCALAPPDATA%\Temp\p2-smoke\builds\<tag>` → 跑驱动 →
与**预先写下的期望失败集合**逐行比对（`cmp.py`，期望=实际=无未执行=旧断言不红 才算 MATCH）。
全部跑完 `mkbuild.py` 无参还原 + 哈希核对：**65/65 产品文件、110/110 禁区文件与快照一致**；
`git status` 只剩本轮交付物与开工前已有的他会话改动。（§11.5 的两处修复是反向验证全部结束后、
按门禁要求落的应用代码改动，不在本节「还原」范围内；除这两处外产品源码与快照逐字节一致。）

| 批次 | 临时破坏点（验证后全部还原） | 期望败 = 实际败 | 结论 |
|---|---|---|---|
| c0 | （对照基线：只套 fixA+fixB） | ∅ | 全绿 MATCH |
| b1 | 副行尾注清空；列表塞 1px 隐藏 `ListSummary`；详情页清页签高亮；胶囊倒序；锚点 −64px；改绑面板恒开；返回后藏加号；详情页点页签无效 | I-1,I-2,I-3,I-4,I-4b,I-5,I-6,I-7,M-6,M-7,M-8 | MATCH |
| b2 | 流水线结果改静态缓存；复制不发消息 | J-1,J-2,J-3,J-4 | MATCH（级联：缓存被 F1 详情访问污染，F2 四个流水线行全败——破坏的真实后果） |
| b2b | 当前阶段芯片显示 stage id；命令框恒显 | J-1,J-3,J-4 | MATCH |
| b3 | 历史标题借 `Ops.Title`；JSON 不缩进；More 恒显 200；点击直跳 200；按钮恒显 | J-5,J-6,J-7,J-7b,J-7c,K-10 | MATCH（K-10 = JSON 缩进同一破坏的级联。首跑 b3 另见 L-4 败 + 后续 8 行「未执行」的一次性环境异常：应用诊断日志无异常、同构建复跑 b3b 干净，如实记录） |
| b4 | 判定芯片显示 `status`；计数 pass↔fail 对调；检查行标题加空格；「复制更新」两数对调；`OpsErrText` 去种类前缀 | K-1,K-3,K-4,K-6,K-9,L-5 | MATCH（L-5 = 判定芯片同一破坏的级联） |
| b5 | 关闭报告不清面板；修复钮渲染即启用；修复后不换新报告；FixDone 加空格 | K-2,K-3,K-5 | MATCH |
| b6a | 确认框正文加 `\`；取消↔确认对调；取消路径不 `Hide()` | K-7 | MATCH |
| b6b | off 后不 `RequestRefresh` + 报告不 `SetReport`（联跑） | K-1..K-8,K-3,L-6 | MATCH（不 SetReport 杀掉整个 ops 报告流，K 段断报告的行全败） |
| b6b2 | 仅 off 后不 `RequestRefresh` | K-8,L-6 | MATCH |
| b6c | 确认 `Settle` 不 `Hide()` | K-7,K-8,L-1,L-4,L-5,L-6 | MATCH（级联：对话框不关 → 后续 off 全部按取消处理 → F2 一直激活） |
| b7 | 应用钮恒启用；预演恒 EmptyCombo；「链内」恒隐；激活后不刷新；成功/off 文案互换；拒绝文案错 | L-1,L-2,L-3,L-4,L-5 | MATCH |
| b8 | 备注预填空；保存文案借 RebindSaved；标题恒用路径；取消不收面板；自动收起改 40s | I-1,M-1,M-2,M-2b,M-3 | MATCH（I-1 = 标题恒路径的级联：F1 有备注 smoke-proj） |
| b9 | 重新激活钮恒隐；文字借 Upgrading；消息借 NoteSaved；成功后不刷新 | M-7,M-8 | MATCH |
| b10 | 改绑预填空；失败文案借 NoteFailed；成功文案借 NoteSaved；成功后不刷新 | M-4,M-5,M-6 | MATCH |
| b11 | 不可读仍显示操作钮；GoneToast 文案错；失败态恒 LoadFailed；失败态藏返回链接 | N-1,N-2,N-3,N-4 | MATCH |
| b12 | 尾注落后时仍显示 `engine-cli x`；横幅还原后不消失 | I-8,I-8c,M-7 | MATCH（M-7 = 尾注文本同一破坏的级联；IsStale 判定未动故 I-8b 不败） |
| b12b | 升级钮数字恒 0 | I-8b | MATCH |

49 个新行逐行核对：每行都至少在一个批次里「恰好失败」，无「该败没败」，无批次败出（解释过的级联除外）。

### 11.7 没覆盖 / 未断言的（如实）

- J-7 的 N ≥ 200 形态：夹具只凑到 55 条（<200），「展开更多」只验到 20 → 50 → 全部；limit=200 后按钮
  不再出现的分支未跑。
- M-7 的悬停提示子句：UIA 不暴露 tooltip，未写断言。
- J-2 不断言剪贴板内容（消息 Copied / 降级 ManualCopy 二选一；锁屏下剪贴板恒失败，§1 末）。
- 确认框 Esc 关闭、读屏朗读、真实鼠标点击、芯片/尾注的颜色（UIA 读不到画刷）：归真机清单（§8）。

### 11.8 纪律与现场

- 端口：开发与反向验证用 47791（自己起的），官方全量用脚本自带的 47797；未占 47730 / 47798 / 47799。
- 全部实例隔离 HOME/TEMP；发布与拷贝都在 `%LOCALAPPDATA%\Temp\p2-smoke\` 下（dev、builds/<tag>、p1、ui-base）；
  进程只按自己记录的 PID 关停；标准发布目录只读（sha256 核对未变）；不 commit / 不 push。
- 驱动只用 UIA 模式操作（不动真实鼠标）；验证窗口会弹在用户屏幕上，所有结论都出自自己起的隔离实例。
- 破坏构建的全部临时改动已还原并哈希核对（§11.6 末）；禁区文件（他会话未提交改动、`engine/gui/server.js`、
  `engine/gui/lib/`、`engine/cli`、`engine/gui/src/*`）110/110 与开工快照一致。
