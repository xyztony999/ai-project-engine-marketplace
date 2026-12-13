# engine-gui WinUI3 原生客户端 — 23 第四期（领域视图）实施记录

> 分工：§0–§10「实现」部分由 P4 实现者写（2026-12-11）；§11「冒烟与反向验证」由冒烟工程师补（2026-12-11 同日：
> S01–S21 断言已入 `tools/smoke-ui/Program.cs` 并全绿，RV1–RV4 反向验证全做——见 §11；§6 保留全部 AutomationId
> 与 UIA 实操注意，供后续期参考）。
> 设计：同目录 `13-design-p4.md`（v1.1），总览 `10-design-overview.md`；前期记录 `01-impl-skeleton.md` /
> `02-impl-pages.md`（§10–§11）/ `21-impl-p2.md` / `22-impl-p3.md`。

## 0. 结论先行

- 领域视图分区（L1 全景 ↔ L2 域详情：领域对象清单+对象关系图 / 流程与模块引用鱼骨 / 聚合根实体卡 / 关联行）
  按 `13-design-p4.md` 落地；登记表落 `domains` 行（流水线条之后、两键都填）；串表 265 → **314 键**（+49：
  42 搬运 + 7 新增，含 P4 入表的 `PageDetail.NavDomains`）。`dotnet build` 0 警告 0 错误；**后端零变更**。
- **本轮隔离实例实机验证（自建 FlaUI 探针，不入仓）32 项断言两轮全过**：真实 `funcview` 载荷上 L1（7 域 5 层、
  依赖图 7 节点）→ 钻取订单受理 L2（对象图 5 节点、鱼骨 4 主干、越界 col 肋卡收拢末列可寻、实体卡展开/收起、
  关联行）→ 切域大仓域（55 对象、13 主干、75–97ms）→ 返回全景 → 未激活/垃圾契约两种空态。
- **布局不变量自查（设计 §12.4 的做法）**：把发布的 `DomainsGraphLayout.cs` 单独编译进临时控制台工程，按
  §7.1 冒烟夹具 + 压力 A/B + 七种成环对抗夹具，在 900/1190/1790 三档宽度跑七条不变量与对象图三条检查，
  全过（含修掉一处真缺陷，§5.1）。
- 实施期修掉 **三个真根因**（§5）：走廊车道 x 定位错序（不变量自查抓获）、**UIElement 条目的 ItemsRepeater
  重赋 `ItemsSource` 会 AccessViolation**（SDK 级坑，进程级崩溃，隔离实例两条路径实证 → 新增 `FillRepeater`
  宿主重建模式，README 布局约定已收录）、`Line` 回填 X2 造成布局环（`Layout cycle detected` → `Stretch=Fill`）。
- 我这边**没有**做的（如实）：S01–S21 断言与反向验证（§11 冒烟工程师）、真实鼠标/键盘复验、明暗主题切换的
  真机目检、「首次加载就 503」失败态（构造不出来，设计 R-P4-2 已登记；503 分流代码路径与 P2/P3 同源）。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q`（终版代码） | `0 个警告 0 个错误` |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs`（仓库根） | `串表键集一致: 314 键成对（zh-CN = en-US，无空值）`，exit 0 |
