# /profile kb — 02 命令契约

| 属性 | 值 |
|------|-----|
| 模块 | kb-bootstrap |
| 版本 | v1.0 |
| 状态 | 稳定 |
| 日期 | 2026-08-18 |
| 前置 | 01 机制设计；挂载 08-profile-command-spec 命令族 |

---

## 1. 命令定义

```
/profile kb <name> --from <材料路径|--text "粘贴文本"> [--stack 栈1,栈2]
```

| 参数 | 必填 | 说明 |
|------|------|------|
| `<name>` | ✅ | 目标 profile 名，`^[a-z][a-z0-9-]*$` |
| `--from` | ✅（与 --text 二选一） | 材料：文件 / 目录 / 多路径逗号分隔；仅接受 .md/.txt |
| `--text` | ✅（与 --from 二选一） | 会话内粘贴材料（口述/碎片） |
| `--stack` | ⬚ | profiles/<name> 不存在时自动执行 create 骨架所需；已存在则忽略 |

**生命周期位置**：`create（骨架）→ kb（本命令，可重复）→ check → use → design`；kb 是 create 与 check 之间**可重复执行**的知识填充阶段。

## 2. 执行序列

```
1. 校验：名称合法；profiles/<name> 存在，或给出 --stack 则先跑 create 骨架
2. 摄取：材料盘点（§00 FR-K1）→ 登记/更新 source-index → 阈值判定（不足→K-02）
3. 生成：按 01 §3 映射表提取 → 四类 knowledge + INDEX.md 模块 + conventions 草稿
   合并策略按 01 §5 三态（覆盖/保护/追加+冲突清单）
4. 收口：开放问题逐个澄清（01 §6）→ ADR 回填；假设清单呈现
5. 报告：汇总（生成统计/冲突裁决记录/剩余假设/挂起问题）+ 下一步指引
```

## 3. 产物清单与 Schema

```
profiles/<name>/
├── knowledge/
│   ├── source-index.md            # 新增：材料登记表 + 假设汇总表（kb 溯源中枢）
│   ├── business-concepts/index.md # 格式=03 §2 表；头部 kb-generated 元数据注释
│   ├── design-decisions/index.md  # ADR 表（含澄清过程落地的决策）
│   ├── service-pool/index.md      # 选择服务池索引
│   └── architecture-choices/index.md # 领域划分表 + 栈版本表
└── workspace/
    ├── INDEX.md                   # modules 登记（status: todo，schema 同 07 §2.5）
    └── 01-solution/common-spec/   # enum_pool / select_pool 草稿（条目标 status: draft）
```

**source-index.md 结构**：

```markdown
# 知识来源索引（kb 生成）
## 材料登记
| 材料 | 类型 | 摄入日期 | 覆盖维度 | 备注 |
## 假设汇总
| 编号 | 假设内容 | 影响范围 | 复核状态 |
```

**约束**：
- 四类 index 表结构不变（C 系列直接校）；仅允许头部 HTML 注释 + 行内 `⚠️假设` 标记
- conventions 草稿条目标 `status: draft`，与流水线正式写入的条目区分（D1/D3 读写时 draft 条目视为候选，正式定稿后去标）
- INDEX.md 模块登记只新增 `status: todo` 条目，不动已有模块

## 4. 与 check / use 的衔接

| 环节 | 衔接 |
|------|------|
| /profile check | 沿用 C-01~C-10；**新增 C-11（WARN）**：source-index 假设表中存在未复核（复核状态≠已确认）条目 → 列出清单提示复核，不阻断 |
| /profile use | 无变化；激活报告顺带提示"知识来自 kb 生成，N 条假设未复核" |
| /design D0 | 0.2 匹配已有架构时，kb 生成的 business-concepts 即匹配源；D0 照常执行（KB 不替代单需求澄清） |

## 5. 错误码

| 码 | 场景 | 提示 |
|----|------|------|
| K-01 | --from 路径不存在 / 非 md-txt / 空目录 | 列出无效路径与原因；建议材料形态（00 §2） |
| K-02 | 可提取信息低于最小阈值（01 §2） | 报告缺什么维度（对象/角色/流程），不生成半成品 |
| K-03 | profiles/<name> 不存在且未给 --stack | 提示先 /profile create 或补 --stack |
| K-04 | 名称非法 / 与现有栈同名冲突 | 同 E-01 语义 |

## 6. 幂等性

- 重复执行 = 增量合并（01 §5），产物只会增长不会丢失人工内容
- 生成元数据注释（日期/sources/assumptions/open 计数）每跑刷新，作为快照依据
- 挂起的开放问题在下次执行时优先继续（source-index 假设表状态延续）

## 更新记录

| 版本 | 日期 | 更新说明 |
|------|------|---------|
| v1.0 | 2026-08-18 | 初始版本：命令定义、执行序列、产物 schema、C-11 衔接、K-01~04、幂等 |
