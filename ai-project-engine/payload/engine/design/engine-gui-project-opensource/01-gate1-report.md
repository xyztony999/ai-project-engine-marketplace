# Gate 1 验证报告 — 设计→代码门控

> 📎 **全文级参考示例（demo）声明**：本报告里出现的项目名、夹具名（`demo-os`、`L01`–`L15`、`P01`–`P19`、`os-open` 等）、路径与版权人一律是检查用的中性示例或占位符，不对应任何真实项目配置；随发技术栈只以「#1–#13」指称，不写专名。

| 项 | 值 |
|----|----|
| 模块 | engine-gui-project-opensource（项目开源标记 + 添加表单与孵化向导的开源开关及开源架子） |
| 检查对象 | `engine/design/engine-gui-project-opensource/00-decisions.md` v1.0（2026-12-19，1039 行） |
| 检查时间 | 2026-12-19 |
| 执行者 | Gate 1 检查员（只读：未改任何仓内文件，本报告除外；临时脚本与夹具都放在仓外系统临时目录，跑完即删） |
| 编号源 | `.claude/rules/engine-rules.md` G1-01~G1-11（唯一编号源）；执行清单按 `.claude/skills/validation/SKILL.md`「Gate 1」节 |
| **判定** | **WARN**（无 CRITICAL 失败；8 条建议项 + 7 条提示，见 §1 与 §4） |

## 0. Profile 绑定（SKILL 第 0 步）

`.claude/settings.json`：`ACTIVE_PROFILE` 为空、`ACTIVE_STACKS` 为空 → 未激活 profile。按 SKILL「未激活 → Gate 1 可对裸工作区执行」处理：检查项 = 引擎机制规则（ER / GR + G1-01~G1-11），没有栈级与业务级规则可叠加。

## 1. 结论先行

设计的主体站得住：用户六条定案逐条落到了决策里，接口只增不改，两端的样式键、容器类、AutomationId、串表规则我逐个回源码核过，并对几处「光读不放心」的地方做了实跑对拍（识别规则、DTO 反序列化、文档树、串表规则）。需要用户确认的是下面几条，其中 **W-1、W-2 改的是识别规则本身，建议在动代码前定**（都是几行的事，但影响「哪些项目会被标成开源」）：

| 编号 | 级别 | 一句话 |
|------|------|--------|
| W-1 | WARN | 识别第 3 条把 `license` 字段里任何非空字符串都当开源信号：`Proprietary` / `Commercial` / `All Rights Reserved` / `Closed` / `NONE` 都会被标成「开源」，与设计自己立的「宁可漏标不可错标」相反 |
| W-2 | WARN | `package.json` 带 UTF-8 BOM 时解析失败，按第 4 条当「无信号」→ 漏判；仓内已有去 BOM 的先例 |
| W-3 | WARN | OSV-01 的「页面标题等于 `gui.app.title`」在无头 Edge 下必红（浏览器形态不改 `document.title`）；「`/api/settings` 的 `ok` 为真」取的是外层恒真值 |
| W-4 | WARN | D-OS-11 末句「三份文件会出现在工作台文档树的根级」与实跑不符：`README.md` 挂在「引擎手册（engine/）」一节，另两份根本不进文档树 |
| W-5 | WARN（低） | 引用与源码不符若干处：WinUI README 行号整体偏 1–2 行、D-OS-29 一处指错文件、并行文档出处行号失效、两处论据失实、一处片段变量名、一处断言行号措辞 |
| W-6 | WARN（低） | 添加表单的提交断言两端都复用同一路径，第二次起走的是 `registry.add` 的「已存在条目、带布尔才覆盖」分支而非新登记；WinUI 没有夹具表，收尾行「三个夹具项目」数不对 |
| W-7 | WARN（低） | `LICENSE` 模板没有逐字定稿，测试也只查几个片段：少抄一句测不出来，而设计自己说「许可证文本不能改写」 |
| W-8 | WARN（低） | `verify-shots/` 没说入库还是忽略（根 `.gitignore` 无对应条目）；许可证步在填占位符前截图，画面里会是本机真实 git 用户名，与 D-OS-9 自己的隐私条冲突 |
| I-1 ~ I-7 | 提示 | 识别端点入参归一与 git 超时、`osTouched` 清空时机、模板变量单遍替换、被拒分支的后缀、Vue 新控件缺 id 表、WinUI 键名未列全、已声明的漏判边界（详见 §4） |

## 2. 逐项检查（G1-01 ~ G1-11）

### G1-01 架构文档是否与模块设计一致 — **PASS**（附 W-4、W-5）

- 本设计没有独立架构文档，决策自含在 D-OS-1~11；不新增业务域、聚合根与库表映射，DR-04 的四个触发条件都没碰到，不需要跑 `engine-cli doccenter`（设计 `:1010` 的判断成立）。
- 与源码对得上的部分：登记表原则「仅存路径与备注、不是第二事实源」（`engine/gui/lib/registry.js:2-3`）；改备注与改绑共用一条 `PATCH`（`engine/gui/server.js:281-302`）；向导路由顺序校验 → 骨架 → git → 激活 → 注册 → 记史（`:505-548`），外层 catch 对无 `statusCode` 的错误回 500（`:552-554`）——D-OS-8 否决「在 `scaffold.js` 里抛校验错」的理由属实；请求体只在 POST / PATCH / PUT 时读（`:706`）；`:id` 路由只认十六进制串（`:277`、`:281`），新路由 `/api/projects/detect-open-source` 与任何既有 GET 模式都不匹配，放进 `ROUTES` 任意位置都行（分发是顺序首配，`:702-712`）。
- 发布闭包不受影响：`EngineGuiWinUI.csproj:83` 用通配 `..\gui\lib\**\*`，新建的 `lib/opensource.js` 自动进闭包；`:81` 的 `..\cli\lib\**\*` 覆盖新增的服务端短句。`engine/cli/lib/pack.js`、`engine-manifest.json`、`.github/` 里没有逐文件的 gui/lib 清单（已检索）。
- 出入：D-OS-11 末句对文档树行为的描述与实跑不符（W-4）。

