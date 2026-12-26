# Gate 2 验证报告 — engine-stack-market（第 1 轮）

> 📎 **文件级参考示例（demo）声明**：本报告是 `engine-stack-market` 交付的 Gate 2 验证记录。文中仓库名与所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）是公开约定的常量与示例链接；测试栈名（`demo-stack`、`p5-smoke-*`、`sm-*`、`react-vite-web` 等夹具名）、版本号（`0.1.0`、`0.9.0`、`1.0.0`、`1.2612.3` 等）、stub 响应、示例路径与命令行片段一律是中性示例或占位说明，只用于指称设计里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。本报告除本文件外未改动任何仓库文件，未做 git 写操作。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（独立技术栈仓库 · 本地用户栈库 · 技术栈广场 · 删除/缺栈/CLI/文档，目标版本 v1.2612.3） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-1~18、§2/§3/§7） |
| Gate 1 记录 | `01-gate1-report.md`（WARN）+ `01-gate1-recheck.md` / `-v2` / `-v3` / `-v4`（均 FAIL，v1.5 修正后定稿） |
| 实施记录 | `10-impl-stack-repo.md` / `11-impl-backend.md` / `12-impl-winui.md` / `13-impl-docs.md`（目录内无 `14-fix-*.md`：修复历史 compile 0 轮 + gate 0 轮 + docs 后修复 0 项，与实况一致） |
| 扫描路径 | `D:\Project\ai-project-engine`（工作区未提交改动，HEAD `7c22536`，无新 commit/tag）+ `D:\Project\ai-project-engine-stacks`（独立栈仓 `a3c181b`，`main`） |
| 扫描时间 | 2026-12-26 |
| 执行方式 | 只读核对设计/代码/测试/文档/栈仓 + 亲自实跑全部门禁命令；不修改交付物 |
| **判定** | **WARN**（无 CRITICAL 阻断；3 条建议项 W-1~W-3 + 5 条观察项 I-1~I-5，见 §9） |

## 0. 结论先行

1. **设计 D-SM-1~18 均有落地证据**：独立栈仓 public/MIT + 15 栈迁移（96 文件）、本地用户栈库（三层解析 + 下载校验和 + 崩溃恢复状态机）、删除关联拒绝、WinUI 两段式广场/详情/删除/编辑边界、CLI 七动词 + forget 别名 + E-STK-1~15、server 全部端点与 60 行中英短句逐字一致、向导空库 E-WIZ-4、catalog origin、工作流 RESOLVER、pack/csproj/CI 闭包无 `profiles/`、版本 1.2612.3 同步——逐条证据见 §4。
2. **门禁实跑**：CLI 164/164、GUI 92/92、`check-res-keys` 585 键/14 条、`dotnet build -c Release` 0 警 0 错、`smoke.ps1` exit 0、栈仓 64/64 + validate + build-index --check 全绿，均由本报告亲自执行（§0.1）。
3. **UI 元素级冒烟整包在本次实跑中出现 1 次瞬态失败（2 次整包：1 败 1 过）**：首轮整包 `smoke-ui.ps1` exit 1（329 `[ok]` / 1 `[FAIL]`，唯一失败为 SM-12 读按钮/链接 UIA `Name` 时抛异常返回 `<Name 属性不支持>`；其余段全部 0 FAIL）；随后 `-SmOnly` 复跑 SM 16/16 通过（exit 0）；整包第二轮 exit 0（330 `[ok]` / 0 `[FAIL]`，SM 16/16，与 `12-impl-winui.md` §2 #10 数值一致）。失败机理在驱动侧（`Program.cs:14691-14700` 读 `SafeName` 未等待重试，与同段 `cardChip` 的 `WaitUntil` 写法不一致），不是产品行为或断言语义失败；但因它与「整包 exit 0」门禁口径不符且会随机复现（本报告 2 次整包 1 次命中），记为建议项 W-3。
4. **3 条建议项**（均非 CRITICAL，不阻断交付本体）：
   - **W-1**：CLI `stack delete` / `stack uninstall` 别名被当成未知动词拒绝（`engine/cli/bin/engine-cli.js:362-370` 用 `rawVerb` 做 `known` 校验），与 D-SM-10.1、usage 文案、`engine/cli/README.md:39` 不符，且无测试覆盖。
   - **W-2**：`.github/ISSUE_TEMPLATE/bug_report.yml:20` 仍列「随发技术栈（profiles/）」选项，DR-03 文档同步遗漏（引擎仓已无 `profiles/`）。
   - **W-3**：`smoke-ui` 整包 SM-12 瞬态竞态（驱动侧 `SafeName` 未等待重试），整包首轮 exit 1。
5. **范围与纪律干净**：引擎仓无新 commit/push/tag（`reflog` 仍止于 `7c22536`，无 `v1.2612.3` tag），无暂存改动；`engine/INDEX.md` 仅有主会话既有的本批次登记块（非本交付改动）；`engine/design/` 只新增 `engine-stack-market/`；无敏感信息；栈仓只含设计允许内容（105 跟踪文件 = 96 栈文件 + 9 仓库文件）。
6. **未验证项如实**：真实网络手动验收、15s 超时实际等待、反向验证 ①a/①b/②~⑥/⑧~⑫、PR 触发实跑、`--p5only` 单跑、`Slow`/`BadPayload`/`BadIndexPath` 模式单测均在设计/实施记录中明确记为未做，未冒充已验证（§8）。

### 0.1 本报告亲自执行的门禁（命令与实跑结果）

| # | 命令（本会话实跑） | 结果 | 退出码 |
|---|--------------------|------|--------|
| 1 | `cd engine/cli && node --test` | `# tests 164 / # pass 164 / # fail 0`（duration ≈ 7.2s） | 0 |
| 2 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`（duration ≈ 3.1s） | 0 |
| 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | `双语串表校验通过（v2）：585 键成对 · 14 条规则通过` | 0 |
| 4 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | `已成功生成。0 个警告 0 个错误` | 0 |
| 5 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | `冒烟通过：隔离发布/端口/Mutex/家目录 + 全新用户路径 + 强杀回收 + 日志负面断言 全部成立`（含新增两条断言，§6.3） | 0 |
| 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`（整包，跑 2 次） | 第 1 次：**exit 1**（329 ok / 1 FAIL，SM-12 瞬态 UIA Name 读取失败）；第 2 次：**exit 0**（330 ok / 0 FAIL；SM 16/16；与 `12-impl-winui.md` §2 #10 一致） | 1 / 0 |
| 7 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -SmOnly` | `SM 段结束：过 16，败 0，用时 40s`；`smoke-ui 通过` | 0 |
| 8 | 栈仓 `node scripts/validate.test.mjs` | `# tests 64 / # pass 64 / # fail 0` | 0 |
| 9 | 栈仓 `node scripts/validate.mjs` | `校验通过：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 10 | 栈仓 `node scripts/build-index.mjs --check` | `index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| 11 | `gh repo view xyztony999/ai-project-engine-stacks --json visibility,...` | `PUBLIC` / `isPrivate:false` / `isFork:false` / `isEmpty:false` / `defaultBranchRef.name:"main"` / `licenseInfo.key:"mit"` | 0 |
| 12 | `gh run list --repo xyztony999/ai-project-engine-stacks --limit 5 --json ...` | 运行 `51821958955`（`push`·`main`·`a3c181b`）`conclusion:"success"` | 0 |
| 13 | `gh api repos/xyztony999/ai-project-engine-stacks/branches/main/protection` | `required_status_checks: ["validate","engine-contract"]` · `strict:true` · `required_approving_review_count:1` · `allow_force_pushes:false` · `allow_deletions:false` | 0 |
| 14 | `node website/scripts/sync-docs.mjs` | `[sync-docs] 完成：17 篇文档、15 个技术栈、5 个资源`（读 `website/data/stacks.json` 快照） | 0 |
| 15 | `node engine/cli/bin/engine-cli.js pack --target payload --out <tmp> --json` | 成功；payload 顶层 `['agents','commands','engine','engine-manifest.json','LICENSE','rules','skills']`，**无 `profiles` 目录** | 0 |
| 16 | `node engine/cli/bin/engine-cli.js stack delete foo --yes --json`（及 `uninstall`） | `{ok:false,error:{code:"E-STK-USAGE",...}}` | 3（W-1 复现） |
| 17 | 临时 `APE_STACKS_DIR` 库 + `HOME/USERPROFILE` 隔离直跑 `stack remove` / `list` | 缺 `--yes` → `{ok:false,error:{code:"E-STK-15",message:<confirmRemoveLocal>}}` exit 3；不存在 → E-STK-7 exit 3；`stack list --json` 显示 `demo-stack:library:local:0.1.0`；成功 remove → `{status:"removed",source:"local",reinstallable:false}` exit 0，目录删除 | 3/3/0/0 |

