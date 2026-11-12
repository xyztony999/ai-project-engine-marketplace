'use strict';
// engine-gui-refresh D-R1 契约测试：总览端点新鲜度——前端接线修复的前提是「refreshOverview()
// 拉回即真值」，本测试锁住服务端这半边：写操作（sync）落盘后 GET /api/overview 必须即时反映
// 新判定，不许有快照缓存回归。前端触发点（emit refresh）由真渲染验证兜底（00-decisions D-R5）。

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

// 注册表重定向到临时文件（不污染用户 ~/.ai-project-engine；同 gui.test.js 手法）
const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-refresh-home-'));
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

test('总览新鲜度：挂载内容漂移 → overview FAIL → sync → overview 即时 PASS（用户场景服务端半边）', async () => {
  await withServer(async (base) => {
    const dir = mkRepo({ active: 'demo', stacks: ['stack-a'] });
    const added = await api(base, 'POST', '/api/projects', { root: dir, note: 'refresh 契约' });
    assert.strictEqual(added.status, 200);
    const id = added.data.project.id;

    const verdictOf = async () => {
      const ov = await api(base, 'GET', '/api/overview');
      const row = ov.data.projects.find((p) => p.id === id);
      assert.ok(row, '注册项目必须在总览中');
      return row.doctor.verdict;
    };

    // 健康基线（与用户场景「修好后应显示的状态」同形）
    assert.strictEqual(await verdictOf(), 'PASS');

    // 制造拷贝挂载内容漂移（D-11 fail）——用户场景「deck-loop doctor fail」的等价态
    fs.writeFileSync(path.join(dir, '.claude/rules/r.md'), '# r\n被外部改动的规则内容\n');
    assert.strictEqual(await verdictOf(), 'FAIL', '总览必须即时反映坏真值（现场重算，无缓存）');

    // sync（写操作，用户动作）→ 总览零延迟拿到翻转后的真值
    const sync = await api(base, 'POST', `/api/projects/${id}/sync`);
    assert.strictEqual(sync.status, 200);
    assert.strictEqual(sync.data.result.status, 'synced');
    assert.strictEqual(await verdictOf(), 'PASS', 'sync 后 overview 必须即时 PASS——徽章陈旧缺口在前端不触发刷新（D-R2），服务端契约不许退化');
  });
});
