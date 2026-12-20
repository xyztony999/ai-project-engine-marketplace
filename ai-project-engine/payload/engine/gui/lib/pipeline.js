'use strict';
const { t } = require('../../cli/lib/i18n');
// pipeline.js — 流水线驾驶舱（engine-gui-improvements 01 §3 / 02 §1.2）
// 数据源：项目仓 workspace/INDEX.md frontmatter 的 modules[].stages + gates（既有 schema，
// C-10 松校验）。阶段全集/命令映射固化于此，对齐 engine/01-pipeline-definition.md。
//
// 多模块聚合（2026-11-11 修复）：项目级状态聚合**全部 modules**，不再只看 modules[0]——
// 单模块项目行为不变；多模块项目（如 dev-toolbox 的迁移切片型 INDEX）此前被第一个
// 模块锁死（引导切片无 api/interaction → 永远停在 design）。
// 聚合规则：只统计**声明了该 stage/gate 的模块**（缺 key 不拖累，引导/记录型模块天然
// 不参与未声明的段）；n/a|not_applicable|skip 视为"该模块不适用此段"直接排除；
// 全部声明模块 complete → complete；任一 in_progress → in_progress；否则 pending。
//
// 功能模块列表（engine-gui-project-modules 00-decisions.md D-PM-1…D-PM-4）：parsePipeline 的
// 返回值在既有四字段（current / nextCommand / stages / reason）之后追加 modules 与
// moduleSummary。判定全部在这里做，两个客户端只排版、不各自计数；模块级规则逐条对齐上面
// 的项目级聚合（D-PM-2），常驻单测见 test/modules.test.js（D-PM-10 V1–V11）。
//
// 阶段标题的语言（Gate 1 W-1 修法 a，D-PM-4）：STAGE_MAP 里三处可译标题只存字典键（titleKey），
// 到 parsePipeline 生成行时才 t()。原先写成 title: t(...)，在模块加载期就求值，而服务端的
// initLang（启动、PUT lang）都晚于它——英文界面下阶段名恒为中文。'Gate 1' / 'Gate 2' 两个
// 字面量不动。

const STAGE_MAP = [
  { id: 'design', titleKey: 'srv.pipeline.stageDesign', stageKeys: ['requirement', 'api', 'interaction'], command: '/design' },
  { id: 'gate1', title: 'Gate 1', gateKey: 'gate1', command: '/validate' },
  { id: 'backend', titleKey: 'srv.pipeline.stageBackend', stageKeys: ['backend'], command: '/feature' },
  { id: 'frontend', titleKey: 'srv.pipeline.stageFrontend', stageKeys: ['frontend'], command: '/feature' },
  { id: 'gate2', title: 'Gate 2', gateKey: 'gate2', command: '/validate' },
];

// 段标题：按「取值时」的语言给（每次请求跟服务端当时的语言）
function stageTitle(seg) {
  return seg.titleKey ? t(seg.titleKey) : seg.title;
}

// INDEX frontmatter 提取：闭合 fence 可在任何位置（其后允许正文；引擎仓孵化/向导两种形态都收）
function extractFrontmatter(text) {
  const normalized = String(text || '').replace(/^\uFEFF/, '');
  const withClose = normalized.match(/^---\r?\n([\s\S]*?)\r?\n---/);
  if (withClose) return withClose[1];
  if (/^---\r?\n/.test(normalized)) return normalized.replace(/^---\r?\n/, '');
  return null;
}

function parseYamlLite(body) {
  // 复用引擎 cli 的 yaml 解析器（无第三方依赖，语义与 docs.js 一致）
  return require('../../cli/lib/yaml').parse(body);
}

// 阶段状态归一：complete / in_progress / pending；n/a 族 → null（该模块不参与此段）
function normStatus(v) {
  const s = String(v || '').toLowerCase();
  if (['n/a', 'na', 'not_applicable', 'not-applicable', 'skip', 'skipped'].includes(s)) return null;
  if (['complete', 'pass', 'passed', 'done'].includes(s)) return 'complete';
  if (['partial', 'in_progress', 'designing', 'building', 'warn'].includes(s)) return 'in_progress';
  return 'pending';
}

function rawStatus(v) {
  return typeof v === 'object' && v !== null ? v.status : v;
}

// 段内聚合（design/backend/frontend 等）：对 seg.stageKeys 逐 key 收集声明模块的状态。
// 语义：全部 complete → complete；全部 pending（如新鲜脚手架全 todo）→ pending；
// 混合（有 complete 或 in_progress 但未全完）→ in_progress
function aggregateStageKeys(modules, keys) {
  const parts = [];
  for (const k of keys) {
    for (const mod of modules) {
      const stages = mod.stages && typeof mod.stages === 'object' ? mod.stages : {};
      if (!(k in stages)) continue; // 未声明 → 不参与
      const norm = normStatus(rawStatus(stages[k]));
      if (norm === null) continue; // n/a → 不参与
      parts.push(norm);
    }
  }
  if (!parts.length) return 'pending';
  if (parts.every((p) => p === 'complete')) return 'complete';
  if (parts.every((p) => p === 'pending')) return 'pending';
  return 'in_progress';
}

// 门聚合：对 seg.gateKey 收集声明模块的门状态
function aggregateGate(modules, gateKey) {
  const parts = [];
  for (const mod of modules) {
    const gates = mod.gates && typeof mod.gates === 'object' ? mod.gates : {};
    if (!(gateKey in gates)) continue;
    const norm = normStatus(rawStatus(gates[gateKey]));
    if (norm === null) continue;
    parts.push(norm);
  }
  if (!parts.length) return 'pending';
  if (parts.every((p) => p === 'complete')) return 'complete';
  if (parts.every((p) => p === 'pending')) return 'pending';
  return 'in_progress';
}

