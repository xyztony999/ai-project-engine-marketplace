'use strict';
// GUI 技术栈/广场/栈文件/缺栈/向导 e2e（D-SM-11/D-SM-17.3）：
// fakeHome（注册表/本地栈库/设置）+ 本地 node:http stub（APE_STACKS_BASE_URL，不联网）。
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const http = require('node:http');
const crypto = require('node:crypto');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-market-home-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

const { createServer } = require('../server.js');
const registry = require('../lib/registry');
const store = require('../../cli/lib/stack-store');
const market = require('../../cli/lib/stack-market');
const i18n = require('../../cli/lib/i18n');
const { mkRepo, write } = require('../../cli/test/helper.js');

const LIB = path.join(fakeHome, '.ai-project-engine', 'stacks');
const BASE_DIR = path.join(fakeHome, '.ai-project-engine');
const REPO_ROOT = path.resolve(__dirname, '..', '..', '..');

async function withServer(fn) {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  try { await fn(base); } finally { await new Promise((resolve) => server.close(resolve)); }
}

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  return { status: res.status, data: await res.json() };
};

function resetState() {
  fs.rmSync(BASE_DIR, { recursive: true, force: true });
  fs.mkdirSync(LIB, { recursive: true });
  market._resetIndexCache();
  i18n.initLang();
}

function sha256(buf) {
  return crypto.createHash('sha256').update(buf).digest('hex');
}

function setInstalledEntry(libRoot, name, entry) {
  const inst = store.readInstalledTolerant(libRoot);
  inst.data.stacks[name] = entry;
  store.writeInstalledRaw(libRoot, inst.data);
}

// 在本地栈库创建栈目录 + installed.json 条目
function seedStack(name, opts = {}) {
  const dir = path.join(LIB, name);
  const version = opts.version || '1.0.0';
  const source = opts.source || 'local';
  const tier = opts.tier || (source === 'official' ? 'official' : source === 'community' ? 'community' : null);
  const yaml = `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: ${opts.title || `${name} 标题`}
  depends: []
${opts.description !== undefined ? `  description: ${opts.description}\n` : ''}${opts.author ? `  author: ${opts.author}\n` : ''}${opts.author ? `  maintainers: [${opts.author}]\n` : ''}  version: ${version}
${tier ? `  tier: ${tier}\n` : ''}
stack:
  layers: [${(opts.layers || ['backend']).join(', ')}]
${opts.minEngine ? `  min_engine: ${opts.minEngine}\n` : ''}
assets:
  rules:
    - rules/backend-rules.md
`;
  write(path.join(dir, 'profile.yaml'), yaml);
  write(path.join(dir, 'rules/backend-rules.md'), opts.ruleContent || `# ${name} rule\n`);
  if (opts.withSkill !== false) write(path.join(dir, 'skills/stack-specs/SKILL.md'), `# ${name} skill\n`);
  for (const [rel, content] of Object.entries(opts.extraFiles || {})) write(path.join(dir, rel), content);
  const now = '2026-12-26T00:00:00.000Z';
  setInstalledEntry(LIB, name, {
    source,
    repo: source === 'local' ? null : 'xyztony999/ai-project-engine-stacks',
    version,
    installedAt: now,
    updatedAt: now,
    files: store.computeFiles(dir),
  });
  return dir;
}

function mkMarketStack(name, version, opts = {}) {
  const tier = opts.tier || 'official';
  const files = {
    'profile.yaml': `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: ${name} title
  depends: []
  description: ${name} desc
  author: ${opts.author || 'demo-author'}
  maintainers: [${opts.author || 'demo-author'}]
  version: ${version}
  tier: ${tier}

stack:
  layers: [${(opts.layers || ['backend']).join(', ')}]
${opts.minEngine ? `  min_engine: ${opts.minEngine}\n` : ''}
assets:
  rules:
    - rules/rules.md
`,
    'rules/rules.md': `# ${name} rules ${version}\n`,
    'skills/stack-specs/SKILL.md': `---\nname: stack-specs\ndescription: t\n---\n# ${name} skill ${version}\n`,
  };
  const list = Object.entries(files).map(([p, content]) => {
    const buf = Buffer.from(content, 'utf8');
    return { path: p, size: buf.length, sha256: sha256(buf) };
  }).sort((a, b) => (a.path < b.path ? -1 : 1));
  const entry = {
    name, title: `${name} title`, description: `${name} desc`, author: opts.author || 'demo-author',
    maintainers: [opts.author || 'demo-author'], version, tier, apiVersion: 1,
    ...(opts.minEngine ? { minEngine: opts.minEngine } : {}),
    layers: opts.layers || ['backend'], requiresEnv: opts.requiresEnv || [],
    path: `stacks/${name}`, files: list,
  };
  const urlFiles = new Map();
  for (const [rel, content] of Object.entries(files)) urlFiles.set(`/stacks/${name}/${rel}`, Buffer.from(content, 'utf8'));
  return { entry, files, urlFiles };
}

function mkIndex(stacks) {
  return { schemaVersion: 1, repo: 'xyztony999/ai-project-engine-stacks', stacks: stacks.map((s) => s.entry) };
}

function allUrls(stacks) {
  const m = new Map();
  for (const s of stacks) for (const [k, v] of s.urlFiles) m.set(k, v);
  return m;
}

