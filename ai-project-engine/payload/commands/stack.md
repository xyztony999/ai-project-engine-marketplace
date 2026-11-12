---
description: 引擎技术栈管理 — 列出/创建/纳管/修改/移除技术栈 profile（本地 ↔ ai-project-engine 引擎仓）。
---

# /stack

管理引擎的技术栈 profile（type=techstack）。栈契约：`{engine.doc.extension-guide}` §4；Profile 契约：`{engine.doc.profile-spec}`。技术栈的**分发事实源是引擎仓**（ownership.engine 登记 → 随插件分发）；项目仓内的本地栈可纳管上来。

用法：
- `/stack list` — 本地栈 + 引擎随发栈合并视图（bundled 标记 / 分发登记 / 链内占用）
- `/stack create <name>` — 无栈项目：分析项目本体 → 引擎仓创建新栈并纳管（生成式）
- `/stack adopt <name>` — 项目内已有栈 → 纳管至引擎仓（move：原件归档，单一事实源）
- `/stack edit <name>` — 引擎仓内的栈：会话式修改（生成式）
- `/stack forget <name>` — 引擎仓移除纳管（归档不删除）

## 确定性子命令 → 委托 engine-cli

`list` / `adopt` / `forget` 为确定性操作，已代码化。**执行方式：运行对应子命令并解读输出，禁止手工搬运目录/改写 engine-manifest**（幂等、排除清单、归档与原子性由工具保证）：

| 命令 | 运行 |
|------|------|
| `/stack list` | `node {engine.cli} stack list --json` |
| `/stack adopt <name>` | `node {engine.cli} stack adopt <name> --json`（链内占用返回 `status: refused` → 先引导 `/profile off` 再重试） |
| `/stack forget <name>` | `node {engine.cli} stack forget <name> --json`（同上占用拒绝） |
| create 的骨架步骤 | `node {engine.cli} stack scaffold <name> --title <标题> --layers <backend\|frontend,...> --env <VAR,...> --json`（引擎仓槽位化骨架 + ownership 登记，新建即 check PASS） |

解读纪律：
- 退出码：`0` 成功 · `2` refused（链内占用，reason 有指引）· `3` 用法/E-STK 错误
- adopt 成功要点：`movedTo`（引擎仓落点）/ `archivedTo`（项目仓 .archived/ 备份）/ `check.verdict`；**原 depends 与 `use --stacks` 引用不变**（引擎随发栈回退自动生效），提示用户重启会话
- E-STK 错误码：4 非法/非 techstack · 5 引擎根未定位或即引擎仓自身 · 6 引擎仓同名冲突 · 7 forget 目标不存在 · 8 引擎清单缺 ownership.engine

## create <name>（生成式，LLM 执行——分析 + 填充，一步可用）

**前置**：`/stack list` 确认项目无同名本地栈、引擎仓无同名栈；名称 `^[a-z][a-z0-9-]{1,31}$`。

**第一段 · 项目本体分析**（读项目，不臆测）：
1. 依赖清单：package.json / pom.xml / build.gradle / go.mod / requirements.txt 等 → 语言与框架矩阵及版本
2. 构建与运行：scripts / Makefile / CI 配置 → build.command、模块模式（`{service}` 单体 or `{service}-core` 多模块）
3. 目录结构：分层特征（src 布局/路由组织/ORM 用法）→ 编码规则与规约的生长点
4. 环境依赖：代码根定位方式（env 变量名）→ requires_env
5. 汇总为**栈画像**（layers / build / requires_env / 规约要点 / 编排 agent 形态），逐项与用户确认（选择题），不允许静默假设

**第二段 · 骨架（确定性）**：按确认结果运行 `stack scaffold`（引擎仓 + ownership 登记）。

**第三段 · 实质填充（会话，按栈契约四件套）**：
1. `stack.codegen`：编排 agent（参考引擎仓既有后端栈编排 agent 📎 node-nestjs-mongo 的任务分解形态，按本栈技术替换实现细节）+ specs 技能（D3 规约，backend 栈含 api_spec）
2. `stack.validation.rules`：本栈 Gate 2 等价规则集（CRITICAL/WARNING 分级，可 grep 的检查方法）
3. `stack.build`：backend 栈编译验证命令（含 `{module}` 占位）
4. 纪律：正文**槽位化**（`{profile}` 等占位，禁项目/公司专名——ER-01/02，C-09 门禁）；复用 scaffold 的目录与 assets 声明，不另起结构

**收口**：`node {engine.cli} check <name> --root {engine.root} --json` 全绿 → 报告（栈画像/资产清单/check 结果/下一步：`use --stacks <name>` 试用，验收口径=extension-guide §4：/design D3 采用新栈规约、/feature 由新栈 agent 执行）。

## edit <name>（生成式，LLM 执行）

1. 定位：引擎根 `{engine.root}`（解析见 engine-rules.md「引擎根解析」）下 `profiles/<name>/`；不存在 → 提示 `/stack list` 核对（bundled 栈都在引擎仓）
2. 通读：profile.yaml + 资产树（agents/rules/skills 全量），列出**可编辑面**让用户选择修改目标（规约/规则/编排流程/清单字段）
3. 修改：按 02-profile-spec §2.3 契约与用户意图编辑；**槽位纪律同 create**（禁项目专名；示例标 📎）
4. 收口：`node {engine.cli} check <name> --root {engine.root} --json`；manifest 字段变更需提示受影响面（激活中的项目需 `sync`/重启会话）

## adopt 场景补充（项目内已有栈）

adopt 前先 `/stack list --json` 确认 `source: local` 且不在链内；链内先 `/profile off`。adopt 后项目仓原件在 `.archived/profiles/<name>-<时间>/`（回退路径：手工复制回去即可恢复本地态）。引擎仓侧的后续修改走 `/stack edit`。
