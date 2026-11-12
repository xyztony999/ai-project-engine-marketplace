# engine 双语国际化文档集

> 起因：D-L4 暂缓决策（engine-gui-localization 00 §2）的触发条件正式执行——引擎开源分发/英文用户需求达成，
> 本轮交付 gui 界面文案 + cli 输出的中英双语。四项范围决策经选择题当面确认（引擎自身轨 / 会话编排 /
> 自建 dict 形态 / 语言选择机制 + 范围边界）。

| # | 文档 | 阶段 | 内容 |
|---|------|------|------|
| 1 | [00-requirement-clarification.md](00-requirement-clarification.md) | D0 | 缺口 P1~P3、决策 D-I1~I7、FR-I1~I4、非目标、自检 |
| 2 | [01-architecture-design.md](01-architecture-design.md) | D1 | 双 dict 架构（cli/lib 与 gui/src 同构 t()）、解析链/持久化/响应式语义、B1~B7/F1~F6 接线清单、风险 R1~R6、豁免 X-1~4 |
| 3 | [02-api-contract.md](02-api-contract.md) | D2+D3 | settings.lang 契约、--lang/ENGINE_LANG、JSON 面不变声明、key 规范六条、测试规划 |
| 4 | [03-interaction-design.md](03-interaction-design.md) | D4 | 设置页语言卡 PageSpec、全站换肤横切规格、CLI 旗标行为、反馈总表 |
| 5 | [04-gate1-report.md](04-gate1-report.md) | Gate 1 | PASS（适用子集，CT/S 全过，无遗留） |
| 6 | [05-gate2-report.md](05-gate2-report.md) | Gate 2 | PASS（cli 96/96 + gui 46/46 + build；真机 CLI/server 双语实测；en 目检留用户验收） |

**与既有资产关系**：timefmt.mjs 的 locale 显式参数（D-L2 伏笔）即本轮注入口；settings 双键先例（theme/onboarded）
复制为 lang；localStorage 免闪缓存沿 theme；server 直连 cli/lib 架构使 CLI+GUI server 共用同一字典层。
D-L4 的"届时重估 vue-i18n"结论=维持自建（D-I1：运行时零新依赖 + CLI 不被覆盖 + 插值需求简单）。

## 实施落点速览

- CLI：`engine/cli/lib/i18n.js` + `lib/lang/{zh-CN,en}.js`（355 键）；`--lang` 旗标 > `ENGINE_LANG` > 环境链 > zh-CN；
  进程内调用默认 zh-CN（既有测试零改动），真实进程由脚本入口接管
- GUI：`engine/gui/src/i18n.mjs` + `src/lang/{zh-CN,en}.mjs`（392 键）；settings.lang（auto/zh-CN/en）+
  localStorage 双写；t() 响应式切换免刷新；历史时间接 resolvedLang（语言即 locale 单一事实源）
- 豁免：代码注释、markdown 文档内容、Tauri 静态窗口标题、CLAUDE.md 绑定区/生成资产内容（agent 契约面）、
  数据匹配 regex、品牌专名（01 §5）

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-11-12 | 初稿：五件套 + 实施落点速览（Gate 2 PASS 随发） |
