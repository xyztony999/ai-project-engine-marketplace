# 引擎抽象化改造 — D3 Profile 契约设计

| 属性 | 值 |
|------|-----|
| 模块 | engine |
| 版本 | v1.0 |
| 状态 | 稳定 |
| 日期 | 2026-08-17 |
| 文档性质 | 引擎与 Profile 之间的接口契约（对标业务系统的 API 设计文档） |

---

## 1. 契约总览：三层叠加模型

```
激活态 = 引擎核心(常驻) ⊕ Σ(依赖的技术栈 profile) ⊕ 业务 profile(至多 1 个)
```

| 层 | 来源 | 挂载物 | 生命周期 |
|----|------|--------|---------|
| L1 引擎核心 | .claude/ + engine/ | 命令/方法论 skills/门控机制/编排 agent | 常驻 |
| L2 技术栈 profile | 项目仓 profiles/{stack}/、本地用户栈库（~/.ai-project-engine/stacks/{stack}/）或旧引擎根只读回退（legacy，srcRootFor） | 栈 specs/栈 agents/栈 rules/栈 commands | 业务 depends 传导 ⊕ **直选**（组合激活） |
| L3 业务 profile | profiles/{business}/ | 知识注入/业务 skills/业务 rules/工作区 | /profile use 激活，一次一个（组合激活下可空 = 纯栈态） |

**叠加规则**：
1. 挂载顺序固定 L1→L2→L3，后挂载层可**覆盖**先挂载层的同名资产（更近层优先），覆盖记录在激活报告中
2. 引擎核心（L1）静态文本中禁止出现任何 profile 名（叠加原则的静态保证，/profile check C-09 校验）
3. 环境变量 `ACTIVE_PROFILE`（业务）与 `ACTIVE_STACKS`（栈，逗号分隔）持久化于 .claude/settings.json，作为运行时事实来源

**激活形态**（engine-gui-redesign 起，core.activateCombo）：
- `use <business>`：业务直选（栈 = 业务 depends，行为与历史版本一致）
- `use --stacks <a,b> [--with <business>]` / GUI 组合激活：**栈直选**，业务可选叠加；
  最终栈序列 = 业务 depends（声明序）⊕ 直选增量（保序去重）；business 可空 = **纯栈态**
  （ACTIVE_PROFILE='' 且 ACTIVE_STACKS≠∅——doctor D-05 三态之一：纯引擎态/纯栈态/业务态）
- doctor D-06 判定随之从「depends 与 ACTIVE_STACKS 一致」放宽为「depends ⊆ ACTIVE_STACKS（包含）」：
  直选叠加合法；缺失 depends 仍 warn（组合激活重跑可修复）
- 技术栈来源（L2）：项目仓 `profiles/<stack>/` → 本地用户栈库 `<stacks>/<stack>/` → 旧引擎根只读回退（legacy）
  （listProfiles 的 origin 投影为 project/library/engine，细分看 location；`.claude/`-only 轻仓同样可直选本地栈库里的栈）；
  引擎与插件不再随发任何栈，缺栈用 `stack install <name>` 或客户端「技术栈广场」安装

---

## 2. profile.yaml Schema

### 2.1 通用字段（两类 profile 共有）

| 字段 | 类型 | 必填 | 校验规则 |
|------|------|------|---------|
| apiVersion | int | ✅ | 当前为 1；不识别则拒绝激活 |
| profile.name | string | ✅ | 必须等于目录名；`^[a-z][a-z0-9-]*$` |
| profile.type | enum | ✅ | `business` \| `techstack` |
| profile.title | string | ✅ | 人类可读名 |
| profile.depends | string[] | business 必填 | 仅可依赖 techstack 类型；禁止自依赖/环/传递依赖 business |
| profile.language | string | ❌ | 默认 zh-CN |
| profile.description | string | ❌ | 可选（出现时校验）：1..200 字符；技术栈广场卡片/详情的一句话说明 |
| profile.author | string | ❌ | 可选（出现时校验）：1..80 字符；主作者（GitHub 登录或显示名） |
| profile.maintainers | string[] | ❌ | 可选（出现时校验）：元素必须是非空字符串 |
| profile.version | string | ❌ | 可选（出现时校验）：`^\d+\.\d+\.\d+$`；栈自身语义化版本（本地新建默认 `0.1.0`） |
| profile.tier | enum | ❌ | 可选（出现时校验）：`official` \| `community` |