### G1-02 PRD 是否覆盖所有业务场景和角色 — **PASS**

- 场景 S-OS-1~9（设计 `:49-59`）覆盖：许可证文件命中、`package.json` 命中、无信号、识别不准手动改、添加已有项目、孵化开源、孵化非开源、老登记表与老客户端、目录不可读。角色单一（工作台使用者），设计没有假装有权限面与审批面。
- 用户六条定案逐条有落点：① 自动识别 + 手动优先（D-OS-1~4）；② 列表卡芯片 + 详情页头、两端都做（D-OS-17 / D-OS-23）；③ 添加表单可选开关、按识别结果预勾、可改可不管（D-OS-18 / D-OS-24）；④ 向导开关默认不勾、多一步选许可证（MIT / Apache-2.0 默认 MIT）、版权人默认取本机 git 用户名可改、四份产物、不生成 `.gitignore`（D-OS-8~15、D-OS-19、D-OS-24）；⑤⑥ 排期与门控写在属性表（`:13-14`）。
- 入口默认假设里被推翻的一条（向导登记带手动标注，设计 `:34`）给了理由与替代（D-OS-10），属于入口允许的「不成立就写明并给替代」。
- 识别规则的两个缺口（W-1、W-2）不影响场景覆盖，但会让 S-OS-4「识别不准」更常发生。

### G1-03 API 设计是否完整（路径/请求/响应/错误码） — **PASS**

- 五处接口改动都有路径、字段表、响应示例与错误：总览行追加对象（D-OS-5）、登记收可选布尔（D-OS-6）、`PATCH` 扩键（D-OS-6）、识别端点（D-OS-7）、向导载荷新增四字段与 `E-WIZ-5`~`E-WIZ-8`（D-OS-8）、引擎目录追加 `gitUserName`（D-OS-9）。
- 错误码续用现有 `E-WIZ` 序列：现有到 4（`engine/cli/lib/lang/zh-CN.js:313-317`，实查），新用 5~8 无冲突。改既有键 `srv.registry.noteOrRootRequired` 的值：全仓检索旧文案「需要 note 或 root 至少一项」只出现在两份字典与两份设计文档里，没有测试引用。
- 兼容性核实：登记表现状每条只有 `id / root / note / addedAt`（本机登记表 8 条全是这个形状，只读扫描），新键缺省即自动识别，不迁移；`version` 保持 1，保存仍是先写临时文件再改名（`registry.js:26-31`）。
- 小缺口：识别端点没写 `root` 的归一口径（去首尾空白、`path.resolve`），而添加表单是边输入边发请求（见 I-1）。

### G1-04 交互设计是否覆盖所有页面类型 — **PASS**

- 列表：芯片行追加一枚，位置在栈芯片之后（Vue `engine/gui/src/views/ListView.vue:114-122`；WinUI `ViewModels/ProjectListViewModel.cs:72-109` 的 `BuildChips`，列表卡与详情页头共用）。
- 表单：添加页手动表单（Vue `views/AddView.vue:79-98`、WinUI `Views/AddProjectPage.xaml:116-171`）与向导（Vue `components/WizardSteps.vue:131-203`、WinUI `Views/Controls/IncubateWizard.xaml:39-251`）都写了状态与控件。
- 详情：页头工具钮行（Vue `views/DetailView.vue:135-139`、WinUI `Views/ProjectDetailPage.xaml:153-179`）加第三个钮与默认折叠面板，结构照备注面板（`DetailView.vue:140-144`、`ProjectDetailPage.xaml:182-209`）。
- 审批页：不适用（本机单人工具，无审批）。

### G1-05 API 字段与交互规格字段是否对齐 — **PASS**

逐字段对照（接口 ↔ Vue ↔ WinUI DTO）：

| 接口字段 | Vue 取法（设计） | WinUI（设计） | 源码落点 |
|----------|------------------|---------------|----------|
| `openSource.isOpen / source / detail` | `p.openSource?.…` | `OpenSourceInfo(bool IsOpen, string? Source, string? Detail)` | `ProjectOverviewRow` 末尾加可选参数（`Infrastructure/EngineApi.cs:53-65`） |
| `openSource`（登记 / PATCH，`true / false / null`） | 按需带上 | `AddProjectAsync` 新重载、`PatchProjectOpenSourceAsync` | `EngineApi.cs:114-119`、`EngineApi.Project.cs:70-75` |
| `license / copyrightHolder / tagline` | 向导 `create()` 追加 | `WizardOpenSource(bool Enabled, string License, string CopyrightHolder, string? Tagline)` | `EngineApi.Stacks.cs:106-124` |
| `gitUserName` | `(await api(…)).gitUserName` | `EngineCatalog` 加 `string? GitUserName = null` | `EngineApi.Stacks.cs:52`、`:92` |

