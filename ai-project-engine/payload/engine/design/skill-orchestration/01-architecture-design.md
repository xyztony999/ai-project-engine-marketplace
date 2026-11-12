# 技能编排增强 — 01 架构设计

> 承接 00 需求澄清（决策 SO-01~04）。三特性：A 动态 agent、W 工作流双轨、S 步骤治理。

## 1. 总览

```
/pipeline（双轨入口）
   │ 0. Profile 绑定（读 settings.json + profile.yaml）
   │ 1. 读执行注册表（引擎默认 ⊕ profile execution: 覆盖）
   │ 2. 环境探测 + 模式选择题（SO-01）
   ├─ 会话编排轨 ──→ pipeline agent（subagent_type 或文本编排）──┐
   ├─ 工作流轨 ───→ 按模板构建 CreateWorkflow 脚本启动          │
   │                 （D0→D4 串行 / B·F 并行 / Gate=hole）       │
   └─ 两条轨的阶段执行者、产物落点、{ws.index} 更新协议完全一致 ──┘
```

## 2. 特性 A：Agent 声明与阶段级执行注册表

### 2.1 插件 agents 声明

`pack.js` pluginJson()：zcode/claude 壳 meta 增加 `agents: 'payload/agents'`（codex 壳不加，走路由技能降级）。效果：`.claude/agents/pipeline.md` 注册为 `ai-project-engine:pipeline` subagent_type，frontmatter 支持 tools/model 等（ZCode 插件代理 frontmatter schema：name/description 必填，tools/model/thoughtLevel 可选）。

### 2.2 执行注册表（三层覆盖）

引擎默认注册表定义在 `engine/01-pipeline-definition.md` §6（阶段表"执行者"列同步改为 mode+asset）：

```yaml
execution:
  default: session            # session=会话内执行 | subagent=Agent 工具委派 | workflow=ZCode 工作流
  stages:
    design:    { mode: session,  asset: skills/design }        # D0-D4
    gate1:     { mode: session,  asset: skills/validation }
    backend:   { mode: subagent, asset: "{stack.codegen.orchestrator_agent}" }
    frontend:  { mode: subagent, asset: "{stack.frontend_orchestrator_agent}" }
    gate2:     { mode: session,  asset: skills/validation }
```

覆盖链：**引擎默认 → 激活 profile 的 `execution:` 节（键级浅覆盖）→ /pipeline 冷启动执行计划确认（AskUserQuestion，可改 mode/asset/model）**。asset 为相对 profile 根或引擎根的资产路径（skill 目录或 agent 文件），槽位先解析再取用。

契约落点：`02-profile-spec.md` §2.3 manifest schema 增补 execution 可选节；§3.2 槽位表不变（asset 内用 {stack.*} 既有槽位）。

### 2.3 资产补全

- `.claude/agents/pipeline.md`：frontmatter 补 `tools`；正文增加注册表读取、执行计划确认、双轨分派
- 5 个命令入口补"按执行注册表确定各阶段执行方式"步骤

## 3. 特性 W：工作流双轨接入

### 3.1 适配手册 `engine/05-workflow-adapter.md`

内容：环境探测（会话内 CreateWorkflow 工具可用性）、双轨选择协议、三启动模式↔工作流机制映射（冷启动=新 run；断点续跑=ResumeWorkflowRun，{ws.index} 仍是事实源；增量=AmendWorkflow 缓存导入）、Gate 语义映射（PASS→继续；WARN/FAIL→hole() 暂停等用户，修复=有界循环）、模型设置纪律（subagent_model 仅用户明示时设置）。

### 3.2 脚本模板 `engine/workflows/pipeline.dwf.ts`

参考模板（含 `/* zcode-workflow` args 声明：module、mode）。拓扑：

- D0→D1→D2→D3→D4 串行 phase（阶段间有产物依赖）
- Gate 1：validation 子代理判定 → 非 PASS 时 `hole<GateDecision>()` 等用户
- B/F：两个 `future()` 并行（无依赖关系，各读各的设计文档）
- Gate 2：同 Gate 1
- `artifact.board` 流水线看板（report 各阶段状态），交付报告 `artifact.markdown`
- 各阶段子代理 persona = 读注册表 asset 对应 SKILL.md / agent.md 正文

### 3.3 /pipeline 与 /design 双轨重写 + codex 降级

`commands/pipeline.md`：绑定第 0 步 → 读注册表 → 环境探测 → 选择题 → 分轨执行。codex.js 路由技能文本补"工作流模式仅 ZCode 可用"。

**增量（同版本）**：/design 入口同样双轨——新增 `engine/workflows/design.dwf.ts`（pipeline 模板的设计子集：D1-D4 + Gate 1 hole，止步设计交付报告，无 B/F/Gate 2/编译门控），命令与 05 手册同步扩适用。/validate 不设工作流轨（单 Gate = 单次委派，Agent 工具即可）。

## 4. 特性 S：步骤治理

### 4.1 design 拆分（SO-02，纯搬运）

```
.claude/skills/design/
├── SKILL.md            # 第0步绑定 + 总览 + D0 + 阶段索引 + Gate 1 概览（引 engine-rules）
├── d1-architecture.md  # BA/AA/FL 三文档联动 + 模板 + 模块编码规则
├── d2-prd.md           # 完备性检查 + DDD 领域建模
├── d3-api.md           # API workflow + 模板检查 + 变更摘要
└── d4-interaction.md   # PageSpec 推断与输出
```

分文件头部统一注明「Profile 绑定第 0 步见 SKILL.md，进入本文件前已完成，不重复执行」。

### 4.2 悬空引用修复（SO-04，随拆分落地）

| 原引用 | 修复为 |
|--------|--------|
| "先跑 check.sh 机械脚本" | 内联「机械自检表」：grep/文件结构可直接核对的条目表格（D3/D4 各一张），与逐条核查 checklist 合并为两阶段 |
| `/prd-to-api-design`（1231 行） | 「进入 D3 API 设计（d3-api.md）」 |
| `api-designs/{module}/`（1264 行） | `{ws.api}/{module}/` |

### 4.3 G1 编号统一（S3/S4）

`engine-rules.md` G1-01~10 为**唯一编号源**；design 版独有条目（变更摘要、枚举池冲突）并入 engine-rules 序列；design/validation 技能 Gate 1 章节改为引用 engine-rules 编号 + 保留执行清单正文。01-pipeline-definition 只管阶段/Gate 语义，不带检查项编号。

## 5. 版本与测试

- engine-manifest.json / cli package.json 0.4.0→0.5.0（三处版本同步测试联动）；docs 表加 `workflow-adapter`
- pack.test.js 补 zcode/claude 壳 `agents: 'payload/agents'` 断言
- engine/INDEX.md 登记特性状态

## 6. 风险与对策

| 风险 | 对策 |
|------|------|
| 拆分行为漂移 | 纯搬运 + 仅 4.2 列明的修复点，其余逐字节保留 |
| 工作流轨未实战验证 | 双轨制（SO-01）：会话编排轨完整保留；{ws.index} 更新协议两轨一致 |
| C-09 引擎纯净性 | 拆分后新文件过 /profile check；grep 栈专名复核 |
