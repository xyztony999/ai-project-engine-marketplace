# engine-gui 项目开源标记与开源架子 — WinUI 客户端实施记录（第一、二步）

> 📎 **全文级参考示例（demo）声明**：本记录里的项目名、夹具名、路径、版权人与示例值一律是中性示例或占位符，不对应任何真实项目配置；不记录本机 git 用户名的真实值。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-project-opensource（WinUI 客户端实施段） |
| 依据 | 同目录 `00-decisions.md` v1.2（D-OS-17~25、D-OS-22~25、D-OS-5~9、D-OS-28、D-OS-29） |
| 日期 | 2026-12-20 |
| 阶段 | 第一步 + 第二步：标记、开关、向导、串表、冒烟断言与反向验证 |
| 改动文件 | `engine/gui-winui/Infrastructure/EngineApi.cs`、`EngineApi.Project.cs`、`EngineApi.Stacks.cs`、`EngineApi.Docs.cs`（注释）；`engine/gui-winui/ViewModels/ProjectListViewModel.cs`、`ProjectDetailViewModel.cs`、`IncubateWizardViewModel.cs`；`engine/gui-winui/Views/ProjectDetailPage.xaml(.cs)`、`AddProjectPage.xaml(.cs)`、`Controls/IncubateWizard.xaml(.cs)`；`engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json`；`engine/gui-winui/tools/smoke-ui/Program.cs`；`engine/gui-winui/README.md`；本记录 |

## 1. 第一步落地证据（文件:行）

### 1.1 DTO 与接口（D-OS-5~9、D-OS-22）

- `Infrastructure/EngineApi.cs:52-54` `ProjectEntry` 末尾加 `bool? OpenSource = null`。
- `Infrastructure/EngineApi.cs:56-71` `ProjectOverviewRow` 位置参数末尾加 `OpenSourceInfo? OpenSource = null`（老服务端缺键为 null，消费端按可空防御）。
- `Infrastructure/EngineApi.cs:127-133` 新重载 `AddProjectAsync(string root, string note, bool? openSource, CancellationToken ct = default)`，请求体 `{ root, note, openSource }`；原 `AddProjectAsync(root, note = "", ct)`（:117-125）未动。
- `Infrastructure/EngineApi.Project.cs:67-69` 新增 `OpenSourceInfo(bool IsOpen, string? Source, string? Detail)`。
- `Infrastructure/EngineApi.Project.cs:91-94` 新增 `PatchProjectOpenSourceAsync(string id, bool? value, CancellationToken ct = default)`，内部走 `PatchProjectAsync(id, new { openSource = value })`（`null` 会序列化成 `"openSource": null`）。
- `Infrastructure/EngineApi.Project.cs:96-103` 新增 `DetectOpenSourceAsync(string root, CancellationToken ct = default)` → `OpenSourceInfo`，路径经 `Uri.EscapeDataString` 转义后进查询串。
- `Infrastructure/EngineApi.Stacks.cs:50-53` `EngineCatalog` 末尾加 `string? GitUserName = null`；`EngineApi.Stacks.cs:97-101` 构造点从顶层读 `gitUserName`（非字符串按 null）。
- `Infrastructure/EngineApi.Stacks.cs:55-57` 新增 `WizardOpenSource(bool Enabled, string License, string CopyrightHolder, string? Tagline)`。
- `Infrastructure/EngineApi.Stacks.cs:135-159` 新重载 `RunWizardAsync(…, IReadOnlyList<string> stacks, WizardOpenSource? openSource, CancellationToken ct = default)`：`Enabled` 不为 true 时直接走原七参重载（请求体只有原六字段）；为 true 时追加 `openSource: true`、`license`、`copyrightHolder`、`tagline`（按现有口径 `Trim()`）。原七参重载（:115-133）未动。

### 1.2 列表卡与详情页头（D-OS-23）

