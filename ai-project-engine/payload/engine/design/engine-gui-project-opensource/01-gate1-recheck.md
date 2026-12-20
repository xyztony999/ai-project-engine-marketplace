# Gate 1 复核记录 — 修订后的设计是否真的解决了 Gate 1 的发现

> 📎 **全文级参考示例（demo）声明**：本记录里出现的项目名、夹具名（`os-open`、`p3-docs`、`demo`、`stack-a`、`Example Holder` 等）、路径与版权人一律是检查用的中性示例、测试夹具或占位符，不对应任何真实项目配置；随发技术栈只以「#1–#13」指称，不写专名。

| 项 | 值 |
|----|----|
| 复核对象 | `engine/design/engine-gui-project-opensource/00-decisions.md` v1.1（2026-12-19，1434 行，160847 字节，SHA-256 前 8 位 `0c439383`；复核期间该文件未再变动） |
| 对照的报告 | 同目录 `01-gate1-report.md`（判定 WARN：W-1~W-8、提示 I-1~I-7） |
| 复核时间 | 2026-12-19 23:48 前后起，至 2026-12-20 00:30 前后止 |
| 复核者 | Gate 1 复核员（只查不改：除本记录外没有改任何仓内文件；临时脚本与夹具都放在仓外系统临时目录，跑完即删） |
| 源码基准 | 已提交的 `HEAD`。复核中途并行模块开始在同一个工作树里改 `engine/gui`（未提交），见 §5 |
| **判定** | **WARN**——Gate 1 的 8 条 WARN 与 7 条提示全部已解决，逐条有证据（§1）；遗留 4 条不影响实现正确性的小问题与 1 条环境提示（§2） |

## 0. 结论

设计执行者说的三处主要改动都属实，并且能对上源码与官方文本：

- **识别规则**：六个闭源词、去 BOM 落进了 D-OS-2 的求值表，断言 BT-OS-05、07、24~28 与词表一一对上，展示表（D-OS-4、17、18、20、23）与枚举池跟着改了。我按 D-OS-2 的表另写了一份参考实现，44 个夹具行全部符合断言。
- **文档树**：D-OS-31 对 `engine/gui/lib/docs.js` 现状的描述逐行对得上；受影响的既有测试我全仓检索后只有 `engine/gui/test/docs.test.js:117-119` 与 WinUI 冒烟 P3-02 / P3-04，设计列的全，结论（都仍成立）也经参考实现复核。
- **许可证**：两段代码块取出来重算，行数、字节数、SHA-256 与设计里的指纹表全部一致；Apache-2.0 与官方纯文本逐字节相等，MIT 三段正文与 OSI 页面逐字相等（弯引号属实）。
- **走查就绪断言**：在无头 Edge 下实跑，`document.title` 以 `gui.app.title` 开头、`settings.ok` 为真，两条都成立。

遗留的都是文档层面的小出入（反向验证清单里几行「预期红 / 绿」写得比实际宽、BT-OS-29 的「三节」与惯用夹具对不上、BT-OS-20 的替身 git 在 Windows 上只能是 `.exe`、`SEE LICENSE IN` 的大小写口径没写明），不会让实现做错。

另外要如实说明：复核期间工作树在变——并行模块（engine-gui-project-modules）的实现从 2026-12-20 00:01 起开始改 `engine/gui/lib/pipeline.js`、`engine/gui/lib/engine.js`、`engine/gui/server.js` 并新增测试文件。本记录里对这三个文件的行号核对，以它们被改动之前读到的内容（即 `HEAD`）为准；`npm test` 的基线在当前工作树上已经无法单独复验（§5）。

## 1. 逐条核对

写法：「证据」里的 `:行号` 指 `00-decisions.md` 的行号；其它文件写全路径。

### W-1 识别第 3 条把闭源字样当成开源信号 — **已解决**

