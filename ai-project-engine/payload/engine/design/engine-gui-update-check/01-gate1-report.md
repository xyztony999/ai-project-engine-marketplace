# Gate 1 验证报告 — 设计→代码门控

> 📎 **参考示例（demo）——全文级声明**：本报告正文中出现的版本号（`1.2.0`、`9.9.9`、`1.10.0` 等）、测试标签（`UC-01`…`UC-15`、`P6-B8` 等）、夹具目录名、stub 响应与示例 URL 一律是中性示例或占位说明，只用于指称设计里的断言与证据位置，不对应真实发布内容；真实版本一律以 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 与 `engine-manifest.json` 的 `engine.version` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-gui-update-check（WinUI 桌面客户端两线版本检查 + 启动失败提示分因） |
| 检查对象 | `engine/design/engine-gui-update-check/00-decisions.md` v1.0（2026-12-20，533 行） |
| 检查时间 | 2026-12-20 |
| 执行者 | Gate 1 检查员（只读核对；未改设计文档与任何源码，本报告除外） |
| 编号源 | `.claude/rules/engine-rules.md:29-44` 的 G1-01~G1-11（唯一编号源）；执行方式按 `.claude/skills/validation/SKILL.md`「Gate 1」节 |
| **判定** | **WARN**（无 CRITICAL 失败；2 条建议项 + 7 条提示，见 §1 / §4） |

## 0. Profile 绑定（SKILL 第 0 步）

`.claude/settings.json`：`env.ACTIVE_PROFILE` 为空、`env.ACTIVE_STACKS` 为空 → 未激活 profile。按 SKILL「未激活 → Gate 1 可对裸工作区执行」处理：检查项 = 引擎机制规则（ER/GR + G1-01~G1-11），无栈级/业务级规则可叠加。

## 1. 结论先行

设计主体站得住：用户七条定案逐条落在 §0.1 与 D-UC-1~D-UC-15；与既有 WinUI 壳源码（关于页、壳启动、串表、冒烟驱动）逐项核对基本吻合；GitHub 两个端点的字段/过滤/分页/静默口径写对；16 条新文案的 zh/en 定稿、白名单做法、占位符与英文泄漏启发式我实跑复核过；启动失败三种原因在 `ServerHost` 里确实存在、传递链路对得上。需要用户确认的是两条（都不大，但建议进实现前定掉）：

| 编号 | 级别 | 一句话 |
|------|------|--------|
| W-1 | WARN | GitHub JSON 是 snake_case（`tag_name` / `html_url` / `published_at`），设计却用 `JsonSerializerDefaults.Web` 同口径解析到 `TagName` / `HtmlUrl` / `PublishedAt`：照字面实现字段绑不上，两线会永远「查不到」 |
| W-2 | WARN（低） | 文件数自相矛盾：D-UC-1 说 `Infrastructure/` 新增「两个文件」，D-UC-9 实际列了三个（`UpdateCheckCore.cs` / `BootFailure.cs` / `UpdateCheckService.cs`），D-UC-14 的 README 结构同步也漏了 `BootFailure.cs` |
| I-1 ~ I-7 | 提示 | 请求数写法、UC 段窗口尺寸、stub 环境变量注入口径、闭包路径与 csproj 的细微出入、几处行号区间漂移、壳层引擎版本来源的边界、反向验证一行措辞（详见 §4） |

## 2. 逐项检查（G1-01 ~ G1-11）

### G1-01 架构文档是否与模块设计一致 — **PASS**（附 W-2）

- 本模块没有独立架构文档；架构决策自含在 D-UC-1 / D-UC-9：新增逻辑全在 WinUI 客户端 `Infrastructure/`（纯函数文件 + 服务单例）与 `Views/` / `MainWindow`，不改服务端 `/api/*`、不改引擎闭包、不改 `engine-manifest.json` / `profiles/`（`00-decisions.md:113-118`）。
- 与真实工程结构对得上：WinUI 分层见 `engine/gui-winui/README.md:12-52`（Infrastructure / ViewModels / Views / Strings / tools）；主 csproj 只 `Compile Remove="tools\**"`（`EngineGuiWinUI.csproj:54-56`），新 `.cs` 自动进主工程、纯函数文件可以被 `SmokeUi.csproj` 显式 `<Compile Include="..\..\Infrastructure\...">` 链接（从 `tools/smoke-ui/` 上溯两级即 `engine/gui-winui/`，路径正确）。
- 现有公共入口存在：`Services.cs:6-12` 静态定位；`NavigationRegistry.cs:17` 有 `AboutTag`；`PageBase.cs:105-109` 在进入页面时调 `ApplyStrings`；`AboutPage.xaml:57-116,119-179` 信息/开源卡与 `AboutPage.xaml.cs:12,27-34,36-63,65-79,82-86` 与 §0.5 引述一致。
- 不触发 DR-04（无业务域/聚合根/库表映射变化）；`AboutPage.xaml.cs:1-3` 等文件行号引用与实读一致。
- 出入即 W-2（文件数三处不一致）。

### G1-02 PRD 是否覆盖所有业务场景和角色 — **PASS**

- 角色只有工作台使用者（`00-decisions.md:44`），与实际本机单人工具形态一致。
- 场景表 S-UC-1~S-UC-15（`00-decisions.md:46-62`）覆盖：有更新客户端 / 无更新 / 预发布与 draft 不计 / 历史 `v1.x` 共版 Release 与引擎 `v*` / 引擎落后 / 两线都新 / 私有仓与断网·超时·403·429·坏 JSON / 30 分钟缓存 / 手动检查与防重入 / 下载入口 / 英文 / 关闭提示条 / 缺 `engine-root` / 缺 node 或端口超时 / 旧客户端不受影响。
- 与用户定案逐条对照：§0.1 `:21-27` 的 7 条都能在 §1 各决策找到落点（见 §3 第 1 项）。
- 不做的范围也写清（不热更新、不拆仓、不做 token/自更新、Vue 不动）：`00-decisions.md:115,431-443`。

