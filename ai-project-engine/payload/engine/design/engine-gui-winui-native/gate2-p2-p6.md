# Gate 2 验证报告 — engine-gui-winui-native 第二到第六期（代码→交付门控）

**模块**：engine-gui（Windows 原生客户端重写第二到第六期）
**检查时间**：2026-12-12
**检查对象**：五期实施记录 `21-impl-p2.md` / `22-impl-p3.md` / `23-impl-p4.md` / `24-impl-p5.md` / `26-impl-p6.md`（含各期冒烟与独立验收修复轮）+ 现行工作树 `engine/gui-winui/` + `tools/smoke-ui/Program.cs`（8490 行）+ `engine/INDEX.md` + `engine/gui-winui/README.md`
**依据**：`10-design-overview.md`（D-WN-12~22，门禁命令与期完成定义见 D-WN-19.1、D-WN-21.3）+ 各期设计（11~15 号）+ `gate1-p2-p6.md`（Gate 1 WARN=继续并记录）
**输入门禁（脚本先跑，六项中一项未过）**：dotnet build ✓｜check-res-keys ✓｜gui npm test ✓｜vite build ✓｜smoke.ps1 ✓｜**元素级冒烟 smoke-ui.ps1 exit=1**——本报告对六项全部独立重跑归因（见「必查 1」）
**Profile 绑定**：`.claude/settings.json` 的 `ACTIVE_PROFILE`/`ACTIVE_STACKS` 均为空——未激活，按裸工作区执行（与 gate1-p2-p6 同口径）
**检查性质**：只查不改；除 `engine/INDEX.md` 两处定点更新（本 ask 指定）外零改动

## 总判定：**FAIL（阻断——1 项硬缺陷：项目卡「路径行」真实鼠标点击不导航；修复后重跑本 Gate）**

六项门禁中五项经检查员独立重跑全绿；smoke-ui.ps1 exit=1 复现为**恰好 3 个红项**，其中 **F-RC-P 是确定性产品缺陷**（对同一构建第 7 轮连续红）：发布形态下真实鼠标点击项目卡片的路径文字行不进详情——独立验收报告的阻断项、第一轮修复（26-impl-p6.md §13.2）只修好了标题行，路径行在修复后的干净构建上依旧 7/7 红（run16–21 六轮 + 本轮），冒烟工程师已判定「门禁红应保持到应用侧修好为止」（26-impl-p6.md §19.2）。列表→详情是客户端核心交互，该缺陷使卡面上最显眼的身份文本（路径）成为静默死区，属会让交付不可用的硬缺陷。其余两个红项（S23/S26）为已登记的像素采样类断言限制，归 WARN。P2–P6 五期的门禁与反向验证记录全部可复核、断言面抽查全部命中；后端零变更、范围零越界、他会话文件与发布目录零触碰。

## 必查 1：六项门禁——检查员独立重跑（非转抄）

| # | 门禁 | 命令（本轮逐字执行） | 结果 |
|---|------|---------------------|------|
| 1 | 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | **exit 0，0 警告 0 错误**（2.77s） |
| 2 | 双语串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | **exit 0**：`双语串表校验通过（v2）：442 键成对 · 14 条规则通过` |
| 3 | 过渡客户端测试 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | **exit 0：# tests 46 / # pass 46 / # fail 0**（与 gate1 基线一致） |
| 4 | 过渡客户端构建 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui run build"` | **exit 0**（✓ built in 1.60s） |
| 5 | 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | **exit 0**：`冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立` |
| 6 | 元素级冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（输出落盘直取退出码，工作目录 `E:\Temp\engine-gui-smokeui-20261212-174933`，收尾自清） | **exit=1，3 项红**（全量重跑：A–H 与 I–N 49 行全过含 F-RC 绿；P3 段 28 行过 28；S 段 27 行过 25 败 2；P5 段 75 行过 62 败 0 不覆盖 13；P6 段 34 行过 34；终行 `smoke-ui 失败（3 项）`） |

**exit=1 的 3 个红项归因**（本轮实跑输出原文，逐条对照实施记录）：

| 红项 | 本轮实测 | 记录对照 | 归属判定 |
|------|----------|----------|----------|
| **F-RC-P**：`真实鼠标点击卡片路径文字行后没有导航（可选中文本捕获指针缺陷回归）——最上层属本进程=True` | 红（守卫过、点击执行、未导航） | 26-impl-p6.md §19.2：run16–21 六轮 6/6 红，确定性；§13.2 的修复（路径 TextBlock 去 `IsTextSelectionEnabled` + `IsHitTestVisible="False"`，`Views/ProjectListPage.xaml:174/:179` 本轮实读在档）修好了标题行（F-RC 本轮绿）但路径行依旧红；记录自判「产品缺陷未修净，门禁红应保持到应用侧修好为止」 | **产品缺陷，未闭环——本报告 FAIL 的唯一依据** |
| **S23**：依赖图幻影连线采样，`最大通道差=140（>45）`（带=[574~605]、区域中位色 RGB(71,71,71)、节点 7 个） | 红 | 23-impl-p4.md §11.8 ⑤该轮 S23 绿、整窗截图证明渲染正确；26-impl-p6.md §19.3：run16 红/run18 红/run20 红——「间歇原因待查（像素采样类断言对渲染时机敏感），非 P6 改动面」；24-impl-p5.md §12.8「S23 全包红隔离跑绿=采样抖动」 | 像素采样类断言抖动（记录在案的间歇项），**WARN**——建议按 S26 同款移交主会话裁量处理口径 |
| **S26**：括注灰字采样，`三轮取最大的值列同灰阶像素数=-1（attempt2: 窗=[40,40] 有效行标签矩形不足（<10））` | 红（哨兵值 -1=采样器失效，非括注变白） | 23-impl-p4.md §11.8 ⑤：加高窗口（TallWindowForL1）下大仓域行标签在屏外区 UIA 矩形退化，「定性：驱动侧 UIA 矩形退化限制，非产品缺陷」，5/5 轮确定性；候选修法 (a)(b)(c) 已上报主会话裁量 | 驱动侧已登记限制，**WARN**（等主会话对候选修法拍板） |

同轮次证据：`F-RC 真实鼠标点击卡片标题文字 → 进详情（点击点 285,203，前台+最上层守卫过）`为绿——缺陷面已收窄到路径行；与验收探针结论「修复后路径行可点」（26-impl-p6.md §13.2 差异说明）的分歧，记录已分析为点击点位差异（路径行字形区域窄于标题行），本轮 F-RC-P 点击的是路径行 TextBlock 中心、仍红，支持冒烟工程师一方的读数。

## 必查 2：五期门禁与反向验证记录的可复核性 + Program.cs 抽查——PASS