| 串表逐字比对 | 临时脚本（`%LOCALAPPDATA%/Temp/p4-impl/verify-strings.py`）：把 §4.1 的 42 个搬运键与 §4.3 里两个取自 Vue 字典的键逐字节对比 `engine/gui/src/lang/{zh-CN,en}.mjs` | `verdict: OK`（44 键两语言逐字一致；其余 5 键为新写/补译，来源见设计 §4.3） |
| 布局不变量自查 | 临时控制台工程（`%LOCALAPPDATA%/Temp/p4-impl/layout-check/`，`Compile Include` 引发布版 `DomainsGraphLayout.cs` + 同形状 DTO 桩，不依赖任何 UI 类型）：§7.1 冒烟夹具（7 域 5 层 8 边）+ 压力 A（20 域 3 层枢纽 19 边）+ 压力 B（12 域链式+反向）× W=900/1190/1790，逐边验证 I1–I7；对象图：大仓域 55 对象 / 订单受理 5 对象 / 自指、未知宿主、重名宿主、两聚合根成环、三元环加尾巴、13 层链、全员互为父子 七种对抗 | `全部通过`（发现并修掉 §5.1 的车道 x 定位缺陷；修正前 I4/I5 大面积假红） |
| 隔离实例实机验证 | 自建 FlaUI/UIA3 探针（`%LOCALAPPDATA%/Temp/p4-impl/probe/`，dev-only 不入仓）；发布到 `%LOCALAPPDATA%/Temp/p4-impl/publish`（未碰标准发布目录）；端口 47792（开工前核实空闲）、Mutex `Global\engine-gui-winui-p4-impl`、隔离 HOME/TEMP（`Temp/p4-impl/home\|work`）；壳与 node 服务按 spawn 记录的 PID `taskkill /F /T` 收尾，收尾后核对 47792 无监听 | **32 项断言过 32 败 0，两轮全绿**（夹具与断言面见 §7.1）；应用诊断日志（隔离 TEMP）除解析器设计内的形状告警外零异常行 |
| 后端零变更 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/cli engine/gui/src-tauri` | 零条目 |
| 禁区文件 | 上表之外再核对 `.claude/commands/pipeline.md`、`engine/05-workflow-adapter.md`、`engine/manual/07-workflows.md`、`engine/workflows/pipeline-generic.dwf.ts` | 本轮零触碰（git status 中它们的改动是开工前既有的他会话未提交态） |

没有跑的（如实）：完整门禁脚本（按分工在我之后由脚本执行）；`tools/smoke.ps1`；`tools/smoke-ui.ps1`（其 S 系
断言尚未入 Program.cs，§11 冒烟工程师补）；gui `npm test` / `vite build`（后端与 Vue 零改动）；真机滚轮/键盘、
明暗主题切换目检（§8）。

## 2. 产物清单（全部在 `engine/gui-winui/`，未 commit）

新增：

| 文件 | 内容 |
|------|------|
| `Infrastructure/EngineApi.Domains.cs` | §5.5：`GetFuncViewAsync`（唯一端点 GET …/funcview，SendAsync 取 `result` 深拷贝）+ `FuncViewParser`（§5.3 容错规则逐条，纯函数、永不抛）+ 七个全可缺省 DTO record；形状告警按类别合并记一条日志（类别+次数+首个 JSON 路径） |
| `ViewModels/DomainsGraphLayout.cs` | 两个纯布局函数与调色板：`DepGraphLayout`（§6.4 步骤 1–11，I1–I7）、`ObjGraphLayout`（§6.6 步骤 1–7 + 成环改挂聚合根）、`DomainsPalette`（§6.9 换算与固定 hex、明暗两套）；签名只有 double/int/record，无 UI 依赖（Win2D 升级路径 §6.15 不用重写） |
| `ViewModels/DomainsSectionViewModel.cs` | 七态状态机（§3.3）、激活签名比对与静默重取、取数（请求序号 + Alive + CancellationToken，卸载取消）、错误分流（§5.4：503→`Domains.EngineDown`+短句；服务端拒绝原样；其它→`Domains.LoadFailed`）、§6.10 全部纯逻辑投影、`DomainsSectionState(DomainKey, ExpandedEntityName)` 回放 |
| `Views/Sections/DomainsSection.xaml(.cs)` | 分区控件（实现 `IProjectSection`）：SectionBox `Prefix="Dom"` + 刷新钮 + StatePanel 四态 + L1/L2 全量装配 + 两张 Canvas 的离线批量铺元素 + 鱼骨分带 + 实体卡就地展开 + 页面导航条 + `FillRepeater` 宿主重建模式（§5.2） |
| `engine/design/engine-gui-winui-native/23-impl-p4.md` | 本记录 |

改动：`Strings/{zh-CN,en-US}/Resources.json`（265 → 314 键，+49）、`Views/Sections/DetailSectionRegistry.cs`
（`domains` 行落位流水线条之后）、`README.md`（结构段 + 布局约定三条新事实）、`engine/INDEX.md`（gui-winui-native
条目定点追加第四期两句）。
未动：`NavigationRegistry`、`MainWindow*`、`PageBase`、`App.xaml`、`AdaptiveGridLayout`、`WrapLayout`、P2/P3
各分区与复用件、`tools/smoke-ui/Program.cs`（S 系断言归冒烟工程师）、`engine/gui/server.js`、`engine/gui/lib/`、
`engine/cli`。

## 3. 做了什么（按设计章节）

- **§3.1 登记与随动**：登记行 `new("domains", "Domains.Title", "PageDetail.NavDomains", typeof(DomainsSection),
  InAnchorNav: true, "P4")` 落流水线条之后（两个键都填——只填标题键胶囊会显示成「领域视图」）。`PageDetail.NavDomains`
  zh「领域」/ en `Domains` 逐字入表；P2 冒烟 I-4 的期望清单自维护（`ExpectedPills()` 的键清单已含此键，串表入表后
  自动期望四枚，实读 `tools/smoke-ui/Program.cs:1425` 核对，无需随动改断言）；S19/S20 由冒烟工程师按 §7.2 补。
- **§5.5 取数与解析**：`GetFuncViewAsync(id, ct)` 走既有私有 `SendAsync`，`result` 为任意 JSON 类型都收（字符串
  `"oops"` 实测进空契约）；`FuncViewParser` 按 §5.3 逐条容错（result/domains/fishbone/ribs 非对象跳过、type 非法
  按 entity、数字串接受、负 col 按 0、col 越界在投影按 n−1 收拢、parent==自身名视为无宿主），告警合并记日志；
  不调 `Deserialize<T>` 解析载荷。
- **§3.3 状态机**：`Unloaded/Loading/Unreadable/Failed/Empty/Overview/Domain` 七态；`SetRow` 只看总览行——不可读行
  不发请求、在途作废、刷新钮禁用；可读行按「项目 id 变化→清空重取 / 激活签名（Active+Stacks）变化→静默重取
  （加载态不覆盖已有内容）/ 不变→不动」三分；`reason` 两值一律忽略（本分区只读，从不调 `RequestRefresh`）；
  「已有内容（Overview/Domain/Empty 都算）时刷新失败」只经 `host.ShowMsg(Error)` 发页面消息条，内容不动；
  无内容失败进 `Failed`；进入 L2 时 `Box.StartBringIntoView()` 把分区滚入视口；`CaptureState`/`Init` 回放
  `(DomainKey, ExpandedEntityName)`——DomainKey 仍存在直接进 L2（不滚动、不当作用户点击）、否则留 L1。
- **§6.4 域间依赖图**：分层网格 + 侧端口正交路由（走廊干线 + 行间通道子车道）全部按设计步骤 1–11 移植；
  车道自适应 `G′ = CORRIDOR_MIN + LANE_PITCH×max(0, maxLanes−1)` 最多 6 轮；连线恒 3 个矢量元素（实线 Path +
  虚线 Path + 箭头 Path，`PathGeometry` 每边一个 Figure）；节点 `DomNodeText` 共享 Id、可访问名 = 去括号域名。
- **§6.6 对象关系图**：聚合根 = 首个 aggregate（无则首对象）；按名找宿主取第一个同名对象（对齐 `objects.find`）；
  深度沿宿主链上溯、成环把被重访对象改挂聚合根（深度 1、边从聚合根出发标签仍 1:N）；每条边只跨相邻两列；
  标签右缘距目标左缘 8、最大宽 150、块底色 = 图框底色；`relation` 瘦身不截 16 字（150 宽 + 省略号承担）。
- **§6.7 鱼骨**：一行放不下分带（列宽 150–260、箭头格 40、带内 Grid 五行 R0–R4、脊柱线最先声明在 R1–R3 拉伸、
  肋卡堆间距 6 左右内边距 8、段标签按列有无肋卡显隐）；`col` 负数按 0、≥n 收拢末列（探针实测越界肋卡仍按名可寻）；
  下排 `cat` 三色；图例固定四项。
- **§6.8 实体卡**：`type=aggregate` 全部对象（无则首对象）；可展开 = 关系/条件/下属之一；整卡 Button、折叠箭头
  `\uE70D/\uE70E`、表名芯片；展开区虚线分隔 + 关系/下属（类型灰字括号）/条件行，行标签 `DomEntLabelText`；
  主干卡点击 `StartBringIntoView(VerticalAlignmentRatio=0.5)` 定位第一张同名实体卡。
- **§6.9 色彩**：调色板按 `ActualTheme` 取值；`ActualThemeChanged` → 全量重画（分区卸载退订）；主题画刷只用
  设计 §6.9 白名单键。**硬编码色豁免登记表**见 §4.9（含换算后的 hex）。
- **§6.13 性能**：布局计算 `Task.Run` + 请求序号（依赖图/对象图各一序号），算完回 UI 线程把元素建好再一次加入
  Canvas；宽度变化去抖 150ms 重排（首帧 ActualWidth=0 不画等 SizeChanged）；集合全部有界；对象图 55 对象切域
  实测 75–97ms 上屏（§6.13 第 5 条的目标值给出实施实测，仍非逐帧性能实证）。
- **文案**：49 键 zh/en 成对（§4.1 42 个搬运键 + §4.3 7 个新增键）；`Common.Loading` 复用不新增（§4.2）。

## 4. 与设计的出入及理由（全部如实登记）

1. **`FillRepeater` 宿主重建模式取代「ItemsRepeater 复用 + 重赋 ItemsSource」**（设计 §6.14 的容器 Id 全保留）。
   UIElement 条目 + NonVirtualizing 布局的 ItemsRepeater 重赋 `ItemsSource` 在 WinAppSDK 1.8 上
   AccessViolation（§5.2 实证，`ItemsSource = null` 先行也崩）。修法：清空宿主面板、整体换新 Repeater、对每个
   实例只赋一次条目；容器 Id（`DomLayerList`/`DomSwitchBar`/`DomEntList`/`DomLegendBar`/`DomRelBar`/
   `DomObjectLegendBar`/`DomFishboneLegendBar`）挂在当前实例上，UIA 树里同一时刻只有一个，断言口径不变。
   钻取/切域/实体卡展开会重建自身所在容器的交互，重建推迟到 `DispatcherQueue.TryEnqueue` 下一拍
   （不在自身 Click 处理器栈里摘元素）。受影响的声明式面：XAML 里六处条目容器改为宿主
   `AutomationStackPanel`（`LayerHost`/`SwitchHost`/`EntHost`/`DepLegendHost`/`ObjLegendHost`/`FishLegendHost`/`RelHost`），
   Id 由代码侧建 Repeater 时赋。数据条目 + 模板（芯片行，P1/P2 先例）与 UIElement 条目 + 虚拟化 StackLayout
   （MarkdownView，P3 先例）的重赋不受影响，未改。
2. **层间通道的几何摆位口径**（设计给层框高公式、未给逐段定位）：实施取「通道区紧跟行下缘；同层行间先
   ROW_GAP 后通道、层框末行先通道后框底内距（通道线不穿框边）」，车道线 y = 通道顶 + 3 + SUB_PITCH·s。
   因此画布高度与设计原型的数值不同（§7.1 夹具 W=900：原型 900×796、本实现 900×700）——常量一致、I1–I7 全过
   （§12.4 明示「常量可微调，不变量不能破」）。
3. **I5 的口径与几何残余**（A15/A40 真机项）：设计的 I5 按走廊**下标区间**表述（同通道同子车道互不相交）。
   几何上，两条触及同一节点行、y 区间重叠的边共享一条走廊时，车道必须分开两条竖直段（I4），其水平引线随之在
   该走廊内重叠 ≤ 车道散布宽（G−2·LANE_INSET，约 12–16px）；这是本布线方案的固有近似，区间口径下不变量成立。
   自查按「重叠必须完全落在某一条走廊内部」的几何代理判定全过；A15/A40 的实线虚线是否可分留真机目检。
4. **对象图画布宽 = 设计 §6.6 第 4 步公式，不按宿主宽收缩**：深度 ≥2 的对象图（宽 = 24 + (d+1)·236 + d·168）
   会超出典型宿主宽、超出部分被页面裁切（横向滚动已按 README 约定禁用）。§6.12 的「两张画布宽恒 ≤ 宿主宽」
   对依赖图成立（第 1–2 步保证）、对深链对象图不成立——设计原型「300 对象 664 宽」恰好全是深度 1 的星形，
   未暴露此边界；真实载荷（订单受理/支付结算/大仓域）深度均 ≤1（664 宽）。如需支持深链，属设计变更
   （缩列距/换行/Win2D），未擅自做。
5. **实体卡「不可展开」不置 IsEnabled=false**：禁用态会让卡片整体 55% 变灰且 Tab 跳过，观感与键盘路径都偏离
   设计（A27「没有箭头的卡点了没反应」、A37 焦点可达实体卡）。点击处理里对不可展开卡直接返回，视觉无差异。
6. **域区块（ctx-region）左 3 宽域色的实现**：`Border BorderThickness="3,1,1,1"` + 代码侧赋域色画刷——Border
   无法逐边异色，其余三边的 1px 是域色而非设计引用的 Vue 灰描边（`styles.css:536`）。左 3 宽域色逐字落地；
   整框一色 vs 左彩右灰的观感偏差留真机 A17 目检。说明条（Vue 无其它边框）则用 `BorderThickness="3,0,0,0"`
   逐字落地、无此问题。
7. **鱼骨带间距 10**（设计未定）；图例条目间距按 §6.3/§6.6/§6.7 的三项外边距值落地；图例条居中。
8. **§6.14 的 53 个 Id 全部实存**，另加一个设计外的容器 Id `DomRelRow`（关联行容器，给人读/日志用，
   冒烟口径不依赖它）。样式键 `DomDomainBtnStyle`/`DomSwitchBtnStyle`/`DomStageBtnStyle`/`DomEntNameStyle`/
   `DomColoredButtonTemplate` 为分区私有资源（设计说了 `DomDomainBtnStyle`/`DomStageBtnStyle`；切域钮与实体卡名
   沿同一命名法补了两个，模板是三层模板的分区版——悬停覆盖层白色 14%，§6.3）。
9. **`Domains.RibTip`/`RibTipNoDesc` 的占位符序**：zh 值按设计 §4.3（`{n1}——{n2}（{n3}）`，n1=名称、n2=说明、
   n3=编码）逐字；en 补译同序。
10. **换算函数舍入**：`HueOf` 用 `MidpointRounding.AwayFromZero` 对齐 JS `Math.round`（262.5→263；C# 缺省
    ToEven 会得 262，与 Vue 色相错 1 度）。

### 4.9 硬编码色豁免登记表（§6.9 原样抄录 + 换算结果）

换算函数 = `DomainsPalette.HslHex`（逐函数平移 `DomainsSection.vue:19-27`）；域色相 = `(210 + i×137.5) mod 360`
四舍五入（i = 域序，随数据——下表给出冒烟夹具 7 域的实算值）；层色相 = 层名关键字（核心 217 / 支撑 262 /
基础数据 175 / 通用 35 / 其余 215）。固定 hex 直接按设计 §6.6/§6.9。

| 角色 | 深色主题 | 浅色主题 | 用在哪 |
|------|----------|----------|--------|
| 域卡底（H,S45 L32 / H,S50 L40） | 见下「域色相」行 | 同左 | L1 域卡、切域钮当前态、依赖图节点 |
| 域色（H,S45 L55 / H,S50 L34） | 同上 | 同上 | 悬停描边（模板层）、切域钮竖条、域名（L2 域头）、域区块左边条 |
| 选中域卡描边 | `#ffffff` | `#ffffff` | 上一次进入过的域卡 2 宽描边 |
| 层框底（H,S26 L15 / H,S55 L96） | 见下「层色相」行 | 同左 | L1 层框 |
| 层框描边 2 宽（H,S26 L38 / H,S55 L78） | 同上 | 同上 | L1 层框 |
| 层头徽标底（H,S55 L42） | 同上 | 同深色 | L1 层头、依赖图层头徽标 |
| 图例层色点（H,S55 L45） | 同上 | 同深色 | L1 图例 |
| 彩底上的文字 | `#ffffff` | `#ffffff` | 上述彩底上的字（含透明度变体 0.72/0.78/0.8/0.85） |
| 聚合根节点 | 底 `#2563eb`、描边 `#60a5fa`（亮 `#1d4ed8`） | 同左 | 对象图、图例 |
| 实体节点 | 底 `#0f2a1a`、描边 `#16a34a`、字 `#bbf7d0`（亮：`#f0fdf4`/`#16a34a`/`#14532d`） | 同左 | 对象图、图例 |
| 子实体节点 | 底 `#1e1636`、描边 `#7c3aed`、字 `#ddd6fe`（亮：`#f5f3ff`/`#7c3aed`/`#3b0764`） | 同左 | 对象图、图例 |
| 主干卡渐变 | `#2563eb` → `#1d4ed8`（左上到右下） | 同深色 | 鱼骨主干卡 |
| 上排肋卡 | `#f59e0b` | 同深色 | 鱼骨上排、图例 |
| 下排肋卡 | base `#0d9488`、platform `#d97706`、其余 `#7c3aed` | 同深色 | 鱼骨下排、图例 |

层色相换算（五类各一条）：

| 层 | 层框底 暗/亮 | 层框描边 暗/亮 | 徽标/图例点 |
|----|--------------|----------------|-------------|
| 核心 217 | `#1c2430` / `#eff3fa` | `#485b7a` / `#a8c0e6` | `#305da6` / `#3464b2` |
| 支撑 262 | `#241c30` / `#f3effa` | `#5a487a` / `#bfa8e6` | `#5b30a6` / `#6234b2` |
| 基础数据 175 | `#1c302f` / `#effaf9` | `#487a76` / `#a8e6e1` | `#30a69c` / `#34b2a7` |
| 通用 35 | `#30281c` / `#faf6ef` | `#7a6548` / `#e6cca8` | `#a67530` / `#b27d34` |
| 其余 215 | `#1c2530` / `#eff4fa` | `#485d7a` / `#a8c2e6` | `#3061a6` / `#3468b2` |

