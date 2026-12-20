# engine-gui 功能模块列表与完成状态 — 10 后端实施记录

> 📎 **全文级参考示例声明（demo）**：本文与本文引用的测试里出现的项目名（`smoke-pm`、`demo`）、模块名（`auth`、`order-entry`、`reports`、`settings`、`import-slice`、`read-model`、`audit-notes`、`mod-07`…`mod-12`、`mod-a` 等）与夹具仓里的 profile 名全部是中性示例，只用来说明规则、夹具与验证，不对应任何真实项目；真实取值一律以项目仓 `INDEX.md` 为准。

> 设计：同目录 `00-decisions.md`（v1.5）。后端相关的是 D-PM-1…D-PM-4（数据来源、完成口径、降级、接口契约）、D-PM-12 / D-PM-13（设置项与服务端校验）、D-PM-10 的后端单测 V1–V17 与反向验证表的「后端」列、§4 的后端分账。
> 分工：本记录只覆盖后端——`engine/gui/lib/pipeline.js`、`engine/gui/lib/engine.js`、`engine/gui/server.js` 的设置两处、`engine/gui/test/modules.test.js` 与 `engine/gui/test/settings.test.js`。Vue 客户端、WinUI 客户端、文档同步（`engine/gui/README.md`、`engine/manual/04-workbench.md`、根 `README.md`、`15-design-p6.md` 的追平登记）不在本轮文件归属内，一个字没动；没有 git commit。
> 基线：git `3151299`；开工时三个源文件没有未提交改动；`cd engine/gui && npm test` 复跑 `# tests 46 / # pass 46 / # fail 0`。

| 属性 | 值 |
|------|-----|
| 版本 | v1.1（v1.0 交付后按 Gate 2 的 W-2 补了向导兜底对象，§8） |
| 日期 | 2026-12-20 |
| 改动规模 | `git diff --stat`：3 个源文件，131 行新增、14 行删除（`pipeline.js` +102/−11、`server.js` +21/−2、`engine.js` +8/−1；`server.js` 比首轮多改的那一行是 Gate 2 的 W-2 补的向导兜底，§8）；另新增两个测试文件（622 行、188 行） |
| 草稿目录 | `E:/Temp/pm-backend-8DoZtl`（仓外；本轮的对拍脚本、留档 JSON、运行日志都在里面，供复核，不属于交付物） |

## 0. 结论先行

- **做了什么**：
  1. `parsePipeline` 的返回值在既有四字段之后追加 `modules` 与 `moduleSummary`，两处降级的提前返回也带全（D-PM-4）；模块级判定是一个纯函数 `moduleStates`，`module.exports` 只多导出这一项；`normStatus` / `aggregateStageKeys` / `aggregateGate` 的函数体与改造前逐字相同。
  2. 阶段标题的 `t()` 从模块加载期挪到生成行处（W-1 修法 a）：中文取值与改造前逐字相等，英文界面下变成 en 字典值。
  3. 设置键 `moduleLayout`：`PUT /api/settings` 只认 `cards` / `list` / `board`，非法值回 400 并给一句直白短句（中英成对）；`GET /api/settings` 回读，没设置时回 `cards`；经现有的 `writeSettings` 落盘。
  4. 新增 18 条单测（V1–V17），基线 46 → 64。
- **自验**：`cd engine/gui && npm test` 在最终代码上 17 次完整运行全部 `# tests 64 / # pass 64 / # fail 0`、exit 0；改造前后对拍（留档 11 条 + 随机 3000 组）0 处不同；测试夹具与设计文档的代码块逐字一致；反向验证后端 11 条，第一轮目标行全部变红。
- **需要主会话知悉的 5 件事**（详见 §6）：
  1. ask 步骤 4 写「用 i18n 键给直白短句」，设计 D-PM-13 定的是两句落在 `server.js` 本地（`engine/cli` 不可动）。按设计落地。
  2. 本机 `listen(0)` 约 0.14% 会抽中 `fetch` 不肯连的端口，测试会以 `fetch failed` 偶发变红。这是与代码无关的环境问题，既有测试文件同样带着这个概率；我只加固了自己新增的两个测试文件，既有文件不在归属内、没动。
  3. 向导路由的兜底对象（`engine/gui/server.js:568`）首轮没带两个新字段（按设计与归属没有动）；Gate 2 的 W-2 之后用户决定现在补，已补，见 §8。
  4. 反向验证修正标记后的复跑被中断，只完成 RV-1 一条。
  5. `npm run build`、两级冒烟、真实进程启动路径的冒烟没有跑；文档同步没有动。

## 1. 门禁与验证（本轮实跑，命令逐字）

下表里的 `<草稿>` 指 `E:/Temp/pm-backend-8DoZtl`（仓外草稿目录）。

