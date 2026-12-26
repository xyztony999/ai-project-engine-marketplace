# Gate 2 复核记录（第 3 轮 / recheck-2）— engine-stack-market

> 📎 **文件级参考示例（demo）声明**：本文是 `engine-stack-market` 交付的 Gate 2 第 3 轮复核记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`demo-stack`、`sm-old`、`sm-new`、`sm-incompat`、`p5-smoke-*`、`react-vite-web` 等夹具名）、版本号（`0.1.0`、`0.9.0`、`1.0.0`、`9.9.9`、`1.2612.3`）、示例路径、stub 响应与命令行片段一律是中性示例或占位说明，只用于指称断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本文不含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（独立技术栈仓库 · 本地用户栈库 · 技术栈广场 · CLI/API/WinUI/文档） |
| 复核轮次 | Gate 2 第 3 轮（针对第 2 轮 WARN 的 2 条修复 + 全量回归复核） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-1~18、§2/§3/§7） |
| Gate 1 记录 | `01-gate1-report.md`（WARN）、`01-gate1-recheck.md` / `-v2` / `-v3` / `-v4`（均 FAIL；v4 唯一阻断为 `gui.test.js:44-47` 旧子串断言改写漏项，v1.5 §7.7 已补，实现按新口径落地） |
| 前序 Gate 2 | `02-gate2-report.md`（第 1 轮 WARN：W-1~W-3）、`02-gate2-fix-1.md`、`02-gate2-recheck-1.md`（第 2 轮 WARN：W-1/W-2）、`02-gate2-fix-2.md` |
| 实施记录 | `10-impl-stack-repo.md`、`11-impl-backend.md`、`12-impl-winui.md`、`13-impl-docs.md`（目录内无 `14-fix-*.md`，与「compile 0 轮 + gate 0 轮 + docs 后修复 0 项」一致；`02-gate2-fix-1/2` 是按用户临时规则对 Gate 2 第 1/2 轮 WARN 的修复记录，不是实现期修复轮） |
| 扫描路径 | `D:\Project\ai-project-engine`（工作区未提交改动；HEAD `7c22536`，无新 commit/tag）＋ `D:\Project\ai-project-engine-stacks`（独立栈仓 `main`，`a3c181b`） |
| 复核时间 | 2026-12-26 |
| 执行方式 | 只读核对设计/代码/测试/文档/栈仓 + 本会话亲自实跑全部门禁与栈仓校验；除写入本记录外未改任何受版本控制的文件，未做 git 写操作（`sync-docs.mjs`/`pnpm build` 仅重写 `.gitignore` 忽略的生成物 `website/content/stacks.md` 等与 `.vitepress/dist`，`git status` 形态不变） |
| **判定** | **WARN**（0 项 CRITICAL；第 2 轮 W-1/W-2 全部确认已修；本轮 1 条非阻断建议项 W-1 + 8 条观察项，见 §10） |

## 0. 结论先行

1. **第 2 轮 W-1/W-2 均确认修复并实跑验证**（§1）：两处 README 的 CLI 测试数已改 165（全仓除设计/历史外无「164 例」残留）；4 处过期「随发栈」代码注释已改为「本地栈库夹具栈」口径且保留 `improvements.test.js:4` 的 📎 文件级声明；本会话复跑 CLI 165/165、GUI 92/92、`dotnet build` 0 警 0 错。
2. **6 项脚本门禁 + 栈仓 3 项校验 + GitHub 侧核对本会话全部亲自复跑通过**（§7.1）：CLI 165/165、GUI 92/92、`check-res-keys` 585 键/14 条、`dotnet build -c Release` 0 警 0 错、`dotnet restore --locked-mode` exit 0、`smoke.ps1` exit 0（含两条新增断言）、`smoke-ui.ps1` 整包 exit 0（330 `[ok]` / 0 `[FAIL]`，SM 16/16，49s）；栈仓 64/64、`validate.mjs` 15 栈 96 文件 447,711 字节、`build-index --check` 一致；GitHub 侧 `PUBLIC`/MIT、CI 运行 `51821958955` success、分支保护 `validate`+`engine-contract` 生效。
3. **设计 D-SM-1~18 全部有落地证据**（§5）：三层解析与 `validateRoot` 认 `engine-manifest.json`、本地库/下载/校验/路径安全/崩溃恢复状态机、删除关联拒绝、缺栈四处提示与一键安装、WinUI 两段式广场/详情/删除/编辑边界、CLI 七动词 + `delete`/`uninstall` 别名 + `forget` 弃用别名 + 退出码/E-STK-1~15、server 全部 14 组端点与短句（D-SM-11 60 行脚本比对 58 行逐字一致 + 2 行为描述性差异 + `cli.stack.legend` 仅反引号写法差异）、向导空库 E-WIZ-4、catalog origin、工作流 RESOLVER、csproj/build-winui/pack 顶层闭包无 profiles（本地忽略构建产物观察见 I-2）、15 栈迁移（96 文件/无 `.gitkeep`/元数据/index/CI/ENGINE_REF 回退）、版本 1.2612.3 同步。
4. **范围与纪律干净**（§6）：引擎仓无新 commit/push/tag（`git log`/`reflog` 止于 `7c22536`；tag 仅 v1.2612.0~2 与 client-v1.2612.0~2）、无暂存/stash；`engine/INDEX.md` 仅主会话既有登记块；`engine/design/` 仅新增本批次目录；无敏感信息；ER-01/02/04/05 遵守；栈仓 public/MIT 且只含 105 个跟踪文件（96 栈文件 + 9 仓库文件，无隐藏/符号链接），工作区干净。
5. **文档同步：D-SM-16 清单逐项落地、版本基线 1.2612.3、无用户可见过期「随发栈/engine-root/profiles」表述**；但发现 1 条非阻断建议项：
   - **W-1（本轮）**：`engine/cli/lib/dsh-skill.js:56` 的 DSH 技能「意图路由」行仍写旧栈动词摘要 `技术栈管理（list/create/adopt/edit/forget）`——把已弃用的 `forget` 当主动词、漏掉新增的 `search/install/update/remove`（该行会写进生成的 DSH `SKILL.md`，属 D-SM-16 DR-03 列明的 `dsh-skill.js` 同步文件）。非阻断（指向的 `references/commands/stack.md` 已重写，仍能正确路由）。
6. **未验证项如实登记、未被冒充成已验证**（§9）：真实网络手动验收、15s 超时实际等待、反向验证 ①a/①b/②~⑥/⑧~⑫、PR 触发实跑、分支保护拒绝实测、`--p5only`/`--p6only` 单跑、`Slow/BadPayload/BadIndexPath` 单测、`update-stacks-data.mjs` 在线路径等均在实施记录中明确标为未做/未跑。

## 1. 第 2 轮 W-1/W-2 修复复核

