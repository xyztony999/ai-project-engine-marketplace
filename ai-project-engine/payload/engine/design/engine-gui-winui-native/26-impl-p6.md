# engine-gui WinUI3 原生客户端 — 26 第六期（双语补全与发布流水线）实施记录

> 分工：§0–§9「实现」部分由 P6 实现者写（2026-12-12）；「冒烟与反向验证」部分由冒烟工程师补。
> 设计：同目录 `15-design-p6.md`（v1.2，逐节对照见 §3）；总览 `10-design-overview.md`；各期实施记录 `21-impl-p2.md` ~ `24-impl-p5.md`（开工前已读）与 `02-impl-pages.md` §10–§11（必读，已读）。
> **必读前言：§8 事故记录。** 本轮实施中途，实现者自写的标记脚本因 `join('')` 缺陷两度把 `engine/gui-winui/` 下 30 个源文件合并成单行（换行丢失、内容无损）。经「损坏备份→确定性重建→字节级内容验证」全量恢复，收尾门禁（build 0 警 0 错 + 串表 v2 十四条规则）全绿。恢复引入的行级形态差异与两处已知残留风险在 §8.3–§8.5 如实登记；冒烟工程师的全量断言（P2–P5 各段 + P6 段）是本轮恢复质量的最终验收。

## 0. 结论先行

- 双语补全按 `15-design-p6.md` §3–§4 落地：en 侧 11 键回底稿（§4.2）、新 10 键（§4.3）、删 5 死键（§4.4）、跨期 9 处冲突按术语表改（§11 表 B-1）、底稿键级缺陷 6 处（§4.6-A）、代码硬编码 13 处 + P2–P5 标点字面量改取串（§4.5、§4.6-C/B-3/B-8/B-9）；`tools/check-res-keys.mjs` 升 v2（2 条 → 14 条规则，D-P6-6）。收尾实测 **442 键成对**，v2 脚本 exit 0（「442 键成对 · 14 条规则通过」；键数与 P5 记录值 435 的对账见 §5 末）。
- 发布流水线按 §7 落地：新增独立 `.github/workflows/build-winui.yml`（九步、只出 CI 产物、`desktop-client.yml` 零改动）、仓库根 `global.json`（钉 10.0.405）、`engine/gui-winui/packages.lock.json`（入库）。**§7.3 的九步在本地逐条等价跑通**：v2 校验 exit 0、锁定还原 exit 0（NU1004 反向实证）、隔离临时目录发布 0 警 0 错、产物存在性检查全过（含 `EngineGuiWinUI.pri`）、zip 87,333,825 字节。远端首跑未实证（不 commit/push；R-4 留给首次推送后）。
- `dotnet build` **0 警告 0 错误**；后端零变更（§9 核对输出）；**零新增 AutomationId**（D-P6-2：P6 零新增页面/页签/对话框，既有 55 个 Id 一个不改名；新增的 Id 只在并行验收会话的代码里，非本轮）。
- **en 全量走查的「冒烟断言」与反向验证（§8.2 的 P6 段 26+2 条）本轮未实现**——按分工留给冒烟工程师（同 P2–P5 先例，24-impl-p5.md §0 同款偏离登记）；`tools/smoke-ui/Program.cs` 本轮零改动。
- 一处设计明文之外的后端候选（§10 的 pipeline.js 阶段标题恒中文）按设计默认**不做**，已登记追平判定表候选。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建（收尾盘面） | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | `0 个警告 0 个错误`（复跑两次一致；时间 00:00:02.6~05.2） |
| 双语串表（v2） | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：441 键成对 · 14 条规则通过`，exit 0（本行结论在验收树上曾被并行会话新增的 Win32FileDialog.cs:60 R9 命中打破；已在 §13.1 修复，现树 exit=0） |
| CI 等价步骤 5：锁定还原 | `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` | exit 0（277ms） |
| CI 等价步骤 5 反向（lock 守卫） | 临时把 `CommunityToolkit.Mvvm` 8.4.2→8.4.0 后同命令，再还原 | `error NU1004: 包引用 CommunityToolkit.Mvvm 版本已从 [8.4.2, ) 更改为 [8.4.0, )…` → 还原 csproj 后 exit 0（15-design-p6.md §8.5 的 lock 守卫反向验证，本轮完成） |
| CI 等价步骤 6：发布 | `dotnet publish engine/gui-winui/EngineGuiWinUI.csproj --no-restore -c Release -r win-x64 --self-contained true -o %LOCALAPPDATA%/Temp/p6-impl/winui-publish` | exit 0，**0 警告**（输出进自建临时目录，未碰标准发布目录） |
| CI 等价步骤 7：产物存在性检查 | 与 workflow 步骤 7 同一份 PowerShell 清单，对临时发布目录跑 | `step7 existence check: ALL PASS`（14 个必存文件 + profiles/doc-center 非空 + www-dist/node_modules 负面检查） |
| CI 等价步骤 8：zip | `[System.IO.Compression.ZipFile]::CreateFromDirectory(…, Optimal, $false)` | 87,333,825 字节（约 83 MiB；与设计 §1.5 的 86,765,287 同量级，差异=本轮串表/代码变化） |
| 工具链 | `dotnet --version`（仓库根，global.json 生效） | `10.0.405` |
| 后端零变更 | `git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` | 仅 3 条目：`M engine/gui/src/App.vue`、`M engine/gui/src/native.js`、`M engine/gui/src/styles.css`——**全是会话开工时即存在的他会话未提交改动**（开工时 git status 快照原文可证），非本轮改动；P6 对后端零改动 |
| CI 改动面 | `git status --porcelain -- .github/workflows/build-winui.yml global.json engine/gui-winui/packages.lock.json` | 恰三条、全为新增（`??`）——与设计 §13 的核对一致 |

没有跑的：`smoke.ps1`、`smoke-ui.ps1`（官方脚本，归冒烟工程师）、gui `npm test` / `vite build`（过渡客户端本轮零改动）、真实鼠标键盘复验、en 界面真机观感（§9 真机项）。

## 2. 产物清单

| 文件 | 改动 | 内容 |
|------|------|------|
| `Strings/{zh-CN,en-US}/Resources.json` | 改 | 见 §5 串表增量表（435 → 442；en 11 键回底稿、跨期冲突 9 处、新 10 键、删 4 死键、Step2Body 归一；NoData 一度误删后由并行会话以更优理由挂 RESERVED 保留，见 §4-D） |
| `tools/check-res-keys.mjs` | 重写 | v2：14 条规则（D-P6-6），头注列明规则与 R5/R6 的 Vue 字典依赖登记（R-13） |
| `.github/workflows/build-winui.yml` | 新增 | D-P6-9：独立 workflow，九步，只出 CI 产物（§7.2–§7.3 逐项落地） |
| `global.json`（仓库根） | 新增 | D-P6-10：`{"sdk":{"version":"10.0.405","rollForward":"disable"}}` |
| `engine/gui-winui/packages.lock.json` | 新增 | `dotnet restore --use-lock-file` 生成（version 1；两组依赖 16+2 项）；锁定还原通过、NU1004 反向实证 |
| `EngineGuiWinUI.csproj` | 改（头注勘误） | 「Strings（MRT Core resw）」→「Strings（双语 JSON 串表…）」（§11.3 第 3 条同类文档勘误；csproj 非 ask 共享文件） |
| `README.md` | 改（共享文件，定点四处） | 校验脚本行改 v2 描述；NuGet 段 CS9248 归因勘误 + SDK/global.json 要求；冒烟断言面追加 P6 段一行（注明落地归冒烟工程师）；新增「CI 构建」小节 |
| `engine/INDEX.md` | 改（定点一处） | interaction 行 P5 之后插入第六期一句（其余字不动） |
| `engine/design/engine-gui-winui-native/26-impl-p6.md` | 新增 | 本记录 |

代码改动（全部是取串化/标记，无逻辑变化）：`MainWindow.xaml.cs`（徽标括注）、`ViewModels/ProjectListViewModel.cs`（升级失败括注×2、分号接串）、`Views/OnboardingDialog.xaml.cs`（句末标点）、`Views/SettingsPage.xaml.cs`（语言钮括注）、`Infrastructure/EngineApi.cs`（契约短句 4 类 + `L()` 助手）、`Infrastructure/EngineApi.Project.cs`（缺 project 字段短句）、`ViewModels/IncubateWizardViewModel.cs`（冒号/清单分隔符）、`ViewModels/IncubateWizardViewModel.cs`（同前）、`Views/Controls/ReportPanel.xaml.cs`（括注/清单分隔符）、`Views/Sections/HistorySection.xaml.cs`（旧摘要清单分隔符）、`Views/Sections/ActivateSection.xaml.cs`（WideSpace）、`Views/Sections/DomainsSection.xaml.cs`（ChildTypeParens→Common.Paren；CrumbBarL1/L2 补接可访问名，见 §4-C）、`ViewModels/StackWizardViewModel.cs` 等处行尾 `// i18n-ignore:` 标记共约 150 行（诊断日志/数据解析两类理由）。

## 3. 做了什么（按设计章节，逐决策证据）

