# engine-gui 客户端本地化修复 — 00 决策记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-12 |
| 形态 | 短决策文档（增量轮：bug 修复 + 全客户端本地化审计 + i18n 决策记录） |
| 输入源 | 用户需求原文（三合一）+ 项目详情页「历史」分区截图（UTC+8 用户见 08:30，实际操作 16:30） |
| 决策人 | 引擎维护者（两项选择题当面确认：格式口径=跟随系统 locale / i18n=只记决策+路线图；执行方式=会话编排——工作流轨本会话不可用，pipeline 子代理无 CreateWorkflow） |

## 1. 需求与现状（D0 澄清摘要）

**用户原话**：

> 「客户端项目历史这里的时间是不是用的UTC +0？这里肯定要本地化的啊！/frontend-design 同时检查下客户端里哪里没有做本地化的？另外英文版是不是要提上日程了？」

**逐句解析**：

| 原话片段 | 指向 |
|---------|------|
| "历史这里的时间是不是用的UTC+0？肯定要本地化" | 实锤 bug：历史条目时间按 UTC 显示，本地时区用户（UTC+8）看到的时刻与实际操作时刻差 8 小时 |
| "/frontend-design 检查下客户端里哪里没有做本地化的" | 全客户端 locale 敏感面审计（日期/时间/其它格式），逐项修或明确豁免 |
| "英文版是不是要提上日程了" | 范围决策：i18n 是否启动——本轮只做决策记录 + 路线图条目，不实施 |

**代码考古（数据流实锤）**：

| 层 | 位置 | 现状 | 判定 |
|----|------|------|------|
| 存储 | `engine/gui/lib/history.js:23` | `new Date().toISOString()`（UTC ISO 8601 带 Z） | **正确**，存储层 UTC 是标准做法，不动 |
| 显示 | `engine/gui/src/components/HistorySection.vue:35` | `String(ts).replace('T',' ').slice(5, 16)` 直接切 UTC 串的「MM-DD HH:mm」上屏 | **bug 实锤**：UTC+8 用户恒差 8 小时（16:30 操作显示 08:30） |
| summary | `lib/history.js` 各 append 方 | 纯文本（⊕/∅/· activated 标记），无内嵌时间串 | 无问题 |

修复层定位唯一且明确：**前端显示层单点**。服务端零格式化（格式化是展示关切，服务端只出 ISO 原料）。

## 2. 决策

### D-L1 修复层：前端单点替换，存储/契约零变更

- 删除 `HistorySection.vue` 手拼 UTC 的 `fmtTs`，接线新纯函数 `fmtLocalTs`；server.js、lib/history.js、API 契约零变更。
- 历史文件继续以 UTC ISO 落盘（`.ai-project-engine/history/<id>.jsonl`），真机验证以该文件已知时间戳对拍。

### D-L2 格式口径：跟随系统 locale（已确认）

- `Intl.DateTimeFormat(navigator.language, { dateStyle: 'short', timeStyle: 'short' })`：按系统语言/地区出默认短格式，时区自然取运行环境本地时区。
- 实证（本机 Asia/Shanghai UTC+8，Node/Chromium 同源 ICU）：zh-CN 出 `2026/11/13 04:00`（24h、时/分补零、月/日不补零）；en-US 出 `11/13/26, 4:00 AM`。年份自然包含——旧版截年导致的跨年歧义顺带消除。
- locale 决策链：显式参数（测试/未来 i18n 复用）→ `navigator.language` → 兜底 `zh-CN`；`navigator` 不存在（非浏览器环境）安全回退。
- 防御：空/无效输入分别回退空串/原串；`Intl` 构造 try/catch 兜底原串。formatter 按 locale 模块级缓存，避免每行重建。
- 纯函数落 `src/timefmt.mjs`（沿 `ideaImport.mjs` 先例：.mjs 使 Node 无视仓内 commonjs 强制按 ESM 解析，`node --test` 直测）。

### D-L3 全客户端本地化审计（/frontend-design 视角）与豁免清单

扫描方法：全仓 `rg` 覆盖 `toISOString`/`getUTC*`/`toLocale*String`/`slice` 日期位/`Date` 消费点（src/ + lib/ + server.js），并核对每个服务端下发时间字段的前端消费面。