### 2.2 business profile 专有字段

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| knowledge.inject | path | ✅ | 知识注入文件（被根 CLAUDE.md @import），相对 profile 根 |
| knowledge.sections | map<path> | ✅ | 知识库分节索引；value 文件必须存在 |
| workspace.root | path | ✅ | 工作区根，相对 profile 根 |
| workspace.index | path | ✅ | 状态索引（INDEX.md），须在 workspace.root 内 |
| workspace.stages | map<path> | ✅ | 五个流水线产物目录：architecture/prd/api/interaction/reports |
| workspace.conventions | map<path> | ✅ | 项目级活规范：enum_pool/common_enums/select_pool（D1/D3 阶段读写） |
| slots | map<any> | ❌ | 自由槽位值（见 §3） |
| assets.skills / agents / rules / commands | path[] | ❌ | 挂载到 .claude/ 对应目录的资产 |

### 2.3 techstack profile 专有字段

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| stack.layers | enum[] | ✅ | `backend` \| `frontend` |
| stack.requires_env | string[] | ✅(可为空) | 激活时校验的环境变量（如 BACKEND_ROOT），缺失→WARN |
| stack.min_engine | string | ❌ | 可选（出现时校验）：最低引擎版本，`^\d+\.\d+\.\d+$`（三段），按数值逐段比较（引擎为四段 `A.YYMM.C.D`，比较时旧三段视同 D=0）；缺省视为不限制；官方栈当前为 `1.2612.3` |
| stack.build.command | string | backend 必填 | 编译验证命令，支持 `{module}` 占位 |
| stack.build.module_pattern | string | backend 必填 | 模块名模式（如 `{service}-core`） |
| stack.codegen.orchestrator_agent | path | ✅ | 代码生成编排 agent |
| stack.codegen.specs | path | ✅ | 规格 skill 入口 |
| stack.scaffold.agents | path[] | ❌ | 脚手架 agents |
| stack.scaffold.params | map<string> | ❌ | 脚手架参数默认值，可被业务 profile 的 slots 覆盖 |
| stack.validation.rules | path[] | ✅ | 栈级规则文件 |
| assets.* | path[] | ❌ | 同 2.2 |

### 2.3b 执行注册表覆盖（可选，business / techstack 均可）

profile 可用 `execution:` 节覆盖引擎默认执行注册表（默认表与字段语义见 {engine.doc.pipeline-definition} §6）：

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| execution.default | enum | ❌ | `session` \| `subagent` \| `workflow`，覆盖未在 stages 中出现的阶段的默认方式 |
| execution.stages.<key> | map | ❌ | 键 = 注册表阶段键（design/gate1/backend/frontend/gate2）；值 = `{ mode, asset, model? }`，**键级浅覆盖**（只覆盖出现的键/字段） |

覆盖解析顺序：引擎默认 → 栈层（按依赖序）→ 业务 profile → /pipeline 启动确认（运行时，不回写）。`asset` 路径相对本 profile 根解析；`model` 仅用户明示时设置。

### 2.4 示例：profiles/demo/profile.yaml

> 📎 **示例说明**：本仓库为纯引擎仓，**不持有任何业务 profile**。以下 demo 示例仅为演示 schema 填法，未来项目照此结构编写自己的 profile。

```yaml
apiVersion: 1
profile:
  name: demo
  type: business
  title: 演示业务系统
  depends: [stack-backend, stack-frontend]
knowledge:
  inject: CLAUDE.md
  sections:
    business-concepts: knowledge/business-concepts/index.md
    design-decisions: knowledge/design-decisions/index.md
    service-pool: knowledge/service-pool/index.md
    architecture-choices: knowledge/architecture-choices/index.md
workspace:
  root: workspace
  index: workspace/INDEX.md
  stages:
    architecture: workspace/00-architecture
    prd: workspace/02-detailed/prd
    api: workspace/02-detailed/api
    interaction: workspace/02-detailed/interaction
    reports: workspace/05-reports
  conventions:
    enum_pool: workspace/01-solution/common-spec/04-business-enum.md
    common_enums: workspace/01-solution/common-spec/03-common-enums.md
    select_pool: workspace/01-solution/common-spec/05-select-service-pool.md
slots:
  table_prefixes: {core: ord_, customer: cus_, expert: exp_}
  scaffold_overrides:            # 覆盖依赖栈的脚手架默认参数
    share_repo: demo-share
    package_root: com.example.demo
    service_prefix: demo-
assets:
  skills: [skills/business-code]
  rules: [rules/demo-business-rules.md]
```

### 2.5 示例：技术栈 profile.yaml（虚构栈 stack-backend 节选）

