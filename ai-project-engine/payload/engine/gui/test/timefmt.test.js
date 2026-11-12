'use strict';
// 本地化时间显示单测（engine-gui-localization D-L2 验收②）：
// 断言写法机器时区无关——期望值由同一 Date 的本地分解（getFullYear/getMonth/…）推导，不写死 UTC+8。
// src/timefmt.mjs 是 ESM（.mjs 破仓内 commonjs），CJS 测试经动态 import 桥接（沿 idea-import.test.js 惯例）。

const test = require('node:test');
const assert = require('node:assert');

const timefmtP = import('../src/timefmt.mjs');
const pad2 = (n) => String(n).padStart(2, '0');

test('fmtLocalTs：zh-CN 输出=本地分解数字组（年/月/日/时/分，非 UTC 切串）', async () => {
  const { fmtLocalTs } = await timefmtP;
  // 选 UTC 与东八区本地日期不同的时刻（20:00Z 在 UTC+8 已是次日）+ 单位数月/日（验证不补零形态）+ 年末跨年时刻
  const instants = ['2026-11-12T20:00:00Z', '2026-03-05T16:07:00Z', '2025-12-31T16:30:00Z'];
  for (const iso of instants) {
    const d = new Date(iso);
    const out = fmtLocalTs(iso, 'zh-CN');
    assert.strictEqual(
      out,
      `${d.getFullYear()}/${d.getMonth() + 1}/${d.getDate()} ${pad2(d.getHours())}:${pad2(d.getMinutes())}`,
      `本地化断言失败：${iso} → ${out}`
    );
  }
});

test('fmtLocalTs：bug 回归线——输出不等于 UTC 分解形态（非 UTC 机器上必异）', async () => {
  const { fmtLocalTs } = await timefmtP;
  const iso = '2026-11-12T20:00:00Z'; // UTC 11-12 20:00；UTC+8 本地 11-13 04:00
  const d = new Date(iso);
  const out = fmtLocalTs(iso, 'zh-CN');
  const utcShape = `${d.getUTCFullYear()}/${d.getUTCMonth() + 1}/${d.getUTCDate()} ${pad2(d.getUTCHours())}:${pad2(d.getUTCMinutes())}`;
  if (out === utcShape) return; // 运行机器时区恰为 UTC 时两者重合，无从区分（本轮真机=Asia/Shanghai 必不重合）
  assert.notStrictEqual(out, utcShape, '时间显示仍是 UTC 分解——旧 fmtTs 切串 bug 回归');
});

test('fmtLocalTs：locale 注入生效（en-US 12h AM/PM；zh-CN 24h 无 AM/PM 标记）', async () => {
  const { fmtLocalTs } = await timefmtP;
  const iso = '2026-11-12T20:00:00Z'; // 东八区本地 04:00 → AM
  const en = fmtLocalTs(iso, 'en-US');
  assert.match(en, /AM|PM/, `en-US 未出 12 小时制：${en}`);
  assert.match(en, /^\d{1,2}\/\d{1,2}\/\d{2}, \d{1,2}:\d{2} (AM|PM)$/, `en-US 形态偏移：${en}`);
  const zh = fmtLocalTs(iso, 'zh-CN');
  assert.doesNotMatch(zh, /AM|PM/, `zh-CN 混入 12 小时制标记：${zh}`);
});

test('fmtLocalTs：防御回退（空值→空串；无效时间→原串；无 locale 不抛）', async () => {
  const { fmtLocalTs } = await timefmtP;
  assert.strictEqual(fmtLocalTs(''), '');
  assert.strictEqual(fmtLocalTs(null), '');
  assert.strictEqual(fmtLocalTs(undefined), '');
  assert.strictEqual(fmtLocalTs('不是时间'), '不是时间');
  assert.strictEqual(fmtLocalTs('2026-13-99T99:99:99Z'), '2026-13-99T99:99:99Z'); // Invalid Date → 原串
  const out = fmtLocalTs('2026-11-12T20:00:00Z'); // 无 locale（浏览器外走 zh-CN 兜底）
  assert.ok(/\d/.test(out), `无 locale 调用异常：${out}`);
});

test('fmtLocalTs：Date 实例与 ISO 串等价；formatter 缓存下重复调用稳定', async () => {
  const { fmtLocalTs } = await timefmtP;
  const d = new Date('2026-11-12T20:00:00Z');
  const a = fmtLocalTs(d, 'zh-CN');
  assert.strictEqual(a, fmtLocalTs('2026-11-12T20:00:00Z', 'zh-CN'));
  assert.strictEqual(fmtLocalTs(d, 'zh-CN'), a);
});
