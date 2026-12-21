'use strict';
// engine-gui-project-opensource 后端测试（BT-OS-01~37，D-OS-26）：识别 / 登记表 / 总览 / 向导 / 开源架子 / 文档树。
// 手法沿 gui.test.js：注册表指向临时家目录，临时端口起真实 server。
// 📎 全文级参考示例（demo）声明：文中的项目名、版权人与夹具（os-mit、demo、stack-a、Example Holder 等）一律是中性示例或测试夹具，不对应任何真实项目配置。

const { test, after } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-os-home-'));
process.env.USERPROFILE = fakeHome; // Windows（os.homedir 优先读 USERPROFILE）
process.env.HOME = fakeHome;        // *nix 兜底

const { createServer } = require('../server.js');
const opensource = require('../lib/opensource.js');
const scaffold = require('../lib/scaffold.js');
const registry = require('../lib/registry.js');
const { mkRepo, write } = require('../../cli/test/helper.js');

const NO_SIGNAL = { isOpen: false, source: null, detail: null };
const sha256 = (buf) => crypto.createHash('sha256').update(buf).digest('hex');
const createdTmp = [];
const tmpDir = (prefix = 'os-t-') => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), prefix));
  createdTmp.push(dir);
  return dir;
};
// 收尾清理本文件创建的临时目录（BT-OS-20 会复制一份 node 可执行文件，约几十 MB）
after(() => {
  for (const p of [...createdTmp, fakeHome]) {
    try { fs.rmSync(p, { recursive: true, force: true }); } catch { /* 清理失败不阻塞 */ }
  }
});
const writeFile = (dir, rel, content) => {
  const p = path.join(dir, rel);
  fs.mkdirSync(path.dirname(p), { recursive: true });
  fs.writeFileSync(p, content);
  return p;
};
const writeJson = (dir, rel, obj) => writeFile(dir, rel, JSON.stringify(obj));

function resetState() {
  fs.rmSync(path.join(fakeHome, '.ai-project-engine'), { recursive: true, force: true });
}

async function withServer(fn) {
  let server = createServer();
  for (let attempt = 0; ; attempt++) {
    await new Promise((resolve, reject) => {
      const onError = (e) => reject(e);
      server.once('error', onError);
      server.listen(0, '127.0.0.1', () => { server.removeListener('error', onError); resolve(); });
    });
    // Node 的 fetch（undici）拒绝 WHATWG 禁用端口（如 4045）；listen(0) 随机分到这些端口时换一个
    if (!FETCH_BAD_PORTS.has(server.address().port)) break;
    await new Promise((resolve) => server.close(resolve));
    if (attempt >= 20) throw new Error('无法取得 fetch 可用的临时端口');
    server = createServer();
  }
  const base = `http://127.0.0.1:${server.address().port}`;
  try {
    await fn(base);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
}

// undici 的 badPorts 表（Node 22 内建）：fetch 对这些端口直接报 bad port，不发起连接
const FETCH_BAD_PORTS = new Set([
  1, 7, 9, 11, 13, 15, 17, 19, 20, 21, 22, 23, 25, 37, 42, 43, 53, 69, 77, 79, 87, 95,
  101, 102, 103, 104, 109, 110, 111, 113, 115, 117, 119, 123, 135, 137, 139, 143, 161, 179,
  389, 427, 465, 512, 513, 514, 515, 526, 530, 531, 532, 540, 548, 554, 556, 563, 587, 601,
  636, 989, 990, 993, 995, 1719, 1720, 1723, 2049, 3659, 4045, 4190, 5060, 5061, 6000, 6566,
  6665, 6666, 6667, 6668, 6669, 6679, 6697, 10080,
]);

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  return { status: res.status, data: await res.json() };
};

const registryFile = () => path.join(fakeHome, '.ai-project-engine', 'projects.json');

// ---------- 识别函数（BT-OS-01~08、24~28） ----------

test('BT-OS-01 识别函数：根目录有 LICENSE → 开源，来源 license-file，依据 LICENSE', () => {
  const dir = tmpDir();
  writeFile(dir, 'LICENSE', 'MIT License\n');
  assert.deepStrictEqual(opensource.detectOpenSource(dir), { isOpen: true, source: 'license-file', detail: 'LICENSE' });
});

test('BT-OS-02 识别函数：license.txt / License.MD / LICENCE / COPYING.md 都命中，依据磁盘真实文件名', () => {
  for (const name of ['license.txt', 'License.MD', 'LICENCE', 'COPYING.md']) {
    const dir = tmpDir();
    writeFile(dir, name, 'license text\n');
    assert.deepStrictEqual(opensource.detectOpenSource(dir), { isOpen: true, source: 'license-file', detail: name });
  }
  // 固定求值次序：同一词干取无扩展名版本，不被目录读取顺序左右
  const dir = tmpDir();
  writeFile(dir, 'LICENSE.md', 'md\n');
  writeFile(dir, 'LICENSE', 'plain\n');
  assert.strictEqual(opensource.detectOpenSource(dir).detail, 'LICENSE');
});

test('BT-OS-03 识别函数：子目录不命中；同名目录不算；0 字节不算', () => {
  const nested = tmpDir();
  writeFile(nested, 'docs/LICENSE', 'x\n');
  writeFile(nested, 'src/license', 'x\n');
  assert.deepStrictEqual(opensource.detectOpenSource(nested), NO_SIGNAL);

  const asDir = tmpDir();
  fs.mkdirSync(path.join(asDir, 'LICENSE'));
  assert.deepStrictEqual(opensource.detectOpenSource(asDir), NO_SIGNAL);

  const empty = tmpDir();
  writeFile(empty, 'LICENSE', '');
  assert.deepStrictEqual(opensource.detectOpenSource(empty), NO_SIGNAL);
});