### G1-03 API 设计是否完整（路径/请求/响应/错误码） — **PASS**（附 W-1）

- 两线外部 GitHub REST 端点、查询参数、请求头、使用字段、过滤规则、分页上限与停止条件、超时、代理、失败分类在 D-UC-3（`00-decisions.md:134-150`）逐项写明；不新增自有 API，本机 `/api/settings` 沿用既有契约。
- 口径与真实发布形态对得上：引擎 `v*` tag 只触发 `publish-marketplace`，客户端正式 Release 仅 `client-v*`（`build-winui.yml:133-146`）；`client-latest` 是 `--prerelease`、版本 `0.0.0-<sha>`（`build-winui.yml:42-51,147-163`）；历史 `v1.0.0`~`v1.1.5` 是拆分前共版 Release（`RELEASING.md:94`）——所以「releases 里只认 `^client-vX.Y.Z$` 且非 draft 非 prerelease」与「tags 里只认 `^vX.Y.Z$`」过滤正确。
- 私有仓匿名访问返回 404、匿名 60 次/小时/IP、`client-latest` 不计正式版等定案背景与实现一致；请求不带 `Authorization`、不读 token 符合 ER-05。
- 唯一缺口是响应 JSON 的字段名映射，见 W-1。

### G1-04 交互设计是否覆盖所有页面类型 — **PASS**

- 关于页：D-UC-6（`00-decisions.md:180-218`）给出新增卡片位置、10 个元素的类型/AutomationId、各状态文案与可见性、按钮禁用/重入、下载 URL 与 `HelpText`、只复用现有样式键与不新增硬编码颜色。核对真实键：`SectionBorderStyle` `App.xaml:28-30`、`SectionHeadStyle` `:99`、`HintTextBlockStyle` `:100-103`、`CautionTextBlockStyle` `:110-112`、`QuietButtonStyle` `:240-242`，`AccentButtonStyle` 用法见 `MainWindow.xaml:88`、`SettingsPage.xaml:68`；根 ScrollViewer 与 `MaxWidth=760` 见 `AboutPage.xaml:14-20`；值区 `IsTextSelectionEnabled` 写法见 `:69-74`。
- 壳层：D-UC-8（`:259-272`）把 `NavigationView` 内容从裸 `<Frame x:Name="RootFrame" />`（`MainWindow.xaml:68`）改为两行 Grid + `InfoBar UpdateBar` + `ActionButton`，初始折叠、可关闭、`NavigateTo(NavigationRegistry.AboutTag)`（`MainWindow.xaml.cs:172-184` 的私有 `NavigateTo` 可直达，`AboutTag` 在 `NavigationRegistry.cs:17`）。InfoBar 带 `AutomationProperties.AutomationId` 在仓内有先例（`AddProjectPage.xaml:22` 的 `AddMsgBar`、`ProjectDetailPage.xaml:24` 的 `DetailMsgBar`），UIA 读取消息正文为子节点 `Text#Message`（`Program.cs:2046-2054`、`README.md:218-245` 冒烟边界）。
- 启动失败页：D-UC-10（`:287-301`）复用现有 `BootErrorBar`（`MainWindow.xaml:82-86`）与 `BootRetry`/`BootExit`（`:87-90`）；失败分支 `MainWindow.xaml.cs:425-436` 与 `ApplyShellStrings` `:321-340`（`:334` 旧写死键）核对一致，且设计注意到「失败分支不经过 `FinalizeBootUi` 的 `ApplyShellStrings`（`:447-458`），必须在打开错误条前显式刷新文案」。
- 列表 / 表单 / 审批页：不适用，设计说明了本模块没有这些页面（`:499`）。

### G1-05 API 字段与交互规格字段是否对齐 — **PASS**（附 W-1）

- `releases[].tag_name` → 过滤 + `SemVer` → `AboutClientLatest`（只显示 `X.Y.Z`）；`draft` / `prerelease` → 过滤；`html_url` → `PickReleaseUrl` → `AboutDownloadUpdateBtn.HelpText` 与点击目标；`published_at` → 同版本并列取晚者；`tags[].name` → 过滤 + 取最大 → `AboutEngineLatest`；`commit.sha` 不读取。
- `GET /api/settings` 的 `engineVersion` 既有使用点 `AboutPage.xaml.cs:65-79`、DTO `EngineApi.cs:30-42`，与 D-UC-2 的「内置引擎当前版本」一致；`AboutEngineCli` 行不动，新行只增 `AboutEngineLatest`。
- 占位符 `{n1}`/`{n2}` 的注入顺序与 `PageBase.S`（`PageBase.cs:22-29`）、`MainWindow.S`（`MainWindow.xaml.cs:313-319`）一致：`ClientNewAvailable`/`UpdateAvailable` 为（最新、当前），`EngineBehind`/`Shell.EngineBehind` 为（内置、最新），与 UC-04/05/06/12 的期望代入顺序一致。
- 字段名的 Jackson/STJ 映射缺口见 W-1（`tag_name`/`html_url`/`published_at` 是 snake_case，DTO 形态是 PascalCase）。

### G1-06 状态机定义是否完整（状态/流转/触发条件） — **PASS**（附 I-1）

