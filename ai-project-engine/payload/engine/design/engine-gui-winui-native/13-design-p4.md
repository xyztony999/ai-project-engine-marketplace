# engine-gui Windows 原生客户端 — 13 分期设计：P4 领域视图（D-P4-1 ~ D-P4-16）

| 属性 | 值 |
|------|-----|
| 版本 | v1.1（评审后修订，逐条见文末「修订记录」；同日初稿为 v1.0） |
| 日期 | 2026-12-11 |
| 形态 | 分期设计（P4 领域视图期）：决策表 + 逐区映射 + 验收清单。范围=领域全景（层分组 + 域卡）、域详情（领域对象清单 / 流程与模块引用鱼骨 / 聚合根实体卡）、域间依赖图与对象关系图——全部 XAML 原生重绘 |
| 上位文档 | 同目录 `10-design-overview.md`（D-WN-12~22，导航骨架与共享约定，以它为准）；`00-roadmap.md` §5（P4 范围） |
| 输入 | 本轮实读：`engine/gui/src/components/DomainsSection.vue`、`mermaid.js`、`lang/zh-CN.mjs`、`lang/en.mjs`、`styles.css`、`views/DetailView.vue`；`engine/gui/server.js`、`lib/doccenter.js`、`lib/domains.js`、`lib/scaffold.js`、`engine/cli/lib/core.js`、`test/funcview.test.js`；原生工程 `NavigationRegistry.cs`、`MainWindow.xaml(.cs)`、`PageBase.cs`、`AdaptiveGridLayout.cs`、`WrapLayout.cs`、`ProjectListViewModel.cs`、`App.xaml`、`EngineApi.cs`、`Strings/{zh-CN,en-US}/Resources.json`、`tools/smoke-ui/Program.cs`、`EngineGuiWinUI.csproj`。本轮实跑：隔离实例取真实 `funcview` 载荷、WinUI 1.8 元数据与主题画刷键核对、布局算法原型（§12） |
| 决策编号 | D-P4-1 ~ D-P4-16（期次前缀，不与 D-WN-12~22 及其它分期设计撞号）；风险编号 R-P4-1 ~ R-P4-20 |
| 本轮改动 | 只写本文档。未改任何代码、未 commit、未发布、未动用户真实的项目仓与 `~/.ai-project-engine`。v1.0 取证用隔离实例：端口 47792，隔离 HOME/TEMP 在 `%LOCALAPPDATA%/Temp/p4-design-20261211/`。v1.1（评审修订轮）另起隔离实例：端口 47793，隔离 HOME/TEMP 与校验脚本在 `%LOCALAPPDATA%/Temp/p4-rev-20261211/`（定稿前复跑用的合并脚本另放在 `%LOCALAPPDATA%/Temp/p4-rev2-20261211/`）。两轮的进程都只按 spawn 记下的 PID 结束，结束已核对端口释放；收尾时这些临时目录都已删除 |
| 后端 | 零变更（§10） |

## 0. 怎么用这份文档

- **依赖的前期交付件**：
  - P1（本轮实读，已在工程里）：页面基类 `Views/PageBase.cs:18-66`；`App.xaml:18-305` 的卡片 / 芯片 / 文本样式与分层按钮模板；`Views/AdaptiveGridLayout.cs`、`Views/WrapLayout.cs`；`Infrastructure/EngineApi.cs`；`Infrastructure/LocalizationService.cs`；冒烟驱动辅助函数 `tools/smoke-ui/Program.cs:420-580`。
  - P2（**尚未落代码；签名以 P2 设计 `11-design-p2.md` v1.1 为准**——见 §1.4 #1、R-P4-1）：项目详情页 `ProjectDetailPage`；分区登记表 `DetailSectionRegistry`（每条含分区 id、标题键、胶囊键、控件类型、是否进锚点导航、所属期，`11-design-p2.md:97`）；分区契约 `IProjectSection`（`SectionId` / `AnchorTarget` / `Init` / `SetRow` / `CaptureState`）与 `IDetailSectionHost`（`ShowMsg` / `RequestRefresh`），`11-design-p2.md:122-136`；分区容器 `SectionBox`、状态面板 `StatePanel`（`11-design-p2.md:758-759`）；分区发消息经 `host.ShowMsg`（`11-design-p2.md:760`）；`EngineApi` 改 `partial`（`11-design-p2.md:494`）；状态回放经 `CaptureState()` 与 `Init` 的 `restoredState`（`11-design-p2.md:147`）。总览侧的依据：分区组成与登记表 `10-design-overview.md:195-196`、分区统一契约 `:197-202`、锚点 `:203`、复用件表 `:248-250`、`EngineApi` 分文件 `:297`。P2 的设计稿到 P4 开工前仍可能再改（P3 的 R-15 就是因为并行写作才只引节号与成员名，`12-design-p3.md:721`），所以本文引 P2 一律带节号或成员名，行号只作本轮定位。
  - 次序：P2 → P3 → P4 串行，「后一期开工时，前面各期的实施记录必须已在同目录」（D-WN-21.1，`10-design-overview.md:428`）。P4 对 P3 的交付件没有直接依赖（P3 交给后续期的只有 `MarkdownView`、`FileViewPane`，`10-design-overview.md:434`），但两期都要改 `DetailSectionRegistry` 与 `tools/smoke-ui/Program.cs`，所以不得并行。
- **本期新增的跨期件**：无（P5、P6 不消费 P4 的件，`10-design-overview.md:435`）。本期新增文件见 §6.1。
- **本期明确不做**（D-WN-21.2，`10-design-overview.md:435`；`00-roadmap.md:65-66`）：Win2D（只记升级路径，§6.15）；缩放平移与自动布局；mermaid 原生嵌入；`/domains` 端点。
- 实施者按 §2 决策表 → §3~§6 实现 → §7 补冒烟 → §8 交真机验收；与 `10-design-overview.md` 的差异全部登记在 §9，风险与需拍板项在 §11。

## 1. 实读基线（行号以当前工作区文件为准）

### 1.1 Vue 过渡客户端：领域视图分区（`engine/gui/src/components/DomainsSection.vue`，499 行全文实读）

本表「证据」列里不带文件名的行号（如 `:52`）都指 `DomainsSection.vue`。

| 面 | 事实 | 证据 |
|----|------|------|
| 数据 | 只取 `GET /api/projects/:id/funcview` 的 `result`（老契约 `{domains, domainDetails}`）；不取 `/domains` | `:2-4`、`:41` |
| 取数时机 | 挂载时拉一次；项目 id 变化重拉；手动「刷新」；**总览行刷新（如激活后）不触发重拉** | `:52`、`:56`、`:36-51` |
| 不可读项目 | `project.error` 非空时不取数，`snap` 保持 `null`，界面停在「加载中…」 | `:37`、`:347` |
| 两级 | L1 全景 → L2 域详情是组件内状态（`selKey`），不是路由；`lastKey` 保留上次所选域的选中态 | `:160-171`、`:399` |
| 域清单 | 键序即域序；`layer` 空白归「业务域」；`fishbone` 缺失补空；每域色相 `(210 + i×137.5) mod 360` | `:64`、`:68-79` |
| 层分组 | 按域首次出现序归组；层色相按层名关键字（核心 217 / 支撑 262 / 基础数据 175 / 通用 35 / 其余 215）；层序号 `❶❷…` | `:88-98` |
| 域卡副标 | 该域在 `domainDetails` 里有详情就显示「N 对象」（对象数可以是 0）；否则有上排显示「N 子功能」；否则「N 主线卡」 | `:81-85` |
| 域间边 | `related` 按 `、，,` 拆段；括号注记含「被引用/被调用/被下发/被提供」四个词之一才是被动（反向虚线）——别的「被 X」不算；「全部」开头展开为其余各域；域名模糊匹配；去重键是「起点、终点、线型」 | `:105-133`（被动判定 `:122`，「全部」展开 `:123-125`，去重 `:112-115`） |
| 依赖图 | mermaid `graph TD`，有边才渲染；渲染失败只发 toast | `:136-155`、`:371` |
| 对象图 | mermaid `graph LR`；聚合根=首个 `aggregate`；`parent` 连「1:N」边、否则 `relation` 连带标签边；标签瘦身并截 16 字；三色硬编码 | `:177-195`、`:203-244` |
| 鱼骨 | 直吃契约 `fishbone`：`spine` / `upperRibs` / `lowerRibs` 按 `col` 归列，越界收拢末列；下排类别色 `cat` = `base` / `platform` / 其余 | `:253-271`、`:421-466` |
| 主干点击 | 定位同名实体卡（`scrollIntoView` 居中）；无同名卡时无动作 | `:289-293`、`:439` |
| 实体卡 | `type=aggregate` 的对象，无则首对象；有「关系 / 下属 / 条件」之一才可展开 | `:274-287`、`:469-482` |
| 页面导航 | 右缘垂直居中悬浮的锚点盒，三项只列存在的面板；点击平滑滚动；`active` 只随点击与进入域变化 | `:331-336`、`:491-496` |
| 字典键 | 45 个 `gui.dom.*` 键中 44 个被本组件使用；`gui.dom.depLabel` 全源码 0 命中；另用到 `gui.common.loading`、`gui.rp.thDepends`（层间连接符标签，`:360`） | 本轮脚本计数（§12）；`:347`、`:360` |
| 刷新失败 | 手动刷新（非静默）失败时把已有内容整个换成错误行；首次加载（静默）失败时什么都不做，界面停在「加载中…」 | `:47`、`:52` |
| 宿主 | 详情页单行 `<DomainsSection :project="project" />`，位于流水线条之后、状态与操作之前；无 `@refresh` 监听，组件也不 `emit` | `views/DetailView.vue:152-157` |
| 样式 | 层框 / 域卡 / 连接符 / 切域条 / 面板 / 鱼骨 / 实体卡 / 悬浮锚点的尺寸与配色变量 | `styles.css:16-24`（暗）、`:37-44`（亮）、`:425-582` |

### 1.2 服务端：`funcview` 的真实返回（逐行实读 + 隔离实例实跑）

| 项 | 事实 | 证据 |
|----|------|------|
| 路由 | `GET /api/projects/([0-9a-f]+)/funcview` → `projectAction(root => { getCore(); return doccenter.funcviewFor(root); })`；成功 `{ok:true,result}`，失败 `{ok:false,error}` 带状态码 | `server.js:328`、`:184-202` |
| 取数链 | 以 `core.readActivation(root).settingsActive` 为准；未激活 → `{domains:{},domainDetails:{}}` | `lib/doccenter.js:629-634`、`:340`；`core.js:165-181`（`:178`） |
| 逐字优先 | `profiles/<激活>/doc-center.json` 存在且（无 `_generated` 或 `_generated.version ≥ 3`）→ 原样返回 `module-docs` | `lib/doccenter.js:572-579`、`:570` |
| 损坏文件 | 文件存在但 JSON 非法 → 返回空契约，不覆盖用户文件 | `lib/doccenter.js:580-587` |
| 合成写回 | 文件缺失或版本落后 → 按架构快照合成并**写回项目仓**（写盘失败则内存兜底） | `lib/doccenter.js:588-592` |
| 裸仓 | 无可合成架构且项目 INDEX 无模块 → 合成单域卡（不落盘）；孵化骨架的 INDEX 自带一个模块，所以**孵化后未做设计的项目得到空契约** | `lib/doccenter.js:518-534`；`lib/scaffold.js:61-80`（`:70-71`）；本轮实跑 A0（§12） |
| 生成器形态 | rich：`domains[id]={name,layer,related,fishbone{spine,upperRibs,lowerRibs}}`，`domainDetails[id]={description,tablePrefix,tableCount,aggregateRoot,objects[]}`；fallback：全部单域卡 + 上排子功能、无 `domainDetails` | `lib/doccenter.js:372-432`、`:439-467` |
| 对象 | `{name,table,type,relation,parent,condition}`；`type` ∈ `aggregate`/`child`/`entity` | `lib/doccenter.js:357-367` |
| **弱契约** | 手编文件原样透传、无 schema 校验：`module-docs` 可以是任意 JSON 类型（本轮实测写成字符串时 `result` 就是字符串 `"oops"`）；域条目可缺任意字段 | `lib/doccenter.js:579`；本轮实跑（§12） |
| 下排肋卡 | 生成器恒产出空 `lowerRibs`；手编文件可填，项含 `code,name,desc,col,cat` | `lib/doccenter.js:393`、`:464`；`DomainsSection.vue:255`、`:271`；老页 `engine/doc-center/doc-center.html:2858-2874` |
| 错误 | 项目未注册 404「项目不在注册表中」；引擎不可用 503（两条路可达：冷启动时引擎根已失效；热进程里引擎副本被删之后再 `PUT /api/settings` 触发重新解析——两条本轮都实测，见 §12.2 的 G4、G5）；`GET .../domains` 全客户端零消费 | `engine/cli/lib/lang/zh-CN.js:299`；`10-design-overview.md:119`、`:127`；本轮实跑 G2–G5（§12.2） |

### 1.3 原生工程接入点现状

| 接入点 | 现状 | 证据 |
|--------|------|------|
| 导航登记 | `NavItem` 四字段；四条登记（项目 / 设置 / 关于 / 添加）；`ProjectTag` 已留未登记 | `Views/NavigationRegistry.cs:6`、`:14-19`、`:22-29` |
| 详情导航 | `NavigateToProject(string projectId)` 未登记时只记日志 | `MainWindow.xaml.cs:160-170` |
| 语言重建 | 无参 `RootFrame.Navigate(page.GetType())` | `MainWindow.xaml.cs:302-309`、`:445` |
| 页面基类 | `S()` / `Api` / `Shell` / `ApplyStrings()` / InfoBar 三件套；`OnNavigatedTo` 不读参数 | `Views/PageBase.cs:18-66` |
| 自写布局 | `AdaptiveGridLayout`（最小列宽缺省 420，可调）；`WrapLayout` **无间距属性** | `Views/AdaptiveGridLayout.cs:12-17`、`:22-28`；`Views/WrapLayout.cs:12-58` |
| 芯片 VM | 样式按键名从应用资源解析成 `Style` 供 `x:Bind` | `ViewModels/ProjectListViewModel.cs:17-37` |
| 分隔符先例 | 汇总带在代码里用字面量 ` · ` 拼接 | `ViewModels/ProjectListViewModel.cs:237` |
| 引擎不可用先例 | 503 → `PageList.EngineDown`，其余 → 服务端短句 | `ViewModels/ProjectListViewModel.cs:257-263` |
| 容错读取先例 | `JsonElement` + `TryGetProperty` | `Infrastructure/EngineApi.cs:136-140` |
| 后端客户端 | `sealed class`（非 `partial`）；`Deserialize<T>` 形状不符即抛契约异常 | `Infrastructure/EngineApi.cs:65`、`:171-185` |
| Canvas 先例 | 关于页 logo：`Canvas` 内 `Polygon` / `Polyline` | `Views/AboutPage.xaml:34-39` |
| 串表 | 142 键双语；已有 `Common.Loading`、`PageList.EngineDown` | `Strings/zh-CN/Resources.json:20`、`:50` |
| 冒烟 | 断言 A–H；非空列表夹具=注册随发 `engine-root`；期望值运行时读串表 | `tools/smoke-ui/Program.cs:102-302`、`:233-301`、`:551-571` |

### 1.4 文档与代码 / 依赖现状不一致清单

| # | 文档或预期 | 实况 | 处置 |
|---|-----------|------|------|
| 1 | 分期设计的先后次序默认「后一期开工时前面各期已交付」（D-WN-21.1）；P4 的详情页壳与复用件来自 P2 | v1.0 成稿时设计目录里只有 00、01、02、10 与两份 gate 报告，没有 P2、P3 的分期设计。评审修订轮复读时 `11-design-p2.md`（v1.1）、`12-design-p3.md`（v1.2）、`14-design-p5.md`、`15-design-p6.md` 已在，本文已按 P2 设计的定稿签名对齐（§9.1）。代码仍未落：`engine/gui-winui/` 顶层只有 `Assets`、`Infrastructure`、`Strings`、`ViewModels`、`Views`、`tools`、`bin`、`obj` 八个目录，没有 `Views/Sections/` 与 `Controls/`；`Views/` 下没有详情页，也没有任何分区控件（只有 P1 的四个页面、`OnboardingDialog`、`PageBase`、`NavigationRegistry` 与两个布局类） | 本文按 P2 设计的签名书写并逐条登记核对结果（§9.1）；P4 开工前 P2、P3 的实施记录必须已在同目录，再按实施记录复核一遍（R-P4-1） |
| 2 | roadmap §5：P4 对齐 `lib/domains.js` 快照契约 `GET .../domains`（`00-roadmap.md:62`） | Vue 只取 `funcview`（`DomainsSection.vue:41`）；`/domains` 零消费 | 按 D-WN-18.5 消费 `funcview`（`10-design-overview.md:305`） |
| 3 | roadmap §5：「大仓渲染不卡顿（ScrollViewer 虚拟化）」（`00-roadmap.md:68`） | D-WN-17.7：有界集合用不虚拟化的自写布局，无界列表才虚拟化 | 按 D-WN-17.7 执行；P4 的集合都是有界的（§6.13） |
| 4 | roadmap §5：对象图「构建后测量连线」（`00-roadmap.md:64`） | 连线可以由纯布局公式一次算出，不需要测量后再连线 | 采用确定性布局公式（D-P4-4），原型已验证（§6.4、§6.6） |
| 5 | `funcview` 是 GET | 有写副作用：首次访问合成并写回 `doc-center.json` | 承 `10-design-overview.md:308`、R-5；冒烟夹具先放手编文件再开详情（§7.1） |
| 6 | 「引擎不可用 503」 | 同一进程内 PUT 引擎位置先校验，坏路径 400；已加载的 core 缓存在内存，删文件本身不触发 503；冷启动时 `settings.engineRoot` 已失效会 503（v1.0 实测）。v1.0 据此写「只有冷启动才 503」，写窄了：**热进程里删掉引擎副本之后再 `PUT /api/settings`（只改主题也行）会重新解析，之后 `overview` 与 `funcview` 都 503**——这条路记在 P2 设计 §5.2（`11-design-p2.md:847`），本轮照它复跑属实（§12.2 的 G5） | 引擎不可用时 `overview` 与 `funcview` 同时 503，所以「首次加载就 503」的失败态仍构造不出来；但「页面已打开、分区已有内容 → 引擎失效 → 点分区刷新」可以确定性构造，冒烟扩展段 S21 覆盖它（R-P4-2） |

## 2. 决策表（短决策）

| 编号 | 决策 | 主要依据 |
|------|------|----------|
| D-P4-1 | 领域视图是项目详情页内的**页内分区**：不新增页面、页签与 `NavigationRegistry` 登记；全景（L1）与域详情（L2）是分区内两级状态；返回一律分区内显式链接 | D-WN-12（`10-design-overview.md:137-148`）、D-WN-14（`:192-209`）；`DomainsSection.vue:159-171` |
| D-P4-2 | 只消费 `GET /api/projects/{id}/funcview`，不消费 `/domains`；按**弱契约容错读取**建模，禁止 `Deserialize<T>` 强类型整个载荷 | D-WN-18.2（`10-design-overview.md:298`）；D-WN-18.5（`10-design-overview.md:305`）；本轮实测 `result` 可为字符串（§1.2） |
| D-P4-3 | 取数时机四个：宿主首次下发总览行、项目 id 变化、激活签名（`active` + `stacks`）变化、手动刷新；迟到响应丢弃 | D-WN-15.6（`10-design-overview.md:219`）；Vue 激活后不重拉属现状缺口（`DomainsSection.vue:52`、`:56`） |
| D-P4-4 | 三图全部用 XAML Shapes / Canvas / Grid 原生绘制；连线由两个纯布局函数一次算出；不引 Win2D、不引第三方图表库 | roadmap §5（`00-roadmap.md:63-66`）；D-WN-17.9（`10-design-overview.md:290`） |
| D-P4-5 | 全景=层框纵向堆叠 + 层间连接符 + 域卡换行排布（左对齐）；层序号用数字徽标，不搬 `❶` | README 布局约定（`engine/gui-winui/README.md:69-72`）；D-WN-17.5（`10-design-overview.md:286`） |
| D-P4-6 | 域间依赖图=层为行、域为节点的分层网格，侧端口正交路由（走廊干线 + 行间通道子车道），保证连线不穿节点；有边才显示；节点不可点 | roadmap §5「分层布局」（`00-roadmap.md:64`）；直线连线会穿过中间层节点（本轮原型复现，§6.4） |
| D-P4-7 | 对象关系图=按深度分列的星形（聚合根在左，其余按对象序纵向堆叠），标签贴目标端；列间走线不穿节点 | 与 mermaid `graph LR` 同构（`DomainsSection.vue:214-233`） |
| D-P4-8 | 鱼骨=Grid 列布局；一行放不下时**分带**（不内滚、不横向滚动）；主干等高由 Grid 行保证 | D-WN-17.2 嵌套滚动只许文档面（`10-design-overview.md:283`）；roadmap §5「Grid+Border 卡即可」（`00-roadmap.md:64`） |
| D-P4-9 | 实体卡=整卡一个 Button（就地展开，不用 `Expander`）；主干节点点击=`StartBringIntoView` 定位同名实体卡 | P1「整卡是 Button」先例（`Views/ProjectListPage.xaml:162-167`）；`Expander` 的模板内按钮名与 UIA 形态本轮未验证 |
| D-P4-10 | L2「页面导航」做成页内跳转条（放在切域条下方），不做悬浮层 | 分区在滚动容器内，悬浮层需外壳配合；Popup 的焦点与 UIA 行为未验证 |
| D-P4-11 | 图表类别色（域色相、层色相、对象三色、肋卡类别色）按 Vue 同色相保留并逐条进「硬编码色豁免登记」；其余一律主题画刷；主题切换即时重算 | D-WN-17.3（`10-design-overview.md:284`）；先例「品牌色豁免」（`02-impl-pages.md:113`）。需拍板，见 R-P4-6 |
| D-P4-12 | 两张图的画布**不限高、不内滚**，宽度恒等于宿主可用宽度；宿主宽度变化时重排 | D-WN-17.2（`10-design-overview.md:283`）；README 根 ScrollViewer 关横向滚动（`engine/gui-winui/README.md:69`） |
| D-P4-13 | 文案：40 个在用的 `gui.dom.*` 键 + 1 个 `gui.rp.thDepends`（Vue 模板层间连接符实际显示的键，`DomainsSection.vue:360`）+ 1 个 `gui.detail.navDomains`（「领域」胶囊的文字；键名按前缀对应是 `PageDetail.NavDomains`，P2 页面上没有这枚胶囊、不提前入表，归 P4，`11-design-p2.md:113`）逐字搬运为 42 键；不搬 4 个 mermaid 降级 / 渲染中键与 1 个死键 `gui.dom.depLabel`；新增 7 个原生键；串表 142 → 191 | roadmap §5（`00-roadmap.md:67`）；D-WN-20.3 前缀对应（`10-design-overview.md:400`、`:408`）；D-WN-20.4（`10-design-overview.md:414-420`） |
| D-P4-14 | AutomationId = 前缀 `Dom` + 限定词 + 角色词；角色词只取 D-WN-20.2 列出的词；列表项与画布节点用共享 Id，可读名放 `Name` | D-WN-20.2（`10-design-overview.md:371`、`:388`） |
| D-P4-15 | 冒烟夹具：注册与激活经真实端点（孵化 + 仅栈激活），数据经服务端的「手编文件逐字返回」路径放入；断言含「上屏且文本正确」与「切走后消失」；四条反向验证 | D-WN-19.3、D-WN-19.4、D-WN-19.6（`10-design-overview.md:329-348`）、README 冒烟断言的边界（`engine/gui-winui/README.md:83-87`）。夹具数据文件的放法需拍板，见 R-P4-17 |
| D-P4-16 | 性能：图布局计算放 `Task.Run`，算完回 UI 线程一遍铺元素；集合全部有界；性能目标值如实标「未实证」 | D-WN-17.7（`10-design-overview.md:288`）、D-WN-15.7（`10-design-overview.md:220`） |

