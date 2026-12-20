# engine-gui 项目开源标记与开源架子孵化 — 00 决策记录

> 📎 **全文级参考示例（demo）声明**：本文是 `engine/design/` 下的设计过程记录。文中出现的项目名、文件夹路径、技术栈名、版权人、仓库地址等一律是中性示例或占位符（`<…>`、`{{…}}`），只帮助理解，不是真实配置，也不参与执行。

| 属性 | 值 |
|------|-----|
| 版本 | v1.2 |
| 日期 | 2026-12-20 |
| 模块 | engine-gui-project-opensource（增量轮，短决策轨） |
| 形态 | 短决策文档（单特性增量，冷启动）；每条决策 = 决策 + 理由 + 备选 + 影响面 |
| 输入源 | 用户需求原文 + 2026-12-19 入口选择题定案（六条）+ 入口默认假设（六条）+ Gate 1 报告（同目录 `01-gate1-report.md`，判定 WARN）与用户看过报告后的修订指示 + 换人复核记录（同目录 `01-gate1-recheck.md`，判定 WARN）+ v2 交付后的现行代码实读（行号见 §0.5） |
| 修订状态 | v1.1 已按 Gate 1 的 8 条 WARN 与 7 条提示逐条修订（回应见 §4.2）；用户另拍板「文档树这一轮顺手修」，落为 D-OS-31。v1.2 并入换人复核遗留的 R-1~R-5，并按 v2 交付后的代码重核全文引用（§4.4）；不含代码改动 |
| 决策人 | 引擎维护者（定案见 §0.1）；定案没写到的细节由设计执行者按本文定，拿不准的列在 §3 并给默认选择 |
| 排期 | 第一段只出本文件；实现排在「项目功能模块列表」第二段 v2（模块 engine-gui-project-modules）交付并验收之后，且不与 v2 同时进行。v2 已交付并提交（2026-12-20，`6a213a2`），本版行号已按 v2 交付后的代码复核，实现段可以开始 |
| 门控 | Gate 判 WARN 也暂停，等用户确认后再往下走 |

## 0. 定案、范围与考古结论

### 0.1 用户定案（2026-12-19 入口选择题，逐条照录要点）

1. **判定方式**：自动识别 + 可手动改。默认看项目根目录有没有开源许可证文件（`LICENSE` / `LICENSE.md` / `LICENSE.txt` 等），或 `package.json` 的 license 字段不是 `UNLICENSED` / private；识别不准时可在客户端手动标「开源」或「不开源」，手动值优先。已登记的项目不用逐个处理。
2. **显示位置**：项目列表卡上的小标签（与 doctor、激活、技术栈标签并列）+ 项目详情页头；两端客户端都做。
3. **添加已有项目**：手动添加表单加一个「这是开源项目」可选开关，默认按识别结果预勾，可改可不管。
4. **孵化向导**：加开源开关（默认不勾）；打开后多一步选许可证（MIT / Apache-2.0，默认 MIT），版权人默认取本机 git 配置的用户名、可改；标成开源时生成开源架子——`LICENSE`（按所选许可证与版权人）、`CONTRIBUTING.md`（中性模板：怎么提问题、怎么提 PR）、`README.md`（项目名、一句话简介、顶部 License 徽章）、`RELEASING.md`（发版规则草稿）。不生成 `.gitignore`。
5. **排期**：工作流模式；本轮是第一段（设计决策 + Gate 1）。
6. **门控**：Gate 判 WARN 也暂停等用户确认。

### 0.2 入口默认假设的复核结果

| 入口假设 | 复核 | 说明 |
|---------|------|------|
| 识别不到开源信号且没有手动标注 → 视为不开源，不显示标记 | 成立，照用 | 见 D-OS-1、D-OS-4 |
| 登记表「仅存路径与备注，不是第二事实源」，自动识别符合；手动标注属登记表里的用户元数据 | 成立，照用 | `engine/gui/lib/registry.js:2-3` 的原注释；手动标注与备注同类，存法见 D-OS-3 |
| 手动改的入口由设计定 | 已定 | 详情页头，与「备注」「修改路径」并列（D-OS-20、D-OS-23） |
| 向导孵化的开源项目：登记时带手动标注「开源」 | **不成立，给替代** | 向导已经生成了 `LICENSE`，自动识别必然命中；再写手动标注等于让登记表当第二事实源，用户日后删掉 `LICENSE` 改闭源时标签会失真。替代：向导登记不带手动标注，靠自动识别（D-OS-10） |
| 新规则 ER-04 / ER-05 / DR-02 / DR-03 | 成立，已纳入 | 文案逐字定稿（D-OS-16、D-OS-21）；模板占位符与零敏感信息（D-OS-11~15）；开源架子对应 DR-02 三项（D-OS-15）；文档同步清单（D-OS-29） |
| 与第二段 v2 的关系 | 成立，已写明 | 本设计按当前代码写、行号以实读为准；v2 已交付并提交，v1.2 已按 v2 交付后的代码逐条复核行号并写明 v2 带来的结构变化（§4.4、D-OS-30 风险表） |
| Gate 1 的 W-1、W-2：识别规则把闭源字样当开源信号、带 BOM 的 `package.json` 漏判 | 采纳，已改（用户修订指示） | D-OS-2 第 1、3 条与去 BOM；BT-OS-05、07、24~28 |
| Gate 1 的 W-4：项目自己的 README 挂在「引擎手册」一节，另两份不进文档树 | 采纳，升格为决策（用户拍板「文档树这一轮顺手修」） | D-OS-11 末句改对；新增 D-OS-31。这是改现有行为，所有项目都受影响，已记进风险表与更新记录 |
| Gate 1 的其余 WARN（W-3、W-5~W-8）与提示（I-1~I-7） | 全部采纳 | 落点见 §4.2 |

### 0.3 与任务书说法不一致的四处事实

1. **改绑没有 PUT 路由**：改绑走的是 `PATCH /api/projects/:id` 带 `{root}`（`engine/gui/server.js:293-314`），和改备注共用一条路由。本模块的手动标注也沿这条路由扩键，不另开。
2. **孵化向导的 WinUI 控件不是 `StackWizardDialog`**：`Views/StackWizardDialog.xaml` 是新建技术栈的对话框（`engine/gui-winui/README.md:99`）；孵化向导是页内三步控件 `Views/Controls/IncubateWizard.xaml(.cs)`（README.md:101-102）+ `ViewModels/IncubateWizardViewModel.cs`（README.md:63）。本模块改后者。
3. **服务端的用户可见短句不在 `engine/gui` 里**：`server.js` 经 `../cli/lib/i18n` 取串（`engine/gui/server.js:20`），字典在 `engine/cli/lib/lang/zh-CN.js` 与 `en.js`，两语言键集相等由 `engine/cli/test/i18n.test.js:20-29` 守着。新增的 400 短句要写进这两个文件（D-OS-16）。
4. **WinUI 串表的值受 Vue 字典约束**：`engine/gui-winui/tools/check-res-keys.mjs` 的 R5/R6 规定串表每个键的 zh 值必须能在 `engine/gui/src/lang/zh-CN.mjs` 的值集合里找到、en 值必须等于「zh 同值的那个 Vue 键」的 en 值（脚本 114-232 行）。所以新文案必须先进 Vue 字典，串表再逐字照抄——这是「串表值逐字等于 Vue 字典」的由来。

### 0.4 场景清单

只有一种角色：工作台使用者（本机单人工具）。

| 编号 | 场景 | 期望结果 |
|------|------|---------|
| S-OS-1 | 已登记项目的根目录有许可证文件 | 列表卡与详情页头显示「开源」标签，悬停说明依据 |
| S-OS-2 | 已登记项目没有许可证文件，但 `package.json` 写了开源许可证 | 同上，悬停说明依据是 `package.json` |
| S-OS-3 | 已登记项目两种信号都没有 | 不显示标签 |
| S-OS-4 | 自动识别不准（误判开源或漏判） | 详情页头手动标注，手动值优先；可改回自动识别 |
| S-OS-5 | 添加已有项目 | 表单开关按识别结果预勾；不改就一直按自动识别；改了存成手动标注 |
| S-OS-6 | 孵化开源项目 | 多一步选许可证；新仓带四份开源文件；登记后标签自动出现 |
| S-OS-7 | 孵化非开源项目 | 与现状完全一致，不生成开源文件 |
| S-OS-8 | 老登记表文件、老客户端 | 没有新字段就是自动识别；总览行只增不改，老消费者不受影响 |
| S-OS-9 | 项目目录不可读 | 不显示标签，不报错 |
| S-OS-10 | `package.json` 的 `license` 写的是闭源字样（如 `Proprietary`）；或 `package.json` 带 UTF-8 BOM | 闭源字样：不显示标签，盖过根目录的许可证文件；带 BOM：照常识别 |
| S-OS-11 | 孵化出的开源项目，在详情页「文档」里找自己的说明文件 | README、CLAUDE、CONTRIBUTING、RELEASING 都在第一节「项目文档（根目录）」下 |
| S-OS-12 | 任何已登记项目打开详情页「文档」 | 有 `engine/` 手册的项目：「引擎手册（engine/）」一节只剩 `engine/` 下的文件，仓根约定文档进第一节「项目文档（根目录）」；没有 `engine/` 手册、只有仓根文档的项目仍是一节，标题改成「项目文档（根目录）」——行为变化，不限于开源项目（D-OS-31） |

### 0.5 考古结论（按当前代码，引用带行号）

**后端**

- 登记表 `engine/gui/lib/registry.js`：文件在 `~/.ai-project-engine/projects.json`（:10-11）；条目只有 `id / root / note / addedAt` 四个字段（:47）；保存时写 `{ version: 1, ...state }`，先写临时文件再改名（:26-31）；重复登记同一 root 幂等，只在新请求带了备注时覆盖备注（:38-51）；改绑只换 root，`id / note / addedAt` 不动（:73-82）。文件头注释写明原则「仅存路径与备注；项目仓内的一切状态都由 lib 实时读取，注册表不是第二事实源」（:2-3）。
- 孵化骨架 `engine/gui/lib/scaffold.js`：`scaffoldProject(target, { name, title, stacks, idea })`（:107）要求目标是空目录或不存在（:29-34）；所有文件经内部函数 `w(rel, content)` 落盘，`w` 做根边界断言并把相对路径记进返回的 `files` 数组（:117-125、:148）；`gitInit` 在目标没有 `.git` 且 git 可用时执行 `git init`，失败不阻塞（:152-158）。目前不生成任何开源文件，也不生成 `.gitignore`。
- 服务端 `engine/gui/server.js`：`POST /api/projects` 只收 `root` 与 `note`，路径必须过 `validateRoot`（有 `.claude/` 或 `profiles/`，`engine/cli/lib/core.js:37`）（:277-288）；`PATCH /api/projects/:id` 收 `note` 与 `root`，两者都没有就回 400「需要 note 或 root 至少一项」（:293-314）；`GET /api/overview` 每行是 `{ id, root, note, engineVersion, engineVersionSource, active, stacks, doctor }`，读不到的项目只回 `{ id, root, note, error }`（:345-367）；`GET /api/engine/catalog` 回 `{ ok, engine, stacks, templates }`（:503-517）；`POST /api/projects/wizard` 的顺序是校验 → 骨架 → git → 激活 → 注册 → 记史，错误码用 `E-WIZ-1` 到 `E-WIZ-4`（:520-574）；请求体只在 POST / PATCH / PUT 时读（:725）。
- 现有测试：`engine/gui/test/gui.test.js` 覆盖登记、总览、改备注、改绑（:40-129、:192-204）；`engine/gui/test/improvements.test.js` 覆盖骨架单测与向导全链路，错误分支按「返回短句里含 `E-WIZ-n`」断言（:41-60、:132-172）。
- 文档域 `engine/gui/lib/docs.js`：`docTree`（:61-90）把仓根的 `README.md`、`CLAUDE.md` 点名并进「引擎手册（engine/）」一节（:69-76；标题键 `srv.docs.engineManual`，zh「引擎手册（engine/）」/ en「Engine manual (engine/)」，`engine/cli/lib/lang/zh-CN.js:326`、`en.js:326`）；`collectMd`（:21-32）只递归 `engine/` 与链内 profile 目录，仓根其它 `.md` 不进树；搜索 `searchDocs`（:180-205）的仓根清单是同样两个名字（:185-187）；编辑白名单 `EDIT_PREFIXES / EDIT_EXACT`（:93-96）只放行 `CLAUDE.md`。两端都按服务端给的节标题逐行渲染：Vue `engine/gui/src/components/DocsSection.vue:245-249`，WinUI `ViewModels/DocsSectionViewModel.cs:82-111`。去 BOM 的先例在 `engine/cli/lib/core.js:649`（读 INDEX 时先 `replace(/^\uFEFF/, '')`）。

**Vue 客户端（`engine/gui/src`）**

- 列表卡 `views/ListView.vue`：芯片行依次是 doctor 判定、激活态、技术栈（:114-122）；文件头注释写明「操作全部在详情页」（:2）。
- 详情页头 `views/DetailView.vue`：同一组芯片（:121-135）；工具钮是「备注」「修改路径」（:136-140；版本落后时还有一枚条件出现的「重新激活」钮，:139），内联面板（:141-150）；保存后重拉总览（:70-79）。
- 添加页 `views/AddView.vue`：手动表单只有路径和备注两项，提交 `{ root, note }`（:25-39、:79-98）。手动表单的字段标签、按钮与提示仍是硬编码中文（模式切换卡已走字典）。
- 向导 `components/WizardSteps.vue`：三步，步号是写死的 1 / 2 / 3（:16-30、:131-203）；提交六个字段（:108-115）；成功提示分两个分支——激活被门禁拒绝用 `gui.wiz.createdRefused`，否则 `gui.wiz.created`（:117-119）；预览是键值表（:187-195）。挂载时取一次 `GET /api/engine/catalog`（:36-40）。
- 页面标题：浏览器形态下 `isTauri` 为假（`src/native.js:5`），`syncTitle` 直接返回（`src/App.vue:42-43`），`document.title` 就是 `engine/gui/index.html:7` 的静态串「engine 工作台 — 跨项目 profile 管理」；`gui.app.title` 是「engine 工作台」（`lang/zh-CN.mjs:374`）。
- 字典 `lang/zh-CN.mjs` 与 `lang/en.mjs`：两语言键集必须相等、en 不得含中文、代码里每个 `t('键')` 都要在字典里，由 `engine/gui/test/i18n.test.mjs:18-45` 强制。
- 样式 `styles.css`：芯片类 `.chip` 与 `.chip.ok / .warn / .fail / .plain`（:191-200）；内联面板 `.note-edit`（:205-211）；单选与复选行 `.radio-item, .check-item`（:293-294）；步骤条 `.wizard-steps`（:354-356）；预览键值表 `.rp-kv`（:250-254）。

**WinUI 客户端（`engine/gui-winui`）**

- 列表卡 `Views/ProjectListPage.xaml:242-325`，芯片行是 `ItemsRepeater` + `WrapLayout`（:275-284）；芯片由 `ViewModels/ProjectListViewModel.cs` 的 `ProjectRowProjection.BuildChips` 组装，列表卡与详情页头共用（:72-109）；每枚芯片是 `ChipVm(文本, 边框样式键, 文字样式键, 提示)`（:17-37）。
- 详情页头 `Views/ProjectDetailPage.xaml`：芯片行 `DetailChips`（:126-141）；工具钮 `DetailTools`（:153-179）；备注面板 `DetailNoteEdit` 用列定义限宽 760（:182-209）；写操作统一返回 `HeadOutcome`（`ViewModels/ProjectDetailViewModel.cs:21-24`），进行中时工具钮一并禁用（:120）。
- 添加页 `Views/AddProjectPage.xaml:116-171`、`AddProjectPage.xaml.cs:191-219`：手动表单提交 `Api.AddProjectAsync(root, note)`（:204）。
- 孵化向导 `Views/Controls/IncubateWizard.xaml`：三枚步骤胶囊 `AddWizStep1/2/3`（:39-51）、三个面板（:54-222）、错误条 `AddWizErrBar`（:225-231）、页脚 `AddWizPrevBtn / AddWizNextBtn`（:234-251）；步进逻辑在 `IncubateWizard.xaml.cs:133-205`，预览行在 `IncubateWizardViewModel.cs:106-121`，创建成功的消息在 `IncubateWizardViewModel.cs:155`（同样分拒绝 / 成功两个分支，用串表键 `AddWiz.CreatedRefused` / `AddWiz.Created`）。
- 类型与接口 `Infrastructure/EngineApi.cs`：`ProjectEntry(Id, Root, Note)`（:53）、`ProjectOverviewRow`（:56-68）、`AddProjectAsync`（:117-122）、`GetOverviewAsync`（:132-136）；`EngineApi.Project.cs:78-92` 是改备注 / 改绑；`EngineApi.Stacks.cs` 是引擎目录（:52、:86-93）与向导（:56、:106-124）。文件头写明冻结规则「后来者只加不改」（`EngineApi.Project.cs:1-3`）。
- 串表校验 `tools/check-res-keys.mjs` 头注 14 条规则（:1-18）：其中 R4 en 不得含中文与全角标点（:94-100）、R3 占位符只能是 `{nN}` 且从 1 连续（:75-91）、R8 零死键（:321-330）、R9 代码里不得出现中文字面量（:332-346）、R14 en 术语锁定（:348-368）。
- 冒烟 `tools/smoke-ui/Program.cs`：头注是断言面的单一事实源（:1-195），每行一个 `[ok]` / `[FAIL]`（:223-224），行用 `Check(id, 说明, 条件, 失败详情)`（:1448）；各期有自己的 `--p3only / --p4only / --p5only / --p6only / --pmonly` 反向验证开关（头注 :75、:100、:103、:143、:173）；en 泄漏扫描豁免的数据元素列在 `LeakDataIds`（:9034-9067，说明注释 :9032-9033）。其中 P3-02 断言文档树「节标题恰好 2 个、第一个 = 回读 `sections[0].title`」（:3423-3435）；PM 段（v2 新增的第七期）在同一文件、行表 `PMRows`（:9199）。与 D-OS-31 有关。
- 布局约定与冒烟边界在 `engine/gui-winui/README.md`：「布局约定」（:153-201）、「冒烟断言的边界」（:203-230）。

**规则与门禁**

- 根 `.gitignore:12-13` 忽略 `engine/design/*/verify-shots/`（主会话 2026-12-19 加的）：走查截图不入库。
- `.claude/rules/engine-rules.md`：ER-01 / ER-02（:23-24）、ER-04 人话文案（:26）、ER-05 敏感信息零入库（:27）、Gate 1 编号 G1-01~G1-11（:34-44）、WARN 也要用户确认（:59）、DR-01~DR-04（:64-67）。
- 设计侧预检用 S1~S8（`.claude/skills/design/SKILL.md:151-177`）；PageSpec 的九个章节是模块元信息、Action 定义、字典键、列表页、表单页、详情页、路由、全局一致性、变更记录（`.claude/skills/design/d4-interaction.md:216-231`）。
- C-09 纯净性扫描：`engine/` 与 `.claude/` 下的文本文件逐行找 profile 专名；文件头 40 行内含「📎 … 全文级 … 参考示例/参考实现」声明则整文件放行（`engine/cli/lib/core.js:607-642`）。本文档头部已带声明。

## 1. 决策

### D-OS-1 判定总则：自动识别 + 手动覆盖，手动优先，没信号不显示

- **决策**：每个登记项目的开源状态按「手动标注 → 自动识别 → 无信号」三级求值。有手动标注就用手动值；没有就按自动识别；两者都没有视为不开源，界面上不显示任何标签。
- **理由**：用户定案第 1 条；登记表不做第二事实源（`engine/gui/lib/registry.js:2-3`），自动识别每次请求实时读盘，项目仓里的 `LICENSE` 文件后加后删都会即时反映，已登记的项目不用逐个处理。
- **备选**：① 只做自动识别、不做手动标注——识别不准时用户无处可改，否决；② 只存手动标注——每个已登记项目都要手工标一遍，违背定案。
- **影响面**：`engine/gui/lib/opensource.js`（新）、`registry.js`、`server.js` 的总览行、两端列表卡与详情页头。

### D-OS-2 自动识别细则

- **决策**：新模块 `engine/gui/lib/opensource.js` 导出纯函数 `detectOpenSource(absRoot)`，返回 `{ isOpen, source, detail }`，永不抛错。求值顺序与规则如下表。

| 序 | 检查 | 命中条件 | 结果 |
|----|------|---------|------|
| 1 | `package.json` 明确声明闭源 | 根目录 `package.json` 可解析，且 `license` 去首尾空白、转大写后**等于闭源词表里的一个词**：`UNLICENSED`、`NONE`、`PROPRIETARY`、`COMMERCIAL`、`CLOSED`、`ALL RIGHTS RESERVED` | `isOpen: false`，`source: null`，`detail: null`（闭源声明盖过许可证文件） |
| 2 | 根目录有许可证文件（第 1 条没命中才看） | 根目录下有**常规文件**（不是目录）、大小大于 0 字节，文件名转小写后等于「词干 + 扩展名」组合之一。词干：`license`、`licence`、`copying`；扩展名：无、`.md`、`.markdown`、`.txt`、`.rst` | `isOpen: true`，`source: 'license-file'`，`detail` = 磁盘上的真实文件名 |
| 3 | `package.json` 写了开源许可证 | `license` 去首尾空白后非空，不是闭源词（第 1 条已排除），转大写后不以 `SEE LICENSE IN` 开头 | `isOpen: true`，`source: 'package-json'`，`detail` = `license` 原值（不改大小写） |
| 4 | 其余情况 | 许可证文件与 `license` 都没有；或 `license` 缺失、空串、纯空白、不是字符串、转大写后以 `SEE LICENSE IN` 开头（不区分大小写）；或 `package.json` 不存在、解析失败、不是对象、超过 1 MB | `isOpen: false`，`source: null`，`detail: null` |

