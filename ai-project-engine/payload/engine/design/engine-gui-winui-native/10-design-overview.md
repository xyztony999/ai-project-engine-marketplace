# engine-gui Windows 原生客户端 — 10 总体设计：P2–P6 共用骨架（D-WN-12~22）

| 属性 | 值 |
|------|-----|
| 版本 | v1.1（评审修订轮：按三条评审意见修订 D-WN-14.2、D-WN-16、D-WN-17.8、D-WN-19、D-WN-20.3、D-WN-22 与 §4，逐条见文末「修订记录」；第 490 行以前的行号不变，新增内容只排在 §4 表尾与文末） |
| 日期 | 2026-12-11 |
| 形态 | 总体设计：第二至第六期（P2 项目详情 / P3 文档中心 / P4 领域视图 / P5 技术栈与向导 / P6 双语补全与发布流水线）**共用的东西先定下来**——导航骨架、跨期复用件、命名约定、各期边界与依赖次序、本轮不做清单。五份分期设计都以本文为准 |
| 输入 | 同目录 `00-roadmap.md`（P1~P6 分期）、`00-decisions.md`（D-WN-1~11）、`01-impl-skeleton.md`、`02-impl-pages.md`（§10–§11 第一期真机整改教训）、`engine/gui-winui/README.md`（布局约定 / 冒烟断言的边界）；本轮实读的原生工程、Vue 过渡客户端、`server.js`、`lib/*` 与 `engine/cli/lib/core.js` 的 `listProfiles`（清单见 §5） |
| 决策编号 | D-WN-12 ~ D-WN-22，接续 D-WN-1~11 连续编号；这 11 个编号以本文件为唯一事实源 |
| 本轮改动 | 只写文档。未改任何代码、未起任何实例、未做发布；构建与冒烟未跑（§5 如实记录）。评审修订轮同样只改本文，未动五份分期设计与任何代码 |
| 后端 | 零变更，P2–P6 也不需要（见「后端变更」节） |

## 0. 怎么用这份文档

- **分期设计者**：开工先读 §2 全部决策与 §4 风险与未决项。本文只定跨期共用的东西；单期内部的页面细节（具体控件选型、尺寸、文案映射全表）归各期设计。与本文冲突时不得自行改写本文，写进该期设计的「与总体设计的差异」节并上报。
- **实施者**：按该期设计 + D-WN-19（门禁与夹具）/ D-WN-20（命名）/ D-WN-21（交接契约）执行；开工前按 D-WN-21.4 的必读清单读完前面各期的实施记录。
- 本文出现的类名、方法名、文件名（`ProjectDetailPage`、`IProjectSection`、`FileViewPane` 等）是**跨期契约名**：后面各期照此引用；确需改名，由改名的那一期同步回写本文 §2 D-WN-16 表。

### 0.1 导航骨架速查

```
一级页签（NavigationView Top；高亮随「归属页签」同步）
├─ 项目（默认页）                                        [P1]
│   ├─ 项目列表页（页签本页）                            [P1]
│   ├─ 添加项目页（二级页）                              [P1；P5 恢复双模式]
│   └─ 项目详情页（二级页，参数=项目 id）                 [P2]
│       ├─ 页头：返回链接 + 锚点导航 + 标题/chips/工具钮     [P2]
│       ├─ 分区·流水线条                                    [P2]
│       ├─ 分区·领域视图（全景 → 域详情，分区内两级）        [P4]
│       ├─ 分区·状态与操作                                  [P2]
│       ├─ 分区·激活                                        [P2]
│       ├─ 分区·历史                                        [P2]
│       └─ 分区·文档（树 → 阅读/编辑）                      [P3]
├─ 技术栈                                                [P5，插在「项目」之后]
│   ├─ 技术栈列表页（页签本页）
│   └─ 技术栈详情页（二级页，参数=栈名）
├─ 设置                                                  [P1]
└─ 关于                                                  [P1]
对话框（不在导航层级内）：首启向导 [P1]、确认对话框 [P2]、新建技术栈向导 [P5]
```

| 问题 | 结论 | 决策 |
|------|------|------|
| 一级页签有哪些 | 项目 · 技术栈 · 设置 · 关于（技术栈 P5 才登记） | D-WN-12 |
| 二级页有哪些 | 添加项目、项目详情、技术栈详情（非页签，`Frame` 进入，带归属页签） | D-WN-12 |
| 文档中心、领域视图是什么层级 | 项目详情页内的**页内分区**：不是页签、不是独立页、不进导航栈 | D-WN-12、D-WN-14 |
| 技术栈放哪 | 一级页签第二位；栈详情是该页签下的二级页 | D-WN-12 |
| 怎么进怎么回 | 见 D-WN-13.8 进出路径表；返回一律页内链接，不用后退栈 | D-WN-13 |
| NavigationRegistry 怎么登记 | `NavItem` 增 `OwnerTag`；最终七条登记见 D-WN-13.1 | D-WN-13 |
| Markdown 渲染面谁先做 | P3 做 `MarkdownView` 与 `FileViewPane`，P5 直接用 | D-WN-16 |
| 命名 | 文件名 / AutomationId 前缀 / 串表键前缀三张表 | D-WN-20 |
| 本轮不做 | Tauri 壳与 Vue 界面退役清理、发布主产物切换、macOS/Linux 客户端 | D-WN-22 |

## 1. 实读基线（全部本轮实读；行号以当前工作区文件为准）

### 1.1 原生工程现状（`engine/gui-winui/`）

| 面 | 现状 | 证据 |
|----|------|------|
| 导航 | `NavigationView PaneDisplayMode="Top"`，返回钮折叠；页签由 `NavigationRegistry.Tabs` 生成；只处理 `SelectionChanged`。工程内 `ItemInvoked`、`GoBack`、`NavigationCacheMode`、`IsNavigationStackEnabled` 均零命中（本轮 grep） | `MainWindow.xaml:15-25`、`MainWindow.xaml.cs:125-142` |
| 非页签页 | 只有「添加项目」。`ProjectTag` 常量已留但未登记进 `Items`；`NavigateToProject` 在未登记时记日志返回 | `Views/NavigationRegistry.cs:14-29`、`MainWindow.xaml.cs:160-170` |
| 列表卡点击 | **已接线**：整卡是 Button，点击 → `NavigateToProject(card.Id)` | `Views/ProjectListPage.xaml:162-167`、`Views/ProjectListPage.xaml.cs:54-59` |
| 页面基类 | `S()` / `S(key, args)` / `Api` / `Shell` / `ApplyStrings()` 虚方法 / `WireInfoBar` / `OpenInfoBar` / `CloseInfoBar`；`OnNavigatedTo` 只调 `ApplyStrings`，不读 `Parameter` | `Views/PageBase.cs:18-66` |
| 无参重建 | 语言切换后、首启向导完成后都是 `RootFrame.Navigate(page.GetType())`，不带参数 | `MainWindow.xaml.cs:307`、`MainWindow.xaml.cs:445` |
| 语言切换入口 | 只有设置页与启动期调用 `SetLanguage` | `Views/SettingsPage.xaml.cs:224`、`ViewModels/ShellViewModel.cs:76`、`:84` |
| 消息反馈 | 每页一份私有 `ShowMsg`（成功 4 秒自动收、错误手动关），列表页与设置页两份重复实现；跨页接力走 `Services.PendingNotice` | `Views/ProjectListPage.xaml.cs:103-117`、`Views/SettingsPage.xaml.cs:276-293`、`Infrastructure/Services.cs:14-24` |
| 既有样式 | 卡片 / 芯片 / 标题 / 提示 / 等宽说明 / 分层按钮 / 选项卡 / 项目卡 / 悬浮加号 | `App.xaml:18-305` |
| 自写布局 | `AdaptiveGridLayout`（最小列宽可调、末行靠左）、`WrapLayout`；二者都是 `NonVirtualizingLayout` | `Views/AdaptiveGridLayout.cs:12-17`、`Views/WrapLayout.cs:12` |
| 系统直调封装 | 只有文件夹选择器；外链是关于页的私有方法；无剪贴板封装 | `Infrastructure/NativePickers.cs:8-19`、`Views/AboutPage.xaml.cs:80-84` |
| 后端客户端 | 单文件 `sealed class EngineApi`；强类型 DTO；载荷形状不符转契约异常并记日志；超时 30 秒 | `Infrastructure/EngineApi.cs:65-192` |
| 串表 | JSON 双语，8 个前缀 142 键 | `Strings/zh-CN/Resources.json`；本轮实跑见 §5 |
| AutomationId | 55 处，前缀 `Nav` / `AddFab` / `List` / `Add` / `Settings` / `About` / `Onboard` | 本轮 grep 清单，见 §5 |
| 冒烟 | `smoke.ps1`（端口 47799，HTTP 契约）+ `smoke-ui.ps1`（端口 47797，FlaUI 元素断言）；非空列表夹具=把发布闭包自带的 `engine-root` 注册为临时项目 | `tools/smoke-ui/Program.cs:233-301` |

### 1.2 Vue 过渡期客户端信息架构（`engine/gui/src/`，文案与 IA 的事实源）

| 面 | 事实 | 证据 |
|----|------|------|
| 路由 | `#/` 列表 · `#/add` · `#/project/:id` · `#/settings` · `#/stacks` · `#/stacks/:name` · `#/about`，无嵌套路由 | `router.js:2`、`router.js:6-24` |
| 页签 | 项目 · 技术栈 · 设置 · 关于；「项目」页签在列表 / 详情 / 添加三个视图下都亮，「技术栈」在列表 / 栈详情下都亮 | `App.vue:128-134` |
| 详情页 | **单页纵向堆叠**：返回链接 + 锚点导航 → 项目头 → 流水线条 → 领域视图 → 状态与操作 → 激活 → 历史 → 文档。滚动容器只有 `main` 一个，页头不吸顶 | `views/DetailView.vue:103-158`、`styles.css:146` |
| 锚点导航 | 四枚胶囊：领域 / 状态与操作 / 激活 / 文档，点击滚到对应分区；历史不在其中 | `views/DetailView.vue:38-41`、`views/DetailView.vue:108-111` |
| 详情数据 | 来自全局 `store.projects`（总览行）按 id 取；项目不存在时提示并回列表 | `store.js:91-106`、`views/DetailView.vue:22-31` |
| 写后刷新 | 任一分区写操作后上抛事件 → 重拉总览 → 页头与各分区同步 | `views/DetailView.vue:34-36`、`components/OpsSection.vue:25`、`components/ActivateSection.vue:57` |
| 领域视图两级 | 全景（L1）→ 域详情（L2）是组件内状态切换，不是路由；数据只取 `funcview` | `components/DomainsSection.vue:2`、`:41`、`:159-171` |
| 文档分区 | 工具条 + 引用面板 + 搜索结果 + 两栏（树 300px 与正文，各自限高 560 内滚） | `components/DocsSection.vue:197-262`、`styles.css:307-315` |
| 技术栈 | 独立页签 + 独立详情页；新建栈是弹窗，建成后直达详情 | `views/StacksView.vue:24-31`、`views/StackDetailView.vue:121-196` |
| 添加页 | 双模式（接入已有 / 从想法新建），**默认选中「从想法新建」**；孵化成功跳新项目详情 | `views/AddView.vue:12`、`:41-43`、`:57-103` |
| 确认对话框 | 全局唯一宿主，二选与多选两种形态 | `store.js:18-48`、`components/ConfirmDialog.vue:12-45` |
| 窗口标题 | 随路由变化（项目名 / 设置 / 技术栈 / 添加 / 关于），均含应用名 | `App.vue:29-40` |

### 1.3 服务端契约（P2–P5 消费面；字段按 `server.js` 与 `lib/*` 实读）

统一口径：项目类端点经 `projectAction` 包裹，成功返回 `{ok:true,result}`，失败返回 `{ok:false,error}` 且带状态码（`engine/gui/server.js:184-202`）。项目 id 路由正则是 `[0-9a-f]+`，栈名是 `[a-z0-9-]+`。

