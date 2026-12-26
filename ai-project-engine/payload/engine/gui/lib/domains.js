'use strict';
const { t } = require('../../cli/lib/i18n');
// 领域视图快照（engine-gui-domains 01 §2）：项目设计文档的派生只读解析——
// 富态（domain-model.md / data-model*.md）→ 领域划分表/聚合根/库表；降级态（business-arch.md）→ 领域树；
// 恒有 → INDEX 模块板（复用 docs.indexBoard）。纪律：单源失败置 null 绝不抛（端点恒 200，02 §2）；
// core 经 bindCore 注入（server 热换同 docs.js）；文件发现限 profiles/<active>/ 前缀 + 深度上限。

const fs = require('node:fs');
const path = require('node:path');
const docs = require('./docs');

let core = null;
function bindCore(coreModule) { core = coreModule; }

// 与 docs.js 同防线：相对路径必须落在 root 内（containment）
function withinDir(root, rel) {
  const abs = path.resolve(root, rel);
  const rootAbs = path.resolve(root);
  if (abs !== rootAbs && !abs.startsWith(rootAbs + path.sep)) throw new Error(t('srv.domains.pathEscapes'));
  return abs;
}

// 按文件名在 profiles/<active>/ 下发现源文件（匹配器判定；跳过 node_modules/.git；深度≤5）
function findFile(root, active, match) {
  const baseRel = ['profiles', active].join('/');
  let found = null;
  const walk = (absDir, relDir, depth) => {
    if (found || depth > 5) return;
    let entries;
    try { entries = fs.readdirSync(absDir, { withFileTypes: true }); } catch { return; }
    for (const e of entries) {
      if (found) return;
      if (e.isDirectory()) {
        if (e.name === 'node_modules' || e.name === '.git') continue;
        walk(path.join(absDir, e.name), `${relDir}/${e.name}`, depth + 1);
      } else if (e.isFile() && match(e.name)) {
        found = `${relDir}/${e.name}`;
      }
    }
  };
  try { walk(withinDir(root, baseRel), baseRel, 0); } catch { return null; }
  return found;
}

function readMd(root, rel) {
  try { return fs.readFileSync(withinDir(root, rel), 'utf8').replace(/^\uFEFF/, ''); } catch { return null; }
}

// ---- md 表格解析：连续 | 行成表 → { header: string[], rows: string[][] }[] ----
function mdTables(text) {
  const tables = [];
  let cur = null;
  for (const line of text.split(/\r?\n/)) {
    if (/^\s*\|.*\|\s*$/.test(line)) {
      const cells = line.trim().replace(/^\|/, '').replace(/\|$/, '').split('|').map((c) => c.trim());
      (cur = cur || []).push(cells);
    } else if (cur) { tables.push(cur); cur = null; }
  }
  if (cur) tables.push(cur);
  return tables
    .filter((t) => t.length >= 2)
    .map((t) => ({ header: t[0], rows: t.slice(1).filter((r) => !r.every((c) => /^:?-{3,}:?$/.test(c))) }))
    .filter((t) => t.rows.length);
}

const colOf = (header, kw) => header.findIndex((h) => h.includes(kw));
const cell = (row, i) => (i >= 0 && i < row.length ? row[i] : '');
const clip = (s, n) => (String(s || '').length > n ? `${String(s || '').slice(0, n)}…` : String(s || ''));

// 退役/移除的域与对象：设计文档用 ~~划除~~ + 「（退役/移除 vX）」保留历史注记；领域视图只呈现现行模型，解析时跳过。
const retiredMarkup = (s) => /~~|退役|移除/.test(String(s || ''));
const domainKey = (s) => String(s || '').replace(/~~/g, '').replace(/[（(][^）)]*[）)]/g, '').trim();

// 对象去重：精确同名 + **词元重叠**（中英混名——「素材 Asset」与映射对合成短名「Asset」是同一对象）。
// 合并策略：fields/note 取更长者、tables 并集、name 取更完整（更长）者
function tokensOf(name) {
  return String(name || '').split(/\s+/).filter((t) => t.length >= 2);
}
function dedupeObjects(list) {
  const merged = [];
  for (const a of list || []) {
    const aToks = tokensOf(a.name);
    const dup = merged.find((m) => m.name === a.name || tokensOf(m.name).some((t) => aToks.includes(t)));
    if (!dup) { merged.push(a); continue; }
    if ((a.fields || '').length > (dup.fields || '').length) dup.fields = a.fields;
    if ((a.note || '').length > (dup.note || '').length) dup.note = a.note;
    if ((a.relation || '').length > (dup.relation || '').length) dup.relation = a.relation;
    if (a.domain && a.domain.length >= (dup.domain || '').length) dup.domain = a.domain;
    dup.tables = [...new Set([...(dup.tables || []), ...(a.tables || [])])];
    if (a.name.length > dup.name.length) dup.name = a.name;
  }
  return merged;
}

