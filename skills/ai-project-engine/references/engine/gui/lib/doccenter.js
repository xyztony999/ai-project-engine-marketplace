'use strict';
const { t } = require('../../cli/lib/i18n');
// 老版文档中心 API 适配层（doc-center 复活接入）：
// 老页 engine/doc-center/doc-center.html（1823959 原样复活）fetch /dc/api/{roots,domains,tree,file,refs,names}
// （原 /api/* 前缀，避免与工作台现有 /api 路由冲突）。
// 契约出处＝老页消费端 JS（renderL1/L2/renderRootTabs/loadDocument/loadRefs）与老 server.js 端点语义。
// 多根映射：老页单仓多根（engine/repo/profile:<name>）→ 工作台「引擎自身 + 注册表项目（project:<id>）」；
// tree/file/refs 参照老 server.js 的扫描/白名单/链接提取语义实现（lib/docs.js 的树/渲染形状与老页契约不同，
// 其 INDEX 板经 lib/domains.js 快照间接复用）；names 读老版 defaults/doc-center.json；
// domains 按老契约 { domains, domainDetails } 形状由 lib/domains.js 快照合成，项目仓缺失 doc-center.json 时
// 写入项目仓 profiles/<name>/doc-center.json（老契约约定位置），写入失败内存兜底。
// GUI 工作台功能视图同管线按项目取数（funcviewFor）：domains[id] 额外 passthrough layer/related
// （老页消费端忽略多余键）——分层域图与域间依赖边不再依赖快照双端点。

const fs = require('node:fs');
const path = require('node:path');
const registry = require('./registry');
const domains = require('./domains');

// 老版 doc-center 静态目录（engine/gui/lib → ../../doc-center）
const DC_DIR = path.resolve(__dirname, '..', '..', 'doc-center');

// core 经 bindCore 注入（与 docs.js/domains.js 同法，server 按 lib/engine.js 解析结果绑定）
let core = null;
function bindCore(coreModule) { core = coreModule; }

// ─── names：老版 defaults/doc-center.json 的 names-map ─────────────────────

function loadDefaults() {
  try { return JSON.parse(fs.readFileSync(path.join(DC_DIR, 'defaults', 'doc-center.json'), 'utf8')); }
  catch { return {}; }
}
function namesMap() { return loadDefaults()['names-map'] || {}; }

// ─── 工具（老 server.js 414-434 同语义：编号前缀剥离 + names-map 翻译）────

function cnName(englishName, nm) {
  return (nm || namesMap())[englishName] || englishName;
}
function dirDisplayName(dirName, nm) {
  const m = dirName.match(/^((?:[A-Z]-)?\d{2,}(?:-\d{2,})*[-_]?)(.+)/);
  if (m) return m[1] + cnName(m[2], nm);
  return cnName(dirName, nm);
}
function fileDisplayName(fileName, nm) {
  const raw = fileName.replace(/\.(md|sql)$/i, '');
  const m = raw.match(/^(\d{1,2}[-_])(.+)/);
  if (m) return m[1] + cnName(m[2], nm);
  return cnName(raw, nm);
}

// ─── 多根：引擎自身 + 注册表项目 ──────────────────────────────────────────

// 根对象（内部形状；base 不下发前端）
// engine 根：base=引擎仓根，树/文件路径带 engine/ 前缀（openEngineDoc('engine/01-…') 与 inferRootId 对齐）
// project:<id> 根：base=项目仓根，老页按 profile 根语义渲染（renderL1 ❸ 层/引导卡/scanProfileForTree）
function buildRoots() {
  const roots = [];
  try {
    roots.push({ id: 'engine', title: '引擎手册', type: 'engine', profileType: null,
      profileName: null, active: false, base: core.engineSelfRoot() });
  } catch { /* 引擎自解析失败 → 不含 engine 根（项目根仍可浏览） */ }
  for (const p of registry.list()) {
    let activeProfile = null;
    try { activeProfile = core.readActivation(p.root).settingsActive || null; } catch { /* 项目不可读按未激活 */ }
    roots.push({ id: 'project:' + p.id, title: p.note || path.basename(p.root), type: 'profile',
      profileType: 'business', profileName: activeProfile, active: !!activeProfile, base: p.root });
  }
  return roots;
}

// /dc/api/roots 契约（老 server.js:490-497）：{ active, roots: [{id,title,type,profileType,active,profileName}] }
// active＝老页「全局激活业务 profile 名」（默认根与已激活横幅）；多项目映射＝第一个激活了业务 profile 的项目
function rootsPayload() {
  const roots = buildRoots();
  const firstActive = roots.find((r) => r.active);
  return {
    active: firstActive ? firstActive.profileName : null,
    roots: roots.map(({ base, ...rest }) => rest),
  };
}

