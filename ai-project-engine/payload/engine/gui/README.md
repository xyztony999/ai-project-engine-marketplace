# engine-gui — 跨项目工作台（Vue 3 + Vite，浏览器/--app 窗口）

三视图工作台：**项目列表（只读卡片）→ 项目详情（状态与操作 / 激活 / 文档）+ 全局设置（引擎位置）**。
每仓实时读取引擎版本 / 激活链 / doctor 判定；文档视图承接原 doc-center 能力（树 / markdown 渲染 /
INDEX 状态板 / 全文搜索 / mermaid 图）。**Electron 已退场**（00-decisions D-2/D-6）：桌面形态由 **Tauri 壳**承载（7.7MB exe：WebView2 窗口 + spawn 系统 node 跑 server + 端口占用复用 + 单实例锁 + 退出双保险收尸）；浏览器 `--app` 为零构建备选。

```
server.js        零依赖 HTTP 服务（127.0.0.1）：API + www-dist 静态层（未构建返回降级页）+ --open[=app] 启动器
lib/engine.js    引擎位置解析/校验（E-ROOT-1~4）/core 加载（settings.engineRoot ?? 自动探测）
lib/registry.js  项目注册表（~/.ai-project-engine/projects.json，仅存路径、备注与开源手动标注；支持改绑）
lib/docs.js      文档域：树（根目录约定文档单独成节）/ 单篇读取（服务端渲染）/ INDEX 状态板 / 全文搜索
lib/opensource.js  开源自动识别（只看项目根目录的许可证文件与 package.json 的 license 字段；纯函数、不抛错）
lib/md.js        极简 markdown → HTML 渲染器（XSS 安全：输入整体转义，仅生成受控标签）
src/             Vue 3 前端（Vite + SFC：App/ListView/DetailView[Ops·Activate·Docs]/SettingsView）
www-dist/        构建产物（gitignore；npm run build 产出）
index.html / vite.config.js   Vite 入口与构建/代理配置（/vendor/* 构建期外置）
```

- **依赖账本（D-1）**：运行时依赖仍仅 `mermaid`（/vendor/ 服务）；`vue`/`vite`/`@vitejs/plugin-vue`
  全为 devDependencies（构建期打包进 dist，运行时零新增）。
- **不经 CLI 输出**：server 经 lib/engine.js 动态加载 core（引擎位置可配置）。
- 注册表不是第二事实源：项目仓内的激活态/挂载态全部实时读取（doctor 逻辑）；开源自动识别每次实时读盘，
  登记表里只存用户的手动标注（`openSource` 布尔，缺键就按自动识别）。

## 用法

```
npm run build                                # 构建 Vue 前端 → www-dist/（首次/改动后必须）
node engine/gui/server.js [--port 47730]     # 打开 http://127.0.0.1:47730
npm run app                                  # server + 自动打开 Edge/Chrome --app 独立窗口（端口占用则复用实例）
npm run dev                                  # 开发模式（Vite :5173 热更新，/api 与 /vendor 代理到 47730）
npm run desktop                               # 构建 Tauri 桌面壳 → src-tauri/target/release/engine-gui.exe（7.7MB，需 Rust+MSVC）
npm run desktop:bundle                        # 同上 + NSIS 安装包；npm run desktop:dev = 壳开发模式
```

- **列表页**：卡片只读摘要（doctor 徽章/激活链/开源标签），整卡点击进详情；hover 显现「移除」。
  开源项目在卡片上显示「开源」标签，悬停说明依据（许可证文件 / package.json / 手动标注）。
- **详情页**：① 状态与操作（doctor/check/off/sync，报告就地展开）；② 激活（业务单选可空 +
  技术栈多选——含**引擎随发栈**（标「引擎」来源），一次「应用」组合激活，幂等）；③ 文档。
  另有**功能模块区**：列出功能模块的名称、状态与五段进度，支持进度卡片（默认）/ 清单表 /
  状态看板三种显示形态，标题行可直接切换。头部显示同样的开源标签，支持备注内联编辑、
  **改绑路径**（id/备注不变）与**开源标注**（自动识别 / 开源 / 不开源三选；手动值优先，
  选「自动识别」清掉手动标注、回到自动识别）。
- **设置页**（顶栏引擎徽标进入）：配置引擎仓位置（校验 engine-manifest.json/cli 包/core 可加载，
  PUT 后 core 热更新）；`恢复自动探测` 回到 GUI 所在仓；选择**功能模块显示形态**（进度卡片 /
  清单表 / 状态看板，默认进度卡片；所有项目共用一份，与详情页功能模块区标题行同步）。
  路径粘贴（Shift+右键 → 复制文件地址）。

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

安全边界：仅监听 127.0.0.1、无鉴权（本机工具，勿暴露局域网）；静态层（dist/mermaid）扩展名白名单 +
路径包含校验；所有项目路径经 `validateRoot` 锚定 + `within()` 包含校验（继承 core 的路径安全）。

## 路线

1. ✅ 增量 1-4（计划⑤）：状态板/操作面板/文档视图/Electron 壳/mermaid/原生目录选择/备注 PATCH
2. ✅ **engine-gui-redesign**（2026-09-27）：三视图/全局引擎设置/改绑/栈直选组合激活（core.activateCombo
   + doctor 三态/包含判定 + 轻仓 bundled 修复）
3. ✅ **engine-gui-vue**（2026-10-02，`engine/design/engine-gui-vue/00-decisions.md`）：Vue 3 + Vite 重写前端
   （行为与 redesign 版一致）；Electron 退场；dist 服务 + 未构建降级页；**+ Tauri 桌面壳**（D-6：7.7MB exe，
   spawn node + Job Object/Exit 双保险收尸，实测强杀/优雅关闭均无孤儿进程）

## 测试

```
cd engine/gui && npm test     # node --test，101 例（API 契约层与静态层双态断言；与前端实现解耦）
cd engine/cli && npm test     # 111 例（core 契约：doctor/check/组合激活/门禁）
```

## 依赖说明

- 运行时依赖 `mermaid`（唯一；文档视图画图，MIT）
- devDependencies：`vue` / `vite` / `@vitejs/plugin-vue`（构建期；`npm run build` 打包进 www-dist）
- 未构建 dist 时：API 全部可用，页面返回构建提示页