- 规则：D-OS-2 第 1 条（`:121`）列了六个闭源词 `UNLICENSED` / `NONE` / `PROPRIETARY` / `COMMERCIAL` / `CLOSED` / `ALL RIGHTS RESERVED`，「去首尾空白、转大写后等于」即闭源声明，`isOpen: false`、`source: null`、`detail: null`，并盖过许可证文件；第 3 条（`:123`）改成「非空、不是闭源词、不以 `SEE LICENSE IN` 开头」；词表说明在 `:126`。
- 断言与词表成对：`UNLICENSED` → BT-OS-05（`:1096`，含小写与首尾空格）；`NONE` / `PROPRIETARY` / `COMMERCIAL` / `CLOSED` / `ALL RIGHTS RESERVED` → BT-OS-24 / 25 / 26 / 27 / 28（`:1115-1119`），每条都验「带 `LICENSE` 文件」与「不带」两种，并要求 `source`、`detail` 为 `null`。
- 参考实现实跑（仓外脚本，按 `:119-124` 的表写 `detectOpenSource`）：BT-OS-01~08、24~28 与 S-OS-10 共 44 行全部符合断言，失败 0。表外写法 `Custom`、`EULA`、`ISC` 按第 3 条判开源，与风险表 `:1283` 的口径一致。
- 与展示表自洽：D-OS-4 第 4 行（`:155`）「不开源（闭源声明）、未手动 → 不显示」；D-OS-17 悬停表「其余 → 不渲染」；D-OS-18 添加表单「没信号 | `isOpen` 为 `false`」；D-OS-2 `:127` 写明闭源声明与无信号同形、说明行同一句；枚举池 `null` 的 label 改成「没信号或闭源声明」（`:1339`），闭源词表单列一行（`:1344`）；Q9（`:1360`）保持同形。
- 两处没照报告原话做的地方已在 §4.2 写明（`:1385-1388`）：取闭源词表、界面不变。
- 附带发现（不改变「已解决」的结论）：反向验证清单里「闭源词表」一行（`:1250`）的预期写得偏窄，见 §2 R-1(a)。

### W-2 `package.json` 带 UTF-8 BOM 时漏判 — **已解决**

- D-OS-2「去 BOM」一条（`:128`）：解析前去掉开头的 U+FEFF；仓内先例 `engine/cli/lib/core.js:649` 实读属实（`md.text.replace(/^\uFEFF/, '')`）；`engine/gui-winui/README.md:212-214` 的 BOM 事例实读属实。
- BT-OS-07（`:1098`）加了「带 UTF-8 BOM 的 `package.json`（`\uFEFF{"license":"MIT"}`）且没有许可证文件 → 开源，来源 `package-json`」；参考实现实跑该行通过。S-OS-10（`:64`）同步。

### W-3 OSV-01 的两条就绪断言与实际页面不符 — **已解决**

- OSV-01（`:1162`）改成「`settings.ok` 为真」与「`document.title` 以 `gui.app.title` 开头」。引用核对：`engine/gui/server.js:358`（`{ ok: true, settings: engineInfo() }`）、`:80-102`（`ok` 字段）；`engine/gui/src/App.vue:42-43`（`if (!isTauri) return;`）、`engine/gui/src/native.js:5`、`engine/gui/index.html:7`。
- 无头 Edge 下实跑（仓外脚本：隔离家目录预写 `{"onboarded": true, "lang": "zh-CN"}`，`node engine/gui/server.js --port 0` 起 `HEAD` 版实例，Edge `--headless=new --remote-debugging-port=0`，经 DevTools 协议取值）：
  - 实例端口不是 47730；`GET /api/settings` → 外层 `ok = true`，`settings.ok = true`，`lang = zh-CN`，`onboarded = true`，`source = auto`。
  - 导航后 `location.href` 以实例地址开头，页面已挂载，`isTauri = false`。
  - `document.title` = 「engine 工作台 — 跨项目 profile 管理」；从 `engine/gui/src/lang/zh-CN.mjs` 导入的 `gui.app.title` = 「engine 工作台」。
  - 「以 `gui.app.title` 开头」= **true**；报告指出的旧断言「等于」= false；4 秒后标题不变。
- 全仓没有任何地方写 `document.title`（`engine/gui/src` 与 `engine/gui/index.html` 检索 0 命中），所以这条断言在页面启动后不会翻。

### W-4 「三份文件会出现在文档树根级」与实跑不符 — **已解决（并按用户拍板升格为 D-OS-31）**

