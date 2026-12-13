<script setup>
// 应用壳：一体化标题栏（渐变品牌条 + 导航 + 窗口控制，真客户端化 D-C1）+ 视图路由 + 页脚
// 去浏览器痕迹（D-C2）：confirm→应用内对话框、http(s)/mailto 外链走系统浏览器、屏蔽 F5/Ctrl+R、右键菜单仅输入区放行
// 添加流（engine-gui-addflow）：列表页工具条退役 → 右下 FAB 唯一入口 + #/add 独立添加页；「刷新总览」缩为导航条右端安静小钮
import { t } from './i18n';
import { computed, onMounted, onUnmounted, watch, TransitionGroup } from 'vue';
import { api } from './api';
import { route } from './router';
import { store, setMsg, refreshOverview, projectById, confirmAction } from './store';
import ListView from './views/ListView.vue';
import DetailView from './views/DetailView.vue';
import AddView from './views/AddView.vue';
import SettingsView from './views/SettingsView.vue';
import StacksView from './views/StacksView.vue';
import StackDetailView from './views/StackDetailView.vue';
import AboutView from './views/AboutView.vue';
import OnboardingModal from './components/OnboardingModal.vue';
import ConfirmDialog from './components/ConfirmDialog.vue';
import WindowControls from './components/WindowControls.vue';
import { isTauri, openExternal } from './native';
import { applyTheme, currentTheme } from './store';

// 首启向导：settings.onboarded 非 true 时弹（新装机/清空 settings.json）
const onboarding = computed(() => store.engine !== null && store.engine.onboarded !== true);

// 窗口标题随路由/项目联动（任务栏/Alt-Tab 显示当前上下文；浏览器模式无窗口概念，跳过）
// （真缺陷修复保留：currentTitle() 独立取标题——上轮 syncTitle 局部变量遮蔽 t() 函数的修复，D-WN-8 永久保留项）
const APP_TITLE = t('gui.app.title');
function currentTitle() {
  let title = APP_TITLE;
  if (route.view === 'project') {
    const p = projectById(route.projectId);
    if (p) title = `${p.note || p.root} — ${APP_TITLE}`;
  } else if (route.view === 'settings') title = t('gui.app.titleSettings', { n1: APP_TITLE });
  else if (route.view === 'stacks') title = t('gui.app.titleStacks', { n1: APP_TITLE });
  else if (route.view === 'stack-detail') title = t('gui.app.titleStackDetail', { n1: route.stackName, n2: APP_TITLE });
  else if (route.view === 'add') title = t('gui.app.titleAdd', { n1: APP_TITLE });
  else if (route.view === 'about') title = t('gui.app.titleAbout', { n1: APP_TITLE });
  return title;
}
// Tauri 回滚形态走 setTitle；浏览器模式无窗口概念跳过（WinUI3 网页壳桥接已随全原生客户端移除，D-WN-8）
function syncTitle() {
  if (!isTauri) return;
  import('@tauri-apps/api/window').then(({ getCurrentWindow }) => getCurrentWindow().setTitle(currentTitle())).catch(() => {});
}
watch([() => route.view, () => route.projectId, () => route.stackName, () => store.projects.length], syncTitle);

// ── 去浏览器痕迹（桌面壳拦刷新/右键，门控=isTauri；外链两种形态都拦——WebView 内就地导航会顶掉整个应用） ──
function onGlobalClick(e) {
  const a = e.target.closest && e.target.closest('a');
  if (!a) return;
  const href = a.getAttribute('href') || '';
  if (!/^(https?:|mailto:)/i.test(href)) return; // #/ 路由与 .md 相对链接不拦（DocsSection 自有 openDoc 拦截）
  e.preventDefault();
  openExternal(href);
}
function onKeydown(e) {
  // F5 / Ctrl+R / Ctrl+Shift+R：网页刷新语义与客户端无关（数据刷新走「刷新总览」小钮）
  if (e.key === 'F5' || ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'r')) e.preventDefault();
}
function onContextmenu(e) {
  // WebView2 默认右键菜单带后退/刷新等浏览器项——仅输入区放行（保留复制粘贴）
  const t = e.target;
  if (!(t.closest && t.closest('input, textarea, [contenteditable="true"], [contenteditable=""]'))) e.preventDefault();
}

// 顶栏快捷切换主题（落 settings + 即时应用；图标读响应式 store.theme——localStorage 非响应式不可作依赖）
const themeIcon = computed(() => (store.theme === 'light' ? '☀' : '☾'));
async function toggleTheme() {
  const next = (store.theme || currentTheme()) === 'light' ? 'dark' : 'light';
  applyTheme(next);
  try { await api('PUT', '/api/settings', { theme: next }); } catch { /* 本地已应用，落盘失败不打断 */ }
}

// Toast 类型图标（antd message 语义：success/error/info/warning）
const toastIcon = (type) => ({ success: '✓', error: '✕', info: 'ℹ', warning: '⚠' }[type] || 'ℹ');

const badgeText = () => {
  const e = store.engine;
  if (!e) return 'engine …';
  if (!e.ok) return t('gui.app.engineDown');
  const tail = (e.effectiveRoot || '').split(/[\\/]/).pop();
  const src = e.source === 'manual' ? t('gui.app.srcManual') : t('gui.app.srcAuto');
  return `engine-cli ${e.engineVersion || '?'} · ${tail}（${src}）`;
};
const badgeTitle = () => {
  const e = store.engine;
  if (!e || !e.ok) return t('gui.app.engineDownHint');
  return t('gui.app.engineStatus', { n1: e.effectiveRoot, n2: e.source === 'manual' ? t('gui.settings.sourceManual') : t('gui.onboard.autoDetect') });
};

