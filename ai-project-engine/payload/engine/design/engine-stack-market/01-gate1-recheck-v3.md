# Gate 1 复核记录（v3）— engine-stack-market（v1.3 设计修订）

> 📎 **参考示例（demo）——全文级声明**：本复核记录中出现的仓库名/所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）、测试栈名（`demo-stack`、`p5-smoke-*`、`react-vite-web` 等现有夹具名）、版本号（`0.1.0`、`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是公开常量、中性示例或占位说明，只用于指称设计里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-stack-market（独立技术栈仓库 · 技术栈广场 · 本地用户栈库；目标版本 v1.2612.3） |
| 复核对象 | `engine/design/engine-stack-market/00-decisions.md` v1.3（2026-12-26，1041 行） |
| 对照记录 | `01-gate1-recheck-v2.md`（v1.2 复核，F-5/F-7 阻断 + 3 条非阻断建议）；`01-gate1-recheck.md`、`01-gate1-report.md` |
| 复核时间 | 2026-12-26 |
| 执行者 | Gate 1 换人复核员（只读核对；除本复核记录外未改任何文件） |
| 判定 | **FAIL**（F-7 已解决；F-5 的 v2 点名项与三条建议已解决；但回归实读发现 4 处会让按文实现撞冒烟/单测的冲突，其中 2 处直接阻断冒烟路径，见 §4、§6） |

## 0. 结论先行

v1.3 对复核 v2 的修订本身是扎实的：

- **F-7（已解决）**：写入顺序改为「旧目标先 rename 到 `.staging/old-<name>-<ts>` → 原子写 `.staging/new-<name>.json` 标记 → 暂存 rename 成目标 → 原子写 `installed.json` → 先删备份再删标记」；恢复表逐状态覆盖（含 `hadOld`、`oldDir`、目标/标记/备份/元数据组合，`M.oldDir` 优先、`old-*` 兜底、幂等、`installed.json` 损坏时只做不依赖元数据的安全动作、恢复完成后再清 >1h）；复核 v2 点名的两个窗口（「有标记 + 目标存在旧内容 + 无备份」与「有标记 + 目标缺失 + 备份恢复后未删标记」）都被明确封住，没有残留「无备份 + 有标记 + 目标存在」误删目标的路径。D-SM-17.2 的 10 个用例与恢复表逐条对得上，且明确「每例独立临时库 + 取锁后调恢复 + 连跑第二次断言幂等 + 日志记录」。
- **F-5（v2 点名项已解决，但连带仍有阻断，见 §4）**：G4 只 rename 整个库目录并建空目录、API/UI 断言空态、`try/finally` + 删除空目录后 rename 还原并校验三夹具与网格；G5 自建 `_emptyEngine`（manifest + cli package.json + cli/lib）并 `PUT settings {engineRoot}`、断言 `effectiveRoot`、删除 `package.json`、`PUT {theme}` 触发丢缓存重载、直连 503、UI 断言 `EngineDown` + 服务端短句 + 去设置链接；G6 沿用失败态并用 resw 自算文案；G7 `PUT engineRoot:null` 还原发布根并校验三夹具/保留的 `p5-smoke-*`/`stacksDir`/网格回屏；G2 官方只读用 `SeedHomeStacks()` 播种的 `react-vite-web`（`source:'official'`）、G3 本地自建用 `p5-smoke-std`；D11/12/14 统一 `react-vite-web`，`p5-smoke-std` 专供 C 段与 G3；Phase A2 去掉引擎目录注册。实读 `Program.cs:7934-8012`、`7635-7656`、`7440-7499`、`7368-7384`、`3099-3101`、`2960-3000` 与 `server.js:358-420`、`engine.js:55-112`、`stack-scaffold.js:113-133` 均能对上。
- **三条非阻断建议（全部已处理）**：`AddWiz.CatalogEmpty`/`CatalogFailed` 改值并入 D-SM-15，重算口径与实况一致（见 §1）；`cli.usage` 纳入 D-SM-11 改键表且与现有 zh/en 文本逐处对得上；§7.1 G1-09 已写「更新记录有 v1.0–v1.3」且更新记录已有 v1.3 行。

但本次按「必须实读代码/测试」复核回归面时，发现 4 处**按 v1.3 文字实施就会撞现有代码/测试**的问题，其中前 2 处阻断冒烟路径：

1. **发布闭包 `engine-root` 既无 `.claude/` 又将在迁移后无 `profiles/`，`validateRoot` 仍是唯一入口**——冒烟 F1/P3 回退/P6-B0 都 `POST /api/projects {root: engine-root}`（`Program.cs:812-818, 3518-3526, 8754-8764`），`core.js:31-41` 要求 `.claude/` 或 `profiles/`，`EngineGuiWinUI.csproj:79-85` 只拷 manifest/cli/gui/doc-center/profiles（无 `.claude`）。迁移删 `profiles` 后这些夹具必 400，全量冒烟在 F 段先红、I–N/P3/P6 级联红；设计 D-SM-6 明写 `validateRoot` 不变，D-SM-17.4 未列这些夹具的改写点。
2. **P5-A2 去掉引擎目录注册后，`--p5only` 模式没有项目夹具**——`GoAddPage()` 仍走 `ListReady()`（`Program.cs:6481-6489`），`ListReady()` 等 `CardId(_f1Id)`（`:2127`）；p5only 隔离 home 无任何项目，`_f1Id` 为空，P5-D1（`:7268-7271`）会直接 abort，D 以后全红。这是 v1.3 行 717 删注册指令与现有 p5only 支持的直接冲突。
3. **P5-C4 的芯片逐字断言未随新 UI 芯片更新**——`Program.cs:6827-6837` 用 `chips.SequenceEqual(expect)` 只期望「分层 + env + 资产计数」；D-SM-12.2（`:509`）/D-SM-13.1（`:524`）要求卡片与详情 `BuildChips` 追加作者/版本/来源芯片，实现后 P5-C4 必红（记录/规格未列此改写点）。
4. **`engine/cli/test/yaml.test.js` 两个用例直接读仓库 `profiles/`**——`:11` 读 `profiles/node-nestjs-mongo/profile.yaml`、`:31` 读 `profiles/vue3-engine/profile.yaml`；D-SM-17.2 的改写清单未列它，删 `profiles/` 后 CLI 全量测试必 ENOENT。

因此本次判定 **FAIL**：不是否定 v1.3 对 v2 点名的修订，而是 v1.3 尚未把「旧段夹具/冒烟重写」与现有测试依赖收口到可实施状态。必须修的点见 §6。

## 1. 本次复核实跑与未跑

**实跑（只读；除写入本记录外未改仓库）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`，`EXIT=0`。
- `git status --short` → 仅 `M engine/INDEX.md` 与 `?? engine/design/engine-stack-market/`（与设计自述一致；本复核未改）。
- `git ls-files profiles | wc -l` → `97`（与设计 §7.2 基线一致）。
- 只读 Node 脚本解析 `00-decisions.md` 的 D-SM-15 表格（`:559-630`）并与冻结快照 `engine/gui-winui/tools/vue-lang-baseline/{zh-CN,en}.mjs`、`check-res-keys.mjs` 白名单实况比对：
  - **69 行 = 62 新 + 7 改**，无重复键；7 条改值键当前都存在且旧值逐字匹配（`PageStacks.Empty`、`StackDetail.GuideSub`、`StackWiz.NameHint`、`StackWiz.PathPreview`、`AddWiz.BundledStack`、`AddWiz.CatalogEmpty`、`AddWiz.CatalogFailed`），62 条新键当前都不在串表；7 个拟删键当前都存在。
  - **21 条带占位符键**，zh/en `{nN}` 集合与顺序一致、从 1 连续；无 `{{`、无换行后缩进（R10）、无控制字符（R11）。
  - 69 条 en 值无 CJK/全角（R4）0 命中、R14 禁用词 0 命中、em dash 两侧空格 0 例外；en 括号前空格 0 例外。
  - zh 值**仅 1 条命中快照**：`PageStacks.MarketRefresh`「刷新」= `gui.dom.refresh` 且 en 同为 `Refresh`（走 R6 通过，不列白名单）；**68 条 zh 值不在快照**（61 条新原生独有 + 7 条改值）。
  - 当前 `ZH_NATIVE_ONLY` 实有 **68 条**（`:128-208`）；`StackWiz.PathPreview` 已在其中（`:163`）；需追加 **67 条**（`68 - 1`），且没有因新值落回快照而需要移出白名单的冗余项。预期键数 `530 - 7 + 62 = 585`。