- D-OS-11 末句（`:350`）改对了：四份 `.md` 出现在第一节「项目文档（根目录）」，只有 `CLAUDE.md` 可就地编辑，`LICENSE` 不进树。
- **D-OS-31 与 `engine/gui/lib/docs.js` 现状逐行对得上**：`docTree`（`:61-90`）、把仓根 `README.md` / `CLAUDE.md` 点名并进「引擎手册（engine/）」（`:69-76`）、`collectMd`（`:21-32`）、`searchDocs` 的仓根清单（`:185-187`）、编辑白名单（`:93-96`）、头注第 4 行（`:4`）；标题键 `engine/cli/lib/lang/zh-CN.js:326` / `en.js:326`；两端按服务端节标题渲染：Vue `engine/gui/src/components/DocsSection.vue:245-249`（`v-for` 以 `section.title` 作键）、WinUI `ViewModels/DocsSectionViewModel.cs:82-111`（根目录文件不出组行）、DTO `Infrastructure/EngineApi.Docs.cs:20`、注释 `:15-16` 与 `:19`。「两端客户端零改动」属实：两端代码里没有任何按标题内容分支的逻辑（检索「引擎手册」「Engine manual」在两端源码与串表里 0 命中）。
- **受影响的既有测试找全了**（全仓检索「引擎手册」「engineManual」「srv.docs.」「DocsTree」对照）：
  - `engine/gui/test/docs.test.js:117-119`：断言是「有一节标题含『引擎手册』」，夹具写了 `engine/README.md`（`:109`）；参考实现复核，改后仍有「引擎手册（engine/）」一节 → 照过。
  - WinUI 冒烟 P3-02（`tools/smoke-ui/Program.cs:3361-3374`）「节标题恰好 2 个、第一个 = 回读」：夹具 F2 是向导孵化 + 激活自身 profile（`:3265-3280`）；用真实 `scaffoldProject` 建出夹具后对照，现状两节、改后仍两节 → 照过。P3-04（`:3434-3444`）的 F1 是发布闭包的 `engine-root`，闭包里没有仓根文档（`EngineGuiWinUI.csproj:79-86`、WinUI README `:239-248`）→ 树不变。
  - `engine/gui/test/doc-center.test.js` 没有文档树断言；Vue 侧没有文档树的自动化测试；`engine/cli` 侧只有 `test/pack.test.js:76` 往夹具里写了一份 `engine/README.md`（文件内容，与树无关）。
  - 老文档中心独立页另有自己的仓根白名单（`engine/gui/lib/doccenter.js:153`）与根标题（`:60`、`engine/doc-center/server.js:35`），与工作台文档树无关，D-OS-31 不涉及；反链 `projectRefs` 扫的是仓内全量 `.md`（`doccenter.js:261-283`），`CONTRIBUTING.md` / `RELEASING.md` 本来就在反链范围里，不会出现「树里有、反链查不到」。
- **对普通项目的行为变化写了**：场景 S-OS-12（`:66`）、D-OS-31「行为变化」条（`:1320`）、风险表（`:1287`）、更新记录（`:1434`）、DR-03 手册同步（`:1267`）。参考实现对照：仓根有 `README.md` + `CLAUDE.md` 的项目，现状这两份在「引擎手册（engine/）」一节，改后到「项目文档（根目录）」一节。措辞上有一处不够准确，见 §2 R-4。
- 一条测试预期与惯用夹具对不上（BT-OS-29 的「三节」），见 §2 R-2。

### W-5 引用与源码不符的若干处 — **已解决**

逐处对照 `HEAD`：

- (a) WinUI README 行号：`:9`、`:24-28`、`:50-52`、`:62`、`:95`、`:97-98`、`:112`、`:118`、`:121`、`:129-135`、`:143-191`、`:145`、`:148`、`:154-155`、`:177`、`:181-183`、`:187`、`:190-191`、`:193-220`、`:200`、`:208-209`、`:212-214`、`:239-248`、`:245` 全部命中所述内容；根 `README.md:31` 是「跨项目工作台 + 桌面客户端」一条；`engine/gui/README.md:10`、`:11`、`:21`、`:34-37`、`:46-47`、`:54`、`:71-72`、`CONTRIBUTING.md:21`、`:52-55`、`engine/manual/04-workbench.md:16-17`、`:35-36`、`:46`、`:55-57`、`engine/manual/05-new-project.md:13-17`、`:53-59` 全部命中。
- (b) D-OS-29（`:1266`）：`StackWizardDialog` → `:95`、`IncubateWizardViewModel.cs` → `:62`、`Controls/IncubateWizard.xaml(.cs)` → `:97-98`、`ProjectListViewModel.cs` → `:50-51`、`ProjectDetailViewModel.cs` → `:52`，并补上了 `ProjectListViewModel.cs`。
- (c) D-OS-27（`:1134`）改成按并行文档的小节标题引用；该标题「走查脚本赖以成立的几个机制」在 `engine/design/engine-gui-project-modules/00-decisions.md:137` 实存。
- (d) 两处论据：D-OS-2 正文不再拿本仓当实例，Q1（`:1352`）改成「只当写法示例」并说明识别只读项目根的 `package.json`（本仓根目录确实没有 `package.json`；`engine/gui/package.json:4-5` 确是 `private: true` 与 `license: MIT`）；D-OS-9 的对比句（`:317`）改成「总览、设置这些高频接口都不碰 git」——`engine/gui` 下唯一的 git 调用确实是 `scaffold.js:154`。
- (e) D-OS-17（`:774-780`）片段分成两段，注明 `DetailView.vue` 的行变量是 `project`（`engine/gui/src/views/DetailView.vue:120-134`）。
- (f) BT-OS-15（`:1106`）改成「标题后的第一个非空行（模板第 3 行；第 2 行是空行）」，与模板 `:647-651` 一致。
- 提醒：`server.js` / `engine.js` 的行号在复核中途已被并行模块的改动带偏（§5），设计「实现前逐条复核行号」的条款（`:37`、`:1288`）覆盖这种情况。