| 检查 | 命令 | 结果 |
|------|------|------|
| 后端单测（设计门禁、ask 步骤 6） | `cd engine/gui && npm test` | 最终代码上 17 次：连续 16 次（`<草稿>/fin-1.log`…`fin-16.log`）+ 收尾复跑 1 次（`<草稿>/final2-npm-test.log`），每次 `# tests 64 / # pass 64 / # fail 0`、exit 0；其中 `V` 编号的新用例 18 条全过 |
| 基线（改动前） | 同上 | `# tests 46 / # pass 46 / # fail 0` |
| 改造前后对拍 | `node <草稿>/parity.js D:/Project/ai-project-engine <草稿>/before.json` | V9a（V1、V7 全部输入）6/6 相等；补充 5 条相等；随机 3000 组（模块数 > 0 的 2493 组）老四字段不等 0 组；exit 0 |
| 三个函数体没动 | `node <草稿>/untouched-check.js D:/Project/ai-project-engine <草稿>/snapshot/pipeline.before.js` | `extractFrontmatter` / `parseYamlLite` / `normStatus` / `rawStatus` / `aggregateStageKeys` / `aggregateGate` 六个既有函数与 `git show HEAD:engine/gui/lib/pipeline.js` 逐字相同；exit 0 |
| 既有测试没改 | `sha256sum -c <草稿>/sha-before.txt`（改动前记下的 11 个既有测试文件 + 3 个源文件的校验和） | 11 个既有测试文件全部 `OK`；变化的只有本轮要改的 3 个源文件 |
| 夹具与设计一致 | `node <草稿>/fixture-check.js D:/Project/ai-project-engine` | 9 项一致（F-PM6 整篇 2067 字符、F-PM8 追加两条、F-PM12 追加六条、F-PM6D / F-PM12b 的派生、坏索引三种）；exit 0 |
| 本记录自查 | `node <草稿>/record-check.js D:/Project/ai-project-engine <草稿>/before.json` | §3 的 8 个留档 JSON 块与 `<草稿>/before.json` 的值相同；本记录引用的 83 处「文件:行」都指向它声称的内容；exit 0 |
| 反向验证（后端列） | `node <草稿>/rv-run.js <草稿>/rv-hook.js D:/Project/ai-project-engine/engine/gui`（内存里埋坏，只读工作区） | 第一轮 11 条的目标行全部变红（§5.3）；复跑只完成 RV-1 就被中断 |
| 偶发失败根因 | `node <草稿>/fetch-probe.js 1500 a`（b、c、d 并行）；`netsh int ipv4 show dynamicport tcp` | 6000 个新实例里 6 次 `fetch failed`，cause 都是 `bad port`；本机动态端口段是 1024 起 13977 个（§5.4） |
| 没有跑 | `cd engine/gui && npm run build`；`engine/gui-winui/tools/smoke.ps1`；`engine/gui-winui/tools/smoke-ui.ps1`；真实进程（`node server.js --port 0`）的启动路径冒烟 | 见 §6.4 |

## 2. 改动清单与落地证据

### 2.1 `engine/gui/lib/pipeline.js`（+102 / −11；行尾保持原样——第 1 行 LF、其余 CRLF）

| 设计要求 | 落地位置 |
|------|------|
| D-PM-4：`parsePipeline` 的返回值追加 `modules`、`moduleSummary`，排在既有四字段之后 | 返回对象 `engine/gui/lib/pipeline.js:193-200`（`modules: states` 在 `:198`、`moduleSummary` 在 `:199`）；返回形状的注释 `:176-178` |
| D-PM-3 / D-PM-4：无 INDEX、坏 YAML 两处提前返回也带全两个新字段 | `degraded(reason)` `:172-174`；两处调用 `:181`（`no-index`）、`:183`（`bad-yaml`）。两处原来各写一个四字段对象字面量，现在走同一个函数，四个老字段的取值不变（§1「改造前后对拍」为证） |
| D-PM-1 / D-PM-2：模块级判定是纯函数，规则逐条对齐项目级聚合 | 规则注释 `:100-105`；三路规则 `threeWay` `:108-112`；一个模块在一段里的参与者 `moduleParts` `:115-133`（收集规则同 `aggregateStageKeys` / `aggregateGate`，唯一差别是空集回 `null`）；模块级判定 `moduleStates` `:146-162`（五段 `:148-151`，`counted` `:152`、`:157`，`done` `:158`，一个计入段都没有 → `pending` `:156`） |
| D-PM-4：`name` / `domain` 没写、不是字符串或是空串 → `null`，否则原样透传 | `textOrNull` `:136-138`，用在 `:154-155` |
| D-PM-4：`moduleSummary` = `{ total, complete, inProgress, pending }` | `summarizeModules` `:165-168` |
| D-PM-2 / D-PM-11：`normStatus` / `aggregateStageKeys` / `aggregateGate` 函数体一字不动 | `:51-58`、`:64-82`、`:84-98` 与改造前逐字相同（§1「三个函数体没动」） |
| §4：`module.exports` 多导出一项 | `:203` → `{ parsePipeline, moduleStates }` |
| D-PM-4：W-1 修法 a——三处 `title: t(…)` 的求值挪到 `parsePipeline` 生成行处 | `STAGE_MAP` 三处改存字典键 `titleKey` `:25`、`:27`、`:28`；`Gate 1` / `Gate 2` 字面量不动 `:26`、`:29`；取标题的 `stageTitle` `:33-35`；生成行处 `title: stageTitle(seg)` `:188`。说明注释 `:19-22` |

### 2.2 `engine/gui/lib/engine.js`（+8 / −1）

| 设计要求 | 落地位置 |
|------|------|
| D-PM-13：`MODULE_LAYOUTS = ['cards', 'list', 'board']` 并导出 | `engine/gui/lib/engine.js:20`；导出 `:114` |
| D-PM-13：`readSettings()` 两个返回对象各加一行 `moduleLayout` 归一（不是三者之一 → `cards`） | `:38`（文件读得出的分支）；`:41`（读不出或不是 JSON 的整份缺省） |
| `writeSettings` 不用改 | `:46-53` 未动（保留式写入，只盖传入的键） |

