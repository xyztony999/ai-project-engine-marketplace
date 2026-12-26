# Gate 2 复核记录（第 2 轮 / recheck-1）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 2 轮复核记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`demo-stack`、`sm-old`、`sm-new`、`p5-smoke-*`、`react-vite-web` 等夹具名）、版本号（`0.1.0`、`1.0.0`、`1.2612.3`）、示例路径、stub 响应与命令行片段一律是中性示例或占位说明，只用于指称断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（独立技术栈仓库 · 本地用户栈库 · 技术栈广场 · CLI/API/WinUI/文档） |
| 复核轮次 | Gate 2 第 2 轮（针对第 1 轮 WARN 的 3 条修复 + 全量回归复核） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-1~18、§2/§3/§7） |
| Gate 1 记录 | `01-gate1-report.md`（WARN）、`01-gate1-recheck.md` / `-v2` / `-v3` / `-v4`（均 FAIL；v4 唯一阻断为 `gui.test.js:44-47` 改写漏项，v1.5 §7.7 已补） |
| 第 1 轮 Gate 2 | `02-gate2-report.md`（WARN：W-1~W-3）、`02-gate2-fix-1.md`（3 条修复 + 自验记录） |
| 实施记录 | `10-impl-stack-repo.md`、`11-impl-backend.md`、`12-impl-winui.md`、`13-impl-docs.md`（目录内无 `14-fix-*.md`，与「compile 0 轮 + gate 0 轮 + docs 后修复 0 项」一致） |
| 扫描路径 | `D:\Project\ai-project-engine`（工作区未提交改动；HEAD `7c22536`，无新 commit/tag）＋ `D:\Project\ai-project-engine-stacks`（独立栈仓 `main`，`a3c181b`） |
| 复核时间 | 2026-12-26 |
| 执行方式 | 只读核对设计/代码/测试/文档/栈仓 + 本会话亲自实跑全部门禁与栈仓校验；除写入本记录外未改任何受版本控制的文件，未做 git 写操作（`sync-docs.mjs`/`pnpm build` 仅重写 `.gitignore` 忽略的生成物 `website/content/stacks.md` 与 `.vitepress/dist`，`git status` 形态不变） |
| **判定** | **WARN**（0 项 CRITICAL；第 1 轮 W-1~W-3 全部确认已修；本轮 2 条非阻断建议项 W-1/W-2 + 5 条观察项，见 §10） |

## 0. 结论先行

1. **第 1 轮 W-1/W-2/W-3 均确认修复并实跑验证**（§1）：`stack delete`/`uninstall` 别名已走 `verb` 校验并通过新增用例与手工实跑；issue 模板已改选项且 `.github` 无「随发栈」残留；`smoke-ui` 驱动新增 `NameIs` + SM-12/SM-15 `WaitUntil`，本会话一次整包 `smoke-ui.ps1` 即 exit 0（330 `[ok]` / 0 `[FAIL]`，SM 16/16，46s）。
2. **6 项脚本门禁 + 栈仓 3 项校验本会话全部亲自复跑通过**（§7.1）：CLI 165/165、GUI 92/92、`check-res-keys` 585 键/14 条、`dotnet build -c Release` 0 警 0 错、`smoke.ps1` exit 0（含两条新增断言）、`smoke-ui.ps1` 整包 exit 0；栈仓 64/64、`validate.mjs` 15 栈 96 文件 447,711 字节、`build-index --check` 一致；GitHub 侧 `PUBLIC`/MIT、CI 运行 `51821958955` success、分支保护 `validate`+`engine-contract` 生效（§7.5）。
3. **设计 D-SM-1~18 全部有落地证据**（§5）：三层解析与 `validateRoot` 认 `engine-manifest.json`、本地库/下载/校验/路径安全/崩溃恢复状态机、删除关联拒绝、缺栈提示四处 + 一键安装、WinUI 两段式广场/详情/删除/编辑边界、CLI 七动词 + `forget` 别名 + 退出码/E-STK-1~15、server 全部 14 组端点与短句（D-SM-11 60 行脚本比对 58 行逐字一致 + 2 行为描述性/markdown 反引号写法差异）、向导空库 E-WIZ-4、catalog origin、工作流 RESOLVER、csproj/build-winui 闭包无 profiles（`pack` 顶层与源闭包无 profiles；本地忽略的 `engine/gui-winui/bin` 旧 publish 目录被 `pack` 一并复制带入旧 `profiles/`，见 §10 I-5）、15 栈迁移（96 文件/无 `.gitkeep`/6 项元数据/index/CI/ENGINE_REF 回退）、版本 1.2612.3 同步。
4. **范围与纪律干净**（§6）：引擎仓无新 commit/push/tag（reflog 止于 `7c22536`；tag 仅 v1.2612.0~2 与 client-v1.2612.0~2）、无暂存/stash；`engine/INDEX.md` 仅主会话既有登记块；`engine/design/` 仅新增本批次目录；无敏感信息；ER-01/02/04/05 遵守；栈仓 public/MIT 且只含 105 跟踪文件（96 栈文件 + 9 仓库文件，无隐藏/符号链接）。
5. **文档同步：D-SM-16 清单逐项落地、版本基线 1.2612.3、无过期「随发栈/engine-root/profiles」用户可见表述**；但发现 2 条非阻断建议项：
   - **W-1（本轮）**：`engine/cli/README.md:110` 与 `engine/gui/README.md:82` 仍写 CLI「164 例」，第 1 轮 W-1 修复新增 1 个测试后实为 **165 例**（`node --test` 输出 `# tests 165`）。
   - **W-2（本轮）**：代码注释仍有 4 处过期「随发栈」措辞（`engine/gui/test/improvements.test.js:4`、`engine/gui-winui/tools/smoke-ui/Program.cs:2415,3089,9491`；第 1 轮 I-1 遗留，纯注释不影响运行）。
6. **未验证项如实登记、未被冒充**（§9）：真实网络手动验收、15s 超时实际等待、反向验证 ①a/①b/②~⑥/⑧~⑫、PR 触发实跑、分支保护拒绝实测、`--p5only` 单跑、`Slow/BadPayload/BadIndexPath` 单测、`update-stacks-data.mjs` 在线路径、`dotnet restore --locked-mode` 等各自在实施记录中明确标为未做/未跑。

## 1. 第 1 轮 W-1~W-3 修复复核