未由本报告实跑：`dotnet restore --locked-mode`（未跑；构建走了既有还原缓存，`packages.lock.json` 无改动）、`cd website && pnpm build`（未跑；`sync-docs.mjs` 已实跑；`13-impl-docs.md` §7 记录构建 exit 0）、真实网络访问 `raw.githubusercontent.com/xyztony999/ai-project-engine-stacks`（未跑；设计与实施记录均标为非 CI 手动验收）。

## 1. 激活链与引擎规则扫描（GR-01~GR-06）

**激活状态**：引擎仓 `.claude/settings.json` 为 `{"env":{"ACTIVE_PROFILE":"","ACTIVE_STACKS":""}}`，`.claude/.profile-mounts.json` 为空挂载——**纯引擎态（裸工作区），未激活后端栈/前端栈**。按 `.claude/skills/validation/SKILL.md:299-305`：Gate 2 §1/§2 的栈规则清单**不适用**（报告注明「未激活后端栈/前端栈，按激活链组装的栈规则扫描不适用」）；引擎机制条目 GR-01~GR-06 与引擎级规则 ER/DR 仍执行如下。

| 编号 | 检查项 | 结果 | 证据（实读/实跑） |
|------|--------|------|------------------|
| GR-01 | 代码提交前必须执行激活层规则扫描 | PASS（引擎机制层；栈规则层不适用） | 本报告对全部改动面逐文件核对（§4/§5/§7）；门禁 1~15 全部本会话实跑（§0.1）。工作区无提交，交付尚未入库 |
| GR-02 | 代码变更必须编译通过 | PASS | `dotnet build engine/gui-winui -c Release` → `0 个警告 0 个错误`（§0.1 #4）；CLI/GUI 为 Node 脚本，`node --test` 全量通过（#1/#2） |
| GR-03 | 新增/修改接口必须补 E2E 测试 | PASS | 本交付为 CLI + 本机 HTTP 服务 + WinUI，无 Controller 层。E2E 覆盖：CLI `stack-market.test.js` 走 install→update→remove/forget/refused/legacy 全链路（含本地 http stub，`engine/cli/test/stack-market.test.js:159-600`）；GUI `stack-market.test.js` 起真实 server 覆盖全部新端点（`engine/gui/test/stack-market.test.js:221-950`）；UI 冒烟 SM-01…SM-16 走真实窗格/端点（`engine/gui-winui/tools/smoke-ui/Program.cs:13764-14800`，`-SmOnly` 16/16 通过） |
| GR-04 | 测试代码必须编译通过 | PASS | `node --test` 164/164（CLI）、92/92（GUI）实际运行通过；`dotnet build` 含测试驱动 `SmokeUi.csproj` 构建（由 `smoke-ui.ps1` 步骤 2 实测成功，§6.4） |
| GR-05 | 前后端契约必须逐一对齐 | PASS | §3 AL-001~AL-005；`D-SM-11` 60 行中英短句与 `engine/cli/lib/lang/{zh-CN,en}.js` 逐字脚本比对 **0 偏差**；`D-SM-15` 69 行文案与 `Strings/*/Resources.json` 逐字脚本比对 **0 偏差** |
| GR-06 | 前后端对齐检查必须在标记前端任务完成前执行并记录结果 | PASS | 本节 + §3 即检查记录；与 `12-impl-winui.md` 的 WinUI 实跑结论一致 |

## 2. 测试覆盖率

**覆盖率未测（项目未声明门槛）**。实读 `README.md` / `README.en.md` / `RELEASING.md` / `CONTRIBUTING.md` / `engine/cli/package.json` / `engine/gui/package.json` 均无覆盖率门槛声明（`grep -n "覆盖率\|coverage"` 0 命中），按 Gate 2 规则不报数、不自行定硬指标。

## 3. 前后端接口对齐（AL-001~AL-005）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| AL-001 | 后端接口路径 vs API 文档 | PASS | 设计 §3.1 的 13 组端点在 `engine/gui/server.js` 逐条实现：`GET /api/stacks`（`:576`）、`POST /api/stacks`（`:751`）、`GET /api/stacks/:name`（`:596`）、`GET/PUT /api/stacks/:name/file`（`:629`/`:648`）、`POST /api/stacks/:name/update`（`:666`）、`POST /api/stacks/:name/remove`（`:691`）、`GET /api/stack-market`（`:795`）、`GET /api/stack-market/:name`（`:817`）、`GET /api/stack-market/:name/file`（`:843`）、`POST /api/stack-market/install`（`:865`）、`GET /api/engine/catalog`（`:896`）、`GET /api/projects/:id/profiles`（`:445`）、`GET /api/overview`（`:473`）、`POST /api/projects/wizard`（`:922`）。广场用 `/api/stack-market*` 前缀避开 `:name` 吞并（`server.js:793` 注释） |
| AL-002 | 前端 Action 调用路径 vs 后端接口路径 | PASS | `EngineApi.Stacks.cs:250-337` 新增 7 个方法（GetStackFileAsync / SaveStackFileAsync / RemoveStackAsync / GetStackMarketAsync / GetStackMarketDetailAsync / GetStackMarketFileAsync / InstallStackAsync），分别调 `api/stacks/{name}/file`、`api/stacks/{name}/remove`、`api/stack-market[?refresh=1]`、`api/stack-market/{name}`、`api/stack-market/{name}/file`、`api/stack-market/install`；页面调用点：`StacksPage.xaml.cs:134-155,315-342`、`StackMarketDetailPage.xaml.cs`、`StackDetailPage.xaml.cs:564-628`、`ProjectDetailPage.xaml.cs:298-341`、`ActivateSection.xaml.cs:183-235`。SM-01…SM-16 实跑覆盖（§6.4） |
| AL-003 | 接口入参/返回字段 vs 前端字段 | PASS | `EngineApi.Stacks.cs` DTO（`StackSummary`/`StackDetail`/`StacksList`/`CatalogStack`/`StackRemoveResult`/`StackMarketItem`/`StackMarketDetail`/`StackInstallResult` 等）与 `server.js` 响应字段逐一对应（`server.js:248-280,315-341,584-590,604-626,832-840,871-887`）；`ProfilesResult.MissingStacks`（`EngineApi.Project.cs:27`）对 `listProfiles` 的 `missingStacks`；`ProjectOverviewRow.MissingStacks`（`EngineApi.cs:58-71`）对 `/api/overview` 行（`server.js:482-500`） |
| AL-004 | 枚举值前后端一致 | PASS | §2.1 枚举：`location` project/library/legacy、`source` official/community/local/legacy、`origin` project/library/engine（legacy 投影 engine）、`minEngineVerdict` compatible/incompatible/unknown、install/update/remove `status`、关联 `why`；实读 `core.js:764-781`、`server.js:186-211,323-340,906-915`、`StacksViewModel.cs:112-118`、`StackMarketViewModel.cs`、`IncubateWizard.xaml.cs:32-34` 一致；GUI/CLI 测试逐值断言 |
| AL-005 | 错误码前端可识别 | PASS | E-STK-1~15 归属按 §2.3：`engine/cli/bin/engine-cli.js:153-185`（`E-STK-11/12/13/14`→2，其余 E-STK→3；`--json` 输出 `{ok:false,error:{code,message}}`）；`server.js:343-371`（notFound→404、localNameTaken/minEngine→400、E-STK-11/12→502、E-STK-4/8/9→400）与 `691-748`（remove 404/400/200 refused）；WinUI `EngineApiException` 原样显示服务端中英短句（`StacksPage.xaml.cs:344-354`、`ProjectDetailPage.xaml.cs:321-332`）；`D-SM-11` 短句表 60 行与字典逐字 0 偏差；SM-11/SM-13 实测 refused/404/502 短句逐字一致 |

## 4. 设计决策 D-SM-1~18 落地逐条核对

