# engine-gui 项目开源标记与开源架子 — Vue 客户端实施记录

> 📎 **全文级参考示例（demo）声明**：本记录里的项目名、夹具名（`F-A`~`F-F`、`demo`、`stack-a` 等）、路径、版权人与仓库地址一律是中性示例、测试夹具或占位符，不对应任何真实项目配置；不记录本机 git 用户名的真实值。

| 属性 | 值 |
|------|-----|
| 模块 | engine-gui-project-opensource（Vue 客户端实施段：第一步标记、开关、向导与双语；第二步真渲染走查与反向验证） |
| 依据 | 同目录 `00-decisions.md` v1.2（D-OS-4、D-OS-6、D-OS-8、D-OS-9、D-OS-17~21、D-OS-27、D-OS-28） |
| 日期 | 2026-12-20 |
| 改动文件 | `engine/gui/src/format.js`、`engine/gui/src/views/ListView.vue`、`engine/gui/src/views/DetailView.vue`、`engine/gui/src/views/AddView.vue`、`engine/gui/src/components/WizardSteps.vue`、`engine/gui/src/lang/zh-CN.mjs`、`engine/gui/src/lang/en.mjs`、`engine/gui/src/styles.css`、`engine/design/engine-gui-project-opensource/verify-vue.mjs`、本记录（走查截图在 `verify-shots/`，按根 `.gitignore:12-13` 不入库） |
| 未改文件 | `engine/gui/src/api.js`、`engine/gui/src/store.js`、`engine/gui/src/router.js`（`api()` 已统一解析错误短句与 JSON，总览行的 `openSource` 原样进入 `store.projects`，无需新增封装）；`engine/gui-winui/**`、`engine/gui/lib/**`、`engine/gui/server.js`、`engine/gui/test/**` 不在 Vue 归属内，本步未动 |

## 1. 第一步落地证据（文件:行）

### 1.1 双语字典（D-OS-21，ER-04）

- `engine/gui/src/lang/zh-CN.mjs:452-491` 新增 40 个键，逐字照 D-OS-21 文案表（`gui.list.*` 4 个、`gui.detail.*` 10 个、`gui.add.*` 6 个、`gui.wiz.*` 20 个）。
- `engine/gui/src/lang/en.mjs:452-491` 同键同顺序新增 40 个英文值，逐字照 D-OS-21 文案表；无 CJK 字符（`② ③ ④` 是带圈数字，不在 `i18n.test.mjs` 的 CJK 判定范围内）。
- 两语言键集严格相等、引用完备性由既有 `engine/gui/test/i18n.test.mjs:18-45` 强制，本步 `npm test` 全绿。
- 复用既有键：保存 / 取消用 `gui.common.save`、`gui.confirm.cancel`；添加表单与向导共用 `gui.add.osCheck`；向导成功提示两个分支沿用 `gui.wiz.created` / `gui.wiz.createdRefused`。

### 1.2 开源标签展示函数与列表卡 / 详情页头芯片（D-OS-4、D-OS-17）

- `engine/gui/src/format.js:31-38` 新增 `openSourceTip(os)`：`source === 'license-file'` → `gui.list.osTipFile` 代入文件名；`source === 'package-json'` → `gui.list.osTipPkg` 代入 `license` 原值；`source === 'manual'` → `gui.list.osTipManual`；其余返回空串。
- `engine/gui/src/views/ListView.vue:9` 引入 `openSourceTip`；`:122` 在技术栈芯片之后追加芯片：`v-if="p.openSource && p.openSource.isOpen"`、类 `chip plain os-chip`、`title` 取 `openSourceTip(p.openSource)`、文字 `t('gui.list.osChip')`。
- `engine/gui/src/views/DetailView.vue:7` 引入 `openSourceTip`；`:179` 在详情页头 `.chips` 的技术栈芯片之后按同一条件与文案追加 `os-chip`（行变量为 `project`）。
- 五态覆盖（D-OS-4）：自动识别开源（许可证文件 / `package.json`）与手动标开源都显示芯片，悬停说明按 `source` 区分；没信号与闭源声明不显示；手动标「不开源」盖过自动识别时后端给 `isOpen: false`，芯片同样不显示，详情页头靠钮文字「开源标注 · 手动」（`DetailView.vue:108`）与面板说明行（`:109-116`）提示覆盖生效。
- 样式复用既有 `.chip` / `.chip.plain`（`styles.css:192-200`），未加新变量、新颜色；`os-chip` 只作定位类，未加样式规则（按 D-OS-17）。