| 项 | 第 1 轮问题 | 修复证据（实读/实跑） | 判定 |
|----|-------------|------------------------|------|
| W-1 | `stack delete`/`uninstall` 别名被 `rawVerb` 校验拒为 E-STK-USAGE | `engine/cli/bin/engine-cli.js:362-365`：`verbAlias` 归一后 `if (!verb || !known.includes(verb))`（校验归一后的 `verb`）；新增用例 `engine/cli/test/stack.test.js:303`「stack delete / uninstall 别名：等同 remove」覆盖缺 `--yes`→E-STK-15（local/repo 文案）、`delete --yes` 成功真删、`uninstall --yes` 文本输出、被引用拒绝 E-STK-13 与解除后删除。手工实跑（隔离 `APE_STACKS_DIR`）：`stack delete <name> --yes --json` → exit 0 `status:"removed"`；`stack uninstall nope --yes --json` → exit 3 `E-STK-7`；`stack bogus --json` → exit 3 `E-STK-USAGE` | PASS |
| W-2 | `.github/ISSUE_TEMPLATE/bug_report.yml:20` 仍列「随发技术栈（profiles/）」 | 实读 `.github/ISSUE_TEMPLATE/bug_report.yml:20` 已为 `- 技术栈（本地栈库 / 技术栈广场）`；`git diff` 仅此 1 行改动；全仓 `.github` 与用户文档 grep「随发技术栈/随发栈」无残留（仅剩代码注释，见 W-2 本轮） | PASS |
| W-3 | 整包 `smoke-ui` SM-12 瞬态 UIA `Name` 读取失败（2 次整包 1 败 1 过） | `engine/gui-winui/tools/smoke-ui/Program.cs:2031` 新增 `NameIs`；SM-12 三处改 `WaitUntil`（`detailPanelOk :14700-14703`、`actRowOk :14710-14712`、`stacksPanelOk :14721-14724`）；SM-15 同根因加固（`:14940-14952`）；断言语义保留（仍断言面板在档 + 文本/按钮/链接名称等于期望串）。`dotnet build .../SmokeUi.csproj -c Release` → 0 警告 0 错误；**本会话整包** `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` → **exit 0**；日志统计 330 `[ok]` / 0 `[FAIL]`；`SM 段结束：过 16，败 0，用时 46s`；`[ok] [SM-12]` 与 `[ok] [SM-15]` 均在 | PASS |

## 2. 激活链与引擎规则扫描（GR-01~GR-06）

**激活状态**：`.claude/settings.json` 为纯引擎态（`ACTIVE_PROFILE`/`ACTIVE_STACKS` 为空），按 validation SKILL Gate 2 §1/§2「未激活后端栈/前端栈，按激活链组装的栈规则扫描不适用」；引擎机制条目 GR-01~GR-06 与 ER/DR 仍执行。

| 编号 | 检查项 | 结果 | 证据（本会话实读/实跑） |
|------|--------|------|--------------------------|
| GR-01 | 代码提交前必须执行激活层规则扫描 | PASS（引擎机制层；栈规则层不适用） | 对全部改动面逐文件抽查（§5/§6/§8）；6 项主门禁 + 栈仓 3 项校验本会话实跑（§7.1）；工作区无提交，交付尚未入库 |
| GR-02 | 代码变更必须编译通过 | PASS | `dotnet build engine/gui-winui -c Release` → `已成功生成。 0 个警告 0 个错误`（exit 0）；`SmokeUi.csproj -c Release` → 0 警 0 错；CLI/GUI 为 Node 脚本，`node --test` 全量通过 |
| GR-03 | 新增/修改接口必须补 E2E 测试 | PASS | 本交付为 CLI + 本机 HTTP 服务 + WinUI（无 Controller 层）。CLI `stack-market.test.js` 8 个多断言块覆盖 search→install→update→remove/forget/refused/legacy→恢复→非项目 cwd；GUI `stack-market.test.js` 11 个多断言块起真实 server 覆盖全部新端点（`:221-950`）；WinUI SM-01…SM-16 走真实窗格/端点并实跑 16/16 |
| GR-04 | 测试代码必须编译通过 | PASS | `cd engine/cli && node --test` 165/165；`cd engine/gui && node --test` 92/92；`SmokeUi.csproj` 构建成功；无新增 skip/todo（仅既有 symlink 环境跳过 3 处） |
| GR-05 | 前后端契约必须逐一对齐 | PASS | §4 AL-001~AL-005；脚本比对 D-SM-11 60 行与 `lang/{zh-CN,en}.js`（58 行逐字 + 2 行描述/反引号差异）、D-SM-15 69 行与 `Strings/{zh-CN,en-US}/Resources.json` **0 偏差** |
| GR-06 | 前后端对齐检查必须在标记前端任务完成前执行并记录结果 | PASS | 本节 + §4 即检查记录；SM 段实跑覆盖 WinUI 新界面 |

## 3. 测试覆盖率

**覆盖率未测（项目未声明门槛）**。实读 `README.md` / `README.en.md` / `RELEASING.md` / `CONTRIBUTING.md` / `engine/cli/package.json` / `engine/gui/package.json` 均无覆盖率门槛声明；按 Gate 2 规则不报数、不自行定硬指标。

## 4. 前后端接口对齐（AL-001~AL-005）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| AL-001 | 后端接口路径 vs API 文档 | PASS | 设计 §3.1 的端点逐条落在 `engine/gui/server.js`：`GET /api/stacks`（`:576`）、`POST /api/stacks`（`:751`）、`GET /api/stacks/:name`（`:596`）、`GET/PUT /api/stacks/:name/file`（`:629`/`:648`）、`POST /api/stacks/:name/update`（`:666`）、`POST /api/stacks/:name/remove`（`:691`）、`GET /api/stack-market`（`:795`）、`GET /api/stack-market/:name`（`:817`）、`GET /api/stack-market/:name/file`（`:843`）、`POST /api/stack-market/install`（`:865`）、`GET /api/engine/catalog`（`:896`）、`GET /api/projects/:id/profiles`（`:445`）、`GET /api/overview`（`:473`）、`POST /api/projects/wizard`（`:922`）；广场用 `/api/stack-market*` 避开 `:name` 吞并 |
| AL-002 | 前端 Action 调用路径 vs 后端接口路径 | PASS | `Infrastructure/EngineApi.Stacks.cs:250,259,268,301,316,324,333` 七个新方法；调用点：`StacksPage.xaml.cs:142,212,319`、`StackDetailPage.xaml.cs:375,455,479,578`、`StackMarketDetailPage.xaml.cs:89,282,332`、`ProjectDetailPage.xaml.cs:316`、`ActivateSection.xaml.cs:201`；SM 段实跑覆盖 |
| AL-003 | 接口入参/返回字段 vs 前端字段 | PASS | `EngineApi.Stacks.cs` DTO（`StackDetail`/`StacksList`/`StackMarketItem`/`StackMarketDetail`/`StackRemoveResult`/`StackInstallResult` 等）与 `server.js:576-748,795-890` 响应字段对应；`ProfilesResult.MissingStacks` 对 `listProfiles`、`ProjectOverviewRow.MissingStacks:null` 对 `/api/overview` 行；GUI/CLI 测试逐字段断言 |
| AL-004 | 枚举值前后端一致 | PASS | §2.1 枚举：`location` project/library/legacy、`source` official/community/local/legacy、`origin` project/library/engine、`minEngineVerdict`、install/update/remove `status`、关联 `why`；`core.js:759-794`、`server.js:901-918`、`StacksViewModel.cs:103-118`、`IncubateWizard.xaml.cs:28-34`、`ActivateSection.xaml.cs:250-252` 一致 |
| AL-005 | 错误码前端可识别 | PASS | E-STK-1~15 归属按 §2.3（实现侧 E-STK-1~4、6~15，E-STK-5 按设计仅降级为 warn，见 §5/D-SM-10 与 11-impl §3-7）；`engine-cli.js:153-185` 退出码（11/12/13/14→2，其余 E-STK→3）、`--json` 输出 `{ok:false,error:{code,message}}`；`server.js` 状态映射（404/400/403/502/200 refused）；D-SM-11 短句 60 行逐字一致；WinUI 原样显示服务端短句，SM-11/SM-13 实测 refused/404/502 逐字一致 |

