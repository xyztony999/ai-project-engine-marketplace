# engine-gui 项目开源标记与开源架子 — 后端实施记录

> 📎 **全文级参考示例（demo）声明**：本记录里的项目名、夹具名（`os-mit`、`os-apache`、`demo`、`stack-a`、`Example Holder` 等）、路径、版权人与仓库地址一律是中性示例、测试夹具或占位符，不对应任何真实项目配置；不记录本机 git 用户名的真实值。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-project-opensource（后端实施段） |
| 依据 | 同目录 `00-decisions.md` v1.2（D-OS-1~16、D-OS-26、D-OS-29、D-OS-31） |
| 日期 | 2026-12-20 |
| 改动文件 | 新增 `engine/gui/lib/opensource.js`、`engine/gui/test/opensource.test.js`、本记录；改 `engine/gui/lib/registry.js`、`engine/gui/lib/scaffold.js`、`engine/gui/lib/docs.js`、`engine/gui/server.js`、`engine/cli/lib/lang/zh-CN.js`、`engine/cli/lib/lang/en.js` |

## 1. 落地证据（文件:行）

### 1.1 识别函数 `engine/gui/lib/opensource.js`（D-OS-2、D-OS-7、D-OS-26）

- `opensource.js:10`：闭源词表六个词 `CLOSED_WORDS`（`UNLICENSED / NONE / PROPRIETARY / COMMERCIAL / CLOSED / ALL RIGHTS RESERVED`）；比较前 `trim().toUpperCase()`（`opensource.js:65`）。
- `opensource.js:12-14`：词干次序 `license → licence → copying`、扩展名次序 无 → `.md` → `.markdown` → `.txt` → `.rst`、1 MB 上限 `MAX_PKG_BYTES`。
- `opensource.js:21-37` `readPackageJson`：只读根目录 `package.json`；非文件 / 超过 1 MB 直接跳过；读入后先去开头 BOM（`replace(/^\uFEFF/, '')`）再 `JSON.parse`；解析失败、不是对象（含数组）都返回 `null`，不抛错。
- `opensource.js:39-55` `findLicenseFile`：只 `readdirSync(root)` 不递归；目录条目按名字排序后按固定词干 / 扩展名次序查找；`statSync(...).isFile() && size > 0` 才算；`detail` 返回磁盘原名。
- `opensource.js:57-84` `detectOpenSource`：求值顺序 = ① `package.json` 闭源词 → ② 根目录许可证文件 → ③ `package.json` 开源 `license`（非空、非闭源词、转大写不以 `SEE LICENSE IN` 开头）→ ④ 无信号；整体 `try/catch` 返回无信号，永不抛错。
- `opensource.js:86` 导出 `detectOpenSource`（另导出词表与清单常量）。

### 1.2 登记表 `engine/gui/lib/registry.js`（D-OS-3、D-OS-10）

- `registry.js:3`：文件头注释改为「仅存路径、备注与开源手动标注」。
- `registry.js:38-53` `add(absRoot, note, openSource)`：新条目仅在 `openSource` 是布尔时写入该键；已存在条目仅在请求真的带了布尔时覆盖（`null` / 缺省不冲掉既有手动标注）。
- `registry.js:74-83` 新增 `updateOpenSource(id, value)`：条目不存在返回 `null`；`value === null` 用 `delete entry.openSource` 删键（不留 `null`）；布尔就赋值；先写临时文件再改名（沿用 `save`，`version: 1` 不变）。
- `registry.js:87-96` `rebind` 只改 `root`，手动标注跟着条目走。
- `registry.js:98` 导出 `updateOpenSource`。

### 1.3 开源架子 `engine/gui/lib/scaffold.js`（D-OS-8、D-OS-9、D-OS-11~15）

- 模板常量（逐字取自设计 v1.2 D-OS-12~15）：
  - `scaffold.js:29-40` MIT 全文（9 行，弯引号照录，`{{年份}}` / `{{版权人}}` 两个替换位）；
  - `scaffold.js:41-245` Apache-2.0 全文（202 行，首行空行、无替换位）；
  - `scaffold.js:246-278` `CONTRIBUTING.md`；
  - `scaffold.js:279-301` `README.md`（MIT 版）；`scaffold.js:302-303` Apache 徽章行与 License 节的替换串；
  - `scaffold.js:305-357` `RELEASING.md`。
