# engine-stack-market — 10 独立技术栈仓库实施记录（`ai-project-engine-stacks`）

> 📎 **文件级参考示例（demo）声明**：本文是 `engine/design/engine-stack-market/` 的实施记录。文中仓库名与所有者（`xyztony999/ai-project-engine-stacks`、`xyztony999/ai-project-engine`）是公开约定的常量与链接；栈名是本次迁移的真实官方栈名单；正文引用的示例栈名（`demo-stack`）、测试作者（`demo-author`）、临时目录（`<tmp>`）与夹具值为中性示例或占位说明，不指向私有内容。文中不包含任何真实 token、密钥或私有凭据。

| 属性 | 值 |
|------|-----|
| 批次 | engine-stack-market（第二段 · 栈仓库子交付） |
| 设计依据 | `engine/design/engine-stack-market/00-decisions.md`（v1.5）D-SM-2 / D-SM-3 / D-SM-4 / D-SM-5，§0.5-11 |
| 日期 | 2026-12-26 |
| 执行范围 | 只新建并推送独立栈仓 `D:/Project/ai-project-engine-stacks`；引擎仓只写本记录，不做任何 git 写操作 |

## 1. 仓库与提交

- 仓库 URL：<https://github.com/xyztony999/ai-project-engine-stacks>（公开仓，owner `xyztony999`）
- 初始提交：`a3c181b3a7c4bf762d99451e3fac49c54e08a6b2`（短号 `a3c181b`，分支 `main`，提交信息 `feat: 初始化独立技术栈仓库并迁移 15 个官方栈`）
- 本地 clone：`D:/Project/ai-project-engine-stacks`（本仓 `git config core.autocrlf false`，检出与提交不改写行尾）
- 远端核对（`gh repo view xyztony999/ai-project-engine-stacks --json ...` 实跑）：
  - `"visibility":"PUBLIC"`、`"isPrivate":false`、`"isFork":false`、`"isEmpty":false`
  - `"defaultBranchRef":{"name":"main"}`
  - `"licenseInfo":{"key":"mit","name":"MIT License"}`
- 仓库文件：Git 跟踪 105 个 = 栈文件 96 个（`stacks/<15 栈>/**`）+ 仓库文件 9 个：`LICENSE`、`README.md`、`CONTRIBUTING.md`、`MAINTAINERS`、`index.json`、`scripts/validate.mjs`、`scripts/build-index.mjs`、`scripts/validate.test.mjs`、`.github/workflows/validate.yml`。
- `gh api repos/xyztony999/ai-project-engine-stacks/contents --jq '.[].name'` 实跑：`.github CONTRIBUTING.md LICENSE MAINTAINERS README.md index.json scripts stacks`；`contents/stacks` 列出 15 个栈目录，与 `engine-manifest.json:36-50` 的 15 个 `profiles/<name>/` 名单一致。
- `LICENSE` 从引擎仓 `HEAD:LICENSE` blob 原样复制（1,068 字节，sha256 `a249cef91fc51e7f48dd8523239851d7a5169425ec10885add5fac1a137c64c4`，MIT，`Copyright (c) 2026 Xinyi Zhang`）。
- `README.md` 含 **License: MIT** 与 **validate CI** 两枚徽章（分别指向 `LICENSE` 与 `.github/workflows/validate.yml`），含「版本与兼容」「元数据字段」「作者与维护者」「index.json 说明」「文件与大小约束」「许可」与英文摘要；`CONTRIBUTING.md` 含新增/更新步骤、命名与槽位纪律（中性示例 + 📎）、PR 审核与 CI、MIT 许可声明；`MAINTAINERS` 登记官方维护者 `@xyztony999` 与社区维护者追加规则。样例与示例栈名均为 `demo-stack` / `demo-author`。

## 2. 15 个官方栈迁移（D-SM-5）

### 2.1 来源与字节口径

- 来源：`git -C D:/Project/ai-project-engine ls-files -s -z profiles` 的 Git 跟踪文件（15 个栈、97 个文件）；逐个用 `git cat-file blob <hash>` 读取 blob 字节写入新仓，不经工作区，避免行尾转换。
- **仅删 1 个文件**：`profiles/vue3-engine/skills/frontend-specs/.gitkeep`（0 字节占位；同目录另有 6 个 `.md`）。本机 gitignored 的 `profiles/.mimosa` 与 `profiles/vue3-engine/.mimosa` 不在 `git ls-files` 中，未复制、未进入新仓。
- 迁移后：15 栈 **96 个文件**（81 个非 `profile.yaml` 资产 + 15 个 `profile.yaml`）；其中 81 个资产文件与引擎仓 Git blob **逐字节相同**（脚本用 `Buffer.equals` 逐文件核对，`bad: 0`）；15 个 `profile.yaml` 除按 D-SM-3 插入 6 行元数据外，原有每一行按原顺序保留（脚本逐行核对；`windows-winui3/profile.yaml` 原 blob 无尾换行，改写后同样不补尾换行）。
- 扩展名分布：81 个 `.md` + 15 个 `.yaml` = 96 个，全部落在白名单 `.md/.yaml/.json`；新仓无隐藏文件、无符号链接、无子模块。

