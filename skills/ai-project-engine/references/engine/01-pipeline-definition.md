# 01 — 流水线定义（Pipeline Definition）

> 引擎唯一事实源：阶段、门控语义、启动模式判定算法、INDEX schema、状态更新协议。pipeline agent 与各 skill 依此执行。

## 1. 阶段定义

| 阶段 | 输入 | 产物 | 执行者（注册表键） | 产物落点 |
|------|------|------|--------|---------|
| D0 需求澄清 | 需求原文/模块名 | 结构化澄清报告 | design | 随 D1 归档 |
| D1 架构设计 | 澄清报告 | BA/AA/FL 三文档 | design | {ws.architecture} |
| D2 PRD | 三文档 | PRD + 领域模型 | design | {ws.prd} |
| D3 API/契约设计 | PRD+领域模型 | API 设计文档（按栈规约） | design + {stack.api_spec} | {ws.api} |
| D4 交互设计 | API 文档 | PageSpec | design | {ws.interaction} |
| **Gate 1** | D1-D4 产物 | 门控报告 | gate1 | {ws.reports} |
| B1-B7 后端 | {ws.api} 文档 | SQL/Entity/Service/MQ/Controller/测试/集成验证 | backend | {stack.code_root} |
| F1-F4 前端 | {ws.interaction} 文档 | 页面/组件/路由/Mock | frontend | {stack.frontend_root} |
| **Gate 2** | 代码 + 激活链规则 | 验证报告 | gate2 | {ws.reports} |

> "执行者（注册表键）"指向 §6 执行注册表的 stages 键；具体执行方式（会话内 / 子代理 / 工作流）由注册表解析结果决定，不再在阶段表写死。

## 2. 门控语义

- **PASS** → 继续 / 交付
- **WARN** → 列出建议项，用户确认后继续（确认记录写入报告）
- **FAIL** → 阻断，修复后重跑本 Gate（不回退已完成阶段）
- **门控结果是快照**：报告落 {ws.reports}/{gate}-{module}-{date}.md；{ws.index} 的 gates 节记录最近一次结果

## 3. 启动模式判定算法

```
输入: 模块名 M
1. 读 {ws.index} 的 modules 列表
2. M 不存在               → 冷启动：D0 起全流程，完成后登记新模块条目
3. M 存在:
   a. 任一 stage = todo   → 断点续跑：跳到第一个 todo 阶段
   b. 全部 complete:
      读该模块最新设计文档 section-6 changelog
      ├─ 无变更            → 提示无可运行增量，终止
      └─ 有变更            → 增量模式：按变更类型映射表（19 种）定位受影响
                             Task/阶段，仅执行受影响项
4. 每阶段完成后立即写回 {ws.index}（断电安全）
```

## 4. INDEX.md Schema

各业务 profile 的 `{ws.index}` 实例化本 schema（引擎自身用 engine/INDEX.md）：

```yaml
# 三个顶层节
pipeline:   # 文档中心导航（人类阅读）
  - { id, title, path, status: complete|partial|todo, next?, depends_on? }
reference:  # 参考文档导航
  - { title, path }
modules:    # 流水线状态（机器读写）
  - name: string            # 模块唯一标识
    domain: string          # core|supporting|generic|platform（语义标注，不参与判定）
    stages:
      requirement:  { status, note? }   # D0-D2 产物
      api:          { status, note? }   # D3
      interaction:  { status, note? }   # D4
      backend:      { status, note? }   # B1-B7
      frontend:     { status, note? }   # F1-F4
      validation:   { status, note? }   # Gate 2 执行记录
    gates:
      gate1: { status, note? }          # D4 后
      gate2: { status, note? }          # B7+F4 后

status 枚举: todo | partial | complete      （stages）
           : todo | pending | pass | fail    （gates；pending=依赖未齐暂不可判）
note: 自由文本，记录版本号/差异说明，长度建议 ≤120 字
```

约束：schema 由引擎定义和校验（/profile check C-10）；schema 变更属引擎版本变更（apiVersion 联动）。

## 5. 状态更新协议

| 时机 | 写入 |
|------|------|
| D0-D4 每阶段产物归档后 | 对应 stage → complete（+note 记版本） |
| D1/D2 变更领域划分或领域模型后 | `engine-cli doccenter` 再生成 profiles/<激活>/doc-center.json（GUI 领域视图数据源） |
| Gate 1 判定后 | gates.gate1 → pass/fail |
| B1-B7 / F1-F4 完成后 | backend/frontend → complete/partial |
| Gate 2 判定后 | validation + gates.gate2 |
| 增量模式命中旧模块 | 不新建条目，note 追加增量说明 |

## 6. 执行注册表（阶段 → 执行方式映射）

引擎默认注册表（本节）定义各阶段**由什么资产、以什么方式执行**；pipeline agent / /pipeline 命令据此分派：

```yaml
execution:
  default: session            # session=会话内执行 | subagent=Agent 工具委派 | workflow=ZCode 动态工作流
  stages:
    design:    { mode: session,  asset: skills/design }        # D0-D4，design skill（SKILL.md + d1~d4 分册）
    gate1:     { mode: session,  asset: skills/validation }    # Gate 1，validation skill
    backend:   { mode: subagent, asset: "{stack.codegen.orchestrator_agent}" }
    frontend:  { mode: subagent, asset: "{stack.frontend_orchestrator_agent}" }
    gate2:     { mode: session,  asset: skills/validation }    # Gate 2
```

**字段语义**：
- `mode`：`session`（当前会话按 skill 步骤执行）/ `subagent`（Agent 工具委派给 asset 指向的 agent，插件模式下 subagent_type 带 `ai-project-engine:` 前缀）/ `workflow`（ZCode CreateWorkflow 工作流执行，见 {engine.doc.workflow-adapter}）
- `asset`：skill 目录（相对引擎根，如 `skills/design`）或 agent 文件（相对 profile 根，槽位先解析，如 `{stack.codegen.orchestrator_agent}`）
- `model`（可选）：显式指定模型 id；省略 = 会话/运行默认。**仅用户明示时设置**

**三层覆盖**（后者胜）：
1. 引擎默认注册表（本节）
2. 激活 profile 的 `execution:` 节（键级浅覆盖：只覆盖出现的键；契约见 {engine.doc.profile-spec} §2.3）
3. /pipeline 冷启动执行计划确认（向用户呈现解析后的注册表，可临时改 mode/asset/model，不回写文件）

**约束**：注册表只决定"谁来执行、以什么方式"；各阶段的输入/产物/落点/状态写回协议（§1/§5）在任何 mode 下完全一致。
