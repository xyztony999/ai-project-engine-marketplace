'use strict';
// stack-market 命令 e2e（D-SM-8/D-SM-10/D-SM-17.2）：本地 node:http stub + 隔离 home/APE_STACKS_DIR。
// 覆盖 search/install（幂等/不降级/--stack-version/E-STK-6）/下载与校验失败（E-STK-11/12）/min_engine（E-STK-14）/
// update（named/all/up-to-date/mixed/不降级/local/legacy）/remove（E-STK-15/E-STK-13/forget/legacy）/恢复日志/非项目 cwd。
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const http = require('node:http');
const crypto = require('node:crypto');
const bin = require('../bin/engine-cli.js');
const store = require('../lib/stack-store');
const market = require('../lib/stack-market');
const registry = require('../../gui/lib/registry');
const { home } = require('./isolate-home');

function writeFile(file, content) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, content);
}

async function runCli(argv) {
  const c = { out: [], err: [] };
  const code = await bin.main(argv, { out: (s) => c.out.push(s), err: (s) => c.err.push(s) });
  return { code, stdout: c.out.join('\n'), stderr: c.err.join('\n') };
}

function sha256(buf) {
  return crypto.createHash('sha256').update(buf).digest('hex');
}

// 生成一个栈的 profile.yaml + 资产与 index 条目
function mkStack(name, version, opts = {}) {
  const tier = opts.tier || 'official';
  const layers = opts.layers || ['backend'];
  const files = {
    'profile.yaml': `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: ${name} 标题
  depends: []
  description: ${name} 的描述
  author: ${opts.author || 'demo-author'}
  maintainers: [${opts.author || 'demo-author'}]
  version: ${version}
  tier: ${tier}

stack:
  layers: [${layers.join(', ')}]
${opts.minEngine ? `  min_engine: ${opts.minEngine}\n` : ''}
assets:
  rules:
    - rules/rules.md
`,
    'rules/rules.md': `# ${name} 规则 ${version}\n`,
  };
  if (!opts.minimal) files['skills/stack-specs/SKILL.md'] = `---\nname: stack-specs\ndescription: t\n---\n# ${name} skill ${version}\n`;
  const list = Object.entries(files).map(([p, content]) => {
    const buf = Buffer.from(content, 'utf8');
    return { path: p, size: buf.length, sha256: sha256(buf) };
  }).sort((a, b) => (a.path < b.path ? -1 : 1));
  const entry = {
    name,
    title: `${name} 标题`,
    description: `${name} 的描述`,
    author: opts.author || 'demo-author',
    maintainers: [opts.author || 'demo-author'],
    version,
    tier,
    apiVersion: 1,
    ...(opts.minEngine ? { minEngine: opts.minEngine } : {}),
    layers,
    requiresEnv: opts.requiresEnv || [],
    path: `stacks/${name}`,
    files: list,
  };
  const urlFiles = new Map();
  for (const [rel, content] of Object.entries(files)) {
    urlFiles.set(`/stacks/${name}/${rel}`, Buffer.from(content, 'utf8'));
  }
  return { entry, files, urlFiles };
}

function mkIndex(stacks) {
  return { schemaVersion: 1, repo: 'xyztony999/ai-project-engine-stacks', stacks: stacks.map((s) => s.entry) };
}

