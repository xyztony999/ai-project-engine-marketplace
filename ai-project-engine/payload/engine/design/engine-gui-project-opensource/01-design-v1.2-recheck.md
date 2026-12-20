# 设计整理复核记录 — 00-decisions.md v1.2 的 R-1~R-5 并入与 v2 行号重核

> 📎 **全文级参考示例（demo）声明**：本记录里出现的项目名、夹具名（`os-open`、`os-pkg`、`demo`、`stack-a`、`Example Holder` 等）、路径与版权人一律是检查用的中性示例、测试夹具或占位符，不对应任何真实项目配置；随发技术栈只以「#1–#13」指称，不写专名。

| 项 | 值 |
|----|-----|
| 复核对象 | `engine/design/engine-gui-project-opensource/00-decisions.md` v1.2（2026-12-20，1442 行，166893 字节，SHA-256 前 8 位 `6f8f6073`；复核期间该文件未再变动） |
| 依据 | 同目录 `01-gate1-recheck.md`（判定 WARN：R-1~R-5 为遗留问题，R-6 为环境提示）、同目录 `01-gate1-report.md`（判定 WARN：W-1~W-8、I-1~I-7） |
| 源码基准 | `HEAD` = `6a213a2`（2026-12-20 11:00:40，「项目功能模块列表 v2」交付提交），工作树干净（除 `M 00-decisions.md`） |
| 复核时间 | 2026-12-20 |
| 复核者 | 设计整理复核员（只查不改：除本记录外没有改任何仓内文件；临时脚本与夹具均在仓外系统临时目录，用完即删） |
| **判定** | **WARN**——R-1~R-5 的 5 项修改主体都属实且能对上代码 / 夹具（§1）；过时的「复检未执行」已更正（§2）；抽查 100+ 处行号引用全部命中现行代码（§3）；v1.1 的 8 条 WARN 与 7 条提示没有被弄坏（§4）。遗留 4 条低级别文档出入，见 §5，无阻断项 |

## 0. 结论

设计执行者说的改动逐条属实：

- **R-1~R-5 都改了**：反向验证清单四行、BT-OS-29 夹具、BT-OS-20 替身 git、文档树行为措辞与 `SEE LICENSE IN` 大小写、WinUI 夹具标签（`WF-A` 起，见 §1）。
- **「复检未执行」已改**：v1.1 的「正式的 Gate 1 复检本轮未执行」已删除，改为指向 `01-gate1-recheck.md` 的判定与并入说明（§2）。
- **v2 行号重核属实**：v1.2 改动的每一处「文件:行号」都逐个打开现行代码核对命中（`server.js`、Vue `src`、`engine/gui-winui`、两份 README、`smoke-ui/Program.cs`、`engine/gui/README.md` 等，§3）；`engine/gui/lib/pipeline.js` 在设计里没有行号引用（只在 D-OS-8 响应示例 `:300` 的 `"pipeline"` 键里出现，不是引用）。
- **基线属实**：三项复核实跑结果与设计 §4.4 / D-OS-25 / D-OS-26 写的完全一致（§6）。
- **遗留**：4 条低级别问题，都是文档表述层面的（反向验证一行对 BT-OS-07 的归类不准、把两个 v2 之前就有的功能说成 v2 新增、一处 `require` 相对路径写错、v1.1 更新记录仍保留旧行为措辞），不影响实现做对，也不会让前后规格对做错；按标准判 **WARN**。

## 1. R-1~R-5 逐条核对

写法：「证据」里的 `:行号` 指 `00-decisions.md` v1.2 的行号；其它文件写全路径。

### R-1 反向验证清单四行 — **已改；三行改对，第四行仍有一处错（§5 F-1）**