- **闭源词表**：一张常量表，六个词；比较前统一去首尾空白并转大写，所以 `" proprietary "`、`"none"` 都算。Gate 1 报告（W-1）引的 npm 文档口径是：`license` 字段填 SPDX 表达式，不授权写 `UNLICENSED`，自定义许可证写 `SEE LICENSE IN <文件名>`——`Proprietary`、`Commercial` 这类值不是 SPDX 表达式，本身不构成开源证据，却被 v1.0 的第 3 条当成开源信号，与本节自己立的「宁可漏标不可错标」相反；按用户修订指示改成闭源词表。表外的写法（如 `Custom`、`EULA`）仍按第 3 条判开源，靠悬停说明与手动标注纠正（D-OS-30）。
- **闭源声明与无信号同形**：两者都是 `isOpen: false`、`source: null`，差别只在「有没有盖过许可证文件」；详情页头的说明行对两者显示同一句。不另加「已声明闭源」的状态与文案（用户修订指示：W-1 只改判定，界面不变；见 §3 Q9）。
- **`SEE LICENSE IN` 比较不区分大小写**：第 3、4 条先对 `license` 去首尾空白再转大写，`SEE LICENSE IN LICENSE.md` 与 `see license in license.md` 同样按第 4 条处理（无信号），不算开源信号。
- **去 BOM**：读到的 `package.json` 文本先去掉开头的 U+FEFF 再 `JSON.parse`（仓内先例 `engine/cli/lib/core.js:649`）。Windows 上用 PowerShell 或部分编辑器写出的 JSON 常带 BOM（`engine/gui-winui/README.md:222-224` 记过 BOM 把设置文件写坏的事），不去掉就解析失败、被当成无信号而漏判（Gate 1 的 W-2）。
- **大小写**：只看文件名小写形式，`LICENSE`、`License.md`、`license.txt`、`LICENCE`、`COPYING` 都算；`detail` 返回磁盘上的原名。同一词干有多个扩展名时按「无扩展名 → `.md` → `.markdown` → `.txt` → `.rst`」、词干按「`license` → `licence` → `copying`」的固定次序取第一个，保证结果不随目录读取顺序变。
- **只看根目录**：不递归、不看 `docs/`、`src/`、`LICENSES/` 等子目录。
- **`private: true` 不读**：它只说明「不发布到 npm」，不是许可证声明，本规则完全不读这个键。应用型开源项目（前端工程、桌面应用）普遍写 `private: true` 防止误发，同时带着开源的 `license`；按字面把 `private` 当闭源会让这类项目全部不显示开源标签（§3 Q1）。
- **不读许可证正文**：只看文件名与大小。
- **已知误报**：`npm init` 默认会写入 `"license": "ISC"`，这类项目没有许可证文件也会被识别为开源。靠手动标「不开源」纠正；标签的悬停说明会写明依据来自 `package.json`，用户一眼能看出是不是自己主动选的。
- **已知漏判**（如实登记，靠手动标注兜底）：带后缀的双许可文件名（`LICENSE-MIT`、`LICENSE-APACHE`）、名为 `UNLICENSE` 的文件、旧式 `licenses` 数组、对象形的 `license`（如 `{ "type": "MIT" }`）都不命中；子目录与 `LICENSES/` 目录不查。
- **理由**：规则短、能解释、能测。标「开源」是对外承诺，闭源声明优先、没信号不标，宁可漏标不可错标。不读正文是因为正文嗅探规则没法向用户解释，还容易误伤（有的开源许可证法律文本里也带「保留所有权利」字样）；识别错了有手动标注兜底。
- **备选**：① 读许可证正文找「保留所有权利」「专有」等闭源特征——否决，理由见上；② 第 3 条改成「长得像 SPDX 表达式才算信号」——要引入一整套表达式语法判断，不如一张六个词的表好解释好测，列入不做的事；③ `private: true` 一律判不开源——列在 §3 待定事项 Q1；④ 许可证件名清单加 `COPYING.LESSER`、`COPYING3`——否决，本轮清单够用，后续增量再加。
- **影响面**：总览行、识别端点（D-OS-7）、添加表单预勾。总览每个项目多一次目录读取、至多一次 `package.json` 读取，开销可忽略。

### D-OS-3 手动标注存登记表条目的可选字段 `openSource`

- **决策**：登记表条目新增可选布尔字段 `openSource`。`true` = 手动标开源，`false` = 手动标不开源，**没有这个键 = 未手动标注**（走自动识别）。清除标注时把这个键从条目上删掉，不留 `null`。
- **理由**：手动标注是用户的覆盖声明，和备注同属登记表里的用户元数据；自动识别仍是唯一的事实读取方，登记表只多存一个用户声明，不违反「不是第二事实源」。
- **老登记表文件**：没有这个字段就是自动识别，不迁移、不改写文件；只有用户真的改了标注才写入这个键。保存仍是先写临时文件再改名（`engine/gui/lib/registry.js:26-31`），`version` 保持 `1`（可选字段，老客户端读到新文件只是忽略这个键）。登记表整份读入再整份写回，条目上的其它键原样保留；改绑路径后手动标注跟着条目走（与备注一致，`registry.js:71-82`）。
- **新增函数**：`registry.updateOpenSource(id, value)`，与 `updateNote`（`registry.js:62-69`）同构：条目不存在返回 `null`；`value` 是 `null` 就删键，是布尔就赋值。`add(absRoot, note, openSource)` 加第三个可选参数：新条目带了就写入；已存在的条目只在新请求真的带了布尔时覆盖（与备注的「带了才覆盖」同语义，`registry.js:43`）。文件头注释同步改成「仅存路径、备注与开源手动标注」。
- **备选**：① 存成三值字符串 `'auto' | 'open' | 'closed'`——多一个要解释的取值，布尔加「缺键」更直接；② 存进项目仓的 `.claude/settings.json`——那是引擎激活态文件，会被 `/profile use` 重写，不合适。
- **影响面**：`engine/gui/lib/registry.js`、`server.js` 的 `POST /api/projects` 与 `PATCH /api/projects/:id`。

### D-OS-4 展示三态与覆盖态

| 求值结果 | 列表卡 | 详情页头 | 详情页头「开源标注」钮文字 |
|---------|-------|---------|----------------------|
| 开源（自动识别命中） | 显示「开源」标签，悬停写明依据 | 同列表卡 | 开源标注 |
| 开源（手动标注） | 显示「开源」标签，悬停写明是手动标注 | 同列表卡 | 开源标注 · 手动 |
| 没信号、未手动 | 不显示 | 不显示 | 开源标注 |
| 不开源（闭源声明，`license` 是闭源词）、未手动 | 不显示 | 不显示 | 开源标注 |
| **手动标「不开源」，而自动识别为开源** | **不显示** | **不显示** | **开源标注 · 手动** |

- **决策**：不给闭源项目贴任何标签，包括手动标「不开源」盖过识别的情况。覆盖是否生效，在详情页头看两处：工具钮文字带「· 手动」，展开面板后的说明行写明「当前：手动标注为不开源，自动识别不生效」。
- **理由**：入口默认假设「不给闭源项目贴『未开源』标签」；列表卡只放有行动价值的信号。按钮文字带「手动」是为了避免一个看不见的覆盖让人疑惑「为什么这个项目不显示开源」。
- **备选**：覆盖生效时卡片显示灰色的「不开源」标签——否决，与「闭源不贴标签」的定案冲突。
- **影响面**：两端列表卡与详情页头的芯片组装（D-OS-17、D-OS-23）。

### D-OS-5 `GET /api/overview` 每行追加 `openSource` 对象（只增不改）

- **决策**：正常行追加一个字段 `openSource`，读不到的项目（错误行）追加 `openSource: null`。现有字段一个不动。
- **理由**：总览是两端列表与详情页头的唯一数据源（`engine/gui/src/store.js:108-120`、`engine/gui-winui/ViewModels/ProjectListViewModel.cs:255-269`），跟着总览走就不用新增请求。

| 字段 | 类型 | 取值 | 说明 |
|------|------|------|------|
| `openSource` | object \| null | 见下 | 错误行恒为 `null` |
| `openSource.isOpen` | boolean | `true` / `false` | 最终判定，手动优先 |
| `openSource.source` | string \| null | `manual` / `license-file` / `package-json` / `null` | 依据来源；没信号为 `null` |
| `openSource.detail` | string \| null | 文件名 / `license` 原值 / `null` | 依据的具体值；手动标注或没信号为 `null` |

示例（正常行，省略号是现有字段）：

```json
{
  "id": "a1b2c3d4e5f6",
  "root": "<项目文件夹>",
  "openSource": { "isOpen": true, "source": "license-file", "detail": "LICENSE" },
  "...": "engineVersion / engineVersionSource / active / stacks / doctor 照旧"
}
```

```json
{ "id": "fedcba987654", "root": "<项目文件夹>", "openSource": { "isOpen": false, "source": "manual", "detail": null }, "...": "照旧" }
```

- **WinUI 类型**：`ProjectOverviewRow`（`Infrastructure/EngineApi.cs:56-68`）在位置参数末尾加 `OpenSourceInfo? OpenSource = null`；新增 `public sealed record OpenSourceInfo(bool IsOpen, string? Source, string? Detail);`，放在 `EngineApi.Project.cs`。System.Text.Json 对缺键的构造参数取参数默认值，老服务端返回的行没有这个键时就是 `null`，消费端一律按可空防御（沿 `EngineApi.Project.cs:19-20` 的既有口径）。
- **Vue 取法**：`p.openSource?.isOpen`、`p.openSource?.source`、`p.openSource?.detail`。
- **备选**：另开 `GET /api/projects/:id/open-source`——多一次请求，否决。
- **影响面**：`server.js:356-363` 两处返回对象；两端 DTO。

### D-OS-6 `POST /api/projects` 收可选布尔，`PATCH /api/projects/:id` 扩 `openSource` 键

- **决策**：沿现有路由风格扩键，不新增写端点。

**`POST /api/projects`**（`engine/gui/server.js:277-288`）

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| `root` | string | 是 | 现有 |
| `note` | string | 否 | 现有 |
| `openSource` | boolean \| null | 否 | 新增。布尔 = 存成手动标注；缺省或 `null` = 不手动标注（走自动识别） |

其它类型回 400「openSource 只能是 true 或 false」。允许 `null` 是因为 WinUI 客户端序列化匿名对象时会把可空布尔写成 `null`。

```json
// 请求
{ "root": "<项目文件夹>", "note": "<备注>", "openSource": true }
// 响应 200
{ "ok": true, "project": { "id": "…", "root": "<项目文件夹>", "note": "<备注>", "addedAt": "…", "openSource": true } }
```

**`PATCH /api/projects/:id`**（`server.js:293-314`）

| 字段 | 类型 | 说明 |
|------|------|------|
| `note` | string | 现有 |
| `root` | string | 现有（改绑） |
| `openSource` | true \| false \| null | 新增。`true` / `false` = 写入手动标注；`null` = 清除手动标注，回到自动识别 |

三个键至少给一个，否则 400「需要 note、root、openSource 至少一项」；`openSource` 是别的类型回 400「openSource 只能是 true、false 或 null（null = 回到自动识别）」；项目不在登记表回 404（现有短句）。响应仍是 `{ ok: true, project: 条目 }`。

```json
// 请求：手动标为不开源
{ "openSource": false }
// 响应 200
{ "ok": true, "project": { "id": "…", "root": "<项目文件夹>", "note": "<备注>", "addedAt": "…", "openSource": false } }

// 请求：清除手动标注
{ "openSource": null }
// 响应 200（条目里不再有 openSource 键）
{ "ok": true, "project": { "id": "…", "root": "<项目文件夹>", "note": "<备注>", "addedAt": "…" } }
```

- **WinUI**：新重载 `AddProjectAsync(string root, string note, bool? openSource, CancellationToken ct = default)`（原重载 `AddProjectAsync(string root, string note = "", CancellationToken ct = default)` 不动，`AddProjectPage.xaml.cs:204` 与 `StackDetailPage.xaml.cs:503` 的现有调用点不改）；新方法 `PatchProjectOpenSourceAsync(string id, bool? value, CancellationToken ct = default)`，内部走既有的 `PatchProjectAsync(id, new { openSource = value })`（`EngineApi.Project.cs:87-92`）；`ProjectEntry` 加 `bool? OpenSource = null`。
- **Vue**：`api('POST', '/api/projects', { root, note, ...(改过开关 ? { openSource: 勾选状态 } : {}) })`；`api('PATCH', '/api/projects/<id>', { openSource: 值 })`，值为 `true` / `false` / `null`。
- **理由**：改备注、改绑已经是「一条 PATCH 多个可选键」，手动标注同类；`null` = 恢复默认的写法在 `PUT /api/settings` 的 `engineRoot: null` 上有先例（`server.js:373-387`）。
- **备选**：新开 `PUT /api/projects/:id/open-source`——多一条路由，且与改备注不对称，否决。
- **影响面**：`server.js` 两条路由、`registry.js`、两端 API 封装。改开源标注**不记入操作历史**（历史只记六个写动作，`engine/gui/lib/history.js:14`，改备注同样不入史）。

### D-OS-7 识别端点 `GET /api/projects/detect-open-source?root=…`

- **决策**：给还没登记的路径做识别，供添加表单预勾。只读、不要求路径是引擎仓。

| 项 | 内容 |
|----|------|
| 方法与路径 | `GET /api/projects/detect-open-source`（挂在 `/api/projects/` 下的集合级动作，与 `/api/projects/wizard` 同风格；现有 `:id` 路由只认十六进制串，`server.js:289`、`:293`，不冲突） |
| 查询参数 | `root`（必填，待识别的文件夹路径；服务端会归一，见下） |
| 成功 | `200 { ok: true, openSource: { isOpen, source, detail } }`，形状同 D-OS-5；路径不存在也回 200，`openSource` 为无信号 |
| 失败 | 缺 `root`、或去首尾空白后为空 → `400 { ok: false, error: "需要 root（待识别的项目文件夹路径）" }` |

```json
// GET /api/projects/detect-open-source?root=<已编码的路径>
{ "ok": true, "openSource": { "isOpen": true, "source": "package-json", "detail": "Apache-2.0" } }

// GET /api/projects/detect-open-source（没带 root）
{ "ok": false, "error": "需要 root（待识别的项目文件夹路径）" }
```

- **读取范围**：只对这个根目录做一次目录读取、对候选许可证文件名取大小、至多读一次 `package.json`（超过 1 MB 不读）。不递归、不读别的文件、不返回任何文件内容。
- **入参归一**：服务端对 `root` 去首尾空白后 `path.resolve`，再交给识别函数——与登记同口径（`POST /api/projects` 把 `body.root` 交给 `validateRoot`，后者第一步就是 `path.resolve`，`engine/gui/server.js:282`、`engine/cli/lib/core.js:32`）。添加表单是边输入边发请求，发来的是原始输入，可能带首尾空格、正反斜杠混写（Gate 1 的 I-1）。
- **节流**：表单侧 400 毫秒防抖（D-OS-18、D-OS-24），服务端不做限流——本机单人工具，与既有端点一致。
- **WinUI**：`DetectOpenSourceAsync(string root, CancellationToken ct = default)` → `OpenSourceInfo`，路径进查询串前转义。
- **Vue**：`api('GET', '/api/projects/detect-open-source?root=' + encodeURIComponent(root))`。
- **理由**：添加表单要在提交前知道识别结果；识别函数只有一个，三个入口（总览、识别端点、测试）共用。
- **备选**：`POST` 带请求体——读操作用 GET 更直接，且与 `doc?path=`、`search?q=` 的现有写法一致（`server.js:334`、`:341`）。
- **影响面**：`server.js` 新路由一行；两端添加表单。

### D-OS-8 `POST /api/projects/wizard` 载荷新增四个字段与校验

- **决策**：全部校验放在任何落盘之前（现有顺序是校验 → 骨架 → git → 激活 → 注册，`engine/gui/server.js:520-567`），不合法就回 400 和一句直白短句，不建目录。

| 字段 | 类型 | 缺省 | 校验 |
|------|------|------|------|
| `openSource` | boolean | `false` | 存在且不是布尔 → 400「E-WIZ-5 开源开关只能是 true 或 false，收到的是：{值}」 |
| `license` | `'MIT'` \| `'Apache-2.0'` | `'MIT'` | 只在 `openSource` 为 `true` 时看。空串或 `null` 按缺省；其它值 → 400「E-WIZ-6 许可证只支持 MIT 和 Apache-2.0，收到的是：{值}」 |
| `copyrightHolder` | string | 空（空则取本机 git 用户名） | 只在 `openSource` 为 `true` 时看。不是字符串、含换行或控制字符、去首尾空白后超过 200 字 → 400「E-WIZ-8 版权人要写成一行，不超过 200 字」；去空白后为空且本机也读不到 git 用户名 → 400「E-WIZ-7 没有版权人：表单里没填，本机 git 配置里也读不到用户名——填一个再提交」 |
| `tagline` | string | 空串 | 只在 `openSource` 为 `true` 时看。不是字符串按空串；取第一行、去首尾空白、截到 120 字。不设错误分支 |

回显的「{值}」先去掉控制字符、超过 40 字截断，不让换行混进错误短句。`openSource` 不为 `true` 时忽略后三个字段，行为与现状完全一致。

- **校验的落点**：`scaffold.js` 导出纯函数 `normalizeOpenSourceRequest(body, gitName)`——`openSource` 不为 `true` 时返回 `null`；为 `true` 时返回 `{ license, copyrightHolder, tagline }`；不合法时抛出带 `code`（`E-WIZ-5` 到 `E-WIZ-8`）和 `statusCode = 400` 的错误，短句经 `t()` 生成。向导路由在骨架之前调用：表单里的版权人去空白后非空就直接传 `null`（不需要 git），为空才调 `gitUserName()` 取缺省值再传入；表单和本机都没有时函数抛 `E-WIZ-7`，路由按 400 回。这样「表单没填 + 机器也没有」的分支可以用注入的 `null` 单测，不依赖真实 git 配置。

```json
// 请求：开源，MIT，表单给了版权人
{
  "name": "<项目名>", "title": "<显示名>", "parentDir": "<父目录>",
  "idea": "<想法描述>", "note": "<备注>", "stacks": ["<技术栈名>"],
  "openSource": true, "license": "MIT", "copyrightHolder": "<版权人>", "tagline": "<一句话简介>"
}

// 响应 200：形状不变，scaffold 数组里多出四个开源文件
{
  "ok": true,
  "project": { "id": "…", "root": "<父目录>/<项目名>", "note": "<备注>", "addedAt": "…" },
  "report": null, "pipeline": { "...": "照旧" }, "git": { "initialized": true },
  "scaffold": ["...", "CLAUDE.md", "LICENSE", "CONTRIBUTING.md", "README.md", "RELEASING.md"]
}

// 响应 400（许可证不在支持范围）
{ "ok": false, "error": "E-WIZ-6 许可证只支持 MIT 和 Apache-2.0，收到的是：GPL-3.0" }
```

- **响应不加新键**：客户端知道自己发了什么，`scaffold` 数组已能看出落了哪些文件。
- **WinUI**：新重载 `RunWizardAsync(string name, string title, string parentDir, string idea, string note, IReadOnlyList<string> stacks, WizardOpenSource? openSource, CancellationToken ct = default)`；`public sealed record WizardOpenSource(bool Enabled, string License, string CopyrightHolder, string? Tagline);`。`Enabled` 为 `false` 时请求体仍只有现有六个字段；为 `true` 时追加 `openSource: true` 与三个字段（首尾空白照现有口径裁剪，`EngineApi.Stacks.cs:108-116`）。原七参重载不动。
- **Vue**：`components/WizardSteps.vue` 的 `create()` 在现有六字段上按同样规则追加。
- **理由**：错误码续用 `E-WIZ` 序列（现有到 4，`server.js` 与 `engine/cli/lib/lang/zh-CN.js:313-317`），测试与客户端都按「短句含 `E-WIZ-n`」识别；先校验后落盘，避免出现「仓建了一半因为版权人没填」的残留目录。
- **备选**：把校验放进 `scaffold.js` 抛错——向导路由的外层 catch 对没有 `statusCode` 的错误回 500（`server.js:571-573`），会让参数错误变成服务器错误，否决。
- **影响面**：`server.js` 向导路由、`scaffold.js`、两端向导。

### D-OS-9 版权人默认值：`GET /api/engine/catalog` 顶层追加 `gitUserName`

