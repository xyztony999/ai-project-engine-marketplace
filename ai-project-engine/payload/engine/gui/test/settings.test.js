'use strict';
// 设置键 moduleLayout·后端单测（engine-gui-project-modules 00-decisions.md D-PM-10：V12–V17）
// 被测：lib/engine.js 的 MODULE_LAYOUTS 与 readSettings 归一；server.js 的 PUT /api/settings 校验（非法值 400）
// 与 engineInfo 回读。用例共用同一个隔离家目录与同一份 settings.json，按 V12 → V17 的次序执行
//（V12 断言「GET 不落盘」，必须排在任何写入之前）。功能模块判定的用例（V1–V11）在 modules.test.js。

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

// 注册表与设置都落在临时家目录（须在 require server 之前；做法同 test/improvements.test.js）
const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

const { createServer } = require('../server.js');
const engineLib = require('../lib/engine.js');
const { initLang } = require('../../cli/lib/i18n.js');

// fetch 不肯连的端口：WHATWG Fetch「bad port」表里落在本机动态端口段内的那些（本机 `netsh int ipv4 show dynamicport tcp`
// 是 1024 起 13977 个，不是 Windows 缺省的 49152 起）。listen(0) 约千分之一会抽中其中一个，抽中时 fetch 在建连之前就抛
//「fetch failed」（cause: bad port），与被测代码无关。抽中就关掉重听——端口仍然由系统分配。
const FETCH_BLOCKED_PORTS = new Set([1719, 1720, 1723, 2049, 3659, 4045, 4190, 5060, 5061, 6000, 6566, 6665, 6666, 6667, 6668, 6669, 6679, 6697, 10080]);

