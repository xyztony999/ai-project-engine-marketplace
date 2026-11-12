/**
 * AI 工程化引擎 — 文档中心 API 服务（批次⑤重建）
 *
 * 只提供 API，前端渲染全部在 doc-center.html 中完成。
 * 改样式改 doc-center.html，改数据由 profile 自带 doc-center.json（见 design/doc-center/01 §3）。
 *
 * 用法：
 *   cd engine/doc-center && npm install && npm start
 *   浏览器打开 http://localhost:3939
 */

const http = require('http');
const fs = require('fs');
const path = require('path');
const url = require('url');

const PORT = 3939;
const ENGINE_DIR = path.join(__dirname, '..', '..');      // 仓库根 engine/doc-center/../../
const REPO_ROOT  = ENGINE_DIR;
const SETTINGS_PATH = path.join(REPO_ROOT, '.claude', 'settings.json');

// ─── settings.json 读取 ─────────────────────────────────────────────────────

let settingsEnv = {};
try { settingsEnv = JSON.parse(fs.readFileSync(SETTINGS_PATH, 'utf8')).env || {}; } catch(e) {}

// ─── 多根解析（01 §2）────────────────────────────────────────────────────────

function buildRoots() {
  const roots = [];

  // L1 引擎核心：engine/
  const engineDir = path.join(REPO_ROOT, 'engine');
  if (fs.existsSync(engineDir)) {
    roots.push({ id: 'engine', title: '引擎手册', type: 'engine',
      base: engineDir, scanExclude: 'assets' });
  }

  // L1 仓库根：白名单文件
  const repoFiles = ['CLAUDE.md', 'README.md'].filter(f => fs.existsSync(path.join(REPO_ROOT, f)));
  if (repoFiles.length > 0) {
    roots.push({ id: 'repo', title: '仓库说明', type: 'repo',
      base: REPO_ROOT, scanMode: 'whitelist', whitelist: repoFiles });
  }

  // L2 profiles（扫描 profiles/*/profile.yaml）
  const profilesDir = path.join(REPO_ROOT, 'profiles');
  if (fs.existsSync(profilesDir)) {
    fs.readdirSync(profilesDir, { withFileTypes: true }).forEach(e => {
      if (!e.isDirectory()) return;
      const manifest = path.join(profilesDir, e.name, 'profile.yaml');
      if (!fs.existsSync(manifest)) return;
      let title = e.name, profileType = 'business';
      try {
        const raw = fs.readFileSync(manifest, 'utf8');
        const m = raw.match(/^  title:\s*(.+)$/m);
        if (m) title = m[1].trim();
        const t = raw.match(/^  type:\s*(business|techstack)\s*$/m);
        if (t) profileType = t[1];
      } catch {}
      roots.push({ id: `profile:${e.name}`, title, type: 'profile',
        profileType, profileName: e.name,
        base: path.join(profilesDir, e.name),
        scanWorkspace: true,
        scanKnowledge: true,
        scanProfileMd: true });
    });
  }

  return roots;
}

let allRoots = buildRoots();

function refreshRuntimeState() {
  // /api/roots 每次调用时重读 settings.json 与 profiles/ 目录，
  // 使 /profile use、/profile create 后文档中心刷新即可感知（无需重启）
  try { settingsEnv = JSON.parse(fs.readFileSync(SETTINGS_PATH, 'utf8')).env || {}; } catch(e) { settingsEnv = {}; }
  allRoots = buildRoots();
  refreshActiveData();
  refsCache = null;          // 根集合变化后引用/搜索缓存一并失效
  searchCache = { ts: 0, data: null };
}

function getActiveProfile() {
  return settingsEnv.ACTIVE_PROFILE || null;
}

function getActiveRootIds() {
  const active = getActiveProfile();
  const ids = ['engine', 'repo'];
  if (active) ids.push(`profile:${active}`);
  return ids;
}

function resolveRoot(rootId) {
  return allRoots.find(r => r.id === rootId) || null;
}

// ─── 数据文件加载（defaults + profile doc-center.json 合并，01 §3）────────

const DEFAULTS_PATH = path.join(__dirname, 'defaults', 'doc-center.json');
let defaults = { 'names-map': {}, 'doc-sort': {}, 'nav': [], 'module-docs': { domains: {}, domainDetails: {} } };
try { defaults = JSON.parse(fs.readFileSync(DEFAULTS_PATH, 'utf8')); } catch(e) {}