- **决策**：`scaffold.js` 新增 `gitUserName({ cwd, env, timeout } = {})`：以家目录为工作目录（缺省值）执行 `git config --get user.name`，取标准输出并去首尾空白；git 不可用、命令失败、结果为空、**超时**都返回 `null`，不抛错。超时缺省 3000 毫秒，由 `spawnSync` 的 `timeout` 选项执行——git 进程卡住时不会冻住服务线程（服务是单线程的 Node 进程，`spawnSync` 是同步调用，没有超时就会整机停等）。工作目录、环境变量与超时都可以注入，供测试模拟「没有 git」与「git 卡住」。`GET /api/engine/catalog` 的响应顶层追加 `gitUserName`（字符串或 `null`）。不做缓存（服务进程长期存活，缓存会停在旧值）。
- **理由**：两端的孵化向导挂载时本来就请求一次引擎目录（`engine/gui/src/components/WizardSteps.vue:36-40`、`ViewModels/IncubateWizardViewModel.cs` 的 `LoadCatalogAsync`），把默认值搭在这条请求上，不用多开一个端点，也只在用户打开向导时才起一次 git 进程（总览、设置这些高频接口都不碰 git）。
- **取值范围**：只读系统级与全局级配置（工作目录是家目录，不落在任何仓库里），避免把某个仓库的本地配置当成默认值。

```json
{ "ok": true, "engine": { "version": "…", "root": "<引擎根>" }, "stacks": ["..."], "templates": [], "gitUserName": "<本机 git 用户名或 null>" }
```

- **WinUI**：`EngineCatalog`（`Infrastructure/EngineApi.Stacks.cs:52`）加 `string? GitUserName = null`，构造点（`EngineApi.Stacks.cs:92`）补实参。
- **Vue**：`(await api('GET', '/api/engine/catalog')).gitUserName`。
- **隐私与测试**：git 用户名是个人信息，只写进用户自己新建的仓库；测试与示例一律用占位符，不依赖机器上真实的 git 配置（ER-05）。端到端测试里凡是要开源的请求都显式传 `copyrightHolder`；`gitUserName()` 只单测「返回字符串或 `null`、不抛、超时即返回」。走查与冒烟会读到真实用户名的两行（OSV-19、OS-22）各有留档规则，见 D-OS-27、D-OS-28。
- **备选**：服务端兜底、客户端不预填（输入框留空 + 占位符「留空用 git 用户名」）——用户看不到将要写进 `LICENSE` 的名字，不够透明，否决。
- **影响面**：`scaffold.js`、`server.js:516`、两端 DTO 与向导。

### D-OS-10 向导登记不带手动标注

- **决策**：向导生成的开源项目，登记条目里不写 `openSource`。标签靠自动识别命中根目录的 `LICENSE`。
- **理由**：见 §0.2 第 4 行。另外这样与添加表单「不改开关就一直按自动识别」的语义一致：只有用户明确表达意图时才写手动标注。
- **备选**：按入口原假设带手动标注——否决，会让登记表成为第二事实源。
- **影响面**：`server.js:566` 的 `registry.add` 调用保持两参；测试断言登记条目无 `openSource` 键且总览行 `source` 为 `license-file`。

### D-OS-11 开源架子的落点：`scaffold.js` 扩展点与三条铁律

- **决策**：`scaffold.js` 新增并导出 `scaffoldOpenSource(target, { name, title, tagline, license, copyrightHolder, year })`，返回 `{ files, skipped }`。`scaffoldProject` 的选项对象加可选的 `openSource`（没有就不生成任何开源文件），在写完 `CLAUDE.md` 之后（`engine/gui/lib/scaffold.js:147`）调用它，把生成的文件并进 `files`。
- **三条铁律**：
  1. **已有文件不覆盖**：每份文件落盘前先判断目标是否已存在，存在就跳过并记进 `skipped`。向导流程里目标必须是空目录（`scaffold.js:29-34`），这条守卫在向导里走不到，但函数本身可以被单独调用，所以做成真守卫并由单测锁定。
  2. **非开源项目不生成**：`openSource` 缺省时四份文件都不写，现有骨架测试（`engine/gui/test/improvements.test.js:41-60`）不受影响。
  3. **不生成 `.gitignore`**：用户定案；忽略规则与技术栈相关，留给项目自己定。
- **共同约定**：路径仍经 `w()` 落盘，保留根边界断言（`scaffold.js:117-125`）；文件一律 UTF-8 无 BOM、**LF** 换行——四份文件出稿后都先 `.replace(/\r\n/g, '\n')` 再写（本仓 `core.autocrlf=true` 且没有 `.gitattributes`，Windows 上检出后源码里的多行字符串是 CRLF，不归一就会写进产物，`LICENSE` 的指纹也会随检出平台变）；`year` 取创建时的本地年份。
- **变量替换只做一遍**（Gate 1 的 I-3）：四份模板里的 `{{项目名}}`、`{{一句话简介}}`、`{{年份}}`、`{{版权人}}` 用一次 `String.prototype.replace(/\{\{(项目名|一句话简介|年份|版权人)\}\}/g, 查表)` 完成，不逐个变量串行 `replace`。否则版权人或一句话简介里若恰好写着 `{{一句话简介}}` 这类字样，会被当成变量再替换一次。替换进去的值原样保留，不转义、不再扫描。
- **占位符约定**（下文四份草稿共用）：`{{…}}` 是向导生成时替换掉的变量；`<…>` 是**留在文件里给用户自己替换**的占位符（ER-05：模板里不出现真实地址、账号、版权人）。
- **模板语言**：中文，一级标题沿用本仓 `CONTRIBUTING.md`、`RELEASING.md` 的「中文 / English」双语写法；`LICENSE` 用官方英文原文。
- **理由**：`scaffold.js` 文件头自述「全部模板内置、无外部依赖」（`scaffold.js:3-6`），开源架子同属孵化骨架；单独成函数是为了能在预置了文件的目录上测「不覆盖」。
- **备选**：做成独立的 CLI 子命令「给已有项目补开源架子」——列入不做的事（D-OS-30），后续增量再做。
- **影响面**：`engine/gui/lib/scaffold.js`；`server.js:555` 传参。生成的 `README.md`、`CONTRIBUTING.md`、`RELEASING.md` 连同骨架自带的 `CLAUDE.md`，出现在工作台文档树的**第一节「项目文档（根目录）」**（D-OS-31；v1.0 写的「根级」与当时的实况不符，Gate 1 的 W-4 指出）。按现有编辑白名单（`engine/gui/lib/docs.js:93-96`）只有 `CLAUDE.md` 能就地编辑，其余三份只读——白名单本轮不动。`LICENSE` 不是 `.md`，不进文档树。

### D-OS-12 `LICENSE`：两份全文逐字定稿、来源与指纹

- **决策**：两份许可证全文在本节逐字写定，实施时原样放进 `scaffold.js`，只做下表列出的替换；生成的文件必须与「指纹」逐字节相等（由 BT-OS-35 锁定）。两段代码块各夹在一对 `<!-- LICENSE-…:BEGIN -->` / `<!-- LICENSE-…:END -->` 注释之间，取用范围以注释为界，按 LF 取（本仓 `core.autocrlf=true` 且没有 `.gitattributes`，Windows 上检出后的文本文件可能是 CRLF）。

| 许可证 | 来源（2026-12-19 实取，HTTP 200） | 替换位 | 版权人落点 |
|--------|------|------|------|
| MIT | `https://opensource.org/license/mit`：版权行是该页正文的第一行，原文 `Copyright <YEAR> <COPYRIGHT HOLDER>`；三段正文是该页正文里的三个段落，逐字照录——**页面用的是弯引号（“ ”，U+201C / U+201D），照录，不换成直引号**。首行标题 `MIT License` 沿用本仓 `LICENSE:1` 的写法（页面主标题是 `The MIT License`） | 只有版权行：`<YEAR>` → `{{年份}}`（创建时的本地年份，四位），`<COPYRIGHT HOLDER>` → `{{版权人}}`（去首尾空白）。其余逐字 | `LICENSE` 版权行 |
| Apache-2.0 | `https://www.apache.org/licenses/LICENSE-2.0.txt`（官方纯文本文件：11358 字节、202 行、LF 换行、无 CR、纯 ASCII） | **不替换任何字符**，连第 1 行的空行与各行的前导空格都照录。全文含「END OF TERMS AND CONDITIONS」（第 177 行）与附录「APPENDIX: How to apply the Apache License to your work.」（第 179 行）；附录里的 `Copyright [yyyy] [name of copyright owner]`（第 190 行）是许可证自带的填写说明，保留不改 | 许可证正文没有给项目填版权人的位置，版权人写进 `README.md` 的 License 一节（D-OS-14） |

**指纹**（UTF-8、LF、无 BOM；MIT 的年份与版权人取测试固定值 `2000` 与 `Example Holder`）

| 文件 | 行数 | 字节数 | SHA-256 |
|------|------|--------|---------|
| `LICENSE`（MIT） | 9 | 1075 | `aaa72659945b72c5bb3d7af76e7238993203a2571b3d0103243aa0218f5b3544` |
| `LICENSE`（Apache-2.0） | 202 | 11358 | `cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30` |

MIT 的三段正文不随年份、版权人变，向导端到端测试按行核对这三行的 SHA-256（第 5、7、9 行，行尾的换行不计入）：权限段 436 字节 `24c6b2aaa2406f4c41b4556aeb57fc1a5a1af1c55f78009a1231028f1ff75abb`；条件段 126 字节 `70760316a66259dc346c891a2b9645566853bbdd1020a703d49b7e9ac47f98d5`；免责段 464 字节 `db9df723ac2ae7fad0535ec879110754b8076838dc6242f6704742704df3120e`。

**MIT 全文**（9 行；文件以一个换行结束）

<!-- LICENSE-MIT:BEGIN -->
```text
MIT License

Copyright {{年份}} {{版权人}}

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the “Software”), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED “AS IS”, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```
<!-- LICENSE-MIT:END -->

**Apache-2.0 全文**（202 行；第 1 行是空行；文件以一个换行结束）

<!-- LICENSE-APACHE:BEGIN -->
```text

                                 Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

   END OF TERMS AND CONDITIONS

   APPENDIX: How to apply the Apache License to your work.

      To apply the Apache License to your work, attach the following
      boilerplate notice, with the fields enclosed by brackets "[]"
      replaced with your own identifying information. (Don't include
      the brackets!)  The text should be enclosed in the appropriate
      comment syntax for the file format. We also recommend that a
      file or class name and description of purpose be included on the
      same "printed page" as the copyright notice for easier
      identification within third-party archives.

   Copyright [yyyy] [name of copyright owner]

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
```
<!-- LICENSE-APACHE:END -->

- **落盘口径**：出稿后先 `.replace(/\r\n/g, '\n')` 再写——本仓 `core.autocrlf=true` 且没有 `.gitattributes`，Windows 上检出后源码里的多行字符串是 CRLF，不归一就会把 CRLF 写进 `LICENSE`，指纹也会随检出平台变；UTF-8 无 BOM。
- **取用前自核**：实施者以本节为底稿录入后先跑 BT-OS-35。MIT 另与来源页逐段比对一遍；Apache 另跑 `curl -sSL https://www.apache.org/licenses/LICENSE-2.0.txt | sha256sum`，应等于上表的值。来源与本节拷贝若有出入，以来源为准并回改本节。
- **理由**：许可证文本不能改写，否则不是那份许可证；只查几个片段测不出少抄一句，所以用整文件指纹锁。弯引号是来源页的原样——换成直引号同样是通行做法，但没有必要做「自作主张的改动」，列在 §3 待定事项 Q8。Apache-2.0 的版权声明按惯例放在源码头、`NOTICE` 或 `README`，本轮放 `README`。
- **备选**：① 版权行用本仓 `LICENSE` 的传统写法 `Copyright (c) <年份> <版权人>`——列在 §3 待定事项 Q3；② Apache-2.0 的 `LICENSE` 末尾追加填好的声明——那是改动许可证全文，否决。
- **不做**：不生成 `NOTICE` 文件（Apache-2.0 只要求「有则随附」，不强制创建），不做法律意见。
- **影响面**：`scaffold.js` 两段模板；BT-OS-15 / 16 的片段断言保留（失败时好定位），另加 BT-OS-35 指纹断言。

### D-OS-13 `CONTRIBUTING.md` 正文草稿（逐字定稿）

```markdown
# 参与贡献 / Contributing

不管是发现问题、补充文档还是改代码，都欢迎。动手前先读这一页，能省掉来回沟通。

## 先做两件事

- 搜一下已有的 issue 和 PR，确认没有人提过同样的事。
- 改动比较大、或者拿不准该不该改，先开一个 issue 说清楚想法，讨论定了再写代码。

## 怎么提问题（Issue）

1. 到仓库的 Issues 页新建一个问题（GitHub 上是「New issue」）。
2. 标题一句话说清现象。
3. 正文写明：
   - 你做了什么、期望看到什么、实际看到什么；
   - 用的版本（tag 或 commit）和运行环境（系统、依赖版本）；
   - 能复现的最小步骤或示例；有报错就贴完整的报错文字。
4. 贴日志和配置前先检查：密钥、令牌、账号密码、内网地址要删掉或换成占位符。

## 怎么提 PR

1. 从最新的主干切一个分支，一个 PR 只做一件事。
2. 代码、示例和配置里不要写真实的地址、账号、密码、令牌，一律用占位符。
3. 提交前跑一遍项目自己的测试和构建，确认都能过。
4. PR 描述里写清：改了什么、为什么改、怎么验证的；关联的 issue 写在描述里。
5. 等评审：有意见就按意见改，评审通过后由维护者合并。

## 沟通约定

对事不对人。讨论技术时保持尊重和耐心，不同意见摆事实、给依据。
```

- **决策**：照上面逐字生成，无变量。
- **理由**：用户定案「中性模板：怎么提问题、怎么提 PR」。两处敏感信息提醒对应 ER-05，口吻参照本仓 `CONTRIBUTING.md`。不外链行为准则文件（本仓没有生成它）。
- **备选**：加「行为准则」一节并链接 Contributor Covenant——没有配套文件，说了却做不到，否决。
- **影响面**：`scaffold.js` 模板。

### D-OS-14 `README.md` 正文草稿（逐字定稿）

MIT 版本：

```markdown
# {{项目名}}

{{一句话简介}}

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

## 获取代码

git clone <仓库地址>（仓库公开后把 `<仓库地址>` 换成实际地址）

## 参与贡献

提问题、提 PR 的流程见 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 发版

哪些改动要发版、怎么发，见 [RELEASING.md](RELEASING.md)。

## License

MIT License，全文见 [LICENSE](LICENSE)。Copyright {{年份}} {{版权人}}
```

Apache-2.0 版本只有两处不同：徽章行换成

```markdown
[![License](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)
```

License 一节换成

```markdown
Apache License 2.0，全文见 [LICENSE](LICENSE)。Copyright {{年份}} {{版权人}}
```

- **决策**：照上面逐字生成。变量来源：`{{项目名}}` = 显示名（空则项目名，`scaffold.js:115` 同口径）；`{{一句话简介}}` = 向导的「一句话简介」字段，没填就取想法描述的第一行（去首尾空白、截到 120 字），还没有就写「（待补：用一句话说明这个项目做什么）」。行结构固定：第 1 行标题、第 2 行空行、第 3 行一句话简介、第 4 行空行、第 5 行徽章——测试与走查按「标题后的第一个非空行」取简介，别按固定行号硬取（Gate 1 的 W-5(f)）。四个变量按 D-OS-11 的单遍替换代入。
- **徽章**：图片是 shields.io 的静态徽章，两个地址 2026-12-19 实测返回 200；链接指向同仓的 `LICENSE` 文件，由同一次向导生成，一定存在。写法与本仓 `README.md:5` 相同。
- **`<仓库地址>`**：向导在本地建仓、没有远端地址，这里留给用户替换，并在括号里说明怎么做。
- **不搬想法描述**：它已经落在新仓的 `profiles/<项目名>/workspace/00-architecture/idea.md`（`scaffold.js:137-138`），是设计阶段的种子，不是对外文案。
- **理由**：用户定案的三要素是项目名、一句话简介、顶部 License 徽章；另外三节把同批生成的文件串起来，对应 DR-02 的三项检查。
- **备选**：把想法描述整段放进 `README`——可能很长且是内部材料，否决。
- **影响面**：`scaffold.js` 模板；向导新增「一句话简介」字段（D-OS-19、D-OS-24）。

### D-OS-15 `RELEASING.md` 正文草稿（逐字定稿）

```markdown
# 发版规定 / Release Policy

> 这是孵化向导生成的草稿，按项目的实际情况改。核心原则：版本号和 tag 代表一次对外发布的内容。

## 一、哪些改动才发版

- 会影响使用者的：新功能、行为变化、问题修复、依赖或安装方式变化
- 可以攒着一起发，不用每提交一次就发一版

## 二、哪些改动不发版

- 只改文档、注释、测试，不影响使用者
- 纯内部重构，行为不变

## 三、版本号规则（语义化 MAJOR.MINOR.PATCH）

| 位 | 什么时候加 | 例子 |
|----|-----------|------|
| MAJOR | 有不兼容的改动，使用者升级要改自己的代码 | 删掉或改掉已有的接口 |
| MINOR | 加了向下兼容的新功能 | 新增一个命令或配置项 |
| PATCH | 向下兼容的问题修复、小改动 | 修一个报错 |

每次发版只加一位，后面的位归零。

## 四、发版前检查

1. 测试全部通过
2. 构建成功，产物能用
3. 更新记录（CHANGELOG 或 Release 说明）写清改了什么
4. README 的安装方式、功能清单、版本号和实际一致
5. 开源发布前检查齐备：LICENSE、CONTRIBUTING.md、README 顶部的 License 徽章
6. 没有把密钥、令牌、真实地址提交进仓库

## 五、发版步骤

1. 确认改动都已合进主干，工作区干净
2. 按第三节定新版本号，更新版本号文件
3. 提交并推送主干
4. 打 tag 并推送：git tag vX.Y.Z && git push origin vX.Y.Z
5. 在仓库的 Releases 页基于这个 tag 写发布说明

## 六、发版后验证

- 安装包或构建产物能下载、能安装、能启动
- 版本号显示正确
- 持续集成全部通过

## 七、发错了怎么恢复

- 还没被使用者装上：删掉 tag 和 Release，修好后重新打同一个版本号
- 已经有人装上：不要再动这个版本，发一个更高的 PATCH，并在说明里写清原因
```

- **决策**：照上面逐字生成，无变量。
- **理由**：DR-01 要求写清六件事——哪些改动才发版、哪些不发版、版本号规则、发版前检查、发版步骤与验证、失败恢复与回滚——七个小节逐一对应；第四节第 5 条就是 DR-02 的开源发布前检查。口吻参照本仓 `RELEASING.md`，写成人话（ER-04）。
- **备选**：写成英文——列在 §3 待定事项 Q2。
- **影响面**：`scaffold.js` 模板。

### D-OS-16 服务端文案键逐字定稿（`engine/cli/lib/lang/zh-CN.js` 与 `en.js`）

新增 8 个键、改 1 个既有键的值。两语言键集相等由 `engine/cli/test/i18n.test.js:20-29` 强制。

| 键 | zh | en | 用在哪 |
|----|----|----|-------|
| `srv.os.rootRequired` | 需要 root（待识别的项目文件夹路径） | root is required (the project folder path to detect) | D-OS-7 |
| `srv.os.openSourceInvalid` | openSource 只能是 true 或 false | openSource must be true or false | D-OS-6 登记 |
| `srv.registry.openSourceInvalid` | openSource 只能是 true、false 或 null（null = 回到自动识别） | openSource must be true, false or null (null = back to auto-detection) | D-OS-6 改标注 |
| `srv.registry.noteOrRootRequired`（改值） | 需要 note、root、openSource 至少一项 | At least one of note, root or openSource is required | D-OS-6 改标注 |
| `srv.wizard.badOpenSource` | E-WIZ-5 开源开关只能是 true 或 false，收到的是：{n1} | E-WIZ-5 openSource must be true or false; got: {n1} | D-OS-8 |
| `srv.wizard.badLicense` | E-WIZ-6 许可证只支持 MIT 和 Apache-2.0，收到的是：{n1} | E-WIZ-6 license must be MIT or Apache-2.0; got: {n1} | D-OS-8 |
| `srv.wizard.noHolder` | E-WIZ-7 没有版权人：表单里没填，本机 git 配置里也读不到用户名——填一个再提交 | E-WIZ-7 no copyright holder: none was submitted and no git user name is configured on this machine — enter one and retry | D-OS-8 |
| `srv.wizard.badHolder` | E-WIZ-8 版权人要写成一行，不超过 200 字 | E-WIZ-8 copyright holder must be a single line of at most 200 characters | D-OS-8 |
| `srv.docs.projectDocs` | 项目文档（根目录） | Project docs (repo root) | D-OS-31 文档树第一节的标题。写法照同组的 `srv.docs.engineManual`「引擎手册（engine/）」/「Engine manual (engine/)」（两份字典的 :326）；没有占位符，两端客户端原样显示服务端给的节标题，不经 Vue 字典与 WinUI 串表 |

- **决策**：短句写法沿现有 `E-WIZ` 族（码在前、说清收到什么、下一步怎么做）；改既有键的值没有测试引用旧文案（已全仓检索，无命中）。
- **影响面**：两个字典文件；两端界面原样显示服务端短句（`engine/gui/src/api.js:8-10`、`EngineApi.cs:3-4`）。

### D-OS-17 Vue：列表卡与详情页头的开源标签

- **决策**：两端共用一个展示函数：`src/format.js` 新增 `openSourceTip(os)`，按 `source` 返回悬停说明；列表卡 `views/ListView.vue` 的芯片行（:114-122）与技术栈标签之后追加标签；详情页头 `views/DetailView.vue` 的芯片行（:121-135）同样追加。