## 3. 信息架构与导航

### 3.1 页面层级

```
项目（页签）
└─ 项目详情页（二级页，参数=项目 id）                              [P2]
   ├─ 页头导航行：返回链接 + 锚点胶囊（领域 / 状态与操作 / 激活 / 文档）
   ├─ …
   ├─ 分区·领域视图                                                [P4]
   │   ├─ 分区头：标题「领域视图」 + 右端「刷新」
   │   ├─ 状态面板（加载 / 空 / 失败 / 不可读）
   │   ├─ L1 领域全景：面包屑 · 说明条 · 层框堆叠（连接符 + 域卡）· 域间依赖图 · 图例
   │   └─ L2 域详情：面包屑 + 返回 · 切域条 · 页面导航条 · 域区块
   │        （域头 / 职责 · 面板A 领域对象清单（对象关系图）· 面板B 流程与模块引用（鱼骨）· 聚合根实体卡 · 关联）
   └─ 分区·状态与操作 …（P2、P3）
```

- 分区在页内的位置：**流水线条之后、状态与操作之前**（`DetailView.vue:152-157`；`10-design-overview.md:196`「P4 把『领域』插在流水线条之后」）。
- 分区登记表（P2 的 `DetailSectionRegistry`）加一条，六个字段与总览 D-WN-14.2、P2 设计 §1.6 表里的 `domains` 行（`10-design-overview.md:196`、`11-design-p2.md:104`）逐字一致：分区 id `domains`、**标题键 `Domains.Title`**（分区自己的标题「领域视图」，经 `SectionBox.Title` 显示）、**胶囊键 `PageDetail.NavDomains`**（锚点胶囊上的文字「领域」）、控件类型 `DomainsSection`、进锚点导航 = 是、所属期 P4。两个键都要填：登记表每条有「标题键」与「胶囊键」两个字段，胶囊文字取胶囊键、缺省才等于标题键（`11-design-p2.md:97`）；只填标题键，胶囊就会显示成「领域视图」（`11-design-p2.md:112`）。胶囊本身由 P2 生成：每枚是一个 Button，名称 = 胶囊文字，不设 AutomationId（`11-design-p2.md:590`、`:810`）。
- `PageDetail.NavDomains` **由 P4 入表**（登记行见 §4.1 末行；归属见 D-WN-14.2 与 D-WN-20.3 的例外，`10-design-overview.md:196`、`:400`）。Vue 的 `gui.detail.navDomains` 是 zh「领域」/ en `Domains`（`lang/zh-CN.mjs:371`、`lang/en.mjs:371`，用在 `views/DetailView.vue:108`）；键名按前缀对应落在 P2 的 `PageDetail.*` 下，但 P2 页面上没有这枚胶囊，P2 不提前入表（`11-design-p2.md:113`、`:380`）。不入表的后果是页头直接露出 `PageDetail.NavDomains` 这串字——缺键时取串原样返回键名（`Infrastructure/LocalizationService.cs:92`）。
- 登记时随动两件事（总览 D-WN-19.5 的随动规则，`10-design-overview.md:345`；P2 设计 §1.6 的随动清单第 3 条，`11-design-p2.md:114`）：确认 P2 冒烟 I-4 的期望胶囊清单在 P4 落地后出现「领域」——按 P2 现行设计这一条是自维护的，P4 不改它，只保证这个键在串表里、也在驱动读的键清单里（§7.2 S19 下方的说明）；自己的冒烟里补「胶囊名称 = 串表值」与「点它后本分区标题滚入视口」两条断言（§7.2 S19、S20）。
- **不登记**任何 `NavigationRegistry` 条目、不新增页签、不新增二级页。把领域视图升为页签或独立页的备选已在 D-WN-12 评估并否决（`10-design-overview.md:147`）。

### 3.2 进出路径

| 当前 | 动作 | 之后 | 判定 |
|------|------|------|------|
| 项目列表 | 点项目卡（`Views/ProjectListPage.xaml.cs:54-59`） | 详情页；领域分区进入加载态 | 「加载中…」或数据上屏 |
| L1 | 点域卡 | L2 | 面包屑、切域条、域区块上屏；L1 的全景标题与层框从界面消失 |
| L2 | 点切域条上的另一域 | L2（换域） | 域名、对象图、鱼骨、实体卡全部换成新域 |
| L2 | 点「← 返回全景」或面包屑里的「领域全景」 | L1 | L2 元素消失；刚看过的域卡带选中描边 |
| 任意级 | 点「刷新」 | 停留原级 | 仍存在的域保持选中；已不存在的域回 L1 |
| 任意级 | 点页头锚点胶囊「领域」（胶囊点击的滚动目标是 `IProjectSection.AnchorTarget`，本分区返回分区标题 `DomTitle`，`11-design-p2.md:126`、`:589`） | 滚到分区标题 | 分区标题进入视口 |
| L2 | 点页面导航条某项 | 滚到对应面板 | 面板标题进入视口 |
| L2 | 点鱼骨主干节点 | 滚到同名实体卡 | 实体卡进入视口 |

返回不用 `Frame` 后退栈（D-WN-13.5，`10-design-overview.md:171`）。

### 3.3 分区内状态机

| 状态 | 进入条件 | 界面 |
|------|----------|------|
| `Unloaded` | 分区刚挂载、尚未收到总览行 | 加载态 |
| `Loading` | 已发起 `funcview`，尚无数据 | 加载态：「加载中…」（`Common.Loading`） |
| `Unreadable` | 总览行 `IsError`（分区契约：不可读项目的领域分区不取数，`10-design-overview.md:202`） | 失败态样式的「项目仓不可读…」（`Domains.Unreadable`）；**不发请求**；刷新钮禁用 |
| `Failed` | 尚无内容时取数失败（首次加载，或已有内容被清空后的重取） | 失败态（§5.4） |
| `Empty` | 取数成功且域数为 0 | 空态：`NoDocsActive` 或 `NoDocsInactive`（条件见 §5.3） |
| `Overview`（L1） | 域数 > 0 | 全景 |
| `Domain`（L2） | 全景里选了域 | 域详情 |

规则：

1. 状态转换只由四类事件驱动：宿主下发总览行（`IProjectSection.SetRow(row, reason)`，页面每次拿到或重拉总览后调，`11-design-p2.md:128`）、刷新钮、取数完成（成功 / 失败）、用户钻取动作。
2. **激活签名** = 总览行 `Active` 与 `Stacks`（逗号拼接）组成的串。宿主再次下发总览行时：项目 id 变了 → 清空数据回到 `Loading` 重取；id 没变但签名变了 → 静默重取（加载态不覆盖已有内容，界面只在数据到达后整体替换）；都没变 → 不动。`reason` 的两个取值（`Overview` / `ActivationOff`）本分区一视同仁，只看签名——P2 规定只有激活分区对 `ActivationOff` 有反应（`11-design-p2.md:146`）；本分区没有写操作，从不调 `RequestRefresh`。
3. **迟到响应丢弃**：每次取数递增请求序号；响应回来时序号不等于当前序号，或项目 id 已变 → 丢弃（D-WN-15.6，`10-design-overview.md:219`）。
4. 刷新进行中：刷新钮禁用、文案「刷新中…」（`Domains.Refreshing`）。
5. **已有内容时刷新失败**：保留现有内容，把失败短句经 `host.ShowMsg(InfoBarSeverity.Error, 短句)` 发到页面消息条（错误级、手动关；`11-design-p2.md:133`、`:143`、`:760`）。「已有内容」指取数成功过——`Overview`、`Domain`、`Empty` 三个状态都算，空态下刷新失败仍是空态加一条消息，不进失败态。**没有内容时失败**（含首次加载）：进 `Failed`。Vue 的做法：手动刷新失败时把已有内容整个换成错误行（`DomainsSection.vue:47`），首次加载失败时没有任何提示、停在「加载中…」（`:52` 的静默加载进同一个 `catch`）；差异登记见 §9.2 #5。
6. 进入 L2 时把分区滚入视口（对齐 `DomainsSection.vue:169`）。
7. 分区卸载时取消在途请求（`CancellationToken`）；页面的 `Unloaded` 也会取消并丢弃在途结果（`11-design-p2.md:159`）。

### 3.4 状态回放

- `IProjectSection.CaptureState()` 返回不可变记录 `DomainsSectionState(string? DomainKey, string? ExpandedEntityName)`：`DomainKey` 为 `null` 表示 L1，否则是 `domains` 对象里的键；`ExpandedEntityName` 是当前展开的实体卡对象名。页面把它收进 `ProjectNavState.Sections`（`11-design-p2.md:147`、`:152`）。
- 还原没有独立的方法：页面重建分区时经 `Init(host, projectId, restoredState)` 把这份记录传回来（`11-design-p2.md:127`、`:147`）。`DomainsSection` 在 `Init` 里记下 `restoredState`（是 `DomainsSectionState` 才用），数据到达后回放：`DomainKey` 仍存在于 `domains` → 直接进 L2（不滚动、不当作用户点击处理），并展开指定实体卡；否则留在 L1。
- 两个无参重建点（语言切换 `MainWindow.xaml.cs:307`、向导完成 `MainWindow.xaml.cs:445`）由 P2 改成回放（D-WN-13.3，`10-design-overview.md:166`）；P4 只提供 `CaptureState()`，以及在 `Init` 里读 `restoredState` 这一处。

### 3.5 窗口标题

由 P2 统一处理（D-WN-13.6，`10-design-overview.md:172`）；P4 不改标题。

## 4. 逐区文案映射（串表增量表）

规则（D-WN-20.4）：zh 值 = `engine/gui/src/lang/zh-CN.mjs` 同键值逐字；en 值 = `engine/gui/src/lang/en.mjs` 同键值逐字；原生前缀 `Domains.*` ↔ `gui.dom.*`（`10-design-overview.md:408`）。下表 zh / en 两列即要写进 `Strings/zh-CN/Resources.json` 与 `Strings/en-US/Resources.json` 的值；行号为两份字典里的同一行。

例外有两个。一是 `Domains.DepLabel`：它的值取自 `gui.rp.thDepends`——Vue 模板的层间连接符实际显示的就是这个键（`DomainsSection.vue:360`），不是同名的 `gui.dom.depLabel`（死键，en 值不同，见 §4.4）。原生不直接用 P2 的 `Report.ThDepends`（`gui.rp.*` 归 P2，`10-design-overview.md:405`），理由见 R-P4-11。二是表末的 `PageDetail.NavDomains`：Vue 键是 `gui.detail.navDomains`，按前缀对应它的原生键名落在 `PageDetail.*`（P2 的前缀）下，不是 `Domains.*`；值照 Vue 逐字，但由 P4 入表（§3.1）。

本表的 en 来源全部是 `en.mjs` 同键；§4.3 新增键的 en 来源见该节。实施记录的串表增量表（`10-design-overview.md:420`）照此登记。

### 4.1 搬运键（42 个，两语言逐字）

| 原生键 | Vue 键（行） | zh | en | 用在哪 |
|--------|--------------|----|----|--------|
| `Domains.Title` | `gui.dom.title`（324） | 领域视图 | Domain view | 分区标题 |
| `Domains.Refresh` | `gui.dom.refresh`（326） | 刷新 | Refresh | 刷新钮 |
| `Domains.Refreshing` | `gui.dom.refreshing`（318） | 刷新中… | Refreshing… | 刷新进行中的钮文案 |
| `Domains.RefreshTip` | `gui.dom.refreshTip`（325） | 重读项目 doc-center.json 与设计文档（手编 profiles/<激活>/doc-center.json 后点此生效） | Re-read the project's doc-center.json and design docs (click after hand-editing profiles/<active>/doc-center.json) | 刷新钮提示 |
| `Domains.NoDocsActive` | `gui.dom.noDocsActive`（319） | 该项目还没有设计文档——用 /design 生成后可在此查看领域结构 | No design docs yet for this project — generate them with /design and the domain structure appears here | 空态（已激活或有栈） |
| `Domains.NoDocsInactive` | `gui.dom.noDocsInactive`（320） | 项目未激活——到「激活」分区激活后可在此查看领域结构 | Project not activated — activate it in the "Activation" section and the domain structure appears here | 空态（未激活） |
| `Domains.Overview` | `gui.dom.overview`（327） | 领域全景 | Domain overview | 面包屑根 |
| `Domains.CrumbLabel` | `gui.dom.crumbLabel`（373） | 领域视图层级 | Domain view hierarchy | 面包屑容器的可访问名 |
| `Domains.OverviewInfo` | `gui.dom.overviewInfo`（328） | 领域全景：域按分层组织，层间自上而下依赖；点击域卡进入域详情——领域对象清单 / 流程与模块引用 / 聚合根实体 | Domain overview: domains are organized in layers; upper layers depend on lower ones. Click a domain card for details — object list / flows & module refs / aggregate entities | L1 说明条 |
| `Domains.OverviewTitle` | `gui.dom.overviewTitle`（329） | 领域全景 · {n1} 个领域 · {n2} 层 | Domain overview · {n1} domains · {n2} layers | L1 标题（n1=域数，n2=层数） |
| `Domains.DefaultLayer` | `gui.dom.defaultLayer`（308） | 业务域 | Business domains | `layer` 空白时的层名 |
| `Domains.NDomainsInLayer` | `gui.dom.nDomainsInLayer`（331） | {n1} 个领域 | {n1} domains | 层头计数（层内域数 > 1 才显示） |
| `Domains.DepLabel` | `gui.rp.thDepends`（260） | 依赖 | Depends | 层间连接符标签（Vue 模板实际显示的键，`DomainsSection.vue:360`） |
| `Domains.NObjects` | `gui.dom.nObjects`（309） | {n1} 对象 | {n1} objects | 域卡副标、依赖图节点副标 |
| `Domains.NSubfuncs` | `gui.dom.nSubfuncs`（310） | {n1} 子功能 | {n1} sub-functions | 同上 |
| `Domains.NSpine` | `gui.dom.nSpine`（311） | {n1} 主线卡 | {n1} spine cards | 同上 |
| `Domains.NodeTip` | `gui.dom.nodeTip`（321） | {n1}——{n2}，点击进入域详情 | {n1} — {n2}; click for domain details | 域卡提示（n1=域名，n2=副标） |
| `Domains.DepGraphTitle` | `gui.dom.depGraphTitle`（332） | 域间依赖（related 解析） | Cross-domain dependencies (from related) | 依赖图标题 |
| `Domains.DepHint` | `gui.dom.depHint`（333） | 实线=本域依赖对方；虚线=对方引用/调用本域；分组与上方分层一致 | Solid = this domain depends on the other; dashed = the other references/calls this one; grouping matches the layers above | 依赖图提示 |
| `Domains.LayerDepLegend` | `gui.dom.layerDepLegend`（334） | 层间依赖 | Inter-layer dependencies | L1 图例首项 |
| `Domains.BackToOverview` | `gui.dom.backToOverview`（335） | ← 返回全景 | ← Back to overview | L2 返回钮 |
| `Domains.SwitchTo` | `gui.dom.switchTo`（322） | 切换到 {n1} | Switch to {n1} | 切域钮提示 |
| `Domains.ObjectsTitle` | `gui.dom.objectsTitle`（336） | 领域对象清单 | Domain objects | 面板 A 标题、页面导航项 |
| `Domains.NTables` | `gui.dom.nTables`（317） | {n1} 张表 | {n1} tables | 面板 A 副标末段 |
| `Domains.Aggregate` | `gui.dom.aggregate`（312） | 聚合根 | aggregate | 对象图聚合根节点第二行、图例 |
| `Domains.Entity` | `gui.dom.entity`（338） | 实体 | entity | 图例、下属行类型 |
| `Domains.Child` | `gui.dom.child`（339） | 子实体 | child entity | 图例、下属行类型 |
| `Domains.NoRelations` | `gui.dom.noRelations`（316） | 该域文档未记录对象间关系——仅列对象 | This domain's docs record no object relations — objects listed only | 对象图无边时的说明 |
| `Domains.FishboneTitle` | `gui.dom.fishboneTitle`（340） | 流程与模块引用 | Flows & module refs | 面板 B 标题、页面导航项 |
| `Domains.FishboneSub` | `gui.dom.fishboneSub`（341） | 列 = 主线串接卡；上排 = 子功能、下排 = 支撑（按 col 对齐脊柱列）；点击主干节点定位同名实体卡 | Columns = spine cards; top row = sub-functions, bottom row = support (aligned to spine columns); click a spine node to locate its entity card | 面板 B 副标 |
| `Domains.Subprocess` | `gui.dom.subprocess`（342） | 子流程 | subflows | 上排标签、图例 |
| `Domains.Support` | `gui.dom.support`（343） | 支撑 | support | 下排标签、图例 |
| `Domains.Relation` | `gui.dom.relation`（344） | 关联 | relation | L2 关联行标签、鱼骨图例 |
| `Domains.BaseData` | `gui.dom.baseData`（345） | 基础数据 | base data | 鱼骨图例 |
| `Domains.LocateEnt` | `gui.dom.locateEnt`（323） | 定位实体卡：{n1} | Locate entity card: {n1} | 有同名实体卡的主干节点提示 |
| `Domains.AggregateCount` | `gui.dom.aggregateCount`（346） | 聚合根（{n1}） | Aggregates ({n1}) | 实体卡区标题 |
| `Domains.RelLabel` | `gui.dom.relLabel`（347） | 关系 | relation | 实体卡展开行标签 |
| `Domains.ChildrenLabel` | `gui.dom.childrenLabel`（348） | 下属 | children | 实体卡展开行标签 |
| `Domains.CondLabel` | `gui.dom.condLabel`（349） | 条件 | condition | 实体卡展开行标签 |
| `Domains.EntsTitle` | `gui.dom.entsTitle`（351） | 聚合根实体 | Aggregate entities | 页面导航项 |
| `Domains.PageNav` | `gui.dom.pageNav`（350） | 页面导航 | Page navigation | 页面导航条标签 |
| `PageDetail.NavDomains` | `gui.detail.navDomains`（371） | 领域 | Domains | 「领域」锚点胶囊的文字（分区登记行的胶囊键）；键名在 P2 的前缀下、由 P4 入表（§3.1） |

### 4.2 复用的既有原生键（不新增）

| 原生键 | 值（zh / en） | 用在哪 | 证据 |
|--------|---------------|--------|------|
| `Common.Loading` | 加载中… / Loading… | 加载态 | `Strings/zh-CN/Resources.json:20` |

### 4.3 新增原生键（Vue 字典里没有对应键；7 个）

前三个是新写的句子或取自别的功能域的值；后四个是把 Vue 模板里的字面量格式收进串表，zh 与 Vue 模板逐字相同。新增句子遵守 ER-04（`.claude/rules/engine-rules.md:26`：直白、有信息量、给下一步）。en 来源：`Domains.Unreadable`、`Domains.EngineDown` 取 `en.mjs` 同键；其余 5 个（`Domains.LoadFailed` 与 4 个格式键）没有可照搬的 en，是本轮补译，实施记录的串表增量表里写「补译」（D-WN-20.4，`10-design-overview.md:416`）。

| 原生键 | zh | en | 来源与理由 |
|--------|----|----|------------|
| `Domains.LoadFailed` | 领域视图加载失败——点「刷新」重试；如果一直出现，详情见诊断日志。 | Failed to load the domain view — click "Refresh" to retry; if it keeps happening, see the diagnostic log. | 新写的句子（Vue 首次加载失败时没有任何提示，见 §9.2 #5）；句式对齐 P1 的 `PageList.LoadFailed`（`Strings/zh-CN/Resources.json:31`、`Strings/en-US/Resources.json:31`）；en 补译 |
| `Domains.Unreadable` | 项目仓不可读——检查路径或 doctor 后重试 | Project repo unreadable — check the path or run doctor and retry | 值逐字取 `gui.ops.unreadable`（`lang/zh-CN.mjs:14`、`lang/en.mjs:14`）；分区自有一键，沿 P1 添加页返回链接的做法（`PageAdd.Back` 的值取自详情页的 `gui.detail.back`，`02-impl-pages.md:55`） |
| `Domains.EngineDown` | 引擎不可用 | Engine unavailable | 值逐字取 `gui.app.engineDown`（`lang/zh-CN.mjs:379`、`lang/en.mjs:379`；与 P1 `PageList.EngineDown` 同值，`Strings/zh-CN/Resources.json:50`） |
| `Domains.RibTip` | `{n1}——{n2}（{n3}）` | `{n1} — {n2} ({n3})` | Vue 模板字面量 `` `${u.name}${u.desc ? '——' + u.desc : ''}（${u.code}）` ``（`DomainsSection.vue:432`、`:447`）；n1=名称、n2=说明、n3=编码 |
| `Domains.RibTipNoDesc` | `{n1}（{n2}）` | `{n1} ({n2})` | 同上，肋卡没有说明时；n1=名称、n2=编码 |
| `Domains.ChildTypeParens` | `（{n1}）` | `({n1})` | Vue 模板里的全角括号字面量（`DomainsSection.vue:477`）；n1=类型键的值 |
| `Domains.ChildRelation` | ` — {n1}` | ` — {n1}` | Vue 模板字面量「空格、长横、空格」接关系原文（`DomainsSection.vue:477`）；n1=下属对象的 `relation` |

键数核对：串表 142 → 142 + 42（§4.1）+ 7 = **191** 键（未计 P2、P3 的增量；`PageDetail.NavDomains` 算在这 42 个里）。`node engine/gui-winui/tools/check-res-keys.mjs` 应报「191 键成对」（P2、P3 落地后再加它们的增量）。占位符全是 `{n1}` 起连续编号，与 `PageBase.S(key, args)` 的顺序替换语义一致（`Views/PageBase.cs:21-27`）。

### 4.4 不搬的 Vue 键（5 个）

| Vue 键（行） | 原因 |
|--------------|------|
| `gui.dom.depGraphFailed`（313） | mermaid 未就绪的降级文案；原生没有「未就绪」态（`00-roadmap.md:67`） |
| `gui.dom.objGraphFailed`（314） | 同上 |
| `gui.dom.objGraphFailedToast`（315） | 同上 |
| `gui.dom.objGraphRendering`（337） | 对象图与 L2 一次画完，没有「渲染中」态 |
| `gui.dom.depLabel`（330） | 死键（全源码 0 命中）。zh 值「依赖」与界面实际显示的 `gui.rp.thDepends` 相同，但 **en 值不同**：`gui.dom.depLabel` 是 `depends on`，`gui.rp.thDepends` 是 `Depends`（`lang/en.mjs:330`、`lang/en.mjs:260`）。原生显示的是 Vue 现在显示的「依赖 / Depends」，所以取 `gui.rp.thDepends`（§4.1），这个键不搬 |

