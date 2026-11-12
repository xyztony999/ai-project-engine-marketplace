<script setup>
// Win11 风格分段窗口控制（最小化/最大化还原/关闭）——真客户端化 D-C1。
// 仅桌面壳渲染（浏览器模式无窗口可控制）；渐变标题栏右端嵌入式，见 App.vue / styles.css .win-controls。
// 依赖 capabilities 的 core:window:allow-*（minimize/toggle-maximize/close/is-maximized）与 core:event（onResized）。
import { t } from '../i18n';
import { ref, onMounted, onUnmounted } from 'vue';
import { isTauri } from '../native';

const ready = ref(false);
const maximized = ref(false);
let win = null;
let unlisten = null;

onMounted(async () => {
  if (!isTauri) return;
  try {
    const { getCurrentWindow } = await import('@tauri-apps/api/window');
    win = getCurrentWindow();
    maximized.value = await win.isMaximized();
    // 尺寸变化（最大化/还原/Win+方向键贴靠）即复查状态，切换 □/❐ 图标
    unlisten = await win.onResized(async () => {
      try { maximized.value = await win.isMaximized(); } catch { /* 窗口已关 */ }
    });
    ready.value = true;
  } catch (e) {
    console.warn('[WindowControls] 窗口 API 不可用:', e);
  }
});
onUnmounted(() => {
  if (unlisten) { unlisten(); unlisten = null; }
});

const minimize = () => { if (win) win.minimize(); };
const toggleMaximize = () => { if (win) win.toggleMaximize(); };
const close = () => { if (win) win.close(); };
</script>

<template>
  <div v-if="ready" class="win-controls">
    <button type="button" class="wc-btn" :aria-label="t('gui.win.minimize')" :title="t('gui.win.minimize')" @click="minimize">
      <svg width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><path d="M0 5h10" stroke="currentColor" stroke-width="1"/></svg>
    </button>
    <button type="button" class="wc-btn" :aria-label="maximized ? t('gui.win.restore') : t('gui.win.maximize')" :title="maximized ? t('gui.win.unmaximize') : t('gui.win.maximize')" @click="toggleMaximize">
      <svg v-if="!maximized" width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><rect x="0.5" y="0.5" width="9" height="9" fill="none" stroke="currentColor" stroke-width="1"/></svg>
      <svg v-else width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><path d="M2.5 2.5v-2h7v7h-2" fill="none" stroke="currentColor" stroke-width="1"/><rect x="0.5" y="2.5" width="7" height="7" fill="none" stroke="currentColor" stroke-width="1"/></svg>
    </button>
    <button type="button" class="wc-btn wc-close" :aria-label="t('gui.win.close')" :title="t('gui.win.close')" @click="close">
      <svg width="10" height="10" viewBox="0 0 10 10" aria-hidden="true"><path d="M0 0l10 10M10 0L0 10" stroke="currentColor" stroke-width="1"/></svg>
    </button>
  </div>
</template>
