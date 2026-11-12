# 技能编排增强 — 00 需求澄清

| 属性 | 值 |
|------|-----|
| 模块 | skill-orchestration（技能/命令/agent 编排层） |
| 版本 | v1.0（引擎 0.5.0） |
| 状态 | 已确认 |
| 日期 | 2026-11-04 |

---

## 1. 需求原话与还原

> "优化引擎里的技能（包括但不限于：pipeline、design 等），优化可以动态设置 agent、启动工作流，优化步骤"

拆解：

- **动态设置 agent**：技能各阶段的执行者（skill / agent 资产、执行方式、模型）可配置、可覆盖，而非写死在文本里
- **启动工作流**：接入 ZCode 动态工作流工具链（CreateWorkflow / Resume / Amend / hole），流水线可后台并行执行
- **优化步骤**：技能步骤本身的治理——巨型文件、悬空引用、编号分叉

## 2. 现状堵点

| # | 堵点 | 证据 |
|---|------|------|
| 1 | pipeline agent 在 ZCode 里不是可委派的 subagent_type——plugin.json 未声明 `agents` 字段（官方 documents/pdf 等插件均已在用该机制） | `engine/cli/lib/pack.js` pluginJson() 只写 commands/skills |
| 2 | 全仓对 ZCode 工作流工具链零接入；B/F 本可并行却串行会话执行；断点续跑只有 {ws.index} 单源 | grep CreateWorkflow 零命中；`.claude/agents/pipeline.md` |
| 3 | design 技能 2432 行单文件，每次全量加载；D1-D4 各阶段无法独立修订 | `.claude/skills/design/SKILL.md` |
| 4 | 悬空引用：D3/D4/G1-06 强制"先跑 check.sh 机械脚本 + checklist.md 逐条核查"，两个文件全仓不存在（旧仓迁移残留）；1231 行引用不存在的 `/prd-to-api-design` 命令；1264 行 `api-designs/{module}/` 硬编码未槽位化 | design SKILL.md 2039-2055 / 2165 / 2386 / 1231 / 1264 行 |
| 5 | Gate 1 编号两套口径：engine-rules.md G1-01~10 与 design skill G1-01~08 内容近似但不含盖（engine-rules 版含"状态索引已更新"，design 版含"变更摘要/枚举池"） | `.claude/rules/engine-rules.md` §二 vs design SKILL.md Gate 1 节 |

## 3. 决策记录（已确认，2026-11-04）

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| SO-01 | 工作流接入深度 = **双轨制** | /pipeline 启动时探测环境并询问执行模式：ZCode 支持时推荐工作流模式，不支持或用户拒绝则走现有会话内编排 | 风险最低，工作流模式未经实战验证前保留回退轨 |
| SO-02 | design 技能**拆分** | SKILL.md 只留第 0 步绑定 + 流水线总览 + D0 + 阶段索引；D1/D2/D3/D4 各成目录内参考文件按需加载 | 主文件 2432→约 400 行；各阶段可独立修订；同 backend-specs 的 SKILL.md+主题文件既有模式 |
| SO-03 | agent 配置面 = **阶段级执行注册表** | 引擎默认注册表（01-pipeline-definition）→ profile `execution:` 节覆盖 → /pipeline 启动确认可改，三层；plugin.json 声明 agents 让 pipeline 及栈编排 agent 成为真正 subagent_type | "动态"落为可版本化配置 + 运行时覆盖两级，而非每次启动逐项问 |
| SO-04 | check.sh 悬空引用 = **内联机械自检清单** | "先跑脚本"改为技能内嵌机械自检表（grep/文件结构可直接核对的条目），与逐条核查合并为两阶段检查 | 零依赖、跨平台（Windows 无 shell 负担）；避免脚本与清单双维护 |

## 4. 范围与非目标

**范围**：`.claude/`（design/validation 技能、5 命令、pipeline agent、engine-rules）、`engine/01/02` 契约、pack 三壳、`engine/workflows/` 模板、版本 0.4.0→0.5.0。

**非目标**：
- 不改动 B1-B7/F1-F4 各栈编排 agent 的内部流程（注册表只管"谁来执行"）
- 不处理工作区既有未提交的 codex 三壳工作与未纳管的新栈目录（保持原状叠加）
- `{ws.index}` 仍是断点续跑唯一事实源；工作流 Resume/Amend 仅作执行层加速，不写入引擎状态语义