| 项 | 第 2 轮问题 | 修复证据（本会话实读/实跑） | 判定 |
|----|-------------|------------------------------|------|
| W-1 | `engine/cli/README.md:110` 与 `engine/gui/README.md:82` 仍写 CLI「164 例」 | 实读两处均已为 `165 例`（`engine/cli/README.md:110`、`engine/gui/README.md:82`）；`grep -rn "164 例\|164例\|# tests 164\|164 tests"`（排除 node_modules/.git/design/dist/bin/obj）→ 0 命中（exit 1）；本会话实跑 `cd engine/cli && node --test` → `# tests 165 / # pass 165 / # fail 0`（exit 0），与 README 一致 | PASS |
| W-2 | 4 处代码注释仍写「随发栈」 | 实读 4 处已改为本地栈库夹具栈口径：`engine/gui/test/improvements.test.js:4`（保留 `📎 全文级参考实现声明`，仍匹配 `core.js` 的 C-09 文件级声明正则）、`engine/gui-winui/tools/smoke-ui/Program.cs:2415`、`:3089`（诊断串）、`:9491`；全仓 grep「随发栈/随发技术栈/引擎随发」仅剩历史记录（`engine/02-profile-spec.md:307,310`、`engine/INDEX.md:20,134`、生成物 `website/content/reference/profile-spec.md:307,310`）与一条说明「不再一律标『引擎随发』」的新注释（`IncubateWizard.xaml.cs:23`）；`cd engine/gui && node --test` → 92/92 通过；`dotnet build engine/gui-winui -c Release` → 0 警 0 错 | PASS |

## 2. 激活链与引擎规则扫描（GR-01~GR-06）

**激活状态**：实读 `.claude/settings.json` 为 `{"env":{"ACTIVE_PROFILE":"","ACTIVE_STACKS":""}}`（纯引擎态）。按 validation SKILL Gate 2 §1/§2「未激活后端栈/前端栈，按激活链组装的栈规则扫描不适用」；引擎机制条目 GR-01~GR-06 与 ER/DR 仍逐条执行。

| 编号 | 检查项 | 结果 | 证据（本会话实读/实跑） |
|------|--------|------|--------------------------|
| GR-01 | 代码提交前必须执行激活层规则扫描 | PASS（引擎机制层；栈规则层不适用） | 对全部改动面逐文件抽查（§5/§6/§8）；6 项主门禁 + 栈仓 3 项校验本会话实跑（§7.1）；工作区无提交，交付尚未入库；无 `if profile ==` 型分支（grep 0 命中），新增源码无栈专名（ER-01 扫描 0 命中） |
| GR-02 | 代码变更必须编译通过 | PASS | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` → `已成功生成。 0 个警告 0 个错误`（exit 0）；`dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` → 已还原（exit 0）；`SmokeUi.csproj` 由 `smoke-ui.ps1` 实跑构建并通过；CLI/GUI 为 Node 脚本，`node --test` 全量通过 |
| GR-03 | 新增/修改接口必须补 E2E 测试 | PASS | 本交付为 CLI + 本机 HTTP 服务 + WinUI（无 Controller 层）。CLI `stack-market.test.js` 8 个多断言块覆盖 search→install→update→remove/forget/refused/legacy→恢复→非项目 cwd；GUI `stack-market.test.js` 11 个多断言块起真实 server 覆盖全部新端点（`:221-950`）；WinUI SM-01…SM-16 走真实窗格/端点并实跑 16/16 |
| GR-04 | 测试代码必须编译通过 | PASS | `cd engine/cli && node --test` 165/165（`# skipped 0 / # todo 0`）；`cd engine/gui && node --test` 92/92；`smoke-ui.ps1` 编译并跑通 SmokeUi；无新增无条件 skip/todo（仅 2 处既有的 symlink 环境 `skip: symlinkUnsupported` 条件用例，本机实际执行、skipped 0） |
| GR-05 | 前后端契约必须逐一对齐 | PASS | §4 AL-001~AL-005；脚本比对 D-SM-11 60 行与 `lang/{zh-CN,en}.js`（58 行逐字 + 3 条为描述/反引号格式差异）、D-SM-15 69 行与 `Strings/{zh-CN,en-US}/Resources.json` **0 偏差** |
| GR-06 | 前后端对齐检查必须在标记前端任务完成前执行并记录结果 | PASS | 本节 + §4 即检查记录；SM 段实跑覆盖 WinUI 新界面 |

## 3. 测试覆盖率

**覆盖率未测（项目未声明门槛）**。实读 `README.md` / `README.en.md` / `RELEASING.md` / `CONTRIBUTING.md` / `engine/cli/package.json` / `engine/gui/package.json` 均无覆盖率门槛声明；按 Gate 2 规则不报数、不自行定硬指标。

## 4. 前后端接口对齐（AL-001~AL-005）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| AL-001 | 后端接口路径 vs API 文档 | PASS | 设计 §3.1 端点逐条落在 `engine/gui/server.js`：`GET /api/stacks`（`:576`）、`POST /api/stacks`（`:751`）、`GET /api/stacks/:name`（`:596`）、`GET/PUT /api/stacks/:name/file`（`:629`/`:648`）、`POST /api/stacks/:name/update`（`:666`）、`POST /api/stacks/:name/remove`（`:691`）、`GET /api/stack-market`（`:795`）、`GET /api/stack-market/:name`（`:817`）、`GET /api/stack-market/:name/file`（`:843`）、`POST /api/stack-market/install`（`:865`）、`GET /api/engine/catalog`（`:896`）、`GET /api/projects/:id/profiles`（`:445`）、`GET /api/overview`（`:475`）、`POST /api/projects/wizard`（`:922`）；广场放 `/api/stack-market*` 避开 `:name` 吞并 |
| AL-002 | 前端 Action 调用路径 vs 后端接口路径 | PASS | `Infrastructure/EngineApi.Stacks.cs` 七个新方法（`GetStackFileAsync`/`SaveStackFileAsync`/`RemoveStackAsync`/`GetStackMarketAsync`/`GetStackMarketDetailAsync`/`GetStackMarketFileAsync`/`InstallStackAsync`）；调用点：`StacksPage.xaml.cs:142,212,319`、`StackDetailPage.xaml.cs:375,455,479,578`、`StackMarketDetailPage.xaml.cs:89,282,332`、`ProjectDetailPage.xaml.cs:316`、`ActivateSection.xaml.cs:201`；SM 段实跑覆盖 |
| AL-003 | 接口入参/返回字段 vs 前端字段 | PASS | `EngineApi.Stacks.cs` DTO（`StackDetail`/`StacksList`/`StackMarketItem`/`StackMarketDetail`/`StackRemoveResult`/`StackInstallResult` 等）与 `server.js:576-790,795-890` 响应字段对应；`ProfilesResult.MissingStacks` 对 `listProfiles`、`ProjectOverviewRow.MissingStacks` 对 `/api/overview` 行；GUI/CLI 测试逐字段断言 |
| AL-004 | 枚举值前后端一致 | PASS | §2.1 枚举：`location` project/library/legacy、`source` official/community/local/legacy、`origin` project/library/engine、`minEngineVerdict`、install/update/remove `status`、关联 `why`；`core.js:759-794`、`server.js:186-340`、`StacksViewModel.cs:93-118`、`IncubateWizard.xaml.cs:28-34`、`ActivateSection.xaml.cs:250-252` 一致 |
| AL-005 | 错误码前端可识别 | PASS | E-STK-1~15 归属按 §2.3（实现侧 E-STK-1~4、6~15；E-STK-5 按设计仅降级为 warn，见 I-3）；`engine-cli.js:153-185` 退出码（11/12/13/14→2，其余 E-STK→3）、`--json` 输出 `{ok:false,error:{code,message}}`；`server.js` 状态映射（404/400/403/502/200 refused）；D-SM-11 短句逐字一致；WinUI 原样显示服务端短句，SM-11/SM-13 实测 refused/404/502 逐字一致 |

