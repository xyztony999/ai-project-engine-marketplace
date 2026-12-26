# engine-gui — 桌面客户端本机 HTTP 服务

WinUI 桌面客户端（`engine/gui-winui/`）使用的本机 HTTP 服务：只监听 `127.0.0.1`，经 `/api/*` 提供跨项目工作台的全部数据与操作。
旧 Vue 浏览器工作台已于 2026-12-25 退役（Tauri 壳 2026-12-21 已移除）：`src/`、Vite 构建配置、`www-dist/` 静态层与
`/vendor/mermaid` 路由已删除，本目录只保留 `server.js` + `lib/**`。服务仍然挂载老版文档中心独立页（`/doc-center/`）与
`/dc/api/*`，那是历史页面，桌面客户端不消费。

```
server.js        零依赖 HTTP 服务（127.0.0.1）：/api/* + 老版文档中心静态页（/doc-center/）+ 本机服务启动器
lib/engine.js    引擎位置解析/校验（E-ROOT-1~4）/core 加载（settings.engineRoot ?? 自动探测）
lib/registry.js  项目注册表（~/.ai-project-engine/projects.json，仅存路径、备注与开源手动标注；支持改绑）
lib/docs.js      文档域：树（根目录约定文档单独成节）/ 单篇读取（服务端渲染）/ INDEX 状态板 / 全文搜索
lib/opensource.js  开源自动识别（只看项目根目录的许可证文件与 package.json 的 license 字段；纯函数、不抛错）
lib/md.js        极简 markdown → HTML 渲染器（XSS 安全：输入整体转义，仅生成受控标签）
lib/doccenter.js 老版文档中心页面与领域视图数据（funcview / refs 同时供桌面客户端消费）
lib/stack-scaffold.js 技术栈槽位化骨架（落本地用户栈库；E-STK-1 走 srv.stackScaffold.nameTaken）
lib/stack-files.js  栈文件读写（仅 .md/.yaml/.json；逻辑路径防穿越；自建栈 .md 可编辑、其余只读）
scripts/gen-icon.mjs  品牌图标生成（产出 engine/brand/* 与 WinUI 客户端 ico）
```

- **依赖账本**：运行时依赖仅 `highlight.js`（`lib/md.js` 的代码高亮，缺失时自动降级为转义原文）。
  Vue / Vite / Tauri 相关依赖已随旧客户端退役删除。
- **不经 CLI 输出**：server 经 lib/engine.js 动态加载 core（引擎位置可配置）。
- 注册表不是第二事实源：项目仓内的激活态/挂载态全部实时读取（doctor 逻辑）；开源自动识别每次实时读盘，
  登记表里只存用户的手动标注（`openSource` 布尔，缺键就按自动识别）。

## 用法

以下 `pnpm` 命令在 `engine/gui/` 下执行（需 Node.js 22+ 与 pnpm 12，版本由 `package.json` 的 `packageManager` 钉住）。

```
pnpm install --frozen-lockfile               # 安装依赖（首次 / 锁文件变更后）
pnpm start                                   # 起本机 API 服务（默认 http://127.0.0.1:47730）
node engine/gui/server.js [--port 47730]     # 同上，可指定端口
pnpm test                                    # node --test（92 例）
```

- 桌面客户端（WinUI）会自己拉起本机服务并做端口探活/复用；手动启动只用于开发调试与测试。
- 浏览器打开 `http://127.0.0.1:47730/` 现在返回 404：旧界面已退役，本服务只提供接口与老版文档中心独立页。
- 旧 Vue 端测试已随客户端删除（原 `test/i18n.test.mjs`、`test/idea-import.test.js`、`test/timefmt.test.js`）；
  对应逻辑的现役实现与测试在 WinUI 客户端（`IdeaImport.cs`、`LocalTime.cs`）与服务端测试里。