### W-6 添加表单的提交断言复用同一路径；WinUI 缺夹具表 — **已解决**

- Vue：夹具表（`:1150-1156`）的 F-D / F-E 行写明「每次『新登记』的提交前都先 `DELETE` 一次」；OSV-14（`:1175`）先确认未登记，OSV-15（`:1176`）先摘登记再提交并写明「这一步验的是新登记」；已存在条目的分支单独由 OSV-26（`:1187`）验，并点明对应 `engine/gui/lib/registry.js:42-46`（实读属实）。
- WinUI：新增夹具表 WF-A~E、G、H（`:1196-1204`）；OS-16（未登记直接提交）、OS-17（先 `DELETE` 再提交，「验的是新登记」）、OS-18、OS-19（已登记路径再提交，「验的就是已存在条目的分支」）（`:1223-1226`）；收尾 OS-30（`:1237`）按实际七个夹具写，数对。
- 小瑕疵：夹具标签没有 WF-F，§4.2（`:1397`）写「WF-A~H」容易被读成八个，见 §2 R-5。

### W-7 `LICENSE` 模板没有逐字定稿 — **已解决**

- 两份全文写在 D-OS-12（MIT `:372-384`，Apache-2.0 `:388-593`），各夹在一对 `<!-- LICENSE-…:BEGIN/END -->` 注释之间。
- 指纹重算（仓外脚本，按 LF 取代码块内容，MIT 用测试固定值 `2000` / `Example Holder`）：
  - MIT：9 行、1075 字节、SHA-256 `aaa72659945b72c5bb3d7af76e7238993203a2571b3d0103243aa0218f5b3544`；第 5 / 7 / 9 行 436 / 126 / 464 字节，SHA-256 依次 `24c6b2aa…`、`70760316…`、`db9df723…`——与 `:365`、`:368` 的表逐项相同。
  - Apache-2.0：202 行、11358 字节、SHA-256 `cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30`，纯 ASCII、无 CR、无 BOM，第 1 行为空，第 177 / 179 / 190 行与 `:359` 的描述一致——与 `:366` 的表相同。
- 与官方文本比对（2026-12-20 实取，均 HTTP 200）：`https://www.apache.org/licenses/LICENSE-2.0.txt` 取回 202 行、11358 字节、同一 SHA-256，与设计里的块**逐字节相等**；`https://opensource.org/license/mit` 的版权行是 `Copyright <YEAR> <COPYRIGHT HOLDER>`，三段正文与设计第 5 / 7 / 9 行**逐字相等**，页面用的确实是弯引号（设计里 U+201C、U+201D 各 2 个、直引号 0 个）。
- 指纹断言可执行：BT-OS-35（`:1126`）写的三个数与重算值一致；BT-OS-15 / 16 的分段与整文件指纹（`:1106-1107`）同理；本仓 `core.autocrlf=true` 且没有 `.gitattributes`（实查），设计「出稿后先归一成 LF 再写」的规定能保证指纹不随检出平台变。代码块里没有反引号与 `${`，可以原样放进 `scaffold.js` 的模板字符串。
- 附带发现：反向验证清单「许可证指纹」一行（`:1256`）对 BT-OS-15 的预期写错了，见 §2 R-1(b)。

### W-8 走查截图的入库口径与隐私 — **已解决**

- 根 `.gitignore:12-13` 有 `engine/design/*/verify-shots/`（主会话加的未提交改动）；`git check-ignore -v` 对本模块与并行模块的截图路径都命中该条。
- 硬要求 9（`:1144`）写明「截图不入库」与「许可证步的截图一律在把版权人输入框换成占位符之后拍」；OSV-19（`:1180`）、OS-22（`:1229`）、D-OS-28 隐私条（`:1240`）、D-OS-19（`:840`）、D-OS-9（`:326`）、风险表（`:1286`）口径一致。
- ER-05 顺带核了：设计全文不含本机 git 用户名（检索 0 命中）。