- 枚举池 §2（`00-decisions.md:451-468`）：`ServerStartResult` 4 值、`UpdateClientState` 5 值、`UpdateEngineState` 5 值，含义与串表键逐项对应；客户端/引擎状态表（D-UC-6 `:199-210`）覆盖检查中、已是最新、有新客户端版、内置引擎落后、查不到、引擎当前版本读不到，并明确两线互相独立。
- 触发与缓存：启动后一轮、关于页进入按 30 分钟 TTL 复用（含上次失败）、手动 `force:true`、单飞防重入、进程内单例、`Changed` 事件刷新（D-UC-5 `:169-178`）。
- 启动状态机：`ShellBootState { Booting, Ready, Failed }`（`ShellViewModel.cs:10`）与 `BootAsync`（`:54-73`）现状吻合；新增 `BootFailureKey` 后失败态 → 文案键映射（D-UC-10 `:290-292`）覆盖 3 种非成功结果。
- 小问题：D-UC-5 第 1 条「两线各 1 次请求，正常单页即 4 个 HTTP 请求中的 2 个」的计数表述不通（见 I-1），不影响状态机本身。

### G1-07 枚举定义是否统一且无冲突 — **PASS**

- §2 枚举池列出的 code 在各自枚举内唯一；`ServerStartResult.EngineRootMissing` → `Shell.BootFailedNoEngine`，`NodeFailed`/`PortTimeout` → `Shell.BootFailed`（`00-decisions.md:453-456,278`），与 D-UC-7 文案表一致。
- `UpdateClientState.CurrentUnknown` 归并到 `Unavailable`（`:461`），`UpdateEngineState.CurrentUnknown` 对应 `PageAbout.EngineVersionUnknown`（`:466`），职责不冲突（两种不同类型下的同名枚举值）。
- 新串表键 `PageAbout.*` / `Shell.*` 前缀在 `check-res-keys.mjs:305` 的 `KEY_PREFIX` 内；占位符与文案表配对见 §3 第 3 项。

### G1-08 接口路径是否符合规范（/domain/resource/action） — **N/A（无自建接口）**

- 本模块不新增本机服务或项目 API 路径；外部 GitHub REST 路径是 GitHub 官方固定形态（`/repos/{owner}/{repo}/releases`、`/repos/{owner}/{repo}/tags`），`/domain/resource/action` 规则不适用。

### G1-09 设计文档 changelog 是否已填写 — **PASS**

- 文末「更新记录」表有 v1.0 行（`00-decisions.md:528-532`），日期 2026-12-20 与文档头属性表日期（`:8`）一致。

### G1-10 状态索引模块状态是否已更新 — **PASS（附注）**

- `engine/INDEX.md:154-158` 已有本模块条目（`id: engine-gui-update-check`、`path: engine/design/engine-gui-update-check/00-decisions.md`、`status: todo`、note 末句「设计待启动」）。
- 设计明确不修改 `engine/INDEX.md`、由主会话维护（`00-decisions.md:15,506`），且当前 git 工作区里 `engine/INDEX.md` 处于主会话的未提交修改中（`git status --short` 显示 `M engine/INDEX.md`）。**主会话需要在 Gate 1 后把状态与 Gate 1 结论写回该条目**（当前仍 `todo`）。

### G1-11 跨阶段模型一致性 — **PASS**（附 W-1）

- 无 D2 领域模型 / 库表 / PageSpec；界面动作 ↔ 服务与映射逐项对上：检查更新 → D-UC-3 两线取数；下载 → D-UC-4 `PickReleaseUrl`；壳层提示 → D-UC-8；启动重试 → `ServerHost.EnsureServerAsync` 返回 `ServerStartResult`（D-UC-10）。
- 代码面影响闭合：`EnsureServerAsync` 全仓唯一调用点是 `ShellViewModel.cs:60`（grep 结果仅 `ServerHost.cs:44` 定义与 `ShellViewModel.cs:60` 调用），改返回类型不外溢；`SettingsInfo` 字段不改（`EngineApi.cs:30-42`）；`AboutPage.xaml.cs:12` 的私有 `RepoUrl` 迁到 `UpdateCheckCore` 与设计一致（值 `https://github.com/xyztony999/ai-project-engine` 核对无误）。
- `SmokeUi.csproj` 目前只有 FlaUI 包引用（`tools/smoke-ui/SmokeUi.csproj:1-21`）；设计追加两个 `<Compile Include="..\..\Infrastructure\...">` 路径成立，`UpdateCheckCore.cs` 无 WinUI 依赖时可被两个工程同时编译。
- 缺口仍是 W-1（GitHub JSON 字段 ↔ DTO 字段的命名对齐）。

## 3. 必查六项对照

### 3.1 用户定案逐条落实 — **PASS**（附 W-2 / I-4）

| 定案 | 落点 | 核对证据 |
|------|------|----------|
| 1. 做在 WinUI；Vue 不动 | D-UC-1 `:113,118`；D-UC-7 `:254,256` | 影响面只列 `engine/gui-winui/**`、`tools/check-res-keys.mjs`、`tools/smoke-ui*` 与文档；`engine/gui/**` 不在影响面；串表走 `ZH_NATIVE_ONLY` 白名单（`check-res-keys.mjs:129-185,214-216`），不动 Vue 字典 |
| 2. 客户端查 `client-v*` 正式版（`client-latest` 不计、历史 `v1.x` 不计） | D-UC-3 `:138-141`；D-UC-2 `:125-128` | 正则 `^client-v(\d+)\.(\d+)\.(\d+)$` + `draft==false` + `prerelease==false`；`client-latest` / `v1.x` 不匹配；`build-winui.yml:133-163` 与 `RELEASING.md:94` 证实两种 tag 形态 |
| 3. 两线都查；关于页显示内置 + 最新引擎；新客户端给下载入口；引擎落后提示 | D-UC-3 `:136-141`；D-UC-6 `:186-210`；D-UC-7 `:226-243`；D-UC-8 `:262-269` | 关于页保留 `AboutEngineCli`（`AboutPage.xaml.cs:70`）并新增 `AboutEngineLatest` / `AboutEngineStatus`；`PageAbout.EngineBehind` zh 逐字为「内置引擎落后：内置 {n1}，最新 {n2}，建议更新客户端」；`AboutDownloadUpdateBtn` + `Shell.UpdateAvailable` 壳层条 |
| 4. 发版约定写进 RELEASING.md | D-UC-11 `:305-315` | 改 `RELEASING.md:7` 原句、§一引擎/客户端两节（`:11-17`、`:19-23`）、§二（`:45-51`）、checklist A `:61-72`（A.1~A.10，插在 A.3 后顺延至 A.11）、B `:74-84`（B.1~B.9，插在 B.2 后顺延至 B.10）、§六 WinUI 行（`:99` 末）——行号与条数逐项核对无误 |
| 5. 启动失败按原因分开报 | D-UC-10 `:290-297`；D-UC-7 `:243,245` | 三种失败源在 `ServerHost.cs:54-59,69-78,89-100` 确有其事；`ServerStartResult` 四值映射；缺 node/端口超时保留 `Resources.json` zh/en `:13` 原句；缺 `engine-root` 新键 `Shell.BootFailedNoEngine` 文案与定案一致 |
| 6. 不做引擎热更新、不拆两仓 | D-UC-1 `:115`；D-UC-15 `:433-443` | 边界与「不做的事」清单明确；无下载安装/替换/重启链路；不涉及新仓库/发布流水线拆分 |
| 7. Gate 判 WARN 也暂停；两段式只写设计目录 | 文档头 `:13-14`；D-UC-12 `:337`；D-UC-14 `:403` | 本轮只新增本报告，设计目录外无本模块改动（`git status --short` 中的 `engine-manifest.json` / `engine/INDEX.md` / `profiles/dotnet-*` 是并行会话改动，未被本设计触碰） |