async function startStub(initial) {
  const state = {
    index: initial.index,
    files: initial.files || new Map(),
    requests: [],
    indexStatus: 200,
    failIndexRaw: null,
    fileStatus: new Map(),
    corrupt: new Set(),
  };
  const server = http.createServer((req, res) => {
    state.requests.push({ method: req.method, url: req.url, headers: req.headers });
    const url = decodeURIComponent(String(req.url || '').split('?')[0]);
    if (url === '/index.json') {
      if (state.indexStatus !== 200) { res.writeHead(state.indexStatus); return res.end('err'); }
      const body = state.failIndexRaw !== null ? state.failIndexRaw : JSON.stringify(state.index);
      res.writeHead(200, { 'Content-Type': 'application/json' });
      return res.end(body);
    }
    if (state.fileStatus.has(url) && state.fileStatus.get(url) !== 200) {
      res.writeHead(state.fileStatus.get(url));
      return res.end('err');
    }
    const file = state.files.get(url);
    if (!file) { res.writeHead(404); return res.end('not found'); }
    const body = state.corrupt.has(url) ? Buffer.concat([Buffer.from('TAMPER'), file]) : file;
    res.writeHead(200);
    res.end(body);
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  return {
    base,
    state,
    async close() { await new Promise((resolve) => server.close(resolve)); },
  };
}

async function withStub(stacks, fn, opts = {}) {
  const stub = await startStub({ index: opts.index || mkIndex(stacks), files: opts.files || allUrls(stacks) });
  const prevBase = process.env.APE_STACKS_BASE_URL;
  process.env.APE_STACKS_BASE_URL = stub.base;
  market._resetIndexCache();
  try {
    await fn(stub);
  } finally {
    if (prevBase === undefined) delete process.env.APE_STACKS_BASE_URL; else process.env.APE_STACKS_BASE_URL = prevBase;
    market._resetIndexCache();
    await stub.close();
  }
}

// 临时引擎根副本（验证 legacy 只读回退 / 引擎版本未知）
function mkTempEngineRoot(opts = {}) {
  const er = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-er-'));
  write(path.join(er, 'engine-manifest.json'), JSON.stringify({
    apiVersion: 1, engine: { name: 'temp-engine', ...(opts.version === null ? {} : { version: opts.version || '1.2612.3' }) },
  }, null, 2));
  fs.mkdirSync(path.join(er, 'engine/cli'), { recursive: true });
  fs.copyFileSync(path.join(REPO_ROOT, 'engine/cli/package.json'), path.join(er, 'engine/cli/package.json'));
  fs.cpSync(path.join(REPO_ROOT, 'engine/cli/lib'), path.join(er, 'engine/cli/lib'), { recursive: true });
  return er;
}

function mkProjectDir(settingsEnv) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-proj-'));
  write(path.join(dir, '.claude/settings.json'), JSON.stringify({ env: settingsEnv }, null, 2));
  write(path.join(dir, 'CLAUDE.md'), '# p\n');
  return dir;
}

// ---------- 1. GET /api/stacks：空库、字段、missing 聚合、overview/profiles 缺栈 ----------

test('GET /api/stacks：空库空数组 + stacksDir；字段（source/location/author/version/minEngineVerdict/editable）；missing 聚合', async () => {
  resetState();
  await withServer(async (base) => {
    const empty = await api(base, 'GET', '/api/stacks');
    assert.strictEqual(empty.status, 200, JSON.stringify(empty.data));
    assert.deepStrictEqual(empty.data.stacks, []);
    assert.deepStrictEqual(empty.data.missing, []);
    assert.strictEqual(empty.data.engine.stacksDir, LIB);

    seedStack('lib-official', { source: 'official', version: '1.0.0', author: 'alice', description: '官方栈', minEngine: '1.0.0' });
    seedStack('lib-local', { source: 'local', version: '0.1.0', author: 'bob', description: '本地栈' });
    seedStack('lib-high', { source: 'official', version: '1.0.0', minEngine: '9.9.9' });

    const list = await api(base, 'GET', '/api/stacks');
    assert.strictEqual(list.status, 200);
    const by = Object.fromEntries(list.data.stacks.map((s) => [s.name, s]));
    assert.deepStrictEqual(Object.keys(by).sort(), ['lib-high', 'lib-local', 'lib-official']);
    assert.strictEqual(by['lib-official'].source, 'official');
    assert.strictEqual(by['lib-official'].location, 'library');
    assert.strictEqual(by['lib-official'].author, 'alice');
    assert.strictEqual(by['lib-official'].version, '1.0.0');
    assert.strictEqual(by['lib-official'].description, '官方栈');
    assert.strictEqual(by['lib-official'].minEngineVerdict, 'compatible');
    assert.strictEqual(by['lib-official'].editable, false);
    assert.ok(Array.isArray(by['lib-official'].maintainers) && by['lib-official'].maintainers.includes('alice'));
    assert.strictEqual(by['lib-official'].installedAt, '2026-12-26T00:00:00.000Z');
    assert.deepStrictEqual(by['lib-official'].assets, { rules: 1, skills: 1, agents: 0 });
    assert.strictEqual(by['lib-local'].source, 'local');
    assert.strictEqual(by['lib-local'].editable, true);
    assert.strictEqual(by['lib-high'].minEngineVerdict, 'incompatible');
    assert.strictEqual(by['lib-high'].minEngine, '9.9.9');

    // 缺栈聚合 + /profiles origin=library + missingStacks + /overview missingStacks
    const proj = mkRepo({ active: '', stacks: [] });
    const sfile = path.join(proj, '.claude/settings.json');
    const s = JSON.parse(fs.readFileSync(sfile, 'utf8'));
    s.env.ACTIVE_STACKS = 'ghost-lib';
    write(sfile, JSON.stringify(s, null, 2));
    const added = await api(base, 'POST', '/api/projects', { root: proj, note: '缺栈项目' });
    assert.strictEqual(added.status, 200, JSON.stringify(added.data));
    const id = added.data.project.id;
    const list2 = await api(base, 'GET', '/api/stacks');
    const miss = list2.data.missing.find((m) => m.name === 'ghost-lib');
    assert.ok(miss, JSON.stringify(list2.data.missing));
    assert.deepStrictEqual(miss.projects.map((p) => p.id), [id]);

    const prof = await api(base, 'GET', `/api/projects/${id}/profiles`);
    assert.strictEqual(prof.status, 200);
    assert.ok(prof.data.result.profiles.some((p) => p.name === 'lib-official' && p.origin === 'library' && p.location === 'library'));
    assert.ok(prof.data.result.missingStacks.some((m) => m.name === 'ghost-lib' && m.why.includes('active')));

    const overview = await api(base, 'GET', '/api/overview');
    const row = overview.data.projects.find((p) => p.id === id);
    assert.ok(row.missingStacks.includes('ghost-lib'));
  });
});

// ---------- 2. legacy 回退 + catalog origin/location + 删除/更新 legacy 只读 ----------

test('legacy 只读回退：GET /api/stacks 与详情 source=legacy；catalog origin=engine/location=legacy；remove/update legacy 400', async () => {
  resetState();
  const er = mkTempEngineRoot();
  write(path.join(er, 'profiles/legacy-stack/profile.yaml'), `apiVersion: 1
profile:
  name: legacy-stack
  type: techstack
  title: 旧版内置栈
  depends: []
  author: legacy-author
  version: 1.0.0

stack:
  layers: [backend]

assets:
  rules:
    - rules/legacy-rules.md
`);
  write(path.join(er, 'profiles/legacy-stack/rules/legacy-rules.md'), '# legacy rules\n');
  seedStack('lib-local', { source: 'local', version: '0.1.0' });
  await withServer(async (base) => {
    try {
      const put = await api(base, 'PUT', '/api/settings', { engineRoot: er });
      assert.strictEqual(put.status, 200, JSON.stringify(put.data));
      assert.strictEqual(put.data.settings.source, 'manual');
      assert.strictEqual(put.data.settings.effectiveRoot, er);

      const list = await api(base, 'GET', '/api/stacks');
      const by = Object.fromEntries(list.data.stacks.map((s) => [s.name, s]));
      assert.strictEqual(by['legacy-stack'].source, 'legacy');
      assert.strictEqual(by['legacy-stack'].location, 'legacy');
      assert.strictEqual(by['legacy-stack'].editable, false);
      assert.strictEqual(by['lib-local'].location, 'library');

      const detail = await api(base, 'GET', '/api/stacks/legacy-stack');
      assert.strictEqual(detail.status, 200, JSON.stringify(detail.data));
      assert.strictEqual(detail.data.stack.source, 'legacy');
      assert.strictEqual(detail.data.stack.location, 'legacy');
      assert.strictEqual(detail.data.stack.editable, false);
      assert.strictEqual(detail.data.stack.dir, path.join(er, 'profiles/legacy-stack'));
      assert.ok(detail.data.stack.files.includes('profiles/legacy-stack/rules/legacy-rules.md'));
      assert.strictEqual(detail.data.stack.engineProjectId, null);

      const cat = await api(base, 'GET', '/api/engine/catalog');
      assert.strictEqual(cat.status, 200);
      const cby = Object.fromEntries(cat.data.stacks.map((s) => [s.name, s]));
      assert.strictEqual(cby['legacy-stack'].origin, 'engine');
      assert.strictEqual(cby['legacy-stack'].location, 'legacy');
      assert.strictEqual(cby['legacy-stack'].source, 'legacy');
      assert.strictEqual(cby['lib-local'].origin, 'library');
      assert.strictEqual(cby['lib-local'].location, 'library');
      assert.strictEqual(cby['lib-local'].source, 'local');
      assert.ok(cby['legacy-stack'].version === '1.0.0');

      const legacyEdit = await api(base, 'PUT', '/api/stacks/legacy-stack/file', { path: 'rules/legacy-rules.md', content: '# changed\n' });
      assert.strictEqual(legacyEdit.status, 403, JSON.stringify(legacyEdit.data));
      assert.ok(fs.readFileSync(path.join(er, 'profiles/legacy-stack/rules/legacy-rules.md'), 'utf8').includes('legacy rules'));

      const legacyRemove = await api(base, 'POST', '/api/stacks/legacy-stack/remove', { yes: true });
      assert.strictEqual(legacyRemove.status, 400);
      assert.ok(legacyRemove.data.error.includes('旧版内置栈'), legacyRemove.data.error);
      assert.ok(fs.existsSync(path.join(er, 'profiles/legacy-stack/profile.yaml')));

      const legacyUpdate = await api(base, 'POST', '/api/stacks/legacy-stack/update', {});
      assert.strictEqual(legacyUpdate.status, 400);
      assert.ok(legacyUpdate.data.error.includes('旧版内置栈'), legacyUpdate.data.error);
    } finally {
      const restore = await api(base, 'PUT', '/api/settings', { engineRoot: null });
      assert.strictEqual(restore.status, 200, JSON.stringify(restore.data));
      assert.strictEqual(restore.data.settings.source, 'auto');
    }
  });
});

// ---------- 3. 栈文件端点 GET/PUT ----------

test('GET/PUT /api/stacks/:name/file：.md 渲染+本地可编辑；yaml/json 只读；官方 403；穿越/超限/不支持扩展 400', async () => {
  resetState();
  seedStack('edit-stack', {
    source: 'local',
    extraFiles: {
      'extra/note.yaml': 'k: v\n',
      'extra/data.json': '{"a":1}\n',
      'extra/skip.txt': 'txt\n',
      'extra/skip.yml': 'yml\n',
      'rules/big.md': 'x'.repeat(512 * 1024 + 10),
    },
  });
  seedStack('official-stack', { source: 'official', ruleContent: '# official rule\n' });
  await withServer(async (base) => {
    // 文件清单只收 .md/.yaml/.json
    const detail = await api(base, 'GET', '/api/stacks/edit-stack');
    assert.strictEqual(detail.status, 200);
    assert.ok(detail.data.stack.files.includes('profiles/edit-stack/rules/backend-rules.md'));
    assert.ok(detail.data.stack.files.includes('profiles/edit-stack/extra/note.yaml'));
    assert.ok(detail.data.stack.files.includes('profiles/edit-stack/extra/data.json'));
    assert.ok(!detail.data.stack.files.some((f) => f.endsWith('.txt') || f.endsWith('.yml')));

    // .md 渲染（逻辑路径与相对路径都接受）
    let r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('profiles/edit-stack/rules/backend-rules.md')}`);
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.strictEqual(r.data.result.path, 'profiles/edit-stack/rules/backend-rules.md');
    assert.strictEqual(r.data.result.kind, 'markdown');
    assert.strictEqual(r.data.result.title, 'backend-rules');
    assert.strictEqual(r.data.result.raw, '# edit-stack rule\n');
    assert.ok(r.data.result.html.includes('<h1>') && r.data.result.html.includes('edit-stack rule'));
    assert.strictEqual(r.data.result.editable, true);
    r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('rules/backend-rules.md')}`);
    assert.strictEqual(r.status, 200);
    assert.strictEqual(r.data.result.path, 'profiles/edit-stack/rules/backend-rules.md');

    // yaml / json 只读原文
    r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('extra/note.yaml')}`);
    assert.strictEqual(r.status, 200);
    assert.strictEqual(r.data.result.kind, 'raw');
    assert.strictEqual(r.data.result.raw, 'k: v\n');
    assert.strictEqual(r.data.result.editable, false);
    assert.ok(!('html' in r.data.result));
    r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('extra/data.json')}`);
    assert.strictEqual(r.data.result.kind, 'raw');
    assert.strictEqual(r.data.result.editable, false);

    // 不支持扩展名 / 缺 path / 文件不存在 / 过大
    for (const p of ['extra/skip.txt', 'extra/skip.yml']) {
      r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent(p)}`);
      assert.strictEqual(r.status, 400, `${p}: ${JSON.stringify(r.data)}`);
      assert.ok(r.data.error.includes('只支持查看'), r.data.error);
    }
    r = await api(base, 'GET', '/api/stacks/edit-stack/file');
    assert.strictEqual(r.status, 400);
    r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('rules/nope.md')}`);
    assert.strictEqual(r.status, 404);
    r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('rules/big.md')}`);
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('文档过大'), r.data.error);

    // 路径穿越 / 非本栈前缀 → 400
    for (const p of ['../../secret.md', 'profiles/official-stack/rules/backend-rules.md', 'profiles/edit-stack/../../x.md', '/etc/passwd.md']) {
      r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent(p)}`);
      assert.strictEqual(r.status, 400, `${p}: ${JSON.stringify(r.data)}`);
    }
    // 未知栈 → 404
    r = await api(base, 'GET', `/api/stacks/ghost-stack/file?path=profile.yaml`);
    assert.strictEqual(r.status, 404);

    // PUT 本地 .md：保存成功（原子写）并新建 .md 允许
    r = await api(base, 'PUT', '/api/stacks/edit-stack/file', { path: 'profiles/edit-stack/rules/backend-rules.md', content: '# 新规则\n正文\n' });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.strictEqual(r.data.result.path, 'profiles/edit-stack/rules/backend-rules.md');
    assert.strictEqual(r.data.result.bytes, Buffer.byteLength('# 新规则\n正文\n', 'utf8'));
    assert.strictEqual(fs.readFileSync(path.join(LIB, 'edit-stack/rules/backend-rules.md'), 'utf8'), '# 新规则\n正文\n');
    r = await api(base, 'GET', `/api/stacks/edit-stack/file?path=${encodeURIComponent('rules/backend-rules.md')}`);
    assert.ok(r.data.result.html.includes('新规则'));
    r = await api(base, 'PUT', '/api/stacks/edit-stack/file', { path: 'skills/stack-specs/new-file.md', content: '# new\n' });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.ok(fs.existsSync(path.join(LIB, 'edit-stack/skills/stack-specs/new-file.md')));

    // PUT yaml → 400；PUT 官方 → 403 只读且文件不变；PUT 超限 → 400
    r = await api(base, 'PUT', '/api/stacks/edit-stack/file', { path: 'extra/note.yaml', content: 'x: 1\n' });
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('只有本地自建栈的 .md 文件'), r.data.error);
    r = await api(base, 'PUT', '/api/stacks/official-stack/file', { path: 'rules/backend-rules.md', content: '# hacked\n' });
    assert.strictEqual(r.status, 403, JSON.stringify(r.data));
    assert.ok(r.data.error.includes('只读'), r.data.error);
    assert.strictEqual(fs.readFileSync(path.join(LIB, 'official-stack/rules/backend-rules.md'), 'utf8'), '# official rule\n');
    r = await api(base, 'PUT', '/api/stacks/edit-stack/file', { path: 'rules/backend-rules.md', content: 'x'.repeat(512 * 1024 + 10) });
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('内容超限'), r.data.error);
  });
});

