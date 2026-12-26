# engine-stack-market — 13 文档同步与 website 连带实施记录

> 📎 **文件级参考示例（demo）声明**：本文是 `engine/design/engine-stack-market/` 的实施记录。文中仓库名与所有者（`xyztony999/ai-project-engine-stacks`、`xyztony999/ai-project-engine`）是公开约定的常量与链接；示例栈名（`demo-stack`）、示例作者（`demo-author`）、版本号（`1.0.0`、`0.1.0`、`1.2612.3`）与临时目录都是中性示例或占位说明。文中不包含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 批次 | engine-stack-market（第二段 · 文档同步与 website 连带子交付，目标版本 v1.2612.3） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md`（v1.5）D-SM-16（含第 1/2/3 项与 RELEASING 规则边界）、D-SM-10 第 4/5 条、D-SM-11.6、Q13、§2、§3、§7 |
| 日期 | 2026-12-26 |
| 执行范围 | 只改文档与 website 相关文件（根 README/README.en/RELEASING、`engine/README.md`、`engine/manual/{02,03,04,06,08}`、`engine/{02,03,05,07}` 规格、`.claude/commands/{stack,profile,validate,feature}.md`、`engine/{cli,gui,gui-winui}/README.md`、`CONTRIBUTING.md`、`.github/PULL_REQUEST_TEMPLATE.md`、`website/**`、`.github/workflows/deploy-website.yml`）；新增本记录 |
| 未触碰 | 代码与测试（`engine/cli/**`、`engine/gui/**`、`engine/gui-winui/**` 的非 README 文件、`engine/workflows/**`）、`engine-manifest.json`、`.github/workflows/build-winui.yml`（WinUI 实施者已改）、`engine/INDEX.md`（主会话维护）、`engine/design/` 既有历史文档；未做任何 git 写操作 |

## 1. 版本基线核对

| 版本源 | 实读结果 |
|--------|----------|
| `engine-manifest.json:6` `engine.version` | `1.2612.3` |
| `engine/cli/package.json:3` | `1.2612.3` |
| `engine/gui/package.json:3` | `1.2612.3` |
| `engine/gui-winui/EngineGuiWinUI.csproj:33` `<Version>` | `1.2612.3` |

实现段已全部 bump 到 `1.2612.3`；本次把文档基线同步为 `1.2612.3`：

- `README.md`：徽章 `engine-1.2612.3` / `client-1.2612.3`；§版本 引擎与桌面客户端两行各改 `1.2612.3`。
- `README.en.md`：徽章 `engine-1.2612.3` / `client-1.2612.3`；§Versioning 写明两线当前基线 `1.2612.3`。
- `RELEASING.md`：§二 引擎版本与客户端版本「当前基线」均改 `1.2612.3`。
- `engine/gui-winui/README.md:9`：`<Version>` 当前值改 `1.2612.3`。
- 另核对：`grep -rn "1\.2612\.2"` 在文档面只剩 `engine/design/**` 实施记录/复核记录与 `engine/INDEX.md`（历史记载，按设计 I-6 不改）。

## 2. D-SM-16 第 1 项：`RELEASING.md` 逐处修改（逐条对照）

| 设计条目 | 落点 | 实际改动 |
|----------|------|----------|
| `:7` 核心原则 | `RELEASING.md:7` | `engine-root` 闭包枚举去 `profiles/**`，补 `engine/cli/package.json`（保留 `engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`engine-manifest.json`）；补「技术栈内容在独立栈仓 `ai-project-engine-stacks`，改栈内容不需要发引擎或客户端版本；动到引擎仓的栈契约/下载器/UI 才按两条线发版」；补「发布闭包不新增 `.claude/**`，`engine-root` 作为项目根由 `engine-manifest.json` 标志」 |
| `:15` 引擎资产条目 | `RELEASING.md:15` | 去掉「`profiles/`（随发技术栈）」，改为「技术栈不在本仓，见 §一「技术栈仓库（独立仓）」」 |
| `:15` 新增小节 | `RELEASING.md:33-39` | 新增「### 技术栈仓库（独立仓）」：独立公开 MIT 仓、栈内容/元数据/index 由该仓 CI（`validate` + `engine-contract`）校验发布、不随本仓 tag 走；栈仓无版本 tag/Release、`index.json` 即发布登记；`ENGINE_REF` 随兼容目标更新（迁移时 `v1.2612.3`），更新兼容声明属栈仓 PR、不发版本（对应 D-SM-16.4 规则边界） |
| `:18,24,55,72,85` 闭包枚举 | `RELEASING.md:18,24,62,79,92` | 五处闭包枚举全部去 `profiles/**` 并补 `engine/cli/package.json` |
| `:23` 客户端发版条件 | `RELEASING.md:23` | 「技能/规则/手册/随发栈」→「技能/规则/手册」 |
| §四 A 第 7 条 | `RELEASING.md:82` | 替换为「技术栈契约变更（改了 `engine/02-profile-spec.md` 的栈字段或下载器时）：确认 15 个官方栈在栈仓通过 `validate.mjs` 与 `engine-contract`（`ENGINE_REF` 指向新版本 tag）；栈内容更新不需要合并本仓发版」 |
| §五 失败恢复 | `RELEASING.md:108` | 「漏写随发栈登记」替换为「栈广场数据/下载失败：客户端/CLI 提示重试且不残留半装目录（暂存与备份目录自动清理）；栈仓 `index.json` 与文件不一致时先跑 `node scripts/build-index.mjs` 提交修复，再重试」 |
| §六 安装与升级口径 | `RELEASING.md:113-114` | 插件条目补「插件 payload 不再带技术栈；首次缺栈用 `/stack install <name>` 或客户端技术栈广场安装到本地用户栈库 `%USERPROFILE%/.ai-project-engine/stacks/`」；WinUI 条目补「技术栈页：已安装 / 技术栈广场两段，官方栈按需安装/更新，删除前需解除项目关联」 |
| §四 A 第 6 条附带同步 | `RELEASING.md:81` | 「（版本、功能清单、随发栈表）」→「（版本、功能清单）」并注明技术栈清单在栈仓 README 维护（去掉随发栈表后不误导） |

## 3. D-SM-16 第 2 项：CI/脚本相关文档

- `.github/workflows/build-winui.yml`、`engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1` 的代码改动归 WinUI 实施者（工作区已含：`build-winui.yml:102-107` 必检目录只留 `engine-root/engine/doc-center` 并把 `engine-root/profiles` 列入禁止存在；`smoke.ps1` 断言闭包无 profiles 与全新用户 `GET /api/stacks` 空；`smoke-ui.ps1` 新增 `-SmOnly`），本子交付**未改这些代码/脚本**，只在 `engine/gui-winui/README.md` 同步说明它们（构建闭包、部署布局、冒烟段、`-SmOnly`、`StackMarketStub`、`APE_STACKS_BASE_URL`、播种三夹具栈、`P5` 改写、SM 段与反向验证口径）。
- `.github/workflows/ci.yml`：经查无 `profiles`/随发栈引用，既有步骤（CLI/GUI 测试、栈契约）不变，无需文档改动。
- `.github/workflows/deploy-website.yml:19`：触发路径 `profiles/*/profile.yaml` → `website/data/stacks.json`（已改）。
- `smoke.ps1` / `smoke-ui.ps1` 的说明在 `engine/gui-winui/README.md` 冒烟与 CI 两节同步（含「发布闭包无 `engine-root/profiles`」「全新用户 `GET /api/stacks` 返回 `stacks:[]`」）。

## 4. D-SM-16 第 3 项：DR-03 文档同步清单（逐文件「改了哪节 / 改了什么」）

| 文件 | 改动 |
|------|------|
| `README.md` | 徽章与版本节同步 `1.2612.3`；「它是什么」段落技术栈来源改独立栈仓/本地用户栈库；架构图技术栈来源改「从技术栈广场按需安装到本地用户栈库 ← `~/.ai-project-engine/stacks/`」；核心特性新增「技术栈广场与本地栈库」条目（搜索/安装/更新/删除与关联校验）；组成表「技术栈 profiles」行改为独立栈仓 + 本地栈库路径；删除 15 栈表，改为「技术栈」一节（链接栈仓 README/index 与站点 `/stacks`，说明改栈不发引擎/客户端）；文档节「随发技术栈」改「技术栈一览（来自栈仓快照）」 |
| `README.en.md` | 徽章与 Versioning 基线 `1.2612.3`；What it is 与架构图技术栈来源改独立栈仓 + 本地栈库；Highlights 新增 Stack marketplace & local stack library 条目；Repository layout 技术栈行改独立栈仓 + 本地栈库路径（删 15 bundled stacks 名单）；Docs 行「bundled stacks」改「tech-stack overview (from the stacks repo snapshot)」 |
| `engine/README.md` | 架构图 `技术栈Profile` 行改「本地用户栈库（技术栈广场按需安装）/ 项目仓 techstack」；快速入口「接入新技术栈」注明写进独立栈仓或本地栈库 |
| `engine/manual/02-concepts.md` | §2 层表 L2「谁维护」改「独立栈仓（官方/社区）+ 本地用户栈库（按需安装/自建）」，示例补官方栈在独立栈仓；表后新增技术栈来源/本地栈库路径/项目仓优先/缺栈先装说明 |
| `engine/manual/06-stacks.md` | 整章重写：数据源与落点表（独立栈仓 / 本地用户栈库 / 项目仓 profiles / 旧引擎根 legacy 只读回退 + `APE_STACKS_DIR`）；生命周期表增 search/install/update/remove 与本地库，create 落本地栈库、adopt 进本地库、edit 只改本地自建（官方/社区只读）、remove 真删 + 确认 + 关联拒绝 + legacy 不可删 + `forget` 弃用别名；新增 search/install/update 节（校验和、重试、不降级、`min_engine`、缓存）；新增缺栈排障第一类（`stack search` → 用户确认 → `stack install --json` → `sync`/重新激活；禁止手改 `installed.json` 或拷目录）；错误表补全 E-STK-1~15 与退出码；去掉引擎仓 ownership/forget 归档口径 |
| `engine/manual/04-workbench.md` | 界面导览「技术栈全景」改「技术栈页」两段式；文档浏览节补「链内技术栈只列项目仓 profiles，本地栈库栈文件在技术栈页看/改」（I-3）；技术栈管理节重写：已安装段（栈卡芯片/缺栈面板）、广场段（懒加载/搜索/层筛选/刷新/操作钮/不兼容禁用）、详情页（只读/可编辑规则、复制目录、删除确认与拒绝/legacy 隐藏）、广场详情页（仓库信息/只读预览校验）、缺栈提示四处入口与一键安装、新建向导落本地栈库 |
| `engine/manual/08-maintenance.md` | §1 拓扑表：引擎源码仓去「`profiles/` 引擎随发栈」并说明不含技术栈；新增独立栈仓行、本地用户栈库行；插件市场仓注 payload 不含技术栈；官网行改「技术栈一览（来自栈仓快照 `website/data/stacks.json`）」；§2 硬约定与发版前对照去 `profiles/**` 补 `engine/cli/package.json`；§3 pack 规则去掉随发栈登记（引擎仓与 payload 都不含栈）；§5 诊断 `stack list` 说明改本地栈库/legacy/项目本地栈；FAQ「doctor D-05/D-08/D-12 一起红」改为缺栈未安装 → 技术栈广场/`stack install` → `sync`；「同步报 partial」同步改；新增 FAQ「客户端和插件为什么没有预装技术栈」「本地栈库在哪」；§6 版本与兼容补栈版本/`min_engine`/本地栈库 |
| `engine/manual/03-commands.md` | 斜杠命令总表 `/stack` 说明更新；§1 `list` 图例改「`#` 旧版内置（legacy）+ 本地栈库条目无标记（看 origin/location）」；§6 `/stack` 速查改新七动词与语义；engine-cli 通用段补 `stack` 退出码 0/2/3 与 `--json` 错误出口；CLI 表 `stack <list\|search\|install\|update\|remove\|scaffold\|adopt>`；错误码速查 E-STK-x 改新含义并指向第 6 章 |
| `engine/05-workflow-adapter.md:84` | 槽位解析「缺失回退引擎随发栈」改「缺失回退本地用户栈库（旧引擎根只读回退），解析经 `core.resolveStackFile`」 |
| `engine/07-profile-command-spec.md` | §1 list 改合并三源（项目仓/本地栈库/旧引擎根只读回退）并注明 `origin/location` 与空源提示；sync 源改项目仓和本地用户栈库（旧引擎根只读回退）、常见原因改「栈未安装（技术栈广场或 `stack install`）」；更新记录增 v2.5 |
| `engine/03-extension-guide.md` | §4 补第 5 条元数据字段要求（description/author/maintainers/version/tier/min_engine；引擎 C-01 可选出现才校验、栈仓必填）；参考实现改指独立栈仓 `stacks/<name>/`（📎）或本地栈库；§4.1 重写为独立栈仓 + 本地栈库、贡献与 CI（validate/engine-contract）、search/install/update/create/adopt/edit/remove 归属语义 |
| `engine/02-profile-spec.md` | §1 层表 L2 来源改项目仓/本地用户栈库/旧引擎根只读回退；§1 末尾随发说明改三层来源 + origin 投影 + 不再随发/缺栈安装；§2.1 增可选字段 `profile.description`/`author`/`maintainers`/`version`/`tier`；§2.3 增 `stack.min_engine`；§6 C-01 注明可选字段出现才校验格式；更新记录追加 v2.7 |
| `.claude/commands/stack.md` | 全文重写（D-SM-10.4）：开头改间接事实源=独立栈仓 + 本地用户栈库；命令表新七动词 + `forget` 弃用说明；确定性委托 CLI 表（list/search/install/update/remove/adopt/scaffold）与解读纪律（退出码 0/2/3、`--json` 错误出口、根依赖边界、refused 结构、adopt 要点、usedBy 提示）；缺栈排障第一类（search → 用户确认 → install → sync/重新激活；禁止手改 installed.json/拷目录）；E-STK-1~15 错误码表；create/edit 重写（本地栈库、官方只读）、adopt/remove 场景补充（确认纪律） |
| `.claude/commands/profile.md` | create 步骤 3 `--stack` 默认改为「本地用户栈库（旧引擎根只读回退）+ 项目仓已有技术栈」，并提示未安装先 `/stack install <name>` 或技术栈广场安装 |
| `.claude/commands/validate.md` | 栈规则路径改「激活栈 manifest 的 `stack.validation.rules`（项目仓或本地栈库；挂载后在 `.claude/rules/`）」 |
| `.claude/commands/feature.md` | 前置改「项目仓或本地栈库中 `type: techstack` 且 `stack.layers` 含 backend、已在激活链」 |
| `engine/cli/README.md` | 架构块补 `lib/stack.js`/`stack-store.js`/`stack-market.js`；事实源补本地栈库与 installed.json；`--root` 锚定改「必须含 `.claude/`、`profiles/` 或 `engine-manifest.json` 之一」；`sync` 行源缺失改项目仓+本地栈库（旧引擎根只读回退）与栈未安装引导；`stack` 整行改写（七动词、本地栈库/独立栈仓、E-STK-1~15、退出码、无 ownership、不要求项目根）；C-01 行补可选元数据校验；测试数 111→164（实跑） |
| `engine/gui/README.md` | 目录结构补 `lib/stack-scaffold.js`、`lib/stack-files.js`；API 表补全 `GET/POST /api/stacks`、`GET /api/stacks/:name`、`GET/PUT /api/stacks/:name/file`、`POST /api/stacks/:name/{update,remove}`、`/api/stack-market*`、`/api/engine/catalog`、`/api/projects/:id/profiles` 的 origin library/engine + missingStacks、`/api/overview` missingStacks、wizard 空库 E-WIZ-4；补本地栈库路径与市场数据源段（`APE_STACKS_DIR`、`APE_STACKS_BASE_URL` 仅测试、匿名无凭据、fakeHome）；`validateRoot` 锚定三处同步三标志；测试数 81→92、CLI 120→164（实跑） |
| `engine/gui-winui/README.md` | 版本 `1.2612.3`；工程结构补 `StackMarketDetailPage.xaml(.cs)`、`StackMarketViewModel.cs`、`StacksViewModel`/`ProjectListViewModel`/`ProjectDetailViewModel`/`StackWizardViewModel` 新职责、`EngineApi.Stacks.cs` 新 DTO/方法、`StacksPage`/`StackDetailPage`/`StackWizardDialog`/`IncubateWizard` 说明（两段式/广场/删除/来源文案按 origin）；构建与发布注释改闭包组成并注明不含 `profiles/**`/不新增 `.claude/**`；冒烟说明补 `-SmOnly`、SM 段（SM-01…SM-16）、`StackMarketStub` 与 `APE_STACKS_BASE_URL`、隔离 home 播种三夹具栈、旧段 `Muted()` 三分支与 P5 改写（P5-A2 引擎根纯引擎态 fixture、P5-C4 芯片固定序、P5-D7 来源文案、P5-G2/G4、`P5LibraryPath` 逻辑前缀映射）；部署布局去掉 `profiles/**`（保留 `engine/cli/package.json`）并补 `engine-manifest.json` 作根标志；CI 节闭包补 `engine/cli/package.json` 并注明发布闭包不含栈/不新增 `.claude` 与 `build-winui`/`smoke.ps1` 断言；本地化节补本批 67 条 `ZH_NATIVE_ONLY`、585 键成对、`KEY_PREFIX` 加 `StackMarket` |
| `website/`（连带，Q13/D-SM-16） | 见 §5 与 §6 |

### 4.1 明确不改（按设计/纪律）

| 文件 | 为何不改 |
|------|----------|
| `engine/INDEX.md` | 设计 I-6：主会话维护，本设计不写（工作区已有主会话改动，未触碰） |
| `engine/design/` 既有历史文档 | 设计 I-6：历史归档不改；只新增本记录 |
| `engine/cli/lib/codex.js`、`dsh-skill.js`、`.claude/skills` 文案 | 设计 D-SM-16 表列为代码/技能文本改动，归后端实施者（见 `11-impl-backend.md` §1.4）；本子交付范围仅文档，未触碰 |
| `engine/cli/**`、`engine/gui/**`、`engine/gui-winui/**` 非 README 文件、测试 | 任务纪律：不改代码/测试；WinUI/后端实施者已落 |
| `.github/workflows/build-winui.yml`、`engine/gui-winui/tools/smoke*.ps1`、`smoke-ui/Program.cs` | 同上，归 WinUI 实施者（已在工作区）；本子交付只同步文档说明 |
| `website/content/guide/*.md`、`website/content/reference/*.md`（除 `index.md`）、`content/stacks.md`、`content/en/stacks.md`、`content/public/*` | 构建生成物、`.gitignore` 忽略，不入库；本次实跑 `sync-docs.mjs` 重新生成了工作区副本，未改源 |
| `website/content/en/guide/quick-start.md`、`commands.md`、`index.md`、`en/index.md`、`reference/index.md`、`.vitepress/config.mts`、`CONTRIBUTING.md`、`.github/PULL_REQUEST_TEMPLATE.md` | 不在 D-SM-16 表逐项清单内，但含「随发技术栈 / bundled stacks / engine-bundled / 引擎仓 same name / 引擎仓建栈 / 改了随发技术栈」等已失真表述，按 DR-03 一并做最小文案同步（见 §6） |

## 5. website 连带（Q13 / D-SM-16）

| 文件 | 改动 |
|------|------|
| `website/scripts/sync-docs.mjs` | 头部注释源改 `website/data/stacks.json`；§3 重写为读提交入库的快照（缺快照给出明确的 `update-stacks-data.mjs` 引导错误），去掉 `fs.readdirSync(profilesDir)` 与 `parseProfileYaml`；渲染表格读快照字段 `name/title/description/author/maintainers/version/tier/layers/requires_env`，链接改栈仓 `stacks/<name>/`；中英页文案改「独立栈仓官方/社区栈 + 按需安装」，注明构建期不联网；表格单元格净化（换行/竖线/空值） |
| `website/scripts/update-stacks-data.mjs`（新） | 维护者手动刷新脚本：默认从 `https://raw.githubusercontent.com/xyztony999/ai-project-engine-stacks/main/index.json` 读取，`--from <本地 index.json>` 离线读取，`--out <路径>` 可改写出位置；校验 schemaVersion/字段/tier/version/重名/空数组（`requiresEnv` 输入映射为快照 `requires_env`）；按 `name` 升序、2 空格 + 尾换行确定性输出；默认写 `website/data/stacks.json`；错误非 0 退出；不带凭据/不读 token |
| `website/data/stacks.json`（新，提交入库） | 由本地栈仓 `D:/Project/ai-project-engine-stacks/index.json` 生成：15 个栈、每栈仅 9 个展示字段（`name/title/description/author/maintainers/version/tier/layers/requires_env`）；顶层 `{schemaVersion:1, repo:'xyztony999/ai-project-engine-stacks', stacks:[…]}` |
| `website/README.md` | 站点清单改「技术栈一览由 `data/stacks.json` 生成」；单一事实源说明改栈信息去独立栈仓 + 刷新快照命令；目录结构补 `data/stacks.json`、`scripts/update-stacks-data.mjs`、同步脚本说明；本地开发补「刷新快照再构建」命令块（`--from` 离线/在线）；生成物表栈行改来源 `data/stacks.json` 与读取字段；新增「技术栈快照（`data/stacks.json`，入库）」节（来源、刷新命令、字段、何时刷新、deploy 触发）；加文档/改导航节补栈一览页说明；部署节注明监听 `website/data/stacks.json` |
| `.github/workflows/deploy-website.yml:19` | 触发路径 `profiles/*/profile.yaml` → `website/data/stacks.json` |
| `website/data/stacks.json` 不入 `.gitignore` | 核对 `website/.gitignore`：只忽略 `content/stacks.md`、`content/en/stacks.md` 等生成物，不忽略 `data/stacks.json`（`git status` 显示 `?? website/data/` 待入版本库） |
| `website/content/stacks.md`、`content/en/stacks.md` | 仍为不入库生成物（`website/.gitignore:9`）；实跑 `sync-docs.mjs` 重新生成，未手改入库 |

## 6. 额外同步（DR-03，设计清单之外但表述已失真的文档）

| 文件 | 改动 |
|------|------|
| `website/content/index.md` | 「15 个随发技术栈」→「15 个官方与社区技术栈」（meta、标题、统计）；段说明补独立栈仓 + 技术栈广场/`/stack install` 按需安装；链接说明改「官方与社区技术栈的说明、分层、版本与需要的环境变量」 |
| `website/content/en/index.md` | 「15 bundled stacks」→「15 official & community stacks」（meta/标题/统计）；lead 补独立栈仓 + Stack marketplace/`/stack install` 按需安装；链接名改「Tech Stacks」与说明 |
| `website/content/reference/index.md` | 「随发技术栈」→「技术栈一览」，说明改「来自独立栈仓的 15 个官方/社区技术栈规范包」 |
| `website/content/en/guide/quick-start.md` | 「bundled stack specs」→「stack specs」，补先安装（技术栈广场或 `stack install`） |
| `website/content/en/guide/commands.md` | `/stack` 总表与 §`/stack` 改新动词/本地栈库/缺栈排障；`/profile list` 图例改 legacy built-in；engine-cli 补 `stack` 退出码；CLI 表 `stack` 行改七动词；E-STK 速查改新含义 |
| `website/.vitepress/config.mts` | 导航与侧边栏标签「Bundled Stacks」→「Tech Stacks」、「随发技术栈」→「技术栈一览」 |
| `CONTRIBUTING.md` | 目录结构 `profiles/` 行改说明「不在本仓，官方/社区栈在独立栈仓，项目仓 profiles/ 只放业务 profile 与项目本地栈」；测试与门禁「改了随发技术栈…ownership.engine」条改「独立栈仓改栈 + 栈仓 validate/build-index/CI，引擎文本仍跑 engine-cli check」 |
| `.github/PULL_REQUEST_TEMPLATE.md` | 验证项「改了随发栈或引擎核心文本」→「改了引擎核心文本」（栈改动走栈仓 CI） |

## 7. 实跑核对命令与结果

| # | 命令 | 输出 / 结果 |
|---|------|-------------|
| 1 | `node website/scripts/update-stacks-data.mjs --from D:/Project/ai-project-engine-stacks/index.json` | exit 0；`[update-stacks-data] 写入 data/stacks.json：15 个技术栈`；回读 `stacks.length=15`、首项字段为 9 个 |
| 2 | `node website/scripts/sync-docs.mjs` | exit 0；`[sync-docs] 完成：17 篇文档、15 个技术栈、5 个资源`；生成 `website/content/stacks.md` 与 `en/stacks.md`（不入库）；页面 15 行、链接指向栈仓 `stacks/<name>` |
| 3 | `cd website && pnpm build` | exit 0；`build complete in 3.60s.`（VitePress 1.6.4，pnpm 12.30.1） |
| 4 | `cd engine/cli && node --test` | `# tests 164 / # pass 164 / # fail 0`（7.45s） |
| 5 | `cd engine/gui && node --test` | `# tests 92 / # pass 92 / # fail 0`（3.11s） |
| 6 | `grep -rn "1\.2612\.2"`（全仓 md/json/yml/mts，排除 design/node_modules/dist/INDEX） | 0 条（版本基线已全部 `1.2612.3`） |
| 7 | `grep -n "profiles" RELEASING.md` | 只剩 §一「技术栈仓库」说明句「插件 payload 与客户端发布闭包都没有 `profiles/**`」 |
| 8 | `grep -n "stacks.json\|profile" .github/workflows/deploy-website.yml` | 触发路径为 `website/data/stacks.json`，无 `profiles/*/profile.yaml` |
| 9 | 回读核对 D-SM-16 表 30 行 + 第 1 项 8 处 + 第 2 项 + Q13 4 项 | 全部落点存在（见 §2~§5） |