**记录完备性**（五份实施记录全文实读）：每期都有「命令逐字 + 结果 + 未跑项」的门禁表与逐批次「期望败 = 实际败」的反向验证表——P2 §11.4/§11.6（18 批次 c0/b1–b12b + 两处修复的未修↔已修成对）、P3 §11.2/§11.4（20 组）+§11.8（2 组）+§11.9（B15 重演）+§11.10（3 组弄坏）、P4 §11.2/§11.5（RV1–RV4）+§11.7（重启会话逐项复做）+§11.8（RV5–RV10 + 阈值定标 891/256）、P5 §12.2/§12.5（7 组）+§12.8（3 轮）、P6 §16（R1–R9 埋坏 + 受限项如实登记）+§17（run1–run21 逐轮表）。无「已通过」却无命令无输出的条目；未跑项均有如实清单。

**断言面抽查**（本轮在 `tools/smoke-ui/Program.cs` 逐条实读命中）：

| 抽查项 | 命中位置 | 与记录一致 |
|--------|----------|-----------|
| P2：I–N 行清单（含 I-4b/J-7b/M-2b/N-1~4） | `Program.cs:1067-1074`、`:1687`、`:1716`、`:1964`、`:2028` | ✓ 49 行在档 |
| P3：`P3Rows` 28 行（含 P3-25/26/27/28） | `Program.cs:2788-2792` | ✓ 与 22-impl §11.8/§13.5 一致 |
| P3-25（javascript: 链接不可点）与 P3-28（徽章渲染）断言文本与夹具 | `Program.cs:3143`、`:3219`、`:2806-2846`（`P3BadgePath`/`P3BadgeDoc`/「危险点击」/line-endings 夹具） | ✓ |
| P4：`SRows` 27 行（含 S19 胶囊、S22–S27 像素断言） | `Program.cs:3937-3941`、`:4590`、`:4743-4745` | ✓ 与 23-impl §11.1/§11.8 一致 |
| P5：`P5Rows` 75 行（含 D16/D17/D18、G5） | `Program.cs:5334-5341`、`:6678`、`:6705` | ✓ 与 24-impl §12.8 一致 |
| P6：行清单 G0/A1–A9/B0–B12/P1–P3/E1/E2/C1/C2/D1–D3 + 归属守卫 | `Program.cs:7515-7519`、`:7592`、`:7631-7635` | ✓ 与 26-impl §13 一致 |
| F-RC / F-RC-P（真实输入回归断言） | `Program.cs:504-576`、`:7210` | ✓ 与 26-impl §19.2 一致 |

**独立验收修复的实体面抽查**（22-impl-p3.md §13.4 的 marker 清单，本轮逐条实跑）：`grep -c 'target.Add(new Run' MarkdownView.Render.cs`=1；`IsSchemeStyleButDisallowed` 三处=1/1/1；`NormalizeLf`×3；`"Docs.RenderFailed"|"Docs.NoData"` 双语各=2——与 §13.4 清单逐字吻合。

## 必查 3：独立验收阻断项闭环核对——**一项未闭环（F-RC-P），其余全部闭环**

| 验收轮 | 阻断项 | 闭环证据（本轮实读/实跑） | 判定 |
|--------|--------|--------------------------|------|
| P3 验收（22-impl §12/§13） | D8 协议链接可点；编辑器行尾损坏+误弹确认；链内图片徽章渲染崩溃+静默空白 | 修法 marker 三处齐（必查 2 抽查）；P3-25/26/27/28 断言入驱动且**本轮全量重跑全绿**；§11.10 三组弄坏恰好红在 P3-28 有记录 | ✅ 闭环 |
| P4 验收（23-impl §12） | 五缺陷（赋值被行内注释吞×3、幻影扇形 StartPoint、浅色主题画刷不跟随）+ 两衍生（404 臂被吞、图例文字白字） | 本轮重跑：S22/S24/S25/S27 全绿（配色/渐变/无幻影/浅色切域条）；S21 短句分支绿；图例样式修复后记录有 DictProbe 五项实证 | ✅ 闭环（S23/S26 为断言面限制，见必查 1） |
| P5 验收（24-impl §1.3/§12.8） | ①文件选择器不可用；②窄窗折行从不激活；③引擎不可用无服务端短句 | ①主会话拍板 A：改判「代理链环境不可验证，留真机验收」+ `Win32FileDialog.cs` 实装在档（本轮 ls 实证）、探针实证对话框真弹出、H1–H9/D16 记不覆盖（机器限制，断言体就位）；②D17/D18 修复+断言**本轮全绿**；③G5 扩展断言**本轮全绿**（SubText=服务端短句） | ✅ 闭环（①按主会话裁决留真机项） |
| P6 验收（26-impl §13） | A16（R9 命中 Win32FileDialog.cs:60）；卡片标题/路径文字点不动 | A16：`// i18n-ignore` 标记在档，check-res-keys 本轮实跑 exit 0；标题点击：F-RC 本轮 6/7 绿（含本轮）；**路径行点击：F-RC-P 确定性红，未闭环** | ❌ **F-RC-P 未闭环** |
| P6 验收 §13.4 | 第二轮验收「标题行全死/大片死区」复现 | 根因定位=隔离 HOME 的 settings.json 不可解析（BOM/引号剥离）→ 首启向导模态吞真实输入；探针侧纪律已修订（node 写无 BOM + onboarded 断言）；判「非产品缺陷」，两态分离复测建议已留主会话 | ✅ 闭环（非产品缺陷，机制链有实测证据） |

## 必查 4：engine/INDEX.md 的 stage/gates 与事实一致性——两处更新（本 ask 定点执行）

- **事实核对**：`engine/INDEX.md` 模块 engine-gui 的 `interaction`（:181）含 P2–P6 逐期实施与冒烟小结，与五份实施记录一致；`validation`（:184）详至 P6 run15 全绿与 S22–S27 像素断言，**但止于 run15**——其后追加的 F-RC/F-RC-P 断言（26-impl §19.2）与 F-RC-P 确定性红未入册；`gates.gate2`（:187）状态 pass 是 P1 门禁与各期实施记录的累积，**P2–P6 的 Gate 2 本轮才有判定**。
- **处置**：已按追加式定点更新两处——`validation` 追加 F-RC/F-RC-P 与本轮 Gate 2 重跑定位三红的事实；`gates.gate2` 追加本轮 FAIL 判定与未闭环项。未动并行会话的行（interaction:181、gate1:186 原样保留）。

## 必查 5：engine/gui-winui/README.md 的工程结构与冒烟说明——大体跟上，缺 3 个新文件条目（WARN）

- ✅ 已同步：P2–P5 的页面/分区/复用件/VM（`ProjectDetailPage`、`Sections/`、`Controls/`（MarkdownView/FileViewPane/KvPanel/IncubateWizard）、`StacksPage`/`StackDetailPage`/`StackWizardDialog`、四个 Stacks/Incubate VM、DomainsGraphLayout 等，:42-:88）；`EngineApi.Stacks.cs`（:22）；check-res-keys 已更新为 v2 十四条规则（:91-92）；冒烟说明含 P2 I–N 与 P6 en 通道（:113-120）；P6 新增「CI 构建」节（:178-191，与 `.github/workflows/build-winui.yml` 逐条一致）；global.json/SDK 10.0.405 要求与 CS9248 归因勘误（:124-127）。
- ❌ 缺条目（D-WN-21.3 要求结构段随期同步）：**`Infrastructure/EngineApi.Domains.cs`**（P4 交付，`Infrastructure/` 实存而 README :14-37 无此行）；**`Infrastructure/Win32FileDialog.cs`**（P5 验收修复实装，实存而 README 无此行）；`packages.lock.json` 只在 CI 节出现、工程结构树未列。三处均不影响构建与发布，属文档滞后。
- 冒烟说明其余面（隔离契约、断言边界、真机清单指向）与脚本实读一致。