### 提示 I-1 ~ I-7 — **全部已落进对应决策**

| 提示 | 落点 | 核对 |
|------|------|------|
| I-1 | D-OS-7「入参归一」（`:264`）、D-OS-9 超时 3000 毫秒（`:316`）、BT-OS-20 / 37（`:1111`、`:1128`） | 已落。BT-OS-20 的三个用例本机实跑：「`env: { PATH: '' }` → `null`」「`env: {}` 仍找得到 git」两条与设计一致；「替身 git 卡住」一条有可行性的讲究，见 §2 R-3 |
| I-2 | D-OS-18（`:809`） | 已写明 `osTouched` 随路径变化清空是有意行为 |
| I-3 | D-OS-11（`:345`）、BT-OS-36（`:1127`） | 单遍正则替换，推演与断言一致 |
| I-4 | D-OS-19（`:839`）、D-OS-24（`:996`）、OSV-22 / 23、OS-25 / 26 | 两个分支都接 `gui.wiz.createdOs` / `AddWiz.CreatedOs`；现有分支写法见 `engine/gui/src/components/WizardSteps.vue:117-119` |
| I-5 | D-OS-21 的 id 表（`:916-932`） | OSV 行用到的 19 个 id 选择器全部在表里（脚本对账） |
| I-6 | D-OS-25（`:1025-1050`） | 40 对键名列全；机械映射逐对相符、前缀都在 `check-res-keys.mjs:305` 的白名单里、与现有 442 键无撞键（脚本对账）；`CreatedOsSuffix` 只剩两处是有意说明改名 |
| I-7 | D-OS-2「已知漏判」（`:134`） | 四种写法与子目录都登记了 |

## 2. 仍未解决或新引入的问题

都不影响实现做对，按严重度从高到低排；没有会让实现做错或自相矛盾的阻断项。

**R-1（低）反向验证清单有三行的「预期红 / 绿」写得比实际宽。** 都是 v1.1 新增或改动的行；实施者照着做反向验证时会发现实际红行与文档对不上。我用参考实现模拟过，建议改成「按行如实记录实际红行」。

- (a) `:1250`「闭源词表缩回只有 `UNLICENSED` → BT-OS-24~28 里『带 `LICENSE` 文件』的断言红，其余绿」。实际「不带文件」的五种也红：词表少了之后 `NONE` 等落到第 3 条判开源，「不带 → 不开源」不成立。模拟结果：带文件 5 红、不带文件 5 红。
- (b) `:1256`「把 MIT 权限段删掉一个词 → BT-OS-35 的 SHA-256 断言红；BT-OS-15 的片段断言仍绿」。v1.1 的 BT-OS-15（`:1106`）自己就含第 5、7、9 行的 SHA-256，删词后 BT-OS-15 同样红，「仍绿」不成立。
- (c) `:1257`「把仓根文档并回『引擎手册』一节 → BT-OS-29~34 红，OSV-27 与 OS-27 红」。BT-OS-33 验的是编辑白名单（设计明说白名单不动），怎么改文档树都不会红；BT-OS-30 的三条断言不看节标题，也不红；BT-OS-32 验的是搜索，按这行字面的变异（只动树）同样不红；如果变异是「四个名字都留下、只并进引擎手册节」，BT-OS-34、OSV-27、OS-27 也是绿的（它们只看文件、不看标题）。模拟结果：退回旧行为时红的是 29、31、34 与两条走查 / 冒烟行；四个名字并节时只有 29、31 红。
- 同类的还有一行是 v1.0 就有的：`:1249`「识别函数恒返回无信号 → BT-OS-01~07 红」，实际 BT-OS-05、07（全是反向断言）仍是绿的，而 BT-OS-15 的「总览行开源、来源 `license-file`」会红。不在 Gate 1 的发现里，顺手记一笔。

**R-2（低）BT-OS-29 的「三节」与测试惯用夹具对不上。** `:1120` 写「仓根四份 + `engine/README.md` → 三节」，没有指定夹具。`engine/gui` 的测试惯用 `mkRepo()`（`engine/cli/test/helper.js:65`，`engine/gui/test/docs.test.js:107` 就在用），它默认带链内栈与激活业务两个 profile 节；参考实现实跑，这种夹具改后是四节（项目文档 / 引擎手册 / 栈节 / 业务节）。实施者要么给 BT-OS-29 配一个只有一个 profile 节的夹具，要么把预期改成四节。次序与两节的文件内容本身没问题。

