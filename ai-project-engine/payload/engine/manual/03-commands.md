# 03 命令手册

> AI 会话里的全部斜杠命令 + 终端 engine-cli 速查。每条：用途 / 前置 / 要点 / 常见错误。

## 斜杠命令总表

| 命令 | 一句话 | 详情节 |
|------|--------|--------|
| `/profile <子命令>` | profile 生命周期（列出/创建/校验/激活/摘除/知识冷启动/重挂载） | §1 |
| `/design <模块或需求>` | 只跑设计 D0-D4 + Gate 1，不生成代码 | §2 |
| `/pipeline <模块或需求>` | 端到端：设计 → 代码 → 双门控 → 交付 | §3 |
| `/feature` | 只跑后端代码生成 B1-B7（按激活栈的编排 agent） | §4 |
| `/validate` | 只跑 Gate 2 验收，出报告 | §5 |
| `/stack <子命令>` | 技术栈管理（列出/创建/纳管/修改/移除） | §6（详见[第 6 章](06-stacks.md)） |

## §1 /profile

| 子命令 | 类型 | 说明 |
|--------|------|------|
| `list` | 确定性 | 全部 profile 与激活链（`*`激活业务 `+`链内栈 `#`引擎随发） |
| `create <name> [--stack a,b]` | 生成式 | 生成业务 profile 骨架（知识库四目录 + 工作区模板） |
| `kb <name> --from <材料>` | 生成式 | 知识库冷启动：拿需求文档/痛点清单生成知识四类（可增量重复） |
| `check [<name>]` | 确定性 | 契约校验 C-01~C-11；有 FAIL 禁止激活 |
| `use <name>` / `use --stacks a,b` | 确定性 | 激活 / 组合激活（幂等；完成需重启会话） |
| `off` | 确定性 | 摘除，回纯引擎态 |
| `sync` | 确定性 | copy 模式重新同步挂载 |

要点：确定性子命令实际是 `engine-cli` 在跑——**以工具输出为准，不要手工改挂载文件**。

## §2 /design

- **前置**：已激活 profile（未激活会引导 `/profile use`）
- **双轨**（ZCode）：启动时选择题——工作流模式（后台执行、阶段看板、Gate 暂停确认）或会话模式（行为同历史）。非 ZCode 只有会话模式
- **产物**：D1 三文档（business-arch / application-arch / 功能清单）→ D2 PRD+领域模型 → D3 API 文档（按栈规约）→ D4 PageSpec；Gate 1 报告
- **会自动做**：每阶段归档即写 `INDEX.md`；领域架构有变时自动刷新 doc-center.json（领域视图数据）
- D1-D4 方法论在 design 技能的分册里按需加载，无需手动指定

## §3 /pipeline

- **输入**：模块名（增量/续跑）或需求一句话（冷启动）
- **启动模式自动判定**：模块不在 `INDEX.md` → 冷启动；有 todo 阶段 → 断点续跑；全完成但有变更 → 增量（按变更类型映射只跑受影响阶段）
- **执行方式**按**执行注册表**（引擎默认 → profile `execution:` 覆盖 → 启动时确认可改）：每个阶段可配会话内 / 子代理委派 / 工作流
- Gate 处暂停等确认；完成后输出交付报告（各阶段状态/门控结果/覆盖率）
- ZCode 工作流模式细节见[第 7 章](07-workflows.md)

## §4 /feature

- **前置**：激活链含 backend 栈
- 流程：读 `{ws.api}` 设计文档 → 栈编排 agent 生成任务清单（tasks.md）→ 逐任务生成 SQL/Entity/Service/Controller/测试
- 断点续跑：任务清单记录每个任务状态，随时「从 T{n} 继续 / 重跑 / 跳过」

## §5 /validate

- Gate 2：按激活链组装规则（引擎 GR ⊕ 栈规则 ⊕ 业务规则）扫描代码 + 编译验证 + 前后端契约对齐
- 报告落 reports 目录，带严重级别与文件定位；`/feature` 收尾会自动调用

## §6 /stack（速查，详见第 6 章）

`list` / `create <name>`（分析项目→引擎仓建栈）/ `adopt <name>`（项目内栈纳管进引擎仓）/
`edit <name>`（会话修改引擎仓内的栈）/ `forget <name>`（移除纳管）。

## engine-cli（终端）

入口：`node <引擎根>/engine/cli/bin/engine-cli.js`（插件内同路径；下称 `engine-cli`）。
通用：`--root <项目仓>` 多仓操作、`--json` 机器可读、退出码 `0` PASS / `1` WARN / `2` FAIL / `3` 用法错误。

| 命令 | 用途 |
|------|------|
| `list` / `doctor` | profile 清单 / 激活态对账（D-01~D-14，排障首选） |
| `check [<name>]` | 契约校验（同 /profile check） |
| `use <name>` · `use --stacks a,b [--with <业务>]` · `off` · `sync` | 激活态管理 |
| `doccenter [<name>] [--force]` | 按最新设计文档再生成 doc-center.json（领域视图数据源；手工编辑过的默认跳过） |
| `stack <list\|scaffold\|adopt\|forget>` | 技术栈确定性操作（第 6 章） |
| `pack [--target payload\|zcode\|claude\|codex\|market\|all]` | 打包插件（维护者用，第 8 章） |

## 错误码速查

| 前缀 | 域 | 常见 |
|------|----|------|
| D-xx | doctor 对账 | D-01 状态不一致 · D-14 清单无效 |
| C-xx | 契约校验 | C-09 引擎纯净性（正文出现项目专名） |
| E-xx | use/激活 | E-02 无激活 · E-06 冲突 · E-07 缺环境变量 |
| E-STK-x | 栈管理 | 4 非法/非栈 · 6 引擎仓同名 · 占用 refused |
