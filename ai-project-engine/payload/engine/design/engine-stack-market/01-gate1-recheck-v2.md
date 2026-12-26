# Gate 1 复核记录（v2）— engine-stack-market（v1.2 设计修订）

> 📎 **参考示例（demo）——全文级声明**：本复核记录中出现的仓库名/所有者（`xyztony999/ai-project-engine`、`xyztony999/ai-project-engine-stacks`）、测试栈名（`demo-stack`、`p5-smoke-*` 等）、版本号（`0.1.0`、`1.0.0`、`1.2612.3` 等）、示例路径与命令行片段一律是公开常量、中性示例或占位说明，只用于指称设计里的断言与证据位置；真实版本以 `engine-manifest.json` 的 `engine.version` 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 为准。

| 项 | 值 |
|----|----|
| 模块 | engine-stack-market（独立技术栈仓库 · 技术栈广场 · 本地用户栈库；目标版本 v1.2612.3） |
| 复核对象 | `engine/design/engine-stack-market/00-decisions.md` v1.2（2026-12-26，1012 行） |
| 对照记录 | `engine/design/engine-stack-market/01-gate1-recheck.md`（v1.1 复核，F-1~F-8） |
| 复核时间 | 2026-12-26 |
| 执行者 | Gate 1 换人复核员（只读核对；除本复核记录外未改任何文件） |
| 判定 | **FAIL**（F-1/F-2/F-3/F-4/F-6/F-8 已解决；F-5 部分解决、F-7 部分解决——各仍有会让实现出错/数据丢失或冒烟必红的硬缺口，见 §2、§4） |

## 0. 结论先行

v1.2 对 F-1~F-8 的修订大多落到真实代码/测试行号，且 WinUI 文案重算经本次脚本复核与冻结快照/白名单实况一致（67 行 = 62 新 + 5 改、66 条不在快照、1 条 `PageStacks.MarketRefresh` 走 R6 且 en 同值、白名单追加 65 条、预期 585 键；当前基线仍为 530 键通过）。**但以下两处仍会让实现做错，判定 FAIL**：

- **F-7（阻断）** 崩溃恢复把「有 `new-<name>.json` 标记、目标存在但是旧内容、且没有 `old-*` 备份」这一在**设计自己规定的写入顺序**下可达的崩溃窗口，按「目标与标记不符 → 删目标、把最新 `old-*` 换回」处理：此时根本没有 `old-*`，会把唯一可用的旧栈目录删掉且 `installed.json` 仍指旧条目。另一分支「有标记 + 目标缺失 + `old-*` 存在」恢复旧目录后没写「删标记」，下一次恢复/写操作会再次判不符并删目标（备份已被消费）。D-SM-17.2 的四例测试没有覆盖这两个窗口。
- **F-5（部分解决）** P5-G4 的空态方案改成直接 rename `<isoHome>\.ai-project-engine\stacks`，但未交代原有 `_emptyEngine` 夹具/`PUT settings {engineRoot: _emptyEngine}` 的去留；现有 P5-G5（以及级联的 P5-G6/G7）依赖 G4 留下的 `_emptyEngine` 与 engineRoot 设置来制造 503（`Program.cs:7934-7958, 8012`）。按 v1.2 文字「改为…」实现 G4 而不动 G5，G5 删不到文件、`PUT settings {theme}` 重载正常引擎，`GET /api/stacks` 返回 200，P5-G5~G7 必红。必须明确 G5 自建坏引擎根（或 G4 保留 `_emptyEngine` 设置）并同步断言。

此外发现若干**不阻断但应顺手修正**的残留（见 §3）：`AddWiz.CatalogEmpty`/`AddWiz.CatalogFailed` 仍写「引擎目录」；`cli.usage` 仍列旧 `stack list/scaffold/adopt/forget` 语义；§7.1 G1-09 行仍写「更新记录有 v1.0 与 v1.1」；P5-G2 新断言「官方栈只读」缺少官方来源夹具的明确落点。

## 1. 本次复核实跑与未跑

**实跑（只读；除写入本记录外未改仓库）**