### 2.3 `engine/gui/server.js`（+20 / −1）

| 设计要求 | 落地位置 |
|------|------|
| D-PM-13：`PUT /api/settings` 加 `moduleLayout` 分支（校验 + 400 + 放进 `patch`，经现有 `engine.writeSettings` 落盘） | `engine/gui/server.js:413-419`；`writeSettings(patch)` 的调用 `:423` 未动 |
| D-PM-13：非法值的 400 短句，中英各一句、按 i18n 模块当前的语言取 | `MODULE_LAYOUT_INVALID_TEXT` `:27-30`（逐字 = D-PM-13 的表）；取句 `moduleLayoutInvalid` `:31`；从 i18n 模块多取一个 `lang` `:20`；说明注释 `:22-26` |
| D-PM-13：`engineInfo()` 回读 `moduleLayout`（没设置时回缺省） | `:102`（排在原有六个键之后） |
| pipeline 路由不动 | `:576-597` 未动；向导路由的兜底对象 `:568` 在 Gate 2 的 W-2 之后补了两个新字段（§8） |

### 2.4 新增测试

`engine/gui/test/modules.test.js`（12 条；文件头有 📎 文件级声明 `:6-8`）：

| 用例 | 行 | 要点 |
|------|----|------|
| V1 | `:348` | 六模块夹具逐项 = D-PM-4 完整示例；导出的 `moduleStates` 与 `parsePipeline` 内部结果相同；`result` / `ModuleState` / `ModuleStage` / `moduleSummary` 的键序 |
| V2 | `:365` | 缺 key 的段 `null`、不计入 `counted`；设计段只按声明了的 key 判 |
| V3 | `:385` | n/a 族六种写法在段与门上都回 `null`；大小写不敏感 |
| V4 | `:407` | fail / pending / todo → `pending`；门禁 fail 照常计入 |
| V5 | `:425` | F-PM8 的 `audit-notes`：未开始、`counted 0`、五段全 `null`，仍列入清单与汇总 |
| V6 | `:438` | `name` / `domain` 没写、空串、不是字符串、显式 `null` → `null`；字符串原样 |
| V7 | `:454` | 降级五输入 + 路由传 `null`：`modules: []`、汇总四个 0、reason 各就各位；非对象条目不列入清单 |
| V8 | `:480` | 五份固定夹具 + 随机 300 组：项目级段状态 == 各模块该段状态再聚合；并与独立参考实现逐项相等 |
| V9a | `:501` | V1、V7 全部输入的老四字段 = 改造前留档（`BEFORE` `:216`、`BEFORE_EXTRA` `:225`）；另对拍 5 条补充输入 |
| V10 | `:521` | 汇总四数 = 各状态个数，= D-PM-10 的五组期望数字 |
| V11 | `:552` | 进程内实例（`listen(0)`）+ `mkRepo` 夹具仓：`GET /pipeline` 的新字段形状；`PUT {lang: "en"}` 后标题换成 en |
| V9b | `:599` | 排在文件最后；`initLang('en')` → en 三值；`zh-CN` 复原；两种降级仍是 `[]`；`no-modules` 照常出 5 行且标题跟语言走；`finally` 复原 |

`engine/gui/test/settings.test.js`（6 条）：

| 用例 | 行 | 要点 |
|------|----|------|
| V12 | `:50` | 没有 `settings.json` 时回 `cards`；原有六个键照旧、次序不变；GET 不落盘 |
| V13 | `:72` | `list` / `board` / `cards` 逐个 200、回显、回读一致 |
| V14 | `:84` | 九种非法值逐个 400、不落盘、回读仍是上一次的合法值；短句 zh 含「须为」、切 en 后含 `must be`（两句都逐字断言） |
| V15 | `:116` | `settings.json` 与 `readSettings()` 都是 `board` |
| V16 | `:126` | 只改形态时 `lang` 仍是 `en`、其余四键不动；两键一起提交；磁盘逐键核对（只有提交过的键变，不多出别的键） |
| V17 | `:167` | 手改坏的值回缺省；不是 JSON 的文件整份回缺省；`PUT {}` 400 |

两个文件的三个本地助手（隔离家目录、`withServer`、`api`）照 `engine/gui/test/improvements.test.js:12-37` 写（`modules.test.js:16-19`、`:30-48`；`settings.test.js:13-16`、`:27-45`）。

## 3. V9 留档（改造前的 `parsePipeline`，改动之前打印）

### 3.1 怎么打的

改动任何文件之前跑 `<草稿>/before.js`：直接 `require` 工作区里改造前的 `engine/gui/lib/pipeline.js`（当时与 `git HEAD` 相同，`sha256` 见 `<草稿>/sha-before.txt`），语言是测试进程的缺省 zh-CN（没调 `initLang`），对每个输入打印 `parsePipeline` 返回的键与 `current / nextCommand / stages / reason`。完整输出在 `<草稿>/before.json`。

- **V1 的输入**：F-PM6 整篇 INDEX（D-PM-10 的 yaml 代码块，与 `modules.test.js:52-173` 的夹具逐字一致，§5.2）。
- **V7 的五个输入**（逐字）：

