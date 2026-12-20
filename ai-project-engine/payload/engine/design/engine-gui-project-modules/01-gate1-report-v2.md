# Gate 1 验证报告 — 设计→代码门控（第二轮：v1.4「三种形态都做」定稿）

> 📎 参考示例（demo）——**全文级声明**：本报告正文里出现的项目名（`demo-app`、`smoke-pm`）与模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12`）全部是中性示例，只为指称定稿里的夹具与断言行，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-gui-project-modules（engine-gui 项目功能模块列表与完成状态，Vue 与 WinUI 两端客户端） |
| 检查对象 | `engine/design/engine-gui-project-modules/00-decisions.md` v1.4（2026-12-19；三种形态都做、由设置项 `moduleLayout` 选择、缺省进度卡片；并入首轮 W-1~W-5、I-1、I-2） |
| 检查时间 | 2026-12-19 |
| 执行者 | Gate 1 检查员（只读：未改仓内任何文件；临时脚本放在仓外 `E:\Temp\g1v2-pm-check\`） |
| 编号源 | `.claude/rules/engine-rules.md` G1-01~G1-11（唯一编号源）；执行清单按 `.claude/skills/validation/SKILL.md`「Gate 1」节 |
| 上一轮报告 | [01-gate1-report.md](01-gate1-report.md)（判 WARN；七条发现逐条并入核对见 §5） |
| **判定** | **WARN**（无 CRITICAL 失败；3 条需要用户确认的建议项 + 12 条提示，见 §1 / §4） |

## 0. Profile 绑定（SKILL 第 0 步）

`.claude/settings.json`：`ACTIVE_PROFILE` 为空、`ACTIVE_STACKS` 为空 → 未激活 profile，按 SKILL「未激活 → Gate 1 可对裸工作区执行」处理：检查项 = 引擎机制规则（ER/GR + G1-01~G1-11），没有栈级 / 业务级规则可叠加。

## 1. 结论先行

定稿的主体是站得住的：完成口径、接口追加字段、设置键的校验与回读、三种形态在两端的规格、24 条文案、验证计划，我逐条回源码核过，能实跑的都实跑了（§6）。首轮的七条发现全部并入了本版（§5）。需要用户确认的是下面三条，都不难改，但不改会带着问题进实现：

| 编号 | 级别 | 一句话 |
|------|------|--------|
| W2-1 | WARN（需确认修法） | Vue 切换条三枚钮写了 `opacity: 1` 去压安静钮的淡化，实际压不掉——无头 Edge 实测仍是 0.6（选择器优先级不够） |
| W2-2 | WARN（需确认归属） | WinUI 的 `ModuleViewOnStyle` 一处说放 `App.xaml`、骨架放在分区自己的资源里，而代码取法只认应用级——照字面实现会取不到 |
| W2-3 | WARN（需确认口径） | 看板折叠把某一列截成 0 条时，列头写着真实计数（如「已完成 (2)」），下面却显示「还没有已完成的模块」——两句话互相打脸 |
| I2-1 | 提示 | F-PM8 的看板三列期望写错了（3 / 5 / 2，合计 10 ≠ 8；实跑是 3 / 3 / 2） |
| I2-2 | 提示 | 反向验证 30 条没有覆盖「加载态」「出错态」的进入条件（四态只反向覆盖了空 / 读不到） |
| I2-3 | 提示 | D-PM-12 说两端「每次总览刷新 / 取设置时再合流」，WinUI 规格实际只在启动时合流 |
| I2-4 | 提示 | WinUI 行的 `Index` 有两种定义；R14 的处置写「回写 VM」，实际改的是 `_openIndex`；另有一条建议把 `Tag` 写在 `IsExpanded` 之前 |
| I2-5 | 提示 | 两处引用行号有偏差（`server.js:55`、`DomainsSection.vue:342`） |
| I2-6 | 提示 | V9b「降级输入在 en 下 `stages` 仍是 `[]`」只对前两种降级成立 |
| I2-7 | 提示（未实测） | `StrokeDashArray` 写在 XAML 样式里这件事，仓内先例都在代码侧；需要真机构建才能定 |
| I2-8 | 提示（未实测） | WinUI 看板宽态下三行定义仍在，`RowSpacing` 可能在列下方多留一条空隙 |
| I2-9 | 提示（措辞） | en「No modules not started yet」双重否定，读着别扭 |
| I2-10 | 提示 | WinUI 设置页三张新选项卡的文字只在取设置成功后才赋，失败时会变成空壳（语言三钮的老毛病） |
| I2-11 | 提示 | W-1 修掉以后，登记这个缺口的追平表没有列进文档同步清单 |
| I2-12 | 提示 | §3 写「Vue 容器宽 ≤ 720px」，实际规格是按视口宽的媒体查询 |

## 2. 逐项检查（G1-01 ~ G1-11）

### G1-01 架构文档是否与模块设计一致 — **PASS**（附 W2-2）

- 本设计没有独立架构文档，架构决策自含在 D-PM-1 / D-PM-2 / D-PM-4 / D-PM-12 / D-PM-13：判定全部在服务端 `pipeline.js`，形态是一个全局偏好（服务端校验与保存），两端只排版不计数。与源码对得上：pipeline 路由直接 `return pipelineLib.parsePipeline(...)`（`engine/gui/server.js:577`），`engine/gui/lib/pipeline.js:110` 现在只导出 `parsePipeline`，多导出一项是必要的；`PUT /api/settings` 是逐键 `in body` → 校验 → 400 → `patch` 的写法（`server.js:361-403`），D-PM-13 的插入点（`:395-400` 之后）成立。
- §0 概览与正文的数字一致（脚本数过）：文案 24 键 = `gui.modules.*` 21 + `gui.settings.*` 3（`00-decisions.md:638-661`）、WV-00…WV-38 共 39 行、PM-01…PM-29 共 29 行、RV-1…RV-30、V1–V17 共 18 条；442 → 466 键、46 → 64 用例、237 → 263 行的加法都对。
- 出入一处：WinUI 模块区样式放哪儿，§0（`:33`）、§4（`:1861`）与 §8.0 骨架（`:780-824`）、§8.7（`:1325`）说法相反，见 W2-2。

### G1-02 PRD 是否覆盖所有业务场景和角色 — **PASS**（附 W2-3）

- 场景齐：三种形态 × 有内容（三态模块、未声明段、n/a、零计入 / 未命名 / 无域）；> 10 折叠与展开全部；加载 / 空 / 读不到 ×2 / 出错；老服务端；全部已完成（F-PM6D）；已有内容时重取失败；引擎不可用（页级）；看板窄窗折行；形态切换的两处入口、同步、失败提示、不重取。
- 角色：单一（引擎使用者，只读展示 + 一个全局偏好），没有权限与审批面。
- 用户决定全部落在 §3 表（`:1786-1800`）：三种都做、缺省 B、两处入口、全局、Q1–Q7 逐条、门控策略、W-1 选修法 a——与本次入口给出的决定逐条对得上。
- 出入一处：折叠把看板某列截成 0 条时，空列句与列头计数互相矛盾（W2-3）。

### G1-03 API 设计是否完整（路径 / 请求 / 响应 / 错误码） — **PASS**（附 I2-6）

- `GET /api/projects/:id/pipeline`（`server.js:558`）只增 `modules` / `moduleSummary` 两个字段（D-PM-4）；两处降级的提前返回（`pipeline.js:90`、`:93`）要带全，V7 已加粗写明（`:1572`）。
- `PUT /api/settings` 新增 `moduleLayout` 键：合法值三个；非法值 400 + 直白短句（D-PM-13）。校验写法 `MODULE_LAYOUTS.includes(body.moduleLayout)` 对 V14 列的九种非法值（`'grid'`、`''`、`null`、`'CARDS'`、`'List'`、`0`、`true`、`{}`、`['cards']`）都判假，按现有 theme 段的次序先校验后进 `patch`，被拒后不会落盘。
- 400 短句的出处（`engine/gui/server.js` 本地、不动 `engine/cli`）是定稿自己写明并请用户知悉的偏离（`:148`、`:320-328`），不是遗漏。
- 示例 JSON（`:229-258`）与我用真实 `parsePipeline` + 按 D-PM-2 写的模块级原型实跑的结果逐字段相同（§6 命令 3）。

### G1-04 交互设计是否覆盖所有页面类型 — **PASS**（附 W2-1 / W2-2）

- 只动详情页与设置页：Vue 只在 `DetailView.vue` 的 `:152` 与 `:153` 之间插一行、`:12-13` 加一行 import（现状核对无误）；WinUI 只在 `DetailSectionRegistry.cs:73` 后插一行登记。列表卡两端都不碰（`/api/overview` 行 `server.js:344-349` 不加字段，`ListView.vue` / `ProjectListPage` 不在 §4 影响面里）。
- 详情页三种形态 + 设置页三选一，两端各有一套完整规格（定位符 `:616-630`、AutomationId `:1267-1314`、按形态的无障碍 `:733-749` 与 `:1371-1388`）；分区四态与不显示的进入 / 退出都写了（`:440-451`、`:1049-1060`）。
- Vue 参考模板我用工程自带的 `@vue/compiler-sfc` 编译过：`ModulesSection` 模板（`:348-409`）与设置页片段（`:488-496`）0 错误；两段脚本语法成立。
- 表单 / 审批页：不适用（点选即存，没有提交表单）。
- 出入两处：Vue 切换钮的淡化压不掉（W2-1）；WinUI 选中态样式的取法与归属对不上（W2-2）。

### G1-05 API 字段与交互规格字段是否对齐 — **PASS**

| API 字段 | Vue（D-PM-7） | WinUI（D-PM-8） |
|----------|---------------|-----------------|
| `name` / `domain` | `.mod-name`、`.mod-domain`（三种形态） | `Name` / `NameTip`、`Domain` / `DomainVis`（看板条目不放域） |
| `status` | 芯片类 + 状态词 | `ChipVm`（三种芯片） |
| `counted` / `done` | `segCountText`（计入 0 段不出） | `SegCount` / `SegCountVis` |
| `stages[].status`（含 `null`） | 格类 / 点类四值 | `Cells[].Style`、`Dots[].Vis` |
| `stages[].id` → 顶层 `stages[].title` | `stageTitleOf` → `cellTitle` / `trackName` / `detailLine` | `Pipeline.StageTip` 拼出 `Tip` / `TrackName` / `DetailLine` |
| `moduleSummary` | `gui.modules.summary` n1–n4 | `Modules.Summary` n1–n4 |
| `reason` | `unreadableText()` | `State.Empty(S("Modules.Unreadable", …))` |
| `settings.moduleLayout` | `store.moduleLayout` → `layout` 计算属性 | `SettingsInfo.ModuleLayoutOrCards` → `Shell.CurrentModuleLayout` |

两端对同一个字段没有口径不同的地方；`moduleLayout` 取值两端与服务端同值。Vue 规格里引用的 27 个字典键 = 既有 3 个 + 新表 24 个，没有缺的，新表 24 个也都被引用到（脚本比对，§6 命令 9）。

### G1-06 状态机定义是否完整 — **PASS**（附 I2-4）

- 模块三态与段四值的归并逐条挂到源码行（D-PM-2，`:165-173`），`STAGE_MAP` / `normStatus` / `aggregateStageKeys` / `aggregateGate` 的行号全部核对无误；「项目级段状态 ≡ 各模块段状态忽略不计再聚合」我独立复跑成立：固定五份夹具 + 随机 1000 组，共 3550 个模块（零计入 86 个），mismatch = 0（§6 命令 3）。
- 分区态、形态切换的流转（先落库成功再换形态并广播 / 失败保持并提示）、`showAll` 与 `openKey` 的进入 / 退出都写了（D-PM-5、D-PM-6、D-PM-12）。
- 小出入：WinUI 行 `Index` 的定义两处不同、R14 措辞与 §8.3 不一致（I2-4）。

### G1-07 枚举定义是否统一且无冲突 — **PASS**

- 新增一个取值集合 `moduleLayout ∈ { cards, list, board }`，服务端 `MODULE_LAYOUTS` 是权威；取值的说明文字两端同值（24 键表）。与 `theme` 的 `dark` / `light`、`lang` 的三值没有重名。
- `status` 三值、`reason` 三值沿用既有取值，不新增。
- code+label 格式与枚举池：不适用（未激活 profile，无枚举池；本设计不定义枚举类型）。

### G1-08 接口路径是否符合规范（/domain/resource/action） — **N/A（复用既有端点）**

不新增端点。`/api/projects/:id/pipeline`（`server.js:558`）与 `/api/settings`（`:357`、`:361`）是本机 GUI 的既有约定，本轮不改路径。

### G1-09 设计文档 changelog 是否已填写 — **PASS**

`00-decisions.md:1903-1911`：v1.0 ~ v1.4 五行，日期与文档头（`:7-8`）同为 2026-12-19，v1.4 一行逐项写明相对 v1.3 的改动。

### G1-10 状态索引模块状态是否已更新 — **PASS（附注）**

`engine/INDEX.md:142-146` 已有本模块条目（`status: partial`，工作区未提交改动）。条目的 `note` 还停在「第一段完成 / v1.2」；设计明写本轮不动 `engine/INDEX.md`、由主会话维护（`:1883`、`:1900`），所以不算设计的缺陷；**本次范围变更（三种形态都做）与 Gate 1 结论需要主会话写进该条目**。

### G1-11 跨阶段模型一致性 — **PASS**（附 I2-3）

- `PipelineResult`（`EngineApi.Project.cs:45`）末尾加两个可空参数：全仓没有 `new PipelineResult(` 调用点（grep 为空）。`SettingsInfo`（`EngineApi.cs:30-47`）末尾加一个带缺省值的参数：既有两处构造（`Views/SettingsPage.xaml.cs:79`、`Views/OnboardingDialog.xaml.cs:68`）都是 9 个位置参数 + 具名参数，不受影响。反序列化走 `JsonSerializerDefaults.Web`（`EngineApi.cs:76`），`inProgress` 等 camelCase 字段能对上。
- 两端调用面 ↔ API：Vue `GET /pipeline` + `GET` / `PUT /api/settings`（`engine/gui/src/api.js:2-11`）；WinUI `GetPipelineAsync`（`EngineApi.Project.cs:85-89`）、`GetSettingsAsync` / `PutSettingsAsync`（`EngineApi.cs:93-104`）。
- 24 条文案一张表两端逐字照抄（脚本比对 24 行：占位符集合 zh = en、en 无 CJK / 全角标点、不命中术语锁定五条、与既有 Vue / WinUI 键无同值冲突）。
- 小出入：D-PM-12 的「每次取设置时再合流」在 WinUI 侧没有对应规格（I2-3）。

## 3. 必查六项对照

| # | 必查 | 结论 | 证据 |
|---|------|------|------|
| 1 | 约束守住 | **PASS** | 只动详情页与设置页（G1-04）；完成口径与 `pipeline.js` 逐条一致且实跑对拍 0 mismatch（G1-06）；三种形态与设置项在 Vue（§7.0–7.3 + 设置页）、WinUI（§8.0–8.5）各有一套对等规格 |
| 2 | 可行性（Vue） | **WARN** | 类与变量实存：`--accent` / `--ok` / `--muted` / `--border` / `--panel` / `--panel-2` / `--font-mono`（`styles.css:1-45`）、`.detail-section` / `h3` / `.detail-head`（`:231-236`）、`.empty`（`:165`）、`.err-msg`（`:203`）、`.chip` / `.chip.ok`（`:192-200`）、`button.ghost`（`:144`）、`button.ghost.mini` / `.on`（`:583-584`）、焦点环（`:58`）、`.pipe-dot`（`:376-378`）、`.ent-grid`（`:545`）、`.pipe-list` 一族（`:573-578`，src 内只有 `.pipe-sec-title` 在用）、`.dom-fold > summary`（`:413-417`）、`.theme-pick` / `.theme-card`（`:394-402`）；src 内无 `.mod-*` / `.chip.info` / `id="modules"` / `moduleLayout` 字样；模板编译 0 错误。**一处行不通**：`.mod-switch-btn { opacity: 1 }` 压不掉 `button.ghost` 的 0.6（W2-1） |
| 2 | 可行性（WinUI） | **WARN** | 样式键实存：`CardBorderStyle`（`App.xaml:19-25`）、`Chip*`（`:34-60`）、`ChipTemplate`（`:82-89`）、`HintTextBlockStyle` / `SectionHeadStyle`（`:92-96`）、`SectionBox` 模板与工具区（`:118-161`、`:149-153`）、`QuietButtonStyle`（`:233-235`）、`ChoiceCard*`（`:239-250`）；控件与容器：`SectionBox`（`Views/Controls/SectionBox.cs:47-55`、`:79-89`）、`StatePanel`（`StatePanel.xaml.cs:57-80`、`:84-86`、`:102`）、`AutomationGrid` / `AutomationStackPanel` / `AutomationContentControl`（`AutomationContainer.cs:27-49`）、`AdaptiveGridLayout`（`Views/AdaptiveGridLayout.cs:12-17`、`:42-51`）、`FailureText.Panel` / `Short`（`Views/FailureText.cs:14-25`）；画刷键 12 个在 `Microsoft.UI.Xaml.Controls.pri`（`microsoft.windowsappsdk.winui/1.8.260803003`）里扫描全部命中，对照组 `CardBackgroundFillColorTertiaryBrush` 未命中（说明扫描能分辨）；包元数据里 `AutomationProperties.ItemStatus`、`Expander.Expanding` / `Collapsed`、`Grid.ColumnSpacing` 都在，FlaUI 5.0.0 有 `AutomationElement.ItemStatus`；README 布局约定（`engine/gui-winui/README.md:143-191`）逐条有落法（§8.9）。**一处拿不到**：`ModuleViewOnStyle` 的归属与取法对不上（W2-2）；另有两处要真机才能定的写法（I2-7、I2-8） |
| 3 | 接口 | **PASS** | 只增字段、只增键。现行服务实跑：`GET /api/settings` 没有 `moduleLayout` 且不落盘；`PUT {moduleLayout:"list"}` 对老服务是 400 `someKeyRequired`（印证 R2）；`PUT {}` 是 400（印证 V17）；坏 theme 值回 `dark`、非 JSON 文件回整份缺省（印证 V17 的两条前提）。示例 JSON 与实跑逐字段相同；两端类型（Vue 原生对象、WinUI record + camelCase）能无损表达 |
| 4 | 文案（ER-04） | **PASS** | 24 键 zh / en 成对、逐字定稿；无 emoji / 感叹号堆叠、无空洞夸赞、无「操作成功完成」式系统腔；en 无 CJK / 全角标点、不命中术语锁定五条（`check-res-keys.mjs:357-363`）；界面文案里没有实现者符号（`INDEX 的 modules 节`、`/design` 与既有 `gui.pipeline.noIndex` 同一口吻；`moduleLayout` 只出现在 400 短句里，与 theme 的写法一致）。一处措辞可再顺一下（I2-9） |
| 5 | 验证计划 | **WARN（低）** | 门禁命令全部真实存在，两条只读命令本次实跑通过（§6）；断言覆盖三种形态（WV-26~35、PM-12~20、PM-26）、设置项（WV-25 / 26 / 30 / 35 / 36、PM-11 / 12 / 16 / 26 / 29）、四态（Vue WV-15~19、WV-37；WinUI PM-21~23、加载态可选行 PM-27、出错态如实登记不覆盖）；反向验证 30 条逐条有目标行，但四态里只有空 / 读不到有反向行（I2-2） |
| 6 | 文档自身 | **WARN（低）** | 无占位符（`TBD` / `TODO` / `待补` / `待填` / `FIXME` 零命中；`{{ }}` 都是 Vue 模板语法）；引用与源码的出入两处（I2-5）；前后矛盾 / 写错的数字五处（W2-2、W2-3、I2-1、I2-3、I2-4、I2-12） |

## 4. 发现清单

### W2-1（WARN，需确认修法）Vue 切换条的 `opacity: 1` 压不掉安静钮的淡化

**设计怎么写的**

- `00-decisions.md:679`：`.mod-switch-btn | opacity: 1（压掉 button.ghost 的 0.6，styles.css:144）| 三个形态名都要看得清，不用安静钮的淡化`。
- 模板 `:354`：三枚钮的类是 `ghost mini mod-switch-btn`，当前形态再加 `on`。

**源码与实测**

- `engine/gui/src/styles.css:144` 是 `button.ghost { opacity: 0.6; }`——选择器带类型名，优先级 (0,1,1)；`.mod-switch-btn` 是 (0,1,0)。新样式追加在文件末尾也赢不了（优先级相同时才轮到源顺序）。
- 无头 Edge 实测（§6 命令 6）：按 §7.6 的写法，未选中钮与选中钮的计算值都是 `opacity: 0.6`；字色 / 描边确实变成了强调色，只有透明度没变。同一页面试了两种改法：`button.mod-switch-btn { opacity: 1 }` 与 `.mod-switch .mod-switch-btn { opacity: 1 }`，计算值都是 1。

**后果**

三枚形态名钮（包括当前选中的那枚）都会以 60% 透明度显示，和设计自己写的「都要看得清」相反。WV-01 / 25 / 30 只断言文字、类名、`aria-pressed`，没有一条读 `opacity`，走查脚本拦不住。

**建议**：§7.6 那一行改成带类型名或再叠一层类的写法（两种实测都行）；WV-01 加一句「三枚钮 `opacity` 计算值 = 1」。

### W2-2（WARN，需确认归属）`ModuleViewOnStyle` 放哪里、从哪里取，前后对不上

**设计怎么写的（三处说法）**

- §0（`:33`）与 §4 影响面（`:1861`）：`App.xaml` 的资源段加 `ModuleCardStyle`、`ModuleCell*Style` ×4、**`ModuleViewOnStyle`**、`ModuleColumnStyle`、`ModuleDot*Style` ×3。
- §8.0 骨架（`:780-824`）：这些样式写在 `ModulesSection.xaml` 的 `<UserControl.Resources>` 里；§8.7（`:1325`）叫它「新局部样式」，写法同 `TreeItemActiveStyle`（那个先例的注释写明「页内作用域，代码侧经本 Resources 取」，`Views/Controls/FileViewPane.xaml:18`）。
- §8.5（`:1180`）：`UpdateViewButtons()` 取选中样式用 `(Style)Application.Current.Resources[key]`，「取法同 `SettingsPage.xaml.cs:208-210` 的 `ChoiceStyle`」；`:1180` 还写「构造时……各调一次」。

**问题**

应用级字典里看不到某个分区自己资源里的样式——照 §8.0 放、照 §8.5 取，`Application.Current.Resources["ModuleViewOnStyle"]` 拿不到那个样式。拿不到之后是抛异常还是得到 null 我没有在真机验证；两种结果都不是设计要的「选中 = 强调色描边」：

- 抛异常：分区构造失败，`ProjectDetailPage.xaml.cs:86-90` 会把这一条整段跳过（「留痕并跳过」），功能模块区不出现，PM-02 起全红。
- 得到 null：选中钮退回默认按钮样式，冒烟断言不了 Style，可能带病过。

**建议**（二选一，改一处就行）：

- (a) 只把 `ModuleViewOnStyle` 挪到 `App.xaml`（与它 `BasedOn` 的 `QuietButtonStyle`、先例 `ChoiceCard*` 同处），§4 的清单相应只留它一个；其余 `Module*Style` 留在分区里，模板里 `{StaticResource}`、代码里 `Resources[key]` 取，与 `PipelineBarSection.xaml.cs:99-103` 同款。
- (b) 全部留在分区里，§8.5 的取法改成 `Resources[key]`（`FileViewPane` 的先例），§0 / §4 的说法改掉。

### W2-3（WARN，需确认口径）看板折叠时，被截空的列同时显示真实计数和「还没有…的模块」

**设计怎么写的**

- D-PM-6（`:283`）：折叠时看板只给前 10 个条目，「列头计数永远是该状态的真实数」；备选里专门否决了「只数可见条目」，理由是用户会以为「已完成 0 个」（`:285`）。
- 模板 `:404`：`<p v-else class="mod-col-empty">`——列里可见条目为 0 就出空列句；WinUI 同款（`:1165`「条目数 > 0 → …，否则反过来」）。
- §7.3（`:607`）：「空列保留——……或折叠时已完成列被截掉，都靠这句话说明『这里是没有，不是坏了』」。
- WV-34（`:1657`）与 PM-19（`:1695`）都把「已完成列出空列句」写成期望；R17（`:1769`）登记了计数与可见条目数不一致是有意的。

**问题**

F-PM12 折叠后：已完成列一条可见条目都没有（前 10 个都是进行中 / 未开始），列头是「已完成 (2)」，下面却写着「还没有已完成的模块」（实跑见 §6 命令 3 的 `F-PM12 folded` 行：可见 3 / 7 / 0，列头 3 / 7 / 2）。这句话说的是假话，而且恰好是 D-PM-6 备选里想避免的那种误解——用户读到的还是「没有已完成的」。未折叠时列真的是空的（F-PM6D 的进行中列、F-PM1 的两列），这句话才是对的。

**建议**：空列句只在「该状态真实个数为 0」时显示；被折叠截成 0 条的列不出这句（留空，或另给一句「已折叠」类的说明——那需要 1 个新键）。WV-34 / PM-19 的期望同步改。这条是口径问题，请用户定。

### I2 系列提示（不阻断，改不改都行；带「未实测」的要在真机上定）

| 编号 | 内容 | 证据 |
|------|------|------|
| I2-1 | F-PM8 的看板三列期望写成「进行中 3 / 未开始 5 / 已完成 2」，合计 10，与同一行的汇总 (8, 2, 3, 3) 对不上；实跑是 3 / 3 / 2。没有断言用到这个数（WV-21 / PM-07 走的是卡片），但文首「本版实跑」里「三列条数逐项等于」这句对 F-PM8 不成立 | `00-decisions.md:1538`、`:14`；§6 命令 3 |
| I2-2 | 反向验证 30 条里，四态只有「空 / 读不到」有反向行（RV-5）；「首次取数不进加载态」（WV-15、PM-27）与「首次失败不进出错态」（WV-19、WV-37）没有对应的埋坏项，建议补 RV-31 / RV-32 | `00-decisions.md:1712-1743`、`:1638`、`:1642`、`:1660` |
| I2-3 | D-PM-12 写两端「每次总览刷新 / 页面取设置时再合流一次」；WinUI 规格只在启动时合流（`ApplyServerPreferencesAsync` 加一行）和壳自己保存后合流，`NoteSettings` 没改（「只加成员」）。页面取到设置时都只是 `Shell.NoteSettings(r)`，不会更新形态。要么在 `NoteSettings` 里加一句 `ApplyModuleLayoutLocal(updated.ModuleLayoutOrCards)`（那时 `SetModuleLayoutAsync` 只剩 `NoteSettings(r)`），要么把 D-PM-12 那句改准 | `00-decisions.md:299`、`:1184`、`:1202-1210`；`ShellViewModel.cs:100-104`；`SettingsPage.xaml.cs:66`、`:138`、`:264` |
| I2-4 | ① WinUI 行的 `Index`：§8.1 说记声明序号并「兼作 `Tag` / `key`」，§8.3 说行投影的 `Index` 是「当前可见清单里的行号，供 `List.TryGetElement` 用」，R5 也写「记的也是序号」。`List.TryGetElement(previous)` 要的是可见行号，§8.3 的定义才成立，建议把 §8.1 / R5 的说法改掉。② R14 的处置写「`Collapsed` 事件回写 VM」，§8.3 实际是改 `_openIndex`（投影每次新建，没有 VM 可回写）。③ 骨架里 `IsExpanded` 的绑定（`:864`）排在 `Tag`（`:867`）之前；容器回收复用时若 `Collapsed` 同步触发，处理器可能读到上一条的行号——这一点我没有在真机验证，把 `Tag="{x:Bind Index}"` 挪到 `IsExpanded` 前面是一行的事。④ §8.3 规则 2「形态来回切、点『展开全部』不改 `_openIndex`」没有冒烟行守着（PM-14 / PM-15 没断言展开着的行在这些操作后仍展开） | `00-decisions.md:1040`、`:1143`、`:1148`、`:1757`、`:1766`、`:863-867`、`:1690-1691` |
| I2-5 | `:1597` 写「服务端每次请求读盘，`server.js:55`」——`:55` 是静态文件（`www-dist`）的读盘响应；INDEX 的逐请求读盘在流水线路由的 `readFirst`（`server.js:560-565`）。`:457`、`:676` 写「`DomainsSection.vue:342` 的内联占位」——`:342` 是 `h3` 的内联外距，`flex: 1` 的占位在 `:343` | 同左 |
| I2-6 | V9b 写「降级输入在 en 下 `stages` 仍是 `[]`」：只有 `no-index` / `bad-yaml` 如此；`no-modules`（`modules: []`）照常出 5 行、标题跟语言走（实跑 `stages=5`）。写断言时只对前两种写 | `00-decisions.md:1575`、`:77`；§6 命令 4 |
| I2-7（未实测） | `ModuleCellNotCountedStyle` 用 `<Setter Property="StrokeDashArray" Value="2,2" />`（`:797-799`）。仓内 `StrokeDashArray` 的两处先例都在代码里赋 `new DoubleCollection { … }`（`Views/Sections/DomainsSection.xaml.cs:395`、`:866`），没有 XAML 样式里的先例；这个写法在本仓的 WinAppSDK 版本下能否通过我没有验证（检查员只读，不构建）。构建不过的话退路：在不计入格选样式的地方用代码赋 `StrokeDashArray` | 同左 |
| I2-8（未实测） | 看板容器声明了三行并带 `RowSpacing="12"`（`:927-940`）；宽态三块都在第 0 行，第 1、2 行是空的。空行是否仍计入行距我没有在真机验证；若计入，列的下方会多出约 24 逻辑像素再接「展开全部」。`ApplyBoardLayout()` 里顺带设 `Board.RowSpacing = wide ? 0 : 12` 可以兜住（普通属性，不是改集合） | `00-decisions.md:927-940`、`:1170` |
| I2-9（措辞） | `Modules.ColEmptyPending` 的 en「No modules not started yet」双重否定，读着别扭；可考虑「No unstarted modules」之类。zh「没有未开始的模块」没问题 | `00-decisions.md:657` |
| I2-10 | WinUI 设置页三张新选项卡的 `Content` 只在 `UpdateModuleLayoutButtons()` 里赋，而它只在 `LoadAsync()` 成功分支调用。取设置失败时三张卡是空壳——和现有语言三钮同一个毛病；主题两钮是靠在 `ApplyStrings()` 里先赋文字躲开的（`SettingsPage.xaml.cs:40-45`，页内注释记着「渲染成两个空壳」的旧事故）。把三句 `Content` 也放进 `ApplyStrings()` 即可 | `00-decisions.md:1256-1258`；`SettingsPage.xaml.cs:40-45`、`:77-81` |
| I2-11 | W-1 修掉以后，登记这个缺口的追平表（`engine/design/engine-gui-winui-native/15-design-p6.md:568`、`:904` 的 R-8）应该改成「已修」；§4 的文档同步清单（`:1867-1873`）没有列它 | 同左 |
| I2-12 | §3 的小决定写「Vue 容器宽 ≤ 720px 折成一列」，实际规格是 `@media (max-width: 720px)`——量的是视口宽（内容区还要减掉页边距与卡片内距，约 80px），与 WinUI 的「看板自身宽度 < 720」不是同一个量。只是措辞；WV-33 按视口写，是对的 | `00-decisions.md:1807`、`:613`、`:717`、`:1656` |

## 5. 上一轮发现的并入核对（[01-gate1-report.md](01-gate1-report.md) §4 的七条）

| 首轮编号 | 首轮要求 | 本版落点（逐条核过源码行） | 结论 |
|----------|----------|---------------------------|------|
| W-1 | 二选一：(a) 把 `pipeline.js` 三处 `t()` 挪到取值时；或 (b) 不修并改断言 | 选了 (a)。D-PM-4 写明语言行为表与修法（`:215-225`）；§4 的 `pipeline.js` 一行（`:1832`）；D-PM-11 登记（`:1774-1775`）；验证 V9b（`:1575`）、V11（`:1577`）、WV-22（`:1645`）、PM-26（`:1702`）、RV-29（`:1742`）；§3 Q12（`:1800`）。泄漏扫描豁免那行注释的改法也写了（`:124`、`:1315`、`:1673`）。**修法我用内存补丁实跑验证**：先加载模块再 `initLang('en')` 的真实次序下，标题变成 en 三值、切回 zh 是中文、zh 下四份输入与改造前逐字相等（§6 命令 4） | 已并入 |
| W-2 | 冒烟段先定窗口尺寸；读矩形前滚入视口；理由改写 | `TallWindowForPM()`（`:1669`，写法照 `Program.cs:5810-5825`）；滚入视口约定（`:1670`）；理由改成「`AdaptiveGridLayout` 是非虚拟化布局」（`:1363`、`:1764`）；PM-06 / 08 / 17 / 20 行内写明 | 已并入 |
| W-3 | 芯片宿主补 `IsTabStop="False"` | 清单表行头（`:907`）与进度卡片（`:1092`）两处都有；`:1029` 有说明 | 已并入 |
| W-4 | 加载态要么有正向断言，要么列进不覆盖项 | 可选行 PM-27（`:1703`）；不做桩时这一行自己记不覆盖（`NotCovered`，`Program.cs:1432` 实存） | 已并入 |
| W-5 | 文末自查表换成规则的 G1 语义 | `:1887-1901` 十一项与 `engine-rules.md:34-44` 的语义逐条对得上 | 已并入 |
| I-1 | 三处引用更正 | `ServerHost.cs:43-50`（`:86`、`:145`、`:1754`）；PRI 出处（`:138`、`:1339-1340`）；坏索引夹具的说明（`:189`、`:1560`）——三处都核对无误 | 已并入 |
| I-2 | V7 补 `moduleSummary` 断言 | `:1572` 加粗一条 | 已并入 |

## 6. 执行记录

| # | 命令 / 做法 | 结果 |
|---|------------|------|
| 1 | `cd engine/gui && npm test`（= `node --test`，`engine/gui/package.json:18`） | `# tests 46 / pass 46 / fail 0`，exit 0（1.75s）——与定稿基线一致 |
| 2 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0——与定稿基线一致 |
| 3 | `node E:\Temp\g1v2-pm-check\fixtures.cjs`（仓外脚本：按行号从定稿取 F-PM6 / F-PM8 / F-PM12 的文本，派生 F-PM1 / F-PM6D / F-PM12b，喂给真实 `engine/gui/lib/pipeline.js` 的 `parsePipeline`；模块级判定按 D-PM-2 表另写原型） | 示例 JSON（`:229-258`）与实跑逐字段相同；F-PM1 / F-PM6 / F-PM6D / F-PM12 / F-PM12b 的次序、汇总、看板三列与定稿期望逐项相等；F-PM8 的次序与汇总相等、**看板三列不等（定稿 3/5/2，实跑 3/3/2，见 I2-1）**；段完成数明细（2/5、0/5、2/3、0/5、5/5、1/1；5/5…3/3；零计入 / 未命名）全部相等；read-model 的格类 = complete / in_progress / na / na / complete；F-PM12 折叠后第 10 个是 mod-12、三列可见 3 / 7 / 0。对拍：固定五份夹具 + 随机 1000 组共 3550 个模块，mismatch = 0。六种降级输入落点 = `no-modules` ×3 / `bad-yaml` ×2 / `no-index`，现状返回对象只有四个键 |
| 4 | `node E:\Temp\g1v2-pm-check\w1.cjs`（仓外脚本：读真实 `pipeline.js` 的源码，在内存里把三处 `title: t(…)` 改成取值时求值，用原文件名编译，不落盘） | 现行模块：先加载再 `initLang('en')` → 标题仍是中文（首轮 W-1 的前提成立）；补丁后同一加载次序 → `Design D0-D4 / Gate 1 / Backend B1-B7 / Frontend F1-F4 / Gate 2`；切回 zh-CN → 中文；热切换两个方向都对；zh 下 F-PM6 与三种降级输入的返回值与改造前逐字相等；`modules: []` 在 en 下出 5 行（I2-6） |
| 5 | `node E:\Temp\g1v2-pm-check\settings.cjs <mode>`（仓外脚本：隔离家目录 + `listen(0)` 的现行服务，六个模式各起一个进程） | 全新家目录：`GET /api/settings` 200，`settings` 里没有 `moduleLayout`，settings.json 不存在（GET 不落盘）；`PUT {moduleLayout:"list"}` → 400「需要至少一项设置键（engineRoot/defaultParentDir/theme/onboarded/lang）」（新客户端连老服务的真实表现）；`PUT {}` → 400；`PUT {theme:"pink"}` → 400「theme 须为 …」；settings.json 为 `{"moduleLayout":"grid","theme":"x"}` → `theme` 回 `dark`；不是 JSON → 整份缺省 |
| 6 | `node E:\Temp\g1v2-pm-check\css-probe.cjs`（仓外脚本：把 `styles.css:1-25`、`:137-145`、`:583-584` 的原文与 §7.6 的写法放进同一页，无头 Edge 读计算值） | 定稿写法：未选中钮 `opacity 0.6`、选中钮 `opacity 0.6`（字色 / 描边已是强调色）；`button.mod-switch-btn { opacity: 1 }` → 1；`.mod-switch .mod-switch-btn { opacity: 1 }` → 1。顺带核了 WV-02 的前提：1000px 宽的 `auto-fill` 网格里放 1 张卡，轨道 328px × 3、卡宽 328px，没有被拉满 |
| 7 | `node E:\Temp\g1v2-pm-check\cdp-probe.cjs`（仓外脚本：隔离家目录 + `listen(0)` 的现行服务 + 无头 Edge 临时 profile，端口 4323，不是 47730） | 定稿 §1.2 的两条 v1.4 机制成立：请求阶段拦 `PUT /api/settings` → 页面拿到 `500 {"ok":false,"error":"probe-rejected"}`，同一次启用期间 GET 照常 200，`Fetch.disable` 后真实 PUT 回 400；`Emulation.setDeviceMetricsOverride` 宽 700 → `innerWidth 700`、`matchMedia('(max-width: 720px)').matches` 为真，721 → 假，清除后 1414；`--window-size=1440,900` 的 `innerWidth` 是 1414（与 `:129`、`:1599` 一致）。两个进程都按 PID 收尾，无残留 |
| 8 | node 读 PRI 与包元数据（`E:\Temp\g1v2-pm-check\g1v2-pri.cjs` + 内联脚本） | 定稿用到的 12 个键在 `Microsoft.UI.Xaml.Controls.pri` 全部命中（`SystemFillColorAttentionBackgroundBrush`、`AccentTextFillColorPrimaryBrush`、`AccentFillColorDefaultBrush`、`SystemFillColorSuccessBrush`、`ControlStrongStrokeColorDefaultBrush`、`CardBackgroundFillColorSecondaryBrush`、`CardBackgroundFillColorDefaultBrush`、`CardStrokeColorDefaultBrush`、`OverlayCornerRadius`、`SubtleFillColorSecondaryBrush`、`TextFillColorSecondaryBrush`、`SymbolThemeFontFamily`），对照组 `CardBackgroundFillColorTertiaryBrush` 未命中；`AccentTextFillColorPrimaryBrush` 本仓已用 5 处；元数据与 FlaUI 文档的五个成员都在（§3 第 2 行） |
| 9 | `node E:\Temp\g1v2-pm-check\keys.cjs`、`vue-compile.cjs`（仓外脚本） | 24 键表：占位符集合 zh = en、en 无 CJK / 全角标点、不命中术语锁定、24 个 zh / en 值互不重复、与既有 Vue 字典和 WinUI 串表无同键同值；Vue 规格引用的 27 个键全部有出处；两段模板编译 0 错误、两段脚本语法成立 |
| 10 | 只读核对：`00-decisions.md` 全文 1911 行；正文引用的约 200 处源码行（后端 / Vue / WinUI / 冒烟驱动 / 文档 / 候选页）逐处打开对照；占位符扫描；行数统计（WV / PM / RV / V / 文案键） | 见 §2、§3；引用出入只有 I2-5 的两处 |

**观察一条（不需要改）**：§1.2 ⑧ 与硬要求 4 说全新 profile 的页面目标「今天是 `edge://newtab/`，`about:blank` 没有出现」。我这次显式带 `about:blank` 启动参数，唯一的 page 目标就是 `about:blank`——取决于怎么起进程。定稿的要求是「按类型取那唯一的一个、导航后复核地址」，两种情况都成立；想让它确定下来，可以在硬要求里把启动地址写死。

**未执行（如实登记）**

- `cd engine/gui && npm run build`：会重写 `www-dist`，检查员只读，不跑。
- `dotnet build engine/gui-winui -c Release`：会写 bin/obj，不跑。因此 I2-7、I2-8、`ItemStatus` 经 UIA 读回、`Expander.Collapsed` 的触发时机都没有真机结论。
- `engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1`：要发布闭包与隔离实例，不属于 Gate 1，不跑；README 记的基线「237 ok / 0 FAIL」本次未复跑。
- `engine/design/engine-gui-project-modules/verify-vue.mjs`：尚不存在（按设计由实施者编写），无从跑。
- v1.3 已验证过的三种响应阶段改写（拖住 / 删键 / 回 503）、按 PID 查 `netstat` 找端口、`Browser.close` 收尾：本轮没有复跑（只复跑了 v1.4 新增的两条与窗口宽度，见命令 7）。
- 上游 `Common_themeresources_any.xaml` 的行号（`:243` / `:47` / `:273` 等）：没有重新下载；画刷键的存在性改用 PRI 扫描确认（命令 8）。

**环境**：Node v22.22.3、`C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe`、Windows 10.0.26300。`npm test` 会在系统临时目录留下 `engine-gui-home-*`（既有测试建了不删，不是本设计引入）。检查结束后 `git status` 仍只有 `M engine/INDEX.md` 与两个未跟踪的设计目录（加上本报告）；没有残留的无头 Edge 或探针进程，探针的临时目录已删。

## 7. 挑不出毛病的部分核对了什么

- **完成口径**：D-PM-2 表七行的源码行全部核对；对拍 3550 个模块 0 mismatch；五份夹具 + 单模块夹具的次序、汇总、段完成数、格类、小点数逐项等于定稿。
- **W-1 修法**：在真实加载次序下原型验证通过（en 生效、zh 不变、热切换成立）；`engine/gui/test/*.js` 里没有任何阶段标题字样，`tools/smoke-ui/Program.cs` 里也没有写死的中文阶段名——修完不会打红既有断言。
- **设置键**：现行服务的六种行为实跑（命令 5）；`readSettings()` 的归一结构（`engine.js:25-38`）与 D-PM-13 要加的两行位置（`:28-34`、`:36`）对得上；`writeSettings` 只盖传入键（`:41-48`）。
- **引用行号**：后端（`server.js` / `pipeline.js` / `engine.js` / `i18n.js` / 两份 cli 字典 / 测试文件）、Vue（`styles.css` / `DetailView` / `SettingsView` / `store.js` / `App.vue` / `api.js` / `router.js` / 各分区组件）、WinUI（`App.xaml` / `SectionBox` / `StatePanel` / `AutomationContainer` / `AdaptiveGridLayout` / `DetailSectionRegistry` / `HistorySection` / `PipelineBarSection` / `DomainsSection` / `ProjectDetailPage` / `AddProjectPage` / `SettingsPage` / `ShellViewModel` / `EngineApi` / `EngineApi.Project` / `FailureText` / `ChipElement` / `ProjectListViewModel` / `FileViewPane` / `ServerHost` / `PageBase` / `Services` / `ProjectListPage` / `MainWindow` / `StackDetailPage` / `OnboardingDialog` / `OpsSection`）、冒烟驱动 `Program.cs` 的约 40 处、`check-res-keys.mjs` 的规则行、`engine/gui-winui/README.md` 的布局约定行、文档（`01-pipeline-definition` / `02-profile-spec` / `15-design-p6` / `22-impl-p3` / engine-gui-refresh / `04-workbench` / 两份 README / `engine/INDEX.md` / `engine-rules.md`）、候选页 `mockups/index.html` 与 `01-candidates.html`——逐处打开核对，只有 I2-5 的两处有偏差。
- **冒烟驱动的组织方式**：`Row` 类（`Program.cs:1394-1415`）、`NotCovered`（`:1432`）、`--pNonly` 开关循环（`:1248-1253`）、`RunAssertions` 的 only 分发（`:391-414`）、预写设置（`:255-263`）、`P5Rows` / `P6Rows` 行表（`:5726`、`:8134-8141`）、`RunP6Segments`（`:8164-8199`）与全量跑的调用点（`:819`）、`TallWindowForL1` / `TallWindowForP5`（`:4349-4367`、`:5810-5825`）、`TryScrollIntoView`（`:4646-4650`）、`Expand` / `Collapse`（`:1837-1847`）、`MsgAfter`（`:1969`）、引擎不可用四步（`:3089-3100`、`:3905-3921`）、泄漏豁免表（`:8958-8993`）都对得上；驱动里没有既有的 `PM-` 行，`engine/gui-winui` 源码里没有任何 `Modules*` 标识，无冲突。PM 行用到的 AutomationId（`OpsDoctorBtn` / `DetailNoteBtn` / `DetailNoteBox` / `DetailNoteSaveBtn` / `DetailBackLink` / `DetailNavPills` / `DetailStateText` / `DetailStateSubText` / `SettingsLangEnBtn` / `PipelineNoIndexText` / `PipelineBar`）在 XAML 里都有。
- **串表规则**：`KEY_PREFIX` 确实没有 `Modules`（`:305`）、`PageSettings` 在表里；R3 / R4 / R5 / R6 / R7 / R8 / R9 / R14 的行号与定稿的读法一致；`Pipeline.StageTip` 两种语言都是 `{n1} · {n2}`；`Pipeline.BadYaml` / `NoIndex` 的 zh 值与 Vue 字典同值；两份串表各 442 键、444 行、末行是 `}`。
- **接口兼容**：`new SettingsInfo(` 全仓两处、`new PipelineResult(` 零处（grep）；老服务对未知键回 400（实跑）。
- **文案**：24 行逐行脚本核对（命令 9）；`gui.settings.themeDarkDefault`「深色（默认）」的既有写法与「进度卡片（默认）」一致。
- **门禁命令**：`npm test` / `npm run build`（`package.json:17-18`）、`check-res-keys.mjs`、`dotnet build … -c Release`（`engine/gui-winui/README.md:112`）、`smoke.ps1` / `smoke-ui.ps1` 的端口 / 探测 / Mutex（`smoke-ui.ps1:10`、`:30-36`、`:53`；`smoke.ps1:19-20`、`:56-62`）都真实存在且与定稿一致；新 XAML / .cs 走 csproj 默认通配（无显式 `Page Include` / `Compile Include`）。
- **文档纪律**：定稿文首有文件级 📎 声明；§4 有 DR-03 的文档同步清单（`:1867-1873`）；没有发现凭据或生产地址（端口与本地路径不是敏感信息）。

## 8. 汇总

- 通过：G1-01 ~ G1-07、G1-09 ~ G1-11（10 项，其中 6 项附注或附建议项）
- 不适用：G1-08（1 项，已说明）
- WARN：W2-1、W2-2、W2-3（3 条，都需要用户确认一个修法或口径）
- 提示：I2-1 ~ I2-12（12 条，其中 2 条要真机才能定）
- 上一轮七条发现：全部并入
- CRITICAL 违规：0
- **判定：WARN**——按用户既定策略，暂停等用户确认后再进入实现