- 只读 Node 脚本解析 D-SM-11 短句表（`:437-499`）：59 行、无重复键、en 无 CJK/全角、`cli.usage` 与 `cli.stack.usage` 均在表内。
- 实读代码/测试（行号按当前仓库）：`engine/gui-winui/tools/smoke-ui/Program.cs`（`:317-325, 798-820, 1495-1516, 1805-1840, 2127, 2238-2300, 2360-2490, 2700-2760, 2955-3101, 3340-3400, 3510-3580, 4640-4670, 5160-5185, 5980-6073, 6100-6170, 6560-6672, 6820-6905, 7050-7264, 7266-7520, 7625-7674, 7676-8012, 8239-8275, 8453-8788, 8955-9135, 10180-10260, 13104-13210`）、`engine/cli/lib/core.js:31-41,99-110,560-600,700-930`、`engine/gui/lib/engine.js:55-112`、`engine/gui/server.js:46-84,238-260,356-420,424-505,528-575`、`engine/gui/lib/stack-scaffold.js:1-135`、`engine/gui/lib/registry.js:1-98`、`engine/gui-winui/Views/Controls/IncubateWizard.xaml.cs:17-38,280-300`、`engine/gui-winui/ViewModels/IncubateWizardViewModel.cs:119-152`、`engine/gui-winui/ViewModels/StacksViewModel.cs:60-110`、`engine/gui-winui/Views/StackDetailPage.xaml.cs:140-170,480-530`、`engine/gui-winui/Views/StackDetailPage.xaml:90-115`、`engine/gui-winui/Infrastructure/EngineApi.Stacks.cs:30-59`、`engine/gui-winui/EngineGuiWinUI.csproj:60-87`、`engine/cli/test/yaml.test.js:8-35,75`、`engine/cli/test/pack.test.js:55-60`、`engine/gui/test/improvements.test.js:1-5,137-150,259-275`、`engine/gui-winui/tools/check-res-keys.mjs`。