| 编号 | 输入 |
|------|------|
| V7-1 | `"---\nmodules: []\n---\n"` |
| V7-2 | `"---\nmodules:\n---\n"` |
| V7-3 | `"---\nmodules:\n  - foo\n---\n"` |
| V7-4 | `"---\nmodules: [未闭合\n---\n"` |
| V7-5 | `"workspace index body\n"`（整篇去掉 frontmatter，只剩一行正文） |

### 3.2 V1

```json
{
  "current": "design",
  "nextCommand": "/design",
  "stages": [
    {
      "id": "design",
      "title": "设计 D0-D4",
      "status": "in_progress",
      "command": "/design"
    },
    {
      "id": "gate1",
      "title": "Gate 1",
      "status": "in_progress",
      "command": "/validate"
    },
    {
      "id": "backend",
      "title": "后端 B1-B7",
      "status": "in_progress",
      "command": "/feature"
    },
    {
      "id": "frontend",
      "title": "前端 F1-F4",
      "status": "in_progress",
      "command": "/feature"
    },
    {
      "id": "gate2",
      "title": "Gate 2",
      "status": "in_progress",
      "command": "/validate"
    }
  ],
  "reason": null
}
```

改造前 `parsePipeline` 返回的键是 `["current","nextCommand","stages","reason"]`。

### 3.3 V7

**[V7-1] `modules: []`**

```json
{
  "current": "design",
  "nextCommand": "/design",
  "stages": [
    {
      "id": "design",
      "title": "设计 D0-D4",
      "status": "pending",
      "command": "/design"
    },
    {
      "id": "gate1",
      "title": "Gate 1",
      "status": "pending",
      "command": "/validate"
    },
    {
      "id": "backend",
      "title": "后端 B1-B7",
      "status": "pending",
      "command": "/feature"
    },
    {
      "id": "frontend",
      "title": "前端 F1-F4",
      "status": "pending",
      "command": "/feature"
    },
    {
      "id": "gate2",
      "title": "Gate 2",
      "status": "pending",
      "command": "/validate"
    }
  ],
  "reason": "no-modules"
}
```

**[V7-2] `modules:` 为 null**

```json
{
  "current": "design",
  "nextCommand": "/design",
  "stages": [
    {
      "id": "design",
      "title": "设计 D0-D4",
      "status": "pending",
      "command": "/design"
    },
    {
      "id": "gate1",
      "title": "Gate 1",
      "status": "pending",
      "command": "/validate"
    },
    {
      "id": "backend",
      "title": "后端 B1-B7",
      "status": "pending",
      "command": "/feature"
    },
    {
      "id": "frontend",
      "title": "前端 F1-F4",
      "status": "pending",
      "command": "/feature"
    },
    {
      "id": "gate2",
      "title": "Gate 2",
      "status": "pending",
      "command": "/validate"
    }
  ],
  "reason": "no-modules"
}
```

**[V7-3] 条目是标量**

```json
{
  "current": "design",
  "nextCommand": "/design",
  "stages": [
    {
      "id": "design",
      "title": "设计 D0-D4",
      "status": "pending",
      "command": "/design"
    },
    {
      "id": "gate1",
      "title": "Gate 1",
      "status": "pending",
      "command": "/validate"
    },
    {
      "id": "backend",
      "title": "后端 B1-B7",
      "status": "pending",
      "command": "/feature"
    },
    {
      "id": "frontend",
      "title": "前端 F1-F4",
      "status": "pending",
      "command": "/feature"
    },
    {
      "id": "gate2",
      "title": "Gate 2",
      "status": "pending",
      "command": "/validate"
    }
  ],
  "reason": "no-modules"
}
```

**[V7-4] 坏 YAML**

```json
{
  "current": null,
  "nextCommand": null,
  "stages": [],
  "reason": "bad-yaml"
}
```

**[V7-5] 无 frontmatter**

```json
{
  "current": null,
  "nextCommand": null,
  "stages": [],
  "reason": "no-index"
}
```

### 3.4 补充留档（设计 V9a 只要求 V1、V7；以下 5 条是「只增不改」的额外证据）

**[X-null] 流水线路由读不到文件时的实参 `null`**

```json
{
  "current": null,
  "nextCommand": null,
  "stages": [],
  "reason": "no-index"
}
```

**[X-F-PM6D] 六模块全部已完成**

```json
{
  "current": "delivered",
  "nextCommand": null,
  "stages": [
    {
      "id": "design",
      "title": "设计 D0-D4",
      "status": "complete",
      "command": "/design"
    },
    {
      "id": "gate1",
      "title": "Gate 1",
      "status": "complete",
      "command": "/validate"
    },
    {
      "id": "backend",
      "title": "后端 B1-B7",
      "status": "complete",
      "command": "/feature"
    },
    {
      "id": "frontend",
      "title": "前端 F1-F4",
      "status": "complete",
      "command": "/feature"
    },
    {
      "id": "gate2",
      "title": "Gate 2",
      "status": "complete",
      "command": "/validate"
    }
  ],
  "reason": null
}
```

**[X-F-PM8] [X-F-PM12] [X-F-PM12b]**：三条的老四字段与 §3.2 的 V1 逐字相同（`current: "design"`、五段全 `in_progress`、`reason: null`），见 `<草稿>/before.json` 与 §1「改造前后对拍」的三行。

