# Gate 2 验证报告 — 代码→交付门控

**模块**：engine-i18n（engine 双语国际化：gui 界面文案 + cli 输出中英双语）
**扫描时间**：2026-11-12
**扫描路径**：engine/cli/{bin,lib,test} + engine/gui/{server.js,lib,src,test}
**执行口径**：引擎自身轨（无激活 profile——00 决策记录在案）；GR 机制层 + 轮次等价规则（02 §7 测试规划 + 01 §4 风险处置核销）。

## 机制层（engine-rules GR-01~06）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| GR-01 | 提交前激活链规则扫描 | PASS | 引擎自身轨无栈规则；等价扫描=R2 残留扫描（见下）+ 零运行时依赖纪律核验（i18n 仅复用既有 vue reactive，package.json 零变更） |
| GR-02 | 代码变更必须编译/构建通过 | PASS | `node --test`（cli 96/96 + gui 46/46）+ `vite build` ✓（1.2s，51 modules） |
| GR-03 | 新增接口必须补 E2E | N/A | 零新端点（02 §1 声明）；既有 e2e 全链绿（cli.test/combo/stack/doccenter/use 全套随 96 例通过） |
| GR-04 | 测试代码编译通过 | PASS | 同 GR-02 |
| GR-05/06 | 前后端契约对齐并记录 | PASS | settings.lang 三端对齐：server PUT（校验/400 双语错误串）↔ store applyLang/syncLang/refreshOverview 合流 ↔ SettingsView 语言卡——真机 e2e 实测（GET 含 lang / PUT=en 生效 / 非法值 400 英文错误串 / 恢复 auto） |

## 轮次规则核销（01 §4 风险表 R1~R6 + 02 §7 测试规划）

| # | 项 | 结果 | 证据 |
|---|-----|------|------|
| R1 | 既有断言零改动策略 | PASS | helper 未改；96 例中 81 例旧断言原样通过（进程内默认 zh-CN 钉扎语义生效） |
| R2 | 抽取遗漏双防线 | PASS | 防线一：en 无 CJK 字典测试 ✓（白名单 5 键：引用数据文件中文标记/语言自名/双语卡标题——豁免依据在档）；防线二：rg 残留扫描 src 全量——残留仅注释 + 数据匹配 regex（DomainsSection layerHueOf/passive 被动边判定——匹配 doc-center.json 中文数据，标记本身不译）+ AddView.vue/WizardSteps.vue（用户 addflow 轮未提交 WIP，非本轮 scope，随该轮处理） |
| R3 | t() 非响应式上下文 | PASS | 全部 t() 调用位于 render/computed/事件回调；静态 USAGE 改惰性求值 usageText()（--lang en 实测英文输出） |
| R4 | zh 逐字搬运纪律 | PASS | zh 字典=find 派生（逐字）；3 处功能性增改（usage 增 --lang 行/settings 键清单增 lang/降级页 t 化）均为新能力必需，已在档 |
| R5 | bundle 体积 | PASS（注记） | www-dist 217KB（gzip 73KB）；其中双字典 45KB 源码级（zh 22KB + en 23KB）。基线 91KB 系 0.5.0 时点，其后 stacks/wizard/addflow 轮基线已漂移；本轮净增与预估同量级。不拆分懒加载（切换零延迟优先） |
| R6 | server 与浏览器 auto 不一致 | 接受（在档） | server 串仅 API 错误/降级页边缘面；显式设 lang 后两端同源 |

## 测试与真机验证

| 层 | 结果 |
|----|------|
| cli/test（87 既有 + 9 i18n 专项） | 96/96 PASS |
| gui/test（39 既有 + 7 i18n 专项） | 46/46 PASS |
| i18n 专项覆盖 | 字典 keyset 相等/en 无 CJK/值非空；t() 引用完备性全量扫描（src 内裸 key=0）；normalizeLang/resolveLang 链逐级；插值含缺参保留；--lang 旗标 + 非法值退出码 3；en 抽样 |
| CLI 真机 | zh 默认/`--lang en`/doctor 英文报告/非法 lang 退出码 3——全部实测通过 |
| server 真机（:47999 测试实例） | GET settings 含 lang；PUT=en 持久化 + 非法值英文 400 + 恢复 auto——实测通过；测试后 settings.json 无痕还原（lang 键删除） |
| 前端 en 真机 DOM | 本环境 headless 不执行 SPA JS（dump-dom 仅静态 HTML），**en 整站目检留用户验收**（B-1 同例）；等价保障=字典 en 全量 + t() 切换语义测试 + vite build |
| settings.json 无痕 | 测试写入已回滚（grep lang=0）；用户运行中 47730 实例未触碰 |

## 总结

**判定**：PASS（无 CRITICAL 违规；1 项用户验收移交：前端 en 整站目检）

- 交付面：CLI 355 键 + GUI 392 键双字典；--lang/ENGINE_LANG/settings.lang 三入口；切换即时生效；既有断言零改动
- 留痕：豁免清单 01 §5（X-1~X-4）+ R2 扫描白名单（数据标记 regex/用户 WIP 文件）
