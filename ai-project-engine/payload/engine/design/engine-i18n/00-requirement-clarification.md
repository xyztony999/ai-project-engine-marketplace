# engine 双语国际化（gui + cli）— 00 需求澄清（D0）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-12 |
| 输入源 | 用户需求原文（/pipeline："实现 engine-gui 客户端与 engine-cli 的中英文国际化（i18n），覆盖界面文案与 CLI 输出（模块名、命令反馈等）"）+ D-L4 暂缓决策（engine/design/engine-gui-localization/00-decisions.md §2 D-L4） |
| 决策人 | 引擎维护者（六题经选择题当面确认：引擎自身轨不激活 profile / 会话编排轨 / 自建 dict 形态 / commit 策略（WIP 已自行提交 b97f2bf）/ 语言选择机制 / 范围边界） |
| 触发依据 | D-L4 触发条件=开源分发或首个英文用户需求——本会话即触发条件的正式执行；D-L4 预留"届时重估 vue-i18n"，本轮已完成重估（D-I1） |

## 1. 背景与现状

引擎受众此前为 zh-CN 单用户本地工具，i18n 属负资产（D-L4 判定）；启动条件达成后，双语成为交付面。现状全中文、无语言机制：

| # | 缺口 | 证据 |
|---|------|------|
| P1 | **GUI 界面全中文**：27 个 src 文件约 7,300 中文字符（视图/12 分区组件/首启向导/确认框/toast），另有 server.js 降级页与 API 错误消息 | `rg [\x{4e00}-\x{9fa5}]` 计数（2026-11-12） |
| P2 | **CLI 输出全中文**：bin 渲染层（USAGE/renderList/renderReport/renderAction/参数报错）+ core/pack/stack/codex/doccenter/yaml 报告对象内嵌值（title/detail/reason/error）约 6,000 中文字符 | 同上 |
| P3 | **无语言选择机制**：无 --lang 旗标、无 settings 语言键、无环境检测；timefmt.mjs 的 locale 显式参数是唯一现成注入口（D-L2 伏笔） | engine/cli/README.md 路线条目 6（暂缓） |

已具备（不重复建设）：存储层 UTC ISO（标准做法不动）、时间显示 locale 化（D-L1/D-L2 已完成）、D-L3 豁免清单。

## 2. 决策（已确认）

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| D-I1 | **自建轻量 dict 层**（D-L4"届时重估"结论=维持倾向） | GUI 侧 `src/i18n.mjs` + CLI 侧 `lib/i18n.js` 同构 t(key)；字典按语言分文件；零运行时新依赖 | vue-i18n 否决三理由：引运行时新依赖违反历轮硬约束；CLI 不被其覆盖仍需自建——两端形态分裂维护两套机制；本场景仅需 `{n}` 简单插值，高级语义（复数/懒加载）用不上 |
| D-I2 | **跟随系统 + 手动覆盖** | GUI：settings 新键 `lang`（`auto`/`zh-CN`/`en`，默认 auto）+ 设置页三选控件 + localStorage 即时缓存（沿 theme 双写先例）+ 切换即时生效免重启；CLI：`--lang` 旗标 > `ENGINE_LANG` 环境变量 > 系统检测（LANG/LC_ALL/`Intl.DateTimeFormat().resolvedOptions().locale`）> 兜底 `zh-CN` | 中/英用户都能强制指定；auto 模式零配置开箱即用；兜底 zh-CN 沿 D-L2 先例（引擎母语受众） |
| D-I3 | **界面/输出全量翻译，注释与文档不译** | 译：GUI 全部视图/分区组件/首启向导/确认框/toast/降级页 + CLI 全部人类可读输出（含 `--json` 报告的 message 值）；不译：代码注释、engine/manual 等 markdown 文档内容（文档翻译另立轮次）、品牌专名（ai-project-engine/engine-cli/engine-gui）、D-L3 豁免清单沿用（detail dump ISO 串/addedAt/generatedAt 元数据）、mermaid 渲染的文档内容；机器契约标识不动（D-/C-/E-STK 等代码键、JSON 字段名、退出码语义） | 用户选定"全量"；文档是内容产品非界面 chrome；代码键是机器对账锚点（agent/CI 按 id 匹配非 message 文案） |
| D-I4 | **双 dict 分置**（cli/lib 与 gui/src 各自独立字典） | CLI+GUI server 共用 `engine/cli/lib/i18n.js`（server 直连 cli lib 既有架构）；GUI 浏览器端用 `engine/gui/src/i18n.mjs` 独立字典（bundle 不跨仓引 cli lib）；两套 key 空间按归属划分（`cli.*` / `gui.*`），各自自足 | GUI server 与 CLI 本就共享 cli/lib（lib/engine.js 动态取 core）；浏览器 bundle 跨仓引用破坏构建边界；字符串集合天然分离（界面 chrome vs 命令输出） |

