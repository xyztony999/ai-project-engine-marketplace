# Gate 2 复核记录（第 5 轮 / recheck-4）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 5 轮终审复核记录（针对第 4 轮 WARN 的修复 `02-gate2-fix-4.md` + 全量回归复核）。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`good-stack`、`victim`、`sm-*`、`react-vite-web`、`node-nestjs-mongo` 等夹具名）、版本号（`0.1.0`、`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是中性示例或占位说明，只用于指称设计/复核里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（独立技术栈仓库 · 本地用户栈库 · 技术栈广场 · CLI/API/WinUI/文档） |
| 复核轮次 | Gate 2 第 5 轮终审（第 4 轮 W-1 修复复核 + 全量回归 + 设计落地/范围/串表/文档/栈仓/版本抽查） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-1~18、§2/§3/§7；本会话实读 §0.1~§0.5、D-SM-7/8、D-SM-11 表、D-SM-15 表、§7.7 与更新记录） |
| 前序记录 | Gate 1：`01-gate1-report.md` ~ `01-gate1-recheck-v4.md`；Gate 2：`02-gate2-report.md`、`02-gate2-recheck-1/2/3.md`、`02-gate2-fix-1/2/3/4.md` |
| 实施记录 | `10-impl-stack-repo.md`、`11-impl-backend.md`、`12-impl-winui.md`、`13-impl-docs.md`（目录无 `14-fix-*.md`） |
| 扫描路径 | `D:\Project\ai-project-engine`（工作区未提交改动；HEAD `7c22536`）＋ `D:\Project\ai-project-engine-stacks`（`main`，`a3c181b`） |
| 复核时间 | 2026-12-26 05:19~05:33（本机时间） |
| 执行方式 | 只读核对设计/代码/测试/文档/栈仓 + 本会话亲自实跑 6 项脚本门禁与栈仓 3 项校验；除写入本记录外未改任何受版本控制的文件，未做 git 写操作；冒烟日志与临时快照写 `E:\Temp\` |
| **判定** | **PASS**（0 项 CRITICAL；0 项 WARN；第 4 轮 W-1 确认已修复并复核通过；无新增阻断/建议项；8 条观察项沿用前轮，均不阻断） |

## 0. 结论先行

1. **第 4 轮 W-1 已修复并实读/实跑验证**（§1）：`engine/cli/lib/stack-store.js` 已在元数据、`.staging` 标记、`old-*` 备份目录与写/删入口全部按 `STACK_NAME_RE` 做白名单校验；`engine/cli/test/stack-store.test.js:406-468` 新增 `恢复⑪` 回归用例（5 个场景）；本会话实跑 CLI `166/166` 通过（含新用例）、GUI `92/92` 通过；两处 README 测试数已同步为 `166 例`（`engine/cli/README.md:110`、`engine/gui/README.md:82`）。
2. **6 项脚本门禁本会话全部亲自实跑通过**（§7.1）：CLI `node --test` 166/166 exit 0；GUI `node --test` 92/92 exit 0；`check-res-keys` 585 键/14 条 exit 0；`dotnet build -c Release` 0 警 0 错 exit 0；`smoke.ps1` exit 0；整包 `smoke-ui.ps1` exit 0（330 `[ok]` / 0 `[FAIL]`，SM 过 16 败 0，45s，`SMOKE_UI_EXIT:0`）。
3. **前 3 轮 W-1/W-2 修复点本会话实读仍在**（§2）：`delete`/`uninstall` 别名校验用归一后的 `verb`（`engine-cli.js:365`）、issue 模板已改「技术栈（本地栈库 / 技术栈广场）」（`bug_report.yml:20`）、`NameIs` 与 SM-12/SM-15 `WaitUntil` 仍在（`Program.cs:2031,14701-14703` 等）、4 处注释已改（`grep 随发栈` 0 命中）、`dsh-skill.js:56` 七动词摘要与 `pack.test.js:214-217` 断言仍在。
4. **栈仓本会话实跑校验与远端元数据核对通过**（§8）：`validate.test.mjs` 64/64；`validate.mjs` `15 个栈 · 96 个文件 · 447711 字节`；`build-index --check` 一致；15/15 `profile.yaml` 6 项元数据齐；`stacks/` 无隐藏文件/无 `.gitkeep`；105 跟踪文件；工作区干净、`main` = `a3c181b`；`gh repo view` → PUBLIC / MIT / main / 非 fork。
5. **设计落地、串表、文档、版本抽查通过**（§6/§9）：脚本复核 D-SM-15 表 **69 行 = 62 新 + 7 改，逐字 0 偏差**，7 个删除键均不存在，双语言各 585 键且 keyset 相等；D-SM-11 表 60 行 57 行逐字一致、3 行为既有格式/描述差异（I-5）；`ZH_NATIVE_ONLY` 135 条、`MarketRefresh` 不在白名单、`KEY_PREFIX` 含 `StackMarket`；版本 1.2612.3 五处同步且全仓无 `1.2612.2` 残留；`website/data/stacks.json` 与从栈仓 `index.json` 重新生成的结果逐字节相等（7775 字节）。
6. **范围与纪律干净**（§10）：引擎仓无新 commit/push/tag（HEAD 与 reflog 首条均 `7c22536`；tag 仅 `v1.2612.0~2` / `client-v1.2612.0~2`；无暂存/stash）；`git status --porcelain` 197 条 = 97 `D`（全为 `profiles/**`）+ 85 `M` + 15 `??` 路径；`engine/INDEX.md` 仅 +6 行 1 块登记条；`engine/design` 仅新增本批次目录；敏感模式扫描无真实命中；生产源码无栈专名/绝对项目路径/`profile ==` 型分支。
7. **未验证项如实登记、未被冒充**（§11）。**观察项 I-1~I-8 沿用前轮、均不阻断**（§12）。

## 1. 第 4 轮 W-1 修复复核（`02-gate2-fix-4.md` / `02-gate2-recheck-3.md` §10 W-1）

| 项 | 第 4 轮问题 | 本会话实读/实跑证据 | 判定 |
|----|-------------|----------------------|------|
| W-1 | `stack-store.js` 恢复/元数据路径未做栈名与备份名白名单校验：特制 `.staging/new-...json`（`name/oldDir:'..'`）可让 `recoverLibrary` 递归删除栈库父目录；`installed.json` 键名与 `old-*` 目录名未校验 | ① `engine/cli/lib/stack-store.js:152-154` `validateInstalledShape` 遍历 `stacks` 键，非法键返回 `stacks bad name: <key>`（`readInstalledRaw` 据此判损坏 `:167-168`）；② `:386-389` `recoverLibrary` 对 `.staging` 标记名做 `STACK_NAME_RE` 校验，非法记 `warn(... 'ignored marker with invalid stack name: ...')` 并 `continue`（不做路径拼接/删除）；③ `:318-334` `findOldBackup` 先校验 `name` 并只接受 `^old-<escapeRe(name)>-\d{8}T\d{9}Z$`（`:320`），`:337-341` `oldBackupOwner` 把 `old-<name>-<ts>` 解析为合法栈名（非法返回 null），孤儿备份两处扫描（`:485-492`、`:509-516`）均改用 `oldBackupOwner`；④ `:591-595` `commitStaged`、`:670-673` `upsertInstalledEntry`、`:681-684` `removeInstalledFromDisk` 入口校验 `name`，非法抛 `E-STK-4`（`cli.stack.badNamePattern`，zh/en 均存在 `lang/zh-CN.js:261`、`lang/en.js:261`）；⑤ `engine/cli/test/stack-store.test.js:406-468` 新增 `恢复⑪` 覆盖：非法标记 `..` 跳过并告警且父目录/哨兵/合法栈保留（②~③ 段）、合法栈 + `oldDir:'..'` 不把 `..` 当备份（② 段）、非法孤儿备份目录被忽略（③ 段）、`installed.json` 键 `..` 判损坏/strict 抛 `E-STK-8`（④ 段）、`commitStaged/removeInstalledFromDisk/upsertInstalledEntry` 传 `..` 抛 `E-STK-4` 且不触碰暂存目录（⑤ 段）；⑥ 两处 README 测试数 `165 例` → `166 例`（`engine/cli/README.md:110`、`engine/gui/README.md:82`，`git diff` 实读）；⑦ 本会话 `cd engine/cli && node --test` → `# tests 166 / # pass 166 / # fail 0`（`duration_ms 8090.1882`，exit 0）；`cd engine/gui && node --test` → `# tests 92 / # pass 92 / # fail 0`（`duration_ms 3838.6692`，exit 0）；`grep -rn "164 例\|165 例" --include="*.md" . --exclude-dir=...design` 0 命中 | PASS |

补充复核（修复是否引入新缺口）：`recoverLibrary` 中的路径拼接 `path.join(root, name)`/`path.join(staging, O)` 均只使用经 `STACK_NAME_RE` 校验的 `name` 与匹配严格正则的 `O`/`oldDir`；`oldBackupOwner` 贪婪组在 `old-react-vite-web-<ts>` 形态下还原完整栈名且拒绝 `..`；`validateInstalledShape` 还会拒绝 `__proto__` 等非 `[a-z][a-z0-9-]{1,31}` 键；测试 ⑤ 断言被拒绝的 `commitStaged` 不删/不移暂存目录。未发现新引入的越界删除或行为回归。

## 2. 前 3 轮 WARN 修复点复核（仍在）

| 轮次/编号 | 修复点 | 本会话实读/实跑证据 | 判定 |
|-----------|--------|----------------------|------|
| 第 1 轮 W-1 | `stack delete`/`uninstall` 别名失效 | `engine/cli/bin/engine-cli.js:361-365`：`verb = verbAlias[rawVerb] || rawVerb`，`if (!verb || !known.includes(verb))` 使用归一后的 `verb`；`engine/cli/test/stack.test.js:303` 别名用例仍在；CLI 166/166 通过 | PASS |
| 第 1 轮 W-2 | issue 模板残留「随发技术栈（profiles/）」 | `.github/ISSUE_TEMPLATE/bug_report.yml:20` 实读为 `- 技术栈（本地栈库 / 技术栈广场）` | PASS |
| 第 1 轮 W-3 | `smoke-ui` SM-12/SM-15 UIA 瞬态竞态 | `engine/gui-winui/tools/smoke-ui/Program.cs:2031` `NameIs` 与 `:14701-14703`、`:14711-14712`、`:14722` 等 `WaitUntil(NameIs(...))` 仍在；整包 `smoke-ui` 实跑 SM 16/16、0 败 | PASS |
| 第 2 轮 W-1 | 两处 README 的 CLI 测试数过期 | 两处已为 `166 例`（本轮再次同步）；全仓文档（排除 design）无 `164/165 例` 残留 | PASS |
| 第 2 轮 W-2 | 4 处代码注释仍写「随发栈」 | `grep -n "随发栈\|随发技术栈" engine/gui-winui/tools/smoke-ui/Program.cs engine/gui/test/improvements.test.js` 0 命中 | PASS |
| 第 3 轮 W-1 | `dsh-skill.js:56` 意图路由仍是旧五动词 | `engine/cli/lib/dsh-skill.js:56` 实读含 `list/search/install/update/remove/scaffold/adopt；remove 别名 delete/uninstall，forget 为弃用别名`；`engine/cli/test/pack.test.js:214-217` 正反断言仍在；`engine/INDEX.md:71` 历史行保留未改 | PASS |

## 3. 激活链与引擎规则扫描（GR-01~GR-06）

**激活状态**：前轮实读 `.claude/settings.json` 为纯引擎态（`ACTIVE_PROFILE`/`ACTIVE_STACKS` 为空）；按 validation SKILL Gate 2 §1/§2「未激活后端栈/前端栈，按激活链组装的栈规则扫描不适用」；引擎机制条目 GR-01~GR-06 与 ER/DR 逐条执行（本会话复核证据如下）。

| 编号 | 检查项 | 结果 | 证据（本会话实读/实跑） |
|------|--------|------|--------------------------|
| GR-01 | 代码提交前必须执行激活层规则扫描 | PASS（引擎机制层；栈规则层不适用） | 6 项主门禁 + 栈仓 3 项校验本会话实跑通过（§7/§8）；生产源码抽查无栈专名（`grep -rln "node-nestjs-mongo\|react-vite-web\|vue3-engine" engine/cli/lib engine/gui/lib engine/gui/server.js engine/gui-winui/Views engine/gui-winui/ViewModels engine/gui-winui/Infrastructure` 0 命中）、无绝对项目路径、无 `if profile ==` 型分支 |
| GR-02 | 代码变更必须编译通过 | PASS | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` → `已成功生成。 0 个警告 0 个错误`（3.31s，exit 0）；CLI/GUI Node 测试全量通过 |
| GR-03 | 新增/修改接口必须补 E2E 测试 | PASS | 本交付为 CLI + 本机 HTTP 服务 + WinUI（无 Controller 层）。本会话实读并实跑测试：CLI `test/stack-market.test.js` 8 块、`test/stack-store.test.js` 19 块、`test/pipeline-generic.test.js` 3 块；GUI `test/stack-market.test.js` 11 块（起真实 server + loopback stub，fakeHome 隔离，实读头注 `:1-20`）；WinUI SM-01…SM-16 走真实窗格/端点并整包实跑 16/16 |
| GR-04 | 测试代码必须编译通过 | PASS | `cd engine/cli && node --test` 166/166（`# skipped 0 / # todo 0`）；`cd engine/gui && node --test` 92/92；`smoke-ui.ps1` 构建并跑通 SmokeUi 驱动；`dotnet build` 含测试驱动工程前轮与本轮均 0 警 0 错 |
| GR-05 | 前后端契约必须逐一对齐 | PASS | §5 AL-001~AL-005；脚本解析设计表：D-SM-15 69 行（62 新 + 7 改）与 `Strings/{zh-CN,en-US}/Resources.json` 0 偏差、7 删键不存在、双语言 585 键 keyset 相等；D-SM-11 60 行 57 行逐字一致、3 行为既有格式/描述差异（I-5）；`lang/{zh-CN,en}.js` 438 键 keyset 相等 |
| GR-06 | 前后端对齐检查必须在标记前端任务完成前执行并记录结果 | PASS | 本节 + §5 即检查记录；整包 `smoke-ui.ps1` 实跑覆盖 WinUI 新界面（SM 16/16） |

## 4. 测试覆盖率

**覆盖率未测（项目未声明门槛）**。本会话实读 `README.md`、`README.en.md`、`RELEASING.md`、`CONTRIBUTING.md` 未发现覆盖率门槛声明；按 Gate 2 规则不报数、不自行定硬指标（前轮实读两处 `package.json` 亦无门槛）。

## 5. 前后端接口对齐（AL-001~AL-005）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| AL-001 | 后端接口路径 vs API 文档 | PASS | 本会话脚本扫描 `engine/gui/server.js` 路由表：`GET /api/stacks`（`:576`）、`GET /api/stacks/:name`（`:596`）、`GET/PUT /api/stacks/:name/file`（`:629`/`:648`）、`POST /api/stacks/:name/update`（`:666`）、`POST /api/stacks/:name/remove`（`:691`）、`POST /api/stacks`（`:751`）、`GET /api/stack-market`（`:795`）、`GET /api/stack-market/:name`（`:817`）、`GET /api/stack-market/:name/file`（`:843`）、`POST /api/stack-market/install`（`:865`）、`GET /api/engine/catalog`（`:896`）、`POST /api/projects/wizard`（`:922`）、`GET /api/projects`（`:445`）、`GET /api/overview`（`:475`），与设计 §3.1 一致；广场用 `/api/stack-market*` 避开 `:name` 正则（`:596`、`:629` 均锚定 `$`） |
| AL-002 | 前端 Action 调用路径 vs 后端接口路径 | PASS | `Infrastructure/EngineApi.Stacks.cs:250,259,268,301,333` 实读方法 `GetStackFileAsync`/`SaveStackFileAsync`/`RemoveStackAsync`/`GetStackMarketAsync`/`InstallStackAsync`；前轮复核的调用点与整包 SM 段实跑覆盖一致（SM-01…SM-16 真走端点） |
| AL-003 | 接口入参/返回字段 vs 前端字段 | PASS | 前轮复核 `EngineApi.Stacks.cs` DTO 与 `server.js` 响应字段一一对应；本会话核对 `server.js:576-626` 返回 `engine.{version,root,projectId,stacksDir}`、`stacks/metaError/missing` 与设计 D-SM-11 一致；`core.js:742,759,792` 返回 `missingStacks`；GUI 测试逐字段断言通过 |
| AL-004 | 枚举值前后端一致 | PASS | 本会话实读 `core.js:252-289`（`location:'library'|'legacy'`、`source:'official'|'community'|'local'|'legacy'`）、`stack-store.js:229`（source 白名单）与设计 §2.1 一致；WinUI 串表 `PageStacks.SourceOfficial/SourceCommunity/SourceLocal/SourceLegacy` 等 19 个 `StackMarket.*` 键与 D-SM-15 表逐字一致（§9）；前轮复核 `minEngineVerdict`/install/update/remove `status`/`why` 一致 |
| AL-005 | 错误码前端可识别 | PASS | `engine-cli.js:153-157` `STACK_EXIT_2`（E-STK-11/12/13/14→2、其余 `^E-STK-\d+$`→3）；`:358-382` 分发与 `--json` 错误出口；`server.js:696,708,721,740`（`confirmRequired`/`legacyReadOnly`/`refused`/`removed`）；D-SM-11 逐字表 60 行 57 行逐字一致 + 3 行既有格式/描述差异（I-5）；整包 SM-11/SM-13 实测 `[ok]` |

## 6. 设计决策 D-SM-1~18 落地核对

> 说明：本表证据以**本会话实读/实跑/脚本核对**为主；标注「前轮记录」的条目为对 `02-gate2-recheck-3.md` 既有证据的沿用复核（本会话未重跑其全部细目，已在 §11 记为未重验）。设计文档 v1.5 已实读（`00-decisions.md:1-17`、§0.1~0.5、D-SM-7/8、D-SM-11/15 表、§7.7、更新记录到 v1.5）。

| 决策 | 判定 | 证据（文件:行 / 实跑 / 仓库事实） |
|------|------|-----------------------------------|
| D-SM-1 总体范围与三块结构（独立栈仓 + 本地栈库 + 去内置；三层解析） | PASS | `core.js:130-149` `resolveStackFile`（项目仓 `profiles/<n>` → 本地库 `<stacks>/<n>` → 旧引擎根 `profiles/<n>`，`name` 拒绝 `.`/`..`/含斜杠）、`:154-169` `srcRootFor`、`:172-187` `resolveAssetAbs`、`:252-289` `readStackInventory`（library/legacy 合并）、`:291-306` `resolveStackDir`（`library` → `legacy`）；`ls profiles` → 不存在；栈仓已建成（§8）；`stack-market.js:16` 常量单点 |
| D-SM-2 独立栈仓（public/MIT/结构/badge/MAINTAINERS） | PASS | `gh repo view xyztony999/ai-project-engine-stacks` → `visibility:PUBLIC`、`isPrivate:false`、`isFork:false`、`isEmpty:false`、`defaultBranchRef.name:"main"`、`licenseInfo.key:"mit"`；`git ls-files` 105 = 96 栈文件 + 9 仓库文件（LICENSE/README/CONTRIBUTING/MAINTAINERS/index.json/3 scripts/CI）；`git status --short` 空；`git log --oneline -3` 止于 `a3c181b`；`git ls-remote origin -h refs/heads/main` = `a3c181b3a7c4bf762d99451e3fac49c54e08a6b2` |
| D-SM-3 元数据契约（profile.yaml 可选字段 + index.json schema） | PASS | 脚本核对 15/15 `profile.yaml` 含 `description`/`author`/`maintainers`/`version`/`tier`/`min_engine` 6 项（如 `stacks/react-vite-web/profile.yaml` 实读：`author: xyztony999`、`version: 1.0.0`、`tier: official`、`stack.min_engine: 1.2612.3`）；`index.json`：schemaVersion 1、repo 正确、15 栈 96 文件 447,711 字节、13 字段、无 `generatedAt`（脚本实跑） |
| D-SM-4 栈仓校验/CI/兼容规则 | PASS | `node scripts/validate.test.mjs` → `# tests 64 / # pass 64 / # fail 0`（exit 0）；`node scripts/validate.mjs` → `校验通过：15 个栈 · 96 个文件 · 447711 字节`（exit 0）；`node scripts/build-index.mjs --check` → `index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节`（exit 0）；`engine/cli/test/pipeline-generic.test.js` 3 例通过；前轮记录 `minEngineVerdict` 与 `ENGINE_REF` 回退 `main`（`v1.2612.3` tag 仍未打，`git tag --list` 实读无该 tag） |
| D-SM-5 15 栈迁移 | PASS | 15 个栈目录名与 `index.json` 名单一致（脚本）；96 文件 447,711 字节；`stacks/` walk → 隐藏文件 0、`.gitkeep` 0；15/15 元数据齐；`profiles/` 已删（`git status --porcelain` 97 个 `D` 全为 `profiles/**`）；迁移字节口径差异沿用 `10-impl-stack-repo.md` 如实登记（前轮记录） |
| D-SM-6 引擎仓去内置 + core 改造 | PASS | `engine-manifest.json:6` `engine.version=1.2612.3`，脚本实读 `ownership.engine` 9 条且不含 `profiles/`；`git diff` 中 `EngineGuiWinUI.csproj:33` `<Version>1.2612.3</Version>`、`:7/:77` 注释声明闭包不含 `profiles/**`；`pack.js:8,29` 注释及逻辑去 `profiles/`；`build-winui.yml:105-107` 把 `engine-root/profiles` 列入必须不存在的发布产物；`smoke.ps1` 实跑 `[ok] 发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）`；`core.js` `validateRoot`/`checkProfile`/`activateCombo`/`syncMounts`/`doctor` 走库解析（本会话读 `:130-187,:252-306`，其余前轮记录）；`pipeline-generic.dwf.ts:151` RESOLVER 改为调 `core.readManifests`/`core.resolveStackFile`（本会话实读） |
| D-SM-7 本地用户栈库 | PASS | `stack-store.js:28-37`（`APE_STACKS_DIR` 绝对路径优先，非法 E-STK-9，否则 `~/.ai-project-engine/stacks`）；`installed.json` 原子写 `:188-201`、容错读 `:158-180`、严格读 `:182-186`（E-STK-8）；`scanLibrary :206-246` 跳 `.` 开头目录；`acquireLock :250-294`（`wx`、`{pid,ts}`、10min 陈旧可破、E-STK-9）；`withLibraryLock :560-585` 取锁→恢复→执行；CLI 测试隔离文件 `engine/cli/test/isolate-home.js` 存在；GUI 测试 fakeHome（实读 `engine/gui/test/stack-market.test.js:11-15`）；`stack-scaffold.js:12,17` NAME_RE 白名单 |
| D-SM-8 下载/安装/更新协议 | PASS | `stack-market.js:4` 不带 `Authorization`/Cookie 注释、`:16` 默认 raw 基址、`:171` index 栈名 `STACK_NAME_RE` 校验、`:396/:434` 入口名字校验、`:53` 仅 http/https 基址；`stack-store.js:113-144` 路径安全/文件清单校验、`:318-341` 备份名白名单、`:591-666` `commitStaged` 固定顺序与显式错误回退、`:366-557` 崩溃恢复状态机（含新 W-1 守卫）；CLI `stack-market.test.js` 8 块 + `stack-store.test.js` 19 块实跑通过（含恢复①~⑪、显式错误 4 例） |
| D-SM-9 删除语义与关联校验 | PASS | `stack.js:522-595` `stackRemove`（`:527` 名字校验、`:537` `readInstalledStrict`、`:544` `findAssociations`、`:572` `withLibraryLock`、`:577` `removeInstalledFromDisk`）；`stack-store.js:681-698` 真删目录+元数据（非法名抛 E-STK-4）；`server.js:691-748`（缺 yes 400 `:696`、legacy 400 `:708`、refused `:721`、成功 `reinstallable: source !== 'local'` `:740`）；WinUI `StackDetailPage.xaml:97` 删除钮、`:108-125` 阻止面板与项目链接；整包 SM-09/10/11 `[ok]` |
| D-SM-10 CLI `stack` 子命令、`/stack` 命令 | PASS | `engine-cli.js:361-382` 七动词 + `delete`/`uninstall` 别名 + `forget` 弃用；实现 `stack.js:265/353/424/458/522/597/603/690`；退出码 `engine-cli.js:153-157`；`dsh-skill.js:56` 路由摘要；`.claude/commands/stack.md:10-19,23-41,47-57` 七动词/缺栈排障/退出码/E-STK 表/forget 弃用（本会话实读 grep）；CLI 166/166 通过 |
| D-SM-11 本机服务 API 契约与短句 | PASS | 端点见 §5 AL-001；脚本比对 D-SM-11 表 60 行：57 行 zh/en 逐字一致；3 行差异为 `cli.stack.usage`/`cli.usage` 行为描述与 `cli.stack.legend` 反引号写法（`00-decisions.md:465-467`，实读字典值语义一致，同 I-5）；`lang/{zh-CN,en}.js` 438 键 keyset 相等；`stack-files.js:19/64/96` 存在（前轮细审） |
| D-SM-12 WinUI 两段式技术栈页 + 广场详情页 | PASS | `StacksPage.xaml:75-80` 两分段按钮、`:96-97` 缺栈标题、`:272-287` 广场卡（`MarketCardVm`）；`StackMarketDetailPage.xaml(.cs)` 与 `ViewModels/StackMarketViewModel.cs` 文件存在；`Strings` 含 19 个 `StackMarket.*` 键；整包 SM-01…SM-07 `[ok]` |
| D-SM-13 已安装详情、删除/拒绝、新建与编辑边界 | PASS | `StackDetailPage.xaml:97` RemoveBtn、`:108-125` RemoveBlockedPanel/链接、`:213-214` ReadOnlyHint；7 个旧串表键（`StackDetail.NotRegistered/Registering/RegisterNow/Registered/RegisterFailed/EngineNote/PickFile`）在 zh/en JSON 均不存在且在 `Views/ViewModels/Infrastructure` 的 `.cs/.xaml` 引用 0 处（本会话脚本）；`StacksPage.xaml`/`StackDetailPage.xaml` 无引擎根注册面板；整包 SM-08/09/10 `[ok]` |
| D-SM-14 缺栈提示四处 + 一键安装 | PASS | `core.js:742,759,792` 返回 `missingStacks`；`server.js:475-513` `/api/overview` 行带 `missingStacks`、`:303` 聚合；WinUI `ProjectListPage.xaml:287`、`ProjectDetailPage.xaml:307-336`、`ActivateSection.xaml:55-56`、`StacksPage.xaml:96-97`（本会话 grep 实读）；整包 SM-12/SM-13 `[ok]` |
| D-SM-15 WinUI 文案与 `check-res-keys` 过关方式 | PASS | 脚本解析 D-SM-15 表：**69 行 = 62 新 + 7 改**，与 `Strings/{zh-CN,en-US}/Resources.json` 逐字比对 **0 缺失 / 0 偏差**；7 个删除键不存在；双语言各 **585 键**且 keyset 相等；`ZH_NATIVE_ONLY` **135 条**、`PageStacks.MarketRefresh` 不在白名单、`StackWiz.PathPreview` 在列、`KEY_PREFIX` 含 `StackMarket`；`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：585 键成对 · 14 条规则通过`（exit 0） |
| D-SM-16 打包/发版/CI 与 DR-03 文档同步 | PASS | `RELEASING.md:7` 闭包含 `engine/cli/package.json` 且声明技术栈在独立栈仓/闭包不新增 `.claude/**`、`:35-36` 独立栈仓小节、`:52/:60` 当前基线 1.2612.3；`build-winui.yml:105-107`；`website/data/stacks.json` 15 栈 9 字段，本会话 `node website/scripts/update-stacks-data.mjs --from D:/Project/ai-project-engine-stacks/index.json --out E:/Temp/gate2r5-stacks.json` 生成与入库文件逐字节相等（`snapshot equal: true 7775 7775`）；`README.md:12-13,101-102` / `README.en.md:13-14,103-104` 版本 1.2612.3 与栈仓链接；`engine/cli/README.md`、`engine/gui/README.md` 测试数与语义同步；前轮复核其余 DR-03 清单项已逐项 grep 命中 |
| D-SM-17 验证计划（测试矩阵/冒烟/反向/未验证项） | PASS | §7 本会话 6 项门禁 + §8 栈仓 3 项校验实跑；CLI/GUI 新测试块数量（8/19/3/11）本会话实读；`Program.cs:102-120` 头注 SM-01…SM-16、`:1521` `--smonly`、`:2031` `NameIs`、`:434-445` `SeedHomeStacks`/`StackMarketStub`；`smoke-ui.ps1:8,11,18,68` `-SmOnly`；整包实跑 330 ok/0 FAIL、SM 16/16；反向验证仅 ⑦ 两项有记录（前轮），其余如实列未做 |
| D-SM-18 风险、边界与不做的事 | PASS | `stack-market.js:4,53` 无 Authorization/Cookie/token、仅显式动作走网络；`core.js` 无 `http/fetch/request` 调用（本会话 grep 0 命中）；legacy 只读回退 `core.js:291-306`/`server.js:708`；`website` 仅 Q13 最小快照（§9）；列表内评分/评论/依赖解析/签名等未实现（前轮记录） |

## 7. 门禁与测试细目（本会话亲自执行）

### 7.1 命令与实跑结果

| # | 命令（本会话实跑） | 结果 | 退出码 |
|---|--------------------|------|--------|
| 1 | `cd engine/cli && node --test` | `1..166` / `# tests 166 / # pass 166 / # fail 0`（`# skipped 0 / # todo 0`，`duration_ms 8090.1882`） | 0 |
| 2 | `cd engine/gui && node --test` | `1..92` / `# tests 92 / # pass 92 / # fail 0`（`duration_ms 3838.6692`） | 0 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过` | 0 |
| 4 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | `已成功生成。 0 个警告 0 个错误`（3.31s） | 0 |
| 5 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | `冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立。`；含 `[ok] 发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）`、`[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）`、`[ok] settings.ok=true（engine-cli 版本 1.2612.3）` | 0 |
| 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（整包，后台单次运行，日志 `E:/Temp/gate2r5-smoke-ui.log`） | `smoke-ui 通过`；`330 [ok]` / `0 [FAIL]`；段结：I–N 49/49（46s）、P3 28/28（72s）、S 27/27（38s）、P5 75 行（过 62 / 败 0 / 不覆盖 13，113s）、P6 34/34（29s）、PM 29 行（过 26 / 败 0 / 不覆盖 3，51s）、OS 30/30（31s）、UC 15/15（44s）、SM `过 16，败 0，用时 45s`；`SMOKE_UI_EXIT:0` | 0 |
| 7 | 栈仓 `node scripts/validate.test.mjs` | `# tests 64 / # pass 64 / # fail 0`（`duration_ms 1644.5051`） | 0 |
| 8 | 栈仓 `node scripts/validate.mjs` | `校验通过：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 9 | 栈仓 `node scripts/build-index.mjs --check` | `index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 10 | 脚本解析 D-SM-15 / D-SM-11 表对串表与字典 | D-SM-15 69 行（62 新 + 7 改）0 偏差、7 删键不存在、Resources 585/585 keyset 相等；D-SM-11 60 行、lang 438/438 keyset 相等、仅 `:465-467` 3 行既有差异；白名单 135 条、`MarketRefresh` 不在列、`PathPreview` 在列、`KEY_PREFIX` 含 `StackMarket`、7 删键 C# 引用 0 | 0 |
| 11 | `node website/scripts/update-stacks-data.mjs --from D:/Project/ai-project-engine-stacks/index.json --out E:/Temp/gate2r5-stacks.json` + 逐字节对比 | `写入 ...：15 个技术栈`；`snapshot equal: true 7775 7775` | 0 |
| 12 | 栈仓元数据/索引脚本 | 15 栈 96 文件 447,711 字节；15/15 `profile.yaml` 6 项元数据齐；`stacks/` 隐藏文件 0、`.gitkeep` 0；schemaVersion 1、repo 正确、无 `generatedAt`；`git ls-files` 105 | 0 |
| 13 | `gh repo view xyztony999/ai-project-engine-stacks --json ...`；`git ls-remote origin -h refs/heads/main` | `PUBLIC` / MIT / `main` / 非 fork / 非空；远端 main = `a3c181b3a7c4bf762d99451e3fac49c54e08a6b2` | 0 |
| 14 | 源码/敏感/范围扫描（§10） | 生产源码栈专名 0 命中、绝对项目路径 0 命中、无 `if profile ==`；敏感模式真实命中 0；`git status --porcelain` 197 条（97 D + 85 M + 15 ??）；`git log/reflog` 止于 `7c22536` | 0 |

### 7.2 `smoke-ui.ps1` 整包细目（本会话实跑）

- 日志 `E:/Temp/gate2r5-smoke-ui.log`：`grep -a -c "\[ok\]"` = **330**，`grep -a -c "\[FAIL\]"` = **0**；段结（日志逐行）：I–N 49/49、P3 28/28、S 27/27、P5 62 过 0 败 13 不覆盖、P6 34/34、PM 26 过 0 败 3 不覆盖、OS 30/30、UC 15/15、SM 过 16 败 0；以 `smoke-ui 通过：…` 与 `SMOKE_UI_EXIT:0` 结束。
- SM 段日志可见 `[ok] [SM-01]`…`[ok] [SM-16]` 全部出现（含 SM-11 拒绝删除、SM-12 缺栈四处、SM-13 一键安装失败、SM-15 en 通道泄漏/越界 0、SM-16 收尾 `D:\Project` 无 `p5-smoke-*`/`sm-*` 泄漏）。
- 与 `12-impl-winui.md` §2 #10 及前轮记录的 330/0、SM 16/16 一致（本轮用时 45s，段耗时略有浮动属正常）。

## 8. 栈仓核对（D-SM-2~D-SM-5）

- 远端 `xyztony999/ai-project-engine-stacks`：`gh repo view` → `defaultBranchRef:main`、`isEmpty:false`、`isFork:false`、`isPrivate:false`、`licenseInfo.key:mit`、`visibility:PUBLIC`；远端 `refs/heads/main` = `a3c181b3a7c4bf762d99451e3fac49c54e08a6b2`。
- 本地：`git log --oneline -3` → 仅 `a3c181b feat: 初始化独立技术栈仓库并迁移 15 个官方栈`；`git status --short` 空；`git ls-files | wc -l` = 105。
- 内容：`index.json` schemaVersion 1、repo 正确、15 条 entry、13 字段、按 name/path 升序、无 `generatedAt`；96 文件、447,711 字节；15/15 `profile.yaml` 6 项元数据齐；`stacks/` 无隐藏文件/`.gitkeep`；`validate.test.mjs` 64/64、`validate.mjs` 通过、`build-index --check` 一致。
- 前轮记录（本会话未重跑）：GitHub CI 运行 `51821958955` success、分支保护 `validate`+`engine-contract`、`ENGINE_REF: v1.2612.3` 回退 `main`；`v1.2612.3` tag 在引擎仓尚未打（本会话 `git tag --list` 确认无该 tag）。

## 9. 串表 / 文档 / 版本 / 快照抽查

- **WinUI 串表**：zh-CN/en-US 各 585 键且 keyset 相等；`StackMarket.*` 19 键；`StackWiz.PathPreview` 值 `…/stacks/{n1}/`（`zh-CN/Resources.json:383`）；`AddWiz.LegacyStack`（`:525`）与 `StackDetail.Remove*` 9 键（`:552-559`）存在；`EngineBundled`/`引擎随发` 在 `Strings` 0 命中；`check-res-keys.mjs` 通过 14 条规则。
- **CLI 字典**：zh/en 438 键成对；`cli.root.notEngineRepo`（`zh-CN.js:63` / `en.js:63`）、`srv.wizard.stackCheckNoStacks`（`:386`）、`srv.stacks.installNameTaken`（`:397`）、`cli.stack.adoptNameTaken`（`:264`）等关键键存在且与 D-SM-11 表一致（仅 `:465-467` 3 行既有格式/描述差异）。
- **文档同步**：`RELEASING.md:7,35-36,52,60` 实读（闭包去 `profiles/**`、独立栈仓小节、不新增 `.claude/**`、基线 1.2612.3）；`README.md:12-13,101-102`、`README.en.md:13-14,103-104` 版本 1.2612.3；`engine/gui-winui/README.md:9` 版本真源 1.2612.3；`.claude/commands/stack.md:10-19,23-41,47-57` 七动词/缺栈排障/退出码/E-STK 表；`engine/cli/README.md:110`、`engine/gui/README.md:82` 测试数 166；`website` 快照 `website/data/stacks.json` 15 栈 9 字段且与栈仓 index 重新生成逐字节相等（7775 字节）。
- **版本基线**：`engine-manifest.json:6`、`engine/cli/package.json:3`、`engine/gui/package.json:3`、`EngineGuiWinUI.csproj:33` 均 `1.2612.3`；全仓（排除 design/bin/obj/dist/node_modules）`grep 1.2612.2` 0 命中。
- **串表白名单**：`ZH_NATIVE_ONLY` 135 条 = 基线 68 + 本批 67；`PageStacks.MarketRefresh` 不在白名单（走 R6）；`StackWiz.PathPreview` 在列；`KEY_PREFIX` 含 `StackMarket`。

## 10. 范围与纪律核对

| 检查项 | 结果 | 证据（本会话实读/实跑） |
|--------|------|--------------------------|
| 引擎仓无 git commit/push/tag | PASS | `git log --oneline -5` 止于 `7c22536`；`git reflog -3 --oneline` 首条 `7c22536`；`git tag --list` 仅 `v1.2612.0~2` / `client-v1.2612.0~2`（无 `v1.2612.3`）；`git diff --cached --stat` 空；`git stash list` 空 |
| `engine/INDEX.md` 未动 | PASS（工作区含主会话既有登记块） | `git diff --stat engine/INDEX.md` → `1 file changed, 6 insertions(+)`；diff 实读仅新增 `engine-stack-market` 登记条 1 块（`status: partial`），与 `00-decisions.md:16,47,123` 及 `13-impl-docs.md:80` 所述主会话登记一致；工作区本身无法独立证明作者归属，按内容与记录记为「主会话既有登记」 |
| 设计历史未改（新记录除外） | PASS | `git status --porcelain engine/design` → 仅 `?? engine/design/engine-stack-market/`；既有 `engine/design/**` 无修改 |
| 无敏感信息（ER-05） | PASS | 对 `git status --porcelain` 中非删除路径逐文件扫描 `ghp_`/`github_pat_`/`sk-...`/`AKIA...`/`BEGIN ... PRIVATE KEY` → 0 命中；`git ls-files .wrangler` 空、`.gitignore:8` 忽略 `.wrangler/`；栈仓 105 跟踪文件仅公开仓库常量与 MIT；测试 stub 为 loopback |
| ER-01/ER-02（叠加/槽位/📎） | PASS | 本记录及前序设计/修复/复核记录均带文件级 📎 声明；生产源码（`engine/cli/lib`、`engine/gui/lib`、`server.js`、WinUI Views/ViewModels/Infrastructure）grep 栈专名 0 命中、绝对项目路径 0 命中、无 `if profile ==` 型分支 |
| ER-04（人话文案） | PASS | D-SM-11/D-SM-15 表逐字比对通过（§6/§9）；新增 zh 文案（如 `StackDetail.RemoveBlockedMsg`、`StackMarket.LoadFailed`、`cli.stack.installNameTaken`）均说明结果与下一步，无全角感叹号/空洞夸赞；`StacksPage`/`StackDetailPage` 注释外中文在 `// i18n-ignore` 诊断日志下，`check-res-keys` R9 通过 |
| DR-03（功能调整同步文档） | PASS | §9 文档同步抽查 + §6 D-SM-16；`grep "164 例\|165 例"`（排除 design）0 命中；`grep "随发栈\|随发技术栈"` 在 `Program.cs`/`improvements.test.js` 0 命中；`bug_report.yml:20` 已改 |
| 栈仓只包含设计允许内容 | PASS | 105 跟踪文件；`stacks/` walk 隐藏/`.gitkeep` 0；`git status --short` 空；校验脚本全过 |
| 改动不越界 | PASS | `git status --porcelain | wc -l` = **197** = 97 `D`（全为 `profiles/**`）+ 85 `M` + 15 `??` 路径；未跟踪路径为 `engine/cli/lib/stack-market.js`、`stack-store.js`、`test/{fixtures,isolate-home.js,pipeline-generic.test.js,stack-market.test.js,stack-store.test.js}`、`engine/design/engine-stack-market/`、`engine/gui-winui/{ViewModels/StackMarketViewModel.cs,Views/StackMarketDetailPage.xaml(.cs)}`、`engine/gui/lib/stack-files.js`、`engine/gui/test/stack-market.test.js`、`website/data/`、`website/scripts/update-stacks-data.mjs`；修改面为 `.claude/commands` 4 份、`.github` 4 份、README*/RELEASING/CONTRIBUTING、`engine-manifest.json`、`engine/**`、`website/**`、`profiles/**` 删除，未改 `.claude/rules`、`.claude/skills`、其它设计归档 |

