// 全局状态（组合式，无 pinia）：舰队总览 + 引擎设置 + 全局消息 + 主题 + 语言（engine-i18n D-I2）
import { reactive } from 'vue';
import { api } from './api';
import { t, setLang, i18nState } from './i18n';

export const store = reactive({
  projects: [],
  engine: null, // /api/settings 的 settings 对象（含 effectiveRoot/source/ok/error/theme/onboarded）
  toasts: [],   // antd 风格消息队列（D-P4）：{id, text, type: success|error|info|warning}
  msgText: '',  // 兼容保留（旧单条消息位，已不再渲染）
  msgErr: false,
  theme: null, // 当前主题（响应式；applyTheme 维护，图标/菜单据此渲染）
  moduleLayout: null, // 功能模块显示形态（读到设置前为空，分区按 cards 处理；engine-gui-project-modules D-PM-12）
  confirmState: null, // 应用内确认对话框（真客户端化）：{title, message, confirmText, danger, settle}
});

// 应用内确认（真客户端化 D-C2）：promise 化替代浏览器 confirm()——App.vue 据 confirmState 渲染 ConfirmDialog。
// 默认红色确认钮（现有调用均为摘除/移除/放弃类操作）。
export function confirmAction(opts) {
  return new Promise((resolve) => {
    store.confirmState = {
      title: opts.title || t('gui.confirm.defaultTitle'),
      message: opts.message || '',
      confirmText: opts.confirmText || t('gui.confirm.ok'),
      choices: null, // 二选模式（向导导入的多选走 confirmChoice，互不影响）
      settle(v) {
        store.confirmState = null;
        resolve(v);
      },
    };
  });
}

// 多选确认（engine-gui-wizard-import D-WI-2）：choices=[{label, value}] 逐项渲染，resolve 选中 value；
// Esc/遮罩点击/取消项 → null。三选模式不绑 Enter 默认项（ConfirmDialog 内处理），防误触替换。
export function confirmChoice(opts) {
  return new Promise((resolve) => {
    store.confirmState = {
      title: opts.title || t('gui.confirm.defaultTitle'),
      message: opts.message || '',
      confirmText: '',
      choices: opts.choices || [],
      settle(v) {
        store.confirmState = null;
        resolve(v);
      },
    };
  });
}

// 主题：settings.json 持久化 + localStorage 即时缓存（下次启动免闪）
export function applyTheme(theme) {
  const th = theme === 'light' ? 'light' : 'dark'; // 局部名避让 i18n 的 t（engine-i18n）
  document.documentElement.setAttribute('data-theme', th);
  store.theme = th; // 响应式更新（图标等依赖方即时重渲）
  try { localStorage.setItem('engine-gui-theme', th); } catch { /* 隐私模式 */ }
}
export function currentTheme() {
  if (store.theme) return store.theme;
  try { return localStorage.getItem('engine-gui-theme') || 'dark'; } catch { return 'dark'; }
}

// 语言（engine-i18n D-I2）：settings.lang 持久化 + localStorage 即时缓存（沿 theme 双写先例）。
// applyLang 设置页保存后调用（内存态即时生效）；cachedLang 供 main.js 启动早期免闪；
// refreshOverview 合流远端 settings.lang（服务端为持久事实源，与 theme 同语义）。
const LANG_KEY = 'engine-gui-lang';
export function applyLang(pref) {
  setLang(pref);
  try { localStorage.setItem(LANG_KEY, pref); } catch { /* 隐私模式 */ }
}
export function cachedLang() {
  try { return localStorage.getItem(LANG_KEY); } catch { return null; }
}
export function currentLangPref() {
  return i18nState.lang;
}

// 功能模块显示形态（engine-gui-project-modules D-PM-12）：全局一份，服务端为持久事实源。
// 设置页与详情页功能模块区读同一个 store.moduleLayout；保存先落库成功再换（失败形态不变并提示）。
export const MODULE_LAYOUTS = ['cards', 'list', 'board'];
export function normalizeModuleLayout(v) { return MODULE_LAYOUTS.includes(v) ? v : 'cards'; }
export function applyModuleLayout(v) { store.moduleLayout = normalizeModuleLayout(v); }
export async function saveModuleLayout(v) {
  try {
    const r = await api('PUT', '/api/settings', { moduleLayout: v });
    applyModuleLayout(r.settings.moduleLayout); // 以服务端回读为准
    return true;
  } catch (e) {
    setMsg(t('gui.modules.layoutSaveFailed', { n1: e.message }), true);
    return false;
  }
}

// 消息通知（antd message 语义，D-P4）：顶部居中堆叠 Toast；success/info 3.6s、error/warning 6s 自动消隐
let toastSeq = 0;
export function setMsg(text, err, type) {
  if (!text) return;
  const item = { id: ++toastSeq, text, type: type || (err ? 'error' : 'success') }; // 局部名避让 i18n 的 t
  store.toasts.push(item);
  if (store.toasts.length > 4) store.toasts.shift(); // 最多同屏 4 条（antd 同款节流）
  const life = item.type === 'error' || item.type === 'warning' ? 6000 : 3600;
  setTimeout(() => {
    const i = store.toasts.findIndex((x) => x.id === item.id);
    if (i >= 0) store.toasts.splice(i, 1);
  }, life);
}

export async function refreshOverview() {
  const [ov, st] = await Promise.all([api('GET', '/api/overview'), api('GET', '/api/settings')]);
  store.projects = ov.projects;
  store.engine = st.settings;
  applyModuleLayout(st.settings.moduleLayout); // 老服务端没有这个键 → undefined → 归一成 cards
  if (st.settings.theme) applyTheme(st.settings.theme);
  // 语言合流：远端 settings.lang 与当前内存态不一致时以远端为准（沿 theme 语义）
  const remoteLang = st.settings.lang || 'auto';
  if (remoteLang !== i18nState.lang) {
    setLang(remoteLang);
    try { localStorage.setItem(LANG_KEY, remoteLang); } catch { /* 隐私模式 */ }
  }
}

export function projectById(id) {
  return store.projects.find((p) => p.id === id) || null;
}