- **(a) 闭源词表缩回只有 `UNLICENSED`（`:1251`）**：改成「BT-OS-24~28 的『带 `LICENSE` 文件』与『不带』两组断言全红（共 10 处）」。与 BT-OS-24~28（`:1116-1120`）逐条对得上：两组各 5 条共 10 处；词表少了之后 `NONE` 等落到第 3 条判开源，带文件走第 2 条也判开源——两组都红。**正确**。
- **(b) MIT 权限段删一个词（`:1257`）**：改成「BT-OS-35 的整文件 SHA-256 断言红，BT-OS-15 的第 5、7、9 行分段 SHA-256 断言也红（BT-OS-15 不只查片段）」。BT-OS-15（`:1107`）确实写有「第 5、7、9 行的 SHA-256 等于 D-OS-12 的三段指纹」，BT-OS-35（`:1127`）是整文件指纹；第 5 行是权限段，删词两行都红。**正确**。
- **(c) 文档树新节（`:1258`）**：改成「BT-OS-29、31、34 与 OSV-27、OS-27 红（BT-OS-30 不看节标题、BT-OS-32 验搜索、BT-OS-33 验白名单，均仍绿；既有 P3-02 与 `docs.test.js` 的树断言只认节数与回读，仍绿）；若只把四个名字都并进引擎手册节、不删它们，则只有 BT-OS-29、31 红」。逐条核对 BT-OS-29~34（`:1121-1126`）、OSV-27（`:1189`）、OS-27（`:1235`）、`engine/gui/test/docs.test.js:117` 与 `engine/gui-winui/tools/smoke-ui/Program.cs:3423-3435`（P3-02 的夹具 F2 在 `:3327-3349`，仓根只有 `CLAUDE.md`）：与模拟结果一致。**正确**。
- **第四行「识别函数恒返回无信号」（`:1250`）**：从 v1.0/v1.1 的「BT-OS-01~07 红，其余绿」改成细列，方向对（BT-OS-01、02、04、06 的正向断言红、BT-OS-15 的「总览行开源、来源 `license-file`」红，都属实）；但写「BT-OS-03、05、07 全是反向断言，仍绿」不对——BT-OS-07（`:1099`）含一条**正向** BOM 断言（带 BOM 的 `package.json` 仍识别为开源、来源 `package-json`），恒定返回无信号时它也会红。详见 §5 F-1。

### R-2 BT-OS-29 夹具 — **已改且正确**

- `:1121` 指定 `mkRepo({ active: 'demo', stacks: [] })`（`engine/cli/test/helper.js:65`），并说明默认 `mkRepo()` 带 `stack-a` 与 `demo` 两个 profile 节、该夹具改后是四节。
- 实跑（仓外一次性 `node` 脚本，见 §6 第 4 条）：`mkRepo({ active: 'demo', stacks: [] })` 的 `settingsActive=demo`、`settingsStacks=[]`，激活链只有 `['demo']` 一个 profile；按 D-OS-31 写参考 `docTree`，同一夹具加写 `README.md`、`CONTRIBUTING.md`、`RELEASING.md` 与 `engine/README.md` 后**恰好 3 节**，标题依次「项目文档（根目录）」「引擎手册（engine/）」「demo（业务·激活）」，第一节文件依次 `README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md`，第二节只有 `engine/README.md`；默认 `mkRepo()` 同条件为 **4 节**。与 `:1121` 逐项相同。**正确**。

### R-3 BT-OS-20 替身 git — **已改且做法可行**

- `:1112` 写明：临时目录放 `process.execPath` 副本命名 `git.exe`（`.cmd` / `.bat` 即使补 `PATHEXT` 也 `ENOENT`，替身必须是 `.exe`），注入 `PATH` 指向该目录并设 `NODE_OPTIONS=--require <卡住脚本>`（`setInterval(() => {}, 1e6)` 即可），`timeout: 50` → 返回 `null` 且不抛，**耗时不少于超时值**（≥ 50 毫秒）。
- 本机实跑（Node v22.22.3，仓外临时目录，见 §6 第 5 条）：`.exe` 副本 + `--require` 卡住脚本在 `timeout: 50` 下返回 `error=ETIMEDOUT`、耗时 64 / 129 / 141 毫秒（≥ 50）；只留 `.cmd` 替身且 `PATH` 只指临时目录时 `error=ENOENT`、耗时 1 毫秒，确实走不到超时分支。**做法与断言可执行，文字准确**。

### R-4 文档树行为措辞与 `SEE LICENSE IN` 大小写 — **已改且正确（v1.1 更新记录行仍留旧措辞，§5 F-4）**

