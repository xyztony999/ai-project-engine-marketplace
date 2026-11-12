# Gate 1 验证报告 — 设计→代码门控（增量 bug 修复轮）

**模块**：engine-gui（增量轮：状态面刷新修复）
**检查时间**：2026-11-12
**设计产物**：engine/design/engine-gui-refresh/00-decisions.md（短决策 D-R1~D-R5）
**编号源**：engine-rules.md G1-01~G1-11（适用子集，沿 engine-gui 增量轮先例：非业务模块，PRD/API 大清单取机制层适用项）

## 机制层检查（适用子集）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| G1-01 | 需求澄清：用户原话在档 + 逐句解析 + 根因定位 | PASS | 00-decisions §1（症状拆到「sync 后不重拉」缺口，doctor 实跑 PASS 与徽章陈旧割裂闭环解释） |
| G1-02 | 现状考古先于定层（历轮教训：修错层白干） | PASS | 服务端 /api/overview 逐项目实时 core.doctor 重算、无快照缓存（server.js overview 端点）；doctor 13 项全现场文件 I/O（core.js D-01~D-13）→ 修复层=前端接线，服务端零变更（D-R1） |
| G1-03 | 全操作面穷举审计，不只打单点 | PASS | 审计表覆盖 doctor/check/sync/off/fix/activate/组合激活/重新激活/备注/改绑/向导创建/手动添加/一键升级/移除/engineRoot：仅 OpsSection.run（sync 缺刷新，off 在案）与 ReportPanel applied 两宿主（OpsSection/ActivateSection）缺口，余已接 |
| G1-04 | 决策含理由与成本 | PASS | D-R2 一律 emit 的理由（交互即自愈）+ 成本（一次 overview 调用，与既有刷新总览钮同量级）+ 失败分支不刷新的负向说明 |
| G1-05 | 范围外明示，防范围蔓延 | PASS | D-R4：PipelineBar/HistorySection mount 拉数不联动，非本轮状态面范畴；HistorySection 为 localization 轮 WIP 文件明令不碰 |
| G1-06 | 契约/依赖影响声明 | PASS | API 契约零变更；零新依赖；改动文件与 i18n 轮 WIP（server.js/cli/lib/i18n.js 等）、addflow 轮待验收文件（ListView 等）零交集（§3 分账表） |
| G1-07 | 验证口径先行（D-R5） | PASS | 契约测试（服务端新鲜度半边）+ 真渲染点击走查（漂移 FAIL→sync→徽章即时 PASS→doctor 报告/徽章一致→列表卡同变）+ vite build；deck-loop 只读对拍 |
| G1-08 | W-1/W-2 类遗留风险当场收敛 | PASS | 无阻塞风险；并行 WIP 环境风险（i18n 套件引用完备性测试）在案为非本轮失败，证据见 02-gate2-report |

## 判定

**PASS**（8/8 适用项；非业务模块，PRD 三层与 API 章节清单 N-A，沿 localization 轮「适用子集」先例）