```html
<!-- ListView.vue 的 .chips 内，栈标签之后；这一页芯片行的行变量叫 p -->
<span v-if="p.openSource && p.openSource.isOpen" class="chip plain os-chip" :title="openSourceTip(p.openSource)">{{ t('gui.list.osChip') }}</span>

<!-- DetailView.vue 的 .chips 内，栈标签之后；这一页的行变量叫 project（DetailView.vue:121-135），变量名要跟着换 -->
<span v-if="project.openSource && project.openSource.isOpen" class="chip plain os-chip" :title="openSourceTip(project.openSource)">{{ t('gui.list.osChip') }}</span>
```

| 求值结果 | 标签文字 | 悬停说明（`title`） | 样式类 |
|---------|---------|------------------|-------|
| 开源（许可证文件） | 开源 | 自动识别：项目根目录有许可证文件 {文件名} | `chip plain os-chip` |
| 开源（`package.json`） | 开源 | 自动识别：package.json 的 license 字段是 {license 值} | 同上 |
| 开源（手动） | 开源 | 手动标注为开源，自动识别不生效 | 同上 |
| 其余 | 不渲染 | — | — |

- **样式**：复用现有的 `.chip` 与 `.chip.plain`（`styles.css:191-200`），与技术栈标签同观感；不加新变量、不加新颜色。`os-chip` 只是给走查脚本用的定位类。
- **理由**：开源是说明性信息，不是健康判定，用中性标签即可；列表卡只读，操作都在详情页（`ListView.vue:2`）。
- **备选**：强调色弱底的独立配色——与「激活」的业务名同色，容易混淆，否决。
- **影响面**：`ListView.vue`、`DetailView.vue`、`format.js`。

### D-OS-18 Vue：添加表单的开源开关与预勾

- **决策**：`views/AddView.vue` 手动表单在备注之后加一个复选框（`id="add-os-check"`）和一行灰色说明（`id="add-os-hint"`）。复选框用现有 `.check-item`（`styles.css:293-294`），说明用现有 `.muted`。

| 状态 | 进入条件 | 复选框 | 说明行（`id="add-os-hint"`） |
|------|---------|-------|--------------------------|
| 空闲 | 路径为空 | 未勾 | 不显示 |
| 识别中 | 路径变化后防抖 400 毫秒发出请求，未返回 | 保持当前值，可点 | 正在识别许可证… |
| 命中许可证文件 | 响应 `source` 为 `license-file` | 勾上（用户没动过时） | 根目录有许可证文件 {文件名}，已帮你勾上；不改就按自动识别 |
| 命中 `package.json` | 响应 `source` 为 `package-json` | 勾上（用户没动过时） | package.json 的 license 是 {license 值}，已帮你勾上；不改就按自动识别 |
| 没信号 | 响应 `isOpen` 为 `false` | 未勾 | 没发现开源许可证，没勾；是开源项目就手动勾上 |
| 识别失败 | 请求出错（非 2xx 或 `ok: false`） | 未勾，可点 | 没识别出来：{错误短句}。是开源项目就手动勾上 |

- **「改没改」的判定**：记一个 `osDetected`（最近一次识别结果，识别中或失败时为 `null`）和一个 `osTouched`（本次路径下用户点过复选框）。请求返回时，只有 `osTouched` 为假才用结果覆盖复选框。提交时的规则：`openSource` 只在「复选框状态不等于 `osDetected ?? false`」时才发。效果是：不碰开关 = 不发字段 = 一直按自动识别；勾上或取消勾选 = 发布尔 = 存成手动标注；勾上又取消回原样 = 等于没改。
- **竞态**：每次请求带递增序号，响应到达时序号不符就丢弃；路径变化时清空说明行与 `osTouched`。
- **`osTouched` 什么时候清、为什么**：`osTouched` 只在「同一个路径」内记着用户动过复选框；路径一变就清空。所以用户取消勾选后又把路径改了一个字符，新路径的识别结果会重新把复选框勾上。这是有意的：路径变了就是另一个项目，上一个项目上的操作不该带过来；说明行会照常写「已帮你勾上」，用户看得到（Gate 1 的 I-2 提请写明）。WinUI 同一套状态机（D-OS-24）。
- **提交**：`addProject()`（`AddView.vue:25-39`）的请求体按 D-OS-6 追加；成功后的清空与跳转不变。
- **理由**：「可改可不管」的忠实实现。如果不管也发 `false`，用户日后给项目补上 `LICENSE` 时标签仍是不开源，是个陷阱。
- **备选**：做成三态开关（自动 / 开源 / 不开源）——添加时用户还没必要做三选，一个复选框足够。
- **影响面**：`AddView.vue`。

### D-OS-19 Vue：向导的开源开关与许可证步骤

- **决策**：`components/WizardSteps.vue` 第 1 步在注册备注之后加复选框「这是开源项目」（默认不勾）和一行说明；勾上后向导从三步变四步。

| 位置 | 开源开关关（默认） | 开源开关开 |
|------|------------------|-----------|
| 步骤条 | ① 基本信息 → ② 选技术栈 → ③ 预览确认 | ① 基本信息 → **② 选许可证** → ③ 选技术栈 → ④ 预览确认 |
| 面板 | 基本 / 选栈 / 预览 | 基本 / **许可证** / 选栈 / 预览 |
| 「下一步」禁用条件 | 第 1 步项目名或创建位置不合法（现状） | 第 1 步同现状；**许可证步版权人为空、超过 200 字或含换行时也禁用** |
| 预览 | 现有五行 | 现有五行 + 「开源文件」「许可证 / 版权人」两行 |
| 提交 | 现有六字段 | 六字段 + `openSource: true` + 许可证、版权人、一句话简介 |

- **实现要点**：把写死的步号 1 / 2 / 3 改成「步骤 id 列表 + 当前位置」——`steps` 是计算属性，开关关时为 `['basic', 'stacks', 'preview']`，开时为 `['basic', 'license', 'stacks', 'preview']`；面板按 id 渲染。开关只在第 1 步可见，所以切换时位置一定是 1，不需要处理「中途插步」。「上一步」从许可证步回到基本信息。
- **许可证步的控件**：

| 控件 | 类型 | 初值 | 文案 |
|------|------|------|------|
| 许可证 | 两个单选（`.radio-item`），分两行，各自下面一行灰色说明 | MIT | MIT：宽松：保留版权与许可声明，别人就能自由使用和修改；Apache-2.0：含专利授权；分发时要保留声明，改过的文件要标明 |
| 版权人 | 单行输入（`.wiz-field`，最长 200） | 引擎目录响应里的 `gitUserName`，取不到为空 | 标签「版权人」+ 说明「（写在 LICENSE 里，默认取本机 git 用户名）」+ 占位符「姓名或组织名」 |
| 没读到 git 用户名 | 灰色一行，仅当 `gitUserName` 为空且输入框为空时显示 | — | 没读到本机 git 用户名——请自己填一个版权人 |
| 版权人校验 | 红字一行，输入不合法时显示 | — | 开源项目要有一个版权人——填上名字再继续 |
| 一句话简介 | 单行输入（最长 120，可选） | 想法描述的第一行（截到 120 字） | 标签「一句话简介」+ 说明「（可选——写进 README 第一段）」+ 占位符「用一句话说这个项目做什么」 |

- **预览新增两行**（`.rp-kv`）：「开源文件」→ `LICENSE · CONTRIBUTING.md · README.md · RELEASING.md`；「许可证 / 版权人」→ `{许可证} · 版权人 {版权人}`。
- **提交与提示**：按 D-OS-8 组请求体。成功提示沿用现有写法（`WizardSteps.vue:117-119` 分两个分支：激活被门禁拒绝用 `gui.wiz.createdRefused`，否则 `gui.wiz.created`），**两个分支的后面都接 `gui.wiz.createdOs`「，已生成开源架子」**——拒绝分支里仓和四份开源文件同样已经建好，只是激活没成，提示不该少这一句（Gate 1 的 I-4）。开关没勾时两个分支都不接。服务端 400 短句走现有的页内内联错误条，停在当前步可改可重试（`WizardSteps.vue:121-123`、:197）。
- **隐私**：版权人输入框的初值是本机 git 用户名，可能是真实姓名——这一步的界面不在任何留档里原样出现，走查脚本的规矩见 D-OS-27 硬要求 9。
- **理由**：用户定案「打开后多一步选许可证」；版权人输入框预填真实默认值，用户看得见将写进 `LICENSE` 的名字。
- **备选**：不加步，把许可证表单折叠在第 1 步开关下面——与定案的字面要求不符，否决。
- **影响面**：`WizardSteps.vue`。

### D-OS-20 Vue：详情页头的手动修改入口

- **决策**：`views/DetailView.vue` 的工具钮行（:136-140）在现有按钮之后加一枚「开源标注」钮（现有两枚固定钮「备注」「修改路径」，版本落后时还有一枚条件出现的「重新激活」，新钮排在其后），点开一个默认折叠的内联面板，结构照搬备注面板（:141-145）。

| 元素 | 结构 | 文案 |
|------|------|------|
| 工具钮 | 现有按钮样式 | 开源标注；当前有手动标注时文字是「开源标注 · 手动」 |
| 面板 | `.note-edit` + `role="radiogroup"`，`aria-label`「开源标注」；三个 `.radio-item` 单选；右侧「保存」与「取消」 | 自动识别 / 开源 / 不开源；保存、取消沿用现有键 |
| 说明行 | 面板下方一行 `.muted`，`id="detail-os-state"` | 见下表 |
| 键盘 | Esc 收起不保存 | — |

| 当前求值结果 | 打开面板时选中的单选 | 说明行 |
|-------------|-------------------|-------|
| 手动标注为开源 | 开源 | 当前：手动标注为开源，自动识别不生效 |
| 手动标注为不开源 | 不开源 | 当前：手动标注为不开源，自动识别不生效 |
| 自动识别为开源（许可证文件） | 自动识别 | 当前按自动识别：开源（依据：{文件名}） |
| 自动识别为开源（`package.json`） | 自动识别 | 当前按自动识别：开源（依据：{license 值}） |
| 无信号 | 自动识别 | 当前按自动识别：没发现开源许可证，不显示标签 |

- **保存**：选「自动识别」发 `openSource: null`，「开源」发 `true`，「不开源」发 `false`。选中的值与当前生效的手动标注相同时直接收起、不发请求（与改绑「路径没变直接收起」同口径，`DetailView.vue:91`）。成功：提示「开源标注已更新」、收起面板、重拉总览；失败：错误提示「开源标注更新失败：{服务端短句}」，面板保持展开。保存进行中页头工具钮一并禁用（含版本落后时才出现的「重新激活」）。
- **理由**：手动改的入口放在详情页头，与备注、改绑并列，符合「列表只读、操作在详情」的既有分工；三选一比「开关 + 清除钮」少一层状态。
- **备选**：入口放列表卡的悬停菜单——违背列表只读的分工，否决。
- **影响面**：`DetailView.vue`。

### D-OS-21 Vue i18n 键逐字定稿（`src/lang/zh-CN.mjs` 与 `en.mjs`）

新增 40 个键。两语言键集相等、en 不含中文、代码引用完备由 `engine/gui/test/i18n.test.mjs:18-45` 强制。步骤条里「开/关两种标签」写成计算属性里的字面量 `t('…')` 调用，保证被引用完备性测试扫到。

| 键 | zh | en |
|----|----|----|
| `gui.list.osChip` | 开源 | open source |
| `gui.list.osTipFile` | 自动识别：项目根目录有许可证文件 {n1} | Auto-detected: license file {n1} in the project root |
| `gui.list.osTipPkg` | 自动识别：package.json 的 license 字段是 {n1} | Auto-detected: package.json declares license {n1} |
| `gui.list.osTipManual` | 手动标注为开源，自动识别不生效 | Marked as open source by hand; auto-detection is ignored |
| `gui.detail.osBtn` | 开源标注 | Open source label |
| `gui.detail.osBtnManual` | 开源标注 · 手动 | Open source label · manual |
| `gui.detail.osOptAuto` | 自动识别 | Auto-detect |
| `gui.detail.osOptOpen` | 开源 | Open source |
| `gui.detail.osOptClosed` | 不开源 | Not open source |
| `gui.detail.osStateAutoOpen` | 当前按自动识别：开源（依据：{n1}） | Currently auto-detected: open source (based on {n1}) |
| `gui.detail.osStateAutoNone` | 当前按自动识别：没发现开源许可证，不显示标签 | Currently auto-detected: no open-source license found, so no label is shown |
| `gui.detail.osStateManual` | 当前：手动标注为{n1}，自动识别不生效 | Currently: marked by hand as {n1}; auto-detection is ignored |
| `gui.detail.osSaved` | 开源标注已更新 | Open source label updated |
| `gui.detail.osFailed` | 开源标注更新失败：{n1} | Failed to update the open-source label: {n1} |
| `gui.add.osCheck` | 这是开源项目 | This is an open-source project |
| `gui.add.osDetecting` | 正在识别许可证… | Detecting the license… |
| `gui.add.osHintFile` | 根目录有许可证文件 {n1}，已帮你勾上；不改就按自动识别 | Found license file {n1} in the root and ticked the box for you; leave it to stay auto-detected |
| `gui.add.osHintPkg` | package.json 的 license 是 {n1}，已帮你勾上；不改就按自动识别 | package.json declares license {n1}; the box is ticked for you — leave it to stay auto-detected |
| `gui.add.osHintNone` | 没发现开源许可证，没勾；是开源项目就手动勾上 | No open-source license found, so it is left unticked; tick it if this project is open source |
| `gui.add.osHintFailed` | 没识别出来：{n1}。是开源项目就手动勾上 | Could not detect: {n1}. Tick it yourself if this project is open source |
| `gui.wiz.osHint` | 勾上后多一步选许可证；新仓会带 LICENSE、CONTRIBUTING.md、README.md、RELEASING.md | Ticking adds a license step; the new repo gets LICENSE, CONTRIBUTING.md, README.md and RELEASING.md |
| `gui.wiz.step2License` | ② 选许可证 | ② Pick license |
| `gui.wiz.step3Stacks` | ③ 选技术栈 | ③ Pick stacks |
| `gui.wiz.step4Preview` | ④ 预览确认 | ④ Preview & confirm |
| `gui.wiz.licenseLabel` | 许可证 | License |
| `gui.wiz.licenseMitDesc` | 宽松：保留版权与许可声明，别人就能自由使用和修改 | Permissive: others may use and modify freely as long as this notice is kept |
| `gui.wiz.licenseApacheDesc` | 含专利授权；分发时要保留声明，改过的文件要标明 | Includes a patent grant; keep the notices when distributing and mark changed files |
| `gui.wiz.holderLabel` | 版权人 | Copyright holder |
| `gui.wiz.holderHint` | （写在 LICENSE 里，默认取本机 git 用户名） | (goes into the license; defaults to your git user name) |
| `gui.wiz.holderPlaceholder` | 姓名或组织名 | A person or an organization |
| `gui.wiz.gitNameMissing` | 没读到本机 git 用户名——请自己填一个版权人 | Could not read a git user name on this machine — enter a copyright holder |
| `gui.wiz.holderRequired` | 开源项目要有一个版权人——填上名字再继续 | An open-source project needs a copyright holder — enter a name to continue |
| `gui.wiz.taglineLabel` | 一句话简介 | One-line summary |
| `gui.wiz.taglineHint` | （可选——写进 README 第一段） | (optional — goes at the top of the README) |
| `gui.wiz.taglinePlaceholder` | 用一句话说这个项目做什么 | One sentence on what this project does |
| `gui.wiz.osFiles` | 开源文件 | Open-source files |
| `gui.wiz.osFilesValue` | LICENSE · CONTRIBUTING.md · README.md · RELEASING.md | LICENSE · CONTRIBUTING.md · README.md · RELEASING.md |
| `gui.wiz.osRow` | 许可证 / 版权人 | License / copyright holder |
| `gui.wiz.osRowValue` | {n1} · 版权人 {n2} | {n1} · copyright holder {n2} |
| `gui.wiz.createdOs` | ，已生成开源架子 | , with the open-source files |

**新控件的 id**（走查脚本的定位钩子；id 只做定位，不带样式、不带逻辑——Gate 1 的 I-5 指出 v1.0 只给了两个 id，走查只能靠结构选择器）

| 页面 | id | 元素 |
|------|----|------|
| 列表卡与详情页头 | 类 `os-chip` | 开源芯片（页面里可能同时有很多枚，只用类选择，不给 id） |
| 添加页 | `add-os-check` / `add-os-hint` | 复选框、说明行 |
| 详情页头 | `detail-os-btn` | 「开源标注」工具钮 |
| 详情页头 | `detail-os-edit` | 标注面板容器（默认折叠时不渲染） |
| 详情页头 | `detail-os-auto` / `detail-os-open` / `detail-os-closed` | 三个单选（同一 `name="detail-os"`） |
| 详情页头 | `detail-os-state` | 当前状态说明行 |
| 详情页头 | `detail-os-save` / `detail-os-cancel` | 保存、取消 |
| 向导第 1 步 | `wiz-os-check` / `wiz-os-hint` | 开关复选框、说明行 |
| 向导许可证步 | `wiz-license-panel` | 许可证步面板容器 |
| 向导许可证步 | `wiz-license-mit` / `wiz-license-apache` | 两个许可证单选 |
| 向导许可证步 | `wiz-copyright` / `wiz-copyright-missing` / `wiz-copyright-err` | 版权人输入框、没读到 git 用户名的提示、校验红字 |
| 向导许可证步 | `wiz-tagline` | 一句话简介输入框 |
| 向导预览步 | `wiz-os-files` / `wiz-os-row` | 预览新增的两行（`.rp-kv` 里的行容器） |

- **复用**：保存、取消用现有的 `gui.common.save`、`gui.confirm.cancel`；添加表单与向导共用 `gui.add.osCheck`；面板的 `aria-label` 复用 `gui.detail.osBtn`；成功提示的两个既有分支复用 `gui.wiz.created`、`gui.wiz.createdRefused`（`lang/zh-CN.mjs:278-279`）。
- **PageSpec 对齐**（按 `.claude/skills/design/d4-interaction.md` 的九个章节）：模块元信息 = 本模块，页面类型覆盖列表、表单、详情三类；Action 与接口的对应见 D-OS-5~8；字典键即本表；路由不新增（沿用 `#/`、`#/project/:id`、`#/add`，`engine/gui/src/router.js:8-24`）；表单字段与接口字段一一同名。

### D-OS-22 WinUI：类型与 `EngineApi` 扩展

- **决策**：按「只加不改」的冻结规则（`Infrastructure/EngineApi.Project.cs:1-3`）追加，既有方法签名一个不动。

| 位置 | 改动 |
|------|------|
| `EngineApi.cs` 的 `ProjectEntry`（:53） | 加 `bool? OpenSource = null` |
| `EngineApi.cs` 的 `ProjectOverviewRow`（:56-68） | 末尾加 `OpenSourceInfo? OpenSource = null` |
| `EngineApi.Project.cs` | 新增 `OpenSourceInfo(bool IsOpen, string? Source, string? Detail)`；新增 `PatchProjectOpenSourceAsync(string id, bool? value, CancellationToken ct = default)`；新增 `DetectOpenSourceAsync(string root, CancellationToken ct = default)` |
| `EngineApi.cs` | 新增重载 `AddProjectAsync(string root, string note, bool? openSource, CancellationToken ct = default)`，请求体 `{ root, note, openSource }` |
| `EngineApi.Stacks.cs` 的 `EngineCatalog`（:52）与构造点（:92） | 加 `string? GitUserName = null` |
| `EngineApi.Stacks.cs` | 新增 `WizardOpenSource(bool Enabled, string License, string CopyrightHolder, string? Tagline)`；新增重载 `RunWizardAsync(…, IReadOnlyList<string> stacks, WizardOpenSource? openSource, CancellationToken ct = default)` |

- **消费口径**：`OpenSource` 一律按可空防御（`?.`、`??`），缺键或形状不对不得让整页空白——第一期的教训见 `EngineApi.cs:70-71` 的注释。
- **影响面**：三个 `EngineApi*.cs` 文件；`README.md` 工程结构的对应三行（D-OS-29）。

### D-OS-23 WinUI：列表卡、详情页头的标签与标注面板

- **决策**：标签走现有芯片组装函数；标注面板照备注面板的结构。

| 位置 | 控件与结构 |
|------|-----------|
| 列表卡与详情页头的标签 | `ProjectRowProjection.BuildChips`（`ViewModels/ProjectListViewModel.cs:72-109`）在栈芯片之后追加一枚 `ChipVm`：`new ChipVm(S("PageList.OsChip"), "ChipBorderStyle", "ChipPlainStyle", 悬停说明)`，条件是 `row.OpenSource is { IsOpen: true }`。样式键是现有键，不新增 |
| 详情页头工具钮 | `DetailTools`（`Views/ProjectDetailPage.xaml:153-179`）里在现有按钮之后加一枚系统默认 `Button`（现有「备注」「修改路径」，版本落后时还有条件出现的「重新激活」）：`x:Name="DetailOsBtn"`，内容绑 `Vm.OsBtnText`，可用性绑 `Vm.ToolsEnabled` |
| 标注面板（默认折叠） | `views:AutomationStackPanel` 包两块：一个 `AutomationGrid`（三枚 `RadioButton` + 弹性列 + 保存钮 + 安静样式取消钮）和一个说明 `TextBlock`。列定义照备注面板（:188-192），单选钮用 `GroupName`，写法照 `Views/OnboardingDialog.xaml:34-42` |