## 5. 设计决策 D-SM-1~18 落地逐条核对

| 决策 | 判定 | 证据（文件:行 / 实跑 / 架构事实） |
|------|------|-----------------------------------|
| D-SM-1 总体范围与三块结构（独立栈仓 + 本地栈库 + 去内置；三层解析） | PASS | 三层解析：`core.js:130-149`（`resolveStackFile` 项目→库→legacy）、`:154-169`（`srcRootFor`）、`:172-187`（`resolveAssetAbs`）、`:197-248`（`readManifests` 合并顺序 project→library→legacy）、`:252-289`（`readStackInventory`）、`:291-306`（`resolveStackDir`）、`:446-470`（`canonicalSrc`）、`:759-794`（`listProfiles` origin/location）；`ls profiles` → 不存在；栈仓已建成（§7.1/§7.4）；`stack-market.js:13-15` 常量唯一定义（engine 源码 grep 仅此 2 行） |
| D-SM-2 独立栈仓（public/MIT/结构/badge/MAINTAINERS/常量单点） | PASS | `gh repo view` → `visibility:PUBLIC`、`isPrivate:false`、`isFork:false`、`isEmpty:false`、`defaultBranchRef.name:"main"`、`licenseInfo.key:"mit"`；`git ls-files` 105 = 96 栈文件 + 9 仓库文件（LICENSE/README/CONTRIBUTING/MAINTAINERS/index.json/3 scripts/CI）；README `:3-4` 两枚徽章；MAINTAINERS 登记 `@xyztony999`；LICENSE MIT（`Copyright (c) 2026 Xinyi Zhang`） |
| D-SM-3 元数据契约（profile.yaml 可选字段 + index.json schema） | PASS | 脚本核对 15/15 个 `profile.yaml` 各含 6 项元数据（`description`/`author: xyztony999`/`maintainers: [xyztony999]`/`version: 1.0.0`/`tier: official`/`min_engine: 1.2612.3`）；`index.json`：schemaVersion 1、repo 正确、15 栈、96 文件、447,711 字节、每项 13 字段（含 `apiVersion:1`）、按 name/path 升序、逐文件 size+sha256 复算 0 错、无 `generatedAt`；引擎 C-01 可选元数据出现才校验：`core.js:931-954`；`stack-scaffold.js:114-125` 生成 `version: 0.1.0` + 可选 author（`gitUserName :45`） |
| D-SM-4 栈仓校验/CI/兼容规则 | PASS | `scripts/validate.mjs`（契约/元数据/文件/索引，禁隐藏/符号链接/子模块、扩展名 `.md/.yaml/.json`、2MiB/200/5MiB）；实跑 `validate.test.mjs` 64/64、`validate.mjs` 15 栈 96 文件 447,711 字节、`build-index --check` 一致；`.github/workflows/validate.yml:25` `ENGINE_REF: v1.2612.3`，`:54-59` 不存在时回退 `main` 并 `::notice::`，engine-contract 逐栈 `check` 接受 PASS/WARN；GitHub 运行 `51821958955`（push/main/`a3c181b`）success；引擎 `minEngineVerdict`：`stack-market.js:99-106`；`v1.2612.3` tag 尚未打，CI 实际回退 `main`（10-impl §7-1 如实登记） |
| D-SM-5 15 栈迁移 | PASS | 15 个栈目录名 = `index.json` 名单（脚本核对 true）；96 文件、无隐藏文件/符号链接（脚本 walk `stacks/` 0 命中）；无 `.gitkeep`；`profile.yaml` 元数据 15×6 齐；迁移字节口径差异如实登记（Git blob 444,201 vs 工作区 444,230，元数据后 447,711，10-impl §2.1/§7-7）；引擎仓 `profiles/` 已删（97 个 `D` 文件）；`engine-manifest.json` ownership.engine 9 条无 `profiles/` |
| D-SM-6 引擎仓去内置 + core 改造 | PASS（观察项 I-2：本地忽略构建目录被 pack 一并复制） | `engine-manifest.json` version 1.2612.3、ownership.engine 9 条、note 改写；`pack.js` 去 `profiles/<n>/` 映射（实跑 `pack --target payload` 顶层为 `LICENSE agents commands engine engine-manifest.json rules skills`，无顶层 `profiles/`；递归扫描命中 `payload/engine/gui-winui/bin/.../publish/engine-root/profiles`——来自本机 gitignored 的旧 publish 目录，见 I-2）；`EngineGuiWinUI.csproj:33` `<Version>1.2612.3</Version>`、`:80-87` 闭包只含 manifest/cli package+lib/gui server+lib/doc-center（无 profiles、无 .claude）；`build-winui.yml:102` 仅 `engine-root/engine/doc-center`、`:107` 禁 `engine-root/profiles`；`smoke.ps1:78` 断言（实跑 `[ok]`）；`core.js:33-45` validateRoot 接受 `.claude/`、`profiles/`、`engine-manifest.json`；`checkProfile` `opts.library` `:893-896`；`activateCombo :1251` 经 `resolveAssetAbs` 挂库资产；`syncMounts :1432`；`doctor :503`；工作流 `pipeline-generic.dwf.ts:35` 注释与 `:151` RESOLVER 调 `core.resolveStackFile`；`05-workflow-adapter.md:84` 同步；`pipeline-generic.test.js` 3 例（库/legacy/缺栈非 0） |
| D-SM-7 本地用户栈库 | PASS | `stack-store.js:28-37`（`APE_STACKS_DIR` 绝对路径优先，非法 E-STK-9，否则 `~/.ai-project-engine/stacks`）；`installed.json` schemaVersion 1 原子写（`:185-198`）、容错读（`:155-177` 缺失→local、损坏→降级+metaError）、写严格（`:179-183` E-STK-8）、`scanLibrary :203-245` 跳 `.` 开头目录；锁 `acquireLock :247-292`（`wx`、`{pid,ts}`、10min 陈旧可破、E-STK-9）；`withLibraryLock :547` 取锁→恢复→执行；CLI 测试隔离 `engine/cli/test/isolate-home.js`（require 时重定向 USERPROFILE/HOME）+ 9 个测试文件引用 + `APE_STACKS_DIR`；GUI 测试 `fakeHome`；`stack-scaffold.js:137-153` 落 `<baseDir>/<name>` |
| D-SM-8 下载/安装/更新协议 | PASS | 常量/头部/超时/重试：`stack-market.js:13-19,122-127`（UA `engine-cli/<ver>`、`Accept:*/*`、无 Authorization/Cookie）、`:129-158`（索引 10s/文件 15s、网络/5xx 重试 1 次 300ms、4xx 不重试）；索引校验 `:164-199`（schema/字段/name 正则/path/files 安全）；缓存 `:226-236`（60s、失败不缓存、refresh 强制）；下载 `:250-312`（并发 4、逐文件 size+sha256、落盘复验、文件集比对、路径包含、失败清暂存）；路径安全 `stack-store.js:113-152`（白名单/段数≤8/禁隐藏/扩展名/2MiB/200/5MiB）；`downloadAndCommit :315-380`（竞态重取 index 一次、min_engine E-STK-14、unknown + `W-STK-MINENGINE`）；`commitStaged :578-650` 固定顺序「备份旧目标→原子写标记→换入→原子写 installed→清备份/标记」+ 显式错误回退不补提交；`recoverLibrary :355-544` 状态机逐状态（T/M/O/I、补提交、回滚、绝不删目标、孤儿备份、元数据损坏安全还原、>1h 清理、幂等）；测试 `stack-store.test.js` 18 块（恢复①~⑩ + 显式错误 4 例 + 锁/路径/原子写等）与 `stack-market.test.js` 8 块覆盖重试/校验/无残留/预置 staging 恢复 |
| D-SM-9 删除语义与关联校验 | PASS | 真删：`stack.js:522-595`（`readInstalledStrict`→缺 `--yes` E-STK-15 分 source 文案→`findAssociations`→refused `{status,code:'E-STK-13',projects,warnings}`→`withLibraryLock` 内 `removeInstalledFromDisk`）；legacy→E-STK-4 `cli.stack.legacyReadOnly`；API `server.js:691-748`（缺 yes 400、legacy 400、404、refused 200、成功 removed/reinstallable）；关联口径 `stack.js:90-170`（`projectReferences` local-shadow/unreadable 仅 warning；active/depends/mounts 阻止；registry 延迟 require `:151-160`）；CLI/GUI 测试断言 refused/成功/legacy/404；WinUI 确认文案区分、拒绝 InfoBar + 阻止面板 + 项目链接、legacy 隐藏删除钮（`StackDetailPage.xaml.cs:204,207,563-625`）；SM-09/10/11 实跑 `[ok]` |
| D-SM-10 CLI `stack` 子命令、`/stack` 命令 | PASS（第 1 轮 W-1 已修；观察项：`dsh-skill.js:56` 见 W-1） | 七动词分发 `engine-cli.js:357-387`；实现 `stack.js:265/353/424/458/522/597/603/690`；`forget` 弃用别名 `:597-599` 带 `deprecated/deprecatedNote`；退出码/E-STK-1~15：`engine-cli.js:153-185`（`STACK_EXIT_2` 11/12/13/14→2，其余 E-STK→3；`--json` 所有错误 stdout `{ok:false,error:{code,message}}`；refused 报告 exit 2）；`delete`/`uninstall` 别名 `:362-365` 用归一后的 `verb` 校验（`stack.test.js:303` 用例）；`/stack` 文档 `.claude/commands/stack.md` 七动词/缺栈排障/E-STK 表/`forget` 弃用；`scaffold` 落库 + 库上下文 check + 不写 ownership；`adopt` move + `.archived/profiles/<name>-<ts>` + 链内 refused + 库内同名 E-STK-6；CLI 165/165 覆盖 |
| D-SM-11 本机服务 API 契约与短句 | PASS | 端点见 §4 AL-001；既有端点改造：`GET /api/stacks`（`:576-593` 含 `engine.stacksDir`/新字段/`metaError`/顶层 `missing`）、`GET /api/stacks/:name`（`:596-626` `files` 逻辑前缀/`engineProjectId:null`）、`POST /api/stacks`（`:751-790` 落库+installed.json+库上下文 check）、`GET /api/engine/catalog`（`:896-918` `origin:'library'|'engine'` + `location`/`source`/`author`/`version`）、`POST /api/projects/wizard`（`:922-990` 空库 `srv.wizard.stackCheckNoStacks`，非空 `stackCheckFailed`，去掉 `if (catalog.length)` 跳过）、`/profiles`（`:445`）、`/overview`（`:475-513` `missingStacks`）；新栈文件层 `engine/gui/lib/stack-files.js`（`normalizeRel :19` 拒穿越/隐藏/绝对路径、`readStackFile :64` 仅 `.md/.yaml/.json`+512KB+md 渲染、`writeStackFile :96` 仅 local `.md` 原子写）；D-SM-11 60 行短句脚本比对 `zh-CN.js`/`en.js`：58 行逐字一致，`cli.stack.usage`/`cli.usage`（设计行为概括）与 `cli.stack.legend`（markdown 反引号写法）为格式差异（见 I-5）；i18n keyset 438 相等 |
| D-SM-12 WinUI 两段式技术栈页 + 广场详情页 | PASS | `StacksPage.xaml` 两分段（`:75-80`）/缺栈面板（`:89-90`）/广场搜索-层筛选-刷新-态区-网格-卡（`:241-327`）；`StacksPage.xaml.cs`：切段仅切 Visibility（`:168-170`）、`CaptureState :43`、`OnNavigatedTo :65-69`、首次入广场才加载 `:170,202-232`、本地过滤/刷新/重试、整卡/内层按钮分流 `:295-310`、安装更新统一 `InstallStackAsync`（`:142,319`）、缺栈行一键安装 `:134-155`；`StacksViewModel.cs:93-118` `BuildChips` 固定序 layers→env→assets→author（有才加）→version→source、`MarketCardVm :165-230`、`FilterMarket :280`；`StackMarketDetailPage.xaml.cs` `WindowTitle :44-45`、四态 `:53,80,180,185`、只读 `CanEdit=false :276`、仓库链接 `:138-140`、安装/更新 `:158,282,332`；`NavigationRegistry.cs:26,44`、`MainWindow.xaml.cs:300-316`；SM-01…SM-07 实跑 `[ok]` |
| D-SM-13 已安装详情、删除/拒绝、新建与编辑边界 | PASS | `StackDetailPage`：移除注册面板（grep `StackDetailNotRegistered/RegisterBtn/PickFile/OnRegisterClick/_engineProjectId` 0 命中）；始终 `FileViewPane`（`:286`）；读写走 `GetStackFileAsync/SaveStackFileAsync`（`:375,455,479`）；`ReadOnlyHint :207`（非 local 显示）；`RemoveBtn :204`（legacy 隐藏）；删除确认区分 local/official `:570-571`、`removed` 提示+回列表 `:581-582`、`refused` Warning InfoBar `:589` + 阻止面板 `:621`、复制路径用本地栈目录 `_dir :38,549-559`；向导落本地库（`StackWizardViewModel.cs` 注释同步、串表改值）；`IncubateWizard.xaml.cs:28-34` 按 origin 取 `AddWiz.LegacyStack`/`AddWiz.BundledStack`；7 个旧串表键已删（脚本确认 zh/en 均不存在）；SM-08/09/10 实跑 `[ok]` |
| D-SM-14 缺栈提示四处 + 一键安装 | PASS | 检测口径 `core.js:474-499`（active/depends/mounts，不联网），`listProfiles :759` 带 `missingStacks`，`doctor :742` 带 `activation.missingStacks`；`/profiles` `server.js:445`、`/overview :475-513`、`/stacks` `missingAggregate :298-312` 均返回；项目列表卡 `ProjectListViewModel.cs:143-146,194` + `ProjectListPage.xaml:287-291`（文本无按钮）；项目详情 `ProjectDetailPage.xaml.cs:301-340`（逐个安装、首败停、成功 toast + `RequestRefresh(StackInstalled)`、合并规则 `:286-296`）；激活区 `ActivateSection.xaml.cs:171-235`（`ActivateMissingRow`、成功 `LoadAsync`、`SetRow` 对 StackInstalled 重取 `:105`）；技术栈页 `StacksPage.xaml.cs:134-155`；失败态 InfoBar 服务端短句；SM-12/SM-13 实跑 `[ok]` |
| D-SM-15 WinUI 文案与 `check-res-keys` 过关方式 | PASS | 脚本解析 D-SM-15 表：**69 行 = 62 新 + 7 改**，与 `Strings/{zh-CN,en-US}/Resources.json` 逐字比对 **0 偏差**；7 个删除键不存在；两语言各 **585 键**且 keyset 相等；`check-res-keys.mjs` 实跑 `585 键成对 · 14 条规则通过` exit 0；`ZH_NATIVE_ONLY` 共 135 条 = 基线 68 + 本批 67 条（61 新 + 6 改值；`PageStacks.MarketRefresh` 不在白名单走 R6）、`KEY_PREFIX :397` 含 `StackMarket`；R9/R5 反向验证记录见 12-impl §2 #6/#7 |
| D-SM-16 打包/发版/CI 与 DR-03 文档同步 | PASS（W-1 为文档细节，见 §10） | `RELEASING.md`：`:7` 去 `profiles/**` 补 `engine/cli/package.json` + 独立栈仓句 + 不新增 `.claude/**`、`:15,18,24,62,79,92` 闭包去 profiles、`:33-39` 新增「技术栈仓库（独立仓）」、`:82` A.7 换栈契约条目、`:108` 失败恢复、`:113-114` 安装升级口径；`:23` 去「随发栈」；CI/脚本：`build-winui.yml:102,107`、`deploy-website.yml:19` 触发改 `website/data/stacks.json`、`smoke.ps1:78,155`、`smoke-ui.ps1:8,11,18,68` `-SmOnly`；DR-03 清单逐项 grep 命中（README/README.en/engine README/手册 02·03·04·06·08/05·07·03·02 规格/.claude commands 四份/cli·gui·gui-winui README/CONTRIBUTING/PR 模板/website 快照与脚本）；`website/data/stacks.json` 15 栈 9 字段未忽略且与栈仓 `index.json` 生成结果逐字节相等；`sync-docs.mjs` exit 0、`pnpm build` exit 0（§7.1）；版本 1.2612.3 五处同步；**W-1**：`dsh-skill.js:56` 旧动词摘要 |
| D-SM-17 验证计划（测试矩阵/冒烟/反向/未验证项） | PASS | 6 项门禁 + 栈仓校验本会话实跑（§7.1）；CLI 新增 `stack-market.test.js`（8）/`stack-store.test.js`（18）/`pipeline-generic.test.js`（3）/`isolate-home.js`，GUI 新增 `stack-market.test.js`（11），旧测试改写为新语义（无删除块，见 §7.2）；SM 行表 `Program.cs:13786-13789` SM-01…SM-16、`SeedHomeStacks :441`、`StackMarketStub :434`、`--smonly :1521`、`NameIs :2031`；整包实跑 330 ok/0 FAIL、SM 16/16；反向验证仅 ⑦ 两条实测（其余如实列未做）；目录无 `14-fix-*.md` |
| D-SM-18 风险、边界与不做的事 | PASS | 无自动联网：`core.js` 的 list/doctor/activate/sync 无网络调用，`stack-market.js` 仅在显式 CLI/API 动作请求；无 token/Authorization（`stack-market.js:122-127` + 测试断言 UA/无 Authorization）；不自动迁移 legacy（只读回退）；`website` 仅 Q13 最小快照改；未做列表（评分/评论/依赖解析/签名/每栈 tag/自动更新等）未实现；文档树 I-3 边界保持（`docs.js` 未改，GUI 测试固定） |

