# Gate 1 验证报告 — engine-gui-winui-native（设计→实施门控）

**模块**：engine-gui（原生客户端重写第一期）
**检查时间**：2026-12-10
**检查对象**：`engine/design/engine-gui-winui-native/00-roadmap.md` v1.0 + `00-decisions.md` v1.0（D-WN-1~11）
**检查人**：门控检查员（独立于设计轮，只查不改）
**规则层**：G1-01~11 唯一编号源（`.claude/rules/engine-rules.md` §二）；本轮六必查/八必查映射入 G1 表并在「门控专项对账」节逐项展开。

## 总判定：**WARN（继续并记录）**

八项必查全部通过；一项实施前修订与四处次要勘误记入本报告（见「WARN 修订项」节），均不阻塞设计进入实施轮——三缺陷根因、根治方向与验证办法全部成立，且其中缺陷 2 的根治机制在本机端到端实证。

## 逐项检查（G1-01~G1-11）

| 编号 | 检查项 | 结果 | 说明 |
|------|--------|------|------|
| G1-01 | 架构文档与模块设计一致 | PASS | 考古表 14 文件全部实存，行数逐项核对（见专项对账 #1）；行级引用 15 处精确命中；本轮改动面（原地改造 gui-winui、server.js/cli 零变更）与「单后端多客户端」架构自洽 |
| G1-02 | PRD 覆盖业务场景和角色 | PASS | 角色=引擎维护者（单用户本地工具）；D0 定案六项（全原生/保留 Node 后端/图表文档原生重绘/macOS-Linux 路线/过渡期 Tauri+Vue/WARN-FAIL 口径）与三缺陷根治 mandate 逐项落 D-WN-1~11 + roadmap §1~§8 |
| G1-03 | API 设计完整 | PASS | 本轮零新增 REST 端点（后端零变更定案）；消费面=server.js 既有 ROUTES（roadmap §9 契约清单，server.js:261-650 实读核对，:720 缺省 47730/:722 `--port` 均命中）；契约纪律（字段只增不删、错误 `{ok:false,error}`+statusCode、端点不足走显式决策）在 §9 明文 |
| G1-04 | 交互设计覆盖页面类型 | PASS | P1 四页+首启向导（列表/表单/设置/关于=本类型全集，详情页显式留空待 P2，D-WN-6 显式决策防占位）；MenuBar 命令面 + NavigationView Top 页签 + Frame 导航模型（D-WN-1） |
| G1-05 | API 字段与交互规格字段对齐 | PASS | 文案与 IA 事实源=zh-CN.mjs（427 行实读，:59 空态文案逐字命中；en.mjs 427 行成对）；API 字段与 server.js 实读对齐（settings PUT 键集 :361-412、错误消息服务端 i18n :405-408） |
| G1-06 | 状态机定义完整 | PASS | 壳生命周期状态完备：探活复用｜spawn→≤20s 轮询→就绪｜错误态（InfoBar+重试/退出）；强杀路径=Job KILL_ON_JOB_CLOSE 兜底 + 优雅 Kill(entireProcessTree)；首启向导三步→onboarded=true 终态（D-WN-6/OnboardingModal.vue:40-44 同构实读） |
| G1-07 | 枚举统一无冲突 | N/A | 无枚举变更（零新增端点/零后端变更） |
| G1-08 | 接口路径规范 | N/A | 零新增接口（消费既有 `/api/*`，路径沿 server.js 现状） |
| G1-09 | 设计文档 changelog 已填写 | PASS | 两文档头部属性表（版本 v1.0/日期/形态/输入/决策细节指针）即变更记录；与 shell 轮同形态先例（Gate 1 PASS）口径一致 |
| G1-10 | 状态索引模块状态已更新 | PASS | INDEX.md:142-146 design 索引条目在档（status: partial=设计归档，如实）；本轮 Gate 1 结果按追加式记入该条 note 与 engine-gui 模块 gate1 note |
| G1-11 | 跨阶段模型一致性 | PASS | 考古→决策→风险三段闭环无漂移：三缺陷各自 根因实证（0.2 节）→根治决策（D-WN-4/D-WN-3/D-WN-1）→验证（D-WN-9 断言 5/6+真机复核三项）→风险行（D-WN-11 前两行）四点对齐；roadmap P1 范围 ↔ D-WN-1~11 逐项对应；过渡期保留（D-WN-8）↔ P6 退役清单 ↔ D-WN-10 发布不切换互洽；后端零变更定案 ↔ server.js:722 `--port` 现状实读吻合 |