- `scaffold.js:27` `OPEN_SOURCE_TAGLINE_FALLBACK`（待补句「（待补：用一句话说明这个项目做什么）」）。
- `scaffold.js:441-451` 抽出 `makeWriter(rootAbs, files)`：保留原 `w()` 的根边界断言与相对路径记录，`scaffoldProject` 与 `scaffoldOpenSource` 共用。
- `scaffold.js:455` `scaffoldProject(target, { name, title, stacks, idea, openSource })`：新增可选 `openSource`；写完 `CLAUDE.md` 之后（`scaffold.js:489-503`）计算简介（没填取想法首行去空白截 120 字）、取创建时本地年份、调用 `scaffoldOpenSource` 并把生成文件并入 `files`；`openSource` 缺省时行为不变。
- `scaffold.js:508-510` `renderOpenSourceTemplate`：单遍 `replace(/\{\{(项目名|一句话简介|年份|版权人)\}\}/g, 查表)`，替换值原样保留不二次扫描。
- `scaffold.js:513-543` `scaffoldOpenSource(target, { name, title, tagline, license, copyrightHolder, year })`：返回 `{ files, skipped }`；四份文件按 `LICENSE → CONTRIBUTING.md → README.md → RELEASING.md` 写入；落盘前 `fs.existsSync` 守卫已有文件（跳过并记入 `skipped`）；不生成 `.gitignore`；出稿后 `.replace(/\r\n/g, '\n')` 归一 LF，UTF-8 无 BOM。
- `scaffold.js:550-593` `normalizeOpenSourceRequest(body, gitName)`：
  - 非 `true` 返回 `null`（`false` / 缺省忽略后三个字段）；非布尔且非缺省抛 `E-WIZ-5`（`statusCode = 400`）；
  - 许可证只认 `MIT` / `Apache-2.0`，空串 / `null` / 缺省按 `MIT`，其它抛 `E-WIZ-6`；
  - 版权人不是字符串、含换行或控制字符、去首尾空白后超过 200 字抛 `E-WIZ-8`；去空白后为空且传入的 `gitName` 也为空抛 `E-WIZ-7`；
  - 错误回显值先去掉控制字符再截到 40 字（`scaffold.js:550-553` `echoValue`）；`tagline` 非字符串按空串，取第一行、去首尾空白、截到 120 字。
- `scaffold.js:596-611` `gitUserName({ cwd, env, timeout } = {})`：以家目录为默认工作目录执行 `git config --get user.name`，`spawnSync` 默认超时 3000 毫秒；git 不可用 / 非 0 退出 / 空输出 / 超时 / 异常都返回 `null`，不抛错。
- `scaffold.js:622` 导出 `scaffoldOpenSource`、`normalizeOpenSourceRequest`、`gitUserName`。

### 1.4 文档树 `engine/gui/lib/docs.js`（D-OS-31、D-OS-29）

- `docs.js:4`：文件头范围描述改为「项目文档（根目录）一节 + 引擎手册 + 激活链 profiles」。
- `docs.js:20`：常量 `ROOT_DOC_NAMES = ['README.md', 'CLAUDE.md', 'CONTRIBUTING.md', 'RELEASING.md']`，`docTree` 与 `searchDocs` 共用。
- `docs.js:62-71` `rootDocFiles(root)`：按固定次序只收仓根实存的常规文件。
- `docs.js:73-92` `docTree`：第一节「项目文档（根目录）」（`t('srv.docs.projectDocs')`，`docs.js:81-85`，空则不出节），排在「引擎手册（engine/）」之前；引擎手册一节只来自 `collectMd(root, 'engine', …)`（`docs.js:88-92`）。
- `docs.js:109-110`：`EDIT_PREFIXES / EDIT_EXACT` 原样不动（`CLAUDE.md` 仍可编辑，`README.md` / `CONTRIBUTING.md` / `RELEASING.md` 只读 `E-DOC-1`）。
- `docs.js:196-200` `searchDocs`：仓根清单改用 `rootDocFiles(root)`，与树同一份名单；`engine/`、`profiles/` 递归不变。

### 1.5 服务端 `engine/gui/server.js`（D-OS-5~10）

- `server.js:14`：引入 `./lib/opensource`。
- `server.js:278-291` `POST /api/projects`：收可选 `openSource`（布尔存手动标注；`null` / 缺省不存；其他类型回 400 `srv.os.openSourceInvalid`）。
- `server.js:295-303` 新增 `GET /api/projects/detect-open-source`：缺 `root` 或纯空白回 400 `srv.os.rootRequired`；入参 `trim()` 后 `path.resolve` 再调 `detectOpenSource`，200 返回 `{ ok, openSource }`（不存在的路径也回 200 无信号）。
- `server.js:308-336` `PATCH /api/projects/:id`：扩 `openSource` 键；三个键至少一项否则 400 `srv.registry.noteOrRootRequired`；`openSource` 非布尔且非 `null` 回 400 `srv.registry.openSourceInvalid`；`true/false` 写入、`null` 删键；所有校验在任何写入之前。
- `server.js:380-391` `GET /api/overview`：正常行追加 `openSource`（手动标注优先：`{ isOpen, source: 'manual', detail: null }`；否则实时 `detectOpenSource`），现有字段不动；错误行追加 `openSource: null`。
- `server.js:544` `GET /api/engine/catalog`：顶层追加 `gitUserName: scaffold.gitUserName()`。
- `server.js:583-592` `POST /api/projects/wizard`：在骨架之前调 `normalizeOpenSourceRequest`（表单版权人去空白后非空直接传 `null` 不启 git 进程；为空才调 `gitUserName()` 取缺省）；校验错误带 `statusCode = 400` 由外层 catch 回 400；`scaffoldProject` 传 `openSource: osReq`；`server.js:603` 的 `registry.add(sc.target, note)` 保持两参（D-OS-10 向导登记不带手动标注）。