function mergeProfileData(profileName) {
  const dataPath = path.join(REPO_ROOT, 'profiles', profileName, 'doc-center.json');
  if (!fs.existsSync(dataPath)) return defaults;
  try {
    const pd = JSON.parse(fs.readFileSync(dataPath, 'utf8'));
    return {
      'names-map':  { ...(defaults['names-map']  || {}), ...(pd['names-map']  || {}) },
      'doc-sort':   { ...(defaults['doc-sort']   || {}), ...(pd['doc-sort']   || {}) },
      'nav':        pd.nav || defaults.nav || [],
      'module-docs': pd['module-docs'] || defaults['module-docs'],
    };
  } catch { return defaults; }
}

let activeProfileData = defaults;
let activeProfileDataTs = 0;

function refreshActiveData() {
  const active = getActiveProfile();
  if (active) {
    activeProfileData = mergeProfileData(active);
    try { activeProfileDataTs = fs.statSync(path.join(REPO_ROOT, 'profiles', active, 'doc-center.json')).mtimeMs; } catch { activeProfileDataTs = 0; }
  } else {
    activeProfileData = defaults;
    activeProfileDataTs = 0;
  }
}
refreshActiveData();

// ─── INDEX.md 解析（FR-C，轻量 YAML frontmatter）──────────────────────────