| 决策 | 判定 | 证据（文件:行 / 实跑） |
|------|------|------------------------|
| D-SM-1 总体范围与三块结构（独立栈仓 + 本地栈库 + 去内置；三层解析） | PASS | 三层解析：`core.js:130-149`（resolveStackFile 项目→本地库→legacy）、`154-169`（srcRootFor）、`197-248`（readManifests 合并顺序 project→library→legacy，library/legacy 仅 techstack）、`291-306`（resolveStackDir）；`core.js:759-794` 输出 `origin`（project/library/engine）与 `location`；CLI 测试 `cli.test.js` 三源/legacy 子例、`combo.test.js` 库栈纯栈激活、`pipeline-generic.test.js` 三层解析全过；`server.js:896-918` catalog `origin:'library'|'engine'` + `location`。engine 仓无 `profiles/`（`ls profiles` → No such file or directory；`git status` 删 97 文件） |
| D-SM-2 独立栈仓（public MIT、目录结构、README 徽章、MAINTAINERS、常量只在 stack-market.js） | PASS | `gh repo view`：PUBLIC / MIT / main / 非 fork 非空（§0.1 #11）；栈仓跟踪 105 文件 = 96 栈 + 9 仓库文件（LICENSE/README/CONTRIBUTING/MAINTAINERS/index.json/3 scripts/CI，`git ls-files \| wc -l`）；README 两枚徽章（`README.md:3-4`）、版本与兼容/元数据/许可/英文摘要；`CONTRIBUTING.md:1-40`（中性示例 📎、元数据/文件纪律/CI/MIT）；`MAINTAINERS` 登记 `@xyztony999`；引擎仓 owner/repo 常量仅 `engine/cli/lib/stack-market.js:13-16`（`grep` 全仓再无第二处常量定义） |
| D-SM-3 元数据契约（可选字段 + index.json schema/派生/排序/无时间戳） | PASS | 栈仓 15 个 `profile.yaml` 各插入 6 行元数据（脚本逐文件核对：96 文件全数匹配，15 profile 各 6 行；`min_engine: 1.2612.3`/`version: 1.0.0`/`tier: official`/`author: xyztony999`/`maintainers: [xyztony999]`/`description`）；`index.json` schemaVersion 1 / repo 常量 / 15 栈 96 文件 / 升序 / `path: stacks/<name>` / sha256（`sha256sum` = `4d0da15a...0ab9e`，与 `10-impl-stack-repo.md:59` 一致）；引擎 C-01 可选字段出现才校验：`core.js:931-954`（含 min_engine 格式）与 `check.test.js`「C-01 可选元数据字段格式校验」；`stack-scaffold.js:114-133` 生成 `version: 0.1.0` 与可选 `author`（`improvements.test.js` 单测断言）；`01` 未声明 `description` 时 C-01 仍通过（测试子例） |
| D-SM-4 栈仓校验/CI/兼容规则 | PASS | 栈仓 `validate.mjs`（契约/元数据/文件/索引四面）：实跑 15 栈 96 文件 447711 字节通过；`build-index.mjs --check` 一致；`validate.test.mjs` 64/64；`.github/workflows/validate.yml` 两 job（validate：test+validate+--check；engine-contract：`ENGINE_REF: v1.2612.3` + 存在性探测 + 回退 `main` 并 `::notice::` + 逐栈真实 `engine-cli check` 接受 PASS/WARN）；GitHub 运行 `51821958955` success（§0.1 #12）；引擎 `minEngineVerdict`：`stack-market.js:99-106`（未声明→compatible；当前版本/格式坏→unknown；逐段数值比较）；cli 测试 min_engine 14 / unknown 放行加警告；栈仓 README「版本与兼容」写明更新边界 |
| D-SM-5 15 栈迁移 | PASS | 15 栈名单与设计 §0.4 引用的迁移前 `engine-manifest.json:36-50` 一致（当前 manifest 已去 15 条；实读栈仓 `stacks/` 15 个目录 = `index.json` 15 名，与 `10-impl-stack-repo.md` §2.2 页表一致）；96 文件（97 跟踪 − 唯一 0 字节 `.gitkeep` 已删）；`find stacks -name ".*"` 空、无符号链接/子模块；脚本以 `git show HEAD:profiles/...` blob 逐字节比对 81 个非 profile 资产**全等**，15 个 profile 仅增 6 行元数据；`index` 记录 96 文件/447711 字节；CI 绿（§0.1 #11-13）；分支保护 required checks validate+engine-contract、strict、PR 1 人、禁 force push/删除；迁移校验清单逐项有证据（manifest/pack/publish/validate/tests/strings/smoke，§6）；`ENGINE_REF=v1.2612.3` 当前在引擎仓尚无 tag（`git tag` 只有 v1.2612.0~2、client-v1.2612.1~2），workflow 按设计回退 `main`，`10-impl-stack-repo.md` §5/§7-1 已如实登记 |
| D-SM-6 引擎仓去内置 + core 改造 | PASS（功能层；W-1 属 D-SM-10） | `engine-manifest.json`：`engine.version=1.2612.3`，`ownership.engine` 9 条无 `profiles/`，`ownership.project` 保留 `profiles/`，note 按 D-SM-6 改写；`pack.js` diff 删 `profiles/<n>/` 映射（测试 `pack.test.js` 断言 `payloadRel('profiles/react-vite-web/')===null` 且 buildPayload 无 profiles）；实跑 pack payload 无 profiles（§0.1 #15）；`EngineGuiWinUI.csproj:80-87` 闭包只留 manifest/cli/gui/doc-center，无 `profiles/**` 无 `.claude/**`，`<Version>1.2612.3</Version>`（`:33`）；`build-winui.yml:100-107` 必检目录只留 `engine-root/engine/doc-center`，`engine-root/profiles` 列入禁止存在；`smoke.ps1:77-78` 断言闭包无 profiles（实跑 `[ok]`）；`smoke.ps1:153-155` 全新用户 `GET /api/stacks` 空（实跑 `[ok]`）；`validateRoot` 接受 `engine-manifest.json`（`core.js:33-45`，测试 `cli.test.js` 仅 manifest 根通过 / 空目录仍 RootError + 新文案含 `engine-manifest.json`）；`readManifests` 三层（`:197-248`）；`srcRootFor`（`:154-169`）、`resolveStackFile`（`:130-149`）、`existsInEither`（`:190-192`）、`canonicalSrc`（`:446-470`）均接入本地库；`listProfiles`（`:759-794`）origin/location + `missingStacks`；`checkProfile` 支持 `opts.library` 跳过根校验与 C-09（`:893-896,1119-1127`）；`activateCombo` 逻辑 `src` 不变、经 `resolveAssetAbs` 挂载库资产、返回 `missingStacks`（`:1251-1388`，测试 `combo.test.js` 挂载内容断言）；`syncMounts`（`:1432-1474`）与 `doctor` D-05/D-08 文案（测试 `doctor.test.js` 新增 D-05/D-08 引导断言）；`readStackInventory`（`:252-288`）、`resolveStackDir`（`:291-306`）；工作流 `RESOLVER` 改调 `core.resolveStackFile`（`engine/workflows/pipeline-generic.dwf.ts` diff `:148-151`，`:35` 注释同步；`pipeline-generic.test.js` 3 例：库栈/项目优先/legacy/缺栈非 0）；`engine/05-workflow-adapter.md:84` 同步 |
| D-SM-7 本地用户栈库（路径/布局/元数据/容错/测试隔离） | PASS | `stack-store.js:28-37`：`APE_STACKS_DIR` 绝对路径优先、非法抛 E-STK-9 `cli.stack.invalidLibraryDir`，否则 `os.homedir()/.ai-project-engine/stacks`；`installed.json` schemaVersion 1 原子写（`:185-198`）、容错读（`:155-177`：缺失→local、损坏→降级+metaError）、写严格（`:179-183`→E-STK-8）；`scanLibrary`（`:203-243`）跳过 `.` 开头目录、含 source/version/metaErr/parseOk；锁/暂存布局（`.tmp/.staging/.lock`）见 `recoverLibrary/commitStaged`；`stack.js` 对 `registry` 延迟 require（`stack.js:151-161`）；CLI 测试隔离 `engine/cli/test/isolate-home.js`（require 在任何 bin/stack/helper 之前）+ 9 个测试文件引用 + `APE_STACKS_DIR`；GUI 测试 `fakeHome`（`gui.test.js:13-14`、`stack-market.test.js` 顶部、`improvements.test.js`）；`stack-store.test.js` 覆盖路径/元数据/锁/安全/恢复全量；GUI `stack-store` 容错亦经 `/api/stacks` metaError 测试（`stack-market.test.js:836-855`） |
| D-SM-8 下载/安装/更新协议（数据源/校验/原子性/崩溃恢复） | PASS | 常量/头部/超时/重试：`stack-market.js:13-22,122-156`（UA `engine-cli/<ver>`、`Accept:*/*`、无 Authorization/Cookie；索引 10s、文件 15s；网络/5xx 重试 1 次 300ms；4xx 不重试）；索引校验 `:164-199`（schemaVersion/字段/name 正则/path/files 安全）；缓存 `:226-236`（60s、失败不缓存、refresh 强制；GUI 传 `useCache:true`，`?refresh=1` 走 `server.js:801`）；下载 `:270-310`（并发 4、逐文件 size/sha256、落盘复验、文件集比对、路径包含校验、失败清临时目录）；路径安全 `stack-store.js:113-144`（白名单字符/段数≤8/禁隐藏段/扩展名 .md/.yaml/.json/单文件≤2MiB/≤200 文件/≤5MiB）；`validateStackFiles` 用于 index 与下载双侧；`downloadAndCommit` `:315-380`（重取 index 竞态一次；min_engine E-STK-14；unknown 加 `W-STK-MINENGINE`）；写入顺序/恢复表 `stack-store.js:578-650` + `355-544`（备份 `old-*` → 原子标记 `new-<name>.json` → 换入 → 原子写 installed → 清备份/标记；逐状态恢复含补提交/回滚/绝不删目标/孤儿备份/元数据损坏安全还原/>1h 清理；幂等）；显式错误路径（step5 新装不补提交、更新还原旧备份、step6 只 warning）；锁 `:247-291`（`wx`、`{pid,ts}`、10min 陈旧可破、E-STK-9）；`withLibraryLock`：取锁→`recoverLibrary`→执行（`:547-572`）；测试 `stack-store.test.js` 10 个崩溃用例 + 4 个显式错误用例 + 二次恢复幂等；`stack-market.test.js` 预置 staging 恢复/校验失败无残留/重试/E-STK-6/10/11/12/14/unknown |
| D-SM-9 删除语义与关联校验 | PASS | 真删：`stack.js:522-595`（`readInstalledStrict` 暴露 E-STK-8 → `--yes` 缺失 E-STK-15 按 source 区分文案 → `findAssociations` → refused 结构 `{status,code:'E-STK-13',error,stack,projects,warnings}` → `withLibraryLock` 内 `removeInstalledFromDisk`）；legacy → E-STK-4 `cli.stack.legacyReadOnly`；API `server.js:691-748`（缺 yes 400 `srv.stacks.confirmRequired`；legacy 400；404 `srv.stacks.notFound`；refused 200 + projects/warnings；成功 removed/`reinstallable`）；关联口径 `stack.js:90-149`（local-shadow 警告不阻止、unreadable 警告、active/depends/mounts）；注册表延迟 require；`stack.test.js`/`stack-market.test.js` 断言 refused `projects[].why` 与目录仍在、成功目录+installed 条目消失、forget 别名、legacy；GUI 测试 refused/success/legacy/404；WinUI 确认框/拒绝 InfoBar+面板/项目链接/跳转不跳走（`StackDetailPage.xaml.cs:564-628`、`204-229` 隐藏 legacy 删除钮）；SM-09/10/11 实跑通过 |
| D-SM-10 CLI `stack` 子命令、`/stack` 命令 | **部分通过（W-1）** | 七动词分发：`engine-cli.js:359-387`；实现：`stack.js:265`（list）、`353`（search）、`424`（install）、`458`（update）、`522`（remove）、`597`（forget 别名）、`603`（scaffold）、`690`（adopt）；退出码与 JSON 错误出口：`engine-cli.js:153-185`（E-STK-11/12/13/14→2，其余→3；refused 报告 exit 2；所有错误 `--json` 走 stdout `{ok:false,error:{code,message}}`）；正则 `/^E-STK-\d+$/`（`stackExitCode`）；不依赖项目根（测试「非项目 cwd、不带 --root」）；`scaffold` 落本地库+库上下文 check（`stack.js:603-654`；`stack.test.js` 落库/E-STK-1 中英/无 ownership 写入）；`adopt` move + `.archived/profiles/<name>-<ts>` + 链内占用 refused + 库内同名 E-STK-6（`stack.js:690-765`）；`/stack` 文档全文重写（`.claude/commands/stack.md:1-110`：命令表/纪律/缺栈排障/E-STK 表/create·edit·adopt·remove 语义）；字典 60 行逐字一致（§3 AL-005）；**W-1**：`remove` 的 `delete`/`uninstall` 别名在 `engine-cli.js:362-370` 用原始动词做 `known` 校验，实跑被拒（§9 W-1） |
| D-SM-11 本机服务 API 契约与短句 | PASS | 端点与状态码见 §3 AL-001/AL-005；既有端点改造：`GET /api/stacks`（`server.js:576-594`，`readStackInventory` 合并 + 新字段 + `engine.stacksDir` + `metaError` + 顶层 `missing`）、`GET /api/stacks/:name`（`:596-627`，`files` 逻辑前缀、`source/location/.../dir`、`engineProjectId:null`）、`POST /api/stacks`（`:751-791`，库内 scaffold+installed.json+库上下文 check、E-STK-1 走 `srv.stackScaffold.nameTaken`、无引擎根注册依赖）、`GET /api/engine/catalog`（`:896-919`，origin library\|engine + location/source/author/version）、wizard 白名单（`:941-964`：去掉 `if (catalog.length)`，空库 `srv.wizard.stackCheckNoStacks`，非空 `stackCheckFailed`）、`/profiles`（`:445` + `listProfiles` origin library/missingStacks）、`/overview`（`:473-505` 行 `missingStacks`）；新栈文件层 `engine/gui/lib/stack-files.js`（`normalizeRel` 19-47 拒穿越/隐藏/别名、`readStackFile` 64-94 仅 .md/.yaml/.json + 512KB + md 渲染/可编辑判定、`writeStackFile` 96-126 仅 local .md 原子写）；广场文件预览按 index size+sha256（`server.js:843-863` + `stack-market.js:496-512`）；`srv.*`/`cli.*` 短句 60 行逐字 0 偏差；i18n keyset 438 键相等（`i18n.test.js` 通过）；`docs.js` 未改（I-3 预期收缩有测试固定：`stack-market.test.js:856+` docs 树边界）；`POST /api/projects/wizard` 测试覆盖空库/非空库两条 |
| D-SM-12 WinUI 两段式技术栈页 + 广场详情页 | PASS | `StacksPage.xaml`：两分段 `StacksTabInstalled`/`StacksTabMarket`（`:75-80`）、缺栈面板（`:89-90`）、广场搜索/层筛选/刷新/态区/网格/卡片（`:241-327`）；`StacksPage.xaml.cs`：切换只切 Visibility（`:163-182`）、首次切入才拉广场（`:170,202-232`）、搜索本地过滤/层筛选/刷新/重试（`:270-290`）、安装/更新统一 `InstallStackAsync` + toast/busy/失败短句（`:315-342`）、缺栈行一键安装（`:134-155`）、`OnNavigatedTo`/`CaptureState`（`:43,65-78`）；`StacksViewModel.cs`：`StackCardVm.BuildChips` 固定顺序 layers→env→assets→author（有才加）→version→source（`:90-117`）、`MarketCardVm` 状态机（`:150-213`）、`FilterMarket`（`:280-290`）；`StackMarketDetailPage.xaml(.cs)`：WindowTitle 覆写（`:44-45`）、404/失败/加载/正常四态（`:53-56,180`）、信息区、只读 `FileViewPane`（IdPrefix `StackMarketFile`，`CanEdit=false`）、仓库链接 `NativeLauncher`、安装/更新、返回落广场段；`NavigationRegistry.cs:26,44` + `MainWindow.xaml.cs:300,313`；`StackMarketViewModel.cs` 投影；SM-01…SM-07 实跑通过 |
| D-SM-13 已安装详情、删除/拒绝、新建与编辑边界 | PASS | 详情页去「引擎目录未注册」面板（`StackDetailPage.xaml` 无 Register/NotRegistered/PickFileText；diff 删除）；始终 `FileViewPane`（`StackDetailPage.xaml.cs:286,294`）；文件读写走 `GetStackFileAsync`/`SaveStackFileAsync`（`:415` 编辑钮 `editable` 控制）；只读提示 `StackDetailPage.xaml.cs:207`（`StackDetail.ReadOnlyHint`）；legacy 隐藏删除钮（`:204`）；删除确认区分 local/official（`:564-571`）、`removed`→pending notice→回列表（`:581-582`）、`refused`→Warning InfoBar `RemoveBlockedMsg` + 阻止面板（`:589-621`）、错误 InfoBar；`StackWizardViewModel.cs:80` 注释已改；向导文案由串表改值（`StackWiz.NameHint`/`PathPreview` 已验证）；`IncubateWizard.xaml.cs:23-35` 按 `Origin == "engine"` → `AddWiz.LegacyStack`、否则 `AddWiz.BundledStack`（值=本地栈库）；7 个旧键已删（串表脚本核对不存在）；`StackDetail.GuideSub` 改值；SM-08/09/10 实跑通过；P5-G1/G2/G3 实跑通过 |
| D-SM-14 缺栈提示四处 + 一键安装 | PASS | 检测口径 `core.js:474-499`（active/depends/mounts，不联网），`listProfiles`/`doctor` 带 `missingStacks`；`/profiles`（`server.js:445`）、`/overview`（`:482-500`）、`/api/stacks`（`missingAggregate` `:298-312`）均返回；项目列表卡 `ProjectListViewModel.cs:143-146,193-194` + `ProjectListPage.xaml:287` `ProjectCardMissingStacks`（无数值按钮）；项目详情面板 `ProjectDetailPage.xaml:307-342` + `.xaml.cs:298-341`（逐个安装、首败即停、成功 toast、`RequestRefresh(StackInstalled)`）；激活区 `ActivateSection.xaml:46-56` + `.xaml.cs:171-235`（`/profiles` 源、`MutedPart` 三分支 `:248-251`、成功 `LoadAsync`）；技术栈页缺栈面板 `StacksPage.xaml.cs:134-155` + `StacksViewModel.MissingStackVm`；失败态 InfoBar 服务端短句（404/502/minEngine）；`RequestRefresh` 合并规则（`ProjectDetailPage.xaml.cs:284-296`）、`ActivateSection.SetRow` 对 `StackInstalled` 重取（`:102-108`）；GUI 测试 missing 聚合/overview/profiles/wizard；SM-12 断言语义通过（首轮整包因驱动 UIA 竞态在读取按钮 Name 处失败，见 §6.4/W-3；`-SmOnly` 16/16 通过）；SM-13 失败态实跑通过 |
| D-SM-15 WinUI 文案与 `check-res-keys` 过关方式 | PASS | 脚本解析 D-SM-15 表 69 行（62 新 + 7 改）与 `Strings/{zh-CN,en-US}/Resources.json` 逐字比对：**0 偏差**；7 个删除键在 zh/en 均不存在；两语言各 **585 键**且 keyset 相等；`check-res-keys.mjs` 实跑 `585 键成对 · 14 条规则通过`；`ZH_NATIVE_ONLY` 新批 67 条（`:210-276`）+ `StackWiz.PathPreview` 出处更新（`:163`），`PageStacks.MarketRefresh` 不列（走 R6）；`KEY_PREFIX` 加 `StackMarket`（`:397`）；`PageStacks.MarketRefresh` 同值 `刷新`/`Refresh` 与设计一致 |
| D-SM-16 打包/发版/CI 与 DR-03 文档同步 | PASS（残留 W-2 一处） | 逐项见 §7：RELEASING 7 处（`:7,15,18,24,33-39,62,79,82,92,108,113-114`）、build-winui.yml（`:100-107`）、deploy-website.yml（`:19`）、smoke.ps1（`:77-78,153-155`）、smoke-ui.ps1 `-SmOnly`（`:8,11,18,68`）、README/README.en/engine README/手册 02·03·04·06·08/02·03·05·07 规格/`.claude/commands` 四份/cli·gui·gui-winui README/website 快照与脚本/CONTRIBUTING/PR 模板；版本基线 1.2612.3（`grep 1.2612.2` 除历史设计/INDEX 外 0 条）；**W-2**：`.github/ISSUE_TEMPLATE/bug_report.yml:20` 仍列随发技术栈选项（§9） |
| D-SM-17 验证计划（测试矩阵/冒烟/反向/未验证项） | PASS（W-3 见 §9） | 门禁实跑见 §0.1；测试矩阵逐项见 §6.1~6.2；SM 段 SM-01…SM-16 已写入 `Program.cs:13764-13787` 与头注 `:104-105`；旧段播种/引擎根 fixture/P5 改写/`P5LibraryPath`/`SafeProfiles`/P5-C4 芯片/P5-G2/G3/G4/G5/G7 均在 `Program.cs` 实读落地并由整包实跑覆盖（P5 62 过 0 败 13 不覆盖；P6 34/34；PM 26 过/3 不覆盖；OS 30/30；UC 15/15）；反向验证仅 ⑦ 两条实测（`12-impl-winui.md` §2 #6-7、§4），其余如实列为未做；未验证项见 §8 |
| D-SM-18 风险、边界与不做的事 | PASS | 无自动联网下载（`core.js` 的 list/doctor/activate/sync 无网络调用；`stack-market.js` 只在显式 CLI/API 动作时请求）；无 token/Authorization（`stack-market.js:122-127` + 测试断言）；不自动迁移 legacy（`core.js` 只读回退，不写）；`website` 只做 Q13 最小快照改（§7）；docs 树边界按 I-3 保留并用测试固定；未做列表（评分/评论/依赖解析/签名等）均未实现 |