- 行为措辞三处都改成「有 `engine/` 手册的项目多出一节；没有 `engine/` 手册、只有仓根文档的项目仍是一节，那一节改标题为『项目文档（根目录）』」：S-OS-12（`:66`）、D-OS-30 风险表（`:1288`）、D-OS-31 行为变化（`:1321`，另补「两样都没有的项目仍然不出节」）。与 D-OS-31 决策（`:1312` 仓根一个都没有时不出节）一致。
- `SEE LICENSE IN`：D-OS-2 第 3 条（`:123`）「转大写后不以 `SEE LICENSE IN` 开头」、第 4 条（`:124`）「转大写后以 `SEE LICENSE IN` 开头（不区分大小写）」、说明行（`:128`）举了 `SEE LICENSE IN LICENSE.md` 与 `see license in license.md` 两例；BT-OS-07（`:1099`）断言成对写「以 `SEE LICENSE IN` 或小写 `see license in` 开头（大小写成对）→ 无信号」。三处口径一致。**正确**。
- 遗留：更新记录 v1.1 行（`:1441`）仍写「所有仓根有 `README.md` / `CLAUDE.md` 的项目，详情页文档树都会多出第一节」，与改正后的三处措辞相左；见 §5 F-4。

### R-5 WinUI 夹具标签 — **已改且正确**

- 夹具表（`:1197-1205`）实际是 WF-A `os-open`、WF-B `os-pkg`、WF-C `os-plain`、WF-D `os-lic`、WF-E `os-nolic`、WF-G `os-ui`、WF-H `os-plain2`，共七个；OS-02（`:1210`）写「WF-A~E 五个」，OS-30（`:1238`）列全七个项目，§4.2 的 W-6 行（`:1398`）改成「WF-A~E、WF-G、WF-H 七个夹具」。全文 grep `WF-A~H` 无命中（`WF-A~E` 仅 OS-02 的五个服务端夹具用法，正确）。**正确**。

## 2. 过时的「复检未执行」 — **已更正**

- v1.1 的「正式的 Gate 1 复检本轮未执行，由流水线下一步做。」在 v1.2 全文已无命中（grep 0 行）。
- 现在是 `:1431`：「正式的 Gate 1 复检已执行（同目录 `01-gate1-recheck.md`）：判定 WARN，Gate 1 的 8 条 WARN 与 7 条提示全部已解决；复核遗留的 R-1~R-5 已并入本版 v1.2（R-6 是环境提示，不是设计问题）」；头部输入源（`:11`）也补了同目录 `01-gate1-recheck.md`（判定 WARN）。与 `01-gate1-recheck.md:7`、`:12` 的记录一致。**已更正**。

## 3. 行号引用抽查（实际逐个打开现行代码核对）

抽查覆盖 **100+ 处**，其中 v1.2 改动过的行号引用逐个核对，全部命中；优先核了 v2 改过的文件。

