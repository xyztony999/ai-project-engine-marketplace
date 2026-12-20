'use strict';
const { t } = require('../../cli/lib/i18n');
// 文档域：文档树 / 单篇读取 / INDEX 状态板 / 全文搜索。
// 范围 = 树所列的 .md 文件（项目文档（根目录）一节 + 引擎手册 + 激活链 profiles）；
// 一切路径经 within() 包含校验；渲染在服务端完成（lib/md.js，XSS 安全）。

const fs = require('node:fs');
const path = require('node:path');
const yaml = require('../../cli/lib/yaml');
const md = require('./md');

// core 经 bindCore 注入（server 按 lib/engine.js 动态解析结果绑定，PUT settings 后热换）——
// docs 域不静态依赖引擎位置（engine-gui-redesign 01 §3）
let core = null;
function bindCore(coreModule) { core = coreModule; }

const MAX_FILES = 800;
const MAX_RENDER_BYTES = 512 * 1024;
// 仓根约定文档（D-OS-31）：固定次序、封闭名单；文档树第一节与搜索共用
const ROOT_DOC_NAMES = ['README.md', 'CLAUDE.md', 'CONTRIBUTING.md', 'RELEASING.md'];

// 收集某目录下的 .md 文件（相对路径，限深）
function collectMd(root, relDir, depth, acc) {
  if (acc.length >= MAX_FILES || depth > 6) return;
  let entries;
  try { entries = fs.readdirSync(withinDir(root, relDir), { withFileTypes: true }); } catch { return; }
  entries.sort((a, b) => a.name.localeCompare(b.name));
  for (const ent of entries) {
    if (ent.name === 'node_modules' || ent.name.startsWith('.')) continue;
    const childRel = relDir ? `${relDir}/${ent.name}` : ent.name;
    if (ent.isDirectory()) collectMd(root, childRel, depth + 1, acc);
    else if (ent.name.endsWith('.md')) acc.push(childRel);
  }
}

function withinDir(root, rel) {
  const abs = path.resolve(root, rel === '' ? '.' : rel);
  const back = path.relative(root, abs);
  if (back.startsWith('..') || path.isAbsolute(back)) throw new Error(t('srv.docs.pathEscapes', { n1: rel }));
  return abs;
}

function groupByDir(files) {
  // profiles/<name>/knowledge/** → knowledge 组；其余按一级目录归组
  const groups = new Map();
  for (const f of files) {
    const parts = f.split('/');
    let group;
    if (parts[0] === 'profiles' && parts.length >= 3) {
      group = `${parts[1]}/${parts.slice(2, -1).join('/') || '·'}`;
    } else if (parts.length === 1) {
      group = '·';
    } else {
      group = parts.slice(0, -1).join('/');
    }
    if (!groups.has(group)) groups.set(group, []);
    groups.get(group).push(f);
  }
  return groups;
}

function rootDocFiles(root) {
  const out = [];
  for (const f of ROOT_DOC_NAMES) {
    try {
      if (fs.statSync(withinDir(root, f)).isFile()) out.push(f);
    } catch { /* 不存在或非法路径 → 跳过 */ }
  }
  return out;
}

// 文档树：{sections: [{title, groups: [{name, files: [{path, title}]}]}]}
function docTree(rootArg) {
  const root = core.validateRoot(rootArg);
  const act = core.readActivation(root);
  const active = act.settingsActive;
  const stacks = act.settingsStacks;

  const tree = { active, sections: [] };

  // 第一节：项目文档（根目录）——仓根实存的约定文档，固定次序；一个都没有时不出空节
  const rootFiles = rootDocFiles(root);
  if (rootFiles.length) {
    tree.sections.push({ title: t('srv.docs.projectDocs'), files: rootFiles });
  }

  // 引擎手册（engine/）：只放 engine/ 目录下收集到的文件
  const engineFiles = [];
  collectMd(root, 'engine', 0, engineFiles);
  if (engineFiles.length) {
    tree.sections.push({ title: t('srv.docs.engineManual'), files: engineFiles });
  }

  const chainProfiles = [...stacks, active].filter(Boolean);
  for (const name of chainProfiles) {
    const files = [];
    collectMd(root, path.join('profiles', name).split(path.sep).join('/'), 0, files);
    if (files.length) {
      tree.sections.push({
        title: t('srv.docs.profileName', { n1: name, n2: name === active ? t('srv.docs.badgeBusinessActive') : t('srv.docs.badgeStackChained') }),
        files,
      });
    }
  }
  return tree;
}

// ---- 文档编辑（engine-gui-improvements 01 §4 / 02 §3.4）：三闸 = 白名单目录 + 扩展名 + 体积 ----
const EDIT_PREFIXES = ['workspace/', 'knowledge/', 'profiles/', 'engine/design/'];
const EDIT_EXACT = new Set(['CLAUDE.md']);
const EDIT_EXTS = new Set(['.md', '.yaml']);
const EDIT_MAX_BYTES = 512 * 1024;

// 可编辑性判定（不抛错）：{editable, code, note}
function editableInfo(normRel) {
  const allowed = EDIT_EXACT.has(normRel) || EDIT_PREFIXES.some((p) => normRel.startsWith(p));
  if (!allowed) return { editable: false, code: 'E-DOC-1', note: t('srv.docs.pathNotWhitelisted') };
  if (!EDIT_EXTS.has(path.extname(normRel))) return { editable: false, code: 'E-DOC-3', note: t('srv.docs.mdYamlOnly') };
  return { editable: true, code: null, note: null };
}