### 1.3 详情页头「开源标注」入口与三选内联面板（D-OS-4、D-OS-20）

- 脚本逻辑 `engine/gui/src/views/DetailView.vue:102-145`：
  - `:106-108` 读 `project.openSource` 求当前手动标注值 `osManual`（无标注 / 无效行为 `null`）与钮文字 `osBtnText`（有手动标注 → `gui.detail.osBtnManual`，否则 `gui.detail.osBtn`）。
  - `:109-116` 说明行 `osStateText`：手动标注 → `gui.detail.osStateManual` 代入「开源 / 不开源」；自动识别开源 → `gui.detail.osStateAutoOpen` 代入 `detail`；没信号 / 闭源声明 → `gui.detail.osStateAutoNone`。
  - `:117-123` `toggleOsEdit()` 打开面板时按当前手动值预选 `auto / open / closed`（自动识别或无手动标注选中「自动识别」）。
  - `:124-139` `saveOpenSource()`：`auto` 发 `openSource: null`、`open` 发 `true`、`closed` 发 `false`；选中值与当前生效的手动标注相同直接收起不发请求（`:127`）；成功提示 `gui.detail.osSaved`、收起并重拉总览（`:131-133`）；失败提示 `gui.detail.osFailed` 代服务端短句且面板保持展开（`:134-136`）；`osSaving` 在 `:128-138` 维护。
  - `:140-145` Esc 收起不保存（窗口级 `keydown` 监听，并挂到面板 `@keydown.esc`）；`:143` 切换项目时收起面板。
- 模板 `engine/gui/src/views/DetailView.vue:182-208`：
  - `:183-186` 页头工具钮：现有「备注」「修改路径」与条件出现的「重新激活」都加 `:disabled="osSaving"`，之后追加 `id="detail-os-btn"` 的「开源标注」钮。
  - `:198-208` 默认折叠（`v-if="osEditing"`）：`id="detail-os-edit"` 的 `.note-edit os-edit` 容器带 `role="radiogroup"`、`aria-label` 复用 `gui.detail.osBtn`；三枚 `.radio-item` 单选 `id="detail-os-auto"` / `detail-os-open` / `detail-os-closed`，同一 `name="detail-os"`；右侧 `id="detail-os-save"` / `id="detail-os-cancel"`（文案复用 `gui.common.save` / `gui.confirm.cancel`）；面板下方 `id="detail-os-state"` 的 `.muted` 说明行。
- 样式 `engine/gui/src/styles.css:812-815`：`.note-edit.os-edit` 行内对齐与换行；覆盖 `.note-edit input` 对单选输入框的文本输入样式（否则单选会被撑成 120px 文本输入框）；`.os-state` 字号 12px。

### 1.4 添加表单开源开关与按识别结果预勾（D-OS-18）

- 状态机 `engine/gui/src/views/AddView.vue:16-78`：
  - `:17-24` `addOsCheck` / `osTouched` / `osDetected`（最近识别 boolean，识别中 / 失败 / 空闲为 `null`）/ `osPhase`（`idle | debounce | detecting | done | failed`）/ `osResult` / `osError` / 递增序号 `osSeq` / 防抖计时器 `osTimer`。
  - `:25-35` 说明行 `osHint` 六态映射：检测中 → `gui.add.osDetecting`；命中许可证文件 → `gui.add.osHintFile` 代入 `detail`；命中 `package.json` → `gui.add.osHintPkg` 代入 `detail`；没信号 → `gui.add.osHintNone`；失败 → `gui.add.osHintFailed` 代入错误短句；空闲 / 防抖等待 → 空串（不渲染）。
  - `:41-60` `detectOs()`：`GET /api/projects/detect-open-source?root=` + `encodeURIComponent(root)`（`:45`）；返回时先校验序号丢弃过期响应（`:46`），成功写 `osResult` / `osDetected`，只有 `osTouched` 为假才用 `isOpen` 覆盖复选框（`:50`）；失败时 `osDetected = null`，未触碰过才取消勾选（`:57`），短句写入 `osError`（`:56`）。
  - `:62-77` `watch(addRoot)`：清计时器、`++osSeq` 作废在途响应、清空 `osTouched` / 结果 / 错误与说明行（置为 `debounce` 时 `osHint` 为空）；路径空 → 取消勾选并回 `idle`（`:70-74`）；非空 → 400 毫秒防抖后发请求（`:75-76`）。
  - `:78` 卸载时清计时器并使序号失效。