## 5. 设计决策 D-SM-1~18 落地逐条核对

| 决策 | 判定 | 证据（文件:行 / 实跑 / 架构事实） |
|------|------|-----------------------------------|
| D-SM-1 总体范围与三块结构（独立栈仓 + 本地栈库 + 去内置；三层解析） | PASS | 三层解析：`core.js:130-149`（resolveStackFile 项目→库→legacy）、`:154-169`（srcRootFor）、`:172-187`（resolveAssetAbs）、`:197-248`（readManifests 合并顺序 project→library→legacy）、`:252-289`（readStackInventory）、`:291-306`（resolveStackDir）、`:446-470`（canonicalSrc）、`:759-794`（listProfiles origin/location）；`ls profiles` → 目录不存在；栈仓已建成（§7.5）；`stack-market.js:13-17` 常量唯一定义（grep 仅此 2 行） |
| D-SM-2 独立栈仓（public/MIT/结构/badge/MAINTAINERS/常量单点） | PASS | `gh repo view` → `visibility:PUBLIC`、`isPrivate:false`、`isFork:false`、`isEmpty:false`、`defaultBranchRef.name:"main"`、`licenseInfo.key:"mit"`；`git ls-files` 105 = 96 栈文件 + 9 仓库文件（LICENSE/README/CONTRIBUTING/MAINTAINERS/index.json/3 scripts/CI）；README `:3-4` 两枚徽章；MAINTAINERS 登记 `@xyztony999`；LICENSE MIT（Copyright (c) 2026 Xinyi Zhang） |
| D-SM-3 元数据契约（profile.yaml 可选字段 + index.json schema） | PASS | 脚本核对 15/15 个 `profile.yaml` 各含 6 项元数据（`description`/`author: xyztony999`/`maintainers: [xyztony999]`/`version: 1.0.0`/`tier: official`/`min_engine: 1.2612.3`）；`index.json`：schemaVersion 1、repo 正确、15 栈、96 文件、447,711 字节、每项 13 字段（含 `apiVersion:1`）、按 name/path 升序、sha256/大小逐文件复算 0 错、无 `generatedAt`（`scripts/validate.mjs:384` 报多余字段）；引擎 C-01 可选元数据出现才校验：`core.js:931-954`；`stack-scaffold.js:122` 生成 `version: 0.1.0` + 可选 author（`gitUserName :45`） |
| D-SM-4 栈仓校验/CI/兼容规则 | PASS | `scripts/validate.mjs`（契约/元数据/文件/索引，禁隐藏/符号链接/子模块、扩展名 `.md/.yaml/.json`、2MiB/200/5MiB）；实跑 `validate.test.mjs` 64/64、`validate.mjs` 15 栈 96 文件 447,711 字节、`build-index --check` 一致；`.github/workflows/validate.yml:25` `ENGINE_REF: v1.2612.3`，`:54-59` 不存在时回退 `main` 并 `::notice::`，engine-contract 逐栈 `check` 接受 PASS/WARN；GitHub 运行 `51821958955`（push/main/`a3c181b`）success；引擎 `minEngineVerdict`：`stack-market.js:99-106`；`v1.2612.3` tag 尚未打，CI 实际回退 `main`（10-impl §7-1 如实登记） |
| D-SM-5 15 栈迁移 | PASS | 15 个栈目录名 = `index.json` 名单（脚本核对 true）；96 文件、无隐藏文件/符号链接（`find stacks -name ".*" -o -type l` 空）；无 `.gitkeep`；`profile.yaml` 元数据齐；迁移字节口径差异如实登记（Git blob 444,201 vs 工作区 444,230，元数据后 447,711，10-impl §2.1/§7-7）；引擎仓 `profiles/` 已删（97 个 D 文件）；`engine-manifest.json` ownership.engine 9 条无 `profiles/` |
| D-SM-6 引擎仓去内置 + core 改造 | PASS（观察项 I-5：本地忽略构建目录被 pack 一并复制） | `engine-manifest.json` version 1.2612.3、ownership.engine 9 条、note 改写；`pack.js` 去 `profiles/<n>/` 映射（实跑 `pack --target payload` 顶层为 `agents/commands/engine/engine-manifest.json/LICENSE/rules/skills`，无顶层 `profiles/`；但递归扫描发现 `payload/engine/gui-winui/bin/.../publish/engine-root/profiles`——来自本机 gitignored 的 2026-12-12/13 旧 publish 目录，见 §10 I-5）；`EngineGuiWinUI.csproj:33` `<Version>1.2612.3</Version>`、`:81-86` 闭包只含 manifest/cli package+lib/gui server+lib/doc-center（无 profiles、无 .claude）；`build-winui.yml:102` 仅 `engine-root/engine/doc-center`、`:107` 禁 `engine-root/profiles`；`smoke.ps1:77-78` 断言（实跑 `[ok]`）；`core.js:33-45` validateRoot 接受 `.claude/`、`profiles/`、`engine-manifest.json`；`checkProfile` `opts.library` `:893-896`；`activateCombo :1251` 经 `resolveAssetAbs` 挂库资产；`syncMounts :1432`；`doctor :503`；工作流 `pipeline-generic.dwf.ts:35` 注释与 `:151` RESOLVER 调 `core.resolveStackFile`；`05-workflow-adapter.md:84` 同步；`pipeline-generic.test.js` 3 例（库/项目优先/legacy/缺栈非 0） |
| D-SM-7 本地用户栈库 | PASS | `stack-store.js:28-37`（`APE_STACKS_DIR` 绝对路径优先，非法 E-STK-9，否则 `~/.ai-project-engine/stacks`）；`installed.json` schemaVersion 1 原子写（`:185-198`）、容错读（`:155-177` 缺失→local、损坏→降级+metaError）、写严格（`:179-183` E-STK-8）；`scanLibrary :203` 跳 `.` 开头目录；锁 `acquireLock :247`（`wx`、`{pid,ts}`、10min 陈旧可破、E-STK-9）；`withLibraryLock :547` 取锁→恢复→执行；CLI 测试隔离 `engine/cli/test/isolate-home.js`（require 时重定向 USERPROFILE/HOME）+ 9 个测试文件引用 + `APE_STACKS_DIR`；GUI 测试 `fakeHome`；`stack-scaffold.js:137-144` 落 `<baseDir>/<name>` |
| D-SM-8 下载/安装/更新协议 | PASS | 常量/头部/超时/重试：`stack-market.js:13-17,122-127`（UA `engine-cli/<ver>`、`Accept:*/*`、无 Authorization/Cookie）、`:129-158`（索引 10s/文件 15s、网络/5xx 重试 1 次 300ms、4xx 不重试）；索引校验 `:164-199`（schema/字段/name 正则/path/files 安全）；缓存 `:226-236`（60s、失败不缓存、refresh 强制）；下载 `:250-312`（并发 4、逐文件 size+sha256、落盘复验、文件集比对、路径包含、失败清暂存）；路径安全 `stack-store.js:113-152`（白名单/段数≤8/禁隐藏/扩展名/2MiB/200/5MiB）；`downloadAndCommit :315-390`（竞态重取 index 一次、min_engine E-STK-14、unknown + `W-STK-MINENGINE`）；`commitStaged :578-650` 固定顺序「备份旧目标→原子写标记→换入→原子写 installed→清备份/标记」+ 显式错误回退不补提交；`recoverLibrary :355-544` 状态机逐状态（T/M/O/I、补提交、回滚、绝不删目标、孤儿备份、元数据损坏安全还原、>1h 清理、幂等）；测试 `stack-store.test.js` 18 块（恢复①~⑩ + 显式错误 4 例 + 锁/路径/原子写等）与 `stack-market.test.js` 8 块覆盖重试/校验/无残留/预置 staging 恢复 |
| D-SM-9 删除语义与关联校验 | PASS | 真删：`stack.js:522-595`（`readInstalledStrict`→缺 `--yes` E-STK-15 分 source 文案→`findAssociations`→refused `{status,code:'E-STK-13',projects,warnings}`→`withLibraryLock` 内 `removeInstalledFromDisk`）；legacy→E-STK-4 `cli.stack.legacyReadOnly`；API `server.js:691-748`（缺 yes 400、legacy 400、404、refused 200、成功 removed/reinstallable）；关联口径 `stack.js:90-170`（local-shadow/unreadable 仅 warning；active/depends/mounts 阻止；registry 延迟 require）；CLI/GUI 测试断言 refused/成功/legacy/404；WinUI 确认文案区分、拒绝 InfoBar + 阻止面板 + 项目链接、legacy 隐藏删除钮（`StackDetailPage.xaml.cs:204,207,569-621`）；SM-09/10/11 实跑 `[ok]` |
| D-SM-10 CLI `stack` 子命令、`/stack` 命令 | PASS（第 1 轮 W-1 已修） | 七动词分发 `engine-cli.js:359-387`；实现 `stack.js:265/353/424/458/522/597/603/690`；`forget` 弃用别名 `:597` 带 `deprecated/deprecatedNote`；退出码/E-STK-1~15：`engine-cli.js:153-185`（`STACK_EXIT_2` 11/12/13/14→2，其余 E-STK→3；`--json` 所有错误 stdout `{ok:false,error:{code,message}}`；refused 报告 exit 2）；`delete`/`uninstall` 别名 `:362-365`；`/stack` 文档 `.claude/commands/stack.md` 七动词/缺栈排障/E-STK 表/`forget` 弃用；`scaffold` 落库 + 库上下文 check + 不写 ownership；`adopt` move + `.archived/profiles/<name>-<ts>` + 链内 refused + 库内同名 E-STK-6；CLI 165/165 覆盖 |
| D-SM-11 本机服务 API 契约与短句 | PASS | 端点见 §4 AL-001；既有端点改造：`GET /api/stacks`（`:576` 含 `engine.stacksDir`/新字段/`metaError`/顶层 `missing`）、`GET /api/stacks/:name`（`:596` `files` 逻辑前缀/`engineProjectId:null`）、`POST /api/stacks`（`:751` 落库+installed.json+库上下文 check）、`GET /api/engine/catalog`（`:896` `origin:'library'|'engine'` + `location`/`source`/`author`/`version`）、`POST /api/projects/wizard`（`:922` 空库 `srv.wizard.stackCheckNoStacks`，非空 `stackCheckFailed`，去掉 `if (catalog.length)` 跳过）、`/profiles`（`:445`）、`/overview`（`:473-505` `missingStacks`）；新栈文件层 `engine/gui/lib/stack-files.js`（`normalizeRel :19` 拒穿越/隐藏/绝对路径、`readStackFile :64` 仅 `.md/.yaml/.json`+512KB+md 渲染、`writeStackFile :96` 仅 local `.md` 原子写）；D-SM-11 60 行短句脚本比对 `zh-CN.js`/`en.js`：58 行逐字一致，`cli.stack.usage`（设计行为概括+内嵌转义）与 `cli.stack.legend`（markdown 反引号写法）为格式差异，语义/取值一致；i18n keyset 测试通过 |
| D-SM-12 WinUI 两段式技术栈页 + 广场详情页 | PASS | `StacksPage.xaml` 两分段/缺栈面板/广场搜索-层筛选-刷新-态区-网格-卡；`StacksPage.xaml.cs`：切段仅切 Visibility、`CaptureState :43`、`OnNavigatedTo :65`、首次入广场才加载 `:170,202-232`、本地过滤/刷新/重试 `:247-290`、整卡/内层按钮分流 `:295-310`、安装更新统一 `InstallStackAsync`、缺栈行一键安装 `:134-155`；`StacksViewModel.cs:90-118` `BuildChips` 固定序 layers→env→assets→author（有才加）→version→source、`MarketCardVm`/`FilterMarket`；`StackMarketDetailPage.xaml.cs` `WindowTitle :44-45`、四态 `:53,80,180`、只读 `CanEdit=false :276`、仓库链接 `:390-391`、安装/更新 `:332`；`NavigationRegistry`/`MainWindow` 新导航；SM-01…SM-07 实跑 `[ok]` |
| D-SM-13 已安装详情、删除/拒绝、新建与编辑边界 | PASS | `StackDetailPage`：移除注册面板（grep `StackDetailNotRegistered/RegisterBtn/PickFile/OnRegisterClick/_engineProjectId` 0 命中）；始终 `FileViewPane`；读写走 `GetStackFileAsync/SaveStackFileAsync`（`:375,455,479`）；`ReadOnlyHint :207`（非 local 显示）；`RemoveBtn :204`（legacy 隐藏）；删除确认区分 local/official `:569-571`、`removed` 提示+回列表 `:581-582`、`refused` Warning InfoBar `:589` + 阻止面板 `:621`、错误兜底；向导落本地库（`StackWizardViewModel.cs` 注释同步、串表改值）；`IncubateWizard.xaml.cs:28-34` 按 origin 取 `AddWiz.LegacyStack`/`AddWiz.BundledStack`；7 个旧串表键已删（脚本确认 zh/en 均不存在）；SM-08/09/10 实跑 `[ok]` |
| D-SM-14 缺栈提示四处 + 一键安装 | PASS | 检测口径 `core.js:474-499`（active/depends/mounts，不联网），`listProfiles :759` 带 `missingStacks`，`doctor :503` 带 `activation.missingStacks`；`/profiles` `server.js:445`、`/overview :482-500`、`/stacks` `missingAggregate` 均返回；项目列表卡 `ProjectListViewModel.cs` + `ProjectListPage.xaml`（`ProjectCardMissingStacks` 文本无按钮）；项目详情 `ProjectDetailPage.xaml.cs:301-340`（逐个安装、首败停、成功 toast + `RequestRefresh(StackInstalled)`、合并规则 `:286-296`）；激活区 `ActivateSection.xaml.cs:171-205`（`ActivateMissingRow`、成功 `LoadAsync`、`SetRow` 对 StackInstalled 重取 `:105`）；技术栈页 `StacksPage.xaml.cs:134-155`；失败态 InfoBar 服务端短句；SM-12/SM-13 实跑 `[ok]` |
| D-SM-15 WinUI 文案与 `check-res-keys` 过关方式 | PASS | 脚本解析 D-SM-15 表：**69 行 = 62 新 + 7 改**，与 `Strings/{zh-CN,en-US}/Resources.json` 逐字比对 **0 偏差**；7 个删除键不存在；两语言各 **585 键**且 keyset 相等；`check-res-keys.mjs` 实跑 `585 键成对 · 14 条规则通过` exit 0；`ZH_NATIVE_ONLY` 追加 67 条（diff 68 个键含既有 `StackWiz.PathPreview` 出处更新；`PageStacks.MarketRefresh` 不在白名单走 R6）、`KEY_PREFIX` 含 `StackMarket`；R9/R5 反向验证记录见 12-impl §2 #6/#7 |
| D-SM-16 打包/发版/CI 与 DR-03 文档同步 | PASS（2 条非阻断建议见 §10） | `RELEASING.md`：`:7` 去 `profiles/**` 补 `engine/cli/package.json` + 独立栈仓句 + 不新增 `.claude/**`、`:15,18,24,62,79,92` 闭包去 profiles、`:33-39` 新增「技术栈仓库（独立仓）」、`:82` A.7 换栈契约条目、`:108` 失败恢复、`:113-114` 安装升级口径；CI/脚本：`build-winui.yml:102,107`、`deploy-website.yml:19` 触发改 `website/data/stacks.json`、`smoke.ps1:78,155`、`smoke-ui.ps1:8,11,18,68` `-SmOnly`；DR-03 清单逐项 grep 命中（README/README.en/engine README/手册 02·03·04·06·08/05·07·03·02 规格/.claude commands 四份/cli·gui·gui-winui README/CONTRIBUTING/PR 模板/website 快照与脚本）；`website/data/stacks.json` 15 栈 9 字段未忽略；`sync-docs.mjs` exit 0、`pnpm build` exit 0；版本 1.2612.3 五处同步；**W-1**：`engine/cli/README.md:110`、`engine/gui/README.md:82` 测试数 164 过期（实为 165）；**W-2**：4 处过期注释（见 §10） |
| D-SM-17 验证计划（测试矩阵/冒烟/反向/未验证项） | PASS | 6 项门禁 + 栈仓校验本会话实跑（§7.1）；CLI 新增 `stack-market.test.js`（8）/`stack-store.test.js`（18）/`pipeline-generic.test.js`（3）/`isolate-home.js`，GUI 新增 `stack-market.test.js`（11），旧测试改写为新语义（无删除块，见 §7.2）；SM 行表 `Program.cs:13786-13789` SM-01…SM-16、`SeedHomeStacks :441`、`StackMarketStub :434`、`--smonly :1521`；整包实跑 330 ok/0 FAIL、SM 16/16；反向验证仅 ⑦ 两条实测（其余如实列未做）；`14-fix-*.md` 不存在，与 0 轮修复历史一致 |
| D-SM-18 风险、边界与不做的事 | PASS | 无自动联网：`core.js` 的 list/doctor/activate/sync 无网络调用，`stack-market.js` 仅在显式 CLI/API 动作请求；无 token/Authorization（`stack-market.js:122-127` + 测试断言 UA/无 Authorization）；不自动迁移 legacy（只读回退）；`website` 仅 Q13 最小快照改；未做列表（评分/评论/依赖解析/签名/每栈 tag/自动更新等）未实现；文档树 I-3 边界保持（`docs.js` 未改，测试固定） |