### 3.2 可行性（对照真实代码） — **PASS**（附 W-1 / I-2 / I-3）

- **关于页/壳/服务/API 引用**逐条回读核对：`AboutPage.xaml(.cs)`、`MainWindow.xaml(.cs)`、`ShellViewModel.cs`、`ServerHost.cs`、`EngineApi.cs`、`Services.cs`、`NavigationRegistry.cs`、`PageBase.cs`、`NativeLauncher.cs`、`App.xaml`、`Resources.json`、`EngineGuiWinUI.csproj`、`engine-manifest.json`、`build-winui.yml`、`RELEASING.md` 的引用行号见 G1-01/04/05/06/11 与 §3.1；未发现设计引用的元素/键/字段不存在。
  - `AboutPage.xaml.cs:12` `RepoUrl`、`:27-34` `AppVersion`、`:36-63` `ApplyStrings`、`:65-79` `LoadEngineInfoAsync`、`:82-86` 外链调用都在。
  - `NativeLauncher.cs:26` 起 `OpenAsync` 用 `Launcher.LaunchUriAsync`，协议白名单 `http/https/mailto`（`:14-15`）；下载按钮复用同一出口成立。
  - `ShellViewModel.cs:38` `CurrentSettings`、`:107-112` `NoteSettings`、`:60` 调 `EnsureServerAsync`；`MainWindow.xaml.cs:96-106` `UiWrite`、`:29-46` 同步上下文安装、`:334` 旧写死 `Shell.BootFailed`、`:371-375` 语言切换、`:425-436` 失败分支、`:447-458` `FinalizeBootUi` 全部吻合。
  - `EngineApi.cs:82` `JsonSerializerDefaults.Web`、`:86-94` 本机 HttpClient（`UseProxy=false`, 30s）、`:99-103` `GetSettingsAsync`。
  - 样式键与 AutomationId 先例：`App.xaml:28-30,99,100-103,107-109,110-112,240-242`；`AddProjectPage.xaml:22` / `ProjectDetailPage.xaml:24` 的 InfoBar AutomationId 先例。
- **GitHub API 口径**：releases 与 tags 两端点、字段名、过滤条件、`per_page=100` 与最多 5 页上限、`Link` 的 `rel="next"`、不依赖返回排序、匿名配额与 404、`Accept`/`X-GitHub-Api-Version`/非空 `User-Agent`、不发送 `Authorization`、8s 超时并行两线、回环地址禁代理——均写对且可直接落地（`00-decisions.md:134-150`）。
- **版本比较口径**：严格三段十进制数、非负、int 范围（防 `999999999999…` 溢出）、比较按 Major→Minor→Patch 数值（`1.10.0 > 1.9.9`）、`latest > current` 才提示、相等/更低按已是最新、显示去前缀（`00-decisions.md:125-127`）；`client-latest`、`v1.2.0-rc.1`、`v1.2`、多段、非数字都会被正则拦掉。
- **字段映射缺口**：见 W-1。
- **smoke-ui 组织方式**：现有 only 开关 `--p3only/--p4only/--p5only/--p6only/--pmonly/--osonly` 在 `Program.cs:1367-1375`，`StartShell` 在 `:1402-1432`（改动点可行）；`--uconly` 加分支与预写 settings 的模式和 `--osonly`（`:333-...`）一致；驱动内起本地 stub 的注入点可行（`ENGINE_GUI_UPDATE_API_BASE` 在 `UpdateCheckCore.cs` 解析；驱动是本机进程，`HttpListener` 回环监听在本机非管理员权限实测可启动，见 §5）。潜在细节见 I-2 / I-3。

### 3.3 串表规则（R5/R6/R9/R14/R3/R4/R1/R2/R7/R8/R10/R11/R12/R13） — **PASS**