**未跑（本复核不伪造结果）**

- 未跑 `node --test`（cli/gui）、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、栈仓脚本或任何网络访问；这些仍属第二段验证。
- 除本复核记录外未改设计文档/代码/INDEX，未做 git 写操作。

## 2. 复核 v2 点名项与三条建议逐条结论

| 项 | 结果 | 证据与说明 |
|----|------|------------|
| F-5（v2 点名项） | **已解决（点名项）；整体因回归 R-1/R-2/R-3 不能判完全解决** | ① G4（`:717`）：只把 `<isoHome>\.ai-project-engine\stacks` rename 到 `stacks.bak-p5g4`、建空目录，断言 API 200/`stacks:[]`/`engine.stacksDir=lib` 与 UI `PageStacks.Empty`/无 `StacksGrid`/有 `StacksNewBtn`；随后删空目录、rename 还原并断言三夹具与网格回屏、`bak` 不存在；`try/finally` 防异常丢库——与现有 `Program.cs:7929-7954` 的旧「复制 `_emptyEngine` + 改 engineRoot」完全解耦，G4 不再依赖 `_emptyEngine`/settings。② G5（`:717`）：G5 内自建 `_emptyEngine`（与现有 `Program.cs:7934-7939` 同拷贝清单）+ `PUT settings {engineRoot}` 断言 200/`effectiveRoot`；删 `engine/cli/package.json`；`PUT settings {theme}`（现有 `:7957-7958` 同法）经 `server.js:417` 置 `coreState=null`，`engine.js:100-105` 重新 `validateEngineRoot` 失败 → `GET /api/stacks` 503；UI 断言与现有 `:7961-7981` 一致。③ G6（`:717`）沿用失败态，驱动 `L("AddWiz.CatalogEmpty", "：" + L("AddWiz.CatalogFailed", Err(...)))`（`:7995`）与 `IncubateWizardViewModel.cs:134,151` 的引用模型一致（改值后自动跟随；zh `Common.Colon` 实测为「：」，`"："` 自算成立）。④ G7（`:717`）：`PUT engineRoot:null` 后 `engine.js:107-111` 自动探测发布 `engine-root`，断言 `effectiveRoot` 回到 `_engineRootDir`（现有 `:8012-8018` 同法），补三夹具/保留 `p5-smoke-*`/`stacksDir`/网格；`_emptyEngine` 清理。⑤ G2/G3（`:717`）：`SeedHomeStacks()` 的 `react-vite-web`（official、三文件与真实 `profiles/react-vite-web` 布局一致）、`StackDetailReadOnlyHint`/`StackDetailRemoveBtn`、403 PUT 与 `p5-smoke-std` 本地可编辑断言，与 D-SM-11.5/13.2/13.3 闭合。⑥ D11/12/14（`:717`）：现有 `Program.cs:7440-7499` 本就只用 `react-vite-web`（D13 用 `p5-smoke-broken`），与 `SeedHomeStacks()`/`p5-smoke-std` 分工不冲突；P5-D7 按 catalog origin 自算与 `IncubateWizard` 改造点一致；P5-E/F6/G1/A3/C7–C15 路径与端点改写点与代码一致。详见 §3；阻断来自 §4 的 R-1/R-2/R-3。 |
| F-7 | **已解决** | 写入顺序、marker 字段、逐状态恢复表、幂等/锁/损坏元数据边界与 v2 的必须修点逐项闭合；D-SM-17.2 的 10 例与恢复表一一对应并断言二次恢复幂等；未再发现会删除唯一有效副本的窗口（详见 §3.1）。仅 1 条非阻断文字问题见 R-10。 |
| 建议-1（Catalog 文案） | **已解决** | D-SM-15 表 `:567-568` 新值、D-SM-17.1 `:697` 计数、§3.4 `:864`、§4 `:876`、§7.2 `:976-977`、§7.5 `:1030`、更新记录 `:1041` 全部统一为 62 新 + 7 改 = 69 行、68 条不在快照、21 条占位符、白名单追加 67、585 键；脚本复核数字全成立（§1）。`IncubateWizardViewModel.cs:134,151` 实际引用两键；P5-G6 用 resw 计算，值改动自动生效。 |
| 建议-2（`cli.usage`） | **已解决** | D-SM-11 `:464` 已纳入改键表并写明「仅 stack 段与 `use --stacks` 一句、其余逐字保留」；实读 `engine/cli/lib/lang/zh-CN.js:5` 与 `en.js:5` 的旧文本确含「栈可为引擎随发栈」/「stacks may be engine-bundled」与旧 `stack <verb>` 三行，与设计逐处可对应；`cli.stack.usage` 仍单独有改键行 `:463`。 |
| 建议-3（G1-09/changelog） | **已解决** | §7.1 `:961` 已改「文末更新记录有 v1.0–v1.3」；更新记录 `:1038-1041` 含 v1.3 行，§7.3/§7.4 历史保留。 |

