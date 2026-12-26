---
description: 引擎技术栈管理 — 列出/搜索/安装/更新/新建/纳管/修改/移除技术栈 profile（独立栈仓 + 本地用户栈库）。
---

# /stack

管理引擎的技术栈 profile（type=techstack）。栈契约：`{engine.doc.extension-guide}` §4；Profile 契约：`{engine.doc.profile-spec}`。技术栈的**分发事实源是独立栈仓 `ai-project-engine-stacks` + 本地用户栈库**（默认 `~/.ai-project-engine/stacks/`，Windows `%USERPROFILE%\.ai-project-engine\stacks\`）：引擎与插件不再预装任何栈，按需安装；项目仓内的本地栈可纳管进本地栈库。

用法：
- `/stack list` — 项目本地栈 + 本地栈库（`+`）+ 旧版内置（`#`）合并视图（来源/版本/链内占用/项目使用）
- `/stack search [关键词]` — 搜技术栈广场（栈仓 `index.json`）
- `/stack install <name>` — 从栈仓下载到本地栈库（幂等、不降级、校验 `min_engine`）
- `/stack update [name]` — 更新已装官方/社区栈（省略 name 更新全部；本地自建与旧版内置跳过）
- `/stack create <name>` — 无栈项目：分析项目本体 → 本地栈库建骨架 → 会话填充（生成式）
- `/stack edit <name>` — 本地栈库内自建栈的会话式修改（官方/社区栈本地只读，引导自建或去栈仓贡献）
- `/stack adopt <name>` — 项目内已有栈 → 纳管至本地栈库（move：原件归档，单一事实源）
- `/stack remove <name>` — 从本地栈库真删（执行前必须向用户确认，CLI 带 `--yes`；被项目引用拒绝）

`forget` 已弃用：`/stack forget <name>` 等同 `/stack remove <name>`（同样要确认，输出带弃用提示）；请改用 `/stack remove`。

## 确定性子命令 → 委托 engine-cli

`list` / `search` / `install` / `update` / `remove` / `adopt` / `scaffold` 为确定性操作，已代码化。**执行方式：运行对应子命令并解读输出，禁止手工搬运目录、手改 `installed.json` 或改写 `engine-manifest`**（幂等、校验和、原子换入、崩溃恢复、关联校验由工具保证）：

| 命令 | 运行 |
|------|------|
| `/stack list [--root <项目仓>]` | `node {engine.cli} stack list --json [--root <项目仓>]` |
| `/stack search [关键词]` | `node {engine.cli} stack search [关键词] --json` |
| `/stack install <name>` | `node {engine.cli} stack install <name> --json`（`--stack-version <v>` 只认 index 当前版本；不等 → E-STK-10） |
| `/stack update [name]` | `node {engine.cli} stack update [name] --json` |
| `/stack remove <name>` | 先向用户确认 → `node {engine.cli} stack remove <name> --yes --json`（可加 `--root <项目仓>` 把该项目纳入关联校验） |
| `/stack adopt <name>` | `node {engine.cli} stack adopt <name> --root <项目仓> --json`（链内占用返回 `status: refused` → 先引导 `/profile off` 再重试） |
| create 的骨架步骤 | `node {engine.cli} stack scaffold <name> --title <标题> --layers <backend\|frontend,...> --env <VAR,...> --json`（本地栈库槽位化骨架，写 `installed.json` 的 `source: local` / `version: 0.1.0`，新建即 check PASS） |

