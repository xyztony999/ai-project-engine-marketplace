# Gate 1 验证报告 — 设计→代码门控

> 📎 **参考示例（demo）——全文级声明**：本报告正文中出现的仓库名/所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）、测试栈名（`demo-stack`、`p5-smoke-*` 等）、版本号（`0.1.0`、`1.2612.3`、`9.9.9` 等）、示例路径与命令行片段一律是公开常量、中性示例或占位说明，只用于指称设计里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-stack-market（独立技术栈仓库 · 技术栈广场 · 本地用户栈库；目标版本 v1.2612.3） |
| 检查对象 | `engine/design/engine-stack-market/00-decisions.md` v1.0（2026-12-25，925 行） |
| 检查时间 | 2026-12-25 |
| 执行者 | Gate 1 检查员（只读核对；未改设计文档与任何源码，仅新增本报告） |
| 编号源 | `.claude/rules/engine-rules.md:34-44` 的 G1-01~G1-11（唯一编号源）；执行方式按 `.claude/skills/validation/SKILL.md`「Gate 1」节 |
| **判定** | **WARN**（无 CRITICAL 阻断；13 条建议项 W-1~W-13 + 6 条提示 I-1~I-6，见 §1 / §4 / §5） |

## 0. Profile 绑定（SKILL 第 0 步）

实读 `.claude/settings.json`：`env.ACTIVE_PROFILE=""`、`env.ACTIVE_STACKS=""` → 未激活 profile。按 SKILL「未激活 → Gate 1 可对裸工作区执行」处理：检查项 = 引擎机制规则（ER/GR + G1-01~G1-11），无栈级/业务级规则可叠加。`git status --short` 实跑：` M engine/INDEX.md` + `?? engine/design/engine-stack-market/`（设计目录仅含 `00-decisions.md`，本报告为新增文件；`engine/INDEX.md` 未触碰）。

## 1. 结论先行