test('BT-OS-04 识别函数：package.json license 为 MIT → 开源，依据原值（小写保留）', () => {
  const dir = tmpDir();
  writeJson(dir, 'package.json', { license: 'MIT' });
  assert.deepStrictEqual(opensource.detectOpenSource(dir), { isOpen: true, source: 'package-json', detail: 'MIT' });

  const lower = tmpDir();
  writeJson(lower, 'package.json', { license: 'mit' });
  assert.deepStrictEqual(opensource.detectOpenSource(lower), { isOpen: true, source: 'package-json', detail: 'mit' });
});

test('BT-OS-05 识别函数：UNLICENSED 盖过 LICENSE 文件；小写与首尾空格同样算闭源', () => {
  for (const val of ['UNLICENSED', 'unlicensed', ' unlicensed ']) {
    const withFile = tmpDir();
    writeFile(withFile, 'LICENSE', 'license text\n');
    writeJson(withFile, 'package.json', { license: val });
    assert.deepStrictEqual(opensource.detectOpenSource(withFile), NO_SIGNAL);
  }
  const onlyPkg = tmpDir();
  writeJson(onlyPkg, 'package.json', { license: 'UNLICENSED' });
  assert.deepStrictEqual(opensource.detectOpenSource(onlyPkg), NO_SIGNAL);
});

test('BT-OS-06 识别函数：private:true 不参与判定', () => {
  const withFile = tmpDir();
  writeFile(withFile, 'LICENSE', 'license text\n');
  writeJson(withFile, 'package.json', { private: true });
  assert.deepStrictEqual(opensource.detectOpenSource(withFile), { isOpen: true, source: 'license-file', detail: 'LICENSE' });

  const onlyPkg = tmpDir();
  writeJson(onlyPkg, 'package.json', { private: true });
  assert.deepStrictEqual(opensource.detectOpenSource(onlyPkg), NO_SIGNAL);
});

test('BT-OS-07 识别函数：非开源 license 写法、坏 package.json、超 1 MB → 无信号且不抛；带 BOM 仍识别', () => {
  const badLicenses = [
    {},
    { license: '' },
    { license: '   ' },
    { license: 123 },
    { license: 'SEE LICENSE IN LICENSE.md' },
    { license: 'see license in license.md' },
  ];
  for (const pkg of badLicenses) {
    const dir = tmpDir();
    writeJson(dir, 'package.json', pkg);
    assert.deepStrictEqual(opensource.detectOpenSource(dir), NO_SIGNAL);
  }

  const badJson = tmpDir();
  writeFile(badJson, 'package.json', '{not json');
  assert.deepStrictEqual(opensource.detectOpenSource(badJson), NO_SIGNAL);

  const pkgDir = tmpDir();
  fs.mkdirSync(path.join(pkgDir, 'package.json'));
  assert.deepStrictEqual(opensource.detectOpenSource(pkgDir), NO_SIGNAL);

  const huge = tmpDir();
  writeFile(huge, 'package.json', '{"license":"MIT","pad":"' + 'a'.repeat(1024 * 1024) + '"}');
  assert.deepStrictEqual(opensource.detectOpenSource(huge), NO_SIGNAL);

  const bom = tmpDir();
  writeFile(bom, 'package.json', '\uFEFF{"license":"MIT"}');
  assert.deepStrictEqual(opensource.detectOpenSource(bom), { isOpen: true, source: 'package-json', detail: 'MIT' });
});

test('BT-OS-08 识别函数：根目录不存在、不可读 → 无信号且不抛', () => {
  const missing = path.join(tmpDir(), 'no-such-dir');
  assert.deepStrictEqual(opensource.detectOpenSource(missing), NO_SIGNAL);

  const fileAsRoot = path.join(tmpDir(), 'plain-file');
  fs.writeFileSync(fileAsRoot, 'x');
  assert.deepStrictEqual(opensource.detectOpenSource(fileAsRoot), NO_SIGNAL);

  if (process.platform !== 'win32') {
    const locked = tmpDir();
    writeFile(locked, 'LICENSE', 'x\n');
    fs.chmodSync(locked, 0o000);
    try {
      assert.deepStrictEqual(opensource.detectOpenSource(locked), NO_SIGNAL);
    } finally {
      fs.chmodSync(locked, 0o755);
    }
  }
});

// ---------- 登记表与接口（BT-OS-09~14） ----------

test('BT-OS-09 登记表保留式写入：PATCH {openSource:true} 保留字段、自定义键与 version', async () => {
  resetState();
  await withServer(async (base) => {
    const dirA = mkRepo({ active: '' });
    const dirB = mkRepo({ active: '' });
    const a = (await api(base, 'POST', '/api/projects', { root: dirA, note: '备注A' })).data.project;
    const b = (await api(base, 'POST', '/api/projects', { root: dirB, note: 'B' })).data.project;

    const state = JSON.parse(fs.readFileSync(registryFile(), 'utf8'));
    const entryA = state.projects.find((p) => p.id === a.id);
    entryA.customKeep = 'keep-me';
    state.projects.find((p) => p.id === b.id).customOther = { a: 1 };
    fs.writeFileSync(registryFile(), JSON.stringify(state, null, 2));

    const patched = await api(base, 'PATCH', `/api/projects/${a.id}`, { openSource: true });
    assert.strictEqual(patched.status, 200);
    assert.strictEqual(patched.data.project.openSource, true);

    const afterState = JSON.parse(fs.readFileSync(registryFile(), 'utf8'));
    assert.strictEqual(afterState.version, 1);
    const afterA = afterState.projects.find((p) => p.id === a.id);
    assert.strictEqual(afterA.openSource, true);
    assert.strictEqual(afterA.note, entryA.note);
    assert.strictEqual(afterA.root, entryA.root);
    assert.strictEqual(afterA.addedAt, entryA.addedAt);
    assert.strictEqual(afterA.customKeep, 'keep-me');
    assert.deepStrictEqual(afterState.projects.find((p) => p.id === b.id).customOther, { a: 1 });
  });
});

