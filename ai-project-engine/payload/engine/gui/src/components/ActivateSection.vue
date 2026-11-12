<script setup>
// 详情分区②：激活（业务单选可空 ⊕ 栈多选 → 组合激活；本地链预演为展示用途，权威以 core 返回为准）
import { t } from '../i18n';
import { ref, computed, watch } from 'vue';
import { api } from '../api';
import { setMsg, confirmAction } from '../store';
import ReportPanel from './ReportPanel.vue';

const props = defineProps({ project: { type: Object, required: true } });
const emit = defineEmits(['refresh']);

const profiles = ref(null); // /profiles 完整 result
const business = ref('');   // '' = 不选业务（仅技术栈）
const checked = ref([]);    // 勾选栈名
const report = ref(null);
const reportTitle = ref('');
const applying = ref(false);

const businesses = computed(() => (profiles.value ? profiles.value.profiles.filter((x) => x.parseOk && x.type === 'business') : []));
const stacks = computed(() => (profiles.value ? profiles.value.profiles.filter((x) => x.parseOk && x.type === 'techstack' && x.selectableAsStack) : []));
const dependsOf = (name) => {
  const b = profiles.value && profiles.value.profiles.find((x) => x.name === name);
  return b && b.depends ? b.depends : [];
};
// 链推演（01 §4.3）：业务 depends 在前 ⊕ 勾选增量（保序去重）
const finalStacks = computed(() => [...new Set([...(business.value ? dependsOf(business.value) : []), ...checked.value])]);
const chain = computed(() => [...finalStacks.value, ...(business.value ? [business.value] : [])]);
const emptyCombo = computed(() => !business.value && !checked.value.length);

async function load() {
  report.value = null;
  profiles.value = null;
  if (props.project.error) return;
  try {
    const list = (await api('GET', `/api/projects/${props.project.id}/profiles`)).result;
    profiles.value = list;
    business.value = list.activation.active || '';
    checked.value = [...list.activation.stacks];
  } catch (e) {
    setMsg(t('gui.act.loadFailed', { n1: e.message }), true);
  }
}
watch(() => props.project.id, load, { immediate: true });

async function apply() {
  if (emptyCombo.value || applying.value) return;
  applying.value = true;
  try {
    const r = (await api('POST', `/api/projects/${props.project.id}/activate`, {
      business: business.value || null,
      stacks: checked.value,
    })).result;
    reportTitle.value = t('gui.act.reportTitle', { n1: props.project.root });
    report.value = r;
    if (r.status === 'refused') setMsg(t('gui.act.refusedToast'), true);
    else setMsg(t('gui.act.doneToast'));
    emit('refresh');
  } catch (e) {
    setMsg(t('gui.act.failedToast', { n1: e.message }), true);
  } finally {
    applying.value = false;
  }
}

async function off() {
  if (!(await confirmAction({ title: t('gui.ops.offConfirmTitle'), message: t('gui.ops.offConfirmMsg', { n1: props.project.root }), confirmText: t('gui.ops.offConfirmBtn') }))) return;
  try {
    await api('POST', `/api/projects/${props.project.id}/off`);
    setMsg(t('gui.act.offToast'));
    await load();
    emit('refresh');
  } catch (e) {
    setMsg(t('gui.act.offFailed', { n1: e.message }), true);
  }
}

// 报告面板一键修复（POST /fix）落盘后：更新就地报告 + 重拉总览（engine-gui-refresh D-R3，原仅就地）
function onApplied(r) {
  report.value = r;
  emit('refresh');
}
</script>

<template>
  <div id="activate" class="detail-section">
    <h3>{{ t('gui.act.title') }}</h3>
    <div v-if="project.error" class="err-msg">{{ t('gui.act.unreadable') }}</div>
    <div v-else-if="!profiles" class="empty">{{ t('gui.common.loading') }}</div>
    <template v-else>
      <div class="activate-group">
        <div class="group-title">{{ t('gui.act.businessTitle') }}</div>
        <label class="radio-item"><input v-model="business" type="radio" value=""><span>{{ t('gui.act.noBusiness') }}</span></label>
        <label v-for="b in businesses" :key="b.name" class="radio-item">
          <input v-model="business" type="radio" :value="b.name">
          <span>{{ b.name }}　<span class="muted">{{ b.origin === 'engine' ? t('gui.act.originEngine') : t('gui.act.originLocal') }} · business{{ b.active ? t('gui.act.currentlyActive') : '' }}</span></span>
        </label>
      </div>
      <div class="activate-group">
        <div class="group-title">{{ t('gui.act.stacksTitle') }}</div>
        <label v-for="s in stacks" :key="s.name" class="check-item">
          <input v-model="checked" type="checkbox" :value="s.name">
          <span>{{ s.name }}　<span class="muted">{{ s.origin === 'engine' ? t('gui.act.originEngine') : t('gui.act.originLocal') }} · techstack</span><template v-if="business && dependsOf(business).includes(s.name)"> <span class="chip plain">{{ t('gui.act.inChain') }}</span></template></span>
        </label>
      </div>
      <div class="activate-foot">
        <div class="muted combo-preview">
          <template v-if="emptyCombo">{{ t('gui.act.emptyCombo') }}</template>
          <template v-else>{{ t('gui.act.chainPreview', { n1: chain.join(' → ') }) }}</template>
        </div>
        <button :disabled="emptyCombo || applying" :title="emptyCombo ? t('gui.act.emptyComboTitle') : ''" @click="apply">{{ applying ? t('gui.act.applying') : t('gui.act.applyBtn') }}</button>
        <button class="danger" @click="off">off</button>
      </div>
      <ReportPanel v-if="report" :title="reportTitle" :report="report" :project-id="props.project.id" @applied="onApplied" @close="report = null" />
    </template>
  </div>
</template>