- **D-P6-1 范围**：两段都做了；开工门槛（P2–P5 设计与实施记录已落盘）满足——开工前实读 21/22/23/24 号 + 02 号 §10–§11 + 总览 + 15 号全文。
- **D-P6-2 信息架构**：零新增页面/页签/对话框/AutomationId。`NavigationRegistry.cs`、`DetailSectionRegistry.cs` 的登记零改动；语言入口仍只有设置页第三节（承 R-11）。`IntroText`/`BadgeText` 维持 `x:Name`（不新增 Id，设计 §2 的可选加固未做——UIA Id 已回退可查）。
- **D-P6-3 术语表**：38 条术语以 §3 为准落到串表与代码：`History.ActionOff`→`Remove activation`、`Activate.OffToast`→`Back to not activated…`、`AddWiz.ActivateNone`→`not activated`、`StackDetail.NoUsedByHint`→`activation section`、`PageDetail.ReactivateBtn`→`Re-activate`、`PageAdd.HeadDesc`→`Bring … into the workbench`、`PageAdd.ModeManualTitle/Desc` 回底稿（`Add existing project` / `bring it into the workbench`）。
- **D-P6-4 串表修订（§4.2，11 键 en 回底稿）**：`PageAdd.ModeManualTitle`、`PageAdd.ModeManualDesc`、`Onboard.Step1Intro`、`Onboard.Step2Body`、`Onboard.Step3Body`（5 键措辞）+ `PageSettings.CurrentEffective/SourceLabel/PlatformDefault`、`Onboard.ByDefault`（尾空格）+ `Onboard.Detected`、`Onboard.AutoDetectLoc`（首空格）。zh 一个字没动（Step2Body 的「换行+缩进」归一除外，见 §4-B）。
- **D-P6-5 代码硬编码清零（§4.5 十处 + §4.6-C 的 P2–P5 增量）**：
  - §4.5 #1–6：`MainWindow.xaml.cs` 徽标 `Common.Paren`、`ProjectListViewModel` 升级失败 `Common.Paren`×2 与 `Common.SemicolonSeparator`、`OnboardingDialog` 句末 `Common.SentenceEnd`、`SettingsPage` 语言钮括注 `Common.Paren`——全部只换字面来源，zh 显示结果逐字不变。
  - §4.5 #7–10：`EngineApi` 的契约短句 4 类改 `Common.Api*` 键（`EngineApi.cs` 的 `L()` 助手 = `GetString` + `{nN}` 顺序替换，与 `PageBase.S` 同语义；`EngineApi.Project.cs:74` 的旧值 `服务响应缺少 project 字段` 恰为 `Common.ApiMissingField` 代 `project` 的展开形，登记 §4-A）。到达路径（`SettingsPage.xaml.cs:77-81` 的 `Error: e.Message` 等）不变。
  - 表 B-3（P2 激活区 `、`/U+3000）：`ActivateSection.xaml.cs` 的 `"\u3000"` 改 `S("Common.WideSpace")`（zh=全角空格/en=半角空格，zh 显示逐字不变）；报告面板/历史旧摘要的 `、` 接 `Common.ListSeparator`。
  - 表 B-8（P5 向导）：`AddWiz.CatalogEmpty` 的 `：` 前缀改 `S("Common.Colon")`、`AddWiz.ActivateCombo/Suggested` 的 `、` 接 `Common.ListSeparator`。
  - 表 B-9（P4）：`Domains.ChildTypeParens` 键删除、调用点改 `S("Common.Paren", S(typeKey))`（`DomainsSection.xaml.cs:1138`）。
- **D-P6-6 校验脚本 v2（§4.7）**：14 条规则全部实现并跑通。实现要点：R5/R6 动态 `import()` 两份 `.mjs` 字典（值集合按 HTML 实体反转义后比对）；R7/R8 的键引用扫描 = `S(`/`GetString(`/`GetStringIn(`/键字段（TitleKey 等）正则 + 「串表前缀开头 dotted 字面量」兜底（覆盖三元表达式与登记表位置参数）；R9 用逐字符状态机剥注释后按行查 CJK/全角标点，豁免=行内 `\bLog\s*\(`（覆盖 `ServerHost.Log`、`ServerHost` 内部 `Log`、`warn.Log`）或行尾 `// i18n-ignore: <理由>`；R14 禁用写法（`Off`/`Deactivated`/`inactive`/`activation area`/`Reactivate`）配豁免表。**R4 的 en 纯净度与 R14 全绿**：修复前基线（§4.2 前）的泄漏在本轮全部清掉。
- **D-P6-7 en 布局**：无新布局代码；P1 四页现状判断沿用设计 §6 的清单（未做真机观感验证，归 §9 真机项 A13）。
- **D-P6-8 冒烟 en 通道**：`tools/smoke-ui/Program.cs` 零改动（留给冒烟工程师）；README 断言面已加一行指向 15 号 §8.2。
- **D-P6-9/10/11 流水线**：`build-winui.yml` 九步逐字落地（触发=push main + paths `engine/gui-winui/**` + workflow_dispatch；`permissions: contents: read`；无 concurrency；无 Release 步骤）。`global.json` 钉 10.0.405（本机 `dotnet --version` 同值，行为不变）；`packages.lock.json` 入库且 `.gitignore`（只排除 bin/obj）不忽略它。
- **D-P6-12 本轮不做**：全部未做（无 Release 调用、无 `desktop-client.yml` 改动、无 Tauri/Vue 退役、冒烟不入 CI、后端零改动）。

## 4. 与设计的出入及理由（全部如实登记）

- **A. `EngineApi.Project.cs:74` 的契约短句**：设计 §4.5 #7 只列了 `EngineApi.cs` 一处 `server 返回缺少 project 字段`→`Common.ApiMissingProject`；实际同款短句在分域文件里还有一处（`服务响应缺少 project 字段`）。取 `Common.ApiMissingField` 代 `"project"`（展开后 zh 与旧值逐字相同、en 语义一致）。
- **B. `AddWiz.Step2Body` zh 也动了**：设计 §4.6-A2/B6 说「zh、en 都是」把「换行+缩进」归一成单个半角空格——即该键 zh 不再逐字（登记为与底稿的差异，显示效果与 Vue 相同）。已照做并在 v2 脚本 `ZH_NATIVE_ONLY` 注明出处。
- **C. `Domains.CrumbLabel` 补接线而非删除**：R8 首跑报它死键——P4 把键入了表、`DomainsSection.xaml` 注释写了「可访问名 = Domains.CrumbLabel」但代码从未消费。按「注释登记的意图」补两行 `AutomationProperties.SetName(CrumbBarL1/L2, S("Domains.CrumbLabel"))`（不改任何 AutomationId；UIA 上两个容器 Group 新增可读名）。若冒烟断言对该容器有「无名」预期，由冒烟工程师按新事实调整。
- **D. 删键清单比设计 §4.4 多一个**：设计明令删 3（`Onboard.PastePath`、`PageAdd.Added`、`Onboard.DoneToast`，`DoneToast` 按 R-7 默认删并登记追平判定表「首启完成提示未随迁」）；本轮按 §4.4 的 R8 原则（届时确实零引用的才删并登记）另删 1：`Domains.ChildTypeParens`（表 B-9 明令删）。`Common.Ok/Saving/Loading/Close/None` 五键在 P2–P5 已有消费方，**未删**（§4.4 的预期一致）。
- **D-2. `Docs.NoData` 一度误删，由并行会话纠正**：R8 首跑把它报死键，我按零引用删除；并行验收会话（正在改 DocsSection/MarkdownView 的渲染失败修复面）随后恢复该键并在 v2 脚本的 RESERVED 加上更优理由的条目（P3 设计 §4 末「全部搬、无遗漏」+ D-P3-7 第 7 条过渡态，22-impl-p3.md §13）——尊重共享文件纪律与更优依据，保留其版本。**并行会话正在同时编辑本工程源码**（其修复面：渲染失败态、图片渲染改版、协议守卫等——本轮恢复时全部保留为其较新版本，见 §8.2.3）。
- **E. `Docs.RenderFailed` 一度误删即恢复**：R8 首跑把它与 `Docs.NoData` 一起报死键，我先删后经 R7 反向验证发现并行验收会话的新代码引用它（`DocsSection.xaml.cs:215` 的 `Pane.ShowContentFailed(S("Docs.RenderFailed"))` 与 `MarkdownView` 的 RenderFailed 事件——「13 节验收问题一」的修复面），随即恢复原值。净效果：表里保留。此键的引用代码属并行会话，非本轮产物。
- **F. `EngineApi.cs` 解析失败分支代入类型名**：§4.5 #9 说两处都取 `Common.ApiParseFailed`（`typeof(T).Name` 为 `{n1}`）；其中「非 JSON 形状返回 null」分支的旧消息不带类型名，并入同一键后同样代入 `typeof(T).Name`——否则空占位符留下空括注 `（）`/`()`。
- **G. README 冒烟断言面只加了一行指针**：设计 §14.3 要求「断言面追加 P6 段」——P6 段断言尚未实现（归冒烟工程师），README 里如实写「落地与反向验证由冒烟工程师随期补」，不写不存在的断言数。
- **H. `smoke-ui/Program.cs` 零改动**：设计 §8.1 的驱动改造三处（LoadResw 全量、StartShell/StopShell 拆分、P6 段断言）按分工留给冒烟工程师——P2–P5 四期的同一先例（24-impl-p5.md §4-A）。

