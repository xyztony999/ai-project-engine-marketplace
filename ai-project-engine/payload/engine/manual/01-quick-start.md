# 01 快速上手

> 目标：15 分钟内从零到「引擎带着你做设计」。已装好插件的可从第 3 步开始。

## 1. 安装插件

插件统一从一个公开 GitHub 市场分发（**ZCode 和 Cursor 都从这里装**）。市场地址
`github.com/xyztony999/ai-project-engine-marketplace`——公开仓，不用申请权限，直接添加即可。

**ZCode**：设置 → 插件 → 添加市场 → GitHub 源，填市场仓 `owner/name` → 安装 `ai-project-engine`。

**Cursor**：添加 GitHub 仓库为插件市场（填同一市场仓）→ 安装 `ai-project-engine`。

装好后的标志：技能列表出现 `ai-project-engine:design` / `ai-project-engine:validation`，
斜杠命令出现 `/pipeline` `/design` `/profile` `/feature` `/validate` `/stack`。

> 以后更新：两边都在插件页**刷新市场 → 更新**，然后**重启会话**（技能列表只在会话启动时加载）。

## 2. 认识你的三个角色

| 你在哪 | 用什么 |
|--------|--------|
| AI 会话里（ZCode / Cursor / Claude Code） | 斜杠命令 + 技能（第 3 章速查表） |
| 桌面客户端（WinUI 3，engine 工作台） | 项目总览 / 驾驶舱 / 领域视图 / 文档（第 4 章） |
| 终端 | `engine-cli`（profile/栈/文档数据的确定性操作，第 3 章末） |

## 3. 激活项目 profile

引擎按 **profile** 区分项目：一个业务项目 = `profiles/<项目名>/` 下的一份知识库 + 工作区约定。
在你的项目仓根（AI 会话内）：

```
/profile list          # 看这个仓有哪些 profile、当前激活了谁
/profile use <项目名>   # 激活（幂等；完成会提示重启会话生效）
```

- 项目还没有 profile？→ [第 5 章：新项目接入](05-new-project.md)（向导或七步，一次接入长期复用）
- 只想用技术栈规范跑代码生成？先 `/stack install <栈名>`（或桌面客户端「技术栈广场」）装进本地栈库，再 `/profile use --stacks <栈名>`（纯栈态，不需要业务 profile）

## 4. 跑通第一次设计

```
/design 订单管理
```

引擎会依次带你走（每步有确认点，不会静默推进）：

1. **D0 需求澄清**：一次一个问题地问你业务概念、角色、流程
2. **D1 架构**：生成业务架构 / 应用架构 / 功能清单三文档
3. **D2 PRD**：完备性检查 + DDD 领域建模（聚合根/领域对象）
4. **D3 API**：按你激活的技术栈规约逐章生成 API 设计
5. **D4 交互**：推断页面结构，确认后产出 PageSpec
6. **Gate 1**：设计产物质量门控（PASS/WARN/FAIL）

产物落在项目的 `workspace/` 各目录（具体路径由 profile 的槽位决定），状态写进 `INDEX.md`——随时可以中断，下次继续。

## 5. 继续往下走

| 想做什么 | 命令 |
|---------|------|
| 端到端一口气到代码 | `/pipeline <模块名>` |
| 只要后端代码 | `/feature` |
| 只要验收检查 | `/validate` |
| 已交付的模块修一个问题、做小改动 | `/fix <问题描述>`（轻量，不重跑整条流水线） |
| 管理技术栈（建/收编/改） | `/stack list` 起（第 6 章） |
| 看领域划分可视化 | 工作台「领域视图」（第 4 章） |

## 6. 常见第一坑

- **`/design` 提示未激活 profile** → 先 `/profile use`；新项目先走第 5 章接入
- **改了引擎没生效** → 插件是缓存副本：刷新市场 → 更新 → **重启会话**（详见[第 8 章 FAQ](08-maintenance.md#faq)）
- **ZCode 里想后台并行跑** → `/pipeline` 选「工作流模式」（第 7 章）
