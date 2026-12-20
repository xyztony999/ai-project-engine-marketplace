<script setup>
// 详情视图：头部（note 内联编辑 / root 改绑）+ 三分区（操作/激活/文档）
import { t } from '../i18n';
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue';
import { api } from '../api';
import { store, setMsg, refreshOverview, projectById } from '../store';
import { verdictClass, engineVersionLabel, openSourceTip } from '../format';
import OpsSection from '../components/OpsSection.vue';
import ActivateSection from '../components/ActivateSection.vue';
import DocsSection from '../components/DocsSection.vue';
import DomainsSection from '../components/DomainsSection.vue';
import PipelineBar from '../components/PipelineBar.vue';
import ModulesSection from '../components/ModulesSection.vue';
import HistorySection from '../components/HistorySection.vue';

const props = defineProps({ projectId: { type: String, required: true } });

const project = computed(() => projectById(props.projectId));
const engineVer = computed(() => (store.engine && store.engine.engineVersion) || null);
const verLabel = (p) => engineVersionLabel(p, engineVer.value);
const loaded = ref(false);

async function ensure() {
  loaded.value = false;
  if (!store.projects.length) await refreshOverview().catch(() => {});
  if (!projectById(props.projectId)) {
    setMsg(t('gui.detail.goneToast'), true);
    location.hash = '#/';
    return;
  }
  loaded.value = true;
}
watch(() => props.projectId, ensure, { immediate: true });

async function onSectionRefresh() {
  await refreshOverview().catch(() => {});
}

function scrollTo(id) {
  const el = document.getElementById(id);
  if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
}

// ---- 版本落后 → 一键重激活（engine-gui-improvements FR-F：原组合幂等重放） ----
const reactivating = ref(false);
const staleVersion = computed(() => verLabel(project.value)?.cls === 'ver-state');
async function reapplyActivation() {
  const p = project.value;
  if (!p || reactivating.value) return;
  reactivating.value = true;
  try {
    await api('POST', `/api/projects/${p.id}/activate`, { business: p.active || null, stacks: p.stacks || [] });
    setMsg(t('gui.detail.reactivatedToast'));
    await onSectionRefresh();
  } catch (e) {
    setMsg(t('gui.detail.reactivateFailed', { n1: e.message }), true);
  } finally {
    reactivating.value = false;
  }
}

// ---- 备注内联编辑 ----
const noteEditing = ref(false);
const noteInput = ref('');
function editNote() {
  if (noteEditing.value) { noteEditing.value = false; return; }
  noteInput.value = project.value ? project.value.note || '' : '';
  noteEditing.value = true;
}
async function saveNote() {
  try {
    await api('PATCH', `/api/projects/${props.projectId}`, { note: noteInput.value.trim() });
    setMsg(t('gui.detail.noteSaved'));
    noteEditing.value = false;
    await onSectionRefresh();
  } catch (e) {
    setMsg(t('gui.detail.noteFailed', { n1: e.message }), true);
  }
}

// ---- 改绑路径 ----
const rebindOpen = ref(false);
const rebindInput = ref('');
function toggleRebind() {
  if (rebindOpen.value) { rebindOpen.value = false; return; }
  rebindInput.value = project.value ? project.value.root : '';
  rebindOpen.value = true;
}
async function applyRebind() {
  const p = project.value;
  if (!p || rebindInput.value.trim() === p.root) { rebindOpen.value = false; return; }
  try {
    await api('PATCH', `/api/projects/${props.projectId}`, { root: rebindInput.value.trim() });
    setMsg(t('gui.detail.rebindSaved'));
    rebindOpen.value = false;
    await onSectionRefresh();
  } catch (e) {
    setMsg(t('gui.detail.rebindFailed', { n1: e.message }), true);
  }
}

