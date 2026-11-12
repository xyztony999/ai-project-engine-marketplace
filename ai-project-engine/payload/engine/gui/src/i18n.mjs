// i18n.mjs — GUI 界面轻量字典层（engine-i18n D-I1/D-I2/D-I6）：
// 响应式 t(key, params) + 语言解析链，零运行时依赖（Vue reactive 复用既有依赖）。
// .mjs 使 Node 无视仓内 commonjs 强制按 ESM 解析，node --test 直测（沿 timefmt.mjs 先例）。
// 语言态：store.lang（'auto'|'zh-CN'|'en'）双写持久化（settings.lang + localStorage，沿 theme 先例），
// 本模块只持响应式状态与解析；持久化在 store.js（applyLang/syncLang）。
// t() 在模板/计算属性中调用时读取 i18nState.lang（reactive 属性访问即依赖收集）——
// 切语言后所有引用点自动重渲，免刷新（D-I6）。与 cli/lib/i18n.js 同构语义：
// 缺 key 回退 zh 值 → 仍缺返回 key 本身；占位符缺参原样保留；绝不抛错。
import { reactive } from 'vue';
import zhCN from './lang/zh-CN.mjs';
import en from './lang/en.mjs';

const DICTS = { 'zh-CN': zhCN, en };

export const i18nState = reactive({ lang: 'auto' }); // 由 store.syncLang/applyLang 维护

// normalizeLang(v)：任意 locale 串 → 'zh-CN' | 'en' | null（非法/未支持；zh/en 前缀归一）。
export function normalizeLang(v) {
  const s = String(v ?? '').trim().toLowerCase().replace(/_/g, '-'); // LANG 常见 zh_CN.UTF-8 形态
  if (!s) return null;
  if (s === 'zh' || s.startsWith('zh-')) return 'zh-CN';
  if (s === 'en' || s.startsWith('en-')) return 'en';
  return null;
}

// systemLocale()：浏览器系统 locale；非浏览器环境（node --test）兜底 zh-CN（D-L2 同款防御）。
export function systemLocale() {
  try {
    return (typeof navigator !== 'undefined' && navigator.language) || 'zh-CN';
  } catch {
    return 'zh-CN';
  }
}

// resolvedLang()：当前生效语言。显式 zh-CN/en 直用；auto（或缺省）→ 系统语言归一（兜底 zh-CN）。
export function resolvedLang() {
  const pref = i18nState.lang;
  if (pref === 'zh-CN' || pref === 'en') return pref;
  return normalizeLang(systemLocale()) || 'zh-CN';
}

// setLang(preference)：仅接受三值；非法回退 auto（纯内存态，持久化由 store 负责）。
export function setLang(preference) {
  i18nState.lang = preference === 'zh-CN' || preference === 'en' ? preference : 'auto';
}

// interpolate(text, params)：{name} 占位符替换；缺参原样保留（可见标记）。
export function interpolate(text, params) {
  if (!params) return text;
  return text.replace(/\{(\w+)\}/g, (m, k) => (params[k] === undefined || params[k] === null ? m : String(params[k])));
}

// t(key, params)：字典查找（当前语言 → zh 回退 → key 本身）+ 插值。
export function t(key, params) {
  const dict = DICTS[resolvedLang()];
  const v = dict[key] !== undefined ? dict[key] : zhCN[key];
  if (v === undefined || v === null) return key;
  return interpolate(String(v), params);
}
