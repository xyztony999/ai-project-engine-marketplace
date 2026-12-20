# engine-gui 项目开源标记与开源架子 — 文档同步实施记录（DR-03）

> 📎 **全文级参考示例（demo）声明**：本记录里的项目名、夹具名、路径、版权人与示例值一律是中性示例或占位符，不对应任何真实项目配置；不记录本机 git 用户名的真实值。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-project-opensource（文档同步段） |
| 依据 | 同目录 `00-decisions.md` v1.2（D-OS-29 文档同步清单；D-OS-31 文档树分组；其余 D-OS 条款为行为依据） |
| 日期 | 2026-12-20 |
| 阶段 | 文档同步（DR-03） |
| 本步改动文件 | `README.md`、`engine/gui/README.md`、`engine/manual/04-workbench.md`、`engine/manual/05-new-project.md`、本记录 |
| 纪律 | 只改文档（`.md`），不改代码与测试，不 git commit；未动 `engine/INDEX.md`、`profiles/`、`.claude/`、`engine/gui/src-tauri/` |

## 1. DR-03 清单逐项对照

| # | 清单项（设计里的位置） | 本步结果 | 改了哪一节 / 为什么不用改 |
|---|----------------------|---------|--------------------------|
| 1 | `README.md`（仓库根）「核心特性」里工作台那一条（原 :31） | 已改 | 「核心特性」最后一条（现 :31）：补「孵化向导（可生成开源架子）」「开源标记（自动识别 + 手动标注）」「文档树（按项目文档 / 引擎手册 / profile 分组）」。版本号与徽章未动（D-OS-29 明示不在本模块范围） |
| 2 | `engine/gui/README.md` 结构块 `lib/registry.js` 一行（原 :10） | 已改 | 结构块第 3 行（现 :10）：改为「仅存路径、备注与开源手动标注；支持改绑」 |
| 3 | 同上 `lib/docs.js` 一行（原 :11） | 已改 | 结构块第 4 行（现 :11）：树描述加「根目录约定文档单独成节」 |
| 4 | 同上新增 `lib/opensource.js` 一行 | 已改 | 结构块新增第 5 行（现 :12）：开源自动识别（只看项目根目录的许可证文件与 package.json 的 license 字段；纯函数、不抛错） |
| 5 | 同上列表页与详情页说明（原 :34-38） | 已改 | 「用法」下两条（现 :36-44）：列表页卡片摘要加「开源标签」并写明悬停说明依据；详情页头部加开源标签与「开源标注」（自动识别 / 开源 / 不开源三选，手动优先，选「自动识别」清掉手动标注） |
| 6 | 同上「注册表不是第二事实源」（原 :21） | 已改 | 「依赖账本 / 不经 CLI 输出」下该条（现 :22-23）：补开源自动识别每次实时读盘，登记表只存用户的手动标注（`openSource` 布尔，缺键按自动识别） |
| 7 | 同上 API 表登记一行（原 :49）与改备注 / 改绑一行（原 :50） | 已改 | API 表（现 :54-55）：改为 `{root, note?, openSource?}` 与 `{note?, root?, openSource?}`，并写明 true / false 写入手动标注、null 清除回到自动识别 |
| 8 | 同上文档端点一行（原 :57）与新增识别端点一行 | 已改 | API 表（现 :56 识别端点、:63 文档端点）：新增 `GET /api/projects/detect-open-source?root=…`；文档四端点补「树按项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile 分节」 |
| 9 | 同上测试一节写的例数（原 :74-75） | 已改 | 「测试」一节（现 :80-81）改为 `engine/gui` 101 例、`engine/cli` 102 例；与设计 v1.2 复核值 64 的差异说明见 §2.1 |
| 10 | `engine/gui-winui/README.md` 工程结构八处与元素级冒烟分期行（原 :25-…、:133-143） | 不用改（已改过） | 已由 WinUI 实施者在本交付第二步补齐（`12-impl-winui.md` §4），工作区实读确认：`EngineApi.cs`、`EngineApi.Project.cs`、`EngineApi.Docs.cs`（树四种形态）、`EngineApi.Stacks.cs`、`ProjectListViewModel.cs`、`ProjectDetailViewModel.cs`（页头四个写操作）、`IncubateWizardViewModel.cs`、`Controls/IncubateWizard.xaml(.cs)`（三步，开源时四步）均已补；分期行已加「第八期 OS-01…OS-30」（现 :149-158）。本步不动 |
| 11 | `engine/manual/04-workbench.md` 界面导览表「项目列表」「项目详情」两行（原 :16-17） | 已改 | 「界面导览」表（现 :16-17）：列表行加「开源标签」；详情行加「页头（开源标签与「开源标注」）」 |
| 12 | 同上「文档浏览与编辑」（原 :35-36）分组描述改三组并写可读可改边界 | 已改 | 「文档浏览与编辑」（现 :35-39）：改为「项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile」三组；写明 README、CONTRIBUTING、RELEASING 能看不能就地改，CLAUDE.md 可以改，仓根一份都没有时不出现这一节，并点明该分组对所有已登记项目生效 |
| 13 | 同上「新项目孵化向导」（原 :46） | 已改 | 「新项目孵化向导」（现 :49-51）：加第 1 步「这是开源项目」开关、许可证步骤（MIT / Apache-2.0、版权人、一句话简介）与四份文件；点明三份 Markdown 文档在详情页「文档」的「项目文档（根目录）」一节能直接读（LICENSE 不进文档树，理由见 §2.2） |
| 14 | 同上「排障速查」（原 :55-57） | 已改 | 「排障速查」（现 :62）：加「开源标签不对 → 详情页头点「开源标注」手动改（自动识别 / 开源 / 不开源，手动优先）」 |
| 15 | `engine/manual/05-new-project.md` 路线 A（原 :13-17） | 已改 | 「路线 A：孵化向导」（现 :15-17）：加开源选项一句（第 1 步勾「这是开源项目」→ 多一步选许可证、填版权人与一句话简介、新仓带上四份开源文件） |
| 16 | 同上「已有项目的文档检查」（原 :53-59） | 已改 | 「5) 已有项目的文档检查」（现 :58）：加一条：工作台自动识别项目是不是开源并在列表卡和详情页头显示「开源」标签，识别不准到详情页头点「开源标注」手动改 |
| 17 | `engine/gui/lib/docs.js` 文件头注释第 4 行 | 不用改（已改过） | 后端实施者已随 D-OS-31 改动（`10-impl-backend.md` §1.4）；实读现 :4 为「范围 = 树所列的 .md 文件（项目文档（根目录）一节 + 引擎手册 + 激活链 profiles）」。本步不改代码 |
| 18 | `engine/gui-winui/Infrastructure/EngineApi.Docs.cs` 两处注释 | 不用改（已改过） | WinUI 实施者已改（`12-impl-winui.md` §4）；实读现 :15 引 `lib/docs.js:73-92`，:19-20 已写「四种形态：项目文档（根目录）/「引擎手册（engine/）」/ 链内 profile（业务·激活）/ 链内 profile（技术栈）」。本步不改代码 |
| 19 | `engine/gui-winui/tools/smoke-ui/Program.cs` 头注补第八期 | 不用改（已改过） | WinUI 实施者已补（`12-impl-winui.md` §4.1）；实读现 :181-192 有第八期 OS 段头注；P3 段头注（现 :54）仍为「树两节与全部文件项 = 回读」，按清单不改。本步不改代码 |