## 8. 未做到 / 未验证项（gaps，如实登记）

1. **`update-stacks-data.mjs` 在线路径未实跑**：只用 `--from D:/Project/ai-project-engine-stacks/index.json` 离线生成成功；默认在线 `fetch`（raw.githubusercontent.com）未在本会话访问外网验证（构建期不联网，脚本只在维护者手动刷新时访问）。快照内容与本地栈仓 `index.json` 一致（`10-impl-stack-repo.md` §1 记录远端 `a3c181b` 与本地 index 一致）。
2. **WinUI/CI 门禁未在本子交付复跑**：`node engine/gui-winui/tools/check-res-keys.mjs`、`dotnet restore/build`、`smoke.ps1`、`smoke-ui.ps1` 属 WinUI/CI 实施者（其结果见 `12-impl-winui.md` §2）；本次仅实跑 CLI/GUI 测试与 website 构建，未重跑串表/构建/冒烟。
3. **`build-winui.yml`、`smoke*.ps1` 的代码改动未触碰**：它们是代码/CI 脚本（WinUI 实施者已落），本子交付只改文档；文档描述以工作区实读与 `12-impl-winui.md` 为准。
4. **额外同步的 8 个文档不在 D-SM-16 逐项清单内**：见 §6，均是最小文案修正（避免站内/贡献指南继续称「随发技术栈」）；`website/content/en/guide/*.md` 的其余英文翻译深度未扩面重写。
5. **`website/README.md` 与设计行号对应的原文已变化**：设计引用的 `:10-14,49-57` 按现文对应节改（站点清单/单一事实源、生成物表/快照节/刷新命令），不是逐行号机械替换。
6. **未做任何 git 写操作**：`website/data/stacks.json`、`website/scripts/update-stacks-data.mjs` 与全部文档改动留在工作区由主会话统一提交；`website/content/stacks.md` 等生成物虽在工作区刷新，但被 `.gitignore` 忽略、不会入库。
7. **`engine/design/engine-stack-market/` 既有 00~12 号文档与 `engine/INDEX.md` 未改**（按设计 I-6 与任务纪律）；`engine/INDEX.md` 已有主会话的并行改动，本子交付未触碰。
