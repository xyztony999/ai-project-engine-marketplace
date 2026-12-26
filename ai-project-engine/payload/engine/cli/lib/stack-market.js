'use strict';
// stack-market.js — 技术栈广场数据源与下载/校验/安装/更新（D-SM-4/D-SM-8/D-SM-10）。
// 数据源常量只在本文件：独立栈仓 xyztony999/ai-project-engine-stacks 的 main（raw.githubusercontent.com）；
// 所有请求不带 Authorization / Cookie；APE_STACKS_BASE_URL（绝对 http/https）仅供测试/本地 stub。
// 错误对象携带 { code: E-STK-*, reason }：reason 由 CLI/server 映射为各自字典短句。

const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const store = require('./stack-store');
const { t } = require('./i18n');

const STACK_REPO_OWNER = 'xyztony999';
const STACK_REPO_NAME = 'ai-project-engine-stacks';
const STACK_REPO = `${STACK_REPO_OWNER}/${STACK_REPO_NAME}`;
const DEFAULT_BASE_URL = `https://raw.githubusercontent.com/${STACK_REPO_OWNER}/${STACK_REPO_NAME}/main`;
const BASE_ENV = 'APE_STACKS_BASE_URL';
const INDEX_TIMEOUT_MS = 10000;
const FILE_TIMEOUT_MS = 15000;
const RETRY_DELAY_MS = 300;
const INDEX_CACHE_TTL_MS = 60000;
const DOWNLOAD_CONCURRENCY = 4;
const SEMVER_RE = /^\d+\.\d+\.\d+$/;
const TIERS = ['official', 'community'];
const LAYERS = ['backend', 'frontend'];

let indexCache = null; // { base, at, fetchedAt, index }
let lastBaseDiagnostic = null;

function _resetIndexCache() { indexCache = null; }
function _baseDiagnostic() { return lastBaseDiagnostic; }

function marketErr(code, reason, message, extra) {
  return Object.assign(new Error(message), { code, reason }, extra || {});
}

function cliVersion() {
  try { return require('../package.json').version; } catch { return '0.0.0'; }
}

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

// ---------- 常量解析 ----------

function resolveBaseUrlInfo() {
  const raw = process.env[BASE_ENV];
  if (raw !== undefined && raw !== null && String(raw).trim() !== '') {
    const value = String(raw).trim();
    try {
      const u = new URL(value);
      if (u.protocol === 'http:' || u.protocol === 'https:') {
        return { base: value.replace(/\/+$/, ''), warning: null };
      }
    } catch { /* 非法 → 回退默认 */ }
    return { base: DEFAULT_BASE_URL, warning: `invalid ${BASE_ENV}: ${value}` };
  }
  return { base: DEFAULT_BASE_URL, warning: null };
}

function resolveBaseUrl() {
  const info = resolveBaseUrlInfo();
  lastBaseDiagnostic = info.warning;
  if (info.warning) {
    try { process.stderr.write(`[stack-market] ${info.warning}; using default base URL\n`); } catch { /* 诊断日志失败不阻断 */ }
  }
  return info.base;
}

function repoUrlFor(name) {
  return `https://github.com/${STACK_REPO_OWNER}/${STACK_REPO_NAME}/tree/main/stacks/${name}`;
}

// ---------- 版本 / min_engine ----------

function parseSemver(v) {
  if (typeof v !== 'string') return null;
  const s = v.trim();
  if (!SEMVER_RE.test(s)) return null;
  return s.split('.').map(Number);
}

function cmpArrays(a, b) {
  for (let i = 0; i < 3; i++) {
    if (a[i] !== b[i]) return a[i] < b[i] ? -1 : 1;
  }
  return 0;
}

function compareVersion(a, b) {
  const pa = parseSemver(a);
  const pb = parseSemver(b);
  if (!pa || !pb) return 0;
  return cmpArrays(pa, pb);
}

// 未声明 min_engine → compatible；缺当前版本或格式坏 → unknown；否则数值逐段比较
function minEngineVerdict(minEngine, currentVersion) {
  if (!minEngine) return 'compatible';
  const pm = parseSemver(minEngine);
  if (!pm) return 'unknown';
  const pc = parseSemver(currentVersion);
  if (!pc) return 'unknown';
  return cmpArrays(pc, pm) >= 0 ? 'compatible' : 'incompatible';
}

