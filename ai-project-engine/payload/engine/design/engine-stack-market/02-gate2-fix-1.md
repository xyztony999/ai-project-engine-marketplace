# Gate 2 修复记录（第 1 轮）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 1 轮 WARN 修复记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`sm-new`、`sm-missing-proj`、`alias-*` 等夹具名）、版本号（`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是中性示例或占位说明，只用于指称断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（独立技术栈仓库 · 本地用户栈库 · 技术栈广场 · CLI/文档/WinUI 冒烟） |
| 触发 | `02-gate2-report.md`（Gate 2 第 1 轮判定 **WARN**：W-1~W-3） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-10.1、D-SM-16、D-SM-17） |
| 修复日期 | 2026-12-26 |
| 改动范围 | `engine/cli/bin/engine-cli.js`、`engine/cli/test/stack.test.js`、`.github/ISSUE_TEMPLATE/bug_report.yml`、`engine/gui-winui/tools/smoke-ui/Program.cs`、本记录 |
| 纪律 | 引擎仓未做任何 git 写操作（不 commit/push/tag/stash）；未改 `engine/INDEX.md` 与既有设计/报告；栈仓 `D:/Project/ai-project-engine-stacks` 本轮未改动（无需重跑其校验或 commit/push） |
| 观察项 | `02-gate2-report.md` §9 的 I-1~I-5 为不阻断观察项，不属于 WARN/FAIL，本轮未改（避免扩面） |

## 0. 结论

3 条 WARN 全部修复并自验：

| 编号 | 问题 | 根因 | 修复 | 自验 |
|------|------|------|------|------|
| W-1 | CLI `stack delete` / `stack uninstall` 别名被拒为未知动词 | 动词归一成 `verb` 后，`known` 校验仍用原始 `rawVerb` | `engine-cli.js:365` 改用归一后的 `verb` 校验；`stack.test.js:303` 新增别名用例 | CLI 全量 `165/165` 通过；手工实跑 `stack delete/uninstall foo --yes --json` 返回 E-STK-7（不再 E-STK-USAGE） |
| W-2 | `.github/ISSUE_TEMPLATE/bug_report.yml:20` 仍列「随发技术栈（profiles/）」 | DR-03 文档同步遗漏该模板选项 | 该行改为「技术栈（本地栈库 / 技术栈广场）」 | `.github` 内已无「随发技术栈/随发栈」；其余文档 grep 无残留 |
| W-3 | `smoke-ui.ps1` 整包 SM-12 瞬态失败（驱动侧 UIA `Name` 单拍读不到） | 面板 `WaitFor` 返回后立即读 `SafeName`，未像同段 `cardChip` 那样 `WaitUntil` 重试 | 新增 `NameIs`（`Program.cs:2031`），SM-12 三处（`:14700/14710/14721`）与同根因的 SM-15 两处（`:14940/14950`）改为 `WaitUntil` 等期望文案读出再断言 | 整包 `smoke-ui.ps1` 实跑 exit 0，`330 [ok] / 0 [FAIL]`，SM 16/16（48s） |

## 1. W-1 — `stack delete` / `stack uninstall` 别名失效

### 根因

`engine/cli/bin/engine-cli.js:361-365`（修复前）：

```js
const rawVerb = args.name;
const verbAlias = { delete: 'remove', uninstall: 'remove' };
const verb = verbAlias[rawVerb] || rawVerb;
const known = ['list', 'search', 'install', 'update', 'remove', 'forget', 'scaffold', 'adopt'];
if (!rawVerb || !known.includes(rawVerb)) { /* E-STK-USAGE exit 3 */ }
```

别名已把 `verb` 归一为 `remove`，但合法性检查拿 `rawVerb` 与不含 `delete`/`uninstall` 的 `known` 比较，两个别名在进入分发前就被拒绝为 `E-STK-USAGE`（与 D-SM-10.1 命令表、`zh-CN.js:6` / `en.js:6` 的 `cli.stack.usage`、`engine/cli/README.md:39` 冲突）。

### 改动

- `engine/cli/bin/engine-cli.js:365`：`if (!rawVerb || !known.includes(rawVerb))` → `if (!verb || !known.includes(verb))`。归一后的 `verb` 继续沿用既有 `remove` 分发与 `renderStackReport(..., verb, ...)` / `emitStackError(..., verb, ...)`，语义与 `remove` 完全一致。
- `engine/cli/test/stack.test.js:303`：新增 `stack delete / uninstall 别名：等同 remove（缺 --yes E-STK-15；成功真删；关联拒绝 E-STK-13）` 用例，覆盖：
  - `delete` 缺 `--yes` → exit 3 / `E-STK-15`（local 文案含「不可恢复」，目录仍在）；
  - `uninstall` 缺 `--yes` → exit 3 / `E-STK-15`（official 文案）；
  - `delete --yes` → exit 0 / `status:"removed"` / `source:"local"` / `reinstallable:false` / 目录与 `installed.json` 条目消失；
  - `uninstall --yes`（文本输出）→ exit 0 / stdout 含「已删除 alias-un」/ 目录消失；
  - `delete --yes` 被项目 `ACTIVE_STACKS` 引用 → exit 2 / `status:"refused"` / `code:"E-STK-13"` / 目录仍在；解除关联后 `uninstall --yes` → exit 0 / `removed`。

### 自验

- `cd engine/cli && node --test` → `# tests 165 / # pass 165 / # fail 0`（原 164 + 新增 1 个 test 块），exit 0。
- 手工实跑（隔离临时 `APE_STACKS_DIR`）：
  - `node engine/cli/bin/engine-cli.js stack delete foo --yes --json` → `{"ok":false,"error":{"code":"E-STK-7","message":"本地栈库没有这个技术栈：foo（...）"}}`，exit 3（已进入 remove 分发，不再 `E-STK-USAGE`）。
  - `node engine/cli/bin/engine-cli.js stack uninstall foo --yes --json` → 同上 `E-STK-7`，exit 3。