**统计**：PASS 9 / N/A 2 / FAIL 0（N/A 均为「零后端变更」属性豁免）

## 门控专项对账（本轮八必查）

### 1. 现状考古有据 — PASS

全部引用经本轮独立实读/实跑核对：

- **行数逐项核对**（`wc -l`）：EngineGuiWinUI.csproj 52 ✓、ServerHost.cs 180 ✓、MainWindow.xaml 44 / MainWindow.xaml.cs 273 ✓、SingleInstance.cs 95 ✓、Program.cs 18 ✓、server.js 745 ✓、engine.js 109 ✓、ListView.vue 128 ✓、SettingsView.vue 182 ✓、AboutView.vue 49 ✓、AddView.vue 105 ✓、zh-CN.mjs 427 ✓、native.js 123 ✓、App.vue 179 ✓、DetailView.vue 160 ✓（roadmap §3 引用命中）。两处 ±1：registry.js 实 84（文档 85）、OnboardingModal.vue 实 112（文档 113）——尾行计数差级，内容事实不受影响。
- **行级引用命中**（`sed -n` 实读）：csproj:40-50 publish 闭包 ItemGroup（无 engine-manifest.json/engine/cli/profiles，缺陷1 布局根因）✓；ServerHost.cs:127-150 结构体三处错误（IoInfo 在前 :145-146、IoCounters 误用 :147-148、UELimitFlags UIntPtr :139）✓、:173 SetInformationJobObject 失败先于 :176 AssignProcessToJobObject return false ✓、:167-179 AssignKillOnClose ✓；MainWindow.xaml.cs:192 `TryGetInt64` 逐字 ✓、:213-220 FolderPicker+InitializeWithWindow ✓、:65-73 标题栏配色 ✓；native.js:22 `const id = \`c${++seq}\`` 逐字 ✓；server.js:20 require('../cli/lib/i18n') ✓、:261 `const ROUTES = [` ✓、:720 缺省 47730 ✓、:722 `--port` ✓、:730-733 EADDRINUSE→exit 1 ✓、:333-335 overview getCore 失败 5xx ✓、:361-412 settings PUT 键集 ✓、:405-408 lang 热更新 ✓；engine.js:16 homedir ✓、:20-23 selfRoot() ✓、:51-72 validateEngineRoot 三闸 ✓、:95-107 resolveEngine ✓；registry.js:10 homedir ✓、:14 sha256 id ✓；zh-CN.mjs:2 keyset 纪律头注 ✓、:59 空态文案逐字 ✓；ListView.vue:60-62 enter() ✓、:89-99 汇总带 ✓、:104-108 错误卡 ✓、:31-58 升级横幅/一键重放带 ✓；AddView.vue:48-54 back 链接+页题 ✓；OnboardingModal.vue:40-44 finish PUT ✓；SingleInstance.cs:11 `Global\engine-gui-winui` ✓；app.manifest PerMonitorV2+UTF-8 ✓。
- **真机日志**（`%TEMP%/engine-gui-winui.log` 实读，12 行）：「Job Object 绑定失败」恰 2 处、「桥调用处理失败: ...Number/String」恰 3 处、spawn pid 79440 与文档引文逐字吻合、Mica 生效行在档 ✓。
- **publish 目录**（只读清点）：356M（`du -sm`）与文档逐字同值；gui/、cli/、doc-center/ 在；**engine-manifest.json、engine/、profiles/ 确无**；Microsoft.Web.WebView2.Core.dll 在（传递依赖实证）；EngineGuiWinUI.pri 在（MRT 链路实证）✓。
- **配套引用**：engine/cli/package.json 零 dependencies（grep 0 命中）✓；cli/lib/{i18n,yaml}.js 与 cli/lib/lang/{zh-CN,en}.js 实存 ✓；profiles=237K（`du -sk`）逐字 ✓；engine-manifest.json 仓根实存（docs/tools 键在档）✓。
- **基线复跑**（本轮实跑）：`cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` → `# tests 46 # pass 46 # fail 0`（exit 0）✓；`"C:/Program Files/dotnet/dotnet.exe" --list-sdks` → 8.0.428 + 10.0.405 并存、`--version` → 10.0.405 ✓——与文档「验证（本轮实跑记录）」节逐项一致。
- **次要勘误**（不阻塞）：① 文档引 `doccenter.js:2 的 require('../cli/lib/i18n')`，实际为 `'../../cli/lib/i18n'`（深度多一级，落点结论不变）；② 文档称移除三类 web 闭包「约 126M」，实测 www-dist 12.4M + mermaid 124M + highlight.js 8.5M ≈ 141M（方向一致、幅度低估约 15M，瘦身结论不变）；③ D-WN-4 称 engine/cli core 闭包「1.1M」，实测 cli/lib=196K（高估属保守，净减结论不变）；④「实测差 88 字节恰为两个 IoCounters 误用」——总数 232−144=88 正确，其中 80 为两处 IoCounters 误用、另 8 来自 UELimitFlags 幻影成员（措辞欠精）。