## 3. 重点复核明细

### 3.1 F-7 崩溃恢复协议与 10 例测试

**写入顺序（D-SM-8.4 `:342-348`）**：暂存落盘 + 全量校验（step 1）→ 若旧目标存在先 rename 到 `.staging/old-<name>-<ts>`（step 2）→ 原子写标记 `new-<name>.json`（step 3）→ rename 暂存为目标（step 4）→ 原子写 `installed.json`（step 5）→ 先删旧备份、再删标记（step 6）。所有目录换入都在同一库卷内（rename 原子），标记字段含 `schemaVersion/name/hadOld/oldDir/new(完整条目 E，含 version/files 指纹)/oldVersion/pid/ts`，足以区分 `committed(M,I)`（`I` 的 `source/repo/version` + `files` path/size/sha256 等于 `M.new`）与 `matchesNew(T,M)`（文件集合与每文件 size/sha256 逐项相等）。

**逐崩溃点闭合核对**（`T`=目标，`M`=标记，`O`=备份，`I`=`installed.json` 条目）：

| 崩溃/错误时点 | 磁盘状态 | 恢复表动作（`:350-360`） | 结论 |
|---|---|---|---|
| step 1 后 | 仅 `.tmp/` 暂存 | `M` 无、`T` 原样、`O` 无 → 只按 >1h 清暂存 | 不动有效目标 |
| step 2 后、step 3 前 | `T` 缺失、`O` 存在、`M` 无 | 无标记 + `T` 缺失 + `O` → `O` rename 回 `T`；`I` 不变 | 不动备份，幂等（第二次无 `O` 无操作） |
| step 3 后、step 4 前 | `T` 缺失、`O` 存在、`M` 存在 | 标记 + `T` 缺失 + `O` → 还原 `O`→`T` 后**删除 `M`** | 封住 v2 指出的「恢复后标记残留」窗口；第二次恢复不再删目标 |
| step 4 后、step 5 前（更新） | `T` 新、`O` 存在、`M` 存在、`I` 旧 | `committed` 假且 `O` 存在 → 删 `T`（未提交新副本）、`O` 还原 `T`、删 `M`；`I` 旧不变 | 旧副本在 `O`，不丢数据；幂等 |
| step 4 后、step 5 前（新装） | `T` 新、`O` 无、`M` 存在、`I` 无 | 未提交且无 `O`：`matchesNew` 真 → 将 `M.new` 原子写进 `I`（补提交）、删 `M`；假 → 保留 `T` 只删 `M` + warning | 绝不删目标；与 ④⑥ 用例一致 |
| step 5 后、step 6 前（更新） | `T` 新、`O` 存在、`M` 存在、`I` 新 | `committed` 真：保留 `T`，删 `O`（有）与 `M`；若 `matchesNew` 假则保留 `O` 只删 `M`+warning | 不删可能唯一可用备份 |
| step 6 删 `O` 后、删 `M` 前 | `T` 新、`O` 无、`M` 存在、`I` 新 | `committed` 真：保留 `T`，删 `O`（无）与 `M` | 安全 |
| step 2 后、step 3 前 + 标记写坏（仅 `.tmp-*`） | `T` 缺失、`O` 存在、`M` 无 | 按无标记 + 缺失 + 备份还原 `O`→`T`；`.staging/new-*.json.tmp-*` 随 >1h 清理 | 安全 |
| `M` 无 + `T` 存在 + `O` 存在（含 `I` 无当前条目） | 孤儿备份 | **不删/不动 `T`**、不换回 `O`；`O` 未满 1h 保留、>1h 清理 | 明确 v1.2 歧义（用例 ⑨） |
| `installed.json` 损坏/不可读 | 任意 | 按 D-SM-7.4 拒绝写（E-STK-8）；不做依赖 `I` 的提交/回滚；只做不依赖 `I` 的安全动作（`T` 缺 + `O` 在 → 还原 `O`→`T`，有 `M` 一并删），其余标记/备份保持 | 不会因元数据坏而删目标 |
| 恢复后清理 | — | 恢复全部完成之后才清 `.tmp/` 与 `.staging/` 中 >1h 残留（不删恢复刚消费/恢复的对象） | 清理顺序正确（用例 ⑩） |

**10 例覆盖对照（D-SM-17.2 `:708`）**：①=无标记+目标缺失+备份→还原；②=标记+目标缺失+备份→还原+删标记+第二次不再删目标；③=标记+目标缺失+无备份（`hadOld:false`）→只删标记；④=标记+目标匹配+无备份+`I` 无条→补提交；⑤=标记+目标匹配+无备份+`I` 新条→只删标记；⑥=标记+目标旧内容+无备份+旧条目→保留目标只删标记（v2 点名窗口）；⑦=标记+目标匹配+备份+`I` 旧条→回滚；⑧=标记+目标匹配+备份+`I` 新条→保留新目标清备份/标记；⑨=无标记+目标存在+备份（含无当前条目子例）；⑩=>1h 清理时序。用例断言均含幂等与日志；与恢复表无矛盾。「取锁后先恢复、恢复后才清 >1h」在 D-SM-8.5 `:361` 与 §5 `:888` 同步一致。