**字节数口径说明（与设计文档的差异，如实登记）**：设计 D-SM-1/4/5 写的迁移基线「96 文件 444,230 字节」是工作区实测值。实际 Git blob 合计为 **444,201 字节**（97 个跟踪文件，含 0 字节 `.gitkeep`）：本地引擎仓 `core.autocrlf=true` 仅把 `profiles/vue3-engine/profile.yaml` 检出成 CRLF（工作区 963 字节，blob 934 字节，差 29 字节），其余 96 个文件工作区与 blob 相同。本次按 Git 跟踪内容（blob）迁移，改写 `profile.yaml` 时保持其原始 LF 行尾；元数据插入后新仓 96 个文件合计 **447,711 字节**（较 444,201 增加 3,510 字节）。

### 2.2 页表：15 栈名单、文件数与元数据

所有 15 栈均补：`profile.author: xyztony999`、`profile.maintainers: [xyztony999]`、`profile.version: 1.0.0`、`profile.tier: official`、`stack.min_engine: 1.2612.3`，以及各自的 `profile.description`（见下表）。其余字段与资产未动。

| 栈 | 文件数 | 迁移后字节 | profile.yaml 字节 | profile.description（≤200 字符） |
|----|-------:|----------:|-----------------:|----------------------------------|
| android-java | 8 | 103,865 | 1,524 | Android 应用栈，适合用 Java 17、XML Views、Material 3、Jetpack 与 Gradle/AGP 构建原生 Android 客户端 |
| dotnet-core | 8 | 32,192 | 1,218 | .NET 共享核心栈，适合用 C# 12、.NET 8、SQLite 与 xUnit 编写可复用核心类库 |
| dotnet-desktop | 7 | 29,144 | 1,243 | .NET 双端桌面栈，适合用 WinUI 3 与 Avalonia UI 构建 Windows 与跨平台桌面客户端 |
| electron-vue3 | 4 | 10,552 | 1,154 | Electron + Vue 3 桌面端栈，适合用 Electron 33、Vue 3.5、ant-design-vue 4.2 与 Vite 5 构建跨平台桌面应用 |
| go-core | 4 | 6,610 | 784 | Go 共用核心与跨平台 CLI 工程栈，适合用 Go 编写的共享领域核心与命令行工具 |
| go-vue3 | 13 | 58,011 | 1,682 | Go + Vue 3 全栈栈，适合用 Go（gin）与 Vue 3（Naive UI、Pinia、Vite）构建单二进制 Web 应用 |
| node-cli | 4 | 10,623 | 1,094 | Node.js CLI 工程栈，适合用 CommonJS 与零依赖方式编写命令行工具并用 node --test 做端到端验证 |
| node-mcp | 4 | 12,496 | 1,630 | Node.js MCP 服务栈，适合用 TypeScript 5、@modelcontextprotocol/sdk 与 zod 构建 MCP stdio 服务 |
| node-nestjs-mongo | 6 | 12,485 | 1,492 | Node.js/NestJS 后端栈，适合用 NestJS 10、TypeScript 5、Mongoose 8 与 MongoDB 构建单服务 API |
| python-fastapi | 8 | 51,051 | 1,134 | Python FastAPI 后端栈，适合用 Python 3.10+、FastAPI、Pydantic v2、httpx 与 SQLite 构建 API 服务 |
| react-vite-web | 3 | 3,167 | 692 | React Web 前端栈，适合用 React 19 与 Vite 构建前端应用，可选 MUI 或轻渲染层，包管理器用 Bun 或 npm |
| springboot-vue-web | 9 | 11,772 | 968 | Spring Boot + Vue Web 设计栈，适合 Java Spring Boot 后端与 Vue 前端的前后端分离 Web 项目 |
| vue3-engine | 10 | 86,991 | 1,174 | Vue 3 前端工程栈，适合用 Vue 3.4+、TypeScript、Ant Design Vue 与 Vite（pnpm workspace）构建 Web 前端 |
| windows-winui3 | 4 | 9,837 | 981 | Windows WinUI 3 原生客户端栈，适合用 .NET 10、Windows App SDK 与 CommunityToolkit.Mvvm 构建桌面客户端 |
| winui3 | 4 | 8,915 | 1,538 | WinUI 3 Windows 客户端栈，适合用 WinUI 3、Windows App SDK 与 C#/.NET 8（MVVM）构建自包含桌面客户端 |