// 当前引擎版本：engineSelfRoot()/engine-manifest.json 的 engine.version；读不到返回 null
function currentEngineVersion(coreModule) {
  try {
    const root = coreModule && typeof coreModule.engineSelfRoot === 'function' ? coreModule.engineSelfRoot() : null;
    if (!root) return null;
    const m = JSON.parse(fs.readFileSync(path.join(root, 'engine-manifest.json'), 'utf8'));
    return (m && m.engine && typeof m.engine.version === 'string' && m.engine.version) || null;
  } catch {
    return null;
  }
}

// ---------- HTTP ----------

function requestHeaders() {
  return {
    'User-Agent': `engine-cli/${cliVersion()}`,
    Accept: '*/*',
  };
}

async function fetchWithTimeout(url, timeoutMs) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    return await fetch(url, { headers: requestHeaders(), signal: controller.signal, redirect: 'follow' });
  } finally {
    clearTimeout(timer);
  }
}

// 网络错误/5xx 重试一次（间隔 300ms）；4xx/2xx 原样返回；超时按网络错误
async function requestWithRetry(url, opts) {
  const { timeoutMs, retries = 1, reason } = opts;
  let lastErr = null;
  for (let attempt = 0; attempt <= retries; attempt++) {
    try {
      const res = await fetchWithTimeout(url, timeoutMs);
      if (res.ok || (res.status >= 400 && res.status < 500)) return res;
      lastErr = marketErr('E-STK-11', reason, `HTTP ${res.status} for ${url}`, { status: res.status });
      try { await res.arrayBuffer(); } catch { /* ignore */ }
    } catch (e) {
      if (e && e.code) throw e;
      lastErr = marketErr('E-STK-11', reason, `network error for ${url}: ${e && e.message ? e.message : e}`, { cause: e });
    }
    if (attempt < retries) await sleep(RETRY_DELAY_MS);
  }
  throw lastErr;
}

// ---------- 索引 ----------

function badIndex(detail) {
  return marketErr('E-STK-12', 'indexBad', `bad index: ${detail}`);
}

function validateIndex(data) {
  if (!data || typeof data !== 'object' || Array.isArray(data)) throw badIndex('root must be an object');
  if (data.schemaVersion !== 1) throw badIndex(`schemaVersion=${data && data.schemaVersion}`);
  if (!Array.isArray(data.stacks)) throw badIndex('stacks must be an array');
  const seen = new Set();
  for (const s of data.stacks) {
    if (!s || typeof s !== 'object' || Array.isArray(s)) throw badIndex('stack entry must be an object');
    if (typeof s.name !== 'string' || !store.STACK_NAME_RE.test(s.name)) throw badIndex(`name: ${s && s.name}`);
    if (seen.has(s.name)) throw badIndex(`duplicate name: ${s.name}`);
    seen.add(s.name);
    if (typeof s.title !== 'string') throw badIndex(`title: ${s.name}`);
    if (typeof s.description !== 'string') throw badIndex(`description: ${s.name}`);
    if (typeof s.author !== 'string') throw badIndex(`author: ${s.name}`);
    if (s.maintainers !== undefined) {
      if (!Array.isArray(s.maintainers) || !s.maintainers.every((x) => typeof x === 'string' && x.length > 0)) {
        throw badIndex(`maintainers: ${s.name}`);
      }
    }
    if (typeof s.version !== 'string' || !SEMVER_RE.test(s.version)) throw badIndex(`version: ${s.name}`);
    if (!TIERS.includes(s.tier)) throw badIndex(`tier: ${s.name}`);
    if (s.apiVersion !== undefined && s.apiVersion !== 1) throw badIndex(`apiVersion: ${s.name}`);
    if (s.minEngine !== undefined && s.minEngine !== null && s.minEngine !== '') {
      if (typeof s.minEngine !== 'string' || !SEMVER_RE.test(s.minEngine)) throw badIndex(`minEngine: ${s.name}`);
    }
    if (!Array.isArray(s.layers) || !s.layers.every((l) => typeof l === 'string' && LAYERS.includes(l))) {
      throw badIndex(`layers: ${s.name}`);
    }
    if (s.requiresEnv !== undefined && (!Array.isArray(s.requiresEnv) || !s.requiresEnv.every((x) => typeof x === 'string'))) {
      throw badIndex(`requiresEnv: ${s.name}`);
    }
    if (s.path !== `stacks/${s.name}`) throw badIndex(`path: ${s.name}`);
    const ferr = store.validateStackFiles(s.files);
    if (ferr) throw badIndex(`files (${s.name}): ${ferr}`);
  }
  return true;
}

