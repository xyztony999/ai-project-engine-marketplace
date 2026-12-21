# Gate 1 复核报告 — engine-gui-update-check（v1.1 修订复核）

> 📎 **参考示例（demo）——文件级声明**：本复核记录中出现的版本号（`1.2.0`、`9.9.9`、`1.10.0` 等）、测试标签（`UC-01`…`UC-15`）、夹具目录名、stub 响应与示例 URL 一律是中性示例或占位说明，只用于指称设计文档与源码中的断言和证据位置，不对应真实发布内容；真实版本一律以 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 与 `engine-manifest.json` 的 `engine.version` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-gui-update-check |
| 复核对象 | `engine/design/engine-gui-update-check/00-decisions.md` v1.1（553 行，mtime 2026-12-20 22:49） |
| 依据报告 | `engine/design/engine-gui-update-check/01-gate1-report.md` §4（W-1、W-2、I-1~I-7；判定 WARN） |
| 复核时间 | 2026-12-20 |
| 执行者 | Gate 1 复核员（只查不改；除本复核记录外未改任何文件） |
| **判定** | **PASS**（W-1、W-2、I-1~I-7 共 9 条全部已解决；未发现仍未解决或新引入的问题） |

## 0. 结论先行

- Gate 1 报告 §4 的 **2 条 WARN 建议项 + 7 条提示项全部已解决**，逐条证据见 §1；重点专项核对（W-1 全文口径统一与 UC-01 断言一致、W-2 三处文件数与 README 清单一致、I-2/I-3 可执行性）见 §2。
- 修订记录与版本号已更新：头部 `版本 = v1.1`（`00-decisions.md:7`）、修订状态（`:12`）、§4.3 逐条回应（`:531-545`）、文末更新记录 v1.0→v1.1（`:551-552`）。
- 未发现新引入的自相矛盾或会让实现做错的表述；工作区核对未发现本轮改动代码或其他产品文件（§3）。

## 1. 逐条复核（已解决 / 未解决 + 证据）

