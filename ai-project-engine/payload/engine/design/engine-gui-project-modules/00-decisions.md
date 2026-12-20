# engine-gui 功能模块列表与完成状态 — 00 决策记录（第二段·设计定稿）

> 📎 **全文级参考示例声明（demo）**：本文出现的项目名（`demo-app`、`smoke-pm` 等）与模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12` 等）全部是中性示例，只为说明规则、夹具与界面，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

| 属性 | 值 |
|------|-----|
| 版本 | v1.5 |
| 日期 | 2026-12-19 |
| 形态 | 定稿（新特性，两段式：第一段 v1.0–v1.2 出设计与候选；v1.3 按「只做 B 进度卡片」定稿；v1.4 按用户第二段入口的新决定改写成「三种形态都做、由设置项选择」；**本版按 Gate 1 第二轮（[01-gate1-report-v2.md](01-gate1-report-v2.md)，判 WARN）的发现清单修订**） |
| 输入源 | 用户需求原文 + 入口选择题定案（2026-12-19）+ 用户拍板（v1.3）+ **用户第二段入口决定（三种形态都做 / 缺省 B / 两处设置入口 / 全局）** + **上一轮 Gate 1 报告 [01-gate1-report.md](01-gate1-report.md)（判定 WARN；W-1 选修法 a，W-2~W-5、I-1、I-2 逐条并入）** + **Gate 1 第二轮报告 [01-gate1-report-v2.md](01-gate1-report-v2.md)（判定 WARN、无阻断；W2-1 ~ W2-3、I2-1 ~ I2-12 共 15 条逐条修订，落点见 §3 的两张落实表）** + 两端代码考古（行号见 §1.2；本版每条修订动笔前都回源码重读了一遍） |
| 候选页 | [mockups/index.html](mockups/index.html)（项目详情页实位效果图：客户端 × 候选 × 三种数据状态，18 个锚点）；补充页 [01-candidates.html](01-candidates.html)。两页是第一段的决策依据，**没有画**设置页的三选一与分区标题行的切换（那是第二段入口才定下的）；三种形态的有内容态以主候选页画面为准（出入见 D-PM-9） |
| 决策人 | 引擎维护者；候选、待定项、三种形态都做、W-1 修法均由用户定案（D-PM-9、§3） |
| 写作时基线 | git `3151299`（v1.4 定稿时的同一个提交，期间主干没有新提交）；gui 包 1.1.5（`engine/gui/package.json:3`）、WinUI 客户端 1.2.0（`EngineGuiWinUI.csproj:32`）；WinUI 串表 442 键；`cd engine/gui && npm test` 46/46、`node engine/gui-winui/tools/check-res-keys.mjs` 442 键 exit 0（v1.5 定稿时在该提交上复跑，见 D-PM-10 门禁表） |
| 本版实跑 | ① 两条只读门禁，v1.5 在 `3151299` 上复跑：`cd engine/gui && npm test` → `# tests 46 / # pass 46 / # fail 0`；`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0。② W2-1 的探针（仓外临时页 + 无头 Edge `--headless=new --dump-dom`，临时 profile，按 profile 路径查过、无残留进程）：只写 v1.4 那条 `.mod-switch-btn { opacity: 1 }` 时，带 `ghost mod-switch-btn` 两个类的按钮 `opacity` 计算值是 0.6；加上 `button.mod-switch-btn { opacity: 1 }` 后是 1。③ 夹具期望（仓外临时脚本：真实 `pipeline.js` 经内存编译取出 `STAGE_MAP` / `normStatus` / `aggregateStageKeys` / `aggregateGate`，配真实 `engine/cli/lib/yaml.js` 解析，按 D-PM-2 / D-PM-6 的规则算）：F-PM1 / F-PM6 / F-PM6D / F-PM8 / F-PM12 / F-PM12b 六份的次序、汇总、看板三列（真实数 / 折叠后可见数 / 列里的说明句）逐项等于 D-PM-10 写的期望——F-PM8 三列 3 / 3 / 2，F-PM12 折叠后已完成列可见 0 条、出折叠句（N = 2），F-PM6D 的进行中 / 未开始两列出空列句、已完成列 6 条。④ 文档自查（仓外脚本）：文案表 25 行成对（22 个 `gui.modules.*` + 3 个 `gui.settings.*`；键名对应、占位符集合 zh = en 且从 1 连续、en 无 CJK 与全角标点、不命中术语锁定五条、25 个 zh 值与 25 个 en 值各自互不重复、与既有 Vue 字典 423 键和 WinUI 串表 442 键无同键）；表内键与全文引用双向对齐（无表外引用、无零引用键）；WV-00…WV-38、PM-01…PM-29、RV-1…RV-39、V1–V17、D-PM-1…13、Q1…Q15、R1…R18、I2-1…I2-12、W2-1…W2-3 连续、无悬空引用；106 处源码引用（覆盖本版新增 / 改动到的全部引用）逐条打开对行。v1.3 / v1.4 实跑过的走查机制本版没有复跑 |
| 本版未跑 | `npm run build`、`dotnet build`、两级冒烟、`verify-vue.mjs`（脚本尚不存在，由实施者编写）；WinUI `AutomationProperties.ItemStatus` 经 UIA 读回未在真机验证（D-PM-8 有说明）；**I2-7**（XAML 样式里的 `StrokeDashArray` 能否通过构建）与 **I2-8**（宽态下空的第 1、2 行是否仍吃 `RowSpacing`）没有真机结论，退路写进规格、由实施者构建时定（D-PM-11 R18）；W2-1 的另一种写法 `.mod-switch .mod-switch-btn` 本版没有复跑（只引用检查员的实测）；硬要求 4 把启动地址写死为 `about:blank`，依据是 Gate 1 v2 报告 §6 的观察，本设计没有为此另跑；上游 `Common_themeresources_any.xaml` 的行号没有重新下载复核（沿用 v1.4 的结论） |
| 并行改动说明 | 定稿期间仓库另有一路并行提交，先以未提交改动、随后以 `26b6af4`、`37218e7`、`d8780b8`、`5efe139`、`3151299` 五个提交落进主干（`.claude/` 规则与技能、`README.md`、`RELEASING.md`、`engine-manifest.json`、`engine/manual/*`、新增 `profiles/*`、WinUI 客户端版本号拆线等），不是本设计所改、本设计也没碰。本文引用到的只有 `.claude/rules/engine-rules.md`（ER-01~04 在 `:23-26`、G1-01~11 在 `:34-44`、DR-03 在 `:66`）、`engine/01-pipeline-definition.md`（`:24-25`）、`engine/manual/04-workbench.md`（`:17`、`:19`）、根 `README.md`（`:31`）与 `engine/gui-winui/README.md`；定稿收尾时在 `3151299` 上把全文引用的行号对源码逐条复核过——最后这个提交让 `engine/gui-winui/README.md` 整体下移一行、根 `README.md` 的功能清单下移一行，本文对这两个文件的行号已按新位置更正。v1.5 修订期间主干没有新提交（仍是 `3151299`）；工作区里 `engine/INDEX.md` 的未提交改动、`.gitignore` 的一条未提交新增（`engine/design/*/verify-shots/`，2026-12-19 23:13 出现）与未跟踪的 `engine/design/engine-gui-project-opensource/` 是别的工作所留，不是本设计所改、本设计也没碰 |

## 0. 定稿一览（给实现者）

项目详情页在流水线条下方新增「功能模块」区。**三种形态都做，由设置项选**：

| 形态 | 取值 | 长什么样 | 交互 |
|------|------|---------|------|
| B 进度卡片（**缺省**） | `cards` | 自适应网格的模块卡（每张不窄于 280px、末行靠左）：名称、状态芯片、域标注、一条五格分段进度条、「x/y 段完成」 | 无 |
| A 清单表 | `list` | 一行一个模块：名称 · 域标注 · 「x/y 段完成」· 状态芯片；点行展开五段明细一行文字 | 行开合，同一时刻只开一行 |
| C 状态看板 | `board` | 固定三列「进行中 ｜ 未开始 ｜ 已完成」，列头带真实计数；条目两行：名称、小点 + 「x/y 段完成」；空列保留并写一句原因（只在该状态真实个数为 0 时）；被折叠截成 0 条可见的列写「还有 N 个已折叠」；窄窗折成一列 | 无 |

三种形态共用：数据与取数、四态（加载 / 空 / 读不到 / 出错）、排序、折叠、汇总行、随总览刷新重取、老服务端收起、分区标题行右侧的三态切换。模块数超过 10 时折叠成前 10 个并可「展开全部」。

- **数据**：`GET /api/projects/:id/pipeline` 的 result 追加 `modules` / `moduleSummary`（D-PM-4，只增不改）；同时按 Gate 1 W-1 修法 a 把 `stages[].title` 的求值挪到取值时——中文取值不变，英文界面下从中文变成 en 字典值（D-PM-4、D-PM-11）。
- **设置项**：`moduleLayout`，取值 `cards` / `list` / `board`，缺省 `cards`，全局一份（与主题、语言一样存 `settings.json`）。服务端 `PUT /api/settings` 加校验与 `engineInfo` 回读（D-PM-12、D-PM-13）；两端各两处入口：设置页一组三选一 + 功能模块区标题行的切换，两处即时生效、互相同步、失败有提示。形态在两端都是「每次总览刷新、页面每次取到设置时合流」（D-PM-12）。
- **Vue 客户端**：新组件 `ModulesSection.vue`（一个组件、三种形态）+ `DetailView.vue` 两行 + `store.js` 增形态状态与保存函数 + 设置页一组三选一与一行合流 + 25 个文案键 + 一组 `.mod-*` 样式（D-PM-7）。
- **WinUI 客户端**：新分区 `ModulesSection.xaml(.cs)`（一个分区、三种形态；模块区的样式都在它自己的页内资源里）+ 登记一行 + `PipelineResult` 扩两个可空字段 + `SettingsInfo` 末尾扩一个可空字段 + `ShellViewModel` 增形态事实源与事件、`NoteSettings` 多合流一句 + 设置页一排三个选项卡 + `App.xaml` 一对芯片样式 + 25 个串表键 + `KEY_PREFIX` 加一词（D-PM-8）。
- **验证**：后端单测 V1–V9a、V9b、V10–V17；Vue 真渲染走查脚本 `verify-vue.mjs`（断言清单 WV-00…WV-38）；WinUI 元素级冒烟 PM-01…PM-29（PM-27…PM-29 可选）；反向验证 39 条逐条对应目标行（D-PM-10）。

相对 v1.4 的改动（Gate 1 第二轮 15 条发现逐条修订，都是回源码核实后的结果；逐条落点见 §3 的「Gate 1 第二轮发现的落实表」）：

1. **W2-3（用户定的口径）**：看板的空列句只在该状态真实个数为 0 时显示；被折叠截成 0 条可见的列不出空列句，改出「还有 N 个已折叠」（N = 该状态的真实个数，新增文案键 `colFolded`），与列头的真实计数对得上（D-PM-6、§7.3、§8.4）。
2. **W2-1**：Vue 切换钮压淡化改成带类型名的选择器 `button.mod-switch-btn { opacity: 1 }`（v1.4 的 `.mod-switch-btn` 优先级不够，实测仍是 0.6）；WV-01 加一条 `opacity` 断言（§7.6、D-PM-10）。
3. **W2-2**：`ModuleViewOnStyle` 留在分区自己的资源里（报告的选项 b），§8.5 的取法改成 `Resources[key]`（`FileViewPane` 的先例）；§0 与 §4 里「放 App.xaml」的说法改掉。
4. **I2-3**：两端行为对齐成「页面取到设置时也合流」——WinUI 在 `Shell.NoteSettings` 里加一句，Vue 在设置页 `load()` 里加一行。
5. **I2-4**：WinUI 投影的 `Index` 统一定义为可见行号；`Tag` 的绑定挪到 `IsExpanded` 之前；R14 的说法改正；冒烟与走查补「形态来回切、点展开全部之后展开着的行仍展开」。
6. **其余**：I2-1（F-PM8 三列期望 3 / 3 / 2）、I2-2（反向验证补 RV-31 / RV-32 等九条）、I2-5（两处行号）、I2-6（V9b 只对两种降级写）、I2-7 / I2-8（两处退路写进规格，实施者构建时验证）、I2-9（英文去双重否定）、I2-10（三张选项卡的文字挪到 `ApplyStrings()`）、I2-11（文档同步补追平表）、I2-12（§3 那句改成按视口宽）。
7. **文案键 24 → 25**（加 `gui.modules.colFolded` ↔ `Modules.ColFolded`）；`colEmptyPending` 的 en 改成 `No modules waiting to start`。

相对 v1.3 的改动（都是回源码核实后的结果）：

1. **候选从「只做 B」改为「三种都做、设置项选、缺省 B」**（用户第二段入口决定）：新增 D-PM-12（设置项）与 D-PM-13（服务端校验与回读）；D-PM-7、D-PM-8 各拆成「共用部分只写一次 + 三种形态各一套」；D-PM-9 标明三种都做。
2. **Gate 1 W-1 选修法 a**（用户定案）：`engine/gui/lib/pipeline.js` 三处阶段标题的 `t()` 求值挪到 `parsePipeline` 生成行处；D-PM-4 写明 `stages[].title` 的语言行为，单测加 V9b，WV-22 / PM-26 的「en 段标题」前提成立；D-PM-11 登记这会改变现有流水线条在英文界面下的阶段名（属修复）。
3. **Gate 1 其余六条逐条落实**：W-2（WinUI 冒烟段首先定窗口尺寸、读矩形前先滚入视口；「不虚拟化」的理由改写）、W-3（芯片 `ContentControl` 补 `IsTabStop="False"`）、W-4（加载态补正向断言行 PM-27，不做桩就列进不覆盖项）、W-5（文末自查对照表换成报告 §2 的 G1 语义）、I-1（三处行号 / 版本号更正）、I-2（V7 补 `moduleSummary` 断言）。逐条落点见 §3 的「Gate 1 首轮发现的落实表」。
4. **文案键 13 → 24**：`gui.modules.*` 13 → 21（加显示形态四键、切换失败一句、三条空列句），`gui.settings.*` 加 3 键。
5. **走查脚本机制更正**：页面目标按「全新 profile 里唯一的 `type === 'page'`」取（不带启动地址时本机今天是 `edge://newtab/`；v1.5 起启动地址写死为 `about:blank`，见 D-PM-10 硬要求 4）；`--window-size=1440,900` 下 `window.innerWidth` 实测 1414——几何断言一律用实际量到的值，不按 1440 推算。
6. **新增夹具 F-PM6D**（六个模块全部已完成），给状态看板的空列断言用；期望经真实解析器实跑核对。
7. **`engine/gui/server.js` 与 `engine/gui/lib/engine.js` 现在要改**（v1.3 写的是「不动」）：设置键的归一、校验与回读。

实现顺序建议：先后端（`pipeline.js` 的模块级函数与 W-1 修法 → `engine.js` / `server.js` 的设置键 → 单测）→ Vue（`store.js` → 组件 → 设置页 → 字典 → 样式 → 走查脚本）→ WinUI（`EngineApi` → `ShellViewModel` → 分区 → 设置页 → 串表与芯片样式 → 冒烟段）。实现者开工前先读 §1.2、§3，再读自己那一端的 D-PM-7 / D-PM-8 与 D-PM-10。

## 1. 需求与现状（D0 澄清摘要）

### 1.1 用户原话与定案

**用户原话**：

> 「客户端新增功能：每一个项目显示其功能模块列表，以及它们是否完成。用 /visualize 先出方案，确认后再实现具体的两端客户端代码。」

**已定案（入口选择题）**：① 只在项目详情页、流水线条下方新增功能模块区，项目列表卡不动；② 完成口径与流水线条同：五段（设计 = requirement/api/interaction、Gate 1、后端、前端、Gate 2）全部完成才算「已完成」，只统计已声明的段，未声明与 n/a 族不计，有段进行中 =「进行中」，都没开始 =「未开始」；③ 两端客户端（`engine/gui` Vue 3 过渡客户端、`engine/gui-winui` WinUI 3 原生客户端）同一方案各自原生实现；④ 两段式，第一段只出设计；⑤ Gate 判 WARN 也暂停等用户确认，FAIL 同样暂停。

**用户拍板（2026-12-19，v1.3）**：排序 = 状态优先（进行中 → 未开始 → 已完成，同状态内保持 INDEX 声明次序）；Q2–Q7 全按设计默认。当时选的是 B 进度卡片。

**用户决定（2026-12-19，第二段入口，本版的依据）**：

1. **三种形态都做**——A 清单表 / B 进度卡片 / C 状态看板，由设置项让用户自己选；**缺省 = B 进度卡片**。
2. **设置入口两处**：设置页里一组三选一（与主题、语言并列）+ 功能模块区标题行的切换（点了立即生效、与设置页同步）。
3. **作用范围 = 全局**：所有项目共用一份，与主题、语言一样。
4. 其余不变：排序 = 状态优先；Q2–Q7 全按设计默认（名称后显示领域灰字；超过 10 个模块折叠成前 10 行并可展开全部；不进页头锚点导航；门禁 fail 沿用现有口径算「未开始」；一个计入段都没有的模块列为「未开始」；新文案用独立的 `Modules.` 前缀）。
5. **门控策略**：Gate 判 WARN 也暂停等用户确认；FAIL 同样暂停。
6. **Gate 1 首轮（[01-gate1-report.md](01-gate1-report.md)）的 W-1 选修法 a**——一并修掉「阶段标题在英文界面下恒为中文」的已登记缺口；W-2~W-5 与 I-1 / I-2 并入本设计。

### 1.2 考古结论

**数据与判定（后端）**

- 流水线条读的就是项目仓 `INDEX.md` frontmatter：候选路径 = 仓根 `workspace/INDEX.md` → 激活 profile 的 `workspace.index`（`engine/gui/server.js:568-577`），解析只取 `data.modules`（`engine/gui/lib/pipeline.js:94`）。
- 五段定义固定在 `STAGE_MAP`（`pipeline.js:14-20`）：design = requirement+api+interaction，gate1，backend，frontend，gate2。`validation` 段不在五段之内。
- 归一规则 `normStatus`（`pipeline.js:37-43`）：n/a 族六种写法 → 不参与；complete/pass/passed/done → complete；partial/in_progress/designing/building/warn → in_progress；**其余（含 todo、pending、fail）→ pending**。
- 段内聚合（`pipeline.js:52-67`、门 `:70-83`）：没声明该 key 的模块跳过（`:57`、`:74`）；n/a 跳过；全部 complete → complete，全部 pending → pending，混合 → in_progress；一个参与者都没有 → pending（`:63`、`:79`）。
- 降级三值（`pipeline.js:90`、`:93`、`:106`）：无 frontmatter → `no-index`；YAML 抛错 → `bad-yaml`；modules 为空/非数组/条目都不是对象 → `no-modules`。前两个是两处独立的提前返回，各返回一个没有 `stages` 行的四字段对象。
- schema 事实源：`modules` 节才是「流水线状态（机器读写）」，`pipeline` 节是「文档中心导航（人类阅读）」（`engine/01-pipeline-definition.md:52-68`）；状态枚举 stages: todo/partial/complete，gates: todo/pending/pass/fail（`:70-71`）；`/profile check` 的 C-10 对它只是 WARN 级松校验（`engine/02-profile-spec.md:272`）——所以客户端必须容忍缺 key、怪值。
- 向导新建的项目 `INDEX` 固定只有一个模块、名字 = 项目名、`domain: core`、五段全待办（`engine/gui/lib/scaffold.js:70-82`）。流水线运行后「完成后登记新模块条目」（`engine/01-pipeline-definition.md:32-33`）——空态文案里「/design 推进后写入」的出处。
- `GET /api/overview` 的行里没有任何流水线/模块数据（`server.js:344-349`）——列表卡要显示模块就得另加字段，本轮不做。

**接口**

- `GET /api/projects/:id/pipeline`（`server.js:557-578`）经 `projectAction` 包装：成功 → `{ok:true, result}`，项目未注册 → 404，其它 → 500 或错误自带的 `statusCode`（`server.js:184-202`）。现有 result = `{current, nextCommand, stages[{id,title,status,command}], reason}`。
- 同一个 `parsePipeline` 还喂给 `POST /api/projects/wizard` 的响应（`server.js:549-551`）——Vue 界面不读这个对象（`src/` 内取流水线数据的只有 `PipelineBar.vue`），测试只读 `current`（`engine/gui/test/improvements.test.js` 的 `w.data.pipeline.current`）。
- **WinUI 壳会复用端口上已有的服务**：端口被占 → 不 spawn、直接复用（`engine/gui-winui/Infrastructure/ServerHost.cs:43-50`，`if (IsPortInUse())` 在 `:46`）。也就是说新壳完全可能连着一个老 `server.js`。
- **阶段标题的语言**（Gate 1 W-1）：`STAGE_MAP` 是模块级常量，三处 `title: t('srv.pipeline.stage…')` 在 `require` 时就求值（`pipeline.js:15`、`:17`、`:18`）；`server.js:14` 先 `require('./lib/pipeline')`，`initLang` 在 `:726`（启动）和 `:407`（PUT lang）才调用——晚于求值，之后也不再求值。`t()` 每次调用读的是 i18n 模块里「当前字典」这个变量（`engine/cli/lib/i18n.js:69-73`），`initLang` 换掉这个变量（`:52-56`）——所以只要把 `t()` 挪到调用时，语言就是对的。en 取值在 `engine/cli/lib/lang/en.js:346-348`（`Design D0-D4` / `Backend B1-B7` / `Frontend F1-F4`），zh 在 `zh-CN.js:346-348`。这个缺口已登记：`engine/design/engine-gui-winui-native/15-design-p6.md:568`、修法 `:825`、追平表 R-8 `:904`。
- **设置接口**：`GET /api/settings` 回 `{ok:true, settings: engineInfo()}`（`server.js:357-359`）；`engineInfo()` 的 `base` 现有六个键（engineRoot / theme / lang / onboarded / defaultParentDir / defaultParentDirEffective，`server.js:80-102`）。`PUT /api/settings` 逐键写：`'键' in body` → 校验 → 不合法回 400 + `t('srv.settings.键Invalid')` → 合法放进 `patch`（`server.js:361-400`）→ `patch` 为空回 400 `someKeyRequired`（`:401-403`）→ `engine.writeSettings(patch)`（`:404`）→ lang 变了就 `initLang`（`:405-408`）→ 回 `engineInfo()`（`:409-411`）。五句校验短句都在 `engine/cli/lib/lang/zh-CN.js:305-311`（`en.js` 同行），其中 `someKeyRequired` 那句把键名逐个列了出来（`:311`）。
- **设置的读与写**：`readSettings()` 每个键各自归一、文件读不出或不是 JSON 就整份回缺省（`engine/gui/lib/engine.js:25-38`）；`writeSettings(patch)` 保留式写入——读旧文件、只盖传入的键、再写回（`:41-48`）；`SETTINGS_FILE` = 家目录下 `.ai-project-engine/settings.json`，按进程启动时的家目录算（`:16`），并随 `module.exports` 导出（`:109`）。

**Vue 客户端**

- 详情页顺序：项目头 → `<PipelineBar>` → `<DomainsSection>` → Ops → Activate → History → Docs（`engine/gui/src/views/DetailView.vue:152-157`）；页头 mini-nav 四个锚点，不换行（`engine/gui/src/styles.css:222-224`）。
- `DetailView` 按 `route.projectId` 加了 `key`（`engine/gui/src/App.vue:148`）——「回列表再进」整个详情页重挂载，分区的页内状态（展开全部、展开行）自然回到初始。
- `PipelineBar.vue` 自己在 onMounted 取一次数（`engine/gui/src/components/PipelineBar.vue:12-18`），「加载中」与「取数失败」都显示成无索引行（`:38`，WinUI 设计里登记为差异 V-3）。
- 分区惯例：`.detail-section` 卡 + `h3` 强调色标题（`styles.css:231-235`）；标题行 `.detail-head`（`:236`；`DomainsSection.vue:341-345` 的用法：标题、`flex:1` 占位、右侧一个 `button.ghost`）；加载/空用 `.empty`（`:165`，居中）；就地出错用 `.err-msg`（`:203`，`DomainsSection.vue:348`）；芯片 `.chip` + `.ok/.warn/.fail/.plain`（`styles.css:192-200`）。
- 历史区的行是「行点击展开」：`div.hist-row @click` + `openKey` 单开（`HistorySection.vue:12`、`:46-51`；样式 `styles.css:380-383`）；「展开更多」是折叠先例（`HistorySection.vue:53-55`，`gui.hist.more`）。
- 闲置样式 `.pipe-list / .pipe-item / .pipe-item:hover / .pipe-item + .pipe-item / .pipe-item-title / .pipe-item-detail`（`styles.css:573-578`，注释写明「行点击展开说明」）——`engine/gui/src` 内目前只有 `.pipe-sec-title`（`:572`）在用（`DomainsSection.vue:470`），其余五个无引用，清单表的行照它们的规则写。原生 `<details>` 自绘箭头的规则也在（`.dom-fold > summary`，`styles.css:413-417`：去原生标记、`::before` 给 `▸` / `▾`），当前没有 `.vue` 引用；仓内唯一在用的原生 `<details>` 是 `ReportPanel.vue:201`。
- 小号安静钮：`button.ghost.mini`（`styles.css:583`，11px 字、内距 1px 8px），四处用法都是一排小钮（`WizardSteps.vue:161`、`StackDetailView.vue:133`、`:187`、`ListView.vue:98`）；`button.ghost.on`（`:584`，强调色字与描边）已定义但无引用——注意 `button.ghost` 自带 `opacity: 0.6`（`:144`），选中态要自己压掉。
- 设置页的两组三选一 / 二选一：样式风格（`engine/gui/src/views/SettingsView.vue:138-149`）、语言（`:151-165`），都是 `.detail-section` > `h3` + `p.muted` + `.theme-pick` 里一排 `button.theme-card`、选中的带 `.on`（`styles.css:394-402`）。保存函数 `saveTheme` / `saveLang`（`SettingsView.vue:10-34`）是**先落库成功再应用**：`await api('PUT', …)` → `applyTheme(v)` → 成功 toast；失败 toast 带服务端短句（`api.js` 对非 2xx 统一抛 `Error(data.error)`，`engine/gui/src/api.js:8-10`）。顶栏的主题快捷切换是另一种次序：先应用、落盘失败只吞掉（`App.vue:68-73`）。
- 响应式 store：`store.theme`（`engine/gui/src/store.js:12`）、`applyTheme`（`:51-56`）、`applyLang`（`:66-69`）；`refreshOverview()` 并行取总览与设置，成功后把 `settings.theme` / `settings.lang` 合流进 store（`:91-102`）；应用挂载时调一次（`App.vue:105`），详情页在总览为空时也会等它（`DetailView.vue:24`）——分区挂载时设置一定已经读到了。
- 已有的自适应卡片网格：`.ent-grid` = `repeat(auto-fill, minmax(280px, 1fr))`（`styles.css:545`，`DomainsSection.vue:471`）。按视口宽度折行的先例：`@media (max-width: 860px)`（`styles.css:359`）、`(max-width: 900px)`（`:735`）。
- `engine/gui/src` 内没有任何 `.mod-*` 类、`.chip.info`、`id="modules"`、`moduleLayout` 字样（grep 为空），无命名冲突。

**WinUI 客户端**

- 详情页是「登记表生成分区列」：`DetailSectionRegistry.Items` 堆叠次序 = 登记次序（`engine/gui-winui/Views/Sections/DetailSectionRegistry.cs:71-82`），现有次序 pipeline → domains → ops → activate → history → docs；分区契约「只拿总览行、不拿页面 VM；分区之间零引用、零共享可变状态；自己取数、自己管四态、自己发消息」（`:16-18`）；登记新分区的四条随动清单在 `:5-10`。分区本来就直接用 `Services.Api`（`HistorySection.xaml.cs:83`、`PipelineBarSection.xaml.cs:68`），壳服务的统一取用点是 `Services.Shell`（`Views/PageBase.cs:5-6`、`Infrastructure/Services.cs:8`）。
- 分区外壳 `SectionBox`（`Views/Controls/SectionBox.cs`）：`Prefix` 决定 `{Prefix}Section` / `{Prefix}Title` 两个 AutomationId（`:79-84`），标题行右侧有一个可选工具槽 `Tools`，类型是单个 `UIElement`（`:47-55`）；模板里它是标题行第二列（`Auto`）上的一个 `ContentControl`（`App.xaml:129-153`）。先例：领域视图在代码里建刷新钮并赋给 `Box.Tools`（`Views/Sections/DomainsSection.xaml.cs:69-76`）。状态面板 `StatePanel`：Loading / Empty / Failed 三态 + `{Prefix}State/StateText/StateSubText` 三个 Id（`Views/Controls/StatePanel.xaml.cs:57-87`）。
- `PipelineBarSection`：第一次拿到非空 row 时取一次、之后不重取（`Views/Sections/PipelineBarSection.xaml.cs:50-54`）；`HistorySection`：每次 `SetRow` 都重取、重取时 `_openIndex = -1`（`HistorySection.xaml.cs:65-69`、`:75`）。
- **历史区的行**：`ItemsRepeater` + `StackLayout`，行 = 系统 `Expander` + `DataTemplate`（`HistorySection.xaml:31-89`）；头行三列（时间 / 动作芯片 / 摘要），芯片是 `ContentControl ContentTemplate="{StaticResource ChipTemplate}"`（`:68-72`）；展开内容是带 Id 的 `TextBlock`（`:81-85`）；**同一时刻只开一行**靠 `Expanding` 事件 + `_openIndex` + `List.TryGetElement(previous)` 把上一行 `IsExpanded = false`（`HistorySection.xaml.cs:157-171`）；「展开更多」是 `QuietButtonStyle` 的钮（`HistorySection.xaml:92-99`）。驱动里有 `Expand` / `Collapse` 两个助手（`tools/smoke-ui/Program.cs:1837-1847`），`Expander` 走 ExpandCollapse 模式（`engine/gui-winui/README.md:202-203`）。
- 自适应等宽网格 `AdaptiveGridLayout` 是 `NonVirtualizingLayout` 子类（`Views/AdaptiveGridLayout.cs:12`，`MeasureOverride` 遍历全部子项 `:42-51`）：`MinItemWidth` / `ColumnSpacing` / `RowSpacing`（`:14-17`），列宽等分撑满、末行靠左、同一行的项等高。现有用法：项目卡 420/14/14（`Views/ProjectListPage.xaml:247`）、聚合根实体卡 280/8/8（`DomainsSection.xaml.cs:822-823`）。
- **窄窗折行的先例**：添加页的模式带——`AdaptiveTrigger` 在本壳从不激活，触发源是元素自身 `SizeChanged` + 外壳 `Window.SizeChanged`（Loaded / Unloaded 成对订阅），变更本体经 `DispatcherQueue.TryEnqueue` 推迟一拍，宽窄取元素自身 `ActualWidth`（`Views/AddProjectPage.xaml.cs:40-83`、`:119-126`）。
- 阶段点样式 `DotCompleteStyle / DotProgressStyle / DotPendingStyle` 是 `PipelineBarSection.xaml` 的局部资源（`:13-23`，`FontIcon` + `SymbolThemeFontFamily` + 三个画刷），代码侧按 key 从分区自己的 `Resources` 取（`PipelineBarSection.xaml.cs:99-103`）；别的分区拿不到。芯片样式在 `App.xaml`（`engine/gui-winui/App.xaml:34-66`），只有 ok / warn / fail / plain / strong 五种，没有强调色（蓝）芯片；芯片对象 `ChipVm` 按样式键解析成 `Style`（`ViewModels/ProjectListViewModel.cs:17-37`），所以芯片样式必须放在应用级。小号安静钮带选中态的先例：`TreeItemActiveStyle`（`Views/Controls/FileViewPane.xaml:18-22`，BasedOn `QuietButtonStyle`：次级底 + 强调色字）。
- `PipelineResult(string? Current, string? NextCommand, List<PipelineStage> Stages, string? Reason)`（`Infrastructure/EngineApi.Project.cs:45`），反序列化用 Web 缺省（camelCase，`EngineApi.cs:76`）。
- **设置相关的壳层**：`SettingsInfo` 是 11 个位置参数的 record（`EngineApi.cs:30-47`），带两个归一属性 `ThemeOrDark` / `LangOrAuto`；全仓只有两处 `new SettingsInfo(`（`Views/SettingsPage.xaml.cs:79`、`Views/OnboardingDialog.xaml.cs:68`），都是 11 个位置参数。`PutSettingsAsync(object patch)`（`EngineApi.cs:100-104`）把匿名对象按 Web 缺省序列化（`new { theme }` → `{"theme":…}`）。`ShellViewModel`：主题事实源 `CurrentTheme`（`ViewModels/ShellViewModel.cs:29`）、事件 `ThemeChanged`（`:23`）、`ApplyThemeLocal`（`:90-94`）、`SetThemeAsync` = 先应用再落库且**落盘失败只记日志**（`:107-124`）、`NoteSettings`（`:100-104`）、启动时按服务端设置应用语言与主题（`:70-87`）。设置页：样式风格节（`Views/SettingsPage.xaml:106-158`）、语言节（`:160-186`），选项卡是 `Button` + `ChoiceCardButtonStyle` / `ChoiceCardSelectedStyle` 两式切换（`App.xaml:239-250`；`SettingsPage.xaml.cs:208-210`）；页面订阅 `Shell.ThemeChanged` 让选中态跟着导航条的主题钮变（`:20-25`）；主题保存在 `:181-192`、语言保存在 `:218-232`。
- 详情页刷新链路：分区写操作 → `RequestRefresh` → 重拉 `/api/overview` → `ApplyRow` → 各分区 `SetRow`（`Views/ProjectDetailPage.xaml.cs:244-254`、`:276-325`）。
- `AutomationProperties.ItemStatus` 是 WinUI 实有的附加属性（WinAppSDK 包 `microsoft.windowsappsdk.winui/1.8.260803003` 的 `metadata/Microsoft.UI.Xaml.xml` 里有 `P:Microsoft.UI.Xaml.Automation.AutomationProperties.ItemStatus` 与 `ItemStatusProperty`，本机 nuget 缓存实查）；冒烟驱动用的 FlaUI 5.0.0 能读它（`tools/smoke-ui/SmokeUi.csproj` 钉 5.0.0；`flaui.core/5.0.0/lib/net48/FlaUI.Core.xml` 有 `P:FlaUI.Core.AutomationElements.AutomationElement.ItemStatus`）。仓内此前没有用过它——主题 / 语言两组选项卡的选中态因此一直断言不了。按钮的选中态是换 Style（`:208-210`），UIA 上没有任何可读信号，本轮要断言「两处同步」，所以给三态选择钮加这一条。

**串表与冒烟工具的硬约束（影响键名与流程）**

- `check-res-keys.mjs` 十四条规定则里，与本轮直接相关的几条：R3 占位符集合 zh = en 且序号从 1 连续（`engine/gui-winui/tools/check-res-keys.mjs:78-91`）；R4 en 值不得含 CJK / 全角标点（`:93-100`）；R5 每键 zh 值必须能在 `engine/gui/src/lang/zh-CN.mjs` 的值集合里找到，否则要进 `ZH_NATIVE_ONLY`（`:114-124`、`:211-217`）；R6 en 值必须等于「zh 同值的任一 Vue 键」的 en 值（`:218-223`）；R7/R8 引用完备 + 零死键（`:302-330`）；R9 `.cs` 注释外、非 `Log(` 调用的行里出现中文字面量且行尾没有 `// i18n-ignore: 理由` 直接失败（`:332-346`；判定范围是 CJK 与全角标点 `:95-96`，「 · 」和空格不在内）；R14 en 值不得含五个禁用写法（Deactivated / inactive / activation area / Reactivate / Off，`:357-363`）。→ 做法：**Vue 字典先入，WinUI 串表逐字同值**，零白名单。
- 键前缀白名单 `KEY_PREFIX` 不含 `Modules`（`check-res-keys.mjs:305`）：新前缀要么加进这个正则，要么只能经 `S("…")` 字面引用（三元 / 位置参数里的裸键字面量不被 R7/R8 识别，`:314`）。`PageSettings` 已在白名单里。
- 元素级冒烟：每行一个 `[ok]/[FAIL]`，`Row` 类聚子条件（`tools/smoke-ui/Program.cs:1394-1415`）；各期有自己的行表与 `--pNonly` 开关（开关 `:1248-1253`；行表如 `P5Rows` `:5726`、`P6Rows` `:8134-8141`；段函数 `RunP6Segments` `:8164-8199`；`RunAssertions` 的 only 分发 `:391-414`；`Main` 预写设置 `:255-263`）；流水线夹具经 `PUT doc` 改写 F2 的 `profiles/smoke-wiz/workspace/INDEX.md`（`:2243-2248`，`SetIndexStatus` `:2334-2335`）；锚点胶囊期望清单写死在两处（`:2116-2119`、`:8667`）；「引擎不可用四步」= 复制 engine-root → PUT 指过去 → 删副本 → 再 PUT 一次设置（`:3089-3100`、`:3905-3921`）；窗口加高的两个先例 `TallWindowForL1`（`:4349-4367`）、`TallWindowForP5`（`:5810-5825`，逻辑尺寸 × `DpiAware.SystemScale` `:357-362`，请求超屏时 OS 按屏幕工作区钳高）；把元素滚进视口的助手 `TryScrollIntoView`（`:4646-4650`）；已实体化但被视口裁掉的元素 UIA 矩形退化成 0×0（`:1627` 的注释）；`ItemsRepeater` 的行按视口实体化、UIA 树里只有滚到附近的十几行（`engine/gui-winui/README.md:207-208`——`HistorySection.xaml:11-12` 注释里「实际不虚拟化」的说法与它相反，以实证为准）。
- en 泄漏扫描（P6-B11）扫本进程全部顶层窗口，按 AutomationId 豁免数据元素（连子树，`Program.cs:8958-8993`、`:8995-9017`）；流水线条那三个 Id 的豁免理由写的是「服务端恒中文」（`:8966-8967`）——W-1 修掉以后这句理由过时，豁免本身仍然成立（阶段名、命令是数据）。
- tooltip（`ToolTipService`）不经 UIA HelpText 暴露，悬停提示冒烟断言不了（`engine/gui-winui/README.md:208-209`）。

**走查脚本赖以成立的几个机制**（v1.3 用一次性探针实跑，v1.4 复跑并补了两条；都是隔离临时实例 + 无头 Edge，隔离做法同 D-PM-10 硬要求 3–4）

- ① `node server.js --port 0` 的启动日志打的是命令行里的数字，即 `http://127.0.0.1:0/`（`server.js:727`）——真实端口要按子进程 PID 查 `netstat -ano -p TCP` 的 `LISTENING` 行；② `GET /api/settings` 的 `effectiveRoot` / `ok` 在响应的 `settings` 对象里（`server.js:84-100`；外层 `ok` 只是请求成功）；③ **页面目标按类型取**：全新 profile 下 Edge 仍自带若干扩展的后台页与服务工作线程，`type === 'page'` 的目标恰一个——本机今天实跑是 `edge://newtab/`（另一次是它跳转后的 `https://ntp.msn.cn/edge/ntp?…`），v1.3 记的 `about:blank` 这次没出现，脚本不要再按它选；④ DevTools 协议 `Fetch` 域在响应阶段拦 `/pipeline`：拖住、删 `result` 里的键、`fulfillRequest` 回 503 三种都生效（v1.3）；`Fetch.failRequest` 让页面拿到的是 `TypeError: Failed to fetch`，不是 `{ok:false}` 短句；`Fetch.getResponseBody` 返回的体是 base64；⑤ **`Fetch` 域在请求阶段拦 `PUT /api/settings`**（`patterns: [{ urlPattern: '*/api/settings', requestStage: 'Request' }]`，`request.method === 'PUT'` 的 `fulfillRequest` 回 500、其余 `continueRequest`）：页面拿到 `500 {"ok":false,"error":"…"}`，同一次启用期间 GET 照常放行，`Fetch.disable` 后一切如常（v1.4）；⑥ **`Emulation.setDeviceMetricsOverride`**：宽度设 700 后 `window.innerWidth` = 700、`matchMedia('(max-width: 720px)').matches` = true、按该媒体查询写的样式即时生效；设 721 与 `clearDeviceMetricsOverride` 后都回到原值（v1.4）；⑦ `--window-size=1440,900` 的无头窗口 `window.innerWidth` 实测 **1414**（v1.4）；⑧ `Browser.close` 后 Edge 正常退出（退出码 0）、无残留子进程，profile 目录随后可删；实例 `child.kill()` 后监听端口即消失（Node 在被信号结束时 `exitCode` 仍是 null、`signalCode` 是 `SIGTERM`，判断退出别只看 `exitCode`）。

**定稿时补考古（v1.3；影响 D-PM-5、D-PM-10）**

- **总览重拉失败时页面不向下下发**：WinUI `RefreshLoopAsync` 里 overview 抛错 → 只发页面消息条就返回，不走 `ApplyRow`（`ProjectDetailPage.xaml.cs:303-310`）；Vue `refreshOverview()` 是 `Promise.all` 一损俱损（`store.js:91-93`），`store.projects` 不换、行对象身份不变。所以引擎不可用时**分区不会被重取**；「刷新失败且已有内容 → 分区自己发 `LoadFailed`」只在「总览成功、`/pipeline` 失败」时可达。
- **`PUT /api/settings` 对不存在的引擎根直接 400**「引擎位置校验失败：路径不存在或非目录：…（E-ROOT-1）」（`server.js:368-371`）——「把 `engineRoot` 指到坏路径 → 503」走不通。引擎不可用只能用冒烟的四步。
- **进详情页时引擎不可用 = 页级失败态**：详情页首载的 overview 失败 → `DetailState.Fail`（`ProjectDetailPage.xaml.cs:203-211`），分区拿不到总览行、根本不出现。
- **项目目录被移走**：`readActivation` 读不到不抛（`engine/cli/lib/core.js:165-181`）；实测 `/api/overview` 200（行带 `error`）、`/pipeline` 200 `reason: no-index`——模块区会静默换成「读不到」一行，不是失败态。
- **未激活的项目读不到 profile 的 INDEX**：流水线路由只在激活态（`act.settingsActive`）下才把 `profiles/<name>/workspace/INDEX.md` 列为候选（`server.js:568-576`）。夹具必须经向导带栈孵化（已激活），或把 INDEX 放在仓根 `workspace/`。
- **上游主题资源实值**（WinAppSDK 1.8 线，microsoft-ui-xaml 分支 `winui3/release/1.8-stable` 的 `src/controls/dev/CommonStyles/Common_themeresources_any.xaml`，v1.3 下载后 grep，v1.4 定稿收尾时重新下载逐行复核）：`DividerStrokeColorDefault` / `ControlStrokeColorDefault` 是 6%–8% 的描边（Light `:248` / `:234`，Dark `:52` / `:38`），当「未开始」空格的描边几乎看不见；`ControlStrongStrokeColorDefault` 是 Light `#72000000` / Dark `#8BFFFFFF`（`:243` / `:47`）。`SystemFillColorAttentionBackground` 在 Light 是中性浅灰 `#80F6F6F6`（`:273`）、Dark 近透明 `#08FFFFFF`（`:77`）——「进行中」芯片的蓝只来自字色 `AccentTextFillColorPrimaryBrush`（`:89` / `:285`）。这些画刷键在构建产物 `Microsoft.UI.Xaml.Controls.pri` 里扫描命中——**PRI 来自 `microsoft.windowsappsdk.winui/1.8.260803003`**（`engine/gui-winui/packages.lock.json:31`；`EngineGuiWinUI.csproj:43` 钉的是元包 `Microsoft.WindowsAppSDK` 1.8.260921001，不是 PRI 的直接出处；Gate 1 I-1 更正）。

### 1.3 入口默认假设复核

| 入口假设 | 复核结果 | 结论 |
|---------|---------|------|
| 模块来源 = INDEX frontmatter 的 `modules` 节，与 `pipeline.js` 同源；`pipeline` 节的条目不算 | `pipeline.js:94` 只读 `data.modules`；schema 把 `pipeline` 节定义为人类阅读导航（`engine/01-pipeline-definition.md:52-53`） | 成立 |
| 后端在 `GET /api/projects/:id/pipeline` 返回里追加字段，不另开端点 | 同上；另有「WinUI 壳复用老服务」这条考古发现（`ServerHost.cs:43-50`），追加字段比新端点多一个好处（见 D-PM-4） | 成立，理由加强 |
| 双语成对并过 `check-res-keys` | 成立；补两条入口没提的约束（R5 逐字对账、`KEY_PREFIX` 白名单） | 成立，附约束 |
| `/visualize` 对话内嵌不可用，候选做成独立自包含网页 | `/visualize` 是 Cursor 对话内嵌形态，本环境无该宿主 | 成立：落 `mockups/index.html`（实位效果，主）与 `01-candidates.html`（补充） |
| （v1.4）设置项的服务端校验照 `server.js` 现有按键白名单的写法，非法值回 400 与直白短句 | 写法可以照（逐键 `in body` → 校验 → 400）；但现有五句短句都取自 `engine/cli/lib/lang/*.js` 的 `srv.settings.*` 键，而本轮纪律不得动 `engine/cli`——新短句只能落在 `engine/gui` 自己这边（D-PM-13） | 写法成立，短句出处有一处偏离惯例，已写明并请用户知悉 |

## 2. 决策

> 编号沿用 v1.3（D-PM-1…D-PM-11 不变，便于对照 [Gate 1 报告](01-gate1-report.md)）；本版新增的两条决策编为 D-PM-12、D-PM-13，按阅读次序排在 D-PM-6 之后。每条里的「共用」指三种形态共同遵守的规则；形态各自的规格在 D-PM-7 / D-PM-8。

### D-PM-1 数据来源 = 流水线条在读的同一份 INDEX，只取 `modules` 节

- **决策**：模块清单取自 `GET /api/projects/:id/pipeline` 已经在读的那份 INDEX（仓根 `workspace/INDEX.md`，回退激活 profile 的 `workspace.index`），只读 `modules` 节；`pipeline` 节与 `reference` 节不参与。每个模块展示 `name`，`domain` 作次级标注（有才显示，原样显示不映射——状态看板的条目不放域标注，见 D-PM-9）。
- **理由**：不引入第二份数据源 = 不出现第二种口径；`pipeline` 节是文档导航，条目形状与模块无关。
- **备选**：从 `index-board` 端点取整份原始条目、在客户端判定——否决：判定逻辑要在两个客户端各写一遍，必然漂移。
- **影响面**：`engine/gui/lib/pipeline.js` 新增一个纯函数；`server.js` 的 pipeline 路由返回值随之多两个字段（D-PM-4）。

### D-PM-2 完成口径 = 五段三路规则，逐条对齐现有流水线条

模块的每一段先按现有规则单独判，再把五段结果走同一条三路规则得到模块三态。`status` 取值沿用现有那组：`complete` / `in_progress` / `pending`（界面词：已完成 / 进行中 / 未开始）。

| 模块级判定 | 对应的现有实现 | 备注 |
|-----------|---------------|------|
| 设计段 = requirement + api + interaction 三 key 合并判 | `STAGE_MAP` design（`pipeline.js:15`） | 与流水线条同一段定义 |
| 模块没声明的 key 不参与 | `if (!(k in stages)) continue`（`:57`）；门同（`:74`） | 段内一个 key 都没有 → 该段「不计」 |
| n/a 族六种写法不参与 | `normStatus` → null → 跳过（`:39`、`:59`、`:76`） | 与「不计」同一结果 |
| 段内全部 complete → 该段已完成；全部 pending → 未开始；混合 → 进行中 | `:63-66`、`:79-82` | 唯一差别：一个参与者都没有时，现有实现给 pending，模块级给「不计」（null）——否则分不清「没声明」与「没开始」 |
| 门禁 fail、pending、todo 一律按未开始 | `normStatus` 的兜底分支（`:42`） | 沿用现有口径；用户确认按此默认（§3 Q3） |
| 模块 = 五段再走一遍三路规则：全 complete → 已完成；全 pending → 未开始；其余 → 进行中 | 同 `:64-66` 的函数语义 | 进行中 =「有段在跑」或「做了一部分还没做完」 |
| 模块一个计入段都没有 → 未开始 | 沿「空集 → pending」（`:63`、`:79`） | 用户确认按此默认（§3 Q2）：列入清单与汇总，不出「x/y 段完成」 |

- **对齐的机械保证**：项目级某段状态 ≡ 各模块该段状态（忽略不计）按同一条三路规则再聚合一次（空集按未开始）。v1.3 用原型函数对真实 `parsePipeline` 做了对拍（随机模块集 300 组 × 4 轮，0 mismatch）；v1.4 又用真实解析器 + 原型复跑了四份固定夹具（F-PM6 / F-PM6D / F-PM12 / F-PM12b），次序、汇总、看板三列条数逐项等于 D-PM-10 写的期望；v1.5 用真实 `pipeline.js` 的内部函数（`STAGE_MAP` / `normStatus` / `aggregateStageKeys` / `aggregateGate`）+ 模块级规则原型复跑了六份（加 F-PM1 / F-PM8），并多算了折叠后的三列可见数与列里的说明句（F-PM8 的三列据此更正为 3 / 3 / 2，Gate 1 第二轮 I2-1）。第二段把它写成常驻单测（D-PM-10 V8）。
- **示例**（规则实跑结果，非手工编排）：`auth` 五段全完 → 已完成 5/5；`order-entry` 后端 in_progress → 进行中 2/5；`reports` 只有 api 是 partial → 进行中 0/5；`settings` 全 todo → 未开始 0/5；`import-slice` 只声明了 requirement（complete）、两门 n/a → 已完成 1/1；`read-model` 没声明 backend/frontend、gate1 为 warn → 进行中 2/3。
- **备选**：(a) 用 `validation` 段判完成——否决：它只是 Gate 2 的执行记录，也不在五段内；(b) 加第四态「未通过」——否决：等于改现有归一，超出「同口径」的定案（Q3）。
- **影响面**：`aggregateStageKeys` / `aggregateGate` / `normStatus` 函数体一行不动；`parsePipeline` 既有四个字段的取值不变（`stages[].title` 的语言行为见 D-PM-4）。

### D-PM-3 降级：无 INDEX、坏 YAML、空 modules 各有一句人话，请求失败与老服务端另算

| 情况 | 服务端 | 功能模块区显示（三种形态相同） |
|------|--------|---------------|
| 无 INDEX（`reason: no-index`）、坏 YAML（`reason: bad-yaml`） | `modules: []`，`reason` 照旧 | 分区标题 + 标题行切换照常，正文一行灰字「读不到功能模块：{原因}」，{原因} = 流水线条那同一句（`gui.pipeline.noIndex` / `gui.pipeline.badYaml`） |
| `modules` 节为空、为 null、条目都不是对象（`reason: no-modules`） | `modules: []` | 标题行照常 + 空态一行「还没有登记功能模块（INDEX 的 modules 节为空；/design 推进后写入）」 |
| 请求失败（引擎不可用 503、项目不存在 404、超时） | — | 首次加载失败：标题行 + 就地出错态，不弹消息条。Vue 文案「读取功能模块失败：{服务端短句}」；WinUI 按 `FailureText.Panel` 的口径（引擎不可用时主文本「引擎不可用」+ 副文本服务端短句，见 D-PM-8）。注意：进详情页时引擎就不可用的话，页面先进页级失败态、分区不出现（§1.2） |
| 响应里没有 `modules` 字段（连着老服务端） | — | 整个分区不显示（D-PM-5） |

- **理由**：复用现有 `reason` 三值，不加枚举；五种坏输入（`modules: []`、`modules:` null、条目是标量、坏 YAML、无 frontmatter）分别落到 `no-modules` ×3、`bad-yaml`、`no-index`（`engine/gui/test/pipeline.test.js:58-61`、`improvements.test.js` 的 `parsePipeline('---\nmodules: [未闭合')`——那句测试输入没有闭合栏，D-PM-10 的坏索引夹具多写了一行 `---`，两种输入实跑都是 `bad-yaml`）。空态「分区在、一句话」是两端分区惯例（`HistorySection.vue:43-44`、`HistorySection.xaml.cs:85-89`），整区隐藏会让人以为功能没了。
- **备选**：无 INDEX / 坏 YAML 时整区隐藏（反正流水线条那行已解释）——否决：同一页里一个分区因数据缺失而消失，下次找不到时无从判断是缺陷还是数据问题。
- **影响面**：新增文案键 3 个（`unreadable` / `empty` / `loadFailed`）。

### D-PM-4 接口契约：`GET /api/projects/:id/pipeline` 的 result 追加 `modules` 与 `moduleSummary`（只增不改）

- **决策**：不另开端点。`result` 在既有四字段之后追加：

| 字段 | 类型 | 取值 / 说明 |
|------|------|-------------|
| `modules` | `ModuleState[]` | 顺序 = INDEX 声明次序（排序是展示层的事，D-PM-6）；降级时是 `[]` |
| `moduleSummary` | `{ total, complete, inProgress, pending }` | 四个整数，`total` = `modules.length`；降级时四个都是 0——两处降级的提前返回（`pipeline.js:90`、`:93`）也要带上这两个字段 |

`ModuleState`：

| 字段 | 类型 | 取值 / 说明 |
|------|------|-------------|
| `name` | `string \| null` | `modules[].name`；没写、不是字符串或是空串 → null（界面显示「（未命名）」） |
| `domain` | `string \| null` | `modules[].domain`，原样透传，不校验不映射；没写或不是字符串 → null |
| `status` | `string` | `complete` \| `in_progress` \| `pending`（D-PM-2） |
| `counted` | `number` | 计入的段数（`stages[].status` 非 null 的个数） |
| `done` | `number` | 其中已完成的段数 |
| `stages` | `ModuleStage[5]` | 固定五项，`id` 与顶层 `stages[].id` 同组同序（design / gate1 / backend / frontend / gate2） |

`ModuleStage`：`{ id: string, status: string | null }`，比段状态多一个取值 **`null` = 不计（未声明或 n/a 族）**。段标题不重复下发——客户端按 `id` 到同一次响应的顶层 `stages[].title` 取（标题是服务端文案，客户端不重造，`PipelineBarSection.xaml.cs:2` 同一条纪律）。`counted` / `done` / `moduleSummary` 都是可由 `stages` 推出的数，仍由服务端算好下发：两个客户端只排版、不各自计数，数字不会两端不一样。

- **`stages[].title` 的语言行为（Gate 1 W-1，选修法 a）**：按 `engine/design/engine-gui-winui-native/15-design-p6.md:825` 登记的修法，`STAGE_MAP` 里三处 `title: t('srv.pipeline.stage…')`（`pipeline.js:15`、`:17`、`:18`）不在模块加载期求值，改成在 `parsePipeline` 生成行的地方（`:96-99`）按段取标题；`Gate 1` / `Gate 2` 两个字面量不动。效果：每次请求按服务端**当时**的语言给标题。

| 段 id | zh 取值（不变） | en 取值（原来是中文，本版起是它） |
|------|----------------|-------------------|
| design | `设计 D0-D4` | `Design D0-D4` |
| gate1 | `Gate 1` | `Gate 1` |
| backend | `后端 B1-B7` | `Backend B1-B7` |
| frontend | `前端 F1-F4` | `Frontend F1-F4` |
| gate2 | `Gate 2` | `Gate 2` |

  取值来源 `engine/cli/lib/lang/zh-CN.js:346-348` 与 `en.js:346-348`（`srv.pipeline.stageDesign` / `stageBackend` / `stageFrontend`）。测试进程不调 `initLang` 时缺省 zh，所以 `pipeline.test.js` / `improvements.test.js` 的既有断言不受影响（它们只断言 `current`、`reason` 与按 id 找的 `status`，不断言标题；`engine/gui/test/*.js` 内 grep「设计 D0-D4」等字样为空）。
- **完整示例**（`demo-app`，六模块；段数组写成单行省篇幅，实际是 2 空格缩进 JSON，`server.js:118`）：

```json
{
  "ok": true,
  "result": {
    "current": "design",
    "nextCommand": "/design",
    "stages": [
      { "id": "design", "title": "设计 D0-D4", "status": "in_progress", "command": "/design" },
      { "id": "gate1", "title": "Gate 1", "status": "in_progress", "command": "/validate" },
      { "id": "backend", "title": "后端 B1-B7", "status": "in_progress", "command": "/feature" },
      { "id": "frontend", "title": "前端 F1-F4", "status": "in_progress", "command": "/feature" },
      { "id": "gate2", "title": "Gate 2", "status": "in_progress", "command": "/validate" }
    ],
    "reason": null,
    "modules": [
      { "name": "auth", "domain": "core", "status": "complete", "counted": 5, "done": 5,
        "stages": [ { "id": "design", "status": "complete" }, { "id": "gate1", "status": "complete" }, { "id": "backend", "status": "complete" }, { "id": "frontend", "status": "complete" }, { "id": "gate2", "status": "complete" } ] },
      { "name": "order-entry", "domain": "core", "status": "in_progress", "counted": 5, "done": 2,
        "stages": [ { "id": "design", "status": "complete" }, { "id": "gate1", "status": "complete" }, { "id": "backend", "status": "in_progress" }, { "id": "frontend", "status": "pending" }, { "id": "gate2", "status": "pending" } ] },
      { "name": "reports", "domain": "supporting", "status": "in_progress", "counted": 5, "done": 0,
        "stages": [ { "id": "design", "status": "in_progress" }, { "id": "gate1", "status": "pending" }, { "id": "backend", "status": "pending" }, { "id": "frontend", "status": "pending" }, { "id": "gate2", "status": "pending" } ] },
      { "name": "settings", "domain": "supporting", "status": "pending", "counted": 5, "done": 0,
        "stages": [ { "id": "design", "status": "pending" }, { "id": "gate1", "status": "pending" }, { "id": "backend", "status": "pending" }, { "id": "frontend", "status": "pending" }, { "id": "gate2", "status": "pending" } ] },
      { "name": "import-slice", "domain": "generic", "status": "complete", "counted": 1, "done": 1,
        "stages": [ { "id": "design", "status": "complete" }, { "id": "gate1", "status": null }, { "id": "backend", "status": null }, { "id": "frontend", "status": null }, { "id": "gate2", "status": null } ] },
      { "name": "read-model", "domain": "core", "status": "in_progress", "counted": 3, "done": 2,
        "stages": [ { "id": "design", "status": "complete" }, { "id": "gate1", "status": "in_progress" }, { "id": "backend", "status": null }, { "id": "frontend", "status": null }, { "id": "gate2", "status": "complete" } ] }
    ],
    "moduleSummary": { "total": 6, "complete": 2, "inProgress": 3, "pending": 1 }
  }
}
```

- **理由**：(1) 两个分区读同一份文件，端点合一 = 一次语义、一处判定；(2) 只增字段，老消费者不受影响（Vue 现在只读 `stages/current/nextCommand/reason`，`PipelineBar.vue:14`、`:39`；WinUI `PipelineResult` 四字段）；(3) WinUI 壳会复用端口上已有的服务（`ServerHost.cs:43-50`），「新壳 + 老服务」是真实组合——追加字段时老服务照常 200，只是没新字段；换成新端点，老服务直接 404。(4) W-1 修法只动 `pipeline.js` 一个文件、不新增字典键，是登记在册、用户已批准的改法。
- **备选**：新端点 `GET /api/projects/:id/modules`——否决，理由即上面第 (3) 条；且 WinUI 侧要多一个 API 方法。W-1 的另一条路（不修，en 下混排并登记）——用户未选；而且不修的话 en 泄漏扫描（`Program.cs` 的 P6-B11）会被新分区打红：模块卡 / 行的可读名里带阶段标题，夹具模块名全是 ASCII，命中只可能来自中文标题。
- **WinUI 怎么扩**（`EngineApi.Project.cs`，后来者只加不改 `:2-3`）：`PipelineResult` 末尾追加两个可空参数 `List<ModuleState>? Modules`、`ModuleSummary? ModuleSummary`（JSON 缺字段 → null）；新增 `ModuleState(string? Name, string? Domain, string Status, int Counted, int Done, List<ModuleStage> Stages)`、`ModuleStage(string Id, string? Status)`、`ModuleSummary(int Total, int Complete, int InProgress, int Pending)`。消费端按文件头约定做可空防御（`:19-20`）。`PipelineBarSection` 不读新字段，不动；它显示的标题从此跟语言走（D-PM-11）。
- **Vue 怎么取**：新组件自己 `api('GET', /api/projects/:id/pipeline)`（`api.js` 对非 2xx / `ok:false` 统一抛错，`engine/gui/src/api.js:2-11`），读 `result.modules` / `result.moduleSummary` / `result.stages`（标题）/ `result.reason`。
- **影响面**：`POST /api/projects/wizard` 响应里的 `pipeline` 对象同步多出这两个字段（同一函数，`server.js:549-551`），现有界面不读它、测试只读 `current`，无影响。

### D-PM-5 新分区自己取数、随总览刷新重取；连着老服务端时整区收起

- **决策**：
  1. 新分区各取各的数（Vue `onMounted` 一次；WinUI 第一次拿到非空 row 时一次），`PipelineBar.vue` 与 `PipelineBarSection` 一行不动。
  2. 之后每次总览刷新都重取、内容静默换新：Vue `watch(() => props.project)`（`refreshOverview()` 整体替换 `store.projects`，`store.js:93`，行对象身份必变）；WinUI 每次 `SetRow`（非空 row 即重取，`HistorySection.xaml.cs:65-69` 同款）。重取成功后：「展开全部」的状态保持；清单表里展开着的行收起（行可能换位，历史区同款，`HistorySection.xaml.cs:75`）。反过来，形态切换与点「展开全部」都不动展开着的行——前 10 行的行号不变，切走再切回、点开全部之后，原先展开的那一行仍展开（D-PM-6；Gate 1 第二轮 I2-4）。
  3. 重取失败且已有内容：内容不动，发一条错误消息（Vue `setMsg`；WinUI `_host.ShowMsg(Error)`，消息里的短句取 `FailureText.Short`）；还没有内容（首次取数）就进出错态（D-PM-3）。**这条分支只在「总览成功、`/pipeline` 失败」时可达**——总览自己失败时页面不向下下发（§1.2），真实服务上没有确定的构造；覆盖口径见 D-PM-10。
  4. 取到的 `result.modules` 不是数组（老服务端）→ 分区不渲染（Vue 根元素 `v-if`；WinUI `Visibility = Collapsed`）。
  5. **形态切换不重取**：切换显示形态只用分区手里已有的数据重排，不发请求（两端的走查 / 冒烟各有一条「`/pipeline` 请求次数不变」的断言）。
- **理由**：WinUI 分区契约本来就要求分区之间零共享状态（`DetailSectionRegistry.cs:16-18`），Vue 照做 = 两端同构、现有组件零风险。随总览重取是因为 INDEX 由客户端之外的命令（`/design` 等）改写，「刷新总览」不带上它就是陈旧面——这正是 engine-gui-refresh 那轮修过的同类问题（`engine/design/engine-gui-refresh/00-decisions.md:11-15`）。老服务端不是故障而是版本错配，收起比挂一行「读取失败」诚实。形态是纯展示偏好，数据与它无关。
- **备选**：(a) `DetailView` 提升取数、把 `pipe` 同时传给两个分区——否决：要改 `PipelineBar.vue` 的数据流；(b) 版本错配时显示「服务版本较旧」提示——否决：多一条文案，且用户无从下手（被复用的服务可能来自另一个客户端实例）；(c) 切形态时重取一次——否决：多一次请求换不来任何新信息，还会让「展开全部」被重置。
- **影响面**：每次总览刷新多一次本机 GET（读一个小文件并解析，毫秒级）。

### D-PM-6 排序与折叠：按状态优先，超过 10 个折叠（三种形态同一条规则）

- **决策**：
  1. 排序在客户端做：进行中 → 未开始 → 已完成；同状态内保持 INDEX 声明次序。得到一个排好序的清单（下文叫「排序列表」）。汇总行里的三个计数与它对应；状态看板的三列就是按这个次序把排序列表按状态切开（D-PM-9）。
  2. 模块数 > 10 时只显示排序列表的**前 10 个** + 一个「展开全部（共 N 个）」按钮；点开后全部显示、按钮消失（没有「收起」）；重进分区回到折叠；页内刷新不改变展开状态；点「展开全部」与切换形态都不动展开着的行（D-PM-5）。≤ 10 个不出按钮。三种形态下「前 10 个」都是排序列表的前 10 项：清单表 = 前 10 行；进度卡片 = 前 10 张卡；状态看板 = 前 10 个条目按列分布（进行中列排满才轮到未开始列，所以折叠时排在后面的列常常被截空），**列头计数永远是该状态的真实数**，与是否折叠无关。
  3. **看板每列下面的说明句**（Gate 1 第二轮 W2-3，用户定案）：分三种情况，只出其中一句——① 该状态真实个数为 0（这一列真的是空的）→ 空列句（`colEmptyInProgress` / `colEmptyPending` / `colEmptyComplete`）；② 真实个数 > 0、但被折叠截成 0 条可见 → **「还有 N 个已折叠」**（新键 `colFolded`，N = 该状态的真实个数——此时也正好是被折叠的个数），与列头的真实计数对得上；③ 有可见条目（不管这一列有没有被折叠掉一部分）→ 不出说明句。不再出现「列头写着真实计数、下面却写『还没有…的模块』」这种自相矛盾。
- **理由**：用户最关心「哪些在跑、哪些还没动」，已完成是结果不是待办；折叠把分区占的高度封在约 10 个模块（卡片 3–4 排、清单 10 行、看板最高一列 10 条以内），下方分区不会被一个几十模块的项目顶到很深。不做分区内滚动条（WinUI 布局约定：整页只有一个滚动容器，`ProjectDetailPage.xaml:13`）。说明句分三种情况是因为：空列句说的是「这里是没有，不是坏了」，被折叠截空的列并不是没有，v1.4 那种写法会让用户读到「已完成 0 个」——正是下面备选里想避免的误解。
- **备选**：INDEX 声明次序（稳定、便于和文件对照，但待办模块会沉底——用户未选）；按名称字母序——否决，对标识符没有意义；看板列头只数可见条目——否决：折叠时用户会以为「已完成 0 个」；被折叠截空的列留空不写——否决（Gate 1 v2 报告给过这个选项）：列头有计数、下面一片空白，像渲染坏了。
- **影响面**：两端各一个排序函数；一个展开状态；两个文案键（`showAll`、`colFolded`）；两端看板列里各多一个说明句元素（Vue `.mod-col-folded`，WinUI 三个 `…Folded` TextBlock）。

### D-PM-12 设置项 `moduleLayout`：三种形态各一个取值，缺省进度卡片，全局一份

| 项 | 规定 |
|----|------|
| 键名 | `moduleLayout`——`settings.json` 里的键、`PUT /api/settings` 请求体里的键、`GET /api/settings` 响应 `settings` 对象里的键，三处同名 |
| 取值 | `cards`（B 进度卡片）/ `list`（A 清单表）/ `board`（C 状态看板）；区分大小写；只认这三个字符串 |
| 缺省 | `cards`。settings.json 里没有这个键、值不是三者之一、文件读不出来——都按 `cards` |
| 作用范围 | 全局一份，所有项目共用；与 `theme` / `lang` 同存 `~/.ai-project-engine/settings.json`，经同一个 `writeSettings` 保留式写入（`engine/gui/lib/engine.js:41-48`） |
| 两端入口 | ① 设置页里一组三选一，排在「样式风格」之后、「语言」之前；② 功能模块区标题行右侧的三态切换。两处读写同一个值，**互相同步**：在一处改，另一处的选中态立刻跟着变（页面没打开的话，下次打开就是新值） |
| 生效 | 保存成功后立即生效：当前已经打开的详情页就地换形态（不重取数据，「展开全部」与展开着的行都保持）；之后打开的详情页直接按新形态显示 |
| 失败 | 形态不变，两处的选中态都不变，给一条错误提示（文案 `gui.modules.layoutSaveFailed` / `Modules.LayoutSaveFailed`） |
| 持久化事实源 | 服务端。两端启动时把 `GET /api/settings` 的值读进各自的形态状态（Vue `store.moduleLayout`、WinUI `Shell.CurrentModuleLayout`）；之后**每次总览刷新、页面每次取到或保存设置时再合流一次**，所以另一端改过之后，这一边下一次刷新 / 取设置 / 打开设置页就跟上。落点（Gate 1 第二轮 I2-3 把两端写齐）：Vue 两处——`refreshOverview()`（总览刷新）与设置页的 `load()`（页面取设置，`SettingsView.vue:51-61`）；WinUI 一处——`Shell.NoteSettings(updated)`（`ShellViewModel.cs:100-104`），启动（`:75`）、首启向导完成（`:97`）、列表页刷新（`ProjectListViewModel.cs:263`）、详情页（`ProjectDetailPage.xaml.cs:233`）、设置页的加载与保存（`SettingsPage.xaml.cs:66`、`:138`、`:264`）本来就都调它。没有推送：另一端正在开着的页面要等它的下一次合流 |

- **理由**：键名用 `moduleLayout` 而不是 `moduleView`——仓里「view」指页面（Vue 的 `views/`、路由的 `route.view`），「怎么排」用 layout 不撞词；取值与界面上的叫法对得上（进度卡片 cards、清单 list、状态看板 board），冒烟里也能拿它当期望值。缺省 B 是用户的决定，也是 v1.3 已经定稿、走过一轮 Gate 的形态。全局而不是按项目：用户决定，且与主题、语言同一类偏好——同一个窗口里切项目不该变排版。保存次序选「先落库成功再换形态」而不是主题顶栏那种「先换再落库、失败只记日志」（`App.vue:68-73`、`ShellViewModel.cs:107-124`）：用户要求失败有提示，提示之后界面停在原形态才讲得通；本机一次 PUT 是毫秒级，「立即生效」不受影响。
- **备选**：每个项目一份（否决，用户决定全局）；不带设置项、三种形态同时显示（否决：一个区分区变三块，页面更长）；设置项按候选字母 A / B / C 取值（否决：字母对使用者没有含义，冒烟期望值也难读）。
- **影响面**：服务端两处（D-PM-13）；Vue `store.js`、`SettingsView.vue`、`ModulesSection.vue`；WinUI `EngineApi.cs`、`ShellViewModel.cs`、`SettingsPage.xaml(.cs)`、`ModulesSection.xaml(.cs)`；文案 13 键（D-PM-7 文案总表的后 13 行：`showAll`、显示形态五键、四句列说明、设置页三键）。

### D-PM-13 服务端：`PUT /api/settings` 加 `moduleLayout` 的校验，`engineInfo` 回读

- **决策**：照 `server.js:383-388`（theme）那段按键白名单的写法，在 `lang` 那段（`:395-400`）之后加一段：

```js
if ('moduleLayout' in body) {
  if (!engine.MODULE_LAYOUTS.includes(body.moduleLayout)) {
    return sendJson(res, 400, { ok: false, error: moduleLayoutInvalid() });
  }
  patch.moduleLayout = body.moduleLayout;
}
```

  `MODULE_LAYOUTS` 定义在 `engine/gui/lib/engine.js`（`['cards', 'list', 'board']` 三个字面量，随 `module.exports` 导出，`engine.js:109` 那一行多一个名字），`readSettings()` 的两个返回对象各加一行 `moduleLayout: MODULE_LAYOUTS.includes(data.moduleLayout) ? data.moduleLayout : 'cards'`（`:28-34` 与 `:36`；写法同 `lang` 那一行 `:32`）。`server.js` 的 `engineInfo()` 在 `base` 里加 `moduleLayout: settings.moduleLayout`（`server.js:84-91`）——没设置时 `readSettings()` 已经归一成 `cards`，回读永远是三个合法值之一。`writeSettings(patch)` 不用改：它本来就只盖传入的键（`engine.js:45`）。

- **400 短句的出处（与惯例的一处偏离，请用户知悉）**：现有五句校验短句都走 `t('srv.settings.…Invalid')`，字典在 `engine/cli/lib/lang/zh-CN.js:305-311` 与 `en.js` 同行；本轮纪律不得动 `engine/cli`，新键加不进去。所以这一句放在 `engine/gui/server.js` 自己这边，中英各一条、按 i18n 模块当前的语言取（`lang()` 已随 `engine/cli/lib/i18n.js:75` 导出，`server.js:20` 的解构多取一个名字）：

| 语言 | 短句（逐字） |
|------|-------------|
| zh-CN | `moduleLayout 须为 "cards"、"list" 或 "board"` |
| en | `moduleLayout must be "cards", "list", or "board"` |

  句式照 `srv.settings.themeInvalid`（`theme 须为 "dark" 或 "light"` / `theme must be "dark" or "light"`，`zh-CN.js:308` / `en.js:308`）。这句只在有人手写请求体传了非法值时才出现——两个客户端只发三个合法值，并且发之前先在本地比过。它是 `server.js` 里唯一一处不走 `srv.*` 字典的用户可见句；如果以后放开 `engine/cli`，首选改成 `t('srv.settings.moduleLayoutInvalid')`（一行替换）并把 `engine.js` 里的常量挪回字典旁。
- **连带的一处旧文案不改**：`srv.settings.someKeyRequired` 那句把可提交的键名逐个列了出来（「engineRoot/defaultParentDir/theme/onboarded/lang」，`zh-CN.js:311`），本轮加不了 `moduleLayout`（同一个纪律原因）。它只在提交空请求体时出现，如实登记在 D-PM-11 的「不做的事」。
- **测试**：D-PM-10 的 V12–V17（缺省回读、合法值、非法值 400、落盘、保留式写入、坏文件容错）。
- **理由**：校验放在服务端 = 两个客户端和任何别的调用方拿到同一道闸；归一放在 `readSettings()` = 手改坏的 settings.json 不会把怪值送进界面（与 `theme` / `lang` 的做法一致，`engine.js:31-32`）。
- **影响面**：`engine/gui/lib/engine.js`（常量 + `readSettings` 两行 + 导出）、`engine/gui/server.js`（`engineInfo` 一行、PUT 一段、常量与取句函数、import 多一个名字）。

### D-PM-7 Vue 客户端规格（三种形态，一个组件）

一个组件 `ModulesSection.vue` 装下三种形态：共用部分只写一次，形态只决定「有内容态」的正文长什么样。下面先写共用部分，再逐形态写。

#### 7.0 共用部分（三种形态共用，只写一次）

**落位与元信息**

- 新组件 `engine/gui/src/components/ModulesSection.vue`，props `{ project }`（同各分区）。
- `DetailView.vue` 改两处：`:12-13` 的 import 区加一行 `import ModulesSection from '../components/ModulesSection.vue';`；`:152` 的 `<PipelineBar :project="project" />` 之后、`:153` 的 `<DomainsSection :project="project" />` 之前加 `<ModulesSection :project="project" />`。`:106-112` 的 mini-nav 不动（不进锚点导航，§3 Q4）。
- 根元素 `<div v-if="!legacy" id="modules" class="detail-section" :data-layout="layout">`。`id="modules"` 沿 `#domains` / `#ops` / `#history` 的命名（`DomainsSection.vue:340`、`HistorySection.vue:41`）；`.detail-section` 是现有分区卡（`styles.css:231-234`）；**`data-layout` 是形态标识**（`cards` / `list` / `board`），走查脚本按它认当前形态。

**结构（参考模板——`id`、类名、`data-*`、`role` / `aria-*` / `title` 是走查脚本的依据，不可改；变量名可调）**

```vue
<div v-if="!legacy" id="modules" class="detail-section" :data-layout="layout">
  <div class="detail-head mod-head">
    <h3>{{ t('gui.modules.title') }}</h3>
    <span v-if="cards.length && summary" class="mod-summary">{{ t('gui.modules.summary', { n1: summary.total, n2: summary.complete, n3: summary.inProgress, n4: summary.pending }) }}</span>
    <span class="mod-head-gap" aria-hidden="true"></span>
    <div class="mod-switch" role="group" :aria-label="t('gui.modules.layoutLabel')">
      <button v-for="o in LAYOUTS" :key="o.v" type="button" class="ghost mini mod-switch-btn" :class="{ on: layout === o.v }" :aria-pressed="layout === o.v ? 'true' : 'false'" @click="setLayout(o.v)">{{ o.label() }}</button>
    </div>
  </div>
  <div v-if="!data && !failed" class="empty">{{ t('gui.common.loading') }}</div>
  <div v-else-if="failed" class="err-msg">{{ t('gui.modules.loadFailed', { n1: failed }) }}</div>
  <div v-else-if="!cards.length && (reason === null || reason === 'no-modules')" class="empty">{{ t('gui.modules.empty') }}</div>
  <div v-else-if="!cards.length" class="empty">{{ unreadableText() }}</div>
  <template v-else>
    <ul v-if="layout === 'cards'" class="mod-grid" role="list">
      <li v-for="m in visible" :key="m.index" class="mod-card">
        <div class="mod-card-top">
          <span class="mod-name" :title="m.name || undefined">{{ displayName(m) }}</span>
          <span class="chip" :class="chipClass(m.status)">{{ statusLabel(m.status) }}</span>
        </div>
        <span v-if="m.domain" class="mod-domain">{{ m.domain }}</span>
        <div class="mod-track" role="img" :aria-label="trackName(m)">
          <span v-for="s in m.stages" :key="s.id" class="mod-seg-cell" :class="cellClass(s.status)" :title="cellTitle(s)" aria-hidden="true"></span>
        </div>
        <span v-if="m.counted" class="mod-seg">{{ segCountText(m) }}</span>
        <span v-if="skipped(m)" class="mod-seg">{{ t('gui.modules.segSkipped', { n1: skipped(m) }) }}</span>
      </li>
    </ul>
    <div v-else-if="layout === 'list'" class="mod-list">
      <details v-for="m in visible" :key="m.index" class="mod-row" :open="openKey === m.index" @toggle="onToggle(m.index, $event)">
        <summary class="mod-row-head">
          <span class="mod-name" :title="m.name || undefined">{{ displayName(m) }}</span>
          <span v-if="m.domain" class="mod-domain">{{ m.domain }}</span>
          <span v-if="m.counted" class="mod-seg">{{ segCountText(m) }}</span>
          <span class="chip" :class="chipClass(m.status)">{{ statusLabel(m.status) }}</span>
        </summary>
        <div class="mod-detail">{{ detailLine(m) }}</div>
      </details>
    </div>
    <div v-else class="mod-board">
      <section v-for="col in boardCols" :key="col.status" class="mod-col" :data-status="col.status">
        <header class="mod-col-head">
          <h4 class="mod-col-title">{{ statusLabel(col.status) }}</h4>
          <span class="mod-col-count">{{ col.total }}</span>
        </header>
        <ul v-if="col.items.length" class="mod-tiles" role="list">
          <li v-for="m in col.items" :key="m.index" class="mod-tile">
            <span class="mod-name" :title="m.name || undefined">{{ displayName(m) }}</span>
            <span class="mod-tile-sub">
              <span v-if="m.counted" class="mod-dots" role="img" :aria-label="trackName(m)">
                <span v-for="s in countedStages(m)" :key="s.id" class="mod-dot" :class="cellClass(s.status)" aria-hidden="true"></span>
              </span>
              <span v-if="m.counted" class="mod-seg">{{ segCountText(m) }}</span>
            </span>
          </li>
        </ul>
        <p v-else-if="col.total" class="mod-col-folded">{{ t('gui.modules.colFolded', { n1: col.total }) }}</p>
        <p v-else class="mod-col-empty">{{ colEmptyText(col.status) }}</p>
      </section>
    </div>
    <button v-if="cards.length > visible.length" class="ghost mod-more" @click="showAll = true">{{ t('gui.modules.showAll', { n1: cards.length }) }}</button>
  </template>
</div>
```

**取数、状态与规则（脚本部分的要点）**

| 项 | 规定 |
|----|------|
| 取数 | `api('GET', /api/projects/${props.project.id}/pipeline)` 的 `result`；`onMounted` 一次，`watch(() => props.project)` 之后每次 |
| 状态 | `data`（取到且 `modules` 是数组的 result）｜`failed`（首次失败的服务端短句 `e.message`）｜`legacy`（响应里 `modules` 不是数组）｜`showAll`（展开全部）｜`openKey`（清单表展开着的行的 `index`，没有则 -1）｜`seq`（过期响应丢弃：每次取数 `++seq`，回来时不等就扔；`onUnmounted` 时 `seq++`——同 WinUI 的 `_loadSeq` / `_alive`，`PipelineBarSection.xaml.cs:24-25`、`:58-80`） |
| 当前形态 | `const layout = computed(() => store.moduleLayout \|\| 'cards')`——只读 store，组件里不存第二份 |
| 排序 | `data.modules.map((m, index) => ({ ...m, index }))` 后按 `RANK[status]`（`in_progress: 0, pending: 1, complete: 2`）再按 `index` 排，结果记作 `cards`；`index` = INDEX 声明序号，兼作 `:key`（重名模块不冲突） |
| 折叠 | `visible = showAll ? cards : cards.slice(0, 10)`；按钮在 `cards.length > visible.length` 时出。三种形态都只渲染 `visible`。点「展开全部」只改 `showAll`，不动 `openKey`——前 10 行的行号不变，原先展开着的行仍展开 |
| 看板分列 | `boardCols = ['in_progress', 'pending', 'complete'].map((st) => ({ status: st, total: cards 里该状态的个数, items: visible 里该状态的模块 }))`——列序固定，`total` 数的是全量不是可见量（D-PM-6）。列里的说明句按这两个数判：`items.length > 0` 出条目；否则 `total > 0` 出折叠句（`colFolded`，n1 = `total`）；否则出空列句 |
| 刷新 | 已有内容时的重取不进加载态：数据到了整体换新，同时 `openKey = -1`（展开行收起，D-PM-5）；`showAll` 不动；失败则 `setMsg(t('gui.modules.loadFailed', { n1: e.message }), true)`，内容不动。首次失败才置 `failed` |
| 形态切换 | `setLayout(v)`：`v === layout.value` 直接返回；否则 `await saveModuleLayout(v)`（`store.js`，见下）。成功 → `store.moduleLayout` 变 → `layout` 计算属性变 → 模板按新形态重排，`data` / `showAll` / `openKey` 不动、不发请求（切回清单表时原先展开着的行按 `openKey` 重新打开）；失败 → `saveModuleLayout` 自己发错误 toast，形态不变 |
| 状态词 | `statusLabel(s)`：`complete` → `gui.modules.statusComplete`，`in_progress` → `gui.modules.statusInProgress`，其余 → `gui.modules.statusPending`（三处都写成 `t('…')` 字面量，`i18n.test.mjs` 的引用完备性才查得到，`engine/gui/test/i18n.test.mjs:29-45`；先例 `HistorySection.vue:30`） |
| 芯片类 | `chipClass(s)`：`complete` → `ok`，`in_progress` → `info`，其余 → `''` |
| 格 / 点的类 | `cellClass(s)`：`complete` → `complete`，`in_progress` → `in_progress`，`null` → `na`，其余 → `pending`（看板条目只画计入的段，不会用到 `na`） |
| 形态名 | `LAYOUTS = [{ v: 'cards', label: () => t('gui.modules.layoutCards') }, { v: 'list', label: () => t('gui.modules.layoutList') }, { v: 'board', label: () => t('gui.modules.layoutBoard') }]`——模板里 `v-for` 它；设置页用同三句（带「（默认）」的那张卡另有一键） |
| 段标题 | `stageTitleOf(id)`：到 `data.value.stages` 里按 `id` 取 `title`，取不到用 `id` 本身（标题是服务端文案，前端不重造） |
| 每格提示 | `cellTitle(s)` = `${stageTitleOf(s.id)} · ${状态词}`；不计的格 = `${stageTitleOf(s.id)} · ${gui.modules.stageNotCounted}` |
| 进度条 / 小点的可达名称 | `trackName(m)` = `m.stages.map(cellTitle).join(' · ')`（五段固定次序，不计的段也在内）——进度卡片与状态看板共用同一句 |
| 清单表的展开文字 | `detailLine(m)` = 五段各写「段标题 + 空格 + 状态词或不计入短语」，段与段之间用 ` · ` 连接（主候选页 `detailText` 的写法，`mockups/index.html:541-546`）；不计的段也写在内，所以清单表不再单出「另有 n 段不计入」那一句 |
| 段完成数 | `segCountText(m)` = `gui.modules.segCount`（n1 = `done`，n2 = `counted`）；`counted` 为 0 的模块三种形态都不出这一句 |
| 不计入句（仅进度卡片） | `skipped(m)` = `m.stages` 里 `status === null` 的个数，大于 0 才出这一行 |
| 看板的小点 | `countedStages(m)` = `m.stages.filter((s) => s.status !== null)`——只画计入的段，所以一个模块 1 到 5 个点不等 |
| 列里的说明句 | `colEmptyText(st)`：`in_progress` → `gui.modules.colEmptyInProgress`，`pending` → `gui.modules.colEmptyPending`，其余 → `gui.modules.colEmptyComplete`（三处 `t('…')` 字面量）——**只在该状态真实个数为 0 时出**。真实个数 > 0 而可见条目为 0（被折叠截空）的列出折叠句 `t('gui.modules.colFolded', { n1: col.total })`「还有 N 个已折叠」，N = 该状态的真实个数；有可见条目的列两种都不出（D-PM-6 第 3 条，Gate 1 第二轮 W2-3） |
| 显示名 | `displayName(m)` = `m.name \|\| t('gui.modules.unnamed')` |
| 读不到 | `unreadableText()` = `t('gui.modules.unreadable', { n1: t(reason === 'bad-yaml' ? 'gui.pipeline.badYaml' : 'gui.pipeline.noIndex') })` |
| 清单表开合 | `onToggle(index, e)`：`e.target.open` 为真 → `openKey = index`；为假且 `openKey === index` → `openKey = -1`。行的 `:open="openKey === m.index"` 受控，所以打开一行时上一行自动合上（互斥）；合上触发的 `toggle` 事件被第二个分支吞掉，不会循环。`openKey` 只在三处变：点行头、重取成功、组件销毁；切换形态与点「展开全部」都不碰它 |

**状态机（四态 + 有内容 + 不显示）**

| 态 | 触发 | 样子 | 文案 |
|----|------|------|------|
| 加载 | 首次取数在途（`data` 为空、`failed` 为空） | 标题行 + `.empty` 居中一行（`styles.css:165`，`HistorySection.vue:43` 同款） | `gui.common.loading`（复用） |
| 空 | 取数成功、零模块、`reason` 为 null 或 `no-modules` | 标题行 + `.empty` 一行 | `gui.modules.empty` |
| 读不到 | 取数成功、零模块、`reason` 为 `no-index` / `bad-yaml`（其它未知值也走这里） | 标题行 + `.empty` 一行 | `gui.modules.unreadable`（n1 = `gui.pipeline.noIndex` 或 `gui.pipeline.badYaml`） |
| 出错 | 首次取数失败 | 标题行 + `.err-msg` 红字（`styles.css:203`，`DomainsSection.vue:348` 同款），不弹 toast | `gui.modules.loadFailed`（n1 = 服务端短句） |
| 有内容 | `modules.length > 0` | 标题行 + 汇总 + 当前形态的正文（+ 展开全部钮） | — |
| 不显示 | `result.modules` 不是数组 | 根元素不渲染（`v-if="!legacy"`） | — |

**标题行在加载 / 空 / 读不到 / 出错四态下都完整存在**（标题 + 切换条；汇总只有有内容才出）——数据读不到也允许先把形态换了。空 / 读不到 / 出错三态下没有汇总、没有正文、没有展开全部钮。

**标题行的切换条**

| 项 | 规定 |
|----|------|
| 容器 | `<div class="mod-switch" role="group" :aria-label="t('gui.modules.layoutLabel')">`，在标题行最右（前面一个 `flex: 1` 的占位 `.mod-head-gap`，做法同 `DomainsSection.vue:343` 的内联占位 `<span style="flex:1">`） |
| 三个钮 | 依次「进度卡片 / 清单表 / 状态看板」，`button.ghost.mini.mod-switch-btn`；当前形态的带 `.on` 且 `aria-pressed="true"`，其余 `aria-pressed="false"`；点当前形态的钮没有动作 |
| 反馈 | 点了之后形态就地换（一次本机 PUT 的延迟）；成功不弹 toast（界面变化本身就是反馈）；失败弹错误 toast（`gui.modules.layoutSaveFailed`） |

**`store.js` 的改动**（形态的唯一事实源放这里，设置页与分区都读它）

```js
// store 的初始字段多一个：moduleLayout: null（读到设置前为空，分区按 cards 处理）
export const MODULE_LAYOUTS = ['cards', 'list', 'board'];
export function normalizeModuleLayout(v) { return MODULE_LAYOUTS.includes(v) ? v : 'cards'; }
export function applyModuleLayout(v) { store.moduleLayout = normalizeModuleLayout(v); }
// 保存显示形态：先落库成功再换（失败形态不变，由这里发错误 toast；成功提示由调用方给）。返回是否成功。
export async function saveModuleLayout(v) {
  try {
    const r = await api('PUT', '/api/settings', { moduleLayout: v });
    applyModuleLayout(r.settings.moduleLayout); // 以服务端回读为准
    return true;
  } catch (e) {
    setMsg(t('gui.modules.layoutSaveFailed', { n1: e.message }), true);
    return false;
  }
}
// refreshOverview() 里，store.engine = st.settings; 之后加一行：
applyModuleLayout(st.settings.moduleLayout); // 老服务端没有这个键 → undefined → 归一成 cards
// SettingsView.vue 的 load() 里，current.value = s; 之后也加一行（页面取到设置也合流，Gate 1 第二轮 I2-3）：
applyModuleLayout(s.moduleLayout);
```

写法照 `applyTheme` / `applyLang`（`store.js:51-69`）与 `refreshOverview()` 里的合流（`:95-101`）。应用挂载时的那一次 `refreshOverview()`（`App.vue:105`）就把形态读进了 store；之后每次总览刷新、每次打开设置页（`load()`，`SettingsView.vue:51-61`）再合流一次——设置页的 `load()` 原本只把设置写进它自己的 `current`，不碰 store，所以这一行要加；`saveTheme` / `saveLang` / `saveEngine` 写回 `current` 的那几处不用加（保存形态走 `saveModuleLayout`，`saveEngine` 之后本来就调 `refreshOverview()`，`SettingsView.vue:73`）。

**设置页新增一组三选一**（`engine/gui/src/views/SettingsView.vue`，插在样式风格那块（`:138-149`）之后、语言那块（`:151-165`）之前；结构照样式风格那组：`.detail-section` > `h3` + `p.muted` + `.theme-pick` 里一排 `button.theme-card`）

```vue
<div class="detail-section module-layout-pick">
  <h3>{{ t('gui.modules.layoutLabel') }}</h3>
  <p class="muted">{{ t('gui.settings.moduleLayoutHint') }}</p>
  <div class="theme-pick" role="group" :aria-label="t('gui.modules.layoutLabel')">
    <button type="button" class="theme-card" :class="{ on: moduleLayout === 'cards' }" :aria-pressed="moduleLayout === 'cards' ? 'true' : 'false'" @click="pickModuleLayout('cards')">{{ t('gui.settings.moduleLayoutCardsDefault') }}</button>
    <button type="button" class="theme-card" :class="{ on: moduleLayout === 'list' }" :aria-pressed="moduleLayout === 'list' ? 'true' : 'false'" @click="pickModuleLayout('list')">{{ t('gui.modules.layoutList') }}</button>
    <button type="button" class="theme-card" :class="{ on: moduleLayout === 'board' }" :aria-pressed="moduleLayout === 'board' ? 'true' : 'false'" @click="pickModuleLayout('board')">{{ t('gui.modules.layoutBoard') }}</button>
  </div>
</div>
```

```js
import { store, setMsg, refreshOverview, applyTheme, applyLang, applyModuleLayout, saveModuleLayout } from '../store';
const moduleLayout = computed(() => store.moduleLayout || 'cards');
async function pickModuleLayout(v) { // 参数名避让 i18n 的 t（engine-i18n）
  if (v === moduleLayout.value) return;
  const ok = await saveModuleLayout(v);
  if (ok) setMsg(t('gui.settings.moduleLayoutSaved', { n1: v === 'cards' ? t('gui.modules.layoutCards') : v === 'list' ? t('gui.modules.layoutList') : t('gui.modules.layoutBoard') }));
}
// 既有的 load()（SettingsView.vue:51-61）里，current.value = s; 之后加一行：
//   applyModuleLayout(s.moduleLayout);
```

选中态读响应式的 `store.moduleLayout`（做法同 `theme` 那个 computed，`SettingsView.vue:10`），所以从分区标题行切换之后设置页的选中态自动跟着变；反过来设置页保存成功后分区读的也是同一个 store。`load()` 里加的那一行让设置页每次打开都按服务端的值校正一遍（另一端改过之后，进设置页就跟上）。

#### 7.1 形态 B 进度卡片（缺省；沿用 v1.3）

**有内容态的样子**

```
┌ 功能模块 ───────────────── 共 6 个 · 已完成 2 · 进行中 3 · 未开始 1 ──── [进度卡片] 清单表 状态看板 ┐
│ 标题在左（h3，强调色），汇总是一行灰字，切换条贴右；标题行放不下时自动折行                              │
│                                                                                                        │
│ ┌───────────────────────┐ ┌───────────────────────┐ ┌───────────────────────┐ ┌───────…                 │
│ │ 卡（每张 ≥ 280px）      │ │ …                     │ │ …                     │ │ …                       │
│ └───────────────────────┘ └───────────────────────┘ └───────────────────────┘ └─────────                 │
│ ┌───────────────────────┐ ┌───────────────────────┘            ← 末行靠左，右侧留空                              │
│ └───────────────────────┘ └───────────────────────┘                                                           │
│ [ 展开全部（共 N 个） ]   ← 超过 10 个模块才出，点了之后消失                                                        │
└────────────────────────────────────────────────────────────────────────────────────────────────────────┘

一张卡（以 read-model 为例）：
┌──────────────────────────────────┐
│ read-model               [进行中]  │  名称（等宽、单行省略、title = 全名）｜ 状态芯片贴右
│ core                             │  域标注（灰字；domain 为空不出这一行）
│ ████████████ ▓▓▓▓▓▓▓▓▓ ╌╌╌╌╌╌╌╌╌ ╌╌╌╌╌╌╌╌╌ ████████████ │  五格进度条：设计｜Gate 1｜后端｜前端｜Gate 2
│ 2/3 段完成                        │  段完成数（计入 0 段时不出）
│ 另有 2 段未声明或不适用，不计入     │  有不计的段才出
└──────────────────────────────────┘
格的四种样子：实心绿 = 已完成 ｜ 实心蓝 = 进行中 ｜ 灰色细描边空心 = 未开始 ｜ 灰色虚线空心 = 不计
```

- 模板就是 7.0 参考模板里 `layout === 'cards'` 的那个 `<ul class="mod-grid">`（与 v1.3 逐字相同）。
- **操作**：只有「展开全部」（`button.ghost.mod-more`，`styles.css:144`，用法同 `HistorySection.vue:54`）——`showAll = true`，全部卡出现、按钮消失，不重取、不发请求。卡没有展开交互、不可点、不是指针光标、没有悬停变色；不加筛选 / 搜索 / 跳转。

#### 7.2 形态 A 清单表

**有内容态的样子**

```
┌ 功能模块 ───────────────── 共 6 个 · … ──── 进度卡片 [清单表] 状态看板 ┐
│ ┌──────────────────────────────────────────────────────────────┐ │
│ │ ▸ order-entry   core          2/5 段完成            [进行中]   │ │  ← 一行一个模块；点行头开合
│ │ ▾ reports       supporting    0/5 段完成            [进行中]   │ │
│ │     设计 D0-D4 进行中 · Gate 1 未开始 · 后端 B1-B7 未开始 · …    │ │  ← 展开后的明细，一行灰字，自动折行
│ │ ▸ read-model    core          2/3 段完成            [进行中]   │ │
│ │ ▸ settings      supporting    0/5 段完成            [未开始]   │ │
│ │ ▸ auth          core          5/5 段完成            [已完成]   │ │
│ │ ▸ import-slice  generic       1/1 段完成            [已完成]   │ │
│ └──────────────────────────────────────────────────────────────────┘ │
│ [ 展开全部（共 N 个） ]                                               │
└────────────────────────────────────────────────────────────────────┘
```

- **一行（`details.mod-row` > `summary.mod-row-head`）**：从左到右——自绘的箭头（`▸` 合 / `▾` 开，`::before`）、名称（`.mod-name`，等宽、单行省略、`title` = 全名）、域标注（`.mod-domain`；没有域的行不出这一格）、「x/y 段完成」（`.mod-seg`；计入 0 段的行不出）、状态芯片（最右）。名称格占满剩余宽度，其余三格按内容宽。
- **展开内容（`.mod-detail`）**：一行 12px 灰字 = `detailLine(m)`，例如「设计 D0-D4 已完成 · Gate 1 已完成 · 后端 B1-B7 进行中 · 前端 F1-F4 未开始 · Gate 2 未开始」；不计的段写成「Gate 1 未声明或不适用，不计入」。
- **行是原生 `<details>`**（D-PM-9 的定法；仓内自绘箭头的规则见 `.dom-fold > summary`，`styles.css:413-417`）：`summary` 天然可聚焦、回车 / 空格开合、开合状态对读屏是标准的展开语义——不用像历史区那样给 `div` 补键盘事件（`HistorySection.vue:46` 的行只响应点击）。**互斥靠 `openKey` 受控**（`:open` + `@toggle`，规则见 7.0 的 `onToggle`），不靠 `<details name>` 那个较新的浏览器特性，和 WinUI 的 `_openIndex` 同构。
- **规则**：
  1. 同一时刻最多一行展开；再点另一行 = 上一行合上、这一行打开；点展开着的行 = 合上。
  2. 数据重取成功后所有行合上（D-PM-5）；形态来回切、点「展开全部」都不改 `openKey`——原先展开着的行仍展开。
  3. 折叠时只渲染 `visible`（前 10 行）+「展开全部」钮（D-PM-6）。
  4. 重名 / 未命名模块照常各占一行（`key` 是声明序号）。
- **操作**：

| 操作 | 控件 | 即时反馈 | 结果 |
|------|------|---------|------|
| 开合一行 | `summary.mod-row-head`（原生） | 箭头转向、行头底色变 `--panel-2`、明细出现或消失 | 改 `openKey`；不重取、不发请求 |
| 展开全部 | `button.ghost.mod-more` | 按钮按下态 | `showAll = true`，全部行出现、按钮消失；展开着的行照旧展开（`openKey` 不动） |

- **与候选页的出入**：主候选页的行头用 `summary` 上的 `name="modules"` 做互斥、WinUI 外观是系统 `Expander` 的 46 高头行（`mockups/index.html:183-199`、`:351-367`）；定稿按上面的 `openKey` 受控与 v1.3 定下的行内距。其余（列的内容与次序、箭头字符、明细句式）照主候选页。

#### 7.3 形态 C 状态看板

**有内容态的样子**

```
┌ 功能模块 ───────────────── 共 6 个 · … ──── 进度卡片 清单表 [状态看板] ┐
│ ┌ 进行中 (3) ──────────┐ ┌ 未开始 (1) ─────────┐ ┌ 已完成 (2) ─────────┐ │
│ │ ┌──────────────────┐ │ │ ┌──────────────────┐│ │ ┌──────────────────┐│ │
│ │ │ order-entry      │ │ │ │ settings         ││ │ │ auth             ││ │
│ │ │ ●◉○○○ 2/5 段完成  │ │ │ │ ○○○○○ 0/5 段完成  ││ │ │ ●●●●● 5/5 段完成  ││ │
│ │ └──────────────────┘ │ │ └──────────────────┘│ │ └──────────────────┘│ │
│ │ ┌──────────────────┐ │ │                     │ │ ┌──────────────────┐│ │
│ │ │ reports          │ │ │                     │ │ │ import-slice     ││ │
│ │ │ ◉○○○○ 0/5 段完成  │ │ │                     │ │ │ ● 1/1 段完成      ││ │
│ │ └──────────────────┘ │ │                     │ │ └──────────────────┘│ │
│ │ ┌──────────────────┐ │ │                     │ │                     │ │
│ │ │ read-model       │ │ │                     │ │                     │ │
│ │ │ ●◉● 2/3 段完成    │ │ │                     │ │                     │ │
│ │ └──────────────────┘ │ │                     │ │                     │ │
│ └──────────────────────┘ └─────────────────────┘ └─────────────────────┘ │
│ [ 展开全部（共 N 个） ]                                               │
└────────────────────────────────────────────────────────────────────┘
三列等宽（列距 12px），每列是一块浅底圆角容器：列头 = 状态词 + 计数胶囊；下面是条目，列内纵向排（条距 8px）。
视口宽 ≤ 720px（按视口宽的媒体查询，不是容器宽）时三列上下排成一列（次序不变）。
小点：● 实心绿 = 已完成 ｜ ◉ 左半蓝 + 蓝环 = 进行中 ｜ ○ 灰环空心 = 未开始；只画计入的段。
```

- **三列**（`section.mod-col`，`data-status` 依次 `in_progress` / `pending` / `complete`，列序固定、不随内容变）：
  - 列头（`header.mod-col-head`）：`h4.mod-col-title` = 状态词（`statusLabel`），旁边一枚计数胶囊 `span.mod-col-count` = 该状态的真实模块数。
  - 有条目：`ul.mod-tiles[role="list"]` > `li.mod-tile`，列内次序 = 排序列表里该状态的次序。
  - 没有条目时分两种（D-PM-6 第 3 条，Gate 1 第二轮 W2-3）：**这一列真的是空的**（该状态真实个数为 0，如 F-PM6D 的进行中列、F-PM1 的两列）→ `p.mod-col-empty` = 空列句；**被折叠截空**（真实个数 > 0，但前 10 个条目轮不到这一列，如 F-PM12 折叠时的已完成列）→ `p.mod-col-folded` =「还有 N 个已折叠」，N = 列头的真实计数。两种情况下**列都保留**：前者说明「这里是没有，不是坏了」，后者说明「不是没有，是被折叠了」。有可见条目的列不出任何说明句（哪怕这一列也被折叠掉了一部分——那时列头计数大于可见条数，靠下方的「展开全部」钮说明）。
- **一个条目**（两行）：第一行名称（`.mod-name`，等宽、单行省略、`title` = 全名）；第二行（`.mod-tile-sub`，12px 灰字）= 小点行（`.mod-dots`）+ 「x/y 段完成」（计入 0 段的条目这两样都不出，只剩名称）。**条目里不放域标注、不放不计入句**（D-PM-9 的取舍：条目信息最少）。
- **小点**（`span.mod-dot`，10px 圆）：`cellClass(s.status)` 给 `complete` / `in_progress` / `pending` 三类之一；只画 `countedStages(m)`，所以是 1 到 5 个点。
- **规则**：
  1. 条目不可点、不是指针光标、没有悬停变色；没有拖拽、没有跳转。
  2. 折叠按 D-PM-6：`visible` 是排序列表前 10 项，按列切开；列头计数数全量；被折叠截空的列出「还有 N 个已折叠」，不出空列句（WV-34 断言正反两面）。
  3. 窄窗折行：`.mod-board` 的网格在视口宽 ≤ 720px 时从三列变一列（媒体查询，写法同 `styles.css:735` 的 `(max-width: 900px)`；阈值取补充页的 720，`01-candidates.html:132`）。折成一列后三块上下排、次序不变。
- **与候选页的出入**：主候选页的条目是 `flex-wrap`，列够宽时名称与小点会排到同一行（`mockups/index.html:221-225`）；定稿按 D-PM-9 写的「两行条目」固定成上下两行。空列句：补充页写「无」，主候选页写三句具体原因（`COL_EMPTY`，`mockups/index.html:473`）——定稿取主候选页的三句。折叠句：候选页没有——补充页对被折叠截空的列沿用空列句（`01-candidates.html:588`，而列头数的是全量 `:582`，两句对不上），主候选页不折叠；定稿另出「还有 N 个已折叠」（Gate 1 第二轮 W2-3，D-PM-6 第 3 条）。

#### 7.4 定位符清单（走查脚本与人工核对用）

| 语义 | 定位符 |
|------|--------|
| 分区根 | `#modules.detail-section`（前一个兄弟 = 流水线条 `.pipe-bar`，后一个兄弟 = `#domains`）；`#modules[data-layout="cards\|list\|board"]` = 当前形态 |
| 标题 | `#modules .mod-head h3` |
| 汇总 | `#modules .mod-summary`（有内容才出） |
| 切换条 | `#modules .mod-switch[role="group"]`；三个钮依次 `.mod-switch-btn`（文字 = 形态名；`aria-pressed` = `true` 的那个是当前形态） |
| 加载 / 空 / 读不到 | `#modules .empty` |
| 出错 | `#modules .err-msg` |
| 展开全部 | `#modules .mod-more`（三种形态同一个类） |
| **B 进度卡片** | 网格 `#modules .mod-grid`；卡 `.mod-grid > .mod-card`（次序 = 排序结果）；名称 `.mod-card .mod-name`（`title` = 全名）；状态芯片 `.mod-card-top .chip`（类 = `chip ok` / `chip info` / `chip`）；域标注 `.mod-card .mod-domain`；进度条 `.mod-card .mod-track[role="img"]`（`aria-label` = 五段可达名称）；格 `.mod-track .mod-seg-cell`（每条 5 个，类 = `complete` / `in_progress` / `pending` / `na`，`title` = 该格提示）；段完成数 / 不计入句 `.mod-card .mod-seg` |
| **A 清单表** | 清单容器 `#modules .mod-list`；行 `.mod-list > details.mod-row`（次序 = 排序结果）；行头 `summary.mod-row-head`；展开着的行 `details.mod-row[open]`；名称 `.mod-row .mod-name`（`title` = 全名）；域标注 `.mod-row .mod-domain`；段完成数 `.mod-row .mod-seg`；状态芯片 `.mod-row-head .chip`；明细 `.mod-row .mod-detail`（只有展开着的行有） |
| **C 状态看板** | 看板 `#modules .mod-board`；列 `.mod-board > section.mod-col[data-status="in_progress\|pending\|complete"]`；列头文字 `.mod-col-title`；列头计数 `.mod-col-count`；条目清单 `.mod-tiles[role="list"]`；条目 `.mod-tiles > .mod-tile`（列内次序 = 排序结果）；名称 `.mod-tile .mod-name`（`title` = 全名）；小点行 `.mod-tile .mod-dots[role="img"]`（`aria-label` = 五段可达名称）；点 `.mod-dots .mod-dot`（类 = `complete` / `in_progress` / `pending`）；段完成数 `.mod-tile .mod-seg`；空列句 `.mod-col-empty`（只在该状态真实个数为 0 的列）；折叠句 `.mod-col-folded`（只在真实个数 > 0 而可见条目为 0 的列） |
| **设置页** | 组 `#view-settings .module-layout-pick`（这一组的外层卡多带这一个类，别的组没有）；组标题 `.module-layout-pick h3`；三张卡依次 `.module-layout-pick .theme-card`（`aria-pressed="true"` 的那张是当前形态；类 = `theme-card` 或 `theme-card on`） |

#### 7.5 文案总表（新增 25 个键；Vue 字典与 WinUI 串表共用这一张表，逐字照抄）

`engine/gui/src/lang/zh-CN.mjs` 与 `en.mjs` 成对（两个文件末尾追加，平铺对象）；WinUI 串表 `Strings/zh-CN` 与 `en-US/Resources.json` 的「WinUI 键」列同名同值（D-PM-8）。

| Vue 键 | WinUI 键 | 中文 | English |
|--------|----------|------|---------|
| `gui.modules.title` | `Modules.Title` | 功能模块 | Feature modules |
| `gui.modules.summary` | `Modules.Summary` | 共 {n1} 个 · 已完成 {n2} · 进行中 {n3} · 未开始 {n4} | {n1} in total · {n2} done · {n3} in progress · {n4} not started |
| `gui.modules.statusComplete` | `Modules.StatusComplete` | 已完成 | Done |
| `gui.modules.statusInProgress` | `Modules.StatusInProgress` | 进行中 | In progress |
| `gui.modules.statusPending` | `Modules.StatusPending` | 未开始 | Not started |
| `gui.modules.segCount` | `Modules.SegCount` | {n1}/{n2} 段完成 | {n1}/{n2} stages done |
| `gui.modules.segSkipped` | `Modules.SegSkipped` | 另有 {n1} 段未声明或不适用，不计入 | {n1} stages not counted (undeclared or not applicable) |
| `gui.modules.stageNotCounted` | `Modules.StageNotCounted` | 未声明或不适用，不计入 | not counted (undeclared or not applicable) |
| `gui.modules.unnamed` | `Modules.Unnamed` | （未命名） | (unnamed) |
| `gui.modules.empty` | `Modules.Empty` | 还没有登记功能模块（INDEX 的 modules 节为空；/design 推进后写入） | No feature modules registered yet (the modules section of INDEX is empty; /design fills it in) |
| `gui.modules.unreadable` | `Modules.Unreadable` | 读不到功能模块：{n1} | Cannot read feature modules: {n1} |
| `gui.modules.loadFailed` | `Modules.LoadFailed` | 读取功能模块失败：{n1} | Failed to load feature modules: {n1} |
| `gui.modules.showAll` | `Modules.ShowAll` | 展开全部（共 {n1} 个） | Show all ({n1}) |
| `gui.modules.layoutLabel` | `Modules.LayoutLabel` | 功能模块的显示形态 | Feature module layout |
| `gui.modules.layoutCards` | `Modules.LayoutCards` | 进度卡片 | Progress cards |
| `gui.modules.layoutList` | `Modules.LayoutList` | 清单表 | List |
| `gui.modules.layoutBoard` | `Modules.LayoutBoard` | 状态看板 | Status board |
| `gui.modules.layoutSaveFailed` | `Modules.LayoutSaveFailed` | 切换功能模块显示形态失败：{n1} | Failed to switch the feature module layout: {n1} |
| `gui.modules.colEmptyInProgress` | `Modules.ColEmptyInProgress` | 当前没有进行中的模块 | No modules in progress |
| `gui.modules.colEmptyPending` | `Modules.ColEmptyPending` | 没有未开始的模块 | No modules waiting to start |
| `gui.modules.colEmptyComplete` | `Modules.ColEmptyComplete` | 还没有已完成的模块 | No modules completed yet |
| `gui.modules.colFolded` | `Modules.ColFolded` | 还有 {n1} 个已折叠 | {n1} more folded |
| `gui.settings.moduleLayoutHint` | `PageSettings.ModuleLayoutHint` | 项目详情页里「功能模块」区怎么显示。所有项目共用一份；切换即时生效，在该区标题行也能切。 | How the Feature modules section on a project page is shown. One setting for all projects; applies immediately, and you can also switch it from that section's header. |
| `gui.settings.moduleLayoutCardsDefault` | `PageSettings.ModuleLayoutCardsDefault` | 进度卡片（默认） | Progress cards (default) |
| `gui.settings.moduleLayoutSaved` | `PageSettings.ModuleLayoutSaved` | 功能模块现在按{n1}显示 | Feature modules now shown as {n1} |

- 25 键里 22 个是 `gui.modules.*`（v1.3 的 13 个 + v1.4 的 8 个 + v1.5 的 1 个 `colFolded`），3 个是 `gui.settings.*`（只在上设置页）。`gui.modules.layoutLabel` 一键两用：分区标题行切换条的 `aria-label` 与设置页这一组的 `h3`。
- 三句列说明的中英文案（Gate 1 第二轮 W2-3、I2-9 定稿）：空列句只在该状态真实个数为 0 时出——「当前没有进行中的模块」「没有未开始的模块」「还没有已完成的模块」；折叠句「还有 {n1} 个已折叠」只在真实个数大于 0 而可见条目为 0 时出。`colEmptyPending` 的 en 从 v1.4 的 `No modules not started yet` 改成 `No modules waiting to start`——原句是双重否定，读着别扭；新句没有否定套否定，和另两句 `No modules in progress` / `No modules completed yet` 同一个句式。折叠句的 en `{n1} more folded` 与下方按钮 `Show all ({n1})` 对得上，不命中术语锁定五条（`check-res-keys.mjs:357-363`）。
- 现有 `i18n.test.mjs` 自动守住两语言键集相等、en 不含中文、`src/` 内 `t('…')` 引用完备（`engine/gui/test/i18n.test.mjs:18-45`）。模板与脚本里的键全部写成 `t('…')` 字面量（含 `LAYOUTS`、`colEmptyText`、`pickModuleLayout` 里的），引用完备性那条才查得到。
- 复用的既有键不重复入表：`gui.common.loading`、`gui.pipeline.noIndex` / `gui.pipeline.badYaml`。
- 这 25 个键的 zh / en 值同时是 WinUI 串表的值，`check-res-keys` 的 R5 / R6 逐字对账（D-PM-8）。

#### 7.6 新增样式类（`styles.css` 文件末尾独立新段，仅追加）

**共用**

| 类 | 规则 | 依据 |
|----|------|------|
| `.chip.info` | `color: var(--accent)`；`border-color: transparent`；`background: color-mix(in srgb, var(--accent) 13%, transparent)` | 与 `.chip.ok` 同一写法（`styles.css:197`） |
| `.mod-head` | `margin: 0 0 10px`；`flex-wrap: wrap`；`row-gap: 6px`；`.mod-head h3 { margin: 0 }` | `.detail-head` 自带 `margin-top: 10px`（`styles.css:236`），`DomainsSection.vue:341` 用内联样式压掉；这里用类。折行是给窄窗口下「汇总 + 切换条」留的退路 |
| `.mod-head-gap` | `flex: 1` | 把切换条推到最右，做法同 `DomainsSection.vue:343` 的内联占位 |
| `.mod-summary` | 12px、`var(--muted)`、`white-space: nowrap` | 弱化汇总（`.list-summary` 同级字号，`styles.css:150-155`） |
| `.mod-switch` | `display: flex`；`gap: 4px` | 三钮一排 |
| **`button.mod-switch-btn`** | `opacity: 1`——**选择器必须带类型名**（`button.ghost` 是 `styles.css:144` 的 (0,1,1)，只写 `.mod-switch-btn` 是 (0,1,0)，压不掉它的 0.6；带类型名后同为 (0,1,1)，靠文件末尾的源顺序取胜） | 三个形态名都要看得清，不用安静钮的淡化。Gate 1 第二轮 W2-1：v1.4 写的 `.mod-switch-btn { opacity: 1 }` 压不掉——无头 Edge 实测，同时带 `ghost` 与 `mod-switch-btn` 两个类的按钮计算值仍是 0.6；加上 `button.mod-switch-btn { opacity: 1 }` 后是 1（文首属性表「本版实跑」；三枚切换钮的类相同，选中的那枚多一个 `on`，`.on` 的规则不碰 `opacity`）；WV-01 断言这三枚的计算值 |
| `.mod-switch-btn.on` | `color: var(--accent)`；`border-color: var(--accent)`；`background: color-mix(in srgb, var(--accent) 13%, transparent)` | `button.ghost.on` 的两条（`styles.css:584`）再加一层淡底，和 `.wizard-steps span.on` 同一手法（`:356`） |
| `.mod-more` | `margin-top: 8px` | 与正文的间距 |

**B 进度卡片**（v1.3 原样）

| 类 | 规则 | 依据 |
|----|------|------|
| `.mod-grid` | `display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 8px; margin: 0; padding: 0; list-style: none` | 同 `.ent-grid`（`styles.css:545`）。**必须 `auto-fill`**：`auto-fit` 会把末行空轨道折叠，1 个模块的卡会被拉满整行 |
| `.mod-card` | `min-width: 0; display: flex; flex-direction: column; gap: 6px; padding: 10px; border: 1px solid var(--border); border-radius: 8px` | 外形同 `.ent-card`（`styles.css:546`），不铺底色；网格默认拉伸 = 同一行等高 |
| `.mod-card-top` | `display: flex; align-items: center; justify-content: space-between; gap: 8px; min-width: 0`；其内 `.chip { flex: none }` | 名称左、芯片右 |
| `.mod-name` | `min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font: 13px var(--font-mono)` | 标识符用等宽（`.ent-name`，`styles.css:550`）；三种形态共用 |
| `.mod-domain` | 12px、`var(--muted)`、单行省略 | 灰字标注；进度卡片与清单表共用 |
| `.mod-track` | `display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 3px` | 五格等分 |
| `.mod-seg-cell` | `display: block; height: 8px; border-radius: 2px; border: 1px solid var(--border)`（= 未开始） | 流水线条「空心 = 未开始」同一惯例（`.pipe-dot`，`styles.css:376`） |
| `.mod-seg-cell.complete` | `background: var(--ok); border-color: transparent` | 同 `.pipe-dot.complete`（`styles.css:377`） |
| `.mod-seg-cell.in_progress` | `background: var(--accent); border-color: transparent` | 同 `.pipe-dot.in_progress`（`styles.css:378`） |
| `.mod-seg-cell.na` | `border-style: dashed` | 虚线空心 = 不计 |
| `.mod-seg` | 12px、`var(--muted)` | 段完成数与不计入句；三种形态共用 |

**A 清单表**

| 类 | 规则 | 依据 |
|----|------|------|
| `.mod-list` | `border: 1px solid var(--border); border-radius: 8px; overflow: hidden` | 同闲置的 `.pipe-list`（`styles.css:573`） |
| `.mod-row + .mod-row` | `border-top: 1px solid var(--border)` | 同 `.pipe-item + .pipe-item`（`styles.css:575`） |
| `.mod-row-head` | `display: grid; grid-template-columns: 12px minmax(0, 1fr) auto auto auto; column-gap: 10px; align-items: center; padding: 6px 10px; font-size: 13px; cursor: pointer; list-style: none` | 内距与字号同 `.pipe-item`（`styles.css:574`）与 `.hist-row`（`:380`）；第一列 12px 给自绘箭头 |
| `.mod-row-head::-webkit-details-marker` | `display: none` | 同 `.dom-fold > summary`（`styles.css:415`） |
| `.mod-row-head::before` | `content: '▸'; font-size: 11px; color: var(--muted)` | 同 `.dom-fold > summary::before`（`styles.css:416`）；箭头字符同历史区（`HistorySection.vue:50`） |
| `.mod-row[open] > .mod-row-head::before` | `content: '▾'` | 同 `.dom-fold[open] > summary::before`（`styles.css:417`） |
| `.mod-row-head:hover`、`.mod-row[open] > .mod-row-head` | `background: var(--panel-2)` | 同 `.pipe-item:hover`（`styles.css:576`）；开着的行保持底色 |
| `.mod-row-head:focus-visible` | `outline: 2px solid var(--accent); outline-offset: -2px` | 键盘焦点画在行头内侧（全局焦点环会画到容器外被裁掉，`styles.css:58`） |
| `.mod-detail` | `padding: 4px 10px 8px 32px; font-size: 12px; color: var(--muted); border-top: 1px dashed var(--border)` | 字号与颜色同 `.pipe-item-detail`（`styles.css:578`）；左内距对齐名称格（10 + 12 + 10） |

**C 状态看板**

| 类 | 规则 | 依据 |
|----|------|------|
| `.mod-board` | `display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px`；`@media (max-width: 720px) { .mod-board { grid-template-columns: minmax(0, 1fr); } }` | 主候选页 `.v-board`（`mockups/index.html:211`）；媒体查询写法同 `styles.css:735`，阈值同补充页（`01-candidates.html:132`） |
| `.mod-col` | `background: var(--panel-2); border-radius: 8px; padding: 10px; display: flex; flex-direction: column; gap: 8px; min-width: 0` | 主候选页 `.v-col`（`mockups/index.html:212-215`） |
| `.mod-col-head` | `display: flex; align-items: center; gap: 8px` | 同 `.v-col-head`（`mockups/index.html:216`） |
| `.mod-col-title` | `margin: 0; font-size: 13px; font-weight: 600` | 列头是次一级标题，比分区 `h3` 小一号 |
| `.mod-col-count` | 12px、`var(--muted)`、`line-height: 16px`、`background: var(--panel)`、`border: 1px solid var(--border)`、`border-radius: 999px`、`padding: 0 8px` | 同 `.v-col-count`（`mockups/index.html:217-220`） |
| `.mod-tiles` | `list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 8px` | 条目纵向排 |
| `.mod-tile` | `min-width: 0; display: flex; flex-direction: column; gap: 4px; padding: 8px 10px; background: var(--panel); border: 1px solid var(--border); border-radius: 8px` | 同 `.v-tile`（`mockups/index.html:221-224`），改成上下两行 |
| `.mod-tile-sub` | `display: flex; align-items: center; gap: 8px; color: var(--muted); font-size: 12px` | 同 `.v-tile-sub`（`mockups/index.html:225`） |
| `.mod-dots` | `display: inline-flex; gap: 5px; flex: none` | 同 `.v-dots`（`mockups/index.html:226`） |
| `.mod-dot` | `width: 10px; height: 10px; border-radius: 50%; border: 1.5px solid var(--border)`（= 未开始，灰环空心） | 同 `.v-dot`（`mockups/index.html:227`） |
| `.mod-dot.complete` | `background: var(--ok); border-color: transparent` | 同 `.v-dot.complete`（`mockups/index.html:228`） |
| `.mod-dot.in_progress` | `background: linear-gradient(90deg, var(--accent) 50%, transparent 50%); border-color: var(--accent)` | 同 `.v-dot.in_progress`（`mockups/index.html:229`）：左半实、蓝环——和流水线条的 ● ◉ ○ 一样靠形状区分，不只靠颜色 |
| `.mod-col-empty`、`.mod-col-folded` | `margin: 0; padding: 4px 2px; color: var(--muted); font-size: 12px`（两句同一外观，各占一个类） | 同 `.v-col-empty`（`mockups/index.html:230`）；折叠句是 v1.5 新增（Gate 1 第二轮 W2-3） |

复用现有：`.detail-section`、`.detail-head`、`.empty`、`.err-msg`、`button.ghost`、`button.ghost.mini`、`.chip` / `.chip.ok`、设置页的 `.theme-pick` / `.theme-card`（`styles.css:394-402`，这一组不新增样式）。只用现有设计变量（`--accent` / `--ok` / `--muted` / `--border` / `--panel` / `--panel-2`，深浅两套在 `styles.css:1-45`），不新增变量。`engine/gui/src` 内目前没有任何 `.mod-*` 类、`.chip.info` 或 `id="modules"`（grep 为空），无命名冲突。

#### 7.7 悬停与无障碍（按形态）

- **标题行切换条（共用）**：`role="group"` + `aria-label`（`gui.modules.layoutLabel`）；三枚是原生 `button`，带全局焦点环（`styles.css:58`）；`aria-pressed` 标出当前形态——读屏报「进度卡片，切换按钮，已按下」。
- **状态词与芯片（共用）**：状态不只靠颜色给出——芯片上有文字。
- **B 进度卡片**：
  - 悬停：每一格 `title` =「段标题 · 状态词」（不计的格 =「段标题 · 未声明或不适用，不计入」）；名称 `title` = 全名（被省略时看得到）。与流水线条五点的提示同一句式（`PipelineBar.vue:46`）。
  - 进度条的可达名称：`.mod-track` 是 `role="img"`，`aria-label` = `trackName(m)`——五段「段标题 · 状态词」依次用「 · 」连接（固定五段、固定次序，不计的段也在内），格本身 `aria-hidden`。读屏读到的是一句完整的话。下面的「x/y 段完成」是可见文字，读屏照读。
  - 列表语义：网格是 `<ul role="list">`、卡是 `<li>`，读屏报「列表，6 项」。未开始与不计由实线 / 虚线区分。
- **A 清单表**：
  - 悬停：名称 `title` = 全名。
  - 键盘与读屏：`summary` 是原生可聚焦元素，Tab 能走到每一行头，回车 / 空格开合；开合状态由浏览器按标准展开语义报给读屏，不需要额外属性。明细是普通文字，合着的时候不在可读树里（`<details>` 的原生行为）。
  - 分区里可聚焦的元素只有：切换条三钮、每个行头、（可见时的）展开全部钮。
- **C 状态看板**：
  - 悬停：名称 `title` = 全名。
  - 小点行的可达名称：`.mod-dots` 是 `role="img"`，`aria-label` = `trackName(m)`（与进度卡片的进度条**同一句**——五段都在内，包括没画出来的不计段），点本身 `aria-hidden`。
  - 列与条目：三列是 `<section>`，列头是 `h4`（读屏的标题导航能列出「进行中 / 未开始 / 已完成」）；条目清单是 `<ul role="list">`。计数与列里的说明句（空列句 / 折叠句）是可见文字，读屏照读。
  - 分区里可聚焦的元素只有：切换条三钮、（可见时的）展开全部钮；条目与点都不可聚焦。

### D-PM-8 WinUI 客户端规格（三种形态，一个分区）

一个分区 `ModulesSection` 装下三种形态：共用部分只写一次，形态只决定「有内容态」的正文。下面先写登记与共用部分，再逐形态写。

#### 8.0 登记、外壳与共用骨架

**登记**（`engine/gui-winui/Views/Sections/DetailSectionRegistry.cs:73` 的流水线条之后插入一行，堆叠在流水线条之后、领域视图之前）：

```csharp
// modules：功能模块（engine-gui-project-modules 00-decisions D-PM-8）。标题键 Modules.Title；
// 不进锚点导航（用户确认按默认，00-decisions §3 Q4）。
new("modules", "Modules.Title", PillKey: null, typeof(ModulesSection), InAnchorNav: false, "PM"),
```

- **锚点导航**：不进（§3 Q4）。分区在首屏顶部、紧随流水线条，没有「跳过去」的需要；进了导航要同步改两处写死的胶囊期望清单（`tools/smoke-ui/Program.cs:2116-2119`、`:8667`），Vue 的 mini-nav 不换行（`styles.css:222-224`）多一枚会挤。随动清单四条里第 4 条（胶囊断言）因此不适用；冒烟里反向加一条「胶囊仍是 4 枚」（D-PM-10 PM-03）。
- **标题键** `Modules.Title`；**胶囊键** 无。
- **控件**：`Views/Sections/ModulesSection.xaml(.cs)`，`UserControl, IProjectSection`；`SectionId => "modules"`；`AnchorTarget => Box.TitleElement`；外壳 `<local:SectionBox x:Name="Box" Prefix="Modules">`，`Box.Title = S("Modules.Title")`，`State.Prefix = "Modules"`。行 / 卡 / 条目三种投影 record 与取数、状态机、形态切换放分区文件内（`HistoryRowVm` 与 P2 分区的形态，`HistorySection.xaml.cs:17-30`）。
- **`xmlns`**：`local` 与 `vm` 都是 `using:EngineGuiWinUI`（`AdaptiveGridLayout` 也在根命名空间，`Views/AdaptiveGridLayout.cs:6`；现有用法见 `ProjectListPage.xaml:6`、`:247`）。

**结构（参考骨架——AutomationId、文案键、样式键是不可变的约定；`x:Name` 与 VM 属性名可调。形态 B 的卡模板与 v1.3 逐字相同，此处从略，见 8.2）**

```xml
<UserControl
    x:Class="EngineGuiWinUI.ModulesSection"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="using:EngineGuiWinUI"
    xmlns:vm="using:EngineGuiWinUI"
    IsTabStop="False">
    <UserControl.Resources>
        <!-- 形态 B：卡 + 四种格（画刷写在 Style 里，明暗切换跟随） -->
        <Style x:Key="ModuleCardStyle" TargetType="Border" BasedOn="{StaticResource CardBorderStyle}">
            <Setter Property="Padding" Value="12" />
        </Style>
        <Style x:Key="ModuleCellCompleteStyle" TargetType="Rectangle">
            <Setter Property="Fill" Value="{ThemeResource SystemFillColorSuccessBrush}" />
            <Setter Property="StrokeThickness" Value="0" />
        </Style>
        <Style x:Key="ModuleCellProgressStyle" TargetType="Rectangle" BasedOn="{StaticResource ModuleCellCompleteStyle}">
            <Setter Property="Fill" Value="{ThemeResource AccentFillColorDefaultBrush}" />
        </Style>
        <Style x:Key="ModuleCellPendingStyle" TargetType="Rectangle">
            <Setter Property="Fill" Value="Transparent" />
            <Setter Property="Stroke" Value="{ThemeResource ControlStrongStrokeColorDefaultBrush}" />
            <Setter Property="StrokeThickness" Value="1" />
        </Style>
        <Style x:Key="ModuleCellNotCountedStyle" TargetType="Rectangle" BasedOn="{StaticResource ModuleCellPendingStyle}">
            <!-- Gate 1 第二轮 I2-7：样式里写 StrokeDashArray 在本仓没有先例（两处先例都在代码里赋，DomainsSection.xaml.cs:395、:866）。
                 构建报错就退到代码里赋——ModuleCellVm 加 DoubleCollection? Dash，模板改成 StrokeDashArray="{x:Bind Cells[i].Dash}"；
                 不计的格给 new DoubleCollection { 2, 2 }、其余给 null，这一行删掉。由实施者构建时验证 -->
            <Setter Property="StrokeDashArray" Value="2,2" />
        </Style>
        <!-- 标题行切换钮的选中态（写法同 FileViewPane.xaml 的 TreeItemActiveStyle）：页内作用域，代码侧经本分区的 Resources 取（8.5） -->
        <Style x:Key="ModuleViewOnStyle" TargetType="Button" BasedOn="{StaticResource QuietButtonStyle}">
            <Setter Property="Background" Value="{ThemeResource CardBackgroundFillColorSecondaryBrush}" />
            <Setter Property="Foreground" Value="{ThemeResource AccentTextFillColorPrimaryBrush}" />
            <Setter Property="BorderBrush" Value="{ThemeResource AccentFillColorDefaultBrush}" />
            <Setter Property="BorderThickness" Value="1" />
        </Style>
        <!-- 形态 C：看板列（次级底、无描边）与条目里的小点（与流水线条阶段点同字形同画刷） -->
        <Style x:Key="ModuleColumnStyle" TargetType="Border" BasedOn="{StaticResource CardBorderStyle}">
            <Setter Property="Background" Value="{ThemeResource CardBackgroundFillColorSecondaryBrush}" />
            <Setter Property="BorderThickness" Value="0" />
            <Setter Property="Padding" Value="12" />
        </Style>
        <Style x:Key="ModuleDotCompleteStyle" TargetType="FontIcon">
            <Setter Property="FontFamily" Value="{ThemeResource SymbolThemeFontFamily}" />
            <Setter Property="FontSize" Value="12" />
            <Setter Property="Foreground" Value="{ThemeResource SystemFillColorSuccessBrush}" />
        </Style>
        <Style x:Key="ModuleDotProgressStyle" TargetType="FontIcon" BasedOn="{StaticResource ModuleDotCompleteStyle}">
            <Setter Property="Foreground" Value="{ThemeResource AccentFillColorDefaultBrush}" />
        </Style>
        <Style x:Key="ModuleDotPendingStyle" TargetType="FontIcon" BasedOn="{StaticResource ModuleDotCompleteStyle}">
            <Setter Property="Foreground" Value="{ThemeResource TextFillColorSecondaryBrush}" />
        </Style>
    </UserControl.Resources>

    <local:SectionBox x:Name="Box" Prefix="Modules">
        <StackPanel Spacing="8">
            <!-- 加载 / 空 / 读不到 / 出错 -->
            <local:StatePanel
                x:Name="State"
                Visibility="Collapsed" />

            <!-- 三种形态占同一格，按当前形态只显示一个 -->
            <Grid>
                <!-- 形态 B 进度卡片 -->
                <ItemsRepeater
                    x:Name="Cards"
                    AutomationProperties.AutomationId="ModulesGrid"
                    AutomationProperties.AccessibilityView="Control"
                    Visibility="Collapsed">
                    <ItemsRepeater.Layout>
                        <local:AdaptiveGridLayout MinItemWidth="280" ColumnSpacing="12" RowSpacing="12" />
                    </ItemsRepeater.Layout>
                    <ItemsRepeater.ItemTemplate>
                        <!-- 卡模板见 8.2（v1.3 原样） -->
                    </ItemsRepeater.ItemTemplate>
                </ItemsRepeater>

                <!-- 形态 A 清单表 -->
                <ItemsRepeater
                    x:Name="List"
                    AutomationProperties.AutomationId="ModulesList"
                    AutomationProperties.AccessibilityView="Control"
                    Visibility="Collapsed">
                    <ItemsRepeater.Layout>
                        <StackLayout />
                    </ItemsRepeater.Layout>
                    <ItemsRepeater.ItemTemplate>
                        <DataTemplate x:DataType="vm:ModuleRowVm">
                            <!-- Tag = 行号（该行在当前可见清单里的位置）：带 x:DataType 的模板根没有 DataContext，OnRowExpanding / OnRowCollapsed 按 Tag 认行；
                                 Tag 写在 IsExpanded 前面（Gate 1 第二轮 I2-4）：容器回收复用时若 Collapsed 同步触发，处理器读到的已经是新一行的 Tag；
                                 IsExpanded 绑到 VM 的 IsOpen——重赋 ItemsSource 时被回收复用的行不会带着旧的开合状态；
                                 可读名 = 名称 + 状态词 + 域 + 段完成数（Expander 缺省拿正文当名字） -->
                            <Expander
                                Tag="{x:Bind Index}"
                                IsExpanded="{x:Bind IsOpen}"
                                Expanding="OnRowExpanding"
                                Collapsed="OnRowCollapsed"
                                AutomationProperties.Name="{x:Bind AccessibleName}"
                                HorizontalAlignment="Stretch"
                                HorizontalContentAlignment="Stretch"
                                Margin="0,0,0,4">
                                <Expander.Header>
                                    <Grid ColumnSpacing="10">
                                        <Grid.ColumnDefinitions>
                                            <ColumnDefinition Width="Auto" />
                                            <ColumnDefinition Width="Auto" />
                                            <ColumnDefinition Width="*" />
                                            <ColumnDefinition Width="Auto" />
                                            <ColumnDefinition Width="Auto" />
                                        </Grid.ColumnDefinitions>
                                        <TextBlock
                                            Grid.Column="0"
                                            Text="{x:Bind Name}"
                                            Style="{StaticResource BodyTextBlockStyle}"
                                            MaxWidth="260"
                                            TextWrapping="NoWrap"
                                            TextTrimming="CharacterEllipsis"
                                            ToolTipService.ToolTip="{x:Bind NameTip}"
                                            VerticalAlignment="Center" />
                                        <TextBlock
                                            Grid.Column="1"
                                            Text="{x:Bind Domain}"
                                            Style="{StaticResource HintTextBlockStyle}"
                                            TextWrapping="NoWrap"
                                            TextTrimming="CharacterEllipsis"
                                            Visibility="{x:Bind DomainVis}"
                                            VerticalAlignment="Center" />
                                        <TextBlock
                                            Grid.Column="3"
                                            Text="{x:Bind SegCount}"
                                            Style="{StaticResource HintTextBlockStyle}"
                                            TextWrapping="NoWrap"
                                            Visibility="{x:Bind SegCountVis}"
                                            VerticalAlignment="Center" />
                                        <ContentControl
                                            Grid.Column="4"
                                            IsTabStop="False"
                                            Content="{x:Bind Status}"
                                            ContentTemplate="{StaticResource ChipTemplate}"
                                            VerticalAlignment="Center" />
                                    </Grid>
                                </Expander.Header>
                                <TextBlock
                                    AutomationProperties.AutomationId="ModulesDetailText"
                                    Text="{x:Bind DetailLine}"
                                    Style="{StaticResource HintTextBlockStyle}"
                                    TextWrapping="Wrap"
                                    IsTextSelectionEnabled="True" />
                            </Expander>
                        </DataTemplate>
                    </ItemsRepeater.ItemTemplate>
                </ItemsRepeater>

                <!-- 形态 C 状态看板：三列 × 三行的格子，宽态三列并排、窄态上下排（8.4）。
                     RowSpacing 由 ApplyBoardLayout 按宽窄设（宽态 0、窄态 12，Gate 1 第二轮 I2-8）：宽态三块都在第 0 行，空着的第 1、2 行不该再占行距 -->
                <local:AutomationGrid
                    x:Name="Board"
                    AutomationProperties.AutomationId="ModulesBoard"
                    ColumnSpacing="12"
                    RowSpacing="0"
                    Visibility="Collapsed">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="*" />
                    </Grid.ColumnDefinitions>
                    <Grid.RowDefinitions>
                        <RowDefinition Height="Auto" />
                        <RowDefinition Height="Auto" />
                        <RowDefinition Height="Auto" />
                    </Grid.RowDefinitions>
                    <!-- 第一列：进行中。另两列（ColPending / ColComplete）结构逐字相同，只换 x:Name、AutomationId 后缀、Grid.Column -->
                    <Border
                        x:Name="ColInProgress"
                        Grid.Column="0"
                        Grid.Row="0"
                        Style="{StaticResource ModuleColumnStyle}">
                        <StackPanel Spacing="8">
                            <StackPanel Orientation="Horizontal" Spacing="8">
                                <TextBlock
                                    x:Name="ColInProgressTitle"
                                    AutomationProperties.AutomationId="ModulesColInProgressTitle"
                                    Style="{StaticResource BodyStrongTextBlockStyle}"
                                    VerticalAlignment="Center" />
                                <Border Style="{StaticResource ChipBorderStyle}" VerticalAlignment="Center">
                                    <TextBlock
                                        x:Name="ColInProgressCount"
                                        AutomationProperties.AutomationId="ModulesColInProgressCount"
                                        Style="{StaticResource ChipPlainStyle}" />
                                </Border>
                            </StackPanel>
                            <ItemsRepeater
                                x:Name="ColInProgressList"
                                AutomationProperties.AutomationId="ModulesColInProgress"
                                AutomationProperties.AccessibilityView="Control"
                                Visibility="Collapsed">
                                <ItemsRepeater.Layout>
                                    <StackLayout />
                                </ItemsRepeater.Layout>
                                <ItemsRepeater.ItemTemplate>
                                    <!-- 三列各写一份内容相同的内联模板（布局约定：一个 DataTemplate 实例不能给多个 ItemsRepeater 当 ItemTemplate） -->
                                    <DataTemplate x:DataType="vm:ModuleTileVm">
                                        <local:AutomationContentControl AutomationProperties.Name="{x:Bind AccessibleName}">
                                            <Border Style="{StaticResource ModuleCardStyle}">
                                                <StackPanel Spacing="4">
                                                    <TextBlock
                                                        Text="{x:Bind Name}"
                                                        Style="{StaticResource BodyTextBlockStyle}"
                                                        TextWrapping="NoWrap"
                                                        TextTrimming="CharacterEllipsis"
                                                        ToolTipService.ToolTip="{x:Bind NameTip}" />
                                                    <local:AutomationStackPanel
                                                        Orientation="Horizontal"
                                                        Spacing="8"
                                                        AutomationProperties.Name="{x:Bind TrackName}">
                                                        <StackPanel Orientation="Horizontal" Spacing="5" VerticalAlignment="Center">
                                                            <FontIcon Style="{x:Bind Dots[0].Style}" Glyph="{x:Bind Dots[0].Glyph}" Visibility="{x:Bind Dots[0].Vis}" />
                                                            <FontIcon Style="{x:Bind Dots[1].Style}" Glyph="{x:Bind Dots[1].Glyph}" Visibility="{x:Bind Dots[1].Vis}" />
                                                            <FontIcon Style="{x:Bind Dots[2].Style}" Glyph="{x:Bind Dots[2].Glyph}" Visibility="{x:Bind Dots[2].Vis}" />
                                                            <FontIcon Style="{x:Bind Dots[3].Style}" Glyph="{x:Bind Dots[3].Glyph}" Visibility="{x:Bind Dots[3].Vis}" />
                                                            <FontIcon Style="{x:Bind Dots[4].Style}" Glyph="{x:Bind Dots[4].Glyph}" Visibility="{x:Bind Dots[4].Vis}" />
                                                        </StackPanel>
                                                        <TextBlock
                                                            Text="{x:Bind SegCount}"
                                                            Style="{StaticResource HintTextBlockStyle}"
                                                            TextWrapping="NoWrap"
                                                            Visibility="{x:Bind SegCountVis}"
                                                            VerticalAlignment="Center" />
                                                    </local:AutomationStackPanel>
                                                </StackPanel>
                                            </Border>
                                        </local:AutomationContentControl>
                                    </DataTemplate>
                                </ItemsRepeater.ItemTemplate>
                            </ItemsRepeater>
                            <!-- 说明句两个元素、同一时刻最多一个可见（D-PM-6 第 3 条）：真实个数为 0 → Empty；真实个数 > 0 而可见条目为 0 → Folded；有可见条目 → 两个都 Collapsed -->
                            <TextBlock
                                x:Name="ColInProgressEmpty"
                                AutomationProperties.AutomationId="ModulesColInProgressEmpty"
                                Style="{StaticResource HintTextBlockStyle}"
                                TextWrapping="Wrap"
                                Visibility="Collapsed" />
                            <TextBlock
                                x:Name="ColInProgressFolded"
                                AutomationProperties.AutomationId="ModulesColInProgressFolded"
                                Style="{StaticResource HintTextBlockStyle}"
                                TextWrapping="Wrap"
                                Visibility="Collapsed" />
                        </StackPanel>
                    </Border>
                </local:AutomationGrid>
            </Grid>

            <!-- 展开全部（三种形态共用） -->
            <Button
                x:Name="ShowAllBtn"
                AutomationProperties.AutomationId="ModulesShowAllBtn"
                Style="{StaticResource QuietButtonStyle}"
                HorizontalAlignment="Left"
                Click="OnShowAllClick"
                Visibility="Collapsed" />
        </StackPanel>
    </local:SectionBox>
</UserControl>
```

骨架里 B 的卡模板与 v1.3 定稿逐字相同（`ModuleCardVm` + `AutomationContentControl` + 五个 `Rectangle Grid.Column="0…4"`），只在芯片的 `ContentControl` 上按 Gate 1 W-3 补了 `IsTabStop="False"`；完整写法见 8.2。

#### 8.1 共用部分（三种形态共用，只写一次）

**取数与状态机**

| 项 | 规定 |
|----|------|
| 取数 | `Services.Api.GetPipelineAsync(_projectId)`；`SetRow(row, reason)` 里 `row != null` 就 `_ = LoadAsync()`（`HistorySection.xaml.cs:65-69` 同款；不可读行也取——目录没了服务端返回 `no-index`，`PipelineBarSection.xaml.cs:5` 的口径） |
| 字段 | `_host`、`_projectId`、`_pipe`（最近一次成功且 `Modules != null` 的 `PipelineResult`）、`_sorted`（排好序的模块清单）、`_showAll`、`_hasContent`、`_loadSeq`、`_alive`（`_loadSeq` / `_alive` 的用法同 `PipelineBarSection.xaml.cs:24-25`、`:35-41`、`:58-80`）、`_openIndex`（清单表展开着的行号，-1 = 没有）、`_viewHooked`、`_windowResizeHooked`、`_boardWide`（缺省 true，与 XAML 的宽态一致）、`_boardApplyQueued` |
| 构造 | `InitializeComponent()`；`Box.Title = S("Modules.Title")`；`State.Prefix = "Modules"`；`BuildTools()`（见 8.5）；三列标题赋一次（`ColInProgressTitle.Text = S("Modules.StatusInProgress")` 等——语言切换走整页重建，新实例自然换语言）；`Board.SizeChanged += (_, _) => QueueBoardLayout();`；`Loaded` / `Unloaded` 成对做三件事：`_alive` 置位、订阅 / 退订 `Services.Shell.ModuleLayoutChanged`、订阅 / 退订 `Services.Window.SizeChanged`（先例 `HistorySection.xaml.cs:53-54`、`SettingsPage.xaml.cs:21-22`、`AddProjectPage.xaml.cs:45-55`、`:119-126`） |
| 排序 | 与 Vue 同一条规则：`pipe.Modules` 按进行中 → 未开始 → 已完成做**稳定排序**（同状态保持声明次序，不需要另记序号），结果记作 `_sorted`。**投影的 `Index` = 该条在当前可见清单 `visible` 里的行号（从 0 起）**——三种投影同一定义（Gate 1 第二轮 I2-4 统一）：清单表拿它当 `Expander.Tag` 并给 `List.TryGetElement` 用；进度卡片与看板条目带着它但不作标识用。前 10 行的行号在点「展开全部」、切换形态前后都不变，所以展开着的行按行号就能找回 |
| 折叠 | `visible = _showAll ? _sorted : _sorted.Take(10)`；三种形态都只给 `visible` 建投影；`ModulesShowAllBtn` 在 `_sorted.Count > visible.Count` 时出现。看板的列头计数数的是 `_sorted` 全量（D-PM-6） |
| `LoadAsync` | `seq = ++_loadSeq`；`_openIndex = -1`；还没有内容时 `State.Load()` 并只显示状态面板；取数；`!_alive \|\| seq != _loadSeq` 的结果丢弃；成功 → `Render`；抛错 → `_hasContent` 为真时只发 `_host.ShowMsg(InfoBarSeverity.Error, S("Modules.LoadFailed", FailureText.Short(e, …)))`，否则 `var (text, sub) = FailureText.Panel(e, …); State.Fail(text, sub)`（`Views/FailureText.cs:14-25`）。两种都不替换已有内容 |
| `Render` | `pipe.Modules == null` → `Visibility = Collapsed` 并返回（老服务端）。否则记 `_pipe`、排序；零模块 → `State.Empty(...)`、只显示状态面板；有内容 → `_hasContent = true`、`ApplyLayout()` |
| `ApplyLayout` | **三种形态共用的唯一出口**。取 `Services.Shell.CurrentModuleLayout`，`Cards` / `List` / `Board` 三个容器只让对应的一个 `Visible`，给它的数据源赋当前 `visible` 的投影（`Cards.ItemsSource` = `List<ModuleCardVm>`；`List.ItemsSource` = `List<ModuleRowVm>`；三列各自的 `ItemsSource` = 该列的 `List<ModuleTileVm>`、计数与两种说明句，8.4）；汇总文字；按钮文字与可见性；`State.State = PanelState.None`。条目都是数据对象 + 模板，重赋 `ItemsSource` 不受「UIElement 条目重赋会崩」那条约定影响（README `:163-166`） |
| `OnModuleLayoutChanged` | 壳事件（参数 cards / list / board）：`UpdateViewButtons()`；`_hasContent` 为真就 `ApplyLayout()`——**不重取**，`_pipe`、`_showAll`、`_openIndex` 原样复用（切回清单表时按 `_openIndex` 把原先那行重新翻开） |
| `OnShowAllClick` | `_showAll = true`；`ApplyLayout()`（全部条目出现、按钮 `Collapsed`）。不重取，不动 `_openIndex` |
| `CaptureState` | 返回 null：没有需要回放的状态；重进分区回到折叠 |

**四态**（三种形态相同）

| 态 | `StatePanel.State` | 文案 | 其它元素 |
|----|--------------------|------|---------|
| 加载 | `Loading` | `Common.Loading`（面板缺省，`StatePanel.xaml.cs:102`） | 三种形态的容器 / 汇总 / 按钮全部 Collapsed |
| 空（`reason` null / `no-modules`） | `Empty` | `Modules.Empty` | 同上 |
| 读不到（`no-index` / `bad-yaml` / 其它） | `Empty` | `Modules.Unreadable`（n1 = `Pipeline.NoIndex` / `Pipeline.BadYaml`） | 同上 |
| 首次失败 | `Failed` | `FailureText.Panel` 的口径（`Views/FailureText.cs:19-25`）：引擎不可用（503）→ 主文本 `PageList.EngineDown` + 副文本 = 服务端短句（与文档分区一致，`Program.cs:3924` 的先例）；其它服务端拒绝 → 短句本身；非服务端异常 → `Common.RequestFailed`。不发消息条；`Modules.LoadFailed` 只用在「重取失败且已有内容」那条消息上 | 同上 |
| 有内容 | `None` | 汇总 + 当前形态的正文（+ 按钮） | 状态面板整块收起 |
| 不显示（`Modules == null`） | — | `Visibility = Collapsed`，整区不在 UIA 树 | |

**标题行在加载 / 空 / 读不到 / 出错四态下都完整存在**（标题 + 切换条；汇总 TextBlock 只有有内容才 `Visible`）。

**空态文案**：`reason == "bad-yaml"` → `S("Modules.Unreadable", S("Pipeline.BadYaml"))`；`reason` 为 null 或 `"no-modules"` → `S("Modules.Empty")`；其它 → `S("Modules.Unreadable", S("Pipeline.NoIndex"))`。

#### 8.2 形态 B 进度卡片（缺省；沿用 v1.3）

有内容态：自适应网格的模块卡（每张不窄于 280 逻辑像素、末行靠左），卡上是名称、状态芯片、域标注、一条五格分段进度条（设计｜Gate 1｜后端｜前端｜Gate 2）和「x/y 段完成」；不计的段画成虚线空心格，有不计的段才多一行不计入句。卡没有展开交互。

- **卡模板**（`Cards` 的 `ItemTemplate`；与 v1.3 逐字相同，仅芯片一行按 W-3 多了 `IsTabStop="False"`）：

```xml
<DataTemplate x:DataType="vm:ModuleCardVm">
    <local:AutomationContentControl
        AutomationProperties.Name="{x:Bind AccessibleName}"
        HorizontalContentAlignment="Stretch"
        VerticalContentAlignment="Stretch">
        <Border Style="{StaticResource ModuleCardStyle}">
            <StackPanel Spacing="8">
                <Grid ColumnSpacing="8">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="Auto" />
                    </Grid.ColumnDefinitions>
                    <TextBlock
                        Text="{x:Bind Name}"
                        Style="{StaticResource BodyTextBlockStyle}"
                        TextWrapping="NoWrap"
                        TextTrimming="CharacterEllipsis"
                        ToolTipService.ToolTip="{x:Bind NameTip}"
                        VerticalAlignment="Center" />
                    <ContentControl
                        Grid.Column="1"
                        IsTabStop="False"
                        Content="{x:Bind Status}"
                        ContentTemplate="{StaticResource ChipTemplate}"
                        VerticalAlignment="Center" />
                </Grid>
                <TextBlock
                    Text="{x:Bind Domain}"
                    Style="{StaticResource HintTextBlockStyle}"
                    TextWrapping="NoWrap"
                    TextTrimming="CharacterEllipsis"
                    Visibility="{x:Bind DomainVis}" />
                <local:AutomationGrid ColumnSpacing="3" AutomationProperties.Name="{x:Bind TrackName}">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="*" />
                    </Grid.ColumnDefinitions>
                    <Rectangle Grid.Column="0" Height="8" RadiusX="2" RadiusY="2" Style="{x:Bind Cells[0].Style}" ToolTipService.ToolTip="{x:Bind Cells[0].Tip}" />
                    <Rectangle Grid.Column="1" Height="8" RadiusX="2" RadiusY="2" Style="{x:Bind Cells[1].Style}" ToolTipService.ToolTip="{x:Bind Cells[1].Tip}" />
                    <Rectangle Grid.Column="2" Height="8" RadiusX="2" RadiusY="2" Style="{x:Bind Cells[2].Style}" ToolTipService.ToolTip="{x:Bind Cells[2].Tip}" />
                    <Rectangle Grid.Column="3" Height="8" RadiusX="2" RadiusY="2" Style="{x:Bind Cells[3].Style}" ToolTipService.ToolTip="{x:Bind Cells[3].Tip}" />
                    <Rectangle Grid.Column="4" Height="8" RadiusX="2" RadiusY="2" Style="{x:Bind Cells[4].Style}" ToolTipService.ToolTip="{x:Bind Cells[4].Tip}" />
                </local:AutomationGrid>
                <TextBlock Text="{x:Bind SegCount}" Style="{StaticResource HintTextBlockStyle}" TextWrapping="NoWrap" Visibility="{x:Bind SegCountVis}" />
                <TextBlock Text="{x:Bind Skipped}" Style="{StaticResource HintTextBlockStyle}" TextWrapping="Wrap" Visibility="{x:Bind SkippedVis}" />
            </StackPanel>
        </Border>
    </local:AutomationContentControl>
</DataTemplate>
```

- **行投影 `ModuleCardVm`**（放分区文件内，只读）：

| 属性 | 内容 |
|------|------|
| `Index` | 该条在当前可见清单里的行号（从 0 起；§8.1 的统一定义，Gate 1 第二轮 I2-4）。卡与看板条目带着它但不作标识用 |
| `Name` / `NameTip` | 显示名（`name` 为 null → `Modules.Unnamed`）；提示 = 全名，未命名时 null（空串会弹空白提示框，`ChipElement.cs:22` 同理） |
| `Domain` / `DomainVis` | 域标注；null → `Collapsed` |
| `Status` | `ChipVm`（文字 = 状态词）：已完成 `ChipOkBorderStyle` + `ChipOkStyle`；未开始 `ChipBorderStyle` + `ChipPlainStyle`；进行中 `ChipAttentionBorderStyle` + `ChipAttentionStyle`（新增的一对，见 8.7） |
| `Cells` | 5 个 `ModuleCellVm(Tip, Style)`：`Tip` =「段标题 · 状态词」或「段标题 · 不计入短语」（经格式键 `S("Pipeline.StageTip", 标题, 词)` 拼出，键值 `{n1} · {n2}`；Vue 用模板字符串拼出同一句）；`Style` = 四个格样式之一，按 `status`（null → 不计）从分区 `Resources` 取（先例 `PipelineBarSection.xaml.cs:99-103`） |
| `TrackName` | 进度条可达名称 = 五个 `Tip` 用「 · 」连接 |
| `SegCount` / `SegCountVis` | `S("Modules.SegCount", done, counted)`；`counted` 为 0 → `Collapsed` |
| `Skipped` / `SkippedVis` | `S("Modules.SegSkipped", n)`，n = `stages` 里 `status == null` 的个数；0 → `Collapsed` |
| `AccessibleName` | 名称、状态词、域、段完成数、不计入句依次用空格接起来，空片段跳过（同 `HistoryRowVm.AccessibleName`，`HistorySection.xaml.cs:29`） |

#### 8.3 形态 A 清单表

有内容态：一个 `ItemsRepeater`（`ModulesList`）里一行一个模块，行是系统 `Expander`（历史区同款，`HistorySection.xaml:44-86`）。头行五格：名称（最宽 260，超出省略，悬停给全名）｜ 域标注 ｜ 弹性空格 ｜「x/y 段完成」｜ 状态芯片；系统箭头由 `Expander` 模板提供，在头行最左（不为挪箭头重模板，同历史区的取舍，`HistorySection.xaml:13-14`）。展开内容是一段 `HintTextBlockStyle` 的文字 = `DetailLine`（句式同 Vue 的 `detailLine`：五段各写「段标题 状态词」，段间 ` · `）。不计的段写在内，所以清单表不单出不计入句。

- **行投影 `ModuleRowVm`**（放分区文件内，只读）：`Index`（该行在当前可见清单里的行号，从 0 起——§8.1 的统一定义；`Expander.Tag` 与 `List.TryGetElement` 用的都是它）、`IsOpen`（建投影时 `Index == _openIndex`）、`Name` / `NameTip`、`Domain` / `DomainVis`、`Status`（`ChipVm`，三种芯片同 8.2）、`SegCount` / `SegCountVis`、`DetailLine`、`AccessibleName`（名称、状态词、域、段完成数依次用空格接起来，空片段跳过）。
- **开合与互斥**（`HistorySection.xaml.cs:159-171` 的做法再加一条收起的事件）：
  - 模板上 `IsExpanded="{x:Bind IsOpen}"`：每次 `ApplyLayout` 都新建投影，被回收复用的 `Expander` 会按新投影重设开合——数据重取后不会有一行带着旧状态开着。
  - `OnRowExpanding`：行号取自 `Expander.Tag`；记下 `_openIndex`；上一行若还在树上（`List.TryGetElement(previous)`）且展开着就 `IsExpanded = false`。同一时刻只有一行展开。先例的两道短路照抄（`HistorySection.xaml.cs:165`）：`previous < 0` 或 `previous == index` 就返回——切回清单表时展开着的那一行由绑定重新翻开，可能再触发一次 `Expanding`，不能把自己合上。
  - `OnRowCollapsed`：被收起的行号（取自 `Expander.Tag`）等于 `_openIndex` 就置 -1（用户自己合上这一行之后，下一次 `ApplyLayout` 不会再把它翻开）。投影每次 `ApplyLayout` 都新建，没有 VM 可回写——改的是分区字段 `_openIndex`。
  - `Tag="{x:Bind Index}"` 在模板里写在 `IsExpanded` 之前（骨架 §8.0）：容器回收复用时如果 `Collapsed` 同步触发，处理器读到的 Tag 已经是新一行的（这一点没有在真机验证，是一行成本的保险，Gate 1 第二轮 I2-4）。
- **规则**：数据重取成功后 `_openIndex = -1`、所有行合上；形态来回切、点「展开全部」不改 `_openIndex`（前 10 行的行号不变）——原先展开着的行仍展开，PM-15 / PM-16 断言；折叠时只给前 10 行建投影。
- **操作**：行头开合（系统 `Expander`，键盘可达：Tab 停在行头、回车 / 空格开合；UIA 走 ExpandCollapse 模式，`README.md:202-203`）；「展开全部」同共用部分。没有别的交互。

#### 8.4 形态 C 状态看板

有内容态：一个 `AutomationGrid`（`ModulesBoard`）里三列，列序固定「进行中 ｜ 未开始 ｜ 已完成」。每列是一块 `ModuleColumnStyle` 的 `Border`（次级底、圆角 8、内距 12、无描边），里面自上而下：列头（`BodyStrongTextBlockStyle` 的状态词 + 一枚 `ChipBorderStyle` 计数胶囊）、条目清单（`ItemsRepeater` + `StackLayout`）、两种说明句（空列句 / 折叠句，同一时刻最多一个可见，都有条目时都 Collapsed）。条目是一张小卡（`ModuleCardStyle`，底与描边同分区外壳）：第一行名称，第二行小点行 + 「x/y 段完成」。

- **条目投影 `ModuleTileVm`**（放分区文件内，只读）：

| 属性 | 内容 |
|------|------|
| `Index`、`Name` / `NameTip` | 同 8.2 |
| `Dots` | 5 个 `ModuleDotVm(Vis, Style, Glyph)`，按 `stages` 固定五项各一个槽：该段计入 → `Visible`，`Style` 取三个点样式之一（`complete` → `ModuleDotCompleteStyle`，`in_progress` → `ModuleDotProgressStyle`，其余 → `ModuleDotPendingStyle`），`Glyph` = `\uE930` / `\uEA3B` / `\uEA3A`（与流水线条阶段点同一组字形，`PipelineBarSection.xaml.cs:102`）；不计 → `Collapsed` |
| `TrackName` | 小点行的可达名称 = 五段「段标题 · 状态词或不计入」用「 · 」连接（与 B 的进度条、Vue 的小点行**同一句**，不计的段也在内） |
| `SegCount` / `SegCountVis` | 同 8.2 |
| `AccessibleName` | 名称、状态词、段完成数依次用空格接起来，空片段跳过（**不含域**） |

- **列的装配**（在 `ApplyLayout` 里）：对每列——`total` = 该状态在 `_sorted` 里的个数，计数 `Text = total.ToString()`；`items` = `visible` 里该状态的条目（列内次序 = 排序结果），`ItemsSource = items`；说明句按 `items.Count` 与 `total` 三选一（D-PM-6 第 3 条，Gate 1 第二轮 W2-3）：`items.Count > 0` → 清单 `Visible`、两个说明句都 `Collapsed`；`items.Count == 0 && total > 0`（被折叠截空）→ 清单 `Collapsed`、折叠句 `Visible` 且 `Text = S("Modules.ColFolded", total)`、空列句 `Collapsed`；`total == 0`（真的是空列）→ 清单 `Collapsed`、空列句 `Visible` 且 `Text = S("Modules.ColEmptyInProgress")` / `S("Modules.ColEmptyPending")` / `S("Modules.ColEmptyComplete")`（按列取其一）、折叠句 `Collapsed`。**列都保留**：真空列说明「这里是没有，不是坏了」，被折叠截空的列说明「不是没有，是被折叠了」，后者的 N 与列头计数是同一个数。
- **条目里不放域标注、不放不计入句**（D-PM-9 的取舍）；条目不可点、不可聚焦、没有悬停变色。
- **窄窗折行**（照 `Views/AddProjectPage.xaml.cs:40-83` 的做法）：
  1. XAML 里 `Board` 声明三列（`*`,`*`,`*`）与三行（`Auto` ×3），三个列面板初始摆在第 0 行的第 0 / 1 / 2 列（宽态）。
  2. 触发源 = `Board.SizeChanged` + 外壳 `Services.Window.SizeChanged`（Loaded / Unloaded 成对订阅）；变更本体经 `DispatcherQueue.TryEnqueue` 推迟一拍（`AddProjectPage.xaml.cs:60-69`；README `:177-178`「点击 / 布局回调里重建要推迟到下一拍」）。
  3. `ApplyBoardLayout()`：`width = Board.ActualWidth`，`width <= 0` 直接返回；`wide = width >= 720`（看板自身宽度，不是窗宽——左侧窗格占 216，窗宽 ≠ 内容宽，`AddProjectPage.xaml.cs:57-59` 的同样理由）；`wide == _boardWide` 就不动；否则对第 i 个列面板设 `Grid.SetColumn(col, wide ? i : 0)`、`Grid.SetColumnSpan(col, wide ? 1 : 3)`、`Grid.SetRow(col, wide ? 0 : i)`，再记 `_boardWide = wide`。只改附属属性、不改 `ColumnDefinitions`（那个先例里「布局回调里直接改列定义会楔住重排」的坑，`AddProjectPage.xaml.cs:25-26`）。**同时设 `Board.RowSpacing = wide ? 0 : 12`**（普通属性，不是改集合；Gate 1 第二轮 I2-8）：`Board` 声明了三行，宽态三块都在第 0 行、第 1、2 行是空的——空行是否仍计入行距没有在真机验证过，宽态置 0 就不会在列的下方多出一条空隙再接「展开全部」，窄态置 12 上下排才有间距；XAML 里的初值因此是 `RowSpacing="0"`（与宽态一致，§8.0 骨架）。由实施者构建时在真机看一眼两种状态的间距。
  4. 折成一列后三块上下排、次序不变；调宽后恢复三列。

#### 8.5 标题行切换条、壳层联动与设置页

**标题行切换条**（代码建、赋给 `Box.Tools`；先例 `DomainsSection.xaml.cs:69-76`）

- `BuildTools()`：建一个横向 `local:AutomationStackPanel`（`Spacing="10"`，`AutomationProperties.SetAutomationId(…, "ModulesViewSwitch")`），里面两样：
  1. **汇总行**：代码建一个 `TextBlock`（`Style` = 应用级 `HintTextBlockStyle`，`TextWrapping = NoWrap`），`AutomationProperties.SetAutomationId(…, "ModulesSummary")`，无内容时 `Collapsed`（v1.3 原样）。
  2. **三个钮**：依次「进度卡片 / 清单表 / 状态看板」。每个是 `new Button { Style = QuietButtonStyle 或 ModuleViewOnStyle, Padding = new Thickness(8, 3, 8, 3), FontSize = 12, Content = S("Modules.LayoutCards" / "LayoutList" / "LayoutBoard"), Tag = "cards" / "list" / "board" }`；`AutomationProperties.SetAutomationId` = `ModulesViewCardsBtn` / `ModulesViewListBtn` / `ModulesViewBoardBtn`；`AutomationProperties.SetItemStatus(btn, 选中的 ? "on" : "off")`；`Click += OnViewClick`。
- `UpdateViewButtons()`：按 `Services.Shell.CurrentModuleLayout` 给三钮换 Style（选中 = `ModuleViewOnStyle`，其余 = 应用级 `QuietButtonStyle`）并设 `ItemStatus`。**`ModuleViewOnStyle` 是本分区的页内资源（§8.0 骨架的 `<UserControl.Resources>`），从分区的 `Resources` 取**：`private Style ViewOnStyle => (Style)Resources["ModuleViewOnStyle"];`——先例 `FileViewPane.xaml.cs:98` 的 `TreeItemActiveStyle` 与 `:276` 的用法（那个样式的注释写明「页内作用域，代码侧经本 Resources 取」，`Views/Controls/FileViewPane.xaml:18`）。**不能**照 `SettingsPage.xaml.cs:208-210` 的 `ChoiceStyle` 去翻 `Application.Current.Resources`：应用级字典里看不到分区自己资源里的样式（Gate 1 第二轮 W2-2——v1.4 的取法与骨架的归属对不上，照字面实现会取不到）。构造时（`BuildTools()` 建好三钮后）、壳事件到达时各调一次。
- `OnViewClick(sender, e)`：`Tag` 转字符串 → `SwitchViewAsync(view)`。
- `SwitchViewAsync(view)`：`view == Services.Shell.CurrentModuleLayout` 直接返回；否则 `try { await Services.Shell.SetModuleLayoutAsync(view); } catch (Exception e) { _host.ShowMsg(InfoBarSeverity.Error, S("Modules.LayoutSaveFailed", FailureText.Short(e, "功能模块形态保存失败"))); }`——成功时壳事件回来触发 `OnModuleLayoutChanged`，界面就地换形态，不发成功消息条（界面变化本身就是反馈）；失败时形态不变、页面消息条给一句错误。`FailureText.Short` 的第二个参数只进诊断日志，行尾照例带 `// i18n-ignore: 诊断日志（不上屏）`（先例 `PipelineBarSection.xaml.cs:77`）。

**壳层：`ShellViewModel` 增形态事实源与事件**（`engine/gui-winui/ViewModels/ShellViewModel.cs`；加下面几个成员，再给 `NoteSettings` 多一句（见下）；主题 / 语言那几行不动）

```csharp
/// <summary>功能模块显示形态已变化事件（参数 cards|list|board）——已打开的详情页分区就地换形态；设置页选中态联动。</summary>
public event EventHandler<string>? ModuleLayoutChanged;

/// <summary>显示形态唯一事实源（cards|list|board；settings.moduleLayout 缺省 cards，server.js / engine.js 实读）。</summary>
public string CurrentModuleLayout { get; private set; } = "cards";

/// <summary>形态即时应用（不落库）：值没变就不发事件——NoteSettings 每次取设置都会走到这里。壳事件从这里发出。</summary>
public void ApplyModuleLayoutLocal(string layout)
{
    var next = layout is "list" or "board" ? layout : "cards";
    if (next == CurrentModuleLayout) return;
    CurrentModuleLayout = next;
    ModuleLayoutChanged?.Invoke(this, CurrentModuleLayout);
}

/// <summary>先落库成功再应用（PUT /api/settings {moduleLayout}）——与 SetThemeAsync 的次序相反是有意的：
/// 本项要求失败有提示，所以异常原样抛给调用方；SetThemeAsync 的落盘失败只记日志（PersistThemeAsync）。
/// 「应用」落在 NoteSettings 里（它多了一句合流，见下），这里不用再调 ApplyModuleLayoutLocal。</summary>
public async Task SetModuleLayoutAsync(string layout)
{
    var r = await Services.Api.PutSettingsAsync(new { moduleLayout = layout });
    NoteSettings(r);
}
```

- **`NoteSettings` 里加一句合流**（Gate 1 第二轮 I2-3）：`ShellViewModel.cs:100-104` 的 `NoteSettings(updated)` 在 `CurrentSettings = updated;` 之后加 `ApplyModuleLayoutLocal(updated.ModuleLayoutOrCards);`。它本来就是「页面每次取到 / 保存 settings 后回填」的唯一入口（方法注释 `:99`）——列表页刷新（`ProjectListViewModel.cs:263`）、详情页并行取设置（`ProjectDetailPage.xaml.cs:233`）、设置页的加载与保存（`SettingsPage.xaml.cs:66`、`:138`、`:264`）、首启向导完成（`ShellViewModel.cs:97`）都调它，所以「页面取到设置时也合流」不用逐处改。启动时也走它：`ApplyServerPreferencesAsync`（`:70-87`）在 `:75` 调 `NoteSettings(settings)`，比 `:76` 的语言、`:77` 的主题还早——不必另加一行（v1.4 写的「`:77` 之后加一行 `ApplyModuleLayoutLocal`」作废）。传进来的都是服务端对 GET / PUT 的响应，形态值永远是服务端当前值；老服务端没有这个键 → `ModuleLayoutOrCards` 归一成 `cards`。「值没变不发事件」是为了不让每次刷新设置都惊动开着的详情页与设置页。
- **已打开的详情页跟着换**：分区订阅 `Services.Shell.ModuleLayoutChanged`（Loaded / Unloaded 成对），事件到达 → `OnModuleLayoutChanged`。不需要动 `MainWindow`，也不需要动 `IProjectSection` 契约：分区之间仍然零引用，分区只是读了壳的一个只读偏好——和主题、语言同性质（主题由壳往 `RootGrid.RequestedTheme` 上应用、分区无感；形态必须由分区自己重排，所以改成事件）。页面不缓存、每次导航是新实例（`PageBase.cs:114` 的注释），新实例构造时读到的就是新形态；语言切换的整页重建同理。
- **设置页选中态联动**：设置页订阅同一个事件（做法同它对 `Shell.ThemeChanged` 的订阅，`SettingsPage.xaml.cs:20-25`）。

**设置页新增一排三个选项卡**（`engine/gui-winui/Views/SettingsPage.xaml`，插在样式风格那块（`:106-158`）之后、语言那块（`:160-186`）之前；写法照 `ThemeChoices`（`:113-156`）与 `LangChoices`（`:168-184`））

```xml
<!-- 第三节：功能模块的显示形态（三张选项卡；选中 = 强调色描边，由代码切 ChoiceCard* 两式）。切换即时生效 + 落库；
     与样式风格、语言同为主机级偏好（settings.moduleLayout，双客户端同键）。原有的「第三节：语言」「第四节：新建项目默认位置」顺延为第四节、第五节 -->
<Border Style="{StaticResource SectionBorderStyle}">
    <StackPanel Spacing="10">
        <TextBlock
            x:Name="ModuleLayoutHead"
            AutomationProperties.AutomationId="SettingsModuleLayoutHead"
            Style="{StaticResource SectionHeadStyle}" />
        <TextBlock
            x:Name="ModuleLayoutHint"
            AutomationProperties.AutomationId="SettingsModuleLayoutHint"
            Style="{StaticResource HintTextBlockStyle}"
            TextWrapping="Wrap" />
        <StackPanel x:Name="ModuleLayoutChoices" Orientation="Horizontal" Spacing="10">
            <Button
                x:Name="ModuleLayoutCardsBtn"
                AutomationProperties.AutomationId="SettingsModuleLayoutCardsBtn"
                Style="{StaticResource ChoiceCardButtonStyle}"
                Click="OnModuleLayoutCards" />
            <Button
                x:Name="ModuleLayoutListBtn"
                AutomationProperties.AutomationId="SettingsModuleLayoutListBtn"
                Style="{StaticResource ChoiceCardButtonStyle}"
                Click="OnModuleLayoutList" />
            <Button
                x:Name="ModuleLayoutBoardBtn"
                AutomationProperties.AutomationId="SettingsModuleLayoutBoardBtn"
                Style="{StaticResource ChoiceCardButtonStyle}"
                Click="OnModuleLayoutBoard" />
        </StackPanel>
    </StackPanel>
</Border>
```

`SettingsPage.xaml.cs` 的改动（语言三钮的做法，`:194-232`）：

| 位置 | 改动 |
|------|------|
| 构造器（`:21-22` 之后） | `Shell.ModuleLayoutChanged += OnShellModuleLayoutChanged;`；`Unloaded += (_, _) => Shell.ModuleLayoutChanged -= OnShellModuleLayoutChanged;` |
| `ApplyStrings()` | `ModuleLayoutHead.Text = S("Modules.LayoutLabel");`、`ModuleLayoutHint.Text = S("PageSettings.ModuleLayoutHint");`；**三钮的 `Content` 也在这里赋**——`ModuleLayoutCardsBtn.Content = S("PageSettings.ModuleLayoutCardsDefault")`、`ModuleLayoutListBtn.Content = S("Modules.LayoutList")`、`ModuleLayoutBoardBtn.Content = S("Modules.LayoutBoard")`（Gate 1 第二轮 I2-10：取设置失败也不出空壳——主题两钮就是这么躲开的，`SettingsPage.xaml.cs:40-45` 的注释记着「渲染成两个空壳」的旧事故；语言三钮至今仍只在 `LoadAsync` 成功分支里赋）；末尾调一次 `UpdateModuleLayoutButtons()`（选中态读 `Shell.CurrentModuleLayout`，启动时已经有值，不依赖这次取设置） |
| `LoadAsync()` 成功分支（`:71-72` 之后） | `UpdateModuleLayoutButtons();`（留着无害：`Shell.NoteSettings(s)` 在形态变了的时候本来就会经事件触发同一个方法） |
| 新方法 `UpdateModuleLayoutButtons()` | 只管选中态：三钮 `Style = ChoiceStyle(Shell.CurrentModuleLayout == "cards" / "list" / "board")`（应用级 `ChoiceCard*` 两式，`:208-210`）；三钮 `AutomationProperties.SetItemStatus(…, 选中的 ? "on" : "off")`。**不在这里赋 `Content`** |
| 新方法 `OnShellModuleLayoutChanged` | `=> UpdateModuleLayoutButtons()`（导航条没有这个钮，事件只来自分区标题行与设置页自己） |
| 三个 `Click` 处理器 | `OnModuleLayoutCards` / `OnModuleLayoutList` / `OnModuleLayoutBoard` → `await SetModuleLayoutAsync("cards" / "list" / "board")` |
| 新方法 `SetModuleLayoutAsync(string layout)` | `layout == Shell.CurrentModuleLayout` 直接返回；`try { await Shell.SetModuleLayoutAsync(layout); ShowMsg(MsgBar, InfoBarSeverity.Success, S("PageSettings.ModuleLayoutSaved", 形态名), autoClose: true); } catch (EngineApiException ex) { ShowMsg(MsgBar, InfoBarSeverity.Error, S("Modules.LayoutSaveFailed", ex.Message)); }`——写法照 `SetThemeAsync`（`:181-192`）；形态名 = `S("Modules.LayoutCards" / "LayoutList" / "LayoutBoard")` |
| 文件头注与 XAML 头注 | 「四节」改「五节」，补一句本节 |

- 选项卡上的文字在 `ApplyStrings()` 里赋（按钮 `Content` 是纯文字串时 UIA 的 Name 就是它——P6-B5 断言语言三钮就是这么读的，`Program.cs:8549-8553`）；语言切换的整页重建走 `ApplyStrings()`，新实例自然换语言。
- `SettingsInfo` 扩字段（`engine/gui-winui/Infrastructure/EngineApi.cs:30-47`）：位置参数末尾追加 `string? ModuleLayout = null`（带缺省值，既有两处 11 参构造——`SettingsPage.xaml.cs:79`、`OnboardingDialog.xaml.cs:68`——不用改），再加一个归一属性 `public string ModuleLayoutOrCards => ModuleLayout is "list" or "board" ? ModuleLayout : "cards";`（写法同 `ThemeOrDark` / `LangOrAuto`，`:44-46`）。只读的计算属性不参与反序列化，JSON 里缺这个键就是 null → 归一成 `cards`。`PutSettingsAsync(object patch)` 不用改（`EngineApi.cs:100-104`，`new { moduleLayout = layout }` 序列化成 `{"moduleLayout":"…"}`）。

#### 8.6 AutomationId 清单（按形态；形态标识 = 同一时刻树上只有一种形态的容器 Id，外加三枚切换钮的 `ItemStatus`）

**共用（三种形态都有）**

| Id | 元素 | 备注 |
|----|------|------|
| `ModulesSection` | 分区根 | `SectionBox` 按 Prefix 自动拼（`SectionBox.cs:82`）；收起时整棵不在树上 |
| `ModulesTitle` | 标题 | 同上（`:83`） |
| `ModulesState` / `ModulesStateText` / `ModulesStateSubText` | 状态面板三件 | `StatePanel.xaml.cs:84-86` |
| `ModulesViewSwitch` | 标题行切换条容器（`AutomationStackPanel`） | 加载 / 空 / 读不到 / 出错 / 有内容五态都在 |
| `ModulesViewCardsBtn` / `ModulesViewListBtn` / `ModulesViewBoardBtn` | 三枚切换钮 | Name = 形态名；`ItemStatus` = `on`（当前形态）/ `off` |
| `ModulesSummary` | 汇总行（切换条里最左） | 有内容才出现 |
| `ModulesShowAllBtn` | 展开全部钮 | > 10 个模块才出现 |

**形态 B 进度卡片**

| Id | 元素 | 备注 |
|----|------|------|
| `ModulesGrid` | 卡片网格（`ItemsRepeater`） | `AccessibilityView="Control"`；卡是它的直接子节点 |

**形态 A 清单表**

| Id | 元素 | 备注 |
|----|------|------|
| `ModulesList` | 行清单（`ItemsRepeater`） | `AccessibilityView="Control"`；行（`Expander`）是它的直接子节点，Name = 行的可读名 |
| `ModulesDetailText` | 展开着的行的明细文字 | `Expander` 的内容只在展开时实体化，所以同一时刻树上最多一个（历史区 `HistoryDetailText` 同理，`HistorySection.xaml:82`） |

**形态 C 状态看板**

| Id | 元素 | 备注 |
|----|------|------|
| `ModulesBoard` | 看板容器（`AutomationGrid`） | |
| `ModulesColInProgress` / `ModulesColPending` / `ModulesColComplete` | 三列的条目清单（三个 `ItemsRepeater`） | `AccessibilityView="Control"`；条目是它的直接子节点，Name = 条目可读名；矩形用来量三列 / 一列 |
| `ModulesColInProgressTitle` / `ModulesColPendingTitle` / `ModulesColCompleteTitle` | 列头状态词 | Name = 状态词 |
| `ModulesColInProgressCount` / `ModulesColPendingCount` / `ModulesColCompleteCount` | 列头计数 | Name = 该状态的真实模块数 |
| `ModulesColInProgressEmpty` / `ModulesColPendingEmpty` / `ModulesColCompleteEmpty` | 空列句 | 只在该状态真实个数为 0 的列出现（Name 依次 = `Modules.ColEmptyInProgress` / `Modules.ColEmptyPending` / `Modules.ColEmptyComplete`）；其余情况 Collapsed（不在树上） |
| `ModulesColInProgressFolded` / `ModulesColPendingFolded` / `ModulesColCompleteFolded` | 折叠句 | 只在「真实个数 > 0、可见条目为 0」的列出现（Name = `S("Modules.ColFolded", 真实个数)`）；其余情况 Collapsed。与空列句同一时刻最多一个在树上（D-PM-6 第 3 条） |

**设置页**

| Id | 元素 | 备注 |
|----|------|------|
| `SettingsModuleLayoutHead` | 本节标题 | Name = `Modules.LayoutLabel` |
| `SettingsModuleLayoutHint` | 本节说明 | Name = `PageSettings.ModuleLayoutHint` |
| `SettingsModuleLayoutCardsBtn` / `SettingsModuleLayoutListBtn` / `SettingsModuleLayoutBoardBtn` | 三张选项卡 | Name = 卡上文字；`ItemStatus` = `on` / `off` |

- 卡、行、条目内部元素不设 Id：按容器子节点的顺序与可读名找（`Children("ModulesGrid" / "ModulesList" / "ModulesCol…")` + `SafeName`，约定同 `HistorySection.xaml.cs:20`）。
- `ItemStatus` 的读法（给冒烟驱动）：FlaUI 5.0.0 的 `AutomationElement.ItemStatus`（`P:FlaUI.Core.AutomationElements.AutomationElement.ItemStatus`，本机 nuget 包 XML 文档实查）。**这一条未在真机验证**——`AutomationProperties.ItemStatus` 是 WinUI 实有的附加属性（WinAppSDK 包元数据里有 `P:Microsoft.UI.Xaml.Automation.AutomationProperties.ItemStatus`），但 Button 的自动化对等项把它报成 UIA `ItemStatus` 这一步要等实施首日的第一次冒烟；PM-02 首行就会读到，读不到按 `[FAIL]` 处理并当场排查，不带病往下跑。退路（不是首选）：把这几枚 `Button` 换成 `ToggleButton`（选中 = `IsChecked`），读 UIA Toggle 模式——WinAppSDK 包元数据里有 `ToggleButtonAutomationPeer.ToggleState`（`metadata/Microsoft.UI.Xaml.xml:1891`），这一条不依赖附加属性；代价是 `QuietButtonStyle` / `ChoiceCardButtonStyle` / `ChoiceCardSelectedStyle` 的 `TargetType` 都是 `Button`（`App.xaml:233`、`:239`、`:245`），换 `ToggleButton` 就得各复制一份改 `TargetType`。
- en 泄漏扫描（`Program.cs` 的 P6-B11）豁免表加五个数据容器：`ModulesGrid`、`ModulesList`、三列 `ModulesColInProgress` / `ModulesColPending` / `ModulesColComplete`（整棵子树豁免——模块名 / 域 / 备注是用户数据，真实项目里可以有中文；理由行照 `:8962-8990` 的写法写进 `LeakDataIds`）。`ModulesTitle` / `ModulesSummary` / 切换条 / `ModulesShowAllBtn` / 三列的列头、空列句与折叠句 / `ModulesStateText` 是纯文案，**不豁免**。本分区的文案层另由 PM-26 逐字断言。
- 流水线条那三个豁免 Id（`:8966-8967`）的注释写的是「服务端恒中文」——W-1 修掉以后改为「阶段名随服务端语言；命令与阶段名是数据，仍豁免」，豁免本身不动。

#### 8.7 界面元素 → 控件 / 样式 / 画刷（逐一回源码核实存在）

| 元素 | 控件 / 样式 / 画刷 | 存在证据 |
|------|--------------------|---------|
| 分区外壳与标题行 | `local:SectionBox`（`Prefix="Modules"`）；类型样式模板在 `App.xaml:118-161` | `Views/Controls/SectionBox.cs:16`、`:79-84` |
| 标题行工具区（切换条 + 汇总） | 代码建 `local:AutomationStackPanel` + `TextBlock`（`HintTextBlockStyle`）+ 三个 `Button`，赋 `Box.Tools` | `Views/Controls/AutomationContainer.cs:33-36`；`App.xaml:93-96`、`:149-153`；赋 `Box.Tools` 的先例 `DomainsSection.xaml.cs:69-76` |
| 状态面板 | `local:StatePanel`（`Loading` / `Empty` / `Failed`） | `Views/Controls/StatePanel.xaml.cs:14`、`:57-80`、`:92-122` |
| **切换钮（未选中）** | `Button` + 应用级 `QuietButtonStyle` | `App.xaml:233-235`；先例 `HistorySection.xaml:92-99` |
| **切换钮（选中）** | 分区页内资源里的新局部样式 `ModuleViewOnStyle`（`ModulesSection.xaml` 的 `<UserControl.Resources>`，BasedOn 应用级 `QuietButtonStyle`：底 `CardBackgroundFillColorSecondaryBrush`、字 `AccentTextFillColorPrimaryBrush`、描边 `AccentFillColorDefaultBrush`）；代码侧经分区的 `Resources["ModuleViewOnStyle"]` 取（8.5） | 写法与取法同 `TreeItemActiveStyle`（`Views/Controls/FileViewPane.xaml:18-22`、`FileViewPane.xaml.cs:98`、`:276`）；不进 `App.xaml`（Gate 1 第二轮 W2-2 定的归属）；`CardBackgroundFillColorSecondaryBrush` 本仓已用（`App.xaml:246`、`PipelineBarSection.xaml:32`）；`AccentFillColorDefaultBrush` 已用（`App.xaml:247`） |
| **设置页选项卡** | `Button` + 应用级 `ChoiceCardButtonStyle` / `ChoiceCardSelectedStyle` | `App.xaml:239-250`；先例 `SettingsPage.xaml:113-156`、`:168-184` |
| **设置页标题 / 说明** | `TextBlock` + `SectionHeadStyle` / `HintTextBlockStyle` | `App.xaml:92-96`；先例 `SettingsPage.xaml:108-112` |
| B 卡片网格 | `ItemsRepeater` + `local:AdaptiveGridLayout MinItemWidth="280"` | `Views/AdaptiveGridLayout.cs:12-17`；现有用法 `ProjectListPage.xaml:247`、`DomainsSection.xaml.cs:822-823` |
| B 卡 / C 条目 | `Border` + 局部样式 `ModuleCardStyle`（BasedOn `CardBorderStyle`：底 `CardBackgroundFillColorDefaultBrush`、描边 `CardStrokeColorDefaultBrush`、圆角 `OverlayCornerRadius`） | `App.xaml:19-25` |
| **C 看板容器** | `local:AutomationGrid`（三列 × 三行） | `Views/Controls/AutomationContainer.cs:27-30` |
| **C 列** | `Border` + 局部样式 `ModuleColumnStyle`（BasedOn `CardBorderStyle`；底改 `CardBackgroundFillColorSecondaryBrush`、去描边） | 画刷已用（`App.xaml:246`） |
| **C 列头** | `TextBlock` + 系统样式 `BodyStrongTextBlockStyle` | 已用（`App.xaml:92` 的 BasedOn、`AddProjectPage.xaml:88`、`ProjectDetailPage.xaml:104`） |
| **C 列头计数** | `Border` + 应用级 `ChipBorderStyle`（底 `SubtleFillColorSecondaryBrush`）套 `TextBlock` + `ChipPlainStyle`（字 `TextFillColorSecondaryBrush`） | `App.xaml:34-38`、`:58-60` |
| 模块名（B 卡 / A 行 / C 条目） | `TextBlock` + `BodyTextBlockStyle`（正文字体 14px）；单行省略 `TextTrimming="CharacterEllipsis"` | 先例 `Views/AddProjectPage.xaml:134`、`ProjectDetailPage.xaml:107` |
| 域 / 段完成数 / 不计入句 / A 明细 / C 空列句 / C 折叠句 | `TextBlock` + 应用级 `HintTextBlockStyle`（12px、字 `TextFillColorSecondaryBrush`；默认换行 `App.xaml:95`，单行处显式 `NoWrap`） | `App.xaml:93-96` |
| 状态芯片（B / A） | `ContentControl` + 应用级 `ChipTemplate`（内容是 `ChipVm`）；**`IsTabStop="False"`**（Gate 1 W-3） | `App.xaml:82-89`；先例 `HistorySection.xaml:68-72`；关 Tab 的惯例 `App.xaml:149-153`、`Views/Controls/FileViewPane.xaml:48-51`、`AutomationContainer.cs:44` |
| 已完成芯片 | `ChipOkBorderStyle`（底 `SystemFillColorSuccessBackgroundBrush`）+ `ChipOkStyle`（字 `SystemFillColorSuccessBrush`） | `App.xaml:39-41`、`:49-51` |
| 未开始芯片 | `ChipBorderStyle`（底 `SubtleFillColorSecondaryBrush`）+ `ChipPlainStyle`（字 `TextFillColorSecondaryBrush`） | `App.xaml:34-38`、`:58-60` |
| 进行中芯片 | **新增** `ChipAttentionBorderStyle`（BasedOn `ChipBorderStyle`，底 `SystemFillColorAttentionBackgroundBrush`）+ `ChipAttentionStyle`（BasedOn `CaptionTextBlockStyle`，字 `AccentTextFillColorPrimaryBrush`），放 `App.xaml` 芯片段、与 ok / warn / fail 同一写法（`:39-60`） | 两个画刷在构建产物 `Microsoft.UI.Xaml.Controls.pri` 里扫描命中（PRI 来自 `microsoft.windowsappsdk.winui/1.8.260803003`，`packages.lock.json:31`）；上游 `Common_themeresources_any.xaml` Default `:163` / Light `:359` 与 `:89` / `:285` 都有定义；`AccentTextFillColorPrimaryBrush` 本仓已用 5 处。字色不用 `SystemFillColorAttentionBrush`：浅色主题下它就是强调色本色（Light `:353`），第一段估算它在近白底上对比度约 4.3:1（本次未复算），不到 4.5 |
| 已完成格 / 进行中格 / 未开始格 / 不计格 | `Rectangle` + `ModuleCellCompleteStyle`（`SystemFillColorSuccessBrush`）/ `ModuleCellProgressStyle`（`AccentFillColorDefaultBrush`）/ `ModuleCellPendingStyle`（Fill `Transparent`，Stroke `ControlStrongStrokeColorDefaultBrush`、1px）/ `ModuleCellNotCountedStyle`（加 `StrokeDashArray="2,2"`） | 与阶段点同画刷（`PipelineBarSection.xaml:13-20`）；`ControlStrongStrokeColorDefault` 上游 Default `:133` / Light `:329`（取值 Light `#72000000` `:243`、Dark `#8BFFFFFF` `:47`），PRI 扫描命中；`StrokeDashArray` 的仓内两处先例都在代码里赋（`DomainsSection.xaml.cs:395`、`:866`），写在 XAML 样式里在本仓没有先例——**退路**（Gate 1 第二轮 I2-7）：构建报错就改成代码赋，`ModuleCellVm` 加 `DoubleCollection? Dash`，模板改 `StrokeDashArray="{x:Bind Cells[i].Dash}"`（不计的格给 `new DoubleCollection { 2, 2 }`，其余给 null），样式里的那一行删掉；由实施者构建时验证。不用 Divider / Control 两档描边：只有 6%–8%，在卡片底上看不见 |
| **C 小点** | `FontIcon` + 局部样式 `ModuleDotCompleteStyle` / `ModuleDotProgressStyle` / `ModuleDotPendingStyle`（`SymbolThemeFontFamily`、12px；字色依次 `SystemFillColorSuccessBrush` / `AccentFillColorDefaultBrush` / `TextFillColorSecondaryBrush`）；字形 `\uE930` / `\uEA3B` / `\uEA3A` | 与流水线条阶段点同字形同画刷（`PipelineBarSection.xaml:13-23`、`PipelineBarSection.xaml.cs:102`）；那三份样式是该分区的局部资源、别的分区拿不到，也不为共用去改流水线条分区——这里各写一份（只多三行画刷声明）；`SymbolThemeFontFamily` 的 FontIcon 先例 `MainWindow.xaml:60-63`、`SettingsPage.xaml:59` |
| **C 条目与小点行的可读名** | `local:AutomationContentControl` / `local:AutomationStackPanel` | `Views/Controls/AutomationContainer.cs:33-36`、`:40-49` |
| **A 行** | 系统 `Expander`（`HorizontalAlignment="Stretch"`、`Margin="0,0,0,4"`） | `HistorySection.xaml:44-50`；UIA 走 ExpandCollapse 模式（`README.md:202-203`） |
| **A 明细** | `TextBlock` + `HintTextBlockStyle`、`TextWrapping="Wrap"`、`IsTextSelectionEnabled="True"` | `HistorySection.xaml:81-85` |
| 展开全部 | `Button` + 应用级 `QuietButtonStyle` | `App.xaml:233-235`；先例 `HistorySection.xaml:92-99` |

#### 8.8 串表键与校验

- 新增 25 键 = D-PM-7 文案总表的「WinUI 键」列，zh / en 值逐字照抄该表（`engine/gui-winui/Strings/zh-CN/Resources.json` 与 `en-US/Resources.json` 成对，两个文件末尾追加；现各 442 键（第 2–443 行），第 444 行是收尾的 `}`）。Vue 字典先入，串表逐字跟进，R5 / R6 自然通过。
- 前缀 `Modules.` 是新前缀：`check-res-keys.mjs` 的 `KEY_PREFIX` 正则（`:305`）加一个词，否则三元 / 位置参数里的裸键字面量（含登记行里的 `"Modules.Title"`）不被 R7/R8 识别（§3 Q6）。`PageSettings` 已在白名单里。25 个键都要有引用点（R8 零死键）：`Title` 在登记行，其余都经 `S("Modules.…")` / `S("PageSettings.…")`。
- en 值不含术语锁定禁用写法（`:357-363`），也没有 CJK / 全角标点（R4，`:93-100`）。代码里拼接用的「 · 」与空格不在 R9 范围内（`:95-96`）；`FailureText.Panel` / `FailureText.Short` 的 `where` 参数是诊断日志，行尾照例带 `// i18n-ignore: 诊断日志（不上屏）`（先例 `PipelineBarSection.xaml.cs:77`）。`ItemStatus` 的 `on` / `off` 是 ASCII，不触发 R9。
- 设置页新节里三张卡的 `Content` 在代码里赋（R9 不涉及 XAML）；XAML 里注释外的中文一律不写（R9 对 `.xaml` 同样生效，`check-res-keys.mjs:342-344`）。`Expander` 的 `Expanding` / `Collapsed` 两个事件在 WinAppSDK 1.8.260803003 的元数据里都有（`metadata/Microsoft.UI.Xaml.xml` 有 `E:Microsoft.UI.Xaml.Controls.Expander.Collapsed` / `.Expanding`，本机 nuget 缓存实查）。

#### 8.9 要遵守的布局约定（`engine/gui-winui/README.md:143-191`）

| 约定 | 在本分区的落法 |
|------|---------------|
| 整页只有一个滚动容器、分区内不嵌套滚动（`ProjectDetailPage.xaml:13`、`:30-35`） | 三种形态的正文都全高展开，靠折叠控制高度，不加 ScrollViewer |
| `ItemsRepeater` + 非虚拟化布局重赋 **UIElement 条目**的 `ItemsSource` 会崩进程（README `:163-166`） | 条目全是数据对象（`ModuleCardVm` / `ModuleRowVm` / `ModuleTileVm`）+ `DataTemplate`；重赋不受影响 |
| 带 `x:DataType` 的模板根没有 `DataContext`，事件按 `Tag` 认行（README `:156-158`） | 清单表的行没有按钮、只在 `Expander` 上挂 `Expanding` / `Collapsed`，行号经 `Tag="{x:Bind Index}"`（`HistorySection.xaml:41-46` 同款）；芯片经 `ChipVm`、格与点的样式经 VM 的 `Style` 属性送进模板（`ChipVm` 同款做法，`ProjectListViewModel.cs:16`、`:25-26`） |
| 一个 `DataTemplate` 实例不能给多个 `ItemsRepeater` 当 `ItemTemplate`；芯片模板只当 `ContentPresenter.ContentTemplate` 用（README `:159-162`） | 看板三列各写一份内容相同的内联模板；芯片写成 `ContentControl ContentTemplate="{StaticResource ChipTemplate}"`（`HistorySection.xaml:68-72` 同款） |
| 高度参差的富文本不进虚拟化 `ItemsRepeater`（README `:168-176`） | 三种形态的条目都是几行定高文字，没有 Markdown 那类块 |
| **实体化与矩形**（Gate 1 W-2 更正）：卡片网格不回收是因为 **`AdaptiveGridLayout` 是非虚拟化布局**（`Views/AdaptiveGridLayout.cs:12`，`MeasureOverride` 遍历全部子项 `:42-51`）；清单表与看板的条目用的是 `StackLayout`，按视口实体化（README `:207-208`） | 所以数卡 / 读卡可读名没有问题；**清单表与看板里视口外的条目不在 UIA 树上，任何形态下被视口裁掉的元素矩形会退化成 0×0**（`Program.cs:1627` 的注释）——冒烟段先定窗口尺寸、读矩形前先滚入视口（D-PM-10） |
| 容器要进 UIA 树必须自带自动化对等项（README `:181-183`） | 网格 / 行清单 / 三列清单 = `ItemsRepeater` + `AccessibilityView="Control"`；看板与切换条用 `AutomationGrid` / `AutomationStackPanel`；卡根与小点行用 `AutomationContentControl` / `AutomationStackPanel`；不另加带 Id 的裸 Panel |
| 代码侧生成的元素跟随明暗切换：只切 Style，`ThemeResource` 写进 Style（README `:187-189`） | 格与点的样子写成 Style，VM 只选 Style；切换钮只切 Style；汇总行只给 `HintTextBlockStyle`；芯片样式在 `App.xaml` |
| `{ThemeResource …}` 的键必须在 WinAppSDK 1.8 实存（README `:155`） | 8.7 列出的画刷全部在 PRI 扫描中命中或本仓已用 |
| 窄窗折行按元素自身宽度、变更推迟一拍（`AddProjectPage.xaml.cs:40-83`；README `:177-178`） | 看板 3 列 ↔ 1 列（8.4） |
| 行内 `//` 注释单独成行（README `:190-191`） | 实施时遵守 |
| R9：代码注释外不得有中文字面量（`check-res-keys.mjs:332-346`） | 全部文案经 `S("…")`；诊断日志行带 `// i18n-ignore:` |

#### 8.10 悬停与无障碍（按形态）

- **标题行切换条（共用）**：三枚是普通 `Button`，键盘可达（Tab 停靠 + 回车 / 空格）；Name = 形态名；`ItemStatus` 报 `on` / `off`（读屏软件可以据此报「已选中」）。容器 `ModulesViewSwitch` 是带对等项的分组。
- **状态词与芯片（共用）**：状态不只靠颜色给出——芯片上有文字。
- **B 进度卡片**：
  - 悬停：每一格 `ToolTipService.ToolTip` =「段标题 · 状态词」（不计的格 =「段标题 · 未声明或不适用，不计入」），与流水线条阶段点的提示同一句式（`PipelineBarSection.xaml.cs:105-108`，同一个格式键 `Pipeline.StageTip`）；名称的提示 = 全名。tooltip 不经 UIA 暴露（README `:208-209`），冒烟断言不了，归真机清单（D-PM-10）。
  - 进度条的可达名称：五格条所在的 `AutomationGrid` 的 `AutomationProperties.Name` = `TrackName`（与 Vue 的 `aria-label` 逐字相同）。
  - 卡的可读名：`AccessibleName`（名称、状态词、域、段完成数、不计入句）。冒烟按它断言排序结果。
  - 键盘：卡不可聚焦（`AutomationContentControl` 的 `IsTabStop = false`，`AutomationContainer.cs:44`；芯片宿主显式 `IsTabStop="False"`，W-3）；分区里在卡形态下的 Tab 停靠点只有切换条三钮与「展开全部」钮（可见时）。
- **A 清单表**：
  - 悬停：名称的提示 = 全名。
  - 键盘与读屏：`Expander` 的头行是系统按钮（UIA 报成 Button，`README.md:202-203`），Tab 停在每一行头、回车 / 空格开合，开合状态走 ExpandCollapse 模式；行的 Name = `AccessibleName`。合着的行只有头行在可读树里（`Expander` 的内容展开才实体化）。
  - 清单形态下的 Tab 停靠点：切换条三钮、每个行头、展开全部钮（可见时）。
- **C 状态看板**：
  - 悬停：名称的提示 = 全名。
  - 小点行的可达名称：`AutomationStackPanel` 的 Name = `TrackName`（与 B 的进度条同一句，不计的段也在内）。`FontIcon` 没有对等项，点本身不进树。
  - 条目的可读名：`AccessibleName`（名称、状态词、段完成数；不含域）。列头文字与计数是可读文本；空列句 / 折叠句是可读文本（折叠句里的 N 与列头计数同一个数）。
  - 键盘：条目不可聚焦；看板形态下的 Tab 停靠点只有切换条三钮与展开全部钮（可见时）。

### D-PM-9 三个候选：三种都做，由设置项选，缺省进度卡片

**用户决定（2026-12-19，第二段入口）**：A 清单表 / B 进度卡片 / C 状态看板**三种都做**，由设置项 `moduleLayout` 让用户自己选（D-PM-12）；缺省 = B 进度卡片。v1.3 那一轮用户选的是 B，这个缺省沿用它。

三个形态位置相同（流水线条下方）、数据相同（D-PM-4）、标题与汇总行相同、标题行的切换条相同、四态文案相同、排序与折叠规则相同（D-PM-6）；差别只在有内容态的正文。主候选页 [mockups/index.html](mockups/index.html) 是项目详情页的实位效果（从页头、流水线条到新增分区，其余分区折成一行占位）：切换条管「客户端 × 候选 × 三种数据状态（正常 / 全部已完成 / 没有模块）」，每个锚点是一整屏画面；补充页 [01-candidates.html](01-candidates.html) 可并排看两端外观、各态与「1 个 / 6 个 / 18 个模块」。两页不是视口大小的壳：整页自然滚动，文档是唯一的滚动容器（`/visualize` 技能的 `references/foundations.md:22`；该文件在技能目录下，不在仓内）。**两页没有画设置页的三选一与分区标题行的切换**（第二段入口才定下的），也没有画 WinUI 清单表的小点形态——那两处以 D-PM-7 / D-PM-8 的定稿为准。看这页的截图时注意四点：主题跟随系统，本机无头 Edge 报的是深色，所以截图是深色；页面最上两行与「选这个」是候选页自带的，不属于客户端界面；画面底部虚线框「其余分区保持现状，本页从略」是有意折叠的占位行；WinUI 外观是 HTML 近似（Mica 用纯色、画刷色值按上游 1.8-stable 主题资源合成），不是真机截图。下表高度取自主候选页在 1440×900 下的量测（18 个模块一行的数字是按实测行高推算的；真机数字以第二段实测为准）。

| | **B 进度卡片（缺省）** | **A 清单表** | **C 状态看板** |
|---|---|---|---|
| 取值 | `cards` | `list` | `board` |
| 长什么样 | 自适应网格的模块卡（每张 ≥ 280px 宽、末行靠左）：名称 · 状态芯片、域标注、一条五格分段进度条（对应设计 / Gate 1 / 后端 / 前端 / Gate 2，不带文字标签，悬停给「段标题 · 状态」——与流水线条的五点同一惯例；绿已完成、蓝进行中、灰色空心描边未开始、虚线空心不计）+「x/y 段完成」+（有不计的段时）不计入句；无交互 | 一行一个模块：名称 · 域标注 ·「x/y 段完成」· 状态芯片；点行头展开五段明细一行文字，同一时刻只开一行 | 固定三列「进行中（n）｜ 未开始（n）｜ 已完成（n）」，列头带计数；条目两行：名称，小点 +「x/y 段完成」；空列保留并写一句原因，被折叠截空的列写「还有 N 个已折叠」；窄窗折成一列；无交互 |
| 高度（6 个模块，候选页量测） | Vue 344px（内容宽 1356，一行 4 张、两排）；WinUI 344px（窗格占 216 后内容宽 1146，一行 3 张、两排） | Vue 292px（每行 37）；WinUI 372px（每行 48，系统 Expander 的最小头行高） | Vue 243px；WinUI 246px（最高一列 3 条） |
| 高度（18 个模块，折叠成 10 个） | Vue ≈ 490px（三排）；WinUI ≈ 650px（四排） | Vue ≈ 475px；WinUI ≈ 620px | Vue ≈ 430px；WinUI ≈ 450px（最高一列 7 条） |
| 适合什么时候 | 想不点就看到每个模块的五段进度；与项目卡 / 聚合根实体卡同一语言 | 模块多、想省高度、和上方流水线条密度一致；接受点一下看五段 | 想一眼分清「什么在跑、什么没动」；1–3 个模块时两列是空的 |
| Vue 要改 | 7.0 共用部分 + 7.1（`<ul class="mod-grid">`、`.mod-grid` / `.mod-card` / `.mod-track` / `.mod-seg-cell`） | 7.2（`<details class="mod-row">`、`.mod-list` / `.mod-row` / `.mod-row-head` / `.mod-detail`） | 7.3（`<section class="mod-col">`、`.mod-board` / `.mod-col` / `.mod-tile` / `.mod-dots` / `.mod-dot`） |
| WinUI 要改 | 8.0 骨架 + 8.2（`ItemsRepeater` + `AdaptiveGridLayout`，卡模板） | 8.3（`ItemsRepeater` + `StackLayout`，系统 `Expander` 行） | 8.4（`AutomationGrid` 三列 × 三行，三个 `ItemsRepeater`，小点 `FontIcon`，窄窗折行） |
| 新增 AutomationId（WinUI） | `ModulesGrid` | `ModulesList`、`ModulesDetailText` | `ModulesBoard`、三列清单 / 列头 / 空列句 / 折叠句共 16 个 |

**三种形态怎么选（给使用者的说明，也是设置页说明句的出处）**：进度卡片是缺省，信息最全也最占高；清单表最省高、模块再多也稳；状态看板把三种状态分列，一眼看明白，但小项目有两列是空的。三种形态随时可以在设置页或分区标题行切换，所有项目共用一个选择。

**定稿与候选页的出入（以定稿为准）**

1. **主候选页与补充页的 B 卡不一样**，定稿按主候选页（用户点「选这个」的那一页）：域标注在名称下一行（补充页与名称同行）；未开始格是灰色空心描边（补充页是灰色实心）；卡不铺底色，只留描边（补充页铺了浅底）；卡上有「另有 n 段未声明或不适用，不计入」一句（补充页没有）。
2. 第一段 D-PM-9 表里 B 一行写「无展开 → 少 `segSkipped` 一键」与主候选页画面矛盾：定稿保留该键，并有 `stageNotCounted`。
3. 候选页是近似画法、定稿按两端真实分区惯例收口：空 / 读不到态居中（候选页画成左对齐小字）；计入 0 段的模块不出「x/y 段完成」（候选页画的是「0/0 段完成」）；每格的悬停提示候选页没画出来，定稿要求两端都有。
4. 模块名的字体两端本来就不同，定稿照候选页：Vue 等宽 13px，WinUI 正文字体 14px。
5. WinUI 的进行中芯片底色在浅色主题下是中性浅灰（上游 `Common_themeresources_any.xaml` 里 `SystemFillColorAttentionBackground` 的 Light 值 `:273`，文件出处见 §1.2），蓝只来自字色——候选页是近似的淡蓝底。
6. **A 清单表**：Vue 行的互斥定稿用 `openKey` 受控，不用主候选页 `summary` 上的 `name="modules"`；WinUI 的行头比主候选页的系统 `Expander` 外观少了自绘箭头（系统箭头在最左，历史区同款取舍）。
7. **C 状态看板**：条目固定两行（主候选页的条目在列够宽时名称与小点同行）；空列句取主候选页的三句（补充页写「无」）；折叠句「还有 N 个已折叠」是 v1.5 新增的，两个候选页都没有——补充页的看板在折叠截空的列里写的也是那句空列句（`01-candidates.html:588`，列头仍是全量计数 `:582`），正是 Gate 1 第二轮 W2-3 指出的矛盾；主候选页不折叠，没有这个画面；Vue 的小点是 CSS 画的圆（主候选页同款），WinUI 的小点是 `FontIcon` 字形（与流水线条阶段点同一组），两端的「进行中」一个是左半实心圆、一个是实心圆内带点——三形三色的语义相同。
8. **设置页三选一与标题行切换条**候选页没有画，以 D-PM-7 / D-PM-8 为准。

### D-PM-10 验证计划（第二段执行）

**门控策略（用户定案 ⑤）**：本轮两道门的判定为 WARN 时同样暂停——列出建议项、等用户确认后才继续；FAIL 阻断。与 `engine/01-pipeline-definition.md:24-25` 的门控语义一致。两轮 Gate 1 的 WARN 项都已由用户逐条确认，落点见 §3 的两张落实表。

**门禁命令**

| 门禁 | 命令 | v1.5 定稿时状态 |
|------|------|-----------------|
| 后端单测 | `cd engine/gui && npm test`（= `node --test`，`engine/gui/package.json:18`） | **已跑**（v1.5 定稿时在 git `3151299` 上复跑）：`# tests 46 / # pass 46 / # fail 0`，exit 0。基线 46 → 预计 46 + 18 = 64（V1–V9a、V9b、V10–V17） |
| 串表校验 | `node engine/gui-winui/tools/check-res-keys.mjs`（`engine/gui-winui/README.md:121`） | **已跑**（v1.5 定稿时在 git `3151299` 上复跑）：`双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0。基线 442 键 → 预计 467 键 |
| 前端构建 | `cd engine/gui && npm run build`（vite build → `www-dist`，`vite.config.js:14-19`） | 未跑——v1.5 只改设计目录；它会重写 `www-dist`，主会话已确认用户实例当前没在运行，第二段可做 |
| Vue 真渲染走查 | `node engine/design/engine-gui-project-modules/verify-vue.mjs`（任意 cwd） | 未跑——脚本尚不存在，由 Vue 实施者按下文要求编写。脚本依赖的机制已全部在本机用一次性探针实跑通过（§1.2「走查脚本赖以成立的几个机制」，v1.3 四种响应阶段改写 + v1.4 的请求阶段拦截与视口仿真） |
| WinUI 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release`（`engine/gui-winui/README.md:112`） | 未跑——要写 bin/obj，本版只改设计目录（I2-7 / I2-8 两处写法因此没有真机结论，退路见 D-PM-11 R18） |
| 发布态冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1 -Port <空闲端口>` | 未跑 |
| 元素级冒烟（整包） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port <空闲端口>` | 未跑 |

- **隔离端口约定**：47730 = 用户正在用的实例，不得占用、不得探活复用。`smoke.ps1` 缺省 47799 + Mutex `Global\engine-gui-winui-smoke`（`engine/gui-winui/tools/smoke.ps1:19-20`）；`smoke-ui.ps1` 缺省 47797 + Mutex `Global\engine-gui-winui-smoke-ui`（`tools/smoke-ui.ps1:10`、`:53`）；两个脚本开头都探测端口，被占即 `exit 2`（`smoke-ui.ps1:30-36`、`smoke.ps1:56-63`）——跑之前先确认空闲，不空闲就换。历轮反向验证用过 47793、47796，并行验收占过 47795。Vue 侧 `npm test` 的进程内实例走 `listen(0)`（`engine/gui/test/gui.test.js:21`），走查脚本的临时实例走 `--port 0`（见下），都不碰固定端口。
- **`vite build` 的副作用**：`server.js` 每次请求都重新查盘、读文件来服务 `www-dist`（`distBuilt()` `server.js:37`，`serveDist` 里的 `fs.readFileSync` `:55`），构建产物一换，用户正在用的 47730 实例刷新页面就是新界面。
- **对拍留档**：D-PM-2 的对拍第一段是 `node -e` 内联脚本，v1.3 用临时脚本（未落盘）复跑；v1.4 又用真实 `parsePipeline` + 原型复跑了四份固定夹具（F-PM6 / F-PM6D / F-PM12 / F-PM12b），次序、汇总、三列条数逐项等于下文期望；v1.5 用真实 `pipeline.js` 的内部函数 + 模块级规则原型复跑了六份（加 F-PM1 / F-PM8），多算了折叠后的三列可见数与列里的说明句（F-PM8 三列更正为 3 / 3 / 2）。第二段改成 `test/modules.test.js` 的常驻用例（V8）。

**夹具（两端共用同一份内容；项目名与模块名全是中性示例）**

夹具项目 `smoke-pm` 经向导端点带栈孵化：`POST /api/projects/wizard { name: "smoke-pm", parentDir: <隔离夹具目录>, note: "smoke-pm", stacks: ["node-nestjs-mongo"] }`（同 `CreateF2`，`tools/smoke-ui/Program.cs:2121-2136`；`parentDir` 显式给隔离目录，P6 夹具口径）。刚孵化时是单模块（模块名 = 项目名、`domain: core`、五段全未开始，`engine/gui/lib/scaffold.js:70-82`），记作 **F-PM1**。看板期望：进行中 0 / 未开始 1 / 已完成 0——进行中与已完成两列是真空列，出空列句、不出折叠句。之后改写的都是 `profiles/smoke-pm/workspace/INDEX.md`（整篇覆写；`SetIndexStatus` 只会改单模块的值，拼不出多模块）。

**F-PM6**（六模块，三态齐全，含未声明段与 n/a；整篇文件如下）：

```yaml
---
# smoke-pm 工作区索引（schema 见 engine/01-pipeline-definition.md §2.5；由孵化向导初始化，
# 流水线阶段状态随 /design、/feature、/validate 推进更新）
pipeline: []
reference:
  - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }
  - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }
  - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }
modules:
  - name: auth
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
      backend:      { status: complete }
      frontend:     { status: complete }
    gates:
      gate1: { status: pass }
      gate2: { status: pass }
  - name: order-entry
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
      backend:      { status: in_progress }
      frontend:     { status: todo }
    gates:
      gate1: { status: pass }
      gate2: { status: pending }
  - name: reports
    domain: supporting
    stages:
      requirement:  { status: complete }
      api:          { status: partial }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
  - name: settings
    domain: supporting
    stages:
      requirement:  { status: todo }
      api:          { status: todo }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
  - name: import-slice
    domain: generic
    stages:
      requirement:  { status: complete }
    gates:
      gate1: { status: n/a }
      gate2: { status: n/a }
  - name: read-model
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
    gates:
      gate1: { status: warn }
      gate2: { status: pass }
---
```

期望（真实 `parsePipeline` + 模块级原型实跑）：排序后 order-entry（进行中 2/5）、reports（进行中 0/5）、read-model（进行中 2/3，不计 2 段）、settings（未开始 0/5）、auth（已完成 5/5）、import-slice（已完成 1/1，不计 4 段）；汇总 (6, 2, 3, 1)；看板三列条数 进行中 3 / 未开始 1 / 已完成 2；项目级 `current` = `design`。

**F-PM6D** = F-PM6 里所有非 `complete` 的段改成 `complete`、所有非 `pass` 的门改成 `pass`（`n/a` 保持 `n/a`；即 `order-entry` 的 backend / frontend / gate2、`reports` 的 api / interaction / backend / frontend / gate1 / gate2、`settings` 全部五段两门、`read-model` 的 gate1）。期望：六个模块全部已完成，次序 = INDEX 声明次序（auth、order-entry、reports、settings、import-slice、read-model）；段完成数依次 5/5、5/5、5/5、5/5、1/1、3/3；汇总 (6, 6, 0, 0)；看板 进行中 0 / 未开始 0 / 已完成 6；项目级 `current` = `delivered`。

**F-PM8** = F-PM6 的 `modules:` 末尾再追加两条（验证零计入、未命名、无域）：

```yaml
  - name: audit-notes
    domain: generic
    stages:
      validation:   { status: complete }
    gates:
      gate1: { status: n/a }
      gate2: { status: n/a }
  - stages:
      backend:      { status: todo }
    gates: {}
```

期望：排序后 order-entry、reports、read-model、settings、audit-notes（未开始，计入 0 段，不出段完成数，不计入句 n = 5）、（未命名）（未开始 0/1，无域行，不计入句 n = 4）、auth、import-slice；汇总 (8, 2, 3, 3)；看板 进行中 3 / 未开始 3 / 已完成 2（三个未开始的 = settings、audit-notes、未命名那条；v1.4 误写成 3 / 5 / 2，合计 10 与汇总对不上，Gate 1 第二轮 I2-1 更正，本版用真实解析器复跑核对）。

**F-PM12** = F-PM6 的 `modules:` 末尾追加六条同形模块 `mod-07` … `mod-12`（每条如下，`name` 依次换）：

```yaml
  - name: mod-07
    domain: core
    stages:
      requirement:  { status: todo }
      api:          { status: todo }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
```

期望：排序后 order-entry、reports、read-model、settings、mod-07 … mod-12、auth、import-slice；折叠后前 10 个到 mod-12 为止，藏着 auth 与 import-slice；汇总 (12, 2, 3, 7)；看板 进行中 3 / 未开始 7 / 已完成 2（折叠时三列可见 3 / 7 / 0——已完成列被折叠截空，按 D-PM-6 第 3 条出折叠句「还有 2 个已折叠」、不出空列句；进行中与未开始两列没有被折叠掉的部分，不出任何说明句）。

**F-PM12b** = F-PM12 里 `mod-07` 的 `backend` 改成 `in_progress`。期望：mod-07 升到进行中组（排在 read-model 之后、settings 之前），汇总 (12, 2, 4, 6)；看板 进行中 4 / 未开始 6 / 已完成 2。

**坏索引三种**（都只改 `profiles/smoke-pm/workspace/INDEX.md`）：空 = `---\nmodules: []\n---\n`；无法解析 = `---\nmodules: [未闭合\n---\n`（`engine/gui/test/improvements.test.js` 里 `parsePipeline('---\nmodules: [未闭合')` 的同款输入再多一行闭合栏，两种都是 `bad-yaml`）；无索引 = 整篇去掉 frontmatter（只剩一行正文）。

**后端单测**（`engine/gui/test/modules.test.js` 放 V1–V9b、V10、V11；新增 `engine/gui/test/settings.test.js` 放 V12–V17；都是 `node --test`）

| # | 用例 | 断言要点 |
|---|------|---------|
| V1 | 纯函数·三态齐全 | 六模块夹具（F-PM6 的 modules）→ `status` / `counted` / `done` / `stages[].status` 与上文期望逐项相等；`moduleSummary` = (6, 2, 3, 1) |
| V2 | 纯函数·只计已声明段 | 缺 key 的段 `status === null`，不计入 `counted` |
| V3 | 纯函数·n/a 族六种写法 | 全部 → null |
| V4 | 纯函数·fail / pending / todo | → pending（沿用现有归一） |
| V5 | 纯函数·零计入段 | `status === 'pending'`、`counted === 0`、五段全 null（F-PM8 的 `audit-notes`） |
| V6 | 纯函数·name / domain 缺失或空串 | → null |
| V7 | 纯函数·降级五输入 | `modules: []`；`reason` 分别为 `no-modules` ×3 / `bad-yaml` / `no-index`；**五种输入下 `modules` 都是空数组、`moduleSummary` 都是 `{ total: 0, complete: 0, inProgress: 0, pending: 0 }`**（Gate 1 I-2：两处降级的提前返回也要带全这两个字段，WinUI 的 `ModuleSummary?` 才不会在「无索引」时拿到 null） |
| V8 | 对齐（parity） | 固定夹具（F-PM6 / F-PM6D / F-PM8 / F-PM12 / F-PM12b）+ 随机 300 组：项目级段状态 == 各模块段状态（忽略 null）再聚合 |
| V9a | 只增不改（zh 缺省语言） | `current` / `nextCommand` / `stages`（含 `title`）/ `reason` 在 V1、V7 全部输入上与改造前逐字相等（改造前的值在实施前先打印留档）；`pipeline.test.js`、`improvements.test.js` 一字不改仍绿 |
| V9b | 阶段标题随语言（Gate 1 W-1） | `initLang('en')` 后 `parsePipeline(F-PM6)` 的 `stages[].title` = `Design D0-D4` / `Gate 1` / `Backend B1-B7` / `Frontend F1-F4` / `Gate 2`（`engine/cli/lib/lang/en.js:346-348`）；`initLang('zh-CN')` 复原后 = `设计 D0-D4` / `Gate 1` / `后端 B1-B7` / `前端 F1-F4` / `Gate 2`；`no-index` 与 `bad-yaml` 两种降级输入在 en 下 `stages` 仍是 `[]`（`pipeline.js:90`、`:93` 两处提前返回）——**`no-modules`（`modules: []`）不算**：它照常走生成行的路径、出 5 行，标题跟语言走（Gate 1 第二轮 I2-6 更正）。`initLang` 是进程级的——复原写在 `finally` 里，用例排在文件最后 |
| V10 | summary | `moduleSummary` 四数 = 各状态个数（三份夹具） |
| V11 | e2e 契约 | 临时实例（`createServer().listen(0)` + `mkRepo`，覆写 `profiles/demo/workspace/INDEX.md`——`mkRepo` 默认给的是单模块 `mod-a`，`engine/cli/test/helper.js:85`）→ `GET /pipeline` 回读 `modules` / `moduleSummary` 形状；`PUT {lang: "en"}` 后再 `GET /pipeline` 的 `stages[].title` 是 en 三值（热更新路径） |
| V12 | 设置键·缺省回读 | 全新隔离家目录（没有 settings.json）：`GET /api/settings` → 200，`settings.moduleLayout === 'cards'`；原有六个键照旧；GET 不落盘（settings.json 仍不存在） |
| V13 | 设置键·合法值 | `list` / `board` / `cards` 逐个 `PUT {moduleLayout}` → 200、`ok` 为真、响应 `settings.moduleLayout` = 该值；`GET` 回读一致 |
| V14 | 设置键·非法值 400 | `'grid'`、`''`、`null`、`'CARDS'`、`'List'`、`0`、`true`、`{}`、`['cards']` 逐个 → 400、`ok` 为假、`error` 含 `moduleLayout`；之后回读仍是上一次的合法值。短句语言：缺省 zh 下含「须为」，`PUT {lang: "en"}` 之后含 `must be`（`finally` 里 `PUT {lang: "auto"}` 复原） |
| V15 | 设置键·落盘 | `PUT {moduleLayout: "board"}` 后读 `engineLib.SETTINGS_FILE`（`engine/gui/lib/engine.js:109` 导出）→ JSON 的 `moduleLayout === "board"`；`engineLib.readSettings().moduleLayout === "board"` |
| V16 | 设置键·保留式写入 | 先 `PUT {lang: "en"}`，再 `PUT {moduleLayout: "list"}` → 回读 `lang` 仍是 `en`、`theme` / `engineRoot` / `defaultParentDir` / `onboarded` 都没动；再一次 `PUT {theme: "light", moduleLayout: "board"}` → 两键都写入、`lang` 仍是 `en`；磁盘文件逐键核对（只有被提交过的键变）。`finally` 里复原 `lang` |
| V17 | 设置键·坏文件与空提交 | 手写 settings.json 为 `{"moduleLayout":"grid","theme":"x"}` → `GET` 回 `moduleLayout === "cards"`、`theme === "dark"`；手写成不是 JSON 的内容 → `GET` 整份回缺省（含 `moduleLayout === "cards"`）；`PUT {}` → 400、`ok` 为假（既有行为；那句短句里列的键名本轮不加 `moduleLayout`，只断言状态码） |

V12–V17 的测试文件照 `engine/gui/test/improvements.test.js:12-37` 的三个本地助手写（先把 `USERPROFILE` / `HOME` 指到临时家目录再 `require('../server.js')`，`withServer` 用 `listen(0)`，`api` 回 `{ status, data }`）；既有用例先例是同文件的「settings 双新键」那条（`:210-227`）。

**Vue 真渲染走查脚本 `engine/design/engine-gui-project-modules/verify-vue.mjs`**（由 Vue 实施者编写；第二段的 Gate 2 证据）

硬要求：

1. 单文件 `engine/design/engine-gui-project-modules/verify-vue.mjs`；只用 Node 内建模块（`node:fs`、`node:path`、`node:os`、`node:child_process`、全局 `fetch` / `WebSocket`——本机 Node v22.22.3 自带，探针实跑只用到这些）+ 无头 Edge（本机 `C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe`），零新依赖，不动 `package.json` / `package-lock.json`。
2. 用 `import.meta.url` 定位仓库根（脚本在 `engine/design/engine-gui-project-modules/` 下，上溯三级），任何 cwd 都能跑。
3. 隔离的临时实例 + 夹具项目：
   - 临时目录 `fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-pm-verify-'))`，下设 `home/`（隔离家目录）与 `fixtures/`。
   - 实例 = 子进程 `node engine/gui/server.js --port 0`（`server.js:719-741`：`--port 0` → `listen(0)`，端口由系统分配）。**端口不能从启动日志取**：日志打的是命令行里的数字，`--port 0` 时就是 `http://127.0.0.1:0/`（`server.js:727`；v1.3 与 v1.4 两次实跑都如此）。真实端口按 PID 查：子进程起来后每 150ms 跑一次 `netstat -ano -p TCP`（`child_process.execFileSync`，系统自带），取「状态 `LISTENING` 且 PID = `child.pid`」那一行的本地端口（状态词是英文、不随界面语言变）；15 秒内查不到就记 `[FAIL]` 并走收尾。拿到端口先核 ≠ 47730。子进程环境变量 `USERPROFILE` / `HOME` 指到 `home/`——注册表与设置都按 home 定位（`engine/gui/lib/registry.js:10-11`、`engine/gui/lib/engine.js:16`，须在进程启动前给，先例 `engine/gui/test/gui.test.js:12-14`）。**不得连 47730**。
   - 启动实例前预写 `home/.ai-project-engine/settings.json` = `{"onboarded": true, "lang": "zh-CN"}`（**不写 `moduleLayout`**，缺省回读由 WV-00 / WV-25 断言）：跳过首启向导（`engine/gui/src/App.vue:24`）、固定语言（服务端启动时读 `settings.lang`，`server.js:725-726`）。
   - 夹具项目经 `POST /api/projects/wizard` 孵化（请求体见夹具节 F-PM1；未激活的项目读不到 profile 的 INDEX，§1.2），核对响应 `project.root` 落在 `fixtures/` 之内；INDEX 直接写盘到 `fixtures/…/profiles/smoke-pm/workspace/INDEX.md`（流水线路由每个请求现读 INDEX——`server.js:560-565` 的 `readFirst`，不用重启；Gate 1 第二轮 I2-5 更正：v1.4 写的 `server.js:55` 是静态文件的读盘响应）。
   - 前置：`engine/gui/www-dist/index.html` 存在（判法同 `server.js:37` 的 `distBuilt()`——没构建时服务端对页面请求只回降级提示页，`server.js:674-676`，走查无从进行）；不存在就由脚本打印「先 `cd engine/gui && npm run build`」并 exit 1，脚本不自己构建。
4. 无头 Edge：`--headless=new`、`--user-data-dir=<临时目录>`、`--remote-debugging-port=0`（系统分配；端口从 `<user-data-dir>/DevToolsActivePort` 第一行读，本机实测起进程后约 0.4 秒出现）、`--window-size=1440,900`，另带 `--no-first-run --no-default-browser-check --disable-extensions --disable-sync --disable-component-update --disable-background-networking`，参数末尾带启动地址 `about:blank`（让唯一的页面目标确定下来，见下）。经 DevTools 协议驾驭：全局 `WebSocket` 连页面目标的 `webSocketDebuggerUrl`（`GET http://127.0.0.1:<调试端口>/json/list` 列目标），`Page.navigate` / `Runtime.evaluate` 做 DOM 断言、`Page.captureScreenshot` 截图、`Fetch` 域拦截、`Emulation` 域改视口。**页面目标按类型取，不按 URL**：本机全新 profile 下 Edge 仍自带若干扩展的后台页与服务工作线程，`type === 'page'` 的目标恰一个——今天实测是 `edge://newtab/`（另一次是它跳转后的 `https://ntp.msn.cn/edge/ntp?…`），v1.3 记的 `about:blank` 没有出现。**脚本把启动地址写死**：启动参数末尾带 `about:blank`，唯一的 page 目标就是它（Gate 1 v2 报告 §6 的观察——它显式带这个参数启动时读到的是 `about:blank`；本设计没有为此另跑）。无论哪种，都取那唯一的一个，导航后以「`location.href` 以实例地址开头」复核。每条协议命令带超时（15 秒没回包按 `[FAIL]` 处理）；全局看门狗（如 120 秒没有新输出）到点按 PID 结束两个子进程并 exit 1——拦截处理器一旦抛错又没放行，页面的那个请求会永远挂着。**几何断言用实际量到的值**：`--window-size=1440,900` 的无头窗口 `window.innerWidth` 实测 1414（不是 1440），列数、等宽、末行靠左都按 `getBoundingClientRect()` 与 `getComputedStyle()` 的实测值对账，不按窗口宽度推算。详情页地址 `http://127.0.0.1:<端口>/#/project/<项目 id>`（`engine/gui/src/router.js:10-11`），设置页 `#/settings`（`:14`）。
5. 期望值不硬编码：界面文案从 `engine/gui/src/lang/{zh-CN,en}.mjs` 导入后插值；数据期望从 `GET /pipeline` 响应的 `result` 回读后按 D-PM-2 / D-PM-6 自算（排序、看板分列、每格 / 每点的类名、`trackName`、`detailLine`、段完成数都在脚本里按 D-PM-7 的函数表算一遍）。
6. 逐行打印 `[ok] <行号> <说明>` / `[FAIL] <行号> <说明——实际值 / 期望值>`；全过 exit 0，任一失败 exit 1。
7. 截图存 `engine/design/engine-gui-project-modules/verify-shots/`（每个场景至少一张，文件名带行号）。
8. 收尾：Edge 与临时实例两个进程都记下 PID，**只按 PID 结束**，任何退出路径（含异常、看门狗）都执行——Edge 先发 DevTools 协议命令 `Browser.close` 让它自己退（本机多次实跑退出码 0、无残留子进程），5 秒没退再 `edgeChild.kill()`；实例 `serverChild.kill()`。判断进程是否结束要看 `exitCode` 与 `signalCode` 两个都为空才算还在（被信号结束时 `exitCode` 仍是 null、`signalCode` 是 `SIGTERM`，v1.4 实跑踩到）；或者再查一次 `netstat` 该 PID 没有监听行。两个进程都退出后再删临时目录，删不掉隔 0.3 秒重试几次。不按进程名结束任何进程（`taskkill /IM`、按名称 `Stop-Process` 都不行），不探活、不连 47730。

响应 / 请求改写（加载 / 出错 / 老服务端三态、「重取失败」与「切换失败」要靠它；真实服务上这些分支没有确定构造，§1.2）：

- `Fetch.enable` 带 `{ urlPattern: '*/api/projects/*/pipeline', requestStage: 'Response' }`，在 `Fetch.requestPaused` 事件里按当前模式处理（v1.3 三种做法本机实跑通过，v1.4 沿用）：
  - 关改写 = `Fetch.disable`（要换模式时再 `Fetch.enable`）。
  - 拖住（加载态）= 收到事件先不回包，等 N 毫秒再 `Fetch.continueResponse`。
  - 老服务端 = `Fetch.getResponseBody` 取体（返回的 `base64Encoded` 为真要先解 base64——本机实测为真），`JSON.parse` 后删 `result.modules`、`result.moduleSummary`，再 `Fetch.fulfillRequest` 回给页面（`responseCode` 用事件里的 `responseStatusCode`，`Content-Type: application/json; charset=utf-8`，体重新 base64）。
  - 出错态 = `Fetch.fulfillRequest`，`responseCode: 503`、体 `{"ok": false, "error": "<短句>"}`。不要用 `Fetch.failRequest`：那是网络层失败，页面拿到的是 `fetch` 自己抛的 `TypeError: Failed to fetch`（实测），走不到 `api.js` 里「`{ok:false}` → 短句」那条路（`engine/gui/src/api.js:8-10`）。
- **计数**：每次 `Fetch.requestPaused`（pipeline 的 URL）都给一个计数器 +1 再按模式处理——「形态切换不重取」（WV-30 / WV-35）断言这个数前后相等。
- **切换失败**（WV-36）：另开一组 `Fetch.enable`，`patterns: [{ urlPattern: '*/api/settings', requestStage: 'Request' }]`；事件里 `request.method === 'PUT'` 的 `Fetch.fulfillRequest` 回 500、体 `{"ok": false, "error": "<短句>"}`，其余（GET）`Fetch.continueRequest`。不能放到响应阶段去改——那样真实的 PUT 已经落库，界面报失败而服务端已经变了。v1.4 实跑：页面拿到 `500 {"ok":false,"error":"probe-rejected"}`，同一次启用期间 GET 照常 200，`Fetch.disable` 后一切如常。
- **窄窗**（WV-33）：`Emulation.setDeviceMetricsOverride({ width: 700, height: 900, deviceScaleFactor: 1, mobile: false })` → 断言 → 再设 721 → 断言 → `Emulation.clearDeviceMetricsOverride`。v1.4 实跑：设 700 后 `window.innerWidth` = 700、`matchMedia('(max-width: 720px)').matches` 为真、按该媒体查询写的样式即时生效；721 与清除后都回到原值。用完必须清除，否则后面的几何断言全在窄视口下量。
- 处理器整体包 try / catch：出了错也要把那个请求放行（响应阶段 `Fetch.continueResponse`、请求阶段 `Fetch.continueRequest`）并记一条 `[FAIL]`，否则页面里这个请求永远挂着。

流水线条请求的是同一个 URL，改写会同时作用于它——它不读新字段、失败时显示自己的降级行，不影响本分区的断言。页内触发总览重拉：点操作区的 doctor 钮（`OpsSection.vue:47` → `emit('refresh')` `:25` → `onSectionRefresh` `DetailView.vue:34-36`）。

断言清单：

| 行 | 前置 / 动作 | 断言 |
|----|------------|------|
| WV-00 | 环境自检，不渲染 | `www-dist/index.html` 在；Edge 可执行文件在；实例已启动且端口 ≠ 47730；`GET /api/settings` 响应里 `settings.effectiveRoot` = 本仓根、`settings.ok` = true（实例归属守卫；外层 `ok` 只代表请求成功）、**`settings.moduleLayout` = `cards`**（预写设置没有这个键——缺省回读）；夹具孵化成功，`GET /pipeline` 的 `result.modules` 长度 1、`result.moduleSummary` = {1,0,0,1} |
| WV-01 | F-PM1，进详情 | `#modules.detail-section` 在；它的前一个兄弟是 `.pipe-bar`、后一个兄弟是 `#domains`（落位）；mini-nav（`.mini-nav a`）仍是 4 枚、不含「功能模块」；`data-layout` = `cards`；切换条 `.mod-switch[role="group"]` 的 `aria-label` = `gui.modules.layoutLabel`，恰 3 个 `.mod-switch-btn`、文字依次 = 三句形态名、`aria-pressed` 只有第一枚是 `true`、只有第一枚带 `.on`；**三枚钮的 `getComputedStyle(钮).opacity` 都是 `1`**（Gate 1 第二轮 W2-1：选择器写成 `.mod-switch-btn` 时实测这里是 0.6） |
| WV-02 | 同上 | 标题 = `gui.modules.title`；汇总 = `gui.modules.summary`(1,0,0,1)；恰 1 张卡：名称 `smoke-pm`、域 `core`、芯片 `chip`（无修饰类）文字 = 未开始、`.mod-seg` 恰 1 行 = `gui.modules.segCount`(0,5)、5 个格全是 `.pending`；卡宽 = 网格宽 / 列数（列数按 `repeat(auto-fill, minmax(280px, 1fr))` 与**实测**网格宽算，不被拉满整行）；`.mod-more` 不在；`.mod-list` / `.mod-board` 不在 |
| WV-03 | INDEX 改为 F-PM6，回列表（`#/`）再进 | 恰 6 张卡，名称次序 = order-entry、reports、read-model、settings、auth、import-slice；汇总 = (6,2,3,1) |
| WV-04 | 同上 | 每张卡逐项 = 回读自算：芯片类与文字（auth / import-slice = `chip ok` + 已完成；order-entry / reports / read-model = `chip info` + 进行中；settings = `chip` + 未开始）；域文字；`.mod-seg` 第一行 = `segCount`(done, counted)；read-model 有 `segSkipped`(2)、import-slice 有 `segSkipped`(4)、其余四张没有不计入句 |
| WV-05 | 同上 | 每张卡 `.mod-track` 恰 5 个格，类名序列 = 回读 `stages[].status`（null → `na`）：如 read-model = complete / in_progress / na / na / complete |
| WV-06 | 同上 | 每张卡 `.mod-track` 的 `role` = `img`、`aria-label` = 五段「标题 · 状态词或不计入」用「 · 」连接（标题取回读 `stages[].title`），逐张相等；格都是 `aria-hidden` |
| WV-07 | 同上 | 每格 `title` = 该段的「标题 · 状态词或不计入」；名称 `title` = 全名 |
| WV-08 | 同上 | 几何（实测值）：所有卡等宽（±1）且宽 ≥ 280 − 0.5；同行卡 Top 相等、Bottom 相等（等高）；每行首卡 Left = `.mod-grid` Left（末行靠左）；列数 = 按 `repeat(auto-fill, minmax(280px, 1fr))` 与网格实测宽算出的理论值；末行不满时右侧留空、末行的卡不比首行宽 |
| WV-09 | 同上 | 卡片级无交互：`.mod-grid` 内没有 `button` / `a` / `details` / `input` / `[tabindex]`；`.mod-card` 的 `cursor` 计算值不是 `pointer`；`#modules` 内可聚焦元素恰 3 个 = 三枚 `.mod-switch-btn`（6 张卡未折叠，没有 `.mod-more`） |
| WV-10 | INDEX 改为 F-PM12，回列表再进 | 恰 10 张卡，次序 = order-entry、reports、read-model、settings、mod-07 … mod-12；汇总 = (12,2,3,7)；`.mod-more` 可见、文字 = `gui.modules.showAll`(12) |
| WV-11 | 点 `.mod-more` | 12 张卡、次序 = 全量（末两张 auth、import-slice）；`.mod-more` 消失 |
| WV-12 | 回列表再进 | 回到 10 张卡 + `.mod-more`（重进回折叠） |
| WV-13 | 展开全部后，INDEX 改为 F-PM12b，不离开页面，点操作区 doctor 钮 | 页面不重载、卡片次序就地换新 = order-entry、reports、read-model、mod-07、settings、mod-08 … mod-12、auth、import-slice；汇总 = (12,2,4,6)；期间 `.empty` 没有出现过；仍是展开态（12 张） |
| WV-14 | 同一页面；开启「`/pipeline` 回 503」改写，再点 doctor 钮 | 卡片张数与次序不变（内容不动）；出现错误 toast（`.toast.error .toast-text`），文字 = `gui.modules.loadFailed`(短句) |
| WV-15 | 关改写；开启「拖住 `/pipeline` 响应」，回列表再进 | `#modules` 在、标题在、`.empty` 文字 = `gui.common.loading`；没有 `.mod-grid` / `.mod-list` / `.mod-board` / `.mod-summary`；**切换条 3 钮在、仍是第一枚选中**；放行后变成有内容 |
| WV-16 | INDEX 改为空（`modules: []`），回列表再进 | `#modules` 在；`.empty` 文字 = `gui.modules.empty`；没有 `.mod-grid` / `.mod-list` / `.mod-board` / `.mod-summary` / `.mod-more` / `.err-msg`；切换条在、选中态不变 |
| WV-17 | INDEX 改为无法解析，回列表再进 | `#modules .empty` 文字 = `gui.modules.unreadable`(`gui.pipeline.badYaml`)；同页流水线条文字含 `gui.pipeline.badYaml`；切换条在、选中态不变 |
| WV-18 | INDEX 改为无索引，回列表再进 | `#modules .empty` 文字 = `gui.modules.unreadable`(`gui.pipeline.noIndex`)；切换条在、选中态不变 |
| WV-19 | INDEX 还原为 F-PM6；开启「`/pipeline` 回 503」，回列表再进 | `#modules` 在；`.err-msg` 文字 = `gui.modules.loadFailed`(短句)；没有 `.toast`（首次失败不弹）；没有三种形态的容器；切换条 3 钮都没有 `disabled` |
| WV-20 | 关 503；开启「删 `modules` / `moduleSummary`」，回列表再进 | `#modules` 不在 DOM；流水线条照常（`.pipe-bar` 在，含当前阶段芯片） |
| WV-21 | 关改写；INDEX 改为 F-PM8，回列表再进 | 8 张卡，次序 = order-entry、reports、read-model、settings、audit-notes、（未命名）、auth、import-slice；汇总 = (8,2,3,3)；`audit-notes` 卡：芯片未开始、没有 `segCount` 行、有 `segSkipped`(5)；未命名卡：名称文字 = `gui.modules.unnamed`、没有 `.mod-domain`、有 `segCount`(0,1) 与 `segSkipped`(4) |
| WV-22 | `PUT /api/settings {lang: "en"}` 后重载（F-PM8 页面） | 标题 / 汇总 / 三枚状态词 / 段完成数 / 不计入句 / 切换条的 `aria-label` 与三钮文字 / `aria-label` / 格 `title` 逐字 = en 字典 + **en 段标题（`Design D0-D4` 等，`engine/cli/lib/lang/en.js:346-348`——D-PM-4 的修法生效后才成立）**；同页流水线条「当前」芯片里的阶段名也是 en；`#modules` 内可见文字无 CJK；随后 `PUT {lang: "zh-CN"}` 切回 |
| WV-23 | `PUT /api/settings {theme: "light"}` 后重载 | `.mod-card` 的 `border-color` 计算值 = 浅色 `--border`（`styles.css:30`）；`.mod-seg-cell.in_progress` 的 `background-color` = 浅色 `--accent`（`:36`）；随后切回 `dark` |
| WV-24 | 全程 | `verify-shots/` 里有每个场景的截图（WV-01 / 03 / 10 / 11 / 15–21 / 27 / 28 / 31 / 33 / 34 各至少一张） |
| WV-25 | 关改写；进设置页（`#/settings`） | `.module-layout-pick` 在；`h3` = `gui.modules.layoutLabel`；说明 = `gui.settings.moduleLayoutHint`；`.theme-pick[role="group"]` 的 `aria-label` 同 `h3`；恰 3 张 `.theme-card`，文字依次 = `moduleLayoutCardsDefault` / `layoutList` / `layoutBoard`；只有第一张带 `.on` 与 `aria-pressed="true"`；它在样式风格那块之后、语言那块之前（DOM 次序） |
| WV-26 | INDEX 改为 F-PM6；设置页点第二张（清单表） | 出现 toast `.toast.success .toast-text` = `gui.settings.moduleLayoutSaved`(清单表)；`GET /api/settings` 回读 `moduleLayout` = `list`；`.on` / `aria-pressed` 转到第二张；进 F-PM6 详情：`data-layout` = `list`、`.mod-list` 在、`.mod-grid` / `.mod-board` 不在、切换条第二枚选中 |
| WV-27 | 同一页面（清单表·行与次序） | `details.mod-row` 恰 6、次序 = order-entry、reports、read-model、settings、auth、import-slice；每行 `summary.mod-row-head`：名称文字与 `title`、域文字、`.mod-seg` = `segCount`、芯片类与文字逐项 = 回读自算；初始 `details[open]` 数 = 0、没有 `.mod-detail`；汇总 = (6,2,3,1) |
| WV-28 | 同一页面（清单表·互斥） | 点第 2 行行头 → 只有第 2 行 open，它的 `.mod-detail` 文字 = 回读自算的 `detailLine`；点第 4 行行头 → 第 2 行合上、第 4 行 open、`.mod-detail` 恰 1 个；再点第 4 行行头 → 全部合上 |
| WV-29 | 同一页面（清单表·键盘与可聚焦面） | 6 个行头逐个 `.focus()` 后 `document.activeElement` 是它；`#modules` 内可聚焦元素 = 3 枚切换钮 + 6 个行头（没有 `.mod-more`）；`.mod-list` 内没有 `button` / `a` / `input` |
| WV-30 | 同一页面（标题行切换） | 记下 pipeline 拦截计数 n；点第三枚 `.mod-switch-btn`（状态看板）→ 页面不重载（`location.href` 不变）、`data-layout` = `board`、`.mod-board` 在、`.mod-list` 不在、切换条第三枚选中；pipeline 计数仍是 n（**不重取**）；`GET /api/settings` 回读 `board`；回设置页（不重进详情）→ `.on` / `aria-pressed` 在第三张（两处同步）；**页面取到设置也合流**（Gate 1 第二轮 I2-3）：在详情页时经 API 直接 `PUT /api/settings {moduleLayout: "list"}`（模拟另一个客户端改了——没有推送，详情页此时不变），回设置页 → `.on` / `aria-pressed` 回到第二张（设置页 `load()` 从服务端合流），再点第三张切回 `board`；`Page.reload` 整页后再进详情 → 仍是 `board`（启动时从服务端读回） |
| WV-31 | F-PM6，看板（结构与内容） | `.mod-col` 恰 3、`data-status` 依次 in_progress / pending / complete；`.mod-col-title` = 三枚状态词、`.mod-col-count` = 3 / 1 / 2；条目数 3 / 1 / 2，各列内名称次序 = 回读自算；每个条目：`.mod-name` 文字与 `title`；`.mod-dots` 的 `role` = `img`、`aria-label` = 回读自算的 `trackName`、点是 `aria-hidden`；`.mod-dot` 个数 = `counted`、类名序列 = 回读 `stages[].status` 去掉 null（如 read-model = complete / in_progress / complete，import-slice = complete 一个点）；`.mod-seg` = `segCount`；条目内没有 `.mod-domain`、没有不计入句；`.mod-more` 不在 |
| WV-32 | 看板·空列 | INDEX 改为 F-PM6D，回列表再进：进行中列有 `.mod-col-empty` = `colEmptyInProgress`、未开始列 = `colEmptyPending`、已完成列 6 条且没有 `.mod-col-empty`；三列都**没有** `.mod-col-folded`（真实个数为 0 的列只出空列句——W2-3 的反面）；计数 0 / 0 / 6；汇总 = (6,6,0,0)。再改 F-PM1：进行中列与已完成列各出空列句（`colEmptyInProgress` / `colEmptyComplete`）、未开始列 1 条、三列都没有 `.mod-col-folded`；计数 0 / 1 / 0 |
| WV-33 | 看板·窄窗折行（INDEX 还原 F-PM6） | 视口仿真宽 700：`.mod-board` 计算样式的 `grid-template-columns` 只有 1 个轨道，三列 Left 相等（±1）、Top 递增；宽 721：3 个轨道，三列 Left 递增（±1 间距相等）、Top 相等；`clearDeviceMetricsOverride` 后仍是 3 列 |
| WV-34 | 清单表与看板的折叠（INDEX 改 F-PM12，回列表再进；此时形态是看板） | **看板（折叠成 10 条）**：条目 3 + 7 + 0 = 10、计数 3 / 7 / 2；已完成列**没有** `.mod-col-empty`、有 `.mod-col-folded` 且文字 = `gui.modules.colFolded`(2)——与列头计数 2 对得上（W2-3 的正面）；进行中 / 未开始两列两种说明句都没有（未被折叠）。点第二枚切到清单表（不重进）：10 行 + `.mod-more`(12)；先点开第 3 行（read-model），再点 `.mod-more` → 12 行、钮消失、第 3 行仍展开（`details[open]` 恰 1 个，`.mod-detail` 文字不变——展开全部不动 `openKey`）。点第三枚切回看板（不重进）：12 条（3 / 7 / 2，末列 auth、import-slice）、`.mod-col-folded` 消失、`.mod-col-empty` 也不在（W2-3 的另一面：展开后这一列有真实条目）、`.mod-more` 不在（展开全部跨形态保持）。回列表再进 → 回到 10 条 + 已完成列折叠句(2) + `.mod-more`(12) |
| WV-35 | 形态来回切（F-PM12；先点 `.mod-more` 展开全部，点第二枚切到清单表、点开第 2 行） | board → cards → list → board 每切一次：pipeline 计数不变；每个形态下条目数都是 12（仍是展开态）、`.mod-more` 不在；**切回清单表那一步第 2 行仍展开**（`details[open]` 恰 1 个、`.mod-detail` 文字 = 第 2 行的明细句——形态来回切不动 `openKey`，Gate 1 第二轮 I2-4）；回列表再进 → 回到 10 |
| WV-36 | 切换失败有提示（先点第二枚切到清单表） | 开启「`PUT /api/settings` 回 500」（请求阶段）；点第一枚（进度卡片）→ toast `.toast.error .toast-text` = `gui.modules.layoutSaveFailed`(短句)；`data-layout` 仍是 list、切换条选中态不变；`GET /api/settings` 回读仍是 list；关改写再点第一枚 → 成功变成 cards |
| WV-37 | 另两种形态下的四态抽查 | list 形态：INDEX 改空 → `.empty` = 空态文案、`.mod-list` 不在；开启 503 回列表再进 → `.err-msg` = `loadFailed`(短句)、`.mod-list` 不在；关 503、切到 board、INDEX 改无索引回列表再进 → `.empty` = `unreadable`(`noIndex`)、`.mod-board` 不在；三步里切换条都在且选中态正确 |
| WV-38 | 全程 | `verify-shots/` 里三种形态各至少一张有内容的截图（文件名带行号），外加看板窄窗一张、看板折叠句一张（WV-34） |

**WinUI 元素级冒烟**（`tools/smoke-ui/Program.cs` 新增 PM 段）

段落位：行表 `PMRows` + `RunPMSegments`（形态同 P6 段：`P6Rows` `:8134-8141`、`RunP6Segments` `:8164-8199`——段首检查 `_aborted`、各子段用 `Guard` 包、段尾小结）；全量跑接在 P6 之后（`:819` 之后加一行调用）；反向验证开关 `--pmonly`（`ParseArgs` 的无值开关循环 `:1248-1253` 加一项；`Main` 预写 `settings.json` `onboarded=true + defaultParentDir=<home>\pm-projects`，同 `:255-263`，**不预写 `moduleLayout`**；`RunAssertions` 的 only 分发 `:391-414` 加一支）；段首先认一次界面语言（`_lang = DetectLang()`，`:1469`）并把 `_f1Id` / `_f1Root` 指到本段夹具（`GoList()` 的就绪判据是 F1 卡片 `:1876`；`--pmonly` 下前段没跑，先例 `:4394`）；文件头注加一段 PM 说明。反向验证的运行方式沿 P3–P6：隔离发布 + 独立端口（47793–47799 里确认空闲的）+ 独立 Mutex，直接跑驱动带 `--pmonly`（`engine/design/engine-gui-winui-native/22-impl-p3.md:427`）。夹具改写用 `PUT doc`（`api/projects/<id>/doc`，`path` = `profiles/smoke-pm/workspace/INDEX.md`，`Program.cs:2248` 同款），每次改完「回列表再进」用 `GoList()` + `EnterDetail(CardId(id))`。

**段首的窗口与读数约定（Gate 1 W-2 的落点）**

- **先定窗口尺寸**：段首先调 `TallWindowForPM()`——写法照 `TallWindowForP5`（`Program.cs:5810-5825`）：逻辑目标 1440 × 1700 × `DpiAware.SystemScale`（`:357-362`）经 `SetWindowPos`（`:4343-4344`）申请，`Thread.Sleep(600)`，把申请值与 `GetWindowRect` 的实际值落一行 `Info`（请求超屏时 OS 按屏幕工作区钳高，实际值才是后面几何断言的依据）。全量跑与 `--pmonly` 两种模式由此得到同一个窗口，不再随前段遗留尺寸漂移。
- **读矩形前先滚入视口**：任何一行要量矩形（PM-06、PM-08、PM-17、PM-20），先对被量的容器 `TryScrollIntoView`（`:4646-4650`）并等 600ms，再读；读到的矩形宽高都为 0 记 `[FAIL]`，说明写「矩形退化（元素被视口裁掉）」，不当成通过。
- **实体化口径**：卡片网格是 `AdaptiveGridLayout`（非虚拟化布局，`Views/AdaptiveGridLayout.cs:12`），卡全部在树上；清单表与看板的条目是 `StackLayout`（按视口实体化），所以这两处数条目之前同样先滚入视口，行表里写明「滚到清单 / 看板顶部」。
- **新增三个驱动小函数**：`ItemStatus(el)`（读 UIA `ItemStatus`，FlaUI 5.0.0 的 `AutomationElement.ItemStatus`）；`ExpandState(el)`（读 `ExpandCollapse` 模式的 `ExpandCollapseState`，既有的 `Expand` / `Collapse` 在 `:1837-1847`）；`NarrowWindowForBoard()`（见 PM-20）。
- 泄漏扫描豁免表 `LeakDataIds`（`:8960-8991`）加 `ModulesGrid`、`ModulesList`、`ModulesColInProgress`、`ModulesColPending`、`ModulesColComplete`（数据容器，理由行照 `:8962-8990` 的写法）；`:8966` 那行注释里的「服务端恒中文」改成「阶段名随服务端语言」（W-1 之后的事实），豁免不动。

| 行 | 前置 / 动作 | 断言（上屏 / 消失 / 回读 / 量测） |
|----|------------|-----------------------------------|
| PM-01 | 段首守卫与夹具：`TallWindowForPM()`（Info 行有申请值与实际值）；核对 `GET /api/settings` 的 `effectiveRoot` = 本次发布目录的 engine-root；`POST /api/projects/wizard` 孵化 `smoke-pm`（`parentDir` = `<tmp>/fixtures/pm-parent`）；回读 `/pipeline` 与 `/api/settings` | 回读：`settings.moduleLayout` = `"cards"`（预写设置无此键——缺省回读）；`modules` 是数组、长度 1；`moduleSummary` = {1,0,0,1}；`modules[0]` 的 `status` / `counted` / `done` / `stages[].status` 与驱动按向导模板（`scaffold.js:70-82`）自算逐项相等；`current` = `design`、`nextCommand` = `/design`、`stages` 五项、`reason` = null（老字段形状不变） |
| PM-02 | 全新项目（单模块、全未开始）；进 `smoke-pm` 详情 | `ModulesSection` 在树上；`ModulesTitle` = `Modules.Title`；**形态 = B**：`ModulesGrid` 在、`ModulesList` / `ModulesBoard` 不在；`ModulesState` 不在；`ModulesSummary` = `Modules.Summary`(1,0,0,1)；`ModulesGrid` 恰 1 张卡，可读名 =「smoke-pm 未开始 core 0/5 段完成」（驱动按串表自算）；`ModulesViewSwitch` 在，三钮名字 = `Modules.LayoutCards` / `LayoutList` / `LayoutBoard`，`ItemStatus` = on / off / off；`ModulesShowAllBtn` 不在 |
| PM-03 | 同一页面 | 堆叠次序：`ModulesSection` 的 Top 大于流水线条（`PipelineBar` 或 `PipelineNoIndexText`）、小于 `DomainsSection`；锚点胶囊（`DetailNavPills` 子节点）仍恰 4 枚且逐枚 = `ExpectedPills()`（本分区不进导航） |
| PM-04 | `PUT doc` 把 INDEX 整篇覆写为 F-PM6；回列表再进 | 恰 6 张卡，可读名逐张 = 驱动自算，次序 = order-entry、reports、read-model、settings、auth、import-slice；每张卡的芯片文字（`Modules.StatusInProgress` ×3、`Modules.StatusPending`、`Modules.StatusComplete` ×2）与域文字在卡内文本里；`ModulesSummary` = (6,2,3,1)；`ModulesState` 不在 |
| PM-05 | 同一页面，逐卡找进度条 | 每张卡里有一个可读名 = 五段「标题 · 状态词 / 不计入」依次用「 · 」连接的分组（标题取回读 `stages[].title`；不计的段代入 `Modules.StageNotCounted`），逐张相等；卡内文本含 `Modules.SegCount`(done, counted)；read-model 卡含 `Modules.SegSkipped`(2)、import-slice 卡含 `Modules.SegSkipped`(4) |
| PM-06 | 同一页面；先把 `ModulesGrid` 滚入视口，读各卡矩形，按 Top 相同分行 | 每张卡宽 ≥ 280 逻辑像素（× `DpiAware.SystemScale`，`Program.cs:357-362`；容差 2）；所有卡等宽（±1）；同一行的卡 Left 递增、相邻间距相等（±1）；每行首卡 Left = `ModulesTitle` Left（±1，末行靠左）；末行不满时末行首卡仍贴左、末行的卡不比首行宽；同一行的卡 Bottom 相等（±1，等高）。6 张卡在 3 列下末行是满的，此时「末行不满」两条由 PM-08 兜住 |
| PM-07 | INDEX 覆写为 F-PM8；回列表再进 | 恰 8 张卡，次序 = order-entry、reports、read-model、settings、audit-notes、（未命名）、auth、import-slice；`audit-notes` 卡：可读名不含任何「x/y 段完成」片段、含 `Modules.SegSkipped`(5)、芯片 = `Modules.StatusPending`；未命名卡：卡内文本含 `Modules.Unnamed`、不含任何域值；`ModulesSummary` = (8,2,3,3) |
| PM-08 | INDEX 覆写为 F-PM12；回列表再进 | 恰 10 张卡，次序 = order-entry、reports、read-model、settings、mod-07 … mod-12；`ModulesSummary` = (12,2,3,7)；`ModulesShowAllBtn` 在、文字 = `Modules.ShowAll`(12)；先滚入视口再几何复核 PM-06 的几条（10 张卡在 3 列或 4 列下末行都不满：末行首卡贴左、卡等宽） |
| PM-09 | 点 `ModulesShowAllBtn`；再回列表重进 | 点后：恰 12 张卡、次序 = 全量（末两张 auth、import-slice）；`ModulesShowAllBtn` 消失（`WaitIdGone`）。重进：恰 10 张卡、`ModulesShowAllBtn` 回来（重进回折叠） |
| PM-10 | 重进后（10 张卡）；`PUT doc` 把 INDEX 换成 F-PM12b；**不重进**，`ClickId("OpsDoctorBtn")` 触发总览重拉（doctor 完成后 `RequestRefresh(Overview)`，`OpsSection.xaml.cs:95-101`） | 重拉完成后不重进：10 张卡的次序就地换成 order-entry、reports、read-model、mod-07、settings、mod-08 … mod-12；`ModulesSummary` = `Modules.Summary`(12,2,4,6)；`ModulesState` 全程不在（已有内容的重取不进加载态） |
| PM-11 | 先 `PUT doc` 把 INDEX 覆写回 F-PM12（PM-10 换成了 F-PM12b）；点导航进设置页 | `SettingsModuleLayoutHead` = `Modules.LayoutLabel`；`SettingsModuleLayoutHint` = `PageSettings.ModuleLayoutHint`；三张卡在且名字 = `PageSettings.ModuleLayoutCardsDefault` / `Modules.LayoutList` / `Modules.LayoutBoard`；`SettingsModuleLayoutCardsBtn` 的 `ItemStatus` = on，另两张 off；本节在样式风格节之后、语言节之前（三节的头元素 Top 递增） |
| PM-12 | 点 `SettingsModuleLayoutListBtn`（即清单表那张）；再进 `smoke-pm` 详情（INDEX 仍是 F-PM12） | 消息条（`MsgAfter`，`Program.cs:1969`）= `PageSettings.ModuleLayoutSaved`(清单表)；回读 `settings.moduleLayout` = `"list"`；三张卡 `ItemStatus` = off / on / off；进详情后 `ModulesList` 在、`ModulesGrid` / `ModulesBoard` 不在、`ModulesViewListBtn` 的 `ItemStatus` = on；10 行 + `ModulesShowAllBtn`(12) |
| PM-13 | 同一页面（清单表·行与次序）；先把 `ModulesList` 滚入视口 | `ModulesList` 恰 10 行，可读名逐行 = 驱动自算（名称 + 状态词 + 域 + 段完成数），次序 = order-entry、reports、read-model、settings、mod-07 … mod-12；每行头里芯片文字与域文字在行文本里；`ModulesDetailText` 不在树上（初始没有展开的行）；`ModulesSummary` = (12,2,3,7) |
| PM-14 | 同一页面（互斥） | `Expand` 第 2 行（reports）→ `ModulesDetailText` 恰 1 个，文本 = 驱动自算的明细句（五段「标题 状态词」用「 · 」连接）；`Expand` 第 4 行（settings）→ 第 2 行 `ExpandState` = Collapsed、第 4 行 = Expanded、`ModulesDetailText` 仍恰 1 个且文本 = settings 的明细句（五段都是未开始）；`Collapse` 第 4 行 → `ModulesDetailText` 不在树上 |
| PM-15 | 同一页面（清单表·折叠与展开态保持） | 先 `Expand` 第 2 行（reports）→ 点 `ModulesShowAllBtn` → 12 行、钮消失、**第 2 行仍展开**（`ModulesDetailText` 仍恰 1 个、文本不变——展开全部不动 `_openIndex`，Gate 1 第二轮 I2-4）；回列表重进 → 10 行、钮回来、没有展开的行 |
| PM-16 | 重进后（10 行、清单表）：`Expand` 第 3 行，点 `ModulesViewBoardBtn`，再点 `ModulesViewListBtn` | 点看板钮：`ModulesBoard` 在、`ModulesList` 不在（同一分区实例就地换形态，没有重进）；三钮 `ItemStatus` = off / off / on；回读 `settings.moduleLayout` = `"board"`；`ModulesSummary` 仍是 (12,2,3,7)、`ModulesShowAllBtn` 仍在（数据没重取、折叠态保持）。点清单表钮切回：`ModulesList` 在、**第 3 行仍展开**（`ModulesDetailText` 恰 1 个、文本 = 第 3 行的明细句——形态来回切不动 `_openIndex`）；再点看板钮停在 board。**回到设置页** → `SettingsModuleLayoutBoardBtn` 的 `ItemStatus` = on、另两张 off（两处同步）；**页面取到设置也合流**（Gate 1 第二轮 I2-3）：在设置页经 API 直接 `PUT {moduleLayout: "cards"}`（模拟另一个客户端改了）、点导航离开再进设置页 → 第一张 on、另两张 off；再点第三张切回 board |
| PM-17 | 回详情页（仍是 F-PM12、board）；先把 `ModulesBoard` 滚入视口 | 三列清单 `ModulesColInProgress` / `ModulesColPending` / `ModulesColComplete` 都在树上；宽态：三者 Left 递增、Top 相等（±1）；列头 `…Title` = 三枚状态词、`…Count` = 3 / 7 / 2（数的是全量）；条目可读名逐条 = 驱动自算（名称 + 状态词 + 段完成数，不含域），进行中列 3 条（order-entry、reports、read-model）、未开始列 7 条（settings、mod-07 … mod-12；先滚到使它们都实体化）；已完成列 0 条 + `ModulesColCompleteFolded` = `Modules.ColFolded`(2)、`ModulesColCompleteEmpty` 不在树上（折叠把已完成列截空——出折叠句、不出空列句，与列头计数 2 对得上）；进行中 / 未开始两列的 `…Empty` / `…Folded` 都不在树上；每个条目里有一个可读名 = `TrackName` 的分组；条目文本含 `Modules.SegCount` |
| PM-18 | INDEX 覆写为 F-PM6D；回列表再进 | `ModulesColInProgressEmpty` = `Modules.ColEmptyInProgress`、`ModulesColPendingEmpty` = `Modules.ColEmptyPending`、`ModulesColCompleteEmpty` 不在树上；三个 `…Folded` 都不在树上（真实个数为 0 的列只出空列句——W2-3 的反面）；计数 0 / 0 / 6；已完成列 6 条、次序 = INDEX 声明次序；`ModulesSummary` = (6,6,0,0) |
| PM-19 | INDEX 覆写为 F-PM12；回列表再进（看板·折叠） | 条目 3 + 7 + 0 = 10、计数 3 / 7 / 2、已完成列 `ModulesColCompleteFolded` = `Modules.ColFolded`(2) 且 `ModulesColCompleteEmpty` 不在树上（W2-3 的正面）、进行中 / 未开始两列两种说明句都不在、`ModulesShowAllBtn`(12)；点它 → 12 条（3 / 7 / 2，末列 auth、import-slice）、`ModulesColCompleteFolded` 消失、钮消失；回列表重进 → 回到 10 条 + 折叠句 + 钮 |
| PM-20 | 重进后（F-PM12 看板）·窄窗折行 | `NarrowWindowForBoard()`：按逻辑宽 1100 / 1000 / 900 / 800 逐档把窗口收窄（同一个 `SetWindowPos`），每档等 1.2 秒，量 `ModulesBoard` 矩形，停在使看板宽 < 720 逻辑像素的第一档（到 800 仍 ≥ 720 记 `[FAIL]` 并说明）；此时三列 Left 相等（±1）、Top 递增（上下排）、次序仍进行中 → 未开始 → 已完成。随后 `TallWindowForPM()` 恢复并等 1.2 秒：三列 Left 递增、Top 相等（恢复三列） |
| PM-21 | INDEX 改为空（`modules: []`）；回列表再进 | `ModulesTitle` 在；`ModulesStateText` = `Modules.Empty`；`ModulesGrid` / `ModulesList` / `ModulesBoard` / `ModulesSummary` / `ModulesShowAllBtn` 不在树上；切换条三钮仍在、`ItemStatus` 仍是 board 那枚 on |
| PM-22 | INDEX 改为无法解析；回列表再进 | `ModulesStateText` = `Modules.Unreadable`(Pipeline.BadYaml)；同页 `PipelineNoIndexText` 以 `Pipeline.BadYaml` 结尾 |
| PM-23 | INDEX 改为无索引；回列表再进 | `ModulesStateText` = `Modules.Unreadable`(Pipeline.NoIndex) |
| PM-24 | 先回列表（卡片是引擎可用时拉的，**不点刷新**）；做引擎不可用四步（复制 engine-root → PUT 指过去 → 删副本 → 再 PUT 一次，`Program.cs:3089-3100` 的做法）；直接点 `smoke-pm` 卡片进详情；验完 `PUT {engineRoot: null}` 恢复（`:3121`），`PUT doc` 把 INDEX 还原为 F-PM6，回列表再进 | 回读 `settings.ok` = false、`/api/overview` 503；进详情后是**页级失败态**：`DetailStateText` = `PageList.EngineDown`、`DetailStateSubText` = 直接请求 `/api/overview` 得到的服务端短句（N-3 的做法，`:3102`、`:3112`）；`ModulesSection` 不在树上（分区拿不到总览行）；`DetailBackLink` 仍在。恢复并重进后：回到 board 形态、有内容（6 条，进行中 3 / 未开始 1 / 已完成 2） |
| PM-25 | PM-24 末尾那页（F-PM6、看板、有内容）；再做一次四步；在详情页内触发一次总览重拉——用备注保存：`ClickId("DetailNoteBtn")` → `SetText("DetailNoteBox", …)` → `ClickId("DetailNoteSaveBtn")`（备注只写注册表、不碰引擎，`server.js:281-302`；保存成功后 `RequestRefresh(Overview)`，`ProjectDetailPage.xaml.cs:379-392`）；读到页面消息条变成引擎不可用那句（`MsgAfter`，`Program.cs:1969`）；最后 `PUT {engineRoot: null}` 复原并回读 `/pipeline` | 看板三列仍在且条目数不变（内容不动）；页面消息条文字 = `PageList.EngineDown`（页级口径：总览重拉失败时页面自己报、不下发 `SetRow`，`ProjectDetailPage.xaml.cs:303-310`）——**不是** `Modules.LoadFailed`；复原后回读 `/pipeline` = 200 |
| PM-26 | `PUT doc` 把 INDEX 换成 F-PM12；切 en（P6-B 的手法：设置页 `SettingsLangEnBtn`）；回列表再进（形态仍是 board，折叠成 10 条）；board 验完依次点 `ModulesViewListBtn`、`ModulesViewCardsBtn` 各验一遍；最后按 P6-D 回切 zh → auto | 逐字 = en 串表（`En(...)`）**与 en 段标题**（D-PM-4 的修法生效后才成立）：`ModulesTitle` / `ModulesSummary` / 三枚状态词 / 切换条三钮 / `ModulesShowAllBtn` / 列头、空列句与折叠句（board——F-PM12 折叠着，已完成列出的是 `Modules.ColFolded`(2)）；行可读名与行头明细（list）；卡可读名与进度条可读名（cards）；设置页三张选项卡的名字与 `PageSettings.ModuleLayoutHint`。纯文案元素无 CJK / 全角标点（对 `ModulesTitle`、`ModulesSummary`、`ModulesViewSwitch` 子树、`ModulesShowAllBtn`、三列的 `…Title` / `…Count` / `…Empty` / `…Folded`、`ModulesStateText` 跑一遍 `LeakWhy`，0 命中）；泄漏扫描并入 P6-B11 的口径（数据容器已在豁免表里） |
| PM-27 | 可选·加载态：桩代理拖住 `/pipeline` 的响应（≥ 2 秒），进详情 | `ModulesState` 在树上、`ModulesStateText` = `Common.Loading`；三种形态容器与 `ModulesSummary` 不在；切换条在。放行后变成有内容。不做桩就把这一行记「不覆盖」（`NotCovered`，`:1432`） |
| PM-28 | 可选·老服务端：桩代理（转发到真实服务并删掉 `modules`、`moduleSummary` 两个字段）顶在壳端口上启动壳；进详情 | `ModulesSection` 整个不在树上；`PipelineBar` 照常（流水线五点在）。不做就记不覆盖，由代码走查代替 |
| PM-29 | 可选·切换失败：桩代理把 `PUT /api/settings` 回 500；在详情页点一枚非当前形态的切换钮 | 页面消息条（`MsgAfter`）= `Modules.LayoutSaveFailed`(桩给的短句)；形态不变（三种容器里仍是原来那个在）、三钮 `ItemStatus` 不变；回读 `settings.moduleLayout` 不变。不做就记不覆盖，由代码走查代替 |

- **夹具与写盘纪律**：全部落在隔离 HOME 与 `--tmp` 目录；PM-10 的 doctor、PM-12 / PM-16 的设置写入、PM-25 的备注保存都会写历史 / 注册表 / 设置，都在隔离目录内。段尾不需要复原形态（隔离目录随冒烟丢弃）。
- **不覆盖项（如实登记，归真机清单）**：① 悬停提示（tooltip 不经 UIA 暴露，README `:208-209`）；② 分区级出错态 `ModulesState` 的 Failed 形态与「重取失败由分区发 `Modules.LoadFailed`」——真实服务上没有确定构造（§1.2），按代码走查覆盖；③ 「切换失败有提示」在没做桩时（PM-29）同上；④ 明暗两套主题下的观感（芯片、四种格、虚线、看板列的次级底）；⑤ 读屏（讲述人）读卡 / 行 / 条目与 Tab 序（含 `ItemStatus` 的播报）；⑥ 窗口极窄（看板宽 < 300）下的表现与清单表在窄窗下的截断；⑦ WinUI 侧「切换形态不重取」——驱动看不到壳到服务的请求，按代码走查覆盖（Vue 走查有计数断言 WV-30 / WV-35）；⑧ 主题 / 语言两组既有选项卡的选中态（它们没有 `ItemStatus`，本轮不动它们）。

**反向验证**（埋坏 → 必须恰好红在目标行，`engine/gui-winui/README.md:198`；Vue 走查脚本同样做一遍，目标行见右列）

| # | 埋坏 | 目标行（WinUI） | 目标行（Vue 走查） | 目标行（后端） |
|---|------|----------------|-------------------|-----------------|
| RV-1 | 排序改回 INDEX 声明次序 | PM-04、PM-08、PM-13、PM-17 | WV-03、WV-10、WV-27、WV-31 | V1 |
| RV-2 | 模块规则改成「任一段完成即已完成」 | PM-04 | WV-03、WV-04 | V1、V8 |
| RV-3 | n/a 当 pending 计入 | PM-04、PM-05、PM-07 | WV-04、WV-05 | V3、V8 |
| RV-4 | 未声明 key 当 pending | PM-04、PM-05、PM-07 | WV-04、WV-05 | V2、V8 |
| RV-5 | 删掉「读不到」分支（都显示空态文案） | PM-22、PM-23 | WV-17、WV-18 | V7 |
| RV-6 | `SetRow` 不再重取（去掉随总览刷新） | PM-10 | WV-13 | — |
| RV-7 | 折叠阈值改成 11 | PM-08、PM-15、PM-19 | WV-10、WV-34 | — |
| RV-8 | 「展开全部」点了不生效，或重进不回折叠 | PM-09、PM-15、PM-19 | WV-11、WV-12、WV-34 | — |
| RV-9 | en 一键回旧值（如 `Modules.Title` 的 en 写成中文） | PM-26 | WV-22 | — |
| RV-10 | 老服务端改成显示失败态 | PM-28（做了桩才有） | WV-20 | — |
| RV-11 | `MinItemWidth` / `minmax()` 下限改成 200 | PM-06 | WV-08 | — |
| RV-12 | WinUI 换成 `UniformGridLayout`（末行不靠左）；Vue 换成 `auto-fit` | PM-06、PM-08 | WV-02、WV-08 | — |
| RV-13 | 进度条 / 小点行的可达名称去掉（或改成只有段完成数） | PM-05、PM-17 | WV-06、WV-31 | — |
| RV-14 | 零计入模块改成不列入清单与汇总 | PM-07 | WV-21 | V5、V10 |
| RV-15 | 登记行改成 `InAnchorNav: true` | PM-03（胶囊变 5 枚） | —（Vue 侧不适用，只验 WinUI） | — |
| RV-16 | 已有内容时重取失败改成整区替换为失败态 | —（WinUI 不可达） | WV-14 | — |
| RV-17 | `normStatus` 的 fail 分支改掉 | — | — | V4、V8 |
| RV-18 | 缺省改成 `list`（`readSettings` 的归一回退与 `MODULE_LAYOUTS` 的缺省） | PM-01、PM-02、PM-11 | WV-00、WV-01、WV-25 | V12 |
| RV-19 | 服务端不校验（非法值也 200 落库） | — | —（客户端不会发非法值） | V14 |
| RV-20 | `writeSettings` 改成整份覆盖（丢掉没提交的键） | — | — | V16 |
| RV-21 | 标题行切换只改本地、不落库 | PM-16（回读那一条红） | WV-30（回读那一条红） | — |
| RV-22 | 设置页不订阅壳事件（选中态不跟标题行） | PM-16（回到设置页那一条红） | WV-30 | — |
| RV-23 | 分区不订阅壳事件（已打开的详情页不换形态） | PM-16（形态容器那一条红） | WV-30 | — |
| RV-24 | 切换失败不提示，或失败也换形态 | PM-29（做了桩才有） | WV-36 | — |
| RV-25 | 清单表的互斥去掉（同时可开多行） | PM-14 | WV-28 | — |
| RV-26 | 看板列序改成 进行中 / 已完成 / 未开始 | PM-17 | WV-31 | — |
| RV-27 | 空列隐藏（不保留） | PM-18、PM-19 | WV-32、WV-34 | — |
| RV-28 | 窄窗不折行 | PM-20 | WV-33 | — |
| RV-29 | W-1 回退（`t()` 挪回模块加载期） | PM-26 | WV-22 | V9b、V11 |
| RV-30 | 看板列头只数可见条目 | PM-19 | WV-34 | — |
| RV-31 | 首次取数不进加载态（Vue 把加载分支去掉——`data` 没到就出空文案；WinUI `LoadAsync` 里不调 `State.Load()`） | PM-27（做了桩代理才有这一行；不做桩时 WinUI 侧不覆盖） | WV-15 | — |
| RV-32 | 首次失败不进出错态（首次失败时显示成空态文案） | —（WinUI 分区级出错态在真实服务上没有确定构造，按代码走查，见不覆盖项②） | WV-19、WV-37 | — |
| RV-33 | 说明句的条件写回「可见条目数为 0 就出空列句」（折叠截空的列又出空列句） | PM-17、PM-19 | WV-34 | — |
| RV-34 | 折叠句的条件放宽成「可见条目数 < 真实个数」（没被折叠的列也出），或 N 不取该状态的真实个数（与列头计数对不上） | PM-17、PM-19 | WV-34 | — |
| RV-35 | 真实个数为 0 的列出了折叠句，或空列句不出 | PM-18 | WV-32 | — |
| RV-36 | 形态切换或点「展开全部」把展开着的行合上（`_openIndex` / `openKey` 被清） | PM-15、PM-16 | WV-34、WV-35 | — |
| RV-37 | 页面取到设置时不合流形态（去掉 `NoteSettings` 里那一句 / 设置页 `load()` 里那一行） | PM-16 | WV-30 | — |
| RV-38 | 切换钮压淡化的选择器退回不带类型名的 `.mod-switch-btn` | —（WinUI 不适用，只验 Vue） | WV-01 | — |
| RV-39 | 选中态样式改从应用级取（`Application.Current.Resources["ModuleViewOnStyle"]`） | PM-02——构造里抛异常时分区整段被跳过、`ModulesSection` 不在树上；如果只是得到 null，选中钮退回默认样式，冒烟断言不了 Style，这一种靠代码走查兜 | —（Vue 不适用，只验 WinUI） | — |

- **全量回归**：新增分区把下方所有分区整体推低，页面变长——既有断言里依赖页面高度的行（J-7 历史尾部滚动 `Program.cs:2306`、S26 类屏外矩形）可能受牵连，所以 `smoke-ui.ps1` 必须**整包**重跑，不能只跑 `--pmonly`；基线 = 237 ok / 0 FAIL（`README.md:133`），预计 237 + 26 = 263（PM-01…PM-26；PM-27…PM-29 不覆盖时不计）。

### D-PM-11 风险、边界与不做的事

**风险**

| # | 风险 | 处置 |
|---|------|------|
| R1 | 新分区把领域视图、操作、激活、历史、文档整体推低，页面变长 | 折叠封顶（三种形态都封顶：进度卡片 ≈ 3–4 排、清单表 10 行、看板以最高一列为准）；全量冒烟整包重跑 |
| R2 | 版本错配。**新壳连老 `server.js`**（壳会复用端口上已有的服务，`engine/gui-winui/Infrastructure/ServerHost.cs:43-50`）：pipeline 响应少两个字段 → 分区收起（D-PM-5）；老服务的 `PUT /api/settings` 不认 `moduleLayout`，提交后 `patch` 为空 → 400（`engine/gui/server.js:401-403`），设置页点选会得到「切换失败」提示而不是静默不动，`GET /api/settings` 没有这个键 → 回缺省（D-PM-8 §8.5）。**老壳连新服务**无害：多字段、多键都被忽略 | 接受。分区收起时标题行的切换条也不存在，用户只在设置页看得到三选一 |
| R3 | `vite build` 重写 `www-dist`，用户的 47730 实例刷新即换新界面（每次请求都重新读盘，`server.js:37`、`:55`） | 主会话已确认当前没在运行；第二段构建前再确认一次 |
| R4 | 窗口极窄：进度卡片的网格横向溢出（`minmax(280px, 1fr)` 的下限；`AdaptiveGridLayout` 至少 1 列）；清单表的名称列省略；看板折成一列后列宽 = 容器宽 | 接受：主窗口常规宽度下不出现；不为此加横向滚动 |
| R5 | 模块重名 | Vue：卡 / 行 / 条目的 `:key` 用 `index`（INDEX 声明序号，不取名称），清单表展开态 `openKey` 记的也是这个序号。WinUI：投影的 `Index` 是可见行号（§8.1 的统一定义），每行各有一个，重名不冲突。名称只用于显示 |
| R6 | `domain` 是自由文本（C-10 只是 WARN 级校验） | 原样显示、单行省略，不校验不映射 |
| R7 | 门禁 fail 在现有归一里落 pending，模块会显示「未开始」 | 沿用现有口径（用户两次确认，§3 Q3），不在本轮偷改 |
| R8 | WinUI「老服务端收起」分支黑盒覆盖成本高 | PM-28 可选；不做就如实登记不覆盖 |
| R9 | 分区级出错态与「重取失败由分区发 `LoadFailed`」在真实服务上没有确定构造 | Vue 走查用响应改写覆盖（WV-14、WV-19、WV-37）；WinUI 按代码走查，如实登记不覆盖 |
| R10 | 悬停提示在 WinUI 冒烟里断言不了（`engine/gui-winui/README.md:208-209`） | 归真机清单 |
| R11 | 新主题画刷键运行期才解析（`engine/gui-winui/README.md:155`） | 定稿已扫 PRI 与上游源；第二段编译后在明暗两套下真机看一眼 |
| R12 | 模块很多（几十个）时点开「展开全部」后全部实体化 | 进度卡片的网格是 `AdaptiveGridLayout`——**非虚拟化布局**（`Views/AdaptiveGridLayout.cs:12`，`MeasureOverride` 遍历全部子项 `:42-51`），本来就全部实体化；每张卡十来个轻量元素，几十张可接受。清单表与看板的条目是 `StackLayout`，按视口实体化（`engine/gui-winui/README.md:207-208`），不受影响 |
| R13 | WinUI 用 `ItemStatus` 报选中态，**没有在真机验证过**（附加属性与 FlaUI 读法都在包元数据 / XML 文档里查到，见 D-PM-8 §8.6） | 第二段冒烟第一步先跑 PM-02 的三枚读数；读不到就换 `ToggleButton` 走 UIA Toggle 模式（退路，D-PM-8 §8.6 写明代价） |
| R14 | 清单表的行用系统 `Expander`，`ItemsRepeater` 回收容器时可能带着上一条数据的展开态 | `IsExpanded="{x:Bind IsOpen}"` 受控；`Collapsed` 事件把分区的 `_openIndex` 置回 -1（投影每次 `ApplyLayout` 都新建，没有 VM 可回写——Gate 1 第二轮 I2-4；D-PM-8 §8.3）；`Tag="{x:Bind Index}"` 排在 `IsExpanded` 之前，容器回收复用时若同步触发 `Collapsed`，处理器读到的也是新一条的行号（这一点没有在真机验证，挪一行无害）；PM-14 / PM-15 / PM-16 断言 |
| R15 | en 泄漏扫描把模块名 / 域 / 阶段名这些用户数据当泄漏 | 豁免表加 5 个数据容器 Id，纯文案元素不豁免（D-PM-10） |
| R16 | 形态是全局一份：网页端与 WinUI 壳共用同一个服务与同一份 `settings.json`，两边同时改时后写的赢；没有推送，另一边要等重进 / 重启才跟上 | 接受。单机单用户的常见用法下不会撞上 |
| R17 | 看板折叠时列头计数与可见条目数不一致（如「未开始 (7)」列里只有 3 条可见——因为总条数超过 10）；更极端的是整列被截空（F-PM12 折叠后的已完成列：列头 (2)、可见 0 条） | 有意为之：计数数的是全量（D-PM-6），「展开全部（共 12 个）」的钮就在下方。整列被截空的列写「还有 N 个已折叠」（N = 真实个数，与列头是同一个数），不写空列句（D-PM-6 第 3 条，Gate 1 第二轮 W2-3 用户定案）；反向验证 RV-30 守计数、RV-33 / RV-34 守说明句的正反面 |
| R18 | 两处写法没有在真机验证过（Gate 1 第二轮 I2-7 / I2-8，检查员只读、不构建）：① 不计入格的虚线写在 XAML 样式里（`<Setter Property="StrokeDashArray" Value="2,2" />`），仓内先例都在代码侧赋 `new DoubleCollection`；② 宽态下看板三块都在第 0 行、第 1、2 行是空的，空行是否仍然吃 `RowSpacing`（12）没验证 | 退路写进规格（§8.0 骨架注释、§8.4 第 3 步）：① 构建不过就改在代码里赋 `Rectangle.StrokeDashArray`（投影加 `Dash` 字段，绑定 `StrokeDashArray="{x:Bind Cells[i].Dash}"`）；② `ApplyBoardLayout()` 里同时设 `Board.RowSpacing = wide ? 0 : 12`（普通属性，不是改集合）。由实施者构建时验证，结果写进实施记录 |

**不做的事**

- 项目列表卡不动：`/api/overview` 不加字段，`ListView.vue` 与 `ProjectListPage` 不动。
- 现有五段聚合逻辑不动：`normStatus` / `aggregateStageKeys` / `aggregateGate` 函数体不改，`parsePipeline` 既有四字段的取值不变（zh 下标题也不变），`pipeline.test.js` 与 `improvements.test.js` 的既有断言不改。唯一动到既有取值的地方是 `STAGE_MAP` 三处 `title: t(…)` 的**求值位置**（W-1 修法 a，D-PM-4）：en 界面下阶段标题从中文变成英文，属于修复登记在册的缺口。
- `PipelineBar.vue` 与 `PipelineBarSection` 不动，包括它们的两个既有缺口（加载中 / 失败显示成无索引行 V-3；操作后不重拉，`engine/design/engine-gui-refresh/00-decisions.md:52` D-R4 登记的遗留）。W-1 修完后流水线条在 en 下的阶段名会跟着变成英文，那是服务端修复的结果，客户端一行不改。
- 不新增端点、不改 INDEX schema。
- 不动 `engine/cli`：所以 cli 字典里不加 `moduleLayout` 的 400 短句（两句写在 `engine/gui/server.js` 本地，D-PM-13），也不改 `srv.settings.someKeyRequired` 那句（它列的键名不含 `moduleLayout`，只在空提交时出现，V17 只断言状态码）。
- 设置项不做：按项目记忆、服务端推送变更、切换动画、每形态单独的折叠阈值。
- 看板列不做「部分折叠」的提示：一列里既有可见条目、又有被折叠的条目时不出任何说明句（列头计数已经是全量，「展开全部」的钮就在下方）；只有整列被截空才写「还有 N 个已折叠」（D-PM-6 第 3 条）。
- 设置页的主题 / 语言两组既有选项卡不动：不补 `ItemStatus`、不改结构（本轮只给新增的三选一做选中态的外露）。
- 不做：模块级「下一步命令 / 复制」、筛选 / 搜索 / 拖拽排序、模块详情页 / 卡片展开、分区内滚动条、模块名跳转、门禁「未通过」专门显示、页头锚点导航项、看板列的排序或折叠、清单表的多行同时展开、点列头改排序。

## 3. 待定事项与用户决定

第一段列的八个待定项与门控策略，用户已全部定案（2026-12-19）；第二段入口又定了范围与设置项的五件事，并定了 Gate 1 首轮 W-1 的修法；v1.5 按 Gate 1 第二轮的三条 WARN 补了三条决定（Q13–Q15）：

| # | 问题 | 默认 / 备选 | 用户决定 |
|---|------|-------------|---------|
| Q1 | 排序规则 | 状态优先（进行中 → 未开始 → 已完成），同状态内保持声明次序；备选 INDEX 声明次序（稳定、便于和文件对照，但待办模块会沉底） | **状态优先**：进行中 → 未开始 → 已完成，同状态内保持 INDEX 声明次序；**三种形态同一条规则**（第二段再次确认） |
| Q2 | 一个计入段都没有的模块（例如只声明了 `validation`） | 显示为「未开始」，不出「x/y 段完成」，计入汇总的未开始数；备选 (a) 不列入清单与汇总；(b) 增加第四态「不计入」 | **按默认**：列为「未开始」（第二段再次确认） |
| Q3 | 门禁 fail 的显示 | 沿用现有归一 = 未开始；备选增加第四态「未通过」——要改 `normStatus`，等于改项目级流水线条的口径 | **按默认**：沿用现有口径算「未开始」（第二段再次确认） |
| Q4 | 是否进锚点导航 | 不进（首屏顶部，无需跳转；WinUI 进导航要改两处胶囊期望清单，Vue mini-nav 不换行）；备选进：Vue mini-nav 加一项 + WinUI 新增一枚胶囊键入表、`ExpectedPills` 与 `Program.cs:8667` 各加一枚 | **按默认**：不进（第二段再次确认） |
| Q5 | `domain` 是否显示 | 显示为名称后的灰字（有才显示）；备选不显示 | **按默认**：名称后显示域灰字，没有域就不出这一行（第二段再次确认） |
| Q6 | 新串表前缀 | 新前缀 `Modules.`，`KEY_PREFIX` 正则加一词（`check-res-keys.mjs:305`）；备选挂在既有 `Pipeline.` 前缀下 | **按默认**：独立的 `Modules.` 前缀（第二段再次确认） |
| Q7 | 折叠阈值 | 超过 10 个折叠为前 10 个 + 展开全部；备选不折叠 | **按默认**：超过 10 个折叠、可展开全部（第二段再次确认） |
| Q8 | 候选形态 | A 清单表 / B 进度卡片 / C 状态看板（D-PM-9） | 第一段：**选 B 进度卡片**（v1.3 据此定稿）。第二段入口：**改为三种都做**，由设置项让用户选择 |
| — | 门控策略 | — | **Gate 判 WARN 也暂停等用户确认；FAIL 同样暂停** |
| Q9 | 缺省形态 | — | **B 进度卡片** |
| Q10 | 设置入口 | (a) 只在设置页；(b) 只在分区标题行；(c) 两处都有 | **两处**：设置页一组三选一（与主题、语言并列）+ 功能模块区标题行的切换（点了立即生效、与设置页同步） |
| Q11 | 作用范围 | 按项目记忆 / 全局 | **全局** |
| Q12 | Gate 1 首轮 W-1：阶段标题在英文界面下恒为中文 | (a) 批准 `engine/design/engine-gui-winui-native/15-design-p6.md:825` 的既有修法；(b) 不修，断言不断言标题语言 | **选修法 a**（一并修） |
| Q13 | Gate 1 第二轮 W2-3：看板折叠把某一列整列截空时，列头是真实计数、下面写什么 | (a) 照出空列句（v1.4 的写法——「已完成 (2)」下面写「还没有已完成的模块」，两句话打脸）；(b) 留空不写；(c) 另写一句折叠说明（要加 1 个文案键） | **(c)，用户定的口径**：空列句只在「该状态真实个数为 0」时显示；被折叠截成 0 条可见的列写「还有 N 个已折叠」，N = 该状态的真实个数，与列头计数对得上（D-PM-6 第 3 条） |
| Q14 | Gate 1 第二轮 W2-1：Vue 切换条压掉安静钮淡化的选择器 | (a) `button.mod-switch-btn { opacity: 1 }`；(b) `.mod-switch .mod-switch-btn { opacity: 1 }`（检查员实测两种的计算值都是 1，报告 §4 W2-1；本版只复跑了 (a)，见文首「本版实跑」） | **(a)**：只多一个类型名，不依赖外层容器的类 |
| Q15 | Gate 1 第二轮 W2-2：WinUI 选中态样式 `ModuleViewOnStyle` 放哪里、从哪里取 | (a) 只把它挪到 `App.xaml`，其余留在分区；(b) 全部留在分区自己的资源里，代码按页内资源取（`FileViewPane` 的先例） | **(b)**：模块区的样式都在分区自己的页内资源里，`App.xaml` 只加那一对芯片样式 |

没有遗留的待定项。定稿过程中新做的几个小决定（都写进了对应章节，用户如不同意可在此表之后再议）：

- 形态的取值 `cards` / `list` / `board`、键名 `moduleLayout`（D-PM-12）。
- 保存次序是「先落库后生效」：与设置页的主题 / 语言两组一致，失败时界面不动、给一句提示（D-PM-12）；顶栏主题钮那组是先改后存，本轮不照它。
- 非法值的 400 短句写在 `engine/gui/server.js` 本地、中英各一句（cli 字典不可动，D-PM-13）。
- 看板的窄窗阈值：Vue 按视口宽的媒体查询折成一列——`@media (max-width: 720px)`，量的是视口宽、不是容器宽（内容区还要减掉页边距与卡片内距）；WinUI 看板自身宽 < 720 逻辑像素折行。两边的取值相同，但量的不是同一个东西（D-PM-7 §7.3、D-PM-8 §8.4；Gate 1 第二轮 I2-12 把这句改准）。
- 清单表同一时刻只开一行：Vue 用 `openKey` 受控，WinUI 用 `IsOpen`（D-PM-7 §7.2、D-PM-8 §8.3）。
- 看板列头计数数的是全量，不是可见条目；列里没有可见条目时写一句说明——真实个数为 0 写空列句，被折叠截空写「还有 N 个已折叠」（D-PM-6、文案表；Q13）。
- 形态切换与点「展开全部」都不重取数据、都不动展开着的行；只有数据重取成功后展开的行才合上，「展开全部」的保持照旧（D-PM-5、D-PM-6）。
- WinUI 选中态经 `ItemStatus` 外露（`on` / `off`），Vue 用 `aria-pressed`（D-PM-7 §7.0、D-PM-8 §8.5）。
- 文案键 `stageNotCounted`；WinUI 未开始格的描边画刷取 `ControlStrongStrokeColorDefaultBrush`；空 / 读不到态沿分区惯例居中（v1.3 的三个小决定，保留）。
- v1.5 按 Gate 1 第二轮修订时新做的三个小决定：
  - 折叠句是新键 `gui.modules.colFolded`（WinUI `Modules.ColFolded`）：zh「还有 {n1} 个已折叠」、en「{n1} more folded」。它与空列句各用各的元素（Vue `.mod-col-empty` / `.mod-col-folded`，WinUI `ModulesCol…Empty` / `ModulesCol…Folded`），不走「同一个元素换文字」——走查与冒烟才能分别抓到两种句子（D-PM-7 §7.5、D-PM-8 §8.6）。
  - I2-9 的英文取「No modules waiting to start」（检查员给的方向是「No unstarted modules」之类；这一句没有双重否定，也不撞术语锁定）。
  - WinUI 的 `ApplyModuleLayoutLocal` 在值没变时不发事件——`NoteSettings` 现在每次取设置都会走它，值没变就不该让分区重排（D-PM-8 §8.5）。

**Gate 1 首轮发现的落实表**（报告 [01-gate1-report.md](01-gate1-report.md) §4；每条在本版都有落点）

| 编号 | 发现 | 本版怎么处理 | 落点 |
|------|------|-------------|------|
| W-1 | 段标题在服务端恒为中文，设计的 en 断言不成立 | 用户选修法 a：`engine/gui/lib/pipeline.js` 三处阶段标题的 `t()` 挪到 `parsePipeline` 生成行处；接口契约写明 `stages[].title` 的语言行为；验证加一条 en 下的断言；登记这改变了流水线条 en 下的阶段名 | D-PM-4（语言行为表 + 修法）、§4、D-PM-11；V9b、V11；WV-22、PM-26；RV-29 |
| W-2 | WinUI 冒烟的几何断言依赖窗口高度；「不虚拟化」的理由写反了 | 冒烟段首先定窗口尺寸；读矩形前先滚入视口；理由改成「`AdaptiveGridLayout` 是非虚拟化布局」 | D-PM-10「段首的窗口与读数约定」、PM-06 / 08 / 17 / 20；D-PM-8 §8.9；D-PM-11 R12 |
| W-3 | 芯片 `ContentControl` 没写 `IsTabStop="False"` | 两处芯片宿主（进度卡片的卡、清单表的行头；看板条目里没有芯片）都写上 | D-PM-8 §8.0 骨架、§8.2 |
| W-4 | WinUI 冒烟没有加载态的正向断言，也没列进不覆盖项 | 加一条可选行（做了桩代理就断言）；不做就如实记不覆盖 | D-PM-10 PM-27、不覆盖项 |
| W-5 | 文末自查表的编号语义与编号源不符 | 换成报告 §2 的语义重填 | 文末「Gate 1 自查对照」 |
| I-1 | 三处引用行号 / 版本号的小偏差 | `ServerHost.cs:43-50`；PRI 来自 `microsoft.windowsappsdk.winui/1.8.260803003`（`packages.lock.json:31`）；坏索引夹具的出处说明写准 | D-PM-11 R2、D-PM-8 §8.7、D-PM-10 头部与夹具 |
| I-2 | V7 建议补降级分支的 `moduleSummary` 断言 | V7 加粗一条 | D-PM-10 V7 |

**Gate 1 第二轮发现的落实表**（报告 [01-gate1-report-v2.md](01-gate1-report-v2.md) §4，判定 WARN；15 条逐条修订，没有不同意的条目。两条「未实测」的 I2-7 / I2-8 本版只把退路写进规格，真机构建留给实施者）

| 编号 | 发现 | 本版怎么处理 | 落点 |
|------|------|-------------|------|
| W2-1 | Vue 切换条的 `opacity: 1` 压不掉安静钮的淡化（`button.ghost` 带类型名，优先级更高） | 选择器改成 `button.mod-switch-btn { opacity: 1 }`（同优先级、后出现的胜）。本版用无头 Edge 复跑：只写 v1.4 那条规则时，带 `ghost mod-switch-btn` 两个类的按钮计算值是 0.6；加上带类型名的那条后是 1 | D-PM-7 §7.6；WV-01（加「三枚钮 `opacity` 计算值 = 1」）；RV-38 |
| W2-2 | `ModuleViewOnStyle` 写在分区资源里，代码却从应用级取，照字面实现取不到 | 留在分区自己的资源里（选项 b，Q15）；取法改成 `(Style)Resources["ModuleViewOnStyle"]`（`FileViewPane.xaml.cs:98`、`:276` 的先例）；§0 / §4 里「放 `App.xaml`」的说法改掉 | D-PM-8 §8.0 骨架注释、§8.5、§8.7；§0；§4；RV-39 |
| W2-3 | 看板折叠把某一列截空时，列头是真实计数、下面却写「还没有…的模块」 | 用户定口径（Q13）：空列句只在真实个数为 0 时显示；被折叠截空的列写「还有 N 个已折叠」（新键 `colFolded`，N = 真实个数）；有可见条目的列不出说明句 | D-PM-6 第 3 条；D-PM-7 §7.0 / §7.3 / §7.5 / §7.6 / §7.7；D-PM-8 §8.0 / §8.4 / §8.6 / §8.10；WV-32、WV-34、WV-38；PM-17 / PM-18 / PM-19 / PM-26；RV-33 / RV-34 / RV-35；D-PM-11 R17 |
| I2-1 | F-PM8 的看板三列期望写成 3 / 5 / 2 | 改成 3 / 3 / 2（本版用真实 `pipeline.js` 的内部函数复跑六份夹具核对） | D-PM-10 F-PM8、F-PM1；文首「本版实跑」 |
| I2-2 | 反向验证没覆盖加载态、出错态的进入条件 | 补 RV-31（首次取数不进加载态）、RV-32（首次失败不进出错态）；另按本版新增的行为补 RV-33…RV-39 | D-PM-10 反向验证表 |
| I2-3 | D-PM-12 说「页面取到设置时也合流」，WinUI 规格实际只在启动时合流 | 两端行为对齐成「页面取到设置时也合流」：WinUI 在 `NoteSettings` 的 `CurrentSettings = updated;` 之后加一句 `ApplyModuleLayoutLocal(updated.ModuleLayoutOrCards)`，`SetModuleLayoutAsync` 只剩落库 + `NoteSettings(r)`；Vue 设置页 `load()` 里加一行 `applyModuleLayout(s.moduleLayout)` | D-PM-12；D-PM-7 §7.0「设置页」；D-PM-8 §8.5；§4；WV-30；PM-16；RV-37 |
| I2-4 | WinUI 行的 `Index` 有两种定义；R14 写「回写 VM」；`Tag` 应排在 `IsExpanded` 前；「展开着的行仍展开」没有冒烟行守 | `Index` 统一成「可见行号」；R14 改成「把 `_openIndex` 置回 -1」；骨架里 `Tag` 挪到 `IsExpanded` 之前；PM-15 / PM-16 与 WV-34 / WV-35 补「形态来回切、点展开全部之后展开着的行仍展开」 | D-PM-8 §8.1 / §8.3、§8.0 骨架；D-PM-7 §7.0 / §7.2；D-PM-5 第 2 条；D-PM-11 R5 / R14；WV-34、WV-35；PM-15、PM-16；RV-36 |
| I2-5 | 两处引用行号有偏差 | `server.js:55` 改成流水线路由的 `readFirst`（`server.js:560-565`）；`DomainsSection.vue:342` 改成 `:343`（两处） | D-PM-10 硬性要求 3；D-PM-7 §7.0 切换条容器行、§7.6 |
| I2-6 | V9b「降级输入在 en 下 `stages` 仍是 `[]`」只对前两种降级成立 | 改准：只有 `no-index` / `bad-yaml`（`pipeline.js:90` / `:93`）如此；`no-modules` 照常出 5 行、标题跟语言走 | D-PM-10 V9b |
| I2-7 | 虚线写在 XAML 样式里（`StrokeDashArray`）没有仓内先例，未实测 | 规格保留这个写法，退路写进骨架注释：构建不过就在代码里赋 `Rectangle.StrokeDashArray`（投影加 `Dash` 字段）；实施者构建时验证 | D-PM-8 §8.0 骨架、§8.7；D-PM-11 R18 |
| I2-8 | 宽态下看板第 1、2 行是空的，可能多留一条空隙，未实测 | `ApplyBoardLayout()` 里同时设 `Board.RowSpacing = wide ? 0 : 12`；实施者构建时验证 | D-PM-8 §8.4 第 3 步；D-PM-11 R18 |
| I2-9 | en「No modules not started yet」双重否定 | 改成「No modules waiting to start」 | D-PM-7 §7.5 |
| I2-10 | WinUI 设置页三张新选项卡的文字只在取设置成功后才赋，失败时是空壳 | 三句 `Content` 挪到 `ApplyStrings()` 里先赋（与主题两钮同款）；`UpdateModuleLayoutButtons()` 只管选中态 | D-PM-8 §8.5 |
| I2-11 | W-1 修掉以后，登记这个缺口的追平表与 R-8 没进文档同步清单 | §4 文档同步清单补一行：`15-design-p6.md` 的 §5.3 第 6 点、R-8、表 ④ 与追平判定表的登记行改成「已修」 | §4「文档同步」 |
| I2-12 | §3 写「Vue 容器宽 ≤ 720px」，规格是按视口宽的媒体查询 | 改成「视口宽 ≤ 720px（`@media (max-width: 720px)`）」，注明与 WinUI 量的不是同一个东西 | §3 小决定 |

## 4. 影响面与分账（第二段要动的文件）

**后端**（一份改动，两个客户端共用）

| 文件 | 改动 |
|------|------|
| `engine/gui/lib/pipeline.js` | 新增模块级纯函数；`parsePipeline` 返回值追加 `modules` / `moduleSummary`（正常路径与 `pipeline.js:90` / `:93` 两处降级的提前返回都带全）；**`STAGE_MAP` 三处 `title: t(…)` 的求值挪到 `parsePipeline` 生成行处（`:15` / `:17` / `:18`，W-1 修法 a）**；`module.exports`（`:110`）多导出一项 |
| `engine/gui/lib/engine.js` | 导出 `MODULE_LAYOUTS = ['cards', 'list', 'board']`；`readSettings()` 的两处返回补 `moduleLayout` 归一（不是三个值之一 → `cards`，`:25-38`） |
| `engine/gui/server.js` | `PUT /api/settings`（`:361-412`）加 `moduleLayout` 分支：校验 + 400 短句（中英两句是本文件的本地常量）+ 经现有 `engine.writeSettings(patch)` 落盘；`engineInfo()`（`:80-102`）回读 `moduleLayout`。pipeline 路由（`:557-578`）不动 |
| `engine/gui/test/modules.test.js` | 新增（V1–V9a、V9b、V10、V11） |
| `engine/gui/test/settings.test.js` | 新增（V12–V17） |

**Vue 客户端**

| 文件 | 改动 |
|------|------|
| `engine/gui/src/components/ModulesSection.vue` | 新增（D-PM-7 §7.0–7.3：三种形态一个组件，含标题行切换条） |
| `engine/gui/src/views/DetailView.vue` | 加一行 import、一行 `<ModulesSection :project="project" />` |
| `engine/gui/src/store.js` | 加 `moduleLayout` 状态与 `normalizeModuleLayout` / `applyModuleLayout` / `saveModuleLayout`；`refreshOverview()` 读回服务端值 |
| `engine/gui/src/views/SettingsView.vue` | 新增一组三选一（D-PM-7 §7.0「设置页」）；`load()`（`:51-61`）取到设置后加一行合流 `applyModuleLayout(s.moduleLayout)`（Gate 1 第二轮 I2-3） |
| `engine/gui/src/styles.css` | 文件末尾独立新段：`.chip.info` + 共用类 + 三种形态各自的类（D-PM-7 §7.6；切换钮的淡化用 `button.mod-switch-btn { opacity: 1 }` 压掉） |
| `engine/gui/src/lang/zh-CN.mjs`、`en.mjs` | 25 键成对（先入，WinUI 串表逐字跟进） |
| `engine/design/engine-gui-project-modules/verify-vue.mjs` | 新增（Vue 实施者编写；要求与断言清单见 D-PM-10） |
| `engine/design/engine-gui-project-modules/verify-shots/` | 新增目录（走查截图） |

**WinUI 客户端**

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Views/Sections/ModulesSection.xaml(.cs)` | 新增（D-PM-8 §8.0–8.5：三种形态一个分区、取数状态机、标题行切换条）。**模块区的样式都写在它的页内资源里**：`ModuleCardStyle`、`ModuleCell*Style` ×4、`ModuleViewOnStyle`、`ModuleColumnStyle`、`ModuleDot*Style` ×3（页内作用域，代码经本分区的 `Resources` 取——`FileViewPane` 的先例；Gate 1 第二轮 W2-2）；看板三列各带两个说明句元素（`ModulesCol…Empty` / `ModulesCol…Folded`） |
| `engine/gui-winui/Views/Sections/DetailSectionRegistry.cs` | 加一行登记（流水线条之后） |
| `engine/gui-winui/Infrastructure/EngineApi.Project.cs` | `PipelineResult`（`:45`）末尾追加两个可空参数；新增三个 record |
| `engine/gui-winui/Infrastructure/EngineApi.cs` | `SettingsInfo`（`:30`）末尾追加 `string? ModuleLayout = null` 与 `ModuleLayoutOrCards`；两处既有构造（`Views/OnboardingDialog.xaml.cs:68`、`Views/SettingsPage.xaml.cs:79`）是位置参数 + 具名参数，不受影响 |
| `engine/gui-winui/ViewModels/ShellViewModel.cs` | 加 `CurrentModuleLayout`、`ModuleLayoutChanged`、`ApplyModuleLayoutLocal`（值没变不发事件）、`SetModuleLayoutAsync`（只剩落库 + `NoteSettings(r)`）；**`NoteSettings`（`:100-104`）里加一句合流**——`CurrentSettings = updated;`（`:102`）之后 `ApplyModuleLayoutLocal(updated.ModuleLayoutOrCards)`。启动（`:75`）、首启向导（`:97`）、列表页刷新（`ProjectListViewModel.cs:263`）、详情页（`ProjectDetailPage.xaml.cs:233`）、设置页三处（`SettingsPage.xaml.cs:66` / `:138` / `:264`）取到设置都走它，一处加、处处合流（Gate 1 第二轮 I2-3）；`ApplyServerPreferencesAsync`（`:70-87`）本身不改 |
| `engine/gui-winui/Views/SettingsPage.xaml(.cs)` | 新增一节：说明 + 一排三个按钮（D-PM-8 §8.5）；三张选项卡的文字在 `ApplyStrings()` 里先赋，`UpdateModuleLayoutButtons()` 只管选中态（Gate 1 第二轮 I2-10） |
| `engine/gui-winui/App.xaml` | 只在芯片段加 `ChipAttentionBorderStyle` / `ChipAttentionStyle`（D-PM-8 §8.7）。**模块区的样式不进 `App.xaml`**，都在 `ModulesSection.xaml` 的页内资源里（Gate 1 第二轮 W2-2） |
| `engine/gui-winui/Strings/zh-CN/Resources.json`、`en-US/Resources.json` | 25 键成对（值逐字 = Vue 字典；442 → 467） |
| `engine/gui-winui/tools/check-res-keys.mjs` | `KEY_PREFIX` 加 `Modules` |
| `engine/gui-winui/tools/smoke-ui/Program.cs` | PM 段：`PMRows`、`RunPMSegments`、`--pmonly`、`TallWindowForPM` / `NarrowWindowForBoard` / `ItemStatus` / `ExpandState`、头注一段、泄漏豁免表 5 项 |
| `engine/gui-winui/README.md` | 工程结构（`:84-90`）补 `ModulesSection` 一行；冒烟说明（`:123-134`）补 PM 段 |

**文档同步**（`DR-03`：功能调整同步项目文档，`.claude/rules/engine-rules.md:66`）

| 文件 | 改动 |
|------|------|
| `engine/gui/README.md` | 详情页 / 设置页的功能说明（`:35-39`）加「功能模块区与显示形态」；接口表（`:50`）`PUT /api/settings` 的键加 `moduleLayout` |
| `engine/manual/04-workbench.md` | 项目详情一行（`:17`）加「功能模块」；设置一行（`:19`）加「功能模块显示形态」 |
| 根 `README.md` | 功能清单（`:31`）补一句功能模块列表；措辞由主会话定 |
| `engine/design/engine-gui-winui-native/15-design-p6.md` | **Gate 1 第二轮 I2-11**：登记「流水线阶段标题恒为中文」的几处改成「已修（engine-gui-project-modules，W-1 修法 a）」——§5.3 第 6 点（`:568`）、R-8（`:904`）、差异表 ④（`:54`）；`:825`「一处候选，需用户批准，未获批不做」那段补一句「已批准并修掉」。追平判定表的登记行（`26-impl-p6.md:155`）与总结里的「未获批不做」（`29-summary-p2-p6.md:462`）是历史记录，原文不改，各补一条「后续已修」的注 |

**不动**

| 文件 | 说明 |
|------|------|
| `engine/gui/src/components/PipelineBar.vue`、`engine/gui-winui/Views/Sections/PipelineBarSection.xaml(.cs)` | 客户端不动（W-1 的修复在服务端） |
| `engine/gui-winui/tools/smoke-ui.ps1`、`smoke.ps1` | 反向验证直接跑驱动带 `--pmonly`，同 P3–P6 |
| `engine/cli/**` | 不动（D-PM-11） |
| `engine/design/engine-gui-project-modules/mockups/index.html`、`01-candidates.html` | 留作决策依据；与定稿的出入登记在 D-PM-9 |
| `engine/INDEX.md` | 本轮不动，由主会话维护 |

零新依赖：Vue 侧无新 npm 包；WinUI 侧无新 NuGet 包（`packages.lock.json` 不变）；走查脚本只用 Node 内建模块与系统自带的无头 Edge。新 XAML / .cs 走 csproj 默认通配（无显式 `Page Include` / `Compile Include`），不列 csproj。

## Gate 1 自查对照（编号源 `.claude/rules/engine-rules.md` G1-01~G1-11；语义按 01-gate1-report.md §2 与 01-gate1-report-v2.md §2）

| 编号 | 本版证据 |
|------|---------|
| G1-01 架构文档是否与模块设计一致 | 本设计没有独立架构文档，架构决策自含在 D-PM-1 / D-PM-2 / D-PM-4 / D-PM-12 / D-PM-13：判定全部放服务端 `pipeline.js`，形态只是一个全局偏好、由服务端校验与保存，两端只排版不计数。与源码对得上：pipeline 路由直接 `return pipelineLib.parsePipeline(...)`（`engine/gui/server.js:577`），所以本版 `server.js` 要改的只有设置路由（`:361-412`）与 `engineInfo` 回读；`engine/gui/lib/pipeline.js:110` 现在只导出 `parsePipeline`，多导出一项是必要的。§0 概览与正文的数字一致：文案 25 键（D-PM-7 §7.5 一张表，D-PM-8 §8.8 指向它）、WV-00…WV-38、PM-01…PM-29、RV-1…RV-39、V1–V17 共 18 条。样式的归属只有一种说法：模块区的样式都在分区自己的页内资源里，`App.xaml` 只加一对芯片样式（§0、§4、§8.0、§8.5、§8.7——Gate 1 第二轮 W2-2 改掉）。§4 影响面与各决策的「影响」一致；新 XAML / .cs 走默认通配，不列 csproj |
| G1-02 PRD 是否覆盖所有业务场景和角色 | 场景：三种形态 × 有内容（三态模块、未声明段、n/a、零计入 / 未命名 / 无域）；>10 折叠与展开全部（含看板整列被折叠截空 → 折叠句，F-PM12 的已完成列）；加载 / 空 / 读不到 ×2 / 出错；老服务端；全部已完成（F-PM6D，看板两列为空）；已有内容时重取失败；引擎不可用；看板窄窗折行；形态切换（两处入口、同步、失败提示、不重取、展开着的行保持）。角色单一：引擎使用者，只读展示 + 一个全局偏好，没有权限与审批面。用户决定全部落在 §3 表 |
| G1-03 API 设计是否完整（路径 / 请求 / 响应 / 错误码） | `GET /api/projects/:id/pipeline`（`server.js:558`）只增字段，字段 / 类型 / 取值见 D-PM-4；`PUT /api/settings` 本版新增 `moduleLayout` 键——合法值三个、非法值 400 + 直白短句、落盘与回读见 D-PM-13；`GET /api/settings` 回读同值。既有错误码不变：未注册 404、引擎不可用 503（`projectAction`，`server.js:184-202`）、空提交 400（`:401-403`） |
| G1-04 交互设计是否覆盖所有页面类型 | 详情页：新分区三种形态（D-PM-7 / D-PM-8 各一套完整规格，含状态机、四态、定位符 / AutomationId、无障碍）；设置页：新增一组三选一；两处入口的同步与失败提示（D-PM-12）。两处没在真机验证过的写法（XAML 样式里的 `StrokeDashArray`、宽态看板的 `RowSpacing`）都带退路，由实施者构建时定（D-PM-11 R18）。列表页不动。表单 / 审批页不适用（点选即存，没有提交表单；只读展示无写操作） |
| G1-05 API 字段与交互规格字段是否对齐 | `name` / `domain` / `status` / `counted` / `done` / `stages[].status` / `moduleSummary` / `reason` 两端的落点见 D-PM-7 §7.0 函数表与 D-PM-8 §8.2 的 VM；`moduleLayout`：服务端 `settings.moduleLayout` ↔ Vue `store.moduleLayout` ↔ WinUI `SettingsInfo.ModuleLayout` → `ShellViewModel.CurrentModuleLayout` ↔ 设置页选中态 + 标题行切换条选中态；取值两端都是 `cards` / `list` / `board` |
| G1-06 状态机定义是否完整 | 模块三态与段四值的归并逐条挂到源码行（D-PM-2）；分区态的进入 / 退出（D-PM-5、D-PM-7 §7.0 状态机表、D-PM-8 §8.1）；形态切换的流转（D-PM-12：发起 → 落库 → 成功就换形态并广播 / 失败就保持并提示；两处入口都走同一条）；`showAll` 与 `openKey` 的进入 / 退出（D-PM-6：只在点击行头、重取成功、组件销毁三处变；形态切换与「展开全部」不动它——PM-15 / PM-16、WV-34 / WV-35、RV-36 守着）；看板列里说明句的三种情况（真实个数为 0 → 空列句；真实个数 > 0 且可见 0 → 折叠句；有可见条目 → 不出——WV-34 / PM-17 / PM-19、RV-33 / RV-34 / RV-35） |
| G1-07 枚举定义是否统一且无冲突 | 新增一个取值集合 `moduleLayout ∈ { cards, list, board }`：服务端 `MODULE_LAYOUTS` 是唯一权威（Vue 侧常量、WinUI 侧三值必须与它同值，V13 逐个校验）；取值的说明文字（code + label）：`cards` ↔ `gui.modules.layoutCards` / `Modules.LayoutCards`，`list` ↔ `layoutList` / `LayoutList`，`board` ↔ `layoutBoard` / `LayoutBoard`，两端同值。`status` 三值、`reason` 三值沿用既有取值；与 `theme` 的 `dark` / `light` 无重名冲突 |
| G1-08 接口路径是否符合规范（/domain/resource/action） | 不适用：不新增端点。既有路径 `/api/projects/:id/pipeline`、`/api/settings` 是本机 GUI 的既有约定，本轮不改 |
| G1-09 设计文档 changelog 是否已填写 | 文末更新记录 v1.0–v1.5，日期与文档头同为 2026-12-19，v1.5 一行写明 Gate 1 第二轮 15 条发现的修订（逐条落点另见 §3 的第二张落实表） |
| G1-10 状态索引模块状态是否已更新 | `engine/INDEX.md:142-146` 已有本模块条目（`status: partial`，工作区未提交改动）。设计明写本轮不动 `engine/INDEX.md`（主会话维护）；本次改版的结果与 Gate 1 结论由主会话写进该条目 |
| G1-11 跨阶段模型一致性 | API 对象 ↔ 两端模型：`PipelineResult` 末尾加两个可空参数（`EngineApi.Project.cs:45`；全仓没有 `new PipelineResult(` 调用点，grep 为空）；`SettingsInfo` 末尾加一个可选参数（两处既有构造不受影响）。两端调用面 ↔ API：Vue `GET /pipeline` + `GET` / `PUT /api/settings`（`engine/gui/src/api.js:2-11`）；WinUI `Services.Api.GetPipelineAsync` / `PutSettingsAsync` / `GetSettingsAsync`。25 个文案键一张表两端逐字照抄；`moduleLayout` 取值两端与 API 同值，合流点两端写齐（Vue：`refreshOverview()` + 设置页 `load()`；WinUI：`NoteSettings` 一处、六处调用点都经它——Gate 1 第二轮 I2-3）；进度条 / 小点行的可达名称两端同一句；段标题两端都取同一次响应的 `stages[].title`，W-1 修法 a 落实后在 en 下也是英文 |

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-12-19 | 初稿：第一段只出方案——考古两端现状、接口追加字段、两端交互规格、三个候选（推荐 A）、验证计划与待定事项；候选页 01-candidates.html 同批产出 |
| v1.1 | 2026-12-19 | 主候选页改为 `mockups/index.html`（实位效果，18 个锚点，带「选这个」；01-candidates.html 降为补充页）。做页时按 WinAppSDK 1.8 线模板源实读，更正 D-PM-8 三处：系统 Expander 头行固定 48 高、箭头在右（与 `HistorySection.xaml:13-14` 的注释不一致，登记待真机核）；汇总行移到标题行右侧工具区；进行中芯片的字色画刷从 `SystemFillColorAttentionBrush` 换成 `AccentTextFillColorPrimaryBrush`（浅色下前者对比度约 4.3:1）。D-PM-9 高度按 1440×900 实测回填，候选名统一为清单表 / 进度卡片 / 状态看板 |
| v1.2 | 2026-12-19 | 按独立评审的阻断意见改候选页：原实现是视口大小的壳，窗口矮于约 815px 或点开行后模块区被裁且无法滚动；改为整页自然滚动。候选页的 18 个锚点从「运行时拼出来」改成页面里的显式锚点表（兼作 hash 白名单）；画面不变 |
| v1.3 | 2026-12-19 | **定稿（第二段）**：按用户拍板的 **B 进度卡片** 重写 D-PM-7（Vue：落位、参考模板、状态机、排序折叠、刷新、定位符、13 键文案表、样式类、悬停与无障碍）与 D-PM-8（WinUI：登记、参考骨架、行投影、状态机、AutomationId、逐元素的控件 / 样式 / 画刷证据、13 键串表、布局约定、悬停与无障碍）；D-PM-9 标明选定 B、A / C 未选，并列出定稿与候选页的出入；§3 八个待定项与门控策略逐条写入用户决定；§4 按选定候选更新。**文案键 12 → 13**（加 `stageNotCounted`；`segSkipped` 保留）。**验证计划按实测更正**（§1.2「定稿时补考古」）：`PUT /api/settings` 指到坏引擎根会被 400 拒绝；引擎不可用时详情页进页级失败态、分区不会被重取——冒烟行改为 PM-01…PM-17（页内随总览重取用 doctor 触发；四态与「重取失败」的覆盖口径、不覆盖项如实登记），Vue 走查脚本 `verify-vue.mjs` 的硬要求与断言清单 WV-00…WV-24 写死，反向验证 17 条逐条对应目标行；夹具 F-PM1 / F-PM6 / F-PM8 / F-PM12 / F-PM12b 给出整篇文本与实跑期望。WinUI 未开始格描边定为 `ControlStrongStrokeColorDefaultBrush`（PRI 与上游主题资源实读）。基线复跑：`npm test` 46/46、`check-res-keys` 442 键 exit 0；对拍随机 300 组 × 4 轮 0 mismatch；走查脚本依赖的机制（`--port 0` 的端口按 PID 查 `netstat`、无头 Edge 的 `DevToolsActivePort`、`Fetch` 域响应改写四种、按 PID 收尾无残留）用一次性探针在本机实跑通过 |
| v1.4 | 2026-12-19 | **定稿（第二段 v2）**：v1.3 过 Gate 1（判 WARN，无阻断）后用户改变范围——**三种形态（A 清单表 / B 进度卡片 / C 状态看板）都做、由设置项选择**，缺省 B 进度卡片。本版据此改写：① 共用部分只写一次（数据与取数、四态、排序、折叠、汇总行、刷新重取、老服务端收起、当前形态——D-PM-5 / D-PM-6，Vue §7.0，WinUI §8.1）；② 新增 D-PM-12（设置项 `moduleLayout`：取值 `cards` / `list` / `board`，缺省 `cards`，全局一份，两处入口，失败有提示）与 D-PM-13（服务端校验 + 400 短句 + `engineInfo` 回读 + 经现有 `writeSettings` 落盘）；`engine/gui/server.js` 与 `lib/engine.js` 进影响面；③ D-PM-7 补清单表（§7.2）、状态看板（§7.3）、设置页三选一与标题行切换、定位符、样式类、按形态的无障碍；D-PM-8 补清单表（§8.3）、状态看板与窄窗折行（§8.4）、标题行切换 / 壳层联动 / 设置页（§8.5）、按形态的 AutomationId 清单（§8.6）、逐元素的控件 / 样式 / 画刷（§8.7）。**文案键 13 → 24**（`gui.modules.*` 21 个 ↔ `Modules.*`，另加 `gui.settings.*` 3 个 ↔ `PageSettings.*`；一张表两端逐字照抄）；④ **并入 Gate 1 首轮发现**：W-1 用户选修法 a——`pipeline.js` 三处阶段标题的 `t()` 挪到生成行处（D-PM-4 写明语言行为，V9b / V11 / WV-22 / PM-26 / RV-29 守着）；W-2——冒烟段首先定窗口尺寸、量矩形前先滚入视口，「不虚拟化」的理由改成 `AdaptiveGridLayout` 是非虚拟化布局；W-3——芯片宿主补 `IsTabStop="False"`；W-4——加载态加一条可选冒烟行、不做就记不覆盖；W-5——文末自查表按报告 §2 的语义重填；I-1——引用行号 / 版本号更正；I-2——V7 补降级分支的 `moduleSummary` 断言；⑤ D-PM-9 标明三种都做，补与候选页的出入；D-PM-10 改成三种形态 + 设置项的版本：夹具加 F-PM6D（全部已完成），单测 11 → 18（V9 拆成 a / b，加 V12–V17 六条设置键用例，新增 `test/settings.test.js`），Vue 走查 WV-00…WV-24 → WV-00…WV-38（新增设置页三选一、清单表、看板、两处切换与同步、切换失败、另两种形态下的四态抽查），WinUI 冒烟 PM-01…PM-17 → PM-01…PM-29（三条可选），反向验证 17 → 30 条；§3 补第二段的五项决定与 W-1 修法，加 Gate 1 发现落实表；§4 更新并补 DR-03 的文档同步清单；⑥ 更正 v1.3 的一处事实：无头 Edge 全新 profile 的页面目标是 `edge://newtab/`，不是 `about:blank`，走查脚本按类型取目标。基线复跑（git `3151299`，gui 包 1.1.5、WinUI 客户端 1.2.0）：`npm test` 46/46、`check-res-keys` 442 键 exit 0；本版新增的走查机制（请求阶段拦 `PUT /api/settings`、`Emulation` 视口仿真）与夹具期望（含 F-PM6D）用仓外一次性探针在本机实跑通过。定稿收尾时主干已到 `3151299`：全文引用的行号在该提交上逐条复核；其中 `engine/gui-winui/README.md` 在并行提交里整体下移一行、根 `README.md` 的功能清单下移一行，引用已按新位置更正；上游 `Common_themeresources_any.xaml` 的行号重新下载复核 |
| v1.5 | 2026-12-19 | **定稿（第二段 v3）**：v1.4 过 Gate 1 第二轮（[01-gate1-report-v2.md](01-gate1-report-v2.md)，判 WARN、无阻断）后，用户决定先按检查意见修设计、再进实现。本版把报告 §4 的 **15 条发现逐条修订**（逐条落点见 §3 的「Gate 1 第二轮发现的落实表」；没有不同意的条目）：① **W2-3（用户定的口径）**——看板的空列句只在「该状态真实个数为 0」时显示；被折叠截成 0 条可见的列改出「还有 N 个已折叠」（N = 真实个数，与列头计数对得上），新增文案键 `gui.modules.colFolded` ↔ `Modules.ColFolded`；两端看板列里各加一个折叠句元素（Vue `.mod-col-folded`，WinUI 三个 `…Folded` TextBlock）；有可见条目的列不出说明句（D-PM-6 第 3 条、D-PM-7 §7.0 / §7.3 / §7.5 / §7.6 / §7.7、D-PM-8 §8.0 / §8.4 / §8.6 / §8.10、D-PM-11 R17）。② **W2-1**——Vue 切换钮压淡化的选择器改成 `button.mod-switch-btn { opacity: 1 }`（`button.ghost` 带类型名，只写 `.mod-switch-btn` 压不掉），无头 Edge 复跑确认 0.6 → 1；WV-01 加 `opacity` 断言。③ **W2-2**——WinUI 的 `ModuleViewOnStyle` 留在分区自己的页内资源里（选项 b），取法改成 `(Style)Resources[...]`（`FileViewPane` 的先例），§0 / §4 里「放 `App.xaml`」的说法改掉。④ **I2-3**——两端对齐成「页面取到设置时也合流」：WinUI 在 `NoteSettings` 里加一句（六处调用点一处加、处处合流），`SetModuleLayoutAsync` 只剩落库 + `NoteSettings(r)`，`ApplyModuleLayoutLocal` 值没变不发事件；Vue 设置页 `load()` 里加一行。⑤ **I2-4**——WinUI 投影的 `Index` 统一成「可见行号」；R14 改成「把 `_openIndex` 置回 -1」；骨架里 `Tag` 挪到 `IsExpanded` 之前；「形态来回切、点展开全部之后展开着的行仍展开」写进 D-PM-5 第 2 条、D-PM-7 §7.0 / §7.2、D-PM-8 §8.1 / §8.3，并由 PM-15 / PM-16、WV-34 / WV-35 守着。⑥ **I2-7 / I2-8（检查员未实测）**——两处退路写进规格（`StrokeDashArray` 构建不过就改在代码里赋；`ApplyBoardLayout()` 里同时设 `Board.RowSpacing = wide ? 0 : 12`），由实施者构建时验证（D-PM-11 R18）。⑦ **其余提示**——I2-1（F-PM8 三列期望更正为 3 / 3 / 2）；I2-5（流水线路由的逐请求读盘改成 `server.js:560-565` 的 `readFirst`、`DomainsSection.vue` 的占位改成 `:343`）；I2-6（V9b 只对 `no-index` / `bad-yaml` 两种降级写）；I2-9（en 改成「No modules waiting to start」，去掉双重否定）；I2-10（WinUI 设置页三张新选项卡的文字挪到 `ApplyStrings()` 里先赋）；I2-11（§4 文档同步补 `15-design-p6.md` 的追平表与 R-8 登记）；I2-12（§3 那句改成「按视口宽的媒体查询」）。⑧ **验证计划**——I2-2 补 RV-31 / RV-32（首次取数进加载态、首次失败进出错态），另按本版新增的行为补 RV-33…RV-39，反向验证 30 → 39 条；WV-01 / WV-30 / WV-32 / WV-34 / WV-35 / WV-38 与 PM-15…PM-19 / PM-26 的期望按折叠句、展开态保持、页面取设置合流改写；冒烟硬要求 4 把无头 Edge 的启动地址写死为 `about:blank`（采纳报告 §6 的观察，本设计没有为此另跑）。**文案键 24 → 25**。§3 补三条决定（Q13–Q15）与 v1.5 的三个小决定；文末自查表按两轮报告的语义复核。基线复跑（git `3151299`，与 v1.4 同一提交）：`npm test` 46/46、`check-res-keys` 442 键 exit 0；W2-1 探针、六份夹具期望（含折叠后的三列可见数与列里的说明句）、文档自查（键表 / 交叉引用 / 106 处源码引用）用仓外一次性脚本在本机实跑通过。I2-7 / I2-8 没有真机结论，如实留给实施者 |