- `ViewModels/ProjectListViewModel.cs:69-120` `ProjectRowProjection.BuildChips`：栈芯片之后，当 `row.OpenSource is { IsOpen: true } os` 时追加 `new ChipVm(S("PageList.OsChip"), "ChipBorderStyle", "ChipPlainStyle", tip)`；`tip` 按 `os.Source` 取 `PageList.OsTipFile`（`license-file`，代 `os.Detail`）/ `PageList.OsTipPkg`（`package-json`，代 `os.Detail`）/ `PageList.OsTipManual`（`manual`），其它来源空串（:108-119）。不可读行仍只返回「不可读」一枚。
- `ViewModels/ProjectDetailViewModel.cs:97-99` 新增 `OsEditing`（`NotifyPropertyChangedFor(OsEditVis)`）；`:114-116` 新增 `OsSaving`（通知 `ToolsEnabled`）。
- `ViewModels/ProjectDetailViewModel.cs:126` `OsEditVis`；`:128-130` `ToolsEnabled` 把 `!OsSaving` 一并算入。
- `ViewModels/ProjectDetailViewModel.cs:138-159` `OsBtnText`（`source == "manual"` → `PageDetail.OsBtnManual`，否则 `PageDetail.OsBtn`）、`OsManualValue`（手动标注值，否则 null）、`OsStateText`（手动 → `PageDetail.OsStateManual` 代 `OsOptOpen` / `OsOptClosed`；自动开源 → `PageDetail.OsStateAutoOpen` 代 `os.Detail`；其余 → `PageDetail.OsStateAutoNone`）。
- `ViewModels/ProjectDetailViewModel.cs:188-190`、`:199-200` `Apply` / `ReapplyTexts` 通知新投影属性。
- `ViewModels/ProjectDetailViewModel.cs:247-266` `SaveOpenSourceAsync(bool? value)` 返回 `HeadOutcome`：成功 `Refresh: true, OkMsg: PageDetail.OsSaved`；失败 `ErrMsg: PageDetail.OsFailed` 代 `FailureText.Short(...)`（失败短句带 i18n-ignore 行尾标注）。
- `Views/ProjectDetailPage.xaml:179-184` 工具钮 `DetailOsBtn`（`Content` 绑 `Vm.OsBtnText`、`IsEnabled` 绑 `Vm.ToolsEnabled`，排在「重新激活」之后）；`:247-298` 标注面板 `DetailOsEdit`（`views:AutomationStackPanel`，默认折叠；内层 `views:AutomationGrid` 列定义 `* MaxWidth=760` + 两个 Auto；三枚 `RadioButton` `DetailOsAutoRadio/OpenRadio/ClosedRadio` 同 `GroupName="DetailOs"`；`DetailOsSaveBtn`、安静样式 `DetailOsCancelBtn`；说明行 `DetailOsStateText`）。
- `Views/ProjectDetailPage.xaml.cs:71-75` 单选钮与保存/取消按钮文案（`PageDetail.OsOptAuto/OsOptOpen/OsOptClosed`、`Common.Save`、`Common.Cancel`）。
- `Views/ProjectDetailPage.xaml.cs:453-503` 处理函数：`OnOsToggleClick`（按 `Vm.OsManualValue` 预选并展开 / 再点收起）、`OnOsSaveClick`、`OnOsCancelClick`、`OnOsPanelKeyDown`（Esc 收起不保存，保存中不收起）、`SaveOpenSourceAsync`（选中的值与当前生效手动标注相同时直接收起不发请求；失败保持展开；成功收起、成功消息条 4 秒自动收并 `RequestRefresh`）。

### 1.3 添加页开源开关与预勾（D-OS-24 / D-OS-18）

- `Views/AddProjectPage.xaml:144-145` `RootBox` 加 `TextChanged="OnRootChanged"`；`:164-176` 备注之后加不带 Id 的普通 `StackPanel`，内含 `CheckBox` `AddOsCheck` 与 `TextBlock` `AddOsHint`（`HintTextBlockStyle`，初始折叠）。
- `Views/AddProjectPage.xaml.cs:30-36` 状态字段：`_osDetectTimer`（`Microsoft.UI.Dispatching.DispatcherQueueTimer`）、`_osDetectSeq`、`_osTouched`、`_osDetected`、`_settingOsCheck`；`:50-54` 构造器建 400 毫秒单次定时器；`:58-61` 卸载时停表并把序号加一（在途结果作废）。
- `Views/AddProjectPage.xaml.cs:128` `AddOsCheck.Content = S("PageAdd.OsCheck")`。
- `Views/AddProjectPage.xaml.cs:206-278` 状态机（与 Vue `AddView.vue` 同一套）：`OnRootChanged`（停表、序号 +1、清 `_osTouched` 与 `_osDetected`；路径为空 → 取消勾选 + 隐藏说明；非空 → 清空说明并启动 400 毫秒防抖）；`OnOsCheckChanged`（代码回填复选框时由 `_settingOsCheck` 抑制，只有用户点选才置 `_osTouched`）；`SetOsChecked`；`SetOsHint`；`DetectOpenSourceAsync`（请求前上屏 `PageAdd.OsDetecting`；响应序号不符丢弃；成功 → 记 `_osDetected`、未动过复选框才回填；`isOpen=false` → `PageAdd.OsHintNone`；`license-file` → `PageAdd.OsHintFile` 代 `detail`；其余开源 → `PageAdd.OsHintPkg` 代 `detail`；异常 → `_osDetected = null`、未动过则取消勾选、`PageAdd.OsHintFailed` 代短句）。
- `Views/AddProjectPage.xaml.cs:293-298` 提交规则：`bool? openSource = null; var checkedNow = AddOsCheck.IsChecked == true; if (checkedNow != (_osDetected ?? false)) openSource = checkedNow;` 走新重载 `Api.AddProjectAsync(root, note, openSource)`。