// ---------- 4. POST /api/stacks 新建（本地栈库） ----------

test('POST /api/stacks：落本地库 + check + installed.json；E-STK-1/2/3（含 en 文案）', async () => {
  resetState();
  await withServer(async (base) => {
    let r = await api(base, 'POST', '/api/stacks', { name: 'wiz-new', title: '新栈', layers: ['backend', 'frontend'], requiresEnv: ['DEMO_ROOT'] });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    const st = r.data.stack;
    assert.strictEqual(st.name, 'wiz-new');
    assert.strictEqual(st.dir, path.join(LIB, 'wiz-new'));
    assert.strictEqual(st.source, 'local');
    assert.strictEqual(st.location, 'library');
    assert.strictEqual(st.version, '0.1.0');
    assert.ok(st.author === null || typeof st.author === 'string');
    assert.ok(Array.isArray(st.files) && st.files.includes('profile.yaml'));
    assert.notStrictEqual(st.check.verdict, 'FAIL');
    assert.strictEqual(r.data.check.verdict, st.check.verdict);
    const yamlText = fs.readFileSync(path.join(LIB, 'wiz-new/profile.yaml'), 'utf8');
    assert.match(yamlText, /version: 0\.1\.0/);
    assert.match(yamlText, /requires_env: \[DEMO_ROOT\]/);
    const inst = JSON.parse(fs.readFileSync(path.join(LIB, 'installed.json'), 'utf8'));
    assert.strictEqual(inst.stacks['wiz-new'].source, 'local');
    assert.strictEqual(inst.stacks['wiz-new'].version, '0.1.0');
    assert.ok(inst.stacks['wiz-new'].files.some((f) => f.path === 'profile.yaml'));

    // 重名 E-STK-1（zh）
    r = await api(base, 'POST', '/api/stacks', { name: 'wiz-new' });
    assert.strictEqual(r.status, 400, JSON.stringify(r.data));
    assert.ok(r.data.error.startsWith('E-STK-1'), r.data.error);
    assert.ok(r.data.error.includes('本地栈库已存在同名栈'), r.data.error);
    // 同名中文不再硬编码：切 en 后为英文短句
    i18n.initLang('en');
    try {
      r = await api(base, 'POST', '/api/stacks', { name: 'wiz-new' });
      assert.strictEqual(r.status, 400);
      assert.ok(r.data.error.includes('local stack library'), r.data.error);
      assert.ok(!/本地栈库/.test(r.data.error));
    } finally {
      i18n.initLang();
    }
    // E-STK-2 / E-STK-3
    r = await api(base, 'POST', '/api/stacks', { name: 'Bad!' });
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('E-STK-2'), r.data.error);
    r = await api(base, 'POST', '/api/stacks', { name: 'ok-name', layers: ['db'] });
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('E-STK-3'), r.data.error);
    r = await api(base, 'POST', '/api/stacks', { name: 'ok-name', requiresEnv: ['bad-env'] });
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('E-STK-3'), r.data.error);
  });
});

