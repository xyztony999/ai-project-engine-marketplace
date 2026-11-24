# 多工具执行方式（工作流与多代理）— 00 短决策

| 属性 | 值 |
|------|-----|
| 模块 | multi-tool-tracks（Codex / Cursor / DSH 的执行方式接入） |
| 版本 | v1.0（引擎 1.0.4，随入口归位与 /fix 同一版） |
| 状态 | 已确认 |
| 日期 | 2026-11-24 |

> 需求原话："这个创建和启动工作流在各个工具里（例如 zcode、codex、cursor、DSH）是不是命令不一样？" → "codex 那是否直接走多代理模式？" → 同意"先做多代理轨，再做 DSH 工作流模板，入口按环境给选项"。

## 1. 调研结论（官方来源 + 本机核实）

| | ZCode | DSH | Codex | Cursor |
|---|---|---|---|---|
| 工作流脚本 | 有（CreateWorkflow） | 有（`workflow` 工具，默认组合启用） | 没有 | 没有 |
| 子代理并行 | 有 | 有 | 有（默认开启） | 有 |
| 后台运行 | 有 | 有 | 没有，一轮内等齐 | 有后台子代理，仍属当前会话 |
| 暂停等用户 | 有（hole） | 没有 | 没有，要分回合 | 没有硬暂停 |
| 按退出码检查 | 有（world.run） | 没有 | 没有 | 靠 hooks 变通 |
| 续跑或修订 | 有 | 官方明写不支持 | 未确认 | 子代理可按 ID 续聊 |
| 插件带代理定义 | 能 | 不适用 | 不能 | 能 |

依据：

- **Codex**：官方子代理文档与配置参考。要点：只在明确要求时才派生子代理；比单代理更费 token；内置 `default` / `worker` / `explorer`；工具为 `spawn_agent` / `send_input` / `resume_agent` / `wait_agent` / `close_agent`。插件只含 skills、apps、MCP servers，本机 12 个已装插件的清单都没有 agents 组件。技能目录里的 `agents/openai.yaml` 只是显示信息，不是子代理定义。
- **Cursor**：官方子代理文档。子代理可并行、独立上下文、前台或后台；自动委派或 `/名字` 显式调用；插件清单支持 agents。hooks、云端 Agent、命令行几条来自后台调查引的官方页面，未逐条复核。
- **DSH**：官方仓库的包说明与 `docs/tool-catalog.md`。`workflow` 工具的脚本是纯 JavaScript，钩子只有 `agent()` / `parallel()` / `pipeline()` / `phase()` / `log()`；已知限制里明写不能续跑（No journaling or resume）。该包至少从 0.2.0-rc.2 就存在。

调研过程中，一个后台调查子代理因账户速率限制（1302）中断，另一个用了约 400 万 token；之后改为定向查官方仓库。

## 2. 决策

| # | 决策 | 内容 | 理由 |
|---|------|------|------|
| MT-1 | 按能力探测，不按客户端名 | 入口分别探测"有没有工作流""有没有子代理"，只给探测通过的选项 | 同一个客户端在不同会话里能力可能不同（ZCode 的 dynamic-workflows 技能可以没启用）；探测方式对客户端新增能力也成立 |
| MT-2 | 三种执行方式 | 会话编排（任何客户端）/ 多代理（有子代理）/ 工作流（ZCode、DSH） | 多代理是 Codex、Cursor 拿到并行与上下文隔离的唯一途径；工作流只在两个客户端有 |
| MT-3 | 多代理轨由主会话编排 | 每个阶段组派一个子代理；门控与命令检查留在主会话；子代理不向用户提问。对应执行注册表已有的 `subagent` 方式，不新增 mode | 纯指令文本，各客户端通用；子代理不能启动工作流，也不该阻塞等用户 |
| MT-4 | 默认推荐 | ZCode 推荐工作流；DSH 推荐多代理；Codex、Cursor 不设默认，入口问一次 | ZCode 工作流能暂停、能跑命令、能续跑；DSH 工作流这三样都没有，门控同样要回到对话；多代理比单代理费 token，不该替用户默认 |
| MT-5 | DSH 工作流分两段 | 设计段（`dsh-design.js`）与代码段（`dsh-code.js`）分开提交；Gate 1、编译与测试、Gate 2 由主会话在两段之间和之后执行 | DSH 工作流脚本不能跑命令、不能暂停等用户 |
| MT-6 | Codex 用内置代理，不定义角色 | 派生内置 `worker` / `explorer`，要求写在派生指令里 | 插件不能带代理定义；自定义代理文件格式被官方标为实验性 |
| MT-7 | `/fix` 任何客户端都只用会话轨 | 不设选择题，也不用多代理 | 并行省的是时间不是 token，与 /fix 的目的相悖 |
| MT-8 | pipeline agent 被直接点名时不开工 | 在子代理上下文里没收到入口输入，只返回"需要先走入口" | Cursor 里子代理可用 `/名字` 调用，引擎同时有命令 `/pipeline` 和同名子代理，直接触发子代理会绕过入口 |

## 3. 落地清单

| 文件 | 变更 |
|------|------|
| `engine/05-workflow-adapter.md` | 改题为"执行方式适配"：§1 能力探测（按能力、分客户端）、§2 按探测结果给选项；新增 §9 DSH 工作流轨、§10 多代理轨；原 §3-§7 标注为 ZCode 专属，章节编号不变 |
| `engine/workflows/dsh-design.js`、`dsh-code.js` | DSH 工作流模板（脚本函数体 + META），模板带槽位 |
| `.claude/commands/pipeline.md`、`design.md`、`fix.md` | 入口改为能力探测 + 按能力给选项；三种方式的执行分支 |
| `.claude/agents/pipeline.md` | 只负责会话编排模式；没收到入口输入时不开工；分派说明改为环境无关表述 |
| `engine/01-pipeline-definition.md` | 注册表 mode 语义去掉 ZCode 专属说法；/fix 不用多代理 |
| `engine/cli/lib/codex.js`、`dsh-skill.js`、`pack.js` | Codex 路由技能、DSH 技能、市场仓 README 的执行方式说明同步 |
| `engine/manual/03-commands.md`、`07-workflows.md`、`README.md` | 手册同步；第 7 章改为覆盖三种方式与各客户端 |

## 4. 验证

- DSH 两个模板的控制流测试收在 `engine/cli/test/workflow-templates.test.js`（6 例，桩钩子）：META 可解析、设计四步顺序与提示词交接、中途失败提前返回、最后一步失败的返回、前后端并行、一端失败保留另一端。验证的是脚本逻辑与提示词，不是 DSH 引擎的真实行为
- cli 测试 102/102、gui 测试 46/46；四栈 C-09 通过；`pack --target market` 后三条分发渠道都含新模板与新说明

## 5. 未验证（交接时说明）

- DSH 引擎里模板的真实表现（schema 校验、后台运行、完成通知）
- Codex 里用户在入口选多代理后，模型是否照做派生
- Cursor 里 `/pipeline` 触发的是命令还是同名子代理（MT-8 是对后者的防护，是否需要取决于实测）
- 用户所装 DSH 版本的默认组合是否与官方主干一致