### 1.6 服务端短句 `engine/cli/lib/lang/{zh-CN,en}.js`（D-OS-16）

两语言同步新增 8 键、改 1 键值，文案逐字照设计表：

| 键 | zh-CN 行 | en 行 |
|----|---------|-------|
| `srv.registry.noteOrRootRequired`（改值） | `zh-CN.js:302` | `en.js:302` |
| `srv.registry.openSourceInvalid` | `zh-CN.js:303` | `en.js:303` |
| `srv.os.rootRequired` | `zh-CN.js:305` | `en.js:305` |
| `srv.os.openSourceInvalid` | `zh-CN.js:306` | `en.js:306` |
| `srv.wizard.badOpenSource` | `zh-CN.js:321` | `en.js:321` |
| `srv.wizard.badLicense` | `zh-CN.js:322` | `en.js:322` |
| `srv.wizard.noHolder` | `zh-CN.js:323` | `en.js:323` |
| `srv.wizard.badHolder` | `zh-CN.js:324` | `en.js:324` |
| `srv.docs.projectDocs` | `zh-CN.js:334` | `en.js:334` |

### 1.7 测试 `engine/gui/test/opensource.test.js`

- 新文件 37 条测试（BT-OS-01~37 各一条），与设计清单逐条对应：`opensource.test.js:93`（BT-OS-01）起至 `:825`（BT-OS-37）。
- 夹具按 v1.2 设计：BT-OS-29 用 `mkRepo({ active: 'demo', stacks: [] })`（`opensource.test.js:665`）；BT-OS-20 用复制 `process.execPath` 命名 `git.exe` + `NODE_OPTIONS=--require` 卡住脚本 + `timeout: 50` 并断言耗时不少于 50ms（`opensource.test.js:529-553`）。
- `withServer` 在 `listen(0)` 分到 Node `fetch`（undici）的 WHATWG 禁用端口（如 4045）时关闭后重新取临时端口（`opensource.test.js:49-78`）——首轮门禁曾因 `fetch failed`（`bad port`，端口 4045）偶发失败，这是根因修复。
- 测试收尾用 `after()` 清理本文件创建的临时目录（含 BT-OS-20 约 80MB 的 node 副本）。

### 1.8 未改文件说明

- `engine/gui/lib/engine.js` 未改：`GET /api/engine/catalog` 在 `server.js` 组装，`gitUserName` 直接取 `scaffold.gitUserName()`，设计没有要求改 engine.js。
- 既有测试文件一字未改：`engine/gui/test/docs.test.js` 原样保留（其 `:117`「有一节标题含『引擎手册』」在夹具写了 `engine/README.md` 的前提下仍通过）；`engine/cli/test/i18n.test.js` 无需修改（两语言键集同步新增，自动覆盖新键配对）。

## 2. 模板与指纹自核

- 两份 LICENSE 全文从 `00-decisions.md` 的 `<!-- LICENSE-MIT:BEGIN/END -->` 与 `<!-- LICENSE-APACHE:BEGIN/END -->` 标记之间用脚本逐字取出（统一 LF），再原样写入 `scaffold.js` 的行数组（`.join('\n') + '\n'`）。
- 提取 / 生成核对结果：
  - MIT（`2000` + `Example Holder`）：9 行 / 1075 字节 / SHA-256 `aaa72659945b72c5bb3d7af76e7238993203a2571b3d0103243aa0218f5b3544`；第 5、7、9 行分别为 436 / 126 / 464 字节，SHA-256 与 D-OS-12 三段指纹一致。
  - Apache-2.0：202 行 / 11358 字节 / SHA-256 `cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30`，无 CR、无 BOM、首行为空。
- 来源页复核：`curl -sSL https://www.apache.org/licenses/LICENSE-2.0.txt | sha256sum` 得到 `cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30`（与设计一致）；`https://opensource.org/license/mit` 页面正文含三段原文（弯引号形态一致），与设计一致。
- 四份模板生成产物与设计原文（代入同一组示例变量）逐字节比较：MIT 的 `LICENSE` / `CONTRIBUTING.md` / `README.md` / `RELEASING.md` 与 Apache-2.0 的 `LICENSE` / `README.md` 全部相等。