计数自洽：字典 45 个 `gui.dom.*` = §4.1 的 40 个 + §4.4 的 5 个；§4.1 另有 1 个 `gui.rp.thDepends` 与 1 个 `gui.detail.navDomains`，所以 §4.1 共 42 行。

### 4.5 代码里允许的字面量（语言无关的分隔符，沿 P1 先例）

| 字面量 | 用在哪 | 先例 |
|--------|--------|------|
| ` · ` | 面板 A 副标三段拼接、聚合根节点第二行 | `ViewModels/ProjectListViewModel.cs:237` |
| ` [`、`]` | 对象节点首行的条件后缀（对齐 mermaid 标签写法 `Name [cond]`，`DomainsSection.vue:218-220`） | — |
| 空格 | 层头「序号 层名」 | — |

除此以外的用户可见字符串一律经 `S()` 取串。层序号是普通数字，不出现 `❶`。

## 5. 消费的接口

### 5.1 端点（只此一个）

| 项 | 内容 |
|----|------|
| 方法与路径 | `GET /api/projects/{id}/funcview`；`id` 匹配 `[0-9a-f]+`（`server.js:328`） |
| 请求体 | 无 |
| 成功 | HTTP 200，`{"ok":true,"result":{...}}`（`server.js:194`） |
| 项目未注册 | HTTP 404，`{"ok":false,"error":"项目不在注册表中"}`（`server.js:187`；`engine/cli/lib/lang/zh-CN.js:299`） |
| 引擎不可用 | HTTP 503，`error` 为引擎根校验短句（`server.js:104-110`、`:199`）；本轮实测 zh「缺少 engine-manifest.json（引擎根标记）：<路径>（E-ROOT-2）」、en「engine-manifest.json missing (engine root marker): <path> (E-ROOT-2)」 |
| 写副作用 | 首次访问可能在项目仓写入 `profiles/<激活>/doc-center.json`（`lib/doccenter.js:591`）。按写类操作对待：隔离验证只对临时副本做；实施记录如实登记 |
| 缓存 | 响应带 `Cache-Control: no-store`（`server.js:121`）；客户端不做任何缓存，每次取数都请求 |
| 超时 | 沿 `EngineApi` 的 30 秒（`Infrastructure/EngineApi.cs:77`） |

另：分区判断空态与不可读用的是总览行的 `IsError`、`Active`、`Stacks`（`ProjectOverviewRow`，`Infrastructure/EngineApi.cs:44-56`），由宿主下发给分区（分区契约「输入是总览行」，`10-design-overview.md:198`）；P4 自己不请求总览。

### 5.2 响应形状（照 `lib/doccenter.js` 实现与本轮抓到的真实载荷）

`result` 正常时是一个对象：

| 路径 | 类型 | 缺省 / 说明 |
|------|------|--------------|
| `domains` | 对象：键 → 域 | 键序即域序。缺省 `{}` |
| `domains[k].name` | 字符串 | 空或非字符串 → 用键 `k` |
| `domains[k].layer` | 字符串 | 空白 → `Domains.DefaultLayer` |
| `domains[k].related` | 字符串 | 缺省 `""` |
| `domains[k].fishbone.spine[]` | `{code, name, desc}` | 三个字段都按字符串读，缺省 `""` |
| `domains[k].fishbone.upperRibs[]` | `{code, name, desc, col}` | `col` 非数字 → 0 |
| `domains[k].fishbone.lowerRibs[]` | `{code, name, desc, col, cat}` | `cat` 缺省 `""`；取值 `base` / `platform` / 其余 |
| `domainDetails[k].description` | 字符串 | 缺省 `""` |
| `domainDetails[k].tablePrefix` | 字符串 | 缺省 `""` |
| `domainDetails[k].tableCount` | 数 | 非数字 → 0 |
| `domainDetails[k].aggregateRoot` | 字符串 | 原生不消费（图里聚合根取「首个 aggregate 对象」，与 Vue 一致，`DomainsSection.vue:211`） |
| `domainDetails[k].objects[]` | `{name, table, type, relation, parent, condition}` | 字符串字段缺省 `""`（`parent` 缺省 `null`） |

真实数字（本轮隔离实例抓取，§12）：rich 样本 5 域 / 4 层 / 每域主线 1 列、对象 3–5 个、`related` 5 个域都有（其中一个是占位 `—`）；fallback 样本 4 域 / 3 层、上排 0–2 个、`domainDetails` 为空；大仓样本单域 60 对象、主线 40 列、`tableCount` 为 0、`tablePrefix` 为空串。

### 5.3 弱契约容错读取规则（`FuncViewParser`）

原则：**任何形状不符都降级为缺省值并记一条日志，绝不抛异常、绝不让整个分区进失败态**。Vue 对同样的数据不会崩，只是显示退化；原生保持「不崩」，退化方式逐条列在 §9.2 #8。

| 情形 | 原生处理 |
|------|----------|
| `result` 不是对象（字符串 / 数组 / 布尔 / 数字 / 缺失） | 视为空契约（域数 0），走空态 |
| `domains` 不是对象 | 视为 `{}` |
| 某个域的值不是对象 | **跳过该域**并记日志（Vue 会渲染出名字是 `0`、`1` 的退化卡，原生不照搬） |
| `fishbone` 不是对象 | 按 `{spine:[],upperRibs:[],lowerRibs:[]}` |
| `spine` / `upperRibs` / `lowerRibs` 不是数组 | 按空数组；数组里不是对象的项跳过 |
| `col` 是负数或大于列数 | 与 Vue 同：负数按 0，越界收拢到末列 |
| `domainDetails` 不是对象或某个值不是对象 | 该域无详情 |
| `objects` 不是数组；项不是对象 | 按空数组；跳过非对象项 |
| `type` 不是三个合法值之一 | 按 `entity`（图与图例），原始值不显示 |
| `parent` 等于自身 `name` | 视为没有 `parent`（进 `relation` 分支）；Vue 会画出自环，原生不画 |
| `parent` 指向不存在的对象名 | 边从聚合根出发，标签仍是「1:N」（与 Vue 同） |
| 对象表里有重名 | 按名找宿主时取对象序里的**第一个**同名对象（对齐 Vue 的 `objects.find`，`DomainsSection.vue:226`） |
| `parent` 链成环 | 按对象序逐个求深度；求深度时沿宿主链上溯，回到本轮已经过的对象即判定成环，把**那个被重访到的对象**改挂到聚合根（深度 1，边从聚合根出发、标签仍是「1:N」），环上其余对象沿链挂接。Vue 会画出逆向边，原生不画。规则全文见 §6.6 第 2 步 |
| 数字字段是数字字符串（如 `"12"`） | 接受，按数字解析；失败按 0 |
| 顶层键名大小写 | 只认 camelCase（与 Vue 同；服务端对手编文件原样透传，不会改键名） |

日志：每类形状问题合并成一条 `ServerHost.Log`（问题类别 + 出现次数 + 首个 JSON 路径）。

空态判定（逐字对齐 `DomainsSection.vue:349`）：域数为 0 时，总览行 `Active` 非空 **或** `Stacks` 非空数组 → `Domains.NoDocsActive`；否则 `Domains.NoDocsInactive`。两个字段来自宿主下发的 `ProjectOverviewRow`（`Infrastructure/EngineApi.cs:44-56`）。

### 5.4 错误短句怎么呈现

| 情形 | 呈现 |
|------|------|
| `EngineApiException` 且状态码 503 | 失败态：`Domains.EngineDown`（主文本）+ 服务端短句原样（副文本）。503 是仅有的两个有分流意义的状态码之一（D-WN-18.4，`10-design-overview.md:300-301`）。与 P1 列表页的差别：P1 在 503 时只显示键文案、不显示服务端短句（`ViewModels/ProjectListViewModel.cs:261`）；这里短句也显示，因为短句里有具体原因（本轮实测为「缺少 engine-manifest.json（引擎根标记）：<路径>（E-ROOT-2）」）。`StatePanel` 的失败态有主文本与可选副文本两个槽（`Text` / `SubText`，`11-design-p2.md:759`）：主文本给 `Domains.EngineDown`，副文本给服务端短句（§9.1 核对项 4） |
| `EngineApiException` 其它状态码（含 404） | 失败态：服务端短句原样，不翻译、不截断、不加前缀（D-WN-15.10，`10-design-overview.md:223`） |
| 404（项目已不在注册表） | 不另做「已不存在」态：那是详情页页面级的态，由 P2 在总览里找不到该项目时统一处理（`10-design-overview.md:204`、`:302`）。分区只显示服务端短句「项目不在注册表中」。在本应用内这条分支实际走不到（摘除项目由列表页发起并回列表），冒烟不覆盖 |
| 其它异常（连接失败、超时、载荷无法解析） | 失败态：`Domains.LoadFailed`；异常类型、消息、栈首帧写日志（D-WN-15.9，`10-design-overview.md:222`） |
| 已有内容时刷新失败 | 内容不动；短句经 `host.ShowMsg(InfoBarSeverity.Error, 短句)` 发到页面消息条（错误级，手动关）。503 这一条冒烟覆盖得到（§7.2 S21） |

失败态不加「重试」钮（`StatePanel` 约束「不默认加『重试』钮」，`10-design-overview.md:249`）；分区头上的「刷新」就是重试入口。

### 5.5 `Infrastructure/EngineApi.Domains.cs`（P4 新增）

- `EngineApi` 改 `partial` 由 P2 先做（D-WN-18.1）；P4 在 `Infrastructure/EngineApi.Domains.cs` 里加：
  - 取数方法：入参项目 id 与 `CancellationToken`；走既有私有 `SendAsync`（`Infrastructure/EngineApi.cs:144-163`）取 `result` 的 `JsonElement` 深拷贝；返回 `FuncView`（全可缺省 record，字段同 §5.2）。
  - 解析器：纯函数，输入 `JsonElement`，输出 `FuncView` 与形状告警计数；规则见 §5.3。**不调用 `Deserialize<T>` 解析载荷**。
- DTO（全部是 `record`，全部字段有缺省值）：`FuncView(Domains, ShapeWarnings)`、`DomainNode(Key, Name, Layer, Related, Fishbone, Detail)`、`Fishbone(Spine, UpperRibs, LowerRibs)`、`SpineStage(Code, Name, Desc)`、`Rib(Code, Name, Desc, Col, Cat)`、`DomainDetail(Description, TablePrefix, TableCount, Objects)`、`DomainObject(Name, Table, Type, Relation, Parent, Condition)`。
- 验证要求（D-WN-18.3）：实施记录须附「对本轮抓到的 8 种真实形态的解析结果」——生成器 rich / 生成器 fallback / 孵化后空契约 / 未激活 / 仅栈 / 手编全字段 / 手编缺字段 / `module-docs` 为字符串（样本来源与复现步骤见 §12.2）。`engine/gui/test/funcview.test.js` 的夹具可作对照样本（`10-design-overview.md:435`）。

## 6. 原生实现选型

### 6.1 文件清单

| 文件 | 内容 |
|------|------|
| `Infrastructure/EngineApi.Domains.cs` | §5.5 |
| `ViewModels/DomainsSectionViewModel.cs` | 分区 VM：状态机（§3.3）、取数、域 / 层 / 边投影（§6.10 纯逻辑平移）、L2 视图模型、命令 |
| `ViewModels/DomainsGraphLayout.cs` | 两个纯布局函数（§6.4、§6.6）与调色板（§6.9）；无 UI 依赖 |
| `Views/Sections/DomainsSection.xaml(.cs)` | 分区控件：状态面板、L1、L2 的声明式部分；代码隐藏里按布局输出往 Canvas 上铺元素。分区私有的样式（域卡、主干卡）写在它的 `Resources` 里，`BasedOn` P1 的 `LayeredButtonBaseStyle`，不新增字典文件 |
| `Strings/{zh-CN,en-US}/Resources.json` | §4 |
| `tools/smoke-ui/Program.cs` | §7 |

`DomainsGraphLayout` 是纯静态类，不继承任何 XAML 类型，所以**不**归「自写布局 `Views/<名>Layout.cs`」那一类（那一类指 `NonVirtualizingLayout` 子类，`10-design-overview.md:364`），放 `ViewModels/` 与分区 VM 同目录；类名后缀 `Layout` 在这里指「图的布局算法」。两个函数的签名只有 double / int / record，不出现 `UIElement`，§6.15 的升级因此不用重写它们。

不改：`NavigationRegistry.cs`、`MainWindow.xaml(.cs)`、`PageBase.cs`、`AdaptiveGridLayout.cs`、`WrapLayout.cs`、`App.xaml`、`tools/smoke-ui.ps1`、`tools/smoke.ps1`。P4 需要的按钮观感用分区自己的资源字典里 `BasedOn` P1 样式的新样式表达（不改 P1 样式本身）。

### 6.2 分区骨架与四态

```
SectionBox（Prefix=Dom → 根 DomSection、标题 DomTitle）
 ├─ 工具区：刷新钮（QuietButtonStyle，FontSize 12，Padding 8,3；Id DomRefreshBtn）
 ├─ StatePanel（Prefix=Dom → DomState；主文本 DomStateText；失败态可带副文本）：加载 / 空 / 失败
 ├─ L1 容器（Visibility 绑定状态）
 └─ L2 容器（Visibility 绑定状态）
```

`SectionBox` 与 `StatePanel` 的属性名取 P2 设计 §4.10（`11-design-p2.md:758-759`）：前者是 `Prefix`、`Title`、`Tools`、`Content`，标题的 AutomationId 是 `{Prefix}Title`；后者是 `Prefix`、`State`、`Text`、`SubText`，AutomationId 是 `{Prefix}State` 与 `{Prefix}StateText`。`IProjectSection.AnchorTarget` 返回分区标题 `DomTitle`（`TextBlock`）——「领域」胶囊点击后的滚动目标就是它（`11-design-p2.md:126`、`:589`）。

四态都用 P2 的 `StatePanel`：加载态是 `ProgressRing` 加缺省的 `Common.Loading`，失败态是调用方给的文本加可选副文本（`11-design-p2.md:759`）。本文只定每个态往哪个槽里放什么，外观随 `StatePanel`：

| 态 | `StatePanel` 的状态 | `Text` | `SubText` |
|----|---------------------|--------|-----------|
| 加载 | 加载 | 缺省（`Common.Loading`） | — |
| 空 | 空 | `Domains.NoDocsActive` / `Domains.NoDocsInactive` | — |
| 失败 | 失败 | 服务端短句原样，或 `Domains.LoadFailed`（§5.4） | — |
| 引擎不可用（503） | 失败 | `Domains.EngineDown` | 服务端短句（§5.4） |
| 不可读 | 失败 | `Domains.Unreadable` | — |

Vue 的空态居中、左右留白 30（`.empty`，`styles.css:165`），不可读提示是红字（`OpsSection.vue:42-44` 的 `.err-msg`）；原生这两处的观感由 `StatePanel` 定，本文不另写样式。不可读态下刷新钮禁用；分区标题与刷新钮在四态下都显示。

### 6.3 L1 领域全景

自上而下：

| 区 | 控件与布局 | 文案 / 数据 |
|----|------------|-------------|
| 面包屑 | 横向 StackPanel；可访问名 = `Domains.CrumbLabel`；Id `DomCrumbBar`；当前项 `TextBlock` Id `DomCrumbCurrentText`，`BodyStrongTextBlockStyle` | `Domains.Overview` |
| 说明条 | `Border`：底 `SubtleFillColorSecondaryBrush`、左边 3 宽 `AccentFillColorDefaultBrush`、圆角 8、内边距 18,10；文字 `HintTextBlockStyle`；Id `DomOverviewInfoText` | `Domains.OverviewInfo` |
| 架构卡 | `Border`，`SectionBorderStyle`；Id `DomArchBox` | — |
| 架构标题 | 居中 `SubtitleTextBlockStyle`；Id `DomOverviewTitle` | `Domains.OverviewTitle`（n1=域数，n2=层数） |
| 层列表 | `ItemsRepeater` + `StackLayout`（纵向）；Id `DomLayerList`；项模板 Id `DomLayerSection`、可访问名 = 层名 | 每项：连接符（第 2 层起显示）+ 层框 |
| 连接符 | 居中竖排：`Rectangle` 2×16 + `Polygon`（下指三角，底 12、高 8）+ 标签；画刷 `TextFillColorSecondaryBrush`；标签 `CaptionTextBlockStyle` + SemiBold + 次要字色 | `Domains.DepLabel` |
| 层框 | `Border`：底与 2 宽描边用层色（§6.9），圆角 10，内边距 16,12,16,0（下内边距由域卡的下方外边距承担，对齐 Vue 的 `padding: 12px 16px 14px` + `gap: 14px`，`styles.css:439`、`:443`）；Id `DomLayerBox` | — |
| 层头 | 行内 `Border`（层徽标底色，圆角 6，内边距 12,3，下边距 12）：三个 `TextBlock`（序号、层名、计数），白字 `CaptionTextBlockStyle` + SemiBold；序号是 1 起的普通数字；Id `DomLayerHead`，计数 Id `DomLayerCountText` | 序号 层名；层内域数 > 1 才有计数 `Domains.NDomainsInLayer` |
| 域卡行 | `ItemsRepeater` + `WrapLayout`；Id `DomDomainList`；每项外边距 0,14,14,0 | 域卡 |
| 域卡 | `Button`，分区样式 `DomDomainBtnStyle`（`BasedOn LayeredButtonBaseStyle`，模板沿 P1 `LayeredButtonTemplate` 的三层结构，悬停层为白色 14% 不透明覆盖）；`MinWidth` 112、`MaxWidth` 220、`MinHeight` 62、内边距 16,10、圆角 8（对齐 `styles.css:445-450`）；Id `DomDomainBtn`、可访问名 = 域名；上一次进入过的域卡描边 2 宽白色（`styles.css:452`）；内容纵向两行、居中：域名 `BodyStrongTextBlockStyle`（最多 2 行，超出省略）、副标 `CaptionTextBlockStyle`（不透明度 0.78）；前景白色（§6.9） | 提示 `Domains.NodeTip`（n1=域名，n2=副标） |
| 依赖图块 | 有边才显示：上分隔线（`DividerStrokeColorDefaultBrush`）→ 标题 → 图框 → 提示 | — |
| 依赖图标题 | 居中，`CaptionTextBlockStyle` + SemiBold + 次要字色；Id `DomDepGraphTitle` | `Domains.DepGraphTitle` |
| 图框 | `Border`：`CardBackgroundFillColorDefaultBrush` 底、`CardStrokeColorDefaultBrush` 描边、圆角 8、内边距 12；内含 `Canvas`（§6.4）；Id `DomDepGraphBox`，可访问名 = 依赖图标题 | — |
| 提示 | `CaptionTextBlockStyle` + 次要字色；Id `DomDepHintText` | `Domains.DepHint` |
| 图例 | `ItemsRepeater` + `WrapLayout`，居中，项外边距 20,0,8,0；Id `DomLegendBar` | 首项：竖线 + 右下小三角的示意（`styles.css:468`）+ `Domains.LayerDepLegend`；其后每层一项：12×12 圆角 3 的层色块 + 层名（`DomainsSection.vue:378-379`） |

域卡行左对齐换行（Vue 是居中，差异见 §9.2 #4）。层框内域卡的先后 = 域在 `domains` 里的出现序。

### 6.4 域间依赖图（布局算法）

**画法**：一张 `Canvas`，自下而上四层——层框、连线、节点、（无标签）。连线是两个 `Path`（实线一组、虚线一组，`PathGeometry` 里每条边一个 `PathFigure`）加一个箭头 `Path`（全部实心三角），所以无论多少条边都只有 3 个矢量元素。节点与层框是 `Border` + `TextBlock`。

**布局**（纯函数，输入=层组序列、边、可用宽度 W；常量可微调，不变量不能破）：

| 常量 | 初值 | 含义 |
|------|------|------|
| `NODE_W` × `NODE_H` | 184 × 50 | 域节点 |
| `CORRIDOR_MIN` | 16 | 走廊最小宽 |
| `LANE_PITCH` / `LANE_INSET` | 12 / 6 | 车道间距 / 首车道离走廊左缘 |
| `ROW_GAP` | 12 | 同层相邻节点行的间距 |
| `CH_BASE` / `SUB_PITCH` | 10 / 6 | 行间通道基础高 / 子车道间距 |
| `BOX_PAD_Y` / `HEAD_H` / `HEAD_GAP` | 12 / 26 / 10 | 层框上下内边距 / 层头条高 / 层头条下间距 |
| `LAYER_GAP` | 14 | 相邻层框之间的额外间距 |
| `PAD` | 12 | 画布四周留白 |

步骤：

1. **列数**：`C = max(1, floor((W − 2·PAD − G) / (NODE_W + G)))`，G 初值 `CORRIDOR_MIN`。
2. **槽位**：第 ℓ 层第 k 个域（k 从 0 起）放在列 `k mod C`、层内行 `floor(k / C)`。槽左缘 `X(c) = PAD + G + c·(NODE_W + G)`。走廊 j（j = 0…C）是槽 j 左侧宽 G 的竖条；j = C 的走廊在最右一列右侧。画布宽 `= 2·PAD + G + C·(NODE_W + G)`，恒 ≤ W。
3. **视觉行**：把各层的层内行按（层序，层内行序）排成全局序列；层框高 = `BOX_PAD_Y + HEAD_H + HEAD_GAP` + 各行 `NODE_H + ROW_GAP` + 各行下通道高 + `BOX_PAD_Y`。
4. **每条边的端口与走廊**：目标列 ≤ 源列时，源走**左**端口、目标走**右**端口，出发走廊 a = 源列、到达走廊 b = 目标列 + 1；否则源走**右**端口、目标走**左**端口，a = 源列 + 1、b = 目标列。a = b 称为直达边（相邻列）。
5. **行间通道**：目标在源下方 → 取目标行上方的通道；目标在源上方 → 取目标行下方的通道；同行 → 取该行下方的通道。
6. **水平段子车道**（非直达边）：同通道内按边序首次适配——与已占某子车道的边在走廊区间 `[min(a,b), max(a,b)]` 上开区间相交，就另起一道。通道高 `= CH_BASE + SUB_PITCH × 子车道数 + (下一行属于另一层 ? LAYER_GAP + 2·BOX_PAD_Y : 0)`；第 s 子车道的 y = 通道顶 + 3 + `SUB_PITCH·s`。
7. **折点**：直达边的折点 y = 目标端口 y；非直达边的折点 y = 它的子车道 y。
8. **竖直段**：出边干线按（源，侧，线型）合并，y 区间 = 源端口 y 与该组各边折点 y 的包络；入边短桩按（目标，侧，线型）合并，只含非直达边，区间 = 目标端口 y 与各边折点 y 的包络。同一个枢纽不管发出多少条边，每侧每线型只有一条干线。
9. **走廊内车道**：每条走廊的竖直段按长度降序首次适配——y 开区间相交者不同道。各走廊道数的最大值记 `maxLanes`；`G′ = CORRIDOR_MIN + LANE_PITCH × max(0, maxLanes − 1)`；G′ ≠ G 时令 G ← G′ 回到第 1 步；最多 6 轮。结束后按最后的 G 再算一次 C 并完成第 2–9 步；车道在走廊内居中，车距 `= min(LANE_PITCH, (G − 2·LANE_INSET) / (道数 − 1))`（只有一条道时取走廊中线）——车道永远落在走廊内。
10. **折线**：源端口 →（干线车道 x，源端口 y）→（干线车道 x，折点 y）→［非直达：（短桩车道 x，折点 y）→（短桩车道 x，目标端口 y）］→ 目标端口。同行直达边中间两点重合，退化成一条直线。箭头在目标端口：进左端口朝右，进右端口朝左（三角底 10、高 8，实心）。
11. **层框与层头**：每个层框横跨整个网格宽；层头徽标放在 `X(0) + 4` 起、宽 ≤ `NODE_W − 8`、高 `HEAD_H`，只写层名（图里的组标题对齐 mermaid 子图标题，不带序号与计数）。

