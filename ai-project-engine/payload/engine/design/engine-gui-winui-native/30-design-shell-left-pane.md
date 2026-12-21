# 30 · 左侧窗格壳（导航与新建入口的 WinUI 化，2026-12-13）

> 缘起：v1.1.0 发布后用户提出「讨论下导航栏和添加项目按钮在 WinUI 框架下更好的显示方式」。
> 讨论出三方案（A 顶栏保留+头行按钮 / B 左侧窗格 / C 标题栏一体化）与新建钮三形态，
> 用户先拍板 **B + SplitButton**；首版实现把入口放窗格顶后，用户再次纠正：
> 「**新建项目按钮应该放在项目那个页面里面，这样不会受菜单折叠的影响**」——定稿形态由此而来。

## 1. 诊断（为什么改）

### 1.1 加号钮（AddFab）是 web 直译

- 56px 圆形渐变悬浮钮（`#3b6fd4→#7c5cd6`）= Vue `#add-fab` 的直译，**Material FAB 习语**，Fluent 无此概念：
  渐变违背 Fluent 纯色 accent 惯例；悬浮遮末行卡片与滚动条；图标无文字；与技术栈页「＋ 新建技术栈」
  页头主按钮构成同壳双标。

### 1.2 导航条的残余 hack

- NavigationView Top 本身合规（≤5 项），但右端引擎信息 + 主题钮是**绝对定位覆盖层**
  （Top 模式 PaneCustomContent 推不到最右，旧注释写明了这一点）；Win11 桌面应用的主流骨架是左侧窗格，
  设置/关于的 Windows 归宿是窗格脚部。

## 2. 定案（用户两轮选择）

| 决策点 | 定案 | 说明 |
| --- | --- | --- |
| 壳形态 | **B · 左侧 NavigationView 窗格** | 主菜单区=项目/技术栈；FooterMenuItems=设置/关于；PaneFooter=引擎信息+主题钮（覆盖层 hack 消亡）。2026-12-21 起主题钮也改入底部菜单项，见 §3.1 |
| 新建入口位置 | **「项目」页头行右端**（用户纠正后定稿） | 放外壳任何位置都有毛病：悬浮遮卡片；窗格顶随折叠失效（见 §3.2）；页头与技术栈页同款 |
| 新建入口形态 | **SplitButton 强调色分体钮** | 主半边「+ 从想法新建」直达旗舰动线；下拉「接入已有项目」带参直达手动表单（省一跳） |

## 3. 实施

### 3.1 壳（MainWindow.xaml / .cs）

- `PaneDisplayMode="Left"`（固定窗格，不用 Auto——minimal 态窗格覆盖内容，对真实点击断言不友好）；
  `OpenPaneLength=216`；`IsPaneToggleButtonVisible=True`（可收起成图标栏）。
- 页签项带 FontIcon（项目 E8B7 / 技术栈 E81E / 设置 E713 / 关于 E946）——compact 态仅剩图标仍可辨识。
- FooterMenuItems = 主题切换/设置/关于（设置、关于由 `NavigationRegistry` 的 `InPaneFooter` 标记驱动装配；
  高亮同步 `FindNavItem` 扫主菜单区+脚部两个集合）。主题切换是动作项不是页签（Tag=`theme`，注册表里没有）：
  排在设置之上，展开带文字（「切到深色 / 切到浅色」= Shell.ToDark / Shell.ToLight）、收起只剩图标；
  点了切主题、不导航，下一帧把高亮还给当前页的页签（2026-12-21 /fix，见下）。
- PaneFooter = 引擎信息钮（NavBadge）——AutomationId 不变。窗格没拉开时整块隐藏（`ApplyPaneFooterVisibility`，
  只看 `IsPaneOpen`）。
- **2026-12-21 /fix（用户指出：窗格折叠时主题切换钮布局不对）**：主题切换钮原与引擎信息钮并排在 PaneFooter 的
  两列 Grid 里（左右边距各 12px）。窗格收成 48px 图标栏后只剩 24px：按钮宽 25px（页签项 50px）、左边偏 15px、
  偏矮；引擎信息文字被挤成竖排把脚部撑高（隔离实例截图实证）。改为底部菜单项后由 NavigationView 自己适配。
  实施期两处弯路（如实登记）：① 按 `DisplayMode` 判断收起会漏——展开模式下被用户收起时 `DisplayMode` 仍是
  `Expanded`，改看 `IsPaneOpen`；② 想让主题项「点了不选中」（`SelectsOnInvoked=false`）——WinUI 菜单项在自动化
  接口里只有「选中」没有「触发」，读屏软件与自动化就点不动它；派生 `NavigationViewItem` 子类补触发接口也不行
  （WinUI 不认子类当菜单项，启动即崩 0xC000027B，日志「Cannot apply a Style with TargetType
  NavigationViewItem … to ContentControl」）。最终保留默认「点了会选中」，在 `ItemInvoked` 里把高亮还给页签——
  而且必须推迟到下一帧做：同步改选中会打断 WinUI 的调用流程，同一事件被再触发一次，主题切两遍等于没切
  （临时日志实证）。