**按清单不改、本步也未动**：`CONTRIBUTING.md`、`RELEASING.md`、`engine/manual/README.md`、`engine/manual/02-concepts.md`、`engine/manual/08-maintenance.md`、历史设计文档（`engine/design/engine-gui-winui-native/12-design-p3.md`、`29-summary-p2-p6.md`、`gate1-p2-p6.md`）；`engine/INDEX.md` 归主会话维护，未写。

## 2. 与清单字面的两处出入（如实登记）

### 2.1 测试例数：设计复核值 64 / 102，按当前实跑写 101 / 102

D-OS-29 写「v1.2 复核实跑为 64 与 102」。那是本模块实现前的基线；本模块新增 `engine/gui/test/opensource.test.js` 后，当前实跑为 `engine/gui` 101 例、`engine/cli` 102 例（命令与输出见 §3）。`engine/gui/README.md` 的测试一节按当前实际写成 101 / 102。

### 2.2 四份开源文件里只有三份 `.md` 进文档树，`LICENSE` 不进

D-OS-29 清单在 `engine/manual/04-workbench.md` 一项写「并点明这四份在详情页「文档」里能直接读」。这与 D-OS-11（「`LICENSE` 不是 `.md`，不进文档树」）、D-OS-31（名单封闭为四个 `.md`）以及现有实现不符：`engine/gui/lib/docs.js:20` 的 `ROOT_DOC_NAMES` 只有 `README.md`、`CLAUDE.md`、`CONTRIBUTING.md`、`RELEASING.md`；`collectMd`（:23-35）只收 `.md`；`readDoc`（:122-125）遇到非 `.md` 直接报错。按「不夸大、不写没实现的东西」写成：三份 Markdown 文档（README.md、CONTRIBUTING.md、RELEASING.md）在「项目文档（根目录）」一节能直接读，LICENSE 不是 Markdown 文件，不进文档树。

## 3. 验证（本步实跑）

| 检查 | 命令 | 结果 |
|------|------|------|
| GUI 测试例数 | `cd engine/gui && npm test` | `# tests 101`、`# pass 101`、`# fail 0`（`node --test` 输出尾行） |
| CLI 测试例数 | `cd engine/cli && npm test` | `# tests 102`、`# pass 102`、`# fail 0` |
| 文档改动范围 | `git diff --stat -- README.md engine/gui/README.md engine/manual/04-workbench.md engine/manual/05-new-project.md` | `4 files changed, 29 insertions(+), 15 deletions(-)`（写本记录前） |
| 回读核对 | 改后逐份 `sed -n` / `cat` 回读上述四份文档对应章节，并对照 D-OS-16、D-OS-31、`engine/gui/lib/docs.js` 与 Vue / WinUI 实现核对措辞 | 四份文档对应章节均与设计清单、实现一致；未改代码与测试 |

- 本步是纯文档改动，未跑构建、冒烟、Vue 走查与串表校验（不涉及运行时代码、串表与 Vue 字典）；上述未跑项如实登记。
