<script setup>
// 设置视图：全局引擎位置（显式保存——校验+落库+core 热更新一次完成，03 §4 交互）+ 界面语言（engine-i18n D-I2）
import { ref, computed, onMounted } from 'vue';
import { api } from '../api';
import { store, setMsg, refreshOverview, applyTheme, applyLang, applyModuleLayout, saveModuleLayout } from '../store';
import { isTauri, pickDirectory } from '../native';
import { t, i18nState, resolvedLang } from '../i18n';

// 选中态读响应式 store.theme（顶栏快捷切换即时反映，localStorage/current 非响应式源只作兜底）
const theme = computed(() => store.theme || (current.value && current.value.theme) || 'dark');
// 功能模块显示形态（engine-gui-project-modules D-PM-12）：选中态读同一个响应式 store（与详情页标题行同步）
const moduleLayout = computed(() => store.moduleLayout || 'cards');
async function pickModuleLayout(v) { // 参数名避让 i18n 的 t（engine-i18n）
  if (v === moduleLayout.value) return;
  const ok = await saveModuleLayout(v);
  if (ok) setMsg(t('gui.settings.moduleLayoutSaved', { n1: v === 'cards' ? t('gui.modules.layoutCards') : v === 'list' ? t('gui.modules.layoutList') : t('gui.modules.layoutBoard') }));
}
async function saveTheme(v) { // 参数名避让 i18n 的 t（engine-i18n）
  try {
    const r = await api('PUT', '/api/settings', { theme: v });
    current.value = r.settings;
    applyTheme(v);
    setMsg(t('gui.settings.themeSaved', { n1: v === 'light' ? t('gui.settings.themeLight') : t('gui.settings.themeDark') }));
  } catch (e) {
    setMsg(t('gui.settings.themeSaveFailed', { n1: e.message }), true);
  }
}

// 语言三选（auto/zh-CN/en）：保存即 applyLang（内存态即时生效 + localStorage 缓存）；
// 服务端同步热更新（server PUT lang → initLang），API 错误串随新语言（engine-i18n 02 §2）。
const lang = computed(() => i18nState.lang);
async function saveLang(v) {
  try {
    const r = await api('PUT', '/api/settings', { lang: v });
    current.value = r.settings;
    applyLang(v);
    setMsg(t('gui.settings.langSaved'));
  } catch (e) {
    setMsg(t('gui.settings.langSaveFailed', { n1: e.message }), true);
  }
}

const input = ref('');
const parentInput = ref('');
const verify = ref({ text: '', err: false });
const current = ref(null); // 当前生效（含 ok/engineVersion/source/effectiveRoot/defaultParentDir*）
const saving = ref(false);

const sourceText = computed(() => {
  if (!current.value) return '…';
  if (!current.value.ok) return t('gui.settings.unavailable');
  return current.value.source === 'manual' ? t('gui.settings.sourceManual') : t('gui.settings.sourceAuto');
});

const engineChanged = computed(() => input.value.trim() !== ((current.value && current.value.effectiveRoot) || ''));
const parentChanged = computed(() => parentInput.value.trim() !== ((current.value && current.value.defaultParentDir) || ''));

async function load() {
  try {
    const s = (await api('GET', '/api/settings')).settings;
    current.value = s;
    applyModuleLayout(s.moduleLayout); // 页面取到设置也合流（Gate 1 第二轮 I2-3）
    input.value = s.effectiveRoot || '';
    parentInput.value = s.defaultParentDir || '';
    verify.value = { text: '', err: false };
  } catch (e) {
    current.value = { ok: false, error: e.message, effectiveRoot: null };
  }
}
onMounted(load);

async function saveEngine(rawVal) {
  if (saving.value) return;
  saving.value = true;
  try {
    const r = await api('PUT', '/api/settings', { engineRoot: rawVal === undefined ? (input.value.trim() || null) : rawVal });
    current.value = r.settings;
    input.value = r.settings.effectiveRoot || '';
    verify.value = { text: '', err: false };
    setMsg(t('gui.settings.engineSaved'));
    await refreshOverview();
  } catch (e) {
    verify.value = { text: t('gui.settings.verifyFailed', { n1: e.message }), err: true };
  } finally {
    saving.value = false;
  }
}

async function saveParent(reset) {
  if (saving.value) return;
  saving.value = true;
  try {
    const r = await api('PUT', '/api/settings', { defaultParentDir: reset ? null : (parentInput.value.trim() || null) });
    current.value = r.settings;
    parentInput.value = r.settings.defaultParentDir || '';
    setMsg(reset ? t('gui.settings.parentResetToast') : t('gui.settings.parentSaved'));
  } catch (e) {
    setMsg(t('gui.settings.parentSaveFailed', { n1: e.message }), true);
  } finally {
    saving.value = false;
  }
}

function onInput() {
  verify.value = engineChanged.value
    ? { text: t('gui.settings.unsavedHint'), err: false }
    : { text: '', err: false };
}

async function pickDir() {
  const r = await pickDirectory(t('gui.settings.pickTitle'));
  if (!r.native) {
    setMsg(r.error ? t('gui.settings.pickFailed') : t('gui.settings.pickBrowserHint'), true);
    return;
  }
  if (r.path) { input.value = r.path; onInput(); }
}
</script>