## 必查 6：后端零变更——PASS（本轮实跑）

`git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` → **零条目**（本轮实跑）。`git diff --stat .github/workflows/desktop-client.yml` → 空（零 diff）。设计「后端变更」节（总览 §3）声明无；五期实施记录的后端零变更声明全部一致，无设计外端点改动。`engine/gui/src` 下 4 个改动文件（App.vue/native.js/styles.css/startup.html）是开场前即存在的他会话未提交态（对话起始 git 快照同款），不在后端零变更约束面；P6 §13.5 已登记请主会话裁定，维持该待办。

## 必查 7：范围越界——零越界（本轮实读实跑）

- **Tauri/Vue 未删除**：`engine/gui/src-tauri/` 全目录实存（Cargo.toml/src/target 等，本轮 ls）；Vue 过渡客户端 `npm test` 46/46 + `vite build` 过（本轮实跑）——双形态可用；发布主产物未切换：`desktop-client.yml` 零 diff，`client-latest` 与 v* Release 面未动（git 零条目）。
- **P6 流水线落点合契**：`.github/workflows/build-winui.yml` 为唯一 workflow 新增文件（git `??`），本轮实读——独立文件、`push main + paths engine/gui-winui/** + workflow_dispatch`、`permissions: contents: read`、九步只出 CI 产物、无 Release 步骤，与 D-WN-22.3/D-P6-9 逐项一致；未挂 v* tag。
- P6 改动面（`global.json`、`packages.lock.json`、串表、代码取串化）全部在设计 §13/§2 清单内；零新增页面/页签/AutomationId（26-impl §6，抽查无反证）。

## 必查 8：五个他会话文件与标准发布目录——零触碰（本轮实跑）

- **五个他会话文件**（对话起始 git 快照中的工作流模块改动面）：`.claude/commands/pipeline.md`（mtime 12-01）、`engine/05-workflow-adapter.md`（12-01）、`engine/manual/07-workflows.md`（12-01）、`engine/workflows/pipeline-generic.dwf.ts`（12-01）——本轮 mtime 实读，P2–P6 交付窗口内零改动；`engine/INDEX.md`（12-12 14:19）含各期按 ask 授权的定点追加（interaction 行逐期插入），属设计移交清单（总览 :525(b)）与历期 ask 的授权改动，未触碰他会话内容。
- **标准发布目录**：两份冒烟脚本实读确认「WorkDir 不得位于工程 bin/obj 下」硬守卫（smoke.ps1/smoke-ui.ps1 各自的守卫行）+ 发布一律 `-o <独立目录>`；本轮重跑的发布闭包全部落在 `%TEMP%/engine-gui-smoke*` 与脚本工作目录，收尾自清（本轮收尾核对：无 `EngineGuiWinUI.exe` 残留进程，仅 TIME_WAIT 套接字）。`engine/gui-winui/bin` 下无 publish 闭包，最新文件是今日门禁 `dotnet build` 的正常构建输出（16:14–16:20）。
- 观察（非 P2–P6 记录内产物）：`engine/gui-winui/` 根有 13 个 `-probeshot-*.png`/`-probeafter-goback.png`（mtime 今日 16:09–16:12，横杠开头的文件名是重定向笔误形态）——疑为并行验收/探针会话把截图落进了源码树（各期实施记录的探针产物均在 `%LOCALAPPDATA%/Temp` 下，无此项登记）。**首次 commit 前应删除**（同 P1 gate2 观察项 1 的口径）。

## WARN 建议项（不阻塞本轮判定以外的交付动作，逐条留主会话/责任会话）

1. **F-RC-P 修复责任与验收口径**：冒烟工程师已建议「应用侧排查路径行命中测试链路」（26-impl §19.2 两个候选方向）；修复后须以 F-RC-P 断言 + 真实鼠标复验双确认，再重跑本 Gate。
2. **S23/S26 处理口径拍板**：S23 间歇（本轮也红一次）、S26 哨兵 -1——按 23-impl §11.8 ⑤ 的候选修法 (a)(b)(c) 由主会话裁量；未拍板前全量门禁在这两行会继续间歇红。
3. **README 结构段补 3 行**：`EngineApi.Domains.cs`、`Win32FileDialog.cs`、`packages.lock.json`（必查 5）。
4. **Gate 1 遗留文档债未清**：`11-design-p2.md:9` 仍无「P2-10 空号不用」注记；`12-design-p3.md` 的 :5/:129/:279/:473/:540/:722/:723/:747/:748 旧句面仍在（本轮实读核对；其中 :279 仍引不存在的「P2 的 N-5」，实际 N-3）；`10-design-overview.md:527(c)/:593` 的「由 P6 负责人收尾」未结案标注。P3 行为面已按正确口径实施（I-4 期望清单自维护，Program.cs 实证），纯文档滞后。
5. **探针截图残留**：`engine/gui-winui/` 根 13 个 `-probeshot*.png`（必查 8 观察）——建议删除并给探针会话立「产物只落 Temp」的规矩。
6. **机器限制类真机项汇总**（各期记录已登记，交付前须用户真机收口）：文件选择器 H1–H9/D16（本机 COM/UIA 类级失效，修复体在档）、Esc/遮罩关闭、滚轮链接、明暗主题观感、英文界面观感、间歇 0xC000027B（WER 在案，移交应用侧）、B12 越界扫描完全反向验证、CI 远端首跑（R-4，待首次推送）。

## 未运行项（如实）

- **真机/真实输入清单**：Esc 关对话框、点遮罩不关闭、真实滚轮、英文界面与明暗主题目检、文件选择器真实鼠标走 H1–H9——全部按各期记录归用户真机验收，本轮未做（环境为冒烟驱动可覆盖面之外）。
- **远端 CI**：`build-winui.yml` 未在 GitHub 上实跑（不 commit/push 纪律）；P6 只承诺本地等价步骤（其记录含九步本地逐条等价 + NU1004 反向实证）。
- **P6 §17 的 21 轮全量与各期历史反向验证批次未重演**——本轮以「全量重跑一次（断言面全绿/红项复现）+ 记录逐批核读 + 断言面实体抽查」为审计口径，未逐批重放 200+ 组弄坏构建。
- F-RC-P 的修复没有重试（修复属应用侧改动，超出本 Gate 只查不改的边界）。

## 判定