// ---------- 5. POST /api/stacks/:name/remove ----------

test('POST /api/stacks/:name/remove：缺 yes 400；refused 200 + projects/warnings；成功真删；404', async () => {
  resetState();
  seedStack('used-stack', { source: 'official' });
  seedStack('local-gone', { source: 'local' });
  seedStack('official-gone', { source: 'official' });
  await withServer(async (base) => {
    // 缺 yes
    let r = await api(base, 'POST', '/api/stacks/used-stack/remove', {});
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('真删'), r.data.error);

    // 关联拒绝：注册项目 active + 项目本地同名（local-shadow） + 不可读项目
    const pActive = mkProjectDir({ ACTIVE_PROFILE: '', ACTIVE_STACKS: 'used-stack' });
    registry.add(pActive, '使用方');
    const pShadow = mkProjectDir({ ACTIVE_PROFILE: '', ACTIVE_STACKS: 'used-stack' });
    write(path.join(pShadow, 'profiles/used-stack/profile.yaml'), 'apiVersion: 1\nprofile:\n  name: used-stack\n  type: techstack\n  title: L\n  depends: []\nstack:\n  layers: [backend]\n');
    registry.add(pShadow, '遮蔽方');
    const pMissing = path.join(os.tmpdir(), 'engine-gui-no-such-dir-' + Date.now());
    registry.add(pMissing, '不可读');

    r = await api(base, 'POST', '/api/stacks/used-stack/remove', { yes: true });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.strictEqual(r.data.ok, true);
    assert.strictEqual(r.data.result.status, 'refused');
    assert.strictEqual(r.data.result.code, 'E-STK-13');
    assert.ok(r.data.result.error.includes('还不能删除 used-stack'), r.data.result.error);
    assert.ok(r.data.result.projects.some((p) => p.id === registry.idForRoot(pActive) && p.why === 'active'));
    assert.ok(r.data.result.warnings.some((w) => w.id === registry.idForRoot(pShadow) && w.why === 'local-shadow'));
    assert.ok(r.data.result.warnings.some((w) => w.id === registry.idForRoot(pMissing) && w.why === 'unreadable'));
    assert.ok(fs.existsSync(path.join(LIB, 'used-stack/profile.yaml')), '拒绝不得动文件');

    // 解除关联后可删
    registry.remove(registry.idForRoot(pActive));
    r = await api(base, 'POST', '/api/stacks/used-stack/remove', { yes: true });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.strictEqual(r.data.result.status, 'removed');
    assert.strictEqual(r.data.result.source, 'official');
    assert.strictEqual(r.data.result.reinstallable, true);
    assert.ok(!fs.existsSync(path.join(LIB, 'used-stack')));
    assert.ok(!JSON.parse(fs.readFileSync(path.join(LIB, 'installed.json'), 'utf8')).stacks['used-stack']);

    // local 成功删除：reinstallable=false
    r = await api(base, 'POST', '/api/stacks/local-gone/remove', { yes: true });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.strictEqual(r.data.result.status, 'removed');
    assert.strictEqual(r.data.result.source, 'local');
    assert.strictEqual(r.data.result.reinstallable, false);
    assert.ok(!fs.existsSync(path.join(LIB, 'local-gone')));
    // official 成功删除
    r = await api(base, 'POST', '/api/stacks/official-gone/remove', { yes: true });
    assert.strictEqual(r.status, 200);
    assert.strictEqual(r.data.result.reinstallable, true);
    // 未知栈 404
    r = await api(base, 'POST', '/api/stacks/ghost-stack/remove', { yes: true });
    assert.strictEqual(r.status, 404);
    assert.ok(r.data.error.includes('技术栈不存在'), r.data.error);
  });
});