- 提交 `engine/gui/src/views/AddView.vue:89-114`：`:93-95` 组请求体，只有 `addOsCheck !== (osDetected ?? false)` 时才带 `openSource: 复选框状态`（不碰开关 = 不发字段 = 一直按自动识别；勾上又取消回原样 = 等于没改）；成功后清空路径、备注与识别状态（`:98-107`）。
- 模板 `engine/gui/src/views/AddView.vue:169-172`：备注之后 `.add-os-field`，复选框 `id="add-os-check"` 用 `.check-item`，`@change="osTouched = true"`；说明行 `id="add-os-hint"` 用 `.muted`，空串时不渲染。
- 样式 `engine/gui/src/styles.css:808-809`：`.add-os-field` 纵向排列、说明行 12px。

### 1.5 孵化向导开源开关、许可证步与提交（D-OS-8、D-OS-9、D-OS-19）

- 脚本 `engine/gui/src/components/WizardSteps.vue:27-79`：
  - `:28-32` 默认值：`openSource = false`、`license = 'MIT'`、`copyrightHolder = ''`、`tagline = ''`、`gitUserName = null`。
  - `:34-41` 步骤 id 列表与当前位置：`steps` 关时 `['basic','stacks','preview']`、开时 `['basic','license','stacks','preview']`；`step` 从 1 起，开关只在第 1 步可见；`stepLabels` 计算属性里以字面量 `t('…')` 调用取开 / 关两套标签（满足引用完备性扫描）。
  - `:46-52` 版权人校验：`holderTrimmed` 去首尾空白；`holderOk` 要求非空、去空白后不超过 200 字、不含换行 / 控制字符；`gitNameMissing` 只在 `gitUserName` 为空且输入框为空（去空白）时为真；`nextDisabled` 覆盖第 1 步不合法与许可证步版权人不合法两种情况。
  - `:54-64` `firstLine()` 取想法描述第一行并截到 120 字；`goNext()` 进入许可证步时若一句话简介为空则回填（随后 `step += 1`）。
  - `:66-79` 挂载时取 `GET /api/engine/catalog`：保留 `stacks`，读取顶层 `gitUserName` 作为版权人默认值（`:71-75`，取不到为空、不覆盖用户已输入的值）。
- 提交 `engine/gui/src/components/WizardSteps.vue:141-172`：`:146-153` 现有六字段；`:154-159` 开关打开时追加 `openSource: true`、`license`、`copyrightHolder`（trim）、`tagline`（trim）；`:162-165` 成功提示两个分支（`gui.wiz.createdRefused` / `gui.wiz.created`）后都接 `gui.wiz.createdOs`，开关未勾不接；服务端 400 短句仍走页内 `err` 条停在当前步（`:167-168`）。
- 模板 `engine/gui/src/components/WizardSteps.vue:175-277`：
  - `:177-178` 步骤条按 `stepLabels` 动态渲染并标当前及之前步骤。
  - `:218-221` 第 1 步注册备注之后的开源开关 `id="wiz-os-check"`（默认不勾）与说明行 `id="wiz-os-hint"`（`gui.wiz.osHint`）。
  - `:225-243` 许可证步面板 `id="wiz-license-panel"`：许可证单选 `id="wiz-license-mit"` / `wiz-license-apache`（`name="wiz-license"`，值 `MIT` / `Apache-2.0`，各带一行 `.muted` 说明）；版权人输入 `id="wiz-copyright"`（`maxlength="200"`，标签 / 说明 / 占位符取 `gui.wiz.holder*`）；灰色缺省提示 `id="wiz-copyright-missing"`（`gitNameMissing`）；红字校验 `id="wiz-copyright-err"`（`!holderOk`，文案 `gui.wiz.holderRequired`）；一句话简介 `id="wiz-tagline"`（`maxlength="120"`，标签 / 说明 / 占位符取 `gui.wiz.tagline*`）。
  - `:263-266` 预览步在现有五行之后、开关打开时追加两行 `.rp-kv-row`：`id="wiz-os-files"`（`gui.wiz.osFiles` / `gui.wiz.osFilesValue`）与 `id="wiz-os-row"`（`gui.wiz.osRow` / `gui.wiz.osRowValue` 代入所选许可证与 `holderTrimmed`）。
  - `:271-276` 页脚：「上一步」回退；「下一步」按 `nextDisabled || creating` 禁用并走 `goNext()`；预览步确认钮沿用原有 `creating || !step1Ok` 条件。
- 样式 `engine/gui/src/styles.css:808-811`：`.wiz-os-block` 纵向排列、`.wiz-hint` 12px、`.wiz-license-desc` 缩进对齐单选文字。