| 文件 | 核对过的引用（`00-decisions.md` 位置 → 现行代码命中） |
|------|------|
| `engine/gui/server.js` | `:20`（i18n require，:46）；`:91-114` `engineInfo()`（OSV-01）；`:277-288` POST /api/projects（D-OS-6）；`:282` validateRoot（D-OS-7）；`:289` / `:293` 十六进制 `:id` 路由（D-OS-7）；`:293-314` PATCH（D-OS-6）；`:334` / `:341` doc / search 路由（D-OS-7）；`:345-367` / `:356-363` overview（§0.5、D-OS-5）；`:370` settings 响应（OSV-01）；`:373-387` PUT settings 的 `engineRoot: null`（D-OS-6）；`:48` dist 检查（D-OS-27 硬要求 4）；`:503-517` / `:516` catalog（§0.5、D-OS-9）；`:520-574` / `:520-567` wizard（§0.5、D-OS-8）；`:555` scaffold 调用、`:566` registry.add（D-OS-11、D-OS-10）；`:571-573` catch（D-OS-8）；`:725` 请求体只读三方法（§0.5）；`:744-745` initLang、`:746` / `:757` 启动 URL / 日志（D-OS-27 硬要求 3、4）。**全部命中** |
| `engine/gui/lib/engine.js` | `:16` `SETTINGS_FILE = path.join(os.homedir(), …)`（D-27 硬要求 3）。**命中** |
| `engine/gui/lib/pipeline.js` | 设计没有行号引用（仅 D-OS-8 响应示例里的键名 `pipeline`，`:300`），无引用可核 |
| `engine/gui/src` | `ListView.vue:2`、`:114-122`；`DetailView.vue:70-79`、`:91`、`:121-135`（行变量 `project`）、`:136-140`（含 `:139` 条件钮「重新激活」）、`:141-145`、`:141-150`；`AddView.vue:25-39`、`:79-98`（手动表单仍硬编码中文、模式卡走字典）；`WizardSteps.vue:16-30`、`:36-40`、`:108-115`、`:117-119`、`:121-123`、`:131-203`、`:187-195`、`:197`；`store.js:108-120`；`App.vue:24`、`:42-43`；`native.js:5`；`index.html:7`；`lang/zh-CN.mjs:278-279`、`:374`；`test/i18n.test.mjs:18-45`；`components/DocsSection.vue:245-249`；`router.js:8-24`；`api.js:8-10`；`styles.css:191-200`、`:202`、`:205-211`、`:225`、`:230`、`:250-254`、`:293-294`、`:354-356`、`:361`。**全部命中** |
| `engine/gui-winui` | README 的 `:10`、`:25-29`、`:51-53`、`:63`、`:101-102`、`:116`、`:122`、`:125`、`:133-143`、`:145`、`:153-201`、`:155`、`:158`、`:164`、`:165`、`:187`、`:191-193`、`:197`、`:200-201`、`:203-230`、`:210`、`:218-219`、`:222-224`、`:249-258`、`:255`；`EngineApi.cs:3-4`、`:53`、`:56-68`、`:70-71`、`:117-122`、`:132-136`；`EngineApi.Project.cs:1-3`、`:19-20`、`:78-92`、`:87-92`；`EngineApi.Stacks.cs:52`、`:56`、`:86-93`、`:92`、`:106-124`、`:108-116`；`EngineApi.Docs.cs:15-16`、`:19`、`:20`；`ProjectListViewModel.cs:17-37`、`:72-109`、`:255-269`；`ProjectDetailViewModel.cs:21-24`、`:120`；`ProjectDetailPage.xaml:126-141`、`:153-179`、`:182-209`、`:188-192`；`ProjectDetailPage.xaml.cs:48`、`:347-392`；`AddProjectPage.xaml:116-171`；`AddProjectPage.xaml.cs:191-219`、`:204`；`StackDetailPage.xaml.cs:503`；`IncubateWizard.xaml:39-51`、`:54-222`、`:225-231`、`:234-251`；`IncubateWizard.xaml.cs:133-205`、`:142-205`、`:217`；`IncubateWizardViewModel.cs:10-35`、`:106-121`、`:155`；`OnboardingDialog.xaml:34-42`；`ProjectListPage.xaml:242-325`、`:275-284`；`DocsSectionViewModel.cs:82-111`。**全部命中** |
| `engine/gui-winui/tools` | `smoke-ui/Program.cs:1-195`、`:223-224`、`:1448`、`:54`、`:75`、`:100`、`:103`、`:143`、`:173`、`:181-183`、`:3327-3349`、`:3423-3435`、`:9032-9033`、`:9034-9067`（`AddWizPreview` 在 `:9063`）、`:9199`；`check-res-keys.mjs:1-18`、`:75-91`、`:94-100`、`:114-232`、`:305`、`:321-330`、`:332-346`、`:348-368`。**全部命中** |
| 其余后端 / 测试 / 文档 | `registry.js:2-3`、`:10-11`、`:26-31`、`:38-51`、`:42-46`、`:43`、`:47`、`:62-69`、`:71-82`；`scaffold.js:3-6`、`:29-34`、`:107`、`:115`、`:117-125`、`:137-138`、`:147`、`:148`、`:152-158`；`docs.js:4`、`:21-32`、`:61-90`、`:69-76`、`:84`、`:93-96`、`:185-187`；`history.js:14`；`doccenter.js:57-70`、`:60`、`:74-81`；`core.js:32`、`:37`、`:607-642`、`:649`；`zh-CN.js:313-317`、`:326`；`en.js:326`；`helper.js:65`；`i18n.test.js:20-29`；`docs.test.js:109`、`:117-119`、`:123`；`doc-center.test.js:184`；`gui.test.js:12-14`、`:12-38`、`:40-129`、`:192-204`；`improvements.test.js:41-60`、`:132-172`；`engine/gui/README.md:10`、`:11`、`:21`、`:34-38`、`:49`、`:50`、`:57`、`:74-75`；`engine/manual/04-workbench.md:16-17`、`:35-36`、`:46`、`:55-57`；`05-new-project.md:13-17`、`:53-59`；根 `README.md:5`、`:31`；`CONTRIBUTING.md:21`、`:52-55`；`package.json:4-5`、`:17`、`:18`；`engine/gui/package.json:4-5`；`.gitignore:12-13`（`git check-ignore -v` 命中 `.gitignore:13`）；`.claude/rules/engine-rules.md:23-24`、`:26-27`、`:34-44`、`:59`、`:64-67`；`.claude/skills/design/SKILL.md:151-177`；`d4-interaction.md:216-231`。**全部命中** |
| 并行模块设计文档 | D-OS-27 按加粗小标题「走查脚本赖以成立的几个机制」引用（不写行号）；该标题实存于 `engine/design/engine-gui-project-modules/00-decisions.md:137`。**命中** |

