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

> 本算法输入的是模块名。**修复模式**（/fix 入口）不走本判定——它的输入是一个问题描述，处理已跑过流水线的模块里的单个问题，边界、流程与验证见 §7。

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
| D1/D2 变更领域划分或领域模型后 | `engine-cli doccenter` 再生成 profiles/<激活>/doc-center.json（GUI 领域视图数据源；engine-rules DR-04） |
| Gate 1 判定后 | gates.gate1 → pass/fail |
| B1-B7 / F1-F4 完成后 | backend/frontend → complete/partial |
| Gate 2 判定后 | validation + gates.gate2 |
| 功能/用法/部署方式变更后 | 同步更新 README 等项目文档（engine-rules DR-03） |
| 增量模式命中旧模块 | 不新建条目，note 追加增量说明 |

## 6. 执行注册表（阶段 → 执行方式映射）

引擎默认注册表（本节）定义各阶段**由什么资产、以什么方式执行**；/pipeline 入口与 pipeline agent 据此分派：

```yaml
execution:
  default: session            # session=会话内执行 | subagent=子代理委派 | workflow=工作流脚本编排
  stages:
    design:    { mode: session,  asset: skills/design }        # D0-D4，design skill（SKILL.md + d1~d4 分册）
    gate1:     { mode: session,  asset: skills/validation }    # Gate 1，validation skill
    backend:   { mode: subagent, asset: "{stack.codegen.orchestrator_agent}" }
    frontend:  { mode: subagent, asset: "{stack.frontend_orchestrator_agent}" }
    gate2:     { mode: session,  asset: skills/validation }    # Gate 2
    fix:       { mode: session,  asset: skills/fix }           # /fix 修复模式：定位 + 判定受影响面 + 轻量验证（§7）；用户点名工作流时用 engine/workflows/fix.dwf.ts（ZCode）/ dsh-fix.js（DSH）
```

**字段语义**：
- `mode`：`session`（当前会话按 skill 步骤执行）/ `subagent`（用当前环境的子代理机制委派通用子代理，指令指向 asset；见 {engine.doc.workflow-adapter} §10）/ `workflow`（工作流脚本编排：ZCode 的 CreateWorkflow 或 DSH 的 workflow 工具，见 {engine.doc.workflow-adapter}；**只能由入口在主会话启动**，子代理里不可用）
- `asset`：skill 目录（相对引擎根，如 `skills/design`）或 agent 文件（相对 profile 根，槽位先解析，如 `{stack.codegen.orchestrator_agent}`）
- `model`（可选）：显式指定模型 id；省略 = 会话/运行默认。**仅用户明示时设置**

**三层覆盖**（后者胜）：
1. 引擎默认注册表（本节）
2. 激活 profile 的 `execution:` 节（键级浅覆盖：只覆盖出现的键；契约见 {engine.doc.profile-spec} §2.3）
3. /pipeline 入口的计划确认（主会话向用户呈现解析后的注册表，可临时改 mode/asset/model，不回写文件）

**约束**：注册表只决定"谁来执行、以什么方式"；各阶段的输入/产物/落点/状态写回协议（§1/§5）在任何 mode 下完全一致。

## 7. 修复模式与轻量验证（/fix）

/pipeline 处理"从需求到交付"，/fix 处理"已交付模块里的一个问题"：用最少的读取和验证解决单个问题，不重跑 D0-D4，不跑全量门控。操作细则见 fix skill；本节是边界、映射表与验证口径的事实源。

### 7.1 适用边界

| 情形 | 走哪条路 |
|------|---------|
| 已跑过流水线的模块内：功能不符、报错、文案或交互小调整、字段/枚举/接口/规则/状态/事件的小改动 | /fix |
| 引擎仓自身维护（纯引擎态）：修引擎本体/资产，没有业务 profile | /fix（纯引擎态分支：不要求激活 profile；{ws.index} 用 engine/INDEX.md，报告落 engine/design/<模块目录>/） |
| 新模块、新页面、新增业务域或聚合根 | /design（+ /feature）或 /pipeline |
| 需求本身说不清，要重新澄清 | /design（D0） |
| 改动跨多个模块 | /pipeline 增量模式 |
| 模块从未通过 Gate 2 | 先 /validate |

### 7.2 流程

定位 → 判定受影响面 → 修复计划确认（入口的一道选择题）→ 只做受影响项 → 轻量验证 → 写回与交付。默认会话轨，不做模式选择题，也不用多代理（子代理各自消耗 token，与省 token 的目的相悖）；用户点名工作流时才走工作流轨（ZCode `engine/workflows/fix.dwf.ts`、DSH `engine/workflows/dsh-fix.js`；Step 1–3 在主会话完成，脚本做 Step 4 与 ZCode 的 Step 5；两端代码修复可并行）。

