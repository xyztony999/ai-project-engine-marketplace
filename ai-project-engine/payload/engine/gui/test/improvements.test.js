'use strict';
// engine-gui-improvements 测试（02 §7）：scaffold/pipeline/fixes/history 单测 + wizard/doc/fix/pipeline e2e。
// e2e 沿用 gui.test.js 手法：fakeHome 重定向（注册表与历史均落临时目录），引擎走真仓自动探测。
// 📎 全文级参考实现声明（react-vite-web 栈实名）：断言中的栈名为本地栈库夹具栈的实名依赖（测试对象本身，由隔离家目录 .ai-project-engine/stacks 播种），按 C-09 文件级声明约定放行。

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

// 本地用户栈库 fixture（D-SM-17.3）：catalog 与孵化向导的栈来源（不再依赖引擎仓 profiles/）
const fixtureStack = (name, layer) => {
  const dir = path.join(fakeHome, '.ai-project-engine', 'stacks', name);
  fs.mkdirSync(path.join(dir, 'rules'), { recursive: true });
  fs.writeFileSync(path.join(dir, 'profile.yaml'), `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: ${name} fixture
  depends: []
  description: ${name} 测试夹具
  author: fixture-author
  maintainers: [fixture-author]
  version: 1.0.0

stack:
  layers: [${layer}]

assets:
  rules:
    - rules/${layer}-rules.md
`);
  fs.writeFileSync(path.join(dir, 'rules', `${layer}-rules.md`), `# ${layer} rules fixture\n`);
};
fixtureStack('react-vite-web', 'frontend');
fixtureStack('vue3-engine', 'frontend');

const { createServer } = require('../server.js');
const scaffold = require('../lib/scaffold.js');
const pipelineLib = require('../lib/pipeline.js');
const history = require('../lib/history.js');
const fixes = require('../lib/fixes.js');
const engineLib = require('../lib/engine.js');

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

// ---------- scaffold 单测 ----------

test('scaffold：骨架完整性 + 幂等 + 名字校验', () => {
  const parent = fs.mkdtempSync(path.join(os.tmpdir(), 'wiz-parent-'));
  const target = path.join(parent, 'demo-app');
  const r = scaffold.scaffoldProject(target, { name: 'demo-app', title: '演示应用', stacks: ['react-vite-web'], idea: '做个演示' });

  for (const f of ['CLAUDE.md', '.claude/settings.json', 'profiles/demo-app/profile.yaml', 'profiles/demo-app/workspace/INDEX.md', 'profiles/demo-app/workspace/00-architecture/idea.md']) {
    assert.ok(r.files.includes(f), `缺 ${f}`);
  }
  const yamlText = fs.readFileSync(path.join(target, 'profiles/demo-app/profile.yaml'), 'utf8');
  assert.match(yamlText, /name: demo-app/);
  assert.match(yamlText, /depends: \[react-vite-web\]/);
  assert.ok(!yamlText.includes('undefined'), 'stages 映射不得产生 undefined');

  // 幂等：空目录重跑成功；非空目录 → E-WIZ-1
  assert.throws(() => scaffold.scaffoldProject(target, { name: 'demo-app', stacks: [] }), (e) => e.code === 'E-WIZ-1');
  // 名字校验
  assert.throws(() => scaffold.scaffoldProject(path.join(parent, 'Bad_Name'), { name: 'Bad_Name', stacks: [] }), (e) => e.code === 'E-WIZ-2');
  assert.strictEqual(scaffold.validName('a'), false); // 至少 2 字符
  assert.strictEqual(scaffold.validName('ab'), true);
});

// ---------- pipeline 单测 ----------