## 3. 自验

### 3.1 门禁测试

| 命令 | 结果 |
|------|------|
| `cd engine/gui && npm test` | `# tests 101 / # pass 101 / # fail 0`（基线 64 + 新增 BT-OS 37；收尾后连续复跑 3 次一致） |
| `cd engine/cli && node --test` | `# tests 102 / # pass 102 / # fail 0` |

说明：门禁首轮 BT-OS-32 报 `fetch failed`，根因是 `listen(0)` 随机分到 TCP 端口 4045，Node 的 `fetch`（undici）按 WHATWG 禁用端口表直接抛 `bad port`（已用 120 次循环压测复现并拿到 cause）；修复为 `withServer` 检测到禁用端口就换端口重试。修后 `cd engine/gui && npm test` 连续复跑 3 次均 101/101 通过，`cd engine/cli && node --test` 102/102 通过。另：联调期间系统临时目录曾堆积 160+ 份测试复制的 `node.exe`（BT-OS-20），已给 `opensource.test.js` 加 `after()` 清理临时目录并清掉旧副本。

### 3.2 后端反向验证（按 D-OS-28 清单，临时改代码后已还原，文件 SHA-256 比对一致）

用临时脚本逐个施加变异并跑 `node --test test/opensource.test.js`（「总览行删现有字段」跑全量 `node --test`）：

| 变异 | 实际失败用例 |
|------|-------------|
| 识别函数恒返回无信号 | BT-OS-01、02、04、06、07（BOM 正向断言）、11、12、13、15（09 等手动分支仍绿） |
| 闭源词表缩回只有 `UNLICENSED` | BT-OS-24、25、26、27、28（各含带文件/不带两组，共 5 条用例红） |
| 去掉解析前 BOM 剥离 | BT-OS-07 |
| 去掉 `scaffoldOpenSource` 已有文件守卫 | BT-OS-21 |
| 校验先于落盘（模拟：校验前先建目标目录） | BT-OS-18（目标目录被创建断言红） |
| 总览跳过手动标注分支 | BT-OS-12 |
| 总览行删掉现有字段 `doctor` | BT-OS-12 + 既有 `gui.test.js` 全链路与总览新鲜度用例 |
| MIT 权限段删一个词 | BT-OS-15（第 5 行分段指纹）、BT-OS-35（整文件 SHA-256） |
| 文档树退回旧行为（仓根文档并回引擎手册节） | BT-OS-29、31、34（BT-OS-30、32、33 仍绿） |

## 4. 没做到的事与偏离说明

- **BT-OS-29~33 的落点**：设计 D-OS-26 写「写进既有 `docs.test.js`」，本轮任务指令与文件归属要求「写进 `engine/gui/test/` 下的新增测试文件，既有测试文件尽量一字不改」，因此 37 条 BT-OS 测试全部放进新文件 `engine/gui/test/opensource.test.js`；`docs.test.js` 未改且既有断言全部通过。
- **BT-OS-08 的「无权限」分支**：Windows 上 `chmod` 不能构造不可读目录，测试覆盖了「根目录不存在」「根路径是文件（`readdirSync` 抛错）」以及仅在 POSIX 平台执行的 `chmod 000` 分支；Windows 上无权限目录未实测。
- **反向验证「识别函数恒返回无信号」红行比设计预测多**：BT-OS-11、12、13 也断言了自动识别结果（老登记表按自动识别、总览正常行来源 `license-file`、识别端点），因此一并变红；BT-OS-07 的 BOM 正向断言变红与复核 F-1 结论一致。
- **校验先于落盘的变异方式**：未真正移动调用顺序，而是在校验前插入 `fs.mkdirSync(target, { recursive: true })` 模拟「落盘发生在校验前」，确认 BT-OS-18 的目标目录断言会红。
- **未跑项**：`npm run build`、Vue 走查 `verify-vue.mjs`、WinUI 构建与冒烟不在后端实施段范围，未跑；无网络相关阻塞。

## 5. Gate 2 W-3 补记（2026-12-20）

- 按 `02-gate2-report.md` §4 W-3：BT-OS-30 在「仓根没有名单内文件」子用例补两条显式断言（`engine/gui/test/opensource.test.js:696-697`）：节标题列表不含「项目文档（根目录）」，且不存在 `files` 为空的节；不改产品代码。
- 实跑：`cd engine/gui && node --test test/opensource.test.js` → `# tests 37 / # pass 37 / # fail 0`；`cd engine/gui && npm test` → `# tests 101 / # pass 101 / # fail 0`。
- 同步更新本记录对 BT-OS-37 的行号引用（`:822` → `:825`）。