域色相换算（冒烟夹具 7 域 i=0..6，域卡底 暗/亮 ／ 域色 暗/亮）：
i=0 H210 `#2d5276`/`#336699` ／ `#598cc0`/`#2b5782`；i=1 H348 `#762d3c`/`#993347` ／ `#c0596d`/`#822b3d`；
i=2 H125 `#2d7633`/`#33993c` ／ `#59c061`/`#2b8233`；i=3 H263 `#492d76`/`#5a3399` ／ `#8059c0`/`#4d2b82`；
i=4 H40 `#765e2d`/`#997733` ／ `#c09d59`/`#82652b`；i=5 H178 `#2d7674`/`#339996` ／ `#59c0bc`/`#2b827f`；
i=6 H315 `#762d64`/`#993380` ／ `#c059a6`/`#822b6c`。

（其余一切颜色取主题画刷，只用设计 §6.9 白名单键；`SystemFillColorSuccessForegroundBrush` 等五个 1.8 不存在的键
未引用。）

## 5. 实施期修正的根因（按发现先后）

### 5.1 走廊车道 x 定位错序（不变量自查抓获）

- **现象**：§12.4 式自查首轮在冒烟夹具/压力夹具上报 I4/I5 大面积「相交且非同源」。
- **根因**：车道 x 在「每条竖直段分配车道时」按**当时**的车道数计算——走廊里先分配的段拿到「单道取中线」的 x，
  后来道数变多后同一车道内的段按多道散布定位，同车道内 x 不一致，几何上假性相交（真缺陷：两条同车道竖直段
  画在不同 x 上，I4 的「同车道同 x」前提被破坏）。
- **修法**：两阶段——先对每条走廊全部竖直段完成车道分配，再按最终道数统一计算车道 x（`DepGraphLayout.Compute`
  的车道段）。修正后自查全过（I4 严格几何判定 + I5 按设计区间口径的几何代理判定，§4.3）。

### 5.2 UIElement 条目的 ItemsRepeater 重赋 ItemsSource = AccessViolation（SDK 级坑）

- **现象**：隔离实例首轮探针两处进程级崩溃——① 切到 L2 后 150ms 的宽度重排 tick 里 `RenderFishbone` 重赋
  `FishboneLegendBar.ItemsSource`；② 实体卡展开 `RenderEnts` 重赋 `EntList.ItemsSource`。栈顶
  `IItemsRepeaterMethods.set_ItemsSource` → `System.AccessViolationException`，`UnhandledException` 处理器
  记日志后界面停摆。`ItemsSource = null` 先行也崩；`ItemsSourceView` 数据条目（芯片行）与 UIElement 条目 +
  虚拟化 StackLayout（MarkdownView）重赋在同实例上正常。
- **根因（推断，与 P2 §5.9 回收池家族同源）**：WinAppSDK 1.8 的 ItemsRepeater 对「UIElement 直挂条目 +
  NonVirtualizingLayout（WrapLayout/AdaptiveGridLayout）」的重赋路径在 native 层释放/重挂旧元素时读写悬垂
  引用；本工程此前所有 Repeater 重赋要么走数据条目 + 模板、要么走虚拟化布局，唯独这组组合从未用过。
- **修法**：`FillRepeater` 宿主重建（§4.1）；重建型交互（钻取/切域/展开）经 `DispatcherQueue.TryEnqueue`
  推迟一拍。修正后探针两轮 32 项全过、无崩溃。
- **沉淀**：README「布局约定」新增两条（宿主重建模式 + 事件栈内不摘自身容器）。

### 5.3 `Line` 回填 X2 造成布局环

- **现象**：展开实体卡后诊断日志出现 `未处理异常（继续运行）: Layout cycle detected. Layout could not complete.`
  （异常被壳兜底吞掉、展开区不渲染——第二轮探针「展开后 DomEntLabelText 0 个」的真身）。
- **根因**：虚线分隔用 `Line` + `SizeChanged` 回填 `X2 = 容器宽`——X2 改变 Line 的期望宽，期望宽又参与容器
  测宽，形成「X2 → 期望宽 → 容器宽 → X2」的测排环。
- **修法**：`Stretch = Stretch.Fill` + 固定 `Height = 1`（几何随元素宽缩放，量测不依赖 X2，环消失）；虚线
  `StrokeDashArray="4 3"` 在 Fill 缩放下随宽度等比拉伸，观感等效。

### 5.4 探针自身的两处（非产品）

- 手编 `doc-center.json` 的占位符替换丢了 `[SPINE]`/`[OBJECTS]` 的方括号（JSON 非法，服务端拒读）→ 探针修；
- funcview 回读计数取错 JSON 层级（`domains` 在 `result` 下）→ 探针修。均无产品影响，如实记录。

## 6. AutomationId 清单（供冒烟工程师用；设计 §6.14 的 53 个 + 1 个设计外）

### 6.1 实存清单（按区）

- **分区壳（P2 契约件）**：`DomSection`、`DomTitle`、`DomRefreshBtn`、`DomState`、`DomStateText`、
  `DomStateSubText`（`StatePanel` 副文本，P2 惯例）
- **L1**：`DomCrumbBar`（L1 实例，可访问名 = `Domains.CrumbLabel`）、`DomCrumbCurrentText`、`DomOverviewInfoText`、
  `DomArchBox`、`DomOverviewTitle`、`DomLayerList`、`DomLayerSection`（每层条目根，可访问名 = 层名）、
  `DomLayerBox`、`DomLayerHead`、`DomLayerCountText`、`DomDomainList`、`DomDomainBtn`（每卡，可访问名 = 域名）、
  `DomDepGraphTitle`、`DomDepGraphBox`、`DomDepHintText`、`DomLegendBar`
- **L2 头部**：`DomCrumbBar`（L2 实例）、`DomCrumbOverviewLink`、`DomCrumbCurrentText`、`DomBackBtn`、
  `DomSwitchBar`、`DomSwitchBtn`（每钮，可访问名 = 域名）、`DomPageNavBar`、`DomPageNavObjectsBtn`、
  `DomPageNavFishboneBtn`、`DomPageNavEntsBtn`、`DomCtxNameText`、`DomCtxLayerText`、`DomCtxDutyText`、
  `DomRelLabelText`、`DomRelBar`
- **面板 A**：`DomObjectsBox`、`DomObjectsTitle`、`DomObjectsSubText`、`DomObjectGraphBox`、
  `DomObjectLegendBar`、`DomObjectNoteText`
- **面板 B**：`DomFishboneBox`、`DomFishboneTitle`、`DomFishboneSubText`、`DomFishboneGrid`（每带一个）、
  `DomStageBtn`（每卡，可访问名 = 主线名）、`DomRibBox`（每卡，可访问名 = 肋名）、`DomFishboneLegendBar`
- **实体卡**：`DomEntCountText`、`DomEntList`、`DomEntBtn`（每卡，可访问名 = 对象名）、`DomEntDetailBox`、
  `DomEntLabelText`（展开区每个行标签一个）
- **两张图共用**：`DomNodeText`（每个节点标题；共享 Id，可访问名区分——依赖图 = 去括号域名、对象图 = 对象名）
- **设计外**：`DomRelRow`（关联行容器；容器类 Id，供日志，断言不必用）

### 6.2 什么时候在树里、什么时候不在（写「上屏/消失」断言前先看）

- 折叠子树整块不在树（README 既定）：L1↔L2 互斥——`DomOverviewTitle`/`DomDepGraphTitle`/层框全部在
  `L1Root` 下，`DomCtxNameText`/`DomSwitchBtn`/面板/实体卡在 `L2Root` 下，切级即整块消失/出现（探针已验）。
- `DomState`/`DomStateText`/`DomStateSubText` 只在加载/空/失败/不可读态出现；拿到数据整块收起。
- **`DomLayerList` 用 StackLayout（虚拟化布局）**：视口外的层条目不实体化、不在 UIA 树（P2 历史行同款，
  21-impl-p2.md §11.3）。L1 层框从上往下排，断言末层域卡（如「极简域」）前先把分区滚进视口（点锚点胶囊或
  页滚）；依赖图的节点在 Canvas 上、全部实体化不受此影响。
- `FillRepeater` 容器：同一时刻每个 Id 只有一个实例；重渲染后旧 Repeater 实例整体出树、新实例带同一 Id 入树
  ——「消失」断言照常成立。
- **展开/收起是「下一拍」生效**（`DispatcherQueue.TryEnqueue`）：`Invoke` 实体卡后等 ≥200ms 再断言
  `DomEntLabelText`（探针等 5s 稳过）。
- `DomFishboneGrid` 个数随宽度分带变化（大仓域 13 主线在典型宽度为多带），按 Id 计数要考虑带数。
- `DomRelRow`/`DomRelBar`/`DomRelLabelText` 仅 `related` 非空显示；`DomCtxDutyText` 仅 `description` 非空；
  `DomObjectsBox`/`DomFishboneBox`/`DomEntCountText`/页面导航条按对应面板是否存在显隐（设计 §6.5）。
- `DomRefreshBtn` 的 `IsEnabled` 可读（不可读态 false、刷新中 false 且文字 = `Domains.Refreshing`）。
- tooltip（`Domains.NodeTip`/`SwitchTo`/`RibTip`/`LocateEnt`/`RefreshTip`/表名）不经 UIA HelpText 暴露
  （P2 既定），悬停提示归真机清单。

### 6.3 UIA 实测形态（本轮探针补充）

- 探针实测可直接命中的元素（均按 Id 或「Id+Name」）：`DomTitle`/`DomOverviewTitle`/`DomNodeText`（计数与按名）/
  `DomCtxNameText`/`DomEntCountText`/`DomObjectsSubText`/`DomRelLabelText`/`DomEntLabelText`（计数与按名）/
  `DomDomainBtn`+Name/`DomSwitchBtn`+Name/`DomEntBtn`+Name/`DomStageBtn`+Name/`DomBackBtn`/`DomOverviewInfoText`/
  `DomDepGraphTitle`/`DomDepHintText`/`DomStateText`。
- 探针实测的数字（§7.1 夹具，zh）：L1 `DomNodeText` 7 个；订单受理对象图 5 个、`DomStageBtn` 4 个、
  `DomEntCountText` = 聚合根（2）、展开 Order 后 `DomEntLabelText` 2 个（下属/条件）；大仓域对象图 55 个、
  `DomStageBtn` 13 个、聚合根（5）；越界 col=9 的肋卡收拢末列后按名可寻。

## 7. 隔离实例验证清单

### 7.1 已验证（自建 FlaUI 探针 32 项，两轮全绿；夹具全部经真实端点 + 手编数据文件，落在隔离目录）

夹具：注册随发 `engine-root`（未激活）+ 向导孵化 `p4dom`（`stacks:["node-nestjs-mongo"]`，孵化即激活，
`report.status=activated`）+ `p4oops`（同栈孵化后手写 `{"names-map":{},"module-docs":"oops"}`）；
`p4dom` 写入设计 §7.1 的完整手编文档（7 域 5 层、订单受理 rich、大仓域 55 对象 13 主线）。写盘只落在
`%LOCALAPPDATA%/Temp/p4-impl/work/parent/p4dom`（隔离项目副本）。

