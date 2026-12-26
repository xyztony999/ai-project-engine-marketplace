---
description: 验证生成代码是否符合架构规范（Gate 2），规则按激活链组装，输出验证报告。
---

# /validate

执行 Gate 2（代码→交付门控）：扫描代码 + 组装测试/覆盖率 + 前后端契约对齐，输出带严重级别的验证报告。

## 使用方式

```
/validate [代码路径]
```

前置：已激活 profile（Gate 2 的规则扫描依赖栈规则）。

## 执行步骤

1. 调用 validation skill（先完成其 Profile 绑定第 0 步；gate2 阶段执行方式按执行注册表 {engine.doc.pipeline-definition} §6 确定）
2. **按激活链组装检查项**：
   - 引擎机制：GR-01~06（`.claude/rules/engine-rules.md`）
   - 栈规则：激活栈 manifest 的 `stack.validation.rules`（项目仓或本地栈库；挂载后在 `.claude/rules/`，含栈自带检查清单 / selfcheck，如有）
   - 业务规则：激活 profile 的 rules/
3. 执行扫描：按组装后的检查项逐条给检查动作（grep / 文件核对 / 运行命令）与证据位置（清单口径见 validation skill Gate 2 节，以激活链 rules 为准）
4. 编译验证（{stack.build.command}）
5. 输出报告至 {ws.reports}/gate2-{date}-{module}.md
6. 判定：PASS → 交付 | WARN → 用户确认 | FAIL → 修复后重跑

## 集成到开发流程

/feature 的最后一步会自动调用本命令；也可在代码生成后单独运行。
