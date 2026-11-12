'use strict';
// e2e：临时端口起真实 server，fetch 走完 注册→总览→doctor→check→use→off→sync→删除 全链路。
// 注册表指向临时文件（不污染用户 ~/.ai-project-engine）。

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

// 注册表重定向到临时目录（registry 读模块级常量，须在 require 前改 home）
const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-'));
process.env.USERPROFILE = fakeHome; // Windows（os.homedir 优先读 USERPROFILE）
process.env.HOME = fakeHome;        // *nix 兜底

const { createServer } = require('../server.js');
const { mkRepo } = require('../../cli/test/helper.js');

async function withServer(fn) {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  try {
    await fn(base);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
}

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  const data = await res.json();
  return { status: res.status, data };
};

test('全链路：注册 → 总览 → doctor/check → use → off → 移除', async () => {
  await withServer(async (base) => {
    const dir = mkRepo({ active: '' });

    // 坏路径拒绝（非引擎仓）
    const bad = await api(base, 'POST', '/api/projects', { root: os.tmpdir() });
    assert.strictEqual(bad.status, 400);
    assert.ok(bad.data.error.includes('不是引擎仓'));

    // 给 fixture 补一个 engine/cli/package.json（版本回退源；主源=manifest engine.version）
    fs.mkdirSync(path.join(dir, 'engine', 'cli'), { recursive: true });
    fs.writeFileSync(path.join(dir, 'engine', 'cli', 'package.json'), JSON.stringify({ version: '9.9.9' }));
    const added = await api(base, 'POST', '/api/projects', { root: dir, note: 'e2e 演示' });
    assert.strictEqual(added.status, 200);
    const id = added.data.project.id;
    assert.ok(id);

    // 重复注册幂等
    const again = await api(base, 'POST', '/api/projects', { root: dir });
    assert.strictEqual(again.data.project.id, id);

    // 总览
    const overview = await api(base, 'GET', '/api/overview');
    assert.strictEqual(overview.data.projects.length, 1);
    const row = overview.data.projects[0];
    assert.strictEqual(row.active, '');
    assert.strictEqual(row.doctor.verdict, 'PASS');
    assert.strictEqual(row.note, 'e2e 演示');
    assert.strictEqual(row.engineVersion, '0.0.1', '引擎版本主源=engine-manifest engine.version（插件模式项目仓回退 created_with）');

    // doctor
    const doctor = await api(base, 'POST', `/api/projects/${id}/doctor`);
    assert.strictEqual(doctor.data.result.verdict, 'PASS');

    // profiles 清单
    const profiles = await api(base, 'GET', `/api/projects/${id}/profiles`);
    assert.ok(profiles.data.result.profiles.some((p) => p.name === 'demo'));

    // use（无 name → 400）
    assert.strictEqual((await api(base, 'POST', `/api/projects/${id}/use`, {})).status, 400);
    // use 被门禁拒绝（破坏 C-04）→ refused 且报告带 summary/verdict/checks（渲染器同形消费）
    fs.rmSync(path.join(dir, 'profiles/demo/CLAUDE.md'));
    const refused = await api(base, 'POST', `/api/projects/${id}/use`, { name: 'demo' });
    assert.strictEqual(refused.data.result.status, 'refused');
    assert.strictEqual(refused.data.result.verdict, 'FAIL');
    assert.strictEqual(typeof refused.data.result.summary.fail, 'number');
    assert.ok(Array.isArray(refused.data.result.checks));
    fs.writeFileSync(path.join(dir, 'profiles/demo/CLAUDE.md'), '# demo 知识注入\n'); // 还原
    // use demo → activated，总览随动
    const use = await api(base, 'POST', `/api/projects/${id}/use`, { name: 'demo' });
    assert.strictEqual(use.data.result.status, 'activated');
    assert.strictEqual(use.data.result.mountsRaw.length, 2);
    const overview2 = await api(base, 'GET', '/api/overview');
    assert.strictEqual(overview2.data.projects[0].active, 'demo');
    assert.deepStrictEqual(overview2.data.projects[0].stacks, ['stack-a']);

    // check（默认激活项）
    const check = await api(base, 'POST', `/api/projects/${id}/check`, {});
    assert.strictEqual(check.data.result.profile.name, 'demo');
    assert.strictEqual(check.data.result.verdict, 'PASS');

    // sync
    const sync = await api(base, 'POST', `/api/projects/${id}/sync`);
    assert.strictEqual(sync.data.result.status, 'synced');

    // off → 纯引擎态
    const off = await api(base, 'POST', `/api/projects/${id}/off`);
    assert.strictEqual(off.data.result.status, 'off');
    const overview3 = await api(base, 'GET', '/api/overview');
    assert.strictEqual(overview3.data.projects[0].active, '');

    // 未知项目 / 未知路由
    assert.strictEqual((await api(base, 'POST', '/api/projects/deadbeef/doctor')).status, 404);
    assert.strictEqual((await api(base, 'GET', '/api/nope')).status, 404);

    // 修改备注（PATCH）
    const patched = await api(base, 'PATCH', `/api/projects/${id}`, { note: '改名了' });
    assert.strictEqual(patched.status, 200);
    assert.strictEqual(patched.data.project.note, '改名了');
    assert.strictEqual((await api(base, 'GET', '/api/overview')).data.projects[0].note, '改名了');
    // 清除备注 + 未知 id 404
    assert.strictEqual((await api(base, 'PATCH', `/api/projects/${id}`, { note: '' })).data.project.note, '');
    assert.strictEqual((await api(base, 'PATCH', '/api/projects/deadbeef0000', { note: 'x' })).status, 404);

    // 移除
    const rm = await api(base, 'DELETE', `/api/projects/${id}`);
    assert.strictEqual(rm.data.removed, true);
    assert.strictEqual((await api(base, 'GET', '/api/overview')).data.projects.length, 0);
  });
});

