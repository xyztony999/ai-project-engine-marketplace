'use strict';
// stack-store.js — 本地用户栈库（D-SM-7/D-SM-8.4）：路径、installed.json、锁、暂存换入与崩溃恢复。
// 布局：<library>/installed.json、<library>/<name>/profile.yaml、.tmp/、.staging/、.lock。
// 锁内不变量：取锁成功后的第一件事是恢复（recoverLibrary），恢复完成前不做任何新写入/清理。
// installed.json 损坏/不可写：读降级为目录扫描（source:'local'），写操作抛 E-STK-8。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const yaml = require('./yaml');
const { t } = require('./i18n');

const STACK_NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;
const MAX_FILE_BYTES = 2 * 1024 * 1024;
const MAX_STACK_FILES = 200;
const MAX_STACK_BYTES = 5 * 1024 * 1024;
const EXT_RE = /\.(md|yaml|json)$/;
const LOCK_STALE_MS = 10 * 60 * 1000;
const CLEANUP_AGE_MS = 60 * 60 * 1000;

function mkErr(code, message, extra) {
  return Object.assign(new Error(message), { code }, extra || {});
}

// ---------- 路径 ----------

function libraryRoot() {
  const envDir = process.env.APE_STACKS_DIR;
  if (envDir !== undefined && envDir !== null && String(envDir) !== '') {
    if (!path.isAbsolute(envDir)) {
      throw mkErr('E-STK-9', t('cli.stack.invalidLibraryDir', { n1: envDir }));
    }
    return path.resolve(envDir);
  }
  return path.join(os.homedir(), '.ai-project-engine', 'stacks');
}

function ensureLibraryDir(root) {
  try {
    fs.mkdirSync(root, { recursive: true });
  } catch (e) {
    throw mkErr('E-STK-9', t('cli.stack.libraryUnavailable', { n1: root }));
  }
  return root;
}

function installedPath(root) {
  return path.join(root, 'installed.json');
}

function lockPath(root) {
  return path.join(root, '.lock');
}

// ---------- 文件指纹 ----------

function sha256(buf) {
  return crypto.createHash('sha256').update(buf).digest('hex');
}

function cmpPath(a, b) {
  return a.path < b.path ? -1 : a.path > b.path ? 1 : 0;
}

// 栈目录下全部常规文件（相对路径正斜杠 + size + sha256），按 path 升序
function computeFiles(dir) {
  const files = [];
  const walk = (absDir, relDir) => {
    let entries;
    try { entries = fs.readdirSync(absDir, { withFileTypes: true }); } catch { return; }
    for (const ent of entries) {
      const rel = relDir ? `${relDir}/${ent.name}` : ent.name;
      const abs = path.join(absDir, ent.name);
      if (ent.isDirectory()) { walk(abs, rel); continue; }
      if (!ent.isFile()) continue; // 符号链接等不纳入文件指纹
      const buf = fs.readFileSync(abs);
      files.push({ path: rel, size: buf.length, sha256: sha256(buf) });
    }
  };
  walk(dir, '');
  files.sort(cmpPath);
  return files;
}

function normalizeFiles(files) {
  return (Array.isArray(files) ? files : [])
    .map((f) => ({ path: String(f && f.path), size: Number(f && f.size), sha256: String(f && f.sha256) }))
    .sort(cmpPath);
}

function filesEqual(a, b) {
  const fa = normalizeFiles(a);
  const fb = normalizeFiles(b);
  if (fa.length !== fb.length) return false;
  for (let i = 0; i < fa.length; i++) {
    if (fa[i].path !== fb[i].path || fa[i].size !== fb[i].size || fa[i].sha256 !== fb[i].sha256) return false;
  }
  return true;
}

function dirMatchesFiles(dir, files) {
  let st = null;
  try { st = fs.statSync(dir); } catch { return false; }
  if (!st.isDirectory()) return false;
  let onDisk;
  try { onDisk = computeFiles(dir); } catch { return false; }
  return filesEqual(onDisk, files);
}

// ---------- 路径安全（下载/索引校验与下载落盘共用） ----------

