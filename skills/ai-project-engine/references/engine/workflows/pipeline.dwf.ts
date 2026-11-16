/* zcode-workflow
name: engine-pipeline
description: 引擎流水线（D1-D4 设计 → Gate1 → 后端/前端并行生成 → Gate2 → 交付）。D0 需求澄清已在主会话完成；阶段执行者按执行注册表注入 persona。
whenToUse: /pipeline 选择工作流模式时，按 engine/05-workflow-adapter.md 实例化本模板构建 CreateWorkflow 脚本
args:
  module:
    type: string
    required: true
    description: 模块名（如 sourcing）
  requirement:
    type: string
    description: D0 需求澄清报告摘要（主会话已完成 D0）
*/
// ============================================================================
// 参考模板（不是直接可运行脚本）——实例化时完成三类替换（见 05-workflow-adapter §4）：
//   1. 槽位替换：{ws.*}/{stack.*}/{conv.*} → 激活 profile 解析值
//   2. persona 注入：各 agent() 的 system ← 注册表 asset 正文（design 分册/栈编排 agent）
//      —— mode: session 的阶段不进工作流，从对应 phase 中删除并在主会话补做
//   3. 编译门控：world.run 命令按 {stack.build.command} 改写字面量（如 mvn / npm）
// 无后端栈（或无前端栈）时删除对应分支；纯前端模块 Gate2 的编译门控改前端构建命令。
// ============================================================================

interface StageResult {
  /** 本阶段产物的工作区相对路径清单 */
  artifacts: string[];
  /** 一句话结论：本阶段做了什么 */
  summary: string;
}

interface GateVerdict {
  /** PASS=继续；WARN=建议项待确认；FAIL=阻断 */
  verdict: "PASS" | "WARN" | "FAIL";
  /** 逐项检查要点（含编号，如 G1-03） */
  findings: string[];
  /** 门控报告路径 */
  report: string;
}

interface GateDecision {
  /** 用户确认后是否继续 */
  proceed: boolean;
  /** 修复指派（可选）：要求重跑 Gate 前先修复的问题清单 */
  fixes?: string[];
}

// 流水线看板：阶段卡片随 report 流动
artifact.board("stages", {
  key: "stage",
  status: "status",
  columns: ["todo", "running", "complete", "failed"],
  cardTitle: "stage",
  detail: [{ field: "note", label: "说明" }],
});

const moduleName = String(args.module);
const requirement = args.requirement === undefined ? "" : String(args.requirement);

// 设计四阶段共享一个子代理：跨阶段设计心智连贯（D2 读 D1 产物、D3 读 D2 领域模型）
const designer = agent("设计执行者", {
  system:
    // ← 实例化：design skill SKILL.md「Profile 绑定第 0 步」+ 对应 d1~d4 分册正文
    "你是引擎流水线的设计执行者。按激活 profile 绑定槽位后，严格按 design skill 分册方法论执行阶段任务；" +
    "产物按指定路径归档，归档后立即更新 {ws.index} 对应 stage 状态（断电安全）。不可裁剪章节禁止留占位符。",
});

phase("架构设计：BA/AA/FL 三文档联动");
report({ stage: "D1 架构设计", status: "running", note: moduleName }, "stages");
const d1 = await designer.ask<StageResult>(
  `模块「${moduleName}」。需求澄清摘要：${requirement}\n` +
    "执行 D1 架构设计（design skill d1-architecture.md）：BA/AA/FL 三文档联动，归档到 {ws.architecture}/；" +
    "若定义/变更了业务域或 DDD 域归类，运行 node {engine.cli} doccenter 同步领域视图数据（doc-center.json）。",
);
report({ stage: "D1 架构设计", status: "complete", note: d1.summary }, "stages");

phase("PRD 生成与领域建模");
report({ stage: "D2 PRD", status: "running", note: moduleName }, "stages");
const d2 = await designer.ask<StageResult>(
  `模块「${moduleName}」。执行 D2（design skill d2-prd.md）：先 PRD 完备性检查（G/T/N 三层），` +
    "再 DDD 领域建模（战略/战术/跨域），产物归档到 {ws.prd}/；领域划分或领域对象有变时运行 node {engine.cli} doccenter。",
);
report({ stage: "D2 PRD", status: "complete", note: d2.summary }, "stages");

