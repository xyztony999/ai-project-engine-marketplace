# engine-gui 领域视图 — 01 架构设计（D1）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-11-04 |
| 输入 | [00-requirement-clarification.md](00-requirement-clarification.md) |
| 纪律 | core.js 零变更；解析均为只读派生，单源失败不阻断整视图 |

## 1. 分层与新增件

```
engine/gui/
├─ lib/domains.js          ★新增：领域快照解析器（纯函数，bindCore 同 docs.js 模式）
├─ server.js               ＋1 路由：GET /api/projects/:id/domains
├─ src/components/DomainsSection.vue   ★新增：领域视图分区（四面板）
├─ src/views/DetailView.vue            ＋接线（分区插入 + mini-nav 锚点）
├─ src/components/DocsSection.vue      −状态板按钮/函数（并入领域视图）
├─ src/store.js             ＋pendingDoc 协调位（查看原文深链）
└─ test/domains.test.js     ★新增：解析器/端点测试（夹具三态）
```

不触碰：core.js、docs.js（indexBoard 原样复用）、其余分区。

## 2. 解析架构（lib/domains.js）

### 2.1 源发现（按文件名，深度受限）

激活 profile（core.readActivation → settingsActive）后，在其 `profiles/<name>/` 下按名收集：

| 源 | 发现规则 | 供给面板 |
|----|---------|---------|
| domain-model | 递归找 `domain-model.md`（限 `workspace/` 前缀，≤4 层） | FR-M1 域表 / FR-M2 聚合根 / FR-M3 存储映射 |
| data-model | `data-model*.md`（同上） | FR-M2 聚合持久映射 / FR-M3 DDL |
| business-arch | `**/business-arch.md` | FR-M1 降级树 |
| function-list | `**/function-list.md` | FR-M1 降级补充 |
| INDEX | 复用 docs.indexBoard（engine + 激活 profile 两板） | FR-M4 模块进度 |

按名而非按 manifest.workspace 槽位：老项目目录形态不一（02-detailed/prd vs api 平铺），文件名是唯一稳定锚。

### 2.2 解析策略（表头关键字定位，宽容容错）

- **域清单表**：domain-model 中标题含「业务域清单」的节内首个 md 表；按表头关键字映射列
  （上下文→context、领域分层→layer、聚合根→aggregates、职责→responsibility、关联→related），缺列置空。
- **聚合根**：全文档对象清单表（表头含「对象」且含「建模判定」或「归属」）中判定列含「聚合根」的行
  → {name, domain=归属列, verdict=判定列, fields=字段列截断, note=末列}；data-model「聚合与持久映射」表同法并入。
- **存储映射**：domain-model 中「存储映射」起始的段落文本（至下个标题）；DDL：data-model 中
  ```sql 代码块内 CREATE TABLE 抓表名 + 块前最近 `###` 标题，成 {name, ddl}。
- **领域树**：business-arch 中「业务架构」部分（第二部分起）的 `###/####` 标题 → {depth, title}[]，深度截 3 层；
  function-list 同法出功能清单树。
- **任何单源解析异常**：该源置 null 并继续（视图降级呈现），绝不让整端点失败。

### 2.3 降级矩阵（level 判定）

| level | 条件 | 面板组合 |
|-------|------|---------|
| rich | domain-model 或 data-model 命中 | 域表/聚合根/库表 + 模块进度（business-arch 树折叠收起） |
| fallback | 两者皆无但有 business-arch | 领域树 + 功能清单 + 模块进度 |
| none | 无激活 profile 或 workspace 缺失 | 空态（提示设计文档未生成） |

## 3. 数据流

```
DetailView → DomainsSection → GET /domains → server → domains.snapshot(root)
                                                 └→ docs.indexBoard(root)（模块板）
查看原文：DomainsSection → store.pendingDoc = path → DocsSection watch → openDoc + scrollIntoView
```

单请求全量（面板不各自拉取）；快照为请求时解析，不缓存（与 doctor/overview 同口径，成本可忽略）。
