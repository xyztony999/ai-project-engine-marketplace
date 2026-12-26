# Gate 1 复核记录（v4）— engine-stack-market（v1.4 设计修订）

> 📎 **参考示例（demo）——全文级声明**：本复核记录中出现的仓库名/所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）、测试栈名（`demo-stack`、`p5-smoke-*`、`react-vite-web` 等夹具名）、版本号（`0.1.0`、`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是公开常量、中性示例或占位说明，只用于指称设计里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-stack-market（独立技术栈仓库 · 技术栈广场 · 本地用户栈库；目标版本 v1.2612.3） |
| 复核对象 | `engine/design/engine-stack-market/00-decisions.md` v1.4（2026-12-26，1067 行） |
| 对照记录 | `01-gate1-recheck-v3.md`（v1.3 复核，R-1~R-4 阻断 + R-5~R-10 可选）；`01-gate1-recheck-v2.md`、`01-gate1-recheck.md`、`01-gate1-report.md` |
| 复核时间 | 2026-12-26 |
| 执行者 | Gate 1 换人复核员（只读核对；除本复核记录外未改任何文件） |
| 判定 | **FAIL**（R-1~R-10 的设计修订本身均已落地且经实读核对；但 R-1 改 `cli.root.notEngineRepo` 文案后与既有 `engine/gui/test/gui.test.js:47` 的旧断言冲突，且设计 `D-SM-17` 未列入该测试改写点；按文实现会让 GUI 测试/CI 必红，见 §2 R-1、§3.3、§4） |

## 0. 结论先行

v1.4 对复核 v3 的 R-1~R-10 处理总体是到位的：

- **R-2~R-10 全部解决**：P5-A2 保留 engine-root 注册并赋 `_f1Id`（`p5only` 的 `ListReady()` 锚点闭合，`_p5EngProjId`/`engine.projectId` 清理自洽）；P5-C4 芯片期望与 D-SM-12.2/13.1/15 的精确序列一致，`p5-smoke-std` 的 layers/env/assets/author/version/source 规格与真实脚手架和计数口径一致；`yaml.test.js` 两例改夹具且保留解析断言、`engine/INDEX.md` 用例不动；`SafeProfiles()` 过滤点目录并只列含 `profile.yaml` 的库目录；`P5LibraryPath()` 的逻辑前缀剥离映射覆盖了当前所有 `engine-root/profiles` 磁盘读取点；`p5-smoke-std` 自建 `backend-01-architecture.md` 与相对链接并命中 `FirstStack()` 三文件条件；P5-D7 按 `origin:'engine'` 映射 LegacyStack；StartShell home 复用表述与代码实况一致；D-SM-8.4 显式错误路径与崩溃恢复补提交已分开。
- **F-5/F-7 回归检查通过**：G2 官方只读、G3 本地可编辑、G4 rename 还原、G5 自建坏引擎根、G6 resw 自算、G7 完整还原与三夹具断言仍在；D-SM-8.4 的写入顺序、恢复表、D-SM-8.5 取锁后先恢复、D-SM-17.2 十例与新增显式错误用例均完整，未见 v1.4 改坏。
- **D-SM-15 计数与白名单口径未变**：脚本复核 69 行 = 62 新 + 7 改、21 条占位符、68 条 zh 不在快照、`PageStacks.MarketRefresh` 唯一走 R6 且 en 同为 `Refresh`、当前白名单 68 条（含 `StackWiz.PathPreview`）故追加 67 条、530 → 585 键；基线实跑 `check-res-keys.mjs` 仍 `530 键成对` exit 0。
- **唯一阻断回归（R-1）**：v1.4 把 `cli.root.notEngineRepo` 的 zh 文案改为 `--root 不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）：{n1}`（en 同步改为 `is not a project repo or engine root ...`），但既有 `engine/gui/test/gui.test.js:47` 仍断言 `bad.data.error.includes('不是引擎仓')`；新文案不含该子串。`D-SM-17.3` 的既有测试改写清单只列了 `gui.test.js:205-208`（origin 断言），没有列 `:44-47`；`D-SM-17.2` 只列了 `cli.test.js:50-60`。CI（`.github/workflows/ci.yml:41`）会跑 `cd engine/gui && pnpm test`，按 v1.4 文字实施会必红。

因此本次判定 **FAIL**：必须把该 GUI 测试改写点补进设计（或调整文案保留旧子串后同步重算/重写相关断言），其余 R-1~R-10 无新增阻断。详见 §2、§3、§4。

## 1. 本次复核实跑与未跑

**实跑（只读；除写入本记录外未改仓库）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`，`EXIT=0`。
- `git status --short` → 仅 `M engine/INDEX.md` 与 `?? engine/design/engine-stack-market/`（与设计自述一致；本复核未改）。
- `git ls-files profiles | wc -l` → `97`；`git ls-files -z profiles | xargs -0 wc -c` → `444230` 字节（与设计 §7.2 基线一致）。
- 只读 Node 脚本解析 `00-decisions.md` 的 D-SM-15（`:561-632`）与 D-SM-11（`:438-500`）表格，并与冻结快照 `engine/gui-winui/tools/vue-lang-baseline/{zh-CN,en}.mjs`、`check-res-keys.mjs` 白名单、当前 `Strings/{zh-CN,en-US}/Resources.json` 比对（详见 §3.2/§3.3）：
  - D-SM-15：**69 行 = 62 新 + 7 改**、无重复键、**21 条带占位符键**（zh/en 占位符集合与顺序一致）、无 R3/R4/R10/R11/R14 命中；7 条改值键当前都存在且旧值与表注一致，62 条新键当前都不在串表，7 个拟删键当前都存在。
  - D-SM-15 zh 值仅 `PageStacks.MarketRefresh`「刷新」命中快照 `gui.dom.refresh`，且快照 en 为 `Refresh`、与设计 en 同值（走 R6，不进白名单）；其余 **68 条不在快照**（61 条新原生独有 + 7 条改值）。
  - `ZH_NATIVE_ONLY` 当前实有 **68 条**（`:128-208`），其中 `StackWiz.PathPreview` 已在列；需追加 **67 条**（68 − 1），无冗余项；预期键数 `530 - 7 + 62 = 585`。
  - D-SM-11：**60 行**（v1.3 59 行 + v1.4 新增 `cli.root.notEngineRepo` 改值行）、无重复键；新行 zh/en 成对；en 无 CJK/全角。