### 3.5 W-1 的改造前证据

同一份留档脚本在最后调了 `initLang`：

- `initLang('en')` 之后 F-PM6 的 `stages[].title`（改造前）：`["设计 D0-D4","Gate 1","后端 B1-B7","前端 F1-F4","Gate 2"]`——仍是中文，缺口成立（三处 `title: t(…)` 在 `require` 时就求值了）。
- `initLang('zh-CN')` 复原后：同上。

改造后同一输入：`initLang('en')` → `["Design D0-D4","Gate 1","Backend B1-B7","Frontend F1-F4","Gate 2"]`（= `engine/cli/lib/lang/en.js:346-348` 的三个值）；`initLang('zh-CN')` → 与改造前逐字相同（§1「改造前后对拍」）。

## 4. 测试数对账

| 项 | 数 |
|----|----|
| 基线（改动前复跑） | 46 |
| `test/modules.test.js` | 12（V1、V2、V3、V4、V5、V6、V7、V8、V9a、V10、V11、V9b） |
| `test/settings.test.js` | 6（V12–V17） |
| 合计 | **64** = 46 + 18，与设计 D-PM-10「基线 46 → 预计 46 + 18 = 64」一致 |

运行情况（`node --test` 默认并发跑各文件，每个文件独立进程）：

- 最终代码上 17 次完整运行：全部 `64 / 64`。
- 定稿前的中间状态上 48 次完整运行：46 次 `64 / 64`；1 次红在 V10（我自己测试代码的错，已修，§6.5）；1 次红在 V15（环境偶发，当次没留下错误详情，症状与 §5.4 的根因一致）。

## 5. 自验明细

### 5.1 只增不改

- `<草稿>/parity.js` 用 `git show HEAD:` 取出改造前的 `pipeline.js`（连同它依赖的 `engine/cli/lib` 下四个文件）放进草稿目录，与工作区里改造后的版本对拍：留档的 11 条输入，老四字段「改造前 == 改造后」且「改造前 == 留档」全部为真；另有固定种子的随机 3000 组（0–6 个模块，随机声明 key、随机状态词，含 n/a 族与大小写变体），老四字段不等 0 组。
- 改造后 F-PM6 的 `modules` / `moduleSummary` 与 D-PM-4「完整示例」逐项相同（V1 断言）。
- 既有测试文件：11 个文件的 `sha256` 与改动前记录的一致（`pipeline.test.js`、`improvements.test.js` 一字未改仍绿；ask 步骤 5 说的「既有断言因英文下标题变化而必须调整」没有发生）。

### 5.2 夹具与设计文档逐字一致

`<草稿>/fixture-check.js` 把 `modules.test.js` 的夹具区（`:52-173`）取出来求值，与 `00-decisions.md` 里的 yaml 代码块比：F-PM6 整篇（2067 字符）、F-PM8 追加的两条、F-PM12 追加的六条（`mod-07` 那条依次换 name）逐字相同；F-PM6D 里没有残留的非 `complete` / `pass` / `n/a` 状态、`n/a` 的个数不变；F-PM12b 的 `mod-07` 后端是 `in_progress`；坏索引三种与设计一致。

### 5.3 反向验证（设计反向验证表的「后端」列，11 条）

做法：`<草稿>/rv-hook.js` 经 `node --require` 预加载，按 `RV_ID` 把目标源文件的内容在内存里改掉再编译（埋坏的目标串必须恰好出现 1 次），然后在 `engine/gui` 下跑整套 `node --test`。工作区文件只读——跑前跑后 5 个文件的 `sha256` 一致。

第一轮（`rv-run.js`，11 条全部跑完）：

| RV | 埋坏（后端侧的等价改法） | 目标行 | 目标行 | 通过数 | 连带变红（非目标行） |
|----|------|------|------|------|------|
| RV-1 | 清单倒序下发（设计原文是客户端排序；后端的事实源是「按声明次序下发」） | V1 | 红 | 54/64 | V2、V4、V5、V6、V7、V8、V10、V11、V9b |
| RV-2 | 模块规则改成「任一段完成即已完成」 | V1、V8 | 都红 | 57/64 | V4、V5、V10、V11、V9b |
| RV-3 | n/a 当 pending 计入 | V3、V8 | 都红 | 57/64 | V1、V5、V10、V11、V9b |
| RV-4 | 未声明 key 当 pending | V2、V8 | 都红 | 53/64 | V1、V3、V4、V5、V6、V7、V10、V11、V9b |
| RV-5 | 删掉无 frontmatter 的提前返回 | V7 | 红 | 60/64 | 既有 2 条（`pipeline：解析/当前阶段/命令映射/降级`、`无 modules → no-modules；无 frontmatter → no-index`）、V9a |
| RV-14 | 零计入模块不列入清单与汇总 | V5、V10 | 都红 | 59/64 | V3、V7、V8 |
| RV-17 | `normStatus` 的 fail 分支改成 `in_progress` | V4、V8 | 都红 | 62/64 | 无 |
| RV-18 | 缺省改成 `list` | V12 | 红 | 62/64 | V17 |
| RV-19 | 服务端不校验 | V14 | 红 | 63/64 | 无 |
| RV-20 | `writeSettings` 改成整份覆盖 | V16 | 红 | 62/64 | V14 |
| RV-29 | `t()` 挪回模块加载期 | V9b、V11 | 都红 | 62/64 | 无 |

