# engine-gui 领域视图 — 02 API 契约（D3）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-04 |
| 输入 | [01-architecture-design.md](01-architecture-design.md) |
| 纪律 | 既有 REST 风格；core 契约零变更；只读端点；新增错误码无（异常均降级不出 4xx/5xx，项目不存在走既有 404） |

## 1. 端点

### GET /api/projects/:id/domains → 200 { ok, result: domain-snapshot }

| 字段 | 类型 | 说明 |
|------|------|------|
| level | 'rich' \| 'fallback' \| 'none' | §2.3 降级矩阵判定 |
| profile | string \| null | 激活 profile 名（快照归属；null=纯引擎态） |
| domains | domain-row[] \| null | 域清单表行（rich 且 domain-model 命中） |
| aggregates | aggregate[] \| null | 聚合根清单（两源合并；无则 null） |
| storage | { kind: 'ddl'\|'mapping'\|'none', tables: table[], mappingText: string } | 库表呈现（ddl/mapping 可并存，kind 主形态） |
| archTree | tree-node[] \| null | business-arch 领域树（fallback 主形态；rich 态折叠呈现） |
| funcTree | tree-node[] \| null | function-list 功能清单树 |
| boards | board[] | 复用 index-board 返回（title/path/modules…原形透传） |
| sources | { domainModel?: string, dataModel?: string, businessArch?: string, functionList?: string } | 命中源文件的项目内相对路径（查看原文深链用） |

### 子对象

| 对象 | 字段 |
|------|------|
| domain-row | context / layer / aggregates / responsibility / related（string，缺列空串） |
| aggregate | name / domain / verdict / fields（截 120 字）/ note |
| table | name（DDL 表名或 ### 标题）/ ddl（CREATE TABLE 全文） |
| tree-node | depth（2=领域级，3=子域级）/ title |
| board | docs.indexBoard 原形：{ title, path, pipeline[], modules[{name, domain, stages{}, gates{}}] } |

## 2. 行为细则

1. **项目不可读**（root 失效）：走既有 projectAction 404 口径（与 /doc 等一致），不出领域语义错误。
2. **单源解析异常**：该源字段置 null、sources 不带该项；level 按存活源重判——**端点恒 200**。
3. **未激活/无 workspace**：level='none'，archTree/funcTree/aggregates/domains/storage.tables 均空、
   boards 仍返回（engine/INDEX.md 板可能在）。
4. **路径安全**：文件发现限于 `profiles/<active>/` 前缀 + 深度上限（withinDir containment，与 docs.js 同防线），
   sources 返回的是白名单内相对路径，可直接喂 GET /doc。

## 3. 前端消费映射（FR ↔ 契约）

| FR | 消费字段 |
|----|---------|
| FR-M1 | level=rich → domains 表格；fallback → archTree 树（funcTree 次面板） |
| FR-M2 | aggregates 卡片列表（domain 分组排序） |
| FR-M3 | storage.kind=ddl → 表卡折叠 DDL；mapping → mappingText 段落 |
| FR-M4 | boards → 每板一组模块卡（chips 复用既有样式） |
| FR-M5 | sources.* → store.pendingDoc 深链 |