// ---------- 6. POST /api/stacks/:name/update ----------

test('POST /api/stacks/:name/update：local 400 / 未装 404 / 更新成功 usedBy / up-to-date / min_engine 400', async () => {
  resetState();
  seedStack('upd-local', { source: 'local', version: '0.1.0' });
  seedStack('upd-stack', { source: 'official', version: '1.0.0', author: 'u' });
  const v2 = mkMarketStack('upd-stack', '2.0.0');
  const v3high = mkMarketStack('upd-stack', '3.0.0', { minEngine: '9.9.9' });
  await withStub([v2], async (stub) => {
    await withServer(async (base) => {
      let r = await api(base, 'POST', '/api/stacks/upd-local/update', {});
      assert.strictEqual(r.status, 400, JSON.stringify(r.data));
      assert.ok(r.data.error.includes('本地自建栈'), r.data.error);
      r = await api(base, 'POST', '/api/stacks/never-installed/update', {});
      assert.strictEqual(r.status, 404);
      assert.ok(r.data.error.includes('还没安装'), r.data.error);

      const proj = mkProjectDir({ ACTIVE_PROFILE: '', ACTIVE_STACKS: 'upd-stack' });
      registry.add(proj, '更新项目');
      r = await api(base, 'POST', '/api/stacks/upd-stack/update', {});
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      assert.strictEqual(r.data.result.status, 'updated');
      assert.strictEqual(r.data.result.from, '1.0.0');
      assert.strictEqual(r.data.result.to, '2.0.0');
      assert.ok(Array.isArray(r.data.result.usedBy) && r.data.result.usedBy.some((p) => p.id === registry.idForRoot(proj)));
      assert.ok(r.data.result.note.includes('个项目在用'), r.data.result.note);
      assert.match(fs.readFileSync(path.join(LIB, 'upd-stack/profile.yaml'), 'utf8'), /version: 2\.0\.0/);

      r = await api(base, 'POST', '/api/stacks/upd-stack/update', {});
      assert.strictEqual(r.status, 200);
      assert.strictEqual(r.data.result.status, 'up-to-date');
      assert.ok(r.data.result.note.includes('已是最新版本'), r.data.result.note);

      // min_engine 不满足
      stub.state.index = mkIndex([v3high]);
      stub.state.files = new Map([...allUrls([v3high])]);
      market._resetIndexCache();
      r = await api(base, 'POST', '/api/stacks/upd-stack/update', {});
      assert.strictEqual(r.status, 400, JSON.stringify(r.data));
      assert.ok(r.data.error.includes('9.9.9') && r.data.error.includes('1.2612.3'), r.data.error);
    });
  });
});

// ---------- 7. 广场端点：列表/缓存/失败/详情/文件预览 ----------

