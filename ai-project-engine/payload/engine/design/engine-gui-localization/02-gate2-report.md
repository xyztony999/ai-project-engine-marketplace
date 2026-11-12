# Gate 2 验证报告 — engine-gui-localization（代码→交付门控）

**模块**：engine-gui（增量轮 engine-gui-localization）
**扫描路径**：`engine/gui/src/`（timefmt.mjs、HistorySection.vue）、`engine/gui/test/`、`engine/cli/README.md`
**扫描时间**：2026-11-12
**规则层**：引擎机制层（GR-01~06，`.claude/rules/engine-rules.md` §三）；无激活 profile，BE/FE 栈清单不适用（引擎自身开发模式，历轮实证口径）

## 机制规则逐项（GR-01~GR-06）

| 编号 | 规则 | 结果 | 证据 |
|------|------|------|------|
| GR-01 | 提交前执行激活层规则扫描 | PASS | 引擎层 ER-01/ER-02 扫描：新代码无 profile 专名/项目路径；零新 npm 依赖（原生 Intl，未引 dayjs/date-fns）；栈/业务层无激活 profile 不适用 |
| GR-02 | 代码变更必须编译通过 | PASS | `vite build` 通过（1.18s，产物 www-dist/ 169KB gzip 60.54KB，hash index-CnYFWQtL.js）；运行实例 127.0.0.1:47730 已确认服务新构建 |
| GR-03 | 新增/修改接口必须补 E2E | N/A→补强 | API 契约零变更（D-L1）；纯函数新增 5 组单测（test/timefmt.test.js）+ 真机渲染链路验证（下 AL 节） |
| GR-04 | 测试代码必须编译通过并运行 | PASS | `node --test` 39/39 全绿（基线 34 + 新增 5，0 fail 0 skip，1.2s） |
| GR-05 | 前后端契约逐一对齐 | PASS | 消费字段 `e.ts` 不变：server API 返回 UTC ISO 原料（curl 实证）→ 前端 fmtLocalTs 本地化渲染；上下游零漂移 |
| GR-06 | 对齐检查在标记完成前执行并记录 | PASS | 本报告 AL 节即记录（真机 DOM 断言） |

## 本轮验收口径逐项（00-decisions §4）

| # | 验收项 | 结果 | 证据 |
|---|--------|------|------|
| 1 | 历史时间=用户本地时区 | PASS | 真值源对拍：`~/.ai-project-engine/history/0f77f4df75dd.jsonl` 最新条目 `2026-11-12T11:02:09.680Z` → DOM 显示 `2026/11/12 19:02`（+8h 正确）；用户截图投诉条目（08:30:06Z sync）现显示 `2026/11/12 16:30`（旧 bug 显示 `11-12 08:30`） |
| 2 | 格式跟随系统 locale | PASS | 本机 zh-CN 出 `YYYY/M/D HH:mm`（24h）；单测覆盖 locale 注入（en-US 断言 12h AM/PM 形态）；断言写法机器时区无关（期望值由 Date 本地分解推导） |
| 3 | 测试全绿 + build 过 | PASS | 39/39 + vite build 通过（见 GR-02/04） |
| 4 | 真机 DOM 断言 | PASS | Edge headless --dump-dom `#/project/0f77f4df75dd`：hist-ts 六行全为 `2026/11/12 …` 形态，旧 `MM-DD HH:mm` 形态 0 命中；截图留档 `03-verify-history-localization.png`（人工复核：布局无挤压、其余分区零回归） |
| 5 | 豁免清单留档 + i18n 决策落档 | PASS | D-L3 审计表（唯一违规 fmtTs 已修；detail dump/addedAt/generatedAt 豁免依据在档）；D-L4 决策 + engine/cli/README.md 路线条目 6 落档 |

## doccenter 检查点

不触发：本轮未变更领域划分/领域模型（纯前端显示层修复），无需再生成 doc-center.json（01 §5 协议条件不满足）。

## 判定

**PASS** — 7 PASS / 1 N-A（接口零变更的 GR-03 替代性补强）/ 0 FAIL / 0 WARN。
交付就绪；提交待用户验收后由主会话精确暂存（禁 git add -A）。
