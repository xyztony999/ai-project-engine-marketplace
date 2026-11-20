# engine-gui Vue 3 重写 + Electron 退场 — 00 决策记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-02 |
| 形态 | plugin-ization 式短决策文档（实现层置换，行为契约不变，不走五件套设计） |
| 输入 | 讨论定案：摒弃 Electron + Vue 3 重写客户端；用户已确认「A. Vite+SFC」与「短设计→实施」 |
| 前置 | engine-gui-redesign（2026-09-27 交付的三视图/组合激活/引擎设置——本轮**全部行为原样保留**，只换实现层） |

> 📎 全文级参考实现声明（vue3-engine 等栈实名）：本文为历史决策文档，正文出现的栈名均为当时真实工作态的实名引用（非示例），按 C-09 文件级声明约定放行。

## D-1 前端形态：Vite + SFC（用户选定）

- `src/` SFC 源码 + Vite 构建 → `www-dist/`（gitignore）；入口 `index.html` 在 gui 根。
- **依赖账本**：`vue`/`vite`/`@vitejs/plugin-vue` 全部进 devDependencies（构建期打包，**运行时零新增**——运行时依赖仍仅 mermaid，经 /vendor/ 服务）。
- 开发态：`npm run dev`（Vite :5173，proxy `/api` + `/vendor` → 47730）；`npm run build` 产出 dist；`npm start`/`npm run app` 服务 dist。
- 路由不引 vue-router：三视图 hash 路由 ~20 行自实现（依赖最小化）。

## D-2 Electron 退场

- 删除 `desktop/`（main.js/preload.js）与 electron devDependency、`npm run desktop`。
- 替代：`server.js --open[=app]`——监听后 spawn 浏览器；`app` 模式优先 `msedge --app=URL`
  （回退 chrome --app，再回退默认浏览器）。**端口被占 → 复用既有实例**（只开窗口不启服，沿用原 Electron 判定语义）。
- 原生目录选择随之消失：前端粘贴回退本就存在（"浏览器版请粘贴路径"），保留该提示按钮。

## D-3 dist 服务与降级（server 静态层）

- server 静态服务改为：`/` 与 `/assets/*` → `www-dist/`（扩展名白名单 + 路径包含校验，沿用安全边界）。
- **未构建降级**：dist 缺失时返回内联极简提示页（"npm install && npm run build，或 npm run dev"）——API 全部可用，e2e 的 API 级用例不受影响。
- 旧 `www/` vanilla 前端**删除**（单一事实源，不维护双前端）；`/app.js`、`/style.css` 旧静态路由移除。

## D-4 pack 链与纯净性

- pack payload 含 GUI 源码形态（src/ + 构建配置），dist 不入库；pack 时是否现场构建留待需要时裁决（当前双壳场景用户侧有 node，自行 `npm run build` 即可）。
- **不把 vue3-engine 组合激活进引擎仓**（保持纯引擎态，不动用户工作态）；代码风格对齐 vue3-engine 规约精神（组合式 API、SFC 单文件组件）。深度 dogfood（真挂栈）由用户后续自行决定。

## D-6 桌面形态演进：Tauri 壳（2026-10-02 追加，修订 D-2）

D-2 的"浏览器 `--app` 替代"在用户体验验收时被否（"不是那种浏览器app"）——桌面形态升级为 **Tauri 2 壳**：

- `src-tauri/`（~120 行 Rust）：窗口（WebView2 加载 http://127.0.0.1:47730/）+ spawn 系统 node 跑 server.js
  （CREATE_NO_WINDOW）+ 端口占用则复用既有实例 + 单实例锁（tauri-plugin-single-instance）。
- **子进程生命周期双保险**：优雅关闭走 RunEvent::Exit 杀子进程；强杀/崩溃走 Windows Job Object
  （KILL_ON_JOB_CLOSE，内核层终结）——两条路径实测验证。
- 排障记录：canonicalize 的 `\\?\` verbatim 前缀会让 node 主模块解析失败（spawn 后即崩），Rust 侧剥前缀修复；
  windows 子系统无控制台 → 壳日志写 `%TEMP%/engine-gui-shell.log`。
- 产物：`src-tauri/target/release/engine-gui.exe`（**7.7MB**，对比 Electron ~150MB+）；构建需 Rust + MSVC
  工具链（`npm run desktop`），运行时要求系统 node 与 WebView2（Win10/11 自带）。
- 前端/服务端零改动；`--open=app` 浏览器形态保留为零构建备选。图标 `scripts/gen-icon.mjs` 零依赖生成。
- （2026-11-11 追记）浏览器 `--app` 窗口形态已退役——真客户端化轮（gui 0.5.0）以 Tauri 一体化标题栏为唯一客户端形态：`engine-gui.cmd` 与 server.js `--open` 启动器删除，`npm start` 保留仅作开发调试。

## D-5 不变项（安全边界重申）

- server API 路由与 core 一行不改（除静态层与 --open）；127.0.0.1 无鉴权边界不变；
  e2e 7 例 API 用例原样有效；静态页用例按"有 dist 断言挂载点 / 无 dist 断言降级提示"双态适配（模式对齐 mermaid 用例）。

## 实施影响面

| 资产 | 改动 |
|------|------|
| `engine/gui/src/`（新增） | Vue 3 应用：api/format 模块 + composables（overview/settings）+ App/ListView/DetailView(Ops·Activate·Docs)/SettingsView |
| `engine/gui/index.html`（新增）+ `vite.config.js`（新增） | Vite 入口与构建/代理配置 |
| `engine/gui/package.json` | scripts（dev/build/app）+ devDeps（vue/vite/plugin-vue）；删 electron |
| `engine/gui/server.js` | 静态层（www-dist + 降级页）+ `--open[=app]` 启动器 |
| `engine/gui/www/`、`engine/gui/desktop/` | 删除 |
| `engine/gui/test/gui.test.js` | 静态页用例双态适配 |
| `engine/gui/README.md`、`engine/INDEX.md` | 用法/路线/登记更新 |