一处文字性出入（不是行号错，见 §5 F-3）：`:46` 说「`server.js` 经 `../../cli/lib/i18n` 取串（`engine/gui/server.js:20`）」，行号 `:20` 确实命中，但该行实际是 `require('../cli/lib/i18n')`；`../../cli/lib/i18n` 是 `engine/gui/lib/*.js`（如 `docs.js:2`）的写法。

## 4. v1.1 已解决项回归检查（8 条 WARN + 7 条提示）

| 项 | 现状 | 证据 |
|----|------|------|
| W-1 闭源词表 | 未被弄坏 | D-OS-2 第 1/3/4 条（`:121`、`:123-124`）、闭源词表说明（`:126`）、D-OS-4 闭源声明行（`:156`）、BT-OS-05 / 24~28（`:1097`、`:1116-1120`）、枚举池 `null` label（`:1340`）都在 |
| W-2 去 BOM | 未被弄坏 | D-OS-2 去 BOM（`:129`）、BT-OS-07 BOM 断言（`:1099`）、S-OS-10（`:64`）、先例 `core.js:649` 实读属实 |
| W-3 OSV-01 就绪断言 | 未被弄坏（行号已更新仍命中） | OSV-01（`:1163`）保留 `settings.ok` 为真与「`document.title` 以 `gui.app.title` 开头」；`server.js:370` / `:91-114`、`App.vue:42-43`、`native.js:5`、`index.html:7` 实读命中 |
| W-4 文档树 D-OS-31 | 未被弄坏 | D-OS-11 末句（`:351`）、D-OS-31 全节（`:1307-1331`）；`docs.js:61-90`、`DocsSection.vue:245-249`、`DocsSectionViewModel.cs:82-111`、`EngineApi.Docs.cs:20` 实读命中；`docs.test.js:117-119`、`Program.cs:3423-3435` 未变 |
| W-5 引用与论据 | 未被弄坏 | WinUI README 与新行号逐处命中（§3）；D-OS-29 含 `ProjectListViewModel.cs`（`:1267`）；并行文档按标题引用（`:1135`）；D-OS-9 对比句（`:318`）；Q1 只当写法示例（`:1353`）；D-OS-17 行变量 `project`（`:779`）；BT-OS-15「第一个非空行」（`:1107`） |
| W-6 提交断言 / 夹具表 | 未被弄坏，且 R-5 已修 | 夹具表（`:1151-1157`、`:1197-1205`）；OSV-14/15/26（`:1176`、`:1177`、`:1188`）；OS-16~19（`:1224-1227`）；OS-30（`:1238`）；§4.2 W-6（`:1398`）写成 WF-A~E、WF-G、WF-H 七个 |
| W-7 LICENSE 逐字定稿与指纹 | 未被弄坏 | 用本机脚本从当前设计重新取出两段代码块重算（§6 第 3 条）：MIT 9 行 / 1075 字节 / `aaa72659…`，第 5/7/9 行 436/126/464 字节与三段 SHA-256 全同；Apache 202 行 / 11358 字节 / `cfc7749b…`、无 CR / 无 BOM / 首行为空，与 D-OS-12（`:364-369`）逐项相同；BT-OS-15/16/35 保留 |
| W-8 截图与隐私 | 未被弄坏 | 硬要求 8/9（`:1144-1145`）、OSV-19（`:1181`）、OS-22（`:1230`）、D-OS-28 隐私条（`:1241`）、D-OS-9 隐私（`:327`）、`.gitignore:13` 实查命中 |
| I-1 ~ I-7 | 全部仍在 | I-1：D-OS-7 归一（`:265`）、D-OS-9 3000 毫秒（`:317`）、BT-OS-20（`:1112`，按 R-3 加强）/ BT-OS-37（`:1129`）；I-2：`:810`；I-3：`:346`、BT-OS-36（`:1128`）；I-4：`:840`、`:997`、OSV-22/23（`:1184-1185`）、OS-25/26（`:1233-1234`）；I-5：id 表（`:917-933`，OSV 行 19 个 id 全部在表内，脚本对账）；I-6：40 键表（`:1028-1049`）、改名说明（`:1051`）；I-7：已知漏判（`:135`） |

