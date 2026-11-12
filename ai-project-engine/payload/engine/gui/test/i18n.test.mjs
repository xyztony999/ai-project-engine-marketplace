// i18n 专项测试（engine-i18n 02 §7）：GUI 字典完整性 + 引用完备性 + 解析链 + t() 切换语义。
// node --test 直测 ESM（.mjs 沿 timefmt.mjs 先例）；Node 环境无 navigator.language → auto 归一 zh-CN。
import { test } from 'node:test';
import assert from 'node:assert';
import { readdirSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import { t, setLang, i18nState, resolvedLang, normalizeLang } from '../src/i18n.mjs';
import zhCN from '../src/lang/zh-CN.mjs';
import en from '../src/lang/en.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const srcRoot = join(here, '..', 'src');
const CJK = /[\u4e00-\u9fff\u3400-\u4dbf]/;
// 白名单：语言卡标题刻意双语（语言 / Language——发现性优先，engine-i18n 03 §1）
const EN_CJK_ALLOW = new Set(['gui.settings.langTitle', 'gui.settings.langZh']); // langZh=语言自名（语言选择器惯例：原生名）

test('字典完整性：两语言 keyset 严格相等 + 值非空 + en 值无 CJK（zh 保留）', () => {
  const zk = Object.keys(zhCN).sort();
  const ek = Object.keys(en).sort();
  assert.deepStrictEqual(ek, zk, 'zh/en keyset 必须严格相等');
  for (const k of zk) {
    assert.ok(typeof zhCN[k] === 'string' && zhCN[k].length > 0, `zh[${k}] 非空字符串`);
    assert.ok(typeof en[k] === 'string' && en[k].length > 0, `en[${k}] 非空字符串`);
    if (!EN_CJK_ALLOW.has(k)) assert.ok(!CJK.test(en[k]), `en[${k}] 不得含 CJK：${en[k].slice(0, 40)}`);
  }
});

test('引用完备性：src/ 内全部 t(\'key\') 引用均在字典中（缺一即渲染出裸 key）', () => {
  const used = new Set();
  const walk = (dir) => {
    for (const ent of readdirSync(dir, { withFileTypes: true })) {
      const p = join(dir, ent.name);
      if (ent.isDirectory()) { walk(p); continue; }
      if (!/\.(vue|js|mjs)$/.test(ent.name)) continue;
      if (ent.name === 'i18n.mjs' || ent.name.startsWith('lang')) continue; // 机制与字典本体不扫
      const text = readFileSync(p, 'utf8');
      for (const m of text.matchAll(/\bt\('([a-z][\w.]*)'/g)) used.add(m[1]);
    }
  };
  walk(srcRoot);
  assert.ok(used.size > 100, `引用数应达百级（实际 ${used.size}）`);
  const missing = [...used].filter((k) => !(k in zhCN));
  assert.deepStrictEqual(missing, [], `字典缺 key：${missing.join(', ')}`);
});

test('normalizeLang：zh/en 前缀归一；其他 → null', () => {
  assert.strictEqual(normalizeLang('zh'), 'zh-CN');
  assert.strictEqual(normalizeLang('zh-TW'), 'zh-CN');
  assert.strictEqual(normalizeLang('en-GB'), 'en');
  assert.strictEqual(normalizeLang('fr'), null);
});

test('解析链：显式 zh-CN/en 直用；auto → 系统语言归一（兜底受支持语言）', () => {
  setLang('en');
  assert.strictEqual(resolvedLang(), 'en');
  setLang('zh-CN');
  assert.strictEqual(resolvedLang(), 'zh-CN');
  setLang('auto');
  // auto 跟随系统（navigator.language / Intl）：en-US 机器得 en，zh 机器得 zh-CN——不变量是受支持语言
  assert.ok(resolvedLang() === 'zh-CN' || resolvedLang() === 'en', `auto 兜底为受支持语言（实际 ${resolvedLang()}）`);
  assert.strictEqual(i18nState.lang, 'auto');
});

test('t() 语言切换语义：setLang 后 t() 结果随语言（响应式依赖读取路径）', () => {
  setLang('zh-CN');
  assert.strictEqual(t('gui.pipeline.label'), '流水线');
  setLang('en');
  assert.strictEqual(t('gui.pipeline.label'), 'Pipeline');
  setLang('auto');
});

test('插值：{n} 替换 + 缺参原样保留 + 缺 key 回退链', () => {
  setLang('zh-CN');
  assert.strictEqual(t('gui.dom.aggregateCount', { n1: 3 }), '聚合根（3）');
  assert.ok(t('gui.dom.overviewTitle', { n1: 2 }).includes('{n2}'), '缺参占位符原样保留');
  assert.strictEqual(t('__no_such_key__'), '__no_such_key__');
});