- 移除：NavTools 覆盖层、AddFab、FabButtonStyle、OnFabClick、「悬浮加号仅列表页显示」显隐规则。

### 3.2 新建入口（ProjectListPage 头行）

- 页头 = 技术栈页同款「页题 + 右端主按钮」结构（项目页此前无页题，补 `ListTitle`）；
  按钮下方才是升级横幅/汇总带/卡片网格。
- SplitButton 强调色皮肤：**WinAppSDK 没有 `AccentSplitButtonStyle`**（generic.xaml 只有 `SplitButtonStyle`；
  引用不存在的键 = 启动解析 failfast 0xC000027B，首跑冒烟实炸）。做法 = 控件实例 `Resources` 内
  `ThemeDictionaries`（Default/Light/HighContrast 三份）覆写 `SplitButton*` 轻量样式资源；映射**照抄系统
  自己的强调色分体按钮**（模板 Checked 态那组：底=AccentFillColor 三档、字=TextOnAccent、边=AccentControlElevation、
  分隔线=ControlStrokeColorOnAccentTertiary），不自调色。Default/Light 内容相同但必须各写一份：
  StaticResource 别名在各自主题词典下解析，只写一份会在应用内切明暗后留在旧主题画刷上。
- 主半边 Click → `NavigateTo(AddTag)`（缺省从想法新建）；下拉 `MenuFlyoutItem` → `NavigateToAdd("manual")`。
- 文案零新增（主半边 = `"+ " + PageAdd.ModeWizardTitle`，下拉 = `PageAdd.ModeManualTitle`）。

### 3.3 为什么不放窗格顶（首版教训，模板实读）

NavigationView 模板在 `ListSizeCompact` 态（窗格收成图标栏）把 `PaneContentGrid` 宽压到
`CompactPaneLength`（48px）并把 `PaneCustomContentBorder` 左对齐——放那里的分体按钮被裁得只剩一小截，
不可用。用户的两轮反馈（先要左窗格、再把入口挪进页面）与模板行为完全吻合。

### 3.4 添加页（AddProjectPage）

- `OnNavigatedTo` 接受 `"manual"` 参数（公开常量 `ManualModeParam`）→ `SelectMode("manual")`；
  `CaptureState()` 返回当前模式——整页重建（语言切换/首启向导完成）不再把模式重置回向导。
- **折行判宽口径改内容宽**：`ApplyModeBandLayout` / `IncubateWizard.ApplyNameRowLayout` 从 XamlRoot（窗）宽
  改为元素自身 `ActualWidth`——窗格占 216 后内容区宽 ≠ 窗宽，按窗宽判会在窄窗误开两列。
  阈值不变（模式带 900 / 向导行 860）。
- **连带修复（2026-12-13 排宽实证）**：内容列 StackPanel 原为 `HorizontalAlignment="Left"`——竖向
  StackPanel 在 Left 下收缩到**内容的自然宽度**（实测 ~500），模式带永远到不了 900 阈、恒窄态
  （D17/D18 假红的根因；旧口径按窗宽判所以从未暴露）。改 `Stretch` + `MaxWidth=1000`：视口内填满、
  超限仍限宽 1000。

### 3.5 冒烟窗口标定（缩放感知）

驱动以物理像素给 `SetWindowPos`，而本机不同会话实测过 **×1.25 与 ×1.5 两档系统缩放**——固定物理值
（2080×2600）跨会话不可移植。`TallWindowForP5` / D18 还原改为**按实测缩放换算目标逻辑宽**：
目标应用内容宽 ≈1300 逻辑像素（模式带宽态需 band≥900：内容列限宽 1000、band=1000−48=952；
左窗格占 216 → 根 ≥1300），物理 = 1300/1700 × `DpiAware.SystemScale`。

## 4. 冒烟断言面（tools/smoke-ui）

- 入口 `AddFab` → `AddProjectSplit`；名称期望 =「+ 从想法新建」；**位置断言**（在页头：底 ≤ 汇总带顶、
  左 ≥ 窗格右缘）；**归属断言**（设置/关于/技术栈/详情页不显示——入口只属于「项目」页）。
- **窗格折叠回归**（用户问题本体）：Invoke `TogglePaneButton`（NavigationView 模板自带 Id）收起窗格 →
  入口仍在屏上且点得进添加页 → 展开复原。