function goAdd() {
  location.hash = '#/add';
}

// 壳菜单命令分发已随 WinUI3 网页壳桥接移除（D-WN-8）——原生壳的菜单在壳侧 XAML 直连，不再经页面分发。

onMounted(() => {
  document.addEventListener('click', onGlobalClick, true);
  if (isTauri) { // 桌面壳拦刷新/右键；浏览器模式保持原生网页行为
    document.addEventListener('keydown', onKeydown, true);
    document.addEventListener('contextmenu', onContextmenu);
  }
  syncTitle();
  refreshOverview().catch((e) => setMsg(t('gui.app.initFailed', { n1: e.message }), true));
});
onUnmounted(() => {
  document.removeEventListener('click', onGlobalClick, true);
  document.removeEventListener('keydown', onKeydown, true);
  document.removeEventListener('contextmenu', onContextmenu);
});
</script>

<template>
  <!-- Win11 原生扁平标题栏：drag region 标注在容器与静态子元素上（Tauri 按事件目标判属性）；按钮不加即仍可点。
       渐变仅存品牌砖；导航下移至 app-nav。.tauri 标记：壳内窗口控制贴角（右零 padding），浏览器模式由 CSS 补回右距 -->
  <nav class="top-nav" :class="{ tauri: isTauri }" data-tauri-drag-region>
    <div class="nav-left" data-tauri-drag-region>
      <svg class="nav-logo" viewBox="0 0 64 64" aria-hidden="true" data-tauri-drag-region><defs><linearGradient id="lg-nav" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#3b6fd4"/><stop offset="1" stop-color="#7c5cd6"/></linearGradient></defs><rect width="64" height="64" rx="14" fill="url(#lg-nav)"/><g color="#fff"><polygon points="32,12 51,22 32,32 13,22" fill="currentColor" stroke="currentColor" stroke-width="3" stroke-linejoin="round"/><polyline points="13,32 32,42 51,32" fill="none" stroke="currentColor" stroke-width="5" stroke-linecap="round" stroke-linejoin="round" opacity=".8"/><polyline points="13,42 32,52 51,42" fill="none" stroke="currentColor" stroke-width="5" stroke-linecap="round" stroke-linejoin="round" opacity=".55"/></g></svg>
      <h1 data-tauri-drag-region>engine <span data-tauri-drag-region>{{ t('gui.app.workbenchWord') }}</span></h1>
    </div>
    <div class="nav-right" role="toolbar" :aria-label="t('gui.app.windowControls')">
      <button type="button" class="tb-icon-btn" :title="currentTheme() === 'light' ? t('gui.app.toDark') : t('gui.app.toLight')" @click="toggleTheme">{{ themeIcon }}</button>
      <WindowControls />
    </div>
  </nav>
  <!-- 主导航条：无框下划线 tab（frontend-design 2026-11-14 二次整改——静语系）；「刷新总览」在列表页汇总带 -->
  <nav class="app-nav" :aria-label="t('gui.app.mainNav')">
    <a href="#/" class="nav-tab" :class="{ on: route.view === 'list' || route.view === 'project' || route.view === 'add' }">{{ t('gui.app.navProjects') }}</a>
    <a href="#/stacks" class="nav-tab" :class="{ on: route.view === 'stacks' || route.view === 'stack-detail' }">{{ t('gui.stacks.title') }}</a>
    <a href="#/settings" class="nav-tab" :class="{ on: route.view === 'settings' }">{{ t('gui.app.navSettings') }}</a>
    <a href="#/about" class="nav-tab" :class="{ on: route.view === 'about' }">{{ t('gui.app.navAbout') }}</a>
    <span v-if="store.engine && store.engine.ok" class="nav-badge" :title="badgeTitle()">{{ badgeText() }}</span>
  </nav>
  <!-- 消息通知（antd message 风格，D-P4）：顶部居中堆叠、类型图标、滑入淡出 -->
  <div class="toast-wrap" aria-live="polite">
    <TransitionGroup name="toast">
      <div v-for="t in store.toasts" :key="t.id" class="toast" :class="t.type" role="status">
        <span class="toast-ic" aria-hidden="true">{{ toastIcon(t.type) }}</span>
        <span class="toast-text">{{ t.text }}</span>
      </div>
    </TransitionGroup>
  </div>

  <main>
    <ListView v-if="route.view === 'list'" />
    <AddView v-else-if="route.view === 'add'" />
    <DetailView v-else-if="route.view === 'project'" :key="route.projectId" :project-id="route.projectId" />
    <SettingsView v-else-if="route.view === 'settings'" />
    <AboutView v-else-if="route.view === 'about'" />
    <StacksView v-else-if="route.view === 'stacks'" />
    <StackDetailView v-else-if="route.view === 'stack-detail'" :key="route.stackName" />
  </main>

  <!-- Material 风格 FAB（engine-gui-addflow D-AF-2）：列表视图右下唯一添加入口 → #/add -->
  <button v-if="route.view === 'list'" id="add-fab" class="fab" type="button" :title="t('gui.app.addTip')" :aria-label="t('gui.app.addTip')" @click="goAdd">
    <svg width="22" height="22" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M8 2.5v11M2.5 8h11"/></svg>
  </button>

  <OnboardingModal v-if="onboarding" @done="refreshOverview().catch(() => {})" />
  <!-- 应用内确认对话框宿主（store.confirmAction 的渲染位） -->
  <ConfirmDialog v-if="store.confirmState" />
</template>