### 1.4 孵化向导开源开关与许可证步骤（D-19、D-24、D-8、D-9）

- `Views/Controls/IncubateWizard.xaml:40-54` 步骤胶囊：第 1、2 枚之间加 `StepPillLicense` / `StepTextLicense`（AutomationId `AddWizStepLicense`，默认 `Collapsed`）。
- `Views/Controls/IncubateWizard.xaml:176-187` 第 1 步注册备注之后加 `OsCheck`（`AddWizOsCheck`，默认不勾）与 `OsHint`（`AddWizOsHint`）。
- `Views/Controls/IncubateWizard.xaml:190-255` 许可证面板 `LicensePanel`（`local:AutomationStackPanel`，AutomationId `AddWizLicensePanel`，默认折叠）：许可证标签 + 两枚 `RadioButton`（`AddWizMitRadio` 内容纯文字 `MIT` 默认选中、`AddWizApacheRadio` 内容纯文字 `Apache-2.0`，同 `GroupName="AddWizLicense"`）各带一行说明（`AddWizMitDesc` / `AddWizApacheDesc`）；版权人标签 + 说明 + `TextBox`（`AddWizCopyrightBox`，`MaxLength=200`）、`AddWizGitNameMissing`、红字 `AddWizCopyrightErr`；一句话简介标签 + 说明 + `TextBox`（`AddWizTaglineBox`，`MaxLength=120`）。
- `Views/Controls/IncubateWizard.xaml.cs:91`、`:129-143` `ApplyStepTexts`：开关关 = `StepBasic / StepStacks / StepPreview`；开关开 = `StepBasic / Step2License / Step3Stacks / Step4Preview`（新增文案在 `:108-125` 装配）。
- `Views/Controls/IncubateWizard.xaml.cs:157-166` 引擎目录返回后回填默认版权人（`GitUserName` 非空且输入框空）与一句话简介初值（输入框空时取 `TaglineFromIdea()`），再刷新校验显示。
- `Views/Controls/IncubateWizard.xaml.cs:179-194` `OnNextClick`：总步数 `TotalSteps`（开 4 / 关 3）；许可证步版权人不合法（`!HolderOk`）也拦住；进入各步前按 `EnteringStacksStep / EnteringLicenseStep / EnteringPreviewStep` 刷新对应面板。
- `Views/Controls/IncubateWizard.xaml.cs:202-213` `UpdateStep`：面板可见性按位置与开关状态算；`StepPillLicense` 随开关显示/折叠；四枚胶囊的 on 态按位置判定。
- `Views/Controls/IncubateWizard.xaml.cs:232-259` 新事件：`OnOsCheckChanged`（切开关 → 重排步骤条与面板）、`OnLicenseRadioChanged`（记 `MIT` / `Apache-2.0`）、`OnCopyrightChanged` / `OnTaglineChanged`、`RefreshLicenseStep`（进入许可证步且简介为空时用想法描述第一行回填）、`UpdateLicenseValidation`（`GitUserName` 空且输入框空白 → 显示 `AddWizGitNameMissing`；`!HolderOk` → 显示 `AddWizCopyrightErr`；刷新下一步按钮）。
- `Views/Controls/IncubateWizard.xaml.cs:273-283` `RefreshNextButton`：末步文案按 `TotalSteps`；许可证步按 `HolderOk` 禁用，其余沿用原有条件；新增 `TotalSteps` 与三个 `Entering*` 辅助。
- `ViewModels/IncubateWizardViewModel.cs:60-104` 新增 `OpenSource / License(默认 MIT) / CopyrightHolder / Tagline / GitUserName`、`HolderOk`（非空、去空白后 ≤ 200 字、不含控制字符与 U+2028/U+2029，与服务端 E-WIZ-8 同口径）、`TaglineFromIdea`（换行归一、首行、去空白、截 120 字，与 Vue `firstLine` 同口径）。
- `ViewModels/IncubateWizardViewModel.cs:125-140` `LoadCatalogAsync` 取 `GitUserName`（trim 后空串归 null；失败时置 null）。
- `ViewModels/IncubateWizardViewModel.cs:155-177` `PreviewRows`：开关开时追加 `AddWiz.OsFiles / AddWiz.OsFilesValue` 与 `AddWiz.OsRow / AddWiz.OsRowValue`（代 `License` 与 `CopyrightHolder.Trim()`）。
- `ViewModels/IncubateWizardViewModel.cs:205-215` `CreateAsync`：开关开才构造 `WizardOpenSource` 走新重载；成功与拒绝两个分支的提示后面都接 `AddWiz.CreatedOs`（`+ (OpenSource ? S("AddWiz.CreatedOs") : "")`）。