不变量（实施移植后按 §12.4 的夹具自查一遍）：

| 编号 | 不变量 |
|------|--------|
| I1 | 折线只有水平段与垂直段 |
| I2 | 任何线段不进入任何节点矩形内部 |
| I3 | 折点不落在节点内部 |
| I4 | 同走廊同车道的竖直段 y 开区间互不相交 |
| I5 | 同通道同子车道的水平段走廊区间开区间互不相交 |
| I6 | 画布宽 ≤ W |
| I7 | 竖直段不穿任何层头徽标区 |

节点：`Border`（域卡底色，圆角 8）内两行——域名 `BodyStrongTextBlockStyle` + SemiBold、副标 `CaptionTextBlockStyle`（不透明度 0.78），白字，超出省略；域名行去掉括号及其内容（对齐 `DomainsSection.vue:144`）。副标同域卡。标题 `TextBlock` 带 Id `DomNodeText` 与可访问名 = 去括号后的域名。节点不响应点击。

线型：`StrokeThickness` 1.5，`StrokeLineJoin="Round"`；虚线组 `StrokeDashArray="4 3"`；画刷 `TextFillColorSecondaryBrush`；箭头同画刷实心。

### 6.5 L2 域详情

| 区 | 控件与布局 | 文案 / 数据 |
|----|------------|-------------|
| 头行 | 左：横向容器 Id `DomCrumbBar`、可访问名 `Domains.CrumbLabel`，内含全景链接（`HyperlinkButton`，Id `DomCrumbOverviewLink`）、分隔 `FontIcon` `\uE76C`（12 号、次要字色）、当前域名（`TextBlock`，Id `DomCrumbCurrentText`，`BodyStrongTextBlockStyle`）；右：返回钮（`QuietButtonStyle`，Id `DomBackBtn`） | 链接文案 `Domains.Overview`；返回钮 `Domains.BackToOverview` |
| 切域条 | `ItemsRepeater` + `WrapLayout`；Id `DomSwitchBar`；项外边距 0,6,6,0（Vue `gap: 6px`，`styles.css:470`） | 每域一个 `Button`（Id `DomSwitchBtn`，可访问名 = 域名，`CaptionTextBlockStyle`，内边距 10,3，圆角 4）：左侧 3 宽竖条用域色；当前域：域卡底色 + 白字 + 竖条转白（`styles.css:471-475`）；提示 `Domains.SwitchTo` |
| 页面导航条 | 横向 StackPanel，**没有任何面板项时整条隐藏**；Id `DomPageNavBar` | 标签 `Domains.PageNav` + 最多三个 `QuietButtonStyle` 小钮：Id `DomPageNavObjectsBtn` / `DomPageNavFishboneBtn` / `DomPageNavEntsBtn`，文案依次 `Domains.ObjectsTitle` / `Domains.FishboneTitle` / `Domains.EntsTitle` |
| 域区块 | `Border`：`CardBackgroundFillColorDefaultBrush` 底、1 宽 `CardStrokeColorDefaultBrush` 描边、**左 3 宽用域色**、圆角 10、内边距 14,12（`styles.css:536`） | — |
| 域头 | 域名（`BodyStrongTextBlockStyle`，字色 = 域色；Id `DomCtxNameText`）+ 层名（`CaptionTextBlockStyle` + 次要字色；Id `DomCtxLayerText`） | — |
| 职责 | `TextBlock`（`CaptionTextBlockStyle` + 次要字色，换行；Id `DomCtxDutyText`）；`description` 空则不显示 | `domainDetails[k].description` |
| 关联行 | 横向：标签（`TextBlock`，Id `DomRelLabelText`，文案 `Domains.Relation`，次要字色）+ `ItemsRepeater`（Id `DomRelBar`）+ `WrapLayout`（项外边距 0,4,4,0，Vue `gap: 4px`，`styles.css:542`；芯片 `ChipBorderStyle` + `ChipPlainStyle`）；拆段结果为空则整行不显示 | `related` 拆出的各段原文 |

页面导航条没有「当前项」高亮（Vue 的 `active` 只随点击变，本就是假状态；页内条不跟踪滚动）。

### 6.6 面板 A：领域对象清单与对象关系图

面板壳：`Border`（`CardBackgroundFillColorSecondaryBrush` 底、1 宽 `CardStrokeColorDefaultBrush`、圆角 8、内边距 14,12），上边距 10；Id `DomObjectsBox`。只在 `objects` 非空时显示。

| 区 | 控件 | 文案 / 数据 |
|----|------|-------------|
| 标题 | `BodyStrongTextBlockStyle`；Id `DomObjectsTitle` | `Domains.ObjectsTitle` |
| 副标 | `CaptionTextBlockStyle` + 次要字色；Id `DomObjectsSubText` | 三段用 ` · ` 连接：`description`（空则域名）、`tablePrefix`（空则省略）、`tableCount > 0` 时的 `Domains.NTables`（否则省略） |
| 图框 | 同 §6.3 图框；Id `DomObjectGraphBox`，可访问名 = 面板标题 | Canvas，布局见下 |
| 图例 | `ItemsRepeater` + `WrapLayout`，居中，项外边距 18,0,6,0（Vue `gap: 18px`，`styles.css:482`）；Id `DomObjectLegendBar`；图里一条边都没有时没有图例（对齐 `DomainsSection.vue:412` 的 `v-if="objSvg"`） | 三项：聚合根（蓝色块 `#2563eb`）、实体（绿色块 `#16a34a`）、子实体（紫色块 `#7c3aed`）各 12×12 圆角 3 + `Domains.Aggregate` / `Domains.Entity` / `Domains.Child`（`DomainsSection.vue:412-416`） |
| 说明 | 图里一条边都没有时显示；Id `DomObjectNoteText` | `Domains.NoRelations` |

**布局**（纯函数；常量：`NODE_W` 236、首行高 20、次行高 18、上下内边距各 6、`COL_GAP` 168、`ROW_GAP` 10、`PAD` 12、标签最大宽 150、标签高 18）：

1. 聚合根 = 首个 `type = aggregate` 的对象；没有就是首对象（`DomainsSection.vue:211`）。按名找宿主时取对象序里的第一个同名对象（`DomainsSection.vue:226` 的 `objects.find`）。
2. 深度（聚合根为 0；**按对象序逐个求，结果缓存**）。求对象 o 的深度：从 o 出发沿「宿主」上溯，把经过的对象记入本轮路径——
   - 走到聚合根、走到已有深度的对象、或走到没有宿主的对象（它的深度记 1）：停止；
   - 走到本轮路径里已经经过的对象：成环——把这个被重访到的对象改挂到聚合根（宿主 = 聚合根，深度 1），停止；
   - 然后沿路径倒推，每个对象的深度 = 它的宿主的深度 + 1。

   「宿主」= `parent` 非空、不等于自身名、且能在对象表按名找到的那个对象；三者任一不满足就没有宿主。这样定义之后恒有「宿主的深度 = 自身深度 − 1」，所以每条边只跨相邻两列。
3. 每个深度一列，列 x `= PAD + 深度·(NODE_W + COL_GAP)`；列内按契约对象序自上而下堆叠；节点高 = 20 +（有第二行 ? 18 : 0）+ 12；聚合根列相对最高列垂直居中，其余列顶对齐。
4. 画布宽 `= 2·PAD + (最大深度 + 1)·NODE_W + 最大深度·COL_GAP`；高 `= 2·PAD + 最高列高`。
5. 边：每个非聚合根对象一条。`parent` 非空（且不等于自身名）→ 从宿主（找不到则聚合根）出发，标签「1:N」；否则 `relation` 非空 → 从聚合根出发，标签 = `relation` 瘦身结果；两者都没有 → 无边（孤立节点照画）。每条边连接的深度恰好相差 1，所以直线全程落在两列之间的空隙里。
6. 边的端点：源右缘中点 → 目标左缘中点。箭头在目标端，朝右。
7. 标签：右缘距目标左缘 8，垂直居中于目标；最大宽 150、超出省略；块底色 = 图框底色（盖住从下面穿过的连线）。

`relation` 瘦身（逐函数平移 `DomainsSection.vue:177-181`）：取全角「（」之前的部分并去首尾空白；含点号则取点号后末段并去掉结尾的 `JSON`；**不做 16 字截断**（改由 150 宽上限 + 省略号承担，差异见 §9.2 #9）。

节点画法：

| 类型 | 底 | 描边 | 字 |
|------|----|------|----|
| 聚合根 | `#2563eb` | 3 宽：浅色主题 `#1d4ed8` / 深色主题 `#60a5fa` | 白色、SemiBold |
| 实体 | 浅 `#f0fdf4` / 深 `#0f2a1a` | 2 宽 `#16a34a` | 浅 `#14532d` / 深 `#bbf7d0` |
| 子实体 | 浅 `#f5f3ff` / 深 `#1e1636` | 1 宽 `#7c3aed` | 浅 `#3b0764` / 深 `#ddd6fe` |

圆角 6。首行：对象名（聚合根不加条件后缀；其余对象在 `condition` 非空时后接 ` [condition]`，`DomainsSection.vue:215-220`）；第二行：聚合根显示 `table` 与 `Domains.Aggregate` 用 ` · ` 连接（`table` 空则只有「聚合根」），其余对象只在 `table` 非空时显示 `table`。名字、表名、条件里的 `"`、`<`、`>` 去掉（对齐 `mmText`，`DomainsSection.vue:196`）。节点标题 `TextBlock` 带 Id `DomNodeText`、可访问名 = 对象名。

画法与 §6.4 相同：3 个矢量元素（实线 `Path` + 箭头 `Path`，标签是带底色的 `Border`）。

### 6.7 面板 B：流程与模块引用（鱼骨）

面板壳同面板 A（Id `DomFishboneBox`）。只在 `spine` 非空时显示。标题 Id `DomFishboneTitle`、副标 Id `DomFishboneSubText`（`Domains.FishboneTitle` / `Domains.FishboneSub`）。

**布局**（常量：列宽下限 150、上限 260、箭头格宽 40、左右内边距各 12；Vue 的列下限是 110、箭头格 48，`styles.css:488`、`:521`，这里取宽一点是为了少换行）：

1. n = `spine` 长度。
2. 若 `n·150 + (n−1)·40 ≤ 可用宽 − 24` → 单带，列宽 `= min(260, (可用宽 − 24 − (n−1)·40) ÷ n)`；否则列宽 150，每带列数 `= max(1, floor((可用宽 − 24 + 40) ÷ 190))`，主线按序切带（最后一带不满也左对齐，不拉伸）。
3. 每带一个 `Grid`（带的容器 Id `DomFishboneGrid`）：列定义交替为「主线列（列宽）」「箭头格（40）」，最后一个主线列后不再放箭头格；行定义五行 `Auto`——R0 上排标签、R1 上排肋卡、R2 主干卡、R3 下排肋卡、R4 下排标签。同一个 `Grid` 的行高在各列间共享，所以同一带里的主干卡天然等高。
4. 第 i 列：上排 = `col == i` 的 `upperRibs`（按序）；下排 = `col == i` 的 `lowerRibs`；`col` 负数按 0、≥ n 收拢到第 n−1 列（对齐 `DomainsSection.vue:261-265`）。
5. R1 的肋卡堆底对齐、R3 的肋卡堆顶对齐；堆是纵向 StackPanel，卡间距 6、左右内边距 8（`styles.css:494`）。R0 只在该列有上排时放「子流程」标签（对齐 `DomainsSection.vue:428`）；R4 只在该列有下排时放「支撑」标签（对齐 `DomainsSection.vue:454`）。
6. 脊柱线：宽 2 的 `Rectangle`，放在 R1–R3（`Grid.Row="1"`、`Grid.RowSpan="3"`），垂直拉伸、水平居中，画刷 `ControlStrokeColorDefaultBrush`，**最先声明**（在卡片之下）。主干卡上、下外边距各 16，所以脊柱线在这两段间隙里可见、在主干卡背后被盖住（Vue 的 `.fb-col-spacer`，`styles.css:490`、`:493`）；标签在 R0 / R4，线不穿过标签。
7. 箭头格：R2 内垂直居中的水平线（26×4）+ 右指三角（底 14、高 12），画刷 `TextFillColorSecondaryBrush`（`styles.css:522-523`）。
8. 带内各列共享行高 → 主干顶边自然对齐，不需要 Vue 的 `alignStages` 二次测量。

| 元素 | 控件 | 文案 / 数据 |
|------|------|-------------|
| 主干卡 | `Button`，分区样式 `DomStageBtnStyle`（三层模板，底为蓝色渐变）；圆角 8、内边距 14,10、最小高 56、左右外边距 10（`styles.css:497-499`）；Id `DomStageBtn`、可访问名 = 主线名；内容居中 | 编码（`CaptionTextBlockStyle`，不透明度 0.72）、名称（`BodyStrongTextBlockStyle`）、说明（`CaptionTextBlockStyle`，不透明度 0.8，`desc` 空则没有这一行） |
| 肋卡 | `Border`，圆角 6、内边距 10,5；Id `DomRibBox`、可访问名 = 肋名；白字 | 首行：一个 `TextBlock` 里两个 `Run`——编码（`CaptionTextBlockStyle`，不透明度 0.72，编码后两个空格）与名称（`CaptionTextBlockStyle` + SemiBold），整行单行超出省略；这个 `TextBlock` **显式设 `AutomationProperties.Name` = 肋名**（不设的话可访问名是「编码 名称」的拼接，按名找不到）；第二行：说明（`CaptionTextBlockStyle`，不透明度 0.8，换行，`desc` 空则没有）；提示 `Domains.RibTip` 或 `Domains.RibTipNoDesc`（`DomainsSection.vue:432`、`:447`） |
| 段标签 | `Border`（`CardBackgroundFillColorSecondaryBrush` 底、圆角 3、内边距 8,1，水平居中）里的 `CaptionTextBlockStyle` + SemiBold + 次要字色 | `Domains.Subprocess` / `Domains.Support` |
| 图例 | `ItemsRepeater` + `WrapLayout`，居中，项外边距 16,0,6,0，上分隔线；Id `DomFishboneLegendBar` | 固定四项（无论有没有下排，`DomainsSection.vue:459-464`）：子流程 `#f59e0b`、支撑 `#7c3aed`、关联 `#d97706`、基础数据 `#0d9488` + `Domains.Subprocess` / `Domains.Support` / `Domains.Relation` / `Domains.BaseData`，色块 10×10 圆角 2 |

肋卡底色：上排 `#f59e0b`；下排 `cat = base` → `#0d9488`、`cat = platform` → `#d97706`、其余 → `#7c3aed`（`styles.css:512-518`、`DomainsSection.vue:271`）。

主干卡点击：在实体卡里按名找第一张同名卡；找到 → 对它 `StartBringIntoView`（`VerticalAlignmentRatio = 0.5`）；找不到 → 无动作。提示：找到时 `Domains.LocateEnt`（n1=主线名），找不到时就是主线名（对齐 `DomainsSection.vue:439`）。

### 6.8 聚合根实体卡

| 区 | 控件 | 文案 / 数据 |
|----|------|-------------|
| 标题 | `CaptionTextBlockStyle` + SemiBold + 次要字色；Id `DomEntCountText` | `Domains.AggregateCount`（n1=实体卡张数） |
| 卡网格 | `ItemsRepeater` + `AdaptiveGridLayout`（`MinItemWidth` 280、列距 8、行距 8）；Id `DomEntList` | 实体卡 |
| 实体卡 | `Button`，`ProjectCardButtonStyle`（内容拉伸）；Id `DomEntBtn`、可访问名 = 对象名 | 首行：对象名（`MonoCaptionStyle` + SemiBold、正文色）+ 可展开时的折叠箭头 `FontIcon`（收起 `\uE70D`、展开 `\uE70E`，12 号）；表名芯片（`ChipBorderStyle` + `MonoCaptionStyle`，提示 = 表名；`table` 空则无） |
| 展开区 | 虚线分隔（1 宽 `Line`，`StrokeDashArray="4 3"`，画刷 `CardStrokeColorDefaultBrush`）+ 纵向 StackPanel；Id `DomEntDetailBox` | 见下 |

实体卡 = `type = aggregate` 的全部对象；一个都没有则只取首对象（`DomainsSection.vue:274-279`）。可展开 = `relation`、`condition` 至少一项非空，或有下属对象（`parent` 等于本卡对象名且不是它自己）。点击整卡切换展开 / 收起；不可展开的卡没有箭头、点击无动作。

展开区各行（标签在前：`CaptionTextBlockStyle` + 次要字色、右外边距 6，**每个标签 `TextBlock` 都带 Id `DomEntLabelText`**；值：`CaptionTextBlockStyle`、正文色、换行）：

| 行 | 出现条件 | 值 |
|----|----------|----|
| 关系 | `relation` 非空 | `Domains.RelLabel` + `relation` 原文 |
| 下属 | 每个下属对象一行 | `Domains.ChildrenLabel` + 对象名 + `Domains.ChildTypeParens`（灰字，括号里是类型键）+（`relation` 非空时）`Domains.ChildRelation` |
| 条件 | `condition` 非空 | `Domains.CondLabel` + `condition` 原文 |

下属对象的类型键：`child` → `Domains.Child`、`aggregate` → `Domains.Aggregate`、其余 → `Domains.Entity`。

### 6.9 色彩（图表类别色豁免登记表）

D-WN-17.3 要求图表硬编码色逐条登记明暗两套取值（`10-design-overview.md:284`）。下表即登记内容，实施记录原样抄录（登记先例：品牌色豁免，`02-impl-pages.md:113`）。色值由「色相 H + 饱和度 S + 明度 L」按 CSS HSL 定义换算（Vue 的换算函数在 `DomainsSection.vue:19-27`，变量在 `styles.css:16-24` 与 `:37-44`，用法在 `styles.css:439-452`）。

| 角色 | 深色主题 | 浅色主题 | 色相来源 | Vue 出处 |
|------|----------|----------|----------|----------|
| 域卡底（L1 域卡、切域钮当前态、依赖图节点） | H 45% 32% | H 50% 40% | 域色相：`(210 + i×137.5) mod 360`，四舍五入；i = 域序 | `styles.css:17-20`、`:38-40`、`:448`、`:473` |
| 域色（悬停描边、切域钮竖条、域名、域区块左边条） | H 45% 55% | H 50% 34% | 同上 | `styles.css:17-18`、`:38-39`、`:451`、`:472`、`:539`、`:536` |
| 选中域卡描边 | `#ffffff` | `#ffffff` | — | `styles.css:452` |
| 层框底 | L 26% 15% | L 55% 96% | 层色相：层名含「核心」217、「支撑」262、「基础数据」175、「通用」35、其余 215（`DomainsSection.vue:88`） | `styles.css:22-23`、`:42-43`、`:439` |
| 层框描边（2 宽） | L 26% 38% | L 55% 78% | 同上 | `styles.css:24`、`:44`、`:439` |
| 层头徽标底 | L 55% 42% | 同深色 | 同上 | `styles.css:441` |
| 图例层色点 | L 55% 45% | 同深色 | 同上 | `DomainsSection.vue:379` |
| 彩底上的文字 | `#ffffff` | `#ffffff` | — | `styles.css:441`、`:448`、`:499`、`:508` |
| 聚合根节点 | 见 §6.6 表 | 见 §6.6 表 | — | `DomainsSection.vue:184-195` |
| 实体节点 | 见 §6.6 表 | 见 §6.6 表 | — | 同上 |
| 子实体节点 | 见 §6.6 表 | 见 §6.6 表 | — | 同上 |
| 对象图图例色块 | `#2563eb` / `#16a34a` / `#7c3aed` | 同深色 | 聚合根 / 实体 / 子实体 | `DomainsSection.vue:413-415` |
| 主干卡 | 线性渐变 `#2563eb` → `#1d4ed8`（左上到右下） | 同深色 | — | `styles.css:499` |
| 上排肋卡 | `#f59e0b` | 同深色 | — | `styles.css:512`、`DomainsSection.vue:432` |
| 下排肋卡 | `base` `#0d9488`、`platform` `#d97706`、其余 `#7c3aed` | 同深色 | — | `styles.css:514-518` |
| 鱼骨图例色块 | 同上两行的四个值 | 同深色 | — | `DomainsSection.vue:460-463` |

H 是色相角，S、L 是百分比。换算成 `#rrggbb` 的函数由 §6.10 第一行的色相轮转旁边一并平移（`hslHex`，`DomainsSection.vue:19-27`）；实施记录把换算结果（每个用到的色相各一条）也抄进登记表。

除此以外的一切颜色取主题画刷，且**只许用本轮核对实存的键**（§12.3）：`TextFillColorPrimaryBrush`、`TextFillColorSecondaryBrush`、`TextFillColorTertiaryBrush`、`CardBackgroundFillColorDefaultBrush`、`CardBackgroundFillColorSecondaryBrush`、`CardStrokeColorDefaultBrush`、`SubtleFillColorSecondaryBrush`、`DividerStrokeColorDefaultBrush`、`ControlStrokeColorDefaultBrush`、`AccentFillColorDefaultBrush`、`SystemFillColorCriticalBrush`。**下列键在 1.8 资源里不存在，引用会在运行期崩溃，不得使用**：`SystemFillColorSuccessBackground2Brush`、`SystemFillColorSuccessForegroundBrush`、`CardStrokeColorSecondaryBrush`、`SolidBackgroundFillColorQuaternaryBrush`、`AccentTextFillPrimaryBrush`。

主题切换：调色板按当前 `ActualTheme` 取值；分区挂自己的 `ActualThemeChanged`，触发时重算调色板并重建两张图、重投影 L1 / L2 视图模型。`ActualThemeChanged` 在 1.8 元数据实存（§12.3）。

与 Vue 的两处不同：Vue 的 mermaid 子图配色与 HTML 层框配色参数略有出入，原生统一用一套；Vue 切主题后已画好的 mermaid 图不重画，原生即时重画。

### 6.10 纯逻辑平移清单（以 Vue 源为规范，逐函数照搬）

表里不带文件名的行号都指 `DomainsSection.vue`。