另外核对：D-OS-16 的 9 行键表（8 新 + 1 改值）在现行 `engine/cli/lib/lang/{zh-CN,en}.js` 里只存在被改值的 `srv.registry.noteOrRootRequired`（`:302`），8 个新键零命中；D-OS-21 的 40 个 Vue 键与现行 448 键无重名、D-OS-25 的 40 个 WinUI 键与现行 467 键无重名（§6 第 6 条），所以「加 40 后 507」与无撞键的声明成立。D-OS-27 / D-OS-28 的走查行 19 个 id 选择器全在 D-OS-21 的 id 表里；OS 行引用的 24 个 AutomationId 里 17 个是本模块新增（在 D-OS-25 表里）、7 个是既有 Id（`DetailChips`、`AddRootBox`、`AddSubmitBtn`、`AddWizStep1`、`AddWizStep2Body`、`AddWizNextBtn`、`AddWizPreview`，逐个在现有 XAML 里实存）；OS 行引用的 18 个串表键里 3 个既有（`PageList.Unreadable`、`AddWiz.StepBasic`、`AddWiz.Created`，在 `Resources.json` 实存）、15 个是本模块新增（全在 D-OS-25 的 40 键表里）。

## 5. 仍未解决或新引入的问题

都不影响实现做对，也不造成规格自相矛盾；按严重度排。

**F-1（低）反向验证清单「识别函数」一行把 BT-OS-07 说成全是反向断言。** `:1250` 写「BT-OS-03、05、07 全是反向断言，仍绿」。但 BT-OS-07（`:1099`）除了反向断言，还含一条正向断言：带 UTF-8 BOM 的 `package.json`（`\uFEFF{"license":"MIT"}`）→ **仍识别为开源，来源 `package-json`**。让 `detectOpenSource` 恒返回无信号时，这一条会红，不会「仍绿」。建议把 `:1250` 改成「BT-OS-03、05 全是反向断言，仍绿；BT-OS-07 的 BOM 正向断言红，其余反向断言绿」。（备注：`01-gate1-recheck.md:122` 的原话也漏了这条 BOM 断言，v1.2 照抄成正式预期；`去 BOM` 那一行 `:1252` 本身写对了。）

