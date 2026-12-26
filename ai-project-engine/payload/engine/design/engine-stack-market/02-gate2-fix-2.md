# Gate 2 修复记录（第 2 轮）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 2 轮复核（`02-gate2-recheck-1.md`，判定 WARN）的修复记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`react-vite-web`、`node-nestjs-mongo`、`vue3-engine` 等夹具名）、版本号（`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是中性示例或占位说明，只用于指称设计/复核里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（CLI 文档 / 代码注释措辞） |
| 触发 | `02-gate2-recheck-1.md`（Gate 2 第 2 轮判定 **WARN**：本轮 W-1、W-2） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-5、D-SM-6、D-SM-16、D-SM-17） |
| 修复日期 | 2026-12-26 |
| 改动范围 | `engine/cli/README.md`、`engine/gui/README.md`、`engine/gui/test/improvements.test.js`、`engine/gui-winui/tools/smoke-ui/Program.cs`、本记录 |
| 纪律 | 引擎仓未做任何 git 写操作（不 commit/push/tag/stash）；未改 `engine/INDEX.md` 与既有设计/报告；栈仓 `D:/Project/ai-project-engine-stacks` 本轮未改动（无需重跑其校验或 commit/push） |
| 观察项 | `02-gate2-recheck-1.md` §10 的 I-1~I-5 为不阻断观察项，不属 WARN/FAIL：I-1 为历史记录（按设计 I-6 不改）；I-2~I-4 已在实施记录登记；I-5 为本地 gitignored 构建产物带出旧 `profiles/`（非跟踪内容、非本交付引入，`copy-tree.js` 按 D-SM-6 保持不变），本轮均未改动 |

## 0. 结论

本轮 2 条 WARN 全部修复：

| 编号 | 问题 | 根因 | 修复 | 自验 |
|------|------|------|------|------|
| W-1 | `engine/cli/README.md:110` 与 `engine/gui/README.md:82` 仍写 CLI「164 例」 | 第 1 轮 W-1 在 `engine/cli/test/stack.test.js:303` 新增 1 个测试块后实跑为 165 例，两处 README 未同步 | 两处 `164 例` → `165 例` | CLI 全量实跑 `165/165`；grep 确认全仓文档（除设计记录外）无「164 例」残留 |
| W-2 | 4 处代码注释仍写「随发栈」 | 第 1 轮 I-1 遗留的过期措辞（引擎仓已无 `profiles/` 随发栈，夹具栈在隔离 home 本地栈库） | 4 处改为「本地栈库夹具栈」口径；保留 `improvements.test.js:4` 的 📎 全文级参考实现声明 | grep 确认代码/用户文档无「随发栈」残留（仅剩 I-1 历史记录）；`improvements.test.js` 随 GUI 全量 92/92 通过；C-09 文件级声明正则仍匹配（`core.js:826`） |

## 1. 本轮 W-1 — 两处 README 的 CLI 测试数量停留在 164

### 根因

`02-gate2-recheck-1.md` §10 W-1：第 1 轮修复新增的别名用例让 `cd engine/cli && node --test` 从 164 例变为 **165 例**（`# tests 165 / # pass 165 / # fail 0`；HEAD 基线 119 → 测试块 163，另 `helper.js`/`isolate-home.js` 各计 1 条 = 165），但两处 README 的命令示例仍写「164 例」。

### 改动

- `engine/cli/README.md:110`：`cd engine/cli && npm test    # node --test，164 例（doctor/check/use/pack/stack/stack-store/stack-market/pipeline-generic 等）` → `165 例`（其余逐字不变）。
- `engine/gui/README.md:82`：`cd engine/cli && node --test  # 164 例（core 契约：doctor/check/组合激活/门禁 + stack/stack-store/stack-market/pipeline-generic）` → `165 例`（其余逐字不变）。

### 自验

- `cd engine/cli && node --test` → `# tests 165 / # pass 165 / # fail 0`（`duration_ms 7541.9563`），exit 0。
- `grep -rn "164 例\|164例\|# tests 164\|164 tests" --include="*.md" --include="*.json" --include="*.yml" . --exclude-dir=node_modules --exclude-dir=.git --exclude-dir=design --exclude-dir=dist --exclude-dir=bin --exclude-dir=obj` → 0 命中。
- `grep -n "165 例" engine/cli/README.md engine/gui/README.md` → `engine/cli/README.md:110`、`engine/gui/README.md:82`。