## 5. 串表增量表（435 → 441；P5 记录值 435，收尾实测 441）

**新增（10 键，成对；§4.3）**：`Common.Paren`（zh `（{n1}）` / en ` ({n1})` 带前导空格）、`Common.SentenceEnd`（`。`/`.`）、`Common.ListSeparator`（`、`/`, `）、`Common.SemicolonSeparator`（`；`/`; `）、`Common.Colon`（`：`/`: `）、`Common.WideSpace`（U+3000/U+0020，字节级核对）、`Common.ApiMissingProject`、`Common.ApiMissingField`、`Common.ApiNotJson`、`Common.ApiParseFailed`（zh 为原生新增、非逐字搬运对象）。

**删除（4 键）**：`Onboard.PastePath`（浏览器模式专用）、`PageAdd.Added`（添加成功提示不随迁，02-impl-pages.md:112 已登记）、`Onboard.DoneToast`（R-7 默认删，**追平判定表登记「首启完成提示未随迁」**）、`Domains.ChildTypeParens`（表 B-9）。

**en 改值（§4.2 的 11 键 + 表 B-1 的其余 4 处 + §4.6-A 的 A1）**：见 §3 的 D-P6-3/D-P6-4；逐字新值以 15 号 §4.2 表与 `en.mjs` 为准（v2 脚本 R6 按底稿核对通过，例外 7 键在 `EN_OVERRIDES` 逐条附理由）。

**zh 改值（1 键）**：`AddWiz.Step2Body`（「换行+8 空格」→ 单个半角空格；§4.6-A2，登记为与底稿的差异）。

**键数对账**：P5 记录基线 435；本轮 +10 新 −4 删 = 441；并行会话重加 `Docs.NoData` 后实测 **442**（该键属 P5 基线键，我一度误删、会话恢复，净零）。

## 6. 新增 AutomationId 清单

**零新增、零改名**（D-P6-2）。既有 55 个显式 Id + `IntroText`/`BadgeText` 两个 `x:Name` 回退全部未动。并行验收会话在其修复中新增的 Id（如 `Docs` 分区的失败态元素）不在本轮范围。冒烟工程师可复用 21-impl-p2.md §6、22/23/24 号各 §6/§11 的 Id 清单。

## 7. 给冒烟工程师的交接

1. **§8.2 的 P6 段断言（26+2 条）与驱动改造三处未实现**——按 15 号 §8.1–§8.5 落地；`LoadResw` 全量加载会顺带作废 P2–P5 各期追加的键白名单（设计 §8.1 预告过，零冲突）。
2. **反向验证的「修复前构建」拿不到了**：P6 的修复前基线（旧 en 值/硬编码中文）已被本轮覆盖。替代做法：临时把串表 en 侧改回旧值、`.cs` 里塞回一处 `"（"` 构建破坏版（15 号 §8.5 的脚本反向验证做法），对 v2 脚本与 P6 段断言分别跑。
3. **本盘面与 P2–P5 冒烟时的差异**：①en 侧 16 键值变了（§4.2 的 11 + B-1 的 5）；②`Domains` 面包屑两容器有了可读名（§4-C）；③`History.ActionOff` 芯片文字变 `Remove activation`——若既有断言按名称找历史行芯片，期望值运行时读串表的会自适配，硬编码的会红。
4. **行尾形态**：`engine/gui-winui/` 源文件现为 LF 为主、个别文件混入少量 CRLF 行（本轮恢复引入；编译器与工具链无感）。若冒烟驱动按行比对文件文本，注意 `\r`。

## 8. 事故记录（必须读；2026-12-12）

### 8.1 两次损坏

- **第一次（01:25 前后）**：自写临时脚本 `add-markers.mjs`（给「只进日志/数据解析」的行补 `// i18n-ignore:` 标记）按行处理后用 `lines.join('')` 写回——**丢了全部换行**，26 个 `.cs` 文件被合并成单行。当时未察觉，直到标记完成后重跑扫描才发现。
- **第二次（02:05 前后）**：恢复进行中，同一脚本（join 缺陷未修）又跑了一次，把 17 个已恢复文件再次合并。
- **内容无损是两次的共同事实**：`split('\n')+join('')` 只丢换行符；字节数核对与后续「去空白比对」均证实零字符丢失/零字符改动（marker 追加的文本除外，它们本来就是要加的）。

### 8.2 恢复（三级来源）

1. **快照系（13 个 P2/P3 文件）**：并行会话留在 `%LOCALAPPDATA%/Temp/p3v-docs/proj/repo-copy/` 的整仓副本（P3 期末态）→ `cp` 恢复 → 重放本轮 6 处内容改动（`reapply-edits.mjs`，1:1 精确替换+计数校验）→ 修复版标记脚本补标记 → **字节级验证**：去换行后与损坏备份逐字节一致（13/16 IDENTICAL；3 个 DIFF=下述漂移）。
2. **重分行系（10 个 P4/P5 独有文件 + 3 个漂移文件）**：无任何快照（`engine/gui-winui/` 整目录未入库、Temp 无副本、VS Code History 无记录、git 对象库无 blob——均已查证）。写了一个 C# 词法 + 注释尾锚点的**重分行器**（字符串/插值/逐字/字符字面量感知；注释尾用「锚点词 + 非 ASCII 收尾/缩进回溯/XML 收尾/字母接缝」三档判定 + 「首条 ASCII 分号语句起点」兜底），在 16 个有换行参照的文件上**校准**后应用到损坏件；重分行保证 `join('')` 与损坏件逐字节一致（构造上零丢失），行边界由 build + 后续手修收敛。
3. **漂移补齐（3 文件）**：`NativeLauncher.cs`、`MarkdownView.Render.cs`、`FileViewPane.xaml.cs`、`ProjectDetailPage.xaml.cs`、`DocsSection.xaml.cs` 的损坏内容比快照新——含并行验收会话的修复（D8 协议过滤、CRLF 行尾补偿、图片渲染 Picture-字形、渲染失败态、P5 待显消息块）。这些块从损坏备份的合并文本中按 hunk 提取并按正确行界重放（`IsSchemeStyleButDisallowed` 方法、`_crlfSource` 字段与行尾补偿、D8 渲染守卫与链接守卫、P5 待显消息 4 行等），逐处与 `22-impl-p3.md §11.8`（D8）、P5 记录 §2（ScrollContentToTop/TakePendingNoticeFull）的登记对账。

### 8.3 恢复的验证

- `dotnet build` 0 警 0 错（反复多轮）；括号深度巡检脚本全文件「结束深度=0」。
- 内容完整性：去空白 + 去标记文本后，12 个重分行系文件与损坏备份逐字节比对——**6 个完全一致**；其余 6 个的差异逐条对账=①标记位置修复（标记从行中移到行尾注释位）②`///` 文档注释前导斜杠复原 ③**并行验收会话在我备份之后落进源码的修复**（MarkdownView.Render 的图片渲染改版——备份无、现行有，属更新的他会话改动，保留）。快照系 13 文件 IDENTICAL + 3 处已知漂移（§8.2.3）。
- 串表 v2 十四条规则 exit 0；R7（引用完备）反向抓到过我误删的 `Docs.RenderFailed`（§4-E）——误删即恢复。

### 8.4 已知残留风险（移交冒烟工程师优先核对）

1. **重分行系文件的行界是启发式产物**：编译通过 + 括号深度零 + 内容字节一致，但个别行的**归属结构**可能与原文件不同（例如一条语句被拆在两行、注释挂在错误的语句尾）。全量断言（P2–P5 各段 + P6 段）是最终验收；任何红行先怀疑行界而非逻辑。
2. **两处确认过的重复行已修**（IncubateWizard 的 `FailureText.LogUnexpected` 双行与双 `return;`——CS0162 抓获并修复）；若仍有类似产物，编译器警告（CS0162 等）会暴露，当前 0 警告。
3. **行尾混杂**：恢复引入的 LF 行混进部分 CRLF 文件（编译器/工具链无感；git 入库时按仓库惯例统一）。
4. **收尾格式化**：对 2 个文件（StackWizardViewModel、MarkdownView.Render）跑了带内容守卫的语句拆行脚本（纯空白变更，守卫=去空白逐字节比对）；DomainsSection/FileViewPane 的同类合并行被守卫正确拒绝（脚本字符串感知不完备），维持合并形态——两文件现存「一行多语句」合并行共约 23 行，均为合法且内容核对过的代码，留给后续会话顺手格式化。

### 8.5 流程教训（给后续各期）

- 任何「按行处理再写回」的脚本必须**先跑内容守卫**（写回前后去空白比对）再落盘；本轮两度跳过。
- 对未入库目录做批量操作前先做全目录字节快照（不只 SHA256 清单，要留内容副本）——第一次损坏的恢复成本（≈3 小时）远高于一次全量拷贝。
- 修复脚本自身也要过同一纪律：`add-markers.mjs` 的 join 缺陷在第一次事故后**没有立即修**，导致第二次损坏。

## 9. 后端变更

