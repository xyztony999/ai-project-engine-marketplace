/* zcode-workflow
description: ai-project-engine 端到端流水线（工作流模式，通用）：从任意已激活 profile 的项目仓自动解析槽位，D1-D4
  设计 → Gate 1 → 后端/前端并行生成 → 逐栈构建门禁 → Gate 2 → 交付报告
whenToUse: 用 ai-project-engine 的 /pipeline 跑任意项目并选择工作流模式时。D0 需求澄清先在会话里完成，再把摘要传给
  requirement；入口的执行方式选择与计划确认仍在会话里做。
args:
  repo:
    type: string
    description: 项目仓根的绝对路径（仓内已用 /profile use 激活业务 profile）
    required: true
  module:
    type: string
    description: 模块名（workspace/INDEX.md 里的 module name；新模块即冷启动）
    required: true
  requirement:
    type: string
    description: D0 需求澄清摘要（冷启动必填；在会话里完成 D0 后把摘要贴进来）
  d0Report:
    type: string
    description: D0 澄清报告文件的绝对路径（可选；设计子代理会先读它）
  scope:
    type: string
    description: full = 跑到 Gate 2（默认）；design-only = 到 Gate 1 止
    default: full
  warnPolicy:
    type: string
    description: continue = Gate 判 WARN 时继续并记录（默认）；pause = WARN 也暂停等你确认
    default: continue
  engineRoot:
    type: string
    description: 引擎根目录（默认自动定位插件缓存里版本最高的 payload；也可用环境变量 APE_ENGINE_ROOT）
*/
// ai-project-engine 端到端流水线（通用工作流模式）
// D1→D4 设计 → Gate 1 → 后端 ∥ 前端代码生成 → 构建门禁 → Gate 2 → 交付报告。
// 槽位不写死：运行时从项目仓的 .claude/settings.json 与各 profile.yaml 解析（含引擎随发栈回退）。
// 执行注册表取引擎默认（design / gate 用引擎技能，backend / frontend 用栈编排 agent）；profile 的 execution 覆盖在入口确认计划时体现。

interface StageResult {
  /** 本阶段产物文件的绝对路径清单，每个文件一条 */
  artifacts: string[];
  /** 一句话中文结论：本阶段做了什么；取了默认待复核的裁决写数量 */
  summary: string;
}

interface CodeResult {
  /** 关键源码与测试文件的绝对路径清单，最多 20 条 */
  artifacts: string[];
  /** 一句话中文结论：实现了什么、多少个测试通过 */
  summary: string;
  /** 给集成阶段的信息：与契约的偏差、要等另一端完成才能验证的项、未完成项；没有就写"无" */
  integrationNotes: string;
}

interface FixResult {
  /** 改动的文件绝对路径清单 */
  changed: string[];
  /** 一句话中文结论：修了什么、根因是什么 */
  summary: string;
}

interface GateVerdict {
  /** PASS=可继续；WARN=有建议项但不阻塞；FAIL=存在阻断问题 */
  verdict: "PASS" | "WARN" | "FAIL";
  /** 逐条检查要点，每条以检查项编号开头（如 G1-03、GR-02），中文写问题与证据位置 */
  findings: string[];
  /** 门控报告文件的绝对路径 */
  report: string;
}

interface GateDecision {
  /** 是否继续流水线：false 表示按用户决定中止，已归档产物保留、可从 INDEX 续跑 */
  proceed: boolean;
  /** 修复指派：重跑门控前必须修复的问题清单，每条一句话；空数组表示不修直接重跑门控 */
  fixes?: string[];
}

interface BuildRun {
  ok: boolean;
  /** 各栈构建命令与退出码的一行摘要 */
  summary: string;
  /** 输出尾部，供修复员定位 */
  tails: string;
}

interface StackSlots {
  name: string;
  title: string;
  layers: string[];
  build: string | null;
  modulePattern: string | null;
  codeRoot: string | null;
  frontendRoot: string | null;
  orchestrator: string | null;
  frontendAgent: string | null;
  specs: string | null;
  apiSpec: string | null;
  rules: string[];
}

interface Slots {
  platform: string;
  repo: string;
  engine: string;
  engineCli: string;
  designDir: string;
  validation: string;
  engineRules: string;
  profile: string;
  profileDir: string;
  inject: string;
  kb: Record<string, string>;
  productRules: string[];
  ws: { arch: string; prd: string; api: string; interaction: string; reports: string; index: string };
  conv: { enumPool: string; commonEnums: string; selectPool: string };
  stacks: StackSlots[];
}

interface Finding {
  /** 产物或代码的位置：绝对路径，可带行号 */
  where: string;
  /** 一句话：发现了什么 */
  what: string;
  /** 证据：报告路径、命令与退出码 */
  evidence: string;
  /** verified=门控子代理或确定性命令确认过；unconfirmed=未确认 */
  status: "verified" | "unconfirmed";
  /** high=阻断级；medium=建议项；low=交付清单 */
  severity: "low" | "medium" | "high";
}

interface WorkflowReport {
  /** 两三句话回答：流水线跑到了哪、结果如何 */
  conclusion: string;
  findings: Finding[];
  /** 本次跑过且决定结果的命令与检查 */
  verified: string[];
  /** 没检查到的内容及原因 */
  notCovered: string[];
}

// ---------- 入口参数（D0 需求澄清已在主会话完成） ----------
const repo = String(args.repo ?? "");
const moduleName = String(args.module ?? "");
const requirement = String(args.requirement ?? "");
const d0Report = String(args.d0Report ?? "");
const scope = String(args.scope ?? "full") === "design-only" ? "design-only" : "full";
const warnPause = String(args.warnPolicy ?? "continue") === "pause";
const engineRoot = String(args.engineRoot ?? "");

