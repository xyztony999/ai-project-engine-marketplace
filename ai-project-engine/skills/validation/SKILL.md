---
name: validation
description: 验证技能 - Gate 1(设计→代码门控) 和 Gate 2(代码→交付门控)，检查项按激活链分层组装
---

# AI Project Engine: validation

本文件所在目录向上两级为插件根；引擎根固定为插件根下的 payload/。
以本技能文件的绝对路径解析插件文件；目标项目根是用户正在操作的工作区，二者不得混淆。
先读 ../../payload/rules/engine-rules.md（存在时）与 ../../payload/engine-manifest.json。
所有 engine-cli 操作使用 payload 内的入口，并显式传 --root "<目标项目绝对路径>"。
项目 .claude/settings.json、.claude/.profile-mounts.json 和 CLAUDE.md 是引擎兼容状态，由 CLI 维护。
Codex 不会自动加载这些文件。执行阶段前读取项目 CLAUDE.md 的 Profile 绑定节、
.claude/settings.json 与挂载记录，显式加载激活链的规则、知识注入、技能和 agent 文件。
业务 profile 从项目 profiles/ 解析；项目缺少的内置栈从 payload/profiles/ 解析。
读取 ../../payload/skills/validation/SKILL.md，按其中流程执行当前用户输入。
其中 $ARGUMENTS 表示本次技能调用的用户参数；/profile、/design 等表示相应工作流，使用对应技能或直接读取其文件。
遇到调用 pipeline agent，读取 ../../payload/agents/pipeline.md 并执行编排流程。
其他 agent/skill 按激活链挂载路径读取；可用子代理时委派，否则在当前会话执行相同职责，不假设 Claude 工具存在。
执行方式按执行注册表（payload/engine/01-pipeline-definition.md §6）分派；其中 workflow 模式依赖 ZCode 动态工作流，
Codex 环境不可用——一律降级为当前会话执行（session）并向用户说明，产物落点与状态协议不变。
use/off/sync 后重新读取项目状态和绑定文件；Gate 判定与确认要求按引擎规范执行。
