# engine-gui Windows 原生客户端 — 15 第六期设计：双语补全与发布流水线（D-P6-1 ~ D-P6-12）

| 属性 | 值 |
|------|-----|
| 版本 | v1.2（v1.0 初稿；v1.1 复核稿：定稿前逐条核对了全部 485 条带行号的引用并更正 18 处，并入与 11–14 号分期设计的对账 §11.2——记录见 §13「引用复核」行；同日评审修订轮 v1.2：评审提出的三条「必须在实施前解决」的问题逐条核对——第 3 条属实且与本文直接相关，发布流水线按总览口径重写为独立 workflow、只出 CI 产物（§7、§9 B 组、§11.1、§12 随改）；第 2 条对本文是 en 走查的漏项，已补；第 1 条与本文无关，登记不改。逐条见 §15） |
| 日期 | 2026-12-11 |
| 形态 | 分期设计（短决策：决策表 + 逐区映射 + 验收清单）。两段互不依赖：① en 文案全量补齐、术语表一次审定、键集校验脚本扩充；② 新增独立的 `build-winui` workflow——只出 CI 构建产物，不碰任何 Release，`desktop-client.yml` 零 diff（v1.2 按总览口径定稿，§7.1；v1.1 的「job 加进 `desktop-client`、zip 进 `client-latest`」改列备选，§7.7） |
| 输入 | `10-design-overview.md`（导航骨架与 D-WN-12~22，以它为准；v1.2 评审修订轮按它的评审修订稿 v1.1 重读了 D-WN-14.2 / 16 / 17.8 / 19 / 20.3 / 22 与 §4 的 R-7、R-14、R-15）、`00-roadmap.md` §7、`00-decisions.md` D-WN-5/D-WN-8/D-WN-9/D-WN-10、`02-impl-pages.md` §10–§11、`engine/gui-winui/README.md`（布局约定 / 冒烟断言的边界）；**11–14 号分期设计里与 en 有关的节选**（`11-design-p2.md` §2、§4.12–§4.13、§5.1–§5.3、§7；`12-design-p3.md` §4、§8.1；`13-design-p4.md` §4、§4.5；`14-design-p5.md` §2、§4.11、§5、§6 J 组、§7——读到的都是 2026-12-11 03:09–03:33 的落盘稿，且它们仍在修订，所以本文对这四份只按**节号 + 键名**定位，不引它们的行号）；本轮实读的原生工程全部源文件、`engine/gui/src/lang/{zh-CN,en}.mjs`、`i18n.mjs`、`test/i18n.test.mjs`、`.github/workflows/*.yml`、`engine/gui/server.js`、`engine/gui/lib/{engine,registry,pipeline}.js`、`engine/cli/lib/i18n.js` 与 `engine/cli/lib/lang/en.js` |
| 决策编号 | D-P6-1 ~ D-P6-12（期次前缀，避免与并行撰写的 P2–P5 分期设计撞号）；跨期共用的一切以 `10-design-overview.md` 的 D-WN-12~22 为准 |
| 本轮改动 | 只写文档。仓库内零文件改动（`git status --porcelain` 与开工时逐行一致）；全部临时产物在 `%LOCALAPPDATA%/Temp/p6-design-scan/`，大件已清 |
| 后端 | 零变更。发现一处既有缺口，列为「后端变更」候选，**默认不做**（§10） |
| **撰写基线（先读）** | 原生工程此刻只有第一期页面：`Views/` 下无 `ProjectDetailPage`、无 `Sections/`、无 `StacksPage`，串表 142 键；各期实施记录都还没落盘。11–14 号（P2–P5）分期设计是在本稿撰写期间才由并行会话落盘的，本稿对读到的版本做了一轮 en 对账（结论在 §11 表 B）。所以本设计的「en 全量」是三部分：**P1 基线 142 键逐键对账（可直接执行，§4.1–§4.5）** + **11–14 号设计里 en 文案的对账结论（9 处冲突，逐条给了改法）** + **给实施期的规则、术语表与走查流程**。P6 实施开工时必须读完 11–14 的定稿与各期实施记录，重跑 §4.7 的校验脚本对当时的串表重新对账，不得只照搬本文的 142 键结论 |

ask 规定的七个覆盖点与本文章节的对应：① 信息架构与导航 → §2；② 逐区文案映射 → §4；③ 消费的接口 → §5；④ 原生实现选型 → §6（流水线 → §7）；⑤ 冒烟断言面 → §8；⑥ 真机验收清单 → §9；⑦ 风险与未决项 → §12。另：与 `10-design-overview.md`、与 11–14 号分期设计的差异 → §11；评审修订轮的逐条答复 → §15。

## 0. 决策速查

| 决策 | 结论一句话 |
|------|-------------|
| D-P6-1 范围与开工门槛 | 只做「双语补全」与「build-winui 流水线」两段；P6 开工前提是 P2–P5 的设计与实施记录已落盘；两段互不依赖，可分别验收 |
| D-P6-2 信息架构 | P6 **零新增页面、页签、对话框、AutomationId**（既有 55 个 Id 一个不增、不改名）；`NavigationRegistry` 不动；语言入口仍只有设置页第三节（承 R-11，不得新增） |
| D-P6-3 术语表 | 38 条术语一次审定（§3）：35 条沿用底稿现有写法；3 条改了底稿的 5 个键（摘除族与未激活族 4 个、分区 1 个）；英文标点规则 4 条。对 11–14 号设计登记 9 处 en 冲突（§11 表 B） |
| D-P6-4 串表修订 | 原生 en-US 改 11 键（5 键回底稿措辞、5 键回底稿首尾空白、1 键补底稿缺的空格）；zh 一个字不动（P1 基线内） |
| D-P6-5 代码硬编码清零 | 注释外的字符串字面量里 13 处汉字/全角标点全部改走串表；新增 10 键（4 键服务端契约短句 + 5 键标点 + 1 键间隔） |
| D-P6-6 校验脚本 v2 | `tools/check-res-keys.mjs` 从 2 条规则扩到 14 条（§4.7），锁定本设计的全部结论（含术语表的禁用写法，R14） |
| D-P6-7 en 布局 | 英文更长的五类风险按清单走查；UIA 只能断言「不越出窗口」，视觉截断归真机 |
| D-P6-8 冒烟 en 通道 | `smoke-ui` 新增 **P6 段** 26 条断言 + 2 条扩展（精确等于 en 值 + 泄漏扫描 + 间距启发式 + 越界扫描），排在 P2–P5 各段之后；既有 A–H 段一字不改 |
| D-P6-9 流水线落点 | 新增独立的 workflow 文件 `.github/workflows/build-winui.yml`（单 job）；`desktop-client.yml` 零 diff（承 D-WN-22.3，§7.1）。自动触发只认推送到 `main` 且改动落在 `engine/gui-winui/**` 的提交，另支持手动触发（`workflow_dispatch`） |
| D-P6-10 工具链钉版 | 仓库根 `global.json` 钉 SDK 10.0.405（`rollForward: disable`）+ `packages.lock.json`：**.NET 8 SDK 编译不了本工程**（本轮实证） |
| D-P6-11 产物去向 | 只出 CI 构建产物（`actions/upload-artifact`，默认保留 90 天）；不碰任何 Release（承 D-WN-22.2、R-7）。「zip 进 `client-latest`、WinUI 升为主产物、Tauri 退役」三件是一个整体，留给发布切换轮（§7.7），届时需用户拍板 |
| D-P6-12 本轮不做 | 删 Tauri/Vue、切换发布主产物、把 WinUI 产物发进任何 Release（含 `client-latest`）、改 `desktop-client.yml`、把 WinUI 冒烟搬进 CI、后端改动 |

## 1. 实读基线（全部本轮实读/实跑；行号以当前工作区为准）

### 1.1 原生工程现状（P1 基线）

| 面 | 现状 | 证据 |
|----|------|------|
| 串表 | JSON 双语，zh 142 键 = en 142 键，无空值；8 个前缀：Shell 14 / Common 7 / PageList 33 / PageAdd 15 / PageSettings 39 / PageAbout 15 / Onboard 17 / Wizard 2 | 本轮 `node engine/gui-winui/tools/check-res-keys.mjs` → `串表键集一致: 142 键成对（zh-CN = en-US，无空值）`，exit 0；`Strings/zh-CN/Resources.json:2-143`、`Strings/en-US/Resources.json:2-143`（两文件逐行同构） |
| 取串机制 | 代码侧全经 `LocalizationService.GetString`；`S(key, args)` 按 `{n1}`…`{nN}` **顺序**替换；缺键回退键名；语言三值 auto/zh-CN/en，auto 按 Windows 显示语言归一 | `Views/PageBase.cs:18-27`、`Infrastructure/LocalizationService.cs:55-63`、`:66-74`、`:78-94` |
| 语言入口 | 仅设置页第三节三张选项卡；保存 = `PUT {lang}` → `SetLanguage` → 外壳 `ApplyShellStrings` + `RootFrame.Navigate(当前页类型)` 无参重建 | `Views/SettingsPage.xaml:161-186`、`Views/SettingsPage.xaml.cs:218-230`、`MainWindow.xaml.cs:302-309`；启动期 `ViewModels/ShellViewModel.cs:76` |
| 现有校验脚本 | 只做两件事：键集严格相等、值非空 | `tools/check-res-keys.mjs:23-24`、`:27-28`、`:31-34` |
| 现有元素冒烟 | A–H 段（A–G 是断言、H 是收尾）；全部文案断言用 `MatchesAny(name, [zh, en])`——**接受任一语言**，不钉死语言，也不证明 en 文案正确 | `tools/smoke-ui/Program.cs:4-23`（头注的断言面清单）、`:115`、`:149`、`:153`、`:171`、`:201-202`、`:573`；期望值的键白名单 `:553-560` |
| 既有 AutomationId | 显式 Id 共 **55 个**；另有两个文本元素只有 `x:Name`（向导说明句 `IntroText`、导航条徽标文本 `BadgeText`），UIA 树里它们的 Id 就是各自的 `x:Name` | 本轮脚本 `list-automation-ids.mjs` 枚举 `.xaml`（`Temp/p6-design-scan/automation-ids.txt`）；`Views/OnboardingDialog.xaml:33`、`MainWindow.xaml:49`；取证输出里是 `id=IntroText`、`id=BadgeText` |
| 导航 | 四条登记（三个页签 + 添加页），`SelectionChanged` 驱动 | `Views/NavigationRegistry.cs:6-10`、`:22-29`；`MainWindow.xaml:22`、`MainWindow.xaml.cs:135-142` |

### 1.2 en 泄漏的四个来源（本轮实证）

| 层 | 结论 | 证据 |
|----|------|------|
| ① 串表值 | 原生 en-US **当前是干净的**：无 CJK（白名单外）、无全角/CJK 标点、zh/en 占位符集合一致且序号连续、无命名占位符 | 本轮对账脚本 0 命中（`Temp/p6-design-scan/diff-native-vue.mjs`） |
| ② 代码拼接 | `.cs` 注释外的字符串字面量里 **13 处**汉字或全角标点，分布在 5 个文件、12 行（`Infrastructure/EngineApi.cs` 6、`ViewModels/ProjectListViewModel.cs` 3、`MainWindow.xaml.cs` 1、`Views/OnboardingDialog.xaml.cs` 1、`Views/SettingsPage.xaml.cs` 2）；`.xaml` 0 处；另有 48 处只进 `ServerHost.Log` 诊断日志（不上屏，豁免） | 本轮扫描 `scan-native-literals.mjs`（合计 61 处；本轮末复核重跑，数字不变），逐条清单见 §4.5 |
| ③ 底稿 `en.mjs` | 自身有 5 类缺陷，P2–P5 逐字搬运会原样带进原生 | §4.6 |
| ④ 服务端 | 流水线阶段标题恒为中文——已修（engine-gui-project-modules，W-1 修法 a）；`auto` 模式下服务端与客户端的语言事实源不同 | §5.3、§10 |

② 的上屏实证（隔离实例，端口 47790，隔离 HOME，`lang=en`，UIA 读 `Name` 属性，本轮 `en-evidence.ps1`）：

| 元素（AutomationId） | en 下实际文本 | 缺陷 |
|----------------------|---------------|------|
| `IntroText`（首启向导第 1 步说明句） | `…goes through one engine directory. By defaultauto-detected(the repo where the GUI/shell lives)— detected: C:\…\engine-root (engine-cli 1.0.4)。` | ① `By default` 与 `auto-detected` 之间缺空格 ② `auto-detected(` 缺空格 ③ `lives)—` 缺空格 ④ 句末是全角句号 `。` |
| `NavBadge` / `BadgeText`（导航条引擎信息；后者没有显式 Id，UIA 以 `x:Name` 顶替） | `engine-cli 1.0.4 · engine-root（auto-detected）` | 全角括号 |
| `SettingsCurrentEffective` | `Currently effective:C:\…\engine-root` | 冒号后缺空格 |
| `SettingsSource` | `Source:auto-detected (workbench directory) · engine-cli 1.0.4` | 冒号后缺空格 |
| `SettingsParentEffective` | `Platform default:D:\Project` | 冒号后缺空格 |

同一次取证顺带坐实两件事：**经真实端点 `PUT {lang:"en"}` 后重启，壳以 en 启动**（窗口标题 `engine Workbench`，页签 `Projects / Settings / About`，首启向导为 en）；**UIA `Invoke` 能隔着没关的对话框点到底下的页面**（向导停在第 1 步未关，设置页与关于页元素照样读得到——README「冒烟断言的边界」第一条的现场复现）。

en 模式下 UIA 树里的泄漏扫描命中 5 个元素：3 个是上表的真实缺陷，**2 个是系统给的本地化名**（`弹出窗口`——ContentDialog 的弹窗宿主；`垂直`——`VerticalScrollBar`）。结论：泄漏扫描不能只靠白名单，必须按「元素类型 + 系统 AutomationId」排除系统元素（§8.3）。

### 1.3 Vue 字典底稿的质量（`engine/gui/src/lang/en.mjs`，423 键）

| 发现 | 条数 | 证据（`en.mjs` 行；`zh-CN.mjs` 同键同行号） |
|------|------|------|
| en 值带首尾空白（拼接语义的一部分） | 21 键 | `:26`、`:34`、`:35`、`:99`、`:100`、`:102`、`:144`、`:153`、`:179`、`:180`、`:193`、`:201`、`:210`、`:234`、`:241`、`:256`、`:280`、`:281`、`:305`、`:425`、`:426` |
| zh 值带首尾空白（都在上面 21 键之内） | 8 键 | `:34`、`:35`、`:153`、`:180`、`:193`、`:234`、`:241`、`:256` |
| 占位符错位 | 1 键：`gui.wiz.skeletonValue` zh 用 `{n1}`、en 用 `{{name}}` | `:299`；调用点 `components/WizardSteps.vue:190` 传的是 `{ n1: name }` |
| 值内「换行 + 缩进」（源码伪影） | 1 键：`gui.wiz.step2Body` 的 zh/en 都含 `\n` 后 8 个空格 | `:295` |
| 摘除族与未激活族术语不一 | `Off`（作动作名）/ `Deactivated` / `left inactive` / `it lands deactivated` | `:29`、`:149`、`:302`、`:295`（全表扫描的命中清单见 §3.1 前言） |
| 「激活区」两种叫法 | `activation section` 与 `activation area` | `:146`、`:320` 对 `:85` |
| Vue 模板里的全角标点硬编码（行内无汉字，汉字扫描抓不到） | 30 行：会上屏的 23 行（P1 已搬 6、P2 范围 9、P4 范围 3、P5 范围 5）+ 只用于数据解析的 7 行 | 本轮扫描 `scan-vue-hardcoded.mjs`；清单见 §4.6 表 C 与其后的「不改」段 |
| Vue 模板与脚本里的汉字硬编码（字典之外） | 25 行，其中会上屏的 19 行（其余 6 行：3 行数据正则、3 行 `console.warn`） | 同上；原生需要补 en 的见 §4.6 表 D |
| en 值含双引号（搬进 JSON 须转义） | 10 键 | `:43`、`:113`、`:136`、`:160`、`:173`、`:264`、`:272`、`:313`、`:320`、`:415` |
| zh 与 en 完全相同的语言中性值 | 5 键，核对无误 | `:135` `语言 / Language`、`:140` `中文`、`:141` `English`、`:193`、`:409` `MIT` |

Vue 侧的既有纪律（原生 v2 脚本对齐它）：键集相等 + 值非空 + en 无 CJK（白名单 `gui.settings.langTitle`、`gui.settings.langZh`）+ 代码引用完备（`engine/gui/test/i18n.test.mjs:14-16`、`:18-27`、`:29-45`）。**Vue 没有占位符校验**，所以 `{{name}}` 这个错在 Vue 里一直没被拦住。

### 1.4 P1 串表与 Vue 字典的对账结果（本轮脚本实跑）

- 按值相等可映射到 Vue 键的：**129 键**；其中 en 与 `en.mjs` 同键逐字相同的 119 键，不同的 10 键。
- zh 值在 `zh-CN.mjs` 里找不到同值键的：**13 键**——4 个壳启动态键（原生独有）、`PageList.LoadFailed`、`PageList.Empty`（IA 微调，已登记 `02-impl-pages.md:110`）、6 个来自 `AddView.vue` 模板/脚本硬编码的键、`Onboard.Step2Body`（Vue 值含 HTML 实体 `&lt;` `&gt;`，原生反转义后其实逐字相同）。
- **P1 改写了 en 却没有登记的有 5 键**（`engine/design/engine-gui-winui-native/` 与 `engine/gui-winui/README.md` 全文检索零命中）：`PageAdd.ModeManualTitle`、`PageAdd.ModeManualDesc`、`Onboard.Step1Intro`、`Onboard.Step2Body`、`Onboard.Step3Body`。按 D-WN-20.4「en 值 = en.mjs 同键值逐字」，这 5 键是未登记偏离，P6 回底稿（§4.2）。
- **串表里有、工程里零引用的键 8 个**：`Common.Ok`、`Common.Saving`、`Common.Loading`、`Common.Close`、`Common.None`、`PageAdd.Added`、`Onboard.PastePath`、`Onboard.DoneToast`（处置见 §4.4；其中 5 个 `Common.*` 通用词在 11–14 号设计里已排了消费方，P6 不删）。
- 代码引用的键不在串表的：0。
- 11–14 号设计明文交接给 P6 的三件事：① P2 §2.4 把 `PageList.EngineDown`（通用词挂在页前缀下）写成「P6 术语走查时再统一」；② P2 §7 的 R-6 请 P6 复审它 6 个无字典源键的 en；③ P2 §5.1、P3 §8.1、P4 §7、P5 §5.2 都打算往 `LoadResw` 的键白名单里追加各自的键。结论分别见 R-20、§11 表 B、§8.1。

### 1.5 流水线现状与本轮 dry run

| 事实 | 证据 |
|------|------|
| 现有 workflow 只有一个 job，触发路径只有 `engine/gui/**` 与它自己；`client-latest` 是一个 `softprops/action-gh-release@v2` 步骤，上传两件资产 | `.github/workflows/desktop-client.yml:7-12`（`:10` paths）、`:17-18`、`:62-75` |
| 正式 Release（v* tag）是另一个步骤，只传 Tauri 两件 | `:77-83` |
| 本仓已有 `concurrency` 先例 | `.github/workflows/publish-marketplace.yml:15-17` |
| 发布闭包的真源（csproj 里 `CopyToPublishDirectory` 的七项） | `engine/gui-winui/EngineGuiWinUI.csproj:74-82` |
| **.NET SDK 8.0.428 编译不了本工程**：18 个编译错误，`error CS8703: 在 C# 12.0 中，修饰符 "partial" 对此项无效。请使用语言版本 "preview" 或更高版本。`、`error CS9248: Partial property 'ShellViewModel.BootState' must have an implementation part.` | 本轮临时副本 `global.json` 钉 8.0.428 后 publish exit 1（`Temp/p6-design-scan/logs/outB-publish.log`）；成因 `EngineGuiWinUI.csproj:34`（`LangVersion=latest`）+ `ViewModels/ShellViewModel.cs:16-20`、`ViewModels/ProjectListViewModel.cs:68-70`（partial 属性，C# 13 特性） |
| SDK 10.0.405 从干净副本发布成功：直接 publish（Run A）exit 0，25 秒，0 警告 0 错误，583 个文件、215 MB；先锁定还原再 `publish --no-restore`（Run C，同 SDK）也是 583 个文件、215 MB，产物清单与标准发布目录**逐项一致**（只读比对；比的是 Run C 的产物） | 本轮 Run A / Run C（命令见 §13） |
| `dotnet publish` **不接受** `--locked-mode`：`error MSB1001: 未知开关` | 本轮 Run B 首次尝试（`logs/runB-publish.log`） |
| 正确顺序 `restore --locked-mode` → `publish --no-restore` 在 8.0.428 与 10.0.405 下 restore 都通过，10.0.405 下 publish 通过；lock 文件全程未变 | 本轮 Run B / Run C |
| lock 反向成立：把 `CommunityToolkit.Mvvm` 改成 8.4.0 → `error NU1004: 包引用 CommunityToolkit.Mvvm 版本已从 [8.4.2, ) 更改为 [8.4.0, )…`；还原后 exit 0 | 本轮 `logs/neg-restore.log`、`logs/neg-restore2.log` |
| **`-p:EnableMsixTooling=false` 的产物不可用**：publish「成功」（exit 0、0 警告），但少 `EngineGuiWinUI.pri`（582 对 583 个文件）；该 exe 启动即退出，exit code `-1073741189`，壳日志 `Cannot locate resource from 'ms-appx:///MainWindow.xaml'.` | 本轮 Run D + 隔离实例（端口 47793）`msixoff-evidence.out` |
| zip：`.NET ZipFile`（Optimal，不含外层目录）→ `engine-gui-winui-win-x64.zip` 86,765,287 字节（82.7 MiB），583 条目，9 秒；zip 根即 `EngineGuiWinUI.exe` 同级 | 本轮 dry run #2 第 3 步 |
| 自包含运行时 = `Microsoft.NETCore.App 8.0.34`（由 SDK 10.0.405 在发布期解析） | 产物 `EngineGuiWinUI.runtimeconfig.json` |
| 本工程不依赖 NuGet fallback folder：本机根本没有 `sdk/NuGetFallbackFolder`，还原照常成功，`packageFolders` 只有 `~/.nuget/packages` | 本轮 `ls` + `project.assets.json` |

