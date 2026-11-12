# 插件化改造 — 00 决策定稿（P 系列）

| 属性 | 值 |
|------|-----|
| 模块 | engine / 引擎分发模型 |
| 版本 | v1.0 |
| 状态 | 定稿（2026-09-26，源自与用户的架构讨论） |
| 前置 | 计划①已完成（core/CLI/命令委托/GUI 三形态全实测） |

## 1. 目标架构：四件套分工

| 角色 | 职责 | 形态 |
|------|------|------|
| **引擎仓**（本仓） | 引擎本体唯一事实源：方法论演进、版本管理、新项目孵化器（0→1 阶段 profile 在此冷启动，代码仓成型后整体迁出） | 本仓，发布为插件 |
| **插件** | 分发：design/pipeline/validation 技能 + /命令族 + 引擎手册 + 技术栈 profile（L1+L2） | ZCode / Claude Code 双壳，payload 共享 |
| **客户端**（engine-cli/GUI） | 状态：各仓档案卡读写（use/off/check/doctor/sync）+ 舰队总览；随插件装机，一次安装管理所有项目 | 已建成（v0.3.x） |
| **项目仓** | 代码 + 业务文档 + `profiles/<业务>/`（L3）+ 激活状态 | 轻仓，不含引擎拷贝 |

分发模型沿革：~~复制进各仓~~ → 插件分发（本决策）。复制模式保留为过渡兼容；`engine-cli upgrade`
仅服务不走插件的存量仓，不再是路线必选项。

## 2. 设计红线（三条不变量）

1. **插件 payload 永远无状态**——只装内容（技能/命令/手册/栈规范）；禁止任何用户级激活状态或用户级知识注入。
2. **激活状态只落项目仓**——settings.json env / CLAUDE.md 绑定区 / 挂载记录（插件化时瘦身为单文件档案卡，见 P3）。
3. **跨项目并发安全靠「无共享可变状态」**——状态各在各仓、会话以仓根为锚；一仓一会话为纪律边界，并发的 use 后写者胜（08 §7）。

## 3. 激活状态的定位（澄清记录）

激活状态 = 「通用技能 ↔ 具体项目」的对接配置（本仓哪个业务 profile + 哪些栈生效），**不是复制分发的遗留物**——任何分发模型下都必须存在。插件化后它变薄：栈资产不再挂载（插件自带），仅剩业务声明 + 知识注入行。

## 4. 施工路线

| 阶段 | 内容 | 状态 |
|------|------|------|
| **P1-1** 纯净性清欠 | 活文件槽位化（commands/skills/spec/guide 引用改 `{stack.*}` 槽位与中性表述）；历史设计文档按 E1 既定约定补「📎 全文级参考实现声明」；C-09 检查器实现对齐两级白名单（文档级+行级） | ✅ 2026-09-26：gitid 11/11 PASS，两栈 C-09 转 PASS（整体 WARN 仅剩 C-08 环境变量） |
| **P1-2** 路径解耦 | 引擎资产清单（`engine-manifest.json`：引擎根标记 + docs 逻辑名表 + tools + 分发所有权边界）；`{engine.root}/{engine.doc.*}/{engine.cli}` 槽位族（解析规则常驻于 engine-rules.md「引擎根解析」，02-spec §3.2 v2.3 收录）；执行路径手册/工具引用全部槽位化；doctor 新增 D-14（清单有效性） | ✅ 2026-09-26：执行路径硬编码清零，真仓 doctor 14/14 PASS |
| **P2** 许可清理 | 盘点 5 个第三方技能（find-skills / mermaid-diagrams / pretty-mermaid / superpower / ui-ux-pro-max）：**引擎执行路径与全部手册零引用**（grep 清零）且均无许可/来源声明 → 全部移除，需求方从用户级技能市场安装；engine-manifest ownership 收缩为引擎自有（design/validation）；运行依赖仅 npm 声明的 mermaid（MIT）。**发布门槛达成：仓内无 vendored 第三方资产** | ✅ 2026-09-26 |
| **P3** 插件双壳 | `engine-cli pack`：按 manifest ownership 组装 payload（62 文件：命令×5 + skills×2 + 规则/agent + engine/ 手册与 cli/gui，node_modules 排除）并产出双壳——`dist/engine-plugin/zcode`（.zcode-plugin）与 `dist/engine-plugin/claude`（.claude-plugin），plugin.json schema 照抄本机已装插件实测结构，双壳共享同一 payload 副本，payload 根=引擎根（{engine.*} 槽位语义原样成立）。readEngineVersion 优先级改为 manifest → cli package → mounts.created_with（GUI 版本列适配插件模式项目仓） | ✅ 打包链 2026-09-26（真仓实打包验证）。**遗留**：① 双壳装机试点（本地 marketplace 安装→验证技能遮蔽/加载，需用户在客户端操作）；② 状态瘦身（三状态文件→.engine-profile 单卡）——独立机制重构，插件壳不依赖，暂缓；③ plugin.json license 为 UNLICENSED 占位，发布前由维护者选定 |
| **P4** 统一市场 | 需求：多机器 / 同事共用、ZCode 与 Cursor 一处更新。决策：① 独立私有市场仓 `xyztony999/ai-project-engine-marketplace`（main = 产物；同事只需市场仓读权限，不暴露源码仓）；② `pack --target market` 产出单插件目录挂 zcode/cursor/claude 三清单共享 payload，市场根写 `marketplace.json` + `.claude-plugin/marketplace.json`（ZCode github 源经 `git clone --depth 1` 查找这两处，私有仓走本机 git 凭据）与 `.cursor-plugin/marketplace.json`；Cursor 规则打包生成 `.mdc`（补 alwaysApply，源不改）；③ Cursor 接入：~~个人套餐无团队市场 → 目录联接脚本~~ **修正（用户实测，2026-11-08）**：Cursor 个人套餐可直接添加 GitHub 仓库为插件市场并安装（缓存目录以市场仓提交 SHA 命名 = 按提交跟踪更新），升为主路径；`install-cursor.mjs`（`~/.cursor/plugins/local/` 目录联接 + `--update` = git pull）降级为市场添加失败时的备用，两者互斥（否则同名插件重复加载）；④ 发布 = `v*` tag 触发 CI（校验 tag=manifest 版本 → 测试 → 打包 → deploy key 推送 + 同名 tag），保留手动触发 | ✅ 2026-11-08：market 目标 + CI + 市场仓/deploy key/secret 就绪；首发 v0.5.0；ZCode / Cursor 均以 GitHub 源订阅同一市场仓 |

## 5. 关联修订

- `engine/cli/README.md` 路线：upgrade 从必选降级为存量兼容项。
- C-09 白名单约定（对齐 04-asset-migration E1）：文件头部 40 行内含「📎 … 全文级 …（参考示例|参考实现）」声明 → 整文件放行；行级 📎/示例来自/参考实现 照旧。
- 引擎仓角色加「孵化器」：新项目 0→1 在引擎仓 profile 内 kb 冷启动，代码仓成型后 `profiles/<name>/` 整体迁出（先例：gitid）。