async function fetchIndex(opts) {
  const base = (opts && opts.baseUrl) || resolveBaseUrl();
  const url = `${base}/index.json`;
  const res = await requestWithRetry(url, { timeoutMs: INDEX_TIMEOUT_MS, retries: 1, reason: 'indexFetch' });
  if (!res.ok) {
    try { await res.arrayBuffer(); } catch { /* ignore */ }
    throw marketErr('E-STK-11', 'indexFetch', `HTTP ${res.status} for ${url}`, { status: res.status });
  }
  let text;
  try {
    text = await res.text();
  } catch (e) {
    throw marketErr('E-STK-11', 'indexFetch', `read failed: ${e && e.message ? e.message : e}`);
  }
  let data;
  try {
    data = JSON.parse(text);
  } catch (e) {
    throw badIndex(`invalid JSON: ${e.message}`);
  }
  validateIndex(data);
  return { index: data, base, fetchedAt: new Date().toISOString() };
}

// useCache：GUI server 进程内 60s 缓存；失败不缓存；refresh 强制刷新
async function getIndex(opts) {
  const o = opts || {};
  const base = o.baseUrl || resolveBaseUrl();
  const now = o.now !== undefined ? o.now : Date.now();
  if (o.useCache && !o.refresh && indexCache && indexCache.base === base && (now - indexCache.at) < INDEX_CACHE_TTL_MS) {
    return { index: indexCache.index, base, fetchedAt: indexCache.fetchedAt, cached: true };
  }
  const fresh = await fetchIndex({ baseUrl: base });
  indexCache = { base, at: now, fetchedAt: fresh.fetchedAt, index: fresh.index };
  return { index: fresh.index, base: fresh.base, fetchedAt: fresh.fetchedAt, cached: false };
}

function findEntry(index, name) {
  if (!index || !Array.isArray(index.stacks)) return null;
  return index.stacks.find((s) => s.name === name) || null;
}

// ---------- 单文件 / 整栈下载 ----------

function fileUrl(base, entry, relPath) {
  const segs = [...String(entry.path).split('/'), ...String(relPath).split('/')];
  return `${base}/${segs.map(encodeURIComponent).join('/')}`;
}

async function fetchFileBuffer(base, entry, file) {
  const url = fileUrl(base, entry, file.path);
  const res = await requestWithRetry(url, { timeoutMs: FILE_TIMEOUT_MS, retries: 1, reason: 'download' });
  if (!res.ok) {
    try { await res.arrayBuffer(); } catch { /* ignore */ }
    throw marketErr('E-STK-11', 'download', `HTTP ${res.status} for ${url}`, { status: res.status });
  }
  let buf;
  try {
    buf = Buffer.from(await res.arrayBuffer());
  } catch (e) {
    throw marketErr('E-STK-11', 'download', `read failed for ${url}: ${e && e.message ? e.message : e}`);
  }
  if (buf.length > store.MAX_FILE_BYTES) throw marketErr('E-STK-12', 'badPayload', `file too large: ${file.path}`);
  if (buf.length !== file.size) throw marketErr('E-STK-12', 'badPayload', `size mismatch for ${file.path}`);
  if (store.sha256(buf) !== file.sha256) throw marketErr('E-STK-12', 'badPayload', `sha256 mismatch for ${file.path}`);
  return buf;
}

