# Gate 2 修复记录（第 4 轮）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 4 轮复核（`02-gate2-recheck-3.md`，判定 WARN）的修复记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`good-stack`、`victim`、`sm-*`、`react-vite-web` 等夹具名）、版本号（`0.1.0`、`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是中性示例或占位说明，只用于指称设计/复核里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（本地栈库恢复/元数据路径安全 · CLI 文档测试数同步） |
| 触发 | `02-gate2-recheck-3.md`（Gate 2 第 4 轮判定 **WARN**：本轮 W-1） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-7、D-SM-8.4、D-SM-17） |
| 修复日期 | 2026-12-26 |
| 改动范围 | `engine/cli/lib/stack-store.js`、`engine/cli/test/stack-store.test.js`、`engine/cli/README.md`、`engine/gui/README.md`、本记录 |
| 纪律 | 引擎仓未做任何 git 写操作（不 commit/push/tag/stash）；未改 `engine/INDEX.md` 与既有设计/报告；栈仓 `D:/Project/ai-project-engine-stacks` 本轮未改动（无需重跑其校验或 commit/push） |
| 观察项 | `02-gate2-recheck-3.md` §10 的 I-1~I-8 为不阻断观察项（历史记录/本地 gitignored pack 构建产物/`E-STK-5`/remove 崩溃窗口/表口径差/白名单计数/历史行/INDEX 归属），不属 WARN/FAIL，本轮均未改动 |

## 0. 结论

本轮唯一 WARN 已修复：

| 编号 | 问题 | 根因 | 修复 | 自验 |
|------|------|------|------|------|
| W-1 | `stack-store.js` 恢复/元数据路径未做栈名与备份名白名单校验：特制 `.staging/new-...json`（`name/oldDir` 为 `..`）可让 `recoverLibrary` 递归删除栈库父目录；`installed.json` 键名与 `old-*` 目录名同样未校验 | 恢复/元数据入口信任本地 `.staging` 文件名与 `installed.json` 键；`findOldBackup` 只用 `path.basename` 判单段（`..` 通过） | `validateInstalledShape` 校验 `stacks` 键名；`recoverLibrary` 拒绝非 `STACK_NAME_RE` 标记名（warning 跳过）；`findOldBackup` 严格匹配 `^old-<name>-\d{8}T\d{9}Z$`；孤儿备份扫描用 `oldBackupOwner` 白名单；`commitStaged`/`upsertInstalledEntry`/`removeInstalledFromDisk` 入口拒绝非法栈名；新增 `恢复⑪` 回归用例；同步两处 README CLI 测试数 165→166 | CLI 全量 `166/166` 通过（新回归用例通过）；GUI 全量 `92/92` 通过；`git diff --check` 无空白错误；旧 `165 例` 文档残留 0（除历史设计记录） |

## 1. 本轮 W-1 — 恢复/元数据路径栈名与备份名白名单校验

### 根因

`02-gate2-recheck-3.md` §10 W-1（复现结论引自该报告，本次修复在其基础上补齐防御与回归）：

- `engine/cli/lib/stack-store.js` 原 `recoverLibrary`（修复前 `:366-374`）用 `/^new-.+\.json$/` 从 `.staging` 取标记名并 `slice(4, -5)`，`name` 未做 `STACK_NAME_RE` 校验；`T = path.join(root, name)` 在 `name === '..'` 时指向栈库父目录；「标记未提交 + 备份存在」分支会 `fs.rmSync(T, { recursive: true, force: true })`，导致父目录被递归删除。
- 原 `findOldBackup`（修复前 `:315-319`）只判 `oldDir` 为单段名（`path.basename('..') === '..'` 成立），可把 `..` 当备份目录返回。
- 同源：`validateInstalledShape`（修复前 `:147-152`）只校验 `stacks` 为对象、不校验键名；`updateFromMarket` 全量分支遍历 `installed.stacks` 键传给 `commitStaged`（`path.join(root, name)` / rename）；`old-*` 孤儿备份扫描（修复前 `:472`/`:497`）也从目录名取 `name` 未校验。

定位：属本地可写前提下的防御纵深缺口（远程 index/下载路径已有 `STACK_NAME_RE` 与 `isSafeStackRel` 校验），不改变协议语义。

### 改动