- 服务端直证：`GET .../funcview` → `result.domains` 7 键；p4oops 的 `result` 为字符串（弱契约直证）。
- 向导三步走通（沿用 P1 驱动手法）。
- L1：`DomTitle`=领域视图；`DomOverviewTitle`=领域全景 · 7 个领域 · 5 层；依赖图 `DomNodeText` 恰好 7 个；
  说明条、依赖图标题/提示上屏（8 条边 → 图块显示）；域卡「订单受理」按 Id+Name 命中。
- 钻取：`DomCtxNameText`=订单受理；`DomOverviewTitle` 从树里消失。
- 面板 A：对象图 `DomNodeText` 恰好 5 个。
- 面板 B：`DomStageBtn` 恰好 4 个；越界 col=9 肋卡收拢末列后按名可寻。
- 实体卡：`DomEntCountText`=聚合根（2）；展开 Order → `DomEntLabelText` 恰好 2 个（下属/条件）；再点 →
  展开区从树里消失（README「关掉类交互」的反向断言）。
- 关联行：`DomRelLabelText`=关联。
- 切域：`DomSwitchBtn`「大仓域」→ `DomCtxNameText`=大仓域（75–97ms）；对象图 55 个；`DomStageBtn` 13 个；
  `DomEntCountText`=聚合根（5）；`DomObjectsSubText`=大仓压测域（空前缀 0 表只有一段）。
- 返回：`DomBackBtn` → `DomOverviewTitle` 回归、`DomCtxNameText` 消失。
- 空态：未激活项目（smoke-root）→ `DomStateText` 以「项目未激活」开头（NoDocsInactive）；垃圾契约（p4oops，
  已激活）→ 以「该项目还没有设计文档」开头（NoDocsActive）。
- 进程健康：两轮探针后应用诊断日志零异常行（仅解析器对 p4oops 的设计内形状告警一条）。

### 7.2 没有验证的（如实）

- S01–S21 断言与 RV1–RV4 反向验证（§11 冒烟工程师）。
- 激活签名变化的**界面侧**静默重取（A41）：VM 逻辑有（签名比对 + 静默重取 + 选择保持），探针没走激活分区。
- 503 失败态与「已有内容时刷新失败→消息条」分支：S21 的可构造面（引擎失效四步）留给冒烟；「首次加载就 503」
  构造不出来（R-P4-2）。分流代码与 P2/P3 同源（`FailureText` 同族、`Domains.EngineDown`/`LoadFailed` 键已验）。
- 英文界面（en 值逐字搬运 + 串表键集校验护航，未实跑）；明暗主题切换重画（A33，代码挂了
  `ActualThemeChanged`，未实跑）。
- 真实滚轮/键盘（A37/A38）、`StartBringIntoView` 定位实体卡（S10 的真点击支）、页面导航条滚动（S20）、
  锚点胶囊滚动（S19/S20，胶囊由 P2 生成、目标是 `Box.TitleElement`）。
- funcview 的服务端写副作用（A36：激活且无 doc-center.json 的项目首次进详情会写项目仓）未观察——探针的
  项目都先放了手编文件或未激活；服务端行为与 Vue 一致（设计 §5.1 如实呈现，客户端不做规避）。
- 窗口宽度重排（A32/A40）：去抖重排代码路径在（探针里 L2 进入后的 150ms tick 走过一次重分带），无真实拖宽验证。

## 8. 留给真机验收的项

设计 §8 的 43 条照旧（其中配色观感 A11/A13/A21–A22/A33、连线不穿与分道 A15/A40、大仓耗时 A31、窗口重排
A32、键盘滚轮 A37/A38、激活自动重取 A39/A41、S20/S21 退路 A02/A43 为 UIA 不覆盖项）。另加：

- 域区块整框域色 vs 左彩右灰（§4.6）——A17 时顺带看。
- 对象图深度 ≥2 的域（真实数据未见过）画布可能超宽被裁（§4.4）——遇到再议。
- L1 层框域卡行左对齐换行（§6.3，探针量过铺满，观感留目检）。

## 9. 后端变更

**无。** `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/cli
engine/gui/src-tauri` 零条目（本轮实跑核对）。`funcview` 的写副作用按设计如实呈现，客户端未做规避。

## 10. 给主会话的观察（未改，请判断）

- **需拍板项的默认值已采用**：R-P4-6 图表类别色豁免（登记表 §4.9）、R-P4-7 图框不限高、R-P4-8 页内导航条、
  R-P4-17 冒烟夹具数据文件解读（「状态不伪造」；探针与冒烟都靠手编 `doc-center.json` 供数据）。
- **R-P4-18 部分探明**：`AutomationStackPanel`/`AutomationGrid` 宿主 + `FillRepeater` 建的 Repeater 都在 UIA
  树里（探针全程按 Id 命中）；普通 `Border` 挂 Id 不进树沿用 P2 结论（本轮未再验，断言口径未依赖容器）。
- **R-P4-19 两项**（滚出视口的元素能否 Invoke、InfoBar 消息文本是否暴露）仍未验证，S20/S21 的退路按设计。
- 串表增量 265 → 314（+49）；P6 表 B-1 B9 届时把 `Domains.ChildTypeParens` 并入 `Common.Paren`（设计附录
  已记，本轮保留不动）。
- 宽度重排的去抖 tick 在「有内容且 State=Domain」时重分带鱼骨、不重排对象图（列宽固定）——若真机 A32 发现
  窗口拖窄后对象图需要跟随（当前是裁切），按 §4.4 登记的边界处理。

## 10A. 门禁复跑（2026-12-11，实现者）：失败项全部来自 P5 在途代码，P4 侧零错误

P4 冒烟工程师全绿（§11.2：build 0 警 0 错、smoke-ui exit 0、314 键成对）之后的门禁复跑 `dotnet build
engine/gui-winui -c Release` 失败。逐份构建快照核对（本会话同轮内七次构建、错误集每次都不同）：

- **P4 的全部文件在每一份快照里零错误**（没有任何一条错误指向 P4 本轮新增/改动的文件）。
- 失败项全部指向第五期的在途文件（`StacksViewModel.cs` / `IncubateWizardViewModel.cs` / `EngineApi.Stacks.cs` /
  `StacksPage.xaml.cs` / `StackWizardDialog.xaml.cs` / `StackDetailPage.xaml.cs` / `FileViewPane.xaml.cs` 新增成员 /
  `MainWindow.xaml.cs` 待加成员）——第五期实施会话正在同一工作树并行落码，两次构建之间错误集持续变化；
  `StackWizardDialog.CreatedStackName/CreatedNotice` 在两次构建之间由 P5 自己落地（非本会话所改）。

本轮已修的四处机械性编译错（P5 文件，修完即被后续构建验证通过）：

1. `StacksViewModel.cs` 缺 `using Microsoft.UI.Xaml;`（`Visibility`）；
2. `IncubateWizardViewModel.cs` 缺 `using Microsoft.UI.Xaml.Controls;`（`InfoBarSeverity`）与
   `using System.Text.Json;`（`JsonValueKind`）；
3. `S` 助手只定义在 `StacksViewModel` 里，`StackCardVm` 的九个调用点跨同类不可见（CS0103）——按工程惯例
   （StatePanel/FailureText/PageBase 每类型自带私有 S）给 `StackCardVm` 补了一份私有实现；
4. `EngineApi.Stacks.cs` RunWizardAsync 里三元 `… ? rep.Clone() : null` 赋给 `var` 推不出共同类型（CS0173）——
   局部显式标 `JsonElement?`（`ActivateAsync` 的返回位置有目标类型所以同形合法）。

**未修、留给 P5 的**（都是其设计文档指派给第五期的在途交付，不是漏改：本会话若代写，与正在落码的 P5 会话
产生重复定义/语义分叉的竞态——上面四处是「缺一行」性质的过漏，下面四处是要按 14-design-p5.md 的语义
实现的成员）：

- `MainWindow.NavigateToStack`（14-design-p5.md :66「改 MainWindow.xaml.cs」/:130 给了确切写法）；
- `NavigationRegistry.StacksTag/StackDetailTag` 两条登记（:38「P5 只加两条登记」）；
- `StacksViewModel.BuildChips` 的归属（`StackDetailPage` 引用它，现落在 `StackCardVm` 私有段）；
- `FileViewPane.ScrollContentToTop`（P5 按 D-WN-16 新加的可选成员）用了 `ScrollView` 上不存在的
  `ChangeView`（那是旧 `ScrollViewer` 的 API）。

**结论（已闭环）**：等待期间第五期会话自行收敛——`NavigateToStack`/`NavigationRegistry.StacksTag`/
`StacksViewModel.BuildChips` 归属、`FileViewPane.ScrollContentToTop` 的滚动 API 等在途成员全部由 P5 落完，
门禁在随后的三连构建里转绿并稳定：`dotnet build engine/gui-winui -c Release --nologo -v q` →
**0 个警告 0 个错误**（连续两次）；`node engine/gui-winui/tools/check-res-keys.mjs` →
**435 键成对，exit 0**（314 = P4 交付时的计数，+121 为 P5 之后入表的键；本会话四处修复零串表改动）。
本会话自始至终未代写第五期的设计指派成员；§11 冒烟工程师的 S 段与反向验证在其全绿运行中未受影响。

**AutomationId 清单**：本轮四处修复均未新增/改动任何 AutomationId 或界面元素，§6 清单不变（P5 文件的
AutomationId 归 P5 的实施记录登记）。

## 11. 冒烟与反向验证（冒烟工程师补，2026-12-11）

### 11.1 交付了什么