### 1.5 双语串表（D-OS-21、D-OS-25）

- `Strings/zh-CN/Resources.json:469-508` 与 `Strings/en-US/Resources.json:469-508`：按 D-OS-21 / D-OS-25 的机械映射各加 40 个键（`PageList.Os*` 4、`PageDetail.Os*` 10、`PageAdd.Os*` 6、`AddWiz.*` 20），键集 467 → 507。
- 40 个键的 zh / en 值逐条与 `00-decisions.md` D-OS-21 表比对：40 行解析、0 处不一致（临时只读脚本）。
- `tools/check-res-keys.mjs:305` 的 `KEY_PREFIX` 已包含 `PageList|PageDetail|PageAdd|AddWiz` 四个前缀，本轮无需改动；`node engine/gui-winui/tools/check-res-keys.mjs` 实跑通过（507 键成对 · 14 条规则通过，exit 0；并行 Vue 实施者的字典此时已落地，R5/R6 无待红项）。

### 1.6 未改文件说明（第一步阶段；第二步的 README / Docs.cs 更新见 §4）

- 第一步未动 `engine/gui-winui/README.md`、`engine/manual/**` 与 `Infrastructure/EngineApi.Docs.cs` 的两处注释（D-OS-29）；第二步已补 WinUI README 与 `EngineApi.Docs.cs` 注释（见 §4），根 README / `engine/gui/README.md` / `engine/manual/**` 仍留「同步文档」步骤。
- `tools/check-res-keys.mjs` 未改（四个新前缀本来就在 `KEY_PREFIX` 里）。
- `engine/gui/**`（含 Vue 源码与字典）未由本实施者改动。

## 2. 设计条款对照自检

- **各态文案逐字（D-OS-17 / D-OS-20 / D-OS-23）**：芯片文字 `PageList.OsChip`；悬停说明三键按依据来源代入；详情钮 `OsBtn / OsBtnManual`；单选 `OsOptAuto / OsOptOpen / OsOptClosed`；说明行四态（手动开/手动关 → `OsStateManual` 代选项名；自动开 → `OsStateAutoOpen` 代 `detail`；无信号/闭源声明 → `OsStateAutoNone`）；保存成功/失败句 `OsSaved / OsFailed`。芯片只由 `ProjectRowProjection.BuildChips` 生成，列表卡与详情页头共用。
- **添加页状态机（D-OS-18 / D-OS-24）**：六态（空闲 / 识别中 / 命中许可证文件 / 命中 package.json / 没信号 / 识别失败）、`osTouched` 随路径变化清空、递增序号丢弃过期响应、提交只在「复选框状态 ≠ `osDetected ?? false`」时补 `openSource`——与并行的 `AddView.vue` 逐分支比对一致。
- **向导（D-OS-19 / D-OS-24）**：开关默认不勾、步骤条三步 ↔ 四步、许可证步校验与服务端同口径、简介回填、预览两行、提交载荷四字段只在开关开时追加、成功与拒绝两个提示分支都接 `CreatedOs`；与并行的 `WizardSteps.vue` 比对一致。原有被压行语句未重排，注释单独成行。
- **布局约定（README「布局约定」）**：新面板都在现有根 ScrollViewer 内；标注面板用 `ColumnDefinition Width="*" MaxWidth="760"`；不新增 `InfoBar` 与资源键（只用 `HintTextBlockStyle`、`CriticalTextBlockStyle`、`BodyTextBlockStyle`、`QuietButtonStyle` 与既有芯片样式键）；带容器 Id 的 `DetailOsEdit`、`AddWizLicensePanel` 用 `AutomationStackPanel`，内层格用 `AutomationGrid`，开关行是不带 Id 的普通 `StackPanel`；芯片仍走 `ChipVm` 样式键。
- **隐私（ER-05）**：代码、串表与记录无真实令牌、账号、仓库地址或本机 git 用户名；版权人默认值来自引擎目录响应，仅作为输入框初值，本记录不记录其真实值。

