# engine-stack-market — 00 决策记录（独立技术栈仓库 · 技术栈广场 · 本地用户栈库）

> 📎 **全文级参考示例（demo）声明**：本文是 `engine/design/` 下的设计过程记录。文中出现的仓库名与所有者（`xyztony999/ai-project-engine-stacks`、`xyztony999/ai-project-engine`）是公开约定的常量与示例链接；测试栈名（`demo-stack`、`market-demo-stack`、`p5-smoke-*`）、版本号（`0.1.0`、`1.0.0`、`9.9.9`）、stub 响应、示例路径与环境变量值一律是中性示例或占位说明，只帮助理解规则与断言，不参与执行。真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。

| 属性 | 值 |
|------|-----|
| 模块 | engine-stack-market（新功能轮，目标版本 v1.2612.3） |
| 形态 | 短决策文档（两段式第一段：只出设计与 Gate 1 对照，不写产品代码、不建仓库、不迁移栈） |
| 版本 | v1.5 |
| 日期 | 2026-12-26 |
| 输入源 | 需求原文（增量 v1.2612.3，D0 澄清摘要）+ 2026-12-25 入口两轮选择题的 7 条用户定案 + 入口默认假设 + 当前仓库代码实读（行号见 §0.4）+ Gate 1 报告 `01-gate1-report.md`（WARN：W-1~W-13、I-1~I-6）+ Gate 1 复核记录 `01-gate1-recheck.md`（FAIL：F-1~F-8）+ Gate 1 复核记录 v2 `01-gate1-recheck-v2.md`（FAIL：F-5/F-7 阻断 + 3 条非阻断建议）+ Gate 1 复核记录 v3 `01-gate1-recheck-v3.md`（FAIL：R-1~R-4 阻断 + R-5~R-10 可选）+ Gate 1 复核记录 v4 `01-gate1-recheck-v4.md`（FAIL：仅 R-1 回归 1 条：`gui.test.js:44-47` 断言未列入改写）+ 用户「逐条处理并修订」与临时自动修复规则的指示 |
| 修订状态 | v1.1 按 W/I 逐条修订（§7.3）；v1.2 按复核记录 F-1~F-8 逐条修订（§7.4）；v1.3 按复核记录 v2 的 F-5/F-7 与三条建议修订（§7.5）；v1.4 按复核记录 v3 的 R-1~R-10 修订（§7.6）：`validateRoot` 接受 `engine-manifest.json` 使引擎根继续作项目根（F1/P3 回退/P6-B0/M-6/P5-A2 闭环）；P5-A2 保留 engine-root 注册并设 `_f1Id` 保 `p5only`；P5-C4 芯片按作者/版本/来源精确序列改写；`yaml.test.js` 改夹具；`SafeProfiles()` 过滤 `.tmp/.staging`、P5 逻辑前缀剥离映射、`p5-smoke-std` 自建第三文件与链接、`origin:'engine'`、StartShell home 复用表述、F-7 显式错误与崩溃恢复边界；v1.5 按复核记录 v4 的唯一阻断项修订（§7.7）：把 `engine/gui/test/gui.test.js:44-47`（`bad.data.error.includes('不是引擎仓')`）列入 D-SM-17.3 改写清单，改为新文案口径（含 `不是项目仓或引擎根` / `engine-manifest.json`）；WinUI 文案计数不变（69 行/67 白名单/585 键），不含任何代码/仓库/迁移改动 |
| 决策人 | 引擎维护者（定案见 §0.1）；定案没写到的细节由设计执行者按本文定，拿不准的列在 §6 并给默认选择 |
| 排期 | 两段式：第一段（本文件）只写 `engine/design/engine-stack-market/`，不改代码、不建 GitHub 仓库、不迁移栈、不 commit/push；第二段在用户拍板后实现（新建栈仓库、迁移 15 个官方栈、全部代码/文档改动与 Gate 2） |
| 门控 | Gate 判 WARN 也暂停，等用户确认后再往下走（`.claude/rules/engine-rules.md:59` 同款约定） |
| 共同约束 | 另一会话/网站提交（7c22536）已在 main；本设计不碰 `website/`、不碰 `engine/INDEX.md`（主会话维护，已登记本批次于 `engine/INDEX.md:160-164`）；本段不改任何既有文件 |

## 0. 需求与现状

### 0.1 用户定案（2026-12-25 入口两轮选择题，逐条照录要点）

1. **执行方式**：工作流模式；两段式——第一段只出设计（设计决策 + Gate 1）并停下等用户拍板；第二段再实现（含新建栈仓库、迁移 15 个官方栈、全部门禁与 Gate 2）。Gate 判 WARN 也暂停等用户确认。批次名 `engine-stack-market`，目标版本 `v1.2612.3`。
2. **独立技术栈仓库与分发**：新建独立技术栈仓库（推荐名 `ai-project-engine-stacks`，本轮新建 public MIT 仓，归属 `xyztony999`）作为官方技术栈唯一源与广场数据源；现有 15 个官方栈（`profiles/*`）迁入该仓；引擎仓只保留技术栈契约/模板/校验；客户端安装包（WinUI 发布闭包）与插件 payload 都不再内置 `profiles/**`。
3. **本地用户栈库与预装**：下载的官方栈与用户自建栈统一落本地用户栈库（`%USERPROFILE%/.ai-project-engine/stacks/`，跨客户端升级保留）；官方栈不预装，由技术栈广场按需安装/更新；用户可自行创建/编辑新的技术栈规则并进入本地栈库。
4. **广场数据与作者**：广场展示的官方/社区技术栈来自独立栈仓（包含维护者 `xyztony999` 本人以及未来其它 GitHub 志愿者维护的技术栈）；每条栈必须显示作者（元数据由设计定，含用户自建栈的展示口径）。
5. **缺栈迁移**：已有项目/新项目引用了未安装的官方栈时，不自动联网下载；界面提示缺栈并提供「一键安装」（以及去广场安装）入口，用户点击后从独立栈仓下载到本地用户栈库。
6. **删除语义**：删除 = 从本地用户栈库移除（真删）+ 二次确认；官方栈删除后可从广场重装，自建栈确认后不可恢复；若项目激活链仍引用该栈，必须拒绝删除并列出项目、提示先解除关联（先到项目里摘除/移出该栈再删）。
7. **范围**：WinUI 客户端 + engine-cli `stack` 子命令（search/install/update/remove 等）+ `/stack` 命令同步；客户端与插件共用本地用户栈库与独立栈仓数据源；插件 payload 不再内置栈后必须能通过 CLI 获取/管理本地栈。

### 0.2 入口默认假设的复核结果

| 入口假设 | 复核 | 说明（实读证据） |
|---------|------|------------------|
| 当前是纯引擎仓、无激活 profile；15 个官方栈由 `engine-manifest.json` ownership.engine 列出 | 成立 | `engine-manifest.json:26-51`（15 条 `profiles/<name>/` 在 `:36-50`）；`:63` note 写明「技术栈 profile 随引擎分发」 |
| pack.js 把 ownership.engine 打进插件 payload | 成立 | `engine/cli/lib/pack.js:20-31` `payloadRel` 的 `:28-29` 专门映射 `profiles/<n>/`；`:33-52` `buildPayload` 按 `ownership.engine` 组装；`:3-8` 布局注释 |
| WinUI csproj 把 `profiles/**` 拷进 `engine-root` | 成立 | `engine/gui-winui/EngineGuiWinUI.csproj:65-86`，`:85` 为 `<None Include="..\..\profiles\**\*" ...>`；CI 发布产物检查 `build-winui.yml:94-108` 把 `engine-root/profiles` 当必需非空目录（`:102-104`），`:105-107` 禁止未预期目录 |
| core 实现项目仓 profiles 优先 + 引擎根随发栈回退 | 成立 | `engine/cli/lib/core.js:99-104`（`srcRootFor`）、`:106-110`（`existsInEither`）、`:115-153`（`readManifests`，`:136-151` 合并引擎根 techstack 并标 `bundled:true`） |
| CLI `stack` 现有 list/scaffold/adopt/forget | 成立 | `engine/cli/lib/stack.js:97-217`；`engine/cli/bin/engine-cli.js:250-279` 分发；`stackScaffold` 写引擎根 `profiles/` 并 `upsertOwnership`（`stack.js:59-73,128-147`）；现行 `engine-cli.js:262` 只认单数字正则 `/^E-STK-\d$/` |
| 本机服务有 `/api/stacks`（GET 列表/详情/POST 新建）与 `/api/engine/catalog` | 成立 | `engine/gui/server.js:424-487`（`stackSummaries` 在 `:181-225` 读 `core.engineSelfRoot()`；详情目录取 `engineRoot/profiles/name` 在 `:440`；新建落引擎根在 `:476-477`）；`:492-506` catalog |
| WinUI 有技术栈页/详情/向导/EngineApi.Stacks | 成立 | `Views/StacksPage.xaml(.cs)`、`StackDetailPage.xaml(.cs)`、`StackWizardDialog.xaml(.cs)`、`ViewModels/StacksViewModel.cs`/`StackDetailViewModel.cs`/`StackWizardViewModel.cs`、`Infrastructure/EngineApi.Stacks.cs:19-160` |
| 目前没有删除、没有下载/广场 | 成立 | `server.js` 无 DELETE stack、无 marketplace；`stack.js` 无 remove/install/search；WinUI 无删除或广场控件 |
| Vue 已退役；R5/R6 读冻结快照 `tools/vue-lang-baseline/{zh-CN,en}.mjs`，原生独有中文串列 `ZH_NATIVE_ONLY` | 成立 | `engine/gui-winui/tools/check-res-keys.mjs:1-18` 头注，`:113-121` 读快照，`:128-208` `ZH_NATIVE_ONLY`，`:211-219` `EN_OVERRIDES`；`:328` `KEY_PREFIX`；`:355-369` R9；`:371-391` R14。当前基线实跑：`双语串表校验通过（v2）：530 键成对 · 14 条规则通过`（exit 0） |
| 现有测试/夹具依赖引擎仓随发栈 | 成立，且范围比入口假设更大 | `engine/cli/test/cli.test.js:33-36,50-60`、`combo.test.js:112-122`、`use.test.js:249-270`、`stack.test.js:59-130`、`pack.test.js:50-60`；`engine/gui/test/improvements.test.js:137-167,259-275`、`gui.test.js:205-208`；WinUI 冒烟不仅 P5：F2/K/S/P5-D·E·G/P6/PM 等旧段用真随发栈名 `node-nestjs-mongo`、`vue3-engine`、`react-vite-web`（`tools/smoke-ui/Program.cs:2377,2461,2481,4651-4654,5167,7440-7499,7635-7656,7898,8773,9054,10229`），P5 还读 `engine-root/profiles`（`:6102-6118,6133-6136,6568-6655,6606-6625,6893,7219-7220,7239`） |
| 发版 RELEASING 把 `profiles/**` 列进 engine-root 闭包 | 成立 | `RELEASING.md:7,15,18,23,24,55,72,75,85,101` |
| 另一会话/网站提交在 main、不动 `website/` | 成立，但有连带影响 | `website/scripts/sync-docs.mjs:217-226` 直接 `fs.readdirSync(path.join(REPO,'profiles'))` 生成 `content/stacks.md`；该文件是构建生成物、**不入库**（`website/.gitignore:9` 忽略 `content/stacks.md`；`website/README.md:14,49-57` 明示）；`profiles/` 移走后该脚本会抛 ENOENT，`website` 构建会失败（详见 §0.5 与 §5 风险） |
| 工作流模式槽位解析器跟随项目仓与引擎根 profiles | 成立，是本轮漏项 | `engine/workflows/pipeline-generic.dwf.ts:35` 头注写「含引擎随发栈回退」；`:151` 内嵌 `RESOLVER` 里 `local = path.join(repo,'profiles',name)`、`bundled = path.join(engine,'profiles',name)`、`asset(rel)` 只在这两处找；`:165` 以 `node -e` 执行解析器；`engine/05-workflow-adapter.md:84` 同口径。去内置后本地栈库活跃项目的栈资产会全解析为 `null`（详见 D-SM-6/D-SM-10） |
| 本段只在设计目录写文件 | 已遵守 | `git status --short` 实跑只有 `M engine/INDEX.md`（主会话已登记，本段未改） |

### 0.3 场景清单

角色：工作台使用者（本机单人工具，WinUI 客户端 + 插件会话里的 AI 代理）。

| 编号 | 场景 | 期望结果 |
|------|------|---------|
| S-SM-1 | 新装客户端/插件（全新用户） | 本地用户栈库为空；技术栈页「已安装」为空态；不内置任何官方栈、不自动联网；到「技术栈广场」按需安装 |
| S-SM-2 | 浏览技术栈广场（在线） | 广场从独立栈仓 `index.json` 拉取列表；每卡显示名称/标题/描述/作者/版本/来源（官方/社区）/分层；支持搜索与按层筛选 |
| S-SM-3 | 广场安装一个官方栈 | 点「安装」→ 下载到本地用户栈库并校验；卡片变「已安装」；随后项目激活区/新建栈向导可选到它 |
| S-SM-4 | 广场离线/限流/坏数据 | 已安装列表照常可用；广场显示「暂时打不开技术栈广场」+ 重试；不弹错误对话框、不影响启动 |
| S-SM-5 | 广场有更新版本 | 已安装旧版的卡显示「更新」→ 下载新版本替换本地栈；有项目在用时提示需同步；user 自建栈不参与更新 |
| S-SM-6 | 查看广场栈详情 | 新页面显示作者、维护者、仓库来源链接、版本、最低引擎版本、说明、文件预览（未安装也能预览单个文件）；安装/更新按钮状态正确 |
| S-SM-7 | 本地自建新栈（WinUI 新建向导） | 骨架落本地用户栈库 `<stacks>/<name>/`（不是引擎仓）；作者取本机 git 用户名、版本 0.1.0；新建即 check 通过 |
| S-SM-8 | 查看/编辑本地自建栈 | 详情页显示作者/版本/来源=本地自建；可编辑 `.md` 规则并保存；`profile.yaml` 可读（原文只读）不可在界面改 |
| S-SM-9 | 查看官方/社区已安装栈 | 详情页显示作者/来源/版本；本地只读（无编辑钮，有只读提示）；可删除 |
| S-SM-10 | 删除本地自建栈 | 二次确认（提示不可恢复）→ 本地库真删 → 回列表并提示已删除；目录与元数据都不残留 |
| S-SM-11 | 删除官方栈并重装 | 二次确认（提示可从广场重装）→ 删除成功；广场该卡恢复「安装」，重装后恢复 |
| S-SM-12 | 删除仍被项目使用的栈 | 拒绝删除：HTTP 200 `result.status=refused` / CLI exit 2；界面列出项目链接，提示先到项目激活区解除关联；栈文件不动 |
| S-SM-13 | 已有项目引用了未安装的官方栈 | 不自动下载；项目列表卡、项目详情页、激活区、技术栈页都显示缺栈提示与「一键安装」；点安装后从栈仓下载，缺栈提示消失 |
| S-SM-14 | 一键安装失败（离线/404/校验不过） | 提示人话短句（网络/广场里没有/校验失败），按钮恢复可点；不自动重试、不残留半装目录 |
| S-SM-15 | 插件会话（payload 不再带栈）里 `doctor`/`check`/`sync` | 缺栈报告写明缺哪几个栈并引导 `stack install <name>` 或技术栈广场；按引导装进本地栈库后，项目无需改 depends、无需重新写激活文件 |
| S-SM-16 | `engine-cli stack` 全生命周期 | `search/list/install/update/remove/scaffold/adopt` 均 `--json` 可用；旧 `forget` 走兼容别名；退出码与 E-STK 码有明确含义 |
| S-SM-17 | 英文界面 | 技术栈页/广场/详情/删除确认/缺栈提示全部英文逐字正确；泄漏扫描 0、越界扫描 0 |
| S-SM-18 | 旧客户端升级（原先随发栈消失） | 已有项目激活链引用的官方栈变成「缺失」→ 按 S-SM-13 提示并一键安装；本地仓 `profiles/` 里自带的栈不受影响（项目仓优先） |

### 0.4 考古结论（按当前代码，引用带行号）

**引擎清单 · 打包 · 发布闭包**

- `engine-manifest.json:26-51` `ownership.engine` 含 15 个 `profiles/<name>/`（`:36-50`），`:52-59` `ownership.project` 含 `"profiles/"`（项目业务 profile 与项目本地栈仍在项目仓），`:63` note 写明随发语义。
- `engine/cli/lib/pack.js:20-31`：`payloadRel` 把 `.claude/{commands,skills,rules,agents}` 平铺进 payload、`engine/` 原样入 payload，`:28-29` 把 `profiles/<栈>/` 原样入 payload；`:33-52` `buildPayload` 只遍历 `ownership.engine`；`engine/cli/lib/copy-tree.js:7` 排除 `node_modules/.git/.mimosa/dist/target`（`stack.js:14` 的 `EXCLUDE_DIRS` 缺 `target`，迁移时顺带对齐）。
- `EngineGuiWinUI.csproj:6` 头注写「发布闭包=引擎闭包 … + profiles/**」；`:65-86` publish 闭包共 7 项，`:85` 拷 `..\..\profiles\**\*` → `engine-root\profiles\...`；CI `build-winui.yml:70-71` 跑串表校验，`:94-108` 资产存在性检查（`:102-104` 要求 `engine-root/profiles` 等目录非空，`:105-107` 禁止 `www-dist`/`node_modules`）。
- 工作流模式运行器：`engine/workflows/pipeline-generic.dwf.ts:35` 注释「含引擎随发栈回退」；`:151` 的 `RESOLVER` 字符串在栈映射里用 `const local = path.join(repo, 'profiles', name); const bundled = path.join(engine, 'profiles', name);` 与 `const asset = (rel) => firstExisting([...])` 解析栈资产（orchestrator/frontendAgent/specs/apiSpec/rules），不经 `core.srcRootFor`；`:165` 以 `node -e` 执行；`engine/05-workflow-adapter.md:84` 写「栈资产项目仓优先、缺失回退引擎随发栈」。`engine/cli/test/workflow-templates.test.js:1-120` 目前只测 DSH 三个模板，不含通用工作流 `RESOLVER` 用例。
- `engine/cli/lib/dsh-skill.js:14,28` 说明 DSH 技能依赖 `engine/gui/lib/stack-scaffold.js` 等 CLI 运行时；`:61-62` 写「项目缺失的内置栈回退 `references/skills` 同级引擎资产目录」；`engine/cli/lib/codex.js:52` 写「项目缺少的内置栈从 payload/profiles/ 解析」——去内置后这两处文案与 `payloadRel` 都必须改。

**栈解析 · 激活 · doctor（core.js）**

- 根定位：`core.js:31-41` `validateRoot` 以 `.claude/` 或 `profiles/` 为引擎仓标志；`:80-96` `engineSelfRoot()` 支持 `APE_ENGINE_ROOT`（须含 `engine-manifest.json`，非法回退）并上溯三级定位引擎根（插件 payload 同构）；`:50-57` `within()` 防穿越。
- 回退解析：`:99-104` `srcRootFor(root, rel)` = 项目仓有则项目仓、否则引擎根；`:106-110` `existsInEither`；`:115-153` `readManifests(root)` 先读 `root/profiles/*`，再在 `er !== root` 时合并引擎根 `profiles/*` 的 **techstack**（跳过 business，`:146-148`），标 `bundled:true`；`:292-309` `canonicalSrc` 会把 LLM 手写形态归一并探测引擎根。
- 激活：`:184-197` `expectedMounts` 生成 `src: profiles/<name>/<rel>`；`:1029-1159` `activateCombo` 在 `:1079-1092` 生成挂载计划（`src` 固定 `profiles/<name>/<rel>`），`:1110-1118` 逐条 `mountAsset`（经 `srcRootFor` 取绝对源，`:967-982`），`:1132-1142` 写 `.profile-mounts.json`（mounts 记录里 `src` 仍是逻辑路径 `profiles/<name>/...`）。
- 诊断/同步：`:313-555` `doctor`（D-05 激活链 manifest 有效在 `:374-396`，`:383` 缺链内名报 `cli.doctor.d05.missing`；D-08 源缺失在 `:449-451`）；`:1203-1245` `syncMounts` 经 `srcRootFor` 取源（`:1217`），源缺失跳过并记 `missing`（`:1218`）、`status:'partial'`；`:568-600` `listProfiles` 按 `bundled` 标 `origin:'engine'`（`:586`）。
- 契约校验：`:699-939` `checkProfile`（C-01 `:709-739` 只校验 name/type/title/depends/layers；C-03 `:741-796` 可达性；C-07 `:855-882` 用 `existsInEither` `:867`；C-08 `:884-898`；C-09 `:900-905` 扫描项目 `.claude` 与 `engine` 不含 profile 名，排除了激活态文件/测试/构建产物/`engine/design` `:631-664`）。
- `engine/02-profile-spec.md:44-53` 通用字段、`:68-81` techstack 字段（目前**没有** author/version/description/min_engine/tier 字段）；`:259-275` C-01~C-11；`:300-302` 变更记录（v2.4 随发回退、v2.6 C-09 排除项）。

**CLI `stack` 与 `/stack`**

- `engine/cli/lib/stack.js:1-7` 头注与语义；`:83-92` `chainUses`（settingsStacks 直选 / 已激活业务的 depends）；`:97-125` `stackList`（`source: bundled|local`、`distributed`、`inChain`）；`:128-147` `stackScaffold`（写引擎根 `profiles/<name>` + `upsertOwnership` + `checkProfile(engineRoot, name)`，`:133-135` 先做同名预检抛 E-STK-6/`cli.stack.scaffoldNameTaken`，模板来自 `engine/gui/lib/stack-scaffold.js:113-133`）；`:150-186` `stackAdopt`（项目栈 → 引擎根 move，拒绝链内占用，原件归档 `.archived/profiles/<name>-<ts>`）；`:189-217` `stackForget`（去登记 + 引擎根 `archived/<name>-<ts>`，不删）；错误码 E-STK-4~8（`stack-mgmt/00-decisions.md:22`）。
- `engine/cli/bin/engine-cli.js:15` 参数对象、`:19` 的 `--version` 是全局布尔旗标（`stack install --version <v>` 会冲突）；`:60-79` `renderList`（`:74` `origin==='engine' ? '#' : ' '`、`:78` `cli.list.legend`）；`:250-279` `stack` 分发（未知动词退出 3；`:262` 单数字正则 `/^E-STK-\d$/` 错误退出 3；`refused` 退出 2；文本模式 `list` 带 legend）。
- `engine/cli/lib/lang/zh-CN.js:5-6,20-24,45,258-281,320,360-363` 与 `en.js:5-6,20-24,45,258-281,320,360-363`：`cli.stack.*`/`srv.stacks.*`/`srv.stackScaffold.*` 现键；`:42` `cli.list.legend` 写「# = 引擎随发栈[origin:engine]」、`:203` `cli.check.c07.assetMissing` 写「项目仓与引擎随发资产均未找到」——去内置后两处文案均失实，须进改键表（F-4）；`engine/cli/test/i18n.test.js:20-29` 强制 zh/en keyset 相等且 en 无 CJK。
- `.claude/commands/stack.md:7-62`：现描述「分发事实源是引擎仓」与 `forget` 归档；`engine/manual/06-stacks.md:3-4,10-14,29-56`、`engine/manual/03-commands.md:61-62,99`、`engine/manual/04-workbench.md:18,42-45`、`engine/manual/08-maintenance.md:9,33,43,56,85-91`、`engine/03-extension-guide.md:44-61` 同口径。
- `engine/gui/lib/stack-scaffold.js:10-38`：`NAME_RE=^[a-z][a-z0-9-]{1,31}$`、`ENV_RE`、`LAYERS=backend|frontend`、`normalizeRequest` 抛 E-STK-2/E-STK-3；`:92-110` 生成 `profile.yaml`（无 author/version）；`:113-133` `scaffoldStack(rootAbs, req)` 写到 `<rootAbs>/profiles/<name>`，占用抛 E-STK-1。

**本机服务与客户端**

- `engine/gui/server.js:181-225` `stackSummaries(core, engineRoot)` 读 `readManifests(engineRoot)`（`:182`）、资产计数从 `engineRoot/profiles/<name>` 数（`:197`）、usedBy 扫注册项目 `settingsStacks ∪ mountsStacks`（`:183-194`）；`:228-233` `engineProjectId()` 把引擎根注册项作为栈文件读写的项目 id。
- 端点：`GET /api/stacks` `:424-433`；`GET /api/stacks/:name` `:435-468`（目录 `engineRoot/profiles/name` `:440`、文件列表 `:444-454` 只收 `.md/.yaml/.json`）；`POST /api/stacks` `:471-487`（落引擎根 + 即刻 check）；`GET /api/engine/catalog` `:492-506`；`POST /api/projects/wizard` `:509-572`（栈白名单从 `readManifests(core.engineSelfRoot())` `:528-543`；选中栈走 `activateCombo` `:559`）；`GET /api/projects/:id/profiles` `:299`（`core.listProfiles`）；`GET /api/overview` `:329-356`；路由顺序匹配 `:693-704`（线性数组，`/api/stacks/([a-z0-9-]+)` 会吞掉任何 `[a-z0-9-]+` 段——新端点不能用 `/api/stacks/market`）。
- `engine/gui/lib/docs.js:122-137` `readDoc` 只接受 `.md`（`profile.yaml` 读会报错，这是 P5-C11 的期望来源）；`:140-160` `writeDoc` 三闸（白名单前缀 `workspace/knowledge/profiles/engine/design/` + `.md/.yaml` + 512KB）；`:73-108` 文档树按项目根组织（`:94-103` 对链内 profile 只 `collectMd(root, 'profiles/<name>')`，见 D-SM-11 边界说明）。
- WinUI：`Views/StacksPage.xaml:16-54` 头行、`:56-65` 状态区、`:68-160` 栈卡网格（`AdaptiveGridLayout MinItemWidth=420`、`StacksCard` 整卡按钮、芯片 `ChipTemplate`、使用方行 `StacksUsedByLink`）；`StacksPage.xaml.cs:24-44` 取数、`:54-68` 卡片/使用方点击、`:71-91` 新建向导对话框；`ViewModels/StacksViewModel.cs:49-109` `StackCardVm`（`BuildChips` `:82-91`）、`:119-140` 引擎版本尾注与 `Fill`。
- `Views/StackDetailPage.xaml:62-95` 头、`:97-111` 芯片、`:123-168` 使用方、`:171-263` 资产文件分区（`:184-209` 引擎目录未注册面板、`:211-262` `FileViewPane`/引导面板）；`StackDetailPage.xaml.cs:75-125` 双请求并行、`:210-230` 文件态与未注册分支、`:231-251` `FileViewPane`（IdPrefix `StackDetailFile`）、`:482-496` 复制路径（拼 `engine.root + \profiles\<name>`）、`:497-517` 注册引擎目录、`:518-527` 返回/使用方跳转；`ViewModels/StackDetailViewModel.cs:11-64` 文件分组/树/引导纯投影。
- `Views/StackWizardDialog.xaml.cs:42-63` 文案、`:97-109` 步进/创建；`ViewModels/StackWizardViewModel.cs:59-65` 预览五行（`StackWiz.PathPreview`）、`:70-89` `POST /api/stacks`；`Infrastructure/EngineApi.Stacks.cs:19-160` 技术栈 DTO 与五个方法（`GetStacksAsync :71-78`、`GetStackAsync :82-87`、`GetEngineCatalogAsync :91-102`、`CreateStackAsync :106-110`、`RunWizardAsync :115-133`）；`EngineApi.cs:15-22` `EngineApiException(Message, StatusCode)`、`:168-190` `SendAsync`（只保留 message+status，不保留响应体）；`Views/NavigationRegistry.cs:17-42` 页签/二级页登记；`MainWindow.xaml.cs:257-295` `NavigateToTag`/`NavigateToProject`/`NavigateToStack`；`Views/ProjectDetailPage.xaml.cs:249-262` `ApplyRow` 下发总览行；`Views/Sections/ActivateSection.xaml.cs:176-185` `MutedPart` 现阶段只有两分支（`engine`→`Activate.OriginEngine`，其它→`Activate.OriginLocal`）——新增 `origin:'library'` 时必须改三分支（F-2）、`:85-140` 取数与重画；`Views/ProjectDetailPage.xaml:63-110` `DetailNormal` 内项目头与分区列。
- `Views/Controls/IncubateWizard.xaml.cs:17-38`：`CatalogRowVm` 无条件 `Bundled = S("AddWiz.BundledStack", s.Title ?? "")`（`:21,30`）；`Strings/zh-CN/Resources.json:416` 为 `"{n1} · 引擎随发"`、`en-US/Resources.json:416` 为 `"{n1} · engine-bundled"`——去内置后 catalog 全来自本地栈库/legacy，每行都错标「引擎随发」，须按 origin 改键值/新增键（F-4）。

**串表 · 冒烟 · 测试**

- `check-res-keys.mjs`：R1~R14 见头注 `:1-18`；R5/R6 对冻结快照 `:113-255`；`ZH_NATIVE_ONLY` `:128-208`；`EN_OVERRIDES` `:211-219`；`KEY_PREFIX` `:328`；R9 `:355-369`；R14 `:371-391`。当前实跑 530 键通过。
- `tools/smoke-ui/Program.cs`：头注断言面 `:102-120`（P5 段）；`P5Rows :5991-6002`；`_engineRootDir` 从发布目录 `engine-root` 取 `:6033`；`FirstStack()` 依赖真引擎栈 `:6102-6118`；`SafeProfiles()` 读 `_engineRootDir/profiles` `:6133-6136`；`P5-A2` 注册引擎目录并断言 `engine.projectId` `:6606-6625`；夹具 `P5MakeStack` 用 `POST /api/stacks` 写 `engine-root/profiles` `:6568-6573`，删/追加路径硬编码 `_engineRootDir/profiles/...` `:6636-6642`；`P5-A3` 基线对照 `engine-root/profiles` `:6659-6670`；`P5-C` 文件编辑走注册项目的 docs 端点 `:6893`、`:7219-7220`、`:7239`（C13 依赖 `SKILL.md` 含指向 `backend-01-architecture.md` 的相对链接，`:7217-7235`）；`P5-D7` 逐行断言 `AddWiz.BundledStack` 串（`:7368-7384`）；`P5-E` 用 `react-vite-web` `:7635-7656`；`P5-G2/G3` 引擎目录未注册/注册 `:7893-7930`；`StartShell` 隔离 HOME 并注入 `ENGINE_GUI_UPDATE_API_BASE` `:1495-1516`；`UpdateStub` 在 `Main` 启动前起本地 HttpListener `:383-397`；K-2/K-3 依赖 F2 的 `node-nestjs-mongo` 有 `requires_env:[BACKEND_ROOT]` 且未配置（`:2714,2741-2749,3055-3066,3080-3082`；`core.js:884-898` 空数组直接 pass）；L 段 `:2960-3000` 列出 `/profiles` 全部技术栈并用 `Muted()`（`:3099-3101` 仍按 `origin==='engine'?OriginEngine:OriginLocal`）；旧段真栈名依赖：F2/I-8/K `:2377,2461,2481`（`node-nestjs-mongo`）、S 段 `:4651-4654,5167`（`vue3-engine`）、P6 `:8773,9054`（`vue3-engine`）、PM `:10229`（`node-nestjs-mongo`）、P5-D `:7440-7499` 与 P5-G `:7898`（`react-vite-web`）。
- `tools/smoke.ps1:70-160`：发布态冒烟（健康路径、全新用户路径、隔离设置、日志负面断言）；`:76` 断言发布包含 `engine-root/engine-manifest.json`；`:139-143` 断言 `effectiveRoot=engine-root`。
- CLI 测试：`stack.test.js:59-130`（APE_ENGINE_ROOT 隔离引擎根，断言 scaffold/adopt/forget 写引擎根 + ownership）；`pack.test.js:57-58` 断言 `payloadRel('profiles/react-vite-web/')` 非空；`cli.test.js:33-36` 断言 `origin==='engine'` 至少一个；`combo.test.js:112-122` 用真引擎随发栈纯栈激活；`use.test.js:249-270` 用 APE_ENGINE_ROOT 造 bundled 回退 symlink。
- GUI 测试：`improvements.test.js:4` 📎 声明、`:13-14` `fakeHome`（`USERPROFILE/HOME` 重定向，先于 `require('../server.js')`）、`:137-138` catalog 断言含 `react-vite-web`、`:149-156` 向导用真栈孵化、`:259-275` `/api/stacks` 断言含真栈与 `POST /api/stacks` 重名 E-STK-1；`gui.test.js:205-208` 断言 `origin ∈ ['project','engine']` 且至少一个 engine 可选栈；`opensource.test.js:590-600` 读 `profiles/` 扫模板纯净性。

**发版 · 文档 · 网站连带**

- `RELEASING.md:7` 核心原则把 `profiles/**` 列进 `engine-root` 闭包；`:15` 引擎资产列 `profiles/`；`:18,24,55,72,85` 同口径；`:46` 说明 `engine/gui` 只留本机服务；`:75` checklist A.7「核对随发栈登记」；`:101` 失败恢复「漏写随发栈登记」；`:107` 安装升级口径。
- 根 `README.md:20-25,71,80-98`（15 栈表 + 链接指 `profiles/*/profile.yaml`）、`README.en.md:31,36,79`；`website/scripts/sync-docs.mjs:7,144-226` 从 `profiles/*/profile.yaml` 生成 `content/stacks.md`（`readdirSync` 会因目录消失抛错）；`website/README.md:10-14,57`；`.github/workflows/deploy-website.yml:19` 监听 `profiles/*/profile.yaml`；`website/content/stacks.md` 是**构建生成物、不入库**（`website/.gitignore:9` 忽略 `content/stacks.md`，`git ls-files website/content/stacks.md` 为空；`website/README.md:49-57` 说明由 `sync-docs.mjs` 生成）。
- `engine/INDEX.md:160-164` 主会话已登记本批次（本设计不修改）。

### 0.5 入口假设之外的新事实 / 必须直面的事实

1. **R5/R6 已切冻结快照**：新增中文串不再回写 Vue 字典，全部走 `ZH_NATIVE_ONLY` 白名单（本设计 v1.3 实跑 69 条新/改中文值（62 新 + 7 改）：68 条不在快照值集，1 条 `PageStacks.MarketRefresh`「刷新」命中 `gui.dom.refresh` 且 en 同为 `Refresh`，按 R6 直接通过、不列白名单、避免冗余报错）。
2. **CLI 全局 `--version` 冲突**：`engine-cli.js:19` 的 `--version` 是显示 CLI 版本；安装指定栈版本不能复用，本设计用 `--stack-version <v>`（`stack install <name> --stack-version 1.0.0`）；指定版本不是 index 当前版本时给明确提示 `cli.stack.versionNotFound`（E-STK-10，退出 3）。
3. **路由前缀冲突**：`server.js:693-704` 顺序匹配，`GET /api/stacks/([a-z0-9-]+)`（`:435`）会把 `/api/stacks/market` 当成栈名 `market`。广场端点统一放 `/api/stack-market*` 前缀，避让 `:name` 且不限制用户给栈起名 `market`。
4. **`docs.readDoc` 只读 `.md`**：`engine/gui/lib/docs.js:124` 非 `.md` 直接抛错；新栈文件端点需自己支持 `.yaml/.json` 只读原文与 `.md` 渲染/编辑，不能照搬 docs 端点。
5. **引擎目录注册项不再是栈文件读写的必要条件**：去内置后栈文件在本地用户栈库（`%USERPROFILE%`），在引擎根之外；继续用「把引擎目录注册成项目 + docs 端点」会要求先注册引擎目录（现 `StackDetailPage` 的未注册面板），且 `engineProjectId` 与栈实际落点不一致。本设计改为新栈文件端点，详情页不再依赖引擎目录注册项。
6. **WinUI 冒烟不只 P5、旧段都对真随发栈名有依赖**：F2/K/S、P5-D/E/G、P6、PM 段用 `node-nestjs-mongo`/`vue3-engine`/`react-vite-web` 孵化或激活（`Program.cs:2377,2461,2481,4651-4654,5167,7440-7499,7635-7656,7898,8773,9054,10229`），P5 还读 `engine-root/profiles`（`:6102-6118,6133-6136,6568-6655,6606-6625,6893,7219-7220,7239`）；新发布闭包无 `engine-root/profiles` 且隔离 home 初始为空库，旧段若不先播种夹具栈会红（W-2）。D-SM-17 因此增加「Main 启动前向隔离 home 本地库播种三枚最小夹具栈 + 本地 `StackMarketStub`」并逐段列出改写点。
7. **`website` 构建与 `profiles/` 硬耦合**：`website/scripts/sync-docs.mjs:217-221` 无 `profiles/` 目录会抛 ENOENT，`deploy-website.yml:19` 还监听 `profiles/*/profile.yaml`；生成物 `content/stacks.md` 不入库（`website/.gitignore:9`）。这是删除引擎仓 `profiles/` 的必然连带；本设计轮按纪律不动 `website/`，但第二段若不同步改它，`main` 上的 `deploy-website` 与本地 `pnpm build` 会坏（列入 §5 风险、§6 Q13，默认第二段并入最小改动：提交入库 `website/data/stacks.json` 快照，由维护者脚本从栈仓 index.json 生成，构建期不联网）。
8. **CLI 测试与 GUI 测试的 home/注册表隔离不同**：GUI 测试统一在 `require` 前重定向 `USERPROFILE/HOME` 到 `fakeHome`（`gui.test.js:13-14`、`improvements.test.js:13-14` 等），本地栈库与注册表（`registry.js:10-11`）都在 `require` 时由 `os.homedir()` 求值，天然被隔离；CLI 测试只在 `stack.test.js` 用 `APE_ENGINE_ROOT`，没有 home 隔离，而 `remove` 关联校验会读注册表。D-SM-7/17 因此补 CLI 测试隔离：新增 `engine/cli/test/isolate-home.js` 在 require 前设置 `USERPROFILE/HOME`，并在相关测试文件首行先于 CLI/helper require 它；本地栈库另用 `APE_STACKS_DIR` 绝对路径（测试/多环境用）。
10. **工作流模式槽位解析器漏在改动面外（W-1）**：`engine/workflows/pipeline-generic.dwf.ts:151` 的 `RESOLVER` 只认 `repo/profiles/<name>` 与 `engine/profiles/<name>`；去内置后本地栈库激活的项目在工作流模式下 `orchestrator/specs/rules` 全 `null`。D-SM-6 改动表、D-SM-10/16/17 已把该文件与 `engine/05-workflow-adapter.md:84` 纳入。
11. **隐藏文件与本地态**：`profiles/` 下 Git 跟踪文件共 97 个、444,230 字节（15 栈；`vue3-engine` 11 个含唯一被跟踪的 0 字节 `skills/frontend-specs/.gitkeep`，其余 10 个为真内容）；另有本机 gitignored `.mimosa/`（`profiles/.mimosa`、`profiles/vue3-engine/.mimosa`，`git status --ignored` 可见）不属仓库内容。迁移只取 Git 跟踪文件、排除 `.mimosa/`、删除 `.gitkeep` → 新栈仓 15 栈共 **96 个文件、444,230 字节**（W-4/I-2）。
9. **旧 `forget` 与新「真删」语义不同**：旧 forget 是「引擎仓去登记 + 归档不删除」（`stack.js:189-217`）；新删除是本地栈库真删。二者不能同名同义并存，本设计把 `forget` 保留为**弃用别名**（等同 `remove`，同样要 `--yes` 与关联校验），并在输出与 `/stack` 文档里写明语义已变。

## 1. 决策

### D-SM-1 总体范围与三块结构：独立栈仓 + 本地用户栈库 + 引擎仓去内置

- **决策**：
  1. 本批次只做三块：**独立技术栈仓库**（`ai-project-engine-stacks`，官方/社区栈唯一源与广场数据源）、**本地用户栈库**（`%USERPROFILE%/.ai-project-engine/stacks/`，官方下载栈与用户自建栈的统一落点，跨客户端/插件版本保留）、**引擎仓去内置**（引擎仓不再持有 `profiles/`，客户端发布闭包与插件 payload 不带栈）。
  2. 技术栈解析优先级固定为三层：**项目仓 `profiles/<name>/`**（业务 profile 与项目本地栈，保持既有「项目优先」语义）→ **本地用户栈库 `<stacks>/<name>/`**（仅 techstack）→ **旧引擎根 `profiles/<name>/`**（legacy，只读回退，兼容旧客户端/旧插件/旧复制模式仓，永不写入）。公共 API / 清单里三者分别标 `origin: project | library | engine`。
  3. 新功能范围：WinUI 客户端（技术栈页改两段式「已安装 / 技术栈广场」、广场详情新页、已安装详情删除与只读规则、缺栈提示与一键安装、新建向导落本地栈库）、本机服务 API、`engine-cli stack` 子命令（含 search/install/update/remove 与改向的 scaffold/adopt）、`/stack` 命令与插件会话文案、文档与发版规则、测试/冒烟。
  4. 明确不在本轮：自动联网下载/自动迁移旧随发栈；从客户端把自建栈发布/提交到栈仓库（PR 流程走 GitHub）；插件市场版本检查；`website/` 改动（本设计轮）；栈依赖解析增强（依赖别的栈）与签名/离线包。
  5. 本段（第一段）只写本文件，不执行上述任何仓库/代码/迁移动作。
- **理由**：用户定案 2/3/5/7；体积与升级痛点（15 栈 Git 跟踪 97 个文件 444,230 字节、磁盘 647K，`git ls-files profiles` 与 `find` 实测；迁移删唯一 0 字节 `.gitkeep` 后 96 文件 444,230 字节；客户端/插件每版都带）；本地栈库让「下载的」与「用户自建」统一被 CLI、插件、WinUI 共用（三者都以 `os.homedir()` 定位，插件与客户端不必各自维护一套）；引擎仓只留契约/模板/校验，契约文字与校验工具仍在本仓，栈内容可独立迭代。
- **备选**：① 继续随客户端/插件分发、不做独立仓 —— 用户明确否决（每版带一堆栈）；② 拆多个子仓/每栈一仓 —— 广场索引与维护成本高、志愿者贡献门槛高，不选；③ 把官方栈默认预装进本地库（首次运行时拷一份）—— 违背「官方栈不预装、按需安装」定案，且会制造陈旧副本，不选。
- **影响面**：`engine-manifest.json`、`profiles/`（迁移后删除）、`engine/cli/lib/{core.js,stack.js,pack.js,+stack-store.js,+stack-market.js}`、`engine/gui/{server.js,lib/stack-scaffold.js,+lib/stack-files.js}`、`engine/workflows/pipeline-generic.dwf.ts`、`engine/05-workflow-adapter.md`、WinUI 技术栈/项目详情/激活区/列表/串表/EngineApi、`tools/check-res-keys.mjs`、`tools/smoke-ui`、`tools/smoke*.ps1`、`.github/workflows/{ci,build-winui,deploy-website}.yml`、`RELEASING.md`、README/手册/规格/命令文档、测试；第二段新建仓库 `ai-project-engine-stacks`。

### D-SM-2 独立技术栈仓库 `ai-project-engine-stacks`

- **决策**：
  1. 仓库：`xyztony999/ai-project-engine-stacks`，**public**，**MIT**（根 `LICENSE`；15 个官方栈与后续社区贡献统一继承仓库 MIT，v1 不设每栈 license 字段），默认分支 `main`，归属 `xyztony999`；未来志愿者通过 PR 贡献，维护者在 `profile.maintainers` 与仓库 `MAINTAINERS`（或 `CODEOWNERS`）登记。
  2. 目录结构：

     ```
     ai-project-engine-stacks/
       LICENSE                  MIT 全文
       README.md                是什么/怎么用/元数据字段/作者与维护者/索引说明/链接（中文为主，附英文摘要）
       CONTRIBUTING.md          新增或更新一个栈的步骤、命名/槽位纪律（中性示例 + 📎）、PR 审核、CI 校验、许可声明
       index.json               广场数据源（确定序、无时间戳，见 D-SM-3；提交入库，`build-index --check` 守漂移）
       stacks/<name>/           15 个官方栈 + 社区栈（每个都是完整 techstack profile 目录）
         profile.yaml
         ... assets（rules/ skills/ agents/ commands/ 与契约引用文件）
       scripts/
         validate.mjs           零依赖契约/元数据/索引一致性校验（D-SM-4）
         build-index.mjs        从 stacks/*/profile.yaml + 文件树生成 index.json；--check 只比对不写
         validate.test.mjs      validator/build-index 夹具测试（node --test）
       .github/workflows/validate.yml   CI：validate + build-index --check + engine-contract（D-SM-4）
     ```

  3. 仓库另设 `README.md`（含版本与兼容约定一节）与 `CONTRIBUTING.md`；**不设独立 `RELEASING.md`**（v1 不发 GitHub Release、不打每栈 tag；`index.json` 就是发布登记，版本语义写进 README）。README 顶部按 DR-02（`.claude/rules/engine-rules.md:65`）放开源 badge：**License: MIT**（指向 `LICENSE`）与 **validate CI**（指向 `.github/workflows/validate.yml`）；`MAINTAINERS`（或 `CODEOWNERS`）登记官方维护者与未来志愿者的审核归属。
  4. 引擎仓常量：owner/repo 只出现在 `engine/cli/lib/stack-market.js`（CLI + GUI server 共用）；README/文档用链接 `https://github.com/xyztony999/ai-project-engine-stacks`。