- **S01–S21 全部 21 行入 `tools/smoke-ui/Program.cs`**（第四期 S 段，接在 P3 段之后；头注断言面清单与收尾文案同步）。期望值全部运行时读串表、代入占位符，零硬编码文案；「上屏」= 元素在树上且文本正确，「消失」= `WaitGone` 双确认（README 冒烟边界）。断言面按设计 §7.2 逐条落：L1 全景（标题代入 7/5、说明条、七张域卡与副标、层计数、4 连接符、依赖图标题/提示、`DomNodeText` 恰好 7、图例）→ 钻取订单受理（面包屑/返回钮/面包屑链接、切域条 7、页面导航条 3、关联行、**L1 两标题从树里消失**）→ 面板 A（副标三段代入、五对象名、三类型名、无边说明不在）→ 面板 B（八张肋卡名含 col=9 越界收拢末列那张、四类图例名）→ 聚合根（2）与未展开无 `DomEntLabelText` → 主干卡定位实体卡进视口（S10，窗口矩形容差 2px）→ 实体卡展开（2 个行标签 + 条件/下属 + 卡内 OrderItem 文本）与收起（**原元素从树里消失**）→ 切域大仓域（55 节点、聚合根（5）、空前缀副标一段、13 主干）→ 返回全景（**L2 原元素消失 + L1 回归**）→ 极简域（默认层、面板与导航条全不在、无节点）→ 空态三路（垃圾契约已激活/未激活/仅栈激活后）→ 不可读行（卡名=root、Unreadable、刷新钮禁用）→ 胶囊「领域」（恰好 1 枚、同行最靠左、缺键判失败）→ 页面导航滚进实体区 + 胶囊滚回分区标题（S20 两半实跑）→ 引擎失效四步后有内容刷新（内容不动、消息条短句、回读 503、复原 200）。
- 夹具 = 设计 §7.1 原样：四个经 `POST /api/projects/wizard` 孵化的项目——p4dom（vue3-engine 栈孵化即激活 + 手编 7 域 5 层 `doc-center.json`，大仓域 55 对象 13 主线按规则生成）、p4oops（同栈孵化 + `module-docs:"oops"`）、p4idle（零栈孵化，S17 经仅栈激活端点激活）、p4lost（同栈孵化，S18 目录改名移走）；S02 用 `JsonNode.DeepEquals` 直证 funcview 逐字回读。写盘只落在隔离 TEMP 的项目副本（R-P4-17 按「伪造的是状态、不是数据文件」的解读落地）。孵化即激活前提在发布闭包上复跑成立（R-P4-3 的复跑点，S01 断言）。
- 驱动新增 **`--p4only`**（反向验证专用：预写隔离 settings.json onboarded=true 跳过 A–N 与 P3 直跑 S，夹具全部自行孵化）——`--p3only` 同款。
- `DomLayerList` 是虚拟化 StackLayout（§6.2）：层条目断言先试把冒烟实例窗口加高（`SetWindowPos`；全量跑时 `_mainHwnd` 已由 P2 段就绪、生效；`--p4only` 下句柄为零自动跳过），窗口不够高时按锚点（`DomDepHintText`/`DomOverviewInfoText` 的 `ScrollIntoView`）分趟合并（`L1Facts`）。**两种窗口形态都全绿**（全量跑加高窗口 21/21；`--p4only` 缺省窗口 21/21——分趟兜底也验到了）。
- R-P4-19 的两个「未验证」本轮都有实证（S20/S21 未降级）：①**滚出视口的元素能被驱动 Invoke**（S20 胶囊在视口外 Invoke 生效、`DomTitle` 滚回窗内）；②**InfoBar.Message 的文本以文本元素暴露**（`Text#Message`，P2/P3 既知形态）——S21 的消息断言按设计口径全量断言。

### 11.2 跑过什么（命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 全量门禁 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47794` | **exit 0**（脚本自发布独立目录+隔离 HOME/TEMP；终行「smoke-ui 通过：…+ 领域视图（…）全部成立」；S 段尾行 `[info] S 段结束：21 行，过 21，败 0`；0 个 [FAIL]）。门禁复跑在 J-5 翻车一次（§11.3 末段），驱动修后复跑再次 **exit=0 且逐段全绿：I–N 49/49、P3 27/27、S 21/21，0 个 [FAIL]** |
| 反向验证/迭代 | `"C:/Program Files/dotnet/dotnet.exe" run --project engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release --no-build -- --exe <publish>\EngineGuiWinUI.exe --port 47794 --mutex Global\engine-gui-winui-smoke-ui --home <隔离home> --tmp <隔离tmp> --strings engine/gui-winui/Strings --p4only` | 各 RV 与首跑迭代的输出见 §11.3–§11.5（临时发布目录都在 `%LOCALAPPDATA%/Temp/` 下，端口 47794 在自用区间） |
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | `0 个警告 0 个错误`（终版代码复跑） |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | `串表键集一致: 314 键成对（zh-CN = en-US，无空值）`，exit 0（本轮零串表改动） |

### 11.3 首跑迭代与门禁复跑修正（抓到的驱动假设错误，如实记录）

首跑 16/21。五个失败里四个是驱动自身的假设错（修驱动、不改产品），一个是真缺陷（§11.4-2）：

1. S05 依赖图节点 0 个：图是 `Task.Run` 算完布局再一次铺上 Canvas（首帧宽 0 不画、等 SizeChanged），断言跑在铺出之前——改为等 `DomNodeText` 计数到 7 再数；
2. S11 拿 `DomEntDetailBox` 当断言对象：普通 `StackPanel` 无自动化对等项不进 UIA 树（README 布局约定既知，§10 R-P4-19 也预告过容器不可依赖）——「展开区在档/消失」改落在展开区里确凿可见的文本（实体卡内容里的「OrderItem…」值文本）；
3. S14 的 `DomCtxLayerText` 首读抛「Name 属性不支持」：读得太早——改 `WaitName` 等值（值恒为空的真缺陷见 §11.4-2）；
4. S18 卡片可访问名读在刷新重投影之前（列表刷新是异步的，`WaitFor` 找到的是旧卡）——改为等卡名变成 root；
5. （另有一次 S03 偶发「回不到列表」：列表页不自动轮询，夹具经端点注册后要点刷新钮才出卡片——S03 的设计步骤本来就以点刷新开头，改为「GoList 失败就点刷新再等」，之后三轮稳定。）

**门禁复跑又抓到一处（J-5，第二期段，驱动侧修）**：全量门禁复跑失败一次在 `[J-5] 首行三段文本 实际=[]`（同行的「回读首条是 wizard」是过的——服务端数据正常，UI 侧历史行还没带出文本）。P4 把详情页高了一大截（领域分区 L1 ≈ 1.7k 逻辑像素），历史分区离首屏更远，首期裸读历史首行的写法（`AssertHistoryFirst` 读 `HistoryList` 首行不带任何等待）抢不赢「历史请求往返 + 行实体化」两段延迟，时快时慢。修法（纯驱动健壮性，期望值不变、产品零改动）：先「等首行带着文本出现」（`WaitUntil` 10s，子条件独立列失败项），超时如实报错并附当时行数；J-6 复用同一就绪状态。修后全量门禁复跑 **exit=0、零 [FAIL]：I–N 49/49、P3 27/27、S 21/21**（`smoke-ui.ps1 -Port 47794`，命令同 §11.2）。反向验证说明：这一处是等待补强、不是新增产品断言，期望值与断言口径均未变，无产品侧失败模式可供破坏，故不做破坏式反向验证（与设计 §7.3「新断言」的反向验证要求不冲突）。

### 11.4 冒烟抓到并修复的两处实现与设计出入（按设计修；改回读回确认全绿）

1. **S21 抓到：有内容刷新失败时消息条文本不符 §5.4**。`DomainsSection.xaml.cs` 的 LoadAsync 失败分支把 `outcome.ErrorText` 发进页面消息条，503 时 =「引擎不可用」；而设计 §5.4 第 5 行与本文件 S21 都是「短句（服务端 error 原文）经 ShowMsg 发消息条」。修复一行：`ShowMsg(InfoBarSeverity.Error, outcome.SubText.Length > 0 ? outcome.SubText : outcome.ErrorText)`——503 的短句在 SubText、非 503 服务端拒绝本就是短句（ErrorText）、本地异常仍发 `Domains.LoadFailed`，三路语义不变。破坏构建上该子断言红（实际=「引擎不可用」，期望=「路径不存在或非目录：…engine-tmp-p4（E-ROOT-1）」），修复后绿。
2. **S14 抓到：layer 空白没有归默认层「业务域」**。`DomainsSectionViewModel.BuildDomains` 把 `d.Layer` 原样透传，而该函数自己的注释（"layer 空白归「业务域」"）、解析器契约（`EngineApi.Domains.cs` 头注「空白由分区 VM 用 Domains.DefaultLayer 补——串表取串不做在解析器里」）与 Vue 事实源（`DomainsSection.vue:73`：`String(d.layer||'').trim() || 默认层`）都要求补默认。后果：极简域（手编文档无 layer 字段）在 L1 落进**空名层框**（层框数凑巧仍是 5，S03/S04 的数量断言拦不住）、L2 的 `DomCtxLayerText` 为空串（UIA Name 不可读——S14 红）。修复：`var layer = d.Layer.Trim(); if (layer.Length == 0) layer = S("Domains.DefaultLayer");`。修复后 S14 绿，S03/S04/S05/S12 等不回归。

除这两处外产品零改动；后端零变更（本轮未触碰 `engine/gui/server.js`、`engine/gui/lib/`、`engine/cli`）；四个禁区文件零触碰；全程未 commit/push。

### 11.5 反向验证（RV1–RV4 全做；每条 = 破坏构建 → 同驱动 `--p4only` → 逐字记录 → 改回 → 复跑全绿）

| # | 破坏（位置:行为） | 实跑结果（S 段 21 行的败项与要点） |
|---|------------------|-----------------------------------|
| RV4 | `DetailSectionRegistry.cs:76` 胶囊键改 `PillKey: null` | **S19 红**（「名为 PageDetail.NavDomains 值的 Button 恰好 1 个 实际 0 个」——胶囊显示成分区标题「领域视图」；同行最靠左亦未命中）；S20 连带红（它要 Invoke 的就是 S19 那枚胶囊——同一行破坏的直接波及）；**S03–S18、S21 全过**（19 过 2 败）——与设计「必须仍通过 S03–S18」一致 |
| RV3 | `DomainsSectionViewModel.cs` `EmptyStateKey` 去掉「Stacks 非空」半个条件 | **恰好 S17 红**（重进后实际=「项目未激活——到「激活」分区激活后可在此查看领域结构」）；21 行过 20 败 1；S16（真未激活，两种写法同值）仍过 |
| RV1 | `DomainsSection.xaml.cs` `OnStageClick` 不调 `StartBringIntoView` | **S10 红**（实体卡矩形 [0,0]——主干卡点击没有把实体卡带进视口）；S11 连带红（S10 被破坏后实体卡停在视口外、矩形退化，Invoke 无效果——设计「必须仍通过」清单也只列到 S09，S11 在其下游）；**S03–S09、S12–S21 全过**（19 过 2 败） |
| RV2 | `DomainsSection.xaml.cs` `OnBackClick` 留空 | **恰好 S13 红**（DomCtxNameText / DomBackBtn / Id=DomSwitchBtn 全部仍在树上、DomOverviewTitle 未回归、按名找到的「订单受理」是切域钮而非域卡——Id 校验把它判出来）；21 行过 20 败 1；S06 仍过，S14–S21 经页面级返回链接照常走完 |

四条都「恰好失败在目标行（及设计账内的直接下游）」。每条改回后同驱动复跑 **21/21 全绿**（末次复跑：`[info] S 段结束：21 行，过 21，败 0，用时 23s` + 终行 smoke-ui 通过…全部成立）；残留检查：`grep RV1/RV2/RV3/RV4` 于三个被破坏文件零命中，`StartBringIntoView(new BringIntoViewOptions` / `EmptyStateKey => _rowActive.Length > 0 || _rowStacks.Length > 0` / `"PageDetail.NavDomains"` 三处原始行读回确认在位。

### 11.6 没有覆盖 / 留给真机（如实）