## 5. 范围与纪律核对

| 检查项 | 结果 | 证据 |
|--------|------|------|
| 引擎仓无 git commit/push/tag | PASS | `git log --oneline -5` 仍为 `7c22536` 起；`git reflog -5` 无新提交；`git tag --list` 6 个（无 `v1.2612.3`）；`git diff --cached` 为空；无 stash |
| `engine/INDEX.md` 未动 | PASS（工作区有主会话既有登记） | `git diff engine/INDEX.md` 仅新增 `engine-stack-market` 登记条（+6 行，位于 `engine/INDEX.md:160-165` 批次块），内容为主会话按设计的登记，与 `00-decisions.md:16,47` 与 `11-impl-backend.md:11` 自述一致；交付本身未改该文件 |
| 设计历史未改（新记录除外） | PASS | `git status --porcelain engine/design` → 仅 `?? engine/design/engine-stack-market/`；既有 `engine/design/**` 无修改 |
| 无敏感信息（ER-05） | PASS | 对新增/改动文件与栈仓扫描 `ghp_/github_pat_/sk-/AKIA/BEGIN PRIVATE KEY/password=/token=` 零真实命中（仅第三方 node_modules 示例与栈仓技术文档里的 `wrangler deploy` 命令）；`.wrangler/` 被 `.gitignore:8` 忽略且 `git ls-files .wrangler` = 0；无 `.env`/key 文件进入状态；栈仓仅公开 owner/repo 常量与公开链接；测试 stub 为 loopback HTTP |
| ER-01/ER-02（叠加原则/槽位纪律/📎 声明） | PASS | 设计、4 份实施记录与本报告均有文件级 📎 声明；新增示例处均带 📎（`engine/03-extension-guide.md:53`、`.claude/commands/stack.md:86`、`engine/manual/06-stacks.md:48,74` 等）；`stack-market.js` 的 owner/repo 常量按 D-SM-2.4 唯一定义；`engine/` 内（design 外）除既有 `engine.js:79` win32 默认目录与 smoke-ui 的 `D:\Project` 泄漏检查外无本机绝对路径；无 `if profile ==` 型分支 |
| ER-04（人话文案） | PASS | 新增/改写的 zh/en 用户可见文案（D-SM-11 60 行、D-SM-15 69 行）逐字核对；抽查无 emoji/感叹号堆叠/空洞夸赞/系统腔（脚本抽查 10 条新串 0 命中）；动词与提示说清结果与下一步（如 `E-STK-1 ... 换名，或先删除它`） |
| DR-03（功能调整同步文档） | PASS（W-2 例外） | §7 清单全部落地；8 处额外同步（`13-impl-docs.md` §6）属同一事实源的失真表述修正，范围合理；W-2 为 issue 模板遗漏 |
| 栈仓只包含设计允许内容 | PASS | 105 跟踪文件 = LICENSE / README / CONTRIBUTING / MAINTAINERS / index.json / scripts×3 / CI / stacks(15 栈 96 文件)；无 `.mimosa`、无 `.gitkeep`、无隐藏文件、无符号链接/子模块、无 node_modules/.git 泄漏；`find stacks -name ".*" -o -type l` 空 |
| 改动不越界 | PASS | `git status` 变更文件逐类核对：`engine/cli/**`、`engine/gui/**`、`engine/gui-winui/**`、`engine/workflows/pipeline-generic.dwf.ts`、`engine-manifest.json`、`.github/workflows/{build-winui,deploy-website}.yml`、文档群（README*/RELEASING/CONTRIBUTING/manual/02·03·05·07 规格/commands/cli·gui·gui-winui README/PR 模板）、`website/**`（Q13 最小快照）、`profiles/**` 删除（D-SM-5）；无 `.claude/rules`、`engine/INDEX.md`、其它设计归档、引擎闭包外文件被改 |