**F-7 唯一文字瑕疵（非阻断，R-10）**：`:348` 句「任一步发生显式错误 → 按下面同一规则同步回滚（恢复旧目录、删标记/暂存、不改 `installed.json`）」在「新装 step 5 写 `installed.json` 显式失败」时与恢复表 `:355` 的「无 `O` 且 `matchesNew` 真 → 补提交 `installed.json`」相互冲突——按括号应「不改 `installed.json`」（应删新目标+标记），按恢复表会尝试二次写 `I`；另外对 step 6 错误，按恢复表 `committed` 真不会回滚，但括号说「同步回滚」也略松。建议在 `:348` 明确「显式错误按恢复表执行，但新装未提交的显式错误一律删新目标与标记，不补提交」；这属于错误返回语义澄清，不影响崩溃窗口闭合。

### 3.2 F-5 夹具/设置/还原与旧段播种

- **G4 空态**（`:717`）：与现有 `Program.cs:7929-7954` 对照，v1.3 把「复制 `_emptyEngine` + PUT engineRoot」改为只 `Directory.Move(stacks, stacks.bak-p5g4)` + 建空目录；`GET /api/stacks` 在空库下 `core.readStackInventory` 返回空；UI `StacksStateText = PageStacks.Empty`（新值见 D-SM-15 `:561`）、`StacksGrid` 不在、`StacksNewBtn` 在（`StacksPage` 既有元素，新两段设计未删）；step ③ 删空目录→rename 备份回位→断言三夹具与 `StacksGrid`/`StacksCard` 回屏、`bak` 不存在；`try/finally` 保证 P6/PM 复用的三夹具不丢。**不依赖 `_emptyEngine` 与 settings**，设计口径与现有代码一致。
- **G5 引擎不可用**（`:717`）：现有 `Program.cs:7934-7939` 复制清单即 manifest + `engine/cli/package.json` + `engine/cli/lib`，`engine.js:55-76` 的 `validateEngineRoot` 只校验目录、manifest、cli 包、core 可加载，四项目标与设计拷贝清单一致；`PUT settings {engineRoot}` 返回 200 且 `settings.effectiveRoot` 为该目录（`server.js:362-419` + `engine.js:100-105`）；删 `package.json` 后 `validateEngineRoot` 在 `:65-67` 报 `srv.root.noCliPkg`，`PUT {theme}` 只改 theme 也走 `:417 coreState=null` 触发重载；`GET /api/stacks` 经 `getCore()` 抛 503（`server.js:73-84`）；UI 断言 `PageList.EngineDown` + `StacksStateSubText = Err(direct.Root)` + `StacksSettingsLink` 与现有 `:7961-7981` 一致。`if (direct.Status == 200) abort P5-G6` 保留。**G5 自带坏根，不再依赖 G4 留下的 fixture**。
- **G6/G7**（`:717`）：G6 文案 `AddWizCatalogEmptyText` 的驱动期望「resw 自算」与 `IncubateWizardViewModel.cs:151` 的 `S("AddWiz.CatalogEmpty", ...)` 一致（驱动当前写死 zh「：」，zh `Common.Colon` 实测为「：」，G6 在 P5 zh 段运行，不冲突）；G7 `PUT {engineRoot:null}` 后 `engine.js:107-111` 自探测发布 `engine-root`，现有 `:8012-8018` 已验证；补断言三夹具/保留的 `p5-smoke-*`/`stacksDir`/网格、清 `_emptyEngine`、无 `bak` 残留，逻辑闭合。
- **G2 官方只读**：`SeedHomeStacks()` 播种 `react-vite-web` 的 `installed.json` 字段（official/repo/version/files 含 size+sha256、固定 installedAt/updatedAt）满足 D-SM-7.3/D-SM-8.3；真实 `profiles/react-vite-web` 恰为 `profile.yaml` + `rules/frontend-rules.md` + `skills/frontend-specs/SKILL.md`，与设计三文件一致。断言链 `GET /api/stacks/react-vite-web`（`source:'official'`/`location:'library'`/`editable:false`）→ 详情 `StackDetailReadOnlyHint` 文案 + `StackDetailRemoveBtn` 在档（D-SM-13.2/13.3）→ 点 `rules/frontend-rules.md` 无 `StackDetailFileEditBtn` → `PUT /api/stacks/react-vite-web/file` 403（D-SM-11.5 `source==='local'` 才可写）且磁盘字节不变，闭合。
- **G3 本地自建可编辑**：`p5-smoke-std` 由 `POST /api/stacks` 创建（lib 根、source local），断言无只读提示、有 `StackDetailFileEditBtn`、`GET /api/stacks/p5-smoke-std` `editable:true`，与 D-SM-11.2/D-SM-13.2 一致；具体编辑/保存/取消仍由 C 段覆盖。
- **P5-D11/D12/D14 栈名**：现有 `Program.cs:7440-7499` 本就只用 `react-vite-web`（D11 预览/消息、D12 mounts+doctor PASS、D14 重名请求体），与 `SeedHomeStacks()` official 夹具、P5-E/K 的 usedBy 不冲突；`p5-smoke-std` 专供 C 段与 G3；`p5-smoke-broken` 仍供 D13。之前「二选一」在 v1.3 文本中已消除，全文无旧「二选一」残留。`SeedHomeStacks` 三枚夹具对 pre-P5 旧段无重复/冲突：`node-nestjs-mongo` 用于 F2/I-8/K/PM，`vue3-engine` 用于 S/P6，`react-vite-web` 仅 P5 段；p5 之前无旧段用它。
- **P5 夹具/路径**：`SafeProfiles`/`P5FirstHeading`/P5-A3 基线改读隔离 home 库、不再写读 `engine-root/profiles`（`:6102-6118` 的 `FirstStack()` 三文件条件会选中新增的 `p5-smoke-std`）；`P5-F6` 磁盘路径改库路径；`P5-G1` 删库目录；P5-C11 改「profile.yaml 原文只读、无编辑钮」与新 stack-file 端点（D-SM-11.5）一致；P5-C7~C15 改用 `/api/stacks/:name/file` 不再走 docs/`_p5EngProjId`。注意 R-6/R-7 的路径/文件细节。
- **旧段播种与 P6/PM 复用**：`Main` 在首启 `StartShell` 前 `SeedHomeStacks()`；P6-B 与 PM 回原隔离 home 时三夹具仍在；P6-B0 的 `p6-pure`/`p6-wiz` 见 R-1（不能靠 `SeedHomeStacks` 解决）。