function readDoc(rootArg, relPath, opts) {
  const root = core.validateRoot(rootArg);
  if (typeof relPath !== 'string' || !relPath.endsWith('.md')) {
    throw new Error(t('srv.docs.mdOnly'));
  }
  const abs = withinDir(root, relPath);
  const st = fs.statSync(abs); // withinDir 已保证包含
  if (!st.isFile()) throw new Error(t('srv.docs.notAFile'));
  if (st.size > MAX_RENDER_BYTES) throw new Error(t('srv.docs.tooLarge', { n1: st.size, n2: MAX_RENDER_BYTES }));
  const raw = fs.readFileSync(abs, 'utf8').replace(/^\uFEFF/, '');
  const title = path.basename(relPath, '.md');
  const norm = relPath.split(path.sep).join('/');
  const editable = editableInfo(norm).editable;
  if (opts && opts.raw) return { path: norm, title, raw, editable }; // 编辑态取原文（FR-D）
  return { path: norm, title, html: md.render(raw), editable };
}

// 写侧（PUT /api/projects/:id/doc）：三闸在 server 层再走一遍（含体积），原子写
function writeDoc(rootArg, relPath, content) {
  const root = core.validateRoot(rootArg);
  if (typeof relPath !== 'string' || typeof content !== 'string') {
    const e = new Error(t('srv.docs.pathContentRequired')); e.code = 'E-DOC-3'; throw e;
  }
  const norm = relPath.split(path.sep).join('/');
  const gate = editableInfo(norm);
  if (!gate.editable) {
    const e = new Error(`${gate.note}（${gate.code}）`); e.code = gate.code; throw e;
  }
  const bytes = Buffer.byteLength(content, 'utf8');
  if (bytes > EDIT_MAX_BYTES) {
    const e = new Error(t('srv.docs.contentTooLarge', { n1: bytes, n2: EDIT_MAX_BYTES })); e.code = 'E-DOC-2'; throw e;
  }
  const abs = withinDir(root, norm); // 包含校验（.. / 绝对路径逃逸在此拦截）
  fs.mkdirSync(path.dirname(abs), { recursive: true });
  const tmp = abs + '.tmp';
  fs.writeFileSync(tmp, content);
  fs.renameSync(tmp, abs);
  return { path: norm, bytes };
}

// INDEX 状态板：解析 engine/INDEX.md 与激活 profile 的 workspace/INDEX.md frontmatter
function indexBoard(rootArg) {
  const root = core.validateRoot(rootArg);
  const act = core.readActivation(root);
  const boards = [];
  const parseIndex = (title, rel) => {
    let text;
    try { text = fs.readFileSync(withinDir(root, rel), 'utf8'); } catch { return null; }
    const normalized = text.replace(/^\uFEFF/, '');
    let body = null;
    const withClose = normalized.match(/^---\r?\n([\s\S]*?)\r?\n---\s*$/);
    if (withClose) body = withClose[1];
    else if (/^---\r?\n/.test(normalized)) body = normalized.replace(/^---\r?\n/, '');
    if (body === null) return null;
    try {
      const data = yaml.parse(body);
      if (!data || !Array.isArray(data.modules)) return null;
      return { title, path: rel, pipeline: Array.isArray(data.pipeline) ? data.pipeline : [], reference: Array.isArray(data.reference) ? data.reference : [], modules: data.modules };
    } catch { return null; }
  };
  const engineBoard = parseIndex('engine/INDEX.md', path.join('engine', 'INDEX.md'));
  if (engineBoard) boards.push(engineBoard);
  if (act.settingsActive) {
    const manifests = core.readManifests(root);
    const m = manifests.get(act.settingsActive);
    const idxRel = m && m.ok && m.manifest.workspace ? m.manifest.workspace.index : null;
    if (idxRel) {
      const b = parseIndex(t('srv.docs.workspaceIndex', { n1: act.settingsActive }), path.join('profiles', act.settingsActive, idxRel).split(path.sep).join('/'));
      if (b) boards.push(b);
    }
  }
  return { active: act.settingsActive, boards };
}

function searchDocs(rootArg, query) {
  const root = core.validateRoot(rootArg);
  const q = String(query || '').trim().toLowerCase();
  if (q.length < 2) throw new Error(t('srv.docs.searchTooShort'));
  const files = rootDocFiles(root);
  collectMd(root, 'engine', 0, files);
  collectMd(root, 'profiles', 0, files);
  const hits = [];
  for (const f of files) {
    let text;
    try { text = fs.readFileSync(withinDir(root, f), 'utf8'); } catch { continue; }
    const lines = text.split(/\r?\n/);
    for (let n = 0; n < lines.length; n++) {
      const lower = lines[n].toLowerCase();
      if (lower.includes(q)) {
        hits.push({ path: f, line: n + 1, snippet: lines[n].trim().slice(0, 160) });
        if (hits.length >= 100) return { query: q, hits, truncated: true };
        break; // 每文件取首个命中即可定位，避免刷屏
      }
    }
  }
  return { query: q, hits, truncated: false };
}

module.exports = { bindCore, docTree, readDoc, writeDoc, editableInfo, indexBoard, searchDocs };