- 下拉路径用**真实鼠标**（窗口移屏内 → Expand → SendInput 点菜单项）：UIA Invoke 触发菜单项后
  MenuFlyout 不自行收起且盖页吞点击（实测）；真实点击原生收起。菜单收起判据 = 项消失或 IsOffscreen
  （popup HWND 滞留树里，按「树上消失」判会假红）。
- 窗格项查找：Left 窗格按 ListItem 暴露（Top 时代 TabItem）——`FindNavTab` 双查 + **容错兜底**
  （组合条件整树搜索会在「属性暂不可读」元素上整体抛掉——向导收尾期/移屏外瞬间实测命中，
  手工枚举逐元素 try 兜住）。
- 几何断言基准 = **窗格右缘**（`PaneRightEdge`，容差吸收项内边距）：G 列表铺满、P5-B8 技术栈铺满；
  P5-B3 改顶缘次序（项目 < 技术栈 < 设置[脚部]）。
- **窗口尺寸标定（缩放感知）**：驱动以物理像素 `SetWindowPos`，本机不同会话实测 ×1.25/×1.5 两档缩放，
  固定物理值不可移植——`TallWindowForP5`/D18 还原改为「目标逻辑宽 1300 × 实测缩放」（见 §3.5）。
- **PF 段（2026-12-21 /fix，驱动加 `--pfonly`）**：PF-01 展开态（主题项在设置之上、与页签项同宽、文字取自
  串表，引擎信息行在档）→ PF-02 收起态（主题项与页签图标项同宽、左边对齐、不矮；引擎信息行不在树上；
  UIA 触发与**真实鼠标点击**各切一次主题；页签高亮不被抢；文字随当前主题更新）→ PF-03 展开复原。
  同一判据（`CheckPaneFooter`）并入既有「窗格折叠回归」段。反向验证：修复前构建三行全红
  （宽 25≠50、左边 69≠54、高 33<45、引擎信息行仍在树上）。
- 泄漏扫描排除 `TogglePaneButton`（框架控件，文案随 OS 语言，与 SystemMenuBar 同性质）。

## 5. 验证

- dotnet build（产品+驱动）0 错误；check-res-keys v2 通过（零新增串）。
- smoke-ui 全套隔离冒烟（独立 publish + 隔离 HOME/端口，真实退出码）：**239 过 / 0 败**（2026-12-13
  第六轮；较 v1.1.0 的 237 多两行 = 下拉真实点击断言 + 窗格折叠回归断言）。分段：I–N 49/49、
  P3 28/28、S 27/27、P5 62 过+13 不覆盖+0 败、P6 34/34。
- 视觉核对（隔离实例 PrintWindow 离屏截图）：深色/浅色主题、窗格展开/收起四态人工核对通过——
  收起态页头入口完好（本设计的目标场景）。
- **2026-12-21 /fix 复验**（主题切换钮改底部菜单项）：dotnet build（产品+驱动）0 警 0 错；check-res-keys v2
  通过（523 键，零新增串）；PF-01~03 3/3（`--pfonly`），同一判据并入既有「窗格折叠回归」段；反向验证 =
  修复前构建三行全红；隔离实例截图核对收起/展开两态。全量 smoke-ui 的结果与没验证项记在
  fix-2026-12-21-pane-footer-theme-item.md。

## 6. 开放项（如实登记）

**栈详情 Markdown 渲染的布局环竞态——已结案（2026-12-13 /fix 轮，fix-2026-12-13-md-layout-cycle.md）**：
本节原登记的「未根治」开放项已按当时的候选方向根治——MarkdownView 根由 `ItemsRepeater`+`StackLayout`
（块级虚拟化）改为普通 `StackPanel`，估算 + 视口偏移记账机制整段不存在。12-13 当天拿到布局环追踪 102 行
实证（最后 8 轮迭代每轮都是 Blocks 的 `LayoutUpdated` → 自请求 `Measure`，250 轮后 `AG_E_LAYOUT_CYCLE`）
与稳定复现用例（快节奏「打开→进编辑→赋值→保存」修复前 14/14 崩，缩放/窗高/保存前滚动均非必要条件），
修复后同用例 14+ 遍全不崩。代价与首开耗时实测见 12-design-p3.md R-11（v1.4）。

## 7. 更新记录

| 日期 | 改动 | 来由 |
| --- | --- | --- |
| 2026-12-13 | 初稿：左侧窗格壳、新建入口归项目页头（SplitButton）、折行判宽改按内容宽 | 用户两轮选择 |
| 2026-12-21 | 主题切换钮从窗格脚部改到底部菜单项；窗格没拉开时引擎信息行整块隐藏；PF-01~03 冒烟断言入驱动 | 用户 /fix：窗格折叠时主题切换钮布局不对（fix-2026-12-21-pane-footer-theme-item.md） |
