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
pnpm test                                    # node --test（81 例）
```

- 桌面客户端（WinUI）会自己拉起本机服务并做端口探活/复用；手动启动只用于开发调试与测试。
- 浏览器打开 `http://127.0.0.1:47730/` 现在返回 404：旧界面已退役，本服务只提供接口与老版文档中心独立页。
- 旧 Vue 端测试已随客户端删除（原 `test/i18n.test.mjs`、`test/idea-import.test.js`、`test/timefmt.test.js`）；
  对应逻辑的现役实现与测试在 WinUI 客户端（`IdeaImport.cs`、`LocalTime.cs`）与服务端测试里。

## API（本机）

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/projects | 注册表清单 |
| POST | /api/projects `{root, note?, openSource?}` | 添加（validateRoot 锚定，非引擎仓拒绝；openSource 布尔 = 存手动标注，缺省/null = 按自动识别） |
| PATCH | /api/projects/:id `{note?, root?, openSource?}` | 改备注 / **改绑路径**（root 变更走 validateRoot，id 不变）/ 改开源手动标注（true/false 写入，null 清除回到自动识别） |
| GET | /api/projects/detect-open-source?root=… | 按路径识别是否开源（添加表单预勾用；只读、路径不必已登记） |
| DELETE | /api/projects/:id | 移除（不动项目仓） |
| GET | /api/overview | 舰队总览：每仓 engine 版本 + 激活链 + doctor 汇总 |
| GET/PUT | /api/settings `{engineRoot, moduleLayout}` | 引擎位置（PUT 校验 E-ROOT-1~4 + 落库 + core 热更新；null=自动探测）；功能模块显示形态 `moduleLayout` 取 `cards` / `list` / `board`（缺省 `cards`，非法值 400 不落盘） |
| GET | /api/projects/:id/profiles | profile 清单（含 origin: project/engine 与 selectableAsStack） |
| POST | /api/projects/:id/doctor \| check `{name?}` \| use `{name}` \| off \| sync | 对应 core 操作，返回结构化报告 |
| POST | /api/projects/:id/activate `{business?, stacks[]}` | **组合激活**（纯栈/业务⊕直选叠加；core.activateCombo） |
| GET | /api/projects/:id/docs \| doc?path= \| index-board \| search?q= | 文档四端点（树按项目文档（根目录）/ 引擎手册（engine/）/ 链内 profile 分节；渲染/状态板/搜索） |

安全边界：仅监听 127.0.0.1、无鉴权（本机工具，勿暴露局域网）；老版文档中心静态层扩展名白名单 +
路径包含校验；所有项目路径经 `validateRoot` 锚定 + `within()` 包含校验（继承 core 的路径安全）。

## 路线与测试

旧客户端的历史设计记录在 `engine/design/engine-gui-*`（`engine-gui-vue`、`engine-gui-redesign` 等归档保留）。
2026-12-25 老客户端退役后，本目录只保留本机服务；WinUI 客户端（`engine/gui-winui/`）是唯一发布客户端。

```
cd engine/gui && pnpm test    # node --test，81 例（API 契约层；与旧前端实现解耦）
cd engine/cli && node --test  # 120 例（core 契约：doctor/check/组合激活/门禁）
```

## 依赖说明

- 运行时依赖 `highlight.js`（唯一；markdown 代码高亮，MIT；缺失时降级）
- 无 devDependencies（旧 Vue 构建链已删除）