// ---------- 槽位解析器（随脚本分发的固定源码）：读 settings.json 与各 profile.yaml，输出 JSON ----------
const RESOLVER = "// 引擎流水线槽位解析器：给定项目仓根，解析执行流水线所需的全部槽位，输出 JSON 到 stdout。\n// 用法：node engine-resolve.cjs <repoRoot> [engineRoot]　或　node -e \"<本文件内容>\" <repoRoot> [engineRoot]\n// 失败时 stderr 写原因并以非 0 退出：2=引擎根未定位 3=未激活 profile 4=manifest 不可读\nconst fs = require('node:fs');\nconst os = require('node:os');\nconst path = require('node:path');\n\n// 两种调用形式：按文件执行时 argv[1] 是脚本路径，-e 时 argv[1] 就是第一个参数\nconst argv = process.argv.slice(process.argv[1] && /\\.[cm]?js$/i.test(process.argv[1]) ? 2 : 1);\nconst repo = path.resolve(argv[0] ?? '');\nconst engineRootOverride = argv[1] ?? null;\nconst fail = (msg, code) => {\n  process.stderr.write(`${msg}\\n`);\n  process.exit(code);\n};\n\n// 引擎根 = 含 engine-manifest.json 的目录：环境变量 APE_ENGINE_ROOT → 项目仓自身（复制模式）→ 插件缓存里引擎版本最高的 payload\n// （缓存里可能同时存在多个市场 / 版本的副本，按 manifest 的 engine.version 取最高，不按目录名排序）\nfunction findEngine() {\n  const envRoot = engineRootOverride || process.env.APE_ENGINE_ROOT;\n  if (envRoot && fs.existsSync(path.join(envRoot, 'engine-manifest.json'))) return envRoot;\n  if (fs.existsSync(path.join(repo, 'engine-manifest.json'))) return repo;\n  const base = path.join(os.homedir(), '.zcode', 'cli', 'plugins', 'cache');\n  const versionOf = (text) => String(text || '0').split('.').map((n) => Number.parseInt(n, 10) || 0);\n  const compare = (a, b) => {\n    const va = versionOf(a);\n    const vb = versionOf(b);\n    for (let i = 0; i < Math.max(va.length, vb.length); i += 1) {\n      const d = (va[i] ?? 0) - (vb[i] ?? 0);\n      if (d !== 0) return d;\n    }\n    return 0;\n  };\n  let best = null;\n  let bestVersion = '0';\n  if (fs.existsSync(base)) {\n    for (const market of fs.readdirSync(base)) {\n      for (const name of fs.readdirSync(path.join(base, market))) {\n        const versions = path.join(base, market, name);\n        if (!fs.statSync(versions).isDirectory()) continue;\n        for (const v of fs.readdirSync(versions)) {\n          const payload = path.join(versions, v, 'payload');\n          const manifestFile = path.join(payload, 'engine-manifest.json');\n          if (!fs.existsSync(manifestFile)) continue;\n          let version = v;\n          try {\n            version = (JSON.parse(fs.readFileSync(manifestFile, 'utf8')).engine || {}).version || v;\n          } catch {\n            // manifest 损坏时按目录名当版本\n          }\n          if (!best || compare(version, bestVersion) > 0) {\n            best = payload;\n            bestVersion = version;\n          }\n        }\n      }\n    }\n  }\n  return best;\n}\n\nconst engine = findEngine();\nif (!engine) fail('引擎根未定位：设置 APE_ENGINE_ROOT 或确认插件已安装', 2);\n\nconst settingsFile = path.join(repo, '.claude', 'settings.json');\nif (!fs.existsSync(settingsFile)) fail('项目仓没有 .claude/settings.json：先在仓内运行 /profile use <name>', 3);\nconst env = (JSON.parse(fs.readFileSync(settingsFile, 'utf8')).env) || {};\nconst active = env.ACTIVE_PROFILE;\nif (!active) fail('未激活业务 profile：先运行 /profile use <name>', 3);\n\n// 用引擎自己的 manifest 读取器（含项目仓缺失时回退引擎随发栈的逻辑）\nconst core = require(path.join(engine, 'engine', 'cli', 'lib', 'core.js'));\nconst manifests = core.readManifests(repo);\nconst manifestOf = (name) => {\n  const entry = manifests.get(name);\n  if (!entry || !entry.ok) fail('profile ' + name + ' 的 manifest 不可读：' + (entry ? entry.error : '不存在'), 4);\n  return entry.manifest;\n};\n\nconst business = manifestOf(active);\n// 激活链里的栈：settings 的 ACTIVE_STACKS；为空（老版本引擎激活的仓）时回退业务 profile 的 depends\nconst stackNames = String(env.ACTIVE_STACKS || '')\n  .split(',')\n  .map((s) => s.trim())\n  .filter(Boolean);\nif (stackNames.length === 0) {\n  for (const dep of business.profile.depends || []) if (!stackNames.includes(dep)) stackNames.push(dep);\n}\n\nconst ws = business.workspace || {};\n// workspace.* / knowledge.* / assets.* 都相对业务 profile 根解析（profile-spec §2.2）\nconst profileDir = path.join(repo, 'profiles', active);\nconst sections = (business.knowledge && business.knowledge.sections) || {};\nconst assetList = ((business.assets && business.assets.rules) || []).map((rel) => path.resolve(profileDir, rel));\nconst firstExisting = (candidates) => candidates.find((p) => p && fs.existsSync(p)) ?? null;\n\nconst stacks = stackNames.map((name) => {\n  const m = manifestOf(name);\n  const st = m.stack || {};\n  const codegen = st.codegen || {};\n  const local = path.join(repo, 'profiles', name);\n  const bundled = path.join(engine, 'profiles', name);\n  // 栈资产：项目仓优先，缺失时回退引擎随发栈\n  const asset = (rel) => firstExisting([rel ? path.join(local, rel) : null, rel ? path.join(bundled, rel) : null]);\n  const requires = st.requires_env || [];\n  const roots = {};\n  for (const key of requires) if (env[key]) roots[key] = path.resolve(repo, env[key]);\n  const byPattern = (pattern, exclude) =>\n    requires.find((k) => pattern.test(k) && roots[k] && !(exclude && exclude.includes(k)));\n  const backendKey = byPattern(/BACKEND|SERVER|CORE|CLI|API|SERVICE/, []);\n  const frontendKey = byPattern(/FRONTEND|DESKTOP|WEB|CLIENT|UI/, backendKey ? [backendKey] : []);\n  return {\n    name,\n    title: m.profile.title,\n    layers: st.layers || [],\n    build: st.build ? st.build.command : null,\n    modulePattern: st.build ? st.build.module_pattern : null,\n    requiresEnv: requires,\n    roots,\n    codeRoot: (backendKey && roots[backendKey]) || null,\n    frontendRoot: (frontendKey && roots[frontendKey]) || null,\n    orchestrator: asset(codegen.orchestrator_agent),\n    frontendAgent: asset(codegen.frontend_agent || codegen.orchestrator_agent),\n    specs: asset(codegen.specs),\n    apiSpec: asset(codegen.api_spec || codegen.specs),\n    rules: (st.validation && st.validation.rules ? st.validation.rules : []).map(asset).filter(Boolean),\n    execution: m.execution || null,\n  };\n});\n\nconst out = {\n  platform: process.platform,\n  repo,\n  engine,\n  engineCli: path.join(engine, 'engine', 'cli', 'bin', 'engine-cli.js'),\n  designDir: path.join(engine, 'skills', 'design'),\n  validation: path.join(engine, 'skills', 'validation', 'SKILL.md'),\n  engineRules: path.join(engine, 'rules', 'engine-rules.md'),\n  profile: active,\n  profileDir,\n  inject: path.resolve(profileDir, (business.knowledge && business.knowledge.inject) || 'CLAUDE.md'),\n  kb: Object.fromEntries(Object.entries(sections).map(([k, rel]) => [k, path.resolve(profileDir, rel)])),\n  productRules: assetList,\n  ws: {\n    arch: path.resolve(profileDir, ws.stages.architecture),\n    prd: path.resolve(profileDir, ws.stages.prd),\n    api: path.resolve(profileDir, ws.stages.api),\n    interaction: path.resolve(profileDir, ws.stages.interaction),\n    reports: path.resolve(profileDir, ws.stages.reports),\n    index: path.resolve(profileDir, ws.index),\n  },\n  conv: {\n    enumPool: path.resolve(profileDir, ws.conventions.enum_pool),\n    commonEnums: path.resolve(profileDir, ws.conventions.common_enums),\n    selectPool: path.resolve(profileDir, ws.conventions.select_pool),\n  },\n  stacks,\n};\n\nprocess.stdout.write(`${JSON.stringify(out)}\\n`);\n";
// ---------- 固定执行器：chdir 到指定目录后用 shell 执行一条命令（栈的 build.command 是任意 shell 命令串） ----------
const RUNNER = "const { spawnSync } = require('node:child_process'); process.chdir(process.argv[1]); const r = spawnSync(process.argv[2], { shell: true, stdio: 'inherit', env: process.env }); process.exit(r.status === null ? 1 : r.status);";