合计：15 栈 · 96 文件 · 447,711 字节；`index.json` 大小 27,079 字节，sha256 `4d0da15a67853eacc1fb8ea752e672f232a0090c705875d606a6308b4cc0ab9e`。最大单栈 `android-java`（8 文件 103,865 字节），最多文件 `go-vue3`（13 文件 58,011 字节），均在 D-SM-4 上限（单文件 ≤2 MiB、单栈 ≤200 文件、总大小 ≤5 MiB）内。

### 2.3 `profile.yaml` 插入方式的核对

- 在每个 `profile.yaml` 的 `  depends: []` 行后插入 5 行（`description` / `author` / `maintainers` / `version` / `tier`），在 `  layers:` 行后插入 1 行（`min_engine: 1.2612.3`）；原注释、缩进、空行与行尾全部保留。
- 例（`vue3-engine/profile.yaml` 片段，节选新增行）：
  ```yaml
    depends: []
    description: Vue 3 前端工程栈，适合用 Vue 3.4+、TypeScript、Ant Design Vue 与 Vite（pnpm workspace）构建 Web 前端
    author: xyztony999
    maintainers: [xyztony999]
    version: 1.0.0
    tier: official
  stack:
    layers: [frontend]
    min_engine: 1.2612.3
  ```

## 3. 栈仓脚本与 CI（D-SM-4）

### 3.1 `scripts/validate.mjs`

- **仓根定位**：`path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')`，不依赖 `process.cwd()`；CLI 与导出函数 `validateRepo(root)` 共用同一实现。
- **契约面**：`apiVersion === 1`；`profile.name === 目录名` 且匹配 `^[a-z][a-z0-9-]{1,31}$`；目录名同规则；`profile.type === 'techstack'`；`title` 非空；`depends` 为数组、目标存在且为 techstack、禁自依赖、三色 DFS 检环；`stack.layers` 非空且 ⊆ `{backend, frontend}`；`stack.requires_env` 出现时每个元素匹配 `^[A-Z][A-Z0-9_]*$`（允许缺省或空数组，与现有 `react-vite-web` 一致）；`assets` 仅允许 `skills/agents/rules/commands`，引用路径必须存在于栈目录内（不跟随符号链接），同类型按 basename 判重。
- **元数据面**：`description` 必填 1..200 字符（按 Unicode 码点计数）、`author` 必填 1..80 字符、`maintainers` 可选但必须为非空字符串数组、`version` 必填且匹配 `^\d+\.\d+\.\d+$`、`tier` 必填且 ∈ `{official, community}`、`stack.min_engine` 必填且匹配 `^\d+\.\d+\.\d+$`。
- **文件面**：遍历 `stacks/<name>/` 用 `lstat` —— 隐藏文件/隐藏目录（任意路径段以 `.` 开头，含 `.gitkeep`）直接报错；符号链接直接报错；`.git` 目录与仓库根 `.gitmodules` 按子模块报错；扩展名仅 `.md/.yaml/.json`；相对路径仅 `[A-Za-z0-9._/-]`、无 `..`、无前后斜杠、段数 ≤8；单文件 ≤2 MiB（2,097,152 字节）、单栈 ≤200 文件、全仓栈文件 ≤5 MiB（5,242,880 字节）。
- **索引面**：`index.json` 必填且合法 JSON；顶层键严格为 `schemaVersion`/`repo`/`stacks`（含 `generatedAt` 等多余键直接报错）；`schemaVersion === 1`、`repo === "xyztony999/ai-project-engine-stacks"`；每条目字段与类型校验（含 `path === stacks/<name>`、`files` 每项 `path/size/sha256`）、栈名唯一、按 `name` 升序、`files` 按 `path` 升序；索引栈集合与磁盘栈目录一一对应；元数据逐字段与 `profile.yaml` 派生值比对；`files` 与磁盘常规文件逐项比对存在性、字节大小与原始字节 `sha256`。
- 失败输出逐条 `✗` 并 `process.exit(1)`；通过输出 `校验通过：<n> 个栈 · <n> 个文件 · <n> 字节`。`validate.mjs` 自身不依赖引擎仓或第三方包。

### 3.2 `scripts/build-index.mjs`