// 下载全部文件到 <root>/.tmp/<name>-<pid>-<rand>/（逐文件校验 + 落盘复验 + 文件集比对）
async function downloadStackToTemp({ root, base, entry }) {
  const ferr = store.validateStackFiles(entry.files);
  if (ferr) throw marketErr('E-STK-12', 'badPayload', `invalid file list: ${ferr}`);
  const rand = crypto.randomBytes(4).toString('hex');
  const tmpDir = path.join(root, '.tmp', `${entry.name}-${process.pid}-${rand}`);
  fs.mkdirSync(tmpDir, { recursive: true });
  const queue = [...entry.files];
  let failure = null;
  const runWorker = async () => {
    while (queue.length && !failure) {
      const file = queue.shift();
      try {
        const buf = await fetchFileBuffer(base, entry, file);
        if (failure) return;
        const abs = path.resolve(tmpDir, file.path);
        if (abs !== tmpDir && !abs.startsWith(tmpDir + path.sep)) {
          throw marketErr('E-STK-12', 'badPayload', `path escapes staging dir: ${file.path}`);
        }
        fs.mkdirSync(path.dirname(abs), { recursive: true });
        fs.writeFileSync(abs, buf);
        const back = fs.readFileSync(abs);
        if (back.length !== file.size || store.sha256(back) !== file.sha256) {
          throw marketErr('E-STK-12', 'badPayload', `verify failed on disk: ${file.path}`);
        }
      } catch (e) {
        if (!failure) failure = e;
      }
    }
  };
  try {
    const workers = Array.from({ length: Math.max(1, Math.min(DOWNLOAD_CONCURRENCY, queue.length)) }, () => runWorker());
    await Promise.all(workers);
    if (failure) throw failure;
    const onDisk = store.computeFiles(tmpDir);
    if (!store.filesEqual(onDisk, entry.files)) throw marketErr('E-STK-12', 'badPayload', 'downloaded file set mismatch');
    return tmpDir;
  } catch (e) {
    try { fs.rmSync(tmpDir, { recursive: true, force: true }); } catch { /* ignore */ }
    throw e;
  }
}

// ---------- 安装 / 更新 ----------

// 下载 + 校验 + 原子换入（在锁内调用；main 竞态时重取 index 一次重试）
async function downloadAndCommit({ root, name, installed, entry, base, core, storeWarnings, recovery }) {
  const engineVer = currentEngineVersion(core);
  let finalEntry = entry;
  let currentBase = base;
  const checkCompat = (e) => {
    const verdict = minEngineVerdict(e.minEngine, engineVer);
    if (verdict === 'incompatible') {
      throw marketErr('E-STK-14', 'minEngine', `min_engine ${e.minEngine} > ${engineVer}`, {
        name, minEngine: e.minEngine, currentVersion: engineVer,
      });
    }
    if (verdict === 'unknown' && !storeWarnings.some((w) => w.code === 'W-STK-MINENGINE')) {
      storeWarnings.push({ code: 'W-STK-MINENGINE', message: t('cli.stack.minEngineUnknown') });
    }
  };
  checkCompat(finalEntry);
  let tmpDir;
  try {
    tmpDir = await downloadStackToTemp({ root, base: currentBase, entry: finalEntry });
  } catch (e) {
    if (e.code !== 'E-STK-12') throw e;
    // 校验不过：若 index 是本次新取，重取 index 一次再比；仍不符 → E-STK-12
    const fresh = await fetchIndex({ baseUrl: currentBase });
    const freshEntry = findEntry(fresh.index, name);
    if (!freshEntry || store.filesEqual(freshEntry.files, finalEntry.files)) throw e;
    finalEntry = freshEntry;
    currentBase = fresh.base;
    checkCompat(finalEntry);
    tmpDir = await downloadStackToTemp({ root, base: currentBase, entry: finalEntry });
  }
  // 竞态下重取到的版本可能不高于已装版本
  if (installed && compareVersion(finalEntry.version, installed.version) <= 0) {
    try { fs.rmSync(tmpDir, { recursive: true, force: true }); } catch { /* ignore */ }
    return {
      status: 'already-installed', name, version: installed.version, from: null,
      source: installed.source, location: 'library', dir: path.join(root, name),
      warnings: storeWarnings, recovery,
    };
  }
  const now = new Date().toISOString();
  const installedEntry = {
    source: finalEntry.tier === 'official' ? 'official' : 'community',
    repo: STACK_REPO,
    version: finalEntry.version,
    installedAt: installed && installed.installedAt ? installed.installedAt : now,
    updatedAt: now,
    files: store.normalizeFiles(finalEntry.files),
  };
  const commit = store.commitStaged({
    root, name, tmpDir, entry: installedEntry,
    oldVersion: installed ? installed.version : null,
  });
  for (const w of commit.warnings) storeWarnings.push(w);
  return {
    status: installed ? 'updated' : 'installed',
    name,
    version: finalEntry.version,
    from: installed ? installed.version : null,
    to: finalEntry.version,
    source: installedEntry.source,
    location: 'library',
    dir: path.join(root, name),
    warnings: storeWarnings,
    recovery,
  };
}

