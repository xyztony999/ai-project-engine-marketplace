<script setup>
// 详情视图：头部（note 内联编辑 / root 改绑）+ 三分区（操作/激活/文档）
import { t } from '../i18n';
import { ref, computed, watch } from 'vue';
import { api } from '../api';
import { store, setMsg, refreshOverview, projectById } from '../store';
import { verdictClass, engineVersionLabel } from '../format';
import OpsSection from '../components/OpsSection.vue';
import ActivateSection from '../components/ActivateSection.vue';
import DocsSection from '../components/DocsSection.vue';
import DomainsSection from '../components/DomainsSection.vue';
import PipelineBar from '../components/PipelineBar.vue';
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
        </template>
      </div>
      <div class="head-tools">
        <button @click="editNote">{{ noteEditing ? t('gui.detail.noteCollapse') : t('gui.detail.noteBtn') }}</button>
        <button @click="toggleRebind">{{ t('gui.detail.rebindBtn') }}</button>
        <button v-if="staleVersion" class="ghost" :disabled="reactivating" :title="`状态由 ${project.engineVersion} 写入，当前引擎 ${engineVer}——原组合幂等重放`" @click="reapplyActivation">{{ reactivating ? t('gui.detail.replaying') : '重新激活' }}</button>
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
    </div>

    <PipelineBar :project="project" />
    <DomainsSection :project="project" />
    <OpsSection :project="project" @refresh="onSectionRefresh" />
    <ActivateSection :project="project" @refresh="onSectionRefresh" />
    <HistorySection :project="project" />
    <DocsSection :project="project" />
  </section>
  <section v-else class="view"><div class="empty">{{ t('gui.common.loading') }}</div></section>
</template>
