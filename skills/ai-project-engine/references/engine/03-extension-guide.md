# 03 — 接入指南（Extension Guide）

> 新业务项目 / 新知识库 / 新技术栈的接入路径。

## 1. 新业务项目接入（七步，目标 ≤1 人日）

| 步 | 操作 | 完成标志 |
|----|------|---------|
| 1 | `/profile create <name> --stack {栈名,…}（默认全部技术栈）` | 骨架生成（清单见 engine/07-profile-command-spec.md §2） |
| 2 | 填 knowledge/（二选一）：**有原始材料**（需求文档/痛点/访谈）→ `/profile kb <name> --from <材料>` 冷启动生成，缺口走开放问题澄清；**无材料** → 按下节规范手填 | 四类 index.md 非空（kb 路径另需假设复核，见 C-11） |
| 3 | 填 slots：表前缀/脚手架参数（share_repo/package_root/service_prefix） | profile.yaml 无占位符残留 |
| 4 | 初始化工作区：INDEX.md 登记首批模块 | C-10 校验过 |
| 5 | `/profile check <name>` 修复至无 FAIL | check PASS |
| 6 | `/profile use <name>` + 重启会话 | 激活报告无告警 |
| 7 | `/design "首个模块需求"` 试跑 D0 | D0 澄清问题引用新业务术语（知识注入生效） |

## 2. 知识库编写规范（四类知识）

| 类 | 必须回答的问题 | 粒度 | 反例 |
|----|--------------|------|------|
| business-concepts | 有哪些业务对象/单据？状态如何流转？有哪些角色？ | 每对象一节：定义+英文+关键字段+状态机 | 只贴需求原文 |
| design-decisions | 本项目拍过哪些板？（业务向 ADR） | 每决策：背景/决策/影响 | 把栈级通用决策抄进来 |
| service-pool | 前端选择器要哪些外部数据源？ | 每条：标识/路径/所属域/返回结构 | 与 workspace select_pool 重复维护（knowledge 存索引，明细在 workspace conventions） |
| architecture-choices | 领域怎么划分？用哪个栈版本？ | 领域表+版本表 | — |

**总量纪律**：knowledge 全量 ≤ CLAUDE.md 注入预算，超出部分下沉 workspace、knowledge 只留索引。

## 3. slots 设计指引

**slots 是什么**：manifest 中的自由键值区，承载"引擎/栈需要消费、但本质是项目参数"的值。归属判定：

| 问题 | 归属 | 示例 |
|------|------|------|
| 是**机器/流水线消费的参数**（生成 DDL、脚手架命名）？ | slots | `table_prefixes`、`scaffold_overrides` |
| 是 **AI 的业务认知**（读后改变理解）？ | knowledge | 单据状态机、角色体系 |
| 是**随项目演进的长文档**（流水线读写）？ | workspace conventions | 枚举池、选择服务池 |

**保留名**（引擎与栈识别）：`table_prefixes`、`scaffold_overrides`（支持 `{profile}` 占位）。其余键由业务自定义，仅供本业务 skill/rules 引用（`{slots.<key>}`）。

**规则**：① 命名小写下划线；② 值必须是短参数（标量/小字典），**禁止**塞长文本业务规则；③ 引擎 skill 只允许引用保留名。

**反例**：把表前缀写死在 rules 文本里（应 slots 化）；把角色权限映射塞进 slots（应进 knowledge/design-decisions）。

## 4. 新技术栈接入契约

新栈 profile 必须提供：
1. `profile.yaml` 按 02-profile-spec.md §2.3 声明（layers/requires_env/build/codegen/validation）
2. `stack.codegen`：编排 agent + specs（+ backend 栈的 api_spec）
3. `stack.validation.rules`：本栈 Gate 2 等价规则集（CRITICAL/WARNING 分级）
4. backend 栈另需 build 命令；scaffold 可选（含 `params` 默认值，`{profile}` 占位）
5. 元数据字段（引擎 C-01 里可选、出现时校验格式；栈仓校验必填）：`profile.description`（1..200 字符）、`profile.author`（1..80 字符）、`profile.maintainers`（字符串数组，可选）、`profile.version`（`x.y.z`）、`profile.tier`（`official` \| `community`）、`stack.min_engine`（`x.y.z`，最低引擎版本）。本地自建栈由 `stack scaffold` 写入 `version: 0.1.0` 与可选 `author`，其余字段可稍后补

参考实现：独立栈仓 [`ai-project-engine-stacks`](https://github.com/xyztony999/ai-project-engine-stacks) 的 `stacks/<name>/`（如 `stacks/node-nestjs-mongo/`，📎）；装进本地栈库后在 `%USERPROFILE%/.ai-project-engine/stacks/<name>/`。**验收口径**：新栈 profile 激活后，/design 产出的 D3 文档采用新栈规约、/feature 由新栈 agent 执行。

### 4.1 栈的归属与纳管（/stack）

技术栈的**分发事实源是独立栈仓** `ai-project-engine-stacks`（公开，MIT）+ 本机**本地用户栈库**（`%USERPROFILE%/.ai-project-engine/stacks/`）；引擎仓与插件不再携带任何栈（`engine-manifest.json` 不再登记 `profiles/<栈>/`）。要贡献官方/社区栈：在栈仓新增 `stacks/<name>/`，按栈仓 [CONTRIBUTING.md](https://github.com/xyztony999/ai-project-engine-stacks/blob/main/CONTRIBUTING.md) 补元数据（见上第 5 条），跑 `node scripts/build-index.mjs` 后开 PR；栈仓 CI 的 `validate` 与 `engine-contract`（用真实 `engine-cli check` 校验）都绿才合并。`/stack` 命令族（`engine-cli stack`）管理本地归属：

- **search / install / update**：从栈仓 `index.json` 找栈并下载到本地栈库（逐文件校验 `size`/`sha256`、原子换入、幂等不降级、校验 `min_engine`）；`update` 只更新官方/社区栈，跳过本地自建与旧版内置
- **create**：无栈项目经本体分析在**本地栈库**建新栈（`stack scaffold` 骨架 + 会话填充；不写引擎根、不改 `engine-manifest.json`）
- **adopt**：项目仓内本地栈 → 本地栈库（**move 语义**：原件移入项目仓 `.archived/profiles/<name>-<时间>/` 备份；depends / `use --stacks` 引用不变，本地栈库回退自动生效；链内占用的栈先 `/profile off`；库内同名 → E-STK-6）
- **edit**：只改本地栈库里的自建栈（改后库上下文 check 收口）；官方/社区栈本地只读，要改就自建新栈或去栈仓贡献
- **remove**：从本地栈库真删（确认后 `--yes`；被项目引用拒绝并列出项目；旧版内置 legacy 不可删；`forget` 为弃用别名）

## 5. 历史项目恢复

- **case-alpha**（历史归档业务，设计阶段产物）：自归档来源导出 `case-alpha/design-output` → 内容迁 `profiles/case-alpha/workspace/`（目录对齐 stages 槽位）→ 补 profile.yaml（backend/frontend 置 todo）→ check → use。