// ---- 功能模块：模块级判定（纯函数；规则来源 engine-gui-project-modules 00-decisions.md D-PM-2）----
//
// 模块的每一段先按项目级聚合的同一套规则单独判（没声明的 key 不参与、n/a 族不参与、归一走
// normStatus——门禁 fail / pending / todo 落 pending），再把五段结果走同一条三路规则得到模块三态。
// 与 aggregateStageKeys / aggregateGate 只有一处差别：一个参与者都没有时，项目级给 pending，
// 模块级给 null（不计）——否则分不清「没声明」与「没开始」。

// 三路规则（语义同 aggregateStageKeys / aggregateGate 末尾三行）；调用方保证 parts 非空
function threeWay(parts) {
  if (parts.every((p) => p === 'complete')) return 'complete';
  if (parts.every((p) => p === 'pending')) return 'pending';
  return 'in_progress';
}

// 一个模块在一段里的参与者（归一后的状态）；收集规则同 aggregateStageKeys / aggregateGate
function moduleParts(mod, seg) {
  const parts = [];
  if (seg.gateKey) {
    const gates = mod.gates && typeof mod.gates === 'object' ? mod.gates : {};
    if (seg.gateKey in gates) {
      const norm = normStatus(rawStatus(gates[seg.gateKey]));
      if (norm !== null) parts.push(norm);
    }
    return parts;
  }
  const stages = mod.stages && typeof mod.stages === 'object' ? mod.stages : {};
  for (const k of seg.stageKeys) {
    if (!(k in stages)) continue; // 未声明 → 不参与
    const norm = normStatus(rawStatus(stages[k]));
    if (norm === null) continue; // n/a → 不参与
    parts.push(norm);
  }
  return parts;
}

// name / domain 的取值（D-PM-4）：字符串原样透传（不 trim、不校验不映射）；没写、不是字符串或是空串 → null
function textOrNull(v) {
  return typeof v === 'string' && v !== '' ? v : null;
}

// 模块级判定（纯函数）：已解析的 modules 数组（INDEX 声明次序）→ ModuleState[]，次序不变（排序是展示层的事，D-PM-6）。
// ModuleState = { name, domain, status, counted, done, stages }（D-PM-4）：
//   status   complete | in_progress | pending —— 计入的段走三路规则；
//            一个计入段都没有 → pending（列入清单与汇总，§3 Q2）
//   counted  计入的段数（stages[].status 非 null 的个数）；done 其中已完成的段数
//   stages   固定五项 { id, status }，id 与顶层 stages[].id 同组同序；null = 不计（未声明或 n/a 族）
function moduleStates(modules) {
  return modules.map((mod) => {
    const stages = STAGE_MAP.map((seg) => {
      const parts = moduleParts(mod, seg);
      return { id: seg.id, status: parts.length ? threeWay(parts) : null };
    });
    const counted = stages.filter((s) => s.status !== null).map((s) => s.status);
    return {
      name: textOrNull(mod.name),
      domain: textOrNull(mod.domain),
      status: counted.length ? threeWay(counted) : 'pending',
      counted: counted.length,
      done: counted.filter((s) => s === 'complete').length,
      stages,
    };
  });
}

// 模块汇总（D-PM-4）：{ total, complete, inProgress, pending } 四个整数，total = modules.length
function summarizeModules(states) {
  const n = (status) => states.filter((m) => m.status === status).length;
  return { total: states.length, complete: n('complete'), inProgress: n('in_progress'), pending: n('pending') };
}

// 降级返回（无 INDEX / 坏 YAML，D-PM-3）：没有 stages 行；模块清单与汇总一并给全（D-PM-4——
// parsePipeline 的两处提前返回都走这里，连着它的客户端才不会在「无索引」时拿到缺字段的结果）
function degraded(reason) {
  return { current: null, nextCommand: null, stages: [], reason, modules: [], moduleSummary: summarizeModules([]) };
}

// → { current, nextCommand, stages:[{id,title,status,command}], reason, modules, moduleSummary }
// current：首个非 complete 阶段；全 complete → 'delivered'；无 INDEX/不可解析 → null + reason
// modules / moduleSummary：功能模块清单与汇总（D-PM-4）；降级时是 [] 与四个 0
function parsePipeline(indexText) {
  const body = extractFrontmatter(indexText);
  if (body === null) return degraded('no-index');
  let data;
  try { data = parseYamlLite(body); } catch { return degraded('bad-yaml'); }
  const modules = data && Array.isArray(data.modules) ? data.modules.filter((m) => m && typeof m === 'object') : [];

  const rows = STAGE_MAP.map((seg) => {
    const status = seg.gateKey ? aggregateGate(modules, seg.gateKey) : aggregateStageKeys(modules, seg.stageKeys);
    return { id: seg.id, title: stageTitle(seg), status, command: seg.command };
  });

  const firstOpen = rows.find((r) => r.status !== 'complete');
  const states = moduleStates(modules);
  return {
    current: firstOpen ? firstOpen.id : 'delivered',
    nextCommand: firstOpen ? firstOpen.command : null,
    stages: rows,
    reason: modules.length ? null : 'no-modules',
    modules: states,
    moduleSummary: summarizeModules(states),
  };
}

module.exports = { parsePipeline, moduleStates };