| 函数 | Vue 源 | 备注 |
|------|--------|------|
| 色相轮转 `hueOf` 与 HSL 换算 `hslHex` | `DomainsSection.vue:64`、`:19-27` | — |
| 域清单投影（键序、层缺省、鱼骨缺省、详情挂接） | `:68-79` | — |
| 域卡副标 | `:81-85` | — |
| 层分组与层色相 | `:88-98` | — |
| 关联拆段 | `:105` | 分隔符 `、` `，` `,` |
| 域间边解析 | `:107-133` | 正则逐字平移，含「域名去掉全角括号后为空串时任意目标都匹配到它」这一边界 |
| 层间依赖图的节点文案（去括号） | `:144` | — |
| 两级切换与上次选中保留 | `:160-171` | — |
| 关系标签瘦身 | `:177-181` | 不做 16 字截断 |
| 聚合根选取与边规则 | `:211-233` | 自环与成环按 §5.3、§6.6 第 2 步（这两处是原生加的规则，Vue 没有） |
| 面板 A 副标 | `:247-251` | — |
| 鱼骨按列归组 | `:256-269` | — |
| 肋卡类别 | `:271` | — |
| 实体卡集合、下属对象、可展开判定 | `:274-287` | — |
| 主干名到实体卡下标 | `:289-293` | — |

### 6.11 图标、字体、可访问性、键盘

| 项 | 约定 |
|----|------|
| 图标 | 只有两处 `FontIcon`（`SymbolThemeFontFamily`）：面包屑分隔 `\uE76C`、实体卡折叠箭头 `\uE70D` / `\uE70E`。三个码位在本机 Segoe Fluent Icons 里实存（§12.3）。连接符与箭头一律用 Shapes，不用字形 |
| 字体 | 主题字体；对象名与表名用既有 `MonoCaptionStyle`（D-WN-17.4，`10-design-overview.md:285`；样式定义 `App.xaml:73-76`），不新增等宽样式 |
| 字号 | 用系统字阶（`CaptionTextBlockStyle` 12、`BodyTextBlockStyle` / `BodyStrongTextBlockStyle` 14、`SubtitleTextBlockStyle` 20）；不引用不存在的主题资源键，字号写死数字（README 布局约定第七条，`engine/gui-winui/README.md:79`） |
| 文字选择 | 无强制项：D-WN-17.6 点名的五类文本（报告正文、原始 JSON、路径、命令、文档正文，`10-design-overview.md:287`）P4 都不显示；对象名、表名在芯片与节点里，不做选择 |
| 可访问名 | 所有图里的节点、层框、肋卡、图框容器都设 `AutomationProperties.Name` |
| 键盘 | 域卡、切域钮、主干卡、实体卡、返回、面包屑根、页面导航项都是 Button / HyperlinkButton，Tab 可达、Enter / 空格触发；焦点框用系统默认，不另画 |
| 高对比 | 不在本期范围（未验证） |

### 6.12 README「布局约定」逐条对照

| 约定 | P4 做法 |
|------|---------|
| 根 ScrollViewer 关横向滚动 | 由 P2 的详情页保证；P4 自己不引入横向溢出：两张画布宽恒 ≤ 宿主宽（§6.4 第 2 步、§6.6 第 4 步），鱼骨分带，长文本省略或换行 |
| 窄表单用列定义限宽 | 不适用（无表单） |
| 卡片网格用 `AdaptiveGridLayout`、换行用 `WrapLayout` | 实体卡用 `AdaptiveGridLayout`（最小 280）；域卡、切域钮、关联芯片、图例用 `WrapLayout`。`WrapLayout` 没有间距属性，间距用项的外边距给，**不改** `WrapLayout` |
| `ContentDialog` 自绘页脚 / `Hide` 放行标志 | 不适用（P4 无对话框） |
| 已关闭的 InfoBar 用 `PageBase` 三件套 | P4 自己不放 InfoBar，消息经 `IDetailSectionHost.ShowMsg` 交给详情页的消息条（`11-design-p2.md:133`、`:760`） |
| ThemeResource 键必须实存 | §6.9 白名单；5 个不存在的键已排除 |

### 6.13 性能（「大仓不卡顿」怎么保证）

1. **集合全部有界**，用不虚拟化的自写布局（D-WN-17.7，`10-design-overview.md:288`）：域卡、切域钮、肋卡、实体卡、芯片、图例——数量由 `doc-center.json` 决定，单域对象与主线在真实数据里是个位数到几十（本轮见过的最大值：单域 60 对象、主线 40 列）。
2. **连线矢量元素数量与边数无关**：两张图各自恒为 3 个 `Path`。
3. **布局计算不占 UI 线程，铺元素只铺一遍**（D-WN-15.7「图布局放 `Task.Run`，构建界面元素回 UI 线程」，`10-design-overview.md:220`）：进入 L2 或宽度变化时，在 `Task.Run` 里跑两个布局函数，带请求序号，过期的结果直接丢弃；算完回 UI 线程，把节点、层框、3 个 `Path` 先在离线集合里建好再一次加入 `Canvas`（不在循环里逐个 `Children.Add`，避免每加一个触发一次重新布局）。
4. **宽度变化重排去抖**：宿主 `SizeChanged` 后 150 毫秒内只重排一次；首帧 `ActualWidth` 为 0 时不画，等 `SizeChanged`。
5. **目标值（未实证，实施期实测写进实施记录）**：用 §7.1 夹具的「大仓域」（55 对象、13 主线），从点击切域钮到对象图、鱼骨、实体卡全部上屏 ≤ 500 毫秒；滚动不掉帧。本轮只在 Node 原型里量了布局计算的规模（§12.4），没有在 WinUI 上实测。

### 6.14 AutomationId 清单（前缀 `Dom`）

每个 Id = `Dom` + 限定词 + 角色词。用到的角色词 11 个，都在 D-WN-20.2 列出的词里（`10-design-overview.md:371`）：`Section` `Title` `Btn` `State` `Text` `Bar` `Link` `Box` `List` `Head` `Grid`。共 53 个 Id，按区的出现顺序列在 §6.3–§6.8 各表里；下表是汇总。

| 区 | Id |
|----|----|
| 分区壳（P2 契约件） | `DomSection`、`DomTitle`、`DomRefreshBtn`、`DomState`、`DomStateText` |
| L1 | `DomCrumbBar`、`DomCrumbCurrentText`、`DomOverviewInfoText`、`DomArchBox`、`DomOverviewTitle`、`DomLayerList`、`DomLayerSection`、`DomLayerBox`、`DomLayerHead`、`DomLayerCountText`、`DomDomainList`、`DomDomainBtn`、`DomDepGraphTitle`、`DomDepGraphBox`、`DomDepHintText`、`DomLegendBar` |
| L2 头部 | `DomCrumbBar`、`DomCrumbOverviewLink`、`DomCrumbCurrentText`、`DomBackBtn`、`DomSwitchBar`、`DomSwitchBtn`、`DomPageNavBar`、`DomPageNavObjectsBtn`、`DomPageNavFishboneBtn`、`DomPageNavEntsBtn`、`DomCtxNameText`、`DomCtxLayerText`、`DomCtxDutyText`、`DomRelBar`、`DomRelLabelText` |
| 面板 A | `DomObjectsBox`、`DomObjectsTitle`、`DomObjectsSubText`、`DomObjectGraphBox`、`DomObjectLegendBar`、`DomObjectNoteText` |
| 面板 B | `DomFishboneBox`、`DomFishboneTitle`、`DomFishboneSubText`、`DomFishboneGrid`（每个带一个）、`DomStageBtn`、`DomRibBox`、`DomFishboneLegendBar` |
| 实体卡 | `DomEntCountText`、`DomEntList`、`DomEntBtn`、`DomEntDetailBox`、`DomEntLabelText`（展开区里每个行标签一个） |
| 两张图共用 | `DomNodeText`（每个节点的标题；共享 Id，靠 Name 区分） |

约定：

- **冒烟断言只落在 `TextBlock`、`Button`、`HyperlinkButton` 上**（§7.2 的「断言对象的限制」）。容器类 Id——`…Bar`、`…Box`、`…List`、`…Grid`、`…Section`——给人读、给日志用；它们是否进 UIA 树本轮未验证（R-P4-18），实施期若验证它们可见，可以再加容器级断言，不可见也不得为此改断言口径。
- 文字类 Id 一定落在真正的 `TextBlock` 上，不落在包着它的 `Border` / `StackPanel` 上；一个 `TextBlock` 里拼了几段文字时（肋卡首行、对象节点第二行），需要按名找到的那一段要显式设 `AutomationProperties.Name`。
- `DomSection`、`DomTitle`、`DomState` 是 P2 契约写死的形式（根元素 `<前缀>Section`、标题 `<前缀>Title`，`10-design-overview.md:248`；状态面板「AutomationId 带宿主前缀」，`10-design-overview.md:249`），所以没有限定词。
- 样式键 `DomDomainBtnStyle`、`DomStageBtnStyle` 不是 AutomationId，按 P1 样式键的命名以 `Style` 结尾（`App.xaml` 的 `QuietButtonStyle` 等）。
- L1 与 L2 互斥显示，所以 `DomCrumbBar`、`DomCrumbCurrentText` 在两级各出现一次不算重复；L1 没有全景链接（当前项就是全景）。
- 列表项与画布节点的 Id 在同类的每一项上重复出现，这是 D-WN-20.2 的约定（容器 Id + `Name`）；要找某一项按名称找（先例 `tools/smoke-ui/Program.cs:262`）。
- `DomNodeText` 两张图都有，冒烟里靠「任一时刻只显示一张图」来数（§7.2），不限定图框。
- 实体卡展开区的行标签 `DomEntLabelText` 只在展开时存在，收起即从 UIA 树消失；S09、S11 靠它判定展开与收起。

### 6.15 Win2D 升级路径（只记录，本期不引入）

- **现在的边界**：两张图的节点是真实的 XAML 元素，连线只有 3 个矢量元素；节点数在几百以内时这是最省事的做法（本期夹具的上限是 55 个对象；原型里 300 对象约 15000 逻辑像素高，§12.4）。
- **什么时候该升级**：节点规模或交互（缩放、平移、自动布局）超出 Shapes 的舒适区时（`00-roadmap.md:65`）。届时引入 `Microsoft.Graphics.Win2D` 的 `CanvasControl` 做即时模式绘制，节点与连线全部画在一个控件表面上。
- **升级时不用重做的部分**：§6.4 与 §6.6 的两个布局函数不依赖任何 UI 类型，输出的是矩形与折线坐标，可以直接喂给 Win2D 的绘制调用；§6.9 的调色板同理。
- **本期不做的事**（D-WN-21.2，`10-design-overview.md:435`）：不加 NuGet 包、不写任何 Win2D 代码；缩放平移与自动布局也不做。

## 7. 冒烟断言面（`tools/smoke-ui/Program.cs` 追加一段）

### 7.1 夹具：怎么在隔离 HOME 里构造真实形态的数据

原则（D-WN-19.3，`10-design-overview.md:329`）：**状态一律经服务端真实端点构造**——注册、孵化、激活都走端点；放进项目仓的只有**数据文件** `doc-center.json`。这样放的理由有两条：手编 `doc-center.json` 是服务端的一等路径（逐字返回，`lib/doccenter.js:579`），界面的刷新提示本身就在教用户手编它（`lang/zh-CN.mjs:325`）；生成器恒产出空 `lowerRibs`（`lib/doccenter.js:393`、`:464`），下排肋卡、`cat`、「被回调」这些分支只有手编数据覆盖得到。这是对 D-WN-19.3「不手写项目仓文件伪造」一句的解读（伪造的是状态，不是数据文件），列为需拍板项 R-P4-17。

端点事实（逐行实读 `server.js:501-555`）：

- `POST /api/projects/wizard` 请求体 `{name, title, parentDir, note, idea, stacks}`。`name` 须匹配 `^[a-z][a-z0-9-]{1,31}$`（`lib/scaffold.js:12`）；`parentDir` 必须是已存在的目录（`server.js:508-515`）；`stacks` 里的每个栈都必须在当前引擎根的技术栈清单里，否则 400（`server.js:520-535`）；目标目录 `<parentDir>/<name>` 必须不存在或为空（`server.js:516-519`、`lib/scaffold.js:29-34`）。
- 响应 200：`{ok, project, report, pipeline, git, scaffold}`（`server.js:551`）。`project` 是注册表条目（含 `id`、`root`、`note`）；带栈时 `report` 是激活报告，零栈时 `report` 为 `null`（`server.js:539-546`）。
- 带栈孵化内部走 `activateCombo(target, {business: name, stacks})`（`server.js:542`），所以激活的 profile 名就是项目名——手编文件落在 `<root>/profiles/<name>/doc-center.json`（本轮实测路径 `profiles/p4fb/doc-center.json`）。

本轮已在隔离实例实跑确认的三个前提（源码仓引擎；发布闭包上的结果须实施期再确认，见 R-P4-3）：

| 前提 | 本轮结果 |
|------|----------|
| 带栈孵化会直接激活：`POST /api/projects/wizard`，`stacks: ["vue3-engine"]` | HTTP 200，`report.status = "activated"`，`warns` 1 条（E-07） |
| 零栈孵化不激活 | `report` 为 `null`，总览行 `active: ""`、`stacks: []` |
| 仅栈激活：`POST /api/projects/{id}/activate`，`{business: null, stacks: ["vue3-engine"]}` | `result.status = "activated"`；总览行 `active: ""`、`stacks: ["vue3-engine"]` |

驱动在既有 A–H 段、P2 的 I–N 段（`11-design-p2.md:828`）与 P3 的 `P3-xx` 段（`12-design-p3.md:448`）之后追加 `Sxx` 段；P5、P6 的段排在后面（下列步骤里的目录都在隔离 TEMP 内）：

1. 建目录 `<tmp>/parent`。`POST /api/projects/wizard`，请求体 `{"name":"p4dom","title":"P4 冒烟","parentDir":"<tmp>/parent","note":"smoke-dom","stacks":["vue3-engine"]}` → 取 `project.id`、`project.root`。
2. 往 `<root>/profiles/p4dom/doc-center.json` 写入下面的手编文档（无 `_generated`）。
3. `GET /api/projects/{id}/funcview`，断言 `result` 与写入的 `module-docs` 深比较相等（服务端逐字返回的直证）。
4. 再孵化三个项目，请求体同上但名字、备注与栈不同：`p4oops`（备注 `smoke-oops`，带栈，往 `<root>/profiles/p4oops/doc-center.json` 写 `{"names-map":{},"module-docs":"oops"}`）、`p4idle`（备注 `smoke-idle`，`stacks: []`，不写文件）、`p4lost`（备注 `smoke-lost`，带栈，不写文件）。记下每个项目的 `project.root`。`p4idle` 先保持未激活，断言后再经仅栈激活端点激活。

手编文档（小域逐字如下；「大仓域」按规则生成）：

```json
{
  "names-map": {},
  "module-docs": {
    "domains": {
      "订单受理": {
        "name": "订单受理", "layer": "核心域",
        "related": "库存履约、支付结算（被引用）、全部业务域",
        "fishbone": {
          "spine": [
            { "code": "S-01", "name": "下单", "desc": "创建订单与快照" },
            { "code": "ord_order", "name": "Order", "desc": "" },
            { "code": "S-03", "name": "支付", "desc": "" },
            { "code": "S-04", "name": "履约", "desc": "" }
          ],
          "upperRibs": [
            { "code": "U1-1", "name": "购物车", "desc": "", "col": 0 },
            { "code": "U1-2", "name": "优惠计算", "desc": "券与活动叠加", "col": 0 },
            { "code": "U1-3", "name": "订单拆单", "desc": "", "col": 1 },
            { "code": "U1-4", "name": "超长名称的子功能卡用于验证省略号与提示是否正常工作的边界情况", "desc": "", "col": 9 }
          ],
          "lowerRibs": [
            { "code": "D-01", "name": "商品主数据", "desc": "", "col": 0, "cat": "base" },
            { "code": "P-01", "name": "消息平台", "desc": "", "col": 1, "cat": "platform" },
            { "code": "S-91", "name": "风控支撑", "desc": "", "col": 1 },
            { "code": "D-02", "name": "税率表", "desc": "", "col": 3, "cat": "base" }
          ]
        }
      },
      "库存履约": { "name": "库存履约", "layer": "核心域", "related": "订单受理（被下单）",
        "fishbone": { "spine": [{ "code": "mod-stock", "name": "mod-stock", "desc": "库存履约" }], "upperRibs": [], "lowerRibs": [] } },
      "支付结算": { "name": "支付结算", "layer": "支撑域", "related": "",
        "fishbone": { "spine": [{ "code": "AGG-1", "name": "Payment", "desc": "渠道、金额、状态" }], "upperRibs": [], "lowerRibs": [] } },
      "商品主数据": { "name": "商品主数据", "layer": "基础数据域", "related": "",
        "fishbone": { "spine": [{ "code": "D1", "name": "商品主数据", "desc": "" }], "upperRibs": [], "lowerRibs": [] } },
      "平台通用": { "name": "平台通用", "layer": "通用域", "related": "",
        "fishbone": { "spine": [{ "code": "D5", "name": "平台通用", "desc": "" }], "upperRibs": [], "lowerRibs": [] } },
      "极简域": { "name": "极简域" },
      "大仓域": { "name": "大仓域", "layer": "核心域", "related": "", "fishbone": { "spine": [], "upperRibs": [], "lowerRibs": [] } }
    },
    "domainDetails": {
      "订单受理": { "description": "受理下单主流程，维护订单聚合", "tablePrefix": "ord_", "tableCount": 12, "aggregateRoot": "Order",
        "objects": [
          { "name": "Order", "table": "ord_order", "type": "aggregate", "relation": "", "parent": null, "condition": "仅已支付订单可履约" },
          { "name": "OrderItem", "table": "ord_order_item", "type": "child", "relation": "隶属 Order", "parent": "Order", "condition": "" },
          { "name": "Payment", "table": "pay_payment", "type": "entity", "relation": "一对多（ord_order.pay_id.payments JSON）", "parent": null, "condition": "" },
          { "name": "Shipment", "table": "", "type": "entity", "relation": "外联 Shipment（shipmentId）", "parent": null, "condition": "" },
          { "name": "Tenant", "table": "sys_tenant", "type": "aggregate", "relation": "嵌入 Tenant", "parent": null, "condition": "" }
        ] },
      "支付结算": { "description": "支付与结算", "tablePrefix": "pay_", "tableCount": 3, "aggregateRoot": "Payment",
        "objects": [{ "name": "Payment", "table": "pay_payment", "type": "aggregate", "relation": "", "parent": null, "condition": "" }] },
      "大仓域": { "description": "大仓压测域", "tablePrefix": "", "tableCount": 0, "aggregateRoot": "Obj01", "objects": [] }
    }
  }
}
```

「大仓域」的生成规则（驱动在写文件前填进上面的空数组）：

- 对象 `i = 1…55`：名 `Obj` + 两位序号；`i ∈ {1,12,23,34,45}` → `aggregate`；否则 `i` 被 3 整除 → `child`（`parent = "Obj01"`、`relation = "隶属 Obj01"`）；否则 `entity`；非 child 且 `i` 被 7 整除 → `relation = "外联 Ref<i>（refId）"`；`table`：`i` 为偶数时 `t_<i>`，否则空串；`condition` 空串。
- 主线 13 列：第 1 列 `{ "code": "AGG-1", "name": "Obj01", "desc": "" }`，其余 12 列 `{ "code": "M-<两位序号>", "name": "阶段<两位序号>", "desc": "" }`（序号 02…13）。

由这份数据确定的期望（zh；驱动一律运行时从串表取值并代入占位符，不硬编码）：

| 量 | 期望值 |
|----|--------|
| 全景标题 | 「领域全景 · 7 个领域 · 5 层」 |
| 层（首现序） | 核心域（订单受理、库存履约、大仓域）→ 支撑域（支付结算）→ 基础数据域（商品主数据）→ 通用域（平台通用）→ 业务域（极简域） |
| 层计数 | 只有核心域显示「3 个领域」 |
| 域卡副标 | 订单受理「5 对象」、库存履约「1 主线卡」、支付结算「1 对象」、商品主数据「1 主线卡」、平台通用「1 主线卡」、极简域「0 主线卡」、大仓域「55 对象」 |
| 域间边 | 8 条：订单受理→库存履约、支付结算⇢订单受理（虚线）、订单受理→支付结算、→商品主数据、→平台通用、→极简域、→大仓域、库存履约→订单受理（「被下单」不在被动词表里，是实线正向） |
| 订单受理 L2 | 副标「受理下单主流程，维护订单聚合 · ord_ · 12 张表」；对象图节点 Order、OrderItem、Payment、Shipment、Tenant；边标签「1:N」「一对多」「外联 Shipment」「嵌入 Tenant」；实体卡「聚合根（2）」= Order、Tenant；关联段「库存履约」「支付结算（被引用）」「全部业务域」 |
| 大仓域 L2 | 对象图节点 55 个；实体卡「聚合根（5）」 |
| 极简域 L2 | 层名「业务域」；对象清单、鱼骨、实体卡、页面导航条都不出现 |

### 7.2 断言清单（每条含「上屏且文本正确」或「切走后消失」）

期望文本一律 `MatchesAny(实际, [zh 值, en 值])`；占位符按串表值代入。带 `〔P2〕` 的元素属项目详情页，Id 以 P2 实施记录为准。

**断言对象的限制**：每条断言只落在 `TextBlock`、`Button`、`HyperlinkButton` 上。P1 的 32 项冒烟全部落在这三类与 `TextBox` / `RadioButton` 上，没有对容器（`Border`、`StackPanel`、`ItemsRepeater`、`Canvas`）断言的先例；容器带 `AutomationProperties` 之后是否进 UIA 树，本轮没有验证（R-P4-18）。所以容器类 Id 只给人读、给日志用，「在档 / 不在档」一律改用容器里确凿可见的文字或按钮来表达。`TextBlock` 嵌在 `Button` 内容里也可见（P1 既例：卡片内的 doctor 芯片，`tools/smoke-ui/Program.cs:276-278`）。