function resolveRoot(rootId) {
  return buildRoots().find((r) => r.id === rootId) || null;
}

// ─── 文档树（老 scanRootForTree / scanProfileForTree 同语义）──────────────

function scanRootForTree(root) {
  const nm = namesMap();
  const docSort = loadDefaults()['doc-sort'] || {};

  function walk(dirPath) {
    const entries = fs.readdirSync(dirPath, { withFileTypes: true })
      .filter((e) => !e.name.startsWith('.') && e.name !== 'node_modules' && e.name !== 'assets');
    entries.sort((a, b) => {
      if (a.type !== b.type) return a.type === 'directory' ? -1 : 1;
      const relA = path.relative(root.base, path.join(dirPath, a.name)).split(path.sep).join('/');
      const relB = path.relative(root.base, path.join(dirPath, b.name)).split(path.sep).join('/');
      const sortA = docSort[relA] ?? 999999;
      const sortB = docSort[relB] ?? 999999;
      return sortA !== sortB ? sortA - sortB : a.name.localeCompare(b.name);
    });
    return entries.map((entry) => {
      const fullPath = path.join(dirPath, entry.name);
      const relPath = path.relative(root.base, fullPath).split(path.sep).join('/');
      if (entry.isDirectory()) {
        const children = walk(fullPath);
        return { name: entry.name, displayName: dirDisplayName(entry.name, nm), type: 'directory',
          path: relPath, children, isEmpty: children.length === 0 };
      }
      if (entry.isFile() && /\.(md|sql)$/i.test(entry.name)) {
        return { name: entry.name, displayName: fileDisplayName(entry.name, nm), type: 'file', path: relPath };
      }
      return null;
    }).filter(Boolean);
  }
  return walk(path.join(root.base, 'engine'));
}

// 项目根：老 scanProfileForTree 语义——激活 profile 时 base=项目仓 profiles/<name>/，
// 树节点 path 带 profiles/<name>/ 前缀（与老页 inferRootId 深链推断、老版树形状一致）；
// 未激活项目 → 扫仓根 profiles/ 全树 + CLAUDE.md/README.md（浏览全项目）
function scanProjectForTree(root) {
  const nm = namesMap();
  const nodes = [];

  function walkDir(dirPath, pathPrefix) {
    return fs.readdirSync(dirPath, { withFileTypes: true })
      .filter((e) => !e.name.startsWith('.') && e.name !== 'node_modules')
      .sort((a, b) => (a.type !== b.type ? (a.type === 'directory' ? -1 : 1) : a.name.localeCompare(b.name)))
      .map((entry) => {
        const fp = path.join(dirPath, entry.name);
        const rp = pathPrefix ? pathPrefix + '/' + entry.name : entry.name;
        if (entry.isDirectory()) {
          return { name: entry.name, displayName: dirDisplayName(entry.name, nm), type: 'directory',
            path: rp, children: walkDir(fp, rp), isEmpty: false };
        }
        if (entry.isFile() && /\.(md|sql)$/i.test(entry.name)) {
          return { name: entry.name, displayName: fileDisplayName(entry.name, nm), type: 'file', path: rp };
        }
        return null;
      }).filter(Boolean);
  }

  // 未激活：profiles/ 全树 + 根白名单文档（近似老 repo 根白名单语义）
  if (!root.profileName) {
    const profDir = path.join(root.base, 'profiles');
    if (fs.existsSync(profDir)) {
      const children = walkDir(profDir, 'profiles');
      if (children.length) nodes.push(...children);
    }
    for (const f of ['CLAUDE.md', 'README.md']) {
      if (fs.existsSync(path.join(root.base, f))) {
        nodes.push({ name: f, displayName: fileDisplayName(f, nm), type: 'file', path: f });
      }
    }
    return nodes;
  }

  // 激活 profile：老 scanProfileForTree 四段（workspace 0X- / knowledge / CLAUDE.md / 其余资产目录）
  const pfx = 'profiles/' + root.profileName;
  const base = path.join(root.base, 'profiles', root.profileName);
  const rpOf = (rel) => pfx + '/' + rel;

  const wsDir = path.join(base, 'workspace');
  if (fs.existsSync(wsDir)) {
    fs.readdirSync(wsDir, { withFileTypes: true })
      .filter((e) => e.isDirectory() && /^\d{2}-/.test(e.name))
      .sort((a, b) => a.name.localeCompare(b.name))
      .forEach((e) => {
        const children = walkDir(path.join(wsDir, e.name), rpOf('workspace/' + e.name));
        nodes.push({ name: 'workspace/' + e.name, displayName: dirDisplayName(e.name, nm),
          type: 'directory', path: rpOf('workspace/' + e.name), children, isEmpty: children.length === 0 });
      });
  }

  const kbDir = path.join(base, 'knowledge');
  if (fs.existsSync(kbDir)) {
    const children = walkDir(kbDir, rpOf('knowledge'));
    if (children.length) nodes.push({ name: 'knowledge', displayName: cnName('knowledge', nm),
      type: 'directory', path: rpOf('knowledge'), children, isEmpty: false });
  }

  const profMd = path.join(base, 'CLAUDE.md');
  if (fs.existsSync(profMd)) {
    nodes.push({ name: 'CLAUDE.md', displayName: '项目知识注入', type: 'file', path: rpOf('CLAUDE.md') });
  }

  const covered = ['workspace', 'knowledge'];
  fs.readdirSync(base, { withFileTypes: true })
    .filter((e) => e.isDirectory() && !e.name.startsWith('.') && e.name !== 'node_modules' && !covered.includes(e.name))
    .sort((a, b) => a.name.localeCompare(b.name))
    .forEach((e) => {
      const children = walkDir(path.join(base, e.name), rpOf(e.name));
      if (children.length) nodes.push({ name: e.name, displayName: dirDisplayName(e.name, nm),
        type: 'directory', path: rpOf(e.name), children, isEmpty: false });
    });

  return nodes;
}

