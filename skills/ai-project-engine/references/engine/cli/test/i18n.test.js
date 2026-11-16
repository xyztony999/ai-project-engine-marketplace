'use strict';
// i18n 专项测试（engine-i18n 02 §7）：字典完整性 + 解析链 + 插值 + 旗标行为 + en 抽样。
const test = require('node:test');
const assert = require('node:assert');
const i18n = require('../lib/i18n');
const bin = require('../bin/engine-cli.js');
const zh = require('../lib/lang/zh-CN');
const en = require('../lib/lang/en');

const CJK = /[\u4e00-\u9fff\u3400-\u4dbf]/;
// 白名单：引用数据文件中文标记的 en 条目（「已确认」/「当前激活」等标记落在生成文件内，标记本身不译）
const EN_CJK_ALLOW = new Set([
  'cli.check.c11.pending',
  'cli.doctor.d13.lineMissesActive',
  'cli.doctor.d13.lineMissing',
  'cli.doctor.d13.sectionMissingActive',
  'cli.doctor.d13.sectionMissingPure',
]);

test('字典完整性：两语言 keyset 严格相等 + 值非空 + en 值无 CJK（zh 保留）', () => {
  const zk = Object.keys(zh).sort();
  const ek = Object.keys(en).sort();
  assert.deepStrictEqual(ek, zk, 'zh/en keyset 必须严格相等');
  for (const k of zk) {
    assert.ok(typeof zh[k] === 'string' && zh[k].length > 0, `zh[${k}] 非空字符串`);
    assert.ok(typeof en[k] === 'string' && en[k].length > 0, `en[${k}] 非空字符串`);
    if (!EN_CJK_ALLOW.has(k)) assert.ok(!CJK.test(en[k]), `en[${k}] 不得含 CJK：${en[k].slice(0, 40)}`);
  }
});

test('normalizeLang：zh/en 前缀归一；其他 locale → null（走兜底）', () => {
  assert.strictEqual(i18n.normalizeLang('zh'), 'zh-CN');
  assert.strictEqual(i18n.normalizeLang('zh-CN'), 'zh-CN');
  assert.strictEqual(i18n.normalizeLang('zh_CN.UTF-8'), 'zh-CN');
  assert.strictEqual(i18n.normalizeLang('en'), 'en');
  assert.strictEqual(i18n.normalizeLang('en-US'), 'en');
  assert.strictEqual(i18n.normalizeLang('fr'), null);
  assert.strictEqual(i18n.normalizeLang(''), null);
  assert.strictEqual(i18n.normalizeLang(undefined), null);
});

test('resolveLang 环境链：ENGINE_LANG > LC_ALL > LANG > Intl > zh-CN（engine-i18n 02 §3）', () => {
  assert.strictEqual(i18n.resolveLang({ ENGINE_LANG: 'en', LANG: 'zh_CN' }), 'en');
  assert.strictEqual(i18n.resolveLang({ LC_ALL: 'en_US.UTF-8', LANG: 'zh_CN' }), 'en');
  assert.strictEqual(i18n.resolveLang({ LANG: 'en_US.UTF-8' }), 'en');
  // LANG 不支持（fr）→ 跳链下一位（Intl/systemLocale）：en-US 机器得 en，zh 机器得 zh-CN——不变量是受支持语言
  const frFallback = i18n.resolveLang({ LANG: 'fr_FR.UTF-8' });
  assert.ok(frFallback === 'zh-CN' || frFallback === 'en', `不支持语言跳链后兜底为受支持语言（实际 ${frFallback}）`);
  // 空环境：Intl 分支解析当前系统 locale（en-US 机器得 en，zh 机器得 zh-CN）——不变量是受支持语言
  const ambient = i18n.resolveLang({});
  assert.ok(ambient === 'zh-CN' || ambient === 'en', `空环境兜底为受支持语言（实际 ${ambient}）`);
});

test('默认态钉扎 zh-CN：initLang() 不做环境探测（测试/进程内调用确定性）', () => {
  i18n.initLang();
  assert.strictEqual(i18n.lang(), 'zh-CN');
  assert.ok(i18n.t('cli.render.summary').includes('汇总'));
});

test('插值：{n} 替换 + 缺参原样保留', () => {
  i18n.initLang('zh-CN');
  assert.strictEqual(
    i18n.t('cli.render.summary', { n1: 2, n2: 1, n3: 0, n4: 'PASS' }),
    '汇总: 2 pass / 1 warn / 0 fail → 判定: PASS'
  );
  assert.ok(i18n.t('cli.render.summary', { n1: 2 }).includes('{n2}'), '缺参占位符原样保留');
  assert.strictEqual(i18n.t('__no_such_key__'), '__no_such_key__', '缺 key 返回 key 本身（可见标记）');
});

test('bin --lang en：输出随语言（usage 首行 + doctor 汇总行英文抽样）', () => {
  const collected = { out: [], err: [] };
  const code = bin.main(['--lang', 'en', 'help'], { out: (s) => collected.out.push(s), err: (s) => collected.err.push(s) });
  assert.strictEqual(code, 0);
  const text = collected.out.join('\n');
  assert.ok(text.startsWith('Usage: engine-cli'), `usage 首行英文：${text.split('\n')[0]}`);
  assert.ok(text.includes('--lang <zh|en>'), 'en usage 含 --lang 条目');
  i18n.initLang(); // 还原默认（进程内钉扎）
});

test('bin --lang 非法值：用法错误退出码 3（engine-i18n 02 §6）', () => {
  const collected = { out: [], err: [] };
  const code = bin.main(['--lang', 'fr', 'list'], { out: (s) => collected.out.push(s), err: (s) => collected.err.push(s) });
  assert.strictEqual(code, 3);
  assert.ok(collected.err.join('').includes('--lang'));
  i18n.initLang();
});

test('bin 无 --lang：进程内调用保持默认 zh-CN（环境链不接管——真实进程由脚本入口接管）', () => {
  const collected = { out: [], err: [] };
  const code = bin.main(['help'], { out: (s) => collected.out.push(s), err: (s) => collected.err.push(s) });
  assert.strictEqual(code, 0);
  assert.ok(collected.out.join('').startsWith('用法：engine-cli'));
  assert.strictEqual(i18n.lang(), 'zh-CN');
});

test('en 抽样：关键条目为自然英文（usage/doctor 汇总/check 门禁）', () => {
  i18n.initLang('en');
  assert.ok(en['cli.usage'].startsWith('Usage: engine-cli'));
  assert.ok(en['cli.render.summary'].startsWith('Summary:'));
  assert.strictEqual(en['cli.check.gateAllow'], 'Activation allowed (/profile use)');
  assert.strictEqual(en['cli.doccenter.noActive'], '⚠ No active profile');
  i18n.initLang(); // 还原
});