**F-2（低）把两个 v2 之前就有的功能写成 v2 新增。** `:1432` 写「v2 新增的第七期 PM 段、页头条件钮、想法导入与功能模块区等实质变化已写进对应决策与风险表」，`:1289` 风险表也把「页头工具钮多了一枚条件钮『重新激活』、`WizardSteps.vue` 多了想法导入」列在「按 v2 交付后的代码逐条复核」的观察里。实查提交历史：`git diff 6a213a2^ 6a213a2 -- engine/gui/src/components/WizardSteps.vue engine/gui-winui/Views/ProjectDetailPage.xaml engine/gui-winui/ViewModels/ProjectDetailViewModel.cs` 输出为空（0 行）；`git show 6a213a2^:engine/gui/src/views/DetailView.vue` 第 138 行已有「重新激活」按钮，`git log -S DetailReactivateBtn` 显示它由 `fb68a57`（2026-12-12）引入，WinUI 的 `DetailReactivateBtn` 在 v2 父提交的 `ProjectDetailPage.xaml:171` 已存在；`WizardSteps.vue:5` 头注写明想法导入来自 `engine-gui-wizard-import`（早于 v2）。v2（`6a213a2`）实际新增的是功能模块区（Vue `ModulesSection.vue`、WinUI `Views/Sections/ModulesSection.xaml(.cs)`）、`moduleLayout` 设置键、`pipeline.js` 的模块聚合与 PM 冒烟段。建议把 `:1289`、`:1432`（及 `:1442` 末尾「页头条件钮」）改成「复核时发现现行代码另有条件钮『重新激活』与向导想法导入，本次已写进对应决策」而不是「v2 新增」。这只影响变更叙述，D-OS-20/23/24 对现有结构的描述本身是准确的。

**F-3（低）`require` 相对路径笔误。** `:46` 写「`server.js` 经 `../../cli/lib/i18n` 取串（`engine/gui/server.js:20`）」，但 `engine/gui/server.js:20` 实际是 `require('../cli/lib/i18n')`；`../../cli/lib/i18n` 是 `engine/gui/lib/*.js`（如 `engine/gui/lib/docs.js:2`）的写法。v1.1 就有，不是本轮引入。行号无误，建议顺手改成 `../cli/lib/i18n`。

**F-4（低）更新记录 v1.1 行仍是旧行为措辞。** `:1441` 仍写「**行为变化：所有仓根有 `README.md` / `CLAUDE.md` 的项目，详情页文档树都会多出第一节**」，与 R-4 改正后的 `:66`、`:1288`、`:1321` 相左（没有 `engine/` 手册的项目是一节改标题，不是多出一节）。建议在 v1.1 行加一句「（行为措辞在 v1.2 按 R-4 更正为……）」或直接改准，避免读者只看 changelog 时被误导。

## 6. 执行记录