test('GET /api/stack-market*：列表字段与缓存 60s/refresh、502 短句；详情；文件预览与校验失败', async () => {
  resetState();
  seedStack('m-installed', { source: 'official', version: '1.0.0' });
  seedStack('m-old', { source: 'official', version: '1.0.0' });
  seedStack('m-local', { source: 'local', version: '0.1.0' });
  const stacks = [
    mkMarketStack('m-installed', '1.0.0'),
    mkMarketStack('m-old', '2.0.0'),
    mkMarketStack('m-new', '1.0.0', { author: 'newbie' }),
    mkMarketStack('m-high', '1.0.0', { minEngine: '9.9.9' }),
    mkMarketStack('m-unknown', '1.0.0'),
  ];
  await withStub(stacks, async (stub) => {
    await withServer(async (base) => {
      let r = await api(base, 'GET', '/api/stack-market');
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      assert.strictEqual(r.data.source.repo, 'xyztony999/ai-project-engine-stacks');
      assert.strictEqual(r.data.source.base, stub.base);
      assert.ok(r.data.fetchedAt);
      const by = Object.fromEntries(r.data.stacks.map((s) => [s.name, s]));
      assert.strictEqual(by['m-installed'].installed, true);
      assert.strictEqual(by['m-installed'].installedVersion, '1.0.0');
      assert.strictEqual(by['m-installed'].updateAvailable, false);
      assert.strictEqual(by['m-old'].updateAvailable, true);
      assert.strictEqual(by['m-new'].installed, false);
      assert.strictEqual(by['m-new'].author, 'newbie');
      assert.strictEqual(by['m-new'].compatible, true);
      assert.strictEqual(by['m-high'].compatible, false);
      assert.strictEqual(by['m-high'].minEngineVerdict, 'incompatible');
      assert.strictEqual(by['m-unknown'].minEngineVerdict, 'compatible');
      assert.ok(by['m-unknown'].minEngine === null);

      // 缓存 60s：第二次 GET 不再打 stub；?refresh=1 强制重新拉
      const indexCount = () => stub.state.requests.filter((q) => q.url === '/index.json').length;
      const c1 = indexCount();
      await api(base, 'GET', '/api/stack-market');
      assert.strictEqual(indexCount(), c1, '60s 缓存内不重复请求');
      await api(base, 'GET', '/api/stack-market?refresh=1');
      assert.strictEqual(indexCount(), c1 + 1, 'refresh=1 强制刷新');

      // 失败 502 短句（失败不缓存）：500 → fetchFailed
      market._resetIndexCache();
      stub.state.indexStatus = 500;
      r = await api(base, 'GET', '/api/stack-market');
      assert.strictEqual(r.status, 502);
      assert.ok(r.data.error.includes('没连上技术栈广场'), r.data.error);
      // 坏 index → badIndex
      stub.state.indexStatus = 200;
      stub.state.failIndexRaw = '{ broken';
      r = await api(base, 'GET', '/api/stack-market');
      assert.strictEqual(r.status, 502);
      assert.ok(r.data.error.includes('数据格式不对'), r.data.error);
      stub.state.failIndexRaw = null;
      // 恢复正常（失败未缓存）
      r = await api(base, 'GET', '/api/stack-market');
      assert.strictEqual(r.status, 200);

      // 详情
      r = await api(base, 'GET', '/api/stack-market/m-old');
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      const st = r.data.stack;
      assert.strictEqual(st.name, 'm-old');
      assert.strictEqual(st.path, 'stacks/m-old');
      assert.strictEqual(st.repoUrl, 'https://github.com/xyztony999/ai-project-engine-stacks/tree/main/stacks/m-old');
      assert.strictEqual(st.installed, true);
      assert.strictEqual(st.installedVersion, '1.0.0');
      assert.strictEqual(st.updateAvailable, true);
      assert.strictEqual(st.compatible, true);
      assert.ok(Array.isArray(st.files) && st.files.every((f) => typeof f.path === 'string' && typeof f.size === 'number'));
      assert.ok(st.files.some((f) => f.path === 'profile.yaml'));
      r = await api(base, 'GET', '/api/stack-market/ghost-stack');
      assert.strictEqual(r.status, 404);
      assert.ok(r.data.error.includes('技术栈广场里没有这个技术栈'), r.data.error);

      // 文件预览：.md 渲染；.yaml 原文；不在清单 404；校验坏 502 badPayload；网络失败 502 filePreviewFailed
      r = await api(base, 'GET', `/api/stack-market/m-new/file?path=${encodeURIComponent('rules/rules.md')}`);
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      assert.strictEqual(r.data.result.path, 'rules/rules.md');
      assert.strictEqual(r.data.result.kind, 'markdown');
      assert.strictEqual(r.data.result.raw, '# m-new rules 1.0.0\n');
      assert.ok(r.data.result.html.includes('<h1>'));
      r = await api(base, 'GET', `/api/stack-market/m-new/file?path=${encodeURIComponent('profile.yaml')}`);
      assert.strictEqual(r.status, 200);
      assert.strictEqual(r.data.result.kind, 'raw');
      assert.ok(!('html' in r.data.result));
      assert.ok(r.data.result.raw.includes('name: m-new'));
      r = await api(base, 'GET', `/api/stack-market/m-new/file?path=${encodeURIComponent('not-in-index.md')}`);
      assert.strictEqual(r.status, 404);
      r = await api(base, 'GET', '/api/stack-market/ghost-stack/file?path=profile.yaml');
      assert.strictEqual(r.status, 404);

      const mdUrl = '/stacks/m-new/rules/rules.md';
      stub.state.corrupt.add(mdUrl);
      r = await api(base, 'GET', `/api/stack-market/m-new/file?path=${encodeURIComponent('rules/rules.md')}`);
      assert.strictEqual(r.status, 502, JSON.stringify(r.data));
      assert.ok(r.data.error.includes('校验没通过'), r.data.error);
      stub.state.corrupt.delete(mdUrl);
      stub.state.fileStatus.set(mdUrl, 500);
      r = await api(base, 'GET', `/api/stack-market/m-new/file?path=${encodeURIComponent('rules/rules.md')}`);
      assert.strictEqual(r.status, 502, JSON.stringify(r.data));
      assert.ok(r.data.error.includes('没预览成功'), r.data.error);
    });
  });
});