function legacyStackExists(name, coreModule) {
  try {
    const er = coreModule && typeof coreModule.engineSelfRoot === 'function' ? coreModule.engineSelfRoot() : null;
    if (!er) return false;
    return fs.existsSync(path.join(er, 'profiles', name, 'profile.yaml'));
  } catch {
    return false;
  }
}

// install <name>：新装 / 更新 / 已装幂等；遇本地同名自建栈拒绝 E-STK-6
async function installFromMarket(opts) {
  const o = opts || {};
  const name = o.name;
  if (typeof name !== 'string' || !store.STACK_NAME_RE.test(name)) {
    throw marketErr('E-STK-4', 'badName', `Invalid stack name: ${name}`, { name });
  }
  return store.withLibraryLock(async (root, recovery) => {
    const warnings = [];
    const data = store.readInstalledStrict(root);
    const installed = data.stacks[name] || null;
    const dirExists = fs.existsSync(path.join(root, name));
    if (dirExists && (!installed || installed.source === 'local')) {
      throw marketErr('E-STK-6', 'localNameTaken', `local stack exists: ${name}`, { name });
    }
    const idx = await getIndex({ useCache: !!o.useCache });
    const entry = findEntry(idx.index, name);
    if (!entry) throw marketErr('E-STK-10', 'notFound', `not in market: ${name}`, { name });
    if (o.stackVersion !== undefined && o.stackVersion !== null && String(o.stackVersion) !== entry.version) {
      throw marketErr('E-STK-10', 'versionNotFound', `version ${o.stackVersion} != ${entry.version}`, {
        name, currentVersion: entry.version, requestedVersion: String(o.stackVersion),
      });
    }
    if (installed && compareVersion(entry.version, installed.version) <= 0) {
      return {
        status: 'already-installed', name, version: installed.version, from: null,
        source: installed.source, location: 'library', dir: path.join(root, name),
        warnings, recovery,
      };
    }
    return downloadAndCommit({ root, name, installed, entry, base: idx.base, core: o.core, storeWarnings: warnings, recovery });
  }, { root: o.root });
}

