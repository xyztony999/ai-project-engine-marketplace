# 06 — engine/ 自有文档内容设计（docset 设计）

> 📎 全文级参考示例声明：文中出现的具体栈名与演示名均为示例，非引擎核心的运行时依赖。

| 属性 | 值 |
|------|-----|
| 模块 | engine |
| 版本 | v2.1 |
| 状态 | 稳定 |
| 日期 | 2026-11-12 |
| 前置 | engine/ 目录结构（六个文件）；本文档定义各文件的**内容规格** |

---

## 1. engine/README.md

内容：一句话架构（三层叠加图）+ 文件导航表（下述 5 个文件）+ 快速入口（接入新项目→03 / 演进流水线→01 / 实施迁移→04）。篇幅 ≤ 60 行，作为引擎仓首页。

## 2. engine/01-pipeline-definition.md（核心规范）

### 2.1 章节结构

```
1. 阶段定义（D0-D4 / Gate1 / B1-B7 / F1-F4 / Gate2）
2. 门控语义（PASS/WARN/FAIL）
3. 启动模式判定算法
4. INDEX.md Schema（YAML）
5. 状态更新协议
```

### 2.2 阶段定义表（内容规格）

每阶段一行：`阶段 | 输入 | 产物 | 执行者 | 产物落点（槽位）`。例：D3 | D2 通过的 PRD+领域模型 | API 设计文档 | design skill | {ws.api}。B1-B7/F1-F4 的产物落点使用 {stack.code_root}/{stack.frontend_root}。

### 2.3 门控语义

沿用现有定义并形式化：PASS=继续；WARN=列出建议项、用户确认后继续（确认记录写入报告）；FAIL=阻断，修复后重跑本 Gate（不回退已完成阶段）。补充：**门控结果是快照**——报告落 {ws.reports}/{gate}-{module}-{date}.md，INDEX gates 节记录最近一次结果。

### 2.4 启动模式判定算法（自 pipeline.md agent 提炼，引擎唯一事实源）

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

### 2.5 INDEX.md Schema（按 workspace INDEX.md 实际结构形式化）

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

**约束**：schema 由引擎定义和校验（/profile check C-10）；各 workspace 的 INDEX.md 是实例。schema 变更属引擎版本变更（apiVersion 联动）。

### 2.6 状态更新协议

| 时机 | 写入 |
|------|------|
| D0-D4 每阶段产物归档后 | 对应 stage → complete（+note 记版本） |
| Gate 1 判定后 | gates.gate1 → pass/fail |
| B1-B7 / F1-F4 完成后 | backend/frontend → complete/partial |
| Gate 2 判定后 | validation + gates.gate2 |
| 增量模式命中旧模块 | 不新建条目，note 追加增量说明 |

## 3. engine/02-profile-spec.md

profile 契约：profile.yaml 声明（§2.3）、C 系列契约校验（§6）、knowledge/slots/workspace 归属。README 导航注明"契约即设计文档"。

## 4. engine/03-extension-guide.md（接入指南）

### 4.1 章节结构

```
1. 新业务项目接入（七步）
2. 知识库编写规范（四类知识的要求与粒度）
3. slots 设计指引
4. 新技术栈接入契约
5. 从归档来源恢复历史项目（case-alpha 案例）
```

### 4.2 新业务项目接入七步（内容规格）

| 步 | 操作 | 完成标志 |
|----|------|---------|
| 1 | `/profile create <name> --stack node-nestjs-mongo,vue3-engine` | 骨架生成（清单见 engine/07-profile-command-spec.md §2） |
| 2 | 填 knowledge/：业务概念/单据状态机/角色/术语表 | 四类 index.md 非空 |
| 3 | 填 slots：表前缀/脚手架参数（share_repo/package_root/service_prefix） | profile.yaml 无占位符残留 |
| 4 | 初始化工作区：INDEX.md 登记首批模块 | C-10 校验过 |
| 5 | `/profile check <name>` 修复至无 FAIL | check PASS |
| 6 | `/profile use <name>` + 重启会话 | 激活报告无告警 |
| 7 | `/design "首个模块"` 试跑 D0（验证知识注入生效：澄清问题应引用新业务术语） | D0 报告出现新域概念 |