设计主体扎实：用户 7 条定案逐条落到 §0.1 与 D-SM-1~D-SM-18（独立 public MIT 栈仓、15 栈迁移、本地栈库 `%USERPROFILE%\.ai-project-engine\stacks\`、广场按需安装、缺栈提示/一键安装、真删+二次确认+关联拒绝、WinUI + CLI + `/stack` 同步）；与真实代码对照，绝大多数字段/行号/接口/串表键/文案口径能对上；66 条 WinUI 文案（62 新 + 4 改）的占位符、白名单数量、R4/R14 预检、530→585 键数我逐项脚本复核通过。**但还有 13 条建议项需要用户确认后进实现**，其中前 4 条属于「照字面实现会坏/会漏」的硬问题：

| 编号 | 级别 | 一句话 |
|------|------|--------|
| W-1 | WARN | 工作流模式通用运行器 `engine/workflows/pipeline-generic.dwf.ts` 内嵌 RESOLVER 只认 `repo/profiles/<name>` 与 `engine/profiles/<name>`（`:151`）；去内置后本地库里的栈在工作流模式下解析不到 orchestrator/specs/rules（全 null），设计改动/文档/测试清单完全没提它（还有 `engine/05-workflow-adapter.md:84`） |
| W-2 | WARN | WinUI 冒烟不只是 P5：F2/K/S/P5-D·E·G/P6/PM 段大量夹具用真随发栈名（`node-nestjs-mongo`、`vue3-engine`、`react-vite-web`：`Program.cs:2377,2461,2481,4651-4654,5167,7440-7499,7635-7656,7898,8773,9054,10229`）；隔离 home 空库 + 默认空 index stub 时这些段全红，D-SM-17 只给了 P5/SM 夹具计划；反向验证 ①「`--smonly` 下既有 A–N/P3–P6 仍绿」逻辑不成立 |
| W-3 | WARN | CLI 测试漏一处改点：`engine/cli/test/cli.test.js:50-60` 同样断言无 `profiles/` 仓里仍有 `origin==='engine'`；且 `remove` 关联校验读注册表，`registry.js:10-11` 的路径在 require 时由 home 快照决定，设计只给 CLI 测试 `APE_STACKS_DIR` 隔离、没给注册表/冒烟隔离方案 |
| W-4 | WARN | 15 栈里有一个隐藏文件 `profiles/vue3-engine/skills/frontend-specs/.gitkeep`（0 字节）：D-SM-4 文件面只允许 `.md/.yaml/.yml/.json/.txt` 且禁隐藏危险路径，D-SM-5 又要求「原样复制、不改文件字节」+ `validate.mjs` 全绿——两者直接冲突，迁移第 4 步会红 |
| W-5 | WARN | 扩展名白名单两套：栈仓校验允许 `.md/.yaml/.yml/.json/.txt`（D-SM-4③），服务端栈文件端点只支持 `.md/.yaml/.json`（D-SM-11.5）且现有 `/api/stacks/:name` 文件收集正则也只收这三类（`server.js:451`）；将来社区栈放 `.yml/.txt` 装得上却列不出、预览 400 |
| W-6 | WARN | 向导白名单在「本地库为空」（新装默认态）时失效：`server.js:537` 是 `if (catalog.length) { … E-WIZ-4 … }`，空库直接跳过校验，未安装栈名会走到激活失败 200/refused 而不是设计声称的 E-WIZ-4（D-SM-11 第 2 条、测试矩阵都按 E-WIZ-4 写） |
| W-7 | WARN | 新串键落点缺 4 个 + 一处自相矛盾：`StackDetail.RemoveBlockedMsg` 在 D-SM-9.5 说用于 InfoBar、D-SM-13.4 又说 InfoBar 用服务端 `result.error`（照后者该键成死键，R8 直接失败）；`PageStacks.UpdateAvailableChip`、`StackMarket.WindowTitle`、`StackMarket.InstalledNote`、`StackMarket.LoadFailed` 在设计正文没有对应元素/绑定（`WindowTitle` 需像 `StackDetailPage.xaml.cs:41` 重写页面属性）；「每个新键至少一个代码引用点」的自检不成立 |
| W-8 | WARN | 短句键名不一致 + E-STK-1 无 i18n 键：§3.1 表 update 404 写 `srv.stacks.notInstalled`，D-SM-11 逐字表键名是 `srv.market.notInstalled`；D-SM-10 要求把 E-STK-1 文案改为「本地栈库已存在同名栈」，但现行 `engine/gui/lib/stack-scaffold.js:117` 是硬编码中文 `E-STK-1 已存在：${dir}`，D-SM-11 表里没有对应的 `srv.stackScaffold.*` 新键（en 界面继续露中文） |
| W-9 | WARN | 枚举词汇冲突（G1-07）：D-SM-10 `stack list` 的 `source` 取 `local|library|bundled` + 另带 `kind: official|community|local`，而 §2.1 / `/api/stacks` / `installed.json` 的 `source` 取 `official|community|local|legacy`（`local` 在两处含义不同：项目本地栈 vs 自建/纳管进库）；§2.1 没有 `kind`、`bundled`；update 状态表有 `mixed`、§2.1 未列；minEngine 比较结果定义三值而 API 字段是布尔 `compatible` |
| W-10 | WARN | DR-03 清单漏项与一处事实错误：① §0.4 说 `website/content/stacks.md`「已入库」不实——它被 `website/.gitignore:9` 忽略（`website/README.md:49-51` 明示生成物不入库）；② 遗漏需同步的现行文档：`engine/README.md:7` 架构图、`engine/manual/02-concepts.md:21`「引擎仓统一管理」、`engine/05-workflow-adapter.md:84`、`engine/manual/03-commands.md:22` list 图例、`engine/07-profile-command-spec.md:40,66`、`.claude/commands/profile.md:42`（默认 `--stack` = `profiles/` 下全部栈）、`.claude/commands/validate.md:22`、`.claude/commands/feature.md:15`、`engine/cli/README.md:36`（实际明确含 stack 命令说明，设计只写「若含…实读时核对」）；③ 新公开栈仓 README 未列 DR-02 要求的顶部开源 badge（License + CI 徽章） |
| W-11 | WARN | 边界/耐久缺口：① 目录换入在「旧目录 rename 到 `.staging/`」与「暂存 rename 成目标」之间被强杀时，下次写前「清 >1h 残留」会把唯一旧副本删掉而不是先恢复；② CLI `stack list`/`scaffold` 现有实现都先 `core.validateRoot`（`stack.js:98,129`），设计说 `--root` 只影响项目上下文，但没写清在非项目 cwd 下 `list/search/install/update/scaffold` 不依赖项目根（新装首次使用路径）；③ `POST /api/stacks/:name/update` 对 legacy 旧引擎根栈的行为未定义 |
| W-12 | WARN | 现有 `engine-cli.js:262` 是单数字正则 `/^E-STK-\d$/`：新码 E-STK-10~15 不会命中该分支，会落到通用 `cli.err.stack` 退出 2，且 `--json` 下拿不到 `error.code`；与 D-SM-10/§2.3 的退出码表（E-STK-10/15 → 3）冲突。设计列了 `bin/engine-cli.js` 要改，但没点出这条正则约束 |
| W-13 | WARN | 自检表述不实（不违反规则，但会误导实现）：D-SM-15 说 en「纯 ASCII」，实核 18 条 en 值含 em dash（U+2014）、若干含省略号（U+2026）、`StackMarket.Back` 含 `←`（U+2190）；R4 实际只禁 CJK 与 `[\u3000-\u303f\uff01-\uff60]`（`check-res-keys.mjs:94-95`），既有 en `StackDetail.Back` 也是 `← Stack list`，所以规则能过，但「纯 ASCII」写法应改为「无 CJK/全角标点」；§7.2 同段「62 条新 en 值」与「61 条新 en 值规则核对脚本」计数口径不一致（实际 62 新键，其中 1 条命中快照 = 61 原生 + MarketRefresh） |

提示项（不阻塞，见 §5）：I-1 行号漂移清单、I-2 体量数字出入、I-3 项目文档树对库内栈的表现未说明、I-4 E-STK-7 问句等表格小瑕、I-5 `engine/cli/README.md` 与 GUI README 端点表实际现状、I-6 `engine/design` 内旧设计文档不动符合惯例。

## 2. 逐项检查（G1-01 ~ G1-11）

### G1-01 架构文档是否与模块设计一致 — **PASS（附 W-1 / W-2 / W-4 / W-10）**

- 本模块无独立架构文档；设计自含分层与真实工程一致：新增逻辑在 `engine/cli/lib/{stack-store,stack-market,stack,core}.js`、`engine/gui/{server.js,lib/stack-files.js}`、`engine/gui-winui/{Views,ViewModels,Infrastructure}`，与 `engine/gui-winui/README.md:13-130` 既有结构同构（`EngineApi.Stacks.cs` partial 文件、`NavigationRegistry.cs:31-42` 注册方式、`MainWindow.xaml.cs:257-296` 带参导航模式）。
- 与真实源码逐项核对通过（抽样）：`engine-manifest.json:36-50` 恰为 15 个 `profiles/<name>/`、`:52-59` 为 `ownership.project`、`:63` note；`pack.js:20-31`（`:28-29` profiles 映射）、`:33-52`（按 `ownership.engine` 组装）；`copy-tree.js:7` 排除清单含 `target`；`EngineGuiWinUI.csproj:6,65-86`（`:80` cli/package.json、`:85` profiles）；`build-winui.yml:70-71,94-108`；`core.js:31-41,80-96,99-110,115-153,184-212,292-309,313-555,568-600,699-939,967-982,1029-1159,1203-1245`；`stack.js:1-7,59-73,83-92,97-125,128-147,150-186,189-217`；`server.js:22-33,73-84,181-233,299,308-312,329-356,424-487,492-506,509-572,693-704`；`docs.js:73-108,109-160`；`registry.js:10-11`；`engine.js:16`。
- 与 WinUI 对照通过：`StacksPage.xaml:16-160`、`StacksPage.xaml.cs:24-91`、`StacksViewModel.cs:49-140`、`StackDetailPage.xaml:62-263`、`StackDetailPage.xaml.cs:41,75-125,156-163,210-251,482-527`、`StackDetailViewModel.cs:11-64`、`StackWizardDialog.xaml.cs:42-63,97-109`、`StackWizardViewModel.cs:59-89`、`EngineApi.Stacks.cs:19-160`（`:71-133` 五方法）、`EngineApi.cs:15-24,168-190`、`NavigationRegistry.cs:17-42`、`MainWindow.xaml.cs:257-296`、`ProjectDetailPage.xaml:55-120`、`ProjectDetailPage.xaml.cs:249-262`、`ActivateSection.xaml.cs:91-141,178-181`、`ConfirmDialog.xaml.cs:32-41`、`ConfirmDialog.xaml:42-47`（确认钮红前景在 `:46`）。设计引用的样式/控件/接口均存在：`AccentButtonStyle`/`QuietButtonStyle`/`SystemFillColorCriticalBrush`（`StacksPage.xaml:50,153`、`StacksPage.xaml.cs` / `ActivateSection.xaml:115-117`）、`AutomationStackPanel/AutomationGrid/AutomationContentControl`（`Controls/AutomationContainer.cs`）、`StatePanel`（`Controls/StatePanel.xaml.cs`）、`FileViewPane` 含 `CanEdit` setter（`Controls/FileViewPane.xaml.cs:353-357`）、`NativeLauncher.OpenAsync`（`NativeLauncher.cs:26`）、`Services.SetPendingNotice`/`Window`（`Services.cs:15,23,31`）、`PageBase.CaptureState/WindowTitle`（`PageBase.cs:96,100`）。
- 与串表机制对照通过：`check-res-keys.mjs:1-18` 头注、`:113-255` R5/R6 冻结快照、`:128-208` `ZH_NATIVE_ONLY`、`:210-219` `EN_OVERRIDES`（「:211-219」近似）、`:250-252` 冗余判失败、`:328` `KEY_PREFIX`、`:355-369` R9、`:371-391` R14。
- 但**影响面/架构分析有漏项**：工作流模式运行器（W-1）、冒烟旧段真栈依赖（W-2）、`.gitkeep` 与栈仓校验（W-4）、DR-03 文档清单（W-10）。设计「影响面」未包含 `engine/workflows/pipeline-generic.dwf.ts`，不触发 DR-04（无业务域/聚合根/库表变化）。

### G1-02 PRD 是否覆盖所有业务场景和角色 — **PASS（附 W-2 / W-3）**

- 角色：§0.3 `:49` 列本机单使用者 + 插件会话 AI；未来志愿者贡献者由 D-SM-2/D-SM-4/CONTRIBUTING 承载（角色表未单列，可接受）。
- 场景 S-SM-1~S-SM-18（`:51-70`）覆盖：全新用户空库、广场在线/离线/限流/坏数据、安装、更新、详情预览、自建、编辑、只读、删除自建/官方/被引用拒绝、缺栈提示与一键安装、一键安装失败、插件会话缺栈、CLI 全生命周期、英文、旧客户端升级。
- 用户 7 条定案逐条对照落实：
  1. 两段式 + 批次 `engine-stack-market` + 目标 `v1.2612.3` + WARN 也停：文首属性表 `:5-15`、§0.1-1、§7.2 未伪造 Gate 1 报告（`:918`）。
  2. 独立 public MIT 栈仓 / 15 栈迁入 / 引擎仓只留契约模板校验 / 客户端闭包与插件 payload 去 `profiles/**`：D-SM-1/2/4/5/6；15 栈名单与 `engine-manifest.json:36-50` 一致（逐一比对 ✓）；去内置断言落在 D-SM-6/17（`pack` 不含 profiles、`dotnet publish` 的 engine-root 无 profiles、CI 与 smoke.ps1 改断言）。
  3. 本地栈库 `%USERPROFILE%\.ai-project-engine\stacks\`、自建/下载统一、官方不预装、可创建编辑：D-SM-7（路径与 `registry.js:10-11`、`engine.js:16` 同族 `~/.ai-project-engine/`）、D-SM-10/11/13；新建向导落库、编辑只对 local `.md`。
  4. 广场数据/作者：D-SM-2/3（`profile.author/maintainers/tier/version/description`、`stack.min_engine` + 派生 `index.json`）、D-SM-12（作者/维护者/来源/仓库链接）；用户自建作者取 `git config user.name`（`scaffold.js:596-611` 同源，读不到留空，Q8）。
  5. 缺栈迁移：D-SM-14 + D-SM-6（不联网）+ D-SM-10（`/stack` 缺栈排障）；四处入口（项目卡/项目详情/激活区/技术栈页）与 API 字段齐全；发现向导空库 E-WIZ-4 守卫问题（W-6）。
  6. 删除语义：D-SM-9（真删 + 二次确认；官方可重装 `reinstallable:true`、本地 `false`；关联校验拒绝列项目 + 提示解除关联；`local-shadow` 只警告）；GUI `ConfirmDialog`/CLI `--yes`/API `yes:true` 三口径一致。
  7. 范围：D-SM-10（CLI 动词与别名）、D-SM-11（服务端）、D-SM-12/13/14（WinUI）、`/stack` 重写、`codex.js:52`/`dsh-skill.js:61` 文案同步、客户端与插件共用本地库与栈仓。
- 缺口：冒烟/CLI 旧夹具依赖清单不完整（W-2/W-3），但不影响场景定义本身；场景表未单列「本地库为空时孵化向导选栈」的专门一行（由 S-SM-1/S-SM-13 + W-6 兜住）。

### G1-03 API 设计是否完整（路径/请求/响应/错误码） — **WARN（W-5 / W-6 / W-8 / W-12）**

- 已给完整端点表 §3.1 `:743-759`：既有 4 个端点修改（`GET/POST /api/stacks`、`GET /api/stacks/:name`、`GET /api/engine/catalog`、`GET /api/projects/:id/profiles`、`GET /api/overview`、`POST /api/projects/wizard`）与 7 个新端点（`GET/PUT /api/stacks/:name/file`、`POST /api/stacks/:name/remove`、`POST /api/stacks/:name/update`、`GET /api/stack-market`、`GET /api/stack-market/:name`、`GET /api/stack-market/:name/file`、`POST /api/stack-market/install`）；请求/成功响应/错误状态码逐项列出；E-STK-1~15 关系表 §2.3 `:717-737`。
- 外部数据源协议 D-SM-8 `:328-340`：常量、raw URL、UA、无 Authorization/Cookie、超时/重试、index schema 校验、逐文件 size+sha256、路径白名单与段数、单文件/总数/文件数上限、并发 4、原子目录换入、`.lock`、幂等/不降级、`min_engine` 检查（E-STK-14）、60s 进程内缓存、不落盘。与真实环境核对：`raw.githubusercontent.com` 匿名可取公开仓；现有引擎版本三段数字口径与 `RELEASING.md:43` 一致；`APE_STACKS_BASE_URL` 仅测试、回环禁用代理合理；无凭据符合 ER-05。
- 路由冲突分析真实：`server.js:435` `^\/api\/stacks\/([a-z0-9-]+)$` 确实吞 `/api/stacks/market`（仅 GET）；新前缀 `/api/stack-market*` 与 `/api/stacks/:name/{file,update,remove}` 不冲突（`server.js:693-704` 线性匹配，方法+锚点可区分）。
- 删除关联口径 D-SM-9 `:347-365` 清晰：注册表 ∪ `--root`；`active`（settingsStacks/mountsStacks）→ `depends`（已激活业务）→ `mounts`（mounts 记录 src 前缀）；项目本地同名 `local-shadow` 记 warning；不可读记 `unreadable`；拒绝返回结构化 200 `result`（与 `server.js:308-312` 激活 refused 先例一致），CLI exit 2；成功返回 `{status:'removed',name,source,reinstallable,warnings}`。WinUI `EngineApi.SendAsync` 确实只保留 message+status（`EngineApi.cs:168-190`），选用 200 result 绕开错误体丢失的论证成立。
- 缺口与不一致：
  - `srv.stacks.notInstalled` vs `srv.market.notInstalled` 键名不一致（W-8）；
  - E-STK-1 新文案无 i18n 键，现行 `stack-scaffold.js:117` 硬编码中文（W-8）；
  - 扩展名白名单两套（W-5）；
  - 向导空库 `if (catalog.length)` 使 E-WIZ-4 声称不成立（W-6）；
  - CLI 单数字 E-STK 正则（W-12）；
  - `GET /api/stack-market/:name/file` 未明写是否同样按 index `files` 的 size/sha256 做下载校验（D-SM-8 只覆盖 install/update 的逐文件下载），建议在实现前补一句（I-4）；
  - `POST /api/stacks/:name/update` 对 legacy 目标未定义（W-11③）；
  - `--stack-version` 不等于当前复用 E-STK-10（「广场无此栈」）语义偏混（I-4）。

### G1-04 交互设计是否覆盖所有页面类型 — **WARN（W-7 / W-2）**

- 覆盖齐全：列表（已安装段 + 广场段，`StacksPage.xaml:16-160` 改造与新增卡片/筛选/状态区）、详情（已安装详情 `StackDetailPage.xaml:62-263` 去注册面板 + 新增广场详情 `StackMarketDetailPage`）、表单（`StackWizardDialog` 落本地库、搜索框/层筛选）、确认（`ConfirmDialog.ConfirmAsync` `ConfirmDialog.xaml.cs:32-41` + 拒绝面板）、缺栈提示（项目卡/项目详情/激活区/技术栈页四处）。
- AutomationId 清单 §3.2 `:763-778` 与 §3.1 API 字段基本一一对应；布局/无障碍纪律与 `engine/gui-winui/README.md:203-252` 一致（`AutomationGrid/StackPanel/ContentControl` 才有自动化对等项 `:242-243`；`ChipTemplate` 只作 `ContentPresenter.ContentTemplate`、各 Repeater 内联包装模板 `:219-222`；`Tag="{x:Bind …}"` 不靠 DataContext `:216-217`；模板根事件注意 `StacksPage.xaml.cs:54-61` 的 `OriginalSource` 写法）。
- 设计提到的新样式/控件键都存在（见 G1-01）；`FileViewPane.CanEdit` 可置 false（`FileViewPane.xaml.cs:353-357`）；`StacksPage`、`StackDetailPage`、`ProjectDetailPage` 均继承 `PageBase`（`PageBase.cs:96,100` 有可覆盖 `CaptureState/WindowTitle`）。
- 缺口：W-7 的 4 条新键无绑定规格 + `StackDetail.RemoveBlockedMsg` 两处说法冲突；`PageStacks.UpdateAvailableChip` 与「已安装段不拉广场（Q11）」互斥（已安装段没有可显示该芯片的数据来源，除非卡片直接显示「有更新」需要新接口字段）；`StackMarketDetailPage` 的失败态主文案键（应为 `StackMarket.LoadFailed`）未在 D-SM-12.4 指定；冒烟旧段夹具未覆盖（W-2）。

### G1-05 API 字段与交互规格字段是否对齐 — **PASS（附 W-7 / W-8 / I-3）**

- `StackSummary+`（§3.1 `:761`）↔ 已安装卡芯片（作者/版本/来源/使用方）：字段齐；`StackDetail+`（`:747`）↔ 详情芯片/文件/复制路径（`dir`）；`MarketStack`（`:752-753`）↔ 广场卡（`installed/installedVersion/updateAvailable/compatible`）与详情（`path/repoUrl/files`）；`missing`（`:745`）↔ 技术栈页缺栈面板；`missingStacks`（`:756-757`）↔ 项目卡/详情/激活区；`POST /api/stack-market/install` result ↔ toast（`status`/`usedBy`）。占位符 `{n1}`/`{n2}`/`{n3}` 与 UI 代入顺序一致（已按 66 行表复核）。
- 小出入：服务端短句键名 `srv.stacks.notInstalled` vs `srv.market.notInstalled`（W-8）；`RemoveBlockedMsg` vs `result.error`（W-7）；`/api/stacks` 的 `source` 与 CLI list 的 `source/kind` 两套词表（W-9）；项目文档树 `docs.docTree` 仍只从 `root/profiles/<name>` 收链内栈文档（`docs.js:94-103`），本地库栈激活后该分区会没有文件——设计未说明这是预期收缩还是应改读库（I-3）。

### G1-06 状态机定义是否完整（状态/流转/触发条件） — **PASS（附 W-11 / I-4）**

- §2.2 `:709-715` 五组流程均给状态与触发：广场按钮（未装→安装中→已安装/失败；旧版→更新中→已安装/失败；`incompatible` 禁用+提示）、删除流程（可删→确认→执行中→removed/refused/error，取消/Esc 不动）、缺栈提示（非空→安装中→成功刷新/失败恢复）、激活区（三态不变 + 安装后重取 `/profiles`）、CLI stack（参数→锁/环境→lib→输出→退出码 0/2/3）。
- 与真实枚举/组件吻合：`ProjectChange { Overview, ActivationOff }`（`ProjectDetailViewModel.cs:14`）确有扩展点；`ConfirmDialog` 取消/Esc 语义与 `ConfirmDialog.xaml.cs:32-41` 一致；`StatePanel` 三态（`StacksPage.xaml.cs:45-51`）可复用；`FileViewPane` 编辑/取消确认已有（`StackDetailPage.xaml.cs:233-248`）。
- 边界未说明：下载/换入中被强杀后的恢复状态（W-11①）、legacy 栈在 update 流程里的状态（W-11③）、非项目 cwd 下 CLI 库操作（W-11②）。

### G1-07 枚举定义是否统一且无冲突 — **WARN（W-9）**

- §2.1 `:690-705` 列出 `source`（4 值）、`origin`（3 值）、`tier`（2 值）、`minEngine` 比较结果（3 值）、install/update/remove status、关联 why、警告 why、缺失 why、删除确认按钮；与 D-SM-15 文案键成对；E-STK-1~15 无重号（§2.3）。
- 冲突在「同一字段名两套值域」：`source` 在库/API/installed.json 是 `official|community|local|legacy`（§2.1），在 CLI `stack list`（D-SM-10 `:378`）是 `local|library|bundled` 并额外带 `kind`；`origin` 又在 `/profiles` 里把 legacy 映射回 `engine`（§2.1 `:696`）。D-SM-17 测试清单也按 `source library/local/bundled` 写。另 update CLI status 有 `mixed`（`:381`）未进 §2.1；`minEngine` 三值 vs API 布尔 `compatible`（D-SM-4 `:254`、§3.1 `:752`）。建议：要么统一为 `source`（official/community/local/legacy）+ `origin`（project/library/engine），CLI 也照此输出（`library` 是位置不是来源）；要么在 §2.1 显式分字段（`location` + `kind`）并列出全部取值。

### G1-08 接口路径是否符合规范（/domain/resource/action） — **PASS（按本项目本机服务约定）**

- 本项目不是 DDD `/domain/resource/action` 业务服务；本机服务现行约定是 `/api/<resource>[/:id][/<action>]`（`server.js:235-667`）。新路径 `/api/stack-market`、`/api/stack-market/:name`、`/api/stack-market/:name/file`、`/api/stack-market/install`、`/api/stacks/:name/{file,update,remove}` 与既有 `/api/projects/:id/{profiles,sync,off}` 风格一致，且用 `/api/stack-market*` 避开 `:name` 正则吞并（`server.js:435`），无冲突。外部 raw 地址为固定公开形态。故按项目约定判通过；若严格套 DDD 三级路径规则，本项可记 N/A。

### G1-09 设计文档 changelog 是否已填写 — **PASS（附 W-13）**

- 文末「更新记录」`:921-925` 有 v1.0 行，日期 2026-12-25 与文首属性表 `:10` 一致，说明列全 D-SM-1~18/枚举/API/AutomationId/自检/实跑/Q1~18。文档头另有 📎 全文级参考示例（demo）声明 `:3`（ER-02）。自检表述两处不实见 W-13，不影响 changelog 本身。

### G1-10 状态索引模块状态是否已更新 — **PASS（附注：主会话回写 Gate 1 结论）**

- `engine/INDEX.md:160-164` 已登记 `id: engine-stack-market`、`path`、`status: partial`、note 含 D0 定案与两段式；note 末句仍为「第一段设计待启动」（`engine/INDEX.md:164`）。设计明确不修改 `engine/INDEX.md`（`:15,634`），本次检查按要求未触碰；**主会话需在 Gate 1 后把判定与结论写回该条目**。

### G1-11 跨阶段模型一致性（API 领域对象 ↔ D2 领域模型；PageSpec Action ↔ API 接口） — **PASS**

- 本模块无 D2 领域模型/库表/PageSpec（短决策文档；不触发 DR-04）；跨阶段一致性等价于「交互动作 ↔ API 端点 ↔ DTO 字段 ↔ 串表键」可对上：搜索/层筛在客户端本地过滤（数据源 `GET /api/stack-market`）；安装/更新 → `POST /api/stack-market/install`（或显式 `POST /api/stacks/:name/update`）；删除 → `POST /api/stacks/:name/remove`；一次安装 → 同一 install 端点；打开仓库 → `NativeLauncher.OpenAsync` + `repoUrl`；跳项目 → 既有 `ProjectNavState`/`NavigateToProject`；文件 → `GET/PUT /api/stacks/:name/file`、`GET /api/stack-market/:name/file`；CLI 动词与 API 共享 `stack-store/stack-market/stack` lib。唯一需一致化的是 W-7/W-8/W-9 的键名/词表问题。

## 3. 用户定案与入口假设逐条核对（必查 1 / 2 结果）

1. **用户 7 条定案**：全部有落点（见 G1-02 逐条）；「客户端与插件共用本地栈库」三条路径都通过 `os.homedir()`（`registry.js:10`、`engine.js:16`、设计 `libraryRoot()`），`APE_STACKS_DIR` 仅测试/多环境覆盖。
2. **代码对照**：所有被引用的文件/函数/接口/样式键/串表键/冒烟段均存在（细节见 G1-01 与 §5 漂移清单）；core 解析三层优先级（项目 → 本地库 → legacy）覆盖 doctor（`core.js:315` manifests、`:259` `srcRootFor`、D-05/D-08）、check（`:701/:867` + `existsInEither`）、activate（`:1041,1058,1072,1083,1115` + `srcRootFor`）、sync（`:1216-1218`）、overview/listProfiles（`:570,586`）链路，方案可行；**未覆盖到工作流运行器自带解析器（W-1）与冒烟旧段（W-2）**。
3. **下载/安全/离线/迁移**：raw + 逐文件 sha256 + 路径白名单 + 原子换入 + `wx` 锁 + 离线已安装列表可用 + 不落盘缓存，方案可落地；迁移冲突见 W-4，扩展名见 W-5，崩溃边角见 W-11，向导空库见 W-6。
4. **删除关联校验**：`findAssociations` 口径清晰、refused 结构/文案/exit code 自洽（除 W-12 的正则与 W-7 的 InfoBar 文案冲突）；`scaffold/adopt/forget` 新语义（落本地库/真删别名）与旧 `forget` 归档的语义变化已在 Q16 与 `/stack` 重写中说明；`adopt` 保留 `.archived/` 备份、链内占用 refused 与现行 `stack.js:150-186` 一致；自建栈编辑只开放 `.md`、`profile.yaml` 只读是明确产品边界（用户如需改 layers/env 需重建或手改文件，建议手册写明）。
5. **交互与文案**：入口/AutomationId/失败态/白名单计划逐项核对通过；实跑复核 66 行表：62 新 + 4 改、无重复键、18 条占位符键 zh/en 一致且从 n1 连续、R4/R14 0 命中、65 条不在冻结快照（61 新 + 4 改，其中 `StackWiz.PathPreview` 已在 `ZH_NATIVE_ONLY:163`）+ 1 条 `PageStacks.MarketRefresh` 命中 `gui.dom.refresh` 且 en 同为 `Refresh`（走 R6）→ 需追加白名单 64 条、`KEY_PREFIX` 加 `StackMarket`、键数 530-7+62=585，与设计数学一致；删除 7 键在代码中的引用仅在 `StackDetailPage.xaml.cs:53-55,501-515` 与 `smoke-ui/Program.cs:7899-7925`（均列入改写）。未通过处：W-7 的 4 个死键风险 + `RemoveBlockedMsg` 矛盾。
6. **文档与发版**：`RELEASING.md` 逐处改动（`:7,15,18,23,24,55,72,75,85,101,107`）与实读行内容一致；`build-winui.yml:102`、`deploy-website.yml:19`、`website/scripts/sync-docs.mjs:217-226`、`website/README.md:10-14,57`、手册 03/04/06/08、`02-profile-spec.md`、`03-extension-guide.md`、`.claude/commands/stack.md` 行号全部对得上；遗漏与事实错误见 W-10；新栈仓 README/CONTRIBUTING/CI/许可已在 D-SM-2 列出（缺 DR-02 徽章，见 W-10）。

## 4. 设计阶段实跑与未跑（本检查员本次实跑）

**实跑（只读，不改仓库；除本报告外无写入）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → 输出 `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`，`EXIT=0`。
- `git status --short` → ` M engine/INDEX.md`、`?? engine/design/engine-stack-market/`。
- `node -e` 读两份串表 → `530 530` 键；`ZH_NATIVE_ONLY` 含 `StackWiz.PathPreview` 在 `:163`；`PageStacks.MarketRefresh` 在快照 `zh-CN.mjs` 命中键 `gui.dom.refresh`、en 同为 `Refresh`（脚本 `enOk:true`）。
- `node --input-type=module` 解析 D-SM-15 表格（按未转义 `|` 分列）：`rows: 66`，`改=4 / 新=62`；非快照新增 `61`、非快照改值 `4`（`PageStacks.Empty`、`StackDetail.GuideSub`、`StackWiz.NameHint`、`StackWiz.PathPreview`）；撞快照仅 `PageStacks.MarketRefresh`（enOk true）；占位符 18 条 zh/en 序列一致且 n1 起连续；`{{`/R10/R11/R4 CJK+全角/R14 均 0 命中；预期键数 `530-7+62=585`；7 个删除键在当前串表均存在；设计复用键均存在（`PageStacks.LoadFailed`/`StackDetail.LoadFailed` 是当前 `ZH_NATIVE_ONLY` 中无串表键的遗留项，设计未引用它们）。
- 文案字符检查：18 条 en 值含非 ASCII（em dash U+2014 / 省略号 U+2026），`StackMarket.Back` en 含 `←`（U+2190）；em dash 两侧空格与括号前空格 0 例外（支撑 W-13）；对照 `check-res-keys.mjs:94-95` 的 `CJK`/`FULLWIDTH` 定义判定规则可过。
- `find profiles -type f | wc -l` → `101`；`du -sh profiles` → `647K`；按字节求和 `445518`；`find profiles -name ".*" -type f` → `profiles/vue3-engine/skills/frontend-specs/.gitkeep`；15 栈 depends 全为 `[]`。
- `git ls-files website/content/stacks.md` → 空；`git check-ignore -v website/content/stacks.md` → `website/.gitignore:9:content/stacks.md`。
- 只读 grep/阅读：§0.4 所列源码/测试/冒烟/文档/CI 文件逐个对照；发现 W-1/W-2/W-3/W-4/W-5/W-6/W-7/W-8/W-10/W-11/W-12 的证据行（见 §5）。
- 本次实跑未运行任何写命令、未构建、未启动服务、未访问网络。

**未跑（原因如实登记）**

- `cd engine/cli && node --test`、`cd engine/gui && pnpm test`、`dotnet restore --locked-mode`、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`：Gate 1 只审设计，不做代码改动；且这些命令属于设计 D-SM-17 明列的「第二段实施门禁」，本报告不伪造结果。
- 栈仓 `scripts/validate.mjs` / `build-index.mjs --check`：仓库尚未创建。
- 真实网络访问 `raw.githubusercontent.com/xyztony999/ai-project-engine-stacks`：仓库尚未创建。

## 5. 建议项与提示（证据位置）

### W-1 工作流模式通用运行器未纳入改动面
- `engine/workflows/pipeline-generic.dwf.ts:35` 注释「含引擎随发栈回退」；`:151` 内嵌 `RESOLVER` 中 `const local = path.join(repo, 'profiles', name); const bundled = path.join(engine, 'profiles', name); const asset = (rel) => firstExisting([...])`，只查项目仓与引擎根 `profiles/`，不经 `core.srcRootFor`；`:165` 以 `node -e` 执行该解析器；`engine/05-workflow-adapter.md:84` 同口径。
- 后果：去内置后 `manifests = core.readManifests(repo)` 能读到本地库栈（设计要求），但 `orchestrator/frontendAgent/specs/apiSpec/rules` 全解析为 `null` → 工作流模式对本地库栈静默损坏（三轨执行方式之一）。
- 建议：D-SM-6 改动表与 D-SM-10/16/17 加入 `engine/workflows/pipeline-generic.dwf.ts`（解析器改用 `core.srcRootFor` 或透传 `core` 的 libraryRoot）+ `engine/05-workflow-adapter.md:84`；并在 `workflow-templates.test.js` 或 CLI 测试补「库内栈解析出真实资产路径」用例。

### W-2 WinUI 冒烟既有段落对真随发栈的依赖未列入夹具计划
- 依赖点（`engine/gui-winui/tools/smoke-ui/Program.cs`）：`:2377,2461,2481`（`node-nestjs-mongo`）；`:4651-4654,5167`（`vue3-engine`）；`:7440-7499,7635-7656,7898`（`react-vite-web`）；`:8773,9054`（`vue3-engine`）；`:10229`（`node-nestjs-mongo`）；`:6134-6135` `SafeProfiles()` 读 `_engineRootDir/profiles`；`:6893,7219-7220,7239` 读 `_engineRootDir\profiles\...\SKILL.md`。
- 新发布闭包无 `engine-root/profiles`，且 `StartShell` 隔离 home 为空（`Program.cs:1510-1516`）→ 这些 wizard/activate 夹具会得到 E-WIZ-4/refused（见 W-6 的守卫问题）。
- 设计 D-SM-17 只写了 P5 夹具与 SM 段；反向验证 ①（`:670`）说「用改动前发布目录跑新驱动 `--smonly`：既有 A–N/P3–P6/PM/OS/UC/PF 仍绿」——`--smonly` 语义是只跑 SM 段，看不到既有段；且新发布下既有段要绿必须先在隔离 home 的 `.ai-project-engine/stacks` 预置/经 stub 安装这些夹具栈。
- 建议：D-SM-17 明确「Main 启动或各段首在隔离 home 库播种/安装 `node-nestjs-mongo`、`vue3-engine`、`react-vite-web` 夹具栈（最小资产布局，匹配各段断言）」；反向验证 ① 改为「全量跑」与「旧发布 + `--smonly`」两条分别写预期。

### W-3 CLI 测试漏改点与注册表隔离
- `engine/cli/test/cli.test.js:50-60`：在 `.claude/`-only 仓断言 `data.profiles.some(p => p.origin === 'engine')`，代码中注释「引擎随发栈仍合并列出」；去内置后不播种本地库必失败。D-SM-17 `:661` 只列 `cli.test.js:33-36`。
- `engine/gui/lib/registry.js:10-11`：`REGISTRY_DIR = path.join(os.homedir(), '.ai-project-engine')` 在 require 时求值；`stack.js` 通过注册表做 `findAssociations`。CLI 测试 `stack.test.js:9` 顶层 require `bin`，`:63` 只设 `APE_ENGINE_ROOT`；新 `remove` 关联用例若构造 registry 项目，须在 require 前重定向 `USERPROFILE/HOME`（或给 registry/CLI 加 env 覆盖），否则会读真实用户注册表或依赖本机状态。设计 D-SM-7/17 只提 `APE_STACKS_DIR`。
- 建议：把 `cli.test.js:50-60` 写入改写清单；D-SM-7/17 补 CLI 测试 home/registry 隔离方法。

### W-4 迁移「原样复制」与栈仓文件校验冲突（`.gitkeep`）
- 实证：`find profiles -name ".*" -type f` → `profiles/vue3-engine/skills/frontend-specs/.gitkeep`（0 字节，`ls -la` 已确认）。
- D-SM-4③ `:250` 文件扩展名白名单 `.md/.yaml/.yml/.json/.txt`、禁隐藏危险路径；D-SM-3④ `:241` `files`「不排隐藏文件」；D-SM-5② `:264`「原样复制…不改文件字节」、④ `:266` `validate.mjs` 全绿 → `.gitkeep` 无扩展名会被校验拒绝，或按「隐藏危险路径」拒绝；即使放过，`index.json`/下载清单也会带上它。
- 建议二选一并写进设计：迁移时删除该 `.gitkeep`（它所在的 `frontend-specs/` 目录还有 6 个 md 文件，删掉不影响目录），或在校验与文件清单里明确允许 `.gitkeep` 零字节占位文件；同步修正「不改文件字节」的表述。

### W-5 扩展名白名单与服务端/客户端支持面不一致
- D-SM-4③ 允许 `.md/.yaml/.yml/.json/.txt`；D-SM-11⑤ 栈文件端点只支持 `.md/.yaml/.json`（其它 400 `srv.stacks.fileUnsupported`）；`server.js:451` 现有文件收集正则 `\.(md|yaml|json)$`（设计 D-SM-11②未要求改它）；D-SM-12④ 广场详情预览也只处理 Markdown 与 yaml/json。
- 建议：收紧栈仓校验白名单为 `.md/.yaml/.json`（与客户端/端点一致；现有 15 栈无 `.txt/.yml`，见 `find profiles -type f | sed 's/.*\.//'` 结果：md 81 / yaml 15 / json 4 / gitkeep 1），或在服务端/客户端补 `.yml/.txt` 支持。

### W-6 向导在本地库为空时跳过 E-WIZ-4 校验
- `engine/gui/server.js:530-543`：`catalog` 从 `core.readManifests(core.engineSelfRoot())` 取 techstack；`:537` `if (catalog.length) { … unknown → E-WIZ-4 … }`。空库（新装默认）时 `catalog=[]`，不校验任何栈名，`scaffoldProject` 写入 `depends` 后 `activateCombo` 走 check 门禁 → 返回 200 `report.status='refused'`（`server.js:557-563`），不是设计 D-SM-11②「选未安装栈仍报 E-WIZ-4 且可用清单为本地已装栈」。
- 建议：D-SM-11②改动点明确「去掉 `if (catalog.length)` 条件，空清单也校验 all stacks；错误文案可用清单为空时给空占位（并核对 `srv.wizard.stackCheckFailed` 的 `{n2}` 空串表现）」，或明确空库下的预期行为并改测试矩阵。

### W-7 新串键的引用落点不完整 / RemoveBlockedMsg 自相矛盾
- `StackDetail.RemoveBlockedMsg`：D-SM-9.5 `:366`「Warning InfoBar 显示 `StackDetail.RemoveBlockedMsg`（栈名 + 项目数）」vs D-SM-13.4 `:493`「Warning InfoBar … 消息 `result.error`（服务端已格式化好）」；`result.error` 来自 `srv.stacks.removeInUse`（表 `:416`）。若按后者实现，`StackDetail.RemoveBlockedMsg` 无任何代码引用 → `check-res-keys` R8 死键失败。
- `PageStacks.UpdateAvailableChip`：D-SM-15 `:545` 定义，但 D-SM-12.2 已安装卡只追加「作者/版本/来源」芯片，D-SM-12.3 更新入口只在广场段，Q11 明确不在已安装段/启动拉广场 → 无数据来源也无元素落点。
- `StackMarket.WindowTitle`：D-SM-15 `:571` 定义，但 D-SM-12.4 未安排 `StackMarketDetailPage` 覆写 `WindowTitle`（现有页面模式见 `StackDetailPage.xaml.cs:41`、`PageBase.cs:100`）。
- `StackMarket.InstalledNote`（`:584`）、`StackMarket.LoadFailed`（`:587`）：D-SM-12.4 未点名绑定元素/失败主文案键（`Missing`/`BackToList` 只覆盖 404 态）。
- 建议：统一 D-SM-9.5 与 D-SM-13.4（推荐 InfoBar 用 `S("StackDetail.RemoveBlockedMsg", name, projects.Count)`，与面板同源；或删除该键统一用 `result.error`），并在 D-SM-12 给后 4 个键明确落点或删键，再复核 585 键数。

### W-8 短句键名不一致 + E-STK-1 缺 i18n 键
- §3.1 `:750`：`POST /api/stacks/:name/update` 404 → `srv.stacks.notInstalled`；D-SM-11 逐字表 `:433` 只有 `srv.market.notInstalled`。实现前需统一（建议 `srv.stacks.notInstalled` 或都用 `srv.market.notInstalled`）。
- E-STK-1：现行 `engine/gui/lib/stack-scaffold.js:113-118` 抛 `new Error(\`E-STK-1 已存在：${dir}\`)`（硬编码中文，`engine/gui-winui/ViewModels/StackWizardViewModel.cs:80` 注释也承认「E-STK-1 是服务端硬编码中文，未走 i18n」）。设计 D-SM-10 `:387` 要求改文案、D-SM-13 `:495` 要 local 冲突 E-STK-1、D-SM-11 表却无对应 `srv.stackScaffold.*` 键；`StackWizardViewModel` 会原样显示中文给英文用户。建议在 D-SM-11 表补 `srv.stackScaffold.nameTaken`（zh/en），并让 `scaffoldStack` 用 `t()`；同时补 D-SM-15 对应 WinUI 断言/白名单评估（若仅服务端显示不进入 WinUI 串表则不需）。

### W-9 枚举/字段词表冲突
- 见 G1-07；具体行：D-SM-10 `:378`（`source:'local'` / `source:'library'` + `kind` / `source:'bundled'`）、§2.1 `:690-693`（`source` 四值）、`:694-696`（`origin` 三值，legacy → `engine`）、D-SM-10 `:381`（`mixed`）、§2.1 `:699-700`（无 `mixed`）、D-SM-4 `:254` 与 §3.1 `:752`（`compatible` 布尔 vs 三值比较结果）、D-SM-17 `:661`。
- 建议：统一 `source`/`kind`/`location`/`origin` 命名并写进 §2.1；`status` 枚举补 `mixed`；minEngine 比较结果与 API 字段映射写清（`unknown` 时 `compatible:true` + `warn`，Q17）。

### W-10 DR-03 文档清单遗漏、website 生成物事实错误、新栈仓 DR-02 badge
- website：`git ls-files website/content/stacks.md` 为空；`website/.gitignore:9` 忽略 `content/stacks.md`；`website/README.md:14,49-57` 说明生成物不入库；设计 §0.4 `:118`「已入库」错误。Q13 默认的 `website/data/stacks.json` 是新入库文件，需在 Q13/D-SM-16 写明由谁生成、如何与栈仓同步（否则又成手工双源）。
- 需补进 D-SM-16 表的现行文档/行号：`engine/README.md:7`（架构图 `← profiles/`）；`engine/manual/02-concepts.md:21`（「引擎仓统一管理」）；`engine/05-workflow-adapter.md:84`（引擎随发栈回退）；`engine/manual/03-commands.md:22`（list 图例 `#引擎随发`）；`engine/07-profile-command-spec.md:40,66`（list 遍历 `profiles/*/profile.yaml`、sync 源表述）；`.claude/commands/profile.md:42`（`--stack` 默认 = `profiles/` 下全部技术栈 profile，改后需含本地库/旧内置并说明）；`.claude/commands/validate.md:22`（栈规则路径 `profiles/{栈}/rules/*.md`，库内栈在 `.claude/rules/` 挂载/库目录）；`.claude/commands/feature.md:15`（「profiles/ 下 type=techstack」前置措辞）；`engine/cli/README.md:36`（明确写了 stack 四动词/ownership/E-STK-4~8，不能留「若含…实读时核对」）；`engine/manual/08-maintenance.md:107` 之后 FAQ 可选补「本地库在哪」。
- 新栈仓（public MIT + CI）按 DR-02（`.claude/rules/engine-rules.md:65`）需在 `README.md` 顶部放 License 徽章与 validate CI 徽章；D-SM-2 的 README 目录说明未提，建议补进 D-SM-2 交付清单。

### W-11 边界与耐久缺口
- ① 崩溃窗口：D-SM-8④ `:334`「rename 到 `.staging/old-<name>-<ts>` → rename 暂存目录为 `<stacks>/<name>` → 原子写 installed.json → 成功后删备份；任一步失败回滚旧目录」+ D-SM-7② `:315`「启动或下一次写前清 >1h 残留」。若进程在两次 rename 之间被强杀，旧目录只在 `.staging/`，下次写前清理会直接删掉它；`installed.json` 还留着旧条目但目录缺失。建议增加「取锁后先做残留恢复：若 `<stacks>/<name>` 不存在而 `.staging/old-<name>-*` 存在则 rename 恢复」再清理。
- ② CLI 首次使用：`stack.js:98`（`stackList`）与 `:129`（`stackScaffold`）先 `core.validateRoot(rootArg)`；`validateRoot` 默认 `cwd` 且要求 `.claude/` 或 `profiles/`（`core.js:31-41`）。设计 D-SM-10② 说 `--root` 只影响项目上下文（`list` 的 `inChain`/`remove` 额外项目/`adopt` 源仓），那么在没有 `--root` 且 cwd 不是项目/引擎仓时，`stack search/install/update/remove/list/scaffold` 应当仍可用（否则新装用户从任意目录跑 `stack install` 会 `RootError` 退出 3）。建议在 D-SM-10 明确这些动词不依赖 `validateRoot`，只有需要项目上下文的字段才读 `--root`（无则空）。
- ③ `POST /api/stacks/:name/update` 对 legacy（旧引擎根）目标：D-SM-8 只写 local→E-STK-4、未装→E-STK-7；D-SM-9 对 legacy 删除→400 `legacyReadOnly`；建议 update 同样 400（或明确 `notManaged`）并写进 §3.1 错误列。

### W-12 `engine-cli.js` 单数字 E-STK 正则
- `engine/cli/bin/engine-cli.js:262`：`if (/^E-STK-\d$/.test(e.code || '')) { err(...); return 3; }`（仅匹配 E-STK-1~9）。新增 E-STK-10~15 后该分支不命中，会落到 `:263-264` 的 `cli.err.stack` 并 `return 2`；同时 `--json` 的 `{ok:false,error:{code,message}}` 也无处生成（现行所有错误都走 `err`）。与 D-SM-10③ / §2.3「E-STK-10/15 → 3、E-STK-11/12/14 → 2」冲突。
- 建议：D-SM-10③ 或 §3.4 明写「`engine-cli.js:262` 正则改 `\d+`，并统一新动词的 JSON 错误出口」。

### W-13 自检表述不实（不违反规则）
- D-SM-15 `:520`「所有英文…纯 ASCII」与 `:596`「en 全部纯 ASCII」：实核 18 条 en 值含 em dash（U+2014）、`Installing…/Updating…` 等含 U+2026、`StackMarket.Back` 含 U+2190；`check-res-keys.mjs:94-95` 的 R4 只查 CJK 与 `[\u3000-\u303f\uff01-\uff60]`，且既有 en `StackDetail.Back = "← Stack list"`、`PageStacks.Empty` 旧值也用 em dash，所以规则通过；请把表述改成「无 CJK/全角标点（em dash/省略号/箭头沿用既有 en 惯例）」。
- §7.2 `:911-912` 同段「62 条新 en 值…0 命中」与「61 条新 en 值规则核对脚本…0 命中」口径不一（应写 62 新键，其中 1 条走 R6 快照命中、61 条原生独有）。
- D-SM-17 `:657` 与 §7.2 均写「上表 1–8（除基线）」未跑，诚实；但 D-SM-17 `:672` 末句「62 条 en 值 R4/R14/em dash 核对」与 :912「61 条」请统一。

### 提示项（I）

- **I-1 行号漂移（不影响结论，实现时以实读为准）**：`engine-cli.js:18` 的 `--version` 实际在 `:19`；`:250-286` stack 分发实际 `:250-279`；`ConfirmDialog.xaml:56` 红色前景实际在 `:46`；`build-winui.yml:103` 的禁止检查实际 `:105-107`（`:102-104` 是必须非空目录）；`registry.js:11-12` 实际 `:10-11`；`stack.js:36-45` 排除清单实际在 `:14`（`:36-45` 是复制函数）；`docs.js:122-138` 实际到 `:137`、`:140-165` 实际到 `:160`；`i18n.test.js:19-30` 实际 `:20-29`；`smoke-ui/Program.cs` P5-A2 断言止于 `:6625`（设计写 `:6606-6621`）、FirstStack `:6102-6118`（写 `:6103-6116`）；`engine/gui/README.md:54` 不是栈端点行（端点表 `:43-56` 根本没有 `/api/stacks` 与 `/api/engine/catalog` 行，改时一并补）。
- **I-2 体量数字**：`find profiles -type f` = 101（含 `.gitkeep`）；`du -sh` = 647K 是磁盘占用，字节和 445,518；「当前最大栈 13 文件 120K」不对应任一栈（13 文件的是 `go-vue3` 57,778 B；字节最大 `android-java` 103,625 B / 8 文件；文件最多 `vue3-engine` 12 文件 86,998 B）。上限余量充足这一结论不受影响。
- **I-3 项目文档树**：`engine/gui/lib/docs.js:94-103` 对激活链栈只 `collectMd(root, 'profiles/<name>')`；本地库栈激活后该分区无文件。设计未说明这是预期收缩（栈文件改由技术栈页/新端点看）还是需要 docs 树读库；建议在 D-SM-11 或边界一节写一句。
- **I-4 文档小瑕**：§2.3 `:727` E-STK-7 行有「CLI 均 3？见下注」问句式，建议定稿时去掉问号；`--stack-version` 不存在于当前 index 时复用 E-STK-10（语义为「广场没有该栈」），建议加独立提示（或复用 `cli.stack.notInMarket` 并加版本说明）；`POST /api/stacks/:name/update` 对 legacy 目标（W-11③）；`GET /api/stack-market/:name/file` 是否逐文件按 index 做 size+sha256 校验建议补一句。
- **I-5 `engine/cli/README.md`**：实读 `:36` 有完整 `stack <verb>` 说明（含 `forget`、ownership、E-STK-4~8），不是「若含」；D-SM-16 应改为确定项并给行的改动（已并入 W-10）。
- **I-6 历史归档**：`engine/design/` 下历史文档不改（与既有惯例及设计自述一致）；本次未改 `engine/INDEX.md`，主会话回写 Gate 1 结论后即可。

## 6. 结论与放行建议

- **判定：WARN**（G1-01~G1-11 无 CRITICAL 失败；13 条建议项 W-1~W-13 需用户确认后并入设计或排到实现段，其中 W-1/W-2/W-3/W-4 建议在第二段开工前定掉，避免「去内置后工作流模式与冒烟既有段静默坏」）。
- 用户确认并回复/修订后，可进入第二段（新建栈仓、迁移 15 栈、代码/文档改动与 Gate 2）；按用户既定策略，本 Gate 的 WARN 停等确认。

---

**检查员备注**：本报告的每条代码/文档证据均在本会话实读或用只读命令实跑得到；未运行的测试/构建/冒烟/网络访问已如实在 §4 登记，未用推测填补。