## 2. 本轮 W-2 — 4 处代码注释仍写「随发栈」

### 根因

去内置后技术栈来自独立栈仓 + 本地用户栈库（D-SM-1/D-SM-5/D-SM-7），引擎仓不再有 `profiles/` 随发栈；以下 4 处注释/诊断文案沿用旧措辞（第 1 轮 I-1 遗留，不影响断言/运行）：

- `engine/gui/test/improvements.test.js:4`（「断言中的栈名为引擎仓现存随发栈的实名依赖」）
- `engine/gui-winui/tools/smoke-ui/Program.cs:2415`（「业务档案 + 四个随发栈」）
- `engine/gui-winui/tools/smoke-ui/Program.cs:3089`（诊断串「四个随发栈都在 depends 里」）
- `engine/gui-winui/tools/smoke-ui/Program.cs:9491`（「随发栈标题是 profile.yaml 的中文数据」）

### 改动

- `engine/gui/test/improvements.test.js:4` → `// 📎 全文级参考实现声明（react-vite-web 栈实名）：断言中的栈名为本地栈库夹具栈的实名依赖（测试对象本身，由隔离家目录 .ai-project-engine/stacks 播种），按 C-09 文件级声明约定放行。`（保留文件级 📎 声明，`📎 … 全文级 … 参考实现` 仍匹配 `engine/cli/lib/core.js:826` 的 `DOC_LEVEL_DECL`）。
- `engine/gui-winui/tools/smoke-ui/Program.cs:2415` → `本地栈库夹具栈 node-nestjs-mongo`（与 `CreateF2()` `:2443` 实际 `stacks = new[] { "node-nestjs-mongo" }` 及 `SeedHomeStacks()` `:15303` 播种口径一致）。
- `engine/gui-winui/tools/smoke-ui/Program.cs:3089` → 诊断串 `本地栈库夹具栈都在 depends 里`。
- `engine/gui-winui/tools/smoke-ui/Program.cs:9491` → `本地栈库夹具栈标题是 profile.yaml 的中文数据`。

### 自验

- `grep -rn "随发栈\|随发技术栈" --include="*.js" --include="*.cs" --include="*.md" --include="*.yml" --include="*.json" . --exclude-dir=node_modules --exclude-dir=.git --exclude-dir=design --exclude-dir=bin --exclude-dir=obj` → 仅剩 I-1 历史记录（`engine/02-profile-spec.md:307,310`、`engine/INDEX.md:20,134`、`website/content/reference/profile-spec.md:307,310` 及其同步副本），无代码注释/用户文档残留。
- `cd engine/gui && node --test` → `# tests 92 / # pass 92 / # fail 0`（含 `improvements.test.js`），exit 0。
- `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` → `已成功生成。 0 个警告 0 个错误`。

## 3. 本轮其他门禁复跑（均本会话实跑）

| # | 命令 | 结果 |
|---|------|------|
| 1 | `cd engine/cli && node --test` | `# tests 165 / # pass 165 / # fail 0`，exit 0 |
| 2 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`，exit 0 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过`，exit 0 |
| 4 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` | `已成功生成。 0 个警告 0 个错误`，exit 0 |

未在本轮实跑（如实记录）：整包 `smoke-ui.ps1`、`smoke.ps1`、`dotnet build engine/gui-winui -c Release`、栈仓校验与远端检查。原因：本轮仅改两处 README 数字与 4 处注释（其中 1 处在测试文件的注释行、3 处在冒烟驱动的注释/诊断串），未触及 WinUI 应用运行时/发布闭包/栈仓；`02-gate2-recheck-1.md` §11 亦明确「无需重跑整包 `smoke-ui`」。上述门禁已于第 1 轮与第 2 轮复核实跑通过，本轮未冒充重跑。

## 4. 改动文件清单

- `engine/cli/README.md`（W-1：`164 例` → `165 例`）
- `engine/gui/README.md`（W-1：`164 例` → `165 例`）
- `engine/gui/test/improvements.test.js`（W-2：📎 声明中的栈来源措辞，保留文件级声明）
- `engine/gui-winui/tools/smoke-ui/Program.cs`（W-2：3 处注释/诊断串措辞）
- `engine/design/engine-stack-market/02-gate2-fix-2.md`（本记录）