- 基线实跑：`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：507 键成对 · 14 条规则通过`，exit 0（§5 命令 1）。16 个新键 → 523 键，与 D-UC-12 门禁 #1 的「507 → 523」一致。
- 白名单做法与既有先例一致：`ZH_NATIVE_ONLY` 定义与 R5/R6 分支在 `check-res-keys.mjs:129-185,211-232`（原生独有 zh 值 `continue` 跳过 R6，`:214-216`；冗余回抓 `:226-229`）；`Shell.BootFailed` 已在 `:132`；`KEY_PREFIX` 含 `PageAbout`/`Shell`（`:305`）；R9 在 `:332-346`；R14 在 `:348-368`；依赖登记 `:16-17`。新键不需要 `EN_OVERRIDES`。
- 实跑核对 16 条 zh/en（§5 命令 2）：
  - Vue `zh-CN.mjs` 488 键 / 476 个唯一值；16 条 zh 新值与 Vue zh 值集合碰撞 = 0 → 进 `ZH_NATIVE_ONLY` 不会触发 R5 冗余（`:226-229`）。
  - R3 占位符：4 条带占位符的键（`PageAbout.ClientNewAvailable`、`PageAbout.EngineBehind`、`Shell.UpdateAvailable`、`Shell.EngineBehind`）zh/en 均为 `{n1}`/`{n2}` 且从 1 连续，无 `{{`。
  - R4 en 纯净度：16 条 en 无 CJK、无全角/CJK 标点；3 条含 em dash（U+2014：`Shell.UpdateAvailable`、`Shell.EngineBehind`、`Shell.BootFailedNoEngine`），不在 R4 的 `\u3000-\u303f\uff01-\uff60` 范围内，且与既有 en `Shell.BootFailed`（`Strings/en-US/Resources.json:13`）用同一符号。
  - R14 术语锁定：16 条 en 均不命中 `Deactivated` / `inactive` / `activation area` / `Reactivate` / `Off`。
  - P6 泄漏启发式 `LeakWhy`（`Program.cs:9204-9214`）：对 16 条 en 代入后检查 `[A-Za-z0-9)]\(`、`[a-z]:[A-Za-z0-9]`、`\S—|—\S`，0 命中；`PageAbout.UpdateUnavailable` 的 `; try again later` 与 em dash 两侧空格均合规。
  - R7/R8：16 个键在设计中都有引用点（`PageAbout.*` 在 `AboutPage.xaml.cs`、`Shell.UpdateAvailable/EngineBehind/ViewAbout` 在 `MainWindow.xaml.cs`、`Shell.BootFailedNoEngine` 在 `BootFailure.cs` 的 dotted 字面量，命中 `KEY_PREFIX` 规则 `:314`）；`check-res-keys.mjs:240` 扫描时跳过 `tools`，驱动里的引用不参与但对产品侧无影响。
  - R9：新代码中文只出现在 `ServerHost.Log(...)`（命中 `/\bLog\s*\(/` 豁免）与串表；新增 XAML 元素只放 `x:Name` / AutomationId，文字由代码 `S(...)` 赋，注释外无中文。
- ER-04 文案自查：16 条 zh/en 均为直白结果 + 下一步（如「暂时查不到最新版本，稍后可以再试」「内置引擎落后：内置 {n1}，最新 {n2}，建议更新客户端」「请运行发布目录或安装包里的客户端，不要直接运行构建输出目录（bin）里的 exe」），无 emoji 堆叠/感叹号堆砌/空洞夸赞/系统腔；英文全 ASCII（除允许的 em dash）、句式自然。

### 3.4 启动失败提示顺手修 — **PASS**（附 I-5 / I-7）

- 三种失败源确实存在且各自独立返回：端口占用复用 `ServerHost.cs:46-50`（→ `Started`）；`server.js` 不存在 `:54-59`（→ `EngineRootMissing`）；`Process.Start("node")` 异常 `:69-78`（→ `NodeFailed`）；`WaitPortAsync` 20s 轮询超时 `:89-100`（→ `PortTimeout`）；成功 `:86`/`:95`（→ `Started`）。设计已把 `:98-99` 的超时日志与 `:57` 的缺失日志逐条对上。
- 传递方式与现有 `BootErrorBar` / `SetBootState` 对得上：
  - `EnsureServerAsync` 返回类型 `Task<bool>`（`ServerHost.cs:44`）→ `Task<ServerStartResult>`；全仓唯一调用点 `ShellViewModel.cs:60`，`BootAsync` 的 `OperationCanceledException` 处理（`:62-65`）不受影响。
  - `ShellViewModel` 已有 `BootState`/`BootMessage` 与 `SetBootState`（`:16-20,46-50`）及「partial 属性不可带初始化器、缺省值在构造器赋」的既有约定（`:14-15,40-44`）；设计新增 `partial string BootFailureKey` 并在构造器初始化符合该约定。
  - `MainWindow.ApplyShellStrings` `:334` 目前无条件把 `BootErrorBar.Message` 设为 `S("Shell.BootFailed")`，构造器 `:55` 会先执行一次，而失败分支 `:425-436` 不调用 `ApplyShellStrings`——设计在失败分支打开错误条前显式赋值、并用 `BootFailureKey` 响应语言切换（`OnLanguageChanged` `:371-375`）是对的。
  - `BootErrorBar` 加 `AutomationProperties.AutomationId="BootErrorBar"`（`MainWindow.xaml:82-86`）让 UIA 能定位 InfoBar，正文读子节点 `Text#Message`（既有 `MsgText`/`EditBarText` 写法 `Program.cs:2046-2054,4409-4416`）。
- 对现有冒烟断言的影响已覆盖：
  - `smoke.ps1:189` 的日志负面正则逐字核对为 `绑定失败|spawn 失败|未在 20s 内就绪|失败 \(Win32 |GET /api/settings 失败|PUT /api/settings 失败`；新诊断「更新检查失败: releases HTTP 404」不命中任何一支（`失败 (` 后要求 `Win32 ` 且前面无前缀要求，但字符串是 `失败: `），新增的 `server.js 缺失` 日志只在失败路径出现，健康发布路径不触发。
  - 关于页既有断言 `Program.cs:604-610`（`AboutClientVer`/`AboutRepoLink`/`AboutInfoHead`）与 P6-B8 `:8769-8779`（`AboutInfoHead`/`ClientVerKey`/`RuntimeKey`）都只依赖旧元素，设计不删旧元素，继续成立。
  - `BootErrorBar` 只在失败启动时显示；正常冒烟看不到。
  - UC-13/UC-14 的夹具设计（复制发布目录、去/留 `engine-root`、空 `PATH`、独立端口与 Mutex、按 PID 结束）与现有 `smoke-ui` 隔离约定（`smoke-ui.ps1:4-15`、`Program.cs` 收尾 `KillShell`）一致；`smoke.ps1` 健康路径与 UI 断言面分工合理。

