# engine-gui 项目添加流重设计（FAB + 独立添加页） — 00 决策记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-12 |
| 形态 | 短决策文档（单特性增量轮，冷启动，会话编排轨） |
| 输入源 | 用户需求原文 + 项目列表页截图（顶部常驻工具条）+ D0 三项当面确认（FAB 直达添加页 / 向导内嵌不弹窗 / 细则授权） |
| 决策人 | 引擎维护者（D0 已定案，细节授权自行斟酌、本文档记录） |

## 1. 需求与现状（D0 澄清摘要）

**用户原话**：

> 「调整客户端项目里面添加项目、新建项目的交互，是否可以更改为右下方添加一个+号（类似material UI那种），然后添加项目这些元素放在单独的一页上，添加完再回到项目这个里面呢？这个的话还得需要调整下项目页面本身了」

附截图：项目列表页顶部常驻工具条（项目文件夹路径 input + 备注 input + 添加项目钮 + 新建项目钮 + 刷新总览钮）。

**逐句解析**：

| 原话片段 | 指向 |
|---------|------|
| "右下方添加一个+号（类似 material UI 那种）" | Material 风格 FAB（Floating Action Button）：固定视口右下、圆形、品牌底白 + 号 |
| "添加项目这些元素放在单独的一页上" | 独立「添加项目」页（路由 `#/add`），收纳手动添加与新建向导两路入口 |
| "添加完再回到项目这个里面" | 手动添加成功 → 回列表 + toast（向导创建成功沿现状跳新项目详情页，D0 细则确认） |
| "还得需要调整下项目页面本身了" | 列表页随工具条移除做减法：空态文案改引导、刷新总览迁顶右安静小钮 |

**现状与匹配**：`App.vue` `<header v-if="route.view === 'list'">` 含 #add-form（addRoot/addNote/pickDirectory 走 native.js Tauri 目录对话框）+ .toolbar 刷新总览；WizardModal 由 App.vue wizardOpen 打开、onWizardCreated 跳 `#/project/:id`；router.js 已有 `#/`、`#/project/:id`、`#/settings`、`#/stacks`、`#/stacks/:name`。纯前端增量：`POST /api/projects`、`POST /api/projects/wizard`、`GET /api/engine/catalog`、settings 等契约零变更；0.5.0 真客户端化视口固定布局（body overflow hidden → #app flex 链 → main 滚动）不得破坏。

## 2. 决策

### D-AF-1 路由与导航联动

- router.js 新增 `#/add` → `route.view='add'`（解析链追加一条，未知 hash 兜底 list 不动）。
- app-nav「项目」tab 激活条件由 `list|project` 扩为 `list|project|add`——添加页归属项目域，导航态不丢（D0 确认）。
- 窗口标题联动（syncTitle）：`route.view === 'add'` → `添加项目 — engine 工作台`。

### D-AF-2 列表页 FAB（唯一添加入口）

- App.vue 列表视图内渲染 `#add-fab`（`v-if="route.view === 'list'"`）：`position: fixed; right: 28px; bottom: 28px`，56px 圆形、无边框、`linear-gradient(135deg, #3b6fd4, #7c5cd6)` 品牌渐变底（与 nav-logo 品牌砖同源）+ 白色 + 号 SVG；点击 → `location.hash = '#/add'`。
- fixed 相对视口：#app flex 链无 transform/filter 祖先，不产生包含块漂移，main 滚动不影响 FAB 常驻；z-index 40（低于 modal-mask 50 / confirm 60 / toast 90，弹层来时 FAB 沉底）。
- 可达性：`aria-label="添加项目"` + `title`；focus-visible 白色焦点环（全局 accent 环在渐变底上对比不足，钮级覆盖）；`@media (prefers-reduced-motion: reduce)` 禁用 hover 抬升/缩放过渡。
- 只在列表视图出现（添加页本身、详情/设置/栈视图不渲染）——FAB 语义=「往这个列表加东西」。

### D-AF-3 列表页头部清理（页面本身的调整）

- App.vue `<header>` 整块移除（#add-form + .toolbar 全部下岗）；对应死样式 `header {}`、`#add-form *`、`.toolbar {}` 一并移除（08 返工③死样式清零先例）；`.root-input-wrap`/`.icon-btn`/`input::placeholder` 为活规则（添加页/向导/设置页共用）保留。
- 「刷新总览」不删——迁 app-nav 右端安静小钮（D0 确认「留列表页」）：`v-if="route.view === 'list'"`，ghost mini 形态 + 刷新线性图标，`margin-left:auto` 推右、badge 存在时以相邻选择器 `margin-left: 8px` 贴其右侧（零改动既有 .nav-badge 规则，badge 缺席时小钮仍贴右缘）。行为沿旧：`refreshOverview()` 失败 toast。

### D-AF-4 添加页（views/AddView.vue，两区卡片）