没有规格里用了而接口没给的字段。DTO 的两条可行性声明我实跑过（仓外临时工程，net10.0 控制台，`JsonSerializerDefaults.Web`）：总览行缺 `openSource` 键 → `null`；新载荷 camelCase 正确映射；显式 `null` → `null`；条目 `openSource: false` 与缺键可区分；匿名对象里 `bool?` 的 `null` 序列化成 `"openSource":null`。新重载与既有重载也不会二义：`AddProjectAsync(root, note)` / `(root, note, ct)` 落旧重载，`(root, note, null)` / `(root, note, true)` 落新重载；`RunWizardAsync` 同理。

### G1-06 状态机定义是否完整 — **PASS**

- 求值三级「手动 → 自动 → 无信号」（D-OS-1）；展示五态（D-OS-4 表，`:135-141`）与详情页头面板五态（D-OS-20 `:607-613`、D-OS-23 `:696-701`）逐行对得上。
- 添加表单六态（D-OS-18 `:551-558`）：进入条件、复选框取值、说明行文案都给了；「改没改」的判定规则与递增序号防竞态写了（`:560-561`）；WinUI 明确「状态机与 Vue 完全相同」（`:716`）。
- 向导步进：Vue 改「步骤 id 列表 + 当前位置」（`:579`），WinUI 给了位置编号映射（`:726`）；开关只在第 1 步可见，所以不存在中途插步。
- 小瑕疵：`osTouched` 在路径变化时清空，用户取消勾选后再改一个字符，复选框会被识别结果重新勾上（I-2）。

### G1-07 枚举定义是否统一且无冲突 — **PASS**

- §2 枚举池（`:980-989`）：`openSource.source` 四值（`manual` / `license-file` / `package-json` / `null`）、登记表手动标注三态（`true` / `false` / 缺键）、孵化许可证两值、向导错误码 `E-WIZ-5`~`8`，code 与 label 成对，彼此不冲突。
- 两端文案表对四个 `source` 值都有对应键（Vue `gui.list.osTipFile / osTipPkg / osTipManual` 与状态行；WinUI 按前缀映射），40 个 Vue 键我按前缀数过：4 / 10 / 6 / 20，与设计 `:759-764` 一致。
- 栈级枚举池：不适用（未激活 profile，且本模块不定义栈级枚举类型）。

### G1-08 接口路径是否符合规范（/domain/resource/action） — **PASS（按本机服务的既有风格）**

- 不新增写端点，只在既有路由上扩键。唯一的新路由 `GET /api/projects/detect-open-source` 是 `/api/projects/` 下的集合级动作，与既有的 `/api/projects/wizard`（`server.js:501`）、`index-board`（`:323`）同一风格；查询串传参的写法与 `doc?path=`（`:322`）、`search?q=`（`:329`）一致。
- 引擎通则的三级路径 `/domain/resource/action` 是给业务后端的；这个本机服务一直是 `/api/<资源>[/<动作>]` 的扁平风格，设计随现状，没有另起一套。

### G1-09 设计文档 changelog 是否已填写 — **PASS**

文末「更新记录」已填 v1.0 一行（`:1035-1039`）；文档头日期 2026-12-19（`:8`）不早于更新记录日期。

### G1-10 状态索引模块状态是否已更新 — **PASS（附注）**

`engine/INDEX.md:148-152` 已有本模块的行（`id` / `title` / `path` / `status: todo` / 备注），路径指向本设计文档；这是主会话的未提交改动（`M engine/INDEX.md`），设计 `:1019` 写明「由主会话维护，本模块不改」。附注：`status` 与备注末尾的「设计进行中」还是启动时的状态，Gate 1 结果出来后要由主会话回写（`engine-rules.md:60`：状态索引 gates 节记录最近一次结果）。

### G1-11 跨阶段模型一致性 — **PASS**

- 本模块没有 D2 领域模型与聚合根，前一维不适用。
- 后一维逐条对：芯片与面板读总览（`GET /api/overview`）↔ `server.js:333-355`；保存走 `PATCH /api/projects/:id` ↔ `:281-302`；预勾走识别端点（新增）；提交走向导端点 ↔ `:501-555`；默认值走引擎目录 ↔ `:484-498`；添加提交走 `POST /api/projects` ↔ `:265-276`。每个界面 Action 都有接口，没有接口给了而界面没用的字段。
- 两处要实施时留意的点：D-OS-17 的代码片段在 `DetailView.vue` 里要把 `p` 换成 `project`（W-5）；WinUI 侧 40 个键名没有列全（I-6）。

## 3. 必查七项对照