test('pipeline：解析/当前阶段/命令映射/降级', () => {
  const idx = scaffold.scaffoldProject(path.join(fs.mkdtempSync(path.join(os.tmpdir(), 'wp-')), 'p1'), { name: 'p1', stacks: [] });
  const text = fs.readFileSync(path.join(idx.target, 'profiles/p1/workspace/INDEX.md'), 'utf8');
  const fresh = pipelineLib.parsePipeline(text);
  assert.strictEqual(fresh.current, 'design');
  assert.strictEqual(fresh.nextCommand, '/design');
  assert.strictEqual(fresh.stages.length, 5);
  assert.ok(fresh.stages.every((s) => s.status === 'pending'));

  // 进行中：requirement complete，其余 todo → design in_progress
  const mid = pipelineLib.parsePipeline(text.replace('requirement:  { status: todo', 'requirement:  { status: complete'));
  assert.strictEqual(mid.stages[0].status, 'in_progress');
  assert.strictEqual(mid.current, 'design');

  // 后端进行 → current=backend, /feature
  const b = pipelineLib.parsePipeline(text
    .replace('requirement:  { status: todo', 'requirement:  { status: complete')
    .replace('api:          { status: todo', 'api:          { status: complete')
    .replace('interaction:  { status: todo', 'interaction:  { status: complete')
    .replace('gate1: { status: pending', 'gate1: { status: pass'));
  assert.strictEqual(b.current, 'backend');
  assert.strictEqual(b.nextCommand, '/feature');

  // 无 INDEX / 坏 yaml / 无 modules 降级
  assert.strictEqual(pipelineLib.parsePipeline(null).reason, 'no-index');
  assert.strictEqual(pipelineLib.parsePipeline('---\nmodules: [未闭合').reason, 'bad-yaml');
  assert.strictEqual(pipelineLib.parsePipeline('---\nfoo: bar\n---\n').reason, 'no-modules');
});

// ---------- history 单测 ----------

test('history：追加/倒序/滚动截断', () => {
  for (let i = 0; i < 12; i++) history.append('abc123def456', { action: 'sync', summary: `s${i}`, result: 'synced', detail: { i } });
  const entries = history.read('abc123def456', 5);
  assert.strictEqual(entries.length, 5);
  assert.strictEqual(entries[0].summary, 's11'); // 倒序，最新在前
  assert.ok(entries.every((e) => e.ts));
  assert.throws(() => history.append('x', { action: 'read' })); // 动作白名单
});

// ---------- fixes 单测（缺 env 重算 + E-07 落盘） ----------

test('fixes：E-07 白名单落盘与 E-FIX 校验', () => {
  const { mkRepo } = require('../../cli/test/helper.js');
  const dir = mkRepo({ active: 'demo' }); // stack-a 需要 BACKEND_ROOT，但 fixture 已配置 → 删掉制造缺失
  const settingsFile = path.join(dir, '.claude', 'settings.json');
  const s = JSON.parse(fs.readFileSync(settingsFile, 'utf8'));
  delete s.env.BACKEND_ROOT;
  fs.writeFileSync(settingsFile, JSON.stringify(s, null, 2));

  const core = require('../../cli/lib/core.js');
  const missing = fixes.missingEnvKeys(core, dir);
  assert.ok(missing.get('stack-a').includes('BACKEND_ROOT'));

  // 未知码
  assert.throws(() => fixes.applyFix(core, dir, { code: 'E-99' }), (e) => e.code === 'E-FIX-1');
  // key 不在缺失清单
  assert.throws(() => fixes.applyFix(core, dir, { code: 'E-07', payload: { key: 'NOTHING', value: 'x' } }), (e) => e.code === 'E-FIX-2');
  // 合法修复：合并写、保留既有键
  const fixed = fixes.applyFix(core, dir, { code: 'E-07', payload: { key: 'BACKEND_ROOT', value: 'D:/x-backend' } });
  assert.match(fixed.note, /BACKEND_ROOT/);
  const after = JSON.parse(fs.readFileSync(settingsFile, 'utf8'));
  assert.strictEqual(after.env.BACKEND_ROOT, 'D:/x-backend');
  assert.strictEqual(after.env.ACTIVE_PROFILE, 'demo'); // 既有键保留
});

// ---------- e2e：向导 / catalog / pipeline / doc 写 / fix / history ----------