| 期 | 端点（`server.js` 行） | 载荷要点 | Vue 消费点 |
|----|------------------------|----------|------------|
| P2 | `GET /api/overview`（:333-355） | 行 = `id` `root` `note` `engineVersion` `engineVersionSource` `active` `stacks` `doctor{verdict,summary{pass,warn,fail}}`；不可读项目只有 `id` `root` `note` `error` | `store.js:92`、`views/DetailView.vue:115-134` |
| P2 | `PATCH /api/projects/{id}`（:281-302） | 请求体 `{note}` 或 `{root}`；返回 `{ok,project}`；路径被占用 400 | `views/DetailView.vue:71`、`:92` |
| P2 | `GET /api/projects/{id}/profiles`（:303） | `{activation:{active,stacks}, profiles:[{name,type,title,depends,active,inStack,parseOk,parseError,origin,selectableAsStack}]}`（`engine/cli/lib/core.js:553-585`） | `components/ActivateSection.vue:35` |
| P2 | `POST .../{id}/doctor` `check` `off` `sync`（:304-318） | 报告多形态；`off`、`sync` 记史 | `components/OpsSection.vue:20` |
| P2 | `POST .../{id}/activate`（:312-316） | 请求体 `{business,stacks}`；结果含 `status`（`activated` 或 `refused`）、`combo`、`chain`、`mounts`、`warns`、`reason` | `components/ActivateSection.vue:49-52`、`views/DetailView.vue:51` |
| P2 | `POST .../{id}/fix`（:584-591） | 请求体 `{code:'E-07',payload:{key,value}}`；结果 `{fixed:{code,note},report}`；只此一个白名单项（`lib/fixes.js:35-59`） | `components/ReportPanel.vue:85-101` |
| P2 | `GET .../{id}/history?limit=`（:594） | 结果是**数组**，倒序，元素 `{ts,action,combo,result,summary,detail}`；条数上限 200（`lib/history.js:33-40`） | `components/HistorySection.vue:16` |
| P2 | `GET .../{id}/pipeline`（:558-578） | `{current,nextCommand,stages:[{id,title,status,command}],reason}`（`lib/pipeline.js:101-107`） | `components/PipelineBar.vue:14` |
| P3 | `GET .../{id}/docs`（:321） | `{active,sections:[{title,files:string[]}]}`（`lib/docs.js:67-89`） | `components/DocsSection.vue:25` |
| P3 | `GET .../{id}/doc?path=&raw=1`（:322） | 只收 `.md`；`raw=1` 返回 `{path,title,raw,editable}`，否则返回 `html`；超过 512KB 报错（`lib/docs.js:106-121`） | `components/DocsSection.vue:50`、`:71` |
| P3 | `PUT .../{id}/doc`（:581） | 请求体 `{path,content}` → `{path,bytes}`；三闸 `E-DOC-1/2/3`（`lib/docs.js:93-104`、`:124-144`）；记史 `doc-edit` | `components/DocsSection.vue:83` |
| P3 | `GET .../{id}/search?q=`（:329） | 至少 2 字符；`{query,hits:[{path,line,snippet}],truncated}`，最多 100 条（`lib/docs.js:180-205`） | `components/DocsSection.vue:102` |
| P3 | `GET .../{id}/refs?path=`（:331） | `{path,refs[],refedBy[]}`；10 秒缓存（`lib/doccenter.js:326-336`） | `components/DocsSection.vue:151` |
| P4 | `GET .../{id}/funcview`（:328） | `{domains,domainDetails}`；未激活返回空契约；文件缺失或版本落后时**合成并写回项目仓**（`lib/doccenter.js:572-593`、`:629-634`） | `components/DomainsSection.vue:41` |
| P5 | `GET /api/stacks`（:416-425） | `{engine:{version,root,projectId}, stacks:[{name,title,layers,requiresEnv,assets:{rules,skills,agents},usedBy:[{id,note,root}],parseOk,parseError}]}`（`server.js:207-251`） | `views/StacksView.vue:15`、`views/StackDetailView.vue:26` |
| P5 | `GET /api/stacks/{name}`（:427-460） | `{stack:{name,manifest,files[],usedBy,engineProjectId}}`；不存在 404 | `views/StackDetailView.vue:31` |
| P5 | `POST /api/stacks`（:463-479） | 请求体 `{name,title,layers,requiresEnv}`（`lib/stack-scaffold.js:19-37`）→ `{stack:{name,dir,files,check},check}`；`E-STK` 系 400 | `components/StackWizardModal.vue:32-37` |
| P5 | `GET /api/engine/catalog`（:484-498） | `{engine:{version,root}, stacks:[{name,title,origin}], templates:[]}` | `components/WizardSteps.vue:37` |
| P5 | `POST /api/projects/wizard`（:501-555） | 请求体 `{name,title,parentDir,idea,note,stacks}` → `{project,report,pipeline,git,scaffold}`；`parentDir` 须是已存在目录 | `components/WizardSteps.vue:108-115` |
| P5 | `POST /api/projects`（:265-276） | 注册引擎目录（栈文件查看的前置） | `views/StackDetailView.vue:86` |

原生不消费（Vue 也未消费，本轮 grep 核实）：`POST .../{id}/use`（:306）、`GET .../{id}/index-board`（:323）、`GET .../{id}/domains`（:324）、`/dc/api/*` 六端点（:599-649）。

其它与客户端直接相关的服务端事实：请求体上限 1MB（`server.js:130`）；`funcview`、`docs` 族的显示串（分节名、阶段名、历史摘要、错误短句）由服务端按 `settings.lang` 给出。

### 1.4 文档与代码不一致清单（一律以代码为准；本文只登记，不改原文档）

| # | 文档句面 | 代码实况 | 处置 |
|---|----------|----------|------|
| 1 | roadmap §5：P4 对齐 `lib/domains.js` 快照契约 `GET .../domains`（`00-roadmap.md:62`） | Vue 领域视图只取 `funcview`（`DomainsSection.vue:2`、`:41`）；`/domains` 全客户端零消费 | P4 消费 `funcview`（D-WN-18.5） |
| 2 | roadmap §4：P3 含「INDEX 板 `GET .../index-board`」（`00-roadmap.md:51`） | Vue 无任何 `index-board` 调用；`DocsSection.vue:3` 注释说已并入领域视图，而现行 `DomainsSection` 也只取 `funcview` | 不进 P3 范围（D-WN-18.5） |
| 3 | roadmap §9 后续期契约清单（`00-roadmap.md:109`） | 漏列激活区数据源 `GET .../profiles`（`server.js:303`） | P2 补入（D-WN-18.5） |
| 4 | 02-impl-pages §2.2：列表卡「不注册任何点击手势」（`02-impl-pages.md:54`） | 整卡已是 Button 并接线进详情（`ProjectListPage.xaml:162-167`） | P2 无需再接，登记为「已接通」 |
| 5 | 02-impl-pages §7.6：等宽字体「未随迁」（`02-impl-pages.md:115`）；D-WN-7.1「不设自定义 FontFamily」（`00-decisions.md:170`） | 已有 `MonoCaptionStyle`，字体栈 `Cascadia Mono, Consolas`（`App.xaml:73-76`） | 后续各期复用该样式，不另起第二套（D-WN-17.4） |
| 6 | README 工程结构把主窗口写在 `Views/` 下（`engine/gui-winui/README.md:27`） | 实际在工程根：`engine/gui-winui/MainWindow.xaml(.cs)` | 文档勘误，归 README 维护者 |
| 7 | roadmap §7：P6 含发布切换与 Tauri/Vue 退役（`00-roadmap.md:80-83`） | 本轮范围明确不含这两段 | 见 D-WN-22 |

## 2. 决策（D-WN-12 ~ D-WN-22）

### D-WN-12 导航层级与页面集：四个一级页签、三个二级页、详情页内分区不进导航栈

- **决策**：
  1. **一级页签四个，顺序固定**：项目 · 技术栈 · 设置 · 关于。「技术栈」由 P5 登记，插在「项目」之后。
  2. **二级页三个**（非页签，`Frame` 进入，各带一个归属页签）：添加项目（P1 已有）、项目详情（P2）、技术栈详情（P5）。
  3. **页内分区**（第三级，不是页签、不是独立页、不进导航栈）：项目详情页内的流水线条、领域视图、状态与操作、激活、历史、文档。领域视图的全景 → 域详情、文档树的当前文档、报告面板的开合，都是分区内部状态。
  4. 文档中心（P3）与领域视图（P4）**不单列页签、不单列页面**，落在项目详情页内。对话框（首启向导、确认、新建技术栈向导）不属于导航层级。
  5. 各期的分区登记次序见 D-WN-14.2；未交付的分区不渲染任何占位（承 D-WN-6.2 纪律，`00-decisions.md:157`）。
- **理由**：Vue 的 IA 是用户已认可的事实源（roadmap §0.3），它的路由表就是「四个页签 + 三个二级页 + 详情页内分区」；原生照搬后「与 Vue 逐区对齐」的验收口径（roadmap §3）可以逐项核对。一级页签四个也落在官方建议之内（MS Learn NavigationView 顶部导航适用条件原文「You have 5 or fewer top-level navigation categories that are equally important」，本轮核对）。
- **证据**：`App.vue:128-134`（页签与高亮规则）、`router.js:2`（路由全集）、`DetailView.vue:152-157`（分区堆叠次序）、`DomainsSection.vue:159-171`（全景 → 域详情是组件内状态）、`00-decisions.md:85`（D-WN-1.5：第五期加技术栈页签零结构改动；第二期详情页走非页签）。
- **备选**：把文档中心、领域视图升为一级页签（脱离项目上下文，每换一个项目要重新选项目，弃）；把领域视图拆成独立二级页（Vue 是页内两级钻取，拆页会多一层进出，弃）。
- **影响面**：P2 起新增二级页与分区；P5 新增一个页签与一个二级页；P1 页面集不变。

### D-WN-13 导航登记、参数化导航与状态回放

- **决策**：
  1. **登记表扩展**：`NavItem` 增一个字段 `OwnerTag`（页签页填自己的 tag，非页签页填归属页签的 tag）。最终七条登记与登记期如下，「项目」必须保持第一条（`NavigationRegistry.Default => Items[0]`，`NavigationRegistry.cs:36`）。非页签页的 `TitleKey` 不显示（`BuildNavItems` 只遍历 `Tabs`，`MainWindow.xaml.cs:125-133`），填归属页签的标题键即可。

     | Tag | TitleKey | PageType | IsTab | OwnerTag | 登记期 |
     |-----|----------|----------|-------|----------|--------|
     | `projects` | `Shell.NavProjects` | `ProjectListPage` | 是 | `projects` | P1（现状） |
     | `stacks` | `Shell.NavStacks` | `StacksPage` | 是 | `stacks` | P5 |
     | `settings` | `Shell.NavSettings` | `SettingsPage` | 是 | `settings` | P1（现状） |
     | `about` | `Shell.NavAbout` | `AboutPage` | 是 | `about` | P1（现状） |
     | `add` | `PageAdd.Title` | `AddProjectPage` | 否 | `projects` | P1（P2 补 `OwnerTag`） |
     | `project` | `Shell.NavProjects` | `ProjectDetailPage` | 否 | `projects` | P2 |
     | `stack-detail` | `Shell.NavStacks` | `StackDetailPage` | 否 | `stacks` | P5 |

  2. **带参导航**：二级页一律 `RootFrame.Navigate(pageType, state)`，`state` 是不可变 record（P2 定 `ProjectNavState`，至少含项目 id；P5 定 `StackNavState`，含栈名）。入口收敛为外壳方法：`NavigateToTag(tag)`（现状，`MainWindow.xaml.cs:145`）、`NavigateToProject(state)`（改现签名，`MainWindow.xaml.cs:161`）、`NavigateToStack(state)`（P5）。页面在 `OnNavigatedTo` 里读 `e.Parameter`；`PageBase` 增一个虚方法 `CaptureState()`，返回可用于重建本页的状态。
  3. **无参重建改为回放**：`MainWindow.xaml.cs:307`（语言切换）与 `:445`（向导完成后）现在都不带参数。P1 页面无参所以无碍；P2 起带参页面若被无参重建，会丢项目 id。P2 把这两处改成回放当前页的 `CaptureState()`。今天语言切换入口只在设置页（`SettingsPage.xaml.cs:224`），所以该缺口此刻不可达，但必须在第一个带参页面出现时封住。
  4. **页签点击改走 `ItemInvoked`，高亮在 `RootFrame.Navigated` 里同步**：
     - 页签导航从 `SelectionChanged` 改为 `ItemInvoked`，两者不同时处理。官方文档原文：「`ItemInvoked` is raised any time the user taps a navigation item, even if it's already selected」「If the selection change is programmatic, ItemInvoked is not raised」（MS Learn NavigationView，本轮核对）。
     - 在 `RootFrame.Navigated` 里把 `Nav.SelectedItem` 设为当前页的归属页签项。因为程序化改选中不触发 `ItemInvoked`，这里不需要抑制标志。
     - 这一条不改会出两个问题：详情页把「项目」页签点亮后，再点「项目」不会触发 `SelectionChanged`，回不了列表；若沿用 `SelectionChanged` 并在 `Navigated` 里设选中项，处理器会把二级页顶回页签页（现有早退条件只认「页签页类型 == 当前内容类型」，`MainWindow.xaml.cs:140`）。
  5. **返回一律显式导航**：页面内「← xxx」链接 → `NavigateToTag`。不启用 `Frame` 后退栈与返回钮（`MainWindow.xaml:18` 维持折叠），不接鼠标后退键与 Alt+Left。
  6. **窗口标题按页覆盖**（P2 起）：对齐 Vue（`App.vue:29-40`）。页面标题必须包含 `Shell.WindowTitle` 的文本——单实例二启聚焦先按标题精确查找、未命中回退到「含标题」枚举（`Infrastructure/SingleInstance.cs:48-85`），带上后缀后走回退分支仍能命中。项目页标题格式沿 `App.vue:33`（`{备注或路径} — {应用名}`），设置 / 添加 / 关于用 `gui.app.titleSettings` `titleAdd` `titleAbout`（`lang/zh-CN.mjs:375`、`:378`、`:396`）；技术栈两键 P5 加。
  7. 悬浮加号可见性规则不变：只在项目列表页显示（`MainWindow.xaml.cs:178-180`）。
  8. **进出路径表**（P2–P5 全部交付后的最终形态；标 `[Pn]` 的入口在该期出现）：

     | 页面 | 归属页签（高亮） | 进入点 | 返回点 | 悬浮加号 |
     |------|------------------|--------|--------|----------|
     | 项目列表 | 项目 | 默认页（`MainWindow.xaml.cs:386`）；各页的「← 项目列表」；点「项目」页签 | — | 显示 |
     | 添加项目 | 项目 | 悬浮加号（`MainWindow.xaml.cs:185`）；空态按钮（`ProjectListPage.xaml.cs:47-48`） | 「← 项目列表」（`AddProjectPage.xaml.cs:35-36`）；添加成功（`:79`） | 隐藏 |
     | 项目详情 `[P2]` | 项目 | 列表卡（`ProjectListPage.xaml.cs:54-59`）；`[P5]` 孵化成功（`AddView.vue:41-43`）；`[P5]` 栈详情与技术栈列表里的使用方链接（`StackDetailView.vue:145`、`StacksView.vue:53`） | 「← 项目列表」（`gui.detail.back`，`lang/zh-CN.mjs:370`）；项目不存在时提示并返回（`DetailView.vue:25-29`） | 隐藏 |
     | 技术栈列表 `[P5]` | 技术栈 | 点「技术栈」页签 | 点其它页签 | 隐藏 |
     | 技术栈详情 `[P5]` | 技术栈 | 栈卡（`StacksView.vue:24-26`）；新建栈成功（`StacksView.vue:28-31`） | 「← 技术栈列表」（`gui.stackDetail.back`，`lang/zh-CN.mjs:76`）；栈不存在时提示并给「回技术栈列表」（`StackDetailView.vue:127`、`lang/zh-CN.mjs:77-78`） | 隐藏 |
     | 设置、关于 | 各自 | 点页签 | 点其它页签 | 隐藏 |

     返回后不保留滚动位置与分区内状态（页面无缓存，D-WN-15.1）。