- 实读代码/测试（行号按当前仓库基线）：`engine/cli/lib/core.js:25-41,80-153,560-600`、`engine/cli/test/cli.test.js:1-60`、`engine/cli/test/yaml.test.js`、`engine/cli/lib/lang/{zh-CN,en}.js`、`engine/gui/server.js:160-298,422-505`、`engine/gui/lib/engine.js:55-112`、`engine/gui/lib/stack-scaffold.js`、`engine/gui/lib/registry.js`、`engine/gui/test/gui.test.js:20-60,170-215`、`engine/gui/test/improvements.test.js`（相关引用）、`engine/gui-winui/EngineGuiWinUI.csproj:1-88`、`engine/gui-winui/ViewModels/StacksViewModel.cs`、`Views/StacksPage.xaml.cs`、`Views/StackDetailPage.xaml.cs:130-250`、`ViewModels/IncubateWizardViewModel.cs:110-170`、`Views/Controls/IncubateWizard.xaml.cs:1-55`、`Infrastructure/EngineApi.Stacks.cs:1-80`、`engine/gui-winui/tools/smoke-ui/Program.cs`（`:299-410,812-820,1495-1535,2115-2150,2274-2348,2365-2495,2700-2780,2945-3105,3265-3308,3385-3545,4620-4700,5140-5195,5980-6075,6100-6200,6460-6675,6725-6910,6960-7265,7266-7390,7390-7520,7725-7895,7900-8020,8440-8790,8840-8965,9010-9135,10170-10265,13110-13200,11760-11780`）、`engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json`、`engine/gui-winui/tools/check-res-keys.mjs`、`engine/gui-winui/tools/smoke-ui.ps1:1-77`、`engine/gui-winui/EngineGuiWinUI.csproj`、`profiles/{node-nestjs-mongo,vue3-engine,react-vite-web}/profile.yaml`、`engine/gui/package.json`、`.github/workflows/ci.yml:35-45`、`engine/cli/README.md:16-20`、`engine/gui/README.md:40-59`。