test('e2e：向导全链路（建仓→激活→注册→驾驶舱→历史）', async () => {
  await withServer(async (base) => {
    // catalog：真引擎目录
    const cat = await api(base, 'GET', '/api/engine/catalog');
    assert.strictEqual(cat.status, 200);
    const names = cat.data.stacks.map((s) => s.name);
    assert.ok(names.includes('react-vite-web'), `引擎栈目录应含 react-vite-web：${names}`);

    // 非法名字 / 非法父目录
    assert.strictEqual((await api(base, 'POST', '/api/projects/wizard', { name: 'Bad!', parentDir: os.tmpdir() })).data.error.includes('E-WIZ-2'), true);
    assert.strictEqual((await api(base, 'POST', '/api/projects/wizard', { name: 'ok-name', parentDir: 'Z:/no-such-dir' })).data.error.includes('E-WIZ-3'), true);
    // 未知栈
    assert.strictEqual((await api(base, 'POST', '/api/projects/wizard', { name: 'ok-name', parentDir: os.tmpdir(), stacks: ['no-such-stack'] })).data.error.includes('E-WIZ-4'), true);

    // 正向：真栈激活
    const parent = fs.mkdtempSync(path.join(os.tmpdir(), 'wiz-e2e-'));
    const w = await api(base, 'POST', '/api/projects/wizard', {
      name: 'demo-app', title: '演示应用', parentDir: parent, idea: '一个演示想法', note: 'e2e 向导', stacks: ['react-vite-web'],
    });
    assert.strictEqual(w.status, 200, JSON.stringify(w.data));
    assert.strictEqual(w.data.report.status, 'activated');
    assert.strictEqual(w.data.pipeline.current, 'design');
    const target = w.data.project.root;
    assert.ok(fs.existsSync(path.join(target, 'profiles', 'demo-app', 'workspace', 'INDEX.md')));
    assert.ok(fs.existsSync(path.join(target, 'profiles', 'demo-app', 'profile.yaml')));
    assert.match(fs.readFileSync(path.join(target, 'CLAUDE.md'), 'utf8'), /demo-app|演示应用/); // 激活后绑定区被重写

    // 驾驶舱端点
    const p = await api(base, 'GET', `/api/projects/${w.data.project.id}/pipeline`);
    assert.strictEqual(p.data.result.current, 'design');
    assert.strictEqual(p.data.result.nextCommand, '/design');

    // 历史含 wizard 条目
    const h = await api(base, 'GET', `/api/projects/${w.data.project.id}/history`);
    assert.ok(h.data.result.some((e) => e.action === 'wizard' && e.result === 'activated'));

    // 目录占用重试 → E-WIZ-1
    const dup = await api(base, 'POST', '/api/projects/wizard', { name: 'demo-app', parentDir: parent, stacks: [] });
    assert.strictEqual(dup.data.error.includes('E-WIZ-1'), true);
  });
});