test('GET /api/stack-market：引擎版本读不到 → minEngineVerdict=unknown、compatible=true、minEngineWarning=true', async () => {
  resetState();
  const er = mkTempEngineRoot({ version: null });
  const s = mkMarketStack('unknown-ver-stack', '1.0.0', { minEngine: '9.9.9' });
  await withStub([s], async () => {
    await withServer(async (base) => {
      try {
        const put = await api(base, 'PUT', '/api/settings', { engineRoot: er });
        assert.strictEqual(put.status, 200, JSON.stringify(put.data));
        const r = await api(base, 'GET', '/api/stack-market?refresh=1');
        assert.strictEqual(r.status, 200, JSON.stringify(r.data));
        const it = r.data.stacks.find((x) => x.name === 'unknown-ver-stack');
        assert.strictEqual(it.minEngineVerdict, 'unknown');
        assert.strictEqual(it.compatible, true);
        assert.strictEqual(it.minEngineWarning, true);
      } finally {
        await api(base, 'PUT', '/api/settings', { engineRoot: null });
      }
    });
  });
});

// ---------- 8. POST /api/stack-market/install ----------

test('POST /api/stack-market/install：成功落 fakeHome 库/幂等/更新；本地同名 400；min_engine 400；404；校验坏 502；坏 index 502', async () => {
  resetState();
  seedStack('local-clash', { source: 'local', version: '0.1.0' });
  const api1 = mkMarketStack('api-stack', '1.0.0');
  const api2 = mkMarketStack('api-stack', '2.0.0');
  const comm = mkMarketStack('comm-stack', '1.0.0', { tier: 'community' });
  const high = mkMarketStack('high-stack', '1.0.0', { minEngine: '9.9.9' });
  const clash = mkMarketStack('local-clash', '1.0.0');
  await withStub([api1, comm, high, clash], async (stub) => {
    await withServer(async (base) => {
      // 安装成功
      let r = await api(base, 'POST', '/api/stack-market/install', { name: 'api-stack' });
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      assert.strictEqual(r.data.result.status, 'installed');
      assert.strictEqual(r.data.result.name, 'api-stack');
      assert.strictEqual(r.data.result.version, '1.0.0');
      assert.ok(r.data.result.note.includes('已安装 api-stack 1.0.0'), r.data.result.note);
      for (const f of api1.entry.files) {
        const buf = fs.readFileSync(path.join(LIB, 'api-stack', f.path));
        assert.strictEqual(sha256(buf), f.sha256);
      }
      assert.strictEqual(JSON.parse(fs.readFileSync(path.join(LIB, 'installed.json'), 'utf8')).stacks['api-stack'].source, 'official');
      // 幂等
      const fileCount = () => stub.state.requests.filter((q) => q.url.startsWith('/stacks/')).length;
      const fc = fileCount();
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'api-stack' });
      assert.strictEqual(r.status, 200);
      assert.strictEqual(r.data.result.status, 'already-installed');
      assert.ok(r.data.result.note.includes('无需重装'), r.data.result.note);
      assert.strictEqual(fileCount(), fc, '已装不重复下载');

      // community source 落库
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'comm-stack' });
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      assert.strictEqual(JSON.parse(fs.readFileSync(path.join(LIB, 'installed.json'), 'utf8')).stacks['comm-stack'].source, 'community');

      // 本地同名 → 400 installNameTaken
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'local-clash' });
      assert.strictEqual(r.status, 400, JSON.stringify(r.data));
      assert.ok(r.data.error.includes('本地栈库已有同名自建栈'), r.data.error);

      // min_engine → 400
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'high-stack' });
      assert.strictEqual(r.status, 400);
      assert.ok(r.data.error.includes('9.9.9') && r.data.error.includes('1.2612.3'), r.data.error);
      assert.ok(!fs.existsSync(path.join(LIB, 'high-stack')));

      // 广场无此栈 → 404
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'no-such-stack' });
      assert.strictEqual(r.status, 404);
      assert.ok(r.data.error.includes('技术栈广场里没有这个技术栈'), r.data.error);

      // 校验坏 → 502 badPayload 无残留
      stub.state.corrupt.add('/stacks/comm-stack/rules/rules.md');
      const comm2 = mkMarketStack('comm-stack', '2.0.0', { tier: 'community' });
      stub.state.index = mkIndex([api1, comm2, high, clash]);
      stub.state.files = new Map([...allUrls([api1, comm2, high, clash])]);
      market._resetIndexCache();
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'comm-stack' });
      assert.strictEqual(r.status, 502, JSON.stringify(r.data));
      assert.ok(r.data.error.includes('校验没通过'), r.data.error);
      assert.ok(!fs.existsSync(path.join(LIB, '.tmp')) || fs.readdirSync(path.join(LIB, '.tmp')).length === 0);
      stub.state.corrupt.delete('/stacks/comm-stack/rules/rules.md');

      // 坏 index → 502 badIndex；index 500 → 502 downloadFailed
      market._resetIndexCache();
      stub.state.failIndexRaw = '{ broken';
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'api-stack' });
      assert.strictEqual(r.status, 502);
      assert.ok(r.data.error.includes('数据格式不对'), r.data.error);
      stub.state.failIndexRaw = null;
      market._resetIndexCache();
      stub.state.indexStatus = 500;
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'api-stack' });
      assert.strictEqual(r.status, 502);
      assert.ok(r.data.error.includes('下载技术栈没成功'), r.data.error);
      stub.state.indexStatus = 200;
      market._resetIndexCache();

      // 更新（安装端点按 installed 状态决定 install/update），带 usedBy
      const proj = mkProjectDir({ ACTIVE_PROFILE: '', ACTIVE_STACKS: 'api-stack' });
      registry.add(proj, '安装更新使用方');
      stub.state.index = mkIndex([api2, comm, high, clash]);
      stub.state.files = new Map([...allUrls([api2, comm, high, clash])]);
      r = await api(base, 'POST', '/api/stack-market/install', { name: 'api-stack' });
      assert.strictEqual(r.status, 200, JSON.stringify(r.data));
      assert.strictEqual(r.data.result.status, 'updated');
      assert.strictEqual(r.data.result.from, '1.0.0');
      assert.strictEqual(r.data.result.version, '2.0.0');
      assert.ok(Array.isArray(r.data.result.usedBy) && r.data.result.usedBy.some((p) => p.id === registry.idForRoot(proj)));
      assert.ok(r.data.result.note.includes('个项目在用'), r.data.result.note);
    });
  });
});