### 1.6 外部事实（本轮 WebFetch 官方页面核对；日期 2026-12-11）

| 事实 | 出处 |
|------|------|
| `actions/setup-dotnet` 的 NuGet 缓存以 `packages.lock.json` 的哈希做键：「If lock file does not exist, this action throws error.」；「This action will only restore global-packages folder, so you will probably get the NU1403 error when running dotnet restore.」；README 自己的示例是 `cache: true` + `dotnet restore --locked-mode`；当前大版本 v6 | `github.com/actions/setup-dotnet` README |
| 「Unless a concrete version is specified in the global.json file, the latest .NET version installed on the runner will be used by default.」；有 `global-json-file` 输入 | 同上 |
| 无 `global.json` 时用已安装的最高 SDK；muxer 从**当前工作目录**向上找 `global.json`，MSBuild 的项目 SDK 解析器从**项目文件所在目录**向上找；`rollForward` 取值表（`disable` = 精确匹配）；脚注「When you use package lock files, set `rollForward` to `disable` so the SDK version and dependency graph stay in lockstep.」 | MS Learn「global.json overview」 |
| `--use-lock-file`「Enables project lock file to be generated and used with restore.」；`--locked-mode`「Don't allow updating project lock file.」；`--lock-file-path` 缺省 `PROJECT_ROOT\packages.lock.json`；`dotnet publish` 会隐式还原，`--no-restore` 可关闭 | MS Learn「dotnet restore command」 |
| `softprops/action-gh-release`（v1.2 起只有 §7.7 的 B 案用到；本轮的 workflow 不含任何 Release 步骤）：「If a tag already has a GitHub release, the existing release will be updated with the release assets.」；未显式给出的元数据键，已有 Release「will retain its original info」；`overwrite_files`「Defaults to true」且「replacement deletes the old asset before uploading the new one」；「Identical contents do not make concurrent uploads safe.」「Use one publisher per release.」；`append_body`「Append to existing body instead of overwriting it」；需要 `contents: write`。README 没有任何一句说会删除未列出的资产 | `github.com/softprops/action-gh-release` README（本轮复核时又取了一次原文） |
| `actions/upload-artifact`：v4 产物不可变；「Artifacts are retained for 90 days by default」 | `github.com/actions/upload-artifact` README |
| 「Path filters are not evaluated for pushes of tags.」；同时定义 `branches`/`paths` 时两者都要满足；diff 超过 3,000 个文件时按前 3,000 个判；`concurrency`：「The default behavior of GitHub Actions is to allow multiple jobs or workflow runs to run concurrently.」 | GitHub Docs「Workflow syntax」 |
| 状态函数：`always()`「Causes the step to always execute, and returns `true`, even when canceled.」，官方给的替代写法 `if: ${{ !cancelled() }}`（v1.2 起只有 §7.7 的 B 案用到） | GitHub Docs「Expressions」 |
| GitHub 内置路径过滤「don't work on a level of individual jobs or steps」 | `github.com/dorny/paths-filter` README |
| `windows-latest` 镜像（Windows Server 2025，Image Version 20261129.346.1）预装：.NET SDK `8.0.134, 8.0.206, 8.0.319, 8.0.428, 9.0.124, 9.0.205, 9.0.321` 与 `10.0.115, 10.0.204, 10.0.303, 10.0.404, 11.0.100`；VS 2022 Enterprise 17.14 含 `Microsoft.VisualStudio.Workload.Universal`、`Microsoft.VisualStudio.ComponentGroup.MSIX.Packaging`、`Microsoft.VisualStudio.ComponentGroup.WindowsAppSDK.Cs`、`Microsoft.VisualStudio.Component.Windows11SDK.26100`、`Microsoft.ComponentGroup.UWP.VC.v142`；Windows SDK `10.0.26100.0`；NuGet 8.0.0.137 | `actions/runner-images` 的 `images/windows/Windows2025-Readme.md` |

未能从官方页面取到、因此本文不引证的：Release 单资产体积上限的数值（两个 README 都没写）。

## 2. 信息架构与导航（D-P6-2）

- **决策**：P6 不新增任何页面、页签、二级页、对话框。`NavigationRegistry.Items` 四条登记一字不动（`Views/NavigationRegistry.cs:22-29`），D-WN-13 的 `OwnerTag`/参数化导航改造归 P2，P6 只是它的后继读者。
- **P6 触碰的唯一交互是语言切换**，进出路径：

| 动作 | 入口 | 之后 | 证据 |
|------|------|------|------|
| 切到英文 | 设置页 → 第三节 → `SettingsLangEnBtn` | `PUT {lang:"en"}` → `SetLanguage` → 外壳重装 chrome + 当前页无参重建；服务端错误短句同请求起变英文 | `Views/SettingsPage.xaml:179-183`、`Views/SettingsPage.xaml.cs:216`、`:218-230`；`server.js:405-408` |
| 切到中文 | `SettingsLangZhBtn` | 同上 | `Views/SettingsPage.xaml:175-178`、`Views/SettingsPage.xaml.cs:214` |
| 跟随系统 | `SettingsLangAutoBtn` | 归一：zh* → zh-CN，其余 → en-US | `Views/SettingsPage.xaml.cs:212`、`Infrastructure/LocalizationService.cs:66-74` |
| 启动即按已存语言 | `GET /api/settings` → `SetLanguage(settings.LangOrAuto)` | 窗口标题取 `Shell.WindowTitle`（en 为 `engine Workbench`） | `ViewModels/ShellViewModel.cs:70-78`、`MainWindow.xaml.cs:252-253` |

- **二启聚焦**不受影响：标题候选本就取 zh/en 两值（`Infrastructure/SingleInstance.cs:48-54`）。
- **约束**（承 `10-design-overview.md` R-11）：P6 及以后不得在设置页以外新增语言切换入口。
- **不新增、不改名任何 AutomationId**：P6 的 en 断言读到的元素现在就都可达。既有显式 Id 55 个之外，首启向导说明句 `IntroText`（`Views/OnboardingDialog.xaml:33`，只有 `x:Name`）与导航条徽标文本 `BadgeText`（`MainWindow.xaml:49`，只有 `x:Name`）在 UIA 树里的 `AutomationId` 就是各自的 `x:Name`——WinUI 对没设 `AutomationProperties.AutomationId` 的元素这样回退，本轮取证输出里是 `[Text] id=IntroText`、`[Text] id=BadgeText`（`Temp/p6-design-scan/en-evidence.out`）。可选加固：给这两个元素显式写上与 `x:Name` **同名**的 AutomationId（UIA Id 不变，不影响任何一期）。
- **窗口标题按页覆盖**（D-WN-13.6，P2 落地）之后，en 断言对二级页的标题期望要跟着用该期登记的格式键，本设计不预设。

## 3. 术语表（D-P6-3，一次审定）

读法：**审定英文**是原生 en-US 的唯一写法；「语境变体」列出的才算同一术语；没列出的写法视为不合规，走查时改。`en.mjs` 行号为现有用法证据；`cli en.js` 指 `engine/cli/lib/lang/en.js`（服务端与 CLI 的英文，后端零变更，不可改，客户端向它靠）。

### 3.1 关键术语（38 条）

全表核对（本轮脚本 `term-scan.mjs`，对 `en.mjs` 全部 423 键）：禁用词与标点规则的命中**恰好**是 `:29`、`:85`、`:149`、`:295`、`:302` 五个键（处置见 §4.6-A）加一个保留项 `:150`；全角标点 0 键、间距启发式 0 键、CJK 只有白名单两键。也就是说：底稿的英文标点是干净的，术语问题集中在摘除族与未激活族。

| # | 中文 | 审定英文 | 语境变体与禁用 | 证据 |
|---|------|----------|----------------|------|
| 1 | profile | **profile**（不译） | `business profile`、`profiles`；`techstack`/`business` 只作 `type` 原值 | `en.mjs:158`；`cli en.js:5` |
| 2 | 栈 / 技术栈 | **stack** / **stacks** | `stack files`、`stack-only`、`stacks only`；不用 `technology stack` | `en.mjs:98`、`:56`、`:74`；`cli en.js:5` |
| 3 | 激活（动词） | **activate** | 按钮用动词原形；完成态 `activated` | `en.mjs:28`、`:164` |
| 4 | 激活（名词/状态） | **activation** / **active** | 芯片 `Active: {n1}` | `en.mjs:102`、`:239`、`:262` |
| 5 | 未激活 | **not activated** | 禁用 `inactive`、`deactivated` 作状态名；底稿里违例的 3 处见 §4.6-A | `en.mjs:62`、`:320` |
| 6 | 重新激活 / 重激活 | **re-activate** / **re-activation** | 一律带连字符；11 号设计给按钮自译的 `Reactivate`（P2 §2.3 `PageDetail.ReactivateBtn` 行）改成 `Re-activate` | `en.mjs:356`、`:357`、`:414` |
| 7 | **摘除**（动作） | **remove (the) activation** | 确认框标题 `Remove activation`、按钮 `Remove`、完成提示以 `Activation removed` 开头；**禁用** `Off`（作动作名）、`Deactivated`。`off` 只许作**命令原值**：`use off` / `equals off` / `or off` / `/profile off`，以及以命令名作主语的失败句 `off failed: {n1}`（`en.mjs:150`，保留） | `en.mjs:9-11`；`cli en.js:5`「Remove activation, back to the pure engine state」、`:295`「Activation removed · {n1} mounts cleaned」、`:219`「use off directly」 |
| 8 | 同步 | **sync** | `Sync`、`synced` | `en.mjs:30`、`:35` |
| 9 | 门禁 | **gate** | 被拒一律 **denied by gate**；**禁用** `refused` 作显示词（它只是载荷 `status:"refused"` 的原值） | `en.mjs:49`、`:146`、`:243`、`:278`；`cli en.js:216`「Activation denied: FAIL present」、`:223`「activation denied」。**已登记的服务端不一致**：`cli en.js:287` 的 `srv.hist.stRefused` 是 `refused by gate`——后端零变更，不改，客户端以 `denied` 为准 |
| 10 | 链 / 链内 | **chain** / **in chain** | 激活链 `activation chain`、依赖链 `depends chain` | `en.mjs:161`、`:163`、`:238`、`:264`；`cli en.js:21`、`:24` |
| 11 | 挂载（动词） | **mount** | `Mounted stacks`、`mounted into` | `en.mjs:63`、`:295` |
| 12 | 挂载（名词/计数） | **mount(s)** | `{n1} mounts`、`old mounts` | `en.mjs:246`、`:265` |
| 13 | 挂载清单 | **mount set** | 不用 `mount list`、`mount manifest` | `en.mjs:50`、`:101`、`:415`、`:416` |
| 14 | 聚合根 / 聚合根实体 | **aggregate** / **aggregate entities** | DDD 正式名 `aggregate root` 不用于界面（底稿四处统一用 aggregate，沿用） | `en.mjs:312`、`:328`、`:346`、`:351` |
| 15 | 业务（profile 类别） | **business** | `Business profile`、`business {n1} · stacks {n2}` | `en.mjs:158`、`:236` |
| 16 | 组合 / 空组合 | **combo** / **empty combo** | 不用 `combination` | `en.mjs:154`、`:162`、`:235` |
| 17 | 纯引擎态 | **pure engine state** | — | `en.mjs:255`；`cli en.js:61`、`:230` |
| 18 | 引擎随发（栈） | **engine-bundled** | 短标签用 `engine-bundled`；说明句可用 `shipped with the engine repo`；`shipped` 不单独作「随发」 | `en.mjs:263`、`:264`、`:297`；`cli en.js:5`、`:42` |
| 19 | 工作台 | **workbench** | 句内小写；标题专名 `engine Workbench` | `en.mjs:374`、`:389`、`:397` |
| 20 | 项目仓 / 新仓 / 仓内 | **project repo** / **new repo** / **in-repo** | — | `en.mjs:14`、`:295`、`:417` |
| 21 | 引擎位置 / 引擎目录 / 引擎根 | **Engine location**（设置项）/ **engine directory** / **engine root** | — | `en.mjs:120`、`:121`、`:306`；`cli en.js:23`、`:254` |
| 22 | 自动探测 / 自动检测 | **auto-detect**（动）/ **auto-detected**（状态）/ **auto-detection**（名词） | zh 自身「探测/检测」并存，zh 不动；`auto` 只作 `source`/`lang` 原值 | `en.mjs:107`、`:124`、`:171`、`:202` |
| 23 | 手动设置（来源） | **manual** | — | `en.mjs:106` |
| 24 | 孵化 / 向导 | **wizard**（功能与动作名）/ **incubation**（仅品牌语 `incubation workbench`） | 历史动作名 `Wizard` | `en.mjs:27`、`:173`、`:397` |
| 25 | 骨架 | **skeleton** | — | `en.mjs:281`、`:298` |
| 26 | 流水线 | **pipeline** | — | `en.mjs:23`、`:26` |
| 27 | 领域视图 / 领域全景 / 领域对象 / 「领域」锚点胶囊 | **Domain view** / **Domain overview** / **Domain objects** / **Domains** | 胶囊是短标签 `Domains`（底稿 `gui.detail.navDomains`），不是分区标题 `Domain view`；这个键目前没有任何一期定义（§11.2 表 B-3 的 X1） | `en.mjs:324`、`:327`、`:336`、`:371` |
| 28 | 实体 / 子实体 | **entity** / **child entity** | — | `en.mjs:338`、`:339` |
| 29 | 分区 | **section** | **禁用** `area` | `en.mjs:146`、`:320` 对 `:85`（后者要改，§4.6） |
| 30 | 备注 | **note** | — | `en.mjs:294`、`:365` |
| 31 | 文档中心 | **doc center** | — | `en.mjs:397` |
| 32 | 会话 | **session** | — | `en.mjs:18`、`:147` |
| 33 | doctor / check | 原值 **doctor**、**check**（不译） | 复检 `re-check` | `en.mjs:14`、`:61`、`:252` |
| 34 | 引用（反链面板） | **refs**（按钮）/ **Referring files** / **Files referred to** | — | `en.mjs:221`、`:228`、`:229` |
| 35 | 接入（已有项目） | 模式卡标题 **Add existing project**；动词 `bring into the workbench` | P5 设计给页头句自译的 `Connect … to the workbench`（P5 §2.9 `PageAdd.HeadDesc` 行）改成 `Bring … into the workbench`（§4.6 表 D） | `en.mjs:94-95` |
| 36 | 改绑（项目路径） | **rebind**（名词）/ **Change path**（入口按钮） | 失败句 `Rebind failed: {n1}`、确认钮 `Apply rebind`；不用 re-link / re-path | `en.mjs:361`、`:366`、`:367` |
| 37 | 升级（挂载清单） | **upgrade** | `Upgrade all ({n1})`、`Upgraded mount sets of …`；升的是挂载清单，不说 update / promote | `en.mjs:50`、`:51`、`:57`、`:58` |
| 38 | 修复（fix 命令） | **fix** | 完成提示 `Fixed: {n1}`、失败 `Fix failed: {n1}`；历史动作名 `Fix`；`fix` 作命令原值不译 | `en.mjs:31`、`:248`、`:249` |

关联 / 关系：底稿两者都是 `relation`（`en.mjs:313`、`:344`、`:347`），同一个 zh 键 `gui.dom.relation` 兼作图例项与关联芯片行的标签，沿用不改。

### 3.2 英文标点与版式（4 条硬规则）

| # | 规则 | 依据 |
|---|------|------|
| P1 | 英文用半角括号与 ASCII 标点；**禁止**全角括号 `（）`、全角逗号、全角分号、全角冒号、顿号 `、`、句号 `。`、`「」`、全角空格 `　` | 本轮 §1.2 实测缺陷全部属于此类；服务端英文同款：`cli en.js:292` `, stacks {n1}` 对 `engine/cli/lib/lang/zh-CN.js:292` `，技术栈 {n1}` |
| P2 | 并列分隔符：zh `、` → en `, `；句间：zh `；` → en `; `；句末：zh `。` → en `.`；括注：zh `（x）` → en ` (x)`（左括号前一个空格）；冒号后留一个空格 | 同上；`en.mjs:103` 的 `, stacks {n1}` |
| P3 | 破折号：zh `——` → en 单个 em dash，两侧各一个空格 ` — ` | `en.mjs:10`、`:14` |
| P4 | 引号：zh `「x」` → en `"x"`；圈码 `①②③`、箭头 `→ ←`、省略号 `…`、间隔号 `·` 两种语言通用，原样保留 | `en.mjs:43`、`:168-170`、`:175-176`、`:18`、`:37` |

## 4. 逐区文案映射（D-P6-4 / D-P6-5 / D-P6-6）

搬运规则不变（D-WN-20.4）：zh 值 = `zh-CN.mjs` 同键值逐字；en 值 = `en.mjs` 同键值逐字；占位符 `{nN}` 与代码 `S(key, n1, n2…)` 同义。P6 在此之上加三条：

- **边界空白归串表值所有**：`en.mjs` 值首尾的空格是拼接语义的一部分，原生 en 值原样保留，代码不补空格；确需「值去尾空格、由代码补」的，登记进校验脚本的 `EN_OVERRIDES` 白名单并写明理由。
- **代码里不许出现显示用的汉字或全角标点**：拼接所需的一切汉字与标点都必须来自串表（`Common.*` 标点键见 §4.3）。
- **串表零死键**：每个键至少被引用一次；留给后续期的键要在脚本 `RESERVED` 白名单里注明期次。

### 4.1 P1 基线 142 键对账表

列义：`Vue 来源键` = zh 值相同的 Vue 键（或硬编码出处）；`zh` 列「同」= 与 `zh-CN.mjs` 逐字相同，「独有」= 原生新增的 zh，「微调」= 已登记的 IA 微调；`en` 列「同」= 与 `en.mjs` 同键逐字相同，「异」= 不同，「新译」= 原生补译。**P6 处置列为空的键一个字不动。**

**Shell.\*（14 键）**

| 原生键 | Vue 来源键 | zh | en | P6 处置 |
|--------|-----------|----|----|---------|
| `Shell.BadgeEngineDownTip` | `gui.app.engineDownHint` | 同 | 同 | |
| `Shell.BadgeTip` | `gui.app.engineStatus` | 同 | 同 | |
| `Shell.BootFailed` | —（原生独有：壳启动态） | 独有 | 新译 | |
| `Shell.BootStarting` | —（原生独有：壳启动态） | 独有 | 新译 | |
| `Shell.BtnExit` | —（原生独有：壳启动态） | 独有 | 新译 | |
| `Shell.BtnRetry` | —（原生独有：壳启动态） | 独有 | 新译 | |
| `Shell.NavAbout` | `gui.app.navAbout` | 同 | 同 | |
| `Shell.NavProjects` | `gui.app.navProjects` | 同 | 同 | |
| `Shell.NavSettings` | `gui.app.navSettings` | 同 | 同 | |
| `Shell.SourceAutoShort` | `gui.onboard.autoDetect` | 同 | 同 | P1 已登记的改名（`02-impl-pages.md:209`） |
| `Shell.SourceManualShort` | `gui.settings.sourceManual` | 同 | 同 | 同上 |
| `Shell.ToDark` | `gui.app.toDark` | 同 | 同 | |
| `Shell.ToLight` | `gui.app.toLight` | 同 | 同 | |
| `Shell.WindowTitle` | `gui.app.title` | 同 | 同 | |

**Common.\*（7 键）**

| 原生键 | Vue 来源键 | zh | en | P6 处置 |
|--------|-----------|----|----|---------|
| `Common.Cancel` | `gui.confirm.cancel` | 同 | 同 | |
| `Common.Close` | `gui.win.close`、`gui.common.close` | 同 | 同 | 届时零引用则删 |
| `Common.Loading` | `gui.common.loading` | 同 | 同 | 届时零引用则删 |
| `Common.None` | `gui.common.none` | 同 | 同 | 届时零引用则删 |
| `Common.Ok` | `gui.confirm.ok` | 同 | 同 | 届时零引用则删 |
| `Common.Save` | `gui.common.save` | 同 | 同 | |
| `Common.Saving` | `gui.common.saving` | 同 | 同 | 届时零引用则删 |

**PageList.\*（33 键）**

| 原生键 | Vue 来源键 | zh | en | P6 处置 |
|--------|-----------|----|----|---------|
| `PageList.ActiveCount` | `gui.list.activeCount` | 同 | 同 | |
| `PageList.ActiveLabel` | `gui.list.activeLabel` | 同 | 异 | **保持** `Active:`（尾空格由代码补，`ViewModels/ProjectListViewModel.cs:135`；登记 `EN_OVERRIDES`） |
| `PageList.Add` | `gui.app.addTip` | 同 | 同 | |
| `PageList.CountLabel` | `gui.list.countLabel` | 同 | 同 | |
| `PageList.DoctorTip` | `gui.list.doctorTip` | 同 | 同 | |
| `PageList.Empty` | `gui.list.empty`（IA 微调，`02-impl-pages.md:110`） | 微调 | 新译 | |
| `PageList.EngineDown` | `gui.app.engineDown` | 同 | 同 | |
| `PageList.EngineLabel` | `gui.list.engineLabel` | 同 | 同 | |
| `PageList.FmtCliVersionTitle` | `gui.fmt.cliVersionTitle` | 同 | 同 | |
| `PageList.FmtCreatedWithTitle` | `gui.fmt.createdWithTitle` | 同 | 同 | |
| `PageList.FmtManifestVersionTitle` | `gui.fmt.manifestVersionTitle` | 同 | 同 | |
| `PageList.FmtStaleDetail` | `gui.fmt.staleDetail` | 同 | 同 | |
| `PageList.FmtStaleTitle` | `gui.fmt.staleTitle` | 同 | 同 | |
| `PageList.GateRefused` | `gui.list.gateRefused` | 同 | 同 | |
| `PageList.Inactive` | `gui.list.inactive` | 同 | 同 | |
| `PageList.LoadFailed` | —（原生独有，`02-impl-pages.md:142`） | 独有 | 新译 | |
| `PageList.Refresh` | `gui.app.refreshAll` | 同 | 同 | |
| `PageList.RefreshFailed` | `gui.app.refreshFailed` | 同 | 同 | |
| `PageList.RefreshTip` | `gui.app.refreshTip` | 同 | 同 | |
| `PageList.RemoveBtn` | `gui.list.removeBtn` | 同 | 同 | |
| `PageList.RemoveFailed` | `gui.list.removeFailed` | 同 | 同 | |
| `PageList.RemoveMsg` | `gui.list.removeMsg` | 同 | 同 | |
| `PageList.RemoveTip` | `gui.list.removeTip` | 同 | 同 | |
| `PageList.RemoveTitle` | `gui.list.removeTitle` | 同 | 同 | |
| `PageList.StacksChips` | `gui.list.stacksChips` | 同 | 同 | |
| `PageList.StacksOnly` | `gui.list.stacksOnly` | 同 | 同 | |
| `PageList.StacksTip` | `gui.list.stacksTip` | 同 | 同 | |
| `PageList.Unreadable` | `gui.list.unreadable` | 同 | 同 | |
| `PageList.UpgradeAll` | `gui.list.upgradeAll` | 同 | 同 | |
| `PageList.UpgradeBanner` | `gui.list.upgradeBanner` | 同 | 同 | |
| `PageList.UpgradedOk` | `gui.list.upgradedOk` | 同 | 同 | |
| `PageList.UpgradeFailed` | `gui.list.upgradeFailed` | 同 | 同 | |
| `PageList.Upgrading` | `gui.list.upgrading` | 同 | 同 | |

