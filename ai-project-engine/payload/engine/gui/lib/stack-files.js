'use strict';
// stack-files.js — 栈文件读写/渲染/闸门（D-SM-11.5）：只接受逻辑路径 profiles/<name>/<rel>（也接受 <rel>）。
// 支持面与旧 /api/stacks/:name 的 files 一致：仅 .md / .yaml / .json（不收 .yml/.txt）；
// .md 返回 raw + html（XSS 安全同 docs）；.yaml/.json 只读原文；仅本地自建栈（source==='local'）的 .md 可编辑。

const fs = require('node:fs');
const path = require('node:path');
const { t } = require('../../cli/lib/i18n');
const md = require('./md');

const MAX_BYTES = 512 * 1024;
const SUPPORTED_EXTS = new Set(['.md', '.yaml', '.json']);
const EDIT_EXTS = new Set(['.md']);

function fileErr(statusCode, code, message) {
  return Object.assign(new Error(message), { statusCode, code });
}

function normalizeRel(name, input) {
  if (typeof input !== 'string' || !input.trim()) {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.pathRequired'));
  }
  const raw = input.trim().replace(/\\/g, '/');
  if (raw.includes('\0') || raw.startsWith('/') || /^[A-Za-z]:/.test(raw)) {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.pathEscapes', { n1: input }));
  }
  const segs = raw.split('/');
  for (const s of segs) {
    if (!s || s === '.' || s === '..') {
      throw fileErr(400, 'E-STK-4', t('srv.stacks.pathEscapes', { n1: input }));
    }
  }
  let relSegs;
  if (segs[0] === 'profiles') {
    if (segs.length < 3 || segs[1] !== name) {
      throw fileErr(400, 'E-STK-4', t('srv.stacks.pathEscapes', { n1: input }));
    }
    relSegs = segs.slice(2);
  } else {
    relSegs = segs;
  }
  if (!relSegs.length || relSegs.some((s) => s.startsWith('.'))) {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.pathEscapes', { n1: input }));
  }
  const rel = relSegs.join('/');
  return { rel, logical: `profiles/${name}/${rel}` };
}

function extOf(rel) {
  return path.extname(rel).toLowerCase();
}

function resolveInside(dir, rel) {
  const base = path.resolve(dir);
  const abs = path.resolve(base, rel);
  const back = path.relative(base, abs);
  if (!back || back.startsWith('..') || path.isAbsolute(back)) {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.pathEscapes', { n1: rel }));
  }
  return abs;
}

// dir: 栈绝对目录；name: 栈名；source: official|community|local|legacy
function readStackFile(info, input, opts) {
  const { rel, logical } = normalizeRel(info.name, input);
  const ext = extOf(rel);
  if (!SUPPORTED_EXTS.has(ext)) {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.fileUnsupported'));
  }
  const abs = resolveInside(info.dir, rel);
  let st = null;
  try { st = fs.statSync(abs); } catch { st = null; }
  if (!st) throw fileErr(404, 'E-STK-4', t('srv.stacks.fileNotFound', { n1: logical }));
  if (!st.isFile()) throw fileErr(400, 'E-STK-4', t('srv.docs.notAFile'));
  if (st.size > MAX_BYTES) throw fileErr(400, 'E-DOC-2', t('srv.docs.tooLarge', { n1: st.size, n2: MAX_BYTES }));
  const raw = fs.readFileSync(abs, 'utf8').replace(/^\uFEFF/, '');
  if (ext === '.md') {
    return {
      path: logical,
      title: path.basename(rel, '.md'),
      raw,
      html: md.render(raw),
      editable: info.source === 'local',
      kind: 'markdown',
    };
  }
  return {
    path: logical,
    title: path.basename(rel),
    raw,
    editable: false,
    kind: 'raw',
  };
}

function writeStackFile(info, input, content) {
  const { rel, logical } = normalizeRel(info.name, input);
  if (info.source !== 'local') {
    throw fileErr(403, 'E-STK-4', t('srv.stacks.readOnly'));
  }
  const ext = extOf(rel);
  if (!EDIT_EXTS.has(ext)) {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.fileEditUnsupported'));
  }
  if (typeof content !== 'string') {
    throw fileErr(400, 'E-STK-4', t('srv.stacks.fileEditUnsupported'));
  }
  const bytes = Buffer.byteLength(content, 'utf8');
  if (bytes > MAX_BYTES) {
    throw fileErr(400, 'E-DOC-2', t('srv.docs.contentTooLarge', { n1: bytes, n2: MAX_BYTES }));
  }
  const abs = resolveInside(info.dir, rel);
  let existing = null;
  try { existing = fs.statSync(abs); } catch { existing = null; }
  if (existing && !existing.isFile()) throw fileErr(400, 'E-STK-4', t('srv.docs.notAFile'));
  fs.mkdirSync(path.dirname(abs), { recursive: true });
  const tmp = `${abs}.tmp-${process.pid}`;
  try {
    fs.writeFileSync(tmp, content);
    fs.renameSync(tmp, abs);
  } catch (e) {
    try { fs.unlinkSync(tmp); } catch { /* ignore */ }
    throw e;
  }
  return { path: logical, bytes };
}

module.exports = { MAX_BYTES, SUPPORTED_EXTS, normalizeRel, readStackFile, writeStackFile };
