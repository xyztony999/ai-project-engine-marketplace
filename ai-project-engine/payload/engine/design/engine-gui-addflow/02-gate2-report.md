# Gate 2 验证报告 — engine-gui-addflow（代码→交付门控）

**模块**：engine-gui（增量轮 engine-gui-addflow）
**扫描路径**：`engine/gui/src/`（App.vue、router.js、ListView.vue、styles.css、views/AddView.vue [新]、components/WizardSteps.vue [新]、components/WizardModal.vue [删]）
**扫描时间**：2026-11-12
**规则层**：引擎机制层（GR-01~06，`.claude/rules/engine-rules.md` §三）；无激活 profile，BE/FE 栈清单不适用（引擎自身开发模式，历轮实证口径）

## 机制规则逐项（GR-01~GR-06）

| 编号 | 规则 | 结果 | 证据 |
|------|------|------|------|
| GR-01 | 提交前执行激活层规则扫描 | PASS | 引擎层 ER-01/ER-02 扫描：新代码无 profile 专名/项目路径硬编码；零新 npm 依赖（FAB 纯 CSS+原生 SVG、路由沿自实现 hash、无路由库/组件库）；栈/业务层无激活 profile 不适用 |
| GR-02 | 代码变更必须编译通过 | PASS | `vite build` 通过（1.15s，产物 www-dist/ index-BxzuqR66.js 172.46KB gzip 61.39KB + index-CXnKr_DS.css 283.62KB）；运行实例 127.0.0.1:47730 已确认服务新构建（页面 dump 中 asset hash=BxzuqR66 实证） |
| GR-03 | 新增/修改接口必须补 E2E | N/A→补强 | API 契约零变更（D-AF-7：/api/projects、/api/projects/wizard、/api/engine/catalog 全不动）；既有 wizard e2e（improvements.test.js：E-WIZ-2/3/4 错误码、scaffold 落盘、checkProfile 锁定）+ 注册链路 e2e（gui.test.js 全链路）覆盖不变 |
| GR-04 | 测试代码必须编译通过并运行 | PASS | 本轮代码完成态首跑：`node --test` 39/39 全绿（基线 39 保持，0 fail 0 skip，1.16s）；ideaImport 注释修正后复跑遇并行会话半成品态（见下「并行会话干扰取证」），本轮域内测试 idea-import 8/8 + timefmt 5/5 + pipeline 6/6 保持全绿，6 个崩溃文件均为加载期 `i18n` 链错误、零断言失败、零与本轮相关 |
| GR-05 | 前后端契约逐一对齐 | PASS | WizardSteps 纯壳搬运：请求字段 name/title/parentDir/idea/note/stacks 与 AddView 手动区 root/note 逐字段对照 WizardModal 原实现零漂移；emit created(projectId) → `#/project/:id` 跳转沿旧 |
| GR-06 | 对齐检查在标记完成前执行并记录 | PASS | 本报告 AL 节即记录（真机 DOM 断言 + 双页截图） |

## 本轮验收口径逐项（00-decisions §4）