## API（本机）

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/projects | 注册表清单 |
| POST | /api/projects `{root, note?, openSource?}` | 添加（validateRoot 锚定：必须含 `.claude/`、`profiles/` 或 `engine-manifest.json` 之一，非项目仓/引擎根拒绝；openSource 布尔 = 存手动标注，缺省/null = 按自动识别） |
| PATCH | /api/projects/:id `{note?, root?, openSource?}` | 改备注 / **改绑路径**（root 变更走同一 validateRoot 锚定，id 不变）/ 改开源手动标注（true/false 写入，null 清除回到自动识别） |
| GET | /api/projects/detect-open-source?root=… | 按路径识别是否开源（添加表单预勾用；只读、路径不必已登记） |
| DELETE | /api/projects/:id | 移除（不动项目仓） |
| GET | /api/overview | 舰队总览：每仓 engine 版本 + 激活链 + doctor 汇总；行新增 `missingStacks: string[]` |
| GET/PUT | /api/settings `{engineRoot, moduleLayout}` | 引擎位置（PUT 校验 E-ROOT-1~4 + 落库 + core 热更新；null=自动探测）；功能模块显示形态 `moduleLayout` 取 `cards` / `list` / `board`（缺省 `cards`，非法值 400 不落盘） |
| GET | /api/projects/:id/profiles | profile 清单（`origin: project/library/engine`——`location=legacy` 投影为 `engine`；新增 `missingStacks: [{name, why[]}]`；`selectableAsStack`） |
| POST | /api/projects/:id/doctor \| check `{name?}` \| use `{name}` \| off \| sync | 对应 core 操作，返回结构化报告 |
| POST | /api/projects/:id/activate `{business?, stacks[]}` | **组合激活**（纯栈/业务⊕直选叠加；core.activateCombo；报告带 `missingStacks`） |
| GET | /api/projects/:id/docs \| doc?path= \| index-board \| search?q= | 文档四端点（树按项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile 分节；渲染/状态板/搜索）。链内技术栈一节只扫项目仓 `profiles/<name>/`，本地栈库的栈文件在栈端点上查看（I-3 预期边界） |
| GET | /api/stacks | 本地栈库 + 旧引擎根只读回退的栈清单：`stacks[]` 带 `description/author/maintainers/version/minEngine/minEngineVerdict/source/location/layers/requiresEnv/assets/usedBy/installedAt/editable/parseOk/parseError`；`engine.stacksDir`；`metaError`；顶层 `missing` 聚合各注册项目的缺栈（只读本地清单、不联网） |
| POST | /api/stacks `{name,title,layers[],requiresEnv[]}` | 在本地栈库 scaffold（`source:'local'`、`location:'library'`、`version:'0.1.0'`、可选 `author` 取本机 git 用户名），返回 `stack.dir` 与库上下文 check；400 E-STK-1（`srv.stackScaffold.nameTaken`）/2/3 |
| GET | /api/stacks/:name | 栈详情（`core.resolveStackDir`：library → legacy）：`manifest/files（逻辑前缀 profiles/<name>/…）/usedBy` + `source/location/author/maintainers/version/description/minEngine/minEngineVerdict/installedAt/editable/dir`；不存在 404 `srv.stacks.notFound` |
| GET/PUT | /api/stacks/:name/file?path=… | 栈文件读写：GET 只收 `.md/.yaml/.json`（`.md` 返回 raw+html+`editable = source==='local'`，yaml/json 原文只读；512KB 上限）；PUT 只允许自建栈 `.md`（官方/社区/legacy 403 `srv.stacks.readOnly`），原子写；路径穿越/不支持扩展 400 |
| POST | /api/stacks/:name/update | 更新已装官方/社区栈（`source:'local'` 400 `srv.stacks.updateNotManaged`；legacy 400 `srv.stacks.legacyReadOnly`；未装 404 `srv.stacks.notInstalled`；上游失败 502；成功带 `usedBy`/`note`） |
| POST | /api/stacks/:name/remove `{yes:true}` | 本地栈库真删：缺 `yes` 400 `srv.stacks.confirmRequired`；legacy 400 `srv.stacks.legacyReadOnly`；被项目引用 200 `{result:{status:'refused',code:'E-STK-13',projects[],warnings[]}}`；成功 `status:'removed'`（带 `source/reinstallable`）；不存在 404 |
| GET | /api/stack-market | 技术栈广场列表（栈仓 `index.json`，进程内缓存 60s，`?refresh=1` 强制刷新）：`source:{repo,base}fetchedAt` + `stacks[]`（含 `installed/installedVersion/updateAvailable/minEngineVerdict/compatible/minEngineWarning?`）；上游失败 502 `srv.market.fetchFailed`/`srv.market.badIndex` |
| GET | /api/stack-market/:name | 广场栈详情（含 `repoUrl/path/files[{path,size}]` 与安装状态）；404 `srv.market.notFound` |
| GET | /api/stack-market/:name/file?path=<rel> | 广场文件只读预览：按 index 的 `size/sha256` 校验后返回 `.md`（raw+html）或 yaml/json 原文；网络失败 502 `srv.market.filePreviewFailed`，校验/路径不符 502 `srv.market.badPayload` |
| POST | /api/stack-market/install `{name}` | 从栈仓安装/更新到本地栈库（逐文件 size+sha256、原子换入、幂等/不降级/min_engine）；400 `srv.stacks.installNameTaken`/`srv.market.minEngine`；404 `srv.market.notFound`；502 上游/校验失败 |
| GET | /api/engine/catalog | 选栈数据源（本地栈库 + 旧引擎根）：`stacks:[{name,title,origin:'library'\|'engine',location:'library'\|'legacy',source,author?,version?}]`；孵化向导白名单用它（空库也校验，未知栈 400 `srv.wizard.stackCheckNoStacks` / `stackCheckFailed`） |

**本地栈库与市场数据源**：本地用户栈库默认 `%USERPROFILE%/.ai-project-engine/stacks/`（`APE_STACKS_DIR` 绝对路径可覆盖），`installed.json` 记来源（official/community/local）、版本与逐文件校验和；技术栈广场数据来自独立栈仓 `xyztony999/ai-project-engine-stacks` 的 `index.json`（raw.githubusercontent.com，匿名、不带 Authorization/Cookie，不读 token；`APE_STACKS_BASE_URL` 仅供测试/本地 stub 覆盖）。测试在模块加载前把 `USERPROFILE/HOME` 重定向到临时目录（fakeHome），不会碰真实用户库。

安全边界：仅监听 127.0.0.1、无鉴权（本机工具，勿暴露局域网）；老版文档中心静态层扩展名白名单 +
路径包含校验；所有项目路径经 `validateRoot` 锚定（含 `.claude/`、`profiles/` 或 `engine-manifest.json` 之一）+ `within()` 包含校验（继承 core 的路径安全）；栈文件端点只接受逻辑路径并做 `path.relative` 防穿越。

## 路线与测试

旧客户端的历史设计记录在 `engine/design/engine-gui-*`（`engine-gui-vue`、`engine-gui-redesign` 等归档保留）。
2026-12-25 老客户端退役后，本目录只保留本机服务；WinUI 客户端（`engine/gui-winui/`）是唯一发布客户端。

```
cd engine/gui && pnpm test    # node --test，92 例（API 契约层；与旧前端实现解耦）
cd engine/cli && node --test  # 167 例（core 契约：doctor/check/组合激活/门禁 + stack/stack-store/stack-market/pipeline-generic）
```

## 依赖说明

- 运行时依赖 `highlight.js`（唯一；markdown 代码高亮，MIT；缺失时降级）
- 无 devDependencies（旧 Vue 构建链已删除）