test('静态页与安全头（engine-gui-vue D-3：有 dist 断言挂载点 / 无 dist 断言降级提示）', async () => {
  await withServer(async (base) => {
    const built = fs.existsSync(path.join(__dirname, '..', 'www-dist', 'index.html'));
    const page = await fetch(base + '/');
    assert.strictEqual(page.status, 200);
    const html = await page.text();
    if (built) assert.ok(html.includes('id="app"'));
    else assert.ok(html.includes('前端尚未构建'));
    // 静态文件不可越界
    const trav = await fetch(base + '/../server.js');
    assert.ok(trav.status === 404 || trav.status === 400);
  });
});

test('mermaid 运行时路由：依赖已装则 200（整 dist 可服务），未装则 404（前端降级）', async () => {
  const mermaidDist = path.join(__dirname, '..', 'node_modules', 'mermaid', 'dist');
  const installed = fs.existsSync(mermaidDist);
  await withServer(async (base) => {
    const res = await fetch(base + '/vendor/mermaid/mermaid.esm.min.mjs');
    assert.strictEqual(res.status, installed ? 200 : 404);
    if (installed) {
      assert.ok((res.headers.get('content-type') || '').includes('javascript'));
      const body = await res.text();
      assert.ok(body.length > 10000, 'mermaid esm 入口体积异常');
      // 子模块（esm 入口按需 import 的兄弟文件）同样可服务
      const sub = await fetch(base + '/vendor/mermaid/mermaid.core.mjs');
      assert.strictEqual(sub.status, 200);
    }
    // 白名单外扩展名 / 越界 → 403
    assert.strictEqual((await fetch(base + '/vendor/mermaid/mermaid.d.ts')).status, 403);
    assert.strictEqual((await fetch(base + encodeURI('/vendor/mermaid/..%2F..%2Fpackage.json'))).status, 403);
  });
});