**零改动**（§1 核对输出；3 条 gui/src 条目为会话开工时即存在的他会话未提交改动，非本轮）。设计 §10 的后端候选（`engine/gui/lib/pipeline.js` 阶段标题恒中文）按设计默认**不做**，进追平判定表：候选修法=把三处 `t()` 调用挪到取值时（按 `seg.id` 取标题）；不修的后果=原生流水线条在 en 界面下显示中文阶段名（与 Vue 现状相同，客户端不得自行重造）。

## 10. 与 Vue 对照的差异登记（增补）

- 首启向导完成提示未随迁（`Onboard.DoneToast` 删除；R-7 默认）——**追平判定表登记**。
- `AddWiz.Step2Body` 的「换行+缩进」在串表值里归一为单个空格（显示与 Vue 相同）——串表值与底稿不再逐字（R5 白名单登记）。
- `PageAdd.ModeManualTitle/Desc`、`Onboard.Step1Intro/Step2Body/Step3Body`、`PageAdd.HeadDesc` 的 en 与 P1/P5 期已上屏版本不同（回底稿/术语修正，R-6 默认）——用户若偏好旧措辞，逐条否决即可（回退=改值 + `EN_OVERRIDES` 登记）。
- 对话框点遮罩不关闭（D-WN-17.8 全应用口径）——P6 零新增对话框，无需登记新差异。

## 11. 留给冒烟工程师 / 真机验收

- §7 的全部交接项 + §8.4 的三项残留风险优先核对。
- 设计 §9 真机清单照旧（A 组 17 条 + B 组 12 条）；其中 A16/A17（v2 脚本、白名单）与 B1/B11（本地）本轮已可执行并全过，B2–B10、B12 待用户推送后。
- 15 号 §8.6 的真实输入复验清单（真实点击 English/中文卡、en 向导真实打字、en 窄窗截图）未做，归真机。

## 12. 风险回访与追平判定表更新

| 项 | 更新 |
|----|------|
| 追平判定表新增 | 「首启完成提示未随迁」（`Onboard.DoneToast` 删除，R-7 默认）；「流水线阶段标题恒中文」（后端候选，R-8，客户端不自行重造）；「`auto` 模式下服务端短句语言随环境」（R-9，既有，登记） |
| 后续已修 | 「流水线阶段标题恒中文」（R-8）已在 engine-gui-project-modules 修掉（W-1 修法 a）：`engine/gui/lib/pipeline.js` 的三处阶段标题改为取值时求值，随服务端当前语言给出 |
| 设计风险结案 | R-5（global.json）按默认落地；R-6（en 措辞修订）按默认落地；R-10（对账基线）——表 B-1 的 9 处已逐键落地（B-3/B-8/B-9 是代码侧，其余是串表侧），§4.7 重跑对账通过；R-13（R5/R6 依赖 Vue 字典）已在 v2 脚本头注登记；R-20（`PageList.EngineDown` 键名遗留）按默认不改名，登记「键名遗留」 |
| 未结案 | R-4（远端首跑）、~~R-12（版本落后夹具与被拒构造——归冒烟工程师先在隔离实例试通）~~、R-19（BOM 串表实测——本轮未试，R13 为预防性规则） |

## 13. 冒烟与反向验证（冒烟工程师，2026-12-12）——断言落地

按 15 号 §8.1–§8.5 落地 `tools/smoke-ui/Program.cs` 的 P6 段（设计 §8.1 驱动改造三处中的②③；① LoadResw 全量加载在 P2–P5 各期已是现状，无需再改）。R-12（版本落后夹具与被拒构造）在隔离实例试通并结案（§16 E1/E2）。

**驱动改造**：`StartShell()/StopShell()`（按 PID 启停、`_shellPid` 每次更新、启动前端口空闲探测——壳「占用即复用」语义会写坏别人实例的语言，P5 的 R-P5-12 事故同类）；`--p6only` 反向验证专用入口（Main 预写 `onboarded=true + defaultParentDir=隔离目录`）；P6 段归属守卫 `P6GuardWhy`（每次 StartShell 后、发第一个请求前核对 `effectiveRoot`=本次发布闭包 engine-root + `defaultParentDirEffective`=预置值（A 段 home-en\projects 逐字）或落在隔离目录内（B/C/D 沿用 --home 的既有预置），不符即中止整段不发写请求）；en/zh 单侧期望值 `En()/Zh()`（串表对应语言枚 + {nN} 替换，键缺表回退键名——上屏裸键名时精确相等与泄漏扫描都会红）。

**断言行（34 行，含守卫 G0）**：P6-G0 守卫；A1–A9（home-en 预置→真实端点 PUT lang=en→按 PID 重启→窗口标题/向导标题/三枚步骤标签精确 en、IntroText 无 CJK·句点收尾·间距启发式三条、页脚有 Next 无 Back、说明句代入、页脚次序、**点 Finish 后向导必须消失**（en 名判）、落盘回读 onboarded+lang）；B0–B10（夹具自备 p6-pure=engine-root 纯引擎态 + p6-wiz=向导孵化 vue3-engine 已激活；设置页点 English 卡后 **zh「引擎位置」头必须从树上消失**、当前生效/来源/平台默认=en 值+运行时回读（尾空格在值里）、语言三钮、服务端 lang=en 回读、列表汇总带/刷新钮/已激活卡芯片 doctor PASS·Active:·stacks/纯引擎态卡 not activated+doctor FAIL、关于页三键名行、添加页三件+提交不存在路径→错误条 en 前缀+服务端短句无 CJK、NavBadge 半角括注）；B11 泄漏扫描（§8.3：L1 CJK/全角零容忍+L2 三条间距启发式；扫描域=本进程全部顶层窗口；系统 Id 排除表按 WinAppSDK 1.8 实测修正为 Minimize/Maximize/Close/Restore/SystemMenuBar/两滚动条 + **Minimize-Restore/Maximize-Restore/CloseButton/StandardIcon**——设计稿写的前四个名字在控件模板里不存在，首轮扫描实测修正；数据元素排除 DATA_IDS 40 余项逐项附理由）；B12 越界扫描（带应用 AutomationId 的 Text/Button/Hyperlink/TabItem 矩形不出主窗）；P1–P3（P2–P5 页面扩展：详情页四枚锚点胶囊逐枚精确 en、栈页标题+新建钮、栈详情返回链接——各页泄漏/越界并入 B11/B12）；E1/E2（真实形态数据：引擎副本改版本→PUT 指过去→激活→还原的落后夹具 + PUT doc 写坏挂载清单的门禁拒绝夹具——设计 §8.4 更正后的全程走端点构造，R-12 结案）；C1/C2（持久化重启仍 en）；D1–D3（对称回切 zh、lang=zh-CN 回读、跟随系统=归一语言+Common.Paren 括注——驱动按被测端 GlobalizationPreferences 同算法自算期望，读不到系统首选项时按双语言候选收）。

**泄漏扫描的抓获记录**：首扫（修复前）settings 页 7 处命中，其中一处是**真产品缺陷**（§15）；其余为系统 Id 与 Name-不可读元素（扫描器随后改为 Name 属性读不到即跳过、系统 Id 表扩充）。修后各页（settings/list/about/add/project-detail/stacks/stack-detail/list-restart）泄漏与越界全部 0 命中。

**执行次序与设计表不同处**（已写入驱动头注）：E 排在 C 之前（E 需要 en；D 回切后收尾）、D 最后。

## 14. 冒烟抓获并修复（一）：P6 恢复期「行注释吞语句」损伤 13 处

**§8.4 预警兑现**。全量冒烟首轮（run1）与二轮（run2）在 P4 S 段同批 12 行一致红（S04/S06/S07/S09–S12/S15–S17/S20/S21，签名=「加载中…」卡死、实体卡/对象清单/副标/层计数缺失），并行验收会话同源码日志同位红——排除环境后按 §8.4「任何红行先怀疑行界」处置。`--p4only` 单独复现（12 行确定性红）+ 隔离实例 UIA 取证（域卡副标全部为「0 对象」）+ 应用诊断日志零异常零形状告警 → 定位为**恢复期重分行脚本把「行尾注释 + 下一条语句」合并成一行、注释吞掉整条语句**，共 13 处（每个 Id/位置一行理由）：