## 6. 门禁与测试细目

### 6.1 CLI / GUI 测试数量与新增覆盖

- **CLI**：`node --test` → **164 tests / 164 pass / 0 fail**。基线 HEAD 测试块 119 → 当前 162（新增 43 个 `test()` 块）；新增文件：`stack-market.test.js`（8 个多断言用例：search/stub 头、install 成功+幂等+E-STK-6+--stack-version+E-STK-10、失败 404/500/断连重试+校验和/坏 index/穿越/隐藏/超大 E-STK-12 无残留、min_engine E-STK-14/unknown 警告、update named+all（updated/up-to-date/mixed/results[]/local/legacy/未装/usedBy/不降级）、remove（--yes/refused+projects/成功/legacy/forget）、预置 staging 恢复、非项目 cwd）、`stack-store.test.js`（18 个：libraryRoot/installed.json 容错与原子写/锁/路径安全/恢复①~⑩/显式错误 4 例，每例二次恢复幂等）、`pipeline-generic.test.js`（3 个：RESOLVER 库/项目优先/legacy/缺栈）；`isolate-home.js`；改写 `stack.test.js`（+411 行）、`cli.test.js`、`combo.test.js`、`use.test.js`、`check.test.js`、`doctor.test.js`、`pack.test.js`、`yaml.test.js` + `fixtures/yaml/{node-nestjs-mongo,vue3-engine}.yaml`（不再读仓库 profiles）。
- **GUI**：`node --test` → **92 tests / 92 pass / 0 fail**（HEAD 81 → 92，新增 `stack-market.test.js` 11 个多断言用例：`/api/stacks` 空库/字段/missing/stacksDir/metaError、legacy 只读、栈文件 GET/PUT 边界、`POST /api/stacks` 落库+E-STK-1 中英、remove 缺 yes/refused/成功/404、update local/未装/成功 usedBy/up-to-date/min_engine、`/api/stack-market*` 字段/60s 缓存/refresh/502 短句/详情/文件预览校验、unknown minEngineVerdict、install 成功/幂等/更新/同名/min_engine/404/坏 index、installed.json 损坏降级+写 E-STK-8、catalog/wizard 空库 E-WIZ-4 vs 非空、docs 树边界）；改写 `gui.test.js`（`:44-47` 新文案口径、origin project/library/engine + library fixture 可选）、`improvements.test.js`（fakeHome 播种 react-vite-web/vue3-engine fixture、scaffold 库布局与 version/author、E-STK-1 文案）、`opensource.test.js`（栈名来源改夹具名）。
- **没有为过门禁而删断言**：逐文件抽查测试 diff（`cli.test.js`、`stack.test.js`、`combo.test.js`、`use.test.js`、`check.test.js`、`doctor.test.js`、`pack.test.js`、`yaml.test.js`、`gui.test.js`、`improvements.test.js`、`opensource.test.js`）：旧语义断言均被**改写为新语义断言**（如 `origin==='engine'`→`origin==='library'` + legacy 夹具断言 `origin==='engine'`；`payloadRel('profiles/...')` 由期望非空改为 `null` 并新增 buildPayload 无 profiles 用例；yaml 两例改固定夹具但保留流式数组/引号/注释/assets 断言；`gui.test.js:44-47` 改为新文案口径），无删除场景、无空断言或跳过新增用例；`pipeline-generic.test.js`/`stack-store.test.js`/`stack-market.test.js` 逐段实读非空转。
- **14-fix 记录**：`engine/design/engine-stack-market/` 目录无 `14-fix-*.md`；与任务给的「compile 0 轮 + gate 0 轮 + docs 后修复 0 项」一致。