### 4.3 知识库编写规范（四类知识）

| 类 | 必须回答的问题 | 粒度 | 反例 |
|----|--------------|------|------|
| business-concepts | 有哪些业务对象/单据？状态如何流转？有哪些角色？ | 每对象一节：定义+英文+关键字段+状态机 | 只贴需求原文 |
| design-decisions | 本项目拍过哪些板？（业务向 ADR） | 每决策：背景/决策/影响 | 把栈级通用决策抄进来 |
| service-pool | 前端选择器要哪些外部数据源？ | 每条：标识/路径/所属域/返回结构 | 与 workspace select_pool 重复维护（knowledge 存索引，明细在 workspace conventions） |
| architecture-choices | 领域怎么划分？用哪个栈版本？ | 领域表+版本表 | — |

**总量纪律**：knowledge 全量 ≤ CLAUDE.md 注入预算（N-4），超出部分下沉 workspace、knowledge 只留索引。

### 4.4 slots 设计指引

**slots 是什么**：manifest 中的自由键值区，承载"引擎/栈需要消费、但本质是项目参数（不适合作为路径）”的值。与另外两处的归属判定：

| 问题 | 归属 | 示例 |
|------|------|------|
| 是**机器/流水线消费的参数**（生成 DDL、脚手架命名）？ | slots | `table_prefixes`、`scaffold_overrides` |
| 是 **AI 的业务认知**（读后改变理解）？ | knowledge | 单据状态机、角色体系 |
| 是**随项目演进的长文档**（流水线读写）？ | workspace conventions | 枚举池、选择服务池 |

**保留名**（引擎与栈识别）：`table_prefixes`（DDL/命名生成用）、`scaffold_overrides`（覆盖栈脚手架默认参数，支持 `{profile}` 占位）。其余键由业务自定义，仅供本业务 skill/rules 引用（`{slots.<key>}`）。

**规则**：① 命名小写下划线；② 值必须是短参数（标量/小字典），**禁止**塞长文本业务规则（那是 knowledge/rules 的事）；③ 引擎 skill 只允许引用保留名，业务自定义键仅业务资产引用。

**反例**：把表前缀写死在 rules 文本里（应 slots 化，换项目零改规则）；把角色权限映射塞进 slots（应 @ConfigurationProperties 设计决策进 knowledge/design-decisions）。

### 4.5 新技术栈接入契约

新栈 profile 必须提供：① profile.yaml 按 02-profile-spec.md §2.3 声明；② stack.codegen（编排 agent + specs）；③ stack.validation.rules（本栈 Gate 2 等价规则集）；④ backend 栈另需 build 命令与 scaffold（可选）。参考实现：node-nestjs-mongo。**验收口径**：用新栈 profile 激活后，/design 产出的 D3 文档采用新栈规约、/feature 由新栈 agent 执行。

### 4.6 历史项目恢复（case-alpha 案例）

自归档来源导出 `case-alpha/design-output` → 内容迁 `profiles/case-alpha/workspace/`（目录名对齐 stages 槽位）→ 补 profile.yaml（该批产物为设计阶段，backend/frontend 置 todo）→ check → use。

## 5. engine/04-asset-migration.md

资产迁移**勾选清单**（每行：# | 源 | 目标 | 处理 | 提交批次 | ☐），按批次分批执行：①目录结构+文档迁移 ②rules 拆分 ③skills/agents 拆分通用化 ④CLAUDE.md/命令/激活机制。

## 更新记录

| 版本 | 日期 | 更新说明 |
|------|------|---------|
| v1.1 | 2026-08-17 | 增量设计：pipeline-definition（模式判定算法/INDEX schema/状态协议）、接入指南（七步/知识库规范/新栈契约/分支恢复）、server.js 行为 |
| v1.1.1 | 2026-08-17 | 补全 §4.4 slots 设计指引（§4.1 结构已承诺、正文缺失）；原 §4.4/4.5 顺延为 §4.5/4.6 |
| v2.1 | 2026-11-12 | 开源版：脱离设计集编号独立成文（06）；退役迁移史叙述与旧 server.js 行为设计（能力已由 gui/server.js + engine/doc-center/ 承接）；示例中性化（栈示例换 node-nestjs-mongo） |