| 必查 | 结论 | 证据位置 |
|------|------|----------|
| 1 用户定案逐条落实 | 全部落实 | §2 G1-02 |
| 2 可行性：识别规则、登记表原则、接口兼容 | 主体可行，两处规则缺口 | W-1、W-2；实跑见 §5 命令 6、7；兼容见 G1-03、G1-05 |
| 3 两端规格可行性 | 可行：引用的类、样式键、容器类、AutomationId 前缀、串表规则逐个核过，无不存在的东西 | §6 第 1–4 条；小出入 W-5 |
| 4 开源架子 | 三份逐字定稿，`LICENSE` 只给形状；ER-04 / ER-05 合规；徽章与许可证来源链接实测 200；不覆盖、非开源不生成、不生成 `.gitignore` 都写明 | W-7；§5 命令 5；§6 第 5 条 |
| 5 文案 | 符合 ER-04：无装饰符堆叠、无空洞夸赞、说结果与下一步；中英 48 个键全部成对；UI 文案逐字定稿，`LICENSE` 除外 | W-7；§5 命令 11 |
| 6 验证计划 | 门禁命令全部真实存在；断言覆盖各态并含反向验证；DR-03 清单具体到章节 | W-3、W-6；§5 命令 1–4 |
| 7 文档自身 | 无遗留占位符；D-OS-1~30 齐全；若干引用与源码不符、两处论据失实 | W-4、W-5 |

## 4. 发现清单

### W-1（WARN）识别第 3 条把闭源字样当成开源信号

- 设计原文：D-OS-2 第 3 条（`:112`）「`license` 是非空字符串，不以 `UNLICENSED` 或 `SEE LICENSE IN` 开头 → `isOpen: true`」；同节理由（`:119`）「标『开源』是对外承诺，闭源声明优先、没信号不标，宁可漏标不可错标」。风险表（`:957-958`）只登记了 `npm init` 的 `ISC` 与「专有许可证放进 `LICENSE` 文件」两种误报。
- 实跑：我按 D-OS-2 的表写了一份参考实现（仓外临时脚本），`{"license":"Proprietary"}`、`{"license":"Commercial"}`、`{"license":"All Rights Reserved"}`、`{"license":"NONE"}` 全部返回 `open/package-json/…`，界面上就是「开源」标签加一句「自动识别：package.json 的 license 字段是 Proprietary」。`{"license":"CLOSED"}` 配 `LICENSE` 文件同样判开源（第 2 条先命中）。
- 佐证：npm 官方文档对 `license` 字段的口径是「填 SPDX 表达式；不授权用 `UNLICENSED`；自定义许可证用 `SEE LICENSE IN <文件名>`」（本次查 docs.npmjs.com 的 package-json 页）。一个不是 SPDX 表达式的值，本身不构成开源证据。
- 建议：第 3 条加一张闭源词表（去首尾空白、转大写后等于 `NONE` / `PROPRIETARY` / `COMMERCIAL` / `CLOSED` / `ALL RIGHTS RESERVED` 的，按无信号或闭源处理），或改成「长得像 SPDX 表达式才算信号」；BT-OS-07 补两三行断言。改动只在识别函数里，风险低。

### W-2（WARN）`package.json` 带 UTF-8 BOM 时漏判

- 设计原文：D-OS-2 第 4 条（`:113`）「`package.json` …解析失败… → 无信号」；BT-OS-07（`:813`）列了解析失败，但没有 BOM 这一常见形态。
- 实跑：`package.json` 内容为 `\uFEFF{"license":"MIT"}`、无许可证文件 → 无信号。`JSON.parse` 不接受 U+FEFF，Windows 上用 PowerShell 或部分编辑器写出的 JSON 常带 BOM（本仓 WinUI README `:212-214` 就记过「PowerShell UTF8 带 BOM」把设置文件写坏的事）。
- 仓内先例：`engine/cli/lib/core.js:649` 读 INDEX 时先 `replace(/^\uFEFF/, '')`。
- 建议：解析前去 BOM（一行），BT-OS-07 加「带 BOM 的 `package.json` 仍能识别」。

### W-3（WARN）OSV-01 的两条就绪断言与实际页面不符

- 设计原文（`:862`）：「端口不是 47730、`GET /api/settings` 的 `ok` 为真、页面标题等于 `gui.app.title`」。
- 页面标题：无头 Edge 是浏览器形态，`isTauri` 为假（`engine/gui/src/native.js:5`），`syncTitle` 直接返回（`engine/gui/src/App.vue:43`），全工程没有任何地方改 `document.title`（已检索）。标题就是 `engine/gui/index.html:7` 的静态串「engine 工作台 — 跨项目 profile 管理」（构建产物 `www-dist/index.html` 同），而 `gui.app.title` 是「engine 工作台」（`engine/gui/src/lang/zh-CN.mjs:374`）。「等于」必然红。
- `ok`：`GET /api/settings` 的响应是 `{ ok: true, settings: { …, ok: true } }`（`server.js:358`、`:75-100`），外层 `ok` 只要请求成功就是真，引擎能不能用看的是 `settings.ok`。并行模块的设计在探针记录里专门记过这一点。
- 建议：标题断言改成「`document.title` 以 `gui.app.title` 开头」，或直接取 `index.html` 的静态串；`ok` 改看 `settings.ok`。

### W-4（WARN）「三份文件会出现在文档树根级」与实跑不符