- `node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：530 键成对 · 14 条规则通过`，`EXIT=0`（当前基线；7 个拟删键当前都存在，5 个改值键当前都存在且 62 个新键当前都不存在）。
- 只读 Node 脚本解析 `00-decisions.md` D-SM-15 表格（`:543-611`）并与冻结快照 `engine/gui-winui/tools/vue-lang-baseline/{zh-CN,en}.mjs`、`check-res-keys.mjs` 白名单比对：
  - **67 行 = 62 新 + 5 改**，无重复键；改值键为 `PageStacks.Empty`、`StackDetail.GuideSub`、`StackWiz.NameHint`、`StackWiz.PathPreview`、`AddWiz.BundledStack`；
  - 19 条带占位符键 zh/en `{nN}` 集合与顺序一致、无坏占位符；67 条 en 值无 CJK/全角、R14 禁用词 0 命中；
  - **66 条 zh 值不在快照**，1 条 `PageStacks.MarketRefresh`「刷新」命中 `gui.dom.refresh` 且 en 同为 `Refresh`（R6 可过，不列白名单）；
  - 追加白名单 = 66 - `StackWiz.PathPreview`（原已在白名单 `:163`）= **65 条**（61 新白名单 + 4 改值），与设计口径一致；
  - 预期键数 `530 - 7 + 62 = 585`。
- 只读脚本解析 D-SM-11 短句表（`:422-482`）：58 行、无重复键、en 无 CJK/全角。
- 实读对照：`engine/gui-winui/tools/smoke-ui/Program.cs`（`:305-398` Main 启动序、`:1517-1518` 剔除 HOME 传递中的 BACKEND_ROOT、`:2377,2461,2481,2714,2741-2749,2960-3000,3055-3066,3080-3082,3099-3101,4651-4654,5167,6102-6118,6133-6136,6568-6670,6885-6900,7217-7235,7368-7384,7438-7500,7635-7656,7860-8012,8773,9054,10229`）、`engine/gui-winui/Views/Sections/ActivateSection.xaml.cs:176-185`、`Views/Controls/IncubateWizard.xaml.cs:17-38`、`engine/gui/lib/stack-scaffold.js:70-118`、`engine/cli/lib/stack.js:128-145`、`engine/cli/lib/core.js:532-545,884-898,1144-1151`、`engine/gui/server.js:490-543`、`engine/gui-winui/Infrastructure/EngineApi.Stacks.cs:49`、`engine/cli/bin/engine-cli.js:60-79`、`engine/cli/lib/lang/{zh-CN,en}.js:42,45,203`、`engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json:416`、`engine/gui-winui/tools/check-res-keys.mjs`。

**未跑（本复核不伪造结果）**

- 未跑 `node --test`（cli/gui）、`dotnet build`、`smoke.ps1`、`smoke-ui.ps1`、栈仓脚本或任何网络访问；这些仍属第二段验证。
- 除本复核记录外未改设计文档/代码/INDEX，未做 git 写操作。

## 2. F-1 ~ F-8 逐条复核