派生决策：

| # | 派生 | 内容 |
|---|------|------|
| D-I5 | 测试语言钉扎 | 既有 cli 测试断言中文串——测试进程统一钉扎 zh-CN（helper 层 init），断言不动；新增字典完整性测试（keyset 相等 + en 无 CJK）+ en 抽样断言 |
| D-I6 | GUI 切换即时生效 | t() 响应式读取 store.lang（Vue render 期间访问即 tracked），切语言全量重渲，免重启免刷新；`timefmt.fmtLocalTs` 接线 resolvedLocale——历史时间随所选语言（zh 出 `2026/11/12 16:30`，en 出 `11/12/26, 4:30 PM`） |
| D-I7 | 字典完整性机械防线 | node --test 强制两语言 keyset 严格相等 + 值非空 + en 值无 CJK；Gate 2 加 rg 残留扫描（views/components 硬编码中文字面量对照豁免清单） |

## 3. 功能需求（FR）

| # | 特性 | 需求描述 | 验收要点 |
|---|------|---------|---------|
| FR-I1 | GUI 双语覆盖 | 全部视图/组件/向导/确认框/toast/降级页文案经 t() 上屏；切换语言整站即时换文案 | en 模式下真机目检无中文残留（豁免清单除外）；zh 模式与现状逐字一致（不借机改文案） |
| FR-I2 | CLI 双语覆盖 | USAGE/help/命令反馈/报告值/参数报错经 t()；`--json` 的 message 值随语言、结构与代码键不变 | `--lang en` 下 list/doctor/check/use 输出英文；默认（zh 环境）输出与现状一致 |
| FR-I3 | 语言选择机制 | GUI 设置页三选（跟随系统/中文/English，持久化 settings.lang + localStorage 缓存）；CLI --lang/ENGINE_LANG/环境链 | auto 跟 navigator.language（GUI）与系统环境（CLI）；手动覆盖即时生效且重启保持 |
| FR-I4 | 字典完整性保障 | 两端字典 keyset 机器校验 + 残留扫描 | 测试红=缺 key；Gate 2 扫描报告残留清单 |

## 4. 非目标

- markdown 文档内容翻译（engine/manual、设计文档——内容产品，另立轮次）；onboarding 向导增设语言步（auto 已覆盖首启场景）；多语言扩展框架（仅 zh/en，但字典按语言分文件，未来加语言=加文件）；Tauri 原生壳文案（窗口标题=品牌名）；GUI 外部生态（.claude/ 资产、profile.yaml title 等 profile 自带文案——属业务仓内容非引擎界面）

## 5. 角色 / 实体 / 完备性自检（G1-G5）

单用户（引擎使用者，zh 或 en 环境）。实体：**语言偏好**（标量设置：lang 三值）、**字典**（代码内数据：zh/en keyset）、**locale 上下文**（运行态派生，非持久化）。G1 目标（双语交付）✅、G2 范围（§3/§4）✅、G3 角色 ✅、G4 实体（均为标量/代码资产，无领域建模需要）✅、G5 关系（偏好 1—N 消费方：视图/渲染器）✅。

## 更新记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.0 | 2026-11-12 | 初稿：D-L4 触发执行轮——六决策当面确认（D-I1~I7），FR-I1~I4，非目标五项 |