// ---------- 看板 ----------
artifact.board("stages", {
  key: "stage",
  status: "status",
  columns: ["todo", "running", "complete", "failed"],
  cardTitle: "stage",
  detail: [{ field: "note", label: "说明" }],
});

phase("解析项目仓的流水线槽位");
const resolved = await world.run("node", ["-e", RESOLVER, repo, engineRoot], { timeoutMs: 120_000 });
if (resolved.exitCode !== 0) {
  const notReady: WorkflowReport = {
    conclusion: `槽位解析失败，流水线未启动：${resolved.stderr.trim() || resolved.stdout.trim()}`,
    findings: [],
    verified: [`node -e <槽位解析器> ${repo}`],
    notCovered: ["全部阶段未执行：项目仓未就绪（未激活 profile、manifest 不可读或引擎根未定位）"],
  };
  return notReady;
}
const slots = JSON.parse(resolved.stdout) as Slots;
const dateRun = await world.run("node", ["-e", "console.log(new Date().toISOString().slice(0, 10))"]);
const dateTag = dateRun.stdout.trim();

const backend = slots.stacks.find((s) => s.layers.includes("backend")) ?? null;
const frontend = slots.stacks.find((s) => s.layers.includes("frontend")) ?? null;
const stackLine = slots.stacks.map((s) => `${s.name}（${s.layers.join("+")}）`).join(" → ");
const kbLine = Object.entries(slots.kb)
  .map(([k, v]) => `${k}=${v}`)
  .join("；");
const stackRules = slots.stacks.flatMap((s) => s.rules);
const allRules = [...stackRules, ...slots.productRules];
const codeRootText = backend && backend.codeRoot ? backend.codeRoot : "无后端栈或未声明代码根";
const frontendRootText = frontend && frontend.frontendRoot ? frontend.frontendRoot : "无前端栈或未声明代码根";
const apiSpecText = backend && backend.apiSpec ? backend.apiSpec : "无后端栈规约";
const specsText = frontend && frontend.specs ? frontend.specs : "无前端栈规约";