// update [name]：指定/全部；local 跳过（指定时 E-STK-4）；legacy E-STK-4；未装 E-STK-7；不降级
async function updateFromMarket(opts) {
  const o = opts || {};
  const name = o.name;
  return store.withLibraryLock(async (root, recovery) => {
    const warnings = [];
    const data = store.readInstalledStrict(root);
    if (name !== undefined && name !== null && name !== '') {
      if (typeof name !== 'string' || !store.STACK_NAME_RE.test(name)) {
        throw marketErr('E-STK-4', 'badName', `Invalid stack name: ${name}`, { name });
      }
      const installed = data.stacks[name] || null;
      const dirExists = fs.existsSync(path.join(root, name));
      if (installed && installed.source === 'local') {
        throw marketErr('E-STK-4', 'localNotManaged', `local stack: ${name}`, { name });
      }
      if (!installed) {
        if (dirExists) throw marketErr('E-STK-4', 'localNotManaged', `local stack: ${name}`, { name });
        if (legacyStackExists(name, o.core)) throw marketErr('E-STK-4', 'legacy', `legacy stack: ${name}`, { name });
        throw marketErr('E-STK-7', 'notInstalled', `not installed: ${name}`, { name });
      }
      const idx = await getIndex({ useCache: !!o.useCache });
      const entry = findEntry(idx.index, name);
      if (!entry) throw marketErr('E-STK-10', 'notFound', `not in market: ${name}`, { name });
      if (compareVersion(entry.version, installed.version) <= 0) {
        return {
          status: 'up-to-date', name, version: installed.version, from: installed.version, to: installed.version,
          source: installed.source, location: 'library', dir: path.join(root, name), warnings, recovery,
        };
      }
      const r = await downloadAndCommit({ root, name, installed, entry, base: idx.base, core: o.core, storeWarnings: warnings, recovery });
      return { ...r, status: 'updated', from: installed.version, to: entry.version, version: entry.version };
    }
    // 无 name：全部 official/community 且 index 版本更高者更新；local 跳过；结果给 results[]
    const managed = Object.entries(data.stacks)
      .filter(([, e]) => e && (e.source === 'official' || e.source === 'community'))
      .sort((a, b) => (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0));
    const locals = Object.entries(data.stacks)
      .filter(([, e]) => e && e.source === 'local')
      .map(([n, e]) => [n, e])
      .sort((a, b) => (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0));
    if (!managed.length && !locals.length) {
      return { status: 'up-to-date', results: [], warnings, recovery };
    }
    const idx = await getIndex({ useCache: !!o.useCache });
    const results = [];
    for (const [n, installed] of managed) {
      const entry = findEntry(idx.index, n);
      if (!entry) {
        results.push({ name: n, status: 'skipped', reason: 'not-in-market', version: installed.version });
        continue;
      }
      if (compareVersion(entry.version, installed.version) <= 0) {
        results.push({ name: n, status: 'up-to-date', from: installed.version, to: installed.version, version: installed.version });
        continue;
      }
      const r = await downloadAndCommit({ root, name: n, installed, entry, base: idx.base, core: o.core, storeWarnings: warnings, recovery });
      results.push({ name: n, status: r.status, from: r.from, to: r.to, version: r.version, warnings: r.warnings });
    }
    for (const [n, e] of locals) results.push({ name: n, status: 'skipped', reason: 'local', version: e.version || null });
    const updatedCount = results.filter((r) => r.status === 'updated').length;
    let status;
    if (updatedCount === 0) status = 'up-to-date';
    else if (results.every((r) => r.status === 'updated')) status = 'updated';
    else status = 'mixed';
    return { status, results, warnings, recovery };
  }, { root: o.root });
}

// 广场文件预览：取 index 条目并按 files[] 的 size/sha256 校验下载单文件
async function fetchMarketFile(opts) {
  const o = opts || {};
  const name = o.name;
  const rel = String(o.path === undefined || o.path === null ? '' : o.path).replace(/\\/g, '/');
  const idx = await getIndex({ useCache: o.useCache !== false });
  const entry = findEntry(idx.index, name);
  if (!entry) throw marketErr('E-STK-10', 'notFound', `not in market: ${name}`, { name });
  const file = entry.files.find((f) => f.path === rel);
  if (!file) throw marketErr('E-STK-10', 'notFound', `file not in index: ${name}/${rel}`, { name, path: rel });
  const buf = await fetchFileBuffer(idx.base, entry, file);
  return {
    entry,
    file,
    base: idx.base,
    text: buf.toString('utf8').replace(/^\uFEFF/, ''),
  };
}

module.exports = {
  STACK_REPO_OWNER,
  STACK_REPO_NAME,
  STACK_REPO,
  DEFAULT_BASE_URL,
  BASE_ENV,
  INDEX_CACHE_TTL_MS,
  resolveBaseUrl,
  resolveBaseUrlInfo,
  repoUrlFor,
  parseSemver,
  compareVersion,
  minEngineVerdict,
  currentEngineVersion,
  fetchIndex,
  getIndex,
  validateIndex,
  fetchFileBuffer,
  downloadStackToTemp,
  installFromMarket,
  updateFromMarket,
  fetchMarketFile,
  _resetIndexCache,
  _baseDiagnostic,
};