**PageAdd.\*（15 键）**

| 原生键 | Vue 来源键 | zh | en | P6 处置 |
|--------|-----------|----|----|---------|
| `PageAdd.Added` | `AddView.vue:33` 脚本硬编码 | 独有 | 新译 | 删（`02-impl-pages.md:112` 已登记不随迁） |
| `PageAdd.AddFailed` | `AddView.vue:37` 脚本硬编码 | 独有 | 新译 | |
| `PageAdd.Back` | `gui.detail.back` | 同 | 同 | |
| `PageAdd.ModeManualDesc` | `gui.add.modeManualDesc` | 同 | 异 | en 回底稿 |
| `PageAdd.ModeManualTitle` | `gui.add.modeManualTitle` | 同 | 异 | en 回底稿 |
| `PageAdd.NoteLabel` | `AddView.vue:91` 模板硬编码 | 独有 | 新译 | |
| `PageAdd.NotePlaceholder` | `gui.wiz.notePlaceholder` | 同 | 同 | |
| `PageAdd.PickFailed` | `gui.settings.pickFailed` | 同 | 同 | |
| `PageAdd.PickLabel` | `gui.settings.pickLabel` | 同 | 同 | |
| `PageAdd.PickTip` | `gui.settings.pickTipNative` | 同 | 同 | |
| `PageAdd.RootLabel` | `AddView.vue:81` 模板硬编码 | 独有 | 新译 | |
| `PageAdd.RootPlaceholder` | `AddView.vue:83` 模板硬编码 | 独有 | 新译 | |
| `PageAdd.RootRequired` | `AddView.vue:28` 脚本硬编码 | 独有 | 新译 | |
| `PageAdd.Submit` | `gui.app.addTip` | 同 | 同 | |
| `PageAdd.Title` | `gui.app.addTip` | 同 | 同 | |

**PageSettings.\*（39 键）**

| 原生键 | Vue 来源键 | zh | en | P6 处置 |
|--------|-----------|----|----|---------|
| `PageSettings.AutoDetectRestore` | `gui.settings.autoDetectRestore` | 同 | 同 | |
| `PageSettings.CurrentEffective` | `gui.settings.currentEffective` | 同 | 异 | en 回底稿（尾空格） |
| `PageSettings.EngineHint` | `gui.settings.engineHint` | 同 | 同 | |
| `PageSettings.EnginePlaceholder` | `gui.settings.enginePlaceholder` | 同 | 同 | |
| `PageSettings.EngineSaved` | `gui.settings.engineSaved` | 同 | 同 | |
| `PageSettings.EngineTitle` | `gui.settings.engineTitle`、`gui.about.engineRoot` | 同 | 同 | |
| `PageSettings.LangAuto` | `gui.settings.langAuto` | 同 | 同 | |
| `PageSettings.LangEn` | `gui.settings.langEn` | 同 | 同 | |
| `PageSettings.LangHint` | `gui.settings.langHint` | 同 | 同 | |
| `PageSettings.LangIsEn` | `gui.settings.langIsEn` | 同 | 同 | |
| `PageSettings.LangIsZh` | `gui.settings.langIsZh` | 同 | 同 | |
| `PageSettings.LangSaved` | `gui.settings.langSaved` | 同 | 同 | |
| `PageSettings.LangSaveFailed` | `gui.settings.langSaveFailed` | 同 | 同 | |
| `PageSettings.LangTitle` | `gui.settings.langTitle` | 同 | 同 | en 含 CJK 白名单（双语标题） |
| `PageSettings.LangZh` | `gui.settings.langZh` | 同 | 同 | en 含 CJK 白名单（语言自名） |
| `PageSettings.ParentHint` | `gui.settings.parentHint` | 同 | 同 | |
| `PageSettings.ParentPlaceholder` | `gui.settings.parentPlaceholder` | 同 | 同 | |
| `PageSettings.ParentResetBtn` | `gui.settings.parentResetBtn` | 同 | 同 | |
| `PageSettings.ParentResetToast` | `gui.settings.parentResetToast` | 同 | 同 | |
| `PageSettings.ParentSaved` | `gui.settings.parentSaved` | 同 | 同 | |
| `PageSettings.ParentSaveFailed` | `gui.settings.parentSaveFailed` | 同 | 同 | |
| `PageSettings.ParentTitle` | `gui.settings.parentTitle` | 同 | 同 | |
| `PageSettings.PickLabel` | `gui.settings.pickLabel` | 同 | 同 | |
| `PageSettings.PickTip` | `gui.settings.pickTipNative` | 同 | 同 | |
| `PageSettings.PlatformDefault` | `gui.settings.platformDefault` | 同 | 异 | en 回底稿（尾空格） |
| `PageSettings.SourceAuto` | `gui.settings.sourceAuto` | 同 | 同 | |
| `PageSettings.SourceLabel` | `gui.settings.sourceLabel` | 同 | 异 | en 回底稿（尾空格） |
| `PageSettings.SourceManual` | `gui.settings.sourceManual` | 同 | 同 | |
| `PageSettings.StyleHint` | `gui.settings.styleHint` | 同 | 同 | |
| `PageSettings.StyleTitle` | `gui.settings.styleTitle` | 同 | 同 | |
| `PageSettings.ThemeDark` | `gui.settings.themeDark` | 同 | 同 | |
| `PageSettings.ThemeDarkDefault` | `gui.settings.themeDarkDefault` | 同 | 同 | |
| `PageSettings.ThemeLight` | `gui.settings.themeLight` | 同 | 同 | |
| `PageSettings.ThemeSaved` | `gui.settings.themeSaved` | 同 | 同 | |
| `PageSettings.ThemeSaveFailed` | `gui.settings.themeSaveFailed` | 同 | 同 | |
| `PageSettings.Unavailable` | `gui.settings.unavailable` | 同 | 同 | |
| `PageSettings.UnavailableParen` | `gui.settings.unavailableParen` | 同 | 同 | |
| `PageSettings.UnsavedHint` | `gui.settings.unsavedHint` | 同 | 同 | |
| `PageSettings.VerifyFailed` | `gui.settings.verifyFailed` | 同 | 同 | |

**PageAbout.\*（15 键）**

| 原生键 | Vue 来源键 | zh | en |
|--------|-----------|----|----|
| `PageAbout.ClientVer` | `gui.about.clientVer` | 同 | 同 |
| `PageAbout.EngineCli` | `gui.about.engineCli` | 同 | 同 |
| `PageAbout.EngineRoot` | `gui.settings.engineTitle`、`gui.about.engineRoot` | 同 | 同 |
| `PageAbout.InfoTitle` | `gui.about.infoTitle` | 同 | 同 |
| `PageAbout.Issues` | `gui.about.issues` | 同 | 同 |
| `PageAbout.License` | `gui.about.license` | 同 | 同 |
| `PageAbout.LicenseValue` | `gui.about.licenseValue` | 同 | 同 |
| `PageAbout.Manual` | `gui.about.manual` | 同 | 同 |
| `PageAbout.ManualValue` | `gui.about.manualValue` | 同 | 同 |
| `PageAbout.OpenTitle` | `gui.about.openTitle` | 同 | 同 |
| `PageAbout.Releases` | `gui.about.releases` | 同 | 同 |
| `PageAbout.Repo` | `gui.about.repo` | 同 | 同 |
| `PageAbout.Runtime` | `gui.about.runtime` | 同 | 同 |
| `PageAbout.RuntimeValue` | `gui.about.runtimeValue` | 同 | 同 |
| `PageAbout.Tagline` | `gui.about.tagline` | 同 | 同 |

**Onboard.\*（17 键）**

| 原生键 | Vue 来源键 | zh | en | P6 处置 |
|--------|-----------|----|----|---------|
| `Onboard.AutoDetect` | `gui.onboard.autoDetect` | 同 | 同 | |
| `Onboard.AutoDetectLoc` | `gui.onboard.autoDetectLoc` | 同 | 同 | **en 补前导空格**（底稿缺陷，§4.2） |
| `Onboard.AutoDetectRec` | `gui.onboard.autoDetectRec` | 同 | 同 | |
| `Onboard.ByDefault` | `gui.onboard.byDefault` | 同 | 异 | en 回底稿（尾空格） |
| `Onboard.Detected` | `gui.onboard.detected` | 同 | 异 | en 回底稿（首空格） |
| `Onboard.DoneToast` | `gui.onboard.doneToast` | 同 | 同 | 删（未随迁，登记差异；见 R-7） |
| `Onboard.FinishBtn` | `gui.onboard.finishBtn` | 同 | 同 | |
| `Onboard.ManualSpec` | `gui.onboard.manualSpec` | 同 | 同 | |
| `Onboard.ParentLabel` | `gui.onboard.parentLabel` | 同 | 同 | |
| `Onboard.PastePath` | `gui.onboard.pastePath` | 同 | 同 | 删（浏览器模式专用，原生无此形态） |
| `Onboard.Step1Intro` | `gui.onboard.step1Intro` | 同 | 异 | en 回底稿 |
| `Onboard.Step2Body` | `gui.onboard.step2Body`（HTML 实体反转义后逐字相同） | 同 | 异 | en 回底稿 |
| `Onboard.Step3Body` | `gui.onboard.step3Body` | 同 | 异 | en 回底稿 |
| `Onboard.StepEngine` | `gui.onboard.stepEngine` | 同 | 同 | |
| `Onboard.StepParent` | `gui.onboard.stepParent` | 同 | 同 | |
| `Onboard.StepTheme` | `gui.onboard.stepTheme` | 同 | 同 | |
| `Onboard.Welcome` | `gui.onboard.welcome` | 同 | 同 | |

**Wizard.\*（2 键）**

| 原生键 | Vue 来源键 | zh | en |
|--------|-----------|----|----|
| `Wizard.Next` | `gui.wiz.next` | 同 | 同 |
| `Wizard.Prev` | `gui.wiz.prev` | 同 | 同 |

### 4.2 原生 en-US 修订清单（11 键；`Strings/en-US/Resources.json` 行号；zh 不动）

| # | 键（行） | 现值 | 改为 | 理由 |
|---|----------|------|------|------|
| 1 | `PageAdd.ModeManualTitle`（`:58`） | `Connect an existing project` | `Add existing project` | P1 未登记改写；回底稿 `en.mjs:94` |
| 2 | `PageAdd.ModeManualDesc`（`:59`） | `Browse to or paste the path of a project folder that has been initialized with the engine, and connect it to the workbench.` | `Browse or paste the folder of an engine-initialized project to bring it into the workbench.` | 同上，`en.mjs:95` |
| 3 | `Onboard.Step1Intro`（`:129`） | `Every workbench operation (doctor / activation / wizard) goes through one engine directory.` | `All workbench operations (doctor/activation/wizard) go through one engine directory.` | 同上，`en.mjs:200` |
| 4 | `Onboard.Step2Body`（`:136`） | `Default landing spot of the "new project" wizard: <location>/<project>/. Keep the default ({n1}) for now; change it later in Settings.` | `Default landing spot for the "New project" wizard: <location>/<project-name>/. Start with the default ({n1}); change it later in Settings.` | 同上，`en.mjs:173` |
| 5 | `Onboard.Step3Body`（`:138`） | `Appearance (instant preview; switch anytime in Settings or from the top bar):` | `Appearance (live preview; switch anytime in Settings or the top bar):` | 同上，`en.mjs:174` |
| 6 | `PageSettings.CurrentEffective`（`:80`） | `Currently effective:` | `Currently effective: `（**值末尾一个半角空格**） | 代码直接拼值、不补空格（`Views/SettingsPage.xaml.cs:98-100`）；§1.2 实测缺空格 |
| 7 | `PageSettings.SourceLabel`（`:81`） | `Source:` | `Source: `（末尾一个空格） | 同上（`:104-106`） |
| 8 | `PageSettings.PlatformDefault`（`:109`） | `Platform default:` | `Platform default: `（末尾一个空格） | 同上（`:240`） |
| 9 | `Onboard.ByDefault`（`:130`） | `By default` | `By default `（末尾一个空格） | 代码无空格直拼下一个键（`Views/OnboardingDialog.xaml.cs:64`）；§1.2 实测 `By defaultauto-detected` |
| 10 | `Onboard.Detected`（`:133`） | `— detected: {n1} (engine-cli {n2})` | ` — detected: {n1} (engine-cli {n2})`（**值开头一个空格**） | 同上；§1.2 实测 `lives)— detected` |
| 11 | `Onboard.AutoDetectLoc`（`:132`） | `(the repo where the GUI/shell lives)` | ` (the repo where the GUI/shell lives)`（值开头一个空格） | **底稿缺陷**：`en.mjs:203` 与前一键直拼后 `auto-detected(the repo` 缺空格；登记 `EN_OVERRIDES` |

修订后首启向导第 1 步说明句（en）应为：`All workbench operations (doctor/activation/wizard) go through one engine directory. By default auto-detected (the repo where the GUI/shell lives) — detected: <effectiveRoot> (engine-cli <version>).`

### 4.3 新增键（10 键，成对）

间隔类键的值里有空格，表里用文字写明空格的位置与个数，入表时照文字写，不要从本表复制空白。

| 键 | zh | en | 用途（替换的硬编码处） |
|----|----|----|------------------------|
| `Common.Paren` | `（{n1}）` | `({n1})`，**左括号前一个半角空格** | 括注统一来源（§4.5 第 1、2、3、6 项；P4 的下属行类型括注，§11 表 B9） |
| `Common.SentenceEnd` | `。` | `.` | 句末标点（§4.5 第 5 项） |
| `Common.ListSeparator` | `、` | 半角逗号 + 一个半角空格 | 并列项分隔（P2 的报告与历史、P5 向导预览里的清单拼接，§11 表 B3、B8） |
| `Common.SemicolonSeparator` | `；` | 半角分号 + 一个半角空格 | 多条失败原因并列（§4.5 第 4 项） |
| `Common.Colon` | `：` | 半角冒号 + 一个半角空格 | 值前冒号（P5 向导 `AddWiz.CatalogEmpty` 的失败短句前缀，§11 表 B8） |
| `Common.WideSpace` | 全角空格（U+3000，一个字符） | 半角空格（U+0020，一个字符） | 名称与类型词之间的间隔（P2 激活区两处、P5 向导栈列表一处；Vue 里是模板字面量 U+3000，§11 表 B3） |
| `Common.ApiMissingProject` | `server 返回缺少 project 字段` | `Server response is missing the project field` | `Infrastructure/EngineApi.cs:109` |
| `Common.ApiMissingField` | `服务响应缺少 {n1} 字段` | `Server response is missing the {n1} field` | `Infrastructure/EngineApi.cs:190-191` |
| `Common.ApiNotJson` | `服务响应非 JSON（HTTP {n1}）` | `Server response is not JSON (HTTP {n1})` | `Infrastructure/EngineApi.cs:168` |
| `Common.ApiParseFailed` | `服务响应字段解析失败（{n1}）` | `Server response could not be parsed ({n1})` | `Infrastructure/EngineApi.cs:176`、`:183` |

zh 文本取各处现字面（`:176` 原为不带括注的 `服务响应字段解析失败`，并入带 `{n1}` 的同一键后 zh 多出类型括注——登记为 P6 实施期修正）。四个 `Common.Api*` 键的 zh 是原生新增（Vue 无对应），不是逐字搬运对象。

### 4.4 删除键

| 键 | 处置 | 理由 |
|----|------|------|
| `Onboard.PastePath` | 删 | Vue 只在浏览器模式当选择钮提示用（`components/OnboardingModal.vue:76`），原生没有浏览器模式 |
| `PageAdd.Added` | 删 | 添加成功提示不随迁，已登记（`02-impl-pages.md:112`） |
| `Onboard.DoneToast` | 删，并在追平判定表登记「首启完成提示未随迁」 | Vue 在向导完成后弹一次（`components/OnboardingModal.vue:47`）；原生向导关闭后直接重建页面，从未引用此键，P1 未登记。**补用的做法与成本见 R-7** |
| `Common.Ok`、`Common.Saving`、`Common.Loading`、`Common.Close`、`Common.None` | **不删**。P1 基线里零引用，但 11–14 号设计都排了消费方：P2 §2.4 复用 `Common.Ok` `Common.Close` `Common.Loading`；P3 §4 复用 `Common.Save` `Common.Saving` `Common.Loading` `Common.None` 并新增 `Common.Saved` `Common.Edit`；P4 §4.2 用 `Common.Loading` 做加载态；P5 §2.1 第 8 条整组复用。P6 实施时仍以 R8 的实测为准：届时确实零引用的才删，并在实施记录登记 | 通用词池（D-WN-20.3） |

### 4.5 代码硬编码 13 处 → 取串改动点

规则：下列改动只是**把字面换成取串**，拼接次序与显示结果（zh）不变。

| # | 位置 | 现状 | 改为 |
|---|------|------|------|
| 1 | `MainWindow.xaml.cs:296` | `$"engine-cli {…} · {tail}（{src}）"` | 括注部分取 `Common.Paren`（`src` 为 `{n1}`） |
| 2 | `ViewModels/ProjectListViewModel.cs:320` | `$"{c.Title}（{shortWhy}）"` | `Common.Paren`（`shortWhy` 为 `{n1}`） |
| 3 | `ViewModels/ProjectListViewModel.cs:326` | `$"{c.Title}（{e.Message}）"` | `Common.Paren` |
| 4 | `ViewModels/ProjectListViewModel.cs:330` | `string.Join("；", failList)` | `Common.SemicolonSeparator` |
| 5 | `Views/OnboardingDialog.xaml.cs:64` | 句末硬编码 `。` | `Common.SentenceEnd` |
| 6 | `Views/SettingsPage.xaml.cs:199` | `$"（{…}）"` | `Common.Paren`（括注文案为 `{n1}`） |
| 7 | `Infrastructure/EngineApi.cs:109` | `"server 返回缺少 project 字段"` | `Common.ApiMissingProject` |
| 8 | `Infrastructure/EngineApi.cs:168` | `$"服务响应非 JSON（HTTP {statusCode}）"` | `Common.ApiNotJson` |
| 9 | `Infrastructure/EngineApi.cs:176`、`:183` | `"服务响应字段解析失败"` / `$"服务响应字段解析失败（{typeof(T).Name}）"` | 两处都取 `Common.ApiParseFailed`（`typeof(T).Name` 为 `{n1}`） |
| 10 | `Infrastructure/EngineApi.cs:190-191` | `$"服务响应缺少 {name} 字段"` | `Common.ApiMissingField` |

第 7–10 项会改变上屏文本，必须同时有断言（§8.2 的 P6-B9）：`EngineApi` 没有页面基类的 `S()`，取串走 `LocalizationService.GetString` + 同样的 `{nN}` 替换。

另：`Views/OnboardingDialog.xaml:33` 的 `IntroText` 与 `MainWindow.xaml:49` 的 `BadgeText` 现在就按 `x:Name` 出现在 UIA 树里，**不必加 AutomationId**（§2）。

### 4.6 P2–P5 增量的搬运规则（底稿缺陷处置清单）

P6 实施时逐条核对「原生 en 是否已按右列落值」。11–14 号分期设计都是按「en = `en.mjs` 同键逐字」写的，所以会把 A2–A6 的底稿问题原样带进来——已逐键对账，冲突与改法见 §11 表 B（按节号 + 键名定位）。与本表冲突的 en，以本表为准，并在 P6 实施记录的「实施期修正」登记。

**A. 底稿键级缺陷（原生 en 不照搬底稿）**

| # | Vue 键（`en.mjs` 行） | 底稿问题 | 原生 en 取值 | 落到的原生键 |
|---|------------------------|----------|--------------|--------------|
| A1 | `gui.wiz.skeletonValue`（`:299`） | en 用 `{{name}}`，zh 用 `{n1}`；原生 `S()` 只替换 `{nN}` | `.claude/ · profiles/{n1}/ (profile + four knowledge sections + workspace with INDEX, ready for D0) · CLAUDE.md · git init` | `AddWiz.SkeletonValue`（P5 已同样处理，一致） |
| A2 | `gui.wiz.step2Body`（`:295`） | ① zh/en 值里 `\n` 后带 8 个空格（源码缩进伪影；Vue 在 HTML 里把它折叠显示成一个空格——`.muted` 没有设 `white-space`，`styles.css:202`，所以可见文字里是一个普通空格）；② en 结尾 `it lands deactivated` 用了禁用的状态名（术语 #5） | 把「换行 + 缩进」归一成**单个半角空格**（zh、en 都是；串表值不再逐字，登记为差异，显示与 Vue 相同），并把结尾改成 `; it lands not activated).`。全值：`Stack assets will be mounted into the new repo by the current engine; no business is picked here (the new repo itself is the business profile). You may pick none (= skeleton only without activation; it lands not activated).` | `AddWiz.Step2Body` |
| A3 | `gui.hist.actionOff`（`:29`） | `Off`（动作名；同一列的邻居是 `Wizard` `Activate` `Sync` `Fix`） | `Remove activation`（术语 #7） | `History.ActionOff` |
| A4 | `gui.act.offToast`（`:149`） | `Deactivated; takes effect after restarting the session` | `Back to not activated; takes effect after restarting the session`（与 `cli en.js:230` 句式平行） | `Activate.OffToast` |
| A5 | `gui.wiz.activateNone`（`:302`） | `no activation (skeleton only, left inactive)` | `no activation (skeleton only, not activated)` | `AddWiz.ActivateNone` |
| A6 | `gui.stackDetail.noUsedByHint`（`:85`） | `…in the activation area of a project's detail page.` | `…in the activation section of a project's detail page.`（术语 #29） | `StackDetail.NoUsedByHint` |