function treeFor(rootId) {
  const root = resolveRoot(rootId);
  if (!root) { const e = new Error('Root not found'); e.statusCode = 404; throw e; }
  return root.type === 'engine' ? scanRootForTree(root) : scanProjectForTree(root);
}

// ─── 文件定位（老 /api/file + isAllowedPath 的多根映射）───────────────────

const FILE_EXTS = /\.(md|sql)$/i;
const MAX_FILE_BYTES = 512 * 1024; // 与 lib/docs.js 渲染上限一致
const PROJECT_SKIP = new Set(['node_modules', '.git', 'engine', 'gui', 'src-tauri', 'www-dist']);

function withinBase(base, rel) {
  const abs = path.resolve(base, rel);
  if (abs !== path.resolve(base) && !abs.startsWith(path.resolve(base) + path.sep)) return null;
  return abs;
}

// 定位 path → { root, abs, rel }：
// 1) engine/ 前缀 → 引擎仓（老 isAllowedPath：engine/** 除 assets）
// 2) 注册表顺序遍历项目仓（项目内任意 .md/.sql，排除 node_modules/.git/engine/gui 等 GUI 自身目录）
function locate(relPath) {
  if (typeof relPath !== 'string' || !relPath || relPath.includes('\0')) return null;
  const normRel = relPath.split(path.sep).join('/');
  if (normRel.split('/').includes('..')) return null; // 树产生的路径不含 ..；显式拒绝段级回溯
  const roots = buildRoots();
  const engineRoot = roots.find((r) => r.type === 'engine');
  if (engineRoot && normRel.startsWith('engine/') && !normRel.split('/').includes('assets')) {
    if (!FILE_EXTS.test(normRel)) return null;
    // 相对 engine/ 子目录解析（老 isAllowedPath 语义：resolve 后必须仍在 engine/ 内，engine/../x 不放行）
    const abs = withinBase(path.join(engineRoot.base, 'engine'), normRel.slice('engine/'.length));
    if (abs) return { root: engineRoot, abs, rel: normRel };
    return null;
  }
  for (const r of roots) {
    if (r.type !== 'profile') continue;
    if (!FILE_EXTS.test(normRel)) continue;
    if (PROJECT_SKIP.has(normRel.split('/')[0])) continue;
    const abs = withinBase(r.base, normRel);
    if (!abs) continue;
    try { if (fs.statSync(abs).isFile()) return { root: r, abs, rel: normRel }; } catch { /* 不存在 → 下一根 */ }
  }
  return null;
}

// /dc/api/file：成功返回原文（老页 res.text() 消费；老 getContentType 的 .md/.sql → text/plain）
function fileContent(relPath) {
  const hit = locate(relPath);
  if (!hit) { const e = new Error('Access denied or not found'); e.statusCode = 404; throw e; }
  const st = fs.statSync(hit.abs);
  if (st.size > MAX_FILE_BYTES) { const e = new Error(t('srv.doccenter.tooLarge')); e.statusCode = 400; throw e; }
  return { content: fs.readFileSync(hit.abs, 'utf8'), contentType: 'text/plain; charset=utf-8' };
}

// ─── 引用关系（老 extractRefs 同语义：md 相对链接 → refs/refedBy）─────────