- **理由**：单仓多栈 + 生成索引适合 15 个官方栈与未来志愿者 PR；MIT 与引擎仓一致、贡献协议简单；零依赖脚本让栈仓可独立跑 CI 而不需要先装引擎；`index.json` 提交入库让客户端/插件只读一个稳定 URL（raw），也便于人工审查变更。
- **备选**：① 每栈一仓 —— 广场要维护仓库列表、贡献与发现门槛高；② 把栈做成 npm 包 —— 引入 npm 依赖/发布流程与私有 registry 风险；③ 用 GitHub Releases 资产分发 zip —— 需要额外发版流程与解压器；④ 不建 index、客户端扫目录 —— 需要 GitHub API 列目录（匿名 60 次/小时限流 + 分页），不选。
- **影响面**：第二段新建该仓（本体 + LICENSE + README + CONTRIBUTING + scripts + CI + 15 栈 + index.json）；引擎仓新增下载常量与文档链接。

### D-SM-3 栈元数据契约：profile.yaml 可选字段 + 栈仓 `index.json`

- **决策**：
  1. **`profile.yaml` 新增可选字段**（引擎仓 `engine/02-profile-spec.md` §2.1/§2.3 增补；引擎 C-01 只在字段出现时校验类型/格式，**不设必填**，旧栈与本地最小栈仍合法）：

     | 字段 | 类型 | 引擎契约 | 栈仓校验 | 说明 |
     |------|------|----------|----------|------|
     | `profile.description` | string | 可选；出现时 1..200 字符 | **必填** | 广场卡片/详情一句话说明 |
     | `profile.author` | string | 可选；出现时 1..80 字符 | **必填** | 主作者 GitHub 登录或显示名；官方 15 栈填 `xyztony999` |
     | `profile.maintainers` | string[] | 可选；元素非空字符串 | 可选 | 维护者列表（含作者可重复）；广场显示「作者 · 维护者 N」 |
     | `profile.version` | string | 可选；出现时 `^\d+\.\d+\.\d+$` | **必填** | 栈语义化版本；本地新建默认 `0.1.0` |
     | `profile.tier` | enum `official`\|`community` | 可选；出现时枚举内 | **必填**（缺省按 `community` 处理但校验要求写） | 广场来源标：官方 / 社区 |
     | `stack.min_engine` | string | 可选；出现时 `^\d+\.\d+\.\d+$` | **必填** | 最低引擎版本（三段数字，按数值逐段比较）；官方迁移时填 `1.2612.3` |

     示例（📎 中性示例，实际以栈内容为准）：

     ```yaml
     apiVersion: 1
     profile:
       name: demo-stack
       type: techstack
       title: 演示技术栈
       depends: []
       description: 一句话说明这个栈适合什么项目
       author: xyztony999
       maintainers: [xyztony999]
       version: 1.0.0
       tier: official
     stack:
       layers: [backend]
       requires_env: [DEMO_ROOT]
       min_engine: 1.2612.3
     assets:
       rules: [rules/demo-rules.md]
     ```

  2. **作者口径**：官方栈 `author: xyztony999`；社区栈 `author` = 贡献者 GitHub 登录（维护者审核）；用户自建栈由 `stack scaffold` 从本机 `git config user.name` 自动填入（与 `engine/gui/lib/scaffold.js` 的 `gitUserName()` 同源，读不到则省略）；本地新建 `version: 0.1.0`、不写 `tier`、`min_engine` 可空。界面展示：有 author → 显示 `作者 <author>`；无 author → 不显示作者芯片但来源标仍显示「本地自建 / 官方 / 社区 / 旧版内置」。
  3. **来源与展示口径**：来源优先级 = `installed.json` 记录（官方/社区）> 目录无记录或自建 = `local`；旧引擎根回退 = `legacy`（只读，显示为「旧版内置」并提示可到广场安装同版本后删除旧副本——本设计只给提示，不自动迁移）。
  4. **`index.json` schema（schemaVersion 1，确定序、无时间戳）**：

     ```json
     {
       "schemaVersion": 1,
       "repo": "xyztony999/ai-project-engine-stacks",
       "stacks": [
         {
           "name": "demo-stack",
           "title": "演示技术栈",
           "description": "一句话说明这个栈适合什么项目",
           "author": "xyztony999",
           "maintainers": ["xyztony999"],
           "version": "1.0.0",
           "tier": "official",
           "apiVersion": 1,
           "minEngine": "1.2612.3",
           "layers": ["backend"],
           "requiresEnv": ["DEMO_ROOT"],
           "path": "stacks/demo-stack",
           "files": [
             { "path": "profile.yaml", "size": 321, "sha256": "<64 hex>" }
           ]
         }
       ]
     }
     ```

     排序：`stacks` 按 `name` 升序；`files` 按 `path` 升序；JSON 2 空格 + 尾换行（与仓库其它生成物一致）。`files` 覆盖栈目录下全部常规文件，**不排隐藏文件**——栈目录禁止隐藏文件（`.` 开头，含 `.gitkeep`）、符号链接、子模块（隐藏文件名/路径在 validator 直接报错，不静默跳过）；迁移时删除唯一被跟踪的 0 字节 `profiles/vue3-engine/skills/frontend-specs/.gitkeep`，本机 gitignored `.mimosa/` 不复制（D-SM-5）；`sha256` 是原始字节哈希（不剥 CRLF）。`index.json` 不写 `generatedAt`（保证 `--check` 在当前实现下确定）。
  5. **index 字段与 profile.yaml 的单一事实源**：`name/title/description/author/maintainers/version/tier/minEngine/layers/requiresEnv` 全部由 `build-index.mjs` 从 `profile.yaml` 派生，不允许手改 index 与 profile 不一致（`validate.mjs` 比对）。
- **理由**：元数据跟着栈文件走，改栈与改元数据同一个 PR、同一份校验；index 只是派生索引，避免双写漂移。字段按「广场要展示/兼容要判断/下载要校验」最小必要集选 6 个，不提前设计 tags/评分/下载量。引擎 C-01 保持宽松，避免现有项目本地栈与测试夹具因新增字段失败。
- **备选**：① 元数据只放 index.json —— 栈文件自身无自描述，搬走目录就丢作者/版本，不选；② 每栈多一个 `stack.json` —— 多文件、双份清单；③ author 只从 GitHub API 取 —— 需要网络/鉴权且匿名限流；④ `min_engine` 放 `profile` 下 —— 语义上属于 techstack 运行时约束，放 `stack` 节与 layers/requires_env 同处。
- **影响面**：`engine/02-profile-spec.md` §2.1/§2.3/§6 增补与变更记录；`core.js` C-01 增可选字段格式校验；栈仓 `scripts/validate.mjs`/`build-index.mjs`；15 个迁移栈 `profile.yaml`；WinUI/CLI/API 的 DTO 与显示；`stack-scaffold.js` 生成 `profile.version: 0.1.0` 与可选 author。

### D-SM-4 栈仓库 CI 校验、引擎仓契约关系与版本兼容规则

- **决策**：
  1. **栈仓自校验（零依赖，Node ≥18）** `scripts/validate.mjs`：① 契约面：`apiVersion==1`、`profile.name` 与目录名一致且匹配 `^[a-z][a-z0-9-]{1,31}$`、`type==techstack`、`title` 非空、`depends` 为 techstack 且仓库内可达/无环、`stack.layers` 非空且 ⊆ `{backend,frontend}`、`requires_env` 匹配 `^[A-Z][A-Z0-9_]*$`、assets 引用全部存在且同层不重名（对应引擎 C-01/C-02/C-03/C-07 的 techstack 子集）；② 元数据面：D-SM-3 的必填字段与格式、`description` 长度、`maintainers` 数组非空元素；③ 文件面：禁止符号链接/子模块/隐藏文件（任意路径段以 `.` 开头，含 `.gitkeep`）；相对路径仅 `[A-Za-z0-9._/-]`、无 `..`、无前后斜杠、段数 ≤8；单文件 ≤2 MiB、单栈文件数 ≤200、总大小 ≤5 MiB（迁移后 15 栈共 96 文件 444,230 字节；最大单栈 `android-java` 8 文件 103,625 字节，最多文件 `go-vue3` 13 文件 57,778 字节，余量充足）；**文件扩展名白名单 `.md/.yaml/.json`**（与 `server.js:451` 的 `\.(md|yaml|json)$`、栈文件端点、广场预览支持面一致；不收 `.yml/.txt`，现有 15 栈也无这类文件）；④ 索引面：`index.json` schema、栈名唯一、`path` 恒等于 `stacks/<name>`、文件集合/大小/sha256 与磁盘逐项相等（`.gitkeep` 已删、`.mimosa/` 不在仓库内，索引 15 栈 96 文件）。**C-09 边界说明**：C-09 是「引擎核心静态文本不出现 profile 专名」，只属于引擎仓/项目仓的 `checkProfile` 扫描；栈仓里栈名本身就是内容，C-09 不适用于栈仓文件（栈仓 CONTRIBUTING 仍要求正文用中性示例 + 📎）。栈装进本地库后，项目侧 `engine-cli check <name> --root <项目>` 仍照旧跑 C-01~C-11（C-09 扫项目 `.claude/` 与 `engine/`）。
  2. **栈仓 CI 两个 job**（`.github/workflows/validate.yml`，push/PR 到 main）：
     - `validate`：Node 20；`node scripts/validate.test.mjs`（`node --test`）→ `node scripts/validate.mjs` → `node scripts/build-index.mjs --check`。
     - `engine-contract`：`actions/checkout` 本仓 + 检出公开的 `xyztony999/ai-project-engine`（`ref` 取 workflow 顶部 `ENGINE_REF`，迁移时钉 `v1.2612.3`，之后随版本更新；若 ref 不存在回退 `main`）；把每个 `stacks/<name>` 复制进临时项目 `profiles/<name>`，跑 `node <engine>/engine/cli/bin/engine-cli.js check <name> --root <tmp> --json`，要求 `verdict !== 'FAIL'`（C-08 requires_env 在 CI 未配置时为预期 WARN，故接受 PASS/WARN）。这是「复用引擎真实校验」的唯一对接口；引擎仓内不再有第二份栈仓校验实现，两边靠 `validate.test.mjs` 的契约夹具与 `engine/cli` 的 C-01 测试对齐。
  3. **版本与兼容**：`apiVersion: 1` 是 profile 契约主版本（与引擎一致，`02-profile-spec.md:48`）；`profile.version` 是栈自身语义化版本（MAJOR=破坏栈内容/契约、MINOR=新能力/新规则、PATCH=修正）；`stack.min_engine` 是栈要求的最低引擎版本（三段数字逐段数值比较，复用客户端更新检查同款语义）。安装/更新前：读当前引擎版本（`engineSelfRoot()/engine-manifest.json` 的 `engine.version`，读不到则 `minEngineVerdict:'unknown'`、`compatible:true` + `minEngineWarning:true`（API）/`W-STK-MINENGINE`（CLI），跳过限制不阻断）；`min_engine > 当前` → `incompatible`，拒绝安装/更新 E-STK-14（CLI 退出 2；API 400；GUI 广场卡在 `compatible:false` 时禁用安装并显示 `StackMarket.Incompatible`）。`min_engine` 缺省 = 不限制（`compatible`）。
  4. 栈仓 README 写明：改栈内容只推栈仓 main，**不需要**发引擎或客户端版本；只有动到引擎仓的栈契约/下载器/UI（需要发 `v*` / `client-v*` 时）才按引擎仓 `RELEASING.md` 走。
- **理由**：既能独立校验（贡献者本地 `node scripts/validate.mjs` 即可），又用真实 `engine-cli check` 兜底契约漂移；版本兼容放在安装入口检查，避免装了跑不起来的栈；不引入 GitHub API 或额外服务。
- **备选**：① 栈仓只依赖 engine-cli 校验 —— 需要每次拉引擎仓、贡献者本地门槛高；② 只做脚本校验、不跑真实 check —— 契约改动容易两边漂移；③ 只靠 `apiVersion` 不设 `min_engine` —— 同 apiVersion 下新字段/新行为无法表达引擎下限；④ 用 semver 预发布/范围表达式 —— 客户端/引擎现有版本比较只认三段数字（`RELEASING.md:43`），保持一致。
- **影响面**：栈仓 scripts 与 workflow；引擎仓 `02-profile-spec.md` 增补；`stack-market.js` 的版本比较与 `min_engine` 检查；CI 说明文档。

### D-SM-5 15 个官方栈迁移方案（只在第二段执行）

- **决策**：第二段按以下顺序执行，**同一阶段内原子完成「栈仓就绪 → 引擎仓去内置」**，避免出现两边都当源的中间态：
  1. 建仓 `xyztony999/ai-project-engine-stacks`（public + MIT + README/CONTRIBUTING/scripts/CI 骨架），开启 main 分支保护（PR 审核 + `validate`/`engine-contract` 必过）。
  2. 把 `profiles/` 下 15 个目录复制到 `stacks/`（名单以 `engine-manifest.json:36-50` 为准：`vue3-engine`、`react-vite-web`、`go-vue3`、`node-nestjs-mongo`、`springboot-vue-web`、`go-core`、`windows-winui3`、`node-mcp`、`winui3`、`node-cli`、`electron-vue3`、`python-fastapi`、`android-java`、`dotnet-core`、`dotnet-desktop`）；只取 Git 跟踪文件（`git ls-files profiles`，排除本机 gitignored 的 `.mimosa/` 两个目录）；**删除唯一被跟踪的 0 字节占位 `profiles/vue3-engine/skills/frontend-specs/.gitkeep`**（同目录另有 6 个 md 文件，不影响目录）；除删除该 `.gitkeep` 外，其余 96 个文件不改名、不改文件字节（不改行尾、不重排）。
  3. 为每个 `profile.yaml` 补 D-SM-3 元数据：`description`（按栈实际用途写一句，≤200 字；可从现有 `title` 提炼）、`author: xyztony999`、`maintainers: [xyztony999]`、`version: 1.0.0`、`tier: official`、`stack.min_engine: 1.2612.3`。其余字段与资产不动（正文里的示例若含项目专名，按 CONTRIBUTING 的 📎 纪律检查，不扩大改内容）。
  4. 跑 `node scripts/build-index.mjs` 生成 `index.json`（15 栈 96 文件），再 `node scripts/validate.mjs` 本地全绿；提交 PR，等栈仓 CI 两 job 全绿（`engine-contract` 钉 `ENGINE_REF=v1.2612.3`，若该 tag 尚未在引擎仓打，先合并引擎仓第二段代码到 main 后打 `v1.2612.3` 再跑）。
  5. 引擎仓同批次 PR：按 D-SM-6 改 manifest/pack/csproj/CI、按 D-SM-10/11 改 CLI/server、按 D-SM-12~15 改 WinUI 与串表、按 D-SM-16 改发版/文档/测试；删除 `engine/profiles/`（`git rm -r profiles`，不留空目录；`engine/design/engine-stack-market/` 保留）。
  6. 迁移校验清单（第二段实施记录逐项登记）：`grep -r "profiles/" engine-manifest.json` 只剩 `ownership.project`；`engine/cli/bin/engine-cli.js pack --target payload --out <tmp>` 的 `payload/` 无 `profiles/`；`dotnet publish` 的 `engine-root/` 无 `profiles/`；栈仓 `index.json` 为 15 栈 96 文件且无隐藏文件（`.gitkeep` 已删、`.mimosa/` 未迁入）；`node scripts/validate.mjs` 与 CI 绿；`engine/cli`/`engine/gui` 全量测试绿；`check-res-keys` 绿；`smoke.ps1`/`smoke-ui.ps1` 绿；用本地 stub 安装一个官方栈后项目激活、`doctor` 与工作流模式槽位解析（`pipeline-generic.dwf.ts`）均绿；真网手动验收「技术栈广场加载 + 安装一个官方栈」（不要求进 CI）。
  7. 回滚：迁移在单独分支/PR 完成；若栈仓 CI 不绿，不合并引擎仓去内置提交。引擎仓删除 `profiles/` 的提交保留在 git 历史可 revert；栈仓内容在引擎仓历史里仍有完整副本。
  8. 与 `website` 的连带：见 D-SM-16 与 §6 Q13（默认第二段同 PR 最小改 `website/scripts/sync-docs.mjs` 读提交进仓库的栈快照/索引，本设计轮不动 website）。
- **理由**：先把新源验绿再删旧源，任何一步失败都不影响现有用户；同批删除避免代码里同时维护两套源；元数据补齐后 15 栈在广场与旧仓行为一致。
- **备选**：① 先把 15 栈保留在引擎仓一段时间做双源 —— 双源漂移且与「不再内置」定案冲突；② 用脚本自动生成 description —— 容易空泛，官方栈数量少（15），人工写一句更稳；③ 栈仓先建空仓再逐个迁 —— 广场空窗期长。
- **影响面**：新仓库全部内容；引擎仓 `profiles/` 删除；测试夹具切换（D-SM-17）；网站同步脚本（Q13）。

### D-SM-6 引擎仓改造与 core 解析/激活/诊断改动点

- **决策**：
  1. **引擎仓不再携带任何栈**：删除 `profiles/`（`git rm -r` 跟踪内容；本机 gitignored 的 `.mimosa/` 不入库也不迁移；实现时清掉工作区残留，不留空目录/README 占位）；`engine-manifest.json` 删 `ownership.engine` 的 15 条 `profiles/<name>/`（`:36-50`），`:63` note 改为「技术栈由独立栈仓按需安装到本地用户栈库；ownership.project 的 `profiles/` 是项目业务 profile 与项目本地栈」；`pack.js` 删 `:28-29` 的 `profiles/<n>/` 映射（`payloadRel('profiles/x/')` 返回 `null`；`:3-8` 注释同步）；`copy-tree.js` 不变；`EngineGuiWinUI.csproj` 删 `:85` 的 `profiles/**` 项并改 `:6`/`:76` 注释；`build-winui.yml:102-104` 从「必须有非空 `engine-root/profiles`」改成只留 `engine-root/engine/doc-center`，并把 `engine-root/profiles` 加进 `:105-107` 的禁止存在检查（若存在直接 fail）；`smoke.ps1` 增加「发布闭包无 `engine-root/profiles`」断言。栈骨架模板只保留 `engine/gui/lib/stack-scaffold.js`（随 `engine/` 进 payload，CLI `stack.js:131` 已依赖它）。**发布闭包不新增 `.claude/**`**（`EngineGuiWinUI.csproj:79-85` 仍只拷 `engine-manifest.json`、`engine/cli/package.json`、`engine/cli/lib/**`、`engine/gui/server.js`、`engine/gui/lib/**`、`engine/doc-center/**`；`:6`/`:76` 注释同步写「发布闭包无 profiles、无 .claude；engine-root 作为项目根由 engine-manifest.json 标志，见 D-SM-6.2/5」）；`engine-root` 在去 `profiles/` 后继续作纯引擎态项目 fixture 靠下表的 `validateRoot` 扩展（不是靠改夹具或塞 `.claude/`）。
  2. **`core.js` 改动点（以当前行号为基准）**：

     | 位置/函数 | 改动 |
     |-----------|------|
     | 新增 `libraryRoot()`（导出） | `APE_STACKS_DIR` 为绝对路径时用它，否则 `path.join(os.homedir(), '.ai-project-engine', 'stacks')`；`APE_STACKS_DIR` 非法（非绝对）抛 E-STK-9（不静默回退用户目录） |
     | `validateRoot` `:31-41` | **扩展根标志（R-1）**：接受 `.claude/` **或** `profiles/` **或** `engine-manifest.json`（文件存在即可；与 `engineSelfRoot()` `:80-96` 及 `engine.js:55-76` 的引擎根标记一致）；同步改 `:29-30` 注释、`server.js:247` 注释、`cli.root.notEngineRepo` 文案（D-SM-11 表：zh「--root 不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）：{n1}」/ en「--root is not a project repo or engine root (none of .claude/, profiles/, or engine-manifest.json found): {n1}」）；`engine/cli/README.md:18` 与 `engine/gui/README.md:46,47,58` 同步；`cli.test.js:50-60` 保留无效根 `RootError` 断言并新增「仅 `engine-manifest.json` 的根 → `validateRoot` 通过、`profilesDirExists:false`、不抛 `RootError`」子例 |
     | `readManifests(root)` `:115-153` | 合并顺序：项目仓 `root/profiles/*`（原逻辑 `:116-134`，entry 加 `location:'project'`）→ 本地栈库 `<stacks>/<name>/profile.yaml`（仅 `type==techstack`，未同名，entry 加 `location:'library'`、无 `bundled`）→ 旧引擎根 `er/profiles/*`（仅 techstack，未同名，保留 `bundled:true` 与 `location:'legacy'`） |
     | `srcRootFor(root, rel)` `:99-104` | ① `within(root, rel)` 存在 → root；② `rel` 形如 `profiles/<name>/<rest>` 且 `<stacks>/<name>/<rest>` 存在 → `libraryRoot()`；③ 旧引擎根存在 → er；④ 回落 root |
     | `resolveStackFile(root, name, rel)`（新增导出） | 返回 `{ abs, rootKind }` 或 `null`：按项目仓 → 本地栈库 → 旧引擎根解析 `profiles/<name>/<rel>` 的真实绝对路径并做包含校验；供 `checkProfile` C-07、栈文件端点/工作流 RESOLVER 等复用（避免各处重复拼 `profiles/` 路径） |
     | `existsInEither(root,name,rel)` `:106-110` | 增加本地栈库存在判断（对 `profiles/<name>/<rel>` 映射到 `<stacks>/<name>/<rel>`）；函数名保留避免破坏导出 |
     | `canonicalSrc(root, src)` `:292-309` | 多探测一次本地栈库（按 `profiles/<name>/<rest>` 映射）；再走旧引擎根与项目 profile 目录回退 |
     | `listProfiles(root)` `:568-600` | `origin` 映射：project→`project`、library→`library`、legacy→`engine`（保持旧值兼容旧客户端）；返回值新增 `missingStacks: [{ name, why: ['active'|'depends'|'mounts'] }]`（扫 `settingsStacks`、`mountsStacks`、已激活业务 `depends`、mounts 记录 `src` 的 `profiles/<name>/`，凡不在 `manifests` 里的名字去重列出） |
     | `checkProfile(rootArg, nameArg, opts)` `:699-939` | 增加 `opts.library`（或新增导出 `checkLibraryStack(name)`）：库上下文跳过 `validateRoot` 与 C-09 扫描，其余 C-01/C-02/C-03/C-07/C-08 按合并清单执行；C-01 增可选元数据字段格式校验（D-SM-3）；C-03 不可达文案加 `stack install` 引导；C-07 经扩展后的 `existsInEither` 找到库内资产；C-08 不变 |
     | `activateCombo(rootArg, combo)` `:1029-1159` | 挂载计划 `:1079-1092` 与 mounts 记录形态**不变**（`src` 仍为 `profiles/<name>/<rel>`，使已有项目不需要改 mounts）；`mountAsset` 经新 `srcRootFor` 解析到本地栈库；返回报告新增 `missingStacks`（业务 depends + 直选栈中不在清单的名字）；缺栈时仍按 C-01/C-03 FAIL 门禁拒绝（不清旧挂载） |
     | `syncMounts(rootArg)` `:1203-1245` | 经新 `srcRootFor` 解析；源缺失（栈未安装）仍 `missing` 跳过、`status:'partial'`；`cli.sync.srcMissingNote` 文案改为引导 `stack install <name>`/技术栈广场 |
     | `doctor(rootArg)` `:313-555` | D-05 缺链内名文案（`cli.doctor.d05.missing`）追加安装引导；D-08 源缺失文案同引；其余判定/结构不变；`activation` 增 `missingStacks` 字段（可选） |
     | `readStackInventory(engineRoot)`（新增导出） | 返回 `{ library: Map, legacy: Map }`：本地栈库 techstack 条目 + 旧引擎根 `profiles/` techstack 条目（legacy 标记）；给服务端列表/catalog 与 CLI `stack list` 用，避免 `readManifests(root)` 在 `root === engineRoot` 时把旧引擎根栈当成 project 的歧义；`resolveStackDir(name)`（新增导出）按 library → legacy 定位栈目录 |
     | `engineSelfRoot()` `:80-96` | 不变（用于读引擎版本、旧引擎根回退、`pack`）；不再作为栈写入目标 |
     | `expectedMounts`/`expectedImports` `:184-212` | 不变（逻辑 `src` 前缀仍 `profiles/`） |
     | `engine/workflows/pipeline-generic.dwf.ts` `RESOLVER` `:151`（调用 `:165`） | 内嵌解析器里 `local`/`bundled` 两路查找改为调 `core.resolveStackFile(repo, name, rel)`（core 已在同一解析器里 `require`，见 `:151` 字符串内 `core.readManifests(repo)`）：`const asset = (rel) => { const f = rel ? core.resolveStackFile(repo, name, rel) : null; return f ? f.abs : null; };`；`:35` 注释「含引擎随发栈回退」改「项目仓 → 本地用户栈库 → 旧引擎根回退」；`engine/05-workflow-adapter.md:84` 同步改「栈资产项目仓优先、缺失回退本地用户栈库（旧引擎根只读回退）」；`workflow-templates.test.js` 补「本地栈库栈解析出真实资产路径」用例（D-SM-17） |

  3. **旧引擎根回退（legacy）**：只读、不出现在写入路径；用于（a）新 CLI 跑在旧插件 payload（仍带 `profiles/`）上、（b）旧复制模式项目仓 `engine/` 里还带 `profiles/` 的升级过渡。统一枚举 `source:'legacy'`、`location:'legacy'`（`origin:'engine'` 为旧客户端兼容投影，见 §2.1），不自动迁移到本地库（用户可到广场安装同名官方栈后按需删除旧副本——旧副本在引擎闭包里，升级客户端/插件后自然消失）。
  4. **不自动联网、不自动迁移**：升级后若项目引用栈在合并清单里找不到，行为按 D-SM-14（提示 + 一键安装）；`activateCombo`/`sync`/`doctor` 不触发任何网络请求。
  5. **引擎根作为项目根（R-1）**：`validateRoot` 扩展接受 `engine-manifest.json`（见第 2 条表），使发布闭包 `engine-root` 在删除 `profiles/` 后仍可被 `POST /api/projects` 与 `PATCH /api/projects/:id {root}` 接受：冒烟 F1（`Program.cs:812-818`）、P3 F1 回退（`:3518-3526`）、P6-B0 `p6-pure`（`:8754-8764`）、M-6 改绑 `engine-root-2` 副本（`:3286-3293`）与 P5-A2（`:6606-6626`）继续把 `engine-root` 当纯引擎态项目 fixture；旧用户通过旧「立即注册」登记的 engine-root 项目也继续合法（不再是栈文件读取前置，栈文件走本地库与 `/api/stacks/:name/file`）。**不选**「给发布闭包加 `.claude/`」（会把引擎仓 agent/command/skill 规则拷给每个用户、扩大闭包面并可能牵动 CI/泄漏/C-09 断言）与「只改夹具为带 `.claude/` 的临时目录」（让旧注册项与 engine-root 作为项目的语义失配，且 P3/p6only/P5 多处重复造夹具）。`engineSelfRoot()`/`engine.js validateEngineRoot` 判定不变。
- **理由**：逻辑 `src` 不变是零迁移的关键——已有项目的 `.profile-mounts.json`、`CLAUDE.md` 注入行、`settings.json` 全部不用改，`doctor` D-03/D-04/D-12 天然一致；三层优先级延续「项目优先」，本地栈库满足「跨客户端升级保留」，legacy 让旧环境不至于立刻坏；C-09 仍扫项目侧保证引擎纯净纪律不降级。`validateRoot` 认 `engine-manifest.json` 是零新增发布资产的兼容闭环：engine-root 既是引擎根也被既有注册项当项目根，拒绝它会让旧注册项与冒烟 F1/P3/P6-B0/P5-A2 在去 `profiles/` 后 400。
- **备选**：① mounts 记录改存绝对路径 —— 破坏已有项目且路径不可移植，不选；② 把本地栈库 symlink 进项目 `profiles/` —— 写入项目仓、污染 git、Windows 权限问题；③ 自动把旧引擎根栈拷进本地库 —— 违背不自动迁移且可能拷到旧版本；④ 删除 legacy 回退 —— 旧插件/旧复制模式项目升级即全红，不符合「已有项目不坏」。
- **影响面**：`engine-manifest.json`、`profiles/`（删）、`pack.js`、`core.js`、`stack.js`、`server.js`、`engine/workflows/pipeline-generic.dwf.ts`、`engine/05-workflow-adapter.md`、`EngineGuiWinUI.csproj`、`build-winui.yml`、`smoke.ps1`、相关测试与文档。

### D-SM-7 本地用户栈库：路径、目录布局、元数据与测试隔离