- 设计原文（D-OS-11，`:332`）：「生成的 `README.md`、`CONTRIBUTING.md`、`RELEASING.md` 会出现在工作台文档树的根级，按现有编辑白名单不可就地编辑，这是现状，不改」。
- 实跑：用真实 `scaffoldProject` 建一个向导项目，再补三份文件，调真实的 `docs.docTree`，结果是只有一节「引擎手册（engine/）」，下面两个文件 `README.md`、`CLAUDE.md`。原因：`engine/gui/lib/docs.js:69-76` 把仓根的这两个文件点名并进「引擎手册」节；`collectMd`（`:21-32`）只对 `engine/` 与链内 profile 目录递归，仓根其它 `.md` 不收集。所以 `CONTRIBUTING.md` 与 `RELEASING.md` 根本不进文档树。
- 两个影响：① 这句要改；② 开源孵化后，项目自己的 `README.md` 会挂在「引擎手册（engine/）」这个标题下。这是现有行为，但本模块会让它更常见，建议在 D-OS-30 风险表登记（修不修另说）。
- 「不可就地编辑」这半句成立：`editableInfo('README.md')` 返回 `E-DOC-1`（`docs.js:93-104`）。

### W-5（WARN，低）引用与源码不符的若干处

都不影响结论，但 DR-03 同步清单若按错行号去找，会改错地方：

- (a) WinUI README 行号整体偏 1–2 行（设计 → 实际）：`:144→:145`、`:147→:148`、`:153→:154`、`:154→:155`、`:176→:177`、`:180-182→:181-183`、`:186→:187`、`:189-190→:190-191`、`:199-200→:200`、`:206-207→:208-209`、`:243→:245`、`:94→:95`、`:120→:121`、`:8→:9`。规则内容逐条都在，只是行号漂了。根 README 的「工作台那一条」是 `:31`，设计写 `:30`（`:30` 是「执行方式三轨」）。`engine/gui/README.md`（`:10`、`:21`、`:34-37`、`:46-47`、`:71-72`）、`engine/manual/04-workbench.md`（`:16-17`、`:44-47`、`:53-57`）、`engine/manual/05-new-project.md`（`:13-17`、`:53-59`）三份的行号都准确。
- (b) D-OS-29 的 WinUI README 一行（`:944`）：`:61` 是 `StackWizardViewModel.cs`（新建技术栈向导 VM），孵化向导 VM 在 `:62`；`:96-97` 应为 `:97-98`（`:96` 是 `KvPanel`）；`:51` 是 `ProjectListViewModel.cs` 的续行，`ProjectDetailViewModel.cs` 在 `:52`。清单还漏了 `ProjectListViewModel.cs`（`README.md:50-51`）——本模块要改它的 `BuildChips`。
- (c) D-OS-27（`:835`）把探针记录的出处写成并行模块 `00-decisions.md:823-847`，那里现在是一段 XAML；探针记录在该文 `:127-129`，硬要求在 `:1591-1613` 附近。并行文档今天 21:52 改过，这条引用随之失效。
- (d) 两处论据失实：
  - D-OS-2（`:117`）与 Q1（`:997`）拿本仓当「`private: true` + `license: MIT` + 根目录 `LICENSE`」的例子。识别只读项目根的 `package.json`，而本仓根目录没有 `package.json`（实查；那个 `package.json` 在 `engine/gui/` 下），检测路径是第 2 条命中 `LICENSE`（本仓实跑结果）。所以「按字面判会让本仓不显示开源标签」不成立。Q1 的默认选择本身站得住（应用型开源项目常见这种写法），换个论据即可。
  - D-OS-9 理由（`:300`）「不像 `GET /api/settings` 那样每次刷新总览都要跑一遍 git」：`/api/settings` 不跑 git（`engine/gui/lib/engine.js` 与 `engine/cli/lib/core.js` 里没有任何 git 调用；`engine/gui` 下只有 `scaffold.gitInit` 一处）。把默认值搭在引擎目录请求上的决定没问题，这句对比是错的。
- (e) D-OS-17 片段（`:531-532`）标「ListView.vue 与 DetailView.vue」，但写的是 `p.openSource`；`DetailView.vue` 芯片行的行变量是 `project`（`DetailView.vue:120-134`）。
- (f) BT-OS-15（`:821`）「一句话简介在第二行」：模板里标题在第 1 行、第 2 行空行、简介在第 3 行（`:404-406`）。按字面写 `lines[1]` 会拿到空串，建议改成「标题后的第一个非空行」。

### W-6（WARN，低）添加表单的提交断言复用同一路径；WinUI 缺夹具表

- Vue：OSV-14 与 OSV-15 都用 F-D（`:875-876`）。OSV-14 提交后 F-D 已登记；OSV-15 再提交，走的是 `registry.add` 的「已存在条目」分支（`engine/gui/lib/registry.js:42-46`；按设计扩成「带了布尔才覆盖」）。断言仍会过，但验的是覆盖语义而不是「新登记 + 手动不开源」。夹具表（`:853-856`）只写了一次 `DELETE`。
- WinUI：没有夹具表；OS-14 / OS-15 的「含 `LICENSE` 的未登记夹具路径」「无许可证的夹具路径」由谁建、怎么建没写（`:907-908`）；OS-16 之后该路径已登记，OS-17 同理；OS-27「三个夹具项目移出登记」（`:920`），此前至少有 `os-open`、`os-pkg`、`os-plain`、`os-plain2` 四个孵化项目加添加页登记的路径。
- 建议：补一张 WinUI 夹具表（做法同 Vue 的 F-A~F-E）；两端的「第二次提交」前先 `DELETE` 摘掉登记，或在断言里写明「这里验的是已存在条目的覆盖分支」。

### W-7（WARN，低）`LICENSE` 模板没有逐字定稿，也没有完整性断言