test('installed.json 损坏：GET /api/stacks 降级 local 并带 metaError；写操作 400 E-STK-8', async () => {
  resetState();
  seedStack('broken-meta-stack', { source: 'official', version: '1.0.0' });
  write(path.join(LIB, 'installed.json'), '{ broken');
  await withServer(async (base) => {
    const list = await api(base, 'GET', '/api/stacks');
    assert.strictEqual(list.status, 200, JSON.stringify(list.data));
    assert.ok(list.data.metaError, 'metaError 应暴露');
    const it = list.data.stacks.find((s) => s.name === 'broken-meta-stack');
    assert.strictEqual(it.source, 'local', '读降级为目录扫描 source=local');
    let r = await api(base, 'POST', '/api/stacks', { name: 'new-fail' });
    assert.strictEqual(r.status, 400, JSON.stringify(r.data));
    assert.ok(r.data.error.includes('元数据损坏') || r.data.error.includes('installed.json'), r.data.error);
    r = await api(base, 'POST', '/api/stacks/broken-meta-stack/remove', { yes: true });
    assert.strictEqual(r.status, 400);
  });
});

// ---------- 9. catalog / wizard（含空库 E-WIZ-4）/ docs 树边界 ----------

test('catalog/wizard：本地库栈可选；未知栈 E-WIZ-4；空库 E-WIZ-4 走 stackCheckNoStacks；docs 树不列库内栈', async () => {
  resetState();
  seedStack('wiz-stack', {
    source: 'official',
    author: 'wiz-author',
    extraFiles: {},
  });
  // 把规则文件名改成 wiz-rules.md 以便断言挂载
  const wizDir = path.join(LIB, 'wiz-stack');
  fs.rmSync(path.join(wizDir, 'rules/backend-rules.md'));
  write(path.join(wizDir, 'profile.yaml'), `apiVersion: 1
profile:
  name: wiz-stack
  type: techstack
  title: 向导夹具栈
  depends: []
  author: wiz-author
  version: 1.0.0

stack:
  layers: [backend]

assets:
  rules:
    - rules/wiz-rules.md
`);
  write(path.join(wizDir, 'rules/wiz-rules.md'), '# wiz rule\n');
  setInstalledEntry(LIB, 'wiz-stack', {
    source: 'official', repo: 'xyztony999/ai-project-engine-stacks', version: '1.0.0',
    installedAt: '2026-12-26T00:00:00.000Z', updatedAt: '2026-12-26T00:00:00.000Z', files: store.computeFiles(wizDir),
  });
  await withServer(async (base) => {
    const cat = await api(base, 'GET', '/api/engine/catalog');
    assert.strictEqual(cat.status, 200);
    const w = cat.data.stacks.find((s) => s.name === 'wiz-stack');
    assert.ok(w, JSON.stringify(cat.data.stacks));
    assert.strictEqual(w.origin, 'library');
    assert.strictEqual(w.location, 'library');
    assert.strictEqual(w.source, 'official');
    assert.strictEqual(w.author, 'wiz-author');
    assert.strictEqual(w.version, '1.0.0');
    assert.ok('gitUserName' in cat.data);

    // 向导选本地库栈成功激活并挂载
    const parent = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-wiz-'));
    let r = await api(base, 'POST', '/api/projects/wizard', {
      name: 'wiz-app', title: '向导项目', parentDir: parent, idea: '想法', stacks: ['wiz-stack'],
    });
    assert.strictEqual(r.status, 200, JSON.stringify(r.data));
    assert.strictEqual(r.data.report.status, 'activated');
    const root = r.data.project.root;
    assert.ok(fs.existsSync(path.join(root, '.claude/rules/wiz-rules.md')));
    assert.strictEqual(fs.readFileSync(path.join(root, '.claude/rules/wiz-rules.md'), 'utf8'), '# wiz rule\n');

    // 未知栈（非空库）→ E-WIZ-4 / stackCheckFailed（含可用清单）
    r = await api(base, 'POST', '/api/projects/wizard', { name: 'wiz-app2', parentDir: parent, stacks: ['no-such-stack'] });
    assert.strictEqual(r.status, 400);
    assert.ok(r.data.error.includes('E-WIZ-4'), r.data.error);
    assert.ok(r.data.error.includes('可用：'), r.data.error);

    // docs 树边界（I-3）：项目本地栈照旧列出，本地库栈不出现在项目文档树
    const proj = mkRepo({ active: 'demo' });
    const sfile = path.join(proj, '.claude/settings.json');
    const s = JSON.parse(fs.readFileSync(sfile, 'utf8'));
    s.env.ACTIVE_STACKS = 'stack-a,wiz-stack';
    write(sfile, JSON.stringify(s, null, 2));
    const added = await api(base, 'POST', '/api/projects', { root: proj, note: 'docs 边界' });
    assert.strictEqual(added.status, 200, JSON.stringify(added.data));
    const pid = added.data.project.id;
    const docs = await api(base, 'GET', `/api/projects/${pid}/docs`);
    assert.strictEqual(docs.status, 200);
    const titles = docs.data.result.sections.map((x) => x.title);
    assert.ok(titles.some((t) => t.startsWith('stack-a')), `项目本地栈应列出：${titles}`);
    assert.ok(titles.some((t) => t.startsWith('demo')), `业务 profile 应列出：${titles}`);
    assert.ok(!titles.some((t) => t.includes('wiz-stack')), `本地库栈不应出现在项目文档树：${titles}`);

    // 空库：未装栈也 400，文案走 srv.wizard.stackCheckNoStacks
    for (const nm of fs.readdirSync(LIB)) fs.rmSync(path.join(LIB, nm), { recursive: true, force: true });
    r = await api(base, 'POST', '/api/projects/wizard', { name: 'wiz-app3', parentDir: parent, stacks: ['no-such-stack'] });
    assert.strictEqual(r.status, 400, JSON.stringify(r.data));
    assert.ok(r.data.error.includes('E-WIZ-4'), r.data.error);
    assert.ok(r.data.error.includes('本地栈库还没有安装任何技术栈'), r.data.error);
    assert.ok(!r.data.error.includes('可用：'), r.data.error);
  });
});