test('BT-OS-10 登记表：PATCH null 删键；非法类型 400 且短句等于 D-OS-16', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = mkRepo({ active: '' });
    const id = (await api(base, 'POST', '/api/projects', { root: dir })).data.project.id;
    await api(base, 'PATCH', `/api/projects/${id}`, { openSource: true });

    const cleared = await api(base, 'PATCH', `/api/projects/${id}`, { openSource: null });
    assert.strictEqual(cleared.status, 200);
    assert.ok(!('openSource' in cleared.data.project));
    const state = JSON.parse(fs.readFileSync(registryFile(), 'utf8'));
    assert.ok(!('openSource' in state.projects.find((p) => p.id === id)));

    const bad = await api(base, 'PATCH', `/api/projects/${id}`, { openSource: 'yes' });
    assert.strictEqual(bad.status, 400);
    assert.strictEqual(bad.data.error, 'openSource 只能是 true、false 或 null（null = 回到自动识别）');

    const empty = await api(base, 'PATCH', `/api/projects/${id}`, {});
    assert.strictEqual(empty.status, 400);
    assert.strictEqual(empty.data.error, '需要 note、root、openSource 至少一项');
  });
});

test('BT-OS-11 登记表：老文件按自动识别；重复登记不冲掉手动标注；改绑后标注还在', async () => {
  resetState();
  const oldWithLicense = mkRepo({ active: '' });
  writeFile(oldWithLicense, 'LICENSE', 'x\n');
  const oldNoSignal = mkRepo({ active: '' });
  const regDir = path.dirname(registryFile());
  fs.mkdirSync(regDir, { recursive: true });
  fs.writeFileSync(registryFile(), JSON.stringify({
    version: 1,
    projects: [
      { id: registry.idForRoot(oldWithLicense), root: oldWithLicense, note: 'old-open', addedAt: '2026-01-01T00:00:00.000Z' },
      { id: registry.idForRoot(oldNoSignal), root: oldNoSignal, note: 'old-none', addedAt: '2026-01-01T00:00:00.000Z' },
    ],
  }, null, 2));

  await withServer(async (base) => {
    const ov = await api(base, 'GET', '/api/overview');
    const rowOpen = ov.data.projects.find((p) => p.root === oldWithLicense);
    const rowNone = ov.data.projects.find((p) => p.root === oldNoSignal);
    assert.deepStrictEqual(rowOpen.openSource, { isOpen: true, source: 'license-file', detail: 'LICENSE' });
    assert.deepStrictEqual(rowNone.openSource, NO_SIGNAL);

    const id = rowOpen.id;
    await api(base, 'PATCH', `/api/projects/${id}`, { openSource: true });
    const again = await api(base, 'POST', '/api/projects', { root: oldWithLicense, note: '还备注' });
    assert.strictEqual(again.status, 200);
    assert.strictEqual(again.data.project.openSource, true);
    assert.strictEqual(again.data.project.note, '还备注');

    const dir2 = mkRepo({ active: '' });
    const rebind = await api(base, 'PATCH', `/api/projects/${id}`, { root: dir2 });
    assert.strictEqual(rebind.status, 200);
    assert.strictEqual(rebind.data.project.root, dir2);
    assert.strictEqual(rebind.data.project.openSource, true);
  });
});

test('BT-OS-12 总览只增不改：现有八字段 + openSource；手动覆盖；错误行 openSource 为 null', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = mkRepo({ active: '' });
    writeFile(dir, 'LICENSE', 'x\n');
    const id = (await api(base, 'POST', '/api/projects', { root: dir, note: 'n' })).data.project.id;

    let row = (await api(base, 'GET', '/api/overview')).data.projects.find((p) => p.id === id);
    for (const k of ['id', 'root', 'note', 'engineVersion', 'engineVersionSource', 'active', 'stacks', 'doctor']) {
      assert.ok(k in row, `总览行缺现有字段 ${k}`);
    }
    assert.deepStrictEqual(Object.keys(row.openSource).sort(), ['detail', 'isOpen', 'source']);
    assert.deepStrictEqual(row.openSource, { isOpen: true, source: 'license-file', detail: 'LICENSE' });

    await api(base, 'PATCH', `/api/projects/${id}`, { openSource: false });
    row = (await api(base, 'GET', '/api/overview')).data.projects.find((p) => p.id === id);
    assert.deepStrictEqual(row.openSource, { isOpen: false, source: 'manual', detail: null });

    const dir2 = mkRepo({ active: '' });
    const id2 = (await api(base, 'POST', '/api/projects', { root: dir2, openSource: true })).data.project.id;
    const row2 = (await api(base, 'GET', '/api/overview')).data.projects.find((p) => p.id === id2);
    assert.deepStrictEqual(row2.openSource, { isOpen: true, source: 'manual', detail: null });

    fs.rmSync(dir, { recursive: true, force: true });
    const errRow = (await api(base, 'GET', '/api/overview')).data.projects.find((p) => p.id === id);
    assert.ok(errRow.error);
    assert.ok('openSource' in errRow);
    assert.strictEqual(errRow.openSource, null);
  });
});