保留 `off` 作命令原值的键不动（括号里是 `en.mjs` 行）：`gui.act.emptyComboTitle`（`:154`）、`gui.act.emptyCombo`（`:162`）、`gui.fmt.staleDetail`（`:415`）、`gui.hist.legend`（`:40`）、`gui.act.offFailed`（`:150`，`off failed: {n1}` 的主语就是命令名，与 `gui.ops.kindFailed` 的 `{n1} failed: {n2}` 同句式）。

**B. 首尾空白**：§1.3 列的 21 个 en 键与 8 个 zh 键，原生值原样保留首尾空白——代码不补、不裁。P1 已落的键按 §4.2 处置（回底稿 5 键、登记白名单 1 键）。P2、P5 的表都已标出值首/值尾空格并要求保留（P2 §2.3 表前说明、P5 §2.1 第 5 条），一致。

**C. Vue 模板里的显示用全角标点硬编码（23 行）**——原生对应处一律取 §4.3 的 `Common.*` 标点键：

| 范围 | 行 | 标点 |
|------|----|------|
| P1 已搬（原生 6 个改动点，§4.5 第 1–6 项） | `App.vue:84`；`views/ListView.vue:46`、`:49`、`:53`；`views/SettingsView.vue:156`；`components/OnboardingModal.vue:71` | `（）`×4、`；`×1、`。`×1 |
| P2 | `components/ReportPanel.vue:29`、`:31`、`:36`、`:37`、`:53`、`:144`；`components/HistorySection.vue:33`；`components/ActivateSection.vue:95`、`:102` | `、`×6、`（）`×1、全角空格×2 |
| P4 | `components/DomainsSection.vue:432`、`:447`、`:477` | `（）`×3 |
| P5 | `components/WizardSteps.vue:100`、`:179`、`:182`、`:191`；`views/StackDetailView.vue:127` | `、`×2、`：`×1、全角空格×1、`。`×1 |
| 双 em dash → en 单 em dash（§3.2 规则 P3） | `views/DetailView.vue:138`；`components/DomainsSection.vue:432`、`:447` | `——` |

与 11–14 号设计的出入（详见表 B3、B8、B9）：P2 §2.6 把 `、` 与全角空格（U+3000）列为「照 Vue 写在代码里的字面量」；P5 §2.8 的 `AddWiz.ActivateCombo`、`AddWiz.Suggested` 注明用 `、` 连接，`AddWiz.CatalogEmpty` 的 `{n1}` 是 `：` 加失败短句。按本节，这些标点与间隔一律取 `Common.*` 键。P4 §4.5 允许留在代码里的字面量（` · `、` [`、`]`、空格）全是 ASCII，无冲突；但 P4 §4.3 的 `Domains.ChildTypeParens` en 值 `({n1})` 少了左括号前的空格（Vue 里它紧跟在对象名后面，`components/DomainsSection.vue:477`），改用 `Common.Paren`。

**不改**（数据解析，不是显示用）：`components/DomainsSection.vue:105`、`:116`、`:119`、`:120`、`:144`、`:178` 与 `components/StackWizardModal.vue:22` 里的全角标点，以及 `DomainsSection.vue:88`、`:122`、`:123` 的汉字正则——平移到原生后在校验脚本里用行尾标记 `// i18n-ignore: 数据解析` 豁免（§4.7 R9）。

**D. Vue 模板与脚本里的汉字硬编码里、原生需要补 en 的**（会上屏的 19 行：4 行见下表，2 行见表后说明，其余 13 行是 `views/AddView.vue` 的 12 行与 `views/AboutView.vue:23`——已被 P1 的 `PageAdd.*` / `Shell.WindowTitle` 覆盖，或是原生选择器没有的标题参数、浏览器模式才有的提示）

| 出处 | zh | 审定 en | 落到的原生键 / 说明 |
|------|----|---------|---------------------|
| `views/AddView.vue:53` | 把已有的引擎项目仓接入工作台，或从一个想法直接孵化新仓。 | Bring an existing engine project repo into the workbench, or incubate a new repo straight from an idea. | `PageAdd.HeadDesc`（P5 §2.9；双模式恢复后渲染，`02-impl-pages.md:111`）。P5 自译作 `Connect … to the workbench`，按术语 #35 改（表 B7） |
| `views/AddView.vue:57`（`aria-label`） | 添加方式 | How to add | `PageAdd.ModeBandLabel`（P5 §2.9）；模式选择带的无障碍名，原生对应 `AutomationProperties.Name`。取 P5 的译法 |
| `components/WizardSteps.vue:141`（placeholder） | 如 demo-app | e.g. demo-app | `AddWiz.NamePlaceholder`（P5 §2.8），与 P5 一致；同类 `en.mjs:211` `e.g. my-stack` 句式 |
| `components/WizardSteps.vue:76`（对话框标题） | 导入文件 | Import file | `AddWiz.ImportTitle`（P5 §2.8，三选确认对话框的标题），与 P5 一致 |

`views/StackDetailView.vue:164` 的模板硬编码与字典键同文（`gui.stackDetail.notRegistered`）——原生直接取键，不另立键（P5 §2.5 同）。`views/DetailView.vue:138` 的提示与 `gui.detail.staleTip` 同文，按钮字面「重新激活」由 P2 补译为 `Reactivate`（`PageDetail.ReactivateBtn`）——按术语 #6 改 `Re-activate`（表 B2）。

### 4.7 键集校验脚本 v2（D-P6-6）：`tools/check-res-keys.mjs`

现状只有 R1、R2 的弱形式（`tools/check-res-keys.mjs:23-34`）。v2 规则如下，**任一条失败 exit 1 并打印规则号与条目**；输出末行给出「N 键成对 · M 条规则通过」。本轮已在临时脚本里对 R3、R4、R7、R8、R9 跑过原型（结果见各条「基线」）。

| # | 规则 | 基线（P1 串表） |
|---|------|-----------------|
| R1 | 键集严格相等（保留） | 通过 |
| R2 | 值必须是非空**字符串**：类型不是 string 即失败（现写法 `String(…)` 会把数字/对象强转后放过） | 通过 |
| R3 | 占位符：每键 zh/en 的 `{nN}` 集合相等；序号从 1 起连续；不得含其它命名占位（`{{` 或 `{字母开头}`）。正则量词 `{1,31}` 以数字开头，不算 | 通过 |
| R4 | en 纯净度：不得含 CJK（白名单 `PageSettings.LangTitle`、`PageSettings.LangZh`）；不得含全角/CJK 标点 `[\u3000-\u303f\uFF01-\uFF60]`（零白名单） | 通过 |
| R5 | zh 逐字：每个键的 zh 值必须能在 `engine/gui/src/lang/zh-CN.mjs` 的值集合里找到（HTML 实体反转义后比），或列在 `ZH_NATIVE_ONLY` 白名单（P1 的 4 个壳启动态键 + `PageList.LoadFailed` + `PageList.Empty` + 6 个 `PageAdd.*` 硬编码搬运键 + §4.3 的 10 个新键；每条附出处） | 通过（13 键需进白名单） |
| R6 | en 来源：en 值等于「zh 同值的 Vue 键」的 `en.mjs` 值之一，或列在 `EN_OVERRIDES`（附理由）。P6 后的白名单恰为：`PageList.ActiveLabel`、`Onboard.AutoDetectLoc`、§4.6-A 的 6 键、全部原生独有 zh 的键 | 基线 10 键「异」+ 13 键「新译」 |
| R7 | 引用完备：工程内（排除 `bin/`、`obj/`、`tools/`）全部键字面量（`S("…")`、`GetString("…")`、`GetStringIn(…, "…")`、`TitleKey`）都在串表里 | 通过（0 缺键） |
| R8 | 零死键：每个键至少被引用一次，或在 `RESERVED` 白名单（注明留给哪一期） | 基线 8 个死键 |
| R9 | 代码硬编码：`.cs` 字符串字面量（注释外）含 CJK 或全角/CJK 标点，且所在行**不是** `ServerHost.Log(` 调用、行尾也**没有** `// i18n-ignore: <理由>` 标记 → 失败；`.xaml` 注释外含 CJK 或全角/CJK 标点 → 失败（XAML 文案一律走 `ApplyStrings`） | 基线 13 处 |
| R10 | 值内不得有「换行后跟空格/制表」（`\n[ \t]+`） | 通过（P1 无） |
| R11 | 值内控制字符只允许 `\n`；禁止 `\r` | 通过 |
| R12 | 重复键检测（`JSON.parse` 对重复键静默取最后一个） | 通过 |
| R13 | 文件形态：顶层是平铺对象；UTF-8 无 BOM（首字节是 `{`）；两文件都存在 | 通过（现状即无 BOM。BOM 是否导致 `System.Text.Json` 读流失败**本轮未验证**，本条是预防性规则） |
| R14 | 术语锁定：en 值不得含 §3.1 的禁用写法——作动作名的 `Off`、`Deactivated`、`inactive`（作状态名）、`activation area`、`refused`（作显示词）、`Reactivate`（无连字符）；豁免写进白名单，键名 + 理由（如 `Activate.OffFailed`：`off failed` 的主语就是命令名） | 通过（本轮用原型 `term-scan.mjs` 对原生 en-US 142 键跑过：0 命中） |

实现要点（照做即可）：解析 `.cs` 用逐字符状态机——先剥 `//` 与 `/* */` 注释，再切出 `"…"` 与 `@"…"` 字面量；插值字符串内嵌引号不必精确解析，按**行**报告即可。本轮原型脚本 `scan-native-literals.mjs`、`diff-native-vue.mjs` 在 `%LOCALAPPDATA%/Temp/p6-design-scan/`，可直接移植。

**依赖登记**：R5、R6 读 `engine/gui/src/lang/{zh-CN,en}.mjs`。Tauri/Vue 退役那一轮删这两个文件时，必须同步把 R5、R6 改成读固化下来的快照或删除（见 R-13）。

## 5. 消费的接口（照 `server.js` 与 `engine/gui/lib/` 的真实实现）

### 5.1 端点

| 端点（`server.js` 行） | 请求 | 成功响应 | 失败 | P6 用途 |
|------------------------|------|----------|------|---------|
| `GET /api/settings`（`:357-359`） | — | `{ok:true, settings:{engineRoot, theme, lang, onboarded, defaultParentDir, defaultParentDirEffective, effectiveRoot, engineVersion, source, ok, error}}`（`engineInfo()`，`:80-102`） | HTTP 仍 200，`ok:false` 且 `error` 为短句 | 断言期望串里的 `effectiveRoot`/`engineVersion`/`defaultParentDirEffective` 运行时取值 |
| `PUT /api/settings`（`:361-412`） | `{lang:"auto"\|"zh-CN"\|"en"}` | 同上，`settings.lang` 即新值 | `lang` 不合法 → 400 `{ok:false, error:"lang must be \"auto\", \"zh-CN\", or \"en\""}`（`:395-400`）；空补丁 → 400（`:401-403`） | 切语言；冒烟里把实例置为 en |
| `POST /api/projects`（`:265-276`） | `{root, note}` | `{ok:true, project:{id, root, note, addedAt}}`（`lib/registry.js:47`） | 400 + 短句（`server.js:270`、`:274`） | 冒烟夹具；en 错误短句断言 |
| `POST /api/projects/wizard`（`server.js:501-555`） | `{name, title, parentDir, stacks, note}` | `{ok:true, project, report, pipeline, git, scaffold}`；带栈时直接激活（`:540-546`） | 400 + 短句 | 冒烟「已激活项目」夹具 |
| `GET /api/overview`（`server.js:333-355`） | — | `{ok:true, projects:[…]}`；行 = `id root note engineVersion engineVersionSource active stacks doctor{verdict,summary{pass,warn,fail}}`，不可读行只有 `id root note error`（`:344-351`） | 引擎不可用 503（`:335`） | 卡片芯片 en 断言 |

`lang` 的持久化与热更新：`PUT` 写 `~/.ai-project-engine/settings.json`（`lib/engine.js:41-48`；读在 `:25-38`，`lang` 只认三值，否则回 `auto`），随后 `initLang`（`server.js:405-408`）并清引擎缓存（`:409`）。

### 5.2 夹具与断言用的真实形态（本轮隔离实例实测，端口 47792，隔离 HOME）

| 构造 | 请求 | 得到的 `overview` 行 |
|------|------|---------------------|
| 已激活项目 | `POST /api/projects/wizard`，`name:"p6-fixture"`、`stacks:["vue3-engine"]`、`parentDir` = 隔离临时目录 | `report.status:"activated"`、`combo:{business:"p6-fixture", stacks:["vue3-engine"]}`、`chain:["vue3-engine","p6-fixture"]`、`warns` 1 条、`mounts` 4 条；行 = `note:"en-fixture"`、`engineVersion:"1.0.4"`、`engineVersionSource:"created_with"`、`active:"p6-fixture"`、`stacks:["vue3-engine"]`、`doctor:{verdict:"PASS", summary:{pass:14, warn:0, fail:0}}` |
| 纯引擎态项目 | `POST /api/projects`，`root` 指向发布闭包的 `engine-root` | `engineVersionSource:"manifest"`、`active:""`（空串，不是 null）、`stacks:[]`、`doctor:{verdict:"FAIL", summary:{pass:12, warn:1, fail:1}}` |

激活结果（`activated` 而非 `refused`）是**这一次实测**的结论；按 D-WN-19.3，P6 实施者必须在当时的隔离实例复跑确认后写进实施记录，不得直接引用本表。随发栈清单取自 `GET /api/engine/catalog`（`server.js:484-498`）：`go-vue3`、`node-nestjs-mongo`、`react-vite-web`、`vue3-engine`，其 `title` 是 `profile.yaml` 里的中文数据（如 `Vue3 引擎栈（…）`）——**en 界面下这些标题仍是中文，属数据不是文案**。

### 5.3 错误短句怎么呈现

1. `EngineApiException.Message` 是服务端按当前语言给的短句，**原样显示、不翻译、不截断**（D-WN-15.10）；客户端键只给上下文（`PageList.RefreshFailed: "刷新失败：{n1}"`，`Strings/zh-CN/Resources.json:30`）。P6 不改这条。
2. 语言切换后服务端短句同请求起变语言：`PUT {lang}` 内的 `initLang` 先于响应（`server.js:405-408`）。本轮实测同一无效路径：en 为 `--root path does not exist: C:\__p6_no_such_dir__`，zh 为 `--root 路径不存在：C:\__p6_no_such_dir__`。
3. **`auto` 模式下两端的语言事实源不同**（既有设计，P6 不改，如实登记）：客户端按 Windows 显示语言归一（`Infrastructure/LocalizationService.cs:66-74`）；服务端按环境链 `ENGINE_LANG > LC_ALL > LANG > LANGUAGE > Intl locale`（`engine/cli/lib/i18n.js:40-48`，启动期 `server.js:725-726`）。本轮实测：Git Bash 下启动的隔离服务（`LANG=C.UTF-8`、`settings.lang:"auto"`）返回英文短句 `Request body is not valid JSON`、`root is required (project repo root path)`，而同一台机器 Windows UI 语言是 zh-CN。**所以冒烟里不得在 `auto` 模式下断言服务端短句的语言**；要断言就显式置 `en` 或 `zh-CN`。
4. 客户端自己的契约失败短句（载荷形状不符、缺字段、非 JSON）现在硬编码中文，en 下会漏出——P6 改走 `Common.Api*` 四键（§4.3），它们的到达路径：`Views/AddProjectPage.xaml.cs:81-87`、`ViewModels/ProjectListViewModel.cs:257-263`、`Views/SettingsPage.xaml.cs:77-81`。
5. 状态码不分流（D-WN-18.4）；503 = 引擎不可用态（`PageList.EngineDown`）、404 = 未注册，文案都不随 P6 变。
6. **流水线阶段标题恒为中文**（既有缺口）——已修（engine-gui-project-modules，W-1 修法 a）：`engine/gui/lib/pipeline.js:14-20` 的 `STAGE_MAP` 在模块加载期就调了 `t('srv.pipeline.stage*')`，早于 `server.js:726` 的 `initLang`，此后不再求值。本轮实测：`lang=en` 持久化后**重启**隔离服务，`GET /api/projects/{id}/pipeline` 仍返回 `设计 D0-D4 / 后端 B1-B7 / 前端 F1-F4`；同一服务器的 doctor 报告标题已是英文。处置见 §10。

## 6. 原生实现选型

P6 不新增控件、不改布局结构；本节是 en 落地时要遵守的选型与走查规则。

| 项 | 结论 | 依据 |
|----|------|------|
| 取串 | 一律 `S()` / `LocalizationService.GetString`；机制不动（D-WN-5.5「只加键不改机制」） | `00-decisions.md:148` |
| 显示用标点 | 只从 `Common.*` 标点键取；间隔号 ` · ` 与专有名词片段（`engine-cli`、`doctor`）两种语言通用，可留在代码里 | §3.2 |
| 布局 | README「布局约定」七条照旧；P6 不引入任何定宽 | `engine/gui-winui/README.md:67-79` |
| 页面根 | `ScrollViewer` 关横向滚动（现有四页已合规：`Views/SettingsPage.xaml:29-32`、`Views/ProjectListPage.xaml:50-53`、`Views/AddProjectPage.xaml:10`、`Views/AboutPage.xaml:14-18`） | 同上 |
| 图标 | 无新增图标；语言卡仍是文字选项卡（`ChoiceCard*` 两式，`App.xaml:154-165`） | `Views/SettingsPage.xaml:168-184` |
| 空态/加载态/失败态/引擎不可用态 | 结构不变，只是文案来源变：空态 `ListEmptyText`；刷新中 = 刷新钮禁用；失败 = `MsgBar`/`ErrorBar`/`EngineDownBar` 三处 InfoBar（`PageBase` 三件套，`Views/PageBase.cs:40-60`）；引擎不可用 = `EngineDownBar` + 徽标 `PageList.EngineDown` | `Views/ProjectListPage.xaml:35-48`、`Views/AddProjectPage.xaml:34-39` |
| en 值的 JSON 写法 | 双引号转义 `\"`；首尾空格写在引号内；换行写 `\n`；文件无 BOM | §1.3 的 10 个含引号键 |

**en 布局走查清单（D-P6-7）**——英文通常比中文长，P6 实施时每页逐项过，P1 四页的现状判断如下（依据是代码里的定值；**未做真机观感验证**，归 §9）：

| 风险类 | 查什么 | P1 现状 |
|--------|--------|---------|
| 单行截断 | `TextTrimming="CharacterEllipsis"` / `MaxLines="1"` 是否落在**标签或按钮**上（数据文本可接受） | 只有徽标文本（`MainWindow.xaml:52`，钮宽上限 `:47`）、汇总带（`Views/ProjectListPage.xaml:109`）、卡片标题/副行（`:171-182`）——都是数据或短文本，en 下不溢出 |
| 不换行横排 | `StackPanel Orientation="Horizontal"` 里放文字按钮 | 主题两卡（`Views/SettingsPage.xaml:113`）、语言三卡（`:168`）、向导步骤指示（`Views/OnboardingDialog.xaml:16`）——en 最长是 `System (system: English)`，但括注只在 `auto` 下出现；窗口拉到最窄时是否溢出归真机 |
| 限宽容器 | `MaxWidth` 的容器内是否有长句 | 向导 `MinWidth=440 MaxWidth=520`（`Views/OnboardingDialog.xaml:14`）、空态 `MaxWidth=560`（`Views/ProjectListPage.xaml:130`）、添加页卡片 `MaxWidth=520`（`Views/AddProjectPage.xaml:23`、`:31`）——说明句都 `TextWrapping="Wrap"` |
| 定宽列 | 键列 `MinWidth` 是否容得下 en 键名 | 关于页键列 `MinWidth=140`（`Views/AboutPage.xaml:68` 等九处），en 最长 `Client version`，够 |
| 提示条 | InfoBar 长句 | 自动换行，无风险 |

UIA 的 `Name` 永远返回完整文本，**查不出视觉截断**；冒烟能断言的只有「元素矩形不越出窗口」（§8.2 的 P6-B12）。

## 7. `build-winui` 流水线（D-P6-9 / D-P6-10 / D-P6-11）

### 7.1 落点与改动面（评审修订轮定稿：按总览口径）

- **决策**：新增一个**独立的 workflow 文件** `.github/workflows/build-winui.yml`，里面只有一个 job `build-winui`，产物只走 `actions/upload-artifact`。`.github/workflows/desktop-client.yml` **零 diff**；`client-latest` 与 v* Release **都不碰**。
- **依据**：`10-design-overview.md:464`（D-WN-22.2，本轮明确不做「发布主产物切换」，`client-latest` 的资产构成不变）、`:467`（D-WN-22.3，新增独立 workflow 文件，产物去向只用 CI 产物）、`:490`（R-7，只做 CI 产物，不动任何 Release）。给本轮的 ask 里，范围句写的是另一回事（job 加进 `desktop-client` 流水线、zip 进 `client-latest`）——那是照路线总纲 §7 第 2 项抄的（`00-roadmap.md:80`），那一项的标题就是「发布切换」，整体属于被推迟的事；第一期决策 D-WN-10.2 也把「zip 进 `client-latest`」排在「随发布切换实施」（`00-decisions.md:232`），v1.1 把它引作本轮的佐证是误读。本稿 v1.1 按 ask 字面取了那一案作默认，评审指出与总览相反；本轮已向主会话升级，答复是**按总览落（A 案）**，要点：`client-latest` 是现行发布客户端所在的 Release，把尚未验收的 WinUI 包作为资产发进去、或改动 `desktop-client.yml` 的触发与发布行为，都属于「动主产物」，不在本轮；ask 的范围句抄自路线总纲，那一段整体属于被推迟的「发布切换」；总览 D-WN-22.2 / 22.3 与 R-7 是本轮的正确口径。「发布切换须以功能追平 + 真机长跑为前提」则是用户定案（`00-decisions.md:234`）。本条是主会话答复的转述——总览的 R-7（`10-design-overview.md:490`）注明它是从这一条读到的。
- **P6 在 CI 上的全部改动面**：新增 `.github/workflows/build-winui.yml`、新增仓库根 `global.json`、新增并入库 `engine/gui-winui/packages.lock.json`（后两件见 §7.4）。没有第四件。
- **触发条件**（主会话定）：① `workflow_dispatch`——必须支持；② 自动触发只认推送到 `main`、且改动落在 `engine/gui-winui/**` 的提交。不挂 v* tag（本轮产物不进任何 Release）；闭包的其余真源改动不触发（后果与补救见 §7.6）。改了 workflow 文件本身也不会自动跑——改完后手动触发一次来验证。
- **触发条件与总览的对应**：v1.1 复核时总览（`10-design-overview.md:467` 当时的写法）的触发句还是「须覆盖发布闭包的全部真源，外加 v* tag 与手动触发」，与本节不同；本轮 04:45 复读，总览已在它的评审修订轮里把这一句改成本节的口径（它的「修订 3」注明「主会话定，经 `15-design-p6.md` §7.1 转述」）。所以本节与总览**没有出入**；仍然相反的只有两处原文——ask 的范围句与 `00-roadmap.md:80`，roadmap 原文由主会话决定是否修订（`10-design-overview.md:472` 也是这么写的），本文不改。

