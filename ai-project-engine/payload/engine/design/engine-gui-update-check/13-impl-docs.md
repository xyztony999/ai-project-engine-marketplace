# engine-gui 桌面客户端新版本检查与启动失败提示分因 — 文档同步实施记录

> 📎 **参考示例（demo）——文件级声明**：本记录中出现的版本号（如 `1.2.0`、`9.9.9`）、tag 名、测试标签与示例路径一律是中性示例或占位说明，只用于指称设计文档与文档改动位置，不对应真实发布内容；真实版本以 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 与 `engine-manifest.json` 的 `engine.version` 为准。本记录不含真实令牌、账号、凭据或私密地址。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-update-check（文档同步步） |
| 依据 | 同目录 `00-decisions.md` v1.1：D-UC-11（`RELEASING.md` 逐字改动）、D-UC-14（DR-03 文档同步清单） |
| 日期 | 2026-12-21 |
| 范围 | 只改文档（`.md`），不改代码与测试，不 `git commit`；不碰 `engine/INDEX.md`、`engine/gui/**`、`engine/cli/**`、`profiles/**`、`.claude/**`、`engine/gui/src-tauri/**`、`engine-manifest.json` |
| 本次改动文件 | `RELEASING.md`、`README.md`（仓库根）、`engine/manual/04-workbench.md`、`engine/manual/08-maintenance.md`；新增本记录 `engine/design/engine-gui-update-check/13-impl-docs.md` |
| 未改文件（归属/边界） | `engine/gui-winui/README.md`（已由 WinUI 实施者在 `12-impl-winui.md` 中完成，本步只核对不改）；`engine/gui-winui/tools/smoke-ui/Program.cs`、`tools/smoke-ui.ps1` 与各代码头注（代码/测试，归 WinUI 实施者，本步只核对）；`engine/INDEX.md`（主会话维护）；`engine-manifest.json` 与 `profiles/dotnet-*`（另一会话并行改动） |

## 1. D-UC-14 清单逐项对照