test('BT-OS-13 识别端点：形状正确；缺 root 400；不存在路径 200 无信号', async () => {
  resetState();
  await withServer(async (base) => {
    const pkgDir = tmpDir();
    writeJson(pkgDir, 'package.json', { license: 'Apache-2.0' });
    const r1 = await api(base, 'GET', '/api/projects/detect-open-source?root=' + encodeURIComponent(pkgDir));
    assert.strictEqual(r1.status, 200);
    assert.strictEqual(r1.data.ok, true);
    assert.deepStrictEqual(r1.data.openSource, { isOpen: true, source: 'package-json', detail: 'Apache-2.0' });

    const licDir = tmpDir();
    writeFile(licDir, 'LICENSE', 'x\n');
    const r2 = await api(base, 'GET', '/api/projects/detect-open-source?root=' + encodeURIComponent(licDir));
    assert.deepStrictEqual(r2.data.openSource, { isOpen: true, source: 'license-file', detail: 'LICENSE' });

    const missing = await api(base, 'GET', '/api/projects/detect-open-source');
    assert.strictEqual(missing.status, 400);
    assert.strictEqual(missing.data.ok, false);
    assert.strictEqual(missing.data.error, '需要 root（待识别的项目文件夹路径）');

    const nonexistent = await api(base, 'GET', '/api/projects/detect-open-source?root=' + encodeURIComponent(path.join(tmpDir(), 'nope')));
    assert.strictEqual(nonexistent.status, 200);
    assert.deepStrictEqual(nonexistent.data.openSource, NO_SIGNAL);
  });
});

test('BT-OS-14 POST /api/projects：openSource true 存手动标注；null 不存；非法类型 400', async () => {
  resetState();
  await withServer(async (base) => {
    const yes = await api(base, 'POST', '/api/projects', { root: mkRepo({ active: '' }), openSource: true });
    assert.strictEqual(yes.status, 200);
    assert.strictEqual(yes.data.project.openSource, true);

    const no = await api(base, 'POST', '/api/projects', { root: mkRepo({ active: '' }), openSource: false });
    assert.strictEqual(no.status, 200);
    assert.strictEqual(no.data.project.openSource, false);

    const nul = await api(base, 'POST', '/api/projects', { root: mkRepo({ active: '' }), openSource: null });
    assert.strictEqual(nul.status, 200);
    assert.ok(!('openSource' in nul.data.project));

    const bad = await api(base, 'POST', '/api/projects', { root: mkRepo({ active: '' }), openSource: 'yes' });
    assert.strictEqual(bad.status, 400);
    assert.strictEqual(bad.data.error, 'openSource 只能是 true 或 false');

    assert.strictEqual((await api(base, 'GET', '/api/projects')).data.projects.length, 3);
  });
});

// ---------- 孵化向导与开源架子（BT-OS-15~21、34~36） ----------

test('BT-OS-15 向导 + MIT：四文件、LICENSE 行与分段指纹、README、无 .gitignore、登记无 openSource、总览 license-file', async () => {
  resetState();
  await withServer(async (base) => {
    const parent = tmpDir();
    const holder = 'Example Holder';
    const title = '开源演示';
    const tagline = '一句话简介示例';
    const w = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-mit', title, parentDir: parent, idea: '一个演示想法', note: '开源向导', stacks: [],
      openSource: true, license: 'MIT', copyrightHolder: holder, tagline,
    });
    assert.strictEqual(w.status, 200, JSON.stringify(w.data));
    const target = w.data.project.root;
    for (const f of ['LICENSE', 'CONTRIBUTING.md', 'README.md', 'RELEASING.md']) {
      assert.ok(fs.existsSync(path.join(target, f)), `缺少 ${f}`);
      assert.ok(w.data.scaffold.includes(f), `scaffold 数组缺 ${f}`);
    }

    const license = fs.readFileSync(path.join(target, 'LICENSE'), 'utf8');
    const lines = license.replace(/\n$/, '').split('\n');
    assert.strictEqual(lines.length, 9);
    assert.strictEqual(lines[0], 'MIT License');
    const year = new Date().getFullYear();
    assert.strictEqual(lines[2], `Copyright ${year} ${holder}`);
    assert.strictEqual(sha256(lines[4]), '24c6b2aaa2406f4c41b4556aeb57fc1a5a1af1c55f78009a1231028f1ff75abb');
    assert.strictEqual(sha256(lines[6]), '70760316a66259dc346c891a2b9645566853bbdd1020a703d49b7e9ac47f98d5');
    assert.strictEqual(sha256(lines[8]), 'db9df723ac2ae7fad0535ec879110754b8076838dc6242f6704742704df3120e');

    const readme = fs.readFileSync(path.join(target, 'README.md'), 'utf8');
    const rlines = readme.split('\n');
    assert.strictEqual(rlines[0], `# ${title}`);
    assert.strictEqual(rlines[1], '');
    assert.strictEqual(rlines[2], tagline);
    assert.ok(readme.includes('[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)'));
    assert.ok(readme.includes('(LICENSE)'));
    const firstNonEmptyAfterTitle = rlines.slice(1).find((l) => l.trim() !== '');
    assert.strictEqual(firstNonEmptyAfterTitle, tagline);
    assert.ok(!fs.existsSync(path.join(target, '.gitignore')));

    assert.ok(!('openSource' in w.data.project));
    const row = (await api(base, 'GET', '/api/overview')).data.projects.find((p) => p.id === w.data.project.id);
    assert.deepStrictEqual(row.openSource, { isOpen: true, source: 'license-file', detail: 'LICENSE' });
  });
});

test('BT-OS-16 向导 + Apache-2.0：LICENSE 逐字节等于全文；README 徽章与 License 节含版权人', async () => {
  resetState();
  await withServer(async (base) => {
    const parent = tmpDir();
    const holder = 'Example Holder';
    const w = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-apache', title: 'Apache 演示', parentDir: parent, stacks: [],
      openSource: true, license: 'Apache-2.0', copyrightHolder: holder, tagline: 'Apache 简介',
    });
    assert.strictEqual(w.status, 200, JSON.stringify(w.data));
    const target = w.data.project.root;
    const licBuf = fs.readFileSync(path.join(target, 'LICENSE'));
    const licText = licBuf.toString('utf8');
    assert.strictEqual(licBuf.length, 11358);
    assert.strictEqual(licText.replace(/\n$/, '').split('\n').length, 202);
    assert.strictEqual(sha256(licBuf), 'cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30');
    assert.ok(!licText.includes(holder));

    const readme = fs.readFileSync(path.join(target, 'README.md'), 'utf8');
    assert.ok(readme.includes('[![License](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)'));
    const year = new Date().getFullYear();
    assert.ok(readme.includes(`Apache License 2.0，全文见 [LICENSE](LICENSE)。Copyright ${year} ${holder}`));
  });
});