### 3.5 验证计划 — **PASS**（附 W-2 / I-2 / I-3 / I-5）

- 门禁命令存在性：
  1. `node engine/gui-winui/tools/check-res-keys.mjs` — 实跑 exit 0，507 键成对（§5 命令 1）。
  2. `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` — CI 同款在 `build-winui.yml:71-73`。
  3. `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` — `README.md:122-123`；本机 `C:/Program Files/dotnet/dotnet.exe` 存在（`test -f` 通过）。
  4. `cd engine/cli && node --test` — `engine/cli/package.json` 的 `scripts.test = "node --test"`，`engine/cli/test/` 有 `cli.test.js` 等 10 个测试文件。
  5. `cd engine/gui && npm test` — `engine/gui/package.json` 的 `scripts.test = "node --test"`，`engine/gui/test/` 有 `gui.test.js` 等 14 个测试文件。
  6. `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` — 文件存在，参数 `-Port/-MutexName/-WorkDir/-Keep`（`smoke.ps1:18-23`）。
  7. `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` — 文件存在，参数 `-Port/-WorkDir/-Keep`（`smoke-ui.ps1` 头部）；目前确无 only 透传参数，设计加 `-UcOnly` 的缺口判断属实。
- 冒烟行与反向验证可执行性：`smoke-ui/Program.cs` 已有 only 开关机制（`:1367-1375`）、`StartShell`（`:1402-1432`，可加环境变量透传）、`LoadResw` 从 `--strings` 读串表、`_resw`/`En()` 期望值机制（`:8345-8352` 等）；stub 用 `HttpListener` 在 `127.0.0.1` 回环端口监听（本机非管理员实测可绑定，§5 命令 3）；`ENGINE_GUI_UPDATE_API_BASE` 作为唯一注入口可行。UC-01~UC-15 与 D-UC-13 反向验证逐行对应目标状态，能落到具体断言行。残留细节见 I-2（UC 段窗口尺寸）与 I-3（stub 环境变量是否覆盖全部子壳）。
- DR-03 文档同步清单：D-UC-14（`00-decisions.md:388-407`）具体到文件与章节，逐项核对：
  - `RELEASING.md`（D-UC-11 逐字表）— 存在且行号/条数对得上（§3.1 第 4 项）。
  - `engine/gui-winui/README.md` — 工程结构 `:12-52`（设计指 Infrastructure `:20-52`）、MainWindow 行 `:72-74`、AboutPage 行 `:80`、构建与发布 `:119-161`、冒烟说明 `:134-160`、CI 已知取舍 `:257-258`、壳生命周期 `:277-282`、本地化 `:284-291` 全部实存；**但结构补文件漏了 `BootFailure.cs`（W-2）**。
  - 根 `README.md` — 核心特性桌面客户端条 `:31`、引擎组成桌面客户端行 `:61`、版本节 `:92-95` 实存。
  - `engine/manual/04-workbench.md` — 启动 `:8-9`、界面导览表 `:12-19`、操作历史 `:54-56` 后排障速查 `:58-63`（设计 `:58-61`）实存；插入「版本检查与更新」位置成立。
  - `engine/manual/08-maintenance.md` — 拓扑表 `:12`、发版流程 `:16-42`、FAQ `:68-90`、版本与兼容 `:92-98` 实存。
  - `engine/gui-winui/tools/smoke-ui/Program.cs` 头注/参数/UC 行表、`smoke-ui.ps1` 的 `-UcOnly`、各改动文件头注均已列入。
- 未在 Gate 1 实跑的命令（设计阶段未改代码，不伪造结果）：`dotnet restore --locked-mode`、`dotnet build`、`engine/cli` 的 `node --test`、`engine/gui` 的 `npm test`、`smoke.ps1`、`smoke-ui.ps1`（详见 §5）。

### 3.6 文档自身（占位符 / 引用 / 矛盾） — **PASS**（附 W-2 / I-1 / I-5 / I-7）

- 文首有文件级 `📎 全文级参考示例（demo）声明`（`:3`），示例版本号/夹具/tag 均按示例标注；无 TODO/TBD/待补/`<placeholder>` 残留；正文无 profile 专名、无绝对项目路径、无敏感凭据（ER-01/ER-02/ER-05 自查通过）。
- 引用行号抽查（`AboutPage.xaml(.cs)`、`MainWindow.xaml(.cs)`、`ShellViewModel.cs`、`ServerHost.cs`、`EngineApi.cs`、`App.xaml`、`Resources.json`、`check-res-keys.mjs`、`smoke.ps1`、`smoke-ui.ps1`、`RELEASING.md`、`build-winui.yml`、RW/手册/INDEX、Vue 字典）绝大部分准确；少量区间偏差见 I-5。
- 内部矛盾：文件数两处不一致（W-2）；请求数表述一处算术不清（I-1）；反向验证一行措辞含糊（I-7）；其余前后表述（状态表、枚举、文案键、验证计划行号）互相对得上。

## 4. 发现明细

### W-1（WARN）GitHub JSON 的 snake_case 字段与 `JsonSerializerDefaults.Web` 同口径解析对不上