- **本决策在 P2 要动的既有代码**：`NavigationRegistry.cs`（`NavItem` 签名、`project` 登记、`add` 补归属）、`MainWindow.xaml`（事件改名）与 `MainWindow.xaml.cs`（导航与重建）、`PageBase.cs`（`CaptureState` 虚方法）。均为外壳层等价改造，由 `smoke-ui` 既有 32 项断言护航（该数字是 `02-impl-pages.md:209` 的记录值，本轮未复跑）。
- **理由**：登记表是导航单一事实源（`NavigationRegistry.cs:1-3` 头注），扩一个字段比另起一套映射少一处事实源；状态回放是页面重建粒度（D-WN-5）带参页面后的必然要求；`ItemInvoked` 是官方为「已选中项再次点击」给的事件。
- **证据**：`NavigationRegistry.cs:6`（现四字段 record）、`:19`（`ProjectTag` 已留）、`:22-29`（现四条登记）；`MainWindow.xaml:22`（只挂 `SelectionChanged`）；`MainWindow.xaml.cs:135-170`、`:302-309`、`:445`；`App.vue:31-38`（各路由标题）。
- **备选**：保留 `SelectionChanged` 并加抑制标志（要维护一个布尔标志，且解决不了「再点已选中页签无事件」，弃）；启用 `Frame` 后退栈 + 鼠标后退键（Vue 的 hash 路由有浏览器式后退，但返回目标不确定，页面又无缓存，不如显式链接，弃）。
- **影响面**：外壳与页面基类；`smoke-ui` 需补「二级页上页签高亮正确、再点归属页签回页签页」断言（D-WN-19.5）。

### D-WN-14 项目详情页组成：页头 + 分区堆叠 + 锚点导航；分区是带统一契约的独立控件

- **决策**：
  1. **单页纵向堆叠，与 Vue 同构**。自上而下：① 页头导航行（返回链接「← 项目列表」+ 锚点胶囊）② 项目头（标题 = 备注或路径；副行 = 路径 + 版本尾注；chips；工具钮 备注 / 修改路径 / 重新激活；内联的备注编辑与改绑面板）③ 流水线条 ④ 领域视图 ⑤ 状态与操作 ⑥ 激活 ⑦ 历史 ⑧ 文档。页头随页滚动、不吸顶（Vue 的滚动容器只有 `main`，`styles.css:146`）。消息条放在页面滚动区之外常驻顶部（沿列表页做法，`ProjectListPage.xaml:33-40`）。
  2. **分区登记表 `DetailSectionRegistry`**：每条含分区 id、**标题键**（分区自己的标题，可空）、**胶囊键**（锚点胶囊上的文字；缺省 = 标题键）、控件类型、是否进锚点导航、所属期。标题键与胶囊键是两个字段（修订 2：原只有一个「标题键」，而 Vue 里这两处文字并不总是同一个串）。堆叠次序 = 上表 ③–⑧；锚点胶囊由登记表生成，**胶囊文字取胶囊键**，次序对齐 Vue：领域 / 状态与操作 / 激活 / 文档（`DetailView.vue:108-111`），历史不进锚点导航。六行的键与入表期如下（值逐字取 Vue 字典，括号里是 `lang/zh-CN.mjs` 的行号）：`pipeline` 无标题、不进导航（P2）；`domains` 标题键 `Domains.Title`「领域视图」（`gui.dom.title`，`:324`）、胶囊键 `PageDetail.NavDomains`「领域」（`gui.detail.navDomains`，`:371`），**两个键都由 P4 入表**；`ops` 两处同为 `Ops.Title`「状态与操作」（`gui.ops.title`，`:13`，P2）；`activate` 标题键 `Activate.Title`「激活（业务可选、技术栈多选）」（`gui.act.title`，`:156`）、胶囊键 `Report.BadgeActive`「激活」（`gui.rp.badgeActive`，`:262`），P2；`history` 标题键 `History.Title`「历史」（`gui.hist.title`，`:36`），不进导航（P2）；`docs` 两处同为 `Docs.Title`「文档」（`gui.docs.title`，`:222`，P3）。**键由第一个渲染它的那一期入表**；缺键时取串原样返回键名（`Infrastructure/LocalizationService.cs:92`），页头会直接露出键名。P2 交付流水线条、状态与操作、激活、历史四条；P4 把「领域」插在流水线条之后；P3 把「文档」追加在末尾。加分区 = 一条登记 + 一个分区控件 + 两个键入表 + 锚点胶囊断言随动（D-WN-19.5）。
  3. **分区统一契约**（名称约定；签名细节由 P2 设计定稿）：
     - 输入是总览行（`ProjectOverviewRow`），不是页面 VM 的引用。
     - 分区自己取数、自己管加载 / 空 / 失败三态、自己发消息；分区之间零引用、零共享可变状态。
     - 分区做了写操作 → 上抛「项目数据已变」→ 详情页重拉总览 → 把新的总览行下发给页头与全部分区（对齐 Vue 的 `emit('refresh')` → `refreshOverview`，`OpsSection.vue:25`、`ActivateSection.vue:57`）。
     - 分区实现 `CaptureState()` / `RestoreState()`，供 D-WN-13.3 的重建回放使用。
     - 不可读项目（总览行 `error` 非空）的分区行为对齐 Vue：页头显示「不可读」chip 与错误消息，状态与操作 / 激活显示不可读提示，领域与文档不取数（`DetailView.vue:121-123`、`OpsSection.vue:43-45`、`ActivateSection.vue:87`、`DocsSection.vue:23`、`DomainsSection.vue:37`）。
  4. **锚点胶囊 = 滚动定位**：点击把对应分区的标题滚到视口顶部（页面根 `ScrollViewer.ChangeView`），不改可见性。
  5. **项目不存在**（总览里没有这个 id）：提示 `gui.detail.goneToast`「项目已不存在，已返回列表」并回项目页签（`DetailView.vue:25-29`、`lang/zh-CN.mjs:355`）。
  6. 详情页数据自取，见 D-WN-15.2。
- **理由**：用户对第一期的反馈是往 Vue 的样子靠（`02-impl-pages.md:176-180`），而 Vue 详情页就是一条堆叠长页 + 锚点导航；堆叠模型下「逐区对齐 Vue」可以逐个分区核对。分区做成独立控件并统一契约，是为了让 P3、P4 各自只增一个分区控件和一条登记，不碰 P2 的页头与彼此。
- **证据**：`DetailView.vue:103-158`（整页结构）、`:38-41`（`scrollTo`）、`:135-149`（工具钮与内联面板）、`:152-157`（分区次序）；`styles.css:146`、`:216-224`（`.detail-top` / `.mini-nav`）。
- **备选（已评估，不采用）**：**分区切换**——同一排胶囊改成切换可见分区（一次只显示一个），用 `SelectorBar`（WinAppSDK 1.8 元数据实存，含 `SelectorBarItemAutomationPeer`）。好处是分区懒加载、文档面不嵌套滚动、切换类冒烟断言更直接。不采用的原因：它改变用户已认可的 IA（从「一条可滚的长页」变成「一次看一个分区」），属于需要用户拍板的可见变化；而堆叠模型没有这个风险。重议条件见 §4 R-2。分区契约（本条第 3 点）保证了日后若改切换式，只需换宿主、不动分区。
- **影响面**：P2 交付详情页壳、页头、分区登记表与四个分区；P3、P4 各增一个分区控件与一条登记。

### D-WN-15 页面数据、状态与异步纪律：无全局 store，页面自取，写后自刷新

- **决策**：
  1. **不引入常驻 store**。列表页的卡片 VM 只属于列表页实例（`ProjectListPage.xaml.cs:12`），工程未设页面缓存，每次导航都是新实例。详情页、技术栈页各自取数，不从别的页面拿 VM。
  2. **详情页数据源**：页头用 `GET /api/overview` 按 id 过滤。没有单项目端点——`GET /api/projects` 只有 `id` `root` `note` `addedAt`（`lib/registry.js:48`），页头需要的版本、激活态、doctor 判定只在总览行里（`server.js:344-349`）。
  3. **跨页通信**只走两条既有通道：`Services.PendingNotice`（取一次即清，`Services.cs:14-24`）与 `ShellViewModel` 事件。页面之间不传 VM 引用。
  4. **返回即新鲜**：列表页 `Loaded` 就重拉（`ProjectListPage.xaml.cs:20`），详情页改完备注、路径、激活态后回列表自然是最新的，不需要手工通知。
  5. **写操作互斥**：每个写按钮都有进行中态（禁用 + 「…中」文案），对齐 Vue 的 `applying` / `creating` / `saving` 模式（`ActivateSection.vue:45-47`、`WizardSteps.vue:103-106`、`DocsSection.vue:78-79`）。
  6. **过期响应丢弃**：快速切换（换文档、换域）时，迟到的响应不得覆盖当前状态——请求序号或当前键比对后再落值（Vue 同款：`DocsSection.vue:152`、`:155`、`DomainsSection.vue:204`、`:236`）。
  7. **线程**：UI 线程同步上下文已由外壳安装（`MainWindow.xaml.cs:27-39`），`await` 续体回 UI 线程。耗 CPU 的解析（Markdown、图布局）放 `Task.Run`，构建界面元素回 UI 线程。
  8. **静态事件必须成对订阅**：`Shell.*` 与 `LocalizationService.LanguageChanged` 是静态事件，页面不缓存，漏退订会把旧页面钉在内存里。沿设置页做法：构造器或 `Loaded` 订阅、`Unloaded` 退订（`SettingsPage.xaml.cs:21-22`）。
  9. **失败必须留痕**：`catch (Exception)` 一律把异常类型、消息、栈首帧写 `ServerHost.Log`，界面只给人话键（第一期教训：只赋值不记日志导致「列表一片空白、无任何痕迹」，`02-impl-pages.md:137-145`、`ProjectListViewModel.cs:264-271`）。
  10. **错误呈现**：`EngineApiException.Message` 是服务端按当前语言给的短句，原样显示、不翻译、不截断；客户端键只给上下文（P1 既例「刷新失败：{n1}」，`Strings/zh-CN/Resources.json:30`）。列表页升级横幅把门禁短句截到 80 字是卡片场景的特例（`ProjectListViewModel.cs:319`），详情页不照搬。
- **理由**：与 P1 既有结构一致（静态单例只有 `Shell` / `Api` / `Window`，`Services.cs:8-12`），不新增状态层；Vue 的全局 store 是因为单页应用共享内存，原生是页面重建粒度，照搬会引入「谁负责清」的问题。
- **证据**：`Services.cs:6-24`、`MainWindow.xaml.cs:140`（按类型比较说明页面无缓存）、`store.js:91-106`（Vue 的对照做法）。
- **备选**：引入一个应用级 `ProjectStore` 缓存总览（多一处事实源，写操作后要维护失效，P1 规模下收益为零，弃）。
- **影响面**：P2 起所有页面与分区。

### D-WN-16 跨期复用件：归属、契约与使用约束

- **决策**：按下表归属。**冻结规则**：后来者不得改前面各期交付的复用件的公共接口；确需扩展只加可选成员或重载，不改既有签名。谁改谁负责跑全量冒烟，并把改动写进自己那期的实施记录。

**P1 已交付、直接复用（不改）**

| 件 | 位置 | 后续怎么用 |
|----|------|------------|
| 页面基类：取串、`Api`、`Shell`、`ApplyStrings`、InfoBar 三件套 | `Views/PageBase.cs:18-66` | 所有新页面继承；文案一律在 `ApplyStrings` 里赋 |
| 卡片 / 芯片 / 标题 / 提示 / 按钮族样式 | `App.xaml:18-305` | 分区容器、工具钮、选中态直接引用 |
| `AdaptiveGridLayout`、`WrapLayout` | `Views/AdaptiveGridLayout.cs`、`Views/WrapLayout.cs` | 有界集合的网格与换行（见 D-WN-17.7 的边界） |
| 文件夹选择 | `Infrastructure/NativePickers.cs:11-18` | P5 再加文件选择 |
| 向导页脚范式：步骤指示 + 面板切换 + 自绘页脚（左上一步、右下一步、回车 = 下一步） | `Views/OnboardingDialog.xaml:101-120`、`Views/OnboardingDialog.xaml.cs:81-133` | P5 两个向导照此 |
| 冒烟驱动辅助函数 | `tools/smoke-ui/Program.cs:420-580` | 各期新增断言复用，不另写一套查找函数 |

**P2–P5 新增的跨期件**