### 2. 关键技术假设已对照官方文档 — PASS（含一项 WARN 修订）

本轮六项独立核对（非转抄设计轮自述）：

| 假设 | 官方核对结果 | 判定 |
|------|--------------|------|
| 窗口背景（D-WN-2） | MS Learn MicaBackdrop（Microsoft.UI.Xaml.Media，WinAppSDK 1.3+ 起 moniker 齐备，XamlContract 262144，`Window.SystemBackdrop` 用法官方示例）；官方 Remarks 明示「Mica 不受支持时以纯色替代」——降级链设计有据 | ✓ |
| 菜单栏（D-WN-1） | MS Learn MenuBar（Microsoft.UI.Xaml.Controls，0.8→2.0 全 moniker 在列，「horizontal row of menus at top」）；NavigationView PaneDisplayMode=Top 为官方文档记载的合法模式 | ✓ |
| TitleBar 控件备选（D-WN-2.5） | MS Learn TitleBar：monikers 1.7/1.8/2.0，XamlContract **524288**，Title/Subtitle/IconSource/LeftHeader/RightHeader/IsDragRegion(attached) 全部在列——与 D-WN-2 记录逐字吻合 | ✓ |
| 资源（D-WN-5） | MS Learn MRT Core localize-strings 官方页含「Loading strings in unpackaged applications」节；**官方明注 unpackaged 按系统显示语言而非用户首选语言列表解析**（与 D-WN-11 风险行记录的差异一致）；`resourceContext.Languages = new string[]{...}` 为官方给出形态 | ✓ |
| PrimaryLanguageOverride（D-WN-5 弃用依据） | GitHub microsoft/WindowsAppSDK **#1687 实查（gh api）**：OPEN，labels bug/area-MRTCore/feature proposal，正文=unpackaged 调用 PrimaryLanguageOverride 抛错——「unpackaged 不可靠、绕开」的调研结论成立 | ✓ |
| 部署行为（D-WN-1/4） | MS Learn 自包含部署指南（WindowsAppSDKSelfContained=true → framework 包内容解入构建输出）；publish 目录实测 WinAppSDK dlls + EngineGuiWinUI.pri 在列 | ✓ |
| MarkdownTextBlock（roadmap §4 P3） | NuGet 实查：CommunityToolkit.Labs.WinUI.Controls.MarkdownTextBlock 存在，build 号预发布版（含文档引的 0.1.251030-build.2370），Labs/Experimental 标签——「alpha 质量风险如实」成立 | ✓ |
| Job 结构体布局（D-WN-3） | **见专项对账 #3**：MS Learn winnt.h 页 + 本机 SDK winnt.h（10.0.26100，:13355-13362）双证——扩展限止结构=Basic+IoInfo+四 SIZE_T，**无 UELimitFlags 成员**；内核侧只收 cbSize=144 | ✓（含 WARN 修订一条） |

### 3. 上轮三缺陷根治方案与验证办法 — PASS（缺陷2 根治含一处实施前修订）