phase("API 设计");
report({ stage: "D3 API", status: "running", note: moduleName }, "stages");
const d3 = await designer.ask<StageResult>(
  `模块「${moduleName}」。执行 D3（design skill d3-api.md）：功能类型判定 → 逐章生成 → ` +
    "机械自检表 M1~M5 + 逐条核查 → 变更摘要，接口规约按 {stack.api_spec}，归档到 {ws.api}/。",
);
report({ stage: "D3 API", status: "complete", note: d3.summary }, "stages");

phase("交互设计");
report({ stage: "D4 交互", status: "running", note: moduleName }, "stages");
const d4 = await designer.ask<StageResult>(
  `模块「${moduleName}」。执行 D4（design skill d4-interaction.md）：读取 {ws.api}/{module}/ 推断页面结构，` +
    "输出 PageSpec 到 {ws.interaction}/{usertype}/{module}/。",
);
report({ stage: "D4 交互", status: "complete", note: d4.summary }, "stages");

phase("Gate 1：设计门控检查");
report({ stage: "Gate 1", status: "running", note: moduleName }, "stages");
const gate1 = await agent("门控检查员", {
  // ← 实例化：validation skill SKILL.md 正文（Gate 1 节）
  system:
    "你是引擎流水线的门控检查员，只查不改。按 validation skill Gate 1 执行：检查项编号以 engine-rules.md " +
    "G1-01~G1-11 为唯一编号源；报告写入 {ws.reports}/gate1-{module}-{date}.md 并更新 {ws.index} 的 gates.gate1。",
}).ask<GateVerdict>(
  `模块「${moduleName}」。对 {ws.architecture}/{ws.prd}/{ws.api}/{ws.interaction} 下的 D1-D4 产物执行 Gate 1。`,
);
report({ stage: "Gate 1", status: gate1.verdict === "PASS" ? "complete" : "failed", note: gate1.verdict }, "stages");
if (gate1.verdict !== "PASS") {
  const decision = await hole<GateDecision>(
    "Gate 1 未通过，是否继续",
    `判定 ${gate1.verdict}。检查要点：${JSON.stringify(gate1.findings)}；报告：${gate1.report}`,
  );
  if (!decision.proceed) {
    return {
      conclusion: `模块「${moduleName}」在 Gate 1（${gate1.verdict}）按用户决定中止，设计产物已归档可续跑。`,
      findings: gate1.findings.map((f) => ({
        where: gate1.report, what: f, evidence: gate1.report,
        status: "verified", severity: gate1.verdict === "FAIL" ? "high" : "medium",
      })),
      verified: [`Gate 1 检查报告：${gate1.report}`],
      notCovered: ["代码生成与 Gate 2 未执行（Gate 1 中止）"],
    };
  }
}

phase("后端与前端代码生成并行");
// B/F 无依赖关系：各读各的设计文档，Promise.all 并行（有前端栈时两 ask；仅后端栈时删前端分支）
report({ stage: "B 后端", status: "running", note: moduleName }, "stages");
report({ stage: "F 前端", status: "running", note: moduleName }, "stages");
const [backend, frontend] = await Promise.all([
  agent("后端编排", {
    // ← 实例化：{stack.codegen.orchestrator_agent} 指向的栈编排 agent 正文
    system: "你是激活栈的后端代码生成编排者。按栈编排 agent 流程生成 tasks.md 并执行 B1-B7；完成后更新 {ws.index} backend 状态。",
  }).ask<StageResult>(
    `模块「${moduleName}」。读取 {ws.api}/ 设计文档，生成 SQL/Entity/Service/Controller/测试到 {stack.code_root}。`,
  ),
  agent("前端编排", {
    // ← 实例化：{stack.frontend_orchestrator_agent} 指向的栈编排 agent 正文
    system: "你是激活栈的前端代码生成编排者。按栈编排 agent 流程执行 F1-F4；完成后更新 {ws.index} frontend 状态。",
  }).ask<StageResult>(
    `模块「${moduleName}」。读取 {ws.interaction}/ PageSpec，生成页面/组件/路由/Mock 到 {stack.frontend_root}。`,
  ),
]);
report({ stage: "B 后端", status: "complete", note: backend.summary }, "stages");
report({ stage: "F 前端", status: "complete", note: frontend.summary }, "stages");

