# Gate 2 修复记录（第 3 轮）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 3 轮复核（`02-gate2-recheck-2.md`，判定 WARN）的修复记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`react-vite-web`、`node-nestjs-mongo`、`vue3-engine` 等夹具名）、版本号（`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是中性示例或占位说明，只用于指称设计/复核里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（DSH 技能意图路由摘要 / CLI 测试） |
| 触发 | `02-gate2-recheck-2.md`（Gate 2 第 3 轮判定 **WARN**：本轮 W-1） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-10.1/D-SM-10.4/D-SM-16 DR-03） |
| 修复日期 | 2026-12-26 |
| 改动范围 | `engine/cli/lib/dsh-skill.js`、`engine/cli/test/pack.test.js`、本记录 |
| 纪律 | 引擎仓未做任何 git 写操作（不 commit/push/tag/stash）；未改 `engine/INDEX.md` 与既有设计/报告；栈仓 `D:/Project/ai-project-engine-stacks` 本轮未改动（无需重跑其校验或 commit/push） |
| 观察项 | `02-gate2-recheck-2.md` §10 的 I-1~I-8 为不阻断观察项，不属 WARN/FAIL（历史记录/本地 gitignored 构建产物/`E-STK-5`/remove 崩溃窗口/表口径差/白名单计数/历史行/`engine/INDEX.md` 归属），本轮均未改动 |

## 0. 结论

本轮唯一 WARN 已修复：

| 编号 | 问题 | 根因 | 修复 | 自验 |
|------|------|------|------|------|
| W-1 | `engine/cli/lib/dsh-skill.js:56` 的 DSH 技能意图路由行仍写旧栈动词摘要 `技术栈管理（list/create/adopt/edit/forget）` | D-SM-10 七动词落地时只改了 `commands/stack.md`、usage 与 README，漏改该生成模板的摘要行；`forget` 已降为弃用别名，且漏掉 `search/install/update/remove` | `dsh-skill.js:56` 改为 `技术栈管理（list/search/install/update/remove/scaffold/adopt；remove 别名 delete/uninstall，forget 为弃用别名）`；`pack.test.js:214-217` 补断言锁住路由行摘要、禁止旧摘要回归 | CLI 全量 `165/165` 通过（`# tests 165 / # pass 165 / # fail 0`）；旧摘要仅剩 `engine/INDEX.md:71` 主会话历史登记（不改）与新测试的禁止性断言 |

## 1. 本轮 W-1 — DSH 技能意图路由行仍是旧栈动词摘要

### 根因

`engine/cli/lib/dsh-skill.js` 的 `SKILL_BODY`（`:31` 起）会被 `buildDshSkill` 写入市场根 `skills/ai-project-engine/SKILL.md`（`:87` 附近写盘），是 DSH 插件会话的意图路由表。第 1 轮实现把同一文件执行纪律 `:61` 改成了本地栈库与 `engine-cli stack install` 口径，但 `:56` 的路由摘要行仍是旧五动词 `技术栈管理（list/create/adopt/edit/forget）`：把弃用别名 `forget` 当主动词，且漏掉 D-SM-10.1 的 `search/install/update/remove`（也未体现 `remove` 别名 `delete`/`uninstall`），与 `.claude/commands/stack.md:10-19`、`engine/cli/README.md:39`、`zh-CN.js:6`/`en.js:6` 的七动词口径不一致。D-SM-16 DR-03 把 `dsh-skill.js` 列为同步文件。

### 改动

- `engine/cli/lib/dsh-skill.js:56`：

  改前：`| 技术栈管理（list/create/adopt/edit/forget） | \`references/commands/stack.md\` |`

  改后：`| 技术栈管理（list/search/install/update/remove/scaffold/adopt；remove 别名 delete/uninstall，forget 为弃用别名） | \`references/commands/stack.md\` |`

  摘要改为 D-SM-10.1 七动词 `list/search/install/update/remove/scaffold/adopt`，并标注 `remove` 别名 `delete`/`uninstall`、`forget` 为弃用别名（与会话命令 `/stack create`/`edit` 不冲突：二者由 `stack.md` 承接，仍在同一路由目标文件里）。
- `engine/cli/test/pack.test.js:214-217`：在既有 DSH 自包含技能断言段（读取生成的 `skills/<name>/SKILL.md`，原 `:211`）新增两条断言：
  - `dshSkill.includes('list/search/install/update/remove/scaffold/adopt') && dshSkill.includes('forget 为弃用别名')`；
  - `!dshSkill.includes('list/create/adopt/edit/forget')`（旧摘要不得回归）。

### 自验

- `cd engine/cli && node --test` → `# tests 165 / # pass 165 / # fail 0`（`duration_ms 7741.7059`），exit 0；测试块数不变（断言加在既有 `pack.test.js` 用例内），两处 README 的「165 例」仍准确。
- `grep -rn "list/create/adopt/edit/forget" --include="*.js" --include="*.md" --include="*.json" . --exclude-dir=node_modules --exclude-dir=.git --exclude-dir=design --exclude-dir=bin --exclude-dir=obj` → 仅剩 `engine/INDEX.md:71`（主会话历史登记，按纪律不改）与 `engine/cli/test/pack.test.js:217`（新加的禁止性断言）。
- 实读 `engine/cli/lib/dsh-skill.js:56` 改后行与 `pack.test.js:211-217` 一致（生成 SKILL.md 的路由行由该常量模板直接拼出）。

## 2. 本轮其他门禁复跑（均本会话实跑）

| # | 命令 | 结果 |
|---|------|------|
| 1 | `cd engine/cli && node --test` | `# tests 165 / # pass 165 / # fail 0`，exit 0 |

未在本轮实跑（如实记录）：`cd engine/gui && node --test`、`node engine/gui-winui/tools/check-res-keys.mjs`、`dotnet build`、`smoke.ps1`、整包 `smoke-ui.ps1`、栈仓校验与远端检查。原因：本轮仅改一处 CLI 生成文本常量与一处 CLI 测试断言，不触及 WinUI 串表/构建/运行路径与栈仓；`02-gate2-recheck-2.md` §11 亦明确「无需重跑 `smoke-ui`」。上述门禁在第 3 轮复核（`02-gate2-recheck-2.md` §7.1）已全部实跑通过，本轮未冒充重跑。

## 3. 改动文件清单

- `engine/cli/lib/dsh-skill.js`（W-1：`:56` 路由摘要改七动词 + 别名说明）
- `engine/cli/test/pack.test.js`（W-1：DSH 技能摘要断言）
- `engine/design/engine-stack-market/02-gate2-fix-3.md`（本记录）
