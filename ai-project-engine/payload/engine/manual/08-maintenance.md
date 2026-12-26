# 08 维护与排障

> 维护者篇：引擎仓怎么发版、插件市场怎么运转、图标在哪、出问题怎么查。使用者只需 FAQ 一节。

## 1. 仓库与分发拓扑

| 仓库/服务 | 角色 |
|-----------|------|
| 引擎源码仓（本仓，公开） | 唯一事实源：`.claude/` 技能命令 + `engine/` 手册与 CLI/GUI；不含技术栈（`profiles/` 只属于各项目仓的业务 profile 与项目本地栈） |
| 独立技术栈仓（`ai-project-engine-stacks`，公开，MIT） | 官方/社区技术栈唯一事实源：`stacks/<name>/` + `index.json`（技术栈广场数据源）；CI 跑 `validate` 与 `engine-contract`，改栈内容不需要发引擎或客户端版本 |
| 本地用户栈库（本机 `%USERPROFILE%/.ai-project-engine/stacks/`） | 用户本机已安装/自建的栈；桌面客户端「技术栈广场」与 `engine-cli stack install` 按需写入 |
| 插件市场仓（`ai-project-engine-marketplace`，公开） | main 分支 = 打包产物，**CI 自动发布，勿手改**；ZCode/Cursor 都订阅它（payload 不含技术栈） |
| Cloudflare Pages（`stack-icons`） | 插件图标公网地址（中性名，不含账号与产品名）；URL 记录在 engine-manifest `brand.png_url` |
| 官网与文档站（Cloudflare Pages `ai-project-engine`，<https://engine.tonyxyz.com>） | VitePress 站点：中文落地页与 8 章手册、引擎规格、技术栈一览（来自栈仓快照 `website/data/stacks.json`）、下载页；文档正文从 `engine/manual/` 与引擎规格同步。构建、部署与账号安全纪律见仓库根 `website/README.md` |
| GitHub Releases | 桌面客户端安装包：`client-v*` 正式版（`main` 推送的构建只进 Actions 构建产物，不建 Release；引擎版本 `v*` tag 只发插件/市场，不再发客户端 Release）；客户端关于页会检查 `client-v*` 正式版与 `v*` 引擎 tag |

要装插件 = 两端各自添加公开市场仓 `xyztony999/ai-project-engine-marketplace` 安装即可。

## 2. 发版流程

完整发版检查清单、失败恢复以仓库根 [RELEASING.md](../../RELEASING.md) 为准；两条独立版本线、两个 tag 前缀：

**引擎发版（插件 / 市场，tag `v<引擎版本>`）**

```
改代码 → 测试全绿（engine/cli: node --test；engine/gui: pnpm test）
→ 三处版本同步 bump（engine-manifest.json / engine/cli/package.json / engine/gui/package.json）
→ 有功能/用法变化时同步 README
→ 提交推送 main
→ 打 tag：git tag v<版本> && git push origin v<版本>
```

`v*` tag 触发 `publish-marketplace`：校验 tag=manifest 版本 → 测试 → `pack --target market` → deploy key 推送市场仓 + 同名 tag。**不再触发 WinUI 客户端 Release。**