- 结构：返回链接（沿 detail-top/back-link 范式，`← 项目列表`）+ 页标题「添加项目」+ 双卡 grid（左 `minmax(300px,400px)` 手动区、右弹性向导区；`@media (max-width: 900px)` 折叠单列）。`main` 滚动链不变。
- **区一「手动添加已有项目」**：路径 input + 目录对话框 icon-btn（native.js pickDirectory，浏览器模式粘贴提示沿旧）+ 备注 input + 「添加项目」primary 钮；`POST /api/projects {root, note}` 契约零变更。成功 → toast「已添加」→ `refreshOverview()` → 回 `#/`（D0 确认）；失败 → toast 报错留在本页。
- **区二「从想法新建」**：内嵌 WizardSteps（见 D-AF-5），描述 → 导入文件 → 名称/位置 → 选栈 → 预览 → 创建；成功 → toast（WizardSteps 既有文案）→ 跳 `#/project/:id`（D0 确认维持现状）；激活被门禁拒（半成）同样进详情页——语义沿旧。
- 无 FAB、无列表元素；空手动表单提交拦截沿旧（「请输入项目文件夹路径」）。

### D-AF-5 组件拆分：WizardSteps 抽取、WizardModal 退场

- 新建 `components/WizardSteps.vue`：WizardModal 的三步流程体原样搬运（步骤指示条 ①②③ / 步骤①基本信息+想法描述[含导入文件 ideaImport 链] / 步骤②选栈 / 步骤③预览 / E-WIZ 内联错误位 / 动作脚注），emit `created(projectId)`；`onMounted` 拉 settings.defaultParentDirEffective + engine/catalog 沿旧。零逻辑改动、纯壳置换（弹窗壳 → 页面卡内嵌）。
- `components/WizardModal.vue` **删除**：grep 实证唯 App.vue 一处调用（StackWizardModal 是栈向导独立件不涉），本 shim 化后零调用方即死代码——删除优于留壳（08 返工③死代码清零先例）。ideaImport.mjs 及其单测零改动（调用方换为 WizardSteps，纯函数接口不变）。
- 契约零变更声明：`/api/projects/wizard` 请求/响应、E-WIZ-1~8 错误码、checkProfile 锁定、E-STK 栈校验全部原样——improvements.test.js 的 wizard e2e 断言（scaffold 落盘/checkProfile 锁定）不涉前端组件，零回归面。
- `.modal-foot` 样式复用为向导脚注（border-top 分隔在卡内即动作区），`.wizard-steps/.wizard-body/.wiz-field/.idea-row` 等既有规则全不动。

### D-AF-6 空列表态引导

- ListView 空态文案：「还没有项目——粘贴项目文件夹路径添加，或点「+ 新建项目」从想法开始」→「还没有项目——点右下角的 + 号，添加已有项目或从想法新建」。

### D-AF-7 B 阶段豁免（API 零变更）

- 本轮纯前端：server.js / lib/* / registry / 端点全部不动；B1-B7 豁免，GR-03 按「零新接口 + 既有 wizard e2e 覆盖」口径闭合。零新 npm 依赖（沿用既有 Vue3/Vite/Tauri 依赖面）。

## 3. 刻意不做

- FAB 展开次级 mini-FAB 菜单（Speed-Dial）——单一直达页更简，两区已在页内并列；
- 添加页每步独立 hash 路由（#/add/step2…）——向导单页内步进沿现状，hash 深栈无收益；
- 刷新总览全局化（设置/详情页也可刷）——D0 明确「留列表页」；
- 手动添加成功后自动进详情页——D0 明确回列表 + toast；
- WizardModal 保留壳体等未来复用——死代码不留，需要时从 git 历史取回；
- docx/pdf 导入、拖拽导入——超范围（wizard-import 轮已定性后续增量）。

## 4. 验收口径

1. 列表页顶部工具条消失；右下 FAB 常驻（列表视图内），点击进 `#/add`；0.5.0 视口固定布局零破坏（main 滚动、标题栏/页脚常驻）。
2. 添加页两区可用：手动添加（目录对话框/粘贴路径 + 备注 → 添加 → 回列表 + toast）与从想法新建（想法描述 + 导入文件 → 名称/位置 → 选栈 → 预览 → 创建 → 跳新项目详情）。
3. 向导既有校验零回归：E-WIZ/E-STK 错误码、checkProfile 锁定（API 层 e2e 不涉前端重构，node --test 39/39 保持）。
4. 空列表态文案引导点 + 号；导航「项目」tab 在添加页保持激活；窗口标题 `添加项目 — engine 工作台`。
5. `vite build` 过 + 运行实例（127.0.0.1:47730）服务新构建 + Edge headless DOM 断言（#/ 无 #add-form 有 #add-fab；#/add 有 #view-add 两区、无 modal-mask）+ 截图留档。

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-11-12 | 初稿：冷启动短决策轨（会话编排模式；D0 三项已当面确认，细则授权在 D-AF-2~6 内斟酌落档） |