test('BT-OS-17 向导：不带 openSource 不生成四文件；openSource:false 时忽略 license', async () => {
  resetState();
  await withServer(async (base) => {
    const parent = tmpDir();
    const plain = await api(base, 'POST', '/api/projects/wizard', { name: 'os-plain', parentDir: parent, stacks: [] });
    assert.strictEqual(plain.status, 200, JSON.stringify(plain.data));
    for (const f of ['LICENSE', 'CONTRIBUTING.md', 'README.md', 'RELEASING.md']) {
      assert.ok(!fs.existsSync(path.join(plain.data.project.root, f)), `不应生成 ${f}`);
    }

    const off = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-off', parentDir: parent, stacks: [], openSource: false, license: 'GPL-3.0', copyrightHolder: 'x',
    });
    assert.strictEqual(off.status, 200, JSON.stringify(off.data));
    for (const f of ['LICENSE', 'CONTRIBUTING.md', 'README.md', 'RELEASING.md']) {
      assert.ok(!fs.existsSync(path.join(off.data.project.root, f)), `不应生成 ${f}`);
    }
  });
});

test('BT-OS-18 向导非法值 400：E-WIZ-5 / 6 / 8，且目标目录没有被创建', async () => {
  resetState();
  await withServer(async (base) => {
    const parent = tmpDir();
    const cases = [
      { name: 'os-bad5', payload: { openSource: 'yes' }, code: 'E-WIZ-5' },
      { name: 'os-bad6', payload: { openSource: true, license: 'GPL-3.0', copyrightHolder: 'Example Holder' }, code: 'E-WIZ-6' },
      { name: 'os-bad8a', payload: { openSource: true, license: 'MIT', copyrightHolder: 'Line1\nLine2' }, code: 'E-WIZ-8' },
      { name: 'os-bad8b', payload: { openSource: true, license: 'MIT', copyrightHolder: 'a'.repeat(201) }, code: 'E-WIZ-8' },
    ];
    for (const c of cases) {
      const r = await api(base, 'POST', '/api/projects/wizard', {
        name: c.name, parentDir: parent, stacks: [], ...c.payload,
      });
      assert.strictEqual(r.status, 400, `${c.code} 应回 400：${JSON.stringify(r.data)}`);
      assert.ok(String(r.data.error).includes(c.code), `${c.code} 短句：${r.data.error}`);
      assert.ok(!fs.existsSync(path.join(parent, c.name)), `${c.code} 校验失败不应创建目标目录`);
    }
  });
});

test('BT-OS-19 向导一句话简介：取第一行截到 120 字 / 没填取想法首行 / 都没有写待补句', async () => {
  resetState();
  await withServer(async (base) => {
    const parent = tmpDir();
    const summaryOf = (target) => {
      const lines = fs.readFileSync(path.join(target, 'README.md'), 'utf8').split('\n');
      return lines.slice(1).find((l) => l.trim() !== '');
    };

    const w1 = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-tag1', parentDir: parent, stacks: [], openSource: true, license: 'MIT',
      copyrightHolder: 'Example Holder', tagline: 'x'.repeat(150) + '\n第二行不要',
    });
    assert.strictEqual(w1.status, 200, JSON.stringify(w1.data));
    assert.strictEqual(summaryOf(w1.data.project.root), 'x'.repeat(120));

    const w2 = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-tag2', parentDir: parent, stacks: [], openSource: true, license: 'MIT',
      copyrightHolder: 'Example Holder', tagline: '', idea: '想法首行\n想法次行',
    });
    assert.strictEqual(w2.status, 200, JSON.stringify(w2.data));
    assert.strictEqual(summaryOf(w2.data.project.root), '想法首行');

    const w3 = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-tag3', parentDir: parent, stacks: [], openSource: true, license: 'MIT',
      copyrightHolder: 'Example Holder', tagline: '', idea: '',
    });
    assert.strictEqual(w3.status, 200, JSON.stringify(w3.data));
    assert.strictEqual(summaryOf(w3.data.project.root), '（待补：用一句话说明这个项目做什么）');
  });
});

test('BT-OS-20 版权人缺省：git 不可用返回 null；超时返回 null 且耗时不少于超时值；normalize 抛 E-WIZ-7', () => {
  assert.strictEqual(scaffold.gitUserName({ env: { PATH: '' } }), null);

  const work = tmpDir('git-stub-');
  const bin = path.join(work, 'bin');
  fs.mkdirSync(bin);
  const stub = path.join(bin, process.platform === 'win32' ? 'git.exe' : 'git');
  fs.copyFileSync(process.execPath, stub);
  const stuck = path.join(work, 'stuck.js');
  // 同步阻塞（Atomics.wait 不烧 CPU）：stub 是 node 可执行文件被当 git 调用，--require 先于主脚本加载，
  // 阻塞后进程真正挂住，spawnSync 的 timeout 才会生效。用 setInterval 时 node 找不到主脚本会立刻退出——
  // Linux 上启动快到 20ms 就返回，断言「耗时 ≥ 超时值」必红（2026-12-21 ci 首轮实证）。
  fs.writeFileSync(stuck, 'Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0);\n');
  const env = { PATH: bin, NODE_OPTIONS: '--require ' + stuck };
  const started = Date.now();
  const name = scaffold.gitUserName({ env, timeout: 50, cwd: work });
  const elapsed = Date.now() - started;
  assert.strictEqual(name, null);
  assert.ok(elapsed >= 50, `耗时 ${elapsed}ms 应不少于超时值 50ms`);

  assert.throws(
    () => scaffold.normalizeOpenSourceRequest({ openSource: true, license: 'MIT', copyrightHolder: '' }, null),
    (e) => e.code === 'E-WIZ-7' && e.statusCode === 400,
  );
  assert.throws(
    () => scaffold.normalizeOpenSourceRequest({ openSource: true, license: 'MIT', copyrightHolder: '   ' }, null),
    (e) => e.code === 'E-WIZ-7',
  );
});