const binding = [
  "## Profile 绑定（每个阶段执行先读一遍）",
  `- 项目仓根：${slots.repo}。本会话的工作区可能在别处，所有读写与命令一律用绝对路径。`,
  `- 激活链：${stackLine} → ${slots.profile}（业务 profile）`,
  `- 业务 manifest：${slots.profileDir}/profile.yaml；知识注入：${slots.inject}`,
  `- 知识库：${kbLine || "（业务 profile 未声明知识分节）"}`,
  `- 枚举池 ${slots.conv.enumPool}；公共枚举 ${slots.conv.commonEnums}；选择服务池 ${slots.conv.selectPool}`,
  `- 工作区槽位：{ws.architecture}=${slots.ws.arch}；{ws.prd}=${slots.ws.prd}；{ws.api}=${slots.ws.api}；{ws.interaction}=${slots.ws.interaction}；{ws.reports}=${slots.ws.reports}；{ws.index}=${slots.ws.index}`,
  `- 代码根：后端 {stack.code_root}=${codeRootText}；前端 {stack.frontend_root}=${frontendRootText}`,
  `- 栈规约：后端 {stack.api_spec}=${apiSpecText}；前端 {stack.specs}=${specsText}`,
  `- 栈规则：${stackRules.join("；") || "（栈未声明规则文件）"}；业务规则：${slots.productRules.join("；") || "（业务 profile 未声明规则）"}`,
  `- 引擎：{engine.root}=${slots.engine}；design skill 目录 ${slots.designDir}；validation skill ${slots.validation}；引擎规则 ${slots.engineRules}；{engine.cli}=${slots.engineCli}`,
  d0Report ? `- 需求澄清报告（D0）：${d0Report}` : "- 需求澄清摘要见 ask（未提供 D0 报告文件）",
].join("\n");

const discipline = [
  "## 纪律",
  "1. 不向用户提问（无人值守）。需要裁决的事：知识库 ADR 已有结论的按 ADR；没有的取合理默认，在文档「待复核」小节列明并写进返回结果。",
  "2. 产物按分册模板全量产出：不可裁剪章节禁止留 TODO 或占位符；文档头部属性表与文末更新记录必须填写；工作语言中文。",
  "3. 按知识库与 ADR 判断产品形态：分册里的业务系统概念（单据、审批、权限矩阵等）与本产品形态不符时做等价映射，或明确写「不适用 + 原因」，不要硬套。",
  "4. 枚举一律引用枚举池（code + label），不在文档里内联重定义；技术规约以激活栈的规约为准。",
  "5. 以仓内现有代码结构为前提（动手前先看代码根目录），不要设计与现有结构冲突的目录。",
  "6. 每个阶段产物归档后立即更新 {ws.index}：只改对应 stage 或 gates 的 status 与 note（note 不超过 120 字，写日期与一句话结论），保留文件其余内容与 YAML 格式，不要重写整个文件。",
  "7. 如果指令互相矛盾，或某项检查不可能通过，直接说明并升级提问，不要绕过或伪造结果。",
].join("\n");

// 栈构建命令（{module} 占位替换）；没有栈声明构建命令时视为通过
function buildCommands(): Array<{ name: string; command: string }> {
  return slots.stacks
    .filter((s) => typeof s.build === "string" && s.build.length > 0)
    .map((s) => ({ name: s.name, command: (s.build ?? "").split("{module}").join(moduleName) }));
}

// 构建门禁：逐栈在仓根执行其 build.command，按退出码判定（GR-02 / GR-04）
async function runBuild(): Promise<BuildRun> {
  const commands = buildCommands();
  if (commands.length === 0) return { ok: true, summary: "激活栈未声明构建命令，已跳过", tails: "" };
  const lines: string[] = [];
  const tails: string[] = [];
  let ok = true;
  for (const c of commands) {
    const r = await world.run("node", ["-e", RUNNER, slots.repo, c.command], { timeoutMs: 1_800_000, output: { tail: 12_000 } });
    lines.push(`${c.name}: ${c.command} → exitCode=${r.exitCode}`);
    tails.push(`[${c.name}] ${c.command} exitCode=${r.exitCode}\n${r.stdout.slice(-4000)}${r.stderr.slice(-2000)}`);
    if (r.exitCode !== 0) ok = false;
  }
  return { ok, summary: lines.join("；"), tails: tails.join("\n--------\n") };
}

const integrator = agent("集成修复员", {
  system:
    "你是 ai-project-engine 流水线的集成修复员：在后端与前端并行生成之后，修掉构建门控与交付门控暴露的问题。动手前先读全部栈规则与业务规则，修复不得违反它们；不运行会改动全仓依赖锁的包管理器安装命令。\n" +
    `- 栈规则：${stackRules.join("；") || "（无）"}\n- 业务规则：${slots.productRules.join("；") || "（无）"}\n` +
    binding,
});

// ---------- 设计 D1→D4：一个子代理连续做完（跨阶段心智连贯） ----------
const designer = agent("设计执行者", {
  system:
    `你是 ai-project-engine 流水线的设计执行者，负责模块「${moduleName}」的 D1 架构 → D2 PRD → D3 契约 → D4 交互四个阶段，按顺序逐阶段完成。\n` +
    "## 方法论\n严格按 design skill 执行：先读 SKILL.md 的「Profile 绑定」与「流水线总览」，进入每个阶段时读取对应分册全文（d1-architecture.md / d2-prd.md / d3-api.md / d4-interaction.md），不得凭印象执行；分册里带 📎 标注的示例只助理解，不作为执行依据。\n" +
    binding + "\n" + discipline,
});

phase("架构设计：业务架构 / 应用架构 / 功能清单");
log(`模块 ${moduleName}：开始 D1 架构设计`);
report({ stage: "D1 架构设计", status: "running", note: moduleName }, "stages");
const d1 = await designer.ask<StageResult>(
  `模块「${moduleName}」。需求澄清摘要：\n${requirement}\n\n` +
    (d0Report ? `先读 D0 完整报告 ${d0Report}，再读 design skill 的 SKILL.md 与分册 d1-architecture.md 全文。` : "先读 design skill 的 SKILL.md 与分册 d1-architecture.md 全文。") +
    `执行 D1 架构设计：${slots.ws.arch} 下已有业务架构文档时走变更管理路径（Step 0→5），否则走初始生成（G0→G5）；业务架构 BA、应用架构 AA、功能清单 FL 三文档联动，归档到 ${slots.ws.arch}/（首次生成用 business-arch.md、application-arch.md、function-list.md，已有文件则更新并记入该目录的 CHANGELOG.md）。\n` +
    `- 完成 D1 的 Step 3 逐级验证与 Step 4 全局检查，不合规项清零后再归档。\n` +
    `归档后：在仓根运行 node ${slots.engineCli} doccenter --root ${slots.repo} 再生成 profiles/${slots.profile}/doc-center.json（命令若 WARN 表示跳过，记录即可）；更新 ${slots.ws.index} 的 pipeline 条目与 modules[].stages.requirement（置 partial，note 写日期与结论；模块条目不存在则新建）。\n` +
    "返回 StageResult。",
);
report({ stage: "D1 架构设计", status: "complete", note: d1.summary }, "stages");
log(`D1 完成：${d1.summary}`);