| 件 | 谁先做 | 对应 Vue 源 | 后来者 | 契约与约束 |
|----|--------|-------------|--------|------------|
| 分区容器 `SectionBox` | P2 | `.detail-section` + `h3`（`DetailView.vue:153-157`） | P3、P4 | 标题 + 右侧可选工具区 + 内容；根元素带 AutomationId `<前缀>Section`，标题带 `<前缀>Title`（锚点断言用） |
| 状态面板 `StatePanel` | P2 | `.empty` / `.err-msg`（如 `DocsSection.vue:242-244`） | P3、P4、P5 | 加载 / 空 / 失败三态；空与失败文案由调用方给；失败态原样显示服务端短句，**不默认加「重试」钮**（Vue 没有）；AutomationId 带宿主前缀 |
| 消息条上提 | P2 | `setMsg`（`store.js:79-89`） | 全部 | 把「成功 4 秒自动收、错误手动关」从两页私有实现上提到 `PageBase`，两页改为调用（等价重构） |
| 确认对话框 `ConfirmDialog` | P2 | `store.js:18-48`、`ConfirmDialog.vue:12-45` | P3 放弃修改、P5 导入三选 | **两种形态一起交付**：二选（Esc = 取消，回车 = 确认）与多选（Esc = 取消，不绑回车）。`ContentDialog` 实现，页脚自绘，拦 `Closing` 时留放行标志。**点对话框外的遮罩不关闭**（两种形态都是；全应用的对话框一个口径，见 D-WN-17.8），登记为与 Vue 的差异 |
| 报告面板 `ReportPanel` | P2 | `ReportPanel.vue:18-101` | P5（向导被拒后的报告） | 三形态（逐项检查 / 清单 / 写操作）+ 原始 JSON 折叠 + E-07 修复表单；形态判定逻辑逐函数平移；同页可能有两份，AutomationId 带宿主前缀（`OpsReport*` / `ActivateReport*`） |
| 剪贴板 `NativeClipboard` | P2 | `PipelineBar.vue:25-34` | P5 复制 profile 路径（`StackDetailView.vue:91-109`） | `Windows.ApplicationModel.DataTransfer.Clipboard`；失败降级为「请手动复制」文案 |
| 本地化时间 | P2 | `timefmt.mjs:17-27` | — | 存 UTC ISO，显示为本地时区 + 界面语言短格式 |
| Markdown 渲染面 `MarkdownView` | P3 | 服务端 `html` + 客户端 mermaid（`DocsSection.vue:50-53`、`:166-194`） | P5 栈文件查看 | 输入是 Markdown 原文（`raw=1` 的 `raw`，`lib/docs.js:119`），**不消费服务端 `html`**；输出富文本块；链接点击上抛给宿主；自身不滚动（滚动由宿主给）。选型见 roadmap §4，P3 设计定稿 |
| 可编辑文本文件面 `FileViewPane` | P3 | `DocsSection.vue:197-262`、`StackDetailView.vue:151-194` | P5 | 左树 + 右内容 + 工具条（查看 / 编辑 / 保存 / 取消 + 未保存放弃确认）。取树、读原文、保存三个动作由宿主注入——项目文档与栈资产用的是同一组 docs 端点（`StackDetailView.vue:55`、`:65`、`:75`）。栈资产清单含 `.md` `.yaml` `.json`（`server.js:443`），但读取端点只收 `.md`（`lib/docs.js:108`），非 md 文件原样显示服务端短句（Vue 现状如此）。宿主必须给它**有限高度** |
| 外链封装 `NativeLauncher` | P3 | `AboutPage.xaml.cs:80-84`（私有） | — | P3 把关于页的私有方法提炼成壳内直调封装，关于页改调它 |
| 纯逻辑平移 | 各期 | 见下表 | — | 以 Vue 源为规范逐函数照搬，实施记录登记函数名与行号 |

  纯逻辑平移清单（原生无现成等价物，必须照 Vue 搬）：

  | 函数 | Vue 源 | 期 |
  |------|--------|----|
  | 报告形态判定与修复键提取 | `ReportPanel.vue:18-82` | P2 |
  | 旧格式历史摘要改写 | `HistorySection.vue:32-36` | P2 |
  | 版本尾注与判定样式 | `format.js:4-29`（P1 已在 `ProjectCardVm` 内落了一份，`ProjectListViewModel.cs:86-109`） | P2（详情页头复用同一逻辑，不抄第二份） |
  | 文档相对链接解析 `resolveDocHref` | `DocsSection.vue:116-129` | P3 |
  | 文档树分组 | `DocsSection.vue:33-42` | P3 |
  | 域间依赖边解析 `domainEdges` | `DomainsSection.vue:100-133` | P4 |
  | 分层归组、鱼骨按列归组、实体卡筛选 | `DomainsSection.vue:87-98`、`:253-269`、`:273-279` | P4 |
  | 栈资产文件分组 | `StackDetailView.vue:37-47` | P5 |
  | 想法文件校验与字段建议 | `ideaImport.mjs`（有 node --test 用例） | P5 |

- **理由**：按「谁第一个需要谁做」分配，避免同一件东西被两期各写一份；接口冻结是因为五期串行、实施者不同，后面的人改前面的接口会让前面的冒烟失去意义。
- **证据**：`ProjectListPage.xaml.cs:103-117` 与 `SettingsPage.xaml.cs:279-293` 是两份重复的 `ShowMsg`；`ConfirmDialog.vue:3-5` 头注写明两种形态；`StackDetailView.vue:55`、`:65`、`:75` 与 `DocsSection.vue:50`、`:71`、`:83` 调同一组端点。
- **备选**：不为 P5 预做抽象，等 P5 自己再写一份文件面（树、工具条、放弃确认、过期丢弃都要再实现一遍，两份会各自走样，弃）。
- **影响面**：新增两个目录 `Views/Controls/`、`Views/Sections/`（见 D-WN-20.1）；`Infrastructure/` 新增 `NativeClipboard.cs`、`NativeLauncher.cs`。

### D-WN-17 观感、布局与控件约束的跨期补充（承 D-WN-7 与 README「布局约定」）

- **决策**：
  1. **README「布局约定」七条是硬约束**（`engine/gui-winui/README.md:69-79`）：页面根 `ScrollViewer` 关横向滚动；窄表单用列定义限宽；卡片网格用 `AdaptiveGridLayout`、换行用 `WrapLayout`；`ContentDialog` 需要自定按钮次序时自绘页脚；拦 `Closing` 的对话框给自己的 `Hide()` 留放行标志；已关闭的 `InfoBar` 用 `PageBase` 三件套；`{ThemeResource}` 键必须在 WinAppSDK 1.8 实存。
  2. **滚动**：页面根用 `ScrollViewer`；需要内部独立滚动的面（文档树、文档正文、文件树、文件正文、搜索结果、原始 JSON）用 `ScrollView` 且 `ContentOrientation="Vertical"`（它的横向滚动条缺省是 `Auto`，MS Learn「Scroll viewer controls」本轮核对）。嵌套滚动只允许出现在文档面这一族。`ScrollView.VerticalScrollChainMode` 在 1.8 元数据实存（本轮 grep），用于把内层滚轮链接到外层；**其枚举取值、缺省值与实际手感本轮未验证**，P3 须用真实滚轮输入复验。
  3. **色彩**：承 D-WN-7.2 零硬编码色。P4 要注意 Vue 的对象三色与类别色是硬编码（`DomainsSection.vue:184-195`、`:460-463`），原生须映射到主题画刷；确需保留的在当期实施记录的「硬编码色豁免登记」逐条列出明暗两套取值（先例：品牌色豁免，`02-impl-pages.md:113`）。
  4. **等宽**：统一用既有 `MonoCaptionStyle`（`App.xaml:73-76`），不新增第二套等宽样式键。代码块与编辑框用同一字体栈。
  5. **图标**：用 `FontIcon`（`SymbolThemeFontFamily`）。Vue 模板里的字形符号（流水线点 `PipelineBar.vue:47`、状态符 `format.js:5`、层序号 `DomainsSection.vue:89`）不照搬成文案字符；串表值自带的符号（如 `PageList.FmtStaleTitle`）原样保留。
  6. **文字选择**：报告正文、原始 JSON、路径、命令、文档正文一律 `IsTextSelectionEnabled="True"`（D-WN-7.4；既例 `AboutPage.xaml:72-73`）。
  7. **虚拟化边界**：`AdaptiveGridLayout` 与 `WrapLayout` 不虚拟化，只能用于数量有界的集合（域卡、栈卡、实体卡、芯片行）。无界或长列表（文档树上限 800 个文件，`lib/docs.js:17`；搜索结果；历史最多 200 条）用虚拟化列表（`ItemsRepeater` + `StackLayout` 或 `ListView`）。P4 验收里的「大仓渲染不卡顿」靠这一条（`00-roadmap.md:68`）。
  8. **对话框四条**：`XamlRoot` 必须显式设置；页脚自绘（内置按钮固定主左次右）；拦 `Closing` 必留放行标志；冒烟按「本进程全部顶层窗口」域找元素并断言消失（`tools/smoke-ui/Program.cs:121-123`、`:398-418`）。**四条之外另定一条口径（修订 1）：全应用的对话框都不做「点遮罩关闭」**——`ContentDialog` 开着时点对话框外的遮罩，对话框不关；关闭途径只有页脚钮、自绘关闭钮与 Esc（拦 `Closing` 的首启向导连 Esc 也关不掉，`Views/OnboardingDialog.xaml.cs:139-146`）。适用于 P2 的 `ConfirmDialog`、P5 的 `StackWizardDialog`，也与 P1 已交付的两个对话框一致（`Views/ProjectListPage.xaml.cs:80-89`、`Views/OnboardingDialog.xaml.cs:139-146`）。依据：WinAppSDK 1.8 的 `ContentDialog` 没有轻消失——上游提议「Add light dismiss option to ContentDialogs」（microsoft-ui-xaml #2122）本轮查仍是 OPEN，官方 API 页（windows-app-sdk-1.8）的属性表与方法表里没有任何一项是点遮罩关闭，原生工程源码里也没有任何遮罩点击处理；Vue 的「点遮罩即关」是它在遮罩上自己接的 `@click.self`（`ConfirmDialog.vue:31`、`StackWizardModal.vue:50`）。这一条登记为与 Vue 的差异，进追平判定表；日后要做成点遮罩即关，得在 `ContentDialog` 的遮罩上自己接点击事件，属于依赖模板内部结构的做法，可行性没有实证，须用户拍板后另开（§4 R-14）。
  9. **控件纪律**：系统控件 + 默认模板，不引第三方界面库（D-WN-1.4、D-WN-7.5）。`Pivot` 不用于页内分区：官方写明「The Pivot control is not recommended for Windows 11 design patterns」（MS Learn，本轮核对）。`SelectorBar` 留作 D-WN-14 备选，本轮不使用。
- **证据**：`engine/gui-winui/README.md:67-79`；`App.xaml:73-76`；`AdaptiveGridLayout.cs:12`、`WrapLayout.cs:12`（基类 `NonVirtualizingLayout`）；本机 1.8 元数据 grep 结果见 §5。
- **影响面**：P2 起全部新页面。

### D-WN-18 后端客户端扩展、载荷建模与契约裁决

- **决策**：
  1. **`EngineApi` 改 `partial`，按域分文件**：`Infrastructure/EngineApi.Project.cs`（P2）、`EngineApi.Docs.cs`（P3）、`EngineApi.Domains.cs`（P4）、`EngineApi.Stacks.cs`（P5）。DTO 与端点同文件；既有方法签名不动。现状是单文件 `sealed class`（`EngineApi.cs:65`），P2 第一件事是补 `partial`。
  2. **强契约用类型化 record，弱契约用 `JsonElement` + 容错读取**。报告类载荷（doctor / check / activate / off / sync / fix 的 `result`）形态多、字段随命令变化，禁止为它们建强类型。原因：`Deserialize<T>` 遇形状不符直接转契约异常（`EngineApi.cs:171-185`），第一期就因为把计数对象建成 `string` 导致「有项目即整页空白」（`02-impl-pages.md:139-141`）。P1 对 activate 结果已是 `JsonElement` + `TryGetProperty` 的做法（`EngineApi.cs:136-140`、`ProjectListViewModel.cs:311-317`）。
  3. **每个新端点方法与新 DTO 都要有真实形态数据的验证**（夹具构造见 D-WN-19.3），验证方式写进实施记录。
  4. **不按状态码给错误分类，一律呈现服务端短句**；只有两个状态码有分流意义：
     - **503** = 引擎不可用（`getCore`，`server.js:104-110`）→ 引擎不可用态（P1 既例，`ProjectListViewModel.cs:257-263`）。
     - **404** = 项目未注册（`server.js:187`、`:293`、`:297`）或栈不存在（`:433`）→「已不存在」态。
     - 其余状态码不可靠：`projectAction` 包裹的路由里 `E-DOC` / `E-FIX` 系才是 400（`server.js:198-199`），而读文档时的「只收 .md」「文件过大」是无错误码的普通错误，落 500（`lib/docs.js:108-114`）；孵化路由的兜底分支不按错误族给 400（`server.js:553`，只有它自己显式返回的几处是 400：`server.js:505-519`、`:533`）。请求体超限或非法 JSON 落 400（`server.js:709`）。
  5. **契约裁决**（对应 §1.4 的 #1–#3）：
     - P4 领域视图消费 `GET .../funcview`，不消费 `/domains`。
     - P3 不消费 `index-board`。
     - P2 的激活区数据源是 `GET .../profiles`。
     - **`GET .../funcview` 带写副作用**：首次访问会在项目仓合成并写入 `profiles/<激活业务>/doc-center.json`（`lib/doccenter.js:572-593`，写盘在 `:591`）。该端点一律按写类操作对待，隔离验证只在临时副本上做。这也是 D-WN-14 选堆叠模型要接受的一点：进入详情页即会触发（与 Vue 现状一致）；P4 实施记录须如实登记。
  6. **后端零变更**。下列已知摩擦点都在客户端侧解决，不构成后端变更理由：请求体 1MB 上限（`server.js:130`）→ P3 处理超限错误；文档渲染 512KB 上限（`lib/docs.js:18`、`:114`）→ 同上；无单项目端点 → D-WN-15.2；`funcview` 写副作用 → 如实呈现。任何端点形状确实不够用，在该期设计文档单列「后端变更」节说明理由，未列不得改。
