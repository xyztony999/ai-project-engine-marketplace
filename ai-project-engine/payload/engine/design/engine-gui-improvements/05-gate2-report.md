# Gate 2 验证报告 — 代码→交付门控

**模块**：engine-gui-improvements（孵化向导 + 文档可编辑 + 流水线驾驶舱 + 体检修复一键化 + 操作历史）
**检查时间**：2026-10-07
**扫描路径**：engine/gui/（lib 四新模块 + server.js + src 前端 + test）；engine/cli 零变更（回归验证）
**执行环境**：引擎仓当前激活业务孵化中；本模块为引擎自研单机工具，按 Gate 1 同一"适用子集"口径执行
（BE-xx/FE-xx 为业务系统激活栈清单，层级错配不适用；引擎机制层 GR/ER 全量执行）

## 引擎机制层（GR/ER，全量）

| 编号 | 检查项 | 结果 | 证据 |
|------|--------|------|------|
| GR-01 扫描必执行 | C-09 纯净性（激活 profile 专名） | PASS | check(激活业务) C-09 pass——设计文档/代码注释中的示例名已中性化（demo-app）或 📎 标记（5 处白名单外命中清零） |
| GR-02 编译必过 | Vite 构建 + node --check | PASS | 29 模块 ✓ built（主包 115KB / gzip 42.7KB）；server/lib 全部语法检查过 |
| GR-03 E2E 必补 | 新能力端到端 | PASS | improvements.test.js 6 例：向导全链路（建仓→git→激活→注册→驾驶舱→历史→E-WIZ-1 占用重试）、doc 写三闸、fix 落盘复检；另有真机实测（demo-live 仓 activated + pipeline design→/design + history wizard 条目，测后清理） |
| GR-04 契约对齐 | 前后端字段/错误码 | PASS | 见下 AL 表 |
| ER-01/02/03 | 叠加/槽位/绑定纪律 | PASS | core.js 零变更（git diff 仅 gui + profiles 槽位化遗留）；新增代码不引入引擎槽位误用；本仓纯引擎态纪律经向导反向强化（新项目不再入引擎仓） |

## 前后端接口对齐（AL 适用子集）

| 编号 | 检查项 | 结果 | 说明 |
|------|--------|------|------|
| AL-001 | 路由 vs 02 §3 契约 | PASS | wizard/catalog/pipeline/doc(PUT,raw=1)/fix/history 六端点 + settings 双键——与契约逐一对应 |
| AL-002 | 前端 Action vs 路由 | PASS | WizardModal(POST wizard, GET catalog/settings)/PipelineBar(GET pipeline, clipboard)/ReportPanel(POST fix)/DocsSection(GET raw,PUT doc)/HistorySection(GET history)/SettingsView(PUT settings 双键) |
| AL-003 | 字段对应 | PASS | wizard-request 五字段、history-entry 六字段、fix-action {code,payload}、pipeline-state 四字段——前后端一致 |
| AL-005 | 错误码可识别 | PASS | E-WIZ-1~4 / E-DOC-1~3 / E-FIX-1~2 前端内联呈现（向导弹层/编辑态/全局消息三处路径实测） |

## 实施期修正（偏差记录）

| # | 偏差 | 处置 |
|---|------|------|
| C-1 | **D-W7 → D-W7a**：knowledge/workspace 由"仓根平铺"修正为 profiles/<name>/ 下（core C-04/C-05 按 profile 相对路径解析，平铺 FAIL 门禁；修正后与 04-asset-migration 业务仓最终形态一致，用户无需再动结构） | 01 §2.1 已补修正注记；向导 e2e check 11P/0W/0F |
| C-2 | fix handler payload 形状：{code, payload:{key,value}}（02 §1.4 原文即此，实现首版误读为平铺，当场修正） | 单测覆盖 E-FIX-2 两分支 |
| C-3 | readActivation 返回 settingsStacks/mountsStacks（无 stacks 字段），fixes 首版误用 | 修正 + 单测（missingEnvKeys fixture 验证） |
| C-4 | INDEX 模板改纯 frontmatter 形态（带尾正文的形态触发 C-10 WARN） | pipeline 解析器两者兼容（闭合 fence 任意位置） |

## 测试与验证汇总

| 项 | 结果 |
|----|------|
| gui 测试 | 13/13（原 7 回归全绿 + 新 6） |
| cli 测试 | 81/81（零变更回归） |
| 构建 | Vite ✓（29 模块）；Tauri 壳零变更（纯应用层特性） |
| 真机实测 | 向导 demo-live 全链路（含 git init/激活/驾驶舱/历史），测后清理；客户端已加载新版运行中 |

## 总结

**判定**：PASS（待用户确认交付）

- 引擎机制层 4/4；契约对齐 4/4；实施期偏差 4 项全部闭环并记录
- core.js 零变更承诺兑现（影响面收敛在 gui 侧四 lib + server + 前端）
- 遗留 backlog（不阻塞）：fixes.GUIDES 指引表已建（服务端）但前端未渲染指引折叠（03 §4 可选项）；templates 预留位恒空