11 条的目标行全部变红。两点如实说明：

- 第一轮驱动脚本把 11 条都打印成了 `[FAIL]`——它的「钩子已生效」计数去数子进程 stderr 上的标记，而测试运行器会吞掉子进程的 stderr，所以计数是 0；目标行变红是同一份输出里的事实。这是我的检测写法的错，不是埋坏没生效。
- 修正标记方式后的复跑只完成 RV-1（`[ok]`，钩子生效 10 次，V1 红、通过数 54/64，与第一轮一致）就被中断，其余 10 条没有带着修正后的标记复跑。

### 5.4 偶发失败与根因（环境问题，与本次改动无关）

- **现象**：定稿前 48 次完整运行里 1 次红在 V15；第一次会话中断后复跑 1 次红在既有用例「静态页与安全头」（`engine/gui/test/gui.test.js:134`，`TypeError: fetch failed`）。两次都是对一个新起的 `listen(0)` 实例发的第一个请求。
- **根因（实跑确认）**：`fetch`（WHATWG）有一张「bad port」表，表上的端口在建连之前就拒绝。本机 TCP 动态端口段是 `1024` 起 `13977` 个（`netsh int ipv4 show dynamicport tcp`；Windows 缺省是 49152 起），段内落着 19 个这样的端口：`1719`、`1720`、`1723`、`2049`、`3659`、`4045`、`4190`、`5060`、`5061`、`6000`、`6566`、`6665`–`6669`、`6679`、`6697`、`10080`。`listen(0)` 抽中其中一个的概率约 19 / 13977 ≈ 0.14%。
- **证据**：`<草稿>/fetch-probe.js` 用真实的 `createServer()` 起实例、每个实例发一次 `GET /`，4 个进程并行各 1500 次：`fetch failed` 共 6 次，cause 全是 `bad port`，端口是 `6000`、`6665`、`6667`、`6668`、`6669`、`10080`；相邻两次实例拿到同一端口 0 次（排除了「端口复用 + 旧连接」的猜想）。直接对这 19 个端口调 `fetch`，全部 `bad port`；对 `18080` 则是 `ECONNREFUSED`（正常发起连接）。
- **影响面**：所有「`listen(0)` 起实例 + `fetch`」的测试都带着这个概率，包括既有文件（`gui.test.js` 4 处、`improvements.test.js` 4 处、`refresh.test.js` 1 处，另有 `doc-center` / `docs` / `domains` / `funcview` 四个文件各自的助手）；我新增的两个文件共 7 处。
- **我做了什么**：只在自己新增的两个测试文件里加固了 `withServer`（`modules.test.js:25-39`、`settings.test.js:22-36`）——系统分配的端口落在表上就关掉重听，端口仍由系统分配（符合「临时实例一律 `listen(0)`」的约定）。加固后最终代码 17 次完整运行全绿。既有测试文件不在我的归属内，没动；要不要同样处理由主会话定。

## 6. 与设计 / 指令的出入、解读与没做到的事

### 6.1 与 ask 措辞的出入（1 条，按设计落地）

ask 步骤 4 写「用 i18n 键给直白短句，zh / en 字典成对」；设计 D-PM-13 定的是：`engine/cli` 不可动，cli 字典里加不了键，所以中英两句落在 `engine/gui/server.js` 本地、按 i18n 模块当前的语言取。本轮按设计落地（`engine/gui/server.js:22-31`）：两句写成一个本地表 `MODULE_LAYOUT_INVALID_TEXT`（键是语言名，中英成对），取句函数按 `lang()` 选；注释里标了将来的字典键名 `srv.settings.moduleLayoutInvalid` 与「放开 `engine/cli` 后一行替换」的位置。`engine/cli` 下一个字没动。

### 6.2 设计字面之内的小解读（3 条）

1. **`domain` 是空串**：D-PM-4 的字段表写「没写或不是字符串 → `null`」，V6 的用例名写「name / domain 缺失或空串 → `null`」。两处取并集：空串也回 `null`（`pipeline.js:136-138`，V6 有断言）。纯空白串按字面不算空串，原样透传。
2. **两处降级的提前返回抽成 `degraded(reason)`**（`pipeline.js:172-174`）：四个老字段的取值不变（§5.1 为证），只为「两处都带全新字段」只写一次。
3. **`module.exports` 只多导出 `moduleStates` 一项**（设计 §4 写「多导出一项」）。汇总 `summarizeModules` 是内部函数，经 `parsePipeline` 的 `moduleSummary` 覆盖（V10）。

### 6.3 新增测试里超出设计字面的加强（3 条）

1. V8 在设计要求的「项目级段状态 == 各模块该段状态再聚合」之外，多对拍了一个不调被测代码的独立参考实现（`modules.test.js:278-317`，归一表与三路规则在测试里各写一遍）。RV-17（`normStatus` 的 fail 分支）只有靠这一层才红得出来。
2. V9a 多对拍了 5 条补充输入（§3.4）。
3. `withServer` 的禁用端口重听（§5.4）。

### 6.4 没做到 / 没跑的事

