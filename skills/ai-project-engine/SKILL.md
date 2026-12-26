---
name: ai-project-engine
description: AI 工程化流水线引擎：需求→设计(D0-D4)→代码生成→双门控交付；profile 管理 /design /pipeline /feature /validate /review /fix /stack 全流程
---

# AI Project Engine（DSH 技能形态）

> 本技能目录**自包含**：SKILL.md 所在目录即为技能根，全部资产在 `references/` 下。
> 目标项目仓是用户正在操作的工作区，二者不得混淆；所有 engine-cli 操作显式传 `--root "<目标项目绝对路径>"`。

## 引擎入口

- 规则（先读）：`references/rules/engine-rules.md`；引擎清单：`references/engine-manifest.json`
- engine-cli（确定性操作）：`node <本技能目录>/references/engine/cli/bin/engine-cli.js`
  （doctor / list / check / use / off / sync / doccenter / stack / pack；`--json` 机器可读；退出码 0/1/2/3）
- 操作手册（面向人，含排障 FAQ）：`references/manual/` 未随精简打包时以 `references/engine/` 手册族为准

## 意图路由

按用户意图读取对应文件并**按其流程执行当前请求**：

| 用户想做的事 | 读取并执行 |
|--------------|-----------|
| 管理/激活/校验 profile（列表·创建·知识冷启动·use·off·sync） | `references/commands/profile.md` |
| 只做设计（D0-D4 + Gate 1） | `references/commands/design.md` + `references/skills/design/SKILL.md`（方法论在 d1~d4 分册按需加载） |
| 端到端流水线（设计→代码→双门控） | `references/commands/pipeline.md`（遇到 pipeline agent 读 `references/agents/pipeline.md`） |
| 只生成后端代码（B1-B7，按激活栈编排） | `references/commands/feature.md` |
| 验收门控（Gate 2） | `references/commands/validate.md` + `references/skills/validation/SKILL.md` |
| 修一个问题 / 做小改动（轻量，不跑全量门控） | `references/commands/fix.md` + `references/skills/fix/SKILL.md` |
| 看一眼改动有没有问题（轻量代码评审，只评不改） | `references/commands/review.md` + `references/skills/review/SKILL.md` |
| 技术栈管理（list/search/install/update/remove/scaffold/adopt；remove 别名 delete/uninstall，forget 为弃用别名） | `references/commands/stack.md` |

## 执行纪律

1. 项目状态（`.claude/settings.json`、`.claude/.profile-mounts.json`、CLAUDE.md Profile 绑定节）不会自动加载——
   执行阶段前**显式读取**；业务 profile 从项目 `profiles/` 解析，技术栈来自本地用户栈库（`~/.ai-project-engine/stacks`），缺栈用 `engine-cli stack install <name>` 从独立栈仓安装（或客户端技术栈广场）。
2. 槽位（{ws.*}/{stack.*}/{engine.*} 等）按激活 profile 的 manifest 心智替换后执行；未激活引导用户先 use。
3. 执行方式在入口探测后选择（`references/engine/05-workflow-adapter.md` §1-§2、§9-§10）：本会话有 `workflow` 工具 → 可选工作流模式，
   模板在 `references/engine/workflows/dsh-design.js`（设计四阶段）、`dsh-code.js`（前后端并行）与 `dsh-fix.js`（修复；/fix 点名工作流时用），门控与命令检查回到主会话做；
   有 `subagent` 工具 → 可选多代理模式（主会话编排、各阶段派子代理）；都没有 → 当前会话执行。
4. 子代理不向用户提问；派生指令要自包含（资产文件路径、产物落点、状态写回要求）。产物落点与状态写回协议在任何方式下不变。