phase("PRD 与领域建模");
report({ stage: "D2 PRD", status: "running", note: moduleName }, "stages");
const d2 = await designer.ask<StageResult>(
  `模块「${moduleName}」。读取 design skill 分册 d2-prd.md 全文，在你刚完成的 D1 产物基础上执行 D2：先做 PRD 完备性检查（G/T/N 三层），再做 DDD 领域建模（战略 / 战术 / 跨域集成，按产品形态等价映射），PRD 归档到 ${slots.ws.prd}/prd-${moduleName}.md，领域模型随 PRD 或单独文件。\n` +
    "硬性要求：\n" +
    `- 覆盖全部角色与功能域，每个功能写清输入、处理、输出、异常路径；状态机引用枚举池（${slots.conv.enumPool}），需要的枚举先登记进池。\n` +
    "- 非功能要求按产品形态写实际约束。\n" +
    `- 领域对象清单要与知识库对象模型一致，有补充就同步回写。\n` +
    `归档后更新 ${slots.ws.index}：modules[].stages.requirement 置 complete 并写 note。\n` +
    "返回 StageResult。",
);
report({ stage: "D2 PRD", status: "complete", note: d2.summary }, "stages");
log(`D2 完成：${d2.summary}`);

phase("API 与契约设计");
report({ stage: "D3 契约", status: "running", note: moduleName }, "stages");
const d3 = await designer.ask<StageResult>(
  `模块「${moduleName}」。读取 design skill 分册 d3-api.md 全文与栈规约（后端 {stack.api_spec}=${apiSpecText}；前端 {stack.specs}=${specsText}），执行 D3 契约设计：接口 / 契约文档归档到 ${slots.ws.api}/${moduleName}-*.md，格式与章节按栈规约的模板（后端接口契约、前端页面所需的调用契约都要覆盖）。\n` +
    "硬性要求：完成分册 Step 6 的机械自检表 M1~M5 与逐条核查、Step 7 变更摘要（写入文档的 changelog 节）；错误码全局唯一并列成表；枚举引用枚举池。\n" +
    `归档后更新 ${slots.ws.index}：modules[].stages.api 置 complete 并写 note。\n` +
    "返回 StageResult。",
);
report({ stage: "D3 契约", status: "complete", note: d3.summary }, "stages");
log(`D3 完成：${d3.summary}`);

phase("交互设计：逐页 PageSpec");
report({ stage: "D4 交互", status: "running", note: moduleName }, "stages");
const d4 = await designer.ask<StageResult>(
  `模块「${moduleName}」。读取 design skill 分册 d4-interaction.md 全文、前端栈规约 ${specsText}，以及 ${slots.ws.api}/ 下本模块的契约文档，执行 D4 交互设计：推断页面结构，逐页产出 PageSpec，归档到 ${slots.ws.interaction}/{usertype}/${moduleName}/${moduleName}.md（usertype 按角色取）。\n` +
    "硬性要求：\n" +
    `- 每个页面的 Action 表必须与 ${slots.ws.api} 的契约一一对齐，字段不臆造。\n` +
    "- 分册的「交互确认」各项在无人值守下按栈规约取默认，并在文档「待复核」小节列明。\n" +
    "- 完成 FX 质量清单与输出校验。\n" +
    `归档后更新 ${slots.ws.index}：modules[].stages.interaction 置 complete 并写 note。\n` +
    "返回 StageResult。",
);
report({ stage: "D4 交互", status: "complete", note: d4.summary }, "stages");
log(`D4 完成：${d4.summary}`);

// ---------- Gate 1：独立检查员，只查不改 ----------
phase("设计门控检查");
report({ stage: "Gate 1", status: "running", note: moduleName }, "stages");
const gate1Checker = agent("设计门控检查员", {
  system:
    "你是 ai-project-engine 流水线的设计门控检查员：只查不改——除门控报告与状态索引外，不修改任何文件；不向用户提问。\n" +
    "检查项编号以引擎规则 engine-rules.md 的 G1-01~G1-11 为唯一编号源；执行清单按 validation skill 的 Gate 1（PRD 就绪 G/T/N 三层、API 文档完整性、前后端契约一致性 CT 系列）与 design skill 的阶段汇总预检 S1~S8。\n" +
    `激活栈是 ${stackLine || "（无）"}：validation skill 里假定 Java 业务系统的清单条目（HTTP POST、Result<T>、{module}_id、MQ、审批等）按「异栈激活时以该栈规则替换」处理，判为不适用并写明原因，不要因此判 FAIL；等价检查改用栈规约的契约模板要求。\n` +
    binding,
});
let gate1 = await gate1Checker.ask<GateVerdict>(
  `模块「${moduleName}」。对 ${slots.ws.arch}、${slots.ws.prd}、${slots.ws.api}、${slots.ws.interaction} 下的 D1-D4 产物执行 Gate 1。\n` +
    `产物：报告写到 ${slots.ws.reports}/gate1-${dateTag}-${moduleName}.md（用 validation skill 的 Gate 1 报告模板，逐项列结果与证据位置）；更新 ${slots.ws.index} 的 gates.gate1 与 pipeline 条目。\n` +
    "判定口径：G1-01~G1-11 有实质缺失、文档留有占位符、契约不对齐 → FAIL；非阻塞的建议项 → WARN（写进报告「建议项」）；全过 → PASS。\n" +
    "返回 GateVerdict。",
);
report({ stage: "Gate 1", status: gate1.verdict === "FAIL" ? "failed" : "complete", note: `${gate1.verdict}：${gate1.report}` }, "stages");
for (const f of gate1.findings) report({ gate: "Gate 1", verdict: gate1.verdict, finding: f });
log(`Gate 1 判定：${gate1.verdict}`);