1. **`cd engine/gui && npm run build`（vite）没跑**。后端三个文件不在 vite 的打包范围内（`engine/gui/vite.config.js:14-19`，产物是 `www-dist/`），构建归 Vue 实施者；它会重写 `engine/gui/www-dist`，本轮没有碰。
2. **两级冒烟（`engine/gui-winui/tools/smoke.ps1`、`smoke-ui.ps1`）没跑**。它们是 WinUI 客户端的冒烟，不在后端分工；两个端点的进程内 e2e 由 V11–V17 覆盖。
3. **真实进程的启动路径冒烟没跑**（`node server.js --port 0`、预写 `settings.lang` 后看阶段标题）。`initLang` 的启动路径与热更新路径是同一个函数（`engine/gui/server.js:745` 启动时、`:426` PUT lang 时），V9b（进程内 `initLang('en')`）与 V11（PUT lang 热更新）覆盖到；`main()` 入口的真实进程没有实跑。
4. **反向验证**：第一轮 11 条目标行全红；修正标记后的复跑只完成 RV-1 就被中断（§5.3）。
5. **向导路由的兜底对象没有两个新字段**：`engine/gui/server.js:568` 的 `let pipe = { current: null, nextCommand: null, stages: [], reason: 'no-index' }` 只在 `profiles/<name>/workspace/INDEX.md` 读盘抛错这条注释写着「不该发生」的路径上出现。按设计「pipeline 路由不动」与本轮 `server.js` 的归属（仅设置两处）没有动。要补的话是在这个对象字面量上加 `modules: [], moduleSummary: { total: 0, complete: 0, inProgress: 0, pending: 0 }`——Gate 2 的 W-2 之后用户决定现在补，已补（§8）。
6. **文档同步（DR-03，设计 §4 的清单）没动**：`engine/gui/README.md` 的接口表加 `moduleLayout`、`engine/manual/04-workbench.md`、根 `README.md`、`15-design-p6.md` 的「已修」登记——不在本轮文件归属内。
7. **`srv.settings.someKeyRequired` 那句仍不列 `moduleLayout`**（设计 D-PM-11 已登记：`engine/cli` 不可动；V17 只断言状态码）。
8. **既有测试的偶发 `bad port` 没有处理**（§5.4）：不在归属内，需要主会话定。

### 6.5 开发中改掉的自测错误（如实登记，被测实现没有因此改过）

1. V10 把模块 `status` 的取值 `in_progress` 与汇总字段名 `inProgress` 混用，按模块逐个数的那条断言红了一次。
2. V8 的随机生成器会产出空条目：写成 YAML 是空项，解析成 `null`，被 `parsePipeline` 既有的条目过滤丢掉，与直接吃对象数组的参考实现口径不一致。生成器改为不产空条目；「空映射 `{}` 算一个零计入模块、标量条目不列入」另在 V7 里断言。
3. V7 的一条补充输入用了引擎 YAML 解析器不支持的形态（标量项之后跟带嵌块的映射项，解析器报「不支持列表项下嵌块」），换成解析器支持的写法。

### 6.6 仓外草稿与临时目录

- `<草稿>` = `E:/Temp/pm-backend-8DoZtl`：留档脚本与 JSON、对拍 / 核对脚本、反向验证脚本与日志、各次 `npm test` 的输出，供复核。第一次反向验证（复制到仓外镜像的做法）被中断时留下的仓内文件副本 `rv/` 已删除。
- 测试与探针按既有测试的做法在系统临时目录留下 `engine-gui-home-*`、`engine-cli-test-*` 等隔离目录，没有清理。
- 本轮没有占用任何固定端口，没有连过 47730，没有启动客户端，没有结束任何进程。

## 7. 门禁第 1 轮：`smoke-ui.ps1` 的 M-8 变红——与后端改动无关（排查记录，2026-12-20）

七项门禁第 1 轮只有「元素级冒烟 smoke-ui.ps1（整包）」没过，失败清单 1 项：`[M-8]`。结论是它与本轮后端改动无关；依据如下，没有改任何文件。

- **失败的只是哪一个子条件**：门禁输出里 M-8 只列出一处不符——「重新激活钮在树上 DetailReactivateBtn 不在树上」。`Row` 只把不符的子条件拼进失败信息（`engine/gui-winui/tools/smoke-ui/Program.cs:1421-1441`），所以同一行里点按钮、消息条文字、按钮消失、`DetailSub` 尾注、回读 `engineVersion` 这五个子条件都是过的。
- **那一行实际发生了什么**：M-7 刚用同一个 `FindId` 读到这枚钮，核对过文字与可用状态（`Program.cs:2971-2975`；本轮 M-7 通过）。M-8 第一行再用 `FindId` 等了 3 秒没等到（`:2981`），紧接着 `ClickId` 用同一个 `FindId` 找到并点中（`:2982`，`ClickId` 的定义 `:1867-1871`）。也就是说钮一直在树上、可用、点得动，只是 UIA 按 AutomationId 的查找在约 3 秒里连续落空。（`Program.cs` 正被并行修改，本节里它的行号取自 2026-12-20 02:57 的文件，以引号里的文字为准。）
- **为什么说与后端改动无关**：
  1. 这枚钮的显隐只在客户端算：`/api/overview` 行的 `engineVersion` / `engineVersionSource` 与 `/api/settings` 的 `engineVersion` 比较（`engine/gui-winui/ViewModels/ProjectListViewModel.cs:51-59`、`ProjectDetailViewModel.cs:114`、`:147`；绑定 `engine/gui-winui/Views/ProjectDetailPage.xaml:176`；`engineVer` 取自 `ProjectDetailPage.xaml.cs:223`）。这几个字段后端一个没动：`/api/overview` 的行在 `engine/gui/server.js:353-358`、`engineVersion` 在 `:110`，都不在本轮的 diff 里。本轮 `server.js` 的 diff 只有三处（`git diff -U0 -- engine/gui/server.js`）：取句函数与本地短句表（`:20-31`）、`engineInfo()` 多一个 `moduleLayout` 键（`:102`）、`PUT /api/settings` 多一段校验（`:413-419`）。
  2. 同一轮冒烟里，真实发布版的客户端逐行读过这两个响应并全过：PM-01（`moduleLayout=cards`、`modules` 长度 1、`moduleSummary={1,0,0,1}`、`modules[0]` 与向导模板自算逐项相等）、PM-04…PM-19（模块数据、次序、汇总）、PM-12 / PM-16（设置写入与回读 `list` / `board`）、PM-26（en 段标题——W-1 修法生效才可能过）。PM 段 29 行，过 26，败 0，不覆盖 3。
  3. M-8 这一行里依赖后端的五个子条件都过，说明重新激活这次写操作前后 `/api/overview` 给的数据是对的。
