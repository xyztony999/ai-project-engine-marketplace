# engine-gui 功能模块列表与完成状态 — 11 Vue 客户端实施记录

> 📎 **全文级参考示例声明（demo）**：本文与本文引用的测试、夹具里出现的项目名（`smoke-pm`、`demo`、`demo-app`）、模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12` 等）与阶段名全部是中性示例，只用来说明规则、界面与验证，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

> 设计：同目录 `00-decisions.md`（v1.5）。Vue 端依据 D-PM-1…D-PM-7、D-PM-12、D-PM-13 与 D-PM-10 的 WV 清单；后端实施记录见 `10-impl-backend.md`。
> 分工：本记录覆盖 Vue 客户端两步——第一步 `engine/gui/src/**`（新组件 `ModulesSection.vue`、`DetailView.vue`、`store.js`、`SettingsView.vue`、`styles.css`、`zh-CN.mjs` / `en.mjs`）；第二步走查脚本 `verify-vue.mjs`、截图目录 `verify-shots/` 与反向验证（D-PM-10 的 Vue 列）。WinUI 客户端、文档同步、后端代码不在本记录内。第二步没有改动第一步的实现文件（`engine/gui/src/**` 的 sha256 与第一步收尾一致），没有 git commit。
> 基线：git `3151299`；第一步开工时 `engine/gui/src` 没有未提交改动（后端改动已在工作区，按任务说明其单测为 64/64）；第一步未在动手前单独跑基线，`npm test` 只在实现完成后实跑。第二步在第一步最终代码上执行，额外实跑 `verify-vue.mjs` 与 35 次反向验证。

| 属性 | 值 |
|------|-----|
| 版本 | v1.1（第一、二步） |
| 日期 | 2026-12-20 |
| 改动规模 | 第一步：`git diff --stat -- engine/gui/src` 6 个已跟踪文件，+139 / −1；新增 `engine/gui/src/components/ModulesSection.vue`（163 行）。第二步：新增 `engine/design/engine-gui-project-modules/verify-vue.mjs`（1808 行）、`verify-shots/` 24 张 PNG（被 `.gitignore` 忽略）；`engine/gui/src/**` 未再改。另有本记录 |
| 未动 | `engine/gui/lib/**`（反向验证只经内存钩子，不写盘）、`engine/gui/server.js`、`engine/gui/test/**`、`engine/cli/**`、`engine/gui-winui/**`、文档同步、`.gitignore`、`engine/INDEX.md` |

## 0. 结论先行

- **做了什么（第一步）**：
  1. 新增 `engine/gui/src/components/ModulesSection.vue`：一个组件装下三种形态（进度卡片 / 清单表 / 状态看板），父组件自己取数、管四态（加载 / 空 / 读不到 / 出错）、排序、折叠、汇总、展开全部、随总览刷新重取、老服务端收起（`result.modules` 非数组 → 根元素不渲染）与当前形态；标题行的三态切换点了立即生效。
  2. `DetailView.vue` 在流水线条之后、领域视图之前挂上 `<ModulesSection :project="project" />`。
  3. `store.js` 增 `moduleLayout` 状态与 `MODULE_LAYOUTS` / `normalizeModuleLayout` / `applyModuleLayout` / `saveModuleLayout`；`refreshOverview()` 合流服务端值。
  4. `SettingsView.vue` 在「样式风格」之后、「语言」之前新增一组三选一（照 `.theme-card` 写法）；`load()` 取到设置也合流；保存失败由 `saveModuleLayout` 发错误 toast，形态不变。
  5. `zh-CN.mjs` / `en.mjs` 尾部成对追加 25 个键（22 个 `gui.modules.*` + 3 个 `gui.settings.*`），值与设计文案总表逐字一致（脚本比对 0 处不同）。
  6. `styles.css` 文件末尾独立新段：`.chip.info`、共用类、三种形态各自的 `.mod-*` 类；切换钮的淡化用带类型名的 `button.mod-switch-btn { opacity: 1 }` 压掉。
- **做了什么（第二步）**：
  1. 走查脚本 `engine/design/engine-gui-project-modules/verify-vue.mjs`（1808 行）：只用 Node 内建模块与系统自带无头 Edge；隔离临时实例（`node engine/gui/server.js --port 0`，按 PID 查 `netstat` 拿端口、核 ≠ 47730）+ 隔离家目录 + 向导孵化夹具 `smoke-pm`；CDP `Fetch` 改写 `/pipeline` 响应（拖住 / 老服务端 / 503）与 `PUT /api/settings` 失败；逐条实现 WV-00…WV-38，逐行打印 `[ok]` / `[FAIL]`，任一失败 exit 1；截图 24 张存 `verify-shots/`（文件名带行号）；收尾只按记下的 PID 关子进程并删临时目录。
  2. 反向验证：D-PM-10 反向验证表里 **Vue 列有目标行的 34 条 RV 全部做了**（RV-8 按「或」拆成 8a / 8b 两个变体，共 35 次运行）；每条都「弄坏 → 目标断言红（exit 1）→ 还原（sha256 校验）→ 复绿（286 条 `[ok]`、0 `[FAIL]`、exit 0）」。证据：`E:/Temp/pm-vue-rv/logs/<id>-red.log` / `<id>-green.log` 与 `E:/Temp/pm-vue-rv/evidence/<id>.json`（仓外）。
  3. 如实记录 3 处与设计目标行的出入：RV-1 未让 WV-31 变红（F-PM6 每个状态组内声明次序与排序后次序恰好相同）；RV-12 未让 WV-08 变红（6 张卡占满 4 列，auto-fit 与 auto-fill 无差别；WV-02 红了）；RV-8 拆 8a / 8b 互补覆盖 WV-11 / WV-12 / WV-34。其余目标行全部命中；Vue 列为「—」的 5 条 RV（RV-15、17、19、20、39）未做。
- **自验（最终代码实跑）**：
  - `cd engine/gui && npm test` → `# tests 64 / # pass 64 / # fail 0`，exit 0。
  - `cd engine/gui && npm run build` → `✓ built in 1.77s`，exit 0；按约定重写了 `engine/gui/www-dist`（git 忽略目录）。
  - `node engine/design/engine-gui-project-modules/verify-vue.mjs` → `verify-vue 完成：286 条 [ok]，0 条 [FAIL]`，exit 0（单次约 16.7 秒）。
  - 文案表对账（第一步）：25 行表与 `zh-CN.mjs` / `en.mjs` 逐键逐字比对，`mismatches: 0`，各 448 键。

## 1. 门禁与验证（本轮实跑，命令逐字）

| 检查 | 命令 | 结果 |
|------|------|------|
| Vue 真渲染走查（第二步自验） | `node engine/design/engine-gui-project-modules/verify-vue.mjs` | 最终代码：`verify-vue 完成：286 条 [ok]，0 条 [FAIL]`，exit 0；日志留在 `E:/Temp/pm-vue-rv/final-verify.log`；单次约 16.7 秒（`time` 实测 16.704s） |
| 反向验证（35 次：34 条有 Vue 目标行的 RV + RV-8 第二变体） | `node E:/Temp/pm-vue-rv/run.mjs <ids>`（仓外驱动；内部反复调用上面那条走查命令） | 35/35 次红 exit 1；35/35 次还原后复绿 exit 0、`286 [ok] / 0 [FAIL]`；逐条结果见 §5 |
| GUI 单测（最终代码复跑） | `cd engine/gui && npm test` | `# tests 64 / # pass 64 / # fail 0`，exit 0 |
| 前端构建（最终代码复跑） | `cd engine/gui && npm run build` | `✓ built in 1.77s`，exit 0；产物在 `engine/gui/www-dist/`（git 忽略） |
| 25 键与设计文案表逐字对账 | `node --input-type=module` 内联脚本（读 `00-decisions.md` 表格与两个 `.mjs` 字典） | `table rows: 25`、`mismatches: 0`、`zh keys: 448 en keys: 448` |
| 第一步完成时的 `npm test` / 构建 | `cd engine/gui && npm test`、`cd engine/gui && npm run build` | 两次 64/64；构建先 1.38s、最终 1.77s（均 exit 0） |
| 安全 / 环境 | 走查与 35 次反向验证全部用系统分配的 `listen(0)` 端口与临时 profile；临时目录 `engine-gui-pm-verify-*` 实查无残留；未连 47730、未启动用户客户端、未按进程名结束任何进程 | 符合约定 |
| 没跑 | `engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1`、WinUI 构建 / 串表对账（并行分工）、文档同步 | 见 §6 |

## 2. 落地证据（文件:行）

### 2.1 `engine/gui/src/components/ModulesSection.vue`（新增，163 行）

| 设计要求（D-PM-7） | 落地位置 |
|------|------|
| 新组件、props `{ project }` | `ModulesSection.vue:10` |
| 状态：`data` / `failed` / `legacy` / `showAll` / `openKey` / `seq` | `:12-17` |
| 排序权重与三形态名 `LAYOUTS`（模板里 `v-for`，标签是 `t('…')` 字面量） | `:19-24` |
| 当前形态只读 store：`computed(() => store.moduleLayout || 'cards')` | `:26` |
| 排序：`map((m, index) => ({ ...m, index }))` 后按 `RANK[status]` 再按 `index` | `:28-33` |
| 汇总 / 原因 / 折叠 `visible = showAll ? cards : cards.slice(0, 10)` | `:34-36` |
| 看板分列：固定 `in_progress` / `pending` / `complete`，`total` 数全量、`items` 取 `visible` | `:37-43` |
| 取数：`GET /api/projects/:id/pipeline`，`++seq` 丢弃过期响应；`modules` 不是数组 → `legacy = true`；成功后整体换新、`openKey = -1`、`showAll` 不动 | `:45-58` |
| 失败：已有内容 → `setMsg(loadFailed, true)`、内容不动；首次失败 → `failed = e.message`（不弹 toast） | `:59-66` |
| `onMounted(load)`、`watch(() => props.project, load)`、`onUnmounted` 时 `seq++` | `:68-70` |
| 形态切换：同值返回，否则 `await saveModuleLayout(v)`（不重取、不动 `openKey` / `showAll`） | `:72-75` |
| 状态词 `statusLabel`（三处 `t('…')` 字面量）、芯片类 `chipClass`、格类 `cellClass`（`null → na`） | `:77-79` |
| 段标题取同响应 `stages[].title`（取不到用 id）、格提示 `cellTitle`、可达名称 `trackName`、明细句 `detailLine` | `:80-86` |
| 段完成数 `segCountText`、不计入段数 `skipped`、看板计入段 `countedStages`、空列句 `colEmptyText`、显示名 `displayName`、读不到句 `unreadableText` | `:87-92` |
| 清单表互斥开合 `onToggle(index, e)` | `:93-96` |
| 根元素 `#modules.detail-section[data-layout]`、`v-if="!legacy"` | `:100` |
| 标题行：`h3`、汇总 `.mod-summary`（`cards.length && summary`）、`.mod-head-gap`、`role="group"` 的 `.mod-switch` 与 3 枚 `button.ghost.mini.mod-switch-btn`（`.on` + `aria-pressed`） | `:101-108` |
| 加载 / 出错 / 空 / 读不到四态 | `:109-112` |
| 形态 B 进度卡片：`ul.mod-grid[role="list"]`、`li.mod-card`、`.mod-card-top` 名称+芯片、域标注、`.mod-track[role="img"]` 5 格、段完成数、不计入句 | `:114-127` |
| 形态 A 清单表：`.mod-list` > `details.mod-row`（`:open` 受控 + `@toggle`）> `summary.mod-row-head` + `.mod-detail` | `:128-138`；`.mod-detail` 的 `v-if` 在 `:136`（见 §3.1） |
| 形态 C 状态看板：`.mod-board` > `section.mod-col[data-status]`、列头 `h4.mod-col-title` + `.mod-col-count`、条目 `ul.mod-tiles` > `li.mod-tile`（名称 + `.mod-tile-sub` 小点 + 段完成数） | `:139-155` |
| 列内说明句：有可见条目出条目；否则 `col.total` 真 → `.mod-col-folded`（`colFolded`，N = 真实个数）；否则 `.mod-col-empty` | `:156-157` |
| 展开全部钮：`cards.length > visible.length` 时出 `.ghost.mod-more`，点了 `showAll = true` | `:160` |

### 2.2 `engine/gui/src/views/DetailView.vue`（+2）

| 设计要求 | 落地位置 |
|------|------|
| import 区加一行 | `DetailView.vue:13` |
| `<PipelineBar>` 之后、`<DomainsSection>` 之前挂 `<ModulesSection :project="project" />` | `DetailView.vue:153-155` |
| mini-nav 仍是 4 枚、不进锚点导航 | `DetailView.vue:106-112` 未动 |

### 2.3 `engine/gui/src/store.js`（+18）

| 设计要求（D-PM-12 / §7.0） | 落地位置 |
|------|------|
| store 初始字段多一个 `moduleLayout: null` | `store.js:13` |
| `MODULE_LAYOUTS = ['cards', 'list', 'board']`、`normalizeModuleLayout`、`applyModuleLayout` | `store.js:80-82` |
| `saveModuleLayout(v)`：PUT `/api/settings` → `applyModuleLayout(r.settings.moduleLayout)` → `true`；失败 `setMsg(t('gui.modules.layoutSaveFailed', { n1: e.message }), true)` → `false`（不改形态） | `store.js:83-92` |
| `refreshOverview()` 在 `store.engine = st.settings;` 之后合流 `applyModuleLayout(st.settings.moduleLayout)`（老服务端 undefined → `cards`） | `store.js:112` |

### 2.4 `engine/gui/src/views/SettingsView.vue`（+19 / −1）

| 设计要求 | 落地位置 |
|------|------|
| import 多取 `applyModuleLayout` / `saveModuleLayout` | `SettingsView.vue:5` |
| `moduleLayout` computed 读响应式 store（与标题行同步）；`pickModuleLayout(v)` 同值返回，成功 toast `moduleLayoutSaved`，失败由 `saveModuleLayout` 提示 | `SettingsView.vue:11-17` |
| `load()` 取到设置后合流 `applyModuleLayout(s.moduleLayout)`（I2-3） | `SettingsView.vue:62` |
| 三选一区块插在样式风格之后、语言之前：`.detail-section.module-layout-pick` > `h3`（`layoutLabel`）+ `p.muted`（`moduleLayoutHint`）+ `.theme-pick[role="group"][aria-label]` > 三张 `.theme-card`（`aria-pressed`、`.on`、文字依次 `moduleLayoutCardsDefault` / `layoutList` / `layoutBoard`） | `SettingsView.vue:159-167`（样式风格 `:146-157`、语言 `:169-183`） |

### 2.5 双语字典（各 +25 行）

| 设计要求（§7.5 文案总表） | 落地位置 |
|------|------|
| 中文 25 键追加在文件末尾 | `engine/gui/src/lang/zh-CN.mjs:427-451`（总 448 键） |
| 英文 25 键追加在文件末尾 | `engine/gui/src/lang/en.mjs:427-451`（总 448 键） |
| 值与设计表逐字一致（22 个 `gui.modules.*` + 3 个 `gui.settings.*`） | §1「25 键与设计文案表逐字对账」实跑 `mismatches: 0`；`i18n.test.mjs` 的 keyset / 无 CJK / 引用完备三关通过 |

### 2.6 `engine/gui/src/styles.css`（+50，文件末尾独立新段）

| 分组 | 落地位置 |
|------|------|
| 共用：`.chip.info`、`.mod-head` / `.mod-head h3`、`.mod-head-gap`、`.mod-summary`、`.mod-switch`、`button.mod-switch-btn`（`opacity: 1`）、`.mod-switch-btn.on`、`.mod-more` | `styles.css:756-766`（带类型名的压淡化选择器 `:764`） |
| B 进度卡片：`.mod-grid`（`auto-fill`、`minmax(280px, 1fr)`）、`.mod-card`、`.mod-card-top` / `.chip`、`.mod-name`、`.mod-domain`、`.mod-track`、`.mod-seg-cell` 及 `complete` / `in_progress` / `na`、`.mod-seg` | `styles.css:767-779` |
| A 清单表：`.mod-list`、`.mod-row + .mod-row`、`.mod-row-head`（5 列 grid）、`::-webkit-details-marker`、`::before` ▸ / ▾、hover 与 `[open]` 底色、`:focus-visible`、`.mod-detail` | `styles.css:780-789` |
| C 状态看板：`.mod-board`（三列 + `@media (max-width: 720px)` 折一列）、`.mod-col`、`.mod-col-head`、`.mod-col-title`、`.mod-col-count`、`.mod-tiles`、`.mod-tile`、`.mod-tile-sub`、`.mod-dots`、`.mod-dot` 及 `complete` / `in_progress`、`.mod-col-empty, .mod-col-folded` | `styles.css:790-804`（媒体查询 `:792`） |

## 3. 与设计参考模板的出入与解读

### 3.1 `.mod-detail` 加了 `v-if`（1 条）

§7.0 的参考模板里 `<div class="mod-detail">{{ detailLine(m) }}</div>` 写在 `<details>` 内、没有条件；但 §7.4 定位符表写「明细 `.mod-row .mod-detail`（只有展开着的行有）」，WV-27 要求初始「没有 `.mod-detail`」，WV-28 要求换开一行后「`.mod-detail` 恰 1 个」。`<details>` 关闭时其子节点仍在 DOM 里，被 `querySelectorAll` 找得到，所以按参考模板原样写会同时违背 §7.4 与这三条走查断言。落地时只在 `.mod-detail` 上加 `v-if="openKey === m.index"`（`ModulesSection.vue:136`），`id` / 类名 / `data-*` / `role` / `aria-*` / `title` 与其余结构不变。行开合仍由原生 `<details>` 的 `summary` 触发、`openKey` 受控互斥。

### 3.2 没有其他偏离

- 模板里的 `id`、类名、`data-*`、`role` / `aria-*` / `title` 与 §7.0 参考模板逐项一致；脚本函数表（`statusLabel` / `chipClass` / `cellClass` / `stageTitleOf` / `cellTitle` / `trackName` / `detailLine` / `segCountText` / `skipped` / `countedStages` / `colEmptyText` / `displayName` / `unreadableText` / `onToggle`）逐条按 §7.0 实现。
- 设置页三选一照 §7.0 的片段逐字落地；`.module-layout-pick` 只在新增这组卡片上，样式不新增（复用 `.theme-pick` / `.theme-card`）。
- 文案键全部写成 `t('…')` 字面量（含 `LAYOUTS`、`colEmptyText`、`pickModuleLayout`、`unreadableText` 内层），`i18n.test.mjs` 的引用完备性可扫到。

## 4. 走查脚本 `verify-vue.mjs`（第二步）

### 4.1 硬要求的落点（文件:行）

| 设计要求（D-PM-10 硬要求） | 落地位置 |
|------|------|
| 单文件、只用 Node 内建模块 + 无头 Edge、零新依赖、不动 `package.json` / `package-lock.json` | `verify-vue.mjs:7-25`（import 全是 `node:` 模块 `:7-13`、字典 `:14-15`；Edge 固定路径 `C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe` `:21`；CLI 语言文件 `:23-25`；未引入第三方包） |
| 用 `import.meta.url` 定位仓库根，任意 cwd 可跑 | `:17-20`（`HERE`、`REPO_ROOT = ../../..`、`SHOTS_DIR`、`DIST_INDEX`）；脚本内所有路径都由 `HERE` / `REPO_ROOT` 拼出 |
| 临时目录 `engine-gui-pm-verify-*`，下设 `home/` 与 `fixtures/`；预写 `settings.json = {onboarded:true, lang:"zh-CN"}`（不写 `moduleLayout`） | `:432-439` |
| 临时实例 `node engine/gui/server.js --port 0`（子进程 `USERPROFILE` / `HOME` 指向隔离 `home/`）；端口按 PID 查 `netstat -ano -p TCP`（`LISTENING`），15 秒查不到记 FAIL；核 ≠ 47730 | 实例启动 `:937-951`；按 PID 查端口 `:466-478`；15 秒轮询 `:945-949`；≠ 47730 守卫 `:952`；隔离家目录环境 `:939` |
| `www-dist/index.html` 不存在时打印「先 cd engine/gui && npm run build」并 exit 1，脚本不自己构建 | `:929-933` |
| 夹具 `smoke-pm` 经 `POST /api/projects/wizard` 孵化（`parentDir` = 隔离夹具目录、`stacks: ["node-nestjs-mongo"]`）；核 `project.root` 在夹具目录内；INDEX 直接写盘到 `profiles/smoke-pm/workspace/INDEX.md` | `:966-975`（孵化与落位检查）；`:976-977`（INDEX 路径与初始 F-PM1 文本留档）；`:880-883`（`writeIndex`） |
| 无头 Edge：`--headless=new`、临时 `--user-data-dir`、`--remote-debugging-port=0`、`--window-size=1440,900`、禁用项、启动地址 `about:blank`；端口从 `DevToolsActivePort` 第一行读；唯一 `type === 'page'` 目标；每条协议命令 15 秒超时 | 参数 `:984-996`；启动 `:998`；读 `DevToolsActivePort` `:999-1009`；`/json/list` 取唯一 page `:1010-1021`；`Cdp.send` 15 秒超时 `:576-584` |
| `Fetch` 改写：`/api/projects/*/pipeline` 响应阶段（关改写 / 拖住 / 老服务端删两字段 / 503）与 `/api/settings` 请求阶段（PUT 回 500）；每次 paused 计数；处理器 try/catch 出错也放行并记 FAIL | `Fetch.enable` `:1027-1032`；`handleFetchPaused` `:604-677`（hold `:615-621`、error503 `:623-631`、legacy `:633-645`、settings PUT 失败 `:653-664`、异常兜底放行 `:670-676`）；计数 `pipelinePausedCount` `:594`、`:613` |
| 期望值不硬编码：UI 文案从 `engine/gui/src/lang/{zh-CN,en}.mjs` 导入后插值；数据期望按 D-PM-2 / D-PM-6 自算（排序、看板分列、格 / 点类名、`trackName`、`detailLine`、段完成数） | 字典 import `:14-15`；阶段标题取 `engine/cli/lib/lang/{zh-CN,en}.js` 的 `srv.pipeline.stage*`（服务端同一文案源）`:23-44`；夹具文本 `:47-197`；独立 oracle 解析器 `:200-248` + D-PM-2 三路规则 `:250-285`；D-PM-6/7 视图模型 `:287-389`。**说明**：期望数据用夹具 INDEX 的独立模型算，不从 `GET /pipeline` 的 `status/counted/done/moduleSummary` 回读——否则服务端规则被弄坏时（RV-2/3/4/29）UI 会与被改坏的响应一起「自洽」，断言抓不到；`GET /pipeline` 仍在 WV-00 / WV-22 里用于契约形状与阶段标题核对 |
| 逐行打印 `[ok] <行号> <说明>` / `[FAIL] <行号> <说明——实际值 / 期望值>`；全过 exit 0、任一失败 exit 1 | `:411-426`（`ok` / `fail` / `check`）、`:1800-1808`（收尾按 `failCount` 设 exit code）；失败行号集合写入汇总行 |
| 截图存 `verify-shots/`，每个场景至少一张、文件名带行号 | `shot()` `:864-878`；24 张 PNG 清单见 §4.2；WV-24 `:1779-1786` 与 WV-38 `:1787-1796` 检查留档 |
| 收尾：只按 PID 结束 Edge / 临时实例（Edge 先 `Browser.close`，5 秒没退再 `edgeChild.kill()`；实例 `serverChild.kill()`）；`exitCode` 与 `signalCode` 都空才算在跑；两个都退出后删临时目录、失败隔 300ms 重试 | `cleanup()` `:480-506`；`waitChildExit` `:455-465`；`childExited` 判 `exitCode` / `signalCode` `:452-454`；删目录重试 `:503-505`；未捕获异常也走 cleanup `:507-516`、`:1800-1808` |
| 全局看门狗（120 秒无新输出 → 按 PID 收尾 exit 1） | `bumpWatchdog` `:396-404`（每次 `[ok]` / `[FAIL]` 复位：`:414`、`:420`） |
| 写死 `--window-size=1440,900`、几何断言按实测值 | WV-02 `:1068-1100`、WV-08 `:1164-1200`、WV-33 `:1625-1660` 都用 `getBoundingClientRect()` / `getComputedStyle()` 的实测值（`cols` 公式按实测网格宽算） |
| 断言清单 WV-00…WV-38 全部落地 | WV-00 `:956`；WV-01 `:1035`；WV-02 `:1068`；WV-03 `:1101`；WV-04 `:1111`；WV-05 `:1128`；WV-06 `:1139`；WV-07 `:1152`；WV-08 `:1164`；WV-09 `:1201`；WV-10 `:1223`；WV-11 `:1233`；WV-12 `:1241`；WV-13 `:1249`；WV-14 `:1277`；WV-15 `:1298`；WV-16 `:1314`；WV-17 `:1324`；WV-18 `:1335`；WV-19 `:1346`；WV-20 `:1364`；WV-21 `:1380`；WV-22 `:1397`；WV-23 `:1428`；WV-25 `:1450`；WV-26 `:1465`；WV-27 `:1486`；WV-28 `:1501`；WV-29 `:1517`；WV-30 `:1543`；WV-31 `:1587`；WV-32 `:1600`；WV-33 `:1625`；WV-34 `:1661`；WV-35 `:1696`；WV-36 `:1727`；WV-37 `:1750`；WV-24 `:1779`；WV-38 `:1787` |

- 页面目标按「全新 profile 里唯一的 `type === 'page'`」取，启动地址写死 `about:blank`；导航后以 `location.href` 前缀复核。
- `VERIFY_WAIT_MS`（`:28`）只是给等待超时设环境变量旋钮（缺省 10000ms，最终走查用缺省值）；反向验证的红跑用 3000ms 只为缩短失败等待，断言内容不变。
- 页面内状态用 `pageModulesSnapshot()`（`:706-805`）一次取回模块区 DOM 结构，断言逐项对比；设置页快照见 `:903-925`。

### 4.2 走查结果与截图

- 最终运行：`node engine/design/engine-gui-project-modules/verify-vue.mjs` → `verify-vue 完成：286 条 [ok]，0 条 [FAIL]`，exit 0；日志 `E:/Temp/pm-vue-rv/final-verify.log`。WV-00…WV-38 共 39 个行号全部出现。
- 截图：`engine/design/engine-gui-project-modules/verify-shots/` 24 张（目录被 `.gitignore` 的 `engine/design/*/verify-shots/` 忽略）：
  `WV-01-fpm1-cards.png`、`WV-03-fpm6-cards.png`、`WV-10-fpm12-cards-folded.png`、`WV-11-fpm12-cards-expanded.png`、`WV-15-loading.png`、`WV-16-empty.png`、`WV-17-bad-yaml.png`、`WV-18-no-index.png`、`WV-19-first-error.png`、`WV-20-legacy-hidden.png`、`WV-21-fpm8-cards.png`、`WV-22-fpm8-en-cards.png`、`WV-23-light-theme.png`、`WV-25-settings-layout-default.png`、`WV-27-fpm6-list.png`、`WV-28-fpm6-list-row2-open.png`、`WV-31-fpm6-board.png`、`WV-32-fpm6d-board-empty.png`、`WV-33-board-narrow-700.png`、`WV-34-board-folded.png`、`WV-34-list-expanded-row3.png`、`WV-36-switch-failed-toast.png`、`WV-37-board-no-index.png`、`WV-37-list-empty.png`。
- WV-24 要求的 16 个行号（01 / 03 / 10 / 11 / 15–21 / 27 / 28 / 31 / 33 / 34）各有至少一张；WV-38 的三种形态有内容截图、看板窄窗 700、看板折叠句都在。
- 抽看了 `WV-01`（卡片）、`WV-27`（清单）、`WV-31`（看板）、`WV-33`（窄窗）四张截图：布局与设计画面一致；空列 / 折叠句 / 加载 / 错误等其余画面由 WV 断言覆盖。无脚本残留的临时目录（`E:/Temp/engine-gui-pm-verify-*` 实查 0 个）。

## 5. 反向验证（D-PM-10 的 Vue 列）

### 5.1 做法

- 驱动脚本在仓外：`E:/Temp/pm-vue-rv/run.mjs`（不属于交付物）；证据在 `E:/Temp/pm-vue-rv/logs/<id>-red.log` / `<id>-green.log` 与 `E:/Temp/pm-vue-rv/evidence/<id>.json`；实现文件的备份在 `E:/Temp/pm-vue-rv/backup/`。
- **改 Vue 源码 / CSS 的 RV**：临时改 `engine/gui/src/**` 归属内文件 → `node node_modules/vite/bin/vite.js build`（engine/gui 下）→ 跑 `verify-vue.mjs`（红，`VERIFY_WAIT_MS=3000`）→ 从备份还原该文件（逐文件 sha256 核对）→ 重建 → 再跑 `verify-vue.mjs`（复绿，缺省超时）→ 确认 `exit 0`、`286 [ok] / 0 [FAIL]` → 全部文件 sha256 与备份一致。
- **改后端的 RV（RV-2、3、4、14、18、29）**：不写后端文件；在仓外生成一个 `NODE_OPTIONS=--require <hook>` 预加载脚本，`Module.prototype._compile` 命中 `engine/gui/lib/pipeline.js` / `engine.js` 时把目标串（必须恰好出现 1 次）在内存里替换后编译。红跑带钩子，复绿不带钩子；跑前跑后后端文件 sha256 未变。
- **Vue 列为「—」的 5 条 RV 未做**：RV-15（只验 WinUI）、RV-17 / RV-19 / RV-20（只验后端）、RV-39（只验 WinUI）。后端列已由 `10-impl-backend.md` 覆盖；WinUI 列不属于本记录。
- **RV-8 按「或」拆成两个变体**：8a「点了不生效」（点击空操作）与 8b「重进不回折叠」（把展开态放到 `localStorage`），两次运行合起来覆盖设计列出的 WV-11 / WV-12 / WV-34（单个变体在设计字面里各只命中一部分）。

### 5.2 逐条结果（35 次运行）

| RV | 埋坏 | 方式 | 目标行（设计） | 红：目标行命中 | 红：连带红行（非目标） | 红：exit / FAIL 条数 | 复绿：exit / ok/fail |
|----|------|------|----------------|------------------|------------------------|----------------------|----------------------|
| RV-1 | 排序改回 INDEX 声明次序 | 改源码重建（ModulesSection.vue） | WV-03、WV-10、WV-27、WV-31 | 命中 WV-03、WV-10、WV-27；未红 WV-31 | WV-04、WV-05、WV-06、WV-07、WV-11、WV-13、WV-21、WV-22、WV-28、WV-34、WV-35、WV-36、WV-37 | exit 1，63 条 FAIL | exit 0，286/0 |
| RV-2 | 模块规则改成「任一段完成即已完成」 | 内存钩子（engine/gui/lib/pipeline.js） | WV-03、WV-04 | 全部命中 | WV-05、WV-06、WV-07、WV-10、WV-11、WV-13、WV-21、WV-22、WV-27、WV-28、WV-31、WV-34、WV-35、WV-36、WV-37 | exit 1，81 条 FAIL | exit 0，286/0 |
| RV-3 | n/a 当 pending 计入 | 内存钩子（engine/gui/lib/pipeline.js） | WV-04、WV-05 | 全部命中 | WV-03、WV-06、WV-07、WV-10、WV-11、WV-13、WV-21、WV-22、WV-27、WV-28、WV-31、WV-32、WV-34、WV-35、WV-36、WV-37 | exit 1，65 条 FAIL | exit 0，286/0 |
| RV-4 | 未声明 key 当 pending | 内存钩子（engine/gui/lib/pipeline.js） | WV-04、WV-05 | 全部命中 | WV-03、WV-06、WV-07、WV-10、WV-11、WV-13、WV-21、WV-22、WV-27、WV-28、WV-31、WV-32、WV-34、WV-35、WV-36、WV-37 | exit 1，66 条 FAIL | exit 0，286/0 |
| RV-5 | 删掉「读不到」分支（都显示空态文案） | 改源码重建（ModulesSection.vue） | WV-17、WV-18 | 全部命中 | WV-37 | exit 1，3 条 FAIL | exit 0，286/0 |
| RV-6 | 不再随总览刷新重取（去掉 watch(props.project)） | 改源码重建（ModulesSection.vue） | WV-13 | 全部命中 | WV-14 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-7 | 折叠阈值改成 11 | 改源码重建（ModulesSection.vue） | WV-10、WV-34 | 全部命中 | WV-12、WV-15、WV-35、WV-36、WV-37 | exit 1，7 条 FAIL | exit 0，286/0 |
| RV-8a | 「展开全部」点了不生效（点击空操作） | 改源码重建（ModulesSection.vue） | WV-11、WV-12、WV-34 | 命中 WV-11、WV-34；未红 WV-12 | WV-13、WV-35 | exit 1，4 条 FAIL | exit 0，286/0 |
| RV-8b | 重进不回折叠（showAll 记到 localStorage） | 改源码重建（ModulesSection.vue） | WV-11、WV-12、WV-34 | 命中 WV-12、WV-34；未红 WV-11 | WV-13、WV-15、WV-35、WV-36、WV-37 | exit 1，7 条 FAIL | exit 0，286/0 |
| RV-9 | en 一键回旧值（gui.modules.title 的 en 写成中文） | 改源码重建（en.mjs） | WV-22 | 全部命中 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |
| RV-10 | 老服务端改成显示失败态 | 改源码重建（ModulesSection.vue） | WV-20 | 全部命中 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |
| RV-11 | minmax() 下限改成 200 | 改源码重建（styles.css） | WV-08 | 全部命中 | WV-02 | exit 1，4 条 FAIL | exit 0，286/0 |
| RV-12 | Vue 网格换成 auto-fit | 改源码重建（styles.css） | WV-02、WV-08 | 命中 WV-02；未红 WV-08 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |
| RV-13 | 进度条 / 小点行的可达名称去掉 | 改源码重建（ModulesSection.vue） | WV-06、WV-31 | 全部命中 | WV-22、WV-34 | exit 1，16 条 FAIL | exit 0，286/0 |
| RV-14 | 零计入模块不列入清单与汇总 | 内存钩子（engine/gui/lib/pipeline.js） | WV-21 | 全部命中 | WV-22、WV-23、WV-25、WV-26、WV-27、WV-28、WV-29、WV-30、WV-31、WV-32、WV-33、WV-34、WV-35、WV-36、WV-37 | exit 1，21 条 FAIL | exit 0，286/0 |
| RV-16 | 已有内容时重取失败改成整区替换为失败态 | 改源码重建（ModulesSection.vue） | WV-14 | 全部命中 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |
| RV-18 | 缺省改成 list（readSettings 归一回退与缺省） | 内存钩子（engine/gui/lib/engine.js） | WV-00、WV-01、WV-25 | 全部命中 | WV-02、WV-03、WV-04、WV-05、WV-06、WV-07、WV-08、WV-09、WV-10、WV-11、WV-12、WV-13、WV-15、WV-16、WV-17、WV-18、WV-21、WV-22、WV-23、WV-26、WV-27、WV-28、WV-29、WV…（全表见 evidence JSON） | exit 1，93 条 FAIL | exit 0，286/0 |
| RV-21 | 标题行切换只改本地、不落库 | 改源码重建（store.js） | WV-30 | 全部命中 | WV-26、WV-31、WV-32、WV-33、WV-34、WV-35、WV-36、WV-37 | exit 1，11 条 FAIL | exit 0，286/0 |
| RV-22 | 设置页不跟随 store（选中态不跟标题行） | 改源码重建（SettingsView.vue） | WV-30 | 全部命中 | WV-31、WV-32、WV-33、WV-34、WV-35、WV-36、WV-37 | exit 1，8 条 FAIL | exit 0，286/0 |
| RV-23 | 分区不跟随 store（已打开的详情页不换形态） | 改源码重建（ModulesSection.vue） | WV-30 | 全部命中 | WV-26、WV-27、WV-28、WV-29、WV-31、WV-32、WV-33、WV-34、WV-35、WV-36、WV-37 | exit 1，13 条 FAIL | exit 0，286/0 |
| RV-24 | 切换失败不提示，且失败也换形态 | 改源码重建（store.js） | WV-36 | 全部命中 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |
| RV-25 | 清单表的互斥去掉（同时可开多行） | 改源码重建（ModulesSection.vue） | WV-28 | 全部命中 | WV-35 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-26 | 看板列序改成 进行中 / 已完成 / 未开始 | 改源码重建（ModulesSection.vue） | WV-31 | 全部命中 | WV-32、WV-34 | exit 1，9 条 FAIL | exit 0，286/0 |
| RV-27 | 空列隐藏（不保留） | 改源码重建（ModulesSection.vue） | WV-32、WV-34 | 全部命中 | 无 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-28 | 窄窗不折行 | 改源码重建（styles.css） | WV-33 | 全部命中 | 无 | exit 1，3 条 FAIL | exit 0，286/0 |
| RV-29 | W-1 回退（t() 挪回模块加载期） | 内存钩子（engine/gui/lib/pipeline.js） | WV-22 | 全部命中 | 无 | exit 1，10 条 FAIL | exit 0，286/0 |
| RV-30 | 看板列头只数可见条目 | 改源码重建（ModulesSection.vue） | WV-34 | 全部命中 | 无 | exit 1，3 条 FAIL | exit 0，286/0 |
| RV-31 | 首次取数不进加载态（data 没到就出空文案） | 改源码重建（ModulesSection.vue） | WV-15 | 全部命中 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |
| RV-32 | 首次失败不进出错态（显示成空态文案） | 改源码重建（ModulesSection.vue） | WV-19、WV-37 | 全部命中 | 无 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-33 | 说明句条件写回「可见条目数为 0 就出空列句」 | 改源码重建（ModulesSection.vue） | WV-34 | 全部命中 | 无 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-34 | 折叠句 N 不取该状态的真实个数 | 改源码重建（ModulesSection.vue） | WV-34 | 全部命中 | 无 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-35 | 真实个数为 0 的列出了折叠句 | 改源码重建（ModulesSection.vue） | WV-32 | 全部命中 | 无 | exit 1，4 条 FAIL | exit 0，286/0 |
| RV-36 | 形态切换或点「展开全部」把展开着的行合上 | 改源码重建（ModulesSection.vue） | WV-34、WV-35 | 全部命中 | WV-36、WV-37 | exit 1，4 条 FAIL | exit 0，286/0 |
| RV-37 | 页面取到设置时不合流（去掉设置页 load() 里那一行） | 改源码重建（SettingsView.vue） | WV-30 | 全部命中 | WV-31 | exit 1，2 条 FAIL | exit 0，286/0 |
| RV-38 | 切换钮压淡化选择器退回不带类型名的 .mod-switch-btn | 改源码重建（styles.css） | WV-01 | 全部命中 | 无 | exit 1，1 条 FAIL | exit 0，286/0 |


- 35 次红跑全部 `exit 1`、35 次复绿全部 `exit 0`（`286 [ok] / 0 [FAIL]`）；每次还原后 7 个基线文件（5 个 Vue 源文件 `ModulesSection.vue` / `SettingsView.vue` / `store.js` / `styles.css` / `en.mjs` + 2 个后端文件 `pipeline.js` / `engine.js`）的 sha256 都与备份一致（evidence 的 `hashesOk: true`）。
- **3 处与设计目标行的出入（如实登记，不为此改断言）**：
  1. **RV-1 的 WV-31 未红**：F-PM6 的每个状态组内，INDEX 声明次序与「进行中→未开始→已完成」排序后的次序恰好一致（进行中 order-entry、reports、read-model；已完成 auth、import-slice；未开始 settings）；看板按固定列切成状态组后，列内次序在两种排序下相同。WV-03 / WV-10 / WV-27 都红了（顺序断言直接抓排序），WV-31 的列内次序断言在这个夹具上无法区分两种排序。
  2. **RV-12 的 WV-08 未红**：F-PM6 有 6 张卡、实测网格 4 列，四列轨道都被首行占满；CSS Grid 的 `auto-fit` 只折叠没有条目的空轨道，因此与 `auto-fill` 表现完全一致。WV-02 红了（F-PM1 单张卡时 `auto-fit` 会把卡拉满整行，宽度断言抓住）。
  3. **RV-8 两个变体分别命中**：8a 命中 WV-11、WV-34（WV-12 不红，因为点击无效不影响重进回折叠）；8b 命中 WV-12、WV-34（WV-11 不红，因为展开本身正常）。设计写的是「点了不生效，或重进不回折叠」，两变体合起来覆盖 WV-11 / WV-12 / WV-34。
- **连带红行说明**：表里的「连带红行」是被弄坏后自然波及的非目标断言（例如后端模块规则坏了会让 F-PM6 / F-PM8 的排序、汇总、段数一起变；设置页默认值坏了会让每一项依赖默认 `cards` 的断言变）；不是断言改动，也没有把连带红行算作通过。个别场景中途抛错会留下服务端语言 / 布局状态给后面场景（例如 RV-14 的 F-PM8 少了一张卡导致 WV-22 等超时），同样如实记在 evidence JSON 里。

## 6. 没做的事 / 边界

1. **5 条无 Vue 目标行的 RV 未在 Vue 走查里做**：RV-15、RV-17、RV-19、RV-20、RV-39（见 §5.1）；对应后端 / WinUI 列不在本记录范围。
2. **2 条设计目标行未能让预期断言变红**（RV-1 的 WV-31、RV-12 的 WV-08，原因见 §5.2）；没有为了凑红去改断言或加夹具外检查。RV-8 按两个变体做，单变体与设计目标列的对应关系已写明。
3. **与硬性要求 5 的一处解读**：数据期望用脚本文本夹具 + 独立 D-PM-2/D-PM-6 模型自算（不是从 `GET /pipeline` 响应的 `status/counted/done/moduleSummary` 回读后自算）。原因：RV-2/3/4/29 改的正是服务端返回的模块规则 / 阶段标题，若期望跟着响应走，UI 与坏响应会一致而抓不到；脚本里仍在 WV-00 读 `/pipeline` 核对 F-PM1 形状与降级、在 WV-22 核对 `stages[].title` 的 en 值。UI 文案与阶段标题均从字典 / CLI 语言文件导入插值，没有硬编码界面句子。
4. **没跑**：`engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1`、WinUI 构建 / `check-res-keys.mjs`（并行分工）、文档同步（`engine/gui/README.md` 等）。`engine/cli`、`engine/gui/lib/**`、`server.js`、`engine/gui/test/**`、`.claude`、`profiles`、`engine/INDEX.md` 没有写盘改动；`git status` 里 `engine/gui-winui/**` 等改动是并行工作的结果，不是本轮所改。
5. 走查只在本机 Node v22.22.3 + 本机无头 Edge（1440×900 窗口，实测视口宽约 1414）上跑；未覆盖其它浏览器 / 操作系统、读屏软件真播报、触屏；`VERIFY_WAIT_MS` 仅在反向验证红跑时设为 3000ms，最终自验用缺省 10000ms。
6. 第二轮走查没有占用 47730、没有探活或复用用户实例、没有替用户启动客户端、没有按进程名结束任何进程；临时目录已删除。没有 git commit / push / stash / checkout / reset。