test('e2e：文档写（白名单内过 / 三闸拒）+ 历史 + fix 端点', async () => {
  await withServer(async (base) => {
    const { mkRepo } = require('../../cli/test/helper.js');
    const dir = mkRepo({ active: 'demo' });
    const added = await api(base, 'POST', '/api/projects', { root: dir, note: 'doc-fix' });
    const id = added.data.project.id;

    // 白名单内：workspace（fixture 的 workspace 在 profiles/demo/workspace —— 用 profiles/ 前缀）
    const rel = 'profiles/demo/workspace/01-solution/enum-pool.md';
    const save = await api(base, 'PUT', `/api/projects/${id}/doc`, { path: rel, content: '# 新内容 v2\n' });
    assert.strictEqual(save.status, 200, JSON.stringify(save.data));
    const doc = await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent(rel)}`);
    assert.strictEqual(doc.data.result.editable, true);
    assert.match(doc.data.result.html, /新内容 v2/);

    // 三闸：越界（.claude 状态文件）/ 扩展名 / 超限
    assert.match((await api(base, 'PUT', `/api/projects/${id}/doc`, { path: '.claude/settings.json', content: '{}' })).data.error, /E-DOC-1/);
    assert.match((await api(base, 'PUT', `/api/projects/${id}/doc`, { path: `${rel.slice(0, -3)}.json`, content: '{}' })).data.error, /E-DOC-3/);
    assert.match((await api(base, 'PUT', `/api/projects/${id}/doc`, { path: rel, content: 'x'.repeat(512 * 1024 + 10) })).data.error, /E-DOC-2/);

    // doc-edit 入史
    assert.ok((await api(base, 'GET', `/api/projects/${id}/history`)).data.result.some((e) => e.action === 'doc-edit'));

    // fix：制造 E-07 缺失 → 修复 → 复检
    const settingsFile = path.join(dir, '.claude', 'settings.json');
    const s = JSON.parse(fs.readFileSync(settingsFile, 'utf8'));
    delete s.env.BACKEND_ROOT;
    fs.writeFileSync(settingsFile, JSON.stringify(s, null, 2));
    const fix = await api(base, 'POST', `/api/projects/${id}/fix`, { code: 'E-07', payload: { key: 'BACKEND_ROOT', value: '/tmp/b' } });
    assert.strictEqual(fix.status, 200, JSON.stringify(fix.data));
    assert.match(fix.data.result.fixed.note, /BACKEND_ROOT/);
    assert.strictEqual(fix.data.result.report.verdict !== undefined, true); // 复检报告返回
    assert.ok((await api(base, 'GET', `/api/projects/${id}/history`)).data.result.some((e) => e.action === 'fix'));
  });
});

test('e2e：settings 双新键（theme/onboarded）+ 首启向导标记', async () => {
  await withServer(async (base) => {
    // 初始：默认 dark / onboarded false
    const s0 = (await api(base, 'GET', '/api/settings')).data.settings;
    assert.strictEqual(s0.theme, 'dark');
    assert.strictEqual(s0.onboarded, false);
    // 非法值拒绝
    assert.match((await api(base, 'PUT', '/api/settings', { theme: 'pink' })).data.error, /theme/);
    assert.match((await api(base, 'PUT', '/api/settings', { onboarded: 'yes' })).data.error, /onboarded/);
    // 合法写入 + 保留既有键（engineRoot 不丢）
    const s1 = await api(base, 'PUT', '/api/settings', { theme: 'light', onboarded: true });
    assert.strictEqual(s1.data.settings.theme, 'light');
    assert.strictEqual(s1.data.settings.onboarded, true);
    const s2 = (await api(base, 'GET', '/api/settings')).data.settings;
    assert.strictEqual(s2.theme, 'light');
    assert.strictEqual(s2.onboarded, true);
  });
});

// ---------- 技术栈管理（engine-gui-stacks） ----------

test('stack-scaffold：骨架/槽位化（零专名）/校验（落本地栈库根）', () => {
  const ss = require('../lib/stack-scaffold.js');
  const engineRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'eng-'));
  const req = ss.normalizeRequest({ name: 'demo-stack', title: '演示栈', layers: ['frontend'], requiresEnv: ['DEMO_ROOT'], author: 'demo-author' });
  const sc = ss.scaffoldStack(engineRoot, req);
  assert.strictEqual(sc.dir, path.join(engineRoot, 'demo-stack'), '骨架应落 baseDir/<name>（本地栈库布局）');
  for (const f of ['profile.yaml', 'rules/frontend-rules.md', 'skills/stack-specs/SKILL.md']) {
    assert.ok(sc.files.includes(f), `缺 ${f}`);
  }
  // 槽位化断言：资产模板正文零栈专名（profile.yaml 的 name 字段是合法标识，C-02 要求一致）
  for (const f of sc.files.filter((x) => x !== 'profile.yaml')) {
    const text = fs.readFileSync(path.join(sc.dir, f), 'utf8');
    assert.ok(!text.includes('demo-stack'), `${f} 含栈专名（违反 D-S5）`);
  }
  const yamlText = fs.readFileSync(path.join(sc.dir, 'profile.yaml'), 'utf8');
  assert.match(yamlText, /requires_env: \[DEMO_ROOT\]/);
  assert.match(yamlText, /version: 0\.1\.0/);
  assert.match(yamlText, /author: demo-author/);
  // 校验分支（E-STK-1 走 t('srv.stackScaffold.nameTaken')）
  assert.throws(() => ss.normalizeRequest({ name: 'Bad!' }), (e) => e.code === 'E-STK-2');
  assert.throws(() => ss.normalizeRequest({ name: 'ok-name', layers: ['db'] }), (e) => e.code === 'E-STK-3');
  assert.throws(() => ss.normalizeRequest({ name: 'ok-name', requiresEnv: ['bad-env'] }), (e) => e.code === 'E-STK-3');
  assert.throws(() => ss.scaffoldStack(engineRoot, ss.normalizeRequest({ name: 'demo-stack' })), (e) => e.code === 'E-STK-1' && e.message.includes('本地栈库已存在同名栈'));
  // 新建即 check PASS（库上下文：临时根当作本地栈库）
  const core = require('../../cli/lib/core.js');
  const prevDir = process.env.APE_STACKS_DIR;
  process.env.APE_STACKS_DIR = engineRoot;
  try {
    const req2 = ss.normalizeRequest({ name: 'demo-stack2', layers: ['backend', 'frontend'] });
    ss.scaffoldStack(engineRoot, req2);
    const chk = core.checkProfile(null, req2.name, { library: true });
    assert.strictEqual(chk.verdict, 'PASS', JSON.stringify(chk.checks.filter((c) => c.status !== 'pass')));
  } finally {
    if (prevDir === undefined) delete process.env.APE_STACKS_DIR; else process.env.APE_STACKS_DIR = prevDir;
  }
});

test('e2e：stacks 清单/详情/新建错误分支（本地库 fixture，只读不落盘）', async () => {
  await withServer(async (base) => {
    // 清单：本地库 fixture 栈在列（本 server 注册表为空 → usedBy 空数组仍为字段）；engine.stacksDir 指向隔离 home
    const list = await api(base, 'GET', '/api/stacks');
    assert.strictEqual(list.status, 200, JSON.stringify(list.data).slice(0, 200));
    assert.strictEqual(list.data.engine.stacksDir, path.join(fakeHome, '.ai-project-engine', 'stacks'));
    assert.ok(Array.isArray(list.data.missing));
    const names = list.data.stacks.map((s) => s.name);
    assert.ok(names.includes('react-vite-web') && names.includes('vue3-engine'), `fixture 栈应在列：${names}`);
    assert.ok(list.data.stacks.every((s) => Array.isArray(s.usedBy) && s.assets));
    const rv = list.data.stacks.find((s) => s.name === 'react-vite-web');
    assert.strictEqual(rv.location, 'library');
    assert.strictEqual(rv.source, 'local');
    assert.strictEqual(rv.author, 'fixture-author');
    assert.strictEqual(rv.version, '1.0.0');
    assert.strictEqual(rv.editable, true);
    assert.strictEqual(rv.minEngineVerdict, 'compatible');
    // 详情
    const d = await api(base, 'GET', '/api/stacks/react-vite-web');
    assert.strictEqual(d.status, 200);
    assert.ok(d.data.stack.files.some((f) => f.startsWith('profiles/react-vite-web/')));
    assert.strictEqual(d.data.stack.source, 'local');
    assert.strictEqual(d.data.stack.location, 'library');
    assert.strictEqual(d.data.stack.editable, true);
    assert.strictEqual(d.data.stack.dir, path.join(fakeHome, '.ai-project-engine', 'stacks', 'react-vite-web'));
    assert.strictEqual((await api(base, 'GET', '/api/stacks/no-such-stack')).status, 404);
    // 新建错误分支（正向路径会写隔离 home 本地库，由 stack-scaffold 单测覆盖——e2e 不落盘）
    assert.match((await api(base, 'POST', '/api/stacks', { name: 'Bad!' })).data.error, /E-STK-2/);
    const dup = await api(base, 'POST', '/api/stacks', { name: 'react-vite-web' });
    assert.match(dup.data.error, /E-STK-1/);
    assert.ok(dup.data.error.includes('本地栈库已存在同名栈'), dup.data.error);
  });
});