// ---- 「聚合→表」映射对（领域地图 03 修订）：叙述段形如 `Entity→tbl_entity/tbl_entity_ver；Asset→tbl_asset` ----
// 表名取标识符连续段（遇非标识符跳过——CJK 叙词不是表）；整段 <2 对则拒绝（防散文误配，如单句里只有一个映射对）
const IDENT = /^[A-Za-z][A-Za-z0-9_]*$/;
function parseMappingPairs(text) {
  const pairs = {};
  let count = 0;
  for (const seg of String(text || '').split(/[；;\n]/)) {
    const ar = seg.split('→');
    if (ar.length !== 2) continue;
    const name = ar[0].trim();
    if (!name || name.length > 24) continue;
    const body = ar[1].split('。')[0]; // 句号截断：句尾散文不进表名
    const tables = [];
    for (const tok of body.split(/[\/，,、\s]+/)) {
      const t = tok.replace(/^(及|和|与)/, '');
      if (IDENT.test(t) && !tables.includes(t) && tables.length < 8) tables.push(t);
    }
    if (tables.length) { pairs[name] = tables; count += 1; }
  }
  return count >= 2 ? pairs : {};
}

// ---- domain-model.md：域清单表 + 全量对象清单（含关系列） + 聚合根子集 + 存储映射段 ----
function parseDomainModel(text) {
  const out = { domains: [], objects: [], aggregates: [], mappingText: '' };
  // 单遍扫表：## 节标题随行跟踪（对象归属列缺失时，节标题即域来源——如「创作迭代域（核心域）领域对象清单」）
  let section = '';
  const tables = [];
  let cur = null;
  for (const line of text.split(/\r?\n/)) {
    const h = line.match(/^##\s+(.*)$/);
    if (h) {
      section = h[1].replace(/^\d[\d.]*\s*/, '').trim();
      if (cur) { tables.push(cur); cur = null; }
      continue;
    }
    if (/^\s*\|.*\|\s*$/.test(line)) {
      const cells = line.trim().replace(/^\|/, '').replace(/\|$/, '').split('|').map((c) => c.trim());
      cur = cur || { section, header: null, rows: [] };
      if (cur.header === null) cur.header = cells;
      else cur.rows.push(cells);
    } else if (cur) { tables.push(cur); cur = null; }
  }
  if (cur) tables.push(cur);

  // 先收集被划除/标记退役的域（上下文单元格含 ~~ 或「退役/移除」），对象行按域一并跳过
  const retiredDomains = new Set();
  for (const t of tables) {
    const h = t.header || [];
    if (colOf(h, '上下文') < 0 || colOf(h, '聚合根') < 0) continue;
    const c = colOf(h, '上下文');
    for (const r of t.rows) {
      if (retiredMarkup(cell(r, c))) retiredDomains.add(domainKey(cell(r, c)));
    }
  }

  for (const t of tables) {
    const header = t.header || [];
    const rows = t.rows.filter((r) => !r.every((c) => /^:?-{3,}:?$/.test(c)));
    if (!rows.length) continue;
    const ctx = colOf(header, '上下文');
    const aggCol = colOf(header, '聚合根');
    if (ctx >= 0 && aggCol >= 0) {
      const layer = colOf(header, '分层');
      const duty = colOf(header, '职责');
      const rel = colOf(header, '关联');
      for (const r of rows) {
        const context = cell(r, ctx);
        if (retiredMarkup(context)) continue;
        out.domains.push({
          context, layer: cell(r, layer), aggregates: cell(r, aggCol),
          responsibility: cell(r, duty), related: cell(r, rel),
        });
      }
      continue;
    }
    // 对象清单表：判定列字样因文档而异（建模判定/分类），归属列（归属/所属域）同理——
    // 真实表头为 `对象|分类|所属域|…`，此前只认「判定/归属」文案导致真实文件 0 命中（Gate2 首版失实的根源）
    const obj = colOf(header, '对象');
    const verdict = colOf(header, '判定') >= 0 ? colOf(header, '判定') : colOf(header, '分类');
    if (obj >= 0 && verdict >= 0) {
      const domain = colOf(header, '所属域') >= 0 ? colOf(header, '所属域') : colOf(header, '归属');
      const relation = colOf(header, '关系'); // 「与上级关系」列：隶属/嵌入/外联——对象间依赖与基数语义
      const enums = colOf(header, '枚举');
      const fields = colOf(header, '字段');
      const note = header.length - 1; // 末列作规则注记
      for (const r of rows) {
        // 归属列缺失（该节无表格、靠节标题定域）时用节标题去尾缀
        const dom = cell(r, domain) || t.section.replace(/领域对象清单$/, '').trim();
        const objName = cell(r, obj);
        if (retiredMarkup(objName) || retiredMarkup(dom) || retiredDomains.has(domainKey(dom))) continue;
        const entry = {
          name: objName, kind: cell(r, verdict), domain: dom,
          relation: cell(r, relation), fields: cell(r, fields), enums: cell(r, enums),
          note: clip(cell(r, note), 400),
        };
        out.objects.push(entry);
        if (entry.kind.includes('聚合根')) out.aggregates.push({ ...entry, fields: clip(entry.fields, 400) });
      }
    }
  }
  const m = text.split(/\r?\n/).find((l) => /存储映射/.test(l) && !l.trim().startsWith('|'));
  if (m) {
    out.mappingText = m.trim().replace(/\*\*/g, '');
    out.pairs = parseMappingPairs(out.mappingText);
  }
  return out;
}

// ---- data-model*.md：聚合持久映射（表格宽容 + 叙述段映射对）+ DDL 块 ----
function parseDataModel(text) {
  const out = { aggregates: [], objects: [], tables: [], pairs: {} };
  for (const t of mdTables(text)) {
    const obj = colOf(t.header, '对象');
    const verdict = colOf(t.header, '判定');
    if (obj >= 0 && verdict >= 0) {
      const domain = colOf(t.header, '归属');
      for (const r of t.rows) {
        if (!cell(r, verdict).includes('聚合根')) continue;
        if (retiredMarkup(cell(r, obj)) || retiredMarkup(cell(r, domain))) continue;
        out.aggregates.push({ name: cell(r, obj), domain: cell(r, domain), verdict: cell(r, verdict), fields: '', note: '' });
      }
    }
  }
  // 「聚合与持久映射」节叙述段 → 映射对（叙述段型；该节无表格时即聚合根来源）
  const sec = text.match(/聚合与持久映射[\s\S]*?(?=\n## |\s*$)/);
  if (sec) out.pairs = parseMappingPairs(sec[0]);
  if (!out.aggregates.length) {
    for (const [name, tables] of Object.entries(out.pairs)) {
      out.aggregates.push({ name, domain: '', verdict: '', fields: '', note: '', tables });
    }
  }
  const blocks = text.match(/```[a-z]*\s*\n[\s\S]*?```/g) || [];
  for (const b of blocks) {
    const ddl = b.replace(/^```[a-z]*\s*\n/, '').replace(/```\s*$/, '').trim();
    const m = ddl.match(/CREATE\s+TABLE\s+(?:IF\s+NOT\s+EXISTS\s+)?[`"[]?([A-Za-z_][A-Za-z0-9_]*)/i);
    if (m) out.tables.push({ name: m[1], ddl });
  }
  return out;
}

// ---- business-arch / function-list：标题树（G1-6：层级按秩压缩映射 1/2/3，非原始 heading 级） ----
function headingTree(text, sectionKw, maxNodes = 120) {
  const lines = text.split(/\r?\n/);
  const heads = [];
  let inSection = !sectionKw; // 无关键字 → 全文
  for (const l of lines) {
    const h = l.match(/^(#{2,6})\s+(.*)$/);
    if (!h) continue;
    const level = h[1].length;
    const title = h[2].trim();
    if (level === 2) {
      inSection = sectionKw ? title.includes(sectionKw) : true;
      continue; // ## 部分标题不入树（树从领域级起）
    }
    if (inSection && level >= 3) heads.push({ level, title });
  }
  if (!heads.length) return [];
  const ranks = [...new Set(heads.map((x) => x.level))].sort((a, b) => a - b);
  return heads.slice(0, maxNodes).map((x) => ({
    depth: Math.min(ranks.indexOf(x.level) + 1, 3),
    title: x.title.replace(/^\d+(\.\d+)*\s*/, ''), // 去编号前缀（2.1.1 → 标题）
  }));
}

// ---- 快照总装（02 §1 契约） ----
function snapshot(rootArg) {
  const root = core.validateRoot(rootArg);
  const act = core.readActivation(root);
  const out = {
    level: 'none', profile: act.settingsActive || null,
    domains: null, aggregates: null, objects: null, regions: null,
    storage: { kind: 'none', tables: [], mappingText: '' },
    archTree: null, funcTree: null, boards: [], sources: {},
  };
  try { out.boards = (docs.indexBoard(root).boards || []); } catch { /* 板失败不阻断 */ }
  if (!act.settingsActive) return out;
  const rel = {
    domainModel: findFile(root, act.settingsActive, (n) => n === 'domain-model.md'),
    dataModel: findFile(root, act.settingsActive, (n) => /^data-model.*\.md$/.test(n)),
    businessArch: findFile(root, act.settingsActive, (n) => n === 'business-arch.md'),
    functionList: findFile(root, act.settingsActive, (n) => n === 'function-list.md'),
  };
  const rich = [];
  const pairsAll = {};
  if (rel.domainModel) {
    rich.push('domainModel');
    out.sources.domainModel = rel.domainModel;
    try {
      const p = parseDomainModel(readMd(root, rel.domainModel) || '');
      if (p.domains.length) out.domains = p.domains;
      if (p.mappingText) out.storage.mappingText = p.mappingText;
      Object.assign(pairsAll, p.pairs || {});
      (out.aggregates = out.aggregates || []).push(...p.aggregates);
      (out.objects = out.objects || []).push(...p.objects);
    } catch { /* 单源失败置空 */ }
  }
  if (rel.dataModel) {
    rich.push('dataModel');
    out.sources.dataModel = rel.dataModel;
    try {
      const p = parseDataModel(readMd(root, rel.dataModel) || '');
      if (p.tables.length) out.storage.tables.push(...p.tables);
      Object.assign(pairsAll, p.pairs || {});
      (out.aggregates = out.aggregates || []).push(...p.aggregates);
      (out.objects = out.objects || []).push(...p.objects);
    } catch { /* 单源失败置空 */ }
  }
  if (out.aggregates && out.aggregates.length) {
    out.aggregates = dedupeObjects(out.aggregates);
    for (const a of out.aggregates) a.tables = pairsAll[a.name] || a.tables || [];
  } else {
    out.aggregates = null;
  }
  if (out.objects && out.objects.length) {
    out.objects = dedupeObjects(out.objects);
    for (const o of out.objects) o.tables = pairsAll[o.name] || o.tables || [];
  } else {
    out.objects = null;
  }
  // 领域地图 regions（03 修订 §2）：域清单行 × 聚合根匹配（清单单元格含名 / 归属≈上下文）；
  // 未匹配聚合根归入尾部「未归组聚合」区。对象全量同法匹配进 region.objects（点击实体卡展开数据结构）
  if (out.domains && (out.aggregates || out.objects)) {
    const norm = (s) => String(s || '').replace(/（[^）]*）/g, '').trim();
    const usedA = new Set();
    const usedO = new Set();
    const matchOne = (item, d) => (d.aggregates || '').includes(item.name)
      || (item.domain && (() => { const c = norm(d.context); const dm = norm(item.domain); return c.includes(dm) || dm.includes(c); })());
    const collect = (list, usedSet) => (d) => (list || []).filter((it) => {
      if (usedSet.has(it.name)) return false;
      const hit = matchOne(it, d);
      if (hit) usedSet.add(it.name);
      return hit;
    });
    const pickAgg = collect(out.aggregates, usedA);
    const pickObj = collect(out.objects, usedO);
    out.regions = [];
    for (const d of out.domains) {
      const aggs = pickAgg(d);
      const objs = pickObj(d);
      if (aggs.length || objs.length || d.responsibility || d.context) {
        out.regions.push({ context: d.context, layer: d.layer, responsibility: d.responsibility, related: d.related, aggregates: aggs, objects: objs });
      }
    }
    // 尾区：仅收未匹配的聚合根（「未归组聚合」语义即聚合根；值对象/关联对象留在 out.objects 全量不上图）
    const rest = (out.aggregates || []).filter((a) => !usedA.has(a.name));
    if (rest.length) out.regions.push({ context: '未归组聚合', layer: '', responsibility: '', related: '', aggregates: rest, objects: [] });
  }
  if (out.storage.tables.length) out.storage.kind = 'ddl';
  else if (out.storage.mappingText) out.storage.kind = 'mapping';
  if (rel.businessArch) {
    out.sources.businessArch = rel.businessArch;
    try {
      const tree = headingTree(readMd(root, rel.businessArch) || '', '业务架构');
      if (tree.length) out.archTree = tree;
    } catch { /* 置空 */ }
  }
  if (rel.functionList) {
    out.sources.functionList = rel.functionList;
    try {
      const tree = headingTree(readMd(root, rel.functionList) || '', null);
      if (tree.length) out.funcTree = tree;
    } catch { /* 置空 */ }
  }
  out.level = rich.length ? 'rich' : (out.archTree && out.archTree.length ? 'fallback' : 'none');
  return out;
}

module.exports = { bindCore, snapshot };