function isSafeStackRel(rel) {
  if (typeof rel !== 'string' || !rel) return false;
  if (rel.includes('\\')) return false;
  if (!/^[A-Za-z0-9._/-]+$/.test(rel)) return false;
  if (rel.startsWith('/') || rel.endsWith('/')) return false;
  const segs = rel.split('/');
  if (segs.length > 8) return false;
  for (const s of segs) {
    if (!s || s === '.' || s === '..' || s.startsWith('.')) return false;
  }
  return EXT_RE.test(rel);
}

// 返回错误文本（null = 合法）。index 条目文件清单与下载清单共用同一规则。
function validateStackFiles(files) {
  if (!Array.isArray(files) || files.length === 0) return 'files must be a non-empty array';
  if (files.length > MAX_STACK_FILES) return `too many files (${files.length} > ${MAX_STACK_FILES})`;
  const seen = new Set();
  let total = 0;
  for (const f of files) {
    if (!f || typeof f !== 'object') return 'file entry must be an object';
    if (!isSafeStackRel(f.path)) return `unsafe file path: ${String(f && f.path)}`;
    if (seen.has(f.path)) return `duplicate file path: ${f.path}`;
    seen.add(f.path);
    if (!Number.isInteger(f.size) || f.size < 0) return `bad file size: ${f.path}`;
    if (f.size > MAX_FILE_BYTES) return `file too large: ${f.path} (${f.size} > ${MAX_FILE_BYTES})`;
    total += f.size;
    if (typeof f.sha256 !== 'string' || !/^[0-9a-f]{64}$/.test(f.sha256)) return `bad sha256: ${f.path}`;
  }
  if (total > MAX_STACK_BYTES) return `stack too large (${total} > ${MAX_STACK_BYTES})`;
  return null;
}

// ---------- installed.json ----------

function validateInstalledShape(data) {
  if (!data || typeof data !== 'object' || Array.isArray(data)) return 'not an object';
  if (data.schemaVersion !== 1) return 'schemaVersion';
  if (!data.stacks || typeof data.stacks !== 'object' || Array.isArray(data.stacks)) return 'stacks';
  for (const name of Object.keys(data.stacks)) {
    if (!STACK_NAME_RE.test(name)) return `stacks bad name: ${name}`;
  }
  return null;
}

function readInstalledRaw(root) {
  const file = installedPath(root);
  let text;
  try { text = fs.readFileSync(file, 'utf8'); } catch (e) {
    if (e.code === 'ENOENT') return { exists: false, ok: true, data: { schemaVersion: 1, stacks: {} }, error: null };
    return { exists: true, ok: false, data: null, error: e.message };
  }
  try {
    const parsed = JSON.parse(text);
    const bad = validateInstalledShape(parsed);
    if (bad) return { exists: true, ok: false, data: null, error: `invalid installed.json (${bad})` };
    return { exists: true, ok: true, data: { schemaVersion: 1, stacks: parsed.stacks }, error: null };
  } catch (e) {
    return { exists: true, ok: false, data: null, error: e.message };
  }
}

// 读容错：损坏时降级为空元数据（目录扫描按 local 列出），并带 metaError
function readInstalledTolerant(root) {
  const r = readInstalledRaw(root);
  if (!r.ok) return { exists: r.exists, ok: false, data: { schemaVersion: 1, stacks: {} }, metaError: r.error };
  return { exists: r.exists, ok: true, data: r.data, metaError: null };
}

function readInstalledStrict(root) {
  const r = readInstalledRaw(root);
  if (!r.ok) throw mkErr('E-STK-8', t('cli.stack.metaCorrupt', { n1: installedPath(root) }));
  return r.data;
}

function writeInstalledRaw(root, data) {
  const file = installedPath(root);
  const out = { schemaVersion: 1, stacks: (data && data.stacks) || {} };
  const tmp = `${file}.tmp-${process.pid}`;
  try {
    fs.mkdirSync(root, { recursive: true });
    fs.writeFileSync(tmp, JSON.stringify(out, null, 2) + '\n');
    fs.renameSync(tmp, file);
  } catch (e) {
    try { fs.unlinkSync(tmp); } catch { /* 已不存在 */ }
    throw mkErr('E-STK-8', t('cli.stack.metaCorrupt', { n1: file }));
  }
  return out;
}

