# 08 维护与排障

> 维护者篇：引擎仓怎么发版、插件市场怎么运转、图标在哪、出问题怎么查。使用者只需 FAQ 一节。

## 1. 仓库与分发拓扑

| 仓库/服务 | 角色 |
|-----------|------|
| 引擎源码仓（本仓，私有） | 唯一事实源：`.claude/` 技能命令 + `engine/` 手册与 CLI/GUI + `profiles/` 引擎随发栈 |
| 插件市场仓（`ai-project-engine-marketplace`，私有） | main 分支 = 打包产物，**CI 自动发布，勿手改**；ZCode/Cursor 都订阅它 |
| Cloudflare Pages（`stack-icons`） | 插件图标公网地址（中性名，不含账号与产品名）；URL 记录在 engine-manifest `brand.png_url` |
| GitHub Releases | 桌面客户端安装包：`client-latest` 预发布滚动最新 + `v*` 正式版 |

同事接入 = 市场仓开读权限 → 两端各自添加该 GitHub 市场安装。

## 2. 发版流程

```
改代码 → 测试全绿（engine/cli: node --test；engine/gui: npm test）
→ 三处版本同步 bump（engine-manifest.json / engine/cli/package.json / engine/gui/package.json）
→ 提交推送 main
→ 打 tag：git tag v<版本> && git push origin v<版本>
```

`v*` tag 自动触发两条 CI：

| 工作流 | 做什么 |
|--------|--------|
| `publish-marketplace` | 校验 tag=manifest 版本 → 测试 → `pack --target market` → deploy key 推送市场仓 + 同名 tag |
| `desktop-client` | GUI 测试 → Tauri 构建 → `client-latest` 滚动更新 + 正式 Release |

注意：tag 与 manifest 版本不一致会被 CI 拒绝；发布后各端**刷新市场→更新→重启会话**才生效。

## 3. 打包目标（engine-cli pack）

| target | 产物 |
|--------|------|
| `all`（默认） | payload + zcode/claude/codex 三壳 → `dist/engine-plugin/`（本地试点用） |
| `market` | 统一市场结构（单插件目录挂三份清单 + 接入脚本）→ CI 用 |

规则：打进 payload 的资产由 `engine-manifest.json` `ownership.engine` 决定——**新随发栈必须登记**
（`/stack scaffold|adopt` 已自动登记）。

## 4. 图标与品牌

- 图形唯一事实源：`engine/brand/brand.mjs`。改后跑 `node engine/gui/scripts/gen-icon.mjs`
  （生成全部尺寸），再 `npx wrangler pages deploy engine/brand --project-name stack-icons` 更新公网图标
- wrangler 未登录时先 `npx wrangler login`；Cloudflare 控制台 Workers & Pages → Pages → stack-icons 看部署

## 5. 诊断工具链

```
engine-cli doctor          # 激活态对账 D-01~D-14（挂载/状态/注入/磁盘一致性）
engine-cli check <name>    # 契约校验 C-01~C-11（FAIL 禁止激活）
engine-cli stack list      # 栈归属与占用一览
```

## FAQ

**Q：改了引擎源码/更新了插件，会话里还是旧行为？**
插件是安装时的缓存副本。设置 → 插件 → 刷新市场 → 更新 → **重启会话**。核对：技能路径含新版本号。

**Q：`pack --target market` 报 EBUSY？**
shell 工作目录停在 `dist/engine-plugin/market` 里锁住了目录——`cd` 出去重跑。

**Q：check 报 C-09 引擎纯净性？**
引擎资产正文出现了项目/栈专名。执行路径一律槽位化；参考示例行内标 `📎`，文档头部可做全文级声明。

**Q：安全扫描报 www-dist SSRF / doc-center Shell？**
www-dist 为构建产物，其中 fetch 均为同源本机 API 封装（服务端零出站请求），历轮已源码级核实为误报；
`engine/doc-center/` 为按需原样复活的历史代码。建议扫描排除 `engine/gui/www-dist/`。

**Q：doc-center.json 想强制按最新设计重建？**
`engine-cli doccenter --force`（无 `_generated` 标记的手工编辑文件默认保护）。

**Q：多引擎/测试要指定引擎根？**
环境变量 `APE_ENGINE_ROOT`（须含 engine-manifest.json）。

**Q：GUI 测试偶现 pipeline 用例失败？**
`improvements.test.js` 的 pipeline 用例为已知既有失败（与最近改动无关），修复归 GUI 轮次。

## 6. 版本与兼容

- 版本号三处同步（有测试守着）；`apiVersion: 1` 为 profile 契约主版本
- 插件模式下项目仓不携带引擎拷贝；复制模式（无插件环境）项目仓含 engine/ 树，`{engine.*}` 槽位语义一致