test('BT-OS-21 不覆盖：预置 LICENSE 保留原内容并记入 skipped，其余三份写入', () => {
  const dir = tmpDir();
  writeFile(dir, 'LICENSE', 'placeholder license content\n');
  const r = scaffold.scaffoldOpenSource(dir, {
    name: 'demo-os', title: '演示', tagline: '简介', license: 'MIT', copyrightHolder: 'Example Holder', year: 2000,
  });
  assert.strictEqual(fs.readFileSync(path.join(dir, 'LICENSE'), 'utf8'), 'placeholder license content\n');
  assert.ok(r.skipped.includes('LICENSE'));
  assert.ok(!r.files.includes('LICENSE'));
  for (const f of ['CONTRIBUTING.md', 'README.md', 'RELEASING.md']) {
    assert.ok(fs.existsSync(path.join(dir, f)), `缺 ${f}`);
    assert.ok(r.files.includes(f));
  }
});

test('BT-OS-22 引擎目录：响应含 gitUserName，类型是字符串或 null', async () => {
  resetState();
  await withServer(async (base) => {
    const cat = await api(base, 'GET', '/api/engine/catalog');
    assert.strictEqual(cat.status, 200);
    assert.ok('gitUserName' in cat.data);
    const v = cat.data.gitUserName;
    assert.ok(v === null || typeof v === 'string');
    if (typeof v === 'string') assert.ok(v.length > 0);
  });
});

test('BT-OS-23 模板纯净：四份产物不含 profile 专名，不含真实地址', () => {
  const dir = tmpDir();
  const r = scaffold.scaffoldOpenSource(dir, {
    name: 'demo-os', title: '演示项目', tagline: '一句话简介', license: 'MIT', copyrightHolder: 'Example Holder', year: 2000,
  });
  assert.strictEqual(r.files.length, 4);
  const repoRoot = path.resolve(__dirname, '..', '..', '..');
  let profileNames = [];
  try {
    profileNames = fs.readdirSync(path.join(repoRoot, 'profiles'), { withFileTypes: true })
      .filter((e) => e.isDirectory()).map((e) => e.name);
  } catch { /* 无 profiles 目录则只查地址 */ }
  const texts = r.files.map((f) => [f, fs.readFileSync(path.join(dir, f), 'utf8')]);
  for (const [f, text] of texts) {
    for (const name of profileNames) assert.ok(!text.includes(name), `${f} 含 profile 专名 ${name}`);
    for (const needle of ['github.com', 'gitlab.com', 'git@', repoRoot, os.homedir(), fakeHome]) {
      assert.ok(!text.includes(needle), `${f} 含真实地址或路径：${needle}`);
    }
  }
  const readme = texts.find(([f]) => f === 'README.md')[1];
  assert.ok(readme.includes('<仓库地址>'));
});

test('BT-OS-24 闭源词 NONE：带 LICENSE 文件与不带都判不开源，source/detail 为 null', () => {
  const withFile = tmpDir();
  writeFile(withFile, 'LICENSE', 'license text\n');
  writeJson(withFile, 'package.json', { license: 'NONE' });
  assert.deepStrictEqual(opensource.detectOpenSource(withFile), NO_SIGNAL);

  const alone = tmpDir();
  writeJson(alone, 'package.json', { license: 'NONE' });
  assert.deepStrictEqual(opensource.detectOpenSource(alone), NO_SIGNAL);
});

test('BT-OS-25 闭源词 PROPRIETARY（含小写首尾空白）：同上两种', () => {
  for (const val of ['PROPRIETARY', ' proprietary ']) {
    const withFile = tmpDir();
    writeFile(withFile, 'LICENSE', 'license text\n');
    writeJson(withFile, 'package.json', { license: val });
    assert.deepStrictEqual(opensource.detectOpenSource(withFile), NO_SIGNAL);

    const alone = tmpDir();
    writeJson(alone, 'package.json', { license: val });
    assert.deepStrictEqual(opensource.detectOpenSource(alone), NO_SIGNAL);
  }
});

test('BT-OS-26 闭源词 COMMERCIAL：同上两种', () => {
  const withFile = tmpDir();
  writeFile(withFile, 'LICENSE', 'license text\n');
  writeJson(withFile, 'package.json', { license: 'COMMERCIAL' });
  assert.deepStrictEqual(opensource.detectOpenSource(withFile), NO_SIGNAL);

  const alone = tmpDir();
  writeJson(alone, 'package.json', { license: 'COMMERCIAL' });
  assert.deepStrictEqual(opensource.detectOpenSource(alone), NO_SIGNAL);
});

test('BT-OS-27 闭源词 CLOSED：同上两种', () => {
  const withFile = tmpDir();
  writeFile(withFile, 'LICENSE', 'license text\n');
  writeJson(withFile, 'package.json', { license: 'CLOSED' });
  assert.deepStrictEqual(opensource.detectOpenSource(withFile), NO_SIGNAL);

  const alone = tmpDir();
  writeJson(alone, 'package.json', { license: 'CLOSED' });
  assert.deepStrictEqual(opensource.detectOpenSource(alone), NO_SIGNAL);
});

test('BT-OS-28 闭源词 ALL RIGHTS RESERVED：同上两种', () => {
  const withFile = tmpDir();
  writeFile(withFile, 'LICENSE', 'license text\n');
  writeJson(withFile, 'package.json', { license: 'ALL RIGHTS RESERVED' });
  assert.deepStrictEqual(opensource.detectOpenSource(withFile), NO_SIGNAL);

  const alone = tmpDir();
  writeJson(alone, 'package.json', { license: 'ALL RIGHTS RESERVED' });
  assert.deepStrictEqual(opensource.detectOpenSource(alone), NO_SIGNAL);
});