// ---------- 扫描本地库 ----------

// 返回 { root, entries, metaError, installed }；entries 已按 name 排序，含 source/version/installedAt/location
function scanLibrary(rootArg) {
  const root = rootArg || libraryRoot();
  const inst = readInstalledTolerant(root);
  const entries = [];
  let dirents = [];
  try { dirents = fs.readdirSync(root, { withFileTypes: true }); } catch { dirents = []; }
  for (const ent of dirents) {
    if (!ent.isDirectory() || ent.name.startsWith('.')) continue;
    const dir = path.join(root, ent.name);
    const manifestFile = path.join(dir, 'profile.yaml');
    let hasManifest = false;
    try { hasManifest = fs.statSync(manifestFile).isFile(); } catch { hasManifest = false; }
    if (!hasManifest) continue;
    let ok = true;
    let manifest = null;
    let error = null;
    try {
      manifest = yaml.parse(fs.readFileSync(manifestFile, 'utf8'));
    } catch (e) {
      ok = false;
      error = e.message;
    }
    const meta = inst.data.stacks[ent.name] || null;
    const source = meta && ['official', 'community', 'local'].includes(meta.source) ? meta.source : 'local';
    const manifestVersion = ok && manifest && manifest.profile ? manifest.profile.version || null : null;
    entries.push({
      name: ent.name,
      dir,
      ok,
      manifest,
      error,
      meta,
      source,
      version: (meta && meta.version) || manifestVersion || null,
      installedAt: meta && meta.installedAt ? meta.installedAt : null,
      location: 'library',
    });
  }
  entries.sort((a, b) => (a.name < b.name ? -1 : a.name > b.name ? 1 : 0));
  return { root, entries, metaError: inst.metaError, installed: inst.data };
}

// ---------- 互斥锁 ----------

function acquireLock(rootArg) {
  const root = rootArg || libraryRoot();
  ensureLibraryDir(root);
  const file = lockPath(root);
  const tryOnce = () => {
    let fd = null;
    try {
      fd = fs.openSync(file, 'wx');
      fs.writeFileSync(fd, JSON.stringify({ pid: process.pid, ts: new Date().toISOString() }));
      fs.closeSync(fd);
      return true;
    } catch (e) {
      if (fd !== null) { try { fs.closeSync(fd); } catch { /* ignore */ } }
      if (e.code === 'EEXIST') return false;
      throw mkErr('E-STK-9', t('cli.stack.libraryUnavailable', { n1: root }));
    }
  };
  const handle = () => {
    let released = false;
    return {
      root,
      path: file,
      release() {
        if (released) return;
        released = true;
        try { fs.unlinkSync(file); } catch { /* 已被破锁/清理 */ }
      },
    };
  };
  if (tryOnce()) return handle();
  let stale = false;
  try {
    let ts = null;
    try { ts = Date.parse(JSON.parse(fs.readFileSync(file, 'utf8')).ts); } catch { /* 旧/坏锁按 mtime */ }
    let mtime = Date.now();
    try { mtime = fs.statSync(file).mtimeMs; } catch { /* ignore */ }
    const age = Date.now() - (Number.isFinite(ts) ? ts : mtime);
    if (age > LOCK_STALE_MS) stale = true;
  } catch { /* 文件刚被释放 */ }
  if (stale) {
    try { fs.unlinkSync(file); } catch { /* ignore */ }
    if (tryOnce()) return handle();
  }
  throw mkErr('E-STK-9', t('cli.stack.busy', { n1: file }));
}

// ---------- 暂存命名 / 恢复 ----------

function pad(n, w) { return String(n).padStart(w, '0'); }

function stampOf(ms) {
  const d = new Date(ms);
  return `${d.getUTCFullYear()}${pad(d.getUTCMonth() + 1, 2)}${pad(d.getUTCDate(), 2)}T${pad(d.getUTCHours(), 2)}${pad(d.getUTCMinutes(), 2)}${pad(d.getUTCSeconds(), 2)}${pad(d.getUTCMilliseconds(), 3)}Z`;
}