解读纪律：
- 退出码：`0` 成功（含 `already-installed` / `up-to-date` / `mixed` / `removed`）· `2` 拒绝或运行失败（`status: refused` / E-STK-11/12/13/14）· `3` 用法/参数/目标错误（其余 E-STK、缺 `--yes`）
- `--json` 下所有错误（用法、库、下载、拒绝）都在 stdout 输出 `{ok:false,error:{code,message}}`；文本模式错误在 stderr
- `list` / `search` / `install` / `update` / `remove` / `scaffold` 不要求项目根（可在任意 cwd 运行）；`--root` 只提供可选项目上下文（`list` 的 `inChain`/`usedByProjects`、`remove` 的额外关联项目），无效也只产生 `warnings`；`adopt` 必须给合法 `--root`
- `remove` 被引用时返回 `{status:'refused', code:'E-STK-13', projects:[{id,root,note,why}], warnings:[...]}`：把阻止项目（按 `note` 或 `root`、原因 `active|depends|mounts`）转述给用户，先到这些项目解除关联（取消勾选/摘除/`/profile off`）再删
- `adopt` 成功要点：`movedTo`（本地栈库目录）/ `archivedTo`（项目仓 `.archived/profiles/` 备份）/ `check.verdict`；**原 depends 与 `use --stacks` 引用不变**（本地栈库回退自动生效），提示用户重启会话
- `install` / `update` 成功带 `usedBy` 时，提示关联项目到项目里 `sync` 后生效

## 缺栈排障（第一类排障）

`doctor` 的 D-05/D-08、`check` 的 C-03、`sync` 的 `partial` 或客户端缺栈提示报「栈找不到」时：

1. `/stack search <关键词>` 确认栈仓里有没有这个栈（`--json` 看 `name`/`version`/`installed`/`updateAvailable`/`minEngineVerdict`）
2. 向用户说明缺哪个栈，**用户确认后**执行 `stack install <name> --json`
3. 回到项目侧 `sync` 或重新应用激活（`/profile use ...`）

AI 会话不自行联网安装；用户没确认前不下载。不要手改 `installed.json` 或直接拷目录充数（来源标记、校验和、崩溃恢复都由 CLI 保证）。

## 错误码表（E-STK-1~15）

| 码 | 含义 | 退出 | 处置 |
|----|------|------|------|
| E-STK-1 | 仅 scaffold：本地栈库已有同名栈 | 3 | 换名或先删除本地同名栈 |
| E-STK-2 / E-STK-3 | 栈名非法 / 分层或环境变量非法 | 3 | 按提示改参数 |
| E-STK-4 | 名字非法 / 非 techstack / adopt 源不存在 / 对本地自建栈 update / 对旧版内置栈 update 或 remove | 3 | 看 `/stack list` 核对来源与名字 |
| E-STK-5 | 引擎根未定位（读引擎版本做兼容判断时只记警告，不阻断） | 3 | 一般无需处理 |
| E-STK-6 | 本地栈库同名写入冲突（install 遇本地自建栈同名 / adopt 库内同名） | 3 | 换名或先删除本地栈 |
| E-STK-7 | 本地栈库没有这个栈（update/remove） | 3 | 先安装；`/stack list` 查看 |
| E-STK-8 | 本地栈库元数据 `installed.json` 损坏或不可写 | 3 | 按提示修复/删除该文件后重试 |
| E-STK-9 | 本地栈库路径/锁/写权限不可用（含 `APE_STACKS_DIR` 非法、操作进行中） | 3 | 稍后重试；检查目录权限 |
| E-STK-10 | 技术栈广场没有该栈，或 `--stack-version` 不是 index 当前版本 | 3 | `/stack search` 查找；只支持当前版本 |
| E-STK-11 | 下载失败（网络/超时/HTTP 非 2xx，重试一次后） | 2 | 检查网络后重试 |
| E-STK-12 | 内容校验失败（index schema/路径/大小/隐藏文件/sha256） | 2 | 稍后重试；栈仓维护者核对 index |
| E-STK-13 | 被项目引用，拒绝删除（`status: refused`） | 2 | 按 `projects[]` 解除关联再删 |
| E-STK-14 | `stack.min_engine` 不满足（当前引擎版本过低） | 2 | 升级客户端或插件 |
| E-STK-15 | 删除缺确认（缺 `--yes` / API 缺 `yes:true`） | 3 | 先向用户确认，再带 `--yes` 重跑 |

## create <name>（生成式，LLM 执行——分析 + 填充，一步可用）

**前置**：`/stack list --root <项目仓>` 确认项目无同名本地栈、本地栈库无同名栈；名称 `^[a-z][a-z0-9-]{1,31}$`。