**R-3（提示）BT-OS-20 的「替身 git 卡住」在 Windows + Node 22 下只有 `.exe` 替身可行。** `:1111` 写「把一个休眠不退出的替身 `git` 放进临时目录顶替真 git、传小超时」，没说替身是什么形态。本机实跑（Node v22.22.3）：`.cmd` 替身即使把 `PATHEXT` 一起注入，`spawnSync` 也找不到（`ENOENT`），`gitUserName()` 照样返回 `null`——断言「返回 `null` 且不抛」会因为「找不到 git」而通过，根本没走到超时分支。可行做法是把 `process.execPath` 复制成 `git.exe`，用注入的 `env.NODE_OPTIONS=--require <卡住的脚本>` 让它不退出；实跑 50 毫秒与 1500 毫秒两个超时都按期 `ETIMEDOUT`。建议 BT-OS-20 补一句「断言耗时不少于超时值」，并注明替身必须是 `.exe`。

**R-4（提示）两处措辞不够准确。**

- D-OS-31 的行为变化（`:1320`）与风险表（`:1287`）写「仓根有 `README.md` 或 `CLAUDE.md` 的项目，详情页文档树都会多出第一节」。对没有 `engine/*.md` 的普通项目（最常见的情况）不准确：现状只有一节「引擎手册（engine/）」装着这两份，改后还是一节，只是标题换成「项目文档（根目录）」（参考实现对照：1 节 → 1 节）。意图没错，建议改成「有 `engine/` 手册的项目多出一节；没有的项目那一节改标题」。
- `SEE LICENSE IN` 的大小写口径没写：第 1 条写明了「去空白、转大写」，第 3 条的「不以 `SEE LICENSE IN` 开头」没说是否忽略大小写。照字面（区分大小写）写的话，`see license in x.md` 会被判开源。v1.0 就有这个空白，不是本轮引入；本轮把旁边那条比较写明确了，建议顺手补一句。

**R-5（轻微）夹具标签跳号。** WinUI 夹具表是 WF-A~E、G、H，没有 WF-F；`:1397` 的「WF-A~H」容易被读成八个。OS-30 的「七个」与 `:1209` 的「WF-A~E 五个」都对，只是标签不连续。

**R-6（环境提示，不是设计的问题）复核期间工作树在变，测试基线无法单独复验。** 见 §5。

## 3. 执行记录