> Gate 1 状态说明：v4 复核唯一阻断为 `gui.test.js:44-47` 旧文案断言改写漏项，v1.5 §7.7 已补；实现按新文案改写（`engine/gui/test/gui.test.js:61-62`：断言含 `不是项目仓或引擎根` 且含 `engine-manifest.json`），GUI 92/92 通过，阻断已闭合。目录内无 v1.5 之后的 Gate 1 复核记录（按用户临时规则不暂停等确认）。

## 6. 范围与纪律核对

| 检查项 | 结果 | 证据 |
|--------|------|------|
| 引擎仓无 git commit/push/tag | PASS | `git log --oneline -3` 止于 `7c22536`；`git reflog -5` 首条仍 `7c22536`；`git tag --list` 仅 v1.2612.0~2 与 client-v1.2612.0~2（无 v1.2612.3）；`git diff --cached` 空；`git stash list` 空 |
| `engine/INDEX.md` 未动 | PASS（工作区含主会话既有登记块） | `git diff engine/INDEX.md` 仅新增 `engine-stack-market` 登记条 1 块（status: partial，与设计 `00-decisions.md:16,47,123` 所述主会话已登记一致）；10/11/12/13 实施记录均自述未触碰 |
| 设计历史未改（新记录除外） | PASS | `git status --porcelain engine/design` → 仅 `?? engine/design/engine-stack-market/`；既有 `engine/design/**` 无修改 |
| 无敏感信息（ER-05） | PASS | 对 197 个改动/删除 + 15 个未跟踪路径扫描 `ghp_/github_pat_/sk-/AKIA/BEGIN PRIVATE KEY/password=/api_token=` 0 真实命中；`.gitignore` 忽略 `.wrangler/`，`git ls-files .wrangler` 为空；无 `.env/.pem/.key` 进入状态；栈仓扫描 0 命中；测试 stub 为 loopback |
| ER-01/ER-02（叠加/槽位/📎） | PASS | 设计/实施记录/修复记录/本报告均有文件级 📎 声明；新增示例处带 📎（`engine/03-extension-guide.md`、`.claude/commands/stack.md`、`engine/manual/06-stacks.md`、栈仓 README/CONTRIBUTING/MAINTAINERS）；owner/repo 常量仅 `stack-market.js:13-14`；`engine/` 内新增/改动源码无 profile 专名（grep 0 命中；`smoke-ui` 夹具名为设计 D-SM-17.4 指定）；无 `if profile ==` 型分支 |
| ER-04（人话文案） | PASS | D-SM-11 60 行与 D-SM-15 69 行逐字核对通过；新增批次 zh/en 文案无全角感叹号、无空洞夸赞/「操作成功」类系统腔；emoji 命中仅 12 条既有 `cli.doccenter.*`/`cli.check.c11.pending` 诊断串（非本批）；提示均说结果与下一步（如 `E-STK-1 本地栈库已存在同名栈：{n1}——换名，或先删除它`） |
| DR-03（功能调整同步文档） | PASS（W-1/W-2 为非阻断小项） | D-SM-16 清单逐项 grep 命中（§5 D-SM-16）；8 处额外同步见 13-impl-docs §6，范围合理（同一失真的「随发」表述修正）；W-1 测试数差 1 处×2 文件、W-2 注释 4 处 |
| 栈仓只包含设计允许内容 | PASS | 105 跟踪文件 = 96 栈文件 + 9 仓库文件；`find stacks -name ".*" -o -type l` 空；无 `.gitkeep`/`.mimosa`/node_modules；工作区 `git status --short` 干净；`verify` 脚本与测试全部通过 |
| 改动不越界 | PASS | `git status --porcelain` 计数：97 `D`（全为 `profiles/**`）、85 `M`、15 `??`；逐项归类：`engine/cli/**`、`engine/gui/**`、`engine/gui-winui/**`、`engine/workflows/pipeline-generic.dwf.ts`、`engine-manifest.json`、`.github/workflows/{build-winui,deploy-website}.yml`、`.github/{ISSUE_TEMPLATE/bug_report.yml,PULL_REQUEST_TEMPLATE.md}`、`.claude/commands/{stack,profile,validate,feature}.md`、文档群（README*/README.en/RELEASING/CONTRIBUTING/manual 02·03·04·06·08/02·03·05·07 规格/cli·gui·gui-winui README）、`website/**`（Q13）、`engine/INDEX.md`（主会话既有）；未改 `.claude/rules`、`.claude/skills`、其它设计归档、闭包外文件 |