const designOnly: WorkflowReport = {
  conclusion: `模块「${moduleName}」设计阶段完成：D1-D4 已归档，Gate 1 判定 ${gate1.verdict}。按 scope=${scope} 与激活栈情况，未进入代码生成。`,
  findings: gate1.findings.map((f) => ({ where: gate1.report, what: f, evidence: gate1.report, status: "verified" as const, severity: gate1.verdict === "FAIL" ? ("high" as const) : ("medium" as const) })),
  verified: [`Gate 1 检查报告：${gate1.report}`],
  notCovered: ["代码生成、构建门禁与 Gate 2 未执行"],
};
const stopAfterDesign = scope === "design-only" || (!backend && !frontend);

if (gate1.verdict === "FAIL" || (warnPause && gate1.verdict === "WARN")) {
  for (let round = 1; round <= 2 && (gate1.verdict === "FAIL" || (warnPause && gate1.verdict === "WARN")); round++) {
    phase("设计门控未通过时按你的决定修复重查");
    const decision = await hole<GateDecision>(
      "设计门控未通过，等你决定",
      `Gate 1 判定 ${gate1.verdict}（第 ${round} 轮）。检查要点：${JSON.stringify(gate1.findings)}；报告：${gate1.report}`,
    );
    if (!decision.proceed) {
      await artifact.markdown(
        "delivery",
        [`# 流水线报告：${moduleName}（Gate 1 中止）`, "", `Gate 1 判定 ${gate1.verdict}，用户决定中止。`, "", `报告：${gate1.report}`, "", ...gate1.findings.map((f) => `- ${f}`)].join("\n"),
        { title: `流水线报告：${moduleName}（Gate 1 中止）`, primary: true },
      );
      const stopped: WorkflowReport = {
        conclusion: `模块「${moduleName}」在 Gate 1（${gate1.verdict}）按用户决定中止；设计产物已归档，可从 INDEX 续跑。`,
        findings: designOnly.findings,
        verified: designOnly.verified,
        notCovered: ["代码生成与 Gate 2 未执行（Gate 1 中止）"],
      };
      return stopped;
    }
    const fixes = decision.fixes ?? [];
    if (fixes.length > 0) {
      await designer.ask<StageResult>(
        `Gate 1 判定 ${gate1.verdict}。按下面的修复清单修正设计产物，修正后更新 ${slots.ws.index} 的对应 note，返回 StageResult：\n${fixes.map((f) => `- ${f}`).join("\n")}`,
      );
    }
    gate1 = await gate1Checker.ask<GateVerdict>(
      `设计产物已按修复清单更新（第 ${round} 轮）。重新执行 Gate 1：复查全部 G1-01~G1-11 与 S1~S8，重写报告 ${slots.ws.reports}/gate1-${dateTag}-${moduleName}.md，更新 ${slots.ws.index} 的 gates.gate1。返回 GateVerdict。`,
    );
    report({ stage: "Gate 1", status: gate1.verdict === "FAIL" ? "failed" : "complete", note: `第 ${round} 轮复查：${gate1.verdict}` }, "stages");
    log(`Gate 1 第 ${round} 轮复查：${gate1.verdict}`);
  }
}
if (gate1.verdict === "FAIL") {
  await artifact.markdown(
    "delivery",
    [`# 流水线报告：${moduleName}（Gate 1 未通过）`, "", "Gate 1 经两轮修复仍为 FAIL。", "", `报告：${gate1.report}`, "", ...gate1.findings.map((f) => `- ${f}`)].join("\n"),
    { title: `流水线报告：${moduleName}（Gate 1 未通过）`, primary: true },
  );
  const exhausted: WorkflowReport = { ...designOnly, conclusion: `模块「${moduleName}」的 Gate 1 经两轮修复仍为 FAIL，流水线在此停下；设计产物与报告已归档，修复后可从 INDEX 续跑。` };
  return exhausted;
}
if (stopAfterDesign) {
  await artifact.markdown(
    "delivery",
    [`# 流水线报告：${moduleName}（设计阶段）`, "", `Gate 1 判定 ${gate1.verdict}；scope=${scope}，激活栈：${stackLine || "无"}。`, "", `报告：${gate1.report}`, "", ...gate1.findings.map((f) => `- ${f}`)].join("\n"),
    { title: `流水线报告：${moduleName}（设计阶段）`, primary: true },
  );
  return designOnly;
}

// ---------- 后端 ∥ 前端代码生成（各读各的契约，互不等待） ----------
phase("后端与前端代码并行生成");
log("Gate 1 已过，开始代码生成");
report({ stage: "B 后端", status: backend ? "running" : "todo", note: backend ? moduleName : "无后端栈" }, "stages");
report({ stage: "F 前端", status: frontend ? "running" : "todo", note: frontend ? moduleName : "无前端栈" }, "stages");
const emptyResult: CodeResult = { artifacts: [], summary: "无对应栈，未执行", integrationNotes: "无" };
const parallelInstallNote = backend && frontend
  ? "后端与前端正在并行生成：不运行会改动全仓依赖锁的包管理器安装命令（如 npm install），确需新依赖记入 integrationNotes 交给集成阶段；不改另一端的代码根；若构建失败仅因另一端尚未完成，不要私补，记入 integrationNotes。\n"
  : "";