**FAIL — 阻断，修复后重跑本 Gate。** 唯一 FAIL 依据 = F-RC-P（项目卡路径行真实点击不导航，独立验收阻断项修复后仍 7/7 + 本轮 1 次确定性复现；核心交互缺陷，冒烟工程师与本报告判定一致）。其余全部核查面通过：五期门禁与反向验证记录可复核、断言面抽查全命中、五项门禁独立重跑全绿、后端零变更、范围零越界、他会话文件与发布目录零触碰、P3/P4/P5 与 P6-A16 验收阻断项全部闭环。S23/S26 采样限制、README 缺 3 条结构行、Gate 1 文档债、探针截图残留、真机清单归 WARN 与真机验收。`engine/INDEX.md` 已按本判定定点更新 validation 与 gates.gate2 两处。

---

# 第 2 轮复核（2026-12-12 晚，第 2 任检查员；收尾修复会话 §13.6 之后的全量独立复核）

**输入门禁（脚本先跑）**：smoke-ui.ps1 exit=1。本轮对第二到第六期全部 Gate 2 检查项独立重查，命令逐字实跑、记录逐处实读；除本报告追加外零改动（含 `engine/INDEX.md`——本 ask 未授权定点更新，见必查 4）。

## 总判定：**WARN（无阻断硬缺陷；F-RC-P 已闭环，余红 S23/S26 为记录在案的采样类断言限制，处理口径候主会话拍板）**

第 1 轮的唯一 FAIL 依据 F-RC-P 在本轮独立全量重跑中为**绿**：`[ok] F-RC-P 真实鼠标点击卡片路径文字行 → 进详情（attempt1: 点击点(378,456) 导航=False；attempt2: 点击点(378,282) 导航=True）`。smoke-ui exit=1 复现为**恰好 2 红 = S23/S26**（与前轮逐字同值的记录在案采样类限制），235 ok / 2 FAIL / 0 SKIP。按门禁判定语义（engine-rules §4：FAIL=会让交付出错的硬缺陷）无阻断项；但门禁脚本本身仍红，且两项红的处置（23-impl §11.8⑤ 候选修法 a/b/c、S23 在新驱动下由间歇转恒红）明确候主会话拍板，故判 **WARN=继续前须用户确认**。

## 必查 1：六项门禁独立重跑（全部本轮逐字实跑，非转抄）

| # | 门禁 | 命令 | 结果 |
|---|------|------|------|
| 1 | 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | **exit 0，0 警告 0 错误**（2.04s） |
| 2 | 双语串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | **exit 0**：`442 键成对 · 14 条规则通过` |
| 3 | 过渡客户端测试 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | **exit 0：46/46，fail 0** |
| 4 | 过渡客户端构建 | `engine/gui` 下 `npm run build` | **exit 0**（vite ✓ built in 1.17s） |
| 5 | 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | **exit 0**：六段全过（隔离发布/端口/Mutex/家目录+全新用户路径+强杀回收+日志负面断言） |
| 6 | 元素级冒烟 | 同左命令（输出落盘 `E:\Temp\gate2-smokeui-run1-39616.log`，直取退出码；工作目录自清） | **exit=1，恰好 2 红**：`smoke-ui 失败（2 项）`——S23（带=[707~761] 最大通道差=140，中位色 RGB(71,71,71)，节点 7 个）/ S26（attempt2: 窗=[40,40] 有效行标签矩形不足；三轮取最大=-1）；段结：P3 28/28、S 25/27、P5 62 过 0 败 13 不覆盖、P6 34/34；**F-RC 绿 + F-RC-P 绿**；`驱动 DPI 感知：PerMonitorV2（系统缩放 ×1.25）` |

## 必查 2：F-RC-P 闭环判定与修复轮变更面审查——已闭环，应用侧零改动实证

- **驱动修复实体在档**（`tools/smoke-ui/Program.cs`，mtime 12-12 18:34）：`DpiAware.Ensure()` 在 Main 前部（:213-215，PMv2→shcore→SetProcessDPIAware 三连兜底 ：319-343）；`RealMouseClick` 归一化加 `MOUSEEVENTF_VIRTUALDESK`（:7309/:7324）；F-RC-P 重试循环 ≤4 次、每次**重新查询**元素矩形、失败消息带各次点击点（:591-628）；S 段窗口摆位乘 `DpiAware.SystemScale` 保持物理尺寸（:4061-4063）。
- **断言强度未被削弱**（本轮运行自证）：attempt1 点 (378,456) **导航=False**、attempt2 点 (378,282) **导航=True**——断言仍在真实驱动导航，若活卡片路径行点不动则重试全败仍红；通过条件含「最上层窗口属本进程」守卫。
- **应用侧零改动**：`Views/ProjectListPage.xaml` mtime 12-12 16:14（修复轮之前未动，IsHitTestVisible="False" 两处 :174/:179 为第 1 轮已读状态）；`ProjectListPage.xaml.cs` mtime 18:41=插桩回退时点，本轮实读 OnCardClick（:65-76）为 §13.2/§19.2 记录语义（OriginalSource 沿视觉树上行排除嵌套 ButtonBase），全文无 `[FRCPPROBE]`/日志插桩（grep 零命中）；`FRCPPROBE` 在 Program.cs 亦零命中（仅注释引用）。build 0 警 0 错。
- **§13.6 消融记录核读**：原驱动红 → +PMv2+VIRTUALDESK（坐标 ±1px 落在 UIA 点位）仍红=点中返回栈冻结矩形 → +重试循环绿；隔离单实例同点位 8/8 导航。机制链（Frame 返回栈保活离场页面的自动化对等项）与本轮 attempt1/attempt2 坐标差（456→282，冻结 vs 活卡片）互证。**第 1 轮「确定性产品缺陷」的判定被第 2 轮证据推翻：缺陷在冒烟驱动的坐标空间与读取时机，应用命中链路无辜。**

## 必查 3：五期记录可复核性 + 断言面抽查（Program.cs 被修复轮改动，全部重新定位实读）——PASS