## 7. 门禁与测试细目

### 7.1 本会话亲自执行的门禁（命令与实跑结果）

| # | 命令（本会话实跑） | 结果 | 退出码 |
|---|--------------------|------|--------|
| 1 | `cd engine/cli && node --test` | `# tests 165 / # pass 165 / # fail 0`（≈7.1s） | 0 |
| 2 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`（≈3.6s） | 0 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过` | 0 |
| 4 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | `已成功生成。 0 个警告 0 个错误` | 0 |
| 5 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | `冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立。`；含 `[ok] 发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）`、`[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）` | 0 |
| 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（整包） | `smoke-ui 通过`；330 `[ok]` / 0 `[FAIL]`；`SM 段结束：过 16，败 0，用时 46s`；SM-12/SM-15 均 `[ok]` | 0 |
| 7 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` | `已成功生成。 0 个警告 0 个错误` | 0 |
| 8 | 栈仓 `node scripts/validate.test.mjs` | `# tests 64 / # pass 64 / # fail 0`（≈1.6s） | 0 |
| 9 | 栈仓 `node scripts/validate.mjs` | `校验通过：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 10 | 栈仓 `node scripts/build-index.mjs --check` | `index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 11 | `gh repo view xyztony999/ai-project-engine-stacks --json ...` | `PUBLIC` / `isPrivate:false` / `isFork:false` / `isEmpty:false` / `main` / `mit` | 0 |
| 12 | `gh run list --repo xyztony999/ai-project-engine-stacks --limit 5 --json ...` | 运行 `51821958955`（`push`·`main`·`a3c181b`·`validate`）`conclusion:"success"` | 0 |
| 13 | `gh api repos/xyztony999/ai-project-engine-stacks/branches/main/protection --jq ...` | `checks:["validate","engine-contract"]`、`strict:true`、`reviews:1`、`force:false`、`del:false` | 0 |
| 14 | `node engine/cli/bin/engine-cli.js pack --target payload --out <tmp> --json` | exit 0；payload 顶层为 `agents/commands/engine/engine-manifest.json/LICENSE/rules/skills`（无顶层 `profiles/`）；递归 `find` 命中 1 处 `payload/engine/gui-winui/bin/.../publish/engine-root/profiles`（本地 gitignored 旧 publish 目录被 copy-tree 带入，见 §10 I-5） | 0 |
| 15 | `node website/scripts/sync-docs.mjs` | `[sync-docs] 完成：17 篇文档、15 个技术栈、5 个资源` | 0 |
| 16 | `cd website && pnpm build` | `build complete in 3.58s.` | 0 |
| 17 | 手工 CLI 别名（隔离临时 `APE_STACKS_DIR`/home） | `stack delete <name> --yes --json` → exit 0 `status:"removed"`；`stack uninstall nope --yes --json` → exit 3 `E-STK-7`；`stack bogus --json` → exit 3 `E-STK-USAGE` | 0/3/3 |
| 18 | D-SM-11 / D-SM-15 表对字典脚本比对 | D-SM-11 60 行（58 逐字 + 2 格式/描述差异）；D-SM-15 69 行（62 新 + 7 改）0 偏差；zh/en 各 585 键 keyset 相等 | 0 |
| 19 | 栈仓 index 复算脚本 | 15 栈 96 文件 447,711 字节，逐文件 size+sha256 0 错；profile.yaml 元数据 15/15 | 0 |