- **仓根定位**同 `validate.mjs`（`import.meta.url`）；无参运行写出 `<repo>/index.json`；`--check` 只生成期望文本并与磁盘 `index.json` 逐字节比对、不写文件（一致 exit 0；缺失/不一致打印可读提示 exit 1）；未知参数 exit 2。
- **确定性**：`stacks` 按 `name` 升序、`files` 按 `path` 升序（UTF-16 码元序，不依赖 locale）；字段顺序固定；`JSON.stringify(index, null, 2) + '\n'`；不写 `generatedAt` 或任何时间戳；`sha256` 为文件原始字节哈希（不剥行尾）。
- **派生字段**：`name/title/description/author/maintainers/version/tier/apiVersion/minEngine/layers/requiresEnv/path/files` 全部从 `stacks/*/profile.yaml` 与文件树派生；`maintainers` 缺省 `[]`、`requiresEnv` 缺省 `[]`；`files` 覆盖栈目录下全部常规文件（不跳过隐藏文件；符号链接不跟随，由 `validate.mjs` 报错）。
- 内置与引擎侧一致的极简 YAML 子集解析器（嵌套映射、块/流式数组、流式映射、引号字符串、注释、整数/布尔/null；不支持 tab 缩进与 block scalar，报错带行号），零外部依赖。

### 3.3 `scripts/validate.test.mjs`

- 用 `node:test` + `node:assert/strict` 编写，直接 `node scripts/validate.test.mjs` 可运行；每个用例在系统临时目录（`mkdtemp`）建独立夹具仓库，不读写真实仓库的 `stacks/` 与 `index.json`。
- 共 **64 个用例**：正例（最小合法夹具、真实仓库只读集成、`maintainers` 可选、`requires_env` 缺省）；契约反例（apiVersion/name/目录名/type/title/depends 缺失·不存在·自依赖·环·非 techstack/layers 空·非法层/requires_env 格式/assets 缺失·重名·非数组·`..`·超 8 段·非法字符/profile.yaml 解析失败·缺失）；元数据反例（description/author/version/tier/min_engine 缺失与越界、maintainers 非法）；文件反例（隐藏文件 `.gitkeep`、隐藏目录 `.mimosa`、`.git`、`.gitmodules`、符号链接（Windows 用目录联接）、`.txt/.yml` 扩展名、路径非法字符、单文件 >2 MiB、单栈 >200 文件、总大小 >5 MiB）；索引反例（缺失、非法 JSON、schemaVersion/repo、`generatedAt` 多余字段、entry 缺/多字段、重名、path、元数据不一致、sha256/大小不一致、缺文件/多文件、缺栈/多栈、排序、隐藏路径）；`build-index` 确定性与派生校验、`--check` 漂移且不写文件、重新生成恢复一致；以及从临时 cwd 启动 `validate.mjs` 与 `build-index.mjs --check` 验证「不依赖 cwd」。

### 3.4 `.github/workflows/validate.yml`

- 触发：`push` 与 `pull_request` 到 `main`；`permissions: contents: read`；并发组 `validate-${{ github.ref }}`；workflow 顶部 `env: ENGINE_REF: v1.2612.3`。
- job `validate`（Node 20）：`actions/checkout@v4` → `actions/setup-node@v4`（node-version 20）→ `node scripts/validate.test.mjs` → `node scripts/validate.mjs` → `node scripts/build-index.mjs --check`。
- job `engine-contract`：先用 `git ls-remote --exit-code https://github.com/xyztony999/ai-project-engine.git refs/tags/$ENGINE_REF refs/heads/$ENGINE_REF` 解析 ref（存在用 `ENGINE_REF`，不存在回退 `main` 并打 `::notice::`）；检出公开引擎仓到 `engine-src`；把 `stacks/*` 复制到临时目录 `profiles/<name>`；逐个执行 `node engine-src/engine/cli/bin/engine-cli.js check <name> --root <tmp> --json` 并解析 JSON `verdict`，只接受 `PASS` 或 `WARN`（`FAIL`/无法解析/无栈即 exit 1）。

## 4. 本地实跑输出（2026-12-26，cwd `D:/Project/ai-project-engine-stacks`）

| 命令 | 实际输出（末行） | 退出码 |
|------|------------------|-------|
| `node scripts/build-index.mjs` | `已生成 index.json：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| `node scripts/validate.mjs` | `校验通过：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| `node scripts/build-index.mjs --check` | `index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节` | 0 |
| `node scripts/validate.test.mjs` | `# tests 64 / # pass 64 / # fail 0`（约 1.06s） | 0 |