### 6.2 反向验证与修复历史

- `12-impl-winui.md` §2 #6/#7 记录了 2 条串表反向验证（临时硬编码中文 → R9 exit 1；临时去掉白名单 → R5 exit 1；还原后 585 键通过）；其余反向验证 ①a/①b/②~⑥/⑧~⑫ 在 `12-impl-winui.md` §4/§5-1 明确列为**未做**（需旧发布目录或临时改产品代码）；未发现把未做写成已做。修复历史为 0，无 14-fix 文件。

### 6.3 `smoke.ps1`（发布态隔离冒烟）实跑

`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` → exit 0；输出包含：
- `[ok] 发布闭包无 engine-root/profiles（技术栈来自独立栈仓 + 本地用户栈库）`（`smoke.ps1:78`）
- `[ok] 全新用户 GET /api/stacks → ok:true, stacks:[]（官方栈不预装）`（`smoke.ps1:155`）
- 其余既有断言（端口/Mutex/隔离 home/强杀回收/日志负面断言）全过（`冒烟通过：... 全部成立`）。

### 6.4 `smoke-ui.ps1`（元素级冒烟）实跑

- **第 1 次整包**（`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`，日志 508 行）：**exit 1**；共 329 `[ok]` / 1 `[FAIL]`；段结：I–N 49/49、P3 28/28、S 27/27、P5 75 行（过 62 / 败 0 / 不覆盖 13）、P6 34/34、PM 29 行（过 26 / 败 0 / 不覆盖 3）、OS 30/30、UC 15/15、SM `过 15，败 1，用时 47s`。唯一失败项 **SM-12**：`详情缺栈面板 in=True text=... btn=「<Name 属性不支持>」link=「<Name 属性不支持>」；激活区缺栈行 in=True text=... btn=「<Name 属性不支持>」`——即面板/文本/行本身成立，仅 `SafeName(installBtn)`/`SafeName(marketLink)`/`SafeName(actBtn)` 读到 `<Name 属性不支持>`（`Program.cs:1489` 捕获 `el.Name` 异常时的返回值）。SM-12 后续「一键安装→面板消失→profiles 含 sm-new→列表卡警示消失」继续执行成功，SM-13/SM-14/SM-15/SM-16 通过。
- **`-SmOnly` 复跑**：`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -SmOnly` → **exit 0**；`SM 段结束：过 16，败 0，用时 40s`（SM-01…SM-16 全过，含 SM-12）。
- **第 2 次整包**（`powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1`，日志 508 行）：**exit 0**；共 **330 `[ok]` / 0 `[FAIL]`**；段结：I–N 49/49、P3 28/28、S 27/27、P5 75 行（过 62 / 败 0 / 不覆盖 13）、P6 34/34、PM 29 行（过 26 / 败 0 / 不覆盖 3）、OS 30/30、UC 15/15、SM `过 16，败 0，用时 47s`；与 `12-impl-winui.md` §2 #10 的 330 `[ok]` / 0 `[FAIL]`、P5 62/0/13、P6 34/34、PM 26+3、OS 30/30、UC 15/15、SM 16/16 完全一致。
- **失败归因（证据）**：`Program.cs:14691-14698` 在 `WaitFor(() => FindId("DetailMissingStacksPanel"), 12000)` 返回后立即 `FindId("DetailMissingInstallBtn")` / `FindId("DetailMissingMarketLink")` 并直接 `SafeName(...)` 比较，而同一段上面 `cardChip` 用 `WaitUntil(() => ... SafeName(e) == cardChipWant, 10000)`（`:14682-14686`）；`SafeName` 在 UIA 读 `el.Name` 抛异常（元素在总览/profiles 刷新后重建而瞬时失效）时返回占位串（`:1489`）。这与 `12-impl-winui.md` §3.4 记录的「UIA 异步窗口/实体化竞态」同类，属**驱动侧**缺少等待重试，不是产品按钮缺失或文案错误（文本/面板/一键安装/后续 SM-13~16 都成立；`-SmOnly` 16/16 通过，第 2 次整包 330/0 通过）。
- 该现象导致「整包 `smoke-ui.ps1` exit 0」这一门禁实跑未一次通过（2 次整包 1 败 1 过），记为 W-3；记录里「整包 330 条 `[ok]`、0 `[FAIL]`」与第 2 次整包实况（330 ok / 0 FAIL）数值一致，第 1 次（330 行 = 329 ok + 1 FAIL）为同一断言面的瞬态失败，说明不是断言被删或产品缺陷。

## 7. 文档同步（D-SM-16 清单逐项核对）

### 7.1 `RELEASING.md`（设计 D-SM-16.1）

| 设计条目 | 实读落点 | 判定 |
|----------|----------|------|
| `:7` 闭包枚举去 `profiles/**`、补 `engine/cli/package.json`、加独立栈仓/两线发版句话 + 不新增 `.claude/**` + engine-root 由 manifest 标志 | `RELEASING.md:7` 实读含全部要点 | PASS |
| `:15` 引擎资产去 `profiles/`，新增「技术栈仓库（独立仓）」小节 | `RELEASING.md:15`、`:33-39` | PASS |
| `:18,24,55,72,85` 闭包枚举去 profiles | `RELEASING.md:18,24,62,79,92` 全部去 profiles 并补 cli/package.json | PASS |
| `:23` 「技能/规则/手册/随发栈」→去随发栈 | `RELEASING.md:23` | PASS |
| §四 A 第 7 条替换为栈契约变更条目 | `RELEASING.md:82`（+`:81` 同步） | PASS |
| §五 失败恢复替换 | `RELEASING.md:108` | PASS |
| §六 安装升级口径补本地栈库/两段式 | `RELEASING.md:113-114` | PASS |

### 7.2 CI / 脚本 / 网站（D-SM-16.2 与 Q13）