| 求值结果 | 钮文字 `OsBtnText` | 面板打开时选中的单选 | 说明行 `OsStateText` |
|---------|------------------|-------------------|-------------------|
| 手动标注为开源 | 开源标注 · 手动 | 开源 | 当前：手动标注为开源，自动识别不生效 |
| 手动标注为不开源 | 开源标注 · 手动 | 不开源 | 当前：手动标注为不开源，自动识别不生效 |
| 自动识别为开源 | 开源标注 | 自动识别 | 当前按自动识别：开源（依据：{依据值}） |
| 无信号 | 开源标注 | 自动识别 | 当前按自动识别：没发现开源许可证，不显示标签 |

- **写操作**：`ProjectDetailViewModel` 新增 `OsEditing`、`OsSaving` 两个状态和 `SaveOpenSourceAsync(bool? value)`，返回 `HeadOutcome`（刷新 = 真，成功句 `PageDetail.OsSaved`，失败句 `PageDetail.OsFailed` 代服务端短句）；`ToolsEnabled` 把 `OsSaving` 一并算进去（`ProjectDetailViewModel.cs:120`）。页面侧照备注的三个处理函数（`ProjectDetailPage.xaml.cs:347-392`）：点钮预填并展开、保存成功收起并重拉、失败面板保持展开；单选钮上按 Esc 收起不保存；选中的值与当前生效的手动标注相同时直接收起。
- **消息条**：沿用 `DetailMsgBar` 与 `PageBase.WireInfoBar / ShowMsg`（成功类 4 秒自动收，`ProjectDetailPage.xaml.cs:48`）。
- **悬停说明**：芯片的提示经 `ChipVm.Tip` 给，但 UIA 不暴露悬停提示（`engine/gui-winui/README.md:218-219`），冒烟不断言，归真机清单。
- **影响面**：`ProjectListViewModel.cs`、`ProjectDetailPage.xaml(.cs)`、`ProjectDetailViewModel.cs`。

### D-OS-24 WinUI：添加页的开关与预勾、向导的开关与许可证步骤

**添加页**（`Views/AddProjectPage.xaml` 手动面板 :116-171）

| 元素 | 控件 | 行为 |
|------|------|------|
| 开关 | `CheckBox`，`x:Name="AddOsCheck"`，内容取串 `PageAdd.OsCheck` | 默认未勾，始终可点 |
| 说明行 | `TextBlock`，`HintTextBlockStyle`，`x:Name="AddOsHint"` | 空串时折叠 |
| 触发 | `RootBox` 的 `TextChanged` 后 400 毫秒防抖（`DispatcherQueue` 定时器） | 状态机与 Vue 完全相同（D-OS-18 的六个状态、「改没改」判定、递增序号防竞态、`osTouched` 随路径变化清空） |
| 提交 | `SubmitAsync`（`AddProjectPage.xaml.cs:191-219`） | 改过开关才传布尔，否则传 `null`；走新重载 |

**向导**（`Views/Controls/IncubateWizard.xaml(.cs)`、`ViewModels/IncubateWizardViewModel.cs`）

| 元素 | 控件与 AutomationId | 说明 |
|------|--------------------|------|
| 开关 | 第 1 步注册备注之后的 `CheckBox`，`AddWizOsCheck` + 说明 `TextBlock` `AddWizOsHint` | 默认不勾 |
| 步骤胶囊 | 在第 1、2 枚之间加一枚 `Border` + `TextBlock`，AutomationId `AddWizStepLicense`，默认折叠 | 开关开时四枚，文字依次是基本信息 / 选许可证 / 选技术栈 / 预览确认；关时三枚，文字同现状 |
| 许可证面板 | `local:AutomationStackPanel`，AutomationId `AddWizLicensePanel`，默认折叠，放在第 1 步面板之后 | 内容与 D-OS-19 的许可证步逐项对应：标签 `AddWiz.LicenseLabel`；两枚 `RadioButton`（`AddWizMitRadio`、`AddWizApacheRadio`，同一 `GroupName`，内容是纯文字 `MIT` 与 `Apache-2.0`）各带一行说明（`AddWizMitDesc`、`AddWizApacheDesc`）；版权人标签 + 说明 + `TextBox`（`AddWizCopyrightBox`，最长 200）；没读到 git 用户名时的一行说明 `AddWizGitNameMissing`；红字 `AddWizCopyrightErr`；一句话简介标签 + 说明 + `TextBox`（`AddWizTaglineBox`，最长 120） |
| 步进 | `IncubateWizard.xaml.cs` 的 `OnNextClick / UpdateStep / RefreshNextButton`（:142-205） | 位置编号：开关关为 1 / 2 / 3，开为 1 / 2（许可证）/ 3（选栈）/ 4（预览）；面板可见性按位置与开关状态算；许可证步版权人不合法时「下一步」禁用 |
| 预览 | `PreviewRows()`（`IncubateWizardViewModel.cs:106-121`） | 开关开时追加两行（开源文件、许可证 / 版权人） |
| 提交 | `CreateAsync` → 新重载 `RunWizardAsync` | 开关开才传 `WizardOpenSource` |
| 提示 | 创建成功的消息（`IncubateWizardViewModel.cs:155`，分拒绝 / 成功两个分支，用 `AddWiz.CreatedRefused` / `AddWiz.Created`） | 开关开时两个分支后面都接 `AddWiz.CreatedOs`；400 短句进现有 `AddWizErrBar`，停在当前步 |

- **默认值来源**：版权人与一句话简介的初值在 `LoadCatalogAsync` 返回后回填；想法描述的第一行在进入许可证步时若一句话简介为空则回填。
- **单选钮内容用纯字符串**：按钮内容不是纯文字时 UIA 推不出名字（`Views/Controls/ChipElement.cs` 头注的同类结论），所以许可证名放在 `Content`，说明另起 `TextBlock`。
- **隐私**：`AddWizCopyrightBox` 的初值是本机 git 用户名；冒烟读到它的那一行怎么留档，见 D-OS-28 的隐私条。
- **影响面**：`AddProjectPage.xaml(.cs)`、`IncubateWizard.xaml(.cs)`、`IncubateWizardViewModel.cs`。
- **实施提醒**：这两个文件现状有被压行的语句（如 `IncubateWizardViewModel.cs:10-35`、`IncubateWizard.xaml.cs:217`；`IncubateWizardViewModel.cs:155` 的成功消息三元也挤在一行），实施时只追加分支、不顺手重排；注释一律单独成行（`engine/gui-winui/README.md:200-201` 的坑）。

### D-OS-25 WinUI：AutomationId 清单、串表键清单与布局约定

**新增 AutomationId**（前缀沿现有约定：详情页 `Detail*`、添加页 `Add*`、向导 `AddWiz*`）

| 页面 | AutomationId | 元素 |
|------|-------------|------|
| 详情页头 | `DetailOsBtn` | 开源标注钮 |
| 详情页头 | `DetailOsEdit` | 标注面板容器（带自动化对等项的面板） |
| 详情页头 | `DetailOsAutoRadio` / `DetailOsOpenRadio` / `DetailOsClosedRadio` | 三个单选钮，可读名 = 串表值 |
| 详情页头 | `DetailOsStateText` | 当前状态说明行 |
| 详情页头 | `DetailOsSaveBtn` / `DetailOsCancelBtn` | 保存、取消 |
| 添加页 | `AddOsCheck` / `AddOsHint` | 开关、说明行 |
| 向导 | `AddWizOsCheck` / `AddWizOsHint` | 开关、说明行 |
| 向导 | `AddWizStepLicense` | 第 2 枚步骤胶囊（开关关时折叠，不在树上） |
| 向导 | `AddWizLicensePanel` | 许可证面板容器 |
| 向导 | `AddWizMitRadio` / `AddWizApacheRadio` / `AddWizMitDesc` / `AddWizApacheDesc` | 许可证单选与说明 |
| 向导 | `AddWizCopyrightBox` / `AddWizCopyrightErr` / `AddWizGitNameMissing` | 版权人输入、校验红字、没读到 git 用户名的提示 |
| 向导 | `AddWizTaglineBox` | 一句话简介输入 |

**泄漏扫描豁免表追加**（冒烟的 en 泄漏扫描 P6-B11 按 `AutomationId` 豁免数据元素，表是 `tools/smoke-ui/Program.cs` 的 `LeakDataIds`，:9034-9067，说明注释 :9032-9033，每个 Id 一行理由）：`AddOsHint`（代入许可证文件名）、`DetailOsStateText`（代入文件名或 `license` 值）、`AddWizCopyrightBox`（本机 git 用户名，可能是中文）、`AddWizTaglineBox`（用户输入）。`AddWizPreview` 已在表里（:9063）。

**串表键**：`Strings/zh-CN/Resources.json` 与 `Strings/en-US/Resources.json` 各加 40 个键，**值与 D-OS-21 逐字相等**。键名按页换前缀：`gui.list.` → `PageList.`、`gui.detail.` → `PageDetail.`、`gui.add.` → `PageAdd.`、`gui.wiz.` → `AddWiz.`，后半段由 camelCase 转 PascalCase。40 个键名全部列出（Gate 1 的 I-6：v1.0 只给了前缀和一个例子）：

| WinUI 键 | 对应的 Vue 键 | WinUI 键 | 对应的 Vue 键 |
|----------|--------------|----------|--------------|
| `PageList.OsChip` | `gui.list.osChip` | `PageList.OsTipFile` | `gui.list.osTipFile` |
| `PageList.OsTipPkg` | `gui.list.osTipPkg` | `PageList.OsTipManual` | `gui.list.osTipManual` |
| `PageDetail.OsBtn` | `gui.detail.osBtn` | `PageDetail.OsBtnManual` | `gui.detail.osBtnManual` |
| `PageDetail.OsOptAuto` | `gui.detail.osOptAuto` | `PageDetail.OsOptOpen` | `gui.detail.osOptOpen` |
| `PageDetail.OsOptClosed` | `gui.detail.osOptClosed` | `PageDetail.OsStateAutoOpen` | `gui.detail.osStateAutoOpen` |
| `PageDetail.OsStateAutoNone` | `gui.detail.osStateAutoNone` | `PageDetail.OsStateManual` | `gui.detail.osStateManual` |
| `PageDetail.OsSaved` | `gui.detail.osSaved` | `PageDetail.OsFailed` | `gui.detail.osFailed` |
| `PageAdd.OsCheck` | `gui.add.osCheck` | `PageAdd.OsDetecting` | `gui.add.osDetecting` |
| `PageAdd.OsHintFile` | `gui.add.osHintFile` | `PageAdd.OsHintPkg` | `gui.add.osHintPkg` |
| `PageAdd.OsHintNone` | `gui.add.osHintNone` | `PageAdd.OsHintFailed` | `gui.add.osHintFailed` |
| `AddWiz.OsHint` | `gui.wiz.osHint` | `AddWiz.Step2License` | `gui.wiz.step2License` |
| `AddWiz.Step3Stacks` | `gui.wiz.step3Stacks` | `AddWiz.Step4Preview` | `gui.wiz.step4Preview` |
| `AddWiz.LicenseLabel` | `gui.wiz.licenseLabel` | `AddWiz.LicenseMitDesc` | `gui.wiz.licenseMitDesc` |
| `AddWiz.LicenseApacheDesc` | `gui.wiz.licenseApacheDesc` | `AddWiz.HolderLabel` | `gui.wiz.holderLabel` |
| `AddWiz.HolderHint` | `gui.wiz.holderHint` | `AddWiz.HolderPlaceholder` | `gui.wiz.holderPlaceholder` |
| `AddWiz.GitNameMissing` | `gui.wiz.gitNameMissing` | `AddWiz.HolderRequired` | `gui.wiz.holderRequired` |
| `AddWiz.TaglineLabel` | `gui.wiz.taglineLabel` | `AddWiz.TaglineHint` | `gui.wiz.taglineHint` |
| `AddWiz.TaglinePlaceholder` | `gui.wiz.taglinePlaceholder` | `AddWiz.OsFiles` | `gui.wiz.osFiles` |
| `AddWiz.OsFilesValue` | `gui.wiz.osFilesValue` | `AddWiz.OsRow` | `gui.wiz.osRow` |
| `AddWiz.OsRowValue` | `gui.wiz.osRowValue` | `AddWiz.CreatedOs` | `gui.wiz.createdOs` |

- **一处改名**：v1.0 用的 `AddWiz.CreatedOsSuffix` 不符合上表的机械映射，v1.1 起统一为 `AddWiz.CreatedOs`（D-OS-24、D-OS-28 已同步）。串表校验比的是值不是键名，改名不影响校验。
- **前缀与引用**：`PageAdd.OsCheck` 同时被添加页与向导引用；保存、取消复用现有的 `Common.Save`、`Common.Cancel`；成功提示复用现有的 `AddWiz.Created`、`AddWiz.CreatedRefused`。四个前缀都在 `KEY_PREFIX` 白名单里。

- **过校验的依据**（`tools/check-res-keys.mjs`）：R5/R6 靠「值逐字相等」成立；R3 占位符都是 `{n1}`、`{n2}` 连续编号；R4 的 en 值只用半角标点；R8 每个键至少被引用一次；R9 代码与 XAML 里不出现中文字面量；R14 的 en 值不含禁用写法。
- **基线**：2026-12-20 复核实跑 `node engine/gui-winui/tools/check-res-keys.mjs` 通过，现有 467 键成对；本模块加 40 键后应为 507（已核对 40 个新键与现行 467 键无重名）。

**要遵守的布局约定**（`engine/gui-winui/README.md` 的「布局约定」一节，逐条对应）

| 约定 | 本模块怎么遵守 |
|------|--------------|
| 页面根 `ScrollViewer` 关横向滚动（README:155） | 不动任何页面根，新面板都放在现有滚动区内 |
| 窄表单用列定义限宽（README:158） | 标注面板照 `DetailNoteEdit` 的 `<ColumnDefinition Width="*" MaxWidth="760"/>` |
| 已关闭的 `InfoBar` 放 `StackPanel` 里会被 `Spacing` 计入缝隙（README:164） | 不新增 `InfoBar`，沿用页面现有的消息条 |
| `{ThemeResource}` 键必须在 WinAppSDK 1.8 实存（README:165） | 只用现有样式键（`ChipBorderStyle`、`ChipPlainStyle`、`QuietButtonStyle`、`HintTextBlockStyle`、`CriticalTextBlockStyle`、`BodyTextBlockStyle`），不新增任何资源键 |
| 带容器 Id 的元素必须有自动化对等项（README:191-193） | `DetailOsEdit` 用 `views:AutomationStackPanel`，内层格用 `views:AutomationGrid`，`AddWizLicensePanel` 用 `local:AutomationStackPanel`；开关行是不带 Id 的普通 `StackPanel`，Id 只挂在子控件上 |
| 折叠的子树整块不在 UIA 树里（README:210，冒烟边界） | 面板与第 2 枚胶囊默认 `Collapsed`，「不在树上」的断言直接用 `exists == false` |
| 代码侧生成的元素跟随明暗切换只切样式（README:197） | 芯片经 `ChipVm` 的样式键解析，不直接赋画刷 |
| 注释单独成行（README:200-201） | 新增代码全部照做 |
| 点击会重建所在容器的交互要推迟一拍（README:187） | 本模块的点击只改属性与可见性，不摘元素，不触发 |

### D-OS-26 验证计划：门禁命令与后端测试

**门禁命令**（读自各脚本与 README 确认）

| 端 | 命令 | 出处 | 实跑基线（v1.1 阶段 + v1.2 复核） |
|----|------|------|-------------------|
| GUI 后端与 Vue 工程 | `cd engine/gui && npm test`（即 `node --test`） | `engine/gui/package.json:18`、`CONTRIBUTING.md:53` | v1.1 阶段复跑 11 次：10 次 46 条全过，1 次 45 过 1 败且随后未复现（§4.4）；v1.2 复核（v2 交付后）实跑 64 条全过 |
| GUI 前端构建 | `cd engine/gui && npm run build` | `package.json:17`、`CONTRIBUTING.md:53` | 未跑（会写 `www-dist`；设计阶段不改 `engine/gui`） |
| CLI（服务端短句字典在这里） | `cd engine/cli && node --test` | `CONTRIBUTING.md:52` | v1.1 阶段复跑 4 次，均 102 条全过、0 失败；v1.2 复核复跑 102 条全过。注意在仓库根执行 `node --test engine/cli/test` 会把目录当文件报找不到模块，必须在 `engine/cli` 目录下跑 |
| WinUI 串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | `engine/gui-winui/README.md:125` | v1.2 复核实跑：通过，467 键成对 |
| WinUI 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | README:116 | 未跑（构建会写 `bin/`、`obj/`；设计阶段不改 `engine/gui-winui`） |
| WinUI 元素级冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` | README:145、`tools/smoke-ui.ps1:1-10` | 未跑（同上） |
| WinUI 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | README:122、`tools/smoke.ps1:1-19`、`CONTRIBUTING.md:54` | 未跑。**本模块必跑**：`server.js` 在 WinUI 的发布闭包里（README:255），发布面有变 |
| Vue 真渲染走查 | `node engine/design/engine-gui-project-opensource/verify-vue.mjs` | D-OS-27 | 未跑（脚本尚不存在，由实施者编写） |
| 引擎文本纯净性 | `node engine/cli/bin/engine-cli.js check <技术栈名> --root .` | `CONTRIBUTING.md:21`、`:55` | v1.1 阶段已跑 13 个随发技术栈：本文件 0 命中；4 个技术栈的 C-09 因别的文件本来就红（见 §4.4）；v1.2 整理未复跑，实现后按同一命令复跑 |

**实施顺序**（反向验证依赖这个次序）：后端（识别模块 → 登记表 → 骨架 → 文档树 D-OS-31 → 服务端路由 → 服务端短句）→ 后端测试转绿 → Vue 字典与 WinUI 串表成对追加（串表校验转绿）→ 先写 Vue 走查脚本并跑出「前端未改」的红 → Vue 实现转绿 → WinUI 实现 → 冒烟行与反向验证 → 文档同步（D-OS-29）→ 全部门禁。文档树这一步只动服务端：两端的走查 / 冒烟行（OSV-27、OS-27）在后端合入后、两端界面实现之前就能转绿，不参与「前端未改必红」的反向验证。

**后端测试**：新文件 `engine/gui/test/opensource.test.js`，沿 `gui.test.js` 的手法（启动前把 `USERPROFILE` / `HOME` 指到临时目录，临时端口起真实服务，`gui.test.js:12-38`）。BT-OS-29~33 是文档树的测试，写进既有的 `engine/gui/test/docs.test.js`，与原来的文档树断言放在一起；其余行写在 `opensource.test.js`。

| 编号 | 断言 |
|------|------|
| BT-OS-01 | 识别函数：根目录有 `LICENSE` → 开源，来源 `license-file`，依据 `LICENSE` |
| BT-OS-02 | 识别函数：`license.txt`、`License.MD`、`LICENCE`、`COPYING.md` 都命中，依据返回磁盘上的真实文件名 |
| BT-OS-03 | 识别函数：`docs/LICENSE`、`src/license` 不命中（只看根目录）；同名目录不算；0 字节的 `LICENSE` 不算 |
| BT-OS-04 | 识别函数：没有许可证文件、`package.json` 的 `license` 为 `MIT` → 开源，来源 `package-json`，依据原值（小写 `mit` 原样返回） |
| BT-OS-05 | 识别函数：`license` 为 `UNLICENSED` 且有 `LICENSE` 文件 → 不开源（闭源声明优先于许可证文件）；小写 `unlicensed`、首尾带空格同样算闭源 |
| BT-OS-06 | 识别函数：`private: true` + `LICENSE` 文件 → 开源；只有 `private: true` → 无信号 |
| BT-OS-07 | 识别函数：`license` 缺失、空串、纯空白、数字、以 `SEE LICENSE IN` 或小写 `see license in` 开头（大小写成对）→ 无信号；`package.json` 解析失败、是目录、超过 1 MB → 无信号且不抛；**带 UTF-8 BOM 的 `package.json`（内容 `\uFEFF{"license":"MIT"}`）且没有许可证文件 → 仍识别为开源，来源 `package-json`** |
| BT-OS-08 | 识别函数：根目录不存在、无权限 → 无信号且不抛 |
| BT-OS-09 | 登记表保留式写入：`PATCH {openSource:true}` 后条目有该键，`note / root / addedAt` 不丢，别的条目上的自定义键原样保留，文件 `version` 仍为 `1` |
| BT-OS-10 | 登记表：`PATCH {openSource:null}` 后条目里不再有这个键；`"yes"` 回 400 且短句等于 D-OS-16 的值 |
| BT-OS-11 | 登记表：手写一份没有该字段的老登记表文件 → 总览行按自动识别；重复登记同一路径不带 `openSource` → 既有手动标注不被冲掉；改绑后手动标注还在 |
| BT-OS-12 | 总览只增不改：正常行的八个现有字段逐一还在，多出 `openSource` 三字段；手动覆盖后 `isOpen` 随手动值、来源 `manual`；错误行 `openSource` 为 `null` |
| BT-OS-13 | 识别端点：形状正确；缺 `root` 回 400；不存在的路径回 200 无信号 |
| BT-OS-14 | `POST /api/projects`：带 `openSource:true` 存入手动标注；带 `null` 不存；带 `"yes"` 回 400 |
| BT-OS-15 | 向导 + MIT：请求体带占位符版权人 → 四份文件落盘且出现在 `scaffold` 数组；`LICENSE` 共 9 行，首行 `MIT License`，第 3 行是 `Copyright <当年> <占位符版权人>`，第 5、7、9 行的 SHA-256 等于 D-OS-12 的三段指纹；`README.md` 第 1 行是 `# <显示名>`、含徽章行与相对链接 `(LICENSE)`，一句话简介在**标题后的第一个非空行**（模板第 3 行；第 2 行是空行）；没有 `.gitignore`；登记条目无 `openSource`；总览行开源、来源 `license-file` |
| BT-OS-16 | 向导 + Apache-2.0：`LICENSE` 与 D-OS-12 的 Apache 全文逐字节相等（202 行、11358 字节、SHA-256 相符），不含版权人；`README.md` 的徽章是 Apache 版、License 一节含版权人 |
| BT-OS-17 | 向导：不带 `openSource` → 四份文件都不存在（回归）；`openSource` 为 `false` 时带了 `license` 也忽略 |
| BT-OS-18 | 向导非法值回 400：`openSource:"yes"` 含 `E-WIZ-5`；`license:"GPL-3.0"` 含 `E-WIZ-6`；版权人含换行、超过 200 字含 `E-WIZ-8`；并且**目标目录没有被创建**（校验先于落盘） |
| BT-OS-19 | 向导：一句话简介取第一行、截到 120 字；没填时取想法描述首行；都没有时 `README` 写待补句 |
| BT-OS-20 | 版权人缺省：`gitUserName({ env: { PATH: '' } })` 返回 `null` 且不抛（模拟 git 不可用；`env: {}` 不行，git 仍找得到）；超时：在临时目录放一份 `process.execPath` 的副本并命名 `git.exe`（Windows + Node 22 实测：`.cmd` / `.bat` 替身即使补了 `PATHEXT` 也 `spawnSync` 找不到、只会因 ENOENT 返回 `null` 而没走到超时分支——替身必须是 `.exe`），用注入的 `env` 把 `PATH` 指到这个临时目录并设 `NODE_OPTIONS=--require <一个卡住不退出的脚本>`（脚本里 `setInterval(() => {}, 1e6)` 即可），传 `timeout: 50` → 返回 `null` 且不抛，**耗时不少于超时值**（如 ≥ 50 毫秒，确认走到的是超时分支）；`normalizeOpenSourceRequest(开源请求, null)` 在表单没填版权人时抛 `E-WIZ-7`。三处都不依赖机器上真实的 git 配置 |
| BT-OS-21 | 不覆盖：在预置了 `LICENSE`（内容为占位文字）的目录上直接调 `scaffoldOpenSource` → `LICENSE` 内容不变，其余三份写入，返回的 `skipped` 含 `LICENSE` |
| BT-OS-22 | 引擎目录：响应含 `gitUserName`，类型是字符串或 `null` |
| BT-OS-23 | 模板纯净：四份产物正文不含任何 profile 专名（为 C-09 预先把关），不含真实地址 |
| BT-OS-24 | 闭源词 `NONE`：`{"license":"NONE"}` 带 `LICENSE` 文件 → 不开源（盖过文件）；不带 → 不开源；两种情况 `source` 与 `detail` 都是 `null` |
| BT-OS-25 | 闭源词 `PROPRIETARY`：同上两种；小写加首尾空白（`" proprietary "`）同样算闭源 |
| BT-OS-26 | 闭源词 `COMMERCIAL`：同上两种 |
| BT-OS-27 | 闭源词 `CLOSED`：同上两种 |
| BT-OS-28 | 闭源词 `ALL RIGHTS RESERVED`：同上两种 |
| BT-OS-29 | 文档树（D-OS-31）：夹具用 `mkRepo({ active: 'demo', stacks: [] })`（`engine/cli/test/helper.js:65`；只有激活业务 profile 一个 profile 节——默认 `mkRepo()` 带 `stack-a` 与 `demo` 两个 profile 节，改后是四节）——仓根写 `README.md`、`CONTRIBUTING.md`、`RELEASING.md`（`CLAUDE.md` 夹具自带）、写 `engine/README.md` → 三节，次序是「项目文档（根目录）」「引擎手册（engine/）」「demo（业务·激活）」；第一节文件依次是 `README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md`，第二节只有 `engine/README.md` |
| BT-OS-30 | 文档树：仓根只有 `CLAUDE.md` → 第一节文件只有它；仓根没有名单内的文件 → 不出这一节；仓根的 `CHANGELOG.md`、`TODO.md` 不进树 |
| BT-OS-31 | 文档树标题随语言：`PUT /api/settings {lang:"en"}` 后第一节标题是 `Project docs (repo root)`，切回中文后是「项目文档（根目录）」 |
| BT-OS-32 | 搜索范围同步：`searchDocs` 能搜到 `CONTRIBUTING.md` 与 `RELEASING.md` 里的词 |
| BT-OS-33 | 编辑白名单不变：`README.md`、`CONTRIBUTING.md`、`RELEASING.md` 的 `editable` 为假（`E-DOC-1`），`CLAUDE.md` 为真 |
| BT-OS-34 | 向导建出的开源项目：`GET /api/projects/:id/docs` 第一节文件恰是 `README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md` 四个（`LICENSE` 不是 `.md`，不进树） |
| BT-OS-35 | 许可证指纹（单测，直接调 `scaffoldOpenSource`）：年份传 `2000`、版权人传 `Example Holder` → MIT 的 `LICENSE` 9 行、1075 字节、SHA-256 等于 D-OS-12 的值；Apache-2.0 的 `LICENSE` 202 行、11358 字节、SHA-256 等于 D-OS-12 的值；两个文件都不含 CR、不带 BOM |
| BT-OS-36 | 变量单遍替换：版权人填 `{{一句话简介}}` 字样、一句话简介填 `{{版权人}}` 字样 → `LICENSE` 版权行原样留着这串字样，`README.md` 两处各出现一次、没有被二次替换 |
| BT-OS-37 | 识别端点入参归一：`root` 带首尾空白、正反斜杠混写 → 与原样输入的结果相同；`root` 是纯空白 → 400 |

