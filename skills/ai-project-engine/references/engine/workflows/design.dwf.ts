/* zcode-workflow
name: engine-design
description: 引擎设计阶段流水线（D1-D4 设计 → Gate 1 门控，止步设计交付，不生成代码）。D0 需求澄清已在主会话完成；阶段执行者按执行注册表注入 persona。
whenToUse: /design 选择工作流模式时，按 engine/05-workflow-adapter.md 实例化本模板构建 CreateWorkflow 脚本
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
// 参考模板（不是直接可运行脚本）——实例化时完成两类替换（见 05-workflow-adapter §4）：
//   1. 槽位替换：{ws.*}/{stack.*}/{conv.*} → 激活 profile 解析值
//   2. persona 注入：各 agent() 的 system ← 注册表 asset 正文（design skill SKILL.md
//      + 对应 d1~d4 分册 / validation skill）—— mode: session 的阶段不进工作流，
//      从对应 phase 中删除并在主会话补做
// 与 pipeline.dwf.ts 的差异：无 B/F 代码生成、无 Gate 2、无编译门控（world.run）；
// 交付物为设计交付报告（四阶段产物 + Gate 1 判定 + /feature 下一步指引）。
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

// 设计阶段看板：阶段卡片随 report 流动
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
    "Gate 1 未通过，是否收尾交付",
    `判定 ${gate1.verdict}。检查要点：${JSON.stringify(gate1.findings)}；报告：${gate1.report}`,
  );
  if (!decision.proceed) {
    return {
      conclusion: `模块「${moduleName}」设计四阶段产物已归档，Gate 1（${gate1.verdict}）按用户决定暂不通过；修复后重跑 Gate 1 即可。`,
      findings: gate1.findings.map((f) => ({
        where: gate1.report, what: f, evidence: gate1.report,
        status: "verified", severity: gate1.verdict === "FAIL" ? "high" : "medium",
      })),
      verified: [`Gate 1 检查报告：${gate1.report}`],
      notCovered: ["代码生成未开始（设计阶段单跑）"],
    };
  }
}

phase("汇总设计交付");
const deliverable = [
  `# 设计交付报告：${moduleName}`,
  "",
  `- D1 架构：${d1.summary}（${d1.artifacts.join("、")}）`,
  `- D2 PRD：${d2.summary}`,
  `- D3 API：${d3.summary}`,
  `- D4 交互：${d4.summary}`,
  `- Gate 1：${gate1.verdict}（报告：${gate1.report}）`,
  "",
  "下一步：运行 /feature 生成后端代码（B1-B7），或 /pipeline 继续端到端流水线。",
].join("\n");
await artifact.markdown("design-report", deliverable, {
  title: `设计交付报告：${moduleName}`,
  description: "D1-D4 设计四阶段产物与 Gate 1 门控结果；代码生成未开始。",
  primary: true,
});

return {
  conclusion: `模块「${moduleName}」设计阶段完成：D1-D4 四阶段产物归档，Gate 1 判定 ${gate1.verdict}。`,
  findings: gate1.findings.map((f) => ({
    where: gate1.report, what: f, evidence: gate1.report,
    status: "verified", severity: "low",
  })),
  verified: [`Gate 1 检查报告：${gate1.report}`],
  notCovered: ["代码生成与 Gate 2 未执行（/design 止步设计交付）"],
};