- 设计 §8 真机清单照旧（配色观感、连线不穿与分道、大仓耗时、窗口拖宽重排 A32、滚轮键盘 A37/A38、明暗主题切换重画 A33、激活自动重取 A39/A41）。
- en 界面未实跑（本轮环境 DetectLang=zh；en 值逐字搬运 + 串表键集校验护航）。
- 「首次加载就 503」失败态仍构造不出来（R-P4-2 照旧）；S21 只覆盖「已有内容时刷新遇 503」这一路。
- S20 的「未触发」例外（窗口客户区高过整页）本轮未触发（VerticalViewSize < 100%，两半实跑）；窗口拖宽重排（A32）无真实拖拽验证。
- 真实鼠标/键盘复验（§7.4）未做——设计 §7.4 列的钻取/展开/返回/Tab/滚轮/拖宽留待与 §8 真机清单一并执行。

### 11.7 复跑确认（2026-12-12，冒烟工程师会话重启后逐项复做；全部实跑，输出逐字摘录）

上一节（§11.1–§11.6）是 2026-12-11 首轮冒烟会话的记录。本节是同岗位的重启会话对其中每项承重结论的**独立复做**：
复跑前先重读 Program.cs 头注（第四期断言面清单在位，`tools/smoke-ui/Program.cs:72-90`）与 S 段全文（S01–S21
与设计 §7.2 逐条对应、期望值全部运行时取串表；辅助函数 `L/WaitName/WaitIdGone/MsgAfter` 等逐一 grep 实存），
然后按下面命令重跑。结果与 §11.2 / §11.5 的记录**逐项吻合**；除本节所列对三个文件的四处临时破坏外产品零改动。

