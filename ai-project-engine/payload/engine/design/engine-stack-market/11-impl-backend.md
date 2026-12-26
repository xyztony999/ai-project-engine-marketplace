# engine-stack-market — 11 引擎后端与 core 实施记录

> 📎 **文件级参考示例（demo）声明**：本文是 `engine/design/engine-stack-market/` 的实施记录。仓库名与所有者（`xyztony999/ai-project-engine-stacks`、`xyztony999/ai-project-engine`）是公开约定的常量与链接；测试栈名（`demo-official`、`market-demo-stack`、`m-old`、`wiz-stack` 等）、版本号（`1.0.0`、`2.0.0`、`9.9.9`）、stub 响应与临时路径一律是中性示例或占位说明。文中不包含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 批次 | engine-stack-market（第二段 · 引擎后端与 core 子交付） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md`（v1.5）D-SM-3~D-SM-11、§2、§3、D-SM-17.2/17.3 |
| 日期 | 2026-12-26 |
| 执行范围 | `engine/cli/lib/{core,stack-store,stack-market,stack,pack,codex,dsh-skill}.js`、`engine/cli/bin/engine-cli.js`、`engine/cli/lib/lang/{zh-CN,en}.js`、`engine/workflows/pipeline-generic.dwf.ts`、`engine/gui/{server.js,lib/stack-scaffold.js,lib/stack-files.js}`、`engine/cli/test/**`、`engine/gui/test/**`、`engine-manifest.json`、`engine/cli/package.json`、`engine/gui/package.json`、删除引擎仓 `profiles/` |
| 未触碰 | `engine/gui-winui/**`、`.github/**`、`website/`、README/RELEASING/engine/manual 等文档、`engine/INDEX.md`、`engine/design/` 其它历史文件（只新增本记录） |

## 1. 改动总览与关键落点

### 1.1 core 三层解析与清单（`engine/cli/lib/core.js`）

- `validateRoot`（`core.js:33`）扩展引擎根标志：`.claude/` **或** `profiles/` **或** `engine-manifest.json`（R-1），文案由 `cli.root.notEngineRepo` 新值输出。
- 新增 `libraryRoot()`（`core.js:103`，委托 `stack-store`；`APE_STACKS_DIR` 非绝对路径抛 E-STK-9）、`resolveStackFile`（`core.js:130`，项目 → 本地栈库 → 旧引擎根，链路包含校验）、`readStackInventory`（`core.js:252`，library + legacy Map + `metaError`）、`resolveStackDir`（`core.js:291`）。
- `srcRootFor`（`core.js:154`）支持 `profiles/<name>/<rest>` 映射到 `<stacks>/<name>/<rest>`；新增内部 `resolveAssetAbs`（`core.js:172`）供 `auditMountRecords`/`mountAsset`/`syncMounts` 取真实源路径（本地库布局没有 `profiles/` 中间层，避免 `within(libraryRoot, 逻辑 rel)` 误拼）。
- `readManifests`（`core.js:197`）合并顺序：项目仓 `profiles/*`（`location:'project'`）→ 本地库 techstack（`location:'library'`）→ 旧引擎根 techstack（`location:'legacy'` + `bundled:true`）。`canonicalSrc` 增本地库探测。
- `listProfiles`（`core.js:759`）输出 `origin`（project/library/engine，legacy→engine）与 `location`，新增 `missingStacks`（`computeMissingStacks`，`core.js:474`：扫 settingsStacks / mountsStacks / 已激活业务 depends / mounts 记录 src）。`doctor`（`core.js:503`）`activation.missingStacks` 同口径。
- `checkProfile`（`core.js:893`）支持 `opts.library`（跳过 `validateRoot` 与 C-09，其余按合并清单执行）；C-01 增 D-SM-3 可选元数据字段格式校验（description/author/maintainers/version/tier/stack.min_engine，全部可选、出现才校验）；C-03 不可达 / C-07 资产缺失文案走新字典（带本地栈库与 `stack install` 引导）。
- `activateCombo`（`core.js:1251`）挂载计划与逻辑 `src` 形态不变（`profiles/<name>/<rel>`），经新源解析挂载本地库资产；报告新增 `missingStacks`（门禁 refused 与 activated 均带）。

### 1.2 本地用户栈库（`engine/cli/lib/stack-store.js`，新增）

- `libraryRoot`（`stack-store.js:28`）：`APE_STACKS_DIR`（绝对路径）优先，否则 `~/.ai-project-engine/stacks`；非法抛 E-STK-9 `cli.stack.invalidLibraryDir`。
- `installed.json` schemaVersion 1 原子写（`installed.json.tmp-<pid>` → rename）；读容错（缺失→目录扫描 `local`；损坏→降级 `local` + `metaError`；写操作 `readInstalledStrict` 抛 E-STK-8 `cli.stack.metaCorrupt`）。
- `scanLibrary`（`stack-store.js:203`）目录扫描（跳过 `.` 开头目录，如 `.tmp/.staging`），条目含 source/version/meta/installedAt/location。
- 锁 `acquireLock`（`stack-store.js:247`）：`.lock` `wx` 创建 `{pid,ts}`；占用 E-STK-9 `cli.stack.busy`；>10 分钟陈旧锁可破；`withLibraryLock`（`stack-store.js:547`）支持同步/异步回调并保证释放。
- 崩溃恢复 `recoverLibrary`（`stack-store.js:355`）：按 D-SM-8.4 状态机逐 `<name>` 处理 `.staging/new-<name>.json` 与 `old-<name>-*`（T 缺失/存在 × 标记/备份 × committed/matchesNew；补提交、回滚、绝不删目标、孤儿备份还原、`installed.json` 损坏只做安全还原后抛 E-STK-8；恢复完成后才清 >1h 残留）；动作/警告/清理记入返回结构。
- 原子换入 `commitStaged`（`stack-store.js:578`）：固定顺序「先备份旧目标 → 原子写标记 → 换入新目标 → 原子写 installed.json → 清备份/标记」；显式错误路径：step1~4 失败清理暂存与标记并还原旧目标；step5 新装删新目标与标记、不补提交、installed 不动，更新删新目标并还原旧备份、旧条目保持；step6 清理失败保留已提交新态只记 `W-STK-CLEANUP` warning（支持 hooks 供测试注入失败）。
- 路径安全 `isSafeStackRel` / `validateStackFiles`（`stack-store.js:127`）：白名单字符、段数 ≤8、禁 `..`/隐藏段/前后斜杠、仅 `.md/.yaml/.json`、单文件 ≤2MiB、≤200 文件、总 ≤5MiB。

### 1.3 技术栈广场下载/校验/更新（`engine/cli/lib/stack-market.js`，新增）

- 常量：`STACK_REPO_OWNER='xyztony999'`、`STACK_REPO_NAME='ai-project-engine-stacks'`、`DEFAULT_BASE_URL`（raw main）、`BASE_ENV='APE_STACKS_BASE_URL'`；非法 base 回退默认并写诊断日志（`resolveBaseUrlInfo`，`stack-market.js:47`）。
- 请求头 `User-Agent: engine-cli/<版本>`、`Accept: */*`，不带 Authorization/Cookie；索引 10s/文件 15s 超时，网络错误/5xx 重试 1 次（300ms），4xx/坏数据不重试；索引 schema/字段/name 正则/path/files 安全校验（坏数据 E-STK-12 `indexBad`，网络 E-STK-11 `indexFetch`）。GUI 进程内 60s 索引缓存（方法 `getIndex`，`stack-market.js:226`；失败不缓存，`refresh` 强制）。
- `installFromMarket`（`stack-market.js:393`）：幂等/不降级/本地同名 E-STK-6/`--stack-version` 不等于当前 E-STK-10/`min_engine` E-STK-14（unknown 允许 + `W-STK-MINENGINE`）/下载逐文件 size+sha256 双验 + 落盘复验/校验失败重取 index 一次（main 竞态）/原子换入 + 恢复。
- `updateFromMarket`（`stack-market.js:427`）：指定/全部（all status updated/up-to-date/mixed + `results[]`；local skipped、legacy 不处理、不降级）；named local/legacy E-STK-4、未装 E-STK-7。
- `fetchMarketFile`（`stack-market.js:496`）：广场单文件预览按 index `files[]` 校验 size+sha256。

### 1.4 CLI `stack` 七动词 + forget 别名（`engine/cli/lib/stack.js` 重写、`bin/engine-cli.js`）

- `stackList`（`stack.js:265`）三源合并视图（`location`/`source` 全库统一，不再有 kind/bundled）、`inChain`、`usedByProjects`、`metaError`；无效 `--root` 只产 `warnings`（不报 RootError）。
- `stackSearch`/`stackInstall`/`stackUpdate`（`stack.js:353/424/458`）：`--json` 报告含 `source/location/dir/warnings/recovery`，错误经 `mapMarketErr` 映射为 `cli.stack.*` 短句；`stackInstall`/`stackUpdate` 成功更新时附 `usedBy`。
- `stackRemove`（`stack.js:522`）/`stackForget`（`stack.js:597`）：必须 `--yes`（E-STK-15 按 source 区分不可恢复/可重装文案）、legacy E-STK-4 `legacyReadOnly`、未装 E-STK-7、关联拒绝（`findAssociations`，`stack.js:164`）返回 `{status:'refused', code:'E-STK-13', projects[], warnings}`；成功真删目录与 installed 条目；`forget` 带 `deprecated:true`/`deprecatedNote`。
- 关联口径（`projectReferences`，`stack.js:90`）：项目本地同名栈记 `local-shadow` warning 不阻止；不可读（缺根/JSON 坏）记 `unreadable` warning；阻止 why = `active|depends|mounts`；`registry` 延迟 require。
- `stackScaffold`（`stack.js:603`）：复用 `stack-scaffold.js` 落本地栈库 `<stacks>/<name>`，写 installed.json（source local/version 0.1.0/files），作者取 `gitUserName`；同名 E-STK-1 走 `srv.stackScaffold.nameTaken`（不再有旧 E-STK-6 预检）；库上下文 check；不写引擎根/ownership。
- `stackAdopt`（`stack.js:690`）：项目 `profiles/<name>` move 进本地库 + 原件归档 `.archived/profiles/name-<ts>`；链内占用 refused；库内同名 E-STK-6 `cli.stack.adoptNameTaken`；不要求引擎根定位。
- `bin/engine-cli.js`：参数新增 `--yes`/`--stack-version`；正则改 `/^E-STK-\d+$/` 并集中在 `stackExitCode`（E-STK-11/12/13/14→2，其余 E-STK→3）；`--json` 下所有错误（用法/参数/库/下载/拒绝）在 stdout 输出 `{ok:false,error:{code,message}}`（message 为字典短句原文，非 JSON stderr 在未以 `${code} ` 开头时补前缀）；`stack` 异步动词（search/install/update）返回 Promise，脚本入口 `Promise.resolve(main(...)).then(process.exit)`，非 stack 命令保持同步返回值。
- `engine/cli/lib/lang/{zh-CN,en}.js`：按 D-SM-11 表新增/改写全部 `srv.*`/`cli.stack.*`/`cli.*` 键（含 `cli.root.notEngineRepo`、`cli.usage` 的 stack 段与 `use --stacks` 句、`cli.list.legend`、`cli.stack.legend`、`cli.check.c07.assetMissing`、`cli.doctor.d05.missing`、`cli.check.c03.unreachable`、`cli.sync.srcMissingNote` 等）；同步删除 7 个旧键；两语言 keyset 438 键相等（i18n.test 通过）。
- `pack.js` 删除 `profiles/<n>/` 映射与注释（`payloadRel('profiles/…')===null`）；`codex.js` / `dsh-skill.js` 去「payload/profiles 回退」文案改为本地栈库 + `engine-cli stack install <name>`。

### 1.5 GUI server 与新栈文件层（`engine/gui/server.js`、`lib/stack-files.js`、`lib/stack-scaffold.js`）

- `stack-scaffold.js`：落盘目录改为 `<baseDir>/<name>`（本地栈库布局）；`profile.yaml` 增 `version: 0.1.0` 与可选 `author`；E-STK-1 改 `t('srv.stackScaffold.nameTaken',{n1})`；新增导出 `gitUserName`（与 `lib/scaffold.js` 同算法，CLI 自包含不新增 DSH 依赖文件）。
- 新增 `lib/stack-files.js`：`normalizeRel`（逻辑 `profiles/<name>/<rel>` 或 `<rel>`，拒穿越/隐藏段）、`readStackFile`（仅 `.md/.yaml/.json`；`.md` 返 raw+html+editable；`.yaml/.json` 原文只读；512KB 上限）、`writeStackFile`（仅 `source==='local'` 且 `.md`，原子写，512KB）。
- 路由（`server.js`）：`GET /api/stacks`（`server.js:576`，`readStackInventory` 合并清单 + 新字段 + `engine.stacksDir` + `metaError` + `missing` 聚合）；`GET /api/stacks/:name`（596）；`GET/PUT /api/stacks/:name/file`（629/648）；`POST /api/stacks/:name/update`（666）；`POST /api/stacks/:name/remove`（691）；`POST /api/stacks`（751，本地库 scaffold + check + installed.json）；`/api/stack-market`（795）、`/:name`（817）、`/:name/file`（843）、`/install`（865）；`GET /api/engine/catalog`（896，origin `library|engine` + location/source/author/version）；`POST /api/projects/wizard`（922）白名单改本地库+legacy 且去掉 `if (catalog.length)`（空库走 `srv.wizard.stackCheckNoStacks`）；`GET /api/overview` 行新增 `missingStacks`；`/api/projects/:id/profiles` 自动带 origin `library`/`missingStacks`；docs 树范围不变（I-3 边界用测试固定）。
- 错误状态码按 D-SM-11.4：`E-STK-7`/`E-STK-10`→404、`E-STK-1/2/3/4/5/6/8/9/14/15`→400、只读编辑 403、legacy remove/update 400、上游下载/索引 502、引擎不可用 503。

### 1.6 工作流 RESOLVER（`engine/workflows/pipeline-generic.dwf.ts`）

- `RESOLVER` 栈资产解析由 `local/bundled` 路径直拼改为 `core.resolveStackFile(repo, name, rel)`（项目仓 → 本地用户栈库 → 旧引擎根）；文件内两处相关注释同步（第 35 行、第 151 行字符串内）。

### 1.7 引擎仓去内置与版本

- `engine-manifest.json`：`engine.version` → `1.2612.3`；`ownership.engine` 去 15 条 `profiles/<name>/`（保留其余 9 条）；note 按 D-SM-6 改写。
- `engine/cli/package.json`、`engine/gui/package.json` 同步 `1.2612.3`。
- 栈仓迁移完成与 push 已确认（`10-impl-stack-repo.md` §5；本段实跑 `git ls-remote https://github.com/xyztony999/ai-project-engine-stacks.git refs/heads/main` → `a3c181b3a7c4bf762d99451e3fac49c54e08a6b2 refs/heads/main`）后删除引擎仓 `profiles/` 目录（含本机 ignored `.mimosa/` 残留，不留空目录）。