## 3. 自验

| 命令 | 结果 |
|------|------|
| `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 退出码 0；`已成功生成。 0 个警告 0 个错误`（输出 `EngineGuiWinUI -> …\EngineGuiWinUI.dll`） |
| `node engine/gui-winui/tools/check-res-keys.mjs` | 退出码 0；`双语串表校验通过（v2）：507 键成对 · 14 条规则通过` |
| 只读脚本比对 D-OS-21 表 ↔ 两份 Resources.json | 40 行解析，0 处不一致 |

过程记录：第一次构建报 `AddProjectPage.xaml.cs(32,13) error CS0104: DispatcherQueueTimer 在 Microsoft.UI.Dispatching 与 Windows.System 之间不明确`，并连带出现 XAML Pass2 的 `WMC0110 Unknown target type 'vm:SectionBox'`；去掉命名空间导入、字段改用全限定类型后重新构建即 0 警 0 错（后续再改完 `ProjectDetailPage.xaml` 绑定后复跑仍为 0 警 0 错）。

## 4. 第二步：冒烟断言与文档同步落地证据（D-OS-28、D-OS-29）

### 4.1 `tools/smoke-ui/Program.cs` 第八期 OS 段

- `:181-195` 头注第八期一段：段开关、窗口尺寸、夹具 WF-A…WF-H、行面摘要、隐私（OS-22 只写「相等 / 不相等」）、不覆盖（悬停说明；添加页识别中 / 失败两态）。
- `:273` `_osOnly` 字段；`:324-336` `--osonly` 预写隔离 `settings.json`（`onboarded=true`、`defaultParentDir=<home>\os-projects`、`lang=zh-CN`）；`:496-501` 分发时跳过前面七期直接跑 `RunOSSegments`；`:1374` `ParseArgs` 认 `--osonly`；`:938` 全量跑接在 `RunPMSegments` 之后调 `RunOSSegments`。
- `:9170-9172` `LeakDataIds` 追加 `AddOsHint`、`DetailOsStateText`、`AddWizCopyrightBox`、`AddWizTaglineBox` 四个数据元素（附 D-OS-25 理由注释）。
- `:10996-11008` 段头注释；`:11010-11015` `OSRows` 行表（OS-01…OS-30）；`:11035-11042` `OsAbort`；`:11044-11060` `TallWindowForOS`（1440×1700 逻辑 × 系统缩放，读元素前的窗口尺寸）；`:11062-11100` `RunOSSegments`（段首定窗口、守卫、逐行 Guard、不覆盖 Info、段小结）。
- Rows 落点（函数:行）：
  - OS-01 守卫与创建位置 `SegOs01` `:11102-11124`（`effectiveRoot` = 发布闭包引擎根、`PUT defaultParentDir` 到隔离目录 `<tmp>\fixtures\os-projects` 并回读、语言回读中文）。
  - OS-02 夹具回读 `SegOs02` `:11126-11212`（经服务端向导孵化 WF-A~E；WF-B 写 `package.json {"license": "Apache-2.0"}`、WF-D 写 `LICENSE`；WF-D/E `DELETE` 摘登记；四文件/总览行形状/来源/无信号/目录还在）。
  - OS-03 / OS-04 列表卡芯片 `SegOs03And04` `:11295-11317`。
  - OS-05 / OS-06 详情页头、`DetailOsBtn` 与 `DetailOsEdit` 三选面板 `SegOs05And06` `:11319-11359`（含 `DetailOsStateText = OsStateAutoOpen` 代回读 `detail`）。
  - OS-07 / OS-08 手动标不开源 / 返回列表刷新 `SegOs07And08` `:11361-11396`（OS-08 另核回读维持 `manual` / `isOpen=false`，防「本来就没有芯片」的假绿）。
  - OS-09…OS-12 手动开、清除回自动识别（登记表文件无 `openSource` 键）、取消不保存、服务端删登记后保存失败（`OsFailed` 代服务端短句、面板保持展开、随后重新登记）`SegOs09To12` `:11398-11484`。
  - OS-13…OS-19 添加页手动表单开关、预勾（os-lic 命中文件 / os-nolic 无信号）、不改预勾提交无 `openSource`、摘登记后取消勾选提交 `false`、无信号手动勾选 `true`、已登记路径再提交仍 `true` `SegOs13To19` `:11486-11613`。
  - OS-20…OS-24 向导第 1 步开关与三步/四步胶囊、许可证步（MIT 默认、版权人与 `GET /api/engine/catalog` 的 `gitUserName` 只报相等 / 不相等、断言后即换占位符版权人、清空红字与禁用下一步、Apache-2.0 与一句话简介进预览、两行新行）`SegOs20To24` `:11615-11715`。
  - OS-25 / OS-26 界面向导创建 os-ui（Apache-2.0，SHA-256 指纹核对 LICENSE 全文、README Apache 徽章、无 `.gitignore`、登记无 `openSource`、直达详情开源芯片、消息条含 `Created` + `CreatedOs`）与不勾开关回归 os-plain2（四文件不存在、消息不含 `CreatedOs`）`SegOs25And26` `:11717-11791`。
  - OS-27 文档树第一节 `SegOs27` `:11793-11829`（回读 `sections[0].title` 与四个根文档，文档区滚入视口后核 `DocsTreeSection`/`DocsTreeItem`，无组行）。
  - OS-28 en 切换与切回中文 `SegOs28` `:11831-11872`。
  - OS-29 不可读行（改名移走 os-pkg → 卡片只有 `Unreadable` 且不含开源芯片；还原）`SegOs29` `:11874-11898`。
  - OS-30 收尾（七个夹具逐个 `DELETE`、API 与 `projects.json` 回读无残留、创建位置还原）`SegOs30` `:11900-11961`。
  - 辅助函数 `:11214-11293`：`OsRegistryEntryByRoot`、`OsGoList`、`OsGoAddPage`、`OsEnsureManualMode` / `OsEnsureWizardMode`、`OsWaitListAfterSubmit`、`OsWizardParentSafe`、`OsWaitParentPrefilled`。
- `engine/gui-winui/README.md`：`:25-33` 三个 EngineApi 文件的 DTO / 端点 / 树四种形态补全；`:55-59` `ProjectListViewModel` 开源芯片与 `ProjectDetailViewModel` 页头四个写操作；`:69-70` `IncubateWizardViewModel` 三步 / 开源时四步；`:107-109` `IncubateWizard.xaml(.cs)` 开源开关与许可证步；`:140` 行表单一事实源加 `OSRows`；`:149-158` 元素级冒烟说明追加第八期 OS 段（OS-01…OS-30、夹具、不覆盖项、`--osonly` 预置）。
- `Infrastructure/EngineApi.Docs.cs:15-20`：`lib/docs.js:73-92` 行号更新、文档树四种形态注释（D-OS-29）。
- `tools/check-res-keys.mjs` 仍无需改（四前缀已在 `KEY_PREFIX`）；`engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1` 未改。
- 驱动既有断言健壮性（门禁第 1 轮 `P5-D17` 偶发红）：`Program.cs:7456-7473` 在 `SetWindowPos(720×1000)` 之后用 `WaitUntil(…)` 等窄态布局落位再取模式带两卡矩形（判据不变）——原代码 SetWindowPos 后立即读矩形；模式带的窄态切换在 SizeChanged 后经 DispatcherQueue 推迟一拍（README 布局约定），读到的还是旧并排（失败输出 `手=(3013,373) 智=(3174,373)`：卡宽已缩、列数仍 2）。`--p5only` 修复后复跑 62 过 0 败 13 不覆盖（409s，exit 0），修复前同一 `--p5only` 复现同一条红（408s，exit 1）。
- 驱动既有断言健壮性（门禁第 2 轮 `项目卡片未渲染` / `卡片对齐量测异常: Object reference not set`）：`Program.cs:756-777` 在注册 smoke-proj 并点刷新后，把按名找卡片从「立即 `FindAllDescendants`」改为 `WaitFor(…, 8000)`（判据不变），且 `cardTitle == null` 时不再继续取矩形避免二次 NRE——门禁第 2 轮实证汇总带已显示「1 个项目」的同一拍按名找卡片读到空（`Cards` 视觉树与汇总带文字更新差一拍）。
- 桌面锁屏环境下的真实鼠标断言（门禁第 3 轮只剩 3 条红）：`Program.cs:244-265` 新增 `DesktopIsLocked()`（前台窗口属 `LockApp` / `LogonUI` 即锁屏）与 `EnvNotCovered`（`[info] 不覆盖`，不计 ok/fail）；下拉「接入已有项目」真点击（`:642`）与 F-RC/F-RC-P（`:797-801`）在锁屏时记不覆盖，末尾打印说明（`:364-365`）；解屏后仍走原断言、判据不削弱（同 P5-D16 文件对话框的机器自适应口径）。

### 4.2 冒烟段自身覆盖边界（按设计如实登记）

- 不覆盖：芯片与钮的悬停说明（`ToolTipService` 不经 UIA 暴露）；添加页「识别中」与「识别失败」两态（本机回环请求毫秒级完成，驱动拦不了——由 Vue 走查 OSV-12 / OSV-13 覆盖）。段尾以 `Info` 行如实打印，不计 ok/fail。

## 5. 反向验证（埋坏 → 恰好红在目标行 → 改回 → 复绿）

| 变异 | 做法与结果 |
|------|-----------|
| WinUI 冒烟（D-OS-28 第一行） | 在临时目录用 `git show HEAD:<文件>` 还原 22 个已改文件（WinUI 15 + `server.js`/`lib/{docs,registry,scaffold}.js` + `cli/lang/{zh-CN,en}.js`），发布出改动前的独立发布目录；用**当前**驱动跑 `--osonly`：`OS 段结束：30 行，过 1，败 29，用时 80s`，exit 1，无崩溃。OS-01（守卫）过；OS-02…OS-09 红；OS-10…OS-30 因 OS-09 失败后 `OsAbort` 记「未执行」（计入 FAIL）。改回（本就用临时副本，仓库工作区未动）后当前构建的 OS 段复绿：`--osonly` 30/30（183s），全量包里的 OS 段 30/30（186s）。 |
| 串表对账（R6） | 备份 `Strings/en-US/Resources.json`（SHA-256 `0cb35914…2af9`）后把 `PageList.OsChip` 的 en 值 `open source` 改一个字符为 `open sourcX` → `node engine/gui-winui/tools/check-res-keys.mjs` 输出 `双语串表校验失败（1 条）：[R6] en 与底稿不一致且未列 EN_OVERRIDES: PageList.OsChip …`，exit 1；从备份还原后 SHA-256 与改前一致，复跑 `507 键成对 · 14 条规则通过`，exit 0。 |
| 手动优先（含 OS-07） | 在临时发布目录的 `engine-root/engine/gui/server.js` 副本上把总览行的手动分支去掉（恒走 `opensource.detectOpenSource(p.root)`），跑 `--osonly`：`OS 段结束：30 行，过 24，败 6，用时 252s`，exit 1——OS-07 红（芯片未消失、钮文字仍「开源标注」、回读 `isOpen=True/source=license-file`），另 5 条依赖手动优先的行也按预期红（OS-08 卡片仍含芯片、OS-09 回读来源不是 manual、OS-10 不再预选「开源」、OS-17 手动不开源卡片仍有芯片、OS-18 无信号手动开源卡片无芯片）；其余 24 行绿。副本还原后 SHA-256 一致。设计里该行的 BT-OS-12 断言由后端记录 `10-impl-backend.md` §3.2 覆盖、OSV-06/07 由 Vue 记录覆盖；WinUI 目标行 OS-07 红已证。 |
| 文档树新节（含 OS-27） | 在临时发布目录的 `engine-root/engine/gui/lib/docs.js` 副本上退回旧行为（删掉首节「项目文档（根目录）」，仓根 README.md / CLAUDE.md 并回「引擎手册（engine/）」一节并丢掉 CONTRIBUTING / RELEASING），跑 `--osonly`：`OS 段结束：30 行，过 29，败 1，用时 183s`，exit 1——只有 OS-27 红（回读第一节文件只有 `README.md｜CLAUDE.md`，树行只有两项）；其余 29 行绿。副本还原后 SHA-256 一致。设计里该行的 BT-OS-29/31/34 由后端记录覆盖；OSV-27 的红行未在 Vue 走查复跑，已由 Vue 记录 §5 如实登记；同源断言 OS-27 在 WinUI 侧已证明会红。 |
| 其余设计清单行 | 识别函数、闭源词表、去 BOM、不覆盖、校验先于落盘、只增不改、许可证指纹已由后端实施记录 `10-impl-backend.md` §3.2 逐条验证并留证据；Vue 走查行由 Vue 实施记录覆盖。相关文件不在本实施者文件归属内，本步未重复执行（`engine/gui/**` 工作区未改动；上两项变异都在独立临时发布副本上进行并已还原）。 |

## 6. 第二步自验

| 命令 | 结果 |
|------|------|
| `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 退出码 0；`已成功生成。 0 个警告 0 个错误`（全量改动后最终复跑，含 `EngineApi.Docs.cs` 注释改动） |
| `node engine/gui-winui/tools/check-res-keys.mjs` | 退出码 0；`双语串表校验通过（v2）：507 键成对 · 14 条规则通过` |
| `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1 -Port 47799` | 退出码 0；隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言全部 `[ok]` |
| `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47797`（整包，第 3 轮修复后最终跑） | 退出码 0；**292 条 `[ok]` / 0 条 `[FAIL]`**，另 2 处环境不覆盖（`[info] 不覆盖`，对应 3 条真实鼠标断言：下拉「接入已有项目」真点击、F-RC/F-RC-P——当前桌面为 Windows 锁屏界面（前台属 `LockApp`），按机器自适应记不覆盖，不计 ok/fail；解屏后走原断言）。分段：I–N 49/49、P3 28/28、S 27/27、P5 62 过 0 败 13 不覆盖（含 `P5-D17` 过）、P6 34/34、PM 26 过 0 败 3 不覆盖、**OS 30/30**。 |
| 独立 `--osonly`（当前构建 + 隔离发布） | `OS 段结束：30 行，过 30，败 0，用时 183s`，exit 0；全量包里的 OS 段同为 30/30（186s） |
| 独立 `--p5only`（`P5-D17` 等待修复后，隔离发布） | 退出码 0；`P5 段结束：75 行，过 62，败 0，不覆盖 13，用时 409s`（修复前同一跑法复现 `P5-D17` 红，408s exit 1：手=(3013,373) 智=(3174,373)） |

- 端口与进程纪律：跑前确认 47797 / 47799 空闲（Node 探测 free）；所有临时实例均在隔离 `--home` / `--tmp` / Mutex 下启动；跑完 `tasklist` 无残留 `EngineGuiWinUI` 进程；未占用、未探活 47730。
- 隐私：OS-22 输出只写「AddWizCopyrightBox 与引擎目录 gitUserName 核对 不相等」或通过，不回显输入框文本；断言后立即把输入框换成占位符 `Example Holder`；驱动与串表无真实 git 用户名、账号或真实仓库地址。

## 7. 没做到的事与说明

- **桌面锁屏下的真实鼠标断言未执行**：本会话桌面处于 Windows 锁屏界面（前台窗口 `LockApp`），`SetForegroundWindow` 无法把壳窗口置前台、真实鼠标输入到不了被测窗口。三条既有真实鼠标断言（下拉「接入已有项目」真点击、F-RC、F-RC-P）由驱动在锁屏时按「不覆盖」登记（`[info] 不覆盖` 两处，不计 ok/fail，非通过）；解屏后仍走原断言，需在已解锁交互桌面/真机清单复验。整包 `smoke-ui.ps1` 在本次最终跑为 exit 0（292 `[ok]` / 0 `[FAIL]`，其余段与 OS 30/30 全绿）；门禁第 1/2 轮的 `P5-D17` 与 `项目卡片未渲染` 已分别按 §4.1 的等待修复并在整包复跑中通过。
- **设计明确不覆盖的项**：芯片/钮悬停说明（UIA 不暴露）；添加页识别中与识别失败两态（本机回环毫秒级完成，驱动拦不了，由 Vue 走查 OSV-12 / OSV-13 覆盖）。
- **同步文档**：`engine/gui-winui/README.md` 与 `EngineApi.Docs.cs` 注释已在本步补齐；根 `README.md`、`engine/gui/README.md`、`engine/manual/**` 不在本实施者文件归属内，留「同步文档」步骤处理。
- **真机视觉验收**（明暗、Mica、悬停提示外观等）照 README 的冒烟边界归真机清单，本步未做。
