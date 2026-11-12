# engine-gui 状态面刷新修复（操作后徽章即时跟真值） — 00 决策记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-12 |
| 形态 | 短决策文档（单 bug 修复增量轮，增量模式，会话编排轨） |
| 输入源 | 用户需求原文 + 前端数据流考古（store/OpsSection/ActivateSection/DetailView/ListView/AddView/WizardSteps）+ 服务端新鲜度考古（server.js /api/overview、cli/lib/core.js doctor D-01~D-13） |
| 决策人 | 引擎维护者（口径已授权：任何状态变更操作后全部状态面免手动刷新；修复层先考古再定） |

## 1. 需求与现状（D0 澄清摘要）

**用户原话**：

> 「发现客户端状态刷新机制有问题，例如deck-loop刚刚doctor fail了，但sync后我点击doctor能通过但状态还是显示doctor fail」

**逐句解析**：

| 原话片段 | 指向 |
|---------|------|
| "deck-loop刚刚doctor fail了" | 状态徽章（列表卡 doctor chip / 详情头 doctor 徽章）在某时刻为 FAIL，当时正确 |
| "但sync后" | 用户执行了 sync（写操作：挂载副本更新 → doctor 判定翻转） |
| "我点击doctor能通过" | 再点 doctor 按钮，就地报告区实跑结果 PASS（真值已是 PASS） |
| "但状态还是显示doctor fail" | 徽章仍是旧 FAIL——状态面陈旧 |

**根因（考古实证，双端分层定责）**：

- **服务端零责任**：`GET /api/overview`（gui/server.js）对注册表逐项目实时调 `core.doctor(p.root)`（13 项 D-01~D-13 全部现场文件 I/O 重算），无快照缓存 → `refreshOverview()` 拉回即真值。
- **前端接线缺口（本 bug 修复层）**：数据流为 `store.projects`（`refreshOverview()` 唯一写入）→ 列表卡 chips（ListView.vue）/详情头徽章（DetailView.vue）。而操作触发点：
  - `OpsSection.run()`（doctor/check/off/sync 四钮）：**仅 `off` 成功后 `emit('refresh')`**，doctor/check/sync 均不触发 → sync 翻转判定后徽章原地不动，正是用户场景；
  - `ReportPanel` 一键修复（POST /fix，E-07 落盘）→ emit `applied` 上抛新报告，两处宿主（OpsSection/ActivateSection）**仅更新就地 report ref**，不触发总览刷新 → fix 后徽章同样陈旧；
  - 其余操作面审计（activate/off/组合激活/重新激活/备注/改绑/向导创建/手动添加/一键升级/移除项目/移除项目/engineRoot 改绑）**均已接 refreshOverview，零缺口**。

## 2. 决策

### D-R1 修复层=纯前端接线（服务端零变更）

- 考古结论：overview 端点每次请求实时重算 doctor，refreshOverview() 拉回即真值；徽章陈旧纯因前端「操作成功后不重拉」。修复=补触发点，`gui/server.js`、`gui/lib/*`、`cli/*` 一行不动（server.js 为 engine-i18n 轮 WIP 文件，零交集）。
- 契约测试锁服务端这半边：新增 `test/refresh.test.js`——挂载内容漂移 → overview FAIL → sync → overview 即时 PASS（证明「重拉即真值」，前端接线的前提契约防回归）。

### D-R2 OpsSection.run() 成功后一律 emit('refresh')（原仅 off）

- sync/off 是写操作必须刷新；doctor/check 虽只读，也统一 emit——「交互即自愈」：用户在 CLI 侧改动状态后进 GUI 点 doctor，报告与徽章一并对齐（恰为用户报告的症状模式的变体），消除「报告新鲜 vs 徽章陈旧」的割裂观感。
- 成本：每次操作成功多一次 overview 调用（N 项目 × doctor 现场重算，本机 I/O，与既有「刷新总览」按钮同量级）；操作失败（catch 分支）不刷新——状态未变，无意义重拉。

### D-R3 ReportPanel applied → 宿主同步 emit('refresh')

- fix 落盘（settings env 写入）可能翻转 doctor 判定，与 sync 同性质。OpsSection/ActivateSection 各加 `onApplied(r)`：更新就地 report（原语义不丢）+ emit('refresh')。

### D-R4 范围外明示（不扩散）

- `PipelineBar`（驾驶舱）与 `HistorySection`（操作历史）各自 mount 时拉数，操作后不自动重拉——均非本次「状态面」（列表卡 chips / 详情头徽章 / doctor 报告头）范畴；且 HistorySection.vue 为 engine-gui-localization 轮未验收 WIP 文件，本轮不碰。留待后续轮统一「操作后多面板联动刷新」再议。

### D-R5 验证口径（增量 bug 修复轮，无新契约）

- 单测：refresh.test.js（D-R1 服务端新鲜度契约）+ 全量 gui 套件回归（基线 39/39，i18n WIP 当前可加载，无环境阻断）。
- 真渲染：临时端口独立 server（注册表重定向临时目录，不污染用户注册表）+ mkRepo fixture 复现完整用户场景：漂移 FAIL → 详情页徽章 FAIL → 点 sync → 徽章即时 PASS → 点 doctor → 报告 PASS 且徽章一致。DOM 断言复核截图。deck-loop 只跑只读 doctor 对拍 API 真值，不跑 sync/off/activate。
- `vite build` 过 + 运行中实例（47730）静态 DOM 断言新构建已服务。

## 3. 影响面与分账

| 文件 | 改动 | WIP 交集 |
|------|------|----------|
| gui/src/components/OpsSection.vue | run() 内 `if (kind==='off') emit('refresh')` → 无条件 emit；新增 onApplied + @applied 接线 | 无 |
| gui/src/components/ActivateSection.vue | 新增 onApplied + @applied 接线 | 无 |
| gui/test/refresh.test.js | 新增（1 例） | 无 |
| gui/server.js / gui/lib / cli | **零变更** | 规避 i18n 轮 WIP |

与 addflow 轮待验收文件（App/router/styles/ListView/WizardSteps/AddView）零交集。