| 文件 | 实读/实跑 | 判定 |
|------|-----------|------|
| `.github/workflows/build-winui.yml` | `:100-107` 必检目录只留 `engine-root/engine/doc-center`；`engine-root/profiles` 加入禁止存在（`:107`） | PASS |
| `.github/workflows/ci.yml` | `grep profiles` 0 命中，无需改 | PASS |
| `.github/workflows/deploy-website.yml` | `:19` 触发路径 `profiles/*/profile.yaml` → `website/data/stacks.json`；无 profiles 触发残留 | PASS |
| `engine/gui-winui/tools/smoke.ps1` | `:77-78` 无 profiles 断言、`:153-155` 全新用户栈库空断言；实跑两项 `[ok]` | PASS |
| `engine/gui-winui/tools/smoke-ui.ps1` | `-SmOnly` 开关（`:8,11,18,68`）→ `--smonly`；实跑 `-SmOnly` exit 0 | PASS |
| `website/scripts/sync-docs.mjs` | 读提交入库快照 `website/data/stacks.json`（`:146,167-182`）；无 `readdirSync(profiles)`；实跑 exit 0（17 文档、15 栈、5 资源） | PASS |
| `website/scripts/update-stacks-data.mjs`（新） | 在线默认 raw index / `--from` 离线 / `--out`；校验 schemaVersion/字段/tier/version/重名/空数组；排序+尾换行；无凭据 | PASS |
| `website/data/stacks.json`（新，未忽略） | 15 栈、每栈 9 字段（name/title/description/author/maintainers/version/tier/layers/requires_env）、顶层 schemaVersion/repo；`git check-ignore` 未忽略 | PASS |
| `website/README.md` | 快照来源/刷新命令/字段/何时刷新/部署触发（`grep` 实读） | PASS |
| `website/content/{index,en/index,reference/index,en/guide/quick-start,en/guide/commands}.md`、`.vitepress/config.mts` | 额外 8 处文案同步（随发→官方与社区/技术栈一览/按需安装；commands 新七动词/退出码/E-STK 速查） | PASS（按 DR-03 合理扩面，`13-impl-docs.md` §6 登记） |

### 7.3 DR-03 文档清单（D-SM-16.3）

| 文件 | 实读要点 | 判定 |
|------|----------|------|
| `README.md` / `README.en.md` | 徽章/版本 `1.2612.3`；架构图技术栈来源改本地用户栈库；特性新增技术栈广场；组成表改独立栈仓+本地栈库路径；删 15 栈表改链接栈仓/站点；无随发栈表述 | PASS |
| `engine/README.md` | 架构图 `技术栈Profile` 改本地用户栈库/项目仓；快速入口同步 | PASS |
| `engine/manual/02-concepts.md` | L2 谁维护改独立栈仓+本地栈库；来源/路径/项目优先/缺栈先装说明（`:21,27`） | PASS |
| `engine/manual/06-stacks.md` | 整章重写：数据源/落点、生命周期（list/search/install/update/remove/scaffold/adopt）、校验和/重试/不降级/min_engine/缓存、缺栈排障、删除确认/拒绝/legacy、forget 弃用、E-STK-1~15 表+退出码（`:1-120`） | PASS |
| `engine/manual/04-workbench.md` | 技术栈页两段式/广场/详情/删除/缺栈四处/新建落库；I-3 文档树边界（`:41,45-50`） | PASS |
| `engine/manual/08-maintenance.md` | 拓扑表加独立栈仓/本地栈库；硬约定与发版前对照去 profiles 补 cli/package.json；FAQ 缺栈/为何无预装/库在哪/§6 版本兼容（`:9-11,58,89-95`） | PASS |
| `engine/manual/03-commands.md` | list 图例 legacy/本地栈库；§6 `/stack` 速查新动词；CLI 表七动词；退出码；E-STK 新含义（`:22,63-70,105`） | PASS |
| `engine/05-workflow-adapter.md` | `:84` 槽位解析改「项目仓优先、缺失回退本地用户栈库（旧引擎根只读回退），解析经 core.resolveStackFile」 | PASS |
| `engine/07-profile-command-spec.md` | `:40,42,67,68` 三源 list/sync 源/常见原因；更新记录 v2.5（`:215`） | PASS |
| `engine/03-extension-guide.md` | §4 第 5 条元数据要求；参考实现指栈仓 `stacks/<name>/`（📎）；§4.1 重写（`:51-63`） | PASS |
| `engine/02-profile-spec.md` | §1 层表/来源说明（`:37-39`）；§2.1 可选字段（`:55`）；§2.3 `min_engine`（`:80`）；§6 C-01（`:270`）；更新记录 v2.7（`:310`） | PASS |
| `.claude/commands/{stack,profile,validate,feature}.md` | stack.md 重写（七动词/纪律/缺栈排障/E-STK 表/create·edit·adopt·remove）；profile.md `:42`；validate.md `:22`；feature.md `:15` | PASS |
| `engine/cli/README.md` | `:11-14` 结构（stack/store/market）；`:21` `--root` 三标志；`:37` sync 源；`:39` stack 整行（七动词/E-STK/退出码/别名/无 ownership）；`:80` C-01 元数据；`:110` 测试 164 | PASS |
| `engine/gui/README.md` | `:48-49` validateRoot 三标志；`:58-68` 新增端点表；`:70` 本地栈库/市场数据源；`:73` 路径安全；`:82` 测试 164/92 | PASS |
| `engine/gui-winui/README.md` | 版本 `1.2612.3`（`:9`）；工程结构/新页面/VM/API；P5 改写与 SM 段/`-SmOnly`/Stub/播种/反向验证说明（`:158,173-178,212-221`）；部署布局去 profiles；CI 闭包；本地化 585/67（`:372-374`） | PASS |
| `.github/ISSUE_TEMPLATE/bug_report.yml` | 仍列「随发技术栈（profiles/）」（`:20`） | **W-2** |

### 7.4 版本基线 1.2612.3 与过期表述

- `engine-manifest.json` `engine.version`=`1.2612.3`；`engine/cli/package.json:3`=`1.2612.3`；`engine/gui/package.json:3`=`1.2612.3`；`EngineGuiWinUI.csproj:33` `<Version>1.2612.3</Version>`；README/README.en 徽章与版本节、RELEASING §二、gui-winui README 均 1.2612.3。
- `grep -rn "1\.2612\.2"`（排除 node_modules/design/.git/dist/bin/obj 与 `engine/INDEX.md`）→ 0 条。
- 过期「随发栈 / engine-root/profiles / 引擎仓建栈」表述扫描（全仓 md/json/yml，含 website/content）：除历史记录（`engine/02-profile-spec.md:307` v2.4、`engine/INDEX.md:20,134`）、`engine/design/**`、语义有效的否定句（"不含/没有 profiles/**"）与 W-2 的 issue 模板外，无残留；仅 3 处代码注释仍写「随发栈」（`engine/gui/test/improvements.test.js:4`、`Program.cs:2412,3086` — 观察项 I-1）。`engine/manual/03-commands.md:22` 的 list 图例按 D-SM-11 最终逐字语义（`+` 链内栈、`#` 旧版内置、库条目无标记见 JSON）实现，与 CLI 实际输出一致。

## 8. 未验证项如实核对（是否被冒充成已验证）

| 实施记录中的未验证项 | 记录位置 | 核对结果 |
|----------------------|----------|----------|
| 真实网络手动「广场加载 + 安装官方栈」未做 | `10-impl-stack-repo.md` §7-6、`11-impl-backend.md` §3-1、`13-impl-docs.md` §8-1 | 如实；测试全部用本地 stub/loopback；本报告也未做真实网络 |
| 15s 单文件超时未实际等待 | `11-impl-backend.md` §3-2 | 如实；测试用断连/500 覆盖重试与 E-STK-11，未伪造超时实测 |
| `ENGINE_REF=v1.2612.3` 尚无 tag，CI 回退 `main` | `10-impl-stack-repo.md` §7-1 | 如实；`git tag` 实读无 v1.2612.3；ci run 记录显示回退 main 后 success；本报告未把「已用 v1.2612.3 校验」当既有事实 |
| PR 触发未实跑、分支保护未做拒绝实测 | `10-impl-stack-repo.md` §7-2/3 | 如实；本报告只读回读了保护配置 |
| 反向验证 ①a/①b/②~⑥/⑧~⑫ 未做 | `12-impl-winui.md` §4/§5-1 | 如实（仅 ⑦ 2 条实测，记录可查） |
| `--p5only`/`--p6only` 未单跑；`Slow`/`BadPayload`/`BadIndexPath` stub 模式未单独断言 | `12-impl-winui.md` §5-2/5-4 | 如实；本报告只跑了整包、`-SmOnly`、`smoke.ps1` |
| `stack remove` 崩溃窗口未列入恢复用例 | `11-impl-backend.md` §3-8 | 如实登记（与 D-SM-8.4 只覆盖 staging 协议一致） |
| GUI `engineRoot` 热切换下 stack 库模块静态 require 说明 | `11-impl-backend.md` §3-9 | 如实注记 |
| `update-stacks-data.mjs` 在线路径未实跑 | `13-impl-docs.md` §8-1 | 如实 |
| 设计 D-SM-17.1 的 `dotnet restore --locked-mode`、`pnpm build` 未被本报告复跑 | 本报告 §0.1 | 明确写「未由本报告实跑」；`12`/`13` 记录的是各自实跑，未混称本报告结果 |
| `10/11/12/13` 自称的 CLI 164 / GUI 92 / check-res 585 / build 0 警 0 错 / smoke 通过 | 各实施记录 §2/§7 | 本报告全部独立复跑并得到相同数值（整包 UI 冒烟 2 次：1 次 SM-12 瞬态失败 + 第 2 次 330 ok / 0 FAIL，与记录 §2 #10 一致；见 W-3） |