phase("Gate 2：交付门控检查");
report({ stage: "Gate 2", status: "running", note: moduleName }, "stages");
// 编译门控（GR-02）：确定性检查由命令决定 —— 实例化时按 {stack.build.command} 改写命令字面量
const build = await world.run("npm", ["run", "build"], { timeoutMs: 600_000 });
const gate2 = await agent("交付检查员", {
  // ← 实例化：validation skill SKILL.md 正文（Gate 2 节）
  system:
    "你是引擎流水线的交付检查员，只查不改。按 validation skill Gate 2 执行：规则按激活链组装" +
    "（引擎 GR-01~06 ⊕ 栈规则 ⊕ 业务规则），报告写入 {ws.reports}/gate2-{module}-{date}.md 并更新 {ws.index}。",
}).ask<GateVerdict>(
  `模块「${moduleName}」。对 B/F 产物执行 Gate 2 扫描与前后端契约对齐。编译门控已由脚本执行：exitCode=${build.exitCode}。`,
);
report({ stage: "Gate 2", status: gate2.verdict === "PASS" ? "complete" : "failed", note: gate2.verdict }, "stages");
if (gate2.verdict !== "PASS" || build.exitCode !== 0) {
  const decision = await hole<GateDecision>(
    "Gate 2 未通过，是否交付",
    `判定 ${gate2.verdict}，编译 exitCode=${build.exitCode}。检查要点：${JSON.stringify(gate2.findings)}；报告：${gate2.report}`,
  );
  if (!decision.proceed) {
    return {
      conclusion: `模块「${moduleName}」代码已生成，Gate 2（${gate2.verdict}）按用户决定暂不交付。`,
      findings: gate2.findings.map((f) => ({
        where: gate2.report, what: f, evidence: gate2.report,
        status: "verified", severity: "medium",
      })),
      verified: [`Gate 2 检查报告：${gate2.report}`, `编译命令 exitCode=${build.exitCode}`],
      notCovered: ["修复后重跑 Gate 2 即可交付（{ws.index} 已记录进度）"],
    };
  }
}

phase("汇总交付");
const deliverable = [
  `# 流水线交付报告：${moduleName}`,
  "",
  `- D1 架构：${d1.summary}（${d1.artifacts.join("、")}）`,
  `- D2 PRD：${d2.summary}`,
  `- D3 API：${d3.summary}`,
  `- D4 交互：${d4.summary}`,
  `- Gate 1：${gate1.verdict}`,
  `- B 后端：${backend.summary}`,
  `- F 前端：${frontend.summary}`,
  `- Gate 2：${gate2.verdict}（编译 exitCode=${build.exitCode}）`,
].join("\n");
await artifact.markdown("delivery", deliverable, {
  title: `流水线交付报告：${moduleName}`,
  description: "D1-D4 设计、双门控与前后端代码生成的完整交付记录。",
  primary: true,
});

return {
  conclusion: `模块「${moduleName}」流水线完成：设计四阶段、Gate 1（${gate1.verdict}）、前后端生成、Gate 2（${gate2.verdict}）全部执行。`,
  findings: [
    { where: backend.artifacts[0] ?? "", what: backend.summary, evidence: "B1-B7 产物", status: "verified", severity: "low" },
    { where: frontend.artifacts[0] ?? "", what: frontend.summary, evidence: "F1-F4 产物", status: "verified", severity: "low" },
  ],
  verified: [
    `Gate 1 报告：${gate1.report}`,
    `Gate 2 报告：${gate2.report}`,
    `编译门控 exitCode=${build.exitCode}`,
  ],
  notCovered: [],
};