### 3.3 文案与键数（D-SM-15）

见 §1 脚本结果：69 行 = 62 新 + 7 改、无重复键、21 占位符、68 条不在快照、`PageStacks.MarketRefresh` 走 R6、`StackWiz.PathPreview` 已在白名单故白名单追加 67、预期 585 键；D-SM-15 `:633-639`、D-SM-16 `:678`、D-SM-17.1 `:697`、§3.4 `:864-865`、§4 `:876`、§7.2 `:976-977`、§7.4 历史行、§7.5 `:1030`、更新记录 `:1041` 的计数全部一致。`AddWiz.CatalogEmpty`/`CatalogFailed` 新值与 D-SM-15 表一致，且与 `IncubateWizardViewModel.cs:134,151` 的实际引用键名一致；`cli.usage` 改动点见 §2 建议-2 行。D-SM-11 短句表 59 行无重复、en 无 CJK/全角；`cli.usage`/`cli.stack.usage` 实际在 `lang/{zh-CN,en}.js` 均有键。

## 4. 回归检查（与现有代码/测试的冲突）

| 编号 | 检查 | 结果 | 证据/说明 |
|------|------|------|-----------|
| R-1 | 发布闭包 `engine-root` 能否继续作为 F1/P3/P6-B0 的项目根 | **阻断** | `EngineGuiWinUI.csproj:79-85` 只拷 `engine-manifest.json`、`engine/cli/package.json`、`engine/cli/lib/**`、`engine/gui/server.js`、`engine/gui/lib/**`、`engine/doc-center/**`、`profiles/**`——**从不拷 `.claude/`**；D-SM-6 `:284` 删 `:85` 的 `profiles/**`，且 `:290` 明确 `validateRoot` 不变。`core.js:31-41` 仍要求根下有 `.claude/` 或 `profiles/`。迁移删 `profiles` 后，`POST /api/projects {root: engine-root}` 在 `Program.cs:812-818`（全量 F 段，失败后 I–N 断链）、`:3521-3526`（p3only F1 回退）、`:8754-8764`（P6-B0 `p6-pure`，全量 p6only 都走）必 400；`smoke.ps1`/`smoke-ui.ps1` 的 `dotnet publish` 输出不会有 `.claude`。D-SM-17.4 `:716` 只列夹具栈名与 P5 路径，未列这 3 处项目根夹具；D-SM-6/16 未加 `.claude` 闭包项。全量冒烟（D-SM-17.1 #7）按设计实现必红。 |
| R-2 | 去掉 P5-A2 引擎目录注册后 p5only 是否可走通 | **阻断（p5only）** | v1.3 `:717` 指令「P5-A2 去掉引擎目录注册与 `engine.projectId` 断言」；但 `GoAddPage()`（`Program.cs:6481-6489`）在点击添加前仍 `if (!ListReady()) return false;`，`ListReady()`（`:2127`）等 `FindId(CardId(_f1Id))`；p5only 入口（`:317-325, 6051-6053`）隔离 home 预置只有 settings，无任何项目；旧 P5-A2（`:6606-6626`）正是为 `p5only` 补注册项目（注释原文「p5only 下 F 段没跑——按 root 找/补注册，幂等」）并设 `_f1Id/_f1Root`。删掉后 `_f1Id` 为空，P5-D1（`:7271`）/D11/D13/D14 的 `RunWizardToPreview` 均会在 `GoAddPage` 卡 10s 失败，D 段及之后 abort。全量跑虽依赖 F1 的 `_f1Id`，但 R-1 会让 F1 本身先失败；两模式没有一条稳。 |
| R-3 | P5-C4 逐字芯片断言是否随新 UI 更新 | **阻断（P5-C4）** | `Program.cs:6827-6837` 的 `expect` 只拼 `layers + PageStacks.EnvChip + PageStacks.AssetCounts`，并 `chips.SequenceEqual(expect)`；D-SM-12.2 `:509` 要求卡片追加作者/版本/来源芯片，D-SM-13.1 `:524` 明确详情 `StackDetailChips`「沿用 `StackCardVm.BuildChips` 并追加作者/版本/来源芯片（与卡片同一投影）」；`StacksViewModel.cs:82-91` 现 `BuildChips` 只有 layers/env/assets。按设计实现新 UI 后 P5-C4 的 chips 必含额外文本（version/source，`p5-smoke-std` 通常还有 author），`SequenceEqual` 必失败。D-SM-17.4 的 P5 改写清单（`:717-718`）未列 P5-C4/P5-B6 自适应更新；B6 是子集检查可过，C4 是精确序列必红。 |
| R-4 | CLI 单测中直接读仓库 `profiles/` 的文件是否已列入改写 | **阻断（CLI 测试）** | `engine/cli/test/yaml.test.js:11` 读 `profiles/node-nestjs-mongo/profile.yaml`、`:31` 读 `profiles/vue3-engine/profile.yaml`（`REPO_ROOT = path.resolve(__dirname,'..','..','..')`）；`git ls-files profiles` 实跑 97 个文件，D-SM-6 第二段删 `profiles/`。D-SM-17.2 的改写清单（`:706-710`）列了 `stack.test.js`/`cli.test.js`/`combo.test.js`/`use.test.js`/`pack.test.js`/`check.test.js`/`doctor.test.js`/`workflow-templates.test.js`/`i18n.test.js`，**未列 `yaml.test.js`**；删除后这两个真实 YAML 回归例必 ENOENT，`cd engine/cli && node --test`（D-SM-17.1 #1）不绿。应把 `yaml.test.js` 改为临时/固定夹具 YAML（保留流式数组/注释解析断言）并写入 D-SM-17.2。 |
| R-5 | P5-A3 `SafeProfiles()` 改读库路径后是否会混入 `.tmp`/`.staging` | **需修（中）** | `SafeProfiles()` 现逻辑（`Program.cs:6133-6136`）是 `Directory.GetDirectories(<dir>)` 全部目录名；改读 `<isoHome>\.ai-project-engine\stacks` 后，设计 D-SM-7.2 库布局在同目录下还有 `.tmp/`（下载暂存）与 `.staging/`（旧备份/标记，`:323-324`）。若 stack-store 初始化/首次写操作创建这两个目录且创建时点在 P5-A3 基线（`:6628-6630`）之后，`SegP5FinishA3` 的 `added.All(n => n.StartsWith("p5-smoke-"))`（`:6667`）会把 `.tmp`/`.staging` 计入新增而失败。设计应写明 SafeProfiles 只取含 `profile.yaml` 的栈目录或过滤 `.` 开头目录。 |
| R-6 | `P5FirstHeading` 读库路径时逻辑前缀映射 | **需注意（低-中）** | 新 `/api/stacks/:name` 的 `files` 按 D-SM-11.2 `:426` 仍保留逻辑前缀 `profiles/<name>/<rel>`，`Program.cs:6891` 取到的 `rulesFull` 形如 `profiles/p5-smoke-std/rules/backend-rules.md`；现 `:6893` 是 `P5FirstHeading(Path.Combine(_engineRootDir, rulesFull.Replace('/', '\\')))`。设计 `:717` 只说 P5FirstHeading「改读 `<isoHome>\.ai-project-engine\stacks`」，实现时必须剥掉逻辑前缀（`<stacks>\p5-smoke-std\rules\backend-rules.md`），否则会去读 `<stacks>\profiles\p5-smoke-std\...` 导致 C7/C13 一级标题读空；建议在设计中写出映射式。 |
| R-7 | `p5-smoke-std` 第三文件由谁创建 | **需注意（低）** | 设计 `:717` 写 `p5-smoke-std` 要有 `rules/backend-rules.md`、`skills/stack-specs/SKILL.md`、`skills/stack-specs/backend-01-architecture.md` 三个带一级标题的文件，但只点出默认 `skillTemplate()` 没有相对链接；实际 `stack-scaffold.js:129-131` 默认只生成 `profile.yaml` + `rules/<layer>-rules.md` + `skills/stack-specs/SKILL.md`，**根本不生成 `backend-01-architecture.md`**。驱动需同时新建该文件并写入链接；建议把「创建第三个文件」写明，避免只改 SKILL.md 文本导致 C13 目标不存在。 |
| R-8 | `P5-D7` / `origin` 措辞 | **轻微** | `:717` 写「`AddWiz.LegacyStack`（legacy）」，而 F-6/D-SM-13.6 `:532` 的 catalog `origin` 值域是 `'library'|'engine'`（legacy 投影为 `engine`）；驱动应按 `origin === 'engine'` 取 LegacyStack，不能被括号 `legacy` 误导成枚举值。D-SM-13.6 已明确，属文字小瑕疵。 |
| R-9 | `SeedHomeStacks` 重启复用 home 的表述 | **轻微** | `:716` 写「`StartShell` 重启（P6/UC/语言切换）复用同一隔离 home，夹具持久」；实读 P6-A 用独立 `_homeEn`（`Program.cs:8463,8531-8539`）并清空重建，UC-13/14 用 `home13/home14`（`:13126-13134,13176-13188`）；P6-B 起点才回 `_home`（`:8737-8742`），PM 用 `_home`。P6-A/UC 不使用栈夹具，实际不撞，但表述不准；建议改为「重启回原隔离 home 的段（P6-B 起/PM）复用」。 |
| R-10 | F-7 显式错误回滚句与新装补提交分支 | **轻微** | 见 §3.1 末；建议 `:348` 区分显式错误（新装未提交删目标+标记、不改 `installed.json`）与崩溃恢复表（可补提交），避免实现按「同一规则」把新装显式失败又补写进 `installed.json`。 |
| R-11 | D-SM-15/11 计数与旧键/错误码残留 | **通过** | 脚本复核 69/62/7/68/67/585/21/530 全成立；`check-res-keys.mjs` 基线 530 exit 0；D-SM-11 59 行无重复、en 无 CJK/全角；全文活动章节无旧 `origin:'library'|'legacy'`、无 `srv.market.notInstalled`/`scaffoldNameTaken` 活动定义、无 E-STK-7/10 列入 400 的残留；`StackDetail.EngineNote/NotRegistered/...` 只出现在删除/历史/考古说明；§7.4/§7.5/更新记录自洽。 |