async function withServer(fn) {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  if (FETCH_BLOCKED_PORTS.has(server.address().port)) {
    await new Promise((resolve) => server.close(resolve));
    return withServer(fn);
  }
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

const SETTINGS_KEYS = ['engineRoot', 'theme', 'lang', 'onboarded', 'defaultParentDir', 'defaultParentDirEffective'];
const readDisk = () => JSON.parse(fs.readFileSync(engineLib.SETTINGS_FILE, 'utf8'));

test('V12 设置键·缺省回读：没有 settings.json 时 GET 回 cards，原有六个键照旧，GET 不落盘', async () => {
  assert.strictEqual(engineLib.SETTINGS_FILE, path.join(fakeHome, '.ai-project-engine', 'settings.json'), '设置文件应落在隔离家目录');
  assert.ok(!fs.existsSync(engineLib.SETTINGS_FILE), '前置：隔离家目录里还没有 settings.json');
  assert.deepStrictEqual([...engineLib.MODULE_LAYOUTS], ['cards', 'list', 'board'], '合法取值只有这三个');
  await withServer(async (base) => {
    const r = await api(base, 'GET', '/api/settings');
    assert.strictEqual(r.status, 200);
    assert.strictEqual(r.data.ok, true);
    const s = r.data.settings;
    assert.strictEqual(s.moduleLayout, 'cards');
    assert.deepStrictEqual(Object.keys(s).slice(0, 6), SETTINGS_KEYS, '原有六个键照旧、次序不变');
    assert.strictEqual(Object.keys(s)[6], 'moduleLayout', '新键排在后面');
    assert.strictEqual(s.engineRoot, null);
    assert.strictEqual(s.theme, 'dark');
    assert.strictEqual(s.lang, 'auto');
    assert.strictEqual(s.onboarded, false);
    assert.strictEqual(s.defaultParentDir, null);
    assert.strictEqual(typeof s.defaultParentDirEffective, 'string');
  });
  assert.ok(!fs.existsSync(engineLib.SETTINGS_FILE), 'GET 不落盘');
});

test('V13 设置键·合法值：list / board / cards 逐个 PUT 都是 200 并回显该值，GET 回读一致', async () => {
  await withServer(async (base) => {
    for (const v of ['list', 'board', 'cards']) {
      const r = await api(base, 'PUT', '/api/settings', { moduleLayout: v });
      assert.strictEqual(r.status, 200, `${v}：${JSON.stringify(r.data)}`);
      assert.strictEqual(r.data.ok, true, v);
      assert.strictEqual(r.data.settings.moduleLayout, v, v);
      assert.strictEqual((await api(base, 'GET', '/api/settings')).data.settings.moduleLayout, v, v);
    }
  });
});

test('V14 设置键·非法值 400：九种非法值逐个被拒且不落盘，回读仍是上一次的合法值；短句跟着语言走', async () => {
  await withServer(async (base) => {
    // 先落一个合法值，作为「上一次的合法值」
    assert.strictEqual((await api(base, 'PUT', '/api/settings', { moduleLayout: 'list' })).status, 200);
    const bad = ['grid', '', null, 'CARDS', 'List', 0, true, {}, ['cards']];
    try {
      for (const v of bad) {
        const r = await api(base, 'PUT', '/api/settings', { moduleLayout: v });
        assert.strictEqual(r.status, 400, `${JSON.stringify(v)}：${JSON.stringify(r.data)}`);
        assert.strictEqual(r.data.ok, false, JSON.stringify(v));
        assert.match(r.data.error, /moduleLayout/, JSON.stringify(v));
        assert.match(r.data.error, /须为/, `${JSON.stringify(v)}：缺省 zh 下的短句`);
      }
      assert.strictEqual((await api(base, 'GET', '/api/settings')).data.settings.moduleLayout, 'list', '非法值不落盘：回读仍是上一次的合法值');
      assert.strictEqual(readDisk().moduleLayout, 'list');
      // 切到 en 之后短句换成英文（服务端语言是进程级的，finally 里复原）
      assert.strictEqual((await api(base, 'PUT', '/api/settings', { lang: 'en' })).status, 200);
      const en = await api(base, 'PUT', '/api/settings', { moduleLayout: 'grid' });
      assert.strictEqual(en.status, 400);
      assert.match(en.data.error, /must be/);
      assert.strictEqual(en.data.error, 'moduleLayout must be "cards", "list", or "board"');
      assert.strictEqual((await api(base, 'GET', '/api/settings')).data.settings.moduleLayout, 'list');
    } finally {
      await api(base, 'PUT', '/api/settings', { lang: 'auto' });
      initLang('zh-CN');
    }
    // 复原后短句回到中文，逐字等于设计里的那一句
    const zh = await api(base, 'PUT', '/api/settings', { moduleLayout: 'grid' });
    assert.strictEqual(zh.data.error, 'moduleLayout 须为 "cards"、"list" 或 "board"');
  });
});

test('V15 设置键·落盘：PUT board 之后 settings.json 与 readSettings 都是 board', async () => {
  await withServer(async (base) => {
    const r = await api(base, 'PUT', '/api/settings', { moduleLayout: 'board' });
    assert.strictEqual(r.status, 200);
    assert.strictEqual(r.data.settings.moduleLayout, 'board');
  });
  assert.strictEqual(readDisk().moduleLayout, 'board');
  assert.strictEqual(engineLib.readSettings().moduleLayout, 'board');
});

test('V16 设置键·保留式写入：只动提交过的键，别的键（含 lang、theme、engineRoot 等）不丢', async () => {
  await withServer(async (base) => {
    const disk0 = readDisk(); // 基线：磁盘上的整份设置
    const s0 = (await api(base, 'GET', '/api/settings')).data.settings;
    const submitted = new Set();
    const checkDisk = (label, changed) => {
      const d = readDisk();
      for (const k of Object.keys(disk0)) {
        if (changed[k] === undefined) assert.deepStrictEqual(d[k], disk0[k], `${label}：没提交过的键 ${k} 不该变`);
      }
      for (const [k, v] of Object.entries(changed)) assert.deepStrictEqual(d[k], v, `${label}：提交过的键 ${k}`);
      for (const k of Object.keys(d)) assert.ok(k in disk0 || submitted.has(k), `${label}：磁盘上多出了一个没提交过的键 ${k}`);
      return d;
    };
    try {
      // ① 先只改语言，② 再只改形态：lang 仍是 en，theme / engineRoot / defaultParentDir / onboarded 都没动
      submitted.add('lang');
      assert.strictEqual((await api(base, 'PUT', '/api/settings', { lang: 'en' })).status, 200);
      submitted.add('moduleLayout');
      const m = await api(base, 'PUT', '/api/settings', { moduleLayout: 'list' });
      assert.strictEqual(m.status, 200);
      assert.strictEqual(m.data.settings.moduleLayout, 'list');
      assert.strictEqual(m.data.settings.lang, 'en');
      for (const k of ['theme', 'engineRoot', 'defaultParentDir', 'onboarded']) assert.deepStrictEqual(m.data.settings[k], s0[k], k);
      checkDisk('只改形态之后', { lang: 'en', moduleLayout: 'list' });
      // ③ 两个键一起提交：两键都写入，lang 仍是 en
      submitted.add('theme');
      const both = await api(base, 'PUT', '/api/settings', { theme: 'light', moduleLayout: 'board' });
      assert.strictEqual(both.status, 200);
      assert.strictEqual(both.data.settings.theme, 'light');
      assert.strictEqual(both.data.settings.moduleLayout, 'board');
      assert.strictEqual(both.data.settings.lang, 'en');
      const d = checkDisk('两键一起提交之后', { lang: 'en', moduleLayout: 'board', theme: 'light' });
      assert.strictEqual(Object.keys(d).length, Object.keys(disk0).length + 1, '磁盘上只多出 theme 这一个新键');
    } finally {
      await api(base, 'PUT', '/api/settings', { lang: 'auto', theme: 'dark' });
      initLang('zh-CN');
    }
  });
});

test('V17 设置键·坏文件与空提交：手改坏的值回缺省，不是 JSON 的文件整份回缺省，空请求体 400', async () => {
  await withServer(async (base) => {
    // 手写非法的 moduleLayout 与 theme
    fs.writeFileSync(engineLib.SETTINGS_FILE, JSON.stringify({ moduleLayout: 'grid', theme: 'x' }));
    let s = (await api(base, 'GET', '/api/settings')).data.settings;
    assert.strictEqual(s.moduleLayout, 'cards');
    assert.strictEqual(s.theme, 'dark');
    // 手写成不是 JSON 的内容：整份回缺省
    fs.writeFileSync(engineLib.SETTINGS_FILE, '{not json');
    s = (await api(base, 'GET', '/api/settings')).data.settings;
    assert.strictEqual(s.moduleLayout, 'cards');
    assert.strictEqual(s.engineRoot, null);
    assert.strictEqual(s.theme, 'dark');
    assert.strictEqual(s.lang, 'auto');
    assert.strictEqual(s.onboarded, false);
    assert.strictEqual(s.defaultParentDir, null);
    // 空提交：400、ok 为假（既有行为；短句里列的键名本轮不加 moduleLayout，只断言状态码）
    const e = await api(base, 'PUT', '/api/settings', {});
    assert.strictEqual(e.status, 400);
    assert.strictEqual(e.data.ok, false);
  });
});