<template>
  <section id="view-settings" class="view">
    <div class="detail-section">
      <h3>{{ t('gui.settings.engineTitle') }}</h3>
      <p class="muted">{{ t('gui.settings.engineHint') }}</p>
      <div class="settings-form">
        <div class="root-input-wrap">
          <input v-model="input" type="text" :placeholder="t('gui.settings.enginePlaceholder')" autocomplete="off" :disabled="saving" @input="onInput">
          <button type="button" class="icon-btn" :title="isTauri ? t('gui.settings.pickTipNative') : t('gui.settings.pickTipBrowser')" :aria-label="t('gui.settings.pickLabel')" @click="pickDir">
            <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
              <path d="M1.5 4A1.5 1.5 0 0 1 3 2.5h3.2l1.5 2H13A1.5 1.5 0 0 1 14.5 6v6.5A1.5 1.5 0 0 1 13 14H3a1.5 1.5 0 0 1-1.5-1.5V4z"/>
            </svg>
          </button>
        </div>
        <button :disabled="!engineChanged || !input.trim() || saving" @click="saveEngine()">{{ saving ? t('gui.common.saving') : t('gui.common.save') }}</button>
        <button class="ghost" :disabled="saving || (current && current.source !== 'manual')" @click="saveEngine(null)">{{ t('gui.settings.autoDetectRestore') }}</button>
      </div>
      <div class="muted settings-verify">{{ verify.err ? '' : verify.text }}</div>
      <div v-if="verify.err" class="err-msg">{{ verify.text }}</div>
      <div class="settings-now">
        <div>{{ t('gui.settings.currentEffective') }}<code>{{ current && current.ok ? current.effectiveRoot : t('gui.settings.unavailableParen') }}</code></div>
        <div>{{ t('gui.settings.sourceLabel') }}{{ sourceText }}<template v-if="current && current.ok"> · engine-cli {{ current.engineVersion || '?' }}</template></div>
        <div v-if="current && !current.ok" class="err-msg">{{ current.error }}</div>
      </div>
    </div>

    <div class="detail-section">
      <h3>{{ t('gui.settings.styleTitle') }}</h3>
      <p class="muted">{{ t('gui.settings.styleHint') }}</p>
      <div class="theme-pick">
        <button type="button" class="theme-card" :class="{ on: theme === 'dark' }" @click="saveTheme('dark')">
          <span class="theme-swatch dark"></span>{{ t('gui.settings.themeDarkDefault') }}
        </button>
        <button type="button" class="theme-card" :class="{ on: theme === 'light' }" @click="saveTheme('light')">
          <span class="theme-swatch light"></span>{{ t('gui.settings.themeLight') }}
        </button>
      </div>
    </div>

    <div class="detail-section module-layout-pick">
      <h3>{{ t('gui.modules.layoutLabel') }}</h3>
      <p class="muted">{{ t('gui.settings.moduleLayoutHint') }}</p>
      <div class="theme-pick" role="group" :aria-label="t('gui.modules.layoutLabel')">
        <button type="button" class="theme-card" :class="{ on: moduleLayout === 'cards' }" :aria-pressed="moduleLayout === 'cards' ? 'true' : 'false'" @click="pickModuleLayout('cards')">{{ t('gui.settings.moduleLayoutCardsDefault') }}</button>
        <button type="button" class="theme-card" :class="{ on: moduleLayout === 'list' }" :aria-pressed="moduleLayout === 'list' ? 'true' : 'false'" @click="pickModuleLayout('list')">{{ t('gui.modules.layoutList') }}</button>
        <button type="button" class="theme-card" :class="{ on: moduleLayout === 'board' }" :aria-pressed="moduleLayout === 'board' ? 'true' : 'false'" @click="pickModuleLayout('board')">{{ t('gui.modules.layoutBoard') }}</button>
      </div>
    </div>

    <div class="detail-section">
      <h3>{{ t('gui.settings.langTitle') }}</h3>
      <p class="muted">{{ t('gui.settings.langHint') }}</p>
      <div class="theme-pick">
        <button type="button" class="theme-card" :class="{ on: lang === 'auto' }" @click="saveLang('auto')">
          {{ t('gui.settings.langAuto') }}<span v-if="lang === 'auto'" class="muted" style="font-size:12px;font-weight:400;">（{{ resolvedLang() === 'zh-CN' ? t('gui.settings.langIsZh') : t('gui.settings.langIsEn') }}）</span>
        </button>
        <button type="button" class="theme-card" :class="{ on: lang === 'zh-CN' }" @click="saveLang('zh-CN')">
          {{ t('gui.settings.langZh') }}
        </button>
        <button type="button" class="theme-card" :class="{ on: lang === 'en' }" @click="saveLang('en')">
          {{ t('gui.settings.langEn') }}
        </button>
      </div>
    </div>

    <div class="detail-section">
      <h3>{{ t('gui.settings.parentTitle') }}</h3>
      <p class="muted">{{ t('gui.settings.parentHint') }}</p>
      <div class="settings-form">
        <div class="root-input-wrap">
          <input v-model="parentInput" type="text" :placeholder="t('gui.settings.parentPlaceholder')" autocomplete="off" :disabled="saving">
        </div>
        <button :disabled="!parentChanged || saving" @click="saveParent(false)">{{ t('gui.common.save') }}</button>
        <button class="ghost" :disabled="saving || !parentChanged" @click="saveParent(true)">{{ t('gui.settings.parentResetBtn') }}</button>
      </div>
      <div class="settings-now">
        <div>{{ t('gui.settings.platformDefault') }}<code>{{ current && current.defaultParentDirEffective || '—' }}</code></div>
      </div>
    </div>
  </section>
</template>