| # | 步骤 | 断言 |
|---|------|------|
| S01 | 孵化四个项目 | 四次 `POST /api/projects/wizard` 均 200；`p4dom` / `p4oops` / `p4lost` 的 `report.status == "activated"`，`p4idle` 的 `report == null`。不是这个结果记 FAIL 并打印门禁结果，不得跳过 |
| S02 | 写手编文件后取数 | `GET /api/projects/{p4dom}/funcview` 的 `result` 与写入的 `module-docs` 深比较相等 |
| S03 | 点列表刷新钮，点名为 `smoke-dom` 的卡片 | `DomTitle` 上屏且文本 = `Domains.Title`；`DomOverviewTitle` 文本 = `Domains.OverviewTitle` 代入 7、5 |
| S04 | — | `DomOverviewInfoText` 文本 = `Domains.OverviewInfo`；七个域名的可访问名各至少命中 1 个；副标「5 对象」「0 主线卡」「55 对象」各至少命中 1 个；名为「3 个领域」的 `DomLayerCountText` 至少 1 个；名为「依赖」的连接符标签文本（`Domains.DepLabel`）至少 4 个（5 层之间 4 个连接符） |
| S05 | — | `DomDepGraphTitle`、`DomDepHintText` 文本命中串表；**本进程窗口内** Id 为 `DomNodeText` 的元素**恰好 7 个**（此时 L2 没有显示，窗口里只有依赖图这一张）；名为 `Domains.LayerDepLegend` 的 `TextBlock` 在档 |
| S06 | 点域卡「订单受理」 | `DomCrumbCurrentText`、`DomCtxNameText` 文本均为「订单受理」；`DomBackBtn`、`DomCrumbOverviewLink` 在档；Id 为 `DomSwitchBtn` 的 Button 恰好 7 个；`DomPageNavObjectsBtn`、`DomPageNavFishboneBtn`、`DomPageNavEntsBtn` 三个都在档；`DomRelLabelText` 文本 = `Domains.Relation`；**`DomOverviewTitle` 与 `DomDepGraphTitle` 已从本进程窗口的 UIA 树消失** |
| S07 | — | `DomObjectsTitle` 文本命中；`DomObjectsSubText` 文本 =「受理下单主流程，维护订单聚合」+ ` · ` +「ord_」+ ` · ` + `Domains.NTables` 代入 12；Order / OrderItem / Payment / Shipment / Tenant 五个名字各至少命中 1 个；`Domains.Aggregate`、`Domains.Entity`、`Domains.Child` 三个名字各至少命中 1 个；名为 `Domains.NoRelations` 的文本不在档（这个域有边） |
| S08 | — | `DomFishboneTitle`、`DomFishboneSubText` 文本命中；主干名「下单」「Order」「支付」「履约」与肋名「购物车」「优惠计算」「订单拆单」「商品主数据」「消息平台」「风控支撑」「税率表」「超长名称的子功能卡用于验证省略号与提示是否正常工作的边界情况」各至少命中 1 个（最后那个的 `col` 是 9，越界收拢到末列，收拢丢了它就找不到）；`Domains.Subprocess`、`Domains.Support`、`Domains.Relation`、`Domains.BaseData` 四个名字各至少命中 1 个 |
| S09 | — | `DomEntCountText` 文本 = `Domains.AggregateCount` 代入 2；Id 为 `DomEntLabelText` 的元素不在档（此时没有展开的实体卡） |
| S10 | 找 ControlType 为 Button、名为「Order」的两个元素，Invoke 其中 `BoundingRectangle.Top` **较小**的那个（鱼骨在实体卡上方，较小的是主干卡） | 延迟 ≥ 800 毫秒后，两者里 `Top` **较大**的那个（实体卡）的矩形完整落在窗口矩形内（容差 2 像素） |
| S11 | Invoke 实体卡「Order」（S10 里 Top 较大的那个） | Id 为 `DomEntLabelText` 的元素恰好 2 个，文本分别是 `Domains.ChildrenLabel` 与 `Domains.CondLabel`；名为「仅已支付订单可履约」的文本与名为「OrderItem」的文本各至少 1 个；再 Invoke 同一张卡 → **`DomEntLabelText` 与这两个名字都从 UIA 树消失** |
| S12 | Invoke 切域钮「大仓域」（Id 为 `DomSwitchBtn`、名为「大仓域」的 Button；L1 已收起，不会与域卡混淆） | `DomCtxNameText` 文本 =「大仓域」；本进程窗口内 `DomNodeText` 恰好 55 个；`DomEntCountText` 文本 = `Domains.AggregateCount` 代入 5；`DomObjectsSubText` 文本 =「大仓压测域」（空前缀、0 表，只有一段）；Id 为 `DomStageBtn` 的 Button 恰好 13 个 |
| S13 | Invoke `DomBackBtn` | **`DomCtxNameText`、`DomBackBtn`、Id 为 `DomSwitchBtn` 的 Button 从 UIA 树消失**；`DomOverviewTitle` 重新在档；名为「订单受理」且 Id 为 `DomDomainBtn` 的 Button 在档 |
| S14 | 点域卡「极简域」 | `DomCtxNameText` =「极简域」；`DomCtxLayerText` = `Domains.DefaultLayer`；`DomObjectsTitle`、`DomFishboneTitle`、`DomEntCountText`、`DomRelLabelText` 四个文本与 `DomPageNavObjectsBtn` / `DomPageNavFishboneBtn` / `DomPageNavEntsBtn` 三个按钮均不在档；本进程窗口内没有 `DomNodeText`、没有 Id 为 `DomStageBtn` 或 `DomEntBtn` 的元素 |
| S15 | 返回；点名为 `smoke-oops` 的卡片进详情 | `DomStateText` 文本 = `Domains.NoDocsActive`；`DomOverviewTitle` 不在档 |
| S16 | 返回；点名为 `smoke-idle` 的卡片进详情 | `DomStateText` 文本 = `Domains.NoDocsInactive` |
| S17 | 经端点对 `p4idle` 仅栈激活；返回；点列表刷新；重新进 `smoke-idle` | `activate` 响应 `result.status == "activated"`；`DomStateText` 文本 = `Domains.NoDocsActive` |
| S18 | 返回；把 `p4lost` 的项目目录改名移走；点列表刷新；进它的卡片——总览行变成错误行后卡片的可访问名是 `project.root` 而不是备注（`ViewModels/ProjectListViewModel.cs:78-85`），按 root 找 | `DomStateText` 文本 = `Domains.Unreadable`；`DomRefreshBtn` 的 `IsEnabled` 为 false |
| S19 | 返回；点名为 `smoke-dom` 的卡片进详情 | ControlType 为 Button、名称 = `PageDetail.NavDomains` 值（运行时取串表）的元素在本进程窗口内**恰好 1 个**——胶囊每枚是一个 Button、名称 = 胶囊文字（`11-design-p2.md:590`），所以上屏的是「领域」，不是分区标题「领域视图」，也不是裸键名 `PageDetail.NavDomains`；名称分别 = `Ops.Title` / `Report.BadgeActive` / `Docs.Title` 值的 Button 各至少 1 个；与「领域」同在一行（`Top` 相差不超过 2 像素）的这几枚里，「领域」那枚的 `BoundingRectangle.Left` 最小；`PageDetail.NavDomains` 不在串表里时本条判失败，不得跳过（`10-design-overview.md:345`） |
| S20（扩展） | 点域卡「大仓域」；Invoke `DomPageNavEntsBtn`；再 Invoke S19 里那枚「领域」胶囊 | 点页面导航之后，`DomEntCountText` 的矩形在窗口矩形内、`DomTitle` 的矩形与窗口矩形没有交集（页面已滚离分区标题。前置必须成立；唯一的例外是窗口客户区高过整页——大仓域的域详情在 3300 逻辑像素以上，4K 竖屏才可能——那时记「未触发」）；Invoke 胶囊之后 `DomTitle` 的矩形完整落在窗口矩形内（容差 2 像素）——胶囊把本分区标题滚回了视口（`11-design-p2.md:589`） |
| S21（扩展） | 经端点让引擎失效（四步，取自 P2 设计 §5.2，`11-design-p2.md:847`）：把随发 `engine-root` 复制到 `<tmp>/engine-tmp` → `PUT /api/settings {engineRoot}` → 删掉它 → 再 `PUT /api/settings {theme: 当前值}`；Invoke `DomRefreshBtn`；最后 `PUT /api/settings {engineRoot: null}` 复原 | 驱动自己 `GET .../funcview` 得 503，取它的 `error` 原文当期望；Invoke 刷新后 `DomCtxNameText` 仍为「大仓域」、`DomEntCountText` 仍在档、`DomStateText` 不在档（**内容没被清空，也没进失败态**），窗口内有名称 = 那条短句的文本元素（失败短句发到了页面消息条，§3.3 第 5 条）；复原后 `GET .../funcview` 回到 200 |

说明：

- S05 与 S12 数 `DomNodeText` 不限定图框：L1 与 L2 互斥显示，任一时刻窗口里只有一张图。
- S09、S11 用展开区里行标签的 Id（`DomEntLabelText`）代替「展开区在档」，因为展开区容器本身不作为断言对象；收起后再查「消失」，是 README 要求的「关掉类交互必须断言原元素已消失」。
- S15 的 `p4oops` 让 `result` 是字符串 `"oops"`：这一条同时验到「`result` 不是对象 → 空契约 → 空态」的容错分支（§5.3 第一行）。
- **S19 是登记「领域」分区的随动断言**（总览 D-WN-19.5 的随动规则第 ② 件，`10-design-overview.md:345`；P2 设计 §1.6 随动清单第 3 条，`11-design-p2.md:114`）。v1.0 没有任何胶囊断言，键也没入表，按 v1.0 实施页头会露出裸键名。
- **P2 冒烟 I-4 不用改，但有一件事要确认**（总览 D-WN-19.5 的随动规则第 ① 件，`10-design-overview.md:345`）。P2 设计 §5.3 现在的写法是「期望清单自维护」：期望 = 登记表四个胶囊键（`PageDetail.NavDomains`、`Ops.Title`、`Report.BadgeActive`、`Docs.Title`，按登记次序）里、在串表中有值的那些键的值；驱动读串表用的 `LoadResw`，其键清单要带上这四个，不在串表里的键给出空表、不算进期望（P2 设计 §5.3，`11-design-p2.md:863`、`:869`）。于是 P2 交付时期望是两枚、P4 落地后自动变四枚。P4 要做的只是确认 `PageDetail.NavDomains` 既在两份串表里（§4.1），也在驱动读的键清单里（上面 `LoadResw` 那一句）。I-4 顺带兜住两种漏做：键没入表，页头露出键名，不在期望清单里；键没进驱动的键清单，期望里少一枚。P3 原先建议把 I-4 改成按名称「包含」（P3 设计 §8.2，`12-design-p3.md:473`），P2 没有采用，选了更严的有序清单。届时驱动若又不是这一种写法，以「期望值取串表、键不在串表里时判失败而不是跳过」为准（`10-design-overview.md:345`）。v1.0 全文没有提到 I-4，这是漏项。
- **S20、S21 是扩展级**：不在最低集里，但都要做；做不了时按下面的退路降级，并在实施记录里登记原因。
- S20 为什么要先点页面导航：「领域」是页面上第一个分区，页面停在顶部时点它什么都不变，断言分不出对错；先把页面滚到实体卡处，「领域」胶囊与分区标题都已滚出视口，再点才有可观察的结果。**未验证**：滚出视口的元素能不能被驱动 Invoke——P1 驱动里的 Invoke 调用点（`tools/smoke-ui/Program.cs:177`、`:185`、`:223`、`:227`、`:246`、`:384`、`:451`）按设计都在视口内，没有先例。Invoke 不生效时 S20 只留前置那半条，「点胶囊滚回分区标题」转真机 A02（R-P4-19）。
- S21 只覆盖「已有内容时刷新遇到 503」这一条分支。「首次加载就 503」的失败态（`Domains.EngineDown` + 短句）仍构造不出来：引擎不可用时 `overview` 与 `funcview` 同时 503，详情页拿不到总览行（R-P4-2）。**未验证**：`InfoBar.Message` 的文本是否以文本元素暴露，P2 也没有验证（P2 设计 §7 R-5 ②，`11-design-p2.md:1049`）；P2 实施记录若确认不暴露，S21 去掉消息那半条，只留「内容不动 + 服务端回读 503」，消息转真机 A43。S21 改的是本段隔离实例的设置，复原那一步不能省——后面 P5、P6 的段还要用同一个引擎。这四步本轮在隔离实例上复跑属实（§12.2 的 G5）。

`LoadResw` 的键清单（`tools/smoke-ui/Program.cs:553-560`）追加 §4.1（含 `PageDetail.NavDomains`）、§4.3 里被断言用到的键。S19 用到的 `Ops.Title`、`Report.BadgeActive`、`Docs.Title` 是 P2、P3 的键，届时应已在清单里；不在就一并加上。

查找约定：按 Id 找容器，按名称找项（既例 `tools/smoke-ui/Program.cs:262`）；消失判定在本进程全部顶层窗口域内查（`:398-418` 的做法）。

### 7.3 反向验证（每条都要「恰好失败在新增项上」）

| # | 破坏方式 | 必须失败的断言 | 必须仍通过的断言 |
|---|----------|----------------|------------------|
| RV1 | 让主干卡点击不调用 `StartBringIntoView` | S10（实体卡不在视口里） | S03–S09 |
| RV2 | 让「← 返回全景」的点击处理留空 | S13（`DomCtxNameText` 没有消失、`DomOverviewTitle` 没有回来） | S06 |
| RV3 | 把 §5.3 空态判定里「`Stacks` 非空」那半个条件去掉（只看 `Active`） | S17（只挂了栈的 `p4idle` 会显示成「项目未激活」） | S16（真未激活的项目两种写法结果相同） |
| RV4 | 登记行只填标题键、不填胶囊键（缺省取标题键） | S19（胶囊显示成「领域视图」，找不到名为「领域」的 Button） | S03–S18（领域分区本身不受影响） |

做法：出破坏构建 → 跑同一驱动 → 记录失败项 → 恢复 → 全过。命令与输出逐字记入实施记录。D-WN-19.6 的下限是至少一条（`10-design-overview.md:348`），这里列四条，实施期至少做一条、鼓励四条都做；RV4 破坏的是一行登记，成本最低，建议至少做它。

### 7.4 UIA 之外的真实输入复验（P4「点击钻取」）

隔离实例、真实鼠标键盘各走一遍：点域卡进 L2；点主干卡「Order」后实体卡在视口中部；点实体卡展开再收起；点「← 返回全景」回 L1；Tab 走到域卡按 Enter；滚轮在对象图与鱼骨上滚动时是整页滚动（没有内层滚动截走滚轮）；拖拽改窗口宽度后三图重排。

## 8. 真机验收清单（给独立验收员；每条可观察、可判定）

前置：用户自己的项目仓上做只读核对（进入详情、看图、点击钻取都不写项目仓，除非该项目还没有 `doc-center.json`——那种情况首次进入会在项目仓生成它，见 A36）；写类与破坏类核对（A07、A31、A35、A36）只在临时副本项目上做。深浅主题各看一遍。「§7.1 的数据」指把 §7.1 的手编文档放进临时副本项目的 `profiles/<激活>/doc-center.json`。

| 编号 | 操作 | 判定 |
|------|------|------|
| A01 | 点一个项目卡进详情 | 「领域视图」分区在流水线条之后、状态与操作之前；标题右侧有「刷新」 |
| A02 | 先滚到页面下部，再点页头锚点胶囊「领域」 | 页面往回滚，「领域视图」标题停在视口上部（标题上缘距窗口客户区上缘 ≤ 导航条高度 + 一个页边距） |
| A03 | 悬停「刷新」 | 提示与 `Domains.RefreshTip` 原文一致 |
| A04 | 打开一个孵化后还没做设计的已激活项目 | 分区只显示「该项目还没有设计文档——用 /design 生成后可在此查看领域结构」，没有域卡 |
| A05 | 打开一个未激活项目 | 显示「项目未激活——到『激活』分区激活后可在此查看领域结构」 |
| A06 | 打开一个只挂了技术栈的项目 | 显示 A04 的那句 |
| A07 | 临时副本：把项目目录改名移走后刷新总览，再进详情 | 领域分区显示「项目仓不可读——检查路径或 doctor 后重试」，「刷新」按钮是灰的点不动 |
| A08 | 连续进出详情 | 加载瞬间若看得见文字，只能是「加载中…」；不出现空白、不出现 `Domains.` 开头的键名 |
| A09 | 看全景标题 | 「领域全景 · N 个领域 · M 层」，N、M 与数据一致（例如 7 个领域 5 层） |
| A10 | 看说明条 | 与 `Domains.OverviewInfo` 原文一致 |
| A11 | 看层框 | 层头是「数字 + 层名」，数字从 1 连续编号，没有 ❶ 这类字符；只有含多个域的层显示「N 个领域」；含「核心」的层偏蓝、「支撑」偏紫、「基础数据」偏青、「通用」偏橙，其它层名偏蓝灰 |
| A12 | 数层间连接符 | 相邻层之间各一个：竖线、向下的三角、「依赖」二字；共 M − 1 个 |
| A13 | 看域卡 | 每张卡域名 + 副标（「N 对象」或「N 子功能」或「N 主线卡」）；相邻域卡颜色不同；鼠标悬停时卡片变亮；提示是「域名——副标，点击进入域详情」 |
| A14 | 看域卡行 | 靠左排、排不下时换行；窗口两侧没有大片不对称留白 |
| A15 | 找域间依赖图 | 只有存在依赖边时才出现；标题「域间依赖（related 解析）」；节点按层分组、分组顺序与上方层框一致；实线与虚线肉眼可分；**没有任何一条线穿过节点或层名**；下方提示与 `Domains.DepHint` 原文一致 |
| A16 | 看图例 | 第一项是竖线加小三角的「层间依赖」示意，其后每个层一个色点加层名 |
| A17 | 点域卡 | 面包屑是「领域全景 › 域名」；切域条里当前域高亮；域头是着色的域名加层名；**全景标题、层框、依赖图都不再可见** |
| A18 | 点「← 返回全景」；再进一个域后点面包屑里的「领域全景」 | 两种方式都回到全景；刚看过的域卡带白色描边；域详情的元素都不再可见 |
| A19 | 悬停切域条上的另一个域并点击 | 提示「切换到 域名」；点击后域名、对象图、鱼骨、实体卡整体换成新域 |
| A20 | 看对象清单副标 | 「职责 · 表前缀 · N 张表」三段里为空的段不出现（空表前缀或 0 张表时没有悬空的「 · 」） |
| A21 | 看对象关系图 | 聚合根是蓝底白字加粗，实体是绿色描边，子实体是紫色描边；每条边都有箭头指向目标，箭头都落在目标节点的左缘；关系文字在目标节点左侧的小块里；一个域里没有任何关系时图下方显示「该域文档未记录对象间关系——仅列对象」 |
| A22 | 看鱼骨 | 主干卡是蓝色、带编码、名称、说明；上方有子功能的列顶上有「子流程」标签、肋卡橙色；下方有支撑的列底下有「支撑」标签，肋卡按类别是青色（基础数据）、琥珀色（平台）、紫色（其余）；列间有向右的箭头；每列有一条竖线，在上排肋卡与主干卡之间、主干卡与下排肋卡之间露出，不穿过「子流程」「支撑」标签；图下方固定四项图例 |
| A23 | 悬停肋卡 | 提示是「名称——说明（编码）」，没有说明时是「名称（编码）」；很长的肋名被截断成一行 |
| A24 | 点主干卡「Order」 | 页面滚动，名为 Order 的实体卡出现在视口里 |
| A25 | 点一个没有同名实体卡的主干卡 | 页面不动 |
| A26 | 看实体卡区 | 标题「聚合根（N）」，N 与域里聚合根个数一致；卡里对象名是等宽字体；有表名的卡带一个表名芯片，悬停提示是表名 |
| A27 | 点可展开的实体卡 | 展开区出现，带虚线分隔；有「关系」「下属」「条件」中非空的行；再点一次收起；没有箭头的卡点了没反应 |
| A28 | 看下属行 | 形如「OrderItem（子实体） — 隶属 Order」，括号里的类型是灰字 |
| A29 | 看关联行 | 「关联」标签后是 `related` 拆开的各段芯片 |
| A30 | 点页面导航条各项 | 页面滚到对应面板；只有存在的面板才有入口；三个面板都没有的域不显示这条 |
| A31 | 临时副本：用 §7.1 的数据进「大仓域」 | 1 秒内对象图（55 个节点）、鱼骨（13 列）、实体卡（5 张）全部画完；鱼骨分成多行、没有横向滚动条；对象图与依赖图没有横向溢出 |
| A32 | 把窗口从最大化拖窄到约 800 像素宽再拖回 | 域卡行、鱼骨带、两张图跟着重排；没有内容被裁切；不出现横向滚动条 |
| A33 | 在 L2 时点导航条上的主题切换钮，深浅各切一次 | 两张图、域卡、层框、肋卡、实体卡的配色立即跟着变，不用重进页面 |
| A34 | 在 L2 时到设置页切语言再回来（或重进详情） | 仍停在刚才那个域；所有文字是所选语言；没有键名裸露 |
| A35 | 临时副本：手改 `profiles/<激活>/doc-center.json` 里某个域名并保存，回工作台点「刷新」 | 刷新期间按钮灰且文字是「刷新中…」；完成后新域名上屏 |
| A36 | 一个已激活、还没有 `doc-center.json` 的临时副本项目：首次进详情后看项目仓 | 出现 `profiles/<激活>/doc-center.json`（与 Vue 行为一致，属已知写副作用） |
| A37 | 键盘：在详情页按 Tab | 焦点依次可达域卡、切域钮、主干卡、实体卡、返回钮；焦点环可见；在域卡上按 Enter 进 L2，在实体卡上按空格展开 |
| A38 | 在对象图和鱼骨上滚动鼠标滚轮 | 整页滚动，滚轮没有被图的内部截走；图内部没有滚动条 |
| A39 | 进一个未激活项目的详情（领域分区显示「项目未激活…」），在「激活」分区里挂一个技术栈并激活 | 不用手点「刷新」，领域分区就换成「该项目还没有设计文档…」 |
| A40 | 临时副本：用 §7.1 的数据进「订单受理」，拖窄窗口到约 900 像素 | 依赖图的连线分道走在节点之间的走廊里，实线与虚线不叠在一起，任何一条线都不压节点和层名 |
| A41 | 临时副本（已激活，带 §7.1 数据）：进「订单受理」后到「激活」分区再加挂一个技术栈 | 领域分区不闪成「加载中…」，仍停在「订单受理」；如果此时手改过 `doc-center.json`，新内容已经上屏（静默重取） |
| A42 | 看页头锚点胶囊 | 一行四枚，文字依次是「领域」「状态与操作」「激活」「文档」；第一枚是「领域」，不是分区标题「领域视图」，也不是 `PageDetail.NavDomains` 这串键名。切到英文后第一枚是 Domains，其余三枚也都不是键名 |
| A43 | 隔离实例上做（会改这个实例的引擎位置设置，不要在用户日常用的实例上做）：停在有内容的领域分区，按 §7.2 S21 的四步让引擎失效，点分区头上的「刷新」 | 图与域卡都还在原处，没有被清空，也没有变成「引擎不可用」的失败态；页面顶部出现一条错误消息，文字与服务端短句一致（zh 形如「路径不存在或非目录：<路径>（E-ROOT-1）」）；按 S21 复原后再点「刷新」，正常重取 |

UIA 冒烟不覆盖、只能真机判的项：配色观感（A11、A13、A21、A22、A33）、连线不穿节点与分道（A15、A40，冒烟只数元素）、大仓耗时（A31）、窗口宽度重排（A32）、键盘与滚轮手感（A37、A38）、激活后自动重取（A39、A41，要经 P2 的激活分区操作）；S20、S21 的退路也落在这里（A02、A43，见 §7.2 的说明）。

## 9. 与总体设计的差异、与 Vue 对照的差异登记

### 9.1 与 `10-design-overview.md`

没有冲突。五处是对其条款的细化，或使用其预留的口子：

| # | 条款 | 本文做法 |
|---|------|----------|
| 1 | D-WN-17.3 允许图表色登记豁免（`10-design-overview.md:284`） | 使用豁免，登记表见 §6.9；是否保留由用户拍板（R-P4-6） |
| 2 | D-WN-19.3「状态一律经服务端真实端点构造，不手写项目仓文件伪造」（`10-design-overview.md:329`） | 解读为「状态不伪造」；数据文件走服务端的逐字返回路径，理由见 §7.1；是否接受这个解读由用户拍板（R-P4-17） |
| 3 | D-WN-16 纯逻辑平移清单里 P4 两行（`10-design-overview.md:269-270`） | §6.10 逐函数对应，另补了关系标签瘦身、实体卡、主干定位三组；自环与成环是原生新增的规则 |
| 4 | D-WN-18.4 把 404 定为「已不存在」态（`10-design-overview.md:300-302`） | 那是详情页页面级的态，归 P2；分区级 404 只显示服务端短句（§5.4） |
| 5 | D-WN-14.2 登记表每条有「标题键」与「胶囊键」两个字段，锚点胶囊文字取胶囊键；`domains` 行两个键都由 P4 入表（`10-design-overview.md:196`，修订 2）；D-WN-20.3 给 `PageDetail.NavDomains` 记了例外——键名在 P2 的前缀下，入表在 P4（`10-design-overview.md:400`） | 照此登记与入表：标题键 `Domains.Title`、胶囊键 `PageDetail.NavDomains`（§3.1）；键的登记行在 §4.1 末行。v1.0 写的「该键属 P2」是错的，已改 |