## 11. 未验证项如实核对

| 未验证项 | 状态 |
|----------|------|
| 真实网络访问 `raw.githubusercontent.com` / 手动验收「广场加载 + 安装官方栈」 | 本会话未做（使用本地 stub/loopback）；前轮与实施记录均如实登记为未做，未冒充 |
| 15s 单文件超时实际等待 | 本会话未做（前轮用断连/500 覆盖重试逻辑） |
| 反向验证 ①a/①b/②~⑥/⑧~⑫ | 本会话未重跑；仅 `12-impl-winui.md` §2 #6/#7 记录的 ⑦ 两条（R9/R5 反向）有据；其余如实列为未做 |
| `ENGINE_REF=v1.2612.3` tag 实际存在性 | 本会话 `git tag --list` 确认引擎仓无 `v1.2612.3`（栈仓 CI 按设计回退 `main`，前轮记录 run success）；本会话未重查 CI 运行与分支保护接口 |
| 栈仓 PR 触发 / 分支保护拒绝实测 | 本会话未做（只读 `gh repo view` 与 `git ls-remote`） |
| `--p5only`/`--p6only`/`--smonly` 单跑 | 本会话只跑整包 `smoke-ui.ps1`，未单跑 |
| `update-stacks-data.mjs` 在线路径 | 本会话只跑 `--from` 离线生成并逐字节比对，未在线访问 |
| `website` 的 `sync-docs.mjs` / `pnpm build` | 本会话未重跑；只核对快照一致性与相关配置文件 |
| 覆盖率 | 项目未声明门槛，未测不报数 |
| D-SM-1~18 中依赖前轮细目的条目（D-SM-2 的 README 徽章/MAINTAINERS、D-SM-8 的超时与重试分支逐项、D-SM-11 file 端点细目、D-SM-12/13 全部 AutomationId、D-SM-16 DR-03 全清单、D-SM-17 反向验证细节） | 本会话按页/文件/命令做了抽查与回归重跑，未逐行重验全部前轮细目；对应证据见 `02-gate2-recheck-3.md` |
| 各实施记录自称的门禁数值 | 本会话独立复跑得到：CLI 166（实施记录 164-165 为各时点历史快照，I-1）、GUI 92、check-res-keys 585/14、build 0 警 0 错、smoke exit 0、smoke-ui 整包 330/0 与 SM 16/16、栈仓 64/64 + validate + build-index，与前轮一致 |