### 1.6 新控件 id 对照（D-OS-21 id 表）

| 位置 | id / 类 | 落点 |
|------|---------|------|
| 列表卡与详情页头开源芯片 | 类 `os-chip` | `ListView.vue:122`、`DetailView.vue:179` |
| 添加页复选框 / 说明行 | `add-os-check` / `add-os-hint` | `AddView.vue:170-171` |
| 详情页头开源标注钮 / 面板 | `detail-os-btn` / `detail-os-edit` | `DetailView.vue:186`、`:199` |
| 详情页头三个单选 | `detail-os-auto` / `detail-os-open` / `detail-os-closed`（`name="detail-os"`） | `DetailView.vue:200-202` |
| 详情页头状态行 / 保存 / 取消 | `detail-os-state` / `detail-os-save` / `detail-os-cancel` | `DetailView.vue:207`、`:204-205` |
| 向导第 1 步开关 / 说明行 | `wiz-os-check` / `wiz-os-hint` | `WizardSteps.vue:219-220` |
| 向导许可证步面板 | `wiz-license-panel` | `WizardSteps.vue:225` |
| 向导许可证单选 | `wiz-license-mit` / `wiz-license-apache` | `WizardSteps.vue:229`、`:231` |
| 向导版权人输入 / 缺省提示 / 校验红字 | `wiz-copyright` / `wiz-copyright-missing` / `wiz-copyright-err` | `WizardSteps.vue:236`、`:238-239` |
| 向导一句话简介 | `wiz-tagline` | `WizardSteps.vue:241` |
| 向导预览新增两行 | `wiz-os-files` / `wiz-os-row` | `WizardSteps.vue:264-265` |

## 2. 第一步自验（门禁）

| 命令 | 结果 |
|------|------|
| `cd engine/gui && npm test` | `# tests 101 / # pass 101 / # fail 0`（最终代码状态实跑；本步编辑过程中共实跑 3 次，均 101 通过 0 失败，含 `i18n.test.mjs` 的键集相等、en 无 CJK、`t('key')` 引用完备性检查与既有后端 101 条） |
| `cd engine/gui && npm run build` | 通过（最终一次输出 `✓ built in 1.56s`，前两次输出 `✓ built in 1.81s` / `✓ built in 1.55s`，产物写入 `engine/gui/www-dist`；本步共实跑 3 次均通过） |
| 一次性 Node 脚本（只读）核对 D-OS-21 文案表 | 从 `00-decisions.md` 的 40 行文案表逐行对比导入的两份字典：`rows matched in design table: 40 mismatches: 0`；`zh keys 488 en keys 488` |

说明：构建命令确实重写了 `engine/gui/www-dist`（任务说明已确认用户实例未运行、允许构建）；未占用 47730 端口，未启动任何客户端/服务进程。

## 3. 第二步：Vue 真渲染走查（D-OS-27）

### 3.1 脚本落地（`engine/design/engine-gui-project-opensource/verify-vue.mjs`，单文件）