const [backendResult, frontendResult] = await Promise.all([
  backend
    ? agent("后端代码编排", {
        system:
          `你是激活栈 ${backend.name} 的后端代码生成编排者。开工前先完整读取栈编排 agent 文件与规约、规则，然后严格按其阶段映射与执行纪律执行，不凭印象写。\n` +
          `- 栈编排 agent：${backend.orchestrator ?? "（栈未声明，按栈规约执行）"}\n- 栈规约：${backend.specs ?? "（无）"}\n- 栈规则：${backend.rules.join("；") || "（无）"}\n- 业务规则：${slots.productRules.join("；") || "（无）"}\n` +
          binding,
      }).ask<CodeResult>(
        `模块「${moduleName}」。输入：${slots.ws.api}/ 下的契约文档（D3）、${slots.ws.prd}/ 的 PRD、枚举池 ${slots.conv.enumPool}。\n` +
          `任务：按栈编排 agent 的后端阶段映射，把契约实现到 ${codeRootText}（含测试）。\n` +
          `${parallelInstallNote}约束：不改前端代码根（${frontendRootText}）；契约缺口在本端最小补齐并记入 integrationNotes。\n` +
          `构建门禁（仓根执行，必须绿）：${(backend.build ?? "栈未声明构建命令").split("{module}").join(moduleName)}\n` +
          `归档后更新 ${slots.ws.index} 的 modules[].stages.backend（complete 或 partial，note 写实现清单、测试数、偏差）。\n` +
          "返回 CodeResult。",
      )
    : Promise.resolve(emptyResult),
  frontend
    ? agent("前端代码编排", {
        system:
          `你是激活栈 ${frontend.name} 的前端代码生成编排者。开工前先完整读取栈编排 agent 文件与规约、规则，然后严格按其阶段映射与执行纪律执行，不凭印象写。\n` +
          `- 栈编排 agent：${frontend.frontendAgent ?? "（栈未声明，按栈规约执行）"}\n- 栈规约：${frontend.specs ?? "（无）"}\n- 栈规则：${frontend.rules.join("；") || "（无）"}\n- 业务规则：${slots.productRules.join("；") || "（无）"}\n` +
          binding,
      }).ask<CodeResult>(
        `模块「${moduleName}」。输入：${slots.ws.interaction}/ 下的 PageSpec（D4）、${slots.ws.api}/ 下本模块的契约文档、枚举池 ${slots.conv.enumPool}。\n` +
          `任务：按栈编排 agent 的前端阶段映射，把 PageSpec 与契约实现到 ${frontendRootText}（含测试）。\n` +
          `${parallelInstallNote}约束：不改后端代码根（${codeRootText}）；契约缺口记入 integrationNotes，不私补。\n` +
          `构建门禁（仓根执行，必须绿）：${(frontend.build ?? "栈未声明构建命令").split("{module}").join(moduleName)}\n` +
          `归档后更新 ${slots.ws.index} 的 modules[].stages.frontend（complete 或 partial，note 写页面清单、测试数、未集成项）。\n` +
          "返回 CodeResult。",
      )
    : Promise.resolve(emptyResult),
]);
report({ stage: "B 后端", status: "complete", note: backendResult.summary }, "stages");
report({ stage: "F 前端", status: "complete", note: frontendResult.summary }, "stages");
report({ side: "后端集成说明", note: backendResult.integrationNotes });
report({ side: "前端集成说明", note: frontendResult.integrationNotes });
log(`后端：${backendResult.summary}`);
log(`前端：${frontendResult.summary}`);

// ---------- 构建门禁（确定性检查） ----------
phase("逐栈执行构建命令");
let build = await runBuild();
report({ stage: "构建门禁", status: build.ok ? "complete" : "failed", note: build.summary }, "stages");
log(`首轮构建门禁：${build.summary}`);

if (!build.ok) {
  for (let round = 1; round <= 3 && !build.ok; round++) {
    phase("构建不过时修复重跑");
    log(`构建门禁未过，第 ${round} 轮修复`);
    await integrator.ask<FixResult>(
      `构建门禁第 ${round} 轮未通过。各栈结果：${build.summary}。\n输出尾部：\n${build.tails}\n\n后端集成说明：${backendResult.integrationNotes}\n前端集成说明：${frontendResult.integrationNotes}\n\n` +
        `在 ${slots.repo} 内修复根因（不运行会改动全仓依赖锁的安装命令）。修完自己跑一遍失败的命令确认，返回 FixResult。`,
    );
    build = await runBuild();
    report({ stage: "构建门禁", status: build.ok ? "complete" : "failed", note: `第 ${round} 轮：${build.summary}` }, "stages");
    log(`第 ${round} 轮修复后：${build.summary}`);
  }
}

// ---------- Gate 2：独立交付检查员 ----------
phase("交付门控检查");
report({ stage: "Gate 2", status: "running", note: moduleName }, "stages");
const gate2Checker = agent("交付检查员", {
  system:
    "你是 ai-project-engine 流水线的交付检查员：只查不改——除门控报告与状态索引外，不修改任何文件；不向用户提问。\n" +
    `规则按激活链组装：引擎机制（engine-rules.md 的 ER-01~04 与 GR-01~06）⊕ 栈规则（${stackRules.join("、") || "无"}）⊕ 业务规则（${slots.productRules.join("、") || "无"}）。CRITICAL 条目任一违反 → FAIL；仅 WARNING 条目有问题 → WARN；全过 → PASS。\n` +
    "validation skill 里假定 Java 业务系统的 BE-xx / FE-xx 清单在本激活链不适用：等价检查以栈规则的判定方法为准（含它们给出的只读 grep 命令，可以自己运行）。\n" +
    "构建命令已由脚本运行，结果随 ask 给出；不要自己再跑全量套件。\n" +
    binding,
});
let gate2 = await gate2Checker.ask<GateVerdict>(
  `模块「${moduleName}」。对代码产物执行 Gate 2：扫描 ${codeRootText} 与 ${frontendRootText} 的代码（GR-01 激活层规则扫描）、契约对齐（GR-05：${slots.ws.api} 登记的契约 ↔ 代码两端）、文案自然性（ER-04）、敏感信息零明文（ER-05）。\n` +
    `脚本已运行的确定性检查：${build.summary}。\n` +
    `产物：报告写到 ${slots.ws.reports}/gate2-${dateTag}-${moduleName}.md（用 validation skill 的 Gate 2 报告模板，按各规则文件的编号逐项列结果与违规文件）；更新 ${slots.ws.index} 的 modules[].stages.validation、gates.gate2 与 pipeline 条目。\n` +
    "返回 GateVerdict。",
);
report({ stage: "Gate 2", status: gate2.verdict === "FAIL" ? "failed" : "complete", note: `${gate2.verdict}：${gate2.report}` }, "stages");
for (const f of gate2.findings) report({ gate: "Gate 2", verdict: gate2.verdict, finding: f });
log(`Gate 2 判定：${gate2.verdict}`);

