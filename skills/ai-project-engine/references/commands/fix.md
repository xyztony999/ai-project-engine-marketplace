---
description: 修复模式（轻量流水线）— 修一个已交付模块里的问题或做小改动：只改受影响的部分，只做轻量验证。
---

修复模式：已跑过流水线的模块里，修一个问题（功能不符、报错）或做小改动（文案、交互、字段、枚举、接口、规则、状态、事件）。只处理这一个问题，不重跑整条流水线。

参数: $ARGUMENTS（问题描述；可带模块名）

执行:
1. 调用 fix skill（`.claude/skills/fix/SKILL.md`——流程、边界、验证口径与报告格式以它为准；先完成它的 Profile 绑定第 0 步；未激活 profile 时引导 /profile use，纯引擎态除外）
2. 入口（主会话）：定位 → 问题陈述 → 判定受影响面 → 修复计划确认（一道选择题；只改一处的小改可免问，阈值见 skill Step 3）
3. 执行方式：按执行注册表的 `fix` 键（{engine.doc.pipeline-definition} §6）——默认会话轨，不做模式选择题、不用多代理；用户点名工作流时才走工作流轨（ZCode `engine/workflows/fix.dwf.ts`、DSH `engine/workflows/dsh-fix.js`，见 {engine.doc.workflow-adapter}；两端代码修复可并行）
4. 按 skill 的 Step 4–6 执行到底：只改受影响项 → 轻量验证（最多 3 轮）→ 写回与交付

不适用时转出口：新模块/新页面/新增业务域或聚合根 → /design；需求说不清 → /design；跨多个模块 → /pipeline；从未通过 Gate 2 → 先 /validate。

交付时说清：改了什么、验证了什么、没验证什么（全量门控没跑，要升级用 /validate），以及按 RELEASING.md 的发版建议。