- 只依赖 Node 内建模块 + 系统无头 Edge，零新依赖、未改 `package.json` / `package-lock.json`：导入 `node:fs` / `node:path` / `node:os` / `node:url` / `node:child_process` / `node:util` 与两语言字典（`verify-vue.mjs:1-15`）；`HERE` / `REPO_ROOT` 由 `import.meta.url` 上溯三级（`:17-20`），任意工作目录可跑。
- 隔离临时环境与前置检查（硬要求 2、3、4）：`fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-os-verify-'))` 下设 `home/`、`fixtures/`、`edge-profile/`（`:626-631`）；启动前预写 `home/.ai-project-engine/settings.json` 为 `{"onboarded":true,"lang":"zh-CN"}`（`:633`）；前置检查 `engine/gui/www-dist/index.html` 存在，不存在提示 `先 cd engine/gui && npm run build` 并 exit 1（`:618-621`）。
- 临时实例与端口（硬要求 3）：子进程 `node engine/gui/server.js --port 0`，`USERPROFILE` / `HOME` 指向隔离 `home`（`:636-641`）；按子进程 PID 查 `netstat -ano -p TCP` 的 `LISTENING` 行取真实端口，15 秒查不到记 `[FAIL]` 并收尾（`:111-124`、`:643-656`）；端口撞 47730 直接失败且不继续（`:657-660`），全程不连 47730。
- 夹具（`:582-615`、`:664-675`）：全部经 `POST /api/projects/wizard` 孵化到 `fixtures/` 再直接写盘补信号；F-A `osv-open-a`（根目录写占位内容 `LICENSE`）、F-B `osv-pkg-b`（写 `package.json` `{"license":"Apache-2.0"}`）、F-C `osv-none-c` 保持登记；F-D `osv-add-d`（写 `LICENSE`）、F-E `osv-add-e` 孵化后 `DELETE /api/projects/:id` 摘登记、目录保留；F-F `osv-ui-f` 在 OSV-22 经界面向导建出（MIT、占位符版权人 `Example Holder`）；OSV-23 回归项目 `osv-plain-g`。
- 无头 Edge 与 DevTools 协议（硬要求 1、5）：参数 `--headless=new --user-data-dir=<tmp>/edge-profile --remote-debugging-port=0 --window-size=1440,900 --no-first-run --no-default-browser-check --disable-extensions --disable-sync --disable-component-update --disable-background-networking about:blank`（`:678-690`）；从 `<user-data-dir>/DevToolsActivePort` 第一行读调试端口，15 秒超时报错（`:692-702`）；`/json/list` 里按 URL 选 `type === 'page'` 且 `about:blank` 或实例地址开头的目标，不取「第一个 page」（`:704-717`）；CDP 每条命令 15 秒超时（`:228`），导航后校验 `location.href` 以实例地址开头（`:518-521`、`:741-744`）；全局看门狗 120 秒无输出按 PID 收尾并 exit 1（`:51-57`）。
- Fetch 改写（D-OS-27「响应改写的写法」）：`Fetch.enable` 响应阶段拦 `*/api/projects/detect-open-source*`、请求阶段拦 `*/api/projects/*`（`:728-733`）；`handleFetchPaused` 支持拖住识别请求（后以 `Fetch.continueResponse` 放行）、用 `Fetch.fulfillRequest` 回 500/400 与 `{"ok":false,"error":"<短句>"}`（不用 `failRequest`），处理器整体 try/catch，异常也放行并记 `[FAIL]` 防止页面请求挂起（`:260-308`）。OSV-09 的 PATCH 失败在请求阶段回 400，不改动服务端状态。
- 期望值不硬编码（硬要求 7）：UI 文案从 `engine/gui/src/lang/zh-CN.mjs` / `en.mjs` 导入后经 `tIn(lang, key, params)` 插值（`:14-15`、`:35-40`）；数据期望从同一端点回读 / 落盘文件 / `projects.json` 自算（`overviewRow` `:605-609`、`registryEntries` `:612-615`、OSV-27 回读 docs `:1202-1203`）。
- 隐私（硬要求 8、9）：OSV-19 只在页面里比较输入框值与 `GET /api/engine/catalog` 的 `gitUserName`，成功/失败输出只写「相等 / 不相等」，不回显文本（`:1001-1016`）；断言完先把 `#wiz-copyright` 换成占位符 `Example Holder` 再截图（`:1028-1031`）；其余截图不含本机 git 用户名。本机 `gitUserName` 为 `null` 时脚本另行断言 `#wiz-copyright-missing` 显示 `gui.wiz.gitNameMissing`（`:1021-1025`）；本次实跑走的是 null 分支（相等比较为 `'' === ''`）。
- 截图与收尾（硬要求 9）：`shot()` 写 `engine/design/engine-gui-project-opensource/verify-shots/OSV-xx-<slug>.png`（`:549-562`）；27 个场景各至少一张，脚本末尾自检每行截图在档且非空（`:1219-1227`）；根 `.gitignore:12-13` 忽略该目录（`git check-ignore -v` 实测命中）。收尾先对 Edge 发 `Browser.close`，5 秒没退再 `kill()` 该子进程句柄，再 `kill()` 临时实例；两个进程都退出后才删临时目录，删不掉隔 300ms 重试最多 10 次（`:125-153`）；只按记下的子进程句柄结束，不按进程名结束任何进程。

### 3.2 断言清单落点（OSV-01…OSV-27）