| # | 做了什么 | 结果 |
|---|---------|------|
| 1 | 通读 `01-gate1-report.md`（260 行）与 `00-decisions.md` v1.1（1434 行）；按设计引用逐个实读 `HEAD` 下的源码：`engine/gui/lib/{docs,registry,scaffold,engine,doccenter}.js`、`engine/gui/server.js`、`engine/gui/src/{App.vue,native.js}`、`engine/gui/index.html`、`www-dist/index.html`、`views/DetailView.vue`、`components/{WizardSteps,DocsSection}.vue`、`lang/zh-CN.mjs`、`engine/gui/test/{docs,domains,doc-center}.test.js`、`engine/gui-winui/{EngineGuiWinUI.csproj,README.md}`、`Infrastructure/EngineApi.Docs.cs`、`ViewModels/DocsSectionViewModel.cs`、`tools/smoke-ui/Program.cs`、`tools/check-res-keys.mjs`、`engine/cli/lib/{core,lang/zh-CN,lang/en}.js`、`engine/cli/test/{helper,i18n,pack}.test.js`、`.gitignore`、根 `README.md` / `LICENSE` / `CONTRIBUTING.md`、`engine/gui/README.md`、`engine/manual/{04-workbench,05-new-project}.md`、`.claude/rules/engine-rules.md` | §1 各条的行号证据 |
| 2 | `grep -rn "引擎手册"` 全仓（排除 `node_modules`、`www-dist`、`bin`、`obj`、`.git`），另检索 `engineManual`、`srv.docs.`、`DocsTree`、`'README.md'` / `'CLAUDE.md'` 的硬编码、`docTree(` / `searchDocs(` / `editableInfo(` 的调用方、`document.title` | §1 W-4；GUI 测试里只有 `docs.test.js:116-119` 断言文档树；两端没有按节标题分支的代码 |
| 3 | 仓外脚本：从设计里取出两段许可证代码块，重算行数 / 字节数 / SHA-256；实取 Apache 官方纯文本与 OSI 的 MIT 页比对 | §1 W-7，全部一致 |
| 4 | 仓外脚本：隔离实例 + 无头 Edge 实取 `GET /api/settings` 与 `document.title` | §1 W-3，两条断言都成立；收尾只按 PID 结束，事后确认没有命令行带本次专属目录的残留 Edge 进程 |
| 5 | 仓外脚本：按 D-OS-2 的表写 `detectOpenSource` 参考实现，跑 BT-OS-01~08、24~28、S-OS-10 与表外写法共 44 行；再模拟两种反向验证变异（词表缩回 `UNLICENSED`；恒返回无信号） | 44 行全过；反向验证的实际红行见 §2 R-1 |
| 6 | 仓外脚本：按 D-OS-31 写 `docTree` 参考实现，用真实 `core` / `scaffoldProject` 建七组夹具，与真实的 `docs.docTree`（现状）对照 | §1 W-4：`docs.test.js` 的 `:117` 仍成立；冒烟 F2 仍是两节；BT-OS-29 用 `mkRepo()` 是四节（§2 R-2）；BT-OS-34 的「四个文件」成立 |
| 7 | 仓外脚本：模拟「仓根文档并回引擎手册节」的两种变异，看 BT-OS-29 / 30 / 34 与两条走查 / 冒烟行的红绿 | §2 R-1(c) |
| 8 | 仓外脚本：解析 D-OS-16 / 21 / 25 三张表，重放 `check-res-keys.mjs` 的值级规则（R3 / R4 / R10 / R11 与 R5 / R6 预演）、键前缀正则、机械映射、与现有字典 / 串表的撞键；对账 OSV / OS 行用到的 id、AutomationId、串表键 | 0 失败：D-OS-16 共 9 行（8 新无撞键、1 改值的键实存，旧文案只在 `engine/cli/lib/lang/zh-CN.js:302`）；D-OS-21 共 40 行，前缀 4 / 10 / 6 / 20；WinUI 现有 442 键，加 40 后 482；OSV 27 行、OS 30 行、BT-OS 37 行、D-OS 31 节，编号连续 |
| 9 | `git check-ignore -v engine/design/engine-gui-project-opensource/verify-shots/OSV-19.png`（另验并行模块的同名路径） | 命中 `.gitignore:13` |
| 10 | `cd engine/gui && npm test`（即 `node --test`），共 32 次，分四批 | 第 1~11 次（00:04—00:06）：每次 46 条，10 次 46/46，1 次 45/46，红的是 `engine/gui/test/domains.test.js:102`「领域快照 e2e：rich / fallback / none 三态」（失败详情当时没有留档）；第 12 次（00:06）：47 条，红的是并行模块新增的 `engine/gui/test/modules.test.js`（整文件退出码 1）；第 13~32 次（00:14—00:15）：每次 64 条、63 过，红的每次都是并行模块的 V 系列新用例（先是「V8 对齐」，后是「V7 降级五输入」），原有 46 条在 32 次里除上述一次外全部通过。见 §5 |
| 11 | `cd engine/cli && node --test` 1 次 | `# tests 102 / pass 102 / fail 0` |
| 12 | `node engine/gui-winui/tools/check-res-keys.mjs` 1 次 | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，exit 0 |
| 13 | `node engine/cli/bin/engine-cli.js check <技术栈名> --root .`，13 个随发技术栈逐个跑，数输出里提到本设计目录的行数 | 13 次都是 0 行；写入本记录后对 13 个技术栈再各跑两次（一次数本设计目录、一次数本记录文件），仍都是 0 行（本记录文件头 40 行内有全文级声明） |
| 14 | `git config --get user.name` 取到的名字在设计全文里检索 | 0 命中（ER-05） |
| 15 | 仓外脚本：`spawnSync('git', …)` 的五个探针（`PATH` 为空串 / `env` 为空对象 / `.cmd` 替身 / `node.exe` 副本 + `--require` 卡住 + 50 与 1500 毫秒超时 / `cwd` 不存在） | §1 I-1 与 §2 R-3 |

**没有执行、或没能做成的（如实登记）**

- `cd engine/gui && npm run build`、`dotnet build engine/gui-winui -c Release`、`smoke.ps1`、`smoke-ui.ps1`、`verify-vue.mjs`：会写 `www-dist` / `bin` / `obj`，或脚本尚不存在；复核员只读，不跑。
- WinUI 冒烟 P3-02 / P3-04 与 Vue 走查 OSV-27 / WinUI 冒烟 OS-27 在改动后的真实运行：没有改动后的构建，只能用参考实现对照（§1 W-4）。
- 「46 条全过」的干净基线复验：想在 `HEAD` 的导出件上跑一次 `node --test`（`git archive HEAD engine` 导出到仓外临时目录），结果挂住不结束（超过 200 秒，原因未查），已终止；当前工作树又带着并行模块的在途改动（§5）。所以这一项**没有做成**，我能给的只有第 10 行的原始记录。
- `domains.test.js:102` 那一次失败的原因：没有留下失败详情，后来 31 次没有再出现；不能断定是既有的偶发问题还是并行会话在途改动造成的。
- 真机项（悬停提示、画刷取值、`RadioButton` 可读名的 UIA 形态）：没有运行中的客户端，未实测。
- 并行模块 v2 交付后的代码：仍在实现中，设计里「实现前逐条复核行号」这一步现在做不了。