未由本会话实跑：`dotnet restore --locked-mode`（未跑；构建走既有还原缓存，无 `packages.lock.json` 改动）、`smoke-ui.ps1 -SmOnly`（本轮只跑整包；第 1 轮报告有 `-SmOnly` 16/16 记录）、`--p5only`/`--p6only` 单跑、反向验证 ①a/①b/②~⑥/⑧~⑫（需旧发布目录或临时改产品代码，实施记录标未做）、真实网络访问 `raw.githubusercontent.com`、栈仓 PR 触发与分支保护拒绝实测、`gh` 检查之外不访问远端。

### 7.2 CLI / GUI 测试数量与新增覆盖、反向抽查

- **CLI**：`node --test` → **165 tests / 165 pass / 0 fail**。`git HEAD` 基线 119 个 `test()` 块 → 当前 163 个块（+44：新文件 `stack-market.test.js` 8、`stack-store.test.js` 18、`pipeline-generic.test.js` 3 共 29；改写文件 `stack.test.js` 1→7、`cli.test.js` 10→11、`combo.test.js` 8→9、`use.test.js` 21→22、`check.test.js` 18→21、`doctor.test.js` 18→20、`pack.test.js` 6→7、`yaml.test.js` 12→12）；另 `node --test` 把 `test/helper.js` 与 `test/isolate-home.js` 各计 1 条（无断言），故 `# tests 165 = 163 + 2`。新增覆盖：search/install/update/remove/forget、stub 头（UA/无 Authorization）、校验和/坏 index/穿越/隐藏/超大 E-STK-12 无残留、404/500/断连重试、min_engine E-STK-14 与 unknown 警告、预置 staging 恢复、非项目 cwd、本地库 10 例崩溃恢复 + 4 例显式错误、RESOLVER 本地库/项目优先/legacy/缺栈。
- **GUI**：`node --test` → **92 tests / 92 pass / 0 fail**（HEAD 81 → 92）；新增 `stack-market.test.js` 11 块覆盖 `/api/stacks` 字段/空库/missing/metaError、文件端点边界、POST 落库/E-STK-1 中英、remove 四态、update 四态、广场列表/缓存/refresh/502、详情/文件预览校验、install 全分支、unknown minEngine、catalog/wizard（含空库 `srv.wizard.stackCheckNoStacks`）、docs 树边界。
- **没有为过门禁而删断言/删测试块**：`git diff` 中旧测试标题被改写（9 条：`cli.test.js` 2、`combo.test.js` 1、`stack.test.js` 1、`use.test.js` 1、`yaml.test.js` 2、`gui.test.js` 1、`improvements.test.js` 1），无测试块被删除而未替换；被删的旧断言均为旧语义（`bundled`/`ownership.engine`/写引擎根/`不是引擎仓`/`origin==='engine'`），对应新语义断言已在同文件或新文件落地（如 `gui.test.js:61-62`、`:223-224`；`stack.test.js` 新 E-STK-1/6/15/13 断言；`improvements.test.js:280` E-STK-1 新文案）；无新增 `skip`/`todo`（仅 3 处既有 symlink 环境跳过，HEAD 中已存在）。
- **反向验证与修复记录**：`12-impl-winui.md` §2 #6/#7 记录了 2 条串表反向验证（临时硬编码中文 → R9 exit 1；临时去掉白名单 → R5 exit 1，还原后 585 键通过）；其余 ①a/①b/②~⑥/⑧~⑫ 在 12-impl §4/§5-1 明确列为**未做**；目录无 `14-fix-*.md`，与「compile 0 轮 + gate 0 轮 + docs 后修复 0 项」一致；第 1 轮 Gate 2 修复记录为 `02-gate2-fix-1.md`。