if (gate2.verdict === "FAIL" || !build.ok || (warnPause && gate2.verdict === "WARN")) {
  for (let round = 1; round <= 2 && (gate2.verdict === "FAIL" || !build.ok || (warnPause && gate2.verdict === "WARN")); round++) {
    phase("交付门控未通过时按你的决定修复重查");
    const decision = await hole<GateDecision>(
      "交付门控未通过，等你决定",
      `Gate 2 判定 ${gate2.verdict}，构建门禁：${build.summary}（第 ${round} 轮）。检查要点：${JSON.stringify(gate2.findings)}；报告：${gate2.report}`,
    );
    if (!decision.proceed) {
      const held: WorkflowReport = {
        conclusion: `模块「${moduleName}」代码已生成，但交付门控（${gate2.verdict}；${build.summary}）未通过，用户决定暂不交付；进度已记入 INDEX，修复后可续跑。`,
        findings: gate2.findings.map((f) => ({ where: gate2.report, what: f, evidence: gate2.report, status: "verified" as const, severity: "medium" as const })),
        verified: [`Gate 2 检查报告：${gate2.report}`, build.summary],
        notCovered: ["修复后重跑 Gate 2 才能交付"],
      };
      await artifact.markdown(
        "delivery",
        [`# 流水线报告：${moduleName}（Gate 2 暂不交付）`, "", `Gate 2 判定 ${gate2.verdict}；${build.summary}。`, "", `报告：${gate2.report}`, "", ...gate2.findings.map((f) => `- ${f}`)].join("\n"),
        { title: `流水线报告：${moduleName}（Gate 2 暂不交付）`, primary: true },
      );
      return held;
    }
    const fixes = decision.fixes ?? [];
    if (fixes.length > 0) {
      await integrator.ask<FixResult>(
        `交付门控未通过。按下面的修复清单在 ${slots.repo} 内修复（不运行会改动全仓依赖锁的安装命令），修完自己验证，返回 FixResult：\n${fixes.map((f) => `- ${f}`).join("\n")}`,
      );
    }
    build = await runBuild();
    gate2 = await gate2Checker.ask<GateVerdict>(
      `代码已按修复清单更新（第 ${round} 轮）。构建门禁现为：${build.summary}。重新执行 Gate 2，重写报告 ${slots.ws.reports}/gate2-${dateTag}-${moduleName}.md，更新 ${slots.ws.index}。返回 GateVerdict。`,
    );
    report({ stage: "Gate 2", status: gate2.verdict === "FAIL" ? "failed" : "complete", note: `第 ${round} 轮复查：${gate2.verdict}` }, "stages");
    log(`Gate 2 第 ${round} 轮复查：${gate2.verdict}`);
  }
}

const delivered = build.ok && gate2.verdict !== "FAIL";
const deliverable = [
  `# 流水线交付报告：${moduleName}`,
  "",
  `- 项目仓：${slots.repo}；激活链：${stackLine} → ${slots.profile}`,
  `- D1 架构：${d1.summary}`,
  `- D2 PRD：${d2.summary}`,
  `- D3 契约：${d3.summary}`,
  `- D4 交互：${d4.summary}`,
  `- Gate 1：${gate1.verdict}（${gate1.report}）`,
  `- 后端：${backendResult.summary}`,
  `- 前端：${frontendResult.summary}`,
  `- 构建门禁：${build.summary}`,
  `- Gate 2：${gate2.verdict}（${gate2.report}）`,
  "",
  "## 设计产物",
  ...[...d1.artifacts, ...d2.artifacts, ...d3.artifacts, ...d4.artifacts].map((p) => `- ${p}`),
  "",
  "## 关键代码",
  ...backendResult.artifacts.map((p) => `- ${p}`),
  ...frontendResult.artifacts.map((p) => `- ${p}`),
  "",
  "## Gate 1 检查要点",
  ...gate1.findings.map((f) => `- ${f}`),
  "",
  "## Gate 2 检查要点",
  ...gate2.findings.map((f) => `- ${f}`),
].join("\n");
await artifact.markdown("delivery", deliverable, {
  title: `流水线交付报告：${moduleName}`,
  description: "D1-D4 设计、两道门控、代码生成与构建门禁的完整记录。",
  primary: true,
});

const result: WorkflowReport = {
  conclusion: delivered
    ? `模块「${moduleName}」流水线完成：设计四阶段、Gate 1（${gate1.verdict}）、代码生成、构建门禁通过、Gate 2（${gate2.verdict}）。`
    : `模块「${moduleName}」代码已生成，但交付前仍有未通过项（Gate 2 ${gate2.verdict}；${build.summary}），详见交付报告。`,
  findings: [
    ...gate1.findings.map((f) => ({ where: gate1.report, what: f, evidence: gate1.report, status: "verified" as const, severity: gate1.verdict === "FAIL" ? ("high" as const) : ("medium" as const) })),
    ...gate2.findings.map((f) => ({ where: gate2.report, what: f, evidence: gate2.report, status: "verified" as const, severity: gate2.verdict === "FAIL" ? ("high" as const) : ("medium" as const) })),
  ],
  verified: [`Gate 1 检查报告：${gate1.report}`, `Gate 2 检查报告：${gate2.report}`, build.summary],
  notCovered: ["需要真实环境（设备、浏览器、外部服务）的端到端验证未在流水线内执行", "安装包 / 发布产物未在流水线内构建"],
};
return result;