**第一段 · 项目本体分析**（读项目，不臆测）：
1. 依赖清单：package.json / pom.xml / build.gradle / go.mod / requirements.txt 等 → 语言与框架矩阵及版本
2. 构建与运行：scripts / Makefile / CI 配置 → build.command、模块模式（`{service}` 单体 or `{service}-core` 多模块）
3. 目录结构：分层特征（src 布局/路由组织/ORM 用法）→ 编码规则与规约的生长点
4. 环境依赖：代码根定位方式（env 变量名）→ requires_env
5. 汇总为**栈画像**（layers / build / requires_env / 规约要点 / 编排 agent 形态），逐项与用户确认（选择题），不允许静默假设

**第二段 · 骨架（确定性）**：按确认结果运行 `stack scaffold`（落本地栈库：`version: 0.1.0`、作者取本机 git user.name；不写引擎根、不改 `engine-manifest.json`）。

**第三段 · 实质填充（会话，按栈契约四件套）**：
1. `stack.codegen`：编排 agent（参考栈仓既有后端栈编排 agent 📎 `node-nestjs-mongo` 的任务分解形态，按本栈技术替换实现细节）+ specs 技能（D3 规约，backend 栈含 api_spec）
2. `stack.validation.rules`：本栈 Gate 2 等价规则集（CRITICAL/WARNING 分级，可 grep 的检查方法）
3. `stack.build`：backend 栈编译验证命令（含 `{module}` 占位）
4. 可选元数据：`profile.description` / `author` / `maintainers` / `version` / `tier` / `stack.min_engine`（格式见 `{engine.doc.profile-spec}` §2.1/§2.3；要贡献到栈仓时这些字段必填）
5. 纪律：正文**槽位化**（`{profile}` 等占位，禁项目/公司专名——ER-01/02，C-09 门禁）；复用 scaffold 的目录与 assets 声明，不另起结构

**收口**：库上下文契约校验全绿（与 `stack scaffold` 返回的 `check` 同口径；项目激活该栈后项目侧 `check <name> --root <项目仓>` 也会按合并清单校验库内资产）→ 报告（栈画像/资产清单/check 结果/下一步：`use --stacks <name>` 试用，验收口径=extension-guide §4：/design D3 采用新栈规约、/feature 由新栈 agent 执行）。

## edit <name>（生成式，LLM 执行）

1. 定位：先 `/stack list --json` 看 `location` 与 `source`；只允许改本地栈库里的**自建栈**（`location: library` 且 `source: local`，目录在 `dir`）。`official`/`community` 本地只读：不要改本地文件，引导用户「新建自建栈」或「去栈仓提 PR 贡献」；`legacy`（旧版内置）只读回退，不在这里改
2. 通读：profile.yaml + 资产树（agents/rules/skills 全量），列出**可编辑面**让用户选择修改目标（规约/规则/编排流程/清单字段）
3. 修改：按 `{engine.doc.profile-spec}` §2.3 契约与用户意图编辑；**槽位纪律同 create**（禁项目专名；示例标 📎）；`.md` 可编辑，`.yaml`/`.json` 只改清单字段
4. 收口：改完做库上下文契约校验（与 `stack scaffold` 返回的 `check` 同口径）；manifest 字段变更需提示受影响面（激活中的项目需 `sync`/重启会话）

## adopt / remove 场景补充

- **adopt**：先 `/stack list --root <项目仓> --json` 确认 `source: local`、`location: project` 且不在链内；链内先 `/profile off`。adopt 后项目仓原件在 `.archived/profiles/<name>-<时间>/`（回退路径：手工复制回去即可恢复本地态）。库内已有同名栈 → E-STK-6。
- **remove**：本地栈库真删（不归档）。执行前必须向用户展示将删除的栈名与来源并用确认对话收口；官方/社区栈删了可从广场重装，本地自建栈删了不可恢复。被项目引用的会被拒绝并列出项目，先解除关联再删；旧版内置栈不在本地库，不能从这里删。