## 2. W-2 — issue 模板残留「随发技术栈（profiles/）」

### 根因

`engine-stack-market` 已删除引擎仓 `profiles/`（D-SM-5/D-SM-6），但 `.github/ISSUE_TEMPLATE/bug_report.yml:20` 的 `component` 下拉仍保留 `- 随发技术栈（profiles/）`；D-SM-16 的 DR-03 文档清单未列出该模板，实施时遗漏。

### 改动

- `.github/ISSUE_TEMPLATE/bug_report.yml:20`：`- 随发技术栈（profiles/）` → `- 技术栈（本地栈库 / 技术栈广场）`（与手册/README 的「本地用户栈库」「技术栈广场」口径一致）。

### 自验

- `grep -rn "随发技术栈\|profiles/）" .github README.md README.en.md engine/manual engine/cli/README.md engine/gui/README.md engine/gui-winui/README.md website/content` → 无输出（0 命中）。
- `git diff -- .github/ISSUE_TEMPLATE/bug_report.yml` → 仅第 20 行一处改动。

## 3. W-3 — `smoke-ui.ps1` 整包 SM-12 驱动侧 UIA 瞬态竞态

### 根因

Gate 2 第 1 轮报告 §6.4 第 1 次整包中，SM-12 的 `DetailMissingStacksPanel` 与 `ActivateMissingRow` 已在树上、文本正确，但紧随 `WaitFor(FindId(...))` 之后直接读取按钮/链接的 `SafeName` 时 UIA 单拍抛异常，`SafeName`（`Program.cs:1487-1490`）返回占位串 `<Name 属性不支持>`。原因是驱动在面板上屏后没有等待按钮/链接的 UIA `Name` 可读，而同段 `cardChip`（`Program.cs:14685-14690`）与 SM-15 栈页按钮（`Program.cs:14967`）已有 `WaitUntil` 等待。同一模式在 SM-15 的详情/激活区缺栈断言中也存在（同样紧跟面板 `WaitFor` 读取），属同一根因。

### 改动

- `engine/gui-winui/tools/smoke-ui/Program.cs:2030-2031`：新增辅助 `NameIs(string id, string expected) => Name(id) == expected`（元素未实体化或 `SafeName` 读到占位串时返回 false，供 `WaitUntil` 重试）。
- SM-12（`Program.cs:14692-14737`）：
  - `detailPanelOk`（`:14700-14703`）：`WaitUntil` 等 `DetailMissingStacksText` 文本、`DetailMissingInstallBtn` 名、`DetailMissingMarketLink` 名都读出期望值（最多 10s），断言改判 `detailPanelOk`；
  - `actRowOk`（`:14710-14712`）：`WaitUntil` 等 `ActivateMissingText` 与 `ActivateMissingInstallBtn` 名；
  - `stacksPanelOk`（`:14721-14724`）：`WaitUntil` 等 `StacksMissingTitle`、`StacksMissingRowText` 含期望行、首个 `StacksMissingInstallBtn` 名；
  - 失败诊断仍就地重读实际值（`panelText`/`installBtn`/`marketLink`/`actText`/`actBtn`/`stacksRowTexts`/`stacksBtn`），断言语义不变。
- SM-15（`Program.cs:14938-14953`）同根因加固：详情面板三处（文本/安装按钮/广场链接）与激活区两处（文本/安装按钮）改为 `WaitUntil` 等 en 文案读出期望值后再取值；既有栈页按钮 `stacksBtnReadyEn` 等待保留。

### 自验

- `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` → `已成功生成。 0 个警告 0 个错误`。
- 整包 `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` → **exit 0**；日志统计 `330 [ok]` / `0 [FAIL]`；`SM 段结束：过 16，败 0，用时 48s`；包含 `[ok] [SM-12]` 与 `[ok] [SM-15]`，与 `12-impl-winui.md` §2 #10 的 330/0、SM 16/16 一致。

## 4. 本轮其他门禁复跑（均本会话实跑）

| # | 命令 | 结果 |
|---|------|------|
| 1 | `cd engine/cli && node --test` | `# tests 165 / # pass 165 / # fail 0`，exit 0 |
| 2 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`，exit 0 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过`，exit 0 |
| 4 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | `已成功生成。 0 个警告 0 个错误`，exit 0 |
| 5 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | exit 0；含 `[ok] 发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）` 与 `[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）` |
| 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（整包 1 次） | exit 0；330 `[ok]` / 0 `[FAIL]`；SM 16/16（48s） |
| 7 | 手工 CLI 别名调用（隔离临时 `APE_STACKS_DIR`） | `stack delete foo --yes --json` 与 `stack uninstall foo --yes --json` 均返回 `E-STK-7` exit 3（不再 `E-STK-USAGE`） |

未在本轮实跑/未改动：栈仓校验与远端（本轮未触碰栈仓，无需重跑）；真实网络手动验收、`--p5only` 等未验证项仍按 `02-gate2-report.md` §8 与各实施记录如实登记，未冒充已验证。

## 5. 改动文件清单

- `engine/cli/bin/engine-cli.js`（W-1：`verb` 校验）
- `engine/cli/test/stack.test.js`（W-1：新增 `delete`/`uninstall` 别名用例）
- `.github/ISSUE_TEMPLATE/bug_report.yml`（W-2：选项文案）
- `engine/gui-winui/tools/smoke-ui/Program.cs`（W-3：`NameIs` + SM-12/SM-15 `WaitUntil`）
- `engine/design/engine-stack-market/02-gate2-fix-1.md`（本记录）