现有 `gui.test.js` 与 `improvements.test.js` 不改断言；`docs.test.js:117` 的「有一节标题含『引擎手册』」在 D-OS-31 之后仍成立（夹具写了 `engine/README.md`），也不改；`engine/cli` 的字典键集测试自动覆盖新增的服务端短句（含 `srv.docs.projectDocs`）。BT-OS-20 里「`env: { PATH: '' }` 模拟 git 不可用、`env: {}` 不行」本轮用 `node -e` 实跑核对过（前者 `ENOENT`，后者仍能找到 git）。

### D-OS-27 Vue 走查脚本 `verify-vue.mjs`：硬要求与断言清单

**硬要求**（九条，全部满足才算交付）。第 3、5 条与下文「响应改写」里的机制细节（按 PID 查端口、`DevToolsActivePort`、按 URL 选页面目标、`Fetch.fulfillRequest` 而不是 `Fetch.failRequest`、引擎状态在 `settings.ok` 里）来自并行模块设计文档里「走查脚本赖以成立的几个机制」一段的探针实跑记录（`engine/design/engine-gui-project-modules/00-decisions.md`；该文仍在改、行号会漂，按这段加粗小标题找），本轮只读未改；本轮设计者没有另跑探针，实施者写脚本时以自己的探针复核一遍。

1. 单文件 `engine/design/engine-gui-project-opensource/verify-vue.mjs`；只用 Node 内建模块（`node:fs`、`node:path`、`node:os`、`node:child_process`、全局 `fetch` 与 `WebSocket`）加无头 Edge（本机 `C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe`，2026-12-19 确认存在；Node v22.22.3 自带全局 `WebSocket`）。零新依赖，不动 `package.json` 与 `package-lock.json`。
2. 用 `import.meta.url` 定位仓库根（脚本在 `engine/design/engine-gui-project-opensource/` 下，上溯三级），在任何工作目录下都能跑。
3. 隔离的临时实例：临时目录 `fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-os-verify-'))`，下设 `home/` 与 `fixtures/`；实例是子进程 `node engine/gui/server.js --port 0`，环境变量 `USERPROFILE` / `HOME` 指到 `home/`（注册表与设置都按家目录定位，`engine/gui/lib/registry.js:10-11`、`engine/gui/lib/engine.js:16`；先例 `engine/gui/test/gui.test.js:12-14`）。启动日志在 `--port 0` 时打印的是 `http://127.0.0.1:0/`（`server.js:746`、:757），真实端口按子进程 PID 查 `netstat -ano -p TCP` 的 `LISTENING` 行，15 秒查不到记 `[FAIL]` 并走收尾。拿到端口先核对不是 47730，全程不连 47730。
4. 启动前预写 `home/.ai-project-engine/settings.json` 为 `{"onboarded": true, "lang": "zh-CN"}`（跳过首启向导 `engine/gui/src/App.vue:24`、固定语言 `server.js:744-745`，用 Node 写 UTF-8 无 BOM）。前置检查 `engine/gui/www-dist/index.html` 存在（`server.js:48`），不存在就提示先构建并 exit 1，脚本不自己构建。
5. 无头 Edge：`--headless=new`、`--user-data-dir=<临时目录>`、`--remote-debugging-port=0`（端口从 `<user-data-dir>/DevToolsActivePort` 第一行读）、`--window-size=1440,900`，另带 `--no-first-run --no-default-browser-check --disable-extensions --disable-sync --disable-component-update --disable-background-networking`。经 DevTools 协议驾驭：页面目标按 URL 选、不取「第一个 page」（全新 profile 下 Edge 自带后台页），导航后以「URL 以实例地址开头」复核；每条协议命令带 15 秒超时；全局看门狗到点按 PID 结束两个子进程并 exit 1。
6. 夹具全部经 `POST /api/projects/wizard` 孵化到 `fixtures/` 下，再直接写盘补信号；需要「未登记」的夹具用 `DELETE /api/projects/:id` 摘掉登记、目录保留。服务端每次请求读盘，不用重启。
7. 期望值不硬编码：界面文案从 `engine/gui/src/lang/{zh-CN,en}.mjs` 导入后插值；数据期望从同一端点回读后自算。
8. 逐行打印 `[ok] OSV-xx 说明` / `[FAIL] OSV-xx 说明——实际值 / 期望值`；全过 exit 0，任一失败 exit 1。**例外**：比对内容是本机 git 用户名的行（OSV-19）不回显文本，只写「相等」或「不相等」。
9. 截图存 `engine/design/engine-gui-project-opensource/verify-shots/`（每个场景至少一张，文件名带行号）。**截图不入库**：根 `.gitignore:12-13` 已有 `engine/design/*/verify-shots/` 的忽略条目（主会话 2026-12-19 加的），画面里是本机真实的路径，可重新生成，不提交。**隐私**：许可证步的截图一律在把版权人输入框换成占位符之后拍（输入框初值是本机 git 用户名，可能是真实姓名，见 D-OS-9）。收尾：Edge 与临时实例两个进程都记下 PID，**只按 PID 结束**，任何退出路径（含异常、看门狗）都执行——Edge 先发 `Browser.close`，5 秒没退再 `kill()` 子进程句柄；实例 `kill()`；两个进程都退出后再删临时目录，删不掉隔 0.3 秒重试几次。不按进程名结束任何进程。

**响应改写的写法**（识别中、失败两个状态在真实服务上没有确定构造，要靠 DevTools 的 `Fetch` 域）：`Fetch.enable` 拦 `*/api/projects/detect-open-source*` 与 `*/api/projects/*`（按阶段切）；拖住 = 收到事件先不回包，稍后 `Fetch.continueResponse`；出错 = `Fetch.fulfillRequest` 回 `responseCode: 500` 与体 `{"ok": false, "error": "<短句>"}`（不用 `Fetch.failRequest`，那是网络层失败，走不到 `api.js` 的短句分支）；处理器整体包 `try / catch`，出错也要放行并记一条 `[FAIL]`，否则页面的那个请求会永远挂着。

**夹具**（走查用到的界面元素 id 见 D-OS-21 的 id 表）

| 夹具 | 做法 | 用途 |
|------|------|------|
| F-A | 孵化 `<前缀>-open-a`，根目录写入 `LICENSE`（占位内容）并登记 | 许可证文件识别 |
| F-B | 孵化 `<前缀>-pkg-b`，根目录写入 `package.json`，内容 `{"license": "Apache-2.0"}`，登记 | `package.json` 识别 |
| F-C | 孵化 `<前缀>-none-c`，登记 | 无信号 |
| F-D / F-E | 孵化后 `DELETE` 摘掉登记（目录保留）；F-D 根目录写入 `LICENSE`，F-E 什么都不加 | 添加表单的预勾与提交。**每次「新登记」的提交前都先 `DELETE` 一次**（已登记就先摘掉），保证验的是新登记而不是已存在条目的覆盖分支 |
| F-F | OSV-22 经界面向导建出的开源项目（MIT，占位符版权人） | 文档树（OSV-27） |

**断言清单**

| 行 | 断言 |
|----|------|
| OSV-01 | 实例与页面就绪：端口不是 47730；`GET /api/settings` 响应里的 `settings.ok` 为真（外层 `ok` 只表示请求成功，`server.js:370`、`:91-114`）；`document.title` 以 `gui.app.title` 开头——浏览器形态不改标题（`isTauri` 为假时 `syncTitle` 直接返回，`engine/gui/src/App.vue:42-43`、`src/native.js:5`），静态串在 `engine/gui/index.html:7` |
| OSV-02 | 列表卡：F-A 的卡片有 `.os-chip`，文字 = `gui.list.osChip`，`title` = `gui.list.osTipFile` 代入 `LICENSE`；F-C 的卡片没有 `.os-chip` |
| OSV-03 | 列表卡：F-B 的卡片 `.os-chip` 的 `title` = `gui.list.osTipPkg` 代入 `Apache-2.0` |
| OSV-04 | 详情页头：进入 F-A，`.project-head .os-chip` 存在且文字、`title` 与列表卡一致 |
| OSV-05 | 详情页头：点 `#detail-os-btn`，`#detail-os-edit` 在档，三个单选在档，选中「自动识别」（`#detail-os-auto`），`#detail-os-state` = `gui.detail.osStateAutoOpen` 代入 `LICENSE` |
| OSV-06 | 选「不开源」（`#detail-os-closed`）点 `#detail-os-save`：面板收起、提示 = `gui.detail.osSaved`、芯片消失、钮文字 = `gui.detail.osBtnManual`；回读总览 `isOpen` 为假、来源 `manual`；`home/.ai-project-engine/projects.json` 里该条目 `openSource` 为 `false` |
| OSV-07 | 改选「自动识别」保存：芯片回来、钮文字 = `gui.detail.osBtn`；回读来源 `license-file`；登记表文件里该条目不再有 `openSource` |
| OSV-08 | 取消不保存：改单选后点 `#detail-os-cancel` → 面板收起、回读不变 |
| OSV-09 | 保存失败（`Fetch` 把这条 PATCH 改写成 400）→ 提示 = `gui.detail.osFailed` 代入服务端短句、面板保持展开 |
| OSV-10 | 添加表单：路径填 F-D → `#add-os-check` 勾上，`#add-os-hint` = `gui.add.osHintFile` 代入 `LICENSE` |
| OSV-11 | 添加表单：路径填 F-E → 未勾，`#add-os-hint` = `gui.add.osHintNone` |
| OSV-12 | 添加表单：识别中（`Fetch` 拖住识别请求）→ `#add-os-hint` = `gui.add.osDetecting`、复选框未勾；放行后变成 OSV-10 的终态 |
| OSV-13 | 添加表单：识别失败（`Fetch` 改写成 500）→ 未勾，`#add-os-hint` = `gui.add.osHintFailed` 代入短句 |
| OSV-14 | 添加表单：先确认 F-D 不在登记表里；不改预勾直接提交 → 回列表；登记条目没有 `openSource`；卡片有 `.os-chip` |
| OSV-15 | 添加表单：先 `DELETE` 摘掉 F-D 的登记（上一步已登记），再填同一路径 → 仍预勾；取消预勾后提交 → 条目 `openSource` 为 `false`，卡片没有 `.os-chip`（手动不开源盖过许可证文件）。这一步验的是新登记 |
| OSV-16 | 添加表单：F-E 手动勾选后提交 → 条目 `openSource` 为 `true`，卡片 `.os-chip` 的 `title` = `gui.list.osTipManual` |
| OSV-17 | 向导第 1 步：`#wiz-os-check` 在档未勾，`#wiz-os-hint` = `gui.wiz.osHint`，步骤条三段文字 = 现有三键 |
| OSV-18 | 勾上开关：步骤条变四段 = `gui.wiz.stepBasic / step2License / step3Stacks / step4Preview`；点「下一步」进入许可证步（`#wiz-license-panel` 在档） |
| OSV-19 | 许可证步：`#wiz-license-mit` 选中；`#wiz-copyright` 的值与 `GET /api/engine/catalog` 的 `gitUserName` 相等（为 `null` 时 `#wiz-copyright-missing` 显示 `gui.wiz.gitNameMissing`）——输出只写相等 / 不相等；`#wiz-tagline` 为空或等于想法描述首行。**断言完先把 `#wiz-copyright` 换成占位符版权人，再截图** |
| OSV-20 | 许可证步：清空版权人 → `#wiz-copyright-err` = `gui.wiz.holderRequired`，「下一步」禁用；填回占位符后恢复 |
| OSV-21 | 预览步：`#wiz-os-files` 与 `#wiz-os-row` 两行 = `gui.wiz.osFiles` / `gui.wiz.osFilesValue` 与 `gui.wiz.osRow` / `gui.wiz.osRowValue`（代入所选许可证与占位符版权人） |
| OSV-22 | 确认创建（F-F）：落盘四份文件、没有 `.gitignore`、`LICENSE` 版权行含占位符版权人；登记条目无 `openSource`；跳到新项目详情，页头有 `.os-chip`；提示 = 按响应的 `report.status` 选用 `gui.wiz.createdRefused` 或 `gui.wiz.created`（代入 `gui.wiz.andActivated` / `gui.wiz.skeletonOnly` 与仓根），后面接 `gui.wiz.createdOs` |
| OSV-23 | 回归：不勾开关走完向导 → 四份文件都不存在，提示不含 `gui.wiz.createdOs` |
| OSV-24 | 切 en（`PUT /api/settings {lang:"en"}` 后重进列表与详情）：卡片芯片文字 = en 的 `gui.list.osChip`，面板三个单选与说明行 = en 值且不含中文；验完切回中文 |
| OSV-25 | 不可读行：把 F-B 的目录改名移走、刷新 → 卡片只有「不可读」芯片、没有 `.os-chip`，不报错；还原 |
| OSV-26 | 已登记路径再提交：F-E 已在登记表，添加页填 F-E（识别无信号、复选框未勾 = 没改）直接提交 → 回读条目 `openSource` 仍为 `true`（不带字段，已存在条目上的手动标注不被冲掉）。这一步验的就是已存在条目的分支（`engine/gui/lib/registry.js:42-46`） |
| OSV-27 | 文档树（D-OS-31）：进 F-F 详情页「文档」——第一个 `.tree-head` 的文字 = 回读 `GET /api/projects/:id/docs` 的 `sections[0].title`；第一个 `.tree-section` 里的 `.tree-item` 恰是 `README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md` 四个（`title` 属性 = 路径，次序如此）；回读里别的节都不含 `README.md` |

### D-OS-28 WinUI 冒烟行表与反向验证

**冒烟行表**（接在第七期（PM 段，v2 新增）之后作为第八期；行号 `OS-01` 起；新增 `--osonly` 反向验证开关，跳过前面七期（A–N、P3、S、P5、P6、PM）直接跑本段；`tools/smoke-ui/Program.cs` 头注补一段第八期说明，README 的冒烟说明同步）

**夹具**（全部建在隔离的创建位置下；驱动可经服务端接口孵化、摘登记、直接写盘补信号，手法同 P3 段建 F2 的做法，`tools/smoke-ui/Program.cs:3327-3349`）

| 夹具 | 做法 | 用途 |
|------|------|------|
| WF-A `os-open` | 经服务端向导孵化（`openSource:true`、MIT、占位符版权人） | OS-02、OS-03、OS-05~OS-12、OS-27、OS-28 |
| WF-B `os-pkg` | 向导孵化（不开源）后直接写盘 `package.json`，内容 `{"license": "Apache-2.0"}` | OS-02、OS-04、OS-29 |
| WF-C `os-plain` | 向导孵化（不开源），什么都不加 | OS-02、OS-03 |
| WF-D `os-lic` | 向导孵化（不开源）→ `DELETE /api/projects/:id` 摘掉登记（目录保留）→ 写盘 `LICENSE`（占位内容） | OS-14、OS-16、OS-17 |
| WF-E `os-nolic` | 向导孵化（不开源）→ `DELETE` 摘掉登记 | OS-15、OS-18、OS-19 |
| WF-G `os-ui` | OS-25 经界面向导建出的开源项目（Apache-2.0，占位符版权人） | OS-25 |
| WF-H `os-plain2` | OS-26 经界面「不勾开关」孵化 | OS-26 |