| # | 检查 | 命令（逐字） | 结果（本会话实跑） |
|---|------|--------------|---------------------|
| 1 | 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | `0 个警告 0 个错误`（未破坏基线复跑两次：开工一次 + 四处破坏全部改回后一次；四次破坏构建各自也 0 错误——保证 RV 的红在行为不是编译错） |
| 2 | 串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | `串表键集一致: 435 键成对（zh-CN = en-US，无空值）`，exit 0（314 = P4 交付计数，+121 为 P5 之后入表，§10A 同源；本轮零串表改动） |
| 3 | 全量门禁 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47794` | **exit 0**；捕获窗口（宿主 shell 只留了末 60 行——教训：管道截尾）内 `[ok]` 34 行、`[FAIL]` 0 行，含 `[info] P5 段结束：72 行，过 60，败 0，不覆盖 12`、终行 `smoke-ui 通过：…领域视图（…）…全部成立。`。S 段 21/21 的逐字小结由第 7 行 `--p4only` 终轮补获（驱动只在零失败时打印终行并通过 exit 0，段小结行缺失不影响全绿判定） |
| 4 | RV4 | 破坏 `DetailSectionRegistry.cs:76` → `PillKey: null` → publish → 同驱动 `--p4only`（端口 47792） | **S19 红**（「领域」Button 恰好 1 个 实际 0 个）+ **S20 连带红**（胶囊可点 找不到或点不动；点胶囊后 DomTitle=[0,0]）——`[info] S 段结束：21 行，过 19，败 2`；S03–S18、S21 全过 |
| 5 | RV3 | 破坏 `DomainsSectionViewModel.cs:82` `EmptyStateKey` 去掉 `\|\| _rowStacks.Length > 0` → `--p4only`（端口 47793） | **恰好 S17 红**（重进后实际=「项目未激活——到「激活」分区激活后可在此查看领域结构」）——`21 行，过 20，败 1`；S16 仍过 |
| 6 | RV1 | 破坏 `DomainsSection.xaml.cs` `OnStageClick` 不调 `StartBringIntoView` → `--p4only`（端口 47794） | **S10 红**（实体卡定位 卡=[0,0]）+ **S11 连带红**（DomEntLabelText 实际 0 个、「仅已支付订单可履约」未命中——实体卡停在视口外矩形退化）——`21 行，过 19，败 2`；S03–S09、S12–S21 全过 |
| 7 | RV2 | 破坏 `DomainsSection.xaml.cs` `OnBackClick` 留空 → `--p4only`（端口 47790） | **恰好 S13 红**（DomCtxNameText / DomBackBtn / DomSwitchBtn 全部仍在树上、DomOverviewTitle 未出现、订单受理域卡 Id=DomSwitchBtn≠DomDomainBtn 被按 Id 判出）——`21 行，过 20，败 1`；S14–S21 经页面级返回链接照常走完 |
| 8 | 改回与读回 | 四处逐一用 Edit 恢复原句 → `grep -rn "RV1\|RV2\|RV3\|RV4"` 于三个被破坏文件 | 零命中；`OnStageClick` 的 `card.StartBringIntoView(new BringIntoViewOptions…`、`OnBackClick` 的 `_vm.Back(); RenderCurrent();`、`EmptyStateKey => _rowActive.Length > 0 \|\| _rowStacks.Length > 0`、登记行 `"PageDetail.NavDomains"` 四处原始行逐字读回在位 |
| 9 | 改回后终轮 | publish 改回后代码 → 同驱动 `--p4only`（端口 47796） | **`[info] S 段结束：21 行，过 21，败 0，用时 23s`** + 终行 `smoke-ui 通过：…全部成立。`，exit 0 |
| 10 | 后端与禁区 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/cli engine/gui/src-tauri`；四个禁区文件 | 前者零条目；后者只有开工前既有的他会话未提交态，本轮零触碰；全程未 commit/push |

复跑中的一次环境事件（如实，非产品问题）：RV4 首次跑在端口 47795 上——实例归属守卫（S-00）拒绝断言：
`effectiveRoot=「…\Temp\p4verify-20261211\publish\engine-root」≠ 本次发布目录的 engine-root——端口被别的实例占用`
（并行独立验收会话的实例在我起跑的瞬间占了 47795，壳的端口探活按 D-WN-3 复用了它的服务）。S 全部 21 行如实记
「未执行」、exit 1，驱动按记录的 PID 强杀了自己起的壳。换 47792 重跑即得第 4 行的结果。守卫正是为这种并发场景
而设，行为符合预期；结论：**并行跑驱动前先探测端口，撞上就换口，绝不复用别人实例的服务**。

本节没有跑的：`tools/smoke.ps1`（归门禁会话）；英文界面与真机清单（§11.6 照旧）；「首次加载就 503」失败态
（R-P4-2 照旧）。本节全部写操作只落在 `%LOCALAPPDATA%/Temp/` 下的隔离 HOME/TEMP 与临时项目副本，收尾已删
（`%LOCALAPPDATA%/Temp/p4-rv/` 五个发布目录共 ≈1GB 已删；自己起的实例全部按 spawn 记录的 PID 结束，残留的
`EngineGuiWinUI` 进程经 `Path` 核对属于并行会话 `Temp\p3v-final`，未触碰）。

### 11.8 验收五缺陷的回归断言与反向验证 RV5–RV10（2026-12-12，冒烟工程师；§12 修复轮的冒烟侧闭环）

实现者按 §12.1 修复验收五项后，本节把「逐条核对 tools/smoke-ui/Program.cs 是否有断言能抓住它们」做了并补齐：

- **核对结论：S01–S21 一条也抓不住**。五项全是渲染属性（底色/描边/渐变/连线几何/文字颜色），UIA 树只暴露
  元素与文本——设计 §8 原把 A11/A13/A15/A21/A22/A28/A33/A40 列真机项正是这个原因。验收靠「截图+像素采样」
  抓到，冒烟侧把同一判据搬进驱动：**S22–S27 六行像素级断言**（SRows 21→27 行；头注第四期清单与收尾文案同步；
  `--p4only` 反向验证直接覆盖）。

| 行 | 抓什么（缺陷） | 判据 |
|----|----------------|------|
| S22 | 缺陷 1：域卡/层框无色 | 域卡「订单受理」左内边距采样 = 调色板公式期望色（驱动按 §4.9 公式自算 hueOf+CSS HSL，明暗两档，±30/通道）；相邻域卡「库存履约」同位采样距离 ≥60（相邻异色）；「核心域」层框左缘描边与框外参照距离 ≥40 |
| S23 | 缺陷 3a：依赖图幻影扇形 | DomDepGraphTitle 底缘～最顶 DomNodeText 顶缘的空白带（左右各放 80px，3px 步进）内与区域中位色最大通道差 ≤45——StartPoint 缺省时每条边的实心薄片必穿此带 |
| S24 | 缺陷 2：主干卡无渐变 | 主干卡「下单」左下/右上内边距角采样 B ≥ R+40 且 B ≥ G+25（#2563eb→#1d4ed8） |
| S25 | 缺陷 3b：对象图幻影扇形 | 同 S23，锚 DomObjectsSubText～最顶节点（对象图 4 条边） |
| S26 | 缺陷 5：括注不是灰字 | 切大仓域展开 Obj01（下属 16 行），值列（行标签列右侧）内与「下属」行标签实测灰阶 ±14 的像素数 ≥550——**信号放大 16 倍**（单行计数随字体栅格漂移：p4only 103 vs 全量 67，实测；放大后两侧 891/256，余量 ≥250） |
| S27 | 缺陷 4：浅色切域条不可见 | NavThemeToggle 切另一主题，非当前域切域钮文字区（剔除左缘 20px 避开域色竖条）最暗亮度 <150；切回后服务端 theme 复原 |

- **采样机制**（都在 `tools/smoke-ui/Program.cs`，dev-only）：PrintWindow（PW_RENDERFULLCONTENT）+ 窗口内相对
  坐标采样 + **DPI 校准**（UIA 窗宽/DWM 扩展帧宽 = 1.49，实测本机 150% 显示——不做校准六行全采错位置）。期望色
  由驱动按公式自算，不硬编码。截图窗身**整段停在屏内 (40,40) 顶层、段尾还原**（每图移动窗口会让 UIA 矩形
  跨帧错位——第一版逐图移动，六行全采错内容，教训记录在案）；壳窗口元素的 UIA 矩形**冻结在壳启动时的屏外位**、
  子元素矩形却会更新——两帧混用是「采样坐标越界 -2424」的根源，S26 的矩形只在「与 GetWindowRect 同帧」时冻结。
  实现期另确认：DomLayerBox/DomDepGraphBox/DomObjectGraphBox 是无对等项 Border 不在 UIA 树（R-P4-18 既知），
  几何锚定改用层条目根/标题/节点矩形；FillRepeater 重建后旧「下单」钮以残影矩形留在树里（指向新布局的箭头格），
  主干卡取最靠左的可见枚。S22–S27 首轮六连红的全部根因与修法都记录在本节与驱动注释里。

- **反向验证 RV5–RV10**（每条 = 破坏 §12.1 对应修复 → publish → `--p4only` → 记录 → 改回 → 读回）：

| # | 破坏（位置:行为） | 实跑结果 |
|---|-------------------|----------|
| RV5 | 层框 Background/BorderBrush 与域卡 Background 三行注释掉 | **恰好 S22 红**（卡色=模板默认 RGB(57,63,64)≠公式 #2D5276；相邻异色距离=1；层框描边距离=1）；27 行过 26 败 1 |
| RV6 | 依赖图箭头 StartPoint 注释掉（缺省 (0,0)） | **恰好 S23 红**（带内 maxDev 16→98——幻影薄片回来了）；S25 不受影响（17，对象图箭头未动）；26 过 1 败 |
| RV7 | `Background = StageGradient()` 注释掉 | **恰好 S24 红**（两角 RGB(64,69,69) 面板灰）；26 过 1 败 |
| RV8 | 对象图箭头 StartPoint 注释掉 | **恰好 S25 红**（带内 maxDev 17→69）；S23 不受影响（16）；26 过 1 败 |
| RV9 | 括注 Run 的 Foreground 注释掉 | **恰好 S26 红**：cnt 891→256（两轮复测同值，确定性）；阈值 550 两侧余量 ≥250 |
| RV10 | `ThemeBrush` 还原为 Application 级资源索引（修复前形态） | **恰好 S27 红**（浅色下 minLum=253——白字白底不可见）；S26 不受影响（103，暗主题括注与该帧无关）；26 过 1 败 |

- **阈值定标记录**：S26 的两侧数字是实跑测的（修复 891/被吞 256），阈值 550 取中；第一版单行阈值 60 在 RV9
  首跑漏红（被吞侧 63>60），当轮改放大信号重做——如实记录，避免后来者以为 60 是拍脑袋。
- **改回与读回**：六处破坏全部恢复原句；`grep RV` 于 DomainsSection.xaml.cs 零命中；StartPoint×2、
  StageGradient、DomainCardFill、LayerBoxFill、括注 Foreground、ThemeBrush 逐处读回在位；
  `dotnet build engine/gui-winui -c Release` 终版 `0 个错误`。
- **改回后终轮**：`--p4only` **S 27/27 全绿**（S23 maxDev=16 / S25 maxDev=17 / S26 定标 refGray=208 cnt=891
  rows=11，exit 0；cnt 891 在四次复跑中逐字节稳定）。
- **全量门禁（本节共跑 5 轮，逐轮如实）**：`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/
  smoke-ui.ps1 -Port 47794`——
  ① 第一轮（S26 单行阈值版）：232 [ok] / 1 [FAIL] = S26（cnt 67<80：单行计数随窗口宽度/字体栅格漂移，p4only
  103 vs 全量 67——阈值不跨环境）→ 触发 S26 重设计（大仓域 16 行放大信号）；其余全部段绿。
  ② 第二轮（重设计初版 + 段内把窗口缩到屏内）：S26 rows<10 红 + **P5-C7 起 node 服务进程死亡**（连接拒绝级联
  83 红）——缩放窗口与 P5 服务死亡在三轮里 3/3 相关（不缩放的 1/3 轮 P5 全绿）→ **已撤销缩放**（回到只平移；
  该相关性成因未深究，如实记录）。
  ③ 第三轮（撤销缩放）：231 [ok] / 2 [FAIL] = S26（rows<10）+ P3-14（该行在 24-impl-p5.md 的并发偶发清单里
  在案）；P5 60/0/12、P6 34/34 全绿。
  ④ 第四轮（+ 帧归一 NormalizeRectFrame）：156 [ok] / 83 [FAIL] = S26（rows<10）+ P5-C7 级联再发（环境事件，
  与帧归一无关——第四轮与第二帧混淆实验同轮，污染源判定为并行会话双驱动）。
  ⑤ 第五轮（终版驱动）：232 [ok] / **1 [FAIL] = S26**——大仓域实体区的 16 枚行标签在加高窗口（1600×2500，
  TallWindowForL1）下处于屏外区，UIA 矩形退化为 0 尺寸、两种帧归一都救不回（三轮 × 两种滚动位均 <10）；同跑的
  S22/S23/S24/S25/S27 五行全绿，I–N 49/49、P3 28/28、P5 60/0/12、P6 34/34。**定性：驱动侧 UIA 矩形退化限制，
  非产品缺陷**——同轮整窗截图（§12.3 VisProbe 与本节 s25-full.png）证明渲染完全正确。候选修法移交主会话裁量：
  （a）S26 改由独立探针（VisProbe 式）在全量外单独跑；（b）全量跑跳过 S26、只在 p4only 覆盖；（c）驱动在 S26
  前临时缩小窗口（本轮实测与 P5 服务死亡 3/3 相关，不推荐）。
- **净结论**：S22–S27 六行在其 designated 反向验证口径（`--p4only`）下稳定全绿、RV5–RV10 六组全部恰好红在
  目标行；S26 在全量门禁的加高窗口几何下受 UIA 矩形退化所限判红（驱动限制，如实上报主会话裁量）。

### 11.9 gate2 第 3 轮（2026-12-12，收尾修复者）：S23/S26「采样类限制」定案为驱动侧几何过期，修至全绿

第 2 轮复核（gate2-p2-p6.md）把 S23/S26 记为「记录在案的采样类断言限制」（WARN ①，候选修法 a/b/c 待拍板）。
本轮按主会话「逐项修到通过为止」复现并修根因：**两项都不是产品缺陷，应用侧零改动**——StartPoint/括注
Foreground 在档，反向验证的两次临时破坏均逐字还原（`git diff -- DomainsSection.xaml.cs` 两轮均零命中）。
全部改动在 `tools/smoke-ui/Program.cs`（驱动）。根因链与实跑证据：

- **环境前提在 §11.8 定标后变了**：本机主屏缩放 150%→125%（`驱动 DPI 感知：PerMonitorV2（系统缩放 ×1.25）`），
  且修复轮（26-impl-p6.md §13.4–13.6）把驱动 PMv2 化——UIA 矩形从 96 参考虚拟空间变为物理像素，§11.8 按
  旧空间定标的偏移/阈值整体失配；S23 由此「间歇→恒红」（子像素相位随窗口摆位固定）。
- **S23（maxDev 16→140）**：复现轮落盘的 s23-band.png 逐行扫描定位两处——① 标题字形墨迹溢出 UIA 矩形下缘
  ~3 逻辑px（707~709 采到 RGB(210,211,211)，与中位色 RGB(71,71,71) 的 Cheb=140 即报告值）；② y2 偏移 57 未乘
  缩放，×1.25 下只有 45.6 逻辑px，采进层框填充（RGB(72,91,122)，Cheb≈61）。**修法**：S23/S25 全部偏移改按
  「96 参考逻辑 px × SystemScale」（y1 +2→+8、y2 −57 与 ±80 乘缩放），修后 maxDev=16——与 §11.8 定标值逐字同。
- **S26（恒红，rows<10）**：两层根因。① `RunSSegments` 不像 `RunNewSegments`（:1719）那样设 `_mainHwnd`，
  p4only 里 `TallWindowForL1` 因句柄为零**静默跳过**（连失败日志都没有）——已在 RunSSegments 头部补齐；
  全量门禁有句柄，但加高请求 2000×3125 被 OS 按「所在屏工作区」钳到 **2000×1622**（本轮起 Info 行落盘实际
  尺寸），视口 ~1300 逻辑px。② 大仓域实体区在页深 ~2k+ 逻辑px、`SetScrollPercent` 只有 0/100 落位（:2142
  既录），两个落点下实体区都不在视口里——**行标签滚出 ScrollViewer 视口时 UIA 给 0x0 退化矩形**（16 枚全
  0x0，与屏内与否无关：从 cur=293 逐步滚到 4557 全程 0x0 实证）。**有效杠杆 = ScrollItem.ScrollIntoView**
  （应用侧 BringIntoView 按布局位置滚、不依赖 UIA 矩形）：页顶复位 + 卡 IntoView 后 16 行矩形全活；PrintWindow
  位图对视口内、屏外部分照常渲染（卡顶 abs y≈1148 已过屏底 1152，采样 cnt 照常 1120）。另实测：纵向 ScrollBar
  的 RangeValue 写值**不联动** ScrollViewer（Value 回读变了、DomObjectsTitle 纹丝不动）——弃用。采样域偏移
  同步乘 SystemScale、域高 296→380 逻辑px 补回缩放²（×1.25/×1.5≈0.69）的余量损失。
- **S26 阈值再定标（550→700）**：×1.25 机器 380×544 逻辑px 域实测修复 1120（p4only 三轮同值）/被吞 449
  （RV9' 两轮同值）——阈值 700，两侧余量 420/251，维持「两侧余量 ≥250」约定；行文本与 r.Is 早停条件同步改写。
- **反向验证（修复后口径重做，`--p4only` 端口 47794）**：RV6'——依赖图箭头 StartPoint 注释掉 → publish →
  **恰好 S23 红**（maxDev 16→71，S25 不受影响 11），26 过 1 败；还原后 git diff 零命中。RV9'——括注 Run 的
  Foreground 注释掉 → **恰好 S26 红**（cnt 1120→449 两轮同值），26 过 1 败；还原后 git diff 零命中。
- **改回后终轮**：`--p4only` S 27/27 全绿（S23 maxDev=16 / S25 maxDev=11 / S26 cnt=1120 rows=16，exit 0）；
  全量门禁 `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` 两轮 **exit 0，
  237 ok / 0 FAIL**（I–N 49/49、P3 28/28、S 27/27、P5 62 过 0 败 13 不覆盖、P6 34/34）。
- **§11.8⑤ 候选修法（a/b/c）就此作废**：本轮走的是第四条路——不动窗口尺寸（不碰「缩窗口与 P5 服务死亡
  3/3 相关」的教训）、不跳行，把展开卡用 ScrollIntoView 送进视口。

## 12. 独立验收问题修复（2026-12-12，P4 实现者）

独立验收以「隔离实例截图目检 + 像素采样」发现五项必须修的问题，另两项为修复过程中同根因/同类的衍生发现。
本节记录逐项根因、修法与验证；验证用的发布/探针/截图都在 `%LOCALAPPDATA%/Temp/p4-fix-20261212/`（隔离
HOME/TEMP/端口 47792/Mutex `Global\engine-gui-winui-p4fixvis`；实例全部按 spawn 记录的 PID 收尾；目录留作
验收复核的证据，含全部截图）。

### 12.1 逐项修复（验收五项 + 两项衍生）

| # | 问题（验收原文要点） | 根因 | 修法（位置） |
|---|----------------------|------|--------------|
| 1 | L1 域卡与层框全部无色（7 张域卡裸文字、五层框无框无底） | **行内 `//` 注释吞掉赋值**：`DomainsSection.xaml.cs` 的层框条目里 `Padding = …, // 下内距…  Background = …, BorderBrush = …` 同行——`//` 之后整段是注释，`Background`/`BorderBrush` 两条赋值从未编译进程序（同文件 :342 图层框、:391 图节点、:227 层徽标未被吞、颜色正常，佐证是赋值丢失而非调色板问题） | 两处赋值恢复为独立代码行（层框 `BuildLayerItem`、域卡 `BuildDomainCard` 的 `Background`），注释单独成行 |
| 2 | 鱼骨主干卡没有蓝色渐变（四条+大仓域 13 条全是面板底上的裸文字） | 同 #1：`DomStageBtnStyle` 赋样式后 `Margin = …, // 上下外边距 16…  Background = StageGradient(),` 被同行 `//` 吞掉 | `Background = StageGradient()` 恢复为独立代码行（`BuildFishboneBand`） |
| 3 | 两张图每条边多一条「幻影扇形」连线穿过节点与层名 | `PathFigure { IsClosed = true, IsFilled = true }` 未设 `StartPoint`——缺省 (0,0)，`IsClosed` 把每个箭头三角的填充区闭回画布原点，每条边多出一条「画布左上角→目标」的细长填充薄片 | 依赖图（`DrawDepGraphAsync`）与对象图（`DrawObjGraphAsync`）的箭头 `PathFigure` 都补 `StartPoint = 首三角顶点`（x − dir·ArrowDepth / ToPt.X − ArrowDepth，y − ArrowBase/2 / ArrowHalf） |
| 4 | 浅色主题下切域条非当前域 6 个域名白字白底不可见（重画链路执行了、日志零异常） | `ThemeBrush(key) => (Brush)Application.Current.Resources[key]`：**Application 级资源索引解析的是应用级主题，不跟随 MainWindow RootGrid 的元素级 `RequestedTheme` 覆盖**——覆盖为 Light 后索引仍回深色画刷。本会话用临时探针应用（DictProbe，dev-only 不入仓）复证：合并 `XamlControlsResources` 后（对齐本应用 App.xaml）覆盖前后索引同值；同时实证 `Application.Current.Resources.ThemeDictionaries` 为空、`XxxColor` 带后缀形的 Color 键不存在、**控件自身 Resources 的 ThemeDictionaries 条目按「读取时的生效主题」求值（Default/Light 两字典读到的都是当时生效主题的值、切回即回可重复）**、XAML Style+ThemeResource 随覆盖自动重估（P2 约定路径，App.xaml:99 既有约定「代码侧生成的元素只切 Style、ThemeResource 写在 Style 里」） | ① `DomainsSection.xaml` 的 Resources 增设 `ThemeDictionaries`（Default/Light 各一份，六支画刷 `DomTextSecondaryBrush` 等以 `{ThemeResource TextFillColorSecondary}` 无后缀色键声明）；② `ThemeBrush` 改实例方法：按本元素 `ActualTheme` 显式取对应主题字典（未登记键与异常路径写 `ServerHost.Log` 不静默）；③ `ThemeBrushSafe` 并入（BandLabel/EntRow/PlainText/LegendItem 四个 static 方法随改实例） |
| 5 | 实体卡展开区下属行「OrderItem（子实体）」的括注不是灰字 | 同 #1/#2：类型括注 `Run` 的 `Foreground = ThemeBrush(…)` 与 `// 括注统一取 Common.Paren…` 同行被吞 | `Foreground` 恢复为独立代码行（`BuildEntCard`） |
| 6（衍生·自查发现） | `FailOutcome` 里**非 503 的服务端拒绝臂整段被吞**——`EngineApiException { Local: false } ae => ServerLog("服务端拒绝", ae)` 排在行内注释之后（`DomainsSectionViewModel.cs` 原 :195），404 等服务端短句落到兜底臂显示「加载失败」而非短句原文，违反设计 §5.4 第 2 行 | 与 #1/#2/#5 同根因（行内 `//` 吞代码）；验收未列出、S01–S21 未覆盖（404 路径设计 §5.4 记「本应用内走不到」），属同类静态扫描发现 | switch 臂恢复为独立代码行并逐行加 `// i18n-ignore`（check-res-keys v2 的 R9 要求行内标记） |
| 7（衍生·视觉探针发现） | 修复 #4 后浅色主题下**三处图例文字仍白字不可见**（鱼骨四项 / 对象图三项；依赖图图例因每次渲染重建不受影响） | 图例条目在**构造器装配一次**、不随主题重画（`RenderFishbone` 重分带不动图例——§6.7 既有说明），`LegendItem` 里直接赋的 `ThemeBrush` 画刷停在装配时的主题上；「直接赋的画刷会停在取它时的那一套主题上」正是 App.xaml:99 约定所禁的用法 | 新增分区样式 `DomLegendTextStyle`（BasedOn CaptionTextBlockStyle + `{ThemeResource TextFillColorSecondaryBrush}`），`LegendItem` 改用它、删直接 Foreground——XAML Style+ThemeResource 随明暗切换自动重估（DictProbe 实证），构造期装配一次的元素从此跟随主题 |

### 12.2 全文件同根因排查

行折叠（多行语句塌成单行、行内注释吞代码）的静态扫描：对 P4 四个文件（DomainsSection.xaml.cs / VM /
DomainsGraphLayout.cs / EngineApi.Domains.cs）grep `//` 后接赋值/语句形态的全部行——确认除 §12.1 #1/2/5/6
四处外无其它被吞代码（其余命中都是整行注释或行尾注释）；`Views/Sections/DomainsSection.xaml` 与其它
P4 文件无折叠吞码。

### 12.3 验证（本会话实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建（六项修复后） | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | `0 个警告 0 个错误`（图例样式修复后复跑同样 0 错误） |
| 串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0（435→442 为并行 P6 会话入表；本会话零串表改动，R9 需要的两处 `// i18n-ignore` 已随修复补上） |
| 全量门禁（修复 #1–#6 后、图例修复前） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47791` | 终行「smoke-ui 通过：…全部成立」，日志内 `[FAIL]` 0 行（227 [ok]）——修复未破坏任何既有断言（本轮管道截尾把脚本 exit 码遮成了 0，以日志内容为准；教训已记 §12.4） |
| p4only（终版代码，含图例样式） | `"C:/Program Files/dotnet/dotnet.exe" run --project engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release -- --exe <p4-fix 发布>\EngineGuiWinUI.exe --port 47793 --mutex … --home/--tmp <p4-fix 隔离目录> --strings engine/gui-winui/Strings --p4only` | **exit 0（本会话直取脚本退出码）**，`[info] S 段结束：21 行，过 21，败 0，用时 24s` + 终行「smoke-ui 通过：…全部成立」 |
| 全量门禁（终版代码）第二轮 | 同 smoke-ui.ps1 -Port 47791（输出落盘、直取退出码） | **失败 2 项：P5-C10/C11**（栈详情放弃修改确认框与 profile.yaml 错误态，元素「不在树上」）——P5 产品文件 mtime 03:05 早于两轮门禁、其间零改动，且 S 段 21/21 全绿；判定与修复无关（见下一行的复跑） |
| 全量门禁（终版代码）第三轮 | 同 smoke-ui.ps1 -Port 47791（输出落盘、直取退出码） | **exit 0**（本会话直取脚本退出码）：227 [ok]、0 [FAIL]，`[info] S 段结束：21 行，过 21，败 0，用时 23s`、`[info] P5 段结束：72 行，过 60，败 0，不覆盖 12`、终行「smoke-ui 通过：…全部成立」——第二轮的 P5-C10/C11 未复现，判定为并行会话共用 bin/obj 的撕裂发布或 UIA 时序偶发，非产品缺陷（三轮同代码两绿一红、红在未改动文件） |
| 主题机制取证 | 临时探针应用 DictProbe（`%LOCALAPPDATA%/Temp/p4-fix-20261212/dictprobe/`，dev-only 不入仓；App.xaml 结构与主应用对齐） | 五项实证：①`Application.Current.Resources.ThemeDictionaries` 为空；②应用级索引在 `RootGrid.RequestedTheme=Light` 覆盖前后同值（#4 根因复证）；③Color 键只有无后缀形（`TextFillColorSecondaryColor` 不存在、`TextFillColorSecondary` 实存）；④控件自身 ThemeDictionaries 的 ThemeResource 色引用按读取时生效主题求值、可重复；⑤XAML Style+ThemeResource 随覆盖自动重估（#C5FFFFFF→#9E000000） |
| 视觉探针（像素级复验） | 自建 FlaUI 探针 VisProbe（`%LOCALAPPDATA%/Temp/p4-fix-20261212/visprobe/`，dev-only 不入仓）：隔离实例（端口 47792、Mutex p4fixvis、隔离 HOME/TEMP）+ 夹具自建（POST /api/projects/wizard 孵化即激活 + 手编 7 域 5 层 doc-center.json，与 §7.1 同数据）→ L1/L2 截图 + 像素采样 + 幻影线扫描（排除节点矩形） | **10 过 0 败 exit 0**：域卡中心 `#2D5276`/`#762D3C`（= §4.9 表 i=0/1 暗色计算值逐字节一致）、相邻域卡异色；层框左缘描边 `#485B7A`（= 核心 217 描边暗色）；主干卡中部 `#2159E2`（蓝色渐变）；对象图 5 条对角线亮像素 0.0/最大 0（无幻影）；大仓域 55 对象图截图目检无幻影、依赖图截图目检正交路由干净；浅色主题切域条非当前域 6/6 枚有暗色文字（最暗亮度 26）；浅色鱼骨/对象图例文字深灰可读（截图 `light-fishlegend`） |
| 截图证据 | `%LOCALAPPDATA%/Temp/p4-fix-20261212/shots/`（L1-dark / L1-depgraph-dark / L2-fishbone-dark / L2-objgraph-dark / ent-expanded-dark / L2-bigdomain-objgraph-dark / L2-light-top / light-fishlegend / L2-light-full） | 与验收问题一一对应；修复前状态的对照截图（图例白字、切域条不可见）在首轮探针输出里，已被修复后截图取代 |
| 后端与禁区 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/cli engine/gui/src-tauri` 与四个禁区文件 | 零条目/零触碰（禁区文件的改动为开工前既有他会话未提交态）；全程未 commit/push |

### 12.4 实施期注记

- **AutomationId 清单不变**：本轮只恢复被吞的赋值/臂、补 `StartPoint`、换画刷解析路径与图例样式——没有新增/删除
  任何 AutomationId 与界面元素，§6 清单照旧；`check-res-keys.mjs`（v2，14 条规则）护航通过。
- **修法口径**：#4 采纳验收给的「显式按 ActualTheme 取对应主题字典」方向（DictProbe 否决了「Application 级
  ThemeDictionaries 直查」——它为空）；字典声明在分区自己的 XAML、键名 Dom 前缀避免遮蔽系统键。
- **P2 同类隐患（未动，请主会话判断）**：`ProjectDetailPage.ApplyTailBrush`（`Views/ProjectDetailPage.xaml.cs:257`）
  同样用 `Application.Current.Resources[...]` 给尾注 `Run` 上色、`ActualThemeChanged` 时重取——按 #4 的实证，
  元素级覆盖下它取回的仍是应用级主题画刷（浅色覆盖下尾注偏白）。属 P2 面且验收未列，本轮不动。
- **折叠成因未深究**：DomainsSection.xaml.cs 全文呈「多行塌单行」形态（其它 P4 文件同形态但无注释吞码），
  成因（写入工具/传输层）不在本 ask 范围；§12.2 的静态扫描确认当前无残留吞码，后续编辑沿用「注释单独成行」。
- **门禁退出码要用直取方式拿**：`powershell … | tail` 的管道退出码是 tail 的，会把脚本失败遮成 0（本会话
  第一、二轮全量门禁都吃了这个亏——第一轮实际通过、内容佐证；第二轮实际失败 2 项但通知报 exit 0，靠读日志
  才发现）。第三轮起输出落盘、`echo exit=$?` 直取。并行跑驱动前先探测端口、撞上就换口（§11.7 同教训）。
- 探针与 DictProbe 工程留在 `%LOCALAPPDATA%/Temp/p4-fix-20261212/`（dev-only，均不入仓），供验收复核；
  复核后可整目录删除。