### 7.2 workflow 级与 job 级设置

| 项 | 值 | 理由 |
|----|----|------|
| `name` | `build-winui` | Actions 页左栏显示的名字；下载产物时按它找（§7.6） |
| `on` | `push`（`branches: [main]`、`paths: ['engine/gui-winui/**']`）+ `workflow_dispatch` | §7.1 的触发条件 |
| `permissions` | `contents: read` | 只要 checkout。token 没有 `contents: write`，这个 workflow **发不了 Release**——步骤写错也发不出去 |
| `concurrency` | 不加 | 没有共享的发布者，两次运行各出各的产物，不存在先后落错的地方 |
| `runs-on` | `windows-latest` | 镜像预装所需 VS 组件（§1.6）；与既有 `build` 同（`.github/workflows/desktop-client.yml:19`，仅作参照） |
| job 名 | `build-winui` | 单 job，没有 `needs`、没有 `if` |

### 7.3 步骤表（九步，照抄输入即可，命令逐字）

| # | 步骤 | `uses` / 命令 | 输入（逐项） |
|---|------|---------------|--------------|
| 1 | 检出 | `actions/checkout@v4` | 与既有步骤同版本（`.github/workflows/desktop-client.yml:21`，仅作参照） |
| 2 | 装 .NET SDK 并开 NuGet 缓存 | `actions/setup-dotnet@v6` | `global-json-file: global.json`；`cache: true`；`cache-dependency-path: engine/gui-winui/packages.lock.json` |
| 3 | 装 Node.js（只为跑第 4 步的校验脚本） | `actions/setup-node@v4` | `node-version: 22`（与既有 job 同，`.github/workflows/desktop-client.yml:23-27`）；**不开** `cache: npm`（本 job 不装 npm 包）。不依赖 runner 镜像自带的 Node.js——它的版本本轮没有核对过 |
| 4 | 双语串表校验 | `run: node engine/gui-winui/tools/check-res-keys.mjs` | 失败即 job 失败（脚本 exit 1） |
| 5 | 锁定还原 | `run: dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` | 命令逐字如上；**不要**写成 `dotnet publish --locked-mode`（未知开关，§1.5） |
| 6 | 自包含发布 | `run: dotnet publish engine/gui-winui/EngineGuiWinUI.csproj --no-restore -c Release -r win-x64 --self-contained true -o "$env:RUNNER_TEMP\winui-publish"` | 与本轮跑通的 Run C 是同一条命令，只换了输出目录（本轮另带 `-nr:false -p:UseSharedCompilation=false`，那是防本机留下后台编译进程的卫生参数，CI 上不需要） |
| 7 | 产物存在性检查 | `run:` 一段 PowerShell：下表任一缺失即 `throw` | 见下 |
| 8 | 打包 | `run:` PowerShell，`Add-Type -AssemblyName System.IO.Compression.FileSystem` 后调 `[System.IO.Compression.ZipFile]::CreateFromDirectory(发布目录, "$env:RUNNER_TEMP\engine-gui-winui-win-x64.zip", [System.IO.Compression.CompressionLevel]::Optimal, $false)` | 末参 `$false` = 不带外层目录，解压即得 `EngineGuiWinUI.exe` 同级 |
| 9 | 上传 CI 构建产物 | `actions/upload-artifact@v4` | `name: engine-gui-winui-win-x64`；`path:` 上一步的 zip；`if-no-files-found: error`（与 `:53`、`:60` 同款，仅作参照）；保留期用默认的 90 天，不写 `retention-days` |

**没有第十步**：不调用 `softprops/action-gh-release`，不调用任何 Release 接口。

**步骤 7 的检查清单**（都出自本轮 dry run 的产物清点，§1.5）：

| 类别 | 必须存在 |
|------|----------|
| 应用本体 | `EngineGuiWinUI.exe`、`EngineGuiWinUI.dll`、**`EngineGuiWinUI.pri`**、`EngineGuiWinUI.deps.json`、`EngineGuiWinUI.runtimeconfig.json`、`Microsoft.UI.Xaml.dll`、`Microsoft.WinUI.dll`、`Microsoft.WindowsAppRuntime.Bootstrap.dll`、`coreclr.dll` |
| 引擎闭包 | `engine-root/engine-manifest.json`、`engine-root/engine/cli/package.json`、`engine-root/engine/cli/lib/core.js`、`engine-root/engine/gui/server.js`、`engine-root/engine/gui/lib/engine.js`；`engine-root/profiles` 与 `engine-root/engine/doc-center` 为非空目录 |
| 负面 | 不得存在 `engine-root/engine/gui/www-dist`、`engine-root/engine/gui/node_modules`（原生客户端不消费） |

`EngineGuiWinUI.pri` 是这一步的重点：`-p:EnableMsixTooling=false` 会**发布成功但丢掉它**，产物启动即崩（§1.5）。

### 7.4 工具链钉版与 lock 文件（D-P6-10）

| 件 | 内容 | 理由与证据 |
|----|------|-----------|
| `global.json`（**仓库根**，新增） | `{"sdk":{"version":"10.0.405","rollForward":"disable"}}` | ① .NET 8 SDK 编译不了本工程（§1.5）；② 不钉的话 runner 用已装的最高 SDK——镜像里有 `11.0.100`（§1.6，setup-dotnet README 句面在 §1.6）；③ 用 lock 文件时官方建议 `disable`（§1.6）；④ 放仓库根是因为门禁命令在仓库根执行，muxer 从当前目录向上找，而 MSBuild 的解析器从项目目录向上找——两处都能找到同一个文件；放 `engine/gui-winui/` 下则 CI 的 muxer 找不到（工作目录是仓库根），会与 MSBuild 解析结果不一致。本机 `dotnet --version` 本就是 10.0.405，行为不变。仓内只有两个 .NET 工程——`EngineGuiWinUI.csproj` 与 `tools/smoke-ui/SmokeUi.csproj`（后者也是 net8.0-windows，本轮 `find` 核对）——本机现在就都是用 10.0.405 构建的，钉版不影响冒烟驱动 |
| `engine/gui-winui/packages.lock.json`（新增并入库） | `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --use-lock-file` 生成 | `setup-dotnet` 缓存的前提（无 lock 文件即报错，§1.6）；本轮生成件：version 1，依赖组 `net8.0-windows10.0.22000`（15 项）与 `net8.0-windows10.0.22000/win-x64`（2 项），8.0.428 与 10.0.405 的锁定还原都接受它。`.gitignore` 只排除 `bin/`、`obj/`（`engine/gui-winui/.gitignore:1-2`），不会被忽略 |
| 更新 lock 的方法 | 改了 `PackageReference` 后本地跑 `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --force-evaluate` 并提交 | 不更新则 CI 在步骤 5 以 NU1004 失败（本轮反向实证，§1.5；`NU1004` 原文即建议 `--force-evaluate`） |
| NU1403 预案 | 步骤 5 若报 NU1403，在 csproj 加 `<DisableImplicitNuGetFallbackFolder>true</DisableImplicitNuGetFallbackFolder>` | setup-dotnet README 的指引（§1.6）。本机无 fallback folder 也能还原，预期用不到；**CI 上未实证** |

### 7.5 不变量与回滚

- **`desktop-client.yml` 零 diff**：`client-latest` 的触发条件、资产构成、正文，以及 Tauri 两件的重建节奏，全部与改动前一样。
- **不碰任何 Release**：workflow 里没有发布步骤，token 也没有 `contents: write`。
- **用户的下载入口不变**：Releases 页上现在有什么，改动后还是什么。
- **回滚**：删掉 `.github/workflows/build-winui.yml` 这一个文件，就回到改动前；`global.json` 与 lock 文件可留（对本地构建无副作用，§7.4）。

### 7.6 用户怎么拿到产物、怎么用

1. **下载**：仓库的 Actions 页 → 左栏选 `build-winui` → 点开一次成功的运行 → 页底 Artifacts 区下载 `engine-gui-winui-win-x64`。Actions 页下载时 GitHub 会把产物再打成一层 zip，里面才是我们上传的那个 zip——**本轮没有实际下载过**，以首次远端实跑为准（§9 的 B3）。
2. **保留期**：CI 产物默认保留 90 天（§1.6 的 upload-artifact 句面）。过期不影响任何已发布的东西；再要就手动触发一次，产物可重建。
3. **运行**：解压到任意目录，运行 `EngineGuiWinUI.exe`；需本机 Node.js 18+（`engine/gui-winui/README.md:65`）。做验收时用隔离 HOME/端口/Mutex 起一份（§9 的 B5），不要盖掉自己在用的实例。
4. **新鲜度**：自动触发只看 `engine/gui-winui/**`，而发布闭包的七项真源全在它外面（`EngineGuiWinUI.csproj:75-81`）：`engine-manifest.json`、`engine/cli/package.json`、`engine/cli/lib/**`、`engine/gui/server.js`、`engine/gui/lib/**`、`engine/doc-center/**`、`profiles/**`。只改这些的提交不会自动出新产物。所以**拿 CI 产物做真机验收之前**，先核对本次运行之后这些路径有没有新提交；有就手动触发一次，跑完再下载。
5. **它和本机验收用的产物不是一回事**：真机验收期间，本机仍然用主会话发布到标准目录的那一份（ask 的环境与纪律里点名的 `engine/gui-winui/bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/publish/`）。CI 产物证明的是「从干净检出的仓库、按同一套命令，也能构建出清单相同的包」（本轮 dry run 已证，§1.5）；它服务于没有本机发布环境的机器，也是给发布切换轮做的预演。

### 7.7 备选 B 案：留给「发布切换轮」（本轮不采纳；届时需用户拍板）

B 案就是 ask 范围句与路线总纲 §7 第 2 项的字面（`00-roadmap.md:80`），也是本稿 v1.1 的默认方案。它不是「只新增」：下面三件是连在一起的，属于 D-WN-22.2 明确推迟到用户真机验收后另开一轮的事（`10-design-overview.md:464`、`:469`）。

| 那一轮要做的 | 具体改动 |
|--------------|----------|
| WinUI 包进 `client-latest` | 在 `.github/workflows/desktop-client.yml` 末尾加 `build-winui` job：`needs: build`、`if: ${{ !cancelled() }}`、`runs-on: windows-latest`，用 workflow 级现成的 `contents: write`（`:14-15`）；`on.push.paths`（`:10`）追加现有路径没覆盖的五项 `engine/gui-winui/**`、`engine/cli/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`；步骤 1–9 同 §7.3，另加第 10 步：`softprops/action-gh-release@v2`，`tag_name: client-latest`、`files:` 同一个 zip、`fail_on_unmatched_files: true`、`append_body: true` 加一行说明（预览构建、解压即用、验收通过前不替代便携 exe 与安装包）、不写 `name`，条件 `needs.build.result == 'success' && (github.event_name != 'push' \|\| github.ref == 'refs/heads/main')`（与既有发布步骤同款，`.github/workflows/desktop-client.yml:63`）。那一轮还要定两件小事：加不加顶层 `concurrency`（两次相近的推送并发时，先一次的 zip 可能后落）；`append_body` 在只重跑 `build-winui` 时会重复一行 |
| WinUI 升为主产物 | `client-latest` 的资产从 Tauri 两件换成 WinUI 的包（zip 或将来的安装包），正文改写；v* 正式 Release 同理 |
| Tauri 退役 | 删 `engine/gui/src-tauri/` 与 package.json 的 desktop*/tauri devDeps、Vue 桥接适配退役、`desktop-client.yml` 的 tauri job 退役（`00-roadmap.md:81`，D-WN-8 清理清单） |

B 案的已知副作用（那一轮照单接受或另想办法）：job 加在 `desktop-client.yml` 里，只改 `engine/gui-winui/**` 的推送也会让 `build` job 把 Tauri 两件重建并重发到 `client-latest`（GitHub 的内置路径过滤不作用于 job 级，§1.6）——这正是 D-WN-22.3 不把它放进本轮的理由（`10-design-overview.md:467`）；`client-latest` 上先后有两个发布者，要靠 `needs` 串行（`softprops` README：「Use one publisher per release.」）；`softprops` 的 README 只写了上传与覆盖 `files` 里列出的资产，没有「删除未列出的资产」的行为描述（§1.6），zip 会在 Release 里留存、每次整件替换——这一条是按 README 句面的推断，那一轮首跑后要核对资产件数。

那一轮的开工前提：真机长跑通过，用户据追平判定表拍板（D-WN-22.5，`10-design-overview.md:469`）。到那一轮再决定要不要原样取用上面的步骤，本设计不替用户做这个决定。

## 8. 冒烟断言面（D-P6-8）

### 8.1 总则

- 只改 `tools/smoke-ui/Program.cs`（含头注的断言面清单）；`smoke-ui.ps1`、`smoke.ps1` 不改。
- **既有 A–H 段一字不改**（零回归风险）。新增 **P6 段（en 通道）**，断言号形如 `P6-A1`，排在 P2–P5 各段**之后**。段号沿各期的既有约定：P2 用 I–N（11 号 §5.1）、P3 用 `P3-xx`（12 号 §8.1）、P4 用 `Sxx`（13 号 §7.2）、P5 用 `P5-x`（14 号 §5.3）；字母 I–N 已被 P2 占用，本稿初版把这段叫「I 段」，现改掉。P6 段自己会启停壳三次，放在最后，不打乱前面各段对同一个实例的依赖。
- 驱动改造三处：① `LoadResw`（`tools/smoke-ui/Program.cs:551-571`）去掉键白名单（`:553-560`），**全量**加载两份串表——既有调用形态 `MatchesAny(name, resw[key])` 不变，另加取「en 值」「zh 值」的辅助。P2、P3、P4、P5 都计划往白名单里追加各自的键（各自的冒烟总则），P6 改成全量加载后这些追加自然作废，不冲突；② 把启动段（`:60-72`）与 `KillShell`（`:601-619`）拆成 `StartShell` / `StopShell` 两个函数，`_shellPid` 每次更新，收尾仍保证壳被按 PID 结束——P2–P5 若已为各自的夹具做过同样的拆分，P6 直接用它们的；③ P6 段失败信息带 `[en]` 前缀。
- **实例归属守卫（每次 `StartShell` 之后、发第一个请求之前都做）**：并行会话都在 47790–47796 里挑端口，壳的启动语义是「端口探活 → 占用即复用」（`engine/gui-winui/README.md:106`），撞上了就会连到别人的服务、往别人的设置里写语言——P5 记到过一次隔离设置的 `lang` 被改掉的事故（14 号 §7 的 R-P5-12），而本段的 `PUT {lang}` 正是这种会污染别人实例的写请求。做法沿 P5 的 D-P5-14 第 2 条与 P3 §8.1 的守卫：启动前确认端口空闲；启动前往隔离家目录预置 `settings.json`（带 `defaultParentDir` = 自己的隔离目录；文件可以只写这一个键，`lib/engine.js:25-38` 读的时候缺的键各自回默认值）；壳起来后核对 `GET /api/settings` 的 `defaultParentDirEffective` 等于自己预置的值、`effectiveRoot` 等于本次发布目录下的 `engine-root`。不等就判失败并**中止整段，不发任何写请求**。
- 查找与触发全部复用既有辅助函数（`FindInOurWindows`、`FindButtonInOurWindows`、`FindInOurWindowsById`、`WaitFor`、`TryInvoke`、`WaitWizardGone`，`tools/smoke-ui/Program.cs:420-548`），不另写一套。
- 期望值运行时从串表读（既有做法，`10-design-overview.md:339`）。**但驱动读的就是被测的同一份串表**——串表自身的缺陷靠 §4.7 的静态规则 R3–R6、R14 守，UIA 断言守的是「代码拼接有没有把对的值拼坏」。所以 P6 段除了精确相等，还要有与串表无关的泄漏扫描和间距启发式。

### 8.2 P6 段断言清单（P1 页面部分 26 条 + 扩展 2 条）

**P6-A 首启向导 en（第二个全新家目录 `<WorkDir>\home-en`，验证「启动即 en」与向导文案）**

构造：驱动先建 `home-en` 与 `<WorkDir>\home-en\projects`，并预置 `<WorkDir>\home-en\.ai-project-engine\settings.json`（只写 `defaultParentDir` = 那个 `projects` 目录；不带 `onboarded`、不带 `lang`）→ `StartShell` → 归属核对 → 首启向导以系统语言弹出（第 2 步的创建位置预填的就是预置的隔离目录：`Views/OnboardingDialog.xaml.cs:74`；点 `Finish` 时原样提交，`:158`——P5 的 D-P5-14 第 1 条「创建位置守卫」在首启向导这一段的落法）→ `PUT /api/settings {"lang":"en"}`（真实端点）→ `StopShell` → 同一家目录再 `StartShell`。本轮已验证「写 en 后重启，壳以 en 启动」这条路径可行（§1.2）；预置设置文件与归属核对这两步是后来按 P5、P3 的纪律补进设计的，本轮取证时没做。

| # | 断言 | 通过判据 |
|---|------|----------|
| P6-A1 | 窗口标题 | `Name` **精确等于** en 的 `Shell.WindowTitle` |
| P6-A2 | 向导标题 | en 的 `Onboard.Welcome` 命中 |
| P6-A3 | 三枚步骤标签 | `OnboardStep1/2/3` 各自精确等于 en 值 |
| P6-A4 | 第 1 步说明句（`IntroText`） | ① 不含 CJK 与全角/CJK 标点 ② 以半角句点 `.` 结尾 ③ 通过 §8.3 的三条间距启发式 |
| P6-A5 | 第 1 步页脚 | 有 en 的 `Wizard.Next`（`Next →`）钮，没有 en 的 `Wizard.Prev` 钮 |
| P6-A6 | 第 2 步说明句 | `OnboardStep2Body` 等于 en 值代入输入框的值（做法同 `tools/smoke-ui/Program.cs:375-382`） |
| P6-A7 | 页脚次序 | 第 2、3 步「上一步」在左（做法同 `tools/smoke-ui/Program.cs:364-372`，按钮名换成 en 值） |
| P6-A8 | **点 `Finish` 后向导必须消失** | 用 en 的三个名字判消失（做法同 `tools/smoke-ui/Program.cs:401-418`） |
| P6-A9 | 落盘回读 | `home-en\.ai-project-engine\settings.json` 含 `onboarded: true` 与 `lang: "en"` |

**P6-B 会话内切 en（沿用原隔离家目录；夹具本段自备）**

前置：P6 段开始时实例里还剩哪些项目，取决于前面各段留下的状态（P2 的夹具在它自己的 N 段里被逐个破坏、删掉，12 号 §8.2 有说明）。所以本段不依赖前人的夹具，自己补齐两个：① 纯引擎态项目——F 段既有做法（`tools/smoke-ui/Program.cs:235-244`），已被删掉就重新注册；② 已激活项目——`POST /api/projects/wizard`，`parentDir` **显式**给隔离目录（§8.4）。补完点刷新。

| # | 断言 | 通过判据 |
|---|------|----------|
| P6-B1 | **切走后原元素消失**：在设置页触发 `SettingsLangEnBtn` | `SettingsEngineHead` 的 `Name` 不等于 zh 值「引擎位置」，且精确等于 `Engine location` |
| P6-B2 | `SettingsCurrentEffective` | 精确等于 en 的 `PageSettings.CurrentEffective` + 运行时 `effectiveRoot`（经 `GET /api/settings` 取） |
| P6-B3 | `SettingsSource` | 以 en 的 `PageSettings.SourceLabel` 开头 |
| P6-B4 | `SettingsParentEffective` | 精确等于 en 的 `PageSettings.PlatformDefault` + `defaultParentDirEffective` |
| P6-B5 | 语言三钮 | `SettingsLangAutoBtn`、`SettingsLangZhBtn`、`SettingsLangEnBtn` 分别等于 `System`、`中文`、`English` |
| P6-B6 | 服务端回读 | `GET /api/settings` 的 `settings.lang == "en"` |
| P6-B7 | 列表页 | `ListSummary` 以 en 的 `PageList.CountLabel`（代入行数）开头；`ListRefreshBtn` 等于 en 的 `PageList.Refresh`；已激活夹具卡片内必须读到芯片文本 `doctor PASS`、`Active: <active>`、`stacks <stacks>`；纯引擎态卡读到 `not activated` 与 `doctor FAIL`（按名称找，做法同 `tools/smoke-ui/Program.cs:276`） |
| P6-B8 | 关于页 | `AboutInfoHead`、`AboutClientVer` 的键名行与 `AboutRuntime` 精确等于 en 值 |
| P6-B9 | 添加页 + 服务端英文短句 | `AddTitle`、`AddBackLink`、`AddSubmitBtn` 等于 en 值；输入不存在的路径提交后，错误条文本以 en 的 `PageAdd.AddFailed` 前缀开头，其后部分不含 CJK（服务端短句已随语言） |
| P6-B10 | `NavBadge` | 精确等于按 en 值组装的徽标文本，括注为半角括号 |
| P6-B11 | **泄漏扫描** | 按 §8.3 规则扫描，命中数必须为 0 |
| P6-B12 | 越界扫描 | 带应用 AutomationId 的 Text / Button / Hyperlink / TabItem 元素的 `BoundingRectangle` 不越出主窗口矩形 |