**缺陷① 发布目录无引擎清单**（根因 PASS / 根治 PASS / 验证 PASS）
- 根因复核：publish 目录实测无 engine-manifest.json/engine/profiles（356M 清点）；engine.js:20-23 selfRoot() 落 `<exeDir>`、:95-107 resolveEngine ok:false、server.js:333-335 overview 5xx——行为链与文档一致。
- 根治（D-WN-4）：csproj 闭包补 engine-manifest.json + engine/cli/package.json+lib/**（零 npm 依赖，实查 0 dependencies）+ profiles/**（237K）；发布闭包自源仓 PreserveNewest 拷贝=与引擎版本天然同步；移除 www-dist/mermaid/highlight（原生不消费，Vue 过渡客户端用自己仓库内副本）。
- 验证：smoke 断言 5（`GET /api/settings` `source:"auto"` 且 `effectiveRoot==<publishDir>`、`GET /api/projects` 空清单、`GET /api/overview` 200 不再 503）+ 真机复核项（发布目录解压双击首启自动探测命中）——可机械执行、不依赖手动指定引擎位置。

**缺陷② 强杀后服务残留**（根因 PASS / 根治 PASS 含修订 / 验证 PASS 且本机实证）
- 根因复核（本轮 PowerShell Add-Type 实测，脚本留档 `%TEMP%/gate1-check/jobtest.ps1`）：现壳错误布局复刻 **232 字节**（与文档逐字同值）；`SetInformationJobObject(232)` = False（GLE=24 ERROR_BAD_LENGTH）；ServerHost.cs:173 在 :176 之前 return false——子进程从未入任何 job，与真机日志两处「绑定失败」吻合。
- 根治（D-WN-3）：结构体按 winnt.h 重写 + `Process.Handle` 绑定替代 OpenProcess-by-PID + 失败路径记录 `Marshal.GetLastWin32Error` + CREATE_SUSPENDED 兜底路径记录不预实施。
- **本机端到端实证**（本轮新做，jobfinal2.ps1）：官方成员布局（Basic+IoInfo+四 SIZE_T）C# 自然对齐 marshal = **144 字节**；cbSize 扫描 128→160 步进 4，**内核仅接受 144**（152/Pack=4/148 全拒 GLE=24）；`QueryInformationJobObject(cbSize=144)` ok=True 且 returnLength=144；spawn 子 cmd.exe 入 KILL_ON_JOB_CLOSE job → CloseHandle(job) → **子进程 5s 内退出（exitCode=0）而宿主进程存活**——「强杀壳后 job 兜底回收」机制在本机验证成立。
- 验证（设计内）：smoke 断言 6（定位 node 子进程 PID → `taskkill /F` 壳 PID → ≤5s 内该 PID 退出）+ 真机复核（任务管理器强杀壳无残留）。
- ⚠️ **WARN 修订（实施前必改一处措辞，见「WARN 修订项」）**：D-WN-3 修正布局句含「UELimitFlags 为 DWORD（C# uint）」——官方 winnt.h 扩展结构**无此成员**；按该句面实现（多一个 uint 成员、自然对齐）marshal=152，内核拒收，SetInformationJobObject 仍失败。设计文档自记的实测 144 只有在**省略 UELimitFlags 成员**（按官方成员表）时复现。设计的 Win32 错误码日志与 smoke 强杀断言会在实施期兜住此偏差，但应在开工前修订一句，避免一次注定失败的构建。

**缺陷③ 桥接调用类型错位**（根因 PASS / 根治 PASS / 验证 PASS）
- 根因复核：native.js:22 页侧发字符串 id（`c1` 形）↔ MainWindow.xaml.cs:192 `TryGetInt64` 只认数字 → Respond(-1) → pending（键 "cN"）永不命中 → 5s 全超时；真机日志三处 Number/String 错位吻合。
- 根治（D-WN-1/D-WN-6）：全原生重写后**桥不复存在**（结构性消除）——文件选择=壳内 FolderPicker+InitializeWithWindow（:213-220 形态上轮真机已可用）、外链=Launcher.LaunchUriAsync 直调。
- 验证：smoke-ui.ps1 FlaUI 元素断言（无桥面）+ 真机复核项（文件夹选择器与外链真机可用）。

### 4. 冒烟契约完整且不依赖手动指定引擎位置 — PASS

- 契约（D-WN-9，tools/smoke.ps1 为实施轮交付物，设计级契约此刻核查）：**退出码 0=通过**，九项断言齐备——①独立目录 publish（-WorkDir，禁用户目录）②临时隔离 USERPROFILE/HOME/TEMP + `--port 47799` + `--mutex-name` 参数化 ③进程存活 ④端口 ≤20s 就绪 ⑤全新用户路径（缺陷1 回归三断言）⑥强杀回收 ≤5s（缺陷2 回归）⑦隔离断言（settings.json 落隔离家目录）⑧壳日志负面断言（`绑定失败`/`spawn 失败`/`未在 20s 内就绪` 零命中——直接对准上轮 gate2「测试桩掩盖契约断裂」的教训）⑨收尾清理（-Keep 排障）。
- **零手动指定**：断言 5 硬性要求 `source:"auto"` 且 `effectiveRoot==<publishDir>`——引擎闭包随 publish 自带（D-WN-4），全新空 USERPROFILE 首启零输入；首启向导缺省即自动探测已生效；手动指定仅保留多引擎场景（设置页）。D-WN-4 备选节明文弃置「首启向导强制手动指定引擎目录（=被 ask 明令禁止的绕过）」。覆盖边界如实（FlaUI 不覆盖视觉项→归真机清单）。

### 5. 路线总纲覆盖六期与 macOS/Linux — PASS

- 六期：roadmap §1 分期表 P1 骨架（本期，设计归档）/P2 项目详情/P3 文档中心（Markdig→RichTextBlock 原生渲染选型）/P4 领域视图（Shapes/Canvas 原生重绘，Win2D 升级路径，不引第三方图表库）/P5 栈与向导/P6 双语补全+发布切换+Tauri/Vue 退役——各期有交付物摘要/依赖/状态与调整规则（P3/P4 可并轨等）。
- macOS/Linux：roadmap §8 专节——macOS SwiftUI、Linux GTK4 各自全原生，排 Windows 六期后；共用后端契约（node server.js --port + ~/.ai-project-engine 语义 + §9 REST 面 + zh/en 字典底稿）；生命周期强杀等价物（macOS 进程组 kill / Linux PR_SET_PDEATHSIG 类）**记为对应轮前置调研不现在拍板**（如实）；§10 依赖图含两平台时序。
- 退役时点：§7 用户定案=功能追平的那一期，调整规则入每期实施记录，不默认提前。

### 6. 过渡期客户端仍可用 — PASS

- D-WN-8：Tauri+Vue 为过渡期发布客户端，第一期 `engine/gui/`、`src-tauri/`、desktop-client.yml 全部零 diff（门禁核对项）；isShell 桥接面冻结为死代码（无害，浏览器/Tauri 分支不受影响），退役期随 Tauri 一次性清理；currentTitle 遮蔽修复定性为永久保留（防误删有明文）。
- 门禁护航：gui `npm test` 46/46（本轮复跑 exit 0）+ vite build 每期保持绿。
- 用户现行实例保护：不向其 publish 目录发布、不 terminate、不读写其设置（隔离纪律，§0.5/D-WN-9 纪律节）；D-WN-10 发布链零触碰=Tauri 产物始终可重发。

### 7. 风险与回滚成节 — PASS

- D-WN-11 独立成节：8 行风险各带对策/如实记录——Job 修复残余风险（含 CREATE_SUSPENDED 兜底升级路径）、MRT unpackaged 语言切换（绕开 #1687+「跟随系统」语义差异如实+x:Uid 刷新回访项）、NavigationView 行为差异、发布体积（估 ~230M 标注「实施实测为准」）、引擎闭包漂移、冒烟与用户实例并行（隔离三参数正交+端口空闲前置断言）、首启向导 settings 竞态（双客户端同键兼容）、回滚行（不 commit/push 删改即净 + 发布链未动 Tauri 可重发 + 用户实例全程不受影响）。
- 与 roadmap §0.6（不 commit/push 历轮纪律）互引一致。

### 8. 无占位符 — PASS

- `grep -iE "TBD|TODO|FIXME|XXX|待补充|待定稿|占位符|待填"` 于两文档 → **0 命中**。
- 「占位」3 处命中均为**拒绝占位**的明文（D-WN-6：不做占位页/占位提示、防止实施轮擅自加占位页、占位噪音弃）；「待办」全部位于「WARN/待办清单（移交实施轮）」显式移交节（6 条，各有去向），属移交非占位。
- 留空处均有显式决策与去向：列表卡点击（D-WN-6.2 显式留空至 P2）、AddView 双模式（P5 并入）、文档远程图片（P3 实施期决策）、macOS/Linux 差异项（对应轮前置调研）——均为「决策留白」而非「未写完」。

## WARN 修订项（实施轮开工前处理，不阻塞）

1. **D-WN-3 结构体成员清单（必改一句）**：修正布局应按官方 winnt.h **省略 UELimitFlags 成员**（=Basic+IoInfo+四 SIZE_T，自然对齐即 144 字节，本机实测内核唯一接受值且端到端强杀回收成立）。现文「UELimitFlags 为 DWORD（C# uint）」按句面实现将得 152 字节被内核拒（GLE=24，本轮实测），SetInformationJobObject 仍失败。设计内已有的 Win32 错误码日志与 smoke 强杀断言可兜住该偏差，但修订可免一次注定失败的构建。建议在 D-WN-3 追加一行勘误记录。
2. （次要，随实施记录勘误即可）① doccenter.js:2 require 路径实为 `'../../cli/lib/i18n'`；② 移除 web 闭包实测 ≈141M（文档记 ~126M）；③ engine/cli core 闭包实测 ≈196K+（文档记 1.1M，保守高估）；④「差 88 恰为两个 IoCounters 误用」中 8 字节来自 UELimitFlags 幻影成员；⑤ registry.js 实 84 行 / OnboardingModal.vue 实 112 行（±1 尾行计数）。

## 本轮新增实证（检查员独立实跑，非转抄设计轮）

| 项 | 命令/手段 | 结果 |
|----|-----------|------|
| gui 测试基线 | `cmd.exe //c "npm --prefix D:/Project/ai-project-engine/engine/gui test"` | 46/46，exit 0 |
| dotnet SDK | `dotnet --list-sdks` / `--version`（绝对路径） | 8.0.428+10.0.405 并存 / 10.0.405 |
| 现壳结构体尺寸 | PowerShell Add-Type 复刻 ServerHost.cs:127-150 | 232 字节（与文档一致） |
| 内核接受尺寸扫描 | SetInformationJobObject cbSize 128→160 步进 4 | **仅 144 被接受**（152/148 全拒 GLE=24） |
| 内核自身口径 | QueryInformationJobObject(cbSize=144) | ok=True，returnLength=144 |
| 强杀回收端到端 | 子 cmd.exe 入 KILL_ON_JOB_CLOSE job→CloseHandle | 子进程 5s 内退出，宿主存活（机制实证） |
| winnt.h 双证 | MS Learn 页 + 本机 SDK 10.0.26100 winnt.h:13355-13362 | 扩展结构=Basic+IoInfo+四 SIZE_T，**无 UELimitFlags** |
| 官方文档六项 | WebFetch/WebSearch/gh api（Mica/MenuBar/TitleBar/MRT Core/#1687/自包含部署/Labs MarkdownTextBlock/NavigationView） | 见专项对账 #2 表 |
| publish 布局与尺寸 | 只读 `ls`/`du -sm`/`du -sk` | 356M；缺 engine-manifest.json/engine/profiles；WebView2 dll+pri 在 |
| 真机日志 | 读 `%TEMP%/engine-gui-winui.log` | 2×绑定失败 + 3×Number/String + spawn 79440 |
| 占位符扫描 | grep 全模式 | 0 命中（「占位」3 处均为拒绝占位措辞） |

检查脚本留档：`%TEMP%/gate1-check/jobtest.ps1`、`jobtest2.ps1`（变体扫描）、`jobfinal2.ps1`（增量输出+端到端），可复跑复核。

## 未运行项（如实）

- `dotnet build`/`dotnet publish`/`tools/smoke.ps1`/`smoke-ui.ps1`：工程仍为上轮 webview 形态，改造属实施轮（文档已自报，如实）；smoke 两脚本本期尚未存在（设计级契约，Gate 1 恰当形态）。
- 真机观感（Mica/明暗/字体/滚动）、文件夹选择器与外链真机操作、任务管理器强杀真机复核：归用户真机验收清单（D-WN-9.4），非本轮可执行项。
- CommunityToolkit.Mvvm 8.x 与 FlaUI 的包级细节未单独核对（成熟度广知且属实施轮引入项，其「纯 MVVM 库不违 UI 库约束」论断按文档记录采信）。

## 判定

**WARN — 继续并记录。** 八项必查全过、G1 表 PASS 9/N-A 2/FAIL 0；三缺陷根因全部实证且缺陷 2 的根治机制（KILL_ON_JOB_CLOSE 端到端）在本机复证。唯一 WARN=D-WN-3 修正结构体须按官方 winnt.h 省略 UELimitFlags 成员（一处一句修订，实施轮开工前完成，其余四处次要勘误随实施记录修正）。设计可进入实施轮；INDEX.md 按追加式记录本判定。