- D-OS-12（`:334-357`）对 MIT 只给了形状，三段正文用「…逐字取自官方文本」带过；Apache-2.0 写「全文由实施者取自官方文本，逐字照录」。其余三份产物都是逐字定稿（D-OS-13~15 标题就写着「逐字定稿」）。
- 设计自己的理由（`:354`）「许可证文本不能改写，否则不是那份许可证」，而 BT-OS-15 / 16（`:821-822`）只查「含 `MIT License` 与版权行」「以 `Apache License` 开头、含两句、不含版权人」。少抄一段、抄错一个词都测不出来。
- 来源本次实取核对无误：Apache 官方文本 202 行、LF、无 CR，`:3`「Version 2.0, January 2004」、`:177`「END OF TERMS AND CONDITIONS」、`:179` 附录标题、`:190`「Copyright [yyyy] [name of copyright owner]」；MIT 官方页版权行确为 `Copyright <YEAR> <COPYRIGHT HOLDER>`。
- 建议：把两份全文落成模板（或贴进设计），加一条指纹断言（行数 + 字节数，或 SHA-256）。

### W-8（WARN，低）走查截图的入库口径与隐私

- D-OS-27 硬要求 9（`:845`）：截图存 `engine/design/engine-gui-project-opensource/verify-shots/`，「每个场景至少一张」。根 `.gitignore`（`:1-11`）没有对应条目，截图会随设计目录一起进库，设计没说要还是不要。
- OSV-19 / OSV-20（`:980-981`）断言的是版权人输入框等于引擎目录返回的 `gitUserName`——本机配了 git 用户名时就是真实姓名；这一步的截图会把名字留在仓内的 PNG 里。D-OS-9（`:309`）自己写了「git 用户名是个人信息…测试与示例一律用占位符」。
- 建议：`.gitignore` 加一条忽略 `engine/design/*/verify-shots/`；或规定许可证步的截图一律在填入占位符版权人之后拍。

### 提示（不要求改，供实施参考）

- I-1 识别端点：服务端对 `root` 去首尾空白并 `path.resolve` 后再读（添加表单发的是原始输入）；`gitUserName` 的 `spawnSync` 建议带 `timeout`，别让一个卡住的 git 进程冻住服务线程。
- I-2 D-OS-18 的 `osTouched` 在「路径变化」时清空（`:561`）：用户取消勾选后修正一个字符，复选框会被识别结果重新勾上。行为可接受，建议在决策里写明。
- I-3 模板变量建议单遍替换：版权人或简介里若含 `{{一句话简介}}` 这类字样，逐个 `replace` 会被二次替换。
- I-4 `gui.wiz.createdRefused`（激活被拒）分支要不要接「，已生成开源架子」没写（`:591`）。
- I-5 Vue 侧只给新控件定了 `id="add-os-hint"`、`id="detail-os-state"` 与定位类 `os-chip`；复选框、三个单选、许可证步的输入框都没有 id，走查脚本只能靠结构选择器。WinUI 有 AutomationId 表，建议 Vue 也补一张。
- I-6 D-OS-25 只给了前缀映射与一个例子，40 个 WinUI 键名没列全；`AddWiz.CreatedOsSuffix`（`:729`、`:916`）不按映射规则（机械映射应为 `AddWiz.CreatedOs`）。不影响串表校验（比的是值），但建议补全表。
- I-7 已声明的漏判边界，实跑确认：`LICENSE-MIT` / `LICENSE-APACHE` 双许可、名为 `UNLICENSE` 的文件、旧式 `licenses` 数组、对象形 `license` 都不命中。设计已把双许可证、子目录等列进「不做的事」，有手动标注兜底，如实登记即可。

## 5. 执行记录

| # | 命令 | 结果 |
|---|------|------|
| 1 | `cd engine/gui && npm test`（= `node --test`，`engine/gui/package.json:18`） | `# tests 46 / pass 46 / fail 0`——与设计基线一致 |
| 2 | `cd engine/cli && node --test` | `# tests 102 / pass 102 / fail 0`——与设计基线一致 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0——与设计基线一致 |
| 4 | `node engine/cli/bin/engine-cli.js check <栈> --root .`，13 个随发技术栈逐个跑 | C-09：9 个 ✓、4 个 ✗（#4 / #7 / #9 / #11）；13 次输出里提到本设计目录的行数都是 0。设计头部第 3 行的声明能被 `core.js:617` 的正则识别；设计正文本来也没有 profile 专名 |
| 5 | `curl -sS -L` 四个地址 | 两个徽章图（MIT / Apache）与两个许可证来源全部 HTTP 200；内容核对见 W-7 |
| 6 | 仓外临时脚本：按 D-OS-2 的表写参考实现，跑 36 个夹具（许可证文件名 15 例、`package.json` 写法 19 例、根不存在 / 根是文件 2 例） | 设计写明预期的 26 例全部如预期；其余 10 例是设计没写到的写法，结果见 W-1、W-2、I-7 |
| 7 | 仓外临时脚本：只读扫描本机登记表的 8 个项目根 | 8 个都经许可证文件判开源，0 个经 `package.json`；条目形状全是 `addedAt+id+note+root`；根目录没有被规则漏掉的似许可证文件名 |
| 8 | 仓外临时工程（`dotnet run`，net10.0 控制台）：按 D-OS-5 / D-OS-22 的 record 形状反序列化 | 缺键 → `null`、新载荷映射正确、显式 `null` → `null`、`false` 与缺键可区分、匿名对象 `bool?` 的 `null` 序列化为 `null`。注：WinUI 工程是 net8.0-windows，这里没在它上面跑，System.Text.Json 这条行为两个版本一致 |
| 9 | `node -e`：`spawnSync('git', ['config','--get','user.name'], { env: { PATH: '' } })` | `error= ENOENT`——BT-OS-20「模拟 git 不可用」的写法在本机成立（注意 `env: {}` 不行，git 仍找得到） |
| 10 | 仓外临时脚本：真实 `scaffoldProject` + 三份文件 + 真实 `docs.docTree` / `editableInfo` | 见 W-4 |
| 11 | 仓外临时脚本：从设计 D-OS-21 表解析 40 行，重放 `check-res-keys.mjs` 的值级规则（R2 / R3 / R4 / R6 / R10 / R11 / R14）、键前缀正则、与现有 Vue 字典和 WinUI 串表的键冲突 | 40 键全过；前缀计数 4 / 10 / 6 / 20；无键冲突。en 值里的 `·` `…` `—` `②③④` 都不在 R4 的全角区间内，现有 en 值里也都在用。R7 / R8（代码引用）要等实现后才能验 |