另核对：`git ls-files --eol | grep -ci crlf` → `0`（全部 LF）；新仓 `git status --short` → 干净（提交 `a3c181b` 后已推送）；`find stacks -name ".*"` 与 `find stacks -type l` → 空。

## 5. 推送后 GitHub 侧核对与 CI

- `git push -u origin main` 成功；`git ls-remote origin -h refs/heads/main` → `a3c181b3a7c4bf762d99451e3fac49c54e08a6b2 refs/heads/main`。
- GitHub Actions 运行 `51821958955`（事件 `push` · `main`）：`status=completed`、`conclusion=success`，两个 job 均成功：
  - `validate`（约 9s）：日志含 `# tests 64 / # pass 64 / # fail 0`、`校验通过：15 个栈 · 96 个文件 · 447711 字节`、`index.json 与磁盘一致：15 个栈 · 96 个文件 · 447711 字节`。
  - `engine-contract`：`ENGINE_REF=v1.2612.3` 在引擎仓不存在（`git ls-remote` exit 2）→ 回退 `main`（当时引擎仓 main 为 `7c22536`，v1.2612.2 状态）；15 栈逐项结果：`PASS` 4 个（`go-core`、`react-vite-web`、`springboot-vue-web`、`windows-winui3`），`WARN` 11 个（`android-java`、`dotnet-core`、`dotnet-desktop`、`electron-vue3`、`go-vue3`、`node-cli`、`node-mcp`、`node-nestjs-mongo`、`python-fastapi`、`vue3-engine`、`winui3`；均为 C-08 `requires_env` 未配置的预期 WARN），末行 `engine-contract 通过：15 个栈（PASS/WARN）`。
- 本地另以当前引擎仓代码（`engine-cli check` 同命令）模拟 15 栈，结论与 CI 一致（PASS 4 / WARN 11）。

## 6. `main` 分支保护

- `gh api -X PUT repos/xyztony999/ai-project-engine-stacks/branches/main/protection` 返回 200（exit 0）。
- `gh api .../branches/main/protection --jq ...` 回读：`required_status_checks: ["validate","engine-contract"]`、`strict: true`、`required_pull_request_reviews.required_approving_review_count: 1`、`dismiss_stale_reviews: true`、`enforce_admins: false`、`allow_force_pushes: false`、`allow_deletions: false`；`restrictions: null`。
- 权限满足，未出现 API 拒绝；无需记为「权限不允许」。

## 7. 未做到项 / 说明（gaps）

1. **`ENGINE_REF=v1.2612.3` 尚未在引擎仓打 tag**：迁移时引擎仓 main 仍是 v1.2612.2（`7c22536`），`engine-contract` 按设计回退 `main` 跑通；等引擎仓第二段合并并打 `v1.2612.3` 后，同一条 workflow 会自动改用该 tag，无需改栈仓。在此之前 `engine-contract` 实际校验的是引擎 `main`，不是 v1.2612.3 契约实现（当前 `main` 的 `check` 已能解析新增元数据字段并给出 PASS/WARN）。
2. **`pull_request` 触发路径尚未经真实 PR 实跑**：本次只有 `push main` 的 CI 运行（`51821958955`）成功；PR 触发配置与 push 相同（`branches: [main]`），待首个真实 PR 验证。
3. **分支保护只做了配置回读，未做「拒绝直推/拒绝未审核合并」的实测**：没有尝试违反保护规则推送（避免污染 main 历史）；保护配置已由 GET API 回读确认。
4. **GitHub Actions 非阻断标注**：运行时提示 `actions/checkout@v4`、`actions/setup-node@v4` 的 Node 20 运行时被 GitHub 强制到 Node 24（仓库使用的 `node-version: 20` 仍生效，任务与脚本全部通过）；为与引擎仓 `ci.yml` 的动作版本一致，本次未改 action 主版本。
5. **引擎仓去内置与其它第二段改动不在本子交付内**：未改引擎仓 `profiles/`、`engine-manifest.json`、CLI/GUI/WinUI/文档/website，也未在引擎仓做任何 commit/push/暂存操作；引擎仓 `git status --short` 仍只有既有的 `M engine/INDEX.md` + `?? engine/design/engine-stack-market/`（含本记录）。
6. **真实网络的手动「技术栈广场加载 + 安装一个官方栈」验收**未在本记录执行（属第二段整体验收；本仓已公网可达，`index.json` 与文件可经 raw 读取）。
7. **设计文档字节数与 Git blob 字节数差异**：见 §2.1 口径说明（444,230 为工作区实测，444,201 为 Git 跟踪内容；当前新仓含元数据为 447,711 字节）。
