/* zcode-workflow
name: engine-fix
description: 引擎修复模式（已交付模块里的单个问题或小改动）：只改受影响项 → 轻量验证（编译 + 受影响的测试 + 范围规则扫描 + 契约核对，最多 3 轮）。定位、受影响面判定与修复计划确认已在主会话完成。
whenToUse: /fix 选择工作流模式时，按 engine/05-workflow-adapter.md 实例化本模板构建 CreateWorkflow 脚本
args:
  module:
    type: string
    required: true
    description: 模块名（如 sourcing）
  problem:
    type: string
    required: true
    description: 问题陈述与根因（主会话 Step 1 产物：现象 / 期望 / 复现用例）
  scope:
    type: string
    description: 受影响面与验证项（主会话 Step 2/3 确认结果：要改的文档小节、后端任务、前端任务、验证项）
*/
// ============================================================================
// 参考模板（不是直接可运行脚本）——实例化时完成三类替换（见 05-workflow-adapter §4）：
//   1. 槽位替换：{ws.*}/{stack.*}/{engine.cli} → 激活 profile 解析值
//   2. persona 注入：修复执行者的 system ← fix skill SKILL.md 正文（含第 0 步 Profile 绑定）；
//      轻量验证员的 system ← fix skill「Step 5 轻量验证」+ 激活栈规则正文
//   3. 编译门控：world.run 命令按 {stack.build.command} 改写字面量；纯文档/纯文案修复删掉该调用
// 只有一端受影响时删除另一端的修复分支（前端没改动时删「前端」分支；纯后端删前端同理）。
// 不做 Gate 1 / Gate 2 / 全量测试；Step 1–3 的定位与计划确认在主会话完成，脚本从 Step 4 起跑。
// ============================================================================

interface StageResult {
  /** 本阶段产物 / 改动文件（相对路径清单） */
  artifacts: string[];
  /** 一句话结论：改了什么 */
  summary: string;
}

interface VerifyResult {
  /** PASS=轻量验证通过；FAIL=有不过的项 */
  verdict: "PASS" | "FAIL";
  /** 未通过项与改法（PASS 时可为空数组） */
  findings: string[];
  /** 做过的验证项与结果（编译、受影响测试、范围规则扫描、契约核对） */
  verified: string[];
  /** 没覆盖的项（没跑全量、没验的边界） */
  notCovered: string[];
  /** 报告落盘路径：{ws.reports}/fix-{date}-{module}-{slug}.md */
  report: string;
}

// 修复看板：阶段卡片随 report 流动
artifact.board("stages", {
  key: "stage",
  status: "status",
  columns: ["todo", "running", "complete", "failed"],
  cardTitle: "stage",
  detail: [{ field: "note", label: "说明" }],
});

const moduleName = String(args.module);
const problem = String(args.problem);
const scope = args.scope === undefined ? "" : String(args.scope);

phase("修复：只改受影响项");
report({ stage: "修复", status: "running", note: moduleName }, "stages");

const FIXER_SYSTEM =
  // ← 实例化：fix skill SKILL.md 正文（含 Profile 绑定第 0 步）
  "你是引擎修复模式的修复执行者。先完成 fix skill 的 Profile 绑定第 0 步（未激活 profile 且是引擎仓自身维护时按纯引擎态分支走）。" +
  "只改受影响面：设计文档只改受影响的小节并写更新记录版本号，不重生成整篇、不做 Gate 1；" +
  "代码按激活栈规则改出错处并补测试；功能/用法有变化时同步 README 等项目文档（DR-03）；" +
  "文案与指引按人话写（ER-04），代码/文档/测试不写敏感信息（ER-05）。不读无关分册，不做范围外的顺手改。";

const [fixDocBackend, fixFrontend] = await Promise.all([
  agent("修复执行者·文档与后端", { system: FIXER_SYSTEM }).ask<StageResult>(
    `模块「${moduleName}」。问题陈述与根因：${problem}。受影响面与验证项：${scope}\n` +
      "执行 fix skill Step 4 的文档与后端部分：只改受影响项——设计文档受影响节（写更新记录版本号）、后端代码出错处与测试、需要同步的项目文档（DR-03）；改了什么与文件路径写进 summary / artifacts。",
  ),
  agent("修复执行者·前端", { system: FIXER_SYSTEM }).ask<StageResult>(
    `模块「${moduleName}」。问题陈述与根因：${problem}。受影响面与验证项：${scope}\n` +
      "执行 fix skill Step 4 的前端部分：只改前端受影响处并补测试；没有前端改动时返回 summary「无前端改动」、artifacts 空数组。",
  ),
]);
report({ stage: "修复", status: "complete", note: fixDocBackend.summary }, "stages");