| 编号 | 结果 | 证据与说明 |
|------|------|------------|
| F-1 | **已解决** | `00-decisions.md:698`（D-SM-17.4）已把 `node-nestjs-mongo` 夹具改为 **`requires_env: [BACKEND_ROOT]`** 并写明 K-2/K-3 依赖；`:997` §7.4 同。实读 `Program.cs:2714` 注释、`:2741-2749` K-2 断言（C-08 非 pass + detail 含 `E-07` + 修复行/修复框）、`:3055-3066,3080-3082` K-3 填 `_f2Root` 后 C-08 变 pass；`core.js:884-898` 空数组直接 pass、`lang/zh-CN.js:210` 的 `cli.check.c08.missing` 文案确含 `E-07`；`Program.cs:1517-1518` 启动壳时从子进程环境移除 `BACKEND_ROOT`（K-2 前提成立）；`core.js` 的 `doctor` 确不检查 `requires_env`（仅 C-08 `:884-898` 与 activateCombo `:1144-1151` 引用），doctor 判定 `:538` 仍按 fail/warn 汇总。另两枚夹具写明 `requires_env: []`（`:698`）。 |
| F-2 | **已解决** | `00-decisions.md:529`（D-SM-14.2）明确新增 `ActivateSection.MutedPart` 三分支：`project→OriginLocal`、`library→OriginLibrary`、`engine→OriginEngine`（未知兜底 project）；`:737` §2.1、`:586` 新键 `Activate.OriginLibrary`、`:619` R8 引用点声明一致。实读 `ActivateSection.xaml.cs:176-185` 现为两分支（`:178`），改三分支后 `Activate.OriginLibrary` 有唯一代码落点。`00-decisions.md:700`（D-SM-17.4）明确同步改写冒烟 `Program.cs:3099-3101 Muted()` 为三分支、并说明 L-1（`:2960-3000`，实际逐行用 `Muted()` 在 `:2979,2989`）会列出播种后的 library 栈（含「本地栈库」）。`Program.cs:3099-3101` 实读仍为两分支，与复核意见吻合。 |
| F-3 | **已解决** | `00-decisions.md:398`（D-SM-10.3）定死：E-STK-1 只属于 scaffold（GUI `POST /api/stacks` 与 CLI `stack scaffold` 都调 `stack-scaffold.js:113-118` 的 `scaffoldStack(libraryRoot, req)`，目标存在→E-STK-1 + `t('srv.stackScaffold.nameTaken')`；`stack.js` 删除旧 `:133-135` 预检、`cli.stack.scaffoldNameTaken` 两语言同步删）；E-STK-6 只属于 install 遇 `source:'local'` 同名（`srv.stacks.installNameTaken`/`cli.stack.installNameTaken`）与 adopt 同名（`cli.stack.adoptNameTaken`）。§2.3 `:763,768`、D-SM-11 短句表 `:427,439,452,453,483`、D-SM-17.2 `:691-692` 一致；全文 grep `scaffoldNameTaken` 只剩 §0.4 考古与删除说明。实读 `stack-scaffold.js:113-118`（`:117` 硬编码中文）与 `stack.js:131-135`（`:134` E-STK-6 预检）确为设计所述现状。附注：`:398` 的退出码括号列表未列 E-STK-1，但同句「其余 E-STK → 3」与 §2.3 `:779` 均含 E-STK-1（3），不构成歧义。 |
| F-4 | **已解决（附注）** | 设计 `:516`（D-SM-13.6）、`:549-550`（D-SM-15 表）、`:615-621`、`:700`、`:1000`：`IncubateWizard.CatalogRowVm` 改为按 `/api/engine/catalog` 的 `origin` 取文案（`engine→AddWiz.LegacyStack` 新键、其余→`AddWiz.BundledStack` 改值「本地栈库」），P5-D7 按 origin 自算；`cli.list.legend`、`cli.check.c07.assetMissing` 纳入 D-SM-11 改键表（`:450-451`），`renderList` `:74` 标记逻辑不变说明在 §7.4。实读 `IncubateWizard.xaml.cs:17-38`（`:30` 无条件 `AddWiz.BundledStack`）、`Resources.json` zh/en `:416` 旧值、`Program.cs:7368-7384` P5-D7 现状、`lang/{zh-CN,en}.js:42,203` 旧文案，均与设计一致。本次脚本核对 D-SM-15：**62 新 + 5 改 = 67 行、66 条不在快照、白名单追加 65、585 键**全部成立（见 §1）。附注（不阻断但建议 v1.3 顺手改，见 §3）：`AddWiz.CatalogEmpty`/`CatalogFailed` 仍写「引擎目录…」；`cli.usage` 仍列旧 stack 动词与 scaffold/ownership 说明。 |
| F-5 | **部分解决** | **已修正**：D-SM-17.4 `:698` 旧段依赖改为 F2/I-8/K=`node-nestjs-mongo`、S=`vue3-engine`（`:4651-4654,5167`）、P5-D/E/G=`react-vite-web`（`:7440-7499,7635-7656,7898`）、P6=`vue3-engine`（`:8773,9054`）、PM=`node-nestjs-mongo`（`:10229`），与实读一致；`:699` 补齐 `p5-smoke-std` 三文件一级标题 + `SKILL.md` 相对链接（默认模板 `stack-scaffold.js:75-93` 确无链接；`FirstStack()` `:6102-6118` 的三文件条件会选中它；C13 `:7217-7235` 依赖）；P5-G4 的空态方案本身写清 rename/建空/断言/还原。**未闭环**：① P5-G4 改为 rename 后，不再交代原 `_emptyEngine` 夹具与 `PUT settings { engineRoot: _emptyEngine }`（现 `Program.cs:7934-7942`）的去留；现有 P5-G5 直接删 `_emptyEngine/engine/cli/package.json` 再 `PUT settings { theme }`（`:7957-7958`）来触发重载失败，P5-G6 复用同一失败态、P5-G7 最后 `PUT engineRoot: null` 还原（`:8012`）。严格按「P5-G4 改为 rename → P5-G5 四步保留」实现，G5 时 engineRoot 是正常发布目录、`_emptyEngine` 甚至不存在，`GET /api/stacks` 返回 200，P5-G5~G7 必红——必须写明 G5 自行建坏引擎根/设 engineRoot，或 G4 保留 `_emptyEngine` 设置并在还原后保持给 G5。② P5-G2 新断言「官方栈只读」需要 `source:'official'` 栈，但 `SeedHomeStacks` 写「`source:'local'` 或 `official` 均可」未指定哪枚官方/如何构造，建议钉死。③ P5-D11/12 用 `react-vite-web` 还是 `p5-smoke-std` 仍是「二选一」，D 段断言需随之定死（不阻塞但实现者要自行拍板）。 |
| F-6 | **已解决** | §2.1 `:737` 把 `origin` 统一为 `project\|library\|engine`（`legacy→engine` 投影）并写明 `/api/engine/catalog` 与 `/profiles` 共用；D-SM-11.2 `:413`、§3.1 `:800` 改为 catalog `origin:'library'\|'engine'` + `location:'library'\|'legacy'`；D-SM-13.6 `:516` 的 `CatalogStack.Origin` 值域同步为 `library\|engine`；D-SM-17.3 `:694` 测试矩阵同口径。实读 `EngineApi.Stacks.cs:49` 确有 `Origin` 字段、`server.js:502` 现状为全 `engine`，改后自洽；全文 grep 已无 catalog `origin:'library'\|'legacy'` 的旧口径。 |
| F-7 | **部分解决（阻断）** | D-SM-7 `:324`、D-SM-8.4 `:342-345` 确实新增了 `.staging/new-<name>.json` 待提交标记、目标按标记校验补提交/回滚、无标记按 `installed.json` 对账、恢复后才清 >1h；D-SM-17.2 `:690` 加到四例；§5 `:870` 同步。**但仍有两个可达的硬窗口**：① 写入顺序是「先写 marker（`:342`）→ 若目标存在再 rename 到 old-* → rename 暂存目录为目标」。若在「写 marker 后、rename 目标为 old-* 前」崩溃：目标存在且是旧内容、marker 存在、**没有 `old-*` 备份**。恢复走 `:343` 有标记②「目标存在：按 `E.files` 校验 → 不符 → 删目标、把最新 `old-<name>-*` rename 回目标、删标记」——没有 `old-*` 可换回，结果删掉唯一的旧栈目录而 `installed.json` 仍保留旧条目。② 若崩溃发生在「marker 已写 + 目标已 rename 成 old-*、暂存尚未 rename 成目标」：目标缺失、marker 存在、`old-*` 存在；`:343` 有标记① 只说「有 old-* 就把最新一份 rename 回目标（恢复旧态，installed.json 保持旧条目）」，**没有说删 marker**（只在「没有 old-*」分支写「只删标记」）。恢复后旧目标 + 新 marker 共存，下一次取锁/写操作再判目标与 `E` 不符 → 又走「删目标 + 找 old-*（已被消费）」→ 删目标。四例测试（`:690`）只覆盖 marker 目标相符且有备份、marker 目标不符有备份、无 marker 不符有备份，未覆盖上述「marker 存在但无备份」与「marker 回滚后清标记」窗口。另「无标记有备份」分支的「无当前条目视为孤儿目标，删目标」语义也未说是否换回备份，建议一并厘清。 |
| F-8 | **已解决** | D-SM-11.4 `:417` 的 400 列表改为「仅 E-STK-1/2/3/4/5/6/8/9/14/15、E-DOC-2/3」，明确 **E-STK-7→404**（remove 404 `srv.stacks.notFound`、update 404 `srv.stacks.notInstalled`）、**E-STK-10→404**（`srv.market.notFound`）；§2.3 `:766` E-STK-4 新含义补上「`remove` 遇 `source:'legacy'` → E-STK-4/`cli.stack.legacyReadOnly`」，`:769,772` 与 §3.1 `:792-797` 状态码一致，全文无 E-STK-7/10 列入 400 的残留。 |