// 扫描根的 md 集合：engine 根 → engine/**；项目根 → 项目仓全量 md（排除 node_modules/.git 及 GUI 自身目录）
// project-all（GUI 工作台反链，以项目根为根）→ 仓内全量 md（与 GUI 文档树同域，含 engine/；仅排除 node_modules/.git/点目录）
function collectRootMds(root) {
  const acc = [];
  const skip = root.type === 'engine'
    ? new Set(['node_modules', 'assets'])
    : root.type === 'project-all'
      ? new Set(['node_modules', '.git'])
      : new Set(['node_modules', '.git', ...PROJECT_SKIP]);
  const bases = root.type === 'engine' ? ['engine'] : [''];
  const walk = (absDir, relDir, depth) => {
    if (depth > 8) return;
    let entries;
    try { entries = fs.readdirSync(absDir, { withFileTypes: true }); } catch { return; }
    for (const e of entries) {
      if (e.name.startsWith('.') || skip.has(e.name)) continue;
      const fp = path.join(absDir, e.name);
      const rp = relDir ? relDir + '/' + e.name : e.name;
      if (e.isDirectory()) walk(fp, rp, depth + 1);
      else if (e.isFile() && /\.md$/i.test(e.name)) acc.push({ abs: fp, rel: rp });
    }
  };
  for (const b of bases) walk(path.join(root.base, b), b, 0);
  return acc;
}

const refsCache = new Map(); // rootId → { data: { refs, refedBy }, at }（进程内缓存；根集合变化后按新 rootId 自然分键）

// ttlMs 缺省＝进程内常驻（/dc/api/refs 老语义）；给定则过期重扫（GUI 工作台反链：文档可就地编辑）
function extractRefsFor(root, ttlMs) {
  const hit = refsCache.get(root.id);
  if (hit && (ttlMs === undefined || Date.now() - hit.at < ttlMs)) return hit.data;
  const refs = {};
  const refedBy = {};
  for (const doc of collectRootMds(root)) {
    let content;
    try { content = fs.readFileSync(doc.abs, 'utf8'); } catch { continue; }
    const linkRegex = /\[([^\]]*)\]\(([^)]+\.md)\)/gi;
    for (const m of content.matchAll(linkRegex)) {
      const linkTarget = m[2];
      if (linkTarget.startsWith('http://') || linkTarget.startsWith('https://')) continue;
      const resolved = path.resolve(path.dirname(doc.abs), linkTarget.split('#')[0]);
      const relToRoot = path.relative(root.base, resolved).split(path.sep).join('/');
      if (relToRoot.startsWith('..') || path.isAbsolute(relToRoot)) continue;
      if (relToRoot !== doc.rel && fs.existsSync(resolved)) {
        if (!refs[doc.rel]) refs[doc.rel] = [];
        if (!refs[doc.rel].includes(relToRoot)) refs[doc.rel].push(relToRoot);
        if (!refedBy[relToRoot]) refedBy[relToRoot] = [];
        if (!refedBy[relToRoot].includes(doc.rel)) refedBy[relToRoot].push(doc.rel);
      }
    }
  }
  const data = { refs, refedBy };
  refsCache.set(root.id, { data, at: Date.now() });
  return data;
}

function refsFor(relPath) {
  const hit = locate(relPath);
  if (!hit) return { path: relPath, refs: [], refedBy: [] };
  const { refs, refedBy } = extractRefsFor(hit.root);
  return { path: relPath, refs: refs[hit.rel] || [], refedBy: refedBy[hit.rel] || [] };
}

// GUI 工作台文档区反链（GET /api/projects/:id/refs?path=）：以项目根为根复用 extractRefs 语义，
// path/refs/refedBy 均为项目根相对路径（与 /api/projects/:id/docs 树、/doc?path= 同形）。
// 短 TTL 缓存：避免逐次全仓扫描，同时就地编辑后片刻即反映新链接。
const PROJECT_REFS_TTL_MS = 10 * 1000;
function projectRefs(projectRoot, relPath) {
  const bad = (msg) => { const e = new Error(msg); e.statusCode = 400; return e; };
  if (typeof relPath !== 'string' || !relPath || relPath.includes('\0')) throw bad(t('srv.doccenter.pathRequired'));
  const norm = relPath.replace(/\\/g, '/');
  if (!/\.md$/i.test(norm)) throw bad(t('srv.docs.mdOnly'));
  if (norm.startsWith('/') || path.isAbsolute(norm) || norm.split('/').includes('..')) throw bad(t('srv.doccenter.pathEscapes', { n1: relPath }));
  const base = path.resolve(projectRoot);
  const { refs, refedBy } = extractRefsFor({ id: 'gui:' + base, type: 'project-all', base }, PROJECT_REFS_TTL_MS);
  return { path: norm, refs: refs[norm] || [], refedBy: refedBy[norm] || [] };
}