> Gate 1 状态说明：v4 复核唯一阻断为 `gui.test.js:44-47` 旧文案断言改写漏项；实读 `engine/gui/test/gui.test.js:61-62` 已断言含 `不是项目仓或引擎根` 且含 `engine-manifest.json`，GUI 92/92 通过，阻断已闭合。目录内无 v1.5 之后的 Gate 1 复核记录（按用户临时规则不暂停等确认）。

## 6. 范围与纪律核对

| 检查项 | 结果 | 证据 |
|--------|------|------|
| 引擎仓无 git commit/push/tag | PASS | `git log --oneline -5` 止于 `7c22536`；`git reflog -5` 首条仍 `7c22536`；`git tag --list` 仅 `v1.2612.0~2` 与 `client-v1.2612.0~2`（无 `v1.2612.3`）；`git diff --cached --stat` 空；`git stash list` 空 |
| `engine/INDEX.md` 未动 | PASS（工作区含主会话既有登记块） | `git diff engine/INDEX.md` 仅新增 `engine-stack-market` 登记条 1 块（`status: partial`，与设计 `00-decisions.md:16,47,123` 及 `13-impl-docs.md:80` 所述主会话已登记一致）；10/11/12/13 实施记录均自述未触碰；工作区本身无法独立证明作者归属，按内容与记录记为「主会话既有登记」 |
| 设计历史未改（新记录除外） | PASS | `git status --porcelain engine/design` → 仅 `?? engine/design/engine-stack-market/`；既有 `engine/design/**` 无修改 |
| 无敏感信息（ER-05） | PASS | 对 197 个改动/删除 + 15 个未跟踪路径扫描 `ghp_/github_pat_/sk-/AKIA/BEGIN PRIVATE KEY/password=/api_token=` 0 真实命中；`.gitignore:8` 忽略 `.wrangler/`，`git ls-files .wrangler` 为空；无 `.env/.pem/.key` 进入状态；栈仓 105 跟踪文件扫描 0 命中；测试 stub 为 loopback；新增文档仅公开常量 `xyztony999` 与公开仓库链接 |
| ER-01/ER-02（叠加/槽位/📎） | PASS | 设计/实施记录/修复记录/本报告均有文件级 📎 声明；栈仓 README/CONTRIBUTING/MAINTAINERS、`engine/03-extension-guide.md:53`、`.claude/commands/stack.md:86`、`engine/manual/06-stacks.md:48` 等示例处带 📎；owner/repo 常量仅 `stack-market.js:13-14`；新增/改动源码（core/stack/store/market/server/stack-files/scaffold/pack/WinUI 页面与 VM/工作流）grep 15 个栈专名 0 命中；无 `if profile ==` 型分支；C-09 测试与 `smoke-ui` 夹具名按设计 D-SM-17.4 指定 |
| ER-04（人话文案） | PASS | D-SM-11 60 行与 D-SM-15 69 行逐字核对通过；新增批次 zh/en 文案无全角感叹号、无空洞夸赞/「操作成功」类系统腔；提示均说结果与下一步（如 `E-STK-1 本地栈库已存在同名栈：{n1}——换名，或先删除它`）；`StacksPage.xaml.cs:148,326` 中文串在 `// i18n-ignore` 注释下只进日志，不上屏 |
| DR-03（功能调整同步文档） | PASS（W-1 为非阻断小项） | D-SM-16 清单逐项 grep 命中（§5 D-SM-16）；8 处额外同步见 13-impl-docs §6，范围合理（同一失真的「随发」表述修正）；W-1 为 1 处 DSH 技能路由行 |
| 栈仓只包含设计允许内容 | PASS | 105 跟踪文件 = 96 栈文件 + 9 仓库文件；脚本 walk `stacks/` 无隐藏/符号链接；无 `.gitkeep`/`.mimosa`/node_modules；工作区 `git status --short` 空；`validate.test.mjs`/`validate.mjs`/`build-index --check` 全过 |
| 改动不越界 | PASS | `git status --porcelain` 计数：97 `D`（全为 `profiles/**`）、85 `M`、15 `??`（复核前后均为 197 条）。逐项归类：`engine/cli/**`、`engine/gui/**`、`engine/gui-winui/**`、`engine/workflows/pipeline-generic.dwf.ts`、`engine-manifest.json`、`.github/workflows/{build-winui,deploy-website}.yml`、`.github/{ISSUE_TEMPLATE/bug_report.yml,PULL_REQUEST_TEMPLATE.md}`、`.claude/commands/{stack,profile,validate,feature}.md`、文档群（README*/README.en/RELEASING/CONTRIBUTING/manual 02·03·04·06·08/02·03·05·07 规格/cli·gui·gui-winui README/engine README）、`website/**`（Q13：6 改 + 新 `website/data/stacks.json` + `website/scripts/update-stacks-data.mjs`）、`engine/INDEX.md`（主会话既有）；未改 `.claude/rules`、`.claude/skills`、其它设计归档、闭包外文件 |