- `engine/cli/lib/stack-store.js:148-156`：`validateInstalledShape` 增加遍历 `Object.keys(data.stacks)`，任一键不满足 `STACK_NAME_RE` 返回 `stacks bad name: <key>` → `readInstalledRaw` 判损坏（tolerant 降级带 `metaError`、strict 抛 `E-STK-8`），从而阻断 `updateFromMarket` 全量分支与 `removeInstalledFromDisk` 经篡改键名越界。
- `engine/cli/lib/stack-store.js:385-389`：`recoverLibrary` 标记循环开头校验 `STACK_NAME_RE.test(name)`，不合法记 `warn(name, 'ignored marker with invalid stack name: ...')` 并跳过（不做任何路径拼接/删除，标记保留待人工处理）。
- `engine/cli/lib/stack-store.js:318-341`：`findOldBackup` 先校验 `STACK_NAME_RE.test(name)`，`oldDir` 必须匹配 `^old-<escapeRe(name)>-\d{8}T\d{9}Z$`（拒绝 `..`/其他段名）；新增 `oldBackupOwner(dirName)` 统一把 `old-<name>-<timestamp>` 目录名解析为合法栈名（不合法返回 null）。
- `engine/cli/lib/stack-store.js:487-488`、`:511-512`：两处孤儿备份扫描改用 `oldBackupOwner(ent.name)`，非法目录名忽略（不参与 `path.join(root, name)` 还原）。
- `engine/cli/lib/stack-store.js:591-596`：`commitStaged` 入口校验 `name`，非法抛 `E-STK-4`（`cli.stack.badNamePattern`），在任何 `path.join(root, name)`/rename/rm 之前拒绝（覆盖 `updateFromMarket` 全量分支与直接调用）。
- `engine/cli/lib/stack-store.js:670-676`、`:681-687`：`upsertInstalledEntry` / `removeInstalledFromDisk` 入口同样校验 `name`，非法抛 `E-STK-4`，防止误删父目录。
- `engine/cli/test/stack-store.test.js:406`：新增用例 `恢复⑪ 非法栈名/备份名防御：.staging 标记与 old-* 目录、installed.json 键名、commitStaged/removeInstalledFromDisk 均按 STACK_NAME_RE 拒绝，不触碰栈库父目录`，覆盖：
  1. 临时库 `base/lib` + 父级 `base/sentinel.txt` + 合法栈 `good-stack`；放 `new-...json`（`name:'..'`、`oldDir:'..'`）→ `recoverLibrary` 记 warning、无 `remove-new-target`/`restore-old`、父目录/哨兵/栈库/`good-stack` 均保留、非法标记不被清理；
  2. 合法栈名 `victim` + `oldDir:'..'` → 不把 `..` 当备份，目标 `victim` 保留、标记移除并告警、不删父目录；
  3. 非法孤儿备份目录 `old-..-20261226T000000000Z` 被忽略；
  4. `installed.json` 键名为 `..` → `readInstalledRaw` 判损坏（`stacks bad name`）、`scanLibrary` 带 `metaError`、`readInstalledStrict` 抛 `E-STK-8`；
  5. `commitStaged`/`removeInstalledFromDisk`/`upsertInstalledEntry` 传 `name:'..'` 抛 `E-STK-4`，父目录/哨兵/合法栈与暂存目录均未被触碰。
- 文档同步（DR-03）：新增 1 个测试块后 CLI 实跑为 166 例，同步 `engine/cli/README.md:110` 与 `engine/gui/README.md:82` 的 `165 例` → `166 例`（其余逐字不变）。

### 自验

- `cd engine/cli && node --test` → `1..166 / # tests 166 / # pass 166 / # fail 0`（`duration_ms 7009.8143`），exit 0（含新增 `恢复⑪`）。
- `cd engine/cli && node --test test/stack-store.test.js` → `1..19 / # tests 19 / # pass 19 / # fail 0`，exit 0（含 `ok 15 - 恢复⑪ ...`）。
- `cd engine/gui && node --test` → `1..92 / # tests 92 / # pass 92 / # fail 0`（`duration_ms 3076.8645`），exit 0（GUI 复用同一 store 模块）。
- `git diff --check -- engine/cli/lib/stack-store.js engine/cli/test/stack-store.test.js engine/cli/README.md engine/gui/README.md` → exit 0，无空白错误。
- `grep -rn "165 例\|165例" --include="*.md" . --exclude-dir=node_modules --exclude-dir=.git --exclude-dir=design` → 0 命中（历史设计记录除外未改）。

## 2. 本轮其他门禁复跑（均本会话实跑）

| # | 命令 | 结果 |
|---|------|------|
| 1 | `cd engine/cli && node --test` | `# tests 166 / # pass 166 / # fail 0`，exit 0 |
| 2 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`，exit 0 |

未在本轮实跑（如实记录）：`node engine/gui-winui/tools/check-res-keys.mjs`、`dotnet build engine/gui-winui -c Release`、`dotnet restore --locked-mode`、`smoke.ps1`、整包 `smoke-ui.ps1`、栈仓校验与远端检查。原因：本轮仅改 CLI 本地栈库 JS 校验逻辑、CLI 测试与两处 README 测试数，不触及 WinUI 串表/构建/运行路径与栈仓；`02-gate2-recheck-3.md` §11 亦明确「无需重跑 `check-res-keys`/`dotnet build`/`smoke*.ps1`」。上述门禁在第 4 轮复核（`02-gate2-recheck-3.md` §7.1）已全部实跑通过，本轮未冒充重跑。

## 3. 改动文件清单

- `engine/cli/lib/stack-store.js`（W-1：`validateInstalledShape` 键名校验、`recoverLibrary` 标记名校验、`findOldBackup`/`oldBackupOwner` 备份名白名单、`commitStaged`/`upsertInstalledEntry`/`removeInstalledFromDisk` 入口守卫）
- `engine/cli/test/stack-store.test.js`（W-1：新增 `恢复⑪` 回归用例）
- `engine/cli/README.md`、`engine/gui/README.md`（CLI 测试数 165 → 166）
- `engine/design/engine-stack-market/02-gate2-fix-4.md`（本记录）