### 7.3 smoke.ps1 / smoke-ui.ps1 细目

- `smoke.ps1`（本会话实跑，exit 0）：`[ok] 发布闭包无 engine-root/profiles`（`:78`）、`[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]`（`:155`）、`[ok] settings.ok=true（engine-cli 版本 1.2612.3）`、强杀回收与日志负面断言全过。
- `smoke-ui.ps1` 整包（本会话实跑 1 次，exit 0）：日志 506 行，330 `[ok]` / 0 `[FAIL]`；段结实读：P5 75 行（过 62 / 败 0 / 不覆盖 13，112s）、P6 34/34（29s）、PM 29 行（过 26 / 败 0 / 不覆盖 3，52s）、OS 30/30（31s）、UC 15/15（44s）、SM `过 16，败 0，用时 46s`；SM-12 与 SM-15 的缺栈断言含新版 `WaitUntil(NameIs(...))` 并通过；en 泄漏/越界扫描 0 命中。与 `12-impl-winui.md` §2 #10、`02-gate2-fix-1.md` §3 的 330/0、SM 16/16 数字一致。第 1 轮的 SM-12 瞬态失败未在本轮重现（单次整包不能证明竞态根除，但根因处已改为等待重试）。

### 7.4 栈仓核对（D-SM-2~D-SM-5）

- 远端 `xyztony999/ai-project-engine-stacks`：`PUBLIC`、MIT、`main`、非 fork、非空；本地 `git log` 仅 `a3c181b`，remote 一致，工作区干净；CI 运行 `51821958955`（push·main）success；分支保护 `validate`+`engine-contract` 必过、strict、PR 1 人审核、禁 force push/删除（只读回读，未做拒绝实测，10-impl §7-3 已登记）。
- 内容：105 跟踪文件 = 96 栈文件（81 `.md` + 15 `.yaml`）+ 9 仓库文件；15 栈名单与 `index.json` 完全一致；`profile.yaml` 15/15 含 6 项元数据；`index.json` schemaVersion 1、repo 正确、entry 13 字段、`apiVersion:1`、`minEngine:1.2612.3`、`tier:official`、`version:1.0.0`、files 按 path 升序、无 generatedAt；`scripts/validate.mjs` 文件面/索引面校验齐全；CI `ENGINE_REF: v1.2612.3`（`:25`）与回退 `main`（`:54-59`）；`ENGINE_REF` tag 尚未在引擎仓存在（`git tag --list` 无 v1.2612.3），CI 实际按设计回退 `main` 跑通并如实登记。

## 8. 文档同步（D-SM-16 清单 + 版本基线 + 过期表述）