## 2. 测试与验证（实跑）

### 2.1 门禁命令

| 命令 | 实跑结果 |
|------|----------|
| `cd engine/cli && node --test` | `# tests 164 / # pass 164 / # fail 0`（duration ≈ 6.7s） |
| `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`（duration ≈ 2.8s） |
| `node engine/cli/bin/engine-cli.js pack --target payload --out <tmp> --json`（临时目录） | 成功；`payload` 顶层无 `profiles` 目录（实跑输出 `payload has NO profiles dir`） |
| `node -e` 读 `engine-manifest.json` / cli / gui package | `engine.version=1.2612.3`，`ownership.engine` 9 条且无 `profiles/`；cli/gui 均 `1.2612.3` |
| `git ls-remote https://github.com/xyztony999/ai-project-engine-stacks.git refs/heads/main` | `a3c181b3a7c4bf762d99451e3fac49c54e08a6b2 refs/heads/main`（删除 `profiles/` 前核对） |
| `node -e` 字典键核对脚本 | 必选 60 键 zh/en 均存在；7 个退役键不存在；`zh`/`en` keyset 438 键相等（i18n.test 也通过） |

### 2.2 CLI 测试落地面

- 新增 `engine/cli/test/isolate-home.js`：require 时重定向 `USERPROFILE/HOME` 到 mkdtemp（早于 bin/stack/helper），导出 `home`/`restore`。
- 新增 `stack-store.test.js`：`libraryRoot` 覆盖/非法 E-STK-9；installed.json 缺失降级、损坏 E-STK-8、原子写、损坏元数据安全还原；锁占用 E-STK-9/陈旧破锁/withLibraryLock 同步异步释放；`isSafeStackRel`/`validateStackFiles`；**崩溃恢复 10 例**（无标记目标缺失+备份、标记目标缺失+备份、标记新装无备份、补提交、已提交、不匹配旧目标不删、未提交回滚、已提交清备份、孤儿备份<1h/>1h、>1h 清理顺序）每例二次恢复幂等；**显式错误路径**（新装 step5 失败不补提交、更新 step5 失败还原旧备份、step6 清理失败只 warning、step1~4 失败还原）。
- 新增 `stack-market.test.js`：本地 `node:http` stub + `APE_STACKS_BASE_URL` + `APE_STACKS_DIR` 隔离；search 过滤/`minEngineVerdict`/请求头（UA、无 Authorization/Cookie）；install 逐文件 sha256/installed.json/source/幂等/`--stack-version`/E-STK-10/E-STK-6；404·500 重试一次·网络断连重试一次·校验和不符·坏 JSON/schema/路径穿越/隐藏文件/超 2MiB/索引 500·404 → E-STK-11/12 且无 `.tmp`/目录/锁残留；min_engine E-STK-14 与 unknown 放行+`W-STK-MINENGINE`；update named/all（updated/up-to-date/mixed+`results[]`/跳过 local/不降级/usedBy/local/legacy/未装错误）；remove（--yes E-STK-15、registry+--root 关联 refused、成功、forget 别名、legacy）；预置 staging 残留后 CLI 正常安装并输出 `recovery.actions`；非项目 cwd/无 `--root` 全流程；文件预览/校验双验。
- 新增 `pipeline-generic.test.js`：从 `pipeline-generic.dwf.ts` 提取 RESOLVER 实跑 `node -e`，断言本地库栈的 `orchestrator/frontendAgent/specs/apiSpec/rules` 均解析为真实存在绝对路径；项目仓同名资产优先；临时旧引擎根 legacy 回退；缺栈退出非 0。
- 改写 `cli.test.js`（library fixture origin=library、legacy 夹具 origin=engine、缺失 `engine-manifest.json` 新文案与仅 manifest 根通过、`missingStacks` 三类）、`stack.test.js`（list 三源/无效 root warnings；scaffold 落库/E-STK-1 中英/零 ownership 写入；adopt move/归档/库回退激活 doctor 绿/占用/E-STK-4/E-STK-6；remove/forget E-STK-15/legacy/E-STK-7/refused 含 local-shadow·unreadable/成功真删/非项目 cwd）、`combo.test.js`（本地库 fixture 纯栈激活挂载到库、missingStacks）、`use.test.js`（sync 回退本地库 + legacy 用例）、`check.test.js`（库上下文 check PASS、C-01 元数据校验、C-03/C-07 新文案）、`doctor.test.js`（D-05 缺栈与 D-08 文案引导、missingStacks）、`pack.test.js`（`payloadRel('profiles/x/')===null`、payload 不含 profiles）、`yaml.test.js` + 固定夹具 `test/fixtures/yaml/{node-nestjs-mongo,vue3-engine}.yaml`（不再读仓库 `profiles/`）。