## 4. 挑不出毛病的部分核对了什么

1. **编号与自洽**：D-OS-1~31 连续；BT-OS-1~37、OSV-01~27、OS-01~30 连续无缺号；§4.2 的表把 W-1~W-8、I-1~I-7 十五条都列了落点，落点行号逐个打开核对属实；§4.3 自述的「D-OS-16 的 9 行、D-OS-21 的 40 行」与表的实际行数一致。
2. **文案表**：D-OS-21 的 40 对键 zh / en 占位符成对且从 1 连续，en 不含中文与全角标点；D-OS-16 的 8 条新短句与现有 `engine/cli/lib/lang` 无撞键，en 值不含 CJK（`engine/cli/test/i18n.test.js:20-30` 的口径）。
3. **走查 / 冒烟行引用的钩子**：OSV 行用到的 19 个 id 选择器、OS 行用到的 16 个本模块 AutomationId、D-OS-24 正文提到的 12 个 AutomationId，全部在两张表里；OS 行引用的 18 个串表键、OSV 行引用的 27 个 Vue 键都有出处（现有或新增）。
4. **规则与技能的引用**：`.claude/rules/engine-rules.md:23-24`、`:26-27`、`:34-44`、`:59`、`:64-67`，`.claude/skills/design/SKILL.md:151-177`，`.claude/skills/design/d4-interaction.md:216-231` 都命中所述内容。
5. **本仓例子的引用**：`LICENSE:1` 是 `MIT License`、`LICENSE:3` 是 `Copyright (c) …` 的写法（只核了形式，没有把版权人写进本记录）；根 `README.md:5` 是 MIT 徽章行。
6. **环境干净**：除本记录外没有改任何仓内文件；我启动的进程（Edge、临时实例、替身 git、导出件上的测试进程）都已结束；仓外脚本目录已删。测试套件每次运行都会在系统临时目录留下夹具目录（既有行为），本次三十多次运行同样留下，因为与并行会话的夹具混在一起、无法安全区分，没有清理。

## 5. 环境说明：复核期间并行模块在同一工作树里开始实现

- 会话开始时 `git status` 只有 `M .gitignore`、`M engine/INDEX.md` 与两个未跟踪的设计目录。约 00:07 再看时多了：`M engine/gui/lib/pipeline.js`（最后写入 00:01:32）、`M engine/gui/lib/engine.js`（00:02:25）、`M engine/gui/server.js`（00:02:46）、`?? engine/gui/test/modules.test.js`，之后又出现 `?? engine/gui/test/settings.test.js`。新增测试文件的文件头写明属于 engine-gui-project-modules 的后端单测。
- 对本记录的影响：
  - 我读 `server.js` / `engine.js` 的时间在 00:01 之前（当时 `git status` 显示这两个文件未改动），§1 里的行号以 `HEAD` 为准。现在这两个文件的行号已经带偏：`server.js` 在 `:20` 后多 11 行、`:90` 后多 1 行、`:400` 后多 7 行，路由分发从 `:702` 挪到 `:721`、`main` 从 `:719` 到 `:738`。设计已有「实现前以 v2 交付后的代码逐条复核行号」的条款（`:37`、`:1288`），不算缺陷，但 W-5 里对 `server.js` / `engine.js` 的更正不能当成最终行号用。
  - `npm test` 不再是「46 条」：我第 10~32 次运行时已经包含并行模块的在途用例（47 条、64 条），红的全是对方正在写的用例。设计 §4.4 写的「11 次 10 过 1 败」我无法在干净树上复验（§3 未执行项）。
  - 两份设计没有正面冲突：并行模块的设计不改文档树、不加 `srv.docs.*` 键；双方都会往 `LeakDataIds` 表加条目，后做的那个要按当时的行号对。
- 提请主会话注意：本模块的实现排在并行模块 v2 交付之后，但目前两个会话共用一个工作树；在 v2 交付并提交之前跑的任何门禁，结果都会混进对方的在途改动。