function allFiles(stacks) {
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
    dropUrls: new Set(),
  };
  const server = http.createServer((req, res) => {
    state.requests.push({ method: req.method, url: req.url, headers: req.headers });
    const url = decodeURIComponent(String(req.url || '').split('?')[0]);
    if (state.dropUrls.has(url)) { req.socket.destroy(); return; }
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

async function withMarket(stacks, fn, opts = {}) {
  const lib = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-lib-'));
  const stub = await startStub({ index: opts.index || mkIndex(stacks), files: opts.files || allFiles(stacks) });
  const prev = { dir: process.env.APE_STACKS_DIR, base: process.env.APE_STACKS_BASE_URL, eng: process.env.APE_ENGINE_ROOT };
  process.env.APE_STACKS_DIR = lib;
  process.env.APE_STACKS_BASE_URL = stub.base;
  delete process.env.APE_ENGINE_ROOT;
  market._resetIndexCache();
  try {
    await fn({ lib, stub, base: stub.base, stacks });
  } finally {
    market._resetIndexCache();
    for (const [k, envKey] of [['dir', 'APE_STACKS_DIR'], ['base', 'APE_STACKS_BASE_URL'], ['eng', 'APE_ENGINE_ROOT']]) {
      if (prev[k] === undefined) delete process.env[envKey]; else process.env[envKey] = prev[k];
    }
    await stub.close();
  }
}

const countRequests = (state, pred) => state.requests.filter(pred).length;
const isFileReq = (r) => r.url.startsWith('/stacks/');

test('search：stub 请求头（UA engine-cli / 无 Authorization）、过滤与 minEngineVerdict', async () => {
  const a = mkStack('search-official', '1.0.0', { minEngine: '1.0.0', author: 'alice' });
  const b = mkStack('search-community', '1.2.0', { tier: 'community', minEngine: '9.9.9', author: 'bob', layers: ['frontend'] });
  const c = mkStack('search-plain', '0.5.0', {});
  await withMarket([a, b, c], async ({ stub }) => {
    let r = await runCli(['stack', 'search', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    const out = JSON.parse(r.stdout);
    assert.strictEqual(out.stacks.length, 3);
    const by = Object.fromEntries(out.stacks.map((s) => [s.name, s]));
    assert.strictEqual(by['search-official'].minEngineVerdict, 'compatible');
    assert.strictEqual(by['search-official'].compatible, true);
    assert.strictEqual(by['search-community'].minEngineVerdict, 'incompatible');
    assert.strictEqual(by['search-community'].compatible, false);
    assert.strictEqual(by['search-plain'].minEngineVerdict, 'compatible');
    assert.strictEqual(by['search-official'].installed, false);
    // 引擎版本四段 A.YYMM.C.D 与三段 min_engine 比较（旧三段视同 D=0）
    assert.strictEqual(market.minEngineVerdict('1.2612.3', '1.2612.3.1'), 'compatible');
    assert.strictEqual(market.minEngineVerdict('1.2612.3', '1.2612.3.0'), 'compatible');
    assert.strictEqual(market.minEngineVerdict('1.2612.4', '1.2612.3.9'), 'incompatible');
    assert.strictEqual(market.minEngineVerdict('1.2701.1', '1.2701.1.0'), 'compatible');
    // 请求头：UA engine-cli/<version>、Accept */*、无 Authorization/Cookie
    for (const req of stub.state.requests) {
      assert.match(req.headers['user-agent'], /^engine-cli\/\d+\.\d+\.\d+(?:\.\d+)?$/);
      assert.strictEqual(req.headers.authorization, undefined);
      assert.strictEqual(req.headers.cookie, undefined);
    }
    // 过滤：name/title/description/author/layers
    r = await runCli(['stack', 'search', 'community', '--json']);
    assert.deepStrictEqual(JSON.parse(r.stdout).stacks.map((s) => s.name), ['search-community']);
    r = await runCli(['stack', 'search', 'bob', '--json']);
    assert.deepStrictEqual(JSON.parse(r.stdout).stacks.map((s) => s.name), ['search-community']);
    r = await runCli(['stack', 'search', 'frontend', '--json']);
    assert.deepStrictEqual(JSON.parse(r.stdout).stacks.map((s) => s.name), ['search-community']);
    r = await runCli(['stack', 'search', '不存在关键词', '--json']);
    assert.strictEqual(JSON.parse(r.stdout).stacks.length, 0);
  });
});

test('install：成功落库/逐文件 sha256/installed.json；幂等；--stack-version 与未知栈 E-STK-10；E-STK-6 本地同名', async () => {
  const off = mkStack('demo-official', '1.0.0');
  const comm = mkStack('demo-community', '1.0.0', { tier: 'community' });
  await withMarket([off, comm], async ({ lib, stub }) => {
    // --stack-version 不存在 → E-STK-10 / cli.stack.versionNotFound，退出 3
    let r = await runCli(['stack', 'install', 'demo-official', '--stack-version', '9.9.9', '--json']);
    assert.strictEqual(r.code, 3, r.stderr);
    let j = JSON.parse(r.stdout);
    assert.strictEqual(j.ok, false);
    assert.strictEqual(j.error.code, 'E-STK-10');
    assert.ok(j.error.message.includes('1.0.0') && j.error.message.includes('9.9.9'), j.error.message);
    assert.ok(!fs.existsSync(path.join(lib, 'demo-official')));

    // 未知栈 → E-STK-10 / notInMarket
    r = await runCli(['stack', 'install', 'ghost-stack', '--json']);
    assert.strictEqual(r.code, 3);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.error.code, 'E-STK-10');
    assert.ok(j.error.message.includes('技术栈广场里没有这个技术栈'), j.error.message);

    // 成功安装（official）
    r = await runCli(['stack', 'install', 'demo-official', '--stack-version', '1.0.0', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'installed');
    assert.strictEqual(j.name, 'demo-official');
    assert.strictEqual(j.version, '1.0.0');
    assert.strictEqual(j.source, 'official');
    assert.strictEqual(j.location, 'library');
    assert.strictEqual(j.dir, path.join(lib, 'demo-official'));
    // 目录逐文件内容与 index sha256 一致
    for (const f of off.entry.files) {
      const buf = fs.readFileSync(path.join(lib, 'demo-official', f.path));
      assert.strictEqual(buf.length, f.size);
      assert.strictEqual(sha256(buf), f.sha256);
    }
    const installed = JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8'));
    assert.strictEqual(installed.stacks['demo-official'].source, 'official');
    assert.strictEqual(installed.stacks['demo-official'].repo, 'xyztony999/ai-project-engine-stacks');
    assert.strictEqual(installed.stacks['demo-official'].version, '1.0.0');
    assert.deepStrictEqual(installed.stacks['demo-official'].files, store.normalizeFiles(off.entry.files));

    // 幂等：已装 → already-installed，不再下载文件
    const filesBefore = countRequests(stub.state, isFileReq);
    r = await runCli(['stack', 'install', 'demo-official', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'already-installed');
    assert.strictEqual(j.version, '1.0.0');
    assert.strictEqual(countRequests(stub.state, isFileReq), filesBefore, '已装不重复下载');
    // search 可见 installed/updateAvailable 字段
    r = await runCli(['stack', 'search', 'demo-official', '--json']);
    const se = JSON.parse(r.stdout).stacks.find((s) => s.name === 'demo-official');
    assert.strictEqual(se.installed, true);
    assert.strictEqual(se.installedVersion, '1.0.0');
    assert.strictEqual(se.updateAvailable, false);

    // community 安装 → source community
    r = await runCli(['stack', 'install', 'demo-community', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).source, 'community');
    assert.strictEqual(JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8')).stacks['demo-community'].source, 'community');

    // 本地自建同名：E-STK-6 / cli.stack.installNameTaken（且不下载）
    const lib2 = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-lib2-'));
    const prevDir = process.env.APE_STACKS_DIR;
    process.env.APE_STACKS_DIR = lib2;
    try {
      writeFile(path.join(lib2, 'local-clash/profile.yaml'), 'apiVersion: 1\nprofile:\n  name: local-clash\n  type: techstack\n  title: L\n  depends: []\nstack:\n  layers: [backend]\n');
      store.writeInstalledRaw(lib2, { schemaVersion: 1, stacks: { 'local-clash': { source: 'local', repo: null, version: '0.1.0', installedAt: 't', updatedAt: 't', files: [] } } });
      const filesBefore2 = countRequests(stub.state, isFileReq);
      const clash = mkStack('local-clash', '1.0.0');
      stub.state.index = mkIndex([clash]);
      stub.state.files = new Map([...stub.state.files, ...clash.urlFiles]);
      const rc = await runCli(['stack', 'install', 'local-clash', '--json']);
      assert.strictEqual(rc.code, 3);
      const jc = JSON.parse(rc.stdout);
      assert.strictEqual(jc.error.code, 'E-STK-6');
      assert.ok(jc.error.message.includes('本地栈库已有同名自建栈'), jc.error.message);
      assert.strictEqual(countRequests(stub.state, isFileReq), filesBefore2, '冲突拒绝不下载');
    } finally {
      if (prevDir === undefined) delete process.env.APE_STACKS_DIR; else process.env.APE_STACKS_DIR = prevDir;
    }
  });
});

test('install 失败：404/500/网络断连重试 → E-STK-11；校验和不符与坏 index/穿越/隐藏/超大 → E-STK-12；无残留', async () => {
  const f404 = mkStack('fail-404', '1.0.0');
  const f500 = mkStack('fail-500', '1.0.0');
  const fnet = mkStack('fail-net', '1.0.0');
  const fbad = mkStack('fail-bad', '1.0.0');
  await withMarket([f404, f500, fnet, fbad], async ({ lib, stub }) => {
    // 404：不重试；E-STK-11 退出 2；无残留目录/.tmp
    stub.state.fileStatus.set('/stacks/fail-404/rules/rules.md', 404);
    let r = await runCli(['stack', 'install', 'fail-404', '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    let j = JSON.parse(r.stdout);
    assert.strictEqual(j.ok, false);
    assert.strictEqual(j.error.code, 'E-STK-11');
    assert.ok(j.error.message.includes('下载技术栈没成功'), j.error.message);
    assert.strictEqual(countRequests(stub.state, (q) => q.url === '/stacks/fail-404/rules/rules.md'), 1, '404 不重试');
    assert.ok(!fs.existsSync(path.join(lib, 'fail-404')));
    assert.ok(!fs.existsSync(path.join(lib, '.tmp')) || fs.readdirSync(path.join(lib, '.tmp')).length === 0, '无残留暂存');

    // 500：重试一次（共 2 次）；E-STK-11 退出 2
    stub.state.fileStatus.set('/stacks/fail-500/rules/rules.md', 500);
    r = await runCli(['stack', 'install', 'fail-500', '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-11');
    assert.strictEqual(countRequests(stub.state, (q) => q.url === '/stacks/fail-500/rules/rules.md'), 2, '500 重试一次');

    // 网络断连（fetch reject）：重试一次后 E-STK-11 退出 2；无残留
    stub.state.dropUrls.add('/stacks/fail-net/rules/rules.md');
    r = await runCli(['stack', 'install', 'fail-net', '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-11');
    assert.strictEqual(countRequests(stub.state, (q) => q.url === '/stacks/fail-net/rules/rules.md'), 2, '网络错误重试一次');
    assert.ok(!fs.existsSync(path.join(lib, 'fail-net')));

    // 校验和不符：E-STK-12（重取 index 一次仍不符）退出 2；无残留目录
    stub.state.corrupt.add('/stacks/fail-bad/rules/rules.md');
    const idxBefore = countRequests(stub.state, (q) => q.url === '/index.json');
    r = await runCli(['stack', 'install', 'fail-bad', '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.error.code, 'E-STK-12');
    assert.ok(j.error.message.includes('下载内容校验没通过'), j.error.message);
    assert.ok(countRequests(stub.state, (q) => q.url === '/index.json') > idxBefore, '校验失败后重取 index 一次');
    assert.ok(!fs.existsSync(path.join(lib, 'fail-bad')));
    assert.ok(!fs.readdirSync(path.join(lib, '.tmp') || []).length);
    // 无遗留锁
    assert.ok(!fs.existsSync(path.join(lib, '.lock')));

    // 坏 index：JSON 损坏 / schemaVersion 错 / files 路径穿越 / 隐藏文件 / 超 2MiB → E-STK-12 退出 2
    const cases = [];
    stub.state.failIndexRaw = '{ broken';
    cases.push(['bad-json', () => {}]);
    cases.push(['bad-schema', () => { stub.state.failIndexRaw = null; stub.state.index = { schemaVersion: 2, stacks: [] }; }]);
    cases.push(['traversal', () => {
      const s = mkStack('trav', '1.0.0');
      s.entry.files = [{ path: '../evil.md', size: 1, sha256: 'a'.repeat(64) }];
      stub.state.index = mkIndex([s]);
    }]);
    cases.push(['hidden', () => {
      const s = mkStack('hidden-one', '1.0.0');
      s.entry.files.push({ path: '.hidden.md', size: 1, sha256: 'a'.repeat(64) });
      stub.state.index = mkIndex([s]);
    }]);
    cases.push(['oversize', () => {
      const s = mkStack('big-one', '1.0.0');
      s.entry.files.push({ path: 'rules/big.md', size: store.MAX_FILE_BYTES + 1, sha256: 'a'.repeat(64) });
      stub.state.index = mkIndex([s]);
    }]);
    for (const [label, mutate] of cases) {
      if (label !== 'bad-json') mutate();
      const target = label === 'traversal' ? 'trav' : label === 'hidden' ? 'hidden-one' : label === 'oversize' ? 'big-one' : 'any-stack';
      const rr = await runCli(['stack', 'install', target, '--json']);
      assert.strictEqual(rr.code, 2, `${label}: ${rr.stdout}${rr.stderr}`);
      const jj = JSON.parse(rr.stdout);
      assert.strictEqual(jj.error.code, 'E-STK-12', `${label}: ${jj.error.message}`);
      assert.ok(!fs.existsSync(path.join(lib, target)));
    }

    // index 500：重试一次后 E-STK-11；index 404：不重试 E-STK-11
    stub.state.failIndexRaw = null;
    stub.state.index = mkIndex([f404]);
    stub.state.indexStatus = 500;
    const before500 = countRequests(stub.state, (q) => q.url === '/index.json');
    r = await runCli(['stack', 'install', 'fail-404', '--json']);
    assert.strictEqual(r.code, 2);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-11');
    assert.strictEqual(countRequests(stub.state, (q) => q.url === '/index.json') - before500, 2);
    stub.state.indexStatus = 404;
    const before404 = countRequests(stub.state, (q) => q.url === '/index.json');
    r = await runCli(['stack', 'install', 'fail-404', '--json']);
    assert.strictEqual(r.code, 2);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-11');
    assert.strictEqual(countRequests(stub.state, (q) => q.url === '/index.json') - before404, 1);
  });
});

test('min_engine：不满足 → E-STK-14 退出 2；读不到当前引擎版本 → 允许安装并带 W-STK-MINENGINE 警告', async () => {
  const high = mkStack('need-new-engine', '1.0.0', { minEngine: '9.9.9' });
  await withMarket([high], async ({ lib }) => {
    let r = await runCli(['stack', 'install', 'need-new-engine', '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    const j = JSON.parse(r.stdout);
    assert.strictEqual(j.error.code, 'E-STK-14');
    assert.ok(j.error.message.includes('9.9.9') && j.error.message.includes('1.2612.3'), j.error.message);
    assert.ok(!fs.existsSync(path.join(lib, 'need-new-engine')));

    // 当前引擎版本读不到：APE_ENGINE_ROOT 指向只有 manifest（无 engine.version）的目录 → unknown 跳过限制
    const fakeEngine = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-no-ver-'));
    writeFile(path.join(fakeEngine, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'no-ver' } }));
    process.env.APE_ENGINE_ROOT = fakeEngine;
    try {
      r = await runCli(['stack', 'install', 'need-new-engine', '--json']);
      assert.strictEqual(r.code, 0, r.stderr);
      const ok = JSON.parse(r.stdout);
      assert.strictEqual(ok.status, 'installed');
      assert.ok(Array.isArray(ok.warnings));
      assert.ok(ok.warnings.some((w) => w.code === 'W-STK-MINENGINE' && w.message.includes('读不到当前引擎版本')), JSON.stringify(ok.warnings));
    } finally {
      delete process.env.APE_ENGINE_ROOT;
    }
  });
});

test('update：named 更新/up-to-date/不降级/usedBy；all 的 updated/up-to-date/mixed；local/legacy/未装错误', async () => {
  const upd1 = mkStack('upd-stack', '1.0.0');
  const upd2 = mkStack('upd-stack', '2.0.0', { minimal: true }); // v2 不再带 skills 文件 → 旧文件应消失
  const stay = mkStack('stay-stack', '1.0.0');
  await withMarket([upd1, stay], async ({ lib, stub }) => {
    // 安装 upd v1 + stay v1
    let r = await runCli(['stack', 'install', 'upd-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    r = await runCli(['stack', 'install', 'stay-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);

    // 无更新：update --json → up-to-date
    r = await runCli(['stack', 'update', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    let j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'up-to-date');
    assert.ok(Array.isArray(j.results) && j.results.every((x) => x.status === 'up-to-date'));

    // 关联项目（registry）：更新 upd 时带 usedBy；安装 v2 后更新
    const proj = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-proj-'));
    writeFile(path.join(proj, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: 'upd-stack' } }));
    writeFile(path.join(proj, 'CLAUDE.md'), '# p\n');
    registry.add(proj, '更新使用方');

    stub.state.index = mkIndex([upd2, stay]);
    stub.state.files = new Map([...allFiles([upd2, stay])]);
    r = await runCli(['stack', 'update', 'upd-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'updated');
    assert.strictEqual(j.from, '1.0.0');
    assert.strictEqual(j.to, '2.0.0');
    assert.ok(Array.isArray(j.usedBy) && j.usedBy.some((p) => p.id === registry.idForRoot(proj)), JSON.stringify(j.usedBy));
    // 磁盘替换：v2 内容、v1 的 skills 文件不残留
    assert.match(fs.readFileSync(path.join(lib, 'upd-stack/profile.yaml'), 'utf8'), /version: 2\.0\.0/);
    assert.ok(!fs.existsSync(path.join(lib, 'upd-stack/skills/stack-specs/SKILL.md')), '更新后旧文件不残留');
    assert.strictEqual(JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8')).stacks['upd-stack'].version, '2.0.0');

    // 已最新 → up-to-date
    r = await runCli(['stack', 'update', 'upd-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'up-to-date');
    assert.strictEqual(j.version, '2.0.0');

    // 不降级：index 回退到 1.0.0 → install 得 already-installed，update 得 up-to-date，磁盘保持 v2
    stub.state.index = mkIndex([upd1, stay]);
    stub.state.files = new Map([...allFiles([upd1, stay])]);
    r = await runCli(['stack', 'install', 'upd-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).status, 'already-installed');
    r = await runCli(['stack', 'update', 'upd-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).status, 'up-to-date');
    assert.match(fs.readFileSync(path.join(lib, 'upd-stack/profile.yaml'), 'utf8'), /version: 2\.0\.0/);

    // all：把 upd 升到 3.0.0、stay 升到 2.0.0 → 全部更新 status=updated
    const upd3 = mkStack('upd-stack', '3.0.0', { minimal: true });
    const stay2 = mkStack('stay-stack', '2.0.0');
    stub.state.index = mkIndex([upd3, stay2]);
    stub.state.files = new Map([...allFiles([upd3, stay2])]);
    r = await runCli(['stack', 'update', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'updated');
    assert.deepStrictEqual(j.results.map((x) => [x.name, x.status]), [['stay-stack', 'updated'], ['upd-stack', 'updated']]);

    // 再升 upd 到 4.0.0 而 stay 保持 2.0.0，并加入本地自建栈 → mixed（updated + up-to-date + skipped local）
    const upd4 = mkStack('upd-stack', '4.0.0', { minimal: true });
    stub.state.index = mkIndex([upd4, stay2]);
    stub.state.files = new Map([...allFiles([upd4, stay2])]);
    r = await runCli(['stack', 'scaffold', 'my-local', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    r = await runCli(['stack', 'update', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'mixed');
    const by = Object.fromEntries(j.results.map((x) => [x.name, x]));
    assert.strictEqual(by['upd-stack'].status, 'updated');
    assert.strictEqual(by['stay-stack'].status, 'up-to-date');
    assert.strictEqual(by['my-local'].status, 'skipped');
    assert.strictEqual(by['my-local'].reason, 'local');

    // 指定 local → E-STK-4 / notManaged；指定未装 → E-STK-7；指定 legacy → E-STK-4 / legacyReadOnly
    r = await runCli(['stack', 'update', 'my-local', '--json']);
    assert.strictEqual(r.code, 3);
    let e = JSON.parse(r.stdout).error;
    assert.strictEqual(e.code, 'E-STK-4');
    assert.ok(e.message.includes('本地自建栈'), e.message);
    r = await runCli(['stack', 'update', 'not-installed-stack', '--json']);
    assert.strictEqual(r.code, 3);
    e = JSON.parse(r.stdout).error;
    assert.strictEqual(e.code, 'E-STK-7');
    assert.ok(e.message.includes('本地栈库没有这个技术栈'), e.message);
    const fakeEngine = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-legacy-upd-'));
    writeFile(path.join(fakeEngine, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'er', version: '1.2612.3' } }));
    writeFile(path.join(fakeEngine, 'profiles/legacy-upd/profile.yaml'), 'apiVersion: 1\nprofile:\n  name: legacy-upd\n  type: techstack\n  title: L\n  depends: []\nstack:\n  layers: [backend]\n');
    process.env.APE_ENGINE_ROOT = fakeEngine;
    try {
      r = await runCli(['stack', 'update', 'legacy-upd', '--json']);
      assert.strictEqual(r.code, 3);
      e = JSON.parse(r.stdout).error;
      assert.strictEqual(e.code, 'E-STK-4');
      assert.ok(e.message.includes('旧版内置栈'), e.message);
    } finally {
      delete process.env.APE_ENGINE_ROOT;
    }
  });
});

test('remove 命令（stack-market 视角）：缺 --yes E-STK-15；registry+--root 关联 refused；成功真删；legacy；forget 别名', async () => {
  const s = mkStack('rm-stack', '1.0.0');
  await withMarket([s], async ({ lib }) => {
    let r = await runCli(['stack', 'install', 'rm-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    // 缺 --yes
    r = await runCli(['stack', 'remove', 'rm-stack', '--json']);
    assert.strictEqual(r.code, 3);
    assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-15');
    // 关联拒绝：registry 项目 + --root 项目
    const pReg = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-reg-'));
    writeFile(path.join(pReg, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: 'rm-stack' } }));
    writeFile(path.join(pReg, 'CLAUDE.md'), '# p\n');
    registry.add(pReg, '注册项目');
    const pRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-root-'));
    writeFile(path.join(pRoot, '.claude/settings.json'), JSON.stringify({ env: { ACTIVE_PROFILE: '', ACTIVE_STACKS: 'rm-stack' } }));
    writeFile(path.join(pRoot, 'CLAUDE.md'), '# p\n');
    r = await runCli(['stack', 'remove', 'rm-stack', '--yes', '--root', pRoot, '--json']);
    assert.strictEqual(r.code, 2, r.stderr);
    let j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'refused');
    assert.strictEqual(j.code, 'E-STK-13');
    const ids = j.projects.map((p) => p.id);
    assert.ok(ids.includes(registry.idForRoot(pReg)));
    assert.ok(ids.includes(registry.idForRoot(pRoot)));
    assert.ok(j.projects.every((p) => p.why));
    assert.ok(fs.existsSync(path.join(lib, 'rm-stack/profile.yaml')));
    // 解除注册后成功删除
    registry.remove(registry.idForRoot(pReg));
    r = await runCli(['stack', 'remove', 'rm-stack', '--yes', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'removed');
    assert.ok(!fs.existsSync(path.join(lib, 'rm-stack')));
    assert.ok(!(JSON.parse(fs.readFileSync(path.join(lib, 'installed.json'), 'utf8')).stacks['rm-stack']));

    // forget 弃用别名 + legacy
    r = await runCli(['stack', 'install', 'rm-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    r = await runCli(['stack', 'forget', 'rm-stack', '--yes', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    j = JSON.parse(r.stdout);
    assert.strictEqual(j.status, 'removed');
    assert.strictEqual(j.deprecated, true);

    const fakeEngine = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-legacy-rm-'));
    writeFile(path.join(fakeEngine, 'engine-manifest.json'), JSON.stringify({ apiVersion: 1, engine: { name: 'er', version: '1.2612.3' } }));
    writeFile(path.join(fakeEngine, 'profiles/legacy-rm/profile.yaml'), 'apiVersion: 1\nprofile:\n  name: legacy-rm\n  type: techstack\n  title: L\n  depends: []\nstack:\n  layers: [backend]\n');
    process.env.APE_ENGINE_ROOT = fakeEngine;
    try {
      r = await runCli(['stack', 'remove', 'legacy-rm', '--yes', '--json']);
      assert.strictEqual(r.code, 3);
      assert.strictEqual(JSON.parse(r.stdout).error.code, 'E-STK-4');
      assert.ok(fs.existsSync(path.join(fakeEngine, 'profiles/legacy-rm/profile.yaml')));
    } finally {
      delete process.env.APE_ENGINE_ROOT;
    }
  });
});

test('安装时先执行崩溃恢复：预置 staging 残留 → CLI 退出 0 且恢复日志有记录', async () => {
  const s = mkStack('recover-stack', '1.0.0');
  await withMarket([s], async ({ lib }) => {
    const marker = {
      schemaVersion: 1, name: 'ghost-stack', hadOld: false, oldDir: null,
      new: { source: 'official', repo: 'xyztony999/ai-project-engine-stacks', version: '1.0.0', installedAt: 't', updatedAt: 't', files: [] },
      oldVersion: null, pid: 99999, ts: '2026-12-26T00:00:00.000Z',
    };
    writeFile(path.join(lib, '.staging', 'new-ghost-stack.json'), JSON.stringify(marker, null, 2));
    const r = await runCli(['stack', 'install', 'recover-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stderr);
    const j = JSON.parse(r.stdout);
    assert.ok(j.recovery && Array.isArray(j.recovery.actions));
    assert.ok(j.recovery.actions.some((a) => a.action === 'remove-marker' && a.name === 'ghost-stack'), JSON.stringify(j.recovery));
    assert.ok(!fs.existsSync(path.join(lib, '.staging/new-ghost-stack.json')), '残留标记已清');
  });
});

test('非项目 cwd、不带 --root：search/install/update/remove 可正常运行', async () => {
  const s = mkStack('cwd-market-stack', '1.0.0');
  await withMarket([s], async () => {
    const cwd = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-cwd-'));
    const prevCwd = process.cwd();
    try {
      process.chdir(cwd);
      let r = await runCli(['stack', 'search', 'cwd-market', '--json']);
      assert.strictEqual(r.code, 0, r.stderr);
      assert.strictEqual(JSON.parse(r.stdout).stacks.length, 1);
      r = await runCli(['stack', 'install', 'cwd-market-stack', '--json']);
      assert.strictEqual(r.code, 0, r.stderr);
      assert.strictEqual(JSON.parse(r.stdout).status, 'installed');
      r = await runCli(['stack', 'update', 'cwd-market-stack', '--json']);
      assert.strictEqual(r.code, 0, r.stderr);
      assert.strictEqual(JSON.parse(r.stdout).status, 'up-to-date');
      r = await runCli(['stack', 'remove', 'cwd-market-stack', '--yes', '--json']);
      assert.strictEqual(r.code, 0, r.stderr);
      assert.strictEqual(JSON.parse(r.stdout).status, 'removed');
    } finally {
      process.chdir(prevCwd);
    }
  });
});

test('代理：环境代理下载/安装、NO_PROXY 与 Windows 系统代理串解析', async () => {
  const envKeys = [
    'HTTPS_PROXY', 'https_proxy', 'HTTP_PROXY', 'http_proxy', 'ALL_PROXY', 'all_proxy', 'NO_PROXY', 'no_proxy',
    'APE_STACKS_DIR', 'APE_STACKS_BASE_URL', 'APE_ENGINE_ROOT',
  ];
  const saved = new Map(envKeys.map((k) => [k, process.env[k]]));
  const stack = mkStack('proxy-stack', '1.0.0');
  const index = mkIndex([stack]);
  const files = allFiles([stack]);
  const requests = [];
  const proxyServer = http.createServer((req, res) => {
    requests.push({ method: req.method, url: req.url, headers: req.headers });
    let u;
    try { u = new URL(req.url); } catch { res.writeHead(400); return res.end('bad proxy url'); }
    const pathname = decodeURIComponent(u.pathname);
    if (pathname === '/index.json') { res.writeHead(200, { 'Content-Type': 'application/json' }); return res.end(JSON.stringify(index)); }
    const file = files.get(pathname);
    if (!file) { res.writeHead(404); return res.end('not found'); }
    res.writeHead(200);
    res.end(file);
  });
  await new Promise((resolve) => proxyServer.listen(0, '127.0.0.1', resolve));
  const proxyPort = proxyServer.address().port;
  const lib = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-proxy-'));
  try {
    for (const k of envKeys) delete process.env[k];
    process.env.APE_STACKS_DIR = lib;
    process.env.APE_STACKS_BASE_URL = 'http://market.invalid';
    // 非回环目标 + 带认证的本地 HTTP 代理：请求必须走代理（目标域名不可解析，直连必失败）
    process.env.HTTP_PROXY = `http://proxy-user:proxy-pass@127.0.0.1:${proxyPort}`;
    process.env.NO_PROXY = '';
    market._resetIndexCache();
    market._resetProxyCache();

    let r = await runCli(['stack', 'search', 'proxy-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stdout + r.stderr);
    let j = JSON.parse(r.stdout);
    assert.deepStrictEqual(j.stacks.map((x) => x.name), ['proxy-stack']);
    assert.strictEqual(j.base, 'http://market.invalid');
    assert.ok(requests.some((q) => q.url === 'http://market.invalid/index.json'), JSON.stringify(requests.map((q) => q.url)));

    r = await runCli(['stack', 'install', 'proxy-stack', '--json']);
    assert.strictEqual(r.code, 0, r.stdout + r.stderr);
    assert.strictEqual(JSON.parse(r.stdout).status, 'installed');
    assert.match(fs.readFileSync(path.join(lib, 'proxy-stack/profile.yaml'), 'utf8'), /name: proxy-stack/);
    assert.ok(requests.some((q) => q.url === 'http://market.invalid/stacks/proxy-stack/profile.yaml'));
    const expectedAuth = `Basic ${Buffer.from('proxy-user:proxy-pass').toString('base64')}`;
    assert.ok(requests.some((q) => q.headers['proxy-authorization'] === expectedAuth));
    for (const q of requests) {
      assert.ok(!('authorization' in q.headers), '不向目标/代理泄露 Authorization');
      assert.ok(!('cookie' in q.headers), '不带 Cookie');
    }

    // 代理选择规则：HTTPS/HTTP 环境变量分离、回环直连、NO_PROXY（域名/后缀/端口）
    process.env.HTTPS_PROXY = 'http://127.0.0.1:18080';
    process.env.HTTP_PROXY = 'http://127.0.0.1:18081';
    process.env.NO_PROXY = 'localhost,127.0.0.1,.internal.test,registry.test:8443';
    const httpsProxy = market._resolveProxyForUrl('https://raw.githubusercontent.com/xyztony999/ai-project-engine-stacks/main/index.json');
    assert.strictEqual(httpsProxy.proxy.hostname, '127.0.0.1');
    assert.strictEqual(httpsProxy.proxy.port, 18080);
    const httpProxy = market._resolveProxyForUrl('http://example.com/a');
    assert.strictEqual(httpProxy.proxy.port, 18081);
    assert.strictEqual(market._resolveProxyForUrl('http://127.0.0.1:47730/').proxy, null);
    assert.strictEqual(market._resolveProxyForUrl('http://api.internal.test/x').reason, 'no_proxy');
    assert.strictEqual(market._resolveProxyForUrl('http://registry.test:8443/x').proxy, null);
    assert.strictEqual(market._resolveProxyForUrl('http://registry.test:9000/x').proxy.port, 18081);

    // Windows 系统代理 ProxyServer 串（单地址 / 按协议分列）
    assert.strictEqual(market._selectWindowsProxyUrl('127.0.0.1:10808', 'https:'), 'http://127.0.0.1:10808');
    assert.strictEqual(market._selectWindowsProxyUrl('http=127.0.0.1:8080;https=127.0.0.1:8443', 'https:'), 'http://127.0.0.1:8443');
    assert.strictEqual(market._selectWindowsProxyUrl('http=127.0.0.1:8080;https=127.0.0.1:8443', 'http:'), 'http://127.0.0.1:8080');
    assert.strictEqual(market._selectWindowsProxyUrl('', 'https:'), '');
  } finally {
    for (const k of envKeys) {
      if (saved.get(k) === undefined) delete process.env[k]; else process.env[k] = saved.get(k);
    }
    market._resetIndexCache();
    market._resetProxyCache();
    await new Promise((resolve) => proxyServer.close(resolve));
  }
});