## 12. 观察项（沿用前轮，不阻断，本轮未改）

- **I-1（历史记录）**：`11-impl-backend.md`/`13-impl-docs.md` 记录的 CLI 测试数 164/165 是各自时点事实；两处 README 已同步为 166（本轮 fix-4）。实施记录属历史快照，不改写。
- **I-2（本地打包卫生）**：本机 gitignored 旧 publish 目录 `engine/gui-winui/bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/publish/engine-root/profiles` 仍存在（本会话 `ls` 确认，`git check-ignore` 命中 `engine/gui-winui/.gitignore:1`）；非跟踪内容、非本交付引入，干净检出/CI 无此目录；`smoke.ps1` 发布闭包实跑无 `engine-root/profiles`。
- **I-3（`E-STK-5`）**：按设计仅在读引擎版本失败时以 `W-STK-MINENGINE` 警告替代抛错；`stack-market.js` 无 `E-STK-5` 抛错路径（本会话 grep 0 命中），与设计意图一致。
- **I-4（`stack remove` 崩溃窗口）**：`stack-store.js:686-696` 先删目录再写 `installed.json`，写失败抛 E-STK-8，无独立回滚；D-SM-8.4 状态机针对 install/update 的 staging 协议，前轮与 `11-impl-backend.md` 已登记。
- **I-5（D-SM-11 表口径差）**：60 行中 57 行逐字一致；`cli.stack.usage`/`cli.usage`（设计为行为描述，字典为完整用法模板）与 `cli.stack.legend`（设计带 markdown 反引号，字典为纯文本）语义一致。
- **I-6（D-SM-15 计数口径）**：`ZH_NATIVE_ONLY` 135 条 = 基线 68 + 本批 67；`PageStacks.MarketRefresh` 不列白名单（走 R6）；`StackMarket.*` 19 条在列。
- **I-7（历史/迁移说明保留）**：`engine/02-profile-spec.md:307,310`、`engine/INDEX.md:20,134`、`website/content/reference/profile-spec.md:307,310` 及 `engine/cli/README.md:92` 历史句保留；按设计 I-6 不改。
- **I-8（`engine/INDEX.md` 归属）**：工作区 1 块 `status: partial` 登记 diff 按内容与记录记为「主会话既有登记」（§10）。

## 13. 总结

**判定：PASS**

- **通过项**：第 4 轮 W-1 已修复并复核通过（§1）；前 3 轮 WARN 修复点仍在（§2）；GR-01~GR-06、AL-001~AL-005 通过（§3/§5）；D-SM-1~18 全部有落地证据（§6）；6 项脚本门禁 + 栈仓 3 项校验 + 远端元数据本会话全部实跑通过（§7/§8）；串表 585 键/D-SM-15 69 行 0 偏差、D-SM-11 60 行 57 逐字、白名单 135 条（§6/§9）；版本 1.2612.3 同步且无 1.2612.2 残留（§9）；范围与纪律干净（§10）；未验证项全部如实登记（§11）。
- **通过计数**：6 项门禁（CLI/GUI/串表/构建/release 冒烟/整包 UI 冒烟）全部通过；GR-01~GR-06 6 项通过；AL-001~AL-005 5 项通过；D-SM-1~18 18 项通过。
- **CRITICAL 违规**：0 项。
- **WARN**：0 项。
- **观察项**：I-1~I-8（历史记录/本地打包产物/`E-STK-5`/remove 崩溃窗口/表口径差/白名单计数/历史行/INDEX 归属），均不阻断，沿用前轮。