## 7. 门禁与测试细目

### 7.1 本会话亲自执行的门禁（命令与实跑结果）

| # | 命令（本会话实跑） | 结果 | 退出码 |
|---|--------------------|------|--------|
| 1 | `cd engine/cli && node --test` | `# tests 165 / # pass 165 / # fail 0`（`# skipped 0 / # todo 0`，`duration_ms 7880.671`） | 0 |
| 2 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`（`duration_ms 3271.5793`） | 0 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过` | 0 |
| 4 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | `已成功生成。 0 个警告 0 个错误` | 0 |
| 5 | `"C:/Program Files/dotnet/dotnet.exe" restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` | `已还原 ...（用时 2.42 秒）` | 0 |
| 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | `冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立。`；含 `[ok] 发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）`、`[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）`、`[ok] settings.ok=true（engine-cli 版本 1.2612.3）` | 0 |
| 7 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（整包） | `smoke-ui 通过`；330 `[ok]` / 0 `[FAIL]`；段结：I–N 49/49（45s）、P3 28/28（63s）、S 27/27（36s）、P5 75 行（过 62 / 败 0 / 不覆盖 13，113s）、P6 34/34（30s）、PM 29 行（过 26 / 败 0 / 不覆盖 3，54s）、OS 30/30（33s）、UC 15/15（48s）、SM `过 16，败 0，用时 49s`；SM-12/SM-15 均 `[ok]` | 0 |
| 8 | 栈仓 `node scripts/validate.test.mjs` | `# tests 64 / # pass 64 / # fail 0` | 0 |
| 9 | 栈仓 `node scripts/validate.mjs` | `校验通过：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 10 | 栈仓 `node scripts/build-index.mjs --check` | `index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 11 | `gh repo view xyztony999/ai-project-engine-stacks --json ...` | `visibility:PUBLIC` / `isPrivate:false` / `isFork:false` / `isEmpty:false` / `main` / `licenseInfo.key:"mit"` | 0 |
| 12 | `gh run list --repo xyztony999/ai-project-engine-stacks --limit 5 --json ...` | 运行 `51821958955`（`push`·`main`·`a3c181b`·`validate`）`conclusion:"success"` | 0 |
| 13 | `gh api repos/xyztony999/ai-project-engine-stacks/branches/main/protection --jq ...` | `checks:["validate","engine-contract"]`、`strict:true`、`reviews:1`、`force:false`、`del:false` | 0 |
| 14 | `node engine/cli/bin/engine-cli.js pack --target payload --out <tmp> --json` | exit 0；`payload` 顶层 `LICENSE agents commands engine engine-manifest.json rules skills`（无顶层 `profiles/`）；递归命中 1 处 `payload/engine/gui-winui/bin/.../publish/engine-root/profiles`（本地 gitignored 旧 publish，见 I-2） | 0 |
| 15 | `node website/scripts/update-stacks-data.mjs --from D:/Project/ai-project-engine-stacks/index.json --out <tmp>` | `写入 .../stacks.json：15 个技术栈`；与入库 `website/data/stacks.json` 逐字节相等（`snapshot equal: true`，7775 字节） | 0 |
| 16 | `node website/scripts/sync-docs.mjs`；`cd website && pnpm build` | `[sync-docs] 完成：17 篇文档、15 个技术栈、5 个资源`；`build complete in 3.89s.` | 0 / 0 |
| 17 | D-SM-11 / D-SM-15 表对字典与串表脚本比对 | D-SM-15 69 行（62 新 + 7 改）0 偏差；D-SM-11 60 行 6 条格式/描述差异（见 I-5）；`Resources.json` zh/en 各 585 键 keyset 相等；lang zh/en 438 键 keyset 相等；`ZH_NATIVE_ONLY` 135 条含本批 67 条、`MarketRefresh` 不在白名单 | 0 |
| 18 | 栈仓 `index.json` 复算脚本 | 15 栈 96 文件 447,711 字节，逐文件 size+sha256 0 错；15/15 `profile.yaml` 6 项元数据齐；隐藏/符号链接 0 | 0 |