**P6-C 持久化**：`StopShell` 后用原家目录再启动，P6-C1 窗口标题精确等于 en 的 `Shell.WindowTitle`；P6-C2 列表页 `ListSummary` 以 en 的 `PageList.CountLabel` 开头。

**P6-D 对称回切**：触发 `SettingsLangZhBtn` 后，P6-D1 `SettingsEngineHead` 精确等于 zh 值且不等于任何 en 值；P6-D2 `lang == "zh-CN"` 回读；P6-D3 触发 `SettingsLangAutoBtn` 后 `SettingsLangAutoBtn` 等于 zh 的 `PageSettings.LangAuto` + zh 的 `Common.Paren`（括注为 zh 的 `LangIsZh`/`LangIsEn` 之一）——守护 §4.5 第 6 项在 zh 下的重构。

**P2–P5 页面**：P6 实施时把 P6-B 的页面清单按 `NavigationRegistry` 展开为届时全部页签页与二级页（`stacks`、`project`、`stack-detail`）及对话框；每页至少三条：页头或标题元素精确等于 en 值、泄漏扫描 0、越界扫描 0。AutomationId 取自各期实施记录的 Id 清单（设计稿里的清单在 11 号 §4.13、12 号 §7、13 号 §6.14、14 号 §4.11；以实施记录为准）。各期验收清单里的双语条目（如 14 号 §6 的 J 组 4 条）与本段合并执行，不重复列。其中详情页页头的锚点胶囊（容器 `DetailNavPills`）逐枚断言名称精确等于 en 值——胶囊文字取自分区登记行的**胶囊键**（缺省 = 标题键；`10-design-overview.md:196`），届时四枚依次是 `Domains`、`Status & actions`、`active`、`Docs`（底稿 `gui.detail.navDomains`、`gui.ops.title`、`gui.rp.badgeActive`、`gui.docs.title`，`en.mjs:371`、`en.mjs:13`、`en.mjs:262`、`en.mjs:222`）。期望值一律从串表按登记行的胶囊键取，不写死在驱动里；键不在串表里时上屏的是裸键名（`Infrastructure/LocalizationService.cs:92`），泄漏扫描与精确相等两条都会报出来。四枚里「领域」这一枚的键 `PageDetail.NavDomains` 原先无人定义，现已归 P4 入表（表 B-3 的 X1）。

**P6-E 扩展 2 条**（「有数据才走的分支」；夹具见 §8.4 末段。首跑若夹具不成立或不稳，降为真机项 A15 并在实施记录登记，不算失败）

| # | 断言 | 通过判据 |
|---|------|----------|
| P6-E1 | 版本落后（en） | 构造后回列表刷新：落后卡片的副行以 en 的 `PageList.FmtStaleTitle` 代入旧版本结尾（`ViewModels/ProjectListViewModel.cs:93-104`，副行 = 路径 + ` · ` + 该串）；升级横幅文本 = en 的 `PageList.UpgradeBanner` 代入（当前版本、落后个数、旧版本）——横幅文本元素没有 AutomationId（`Views/ProjectListPage.xaml:76-80`），按精确文本在主窗口的 Text 元素里找（做法同 `tools/smoke-ui/Program.cs:276`）；两者都不含 CJK 与全角标点 |
| P6-E2 | 升级被拒的拼接（en） | 在 P6-E1 的项目上再构造「被门禁拒绝」，点 `UpgradeBtn`（`Views/ProjectListPage.xaml:82`，UIA Id 取 `x:Name`）：失败消息 = en 的 `PageList.UpgradeFailed` 代入 `<标题> (<原因>)`——括号半角、左括号前一个空格。只有一条失败项时只验括注；多条之间的 `; ` 分隔由静态规则 R9 与代码走查守（`ViewModels/ProjectListViewModel.cs:330`） |

### 8.3 泄漏扫描规则（P6-B11；P6 全部页面共用）

- **扫描域**：本进程全部顶层窗口的子孙元素（做法同 `tools/smoke-ui/Program.cs:420-438`）。
- **扫描对象**：`ControlType` 属于 Text、Button、Hyperlink、TabItem、RadioButton、CheckBox、ListItem、TreeItem、DataItem、MenuItem、Edit。
- **排除**：① 系统 AutomationId——`Minimize`、`Maximize`、`Close`、`Restore`、`SystemMenuBar`、`VerticalScrollBar`、`HorizontalScrollBar`；② 驱动里登记的 `DATA_IDS`（数据绑定元素），因为夹具数据本就含中文（§5.2 的随发栈标题）。P2–P5 落地后它至少覆盖：项目卡与详情头的标题/路径/备注、栈卡与栈详情的 `title`/文件路径/文件正文、流水线的阶段名与命令（阶段名随服务端语言；命令与阶段名是数据，仍豁免，见 §5.3 第 6 点）、历史行与历史明细（摘要是用当时的语言落盘的）、报告面板的键值行/检查行/修复行/块正文/原始 JSON、文档树与文档正文、领域视图的域名/对象名/编码。这些元素的 Id 从各期 Id 清单里取（11 号 §4.13、12 号 §7、13 号 §6.14、14 号 §4.11），**每个 Id 一行理由**；列表项共用容器 Id 的（卡片、链接、文件行、复选框），排除的是整个容器子树。**服务端短句不算数据**：`lang=en` 持久化后，检查标题与说明、错误短句按当前语言给（§5.3 第 2 点），它们所在的元素留在扫描域里。
- **命中 L1（零容忍）**：`Name` 含 CJK（白名单只有 `中文` 与 `语言 / Language` 两个精确值）；或含全角/CJK 标点 `[\u3000-\u303f\uFF01-\uFF60]`。
- **命中 L2（en 间距启发式，三条，只对 P6 段生效）**：S1 `[A-Za-z0-9)]\(`——左括号前缺空格；S2 `[a-z]:[A-Za-z0-9\\]`——冒号后缺空格；S3 `\S—` 或 `—\S`——em dash 未两侧留空格。

基线（本轮 §1.2 的实测对照）：修复前 L1 命中 `IntroText`（`。`）与 `NavBadge`/`BadgeText`（`（）`）；S1 命中 `IntroText`；S2 命中 `SettingsCurrentEffective`、`SettingsSource`、`SettingsParentEffective`；S3 命中 `IntroText`。`By defaultauto-detected` 这类「小写词直接粘连」启发式查不出——靠静态规则 R6（en 必须等于底稿或白名单）守住尾空格。

### 8.4 真实形态的测试数据（全部经服务端真实端点在隔离 HOME 里构造）

