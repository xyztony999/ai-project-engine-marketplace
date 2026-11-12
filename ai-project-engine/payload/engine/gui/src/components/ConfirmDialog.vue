<script setup>
// 应用内确认对话框（真客户端化：替代浏览器原生 confirm()——WebView2 的 confirm 是网页式弹窗）。
// 两种形态（engine-gui-wizard-import 扩展多选，二选语义不变）：
//   confirmAction({title, message, confirmText}) → Promise<boolean>（Esc/遮罩=false，Enter=确认）
//   confirmChoice({title, message, choices})     → Promise<value|null>（Esc/遮罩=null；不绑 Enter 默认项，防误触）
// store.confirmAction/confirmChoice 产出 confirmState；本组件为全局唯一宿主（App.vue 挂载）。
// 复用现有 modal-mask/modal/modal-foot 体系。
import { t } from '../i18n';
import { onMounted, onUnmounted } from 'vue';
import { store } from '../store';

function settle(v) {
  if (store.confirmState) store.confirmState.settle(v);
}

// 遮罩/Esc 统一出口：多选态=取消（null），二选态=false
function dismiss() {
  settle(store.confirmState && store.confirmState.choices ? null : false);
}

function onKey(e) {
  if (e.key === 'Escape') { e.stopPropagation(); dismiss(); }
  else if (e.key === 'Enter' && store.confirmState && !store.confirmState.choices) { e.stopPropagation(); settle(true); }
}

onMounted(() => document.addEventListener('keydown', onKey, true));
onUnmounted(() => document.removeEventListener('keydown', onKey, true));
</script>

<template>
  <div class="modal-mask confirm-mask" @click.self="dismiss()">
    <div class="modal confirm">
      <div class="modal-head">
        <h3>{{ store.confirmState.title }}</h3>
      </div>
      <div class="confirm-body">{{ store.confirmState.message }}</div>
      <div class="modal-foot">
        <template v-if="store.confirmState.choices && store.confirmState.choices.length">
          <button v-for="c in store.confirmState.choices" :key="String(c.value)" type="button" class="confirm-choice" @click="settle(c.value)">{{ c.label }}</button>
        </template>
        <template v-else>
          <button type="button" @click="settle(false)">{{ t('gui.confirm.cancel') }}</button>
          <button type="button" class="confirm-ok" @click="settle(true)">{{ store.confirmState.confirmText || t('gui.confirm.ok') }}</button>
        </template>
      </div>
    </div>
  </div>
</template>