## 5. 放行建议（必须修）与可选

**必须修（均为设计文档 `00-decisions.md` 的改写，不需改代码）**

1. **补全「发布闭包 `engine-root` 作为项目根」的闭环（R-1）**：在 D-SM-6/D-SM-16 与 D-SM-17.4 明确一条方案并落到文件/夹具清单：例如给发布闭包增加 `.claude/`（更新 `EngineGuiWinUI.csproj` 闭包、`build-winui.yml` 允许目录清单、README/RELEASING 闭包说明，且 CI 不得禁止 `.claude`）**或**把 F1/P3 回退/P6-B0 的 `POST /api/projects {root: engine-root}` 改为注册带 `.claude/` 的临时 fixture 项目（并同步 `OverviewRowByNote("smoke-proj"/"p6-pure")` 断言）；二选一写清，并把 F1/P3/P6-B0 加入 D-SM-17.4 旧段改写清单（反向验证 ⑨ 同步）。
2. **修 P5-A2 与 `--p5only` 的冲突（R-2）**：保留一个 P5 项目夹具（可在 P5-A2 用带 `.claude` 的隔离目录 `POST /api/projects` 注册，供 `ListReady()`/`_f1Id` 使用，不必是引擎根），或改 `GoAddPage/ListReady` 在空项目列表下也能进添加页；并在 D-SM-17.4 写明 p5only 的预期仍绿。同时把 P5-A2 「去掉 engine.projectId 断言」的改动明确为保留 `_f1Id` 锚点或提供替代。
3. **补 P5-C4 芯片期望改写（R-3）**：在 D-SM-17.4 的 P5 改写清单增加：`Program.cs:6827-6848` 的 `expect` 按 D-SM-12.2/13.1 追加作者（有 author 才加）/版本 `PageStacks.VersionChip`/来源 `PageStacks.Source*` 芯片，顺序与 `StackCardVm.BuildChips` 一致（B6 子集检查可不动，但 C4 精确序列必须同步），并注意 `p5-smoke-std` 来源为 local、版本 `0.1.0`。
4. **补 `yaml.test.js` 改写（R-4）**：在 D-SM-17.2 既有测试改写清单加 `engine/cli/test/yaml.test.js`（`:11,:31` 两例改为临时/固定夹具 `profile.yaml`，保留流式数组、引号值、键后注释的解析断言），否则删除 `profiles/` 后 CLI 全量测试必红。

**可选（不阻断，但建议同版一并写清）**

- R-5 SafeProfiles 过滤 `.tmp`/`.staging` 或只列含 `profile.yaml` 的目录；R-6 写明 `profiles/<name>/` 逻辑前缀到库目录的剥离；R-7 写明 `p5-smoke-std` 需自建 `backend-01-architecture.md` 并写相对链接；R-8 把 `legacy` 括号改为 `origin:'engine'`；R-9 修正 StartShell home 表述；R-10 澄清 F-7 显式错误回滚与新装补提交的边界。

## 6. 范围声明

- 本复核只读设计文档与源码/测试，除写入本记录 `engine/design/engine-stack-market/01-gate1-recheck-v3.md` 外未改任何文件；未运行会改文件的命令，未做 git 写操作；未修改 `00-decisions.md`、代码、`engine/INDEX.md` 或历史复核记录。
- 本次未跑完整测试/构建/冒烟与网络；上述结论基于设计文本、代码实读与只读校验脚本。R-1/R-2/R-3/R-4 均有当前源码行号或实跑输出支撑，不是推测。