- **理由**：五期要加约二十个端点方法，单文件会难读；弱契约不强类型化是第一期用真机换来的教训。
- **证据**：§1.3 全表；`EngineApi.cs:65`、`:136-140`、`:165-185`。
- **影响面**：`Infrastructure/EngineApi*.cs`；各期新增 DTO。

### D-WN-19 隔离验证、门禁与冒烟夹具基线（P2–P6 共用）

- **决策**：
  1. **每期门禁命令**（命令逐字与结果记入实施记录；没跑的写「未跑」，不得写「已通过」）：

     | 项 | 命令 |
     |----|------|
     | 构建 | `"C:/Program Files/dotnet/dotnet.exe" build D:/Project/ai-project-engine/engine/gui-winui -c Release` |
     | 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` |
     | 元素级冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` |
     | 过渡客户端零回归 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` 与 `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui run build"` |
     | 双语键集 | `node engine/gui-winui/tools/check-res-keys.mjs` |
     | 后端零变更核对 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml`（P2–P5 须零条目；P6 的改动面见 D-WN-22.3） |

  2. **隔离三参数**（沿用 D-WN-3.4）：自起实例用 47790–47796 端口与唯一的 Mutex 名，发布目录放 `%LOCALAPPDATA%/Temp/` 下；`smoke-ui` 自带 47797、`smoke.ps1` 自带 47799，不占；用户实例的 47730 与 47798 不碰。隔离环境变量照 `smoke.ps1:71-79` 注入（`USERPROFILE` / `HOME` / `TEMP` / `TMP`）。进程只按自己启动时记下的 PID 结束（既有脚本已合规：`tools/smoke-ui/Program.cs:601-619`、`smoke.ps1:145`、`:169-171`）；`02-impl-pages.md:213` 的事故（按进程名误杀）不得重演。
  3. **夹具原则：状态一律经服务端真实端点构造，不手写项目仓文件伪造**。

     | 需要的状态 | 构造方式 | 备注 |
     |------------|----------|------|
     | 一个未激活的已注册项目 | 把发布闭包自带的 `engine-root` 注册进隔离实例（现成做法，`tools/smoke-ui/Program.cs:235-241`） | 随发布包恒在，不依赖源码仓 |
     | 一个孵化出来的项目 | `POST /api/projects/wizard`，`parentDir` 指向隔离工作目录内一个已存在的目录 | git 缺失不阻塞（`lib/scaffold.js:152-158`） |
     | 激活 / 摘除 / 同步后的状态 | 对应的 `POST .../{id}/activate` `off` `sync` | 带栈孵化会直接走激活（`server.js:540-546`）；门禁结果是 PASS、WARN 还是被拒，**必须在隔离实例实跑确认后写进实施记录，不得预设** |
     | 文档修改 | `PUT .../{id}/doc` | 写的是临时项目副本 |
     | 新建技术栈 | `POST /api/stacks` | 写的是**当前生效引擎根**的 `profiles/`（`server.js:468`）；隔离实例的引擎根是发布闭包副本，所以只能在隔离实例里做 |

     期望值运行时从串表读，不硬编码文案（既有做法，`tools/smoke-ui/Program.cs:551-571`）。
  4. **断言纪律**：README「冒烟断言的边界」四条全部是硬约束（`engine/gui-winui/README.md:83-87`）——「关掉 / 切走 / 保存」类交互必须断言原元素已从 UIA 树消失或新元素已上屏；有数据才走的分支要专门构造；新断言要反向验证；涉及真实点击的改动另用真实鼠标键盘复验。各期「UIA 之外的真实输入复验清单」至少含：P2 确认对话框的关闭途径（点取消钮与按 Esc 都关；点对话框外的遮罩**不**关，D-WN-17.8）与返回链接、P3 滚轮链接与编辑保存、P4 点击钻取与锚点胶囊、P5 向导步进（Esc 关、点遮罩不关）与文件选择。现有冒烟驱动对元素只做 Invoke、SelectionItem、点击元素中心（`tools/smoke-ui/Program.cs:542-548`），全文没有发键盘输入的代码，所以 Esc 这条只能在真实输入清单里验；遮罩能不能被它点到没有验证，那一条默认也归真实输入。
  5. **P2 起必须新增的冒烟断言**（最低集）：
     - 列表卡点击进详情：详情页头元素上屏，列表汇总带从树上消失。
     - 二级页上归属页签高亮正确；再点归属页签回到页签页。
     - 从详情页返回链接回列表，列表重建并显示悬浮加号。
     - 锚点胶囊：每枚胶囊的名称 = 登记表里胶囊键的串表值；**该键不在串表里时断言必须判失败，不得跳过**（缺键时取串返回键名，`Infrastructure/LocalizationService.cs:92`）；点击后目标分区标题进入视口（用 `BoundingRectangle` 判断，既例 `tools/smoke-ui/Program.cs:265-274`）。**随动规则**（修订 2）：每一期新登记进锚点导航的分区（P3 的文档、P4 的领域）都要做两件事——① 让 P2 的胶囊断言（I-4）的期望清单在自己落地后包含自己那一枚：I-4 若写成「期望清单自维护、按串表取值」（P2 现行设计），就确认自己的胶囊键在驱动读的键清单里；若写成手工追加的清单，就追加；② 在自己的冒烟里加一条「胶囊名称 = 串表值、点它后本分区标题滚入视口」的断言。P4 那一枚的期望值是「领域」，不是分区标题「领域视图」（D-WN-14.2）。
     - 确认对话框点确认 / 取消后，对话框元素必须消失（Esc 关闭与点遮罩不关闭归真实输入清单，D-WN-19.4）。
     - 写操作后的断言用服务端回读（如改备注后 `GET /api/projects` 核对）加界面元素切换双重确认。
  6. **反向验证**：每期至少对一条新增断言做一次——拿破坏后的构建跑同一驱动，必须恰好失败在新增项上。
- **理由**：第一期两次漏检同源——断言只查自己关心的那一个值，没查界面是否真的到位，也没有真实形态的数据（`02-impl-pages.md:147-149`、`:202-205`）。
- **证据**：`smoke.ps1:19-20`、`:27`、`:36`；`smoke-ui.ps1:10`、`:17`、`:23`；`tools/smoke-ui/Program.cs:60-70`、`:233-301`。
- **影响面**：`tools/smoke-ui/Program.cs` 各期追加断言段；冒烟脚本本体不改。

### D-WN-20 命名约定

- **决策**：
  1. **文件与目录**（沿 P1 既例扩展；命名空间始终只有 `EngineGuiWinUI` 一个，不分子命名空间，`NavigationRegistry.cs:4`）：

     | 类别 | 约定 | 既例 / 新增 |
     |------|------|-------------|
     | 页面 | `Views/<名>Page.xaml(.cs)` | 既例 `ProjectListPage`；新增 `ProjectDetailPage`、`StacksPage`、`StackDetailPage` |
     | 对话框 | `Views/<名>Dialog.xaml(.cs)` | 既例 `OnboardingDialog`；新增 `ConfirmDialog`、`StackWizardDialog` |
     | 详情页分区 | `Views/Sections/<名>Section.xaml(.cs)` | 新增目录；`PipelineBarSection`、`DomainsSection`、`OpsSection`、`ActivateSection`、`HistorySection`、`DocsSection` |
     | 复用控件 | `Views/Controls/<名>.xaml(.cs)` | 新增目录；`SectionBox`、`StatePanel`、`ReportPanel`、`MarkdownView`、`FileViewPane` |
     | 自写布局 | `Views/<名>Layout.cs` | 既例 `AdaptiveGridLayout` |
     | ViewModel | `ViewModels/<名>ViewModel.cs`；行级小 VM 与页面 VM 同文件 | 既例 `ProjectListViewModel.cs` 内的 `ChipVm`、`ProjectCardVm`（`:17`、`:40`） |
     | 系统直调封装 | `Infrastructure/Native<名>.cs` | 既例 `NativePickers`；新增 `NativeClipboard`、`NativeLauncher` |
     | 后端客户端分域 | `Infrastructure/EngineApi.<域>.cs` | D-WN-18.1 |
     | 串表 | `Strings/{zh-CN,en-US}/Resources.json` 每语言一个文件 | 不按页拆文件 |

     类名后缀：页 `Page`、对话框 `Dialog`、分区 `Section`、VM `ViewModel`、行级 VM `Vm`、布局 `Layout`、复用控件按类型取 `Box` / `Panel` / `View` / `Pane`。
  2. **AutomationId = 页面前缀 + 元素角色**（PascalCase，全工程唯一）。一个前缀只属于一个页面、对话框或分区。角色词沿 P1 用法：`Title` `Head` `Btn` `Box` `Link` `Bar` `Text` `Grid` `List` `Tree` `State` `Section` `Radio` `Check`。列表项统一用容器 Id，可读名放 `AutomationProperties.Name`，要找某一项时按名称找（既例 `tools/smoke-ui/Program.cs:262`）。**同页可能出现两份的复用控件，Id 必须带宿主前缀**（控件暴露 `IdPrefix` 属性）。

     | 前缀 | 归属 | 期 |
     |------|------|----|
     | `Nav*`、`AddFab` | 外壳 | P1 |
     | `List*` | 项目列表页 | P1 |
     | `Add*` | 添加项目页 | P1；P5 扩 `AddMode*`（模式卡）、`AddWiz*`（孵化向导字段） |
     | `Settings*` | 设置页 | P1 |
     | `About*` | 关于页 | P1 |
     | `Onboard*` | 首启向导 | P1 |
     | `Detail*` | 项目详情页头（返回、标题、chips、工具钮、锚点胶囊 `DetailNav*`） | P2 |
     | `Pipeline*` | 流水线条 | P2 |
     | `Ops*` | 状态与操作分区 | P2 |
     | `Activate*` | 激活分区 | P2 |
     | `History*` | 历史分区 | P2 |
     | `Confirm*` | 确认对话框 | P2 |
     | `Docs*` | 文档分区 | P3 |
     | `Dom*` | 领域视图分区（对齐 Vue 的 `gui.dom.*` 与 `.dom-*`） | P4 |
     | `Stacks*` | 技术栈页签（列表） | P5 |
     | `StackDetail*` | 技术栈详情页 | P5 |
     | `StackWiz*` | 新建技术栈向导对话框 | P5 |

     既有 55 个 Id 不改名（冒烟依赖）。
  3. **串表键前缀**：页面级用 `Page<短名>.*`，跨页复用的功能域、对话框、分区用功能短名 `.*`，通用词用 `Common.*`（既例 `PageList` / `PageAdd` / `PageSettings` / `PageAbout` 与 `Onboard` / `Wizard` / `Common`）。与 Vue 前缀的对应关系固定如下，便于逐前缀核对「逐字搬运」：

     | 原生前缀 | Vue 前缀 | 期 |
     |----------|---------|----|
     | `Shell.*` | `gui.app.*`（壳）、页签标题 `Shell.Nav*` | P1；P5 加 `Shell.NavStacks` 与技术栈两键标题 |
     | `Common.*` | `gui.common.*` | P1；后续补 `Common.Edit`、`Common.Saved` 等 |
     | `PageDetail.*` | `gui.detail.*` | P2；例外：`PageDetail.NavDomains`（「领域」胶囊键）随领域分区由 P4 入表（D-WN-14.2，修订 2） |
     | `Ops.*` | `gui.ops.*` | P2 |
     | `Activate.*` | `gui.act.*` | P2 |
     | `History.*` | `gui.hist.*` | P2 |
     | `Pipeline.*` | `gui.pipeline.*` | P2 |
     | `Report.*` | `gui.rp.*` | P2 |
     | `Confirm.*` | `gui.confirm.*` | P2 |
     | `Docs.*` | `gui.docs.*` | P3 |
     | `Domains.*` | `gui.dom.*` | P4 |
     | `PageStacks.*` | `gui.stacks.*` | P5 |
     | `StackDetail.*` | `gui.stackDetail.*` | P5 |
     | `StackWiz.*`、`AddWiz.*` | `gui.wiz.*`（两个向导各自的键） | P5 |
     | `Wizard.*` | `gui.wiz.prev` / `gui.wiz.next` 及两处都用到的向导通用词 | P1；P5 复用 |

  4. **串表搬运规则**（承 D-WN-5.1 与 02-impl-pages §1 的做法）：
     - zh 值 = `zh-CN.mjs` 同键值逐字；**Vue 模板里没走字典的硬编码中文同样逐字搬运**，以模板字符串为 zh 事实源。本轮扫描到的这类字面量：`DetailView.vue:138`（重新激活及其提示）、`StackDetailView.vue:164`、`WizardSteps.vue:76`、`:141`、`AddView.vue:53`、`:57`。
     - en 值 = `en.mjs` 同键值逐字；`en.mjs` 没有的，当期补译并在实施记录登记。
     - 占位符 `{n1}` `{n2}` … 与 Vue 的 `t(key, {n1,n2})` 同义（`PageBase.cs:21-27`）。
     - 服务端给出的显示串不在客户端重造。
     - `gui.win.*` 五键（`lang/zh-CN.mjs:4-8`）是 Tauri 自绘标题栏按钮的文案（`components/WindowControls.vue:14-50`），原生用系统标题栏，**不搬**。
     - 每期实施记录附「串表增量表」：原生键、来源 zh 键、en 来源。
- **理由**：前缀是给冒烟、日志和串表校验用的稳定锚点；与 Vue 前缀一一对应，P6 做 en 全量走查时可以按前缀对账。
- **证据**：AutomationId 清单（§5）；原生串表前缀计数 Shell 14 / Common 7 / PageList 33 / PageAdd 15 / PageSettings 39 / PageAbout 15 / Onboard 17 / Wizard 2（本轮实跑）；Vue 前缀计数见 §5。
- **影响面**：P2 起全部新文件、新 Id、新键。

### D-WN-21 各期边界、依赖次序与交接契约

- **决策**：
  1. **次序固定 P2 → P3 → P4 → P5 → P6，串行，不合并**（roadmap 允许 P3/P4 合并，本轮不采用）。后一期开工时，前面各期的实施记录必须已在同目录。
  2. **各期边界**：

     | 期 | 做 | 明确不做 | 依赖 | 交给后续期的 |
     |----|----|----------|------|--------------|
     | P2 项目详情 | 详情页壳、页头（备注 / 改绑 / 重新激活）、分区登记表；分区：流水线条、状态与操作（含报告与 E-07 修复表单）、激活、历史；导航扩展与状态回放；复用件 `SectionBox` `StatePanel` `ConfirmDialog` `ReportPanel`、消息条上提、`NativeClipboard`、本地化时间；`EngineApi.Project.cs`；窗口标题按页覆盖 | 文档分区、领域分区（零占位）；技术栈页签；`/use` 端点（Vue 未用） | P1 | 详情页壳、分区契约、上述复用件；**创建「追平判定表」**并写入 P1 + P2 行 |
     | P3 文档中心 | 文档分区：树、阅读、全文搜索、引用反链、就地编辑保存（放弃修改确认）、链接策略；`MarkdownView`、`FileViewPane`、`NativeLauncher`；`EngineApi.Docs.cs` | 语法高亮（列为可选增强）；远程图片；mermaid 渲染；`index-board`；`/dc/api/*` | P2 的分区契约与四个复用件 | `MarkdownView`、`FileViewPane` 给 P5 |
     | P4 领域视图 | 领域分区：全景（分层域卡 + 域间依赖图）与域详情（对象关系图、鱼骨、聚合根实体卡）；三图原生绘制；`EngineApi.Domains.cs` | Win2D（升级路径，记录不预引入）；缩放平移与自动布局；mermaid；`/domains` 端点 | P2 复用件；`funcview` 契约（`test/funcview.test.js` 可作对照样本） | 无 |
     | P5 技术栈与向导 | 技术栈页签与栈详情页；新建技术栈向导（对话框）；添加页恢复双模式并入孵化向导；`NativePickers` 加文件选择；`EngineApi.Stacks.cs` | Vue 没有的功能 | P3 的 `FileViewPane`；P2 的 `ConfirmDialog` 多选形态；P1 的向导页脚范式 | 无 |
     | P6 双语补全与发布流水线 | 见 D-WN-22 | 见 D-WN-22 | P2–P5 全部交付 | 追平判定表定稿，供用户决定发布切换 |

  3. **期完成定义**（每期同时满足）：§D-WN-19.1 门禁命令全部跑过且结果如实记录；新增页面与交互都有冒烟断言并做过反向验证；后端零变更核对零条目；实施记录已写（见下）；追平判定表已更新；工程结构有变化时 `engine/gui-winui/README.md` 的结构段已同步。
  4. **开工前必读**（每期）：`engine/gui-winui/README.md` 的「布局约定」「冒烟断言的边界」；`02-impl-pages.md` §10–§11；本文 §2 与 §4；前面各期的实施记录；本期对应的 Vue 源文件。
  5. **实施记录**：与设计文档同目录，文件名含类型标识 `impl` 与期次标识 `p2`…`p6`（具体编号由主会话顺延排定，本文不占号）。**必备章节**（沿 `02-impl-pages.md` 的结构）：
     1. 门禁与验证实录（命令逐字、结果、未跑项）
     2. 产物清单
     3. 逐决策落地证据（`path:line`）
     4. 实施期修正（与设计句面的差异，逐条）
     5. 串表增量表
     6. 新增 AutomationId 清单、冒烟断言清单与反向验证记录
     7. 后端零变更核对输出
     8. 与 Vue 对照的差异登记（IA 与文案微调、Vue 现状缺口、硬编码色豁免）
     9. 留给后续期（接口变化、待办、已知问题）
     10. 风险回访与追平判定表更新
- **理由**：串行加上固定的交接物，后面的人才能在自己那期开工时读到前面各期做了什么、改了什么；追平判定表是 roadmap 规定的滚动物（`00-roadmap.md:32`），第一期没有建，P2 起建。
- **备选**：P3 与 P4 并行（两者都只依赖 P2，技术上可行；但两期都要改 `DetailSectionRegistry` 与 `smoke-ui/Program.cs`，并行会冲突，本轮不采用）。
- **影响面**：五期的排期与文档。

### D-WN-22 P6 本轮范围与「本轮明确不做」

- **决策**：
  1. **P6 本轮只做两段**：
     - **双语补全**：en 全量走查（以 `en.mjs` 为底稿，各期补译的键逐条审）；关键术语表一次审定（profile、栈、激活、摘除、同步、门禁、链、聚合根等）；键集校验脚本扩充（如校验 zh / en 两侧 `{nN}` 占位符集合一致——现脚本只校验键集相等与空值，`tools/check-res-keys.mjs:23-34`）。
     - **WinUI 构建流水线**：见第 3 点。
  2. **本轮明确不做**（需要用户另行拍板后另开一轮）：
     - **Tauri 壳与 Vue 界面退役清理**（roadmap §7.3 与 D-WN-8 清理清单中 `src-tauri`、`isTauri` 分支的部分）。`engine/gui/`、`engine/gui/src-tauri/` 保持现状，gui 的 `npm test` 与 `vite build` 继续作为每期门禁。
     - **发布主产物切换**（roadmap §7.2「真机验收后升主产物」）。`client-latest` 的资产构成不变，Tauri 便携 exe 与 NSIS 安装包仍是发布客户端（D-WN-10）。roadmap §7.2 第 2 项「发布切换」是一个整体，本轮整体推迟：`build-winui` job 加进 `desktop-client` workflow、WinUI 的 zip 进 `client-latest`、升主产物，三件都不在本轮——把尚未验收的 WinUI 包发进 `client-latest`，或改动 `desktop-client.yml` 的触发与发布行为，都算「动主产物」（修订 3：这是主会话对 P6 设计的答复，本文从 `15-design-p6.md` §7.1 的转述读到）。
     - **macOS / Linux 客户端**（roadmap §8，只记路线）。
     - 另：托盘不在范围（承 D-WN-11 WARN 待办）；不合并 P3 / P4。
  3. **流水线落点**（P6 设计已按此定稿，`15-design-p6.md` §7.1–§7.5）：**新增一个独立的 workflow 文件**（`.github/workflows/build-winui.yml`），不改 `.github/workflows/desktop-client.yml`。理由：现有 workflow 的触发路径只有 `engine/gui/**`（`desktop-client.yml:10`），唯一一个 job 负责发布 `client-latest`（`:62-75`）；在其内部加 job 会让「改 gui-winui 也触发 Tauri 重建并重发 client-latest」，等于动了主产物的发布行为。**触发条件**（主会话定，经 `15-design-p6.md` §7.1 转述；修订 3 把原来的「须覆盖发布闭包的全部真源，外加 v* tag 与手动触发」改成这样）：手动触发（`workflow_dispatch`）+ 推送到 `main` 且改动落在 `engine/gui-winui/**`；不挂 v* tag（本轮产物不进任何 Release）；发布闭包的其余真源（`engine/gui/server.js`、`engine/gui/lib/**`、`engine/cli/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`，`EngineGuiWinUI.csproj:75-81`）的改动不触发。代价是只改引擎的提交不会自动出新产物；补救是取 CI 产物做验收之前，先核对本次运行之后这些路径有没有新提交，有就手动触发一次（`15-design-p6.md` §7.6）。产物去向只用 CI 产物（`actions/upload-artifact`），不另开预发布标签（§4 R-7）。
  4. **流水线的验证边界**（如实）：本轮纪律是不 commit、不 push，workflow 改动无法在远端实跑，P6 只能做到「本地等价步骤跑通 + 首次远端实跑留待用户推送后」。冒烟脚本不入 CI：两个脚本都硬编码了工程绝对路径与 dotnet 路径（`smoke.ps1:26-27`、`smoke-ui.ps1:16-17`），UIA 冒烟需要交互桌面会话，GitHub 托管 runner 上能否启动 WinUI 壳**未实证**。CI 内只做构建、键集校验、发布与产物存在性检查。
  5. P6 交付给用户的决策输入：追平判定表定稿 + 真机长跑清单。发布切换与退役清理在用户据此拍板之后另开一轮。
- **理由**：任务范围明确；发布切换须以「功能追平 + 真机长跑」为前提（D-WN-10），本轮 P6 交付时这两件事都还没由用户确认。本轮的流水线只出 CI 产物，是给发布切换轮做的预演：它证明「从干净检出的仓库、按同一套命令能构建出清单相同的包」，又不碰任何发布物（`15-design-p6.md` §7.6）。
- **证据**：`00-roadmap.md:76-83`（原 P6 范围；`:80` 把「增 job、zip 进 `client-latest`、升主产物」写在同一项里）、`00-decisions.md:228-236`（D-WN-10；`:232` 的四步方案注明「随发布切换实施」）、`desktop-client.yml:7-11`、`:62-75`。
- **影响面**：P6 设计文档的范围声明（P6 设计已按本条定稿：独立 workflow、只出 CI 产物、`desktop-client.yml` 零改动，`15-design-p6.md` §7.1–§7.5）；roadmap P6 条目的范围以此为准（roadmap 原文由主会话决定是否修订，本文不改）。

## 3. 后端变更

**无。** P2–P6 不需要、也不允许改动 `engine/gui/server.js`、`engine/gui/lib/`、`engine/cli`。已知摩擦点及客户端侧处理见 D-WN-18.6。若某期设计发现端点形状确实不足，由该期设计文档单列「后端变更」节并说明理由，未列不得改。

## 4. 风险与未决项

「需拍板」= 需要用户或主会话决定，本文给了默认值，分期设计按默认值进行，被否决时按「回退成本」一栏处理。

| # | 类别 | 内容 | 默认处置 / 回退成本 |
|---|------|------|---------------------|
| R-1 | 文档与代码矛盾 | roadmap §4、§5、§9 与代码不符三处（§1.4 的 #1–#3）：P4 写的是 `/domains` 实为 `funcview`；P3 列了 `index-board` 而 Vue 不消费；契约清单漏 `/profiles` | 已按代码裁决（D-WN-18.5）。**请主会话决定是否修订 roadmap 句面**；本文未改 roadmap |
| R-2 | 需拍板 | 详情页组成模型：本文取「堆叠 + 锚点」（与 Vue 同构）；备选「分区切换」更原生、无嵌套滚动，但改变用户已认可的 IA | 默认按堆叠实施。若用户在 P2 或 P3 真机验收时提出要切换式：分区契约（D-WN-14.3）保证只换宿主，回退成本=一期内的小改 |
| R-3 | 未实证 | 文档面是「限高盒内嵌套滚动」。`ScrollView.VerticalScrollChainMode` 在 1.8 元数据实存，但枚举取值、缺省值、内层 `ScrollView` 链到外层 `ScrollViewer` 的滚轮手感都没验证 | P3 用真实滚轮输入复验并写入实施记录；若不链，退路是把该页根也换成 `ScrollView`（`ContentOrientation="Vertical"` 满足 README 关横向滚动的要求） |
| R-4 | 未实证 | D-WN-13.4 把页签导航改走 `ItemInvoked`。冒烟的 `TryInvoke` 是三级降级（Invoke → SelectionItem → Click，`tools/smoke-ui/Program.cs:542-548`）；若 UIA 实际走的是 SelectionItem 分支，改完后冒烟的页签点击会失效 | P2 改完必须复跑 `smoke-ui.ps1` 的页签往返断言确认；失效则保留 `SelectionChanged` 处理并加抑制标志 |
| R-5 | 写副作用 | `GET .../funcview` 会在用户项目仓写入 `doc-center.json`（`lib/doccenter.js:591`）。Vue 现状如此；原生进详情页即触发 | 与 Vue 一致，不另加确认。冒烟与手工验证一律用临时副本（D-WN-19.3）；P4 实施记录如实登记 |
| R-6 | 未实证 | CI：workflow 无法在本轮远端实跑（不 commit / 不 push）；GitHub runner 能否启动 WinUI 壳未知；冒烟脚本硬编码绝对路径 | P6 只承诺本地等价步骤；首次远端实跑列为待办（D-WN-22.4） |
| R-7 | 已裁决（转述） | P6 流水线产物的去向：只做 CI 产物，还是另开预发布标签。评审指出 P6 设计 v1.1 取了相反的默认（job 加进 `desktop-client.yml`、zip 进 `client-latest`），与本文的指令相反 | 维持本文默认并已定：只做 CI 产物，不动任何 Release，`client-latest` 与 v* Release 都不碰。裁决来自主会话对 P6 设计者的答复，本文作者是从 `15-design-p6.md` §7.1 的转述读到的，没有直接收到；若转述有误，另一种做法完整保留在该文 §7.7（B 案），届时回写本行与 D-WN-22.3 |
| R-8 | 需拍板 | 窗口标题按页覆盖（D-WN-13.6）会让二启聚焦从「精确匹配」落到「含标题匹配」回退分支（`SingleInstance.cs:58-62`） | 默认采用（Vue 同款）。代价是回退分支要枚举顶层窗口，略慢；二启聚焦不在现有冒烟覆盖内，如实记为未覆盖项 |
| R-9 | 需拍板 | P5 添加页恢复双模式后默认选哪个：Vue 默认「从想法新建」（`AddView.vue:12`），原生 P1 只有「接入已有项目」 | 交给 P5 设计定；建议对齐 Vue。**不拍板的影响**：只影响首屏选中态，回退成本极低 |
| R-10 | Vue 现状缺口 | 三处原生照搬时会原样带过来：(a) 孵化被拒的提示说「详情页报告面板有修复指引」（`lang/zh-CN.mjs:278`），但 Vue 跳到详情页后并不自动展开报告（`AddView.vue:41-43` 只带 id 跳转）；(b) 文档里的 mermaid 代码块原生只能显示为代码块（roadmap §5 明确不做 mermaid 嵌入）；(c) 报告里的 D-14 / E-09 指引文案在 `lib/fixes.js:62-65` 导出但无任何端点下发 | 各期实施记录的「与 Vue 对照的差异登记」如实写入，进追平判定表。(a) 是否让详情页落地直达激活分区由 P5 设计定 |
| R-11 | 固有代价 | 页面重建粒度下，重建会丢未保存输入（P1 既有）。今天语言切换入口只在设置页所以到不了编辑态；若日后把语言切换加到导航条，P3 的文档编辑内容会丢 | 约束：P6 及以后**不得在设置页以外新增语言切换入口**，除非先做到编辑态的状态回放 |
| R-12 | 文档勘误 | 两处过时句面（§1.4 的 #4、#6）与一处记录偏差（#5） | 以代码为准；README 与实施记录的勘误归各自维护者，本文未改 |
| R-13 | 未运行 | 本轮未跑构建、两级冒烟、gui 测试、真机（§5）；控件面结论来自本机元数据 grep 与官方文档页，未做编译验证 | 分期设计与实施开工时以实跑为准 |
| R-14 | 需拍板（跨期口径，已统一） | 确认对话框「点对话框外的遮罩」两边要求相反：P2、P3 的设计初版写「点遮罩 = 取消」并要求真机三种途径都关，P5 写「不关闭」；本文原契约只写了 Esc。已按证据统一为「Esc = 取消，点遮罩不关闭，登记为与 Vue 的差异」（D-WN-17.8）：原生 `ContentDialog` 没有轻消失，Vue 是在遮罩上自己接的 `@click.self`（`ConfirmDialog.vue:31`） | 默认即上述口径；P2、P3、P5 的设计在本轮读到的版本里已同向（P5 已据本文结案），落点见文末修订 1。要改成「点遮罩即关」，得在 `ContentDialog` 的遮罩上自己接点击事件——依赖模板内部结构，可行性没有实证，还要让首启向导与列表页的移除确认一起跟进；用户要这一边时由 P2 先做可行性验证，再回写 D-WN-17.8 |
| R-15 | 归属已定（评审意见 2） | 「领域」锚点胶囊的串表键原先无人定义：P2 的设计不搬 `gui.detail.navDomains`，P4 的设计说它「属 P2」，自己的串表增量里又没有它；P4 的冒烟 S01–S18 也没有胶囊断言。照旧实施，P4 落地后页头会露出键名 `PageDetail.NavDomains`（缺键返回键名，`Infrastructure/LocalizationService.cs:92`），或把胶囊显示成分区标题「领域视图」 | 已定（D-WN-14.2、D-WN-19.5）：登记表带标题键与胶囊键两个字段，`PageDetail.NavDomains` 归 P4 入表。本轮读到的版本里 P2、P4 的设计都已按此修订（P4 补了登记行的胶囊键、串表里的这个键、冒烟 S19 / S20 与验收项 A42），落点见文末修订 2。实施时仍以「胶囊名称 = 串表值、缺键判失败」的断言兜底 |

## 5. 验证记录（本轮实读实跑；未运行项如实列出）

| 项 | 命令 / 动作 | 结果 |
|----|-------------|------|
| 必读材料 | Read：`engine/gui-winui/README.md`、`00-roadmap.md`、`00-decisions.md`、`01-impl-skeleton.md`、`02-impl-pages.md`（全文，含 §10–§11） | 已读 |
| 原生工程 | Read：`MainWindow.xaml(.cs)`、`App.xaml(.cs)`、`Program.cs`、`Views/` 全部 14 个文件、`ViewModels/` 2 个、`Infrastructure/` 9 个中的 6 个（`EngineApi.cs`、`LaunchOptions.cs`、`LocalizationService.cs`、`NativePickers.cs`、`Services.cs`、`SingleInstance.cs`；未读 `JobObject.cs`、`WindowIcon.cs`；`ServerHost.cs` 只 grep 了公开成员与日志行）、`Strings/` 两份串表、`EngineGuiWinUI.csproj`、`tools/smoke.ps1`、`tools/smoke-ui.ps1`、`tools/smoke-ui/Program.cs`、`tools/check-res-keys.mjs` | 已读 |
| Vue 客户端 | Read：`App.vue`、`router.js`、`store.js`、`api.js`、`i18n.mjs`、`format.js`、`timefmt.mjs`、`mermaid.js`、`lang/zh-CN.mjs` 全文、`views/` 7 个中的 5 个（已读 `ListView` `DetailView` `AddView` `StacksView` `StackDetailView`；未读 `SettingsView.vue`、`AboutView.vue`）、`components/` 12 个中的 11 个（未读 `OnboardingModal.vue`）；`styles.css` 与 `ideaImport.mjs` 只 grep 了相关行 | 已读 |
| 服务端 | Read：`engine/gui/server.js` 全文、`lib/docs.js`、`lib/pipeline.js`、`lib/history.js`、`lib/fixes.js`、`lib/registry.js` 全文、`lib/doccenter.js` 的 :1-30、:284-373、:494-639；grep：`lib/scaffold.js`、`lib/stack-scaffold.js`、`lib/domains.js` 的函数表与关键段、`engine/cli/lib/core.js:553-585`（`listProfiles`） | 已读 |
| AutomationId 清单 | `grep -rno 'AutomationId="[A-Za-z0-9_]*"' --include=*.xaml --include=*.cs .`（排除 bin/obj/tools） | 55 处；前缀 `Nav`（2）、`AddFab`（1）、`List`（5）、`ProjectGrid`（1）、`Add`（6）、`Settings`（19）、`About`（8）、`Onboard`（13） |
| Vue 键前缀计数 | `grep -oE '^\s*"gui\.[a-zA-Z]+' lang/zh-CN.mjs \| tr -d ' "' \| sort \| uniq -c`；en 同法计数 | zh 423 键 / en 423 键；21 个前缀（wiz 78、dom 45、settings 43、rp 34、app 25、list 23、act 21、stackDetail 19、docs 19、detail 18、onboard 17、about 15、hist 14、stacks 12、pipeline 10、common 7、ops 6、win 5、fmt 5、add 4、confirm 3） |
| Vue 端点消费点 | `grep -rn "api('\(GET\|POST\|PUT\|PATCH\|DELETE\)'"` 于 `engine/gui/src` | 全集已逐条核对进 §1.3；`index-board` 与 `/domains` 零消费点 |
| Vue 模板硬编码中文 | `python -I` 脚本扫描 14 个 .vue 的 `<template>` 段（排除注释与 `t()` 调用） | 命中 13 行：`AddView.vue:49,52,53,57,81,84,91,92,95`、`DetailView.vue:138`、`StackDetailView.vue:164`、`WizardSteps.vue:141`；另 grep 命中脚本段 `WizardSteps.vue:76` |
| 双语键集 | `node engine/gui-winui/tools/check-res-keys.mjs` | `串表键集一致: 142 键成对（zh-CN = en-US，无空值）`，exit 0 |
| 原生串表前缀计数 | `node -e` 读 `Strings/zh-CN/Resources.json` 计数 | Shell 14、Common 7、PageList 33、PageAdd 15、PageSettings 39、PageAbout 15、Onboard 17、Wizard 2；合计 142 |
| 外壳用法核查 | `grep -rn` 于 `engine/gui-winui`（排除 bin/obj/tools） | `NavigationCacheMode` 0、`IsNavigationStackEnabled` 0、`ItemInvoked` 0、`GoBack` 0、`Clipboard` 0；`class EngineApi` 在 `Infrastructure/EngineApi.cs:65`，非 partial |
| WinUI 1.8 元数据 | 读 `engine/gui-winui/obj/project.assets.json` 得解析版本 `Microsoft.WindowsAppSDK.WinUI/1.8.260803003`；`grep -a -o` 于本机 NuGet 缓存该包的 `metadata/Microsoft.UI.Xaml.winmd` | `ScrollView` 52、`VerticalScrollChainMode` 7、`ScrollingChainMode` 1、`ScrollViewer.IsVerticalScrollChainingEnabled` 访问器在、`SelectorBar` 3、`SelectorBarItem` 3、`SelectorBarItemAutomationPeer` 3、`Pivot` 64、`Expander` 21；名为 `FlowLayout` 的类 0 命中（只有 `LinedFlowLayout`） |
| 官方文档核对（WebFetch） | MS Learn：`windows/apps/develop/ui/controls/pivot`、`.../controls/selector-bar`、`.../controls/scroll-controls`、`.../controls/navigationview`、`windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.scrollview?view=windows-app-sdk-1.8`（均在 `https://learn.microsoft.com/en-us/` 下） | Pivot：「The Pivot control is not recommended for Windows 11 design patterns」；SelectorBar：「Use a SelectorBar when you want to let a user navigate between a limited number of views or pages and only one option can be selected at once」；滚动：「WinUI 3 has two different scroll viewer controls available: ScrollViewer and ScrollView」，`ScrollView` 横向滚动条缺省 `Auto`；NavigationView：`ItemInvoked`「is raised any time the user taps a navigation item, even if it's already selected」「If the selection change is programmatic, ItemInvoked is not raised」，顶部导航建议「5 or fewer top-level navigation categories」；`ScrollView.VerticalScrollChainMode`：「Gets or sets a value that indicates whether or not to chain vertical scrolling to an outer scroll control.」 |
| **未运行（如实）** | `dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、gui `npm test`、`vite build`、真机操作 | 本轮是设计轮、未改代码，故未跑。现状基线以 `02-impl-pages.md:207-209` 的记录为准（构建 0 警 0 错、smoke.ps1 14 项、smoke-ui 32 项、gui 46/46、vite build 过），**不是本轮复跑的结果** |
| **评审修订轮的核对（v1.1）** | 命令与输出逐条列在文末「修订记录」各条的「核对」里：`gh issue view 2122`、MS Learn `ContentDialog` API 页 WebFetch、原生工程与 Vue 源的 grep、串表键计数、五份分期设计的现行文本 | 三条评审意见都属实；本文改了 D-WN-14.2、D-WN-16、D-WN-17.8、D-WN-19、D-WN-20.3、D-WN-22 与 §4，第 490 行以前的行号不变 |
| **评审修订轮未运行（如实）** | 没有起原生实例实测「点对话框外的遮罩」在真机上的表现；没有跑构建、两级冒烟、gui 测试；没有读 P6 设计所引的那份 ask 原文，也没有直接收到主会话给 P6 的答复（只读到 P6 设计里的转述） | 结论来自上游议题状态、官方 API 页、现有工程代码与各分期设计的现行文本；那五份仍在被各自的作者修改，本文引它们的行号以修订时读到的为准 |

## 6. 移交清单

1. 给五份分期设计：按 §2 的决策编号引用本文；每份设计开头列出「依赖的前期交付件」与「本期新增的跨期件」。
2. 给 P2（第一个实施期）：先做 D-WN-13 的外壳改造与 D-WN-14 的详情页壳、分区契约，再做四个分区的内容；外壳改造完成后立刻复跑 `smoke-ui.ps1`，确认页签往返与加号进出添加页未回归（R-4）。
3. 给主会话：(a) §1.4 七处文档—代码不一致的原文修订（roadmap、02-impl-pages、README）；(b) `engine/INDEX.md` 的条目追加（本轮未改 INDEX.md，它有别的会话的未提交改动，且不在本 ask 的交付面内）；(c) 分期设计与实施记录的文件编号排定（D-WN-21.5）。
4. 给用户（拍板项，均有默认值）：R-2 详情页组成模型、R-7 P6 流水线产物去向（已定为只做 CI 产物，请知悉）、R-8 窗口标题按页覆盖、R-9 添加页默认模式、R-14 确认对话框点遮罩不关闭。
5. 给主会话（评审修订轮，v1.1）：(a) 三条评审意见在本文的落点见文末「修订记录」；(b) P2、P3、P6 的设计里「等总览定稿」的几行（P2 的 R-18、R-19，P3 的 R-16、R-17，P6 的表 B-3 X1 / X2）现在有了依据，可以由各自负责人结案（P5 的 R-P5-19 已结案）；(c) `15-design-p6.md` 的 §0 决策速查、§11.1、§12 的 R-1、§14 移交清单，在本轮读到的版本里还是修订前的句面（它的 §7 已改成独立 workflow），由 P6 负责人收尾；(d) D-WN-22.3 的触发条件是按 `15-design-p6.md` §7.1 的转述回写的——若与主会话给 P6 的指示有出入，以主会话的指示为准并回写本文。

## 7. 修订记录

只记 v1.0 之后的改动。评审提出三条必须在实施前解决的问题，逐条核对后：第 1、2 条与本文有关，是本文两处契约没写全，已改；第 3 条本文的口径不变，改的是没写清的范围边界，和一处已被主会话定掉的触发条件。每条写原文、核对（本轮实读实跑，命令与输出）、改动、要别的文档同步的、没有验证的。

- 行号指本文当前版本。**第 490 行以前的行号与 v1.0 相同**——五份分期设计引用的都是这一段（本轮统计：被引用的最大行号是 `:490`），所以这一轮只改行内文字，新增内容只排在 §4 表尾与文末。
- 其它文档的行号以修订时读到的工作区为准（2026-12-11 04:35–04:45 的落盘稿）。那五份仍在被各自的作者修改，引用时请连同节号、决策号、风险号一起看。

| 版本 | 日期 | 改了什么 | 对应评审意见 |
|------|------|----------|--------------|
| v1.1 | 2026-12-11 | D-WN-17.8 加「点遮罩不关闭」口径，D-WN-16 表同步（`:289`、`:251`） | 1 |
| v1.1 | 2026-12-11 | D-WN-14.2 登记表拆成标题键、胶囊键（`:196`），D-WN-19.5 加胶囊断言与随动规则（`:345`），D-WN-20.3 注明例外（`:400`） | 2 |
| v1.1 | 2026-12-11 | D-WN-22.2 / 22.3 写清范围边界与触发条件（`:464`、`:467`、`:470`–`:472`） | 3 |
| v1.1 | 2026-12-11 | D-WN-19.4 真实输入清单（`:340`）、D-WN-19.5 对话框一条（`:346`）；§4 的 R-7 改写，新增 R-14、R-15；§5、§6 随动；版本行 | 1、2、3 |

### 修订 1　确认对话框点对话框外的遮罩（评审：P2 / P3 对 P5，两边要求相反）——与本文有关，已改

- **原文（v1.0）**：D-WN-16 表里 `ConfirmDialog` 一行只写「二选（Esc = 取消，回车 = 确认）与多选（Esc = 取消，不绑回车）」（`:251`），D-WN-17.8「对话框四条」（`:289`）也没有遮罩一项。两处都没说点对话框外的遮罩关不关，分期设计因此各写各的：P2、P3 写「点遮罩 = 取消」，P5 写「不关闭」。
- **核对（本轮实读实跑）**：
  1. `gh issue view 2122 --repo microsoft/microsoft-ui-xaml --json number,title,state,stateReason,createdAt,updatedAt,closedAt,url,labels,comments` → `state = OPEN`、`title = Proposal: Add light dismiss option to ContentDialogs`、`createdAt = 2020-03-17T15:26:44Z`、`updatedAt = 2020-04-02T09:52:25Z`、`closedAt = None`、评论 24 条。
  2. WebFetch MS Learn 的 `ContentDialog` API 页（`view=windows-app-sdk-1.8`）：属性表全量、方法表（取到 `RemoveFocusEngagement` 为止，其后被截断）里，没有任何一项的名字或说明提到 light dismiss、点遮罩、点对话框外部。Esc 的原文是「If the user presses ESC, the system back arrow, or Gamepad B, the result of this method will be `None`.」
  3. 原生工程：在 `engine/gui-winui` 下 `grep -rnE "Tapped|PointerPressed|PointerReleased|LightDismiss|GotPointerCapture|LostPointerCapture" --include=*.xaml --include=*.cs .`（去掉 bin/obj）→ 零命中，exit 1。现有两个对话框是 `Views/ProjectListPage.xaml.cs:80-89`（内置按钮）与 `Views/OnboardingDialog.xaml.cs:139-146`（`_completed` 标志，其余关闭一律取消）。
  4. Vue 的出处：`engine/gui/src/components/ConfirmDialog.vue:31` 是 `<div class="modal-mask confirm-mask" @click.self="dismiss()">`，头注 `:4-5` 写「Esc/遮罩=false」「Esc/遮罩=null」；`engine/gui/src/store.js:34` 写「Esc/遮罩点击/取消项 → null」；`engine/gui/src/components/StackWizardModal.vue:50` 同样是 `@click.self`。列表页的移除在 Vue 里走 `confirmAction`（`engine/gui/src/views/ListView.vue:66`）。
  5. 冒烟驱动：`tools/smoke-ui/Program.cs` 全文 grep `SendKeys|Keyboard\.|TypeText|KeyPress|VirtualKey` 零命中（exit 1）；它对元素只做 Invoke → SelectionItem → 点击元素中心（`:542-548`）。
  6. 分期设计的现行文本（修订时读到的）：`11-design-p2.md` §4.9 已改成「点对话框外的遮罩不关闭」（`:740-741`、`:749`），真机清单 #33 改成两种途径、新增 #33a「点遮罩不关闭」（`:1002-1003`）；`12-design-p3.md` D-P3-6 第 7 条（`:238`）不再把点遮罩写进依赖，该文的 R-16（`:722`）建议同一口径；`14-design-p5.md` §4.3（`:710`）、§5.5 第 3 项（`:1104`）、R-P5-19（`:1295`）一直是不关闭。收尾复读时，P5 已据本文结案（R-P5-19，`:1295`）；P2 的 R-18（`:1062`）与 P3 的 R-16（`:722`）在本轮读到的版本里还写着「等总览定稿」。
- **改动**：
  - D-WN-17.8（`:289`）：四条之外加一条全应用口径——点对话框外的遮罩不关闭，登记为与 Vue 的差异，进追平判定表。
  - D-WN-16 表（`:251`）：`ConfirmDialog` 行同步。
  - D-WN-19.4（`:340`）、D-WN-19.5（`:346`）：真实输入清单要验「Esc 关、点遮罩不关」；冒烟只断言按钮关闭后的消失，并写明驱动为什么验不了。
  - §4：新增 R-14。
- **为什么取这一边**（评审给的两条出路里取第一条）：原生 `ContentDialog` 没有轻消失；要做成点遮罩即关，得自己在遮罩上接点击事件，依赖模板内部结构，五份设计里没有一份拿得出可行性证据，还要改首启向导与列表页移除确认的既有行为。取这一边零新代码，P2、P3、P5 的句面都不用再动。
- **要别的文档同步的**：没有必须改的。P5 的 R-P5-19 已据本文结案；P2 的 R-18、P3 的 R-16、P6 的表 B-3 X2 在本轮读到的版本里写的还是「等总览定稿」，定稿就是本条，可以由各自负责人结案。
- **没有验证的**：没有起原生实例实测点遮罩在真机上的表现；结论来自上游议题状态、官方 API 页与现有工程代码。

### 修订 2　「领域」锚点胶囊的串表键与分区登记行（评审：P2 对 P4）——与本文有关，已改

- **原文（v1.0）**：D-WN-14.2 写「每条含分区 id、标题键、控件类型、是否进锚点导航、所属期……锚点胶囊由登记表生成」（`:196`）——每条只有一个键，胶囊文字取自它。这是根因：Vue 的分区标题与胶囊文字并不总是同一个串。
- **核对（本轮实读实跑）**：
  1. Vue 的分区标题：`components/DomainsSection.vue:342`（`gui.dom.title`）、`OpsSection.vue:42`、`ActivateSection.vue:86`、`HistorySection.vue:42`、`DocsSection.vue:199`；流水线条没有标题行（`components/PipelineBar.vue` 全文 grep `<h2|<h3|<h4` 零命中）。胶囊：`views/DetailView.vue:108-111` 依次取 `gui.detail.navDomains`、`gui.ops.title`、`gui.rp.badgeActive`、`gui.docs.title`。
  2. 字典（`engine/gui/src/lang/`，zh 与 en 同行号）：`:13`「状态与操作」/ `Status & actions`、`:36`「历史」/ `History`、`:156`「激活（业务可选、技术栈多选）」/ `Activation (optional business, multiple stacks)`、`:222`「文档」/ `Docs`、`:262`「激活」/ `active`、`:324`「领域视图」/ `Domain view`、`:371`「领域」/ `Domains`。`gui.detail.navActivate`（`:372`）在 Vue 模板里零使用。
  3. 键无人定义：在 `engine/gui-winui` 下 `grep -rnE "NavDomains|navDomains"`（`*.json *.cs *.xaml *.mjs *.ps1`，去掉 bin/obj）→ 零命中。`node -e` 读两份 `Strings/{zh-CN,en-US}/Resources.json` 计数：各 142 键，前缀只有 Shell 14 / Common 7 / PageList 33 / PageAdd 15 / PageSettings 39 / PageAbout 15 / Onboard 17 / Wizard 2，没有任何 `PageDetail.*`。`node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 142 键成对（zh-CN = en-US，无空值）`，exit 0。
  4. 缺键的后果：`Infrastructure/LocalizationService.cs:85-93`，两级回退之后 `:92` 原样返回键名。
  5. 分期设计的现行文本（修订时读到的）：`11-design-p2.md` §1.6 已把登记表拆成「标题键 / 胶囊键」两列（`:97`、`:101-108`），并写明 `PageDetail.NavDomains` 归 P4 入表（`:113`）；`13-design-p4.md` 已按此对齐——登记行两个键都填、`PageDetail.NavDomains` 由 P4 入表（§3.1，`:136-138`）、串表增量有这个键（§4.1 表末行 `:241`，键数核对 191 在 `:263`）、冒烟补了 S19 / S20（`:831-832`）与验收项 A42（`:912`）。评审要的归属与胶囊断言，在 P4 的现行版本里都已有了。
- **改动**：
  - D-WN-14.2（`:196`）：登记表每条带标题键与胶囊键两个字段（胶囊键缺省 = 标题键），胶囊文字取胶囊键；六行的键、值与入表期写成一张清单；规则是「键由第一个渲染它的那一期入表」，`PageDetail.NavDomains` 归 P4。
  - D-WN-19.5（`:345`）：胶囊名称断言，缺键判失败；随动规则写全（I-4 的两种写法都覆盖，另加本期的胶囊断言）。
  - D-WN-20.3（`:400`）：`PageDetail.*` 行注明例外。
  - §4：新增 R-15。
- **归属怎么定的**：P2 页面上没有「领域」胶囊，提前入表就是一个当期没有任何断言覆盖的键；P4 登记领域分区时才第一次渲染它。评审建议的另一种（让 P4 的登记行与 P2 初版的表一致，胶囊显示「领域视图」）不取：那会让胶囊与 Vue 不同，而 Vue 用短标签是有意的——英文下尤其明显（`Domains` 对 `Domain view`）。
- **要别的文档同步的**：没有必须改的。三处描述的是修订前的本文，顺手改更准确：`11-design-p2.md` §1.6（`:99`）与该文的 R-19（`:1063`）里「总览只列『标题键』一个键」；`15-design-p6.md` §8.2（`:733`）里「胶囊文字取自分区登记行的标题键（`10-design-overview.md:196`）」——它列的四枚期望值与修订后的口径一致。
- **没有验证的**：没有起实例验证「缺键时页头露出键名」；这是读 `LocalizationService` 的回退逻辑得出的。

### 修订 3　发布流水线落点与 client-latest 资产构成（评审：P6 对总览，两份设计指令相反）——口径不变，已对齐

- **原文（v1.0）**：D-WN-22.2「`client-latest` 的资产构成不变」（`:464`）；D-WN-22.3「新增一个独立的 workflow 文件……产物去向默认只用 CI 产物」，并要求新 workflow 的触发路径覆盖发布闭包的全部真源、外加 v* tag 与手动触发（`:467`）；R-7 默认「只做 CI 产物，不动任何 Release」（`:490`）。P6 设计初版取了相反的默认：`build-winui` job 加进 `desktop-client.yml`，zip 以第三件资产进 `client-latest`。
- **核对（本轮实读实跑）**：
  1. 现行 workflow：`.github/workflows/desktop-client.yml:10` 的 `paths` 只有 `engine/gui/**` 与该 yml；`:62-75` 是发 `client-latest` 的那一步（`:77-83` 另有只对 v* tag 的正式 Release 步骤），`client-latest` 上是 Tauri 便携 exe 与 NSIS 两件。
  2. roadmap §7 第 2 项（`00-roadmap.md:80`）把「增 `build-winui` job、zip 进 `client-latest`、真机验收后升主产物」写在同一项里，标题是「发布切换」；D-WN-10.2（`00-decisions.md:232`）的四步方案注明「随发布切换实施」。
  3. P6 设计在修订时读到的版本（`15-design-p6.md` §7.1，`:598-604`）已改成与本文一致：独立的 `.github/workflows/build-winui.yml`，只走 `actions/upload-artifact`，`desktop-client.yml` 零 diff，`client-latest` 与 v* Release 都不碰。该节写明：P6 设计者就这条冲突向主会话升级，**答复是按总览落**——把尚未验收的 WinUI 包发进 `client-latest`、或改动 `desktop-client.yml` 的触发与发布行为，都属于「动主产物」，不在本轮；触发条件由主会话定为手动触发 + 推送到 `main` 且改动落在 `engine/gui-winui/**`，不挂 v* tag。**这份答复本文作者是从该节的转述读到的，没有直接收到。**
  4. 两份设计为什么相反：本文把 roadmap §7 第 2 项整体读成「发布切换」；P6 初版把其中「job + zip 进 `client-latest`」读成本轮要做的流水线，只把「升主产物」读成切换。v1.0 的本文没有把这个边界写出来，这是本文的缺陷。
- **改动**：
  - 口径不变：独立 workflow、只出 CI 产物、不动任何 Release。
  - D-WN-22.2（`:464`）：写明范围边界——「发布切换」的三件（job 进 `desktop-client` workflow、zip 进 `client-latest`、升主产物）整体推迟，并注明裁决的来源。
  - D-WN-22.3（`:467`）：标题从「落点建议」改成定稿；触发条件按主会话的决定回写——手动触发 + 推送到 `main` 且改动落在 `engine/gui-winui/**`，不挂 v* tag，发布闭包其余真源的改动不触发。原句「须覆盖发布闭包的全部真源，外加 v* tag 与手动触发」不再作为要求；它的顾虑（只改引擎不会自动出新产物）改由取产物前核对闭包路径的新提交、必要时手动触发来兜（`15-design-p6.md` §7.6 第 4 点）。
  - 理由、证据、影响面（`:470`–`:472`）同步；R-7（`:490`）由「需拍板」改成「已裁决（转述）」，写明转述来源与转述有误时的回退办法。
- **本文没有改、由 P6 负责人收尾的**：`15-design-p6.md` 在修订时读到的版本里，§0 决策速查（`:28`、`:30`）、§11.1 第 1–2 行（`:832-833`）、§12 的 R-1（`:893`）、§14 移交清单第 2 条（`:961`）还是修订前的句面，与它自己的 §7 不一致。
- **没有验证的**：没有读 P6 设计所引的那份 ask 原文；远端 workflow 没有跑过（不 commit、不 push，D-WN-22.4）。