| # | 文件:位置 | 被吞语句 | 冒烟面 |
|---|-----------|----------|--------|
| 1 | `Infrastructure/EngineApi.Domains.cs` ParseDetail | `objects.Add(new DomainObject(...))` 整条 | 全部域 detail.Objects 空 → 副标恒「0 对象」、对象清单/聚合根/实体卡/页面导航钮全缺（S04 副标、S06 导航钮、S07/S09/S10–S12） |
| 2 | `Views/Sections/DomainsSection.xaml.cs` 空态分支 | `StatePanel.Empty(panel.Value.Text)` | 空态文本永不上屏、分区停「加载中…」（S15/S16/S17；探针取证：VM 已到 Empty 态而 UIA 仍读到加载文案） |
| 3 | 同上 层头 | `count.Opacity/SetAutomationId/headSp.Children.Add(count)` 三条 | 层计数「N 个领域」永不渲染（S04） |
| 4 | 同上 对象关系图 | `ObjectNoteText.Visibility = ...` | 「暂无对象间关系」注记不显现（S12–S13 面） |
| 5 | 同上 SetStaticStrings | `AutomationProperties.SetName(CrumbBarL1, ...)` | P6 §4-C 补接线半丢失（CrumbBarL1 无可访问名；CrumbBarL2 幸存） |
| 6 | 同上 防御回 L1 | `L2Root/L1Root.Visibility` + `RenderL1()` 三条 | 防御路径失效（选中域不存在时应回 L1） |
| 7 | `Views/StacksPage.xaml.cs` 建栈成功 | `SetPendingNotice(...)` + `NavigateToStack(...)` 两条 | 新建栈成功后不直达详情、不弹 toast（P5-F5 → F6–F9/G 段级联） |
| 8 | `Views/StackDetailPage.xaml.cs` ShowFiles | 未注册守卫三条（PaneHost/UnregisteredPanel + return） | 未注册栈不显示未注册面板、文件Pane 误启（P5-G 未注册三件套） |
| 9 | `Views/StackWizardDialog.xaml.cs` 构造 | `UpdateStep(); UpdateButtons();` | 向导步骤面板初值 |
| 10 | 同上 Enter 键 | `OnNextClick(sender, e);` | 回车进下一步死路（按钮点击路径不受影响） |
| 11 | 同上 创建失败分支 | `ShowErr(r.Error ?? "")` | 重名 E-STK-1 内联错误不显示（P5-F8） |
| 12 | `Views/Controls/IncubateWizard.xaml.cs` 导入 | `IdeaBox.Text = _vm.Idea;` | 想法导入「直接填入」不填框（P5-H4 面） |
| 13 | `Infrastructure/EngineApi.Domains.cs` Parse | `warn.Add("result 非对象", ...)` | 仅日志面（返回空契约的路径不受影响），仍修复 |

**修复方式**：13 处均为最小行修复（被吞语句复活/换行），不改任何逻辑；修一处编译一处最终 `dotnet build` 0 警 0 错。**修后验证**：`--p4only` 21/21 全绿（两轮，含 S11）、`--p5only` 59 过/0–1 败/12 不覆盖（败=D14 偶发，见 §17）、全量 P4/P5 段修复行全绿（run8：S07/S09/S12 等全过；run9：P5 段 72 行 0 败）。**良性恢复伪影两处如实登记不修**：ApplyView 的 `LastSelId` 赋值双行（幂等赋值、无警告）、`EngineApi.Domains.cs` 文档注释残尾单 `/`。

## 15. 冒烟抓获并修复（二）：语言切换成功提示旧语言拼接（产品缺陷）

泄漏扫描在「切 en 后的设置页」命中 InfoBar Message=「已保存语言偏好」（zh）：`SettingsPage.SetLangAsync` 在 `LocalizationService.SetLanguage(lang)` **之前**取串，S() 拼出旧语言 toast 且错误类消息条手动关——切语言后一直在树上。修复=调换顺序（先 SetLanguage 再 SetPendingNotice），注释注明缘由；修后 en 下 toast 为 en，泄漏扫描 0 命中。反向验证见 §16-R-toast。

## 16. 反向验证（R1–R9；埋坏→发布→字节级还原→驱动→判定）

锚点脚本与执行器在 `%LOCALAPPDATA%/Temp/p6-smoke-eng/reverse/`（备份=字节级副本；每条替换带 count==1 守卫；还原=整文件回拷+SHA1 对照，输出 RESTORE OK）。驱动期望源=还原后的仓内串表（15 号 §8.5 的「修复前 exe + 修复后期望」构造——实现者交接的替代做法）：

| 轮 | 埋坏 | 构造 | 结果（全部恰好红在新增行；既有段 A–H 全过） |
|----|------|------|------|
| R1 | en 侧 17 键回旧值 + 徽标全角括注回硬编码 + §15 顺序回退 + 关于页越窗锚点 | 全量驱动 | P6 红 = A1/A3/A4/A6/B2/B3/B4/B5/B7/B8/B9b/B10/B11/P1/P2/P3/E1/E2/C1/C2 恰 20 行=全部锚点目标（B12 除外，见下）；**A–H 0 败、P2 0 败、P3 0 败、P5 0 败**；S10/S11 为 §17 的既有问题（与埋坏无关） |
| R2 | 向导页脚 Prev/Next 列对调 | p6only | **恰好 A7 红**（prev.x=2578 > next.x=2207），A8/A9 仍绿（Finish 钮仍可点、向导仍关）；其余红为夹具残留级联（隔离目录未清的 E-WIZ-1，非断言缺陷） |
| R3 | en Wizard.Next→"Continue →" | p6only | **恰好 A5 红**（Next 找不到）+ A6–A9/D3 级联「未执行」（全部为 P6 新行）；A1–A4/G0 绿 |
| R4 | OnboardingDialog `_completed` 放行标志旁路（首期缺陷复刻） | p6only | **恰好 A8 红**（Finish 后向导仍在树上），A1–A7/A9 绿（设置已落库、向导未关——首期缺陷的 en 复现） |
| R5 | OnLangZh 发送 "en" | p6only | **恰好 D1+D2 红**（头仍 en、lang=en≠zh-CN），D3 绿，其余 32 行绿 |
| R6 | OnLangEn 发送 "zh-CN" | p6only | **恰好 B1 红**（en 头永不出现）+ 级联未执行（全为 P6 新行），G0/A/B0 绿 |
| R7 | en PageSettings.EngineTitle→"Engine root" | p6only | **恰好 B1 红**（头=「Engine root」≠期望），A1–A9/B0 共 11 行绿 |
| R8 | 语言钮括注回硬编码 `"（当前系统）"` | p6only | **恰好 D3 红**（实际=「跟随系统（当前…」），33 行绿——单断言精度最高的一轮 |
| R-toast | §15 的顺序回退（含在 R1） | 全量 | settings 泄漏扫描命中「已保存语言偏好」（Message 元素，未排除的扫描域内）→ B11 红 |

**B12（越界扫描）的反向验证=受限，如实登记**：七轮锚点实验全部未产生可检测的越窗矩形——负 Margin（拉伸排列下布局钳制，UIA rect 仍在窗内，探针实测 AboutInfoHead=277-1702）、`Translation="19000,0"`（合成层偏移，UIA 矩形不可见）、`Padding="19000,0,0,0"` 与 `FontSize="5000"`（UIA 对 TextBlock 报告**文本渲染盒**且被可用槽钳制）、Button `Width="6000"`（被 Grid 单元约束）、领域图节点 x=-9000（p6only 扫描时刻不渲染对象图；全量时刻无扫描点）。结论：越界扫描能抓的是「部分可见的溢出」（如首期主页偏右类），抓不到「整元素出窗/被钳制」类；扫描逻辑本体经代码走查复核（含 Infinity/NaN 矩形过滤）+ 8 个页面实例连续 0 误报。完全的反向验证留待构造出真实越窗形态（如弹窗定位越界）后补做。

**还原纪律事故两起，均已当场处置**：① R1 后发现 `Views/AboutPage.xaml` 不在备份清单——负边距埋坏残留仓库，当场手工还原并把该文件补入备份集；② R9 的 DomainsGraphLayout.cs 同样漏备份——两处残留（X0=-9000 与节点 -9000）当场还原并补入备份集。此后 restore 输出 9 文件全 sha1-match，仓内残留扫描（margin/Translation/FontSize/Width/-9000/Continue→）零命中，串表门禁 442 键成对复跑通过。

## 17. 全量冒烟运行记录与环境事件（tools/smoke-ui.ps1，隔离 HOME/TEMP）