- **已有的线索（在别人的文件里，没有动）**：驱动里 `FindId` 的注释（`Program.cs:1686-1688`，2026-12-20）已经记过同一个现象——「功能模块分区在详情页异步取数/重排时，UIA 树存在瞬时不可读窗口（M-8 首行曾单次读到 null，下一行 ClickId 又读到同一元素）」，并为此加了一次 60 毫秒的重试；这一轮落空持续了 3 秒以上，重试没兜住。原因落在客户端的树变动时机与驱动的读取方式之间，归 WinUI 客户端与冒烟驱动，不在后端的三个文件里。
- **没有做的事**：没有重跑 `smoke-ui.ps1`（它会 `dotnet publish` / `dotnet build`，写的是 `engine/gui-winui` 下共享的 `obj/`、`bin/`，与并行的其他实施者抢同一组目录；门禁脚本在我返回后会重跑），所以「偶发还是必现」没有实测结论；没有改 `Program.cs` 与任何 WinUI 文件。

## 8. Gate 2 的 W-2：向导兜底对象补上两个新字段（2026-12-20）

- **起因**：Gate 2 报告（同目录 `02-gate2-report.md` §8 的 W-2，WARN、低）指出 `engine/gui/server.js:568` 的向导兜底对象当时仍是四字段，与 D-PM-4「`POST /api/projects/wizard` 响应里的 `pipeline` 对象同步多出这两个字段」不一致。用户看过报告后决定现在补。
- **改动**（只动这一行）：`engine/gui/server.js:568`
  - 改前：`let pipe = { current: null, nextCommand: null, stages: [], reason: 'no-index' };`
  - 改后：`let pipe = { current: null, nextCommand: null, stages: [], reason: 'no-index', modules: [], moduleSummary: { total: 0, complete: 0, inProgress: 0, pending: 0 } };`，行尾加了一句注释（读不到 INDEX 时的兜底，与 `parsePipeline` 的降级返回同形）。
  - 字段名、形状与次序照 D-PM-4 和 `engine/gui/lib/pipeline.js:172-174` 的 `degraded(reason)`。文件仍是 764 行、全 LF，这一行还在第 568 行，前面各节引用的行号不变。
- **测试文件没有改**：gui 测试里对向导响应 `pipeline` 的既有断言只有 `engine/gui/test/improvements.test.js:153` 的 `w.data.pipeline.current`（成功路径，只读 `current`），没有对兜底响应形状的断言，所以「若已有就补一行」没有可补的行。
- **验证**：
  - `cd engine/gui && npm test` 改完后复跑 3 次，每次都是 `# tests 64 / # pass 64 / # fail 0`、exit 0（日志 `<草稿>/w2-npm-test.log`、`w2-npm-test-2.log`、`w2-npm-test-3.log`）。
  - 仓外核对 `node <草稿>/w2-check.js D:/Project/ai-project-engine`，exit 0：① 把 `server.js:568` 的对象字面量求出来，与 `parsePipeline(null)`（`no-index` 的降级返回）逐项相同；键序是 `current / nextCommand / stages / reason / modules / moduleSummary`，`moduleSummary` 的键序是 `total / complete / inProgress / pending`；与坏 YAML 的降级返回只差 `reason`。② 隔离家目录 + `listen(0)` 起进程内实例，真的走一遍：向导正常孵化时响应的 `pipeline` 带六个字段、`modules` 长度 1；只让 `server.js:569` 那一次读新项目的 `INDEX.md` 抛错（引擎激活读同一个文件的那一次放行），向导仍回 HTTP 200，响应里的 `pipeline` 就是上面的兜底对象。
- **没有做的事**：兜底分支没有常驻的单测。它只在「向导孵化成功之后、读 `INDEX.md` 抛错」这条路径上出现，要用测试稳定构造，得替换 `fs.readFileSync` 或在向导处理器里注入故障；本轮按「只动 `server.js` 这一处与记录」没有加。上面那次动态核对是一次性的仓外脚本，不随 `npm test` 跑。