未由本会话实跑：真实网络访问 `raw.githubusercontent.com`（手动验收）、`smoke-ui.ps1 -SmOnly`（本轮只跑整包）、`--p5only`/`--p6only` 单跑、反向验证 ①a/①b/②~⑥/⑧~⑫（需旧发布目录或临时改产品代码，实施记录标未做）、栈仓 PR 触发与分支保护拒绝实测、`update-stacks-data.mjs` 在线路径、`v1.2612.3` tag 在引擎仓的实际存在性（`git tag --list` 无该 tag，CI 按设计回退 `main`）。

### 7.2 CLI / GUI 测试数量与新增覆盖、反向抽查

- **CLI**：`node --test` → **165 tests / 165 pass / 0 fail**。`git HEAD` 基线 119 个 `^test(` 块 → 当前 **163 个块**（+44：新文件 `stack-market.test.js` 8、`stack-store.test.js` 18、`pipeline-generic.test.js` 3 共 29；改写文件 `check.test.js` 18→21、`cli.test.js` 10→11、`combo.test.js` 8→9、`doctor.test.js` 18→20、`pack.test.js` 6→7、`stack.test.js` 1→7、`use.test.js` 21→22）；另 `node --test` 把 `test/helper.js` 与 `test/isolate-home.js` 各计 1 条（无断言），故 `# tests 165 = 163 + 2`。新增覆盖：search/install/update/remove/forget/delete/uninstall、stub 头（UA/无 Authorization）、校验和/坏 index/穿越/隐藏/超大 E-STK-12 无残留、404/500/断连重试、min_engine E-STK-14 与 unknown 警告、预置 staging 恢复、非项目 cwd、本地库 10 例崩溃恢复 + 4 例显式错误、RESOLVER 本地库/旧项目优先/legacy/缺栈。
- **GUI**：`node --test` → **92 tests / 92 pass / 0 fail**（HEAD 81 → 92）；新增 `stack-market.test.js` 11 块覆盖 `/api/stacks` 字段/空库/missing/metaError、文件端点边界、POST 落库/E-STK-1 中英、remove 四态、update 四态、广场列表/缓存/refresh/502、详情/文件预览校验、install 全分支、unknown minEngine、catalog/wizard（含空库 `srv.wizard.stackCheckNoStacks`）、docs 树边界。
- **没有为过门禁而删断言/删测试块**：逐文件 `git show HEAD` 与工作区 `^test(` 计数对比，无文件减少（仅增长）；`git diff` 中被替换的 9 条旧测试标题均改为新语义（`cli.test.js` 2、`combo.test.js` 1、`stack.test.js` 1、`use.test.js` 1、`yaml.test.js` 2、`gui.test.js` 1、`improvements.test.js` 1）；删除的 35 行旧断言抽查均为旧语义（`origin==='engine'`/`bundled`/`ownership.engine`/写引擎根/`不是引擎仓`/`forgotten` 等），对应新断言已在同文件或新文件落地（例如旧 `adopt 占用 refused exit 2` 断言移到 `stack.test.js:206-210` 新 adopt 用例，`refused exit 2` 另见 `stack.test.js:345,399`、`stack-market.test.js:288-378,529`；`gui.test.js:44-62` 改为新文案口径）；无新增无条件 skip/todo（仅 2 处既有 symlink 环境条件 skip，本机 skipped 0）。
- **反向验证与修复记录**：`12-impl-winui.md` §2 #6/#7 记录了 2 条串表反向验证（临时硬编码中文 → R9 exit 1；临时去掉白名单 → R5 exit 1，还原后 585 键通过）；其余 ①a/①b/②~⑥/⑧~⑫ 在 12-impl §4/§5-1 明确列为**未做**；目录无 `14-fix-*.md`，与「compile 0 轮 + gate 0 轮 + docs 后修复 0 项」一致；Gate 2 第 1/2 轮修复记录为 `02-gate2-fix-1.md`、`02-gate2-fix-2.md`。

