# 06 技术栈管理

> 技术栈（type=techstack）是 L2 规范包。**分发事实源是独立栈仓** [`ai-project-engine-stacks`](https://github.com/xyztony999/ai-project-engine-stacks)（官方/社区）**+ 本地用户栈库**：
> 引擎、插件与桌面客户端都不再预装技术栈，按需从技术栈广场（`stack install`）装到本机，或把项目里的自建栈纳管进本地栈库。`/stack` 命令族管理完整生命周期。

## 数据源与落点

| 位置 | 是什么 | 谁维护 |
|------|--------|--------|
| 独立栈仓 `xyztony999/ai-project-engine-stacks`（公开，MIT） | 官方/社区技术栈的唯一上游：`stacks/<name>/` + `index.json`（技术栈广场数据源，由栈仓 CI 校验发布） | 官方维护者与社区贡献者（PR 走栈仓 `validate` 与 `engine-contract`） |
| 本地用户栈库 `%USERPROFILE%/.ai-project-engine/stacks/` | 本机实际使用的栈：从广场安装的官方/社区栈 + 自建/纳管栈；`installed.json` 记录来源、版本与逐文件校验和 | 用户本机（跨项目、跨客户端升级保留） |
| 项目仓 `profiles/<name>/` | 业务 profile 与项目本地自建栈；同名时项目仓优先 | 项目自己 |
| 旧引擎根 `profiles/`（legacy） | 旧版内置栈只读回退：旧插件 payload 或旧复制模式项目仓里还带着的栈；升级客户端/插件后自然消失 | 不写入；界面标「旧版内置」 |

- 改栈内容不需要发引擎或客户端版本：在栈仓提交并合并即可（引擎仓只有栈契约/下载器/界面变更才发版）。
- 栈按 **项目仓 → 本地栈库 → 旧引擎根** 的顺序解析；本地栈库路径可用环境变量 `APE_STACKS_DIR`（绝对路径）覆盖（测试/多环境用，平时不用设）。
- 安装/更新只写本地栈库，不改项目仓、不写 `engine-manifest.json`；项目里的 `.claude/.profile-mounts.json` 记录形态不变。

## 生命周期能力

| 动作 | 命令 | 语义 |
|------|------|------|
| 看现状 | `/stack list` | 项目本地栈 + 本地栈库（`+`）+ 旧版内置（`#`）合并视图；每项看分层/来源/版本/是否在激活链/被哪些项目使用（`--json` 含 `source`/`location`/`dir`/`usedByProjects`） |
| 找栈 | `/stack search [关键词]` | 读栈仓 `index.json`，按 name/title/description/author/layers 过滤；显示是否已装、是否有更新、与当前引擎是否兼容（`minEngineVerdict`） |
| 安装 | `/stack install <name>` | 从栈仓下载到本地栈库；幂等（已装最新 → `already-installed`）、不降级；不满足 `stack.min_engine` 拒绝（E-STK-14）；`--stack-version <v>` 只支持 index 当前版本 |
| 更新 | `/stack update [name]` | 更新指定或全部官方/社区栈；跳过本地自建与旧版内置；不降级；全部更新时给 `results[]`（`updated` / `up-to-date` / `mixed`） |
| 新建 | `/stack create <name>` | **分析项目本体** → `stack scaffold` 落本地栈库（`version: 0.1.0`，作者取本机 git user.name）→ 会话填充（见下） |
| 纳管 | `/stack adopt <name>` | 项目仓内已有栈 → 搬进本地栈库（**move**：原件归档到项目 `.archived/profiles/<name>-<时间>/`） |
| 修改 | `/stack edit <name>` | 只改本地栈库里的**自建栈**（`source: local`）；官方/社区栈本地只读；旧版内置只读 |
| 移除 | `/stack remove <name>` | 本地栈库**真删**（目录 + `installed.json` 条目）；执行前必须向用户确认（GUI 确认框 / CLI `--yes`）；被项目引用的拒绝删除（E-STK-13）；`forget` 为弃用别名（同 remove，输出带弃用提示） |

## create：从项目本体长出一个栈（分析 + 填充）

三段式，一步到位可用：

1. **分析**（读项目，不臆测）：依赖清单（package.json / pom / go.mod…）→ 语言框架矩阵；scripts/CI → 构建命令；
   目录结构 → 分层特征；代码根定位 → 环境变量。汇总**栈画像**逐项选择题确认
2. **骨架**（确定性）：在**本地栈库**生成槽位化骨架（分层/环境变量按确认值，`version: 0.1.0`，作者取本机 git 用户名）——模板正文零栈专名，
   新建即契约校验通过；不再写引擎根、不改 `engine-manifest.json`
3. **填充**（会话）：按栈契约四件套写实质内容——①代码生成编排 agent + 规约技能（含 API 规约）②Gate 2
   等价规则集（CRITICAL/WARNING 分级，可 grep）③编译验证命令 ④可选脚手架参数。可按需补元数据（`description` / `author` / `maintainers` / `version` / `tier` / `stack.min_engine`，见 [03-extension-guide.md §4](../03-extension-guide.md)）。收口契约校验全绿

**验收口径**：激活该栈后 `/design` 的 D3 文档采用新栈规约、`/feature` 由新栈编排 agent 执行。

## search / install / update：用技术栈广场

```
/stack search excel           # 找栈（📎 示例关键词）
/stack install <name>         # 装到本地栈库（--json 给机器读）
/stack update                 # 更新全部官方/社区栈；/stack update <name> 只更指定栈
```

- 广场数据源是栈仓 `index.json`（raw 读取，匿名、不带 token）；客户端进程内缓存 60 秒，`?refresh=1` 或刷新钮强制重取。
- 下载时按 `index.json` 的 `files[]` 逐文件核对 `size` 与 `sha256`；网络错误/5xx 自动重试一次，校验不过丢弃重试，不残留半装目录（暂存/备份自动清理，下次操作先做崩溃恢复）。
- 网络需要代理时：`search`/`install`/`update` 读取标准环境变量 `HTTPS_PROXY` / `HTTP_PROXY` / `ALL_PROXY`（大小写均可；代理地址支持 `http://user:pass@host:port` 认证）和 `NO_PROXY`；Windows 未设环境变量时自动读取系统代理（Internet Settings；HTTPS 目标经代理 CONNECT 隧道），本机回环地址直连不走代理。
- 旧版内置不自动迁移：旧版客户端遗留的 `engine-root/profiles/` 只作只读回退（界面标「旧版内置」），不算本地栈库已安装；升级安装时安装器会清理这份旧目录。桌面客户端技术栈页右上有「安装全部官方栈」，可一次把技术栈广场里尚未安装的官方栈装进本地栈库（已装的跳过；本地同名自建栈等失败项在消息条汇总；不会自动联网，需用户点击）。
- 已装旧版时 `install` 走更新；本地自建栈同名时拒绝覆盖（E-STK-6），要先删除本地自建栈或换名。
- `stack.min_engine` 高于当前引擎版本时拒绝安装/更新并提示升级客户端或插件；读不到当前引擎版本时跳过检查并给出警告。
- 更新成功但关联项目正在使用时，响应会提示「到项目里同步后生效」（copy 挂载模式需要 `sync`；symlink 模式随源更新即时生效）。

## adopt：项目内栈收编进本地栈库

```
/stack list --root <项目仓>           # 确认 source: local 且不在链内（链内先 /profile off）
/stack adopt <name> --root <项目仓>
```

- 搬进本地栈库后成为本机共用栈；**项目里的 depends / `use --stacks` 引用不用改**（本地栈库回退自动生效）
- 项目仓原件移入 `.archived/profiles/<name>-<时间>/`（想退回本地态：复制回 `profiles/<name>/` 即可）
- 链内占用的栈返回 `status: refused`（先 `/profile off`）；本地栈库已有同名栈 → E-STK-6
- `node_modules` 等构建产物自动排除

## edit：改本地栈库里的自建栈

`/stack edit <name>` → 定位本地栈库 `<stacks>/<name>/` → 通读资产 → 列可编辑面让你选（规约/规则/编排/清单字段）
→ 修改（**槽位纪律**：正文禁项目专名，示例标 📎）→ 契约校验收口（库上下文 check，不依赖项目根）。改了 manifest 字段要提醒激活中的项目 `sync`。

- 官方/社区栈（`source` 为 `official`/`community`）在本地**只读**：界面上 `.md` 没有编辑钮，直接写会返回只读错误；要改请另建自建栈，或去栈仓提 PR 贡献。
- 旧版内置栈（`legacy`）只读回退，不在这里改。
- 自建栈可编辑 `.md` 文件（`.yaml`/`.json` 只读查看）；保存即时生效，项目侧 copy 挂载需要 `sync`。

## remove：从本地栈库真删

- **真删**：删本地栈库 `<stacks>/<name>/` 目录与 `installed.json` 条目（不归档、不进回收站）。官方/社区栈删了可从广场重装；本地自建栈删了不可恢复。
- **二次确认**：桌面客户端弹确认框；命令行必须带 `--yes`（或 API `{yes:true}`），不带 → E-STK-15。
- **被项目引用会拒绝**：扫注册表里的项目（以及 `--root` 传入的项目）——激活链 `ACTIVE_STACKS`、mounts 记录、已激活业务 profile 的 `depends`、mounts 记录的 `profiles/<name>/` 源；命中任一即返回 `status: refused` / E-STK-13，并列出阻止项目与原因（`why: active|depends|mounts`）。先到这些项目里取消勾选/摘除或 `/profile off` 再删。项目仓里有同名本地栈只是警告（`local-shadow`，不算阻止项）；项目不可读也只记警告。
- **旧版内置栈不能从本地库删**：`/stack remove` 对 `legacy` 返回 E-STK-4（提示到广场安装官方版本后再删除旧副本，旧副本随客户端/插件升级消失）。
- **`forget` 已弃用**：`/stack forget <name>` 现在等同 `remove`（同样要 `--yes`、同样关联校验），输出会带弃用提示；脚本请改用 `stack remove <name> --yes`。

## 缺栈排障（第一类排障）

`doctor` 的 D-05/D-08、`check` 的 C-03、`sync` 的 `partial`、桌面客户端的项目卡/详情/激活区/技术栈页都可能在「激活链引用了某个栈，但项目仓、本地栈库、旧引擎根都没有它」时报告缺栈。处置顺序：

1. `/stack search <关键词>` 确认广场里有没有这个栈
2. 用户确认后执行 `/stack install <name> --json`（确定性动作，直接委托 CLI）
3. 回到项目侧 `sync` 或重新应用激活（`/profile use ...`），让挂载补上

AI 会话不自行联网安装，也不要在用户没确认时直接下载。**禁止手改 `installed.json` 或直接拷目录充数**：下载校验、来源标记、原子换入与崩溃恢复都由工具保证，手工改会留下坏元数据（E-STK-8）或错误来源标。

## 错误与拒绝

| 码/状态 | 含义 | 处理 |
|---------|------|------|
| E-STK-1 | 仅 scaffold：本地栈库已有同名栈 | 换名，或先删除本地同名栈 |
| E-STK-2 / E-STK-3 | 栈名非法（`^[a-z][a-z0-9-]{1,31}$`）/ 分层或环境变量非法 | 按提示改参数 |
| E-STK-4 | 名字非法 / 非 techstack / adopt 源不存在 / 对本地自建栈 update / 对旧版内置栈 update 或 remove | 看 `/stack list` 核对来源与名字 |
| E-STK-5 | 引擎根未定位（读不到引擎版本做兼容判断时只记警告，不阻断常用操作） | 一般无需处理 |
| E-STK-6 | 本地栈库同名写入冲突：`install` 遇本地自建栈同名 / `adopt` 库内同名 | 换名，或先删除本地栈 |
| E-STK-7 | 本地栈库没有这个栈（update/remove） | `/stack list` 查看已装栈；先 `install` |
| E-STK-8 | 本地栈库元数据 `installed.json` 损坏或不可写 | 按提示修复/删除该文件后重试（不要手改） |
| E-STK-9 | 本地栈库路径/锁/写权限不可用（含 `APE_STACKS_DIR` 非绝对路径、另一个栈库操作进行中） | 稍后重试；检查环境变量与目录权限 |
| E-STK-10 | 技术栈广场没有该栈，或 `--stack-version` 不是 index 当前版本 | `/stack search <关键词>` 查找；只支持当前版本 |
| E-STK-11 | 下载失败（网络/超时/HTTP 非 2xx，重试一次后） | 检查网络后重试 |
| E-STK-12 | 内容校验失败（index schema/路径/大小/隐藏文件/sha256） | 稍后重试；栈仓维护者跑 `build-index.mjs` 核对 |
| E-STK-13 | 被项目引用，拒绝删除（`status: refused`） | 按 `projects[]` 到对应项目解除关联再删 |
| E-STK-14 | `stack.min_engine` 不满足（当前引擎版本过低） | 升级客户端或插件 |
| E-STK-15 | 删除缺确认（CLI 缺 `--yes` / API 缺 `yes:true`） | 向用户确认后带 `--yes` 重跑 |

退出码：`0` 成功（含 `already-installed` / `up-to-date` / `mixed` / `removed`）· `2` 拒绝或运行失败（E-STK-11/12/13/14 与 `status: refused`）· `3` 用法/参数/目标错误（其余 E-STK、缺 `--yes`、未知动词）。`--json` 下所有错误都会在 stdout 输出 `{ok:false,error:{code,message}}`。

> 栈契约全文与贡献指引：[engine/03-extension-guide.md §4](../03-extension-guide.md)、栈仓 [CONTRIBUTING.md](https://github.com/xyztony999/ai-project-engine-stacks/blob/main/CONTRIBUTING.md)。