// ---- 开源标注（engine-gui-project-opensource D-OS-20）：三选内联面板，手动值优先于自动识别 ----
const osEditing = ref(false);
const osSaving = ref(false);
const osChoice = ref('auto'); // auto | open | closed
const osInfo = computed(() => (project.value && project.value.openSource) || null);
const osManual = computed(() => (osInfo.value && osInfo.value.source === 'manual' ? osInfo.value.isOpen : null));
const osBtnText = computed(() => (osManual.value !== null ? t('gui.detail.osBtnManual') : t('gui.detail.osBtn')));
const osStateText = computed(() => {
  const o = osInfo.value;
  if (o && o.source === 'manual') {
    return t('gui.detail.osStateManual', { n1: o.isOpen ? t('gui.detail.osOptOpen') : t('gui.detail.osOptClosed') });
  }
  if (o && o.isOpen) return t('gui.detail.osStateAutoOpen', { n1: o.detail ?? '' });
  return t('gui.detail.osStateAutoNone');
});
function toggleOsEdit() {
  if (osSaving.value) return;
  if (osEditing.value) { osEditing.value = false; return; }
  const m = osManual.value;
  osChoice.value = m === true ? 'open' : m === false ? 'closed' : 'auto';
  osEditing.value = true;
}
async function saveOpenSource() {
  if (osSaving.value) return;
  const target = osChoice.value === 'open' ? true : osChoice.value === 'closed' ? false : null;
  if (target === osManual.value) { osEditing.value = false; return; } // 与当前生效的手动标注相同：直接收起，不发请求
  osSaving.value = true;
  try {
    await api('PATCH', `/api/projects/${props.projectId}`, { openSource: target });
    setMsg(t('gui.detail.osSaved'));
    osEditing.value = false;
    await onSectionRefresh();
  } catch (e) {
    setMsg(t('gui.detail.osFailed', { n1: e.message }), true);
  } finally {
    osSaving.value = false;
  }
}
function onOsKeydown(ev) {
  if (ev.key === 'Escape' && osEditing.value && !osSaving.value) osEditing.value = false;
}
watch(() => props.projectId, () => { osEditing.value = false; });
onMounted(() => window.addEventListener('keydown', onOsKeydown));
onBeforeUnmount(() => window.removeEventListener('keydown', onOsKeydown));
</script>