| 检查点 | 结果 | 处置 |
|--------|------|------|
| `HistorySection.vue:35 fmtTs` | UTC 串直切上屏 | **本轮唯一违规，修复**（D-L1/D-L2） |
| 历史 detail 原始 dump（`JSON.stringify(e.detail)` mono 块） | 内含 ISO 串 | 豁免：诊断原始数据，ISO 8601 带 Z 标记无歧义，工程惯例；格式化反而失真 |
| `lib/registry.js:47 addedAt`（注册表登记时刻） | UTC ISO 仅落盘 | 豁免：UI 零渲染，纯存储元数据 |
| `lib/doccenter.js:547 generatedAt` | UTC ISO 落 `_generated` 文件 | 豁免：文件元数据，非 UI 面 |
| 其余 30+ 处 slice/substring | 字符串截断/路径处理/mermaid id | 豁免：均非日期 |
| 服务端 summary | 纯文本无内嵌时间 | 豁免 |

**frontend-design 评审附注**（仅记录不扩散，本轮范围=本地化）：历史行时间列由 `MM-DD HH:mm`（11 字符）变为 locale 短格式（zh-CN 16 字符），`.hist-ts` 列自然加宽，flex 行布局可容纳，无溢出风险；en-US 形态更宽（含逗号+AM/PM），历史行 summary 有省略容忍。其余视觉零改动，直白文案与品牌渐变沿袭。

### D-L4 英文版 i18n 决策：暂缓，只记决策 + 路线图条目（已确认）

- **结论**：本轮不实施文案抽取/框架引入；决策与启动条件记入本文档 + `engine/cli/README.md` 路线节条目。
- **形态取舍**（启动时按此评估）：
  - vue-i18n：生态成熟、懒加载/复数/插值全备；但引运行时新依赖（违反仓内「运行时零新增依赖」纪律，历轮硬约束）、全量 SFC 模板改造。
  - 自建轻量 dict 层：零依赖，`src/i18n.mjs` 字典 + `t(key)` 纯函数（`timefmt.mjs` 的 locale 注入口即为其天然组件），字典完整性可 `node --test` 校验；代价是插值/复数等高级语义手搓。
  - **倾向**：自建轻量 dict（依赖纪律优先）；若届时插件分发要求膨胀再重估 vue-i18n。
- **范围估计**：约 30+ SFC/JS 文件、200+ 中文字符串（视图/分区组件 + store toast/确认框 + 降级页），测试面翻倍，须独立轮次。
- **触发条件**（满足其一即启动）：引擎开源分发面向英文用户；出现首个非中文使用者的真实需求。触发前不做——当前受众 zh-CN 单用户本地工具，i18n 属负资产（维护成本 > 收益）。

## 3. 刻意不做

- i18n 框架实施与文案抽取（D-L4 触发条件未满足）；服务端时间格式化（存储层 UTC ISO 是原料，格式化属展示关切）；detail 原始 dump 的格式化（豁免依据见 D-L3）；新 npm 依赖（本地化用原生 `Intl`，勿引 dayjs/date-fns）；历史行以外的任何视觉/设计扩散。

## 4. 验收口径

1. 历史条目时间=用户本地时区：UTC+8 下 16:30 的操作显示 16:30（真值源 `~/.ai-project-engine/history/<id>.jsonl` 已知时间戳对拍，DOM 断言复核）。
2. 格式跟随系统 locale：本机（zh-CN）出 `YYYY/M/D HH:mm` 形态；locale 注入点存在且单测覆盖（zh-CN 数字组断言 + en-US AM/PM 断言，机器时区无关写法）。
3. `node --test` 全绿（基线 gui 34/34 + 本轮新增）；`vite build` 通过。
4. 运行实例（127.0.0.1:47730）真机验证：重建 www-dist 后 Edge headless 渲染项目详情历史分区，DOM 含本地化时间且不含旧 UTC 形态。
5. 豁免项逐条留档（D-L3）；i18n 决策落设计文档 + 路线图条目（D-L4）。

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-11-12 | 初稿：增量短决策轨（修复单点 fmtTs + 全客户端审计豁免清单 + i18n 暂缓决策；两项选择题当面确认） |