| 状态 | 构造 | 落点 |
|------|------|------|
| 全新用户 + en | `home-en` 启动 → `PUT {"lang":"en"}` → 按 PID 重启 | 隔离家目录 `home-en\.ai-project-engine\settings.json` |
| 已激活项目 | `POST /api/projects/wizard`：`name` 合法（如 `smoke-wiz`）、`stacks:["vue3-engine"]`、`parentDir` = `<WorkDir>\fixture`（驱动先建目录） | 新仓在 `<WorkDir>\fixture\` 下；注册表与历史在隔离家目录 |
| 纯引擎态项目 | `POST /api/projects`，`root` = 发布闭包的 `engine-root`（F 段既有做法，`tools/smoke-ui/Program.cs:235-244`） | 同上 |
| 服务端英文短句 | 显式 `lang=en` 后提交无效路径 | 不落盘 |

本段不进孵化向导**界面**（只调端点，且 `parentDir` 显式给隔离目录），所以 P5 的「创建位置守卫」（14 号 §5 的 D-P5-14 第 1 条）在本段只体现在 P6-A 的预置上（§8.2）。

**版本落后**（升级横幅、卡片落后尾注、「升级失败」拼接串的前提）——本稿初版在这里写的是「没有端点能造出这种状态，只有静态规则守」，**这是错的，更正如下**。11 号 §5.2 给出并在它的隔离实例上实测过一条全程走端点的构造：把发布闭包的 `engine-root` 整目录复制到工作目录，只改副本里 `engine/cli/package.json` 的 `version`（如 `1.0.3`）→ `PUT /api/settings {engineRoot: 副本}` → `POST /api/projects/{id}/activate`（项目于是被旧版本引擎写一次）→ `PUT /api/settings {engineRoot:null}` 还原。项目行变成 `engineVersion:"1.0.3"`、`engineVersionSource:"created_with"`。改的是引擎副本的一个文件，不碰项目仓文件。**本轮没有复跑这条构造**（本稿的夹具实测在读到 11 号之前就做完了），P6 实施时先在隔离实例上试通，再落 P6-E1、P6-E2。

### 8.5 反向验证（每条新增断言都要做过）

| 对象 | 做法 | 必须出现的结果 |
|------|------|----------------|
| P6 段（UIA） | 取**修复前**的构建——把标准发布目录里的产物**复制**到 `%LOCALAPPDATA%/Temp/` 再跑（不在标准目录上运行或改动）——用**修复后**的 `Strings` 当期望源：`dotnet run --project engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release -- --exe <旧 exe 副本> --port 4779x --mutex <唯一名> --home <临时> --tmp <临时> --strings engine/gui-winui/Strings`（参数名即驱动现在认的六个，`tools/smoke-ui/Program.cs:582-598`） | P6-A4（句号与间距）、P6-B2/B3/B4（冒号后空格）、P6-B10（括号）、P6-B11（泄漏）**必须失败**；因串表本身改了，P6-A3/A6、P6-B1/B5/B8 等精确相等项也会失败，属预期；**A–H 段必须全过**。修复后 P6 段全过、exit 0 |
| 校验脚本（静态） | 在临时副本的串表与代码里逐条埋雷，每条规则一个：删一个 en 键、写空值、把某键 en 的 `{n2}` 改 `{n1}`、给某 en 值加全角括号、加一个汉字、改一个 zh 字、在 `.cs` 里加一处 `"（"`、加一个无引用键、加 `\n  `、把某键 en 改回 `Off` | 脚本恰好报出对应规则号；对干净副本 exit 0 |
| 产物存在性检查 | 拿 `-p:EnableMsixTooling=false` 的发布目录喂给步骤 7 的检查 | 必须因缺 `EngineGuiWinUI.pri` 失败（本轮已实证该产物缺此文件且启动即崩） |
| lock 守卫 | 改一个 `PackageReference` 版本后跑步骤 5 | 必须 `NU1004`（本轮已实证） |

### 8.6 UIA 之外的真实输入复验（README「冒烟断言的边界」第四条）

隔离实例上用真实鼠标键盘：① 真实点击 `English` 卡 → 页面变英文、中文标题消失；② 真实点击「中文」卡 → 恢复；③ 在 en 首启向导里真实打字并回车走完三步，点 `Finish` 对话框消失；④ en 下把窗口拉到最窄，截图确认无截断、无横向滚动条。每次点击前核对目标窗口在前台且位于点击点最上层（`engine/gui-winui/README.md:87`）——并行会话的窗口会抢焦点。

## 9. 真机验收清单（给独立验收员；每条可观察、可判定）

执行前提：A 组用本机的发布产物（真机验收期间是主会话发布到标准目录的那一份，§7.6 第 5 点），解压到临时目录，以隔离 HOME/端口/Mutex 启动（`tools/smoke-ui.ps1` 的隔离做法），或由用户在自己的实例上验收；B 组用从 Actions 页下载的 CI 产物（§7.6）。**B 组里除 B1（入库前）与 B11（本地）外，都要等用户推送之后才能验。**

### A 组：双语补全

| # | 操作 | 通过判据 |
|---|------|----------|
| A1 | 设置 → 语言 → 点 `English` | 页签变 `Projects / Settings / About`；设置页四节标题依次为 `Engine location`、`Appearance`、`语言 / Language`、`Default location for new projects`；界面上除「中文」钮与「语言 / Language」标题外无任何汉字 |
| A2 | 看导航条右端引擎信息 | 形如 `engine-cli <版本> · <目录名> (auto-detected)`，括号为半角 |
| A3 | 看设置页「引擎位置」「默认位置」两节的值行 | `Currently effective: <路径>`、`Source: <来源> · engine-cli <版本>`、`Platform default: <路径>`——冒号后各有一个空格 |
| A4 | 点 `System`（跟随系统） | 中文系统上钮文为 `跟随系统（当前系统：中文）`（全角括号）；英文系统上为 `System (system: English)`（半角括号）。**后半句只在英文系统可观察** |
| A5 | 切到英文后，鼠标悬停：引擎信息、刷新钮、某张卡的移除钮与各芯片、卡片版本尾注 | 提示全部为英文，无汉字 |
| A6 | 列表页 | 汇总带 `<N> projects · <M> active · engine <版本>`；卡片芯片：`doctor <判定>`、`Active: <名>`、`stacks <名, 名>`、`not activated`、`unreadable`；空态文案以 `No projects yet` 开头 |
| A7 | 添加页输入一个不存在的路径并提交 | 页面与按钮为英文；错误条为 `Failed to add: ` 加一段英文服务端短句 |
| A8 | 移除某项目的确认框 | 标题 `Remove project`，按钮 `Remove project` / `Cancel`，正文无汉字 |
| A9 | 关于页 | 九行键名全英文，值区正常 |
| A10 | 用全新家目录启动（语言已是 en，见 §8.2 P6-A 的构造）走首启向导 | 第 1 步说明句以半角句点结尾、`By default auto-detected (the repo where the GUI/shell lives)` 有空格；页脚 `Next →`、`← Back`、`Finish`，次序与中文版一致；点 `Finish` 对话框消失 |
| A11 | 英文下点 `中文` 卡 | 界面全部回到中文，无残留英文 |
| A12 | 切英文后关闭应用再启动 | 仍为英文 |
| A13 | 英文下逐页翻（含 P2–P5 交付的详情、技术栈、向导、各对话框），窗口拉到最窄再拉宽 | 无文字被省略号截断、无按钮溢出、无横向滚动条。**项目名、栈标题、profile 标题等数据仍是中文的不算** |
| A14 | 在界面上找禁用词：作动作名的 `Off`、`Deactivated`、`inactive`、`activation area`、无连字符的 `Reactivate`，以及全角括号/句号/顿号/全角空格 | 一处都没有 |
| A15 | 造一个版本落后的项目（§8.4 末段的引擎副本法；用户真实数据里也出现过，`02-impl-pages.md:162`），英文下点升级钮 | 横幅、按钮、结果提示全英文；被拒时形如 `<项目名> (<原因>)`（半角括号），多条之间以 `; ` 分隔。**造不出这种项目时本条记「未验」** |
| A16 | 命令行 | `node engine/gui-winui/tools/check-res-keys.mjs` exit 0，末行报告全部规则通过 |
| A17 | 读 P6 实施记录的「串表增量表」与 EN_OVERRIDES/ZH_NATIVE_ONLY 白名单 | 每条白名单都有理由；与 §4.2、§4.3、§4.6-A、§11 表 B-1 一致 |

### B 组：`build-winui` 流水线（独立 workflow）

| # | 操作 / 观察 | 通过判据 |
|---|-------------|----------|
| B1 | 改动面（入库前）。`git status --porcelain -- .github/workflows/desktop-client.yml` 与 `git diff <P6 开工时的基线提交> -- .github/workflows/desktop-client.yml`；再看 `git status --porcelain -- .github/workflows/build-winui.yml global.json engine/gui-winui/packages.lock.json` | 前两条零输出——`desktop-client.yml` 一个字没动；第三条恰三条、全为新增（`??`）。开工前已入库的件如实记下，不算失败。`build-winui.yml` 与 §7.2、§7.3 逐项对得上：`on` 两项、`permissions: contents: read`、没有 `concurrency`、九步、没有 `needs` / `if` |
| B2 | 推送后看 Actions 里 `build-winui` 的那次运行 | 恰一个 job；九步依次成功，步骤名与 §7.3 一一对应；步骤 5 的日志是 `dotnet restore … --locked-mode` 成功，步骤 6 是 `dotnet publish … --no-restore` 成功；第 9 步之后没有别的步骤，全程没有调用 `softprops/action-gh-release` |
| B3 | 在这次运行页的 Artifacts 区下载 `engine-gui-winui-win-x64` | 预期得到 GitHub 再打的一层 zip，解开才是上传的那个 zip，约 80–90 MiB（本轮本机打的是 86,765,287 字节，§1.5）。**这一步本轮没有实际做过**，外层的形态以首次远端实跑为准 |
| B4 | 解压 | 根目录直接是 `EngineGuiWinUI.exe`；`EngineGuiWinUI.pri`、`Microsoft.UI.Xaml.dll`、`engine-root\engine-manifest.json` 都在；没有 `engine-root\engine\gui\www-dist` |
| B5 | 把解压目录复制到临时目录，用隔离 HOME/端口/Mutex 启动（端口取 47790–47796，先做 §8.1 的实例归属核对） | 窗口出现，首启向导弹出，项目列表汇总带显示引擎版本（自动探测命中）；用完按自己记下的 PID 关掉 |
| B6 | 打开 Releases 页的 `client-latest` 与最新的一个 v* 正式 Release | 与改动前完全一样：`client-latest` 仍只有 Tauri 两件（`engine-gui.exe` 与 NSIS 安装包），正文一字未变；正式 Release 没有多出 WinUI 包 |
| B7 | 只改 `engine/gui-winui/` 下文件的提交推送后看 Actions | `build-winui` 自动跑了一次；`desktop-client` 没有被这次推送触发（它的 `paths` 不含这个目录，`.github/workflows/desktop-client.yml:10`） |
| B8 | 只改发布闭包其余真源的提交（如 `engine/gui/server.js`、`profiles/**`）推送后 | `build-winui` **不**自动跑——触发条件只看 `engine/gui-winui/**`（§7.1），这是已定取舍（R-24），不是故障；此时走 B9 |
| B9 | Actions 页 → `build-winui` → `Run workflow`（手动触发）。改了 `.github/workflows/build-winui.yml` 自身的提交也不会自动跑，同样走这条 | 运行成功并出新产物；产物带上 B8 那次的改动（例如 `engine-root\engine\gui\server.js` 与最新提交的内容一致） |
| B10 | （可选，需构造）本地改一个 `PackageReference` 版本且不更新 lock，推送或手动触发 | 步骤 5 以 `NU1004` 失败；后面的步骤不跑，没有产物上传 |
| B11 | 本地在仓库根跑 `dotnet --version` | 输出 `10.0.405` |
| B12 | 下载产物之前：核对新鲜度（§7.6 第 4 点） | 这次运行之后，`engine/gui-winui/**` 与七项闭包真源（`EngineGuiWinUI.csproj:75-81`）都没有新提交；有就先按 B9 手动触发一次再下载 |

## 10. 后端变更

**P6 默认零变更**：不改 `engine/gui/server.js`、`engine/gui/lib/`、`engine/cli`、`engine/gui/src/`（含两份字典）。

**一处候选，需用户批准，未获批不做**：`engine/gui/lib/pipeline.js:15`、`:17`、`:18` 三处阶段标题在模块加载期求值，导致任何语言下都返回中文（§5.3 第 6 点，本轮实测）。修法是把这三处的 `t()` 调用挪到取值时（`:96-98` 生成行处按 `seg.id` 取标题）。不修的后果：原生流水线条在 en 界面下显示中文阶段名，与 Vue 现状相同；客户端不得按阶段 id 自行重造标题（D-WN-20.4「服务端给出的显示串不在客户端重造」）。本项进追平判定表。**已批准并修掉**（engine-gui-project-modules，W-1 修法 a）：三处 `t()` 已挪到生成行处，阶段标题随服务端当前语言给出。

## 11. 与其他设计文档的差异（`10-design-overview.md` 以它为准；此处只登记）

### 11.1 与 `10-design-overview.md`

| # | 总体设计句面 | 本设计 | 说明 |
|---|--------------|--------|------|
| 1 | D-WN-22.2（`10-design-overview.md:464`）：本轮明确不做「发布主产物切换」，`client-latest` 的资产构成不变；D-WN-22.3（`:467`）：新增独立的 workflow 文件，不改 `.github/workflows/desktop-client.yml`，产物去向只用 CI 产物；R-7（`10-design-overview.md:490`）：只做 CI 产物，不动任何 Release | 照此：独立 workflow、只出 CI 产物（§7.1） | **无冲突（v1.2 起）。** v1.1 这里登记的是相反的方案（job 加进 `desktop-client.yml`、zip 进 `client-latest`），依据是 ask 的范围句与 D-WN-10.2——评审指出与总览相反，属实；已向主会话升级，答复按总览落，v1.2 已改。两点如实留档：① ask 的范围句与 `00-roadmap.md:80` 的字面仍是那一案，那一项的标题是「发布切换」，总览（`10-design-overview.md:464`）已把它整体推迟，roadmap 原文改不改由主会话定（`10-design-overview.md:472`）；② D-WN-10.2（`00-decisions.md:232`）原文是四步方案「继续挂 WARN 待办…随发布切换实施」，v1.1 引它作本轮的佐证是误读，已更正 |
| 2 | D-WN-22.3 的触发条件（`10-design-overview.md:467`）：手动触发 + 推送到 `main` 且改动落在 `engine/gui-winui/**`；不挂 v* tag；闭包其余真源的改动不触发，代价与补救写在同一条里 | 与之逐项一致（§7.1） | **无冲突（v1.2 起）。** v1.1 复核时这一句还是「须覆盖发布闭包的全部真源，外加 v* tag 与手动触发」；本轮 04:45 复读，总览已在它的评审修订轮里改成上面的写法（它的「修订 3」注明「主会话定，经 `15-design-p6.md` §7.1 转述」）。取舍本身仍在：只改引擎的提交不会自动出新产物（R-24） |
| 3 | D-WN-19.1 的零变更核对命令（`10-design-overview.md:326`）把 `.github/workflows/desktop-client.yml` 列进清单，并注明「P2–P5 须零条目；P6 的改动面见 D-WN-22.3」 | P6 对该文件零 diff；改动面是新增 `.github/workflows/build-winui.yml`、`global.json`、`engine/gui-winui/packages.lock.json` 三件 | 不冲突，且命令可以原样沿用：P6 也须零条目（§13）。新增的三件另用一条核对（§13） |
| 4 | D-WN-22.1 举例的脚本扩充是「校验 zh / en 两侧 `{nN}` 占位符集合一致」 | 扩到 14 条规则 | 超出举例范围，不冲突 |
| 5 | D-WN-20.4「en 值 = `en.mjs` 同键值逐字；`en.mjs` 没有的，当期补译并在实施记录登记」（`10-design-overview.md:416`） | 对 6 个底稿键不逐字（§4.6-A） | 底稿自身有缺陷时的例外，逐键登记 `EN_OVERRIDES`。D-WN-20 的理由句「P6 做 en 全量走查时可以按前缀对账」（`:421`）正是本节 §4.1 与 §11.2 做的事 |

### 11.2 与 11–14 号分期设计（en 文案对账）

读法：四份设计都是按「en 值 = `en.mjs` 同键逐字」写的（11 号 §2.1、12 号 §4、13 号 §4、14 号 §2.1 第 1 条），所以底稿的 6 处问题里，除 P5 已自己处理的占位符那一处，其余 5 处会被原样带进原生；它们各自补译的英文不在底稿里，需要单独过术语表。下表按**节号 + 键名**定位（四份稿读的是 2026-12-11 03:09–03:33 的版本，仍在修订；开工时按节号与键名重新核对。评审修订轮收尾（04:43–04:45）又复读了一遍，读到的版本是总览 v1.1、11 号 v1.1、12 号 v1.2、13 号 v1.1、14 号 v1.2：表 B-1 的九处按英文串或键名检索仍各自命中，表 B-2 的十行没有逐行重读）。**表 B-1 的 9 处以本设计为准**，P6 实施时逐条改并登记；若某期实施时先改了，P6 只做核对。

**表 B-1 冲突 9 处**

| # | 出处 | 11–14 号的写法 | 本设计依据 | 改法与落点 |
|---|------|----------------|------------|------------|
| B1 | 11 号 §2.3，`History.ActionOff`、`Activate.OffToast` 两行 | en 逐字照搬底稿：`Off`、`Deactivated; takes effect after restarting the session` | 术语 #5、#7；§4.6-A3、A4 | 改为 `Remove activation`、`Back to not activated; takes effect after restarting the session`。同表的 `Activate.OffFailed`（`off failed: {n1}`）**不用改**——命令名作主语，见 §4.6-A 后的保留清单 |
| B2 | 11 号 §2.3 `PageDetail.ReactivateBtn` 行（§7 的 R-6 请 P6 复审） | 自译 `Reactivate` | 术语 #6 | 改 `Re-activate`。R-6 其余 5 个无字典源键（`PageDetail.WindowTitle`、`PageDetail.LoadFailed`、`Ops.ReportTitle`、`Pipeline.StageTip`、`Common.RequestFailed`）过了 §3.2 的四条标点规则，不用改 |
| B3 | 11 号 §2.6 | 把栈列表连接符 `、` 与名称后的全角空格（U+3000）列为「照 Vue 写在代码里」的字面量 | §4 规则「代码里不许出现显示用的汉字或全角标点」；R9 | `、` 取 `Common.ListSeparator`，U+3000 取 `Common.WideSpace`。同节其余字面量（` · `、` → `、命令名、`business` `techstack`、`profile`、`REFUSED`、`?`、`=` 两侧空格）是 ASCII 或两种语言通用，照旧 |
| B4 | 14 号 §2.8 `AddWiz.ActivateNone` 行 | `no activation (skeleton only, left inactive)` | 术语 #5；§4.6-A5 | `no activation (skeleton only, not activated)` |
| B5 | 14 号 §2.5 `StackDetail.NoUsedByHint` 行 | `…in the activation area of a project's detail page.` | 术语 #29；§4.6-A6 | `…in the activation section of a project's detail page.` |
| B6 | 14 号 §2.1 第 6 条、§2.8 `AddWiz.Step2Body` 行、§2.11 第 3 条 | 串表值逐字保留「换行 + 8 空格」，显示前折叠成一个空格 | §4.6-A2；R10 | 串表值直接归一成单个空格（显示效果相同：Vue 的 `.muted` 没设 `white-space`，浏览器本来就折叠成一个空格），不做显示期折叠；en 结尾的 `deactivated` 同时改 `not activated` |
| B7 | 14 号 §2.9 `PageAdd.HeadDesc` 行与 §2.10 | `Connect an existing engine project repo to the workbench, …` | 术语 #35 | `Bring an existing engine project repo into the workbench, …`——与模式卡回底稿后的 `Add existing project` / `bring it into the workbench` 是同一套动词 |
| B8 | 14 号 §2.8 `AddWiz.ActivateCombo`、`AddWiz.Suggested`、`AddWiz.CatalogEmpty` 三行的注 | 注明 `{n2}` / `{n1}` 用 `、` 连接；`{n1}` 是 `：` 加失败短句 | R9 | 取 `Common.ListSeparator`、`Common.Colon` |
| B9 | 13 号 §4.3 `Domains.ChildTypeParens` 行 | en `({n1})`，左括号前没有空格；Vue 里这个括注紧跟在对象名后面（`components/DomainsSection.vue:477`） | §3.2 规则 P2；间距启发式 S1 | 改用 `Common.Paren`（en 左括号前一个空格），删掉这个重复键。同节的 `Domains.RibTip`、`Domains.RibTipNoDesc`、`Domains.ChildRelation` 已带空格，不动 |

**表 B-2 核对过、不需要改的（记录）**

| # | 出处 | 内容 |
|---|------|------|
| C1 | 14 号 §2.8 `AddWiz.SkeletonValue` 行、§2.11 第 1 条、§7 的 R-P5-7 | 已把底稿的 `{{name}}` 改成 `{n1}`，与 §4.6-A1 一致 |
| C2 | 14 号 §2.8 `AddWiz.NamePlaceholder`、`AddWiz.ImportTitle` 两行 | `e.g. demo-app`、`Import file`，与 §4.6 表 D 一致；`PageAdd.ModeBandLabel` 本设计改从 14 号的 `How to add` |
| C3 | 12 号 §4、13 号 §4.3、14 号 §2.10 的自写兜底句，连同 11 号 §2.3 的三句（表 B-1 第 2 行列的） | `Docs.LoadFailed`、`Docs.SaveFailed`、`Domains.LoadFailed`、`PageStacks.LoadFailed`、`StackDetail.LoadFailed`、`Wizard.CreateFailed`、`PageDetail.LoadFailed`、`Common.RequestFailed`，逐条过了 §3.2 的四条标点规则与术语表，无违规 |
| C4 | 13 号 §4.5 | 允许留在代码里的字面量 ` · `、` [`、`]`、空格，全是 ASCII，与 R9 不冲突 |
| C5 | 11 号 §2.4、12 号 §4、13 号 §4.2、14 号 §2.1 第 8 条 | 复用 `Common.*` 通用词并新增 `Common.Saved`、`Common.Edit`、`Common.RequestFailed`；与 §4.3 的 10 个新键零重名。P1 的 5 个零引用通用词因此不删（§4.4） |
| C6 | 11 号 §5.1、12 号 §8.1、13 号 §7、14 号 §5.2 | 各自往 `LoadResw` 的键白名单里追加键；P6 改成全量加载后追加作废（§8.1） |
| C7 | 11 号 §5.1、12 号 §8.1、13 号 §7.2、14 号 §5.3 | 断言编号：I–N、`P3-xx`、`Sxx`、`P5-x`；P6 用 `P6-x`，排在最后（§8.1） |
| C8 | 11 号 §2.4 | `PageList.EngineDown` 的键名前缀写成「P6 术语走查时再统一」——见 R-20，默认不改名 |
| C9 | 14 号 §5.6 与 §7 的 R-P5-15 | 「英文界面的自动化断言」列为不覆盖、交给人工项——由 P6 段补上（§8） |
| C10 | 11 号 §2.1、12 号 §4、13 号 §4、14 号 §2.1 第 1–5 条 | 搬运规则（zh/en 逐字、值首尾空格保留、占位符同义）与 D-WN-20.4 及 §4 的加码一致；本设计只在 §4.6-A 的 6 个底稿键上破例 |

**表 B-3 跨期事项（评审修订轮登记；不是 P6 的改动面）**

读法：下表两行是评审第 1、2 条意见的落点。本轮先按 03:09–03:33 的版本核对了「冲突是否存在」（第 3 列），再在本轮收尾（04:43–04:45）复读五份文档的评审修订稿，看「现在改到哪了」（第 4 列）。四份分期设计都还在修订，行号会漂，只按节号 + 决策号定位。

| # | 事项 | 评审指出时（属实） | 04:43–04:45 复读时的状态 | 对 P6 的影响与处置 |
|---|------|--------------------|--------------------------|---------------------|
| X1 | 「领域」锚点胶囊的串表键 | 属实。P2 设计 §2.2 的登记表给 `domains` 行写的标题键是「领域」、备注「P4（届时登记，键取 `gui.detail.navDomains`）」，§2.5 明说不搬这个 Vue 键；P4 设计 §3.1 却写该键「属 P2 的 `PageDetail.NavDomains`」，自己的串表增量里没有它；两份 `Resources.json` 检索 `NavDomains` 各 0 命中；缺键时 `GetStringIn` 原样返回键名（`Infrastructure/LocalizationService.cs:92`）；P4 的冒烟 S01–S18 没有胶囊断言 | **已定归属，三份都改了。** 总览 v1.1：登记表拆成「标题键 / 胶囊键」两个字段，胶囊文字取胶囊键（D-WN-14.2，`10-design-overview.md:196`），`PageDetail.NavDomains` 随领域分区由 P4 入表（D-WN-20.3，`:400`），冒烟要求「该键不在串表里时断言必须判失败，不得跳过」（D-WN-19.5，`:345`），风险表 R-15 记了这件事（`:498`）。P2 设计 v1.1：登记表的 `domains` 行两个键都填了，写明「归 P4 入表」，冒烟 I-4 的期望胶囊清单改成从串表自维护，§7 新增 R-19。P4 设计 v1.1：D-P4-13 把 `gui.detail.navDomains` 列进搬运的 42 键，§3.1 的登记行两个键都填，§4.1 的表末行是 `PageDetail.NavDomains` = 「领域」/ `Domains`，冒烟新增 S19、S20。P3 设计 v1.2 用 R-17 登记了这条冲突 | en 值与本文一致（`Domains`，§3.1 术语 #27）。本文补的四处（术语行、§8.2 的胶囊 en 断言、本行、R-23）保留，作为 P6 实施时的复核面：按 R-10 的要求，P6 开工时核对这个键确实在串表里、值逐字等于 `en.mjs:371` |
| X2 | 确认对话框「点对话框外的遮罩」 | 属实。评审指出时 P2 设计 §4.9 两种形态写「Esc / 点遮罩 = 取消」，真机清单第 33 条要求三种都关；P3 设计 D-P3-6 照此写；P5 设计 §4.3 写「点遮罩不关闭」；总览的 `ConfirmDialog` 契约只写了 Esc | **已统一为「Esc = 取消，点遮罩不关闭，登记为与 Vue 的差异」。** 总览 v1.1：D-WN-16 的 `ConfirmDialog` 行（`10-design-overview.md:251`）与 D-WN-17.8（`:289`「全应用的对话框都不做点遮罩关闭」），风险表 R-14（`:497`）。P2 设计 v1.1：§4.9 两种形态改为「点对话框外的遮罩不关闭」，真机清单第 33 条改成两种都关、新增第 33a 条；P3 设计 v1.2：D-P3-6 不再依赖点遮罩，G10 两种定稿都算通过；P5 设计 v1.2：立场不变 | 无。本文没有任何关于对话框遮罩的句面：P6 零新增对话框（D-P6-2），P6 段点到的对话框只有首启向导，断言的是点 `Finish` 后它从 UIA 树消失。**本文不改** |

### 11.3 上游文档与代码不符

有三处，请主会话决定是否修订原文（本文未改）：

| # | 文档句面 | 代码实况 |
|---|----------|----------|
| 1 | `00-roadmap.md:79`「P1 建立的 resw 机制上全量补 en 文案」 | 机制已是进程内 JSON 串表（`02-impl-pages.md:95` 起 §5；`Infrastructure/LocalizationService.cs:1-8`） |
| 2 | `00-roadmap.md:126`「net8.0 TFM 两代 SDK 均可构建」 | .NET SDK 8.0.428 编译不了现工程（§1.5）；`engine/gui-winui/README.md:44-55` 的构建段也没写 SDK 要求 |
| 3 | `engine/gui-winui/README.md:64-65` 把 CS9248 归因于「`CommunityToolkit.Mvvm` 8.4.0 的 Roslyn 分析器变体不生成 partial 属性实现——升 8.4.2 解决」 | 本轮用现工程（已是 8.4.2）在 SDK 8.0.428 上构建，仍然 9 个 CS8703 + 9 个 CS9248（`Temp/p6-design-scan/logs/outB-publish.log`）。决定性因素是**语言版本**：partial 属性是 C# 13 的特性，`EngineGuiWinUI.csproj:34` 写的是 `LangVersion=latest`，SDK 8 的 `latest` 只到 C# 12；换成 SDK 10 就能过 |

## 12. 风险与未决项

「需拍板」= 需要用户或主会话决定。默认值已定，被否决时按「回退成本」处理。

| # | 类别 | 内容 | 默认处置 / 回退成本 |
|---|------|------|---------------------|
| R-1 | **与总体设计的出入（属实；v1.2 已按主会话答复定稿）** | 发布流水线的落点与去向。v1.1 按 ask 的范围句取了「job 加进 `desktop-client.yml`、zip 进 `client-latest`」，与 D-WN-22.2 / D-WN-22.3 / R-7（`10-design-overview.md:464`、`:467`、`:490`）相反；评审指出后已向主会话升级，答复是按总览落。留给用户知悉的只有一件：ask 的范围句与路线总纲 §7 第 2 项（`00-roadmap.md:80`）的字面仍是那一案，而那一项的标题就是「发布切换」，总览已把它整体推迟 | 默认按总览：独立 workflow、只出 CI 产物（§7）。若用户要在本轮就把 zip 发进 `client-latest`，那等于提前做「发布切换」的一部分——须另行拍板并回写总览 D-WN-22.2，改动面照 §7.7；在此之前 `desktop-client.yml` 与任何 Release 都不动 |
| R-2 | 仅 §7.7 的 B 案存在（本轮不适用） | 是否给 `client-latest` 正文追加一行说明（`append_body`） | 本轮不碰任何 Release，无此问题。留给发布切换轮定；那一轮的默认值：追加，瑕疵是只重跑 `build-winui` 时会重复一行 |
| R-3 | 仅 §7.7 的 B 案存在（本轮不适用） | 是否给 `desktop-client.yml` 加顶层 `concurrency` | 本轮的 workflow 不加 `concurrency`：各次运行各出各的产物，没有共享的发布者（§7.2）。留给发布切换轮：`client-latest` 上先后有两个发布者时要靠 `needs` 串行（§7.7） |
| R-4 | **未实证** | 远端首跑。runner 镜像清单含所需组件，但没人在这套镜像上构建过本工程 | 推送后按 §9 B 组核对。若缺 MSIX 组件：补装，**不得**用 `-p:EnableMsixTooling=false`（产物缺 `EngineGuiWinUI.pri`，启动即崩，§1.5）。补装命令未验证 |
| R-5 | 需拍板 | 仓库根新增 `global.json`（SDK 精确钉 10.0.405） | 默认加（§7.4 四条理由）。代价：以后升级 SDK 必须同步改它，否则所有 `dotnet` 命令报找不到 SDK——这是有意为之。回退成本：删文件 |
| R-6 | 需拍板 | §4.2 改了 5 个 P1 已上屏的英文措辞（回底稿），§4.6-A 改了 6 个底稿键的 en（5 个是术语问题、1 个是占位符），§11 表 B-1 改了 11–14 号设计的 9 处 | 默认按审定表。用户若偏好 P1 的 `Connect an existing project` 等写法，逐条否决即可，回退成本是改值并在 `EN_OVERRIDES` 登记 |
| R-7 | 需拍板 | `Onboard.DoneToast`：Vue 在首启向导完成后弹「初始配置完成——随时可在设置页修改」，原生从未显示，P1 未登记 | 默认删键并在追平判定表登记差异。想对齐 Vue 的话：P2 已计划让列表页在 `Loaded` 里消费待显消息（11 号 §4.12「列表页消费待显消息」行；接力件是 `Infrastructure/Services.cs:14-24`），向导完成后只需一句 `Services.SetPendingNotice(S("Onboard.DoneToast"))`，成本约两行 |
| R-8 | 既有缺口（后端） | 流水线阶段标题恒中文（§5.3 第 6 点） | 已修（engine-gui-project-modules，W-1 修法 a）；修法见 §10 |
| R-9 | 既有差异 | `auto` 模式下服务端短句语言随环境、客户端随 Windows 显示语言（§5.3 第 3 点） | 不改。冒烟不得在 `auto` 下断言服务端短句语言 |
| R-10 | **对账基线的局限** | 11–14 号设计是在本稿撰写期间由并行会话落盘的，读到的是 03:09–03:33 的版本，四份都还在修订（本轮复核期间 P3、P4 的行号就各漂移过一次）；各期实施记录都还没落盘。§11 表 B 按节号 + 键名定位，但节号与键名本身仍可能变。本稿定稿前（03:54）按这些节号与键名把四份的最新稿又查了一遍，所引的锚点都还在、相关行的写法没变 | P6 实施开工时：读完 11–14 的定稿与各期实施记录，按表 B 的键名逐条重核，重跑 §4.7 脚本对当时的串表重新对账；冲突以本文术语表为准并登记 |
| R-11 | 前提 | `engine/gui-winui/` 与 `engine/design/engine-gui-winui-native/` 目前都未入库（`git status` 为未跟踪） | CI 看不到未入库的文件；首次远端实跑以「入库并推送」为前提 |
| R-12 | 未实测 | ① 「版本落后」夹具（11 号 §5.2 的引擎副本法）本轮没有复跑，P6-E1 依赖它；② P6-E2 要把「版本落后」与「被门禁拒绝」两个构造串起来，这条链没有人实测过；③ 英文系统下 `auto` 括注的 en 侧 | ①② P6 实施时先在隔离实例试通，不通则降为真机项 A15 并登记；③ 只有静态规则 R9 守（代码里不再有全角括号字面量） |
| R-13 | 规则耦合 | 校验脚本 v2 的 R5、R6 读 Vue 字典文件 | Tauri/Vue 退役那一轮必须同步处理这两个规则（固化快照或删除）；写进那一轮的清理清单 |
| R-14 | 文档勘误 | §11.3 的三条（roadmap 两处、`engine/gui-winui/README.md` 一处） | 请主会话决定是否修订 roadmap 与 README |
| R-15 | 冒烟设计约束 | en 模式下 UIA 树里有系统给的本地化名（本轮见到「弹出窗口」「垂直」），随运行冒烟的机器系统语言而变 | 泄漏扫描按「元素类型 + 系统 AutomationId」排除，不写死名单（§8.3）。换一台英文系统的机器跑冒烟时若出现新的系统名，按同样方式加进排除集 |
| R-16 | 冒烟时长 | P6 段比原驱动多起停壳三次（`home-en` 的启动与重启、P6-C 的重启），估计多 40–60 秒（估计值，未实测） | 可接受 |
| R-17 | 体积 | 每次运行出一件约 83 MiB 的 CI 产物，默认保留 90 天（本轮本机打的 zip 是 86,765,287 字节，§1.5） | 可接受：不进任何 Release，不计入发布体积，过期自动清理。D-WN-11 风险表的「发布体积仍偏大」一行（`00-decisions.md:245`）原样留给发布切换轮——那一轮 WinUI 包进了 Release 才会兑现 |
| R-18 | 检测盲区 | UIA 查不出视觉截断；提示（ToolTip）不入 UIA 树 | 前者靠越界断言 + A13；后者只有真机（A5） |
| R-19 | 未验证 | 带 BOM 的串表文件是否会让 `LocalizationService` 读流失败 | 规则 R13 是预防性的；P6 实施者若想坐实，可在临时副本里试一次并写进实施记录 |
| R-20 | 需拍板（11 号 §2.4 交接给 P6） | `PageList.EngineDown`：通用词「引擎不可用 / Engine unavailable」挂在 `PageList` 前缀下，P2 直接引用并写明「P6 术语走查时再统一」；P4 又为同一句另建了 `Domains.EngineDown`（13 号 §4.3） | 默认**不改键名**：两处上屏文案已是同一个值，键名不是用户可见文案，改名要动 P1 与 P4 的引用、收益为零。在追平判定表登记为「键名遗留」。要统一的话：建 `Common.EngineDown`、两处改引用；P6 把 `LoadResw` 改成全量加载后不涉及冒烟改动 |
| R-21 | 并行会话 | 端口 47790–47796 是各会话共用的区间，壳「探活→复用」会连到别人的服务（14 号 §7 的 R-P5-12 记到过一次隔离设置的 `lang` 被改掉的事故）；本轮取证也遇到 47791 被别的会话占用 | P6 段与任何手工隔离验证都先做实例归属核对（§8.1）；结束进程只按自己记下的 PID |
| R-22 | 需拍板 | P6 改的是 P2–P5 已经落地的 en 值（§11 表 B-1 的 9 处）与 5 个 P1 已上屏的英文措辞（§4.2）——都是在动「前面各期验收过」的文案 | 默认按本设计改。各期验收清单里的英文判据若与表 B-1 相抵触（如 14 号 §6 的 J 组），以表 B-1 为准，并在 P6 实施记录列出被改动的判据 |
| R-23 | 跨期事项（§11.2 表 B-3；评审第 1、2 条意见的落点） | 评审指出时：X1「领域」锚点胶囊的串表键在 11 号与 13 号之间没有归属，照那样落地，胶囊会裸露键名（中英都漏）；X2 确认对话框点遮罩的口径两边相反。本轮收尾复读（04:43–04:45），两件都已在各自的评审修订稿里改掉：X1 归 P4 入表（总览 D-WN-14.2 / D-WN-20.3、P2 设计 v1.1、P4 设计 v1.1），X2 统一为「Esc = 取消，点遮罩不关闭」（总览 D-WN-16 / D-WN-17.8） | 对 P6 无改动。X1：P6 开工时按 R-10 复核 `PageDetail.NavDomains` 在串表里、en 值是 `Domains`（§8.2 的胶囊断言与 v2 脚本都会报出不一致）。X2：定成哪一边 P6 都不改。五份文档仍在修订，本行写的是复读当时的状态 |
| R-24 | 已知取舍（主会话定；总览 D-WN-22.3 已同向） | 自动触发只认 `engine/gui-winui/**`，而发布闭包的七项真源都在它外面（`EngineGuiWinUI.csproj:75-81`）：只改引擎的提交不会自动出新 CI 产物，产物可能落后于仓库 | 拿 CI 产物做验收之前按 §7.6 第 4 点核对新鲜度，落后就手动触发（§9 的 B8、B9、B12）。真机验收期间本机用的仍是主会话发布到标准目录的那一份，不依赖 CI 产物。远端是否按设计触发**未实证**（R-4） |

## 13. 验证记录（本轮实读实跑；未运行项如实列出）

| 项 | 命令 / 动作 | 结果 |
|----|-------------|------|
| 必读材料 | Read：`engine/gui-winui/README.md`、`10-design-overview.md`、`00-roadmap.md`、`02-impl-pages.md`（全文含 §10–§11）、`00-decisions.md`（`:141-272`）、`.claude/skills/design/SKILL.md` | 已读。本仓无激活 profile（`.claude/settings.json` 的 ACTIVE_PROFILE 未读，按 ask「槽位按引擎仓实际路径落」处理） |
| 11–14 号分期设计 | Read 四份里与 en 有关的节（清单见文首「输入」行；读的是 03:09–03:33 的落盘稿，按节号 + 键名定位） | 已读节选；对账结论见 §11.2 |
| 原生工程 | Read：`Views/` 全部 14 个文件、`ViewModels/` 2 个、`Infrastructure/` 中 `EngineApi`、`LocalizationService`、`ServerHost`、`Services`、`SingleInstance`、`NativePickers`、`LaunchOptions`、`Program.cs`、`MainWindow.xaml(.cs)`、`App.xaml(.cs)`、两份串表、`EngineGuiWinUI.csproj`、`.gitignore`、`app.manifest`、`tools/check-res-keys.mjs`、`tools/smoke.ps1`、`tools/smoke-ui.ps1`、`tools/smoke-ui/Program.cs`、`tools/smoke-ui/SmokeUi.csproj` | 已读（`JobObject.cs`、`WindowIcon.cs` 未读全文） |
| Vue 与服务端 | Read：`lang/zh-CN.mjs`、`lang/en.mjs` 全文、`i18n.mjs`、`test/i18n.test.mjs`、`App.vue:1-163`、`views/` 的 `ListView` `AddView` `SettingsView` `AboutView`、`components/OnboardingModal.vue`、`server.js` 全文、`lib/engine.js`、`lib/registry.js`、`lib/pipeline.js:1-36` 与 `:84-108`、`engine/cli/lib/i18n.js`、`engine/cli/lib/lang/en.js:1-359`；对账 11–14 号时另读了 `components/WizardSteps.vue`、`ActivateSection.vue`、`ReportPanel.vue`、`DomainsSection.vue` 的相关行与 `styles.css` 的 `.muted` 规则 | 已读 |
| 双语键集（ask 点名的检查） | `node engine/gui-winui/tools/check-res-keys.mjs` | `串表键集一致: 142 键成对（zh-CN = en-US，无空值）`，exit 0 |
| 原生 ↔ Vue 对账 | 临时脚本 `diff-native-vue.mjs` | zh 同值可映射 129、原生独有 13；en 相同 119、不同 10；原生占位符 0 问题；原生 en 0 泄漏；缺键 0；死键 8 |
| 原生代码硬编码扫描 | 临时脚本 `scan-native-literals.mjs` | 61 处：上屏 13（5 个文件、12 行）、只进 `ServerHost.Log` 48；`.xaml` 0。复核末尾重跑，数字不变 |
| 术语与标点全表扫描 | 临时脚本 `term-scan.mjs`，对 `en.mjs` 全表 423 键、原生 en-US 142 键各跑一遍 | 底稿命中 6 键（`:29` `:85` `:149` `:150` `:295` `:302`，处置见 §4.6-A）；全角标点 0、间距启发式 0；原生 en-US 0 命中（CJK 只有白名单两键） |
| 底稿计数复核 | 临时脚本 `base-quality2.mjs` | en 带首尾空白 21 键、zh 8 键；en 含双引号 10 键；zh 与 en 全等的语言中性值 5 键；含「换行 + 缩进」1 键——与 §1.3 一致 |
| AutomationId 枚举 | 临时脚本 `list-automation-ids.mjs` | 显式 Id 55 个；本文断言引用的 Id 全部在列（`IntroText`、`BadgeText` 靠 `x:Name` 回退，见 §2） |
| 引用复核 | 临时脚本 `cite-check.mjs`：抽出本文全部带行号的引用并打印被引用行，逐条人工核对 | 定稿 485 条带行号的引用：逐条落到被引用行，没有一条指向不存在的文件或越界的行号（其中 28 条在文里省写了文件名——如表头的「`en.mjs` 行」——脚本按文档行上下文归位后全部存在）。据核对更正 18 处——笔误 1；计数与文件数 5；证据行号 3；句面与事实不符 9，其中三处是实质性的：`IntroText`、`BadgeText` 不必新增 AutomationId（§2）、版本落后夹具其实造得出（§8.4）、`gui.act.offFailed` 不必改（§4.6-A） |
| Vue 模板扫描 | 临时脚本 `scan-vue-hardcoded.mjs` | 含汉字 25 行；仅全角标点 30 行 |
| 底稿质量扫描 | 临时脚本 `base-quality.mjs` | 结果见 §1.3 |
| CI 等价 dry run（临时副本，干净检出形态） | `dotnet publish <csproj> -c Release -r win-x64 --self-contained true -o <out>`（SDK 10.0.405；本轮命令另带 `-nr:false -p:UseSharedCompilation=false`，见 §7.3 步骤 6） | exit 0，25 秒，0 警告 0 错误；583 文件 215 MB；清单与标准发布目录一致 |
| 同上（SDK 8.0.428，`global.json` 钉版） | 同一命令 | **exit 1，18 个错误**（`CS8703`、`CS9248`） |
| lock 文件 | `dotnet restore <csproj> --use-lock-file`；随后 `dotnet restore <csproj> --locked-mode`；`dotnet publish <csproj> --no-restore … --locked-mode` 的首次尝试 | 生成 `packages.lock.json`（6391 字节，version 1）；两 SDK 的锁定还原均 exit 0；`publish --locked-mode` 报 `MSB1001: 未知开关`（设计更正为显式还原） |
| lock 反向 | 改 `CommunityToolkit.Mvvm` 为 8.4.0 后 `--locked-mode`；还原后再跑 | 先 `NU1004` exit 1，后 exit 0 |
| `EnableMsixTooling=false` | 同一 publish 命令加 `-p:EnableMsixTooling=false`，再用其产物起隔离实例（端口 47793） | publish exit 0 但 582 文件、缺 `EngineGuiWinUI.pri`；实例启动即退出，exit `-1073741189`，日志 `Cannot locate resource from 'ms-appx:///MainWindow.xaml'.` |
| zip | PowerShell 调 `[System.IO.Compression.ZipFile]::CreateFromDirectory(…, Optimal, $false)` | 86,765,287 字节，583 条目，9 秒 |
| en 上屏取证 | 隔离实例（端口 47790，隔离 HOME，`lang=en`），UIA 读 `Name`；结束时按 PID `taskkill /F /T /PID` | 结果见 §1.2 |
| 夹具与服务端短句 | 隔离 `node engine/gui/server.js --port 47792`（隔离 HOME），`curl` 六个端点；结束时按 PID `taskkill /F /PID` | 结果见 §5.2、§5.3 |
| 外部事实 | WebFetch：`github.com/actions/setup-dotnet`、`github.com/softprops/action-gh-release`、`github.com/actions/upload-artifact`、`github.com/dorny/paths-filter` 的 README；MS Learn 的 global.json overview 与 dotnet restore command；GitHub Docs 的 Workflow syntax 与 Expressions；`actions/runner-images` 的 `Windows2025-Readme.md` | 句面见 §1.6。WebSearch 两次都被限流（返回的是无来源的概述），**未采信** |
| 收尾复核 | `Get-NetTCPConnection`、`Get-Process` | 47790–47799 无监听；无 `EngineGuiWinUI` 进程；本轮启动的 PID 64176、73560、63980、35704、67992 均已结束。期间 47791 曾被别的会话占用（PID 69600），未触碰 |
| **评审修订轮（v1.2）核对** | 重读 `10-design-overview.md` 的 `:194-199`、`:249-253`、`:325-327`、`:456-472`、`:487-498`，`00-decisions.md:228-236`，`00-roadmap.md:76-83`，`.github/workflows/desktop-client.yml` 全文（84 行），`EngineGuiWinUI.csproj:73-82`，`engine/gui/src/components/ConfirmDialog.vue:31`，`Infrastructure/LocalizationService.cs:85-95`，两份字典的四个胶囊键；检索：`NavDomains` 于 10–14 号与两份串表、原生工程里的 `Tapped` / `PointerPressed` / `LightDismiss` / `遮罩` / `空白`、本文里的 `遮罩` / `轻消失` / `LightDismiss` / `ConfirmDialog`、表 B-1 九处的英文串或键名在 04:45 版本的 11–14 号里是否仍在；`escalate` 一次（第 3 条意见） | 三条的结论见 §15。第 3 条属实，属须由运行方拍板的冲突，主会话答复：按总览口径定稿。第 1、2 条的检索结果：两份串表 0 命中；原生工程 11 行、含前三个词的 0 行；本文里那四个词只命中本轮新加的两行（表 B-3 的 X2、R-23），v1.1 原文零命中；表 B-1 九处仍各自命中（只按串检索，没有逐行重读那九处）。**本轮期间并行会话各自出了评审修订稿**（总览 v1.1、11 号 v1.1、12 号 v1.2、13 号 v1.1、14 号 v1.2），两件跨期事项都已改掉，见 §11.2 表 B-3 |
| 评审修订轮的文档自检（v1.2） | `cite-check.mjs` 第四遍；`table-check.mjs`；`gap-check.mjs`（标题前、表格前后的空行）；`leftover-scan.mjs`（`第三件`、`十步`、`needs: build`、`append_body`、`不回写`、`job 落点`、`两个 job`、`副作用已接受` 等）；`git status --porcelain`；`Get-NetTCPConnection`、`Get-Process` | **引用**：548 条带行号的引用，没有一条指向不存在的文件或越界的行。脚本报的 19 条（15 条「文件不存在」、4 条「越界」）都是 §1.3 表里的 en.mjs 行号被它归到了同一行里先前提到的另一个文件（临时脚本 `scan-vue-hardcoded.mjs`、`components/WizardSteps.vue`）；这些行号逐个核对都在 en.mjs 里，第 82、83 行所引的 15 个本轮重查过。与 v1.1 终稿相比少了 9 条假报，因为这一轮把 14 处容易归错文件的短写引用补成了全路径（§5.1、§7.1、§7.7、§11.1、§14、§15）。**表格**：52 个，列数全部一致。**空行**：标题前、表格前后 0 处缺失（补过两处）。**旧口径残留**：检索词只出现在 §7.7（B 案）、§1.6 的两条注、描述 v1.1 的句子和本行。**行尾**：LF、无 BOM、983 行。**仓库**：`git status --porcelain`（04:58）与开工时逐行一致——8 个别的会话的已修改文件、3 个未跟踪条目，本轮只改了本文；47790–47799 无监听，无 `EngineGuiWinUI` 进程。回填本行与 §15 末段之后没有再改别处 |
| **未运行（如实）** | 仓库内 `dotnet build`、`tools/smoke.ps1`、`tools/smoke-ui.ps1`、gui `npm test`、`vite build`、远端 CI、真实鼠标键盘复验、en 下的真机观感；11–14 号设计里的夹具构造（引擎副本法、被门禁拒绝法）本轮也没有复跑 | 本轮是设计轮、未改代码，故未跑。现状基线以 `02-impl-pages.md:209` 的记录为准（构建 0 警 0 错、smoke.ps1 14 项、smoke-ui 32 项、gui 46/46、vite build 过），**不是本轮复跑的结果**。dry run 只证明「干净副本能发布出与标准目录同清单的产物」，不替代门禁 |

P6 实施的门禁命令（承 D-WN-19.1，逐字）：

| 项 | 命令 |
|----|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build D:/Project/ai-project-engine/engine/gui-winui -c Release`（在仓库根执行，`global.json` 生效） |
| 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` |
| 元素级冒烟（含 P6 段） | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` |
| 过渡客户端零回归 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` 与 `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui run build"` |
| 双语串表（v2） | `node engine/gui-winui/tools/check-res-keys.mjs` |
| 零变更核对（P6 版） | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` —— 须零条目。与 D-WN-19.1 的清单（`10-design-overview.md:326`）相比只多列 `engine/gui/src`（P6 不改两份字典）；`.github/workflows/desktop-client.yml` 照原清单留着——v1.2 起 P6 对它零 diff（v1.1 曾把它排除在外） |
| CI 改动面核对（P6 版，提交前） | `git status --porcelain -- .github/workflows/build-winui.yml global.json engine/gui-winui/packages.lock.json` —— 恰三条、全为新增（`??`） |
| 本地等价步骤 | §7.3 步骤 4–8 在仓库根逐条执行，输出目录换到 `%LOCALAPPDATA%/Temp/` 下 |

## 14. 移交清单

1. **给 P6 实施者**：开工先读 §0、§3、§4.6–§4.7、§7、§8、§11.2、§12；再读 11–14 号的定稿与各期实施记录（R-10）；按 §11 表 B-1 的 9 处逐键核对当时的串表；先跑 v2 校验脚本把当时串表的对账结果打出来，再动串表。实施记录按 D-WN-21.5 的十节写，编号由主会话排定；第 5 节「串表增量表」须包含 §4.2、§4.3、§4.4、§4.6-A 的逐条落地证据，第 6 节须包含 §8.5 的四组反向验证记录。
2. **给主会话**：(a) 知悉并复核：评审第 3 条属实，已升级并按答复（总览口径）定稿为独立 workflow、只出 CI 产物（§7）；§7.1 第 2 条是答复的转述，总览的 R-7（`10-design-overview.md:490`）与 D-WN-22.2 / 22.3 的「修订 3」注明是从它读到的——转述若有误请指出，备选做法完整保留在 §7.7；ask 的范围句与 `00-roadmap.md:80` 的字面与定稿相反，roadmap 原文改不改由主会话定；(b) §11.3 的三条原文修订（roadmap 两处、README 一处）；(c) §10 的后端变更候选；(d) R-5、R-7、R-20、R-24 四个默认值如需改请尽早告知；(e) §11.2 表 B-1 的 9 处冲突若想在对应期实施时就改掉（而不是等 P6），需要回写 11–14 号设计——P5 的两处（`AddWiz.Step2Body` 的处理方式、`PageAdd.HeadDesc`）越早回写越省事；(f) `engine/INDEX.md` 的条目追加（它有别的会话的未提交改动，本轮未碰）。评审第 1、2 条不向主会话提新请求：两件的落点与现状见 §11.2 表 B-3，P6 只在开工时复核。
3. **给 README 维护者**（P6 实施时一并同步 `engine/gui-winui/README.md`）：构建段（`:44-55`）的 SDK 要求与 `global.json`；`engine/gui-winui/README.md:36` 的校验脚本描述改为 v2 一句话；`engine/gui-winui/README.md:57-61` 的元素冒烟断言面追加 P6 段；新增「CI 构建」小节（workflow 名 `build-winui`、产物名与下载位置、它不发布任何 Release、lock 更新方法、不得用 `EnableMsixTooling=false`）；顺手勘误两处过时句面——`EngineGuiWinUI.csproj:4` 头注里的「MRT Core resw」，以及 `engine/gui-winui/README.md:64-65` 对 CS9248 的归因（§11.3 第 3 条）。
4. **给用户**（发布切换决策输入，承 D-WN-22.5，`10-design-overview.md:469`）：§9 的 A 组与 B 组全过之后，再结合各期追平判定表决定是否进入「发布切换轮」。那一轮连在一起的三件——WinUI 的 zip 进 `client-latest`、WinUI 升为主产物、Tauri 退役——与各自的改动面见 §7.7，届时需用户拍板。本轮设计不替用户做这个决定；本轮的 CI 产物只是预演，Releases 页上现在有什么，改完还是什么（§7.5）。

## 15. 修订记录（评审修订轮，v1.2）

评审对六份设计提出三条「必须在实施前解决」的问题。逐条核对本文件的结果如下。「核对」一列写的都是本轮（2026-12-11）实读或实跑的；11–14 号与总览只按节号 + 决策号定位。本轮期间并行会话各自出了评审修订稿，所以第 1、2 条各记两个时点：评审指出时的状态，与本轮收尾复读时的状态。

| # | 评审意见 | 核对 | 对本文件的结论与处置 |
|---|----------|------|---------------------|
| 1 | 【P2/P3 对 P5：确认对话框点遮罩，两边要求相反】 | 评审指出时**属实**：P2 设计 §4.9 的两种形态写「Esc / 点遮罩 = 取消」，它的真机清单第 33 条要求三种都关；P3 设计 D-P3-6 照此写；P5 设计 §4.3 写「点遮罩不关闭」；总览 D-WN-16 的 `ConfirmDialog` 行当时只写了 Esc。「点遮罩即关」是 Vue 自己接的（`engine/gui/src/components/ConfirmDialog.vue:31` 的 `@click.self`）；原生工程里检索 `Tapped` / `PointerPressed` / `LightDismiss` / `遮罩` / `空白`（`*.xaml`、`*.cs`，剔除 bin/obj）得 11 行，含前三个词的 0 行。ContentDialog 1.8 没有轻消失、issue 2122 仍 OPEN 这两条本轮**没有复核**，本文不引作自己的证据。收尾复读（04:43）：已统一为「Esc = 取消，点遮罩不关闭」（总览 D-WN-16 / D-WN-17.8，P2 设计 v1.1；P3 设计 v1.2 不再依赖点遮罩） | **属实，但与本文无关；本文不改。** 本文里检索 `遮罩` / `轻消失` / `LightDismiss` / `ConfirmDialog`，v1.1 原文零命中——P6 零新增对话框（D-P6-2），P6 段点到的对话框只有首启向导，断言的是点 `Finish` 后它从 UIA 树消失。登记在 §11.2 表 B-3 的 X2 与 §12 的 R-23；定成哪一边 P6 都不用改 |
| 2 | 【P2 对 P4：「领域」锚点胶囊的串表键与登记行】 | 评审指出时**属实**：`NavDomains` / `navDomains` 在 10–14 号里只命中 P2 设计 §2.2 登记表的 `domains` 行（「P4 届时登记，键取 `gui.detail.navDomains`」）、它的 §2.5（明说不搬）与 P4 设计 §3.1（写「属 P2 的 `PageDetail.NavDomains`」）；两份 `Resources.json` 各 0 命中；缺键时 `GetStringIn` 原样返回键名（`engine/gui-winui/Infrastructure/LocalizationService.cs:92`）；P4 的冒烟 S01–S18 共 18 行，没有一行提到胶囊、锚点或 `DetailNavPills`。底稿 `gui.detail.navDomains` 是「领域」/ `Domains`（`engine/gui/src/lang/zh-CN.mjs:371`、`engine/gui/src/lang/en.mjs:371`）。收尾复读（04:43–04:45）：已定归 P4 入表（总览 D-WN-14.2 / D-WN-20.3，P2 设计 v1.1，P4 设计 v1.1 的 D-P4-13、§3.1、§4.1 表末行、冒烟 S19 / S20） | **属实——对本文是 en 走查的漏项，已补。** v1.1 的 §3.1 与 §11.2 都没有这个键，照 v1.1 实施会漏掉这枚胶囊的 en 结论。补了四处：§3.1 术语 #27 增列胶囊（短标签 `Domains`，不是分区标题 `Domain view`）；§8.2「P2–P5 页面」段增补四枚胶囊的 en 断言，期望值按登记行的胶囊键从串表取；§11.2 表 B-3 的 X1；§12 的 R-23。键归谁定义不在 P6，P6 只在开工时复核 |
| 3 | 【P6 对总览：发布流水线落点与 client-latest 的资产构成，两份设计指令相反】 | **属实。** v1.1 的 D-P6-9 / D-P6-11、§7、§11.1 第 1 行与 R-1 写的是「job 加进 `desktop-client.yml`、zip 以第三件资产进 `client-latest`」；总览 D-WN-22.2（`10-design-overview.md:464`）写「`client-latest` 的资产构成不变」并把它列在本轮明确不做之内，D-WN-22.3（`:467`）写「新增一个独立的 workflow 文件，不改 `.github/workflows/desktop-client.yml`」，R-7（`10-design-overview.md:490`）默认只做 CI 产物，零变更清单（`10-design-overview.md:326`）把该 yml 列入。v1.1 的依据有两条，都站不住：ask 的范围句与 `00-roadmap.md:80` 的字面相同，而那一项的标题就是「发布切换」；D-WN-10.2（`00-decisions.md:232`）的原文是四步方案「继续挂 WARN 待办…随发布切换实施」，v1.1 把它当成了本轮的许可 | **属实。已修订。** 两边指令相反、取哪边只有运行方能定，本轮调用 `escalate`；主会话答复：**按总览口径定稿**——`client-latest` 是现行发布客户端所在的 Release，把尚未验收的 WinUI 包发进去或改 `desktop-client.yml` 都属「动主产物」，不在本轮。处置：§7 整节重写（独立 workflow `.github/workflows/build-winui.yml`、九步、只出 CI 产物；§7.6 写明用户怎么拿到产物与保留期、真机验收期间本机仍用主会话发布的标准目录产物；§7.7 把 B 案留作发布切换轮的备选并注明届时需用户拍板）；随之改 §0 的 D-P6-1 / D-P6-9 / D-P6-11 / D-P6-12、§1.6 的两条注、§9 的 B 组（重写为 12 条）、§11.1 第 1–3 行、§12 的 R-1 / R-2 / R-3 / R-17 与新增 R-24、§13 的两条核对、§14 的第 2–4 项。**没有做的**：远端 CI 仍无法实跑（不 commit、不 push），Actions 页的下载形态本轮没有实际验证 |

本轮对 §2–§6 只动了三处引用写法（§5.1 三行把短写补成 `server.js:…`），没有改任何结论；另外把 14 处容易让读者归错文件的短写引用补成全路径，补了两处表格后缺的空行（§13）。表 B-1 的九处 en 冲突在 04:45 的版本里按串检索仍各自存在（§13），没有逐行重读。