<template>
  <section v-if="loaded && project" id="view-detail" class="view">
    <div class="detail-top">
      <a class="back-link" href="#/">{{ t('gui.detail.back') }}</a>
      <nav class="mini-nav">
        <!-- scrollIntoView 而非 hash 锚点：裸 hash（#ops）会被 hash 路由当成未知导航回落列表 -->
        <a @click="scrollTo('domains')">{{ t('gui.detail.navDomains') }}</a>
        <a @click="scrollTo('ops')">{{ t('gui.ops.title') }}</a>
        <a @click="scrollTo('activate')">{{ t('gui.rp.badgeActive') }}</a>
        <a @click="scrollTo('docs-sec')">{{ t('gui.docs.title') }}</a>
      </nav>
    </div>

    <div class="project-head">
      <h2 class="card-title" :title="project.root">{{ project.note || project.root }}</h2>
      <div class="card-sub" :title="project.root">
        {{ project.root }}<span v-if="!project.error && verLabel(project)" :class="verLabel(project).cls" :title="verLabel(project).title"> · {{ verLabel(project).text }}</span>
      </div>
      <div class="chips">
        <template v-if="project.error">
          <span class="chip fail">{{ t('gui.list.unreadable') }}</span>
          <span class="err-msg">{{ project.error }}</span>
        </template>
        <template v-else>
          <span class="chip" :class="verdictClass(project.doctor.verdict)">doctor {{ project.doctor.verdict }}</span>
          <span class="chip plain">{{ t('gui.list.activeLabel') }}
            <template v-if="project.active"><span class="active-name">{{ project.active }}</span></template>
            <template v-else-if="project.stacks && project.stacks.length">{{ t('gui.list.stacksOnly') }}</template>
            <template v-else><span class="muted">{{ t('gui.list.inactive') }}</span></template>
          </span>
          <span v-if="project.stacks && project.stacks.length" class="chip plain" :title="t('gui.list.stacksTip')">{{ t('gui.list.stacksChips', { n1: project.stacks.join(', ') }) }}</span>
          <span v-if="project.openSource && project.openSource.isOpen" class="chip plain os-chip" :title="openSourceTip(project.openSource)">{{ t('gui.list.osChip') }}</span>
        </template>
      </div>
      <div class="head-tools">
        <button :disabled="osSaving" @click="editNote">{{ noteEditing ? t('gui.detail.noteCollapse') : t('gui.detail.noteBtn') }}</button>
        <button :disabled="osSaving" @click="toggleRebind">{{ t('gui.detail.rebindBtn') }}</button>
        <button v-if="staleVersion" class="ghost" :disabled="reactivating || osSaving" :title="`状态由 ${project.engineVersion} 写入，当前引擎 ${engineVer}——原组合幂等重放`" @click="reapplyActivation">{{ reactivating ? t('gui.detail.replaying') : '重新激活' }}</button>
        <button id="detail-os-btn" :disabled="osSaving" @click="toggleOsEdit">{{ osBtnText }}</button>
      </div>
      <div v-if="noteEditing" class="note-edit">
        <input v-model="noteInput" type="text" :placeholder="t('gui.detail.notePlaceholder')" @keydown.enter="saveNote" @keydown.esc="noteEditing = false">
        <button @click="saveNote">{{ t('gui.common.save') }}</button>
        <button class="ghost" @click="noteEditing = false">{{ t('gui.confirm.cancel') }}</button>
      </div>
      <div v-if="rebindOpen" class="note-edit">
        <input v-model="rebindInput" type="text" :placeholder="t('gui.detail.rebindPlaceholder')" @keydown.enter="applyRebind" @keydown.esc="rebindOpen = false">
        <button @click="applyRebind">{{ t('gui.detail.rebindApply') }}</button>
        <button class="ghost" @click="rebindOpen = false">{{ t('gui.confirm.cancel') }}</button>
      </div>
      <template v-if="osEditing">
        <div id="detail-os-edit" class="note-edit os-edit" role="radiogroup" :aria-label="t('gui.detail.osBtn')" @keydown.esc="osEditing = false">
          <label class="radio-item"><input id="detail-os-auto" v-model="osChoice" type="radio" name="detail-os" value="auto" :disabled="osSaving"><span>{{ t('gui.detail.osOptAuto') }}</span></label>
          <label class="radio-item"><input id="detail-os-open" v-model="osChoice" type="radio" name="detail-os" value="open" :disabled="osSaving"><span>{{ t('gui.detail.osOptOpen') }}</span></label>
          <label class="radio-item"><input id="detail-os-closed" v-model="osChoice" type="radio" name="detail-os" value="closed" :disabled="osSaving"><span>{{ t('gui.detail.osOptClosed') }}</span></label>
          <span style="flex:1"></span>
          <button id="detail-os-save" :disabled="osSaving" @click="saveOpenSource">{{ t('gui.common.save') }}</button>
          <button id="detail-os-cancel" class="ghost" :disabled="osSaving" @click="osEditing = false">{{ t('gui.confirm.cancel') }}</button>
        </div>
        <div id="detail-os-state" class="muted os-state">{{ osStateText }}</div>
      </template>
    </div>

    <PipelineBar :project="project" />
    <ModulesSection :project="project" />
    <DomainsSection :project="project" />
    <OpsSection :project="project" @refresh="onSectionRefresh" />
    <ActivateSection :project="project" @refresh="onSectionRefresh" />
    <HistorySection :project="project" />
    <DocsSection :project="project" />
  </section>
  <section v-else class="view"><div class="empty">{{ t('gui.common.loading') }}</div></section>
</template>