| 行 | 脚本行 | 覆盖要点 |
|----|--------|---------|
| OSV-01 | `verify-vue.mjs:737-748` | 端口 ≠ 47730、`settings.ok` 为真、URL 以实例地址开头、`document.title` 以 `gui.app.title` 开头、列表就绪 |
| OSV-02 | `:750-761` | F-A 卡片 `.os-chip` 文字/类/title（许可证文件 `LICENSE`）；F-C 无芯片 |
| OSV-03 | `:763-769` | F-B `.os-chip` title = `osTipPkg` 代入 `Apache-2.0` |
| OSV-04 | `:771-780` | 详情页头 `.project-head .os-chip` 与列表卡一致 |
| OSV-05 | `:782-793` | 打开 `#detail-os-btn`：面板、`role=radiogroup`、三单选、预选自动识别、状态行、保存/取消文案 |
| OSV-06 | `:795-811` | 选不开源保存：提示、面板收起、芯片消失、钮文字手动、总览 `isOpen:false/source:manual`、`projects.json` 含 `openSource:false` |
| OSV-07 | `:813-831` | 预选不开源 → 改自动识别保存：芯片回来、钮文字、总览 `license-file`、`projects.json` 不再有 `openSource` |
| OSV-08 | `:833-846` | 改单选后取消：面板收起、总览与登记表不变 |
| OSV-09 | `:848-868` | PATCH 被 Fetch 改写 400：`osFailed` 提示、面板保持展开、按钮恢复、服务端状态未动 |
| OSV-10 | `:870-879` | 添加表单填 F-D：预勾 + `osHintFile` 代入 `LICENSE` |
| OSV-11 | `:881-888` | 填 F-E：未勾 + `osHintNone` |
| OSV-12 | `:890-904` | 拖住识别请求：`osHintDetecting`、未勾；`Fetch.continueResponse` 放行后回 OSV-10 终态 |
| OSV-13 | `:906-917` | 识别请求被改写 500：未勾 + `osHintFailed` 代入短句 |
| OSV-14 | `:919-934` | 确认 F-D 未登记 → 不改预勾提交：回列表、卡片芯片、登记条目无 `openSource` |
| OSV-15 | `:936-955` | DELETE F-D 登记 → 同路径仍预勾 → 取消预勾提交：条目 `openSource:false`、卡片无芯片 |
| OSV-16 | `:957-974` | F-E 手动勾选提交：条目 `openSource:true`、芯片 title = `osTipManual` |
| OSV-17 | `:976-984` | 向导第 1 步：`#wiz-os-check` 未勾、`#wiz-os-hint` = `osHint`、三段步骤条 |
| OSV-18 | `:986-999` | 勾上开关变四段标签；截图后点下一步进入 `#wiz-license-panel`（截图在进入许可证步前拍） |
| OSV-19 | `:1001-1033` | MIT 选中、许可证文案/长度、版权人初值与 `gitUserName` 相等/不相等（只输出相等/不相等）、null 时缺省提示、简介为空或首行；先换占位符再截图 |
| OSV-20 | `:1035-1047` | 清空版权人：`holderRequired` 红字 + 下一步禁用；填回占位符恢复 |
| OSV-21 | `:1049-1058` | 选栈步与预览步：`#wiz-os-files` / `#wiz-os-row` 两行标签与值 |
| OSV-22 | `:1060-1088` | 确认创建 F-F：四文件落盘、无 `.gitignore`、`LICENSE` 版权行含占位符、登记无 `openSource`、详情页头芯片、提示含 `createdOs` |
| OSV-23 | `:1090-1116` | 不勾开关走完向导：预览无开源两行、四文件均无、提示不带 `createdOs` |
| OSV-24 | `:1118-1143` | PUT `lang:"en"` 重载：卡片芯片 en 值、面板三单选与状态行 en 值且无中文、钮/aria-label en；验完切回中文并重载 |
| OSV-25 | `:1145-1165` | 改名移走 F-B 目录 + 刷新：卡片只有「不可读」芯片、无 `.os-chip`、无页面异常；还原后芯片恢复 |
| OSV-26 | `:1167-1183` | F-E 已登记：填同一路径（无信号、未勾=没改）提交 → 条目 `openSource` 仍为 `true` |
| OSV-27 | `:1185-1217` | 文档树：首 `.tree-head` = 回读 `sections[0].title`；首节四项恰为 `README.md / CLAUDE.md / CONTRIBUTING.md / RELEASING.md`；其余节不含 `README.md`（F-F 缺失时用接口建兜底夹具，便于前端未改态独立验证） |

### 3.3 实跑结果

