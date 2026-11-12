# engine-gui 领域视图 — 00 需求澄清（D0）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-04 |
| 输入源 | 用户需求（/pipeline 参数："恢复原先引擎文档中心里的功能视图，给每一个绑定的项目开一个领域功能视图（包括展示领域划分、聚合根、库表设计等）"）|
| 决策人 | 引擎维护者（入口/解析策略/旧板处置三题经选择题当面确认） |

## 1. 背景与缺口

工作台详情页已有驾驶舱（PipelineBar）/状态操作/激活/历史/文档五区，但项目的**领域设计内容**（领域划分、
聚合根、库表）埋在文档树深处，要人肉翻 markdown；旧客户端文档区的"状态板"（模块卡 × domain × 进度）
在 Vue 重写后幸存但入口深（文档区工具栏按钮），且只覆盖模块进度、无领域内容。

| # | 痛点 | 证据 |
|---|------|------|
| P1 | **领域设计不可见**：领域划分/聚合根/库表设计只在 md 文档里，无常驻视图 | deck-loop domain-model.md、unigate data-model-unigate.md 均需翻树定位 |
| P2 | **数据形态异构无统一出口**：deck-loop 型（prd/domain-model.md：域清单表+聚合根判定+存储映射）、unigate 型（api/data-model-*.md：聚合持久映射+DDL）、老项目型（仅 business-arch 领域树）三态并存 | 7 个绑定项目实测：domain-model×1、data-model×1、两者皆无×5（business-arch/function-list/INDEX modules 全有） |
| P3 | **旧功能视图（状态板）埋没**：模块 × domain × stages/gates 进度板藏在文档区按钮里 | DocsSection「状态板」按钮；index-board 端点既有 |

## 2. 范围决策（已确认）

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| D-M1 | **详情页新分区「领域视图」** | 与状态/激活/历史/文档并列，顶部 mini-nav 加锚点；不另立路由 | 信息架构一致、改动面最小（用户选定） |
| D-M2 | **三级自动降级解析** | 富（domain-model/data-model 存在）→ 域清单表/聚合根卡/DDL 表卡；降级（仅 business-arch）→ 领域树 + 功能清单；恒有 → INDEX 模块进度。所有项目都有内容可看 | 7 项目数据可用性矩阵驱动（用户选定） |
| D-M3 | **旧状态板并入领域视图** | 模块进度卡作为领域视图末面板；文档区「状态板」按钮移除（数据同源 index-board，一处呈现） | 避免两处重复（用户选定） |

## 3. 功能需求（FR）

| # | 特性 | 需求描述 | 验收要点 |
|---|------|---------|---------|
| FR-M1 | 领域划分面板 | 富态：域清单表（上下文/分层/聚合根/职责/关联，源自 domain-model §域清单表）；降级态：business-arch 业务架构标题树（### 级=领域、更深=子域/功能） | deck-loop 富态出表；gitid 降级态出树；解析失败不白屏 |
| FR-M2 | 聚合根面板 | domain-model 对象清单表中「聚合根」判定行 → 聚合根卡（对象名/归属域/字段摘要/规则注记）；data-model §聚合与持久映射表同样归入 | deck-loop 出 Deck/DeckVersion 等；无源不渲染该面板 |
| FR-M3 | 库表面板 | data-model 型：表名卡 + CREATE TABLE DDL（可折叠）；domain-model 型：存储映射段落（对象→collection）；无源不渲染 | unigate 出 DDL 卡；deck-loop 出映射文本 |
| FR-M4 | 模块进度面板（旧状态板并入） | INDEX modules 卡片：模块名 + domain 标注 + stages/gates chips（复用 index-board 数据） | 与现状态板等价；多 board（engine+profile）各自成组 |
| FR-M5 | 查看原文深链 | 各面板头部「查看原文」→ 跳文档区并自动打开对应源文件 | 深链经 store 协调（pendingDoc），打开后滚到文档区 |

## 4. 非目标

- 领域文档的创建/编辑入口新建（编辑走文档区既有白名单机制）；mermaid ER 图渲染（后续增量）；跨项目领域对比；INDEX schema 变更（只读既有 frontmatter）。

## 5. 角色 / 实体 / 完备性自检（G1-G5）

单用户（引擎作者）。实体：**domain-snapshot**（项目设计文档的派生只读解析结果，非持久化）。
G1 目标（领域设计从"翻文档"变"一屏可读"）✅、G2 范围（§3/§4 边界清晰）✅、G3 角色 ✅、
G4 实体（domain-snapshot 字段见 02 契约）✅、G5 关系（project 1—1 domain-snapshot；snapshot N—1 源文档）✅。