**未执行（如实登记）**

- `cd engine/gui && npm run build`：会重写 `www-dist`，检查员只读，不跑。
- `dotnet build engine/gui-winui -c Release`：会写 `bin/`、`obj/`，不跑。
- `engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1`：要发布闭包与隔离实例，不属于 Gate 1，不跑。
- `engine/design/engine-gui-project-opensource/verify-vue.mjs`：尚不存在（按设计由实施者编写），无从跑。
- 并行模块 v2 交付后的代码：尚不存在，设计里「实现前逐条复核行号」这一步现在做不了。
- 真机项：悬停提示、画刷实际取值、`RadioButton` 可读名的 UIA 形态，都需要运行中的客户端，未实测。

## 6. 挑不出毛病的部分核对了什么

1. **后端引用逐行核对**：`registry.js`（`:2-3`、`:10-11`、`:26-31`、`:38-51`、`:43`、`:47`、`:62-69`、`:71-82`）、`scaffold.js`（`:3-6`、`:29-34`、`:107`、`:115`、`:117-125`、`:137-138`、`:147-148`、`:152-158`）、`server.js`（`:20`、`:37`、`:265-276`、`:277`、`:280-302`、`:322`、`:329`、`:333-355`、`:344-351`、`:358`、`:363-375`、`:484-498`、`:497`、`:500-555`、`:536`、`:547`、`:552-554`、`:702-712`、`:720`、`:725-727`）、`core.js`（`:37`、`:607-642`）、`history.js:14`、`engine.js:16`、`docs.js:93-96`、`gui.test.js`（`:12-38`、`:40-129`、`:192-204`）、`improvements.test.js`（`:41-60`、`:132-172`）、`cli/test/i18n.test.js:20-30`——全部对得上。
2. **Vue 侧**：`ListView.vue:2`、`:114-122`；`DetailView.vue:69-78`、`:90`、`:120-134`、`:135-139`、`:140-149`；`AddView.vue:25-39`、`:79-98`；`WizardSteps.vue:16-30`、`:36-40`、`:108-115`、`:121-123`、`:131-203`、`:187-195`、`:197`；`styles.css` 的 `.chips`（`:191`）、`.chip` 与四个变体（`:192-200`）、`.note-edit`（`:205-211`）、`.radio-item, .check-item`（`:293-294`）、`.rp-kv`（`:250-254`）、`.wizard-steps`（`:354-356`）、`.muted`（`:202`）、`.wiz-field`（`:361`）、`.head-tools`（`:230`）、`.project-head`（`:225`）都存在；`.os-chip` 是新类，设计说不加样式，属实。`store.js:91-102`、`router.js:8-24`、`api.js:8-10`、`App.vue:24`、`i18n.test.mjs:18-44` 对得上。复用的键 `gui.common.save`、`gui.confirm.cancel`、`gui.wiz.stepBasic / stepStacks / stepPreview`、`gui.wiz.created`、`gui.app.title` 都在字典里。
3. **WinUI 侧**：`App.xaml` 里 `ChipBorderStyle`（`:34`）、`ChipPlainStyle`（`:58`）、`QuietButtonStyle`（`:233`）、`HintTextBlockStyle`（`:93`）、`CriticalTextBlockStyle`（`:100`）都是本工程自有键；`BodyTextBlockStyle` 是 WinUI 内置键，工程里已在用（`AddProjectPage.xaml:134`、`:156`）。`AutomationStackPanel` / `AutomationGrid` 定义在 `Views/Controls/AutomationContainer.cs:27-36`，`views:` 与 `local:` 两个前缀都映射到 `using:EngineGuiWinUI`，现有 XAML 两种写法都在用。`ChipVm` 构造签名（`ProjectListViewModel.cs:17-37`）、`HeadOutcome` 与 `ToolsEnabled`（`ProjectDetailViewModel.cs:21-24`、`:120`）、备注面板列定义（`ProjectDetailPage.xaml:188-192`）、`OnboardingDialog.xaml:34-42` 的 `RadioButton` + `GroupName` 写法、`EngineApi.*` 各处行号、`AddProjectPage.xaml.cs:191-219` 与 `:204`、`StackDetailPage.xaml.cs:503`、`ProjectDetailPage.xaml.cs:48` 与 `:347-392`、`IncubateWizard.xaml` 三枚胶囊（Id 挂在 `TextBlock` 上）与三个面板、`AddWizStep2Body`、`AddWizPreview`、`AddWizPrevBtn / NextBtn / ErrBar`、`IncubateWizard.xaml.cs:133-205` 与 `:217` 的压行、`IncubateWizardViewModel.cs:106-121`——都对得上。
4. **串表与冒烟**：`check-res-keys.mjs` 的 R3（`:75-91`）、R4（`:94-100`）、R5 / R6（`:114-232`）、R7 / R8（`:302-330`，`KEY_PREFIX` 含四个新前缀）、R9（`:332-346`）、R14（`:348-368`）与设计的读法一致；现有串表 442 键成对，新键与现有键无重名；`Common.Save`、`Common.Cancel`、`PageList.Unreadable`、`AddWiz.Created`、`AddWiz.StepBasic / StepStacks / StepPreview` 都在。冒烟驱动 `Program.cs` 头注（`:1-186`）、四个 `--pNonly` 开关（`:75`、`:100`、`:103`、`:143`）、`Pass / Fail`（`:214-215`）、`Check(...)`（`:1421`）、`LeakDataIds`（`:8960-8991`，`AddWizPreview` 在 `:8987`）；新增的四个数据 Id 之外没有会带中文数据的新元素（芯片在已排除的 `DetailChips` 与 `ProjectCard_*` 里）。
5. **开源架子**：CONTRIBUTING（D-OS-13）、README（D-OS-14）、RELEASING（D-OS-15）三份逐字齐备；RELEASING 七节对应 DR-01 的六件事，第四节第 5 条就是 DR-02；README 徽章行与仓根 `README.md:5` 同款，链接指向同一次生成的 `LICENSE`；ER-05：模板里仓库地址、版权人都是占位符；「已有文件不覆盖」「非开源不生成」「不生成 `.gitignore`」在 D-OS-11 三条铁律里，并有 BT-OS-17 / 21 与反向验证行对应。
6. **门禁命令**：`npm test`、`npm run build`（`engine/gui/package.json:17-18`）、`node --test`（`CONTRIBUTING.md:52`）、`check-res-keys.mjs`（WinUI README `:121`）、`dotnet build`（`:112`）、`smoke.ps1`（`:118`）、`smoke-ui.ps1`（`:135`）、`engine-cli check`（`CONTRIBUTING.md:21`）都真实存在；`smoke-ui.ps1:1-10`、`smoke.ps1:1-19` 的头注与参数同设计。
7. **工具可用性**：Node v22.22.3（全局 `WebSocket` / `fetch` 都在）、`C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe`、`C:/Program Files/dotnet/dotnet.exe`、`engine/gui/www-dist/index.html` 都存在。
8. **文档自检**：全文没有 TODO / TBD 类遗留占位符；`{{…}}` 与 `<…>` 两种占位符在 D-OS-11 有约定；D-OS-1~30 三十个小节齐全；AutomationId 在 D-OS-23 / D-OS-24 / D-OS-25 / D-OS-28 四处出现的名字互相对得上；文案键 8 + 40 行数与设计自述一致。
9. **环境干净**：检查结束后 `git status` 仍只有 `M engine/INDEX.md` 与两个未跟踪的设计目录（加上本报告）。

