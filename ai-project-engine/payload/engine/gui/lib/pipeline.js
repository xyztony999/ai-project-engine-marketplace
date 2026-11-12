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

const STAGE_MAP = [
  { id: 'design', title: t('srv.pipeline.stageDesign'), stageKeys: ['requirement', 'api', 'interaction'], command: '/design' },
  { id: 'gate1', title: 'Gate 1', gateKey: 'gate1', command: '/validate' },
  { id: 'backend', title: t('srv.pipeline.stageBackend'), stageKeys: ['backend'], command: '/feature' },
  { id: 'frontend', title: t('srv.pipeline.stageFrontend'), stageKeys: ['frontend'], command: '/feature' },
  { id: 'gate2', title: 'Gate 2', gateKey: 'gate2', command: '/validate' },
];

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

// → { current, nextCommand, stages:[{id,title,status,command}], reason }
// current：首个非 complete 阶段；全 complete → 'delivered'；无 INDEX/不可解析 → null + reason
function parsePipeline(indexText) {
  const body = extractFrontmatter(indexText);
  if (body === null) {
    return { current: null, nextCommand: null, stages: [], reason: 'no-index' };
  }
  let data;
  try { data = parseYamlLite(body); } catch { return { current: null, nextCommand: null, stages: [], reason: 'bad-yaml' }; }
  const modules = data && Array.isArray(data.modules) ? data.modules.filter((m) => m && typeof m === 'object') : [];

  const rows = STAGE_MAP.map((seg) => {
    const status = seg.gateKey ? aggregateGate(modules, seg.gateKey) : aggregateStageKeys(modules, seg.stageKeys);
    return { id: seg.id, title: seg.title, status, command: seg.command };
  });

  const firstOpen = rows.find((r) => r.status !== 'complete');
  return {
    current: firstOpen ? firstOpen.id : 'delivered',
    nextCommand: firstOpen ? firstOpen.command : null,
    stages: rows,
    reason: modules.length ? null : 'no-modules',
  };
}

module.exports = { parsePipeline };
