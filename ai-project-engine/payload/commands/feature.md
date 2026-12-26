---
description: 一站式后端代码生成：从设计文档生成完整后端代码 + 测试（由激活技术栈驱动）。
---

# /feature

仅执行后端代码生成阶段（B1-B7），由激活技术栈 profile 的编排 agent 驱动。

## 使用方式

```
/feature
```

前置：已激活 profile（/profile use），且依赖链含后端栈（项目仓或本地栈库中 `type: techstack` 且 `stack.layers` 含 backend、已在激活链的 profile）。

执行方式：按执行注册表（{engine.doc.pipeline-definition} §6，含 profile execution: 覆盖）确定 backend 阶段的 mode（默认 subagent 委派栈编排 agent）。

运行后编排 agent 会询问：
- 设计文档路径（默认 `{ws.api}/{module}/api-{module}.md`）
- 代码输出目录（默认 {stack.code_root}）
- SQL 输出目录（可选）

## 执行流程（📎 阶段名以 node-nestjs-mongo 参考实现为例）

```
设计文档（数据模型 + 接口定义 + 状态机）
         ↓
   栈编排 agent（{stack.codegen.orchestrator_agent}）生成 tasks.md
         ↓
[T01] Schema + Repository
[T02] DTO + 错误码
[T03] Service
[T04] Controller
         ↓
[T05] 测试代码
[T06] 规范验证（GR-01/02 + 激活栈规则，见 engine-rules.md）
```

## 断点续跑

tasks.md 记录每个任务状态，随时可以：从 T{n} 继续 / 重新执行 T{n} / 跳过 T{n} / 查看进度。

## 相关

- 栈编排 agent：{stack.codegen.orchestrator_agent}（解析自激活栈 manifest；现行栈以 `engine-cli stack list` 为准）
- 栈规格：{stack.codegen.specs}（解析自激活栈 manifest）