### 2.3 GUI 测试落地面

- 新增 `engine/gui/test/stack-market.test.js`（fakeHome + 本地 stub）：`GET /api/stacks` 空库/字段/missing 聚合/stacksDir/metaError；legacy 源与 catalog origin/location；栈文件 GET/PUT（md 渲染+可编辑保存+新建、yaml/json 只读、官方 403、穿越/超限/不支持扩展 400）；`POST /api/stacks`（落库、E-STK-1 中英、E-STK-2/3）；remove（缺 yes/refused+projects+warnings/成功/legacy 400/404）；update（local 400、legacy 400、未装 404、成功 usedBy、up-to-date、min_engine 400）；`/api/stack-market*`（列表字段、caching 60s、refresh=1、500/badIndex 502 短句、详情、文件预览与校验/网络失败 502、unknown minEngineVerdict）；`/api/stack-market/install`（成功/幂等/community/本地同名/min_engine/404/校验坏/坏索引/更新+usedBy）；catalog/wizard（本地库栈可选激活、未知栈 E-WIZ-4、空库 `srv.wizard.stackCheckNoStacks`）、docs 树边界（本地库栈不进项目文档树、项目本地栈照旧）。
- 改写 `gui.test.js`（:44-47 改断言新文案含 `不是项目仓或引擎根` 与 `engine-manifest.json`；profiles origin 允许 project/library/engine 且本地库 fixture 可选）、`improvements.test.js`（顶部 fakeHome 预置 react-vite-web/vue3-engine fixture；catalog/向导/`/api/stacks` 与 E-STK-1 断言；stack-scaffold 单测改库布局与 version/author）、`opensource.test.js`（BT-OS-23 栈名来源改夹具名，不再读 `profiles/`）。