| # | 验收项 | 结果 | 证据 |
|---|--------|------|------|
| 1 | 列表页工具条消失、FAB 常驻、点击进 #/add、视口固定布局零破坏 | PASS | Edge headless DOM 断言（#/）：`add-form`/`<header` 0 命中，`#add-fab`/`#refresh-all`（nav-refresh）1 命中；截图 03 人工复核——标题栏/页脚常驻、main 滚动链完好、8 项目卡零回归、FAB 右下 56px 渐变圆钮白 + 号 |
| 2 | 添加页两区可用 | PASS | DOM 断言（#/add）：`#view-add`/`#add-manual`/`#add-wizard` 在档；区一（路径+目录对话框 icon+备注+添加项目钮）与区二（wizard-steps 步骤条/idea-text/导入文件钮）全部在档；`modal-mask` 0 命中（不再弹窗）；截图 04 人工复核——双卡布局、返回链接、导航「项目」tab 激活、添加页无 FAB；流程行为（手动→回列表/向导→跳详情）由 D-AF-4 绑定 + 契约 e2e 覆盖（真机目录对话框流程留用户验收，同 wizard-import 轮 B-1 口径） |
| 3 | 向导既有校验零回归 | PASS | WizardSteps 纯壳搬运零逻辑改动（NAME_RE/E-WIZ 内联错误位/checkProfile 锁定原样）；node --test 39/39 含 wizard e2e（E-WIZ-2/3/4 + scaffold + checkProfile 断言全过） |
| 4 | 空列表态引导 + 导航/标题联动 | PASS | 空态文案已换（「点右下角的 + 号…」，本机有 8 项目不触发，代码在档）；nav-tab 项目激活条件扩 `list\|project\|add`（#/add dump 实证 `class="nav-tab on">项目`）；syncTitle 增 add 分支（`添加项目 — engine 工作台`，Tauri 壳内生效，headless 非 Tauri 跳过——代码级核对） |
| 5 | build 过 + 运行实例服务新构建 + DOM 断言/截图留档 | PASS | GR-02（hash BxzuqR66 实证）+ 本表 1/2 项（dump-dom 断言先行、截图 03/04 留档补充） |

## 深链回归

`#/project/c40221b86050` dump：`view-detail`/`project-head`/`back-link` 在档，`add-fab` 未泄漏（仅列表视图渲染）——FAB 视图作用域正确。

## doccenter 检查点

不触发：本轮未变更领域划分/领域模型（纯前端交互重构，API/存储零变更），无需再生成 doc-center.json（01 §5 协议条件不满足）。

## 并行会话干扰取证（测试全量复跑 12 fail 的归因，非本轮回归）

**时间线**：本轮全部代码完成 → 首跑 39/39 全绿（此时共享层完好）→ ideaImport.mjs 两处注释修正（指向 WizardModal → WizardSteps，清悬空引用，注释级零行为）→ 重建（产物 hash 不变 BxzuqR66，注释被压缩器剥离）→ 全量复跑出现 6 个测试**文件级**崩溃。

**归因证据**（逐文件定性，2026-11-12）：

| 测试文件 | 结果 | 错误 |
|---------|------|------|
| doc-center / docs / domains / funcview / gui / improvements | 各 1 fail（加载期） | `Cannot find module '../cli/lib/i18n'`（server.js:20、lib/engine.js:2、cli/lib/core.js:15 的 require 链）及 `./lang/zh-CN`（cli/lib/i18n.js:11） |
| pipeline | 6/6 pass | — |
| idea-import / timefmt（本轮触及域） | 8/8 + 5/5 pass | — |

**根因**：并行 engine-i18n 轮（INDEX.md status=partial，进行中）正在实施 F/B 接线——`engine/cli/lib/i18n.js`（untracked 新文件）require `./lang/zh-CN` 而字典目录尚未落盘，且 `engine/gui/lib/engine.js` 的 `'../cli/lib/i18n'` 自 `lib/` 深一层解析为 `engine/gui/cli/...`（其接线中途态）。涉其 WIP 领地文件（core.js/server.js/lib/engine.js/i18n.js），本轮不触碰、不代修。**全部 12 个失败均为该链的模块加载错误，无断言失败，与本轮改动零交集**（本轮唯一共享文件变更 = ideaImport.mjs 注释，双域单测全绿佐证零行为影响）。

**建议**：engine-i18n 轮收口（lang 字典落盘 + engine.js require 路径修正）后全量复跑应恢复全绿；若届时仍有失败再行归因。

## 遗留与偏差

- B-1（沿 wizard-import 轮口径）：Tauri 壳内系统目录对话框（手动区/向导创建位置）与 toast 回列表、向导创建跳详情的真机全流程，留用户验收（headless 无法驱动原生对话框与点击链）。
- 无其他偏差。

## 判定

**PASS** — 7 PASS / 1 N-A（接口零变更的 GR-03 替代性补强）/ 0 FAIL / 0 WARN。
交付就绪；提交待用户验收后由主会话精确暂存（禁 git add -A）。