## 3. 其他残留 / 观察（不单独阻断，但建议一并修正）

- `AddWiz.CatalogEmpty`（zh「引擎目录为空或不可读{n1}」/en「The engine directory is empty or unreadable{n1}」）与 `AddWiz.CatalogFailed`（「引擎目录读取失败」）未进 D-SM-15 改值表；去内置后 `/api/engine/catalog` 来源为本地栈库 + legacy，用户可见文案仍说「引擎目录」失实（现有 P5-G6 仍按旧文本断言，故不改也不会撞测试，但属与 F-4 同类的残留）。建议改值并重算白名单/键数（或确认保留理由）。
- `cli.usage`（`lang/{zh-CN,en}.js:5`）未纳入 D-SM-11 改键表，仍是 `stack list/scaffold/adopt/forget` 旧说明（「引擎仓骨架+ownership 登记」「engine repo」）；仅 `cli.stack.usage` 被改。`--help` 输出会与 D-SM-10 新语义不一致，建议纳入改键表。
- §7.1 G1-09 `:943` 还写「更新记录有 v1.0 与 v1.1」，实际已有 v1.2；仅文档自检文字陈旧。
- D-SM-16 `:660` 的 WinUI README 清单写「本批 65 条白名单」与 D-SM-15 一致；§7.4 各计数与本次脚本一致，无口径矛盾。
- 除上述外，全文交叉核对未发现新的同名两值域、错误码/键名冲突或与现有代码/测试行号不符的硬矛盾。

