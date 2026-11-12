<script setup>
// 新建技术栈向导（engine-gui-stacks 03 §3）：两步——信息 → 预览确认。
// 落地 = 引擎目录 profiles/<name>/ 骨架（槽位化模板）+ check 回显；不激活（D-S4）。
import { t } from '../i18n';
import { ref, computed } from 'vue';
import { api } from '../api';
import { setMsg } from '../store';

const emit = defineEmits(['close', 'created']);

const step = ref(1);
const name = ref('');
const title = ref('');
const layers = ref(['backend']);
const envText = ref('');
const creating = ref(false);
const err = ref('');

const NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;
const ENV_RE = /^[A-Z][A-Z0-9_]*$/;
const nameOk = computed(() => NAME_RE.test(name.value));
const envList = computed(() => envText.value.split(/[,，\s]+/).map((s) => s.trim()).filter(Boolean));
const envOk = computed(() => envList.value.every((k) => ENV_RE.test(k)));
const step1Ok = computed(() => nameOk.value && envOk.value);
const effLayers = computed(() => (layers.value.length ? layers.value : ['backend']));

async function create() {
  if (creating.value) return;
  creating.value = true;
  err.value = '';
  try {
    const r = await api('POST', '/api/stacks', {
      name: name.value.trim(),
      title: title.value.trim(),
      layers: effLayers.value,
      requiresEnv: envList.value,
    });
    const c = r.check;
    setMsg(t('gui.wiz.createdToast', { n1: r.stack.name, n2: c.verdict, n3: c.summary.warn ? t('gui.wiz.checkWarnNote', { n1: c.summary.warn }) : t('gui.wiz.checkAllGreen') }));
    emit('created', r.stack.name);
  } catch (e) {
    err.value = e.message; // E-STK-*：弹层内联重试
  } finally {
    creating.value = false;
  }
}
</script>

<template>
  <div class="modal-mask" @click.self="emit('close')">
    <div class="modal wizard" style="width:min(560px, calc(100vw - 48px));">
      <div class="modal-head">
        <h3>{{ t('gui.wiz.stackTitle') }}</h3>
        <button class="ghost" @click="emit('close')">✕</button>
      </div>
      <div class="wizard-steps">
        <span :class="{ on: step >= 1 }">{{ t('gui.wiz.stepInfo') }}</span>
        <span :class="{ on: step >= 2 }">{{ t('gui.wiz.stepPreview2') }}</span>
      </div>

      <div v-if="step === 1" class="wizard-body">
        <label class="wiz-field">{{ t('gui.wiz.nameLabel') }} <span class="muted">{{ t('gui.wiz.nameHint') }}</span>
          <input v-model="name" type="text" :placeholder="t('gui.wiz.namePlaceholder')" autocomplete="off">
          <span v-if="name && !nameOk" class="err-msg">{{ t('gui.wiz.nameErr') }}</span>
        </label>
        <label class="wiz-field">{{ t('gui.wiz.displayName') }} <span class="muted">{{ t('gui.wiz.displayHint') }}</span>
          <input v-model="title" type="text" :placeholder="t('gui.wiz.displayPlaceholder')" autocomplete="off">
        </label>
        <div class="wiz-field">{{ t('gui.wiz.layersLabel') }} <span class="muted">{{ t('gui.wiz.layersHint') }}</span>
          <label class="check-item"><input v-model="layers" type="checkbox" value="backend"><span>{{ t('gui.wiz.layerBackend') }}</span></label>
          <label class="check-item"><input v-model="layers" type="checkbox" value="frontend"><span>{{ t('gui.wiz.layerFrontend') }}</span></label>
        </div>
        <label class="wiz-field">{{ t('gui.wiz.envLabel') }} <span class="muted">{{ t('gui.wiz.envHint') }}</span>
          <input v-model="envText" type="text" :placeholder="t('gui.wiz.envPlaceholder')" autocomplete="off">
          <span v-if="envList.length && !envOk" class="err-msg">{{ t('gui.wiz.envErr') }}</span>
        </label>
      </div>

      <div v-else class="wizard-body">
        <div class="rp-kv">
          <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.willCreate') }}</span><span class="rp-kv-v mono">…/profiles/{{ name }}/</span></div>
          <div class="rp-kv-row"><span class="rp-kv-k">profile.yaml</span><span class="rp-kv-v">type=techstack · layers=[{{ effLayers.join(', ') }}]{{ envList.length ? t('gui.wiz.requiresEnvLine', { n1: envList.join(', ') }) : t('gui.wiz.noRequiresEnv') }}</span></div>
          <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.assetTemplates') }}</span><span class="rp-kv-v">{{ effLayers.map((l) => `rules/${l}-rules.md`).join(' + ') }} + skills/stack-specs/SKILL.md</span></div>
          <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.templateWording') }}</span><span class="rp-kv-v">{{ t('gui.wiz.slotizedNote') }}</span></div>
          <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.notActivated') }}</span><span class="rp-kv-v">{{ t('gui.wiz.notActivatedNote') }}</span></div>
        </div>
      </div>

      <div v-if="err" class="err-msg" style="margin-top:8px;">{{ err }}</div>
      <div class="modal-foot">
        <button v-if="step > 1" class="ghost" :disabled="creating" @click="step -= 1">{{ t('gui.wiz.prev') }}</button>
        <span style="flex:1"></span>
        <button v-if="step < 3" :disabled="(step === 1 && !step1Ok) || creating" @click="step += 1">{{ t('gui.wiz.next') }}</button>
        <button v-else class="primary" :disabled="creating" @click="create">{{ creating ? t('gui.wiz.creating') : t('gui.wiz.confirmCreate') }}</button>
      </div>
    </div>
  </div>
</template>