### 7.3 `smoke.ps1` / `smoke-ui.ps1` 细目

- `smoke.ps1`（本会话实跑，exit 0）：`[ok] 发布闭包无 engine-root/profiles`（`:78`）、`[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]`（`:155`）、`[ok] settings.ok=true（engine-cli 版本 1.2612.3）`、强杀回收与日志负面断言全过。
- `smoke-ui.ps1` 整包（本会话实跑 1 次，exit 0）：330 `[ok]` / 0 `[FAIL]`；段结实读：I–N 49/49、P3 28/28、S 27/27、P5 75 行（过 62 / 败 0 / 不覆盖 13）、P6 34/34、PM 29 行（过 26 / 败 0 / 不覆盖 3）、OS 30/30、UC 15/15、SM `过 16，败 0，用时 49s`；`[ok] [SM-12]` 与 `[ok] [SM-15]` 均在，上一轮的瞬态竞态未重现（单次整包不能证明竞态根除，但根因处已改为 `WaitUntil(NameIs(...))` 等待重试）。与 `12-impl-winui.md` §2 #10、第 1/2 轮记录的 330/0、SM 16/16 数字一致。

### 7.4 栈仓核对（D-SM-2~D-SM-5）

- 远端 `xyztony999/ai-project-engine-stacks`：`PUBLIC`、MIT、`main`、非 fork、非空；本地 `git log` 仅 `a3c181b`，工作区干净；CI 运行 `51821958955`（push·main）success；分支保护 `validate`+`engine-contract` 必过、strict、PR 1 人审核、禁 force push/删除（只读回读，未做拒绝实测，10-impl §7-3 已登记）。
- 内容：105 跟踪文件 = 96 栈文件（81 `.md` + 15 `.yaml`）+ 9 仓库文件；15 栈名单与 `index.json` 完全一致；`profile.yaml` 15/15 含 6 项元数据；`index.json` schemaVersion 1、repo 正确、entry 13 字段、`apiVersion:1`、`minEngine:1.2612.3`、`tier:official`、`version:1.0.0`、files 按 path 升序、无 generatedAt；`scripts/validate.mjs` 文件面/索引面校验齐全；CI `ENGINE_REF: v1.2612.3`（`:25`）与回退 `main`（`:54-59`）；`ENGINE_REF` tag 尚未在引擎仓存在（`git tag --list` 无 v1.2612.3），CI 实际按设计回退 `main` 跑通并如实登记。

## 8. 文档同步（D-SM-16 清单 + 版本基线 + 过期表述）