**未跑（本复核不伪造结果）**

- 未跑 `cd engine/cli && node --test`、`cd engine/gui && pnpm test`、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`（含 `--p5only`/`--p3only`/`--p6only`/`--smonly` 等）、栈仓脚本或任何网络访问；这些仍属第二段验证。
- 除写入本复核记录外未改设计文档/代码/INDEX，未做 git 写操作。

## 2. 逐项 R-1~R-10 复核结果

| 编号 | 结果 | 实读证据与说明 |
|------|------|----------------|
| R-1（validateRoot / engine-root 作项目根） | **主体已解决；发现 1 处新回归（阻断，必须修）** | **覆盖闭环成立**：`EngineGuiWinUI.csproj:79-85` 只拷 manifest/cli/gui/doc-center（原 `:85` 为 `profiles/**`），不拷 `.claude`；`core.js:31-41` 的 `validateRoot` 现要求 `.claude/` 或 `profiles/`，v1.4 增加 `engine-manifest.json`（文件存在即可）后，发布闭包 `engine-root` 必有 manifest，故 F1（`Program.cs:812-818`）、P3 F1 回退（`:3518-3526`）、P6-B0 `p6-pure`（`:8754-8764`）、M-6 改绑 `engine-root-2`（`:3286-3293`）与 P5-A2（`:6606-6626`）继续可注册；`engine.js:55-76` 的引擎校验只看 manifest/cli 包/core，manifest 本就在闭包；`engineSelfRoot()` `:80-96` 同用 manifest。D-SM-6.1/2/5、D-SM-16（`:652,679-681`）、D-SM-17.2/17.4（`:712,719`）、§3.4（`:859,873,875`）、§5（`:904`）均已写入；反向验证 ⑩（`:734`）具体可执行（删 `validateRoot` 的 manifest 分支后四处注册 400）。
**拒绝用例/误放行**：空目录仍抛 `RootError`；普通目录（无 `.claude`、`profiles`、`engine-manifest.json`）不被放行；仅含 manifest 的目录按设计是合法引擎根标志（与 `engineSelfRoot()` 一致），未发现把普通非引擎目录意外放行。`cli.test.js:50-60` 现有无效根断言保留，设计（`:712`）另加「仅 manifest 根 → `validateRoot` 通过、`profilesDirExists:false`」子例；D-SM-17.2 也已写 `cli.test.js:33-36`/`:50-60` 改临时本地库并断言 `origin==='library'`；无 CLI 测试断言旧错误文案。
**错误文案/单测/README/反向验证**：D-SM-6.2 表（`:290`）与 D-SM-11 表（`:440`）zh/en 逐字一致；`core.js:29-30`、`server.js:247` 注释、`engine/cli/README.md:18`、`engine/gui/README.md:46,47,58` 均有同步落点；`cli.test.js` 新子例检查文案含 `engine-manifest.json`（新 zh/en 均含）。
**新回归（阻断）**：既有 `engine/gui/test/gui.test.js:45-47` 用 `POST /api/projects {root: os.tmpdir()}`，断言 `bad.data.error.includes('不是引擎仓')`；新 zh 文案 `--root 不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）：{n1}` **不含** `不是引擎仓`（en 同理旧英文 `is not an engine repo` 也不保留）。该测试必跑（`engine/gui/package.json` `test: node --test`，`.github/workflows/ci.yml:41`），但 D-SM-17.3 只列 `gui.test.js:205-208`，D-SM-17.2 只列 `cli.test.js`，全文未列 `gui.test.js:44-47`；按 v1.4 实施 `pnpm test` 必红。修复见 §4。 |
| R-2（P5-A2 与 `--p5only`） | **已解决** | 设计（D-SM-17.4 `:720`，§7.6 `:1047`）保留 P5-A2 的 engine-root 注册：按 root 找 `smoke-proj`，全量复用 F1；`p5only` 下 `POST /api/projects {root:_engineRootDir, note:"smoke-proj"}`（R-1 后 200）；从 overview 行赋 `_f1Id`/`_f1Root` 并登记 `Roots`，断言注册成功/`_f1Id` 非空/`GET /api/stacks` 200/`engine.stacksDir = _stacksDir`，不再断言 `engine.projectId` 非空；失败 abort 条件同步。实读 `Program.cs:6481-6489` `GoAddPage()` 与 `:2127` `ListReady()` 确实等 `CardId(_f1Id)`，`:317-325` p5only 启动只预置 settings、旧 `:6606-6626` 正是补注册点；旧 `_p5EngProjId` 赋值在 `:6888`、前置检查在 `:6892`（旧 C7），G2/G3 在 `:7896,7916`，设计均已改为不依赖（C7~C15 走新文件端点，C7 只要求 `firstName`/`rulesFull` 非空）；设计全文无残留要求 `engine.projectId` 非空的指令（D-SM-11.2 `:426,427` 明确字段保留但可空）；p5only 的 B/C 段先导航到栈页/详情，D1 的 `GoAddPage()` 会经 `GoProjectsList` 重载项目列表，F1 卡片可见。 |
| R-3（P5-C4 精确芯片序列） | **已解决** | D-SM-12.2 `:511` / D-SM-13.1 `:526` 固定顺序：layers（原序）→ EnvChip → AssetCounts → 作者（author 非空才加）→ VersionChip → 来源芯片；D-SM-15 `:582-587` 键值为 `v{n1}`、`作者 {n1}`、`本地自建` 等；`:720` 的 P5-C4 期望按同一顺序从回读自算。实读 `StacksViewModel.cs:82-91` 当前 `BuildChips` 只有 layers/EnvChip/AssetCounts，`StackDetailPage.xaml.cs:156-163` 直接复用 `StackCardVm.BuildChips`；`Program.cs:6827-6848` 当前是旧三层 `SequenceEqual`，按设计追加作者/版本/来源后与规格一致。`p5-smoke-std` 规格核对：`stack-scaffold.js:129-131` 默认生成 `profile.yaml`+`rules/backend-rules.md`+`skills/stack-specs/SKILL.md`；设计另建 `skills/stack-specs/backend-01-architecture.md` 并写入链接；`server.js:195-207` 的 `assets` 按 `rules`/`skills`/`agents` 目录直接子项计数——p5-smoke-std 的新增文件位于 `skills/stack-specs/` 内，不增加 `skills` 直接子项，故固定 `[backend]`/env 0/规则 1·技能 1·代理 0 成立；`profile.version:0.1.0`（D-SM-3.1 `:191`，§3.4 `:868`）与 `source:'local'`（D-SM-11.2 `:426`）使版本 `v0.1.0`、来源 `本地自建` 成立；作者按 API `author`/`profile.author` 非空才断言（来源本机 `git config user.name`，installed.json 无 author 字段）。`P5-B6`:6734-6756 确为子集断言（`expect.Where(e => !texts.Any(t => t == e))`），新增芯片不破坏；`FirstStack()`（`:6102-6118`）三文件条件依赖的新增文件由 R-7 构造，命中 p5-smoke-std。**无新增冲突**。 |
| R-4（`yaml.test.js` 改夹具） | **已解决** | 实读 `engine/cli/test/yaml.test.js`：`:11` 读 `profiles/node-nestjs-mongo/profile.yaml`、`:31` 读 `profiles/vue3-engine/profile.yaml`（`REPO_ROOT` `:8`），`:75` 读 `engine/INDEX.md` frontmatter。设计 D-SM-17.2 `:712` 与 §3.4 `:866` 已列 `yaml.test.js`，改为 `engine/cli/test/fixtures/yaml/{node-nestjs-mongo,vue3-engine}.yaml` 或 `mkdtemp` 临时 `profile.yaml`，保留流式数组/引号值/键后注释/尾注释/assets 断言，并明确 `:75` 不动；无其他测试直接依赖这两个仓库 profile（`pack.test.js`/`improvements.test.js` 的改写已在既有 D-SM-17.2/17.3 范围）。 |
| R-5（`SafeProfiles()` 过滤） | **已解决** | 实读 `Program.cs:6133-6136` 当前只列 `_engineRootDir/profiles` 下全部目录；`:6629` 为 P5-A3 基线、`:6661` 收尾、`:6667` `added.All(StartsWith("p5-smoke-"))`。设计 `:720` 明确改列 `_stacksDir` 下非 `.` 开头且含 `profile.yaml` 的目录，排除 `.tmp/`、`.staging/`（`.lock`/`installed.json` 非目录不计）；种子三夹具与所有 `p5-smoke-*` 均有 `profile.yaml`，p5-smoke-vanish 删除不在基线集合，不会误红。 |
| R-6（逻辑前缀剥离映射） | **已解决** | 实读当前所有 `_engineRootDir/profiles` 磁盘点：`:6133-6136`（SafeProfiles，R-5 覆盖）、`:6636-6641`（p5-smoke-broken 删文件 / p5-smoke-links 追加链接）、`:6893`（C7 heading）、`:7219-7220`（C13）、`:7239`（C14）、`:7777`（F6 disk）、`:7871-7872`（G1 删除）；设计 `:720` 明确 `P5LibraryPath(logicalRel)` 剥掉 `profiles/` 前缀再拼 `_stacksDir`，并逐项覆盖这些行；D-SM-11.2 `:427` 仍让 `files` 保持 `profiles/<name>/<rel>` 逻辑前缀，`P5Groups` 的 `segs[2..]`（`:6145`）不受影响；C15 消息的 `profiles/p5-smoke-links/profile.yaml`（`:7257`）按设计仍为逻辑路径。未发现遗漏的直接 `engine-root/profiles` 读取点（其余 `profiles/` 为项目内业务 profile 或删除/历史说明）。 |
| R-7（p5-smoke-std 第三文件与链接） | **已解决** | 实读 `stack-scaffold.js:129-131` 默认仅写 `profile.yaml`、`rules/<layer>-rules.md`、`skills/stack-specs/SKILL.md`，`:72-90` 的 `skillTemplate()` 无 `backend-01-architecture.md` 链接；设计 `:720` 明确 P5 段用 API 建 `p5-smoke-broken/p5-smoke-links/p5-smoke-vanish/p5-smoke-std`，驱动为 p5-smoke-std 自建 `skills/stack-specs/backend-01-architecture.md`（一级标题）并把 `[backend-01-architecture.md](backend-01-architecture.md)` 写入/追加到 `SKILL.md`（经 `PUT /api/stacks/p5-smoke-std/file` 或直接写盘）。`FirstStack()`（`:6102-6118`）的三个 `files.Any(f => f.EndsWith(...))` 条件因此命中 p5-smoke-std，C7/C13/C14 的 `firstName` 为 p5-smoke-std；内容规格与默认模板一级标题（`# 后端编码规则（本栈）`/`# 本栈规约（skills）`）兼容。 |
| R-8（P5-D7 `origin:'engine'`） | **已解决** | 实读 `IncubateWizard.xaml.cs:17-38` 当前 `CatalogRowVm` 无条件 `S("AddWiz.BundledStack", s.Title)`；`EngineApi.Stacks.cs:49` 已有 `CatalogStack(string Name, string? Title, string? Origin)`；`server.js:502` 当前 catalog origin 为 `'engine'`。设计 D-SM-13.6 `:534`/D-SM-11.2 `:429`/§2.1 `:761` 统一 `origin:'library'|'engine'`（legacy 投影 engine）；`:720` 与 `:721` 明确 `library`→`AddWiz.BundledStack`（新值「本地栈库」）、`engine`→`AddWiz.LegacyStack`（「旧版内置」），P5-D7 `:7368-7384` 逐行按 origin 自算；全文无 `origin:'legacy'` 残留；D-SM-15 `:567-568` 键值匹配。 |
| R-9（StartShell home 复用表述） | **已解决** | 实读 `Program.cs:8463` `_homeEn`、`:8531-8539` 每次清空重建并 `StartShell(_homeEn)`、P6-A（`:8527-8593`）仅做首启向导与设置，不使用栈夹具；`:8741` P6-B `StartShell()` 回 `_home`；`StartShell` 默认 `home ?? _home!`（`:1495-1501`）；UC-13/14 使用 `home13`/`home14`（`:13126-13134,13176-13188`）；PM（`:10174-10229`）沿用运行中的 `_home` 壳并孵 smoke-pm（`node-nestjs-mongo`）。设计 `:719`/`:1054` 的修正表述与代码一致。 |
| R-10（显式错误回退 vs 崩溃恢复补提交） | **已解决** | 实读 D-SM-8.4 `:349`：显式错误路径明确 step 1~4 清理暂存/已写标记、有 `O` 还原 `T`、`installed.json` 不动；step 5 新装删 `T`+`M` 且**不补提交**、`installed.json` 不动，更新删 `T`、还原 `O`→`T`、删 `M`、旧条目保持；step 6 保留已提交新态只尽力删 `O`/`M` 并记 warning；并明确「只有崩溃恢复路径才允许未提交且无 `O` 且 `matchesNew` 真时补提交」。`D-SM-8.5` `:362` 仍要求取锁后先恢复；恢复表 `:351-361` 与 `D-SM-17.2` `:711` 十例保持完整；`:711` 已补显式错误用例（新装/更新 step 5、step 6）；§5 `:895` 风险行同步。未发现与恢复表矛盾。 |

## 3. 回归检查

### 3.1 F-5 / F-7 关键条款

- **F-5 仍在**：`D-SM-17.4` `:720` 仍含 P5-G2（`SeedHomeStacks()` 的 `react-vite-web` official，`GET` 断言 `source:'official'`/`location:'library'`/`editable:false` → `StackDetailReadOnlyHint`/`StackDetailRemoveBtn` → 无编辑钮 → `PUT .../file` 403 且磁盘字节不变）、P5-G3（`p5-smoke-std` local 可编辑、`editable:true`）、P5-G4（只 rename `<isoHome>\.ai-project-engine\stacks` 到 `stacks.bak-p5g4` + 建空目录断言 API `stacks:[]`/`stacksDir` + UI `PageStacks.Empty`/无 `StacksGrid`/有 `StacksNewBtn`，`try/finally` 还原并校验三夹具/网格/`bak` 不存在）、P5-G5（自建 `_emptyEngine` 复制 manifest/cli 包/lib → `PUT settings {engineRoot}` → 删 `package.json` → `PUT {theme}` 丢缓存 → 503 + UI `EngineDown`/服务端短句/设置链接；`direct.Status==200` 则 abort P5-G6）、P5-G6（`AddWizCatalogEmptyText` 用 resw 计算 `AddWiz.CatalogEmpty` + `：` + `AddWiz.CatalogFailed`）、P5-G7（`PUT engineRoot:null` 还原发布根、断言三夹具与保留 `p5-smoke-*`、`stacksDir`、网格、清 `_emptyEngine`、无 `bak`）；P5-D11/12/14 统一 `react-vite-web`，`p5-smoke-std` 专供 C/G3；`p5-smoke-broken` 仍供 D13。
- **F-7 仍在**：D-SM-8.4 `:343-349` 固定「暂存校验 → 旧目标 rename `old-*` → 原子写 `new-<name>.json` 标记（含 `schemaVersion/name/hadOld/oldDir/new/oldVersion/pid/ts`）→ 换入暂存 → 原子写 `installed.json` → 先删备份再删标记」；`:351-361` 恢复表覆盖 `hadOld`/`oldDir`/`T`/`M`/`O`/`I` 组合、`M.oldDir` 优先与 `old-*` 兜底、幂等、`installed.json` 损坏时只做不依赖元数据动作、恢复完成后才清 >1h；D-SM-8.5 `:362` 取锁后先恢复、恢复完成后才新写；D-SM-17.2 `:711` 十例与恢复表逐条对应并断言二次恢复幂等与日志；D-SM-8.4 新增显式错误分支只补充不删除既有窗口（见 §2 R-10）。
- 未发现 v1.4 删改 F-5/F-7 的关键口径。

### 3.2 D-SM-15 文案计数 / 白名单 / 585 键口径

- 表结构（脚本实读）：**69 行 = 62 新 + 7 改**，无重复键；**21 条**带 `{nN}` 占位符，zh/en 集合与顺序一致；无 `{{`；无 R3/R4/R10/R11/R14 命中（en 无 CJK/全角，禁用词 0 命中）。
- 与冻结快照：zh 仅 `PageStacks.MarketRefresh`（「刷新」）命中 `gui.dom.refresh`，快照 en 为 `Refresh`，与设计 en 同值（R6 通过，不列白名单）；其余 **68 条不在快照**（61 新 + 7 改）。
- 白名单：当前 `ZH_NATIVE_ONLY` 实有 **68 条**（`:128-208`），`StackWiz.PathPreview`（`:163`）已在其中；需追加 **67 条**（68 − 1），无冗余/移出项；`KEY_PREFIX`（`:328`）加 `StackMarket` 为设计既定项；预期键数 **530 − 7 + 62 = 585**。
- 当前串表核对：`Strings/zh-CN/Resources.json` 与 `en-US/Resources.json` 各 **530** 键；7 条改值键当前都存在（旧值与 D-SM-15 表注一致：`PageStacks.Empty`、`StackDetail.GuideSub`、`StackWiz.NameHint`、`StackWiz.PathPreview`、`AddWiz.BundledStack`「{n1} · 引擎随发」、`AddWiz.CatalogEmpty`「引擎目录为空或不可读{n1}」、`AddWiz.CatalogFailed`「引擎目录读取失败：{n1}」）；62 条新键当前都不存在；7 个拟删键当前都存在。
- 基线实跑：`node engine/gui-winui/tools/check-res-keys.mjs` → `530 键成对 · 14 条规则通过`，exit 0。v1.4 只改 CLI 字典 `cli.root.notEngineRepo` 与设计文本，未改 WinUI 串表，故计数口径保持不变。

### 3.3 D-SM-11 与 `cli.root.notEngineRepo`（本次阻断回归）

- D-SM-11 表（`:438-500`）实有 **60 行**（v1.3 的 59 行 + v1.4 新增 `cli.root.notEngineRepo` 改值行），无重复键；新行 zh/en 成对：
  - zh：`--root 不是项目仓或引擎根（既无 .claude/、profiles/，也无 engine-manifest.json）：{n1}`
  - en：`--root is not a project repo or engine root (none of .claude/, profiles/, or engine-manifest.json found): {n1}`
- 当前 `engine/cli/lib/lang/{zh-CN,en}.js:65` 两语言旧键都存在且旧值成对；`i18n.test.js` 只检查 keyset/非空/en 无 CJK，新 en 值无 CJK，keyset 不受影响；CLI 测试无旧文案子串断言。
- **既有 GUI 测试冲突**：`engine/gui/test/gui.test.js:45-47` 断言 `POST /api/projects {root: os.tmpdir()}` 返回 400 且 `bad.data.error.includes('不是引擎仓')`。新 zh 文案不含 `不是引擎仓`（`new zh contains old substring: false`），故按设计改文案后该断言必失败。`gui.test.js:172-177` 的 PATCH 坏路径只断言状态 400，仍会通过；全仓库其它测试未发现旧文案子串断言。设计 D-SM-17.3（`:716`）只列 `gui.test.js:205-208`（origin 断言）、D-SM-17.2 只列 `cli.test.js`，`D-SM-6` R-1 也只列 `cli.test.js:50-60`，均未覆盖 `gui.test.js:44-47`；CI（`.github/workflows/ci.yml:41`）运行 `pnpm test`（`node --test`）会命中此测试。这是 v1.4 新引入的测试冲突（与 v3 R-4 同类：改写清单漏列）。

### 3.4 工作区、基线与范围

- `git status --short`：`M engine/INDEX.md` 与 `?? engine/design/engine-stack-market/`（与设计自述一致；本复核只新增本记录，未改设计文档/代码/INDEX）。
- `git ls-files profiles | wc -l` → `97`；`git ls-files -z profiles | xargs -0 wc -c` → `444230` 字节（与设计迁移前基线一致，迁移后 96 文件 444,230 字节的设计口径未变）。
- `engine-manifest.json` / `EngineGuiWinUI.csproj` 当前 `EngineGuiWinUI.csproj:32` `<Version>1.2612.2</Version>`（设计目标 v1.2612.3 是发版目标，不是本次复核对象）；发布闭包当前仍含 `profiles/**`（`:85`），设计第二段删改。
- 未跑/未验证项见 §1；所有结论均基于上述实读与只读脚本。

## 4. 结论与必须修

**判定：FAIL**（仅因 §2 R-1 / §3.3 的 GUI 测试回归；其余 R-1~R-10 设计修订与回归检查均通过）。

**必须修（设计文档 `00-decisions.md` 的改写，不需改代码）**

1. **补 `engine/gui/test/gui.test.js:44-47` 的改写点**：在 `D-SM-17.3`（`:716`）或 `D-SM-6` R-1 / `D-SM-17.2` 的测试改写清单中明确把该测试的断言改为新文案口径（例如断言 `bad.data.error.includes('不是项目仓或引擎根')` 或 `includes('engine-manifest.json')`，并同步注释），确保按 D-SM-11 `:440` 改 `cli.root.notEngineRepo` 后 `cd engine/gui && pnpm test` 仍绿；或者改为在保持新语义的前提下保留旧子串并同步核对 `cli.test.js` 新子例。不能既改文案又不列此断言（与 R-4 同类回归，CI 会红）。

**可选观察（不阻断）**

- `D-SM-17.4` `:720` 写 P5-A2「失败 abort 条件同步改为这三项」时列举的是 `_f1Id` 非空 / `GET /api/stacks` 200 / `engine.stacksDir`，同时前文还有「断言注册成功」；实现时把注册失败（HTTP 非 200 / overview 无行）也并入 abort 即可，不构成阻断。
- `P5-C7~C15` 的 `_p5EngProjId`/docs 端点清理覆盖了旧 C8-C15 的正常路径；实现段若保留 `--p5cycle`/`SMOKEUI_P5_FAST_C9` 调试路径，也应一并改走 `/api/stacks/:name/file`（设计本意已覆盖，仅提示实现别漏）。

## 5. 范围声明

- 本复核只读设计文档与源码/测试，除写入本记录 `engine/design/engine-stack-market/01-gate1-recheck-v4.md` 外未改任何文件；未运行会写文件的命令，未做 git 写操作；未修改 `00-decisions.md`、代码、`engine/INDEX.md` 或历史复核记录。
- 本次未跑完整测试/构建/冒烟与网络；上述结论基于设计文本、代码实读与只读校验脚本；阻断项 `gui.test.js:47` 有当前源码行号与字符串核对支撑，不是推测。