- **D-SM-16.1 `RELEASING.md`**：`:7`、`:15`、`:18,24,62,79,92`、`:23`、`:33-39`、`:82`、`:108`、`:113-114` 实读全部落地（含独立栈仓小节、A.7 栈契约条目、失败恢复替换、安装升级口径补本地栈库/两段式）。
- **D-SM-16.2 CI/脚本/网站**：`build-winui.yml:102,107`；`deploy-website.yml:19` 触发 `website/data/stacks.json`（无 `profiles/*/profile.yaml`）；`smoke.ps1:78,155`；`smoke-ui.ps1:8,11,18,68` `-SmOnly`；`website/scripts/sync-docs.mjs` 读快照（无 `readdirSync(profiles)`；实跑 exit 0）；新增 `website/scripts/update-stacks-data.mjs` 与 `website/data/stacks.json`（15 栈 9 字段，未忽略）；`website/README.md` 同步；`pnpm build` exit 0（本会话实跑）。
- **D-SM-16.3 DR-03 清单**：README.md / README.en.md（版本 1.2612.3、架构图/组成表/特性/技术栈链接、删 15 栈表）、engine/README.md、manual 02·03·04·06·08、05-workflow-adapter、07-profile-command-spec（v2.5）、03-extension-guide、02-profile-spec（v2.7）、`.claude/commands/{stack,profile,validate,feature}.md`、cli/gui/gui-winui README、CONTRIBUTING、PR 模板、website 内容与配置——逐项 grep 关键标记全部命中（§5 D-SM-16）。
- **版本基线**：`engine-manifest.json` `engine.version=1.2612.3`；`engine/cli/package.json` 1.2612.3；`engine/gui/package.json` 1.2612.3；`EngineGuiWinUI.csproj:33` 1.2612.3；README/README.en 徽章与版本节、RELEASING §二、gui-winui README 1.2612.3。`grep 1.2612.2` 仅剩 `engine/cli/test/release.test.js:134`（版本推算测试期望）与设计/复核历史记录。
- **过期表述扫描**：用户可见文档（README/RELEASING/manual/规格/commands/README/website 源）无「随发栈/engine-root/profiles/引擎随发」残留（仅历史记录 `engine/02-profile-spec.md:307,310`、`engine/INDEX.md:20,134`、design 归档、否定句「不含/不得存在 profiles/**」、生成的 `website/content/reference/profile-spec.md` 拷贝，设计明确保留/属历史）。**W-2**：仍有过期「随发栈」在 4 处代码注释（见 §10）。**W-1**：两处 README 的 CLI 测试数 164 过期（见 §10）。

## 9. 未验证项如实核对（是否被冒充成已验证）

| 实施记录中的未验证项 | 记录位置 | 核对结果 |
|----------------------|----------|----------|
| 真实网络手动「广场加载 + 安装官方栈」未做 | 10-impl §7-6、11-impl §3-1、13-impl §8-1 | 如实；测试用本地 stub/loopback；本报告也未访问真实 raw |
| 15s 单文件超时未实际等待 | 11-impl §3-2 | 如实；用断连/500 覆盖重试与 E-STK-11 |
| `ENGINE_REF=v1.2612.3` 尚无 tag，CI 回退 `main` | 10-impl §7-1 | 如实；`git tag --list` 无 v1.2612.3；CI run 记录回退后 success |
| PR 触发未实跑；分支保护拒绝未实测 | 10-impl §7-2/3 | 如实；本报告只回读保护配置 |
| 反向验证 ①a/①b/②~⑥/⑧~⑫ 未做 | 12-impl §4/§5-1 | 如实（仅 ⑦ 2 条记录可查） |
| `--p5only`/`--p6only` 未单跑；`Slow`/`BadPayload`/`BadIndexPath` stub 模式未单独断言 | 12-impl §5-2/5-4 | 如实；本轮只跑整包 |
| `stack remove` 崩溃窗口未列入恢复用例 | 11-impl §3-8 | 如实（D-SM-8.4 状态机针对 install/update） |
| GUI `engineRoot` 热切换与静态库 require 说明 | 11-impl §3-9 | 如实注记 |
| `update-stacks-data.mjs` 在线路径未实跑 | 13-impl §8-1 | 如实；本轮只跑离线 `sync-docs` 与 `pnpm build`（未跑 update 脚本在线） |
| `dotnet restore --locked-mode` | 第 1 轮报告 §0.1 | 本会话未跑（如实说明，未冒充） |
| `06-03` 表口径差（D-08 文案键 `cli.doctor.probeSrcMissing` 未列入 D-SM-11 逐字表） | 11-impl §3-6 | 如实登记，zh/en 成对，i18n 测试通过 |
| `E-STK-5` 无抛错路径（按设计降级为 `W-STK-MINENGINE`） | 11-impl §3-7 | 如实；字典键保留，测试覆盖 unknown 放行+警告 |
| 各实施记录自称的门禁数值 | 10/11/12/13 §2/§7 | 本报告独立复跑并得到相同数值（CLI 165 gated 由 164+1 别名用例；GUI 92；check-res-keys 585/14；build 0 警 0 错；smoke exit 0；smoke-ui 整包 330/0、SM 16/16） |

未发现把未验证项写成已验证、或把 stub 结果写成真实网络结果的情况。

## 10. 发现项

### W-1（本轮，文档同步，建议修复）两处 README 的 CLI 测试数停留在 164

- **证据**：`engine/cli/README.md:110` `cd engine/cli && npm test    # node --test，164 例（…）`；`engine/gui/README.md:82` `cd engine/cli && node --test  # 164 例（…）`。本会话实跑 `cd engine/cli && node --test` → `# tests 165 / # pass 165 / # fail 0`；第 1 轮 W-1 修复在 `engine/cli/test/stack.test.js:303` 新增 1 个测试块（HEAD 基线 119 → 163 块，node 计数 165）。
- **影响**：文档中的测试数量与实际差 1（DR-03 文档同步的细节一致性；不影响功能/门禁）。
- **修复建议**：把两处「164 例」改为「165 例」。
- **严重度**：WARN（非阻断）。

### W-2（本轮，注释措辞，建议修复）4 处代码注释仍写「随发栈」

- **证据**：`engine/gui/test/improvements.test.js:4`（「断言中的栈名为引擎仓现存随发栈的实名依赖」——去内置后引擎仓已无栈）；`engine/gui-winui/tools/smoke-ui/Program.cs:2415`（「业务档案 + 四个随发栈」）、`:3089`（「四个随发栈都在 depends 里」）、`:9491`（「随发栈标题是 profile.yaml」）。均为注释/诊断文案，不在断言或 UI 路径上（第 1 轮 I-1 遗留）。
- **影响**：仅注释可读性与事实准确（实际夹具为隔离 home 本地栈库里的 3 枚夹具栈 + 既有段使用名），不影响运行/门禁。
- **修复建议**：改为「本地栈库夹具栈 / 4 个旧段夹具栈」等准确措辞（保留 `improvements.test.js:4` 的 📎 声明以免影响 C-09）。
- **严重度**：WARN（非阻断）。

### 观察项（不阻断）

- **I-1（历史记录保留）**：`engine/02-profile-spec.md:307`（v2.4 历史行）、`:310`（v2.7 说明「不再随发栈」）、`engine/INDEX.md:20,134`（主会话历史 note）、`engine/cli/README.md:92`（2026-09-25 实测历史句）含「随发/内置栈」字样，属历史记录，按设计 I-6 不改。
- **I-2（设计 444,230 与 Git blob 444,201 差异）**：`10-impl-stack-repo.md` §2.1/§7-7 已如实登记（工作区 CRLF 使 `vue3-engine/profile.yaml` 差 29 字节）；迁移结果 96 文件 447,711 字节（含 6 行元数据）与 `index.json`/validator 一致。
- **I-3（`E-STK-5`）**：按 D-SM-10.3 仅在读引擎版本失败时以 `W-STK-MINENGINE` 警告替代抛错（11-impl §3-7 已登记），实现与设计意图一致。
- **I-4（第 1 轮 I-2~I-5 仍在）**：`updateFromMarket` 无 name 模式只遍历 `installed.json` 条目（无记录目录不进 `skipped`）；`acquireLock` `wx` 后写失败可能留空锁至 10 分钟陈旧；具名 update 在 main 竞态重取 index 为旧版时 `downloadAndCommit` 返回 `already-installed` 而外层覆写为 `updated`；具名 update 不在 index 返回 404 `srv.market.notFound`。均为第 1 轮已记录的非阻断观察，本轮未扩大改动。
- **I-5（本地打包卫生：pack 会复制忽略的构建产物，当前工作区带入旧 `profiles/`）**：`engine/gui-winui/bin/` 与 `obj/` 被 `engine/gui-winui/.gitignore:1-2` 忽略（不进库），但本机存在 `engine/gui-winui/bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/publish/engine-root/profiles`（时间戳 2026-12-12/13，含 4 个旧栈，早于本交付）且 `bin` 641 MB / `obj` 227 MB；`pack.js` 按 `ownership.engine` 的 `engine/` 整树 `copyTree`，`copy-tree.js:8` 只排除 `node_modules/.git/.mimosa/dist/target`，未排除 `engine/gui-winui/{bin,obj}`，故本地 `pack --target payload` 会把旧 publish 目录（含 `profiles/`）与构建产物一起打进 payload。**性质**：非跟踪内容问题（干净检出/CI 无 `bin`/`obj`，源级闭包与顶层 payload 均无 `profiles/`），也非本交付引入（`copy-tree.js` 按 D-SM-6 保持不变）；但 D-SM-5 迁移校验句「`pack --target payload` 的 `payload/` 无 `profiles/`」按递归口径在当前工作区不成立。**注意**：不建议把裸 `bin`/`obj` 加进 `EXCLUDE_DIRS`（会误排除已入库的 `engine/cli/bin/engine-cli.js`），如需修复应按路径限定（如跳过 `engine/gui-winui/bin` 与 `engine/gui-winui/obj`）或打包前清理本机构建目录。

## 11. 总结

**判定：WARN**

- **通过项**：第 1 轮 W-1~W-3 全部修复并复核通过；D-SM-1~18 全部有落地证据（§5）；GR-01~GR-06、AL-001~AL-005 通过；6 项门禁 + 栈仓 3 项校验 + GitHub 侧元数据/CI/分支保护本会话全部实跑通过（§7.1、§7.4）；范围与纪律干净（§6）；文档同步 D-SM-16 清单逐项落地、版本 1.2612.3（§8）；未验证项全部如实登记、未被冒充（§9）。
- **CRITICAL 违规**：0 项。
- **WARN**：2 项（W-1 两处 README 的 CLI 测试数 164 → 165；W-2 4 处过期「随发栈」代码注释）+ 5 条观察项 I-1~I-5（含本地 pack 带入忽略构建目录 I-5）。
- **下一步建议**：按用户临时规则自动修复两条 WARN（两处 README 测试数、4 处注释措辞），修复后复跑 `cd engine/cli && node --test`、`cd engine/gui && node --test`、`node engine/gui-winui/tools/check-res-keys.mjs`（若动注释不影响断言，仍建议最小复跑）并记录；无需重开 Gate 1、无需改栈仓、无需重跑整包 `smoke-ui`（W-1/W-2 不触及 WinUI 构建与运行路径）。