```yaml
apiVersion: 1
profile:
  name: stack-backend
  type: techstack
  title: 某后端微服务栈（框架版本以实际栈为准）
stack:
  layers: [backend]
  requires_env: [BACKEND_ROOT]
  build: {command: "mvn compile -pl {module} -am", module_pattern: "{service}-core"}
  codegen:
    orchestrator_agent: agents/orchestrator.md
    specs: skills/backend-specs/SKILL.md
  scaffold:
    agents: [agents/init.md, agents/new-service.md]
    params: {share_repo: "{profile}-share", package_root: "com.example.{profile}", service_prefix: "{profile}-"}
  validation:
    rules: [rules/backend-rules.md]
assets:
  commands: [commands/build-fix.md]
  agents: [agents/framework-middleware-developer.md, agents/test-quality-engineer.md]
```

> 脚手架参数默认值使用 `{profile}` 占位符引用激活的业务 profile 名，实现"demo→demo-share / 新项目→{new}-share"的自动适配（脚手架参数槽位化，消除编排 agent 中的硬编码）。

---

## 3. 槽位绑定表（Profile Binding）

### 3.1 机制

引擎 skill/agent 是静态 Markdown，不做字符串替换。**绑定以指令方式实现**：引擎 skill 头部含统一的「Profile 绑定」节，要求执行者在进入流程前读取 `profiles/{ACTIVE_PROFILE}/profile.yaml` 及其依赖栈 manifest，将下表槽位在心智中替换后再执行。绑定完成是每个阶段的第 0 步（FR-C4）。

### 3.2 引擎标准槽位表