test('redesign：引擎设置 + 项目改绑 + 组合激活（engine-gui-redesign 02）', async () => {
  await withServer(async (base) => {
    const os = require('node:os');

    // settings：默认自动探测（GUI 所在仓），版本可读
    const s0 = await api(base, 'GET', '/api/settings');
    assert.strictEqual(s0.status, 200);
    assert.strictEqual(s0.data.settings.source, 'auto');
    assert.ok(s0.data.settings.ok);
    assert.ok(s0.data.settings.effectiveRoot);
    assert.ok(s0.data.settings.engineVersion);

    // PUT 非引擎路径 → 400（E-ROOT-2），原值不动
    const bad = await api(base, 'PUT', '/api/settings', { engineRoot: os.tmpdir() });
    assert.strictEqual(bad.status, 400);
    assert.match(bad.data.error, /E-ROOT-2/);
    assert.strictEqual((await api(base, 'GET', '/api/settings')).data.settings.source, 'auto');

    // PUT 手设引擎根（真实引擎仓）→ manual；恢复 null → auto
    const realEngine = s0.data.settings.effectiveRoot;
    const s1 = await api(base, 'PUT', '/api/settings', { engineRoot: realEngine });
    assert.strictEqual(s1.status, 200);
    assert.strictEqual(s1.data.settings.source, 'manual');
    const s2 = await api(base, 'PUT', '/api/settings', { engineRoot: null });
    assert.strictEqual(s2.status, 200);
    assert.strictEqual(s2.data.settings.source, 'auto');

    // 注册 + 改绑（root 变更 id 不变；坏路径 400）
    const dir = mkRepo({ active: '' });
    fs.mkdirSync(path.join(dir, 'engine', 'cli'), { recursive: true });
    fs.writeFileSync(path.join(dir, 'engine', 'cli', 'package.json'), JSON.stringify({ version: '9.9.9' }));
    const id = (await api(base, 'POST', '/api/projects', { root: dir, note: 'redesign e2e' })).data.project.id;
    assert.strictEqual((await api(base, 'PATCH', `/api/projects/${id}`, { root: os.tmpdir() })).status, 400);
    const dir2 = mkRepo({ active: '' });
    const rebind = await api(base, 'PATCH', `/api/projects/${id}`, { root: dir2 });
    assert.strictEqual(rebind.status, 200);
    assert.strictEqual(rebind.data.project.id, id);
    assert.strictEqual(rebind.data.project.root, dir2);
    // 改回 dir1（后续激活断言用）
    assert.strictEqual((await api(base, 'PATCH', `/api/projects/${id}`, { root: dir })).data.project.root, dir);

    // 组合激活：纯栈态
    const act1 = await api(base, 'POST', `/api/projects/${id}/activate`, { business: null, stacks: ['stack-a'] });
    assert.strictEqual(act1.status, 200);
    assert.strictEqual(act1.data.result.status, 'activated');
    assert.strictEqual(act1.data.result.combo.business, null);
    const row1 = (await api(base, 'GET', '/api/overview')).data.projects.find((p) => p.id === id);
    assert.strictEqual(row1.active, '');
    assert.deepStrictEqual(row1.stacks, ['stack-a']);

    // 组合激活：业务 ⊕ 直选（depends 在前去重）
    const act2 = await api(base, 'POST', `/api/projects/${id}/activate`, { business: 'demo', stacks: ['stack-a'] });
    assert.strictEqual(act2.data.result.status, 'activated');
    assert.deepStrictEqual(act2.data.result.chain, ['stack-a', 'demo']);

    // E-CMB 参数族（400）
    assert.match((await api(base, 'POST', `/api/projects/${id}/activate`, { business: null, stacks: [] })).data.error, /E-CMB-4/);
    assert.match((await api(base, 'POST', `/api/projects/${id}/activate`, { business: null, stacks: ['demo'] })).data.error, /E-CMB-2/);
    assert.match((await api(base, 'POST', `/api/projects/${id}/activate`, { business: 'stack-a', stacks: [] })).data.error, /E-CMB-1/);

    // profiles 扩展：origin 全量标注，引擎随发栈在列
    const prof = await api(base, 'GET', `/api/projects/${id}/profiles`);
    assert.ok(prof.data.result.profiles.every((p) => ['project', 'engine'].includes(p.origin)));
    assert.ok(prof.data.result.profiles.some((p) => p.origin === 'engine' && p.selectableAsStack === true));

    // 收尾：off → 纯引擎态；移除
    assert.strictEqual((await api(base, 'POST', `/api/projects/${id}/off`)).data.result.status, 'off');
    assert.strictEqual((await api(base, 'DELETE', `/api/projects/${id}`)).data.removed, true);
  });
});