- **位置**：`00-decisions.md:147`（D-UC-3 第 5 条「解析用 `System.Text.Json`（忽略大小写/未知字段，与 `EngineApi.cs:82` `JsonSerializerDefaults.Web` 同口径）」）、`:277`（`ReleaseCandidate(TagName, Draft, Prerelease, HtmlUrl, PublishedAt)`）、`:341`（stub JSON 字段写作 `tag_name` / `draft` / `prerelease` / `html_url` / `name`）。
- **证据**：本机服务载荷是 camelCase（`EngineApi.cs:30-42` 的 `EngineVersion` 等，`server.js` 输出 camelCase），所以 `EngineApi.cs:82` 用 `JsonSerializerDefaults.Web`（CamelCase 命名 + 大小写不敏感）没问题；但 GitHub REST 的释放列表返回的是 snake_case 键（`tag_name`、`html_url`、`published_at`、`draft`、`prerelease`），tag 列表是 `name`。`JsonSerializerDefaults.Web` 的命名策略把 `TagName` 映射为 `tagName`，大小写不敏感比较也匹配不到 `tag_name`（下划线 vs 大写字母）——`TagName`/`HtmlUrl`/`PublishedAt` 会读成缺字段。
- **影响**：若实现照 D-UC-3 第 5 条直接反序列化到 `ReleaseCandidate`，每一条 Release 都会因缺 `tag_name` 被丢弃，客户端线永远「查不到」；引擎线 `/tags` 的 `name` 恰好能对上（纯小写单词），但 releases 线必然失败。实现段的 UC-03/UC-04 等 stub 测试（stub 用 `tag_name`）会把它抓红，但在设计层写清楚更省返工。
- **建议**：在 D-UC-3 / D-UC-9 明确二选一并写进设计：① 给 DTO 的 snake_case 字段加 `[JsonPropertyName("tag_name")]` / `[JsonPropertyName("html_url")]` / `[JsonPropertyName("published_at")]`（`draft` / `prerelease` / `name` 也能显式标出）；或 ② 用 `JsonDocument` + `JsonRead.cs` 的 `Str/Bool` 弱契约读取（仓内已有先例，`JsonRead.cs:1-60`），再在 UC-01 补一条「snake_case 载荷解析成功」的纯函数/解析断言。不要把「与 `JsonSerializerDefaults.Web` 同口径」原样留给实现。

### W-2（WARN，低）新增文件数前后不一致，README 结构同步漏 `BootFailure.cs`

- **位置**：`00-decisions.md:118`（D-UC-1 影响面「`engine/gui-winui/Infrastructure/` 新增两个文件」）vs `:277-279`（D-UC-9 新建 `UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs` 三个文件）与 `:285`（影响面「新增 3 个文件」）；`:395`（D-UC-14 的 `engine/gui-winui/README.md` 工程结构只写加 `UpdateCheckCore.cs` 与 `UpdateCheckService.cs`，未提 `BootFailure.cs`）。
- **影响**：实施时若按 D-UC-14 改 README 工程结构，`Infrastructure/` 会漏列 `BootFailure.cs`，与 DR-03 的文档同步要求不一致；D-UC-1 的「两个文件」也与 D-UC-9 自述打架。
- **建议**：`:118` 改「新增三个文件」；`:395` 的 README 结构项补上 `BootFailure.cs`（纯 C#：`ServerStartResult` 枚举与文案键映射），并顺带把 D-UC-9 `:277-279` 三个文件名与 README 一致列出。

### 提示项（I-1 ~ I-7）

| 编号 | 位置 | 内容与证据 |
|------|------|-----------|
| I-1 | `00-decisions.md:170`（D-UC-5 第 1 条） | 「两线各 1 次请求，正常单页即 4 个 HTTP 请求中的 2 个」计数不通：正常单页一轮就是 2 个 HTTP 请求（`releases?page=1` + `tags?page=1`），不存在「4 个中的 2 个」。建议改为「正常单页一轮共 2 个请求」 |
| I-2 | `00-decisions.md:342-360`（D-UC-12 第 4 条） | PM / OS 段都在段首定窗口尺寸（`Program.cs:10085` `TallWindowForPM`、`:11084` `TallWindowForOS`，均为 1440×1700 逻辑 × 系统缩放），而 UC 段未写「段首先定窗口」。`--uconly` 跳过前面各期后沿用壳的默认窗口尺寸，UC-12 又要在关于页跑 `ScanOutOfBoundsPage`（`Program.cs:9237-9280` 按窗口矩形判越界），建议 UC 段首同样调用宽松窗口尺寸（复用 `TallWindowForOS` 或同款），保证 `--uconly` 反向验证与 UC-12 扫描结论稳定 |
| I-3 | `00-decisions.md:282`、`:341`（D-UC-9 第 6 条 / D-UC-12 第 3 条） | 一边说「把 `ENGINE_GUI_UPDATE_API_BASE` 设进所有子壳进程环境」，一边说「`StartShell` 加可选参数传额外环境变量，既有调用不改」。若只有 UC 调用传该参数，前面 A–H/P2–P6/PM/OS 的壳不会带 stub 环境变量，会去打真实 GitHub。建议写清：`StartShell` 默认从驱动已启动的 stub 取地址写入 `psi.EnvironmentVariables`（既有调用自然覆盖），或驱动 `Main` 先 `Environment.SetEnvironmentVariable` 让子进程继承；可选参数只用于额外覆盖 |
| I-4 | `00-decisions.md:309-315`（D-UC-11 逐字改动） | 用户定案给的 `engine-root` 闭包路径组与 `EngineGuiWinUI.csproj:79-85` 的实际发布拷贝项有细微出入：csproj 还拷贝 `..\cli\package.json`（`:80`，不在 `engine/cli/lib/**` 里），而 `engine/gui/**` 实际只拷贝 `server.js` 与 `lib/**`（`:82-83`）。定案文字应逐字照抄（设计已做到），此处只提示维护上可考虑把 `engine/cli/package.json` 补进闭环描述（版本同步三处会一起 bump，通常不单独漏，但文件本身在发布闭包内） |
| I-5 | `00-decisions.md:103`、`:291`、`:395`、`:252` | 行号区间小偏差（不影响结论，设计已声明「行号以当前仓库为准」）：`Program.cs` 的 `StartShell` 实际 `1402-1432`（设计 `:1402-1428`）；`LeakDataIds` 实际 `9140-9176`（设计 `:9140-9186`）；`LeakWhy` 实际 `9204-9214`（设计「`:9200-9210` 附近」）；`RELEASING.md:51` 现写关于页显示「客户端版本 / 引擎版本」，实际关于页行键是 `PageAbout.EngineCli` / zh 值「引擎 CLI」（`zh-CN.mjs:400`、`AboutPage.xaml.cs:44`）——改动该节时可顺手对齐 |
| I-6 | `00-decisions.md:169-178`（D-UC-5）与 `ShellViewModel.cs:38,76-83,107-112`、`AboutPage.xaml.cs:65-79` | 壳层 `UpdateBar` 判断「引擎落后」要用内置引擎版本；设计说 `ApplyUpdateBar` 订阅 `Shell.SettingsChanged`，而 `CurrentSettings` 由 `ShellViewModel.NoteSettings` 写入（启动 `ApplyServerPreferencesAsync` 与各页面取/存 settings 时）；`AboutPage.LoadEngineInfoAsync` 目前只直接调 `Api.GetSettingsAsync()`（`:69`）不调 `NoteSettings`。若启动那次 settings 失败、随后关于页才读到版本，关于页能显示而壳层条拿不到内置引擎版本。建议 AboutPage 读到 settings 后 `Shell.NoteSettings(s)`（或统一从 `CurrentSettings` 取） |
| I-7 | `00-decisions.md:382`（D-UC-13 末行） | 「把 `NodeFailed` 错映射到 `Shell.BootFailedNoEngine` → UC-01 映射断言与 UC-14 红；UC-13 仍红/绿按原映射」措辞含糊：只改 `NodeFailed` 映射时 `EngineRootMissing` 映射不变，UC-13 应仍是绿的。建议改为「UC-13 仍绿」 |