## 7. 汇总

**PRD 就绪检查（SKILL Gate 1 报告模板）**

| 层级 | 通过/总数 | 状态 |
|------|----------|------|
| 第一层（G1 业务目标 / G2 功能范围 / G3 角色 / G4 领域对象 / G5 对象关系） | 5/5 | PASS |
| 第二层（T1 业务字段、T1a 被引用、T2 状态流转、T7 数据映射、T8 幂等、T9 输入输出规格 适用；T3 审批、T4 筛选、T5 导出、T6 对接系统 不适用） | 6/6 | PASS |
| 第三层（N1 非功能 / N2 异常 / N3 规则细节 / N4 历史） | 4/4 | INFO |

**API 文档完整性（CH1–CH5、GL）**：不适用——本模块是引擎自带本机工具的增量，没有 DDD 式 API 文档、聚合根与库表；接口规格自含在 D-OS-5~9（GL-001a 日期、GL-002 章节非空两条按本设计核对通过）。

**前后端契约一致性**

| 编号 | 检查项 | 状态 |
|------|--------|------|
| CT-001 | Action 路径与接口对齐 | PASS |
| CT-002 | 请求 / 响应字段与页面字段对应 | PASS |
| CT-003 | 枚举值两端一致 | PASS |
| CT-004 | Action 都有接口 | PASS |
| CT-005 / CT-006 | 列表 / 表单字段来源于接口（总览行 / 请求体） | PASS |
| CT-007 / CT-008 | 字典 Key、分步表单接口 | N/A |

**计数**

- 通过：G1-01 ~ G1-11（11 项；G1-01 附 W-4 / W-5，G1-10 附注）
- 不适用：0 项
- WARN：W-1 ~ W-8（8 条；W-1、W-2 改识别规则，建议先定）
- 提示：I-1 ~ I-7（7 条）
- CRITICAL 违规：0
- **判定：WARN**——按用户既定策略，暂停等用户确认后再进入实现