// ---------- 文档树（BT-OS-29~33、34） ----------

test('BT-OS-29 文档树：项目文档（根目录）→ 引擎手册（engine/）→ demo 业务激活节', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = mkRepo({ active: 'demo', stacks: [] });
    writeFile(dir, 'README.md', '# 项目说明\n');
    writeFile(dir, 'CONTRIBUTING.md', '# 参与贡献\n');
    writeFile(dir, 'RELEASING.md', '# 发版\n');
    writeFile(dir, 'engine/README.md', '# 引擎手册\n');
    const id = (await api(base, 'POST', '/api/projects', { root: dir })).data.project.id;

    const tree = (await api(base, 'GET', `/api/projects/${id}/docs`)).data.result;
    assert.deepStrictEqual(tree.sections.map((s) => s.title), ['项目文档（根目录）', '引擎手册（engine/）', 'demo（业务·激活）']);
    assert.deepStrictEqual(tree.sections[0].files, ['README.md', 'CLAUDE.md', 'CONTRIBUTING.md', 'RELEASING.md']);
    assert.deepStrictEqual(tree.sections[1].files, ['engine/README.md']);
  });
});

test('BT-OS-30 文档树：仓根只有 CLAUDE.md；没有名单内文件不出节；CHANGELOG/TODO 不进树', async () => {
  resetState();
  await withServer(async (base) => {
    const dir1 = mkRepo({ active: 'demo', stacks: [] });
    const id1 = (await api(base, 'POST', '/api/projects', { root: dir1 })).data.project.id;
    const tree1 = (await api(base, 'GET', `/api/projects/${id1}/docs`)).data.result;
    assert.deepStrictEqual(tree1.sections[0].files, ['CLAUDE.md']);

    const dir2 = mkRepo({ active: 'demo', stacks: [] });
    fs.rmSync(path.join(dir2, 'CLAUDE.md'));
    const id2 = (await api(base, 'POST', '/api/projects', { root: dir2 })).data.project.id;
    const tree2 = (await api(base, 'GET', `/api/projects/${id2}/docs`)).data.result;
    assert.ok(tree2.sections.every((s) => !s.files.includes('CLAUDE.md')));
    // 仓根没有名单内的文件时不出「项目文档（根目录）」节（不产生 files 为空的空节，Gate 2 W-3）
    assert.ok(!tree2.sections.some((s) => s.title === '项目文档（根目录）'));
    assert.ok(tree2.sections.every((s) => s.files.length > 0));

    const dir3 = mkRepo({ active: 'demo', stacks: [] });
    writeFile(dir3, 'README.md', '# r\n');
    writeFile(dir3, 'CHANGELOG.md', '# changelog\n');
    writeFile(dir3, 'TODO.md', '# todo\n');
    const id3 = (await api(base, 'POST', '/api/projects', { root: dir3 })).data.project.id;
    const tree3 = (await api(base, 'GET', `/api/projects/${id3}/docs`)).data.result;
    const allFiles = tree3.sections.flatMap((s) => s.files);
    assert.ok(allFiles.includes('README.md'));
    assert.ok(allFiles.includes('CLAUDE.md'));
    assert.ok(!allFiles.includes('CHANGELOG.md'));
    assert.ok(!allFiles.includes('TODO.md'));
  });
});

test('BT-OS-31 文档树节标题随语言：en 为 Project docs (repo root)，切回中文', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = mkRepo({ active: 'demo', stacks: [] });
    writeFile(dir, 'README.md', '# r\n');
    const id = (await api(base, 'POST', '/api/projects', { root: dir })).data.project.id;
    try {
      assert.strictEqual((await api(base, 'PUT', '/api/settings', { lang: 'en' })).status, 200);
      let tree = (await api(base, 'GET', `/api/projects/${id}/docs`)).data.result;
      assert.strictEqual(tree.sections[0].title, 'Project docs (repo root)');

      assert.strictEqual((await api(base, 'PUT', '/api/settings', { lang: 'zh-CN' })).status, 200);
      tree = (await api(base, 'GET', `/api/projects/${id}/docs`)).data.result;
      assert.strictEqual(tree.sections[0].title, '项目文档（根目录）');
    } finally {
      await api(base, 'PUT', '/api/settings', { lang: 'zh-CN' });
    }
  });
});

test('BT-OS-32 搜索范围同步：CONTRIBUTING.md 与 RELEASING.md 里的词可搜到', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = mkRepo({ active: 'demo', stacks: [] });
    writeFile(dir, 'CONTRIBUTING.md', '# 参与贡献\n\n贡献专属词 qwcontribalpha\n');
    writeFile(dir, 'RELEASING.md', '# 发版\n\n发版专属词 qwreleasebeta\n');
    const id = (await api(base, 'POST', '/api/projects', { root: dir })).data.project.id;

    const s1 = (await api(base, 'GET', `/api/projects/${id}/search?q=qwcontribalpha`)).data.result;
    assert.ok(s1.hits.some((h) => h.path === 'CONTRIBUTING.md'), '应搜到 CONTRIBUTING.md');
    const s2 = (await api(base, 'GET', `/api/projects/${id}/search?q=qwreleasebeta`)).data.result;
    assert.ok(s2.hits.some((h) => h.path === 'RELEASING.md'), '应搜到 RELEASING.md');
  });
});