| 行 | 断言（「上屏」= 元素在树上且文本正确，「消失」= 已从树上消失，「回读」= 服务端状态核对） |
|----|------|
| OS-01 | 守卫：实例归属（`effectiveRoot` = 发布闭包引擎根）、创建位置已指向隔离目录、界面语言回读为中文 |
| OS-02 | 夹具回读：经服务端孵化 WF-A~E 五个——`os-open` 落盘四文件且总览行 `openSource` 形状正确；`os-pkg` 总览行来源 `package-json`；`os-plain` 无信号；`os-lic`、`os-nolic` 已摘掉登记（登记表里没有、目录还在），`os-lic` 根目录有 `LICENSE` |
| OS-03 | 列表卡：`os-open` 卡芯片行含 `PageList.OsChip`；`os-plain` 卡不含 |
| OS-04 | 列表卡：`os-pkg` 卡含 `PageList.OsChip` |
| OS-05 | 进 `os-open` 详情：`DetailChips` 含 `PageList.OsChip`；`DetailOsBtn` 在树上且文字 = `PageDetail.OsBtn`；`DetailOsEdit` 不在树上 |
| OS-06 | 点 `DetailOsBtn`：`DetailOsEdit` 展开，三个单选钮在档（可读名 = `PageDetail.OsOptAuto / OsOptOpen / OsOptClosed`），选中「自动识别」，`DetailOsStateText` = `PageDetail.OsStateAutoOpen` 代入 `LICENSE` |
| OS-07 | 选「不开源」点 `DetailOsSaveBtn`：面板消失、消息条 = `PageDetail.OsSaved`、`DetailChips` 不含开源芯片、钮文字 = `PageDetail.OsBtnManual`；回读 `isOpen` 为假、来源 `manual` |
| OS-08 | 返回列表并刷新：该卡芯片行不再含 `PageList.OsChip` |
| OS-09 | 详情改选「开源」保存：`DetailChips` 重新含开源芯片；回读来源 `manual`、`isOpen` 为真 |
| OS-10 | 改选「自动识别」保存：回读来源 `license-file`；隔离家目录的登记表文件里该条目没有 `openSource` 键 |
| OS-11 | 取消不保存：改单选后点 `DetailOsCancelBtn` → 面板消失、回读不变 |
| OS-12 | 保存失败：面板展开期间经服务端 `DELETE` 掉该项目，再点保存 → 消息条 = `PageDetail.OsFailed` 代入服务端短句、面板保持展开。随后经服务端 `POST /api/projects` 把 `os-open` 重新登记回来（不带 `openSource`，仍走自动识别），后面的行还要用它 |
| OS-13 | 添加页手动表单：`AddOsCheck` 在档未勾；`AddOsHint` 不在树上 |
| OS-14 | `AddRootBox` 填 `os-lic` 路径 → `AddOsCheck` 勾选，`AddOsHint` = `PageAdd.OsHintFile` 代入 `LICENSE` |
| OS-15 | 换成 `os-nolic` 路径 → 未勾，`AddOsHint` = `PageAdd.OsHintNone` |
| OS-16 | 换回 `os-lic` 路径（未登记）、不改预勾点 `AddSubmitBtn` → 回列表；回读登记条目无 `openSource`；卡片含 `PageList.OsChip` |
| OS-17 | 经服务端 `DELETE` 摘掉 `os-lic` 的登记（上一步已登记）→ 再进添加页填同一路径：仍预勾，取消勾选再提交 → 回读条目 `openSource` 为 `false`；卡片不含 `PageList.OsChip`。这一步验的是新登记 |
| OS-18 | `os-nolic` 路径（未登记）：未勾状态下手动勾选再提交 → 回读条目 `openSource` 为 `true`；卡片含 `PageList.OsChip` |
| OS-19 | 已登记路径再提交：`os-nolic` 已在登记表，添加页填它（识别无信号、复选框未勾 = 没改）直接提交 → 回读条目 `openSource` 仍为 `true`。这一步验的就是已存在条目的分支 |
| OS-20 | 向导第 1 步：`AddWizOsCheck` 在档未勾，`AddWizOsHint` = `AddWiz.OsHint`；三枚胶囊 `AddWizStep1/2/3` 文字同现状；`AddWizStepLicense` 不在树上 |
| OS-21 | 勾上 `AddWizOsCheck`：`AddWizStepLicense` 上屏，四枚胶囊文字依次 = `AddWiz.StepBasic / Step2License / Step3Stacks / Step4Preview`；点下一步 → `AddWizLicensePanel` 上屏 |
| OS-22 | 许可证步：`AddWizMitRadio` 选中；`AddWizCopyrightBox` 的文本与 `GET /api/engine/catalog` 的 `gitUserName` 相等（为 `null` 时 `AddWizGitNameMissing` 上屏）——**这一条的失败详情只写「相等 / 不相等」，不回显输入框文本**；断言完先把输入框换成占位符版权人再往下走 |
| OS-23 | 清空版权人 → `AddWizCopyrightErr` = `AddWiz.HolderRequired`，`AddWizNextBtn` 禁用；填回占位符后恢复可用 |
| OS-24 | 选 `AddWizApacheRadio`、填占位符版权人与一句话简介 → 下一步进选栈步（`AddWizStep2Body` 上屏）→ 再下一步进预览：`AddWizPreview` 的文本含 `AddWiz.OsFiles`、`AddWiz.OsFilesValue` 与 `AddWiz.OsRow` 代入 `Apache-2.0` 和版权人 |
| OS-25 | 确认创建（`os-ui`）：回读四文件落盘（`LICENSE` 为 Apache 全文、`README.md` 含 Apache 徽章）、无 `.gitignore`、登记条目无 `openSource`；直达详情，`DetailChips` 含开源芯片；消息条含 `AddWiz.Created` 与 `AddWiz.CreatedOs` |
| OS-26 | 回归：不勾开关孵化 `os-plain2` → 四文件都不存在；消息条不含 `AddWiz.CreatedOs` |
| OS-27 | 文档树（D-OS-31）：进 `os-open` 详情、文档区滚入视口——第一个 `DocsTreeSection` 的名字 = 回读 `GET docs` 的 `sections[0].title`，紧随其后的 `DocsTreeItem` 依次是 `README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md`（根目录文件不显示组行；回读里这一节只有这四个文件） |
| OS-28 | 切 en：`os-open` 卡芯片含 en 的 `PageList.OsChip`；详情三个单选可读名 = en 值，`DetailOsStateText` = en 值且不含中文；切回中文 |
| OS-29 | 不可读行：把 `os-pkg` 目录改名移走 → 卡片芯片只有 `PageList.Unreadable`；还原 |
| OS-30 | 收尾：七个夹具项目（`os-open`、`os-pkg`、`os-plain`、`os-lic`、`os-nolic`、`os-ui`、`os-plain2`）逐个 `DELETE`，回读登记表里不再有它们；创建位置守卫还原 |

- **不覆盖的项（如实登记）**：悬停说明（UIA 不暴露）；添加页的「识别中」与「识别失败」两个形态（本机回环请求毫秒级完成，驱动拦不了；同一逻辑由 Vue 走查的 OSV-12、OSV-13 覆盖）。归真机清单的视觉项照 README 的边界说明。
- **隐私**：冒烟的任何留档（失败详情、日志、截图）里不出现本机 git 用户名——OS-22 是唯一读到它的行，按上面的写法处理。
- **期望值来源**沿既有口径（`Program.cs` 头注 :181-183）：界面文案取串表当前语言的值，数据由驱动自己回读同一端点。

**反向验证清单**（README「冒烟断言的边界」：新断言要拿改动前的构建跑同一驱动，必须恰好失败在新增项上）

| 对象 | 做法 | 预期 |
|------|------|------|
| WinUI 冒烟 | 用**改动前**的发布目录跑新驱动的 `--osonly` | OS-01 过（守卫与功能无关），OS-02 起全部红，且不崩 |
| Vue 走查 | 脚本先于 Vue 实现编写，在「后端已合、前端未改」时跑一次 | OSV-01 过；OSV-02 起全部前端行红 |
| 识别函数 | 临时让 `detectOpenSource` 恒返回无信号 | BT-OS-03、05 全是反向断言仍绿；BT-OS-07 含正向 BOM 断言，会红；BT-OS-01、02、04、06 的正向断言与 BT-OS-15 的「总览行开源、来源 `license-file`」也红（识别恒返回无信号；`10-impl-backend.md` 另记 BT-OS-11、12、13 也因断言自动识别结果而红）；其余绿 |
| 闭源词表 | 临时把第 1 条的词表缩回只有 `UNLICENSED` | BT-OS-24~28 的「带 `LICENSE` 文件」与「不带」两组断言全红（共 10 处：词表少了之后 `NONE` 等落到第 3 条判开源，「不带 → 不开源」也不成立）；其余绿 |
| 去 BOM | 临时去掉解析前的去 BOM | 只有 BT-OS-07 的 BOM 断言红 |
| 不覆盖 | 临时去掉 `scaffoldOpenSource` 的存在性判断 | 只有 BT-OS-21 红 |
| 校验先于落盘 | 临时把许可证校验挪到骨架之后 | BT-OS-18 的「目录没被创建」断言红 |
| 手动优先 | 临时跳过总览里的手动分支 | BT-OS-12 的手动断言、OSV-06、OSV-07、OS-07 红 |
| 只增不改 | 临时在总览行里删掉一个现有字段 | BT-OS-12 红，既有 `gui.test.js` 的总览断言同时红 |
| 许可证指纹 | 临时把 MIT 权限段删掉一个词 | BT-OS-35 的整文件 SHA-256 断言红，BT-OS-15 的第 5、7、9 行分段 SHA-256 断言也红（BT-OS-15 不只查片段）；只查片段的断言拦不住，这正是要加指纹的理由 |
| 文档树新节 | 临时把仓根文档并回「引擎手册」一节（退回旧行为、不设新节） | BT-OS-29、31、34 与 OSV-27、OS-27 红（**OSV-27 的红行未在 Vue 走查复跑——Vue 实施记录 `11-impl-vue.md` §5 已如实登记；同源断言 OS-27 在 WinUI 侧已证明会红**）（BT-OS-30 不看节标题、BT-OS-32 验搜索、BT-OS-33 验白名单，均仍绿；既有 P3-02 与 `docs.test.js` 的树断言只认节数与回读，仍绿）；若只把四个名字都并进引擎手册节、不删它们，则只有 BT-OS-29、31 红 |
| 串表对账 | 临时把串表里一个新键的 en 值改一个字符 | `check-res-keys.mjs` 的 R6 红 |

### D-OS-29 DR-03 文档同步清单（同一交付内完成）

| 文件 | 要改的地方 |
|------|-----------|
| `README.md`（仓库根） | 「核心特性」里工作台那一条（:31）补上「开源标记（自动识别 + 手动标注）」「孵化向导可生成开源架子」「文档树按项目文档 / 引擎手册 / profile 分组」。版本号与徽章不在本模块范围，发版时按 `RELEASING.md` 走 |
| `engine/gui/README.md` | 结构块的 `lib/registry.js` 一行（:10）加「开源手动标注」，`lib/docs.js` 一行（:11）加「根目录约定文档单独成节」，并新增 `lib/opensource.js` 一行；列表页与详情页说明（:34-38）加开源标签与「开源标注」；API 表的登记一行（:49）与改备注 / 改绑一行（:50）改成 `{root, note?, openSource?}` 与 `{note?, root?, openSource?}`，文档端点一行（:57）补「树按项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile 分节」，并新增识别端点一行；「注册表不是第二事实源」（:21）补一句手动标注的定位。测试一节写的例数（:74-75）与实际不符（v1.2 复核实跑为 64 与 102），一并按实际数字修正 |
| `engine/gui-winui/README.md` | 工程结构八处：`EngineApi.cs`（:25）、`EngineApi.Project.cs`（:26）、`EngineApi.Docs.cs`（:27）、`EngineApi.Stacks.cs`（:28-29）、`ProjectListViewModel.cs`（:51-52）、`ProjectDetailViewModel.cs`（:53）、`IncubateWizardViewModel.cs`（:63）、`Controls/IncubateWizard.xaml(.cs)`（:101-102）补上新端点、新类型、「页头四个写操作」「三步，开源时四步」「树四种形态」；元素级冒烟说明的分期行（:133-143）加「第八期 OS-01…OS-30」一段 |
| `engine/manual/04-workbench.md` | 界面导览表的「项目列表」「项目详情」两行（:16-17）加开源标签；**「文档浏览与编辑」（:35-36）的分组描述从两组改成三组**——项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile，并写明 README、CONTRIBUTING、RELEASING 能看不能就地改、CLAUDE.md 可改（这是影响所有项目的行为变化，D-OS-31）；「新项目孵化向导」（:46）的三步说明加开源开关、许可证步骤与四份文件，并点明这四份在详情页「文档」里能直接读；「排障速查」（:55-57）加一条「开源标签不对 → 详情页头点『开源标注』手动改」 |
| `engine/manual/05-new-project.md` | 路线 A（:13-17）加开源选项一句；「已有项目的文档检查」（:53-59）加一句：工作台会自动识别开源许可证并显示标签，识别不准到详情页头手动标注 |
| `engine/gui/lib/docs.js` | 文件头注释第 4 行的范围描述点名「项目文档（根目录）」一节（代码注释，随 D-OS-31 的改动一起交） |
| `engine/gui-winui/Infrastructure/EngineApi.Docs.cs` | 两处注释（:15-16 引的 `lib/docs.js:61-90`、:19 的「三种形态如『引擎手册（engine/）』」）改成四种形态并更新行号（代码注释，随 D-OS-31 的改动一起交） |
| `engine/gui-winui/tools/smoke-ui/Program.cs` | 头注补第八期（代码注释，随冒烟行一起交）。P3 段头注「树两节与全部文件项 = 回读」（:54）仍成立，不改 |

不改的：`CONTRIBUTING.md`（门禁命令没变）、`RELEASING.md`、`engine/manual/README.md`（章节内容描述没变）、`engine/manual/02-concepts.md` 与 `08-maintenance.md`（铁律原文没变）、历史设计文档（`engine/design/engine-gui-winui-native/12-design-p3.md`、`29-summary-p2-p6.md`、`gate1-p2-p6.md`——里面关于文档树的记录是当时验收的实况，不回改）。`engine/INDEX.md` 的模块状态由主会话维护，本模块不写。

### D-OS-30 风险、边界与不做的事

**风险**

| 风险 | 应对 |
|------|------|
| `npm init` 默认写入的 `license: "ISC"` 会被识别成开源（已知误报） | 悬停说明写明依据来自 `package.json`；手动标「不开源」即可，D-OS-2 已登记 |
| 专有许可证也放在 `LICENSE` 文件里，会被识别成开源 | 不读正文是定下的取舍；手动标「不开源」纠正 |
| 闭源词表只收六个词，表外的写法（如 `Custom`、`EULA`）仍会按第 3 条判开源 | 悬停说明写明依据值，一眼能看出不是自己选的；手动标「不开源」纠正；词表是一张常量表，扩充只改一行加一行测试 |
| 手动标注是登记表里的第二份声明，可能过时 | 只在用户明确操作时写入；向导与添加表单「不管」时都不写；钮文字带「· 手动」提示覆盖存在 |
| `gitUserName` 每次打开向导都起一个 git 进程（Windows 上几十毫秒），进程可能卡住 | `spawnSync` 带 3 秒超时，超时按「读不到」处理（D-OS-9）；不加缓存，避免停在旧值 |
| 走查与冒烟的留档（截图、失败详情、日志）带出本机 git 用户名 | 截图在换成占位符之后拍，比对行只输出相等 / 不相等（D-OS-27、D-OS-28） |
| **文档树新增第一节，影响所有已登记项目（行为变化）** | 有 `engine/` 手册的项目多出一节（仓根的 `README.md` / `CLAUDE.md` 从「引擎手册（engine/）」挪到新的一节）；没有 `engine/` 手册、只有仓根文档的项目仍是一节，那一节改标题为「项目文档（根目录）」；两端客户端零改动，既有 P3-02 与 `docs.test.js` 的断言逐条核过仍成立（D-OS-31）；更新记录与手册都写明 |
| v2 已交付并提交（`6a213a2`），`server.js`、Vue / WinUI 客户端与冒烟的行号已变 | 本版（v1.2）已按 v2 交付后的代码逐条复核全文行号：v2 新增了功能模块区（Vue `ModulesSection.vue`、WinUI `Views/Sections/ModulesSection.xaml(.cs)`）、`moduleLayout` 设置键、`pipeline.js` 的模块聚合与冒烟第七期 PM 段；复核时也确认现行代码早于 v2 就有页头条件钮「重新激活」与向导想法导入，本版一并按现行结构写进 D-OS-20、D-OS-23、D-OS-24。实现只在现有结构上追加分支（`BuildChips`、`PreviewRows`、步进函数不改签名），串表只追加不重排 |
| WinUI 现有两个向导文件有被压行的语句 | 实施只追加分支、不顺手重排，注释单独成行 |
| Vue 客户端已退出发布线（`engine/gui-winui/README.md:10`） | 按定案两端都做；Vue 侧改动不进发布闭包，`server.js` 的改动随 WinUI 发布，所以发布态隔离冒烟必跑 |
| 生成的文件是草稿 | `RELEASING.md` 开头写明是草稿；`README.md` 的仓库地址留给用户替换 |
| 许可证模板不构成法律意见 | 只提供官方文本与常见约定，D-OS-12 已写明 |

**边界**

- 自动识别只看项目根目录；只认三个词干、五种扩展名；只读 `package.json` 的 `license` 一个键——`private` 不读、不参与判定（§3 Q1）。
- 孵化只支持 MIT 与 Apache-2.0 两种许可证（用户定案）。
- 模板是中文；`LICENSE` 是官方英文原文，逐字节不变。
- 标注改动不进操作历史。
- 文档树「项目文档（根目录）」的名单是封闭的四个文件名，不递归、不认子目录。

**不做的事**（后续增量再议）

按开源筛选或排序项目、汇总带里的开源计数、批量标注、给已登记项目补开源架子的命令、其它许可证、英文模板、读许可证正文、识别子目录与 `LICENSES/` 目录、双许可证、只认 SPDX 表达式形态的 `license` 值、闭源声明的独立状态与文案（§3 Q9）、生成 `.gitignore` / `NOTICE` / `CODE_OF_CONDUCT.md` / `CHANGELOG`、CI 与 Release 徽章、把仓根其它约定文档纳入文档树（§3 Q7）、把 `engine/gui/src/views/AddView.vue` 现有的硬编码中文迁进字典。

### D-OS-31 文档树新增第一节「项目文档（根目录）」（用户拍板：本轮顺手修）

- **现状与问题**：`engine/gui/lib/docs.js` 的 `docTree`（:61-90）把仓根的 `README.md`、`CLAUDE.md` 点名并进「引擎手册（engine/）」一节（:69-76）——项目自己的说明挂在引擎手册的标题下；`collectMd`（:21-32）只递归 `engine/` 与链内 profile 目录，仓根其它 `.md` 不进文档树。搜索同病：`searchDocs` 的仓根清单也是这两个名字（:185-187），所以 `CONTRIBUTING.md`、`RELEASING.md` 既看不到也搜不到。本模块孵化出的开源项目会让这个问题更常见：四份开源文件里三份是仓根的 `.md`。
- **决策**：
  1. 新增服务端文案键 `srv.docs.projectDocs`：zh「项目文档（根目录）」、en「Project docs (repo root)」（D-OS-16）。
  2. 文档树**第一节**（排在「引擎手册（engine/）」之前）用它作标题，文件是仓根**实存**的约定文档，按固定次序 `README.md` → `CLAUDE.md` → `CONTRIBUTING.md` → `RELEASING.md`；仓根一个都没有时不产生这一节（不出空节）。
  3. 「引擎手册（engine/）」一节从现在起只放 `engine/` 目录下收集到的文件；标题键 `srv.docs.engineManual` 与两语言文案不变（`engine/cli/lib/lang/zh-CN.js:326`、`en.js:326`）。
  4. `searchDocs` 的仓根清单改用同一份名单——树里列得到的，搜索就搜得到。
  5. 编辑白名单（`EDIT_PREFIXES / EDIT_EXACT`，`engine/gui/lib/docs.js:93-96`）**不动**：`CLAUDE.md` 仍可就地编辑，`README.md` / `CONTRIBUTING.md` / `RELEASING.md` 只读（`E-DOC-1`）。
  6. 实现形态：`docs.js` 顶部一个常量 `ROOT_DOC_NAMES = ['README.md', 'CLAUDE.md', 'CONTRIBUTING.md', 'RELEASING.md']`，`docTree` 与 `searchDocs` 共用；引擎手册一节的文件只来自 `collectMd(root, 'engine', …)`。