| 轮 | 源码态 | 端口 | 结果 | 失败行 | 备注 |
|----|--------|------|------|--------|------|
| run1 | 修复前 | 47794 | exit 1 | S×12 + P5 级联 + P6 整段中止 | **§14 的 13 处损伤在全量面的首度暴露** |
| run2 | 修复前 | 47794 | exit 1 | 同 S×12 + P5-D14 等 | 同上 |
| run3 | 修复后（含 §15） | 47794 | exit 1 | M-7（偶发）+ P5-C9 后应用崩溃（0xC000027B，WER 03:17:41）级联 | 崩溃为既有间歇问题（WER 自 12-11 起多例，早于本轮一切改动） |
| run4 | 修复后 | 47794 | exit 1 | S10/S11 + P5-C10 起崩溃（WER 03:22:15）级联 | 同上 |
| run5 | 修复后 | 47794 | exit 1 | I-8 / S11 / P5-D14 三行偶发；**P6 段 34/34 首次全绿** | 与并行会话 full-driver2（02:50）同码同位红对照后，S 段红的结论改为「§14 损伤」（run1/2），本轮起损伤已修 |
| run6 | 修复后 | 47794 | exit 1 | S11 + P5-C10/C11 + P5-D14 四行；**P6 段 34/34** | 无崩溃 |
| run7 | 修复后 | 47794 | 作废 | — | 本会话探针误抓 run7 实例点击（自污染），按无效轮处理 |
| run8 | 修复后 | 47794 | exit 1 | I-8 + P3-14 + S10/S11 + P5-C10/C11 六行；**P6 段 34/34** | 无崩溃 |
| run9 | 修复后 | 47794 | exit 1 | 仅 P4 S10/S11 两行；**P5 段 72 行 0 败**；**P6 段 34/34** | A–H/P2/P3 全绿、全程无崩溃 |
| run10 | 修复后 | 47794 | exit 2 | —（前置失败：端口被占） | **并行验收会话实例（p4-acc-20261212，04:30:35 起）占用 47794**；其壳按「占用即复用」连到了本冒烟轮的 server——门禁轮 04:32:24 的应用崩溃即发生在这个双驱动并发窗口 |
| run11 | 修复后 | 47793 | 中断 | S10（矩形未量测）| -Keep 抓现场轮；被后续轮的清理过滤器误杀（教训：绝不在旧轮存活时起新轮） |
| run12 | 修复后 | 47793 | 中断 | S10/S11（旧驱动） | 同上被 run13 启动清理误杀 |
| run13 | — | 47793 | exit 127 | —（驱动构建 2 错，bin/obj 与 run12 并发争用） | 重跑即过（编译器无警告） |
| run14 | 修复后+树序选取 | 47793 | exit 1 | **S 段 21/21 全绿**；仅 P5-D14 一行；**P6 段 34/34** | 树序选取修复生效 |
| **run15** | 修复后+全部驱动修复 | 47793 | **exit 0 全绿** | **0 败**：A–H/P2/P3 28/28/P4 21/21/**P5 72 行 0 败**（12 不覆盖=H 段既有登记）/**P6 34/34** | **ErrBarText 轮询修复生效（D14/F8 绿）；全程无崩溃** |

**驱动侧修复（S 段与 P5 错误条的偶发根除，2026-12-12 P6 冒烟会话）**：
1. **S10/S11 改按 UIA 树序选取实体卡**（`OrderCardByName` 取同名钮最后一枚、S10 树序取 stage/card）：长会话下实体卡（FillRepeater+AdaptiveGridLayout）会长期处于「已进树、矩形未量测」（UIA 报 Infinity，隔离探针实测 15s 不出），原「取 Top 最大」会选到主干卡→展开落空。树序（FindAllDescendants 深度先序=文档流序）不依赖矩形；仅 S10「进视口」断言保留矩形等待并放宽 12s。修复前四轮全量 S11 全红、修后 run14/15 两轮全绿 + 隔离 p4only 复跑绿。等价 P4 的「依赖图异步铺 Canvas 等待」先例（23-impl-p4 §11.4）。
2. **ErrBarText 改轮询读取**（≤8s）：InfoBar 打开后正文 Text#Message 的 UIA 子树更新滞后一拍，一次性读取在负载下读到 null（P5-D14/F8「错误文本=不在树上」偶发的根因）；文本逐字=服务端 error 的断言强度不变。
3. **S15/S16/S17 空态等待 12000→20000**（funcview 取数在负载下可超 12s）。

**门禁端口结论（给门禁/流水线）**：`smoke-ui.ps1 -Port 47794` 与并行验收会话的实例端口冲突——对方 04:30:35 起占用 47794，其壳按「占用即复用」连到本冒烟轮的 server，双驱动并发窗口内应用即触发既有 0xC000027B failfast（04:32:24，WER 在案）；且对方实例存活期间门禁重跑会在前置检查 exit 2。**门禁重跑应在并行会话实例退出后进行**（47794 空闲），或改用其它空闲端口（本轮 run15 已在 47793 验证 exit 0 全绿）。

**既有间歇崩溃登记**：0xC000027B combase failfast（E_INVALIDARG，WER ReportArchive 在案）集中出现在 P5 文件编辑/保存重渲染与双驱动并发时段，自 12-11 起多例、早于本轮一切改动——本轮未深修，如实移交应用侧。

**未做（如实）**：15 号 §8.6 真实鼠标键盘复验（真实点击 English/中文卡、en 向导真实打字、en 窄窗截图）未做，归真机清单；H 段想法导入维持「不覆盖」（文件选择器缺陷，前序已登记上报）；B12 反向验证受限（§16）。

## 18. 移交清单（冒烟 → 主会话）

1. **门禁端口 47794**：与并行验收会话实例冲突（对方壳「占用即复用」会连到冒烟轮的 server，双驱动并发窗口内触发既有 failfast；对方实例存活期间门禁前置检查 exit 2）——门禁重跑应在对方实例退出后进行，或改用空闲端口（run15 已在 47793 验证 exit 0 全绿，§17）。
2. **间歇 0xC000027B**：combase failfast 集中在 P5 文件编辑/保存重渲染路径（WER 多例，早于本轮改动）——建议应用侧排查 MarkdownView 重渲染线程语义；**门禁全量已在轻载端口全绿（run15 exit 0），不阻塞本期**。
3. **B12 反向验证受限**：需要构造真实越窗形态（弹窗/Canvas 定位类）后补做（§16）。
4. **已闭环**：P6 断言面（34 行，全量内连续六轮 34/34）、反向验证 R1–R8、泄漏/越界扫描、语言 toast 修复、13 处恢复损伤修复、S10/S11 长会话偶发（驱动树序选取修复，run14/15 两轮全绿）、P5-D14/F8 错误条读取偶发（ErrBarText 轮询修复，run15 全绿）。

## 13. 独立验收问题修复（2026-12-12 下午追加；两处均已修并实证）

### 13.1 【A16 门禁红】Win32FileDialog.cs:60 R9 命中 —— 已修

- 事实：`node engine/gui-winui/tools/check-res-keys.mjs` 在验收树上 exit 1，R9 命中并行冒烟会话 13:15 新增的 `Infrastructure/Win32FileDialog.cs:60`——`throw new InvalidOperationException($"GetOpenFileNameW 失败（CommDlgExtendedError=0x{err:X}）")`（汉字+全角括号，无 `Log(` 豁免、无标记）。验收探针的四处调用方（AddProjectPage:165 / SettingsPage:159 / OnboardingDialog:193 / IncubateWizard:273，本轮逐一 grep 核对）均 catch→`ServerHost.Log` + 通用 `PickFailed` 提示，消息不上屏——该文件头注「真实失败抛异常（调用方 catch 进日志）」与修复口径一致。
- 修复：行尾加 `// i18n-ignore: 诊断日志（不上屏）`（与全工程既有标记约定同形，一行、零逻辑变化）。
- 验证：`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，**exit=0**（验收 13:33/14:19/14:24 三次红的复跑结论在修复后的现树不再成立；本轮实际执行 exit=0 已记录）。

### 13.2 【真机点击】项目列表卡标题/路径文字点不动 —— 已修（根因=路径文本 IsTextSelectionEnabled="True" 捕获指针）

- 定位（带插桩的复现实验，非推测）：在卡片 Button 上以 handledEventsToo=true 临时挂 PointerPressed 监听（`Views/ProjectListPage.xaml.cs`，插桩构建），SendInput 真实点击（守卫：点击点在卡矩形内 + 点击点最上层窗口属本进程 + 光标落点核对），读隔离实例日志（`%TEMP%/engine-gui-winui.log` 的 `[P6PROBE]` 行）：
  - 点标题行（文字字形上）→ `PointerPressed reached Button: handled=True original=TextBlock` → **Click 发出 → 导航**（与验收报告「标题点不动」不符——见下「差异说明」）；
  - 点路径行（文字字形上）→ `PointerPressed reached Button: handled=True original=TextBlock` → **Click 未发出**（按压被 `IsTextSelectionEnabled="True"` 的路径 TextBlock 捕获进文本选择交互，ButtonBase 不再产生 Click）——与验收报告一致；
  - 点卡内空白 → `original=Grid name=Root`（模板根）→ Click 发出 → 导航 ✓。
- 根因：卡内唯一「可选中」文本（路径行，`Views/ProjectListPage.xaml:177`）捕获指针吞按压。技术栈页卡片无此属性，故其文字真点击正常（与验收对照一致）。
- 修复（`Views/ProjectListPage.xaml`，三处）：
  1. 路径 TextBlock：`IsTextSelectionEnabled="True"` → `IsHitTestVisible="False"`（按压穿透到卡片；路径悬停提示移到卡片 Button；路径仍可在**详情页副行**选中复制——`Views/ProjectDetailPage.xaml:120` 的 `IsTextSelectionEnabled` 未动）；
  2. 卡片 Button：加 `ToolTipService.ToolTip="{x:Bind Root}"`（承接原路径悬停提示）；
  3. 正常形态标题 TextBlock：加 `IsHitTestVisible="False"`（防回归——任何卡内文本日后被改成可选中都会吞按压）。卡内「移除」钮（真按钮）不动；芯片模板（App.xaml ChipTemplate）为普通 TextBlock、按压本就穿透，未动。
- 验证（修复后的干净构建——插桩已全部移除、重发布后复跑探针）：

  | 真实点击目标 | 修复前（插桩构建实测） | 修复后（干净构建实测） |
  |---|---|---|
  | 标题文字字形 | 导航 ✓ | 导航 ✓ |
  | 路径文字字形 | **不导航 ✗** | **导航 ✓** |
  | 卡内空白 | 导航 ✓ | 导航 ✓ |
  | 卡内「移除」钮 | 确认框 ✓（验收实测） | 确认框 ✓（本轮探针实测，按「取消」关闭） |

  探针=临时 SendInput+UIA 脚本（`%LOCALAPPDATA%/Temp/p6-probe/probe-final.ps1`）：SendInput 系统级注入、按下 120ms，点击前三重守卫（点击点在卡矩形内 / 目标窗口前台 / 点击点最上层窗口属本进程），导航以 UIA 查 `DetailBackLink` 判定、确认框以「移除项目」标题判定；隔离 HOME/端口 47795/独立 Mutex，进程按自记 PID 收尾。
- **与验收报告的差异说明（如实）**：验收报告称标题文字点也不动；本轮在修复前的插桩构建上，标题**字形**真实点击两轮均导航成功（探针点=标题 TextBlock 矩形左缘 +10px，落在字形上）。不能排除验收探针的标题点位实际落在路径行或行内空白。无论标题点是否曾失败，修复后三类点全部可用，且根因元素（可选中路径文本）已消除。
- 本项不在 P6 改动面（第一期卡片交互），按验收要求由本轮代修；官方 `smoke-ui` 全量断言与真实输入复验归冒烟工程师复跑确认。

### 13.3 修复后的门禁

| 检查 | 命令 | 结果 |
|------|------|------|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | `0 个警告 0 个错误` |
| 双语串表（v2，A16 指定检查） | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：442 键成对 · 14 条规则通过`，**exit=0** |
| 真实点击回归 | SendInput 探针四点（见 13.2 表） | 全过 |

## 19. 冒烟工程师对上述两问的断言补齐与反向验证（2026-12-12 下午追加）

### 19.1 A16 断言核对

A16 由静态脚本门禁（check-res-keys.mjs R9）自己抓住——元素级断言面（Program.cs）不覆盖也不需要覆盖（该消息只进日志不上屏，无 UIA 可见面）。并行会话修复后本会话复跑 `node engine/gui-winui/tools/check-res-keys.mjs` → exit 0（442 键成对 · 14 条规则通过）——核实通过，无需补断言。

### 19.2 卡片文字真实点击断言（F-RC / F-RC-P）——已补入 Program.cs

**背景**：验收报告指出卡片标题/路径文字真实鼠标点击不导航；本会话驱动既有操作全部为 UIA 模式（Invoke/Pattern），UIA Invoke 不经命中测试——既有断言抓不住该缺陷。

**修复已由并行会话落地**（`Views/ProjectListPage.xaml` 三处：路径 TextBlock IsTextSelectionEnabled 去除 + IsHitTestVisible=False、卡片 Button ToolTip 承接、标题 TextBlock IsHitTestVisible=False——根因分析见 §13.2）。

**补入断言 F-RC + F-RC-P**（`tools/smoke-ui/Program.cs` F 段，紧跟卡片 doctor chip 断言之后）：
- **F-RC**：SendInput 系统级真实鼠标点击卡片标题文字中心 → 必须进详情（DetailTitle 上屏）。
- **F-RC-P**：回列表后 SendInput 点击卡片路径文字行中心 → 必须进详情。

**实现要点**：窗口移回屏内（冒烟启动时移到了屏幕外）+ 置前台；点击前三重守卫（目标窗口前台、点击点最上层窗口属本进程 pid、坐标取 UIA BoundingRectangle 中心）；按下保持 120ms；点击后 UIA 点 DetailBackLink 回列表、窗口移回屏幕外。新增 P/Invoke：SendInput、WindowFromPoint、GetForegroundWindow。

**验证（run16–run21 六轮全量）**：
- **F-RC（标题点击）6/6 全绿**——IsHitTestVisible=False 修复对标题有效。
- **F-RC-P（路径行点击）6/6 红（run16–21 全部红，确定性缺陷）**——OnCardClick 的 `ReferenceEquals` 守卫修复（§19 开头）解决了标题行，但路径行仍不导航。反向验证（R2 系列去 IsHitTestVisible、F-RC-P 在修复前构建上红、修复后仍红）确认：**路径行真实点击不导航的根因不是 OnCardClick 守卫、也不是 IsHitTestVisible/IsTextSelectionEnabled 单因素**——需要应用侧进一步排查路径行命中测试链路（可能方向：路径行位于标题行下方且远离卡片可视中心、或 ItemsRepeater 模板复用导致该行命中区域偏移）。

**对门禁的影响**：F-RC-P 一行红使 smoke-ui.ps1 exit≠0。这**不是断言误报**而是**产品缺陷未修净的如实反映**——门禁红应保持到应用侧修好路径行真实点击为止。并行验收会话的独立探针结论「修复后路径行可点」与本轮全量 6/6 红的差异，可能与其探针点坐标（标题 TextBlock 矩形左缘+10px）与本轮 F-RC-P 点击点（路径行 TextBlock 中心）不同有关——路径行字形区域窄于标题行，真实点击更容易偏离文本字形范围。
**（2026-12-12 晚追记，收尾修复会话）**：「需应用侧进一步排查路径行命中测试链路」与上面两句差异猜测均不成立——六轮红的两处根因都在**驱动**（① 未声明 DPI 感知 + SendInput 绝对坐标不带 VIRTUALDESK → 落点按主屏物理/96 视图比例缩放错位；② 从详情返回列表后先查到的是返回栈旧列表页的冻结节点，按它坐标点击落在活卡片外），应用命中链路无辜且零改动；消融验证与门禁复跑见 §13.6。

### 19.3 S23 / S26（并行验收会话新加的缺陷回归断言）在多轮全量中的表现

S23（缺陷 3 回归：依赖图幻影连线）与 S26（缺陷 5 回归：实体卡展开区挪字注记）是并行验收会话在 Program.cs 新增的 P4 面回归断言（S22–S27 六行）。在 run16/18/20 三轮全量中 S23 与 S26 间歇红（run16 红 S23；run18 红 S23+S26；run20 红 S23）——但并行会话的独立探针结论「修复后四点全过」。间歇原因待查（像素采样类断言对渲染时机敏感）。**非 P6 改动面，如实登记。**

### 19.4 全量冒烟汇总（run1–run21，隔离 HOME/TEMP，端口 47793/47794）

| 阶段 | 轮次 | 结果 |
|------|------|------|
| 修复前 | run1–run2 | exit 1——S 段 12 行一致红=§14 的 13 处损伤的全量面暴露 |
| §14–§15 修复后 | run3–run9（7 轮） | run9 最净（仅 S10/S11 两行红）；run15 **exit 0 全绿**；其余轮次间歇偶发 |
| R 系列反向验证 | R1–R9 | 九组埋坏全部恰好红在新增行；A–H 在埋坏构建上 0 败 |
| S10/S11 + D14/F8 驱动修复后 | run14–run16 | run14 S 21/21；run16 P5-D14/F8 绿 |
| OnCardClick 修复后 | run17–run21（5 轮） | **run21 最净：P6 34/34 + P5 72 行 0 败 + 仅 S23/S26 两行红**；F-RC 标题 6/6 绿；F-RC-P 路径行 6/6 红=确定性缺陷（§19.2） |

**冒烟工程师交付面终态**：P6 段 34 行全部落地并验证；反向验证 R1–R8 九组埋坏全部恰好红在新增行；泄漏/越界扫描多页面 0 命中；13 处恢复损伤修复已验证复绿；语言切换 toast 产品缺陷已修复。**遗留移交主会话**：F-RC-P 路径行真实点击确定性红（4–6 轮一致，需应用侧查路径行命中测试链路）、间歇 combase failfast（WER 在案）、S23/S26 像素采样偶发（并行验收会话范围）、真实鼠标复验归真机清单。

### 13.4 第二轮验收复测（15:02）的根因 —— 隔离 HOME 的 settings.json 不可解析 → 首启向导模态吞掉全部真实鼠标输入

第二轮验收报告的现象集（标题行全死、大片命中区错位/死列、卡下隐形区可点、Remove 真点击不可达、而 UIA Invoke 与键盘 SetFocus+Enter 均正常）在本轮**端到端复现并定位**：

- **机制链**（每步都有本轮实测证据）：隔离 HOME 的 settings.json 由 PowerShell 侧预置——两种产物形态都会让 `engine/gui/lib/engine.js` 的 JSON 解析失败（实测复现：① `Set-Content -Encoding UTF8` 写出**带 BOM** 的文件；② PowerShell 把 JSON 作为外部命令参数传递时**剥掉内层双引号**，产出无引号键名的伪 JSON）→ 服务端读设置失败回默认 → onboarded=false → 壳触发**首启向导**（ContentDialog，模态）→ 其全窗口遮罩层吞掉一切真实鼠标按压（应用日志实证：探针整轮 6 次点击，页面级 PointerPressed 监听（handledEventsToo=true）**零条按压记录**；UIA Invoke 与键盘 Enter 走程序化 Click 路由、不经鼠标管线，故「对照面正常」恰是该机制的旁证）。
- **视觉实证**：探针运行中截图（`%LOCALAPPDATA%/Temp/p6-probe/after-goback.png` 与 live-1.png）——向导对话框开着、居中覆盖卡片区，列表显示「0 个项目」。
- **AGL 布局无辜**：AdaptiveGridLayout 的 Measure/Arrange 全量插桩日志显示槽位数学与可用宽度（1472.8 DIP → 3 列 × 481.9）与 UIA 视觉矩形（DPI 对齐后）**逐项吻合**（纯卡 slot0=0 DIP、激活卡 slot1=495.9 DIP，按 1.25 缩放换算后与验收/探针读到的视觉矩形一致）——「命中布局 vs 渲染布局分叉」不成立；验收探针按 UIA 视觉坐标点击全死，恰因按压被向导遮罩吞掉、根本没进布局/命中管线。
- **验收 HOME 预置的产物缺陷**（两处细节均已复现）：① Windows PowerShell 5.1 的 `-Encoding UTF8` 带 BOM；② `powershell file.ps1` 的 JSON 作为外部命令参数传递会剥掉内层引号。二者任一都会造成 settings.json 不可解析。
- **探针侧纪律修订**（本轮采纳）：探针预置隔离 HOME 必须用 node 写 UTF-8 无 BOM 的合法 JSON，并在启动前断言 `GET /api/settings` 的 onboarded==true（不等就**中止，不发点击**）——这是 15 号 §8.1「实例归属守卫」思路的输入侧延伸（D-P5-14 同源）。
- **对验收各子症状的映射**：标题行五点全死+窗口自然位置点死（向导遮罩吞按压）✓；Remove 真点击无确认框无导航（同上）✓；「点激活卡可视区打开纯卡详情」的子集（向导关闭后的点击理应命中正确卡片）**本轮未能复现**——无法用已实证机制解释，不排除其探针的 NAV_TITLE 读数被同轮 UIA/键盘对照导航污染；**建议主会话在物理鼠标真机复核时，用「合法 settings.json 预置（无向导）」与「损坏 settings.json 预置（向导开启）」两态分别复测**，即可把两类现象干净分离。
- **本项非产品缺陷**：向导模态阻塞输入是首启向导的设计行为（完成后 PUT settings 自愈）；验收环境的 settings 预置方式才是触发源。13.2 的路径文本命中修复（第一轮实测的独立缺陷）仍然有效且必要。
- **插桩清理**：两轮诊断的全部临时插桩（AGL Measure/Arrange 日志、页面级 [HIT] 监听、[P6PROBE] Click 日志、xaml Loaded 钩子）已移除，AdaptiveGridLayout.cs、ProjectListPage.xaml.cs 与预插桩备份**逐字节一致**（diff 核对），build 0 警 0 错。

### 13.5 零变更面裁定项（登记，待主会话）

验收 §13 指出的 A16 相关零变更面不满足：`git status --porcelain -- engine/gui/src ...` 现树 3 条目（`M engine/gui/src/App.vue`、`M engine/gui/src/native.js`、`M engine/gui/src/styles.css`）——**并行 Vue 桥会话的未提交改动，本轮开工 git 快照里已存在**（非 P6 改动；server.js/lib/package.json/lock/src-tauri/engine/cli/desktop-client.yml 本轮复核仍为零条目）。处置（放行或等该会话提交）需主会话裁定，实现者无权触碰他会话文件。

### 13.6 Gate 2 收尾修复（2026-12-12 晚，收尾修复会话）：F-RC-P 六轮红的根因在冒烟驱动（两处），应用命中链路无辜

**结论先行**：§19.2 的「路径行真实点击不导航=确定性产品缺陷、需应用侧查命中链路」**不成立**。应用侧（`Views/ProjectListPage.xaml` 三处命中修复、`Views/ProjectListPage.xaml.cs` OnCardClick 守卫）本轮**零改动**；F-RC-P 六轮红的两个根因都在驱动 `tools/smoke-ui/Program.cs`，修复后 F-RC / F-RC-P 全绿（门禁复跑记录见本节末表）。

**根因一：真实点击落点按错误的坐标空间缩放。** 驱动是 Console 工程、无 DPI 声明（缺省未感知）：`GetSystemMetrics`/UIA 矩形都落在 96-DPI 参考视图，而 `RealMouseClick` 的 `SendInput(MOUSEEVENTF_ABSOLUTE)` **不带 `MOUSEEVENTF_VIRTUALDESK`，其 0..65535 只映射主屏物理像素**——落点 = 意图点 ×（主屏物理宽/96 视图虚拟宽, 主屏物理高/96 视图虚拟高）。本机双显示器（主 2560×1440@125% + 副 2560×1600@150%），两次实测因子分别为 ×(2048/3755, 1152/1152) 与 ×(2560/3755, 1440/1152)（期间主屏缩放设置有变化；无论哪组，落点都错）。
实证（驱动意图点 ↔ 应用内 GetCursorPos 实落点）：F-RC 标题点意图 (282,203) 实落 (192,253)——**恰好仍落在卡上所以标题行一直绿**；F-RC-P 的按压实落点离 UIA 目标 ~100px。
修复：`Main` 最前 `SetProcessDpiAwarenessContext(PER_MONITOR_AWARE_V2)`（shcore / `SetProcessDPIAware` 兜底，`DpiAware` 类，声明行打日志）；`RealMouseClick` 归一化加 `MOUSEEVENTF_VIRTUALDESK`（PMv2 下 GetSystemMetrics 76/77/78/79 = 物理像素）。修复后 F-RC 意图 (346,244) 实落 (345,243)（±1px）。
连带保语义：S 段窗口加高 `SetWindowPos(1600×2500)` 原是 96 参考值（OS 按系统缩放换算成物理尺寸），PMv2 下坐标即物理——乘 `DpiAware.SystemScale` 保持每台机器的实际窗口尺寸不变（S23/S26 的采样定标口径不变，见门禁表：复跑值与修复前逐字一致）。

**根因二：返回栈旧页的僵尸节点被当成活卡片。** WinUI Frame 的返回栈保活已离场页面的对象与自动化对等项。从详情返回列表后的头一两秒，`FindFirstDescendant(ByName "smoke-proj")` 查到的卡片可以是**旧列表页节点**——几何冻结在拆离那一刻（驱动侧 dump：卡片 rect=(79,389)；应用内插桩实测活卡片在屏 ~220 一带；按冻结坐标发出的真实点击落在活卡片下方 ~170px 的页面根 `Grid` 上：`src=Grid name=""`、不产生 OnCardClick）。隔离单实例对卡片标题/路径行的真实点击共 8 次全部导航（读取时机晚 ~1s，旧节点已退场）——应用命中链路无辜。
修复：F-RC-P 改为「点击 → 未导航就用**新查到的**元素矩形重试」循环（≤4 次，S26 的 attempt 同口径）；任何一次导航即过，全败才判红（失败消息带各次点击点）。实跑消息自证机制：`attempt1: 点击点(378,456) 导航=False；attempt2: 点击点(378,282) 导航=True`——456=冻结矩形、282=活卡片路径行。

**定位方法与证据链（全部本轮实跑）**：应用侧临时插桩（页面级 `PointerPressed/Released` handledEventsToo=true + OnCardClick 分支日志，`[FRCPPROBE]` 标记）；驱动侧临时 dump（`[FRCPPROBE-DRV]`，F-RC-P 选点前打印 UIA 树全部 smoke-proj 元素矩形）；独立 PowerShell 探针（隔离 HOME/TEMP、端口 47791、独立 Mutex、按自记 PID 收尾）。**消融验证**：

| 驱动状态 | F-RC-P | 证据（本轮实跑） |
|---|---|---|
| 原驱动（无 PMv2 / 无 VIRTUALDESK / 单次点击） | 红 | 检查员独立复跑 + 本轮首轮复跑（按压落在卡片区外） |
| +PMv2 +VIRTUALDESK（坐标已准、仍单次点击） | 红 | 两轮复跑：按压精确落在 UIA 所指点位（±1px），但那是旧页冻结矩形 |
| +重试循环（完整修复） | **绿** | 两轮复跑（attempt1 冻结矩形未导航 → attempt2 活矩形导航） |

**插桩清理**：`Views/ProjectListPage.xaml.cs` 的 `[FRCPPROBE]` 插桩与 OnCardClick 日志已全部移除（两处逐一回退到 §13.4 的逐字节一致态），驱动 dump 块移除；`dotnet build -c Release` 0 警 0 错。

**修复后门禁（本轮实跑）**：

| 检查 | 命令 | 结果 |
|---|---|---|
| 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | exit 0，0 警告 0 错误 |
| 双语串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | exit 0（442 键成对 · 14 条规则通过） |
| Vue 测试 | `npm --prefix engine/gui test` | exit 0（fail 0） |
| Vue 构建 | `cd engine/gui && npm run build` | exit 0（vite built） |
| 发布态冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | exit 0 |
| 元素级冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` | **F-RC / F-RC-P 全绿**（干净构建复跑与带插桩轮一致）；仍红 2 行 = S23（带=[707~761] 最大通道差=140）/ S26（三轮取最大=-1）——与修复前**逐字同值**（仅带位置随截图坐标尺度平移 574×1.25≈707，渲染像素不变），= §11.8⑤ / §19.3 记录在案的像素采样类间歇/驱动限制，非本轮改动面；**本轮四次全量均红（非间歇绿）**，是否按 §11.8⑤ 候选修法调整、以及 gate2 状态改判，候主会话拍板 |