phase("轻量验证（最多 3 轮）");
report({ stage: "轻量验证", status: "running", note: moduleName }, "stages");

const verifier = agent("轻量验证员", {
  // ← 实例化：fix skill「Step 5 轻量验证」+ 激活栈规则正文
  system:
    "你是引擎修复模式的轻量验证员，只查不改。按 fix skill Step 5 做四项：编译（命令结果由脚本给出）、受影响的测试、" +
    "改动文件范围内的规则扫描（CRITICAL 项，engine-rules GR-01：ER-01/02、ER-04、ER-05、DR-03、栈规则）、接口变更时的契约核对；" +
    "不调用 validation skill、不跑全量 Gate 2。" +
    "验证报告写入 {ws.reports}/fix-{date}-{module}-{slug}.md，并把 {ws.index} 受影响 stage 的 note 追加修复记录（status 不回退）。",
});
const refixer = agent("修复执行者·复修", { system: FIXER_SYSTEM });

let verify: VerifyResult = { verdict: "FAIL", findings: ["验证未执行"], verified: [], notCovered: [], report: "" };
let exitCode = 0;
for (let round = 1; round <= 3; round++) {
  // 编译门控（确定性）：实例化时按 {stack.build.command} 改写命令字面量；纯文档/纯文案修复删掉本行并令 exitCode=0
  const build = await world.run("npm", ["run", "build"], { timeoutMs: 600_000 });
  exitCode = build.exitCode;
  verify = await verifier.ask<VerifyResult>(
    `模块「${moduleName}」。第 ${round} 轮轻量验证。问题：${problem}。\n` +
      `改动摘要：文档与后端「${fixDocBackend.summary}」（${fixDocBackend.artifacts.join("、")}）；前端「${fixFrontend.summary}」（${fixFrontend.artifacts.join("、")}）。\n` +
      `编译门控 exitCode=${exitCode}。执行四项轻量验证并给 verdict（PASS / FAIL）；FAIL 时 findings 写清哪项不过、怎么改。`,
  );
  if (verify.verdict === "PASS" && exitCode === 0) break;
  if (round < 3) {
    // 不过就修：把验证发现交回修复执行者，只修不过的项（最多 3 轮）
    await refixer.ask<StageResult>(
      `模块「${moduleName}」。第 ${round} 轮轻量验证未通过：${JSON.stringify(verify.findings)}；编译 exitCode=${exitCode}。` +
        "按 fix skill Step 4 只修不过的项（范围不扩大），修完返回 summary / artifacts。",
    );
  }
}

const passed = verify.verdict === "PASS" && exitCode === 0;
report({ stage: "轻量验证", status: passed ? "complete" : "failed", note: verify.verdict }, "stages");

phase("汇总修复交付");
const deliverable = [
  `# 修复交付报告：${moduleName}`,
  "",
  "## 改了什么",
  `- 文档与后端：${fixDocBackend.summary}（${fixDocBackend.artifacts.join("、") || "无"}）`,
  `- 前端：${fixFrontend.summary}（${fixFrontend.artifacts.join("、") || "无"}）`,
  "",
  "## 验证了什么",
  `- 轻量验证判定：${verify.verdict}（编译门控 exitCode=${exitCode}）`,
  ...verify.verified.map((v) => `- ${v}`),
  `- 验证报告：${verify.report}`,
  "",
  "## 没验证什么",
  "- 全量规则扫描、全量测试、覆盖率都没跑（/fix 只做轻量验证；要升级用 /validate）。",
  ...verify.notCovered.map((v) => `- ${v}`),
].join("\n");
await artifact.markdown("fix-report", deliverable, {
  title: `修复交付报告：${moduleName}`,
  description: "修复模式（/fix）：只改受影响项 + 轻量验证；不重跑设计、不跑全量门控。",
  primary: true,
});

return {
  conclusion: passed
    ? `模块「${moduleName}」修复完成：轻量验证通过；改动：文档与后端「${fixDocBackend.summary}」、前端「${fixFrontend.summary}」。`
    : `模块「${moduleName}」三轮轻量验证仍未通过（${verify.verdict}，编译 exitCode=${exitCode}）——已停下如实报告，待跟进：${verify.findings.join("；")}。`,
  findings: verify.findings.map((f) => ({
    where: verify.report, what: f, evidence: verify.report,
    status: "verified", severity: passed ? "low" : "high",
  })),
  verified: [`轻量验证报告：${verify.report}`, `编译门控 exitCode=${exitCode}`],
  notCovered: ["全量规则扫描、全量测试、覆盖率未跑（/fix 只做轻量验证；要升级用 /validate）", ...verify.notCovered],
};