| 槽位 | 用途 | 取值来源 | 示例值 |
|------|------|---------|----------------------|
| {ws.architecture} | BA/AA/FL 文档目录 | business.workspace.stages.architecture | workspace/00-architecture/ |
| {ws.prd} | PRD 输出目录 | …prd | workspace/02-detailed/prd/ |
| {ws.api} | API 文档输出目录 | …api | workspace/02-detailed/api/ |
| {ws.interaction} | PageSpec 输出目录 | …interaction | workspace/02-detailed/interaction/ |
| {ws.reports} | 验证报告目录 | …reports | workspace/05-reports/ |
| {ws.index} | 状态索引文件 | business.workspace.index | workspace/INDEX.md |
| {conv.enum_pool} | 业务枚举池 | workspace.conventions.enum_pool | workspace/01-solution/common-spec/04-business-enum.md |
| {conv.common_enums} | 公共枚举池 | workspace.conventions.common_enums | …/03-common-enums.md |
| {conv.select_pool} | 选择服务池目录 | workspace.conventions.select_pool | …/05-select-service-pool.md |
| {kb.*} | 知识库分节 | knowledge.sections | knowledge/* |
| {stack.build_cmd} | 编译命令 | techstack.stack.build.command | mvn compile |
| {stack.code_root} | 后端代码根 | env BACKEND_ROOT（settings.json） | D:/…/demo-backend |
| {stack.frontend_root} | 前端代码根 | env FRONTEND_ROOT | D:/…/demo-frontend |
| {engine.root} | 引擎根 | 含 engine-manifest.json 的最近目录（仓根或插件 payload） | .（本仓） |
| {engine.doc.\*} | 引擎手册 | manifest docs 表：逻辑名→引擎根相对路径 | profile-spec 等 |
| {engine.cli} | engine-cli 入口 | manifest tools.cli | engine/cli/bin/engine-cli.js |
| {slots.table_prefixes} | 表前缀映射 | business.slots | ord_/cus_/exp_ |
| {slots.scaffold_overrides} | 脚手架参数 | business.slots.scaffold_overrides | demo-share 等 |

### 3.3 引擎文本中的示例处理纪律

方法论中的示例（如 D2 的"文章/作者"举例）均为中性示例，以 📎 标注。执行路径上的引用一律槽位化；grep 校验白名单仅放行标注为参考示例的行（对应 FR-C1，随 /profile check **C-09** 引擎纯净性检查一并执行，与 engine-rules ER-02 的 📎 标注格式对齐）。

---

## 4. 激活机制（/profile use）

### 4.1 操作序列（幂等，可重复执行）

```
/profile use <name>
 1. 解析 profiles/<name>/profile.yaml；校验 apiVersion、name=目录名、type 合法
 2. 解析 depends 链 → 有序层列表 [engine] + stacks + [business]；检测环/缺失 → FAIL 终止
 3. 清理旧挂载：删除 .claude/{skills,agents,rules,commands}/ 下由旧激活创建的链接/副本（依 .claude/.profile-mounts.json 记录）
 4. 按层序挂载 assets：Linux/macOS 用 symlink；Windows（core.symlinks 不可用）复制副本
    - 挂载名冲突（不同源同名）→ FAIL 并列出冲突
 5. 写 .claude/settings.json：env.ACTIVE_PROFILE / env.ACTIVE_STACKS；校验 stack.requires_env，缺失→WARN+修复提示
 6. 更新根 CLAUDE.md「Profile 绑定区」：@import 行重写为 stacks + business 的 inject 文件
 7. 写 .claude/.profile-mounts.json：{active, stacks, mounts:[{src, dst, mode}], ts}
 8. 输出激活报告（挂载清单/覆盖项/告警）+ 提示重启会话生效
```

### 4.2 状态与回退

| 操作 | 行为 |
|------|------|
| /profile use 同名重跑 | 幂等：清理后重建，等同修复 |
| /profile use other | 切换：旧挂载清理，工作区/知识互不影响（FR-C3） |
| /profile off | 摘除挂载与注入行，回到纯引擎态（O-1 验证手段） |
| 挂载记录损坏 | .profile-mounts.json 缺失时按"扫描链接指向 profiles/ 的项"兜底清理 |

---

## 5. 规则分层归属（三层拆分约定）

> 机制上提引擎、方法下沉栈、业务事实归业务——本表给出三层拆分的归属约定；历史编号（G2 系列）在拆分时已重排为全局唯一编号并保留旧编号对照。

### 5.1 分层归属

| 规则域 | 层 | 落位 | 备注 |
|--------|-----|------|------|
| Gate 1 设计完备性（G1 系列） | 引擎 | .claude/rules/engine-rules.md（Gate 1 节） | 全通用 |
| 提交前扫描/编译**机制** | 引擎 | engine-rules.md（GR-01/02） | 流程要求；具体编译命令由激活栈提供 |
| E2E **机制** | 引擎 | engine-rules.md（GR-03/04） | "新增接口必须补测试"通用；测试实现归栈 |
| 前后端对齐**机制** | 引擎 | engine-rules.md（GR-05/06） | 契约一致性维度通用；具体 grep 方法归栈（见 5.2） |
| 注解/事务/MQ/Adapter/Entity 等后端编码规则 | 栈 | 各后端栈 rules（随栈分发）📎 具体条目以实际接入栈为准 | 结构类命名含 `{profile}` 槽位改名约定 |
| 编译/测试命令与框架方法 | 栈 | 各后端栈 rules | 与引擎级机制条目互相引用 |
| 派生快照类规则 | 拆分 | 方法论→design skill（DDD 派生原则，通用）；检查方法→栈 rules | |
| 前后端对齐具体检查方法（路径/字段/字典/父子参数） | 联合 | 前后端栈 rules 交叉引用（后端契约↔前端绑定） | |
| UI/UX、文件完整性、特殊字段等前端规则（F 系列） | 栈 | 各前端栈 rules（如 frontend-rules/selfcheck，随栈分发） | 字段示例均为中性示例 |
| 表前缀、选择池**内容**、业务编码、角色/权限映射 | 业务 | 业务 profile rules | 只描述本项目的业务事实 |

### 5.2 跨层规则的处理约定

- **机制条目（引擎）只描述"必须做什么与判定语义"**，如"前后端契约必须逐一对齐（URL/字段/字典/父子参数）"，不写具体字段名
- **方法条目（栈）提供"怎么查"**，如 grep 模式与字段名；前后端栈共有的契约检查在两个栈 rules 中互设"对端文件"引用
- **业务条目只描述"本项目的业务事实"**，如池标识、表前缀映射、领域划分

### 5.3 覆盖率自检

引擎机制层（G1 全量 + GR-01~06）与各栈 rules 正文——**全部条目均可在上表定位唯一归属**。

---

## 6. Profile 契约校验门禁（/profile check）

| # | 检查项 | 级别 |
|---|--------|------|
| C-01 | manifest 可解析、apiVersion 支持、字段符合 §2 schema（可选字段出现才校验格式：`profile.description`/`author`/`maintainers`/`version`/`tier` 与 `stack.min_engine`，均不设必填） | FAIL |
| C-02 | profile.name 与目录名一致、命名合法 | FAIL |
| C-03 | business 的 depends 可空（空=无栈依赖，纯 CLI 业务先例）；非空时全部可达、类型为 techstack、无环（含纯栈间环） | FAIL |
| C-04 | knowledge.inject 存在；sections 引用的 index.md 全部存在 | FAIL |
| C-05 | workspace.stages 五目录存在（缺则 WARN 并可自动创建）；index 在 workspace.root 内 | WARN |
| C-06 | conventions 引用文件存在 | FAIL |
| C-07 | assets 引用存在；挂载名与引擎常驻及其他层无冲突 | FAIL |
| C-08 | techstack.requires_env 在 settings.json env / 环境中存在 | WARN |
| C-09 | 引擎纯净性：.claude/ 与 engine/ 中 grep 不到该 profile 名（白名单=标注示例行；激活态文件、测试夹具、构建产物目录、engine/design/ 设计归档不扫） | FAIL |
| C-10 | workspace/INDEX.md（若存在）符合引擎 schema（modules/stages/gates 结构） | WARN |
| C-11 | knowledge/source-index.md（若存在）假设表中无"未复核"条目（复核状态≠已确认的 ⚠️假设，来自 /profile kb 生成，见 design/kb-bootstrap/02 §4） | WARN |

**接入门禁语义**：check 全 FAIL 清零后才允许 `/profile use`（FR-A3/A4）。

---

## 7. 本章模板合规自检

| # | 检查项 | 结果 |
|---|--------|------|
| 1 | 契约覆盖三类交互方（引擎/栈/业务）的职责边界 | ✅ §1 |
| 2 | 每个数据结构有 schema 与校验规则 | ✅ §2/§6 |
| 3 | 槽位表覆盖现有全部硬编码路径（迁移前值逐一列出） | ✅ §3.2 |
| 4 | 操作序列幂等且可回退 | ✅ §4 |
| 5 | 现有规则条目迁移无遗漏 | ✅ §5.3 |
| 6 | 错误路径有定义（FAIL/WARN 语义） | ✅ §6 |

## 更新记录

| 版本 | 日期 | 更新说明 |
|------|------|---------|
| v1.0 | 2026-08-17 | 初始版本：manifest schema、槽位绑定、激活序列、规则分层映射、check 门禁 |
| v1.0.1 | 2026-08-17 | §3.3 交叉引用修正：白名单执行项 C-01→C-09（与 §6、06 §1.2 对齐） |
| v2.0 | 2026-08-17 | §2.4 示例标注为纯 schema 演示（本仓库不持有业务 profile，D-05）；契约本身不变 |
| v2.1 | 2026-08-18 | §6 新增 C-11（WARN）：kb 生成知识的未复核假设复核门禁（design/kb-bootstrap 配套） |
| v2.2 | 2026-09-25 | §6 C-03 口径修正：depends 可空（空=无栈依赖，纯 CLI 业务先例），环检测含纯栈间环；C-01~C-11 已由 engine-cli check 代码化（engine/cli/README.md） |
| v2.3 | 2026-09-26 | P1-2 路径解耦：§3.2 新增 {engine.root}/{engine.doc.\*}/{engine.cli} 槽位族（解析规则=engine-rules.md「引擎根解析」；清单=仓根 engine-manifest.json）；执行路径手册引用槽位化 |
| v2.4 | 2026-09-27 | L2 随插件分发落地：依赖解析含引擎随发栈——项目仓 profiles/ 缺失的 **techstack** 回退引擎根（CLI 所在 engine/cli/lib 上溯三级=引擎根，仓/payload 布局同构）合并（bundled 标记；business 不回退）；栈资产挂载/校验双根解析（项目仓优先）；list 只列项目自有 profile；dogfood 首例（📎 参考示例，历史项目实名）=tinypost/debate-timer → react-vite-web |
| v2.5 | 2026-12-21 | §6 C-09 注明扫描排除项：激活态文件、测试夹具、构建产物目录（bin/obj/www-dist）——本机编译过客户端后 publish 清单会逐行列出 profiles/<栈>/ 路径，曾让所有栈的 check 误报 FAIL |
| v2.6 | 2026-12-21 | §6 C-09 再排除 engine/design/ 设计归档：历史设计/报告会引用真实栈名（老栈在引擎仓里 check 全红 21 处命中全在此），归档不挂载进项目仓，不属纯净性范围 |
| v2.7 | 2026-12-26 | 技术栈去随发、改本地栈库优先级：§1 层表与来源说明改为「项目仓 → 本地栈库 → 旧引擎根只读回退」（引擎与插件不再随发栈）；§2.1 增可选元数据字段 `profile.description`/`author`/`maintainers`/`version`/`tier`；§2.3 增 `stack.min_engine`；§6 C-01 注明可选字段出现才校验格式 |