- **决策**：
  1. **路径**：`path.join(os.homedir(), '.ai-project-engine', 'stacks')`（Windows = `%USERPROFILE%\.ai-project-engine\stacks\`，与 `engine/gui/lib/registry.js:10-11` 的 `~/.ai-project-engine/` 同目录族，与 `engine/gui/lib/engine.js:16` 的 `settings.json` 同根）。**测试/多环境覆盖**：环境变量 `APE_STACKS_DIR`（必须绝对路径；设置后优先于 home 路径；非法值对栈操作抛 E-STK-9）。不新增 `settings.json` 键（不扩引擎闭包设置契约）；`stack.js` 对 `engine/gui/lib/registry.js` 做**延迟 require**（在 `findAssociations`/`usedByProjects` 真正调用时），避免测试 require 顺序与 `registry.js:10-11` 的 home 快照错位，也不拖慢不读注册表的命令。
  2. **目录布局**：

     ```
     ~/.ai-project-engine/stacks/
       installed.json            安装/来源元数据（机器可读；原子写）
       <name>/profile.yaml       栈本体（与栈仓 stacks/<name>/ 同构，逐文件校验和一致）
       <name>/...
       .tmp/                     下载暂存（成功即换入/失败清理；下次取锁后先恢复再清 >1h 残留）
       .staging/                 换入时的旧目录备份 old-<name>-<ts> + 待提交标记 new-<name>.json（先备份旧目标再写标记；字段与换入/恢复顺序见 D-SM-8.4；成功后按序删除）
       .lock                     互斥锁文件（内容 `{pid, ts}`，`wx` 创建；超过 10 分钟视为陈旧可破）
     ```

  3. **`installed.json` schema（schemaVersion 1）**：`{ "schemaVersion": 1, "stacks": { "<name>": { "source": "official"|"community"|"local", "repo": "xyztony999/ai-project-engine-stacks"|null, "version": "1.0.0", "installedAt": "<ISO>", "updatedAt": "<ISO>", "files": [{ "path": "profile.yaml", "size": 321, "sha256": "<hex>" }] } } }`。`source` 决定界面来源标与是否可更新/只读；`local` 条目 `repo:null`、`files` 可选（scaffold/adopt 也写入以便统一审计）。
  4. **容错**：`installed.json` 不存在 → 目录扫描当作 `local`（手工拷入/测试夹具仍可用）；存在但 JSON 损坏 → 读操作降级为目录扫描（`source:'local'`）并在列表带 `metaError`，写操作（install/update/remove/scaffold/adopt）报 E-STK-8「本地栈库元数据损坏：<path>——修复或删除该文件后重试」；不自动覆盖用户文件。目录里有 `profile.yaml` 但解析失败 → 作为 `parseOk:false` 条目照常列出（沿用现有栈卡解析失败行）。
  5. **用户自建 vs 官方/社区**：`installed.json.source` 为 `official`/`community` = 来自栈仓（有 `repo`/`version`/校验和）；`local` = 自建或项目 adopt 入本地库；`legacy` 不在本地库（来自旧引擎根）。`profile.author` 是展示字段，不参与来源判定。
  6. **测试隔离**：GUI 测试已在模块加载前设置 `USERPROFILE/HOME=fakeHome`（`gui.test.js:13-14`、`improvements.test.js:13-14` 等），`os.homedir()` 自动落 `fakeHome/.ai-project-engine/stacks` 与 `fakeHome/.ai-project-engine/projects.json`，测试夹具在该目录播种/断言；CLI 测试用 `APE_STACKS_DIR=<mkdtemp>` 隔离本地栈库，并新增 `engine/cli/test/isolate-home.js`（首行 require 即把 `USERPROFILE/HOME` 指到 mkdtemp 并导出该目录，**必须早于** `require('../bin/engine-cli.js')`/`require('../lib/stack')`/`helper`，因为 `registry.js:10-11` 在 require 时用 `os.homedir()` 求值）；会调 `remove` 关联校验、`stack list`（若输出 `usedByProjects`）或 `adopt` 的测试文件都在首行先 require 它并恢复 env；不新增 registry 的 env 覆盖键（保持 registry 契约不变）；WinUI 冒烟经 `StartShell` 隔离 `USERPROFILE/HOME`（`smoke-ui/Program.cs:1495-1516`），库与注册表落 `<isoHome>\.ai-project-engine\`，驱动器可经绝对路径预置夹具（同进程可写隔离 home）。
- **理由**：与现有用户级数据同根、随客户端升级/卸载保留（卸载器只删发布目录，不删用户 home）；`installed.json` 单文件原子写容易做事务与回滚；容错策略让手工/测试夹具不被元数据卡死；不写 settings.json 避免动已冻结的服务端设置契约。
- **备选**：① 放 `%LOCALAPPDATA%` —— 客户端/插件在插件模式下也跑 CLI，跨工具一致用 home 更稳，且与 registry/settings 同处；② 每栈目录内放 `.meta.json` —— 磁盘状态分散、换入换出要同步两份；③ 存进 `settings.json` —— 会污染用户设置并加大 GUI 写冲突；④ 默认落项目仓 `.claude/stacks` —— 不能跨项目共享，且升级/换项目就丢。
- **影响面**：`engine/cli/lib/stack-store.js`（新）、`core.js`、`stack.js`、`stack-market.js`、`server.js`；GUI tests `fakeHome` 夹具；CLI tests `APE_STACKS_DIR`；`smoke-ui` 隔离 home 预置；README/手册说明库路径。

### D-SM-8 下载/安装/更新协议：数据源、校验、原子性、重试与缓存

- **决策**：
  1. **数据源常量**（只存 `engine/cli/lib/stack-market.js`）：`STACK_REPO_OWNER='xyztony999'`、`STACK_REPO_NAME='ai-project-engine-stacks'`、`DEFAULT_BASE_URL='https://raw.githubusercontent.com/xyztony999/ai-project-engine-stacks/main'`、`BASE_ENV='APE_STACKS_BASE_URL'`（绝对 http/https URL 才生效，去尾斜杠；非法回退默认并记诊断日志；仅供测试/本地 stub）。所有请求**不带 `Authorization`、不带 Cookie、不读任何 token**（ER-05）；请求头 `User-Agent: engine-cli/<版本>`、`Accept: */*`；回环地址禁用代理（同更新检查口径）。
  2. **取索引**：`GET {base}/index.json`，超时 10s，网络错误/5xx 重试 1 次（间隔 300ms），4xx/坏 JSON/形状不符不重试；校验 `schemaVersion===1`、`stacks` 数组、每项字段类型与 `name` 正则、`path==='stacks/'+name`、`files` 路径安全。**缓存**：CLI 单进程每次现取；GUI server 进程内缓存 60s（`GET /api/stack-market` 失败不缓存；`?refresh=1` 强制刷新）；**不做磁盘缓存**（离线时已安装列表照常可用，广场显示失败态可重试）。
  3. **下载单个栈（install/update 共用）**：按 index 的 `files` 逐个 `GET {base}/{path}/{file.path}`（路径分段 `encodeURIComponent`）；并发 4；单文件超时 15s，网络错误/5xx 重试 1 次；404/校验不过不重试（校验不过时若 index 是本次新取，重取 index 一次再比，处理 main 更新竞态；仍不符 → E-STK-12）。每个文件到内存前/落盘后都校验 `size` + `sha256`（原始字节）；限制：单文件 ≤2 MiB、总大小 ≤5 MiB、文件数 ≤200、相对路径白名单与段数 ≤8、禁止隐藏路径段（`.` 开头）、扩展名仅 `.md/.yaml/.json`（与 D-SM-4③ 文件面同规，下载侧再验一遍，绝不信任 index）。
  4. **原子安装与取锁后的崩溃恢复（F-7 协议，v1.3 定稿）**：所有写操作共用同一锁（第 5 条）。**写入顺序固定为「先备份旧目标 → 再写标记 → 换入新目标 → 写元数据 → 清备份/标记」**：
     1. 在 `{library}/.tmp/<name>-<pid>-<rand>/` 落全部文件（每写一个文件前做包含校验确保仍在该暂存目录内）→ 全量校验和复验（`size`+`sha256`）。
     2. `hadOld = fs.existsSync(<stacks>/<name>)`。若 `hadOld` 为真，**先把目标 rename 到 `.staging/old-<name>-<ts>`**（同卷原子 rename；`<ts>` 由 UTC 时间生成、冲突重试），记下 `oldDir` 相对名；此步完成后 `<stacks>/<name>` 必须不存在。
     3. **原子写待提交标记** `.staging/new-<name>.json`（先写 `.staging/new-<name>.json.tmp-<pid>` 再 rename）：字段至少 `{ "schemaVersion":1, "name":"<name>", "hadOld":true|false, "oldDir":"old-<name>-<ts>"|null, "new": <完整待提交条目 E>, "oldVersion":"<旧版本>"|null, "pid":<int>, "ts":"<ISO>" }`；其中 `E` 即即将写入 `installed.json` 的条目 `{source, repo, version, installedAt, updatedAt, files:[{path,size,sha256}]}`，`new.version` 与 `new.files`（path/size/sha256 列表）就是新条目的版本/文件指纹（`oldDir` 只在实际存在备份时非空）。
     4. rename `.tmp/<name>-<pid>-<rand>/` → `<stacks>/<name>`（同卷原子换入）。
     5. **原子写 `installed.json`**（写 `<library>/installed.json.tmp-<pid>` 再 rename 覆盖；`stacks[name] = E`，其余条目与 `schemaVersion` 原样保留）。
     6. 成功后清理：先删 `old-<name>-<ts>`（若 `hadOld`），再删 `.staging/new-<name>.json`（两步之间崩溃可由下面恢复表安全处理）。**显式错误路径（进程仍存活、同步抛出；与下面的崩溃恢复表分开）**：step 1~4 任一步失败 → 清理 `.tmp/` 暂存与已写标记 `M`，若旧目标已 rename 到 `O` 则把 `O` rename 回 `T`，`installed.json` 不动；step 5 写 `installed.json` 失败 → **新装**（`hadOld:false`、无 `O`）删除新目标 `T` 与标记 `M`、**不补提交安装元数据**、`installed.json` 不动，**更新**（`hadOld:true`、`O` 在）删除 `T`、把 `O` rename 回 `T`、删 `M`、旧条目保持；step 6 清理失败 → 提交已成功（`T` 与 `installed.json` 均为新态），**不回滚目录**，只尽力删 `O`/`M` 并把失败记 warning 留给下次取锁恢复。只有**崩溃恢复路径**（进程被强杀/断电、下次取锁先按下面恢复表处理）才允许「未提交且无 `O` 且 `matchesNew(T,M)` 为真」的新装把 `M.new` 补写进 `installed.json`（补提交）；显式失败不补提交。

     **取锁后、任何新写入/清理之前的崩溃恢复**（逐 `<name>` 处理 `.staging/new-<name>.json` 与 `.staging/old-<name>-*` 残留；恢复/清理记诊断日志）。记号：`T` = `<stacks>/<name>`，`M` = `.staging/new-<name>.json`，`O` = 该名备份目录（优先 `M.oldDir` 指向者，否则取最新一份 `old-<name>-*`，按名字定宽 UTC 时间戳倒序），`I` = `installed.json` 的 `<name>` 条目。比较口径：`matchesNew(T,M)` = `T` 的文件集合及每文件 `size`+`sha256` 逐项等于 `M.new.files`；`committed(M,I)` = `I` 存在且 `source/repo/version` 与 `files`（path/size/sha256）等于 `M.new`。所有动作幂等，可重复执行：
     - **M 存在，T 缺失**：有 `O` → 把 `O` rename 回 `T`（恢复旧态），**成功后删除 `M`**，`installed.json` 保持旧条目（覆盖「旧目标已备份、标记已写但暂存尚未换入」窗口）；无 `O` 且 `M.hadOld===false`（新装尚未换入）→ 只删 `M`；无 `O` 且 `M.hadOld===true`（异常：旧备份丢失）→ 删 `M` 并记 warning，不动任何目录与 `installed.json`。
     - **M 存在，T 存在**：
       - ① `committed(M,I)` 为真（已提交）：保留 `T`，删 `O`（若有）与 `M`；若同时 `matchesNew(T,M)` 为假则保留 `O`、只删 `M` 并记 warning（不删可能唯一可用的备份）。
       - ② 未提交且 `O` 存在：回滚——删 `T`（`T` 若匹配 `M.new` 是未提交新副本，旧副本在 `O` 中）→ 把 `O` rename 回 `T` → 删 `M`；`installed.json` 保持旧条目。
       - ③ 未提交且无 `O`（含新装 `hadOld:false` 与旧备份丢失）：**绝不删 `T`**——若 `matchesNew(T,M)` 为真，把 `M.new` 原子写进 `installed.json`（补提交）后删 `M`；若为假（`T` 仍是旧内容/标记残留/外来目录），保留 `T`、只删 `M` 并记 warning，不动 `installed.json`。
     - **M 不存在，T 缺失，O 存在**：把 `O` rename 回 `T`（覆盖「先 rename 旧目标、尚未写标记」窗口）；`installed.json` 不变（若本来无该条目仍无，目录扫描按 `local` 列出）。
     - **M 不存在，T 存在，O 存在**：**不删/不动 `T`**；`O` 视为陈留备份，按 >1h 清理规则删除（未满 1h 保留）；**无当前条目 `I` 也不删 `T`、不把 `O` 换回**（明确 v1.2 的歧义表述）。
     - **M 不存在，T 缺失或存在，无 `O`**：不触碰目标；只做 >1h 暂存残留清理。

     恢复只读 `installed.json`；若它损坏/不可读，按 D-SM-7.4 拒绝写操作（E-STK-8），且不做依赖 `I` 的提交/回滚决定，只执行不依赖元数据的安全动作（`T` 缺失 + `O` 存在 → 还原 `O`→`T`，有 `M` 则一并删），其余标记/备份保持原样。**清理顺序**：上面恢复全部完成之后，才清理 `.tmp/` 与 `.staging/` 中超过 1 小时的残留（未完成下载目录、陈旧 `old-*`、`new-*.json.tmp-*`；不删恢复流程刚消费/恢复的对象）。
  5. **互斥**：所有写操作（install/update/remove/scaffold/adopt 写本地库）先取 `{library}/.lock`（`wx` 写 pid+ts）；被占且未超过 10 分钟 → E-STK-9「另一个栈库操作正在进行，稍后再试」；超过 10 分钟允许破锁（记日志）。**取锁成功后的第一件事是执行第 4 条的崩溃恢复（在锁内、任何新写入/清理之前；恢复动作幂等），恢复完成后才允许开始新操作**。读操作不加锁（读 `installed.json` 走容错，目录原子换入保证读到完整旧/新目录）。
  6. **幂等/状态**：`install <name>`：未安装 → 安装（`status:'installed'`）；已安装 old → 比较 index 版本，index 新则更新（`status:'updated'`），相同或 index 更旧 → 不降级、`status:'already-installed'`；已安装同名 `source:'local'` → 拒绝 E-STK-6「本地栈库已有同名自建栈：<name>——先删除本地栈再安装」；index 无此名 → E-STK-10；`--stack-version <v>` 不等于 index 当前版本 → E-STK-10（`cli.stack.versionNotFound`，退出 3，见 Q12）；`min_engine` 不满足 → E-STK-14；当前引擎版本读不到 → `minEngineVerdict:'unknown'`，跳过限制并带 `warnings`（`W-STK-MINENGINE` / `cli.stack.minEngineUnknown`）。`update [name]`：不带 name 更新全部 `source ∈ {official, community}` 且 index 版本更高的栈（`local` 跳过、`legacy` 不处理），结果 `status` 为 `updated`（全部更新）或 `up-to-date`（全部已最新）或 `mixed`（有更新也有跳过/已最新，附 `results[]`）；带 name 时 `source:'local'` → E-STK-4（本地自建栈不随广场更新）、`source:'legacy'` → E-STK-4 / API 400 `srv.stacks.legacyReadOnly`（旧引擎根栈不可更新，先到广场安装官方版本）、未安装 → E-STK-7、已最新 → `status:'up-to-date'`；更新成功若有关联项目，响应带 `usedBy` 与提示（不自动 sync）；copy 挂载模式的项目需用户到项目点同步/重新激活，symlink 模式随源更新即时生效。
  7. **错误码**（详见 §2）：E-STK-8 本地元数据损坏；E-STK-9 栈库路径/锁/写权限不可用；E-STK-10 广场无此栈；E-STK-11 下载失败（网络/超时/HTTP 非 2xx）；E-STK-12 内容校验失败（schema/路径/大小/校验和）；E-STK-13 被项目引用拒绝删除；E-STK-14 min_engine 不满足；E-STK-15 删除缺确认（缺 `--yes`/`yes:true`）。
- **理由**：raw.githubusercontent.com 无需鉴权、无 API 匿名限流（GitHub REST 60 次/小时/IP 在共享出口易触发）；迁移后 15 栈共 96 个文件 444,230 字节（每栈 3~13 个文件），逐文件下载 + 校验和可行且能精确防篡改；原子目录换入 + 单文件元数据写 + 取锁后残留恢复保证崩溃/断网不留半装也不丢旧副本；索引与文件都从 main 取，靠 sha256 兜住竞态；不落盘缓存符合 ER-05 最小持久化面与离线语义。
- **备选**：① GitHub REST contents API —— 匿名限流、返回 base64 体积更大；② codeload zip/tar 一次拉整仓 —— 需要自己解析 zip/tar（Node 无内置 zip 解析），且改一个栈要下整仓；③ git clone/pull —— 要求用户装 git 且仓库体积增长；④ 本地磁盘缓存 index —— 需要失效/清理策略且离线可用性收益有限（已安装列表已离线可用）；⑤ 下载后只校验整包哈希 —— 无法定位坏文件且 index 仍需逐文件清单。
- **影响面**：`engine/cli/lib/stack-market.js`（新，~250 行）、`stack-store.js`（新）、`stack.js`、`server.js` 端点；GUI stub 测试；WinUI 广场卡/详情加载态与错误态；文档列出 `APE_STACKS_BASE_URL` 仅测试用。

### D-SM-9 删除语义与关联校验：真删 + 二次确认 + 被引用拒绝

- **决策**：
  1. **删除 = 从本地用户栈库移除（真删）**：删 `<stacks>/<name>/` 目录并删 `installed.json` 对应条目（不用归档）；不做回收站/备份。官方/社区栈删除后可到广场重装（`reinstallable:true`）；本地自建栈删除后不可恢复（`reinstallable:false`）；legacy（旧引擎根）栈不在本地库，删除端点返回 400 `srv.stacks.legacyReadOnly`（不修改引擎根）。
  2. **二次确认**：GUI 用 `ConfirmDialog.ConfirmAsync`（`Views/ConfirmDialog.xaml.cs:33-40`，确认钮红色前景样式已在 `ConfirmDialog.xaml:46`）；确认文案区分官方/社区 vs 本地自建（`StackDetail.RemoveConfirmOfficial` / `RemoveConfirmLocal`，逐字见 D-SM-15）。CLI `stack remove <name>` 必须带 `--yes`（或 `--json` 也一样），不带 → E-STK-15 退出 3，文案按 source 提示「真删、不可恢复/可从广场重装」；API `POST /api/stacks/:name/remove` 必须 `{yes:true}`，否则 400。legacy（旧引擎根）栈不在本地库：CLI 返回 E-STK-4/`cli.stack.legacyReadOnly` 退出 3，API 400 `srv.stacks.legacyReadOnly`（不修改引擎根）。
  3. **关联校验口径**（CLI 与 API 共用 `findAssociations(name, {root})`，`registry` 延迟 require）：对象 = `~/.ai-project-engine/projects.json` 注册表里的全部项目（`engine/gui/lib/registry.js:10-11,25-36`）∪ CLI 传入的 `--root` 项目（若合法）。对每个可读项目 `p`：
     - 若 `p/profiles/<name>/profile.yaml` 存在（项目本地同名栈，项目优先会遮蔽库内栈）→ **不算阻止项**，记入 `warnings`（`why:'local-shadow'`）；
     - 否则满足任一即算关联（`projects` 列表，`why` 取第一个命中）：`settingsStacks`（`.claude/settings.json` env.ACTIVE_STACKS）含 name → `active`；`mountsStacks`（`.profile-mounts.json` stacks）含 name → `active`；已激活业务 profile 的 `profile.depends` 含 name → `depends`；`.profile-mounts.json` 的 mounts 记录有 `src` 以 `profiles/<name>/` 开头 → `mounts`；
     - 项目不可读（缺根/JSON 坏）记 `warnings`（`why:'unreadable'`），不阻止但明确告知检查不到。
     未激活业务 profile 里写的 `depends` 不算关联（只要该业务不在激活态，不构成「激活链仍引用」）；用户可在激活区取消勾选本栈，或摘除业务/`off`，再删。
  4. **拒绝返回结构**（不抛异常；CLI status refused exit 2；API HTTP 200 `ok:true` + `result`）：

     ```json
     {
       "status": "refused",
       "code": "E-STK-13",
       "error": "还不能删除 demo-stack：2 个项目还在使用它。先到这些项目里解除关联再删",
       "stack": "demo-stack",
       "projects": [{ "id": "abc123def456", "root": "D:\\Project\\demo-app", "note": "演示项目", "why": "active" }],
       "warnings": [{ "id": "fedcba987654", "root": "D:\\Project\\other", "note": "自建同名栈", "why": "local-shadow" }]
     }
     ```

     成功返回：`{ status:'removed', name, source, reinstallable, warnings }`。拒绝时不改任何文件；不自动摘除/不级联。
  5. **界面呈现**：已安装详情页点删除 → 确认对话框 → 若 refused：Warning InfoBar 显示 `S("StackDetail.RemoveBlockedMsg", name, projects.Count)`（与面板同源的本机短句，客户端自己代入栈名与阻止项目数；服务端 `result.error` 仅给 CLI/API/日志消费）+ 页头下方 `StackDetailRemoveBlockedPanel`（`RemoveBlockedHint` + 每个阻止项目一枚 `StackDetailRemoveBlockedLink` HyperlinkButton，点击 `NavigateToProject(new ProjectNavState(id))` 跳项目详情）；不跳走、栈仍在。若成功：设 pending notice `StackDetail.RemoveToast` 并 `NavigateToTag(StacksTag)` 回列表（列表重新拉取，已无该栈）。
- **理由**：用户定案 6；真删避免越积越多的归档目录；关联校验覆盖用户定案列的「激活链 settings/mounts、depends、项目本地 profiles 同名」并把「同名本地栈」定义为 warning（项目优先语义下项目实际用的是自己的副本，删库内栈不会破坏它；若保守一刀切阻止，用户永远删不掉同位官方栈，故不选阻止）；把拒绝做成结构化 result 与激活 refused（`server.js:308-312` 返回 `result.status:'refused'`）一致，WinUI 无需解析错误体就能拿到项目列表。
- **备选**：① 删除时自动从项目摘除/级联 —— 偷偷改用户项目状态，违背「先解除关联」定案；② 归档不删（沿用旧 forget）—— 用户明确要真删；③ 关联扫描所有磁盘目录 —— 不可行，只查注册表 + `--root`；④ 项目本地同名也算阻止 —— 理由同上，不选（保留 warning 可见性）；⑤ API 返回 409 冲突 —— `EngineApi.SendAsync`（`EngineApi.cs:168-190`）不保留错误体，要拿项目列表还得扩客户端错误模型，不选。
- **影响面**：`stack-store.js`/`stack.js`/`stack-market.js`、`server.js` 删除端点、WinUI 详情页与对话框、串表、冒烟与 GUI/CLI 测试、`/stack` 与手册 06。

### D-SM-10 CLI `stack` 子命令、`/stack` 命令与插件会话

- **决策**：
  1. **动词集**（`engine-cli stack <verb> [name] [flags]`）：

     | 动词 | 语义 | 关键参数/flag | 结果 `status` |
     |------|------|---------------|----------------|
     | `list` | 合并视图：项目本地栈（`location:'project'`、`source:'local'`）+ 本地栈库（`location:'library'`、`source:'official'|'community'|'local'`）+ 旧引擎根（`location:'legacy'`、`source:'legacy'`）；每项含 `name`、`title`、`author`、`version`、`layers`、`inChain`（`--root` 项目上下文，无则空）、`usedByProjects`（注册表；无则空）。`source` 与 `location` 全库统一（§2.1），不再有 `kind`/`bundled` 字段 | `--root --json` | `[]` |
     | `search [query]` | 拉取 index（或从缓存）按 name/title/description/author/layers 过滤列出可安装项（含 `installed`、`installedVersion`、`updateAvailable`、`minEngineVerdict`） | `--json`（可选 query 位置参数，复用 `stackTarget`） | 数组/`search` |
     | `install <name>` | 从栈仓下载到本地栈库；幂等/更新语义见 D-SM-8 | `--stack-version <v>`（可选；index 只有当前 main 版本，指定不等于当前则 E-STK-10 + `cli.stack.versionNotFound`，退出 3，不联网拉历史 tag）、`--json` | `installed|updated|already-installed` |
     | `update [name]` | 更新指定栈或全部仓库来源栈；跳过本地自建/legacy；不降级 | `--json` | `updated|up-to-date|mixed`（全部时给 `results[]`；`mixed` 已列入 §2.1） |
     | `remove <name>`（别名 `delete`、`uninstall`） | 本地栈库真删；关联校验拒绝；必须 `--yes`；旧 `forget` 为弃用别名（同 remove，输出带弃用提示） | `--yes --root --json` | `removed|refused` |
     | `scaffold <name>` | 在**本地栈库**生成槽位化骨架（复用 `engine/gui/lib/stack-scaffold.js`），写 `installed.json`（`source:'local'`、`version:'0.1.0'`、作者取 git user.name），用库上下文 check（不依赖项目根） | `--title --layers --env --json` | `scaffolded` |
     | `adopt <name>` | 项目内 `profiles/<name>` → 本地栈库（move：原件归档 `.archived/profiles/<name>-<ts>/`；链内占用 refused；库内同名 E-STK-6；原 depends 引用不变，本地库回退自动生效） | `--root --json`（必须合法项目根） | `adopted|refused` |

  2. **参数与根依赖**：`--json` 对所有动词输出机器可读 JSON；`--version` 仍是全局 CLI 版本，栈版本用 `--stack-version`。**根依赖边界**：`list` / `search` / `install` / `update` / `remove` / `scaffold` **不调用 `core.validateRoot`，可在任意 cwd 运行**——`--root` 只提供可选项目上下文（`list` 的 `inChain`/`usedByProjects`、`remove` 的额外关联项目）；未传 `--root` 或传了非项目目录时项目上下文为空并带 `warnings`（不报 RootError）；`adopt` 必须给合法项目根（缺失/无效 → RootError/用法错误退出 3）；`scaffold` 不再写引擎根/不再改 `engine-manifest.json`；`adopt` 不再要求引擎根定位（也不再检查「引擎仓自身」——引擎仓不再存栈）。`remove` 的注册表关联仍读 `~/.ai-project-engine/projects.json`（与 `--root` 是否合法无关）。
  3. **退出码与 `--json` 错误出口**：`0` 成功（含 `already-installed`/`up-to-date`/`mixed`/`removed`）；`2` 拒绝或运行失败（`status:'refused'` 的 E-STK-13、`adopt` 链内占用 refused、E-STK-11/12/14）；`3` 用法/参数/目标错误（E-STK-2/3/4/5/6/7/8/9/10/15、未知动词、缺 `--yes`）。**实现要点**：`engine/cli/bin/engine-cli.js:262` 的 `/^E-STK-\d$/` 必须改为 `/^E-STK-\d+$/`（否则 E-STK-10~15 落入通用 `cli.err.stack` 退出 2 且 `--json` 拿不到错误码）；`stack` 分支改写为按错误码集合决定退出码（`E-STK-11/12/13/14` → 2，其余 E-STK → 3），且 `--json` 下**所有**错误（用法、库、下载、拒绝）都在 stdout 输出 `{ok:false,error:{code,message}}`（非 `--json` 仍写 stderr）；`status:'refused'` 的报告按 `{status:'refused',...}` 输出并退出 2。**E-STK 错误码关系（F-3 定死归属）**：**E-STK-1/2/3 只属于骨架校验**，GUI `POST /api/stacks` 与 CLI `stack scaffold` 都直接调 `engine/gui/lib/stack-scaffold.js:113-118` 的 `scaffoldStack(libraryRoot, req)`：目标目录存在 → E-STK-1，错误消息 `t('srv.stackScaffold.nameTaken', { n1 })`（`stack.js` 不再做旧的 `:133-135` 同名预检；CLI `bin` 输出时若 message 已以 `${code} ` 开头就原样输出、不重复拼前缀），`normalizeRequest` 非法 → E-STK-2/3；**E-STK-4** 名字非法 / 非 techstack / adopt 源不存在 / `update` 遇 `source:'local'`（`cli.stack.notManaged`）或 `source:'legacy'`（`cli.stack.legacyReadOnly`）/ `remove` 遇 `source:'legacy'`（`cli.stack.legacyReadOnly`，D-SM-9.2）；**E-STK-5** 保留「引擎根未定位」（仅在需要读引擎版本做 `min_engine` 判断且引擎根缺席时记 warn，不阻断 scaffold/adopt；不再有「adopt 引擎仓自身」分支）；**E-STK-6 只属于「库内已有同名栈的写入冲突」且不含 scaffold**：`install` 遇 `source:'local'` 同名栈 → E-STK-6 + `srv.stacks.installNameTaken`（API）/ `cli.stack.installNameTaken`（CLI），`adopt` 库内已有同名栈 → E-STK-6 + `cli.stack.adoptNameTaken`；旧的 `cli.stack.scaffoldNameTaken` 删除（两语言同步删）。E-STK-7（目标不在本地栈库：update/remove）；**E-STK-8 改为「本地栈库元数据 installed.json 损坏/不可写」**（旧 ownership.engine 含义随去内置退役）；新增 E-STK-9~15 见 §2。
  4. **`/stack` 命令文档（`.claude/commands/stack.md`）改写**：开头改「分发事实源是独立栈仓 + 本地用户栈库」；命令表改为 `/stack list`、`/stack search [关键词]`、`/stack install <name>`、`/stack update [name]`、`/stack create <name>`（分析 → `stack scaffold` 落本地栈库 → 会话填充）、`/stack edit <name>`（本地栈库内栈的会话修改；官方/社区栈本地只读，引导自建或去栈仓贡献）、`/stack adopt <name>`、`/stack remove <name>`（执行前必须向用户确认，CLI 带 `--yes`）；弃用 `forget` 说明；把「缺栈」处置写成第一类排障：`doctor`/`check`/`sync` 报缺栈 → 先 `stack search` 确认 → `stack install <name> --json` → 项目侧 `sync` 或重新应用激活；明确禁止手改 `installed.json` 或直接拷目录。错误码表更新为 §2 全表。
  5. **插件会话与工作流模式（payload 不再带栈）**：`codex.js:52` 与 `dsh-skill.js:61-62` 的「内置栈回退 payload/profiles」文案改为「技术栈来自本地用户栈库 `~/.ai-project-engine/stacks`；缺栈用 `engine-cli stack install <name>` 安装（独立栈仓）或由客户端技术栈广场安装」；DSH 自包含技能清单（`dsh-skill.js:14,28`）不变（仍带 `stack-scaffold.js` 等 CLI 运行时）。`doctor` D-05/D-08、`sync` partial、`check` C-03 的文案都指向 `stack install <name>`/技术栈广场；AI 会话不自行联网安装，需按 `/stack` 文档在用户确认后执行（新增 `stack install` 是确定性动作，直接委托 CLI）。工作流模式 `engine/workflows/pipeline-generic.dwf.ts` 的槽位解析经 D-SM-6 的 `core.resolveStackFile` 同走本地栈库——用户先 `stack install`（或客户端广场安装）后重跑工作流即可解析到真实资产路径，不需要改项目仓。
- **理由**：沿用「确定性委托 CLI + 生成式留白」模式（`stack-mgmt/00-decisions.md:16`）；把所有写库动作收进 CLI 保证幂等/原子/校验；把「库操作不依赖项目根」与「注册表延迟读取」写死，避免新装用户从任意目录首次 `stack install` 被 `validateRoot` 拦下（现 `stack.js:98,129` 的旧行为）；`bin` 正则与 JSON 错误出口统一后 agent 才能在 `--json` 下拿到错误码；旧 `forget` 保留别名减少脚本断裂，但语义变化必须明说；`--stack-version` 避开全局 `--version`。
- **备选**：① 新增独立 `stack-market` 命令族 —— 与 `/stack` 心智模型分裂，用户定案明确要 `stack` 子命令；② 把 remove 写成 `forget` 不变 —— 语义与「真删」冲突；③ 保留 ownership 登记/引擎根写 —— 与去内置冲突；④ 允许 AI 会话自动 `stack install` 不询问 —— 违背「不自动联网下载」定案（缺栈提示由用户点/确认触发）；⑤ 给 registry 加 env 覆盖键 —— 本设计选择测试侧 require 前重定向 home（不改 registry 契约；若实现段发现更稳可再议）。
- **影响面**：`engine/cli/lib/stack.js`（重写为主）、新增 `stack-store.js`/`stack-market.js`、`bin/engine-cli.js`（参数/分发/输出/正则）、`lang/{zh-CN,en}.js`、`engine/workflows/pipeline-generic.dwf.ts`（槽位解析经 core）、`engine/05-workflow-adapter.md`、`.claude/commands/stack.md`、`engine/manual/06-stacks.md`、`engine/manual/03-commands.md`、`engine/03-extension-guide.md` §4、`codex.js`/`dsh-skill.js` 文案、CLI 测试。

### D-SM-11 本机服务 API 契约（新增/修改端点、错误口径、i18n 落点）

- **决策**：
  1. **路由前缀与注册**：广场端点统一 `/api/stack-market*`（避开 `server.js:435` 的 `:name` 正则吞并，见 §0.5-3）；栈文件/删除/更新挂 `/api/stacks/:name/*`；所有新路由加在 `ROUTES`（`server.js:235-667`）对应区段，参数/路由仍走 `server.js:693-704`。端点完整表见 §3.1。
  2. **修改的既有端点**：
     - `GET /api/stacks`（`:424-433`）：数据源从 `engineRoot/profiles` 改为 `core.readStackInventory(core.engineSelfRoot())`（**只列本地栈库 + legacy 旧引擎根**，不列其它项目的业务 profile；项目本地栈不进本页）；新增字段 `engine.stacksDir`；每条栈加 `description/author/maintainers/version/minEngine/minEngineVerdict/source/location/installedAt/editable`（`source:'official'|'community'|'local'|'legacy'`，`location:'library'|'legacy'`；`minEngineVerdict:'compatible'|'incompatible'|'unknown'`，无 `min_engine` 或读不到版本按 §2.1）；`usedBy` 改为全部注册项目中关联本栈的（含 depends 口径，与 D-SM-9 一致，但用于展示不区分阻止）；顶层新增 `missing`（聚合各项目缺栈）；保留老字段 `name/title/layers/requiresEnv/assets/usedBy/parseOk/parseError` 与 `engine.{version,root,projectId}`（`projectId` 保留但不再用于栈文件，可为 null）。
     - `GET /api/stacks/:name`（`:435-468`）：目录取 `core.resolveStackDir(name)`（library → legacy；查找不到 404 `srv.stacks.notFound`）；`files` 仍用逻辑前缀 `profiles/<name>/<rel>`（WinUI `StackFileProjection.Groups` 不变，`StackDetailViewModel.cs:15-33`）；新增 `source/location/author/maintainers/version/description/minEngine/minEngineVerdict/installedAt/editable/usedBy/dir`；`engineProjectId` 字段保留恒 `null`（弃用）。
     - `POST /api/stacks`（`:471-487`）：改为在本地栈库 scaffold（`stackScaffold` 新实现），返回 `stack.dir` 为本地库绝对路径、`stack.source:'local'`、`stack.location:'library'`、`stack.version:'0.1.0'`、`stack.author`（可空）；校验用库上下文（`checkProfile(..., {library:true})`）；E-STK-1/2/3 语义保留（E-STK-1 改由 `t('srv.stackScaffold.nameTaken', { n1 })` 产出，`engine/gui/lib/stack-scaffold.js:113-118` 不再硬编码中文）；不再需要引擎根注册项。
     - `GET /api/engine/catalog`（`:492-506`）：改从 `core.readStackInventory(core.engineSelfRoot())` 取 techstack（本地栈库 + legacy），每项输出 **`origin:'library'|'engine'`（与 `listProfiles` 同一套 `origin` 值域——`location:'legacy'` 投影为 `origin:'engine'`，F-6）、`location:'library'|'legacy'`、`source`**；新增可选字段 `author/version`；孵化向导（`POST /api/projects/wizard` `:528-543`）的栈白名单改为在 `core.readStackInventory` 里取本地已装栈并**去掉 `server.js:537` 的 `if (catalog.length)` 条件**——空库也校验全部 `stacks`，未知栈一律 400：`catalog` 为空时用新键 `srv.wizard.stackCheckNoStacks`（zh/en 见下表，`{n1}`=未知栈名），非空时沿用 `srv.wizard.stackCheckFailed`（`{n1}`=未知栈、`{n2}`=已装清单——`catalog` 非空所以 `{n2}` 不会是空串，空库场景走新键、不存在空清单拼出「可用：」的问题）；测试矩阵按空库与非空库两条断言（D-SM-17）。
     - `GET /api/projects/:id/profiles`（`:299` 走 `core.listProfiles`）：`origin` 取值 `project`/`library`/`engine`（仅 `location:'legacy'` 映射为 `engine`，兼容旧客户端）；返回值新增 `missingStacks`（D-SM-6）。
     - `GET /api/overview`（`:329-356`）：行新增 `missingStacks: string[]`（由 `listProfiles` 同口径算；不可读行则空数组）。
  3. **新增端点**：见 §3.1（`GET/PUT /api/stacks/:name/file`、`POST /api/stacks/:name/remove`、`POST /api/stacks/:name/update`、`GET /api/stack-market`、`GET /api/stack-market/:name`、`GET /api/stack-market/:name/file`、`POST /api/stack-market/install`）。
  4. **状态码与响应口径（F-8）**：成功与「业务拒绝」用 HTTP 200 `{ok:true,result:{status,...}}`（删除被引用 refused 同此，理由见 D-SM-9）；参数/契约错误 400 `{ok:false,error}`（**仅 E-STK-1/2/3/4/5/6/8/9/14/15**、E-DOC-2/3）；只读编辑/删除/更新 legacy 403 或 400（编辑官方/社区 403 `srv.stacks.readOnly`；remove/update 遇 legacy 400 `srv.stacks.legacyReadOnly`）；**E-STK-7 → 404**：栈不存在（remove）404 `srv.stacks.notFound`、栈未安装（update）404 `srv.stacks.notInstalled`；**E-STK-10 → 404**：广场无此栈 404 `srv.market.notFound`；上游下载/索引失败 502 `{ok:false,error}`（E-STK-11/12）；引擎不可用 503（沿用 `getCore()` `server.js:73-84`）；未捕获异常 500。`EngineApi.SendAsync`（`EngineApi.cs:168-190`）仍按非 2xx 抛 `EngineApiException(message,status)`，客户端只需对 404 做不存在态、对 502/400 显示 message。
  5. **栈文件端点语义**（新 `engine/gui/lib/stack-files.js`）：只接受逻辑路径 `profiles/<name>/<rel>`（也接受 `<rel>`，内部规范化到逻辑前缀；解析到 `resolveStackDir(name)` 内的 `<rel>`，`path.relative` 防穿越）；支持面与 `server.js:451` 的 `\.(md|yaml|json)$` 完全一致（仅 `.md`/`.yaml`/`.json`，不收 `.yml/.txt`）：`GET ?path=&raw=1`：`.md` 返回 `{path,title,raw,html,editable,kind:'markdown'}`（html 用 `lib/md.js` 渲染，XSS 安全同 docs；`editable = source==='local'`），`.yaml/.json` 返回 `{path,title,raw,editable:false,kind:'raw'}`（不渲染、只读原文），其它扩展名 400 `srv.stacks.fileUnsupported`，超过 512KB 400 `srv.docs.tooLarge`（复用）；`PUT /api/stacks/:name/file` 只允许 `source==='local'` 且 `.md`（其它 403 `srv.stacks.readOnly` 或 400 `srv.stacks.fileEditUnsupported`），512KB 上限（`srv.docs.contentTooLarge`），原子写（tmp+rename，同 `docs.writeDoc:156-160`），返回 `{path,bytes}`；编辑后不自动 check（界面可提示用户 `check`/重启会话）。legacy 栈文件只读（`source:'legacy'`）。**广场文件预览** `GET /api/stack-market/:name/file?path=<rel>` 同样按 index 里该栈 `files[]` 的 `size`/`sha256` 校验：先查 index 条目（不在清单 404 `srv.market.notFound`），再按 D-SM-8 的单文件超时/大小上限下载并核 `size`+`sha256`，网络失败 502 `srv.market.filePreviewFailed`，校验/路径不符 502 `srv.market.badPayload`（不缓存坏内容；预览只读）。
  6. **项目文档树对本地栈库的预期（I-3）**：`engine/gui/lib/docs.js:94-103` 的 `docTree` 对激活链 profile 只 `collectMd(root, 'profiles/<name>')`；本地栈库栈激活后，项目文档树的「链内 profile（技术栈）」一节不会列出库内栈文件（项目业务 profile 仍在项目仓 `profiles/`，照旧列出）。这是**预期收缩**：栈文件统一在客户端「技术栈」页（新栈文件端点）查看/编辑；本设计不改 docs 树为读库（避免把用户 home 路径混入项目文档树与搜索白名单），文档/README 写明；`docs.test.js` 的既有项目本地栈用例保持。
  7. **i18n 落点**：按 `server.js:22-33` 的约定，服务端用户可见短句一律放 `engine/cli/lib/lang/{zh-CN,en}.js` 的 `srv.*`（`server.js:24-33` 说明 `MODULE_LAYOUT_INVALID` 是历史例外，新串不再写死本文件）；CLI 文案放 `cli.stack.*`/`cli.doctor.*`/`cli.check.*`/`cli.sync.*`；两语言 keyset 由 `i18n.test.js:20-29` 守着，en 不得含 CJK。**新增/修改的 `srv.*`/`cli.*` 逐字表**（实现段照抄；R5/R6 不涉及 CLI 字典，只要求中英成对）：

     | 键 | zh-CN | en |
     |----|-------|----|
     | `cli.root.notEngineRepo`（改，R-1） | --root 不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）：{n1} | --root is not a project repo or engine root (none of .claude/, profiles/, or engine-manifest.json found): {n1} |
     | `srv.stacks.readOnly` | 官方/社区栈本地只读——要修改请新建本地自建栈，或到栈仓库贡献 | Official and community stacks are read-only locally — create a local stack to customize it, or contribute to the stacks repository |
     | `srv.stacks.fileUnsupported` | 只支持查看 .md、.yaml、.json 文件 | Only .md, .yaml, and .json files can be viewed |
     | `srv.stacks.fileEditUnsupported` | 只有本地自建栈的 .md 文件可以在这里编辑 | Only .md files in local stacks can be edited here |
     | `srv.stackScaffold.nameTaken` | E-STK-1 本地栈库已存在同名栈：{n1}——换名，或先删除它 | E-STK-1 a stack with the same name already exists in your local stack library: {n1} — choose another name, or delete it first |
     | `srv.wizard.stackCheckNoStacks` | E-WIZ-4 栈校验失败：未知技术栈 {n1}——本地栈库还没有安装任何技术栈，先到技术栈广场安装 | E-WIZ-4 stack validation failed: unknown stacks {n1} — no stacks are installed in your local stack library yet; install one from Stack marketplace first |
     | `srv.stacks.confirmRequired` | 删除会从本地栈库真删——确认后带 yes:true 再请求 | Deleting removes the stack from your local library for good — send yes:true after you confirm |
     | `srv.stacks.removeInUse` | 还不能删除 {n1}：{n2} 个项目还在使用它。先到这些项目里解除关联再删 | Cannot delete {n1} yet: {n2} projects still use it. Untie it from those projects first |
     | `srv.stacks.removed` | 已删除 {n1} | Deleted {n1} |
     | `srv.stacks.legacyReadOnly` | 这是旧版内置栈，不在本地栈库，不能在这里删除或更新 | This is a legacy built-in stack, not in your local stack library; it cannot be deleted or updated here |
     | `srv.stacks.updateNotManaged` | 本地自建栈不随技术栈广场更新——直接编辑即可 | Local stacks do not update from Stack marketplace — edit them directly |
     | `srv.stacks.alreadyUpToDate` | {n1} 已是最新版本 {n2} | {n1} is already up to date ({n2}) |
     | `srv.stacks.updated` | 已更新 {n1} 到 {n2} | Updated {n1} to {n2} |
     | `srv.stacks.updatedInUse` | 已更新 {n1} 到 {n2}；{n3} 个项目在用，到项目里同步后生效 | Updated {n1} to {n2}; used by {n3} projects — run Sync in those projects to apply |
     | `srv.stacks.installed` | 已安装 {n1} {n2} | Installed {n1} {n2} |
     | `srv.stacks.alreadyInstalled` | {n1} 已安装（{n2}），无需重装 | {n1} is already installed ({n2}); nothing to reinstall |
     | `srv.stacks.installNameTaken` | 本地栈库已有同名自建栈：{n1}——先删除本地栈再安装 | A local stack with the same name already exists: {n1} — delete it before installing |
     | `srv.market.fetchFailed` | 没连上技术栈广场，检查网络后再试 | Could not reach Stack marketplace — check your network and try again |
     | `srv.market.notFound` | 技术栈广场里没有这个技术栈：{n1} | Stack marketplace has no stack named {n1} |
     | `srv.market.badIndex` | 技术栈广场的数据格式不对，暂时不能安装 | Stack marketplace data is not in the expected format; installing is unavailable right now |
     | `srv.market.badPayload` | 下载的内容校验没通过，已丢弃——稍后重试 | The downloaded content failed verification and was discarded — try again later |
     | `srv.market.minEngine` | 这个栈需要引擎 {n1} 或更高版本（当前 {n2}）——先更新客户端或插件 | This stack needs engine {n1} or newer (current {n2}) — update the client or plugin first |
     | `srv.market.downloadFailed` | 下载技术栈没成功——检查网络后再试 | Downloading the stack did not finish — check your network and try again |
     | `srv.market.filePreviewFailed` | 这个文件没预览成功——稍后重试 | Could not preview this file — try again later |
     | `srv.stacks.notInstalled` | 这个栈还没安装，先在技术栈广场安装再更新 | This stack is not installed yet; install it from Stack marketplace before updating |
     | `cli.stack.usage`（改） | 用法：stack <list\|search\|install\|update\|remove\|scaffold\|adopt> [name]…（含别名与 `--yes`/`--stack-version` 说明） | Usage: stack <list\|search\|install\|update\|remove\|scaffold\|adopt> [name] ... (aliases, --yes, --stack-version) |
     | `cli.usage`（改，仅 stack 段与 `use --stacks` 一句） | 其余逐字保留；`stack <verb> [name]` 段改为「技术栈管理：list（本地栈库+旧版内置合并视图）/ search（搜技术栈广场）/ install（从栈仓下载到本地栈库）/ update（更新已装官方/社区栈）/ remove（本地栈库真删，需 --yes；forget 为弃用别名）/ scaffold（本地栈库骨架）/ adopt（项目内栈迁入本地栈库，原件归档）」；`use --stacks` 的「栈可为引擎随发栈」改为「栈来自项目仓、本地栈库或旧版内置」 | Rest verbatim; the `stack <verb> [name]` block becomes "Stack management: list (local stack library + legacy built-in merged view) / search (search Stack marketplace) / install (download from the stack repo into the local stack library) / update (update installed official/community stacks) / remove (real delete from the local stack library, requires --yes; forget is a deprecated alias) / scaffold (local stack library skeleton) / adopt (move a project stack into the local stack library, original archived)"; in `use --stacks`, "stacks may be engine-bundled" becomes "stacks come from the project repo, the local stack library, or legacy built-in" |
     | `cli.stack.legend`（改） | `+` = 本地栈库（来源与作者见 JSON） · `#` = 旧版内置（legacy，只读回退） · 未标记 = 项目本地栈 | `+` = local stack library (see JSON for source and author) · `#` = legacy built-in (read-only fallback) · unmarked = project-local stack |
     | `cli.list.legend`（改） | (* = 激活业务 profile，+ = 激活链内栈，# = 旧版内置栈[origin:engine]；本地栈库/项目仓条目无标记，细分见 --json 的 origin/location) | (* = active business profile, + = stack in activation chain, # = legacy built-in stack [origin:engine]; local stack library and project entries are unmarked; see origin/location in --json) |
     | `cli.check.c07.assetMissing`（改） | {n1}/{n2} 不存在（项目仓、本地栈库与旧引擎根均未找到） | {n1}/{n2} missing (found in neither the project repo, the local stack library, nor the legacy engine root) |
     | `cli.stack.installNameTaken` | 本地栈库已有同名自建栈：{n1}——先删除本地栈再安装 | A local stack with the same name already exists: {n1} — delete it before installing |
     | `cli.stack.adoptNameTaken`（改） | 本地栈库已存在同名栈：{n1}——换名，或先删除再纳管 | A stack with the same name already exists in your local stack library: {n1} — choose another name, or delete it before adopting |
     | `cli.stack.scaffoldNext`（改） | 会话填充实质内容（rules / specs / 编排 agent，契约见 03-extension-guide §4）；本地栈库路径见 stack list --json 的 dir | Fill in the real content in a session (rules / specs / orchestrating agents; contract: 03-extension-guide §4); see dir in stack list --json for the stack directory |
     | `cli.stack.adoptDoneNote`（改） | 项目仓原件已归档（.archived/）；原 depends/use --stacks 引用不变（本地栈库回退自动生效） | The original in the project repo is archived (.archived/); existing depends/use --stacks references keep working (the local stack library fallback applies automatically) |
     | `cli.stack.notInstalled` | 本地栈库没有这个技术栈：{n1}（stack list 查看已安装；stack install {n1} 安装官方栈） | No such stack in your local stack library: {n1} (run stack list to see installed stacks; stack install {n1} installs it from the stack repository) |
     | `cli.stack.notInMarket` | 技术栈广场里没有这个技术栈：{n1}（stack search <关键词> 查找） | Stack marketplace has no stack named {n1} (run stack search <keyword> to look around) |
     | `cli.stack.confirmRemoveLocal` | 删除会从本地栈库真删自建栈 {n1}，不可恢复——确认后加 --yes 重跑 | Deleting removes your local stack {n1} from the local stack library for good and cannot be undone — add --yes to run it after you confirm |
     | `cli.stack.confirmRemoveRepo` | 删除会从本地栈库真删 {n1}；官方/社区栈以后可从技术栈广场重装——确认后加 --yes 重跑 | Deleting removes {n1} from the local stack library for good; official and community stacks can be reinstalled from Stack marketplace later — add --yes to run it after you confirm |
     | `cli.stack.removeInUse` | 栈还在被 {n1} 个项目使用（{n2}）——先到这些项目里解除关联再删 | The stack is still used by {n1} projects ({n2}) — untie it from those projects before deleting |
     | `cli.stack.removed` | 已删除 {n1}（{n2}） | Deleted {n1} ({n2}) |
     | `cli.stack.installed` | 已安装 {n1} {n2} | Installed {n1} {n2} |
     | `cli.stack.alreadyInstalled` | {n1} 已安装（{n2}），无需重装 | {n1} is already installed ({n2}); nothing to reinstall |
     | `cli.stack.updated` | 已更新 {n1} 到 {n2} | Updated {n1} to {n2} |
     | `cli.stack.updatedInUse` | 已更新 {n1} 到 {n2}；{n3} 个项目在用，到项目里同步后生效 | Updated {n1} to {n2}; used by {n3} projects — run Sync in those projects to apply |
     | `cli.stack.upToDate` | {n1} 已是最新（{n2}） | {n1} is already up to date ({n2}) |
     | `cli.stack.notManaged` | {n1} 是本地自建栈，不随技术栈广场更新——直接编辑即可 | {n1} is a local stack and does not update from Stack marketplace — edit it directly |
     | `cli.stack.downloadFailed` | 下载技术栈没成功：{n1}——检查网络后再试 | Downloading the stack did not finish: {n1} — check your network and try again |
     | `cli.stack.badPayload` | 下载内容校验没通过：{n1}——已丢弃，稍后重试 | Downloaded content failed verification: {n1} — discarded, try again later |
     | `cli.stack.minEngine` | {n1} 需要引擎 {n2} 或更高版本（当前 {n3}）——先更新客户端或插件 | {n1} needs engine {n2} or newer (current {n3}) — update the client or plugin first |
     | `cli.stack.minEngineUnknown` | 读不到当前引擎版本，跳过最低引擎版本检查 | Could not read the current engine version; skipped the minimum engine version check |
     | `cli.stack.versionNotFound` | 栈仓当前只提供 {n1} 的版本 {n2}，没有 {n3}（只支持当前版本） | The stack repository currently offers {n1} version {n2}; {n3} is not available (only the current version is supported) |
     | `cli.stack.legacyReadOnly` | 这是旧版内置栈，不在本地栈库——到技术栈广场安装官方版本后再删除旧副本 | This is a legacy built-in stack and is not in your local stack library — install the official version from Stack marketplace, then remove the old copy |
     | `cli.stack.forgetDeprecated` | forget 已改为 remove（本地栈库真删）；建议改用 stack remove <name> --yes | forget now behaves like remove (real delete from the local stack library); prefer stack remove <name> --yes |
     | `cli.stack.invalidLibraryDir` | APE_STACKS_DIR 必须是绝对路径：{n1} | APE_STACKS_DIR must be an absolute path: {n1} |
     | `cli.stack.metaCorrupt` | 本地栈库元数据损坏或不可写：{n1}——修复或删除该文件后重试 | Local stack library metadata is corrupt or not writable: {n1} — fix or remove it and try again |
     | `cli.stack.busy` | 另一个栈库操作正在进行，稍后再试（锁：{n1}） | Another stack library operation is in progress; try again shortly (lock: {n1}) |
     | `cli.stack.forgetMissing`（改） | 旧版 forget 目标不存在：{n1}（本地栈库没有这个栈；stack list 查看） | Legacy forget target not found: {n1} (the local stack library has no such stack; run stack list) |
     | `cli.doctor.d05.missing`（改） | 链内引用的 profile/栈不存在：{n1}——若是技术栈，到技术栈广场安装或运行 stack install {n2} | Profile/stack referenced by the chain is missing: {n1} — if it is a techstack, install it from Stack marketplace or run stack install {n2} |
     | `cli.check.c03.unreachable`（改） | 依赖不可达：{n1}——项目仓与本地栈库都没有这个 profile（技术栈可到技术栈广场或运行 stack install {n1} 安装） | Dependency unreachable: {n1} — neither the project repo nor the local stack library has this profile (for a techstack, install it from Stack marketplace or run stack install {n1}) |
     | `cli.sync.srcMissingNote`（改） | 有挂载没同步：源文件在项目仓和本地栈库都找不到。通常是技术栈还没安装——到技术栈广场或运行 stack install <name> 安装后，再 sync；受影响的记录见 doctor D-08。 | Some mounts were not synced: their source files exist in neither the project nor the local stack library. This usually means the stack is not installed yet — install it from Stack marketplace or with stack install <name>, then sync again. doctor D-08 lists the affected records. |

     说明：上表只列新增与改写的 `srv.*`/`cli.stack.*`/相关 `cli.*` 键（v1.4 增 `cli.root.notEngineRepo` 改值行，R-1；CLI 字典既有键，不增 WinUI 键数）；`cli.stack.distributed`、`cli.stack.notDistributed`、`cli.stack.ownershipMissing`、`cli.stack.adoptSelfRepo`、`cli.stack.scaffoldNameTaken`（F-3 删除：scaffold 冲突走 E-STK-1/`srv.stackScaffold.nameTaken`）、`cli.stack.forgetInUse`、`cli.stack.forgetDoneNote` 随新旧逻辑移除（两语言同步删，keyset 测试守护）；`cli.stack.adoptNameTaken` 保留键名但改写为本地栈库语义（E-STK-6，用于 adopt）。
- **理由**：keep `GET /api/stacks`/`/api/engine/catalog`/`/api/projects/:id/profiles` 形状可加成，老页面逻辑只需适配新字段；新端点走同一 `ok/error` 口径与 `EngineApi` 模型；删除拒绝用 200 result 与现有激活 refused 一致；i18n 按现有分层（CLI 字典 = 服务端短句事实源，见 `server.js:22-33`）不新增例外。
- **备选**：① 走 `/api/stacks/market` —— 被 `:name` 吞并且限死栈名，不选；② 复用 `docs` 端点靠「注册本地栈库为项目」—— 需要把用户 home 注册成项目、`validateRoot` 还需改造，且污染项目列表；③ 删除用 409 + 客户端扩错误体 —— 改动面更大；④ 服务端短句写死 server.js —— 违背 `server.js:24-33` 约定；⑤ 新端点返回英文错误 —— 与现有客户端原样显示服务端短句的模型冲突。
- **影响面**：`engine/gui/server.js`、`engine/gui/lib/stack-files.js`（新）、`engine/gui/lib/stack-scaffold.js`（E-STK-1 走 `t()`）、`engine/cli/lib/lang/{zh-CN,en}.js`、`Infrastructure/EngineApi.Stacks.cs`（扩 DTO/方法）、WinUI 页面与 VM、测试。

### D-SM-12 WinUI 技术栈页：同页两分段「已安装 / 技术栈广场」+ 广场详情新页

- **决策**：
  1. **导航与承载**：保留左侧窗格「技术栈」页签与 `StacksPage` 一个页面，页内头行下加两枚分段按钮 `StacksTabInstalled`（已安装，默认选中）/ `StacksTabMarket`（技术栈广场）；选中态用 `AccentButtonStyle`、未选中用 `QuietButtonStyle`（或成对 ToggleButton 样式，二选一实现，语义与 AutomationId 不变）。切换只切两个内容区的 `Visibility`，不重建页面；首次切到广场才发 `GET /api/stack-market`（懒加载，不给已安装用户增加启动/进页网络请求）。新增二级页 `StackMarketDetailPage`（导航登记 `StackMarketDetailTag`，归属 `StacksTag`；`MainWindow` 加 `NavigateToMarketStack(StackMarketNavState)`；`StacksPage` 支持 `StacksNavState(bool Market)` 作为导航参数/`CaptureState` 以便从项目详情「去技术栈广场」直接落广场段）。
     - 选择理由：两段都是「技术栈」主题，放同页避免左侧窗格多一个页签、也延续现有技术栈页的心智模型；广场详情需要文件预览（较重的阅读区），做成二级页而不是对话框，沿用 `StackDetailPage` 的页面模式与返回链接；`StacksPage` 已有 `AdaptiveGridLayout` 卡片网格，两段共用同一网格样式。
  2. **已安装段**：顶部（若 `GET /api/stacks` 的 `missing` 非空）显示 `StacksMissingPanel`（Warning 样式自动化容器 `AutomationStackPanel`）：标题 `PageStacks.MissingTitle`；每行 `StacksMissingRow`（文本 `PageStacks.MissingRow` 代 name 与项目数 + `StacksMissingInstallBtn` 文案 `PageStacks.MissingInstallBtn`）；点击调 `POST /api/stack-market/install {name}`，成功收起点按的已安装列表重拉（`ReloadAsync`），失败 InfoBar 显示服务端短句（见 D-SM-14）。其下为现有栈卡网格 `StacksGrid`（`AdaptiveGridLayout MinItemWidth=420`）：卡片保留整卡按钮（`StacksCard`，`OnCardClick` 进 `StackDetailPage`），芯片行在现有分层/env N/资产计数后追加：作者芯片（`PageStacks.AuthorChip`，`author` 非空才加）、版本芯片（`PageStacks.VersionChip`）、来源芯片（`PageStacks.SourceOfficial`/`SourceCommunity`/`SourceLocal`/`SourceLegacy`——分别显示官方/社区/本地自建/旧版内置）；**顺序固定为**：分层（按 `layers` 原序）→ `PageStacks.EnvChip` → `PageStacks.AssetCounts` → 作者（有才加）→ 版本 → 来源；P5-C4 按此精确序列断言（D-SM-17.4）。使用方行照旧（`StacksUsedByLink`）。卡片文本投影在 `StackCardVm`（`StacksViewModel.cs:49-109`）与 `BuildChips` 扩展；`PageStacks.EngineVersion` 尾注保留。
  3. **技术栈广场段**：
     - 工区顶部一行：搜索框 `StacksMarketSearchBox`（`PlaceholderText=PageStacks.MarketSearchPlaceholder`，`TextChanged` 本地过滤，不逐键请求服务端）、层筛选下拉 `StacksMarketLayerFilter`（选项：`PageStacks.MarketLayerAll` + backend/frontend 两个实际层值；ComboBox 选中即过滤）、刷新钮 `StacksMarketRefreshBtn`（`PageStacks.MarketRefresh`，调 `GET /api/stack-market?refresh=1`）。筛选逻辑在 VM 纯函数：name/title/description/author 子串大小写不敏感匹配 + 层匹配（任一层命中）。
     - 列表 `StacksMarketGrid`（`AdaptiveGridLayout MinItemWidth=420`，`ItemsRepeater AccessibilityView=Control`）：每卡 `StacksMarketCard` 是整卡 Button（点击进 `StackMarketDetailPage`，`Tag` 带 name；内层操作按钮用 `e.OriginalSource` 判定避免冒泡误触发，写法同 `StacksPage.xaml.cs:54-61`）；卡内元素：`StacksMarketCardTitle`（名称）、`StacksMarketCardSub`（标题）、`StacksMarketCardDesc`（描述，`TextWrapping=Wrap`、`MaxLines=2`、`TextTrimming=CharacterEllipsis`）、芯片行（`StacksMarketCardChips`：来源=官方/社区（广场只列栈仓条目，不会出现本地自建/legacy）+ 层 + 版本 `vX` + 作者 `作者 X`）、操作按钮 `StacksMarketCardActionBtn`（AutomationId 单一，文案随状态：未装 `PageStacks.InstallBtn`；已装且 index 新 → `PageStacks.UpdateBtn`；已装且最新/更高 → `PageStacks.InstalledChip` 禁用；`!compatible`（minEngine 过高）→ 禁用并 `ToolTipService.ToolTip=StackMarket.Incompatible`；进行中 → `PageStacks.Installing`/`PageStacks.Updating` 且禁用，防重入）。
     - 状态区 `StacksMarketStatePanel`（`StatePanel Prefix=StacksMarket` → `StacksMarketState`/`StacksMarketStateText`/`StacksMarketStateSubText`）三态：加载（`Common.Loading`）、空（`PageStacks.MarketEmpty` 无筛选/无条目；`PageStacks.MarketNoResults` 有筛选但 0 命中）、失败（主文本 `PageStacks.MarketFailed`，副文本=服务端短句，附重试钮 `StacksMarketRetryBtn` 文案 `Shell.BtnRetry`）。失败只影响广场段，不弹对话框、不影响已安装段。
     - 操作流：点安装/更新 → 按钮立即禁用并显示进行中文案 → 调 `POST /api/stack-market/install {name}`（更新可用同一端点或 `/api/stacks/:name/update`，客户端统一用 `/api/stack-market/install` 让服务端按 installed 状态决定 install/update；`/api/stacks/:name/update` 留给 CLI/GUI 显式更新）→ 成功：重新拉 `GET /api/stack-market`（命中 60s 索引缓存，不重发网络）+ 顶部成功消息条显示 `PageStacks.InstalledToast` 或 `PageStacks.UpdateToast`/`UpdateToastInUse`（按 result.status 与 `usedBy.length`）；失败：Error InfoBar 显示服务端短句（或 `PageStacks.ActionFailed` 兜底），按钮恢复。安装成功后本地栈目录/`installed.json` 立即生效，无需重启客户端。
  4. **广场详情页 `StackMarketDetailPage`**（新文件 `Views/StackMarketDetailPage.xaml(.cs)` + VM 投影放 `ViewModels/StacksViewModel.cs` 或新 `StackMarketViewModel.cs`）：**覆写 `WindowTitle`**（同 `StackDetailPage.xaml.cs:41` 写法：`_name.Length > 0 ? S("StackMarket.WindowTitle", _name, S("Shell.WindowTitle")) : null`，进入/重建时 `RefreshWindowTitle()`）；返回链接 `StackMarketDetailBackLink`（`StackMarket.Back` → 带 `StacksNavState(Market:true)` 回广场段）；标题 `StackMarketDetailTitle`；信息区：`StackMarketDetailAuthor`（`StackMarket.Author` + 作者值）、`StackMarketDetailMaintainers`（有才显示）、`StackMarketDetailSourceLink`（HyperlinkButton，显示 `StackMarket.Source` + 仓库路径/`repo`，点击 `NativeLauncher.OpenAsync` 打开 `https://github.com/xyztony999/ai-project-engine-stacks/tree/main/stacks/<name>`，内容 `StackMarket.OpenRepo` 或链接文本）、`StackMarketDetailVersion`、`StackMarketDetailMinEngine`（含 `minEngineVerdict` 提示：incompatible 显示 `StackMarket.Incompatible`，unknown 显示 `cli.stack.minEngineUnknown` 同义轻声提示或省略——本设计用 `StackMarket.Incompatible` 仅 incompatible；unknown 时详情不显示阻塞提示）、`StackMarketDetailDesc`（无描述用 `StackMarket.NoDescription`）、兼容提示 `StackMarketDetailIncompatible`（`StackMarket.Incompatible`）；操作按钮 `StackMarketDetailActionBtn`（文案/状态同广场卡，含安装/更新/已安装/进行中/禁用）+ 已安装状态文本 `StackMarketDetailInstalledNote`（`S("StackMarket.InstalledNote", installedVersion)`，仅 `installed==true` 可见，AutomationId 同名）；文件区 `SectionBox`（标题 `StackMarket.FilesTitle`）内左侧文件树 + 右侧预览：复用 `FileViewPane`（IdPrefix `StackMarketFile`，只读 `CanEdit=false`），文件清单来自 `GET /api/stack-market/:name` 的 `files`（`.md/.yaml/.json`）；点文件调 `GET /api/stack-market/:name/file?path=<rel>`（服务端按 index 做 size+sha256 校验，见 D-SM-11.5），Markdown 用 `MarkdownView` 渲染、yaml/json 按原文等宽显示；未选文件显示引导（`StackMarket.GuideTitle` / `StackMarket.PickFile`）；单文件预览失败 `StackMarket.PreviewFailed`/服务端短句；页面级加载/失败/404 态用 `StatePanel Prefix=StackMarketDetail`（`StackMarketDetailState*`）：主文案失败态用 `StackMarket.LoadFailed`（副文本=服务端短句，附重试钮 `StackMarketDetailRetryBtn`= `Shell.BtnRetry`），不存在态 `StackMarket.Missing` + `StackMarket.BackToList`。`StackMarketNavState(string Name)` 作带参导航状态并实现 `CaptureState()`（语言切换回放）。
  5. **布局/无障碍纪律**（对照 `engine/gui-winui/README.md` 布局约定）：根 `ScrollViewer` 关横向滚动；卡片网格用 `AdaptiveGridLayout`、芯片行用 `WrapLayout`；容器带 AutomationId 一律用 `AutomationStackPanel`/`AutomationGrid`/`AutomationContentControl`（`Border` 无自动化对等项）；`ChipTemplate` 只经 `ContentPresenter.ContentTemplate` 用，每个 Repeater 自己声明内联包装 `DataTemplate`（不共用模板实例）；模板根事件用 `Tag="{x:Bind …}"` 不靠 DataContext；所有新文字走串表（R9 零硬编码中文）；按钮/卡片均键盘可达（`Button`），分段按钮与筛选控件自然在 Tab 序；动态状态按钮用 `AutomationProperties.SetName` 与可见文案同步。
- **理由**：同页分段改动最小、复用现有卡片网格与样式，且满足「广场按需打开」；广场详情单独成页承载文件预览与仓库信息，避免把已安装详情页（编辑/删除）做成复杂分支；搜索与层筛选在前端过滤 15+ 条数据零延迟；操作后复用服务端索引缓存避免重复打网络。
- **备选**：① 技术栈广场做左侧窗格第三个页签 —— 增加导航项、改窗格顺序与多个既有冒烟断言（`P5-B3`），收益低；② 广场详情用 ContentDialog —— 文件预览空间不足、嵌套滚动与对话框尺寸难控；③ 每次搜索请求服务端 `?q=` —— 多一次本地 HTTP 往返且离线/抖动影响输入；④ 已安装段卡片加内嵌更新按钮 —— 卡片是整卡 Button，嵌套交互复杂，更新入口统一放广场段更清楚。
- **影响面**：`Views/StacksPage.xaml(.cs)`、`ViewModels/StacksViewModel.cs`、新 `Views/StackMarketDetailPage.xaml(.cs)`、`Views/NavigationRegistry.cs`、`MainWindow.xaml.cs`、`Infrastructure/EngineApi.Stacks.cs`、串表、`check-res-keys.mjs` `KEY_PREFIX` 加 `StackMarket`、冒烟。

### D-SM-13 WinUI 已安装详情、删除/拒绝、新建与编辑

- **决策**：
  1. **已安装详情页（`StackDetailPage` 改造）**：头部标题/副行保留；芯片行（`StackDetailChips` `:97-111`）沿用 `StackCardVm.BuildChips` 并追加作者/版本/来源芯片（与卡片同一投影、同一顺序：layers → env → assets → author（有才加）→ version → source，见 D-SM-12.2；`StackDetailPage.xaml.cs:156-163`；P5-C4 按此精确断言）；`.xaml` 去掉「引擎目录未注册」面板与 `RegisterBtn`/`PickFileText`/`NotRegisteredText`（`:184-209`），`StackDetailPage.xaml.cs` 去掉 `_engineProjectId`/`EnsurePane` 对注册项的依赖与 `OnRegisterClick`（`:497-517`）；改为**始终**创建 `FileViewPane`（IdPrefix `StackDetailFile`），文件树来自 `GET /api/stacks/:name` 的 `files`，文件读写走新栈文件端点（`EngineApi.GetStackFileAsync/SaveStackFileAsync`）。若 `GET /api/stacks/:name` 404 → 保留不存在态（`StackDetail.Missing`/`BackToList`）；引擎不可用 503 → 分区失败态 + 去设置链接（沿用现状）。复制路径按钮改为复制本地栈目录（`GET /api/stacks/:name` 返回的 `dir`，或 `<stacksDir>/<name>`）；`StackDetail.CopyPath`/`Copied`/`CopyFailed` 文案保留。
  2. **只读与可编辑规则**：`source==='local'` 的栈：`.md` 文件可编辑（`editable=true`，显示「编辑」钮，保存走 `PUT /api/stacks/:name/file`，保存后提示 `Common.Saved` 并重读）；`.yaml/.json` 只显示原文（无编辑钮）。`source ∈ {official, community, legacy}`：全部文件只读（`editable=false`），页头下方显示 `StackDetail.ReadOnlyHint`（Hint 样式，AutomationId `StackDetailReadOnlyHint`）；`GuideSub` 已改为「自建栈的 .md 文件可以直接编辑」。不提供「把官方栈复制为自建栈」按钮（v1；用户可用新建向导或栈仓库）。
  3. **删除入口与二次确认**：头行右侧在 `StackDetailCopyPathBtn` 旁加 `StackDetailRemoveBtn`（按钮文案 `StackDetail.RemoveBtn`，`Foreground={ThemeResource SystemFillColorCriticalBrush}` 同 `ActivateOffBtn` 的危险色写法，不用自造样式）；点击：`ConfirmAsync(XamlRoot, S("StackDetail.RemoveTitle"), source==='local' ? S("StackDetail.RemoveConfirmLocal", name) : S("StackDetail.RemoveConfirmOfficial", name, version), S("StackDetail.RemoveBtn"))` → 取消/Esc 不做事；确认 → `POST /api/stacks/:name/remove {yes:true}`。`source==='legacy'` 时按钮不显示（旧内置栈不在本地库，无法从这里删；提示由 `ReadOnlyHint` 覆盖）。
  4. **结果处理**：
     - `result.status==='removed'`：`Services.SetPendingNotice(S("StackDetail.RemoveToast", name))` → `NavigateToTag(NavigationRegistry.StacksTag)`（`StacksPage` 新实例重拉列表，卡已消失）。
     - `result.status==='refused'`：显示 Warning InfoBar（`MsgBar` 手动关）消息 `S("StackDetail.RemoveBlockedMsg", name, projects.Count)`（与面板同源；`result.error` 留在结果里给 CLI/API/日志，不上屏）；同时展开头下 `StackDetailRemoveBlockedPanel`（`AutomationStackPanel`，`AutomationId=StackDetailRemoveBlockedPanel`）：文本 `StackDetailRemoveBlockedText`（`StackDetail.RemoveBlockedHint`）+ 每阻止项目一枚 `HyperlinkButton`（`AutomationId=StackDetailRemoveBlockedLink`，Content=note 非空取 note 否则 root，Tag=id；点击 `Services.Window?.NavigateToProject(new ProjectNavState(id))`）。不跳页、不清选择；项目解除关联后回来重进详情即可删。
     - 其它错误：Error InfoBar（服务端短句；本地异常用 `StackDetail.RemoveFailed` 兜底）。进行中禁用删除钮防重入。
  5. **新建向导（`StackWizardDialog` / `StackWizardViewModel`）改落本地栈库**：字段/两步流程不变；`StackWiz.NameHint` 改为「（kebab-case，也是本地栈库目录名）」，预览 `StackWiz.PathPreview` 改为 `…/stacks/{n1}/`；`POST /api/stacks` 服务端改落本地库（D-SM-11），创建成功返回 `name`/`dir`/`check`；`CreatedToast` 不变；新建结果 `source:'local'`、`version:'0.1.0'`（向导不新增作者输入框，作者由服务端从本机 git 用户名自动填/可空——见 Q8）。向导不触碰引擎仓、不写 ownership。E-STK-1/2/3 的服务端短句已走 `t('srv.stackScaffold.*')`（`stack-scaffold.js:113-118`），`StackWizardViewModel` 仍原样显示 `EngineApiException.Message`（中英随服务端语言），无需新增 WinUI 串表键，只把 `StackWizardViewModel.cs:80` 的旧注释（「E-STK-1 是服务端硬编码中文」）一并改掉。
  6. **孵化向导选栈行（F-4）**：`Views/Controls/IncubateWizard.xaml.cs:17-38` 的 `CatalogRowVm` 不再无条件用 `S("AddWiz.BundledStack", title)`（旧 zh「{n1} · 引擎随发」/ en「engine-bundled」对本地栈库/legacy 均错）；改为按 `/api/engine/catalog` 条目的 `origin` 取文案：`origin === 'engine'` → `S("AddWiz.LegacyStack", title)`（新键：`{n1} · 旧版内置` / `{n1} · legacy built-in`），`origin === 'library'`（及缺省）→ `S("AddWiz.BundledStack", title)`（**值改为** `{n1} · 本地栈库` / `{n1} · local stack library`）；`CatalogStack` DTO 可补可选 `location/source/author/version`（`EngineApi.Stacks.cs:49` 现有 `Origin` 字段保留，值域按 F-6 为 `library|engine`）；`IncubateWizardViewModel` 的 Catalog 仍来自 `GET /api/engine/catalog`（本地栈库 + legacy）。冒烟 P5-D7 与白名单/键数同步（D-SM-15/D-SM-17）。
  7. **串表移除**：删除 `StackDetail.NotRegistered`、`Registering`、`RegisterNow`、`Registered`、`RegisterFailed`、`EngineNote`、`PickFile` 七个键（两语言 JSON 与代码引用同步删，避免 R8 死键）；`StackDetail.GuideSub` 改值（D-SM-15）；`AddWiz.BundledStack` 改值 + 新增 `AddWiz.LegacyStack`（F-4）。
- **理由**：栈文件移出引擎根后必须去掉「注册引擎目录才能看文件」的旧链路，新端点让本地栈库与项目目录解耦；只读官方/社区避免「本地改了 → 广场更新覆盖」的必然冲突（要改要么自建要么贡献回栈仓，语义清楚）；删除复用 `ConfirmDialog` 与已有危险色写法，拒绝面板复用 `UsedBy` 跳转模式；孵化向导来源文案按 origin 如实显示，避免去内置后仍把所有栈标成「引擎随发」。
- **备选**：① 允许编辑官方栈并在更新时提示覆盖 —— 本地分叉、用户改动易丢，不选；② 删除放卡片上 —— 卡片是整卡按钮，易误点且与「详情确认」习惯冲突；③ 删除被拒只弹 InfoBar 不列项目 —— 不满足「列出项目并引导」；④ 保留引擎目录注册面板 —— 与本地栈库落点不符且多一步无意义操作。
- **影响面**：`StackDetailPage.xaml(.cs)`、`StackDetailViewModel.cs`、`StackWizardDialog.xaml(.cs)`、`StackWizardViewModel.cs`、`Controls/IncubateWizard.xaml.cs`（CatalogRowVm 来源文案）、`EngineApi.Stacks.cs`、`Strings/{zh-CN,en-US}/Resources.json`、`check-res-keys.mjs`、冒烟 P5 的 C/G/F 段与 P5-D7。

### D-SM-14 缺栈提示与一键安装：检测口径、出现位置、交互与失败态

- **决策**：
  1. **检测口径（不联网）**：`core.listProfiles(root)` 新增 `missingStacks: [{name, why: [...]}]`：扫 `settingsStacks`（`active`）、`mountsStacks`（`active`）、已激活业务的 `profile.depends`（`depends`）、`.profile-mounts.json` mounts 记录 `src` 匹配 `profiles/<name>/`（`mounts`）；凡不在合并清单（项目→本地库→legacy）的名字去重汇总。`GET /api/projects/:id/profiles` 返回它；`GET /api/overview` 行给 `missingStacks: [name]`；`GET /api/stacks` 顶层 `missing` 聚合各注册项目的缺栈（含项目列表，供技术栈页显示）。**缺栈检测不发任何网络请求**，也不自动安装。
  2. **出现位置与交互**：
     - **项目列表卡**（`ProjectListPage`）：`missingStacks` 非空时在卡片芯片行/副行加警示文本 `ProjectCardMissingStacks`（`AutomationId`，文本 `PageList.MissingStacksChip` 代个数），不出现按钮（避免卡片嵌套交互）；点进详情处理。
     - **项目详情页**（`ProjectDetailPage`）：在 `DetailNormal` 项目头下方、分区列之前插入 `DetailMissingStacksPanel`（`AutomationStackPanel`，Warning 样式行，`Visibility` 按 `Vm.MissingStacks.Count>0`）：文本 `DetailMissingStacksText`（`PageDetail.MissingStacks` 代逗号连接的名字）、按钮 `DetailMissingInstallBtn`（`PageDetail.MissingInstallBtn`）、链接 `DetailMissingMarketLink`（`PageDetail.MissingMarketLink`，`NavigateToTag(StacksTag)` 并带 `StacksNavState(Market:true)` 直接落广场段）。点击一键安装：按 `missingStacks` 逐个调 `POST /api/stack-market/install {name}`（首个失败即停并显示服务端短句；成功的保留）；全部成功 → 成功消息条 `PageStacks.InstalledToast`（或服务端 `srv.stacks.installed`）→ `RequestRefresh(ProjectChange.Overview)` + `ActivateSection` 重拉 `/profiles`（新增公开 `ReloadAsync` 或经 `ProjectChange` 新枚举 `StackInstalled` 触发重取，不改既有 `ActivationOff` 语义）；缺栈面板随新数据消失；「先安装，再重新应用激活或同步」的下一步提示由面板文案 `PageDetail.MissingStacks` 承担，安装成功后用户照该提示操作（不新增自动重新激活）。
     - **激活区**（`ActivateSection`）：① **来源文案按 `origin` 映射（F-2）**：`ActivateSection.xaml.cs:176-185` 的 `MutedPart` 从现行 `item.Origin == "engine" ? OriginEngine : OriginLocal` 改为三分支：`project → S("Activate.OriginLocal")`、`library → S("Activate.OriginLibrary")`、`engine → S("Activate.OriginEngine")`（未知/缺省按 `project` 兜底；`ProfileItem.Origin` 来自 `/profiles`，即 `core.listProfiles` 的 `origin`），这样 `Activate.OriginLibrary` 在代码里有唯一引用点、R8 不成死键；② 技术栈组上方加 `ActivateMissingRow`（`AutomationStackPanel`，按 `ProfilesResult.MissingStacks` 非空显示）：文本 `ActivateMissingText`（`Activate.MissingStacks` 代名字）、按钮 `ActivateMissingInstallBtn`（`Activate.MissingInstallBtn`）；点击同上一键安装；成功后调用 `LoadAsync()` 重拉 `/profiles`，新装的栈出现在复选清单（`Attach` 的刷新沿用现有 `SetRow`/`LoadAsync` 路径）。
     - **技术栈页**（`StacksPage` 已安装段）：`GET /api/stacks` 的 `missing` 非空时显示 `StacksMissingPanel`（见 D-SM-12）；每行按钮 `StacksMissingInstallBtn` 一键安装单个缺失名字；成功重拉 `GET /api/stacks`；面板行消失。
     - **广场卡/详情**：未装栈本身就有「安装」按钮（D-SM-12），即「去广场安装」的落点。
  3. **失败态**：404（广场无此名）→ 服务端短句 `技术栈广场里没有这个技术栈：<name>`；502 网络/校验 → `没连上技术栈广场，检查网络后再试` / `下载的内容校验没通过，已丢弃——稍后重试`；`min_engine` 不满足 → `需要引擎 X 或更高版本（当前 Y）`；全部走 InfoBar Error 显示（手动关），按钮恢复可用，不自动重试、不弹模态。若一键安装多个名字中途失败：已装成功的保留，失败名字仍在缺栈列表，其余不继续；消息条说明失败原因。
  4. **CLI/插件侧**：`doctor` D-05/D-08、`check` C-03、`sync` partial 的文案带 `stack install <name>`/技术栈广场引导（D-SM-11 表）；`doctor`/`check`/`sync`/`activate` 不联网；`stack list --json` 输出里也可给 `missing`（可选，来自项目上下文）供 AI 使用。AI 会话流程：读到缺栈报告 → 告知用户缺哪个栈 → 用户确认后 `stack install <name> --json` → 提示 `sync` 或重新激活。
- **理由**：用户定案 5 明确「不自动联网下载 + 提示缺栈 + 一键安装 + 去广场安装」；检测只靠本地清单（零网络成本、离线也能提示）；同一动作在四个界面复用同一 API/文案；安装后刷新总览与 profiles 让用户立刻看到缺失消除。
- **备选**：① 启动时自动联网检查并预装 —— 违背定案；② 只在 `doctor`/命令行提示，客户端不提示 —— WinUI 用户看不到；③ 缺栈时弹模态对话框阻止使用 —— 打扰且现有项目可能只是未激活；④ 一键安装后自动重新激活 —— 会改项目状态、可能被门禁拒绝并产生副作用，不自动做。
- **影响面**：`core.listProfiles`、`server.js`（profiles/overview/stacks 的 missing）、`ProjectListViewModel`/`ProjectListPage`、`ProjectDetailPage.xaml(.cs)`、`ActivateSection.xaml(.cs)`（`MutedPart` origin 映射 + 缺栈行）、`StacksPage`、`EngineApi` DTO（`ProjectOverviewRow.MissingStacks`、`ProfilesResult.MissingStacks`、`StacksList.Missing`）、串表、冒烟 L 段与 SM 段。

### D-SM-15 WinUI 文案逐字稿与 `check-res-keys.mjs` 过关方式

- **决策**：
  1. **新增 62 键 + 改值 7 键（共 69 行；zh-CN / en-US 逐字）**（表内「状态」：新=新增；改=旧键改值；所有英文已按 R4/R14 与泄漏扫描规则核对：**无 CJK/全角标点**（em dash `—`、省略号 `…`、箭头 `←` 沿用既有 en 惯例，`check-res-keys.mjs:94-95` 的 R4 只查 CJK 与 `[\u3000-\u303f\uff01-\uff60]`）、无禁用术语、括号前有空格、em dash 两侧有空格）：

     | 键 | zh-CN | en-US | 状态 |
     |----|-------|-------|------|
     | `PageStacks.Empty` | 本地栈库还没有技术栈——到「技术栈广场」安装，或点右上「+ 新建技术栈」。 | No stacks in your local stack library yet — install some from Stack marketplace, or click "+ New stack" (top right). | 改 |
     | `StackDetail.GuideSub` | rules / skills / profile.yaml 都可以看；自建栈的 .md 文件可以直接编辑 | View any asset file — rules, skills, profile.yaml; .md files in local stacks can be edited in place | 改 |
     | `StackWiz.NameHint` | （kebab-case，也是本地栈库目录名） | (kebab-case; also the directory name in your local stack library) | 改 |
     | `StackWiz.PathPreview` | …/stacks/{n1}/ | …/stacks/{n1}/ | 改 |
     | `AddWiz.BundledStack` | {n1} · 本地栈库 | {n1} · local stack library | 改（旧值 `{n1} · 引擎随发` / `{n1} · engine-bundled`） |
     | `AddWiz.LegacyStack` | {n1} · 旧版内置 | {n1} · legacy built-in | 新 |
     | `AddWiz.CatalogEmpty` | 本地栈库为空或不可读{n1} | The local stack library is empty or unreadable{n1} | 改（旧值「引擎目录为空或不可读{n1}」/「The engine directory is empty or unreadable{n1}」，旧值走冻结快照 `gui.wiz.catalogEmpty`；新值原生独有需进白名单） |
     | `AddWiz.CatalogFailed` | 本地栈库读取失败：{n1} | Failed to read the local stack library: {n1} | 改（旧值「引擎目录读取失败：{n1}」/「Failed to read the engine directory: {n1}」，旧值走快照 `gui.wiz.catalogFailed`） |
     | `PageStacks.TabInstalled` | 已安装 | Installed | 新 |
     | `PageStacks.TabMarket` | 技术栈广场 | Stack marketplace | 新 |
     | `PageStacks.MarketSearchPlaceholder` | 搜索栈名、标题、描述或作者 | Search stack name, title, description, or author | 新 |
     | `PageStacks.MarketLayerAll` | 全部层 | All layers | 新 |
     | `PageStacks.MarketRefresh` | 刷新 | Refresh | 新（zh 命中冻结快照 `gui.dom.refresh`，en 同值 → 走 R6，不列白名单） |
     | `PageStacks.MarketEmpty` | 技术栈广场暂时没有可安装的栈。 | Stack marketplace has no stacks to install right now. | 新 |
     | `PageStacks.MarketNoResults` | 没有匹配的技术栈——换个关键词或清空筛选再试。 | No stacks match — try another keyword or clear the filters. | 新 |
     | `PageStacks.MarketFailed` | 暂时打不开技术栈广场——检查网络后重试。 | Could not open Stack marketplace right now — check your network and try again. | 新 |
     | `PageStacks.MissingTitle` | 未安装的技术栈 | Missing stacks | 新 |
     | `PageStacks.MissingRow` | {n1}（被 {n2} 个项目引用） | {n1} (referenced by {n2} projects) | 新 |
     | `PageStacks.MissingInstallBtn` | 一键安装 | Install | 新 |
     | `PageStacks.VersionChip` | v{n1} | v{n1} | 新 |
     | `PageStacks.AuthorChip` | 作者 {n1} | by {n1} | 新 |
     | `PageStacks.SourceOfficial` | 官方 | Official | 新 |
     | `PageStacks.SourceCommunity` | 社区 | Community | 新 |
     | `PageStacks.SourceLocal` | 本地自建 | Local | 新 |
     | `PageStacks.SourceLegacy` | 旧版内置 | Legacy built-in | 新 |
     | `PageStacks.InstallBtn` | 安装 | Install | 新 |
     | `PageStacks.UpdateBtn` | 更新 | Update | 新 |
     | `PageStacks.Installing` | 安装中… | Installing… | 新 |
     | `PageStacks.Updating` | 更新中… | Updating… | 新 |
     | `PageStacks.InstalledChip` | 已安装 | Installed | 新 |
     | `PageStacks.InstalledToast` | 已安装 {n1} {n2} | Installed {n1} {n2} | 新 |
     | `PageStacks.UpdateToast` | 已更新 {n1} 到 {n2} | Updated {n1} to {n2} | 新 |
     | `PageStacks.UpdateToastInUse` | 已更新 {n1} 到 {n2}；{n3} 个项目在用，到项目里同步后生效 | Updated {n1} to {n2}; used by {n3} projects — run Sync in those projects to apply | 新 |
     | `PageStacks.ActionFailed` | 操作没有成功——稍后重试。 | The action did not finish — try again later. | 新 |
     | `StackDetail.RemoveBtn` | 删除技术栈 | Delete stack | 新 |
     | `StackDetail.RemoveTitle` | 删除技术栈 | Delete stack | 新 |
     | `StackDetail.RemoveConfirmOfficial` | 将从本地栈库删除 {n1}（{n2}）。以后可以在「技术栈广场」重新安装；删除前请确认没有项目还在使用它。 | This removes {n1} ({n2}) from your local stack library. You can reinstall it later from Stack marketplace; make sure no project is still using it. | 新 |
     | `StackDetail.RemoveConfirmLocal` | 将从本地栈库删除自建栈 {n1}。删除后不可恢复，请确认不再需要它。 | This removes your local stack {n1} from the local stack library. It cannot be recovered after deletion. | 新 |
     | `StackDetail.RemoveToast` | 已删除 {n1} | Deleted {n1} | 新 |
     | `StackDetail.RemoveBlockedMsg` | 还不能删除 {n1}：{n2} 个项目还在使用它。先到这些项目的激活区取消勾选本栈（或摘除业务），再回来删除。 | Cannot delete {n1} yet: {n2} projects still use it. Untick this stack in those projects' activation section (or remove the business profile), then try again. | 新 |
     | `StackDetail.RemoveBlockedHint` | 还在使用它的项目： | Projects still using it: | 新 |
     | `StackDetail.RemoveFailed` | 删除没有成功——稍后重试。 | Deletion did not finish — try again later. | 新 |
     | `StackDetail.ReadOnlyHint` | 官方/社区栈本地只读——更新会覆盖本地改动；要改请新建自建栈，或到栈仓库贡献。 | Official and community stacks are read-only locally — updates overwrite local changes. Create a local stack to customize it, or contribute to the stacks repository. | 新 |
     | `Activate.OriginLibrary` | 本地栈库 | Stack library | 新 |
     | `Activate.MissingStacks` | 缺少技术栈：{n1}——先安装再激活 | Missing stacks: {n1} — install them before activating | 新 |
     | `Activate.MissingInstallBtn` | 一键安装 | Install | 新 |
     | `PageDetail.MissingStacks` | 缺少技术栈：{n1}——先安装，再重新应用激活或同步。 | Missing stacks: {n1} — install them first, then re-apply activation or run Sync. | 新 |
     | `PageDetail.MissingInstallBtn` | 一键安装 | Install | 新 |
     | `PageDetail.MissingMarketLink` | 去技术栈广场 | Open Stack marketplace | 新 |
     | `PageList.MissingStacksChip` | 缺技术栈 {n1} | Missing {n1} stacks | 新 |
     | `StackMarket.WindowTitle` | {n1} — 技术栈广场 — {n2} | {n1} — Stack marketplace — {n2} | 新 |
     | `StackMarket.Back` | ← 技术栈广场 | ← Stack marketplace | 新 |
     | `StackMarket.Missing` | 技术栈广场里没有这个技术栈。 | This stack is not in Stack marketplace. | 新 |
     | `StackMarket.BackToList` | 回技术栈广场 | Back to Stack marketplace | 新 |
     | `StackMarket.Author` | 作者 | Author | 新 |
     | `StackMarket.Maintainers` | 维护者 | Maintainers | 新 |
     | `StackMarket.Source` | 栈仓库 | Stack repository | 新 |
     | `StackMarket.OpenRepo` | 打开栈仓库 | Open stack repository | 新 |
     | `StackMarket.Version` | 版本 | Version | 新 |
     | `StackMarket.MinEngine` | 最低引擎版本 | Minimum engine version | 新 |
     | `StackMarket.Description` | 说明 | Description | 新 |
     | `StackMarket.NoDescription` | 暂无说明 | No description | 新 |
     | `StackMarket.FilesTitle` | 文件预览 | File preview | 新 |
     | `StackMarket.InstalledNote` | 已安装 v{n1} | Installed v{n1} | 新 |
     | `StackMarket.Incompatible` | 需要引擎 {n1} 或更高版本（当前 {n2}）——先更新客户端或插件 | Requires engine {n1} or newer (current {n2}) — update the client or plugin first | 新 |
     | `StackMarket.PreviewFailed` | 这个文件没预览成功——稍后重试。 | Could not preview this file — try again later. | 新 |
     | `StackMarket.LoadFailed` | 没读到这个技术栈的详情——稍后重试。 | Could not load this stack's details — try again later. | 新 |
     | `StackMarket.PickFile` | 左侧选择文件查看预览 | Pick a file on the left to preview it | 新 |
     | `StackMarket.GuideTitle` | 选一个文件预览 | Pick a file to preview | 新 |

     **删除 7 键**（两语言 JSON 与代码引用同步删）：`StackDetail.NotRegistered`、`StackDetail.Registering`、`StackDetail.RegisterNow`、`StackDetail.Registered`、`StackDetail.RegisterFailed`、`StackDetail.EngineNote`、`StackDetail.PickFile`。
  2. **`check-res-keys.mjs` 过关方式**：
     - 在 `ZH_NATIVE_ONLY`（`:128-208`）追加 **67 条**：上述 61 条新增原生独有键 + 6 条改值键（`PageStacks.Empty`、`StackDetail.GuideSub`、`StackWiz.NameHint`、`AddWiz.BundledStack`、`AddWiz.CatalogEmpty`、`AddWiz.CatalogFailed`），出处统一写 `engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）`；`StackWiz.PathPreview` 已在白名单（`:163`），只更新出处注释即可。`PageStacks.MarketRefresh` **不加入**白名单（本设计实跑：69 条新/改 zh 值里仅它与冻结快照 `gui.dom.refresh` 同值且 en 同为 `Refresh`，走 R6 通过；加入会触发 `:250-252` 的冗余失败）。`AddWiz.BundledStack`、`AddWiz.CatalogEmpty`、`AddWiz.CatalogFailed` 旧值在快照内（分别对应 `gui.wiz.*` 同名键），新值不在，改值后必须进白名单；`AddWiz.LegacyStack` 新值不在快照，进白名单。
     - `KEY_PREFIX`（`:328`）加 `StackMarket`（新前缀）；`PageStacks/StackDetail/StackWiz/Activate/PageDetail/PageList` 已在表内。
     - R3 占位符：新增带参键的 zh/en `{n1}`/`{n2}`/`{n3}` 集合与顺序一致（本表 21 条带占位符键已由本设计脚本核对 zh/en 一致；实现段存档时复跑）；无 `{{`；无换行后缩进（R10）、无控制字符（R11）。
     - R4/R14：en **无 CJK/全角标点**（保留 em dash/省略号/箭头既有惯例）、无 `Deactivated`/`inactive`/`activation area`/`Reactivate`/大写 `Off`（已用本设计临时脚本核对 62 条新 en 值 0 命中；"activation section" 合法）。
     - R7/R8：每个新键至少一个代码引用点（页面/VM/绑定），删除的 7 键无引用；`StackDetail.RemoveBlockedMsg` 在 `StackDetailPage.xaml.cs` 删除拒绝分支用 `S("StackDetail.RemoveBlockedMsg", name, projects.Count)` 引用（与面板同源）；`StackMarket.WindowTitle` 在 `StackMarketDetailPage.WindowTitle` 覆写里 `S("StackMarket.WindowTitle", _name, S("Shell.WindowTitle"))`；`StackMarket.InstalledNote` 绑到 `StackMarketDetailPage` 的 `StackMarketDetailInstalledNote`、`StackMarket.LoadFailed` 绑到 `StackMarketDetailPage` 失败态主文案（`StackMarketDetailStateText`）；`Activate.OriginLibrary` 在 `ActivateSection.xaml.cs` 的 `MutedPart` 三分支引用（F-2）；`AddWiz.BundledStack` / `AddWiz.LegacyStack` 在 `IncubateWizard.xaml.cs` 的 `CatalogRowVm` 按 `origin` 引用（D-SM-13.6，F-4）；`PageStacks.VersionChip` 等在 VM 里 `S("...")`。原计划的已安装卡更新芯片键（UpdateAvailableChip）已删——已安装段 Q11 不拉广场，无数据来源；广场卡用更新按钮文案即可。
     - R9：新增 C# 注释外的中文只出现在 `ServerHost.Log(...)` 行或带 `// i18n-ignore: 诊断日志`；XAML 注释外零中文/全角。
     - 键数：当前基线 530（实跑）→ 删 7 + 新 62 = **585 键成对**（62 新 + 7 改 = 69 行；68 条 zh 不在快照，其中 `StackWiz.PathPreview` 原已在白名单，故白名单追加 **67 条**；实现段以 `node engine/gui-winui/tools/check-res-keys.mjs` 实跑为准；若微调文案导致撞车必须重跑本脚本并更新白名单）。
     - **v1.4 计数口径不变**：R-1~R-10 修订未改本节表值/键数——仍 69 行（62 新 + 7 改）、68 条不在快照、21 条带占位符、白名单追加 67、585 键成对；`cli.root.notEngineRepo` 只是 `engine/cli/lib/lang/{zh-CN,en}.js` 既有键改值（D-SM-11），不进入 WinUI `Resources.json`、不影响 530/585 与白名单。
  3. **既有串复用**：`PageStacks.Title/NewBtn/EngineVersion/OpenDetail/AssetCounts/EnvChip/UsedBy/NoUsedBy/CheckEngineSettings`、`StackDetail.Back/CopyPath/UsedByLine/NoUsedByHint/FilesTitle/GuideTitle`、`StackWiz.*` 多数、`Shell.BtnRetry`、`Common.*`、`Activate.OriginEngine/OriginLocal`、`StackDetail.NoUsedByHint` 等照旧复用不新建同义键。
- **理由**：全部文案逐字定稿便于实现段照抄与冒烟精确断言；按现有白名单机制处理 R5/R6 不扩规则；严格避开 en 禁用术语与泄漏扫描启发式，减少 P6 en 段返工。
- **备选**：① 把新键先写进 Vue 快照 —— 快照是冻结基线，不应当成新文案垃圾桶；② 放宽 check-res-keys 跳过整批前缀 —— 扩大豁免面掩盖回归；③ 复用旧键把文案硬塞 —— 语义不符（如官方只读、广场搜索）会误导用户。
- **影响面**：`Strings/zh-CN/Resources.json`、`Strings/en-US/Resources.json`、`tools/check-res-keys.mjs`、所有新增/改动的 .xaml/.cs 字符串引用、冒烟 `L()` 期望。

### D-SM-16 打包、发版、CI 与 DR-03 文档同步清单

- **决策**（实现段同一交付完成）：
  1. **`RELEASING.md` 逐处修改**（行号按当前实读）：
     - `:7` 核心原则：`engine-root` 闭包枚举去掉 `profiles/**`（保留 `engine/gui/**`、`engine/cli/lib/**`、`engine/doc-center/**`、`engine-manifest.json`；补明 `engine/cli/package.json` 实际也在发布闭包，见 `EngineGuiWinUI.csproj:80`），并加一句「技术栈内容在独立栈仓 `ai-project-engine-stacks`，改栈内容不需要发引擎或客户端版本；动到引擎仓的栈契约/下载器/UI 才按两条线发版」；同时写明发布闭包不新增 `.claude/**`，`engine-root` 作为项目根由 `engine-manifest.json` 标志（R-1，D-SM-6.2/5）。
     - `:15` 引擎资产条目去掉「`profiles/`（随发技术栈）」；新增「技术栈仓库（独立仓，公开 MIT）：栈内容/元数据/index 由该仓 CI 校验发布，不随本仓 tag 走」说明（可放 §一 新增小节「### 技术栈仓库（独立仓）」）。
     - `:18,24,55,72,85` 闭包枚举全部去 `profiles/**`；`:23` 「技能/规则/手册/随发栈」改「技能/规则/手册」；`:24` 同。
     - §四 A 引擎 checklist 第 7 条（`:75`「核对随发栈登记」）替换为：「7. **技术栈契约变更（改了 `engine/02-profile-spec.md` 的栈字段或下载器时）**：确认 15 个官方栈在栈仓通过 `validate.mjs` 与 `engine-contract`（`ENGINE_REF` 指向新版本 tag）；栈内容更新不需要合并本仓发版。」
     - §五 失败恢复（`:101`「漏写随发栈登记」）替换为：「- **栈广场数据/下载失败**：客户端/CLI 提示重试且不残留半装目录（暂存与备份目录自动清理）；栈仓 `index.json` 与文件不一致时先跑 `node scripts/build-index.mjs` 提交修复，再重试。」
     - §六 安装与升级口径：引擎/插件条目补「插件 payload 不再带技术栈；首次缺栈用 `/stack install <name>` 或客户端技术栈广场安装到本地用户栈库 `%USERPROFILE%/.ai-project-engine/stacks/`」；WinUI 条目补「技术栈页：已安装 / 技术栈广场两段，官方栈按需安装/更新，删除前需解除项目关联」。
  2. **CI/脚本**：`build-winui.yml:102-104` 从必须目录数组去掉 `engine-root/profiles`（只留 `engine-root/engine/doc-center`），并把它加入 `:105-107` 的禁止存在检查（与 `www-dist`/`node_modules` 同列）；`ci.yml` 增加栈契约测试/CLI/GUI 既有步骤不变（无需新增网络依赖）；`deploy-website.yml:19` 去掉 `profiles/*/profile.yaml` 触发路径、加 `website/data/stacks.json`（与 Q13 一起改）；`smoke.ps1:76` 旁加「发布闭包无 `engine-root/profiles`」与「全新用户 `GET /api/stacks` 返回 `stacks:[]`」断言；`smoke-ui.ps1` 加 `-SmOnly` 透传 `--smonly`（反向验证用）。
  3. **DR-03 文档同步清单**（全部在同一交付内改）：

     | 文件 | 改动 |
     |------|------|
     | `README.md` | `:20-25` 架构图把技术栈来源改为「本地用户栈库（广场按需安装）」；`:28-37` 核心特性补技术栈广场/本地栈库/删除；`:65-78` 组成表「技术栈 profiles」行改指向独立栈仓 + 本地栈库路径，删 `:80-98` 15 栈表或改成「官方栈清单见栈仓 README」链接；`:102` 网站说明「随发技术栈」改「技术栈广场/栈仓」 |
     | `README.en.md` | 对应 `:31,36,79,89` 同上（`profiles/` → 独立栈仓 + 本地栈库；15 bundled stacks 文案改） |
     | `engine/README.md` | `:7` 架构图 `技术栈Profile(×N：以 profiles/ 下 type=techstack 为准) ← profiles/` 改「本地用户栈库（技术栈广场按需安装）/ 项目仓业务 Profile」；与根 README 同口径 |
     | `engine/manual/02-concepts.md` | `:21` L2 技术栈「谁维护=引擎仓统一管理」改「独立栈仓（官方/社区）+ 本地用户栈库（按需安装/自建）」；`:22` L3 业务仍项目仓 `profiles/<name>/` |
     | `engine/manual/06-stacks.md` | 整章重写：数据源=独立栈仓+本地栈库（`:3-4`）；生命周期表 `:10-14` 加 search/install/update/remove 与本地库；create 落本地栈库；adopt 进本地栈库；edit 只改本地自建（官方只读）；remove 真删+确认+关联拒绝；删除引擎仓/ownership/forget 归档口径；错误表补 E-STK-8~15 |
     | `engine/manual/04-workbench.md` | `:18` 技术栈全景条改「已安装/技术栈广场」；`:42-45` 技术栈管理节补广场搜索/筛选、安装/更新、删除确认与拒绝、缺栈一键安装；新建向导落本地栈库；已安装详情只读/可编辑规则 |
     | `engine/manual/08-maintenance.md` | `:9` 拓扑表加独立栈仓行、引擎源码仓去「`profiles/` 引擎随发栈」；`:33,43` 硬约定去 `profiles/**`；`:56` pack 规则去掉随发栈登记；`:85-91` FAQ「doctor D-05/D-08/D-12 一起红」改为「缺栈未安装 → 技术栈广场/`stack install` → `sync`」；新增 FAQ「客户端/插件为什么没有预装栈」「本地栈库在哪（`%USERPROFILE%/.ai-project-engine/stacks/`）」；§6 版本与兼容补栈版本/min_engine/本地栈库 |
     | `engine/manual/03-commands.md` | `:22` list 图例 `#引擎随发` 改「`#` 旧版内置（legacy）/ `+` 本地栈库」；`:61-62` §6 `/stack` 速查改新动词；`:99` CLI 表 `stack <list\|search\|install\|update\|remove\|scaffold\|adopt>` |
     | `engine/05-workflow-adapter.md` | `:84` 槽位解析说明「栈资产项目仓优先、缺失回退引擎随发栈」改「项目仓优先、缺失回退本地用户栈库（旧引擎根只读回退）；解析经 core.resolveStackFile」 |
     | `engine/07-profile-command-spec.md` | `:40` list「遍历 profiles/*/profile.yaml」补本地栈库/旧引擎根回退（或注明 list 合并三源）；`:66` sync 源表述「项目仓和引擎根」改「项目仓和本地用户栈库（旧引擎根回退）」、`:67` 常见原因改「栈未安装」 |
     | `engine/03-extension-guide.md` | `:44-61` §4：参考实现改指独立栈仓 `stacks/<name>/`（或本地库）示例；§4.1 归属与纳管重写为独立栈仓 + 本地栈库 + 元数据字段要求 |
     | `engine/02-profile-spec.md` | §2.1 增 `description/author/maintainers/version/tier` 可选字段；§2.3 增 `stack.min_engine`；§6 C-01 注明可选字段格式校验；更新记录追加 v2.7（去随发、本地栈库优先级、元数据字段）；§1 层表 `:22` 与 §1 末尾随发说明 `:37` 改为「项目仓或本地栈库或旧引擎根回退」 |
     | `.claude/commands/stack.md` | 按 D-SM-10 第 4 条重写（命令表、缺栈排障、错误码、create/edit/adopt/remove 语义与确认纪律） |
     | `.claude/commands/profile.md` | `:42` `--stack` 默认「profiles/ 下全部技术栈 profile」改「本地用户栈库（旧引擎根只读回退）+ 项目仓已有 techstack」并提示未安装先 `stack install`；`:40` 创建前置同理 |
     | `.claude/commands/validate.md` | `:22` 栈规则路径 `profiles/{栈}/rules/*.md` 改「激活栈 manifest 的 `stack.validation.rules`（项目仓或本地栈库；挂载后在 `.claude/rules/`）」 |
     | `.claude/commands/feature.md` | `:15` 前置「profiles/ 下 type=techstack」改「项目仓或本地栈库中 type=techstack（已在激活链）」 |
     | `engine/cli/README.md` | `:34` sync 源缺失文案改「项目仓与本地栈库都找不到 → `stack install`」；`:36` 整行 stack 说明改写为新七动词 + 本地栈库/独立栈仓/E-STK-4~15/无 ownership（确定项，不再写「若含」）；`:18` `--root` 锚定说明改为「必须含 `.claude/`、`profiles/` 或 `engine-manifest.json` 之一」（R-1） |
     | `engine/gui/README.md` | 端点表 `:43-56` 目前没有 `/api/stacks*` 与 `/api/engine/catalog` 行——补 `GET/POST /api/stacks`、`GET /api/stacks/:name`、`GET/PUT /api/stacks/:name/file`、`POST /api/stacks/:name/{update,remove}`、`/api/stack-market*`、`/api/engine/catalog`、`/api/projects/:id/profiles` 的 origin `library` 与 missingStacks；补本地栈库路径与市场数据源；`:46,47,58` 的 `validateRoot` 锚定说明同步 `.claude/`、`profiles/` 或 `engine-manifest.json`（R-1） |
     | `engine/gui-winui/README.md` | 工程结构补 `StackMarketDetailPage.xaml(.cs)`、`ViewModels` 更新、`EngineApi.Stacks.cs` 新端点、`IncubateWizard` 选栈行来源文案（本地栈库/旧版内置按 origin）；技术栈页/详情页说明改两段式/广场/删除；部署布局去掉 `profiles/**`；冒烟说明补 P5 改动（含 P5-D7/P5-G4、P5-A2 引擎根作纯引擎态项目 fixture、P5-C4 新芯片序列、库路径逻辑前缀映射）、SM 段、`-SmOnly`、`StackMarketStub` 与 `APE_STACKS_BASE_URL`、隔离 home 播种三夹具栈、L 段 `Muted()` 与旧段期望更新；本地化说明补本批 67 条白名单；构建与发布补「发布闭包不含栈（也不新增 .claude）」 |
     | `engine/cli/lib/codex.js`、`dsh-skill.js`、`.claude/skills`（实读 `codex.js:52`、`dsh-skill.js:61-62` 有「payload/profiles 随发回退」字样） | 按 D-SM-10 第 5 条改文案（其余 grep 到的同义句逐处改） |
     | `website/`（连带，见 Q13） | 默认第二段最小改：`website/content/stacks.md` 是构建生成物、不入库（`website/.gitignore:9`），不要手改入库；`website/scripts/sync-docs.mjs:144-226` 改为读**提交入库的快照** `website/data/stacks.json`（只保留 name/title/description/author/maintainers/version/tier/layers/requires_env），去掉对 `profiles/` 的 `readdirSync`；新增 `website/scripts/update-stacks-data.mjs`：维护者手动运行时从栈仓 `index.json`（可加 `--from <本地 index.json>` 离线路径）生成/更新该快照，构建期不联网；`website/README.md:10-14,49-57` 写明快照来源与刷新命令；`deploy-website.yml:19` 触发路径 `profiles/*/profile.yaml` → `website/data/stacks.json`；本设计轮不动 |
     | `engine/design/` 其它历史文档 | 不改（历史归档，I-6）；`engine/INDEX.md` 主会话维护，本设计不写 |

  4. **`RELEASING.md` 规则边界**：栈仓自身没有版本 tag 与 Release；其 CI 就是质量门；`ENGINE_REF` 在栈仓 workflow 里随引擎兼容目标更新（迁移时 `v1.2612.3`），更新引擎兼容声明属于栈仓 PR（需通过 `engine-contract`），不需要发引擎/客户端版本。