| # | 做了什么（确切命令 / 脚本） | 结果 |
|---|---------------------------|------|
| 1 | `cd engine/gui && npm test`（= `node --test`） | `# tests 64` / `# pass 64` / `# fail 0`；与设计 `:1077`、`:1433` 一致 |
| 2 | `cd engine/cli && node --test` | `# tests 102` / `# pass 102` / `# fail 0`；与设计 `:1079`、`:1433` 一致 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：467 键成对 · 14 条规则通过`，exit 0；与设计 `:1055`、`:1080`、`:1433` 一致。另用仓外 `node` 脚本从当前 `00-decisions.md` 取出 `LICENSE-MIT` / `LICENSE-APACHE` 两段代码块重算：MIT 9 行 / 1075 字节 / `aaa72659945b72c5bb3d7af76e7238993203a2571b3d0103243aa0218f5b3544`，第 5/7/9 行 436/126/464 字节与三个 SHA-256 相符；Apache 202 行 / 11358 字节 / `cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30`、无 CR / 无 BOM / 首行为空 |
| 4 | 仓外 `node` 脚本：`require('./engine/cli/test/helper')` 的 `mkRepo({ active: 'demo', stacks: [] })` 与默认 `mkRepo()`，读 `core.readActivation`、调现行 `docs.docTree`；再按 D-OS-31 写参考 `docTree`（四名单 + `engine/` 递归 + profile 链）对同一夹具加写 `README.md` / `CONTRIBUTING.md` / `RELEASING.md` / `engine/README.md` | 单 profile 夹具：`settingsActive=demo`、`settingsStacks=[]`、激活链 `["demo"]`，现行树 2 节（引擎手册 + demo）；参考新树 **3 节**「项目文档（根目录）」「引擎手册（engine/）」「demo（业务·激活）」，第一节四文件按序、第二节 `engine/README.md`；默认夹具参考新树 **4 节**（多 `stack-a（技术栈·链内）`）。与 BT-OS-29（`:1121`）一致 |
| 5 | 仓外 `node` 脚本：`fs.copyFileSync(process.execPath, tmp/git.exe)` + `NODE_OPTIONS=--require <stuck.js>`（`setInterval(() => {}, 1e6)`）+ `spawnSync('git', ['config','--get','user.name'], { timeout: 50 })`；另试只放 `git.cmd` 且 `PATH` 只指临时目录 + `PATHEXT` | `.exe` 副本：`error=ETIMEDOUT`，耗时 64 / 129 / 141 毫秒（均 ≥ 50）；`.cmd` 替身：`error=ENOENT`，耗时 1 毫秒。BT-OS-20（`:1112`）的写法可行、说法准确 |
| 6 | 仓外 `node` 脚本解析当前设计的 D-OS-16 / 21 / 25 三张键表，与现行字典对账 | Vue 40 键 vs 现有 448 键：0 撞键；WinUI 40 键（表解析 60 项、去重 40）vs 现有 467 键：0 撞键；服务端表 9 行：仅 `srv.registry.noteOrRootRequired` 在现行 `zh-CN.js:302` / `en.js:302` 实存（旧文案），其余 8 个新键在当前两字典 0 命中 |
| 7 | 仓外 `node` 脚本：从当前设计 OSV 行抽 `#id`、从 OS 行抽 AutomationId，与 D-OS-21 id 表 / D-OS-25 表对账 | 19 个 id 选择器全部在 id 表；24 个 AutomationId 中 17 个在新增表、7 个为既有 Id（均在现有 XAML 实存，其中 `AddWizStep2Body` 在 `IncubateWizard.xaml:178`）；18 个既有串表键在 `Resources.json` 实存 |
| 8 | `git show 6a213a2 --stat`、`git diff 6a213a2^ 6a213a2 -- …`、`git show 6a213a2^:engine/gui/src/views/DetailView.vue`、`git log -S DetailReactivateBtn`、`git log -S 想法描述支持导入` | 确认 v2 改动面；确认「重新激活」与想法导入早于 v2（F-2） |
| 9 | `git status --short`、`wc -l -c`、`sha256sum` 复核对象文件 | 复核期间仅 `M engine/design/engine-gui-project-opensource/00-decisions.md`；1442 行 / 166893 字节 / `6f8f6073…`；本记录写入后工作树新增这一份未跟踪文件 |

**没有执行、或没能做成的（如实登记）**

- `cd engine/gui && npm run build`、`dotnet build engine/gui-winui -c Release`、`smoke.ps1`、`smoke-ui.ps1`、本模块的 `verify-vue.mjs`：设计整理阶段不改代码、脚本尚不存在，未跑（与设计 `:1434` 的「没跑」一致）。
- 真机项（悬停提示、画刷取值、`RadioButton` 可读名）：无运行中客户端，未实测。
- `node engine/cli/bin/engine-cli.js check <技术栈名> --root .` 13 个技术栈：不是本次要求项，未复跑；写入本记录后没有跑 13 栈纯净性扫描（记录头部第 3 行有全文级 `📎` 声明，格式照 `core.js:617` 的正则）。
- 无头 Edge 下 OSV-01 就绪断言：`01-gate1-recheck.md` 已实跑过，本轮代码未变、只改了引用行号，未重跑。
- 未把 `00-decisions.md` 的 R-1~R-5 变异逐个真正改代码实跑（那会改仓内代码，本轮只读）；按设计文档与模拟推演核对，夹具类（R-2 / R-3）都做了实跑。

## 7. 环境说明

- 复核开始与结束时 `git status --short` 都只有 `M engine/design/engine-gui-project-opensource/00-decisions.md`；本记录是本轮唯一新增的文件，未改任何其它仓内文件。
- 临时脚本写在仓外系统临时目录并已删除；脚本建的 `mkRepo` / 替身 git 临时目录也在脚本内 `rmSync` 清掉；`npm test` / `node --test` 运行会在系统临时目录留下既有夹具目录（既有行为，未清理）。