- **名单为什么是这四个、为什么封闭**：`README.md`、`CLAUDE.md` 是现状已有的两个；`CONTRIBUTING.md`、`RELEASING.md` 是开源架子会生成的两份（D-OS-13、D-OS-15），不进树等于生成了却读不到。不做成「仓根全部 `.md`」：项目根目录常有临时笔记、迁移说明之类的一次性文件，全列进树会把这一节变成杂物堆，封闭名单也才好测。`CHANGELOG.md`、`SECURITY.md`、`CODE_OF_CONDUCT.md`、`AGENTS.md`、`LICENSE`（不是 `.md`）本轮不进名单，列在 §3 待定事项 Q7。
- **为什么排第一**：打开一个项目的详情页，最先要读的是这个项目自己的说明，引擎手册是参考资料。
- **两端客户端不用改代码**：Vue `engine/gui/src/components/DocsSection.vue:245-249` 与 WinUI `ViewModels/DocsSectionViewModel.cs:82-111` 都按服务端给的节标题逐行渲染，不认标题内容；WinUI DTO `DocTreeSection(string Title, List<string> Files)` 形状不变（`Infrastructure/EngineApi.Docs.cs:20`）。两端各加一条走查 / 冒烟行（OSV-27、OS-27）。新节标题不会与 profile 节重名（profile 节标题是「profile 名 + 括注」，`docs.js:84`），Vue 的 `v-for` 以标题作键（`DocsSection.vue:245`）不受影响。
- **`doccenter.js` 里同名的「引擎手册」不受影响**：`engine/gui/lib/doccenter.js:60` 的 `title: '引擎手册'` 是老文档中心页根页签的名字（`/dc/api/roots`，:57-70、:74-81），与文档树的节标题无关，本轮不动。
- **行为变化（影响所有已登记项目，不限于开源项目）**：有 `engine/` 手册的项目多出一节——仓根的 `README.md` / `CLAUDE.md` 从「引擎手册（engine/）」一节挪到新的第一节「项目文档（根目录）」；没有 `engine/` 手册的项目仍是一节，只是那一节的标题从「引擎手册（engine/）」换成「项目文档（根目录）」（两样都没有的项目仍然不出节）。已记进 D-OS-30 风险表与更新记录。
- **既有测试与断言逐个核过**：
  - `engine/gui/test/docs.test.js:117` 断言「有一节标题含『引擎手册』」：夹具写了 `engine/README.md`（:109），引擎手册一节仍在，照过；`:118-119` 的 profile 节断言不涉及；`:123` 的 `<h1>引擎手册</h1>` 是 `engine/README.md` 的正文标题，与节标题无关。
  - `engine/gui/test/doc-center.test.js` 没有文档树断言（全文只在 :184 的注释里提到「引擎手册原文」，测的是老文档中心的 `/dc/api/file`）。
  - WinUI 冒烟 P3-02 断言「节标题恰好 2 个、第一个 = 回读 `sections[0].title`、各行序列 = 回读」（`tools/smoke-ui/Program.cs:3423-3435`）：它的夹具 F2 是向导孵化的项目（仓根只有 `CLAUDE.md`）加一个激活的 profile，改后仍是两节、第一节仍等于回读，这一行不用改；头注 :54 的「树两节与全部文件项 = 回读」仍成立。F1（随发引擎根）的树一节一文件 `NOTICE.md` 不变——发布闭包的 `engine-root/` 下没有仓根文档（`engine/gui-winui/README.md:249-258`）。
  - Vue 侧没有文档树的自动化测试（`engine/gui/test/` 下涉及前端的只有 `i18n.test.mjs`）。
  - 全仓检索「引擎手册（engine/）」：代码里只有两份字典与 `EngineApi.Docs.cs:19` 的注释；其余命中是历史设计文档（`engine/design/engine-gui-winui-native/12-design-p3.md`、`29-summary-p2-p6.md`、`gate1-p2-p6.md`）里当时验收的实况，不回改。
- **新增测试**：后端 BT-OS-29~34（D-OS-26）；Vue 走查 OSV-27（D-OS-27）；WinUI 冒烟 OS-27（D-OS-28）。
- **DR-03**：`engine/manual/04-workbench.md:35-36` 的分组描述、`engine/gui/README.md:57`、`docs.js` 头注与 `EngineApi.Docs.cs` 两处注释（D-OS-29）。
- **备选**：① 维持现状、只在风险表登记——用户已拍板顺手修；② 列仓根全部 `.md`——见名单理由；③ 新节排在引擎手册之后——对既有断言同样成立，只是阅读次序不如排第一。
- **影响面**：`engine/gui/lib/docs.js`、两份服务端字典各一键、`engine/gui/test/docs.test.js`、`EngineApi.Docs.cs` 两处注释、两端各一条走查 / 冒烟行、手册与 README 若干行。

## 2. 枚举池

| 枚举 | code | label（zh / en） | 出处 |
|------|------|-----------------|------|
| 开源依据来源 `openSource.source` | `manual` | 手动标注 / manual | D-OS-5 |
| 同上 | `license-file` | 许可证文件 / license file | D-OS-2 |
| 同上 | `package-json` | package.json 的 license / package.json license | D-OS-2 |
| 同上 | `null` | 没信号或闭源声明，不显示标签 / no signal or closed-source declaration, no label | D-OS-2 |
| 手动标注 `openSource`（登记表条目） | `true` / `false` / 缺键 | 开源 / 不开源 / 未标注 | D-OS-3 |
| 孵化许可证 `license` | `MIT` | MIT | D-OS-8 |
| 同上 | `Apache-2.0` | Apache-2.0 | D-OS-8 |
| 向导错误码 | `E-WIZ-5` ~ `E-WIZ-8` | 见 D-OS-16 | D-OS-16 |
| 闭源词表（识别函数第 1 条的常量表；不是接口枚举，登记在此便于对账） | `UNLICENSED` / `NONE` / `PROPRIETARY` / `COMMERCIAL` / `CLOSED` / `ALL RIGHTS RESERVED` | 闭源声明 / closed-source declaration | D-OS-2 |

API 引用的枚举都在此表有定义，无重复；`openSource.source` 的三个非空值与 `null` 在两端界面上都有对应的文案键。

## 3. 待定事项（都给了默认选择）

| 编号 | 拿不准的点 | 默认选择 | 备选 |
|------|-----------|---------|------|
| Q1 | `package.json` 的 `private: true` 与许可证证据并存时怎么判。定案原文把「private」与 `UNLICENSED` 并列，字面上可以读成「有 private 就不开源」 | **按证据判开源**，`private` 不参与判定（D-OS-2）。`private: true` 只管「不发到 npm」，应用型开源项目（前端工程、桌面应用）普遍这么写，目的是防止误发；按字面判会让这类项目全部不显示开源标签。本仓 `engine/gui/package.json:4-5` 就是 `private: true` 与 `license: MIT` 并存的写法——只当写法示例，不当项目实例：识别只读**项目根**的 `package.json`，本仓根目录没有它，登记后走的是第 2 条的许可证文件 | `private: true` 一律判不开源。改动只在识别函数第 1 条加一个条件，测试 BT-OS-06 换断言 |
| Q2 | 四份开源文件用中文还是英文，还是跟随界面语言出两种 | **中文**（`LICENSE` 用官方英文原文）。参照本仓自己的 `CONTRIBUTING.md`、`RELEASING.md` 的写法 | 跟随服务端当前语言出中英两套模板：模板量翻倍，两套都要测 |
| Q3 | MIT 版权行的写法 | **来源页当前文本** `Copyright <年份> <版权人>`（`https://opensource.org/license/mit`，2026-12-19 实测） | 本仓 `LICENSE:3` 用的传统写法 `Copyright (c) <年份> <版权人>`。两者法律效果相同，只是习惯不同 |
| Q4 | 「一句话简介」在向导里是新字段还是从想法描述推 | **新增可选字段**，初值取想法描述第一行，用户可改 | 不加字段、只推：想法描述为空时 README 没有简介可用 |
| Q5 | Apache-2.0 的版权人写在哪 | **`README.md` 的 License 一节**（许可证正文没有留给项目填的位置） | 在 `LICENSE` 末尾追加填好的声明：那是改动许可证全文，不建议 |
| Q6 | 本轮没有执行的检查 | 见 §4 末尾「实跑与未跑项」 | — |
| Q7 | 文档树「项目文档（根目录）」的名单要不要再扩 | **本轮就是四个**：`README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md`（D-OS-31） | 再收 `CHANGELOG.md`、`SECURITY.md`、`CODE_OF_CONDUCT.md`、`AGENTS.md`：各加一个名字与一行测试，零风险；等真有项目用到再加 |
| Q8 | MIT 正文的引号形态：来源页用的是弯引号，传统纯文本多用直引号 | **照来源页，弯引号**（D-OS-12） | 换成直引号：法律效果相同，D-OS-12 的三段指纹与整文件指纹要重算 |
| Q9 | 闭源声明（`license` 是闭源词）与无信号在接口上同形——都是 `isOpen: false`、`source: null`，详情页头的说明行对两者都显示「没发现开源许可证」 | **保持同形**（用户修订指示：W-1 只改判定，界面不变） | 给闭源声明单独一个 `source` 值并加一句文案「package.json 声明为闭源」：接口与两端文案都要加，留待后续增量 |

## 4. Gate 1 对照与回应

### 4.1 设计侧自检

设计侧预检（`.claude/skills/design/SKILL.md:151-177` 的 S 系列）与产物质量项（`.claude/rules/engine-rules.md:34-44` 的 G1 系列）逐条对照。正式的 Gate 1 已由 validation 技能执行过一轮（`01-gate1-report.md`，判定 WARN），本节是设计执行者的自检，不代替它。

| 项 | 结果 | 证据 |
|----|------|------|
| S1 / G1-01 架构一致 | 通过 | 短决策轨没有独立架构文档；本模块不新增业务域、聚合根与库表映射，以 §0.5 的现状与 D-OS-1~11、D-OS-31 为准。DR-04 的四个触发条件（业务域清单、DDD 归类、聚合根清单、库表映射）都没碰到，不需要跑 `engine-cli doccenter` |
| S2 / G1-02 场景覆盖 | 通过 | §0.4 十二个场景逐一有期望结果；角色只有工作台使用者 |
| S4 / G1-03 API 完整 | 通过 | D-OS-5~9 每条都有路径、请求字段表、响应示例、错误码；D-OS-16 定了全部错误短句；文档树接口形状不变（D-OS-31） |
| S6 / G1-04 交互覆盖 | 通过 | 列表（D-OS-17、D-OS-23）、表单（D-OS-18、D-OS-19、D-OS-24）、详情（D-OS-20、D-OS-23）三类页面两端都写了；文档树两端零改动，各有一条走查 / 冒烟行 |
| G1-05 字段对齐 | 通过 | 交互规格里的字段名与接口字段名同名：`isOpen / source / detail`、`openSource`、`license`、`copyrightHolder`、`tagline`、`gitUserName` |
| G1-06 状态机 | 通过 | 添加表单六态（D-OS-18，两端共用）；向导步进（D-OS-19、D-OS-24）；标注面板五态（D-OS-20、D-OS-23）；求值三级（D-OS-1） |
| S8 / G1-07 枚举 | 通过 | §2，code 与 label 成对，无冲突 |
| G1-08 路径规范 | 通过 | 识别端点是 `/api/projects/` 下的集合级动作，与既有 `/api/projects/wizard` 同风格 |
| S5 / G1-09 变更记录 | 通过 | 文末「更新记录」已填 v1.0、v1.1、v1.2 |
| G1-10 状态索引 | 待主会话 | `engine/INDEX.md` 由主会话登记与维护，本模块按纪律不改该文件；实现段结束时由主会话更新状态 |
| S7 / G1-11 跨阶段一致 | 通过 | 每个界面 Action 都对应到 D-OS-5~9 的接口（芯片与面板读总览、保存走 PATCH、预勾走识别端点、提交走向导端点、默认值走引擎目录）；WinUI DTO、Vue 取法与接口字段一一同名 |
| S3 领域模型分离 | 不适用 | 没有领域对象与聚合根的新增 |

### 4.2 对 Gate 1 发现的逐条回应

Gate 1 报告（`01-gate1-report.md` §4）的 8 条 WARN 与 7 条提示**全部采纳，没有不同意而保留原样的条目**。只有两处没有照建议的原话做，说明如下：

- W-1：报告给了两个方向（加闭源词表 / 只认 SPDX 表达式形态），按用户修订指示取闭源词表；闭源声明按「`isOpen: false`、`source: null`」处理，界面不变（§3 Q9）。
- W-4：报告的建议是「在风险表登记，修不修另说」；用户拍板顺手修，所以升格为决策 D-OS-31。

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| W-1 | 第 1 条扩成六个闭源词，命中即闭源声明并盖过许可证文件；第 3 条改成「去空白后非空、不是闭源词、不以 `SEE LICENSE IN` 开头」 | D-OS-2；BT-OS-05、24~28 |
| W-2 | 解析 `package.json` 前去掉开头的 BOM | D-OS-2；BT-OS-07 |
| W-3 | 就绪断言改成「页面标题以 `gui.app.title` 开头」并看 `settings.ok` | OSV-01 |
| W-4 | D-OS-11 末句改对；文档树加第一节「项目文档（根目录）」 | D-OS-11、D-OS-31；BT-OS-29~34；OSV-27；OS-27；D-OS-29、D-OS-30 |
| W-5 | (a) WinUI README 与根 README 的行号逐处改正；(b) D-OS-29 改指对的行并补 `ProjectListViewModel.cs`；(c) 并行文档改按小节标题引用；(d) D-OS-2 与 Q1 的「本仓」论据、D-OS-9 里与 `/api/settings` 的对比句改正；(e) D-OS-17 片段注明行变量名；(f) BT-OS-15 改成「标题后的第一个非空行」 | 各处 |
| W-6 | 两端各补一张夹具表；「第二次提交」前先 `DELETE` 摘登记，或写明验的是已存在条目的分支；收尾行按实际七个夹具项目写 | D-OS-27（F-D~F-F、OSV-14~16、26）；D-OS-28（WF-A~E、WF-G、WF-H 七个夹具、OS-02、OS-16~19、OS-30） |
| W-7 | MIT 与 Apache-2.0 两份全文逐字写进设计，标来源与替换位，加整文件与分段指纹 | D-OS-12；BT-OS-15、16、35 |
| W-8 | 截图不入库（根 `.gitignore:12-13` 已有忽略条目）；许可证步截图在换成占位符之后拍；比对 git 用户名的行只输出相等 / 不相等 | D-OS-9；D-OS-27（硬要求 8、9，OSV-19）；D-OS-28（隐私条，OS-22） |
| I-1 | 识别端点对 `root` 去首尾空白并 `path.resolve`；`gitUserName` 的 `spawnSync` 带 3 秒超时 | D-OS-7、D-OS-9；BT-OS-20、37 |
| I-2 | `osTouched` 在路径变化时清空，写明是有意行为（路径变了就是另一个项目） | D-OS-18 |
| I-3 | 模板变量单遍替换 | D-OS-11；BT-OS-36 |
| I-4 | 成功提示的两个分支（`created` / `createdRefused`）都接后缀 | D-OS-19、D-OS-24；OSV-22~23、OS-25~26 |
| I-5 | Vue 新控件补 id 表 | D-OS-21 |
| I-6 | WinUI 40 个键名列全；`AddWiz.CreatedOsSuffix` 按映射规则改名 `AddWiz.CreatedOs` | D-OS-25；D-OS-24、D-OS-28 |
| I-7 | 已声明的漏判边界如实登记 | D-OS-2「已知漏判」 |

### 4.3 文档自身的纪律自检

- ER-01 / ER-02：文件头 40 行内有「📎 全文级参考示例（demo）声明」；正文不写 profile 专名与项目绝对路径。
- ER-04：全部用户可见文案（D-OS-16 的 9 行、D-OS-21 的 40 行）与模板（D-OS-12~15）逐字写定，说结果与下一步，没有装饰符堆叠与系统腔。
- ER-05：模板与示例里的版权人、仓库地址都是占位符；指纹用的固定值 `Example Holder` 是中性示例；徽章与许可证来源是公开网址，2026-12-19 实测可访问；文中不出现本机 git 用户名（提到本仓 `LICENSE` 时只引行号，不引内容）。

### 4.4 实跑与未跑项

**v1.1 修订阶段实跑过的**

- `cd engine/gui && npm test`：共跑 11 次，10 次全过、1 次 45 过 1 败。那一次的输出只留了汇总行，没抓到失败用例名；随后 10 次（含连续 5 次）没有复现。如实登记为实现段要盯的偶发项——本文件不被任何测试读取，与本文无关。
- `cd engine/cli && node --test`：4 次，均 102 条全过。
- `node engine/gui-winui/tools/check-res-keys.mjs`：通过，442 键成对（v1.1 阶段；v1.2 复核为 467 键，见下）。
- 许可证来源实取：`https://www.apache.org/licenses/LICENSE-2.0.txt`（11358 字节、202 行、SHA-256 见 D-OS-12）与 `https://opensource.org/license/mit`（版权行与三段正文，分段指纹见 D-OS-12），均 HTTP 200；本文 D-OS-12 的两段代码块取出重算，指纹与表里一致。
- `node engine/cli/bin/engine-cli.js check <技术栈名> --root .`：13 个随发技术栈逐个跑，本文件在 C-09 下 0 命中（另有个别技术栈的 C-09 本来就是红的，命中在别的文件里，与本设计无关）。

**v1.1 阶段没跑的**

- `npm run build`、`dotnet build`、`smoke-ui.ps1`、`smoke.ps1`、`verify-vue.mjs`——前两个会写 `www-dist`、`bin/`、`obj/`，后两个要先把工程发布到独立目录，最后一个尚不存在（由实施者编写）；设计阶段不改 `engine/gui` 与 `engine/gui-winui` 下的任何文件，所以都不跑，留到实现段。

**v1.2 整理（2026-12-20）**

- 正式的 Gate 1 复检已执行（同目录 `01-gate1-recheck.md`）：判定 WARN，Gate 1 的 8 条 WARN 与 7 条提示全部已解决；复核遗留的 R-1~R-5 已并入本版 v1.2（R-6 是环境提示，不是设计问题）。
- 并入 R-1~R-5，并按 v2 交付提交（`6a213a2`）后的现行代码重核全文「文件:行号」引用，改对了 `server.js`、Vue / WinUI 客户端、WinUI README、`smoke-ui/Program.cs`、`engine/gui/README.md` 等处漂移的行号；v2 新增的功能模块区、`moduleLayout` 设置键、`pipeline.js` 模块聚合与冒烟第七期 PM 段已写进对应说明。复核时还发现现行代码早于 v2 就有的页头条件钮「重新激活」与向导想法导入，已按现行结构写进 D-OS-20、D-OS-23、D-OS-24，不当作 v2 改动。
- 本版实跑（只读，不改代码）：`cd engine/gui && npm test` → `# tests 64 / pass 64 / fail 0`；`cd engine/cli && node --test` → `# tests 102 / pass 102 / fail 0`；`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：467 键成对 · 14 条规则通过`（exit 0）；另用一次性 `node` 脚本确认 `mkRepo({ active: 'demo', stacks: [] })` 只有一个 profile 节（`settingsActive=demo`、`settingsStacks=[]`），作为 BT-OS-29 夹具依据。
- 本版没跑：构建、两端冒烟与本模块的 `verify-vue.mjs`（设计整理阶段不改代码，留到实现段）。

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-12-19 | 初稿：第一段设计决策 D-OS-1~30、枚举池、待定事项 Q1~Q6、Gate 1 对照；不含任何代码改动 |
| v1.1 | 2026-12-19 | 按 Gate 1（WARN）与用户修订指示定稿：① 识别规则加六个闭源词、解析前去 BOM（W-1、W-2）；② 新增 D-OS-31——文档树加第一节「项目文档（根目录）」。**行为变化：有 `engine/` 手册的项目详情页文档树多出一节（仓根 `README.md` / `CLAUDE.md` 挪到新节）；没有 `engine/` 手册的项目那一节改标题为「项目文档（根目录）」**（W-4，用户拍板顺手修；此处在 v1.2 复核后勘误按 R-4 口径更正）；③ `LICENSE` 两份全文逐字定稿并加指纹（W-7）；④ 走查就绪断言、两端夹具表与提交行修正（W-3、W-6）；⑤ 截图不入库与本机 git 用户名隐私（W-8）；⑥ 引用行号与论据勘误（W-5）；⑦ I-1~I-7 全部纳入。不含任何代码改动 |
| v1.2 | 2026-12-20 | 并入换人复核遗留 R-1~R-5：① 反向验证清单四行（识别函数、闭源词表、许可证指纹、文档树新节）的预期按复核模拟结果改成如实红行（R-1）；② BT-OS-29 指定 `mkRepo({ active: 'demo', stacks: [] })` 单 profile 节夹具（R-2）；③ BT-OS-20 写明 Windows 下 `.exe` 替身 git 的做法与「耗时不少于超时值」断言（R-3）；④ 文档树行为变化措辞改成「有 `engine/` 手册的项目多出一节；没有的项目那一节改标题」，`SEE LICENSE IN` 比较写明不区分大小写并让 BT-OS-07 断言成对（R-4）；⑤ WinUI 夹具引用按实际标签写（R-5）。按 v2 交付后的代码重核全文行号（`server.js`、Vue / WinUI 客户端、README、`smoke-ui/Program.cs` 等），并写明 v2 的第七期 PM 段、功能模块区、`moduleLayout` 设置键与 `pipeline.js` 模块聚合等变化（页头条件钮与向导想法导入早于 v2，非 v2 新增）；把文末「Gate 1 复检未执行」改成指向 `01-gate1-recheck.md` 与它的判定；更新基线（GUI 64 条、CLI 102 条、WinUI 467 键）。不含任何代码改动 |
| v1.2 复核后勘误 | 2026-12-20 | 按 Gate 2（WARN）W-1 与 `01-design-v1.2-recheck.md` F-1~F-4、W-2 做文字更正，版本号保持 v1.2 不升版：① 反向验证清单「识别函数」一行改为「BT-OS-03、05 全是反向断言仍绿；BT-OS-07 含正向 BOM 断言，会红」；② 风险表与 §4.4 把页头条件钮「重新激活」与向导想法导入从「v2 新增」改准为现行代码原有功能（v2 实际新增的是功能模块区、`moduleLayout` 设置键、`pipeline.js` 模块聚合与 PM 冒烟段）；③ §0.3 的 `require` 路径笔误改为 `../cli/lib/i18n`；④ v1.1 更新记录的行为变化措辞按 R-4 口径改准；⑤ 反向验证「文档树新节」一行注明 OSV-27 红行未在 Vue 走查复跑（`11-impl-vue.md` §5 已如实登记），同源断言 OS-27 在 WinUI 侧已证明会红。仅文字更正，无设计口径变化、无代码改动 |