硬约定：动到 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/cli/package.json`、`engine/doc-center/**`、`engine-manifest.json`）的引擎改动必须随一次 `client-v*` 发版，把新闭包装进桌面客户端；只改 `.claude/` 的引擎发布不需要客户端发版（见 [RELEASING.md](../../RELEASING.md)）。

**客户端发版（WinUI 桌面端，tag `client-v<客户端版本>`）**

```
改 engine/gui-winui/** → bump engine/gui-winui/EngineGuiWinUI.csproj 的 <Version>
→ 提交推送 main（build-winui 自动构建并上传 Actions 产物）
→ 打 tag：git tag client-v<版本> && git push origin client-v<版本>
```

发版前对照上一条 `client-v*`：动过 `engine-root` 闭包（`engine/gui/**`、`engine/cli/lib/**`、`engine/cli/package.json`、`engine/doc-center/**`、`engine-manifest.json`）——即使没改 `engine/gui-winui/`——就要发 `client-v*`，把最新引擎闭包一起带走；只改 `.claude/` 的引擎发布不需要为它发客户端。

`client-v*` tag 触发 `build-winui`：校验 tag=csproj `<Version>` → 串表校验 → 锁定还原 → 自包含发布 → 产物存在性检查 → Inno Setup 安装包 → zip → upload-artifact → 正式 Release（标题带内置引擎版本）；main 推送只构建并上传 Actions 产物、不建 Release。

注意：tag 与对应版本源不一致会被 CI 拒绝；插件发布后各端**刷新市场→更新→重启会话**才生效。

## 3. 打包目标（engine-cli pack）

| target | 产物 |
|--------|------|
| `all`（默认） | payload + zcode/claude/codex 三壳 → `dist/engine-plugin/`（本地试点用） |
| `market` | 统一市场结构（单插件目录挂三份清单 + 接入脚本）→ CI 用 |

规则：打进 payload 的资产由 `engine-manifest.json` `ownership.engine` 决定（技能/规则/手册/命令等）。技术栈不在引擎仓，也不打进 payload；插件的 payload 与客户端的 `engine-root` 都不含 `profiles/**`（`pack` / 客户端发布闭包都不会带栈）。

## 4. 图标与品牌

- 图形唯一事实源：`engine/brand/brand.mjs`。改后跑 `node engine/gui/scripts/gen-icon.mjs`
  （生成全部尺寸），再 `npx wrangler pages deploy engine/brand --project-name stack-icons` 更新公网图标
- wrangler 未登录时先 `npx wrangler login`；Cloudflare 控制台 Workers & Pages → Pages → stack-icons 看部署

## 5. 诊断工具链

```
engine-cli doctor          # 激活态对账 D-01~D-14（挂载/状态/注入/磁盘一致性）
engine-cli check <name>    # 契约校验 C-01~C-11（FAIL 禁止激活）
engine-cli stack list      # 本地栈库 + 旧版内置 + 项目本地栈一览（来源/版本/占用）
```

## FAQ

**Q：改了引擎源码/更新了插件，会话里还是旧行为？**
插件是安装时的缓存副本。设置 → 插件 → 刷新市场 → 更新 → **重启会话**。核对：技能路径含新版本号。

**Q：`pack --target market` 报 EBUSY？**
shell 工作目录停在 `dist/engine-plugin/market` 里锁住了目录——`cd` 出去重跑。

**Q：check 报 C-09 引擎纯净性？**
引擎资产正文出现了项目/栈专名。执行路径一律槽位化；参考示例行内标 `📎`，文档头部可做全文级声明。
构建产物目录（`bin/`、`obj/`）不参与扫描，本机编译过客户端不会因此误报；`engine/design/` 设计归档也不扫（历史记录会引用真实栈名，归档不挂载进项目仓）。

**Q：doctor 的 D-05、D-08、D-12 一起红？**
激活链里用到的栈在项目仓、本地用户栈库和旧引擎根里都找不到：manifest 找不到（D-05）、挂载的源文件不存在（D-08）、这些记录被判为不属于激活链（D-12）。
最常见的原因是**缺栈还没安装**（例如换了一台机器，或插件/客户端刚升级不再预装栈）。
处理：到桌面客户端「技术栈广场」（项目卡/详情/激活区/技术栈页都有缺栈提示与一键安装）或命令行 `engine-cli stack search <关键词>` 找到栈名后 `engine-cli stack install <name> --json`，再回项目侧 `sync` 或重新应用激活。缺栈检测只读本地清单，不会自动联网下载。在此之前不要在这个项目上反复点同步。

**Q：同步报 partial、「有挂载没同步」？**
同上一条：部分挂载的源文件在项目仓和本地栈库都找不到，通常是技术栈还没安装。这些记录被跳过，已挂载的文件没动，其余记录照常同步；命令行退出码 2。按 D-08 的提示先 `stack install <name>`（或客户端技术栈广场安装）再同步。

**Q：客户端和插件为什么没有预装技术栈？**
技术栈统一搬到了独立栈仓 `ai-project-engine-stacks`（官方/社区，公开 MIT），按需安装到本地用户栈库：改栈内容只推栈仓 `main`，不需要发引擎或客户端版本；新用户只在真正用到某个栈时才下载它。首次缺栈用 `/stack install <name>`（或客户端技术栈广场）安装即可。

**Q：本地栈库在哪？**
`%USERPROFILE%/.ai-project-engine/stacks/`（Windows）。里面 `installed.json` 记录已装栈的来源、版本与文件校验和，每个 `<name>/` 是一个完整栈目录；测试或多环境可用环境变量 `APE_STACKS_DIR`（必须是绝对路径）覆盖。不要手改 `installed.json` 或直接拷目录，安装/更新/删除统一走 `engine-cli stack` 或客户端技术栈页。

**Q：doctor 报 D-11 内容漂移，文件却看不出差别？**
旧版引擎（1.2.2 及以前）和旧版客户端（1.3.1 及以前）逐字节比较副本和源文件：本机写出的 LF 文件和构建机打包的 CRLF 文件会被当成漂移。
旧版本里点一次同步就好，内容不会变。引擎 1.2612.0、客户端 1.2612.0 起只差换行符不再算漂移，同步也不会为换行符重写文件。

**Q：安全扫描报 doc-center Shell？**
`engine/doc-center/` 为按需原样复活的历史代码（老版文档中心独立页，随本机服务挂载于 `/doc-center/`）。
旧 Vue 浏览器工作台的构建产物（`www-dist/`）已随 2026-12-25 退役删除，不再有这部分告警；建议扫描排除 `engine/doc-center/`。

**Q：doc-center.json 想强制按最新设计重建？**
`engine-cli doccenter --force`（无 `_generated` 标记的手工编辑文件默认保护）。

**Q：桌面客户端关于页显示「暂时查不到最新版本」？**
匿名 GitHub API 请求失败、被限流时会静默显示这句，不弹错；仓库必须是公开的（私有时匿名请求一律 404，客户端分不清「没有新版本」和「查不到」）。不配置 token（客户端不存凭据）。稍后可点「检查更新」再试。

**Q：多引擎/测试要指定引擎根？**
环境变量 `APE_ENGINE_ROOT`（须含 engine-manifest.json）。

**Q：GUI 测试偶现 pipeline 用例失败？**
`improvements.test.js` 的 pipeline 用例为已知既有失败（与最近改动无关），修复归 GUI 轮次。

## 6. 版本与兼容

- 引擎版本三处同步（`engine-manifest.json` / `engine/cli/package.json` / `engine/gui/package.json`，有测试守着），插件/市场版本跟它走
- 版本号规则 `A.YYMM.C.D`（四段纯数字：A 不兼容变更；YYMM 发版年月；C 当月功能大版本号，从 1 起、跨月归 1；D 小修复号，从 0 起。功能发大版本 C+1、D 归 0；minor fix 发小版本 D+1；旧三段视同 D=0，如 `1.2612.3` → `1.2612.3.1`；客户端兼容旧三段与新四段标签）
- 桌面客户端版本独立，真源 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>`；tag：引擎 `vA.YYMM.C.D`（publish-marketplace）、客户端 `client-vA.YYMM.C.D`（build-winui）；关于页自动检查 GitHub Releases 的 `client-v*` 正式版（草稿与预发布不计）与引擎线 `v*` tag，启动查一次、关于页 30 分钟内复用结果，引擎线高于内置引擎时提示内置引擎落后、建议更新客户端
- 技术栈版本独立于引擎与客户端：栈自带 `profile.version`（语义化版本，三段）与 `stack.min_engine`（最低引擎版本，三段数字；与四段引擎版本比较时旧三段视同 D=0）；安装/更新前客户端与 CLI 会比对当前引擎版本，低于下限拒绝并提示升级（读不到引擎版本时跳过并警告），官方栈当前 `min_engine` 为 `1.2612.3`。栈的安装/更新/删除在本地用户栈库（`%USERPROFILE%/.ai-project-engine/stacks/`）完成，不随引擎/插件/客户端版本走
- `apiVersion: 1` 为 profile 契约主版本
- 插件模式下项目仓不携带引擎拷贝；复制模式（无插件环境）项目仓含 engine/ 树，`{engine.*}` 槽位语义一致

## 7. 项目文档与发布纪律（engine-rules DR-01~DR-04）

接入引擎的项目仓（含本仓）统一遵守 `.claude/rules/engine-rules.md` 第五节：

- **DR-01** 涉及发版的项目要有 `RELEASING.md`（仓库根或 `docs/`），发版按它执行；发版机制变了同步改它
- **DR-02** 开源项目发布前核对 `LICENSE`、`CONTRIBUTING.md`、README 开源 badge
- **DR-03** 功能调整在同一交付内同步更新 README 等文档
- **DR-04** 设计阶段架构变更后运行 `engine-cli doccenter` 刷新领域视图（doc-center.json）
- **ER-04（人话文案，项目铁律）** 所有指引、提示、警告与用户可见文案用人话写；禁 emoji/感叹号堆砌、空洞夸赞、系统腔/翻译腔
- **ER-05（敏感信息零明文，项目铁律）** 服务器地址端口、账号密码、token/密钥、Cloudflare wrangler 配置等不得写进代码/文档/测试，不得进 git 或推送远端；误提交要清历史并轮换凭据