免问阈值：只改一处、无设计/接口影响、验证项显然的小改（如一处文案、注释、样式值）可跳过修复计划确认，报告注明「已跳过确认：改动只有一处、无面可裁」；其余照旧一道选择题。

### 7.3 变更类型 → 受影响面映射表

/pipeline 增量模式与 /fix 共用本表。变更类型词汇表（`table_*` / `field_*` / `enum_*` / `interface_*` / `state_*` / `flow_*` / `rule_*` / `event_*` 等）定义在 design skill 的 d3 分册。

| 变更类型 | 设计文档（只改这些节） | 后端 | 前端 | 领域视图同步 |
|---------|----------------------|------|------|------------|
| 纯代码缺陷（文档描述的是期望行为，代码不符） | 不改 | 出错处 + 回归测试 | 出错处 + 测试（涉及页面时） | 否 |
| `table_*` / `field_*` | API 文档的数据模型节与 DDL | 表结构 / 实体 / 读写该字段的接口 | 展示或编辑该字段的页面 | 库表映射变了要同步 |
| `enum_*` | API 文档的枚举定义节 | 枚举与校验 | 字典与展示 | 否 |
| `interface_*` | API 文档的对应接口节；影响页面操作时改 PageSpec 的 Action | 对应 Controller / Service + 测试 | 调用该接口的页面 | 否 |
| `state_*` / `flow_*` | 领域模型的状态流转节 + API 文档对应接口 | 状态流转逻辑 + 测试 | 状态展示与操作按钮 | 聚合根变了要同步 |
| `rule_*` | PRD 的业务规则节 + API 文档受影响接口 | 校验逻辑 + 测试 | 校验提示 | 否 |
| `event_*` | API 文档的领域事件节 | 发布方与订阅方 | 通常无 | 否 |
| `structural`（章节重组，语义不变） | 文档自身 | 无 | 无 | 否 |
| 纯文案 / 纯样式 | PageSpec 对应文案（文档里有该文案时） | 无 | 出错处 | 否 |

文档与代码不一致时，以文档为期望行为；文档本身有错就先改文档再改代码，两件事都在本次修复内完成。

影响用户可见能力、命令/参数、配置项或部署方式的变更，在同一交付内同步更新 README 等项目文档（engine-rules DR-03）；改了领域划分或库表映射的按上表同步领域视图（engine-rules DR-04）。

### 7.4 轻量验证

/fix 不调用 validation skill 的全量 Gate 2，只做四项：

1. **编译**：{stack.build.command}；项目里与改动相关的校验脚本一并跑（串表校验 / lint / 类型检查）
2. **受影响的测试**：改动涉及的测试文件与模块（不跑全量）；缺陷类做**反向验证**——Step 1 的复现用例修复前红、修复后绿（两次都要有记录）
3. **范围内规则扫描**：激活链规则的 CRITICAL 项只扫本次改动的文件；范围外的代码沿用上次 Gate 2 的结论（engine-rules GR-01）
4. **契约核对**：仅在接口有变更时，核对改动接口的前后端对齐

不过就修、修完重验，最多 3 轮；**同一失败 3 轮不收敛就停**，如实报告卡在哪。报告落 `{ws.reports}/fix-{date}-{module}-{slug}.md`（引擎仓自身维护落 `engine/design/<模块目录>/fix-{date}-{module}-{slug}.md`），写明做了哪四项、没做哪些全量检查（全量规则扫描、全量测试、覆盖率），以及要升级时用 /validate。

### 7.5 状态写回

| 时机 | 写入 |
|------|------|
| 修复完成且轻量验证通过 | 受影响 stage 的 note 追加修复记录（status 不回退）；validation 与 gates 不改 |
| 修复改了领域划分或库表映射 | `engine-cli doccenter` 再生成 profiles/<激活>/doc-center.json（engine-rules DR-04） |
| 修复影响用户可见能力/用法 | 同一交付内更新 README 等项目文档（engine-rules DR-03） |
| 轻量验证未通过 | note 记录未通过项，列入待跟进 |
| 修复发生在引擎仓自身（纯引擎态） | 状态写回 `engine/INDEX.md` 对应模块的 note；报告落 `engine/design/<模块目录>/fix-{date}-{module}-{slug}.md`；不要求业务 profile |
| 交付前 | diff 自查：只动了受影响项，没有混入无关文件或并行会话的未提交改动；交付附发版建议（按项目 RELEASING.md） |