- **理由**：DR-03（`.claude/rules/engine-rules.md:66`）要求同一交付同步文档；DR-01（`.claude/rules/engine-rules.md:64`，发版机制变化同步 RELEASING）要求发版规则同步；去掉 `profiles/**` 闭包与随发栈登记后，发版手册、手册、README、客户端 README 的旧说法会直接误导维护者与用户。
- **备选**：① 只改代码文档后补 —— 违反 DR-03；② RELEASING 另起一份栈仓版一起拷贝 —— 本仓 `RELEASING.md` 只面向引擎/客户端两条线，栈仓规则放栈仓 README/CONTRIBUTING 即可；③ 不动 website 并接受构建红 —— 不可接受（CI main 变红），见风险。
- **影响面**：上表全部文档 + `RELEASING.md` + JSON 串表 + CI 工作流 + 脚本；不影响历史设计归档。

### D-SM-17 验证计划（测试矩阵、冒烟改动、反向验证、本段未验证项）

- **决策**：
  1. **命令与门禁（实现段必须实跑并在实施记录登记）**：

     | # | 命令 | 关注点 |
     |---|------|--------|
     | 1 | `cd engine/cli && node --test` | 全量 CLI 测试（含新 stack-market/store/core 用例与改写的旧用例） |
     | 2 | `cd engine/gui && pnpm test` | 全量 GUI 测试（含新 stack-market/file/remove/missing 用例） |
     | 3 | `node engine/gui-winui/tools/check-res-keys.mjs` | 必须 exit 0；键数 530 → 585 成对；67 条新白名单 + 1 条 R6（`PageStacks.MarketRefresh` 走快照）；R9 无新增硬编码中文；R14 无禁用术语 |
     | 4 | `dotnet restore engine/gui-winui/EngineGuiWinUI.csproj --locked-mode` | 不改 `packages.lock.json` |
     | 5 | `"C:/Program Files/dotnet/dotnet.exe" build engine/gui-winui -c Release` | 0 错误 |
     | 6 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke.ps1` | 发布态隔离冒烟 exit 0；新增「发布闭包无 `engine-root/profiles`」「全新用户 `GET /api/stacks` 空」 |
     | 7 | `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1` | 元素级冒烟全量 exit 0（P5 改写 + 新增 SM 段）；`-SmOnly` 反向验证 |
     | 8 | 栈仓（第二段新建后）：`node scripts/validate.test.mjs`、`node scripts/validate.mjs`、`node scripts/build-index.mjs --check` | 栈仓自校验绿 |

     说明：本设计阶段只实跑了基线 `check-res-keys.mjs`（530 键）/`git status`/新文案 zh 撞车与 en 规则核对脚本；上表 1–8（除基线）在实现段跑，本文件不伪造结果。
  2. **CLI 测试（`engine/cli/test/`）**：
     - **测试隔离（W-3）**：所有会碰本地库/注册表的 CLI 测试（`stack.test.js`、`stack-market.test.js`、`stack-store.test.js`、`cli.test.js` 中调用 stack 的用例）在文件首行先 `require('./isolate-home')`（该模块在 require 时把 `USERPROFILE/HOME` 指到 mkdtemp 并导出目录，**早于** `bin/engine-cli.js`/`stack`/`helper` 的 require，避免 `registry.js:10-11` 在 require 时快照真实用户 home），本地栈库再以 `APE_STACKS_DIR=<同 home 或独立 mkdtemp>` 隔离；测试结束恢复 env。`stack.js` 对 registry 延迟 require，确保 `findAssociations`/`usedByProjects` 调用时读到隔离 home。
     - 新 `stack-market.test.js`：起本地 `node:http` stub（返回 index/文件/错误/延迟/校验和篡改/路径穿越 index/超大 index/隐藏文件）；用上述隔离。覆盖：search 命中/空（含 `minEngineVerdict`）；install 成功（目录逐文件 sha256、installed.json source official/community、退出 0、`--json` 字段含 `location/source`）；install 幂等 already-installed；install 遇本地同名 E-STK-6；`--stack-version` 不存在 → E-STK-10、退出 3、`--json` 输出 `{ok:false,error:{code:'E-STK-10',message:<cli.stack.versionNotFound>}}`；下载 404/超时/500 重试一次后 E-STK-11（`--json` 错误出口同形，退出 2）；校验和不符 E-STK-12 且无残留目录；index 路径穿越/超大文件/隐藏文件 E-STK-12；min_engine 不满足 E-STK-14；引擎版本读不到 → 允许安装并带 `W-STK-MINENGINE` 警告（`cli.stack.minEngineUnknown`）；update named/all（更新、跳过 local、up-to-date、mixed + `results[]`、不降级；legacy 目标 → E-STK-4/`cli.stack.legacyReadOnly` 退出 3）；remove 缺 `--yes` E-STK-15；remove 被项目引用 refused（构造 `--root` 项目 + 隔离 home 的 `projects.json` registry 项目，断言 `projects[]`/`why`、exit 2、目录仍在、`--json` 带 `status:'refused'`）；remove 成功（目录与 installed.json 条目消失、exit 0）；remove legacy 报 E-STK-4/`cli.stack.legacyReadOnly`；forget 弃用别名等同 remove；`stack list/search/install/update/remove/scaffold` 在**非项目 cwd、不带 `--root`** 下可正常运行（不再 `RootError`），带无效 `--root` 只产生 warnings。
     - 新 `stack-store.test.js`（纯函数/夹具）：`libraryRoot()` env 覆盖与非法值 E-STK-9；installed.json 缺失降级 local、损坏 E-STK-8、原子写；锁占用 E-STK-9 与陈旧锁破除；路径包含校验；**崩溃恢复（W-11① + F-7 v1.3 状态机；每例独立临时库预置目录/标记/`installed.json` 后先取锁再调恢复入口，并连跑第二次断言幂等）**至少十例：①「无标记 + 目标缺失 + `old-<name>-*`」→ 备份 rename 回目标、备份消失、`installed.json` 旧条目有效（构造：仅备份 + 旧条目，覆盖「旧目标已 rename、标记未写」）；②「标记 + 目标缺失 + `old-*`」→ 恢复旧目标、删标记、旧条目不变，**第二次恢复不再删目标**（构造：备份 + 标记 hadOld:true/new 指纹，覆盖「标记已写、暂存未换入」）；③「标记 + 目标缺失 + 无 `old-*`」→ 只删标记、目标仍缺、无条目（构造：新装 hadOld:false 标记）；④「标记 + 目标存在且匹配 `new.files` + 无 `old-*` + `installed.json` 无条目」→ 把标记的 `new` 条目写进 `installed.json`（补提交）、删标记、保留目标（新装换入后元数据写前崩溃）；⑤「标记 + 目标存在且匹配 + 无 `old-*` + `installed.json` 已含新条目」→ 保留目标、只删标记、元数据不变（新装元数据写后清标记前崩溃）；⑥「标记 + 目标存在但为旧内容（不匹配 `new.files`）+ 无 `old-*` + 旧条目」→ **保留目标（绝不删）**、删标记、旧条目不变（复核点名的「标记+旧目标+无备份」窗口）；⑦「标记 + 目标存在且匹配 + `old-*` + `installed.json` 旧条目（未提交）」→ 回滚：删新目标、`old-*` 换回目标、删标记、旧条目保持；⑧「标记 + 目标存在且匹配 + `old-*` + `installed.json` 新条目（已提交）」→ 保留新目标、删 `old-*` 与标记、新条目保持；⑨「无标记 + 目标存在 + `old-*`」（含 `installed.json` 无当前条目子例）→ 不删目标、不换回备份，`old-*` 未满 1h 保留、>1h 才清；⑩「>1h 清理时序」→ 预置 >1h 与 <1h 的 `.tmp/*`、`.staging/old-*`：先完成状态机恢复（目标被还原）、再删 >1h 残留、<1h 保留。全部再验证恢复幂等与日志有记录。另在 `stack-market.test.js` 用只读目录/模拟强杀（预置 staging 残留，例如②或⑦的磁盘状态）覆盖 CLI 退出 0 且恢复日志有记录。另补显式错误路径用例（与崩溃恢复分开，D-SM-8.4 / R-10）：新装 step 5 写 `installed.json` 显式失败 → 删除新目标 `T` 与标记 `M`、不补提交、`installed.json` 不变且返回错误；更新 step 5 显式失败 → 删 `T`、`old-*` 还原回 `T`、删 `M`、旧条目保持；step 6 清理显式失败 → 保留已提交的 `T` 与 `installed.json`、只记 warning（用注入写失败/只读模拟）。
     - 改写既有：`stack.test.js`（scaffold/adopt 落本地库、无 ownership 写入、adopt 归档/占用 refused、list 三源 `location/source`、adopt 后用 library 回退激活可 doctor 绿；**同名冲突**：CLI `stack scaffold` 目标目录已存在 → E-STK-1/`srv.stackScaffold.nameTaken`（`stack.js` 无 E-STK-6 预检）、`stack adopt` 库内同名 → E-STK-6/`cli.stack.adoptNameTaken`、`stack install` 遇 `source:'local'` 同名 → E-STK-6/`cli.stack.installNameTaken`，F-3）；`cli.test.js:33-36` 与 `:50-60`（两处都改为向临时本地库播种 techstack fixture 后断言 `origin==='library'`，`.claude/`-only 仓也列出 `library`；`origin==='engine'` 只在 legacy 旧引擎根夹具下断言）；`combo.test.js:112-122`（用本地库 fixture 栈纯栈激活，断言经 `srcRootFor` 挂载与 doctor PASS）；`use.test.js:249-270`（sync 回退源改本地库；保留旧引擎根 legacy 回退用例）；`pack.test.js:50-60`（`payloadRel('profiles/x/')===null`，payload 不含 profiles）；`check.test.js`/`doctor.test.js` 按新文案调整（C-03/D-05 缺栈提示）并新增「库内栈 check PASS / 缺栈 hint」；`engine/cli/test/workflow-templates.test.js`（或新 `pipeline-generic.test.js`）：起本地库 + 模拟项目（`.claude/settings.json` 激活链指向库内栈），运行 `pipeline-generic.dwf.ts` 内嵌 `RESOLVER` 或抽出解析函数，断言 `orchestrator/frontendAgent/specs/apiSpec/rules` 解析到本地库**真实存在**的绝对路径（不是 `null`），并覆盖旧引擎根 legacy 回退（W-1）；`i18n.test.js` 自动覆盖新键 keyset；`engine/cli/test/yaml.test.js`（`:11,:31` 两例不再读仓库 `profiles/`；改为固定夹具 `engine/cli/test/fixtures/yaml/{node-nestjs-mongo,vue3-engine}.yaml` 或 `mkdtemp` 临时 `profile.yaml`，保留流式数组、引号值、键后注释/尾注释、`assets` 数组的解析断言；`:75` 的 `engine/INDEX.md` frontmatter 用例不动）；`cli.test.js:50-60` 补 `validateRoot` 根标志子例（空目录仍 `RootError` 且文案含 `engine-manifest.json`；只放 `engine-manifest.json` 的目录 `validateRoot` 通过、`listProfiles` 不抛且 `profilesDirExists:false`）。
     - 缺栈报告：`listProfiles` 的 `missingStacks`（active/depends/mounts 三类，library 安装后消失）；`doctor` D-05 缺栈 FAIL 带 `stack install` 提示；`sync` partial 带新文案；**F-3 错误码归属**：`stack scaffold` 同名（库内已有同名目录）→ E-STK-1、message `t('srv.stackScaffold.nameTaken')` 且 `--lang en` 下为英文（`stack.js` 无同名预检）；`install` 遇库内 `source:'local'` 同名 → E-STK-6 + `cli.stack.installNameTaken`；`adopt` 库内同名 → E-STK-6 + `cli.stack.adoptNameTaken`；`remove`/`update` 遇 legacy → E-STK-4 + `cli.stack.legacyReadOnly`。
  3. **GUI 测试（`engine/gui/test/`）**：
     - 新 `stack-market.test.js`：沿用 `fakeHome`（在文件顶部重定向）+ 本地 HTTP stub（`APE_STACKS_BASE_URL`）；覆盖 `GET /api/stacks`（空库空数组、`source/location`/作者/版本/`minEngineVerdict` 字段、missing 聚合）、`GET /api/stack-market`（成功/缓存 60s 不重复打 stub/`?refresh=1` 重新打/502 短句；`compatible` 与 `minEngineVerdict` 映射，unknown→`compatible:true`+warn）、`POST /api/stack-market/install`（成功落 fakeHome 库、已装幂等、校验失败 502 无残留、min_engine 400、404 广场无此栈）、`GET /api/stack-market/:name` 与文件预览（stub 返回 md/html、校验和坏 502 `srv.market.badPayload`、仅允许 `.md/.yaml/.json`）、`GET /api/stacks/:name`（library/legacy 源、404、`files` 只收 md/yaml/json）、`GET/PUT /api/stacks/:name/file`（.md 渲染+local 可编辑保存、yaml/json 只读、official 403 短句、路径穿越 400、超限 400、`.txt/.yml` 400）、`POST /api/stacks`（落库、E-STK-1/2/3，E-STK-1 中英短句走 `srv.stackScaffold.nameTaken` 且不再硬编码中文）、`POST /api/stacks/:name/remove`（缺 yes 400、refused 200 + projects[]、成功 200 + 目录消失、legacy 400 `srv.stacks.legacyReadOnly`）、`POST /api/stacks/:name/update`（local 400 `srv.stacks.updateNotManaged`、legacy 400 `srv.stacks.legacyReadOnly`、未装 404 `srv.stacks.notInstalled`、更新成功、用了项目时 usedBy 提示）、`GET /api/projects/:id/profiles`（origin library、missingStacks）、`GET /api/overview`（missingStacks 行）、`GET /api/engine/catalog`（`origin` 值域 `library|engine` + `location` 区分，F-6）与 wizard 白名单（本地库栈可选；未装栈 E-WIZ-4；**空库时同样 400 且文案走 `srv.wizard.stackCheckNoStacks`**，W-6）、`docs` 树边界（库内栈不出现在项目文档树、项目本地栈照旧，I-3）。
     - 改写既有：`improvements.test.js`（顶部 `fakeHome` 下预置 1~2 个栈 fixture 到 `.ai-project-engine/stacks`；`:137-138` catalog 断言改为 fixture 栈名；`:149-156` 向导孵化用 fixture 栈；`:259-275` `/api/stacks` 断言 fixture 栈与 `POST /api/stacks` 重名 E-STK-1）；`gui.test.js:205-208`（origin 允许 `project|library|engine`，fixture 栈 `library` 可选）；**`gui.test.js:44-47`（R-1 回归，v1.5 补）**：坏路径拒绝断言 `bad.data.error.includes('不是引擎仓')` 随 `cli.root.notEngineRepo` 文案改值（zh `--root 不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）：{n1}`）改为断言新文案口径（如含 `不是项目仓或引擎根` 且含 `engine-manifest.json`；`/api/projects` 的 400 响应仍由 `validateRoot` 的 `RootError` 原文透出，`server.js` 不重写该句）；`opensource.test.js:590-600`（模板纯净性扫描名来源改为栈 fixture 名或直接读 `engine/gui-winui/tools/smoke-ui/fixtures/stacks` 目录，避免仍指 `profiles/`）；`docs.test.js` 等不依赖引擎根栈的用例不动。
  4. **WinUI 冒烟（`tools/smoke-ui/Program.cs`）**：
     - **新增本地 `StackMarketStub`**（`System.Net.HttpListener`，在 `Main` 启动壳前起好，同 `UpdateStub` `:383-397` 模式；`StartShell` `:1495-1516` 默认写入 `APE_STACKS_BASE_URL`，同时 `USERPROFILE/HOME` 已隔离）；默认模式 = 空 index（或 404），其余各段不访问真实栈仓；P5/SM 段按需切模式：正常 index + 文件、500、延迟、校验和错、路径穿越、min_engine 过高；记录请求次数与头（断言 UA 含 engine-cli、无 Authorization）。
     - **旧段夹具栈播种（W-2 / F-1 / F-5，关键）**：新发布闭包没有 `engine-root/profiles`，隔离 home 初始为空库，而既有段大量按真随发栈名孵化/激活——逐段依赖：**F2 / I-8 / K 用 `node-nestjs-mongo`**（`:2377,2461,2481`；K 段 `:2714,2741-2749,3055-3066,3080-3082` 依赖该栈 `requires_env: [BACKEND_ROOT]` 未配置 → C-08 WARN 含 `E-07` 并出现修复表单，`core.js:884-898` 空 `requires_env` 会直接 pass）；**S 段用 `vue3-engine`**（`:4651-4654` 四项目孵化、`:5167` 仅栈激活）；**P5-D11/12/14、P5-E、P5-G2 用 `react-vite-web`**（`:7440-7499,7635-7656,7898`）；**P6 用 `vue3-engine`**（`:8773,9054`）；**PM 用 `node-nestjs-mongo`**（`:10229`）。因此 `Main` 在第一次 `StartShell()` 之前调用 `SeedHomeStacks()`，向隔离 home 的 `.ai-project-engine/stacks/` 播种三枚**最小夹具栈**（只服务旧段/复用段）：`node-nestjs-mongo`（layers `[backend]`，**`requires_env: [BACKEND_ROOT]`**——不能写空，否则 K-2/K-3 必红；settings env 不写 `BACKEND_ROOT`，C-08 WARN/E-07 靠它复现；rules/backend-rules.md + skills/stack-specs/SKILL.md 最小资产，C-01/C-02/C-07 通过；doctor 不检查 requires_env 仍 PASS）、`vue3-engine`（layers `[frontend]`，`requires_env: []`，最小 frontend rules + stack-specs）、`react-vite-web`（layers `[frontend]`，`requires_env: []`，文件固定为 `profile.yaml` + `rules/frontend-rules.md` + `skills/frontend-specs/SKILL.md`；`profile.yaml` 带 `description`/`author: xyztony999`/`maintainers: [xyztony999]`/`version: 1.0.0`/`tier: official`，`min_engine` 可省略（视为 compatible）；`installed.json` 条目**钉死 `source:'official'`、`repo:'xyztony999/ai-project-engine-stacks'`、`version:'1.0.0'`、与三文件一致的 `files`（path/size/sha256）**、固定 `installedAt/updatedAt`）；三枚写入 `installed.json`：`react-vite-web` 为 `official`（P5-G2 官方只读的正式夹具），`node-nestjs-mongo` 与 `vue3-engine` 为 `local`（`files` 可写可选）；`/api/profiles` 与 `/api/engine/catalog` 均报 `origin:'library'`（`location:'library'`），契约校验通过且不依赖 test 前段；`StartShell` 重启**回原隔离 home 的段**（P6-B 起、PM、以及不换 home 的语言切换重启）复用同一隔离 home，夹具持久；**P6-A** 用独立 `_homeEn`（`:8463,8531-8539` 每次清空重建）且不使用栈夹具，**UC-13/14** 用 `home13`/`home14`（`:13126-13134,13176-13188`）也不依赖播种夹具。**引擎根作为项目根的夹具（R-1）**：去 `profiles/` 后 `engine-root` 仍靠 `validateRoot` 认 `engine-manifest.json` 标志继续作纯引擎态项目 fixture——全量 F1（`:812-818`，`note=smoke-proj`）、P3 F1 回退（`:3518-3526`，p3only）、P6-B0 `p6-pure`（`:8754-8764`）、M-6 改绑 `engine-root-2` 副本（`:3286-3293`）与 P5-A2（`:6606-6626`，见下）的 `POST/PATCH /api/projects {root: engine-root}` 均 200，`OverviewRowByNote("smoke-proj"/"p6-pure")` 与 `_f1Id` 锚点保持；`_f1Id` 来源固定为：全量=F1（`:812-818`）、p3only=P3 F1 回退（`:3518-3526`）、p5only=P5-A2（`:6606-6626`），`p6-pure` 用 `_p6PureId`。
     - **P5 夹具/路径改写**：P5 段在隔离 home 的本地栈库通过 API/文件写入构造（`POST /api/stacks` 建 `p5-smoke-broken`/`p5-smoke-links`/`p5-smoke-vanish`/`p5-smoke-std`）；**`p5-smoke-std` 内容规格（F-5 / R-7）**：`POST /api/stacks` 建出的默认骨架只有 `profile.yaml`、`rules/backend-rules.md`、`skills/stack-specs/SKILL.md`（`stack-scaffold.js:129-131`，不生成 `backend-01-architecture.md`）；驱动必须自建第三个文件 `skills/stack-specs/backend-01-architecture.md`（含一级标题 `# …`，经 `PUT /api/stacks/p5-smoke-std/file` 或直接写 `<stacks>\p5-smoke-std\skills\stack-specs\backend-01-architecture.md`），并把 `[backend-01-architecture.md](backend-01-architecture.md)` 相对链接写入/追加到 `SKILL.md` 正文（经同一端点 GET raw + PUT 或直接写盘）；三个文件都要有可渲染的一级标题（`# …`），默认 `stack-scaffold.js:72-90` 的 `skillTemplate()` 没有该链接——创建后补齐文件与链接（P5-C7/C13 的 `Program.cs:6893,7217-7235` 依赖标题与可点链接；`FirstStack()` 的三文件条件因此命中 `p5-smoke-std`，P5-C7~C15 的 `firstName` 为 `p5-smoke-std`，驱动仍以 API 回读的 `firstName` 为准）。**库路径与 P5-A2（R-2 / R-5 / R-6）**：统一 `_stacksDir = Path.Combine(_home!, ".ai-project-engine", "stacks")`（`_home` 为隔离 home 字段）；`SafeProfiles()`（`:6133-6136`）改列 `_stacksDir` 下**仅非 `.` 开头且含 `profile.yaml`** 的目录（`.tmp/`、`.staging/` 与文件 `.lock`/`installed.json` 不计入；`.tmp`/`.staging` 由 stack-store 首次写操作创建，P5-A3 基线/收尾 `added.All(StartsWith("p5-smoke-"))` 才不会误红）；`P5FirstHeading` 等所有磁盘读取改经 `P5LibraryPath(logicalRel)`：逻辑路径形如 `profiles/<name>/<rel>`（`GET /api/stacks/:name` 的 `files` 仍返回逻辑前缀，D-SM-11.2），**剥掉 `profiles/` 前缀**后再拼 `_stacksDir`（即 `profiles/p5-smoke-std/rules/backend-rules.md` → `<stacks>\p5-smoke-std\rules\backend-rules.md`），不可把逻辑前缀直接拼到库目录下；P5-A3 基线与收尾、P5-F6 磁盘路径、P5-G1 删除目录（`_stacksDir\p5-smoke-vanish`）、P5-C7/C13/C14 标题读取和 P5 夹具删/追加文件（`:6636-6642,6893,7219-7220,7239,7777,7871-7872`）全部按此映射；不再写/读 `engine-root/profiles`。**`P5-A2` 保留引擎根注册（R-2）**：按 root 找 `smoke-proj`，全量跑由 F1 已注册则复用，`p5only` 用 `POST /api/projects {root: _engineRootDir, note: "smoke-proj"}` 补注册（R-1 后 200）；从 overview 行赋 `_f1Id`/`_f1Root` 并登记 `Roots[_f1Id]`，断言注册成功、`_f1Id` 非空、`GET /api/stacks` 200、`engine.stacksDir` = `_stacksDir`（失败 abort 条件同步改为这三项），**不再断言 `engine.projectId` 非空**（旧字段保留可空，D-SM-11.2；`_p5EngProjId` 不再用于文件读写）；`p5only` 因 `_f1Id` 有值，`GoAddPage()`（`:6481-6489`）的 `ListReady()`（`:2127`）能找到卡片，P5-D1 及后续保持绿；`P5-D7`（`:7368-7384`）逐行期望改为按 catalog 条目 `origin` 取 `AddWiz.BundledStack`（`origin:'library'`，新值=本地栈库）或 `AddWiz.LegacyStack`（`origin:'engine'`，旧版内置），不再统一断言旧「引擎随发」串；`P5-F` 预览期望 `…/stacks/p5-smoke-stack/`、F6 磁盘路径改 `<isoHome>/.ai-project-engine/stacks/p5-smoke-stack/profile.yaml`；`P5-G1` 删本地库目录（`<isoHome>\.ai-project-engine\stacks\p5-smoke-vanish`）；**`P5-G2`（官方只读，替换旧未注册段）**：用 `SeedHomeStacks()` 播种的 `react-vite-web`（`installed.json` `source:'official'`）——先 `GET /api/stacks/react-vite-web` 断言 `source:'official'`/`location:'library'`/`editable:false` → 进详情断言 `StackDetailReadOnlyHint` 文本 = `StackDetail.ReadOnlyHint`、`StackDetailRemoveBtn` 在档（官方可删但只读）→ 点树里 `rules/frontend-rules.md`（或 `skills/frontend-specs/SKILL.md`）断言无 `StackDetailFileEditBtn` → 直接 `PUT /api/stacks/react-vite-web/file`（合法 .md 路径）返回 403 且磁盘文件字节不变；**`P5-G3`（本地自建可编辑，替换旧注册段）**：进 `p5-smoke-std`（`POST /api/stacks` 建，`source:'local'`）断言 `StackDetailReadOnlyHint` 不在档、点 `rules/backend-rules.md` 后 `StackDetailFileEditBtn` 在档、`GET /api/stacks/p5-smoke-std` 的 `editable:true`（具体编辑/保存/取消仍由 P5-C7~C12 覆盖）；**`P5-G4` 空态（F-5，不改 `settings.engineRoot`、不建 `_emptyEngine`）**：进程内 `USERPROFILE/HOME` 在子壳启动时已固定（`Program.cs:1510-1516`），不能换 home；步骤固定为：① `lib = <isoHome>\.ai-project-engine\stacks`、`bak = <isoHome>\.ai-project-engine\stacks.bak-p5g4`（先确保 `bak` 不存在）→ `Directory.Move(lib, bak)` → `Directory.CreateDirectory(lib)`（空目录、无 `installed.json`）；② `GET /api/stacks` 断言 200 且 `stacks:[]`、`engine.stacksDir` = `lib`；刷新技术栈页断言 `StacksStateText = PageStacks.Empty`、`StacksGrid` 不在档、`StacksNewBtn` 在档；③ `Directory.Delete(lib, true)` → `Directory.Move(bak, lib)` → 刷新断言 `GET /api/stacks` 200 且含 `react-vite-web`/`vue3-engine`/`node-nestjs-mongo` 三夹具、`StacksGrid`/`StacksCard` 回屏、`stacks.bak-p5g4` 不存在；②③ 用 `try/finally` 保证异常也还原备份（保住 P6 `:8773,9054` 与 PM `:10229` 复用的三夹具栈）；**`P5-G5` 引擎不可用（自建坏引擎根，四步语义保留）**：① 在 G5 内自建 `_emptyEngine`（删旧目录 → 建 `engine\cli` → 从 `_engineRootDir` 复制 `engine-manifest.json`、`engine\cli\package.json`、`engine\cli\lib`，无 `profiles`）→ `PUT settings {engineRoot: _emptyEngine}` 断言 200 且 `effectiveRoot` = `_emptyEngine`；② 删 `_emptyEngine\engine\cli\package.json`；③ `PUT settings {theme: 当前值}`（不带 engineRoot，触发服务端丢缓存重载）断言 200；④ 直连 `GET /api/stacks` 断言状态 ≠ 200（503）并记下 `error` 作副文本期望；UI 切走再切回技术栈页断言 `StacksStateText = PageList.EngineDown`、`StacksStateSubText = 该 error`、`StacksSettingsLink = PageStacks.CheckEngineSettings`、点链接 `SettingsEngineBox` 上屏、`StacksStateText` 消失；若直连返回 200 则 abort P5-G6（原四步断言保留并补 `engineRoot` PUT/`effectiveRoot` 与自建坏根前置）；**`P5-G6`** 沿用同一失败态（向导第 2 步 `AddWizCatalogEmptyText` = `AddWiz.CatalogEmpty` 代「：+ `AddWiz.CatalogFailed` 代直连目录端点 error」；文案已按去内置改为「本地栈库…」，驱动仍用 resw `L(...)` 自算，不硬编码）；**`P5-G7` 还原**：`PUT settings {engineRoot: null}` 断言 200、`GET /api/stacks` 200、`effectiveRoot` 回到本次发布 `_engineRootDir`；补断言 `GET /api/stacks` 仍含三夹具与库内保留的 `p5-smoke-*`（除 G1 已删的 `p5-smoke-vanish`）、`engine.stacksDir` = `<isoHome>\.ai-project-engine\stacks`（证明 G4/G5 未损本地库）、刷新技术栈页 `StacksGrid` 回屏；最后尽力删除 `_emptyEngine`（不影响结果），确认无 `stacks.bak-p5g4` 残留。**`P5-C4` 芯片精确序列（R-3）**：`Program.cs:6827-6848` 的 `expect` 按 D-SM-12.2/13.1 的 `StackCardVm.BuildChips` 顺序从回读摘要自算：`layers`（按回读顺序）→ `L("PageStacks.EnvChip", requiresEnv.Count)` → `L("PageStacks.AssetCounts", rules, skills, agents)` → 若 `author` 非空则 `L("PageStacks.AuthorChip", author)` → `L("PageStacks.VersionChip", version)` → 来源芯片（`source`: official→`PageStacks.SourceOfficial`、community→`PageStacks.SourceCommunity`、local→`PageStacks.SourceLocal`、legacy→`PageStacks.SourceLegacy`）。`p5-smoke-std` 固定为：layers `[backend]` → `env 0` → `规则 1 · 技能 1 · 代理 0`（zh，按回读 `assets`）→ 作者芯片（`profile.author`/API `author` 非空才出现；来自本机 `git config user.name`，`installed.json` 无 author 字段，为空则跳过）→ `v0.1.0` → `本地自建`。驱动按 `GET /api/stacks/p5-smoke-std` 回读字段自算，不写死 author；P5-B6（`:6734-6756`）是子集检查（卡内文本含期望即过），新增芯片只增不减，可保持不动（新芯片覆盖由 SM-01 与 C4 负责）。**`P5-C7~C15` 文件查看/编辑**走 `/api/stacks/:name/file`（不再用 `engineProjectId`/`_p5EngProjId` + docs 端点；`P5-C7` 夹具前置检查去掉 `_p5EngProjId.Length == 0`，只要求 `firstName`/`rulesFull` 非空），C11 改为「profile.yaml 原文只读显示、无编辑钮」，C15 期望消息里的 `profiles/p5-smoke-links/profile.yaml` 仍为逻辑路径（链接返回值，不改成磁盘路径）；**`P5-D11/12` 栈名钉死为 `react-vite-web`**（`SeedHomeStacks()` 播种的 official 夹具）：D11 预览 combo/创建成功消息、D12 `mounts stacks=[react-vite-web]` 与 doctor PASS、D14 重名直接请求体均按 `react-vite-web`；`p5-smoke-std` 专供 P5-C7~C15 本地自建编辑/链接与 P5-G3 本地可编辑，不再用于 D 段，消除二选一。
     - **旧段 UI 期望改写（F-2 / F-4）**：`Program.cs:3099-3101` 的 `Muted()` 改为按 `origin` 映射：`engine→L("Activate.OriginEngine")`、`library→L("Activate.OriginLibrary")`、其它→`L("Activate.OriginLocal")`；L-1（`:2960-3000`）会列出播种后的 `origin:'library'` 栈，逐行期望随之使用 `Muted()`（含「本地栈库」字面）；P6 en 段若复用 `Muted()` 同步（不硬编码旧两值）；`IncubateWizard` 选栈行（`IncubateWizard.xaml.cs:21,30`）按 `origin` 取：`library`（及缺省）→`AddWiz.BundledStack`、`engine`→`AddWiz.LegacyStack`（`origin:'engine'` 是 legacy 的投影，不是枚举字面 `'legacy'`，D-SM-13.6 / §2.1），P5-D7 按同一键自行算期望（见上）。
     - **新增 SM 段（第 10 期，行表 `SMRows`）**，`--smonly`：SM-01 两分段按钮/默认已安装/已安装卡作者-版本-来源芯片 = 回读；SM-02 广场列表（stub 4 条：已装最新、已装旧版、未装、minEngine 过高）字段与搜索/层筛选/空结果/刷新钮；SM-03 广场安装（stub 收到 index+文件请求、UA/无 Authorization、本地库目录与 sha256、installed.json、按钮变已安装、toast）；SM-04 更新（旧→新、toast/`UpdateToastInUse`、磁盘替换、旧文件不残留）；SM-05 广场失败态（stub 500 → `StacksMarketStateText=PageStacks.MarketFailed` + 重试恢复；已安装段仍可用）；SM-06 广场详情（进入/窗口标题=`StackMarket.WindowTitle`/元信息/仓库链接/文件预览/返回落广场段）；SM-07 广场详情安装与 minEngine 禁用提示（`StackMarket.Incompatible`）；SM-08 已安装详情（作者/来源芯片、local 可编辑保存、profile.yaml 原文只读、official 只读提示 + 无编辑钮）；SM-09 删除本地自建栈（确认框文案/取消不删/确认后回列表 toast、目录与 installed.json 消失）；SM-10 删除官方栈 + 广场重装；SM-11 删除被引用拒绝（造项目激活 fixture 栈 → 拒绝结构、InfoBar=`StackDetail.RemoveBlockedMsg`、`StackDetailRemoveBlockedPanel` 与链接、点链接跳项目详情、目录仍在；解除后删成功）；SM-12 缺栈提示（预置项目 ACTIVE_STACKS 含 stub 未装栈：列表卡 `ProjectCardMissingStacks`、详情 `DetailMissingStacksPanel`、激活区 `ActivateMissingRow`、栈页 `StacksMissingPanel` 逐一亮起；点一键安装 → 面板消失、profiles 含新栈）；SM-13 一键安装失败（stub 404/500 → InfoBar 短句、按钮恢复、无半装目录）；SM-14 已安装段离线不受广场失败影响；SM-15 en 通道（切 en 后两分段/广场卡/详情/删除确认/缺栈提示逐字 = en 串表，`ScanLeaksPage`/`ScanOutOfBoundsPage` 0，切回中文）；SM-16 收尾（停 stub、按 PID 清理、恢复设置、验证 D:\Project 无 p5-smoke-* 等泄漏）。行表与头注同步写入 `Program.cs` 顶部断言面。
     - **反向验证计划（README 冒烟边界要求）**：
       - ①a **全量跑**：用改动前（旧发布目录）跑新驱动全量——既有 A–N/P3–P6/PM/OS/UC/PF 段在旧发布自带的 `engine-root/profiles` 下仍绿（旧发布不读隔离 home 库，`SeedHomeStacks()` 只对新发布生效；若旧发布因新驱动路径改写失配，按实际红行登记修复驱动兼容，不伪造）；P5 改写行（新端点/AutomationId）与 SM 全部行红（旧发布没有 `/api/stack-market*`、新栈文件端点、两分段/广场页/删除面板），形成「新行测到新行为」的对照。
       - ①b **旧发布 + `--smonly`**：只跑 SM 段（不跑既有段）；旧发布缺新页面/端点 → SM-01…SM-15 全部红、退出非 0；SM-16 收尾仍执行；不把「既有段仍绿」写进这一条的预期（`--smonly` 不跑既有段）。
       - ② 临时去掉 `APE_STACKS_BASE_URL` 注入 → SM-02/03/04/06/07 打真实网络/失败红。
       - ③ 临时去掉删除关联校验 → SM-11 红（GUI/CLI 对应用例红）。
       - ④ 临时允许 official 编辑 → SM-08 红（P5-G2 的只读断言也应红）。
       - ⑤ 临时不写 `installed.json` 或不做校验和 → CLI/GUI 安装用例红、SM-03 检查磁盘/元数据断言红。
       - ⑥ 临时把缺栈检测关掉 → SM-12 红。
       - ⑦ 临时把新串放进 XAML/代码硬编码或漏加白名单 → `check-res-keys` R5/R7/R8/R9 红。
       - ⑧ 临时把发布闭包加回 profiles → `smoke.ps1`/`build-winui` 断言红。
       - ⑨ 临时把 `SeedHomeStacks()` 去掉（新发布）→ F2/K/S/P6/PM 与 P5-D/E 段因缺夹具栈红（验证 W-2 播种确实被覆盖）；⑨ 只覆盖播种的栈夹具，引擎根项目 fixture 由 ⑩ 单独覆盖。
       - ⑩ 临时去掉 `validateRoot` 的 `engine-manifest.json` 分支（新发布）→ F1（`:818`）/P3 回退（`:3522`）/P6-B0（`:8757`）/P5-A2（`:6611`）的 `POST /api/projects {root: engine-root}` 均 400，F 段/P3/P6/P5 级联红（验证 R-1 闭环）。
       - ⑪ 临时删掉 P5-A2 的引擎根注册后只跑 `--p5only` → `_f1Id` 为空，`GoAddPage()` 的 `ListReady()` 等不到卡片，P5-D1 abort（验证 R-2 `_f1Id` 锚点覆盖）。
       - ⑫ 临时把 P5-C4 的芯片期望保留为旧的「layers + env + assets」或去掉作者/版本/来源芯片 → P5-C4 精确序列失败、SM-01 卡片芯片断言失败（验证 R-3 新 UI 芯片覆盖）。
  5. **迁移验证**（第二段实施记录登记）：引擎仓 `profiles/` 不存在；`git grep -n "profiles/" engine-manifest.json` 只剩 `ownership.project`；`pack --target payload` 无 `profiles/`；`dotnet publish` 的 `engine-root/` 无 `profiles/` 目录；栈仓 `index.json` 15 栈 96 文件、无 `.gitkeep`/`.mimosa`；15 栈在栈仓 `validate.mjs` + `engine-contract` 绿；本地 stub 安装官方栈后项目激活、`doctor` 与工作流模式槽位解析（`pipeline-generic.dwf.ts`）绿；真实网络手动验收（可选，非 CI）。
  6. **本段（设计阶段）未验证项**：未跑 `node --test`（cli/gui）、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、`validate.mjs`（仓尚未建）、未做任何迁移或代码改动；这些都在第二段执行并在实施记录登记。基线只读实跑：`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`（exit 0）；`git status --short` → 仅 `M engine/INDEX.md` + 设计目录；69 条新/改中文值撞车脚本 → 68 条不在快照、1 条 `PageStacks.MarketRefresh` 命中 `gui.dom.refresh` 且 en 同值；69 条 en 值 R4/R14/em dash 核对 → 0 命中。
- **理由**：所有断言按真实文件/行号与现有测试模式设计，离线可重复；stub、`APE_STACKS_DIR`/`fakeHome` 与 `isolate-home.js` 保证测试不污染用户库/注册表或打真实 GitHub；`SeedHomeStacks()` 让旧段在无 `engine-root/profiles` 的新发布上仍成立；迁移校验把「不再内置」变成可复查的硬断言。
- **备选**：① 只跑全量测试不新增场景 —— 覆盖不到广场/删除/缺栈/校验和；② 用真实栈仓做 CI 测试 —— 依赖外网与仓库公开状态，不稳定（只在第二段做一次手动验收）；③ 在 `smoke.ps1` 做 UI 断言 —— 它没有 UIA，UI 归 `smoke-ui`。
- **影响面**：`engine/cli/test/**`、`engine/gui/test/**`、`tools/smoke-ui/Program.cs`、`tools/smoke-ui.ps1`、`tools/smoke.ps1`、`.github/workflows/*`；第二段实施记录。

### D-SM-18 风险、边界与不做的事

- **决策**：风险与应对、边界、不做清单见 §5；本决策把它们作为实现/验收的共同依据，实现段不得擅自扩面（例如自动下载、自动迁移、token、website 以外的扩写、改 Vue 历史快照）。
- **理由**：把易踩点（website 连带、旧测试夹具、路由冲突、只读/编辑边界、匿名网络、锁与残留）提前写明，减少返工与「看起来完成」的假象。
- **备选**：不列风险，留到实现段发现 —— 已在 §0.4/§0.5 发现多项硬耦合，不列会被当成设计遗漏。
- **影响面**：只影响本设计文档与验收口径，不改运行逻辑。

## 2. 枚举池、状态机与错误码

### 2.1 枚举

| 枚举/字段 | 取值 | 含义 / 对应文案 | 出处 |
|-----------|------|-----------------|------|
| `location`（core 清单条目 / 列表 / API） | `project` \| `library` \| `legacy` | 物理/逻辑落点：项目仓 `profiles/<name>` / 本地用户栈库 `<stacks>/<name>` / 旧引擎根 `profiles/<name>`（只读回退）。CLI `stack list`、`stack list --json`、`/api/stacks`、`/api/stacks/:name`、`/api/engine/catalog` 全库统一输出本字段；不再有 `kind` 或 `bundled` 字段 | D-SM-6/D-SM-7/D-SM-10 |
| `source`（列表/库/API） | `official` | 来自栈仓且 `tier=official` → `PageStacks.SourceOfficial` | D-SM-3/D-SM-7 |
| `source` | `community` | 来自栈仓且 `tier=community` → `PageStacks.SourceCommunity` | 同上 |
| `source` | `local` | 用户自建或 adopt 进本地库/项目本地 techstack → `PageStacks.SourceLocal`（项目本地栈的 `location='project'`、`source='local'`，两者靠 `location` 区分） | 同上 |
| `source` | `legacy` | 旧引擎根回退（只读，不在本地库；`location='legacy'`）→ `PageStacks.SourceLegacy` | D-SM-6 |
| `origin`（`listProfiles`/`/profiles` 与 `/api/engine/catalog` 共用） | `project` \| `library` \| `engine` | 兼容旧客户端的投影：`location=project→project`、`location=library→library`、`location=legacy→engine`；`/api/engine/catalog` 与 `/profiles` 同用这一值域（legacy 一律投影 `engine`，另出 `location:'library'|'legacy'` 区分，F-6）；UI 文案 `Activate.OriginLocal`/`OriginLibrary`/`OriginEngine`（`core.js:586`、`ActivateSection.xaml.cs:176-185` MutedPart 三分支） | D-SM-6/D-SM-11/D-SM-14 |
| `tier`（栈仓 profile） | `official` \| `community` | 官方/社区；index 派生 | D-SM-3 |
| `minEngineVerdict` | `compatible` \| `incompatible` \| `unknown` | 当前引擎版本 ≥ `min_engine` / < / 引擎版本或 `min_engine` 读不到（未声明 `min_engine` 视为 `compatible`） | D-SM-4 |
| API `compatible`（布尔） | `true` \| `false` | `compatible = (minEngineVerdict !== 'incompatible')`：只有 `incompatible` 为 `false`；`unknown` 时 `compatible:true` 且条目/响应带 `minEngineWarning:true`（不阻塞安装，CLI 结果带 `warnings:[{code:'W-STK-MINENGINE', message: cli.stack.minEngineUnknown}]`） | D-SM-4/D-SM-8/D-SM-12 |
| install 结果 `status` | `installed` \| `updated` \| `already-installed` | 新装 / 更新 / 已装无需动 | D-SM-8 |
| update 结果 `status` | `updated` \| `up-to-date` \| `mixed` | 已更新 / 已最新 / 混合（部分更新部分跳过或已最新，附 `results[]`；CLI 全量 update 用） | D-SM-8 |
| remove 结果 `status` | `removed` \| `refused` | 真删成功 / 关联拒绝（`code:'E-STK-13'`） | D-SM-9 |
| 关联 `why` | `active` \| `depends` \| `mounts` | 激活链直选 / 已激活业务 depends / mounts 记录引用 | D-SM-9 |
| 警告 `why` | `local-shadow` \| `unreadable` | 项目本地同名栈遮蔽 / 项目不可读 | D-SM-9 |
| 缺失 `why` | `active` \| `depends` \| `mounts` | 缺栈来源分类（`missingStacks`） | D-SM-14 |
| 删除确认按钮（GUI） | `StackDetail.RemoveBtn` | 确认对话框主按钮（红色前景，ConfirmDialog 固定样式） | D-SM-9/D-SM-13 |

### 2.2 状态机

| 流程 | 状态与流转 | 触发 |
|------|-----------|------|
| 广场卡片/详情操作按钮 | `未装(Install)` → `安装中(Installing, 禁用)` → `已安装(Installed, 禁用)` 或 `失败(Install, 可重试)`；`已装旧版(Update)` → `更新中(Updating, 禁用)` → `已安装(Installed)` 或 `失败(Update, 可重试)`；`incompatible` → 禁用 + `StackMarket.Incompatible` 提示 | 初始状态由 `GET /api/stack-market` 的 `installed/installedVersion/updateAvailable/compatible` 决定（`versionCompare` 三段数值比较） |
| 删除流程 | `可删(RemoveBtn)` → 确认框 →（取消→不动）→ `执行中(禁用)` → `removed`（回列表+toast）｜ `refused`（Warning InfoBar + BlockedPanel，留在详情）｜ `错误`（Error InfoBar，留在详情） | 点击确认 / 取消 / Esc |
| 缺栈提示 | `missingStacks 非空`（列表卡 chip、详情面板、激活区行、栈页面板）→ 点安装 → `安装中` → 成功：`刷新总览/profiles/栈清单` → 缺栈项消失；失败：InfoBar 短句、按钮恢复 | 页面加载/刷新；安装完成；项目解除关联 |
| 激活区 | 既有 `ProfilesResult` 加载/失败/已加载三态不变；已加载时若 `missingStacks` 非空在技术栈组上方显示 `ActivateMissingRow`；安装成功后重取 `/profiles` 重建勾选清单 | `LoadAsync` / `SetRow` |
| CLI stack 命令 | 解析参数（不要求项目根）→ 读锁/校验环境 → 调 lib → 输出 `--json`（错误也输出 `{ok:false,error:{code,message}}`）或文本 → 退出码 0/2/3（见 D-SM-10） | 命令调用 |

### 2.3 E-STK 错误码关系（旧 → 新）

| 码 | 旧含义（`stack-mgmt/00-decisions.md:22`） | 新含义 | CLI 退出 | API 状态 |
|----|------------------------------------------|--------|----------|---------|
| E-STK-1 | 骨架目标已存在（`stack-scaffold.js:117`，硬编码中文） | 仅 scaffold：本地栈库已有同名栈（`scaffoldStack` 抛；改走 `t('srv.stackScaffold.nameTaken')`，中英随语言；GUI/CLI scaffold 共用） | 3 | 400 |
| E-STK-2 | 栈名非法 | 不变（`normalizeRequest`） | 3 | 400 |
| E-STK-3 | layers/env 非法 | 不变 | 3 | 400 |
| E-STK-4 | 名字非法 / 非 techstack / adopt 源不存在 | 不变；新增：`update` 对 `source:'local'`（`cli.stack.notManaged`）或 `source:'legacy'`（`cli.stack.legacyReadOnly`）、`remove` 对 `source:'legacy'`（`cli.stack.legacyReadOnly`，见 D-SM-9.2） | 3 | 400（`srv.stacks.updateNotManaged`/`srv.stacks.legacyReadOnly`） |
| E-STK-5 | 引擎根未定位 / adopt 引擎仓自身 | 保留「引擎根未定位」（读引擎版本做兼容判断时记 warn，不阻断常用操作）；旧「adopt 自身」分支删除 | 3 | 400 |
| E-STK-6 | 引擎仓同名冲突 | 本地栈库同名**写入覆盖冲突**，不含 scaffold：`install` 遇 `source:'local'` 同名栈（`srv.stacks.installNameTaken`/`cli.stack.installNameTaken`）、`adopt` 库内同名（`cli.stack.adoptNameTaken`） | 3 | 400 |
| E-STK-7 | forget 目标不存在 | 本地栈库没有该栈（update/remove） | 3 | remove 404 `srv.stacks.notFound`；update 404 `srv.stacks.notInstalled` |
| E-STK-8 | 引擎清单缺 ownership.engine | 改为：本地栈库元数据 `installed.json` 损坏/不可写 | 3 | 400/500 |
| E-STK-9 | — | 本地栈库路径/锁/写权限不可用（含 `APE_STACKS_DIR` 非法、操作进行中） | 3 | 400/500 |
| E-STK-10 | — | 广场（index）没有该栈，或 `--stack-version` 指定版本不是 index 当前版本 | 3 | 404 `srv.market.notFound` |
| E-STK-11 | — | 下载失败（网络/超时/HTTP 非 2xx） | 2 | 502 |
| E-STK-12 | — | 内容校验失败（index schema/路径/大小/隐藏文件/sha256） | 2 | 502 |
| E-STK-13 | — | 被项目引用，拒绝删除（`status:'refused'`） | 2 | 200 `result` |
| E-STK-14 | — | `min_engine` 不满足 | 2 | 400 |
| E-STK-15 | — | 删除缺确认（`--yes` / `yes:true`） | 3 | 400 |

注：CLI 退出码统一按 D-SM-10 第 3 条：`E-STK-11/12/13/14` → 2，其余 E-STK（2/3/4/5/6/7/8/9/10/15 及 E-STK-1）→ 3；API 层 remove 找不到栈 404 `srv.stacks.notFound`、update 找不到已安装栈 404 `srv.stacks.notInstalled`、其余参数/契约类 400。实现段以本表与 D-SM-10 第 3 条为准，测试按此断言。

## 3. 交互与 API 规格

### 3.1 本机服务端点总表（`server.js` ROUTES）

| 方法 | 路径 | 请求 | 成功 200 | 错误 |
|------|------|------|----------|------|
| GET | `/api/stacks` | — | `{ok:true, engine:{version,root,projectId,stacksDir}, stacks:[StackSummary+], missing:[{name,projects:[{id,root,note}]}]}` | 503 |
| POST | `/api/stacks` | `{name,title,layers[],requiresEnv[]}` | `{ok:true, stack:{name,dir,source:'local',location:'library',version:'0.1.0',author,files[],check:{verdict,summary}}, check}` | 400 E-STK-1/2/3（E-STK-1=`srv.stackScaffold.nameTaken` 中英短句）；503 |
| GET | `/api/stacks/:name` | — | `{ok:true, stack:{name,manifest,files:[profiles/<name>/...],usedBy,source,location,author,maintainers,version,description,minEngine,minEngineVerdict,installedAt,editable,dir,engineProjectId:null}}` | 404 `srv.stacks.notFound`；503 |
| GET | `/api/stacks/:name/file?path=…&raw=1` | query `path`（逻辑或相对） | `{ok:true, result:{path,title,raw,html?,editable,kind:'markdown'|'raw'}}` | 400 `srv.stacks.fileUnsupported`（只收 .md/.yaml/.json）/`srv.docs.tooLarge`/E-STK-4；404；503 |
| PUT | `/api/stacks/:name/file` | `{path,content}` | `{ok:true, result:{path,bytes}}` | 403 `srv.stacks.readOnly`；400 `srv.stacks.fileEditUnsupported`/`srv.docs.contentTooLarge`/E-STK-4；404 |
| POST | `/api/stacks/:name/update` | `{}` | `{ok:true, result:{status:'updated'|'up-to-date', name, from, to, usedBy?, note?, warnings?}}` | 400 `srv.stacks.updateNotManaged`/`srv.stacks.legacyReadOnly`/`srv.market.minEngine`；404 `srv.stacks.notInstalled`；502 `srv.market.downloadFailed`/`srv.market.badPayload` |
| POST | `/api/stacks/:name/remove` | `{yes:true}` | `{ok:true, result:{status:'removed',name,source,reinstallable,warnings}  或 {status:'refused',code:'E-STK-13',error,stack,projects,warnings}}` | 400 `srv.stacks.confirmRequired`/`srv.stacks.legacyReadOnly`；404 `srv.stacks.notFound`；503 |
| GET | `/api/stack-market` | query `refresh=1` 可选 | `{ok:true, source:{repo,base}, fetchedAt, stacks:[{name,title,description,author,maintainers,version,tier,minEngine,minEngineVerdict,layers,requiresEnv,installed,installedVersion,updateAvailable,compatible,minEngineWarning?}]}` | 502 `srv.market.fetchFailed`/`srv.market.badIndex`；503 |
| GET | `/api/stack-market/:name` | — | `{ok:true, stack:{name,title,description,author,maintainers,version,tier,minEngine,minEngineVerdict,layers,requiresEnv,path,repoUrl,files:[{path,size}],installed,installedVersion,updateAvailable,compatible,minEngineWarning?}}` | 404 `srv.market.notFound`；502 `srv.market.fetchFailed`/`srv.market.badIndex`；503 |
| GET | `/api/stack-market/:name/file?path=<rel>` | query `path`（栈内相对路径） | `{ok:true, result:{path,raw,html?,kind:'markdown'|'raw'}}`（仅 .md/.yaml/.json；按 index `size/sha256` 校验） | 404 `srv.market.notFound`；502 `srv.market.filePreviewFailed`（网络）/`srv.market.badPayload`（校验或路径不符）；503 |
| POST | `/api/stack-market/install` | `{name}` | `{ok:true, result:{status:'installed'|'updated'|'already-installed', name, version, from?, usedBy?, note?, warnings?}}` | 400 `srv.stacks.installNameTaken`/`srv.market.minEngine`；404 `srv.market.notFound`；502 `srv.market.downloadFailed`/`srv.market.badPayload`/`srv.market.badIndex`；503 |
| GET | `/api/projects/:id/profiles` | — | `{ok:true, result:listProfiles}`（`profiles[]` 含 `origin: project|library|engine` 与 `location`，顶层新增 `missingStacks:[{name,why[]}]`） | 404/400/503 |
| GET | `/api/overview` | — | 行新增 `missingStacks: string[]` | 503 |
| GET | `/api/engine/catalog` | — | `stacks:[{name,title,origin:'library'\|'engine',location:'library'\|'legacy',source,author?,version?}]`（`origin` 与 `/profiles` 同值域，legacy→`engine`） | 503 |
| POST | `/api/projects/wizard` | 既有字段 | 既有响应；栈白名单来自本地栈库（空库也校验） | 400 E-WIZ-4（非空库=`srv.wizard.stackCheckFailed`；空库=`srv.wizard.stackCheckNoStacks`） |

`StackSummary` 完整字段（在现有 `StackSummary` 上加）：`name,title,description,author,maintainers,version,minEngine,minEngineVerdict,source,location,layers,requiresEnv,assets{rules,skills,agents},usedBy[],installedAt,editable,parseOk,parseError`。

### 3.2 WinUI AutomationId 清单（新增/改动）

| 页面/组件 | AutomationId | 说明 |
|-----------|--------------|------|
| StacksPage 顶行 | `StacksTabInstalled` / `StacksTabMarket` | 两分段按钮；`AutomationProperties.Name` = 对应文案 |
| StacksPage 已安装卡 | `StacksCard`（既有）、`StacksCardTitle`、`StacksCardSub`、`StacksCardVersion`、`StacksCardAuthor`、`StacksCardSource`、`StacksUsedByLink` | 卡内芯片文本也可由 `TextsUnder(card)` 核对 |
| StacksPage 缺栈面板 | `StacksMissingPanel`、`StacksMissingTitle`、`StacksMissingRow`、`StacksMissingRowText`、`StacksMissingInstallBtn` | 每行一个 Repeater 模板，Id 重复合法（冒烟用 FindAllById） |
| StacksPage 广场工区 | `StacksMarketSearchBox`、`StacksMarketLayerFilter`、`StacksMarketRefreshBtn`、`StacksMarketRetryBtn` | 文本/占位符见串表 |
| StacksPage 广场列表 | `StacksMarketGrid`、`StacksMarketCard`、`StacksMarketCardTitle`、`StacksMarketCardSub`、`StacksMarketCardDesc`、`StacksMarketCardChips`、`StacksMarketCardActionBtn` | 整卡 Button + 内层操作 Button（OriginalSource 判定） |
| StacksPage 广场态区 | `StacksMarketState`、`StacksMarketStateText`、`StacksMarketStateSubText`（StatePanel 内） | Prefix `StacksMarket` |
| StackMarketDetailPage | `StackMarketDetailBackLink`、`StackMarketDetailTitle`、`StackMarketDetailAuthor`、`StackMarketDetailMaintainers`、`StackMarketDetailSourceLink`、`StackMarketDetailVersion`、`StackMarketDetailMinEngine`、`StackMarketDetailDesc`、`StackMarketDetailIncompatible`、`StackMarketDetailActionBtn`、`StackMarketDetailInstalledNote`、`StackMarketDetailMsgBar`、`StackMarketDetailRetryBtn`、`StackMarketDetailState*`、`StackMarketFileTree`/`StackMarketFileMarkdown` 等（`FileViewPane` IdPrefix `StackMarketFile`）；页面 `WindowTitle` 覆写为 `StackMarket.WindowTitle` 格式 | 只读文件预览；文件节点由 FileViewPane 生成；失败态主文案 `StackMarket.LoadFailed`、已安装状态 `StackMarket.InstalledNote` 绑定在 `StackMarketDetailInstalledNote` |
| StackDetailPage | `StackDetailReadOnlyHint`、`StackDetailRemoveBtn`、`StackDetailRemoveBlockedPanel`、`StackDetailRemoveBlockedText`、`StackDetailRemoveBlockedLink`；既有 `StackDetailChips`、`StackDetailFile*` 保留；`StackDetailNotRegisteredText`/`StackDetailRegisterBtn`/`StackDetailPickFileText` 删除 | 移除引擎目录注册面板 |
| ProjectDetailPage | `DetailMissingStacksPanel`、`DetailMissingStacksText`、`DetailMissingInstallBtn`、`DetailMissingMarketLink` | 放 `DetailNormal` 内项目头下方 |
| ActivateSection | `ActivateMissingRow`、`ActivateMissingText`、`ActivateMissingInstallBtn` | 技术栈组上方 |
| ProjectListPage 卡 | `ProjectCardMissingStacks` | 模板内文本（有缺失才显示） |
| StackWizardDialog | 既有 Id 不变 | 仅文案/落点变化 |

### 3.3 菜单/导航变化

- `NavigationRegistry` 新增 `StackMarketDetailTag = "stack-market-detail"`（非页签，`OwnerTag = StacksTag`，`TitleKey = "Shell.NavStacks"`），`Items` 末条追加。
- `MainWindow` 新增 `NavigateToMarketStack(StackMarketNavState state)` 与 `NavigateToStacksMarket()`（`RootFrame.Navigate(typeof(StacksPage), new StacksNavState(Market:true))`；顶栏页签高亮沿用 `OwnerTagOf`/`Navigated` 逻辑）；`StacksPage` 实现 `OnNavigatedTo` 读 `StacksNavState`、`CaptureState()` 回放当前段（语言切换/重建不丢段）。
- `StacksPage.xaml.cs` 现有 `OnCardClick`/`OnUsedByClick` 模式保留，广场卡复用同款 `OriginalSource` 防冒泡写法。

### 3.4 文件落点（第二段新增/改动一览）

| 文件 | 动作 |
|------|------|
| `engine/cli/lib/stack-store.js` | 新增：本地库路径/布局/installed.json/锁/暂存换入/扫描/来源判定 |
| `engine/cli/lib/stack-market.js` | 新增：常量/索引/下载/校验/版本比较/min_engine/install/update |
| `engine/cli/lib/stack.js` | 重写：list/search/install/update/remove/scaffold/adopt/forget 别名/关联校验 |
| `engine/cli/lib/core.js` | 改：libraryRoot/readManifests（含 `location`）/srcRootFor/新增 `resolveStackFile`/新增 `readStackInventory`/新增 `resolveStackDir`/existsInEither/canonicalSrc/listProfiles（origin + missingStacks）/checkProfile/activateCombo 提示/doctor 文案；`validateRoot` 接受 `engine-manifest.json` 作为引擎根标志（R-1）与注释同步 |
| `engine/cli/lib/pack.js` | 改：删 `profiles/<n>/` 映射与注释 |
| `engine/workflows/pipeline-generic.dwf.ts` | 改：`RESOLVER` `:151` 栈资产解析改调 `core.resolveStackFile`（项目→本地库→legacy），`:35` 注释同步；`:165` 调用不变 |
| `engine/05-workflow-adapter.md` | 改：`:84` 槽位解析说明同步本地栈库回退 |
| `engine/cli/bin/engine-cli.js` | 改：stack 动词分发、`--yes`/`--stack-version`、退出码、文本渲染；**`:262` 正则 `/^E-STK-\d$/` → `/^E-STK-\d+$/`**，`--json` 错误统一 stdout `{ok:false,error:{code,message}}`（D-SM-10③） |
| `engine/cli/lib/lang/{zh-CN,en}.js` | 改：D-SM-11 表键 + `cli.root.notEngineRepo` 改值（R-1）+ 删旧键 |
| `engine/cli/test/isolate-home.js` | 新增：CLI 测试在 require 前重定向 `USERPROFILE/HOME`（隔离本地库/注册表） |
| `engine/cli/test/yaml.test.js`、`engine/cli/test/fixtures/yaml/*` | 改：两例真实 `profiles/*/profile.yaml` 改固定/临时夹具（保留流式数组/引号/键后注释断言）；`cli.test.js:50-60` 补 `validateRoot` 根标志子例（R-1/R-4） |
| `engine/gui/server.js` | 改：既有端点 + 新端点 + 路由；`POST /api/projects/wizard` 去掉 `if (catalog.length)`（空库也校验 E-WIZ-4） |
| `engine/gui/lib/stack-scaffold.js` | 改：目标可配置（库根）、profile.yaml 增 version/author 可选、E-STK-1 改 `t('srv.stackScaffold.nameTaken')`（`:113-118`） |
| `engine/gui/lib/stack-files.js` | 新增：栈文件读写/渲染/闸门（.md/.yaml/.json） |
| `engine/gui-winui/...` | 改/新增：StacksPage、StackMarketDetailPage（新）、StackDetailPage、StackWizard、ProjectDetailPage、ActivateSection、ProjectList、VM、EngineApi.Stacks.cs、Navigation、MainWindow、Strings、smoke-ui |
| `engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json` | 62 新 + 7 改 + 7 删（净 585 键；含 `AddWiz.BundledStack` 改值 + `AddWiz.LegacyStack` 新键 + `AddWiz.CatalogEmpty`/`AddWiz.CatalogFailed` 改值） |
| `engine/gui-winui/tools/check-res-keys.mjs` | 白名单 67 条 + `KEY_PREFIX` 加 `StackMarket` |
| `engine/gui-winui/tools/{smoke.ps1,smoke-ui.ps1,smoke-ui/Program.cs}` | 发布闭包断言、P5 改写（库路径逻辑前缀映射/`SafeProfiles` 过滤/P5-C4 芯片/P5-A2 `_f1Id`）、旧段夹具栈播种 `SeedHomeStacks()`、引擎根项目 fixture（F1/P3 回退/P6-B0/M-6/P5-A2）、SM 段、`StackMarketStub`、`-SmOnly` |
| `engine-manifest.json`、`profiles/`（删） | 去 15 条 + 改 note；删除目录（保留本机 ignored `.mimosa/` 不入库） |
| `EngineGuiWinUI.csproj`、`build-winui.yml`、`ci.yml`、`deploy-website.yml` | 发布闭包/CI 断言与触发路径（含 `:102-107` 断言拆分；不新增 `.claude/**` 闭包项，R-1） |
| 新仓 `ai-project-engine-stacks` | LICENSE/README（含 DR-02 徽章）/CONTRIBUTING/MAINTAINERS/scripts/CI/stacks/15 栈（96 文件 444,230 字节）/index.json |
| 文档 | D-SM-16 表全部（含 `website/data/stacks.json` 快照与生成脚本） |

## 4. 验证计划（详见 D-SM-17）

- 门禁命令：`cd engine/cli && node --test`；`cd engine/gui && pnpm test`；`node engine/gui-winui/tools/check-res-keys.mjs`；`dotnet restore --locked-mode`；`dotnet build engine/gui-winui -c Release`；`smoke.ps1`；`smoke-ui.ps1`（含 `-SmOnly` 反向）；栈仓 `validate.mjs`/`build-index --check`。
- 测试矩阵：CLI（`stack-market.test.js`、`stack-store.test.js`、`isolate-home.js`、workflow 解析用例、改写 stack/cli/combo/use/pack/check/doctor/yaml 用例、`validateRoot` engine-manifest 子例与显式错误用例）、GUI（新 `stack-market.test.js`、改写 improvements/gui/opensource）、WinUI（P5 改写 + 旧段播种三夹具栈 + 引擎根项目 fixture（F1/P3 回退/P6-B0/M-6/P5-A2）+ SM-01…SM-16）、迁移校验（D-SM-17 第 5 条）、反向验证（D-SM-17 第 4 条 ①a/①b + ②~⑫）。
- 本段实跑与未跑：基线 `check-res-keys` 530 键通过、`git status` 仅 INDEX + 设计目录；69 条新/改 zh 中 68 条不在冻结快照（含已在白名单的 `StackWiz.PathPreview`，故白名单追加 67 条）、1 条 `MarketRefresh` 走 R6、69 条 en 值规则 0 命中；其余命令本段未跑（如实记为「未运行」）。v1.4 未改 WinUI 串表（仍 69 行/67 白名单/585 键），仅改测试/夹具/根标志与 CLI 既有错误文案 `cli.root.notEngineRepo`（不进 WinUI 计数）。

## 5. 风险、边界与不做的事

| 风险 | 应对 |
|------|------|
| 删除引擎仓 `profiles/` 后 `website` 构建 ENOENT（`sync-docs.mjs:217-221`、`deploy-website.yml:19`） | 第二段同 PR 最小改 `website/scripts/sync-docs.mjs` 读提交入库的 `website/data/stacks.json` 快照（由 `website/scripts/update-stacks-data.mjs` 从栈仓 index 生成，构建期不联网；Q13）；本设计轮按纪律不动 `website/`；若用户不希望第二段扩到 website，则必须在删除 `profiles/` 前先完成另一次网站改造 |
| 旧测试/冒烟硬依赖引擎根栈（§0.4，W-2/W-3） | D-SM-17 明列逐文件改写契约清单 + `SeedHomeStacks()` 向隔离 home 播种 `node-nestjs-mongo`/`vue3-engine`/`react-vite-web` 最小夹具栈 + CLI 测试 `isolate-home.js`；第二段先改夹具再删 `profiles/`，CI/冒烟全绿才算完成 |
| 工作流模式漏接本地栈库（W-1） | D-SM-6 把 `engine/workflows/pipeline-generic.dwf.ts:151` 的 `RESOLVER` 改为经 `core.resolveStackFile`、`05-workflow-adapter.md:84` 同步；D-SM-17 补工作流解析用例；漏接会在本地库栈工作流跑时资产全 `null` |
| 用户升级后已有项目缺栈，看起来「坏了」 | 不自动下载（定案）；项目列表/详情/激活区/栈页四处提示 + 一键安装；`doctor`/`check`/`sync` 文案给 `stack install` 引导；文档 FAQ 写清 |
| 匿名网络受限（离线、代理、raw 被拦） | 失败静默于已安装页、广场显示可重试失败态；无 Authorization/token；`APE_STACKS_BASE_URL` 仅测试；不做自动重试循环 |
| `index.json` 与 `main` 文件瞬时不匹配（并发提交） | 逐文件 sha256 + 失败重取 index 一次；仍不符 E-STK-12 不落盘；原子换入保证无半装 |
| 用户在下载/更新中关客户端或断网（任一步被强杀，W-11①/F-7） | 固定顺序：`.tmp` 校验 → 旧目标 rename 到 `.staging/old-*` → 原子写 `new-<name>.json` 标记（name/hadOld/oldDir/new 版本与 files 指纹）→ 暂存 rename 成目标 → 原子写 `installed.json` → 清 `old-*`/标记；**取锁后先恢复**（锁内、任何新写入/清理前）：无标记+目标缺+备份→还原；标记+目标缺+备份→还原并删标记；标记+目标在+备份→已提交清备份/标记、未提交删新目标并还原备份、删标记；标记+目标在+无备份→绝不删目标（匹配标记则补提交元数据，否则保留目标只删标记）；无标记+目标在+备份→不删目标、备份 >1h 才清；恢复后才清 >1h 暂存残留；恢复/清理均幂等并记日志；**显式错误（进程仍存活、同步抛出）走独立回退，不补提交**（新装 step 5 失败删目标+标记、`installed.json` 不动；更新 step 5 失败删新目标并还原旧备份；step 6 清理失败保留已提交新态只记 warning），只有崩溃恢复路径才按状态表补提交（D-SM-8.4 / R-10） |
| 两进程同时安装/删除（GUI 双击/CLI+G UI） | `.lock`（wx）互斥，占用 E-STK-9；GUI 按钮进行中禁用；锁超 10 分钟可破 |
| 官方栈被本地编辑后与仓库分叉 | 官方/社区本地只读（D-SM-13）；要改只能自建或去栈仓 PR；更新覆盖本地只读副本不会丢用户改动 |
| 同名本地栈遮蔽库内官方栈 | 项目优先解析仍走 project；安装时遇同名本地栈拒绝 E-STK-6；删除时 `local-shadow` 仅警告不阻止；文档说明 |
| 删除关联校验漏掉未注册项目 | 只查注册表 + `--root`（本机工具可接受）；不可读项目进 `warnings` 如实告知；文档写明口径 |
| 引擎仓 C-01 新增可选字段破坏旧栈/夹具 | 字段全部可选，只在出现时校验；栈仓校验才要求必填；旧 `profile.yaml` 与 15 栈迁移后兼容 |
| 路由冲突/UI 卡片嵌套点击 | 广场端点 `/api/stack-market*` 前缀；卡内按钮用 `OriginalSource` 防冒泡（沿用 `StacksPage.xaml.cs:54-61`） |
| en 文案触发泄漏/越界扫描或 R14 | D-SM-15 表已做无 CJK/全角、禁用词、em dash/省略号/箭头既有惯例预检；SM-15 切 en 跑 `ScanLeaksPage`/`ScanOutOfBoundsPage`；R9 禁硬编码中文 |
| 引擎版本读取不到时 `min_engine` 误判 | `unknown` 时跳过限制并带 warn，不阻断；广场卡按可兼容处理并提示（Q 默认） |
| 无 `engine-root/profiles` 后旧「把引擎目录注册成项目」用户习惯受影响 | 文档/README 说明栈文件直接在本地栈库；详情页不再要求注册；旧注册项（root=engine-root）升级后仍合法（`validateRoot` 认 `engine-manifest.json`，D-SM-6.2/5），可作纯引擎态项目存在；冒烟 F1/P3 回退/P6-B0/M-6/P5-A2 同靠该标志继续用 engine-root 作 fixture |
| 站点/文档链接过期（README 15 栈表、网站 stacks 页） | D-SM-16 文档清单逐处改；网站由 Q13 默认方案处理 |

**边界**

- 只管理 `type=techstack` 的栈；业务 profile 仍在项目仓 `profiles/`，不在本地栈库、不在广场。
- 官方/社区数据源固定为 `xyztony999/ai-project-engine-stacks` 的 `main`（raw）；不接第三方 registry、不接 npm、不接私有仓库、不带鉴权。
- 版本比较只认三段数字；不处理预发布、范围表达式、每栈历史版本下载（`--stack-version` 只支持 index 当前版本；不做按 tag 回装——若需要另立增量）。
- 本地栈库只在本机用户目录；不做跨机器同步/云备份。
- 删除只删本地栈库副本，不删项目仓 `profiles/` 里的项目本地栈，不删栈仓内容。
- 关联校验只覆盖注册表项目 + CLI `--root` 项目；不扫描其它磁盘目录。
- 项目文档树/搜索只覆盖项目仓（`docs.js:94-103` 的链内 profile 仍只读 `root/profiles/<name>`）；本地栈库栈激活后项目文档树的「链内 profile（技术栈）」一节为空属**预期收缩**（栈文件在技术栈页看），见 D-SM-11.6（I-3）。
- 发布闭包/插件 payload 都不含栈；新增栈不随任何引擎/客户端 tag 走。
- 迁移只搬 Git 跟踪文件（97 个含 `.gitkeep` → 删 `.gitkeep` 后 96 个）；本机 gitignored `.mimosa/` 不迁入栈仓（W-4/I-2）。
- 本设计轮不改 `website/`、不改 `engine/INDEX.md`、不建仓库、不迁移、不 commit/push。

**不做的事（后续增量再议）**

- 客户端/插件启动时自动检查或自动预装/自动更新栈；后台静默定时拉广场。
- 广场的「复制官方栈为自建栈」、在线编辑提交 PR、评分/下载量/收藏、按标签/星标排序、评论。
- 栈之间的依赖（`profile.depends` 跨栈）下载联动、版本锁定文件（lockfile）、离线包导入导出、代理/镜像配置 UI。
- 官方栈本地编辑与三方合并；删除回收站/撤销；删除时自动解除项目关联。
- 每栈独立 git tag / GitHub Release；栈签名校验（cosign 等）。
- 插件 payload 预置一份 `index.json` 做离线广场（可选择未来做，v1 离线只保证已安装列表可用）。
- `website/` 的新页面设计（只做最小构建兼容同步）。

## 6. 待定事项（都给了默认选择）

| 编号 | 拿不准的点 | 默认选择 | 备选 |
|------|-----------|---------|------|
| Q1 | 独立栈仓名 | **`ai-project-engine-stacks`**（owner `xyztony999`，public MIT） | `ai-project-engine-stack-market` / 组织仓；改名只影响 `stack-market.js` 常量与文档 |
| Q2 | 元数据放哪 | **`profile.yaml` 可选字段 + 派生 `index.json`**（D-SM-3） | 单独 `stack.json` 或只放 index：双写/漂移风险 |
| Q3 | 官方/社区如何区分 | **`profile.tier` 显式字段**（官方 15 栈 `official`，社区 `community`）+ `author/maintainers` | 以 `author==='xyztony999'` 推断：无法覆盖未来官方维护者 |
| Q4 | 栈仓要不要每栈 tag/Release | **不要**；版本在 `profile.version` + index，main 为唯一源 | 每栈 `<name>-vX.Y.Z` tag + Releases：需额外发版流程与下载历史版本逻辑（Q 边界） |
| Q5 | 广场数据获取方式 | **raw.githubusercontent.com 的 `index.json` + 逐文件 raw**（D-SM-8） | GitHub REST API（匿名限流）/ codeload zip（需解压器）/ git clone（需 git） |
| Q6 | 广场 index 是否磁盘缓存 | **不落盘；GUI 进程内 60s 缓存，失败不缓存，`?refresh=1` 强制** | 磁盘缓存：需失效/清理，且离线只用已安装列表已够 |
| Q7 | 官方/社区已安装栈能否本地编辑 | **只读**；要改新建本地自建栈或去栈仓 PR | 允许编辑 + 更新前提示覆盖：本地分叉、改动易丢 |
| Q8 | 用户自建栈的作者怎么给 | **服务端自动取 `git config user.name`（读不到留空）**，向导不加输入框；界面来源芯片「本地自建」兜底 | 向导加「作者」输入框：多一个字段与校验，收益低；或固定写「本地」 |
| Q9 | 删除关联校验里「项目本地同名栈」算不算阻止 | **不算阻止，记 `warnings`（`local-shadow`）**——项目优先解析实际用的是项目本地副本，删库内栈不破坏它 | 一律阻止：用户可能永远删不掉与项目同名栈 |
| Q10 | 关联校验覆盖哪些项目 | **注册表 `projects.json` 全部项目 ∪ CLI `--root` 项目**；未激活业务 depends 不算 | 扫描全盘：不可行；所有业务 depends 都算：过于保守 |
| Q11 | 什么时候拉广场数据 | **用户切到「技术栈广场」段/点一键安装/点更新/搜索时；不在启动或进已安装段时拉** | 启动预取：增加无谓网络请求与离线噪音 |
| Q12 | `stack install --stack-version` 是否支持装历史版本 | **只支持 index 当前版本**；指定不等于当前返回 E-STK-10 并给 `cli.stack.versionNotFound`（明文写当前版本号），不联网拉历史 tag | 按 git tag 拉历史文件：需栈仓发 tag 与 URL 规则，另立增量 |
| Q13 | `website/` 构建与 `profiles/` 硬耦合怎么办（§0.5-7） | **第二段同 PR 最小改**：`website/scripts/sync-docs.mjs` 改读**提交入库**的 `website/data/stacks.json` 快照（只含 name/title/description/author/maintainers/version/tier/layers/requires_env）；新增 `website/scripts/update-stacks-data.mjs` 由维护者手动运行（从栈仓 `index.json` 或 `--from <本地 index.json>` 生成，构建期不联网）；`website/README.md:10-14,49-57` 写明快照来源与刷新命令，`deploy-website.yml:19` 触发路径 `profiles/*/profile.yaml` → `website/data/stacks.json`；`content/stacks.md` 仍为不入库生成物；本设计轮不动 website | ① 用户指定另一会话单独改 website，第二段先不删 `profiles/`（违背本次定案）；② 站点该页改为指向栈仓链接（改动更小但要改页面文案） |
| Q14 | 本地栈库元数据放单文件还是每栈一份 | **单文件 `installed.json`（原子写）** | 每栈 `.meta.json`：分散、换入需同步两份 |
| Q15 | 同名安装冲突（库内已有本地自建栈） | **拒绝 E-STK-6，提示先删除本地栈**（不静默覆盖用户自建） | 覆盖/改名另存：可能丢用户内容，不选 |
| Q16 | 旧 `forget` 命令命运 | **保留为弃用别名，等同 `remove`（仍需 `--yes`）**，文档写清语义变化 | 直接删除动词：旧脚本静默失败更糟；保留旧归档语义：与「真删」定案冲突 |
| Q17 | `min_engine` 读不到当前引擎版本时 | **跳过限制并带 warn**：`minEngineVerdict:'unknown'`、API `compatible:true` + `minEngineWarning:true`、CLI `warnings:[{code:'W-STK-MINENGINE', message: cli.stack.minEngineUnknown}]`（§2.1 映射） | 直接拒绝：CLI 被单独拷出时不可用 |
| Q18 | 本地栈库路径要不要允许用户在设置页改 | **v1 不提供 UI 设置**，只支持环境变量 `APE_STACKS_DIR`（测试/多环境） | 设置页加路径选择：要动 settings 契约与目录迁移，另立增量 |

## 7. Gate 1 对照（设计侧自检，不代替 validation 技能的正式报告）

### 7.1 G1-01 ~ G1-11 与 S1 ~ S8 对照

| 项 | 结果 | 证据 |
|----|------|------|
| S1 / G1-01 架构与模块设计一致 | 通过 | 本模块无独立架构文档；新增逻辑分层在 `engine/cli/lib`（store/market/core/stack）、`engine/gui`（server/stack-files）、`engine/gui-winui`（页面/VM/EngineApi），沿用 `engine/gui-winui/README.md` 分层；不改业务域/库表（不触发 DR-04） |
| S2 / G1-02 PRD 覆盖场景与角色 | 通过 | §0.3 S-SM-1~18 覆盖新装/广场/安装/离线/更新/详情/自建/编辑/只读/删除/拒绝/缺栈/失败/插件 CLI/生命周期/英文/升级；角色只有本机使用者与插件会话 AI |
| S4 / G1-03 API 设计完整 | 通过 | §3.1 端点表给路径/方法/请求/响应/状态码；D-SM-8 给外部数据源 URL/超时/重试/校验/原子性；D-SM-11 给错误码与短句 |
| S6 / G1-04 交互覆盖页面类型 | 通过 | 列表（已安装/广场卡）、详情（已安装详情/广场详情）、表单（新建向导、搜索/筛选）、确认（删除 ConfirmDialog、拒绝面板）均有规格与 AutomationId（§3.2） |
| G1-05 API 字段与交互规格对齐 | 通过 | `StackSummary+` / `StackDetail+` / `MarketStack` / `missingStacks` 字段与 §3.2 页面元素、D-SM-12~14 文案占位符（{n1}…）逐一对应 |
| G1-06 状态机完整 | 通过 | §2.2 给出广场按钮、删除、缺栈、激活区刷新、CLI 命令五组状态与触发；§2.1 枚举与状态值一一对应 |
| S8 / G1-07 枚举统一无冲突 | 通过 | §2.1：`location` 3 值、`source` 4 值、`origin` 3 值（`legacy→engine` 映射写明）、`minEngineVerdict` 3 值与 `compatible` 布尔映射写明、`status` 含 `mixed`、值与串表键成对；E-STK-1~15 无重复（§2.3） |
| S3 领域模型分离 | 不适用 | 新增 DTO/记录为栈元数据与下载载体，无业务领域聚合根/领域对象/库表 |
| G1-08 接口路径规范 | 通过 | 本机服务新路径沿用 `/api/<resource>[/:name]/<action>`（`/api/stack-market`、`/api/stacks/:name/{file,update,remove}`）；外部 raw URL 为固定公开形态；无冲突路由（§0.5-3） |
| S5 / G1-09 设计文档 changelog 已填 | 通过 | 文末「更新记录」有 v1.0–v1.5（初稿、Gate 1 W/I、复核 F-1~F-8、复核 v2 的 F-5/F-7 与三条建议、复核 v3 的 R-1~R-10、复核 v4 的 gui.test.js 断言改写） |
| G1-10 状态索引模块状态已更新 | 待主会话 | `engine/INDEX.md:160-164` 已由主会话登记本模块；本设计不修改 `engine/INDEX.md`，Gate 1 结果由主会话回写 |
| S7 / G1-11 跨阶段模型一致性 | 通过 | 无 D2 领域模型/库表；交互动作（搜索/筛选/安装/更新/删除/一键安装/打开仓库/跳项目）↔ API 端点 ↔ DTO 字段全部在上表可对上；CLI 动词与 API 操作共享 lib 实现 |
| ER-01 / ER-02 | 通过 | 文件头有 📎 全文级参考示例（demo）声明；正文示例栈名/路径均为中性示例；不出现项目专名与绝对路径 |
| ER-04 | 通过 | D-SM-11/D-SM-15 的新文案全部逐字定稿，说结果与下一步，无 emoji/感叹号堆叠/空洞夸赞/系统腔 |
| ER-05 | 通过 | 无 token/凭据，不发送 Authorization；仓库链接与 owner 为公开常量（`xyztony999`）；stub 与示例用中性名 |
| DR-03 | 通过 | D-SM-16 逐文件列出 README/README.en/engine README/手册 02·03·04·06·08/05-workflow-adapter/07-profile-command-spec/extension-guide/profile-spec/.claude commands（stack/profile/validate/feature）/gui README/winui README/engine-cli README/CI 的改动点；实现段同一交付完成 |
| DR-01 | 通过 | D-SM-16 逐处给出 `RELEASING.md` 改动（闭包去 `profiles/**`、A.7、失败恢复、§六），并写明栈仓自身版本/发布约定 |

### 7.2 设计阶段实跑与未跑项

**已实跑（本设计阶段，只读命令，不修改仓库）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`，exit 0（基线；v1.1 修订后复跑仍同）。
- `git status --short` → 仅 `M engine/INDEX.md` + `?? engine/design/engine-stack-market/`（主会话 INDEX 改动，本段未触碰）。
- 新/改中文串撞车脚本（node 读冻结快照 `engine/gui-winui/tools/vue-lang-baseline/zh-CN.mjs` 值集，比对 69 条 zh 值；含 `PageStacks.SourceLegacy`「旧版内置」、`AddWiz.BundledStack` 新值、`AddWiz.LegacyStack`、`AddWiz.CatalogEmpty`/`AddWiz.CatalogFailed` 新值）→ **68 条不在快照**（61 新原生独有 + 7 改值；其中 `StackWiz.PathPreview` 已在白名单，需追加 67 条），1 条 `PageStacks.MarketRefresh`「刷新」命中 `gui.dom.refresh` 且 en 同为 `Refresh`（R6 `enOk:true`、不列白名单）。
- 串表结构脚本（从本文 D-SM-15 表格解析，v1.3 实跑）→ **69 行（62 新 + 7 改）**、无重复键、**21 条占位符键** zh/en 集合一致且序号连续、69 条 en 值无 CJK/全角、R14 禁用词 0 命中、em dash 两侧空格 0 例外；预期键数 `530-7+62=585`、白名单追加 `61+6=67`；代码引用键全部在串表或有删除说明（`UpdateAvailableChip` 已删）。
- v1.4 复核回归修订未改 D-SM-15 文案表与计数（未重跑串表脚本）：仍 69 行（62 新 + 7 改）、68 条 zh 不在快照、21 条占位符、白名单追加 67、585 键；`cli.root.notEngineRepo` 只是 CLI 字典既有键改值（D-SM-11，zh/en 成对），不进 WinUI 计数。
- 实读核对文件（行号见 §0.4）：`engine-manifest.json`、`pack.js`、`copy-tree.js`、`core.js`、`stack.js`、`engine-cli.js`、`lang/{zh-CN,en}.js`、`server.js`、`stack-scaffold.js`、`docs.js`、`registry.js`、`engine.js`、`engine/workflows/pipeline-generic.dwf.ts`、`engine/05-workflow-adapter.md`、`engine/README.md`、`engine/manual/{02,03,04,06,08}`、`engine/07-profile-command-spec.md`、`engine/cli/README.md`、`engine/gui/README.md`、`StacksPage.xaml(.cs)`、`StackDetailPage.xaml(.cs)`、`StackWizardDialog.xaml(.cs)`、`StacksViewModel.cs`、`StackDetailViewModel.cs`、`StackWizardViewModel.cs`、`EngineApi.Stacks.cs`、`EngineApi.cs`、`NavigationRegistry.cs`、`MainWindow.xaml.cs`、`ProjectDetailPage.xaml(.cs)`、`ActivateSection.xaml(.cs)`、`ConfirmDialog.xaml(.cs)`、`check-res-keys.mjs`、`smoke-ui/Program.cs` 关键段、`smoke.ps1`、`smoke-ui.ps1`、`EngineGuiWinUI.csproj`、`build-winui.yml`、`ci.yml`、`deploy-website.yml`、`RELEASING.md`、`README.md`、`README.en.md`、`engine/02-profile-spec.md`、`engine/03-extension-guide.md`、`website/scripts/sync-docs.mjs`、`website/README.md`、`website/.gitignore`、`.claude/commands/{stack,profile,validate,feature}.md`、`.claude/rules/engine-rules.md`、`engine/INDEX.md`、`engine/cli/test/yaml.test.js`、`engine/design/{engine-gui-update-check,stack-mgmt}/00-decisions.md` 等。
- `git ls-files profiles | wc -l` → `97`（444,230 字节，含 `profiles/vue3-engine/skills/frontend-specs/.gitkeep` 0 字节；迁移删后 96 文件 444,230 字节）；`find profiles -name ".*" -print` → `.mimosa/` 两个本机 gitignored 目录 + `.gitkeep`；`git ls-files website/content/stacks.md` → 空，`website/.gitignore:9` 忽略 `content/stacks.md`。

**未跑（设计阶段不做代码改动/不建仓库，不伪造结果）**

- `cd engine/cli && node --test`、`cd engine/gui && pnpm test`、`dotnet restore --locked-mode`、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、栈仓 `validate.mjs`/`build-index --check`（仓库尚未创建）——全部在第二段执行并登记实施记录。
- 正式 Gate 1 验证报告（`01-gate1-report.md`）——由 validation 检查员按 engine-rules G1-01~G1-11 出具，本文件只含设计侧自检，不伪造正式报告。
- 真实网络访问 `raw.githubusercontent.com/xyztony999/ai-project-engine-stacks`（仓库尚未创建）。

### 7.3 对 Gate 1 发现的逐条回应（v1.1）

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| W-1 | 把工作流模式运行器纳入改动面：`engine/workflows/pipeline-generic.dwf.ts:151` 的 `RESOLVER` 改为经 `core.resolveStackFile` 解析栈资产（项目→本地库→legacy）、`:35` 注释与 `engine/05-workflow-adapter.md:84` 同步；D-SM-10/16/17 写明；`workflow-templates.test.js`（或新测试）补「本地库栈解析出真实资产路径」用例 | §0.2/§0.4/§0.5-10、D-SM-6 表、D-SM-10.5、D-SM-16 表、D-SM-17.2/4 |
| W-2 | 冒烟不止 P5：D-SM-17 写明 `Main` 在首次 `StartShell` 前 `SeedHomeStacks()` 向隔离 home 库播种 `node-nestjs-mongo`/`vue3-engine`/`react-vite-web` 最小夹具栈，并列出 F2/K/S/P5-D·E·G/P6/PM 的依赖行与 P5 文件读取路径（`SafeProfiles`/`P5FirstHeading`）改写；反向验证 ① 拆成 ①a 旧发布+新驱动「全量跑」与 ①b 旧发布+`--smonly` 并分别写预期，新增 ⑨ 去掉播种的对照 | §0.5-6、D-SM-17.4 |
| W-3 | `cli.test.js:50-60` 写入改写清单（播种库后断言 `origin==='library'`）；D-SM-7/17 补 CLI 测试隔离：新增 `engine/cli/test/isolate-home.js` 在 require 前重定向 `USERPROFILE/HOME`（早于 `bin`/`stack`/`helper`，因 `registry.js:10-11` require 时快照 home），`stack.js` 对 registry 延迟 require；不新增 registry env 键 | §0.2、D-SM-7.6、D-SM-9.3、D-SM-17.2 |
| W-4 | 二选一取「删除 `.gitkeep`」：迁移只取 `git ls-files profiles` 的 97 个文件（排除本机 ignored `.mimosa/`），删除 0 字节 `profiles/vue3-engine/skills/frontend-specs/.gitkeep`，其余 96 文件逐字节不变；D-SM-3/4/5/17 统一为 96 文件 444,230 字节、隐藏文件在 validator 直接报错 | D-SM-3.4、D-SM-4.1、D-SM-5.2/4/6、D-SM-17.4/5、§0.5-11 |
| W-5 | 扩展名白名单收紧为 `.md/.yaml/.json`（与 `server.js:451`、栈文件端点、广场预览一致），全文去掉 `.yml/.txt`；D-SM-4.1/11.5/12.4/13.2 与测试矩阵同步 | D-SM-4.1、D-SM-11.5、D-SM-17.2/3 |
| W-6 | `POST /api/projects/wizard` 去掉 `server.js:537` 的 `if (catalog.length)`：空库也校验全部 `stacks`，空清单用新键 `srv.wizard.stackCheckNoStacks`（`{n1}`=未知栈名），非空用原 `srv.wizard.stackCheckFailed`；测试矩阵补空库/非空库两条 | D-SM-11.2、D-SM-11 短句表、D-SM-17.3 |
| W-7 | 统一 InfoBar 与面板同源：`S("StackDetail.RemoveBlockedMsg", name, projects.Count)`（D-SM-9.5 与 D-SM-13.4 都原文写；`result.error` 留给 CLI/API）；删 `PageStacks.UpdateAvailableChip`（无数据来源）；`StackMarket.WindowTitle` 绑 `StackMarketDetailPage.WindowTitle` 覆写；`StackMarket.InstalledNote` 绑 `StackMarketDetailInstalledNote`；`StackMarket.LoadFailed` 绑详情页失败态主文案；复核 65 行表/584 键/63 白名单（v1.2 复核后重算为 67 行/585 键/65 白名单，见 §7.4；v1.3 因两枚 Catalog 键改值为 69 行/585 键/67 白名单，见 §7.5） | D-SM-9.5、D-SM-12.4、D-SM-13.4、D-SM-15、§3.2 |
| W-8 | 统一键名 `srv.stacks.notInstalled`（删 `srv.market.notInstalled`）；新增 `srv.stackScaffold.nameTaken`（zh/en），`engine/gui/lib/stack-scaffold.js:113-118` 改 `t()`，`StackWizardViewModel.cs:80` 旧注释同步；WinUI 原样显示服务端短句、不新增串表键 | D-SM-11 短句表、D-SM-13.5、§3.1 |
| W-9 | §2.1 明确 `location`（project/library/legacy）+ `source`（official/community/local/legacy）+ `origin`（project/library/engine=legacy 投影）；CLI `stack list` 改用同一套（删 `kind`/`bundled`）；补 update `mixed`；补 `minEngineVerdict` 三值与 API `compatible` 布尔映射（unknown→true + `minEngineWarning`/CLI `W-STK-MINENGINE`） | §2.1、D-SM-4.3、D-SM-6、D-SM-8.6、D-SM-10.1、§3.1 |
| W-10 | 修正 `website/content/stacks.md` 是生成物、不入库（`website/.gitignore:9`）；Q13/D-SM-16 写明 `website/data/stacks.json` 由 `website/scripts/update-stacks-data.mjs` 手动从栈仓 index 生成、构建期不联网；补齐 `engine/README.md:7`、`manual/02-concepts.md:21`、`05-workflow-adapter.md:84`、`manual/03-commands.md:22`、`07-profile-command-spec.md:40,66`、`.claude/commands/{profile:42,validate:22,feature:15}`、`engine/cli/README.md:34,36`（确定项）、`engine/gui/README.md:43-56`；栈仓 README 补 DR-02 License + validate CI 徽章与 `MAINTAINERS` | §0.4、D-SM-2.3、D-SM-16 表、Q13 |
| W-11 | ① D-SM-8.4/5 增加取锁后残留恢复（目标缺失 + `.staging/old-<name>-*` → rename 回目标，再清 >1h 残留），`stack-store.test.js` 加崩溃恢复用例；② D-SM-10.2 明确 `list/search/install/update/remove/scaffold` 不调 `validateRoot`、任意 cwd 可用，`--root` 仅可选项目上下文，`adopt` 才要求合法项目根；③ `POST /api/stacks/:name/update` 遇 legacy 同样 400 `srv.stacks.legacyReadOnly`（§3.1 + D-SM-8.6） | D-SM-8.4/5/6、D-SM-10.2、§3.1、D-SM-17.2 |
| W-12 | D-SM-10.3/§3.4 明写 `engine-cli.js:262` 正则改 `/^E-STK-\d+$/`，按错误码集合决定退出码（11/12/13/14→2，其余→3），`--json` 下所有错误在 stdout 输出 `{ok:false,error:{code,message}}` | D-SM-10.3、§2.3、§3.4 |
| W-13 | 全文把「en 纯 ASCII」改为「无 CJK/全角标点（em dash/省略号/箭头沿用既有 en 惯例）」；v1.1 计数统一为 61 新 + 4 改 = 65 行（v1.2 因 F-4 增 1 新 + 1 改，重算为 62 新 + 5 改 = 67 行、66 条不在快照、白名单追加 65、585 键，见 §7.4；v1.3 因建议改 2 个既有键，重算为 62 新 + 7 改 = 69 行、68 条不在快照、白名单追加 67、585 键，见 §7.5） | D-SM-15、§0.5-1、§7.2、D-SM-17 |
| I-1 | 修正行号：`engine-cli.js:19`、`:250-279`、`ConfirmDialog.xaml:46`、`build-winui.yml:102-107`、`registry.js:10-11`、`stack.js:14`、`docs.js:122-137/140-160`、`i18n.test.js:20-29`、`smoke-ui/Program.cs:6102-6118/6606-6625`；`engine/gui/README.md` 端点表实际 `:43-56` 并补缺失行 | §0.2/§0.4/§0.5/D-SM-6/9/10/11/16 |
| I-2 | 实测数字：Git 跟踪 97 文件 444,230 字节（删 `.gitkeep` 后 96 文件）；最大单栈 `android-java` 8 文件 103,625 字节，最多文件 `go-vue3` 13 文件 57,778 字节；`vue3-engine` 11 文件 86,780 字节（含 `.gitkeep`） | §0.5-11、D-SM-1、D-SM-4、D-SM-5、§5 |
| I-3 | 写明项目文档树 `docs.js:94-103` 只收项目仓 `profiles/<name>`：本地库栈激活后「链内 profile（技术栈）」一节为空属预期收缩（栈文件到技术栈页看），本设计不改 docs 树；列入边界与 D-SM-11.6 | D-SM-11.6、§5 边界、D-SM-17.3 |
| I-4 | E-STK-7 表格去掉问句并定死退出码/状态码；`--stack-version` 不存在改 E-STK-10 + `cli.stack.versionNotFound`；legacy 更新 400；广场文件预览补按 index `size/sha256` 校验与错误键 | §2.3、D-SM-8.6、D-SM-10.1、D-SM-11.4/5、§3.1 |
| I-5 | `engine/cli/README.md` 改为确定项：`:34`/`:36` 行逐处改（sync 源缺失文案 + stack 整行新七动词/E-STK-4~15/无 ownership） | D-SM-16 表 |
| I-6 | `engine/design/` 历史归档不改；`engine/INDEX.md` 仍由主会话维护，本设计不写 | D-SM-16 表末行、§7.1 G1-10 |

### 7.4 对 Gate 1 复核记录（F-1~F-8）的逐条回应（v1.2）

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| F-1（阻断） | `SeedHomeStacks()` 的 `node-nestjs-mongo` 夹具改为 **`requires_env: [BACKEND_ROOT]`**（不能写空；settings env 不写 `BACKEND_ROOT`），明确 K-2/K-3 依赖它使 C-08 为 WARN 含 `E-07` 并出现修复表单（`Program.cs:2714,2741-2749,3055-3066,3080-3082`；`core.js:884-898` 空数组直接 pass）；doctor 不查 requires_env 仍 PASS；另两枚夹具保持 `requires_env: []` | D-SM-17.4 旧段夹具栈播种 |
| F-2（阻断） | D-SM-14 激活区新增：`ActivateSection.xaml.cs:176-185` `MutedPart` 由两分支改三分支（`project→Activate.OriginLocal`、`library→Activate.OriginLibrary`、`engine→Activate.OriginEngine`，未知兜底 project）——`Activate.OriginLibrary` 有代码引用点、R8 不成死键；D-SM-17.4 新增「旧段 UI 期望改写」：`Program.cs:3099-3101` `Muted()` 同改三分支，L-1（`:2960-3000`）列出播种后的 library 栈时逐行期望使用新映射（含「本地栈库」） | D-SM-14.2、D-SM-17.4、§2.1、§0.4 |
| F-3（阻断） | 定死错误码归属：**E-STK-1 仅 scaffold 目标已存在**——GUI `POST /api/stacks` 与 CLI `stack scaffold` 都直接调 `stack-scaffold.js:113-118` `scaffoldStack` 抛 E-STK-1 + `t('srv.stackScaffold.nameTaken')`；`stack.js` 删除旧 `:133-135` 同名预检（不再有 `cli.stack.scaffoldNameTaken`，两语言同步删）；**E-STK-6 仅 install 遇库内 `local` 同名（`srv.stacks.installNameTaken`/`cli.stack.installNameTaken`）与 adopt 库内同名（`cli.stack.adoptNameTaken`）**；同步 §2.3 E-STK-1/6 行、D-SM-10.3、D-SM-11 短句表、D-SM-17.2 断言 | D-SM-10.3、D-SM-11 短句表、§2.3、D-SM-17.2 |
| F-4（阻断） | 孵化向导 `CatalogRowVm`（`IncubateWizard.xaml.cs:17-38`）改为按 catalog 条目 `origin` 取文案：`engine→AddWiz.LegacyStack`（新键 `{n1} · 旧版内置`/`{n1} · legacy built-in`）、`library`（及缺省）→ `AddWiz.BundledStack`（**改值**为 `{n1} · 本地栈库`/`{n1} · local stack library`）；P5-D7（`Program.cs:7368-7384`）改为按 origin 自算期望键；`cli.list.legend`（`zh-CN.js:42`/`en.js:42`）与 `cli.check.c07.assetMissing`（`zh-CN.js:203`/`en.js:203`）纳入 D-SM-11 改键表（`cli.list.legend` 明确 `#`=旧版内置、库/项目条目无标记见 `--json` `origin/location`；`renderList` `:74` 标记逻辑不变，只改 legend）；WinUI 文案计数重算：**62 新 + 5 改 = 67 行、66 条不在快照、白名单追加 65、585 键** | D-SM-11 短句表、D-SM-13.6、D-SM-15、D-SM-16、D-SM-17.4、§0.4 |
| F-5（需修） | 旧段依赖映射改正：F2/I-8/K 用 `node-nestjs-mongo`（`:2377,2461,2481` + K `:2714…`）、**S 段用 `vue3-engine`**（`:4651-4654,5167`）、P5-D/E/G 用 `react-vite-web`、P6 用 `vue3-engine`（`:8773,9054`）、PM 用 `node-nestjs-mongo`（`:10229`）；P5-G4 空态改为「把 `<isoHome>\.ai-project-engine\stacks` rename 为 `stacks.bak-p5g4` → 建空 `stacks` → 刷新断言 `PageStacks.Empty` → 还原 `stacks.bak-p5g4` → 再刷新」（进程内 HOME 固定 `:1510-1516`，不能换 home；保住 P6/PM 复用夹具）；`p5-smoke-std` 写明三个文件均含一级标题、`SKILL.md` 含指向 `backend-01-architecture.md` 的相对链接（默认模板 `stack-scaffold.js:75-93` 无链接；供 `Program.cs:7217-7235` P5-C13） | D-SM-17.4 |
| F-6（需修） | `/api/engine/catalog` 改与 `/profiles` 同一 `origin` 值域 **`library\|engine`**（`location=legacy→origin=engine`），另出 `location:'library'\|'legacy'` 区分；§2.1 `origin` 行注明两处共用、§3.1 与 D-SM-11.2 同步，§7.1 G1-07 成立 | §2.1、D-SM-11.2、§3.1、D-SM-17.3 |
| F-7（需修） | 崩溃恢复增加待提交标记 `.staging/new-<name>.json` 并分情况：有标记→目标与标记相符则**补提交元数据**（覆盖「暂存 rename 成目标、installed.json 未写」窗口）、不符则回滚旧备份；无标记有备份→按 `installed.json` 对账（相符清备份、不符回滚）；无标记无备份不动目标；恢复后才清 >1h 残留；`stack-store.test.js` 增四例（含本窗口补提交与回滚） | D-SM-7 布局、D-SM-8.4/5、D-SM-17.2、§5 风险 |
| F-8（需修） | D-SM-11.4 的 400 列表移除 E-STK-7/10（仅留 1/2/3/4/5/6/8/9/14/15、E-DOC-2/3），明确 **E-STK-7→404**（`srv.stacks.notFound`/`srv.stacks.notInstalled`）、**E-STK-10→404**（`srv.market.notFound`）；§2.3 E-STK-4 新含义补「`remove` 遇 `source:'legacy'` → E-STK-4/`cli.stack.legacyReadOnly`」 | D-SM-11.4、§2.3 |

### 7.5 对 Gate 1 复核记录 v2（F-5/F-7 与三条建议）的逐条回应（v1.3）

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| F-7（阻断） | 写入顺序改为「先 rename 旧目标到 `.staging/old-<name>-<ts>` → 原子写 `.staging/new-<name>.json` 待提交标记（schemaVersion/name/hadOld/oldDir/new 完整条目含 version 与 files 指纹/oldVersion/pid/ts）→ rename 暂存为目标 → 原子写 `installed.json` → 删 `old-*`/标记」；恢复表逐状态定死：无标记+目标缺失+`old-*`→restore；标记+目标缺失+`old-*`→restore+删标记；标记+目标存在+`old-*`→用 marker 的 new entry 与 `installed.json` 比对，已提交删 `old-*`/标记、未提交删新目标+restore `old-*`+删标记；标记+目标存在+无 `old-*`→**绝不删目标**（匹配标记则补提交 `installed.json`，否则保留目标只删标记）；无标记+目标存在+`old-*`→不删目标、备份按 >1h 清理（含无当前条目不换回备份）；无标记+目标缺失/存在无备份→仅清 >1h 暂存；恢复在锁内先于所有写入/清理、幂等、`installed.json` 损坏时不做依赖元数据的删除并拒绝写 E-STK-8。D-SM-17.2 扩为 10 个崩溃用例（含复核点名两窗口、新装补提交、更新回滚/提交、孤儿备份、>1h 时序）并断言二次恢复幂等 | D-SM-7.2、D-SM-8.4/5、D-SM-17.2、§5 风险 |
| F-5（阻断） | 明确 G4 只 rename `<isoHome>\.ai-project-engine\stacks` 为 `stacks.bak-p5g4` + 建空库断言空态（API `stacks:[]`/`stacksDir` + UI `PageStacks.Empty`/无 `StacksGrid`/有 `StacksNewBtn`）→ 删除空目录并 rename 还原 + 再刷新断言三夹具与网格回来（try/finally 防丢）；**G4 不再建 `_emptyEngine`/不改 `settings.engineRoot`**。G5 自建坏引擎根：复制 manifest/cli 包/lib → `PUT settings {engineRoot:_emptyEngine}` 200（断言 effectiveRoot）→ 删 `engine/cli/package.json` → `PUT settings {theme}` 200 → 直连 `GET /api/stacks` 503 → UI 断言 EngineDown + 服务端短句 + 去设置链接（原四步断言保留）。G6 沿用失败态（文案改值后仍由 resw 自算）；G7 `PUT engineRoot:null` 还原发布根 + 断言本地库三夹具/`p5-smoke-*` 完好/`stacksDir` 回隔离 home 库 + 网格回屏 + 清 `_emptyEngine`。P5-G2 官方只读与 G3 本地自建可编辑落为具体断言，`SeedHomeStacks()` 钉死 `react-vite-web` 为 `installed.json source:'official'` 夹具（repo/version/files/profile 元数据）另两枚 `local`；P5-D11/12/14 统一用 `react-vite-web`，`p5-smoke-std` 专供 C 段与 G3，消除二选一 | D-SM-17.4（旧段播种 / P5 夹具路径改写）、D-SM-17.3、§7.4 历史保留 |
| 建议-1（非阻断） | 接受改值：`AddWiz.CatalogEmpty`→「本地栈库为空或不可读{n1}」/「The local stack library is empty or unreadable{n1}」；`AddWiz.CatalogFailed`→「本地栈库读取失败：{n1}」/「Failed to read the local stack library: {n1}」（去内置后 catalog 源为本地栈库+legacy，旧「引擎目录」失实；P5-G6 驱动读 resw 自动跟随）。重算：62 新 + 7 改 = 69 行、68 条 zh 不在快照、19→21 条占位符键、白名单追加 65→67、键数仍 530-7+62=585 | D-SM-15.1/2、D-SM-16、§3.4、D-SM-17.1/6、§4、§7.2、§0.5-1 |
| 建议-2（非阻断） | `cli.usage` 纳入 D-SM-11 短句改键表：仅改 `stack <verb> [name]` 段（新七动词 + 本地栈库/广场语义、`forget` 弃用别名）与 `use --stacks` 一句（「引擎随发栈」→「项目仓、本地栈库或旧版内置」），其余逐字保留；zh/en 成对 | D-SM-11 短句表 |
| 建议-3（非阻断） | §7.1 G1-09 证据更新为「更新记录有 v1.0–v1.3」；更新记录加 v1.3 行；§7.3/§7.4 历史保留不改 | §7.1 G1-09、更新记录 |

### 7.6 对 Gate 1 复核记录 v3（R-1~R-10）的逐条回应（v1.4）

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| R-1（阻断） | 采用推荐方案：`validateRoot`（`core.js:31-41`）除 `.claude/`、`profiles/` 外接受 `engine-manifest.json` 作为引擎根标志（与 `engineSelfRoot()`、`engine.js validateEngineRoot` 一致）；不把 `.claude/**` 塞进发布闭包（避免拷给用户 agent/command/skill 与扩闭包面），也不只改夹具（保住 engine-root 作纯引擎态项目与旧注册项语义）。同步改 `core.js:29-30` 注释、`server.js:247` 注释、`cli.root.notEngineRepo` zh/en 文案（D-SM-11 表）、`engine/cli/README.md:18`、`engine/gui/README.md:46,47,58`、`cli.test.js:50-60` 单测（无效根仍 `RootError` 且文案含 `engine-manifest.json`；仅 manifest 的根通过且 `profilesDirExists:false`）。`EngineGuiWinUI.csproj:79-85` 删 `:85` 的 `profiles/**` 后不新增 `.claude/**`（manifest 本已拷）；F1（`:812-818`）、P3 F1 回退（`:3518-3526`）、P6-B0（`:8754-8764`）、M-6 改绑（`:3286-3293`）、P5-A2（`:6606-6626`）继续用 engine-root 作 fixture；已写入 D-SM-6.1/2/5、D-SM-16、D-SM-17.2/17.4、§3.4、§5，反向验证 ⑩ 覆盖 | D-SM-6.1/2/5、D-SM-11 表、D-SM-16、D-SM-17.2/4、§3.4、§5 |
| R-2（阻断） | 保留 P5 项目夹具：`P5-A2` 按 root 找 `smoke-proj`（全量复用 F1；`p5only` 用 `POST /api/projects {root:_engineRootDir, note:"smoke-proj"}` 补注册），赋 `_f1Id`/`_f1Root` 并登记 `Roots`，断言注册成功、`_f1Id` 非空、`GET /api/stacks` 200、`engine.stacksDir` 指向隔离 home 库（不再断言 `engine.projectId` 非空）；`p5only` 下 `GoAddPage()` 的 `ListReady()` 等 `CardId(_f1Id)` 有值，P5-D1 及后续仍绿。`_f1Id` 赋值来源写清：全量=F1（`:812-818`）、p3only=P3 F1 回退（`:3518-3526`）、p5only=P5-A2（`:6606-6626`）；`p6-pure` 用 `_p6PureId`。P5-C7/C8 等去 `_p5EngProjId` 依赖 | D-SM-17.4（引擎根 fixture、P5-A2/C7）、反向验证 ⑪ |
| R-3（阻断） | `P5-C4`（`Program.cs:6827-6848`）期望按 D-SM-12.2/13.1 的 `StackCardVm.BuildChips` 顺序自算：layers → EnvChip → AssetCounts → AuthorChip（author 非空才加）→ VersionChip → 来源芯片。`p5-smoke-std` 固定为 `[backend]`、`env 0`、`规则 1 · 技能 1 · 代理 0`（按回读 assets）、作者芯片（`profile.author`/API `author` 非空才出现；来源本机 `git config user.name`，`installed.json` 无 author 字段）、`v0.1.0`、`本地自建`（source local）。P5-B6 为子集检查、只增不减，可不动；新芯片覆盖由 SM-01 与 C4 负责。D-SM-12.2/13.1 补顺序说明，反向验证 ⑫ 覆盖 | D-SM-12.2、D-SM-13.1、D-SM-17.4（P5-C4）、反向验证 ⑫ |
| R-4（阻断） | D-SM-17.2 测试改写清单加入 `engine/cli/test/yaml.test.js`：`:11,:31` 两例不再读仓库 `profiles/`，改固定夹具 `engine/cli/test/fixtures/yaml/{node-nestjs-mongo,vue3-engine}.yaml`（或 `mkdtemp` 临时 `profile.yaml`）走 `yaml.parseFile`，保留流式数组、引号值、键后注释/尾注释、assets 数组断言；`:75` 的 `engine/INDEX.md` frontmatter 用例不动 | D-SM-17.2、§3.4、§4 |
| R-5（可选，已采纳） | `SafeProfiles()`（`:6133-6136`）改列 `_stacksDir` 下非 `.` 开头且含 `profile.yaml` 的目录（排除 `.tmp/`、`.staging/`；`.lock`/`installed.json` 非目录不计），P5-A3 基线与收尾按此比较，`added.All(p5-smoke-)` 不被 stack-store 初始化目录误伤 | D-SM-17.4（库路径与 P5-A2 段） |
| R-6（可选，已采纳） | 写明逻辑前缀剥离映射：`GET /api/stacks/:name` 的 `files` 仍为 `profiles/<name>/<rel>`；磁盘读取经 `P5LibraryPath(logicalRel)` 剥掉 `profiles/` 前缀再拼 `_stacksDir`（`profiles/p5-smoke-std/rules/backend-rules.md` → `<stacks>\p5-smoke-std\rules\backend-rules.md`），覆盖 `P5FirstHeading`（`:6893,7219-7220,7239`）与夹具删/追加路径（`:6636-6642,7777,7871-7872`）；C15 消息中的逻辑路径不变 | D-SM-17.4（库路径与 P5-A2 段） |
| R-7（可选，已采纳） | 明确 `stack-scaffold.js:129-131` 默认只生成 `profile.yaml`、`rules/backend-rules.md`、`skills/stack-specs/SKILL.md`，不含 `backend-01-architecture.md`；驱动创建 `p5-smoke-std` 后自建 `skills/stack-specs/backend-01-architecture.md`（含一级标题）并把相对链接写入/追加到 `SKILL.md`（经 `PUT /api/stacks/p5-smoke-std/file` 或直接写盘），再跑 P5-C1/C4/C13；`FirstStack()` 三文件条件命中 `p5-smoke-std` | D-SM-17.4（p5-smoke-std 内容规格） |
| R-8（可选，已采纳） | 把 P5-D7 的 legacy 括号改为 `origin:'engine'`：catalog 条目 `origin:'library'` → `AddWiz.BundledStack`（新值=本地栈库）、`origin:'engine'` → `AddWiz.LegacyStack`（旧版内置），与 D-SM-13.6/§2.1 一致；`Program.cs:7368-7384` 与旧段 UI 期望段同步改写 | D-SM-17.4（P5 夹具/旧段 UI 期望）、D-SM-13.6 |
| R-9（可选，已采纳） | 修正表述：`StartShell` 重启回原隔离 home 的段（P6-B 起、PM、以及不换 home 的语言切换重启）复用同一隔离 home 与夹具；P6-A 用独立 `_homeEn`（`:8463,8531-8539` 每次清空重建）且不使用栈夹具，UC-13/14 用 `home13`/`home14`（`:13126-13134,13176-13188`），不依赖播种夹具 | D-SM-17.4（旧段夹具栈播种） |
| R-10（可选，已采纳） | D-SM-8.4 把显式错误路径与崩溃恢复表分开：step 1~4 失败清理暂存/已写标记、有 `O` 则还原回 `T`、`installed.json` 不动；step 5 失败——新装（无 `O`）删 `T` 与 `M`、**不补提交**、`installed.json` 不动，更新（有 `O`）删 `T`、还原 `O`→`T`、删 `M`、旧条目保持；step 6 清理失败保留已提交新态、只尽力删 `O`/`M` 并记 warning。只有崩溃恢复路径才允许未提交且无 `O` 且 `matchesNew` 真时补提交 `installed.json`。D-SM-17.2 补显式错误用例、§5 风险行同步 | D-SM-8.4、D-SM-17.2、§5 风险 |

> 计数与范围：v1.4 仅改设计文档本文件；D-SM-15 WinUI 串表未改（69 行/62 新/7 改、68 条不在快照、21 占位符、白名单追加 67、530→585 键不变）；D-SM-11 仅新增 `cli.root.notEngineRepo` 既有键改值行（CLI 字典，不计 WinUI 键数）；R-11 复核通过项保持。

### 7.7 对 Gate 1 复核记录 v4（R-1 回归）的逐条回应（v1.5）

| 编号 | 怎么改的 | 落点 |
|------|---------|------|
| R-1 回归（阻断） | 复核 v4 唯一阻断：`engine/gui/test/gui.test.js:44-47` 断言 `bad.data.error.includes('不是引擎仓')`，但 v1.4 把 `cli.root.notEngineRepo` 文案改成「不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）」不含旧子串，且 D-SM-17.2/17.3 未列该改写；本版在 D-SM-17.3 既有 GUI 测试改写清单补 `gui.test.js:44-47`，改为断言新文案口径（含 `不是项目仓或引擎根` 且含 `engine-manifest.json`；`server.js` 400 仍透出 `RootError` 原文）；同时核对 CLI/GUI 无其它旧子串断言（`grep "不是引擎仓"` 仅此一处测试引用，`engine/cli/test/cli.test.js` 的坏根断言按 v1.4 R-1 改为 `engine-manifest.json` 新口径）；反向验证 ⑩ 不变 | D-SM-17.3、D-SM-6 R-1、§7.2、更新记录 |

> 计数与范围：v1.5 仅补 `gui.test.js:44-47` 一处测试改写清单（设计文档本文件）；D-SM-15 WinUI 串表、D-SM-11 `cli.root.notEngineRepo` 改值与 530→585 键数口径均不变。

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-12-25 | 初稿：D0 定案与 7 条用户定案、入口假设复核、场景 S-SM-1~18、考古结论（带行号）、D-SM-1~18 决策（独立栈仓/元数据/CI 与兼容/15 栈迁移/引擎仓与 core 改造/本地栈库/下载安装更新协议/删除与关联校验/CLI 与 /stack/服务端 API 与短句/WinUI 两段式与广场详情/详情与删除/缺栈与一键安装/WinUI 文案与白名单/打包发版与 DR-03 文档同步/验证计划与冒烟 SM 段/风险边界）、枚举与状态机、API 与 AutomationId 规格、Gate 1 设计侧自检与实跑记录、待定 Q1~Q18 |
| v1.1 | 2026-12-25 | 按 Gate 1 报告（WARN，`01-gate1-report.md`）的 W-1~W-13 与 I-1~I-6 逐条修订：纳入工作流模式 `pipeline-generic.dwf.ts` RESOLVER 与 `05-workflow-adapter.md:84`（W-1）；WinUI 冒烟旧段夹具栈播种与 P5 路径/反向验证拆分（W-2）；`cli.test.js:50-60` 与 CLI 测试 home/registry 隔离（W-3）；迁移删 `.gitkeep`、96 文件 444,230 字节（W-4）；扩展名统一 `.md/.yaml/.json`（W-5）；向导空库 E-WIZ-4 守卫（W-6）；`RemoveBlockedMsg` 同源与 4 个新键落点、删 `UpdateAvailableChip`（W-7）；短句键名统一与 E-STK-1 i18n（W-8）；枚举 `location/source/origin` 与 `mixed`/`minEngineVerdict`（W-9）；website 生成物事实与文档清单补齐、栈仓 DR-02 徽章（W-10）；崩溃恢复、CLI 不依赖 `validateRoot`、legacy 更新 400（W-11）；`/^E-STK-\d+$/` 与 JSON 错误出口（W-12）；无 CJK/全角表述与计数统一为 61 新/65 行/63 白名单/584 键（W-13）；行号、体量数字、docs 树边界、E-STK-7 问句、`--stack-version` 提示等 I-1~I-6 全部并入；新增 §7.3 逐条回应。不含任何代码/仓库/迁移改动 |
| v1.2 | 2026-12-26 | 按 Gate 1 复核记录（FAIL，`01-gate1-recheck.md`）F-1~F-8 逐条修订（回应见 §7.4）：`node-nestjs-mongo` 夹具 `requires_env:[BACKEND_ROOT]`（F-1）；`MutedPart` 三分支使 `Activate.OriginLibrary` 有落点、补冒烟 `Muted()`/L-1 改写（F-2）；E-STK-1 仅 scaffold、E-STK-6 仅 install/adopt，删 `cli.stack.scaffoldNameTaken`、加 `cli.stack.installNameTaken`/改写 `cli.stack.adoptNameTaken`（F-3）；`AddWiz.BundledStack` 改值 + 新增 `AddWiz.LegacyStack`、`IncubateWizard.CatalogRowVm` 按 origin、P5-D7 改写、`cli.list.legend` 与 `cli.check.c07.assetMissing` 改键、计数重算为 62 新+5 改/67 行/65 白名单/585 键（F-4）；修正旧段映射、P5-G4 空态 rename 还原法、`p5-smoke-std` 含相对链接（F-5）；catalog `origin` 统一 `library|engine`（F-6）；崩溃恢复加 `new-<name>.json` 补提交/回滚与四例测试（F-7）；400 列表移除 E-STK-7/10 并补 legacy remove E-STK-4（F-8）。不含任何代码/仓库/迁移改动 |
| v1.3 | 2026-12-26 | 按 Gate 1 复核记录 v2（FAIL，`01-gate1-recheck-v2.md`）的 F-5/F-7 与三条非阻断建议修订（回应见 §7.5）：F-7 重排写入顺序为「先备份旧目标→写标记→换入→写元数据→清」、补 marker 字段与逐状态恢复/幂等/原子写/锁规则、D-SM-17.2 扩为 10 个崩溃用例；F-5 明确 G4 只 rename 库目录并还原、G5 自建坏引擎根触发 503、G6 沿用、G7 完整还原并校验夹具，P5-G2 官方只读用 `react-vite-web`（`SeedHomeStacks` 钉死 official）/G3 本地自建可编辑，P5-D11/12 统一 `react-vite-web` 消除二选一；建议 1 改 `AddWiz.CatalogEmpty`/`CatalogFailed` 文案并重算为 62 新+7 改/69 行/68 不在快照/67 白名单/21 占位符/585 键；建议 2 `cli.usage` 纳入 D-SM-11 改键表；建议 3 更新 G1-09 与 changelog。§7.3/§7.4 历史保留。不含任何代码/仓库/迁移改动 |
| v1.4 | 2026-12-26 | 按 Gate 1 复核记录 v3（FAIL，`01-gate1-recheck-v3.md`）的 R-1~R-10 修订（回应见 §7.6）：R-1 `validateRoot` 接受 `engine-manifest.json` 作为引擎根标志（同步 `cli.root.notEngineRepo` 文案/注释/单测/README），F1/P3 回退/P6-B0/M-6/P5-A2 继续用 engine-root 作纯引擎态项目 fixture，发布闭包不新增 `.claude/**`；R-2 P5-A2 保留 engine-root 注册并赋 `_f1Id`，`p5only` 仍绿（`_f1Id` 来源全量 F1/p3only P3/p5only P5-A2）；R-3 P5-C4 芯片按 D-SM-12.2/13.1 顺序精确改写（p5-smoke-std：backend/env 0/规则1·技能1·代理0/作者有才加/v0.1.0/本地自建），B6 子集不动；R-4 `yaml.test.js` 两例改固定/临时夹具（保留流式数组/引号/键后注释断言）；R-5 `SafeProfiles()` 只列非点开头且含 `profile.yaml` 的库目录（排除 `.tmp/.staging`）；R-6 写明逻辑 `profiles/<name>/` 前缀剥离到库目录的映射；R-7 `p5-smoke-std` 驱动自建 `backend-01-architecture.md` 并写相对链接；R-8 P5-D7 改为 `origin:'engine'`；R-9 修正 StartShell home 复用表述（P6-A 用 `_homeEn`、UC-13/14 用 `home13/home14`）；R-10 D-SM-8.4 区分显式错误回退（新装 step5 失败不补提交）与崩溃恢复补提交；反向验证新增 ⑩⑪⑫。WinUI 计数不变（69 行/67 白名单/585 键）。§7.3/§7.4/§7.5 历史保留。不含任何代码/仓库/迁移改动 |
| v1.5 | 2026-12-26 | 按 Gate 1 复核记录 v4（FAIL，`01-gate1-recheck-v4.md`）唯一阻断项修订（回应见 §7.7）：`engine/gui/test/gui.test.js:44-47` 的旧子串断言 `bad.data.error.includes('不是引擎仓')` 随 `cli.root.notEngineRepo` 文案改值，补进 D-SM-17.3 改写清单改为新口径（含 `不是项目仓或引擎根` 且含 `engine-manifest.json`）；核对仓库内无其它旧子串测试引用；G1-09 更新记录范围改 v1.0–v1.5。WinUI 计数不变（69 行/62 新/7 改、67 白名单、585 键）。不含任何代码/仓库/迁移改动 |
