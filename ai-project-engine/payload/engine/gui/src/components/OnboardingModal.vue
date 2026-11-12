<script setup>
// 首次启动配置向导（三步：引擎位置 → 默认创建位置 → 样式风格；皆可跳过用默认）。
// 触发：settings.onboarded 非 true（新装机/清过 settings.json）；完成即落 onboarded 标记。
import { t } from '../i18n';
import { ref, onMounted } from 'vue';
import { api } from '../api';
import { setMsg, refreshOverview, applyTheme, currentTheme } from '../store';
import { isTauri, pickDirectory } from '../native';

const emit = defineEmits(['done']);

const step = ref(1);
const engineRoot = ref('');
const autoDetect = ref(true);
const parentDir = ref('');
const theme = ref('dark');
const saving = ref(false);
const err = ref('');
const detected = ref(null); // 自动探测结果（effectiveRoot/engineVersion）

onMounted(async () => {
  theme.value = currentTheme();
  try {
    const s = (await api('GET', '/api/settings')).settings;
    engineRoot.value = s.effectiveRoot || '';
    detected.value = s.ok ? { root: s.effectiveRoot, version: s.engineVersion } : null;
    parentDir.value = s.defaultParentDirEffective || '';
  } catch { /* 默认值 */ }
});

async function pickDir() {
  const r = await pickDirectory(t('gui.settings.pickTitle'));
  if (r.native && r.path) { engineRoot.value = r.path; autoDetect.value = false; }
}

async function finish() {
  if (saving.value) return;
  saving.value = true;
  err.value = '';
  const patch = { onboarded: true, theme: theme.value };
  if (!autoDetect.value && engineRoot.value.trim()) patch.engineRoot = engineRoot.value.trim();
  if (parentDir.value.trim()) patch.defaultParentDir = parentDir.value.trim();
  try {
    await api('PUT', '/api/settings', patch);
    applyTheme(theme.value);
    await refreshOverview();
    setMsg(t('gui.onboard.doneToast'));
    emit('done');
  } catch (e) {
    err.value = e.message; // 留在向导内可修正（引擎路径校验失败等）
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <div class="modal-mask">
    <div class="modal wizard">
      <div class="modal-head">
        <h3>{{ t('gui.onboard.welcome') }}</h3>
      </div>
      <div class="wizard-steps">
        <span :class="{ on: step >= 1 }">{{ t('gui.onboard.stepEngine') }}</span>
        <span :class="{ on: step >= 2 }">{{ t('gui.onboard.stepParent') }}</span>
        <span :class="{ on: step >= 3 }">{{ t('gui.onboard.stepTheme') }}</span>
      </div>

      <div v-if="step === 1" class="wizard-body">
        <p class="muted" style="margin:0">{{ t('gui.onboard.step1Intro') }}
          {{ t('gui.onboard.byDefault') }}<b>{{ t('gui.onboard.autoDetect') }}</b>{{ t('gui.onboard.autoDetectLoc') }}{{ detected ? t('gui.onboard.detected', { n1: detected.root, n2: detected.version }) : '' }}。</p>
        <label class="radio-item"><input v-model="autoDetect" type="radio" :value="true"><span>{{ t('gui.onboard.autoDetectRec') }}</span></label>
        <label class="radio-item"><input v-model="autoDetect" type="radio" :value="false"><span>{{ t('gui.onboard.manualSpec') }}</span></label>
        <div v-if="!autoDetect" class="root-input-wrap" style="display:flex;">
          <input v-model="engineRoot" type="text" :placeholder="t('gui.settings.enginePlaceholder')" autocomplete="off" style="flex:1;padding-right:34px;">
          <button type="button" class="icon-btn" :title="isTauri ? t('gui.settings.pickTipNative') : t('gui.onboard.pastePath')" style="position:static;transform:none;" @click="pickDir">
            <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
              <path d="M1.5 4A1.5 1.5 0 0 1 3 2.5h3.2l1.5 2H13A1.5 1.5 0 0 1 14.5 6v6.5A1.5 1.5 0 0 1 13 14H3a1.5 1.5 0 0 1-1.5-1.5V4z"/>
            </svg>
          </button>
        </div>
      </div>

      <div v-else-if="step === 2" class="wizard-body">
        <p class="muted" style="margin:0">{{ t('gui.onboard.step2Body', { n1: parentDir }) }}</p>
        <label class="wiz-field">{{ t('gui.onboard.parentLabel') }}
          <input v-model="parentDir" type="text" placeholder="D:\Project" autocomplete="off">
        </label>
      </div>

      <div v-else class="wizard-body">
        <p class="muted" style="margin:0">{{ t('gui.onboard.step3Body') }}</p>
        <div class="theme-pick">
          <button type="button" class="theme-card" :class="{ on: theme === 'dark' }" @click="theme = 'dark'; applyTheme('dark')">
            <span class="theme-swatch dark"></span>{{ t('gui.settings.themeDarkDefault') }}
          </button>
          <button type="button" class="theme-card" :class="{ on: theme === 'light' }" @click="theme = 'light'; applyTheme('light')">
            <span class="theme-swatch light"></span>{{ t('gui.settings.themeLight') }}
          </button>
        </div>
      </div>

      <div v-if="err" class="err-msg" style="margin-top:8px;">{{ err }}</div>
      <div class="modal-foot">
        <button v-if="step > 1" class="ghost" :disabled="saving" @click="step -= 1">{{ t('gui.wiz.prev') }}</button>
        <span style="flex:1"></span>
        <button v-if="step < 3" @click="step += 1">{{ t('gui.wiz.next') }}</button>
        <button v-else class="primary" :disabled="saving" @click="finish">{{ saving ? t('gui.common.saving') : t('gui.onboard.finishBtn') }}</button>
      </div>
    </div>
  </div>
</template>