test('BT-OS-33 编辑白名单不变：README/CONTRIBUTING/RELEASING 只读 E-DOC-1，CLAUDE.md 可编辑', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = mkRepo({ active: 'demo', stacks: [] });
    writeFile(dir, 'README.md', '# r\n');
    writeFile(dir, 'CONTRIBUTING.md', '# c\n');
    writeFile(dir, 'RELEASING.md', '# rel\n');
    const id = (await api(base, 'POST', '/api/projects', { root: dir })).data.project.id;

    for (const f of ['README.md', 'CONTRIBUTING.md', 'RELEASING.md']) {
      const doc = await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent(f)}`);
      assert.strictEqual(doc.status, 200, JSON.stringify(doc.data));
      assert.strictEqual(doc.data.result.editable, false, `${f} 应只读`);
      const put = await api(base, 'PUT', `/api/projects/${id}/doc`, { path: f, content: '# changed\n' });
      assert.strictEqual(put.status, 400);
      assert.ok(String(put.data.error).includes('E-DOC-1'), `${f}: ${put.data.error}`);
    }
    const claude = await api(base, 'GET', `/api/projects/${id}/doc?path=CLAUDE.md`);
    assert.strictEqual(claude.data.result.editable, true);
  });
});

test('BT-OS-34 向导建出的开源项目：文档树第一节恰是 README/CLAUDE/CONTRIBUTING/RELEASING 四个', async () => {
  resetState();
  await withServer(async (base) => {
    const parent = tmpDir();
    const w = await api(base, 'POST', '/api/projects/wizard', {
      name: 'os-docs', title: '开源文档', parentDir: parent, stacks: [],
      openSource: true, license: 'MIT', copyrightHolder: 'Example Holder', tagline: '简介',
    });
    assert.strictEqual(w.status, 200, JSON.stringify(w.data));
    const tree = (await api(base, 'GET', `/api/projects/${w.data.project.id}/docs`)).data.result;
    assert.strictEqual(tree.sections[0].title, '项目文档（根目录）');
    assert.deepStrictEqual(tree.sections[0].files, ['README.md', 'CLAUDE.md', 'CONTRIBUTING.md', 'RELEASING.md']);
    assert.ok(!tree.sections.flatMap((s) => s.files).includes('LICENSE'));
  });
});

test('BT-OS-35 许可证指纹（单测 scaffoldOpenSource）：MIT 9 行/1075 字节；Apache 202 行/11358 字节；无 CR 无 BOM', () => {
  const mitDir = tmpDir();
  scaffold.scaffoldOpenSource(mitDir, {
    name: 'demo', title: '演示', tagline: '简介', license: 'MIT', copyrightHolder: 'Example Holder', year: 2000,
  });
  const mit = fs.readFileSync(path.join(mitDir, 'LICENSE'));
  assert.strictEqual(mit.toString('utf8').replace(/\n$/, '').split('\n').length, 9);
  assert.strictEqual(mit.length, 1075);
  assert.strictEqual(sha256(mit), 'aaa72659945b72c5bb3d7af76e7238993203a2571b3d0103243aa0218f5b3544');
  assert.ok(!mit.includes(Buffer.from('\r')));
  assert.ok(!(mit[0] === 0xef && mit[1] === 0xbb && mit[2] === 0xbf));

  const apacheDir = tmpDir();
  scaffold.scaffoldOpenSource(apacheDir, {
    name: 'demo', title: '演示', tagline: '简介', license: 'Apache-2.0', copyrightHolder: 'Example Holder', year: 2000,
  });
  const apache = fs.readFileSync(path.join(apacheDir, 'LICENSE'));
  assert.strictEqual(apache.toString('utf8').replace(/\n$/, '').split('\n').length, 202);
  assert.strictEqual(apache.length, 11358);
  assert.strictEqual(sha256(apache), 'cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30');
  assert.ok(!apache.includes(Buffer.from('\r')));
  assert.ok(!(apache[0] === 0xef && apache[1] === 0xbb && apache[2] === 0xbf));
});

test('BT-OS-36 变量单遍替换：版权人填 {{一句话简介}}、简介填 {{版权人}}，不再被二次替换', () => {
  const dir = tmpDir();
  scaffold.scaffoldOpenSource(dir, {
    name: 'demo', title: '单遍替换', tagline: '{{版权人}}', license: 'MIT', copyrightHolder: '{{一句话简介}}', year: 2000,
  });
  const licenseLines = fs.readFileSync(path.join(dir, 'LICENSE'), 'utf8').replace(/\n$/, '').split('\n');
  assert.strictEqual(licenseLines[2], 'Copyright 2000 {{一句话简介}}');
  const readme = fs.readFileSync(path.join(dir, 'README.md'), 'utf8');
  const count = (text, needle) => text.split(needle).length - 1;
  assert.strictEqual(count(readme, '{{一句话简介}}'), 1);
  assert.strictEqual(count(readme, '{{版权人}}'), 1);
  assert.strictEqual(readme.split('\n')[2], '{{版权人}}');
  assert.ok(readme.includes('Copyright 2000 {{一句话简介}}'));
});

test('BT-OS-37 识别端点入参归一：首尾空白与正反斜杠混写同结果；纯空白 400', async () => {
  resetState();
  await withServer(async (base) => {
    const dir = tmpDir();
    writeFile(dir, 'LICENSE', 'x\n');
    const plain = await api(base, 'GET', '/api/projects/detect-open-source?root=' + encodeURIComponent(dir));
    assert.strictEqual(plain.status, 200);

    let mixed = dir;
    if (process.platform === 'win32') {
      const parts = dir.split(path.sep);
      mixed = parts[0] + '\\' + parts.slice(1).join('/');
    }
    const normalized = await api(base, 'GET', '/api/projects/detect-open-source?root=' + encodeURIComponent('  ' + mixed + '  '));
    assert.strictEqual(normalized.status, 200);
    assert.deepStrictEqual(normalized.data.openSource, plain.data.openSource);

    const blank = await api(base, 'GET', '/api/projects/detect-open-source?root=' + encodeURIComponent('   '));
    assert.strictEqual(blank.status, 400);
    assert.strictEqual(blank.data.error, '需要 root（待识别的项目文件夹路径）');
  });
});