- **D-SM-16.1 `RELEASING.md`**：`:7`、`:15`、`:18,24,62,79,92`、`:23`、`:33-39`、`:82`、`:108`、`:113-114` 实读全部落地（含独立栈仓小节、A.7 栈契约条目、失败恢复替换、安装升级口径补本地栈库/两段式）。
- **D-SM-16.2 CI/脚本/网站**：`build-winui.yml:102,107`；`deploy-website.yml:19` 触发 `website/data/stacks.json`；`smoke.ps1:78,155`；`smoke-ui.ps1:8,11,18,68` `-SmOnly`；`website/scripts/sync-docs.mjs` 读快照（无 `readdirSync(profiles)`；实跑 exit 0）；新增 `website/scripts/update-stacks-data.mjs` 与 `website/data/stacks.json`（15 栈 9 字段，未忽略，`--from` 生成与入库逐字节相等）；`website/README.md` 同步；`pnpm build` exit 0（本会话实跑 3.89s）。
- **D-SM-16.3 DR-03 清单**：README.md / README.en.md（版本 1.2612.3、架构图/组成表/特性/技术栈链接、删 15 栈表）、engine/README.md、manual 02·03·04·06·08（含 I-3 文档树边界 `04:41`、FAQ「本地栈库在哪」`08:97`）、05-workflow-adapter、07-profile-command-spec（v2.5）、03-extension-guide、02-profile-spec（v2.7）、`.claude/commands/{stack,profile,validate,feature}.md`、cli/gui/gui-winui README、CONTRIBUTING、PR 模板、website 内容与配置——逐项 grep 关键标记全部命中（§5 D-SM-16）。
- **版本基线**：`engine-manifest.json:6` `engine.version=1.2612.3`；`engine/cli/package.json:3` 1.2612.3；`engine/gui/package.json:3` 1.2612.3；`EngineGuiWinUI.csproj:33` 1.2612.3；README/README.en 徽章与版本节、RELEASING §二「当前基线」、winui README `:9` 均 1.2612.3；全仓 md/json/yml/mts/cs/ps1 grep `1.2612.2`（排除 design/bin/obj/dist/node_modules）0 命中。
- **过期表述扫描**：用户可见文档（README/RELEASING/manual/规格/commands/README/website 源）无「随发栈/引擎随发/engine-root/profiles」残留（仅：历史记录 `engine/02-profile-spec.md:307,310`、`engine/INDEX.md:20,134`、design 归档、生成物 `website/content/reference/profile-spec.md:307,310`、否定句「不含/不得存在 profiles/**」、`engine/gui-winui/README.md:172`「随发引擎根」指随客户端分发的 engine-root 本身、属准确表述）。**W-1**：`engine/cli/lib/dsh-skill.js:56` 的旧栈动词摘要。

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
| `update-stacks-data.mjs` 在线路径未实跑 | 13-impl §8-1 | 如实；本轮只跑 `--from` 离线路径并比对生成结果 |
| `E-STK-5` 无抛错路径（按设计降级为 `W-STK-MINENGINE`） | 11-impl §3-7 | 如实；字典键保留，测试覆盖 unknown 放行+警告 |
| D-08 文案补充键 `cli.doctor.probeSrcMissing` 未列入 D-SM-11 逐字表 | 11-impl §3-6 | 如实登记，zh/en 成对，i18n 测试通过 |
| 各实施记录自称的门禁数值 | 10/11/12/13 §2/§7 | 本报告独立复跑并得到相同数值（CLI 165；GUI 92；check-res-keys 585/14；build 0 警 0 错；smoke exit 0；smoke-ui 整包 330/0、SM 16/16；栈仓 64/64 + validate + build-index） |

未发现把未验证项写成已验证、或把 stub 结果写成真实网络结果的情况。

## 10. 发现项

### W-1（本轮，文档同步，建议修复）DSH 技能意图路由行仍是旧栈动词摘要

- **证据**：`engine/cli/lib/dsh-skill.js:56` `| 技术栈管理（list/create/adopt/edit/forget） | \`references/commands/stack.md\` |`。该 `SKILL_BODY` 会由 `buildDshSkill` 写入生成的 `skills/ai-project-engine/SKILL.md`（同一文件 `:87` 起写盘），是 DSH 插件会话的意图路由表。本交付的新命令集（D-SM-10.4、`.claude/commands/stack.md:10-19`、`engine/cli/README.md:39`）为 `list/search/install/update/remove/scaffold/adopt`（含 `forget` 弃用别名，`/stack create`/`edit` 为会话命令）；同一文件的执行纪律 `:61` 已按 D-SM-10.5 改成本地栈库 + `stack install`，但 `:56` 的摘要行仍是旧五动词：把已弃用的 `forget` 当作主动词、漏掉 `search/install/update/remove`。D-SM-16 DR-03 表把 `dsh-skill.js` 列为同步文件（「按 D-SM-10 第 5 条改文案（其余 grep 到的同义句逐处改）」）；第 2 轮 W-2 已清掉 4 处同类过期措辞，本行是漏网。
- **影响**：非阻断。路由目标 `references/commands/stack.md` 已重写为七动词文档，按表指向的文件仍能正确执行；但 AI 会话在路由层看到的摘要会误导它去用 `forget` 或想不到 `install/update/search/remove`。
- **修复建议**：把该行改为与现状一致的摘要，例如 `技术栈管理（search/install/update/remove/create/edit/adopt；forget 为弃用别名）`；无测试/串表断言依赖该字面（`i18n.test.js` 不扫此文件），改后建议最小复跑 `cd engine/cli && node --test`。
- **严重度**：WARN（非阻断）。

### 观察项（不阻断）

- **I-1（历史记录）**：`11-impl-backend.md` §2.1 与 `13-impl-docs.md` §7 记录的 CLI 测试数 `164` 是各自执行时点的事实（`02-gate2-fix-1` 在 `stack.test.js:303` 新增别名用例后变为 165）；两处 README 已在 `02-gate2-fix-2` 改为 165。实施记录属历史快照，不改写。
- **I-2（本地打包卫生：pack 会复制忽略的构建产物）**：`engine/gui-winui/bin/` 与 `obj/` 被 `engine/gui-winui/.gitignore:1-2` 忽略，但本机存在 `engine/gui-winui/bin/x64/Release/net8.0-windows10.0.22000.0/win-x64/publish/engine-root/profiles`（2026-12-12/13 旧 publish，早于本交付）且 `pack.js` 按 `ownership.engine` 的 `engine/` 整树 `copyTree`（`copy-tree.js` 排除列表无 `engine/gui-winui/{bin,obj}`），故本地 `pack --target payload` 会把旧 publish 目录（含 `profiles/`）与构建产物打进 payload。**性质**：非跟踪内容问题（干净检出/CI 无 `bin`/`obj`，payload 顶层与源闭包均无 `profiles/`），也非本交付引入（`copy-tree.js` 按 D-SM-6 保持不变）；但 D-SM-5 迁移校验句「`pack --target payload` 的 `payload/` 无 `profiles/`」按递归口径在当前工作区不成立。**注意**：不建议把裸 `bin`/`obj` 加进 `EXCLUDE_DIRS`（会误排除已入库的 `engine/cli/bin/engine-cli.js`），如需修复应按路径限定（跳过 `engine/gui-winui/bin` 与 `engine/gui-winui/obj`）或打包前清理本机构建目录。
- **I-3（`E-STK-5`）**：按 D-SM-10.3 仅在读引擎版本失败时以 `W-STK-MINENGINE` 警告替代抛错（11-impl §3-7 已登记），实现与设计意图一致。
- **I-4（`stack remove` 崩溃窗口）**：`stack-store.js:662-676` `removeInstalledFromDisk` 先删目录再写 `installed.json`；写元数据失败会抛 E-STK-8（目录已删、元数据待修），无独立回滚（11-impl §3-8 已登记；D-SM-8.4 状态机针对 install/update 的 staging 协议）。
- **I-5（D-SM-11 表口径差）**：D-SM-11 共 60 行，脚本比对 6 处差异均为格式/描述性：`cli.stack.usage` 与 `cli.usage` 在表里是行为描述或概括，字典值是完整多行用法（包含新七动词/别名/`--yes`/`--stack-version` 说明）；`cli.stack.legend` 表内为 markdown 反引号包 `+`/`#`，字典为纯文本 `+ = … · # = …`；语义与取值一致。其余 58 行逐字一致。
- **I-6（D-SM-15 计数口径）**：`ZH_NATIVE_ONLY` 共 135 条 = 基线 68 + 本批 67；`PageStacks.MarketRefresh` 按设计走 R6（zh「刷新」命中快照且 en 同为 `Refresh`）不入白名单；`StackWiz.PathPreview` 原已在白名单仅改出处注释（diff 68 键）。与设计 v1.5 §7.2/§7.5 计算一致。
- **I-7（历史/迁移说明保留）**：`engine/02-profile-spec.md:307,310`（v2.4 历史行、v2.7 说明「不再随发栈」）、`engine/INDEX.md:20,134`（主会话历史 note）、`engine/cli/README.md:92`（2026-09-25 实测历史句）、生成物 `website/content/reference/profile-spec.md:307,310` 含「随发/内置栈」字样，属历史记录，按设计 I-6 保留。
- **I-8（`engine/INDEX.md` 归属）**：该文件的 1 块登记 diff 为 `status: partial` 的主会话登记条（设计 §0.1/§0.2 与 `13-impl-docs.md:80` 均注明主会话维护、本交付未触碰）；工作区本身无法独立证明写入者，按内容与各记录记为「主会话既有登记」。

## 11. 总结

**判定：WARN**

- **通过项**：第 2 轮 W-1/W-2 全部修复并复核通过；D-SM-1~18 全部有落地证据（§5）；GR-01~GR-06、AL-001~AL-005 通过；6 项主门禁 + 栈仓 3 项校验 + GitHub 侧元数据/CI/分支保护本会话全部实跑通过（§7.1、§7.4）；范围与纪律干净（§6）；文档同步 D-SM-16 清单逐项落地、版本 1.2612.3（§8）；未验证项全部如实登记、未被冒充（§9）。
- **CRITICAL 违规**：0 项。
- **WARN**：1 项（W-1 `engine/cli/lib/dsh-skill.js:56` DSH 意图路由行仍是旧栈动词摘要）+ 8 条观察项 I-1~I-8（历史记录/本地 pack 构建产物/`E-STK-5`/remove 崩溃窗口/表口径差/白名单计数/历史行/INDEX 归属）。
- **下一步建议**：按用户临时规则自动修复 W-1（改 `dsh-skill.js:56` 摘要行），修复后复跑 `cd engine/cli && node --test` 并记录；无需重开 Gate 1、无需改栈仓、无需重跑 `smoke-ui`（仅一行 DSH 技能文本，不触及 WinUI 构建/运行路径）。
