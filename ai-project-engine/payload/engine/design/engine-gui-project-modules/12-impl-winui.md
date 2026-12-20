# engine-gui 功能模块列表与完成状态 — 12 WinUI 客户端实施记录（第一、二步）

> 📎 **文件级参考示例声明（demo）**：本文与引用的设计/测试材料里出现的项目名（`demo-app`、`smoke-pm` 等）、模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12` 等）与夹具 profile 名全部是中性示例，只用来说明规则、界面与验证，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

> 设计：同目录 `00-decisions.md`（v1.5）。本记录覆盖两步：第一步是 D-PM-4 的 WinUI 侧 DTO 扩展、D-PM-5 / D-PM-6 的分区共用行为、D-PM-8（8.0–8.10）的三种形态与设置页/壳层联动、D-PM-12 的两处入口与同步、D-PM-13 的服务端契约在客户端的消费、D-PM-7 文案总表的 25 个 WinUI 串表键；第二步是 D-PM-10 的 WinUI 冒烟断言（PM-01…PM-29，其中 PM-27…PM-29 可选桩项未做桩记不覆盖）、反向验证（RV-1…RV-39 的 WinUI 列）与两级冒烟整包。
> 范围：第一步 = 分区三种形态、设置页与标题行切换、壳层联动、串表与 `KEY_PREFIX`、构建自验（§1–§3）；第二步 = PM 段冒烟断言、反向验证、两级冒烟、README 同步与记录（§4–§7）。
> 基线：git `3151299`。开工时工作区已有并行改动（后端与 Vue 客户端在 `engine/gui/**`、以及 `.gitignore`、`engine/INDEX.md` 等），均不属于本轮；两轮只改 `engine/gui-winui/**` 与本记录，**工作区 `engine/gui/**` 一个字没动**（反向验证的后端埋坏只作用于仓外隔离发布副本），没有 git commit。

| 属性 | 值 |
|------|-----|
| 版本 | v0.3（第一、二步 + 闸门复跑瞬态读空加固） |
| 日期 | 2026-12-20 |
| 改动规模 | `git diff --stat -- engine/gui-winui`：12 个既有文件，+2005 / −32（第一步的 11 个既有文件 +223/−22；第二步 `tools/smoke-ui/Program.cs` +1782/−10，含 PM 段、既有断言随动与 UIA 瞬态读空加固）；另新增 `Views/Sections/ModulesSection.xaml`（477 行）、`Views/Sections/ModulesSection.xaml.cs`（708 行）与本记录 |
| 串表规模 | 442 → 467 键（+25，zh-CN / en-US 各 25 行，位于两个文件 `:444-468`） |
| 构建自验 | `dotnet build engine/gui-winui -c Release`：0 个警告、0 个错误（第一、二步最终代码上均复跑） |
| 串表校验 | `node engine/gui-winui/tools/check-res-keys.mjs`：`双语串表校验通过（v2）：467 键成对 · 14 条规则通过`，exit 0 |
| 元素级冒烟整包（第二步） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47797` | exit 0；265 ok / 0 FAIL；PM 段 `29 行，过 26，败 0，不覆盖 3，用时 59s`（M-8 / I-8 瞬态读空加固后复跑；日志 `E:/Temp/pm-winui-step2/smoke-ui-full5.log`） |
| 发布态冒烟（第二步） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1 -Port 47799` | exit 0（日志 `E:/Temp/pm-winui-step2/smoke-ps1.log`） |

## 0. 结论先行

- **做了什么**：
  1. 新分区 `ModulesSection.xaml(.cs)`：一个分区三种显示形态（进度卡片 / 清单表 / 状态看板），共用取数（`GET .../pipeline` 的 `modules` / `moduleSummary`）、四态、排序（进行中 → 未开始 → 已完成，稳定）、折叠（>10 个只留前 10 个 + 展开全部）、汇总、随总览刷新重取、老服务端整区收起（`pipe.Modules == null` → `Visibility=Collapsed`）、标题行切换条（汇总行 + 三个形态钮，`ItemStatus` on/off）。
  2. 形态 A 清单表：系统 `Expander` 行、`_openIndex` 互斥、重取收起、形态切换与展开全部不改 `_openIndex`；形态 B 进度卡片：`AdaptiveGridLayout`（≥280px、末行靠左）+ 五格进度条（四态样式）+ 不计入句；形态 C 状态看板：三列 × 三行 `AutomationGrid`、列头真实计数、空列句 / 折叠句 / 有可见条目三选一、按看板自身宽度 ≥720 折三列为一列（`Board.RowSpacing` 宽态 0 / 窄态 12）。
  3. 壳层联动：`ShellViewModel` 增 `ModuleLayoutChanged`、`CurrentModuleLayout`（缺省 `cards`）、`ApplyModuleLayoutLocal`、`SetModuleLayoutAsync`；`NoteSettings` 加一句合流；启动 / 首启向导 / 列表刷新 / 详情页 / 设置页加载与保存全部走 `NoteSettings`。
  4. 设置页：新增第三节三张选项卡（`SettingsModuleLayoutHead` / `Hint` / 三钮），选中态读 `Shell.CurrentModuleLayout`，与标题行共用 `Shell.SetModuleLayoutAsync`（先 PUT `{moduleLayout}` 成功再经 `NoteSettings` 应用，失败有消息提示），订阅 `ModuleLayoutChanged` 联动选中态。
  5. DTO：`PipelineResult` 末尾追加可空 `Modules` / `ModuleSummary`；新增 `ModuleState` / `ModuleStage` / `ModuleSummary`；`SettingsInfo` 末尾追加 `string? ModuleLayout = null` 与归一属性 `ModuleLayoutOrCards`。
  6. `App.xaml` 新增 `ChipAttentionBorderStyle` / `ChipAttentionStyle`；25 个串表键逐字照文案总表；`check-res-keys.mjs` 的 `KEY_PREFIX` 加 `Modules`；WinUI `README.md` 结构说明同步。
- **自验实跑**：Release 构建 0 警 0 错；串表校验 467 键 14 条规则全过、exit 0（Vue 侧 25 键在并行实施中已落地，两侧逐键同值）；文案总表 25 行与 WinUI 串表逐字相等；新增的 12 个 `ThemeResource` 键在已安装的 WinAppSDK WinUI 包 `generic.xaml` 中逐一命中。
- **第二步已完成**（§4–§6）：PM 段冒烟断言、反向验证 RV 清单、两级冒烟整包（`smoke.ps1` exit 0；`smoke-ui.ps1` 265 ok / 0 FAIL）；PM-27…PM-29 可选桩项与真机视觉项按设计不覆盖（§7）。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建（任务第 6 条） | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 最终代码上：`已成功生成。 0 个警告 0 个错误`（退出码 0）。含一次全量构建（还原 + 18.65s）与三次增量复跑（5.71s / 5.69s / 收尾 3.31s） |
| 双语串表校验 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：467 键成对 · 14 条规则通过`，exit 0（基线 442 键 + 新增 25 键） |
| 文案表逐字核对（仓内临时脚本，stdin） | 读 `00-decisions.md` 文案总表 25 行，与 `Strings/{zh-CN,en-US}/Resources.json` 同键比 zh/en | `table rows checked: 25 mismatch: 0` |
| 与 Vue 字典同键同值（同上，并行时序复核） | 读 `engine/gui/src/lang/{zh-CN,en}.mjs` 与 WinUI 串表同键比 zh/en | `vue-vs-winui checked: 25 mismatch: 0` |
| 样式 / 画刷键存在性 | 在 `~/.nuget/packages/microsoft.windowsappsdk.winui/1.8.260803003/lib/net6.0-windows10.0.17763.0/Microsoft.WinUI/Themes/generic.xaml` 逐一 grep | 12 个新引用键全部命中：`SystemFillColorAttentionBackgroundBrush`(5)、`AccentTextFillColorPrimaryBrush`(13)、`SystemFillColorSuccessBrush`(6)、`AccentFillColorDefaultBrush`(92)、`ControlStrongStrokeColorDefaultBrush`(25)、`CardBackgroundFillColorSecondaryBrush`(7)、`TextFillColorSecondaryBrush`(231)、`SymbolThemeFontFamily`(102)、`CardBackgroundFillColorDefaultBrush`(7)、`CardStrokeColorDefaultBrush`(28)、`OverlayCornerRadius`(25)、`SubtleFillColorSecondaryBrush`(123) |
| 元数据实查 | `Microsoft.WinUI.xml` grep | `AutomationProperties.SetItemStatus`（`lib/net6.0-windows10.0.17763.0/Microsoft.WinUI.xml:34796`）、`Shape.StrokeDashArray`（`:3975`）、`Expander.Expanding/.Collapsed`（`:17115`/`:17123`）、`ExpanderCollapsedEventArgs` / `ExpanderExpandingEventArgs`（`:17238`/`:17246`）均存在 |
| 第一步时未跑（第二步已补跑） | `smoke.ps1`、`smoke-ui.ps1`、真实进程启动、冒烟断言与反向验证 | 第二步已完成：见 §4–§6（`smoke.ps1` exit 0；`smoke-ui.ps1` 265 ok / 0 FAIL；最终基线 `--pmonly` exit 0；RV-1…RV-39 见 §6） |

备注：`StrokeDashArray` 写在 XAML 样式里（I2-7 的待验项）在本机 .NET 10.0.405 / WinAppSDK 1.8 构建链上**编译通过、0 警告 0 错误**，因此没有启用设计的代码赋值退路；第二步冒烟已验证该 XAML 运行期加载成功（PM-02…PM-26 经过卡片形态），明暗主题下的观感等真机视觉项仍归 §7。

## 2. 改动清单与落地证据

### 2.1 分区登记 `engine/gui-winui/Views/Sections/DetailSectionRegistry.cs`

| 设计要求（D-PM-8 8.0） | 落地位置 |
|------|------|
| 在流水线条之后、领域视图之前插入一行；不进锚点导航；标题键 `Modules.Title`、胶囊键无；Phase `PM` | `:74-76`（注释 `:74-75`，登记行 `:76`：`new("modules", "Modules.Title", PillKey: null, typeof(ModulesSection), InAnchorNav: false, "PM")`） |

### 2.2 `engine/gui-winui/Views/Sections/ModulesSection.xaml`（新增，477 行）

| 设计要求（D-PM-8 8.0 / 8.2–8.4 / 8.7） | 落地位置 |
|------|------|
| 页内样式：`ModuleCardStyle`（BasedOn `CardBorderStyle`，内距 12） | `:15-17` |
| 进度格四态样式：`ModuleCellCompleteStyle` / `ModuleCellProgressStyle` / `ModuleCellPendingStyle` / `ModuleCellNotCountedStyle`（含 `StrokeDashArray="2,2"`，I2-7） | `:19-33` |
| 切换钮选中态 `ModuleViewOnStyle`（BasedOn `QuietButtonStyle`，页内作用域） | `:35-40` |
| 看板列样式 `ModuleColumnStyle`（次级底、无描边、内距 12） | `:42-46` |
| 看板小点三态样式 `ModuleDotCompleteStyle` / `ModuleDotProgressStyle` / `ModuleDotPendingStyle` | `:48-60` |
| 外壳 `<local:SectionBox x:Name="Box" Prefix="Modules">` + `StackPanel Spacing="8"` + `StatePanel x:Name="State"` | `:64-66` |
| 形态 B：`ItemsRepeater x:Name="Cards"`、`AutomationId="ModulesGrid"`、`AccessibilityView="Control"`、`AdaptiveGridLayout MinItemWidth="280" ColumnSpacing="12" RowSpacing="12"` | `:71-78` |
| 卡模板（8.2 逐字）：`AutomationContentControl` + `ModuleCardStyle` + 名称/芯片/域/五格进度条（`Cells[0..4]`）/段完成数/不计入句，芯片 `IsTabStop="False"` | `:80-131` |
| 形态 A：`ItemsRepeater x:Name="List"`、`AutomationId="ModulesList"`、`StackLayout` | `:136-208`（模板 `:145-206`） |
| 行模板（8.0 逐字）：`Expander` `Tag="{x:Bind Index}"` 写在 `IsExpanded` 之前、`Expanding`/`Collapsed`、`AutomationProperties.Name`、头行五格（名称 MaxWidth 260 / 域 / 弹性空格 / 段完成数 / 芯片）、明细 `ModulesDetailText`（`:200`） | `:145-206` |
| 形态 C：`AutomationGrid x:Name="Board"`、`AutomationId="ModulesBoard"`、`ColumnSpacing="12"`、`RowSpacing="0"`、三列 × 三行定义 | `:212-230` |
| 三列面板：`ColInProgress` / `ColPending` / `ColComplete`（初始第 0 行第 0/1/2 列），各含标题（`…Title`）、计数胶囊（`…Count`）、`ItemsRepeater`（`ModulesColInProgress/Pending/Complete`）与两份内容相同的内联 `ModuleTileVm` 模板、空列句（`…Empty`）、折叠句（`…Folded`） | 进行中 `:231-307`；未开始 `:311-385`；已完成 `:389-463`（三份内联模板分别在 `:259`、`:338`、`:416`） |
| 展开全部钮 `ShowAllBtn`（`AutomationId="ModulesShowAllBtn"`，`QuietButtonStyle`，左对齐，缺省 `Collapsed`） | `:468-474` |
| 控件与样式键均取自 WinAppSDK 1.8 实存项（`Expander` / `ItemsRepeater` / `FontIcon` / `Rectangle` / `Grid` / `Automation*` 容器；画刷存在性见 §1） | 全文；键存在性命令见 §1 |

### 2.3 `engine/gui-winui/Views/Sections/ModulesSection.xaml.cs`（新增，708 行）

| 设计要求（D-PM-8 8.1 / 8.3 / 8.4 / 8.5） | 落地位置 |
|------|------|
| 三种投影（只读）：`ModuleCellVm` / `ModuleDotVm` / `ModuleCardVm` / `ModuleRowVm` / `ModuleTileVm`（放分区文件内） | `:15-73` |
| 契约：`SectionId => "modules"`、`AnchorTarget => Box.TitleElement`、`Init`、`SetRow`（`row != null` 即 `_ = LoadAsync()`，不可读行也取）、`CaptureState() => null` | `:77-78`、`:120-133` |
| 字段清单：`_host` / `_projectId` / `_pipe` / `_sorted` / `_showAll` / `_hasContent` / `_loadSeq` / `_alive` / `_openIndex` / `_viewHooked` / `_windowResizeHooked` / `_boardWide` / `_boardApplyQueued` | `:89-104`（字段 `:89-101`，切换钮与汇总行引用 `:103-104`） |
| 构造：`InitializeComponent`、`Box.Title = S("Modules.Title")`、`State.Prefix = "Modules"`、`BuildTools()`、三列标题赋一次、`Board.SizeChanged += …QueueBoardLayout`、`Loaded`/`Unloaded` 成对 | `:106-118` |
| Loaded / Unloaded 成对三件事：`_alive` 置位、订阅/退订 `Shell.ModuleLayoutChanged`、订阅/退订 `Services.Window.SizeChanged` | `:137-166` |
| `LoadAsync`：`seq = ++_loadSeq`、`_openIndex = -1`、无内容时 `State.Load() + ShowOnlyState()`、`!_alive \|\| seq != _loadSeq` 丢弃、成功 `Render`、失败（有内容只发 `Modules.LoadFailed` 消息条；无内容 `FailureText.Panel` + `State.Fail`） | `:171-202` |
| `Render`：`pipe.Modules == null` → `Visibility = Collapsed` 并返回（老服务端）；记录 `_pipe`、稳定排序（`OrderBy(ModuleOrder)`：in_progress 0 / pending 1 / complete 2）；零模块 → `State.Empty(EmptyText(...))` + 只显示状态面板；有内容 → `_hasContent = true` + `ApplyLayout()` | `:204-230`、排序键 `:232-238` |
| 空态文案三分支：`bad-yaml` → `Modules.Unreadable(Pipeline.BadYaml)`；`null` / `no-modules` → `Modules.Empty`；其它 → `Modules.Unreadable(Pipeline.NoIndex)` | `:241-246` |
| 四态统一收起：三种形态容器、汇总行、展开全部钮全部 `Collapsed`；标题与切换条常驻（构造时挂在 `Box.Tools`） | `:249-256`；`State.State = None` 在 `:287` |
| `ApplyLayout`（唯一出口）：读 `Shell.CurrentModuleLayout`，三容器只显对应一个，按当前 `visible`（`_showAll ? _sorted : Take(10)`）建投影赋 `ItemsSource`，汇总（`ModuleSummary` 四数，缺省兜底按 `_sorted` 计）、按钮文案与可见性（`_sorted.Count > visible.Count`）、`State.State = None` | `:260-288` |
| 标题行切换条：`AutomationStackPanel`（`Spacing=10`，Id `ModulesViewSwitch`）+ 汇总 `TextBlock`（`HintTextBlockStyle`、`NoWrap`、Id `ModulesSummary`、缺省 Collapsed）+ 三钮（`QuietButtonStyle` / `ModuleViewOnStyle`，`Padding 8,3,8,3`，`FontSize 12`，`Content` = 形态名，`Tag` = cards/list/board，Id 三枚），赋 `Box.Tools` | `:292-339` |
| `UpdateViewButtons`：读 `Shell.CurrentModuleLayout` 换 `Style`（选中取分区资源 `Resources["ModuleViewOnStyle"]`，其余应用级 `QuietButtonStyle`）并设 `AutomationProperties.SetItemStatus` on/off | `:292`、`:341-350` |
| 壳事件 `OnModuleLayoutChanged`：`UpdateViewButtons()`；`_hasContent` 为真就 `ApplyLayout()`（不重取，`_pipe`/`_showAll`/`_openIndex` 原样复用） | `:352-357` |
| 标题行切换：`OnViewClick` → `SwitchViewAsync`：同值直接返回；`await Shell.SetModuleLayoutAsync(view)`；失败 `_host.ShowMsg(Error, S("Modules.LayoutSaveFailed", FailureText.Short(...)))`（诊断 where 行尾带 `// i18n-ignore`）；成功不弹消息条（界面变化即反馈） | `:359-376` |
| `OnShowAllClick`：`_showAll = true; ApplyLayout()`，不重取、不动 `_openIndex` | `:378-382` |
| 清单表互斥：`OnRowExpanding` 按 `Expander.Tag` 认行、记 `_openIndex`、上一行在树上（`List.TryGetElement(previous)`）且展开就 `IsExpanded = false`，`previous < 0 \|\| previous == index` 短路；`OnRowCollapsed` 行号等于 `_openIndex` 置 -1 | `:387-404`；`IsOpen = i == _openIndex` 在 `:634` |
| 看板装配：三列固定次序（进行中 / 未开始 / 已完成）；列头计数数 `_sorted` 全量；条目取 `visible` 该状态（保留 `visible` 行号传给 `Index`）；说明句三选一（有条目 → 两项都 Collapsed；`total > 0` 且 0 条可见 → `Modules.ColFolded(total)`；`total == 0` → `Modules.ColEmptyInProgress/Pending/Complete`） | `:408-456` |
| 看板窄窗折行：`Board.SizeChanged` + `Services.Window.SizeChanged`；`QueueBoardLayout` 经 `DispatcherQueue.TryEnqueue` 推迟一拍；`ApplyBoardLayout` 按 `Board.ActualWidth <= 0` 返回、`wide = width >= 720` 与 `_boardWide` 相同则不动，否则改三列面板的 `Grid.Column/ColumnSpan/Row`、同步 `Board.RowSpacing = wide ? 0 : 12`、再记 `_boardWide` | `:115`、`:149`、`:459-488` |
| 投影构建：五段槽位（标题取同一次响应顶层 `stages`，固定五项 `CanonicalStageIds`）；`StageStatus` 按 id 找模块段状态；`StageWord` 三态 + `StageNotCounted`；`StatusOf` 芯片三态（进行中走 `ChipAttentionBorderStyle`/`ChipAttentionStyle`）；`NameOf` 未命名回落 `Modules.Unnamed`、提示 null；`SkippedCount` 数 `status == null` 的槽位数；`StageTips` 用 `Pipeline.StageTip` 拼提示并以 `" · "` 连成 `TrackName`；`BuildDetailLine`「段标题 状态词」以 `" · "` 连接；`CellStyle` 四态取分区资源；`BuildCardVms`（含 `Skipped`/`SkippedVis`/`AccessibleName`）、`BuildRowVms`（`IsOpen`、`DetailLine`、`AccessibleName`）、`BuildTileVm`（`Dots`、`TrackName`、`SegCount`、不含域/不计入句的 `AccessibleName`）、`BuildDots`（计入段 `Visible` + 三样式三字形 `\uE930`/`\uEA3B`/`\uEA3A`，不计段 `Collapsed`） | `:493-699`（`StageSlots :493`、`StageStatus :508`、`StageWord :521`、`NameOf :529`、`StatusOf :535`、`JoinParts :546`、`SkippedCount :549`、`StageTips :559`、`BuildDetailLine :567`、`CellStyle :575`、`BuildCardVms :583`、`BuildRowVms :620`、`BuildTileVm :649`、`BuildDots :669`） |

### 2.4 DTO 与设置接口

| 设计要求 | 落地位置 |
|------|------|
| `PipelineResult` 末尾追加两个可空参数 `List<ModuleState>? Modules`、`ModuleSummary? ModuleSummary`（JSON 缺字段 → null；既有 11 参/4 参用法不受影响） | `engine/gui-winui/Infrastructure/EngineApi.Project.cs:46-52` |
| `ModuleState(string? Name, string? Domain, string Status, int Counted, int Done, List<ModuleStage> Stages)` | `EngineApi.Project.cs:59` |
| `ModuleStage(string Id, string? Status)` | `EngineApi.Project.cs:62` |
| `ModuleSummary(int Total, int Complete, int InProgress, int Pending)` | `EngineApi.Project.cs:65` |
| `GetPipelineAsync` 不动，同一个 `Required<PipelineResult>` 读出两个新字段 | `EngineApi.Project.cs:102-106` |
| `SettingsInfo` 位置参数末尾追加 `string? ModuleLayout = null`（既有 11 参构造不用改） | `engine/gui-winui/Infrastructure/EngineApi.cs:30-42` |
| 归一属性 `ModuleLayoutOrCards`（list/board 原样，其余 cards，含老服务端无键） | `EngineApi.cs:49` |
| `PutSettingsAsync(object patch)` 不改签名，`new { moduleLayout = layout }` 序列化为 `{"moduleLayout":"…"}`；注释补齐键名 | `EngineApi.cs:102-107` |

### 2.5 壳层 `engine/gui-winui/ViewModels/ShellViewModel.cs`

| 设计要求（D-PM-12 / D-PM-8 8.5） | 落地位置 |
|------|------|
| `ModuleLayoutChanged` 事件 + `CurrentModuleLayout` 事实源（缺省 `cards`） | `:31-35` |
| `NoteSettings` 在 `CurrentSettings = updated;` 之后加一句 `ApplyModuleLayoutLocal(updated.ModuleLayoutOrCards)` 合流 | `:105-112`（合流句 `:110`） |
| `ApplyModuleLayoutLocal`：`layout is "list" or "board" ? layout : "cards"`；值没变不发事件 | `:114-121` |
| `SetModuleLayoutAsync`：先 `await Services.Api.PutSettingsAsync(new { moduleLayout = layout })` 成功再 `NoteSettings(r)`；异常原样抛给调用方 | `:123-130` |

### 2.6 设置页 `engine/gui-winui/Views/SettingsPage.xaml` 与 `.xaml.cs`

| 设计要求（D-PM-8 8.5 / 8.6） | 落地位置 |
|------|------|
| XAML：第三节三张选项卡插在样式风格之后、语言之前（外层 `Border Style=SectionBorderStyle`；标题 `SettingsModuleLayoutHead`；说明 `SettingsModuleLayoutHint`；`StackPanel x:Name="ModuleLayoutChoices"` + 三钮 `SettingsModuleLayoutCardsBtn/ListBtn/BoardBtn`，`ChoiceCardButtonStyle`，各绑 `OnModuleLayoutCards/List/Board`） | `SettingsPage.xaml:161-192` |
| 语言节与默认位置节顺延为第四 / 第五节；文件头注「四节」改「五节」并补本节 | `SettingsPage.xaml:7-10`、`:194`、`:222`；`SettingsPage.xaml.cs:1` |
| 构造器订阅 / 退订 `Shell.ModuleLayoutChanged`；事件处理 `OnShellModuleLayoutChanged => UpdateModuleLayoutButtons()` | `SettingsPage.xaml.cs:23-24`、`:29` |
| `ApplyStrings()`：本节标题 / 说明与三钮 `Content` 在此赋值（取设置失败也不出空壳，Gate 1 第二轮 I2-10）；末尾调 `UpdateModuleLayoutButtons()` | `SettingsPage.xaml.cs:51-56`、`:68` |
| `LoadAsync()` 成功分支调 `UpdateModuleLayoutButtons()`（保留无害） | `SettingsPage.xaml.cs:85` |
| `UpdateModuleLayoutButtons()`：选中样式 `ChoiceStyle(Shell.CurrentModuleLayout == …)` + 三钮 `SetItemStatus` on/off；不赋 Content | `SettingsPage.xaml.cs:208-217` |
| 三枚 `Click` 处理器 → `SetModuleLayoutAsync("cards"/"list"/"board")` | `SettingsPage.xaml.cs:219-223` |
| `SetModuleLayoutAsync`：同值直接返回；`await Shell.SetModuleLayoutAsync(layout)`；成功 `ShowMsg(Success, S("PageSettings.ModuleLayoutSaved", 形态名), autoClose: true)`；`catch (EngineApiException ex)` → `ShowMsg(Error, S("Modules.LayoutSaveFailed", ex.Message))` | `SettingsPage.xaml.cs:225-243` |

### 2.7 芯片样式 `engine/gui-winui/App.xaml`

| 设计要求（D-PM-8 8.7） | 落地位置 |
|------|------|
| `ChipAttentionBorderStyle`（BasedOn `ChipBorderStyle`，底 `SystemFillColorAttentionBackgroundBrush`） | `App.xaml:45-48` |
| `ChipAttentionStyle`（BasedOn `CaptionTextBlockStyle`，字 `AccentTextFillColorPrimaryBrush`） | `App.xaml:59-61` |

### 2.8 串表与校验脚本

| 项 | 落地位置 |
|------|------|
| 25 键 zh-CN 逐字照文案总表（表行 654-678），追加在文件末尾 | `engine/gui-winui/Strings/zh-CN/Resources.json:444-468` |
| 25 键 en-US 逐字照文案总表，追加在文件末尾 | `engine/gui-winui/Strings/en-US/Resources.json:444-468` |
| `KEY_PREFIX` 加 `Modules` 一词（让裸键字面量与登记行里的 `"Modules.Title"` 被 R7/R8 识别） | `engine/gui-winui/tools/check-res-keys.mjs:305` |
| R5 / R6 对账结果 | 本轮运行 `node engine/gui-winui/tools/check-res-keys.mjs` 时 Vue 侧 25 键已由并行实施者写入 `engine/gui/src/lang/{zh-CN,en}.mjs`，14 条规则一次全过（467 键）；逐键比对 0 处不同 |

### 2.9 `engine/gui-winui/README.md`

| 改动 | 位置 |
|------|------|
| 顶部设计引用补功能模块区设计（D-PM-1~13）与 12 号实施记录 | `:6` |
| `ShellViewModel` 结构行补「功能模块显示形态」 | `:50` |
| 设置页结构行补「五节（含功能模块显示形态）」 | `:73-74` |
| `Sections/` 清单在 `PipelineBarSection` 之后补 `ModulesSection.xaml(.cs)` 一行说明（三种形态、标题行切换 + 设置页同步） | `:86-89` |
| 元素级冒烟说明补第七期 PM 段（PM-01…PM-26、`--pmonly`、PM-27…PM-29 可选不覆盖、窗口定尺寸、265 ok / 0 FAIL 与计数口径） | `:137-143` |

## 3. 逐条对照（第一步实现证据）

- **共用逻辑（D-PM-5 / D-PM-6 / 8.1）**：取数 `:182`；四态 `:171-256`；排序 `:217-220`、`:232-238`；折叠 `:81`、`:271`；汇总 `:277-283`；刷新重取 `:127-130`（每次 `SetRow` 非空即重取）、重取失败保留内容 + 消息条 `:189-192`；老服务端收起 `:206-214`；形态切换不重取 `:352-357`、`:359-376`。
- **三种形态（8.2 / 8.3 / 8.4）**：卡片网格 `ModulesSection.xaml:69-131` + 投影 `ModulesSection.xaml.cs:583-618`；清单表 `ModulesSection.xaml:136-204` + 互斥 `:387-404` + 投影 `:620-647`；状态看板 `ModulesSection.xaml:207-461` + 装配 `:408-456` + 折行 `:459-488` + 投影 `:649-699`。
- **标题行切换与壳层联动（8.5）**：`ModulesSection.xaml.cs:292-376`、`ShellViewModel.cs:31-35`、`:105-130`、`SettingsPage.xaml.cs:23-24`、`:208-243`。
- **AutomationId 清单（8.6）**：`SectionBox.cs:82-83`（`ModulesSection` / `ModulesTitle` 由 `Prefix="Modules"` 拼出，`ModulesSection.xaml:61-62`）；`StatePanel.xaml.cs:84-86`（`ModulesState` 三件，`State.Prefix = "Modules"` 见 `ModulesSection.xaml.cs:110`）；`ModulesViewSwitch` / `ModulesSummary` / 三枚按钮 `ModulesSection.xaml.cs:303`、`:312`、`:316-318`、`:335`；`ModulesShowAllBtn` `ModulesSection.xaml:469-470`；`ModulesGrid` `:72-74`；`ModulesList` `:137-139`、`ModulesDetailText` `:200`；`ModulesBoard` `:213-215`；三列清单 / 列头 / 计数 / 空列句 / 折叠句共 12 个 Id 见 `ModulesSection.xaml:239,245,251,296,302`（进行中）、`:319,325,331,374,380`（未开始）、`:397,403,409,452,458`（已完成）；设置页 5 个 Id 见 `SettingsPage.xaml:167,171,177,182,187`。整区收起时（`Visibility=Collapsed`）整棵不在 UIA 树。
- **`ItemStatus` 写法**：三枚切换钮与设置页三钮均走 `AutomationProperties.SetItemStatus(..., on ? "on" : "off")`（`ModulesSection.xaml.cs:348`、`SettingsPage.xaml.cs:214-216`）；第二步已由 PM-02 / PM-11 / PM-12 / PM-16 / PM-19 / PM-21 经 UIA 读回验证（on/off 与设计一致；退路 ToggleButton 未启用）。
- **悬停与无障碍（8.10）**：名称 `ToolTipService.ToolTip="{x:Bind NameTip}"`（未命名 null，空串不弹空提示）；进度格每格 `Cell.Tip` = `Pipeline.StageTip(段标题, 状态词或不计入短语)`（`ModulesSection.xaml.cs:559-565`、`:599`）；卡片进度条 `AutomationGrid` 与小点行 `AutomationStackPanel` 的 `AutomationProperties.Name = TrackName`（`ModulesSection.xaml:112`、`:272`、`:429` 等）；卡/行/条目 `AccessibleName` 依次由可见片段空格连接（`JoinParts` `:544`、`BuildCardVms :614`、`BuildRowVms :643`、`BuildTileVm :665`，条目不含域、不含不计入句）；芯片宿主 `IsTabStop="False"`（`ModulesSection.xaml:99-104`、`:191-196` 等）。
- **布局约定（8.9）**：分区内无 ScrollViewer（整页唯一滚动容器）；条目全是数据对象 + DataTemplate（重赋 ItemsSource 安全）；三列各一份内联模板（不共用 DataTemplate 实例）；芯片仅作 `ContentTemplate`；容器进 UIA 用 `AutomationGrid` / `AutomationStackPanel` / `AutomationContentControl` / `ItemsRepeater AccessibilityView=Control`；画刷全部写在 Style 的 `ThemeResource` 里；行内注释遵守单独成行；R9 检查通过（无注释外中文字面量，诊断短句行尾带 `// i18n-ignore`）。
- **第二步已确认的**：XAML 运行期加载（`StrokeDashArray` 样式、三列看板、模板绑定）、ItemStatus UIA 读回、宽态三列 / 窄态一列的实际几何、三个形态交互与四态；仍未确认的真机视觉项见 §7。


## 4. 第二步完成情况（D-PM-10 · 冒烟断言与反向验证）

- **WinUI 冒烟断言**：`tools/smoke-ui/Program.cs` 加第七期 PM 段（`PMRows` / `RunPMSegments` / 14 个子段 / `--pmonly` / 文件头注），PM-01…PM-26 必跑逐行按 D-PM-10；PM-27…PM-29 可选桩项按设计记「不覆盖」（Info 行，不计 ok/fail）。详见 §5。
- **两级冒烟自验**：
  - `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1 -Port 47799` → exit 0（隔离发布 214.9 MB、全新用户路径、强杀回收、日志负面断言全过；日志 `E:/Temp/pm-winui-step2/smoke-ps1.log`）。
  - `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47797` → exit 0，**265 ok / 0 FAIL**（本次基线 239 ok + PM-01…PM-26 的 26 行；PM-27…PM-29 三行不覆盖不计；M-8 / I-8 瞬态读空加固后复跑；日志 `E:/Temp/pm-winui-step2/smoke-ui-full5.log`）。PM 段小结：`29 行，过 26，败 0，不覆盖 3，用时 59s`。
  - 最终代码基线 `--pmonly` 复跑：`29 行，过 26，败 0，不覆盖 3`，exit 0（日志 `E:/Temp/pm-winui-step2/final-baseline-pm2.log`）。
- **反向验证**：D-PM-10 的 RV-1…RV-39 按 WinUI 列逐条做（后端规则类埋坏只改隔离发布副本的 `engine-root/engine/gui/lib/*.js`，WinUI 源码只在 publish 期间临时改、发布完立即恢复并校验 sha256）；30 条可埋坏项全部跑完，9 条按设计不适用/可选桩项不覆盖。结果见 §6。
- **附带改的既有测试驱动兼容点**（非产品代码）：§5.3 的 J-5/J-6/J-7 高度随动、P5-C7 选栈随动、PM 全量跑窗口句柄刷新。
- **未碰**：`engine/gui/**` 工作区文件（Vue 实施者与后端的并行改动原样保留）、`engine/cli`、`profiles`、`.claude`、`engine/INDEX.md`；没有 git commit。

## 5. 第二步：WinUI 冒烟断言（`engine/gui-winui/tools/smoke-ui/Program.cs`）

### 5.1 落地清单（文件:行，最终代码）

| 要求（D-PM-10 / 任务第 1 条） | 落地位置 |
|------|------|
| 文件头注 PM 段说明（第七期 PM-01…PM-29 / `--pmonly` / 期望值来源） | `Program.cs:172-180` |
| `--pmonly` 开关字段 / Main 预写 settings.json（onboarded=true + defaultParentDir=<home>\pm-projects，不写 moduleLayout） / ParseArgs / RunAssertions 分发 / 全量跑尾调用 | `:231`、`:274-281`、`:1280`、`:433-437`、`:845` |
| `PMRows` 行表（PM-01…PM-29） | `:9199-9205` |
| `RunPMSegments` 段结构（段首 `_aborted` 检查、窗口定尺寸、各子段 `Guard`、段尾小结；从当前 `_window` 取 `_mainHwnd`） | `:9953-9993` |
| 夹具 F-PM6 / F-PM6D / F-PM8 / F-PM12 / F-PM12b / 坏索引三份（逐字照 D-PM-10 夹具节） | `:9247-9437`（`PmFpm6 :9247`、`PmFpm6D :9320`、`PmFpm8 :9392`、`PmFpm12 :9411`、`PmBadEmpty/PmBadYaml/PmNoIndex :9435-9437`） |
| 驱动自算（D-PM-2：从夹具 YAML 自算模块 stages/status/counted/done，不信任服务端 status/counted/done 字段；阶段标题取同一次响应顶层 stages） | 解析 `:9467-9509`、归一/三路 `:9511-9535`、`PmComputeModule :9537-9563`、`PmModelFromFixture :9573-9582` |
| 期望文案与可达名（状态词 / 段完成数 / 不计入句 / 卡片、行、条目、进度条、明细句、汇总） | `:9593-9632`（`PmWord :9593`、`PmCardName :9616`、`PmRowName :9621`、`PmTileName :9625`、`PmTrackName :9629`、`PmDetailLine :9632`） |
| `ItemStatus(el)` / `ExpandState(el)` 驱动小函数 | `:9639-9649` |
| F-PM 夹具读写与回列表重进（`PmPutIndex` / `PmApiPipe` / `PmGoList` / `PmReenter` / `PmAbort` / `PmNotCovered`） | `:9440-9442`、`:9702-9751` |
| `TallWindowForPM`（段首定窗口 1440×1700 逻辑 × 系统缩放，Info 行记申请值与实际值） / `NarrowWindowForBoard`（PM-20 逐档收窄 1100/1000/900/800 直到看板宽 <720 逻辑像素） | `:9761-9777`、`:9779-9811` |
| 卡片网格几何断言（PM-06 / PM-08：卡宽 ≥280 逻辑像素、等宽、同行等高、左递增间距相等、首卡 Left=标题 Left、末行贴左） | `:9813-9870` |
| 设置页消息条捕获（SettingsPage.MsgBar 无 AutomationId：读 InfoBar 打开的 `Message` Text） | `:9872-9896` |
| PM-26 泄漏扫描（`PmLeakHits` / `PmPureCopyIds`，纯文案元素逐元素 `LeakWhy`） | `:9898-9932` |
| 引擎不可用四步夹具（同 N-3 / S21：复制 engine-root → PUT → 删副本 → 再 PUT theme） | `:9934-9951` |
| PM-01…PM-26 各子段（逐行按 D-PM-10） | `SegPm01 :9995`、`SegPm02And03 :10061`、`SegPm04To06 :10110`、`SegPm07 :10168`、`SegPm08And09 :10212`、`SegPm10 :10258`、`SegPm11And12 :10287`、`SegPm13To15 :10344`、`SegPm16 :10428`、`SegPm17To19 :10491`、`SegPm20 :10617`、`SegPm21To23 :10646`、`SegPm24And25 :10690`、`SegPm26 :10773` |
| PM-27…PM-29 可选桩项：按 D-PM-10 条款记「不覆盖」 | `SegPmOptional :10878-10884` |
| `LeakDataIds` 加五个数据容器（`ModulesGrid` / `ModulesList` / 三列清单）+ 流水线条注释改「阶段名随服务端语言」 | `:9040-9043` |
| 既有断言的随动（见 §5.3）：历史滚动三处 + `FirstStack` 选栈 | `:2217-2219`、`:2354-2359`、`:2491-2509`、`:5899-5915` |
| UIA 瞬态读空加固（闸门第 1 轮 M-8 / 全量复跑 I-8，见 §5.3 第 7 条）：`FindId` / `FindTyped` 未命中隔 60ms 再探一次；M-8 与 I-8 两行断言包 `WaitFor` 轮询 | `FindId :1684-1699`、`FindTyped :1701-1715`、`I-8 :2266-2268`、`M-8 :2981` |

### 5.2 实跑与计数（命令逐字）

| 检查 | 命令 / 日志 | 结果 |
|------|------|------|
| PM 段（隔离发布实例） | 先期迭代 run6/run7（`--pmonly`）：两次 `[info] PM 段结束：29 行，过 26，败 0，不覆盖 3，用时 46s`，exit 0 | 26 必跑行全过；3 可选行各一行 `[info] 不覆盖` |
| 元素级冒烟（整包） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47797`（`smoke-ui-full5.log`） | exit 0；`[ok]` 265 / `[FAIL]` 0（M-8 / I-8 瞬态加固后复跑）；PM 段 `29 行，过 26，败 0，不覆盖 3，用时 59s` |
| 发布态冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1 -Port 47799`（`smoke-ps1.log`） | exit 0；「冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立」 |
| 最终基线 `--pmonly` | 最终代码、隔离发布 `E:/Temp/pm-winui-step2/finalpub`、`--pmonly`（`final-baseline-pm2.log`） | exit 0；`29 行，过 26，败 0，不覆盖 3，用时 52s` |
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 0 个警告 0 个错误 |
| 串表校验 | `node engine/gui-winui/tools/check-res-keys.mjs` | 467 键成对 · 14 条规则通过，exit 0 |

计数说明：本次整包 **265 ok** = 基线 239 ok + PM-01…PM-26 的 26 行；P6 终态 237 ok 是 README 2026-12-12 Gate2 记载的旧口径（之后既有断言/驱动有小幅追加）；PM-27…PM-29 三行是 `[info] 不覆盖`，不计 ok/fail。

### 5.3 设计出入 / 既有断言的随动修复（如实登记）

1. **PM-03 的 `DomainsSection` Id**：D-PM-10 PM-03 写「小于 `DomainsSection`」，但 `DomainsSection.xaml:146` 的 `SectionBox Prefix="Dom"` 实际生成 `DomSection`；冒烟改查 `DomSection`（保留 `DomainsSection` fallback），断言语义不变。
2. **PM-17 / PM-20 的「三列清单都在树上」与 D-PM-8 8.4 冲突**：8.4 规定 `items.Count == 0`（折叠截空与真空列）时列清单 `Collapsed`；`ModulesSection.xaml` 三列 `ItemsRepeater` 的 `Visibility=Collapsed` 时整棵不在 UIA 树。实现按 8.4；冒烟对列几何改用恒在树上的列头标题元素（`ModulesColInProgressTitle` / `…PendingTitle` / `…CompleteTitle`）作列位置代理，并断言已完成列 0 条可见（清单 Collapsed）与折叠句 `ColFolded(2)`。
3. **PM-27…PM-29（可选桩项）**：未做驱动侧桩代理，按 D-PM-10 各记一行 `[info] [PM-27/28/29] 不覆盖`（不计 ok/fail）；连带 RV-10 / RV-24 / RV-31 按设计不适用（§6）。
4. **历史区 J-5 / J-6 / J-7 的高度随动**（D-PM-10「全量回归」已预告）：新分区插入后页面变长，历史 `ItemsRepeater`（StackLayout 虚拟化）在滚动位置 0 实体化 0 行。`AssertHistoryFirst` / `J-7` 先经 `TryScrollIntoView(HistoryTitle)` 把历史标题带进视口再等行实体化；`ScrollListTailIntoView` 改为先到历史标题、再把恒在树上的 `HistoryLegend` 滚到视口底缘使尾部行实体化——断言内容与行数口径未变。
5. **P5-C7 的选栈夹具随动**：随发 9 栈（69ce81f，2026-12-19）后按名排序的首个栈变成 `android-java`（`rules/android-rules.md`，没有 `backend-rules.md` / `skills/stack-specs` 链接样例），P5-C7…C15 的既有夹具假设第一个栈有标准布局。`FirstStack()` 改为优先取详情 files 同时含 `/rules/backend-rules.md`、`/skills/stack-specs/SKILL.md`、`/skills/stack-specs/backend-01-architecture.md` 的第一个栈（本机命中 `go-vue3`），无匹配回退首个栈；P5-B6 仍用原始清单首栈，全部 P5 行保持原口径通过。
6. **PM 全量跑窗口句柄**：P6 段多次重启壳并更新字段 `_window`；PM 段开始改从 `_window`（若空才用传入参数）并每次重取 `_mainHwnd`，避免旧 HWND 使 `TallWindowForPM` 读回 0×0、页签查找旧窗口失配。`--pmonly` 与全量跑由此一致。
7. **闸门复跑暴露的 UIA 瞬态读空（M-8 / I-8，非产品代码缺陷）**：闸门第 1 轮整包在 `M-8` 首查 `DetailReactivateBtn` 单次读到 null，紧接着同一脚本的 `ClickId("DetailReactivateBtn")` 却查到并点中、余下 M-8 断言全过（整包重跑 M-8 即绿）；复跑时 `I-8` 的 `FindTyped(Text, cardSub)` 单次读空而同一时刻横幅文本命中。两次都发生在详情页异步取数 / 列表刷新的重排窗口内，属 UIA 树单拍不可读。修复只在冒烟驱动：`FindId` / `FindTyped` 未命中隔 60ms 再探一次（`Program.cs:1684-1715`）；`M-8` 的「重新激活钮在树上」与 `I-8` 的副行尾注 / 横幅两行改用 `WaitFor` 轮询（`:2981`、`:2266-2268`）。断言文字、目标元素与「确实不在树上」的负面判定口径均未变。加固后整包复跑 265 ok / 0 FAIL（`smoke-ui-full5.log`），最终代码 `--pmonly` 复跑 26 过 / 0 败（`final-baseline-pm2.log`）。

## 6. 反向验证（D-PM-10 RV 清单，逐条埋坏 → 红在目标行 → 改回 → 复绿）

方法：每条 RV 在隔离环境里「埋坏 → 用 `--pmonly` 跑同一份驱动 → 看红行 → 改回 → 基线复绿」。WinUI 侧源码改动只在 `publish` 期间临时生效，发布完立即恢复工作区字节并校验 sha256；后端规则类埋坏只改隔离发布副本的 `engine-root/engine/gui/lib/*.js`（不碰工作区 `engine/gui/**`）。每条的完整驱动输出保存在 `E:/Temp/pm-winui-step2/rv_evidence/RV-N.log`（发布日志 `RV-N.publish.log`、结果 `RV-N.json`）。RV-1 由单进程实跑，其余 29 条由最多 3 个 worker 并行实跑（端口 47793–47799 内互斥分配、Mutex 独立、家目录/tmp 独立；WinUI 源码埋坏与 publish 由文件锁串行）。

| # | 埋坏 | 设计目标行（WinUI） | 实跑变红行（PM 行） | 目标行核验 | 证据 |
|---|------|------------------|------------------|-----------|------|
| RV-1 | WinUI 排序改回 INDEX 声明次序（ModuleOrder 全 0，稳定排序保持声明序） | PM-04、PM-08、PM-13、PM-17 | PM-04、PM-05、PM-07、PM-08、PM-09、PM-10、PM-13、PM-14、PM-15、PM-16、PM-17、PM-19、PM-26 | 全红 | `rv_evidence/RV-1.log` |
| RV-2 | 后端模块规则改成「任一段完成即已完成」（threeWay some complete） | PM-04 | PM-04、PM-05、PM-07、PM-08、PM-09、PM-10、PM-13、PM-14、PM-15、PM-16、PM-17、PM-19、PM-24、PM-25、PM-26 | 全红 | `rv_evidence/RV-2.log` |
| RV-3 | 后端 n/a 当 pending 计入 | PM-04、PM-05、PM-07 | PM-04、PM-05、PM-07、PM-08、PM-09、PM-10、PM-13、PM-14、PM-16、PM-17、PM-18、PM-19、PM-24、PM-25、PM-26 | 全红 | `rv_evidence/RV-3.log` |
| RV-4 | 后端未声明 key 当 pending 计入 | PM-04、PM-05、PM-07 | PM-04、PM-05、PM-07、PM-08、PM-09、PM-10、PM-13、PM-14、PM-16、PM-17、PM-18、PM-19、PM-24、PM-25、PM-26 | 全红 | `rv_evidence/RV-4.log` |
| RV-5 | WinUI 删掉「读不到」分支（EmptyText 全回空态文案） | PM-22、PM-23 | PM-22、PM-23 | 全红 | `rv_evidence/RV-5.log` |
| RV-6 | WinUI SetRow 只在首次取数（不再随总览刷新重取） | PM-10 | PM-10 | 全红 | `rv_evidence/RV-6.log` |
| RV-7 | WinUI 折叠阈值 10 → 11 | PM-08、PM-15、PM-19 | PM-08、PM-09、PM-10、PM-12、PM-13、PM-15、PM-17、PM-19、PM-26 | 全红 | `rv_evidence/RV-7.log` |
| RV-8 | WinUI 点「展开全部」不生效（不清 _showAll = true） | PM-09、PM-15、PM-19 | PM-09、PM-15、PM-19 | 全红 | `rv_evidence/RV-8.log` |
| RV-9 | WinUI en 串表 Modules.Title 回写成中文（一键回旧值） | PM-26 | PM-26 | 全红 | `rv_evidence/RV-9.log` |
| RV-10 | —（未埋坏） | — | — | 不适用 | 目标行 PM-28 为可选桩项，本轮未做桩代理（按 D-PM-10 不覆盖） |
| RV-11 | WinUI 卡片网格 MinItemWidth 280 → 200 | PM-06 | PM-06、PM-08 | 全红 | `rv_evidence/RV-11.log` |
| RV-12 | WinUI 卡片网格换成 UniformGridLayout（居中，末行不靠左） | PM-06、PM-08 | PM-06、PM-08 | 全红 | `rv_evidence/RV-12.log` |
| RV-13 | WinUI 进度条 / 小点行可达名称去掉（TrackName 清空） | PM-05、PM-17 | PM-05、PM-17、PM-26 | 全红 | `rv_evidence/RV-13.log` |
| RV-14 | WinUI 零计入模块从清单剔除（Render 过滤 Counted > 0） | PM-07 | PM-07、PM-14 | 全红 | `rv_evidence/RV-14.log` |
| RV-15 | WinUI 登记行改成 InAnchorNav: true | PM-03 | PM-03 | 全红 | `rv_evidence/RV-15.log` |
| RV-16 | —（未埋坏） | — | — | 不适用 | 设计表 WinUI 列「—（WinUI 不可达）」，只验 Vue |
| RV-17 | —（未埋坏） | — | — | 不适用 | 设计表 WinUI 列「—」，只验后端 |
| RV-18 | 后端缺省改成 list（engine.js readSettings 两处回退 cards → list） | PM-01、PM-02、PM-11 | PM-01、PM-02、PM-04、PM-05、PM-06、PM-07、PM-08、PM-09、PM-10、PM-11、PM-12 | 全红 | `rv_evidence/RV-18.log` |
| RV-19 | —（未埋坏） | — | — | 不适用 | 设计表 WinUI 列「—」，客户端不发非法值，只验后端 |
| RV-20 | —（未埋坏） | — | — | 不适用 | 设计表 WinUI 列「—」，只验后端 |
| RV-21 | WinUI 标题行切换只改本地、不落库（ApplyModuleLayoutLocal） | PM-16 | PM-16 | 全红 | `rv_evidence/RV-21.log` |
| RV-22 | WinUI 设置页不订阅壳事件（删构造器里 ModuleLayoutChanged +=） | PM-16 | PM-12、PM-14、PM-16 | 全红 | `rv_evidence/RV-22.log` |
| RV-23 | WinUI 分区不订阅壳事件（删 OnSectionLoaded 里 ModuleLayoutChanged +=） | PM-16 | PM-16、PM-26 | 全红 | `rv_evidence/RV-23.log` |
| RV-24 | —（未埋坏） | — | — | 不适用 | 目标行 PM-29 为可选桩项，本轮未做桩代理（按 D-PM-10 不覆盖） |
| RV-25 | WinUI 清单表互斥去掉（展开另一行不收起上一行） | PM-14 | PM-14、PM-15 | 全红 | `rv_evidence/RV-25.log` |
| RV-26 | WinUI 看板列序改成 进行中 / 已完成 / 未开始（XAML 交换 Pending/Complete 的 Grid.Column） | PM-17 | PM-17 | 全红 | `rv_evidence/RV-26.log` |
| RV-27 | WinUI 空列隐藏（可见条目为 0 的列整列 Collapsed） | PM-18、PM-19 | PM-17、PM-18、PM-19、PM-20、PM-26 | 全红 | `rv_evidence/RV-27.log` |
| RV-28 | WinUI 窄窗不折行（ApplyBoardLayout 空操作） | PM-20 | PM-20 | 全红 | `rv_evidence/RV-28.log` |
| RV-29 | 后端 W-1 回退（阶段标题 t() 挪回模块加载期，en 界面仍固定中文） | PM-26 | PM-26 | 全红 | `rv_evidence/RV-29.log` |
| RV-30 | WinUI 看板列头只数可见条目 | PM-19 | PM-17、PM-19、PM-26 | 全红 | `rv_evidence/RV-30.log` |
| RV-31 | —（未埋坏） | — | — | 不适用 | 目标行 PM-27 为可选桩项，本轮未做桩代理（按 D-PM-10 不覆盖） |
| RV-32 | —（未埋坏） | — | — | 不适用 | 设计表 WinUI 列「—（分区级出错态真实服务上无确定构造，按代码走查）」 |
| RV-33 | WinUI 说明句条件写回「可见条目为 0 就出空列句」（折叠截空的列也出空列句） | PM-17、PM-19 | PM-17、PM-19、PM-26 | 全红 | `rv_evidence/RV-33.log` |
| RV-34 | WinUI 折叠句 N 不取该状态真实个数（改为可见条目数 items.Count） | PM-17、PM-19 | PM-17、PM-19、PM-26 | 全红 | `rv_evidence/RV-34.log` |
| RV-35 | WinUI 真实个数为 0 的列出折叠句、不出空列句 | PM-18 | PM-18 | 全红 | `rv_evidence/RV-35.log` |
| RV-36 | WinUI 形态切换 / 展开全部把展开着的行合上（ApplyLayout 清 _openIndex） | PM-15、PM-16 | PM-15、PM-16 | 全红 | `rv_evidence/RV-36.log` |
| RV-37 | WinUI 页面取到设置时不合流形态（删 NoteSettings 里 ApplyModuleLayoutLocal） | PM-16 | PM-12、PM-13、PM-14、PM-15、PM-16、PM-17、PM-18、PM-19、PM-20、PM-21、PM-22、PM-23、PM-24、PM-25、PM-26、PM-27、PM-28、PM-29 | 全红 | `rv_evidence/RV-37.log` |
| RV-38 | —（未埋坏） | — | — | 不适用 | 设计表 WinUI 列「—（WinUI 不适用）」，只验 Vue |
| RV-39 | WinUI 选中态样式改从应用级取（Application.Current.Resources["ModuleViewOnStyle"]） | PM-02 | PM-02、PM-03、PM-04、PM-05、PM-06、PM-07、PM-08、PM-09、PM-10、PM-12、PM-13、PM-14、PM-15、PM-16、PM-17、PM-18、PM-19、PM-20、PM-21、PM-22、PM-23、PM-24、PM-25、PM-26、PM-27、PM-28、PM-29 | 全红 | `rv_evidence/RV-39.log` |

- 「实跑变红行」按设计「目标行必须红」记录；同一埋坏常连带同源断言一起红（如排序、折叠、看板列），均如实列出，未隐藏。
- 「改回」：每条 WinUI 埋坏在 publish 返回后立即恢复原字节并校验 sha256；后端埋坏在驱动收尾 `finally` 恢复为基线副本字节。最终基线 `--pmonly` 与整包 `smoke-ui.ps1` 均复绿（§4 / §5.2）；UIA 瞬态加固后整包与 `--pmonly` 再次复跑全绿。

## 7. 第二步遗留与未验证项

- 可选桩项 PM-27（加载态）/ PM-28（老服务端）/ PM-29（切换失败）未做桩代理，按 D-PM-10 记不覆盖；对应 RV-10 / RV-24 / RV-31 不适用（§6）。
- 真机视觉项（悬停 tooltip 不经 UIA 暴露、明暗两套主题下的芯片/四格/虚线/看板次级底观感、讲述人播报与 Tab 序、极窄窗截断）仍按 D-PM-10 登记的不覆盖项归真机清单。
- 没有 git commit；`engine/gui/**` 工作区未改动（并行 Vue/后端的改动与已提交的 `profiles/android-java` 等仍按原状保留）。