| 命令 | 结果 |
|------|------|
| `node engine/design/engine-gui-project-opensource/verify-vue.mjs` | exit 0；`verify-vue 完成：141 条 [ok]，0 条 [FAIL]`（还原后最终连续复跑 3 次均一致；每次约 13 秒） |
| `cd engine/gui && npm test`（还原后最终复跑） | `# tests 101 / # pass 101 / # fail 0` |
| `cd engine/gui && npm run build`（还原后最终复跑） | 通过（`✓ built in 1.62s`，产物写入 `engine/gui/www-dist`） |
| 截图留档 | `engine/design/engine-gui-project-opensource/verify-shots/` 共 27 张非空 PNG（`OSV-01-list-ready.png` … `OSV-27-docs-tree.png`，每行至少一张、文件名带行号）；`git check-ignore -v` 命中 `.gitignore:13`，不入库；`OSV-19-license-step.png` 拍于版权人换成 `Example Holder` 之后 |

说明：初版走查首次实跑红 3 条——OSV-12 把本地计数 `detectPausedCount` 写进页面表达式导致 `ReferenceError`、OSV-23 把上一场景残留的 `createdOs` 提示算进新提示判定、OSV-12 截图缺失；已改为 Node 侧 `waitLocal` 等请求暂停事件、OSV-23 只匹配本项目根基的提示后全绿。临时目录与进程收尾后无残留（脚本收尾按 PID；实跑后系统临时目录无 `engine-gui-os-verify-*` 残留）。

## 4. 第二步：反向验证（D-OS-28）

### 4.1 设计清单对应关系

| 设计清单项 | 本步做法与证据 |
|------------|----------------|
| Vue 走查 | RV-1（见下）：临时把 6 个 Vue UI 文件恢复为 `HEAD` 版本、保留新字典，`npm run build` 后跑走查 → exit 1，`verify-vue 完成：15 条 [ok]，59 条 [FAIL]`，红行恰为 OSV-02…OSV-26（OSV-01 与 OSV-27 绿，符合 D-OS-26「OSV-27 不参与前端未改必红」）；还原 6 文件 SHA-256 一致并重建后复绿 141/0 exit 0 |
| 手动优先 | 后端变异点（总览跳过手动分支）属后端文件，已在 `10-impl-backend.md` §3.2 实跑（BT-OS-12 的手动断言红）；本步不改 `server.js`，用 Vue 侧变异 M2（详情页忽略手动标注钮文字与面板预选）验证 OSV-06 / OSV-07 恰好红，再还原复绿 |
| 识别函数、闭源词表、去 BOM、不覆盖、校验先落盘、只增不改、许可证指纹、文档树新节 | 变异点都在 `engine/gui/lib/**` 与 `server.js`，由后端实施段在 `10-impl-backend.md` §3.2 逐条「弄坏→红→改回→复绿」并已记录实测红行（BT-OS-01/02/04/06/07/11/12/13/15、BT-OS-24~28、BT-OS-07、BT-OS-21、BT-OS-18、BT-OS-12、`gui.test.js`、BT-OS-15/35、BT-OS-29/31/34）；本步未越界改后端文件。Vue 侧 OSV-27 在 RV-1「前端未改」态下绿（文档树不依赖 Vue 改动），OSV-06/07 在 M2 变异下红、绿态下验过 |
| 串表对账、WinUI 冒烟 | 属 WinUI 实施段（`engine/gui-winui/**` 不在本步归属，未动）；本步未在 WinUI 串表上做变异，也未跑 WinUI 冒烟 |

### 4.2 Vue 侧反向变异明细（弄坏 → 目标行红 → 改回 → 复绿）

所有变异先用内存备份金样本（8 个 Vue 源码文件），变异代码原样写入后 `npm run build`；跑走查记录红行；随后按金样本写回并逐文件 SHA-256 比对一致，重建并以同一命令复绿（每次均为 `verify-vue 完成：141 条 [ok]，0 条 [FAIL]`，exit 0）。