## 5. 实跑与未跑

**本次 Gate 1 实跑（只读 / 临时进程，未改仓内文件与源码）**

1. `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：507 键成对 · 14 条规则通过`，exit 0。
2. `node --input-type=module`（stdin 脚本，读 `engine/gui/src/lang/zh-CN.mjs`）：Vue 字典 `488` 键 / `476` 个唯一值；D-UC-7 的 16 条 zh 新值与 Vue zh 值集合碰撞 = `[]`（0）；16 条 en 新值 R4 / R14 / R3 / 泄漏启发式失败 = `[]`；em dash（U+2014）出现在 `Shell.UpdateAvailable`、`Shell.EngineBehind`、`Shell.BootFailedNoEngine` 三条，符合 R4 范围与既有 `Shell.BootFailed` 风格。
3. PowerShell 非管理员 `New-Object System.Net.HttpListener` 绑定 `http://127.0.0.1:<端口>/` 与 `http://localhost:<端口>/` → 输出 `started-127` / `started-localhost`（验证本地 stub 监听口可行）。
4. 源码逐项实读/检索（`Read`、`grep -n`、`sed -n`、`nl -ba`）：`engine/gui-winui/Views/AboutPage.xaml(.cs)`、`MainWindow.xaml(.cs)`、`ViewModels/ShellViewModel.cs`、`Infrastructure/{ServerHost,EngineApi,Services,NativeLauncher,LocalizationService,LaunchOptions,JsonRead}.cs`、`Views/PageBase.cs`、`Views/NavigationRegistry.cs`、`App.xaml`、`EngineGuiWinUI.csproj`、`Strings/{zh-CN,en-US}/Resources.json`（`PageAbout.*` / `Shell.*` 行）、`tools/check-res-keys.mjs`、`tools/smoke.ps1`、`tools/smoke-ui.ps1`、`tools/smoke-ui/{Program.cs,SmokeUi.csproj}`、`engine-manifest.json`、`engine/cli/package.json`、`engine/gui/package.json`、`engine/gui/src/lang/{zh-CN,en}.mjs`、`.github/workflows/build-winui.yml`、`RELEASING.md`、根 `README.md`、`engine/gui-winui/README.md`、`engine/manual/{04-workbench,08-maintenance,01-quick-start}.md`、`engine/INDEX.md`、`.claude/rules/engine-rules.md`、`.claude/skills/validation/SKILL.md`、`.claude/settings.json`。

**未跑（设计阶段不改产品代码，不伪造结果；命令存在性已核对）**

- `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode`、`"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release`、`cd engine/cli && node --test`、`cd engine/gui && npm test`、`smoke.ps1`、`smoke-ui.ps1` —— 属实现段门禁；本轮未执行（只核对了命令/工程/测试文件存在与 CI 引用）。
- GitHub API 真实网络调用未执行（私有仓匿名 404 口径按 GitHub 行为与设计假设，本轮未实测外网）。

## 6. 总结

- **判定：WARN**（无 CRITICAL 失败，按用户门控策略暂停等用户确认）。
- G1-01~G1-11：**10 项通过**（G1-01/03/04/05/06/07/09/10/11，其中 G1-01 附 W-2、G1-03/G1-05/G1-11 附 W-1、G1-04/G1-10 附注）、**1 项不适用**（G1-08，无自建接口路径）。
- 发现统计：**WARN 建议项 2 条**（W-1 JSON snake_case 字段映射；W-2 文件数不一致与 README 结构漏 `BootFailure.cs`）；**提示 7 条**（I-1~I-7）。
- 逐查结果：用户七条定案全部落在设计里并与真实代码吻合（§3.1）；GitHub 取数、版本比较、静默策略、串表白名单、文案 R3/R4/R5/R6/R9/R14、启动失败三种原因与传递链路均已核对/实跑通过；主要待定项只剩 W-1 的解析口径与 W-2 的文档一致性问题。