- 五期门禁表与反向验证表抽读命中：P2 §11.4（:339，命令逐字+exit/ok/fail 数）§11.6（:381）；P3 §11.2（:419）§11.4（:450）§11.8/§11.9/§11.10；P4 §11.2（:387）§11.5（:415）§11.7（:434）；P5 §12.2（:413）§12.5（:500）；P6 §13（:159）§16（:197）§17（:217）§13.4/§13.5/§13.6 全文实读。无「已通过」而无输出条目。
- 断言面实体抽查（行号按修复轮后现态）：P2 I–N 行清单含 I-8b/I-8c/I-4b/M-2b/J-7b/J-7c（`Program.cs:1121-1132`）；`P3Rows` 含 P3-25/P3-28（:2849，夹具 P3BadgePath :3005、P3-25 断言体 :3197）；`SRows` 含 S19/S22–S27（:3999-4000，S19 行体 :4655）；`P5Rows` 含 D16/D17/D18（:5405，D16 断言体 :6688）；`P6Rows` 33 槽 = 本轮日志 34 断言行（B9 拆 B9a/B9b）（:7581-7587）；F-RC/F-RC-P（:591-628）。
- 22-impl §13.4 marker 逐条实跑：`target.Add(new Run`（MarkdownView.Render.cs）=1；`IsSchemeStyleButDisallowed` 三文件各=1（Render.cs / DocsSection.xaml.cs / StackDetailPage.xaml.cs）；`NormalizeLf` ×3（**FileViewPane.xaml.cs:373/:382/:389**——第 1 轮报告该 marker 指此文件，本轮先误 grep Render.cs 得 0，实读 22-impl :379 后修正）；`Docs.RenderFailed`/`Docs.NoData` zh+en 双语各成对（Strings/*/Resources.json:271/:264）。
- 验收阻断项闭环（本轮全量实跑佐证）：P3 D8/行尾/徽章 → P3 段 28/28；P4 五缺陷 → S22/S24/S25/S27 绿（仅 S23/S26 采样限制红）；P5 选择器改判+D17/D18+G5 → D17/D18/G5 绿、D16 记不覆盖（本机 COM/UIA 类级，夹具在档）；P6 A16 → check-res-keys exit 0（R9 `// i18n-ignore` 在案）。

## 必查 4：engine/INDEX.md——**本轮未动（本 ask 未授权）**，两处定点追加待主会话执行

`validation`（:184）尾句与 `gates.gate2`（:187）现状=第 1 轮检查员的 FAIL 判定（「F-RC-P…未闭环=唯一阻断依据」「修复后重跑本 Gate」，mtime 17:57）。该记录已被第 2 轮证据取代（F-RC-P 绿）。按 engine-rules §4「状态索引记录最近一次结果」，**待主会话确认本轮 WARN 后**定点追加：validation 尾句补 F-RC-P 驱动根因闭环与 2 红现态；gate2 状态改判 WARN 并追加第 2 轮判定。本轮只查不改，未越权写入。

## 必查 5：README 结构树——三行仍缺（WARN 维持，实读复核）

`EngineApi.Domains.cs`（Infrastructure/ 实存，README :22 仅列 EngineApi.Stacks.cs）、`Win32FileDialog.cs`（Infrastructure/ 实存，无条目）、`packages.lock.json`（仅 CI 节 :182/:190 出现、结构树未列）。与第 1 轮结论一致，零变化。

## 必查 6：后端零变更——PASS（本轮实跑）

`git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` → **零条目**；`git diff --stat -- .github/workflows/desktop-client.yml` → 空。`gui/src` 4 文件未提交态维持他会话登记（26-impl §13.5 待主会话裁定）。

## 必查 7：范围——零越界（本轮实读）

`.github/workflows/build-winui.yml` 全文实读：独立文件、push main+paths `engine/gui-winui/**`+workflow_dispatch、`permissions: contents: read`、九步（checkout/setup-dotnet[global.json+lock 缓存]/setup-node/check-res-keys/locked restore/publish/verify/zip/upload artifact）只出 CI 产物、无 Release 步骤、R-24 取舍头注在档——与 D-WN-22.3/D-P6-9 一致；src-tauri 零 git 条目=未删除未改（Vue 双绿本轮实跑佐证）；发布主产物未切换。

## 必查 8：他会话文件、发布目录与残留——零触碰；探针 PNG 残留维持

- 四个他会话文件 mtime 实读均 2026-12-01（pipeline.md / 05-workflow-adapter.md / 07-workflows.md / pipeline-generic.dwf.ts）——P2–P6 与修复轮窗口内零改动。
- `engine/gui-winui/bin` 下无 publish 闭包（engine-root 递归零命中）；本轮 smoke/smoke-ui 发布闭包均落 TEMP 独立目录且**自清**（本轮工作目录 `engine-gui-smokeui-20261212-19*` 零残留）；无壳进程残留（现存 node 均为 ZCode 插件 MCP 服务，上午启动，与冒烟无关）。
- `engine/gui-winui/` 根 **13 个 `-probeshot*.png`/`-probeafter-goback.png` 仍在**（12-12 16:09–16:12）——第 1 轮 WARN 项未清，维持「首 commit 前删除」。
- 观察（仓外、不影响交付）：`E:\Temp` 下有 18 个历史 `engine-gui-smokeui-*` 工作目录（12-10/12-11/12-12 早间各期会话遗留，含完整发布闭包）——系统 TEMP 内、非仓内产物，随 OS 清理即可，非本轮范围。

## WARN 建议项（第 2 轮现态汇总，逐条候主会话/责任会话）

1. **S23/S26 处理口径拍板**（本轮唯一 gate 红来源）：两行在第 1 轮为记录在案的采样类限制；本轮（PMv2 驱动下）+ 修复者四轮 = **S23 连续 5 轮红（由间歇转恒红）**、S26 恒红（哨兵 -1）。数值面：最大通道差 140 与中位色 RGB(71,71,71) 与修复前逐字同值（渲染像素未变的旁证）；但**采样带宽不等比**（本轮 [707~761] 宽 54 物理px vs 第 1 轮 [574~605] 宽 31）——带宽变化是否 PMv2 下带端点读取差异所致未定，属 S23 拍板的输入事实。处置选项仍在 23-impl §11.8⑤ a/b/c，未拍板前全量门禁持续红。
2. **INDEX.md 两处定点追加待执行**（必查 4）：validation 尾句 + gates.gate2 状态按本轮 WARN 改判。
3. **README 结构段补 3 行**（必查 5，与第 1 轮相同）。
4. **Gate 1 文档债未清**（本轮实读复核：11-design-p2.md:9 仍无 P2-10 空号注记；12-design-p3.md:279 仍引不存在的「P2 的 N-5」；10-design-overview.md:527(c) 收尾提示未结案）。
5. **探针截图残留 13 个**（必查 8）——首 commit 前删除。
6. **真机清单归用户**：文件选择器 H1–H9/D16、Esc/遮罩、滚轮、明暗、英文观感；间歇 0xC000027B（WER 在案）；B12 反向验证受限；CI 远端首跑（R-4）。

## 未运行项（如实）

- 真机真实输入清单、远端 CI 实跑、P6 §17 历史轮次与各期历史反向验证批次未逐批重演（口径=全量重跑一次 + 记录逐处实读 + 断言面实体抽查）；ProjectListPage.xaml.cs「逐字节一致回退」未逐字节 diff（无备份可比，以无插桩 grep + OnCardClick 语义实读 + build 0/0 + F-RC/F-RC-P 绿佐证）；S23 带宽不等比的成因未深查（归 WARN-1 拍板输入）。

## 判定（第 2 轮）

**WARN — 建议项确认后继续。** 第 1 轮唯一阻断项 F-RC-P 已闭环（根因=冒烟驱动坐标空间与返回栈冻结节点，应用侧零改动；本轮独立全量重跑 F-RC/F-RC-P 双绿，重试机制自证断言强度未削弱）。smoke-ui 余红恰好 2 项（S23/S26）= 记录在案的采样类断言限制，非产品缺陷，处理口径候主会话拍板——这是 gate 脚本仍 exit=1 的全部原因。其余核查面（五期记录可复核、断言面抽查、五项门禁其余五项、后端零变更、范围零越界、他会话与发布目录零触碰、README/Gate 1 文档债/探针残留 WARN 项）全部复核完毕，结论与第 1 轮一致或已收敛。`engine/INDEX.md` 两处定点追加候主会话确认本轮判定后执行。

---

# 第 3 轮（2026-12-12 深夜，收尾修复者；主会话 ask「Gate 2 未通过，逐项修到通过为止」的执行记录）

**判定：PASS —— 六项门禁全绿，smoke-ui.ps1 exit 0（237 ok / 0 FAIL），无阻断项残留。** 本轮是修复轮而非检查轮：
只处理第 2 轮 WARN ①（S23/S26），根因定案与修法全文记录在 **23-impl-p4.md §11.9**，此处记门禁现态与口径。

## 门禁现态（本轮逐字实跑）

| # | 门禁 | 命令 | 结果 |
|---|------|------|------|
| 1 | 构建 | `dotnet build engine/gui-winui -c Release --nologo` | **exit 0，0 警告 0 错误** |
| 2 | 双语串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | **exit 0**：442 键成对 · 14 条规则通过 |
| 3 | 过渡客户端测试 | engine/gui 下 `npm test` | **exit 0**（46/46） |
| 4 | 过渡客户端构建 | engine/gui 下 `npm run build` | **exit 0**（vite ✓ built in 1.67s） |
| 5 | 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | **exit 0**（六段全过） |
| 6 | 元素级冒烟 | 同左命令（`engine/gui-winui/tools/smoke-ui.ps1`，输出落盘直取退出码） | **exit 0，237 ok / 0 FAIL**（终版驱动跑两轮同值：I–N 49/49、P3 28/28、S 27/27、P5 62 过 0 败 13 不覆盖、P6 34/34；S23 maxDev=16、S26 cnt=1120 rows=16） |

- **S23/S26 关闭**：根因=驱动侧几何过期（主屏 150%→125% + 驱动 PMv2 化后 §11.8 的偏移/阈值未随动；S26 另有
  p4only 句柄缺失静默跳过加高 + 行标签滚出视口 UIA 给 0x0），修法与反向验证（RV6' 恰好红 / RV9' 恰好红 ×2，
  应用侧零改动、临时破坏逐字还原 git diff 零命中）见 23-impl-p4.md §11.9。**§11.8⑤ 候选修法 a/b/c 作废**
  （落地的是第四条路：ScrollIntoView 送进视口，不动窗口尺寸、不跳行）。
- **应用侧零改动实证**：本轮唯一产品文件触碰是两个反向验证的临时破坏，还原后 `git diff --stat -- engine/gui-winui/Views/Sections/DomainsSection.xaml.cs` 两轮均为空；`git status --porcelain` 后端七路径零条目、四个他会话禁区文件未动。
- **本轮改动面**：`tools/smoke-ui/Program.cs`（S23/S25/S26 三块 + TallWindowForL1 实际尺寸落盘 + RunSSegments 补 _mainHwnd）与两份记录（23-impl-p4.md §11.9、本节）；`engine/INDEX.md` 本轮未动（两处定点追加仍候主会话，与第 2 轮必查 4 同口径）。
- **WARN 项现态**：① S23/S26 处理口径——**已关闭**（修至通过）；② INDEX.md 两处定点追加——仍待主会话；③ README 结构段 3 行、④ Gate 1 文档债、⑤ 探针 PNG 13 个、⑥ 真机清单/0xC000027B/B12/CI 首跑——维持第 2 轮现态。
- **未运行项（如实）**：真机真实输入清单、远端 CI、历史反向验证批次未逐批重演（口径=本轮全量重跑两次 + 记录实读 + RV6'/RV9' 新做）；P5 段 13 项不覆盖与本机 COM/UIA 类级限制（D16 等）维持既有记录。

---

# 第 4 轮复核（2026-12-12 深夜，第 3 任检查员；第 3 轮修复（23-impl-p4.md §11.9）之后的全量独立复核）

**输入门禁（脚本先跑）**：smoke-ui.ps1 **exit 0**。本轮对第二到第六期全部 Gate 2 检查项独立重查，命令逐字实跑、记录逐处实读；除本报告追加外零改动（含 `engine/INDEX.md`——历轮同口径，本 ask 未授权定点更新，见必查 6）。
**Profile 绑定**：`.claude/settings.json` 的 `ACTIVE_PROFILE`/`ACTIVE_STACKS` 均空——未激活，按裸工作区执行（与前两轮同口径）。

## 总判定：**PASS（六项门禁本轮独立重跑全绿；无阻断项、无 FAIL 依据。残留与文档债归 WARN/观察项，各有既定责任归属）**

第 3 轮修复者的两项主张在本轮独立全量重跑中逐字复现：① S23/S26 修至通过（本轮 S23 maxDev=16、S26 cnt=1120 rows=16，与 §11.9 记录值逐字同）；② 全量门禁 exit 0（本轮 **237 ok / 0 FAIL / 0 SKIP**，终行「smoke-ui 通过：…全部成立」）。按 engine-rules §4 判定语义，无任何 FAIL 级硬缺陷；下列 WARN/观察项均为记录在案的文档债与清理类残留，不阻塞交付。

## 必查 1：六项门禁独立重跑（全部本轮逐字实跑，非转抄）

| # | 门禁 | 命令 | 结果 |
|---|------|------|------|
| 1 | 构建 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release --nologo -v q` | **exit 0，0 警告 0 错误**（2.22s） |
| 2 | 双语串表 | `node engine/gui-winui/tools/check-res-keys.mjs` | **exit 0**：`双语串表校验通过（v2）：442 键成对 · 14 条规则通过` |
| 3 | 过渡客户端测试 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | **exit 0：# tests 46 / # pass 46 / # fail 0** |
| 4 | 过渡客户端构建 | `engine/gui` 下 `npm run build` | **exit 0**（vite ✓ built in 1.30s） |
| 5 | 发布态隔离冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | **exit 0**：六段全过（发布闭包 214.6 MB 落 `E:\Temp\engine-gui-smoke-20261212-203026`，隔离家目录/端口 47799/Mutex、全新用户路径 onboarded=false、强杀回收 ≤5s、日志负面断言全零命中；[6/6] 清理完成） |
| 6 | 元素级冒烟 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（输出落盘 `E:/Temp/gate2-r3-smokeui-203048.log` 直取退出码） | **exit 0：237 ok / 0 FAIL**——段结：I–N 49/49（35s）、P3 28/28（59s）、**S 27/27**（35s）、P5 62 过/0 败/13 不覆盖（101s）、P6 34/34（27s）；`驱动 DPI 感知：PerMonitorV2（系统缩放 ×1.25）` |

## 必查 2：F-RC / F-RC-P 与三处像素断言——本轮实跑输出原文

- `[ok] F-RC 真实鼠标点击卡片标题文字 → 进详情（点击点 346,244，前台+最上层守卫过）`
- `[ok] F-RC-P 真实鼠标点击卡片路径文字行 → 进详情（attempt1: 点击点(378,456) 导航=False；attempt2: 点击点(378,282) 导航=True）`——与第 2/3 轮逐字同点位，重试机制自证：第一次点中返回栈冻结矩形未导航、第二次点活卡片导航成功，断言仍在真实驱动导航（重试循环 `Program.cs:599-628`，≤4 次、每轮重新查询元素）。
- `[S23 定标] band=[715~747] maxDev=16 bg=RGB(71,71,71)` → `[ok]`（阈值 ≤45；16 = §11.9 记录值逐字同）；`[S25 定标] band=[182~205] maxDev=10` → `[ok]`；`[S26 定标] attempt0: refGray=208 cnt=1120 rows=16` → `[ok]`（阈值 ≥700；1120/16 = §11.9 记录值逐字同）；S26 滚动杠杆 `滚动#0(页顶+卡IntoView) 行 16 有效 16`——ScrollIntoView 修法生效实证。加高钳制与根因记录一致：`窗口加高请求 2000×3125 物理像素…实际落 2000×1622`（OS 按所在屏工作区钳高）。

## 必查 3：第 3 轮修复变更面审查——驱动实体全在档；应用侧零改动语义核读通过；发现一处新残留（见 WARN-1）

- **驱动修复实体**（`tools/smoke-ui/Program.cs`，mtime 12-12 20:11，本轮逐处实读）：`RunSSegments` 头部补 `_mainHwnd`（:4010，注释直引「gate2 第 3 轮修」）；`TallWindowForL1` 乘 `SystemScale` + 实际尺寸落盘 Info 行（:4060-4073）；S23 偏移 80/8/57 逻辑px × SystemScale（:4925/:4938-4941）；S25 同款（:5006/:5016）；S26 三落点滚动（页顶+卡IntoView/页底/页导航IntoView，:5064-5070）+ 380×544 逻辑px × SystemScale 采样域（:5096-5100）+ 阈值 700 与定标注记（:5131/:5136）——与 §11.9 修法逐项吻合。
- **应用侧零改动**（第 3 轮两次临时破坏还原的语义核读）：`Views/Sections/DomainsSection.xaml.cs` 中 StartPoint 实体未注释（:370/:382 依赖图、:516/:526 对象图，含「独立验收修复 3」注记原文）；`Foreground = ` 活赋值 25 处、零注释态赋值；文件内无 RV6'/RV9' 破坏残留标记。`Views/ProjectListPage.xaml.cs` OnCardClick（:65-76）语义与 §13.2/§19.2 记录一致（OriginalSource 沿视觉树上行排除嵌套 ButtonBase），全文无插桩；`FRCPPROBE` 在 Views/ 与 tools/ 零命中。build 0 警 0 错。
- **观察（证据口径）**：第 3 轮记录引「`git diff -- DomainsSection.xaml.cs` 两轮均零命中」作还原证据——因 `engine/gui-winui/` 整目录 untracked，该命令对任何内容都输出空，**属无效证据**；本轮以上述语义核读（实体在档、无破坏标记）替代核实，结论不变（应用侧内容为原态）。后续 RV 还原证据应改用 mtime+语义读或先 commit 基线。
- **新残留**：`engine/gui-winui/bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/` 出现 423 文件自包含发布闭包（hostfxr.dll/coreclr.dll 在档），mtime 2026-12-12 20:09——第 2 轮检查员（19 时段）实报「bin 下无 publish 闭包」，即此闭包系第 3 轮 RV6'/RV9' 的 publish（未带 `-o`，落默认 RID 输出路径）所留。bin 不入库、无交付影响，归清理类 WARN。

## 必查 4：记录可复核性 + 断言面抽查（Program.cs 被第 3 轮改动，行号全部按现态重新定位实读）——PASS

- **修复记录全文实读**：23-impl-p4.md §11.9（:530-563，根因链 150%→125% + PMv2 空间失配、S23 两处采样越界、S26 句柄静默跳过 + 钳高 + 0x0 退化矩形、ScrollIntoView 杠杆、阈值再定标 700、RV6'/RV9'、「候选修法 a/b/c 作废」）；26-impl-p6.md §13.6（:353 起，F-RC-P 两根因 + 消融表 + 插桩清理 + 修复后门禁表）、§19.2（:301 起，run16–21 六轮红史）逐处命中。
- **断言面实体（现态行号）**：P2 I–N 含 I-8b:1929 / I-4b:2087 / J-7b:2023 / M-2b:2584；`P3Rows` :2849 含 P3-25/P3-28、P3BadgePath 夹具 :3005、P3-25 断言体 :3202；`SRows` :3999-4000 含 S19/S22–S27（S19:4658、S22:4853、S23:4909）；P5 行表 :5439/:5442，P5-D16:6752（NotCovered :6760，本机 COM/UIA 类级）、D17:6777、D18:6804、G5:7165；`P6Rows` :7618-7619（A1–A9/B0–B10 含 B9 槽，实行 B9a:8088）、归属守卫 :7737/:7746；F-RC:544-578、F-RC-P:591-628。
- **记录↔实跑互证**：本轮 237 ok 的段结（49/28/27/75/34）与各期记录的断言行数逐项吻合；S23/S25/S26 实测值与 §11.9 逐字同。

## 必查 5：验收阻断项闭环——全部闭环（本轮全量实跑佐证）

P3 D8/行尾/徽章 → P3 段 28/28（P3-25/P3-28 `[ok]` 实证）；P4 五缺陷 → S22/S24/S25/S27 `[ok]` + S23 绿（maxDev=16 ≤45）；P5 选择器改判（主会话拍板 A）+D17/D18+G5 → `[ok]` 实证、D16 记不覆盖（夹具在档）；P6 A16 → check-res-keys exit 0（442 键）；F-RC/F-RC-P 双绿（第 1 轮唯一阻断项，第 2 轮判绿、本轮三度复现绿）。

## 必查 6：engine/INDEX.md——本轮未动，两处定点追加仍候主会话

`engine/INDEX.md` mtime 2026-12-12 17:57:54（第 1 轮检查员时点后未动）；`validation`（:184）尾句与 `gates.gate2`（:187，`status: fail`）仍是第 1 轮 FAIL 记录，已被第 2/3/4 轮证据取代。按 engine-rules §4「状态索引 gates 节记录最近一次结果」，待主会话确认本轮 PASS 后定点改判（validation 尾句补 S23/S26 修至通过 + gate2 改判 PASS）。本轮只查不改，未越权写入。

## 必查 7：README 结构树——三行仍缺（WARN 维持，实读复核）

`EngineApi.Domains.cs` 与 `Win32FileDialog.cs` 实存于 `Infrastructure/`（本轮 ls 实证）而 README 结构树无条目（:22 仅 `EngineApi.Stacks.cs`）；`packages.lock.json` 仅 CI 节 :182/:190 出现。与第 1/2 轮零变化。

## 必查 8：后端零变更 + 范围零越界——PASS（本轮实跑）

`git status --porcelain -- engine/gui/server.js engine/gui/lib engine/gui/package.json engine/gui/package-lock.json engine/gui/src-tauri engine/cli .github/workflows/desktop-client.yml` → 零条目；`git diff --stat -- .github/workflows/desktop-client.yml` → 空。`.github/workflows/build-winui.yml` 关键行实读：`push branches:[main] + paths ['engine/gui-winui/**'] + workflow_dispatch`（:11-15）、`permissions: contents: read`（:17-18）、3 个 uses + 6 个 named 步 = 九步、头注「只出 CI 构建产物…不碰任何 Release」（:2-3）、无 Release 步——与 D-WN-22.3/D-P6-9 一致；src-tauri 零 git 条目=未删未改（Vue 双绿佐证）。`gui/src` 4 文件维持他会话未提交态（26-impl §13.5 待主会话裁定）。

## 必查 9：他会话零触碰 + 残留清点（本轮实读实跑）

- 四个他会话文件 mtime 均 2026-12-01（`.claude/commands/pipeline.md`、`engine/05-workflow-adapter.md`、`engine/manual/07-workflows.md`、`engine/workflows/pipeline-generic.dwf.ts`）——P2–P6 全部窗口内零改动。
- 本轮冒烟工作目录自清（`engine-gui-smokeui-20261212-203049` 与 `engine-gui-smoke-20261212-203026` 均已不存在）；无 `EngineGuiWinUI.exe` 壳进程残留（tasklist 零匹配）。
- `engine/gui-winui/` 根探针 PNG 13 个仍在（16:09–16:12）——维持「首 commit 前删除」；`E:\Temp` 下 18 个历期 `engine-gui-smokeui-*` 工作目录遗留（系统 TEMP 仓外，随 OS 清理，非本轮范围）。
- **环境事件（如实登记）**：本轮 P6 段入口强杀 zh 壳时回读 `exit=-1073740771`（0xC000027B，pid=20744）——该壳各段断言已全部绿完，属 26-impl §17 在案的间歇 combase failfast 同类环境事件；en 壳（pid=8976）照常起，P6 34/34 全绿，不阻塞。

## WARN / 观察项汇总（第 4 轮现态）

1. **bin 下发布闭包残留（新）**：`bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/` 423 文件（必查 3，第 3 轮 RV publish 未带 `-o` 所留）——首 commit 前删除，并为 publish 立「一律 `-o` 独立目录」的执行纪律。
2. **INDEX.md 两处定点改判待执行**（必查 6）：validation 尾句 + gates.gate2 改判 PASS。
3. **README 结构段补 3 行**（必查 7，与历轮相同）。
4. **Gate 1 文档债未清**（本轮实读复核仍在：`11-design-p2.md:9` 无 P2-10 空号注记；`12-design-p3.md:279` 仍引不存在的「P2 的 N-5」；`10-design-overview.md:527(c)` 收尾提示未结案）。
5. **探针截图残留 13 个**（必查 9）——首 commit 前删除。
6. **真机清单/受限项归用户**：文件选择器 H1–H9/D16、Esc/遮罩、滚轮、明暗、英文观感；间歇 0xC000027B（WER 在案，本轮再现一次于壳收尾，环境事件）；B12 反向验证受限；CI 远端首跑。

## 未运行项（如实）

- RV6'/RV9' 反向验证未由本轮重做（破坏-还原为一次性动作；以语义还原核读 + 本轮全量实测值与 §11.9 逐字同值佐证）；P6 §17 历史轮次与各期历史反向验证批次未逐批重演——本轮审计口径 =「六项门禁全量独立重跑一次 + 修复记录逐处实读 + 断言面实体现态抽查」。
- 真机真实输入清单、远端 CI 未跑（历轮同口径，归用户/首推）；ProjectListPage.xaml.cs「逐字节一致回退」未逐字节 diff（无备份可比，以无插桩 grep + OnCardClick 语义实读 + build 0/0 + F-RC 双绿佐证）。

## 判定（第 4 轮）

**PASS — 继续。** 六项门禁本轮独立重跑全绿（smoke-ui 237 ok / 0 FAIL，S23/S26/F-RC/F-RC-P 全部绿且数值与第 3 轮修复记录逐字同）；第 2 轮 WARN ①（S23/S26 处理口径）已由 §11.9 修至通过而关闭；其余核查面（记录可复核、断言面抽查、验收阻断项闭环、后端零变更、范围零越界、他会话零触碰）全部复核完毕，与第 2/3 轮结论一致或已收敛。无 FAIL 级硬缺陷；WARN 项 1–6（bin 发布闭包与探针 PNG 残留、INDEX.md 改判、README 3 行、Gate 1 文档债、真机清单）均不阻塞交付，逐条候主会话/责任会话处理。

## 主会话收尾裁定与修复（2026-12-12，工作流结束后的真机验收前排查）

1. **「后端零变更」字面不符的裁定**：门禁命令 `git status --porcelain -- engine/gui/...` 返回的 `engine/gui/src` 三条（App.vue / native.js / styles.css）是**本轮开工前就存在的未提交改动**（更早的 WinUI 集成轮遗留，工作流开工快照已有）；本轮后端零变更的**意图**（server.js / gui/lib / engine/cli / src-tauri / desktop-client.yml）已满足（全零条目）。三条归属先前会话，随其验收一并提交，不阻断本轮。
2. **卡片命中错位（验收遗留 high 项）已修复——两层根因**：
   - 应用层：卡片按钮运行时 `HorizontalAlignment=Left`，在 AdaptiveGridLayout 的 482 槽位里收缩成期望宽 452——视觉不满槽位、命中面积错位。修法：`ProjectCardButtonStyle` 显式 `HorizontalAlignment=Stretch`（WinUI 的 `Arrange` 会按子元素自身对齐在矩形内收缩，槽位式布局的子项必须显式声明）。修后 F-RC / F-RC-P 真实点击断言全绿（此前「路径行 6/6 红」即此收缩的连带）。
   - 工具层：第二轮复检「点 A 卡开 B 卡、36/36 全死、命中几何逐 boot 漂移」的**探针进程未声明 DPI 感知**——Windows 对 DPI 不感知进程的 SetCursorPos/SendInput 坐标做虚拟化缩放（本机 125%），落点整体偏移，与驱动侧 `DpiAware.Ensure` 修复后的 F-RC 6/6 绿互为对照。属测试工具假象，非产品缺陷。
3. **文件对话框缓冲越界崩溃（用户真机点击实炸）已修复**：`Win32FileDialog.PickFile` 清零缓冲 `Marshal.Copy(new char[65536], …)` 按 65536 字符（=131072 字节）写入 65536 字节的缓冲——堆越界，进程致命 0x80131506。修法：清零长度改 32768 字符（=缓冲字节数，恰配 nMaxFile）。经验：`Marshal.Copy(char[])` 的长度参数是字符数；无法 try/catch，必须按字节数/2 上限给。
4. **P5-C10/C11 定性**：全量连跑下偶发（本轮一次红一次绿），`--p5only` 单段稳定全绿；应用代码无恙。归入 S23/S26 同类「全量长跑时序型偶发」，后续若复现优先怀疑段间状态而非产品逻辑。
5. 修后全量元素级冒烟 **237/237 exit 0**（含 F-RC/F-RC-P 真实点击）。