| # | 清单文件 | 处理 | 改了哪一节 / 改了什么（或为什么不用改） |
|---|---------|------|----------------------------------------|
| 1 | `RELEASING.md` | **已改**（本步） | 按 D-UC-11 表逐字改，共 7 处落点，未改其它节：① `:7` 开头核心原则整句替换末尾「两条线互不强制…」旧句为「两条线各自打 tag，但客户端必须带上客户端发布闭包的最新引擎…」；② `:18` 一、引擎发版（`v*` tag → 插件 / 市场）在原有第 3 条后新增「动到 `engine-root` 闭包…还必须随一次 `client-v*` 发版…」一条；③ `:24` 一、客户端发版在原有 `:22` 后新增「本次改动区间里动过 `engine-root` 闭包…就要发 `client-v*`…」一条，并把 `:25`（原 `:23`）改写为「客户端与引擎各自打 tag；…动到 `engine-root` 闭包就必须让客户端跟着发一版（见上一条）。」；④ `:53` 二、客户端版本把「关于页分两行显示『客户端版本 / 引擎版本』」对齐为「客户端版本 / 引擎 CLI」（即内置引擎版本）并注明版本检查段另增「客户端最新版本 / 引擎最新版本」两行；`:54` 在原 `:51` 之后新增「客户端发版判定…」一条；⑤ `:69` 四、A. 引擎发版 checklist 在 A.3 后插入新步骤 4「判断要不要客户端发版…」，原 A.4~A.10 顺延为 `:70-76` 的 A.5~A.11；⑥ `:82` 四、B. 客户端发版 checklist 在 B.2 后插入新步骤 3「确认 `engine-root` 闭包变更随本版带走…」，原 B.3~B.9 顺延为 `:83-89` 的 B.4~B.10；⑦ `:104` 六、安装与升级口径在 WinUI 一条末尾追加「客户端「关于」页会自动对照 GitHub Releases 的 `client-v*` 正式版…检查更新…」一句。闭包原文「`engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`profiles/**`、`engine-manifest.json`」逐处保留，未做 D-UC-11「闭包描述补充」里的改写。 |
| 2 | `engine/gui-winui/README.md` | **不用改**（已由 WinUI 实施者完成，本步只核对） | 逐项核对结果：① 工程结构 `:21` 注明 `EngineGuiWinUI.csproj` 的 `<Version>` 同时是更新检查比较基准；`:24-25` `ServerHost.cs` 行补启动失败分因；`:46-50` 在 `NativeLauncher.cs` 之后依次列出 `UpdateCheckCore.cs` / `BootFailure.cs` / `UpdateCheckService.cs` 及职责；`:59` `Services.cs` 补 `UpdateCheckService`；`:83` MainWindow 行补顶部更新提示条 `UpdateBar`；`:91` AboutPage 行补版本检查段；`:7` 设计清单也已补本模块；② 构建与发布 `:166-180` 补第九期 UC-01…UC-15、`--uconly` / `-UcOnly`、本地 stub 与 `ENGINE_GUI_UPDATE_API_BASE`，`:183-187` 补「构建输出（`bin/`）不带 `engine-root`…请用 `dotnet publish` 输出或安装包」与测试用环境变量说明；③ 壳生命周期 `:307-310` 写明三类原因两类文案（缺 `engine-root` → `Shell.BootFailedNoEngine`；spawn 失败或 20s 端口未就绪 → `Shell.BootFailed`）且 20s 轮询不变；④ CI 构建 `:283-285` 改为指向 `RELEASING.md` 的 `engine-root` 闭包发版硬约定；⑤ 本地化 `:323-324` 补 16 条新键进 `ZH_NATIVE_ONLY`（Vue 本轮不改）。均已在文件里，本步不改。 |
| 3 | `README.md`（仓库根） | **已改**（本步） | ① 「核心特性」桌面客户端一条 `:31` 末尾补「客户端检查新版本（客户端线 + 引擎线提示）与内置引擎版本提示」；② 「引擎组成」桌面客户端行 `:61` 末尾补「关于页可检查更新并给出下载入口」；③ 「版本」节 `:94-95` 的版本数值按设计不改（实现段不 bump 版本）。 |
| 4 | `engine/manual/04-workbench.md` | **已改**（本步） | ① 「启动」桌面客户端句 `:9` 追加「用发布目录或安装包里的客户端，别直接运行构建输出目录（`bin/`）里的 exe」；② 「界面导览」表 `:20` 新增一行「关于 \| 左侧窗格「关于」 \| 客户端与引擎版本信息、版本检查（最新客户端/引擎版本、检查更新、下载入口）、开源链接」；③ 「操作历史」后、「排障速查」前新增「版本检查与更新」一节（`:59-67`）：启动后后台自动查一次、关于页打开 30 分钟内复用 / 超过再查、可点「检查更新」；`client-v*` 正式版（`client-latest` 不计）有更新时显示「下载新版本」打开该版本 Release 页；引擎线最新 `v*` 高于内置引擎时提示「内置引擎落后，建议更新客户端」（客户端不做引擎热更新）；仓库未公开、断网或接口查不到时显示「暂时查不到最新版本，稍后可以再试」不弹错；顶部提示条点「查看」到关于页；④ 「排障速查」原「工作台打不开」一条 `:71-72` 拆成两句：缺内置引擎（`engine-root`）= 用了构建输出 exe，改用发布目录/安装包；提示 Node.js = 安装 Node.js ≥18 并检查 PATH。 |
| 5 | `engine/manual/08-maintenance.md` | **已改**（本步） | ① 「仓库与分发拓扑」GitHub Releases 行 `:12` 补「客户端关于页会检查 `client-v*` 正式版与 `v*` 引擎 tag」；② 「发版流程」引擎发版代码块后的段落 `:32` 补硬约定（动到 `engine-root` 闭包必须随 `client-v*` 发版；只改 `.claude/` 不需要客户端发版，并指向 `RELEASING.md`），客户端发版代码块后 `:42` 补同一判定（自上一条 `client-v*` 以来动过闭包就要发 `client-v*`）；③ FAQ `:90-91` 新增「Q：桌面客户端关于页显示『暂时查不到最新版本』？」——仓库尚未公开或匿名 GitHub API 失败、限流时静默显示这句，不弹错，公开后自然生效，不配置 token（客户端不存凭据），可点「检查更新」再试；④ 「版本与兼容」客户端版本一条 `:102` 补更新检查规则、30 分钟缓存与 `v*` 引擎线提示。 |
| 6 | `engine/gui-winui/tools/smoke-ui/Program.cs` | **不用改**（代码/测试，不属本步；WinUI 实施者已完成） | 只读核对：`:196-197` 头注第九期 UC-01…UC-15 说明、`:291` 与 `:1429` `--uconly` 参数解析、`:12052` `UCRows` 行表、`:12043-12069` UC 段实现均在位；详见 `12-impl-winui.md` §5.1。本步按任务边界不改代码与测试。 |
| 7 | `engine/gui-winui/tools/smoke-ui.ps1` | **不用改**（代码/测试，不属本步；WinUI 实施者已完成） | 只读核对：`:8-9` 用法/头注含 `[-UcOnly]`，`:14` 声明 `[switch]$UcOnly`，`:61` 为真时向 `dotnet run` 追加 `--uconly`。本步不改代码与测试。 |
| 8 | `engine/gui-winui/ViewModels/ShellViewModel.cs`、`Infrastructure/ServerHost.cs`、`Views/AboutPage.xaml(.cs)`、`MainWindow.xaml(.cs)` 头注 | **不用改**（代码注释，随实现交付；WinUI 实施者已完成） | 只读核对：`ShellViewModel.cs:6` 补 `BootFailureKey` 职责；`ServerHost.cs:5` 补 `ServerStartResult` 分因；`AboutPage.xaml:8-9` 与 `AboutPage.xaml.cs:1-6` 补版本检查段职责；`MainWindow.xaml:68-70` 补 UpdateBar 注释；`MainWindow.xaml.cs:10-12` 补启动自动检查 / 提示条 / 启动失败按原因取文案说明。本步不改代码。 |

### 1.1 D-UC-14「不改」清单与边界核对

- `engine/gui/README.md`、`engine/gui/src/**`（Vue 过渡客户端）：按设计不改，本步未碰。
- `engine/cli/**` 文档、`engine/manual/01-quick-start.md`（安装步骤未变，桌面客户端下载口径在 04 章）、`CONTRIBUTING.md`、历史设计文档：按设计不改，本步未碰。
- `engine/INDEX.md`：主会话维护，本步未碰。
- `engine/gui-winui/README.md` 归 WinUI 实施者（本步只读核对，未改）。
- `engine-manifest.json` 与 `profiles/dotnet-*`：另一会话并行改动，本步未碰。
- 未改任何非 `.md` 文件；未 `git commit` / `push` / `stash` / `checkout` / `reset`。

## 2. 自验（本步实跑）

| 命令 | 结果 |
|------|------|
| `git diff --check -- README.md RELEASING.md engine/manual/04-workbench.md engine/manual/08-maintenance.md` | 退出码 0（无空白错误；仅 Git 提示 LF→CRLF 将在下次 checkout 转换，四份文件编辑后仍为 LF，`grep -c $'\r'` 均为 0） |
| node 逐字核对脚本（把 D-UC-11 表内的 10 段引文作为子串在 `RELEASING.md` 里查在/不在） | `D-UC-11 verbatim: 10/10 found`，退出码 0 |
| `grep -n "两条线互不强制\|关于页分两行显示「客户端版本 / 引擎版本」" RELEASING.md` | 无输出，退出码 1（两条与新规定冲突的旧句已消失） |
| `grep -c $'\r' README.md RELEASING.md engine/manual/04-workbench.md engine/manual/08-maintenance.md` | 四份均为 0（保持 LF） |
| `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：523 键成对 · 14 条规则通过`，退出码 0（本步未改串表，作回归确认） |
| 回读 `RELEASING.md`、`README.md`、`engine/manual/04-workbench.md`、`engine/manual/08-maintenance.md` 与 `git diff` | 逐节核对 D-UC-11 / D-UC-14 措辞与落点，见上表 |
| 只读核对 `engine/gui-winui/README.md`、`Program.cs`、`smoke-ui.ps1`、`SmokeUi.csproj` 与各代码头注 | 清单第 2、6、7、8 项已在位（行号见上表） |

未跑：`dotnet build`、`engine/cli` 测试、`engine/gui` 测试、`smoke.ps1`、`smoke-ui.ps1`、Windows 客户端界面走查——本步只改 `.md`，不动代码与测试，这些门禁归 WinUI 实施步骤（结果见 `12-impl-winui.md` §6）；本步也未启动客户端、未占用 47730 端口。

## 3. 观察与未动项（如实登记）

- `RELEASING.md:88`（B.9 验证步骤）仍写「关于页『客户端版本』显示 X.Y.Z、『引擎版本』显示内置引擎版本」。D-UC-11 只要求把原 `:51` 的行名对齐为「客户端版本 / 引擎 CLI」且「不改其它节」，故 `:88` 保持原样；如后续要统一全文件行名，另按文档修订处理。
- 2026-12-21 用户看 Gate 2 报告（WARN，I-1）后定案对齐：已把 `RELEASING.md:88`（B.9 验证步骤）里关于页行名「引擎版本」改为「引擎 CLI」，与 `:53` 一致；只改这一处行名，Release 标题里的 `<引擎版本>` 占位与其它文字未动。
- `README.md` 的「版本」节数值（引擎 `1.2.0` / 客户端 `1.2.0`）按 D-UC-14 未改，发版时按 `RELEASING.md` 走。
- D-UC-11「闭包描述补充」指出 `RELEASING.md` 逐字保留的闭包清单按 `EngineGuiWinUI.csproj:79-85` 实际还含 `engine/cli/package.json` 且 `engine/gui` 只拷 `server.js` 与 `lib/**`；设计明确定案文字不动，本步未扩写该清单。

## 4. 附：本步改动行号一览

| 文件 | 改/新增位置 |
|------|-------------|
| `RELEASING.md` | `:7`、`:18`、`:24-25`、`:53-54`、`:69`、`:70-76`（仅重编号）、`:82`、`:83-89`（仅重编号）、`:104` |
| `README.md` | `:31`、`:61` |
| `engine/manual/04-workbench.md` | `:9`、`:20`、`:59-67`（新增节）、`:71-72` |
| `engine/manual/08-maintenance.md` | `:12`、`:32`、`:42`、`:90-91`、`:102` |
| `engine/design/engine-gui-update-check/13-impl-docs.md` | 新增（本记录） |