未发现把未验证项写成已验证、或把 stub 结果写成真实网络结果的情况；两次整包 UI 冒烟的实跑结果见 §6.4。

## 9. 发现项

### W-1（功能/规格，建议修复）`stack delete` / `stack uninstall` 别名被拒为未知动词

- **证据**：`engine/cli/bin/engine-cli.js:362-370`
  ```js
  const verbAlias = { delete: 'remove', uninstall: 'remove' };
  const verb = verbAlias[rawVerb] || rawVerb;
  const known = ['list', 'search', 'install', 'update', 'remove', 'forget', 'scaffold', 'adopt'];
  if (!rawVerb || !known.includes(rawVerb)) { ... E-STK-USAGE ... return 3; }
  ```
  `verb` 已归一为 `remove`，但校验用的是 `rawVerb`，而 `known` 不含 `delete`/`uninstall`。实跑：
  `node engine/cli/bin/engine-cli.js stack delete foo --yes --json` 与 `... stack uninstall foo --yes --json` 均输出 `{ok:false,error:{code:"E-STK-USAGE",message:<cli.stack.usage>}}`，exit 3（§0.1 #16）。
- **与设计/文档冲突**：D-SM-10.1 命令表「`remove <name>`（别名 `delete`、`uninstall`）」；`engine/cli/lib/lang/zh-CN.js:6` / `en.js:6` 的 `cli.stack.usage` 明写「别名 delete / uninstall」；`engine/cli/README.md:39` 同。
- **测试不含此覆盖**：`grep -rn "uninstall\|delete" engine/cli/test/*.js` 命中仅为 JS `delete` 语句，无 CLI 别名用例。
- **修复建议**：用 `verb` 校验（`if (!verb || !known.includes(verb))`）或把 `delete`/`uninstall` 并入 `known`；在 `stack.test.js` 或 `stack-market.test.js` 补 `stack delete <name> --yes`（及 `uninstall`）走 remove 语义（成功/缺 --yes E-STK-15/拒绝）的用例。
- **严重度**：WARN（非阻断；`remove` 与 `forget` 正常，别名仅便利功能）。

### W-2（文档同步，建议修复）`.github/ISSUE_TEMPLATE/bug_report.yml:20` 仍列「随发技术栈（profiles/）」

- **证据**：`.github/ISSUE_TEMPLATE/bug_report.yml:20` `options` 中仍有 `- 随发技术栈（profiles/）`；引擎仓已删除 `profiles/`（§0.1、§5），技术栈改为独立栈仓 + 本地栈库。
- **影响**：提 issue 的用户无法按此归类（会以为引擎仓仍带栈），与 DR-03（功能调整同步用户可见文档）不符；D-SM-16 清单未列该文件，属遗漏项。
- **修复建议**：把选项改为如「技术栈（本地栈库 / 技术栈广场）」或并入「技能 / 规则 / 流水线方法论文档」。
- **严重度**：WARN（非阻断）。

### W-3（测试可靠性，建议修复并复跑整包）`smoke-ui.ps1` 整包在 SM-12 出现瞬态失败（驱动侧 UIA 竞态）

- **证据**：本报告 §6.4 第 1 次整包（exit 1，329 ok / 1 FAIL）：SM-12 的失败明细为 `btn=「<Name 属性不支持>」link=「<Name 属性不支持>」`（详情面板与激活区的按钮/链接）；同次运行 SM-12 的文本/面板/一键安装/后续 SM-13~16 均成立；`-SmOnly` 复跑 16/16 通过（exit 0）；第 2 次整包 330 ok / 0 FAIL（exit 0，SM 16/16）——2 次整包 1 败 1 过，确认是偶发竞态。代码：`Program.cs:14691-14700` 在 `WaitFor(FindId("DetailMissingStacksPanel"))` 后立即读 `FindId("DetailMissingInstallBtn")`/`DetailMissingMarketLink`/`ActivateMissingInstallBtn` 的 `SafeName`，无等待重试；同段 `cardChip`（`:14682-14686`）用 `WaitUntil`；`SafeName`（`:1489`）在 `el.Name` 抛异常时返回占位串。`12-impl-winui.md` §3.4 已记录多轮同类 UIA 异步实体化竞态并做了若干等待修正，本处为尚未覆盖的一处。
- **影响**：整包 `smoke-ui.ps1` 会随机 exit 1（本次 2 次整包 1 败 1 过；失败那次 329 ok / 1 FAIL，通过那次 330 ok / 0 FAIL，与 `12-impl-winui.md` §2 #10 一致）；产品行为与断言语义本身未失败（`-SmOnly` 全过、第 2 次整包全过）。
- **修复建议**：把 SM-12 的三处按钮/链接名称比较包进 `WaitUntil`（读不到/占位串时重找元素重试，超时再 fail），或改用 `WaitName` 类辅助；改完复跑整包 `smoke-ui.ps1` 确认 exit 0。
- **严重度**：WARN（非产品缺陷；但门禁须稳定绿）。

### 观察项（不阻断，供参考）

- **I-1（注释过期）**：`engine/gui/test/improvements.test.js:4`（「引擎仓现存随发栈的实名依赖」）与 `engine/gui-winui/tools/smoke-ui/Program.cs:2412,3086,9488`（「随发栈」）是注释措辞过期，不影响断言/运行；`improvements.test.js` 有文件级 📎 声明。
- **I-2（边界行为，设计未明写）**：`updateFromMarket` 无 name 模式只遍历 `installed.json` 条目（`stack-market.js:460-466`），本地库里没有 `installed.json` 记录的目录（按 D-SM-7.4 容错读为 `local`）不会出现在 `results[]` 的 `skipped` 列表里；设计只要求「local 跳过」，不影响结果状态。
- **I-3（罕见锁残留）**：`acquireLock`（`stack-store.js:254-261`）在 `wx` 打开后若 `writeFileSync` 失败，空 `.lock` 会留到 10 分钟陈旧阈值；不影响正常路径，未列入设计。
- **I-4（竞态边界）**：`updateFromMarket` 具名更新在「下载时重取 index 发现版本 ≤ 已装」时，`downloadAndCommit` 返回 `already-installed`，但 `stack-market.js:456-457` 用 `{...r, status:'updated', from, to, version: entry.version}` 覆盖为 `updated`（极罕见 main 竞态；测试未覆盖）。
- **I-5（状态码归属）**：`update` 具名遇到「不在 index」返回 404 `srv.market.notFound`（`sendMarketError` `server.js:346-347`），设计 §3.1 update 行只列 `srv.stacks.notInstalled`；属 E-STK-10→404 的合理延伸，非冲突。

## 10. 总结

**判定：WARN**

- **通过项**：D-SM-1~9、D-SM-11~18 共 17 项全部通过；D-SM-10 部分通过（七动词/退出码/拒绝/文档均落地，仅 `delete`/`uninstall` 别名失效 → W-1）。
- **门禁**：CLI 164/164、GUI 92/92、`check-res-keys` 585 键/14 条、`dotnet build -c Release` 0 警 0 错、`smoke.ps1` exit 0、栈仓 64/64 + validate + build-index --check + 远端 CI success + 分支保护——**全部通过**；`smoke-ui.ps1` 整包 2 次实跑：首轮 1 次瞬态失败（exit 1，SM-12 驱动侧 UIA 竞态）→ `-SmOnly` 16/16 通过（exit 0）→ 第 2 次整包 330 ok / 0 FAIL 通过（exit 0）（W-3）。
- **CRITICAL 违规**：0 项。
- **WARN**：3 项（W-1 CLI 别名；W-2 issue 模板残留随发选题；W-3 UI 冒烟驱动 SM-12 瞬态竞态）+ 5 条观察项 I-1~I-5。
- **范围纪律**：无未授权 commit/push/tag、无敏感信息、设计/索引/历史未被本交付擅改、栈仓内容与 public/MIT 状态符合设计、文档同步完整（仅 W-2 一处遗漏）。
- **未验证项**：全部如实登记，未被冒充（§8）。
- **下一步建议**：按用户临时规则自动修复 W-1（`engine-cli.js` 校验 `verb` + 补别名测试）、W-2（issue 模板选项）、W-3（SM-12 的 `SafeName` 等待重试），然后复跑整包 `smoke-ui.ps1` 与 CLI 测试；修复不涉及设计变更，无需重开 Gate 1。