对 P2 契约的核对结果（v1.1：P2 设计已给出定稿签名，逐项对过；代码尚未落地，实施期再按 P2 实施记录复核一遍，不符以实施记录为准并回写本文）：

| # | 本文用到的 P2 契约 | P2 设计 v1.1 的写法 | 核对 | 用在哪 |
|---|--------------------|---------------------|------|--------|
| 1 | 宿主下发总览行的入口；项目数据已变后的再次下发 | `void SetRow(ProjectOverviewRow? row, ProjectChange reason)`，页面每次拿到或重拉总览后下发；写后重拉走 `void RequestRefresh(ProjectChange reason)`，`enum ProjectChange { Overview, ActivationOff }`（`11-design-p2.md:128`、`:134`、`:136`、`:144`） | 一致。本分区只读、没有写操作，只实现 `SetRow` 一侧，从不调 `RequestRefresh`；`reason` 的两个取值都忽略（§3.3 第 2 条） | §3.3 |
| 2 | 分区向页面消息条发消息的入口 | `void ShowMsg(InfoBarSeverity severity, string text, bool autoClose = false)`；错误类手动关（`11-design-p2.md:133`、`:143`、`:760`） | 一致。本分区只在「已有内容时刷新失败」发错误消息 | §3.3 第 5 条、§5.4、S21 |
| 3 | `SectionBox` / `StatePanel` 的前缀属性，与 `DomState`、`DomStateText` 两个 Id | `SectionBox`：属性 `Prefix`、`Title`、`Tools`、`Content`，标题 AutomationId `{Prefix}Title`；`StatePanel`：属性 `Prefix`、`State`、`Text`、`SubText`，AutomationId `{Prefix}State`、`{Prefix}StateText`（`11-design-p2.md:758-759`） | 一致。属性名改按 P2 的写法（v1.0 写的 `IdPrefix` 是本文自己起的名字；总览只说「带宿主前缀」，`10-design-overview.md:248-249`） | §6.2、§7.2 |
| 4 | `StatePanel` 的失败态能放「引擎不可用 + 服务端短句」两行 | 失败态是「调用方给文本，可选副文本」（`11-design-p2.md:759`） | 成立：主文本给 `Domains.EngineDown`，副文本给服务端短句。v1.0 的退化方案（只显示 `Domains.EngineDown`）作废 | §5.4 的 503 分支、§6.2 |
| 5 | 状态回放 | `object? CaptureState()`；还原经 `void Init(IDetailSectionHost host, string projectId, object? restoredState)`（`11-design-p2.md:127`、`:129`、`:147`） | v1.0 写的 `RestoreState()` 在 P2 契约里不存在，已改 | §3.4 |
| 6 | 锚点胶囊的生成、点击后的滚动目标 | 胶囊每枚是一个 Button，名称取登记行的胶囊键，不设 AutomationId；点击把分区标题滚到视口顶部附近，目标是 `FrameworkElement? AnchorTarget`（`11-design-p2.md:126`、`:589`、`:590`） | 一致。本分区的 `AnchorTarget` 返回 `DomTitle`（§6.2）；登记行与键见 §3.1 | §3.1、§6.2、S19、S20 |

### 9.2 与 Vue 对照

| # | Vue 现状 | 原生做法 | 性质 |
|---|----------|----------|------|
| 1 | 三张图由 mermaid 渲染，依赖 mermaid 运行时 | XAML 原生绘制；无「未就绪」「渲染中」「渲染失败」三态，对应 4 个键不搬（§4.4） | 定案要求（`00-roadmap.md:66-67`） |
| 2 | 依赖图与对象图限高 520 像素、框内滚动；鱼骨横向内滚（`styles.css:486`、`:580`） | 不限高、不内滚；鱼骨分带 | 遵守 D-WN-17.2；见 R-P4-7 |
| 3 | 层序号 `❶❷…` | 数字徽标 | 遵守 D-WN-17.5 |
| 4 | 域卡行居中（`styles.css:443`） | 左对齐 | 遵守 README 全宽约定 |
| 5 | 手动刷新失败时把已有内容整个换成错误行；首次加载（静默）失败时没有任何提示，永远停在「加载中…」（`DomainsSection.vue:47`、`:52`） | 没有内容时进失败态并给出 `Domains.LoadFailed`；有内容时保留内容、只发消息条 | 改进；回退成本极低 |
| 6 | 激活后领域视图不自动重拉（`DomainsSection.vue:52`、`:56`） | 激活签名变化自动重拉 | 修补 Vue 现状缺口 |
| 7 | 不可读项目的领域分区永远停在「加载中…」（`DomainsSection.vue:37`、`:347`） | 显示「项目仓不可读…」并禁用刷新 | 修补 Vue 现状缺口 |
| 8 | 手编文件形状垃圾时的退化渲染 | 按 §5.3 降级：非对象域条目跳过、自环与逆向边不画、空关联行不显示 | 容错，不是照搬 |
| 9 | 关系标签先截 16 字（`DomainsSection.vue:181`） | 不截字，限宽 150 + 省略号 | 等价替代 |
| 10 | 切主题后已画的 mermaid 图不重画 | 即时重画 | 修补 |
| 11 | L2 页面导航悬浮在窗口右缘 | 页内跳转条 | 见 D-P4-10、R-P4-8 |
| 12 | 页面导航有 `active` 高亮 | 无 | 随 #11 |
| 13 | 层框配色与 mermaid 子图配色参数略有差异；Vue 关联行在只有占位 `—` 时仍显示一个「—」芯片 | 统一一套层色；占位段照拆照显，不特殊处理 | 微调 |
| 14 | 鱼骨列下限 110、箭头格 48（`styles.css:488`、`:521`） | 列宽 150–260、箭头格 40 | 微调（为了少换行） |
| 15 | 层间连接符标签取的是 `gui.rp.thDepends`（`DomainsSection.vue:360`），不是同名的 `gui.dom.depLabel` | 原生自有一键 `Domains.DepLabel`，值取 `gui.rp.thDepends` | 键归属调整；显示文字不变（§4.1、R-P4-11） |

无差异、但实施者必须照搬的两处（列出来免得被当成可改）：鱼骨肋卡的 `col` 越界收拢到末列（`DomainsSection.vue:261-265`）；对象图按名找宿主取第一个同名对象（`DomainsSection.vue:226`）。

## 10. 后端变更

**无。** P4 不需要、也不允许改 `engine/gui/server.js`、`engine/gui/lib/`、`engine/cli`。已知摩擦点都在客户端侧处理：`funcview` 的写副作用如实呈现（§5.1、A36）；弱契约靠容错解析（§5.3）；没有「按域取数」或「强制重生成」的端点——不做。

## 11. 风险与未决项

「需拍板」= 需要用户或主会话决定；本文给了默认值，被否决时按「回退成本」处理。

| # | 类别 | 内容 | 默认处置 / 回退成本 |
|---|------|------|---------------------|
| R-P4-1 | **依赖缺口** | P2 的详情页壳、分区契约与复用件尚未落代码。v1.0 成稿时设计目录里没有 P2、P3 的分期设计，本文对 P2 的引用全是 `10-design-overview.md` 里的契约名；v1.1 已按 `11-design-p2.md`（v1.1）的定稿签名逐项对齐（§9.1 的核对表），但那是设计稿对设计稿，P2 实施时仍可能改签名 | 次序是 P2 → P3 → P4 串行（D-WN-21.1，`10-design-overview.md:428`）。P4 实施开工前，P2、P3 的实施记录必须已在同目录；按实施记录把 §9.1 的核对表（六项）再过一遍，不符以实施记录为准并回写本文。冒烟里带〔P2〕的元素 Id、锚点胶囊在 UIA 里的实际形态同理 |
| R-P4-2 | **未覆盖（v1.1 缩小了范围）** | 「首次加载就 503」的失败态（`Domains.EngineDown` + 服务端短句）仍无法用真实端点确定性构造：引擎不可用时 `/api/overview` 与 `funcview` 同时 503（本轮实测，§12.2 的 G4、G5），详情页拿不到总览行。能确定性构造的是另一半：页面已打开、分区已有内容时让引擎失效，再点分区刷新——扩展段 S21 覆盖它（消息那半条还依赖一项未验证，见 R-P4-19） | 失败态的 503 分支只靠代码审读，如实列为冒烟未覆盖项；刷新路径由 S21 覆盖 |
| R-P4-3 | **未实证** | 夹具依赖的三个前提只在源码仓引擎上实跑，发布闭包（冒烟用的 `engine-root`）上没跑：孵化即激活；仅栈激活；`vue3-engine` 在引擎根的技术栈清单里（不在则孵化直接 400，`server.js:520-535`） | 实施期在 `smoke-ui` 的隔离实例实跑 S01 确认；不是预期结果就停下上报，不得改夹具绕过（「零栈孵化 + 手写激活文件」会触碰 D-WN-19.3 的字面，须先拍板） |
| R-P4-4 | **未实证** | 两张图的布局公式只在 Node 原型上验证（§12.4），没有在 WinUI 上画出来看过；常量（节点宽、列间距、走廊宽）可能要按真机观感微调 | 实施移植后先按 §12.4 的夹具跑一遍七条不变量，再上真机；常量可调、不变量不可破 |
| R-P4-5 | **未实证** | 性能目标（500 毫秒）是目标值不是实测值；几百个对象时在 UI 线程铺元素是否掉帧没量过 | 实施期实测写进实施记录；超标再议分批铺 |
| R-P4-6 | **需拍板** | 图表类别色豁免（§6.9）：保留 Vue 的固定色相，而不是映射到系统主题画刷。系统画刷只有五个色系、且强调色随用户设置而变，给不了「每域一色」，对象三色也可能与强调撞色 | 默认采用豁免。否决的话回退成本=改调色板一处，但「每域一色」退化为「每类一色」 |
| R-P4-7 | **需拍板** | 图框不限高：单域对象很多时对象图是一根长列（本轮原型：60 对象约 2500 逻辑像素高，120 对象约 6100），页面会很长；Vue 是限高 520 加框内滚动 | 默认不限高（遵守 D-WN-17.2，不引入嵌套滚动）。若用户在真机验收时嫌长：改为限高内滚，前提是 P3 实施记录已用真实滚轮证实内层 `ScrollView` 的滚轮能链到外层（`10-design-overview.md` R-3）；回退成本=一处容器 |
| R-P4-8 | **需拍板** | L2 页面导航从悬浮改为页内条：图很长时滚到下面看不到它 | 默认页内条。若用户要悬浮：需要外壳或 `Popup` 配合，焦点与 UIA 行为本轮未验证，另开一小段验证后再做 |
| R-P4-9 | 观察 | 本轮实读发现 `WrapLayout` 没有间距属性（`Views/WrapLayout.cs:12-58`） | 不改它（P1 复用件冻结）；间距用项的外边距。若真机看着挤，按 D-WN-16「只加可选成员」给它加间距属性并跑全量冒烟 |
| R-P4-10 | 观察 | `funcview` 的 `related` 被动词表不含「被下单」（本轮夹具里「订单受理（被下单）」解析成正向实线）。Vue 同样如此 | 逐函数平移，不改语义；进追平判定表的「Vue 现状缺口」 |
| R-P4-11 | 命名 | 层间连接符标签：Vue 模板显示的是 `gui.rp.thDepends`（zh「依赖」/ en `Depends`），而 `gui.rp.*` 按前缀对应归 P2 的 `Report.*`；同名的 `gui.dom.depLabel` 是死键，en 值是 `depends on`，与界面不符 | 默认：原生自有一键 `Domains.DepLabel`，值取 `gui.rp.thDepends`，不与 P2 的键耦合。P2 若明确要求共用 `Report.ThDepends`，改一处引用、减一个键 |
| R-P4-12 | 观察 | 层间依赖图节点不可点。Vue 的 mermaid 节点也不可点 | 不做。要做的话是新增交互，需另议 |
| R-P4-13 | 文档勘误 | roadmap §5 三处句面与代码不符（§1.4 #2–#4） | 请主会话决定是否修订 roadmap；本文未改 |
| R-P4-14 | 约束回访 | 主题切换后要重画两张图，是 P1 页面没有的新行为 | A33 真机必验；`ActualThemeChanged` 事件订阅在分区卸载时退订（D-WN-15.8，`10-design-overview.md:221`） |
| R-P4-15 | 隔离纪律 | v1.0 取证期间观察到 47790 端口被别的会话的实例占用 | 实施者自起实例前先查端口空闲；本文两轮用的都是空闲端口——v1.0 用 47792，v1.1 用 47793 |
| R-P4-16 | 未运行 | 本轮未跑 `dotnet build`、两级冒烟、gui 测试、真机（设计轮未改代码） | 基线以 `02-impl-pages.md:209` 的记录为准，不是本轮复跑结果 |
| R-P4-17 | **需拍板** | 冒烟夹具把一份手编 `doc-center.json` 放进临时项目副本（§7.1）。D-WN-19.3 的字面是「不手写项目仓文件伪造」，本文解读为「伪造的是状态」；不这么解读的话，下排肋卡、`cat`、虚线边（「被引用」）、越界 `col` 这些分支没有真实形态的数据可测——生成器恒产出空 `lowerRibs`（`lib/doccenter.js:393`、`:464`），而经 `PUT .../{id}/doc` 写设计文档让生成器合成这条路本轮没有验证（文档树的范围见 `lib/docs.js:4`），且同样覆盖不到下排肋卡 | 默认按本文解读做。否决的话：只保留经端点构造的状态与「孵化后空契约」数据，S03–S14 改用生成器能产出的形态并删掉下排肋卡相关断言，覆盖缺口如实登记 |
| R-P4-18 | **未验证** | 容器类元素（`Border`、`StackPanel`、`ItemsRepeater`、`Canvas`）带 `AutomationProperties` 之后是否进 UIA 树，本轮没有验证；P1 的冒烟只对 `TextBlock`、`Button`、`TextBox`、`RadioButton` 断言，没有先例。网上检索没有得到权威文档原文，不作为依据 | 冒烟断言只落在 `TextBlock`、`Button`、`HyperlinkButton` 上（§7.2）；容器 Id 只供人读。实施期若顺手验证了容器可见，可以加容器级断言；不可见也不得为此改断言口径 |
| R-P4-19 | **未验证** | S20、S21 各依赖一项本轮没有验证的 UIA 行为：① 滚出视口的元素能不能被驱动 Invoke（S20 点胶囊那一步；P1 驱动里的 Invoke 调用点按设计都在视口内，没有先例）；② `InfoBar.Message` 的文本是否以文本元素暴露（S21 的消息断言；P2 同样没有验证，`11-design-p2.md:1049`）。两项都要等 P2 的实施记录或 P4 实施期首跑 | 按各自的退路降级（§7.2 的说明）：① 只留 S20 的前置半条，滚动判据转真机 A02；② 只留「内容不动 + 服务端回读」，消息转真机 A43。不得为了让断言通过而去改被测的行为 |
| R-P4-20 | 命名 | `PageDetail.NavDomains` 的键名前缀归 P2（`PageDetail.*` ↔ `gui.detail.*`，`10-design-overview.md:400`），入表却归 P4（§3.1）。按「期」看串表增量时，这个键会显得像放错了期 | 默认保留这个键名：前缀是「原生 ↔ Vue」的固定对应（`10-design-overview.md:421`），改成 `Domains.*` 反而对不上 `gui.detail.*`。P4 实施记录的串表增量表里给这个键注明「前缀归 P2、P4 入表」 |

## 12. 验证记录（本轮实读实跑；未运行项如实列出）

### 12.1 实读与脚本计数

| 项 | 动作 | 结果 |
|----|------|------|
| 必读材料 | Read：`engine/gui-winui/README.md`、`00-roadmap.md`、`02-impl-pages.md`（全文，含 §10–§11）、`10-design-overview.md`（全文）、`.claude/skills/design/SKILL.md` 与 `d4-interaction.md`、`.claude/rules/engine-rules.md` 的 ER-04 | 已读 |
| Vue | Read：`DomainsSection.vue` 全文、`mermaid.js`、`zh-CN.mjs`、`en.mjs` 的 `gui.dom.*` 段、`styles.css:1-70`、`:140-244`、`:400-589`、`DetailView.vue` 全文、`store.js:76-106`、`api.js`；`OpsSection.vue:14-50`、`ActivateSection.vue:84-90`、`DocsSection.vue:20-26` | 已读 |
| 服务端 | Read：`server.js` 全文、`lib/doccenter.js` 全文、`lib/domains.js` 全文、`lib/scaffold.js`、`lib/engine.js`、`lib/registry.js`、`test/funcview.test.js` 全文、`core.js:1-200` 与 `:1000-1254`、`test/helper.js`、`i18n.js`；grep `engine/cli/lib/lang/{zh-CN,en}.js`、`engine/doc-center/doc-center.html`（`engine/doc-center/doc-center.html:2835-2944` Read）；成稿后的自查又读了 `server.js:499-556`（孵化路由）、`lib/scaffold.js:1-34`、`lib/docs.js:4-18` | 已读 |
| 原生 | Read：任务点名的全部文件，另加 `WrapLayout.cs`、`ProjectListPage.xaml(.cs)`、`Services.cs`、`LocalizationService.cs`、`MainWindow.xaml`、`ShellViewModel.cs`、`csproj`、`smoke-ui.ps1`、`SmokeUi.csproj`、`check-res-keys.mjs`、`smoke.ps1:1-60`、`App.xaml.cs`、`Program.cs`、`LaunchOptions.cs` | 已读 |
| P2 交付件现状 | v1.0：`ls` 设计目录与 `Views/`、`ViewModels/`、`Infrastructure/`；对 `ProjectDetailPage`、`SectionBox`、`StatePanel`、`DetailSectionRegistry`、`DomainsSection` 等做工程内 grep。v1.1（评审修订轮）重做了一遍 | v1.0 时设计目录只有 00、01、02、10、gate1、gate2 六份（本文是第七份），工程内零命中。v1.1 复读时 `11-design-p2.md`、`12-design-p3.md`、`14-design-p5.md`、`15-design-p6.md` 已在；工程仍未落 P2 的代码——`engine/gui-winui/` 顶层没有 `Controls/`，`Views/` 下没有 `Sections/`，两份 `Resources.json` 各 142 键、都没有 `PageDetail.NavDomains` |
| 字典键使用计数 | 脚本：对 `engine/gui/src` 下全部 `.vue/.mjs/.js` 逐键计数 `'键'` 与 `"键"` 出现次数；zh / en 占位符集合逐键比对 | `gui.dom.*` 45 键；44 键只在 `DomainsSection.vue` 出现；`gui.dom.depLabel` 全源码 0 命中；占位符不一致 0 处 |
| 成稿后的文档自检 | 脚本一：把本文 §4.1、§4.3、§4.4 表里的 zh / en 值与 `zh-CN.mjs`、`en.mjs` 逐字比对，并核对表里写的行号、占位符编号、原生键名换算、各节标题里的个数与键数核对段。脚本二：把全文 375 处 `path:line` 引用的原文打出来逐条回看。脚本三：检查 AutomationId 的角色词与 §6.14 汇总表的一致性。脚本四：把 §7.1 的夹具按文档原样构造出来，用平移自 Vue 的逻辑重算期望表。脚本五：检查全文的节号、决策号、风险号、验收项号、断言号、串表键、画刷键是否都有定义 | 文案：改掉初稿 3 处错（搬运键数写成 44，实为 41；`Domains.DepLabel` 的 en 值与所标来源键不符；漏列不搬的 `gui.dom.depLabel`），复验 0 处不一致。引用：改掉二十余处不带文件名的行号（补全文件名，免得读者指错文件）与初稿对 D-WN-17 各条款的行号偏移（整体差一行）。Id：20 个 Id 改成以 D-WN-20.2 的角色词结尾，全文 53 个 Id 与汇总表一致。夹具：抓到 1 处错（见 §12.4 末段）。交叉引用：0 处悬空。这些脚本与取证输出都放在隔离临时目录里，收尾时随目录删除，本文只留结论 |
| 评审修订轮的复核（v1.1） | 四个检查，先分四次跑，定稿前合并成一个脚本在最终稿上复跑一遍；脚本放在 `%LOCALAPPDATA%/Temp/p4-rev-20261211/scripts/` 与 `%LOCALAPPDATA%/Temp/p4-rev2-20261211/scripts/`，收尾时随目录删除。**脚本一**：把 §4.1、§4.3、§4.4 三张表的 zh / en 值与两份字典逐字比对，核对表里写的行号、占位符编号、键名换算、三个小节标题里的个数、D-P4-13、计数自洽句、键数核对段，以及与现有串表撞键。**脚本二**：把全文带行号的引用逐条解析——核对文件存在、行号在范围内，再把被引行的原文打出来逐条回看。**脚本三**：§6.14 汇总表与全文出现的 `Dom*` 是否一致，角色词是否都取自总览 D-WN-20.2 那一行。**脚本四**：全文的节号、决策号、风险号、验收项号、断言号、反向验证号、`Domains.*` 与 `gui.dom.*` 键是否都有定义；每张表的列数是否与表头一致；旧写法（`RestoreState()`、`IdPrefix`、「该键属 P2」、「四处假设」）是否还留在正文 | 脚本一：§4.1 42 行（`gui.dom.*` 40、`gui.rp.*` 1、`gui.detail.*` 1）、§4.3 7 行、§4.4 5 行，142 + 42 + 7 = 191，0 处不一致。脚本二：495 处引用、43 个文件，0 处解析不了；v1.0 之后改过的被引文件是总览与 P2、P3、P6 的设计稿（共四份），它们被引的行全部重读过。脚本三：53 个 Id，0 处不一致。脚本四：D-P4 16 条、R-P4 20 条、A 43 条、S 21 条、RV 4 条，0 处悬空，表格列数 0 处不齐。隔离实例上另有一次复跑（G5） |

### 12.2 隔离实例取真实载荷

环境：v1.0 取证用 `%LOCALAPPDATA%/Temp/p4-design-20261211/`（`home`、`tmp`、`work`、`out`、`scripts`，收尾时整个目录已删除）；`node engine/gui/server.js --port 47792`，环境变量 `USERPROFILE` / `HOME` / `TEMP` / `TMP` 指向隔离目录，`ENGINE_LANG` 分别取 `zh-CN` 与 `en`；每次用完按 spawn 记下的 PID 结束，并核对 47792 已释放、PID 已不存在（收尾时复核：47790–47799 无监听，命令行里带该临时目录名的进程为零）。v1.1 的 G5 另起一个隔离实例：`%LOCALAPPDATA%/Temp/p4-rev-20261211/`，端口 47793，同样的隔离环境变量，PID 67124 结束后核对 47793 无监听；本轮的校验脚本也放在这个目录里，定稿前复跑用的合并脚本放在 `%LOCALAPPDATA%/Temp/p4-rev2-20261211/`，两个目录收尾时都已删除。全部写操作只落在隔离目录里的项目副本。