function uniqueOldName(staging, name) {
  let ms = Date.now();
  for (let i = 0; i < 2000; i++, ms++) {
    const nm = `old-${name}-${stampOf(ms)}`;
    if (!fs.existsSync(path.join(staging, nm))) return nm;
  }
  throw new Error(`cannot allocate backup directory name for ${name}`);
}

function escapeRe(s) {
  return String(s).replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

function findOldBackup(staging, name, oldDir) {
  if (!STACK_NAME_RE.test(name)) return null;
  const re = new RegExp(`^old-${escapeRe(name)}-\\d{8}T\\d{9}Z$`);
  if (typeof oldDir === 'string' && re.test(oldDir)) {
    const p = path.join(staging, oldDir);
    try { if (fs.statSync(p).isDirectory()) return oldDir; } catch { /* 回退扫描 */ }
  }
  let names = [];
  try {
    names = fs.readdirSync(staging, { withFileTypes: true })
      .filter((e) => e.isDirectory() && re.test(e.name))
      .map((e) => e.name);
  } catch { names = []; }
  if (!names.length) return null;
  names.sort();
  return names[names.length - 1];
}

// 孤儿备份目录名 → 合法栈名；不匹配命名形态或栈名白名单一律忽略
function oldBackupOwner(dirName) {
  const m = /^old-(.+)-\d{8}T\d{9}Z$/.exec(dirName);
  if (!m || !STACK_NAME_RE.test(m[1])) return null;
  return m[1];
}

function committed(marker, entry) {
  if (!entry || !marker || !marker.new) return false;
  const e = marker.new;
  return entry.source === e.source
    && (entry.repo === undefined ? null : entry.repo) === (e.repo === undefined ? null : e.repo)
    && entry.version === e.version
    && filesEqual(entry.files, e.files);
}

function atomicWriteJson(file, obj) {
  const tmp = `${file}.tmp-${process.pid}`;
  try {
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(tmp, JSON.stringify(obj, null, 2) + '\n');
    fs.renameSync(tmp, file);
  } catch (e) {
    try { fs.unlinkSync(tmp); } catch { /* ignore */ }
    throw e;
  }
}

// 取锁后、任何新写入/清理之前的恢复入口（幂等）。
// 返回 { actions, warnings, cleaned }；installed.json 损坏时：仅做不依赖元数据的安全动作后抛 E-STK-8。
function recoverLibrary(rootArg) {
  const root = rootArg || libraryRoot();
  const result = { actions: [], warnings: [], cleaned: [] };
  const staging = path.join(root, '.staging');
  const tmpRoot = path.join(root, '.tmp');
  const instRaw = readInstalledRaw(root);
  const metaCorrupt = !instRaw.ok;
  const installed = instRaw.ok ? instRaw.data : null;
  const log = (action, name, detail) => result.actions.push({ action, name, ...(detail ? { detail } : {}) });
  const warn = (name, message) => result.warnings.push({ name, message });

  let markerNames = [];
  try {
    markerNames = fs.readdirSync(staging, { withFileTypes: true })
      .filter((e) => e.isFile() && /^new-.+\.json$/.test(e.name))
      .map((e) => e.name.slice(4, -5));
  } catch { markerNames = []; }
  markerNames.sort();

  for (const name of markerNames) {
    if (!STACK_NAME_RE.test(name)) {
      warn(name, `ignored marker with invalid stack name: new-${name}.json`);
      continue;
    }
    const markerFile = path.join(staging, `new-${name}.json`);
    let marker = null;
    try {
      marker = JSON.parse(fs.readFileSync(markerFile, 'utf8'));
    } catch (e) {
      warn(name, `corrupt marker ${markerFile}: ${e.message}`);
      continue;
    }
    if (!marker || marker.name !== name || !marker.new || !Array.isArray(marker.new.files)) {
      warn(name, `invalid marker ${markerFile}`);
      continue;
    }
    const T = path.join(root, name);
    const tExists = fs.existsSync(T);
    const O = findOldBackup(staging, name, marker.oldDir);
    const removeMarker = () => {
      try { fs.unlinkSync(markerFile); log('remove-marker', name); return true; } catch (e) { warn(name, `remove marker failed: ${e.message}`); return false; }
    };

    if (metaCorrupt) {
      // 只做不依赖 installed.json 的安全动作：T 缺失 + O 存在 → 还原并删标记；其余标记保持原样
      if (!tExists && O) {
        try {
          fs.renameSync(path.join(staging, O), T);
          log('restore-old', name, O);
          removeMarker();
        } catch (e) { warn(name, `restore old failed: ${e.message}`); }
      }
      continue;
    }

    if (!tExists) {
      if (O) {
        try {
          fs.renameSync(path.join(staging, O), T);
          log('restore-old', name, O);
          removeMarker();
        } catch (e) { warn(name, `restore old failed: ${e.message}`); }
      } else if (marker.hadOld === false) {
        removeMarker();
      } else {
        removeMarker();
        warn(name, 'marker says hadOld=true but no backup directory exists');
      }
      continue;
    }

    // T 存在
    const entry = installed.stacks[name] || null;
    const isCommitted = committed(marker, entry);
    const matches = dirMatchesFiles(T, marker.new.files);
    if (isCommitted) {
      if (matches) {
        if (O) {
          try { fs.rmSync(path.join(staging, O), { recursive: true, force: true }); log('remove-backup', name, O); }
          catch (e) { warn(name, `remove backup failed: ${e.message}`); }
        }
        removeMarker();
      } else {
        removeMarker();
        warn(name, 'committed marker but target does not match new files; backup kept');
      }
      continue;
    }
    if (O) {
      try {
        fs.rmSync(T, { recursive: true, force: true });
        log('remove-new-target', name);
        fs.renameSync(path.join(staging, O), T);
        log('restore-old', name, O);
        removeMarker();
      } catch (e) { warn(name, `rollback failed: ${e.message}`); }
      continue;
    }
    // 未提交且无备份：绝不删目标
    if (matches) {
      try {
        const next = { schemaVersion: 1, stacks: { ...installed.stacks, [name]: marker.new } };
        writeInstalledRaw(root, next);
        installed.stacks = next.stacks;
        log('commit-metadata', name, marker.new.version || null);
        removeMarker();
      } catch (e) { warn(name, `commit metadata failed: ${e.message}`); }
    } else {
      removeMarker();
      warn(name, 'uncommitted marker without backup and target does not match; target kept');
    }
  }

  // 无标记的孤儿备份
  if (!metaCorrupt) {
    const markerSet = new Set(markerNames);
    const orphan = new Map();
    let stagingEntries = [];
    try { stagingEntries = fs.readdirSync(staging, { withFileTypes: true }); } catch { stagingEntries = []; }
    for (const ent of stagingEntries) {
      if (!ent.isDirectory()) continue;
      const name = oldBackupOwner(ent.name);
      if (!name) continue;
      if (markerSet.has(name)) continue;
      if (!orphan.has(name)) orphan.set(name, []);
      orphan.get(name).push(ent.name);
    }
    for (const [name, backups] of orphan) {
      backups.sort();
      const T = path.join(root, name);
      if (fs.existsSync(T)) continue; // 目标在：不删/不动 T，备份留给 >1h 清理
      const O = backups[backups.length - 1];
      try {
        fs.renameSync(path.join(staging, O), T);
        log('restore-old', name, O);
      } catch (e) { warn(name, `restore orphan backup failed: ${e.message}`); }
    }
  } else {
    // 元数据损坏：仍可做「无标记 + 目标缺失 + 备份存在」的纯文件安全还原
    const markerSet = new Set(markerNames);
    const orphan = new Map();
    let stagingEntries = [];
    try { stagingEntries = fs.readdirSync(staging, { withFileTypes: true }); } catch { stagingEntries = []; }
    for (const ent of stagingEntries) {
      if (!ent.isDirectory()) continue;
      const name = oldBackupOwner(ent.name);
      if (!name) continue;
      if (markerSet.has(name)) continue;
      if (!orphan.has(name)) orphan.set(name, []);
      orphan.get(name).push(ent.name);
    }
    for (const [name, backups] of orphan) {
      backups.sort();
      const T = path.join(root, name);
      if (fs.existsSync(T)) continue;
      const O = backups[backups.length - 1];
      try {
        fs.renameSync(path.join(staging, O), T);
        log('restore-old', name, O);
      } catch (e) { warn(name, `restore orphan backup failed: ${e.message}`); }
    }
  }

  // 恢复全部完成之后才清理 >1h 残留
  const cutoff = Date.now() - CLEANUP_AGE_MS;
  const cleanIfOld = (abs, label) => {
    try {
      const st = fs.statSync(abs);
      if (st.mtimeMs < cutoff) {
        fs.rmSync(abs, { recursive: true, force: true });
        result.cleaned.push(label);
      }
    } catch { /* ignore */ }
  };
  try {
    for (const nm of fs.readdirSync(tmpRoot)) cleanIfOld(path.join(tmpRoot, nm), `.tmp/${nm}`);
  } catch { /* 无 .tmp */ }
  try {
    for (const ent of fs.readdirSync(staging, { withFileTypes: true })) {
      if (ent.name.endsWith('.json')) continue; // 未处理的标记不在此清理
      if (!(ent.name.startsWith('old-') || /^new-.+\.json\.tmp-/.test(ent.name))) continue;
      cleanIfOld(path.join(staging, ent.name), `.staging/${ent.name}`);
    }
  } catch { /* 无 .staging */ }

  if (metaCorrupt) {
    const e = mkErr('E-STK-8', t('cli.stack.metaCorrupt', { n1: installedPath(root) }));
    e.recovery = result;
    throw e;
  }
  return result;
}

// 取锁 → 恢复 → 执行 fn(root, recovery) → 释放锁（支持同步与 Promise 返回值）
function withLibraryLock(fn, opts) {
  const root = (opts && opts.root) || libraryRoot();
  const lock = acquireLock(root);
  let recovery;
  try {
    recovery = recoverLibrary(root);
  } catch (e) {
    lock.release();
    throw e;
  }
  let result;
  try {
    result = fn(root, recovery);
  } catch (e) {
    lock.release();
    throw e;
  }
  if (result && typeof result.then === 'function') {
    return result.then(
      (v) => { lock.release(); return v; },
      (e) => { lock.release(); throw e; },
    );
  }
  lock.release();
  return result;
}

// ---------- 暂存换入（D-SM-8.4 固定顺序） ----------

// tmpDir 已完整落盘并校验；entry 是待写入 installed.json 的完整条目。
// hooks 仅用于测试注入显式失败（writeInstalled / rmSync / renameSync / unlinkSync / existsSync）。
function commitStaged({ root, name, tmpDir, entry, oldVersion, hooks }) {
  const h = hooks || {};
  if (typeof name !== 'string' || !STACK_NAME_RE.test(name)) {
    throw mkErr('E-STK-4', t('cli.stack.badNamePattern', { n1: name }));
  }
  const T = path.join(root, name);
  const staging = path.join(root, '.staging');
  const markerPath = path.join(staging, `new-${name}.json`);
  const warnings = [];
  const doRename = h.renameSync || fs.renameSync.bind(fs);
  const doUnlink = h.unlinkSync || fs.unlinkSync.bind(fs);
  const doRm = h.rmSync || fs.rmSync.bind(fs);
  const doExists = h.existsSync || fs.existsSync.bind(fs);
  let oldDirRel = null;
  let hadOld = false;

  // step 1~4：备份旧目标 → 写标记 → 换入新目标；任一步失败回退
  try {
    fs.mkdirSync(staging, { recursive: true });
    hadOld = doExists(T);
    if (hadOld) {
      oldDirRel = uniqueOldName(staging, name);
      doRename(T, path.join(staging, oldDirRel));
    }
    const marker = {
      schemaVersion: 1,
      name,
      hadOld,
      oldDir: oldDirRel,
      new: entry,
      oldVersion: oldVersion === undefined ? null : oldVersion,
      pid: process.pid,
      ts: new Date().toISOString(),
    };
    atomicWriteJson(markerPath, marker);
    doRename(tmpDir, T);
  } catch (e) {
    try { if (doExists(markerPath)) doUnlink(markerPath); } catch { /* ignore */ }
    if (hadOld && oldDirRel) {
      try { doRename(path.join(staging, oldDirRel), T); } catch { /* ignore */ }
    }
    try { if (doExists(tmpDir)) doRm(tmpDir, { recursive: true, force: true }); } catch { /* ignore */ }
    throw e;
  }

  // step 5：写 installed.json；显式失败按新装/更新分别回退（不补提交）
  try {
    const data = readInstalledStrict(root);
    data.stacks[name] = entry;
    if (typeof h.writeInstalled === 'function') h.writeInstalled(root, data);
    else writeInstalledRaw(root, data);
  } catch (e) {
    try { doRm(T, { recursive: true, force: true }); } catch { /* ignore */ }
    if (hadOld && oldDirRel) {
      try { doRename(path.join(staging, oldDirRel), T); } catch { /* ignore */ }
    }
    try { doUnlink(markerPath); } catch { /* ignore */ }
    if (!e.code) throw mkErr('E-STK-8', t('cli.stack.metaCorrupt', { n1: installedPath(root) }));
    throw e;
  }

  // step 6：清理已提交后的备份与标记；失败只记 warning，不回滚
  if (hadOld && oldDirRel) {
    try {
      doRm(path.join(staging, oldDirRel), { recursive: true, force: true });
    } catch (e) {
      warnings.push({ code: 'W-STK-CLEANUP', message: `${path.join(staging, oldDirRel)}: ${e.message}` });
    }
  }
  try {
    doUnlink(markerPath);
  } catch (e) {
    warnings.push({ code: 'W-STK-CLEANUP', message: `${markerPath}: ${e.message}` });
  }
  return { warnings, oldDir: oldDirRel, hadOld };
}

// ---------- 元数据写辅助（调用方须在锁内） ----------

function upsertInstalledEntry(root, name, entry) {
  if (typeof name !== 'string' || !STACK_NAME_RE.test(name)) {
    throw mkErr('E-STK-4', t('cli.stack.badNamePattern', { n1: name }));
  }
  const data = readInstalledStrict(root);
  data.stacks[name] = entry;
  writeInstalledRaw(root, data);
  return entry;
}

// 真删目录与 installed.json 条目（调用方须在锁内）
function removeInstalledFromDisk(root, name) {
  if (typeof name !== 'string' || !STACK_NAME_RE.test(name)) {
    throw mkErr('E-STK-4', t('cli.stack.badNamePattern', { n1: name }));
  }
  const dir = path.join(root, name);
  const data = readInstalledStrict(root);
  const hadDir = fs.existsSync(dir);
  const hadMeta = Object.prototype.hasOwnProperty.call(data.stacks, name);
  if (hadDir) {
    try { fs.rmSync(dir, { recursive: true, force: true }); }
    catch (e) { throw mkErr('E-STK-9', t('cli.stack.libraryUnavailable', { n1: dir })); }
  }
  if (hadMeta) {
    delete data.stacks[name];
    writeInstalledRaw(root, data);
  }
  return { removedDir: hadDir, removedMeta: hadMeta };
}

module.exports = {
  STACK_NAME_RE,
  MAX_FILE_BYTES,
  MAX_STACK_FILES,
  MAX_STACK_BYTES,
  LOCK_STALE_MS,
  CLEANUP_AGE_MS,
  libraryRoot,
  ensureLibraryDir,
  installedPath,
  lockPath,
  sha256,
  computeFiles,
  normalizeFiles,
  filesEqual,
  dirMatchesFiles,
  isSafeStackRel,
  validateStackFiles,
  readInstalledRaw,
  readInstalledTolerant,
  readInstalledStrict,
  writeInstalledRaw,
  scanLibrary,
  acquireLock,
  recoverLibrary,
  withLibraryLock,
  commitStaged,
  upsertInstalledEntry,
  removeInstalledFromDisk,
  stampOf,
};