## 3. 未做到 / 未验证项（gaps，如实登记）

1. **真实网络验收未做**：技术栈广场仅用本地 `node:http` stub 验证；未访问真实 `raw.githubusercontent.com/xyztony999/ai-project-engine-stacks` 做手动「广场加载 + 安装官方栈」（设计 D-SM-17.1 标为非 CI 手动验收）。
2. **15s 文件超时未实际等待触发**：网络错误/5xx 重试路径已用 socket 断连/500 实测（均重试一次后 E-STK-11），未用挂起 15s 的 stub 实测 AbortController 超时本身（避免测试长时间阻塞）。
3. **WinUI/CI/发版门禁未跑**：`check-res-keys.mjs`、`dotnet restore --locked-mode`、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、`engine-contract` 属 WinUI/CI/栈仓执行者；本段只实跑 CLI/GUI `node --test` 与 pack 闭包检查，未在并行改动后重跑 check-res-keys。
4. **文档未同步**：`engine/cli/README.md`、`engine/gui/README.md`、`engine/manual/**`、`README*.md`、`RELEASING.md`、`engine/05-workflow-adapter.md`、`.claude/commands/stack.md` 等归文档同步执行者，本次未改（按任务归属）。
5. **`website/` 连带未改**：按任务与设计纪律本段未触碰 `website/`（`sync-docs.mjs` 对 `profiles/` 的依赖归第二段网站最小改 / 另一执行者）。
6. **D-SM-6 与 D-SM-11 表的一处口径差**：D-SM-6 写「D-08 源缺失文案同引」，但 D-SM-11 改键表只列 `cli.doctor.d05.missing`；实现按 D-SM-14.4 意图在 `cli.doctor.probeSrcMissing` 追加了「若是技术栈，到技术栈广场安装或运行 stack install <name>」引导（zh/en 成对），未在 D-SM-11 表中逐字列出，特此登记。
7. **E-STK-5**：按 D-SM-10.3 仅在读取引擎版本做 `min_engine` 判断且引擎根缺席时降级为 `W-STK-MINENGINE` 警告（不抛错）；保留 `cli.stack.engineRootNotFound*` 字典键但无抛错路径。
8. **`stack remove` 崩溃窗口**：`removeInstalledFromDisk` 在锁内先删目录再原子写 installed.json；若写元数据失败会抛 E-STK-8（目录已删、元数据待用户修复），未做独立回滚/未列入 D-SM-17 崩溃恢复用例（D-SM-8.4 状态机针对 install/update 的 staging 协议）。
9. **GUI `engineRoot` 热切换与静态库模块**：`server.js` 的 core 经 `engine.js` 动态加载（支持设置页切换引擎位置），但 `stack-store/stack-market/stack.js` 为 `server.js` 静态 require（与现有 i18n/stack-scaffold 同模式）；测试已用临时引擎根副本验证 legacy/未知版本路径，若未来引擎位置指向不同版本副本，这些库模块仍取服务自身目录的一份。
