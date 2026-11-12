# Gate 2 验证报告 — 代码→交付门控（增量 bug 修复轮）

**模块**：engine-gui（状态面刷新修复）
**扫描路径**：engine/gui/src/components/OpsSection.vue · ActivateSection.vue · engine/gui/test/refresh.test.js
**扫描时间**：2026-11-12

## 机制层（GR 适用子集）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| GR-01 | 改动最小面 + 并行 WIP 零交集 | PASS | 两组件 8 行级改动 + 1 新测试文件；server.js/cli/lib 零变更；与 i18n 轮、localization 轮、addflow 轮文件零交集 |
| GR-02 | 构建/编译必过 | PASS | `npx vite build` 过（1.25s，www-dist 产出 index-CTnKG07v.js） |
| GR-03 | 测试必补必绿 | PASS | 新增 refresh.test.js（服务端新鲜度契约：漂移 FAIL→sync→overview 即时 PASS）独立跑 1/1；全量 `npm test` 46 例 45 绿（唯一失败=i18n.test.mjs 引用完备性，见环境项） |
| GR-04 | 真渲染验证 + DOM 断言复核 | PASS | Edge headless CDP（Node 内建 WebSocket，零依赖）点击走查五断言全 PASS（①漂移徽章 FAIL ②sync 后免手动刷新即时 PASS=修复点 ③doctor 报告头 PASS ④报告与徽章一致 ⑤列表卡同变），截图四张留档本目录 03~06 |
| GR-05 | 前后端契约对齐（AL） | PASS | 零端点变更；前端仍只消费既有 /api/overview、POST /sync、/doctor、/fix |
| GR-06 | 运行实例回归 | PASS | 47730 运行实例已服务新构建（首页 bundle hash=index-CTnKG07v.js 与 www-dist 一致）；deck-loop 只读 doctor 实跑 PASS 14/0/0，与总览徽章 PASS 一致（真值对拍；未对用户项目跑 sync/off/activate） |

## 环境项（非本轮缺陷，在案）

| 项 | 状态 | 说明 |
|----|------|------|
| i18n.test.mjs 引用完备性 | FAIL（并行 WIP） | 缺 key 全为 gui.settings.lang*/gui.confirm.defaultTitle——i18n 轮进行中的 SettingsView/字典中间态；本轮两文件零新增 t() key，不涉其链路，不修其文件（授权口径） |
| 测试基线漂移 | 备注 | 会话起点基线 39/39 全绿；终测 46 例（i18n 轮并行加测 6 例 + 本轮 1 例），失败项归属清晰 |

## 交付判定

**PASS**（机制层 6/6 + 真渲染 5/5 DOM 断言 + 截图四张；环境项 1 条归属 i18n 并行 WIP，非本轮引入）

- 用户场景闭环：deck-loop 同构场景（漂移 fail → sync → doctor 实跑 PASS）徽章免手动刷新即时跟变，报告与徽章无割裂。
- 未提交：本会话全部改动不提交（用户验收后主会话精确暂存，分账见 00-decisions §3）。