## 4. 放行建议

- **判定：FAIL**。F-1/F-2/F-3/F-4/F-6/F-8 已解决；必须再修以下两点（可只改 `00-decisions.md`）后再放行：

1. **修 F-7 的崩溃恢复状态机与测试**：
   - 处理「有 `new-<name>.json` + 目标存在 + 无 `old-*` 备份」窗口：要么把写入顺序改为「目标存在先 rename 到 `old-*` → 再写 `new-<name>.json` → rename 暂存目录为目标」，要么明确无备份时目标就是唯一旧副本（校验/保留目标、只删标记，绝不删目标）；二者择一写进 D-SM-8.4。
   - 「有标记 + 目标缺失 + `old-*` 存在」恢复旧目标后必须明确删除标记；确保任一分支恢复旧态后 `.staging/new-<name>.json` 不残留（否则下一次恢复会再次删目标）。
   - 修正「无标记有备份 + 无当前条目」子分支是否换回备份的表述。
   - D-SM-17.2 `:690` 增加对应崩溃用例（marker+目标旧+无备份保留目标；marker+目标缺失+old-* 恢复并清标记；无标记+孤儿目标+备份的处理），并保留「恢复后才清 >1h」断言。
2. **补全 F-5 的 P5-G4/G5 衔接**：
   - 明确 P5-G4 的 rename 方案执行后，`_emptyEngine` 夹具与 `PUT settings {engineRoot:_emptyEngine}` 是保留还是删除；若删除，必须写明 P5-G5 如何自建坏引擎根（例如保留 `_emptyEngine` 副本、在 G5 复制/设置并删除 `engine/cli/package.json`）以保证 `GET /api/stacks` 503 与 P5-G6/G7 级联断言成立；同时把 D-SM-17.4 `:699` 的「P5-G5 四步保留」与现有 `Program.cs:7934-7958,8012` 的实际步骤对齐。
   - 顺带定死 P5-G2「官方栈只读」用的官方来源夹具与 P5-D11/12 的栈名选择（`react-vite-web` 或 `p5-smoke-std` 二选一落地）。
3. **建议（非阻断）** 在下一版一并处理 §3 的 `AddWiz.CatalogEmpty`/`CatalogFailed`、`cli.usage` 文案与 G1-09 更新记录描述；若改 WinUI 文案，重跑 `check-res-keys.mjs` 并重算 67/65/585 口径。

## 5. 范围声明

- 本复核只读设计文档与源码/测试，除写入本记录外未改任何文件；未运行会改文件的命令，未做 git 操作；未修改 `00-decisions.md`、代码、`engine/INDEX.md` 或历史复核记录。
- 本次未跑完整测试/构建/冒烟；上述结论基于设计文本、代码实读与只读校验脚本。