| 编号 | 判定 | 证据（设计文档 → 源码/实读核对） |
|------|------|------------------------------------|
| **W-1** GitHub JSON snake_case 与 `JsonSerializerDefaults.Web` 对不上 | **已解决** | ① 设计 `00-decisions.md:149`（D-UC-3 第 5 条）已把解析写死为方案①：`GitHubReleaseDto` 的 `TagName`/`Draft`/`Prerelease`/`HtmlUrl`/`PublishedAt` 分别显式标 `[JsonPropertyName("tag_name")]`/`[JsonPropertyName("draft")]`/`[JsonPropertyName("prerelease")]`/`[JsonPropertyName("html_url")]`/`[JsonPropertyName("published_at")]`，`GitHubTagDto.Name` 标 `[JsonPropertyName("name")]`；改用 `System.Text.Json.JsonSerializer.Deserialize` 默认选项（不设 Web 命名策略），并明确由 `UpdateCheckCore.TryParseReleasesJson` / `TryParseTagsJson` 承担解析、坏 JSON/根非数组/字段类型不符返回 `false`。② `00-decisions.md:279`（D-UC-9 第 1 条）同步列出同一组 DTO 属性映射与 `TryParse*` 签名。③ `00-decisions.md:349`（UC-01）补了 snake_case 载荷解析断言（`tag_name`/`draft`/`prerelease`/`html_url`/`published_at` → 正确 `ReleaseCandidate`；tags `[{"name":"v1.2.0","commit":{"sha":"deadbeef"}}]` → `v1.2.0`；坏 JSON/根非数组/`tag_name` 非字符串返回 `false`），与 D-UC-3/D-UC-9 签名和失败口径一致。④ 全文检索 `JsonSerializer|JsonDocument|JsonRead|忽略大小写|同口径|反序列化|snake_case|JsonPropertyName`：仅 `:149`/`:279`/`:349`/`:398`/`:537`/`:552` 命中相关解析口径，旧句「与 `JsonSerializerDefaults.Web` 同口径」已不存在（`:149` 只作「不用 `JsonSerializerDefaults.Web`」的否定表述）；`§0.5` 关于 `EngineApi` 的条目（`:89`）只描述本机服务 HttpClient，不再与 GitHub 解析混写。字段名与 D-UC-3 使用字段表（`:141`）逐项一致。 |
| **W-2** 新增文件数不一致 + README 结构漏 `BootFailure.cs` | **已解决** | ① D-UC-1 影响面改为「`engine/gui-winui/Infrastructure/` 新增三个文件（`UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs`）」（`00-decisions.md:120`）。② D-UC-9 分 1/2/3 条新建这三个文件（`:279`/`:280`/`:281`），影响面写「新增 3 个文件」（`:287`），§4.1 自检写「两个纯文件 + 一个服务文件」（`:499`，合计 3，一致）。③ D-UC-14 的 WinUI README 工程结构同步（`:398`）已按 `NativeLauncher.cs` 之后依次列出 `UpdateCheckCore.cs`、`BootFailure.cs`（纯 C#：`ServerStartResult` 枚举与 `BootFailure.KeyFor` 映射，无 WinUI 依赖）、`UpdateCheckService.cs` 三个文件，与 D-UC-9 的 3 个文件名逐一对应；实读 `engine/gui-winui/README.md:20-52` 的 `Infrastructure/` 段确含 `NativeLauncher.cs`（`:42`），插入位置成立。④ 全文检索「两个文件」已无残留；`:284`/`:342` 的「两个纯文件」指链接进 `SmokeUi.csproj` 的 `UpdateCheckCore.cs` 与 `BootFailure.cs` 两个文件，与新增文件总数 3 不冲突。 |
| **I-1** 请求数表述「4 个 HTTP 请求中的 2 个」不通 | **已解决** | `00-decisions.md:172`（D-UC-5 第 1 条）改为「两线各 1 次请求，正常单页一轮共 2 个请求」；与 UC-02 `:350`「stub 收到 2 次请求」、UC-03 `:351`「请求次数 +2」、UC-08 `:356`「期间请求次数只增加 2」、UC-11 `:359`「请求次数仍为 2」及 D-UC-15 `:421`「每进程启动最多一轮（2 个请求）」一致。全文检索 `4 个 HTTP|4 个请求` 无命中。 |
| **I-2** UC 段未写段首先定窗口尺寸 | **已解决（可执行）** | `00-decisions.md:345`（D-UC-12 第 4 条）已写明「UC 段段首先定窗口尺寸——复用 `TallWindowForOS` 或同款 1440×1700 逻辑 × 系统缩放，保证 `--uconly` 跳过前面各期后 UC-12 的 `ScanOutOfBoundsPage` 结论稳定」。实读源码：`TallWindowForOS` 定义在 `engine/gui-winui/tools/smoke-ui/Program.cs:11044-11060`（`SetWindowPos` 请求 `1440×1700 × DpiAware.SystemScale`，`:11050-11052`），OS 段在段首 `:11084` 调用、调用前于 `:11067` 回填 `_mainHwnd`；`ScanOutOfBoundsPage` 定义在 `:9237-9280`，按 `_window.BoundingRectangle`（`:9240`）与 `_mainHwnd`（`:9250`）判越界（`:9273`）。按现有 `RunOSSegments` 同款头部（先取 `_window`/`_mainHwnd` 再调、或复写同尺寸设置）即可落地；`--uconly` 预写 settings 的形状也与既有 `--osonly`（`Program.cs:324-335`）一致。 |
| **I-3** stub 环境变量注入口径不明确 | **已解决（可执行）** | `00-decisions.md:284`（D-UC-9 第 6 条）、`:344`（D-UC-12 第 3 条）、`:70`（§0.4 第 4 条）、`:167`（D-UC-4 影响面）口径一致：由驱动 `Main` 在第一次 `StartShell` 之前起本地 stub，`StartShell` 默认从已启动 stub 取地址写入 `psi.EnvironmentVariables["ENGINE_GUI_UPDATE_API_BASE"]`（`ShellDebugger` 分支同样写进传出的 env 字典），既有调用自然覆盖全部子壳，可选参数只用于额外环境变量覆盖（如 UC-14 的 `PATH`）。实读源码：`StartShell` 在 `Program.cs:1402-1432`，设置 `psi.EnvironmentVariables` 后 `if (_dbgOut != null)` 分支（`:1418-1423`）逐项把 `psi.EnvironmentVariables` 拷进传给 `ShellDebugger.Start` 的 `env` 字典，因此只要在分支前写入即两条启动路径同时覆盖；全部现有壳启动调用点 `:339`、`:8430`、`:8459`、`:8632`、`:9026` 均走 `StartShell`，可执行。UC-13/UC-14 的启动失败实例在启动阶段即失败、不进入更新检查，无额外注入缺口。 |
| **I-4** 闭包路径与 csproj 实际拷贝清单细微出入未记 | **已解决** | `00-decisions.md:96`（§0.5）与 `:319`（D-UC-11 闭包描述补充）已写明：除定案列出的路径外，csproj 还拷贝 `engine/cli/package.json`（`EngineGuiWinUI.csproj:80`，不属于 `engine/cli/lib/**`），`engine/gui` 只拷 `server.js`（`:82`）与 `lib/**`（`:83`）；定案文字在 `RELEASING.md` 中逐字保留不动（`:311-316`）。实读 `EngineGuiWinUI.csproj:79-85`：`:79` manifest、`:80` cli/package.json、`:81` cli/lib/**、`:82` gui/server.js、`:83` gui/lib/**、`:84` doc-center/**、`:85` profiles/**，与设计所列逐项一致。 |
| **I-5** 行号区间漂移 + `RELEASING.md:51` 关于页行名 | **已解决** | ① `StartShell` 全文统一为 `:1402-1432`（`00-decisions.md:70`/`:105`/`:167`/`:284`/`:344`），实读 `Program.cs:1402-1432` 精确吻合。② `LeakDataIds` 改为 `:9140-9176`（`00-decisions.md:105`），实读 `Program.cs:9140` 起、`:9176` 结束。③ `LeakWhy` 改为 `Program.cs:9204-9214`（`00-decisions.md:254`），实读 `Program.cs:9204-9214` 精确吻合。④ `RELEASING.md:51` 现句实读为「关于页分两行显示『客户端版本 / 引擎版本』」；D-UC-11 `:314` 已要求对齐为「客户端版本 / 引擎 CLI」（现有行键 `PageAbout.EngineCli`，即内置引擎版本），并注明本模块另增「客户端最新版本 / 引擎最新版本」两行；实读 `AboutPage.xaml.cs:44` 用 `PageAbout.EngineCli`、`engine/gui/src/lang/zh-CN.mjs:400` 值为「引擎 CLI」。全文检索旧范围 `1402-1428|9140-9186|9200-9210` 无残留。 |
| **I-6** 壳层提示条拿不到关于页读到的内置引擎版本 | **已解决** | `00-decisions.md:173`（D-UC-5 第 2 条）已写明：`AboutPage` 读到 `GET /api/settings` 后调用 `Shell.NoteSettings(s)`（与设置页/列表页同一入口，`ShellViewModel.cs:107-112`），让 `Services.Shell.CurrentSettings` 带上 `EngineVersion`；壳层 `ApplyUpdateBar` 统一从 `CurrentSettings` 取内置引擎版本并订阅 `SettingsChanged`；settings 读取失败则不调 `NoteSettings`，引擎当前版本按未知处理（`EngineVersionUnknown`，与 D-UC-6 状态表 `:210` 一致）。实读：`PageBase.cs:35` 暴露 `Shell`；`SettingsPage.xaml.cs:78` 与 `ProjectListViewModel.cs:275` 已有 `NoteSettings` 先例；`ShellViewModel.cs:26` 定义 `SettingsChanged`、`:107-112` 赋值 `CurrentSettings` 并触发事件；`AboutPage.xaml.cs:65-79` 现状确实只调 `Api.GetSettingsAsync()`，设计补 `Shell.NoteSettings(s)` 的改动成立。 |
| **I-7** 反向验证末行措辞含糊 | **已解决** | `00-decisions.md:385`（D-UC-13 末行）已改为「UC-01 映射断言与 UC-14 红；UC-13 仍绿」。逻辑核对：只把 `NodeFailed` 错映射到 `Shell.BootFailedNoEngine` 时，`EngineRootMissing` 映射不变，UC-13（缺 `engine-root` → `Shell.BootFailedNoEngine`）保持绿；UC-01 的 `KeyFor(NodeFailed) == Shell.BootFailed` 断言与 UC-14（缺 node → `Shell.BootFailed`）变红，与 D-UC-10 `:299`「UC-01 与 UC-14 红」一致。 |

## 2. 重点专项核对

### 2.1 W-1：解析方式全文统一，UC-01 断言与之一致

- 统一性：全文仅一处口径（默认选项 + `[JsonPropertyName]` 显式映射），出现在 D-UC-3 `:149`、D-UC-9 `:279`，D-UC-14 `:398` 的 README 描述也写「GitHub 载荷 snake_case 解析」，§4.3 `:537` 与更新记录 `:552` 复述一致；无任何章节再出现「与 `JsonSerializerDefaults.Web` 同口径」「忽略大小写」等旧表述。
- 可落地性：`[JsonPropertyName]` 属 BCL `System.Text.Json.Serialization`，不引新 NuGet（与 `:283`「只用 BCL `System.Net.Http`、`System.Text.Json`」一致）；`GitHubTagDto` 只有 `Name` 一个属性，默认选项会忽略未知 `commit` 等字段（与 `:149` 括注一致）；`published_at` 为可选 string（`:141`），解析失败/类型不符走 `JsonException` → `false`（`:149`），与 UC-01 的 `tag_name` 非字符串返回 `false` 断言（`:349`）一致。
- 签名一致：`TryParseReleasesJson(string json, out List<ReleaseCandidate>)` / `TryParseTagsJson(string json, out List<string>)` 在 `:149` 与 `:279` 完全相同；UC-01 用 `TryParseReleasesJson` 断言得到正确 `ReleaseCandidate`、用 `TryParseTagsJson` 断言得到 `v1.2.0`，与返回类型一致。

### 2.2 W-2：三处文件数与 README 清单一致

| 位置 | 表述 | 核对 |
|------|------|------|
| `00-decisions.md:120`（D-UC-1） | 新增三个文件（`UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs`） | 3 个，列出全部文件名 |
| `00-decisions.md:279-281`（D-UC-9 1~3） | 分别新建上述 3 个文件 | 3 个，文件名逐一对应 |
| `00-decisions.md:287`（D-UC-9 影响面） | 新增 3 个文件 | 一致 |
| `00-decisions.md:499`（§4.1 自检） | 两个纯文件 + 一个服务文件 | 合计 3，一致 |
| `00-decisions.md:398`（D-UC-14 README 工程结构） | 依次加 `UpdateCheckCore.cs`、`BootFailure.cs`、`UpdateCheckService.cs` | 3 个，补齐 `BootFailure.cs`，与 D-UC-9 顺序/文件名一致；实读 `engine/gui-winui/README.md:20-52` 结构段与 `NativeLauncher.cs:42` 插入点为真 |

### 2.3 I-2 / I-3：可执行性

- **I-2 可执行**：`TallWindowForOS` 为 `Program.cs` 内 `private static`（`:11044`），UC 段同文件可直接复用；尺寸常数（1440×1700 逻辑 × 系统缩放）与 OS 段实测一致（`:11049-11052`）；`ScanOutOfBoundsPage` 已在 `:9237` 存在。唯一实现依赖是调用前须像 OS 段 `:11067` 那样回填 `_mainHwnd`（否则 `TallWindowForOS` 在 `:11048` 静默返回），该做法在同段源码中现成可照抄，不构成设计缺陷。
- **I-3 可执行**：`StartShell` 签名现为 `StartShell(string? home = null)`（`Program.cs:1402`），追加可选环境变量参数不影响既有调用；默认注入点在 `psi.EnvironmentVariables` 赋值段（`:1412-1417`）之后、`_dbgOut` 分支（`:1418`）之前即可同时覆盖 `Process.Start(psi)`（`:1427`）与 `ShellDebugger.Start(..., env, ...)`（`:1423`，`env` 由 `:1421-1422` 从 `psi.EnvironmentVariables` 拷出）；全部现有壳启动点（`:339`/`:8430`/`:8459`/`:8632`/`:9026`）均经 `StartShell`。设计在 `:284`、`:344`、`:70`、`:167`、`:541` 五处口径一致。

## 3. 修订记录与工作区核对

- 版本与记录：`00-decisions.md:7` `v1.1`；`:11-12` 输入源/修订状态已写明按 Gate 1 报告修订；`:531-545` §4.3 逐条回应 9 条且落点与正文实际位置一致；`:551-552` 更新记录含 v1.0、v1.1 两行。Gate 1 报告本身（`01-gate1-report.md`）未被改动（mtime 22:36，早于修订后的 `00-decisions.md` 22:49）。
- 改动范围：`ls -la engine/design/engine-gui-update-check/` 显示目录内仅 `00-decisions.md`（22:49）晚于 `01-gate1-report.md`（22:36）；`find engine/gui-winui -type f -newermt "2026-12-20 22:36:30"` 无输出；`git status --short` 仍只有 Gate 1 报告已记录的主会话并行改动（`M engine-manifest.json`、`M engine/INDEX.md`、未跟踪 `profiles/dotnet-*`）与未跟踪的设计目录，未发现本轮改动代码或其他产品文件。

## 4. 复核方式与未执行项

**本次复核实读/实跑**

- 全文读取 `00-decisions.md`（1~553 行）与 `01-gate1-report.md`（1~227 行）。
- 源码逐项实读（`Read` / `nl -ba` / `grep -n`）：`engine/gui-winui/tools/smoke-ui/Program.cs`（`StartShell:1402-1432`、参数解析 `:1361-1375`、泄漏/越界扫描 `:9137-9296`、`TallWindowForOS:11044-11060` 与调用 `:11084`、`RunOSSegments:11062-11069`、`StartShell` 调用点 `:339`/`:8430`/`:8459`/`:8632`/`:9026`）、`engine/gui-winui/ViewModels/ShellViewModel.cs`（`:26`/`:37-38`/`:60`/`:66-70`/`:107-112`）、`engine/gui-winui/Views/AboutPage.xaml.cs`（`:12`/`:44`/`:65-79`）、`engine/gui-winui/Views/AboutPage.xaml`（`:55-80`）、`engine/gui-winui/Views/PageBase.cs`（`:35`/`:105-109`）、`engine/gui-winui/Views/SettingsPage.xaml.cs:78`、`ProjectListViewModel.cs:275`、`engine/gui-winui/EngineGuiWinUI.csproj:79-85`、`engine/gui-winui/README.md:20-52`、`RELEASING.md:40-60`、`engine/gui/src/lang/zh-CN.mjs:396-404`、`engine/gui-winui/tools/smoke-ui/SmokeUi.csproj:1-21`。
- 检索/状态命令：`grep -n "JsonSerializer|..." 00-decisions.md`（解析口径全文扫描）、`grep -n "两个文件|三个文件|..." 00-decisions.md`（文件数扫描）、`grep -n "1402-1428|9140-9186|9200-9210|4 个 HTTP|..." 00-decisions.md`（旧表述残留扫描）、`git status --short`、`ls -la engine/design/engine-gui-update-check/`、`find engine/gui-winui -type f -newermt "2026-12-20 22:36:30"`。

**未执行（本轮为设计复核、无代码改动，不伪造结果）**

- `dotnet restore --locked-mode`、`dotnet build`、`engine/cli` 的 `node --test`、`engine/gui` 的 `npm test`、`smoke.ps1`、`smoke-ui.ps1`、`node engine/gui-winui/tools/check-res-keys.mjs` —— 属实现段门禁；本轮未改代码与串表，未重跑，Gate 1 报告中的基线结果继续有效。
- 真实 GitHub API 调用未执行（设计仍按私有仓匿名 404 静默口径）。

## 5. 总结

- **判定：PASS**。
- W-1、W-2、I-1~I-7 全部在 `00-decisions.md` v1.1 中落实到正文（D-UC-3/5/9/10/11/12/13/14 与 UC-01、§4.3、更新记录），并与实读源码（行号、函数签名、工程结构与拷贝清单）吻合。
- 未发现仍未解决或新引入的问题；无 findings。