// ─── domains：老契约 { domains, domainDetails } + 生成器 ──────────────────

const EMPTY_MODULE_DOCS = { domains: {}, domainDetails: {} };

const norm = (s) => String(s || '').replace(/（[^）]*）/g, '').trim();
const clip = (s, n) => (String(s || '').length > n ? String(s || '').slice(0, n) + '…' : String(s || ''));
// 「— / 无」等占位关系归一为空（老页 renderDomainDetail 以 relation 非空连边）
const NO_RELATION = new Set(['—', '－', '–', '-', '无', '']);
const cleanRelation = (s) => (NO_RELATION.has(String(s || '').trim()) ? '' : String(s || '').trim());

// INDEX 模块 → 域匹配（lib/domains.js regions 同法：清单单元格含名 / 归属≈上下文）
const modulesOf = (snap) => (snap.boards || []).flatMap((b) => b.modules || []);
const modsOfDomain = (mods, context) => mods.filter((m) => m.domain && (() => {
  const c = norm(context);
  const d = norm(m.domain);
  return c.includes(d) || d.includes(c);
})());

// 快照对象 → 老契约 object：聚合根=aggregate；「隶属/嵌入」关系作子实体（parent=宿主，1:N 紫边）；其余=实体（relation 边标）
function toContractObject(o) {
  const isAgg = (o.kind || '').includes('聚合根');
  const rel = cleanRelation(o.relation);
  let parent = null;
  if (!isAgg && rel && /隶属|嵌入/.test(rel)) {
    const host = (rel.match(/隶属\s*([^\s（(，,、]+)/) || rel.match(/嵌入\s*([^\s（(，,、]+)/) || [])[1];
    parent = host || null;
  }
  return { name: o.name, table: (o.tables && o.tables[0]) || '', type: isAgg ? 'aggregate' : (parent ? 'child' : 'entity'),
    relation: rel, parent, condition: '' };
}

// rich（domain-model/data-model）→ 老契约：
// domains[id] = { name, layer, related, fishbone:{ spine, upperRibs, lowerRibs } }
// domainDetails[id] = { description, tablePrefix, tableCount, aggregateRoot, objects }
function synthesizeRich(snap) {
  const mods = modulesOf(snap);
  const domainsOut = {};
  const detailsOut = {};

  // 表前缀：存储映射段「前缀 dm_」；表数：聚合映射表 ∪ DDL 表名的并集
  const prefixM = (snap.storage.mappingText || '').match(/前缀\s*([A-Za-z_][A-Za-z0-9_]*)/);
  const tablePrefix = prefixM ? prefixM[1] : '';
  const tableNames = new Set((snap.storage.tables || []).map((t) => t.name));
  for (const a of snap.aggregates || []) for (const t of a.tables || []) tableNames.add(t);

  for (const [i, d] of (snap.domains || []).entries()) {
    const id = d.context || 'domain-' + (i + 1);
    const region = (snap.regions || []).find((r) => norm(r.context) === norm(d.context)) || { aggregates: [], objects: [] };
    const dMods = modsOfDomain(mods, d.context);
    // spine（主线串接卡）：域内 INDEX 模块优先（流水线模块即主线），否则聚合根卡，否则域单卡
    const spine = dMods.length
      ? dMods.map((m) => ({ code: m.name, name: m.name, desc: m.domain || '' }))
      : (region.aggregates || []).length
        ? region.aggregates.map((a, j) => ({ code: (a.tables && a.tables[0]) || 'AGG-' + (j + 1), name: a.name, desc: clip(a.fields, 60) }))
        : [{ code: 'D' + (i + 1), name: id, desc: d.responsibility || '' }];
    domainsOut[id] = { name: id, layer: d.layer || '', related: d.related || '', fishbone: { spine, upperRibs: [], lowerRibs: [] } };

    // objects：region.objects 全量（含聚合根行）∪ 聚合根独有（对象清单未列、经映射对补齐——如素材品牌/Asset）
    const named = new Set((region.objects || []).map((o) => o.name));
    const objects = (region.objects || []).map((o) => toContractObject(o));
    for (const a of region.aggregates || []) {
      if (named.has(a.name)) continue;
      objects.push({ name: a.name, table: (a.tables && a.tables[0]) || '', type: 'aggregate',
        relation: '', parent: null, condition: '' });
    }
    if (objects.length) {
      // 首个聚合根不自我连线（老页以 find(type=aggregate) 的第一个作 agg 节点，relation 非空会产生自连边）
      const firstAgg = objects.find((o) => o.type === 'aggregate');
      if (firstAgg) firstAgg.relation = '';
      detailsOut[id] = {
        description: d.responsibility || '',
        tablePrefix,
        tableCount: tableNames.size,
        aggregateRoot: firstAgg ? firstAgg.name : '',
        objects,
      };
    }
  }

  // 尾区（未归组聚合）也出域卡——独立聚合不丢视图（名称沿用快照尾区语境）
  const rest = (snap.regions || []).find((r) => r.context === '未归组聚合' && (r.aggregates || []).length);
  if (rest) {
    domainsOut['未归组聚合'] = {
      name: '未归组聚合', layer: '', related: '',
      fishbone: { spine: rest.aggregates.map((a, j) => ({ code: (a.tables && a.tables[0]) || 'AGG-' + (j + 1), name: a.name, desc: clip(a.fields, 60) })), upperRibs: [], lowerRibs: [] },
    };
    detailsOut['未归组聚合'] = {
      description: '对象清单中归属域不在业务域清单的聚合根（自动归集）',
      tablePrefix, tableCount: tableNames.size,
      aggregateRoot: rest.aggregates[0].name,
      objects: rest.aggregates.map((a) => ({ name: a.name, table: (a.tables && a.tables[0]) || '', type: 'aggregate', relation: '', parent: null, condition: '' })),
    };
  }
  return { domains: domainsOut, domainDetails: detailsOut };
}

// fallback（business-arch）→ 老契约：depth1=域卡；spine=域内 INDEX 模块（无则域单卡）；
// upperRibs=depth2 子功能卡（col 对齐脊柱列）；无对象数据 → domainDetails 空（老页 enterDomain 跳过对象图只渲染鱼骨）。
// 层标：depth1 标题括号标注优先（「### 2.1 身份建档与维护（核心域）」→ layer=核心域，2026-11-11 用户确认约定），
// 无标注按域序统一「业务域」单层——前端层框形态仍在；无域间关系来源 → related 恒空（前端保持层间连接符、隐藏跨域边，不硬造）。
// 文档性 ### 节排除：depth1 无任何 depth2 子项（如「本架构概览」架构总览节）不是功能域，不生成空壳域卡
function synthesizeFallback(snap) {
  const groups = [];
  let cur = null;
  for (const n of snap.archTree || []) {
    if (n.depth === 1) { cur = { title: n.title, layer: '', subs: [] }; groups.push(cur); }
    else if (cur && n.depth === 2) cur.subs.push(n.title);
  }
  // 文档性 ### 节（无子功能且名字是概览/背景类）不生成域卡——真实功能域必有子功能/子域
  const DOC_NODE = /概览|背景|目标|定位|范围|说明|约定|原则/;
  const usable = groups.filter((g) => g.subs.length > 0 || !DOC_NODE.test(g.title.replace(/（[^）]*）/g, '')));
  if (!usable.length) return null;
  const mods = modulesOf(snap);
  const domainsOut = {};
  for (const [i, g] of usable.entries()) {
    const bare = g.title.replace(/（[^）]*）/g, '').trim();
    const layerM = g.title.match(/（([^）]+)）/);
    // 括号内层名可含说明尾段（「核心域，内含基础数据子域」）——取逗号/分号前首段为层名
    const layer = layerM ? layerM[1].split(/[，,；;]/)[0].trim() || '业务域' : '业务域';
    const dMods = modsOfDomain(mods, bare);
    const spine = dMods.length
      ? dMods.map((m) => ({ code: m.name, name: m.name, desc: m.domain || '' }))
      : [{ code: 'S' + (i + 1), name: bare, desc: '' }];
    const upperRibs = g.subs.slice(0, 12).map((s, j) => ({
      code: 'U' + (i + 1) + '-' + (j + 1), name: s, desc: '', col: spine.length ? j % spine.length : 0,
    }));
    domainsOut[bare] = { name: bare, layer, related: '', fishbone: { spine, upperRibs, lowerRibs: [] } };
  }
  return { domains: domainsOut, domainDetails: {} };
}

// rich 无域清单（仅 data-model，叙述段型）：archTree 兜底域（同 fallback 形态）+「聚合与库表」单域——
// 聚合根/库表数据不因缺 domain-model 域清单而整域白板；spine=聚合根卡，objects=聚合根三色图
function synthesizeAggOnly(snap) {
  const base = (snap.archTree || []).length
    ? (synthesizeFallback(snap) || { domains: {}, domainDetails: {} })
    : { domains: {}, domainDetails: {} };
  const aggregates = snap.aggregates || [];
  const prefixM = (snap.storage.mappingText || '').match(/前缀\s*([A-Za-z_][A-Za-z0-9_]*)/);
  const tableNames = new Set((snap.storage.tables || []).map((t) => t.name));
  for (const a of aggregates) for (const t of a.tables || []) tableNames.add(t);
  base.domains['聚合与库表'] = {
    name: '聚合与库表', layer: '业务域', related: '',
    fishbone: {
      spine: aggregates.map((a, j) => ({ code: (a.tables && a.tables[0]) || 'AGG-' + (j + 1), name: a.name, desc: clip(a.fields, 60) })),
      upperRibs: [], lowerRibs: [],
    },
  };
  base.domainDetails['聚合与库表'] = {
    description: '数据模型聚合根（设计文档未含业务域清单）',
    tablePrefix: prefixM ? prefixM[1] : '',
    tableCount: tableNames.size,
    aggregateRoot: aggregates[0] ? aggregates[0].name : '',
    objects: aggregates.map((a) => ({ name: a.name, table: (a.tables && a.tables[0]) || '', type: 'aggregate', relation: '', parent: null, condition: '' })),
  };
  return base;
}

function synthesize(snap) {
  if (snap.level === 'rich') {
    if ((snap.domains || []).length) return synthesizeRich(snap);
    if ((snap.aggregates || []).length) return synthesizeAggOnly(snap); // 仅 data-model（叙述段型）
    return null;
  }
  if (snap.level === 'fallback' && (snap.archTree || []).length) return synthesizeFallback(snap);
  return null; // none 级无架构可合成 → 空契约（不写盘）
}

// 项目名：注册表 note 优先，否则 root 目录名（与 buildRoots 的 title 同法）
function projectDisplayName(projectRoot) {
  const abs = path.resolve(projectRoot);
  const entry = registry.list().find((p) => path.resolve(p.root) === abs);
  return (entry && entry.note) || path.basename(abs);
}

// 裸仓（无可合成架构 + 项目工作区 INDEX 无模块）→ 按项目名合成最小单域卡（不落盘：
// /design 产出设计文档后，下次访问即走 synthesize 完整生成并落盘，自动升级）。
// 「INDEX 无模块」只看项目自身工作区板——engine/INDEX.md 是引擎自身模块，不代表项目已有内容。
// level=none 已含「无域清单且无域树」——business-arch.md 只有 #/## 浅标题（sources 非空但无可合成内容）
// 也应得兜底卡，故不再以 sources 非空拦截（生成器边界修订：纯空载荷会让功能视图直接白板）。
function synthesizeBare(projectRoot, snap) {
  if (snap.level !== 'none') return null;
  const projectMods = (snap.boards || [])
    .filter((b) => String(b.path || '').split(path.sep).join('/') !== 'engine/INDEX.md')
    .flatMap((b) => b.modules || []);
  if (projectMods.length) return null;
  const name = projectDisplayName(projectRoot);
  return {
    domains: {
      [name]: { name, layer: '业务域', related: '', fishbone: {
        spine: [{ code: 'P1', name, desc: '尚无设计文档——运行 /design 产出领域模型后自动升级为完整功能视图' }],
        upperRibs: [], lowerRibs: [],
      } },
    },
    domainDetails: {},
  };
}

// 老契约约定位置：项目仓 profiles/<name>/doc-center.json
function profileDocCenterPath(projectRoot, profileName) {
  return path.join(projectRoot, 'profiles', profileName, 'doc-center.json');
}

// 读取/合成项目 module-docs：已有文件原样使用（项目数据优先）；缺失时合成并写回项目仓（失败内存兜底）
// 载荷构造与原子写：moduleDocsFor（缺失补生成）与 regenerate（engine-cli doccenter 再生成）共用同一实现
function buildGeneratedPayload(generated) {
  return {
    _generated: {
      version: GENERATOR_VERSION, // 落盘产物契约版本；moduleDocsFor 对 version < GENERATOR_VERSION 的旧产物自动重合成升级
      note: '本文件由 engine-gui 文档中心根据项目架构自动生成，可手工编辑（编辑后原样生效）；删除本文件后下次访问将按最新架构重新生成。',
      generatedAt: new Date().toISOString(),
      generator: 'engine-gui doc-center 生成器（/dc/api/domains · /api/projects/:id/funcview）',
    },
    'names-map': {},
    'module-docs': generated,
  };
}
function atomicWriteJson(file, payload) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const tmp = file + '.tmp';
  fs.writeFileSync(tmp, JSON.stringify(payload, null, 2) + '\n');
  try {
    fs.renameSync(tmp, file);
  } catch (e) {
    try { fs.unlinkSync(tmp); } catch { /* 残留 tmp 忽略 */ }
    throw e;
  }
}

// 生成器契约版本：v4 = 跳过 ~~退役/移除~~ 的域与对象 + 括号标层解析 + layer/related passthrough（v2 时代 layer 恒「业务域」单层；v3 时代未过滤退役域）。
// 落盘文件 _generated.version < GENERATOR_VERSION → 视为旧产物自动重合成升级（手编文件无 _generated 不受影响）。
// 生成器逻辑变更时 bump 此常量一处即可（升级路径全部收敛在 moduleDocsFor）。
const GENERATOR_VERSION = 4;

function moduleDocsFor(projectRoot, profileName) {
  const file = profileDocCenterPath(projectRoot, profileName);
  try {
    const pd = JSON.parse(fs.readFileSync(file, 'utf8'));
    const gen = pd._generated;
    // 机器生成产物版本落后（_generated.version < GENERATOR_VERSION，缺括号标层等新能力）→
    // 跳过逐字、走重合成升级（写回带新 version）；手工文件（无 _generated）或版本足够新 → 逐字优先
    if (!gen || (gen.version || 0) >= GENERATOR_VERSION) return pd['module-docs'] || EMPTY_MODULE_DOCS;
  } catch (e) {
    // 文件存在但损坏（手编 JSON 语法错）：按「手工编辑」纪律不覆盖重写，内存兜底返回空契约——
    // 若落到合成路径会把用户的半成品文件静默改写掉（与 regenerate 的 hand-edited 保护相悖）
    let isFile = false;
    try { isFile = fs.statSync(file).isFile(); } catch { isFile = false; }
    if (isFile) return EMPTY_MODULE_DOCS;
    /* 无文件 → 合成 */
  }
  const snap = domains.snapshot(projectRoot);
  const generated = synthesize(snap);
  if (!generated) return synthesizeBare(projectRoot, snap) || EMPTY_MODULE_DOCS; // 裸仓单域卡（不落盘）
  try { atomicWriteJson(file, buildGeneratedPayload(generated)); } catch { /* 写入失败 → 内存兜底（本次请求仍返回合成数据） */ }
  return generated;
}

// 再生成（engine-cli doccenter）：按当前设计文档快照重写 profiles/<激活>/doc-center.json，
// 供 /design、/pipeline 在领域划分/领域模型变更后同步领域视图数据源。
// 覆盖纪律：文件带 _generated 标记（机器生成）或损坏/缺失 → 直接重写；无标记（手工编辑）→ 默认跳过，--force 才覆盖。
// 裸仓不落盘（与 moduleDocsFor 同纪律）：无可合成架构 → not-synthesizable，不写文件。
function regenerate(projectRoot, opts = {}) {
  const root = core.validateRoot(projectRoot);
  const act = core.readActivation(root);
  if (!act.settingsActive) return { status: 'no-active', profile: null, root };
  const file = profileDocCenterPath(root, act.settingsActive);
  let existing = null;
  try { existing = JSON.parse(fs.readFileSync(file, 'utf8')); } catch { existing = null; }
  if (existing && !opts.force && existing._generated === undefined) {
    return { status: 'hand-edited', profile: act.settingsActive, root, file };
  }
  const snap = domains.snapshot(root);
  const generated = synthesize(snap);
  if (!generated) return { status: 'not-synthesizable', profile: act.settingsActive, root, file, level: snap.level };
  try {
    atomicWriteJson(file, buildGeneratedPayload(generated));
  } catch (e) {
    return { status: 'write-failed', profile: act.settingsActive, root, file, error: e.message };
  }
  return { status: 'written', profile: act.settingsActive, root, file, level: snap.level, domains: Object.keys(generated.domains || {}).length };
}

// /dc/api/domains：老语义＝激活 profile 的 module-docs；多项目映射＝第一个激活了业务 profile 的注册项目
function domainsPayload() {
  const firstActive = buildRoots().find((r) => r.active && r.type === 'profile');
  if (!firstActive) return EMPTY_MODULE_DOCS; // 老语义：无 ACTIVE_PROFILE → defaults 空域数据
  return moduleDocsFor(firstActive.base, firstActive.profileName);
}

// GUI 工作台功能视图（GET /api/projects/:id/funcview）：按项目取老契约载荷——以该项目自身激活 profile 为准
//（/dc/api/domains 的「第一个激活项目」全局语义保持不动）；未激活 → 空契约（前端渲染空态引导）。
function funcviewFor(projectRoot) {
  let profile = null;
  try { profile = core.readActivation(projectRoot).settingsActive || null; } catch { /* 项目不可读按未激活 */ }
  if (!profile) return EMPTY_MODULE_DOCS;
  return moduleDocsFor(projectRoot, profile);
}

module.exports = {
  DC_DIR, bindCore, namesMap,
  rootsPayload, treeFor, fileContent, refsFor, projectRefs, domainsPayload, funcviewFor, moduleDocsFor, regenerate, synthesize, synthesizeBare,
};
