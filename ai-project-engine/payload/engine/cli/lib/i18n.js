'use strict';
// i18n — 引擎 CLI / GUI server 共用轻量字典层（engine-i18n D-I1/D-I2）：
// t(key, params) 纯函数 + 语言解析链 + 显式初始化。零运行时依赖，CommonJS。
// 默认态 zh-CN：进程内未显式 initLang 时【不做】环境探测——
//   · 测试进程内调用 main/core 天然钉扎中文断言（机器环境无关，engine-i18n R1）；
//   · 真实 CLI 入口（bin）经 initLang(resolveLang(process.env, --lang)) 显式接管；
//   · GUI server 启动按 settings.lang（auto→环境链）接管，PUT lang 热更新。
// 语义（02 契约 §5）：t 绝不抛错；缺 key 回退 zh 值 → 仍缺返回 key 本身（可见标记，
// 字典 keyset 相等性由 node --test 强制，正常路径不可达）；占位符缺失原样保留。

const zhCN = require('./lang/zh-CN');
const en = require('./lang/en');

const DICTS = { 'zh-CN': zhCN, en };

let currentLang = 'zh-CN';
let current = DICTS['zh-CN'];

// normalizeLang(v)：任意 locale 串 → 'zh-CN' | 'en' | null（非法/未支持）。
// 归一规则（01 §2.2）：zh 前缀 → zh-CN；en 前缀 → en；其余 null（调用方走兜底）。
function normalizeLang(v) {
  const s = String(v ?? '').trim().toLowerCase().replace(/_/g, '-'); // LANG 常见 zh_CN.UTF-8 形态
  if (!s) return null;
  if (s === 'zh' || s.startsWith('zh-')) return 'zh-CN';
  if (s === 'en' || s.startsWith('en-')) return 'en';
  return null;
}

// systemLocale()：运行环境默认 locale（Intl 解析失败安全回退空串）。
function systemLocale() {
  try {
    return (Intl.DateTimeFormat().resolvedOptions().locale) || '';
  } catch {
    return '';
  }
}

// resolveLang(env)：CLI/进程环境链解析（02 §3）：
// ENGINE_LANG > LC_ALL > LANG > LANGUAGE > Intl 解析 locale > zh-CN。
function resolveLang(env) {
  const e = env || {};
  const chain = [e.ENGINE_LANG, e.LC_ALL, e.LANG, e.LANGUAGE, systemLocale()];
  for (const c of chain) {
    const n = normalizeLang(c);
    if (n) return n;
  }
  return 'zh-CN';
}

// initLang(preference?)：显式接管语言。preference 为旗标值（'zh'|'en'|locale 串）或
// undefined —— undefined 时保持 zh-CN 默认（不探测环境，测试钉扎语义）。
function initLang(preference) {
  currentLang = normalizeLang(preference) || 'zh-CN';
  current = DICTS[currentLang];
  return currentLang;
}

function lang() {
  return currentLang;
}

// interpolate(text, params)：{name} 占位符替换；缺参原样保留（可见标记）。
function interpolate(text, params) {
  if (!params) return text;
  return text.replace(/\{(\w+)\}/g, (m, k) => (params[k] === undefined || params[k] === null ? m : String(params[k])));
}

// t(key, params)：字典查找（当前语言 → zh 回退 → key 本身）+ 插值。
function t(key, params) {
  const v = current[key] !== undefined ? current[key] : zhCN[key];
  if (v === undefined || v === null) return key;
  return interpolate(String(v), params);
}

module.exports = { t, initLang, lang, resolveLang, normalizeLang, interpolate, DICTS };