| 编号 | 变异（文件） | 实际红行（exit 1） | 改回后 |
|------|--------------|-------------------|--------|
| RV-1 | 6 个 UI 文件换回 `HEAD`（`format.js`、`ListView.vue`、`DetailView.vue`、`AddView.vue`、`WizardSteps.vue`、`styles.css`），保留新字典 | OSV-02…OSV-26 全部红（`15 条 [ok]，59 条 [FAIL]`）；OSV-01、OSV-27 绿 | 6 文件还原 + 重建 → 141/0 exit 0 |
| M2 | `DetailView.vue`：`osBtnText` 恒返回 `gui.detail.osBtn`；`toggleOsEdit` 预选恒 `auto` | OSV-06、OSV-07 | 141/0 |
| M3 | `DetailView.vue`：`saveOpenSource` 的 catch 里加 `osEditing.value = false`（保存失败也收起面板） | OSV-09 | 141/0 |
| M4 | `AddView.vue`：提交请求体恒带 `openSource: addOsCheck.value`（不再比较 `osDetected`） | OSV-14、OSV-26 | 141/0 |
| M5 | `WizardSteps.vue`：开源开启时 `stepLabels` 仍用三步旧标签 | OSV-18 | 141/0 |
| M6 | `WizardSteps.vue`：`nextDisabled` 去掉许可证步 `!holderOk` 条件 | OSV-20 | 141/0 |
| M7 | `WizardSteps.vue`：`setMsg(base)` 去掉 `gui.wiz.createdOs` 后缀 | OSV-22（首次复跑曾连带 OSV-23 提示等待超时一次，独立复跑只红 OSV-22，见 §5） | 141/0 |
| M8 | `format.js`：`package-json` 的 `openSourceTip` 误返回 `gui.list.osTipManual` | OSV-03、OSV-25 | 141/0 |
| M10 | `WizardSteps.vue`：`license` 默认值改 `Apache-2.0` | OSV-19、OSV-21、OSV-22 | 141/0 |
| M11 | `AddView.vue`：识别命中时预勾恒 `false`（不覆盖复选框） | OSV-10、OSV-12、OSV-14、OSV-15 | 141/0 |

最终还原校验（`sha256sum` 与变异前一致）：`format.js 319be726a37926e436aa4da250feaeab24e4e767b7ed5333567c709d25505dbd`、`ListView.vue bae8c06f560390270548ab87da35cb3b046716923f4f0d8b058e10c0c801adc0`、`DetailView.vue b5de5c09757e6c298d8293489f3ec27eabfc19d20be679221ea44b105d59347c`、`AddView.vue 099aff948881d9217bc1432a6dee9c974b26ffb6190876d953dcc3f818bce55c`、`WizardSteps.vue 36a427b6448f4f18c3d0f79b2f233ad2271b55caf5d2ac7bc90ba8f87d904fe9`、`styles.css ebf01284ea1b4f27bfe00e90c60b14a713a143d41f842a0f55a1ab471d9024fa`、`zh-CN.mjs 6a46f551c4b9466e512ca3ff69e993628ebf4fcff30817a092682bea9cf02803`、`en.mjs 213527c0d107ec7156e425d1db10213db3a9b86da3df091448d0b40a5d66ba0a`。

## 5. 没做到的事与如实登记

- 设计 D-OS-28 反向验证清单里涉及后端文件（`server.js` 的总览手动分支、`lib/docs.js` 的文档树回退等）与 WinUI 串表 / 冒烟的行，本步按文件归属未重复改动：后端 9 条记录见 `10-impl-backend.md` §3.2，WinUI 两行归 WinUI 实施段；本步在 Vue 归属内补了 RV-1 与 8 条 Vue 侧变异（M2~M11，§4.2），覆盖全部前端走查行与 Vue 侧关键断言。若要求从 Vue 走查再跑一遍改后端文件的变异，本步未做。
- 设计写「Vue 走查脚本先于 Vue 实现编写，在『后端已合、前端未改』时跑一次」——实际实施次序是第一段先完成 Vue 实现、第二步才写走查脚本；本步以「临时用只读 `git show HEAD:<file>` 恢复 6 个 Vue UI 文件为旧版、保留新字典」模拟前端未改态跑红（RV-1），再按备份还原复绿。全程无 `git commit / push / stash / checkout / reset` 等写 git 状态操作。
- 走查的 OSV-22 / OSV-23 用零技术栈孵化，只覆盖 `gui.wiz.created` + `gui.wiz.skeletonOnly`（带 / 不带 `createdOs`）分支；`gui.wiz.createdRefused` 与 `gui.wiz.andActivated` 分支未被走查触发（属既有向导实现，后端用例有覆盖）。
- 本机隔离家目录下 `git config --get user.name` 返回 `null`，OSV-19 实跑走的是 `#wiz-copyright-missing` 缺省提示分支（相等比较为 `'' === ''`，输出「相等」）；非 null 的版权人值分支在脚本里用同一等式比较且不回显值，但本机这次未实际走到。
- M7 反向变异第一次复跑时，除目标 OSV-22 外 OSV-23 出现过一次「不勾开关创建成功提示」等待超时；同一变异独立复跑只红 OSV-22，随后还原复绿及多轮绿态（含最终 3 次连续复跑）均未复现，如实登记为测试机瞬时抖动。
- `verify-shots/` 27 张截图不入库（`.gitignore` 已忽略）；走查只依赖本机 `C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe` 与 Node v22.22.3 自带全局 `fetch` / `WebSocket`，未新增依赖。