| 样本 | 构造（全部经真实端点） | 抓到的结果 |
|------|--------------------------|------------|
| A0 孵化后空契约 | 带栈孵化，不放设计文档 | 200，`{domains:{},domainDetails:{}}`；项目仓里没有生成 `doc-center.json` |
| A1 生成器 rich | A0 的项目里放 `domain-model.md`（2 个域清单表 + 2 个对象清单表）、`data-model-*.md`、带 2 个模块的 `INDEX.md` | 5 域 / 4 层；`related` 5 个域都有（「导出」「创作迭代（被引用）」「全部业务域」「—」「导出分发、创作迭代（被调用）」）；2 个域有详情（5 个、3 个对象）；对象含 `aggregate` / `child` / `entity` 三类与 `parent`；落盘文件 `_generated.version = 3` |
| B 生成器 fallback | 另一个孵化项目里放 `business-arch.md`（多级标题） | 4 域 / 3 层（业务域 ×2、核心域、基础数据域）；主线各 1 列；上排 2、1、1、0；`domainDetails` 为空；`related` 全空 |
| C 未激活 | 零栈孵化 | 空契约；总览行 `active: ""`、`stacks: []` |
| D 仅栈 | 对 C 调仅栈激活 | `result.status = "activated"`，`warns` 含 E-07；`funcview` 仍是空契约；总览行 `active: ""`、`stacks: ["vue3-engine"]` |
| E 手编全字段 | 往 B 的项目写无 `_generated` 的 `doc-center.json`（含下排肋卡与 `cat`、`condition`、「被回调」、「全部业务域」、未知层名、越界 `col`） | 返回与写入的 `module-docs` 逐字相等 |
| F 大仓 | 第三个孵化项目里放 60 行对象清单与 40 个 INDEX 模块 | 2 域；单域 60 对象（聚合根 6、实体 36、子实体 18）、主线 40 列、`tableCount` 0、`tablePrefix` 空串；请求耗时 14 毫秒 |
| G 404 | 未知项目 id | 404「项目不在注册表中」/「Project not in the registry」 |
| G2 损坏 JSON | 把手编文件写成非法 JSON | 200 空契约；文件内容原样未被改写 |
| G2 缺字段手编 | 域只有 `name`、详情只有 `objects:[{name}]` | 原样返回 |
| G2 `module-docs` 为字符串 | `{"module-docs":"oops"}` | 200，`result` 是字符串 `"oops"` |
| G3 热进程删 core | 引擎副本在 PUT 校验通过后删掉 `lib/core.js` | 同一进程内 `funcview` 仍 200（core 已缓存在内存） |
| G4 冷启动引擎失效 | 引擎副本 PUT 成功后删 `engine-manifest.json`，重启服务 | `funcview` 与 `overview` 均 503（E-ROOT-2 短句）；未知项目仍 404；`GET /api/projects` 仍 200 |
| G5 热进程引擎失效（v1.1 复跑；四步照 P2 设计 §5.2，`11-design-p2.md:847`） | 带栈孵化一个项目后：把发布闭包的 `engine-root` 复制到隔离工作目录的 `engine-tmp` → `PUT /api/settings {engineRoot}` → 删掉它 → 再 `PUT /api/settings {theme:"dark"}`（只改主题） | 第一步 PUT：200，`ok:true`，`funcview` 200。删掉副本后、第二次 PUT 之前：`funcview` 与 `overview` 仍 200（与 G3 一致）。第二次 PUT：HTTP 200，响应体里 `settings.ok:false`、`effectiveRoot:null`、`engineVersion:null`、`source:"manual"`。随后 `funcview` 与 `overview` 均 503，短句「路径不存在或非目录：<路径>（E-ROOT-1）」；`GET /api/projects` 仍 200。`PUT /api/settings {engineRoot:null}` 复原后 `funcview`（空契约）与 `overview` 回到 200 |
| G2 目录不可读 | 把项目目录改名移走 | 总览行只有 `id`、`root`、`note`、`error`（「--root 路径不存在：<路径>」/「--root path does not exist: <路径>」）；该项目的 `funcview` 200 空契约 |

### 12.3 WinUI 1.8 元数据、主题画刷键、字形

| 项 | 动作 | 结果 |
|----|------|------|
| 元数据成员 | 脚本在本机 NuGet 缓存 `microsoft.windowsappsdk.winui/1.8.260803003/metadata/Microsoft.UI.Xaml.winmd` 里做整词命中 | 实存（各 ≥ 1）：`StrokeDashArray`、`StrokeDashCap`、`StrokeStartLineCap`、`StrokeEndLineCap`、`StrokeLineJoin`、`Polyline`、`Polygon`、`Path`、`Rectangle`、`GeometryGroup`、`PathGeometry`、`PathFigure`、`LineSegment`、`PolyLineSegment`、`Canvas`、`ActualThemeChanged`、`SizeChanged`、`MaxLines`、`TextTrimming`、`ItemsRepeater`、`StackLayout`、`StartBringIntoView`、`BringIntoViewOptions`、`VerticalAlignmentRatio`、`AnimationDesired`、`LinearGradientBrush`、`GradientStop`。不存在：`HorizontalAnimationDesired`、`VerticalAnimationDesired`（只有 `AnimationDesired`） |
| 主题画刷键 | 脚本在该包的 `.pri` / `.dll` 里按 UTF-16LE 搜键名 | §6.9 白名单各键均命中 ≥ 4 个文件；5 个不存在的键 0 命中 |
| 字形 | 脚本解析 `C:\Windows\Fonts\SegoeIcons.ttf`（本机「Segoe Fluent Icons」的实际文件名）的 cmap | 覆盖 2036 个码位；`\uE76C`、`\uE70D`、`\uE70E` 均实存 |
| 局限 | 以上是静态核对 | 控件在运行期的实际行为（`Expander` 未采用即因此）、DPI 下的观感、`StartBringIntoView` 在嵌套滚动容器里的落点，都要实施期与真机确认 |

### 12.4 布局算法原型（Node，不是 WinUI 实测）

把 §6.4、§6.6、§6.7 的公式写成脚本，喂 §12.2 抓到的载荷和两个压力夹具，检查七条不变量与「标签互不重叠、标签不压节点、对象图的边只连相邻列」。

| 夹具 | 可用宽 900 / 1190 / 1790 下的结果 | 违反 |
|------|------------------------------------|------|
| A1（5 域 4 层 8 边） | 每行 3 / 5 / 7 个节点；走廊宽 40；画布 736×620、1184×620、1632×620 | 0 |
| E（6 域 5 层 6 边） | 每行 4 / 5 / 8；走廊宽 16；画布 840×790、1040×790、1640×790 | 0 |
| F（2 域 2 层 2 边，一实一虚） | 每行 4 / 5 / 8；走廊宽 28；画布 900×304、1112×304、1748×304 | 0 |
| 压力 A（20 域 3 层，一个枢纽 19 条边） | 每行 4 / 5 / 8；走廊宽 28；最多 2 条车道；画布 900×654、1112×654、1748×534 | 0 |
| 压力 B（12 域，链式 + 反向，7 边） | 每行 3 / 5 / 7；走廊宽 40；最多 3 条车道 | 0 |
| 对象图：创作迭代（5 对象）/ 大域（60 对象）/ 120 / 300 | 画布 664×182 / 664×2492 / 664×6092 / 664×15272；边只连相邻列；标签不重叠、不压节点 | 0 |
| 鱼骨：40 列主线 | 带划分 4×10 / 6,6,6,6,6,6,4 / 9,9,9,9,4（列宽 150） | — |
| §7.1 冒烟夹具（7 域 5 层 8 边：7 实 1 虚） | 每行 4 / 5 / 8；走廊宽 28；最多 2 条车道；画布 900×796、1112×796、1748×796。对象图：订单受理 664×236（4 边 4 标签）、大仓域 55 对象 664×2768（54 边 21 标签）。鱼骨 13 列：4,4,4,1 / 6,6,1 / 9,4 | 0 |
| 对象图深度规则（含成环） | §6.6 第 1–2 步的规则单独写成脚本：4 个真实域（创作迭代、素材品牌、大域、小域）+ 7 个对抗夹具（二元环、三元环加尾巴、自指与未知宿主、12 层链、两个聚合根互为父子、重名、宿主是自身后代） | 0 |

两处如实说明：

- 上表的脚本在成稿后又跑了一遍，并去掉了关系标签的 16 字截断（与 §6.6 一致）；数字与初稿记录的一致。
- 初版脚本里对象图的深度函数在成环数据上会算错（把环上节点的深度覆盖成更深的值）。真实载荷里没有环，所以当时没有暴露；§5.3、§6.6 第 2 步的规则是自查时重新写的，用「对象图深度规则」那一行单独复验过。初版脚本对「按名找宿主」取的是最后一个同名对象，与 Vue 的 `objects.find`（取第一个，`DomainsSection.vue:226`）不同，已在 §6.6 第 1 步写明以 Vue 为准。

原型第一版用「每条边各占一条车道」，枢纽场景走廊宽到 232 像素；改成「同源同侧同线型的出边共用干线」后降到 28。这就是 §6.4 第 8 步的来历。

§7.1 的期望表不是手算的：夹具按文档里的 JSON 与生成规则写成脚本，再用平移自 `DomainsSection.vue:64-133` 的逻辑算出层序、域卡副标、域间边、副标、边标签、实体卡、关联段、鱼骨按列归组。自查时它抓到一处错：初稿夹具写的是「支付结算（被回调）」，而「被回调」不在被动词表里，解析出来是实线、总共只有 7 条边；改成「被引用」后才是期望的 8 条（7 实 1 虚）。

**未运行（如实）**：`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、gui 的 `npm test` 与 `vite build`、`check-res-keys.mjs`、真机操作。本轮是设计轮、未改代码，故未跑；现状基线以 `02-impl-pages.md:209` 的记录为准，不是本轮复跑的结果。v1.1 补跑了 `check-res-keys.mjs` 这一项：`串表键集一致: 142 键成对（zh-CN = en-US，无空值）`，退出码 0——这是串表现状的基线（两份各 142 键，没有 `PageDetail.NavDomains`，也没有 `Domains.*`），不是对 191 的验证。

## 13. 移交清单

1. **给 P4 实施者**：
   - 开工条件：P2、P3 的实施记录已在同目录（R-P4-1）；读完 §2、§9.1、§11；按 P2 实施记录把 §9.1 的六项核对再过一遍。
   - 登记领域分区的四件随动（总览 D-WN-19.5 的随动规则与 P2 的随动清单，`10-design-overview.md:345`、`11-design-p2.md:111-114`；漏一件冒烟就红或漏检）：① 往两份串表入 `PageDetail.NavDomains`（§4.1 末行，zh「领域」/ en `Domains` 逐字）；② 登记行两个键都填——标题键 `Domains.Title`、胶囊键 `PageDetail.NavDomains`（§3.1）；③ 确认 P2 冒烟 I-4 的期望清单里出现「领域」——它自维护，不用改，但要保证这个键在串表里、也在驱动读的键清单里（§7.2 的说明）；④ 自己的冒烟补 S19–S21（§7.2）。
   - 顺序：先做 `EngineApi.Domains.cs` 与解析器，用 §12.2 的八种形态验证（D-WN-18.3）；移植两个布局函数，先用 §12.4 的夹具（含 §7.1 的冒烟夹具与成环用例）跑一遍七条不变量与「边只连相邻列」；再上界面；最后补 §7 的冒烟并做反向验证（至少 RV2、RV4 各一条）。
   - 实施记录按 D-WN-21.5 的十章写（`10-design-overview.md:441-451`），另加：硬编码色豁免登记（§6.9 原样，含换算后的 `#rrggbb`）、性能实测值（§6.13）、`funcview` 写副作用说明、§9.2 的差异登记、新增 7 个键的 en 来源「补译」、串表增量表里给 `PageDetail.NavDomains` 注明「前缀归 P2、P4 入表」。
   - 断言口径：只落在 `TextBlock` / `Button` / `HyperlinkButton` 上（§7.2、R-P4-18）。
2. **给 P2、P3**：两份设计给 P4 留的口子（P2 的随动清单，`11-design-p2.md:111-114`；P3 的 R-17 与 I-4 随动，`12-design-p3.md:723`、`:473`）P4 已在本文接住，见上面第 1 条与 §3.1，不需要它们再为 P4 改动。另外两条一直成立：分区状态记录是 `(DomainKey, ExpandedEntityName)` 两个值，走 `CaptureState()` 与 `Init` 的 `restoredState`；不可读项目的详情页要能进（领域分区显示不可读提示，A07）。
3. **给主会话**：(a) R-P4-1 依赖缺口与排期含义——P4 实施排在 P2、P3 之后；(b) 需拍板项四个，均有默认值：R-P4-6（图表类别色豁免）、R-P4-7（图框不限高）、R-P4-8（页面导航改页内条）、R-P4-17（夹具数据文件的放法）；(c) 未验证、实施期要补的三条：R-P4-3（发布闭包上的孵化即激活）、R-P4-18（容器是否进 UIA 树）、R-P4-19（滚出视口的元素能否 Invoke、`InfoBar` 消息文本是否暴露）；(d) R-P4-13 的 roadmap 句面修订；(e) 评审三条里第 1、3 条不涉及 P4，本文没有可改的地方，理由见文末「修订记录」。
4. **给用户**：真机验收用 §8；写类与破坏类核对（A07、A31、A35、A36、A41）只在临时副本项目上做，A43 只在隔离实例上做。

## 修订记录

评审提出三条须在实施前解决的问题。逐条核对结论：**第 2 条属实，已改；第 1、3 条不涉及本文，未改**。「修订前行号」指本文 v1.0 的行号。其它文档的行号以本轮收尾复读时的工作区为准——总览、P2、P3、P5、P6 的设计与本文由并行会话在同一轮里各自修订，行号一直在动，所以本文对它们一律带节号或决策号，行号只作定位。

### 修订 1　「领域」锚点胶囊的串表键与登记行（评审：P2 对 P4）——属实，已改

- **原文**（修订前 `:136`）：「分区登记表加一条：分区 id `domains`、标题键 `Domains.Title`、控件类型 `DomainsSection`、进锚点导航 = 是。锚点胶囊文字是 `gui.detail.navDomains`「领域」，不是分区标题「领域视图」；该键属 P2 的 `PageDetail.NavDomains`」。串表增量是 142 + 41 + 7 = 190（`:260`），里面没有这个键；冒烟 S01–S18（`:804-823`）没有胶囊断言；全文没有「I-4」。
- **核对**（本轮实读实跑）：
  - 评审指出的三点都属实。按修订前总览与 P2 设计的字段（登记表只有一个标题键，胶囊由它生成），照原文登记后胶囊会显示成分区标题「领域视图」；原文说该键「属 P2」，而 P2 并不定义它。
  - 键无人定义：本轮开始时 `grep -n -o 'NavDomains\|navDomains'` 于 10–15 号六份设计，只命中 `11-design-p2.md` 的两行（登记表的 `domains` 行与「不搬的 Vue 键」表）与本文 v1.0 的第 136 行。脚本读两份 `Strings/{zh-CN,en-US}/Resources.json`，各 142 键，都没有 `PageDetail.NavDomains`（收尾复跑仍是各 142 键、无此键）。
  - 缺键的后果：`Infrastructure/LocalizationService.cs:85-93`，缺键先回退 zh-CN，再回退键名本身（`:92` `return key;`）。
  - 漏检：`grep -c "I-4"` 于修订前的本文得 0；S 行 18 条里提到胶囊、`DetailNavPills` 或 `NavDomains` 的为 0。P3 设计 §8.2 把 P4 落地时 I-4 的随动指给了 P4，本文没有接。
  - Vue 字典：`gui.detail.navDomains` 是「领域」/「Domains」（`lang/zh-CN.mjs:371`、`lang/en.mjs:371`），全源码只有一处使用，在 `views/DetailView.vue:108`。
  - 归属现在各处口径一致，都定为 P4 入表：总览 D-WN-14.2（`10-design-overview.md:196`：`domains` 行的标题键 `Domains.Title`、胶囊键 `PageDetail.NavDomains`，两个键都由 P4 入表）与 D-WN-20.3 的例外行（`10-design-overview.md:400`）；P2 设计 §1.6（`11-design-p2.md:104`、`:113`、`:380`）；P6 的表 B-3 X1（`15-design-p6.md:878`）建议的也是这一条。
- **改动**：
  - §3.1：登记行写成六个字段，标题键 `Domains.Title`、胶囊键 `PageDetail.NavDomains`；「该键属 P2」改成「由 P4 入表」；写明登记时的两件随动。
  - §4.1 加这个键（第 42 行）。D-P4-13、§4.1 标题、§4.4 的计数自洽、键数核对随之改成 142 + 42 + 7 = 191。
  - §7.2 加三条：S19（胶囊名称 = 串表值、排在最前、缺键判失败不跳过）、S20（点胶囊后分区标题滚回视口，扩展级）、S21（引擎失效后点刷新：内容不动、消息条出短句，扩展级）；另加 I-4 的说明。§7.3 加 RV4（登记行只填标题键 → 恰好 S19 失败），D-P4-15 的「三条反向验证」改成四条。
  - §8：A02 改成先滚到页面下部再点胶囊；新增 A42（四枚胶囊的文字）、A43（引擎失效后点刷新）。
  - §9.1 第一张表加第 5 项，「对 P2 契约的四处假设」换成六项核对结果。§11 的 R-P4-1、R-P4-2 改写，新增 R-P4-19、R-P4-20。§12、§13 同步。
- **顺带更正的两类事实**（不在评审三条里，是核对时发现的）：
  1. v1.0 的 §1.2 与 §1.4 #6 写「引擎不可用 503 只在服务冷启动时才可达」。P2 设计 §5.2 记了另一条路（`11-design-p2.md:847`：热进程里删掉引擎副本后再 `PUT /api/settings` 会重新解析），本轮在隔离实例上照它复跑属实（§12.2 的 G5）。两处已改，R-P4-2 的范围随之缩小，S21 因此可以确定性构造。
  2. v1.0 成稿时 P2 的分期设计还不存在，本文对 P2 成员名的叫法是按总览的描述自己起的（`IdPrefix`、`RestoreState()`、「上提后的消息条」）。P2 设计 v1.1 已给出定稿签名，逐项核对后：`RestoreState()` 在契约里不存在（还原经 `Init` 的 `restoredState`）；属性名是 `Prefix`；失败态有主、副两个文本槽；消息经 `IDetailSectionHost.ShowMsg`。§0、§3.3、§3.4、§5.4、§6.2、§6.12 已按 P2 的写法改，核对表见 §9.1。
- **对其它文档的影响**：P2 的 R-19（`11-design-p2.md:1063`）、P3 的 R-17（`12-design-p3.md:723`）、P6 的表 B-3 X1（`15-design-p6.md:878`）与总览 R-15（`10-design-overview.md:498`）指给 P4 的三件事——登记行补胶囊键、串表补键、冒烟补胶囊断言——本文都已做。P6 段逐枚断言胶囊 en 值时，「领域」那一枚的期望值从串表按 `PageDetail.NavDomains` 取。
- **没有验证的**：S20 依赖「滚出视口的元素能被驱动 Invoke」，S21 依赖「`InfoBar` 的消息文本以文本元素暴露」，两项都没有在原生实例上验证（R-P4-19）。191 这个数没有用 `check-res-keys.mjs` 验证：串表本身没改，本轮跑它只得到现状基线（`串表键集一致: 142 键成对（zh-CN = en-US，无空值）`，退出码 0）；入表在实施期做，届时再跑应报 191。

### 修订 2　确认对话框点遮罩（评审：P2/P3 对 P5，两边要求相反）——不涉及本文，未改

- **核对**：`grep -n -E "遮罩|LightDismiss|ConfirmDialog|ContentDialog|ShowAsync|Closing|Esc"` 于本文正文，只命中一行——§6.12 的「`ContentDialog` 自绘页脚 / `Hide` 放行标志：不适用（P4 无对话框）」。领域视图没有对话框，全文没有任何关于遮罩、Esc 或对话框关闭途径的指令，也不依赖 `ConfirmDialog` 契约（`10-design-overview.md:251`）；无从修改，两种口径定成哪一边都不影响 P4。
- 评审给的材料里本轮复核了两条，都属实：`engine/gui/src/components/ConfirmDialog.vue:31` 是 `<div class="modal-mask confirm-mask" @click.self="dismiss()">`；`gh issue view 2122 --repo microsoft/microsoft-ui-xaml --json number,title,state,createdAt,closedAt` 返回 `state: "OPEN"`、`closedAt: null`，标题 `Proposal: Add light dismiss option to ContentDialogs`。原生工程里有没有遮罩点击处理，本轮没有复核，不作为本文的依据。
- **现状**（收尾复读）：总览 v1.1 已在 D-WN-16 与 D-WN-17.8 定成「全应用的对话框都不做点遮罩关闭」（`10-design-overview.md:251`、`:289`），风险表 R-14 记了这件事（`:497`）；P2 设计 v1.1 已同向（`11-design-p2.md:740`）。句面要同步的在各自负责人，本文不替任何一边背书。

### 修订 3　发布流水线落点与 client-latest 资产构成（评审：P6 对总览）——不涉及本文，未改

- **核对**：`grep -n -E "client-latest|desktop-client|D-WN-22|workflows|yml|发布流水线|NSIS|Tauri|发布落点"` 于本文正文，零命中。本文正文出现「发布」二字的只有五行：页头「本轮改动」里的「未发布」（本轮没有发布任何东西），以及 §7.1 的前提表、R-P4-3、§12.2 的 G5、§13 里的「发布闭包」——冒烟随发的 `engine-root` 所在的目录。都与发布流水线、`client-latest`、`desktop-client.yml` 无关。本文没有任何关于发布落点的指令，无从修改。
- 评审所引各行本轮复读属实：`.github/workflows/desktop-client.yml:10`（`paths` 只有 `engine/gui/**` 与该 yml）与 `:62-75`（`client-latest` 的发布步骤）；`00-decisions.md:231-232`；`00-roadmap.md:80-83`；`10-design-overview.md:326`、`:464`、`:467`、`:490`。
- **现状**（收尾复读）：评审指出时，P6 设计的 D-P6-9、D-P6-11 写的是「job 加进 `desktop-client.yml`」「zip 进 `client-latest`」；本轮收尾复读时，它已按总览口径改成「新增独立的 `build-winui.yml`」「只出 CI 构建产物、不碰任何 Release」（`15-design-p6.md:28`、`:30`；P6 设计 §7.1，`:598-600`）。这是 P6 与总览之间的事，怎么统一不在本文职权内；P6 所引的 ask 原文本轮同样看不到。

### 附：顺带看到、不在评审三条里的

- P6 的表 B-1 B9（`15-design-p6.md:855`）要求 P6 落地时把 `Domains.ChildTypeParens` 换成 `Common.Paren` 并删掉这个键。`Common.Paren` 是 P6 才入的键，P4 落地时还不存在，所以本文保留这个键不动；届时 P4 入的键少一个（新增键 7 个变 6 个），由 P6 的实施记录登记。