function parseIndexMd(filePath) {
  if (!fs.existsSync(filePath)) return null;
  const content = fs.readFileSync(filePath, 'utf8');
  const fmMatch = content.match(/^---\s*\n([\s\S]*?)\n---/);
  if (!fmMatch) return null;
  const fm = fmMatch[1];

  const modules = [];
  let currentModule = null;
  let section = null;

  fm.split('\n').forEach(line => {
    const modMatch = line.match(/^  - name:\s*(.+)/);
    if (modMatch) {
      if (currentModule) modules.push(currentModule);
      currentModule = { name: modMatch[1].trim(), domain: '', stages: {}, gates: {} };
      section = 'module';
      return;
    }
    if (currentModule) {
      const domMatch = line.match(/^    domain:\s*(.+)/);
      if (domMatch) { currentModule.domain = domMatch[1].trim(); return; }

      if (line.match(/^    stages:/)) { section = 'stages'; return; }
      if (line.match(/^    gates:/))  { section = 'gates';  return; }

      if (section === 'stages' || section === 'gates') {
        const kvMatch = line.match(/^\s{4,6}(\w+):\s*\{\s*status:\s*(\w+)/);
        if (kvMatch && currentModule) {
          const key = kvMatch[1], status = kvMatch[2];
          const noteMatch = line.match(/note:\s*["'](.+?)["']\s*\}/);
          const note = noteMatch ? noteMatch[1] : null;
          if (section === 'stages') currentModule.stages[key] = { status, note };
          else                      currentModule.gates[key]  = { status, note };
        }
      }
    }
  });
  if (currentModule) modules.push(currentModule);

  const parseWarnings = [];
  return { modules, parseWarnings };
}

// ─── 引用关系缓存（多根扫描，01 §2 RefsExtractor）────────────────────────

let refsCache = null;
let refsCacheRootIds = null;

function extractRefs(rootIds) {
  const cacheKey = (rootIds || []).sort().join(',');
  if (refsCache && refsCacheRootIds === cacheKey) return refsCache;

  const refs = {};
  const refedBy = {};

  function scanDir(dirPath, rootId) {
    fs.readdirSync(dirPath, { withFileTypes: true }).forEach(entry => {
      if (entry.name.startsWith('.') || entry.name === 'node_modules' || entry.name === 'assets') return;
      const fullPath = path.join(dirPath, entry.name);
      if (entry.isDirectory()) return scanDir(fullPath, rootId);
      if (!entry.isFile() || !/\.md$/i.test(entry.name)) return;
      const relPath = path.relative(REPO_ROOT, fullPath);
      try {
        const content = fs.readFileSync(fullPath, 'utf8');
        const linkRegex = /\[([^\]]*)\]\(([^)]+\.md)\)/gi;
        let match;
        while ((match = linkRegex.exec(content)) !== null) {
          let linkTarget = match[2];
          if (linkTarget.startsWith('http://') || linkTarget.startsWith('https://')) continue;
          const resolved = path.resolve(path.dirname(fullPath), linkTarget);
          const relToRepo = path.relative(REPO_ROOT, resolved);
          if (!relToRepo.startsWith('..') && relToRepo !== relPath && fs.existsSync(resolved)) {
            if (!refs[relPath]) refs[relPath] = [];
            if (!refs[relPath].includes(relToRepo)) refs[relPath].push(relToRepo);
            if (!refedBy[relToRepo]) refedBy[relToRepo] = [];
            if (!refedBy[relToRepo].includes(relPath)) refedBy[relToRepo].push(relPath);
          }
        }
      } catch {}
    });
  }

  const targetRoots = rootIds
    ? allRoots.filter(r => rootIds.includes(r.id))
    : allRoots;

  targetRoots.forEach(r => scanDir(r.base, r.id));
  refsCache = { refs, refedBy };
  refsCacheRootIds = cacheKey;
  return refsCache;
}

// ─── 文档树扫描（多根，复用现状递归 + 排序 + displayName 逻辑）────────────

function scanRootForTree(root) {
  // repo 白名单根：不递归，直接返回文件节点
  if (root.scanMode === 'whitelist')
    return root.whitelist.map(f => ({ name: f, displayName: fileDisplayName(f), type: 'file', path: f }));

  function walk(dirPath) {
    const entries = fs.readdirSync(dirPath, { withFileTypes: true })
      .filter(e => !e.name.startsWith('.') && e.name !== 'node_modules' && e.name !== 'assets' && e.name !== '.profile-mounts.json');
    entries.sort((a, b) => {
      if (a.type !== b.type) return a.type === 'directory' ? -1 : 1;
      const sortA = (activeProfileData['doc-sort'] || {})[path.relative(REPO_ROOT, path.join(dirPath, a.name))] ?? 999999;
      const sortB = (activeProfileData['doc-sort'] || {})[path.relative(REPO_ROOT, path.join(dirPath, b.name))] ?? 999999;
      return sortA !== sortB ? sortA - sortB : a.name.localeCompare(b.name);
    });
    return entries.map(entry => {
      const fullPath = path.join(dirPath, entry.name);
      const relPath  = path.relative(REPO_ROOT, fullPath);
      if (entry.isDirectory()) {
        const children = walk(fullPath);
        return { name: entry.name, displayName: dirDisplayName(entry.name), type: 'directory',
          path: relPath, children, isEmpty: children.length === 0 };
      }
      if (entry.isFile() && /\.(md|sql)$/i.test(entry.name))
        return { name: entry.name, displayName: fileDisplayName(entry.name), type: 'file', path: relPath };
      return null;
    }).filter(Boolean);
  }
  return walk(root.base);
}

function scanProfileForTree(root) {
  const profileDir = root.base;
  // 浏览态翻译：用被浏览 profile 自己的 doc-center.json 词条（与激活态无关）
  const namesMap = mergeProfileData(root.profileName)['names-map'] || {};
  const nodes = [];

  function walkDir(dirPath) {
    return fs.readdirSync(dirPath, { withFileTypes: true })
      .filter(e => !e.name.startsWith('.') && e.name !== 'node_modules')
      .sort((a, b) => a.type !== b.type ? (a.type === 'directory' ? -1 : 1) : a.name.localeCompare(b.name))
      .map(entry => {
        const fp = path.join(dirPath, entry.name);
        const rp = path.relative(REPO_ROOT, fp);
        if (entry.isDirectory())
          return { name: entry.name, displayName: dirDisplayName(entry.name, namesMap), type: 'directory',
            path: rp, children: walkDir(fp), isEmpty: false };
        if (entry.isFile() && /\.(md|sql)$/i.test(entry.name))
          return { name: entry.name, displayName: fileDisplayName(entry.name, namesMap), type: 'file', path: rp };
        return null;
      }).filter(Boolean);
  }

  // workspace/ 下 0X- 前缀目录（沿用现状规则）
  const wsDir = path.join(profileDir, 'workspace');
  if (fs.existsSync(wsDir)) {
    fs.readdirSync(wsDir, { withFileTypes: true })
      .filter(e => e.isDirectory() && /^\d{2}-/.test(e.name))
      .sort((a, b) => a.name.localeCompare(b.name))
      .forEach(e => {
        const fullPath = path.join(wsDir, e.name);
        const children = walkDir(fullPath);
        nodes.push({ name: `workspace/${e.name}`, displayName: dirDisplayName(e.name, namesMap),
          type: 'directory', path: `profiles/${root.profileName}/workspace/${e.name}`,
          children, isEmpty: children.length === 0 });
      });
  }

  // knowledge/ 全部 md
  const kbDir = path.join(profileDir, 'knowledge');
  if (fs.existsSync(kbDir)) {
    const children = walkDir(kbDir);
    if (children.length) nodes.push({ name: 'knowledge', displayName: cnName('knowledge', namesMap),
      type: 'directory', path: `profiles/${root.profileName}/knowledge`,
      children, isEmpty: false });
  }

  // profile CLAUDE.md
  const profMd = path.join(profileDir, 'CLAUDE.md');
  if (fs.existsSync(profMd)) {
    nodes.push({ name: 'CLAUDE.md', displayName: '项目知识注入', type: 'file',
      path: `profiles/${root.profileName}/CLAUDE.md` });
  }

  // 其余资产目录（skills/agents/commands/rules/reference/assets 等）全量收录
  // （技术栈 profile 的栈规格文档、业务 profile 的挂载资产均可浏览）
  const covered = ['workspace', 'knowledge'];
  fs.readdirSync(profileDir, { withFileTypes: true })
    .filter(e => e.isDirectory() && !e.name.startsWith('.') && e.name !== 'node_modules' && !covered.includes(e.name))
    .sort((a, b) => a.name.localeCompare(b.name))
    .forEach(e => {
      const children = walkDir(path.join(profileDir, e.name));
      if (children.length) nodes.push({ name: e.name, displayName: dirDisplayName(e.name, namesMap),
        type: 'directory', path: `profiles/${root.profileName}/${e.name}`,
        children, isEmpty: false });
    });

  return nodes;
}

// ─── 全文搜索（FR-D，30s 缓存）────────────────────────────────────────────

let searchCache = { ts: 0, data: null };

function buildSearchIndex() {
  const now = Date.now();
  if (searchCache.data && (now - searchCache.ts) < 30000) return searchCache.data;

  const index = [];
  function scanDir(dirPath) {
    fs.readdirSync(dirPath, { withFileTypes: true }).forEach(entry => {
      if (entry.name.startsWith('.') || entry.name === 'node_modules' || entry.name === 'assets') return;
      const fullPath = path.join(dirPath, entry.name);
      if (entry.isDirectory()) return scanDir(fullPath);
      if (!entry.isFile() || !/\.md$/i.test(entry.name)) return;
      try {
        const content = fs.readFileSync(fullPath, 'utf8');
        const relPath = path.relative(REPO_ROOT, fullPath);
        index.push({ path: relPath, content: content.toLowerCase(), raw: content });
      } catch {}
    });
  }
  allRoots.forEach(r => scanDir(r.base));
  searchCache = { ts: now, data: index };
  return index;
}

function searchDocs(query, rootIds) {
  const q = query.toLowerCase().trim();
  if (!q) return [];
  const index = buildSearchIndex();
  const targetRoots = rootIds
    ? allRoots.filter(r => rootIds.includes(r.id)).map(r => r.id)
    : null;
  const results = [];

  index.forEach(doc => {
    if (targetRoots) {
      const rootId = allRoots.find(r => doc.path.startsWith(path.relative(REPO_ROOT, r.base) + '/') ||
                                         (r.type === 'repo' && ['CLAUDE.md', 'README.md'].includes(doc.path)))?.id;
      if (!rootId || !targetRoots.includes(rootId)) return;
    }
    const titleMatch = doc.raw.match(/^#\s+(.+)/m);
    const title = titleMatch ? titleMatch[1].replace(/[#`*_]/g, '').trim() : doc.path.split('/').pop();
    let score = 0;
    let titleHit = false;
    let section = null;

    const titleLow = title.toLowerCase();
    if (titleLow.includes(q)) { score += 3; titleHit = true; }

    const sectionRegex = /^#{1,4}\s+(.+)/gm;
    let lastSection = null;
    let m;
    while ((m = sectionRegex.exec(doc.content)) !== null) {
      if (doc.content.indexOf(q, m.index) !== -1 && doc.content.indexOf(q, m.index) < (sectionRegex.lastIndex + 200)) {
        lastSection = m[1].trim();
      }
    }
    if (lastSection && !titleHit) { section = lastSection; score += 2; }

    const idx = doc.content.indexOf(q);
    if (idx !== -1) {
      score += 1;
      const start = Math.max(0, idx - 60);
      const end = Math.min(doc.raw.length, idx + q.length + 60);
      const snippet = '…' + doc.raw.substring(start, end).replace(/\n/g, ' ') + '…';
      results.push({ path: doc.path, root: allRoots.find(r => doc.path.startsWith(
        r.type === 'repo' ? '' : path.relative(REPO_ROOT, r.base)))?.id || 'repo',
        title, section, snippet, score, titleHit });
    } else if (score > 0) {
      results.push({ path: doc.path, root: allRoots.find(r => doc.path.startsWith(
        r.type === 'repo' ? '' : path.relative(REPO_ROOT, r.base)))?.id || 'repo',
        title, section: null, snippet: title, score, titleHit });
    }
  });

  results.sort((a, b) => b.score - a.score || a.path.localeCompare(b.path));
  return results.slice(0, 200);
}

// ─── 工具函数（沿用现状逻辑）─────────────────────────────────────────────

function dirDisplayName(dirName, namesMap) {
  const m = dirName.match(/^((?:[A-Z]-)?\d{2,}(?:-\d{2,})*[-_]?)(.+)/);
  if (m) return m[1] + cnName(m[2], namesMap);
  return cnName(dirName, namesMap);
}
function fileDisplayName(fileName, namesMap) {
  let raw = fileName.replace(/\.(md|sql)$/i, '');
  const m = raw.match(/^(\d{1,2}[-_])(.+)/);
  if (m) return m[1] + cnName(m[2], namesMap);
  return cnName(raw, namesMap);
}
function cnName(englishName, namesMap) {
  return (namesMap || activeProfileData['names-map'] || {})[englishName] || englishName;
}
function getContentType(filePath) {
  const ext = path.extname(filePath).toLowerCase();
  return { '.html': 'text/html; charset=utf-8', '.css': 'text/css; charset=utf-8',
    '.js': 'application/javascript', '.json': 'application/json',
    '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml',
    '.md': 'text/plain; charset=utf-8', '.sql': 'text/plain; charset=utf-8' }[ext] || 'application/octet-stream';
}

// ─── 端口管理（沿用现状）────────────────────────────────────────────────

const isWin = process.platform === 'win32';
function getPidsOnPort(port) {
  try {
    const out = isWin
      ? require("child_process").execSync(`powershell -NoProfile -Command "(Get-NetTCPConnection -LocalPort ${port} -State Listen -ErrorAction SilentlyContinue).OwningProcess"`, { encoding: 'utf8', stdio: 'pipe' })
      : require("child_process").execSync(`lsof -t -i tcp:${port} -s tcp:listen`, { encoding: 'utf8', stdio: 'pipe' });
    return [...new Set(out.trim().split(/\r?\n/).map(s => s.trim()).filter(s => /^\d+$/.test(s)))];
  } catch { return []; }
}
function freePort(port) {
  return new Promise(resolve => {
    getPidsOnPort(port).forEach(pid => {
      try { require("child_process").execSync(isWin ? `taskkill /PID ${pid} /F` : `kill -9 ${pid}`, { stdio: 'pipe' }); } catch {}
    });
    setTimeout(resolve, 500);
  });
}

// ─── 文件访问白名单（01 §2 FR-A3）───────────────────────────────────────

function isAllowedPath(normalizedPath) {
  const engineDir = path.join(REPO_ROOT, 'engine') + path.sep;
  const profilesDir = path.join(REPO_ROOT, 'profiles') + path.sep;
  if (normalizedPath.startsWith(engineDir) && !normalizedPath.includes(path.sep + 'assets' + path.sep)) return true;
  if (normalizedPath.startsWith(profilesDir)) return true;
  // 仓库根白名单文件（注意：forEach 回调内 return true 回不到本函数，必须用 some）
  return ['CLAUDE.md', 'README.md'].some(f => normalizedPath === path.join(REPO_ROOT, f));
}

// ─── HTTP 服务 ─────────────────────────────────────────────────────────────

const server = http.createServer((req, res) => {
  const parsedUrl = url.parse(req.url, true);
  const pathname  = decodeURIComponent(parsedUrl.pathname);
  res.setHeader('Access-Control-Allow-Origin', '*');

  // === API: 读取文件内容 ===
  if (pathname === '/api/file') {
    const filePath = parsedUrl.query.path;
    if (!filePath) { res.writeHead(400, { 'Content-Type': 'application/json' }); return res.end('{"error":"Missing path"}'); }
    let normalizedPath = path.resolve(REPO_ROOT, filePath);
    if (!normalizedPath.startsWith(REPO_ROOT)) { res.writeHead(403); return res.end('{"error":"Access denied"}'); }
    if (!isAllowedPath(normalizedPath)) { res.writeHead(403); return res.end('{"error":"Access denied"}'); }
    fs.readFile(normalizedPath, /\.(md|sql|html|svg|json|css|js)$/i.test(normalizedPath) ? 'utf8' : null, (err, data) => {
      if (err) { res.writeHead(404, { 'Content-Type': 'application/json' }); return res.end(`{"error":"${err.message}"}`); }
      res.writeHead(200, { 'Content-Type': getContentType(normalizedPath) });
      res.end(data);
    });
    return;
  }

  // === API: 根列表 ===
  if (pathname === '/api/roots') {
    refreshRuntimeState();
    const active = getActiveProfile();
    const roots = allRoots.map(r => ({ id: r.id, title: r.title, type: r.type,
      profileType: r.profileType || null, active: r.id === `profile:${active}` }));
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify({ active, roots }));
  }

  // === API: 文档树（单根） ===
  if (pathname === '/api/tree') {
    const rootId = parsedUrl.query.root;
    if (!rootId) { res.writeHead(400); return res.end('{"error":"Missing root"}'); }
    const root = resolveRoot(rootId);
    if (!root) { res.writeHead(404); return res.end('{"error":"Root not found"}'); }
    const tree = root.type === 'profile' ? scanProfileForTree(root) : scanRootForTree(root);
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify(tree));
  }

  // === API: 流水线状态（FR-C） ===
  if (pathname === '/api/pipeline-status') {
    const rootId = parsedUrl.query.root;
    if (!rootId || !rootId.startsWith('profile:')) { res.writeHead(400); return res.end('{"error":"Root must be profile:<name>"}'); }
    const profileName = rootId.replace('profile:', '');
    const profileDir  = path.join(REPO_ROOT, 'profiles', profileName);
    const indexMd     = path.join(profileDir, 'workspace', 'INDEX.md');
    const result      = parseIndexMd(indexMd);
    if (!result) { res.writeHead(404, { 'Content-Type': 'application/json' }); return res.end('{"error":"workspace INDEX.md not found","root":"' + rootId + '"}'); }
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify({ root: rootId, modules: result.modules, parseWarnings: result.parseWarnings }));
  }

  // === API: 引用关系 ===
  if (pathname === '/api/refs') {
    const filePath = parsedUrl.query.path;
    if (!filePath) { res.writeHead(400); return res.end('{"error":"Missing path"}'); }
    const rootFilter = parsedUrl.query.root ? [parsedUrl.query.root] : null;
    const { refs, refedBy } = extractRefs(rootFilter);
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify({ path: filePath, refs: refs[filePath] || [], refedBy: refedBy[filePath] || [] }));
  }

  // === API: 名称映射（defaults + active profile 合并） ===
  if (pathname === '/api/names') {
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify(activeProfileData['names-map'] || {}));
  }

  // === API: 域/鱼骨数据 ===
  if (pathname === '/api/domains') {
    const data = activeProfileData['module-docs'] || { domains: {}, domainDetails: {} };
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify(data));
  }

  // === API: 全文搜索（FR-D） ===
  if (pathname === '/api/search') {
    const q = (parsedUrl.query.q || '').trim();
    if (!q) { res.writeHead(400); return res.end('{"error":"Missing q"}'); }
    const rootsParam = parsedUrl.query.roots ? parsedUrl.query.roots.split(',').map(s => s.trim()) : null;
    const results = searchDocs(q, rootsParam);
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(JSON.stringify({ query: q, results, total: results.length, truncated: results.length >= 200 }));
  }

  // === 静态文件服务（doc-center.html 为入口） ===
  let staticPath    = pathname === '/' ? '/doc-center.html' : pathname;
  let fullStaticPath = path.join(__dirname, staticPath);
  if (!fs.existsSync(fullStaticPath)) {
    fullStaticPath = path.join(REPO_ROOT, staticPath);
  }
  fs.stat(fullStaticPath, (err, stats) => {
    if (err || !stats.isFile()) { res.writeHead(404, { 'Content-Type': 'text/html' }); return res.end('<h1>404</h1>'); }
    res.writeHead(200, { 'Content-Type': getContentType(fullStaticPath) });
    fs.createReadStream(fullStaticPath).pipe(res);
  });
});

// ─── 启动 ─────────────────────────────────────────────────────────────────

freePort(PORT).then(() => {
  server.listen(PORT, () => {
    console.log(`\n  AI 工程化引擎文档中心已启动`);
    console.log(`  http://localhost:${PORT}`);
    console.log(`  活跃 profile: ${getActiveProfile() || '(未激活，仅显示 engine+repo)'}`);
    console.log(`  数据根: ${allRoots.map(r => r.id).join(', ')}\n`);
  });
});
