<script setup>
// 功能模块区（engine-gui-project-modules 00-decisions.md D-PM-7）：三种形态共用一个组件。
// 数据 GET /api/projects/:id/pipeline（result.modules / moduleSummary / stages / reason），onMounted 一次、
// 随总览刷新（props.project 整体替换）重取；形态读 store.moduleLayout，切换先落库再换（不重取）。
import { t } from '../i18n';
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { api } from '../api';
import { store, setMsg, saveModuleLayout } from '../store';

const props = defineProps({ project: { type: Object, required: true } });

const data = ref(null); // 取到且 modules 是数组的 result
const failed = ref(null); // 首次失败的服务端短句
const legacy = ref(false); // 响应里 modules 不是数组（老服务端）
const showAll = ref(false);
const openKey = ref(-1); // 清单表展开着的行的 index，没有则 -1
let seq = 0; // 过期响应丢弃：每次取数 ++seq，回来时不等就扔

const RANK = { in_progress: 0, pending: 1, complete: 2 };
const LAYOUTS = [
  { v: 'cards', label: () => t('gui.modules.layoutCards') },
  { v: 'list', label: () => t('gui.modules.layoutList') },
  { v: 'board', label: () => t('gui.modules.layoutBoard') },
];

const layout = computed(() => store.moduleLayout || 'cards');

const cards = computed(() => {
  if (!data.value) return [];
  return data.value.modules
    .map((m, index) => ({ ...m, index }))
    .sort((a, b) => (RANK[a.status] ?? 3) - (RANK[b.status] ?? 3) || a.index - b.index);
});
const summary = computed(() => (data.value ? data.value.moduleSummary : null));
const reason = computed(() => (data.value ? data.value.reason : null));
const visible = computed(() => (showAll.value ? cards.value : cards.value.slice(0, 10)));
const boardCols = computed(() =>
  ['in_progress', 'pending', 'complete'].map((st) => ({
    status: st,
    total: cards.value.filter((m) => m.status === st).length,
    items: visible.value.filter((m) => m.status === st),
  }))
);

async function load() {
  const my = ++seq;
  try {
    const result = (await api('GET', `/api/projects/${props.project.id}/pipeline`)).result;
    if (my !== seq) return;
    if (!result || !Array.isArray(result.modules)) {
      legacy.value = true;
      data.value = null;
      return;
    }
    legacy.value = false;
    failed.value = null;
    data.value = result;
    openKey.value = -1; // 重取成功后展开着的行收起（showAll 不动）
  } catch (e) {
    if (my !== seq) return;
    if (data.value) {
      setMsg(t('gui.modules.loadFailed', { n1: e.message }), true);
    } else {
      failed.value = e.message;
    }
  }
}
onMounted(load);
watch(() => props.project, load);
onUnmounted(() => { seq++; });

async function setLayout(v) { // 参数名避让 i18n 的 t（engine-i18n）
  if (v === layout.value) return;
  await saveModuleLayout(v);
}

const statusLabel = (s) => (s === 'complete' ? t('gui.modules.statusComplete') : s === 'in_progress' ? t('gui.modules.statusInProgress') : t('gui.modules.statusPending'));
const chipClass = (s) => (s === 'complete' ? 'ok' : s === 'in_progress' ? 'info' : '');
const cellClass = (s) => (s === 'complete' ? 'complete' : s === 'in_progress' ? 'in_progress' : s === null ? 'na' : 'pending');
function stageTitleOf(id) {
  const st = data.value && data.value.stages.find((x) => x.id === id);
  return st ? st.title : id;
}
const cellTitle = (s) => `${stageTitleOf(s.id)} · ${s.status === null ? t('gui.modules.stageNotCounted') : statusLabel(s.status)}`;
const trackName = (m) => m.stages.map(cellTitle).join(' · ');
const detailLine = (m) => m.stages.map((s) => `${stageTitleOf(s.id)} ${s.status === null ? t('gui.modules.stageNotCounted') : statusLabel(s.status)}`).join(' · ');
const segCountText = (m) => t('gui.modules.segCount', { n1: m.done, n2: m.counted });
const skipped = (m) => m.stages.filter((s) => s.status === null).length;
const countedStages = (m) => m.stages.filter((s) => s.status !== null);
const colEmptyText = (st) => (st === 'in_progress' ? t('gui.modules.colEmptyInProgress') : st === 'pending' ? t('gui.modules.colEmptyPending') : t('gui.modules.colEmptyComplete'));
const displayName = (m) => m.name || t('gui.modules.unnamed');
const unreadableText = () => t('gui.modules.unreadable', { n1: t(reason.value === 'bad-yaml' ? 'gui.pipeline.badYaml' : 'gui.pipeline.noIndex') });
function onToggle(index, e) {
  if (e.target.open) openKey.value = index;
  else if (openKey.value === index) openKey.value = -1;
}
</script>

<template>
  <div v-if="!legacy" id="modules" class="detail-section" :data-layout="layout">
    <div class="detail-head mod-head">
      <h3>{{ t('gui.modules.title') }}</h3>
      <span v-if="cards.length && summary" class="mod-summary">{{ t('gui.modules.summary', { n1: summary.total, n2: summary.complete, n3: summary.inProgress, n4: summary.pending }) }}</span>
      <span class="mod-head-gap" aria-hidden="true"></span>
      <div class="mod-switch" role="group" :aria-label="t('gui.modules.layoutLabel')">
        <button v-for="o in LAYOUTS" :key="o.v" type="button" class="ghost mini mod-switch-btn" :class="{ on: layout === o.v }" :aria-pressed="layout === o.v ? 'true' : 'false'" @click="setLayout(o.v)">{{ o.label() }}</button>
      </div>
    </div>
    <div v-if="!data && !failed" class="empty">{{ t('gui.common.loading') }}</div>
    <div v-else-if="failed" class="err-msg">{{ t('gui.modules.loadFailed', { n1: failed }) }}</div>
    <div v-else-if="!cards.length && (reason === null || reason === 'no-modules')" class="empty">{{ t('gui.modules.empty') }}</div>
    <div v-else-if="!cards.length" class="empty">{{ unreadableText() }}</div>
    <template v-else>
      <ul v-if="layout === 'cards'" class="mod-grid" role="list">
        <li v-for="m in visible" :key="m.index" class="mod-card">
          <div class="mod-card-top">
            <span class="mod-name" :title="m.name || undefined">{{ displayName(m) }}</span>
            <span class="chip" :class="chipClass(m.status)">{{ statusLabel(m.status) }}</span>
          </div>
          <span v-if="m.domain" class="mod-domain">{{ m.domain }}</span>
          <div class="mod-track" role="img" :aria-label="trackName(m)">
            <span v-for="s in m.stages" :key="s.id" class="mod-seg-cell" :class="cellClass(s.status)" :title="cellTitle(s)" aria-hidden="true"></span>
          </div>
          <span v-if="m.counted" class="mod-seg">{{ segCountText(m) }}</span>
          <span v-if="skipped(m)" class="mod-seg">{{ t('gui.modules.segSkipped', { n1: skipped(m) }) }}</span>
        </li>
      </ul>
      <div v-else-if="layout === 'list'" class="mod-list">
        <details v-for="m in visible" :key="m.index" class="mod-row" :open="openKey === m.index" @toggle="onToggle(m.index, $event)">
          <summary class="mod-row-head">
            <span class="mod-name" :title="m.name || undefined">{{ displayName(m) }}</span>
            <span v-if="m.domain" class="mod-domain">{{ m.domain }}</span>
            <span v-if="m.counted" class="mod-seg">{{ segCountText(m) }}</span>
            <span class="chip" :class="chipClass(m.status)">{{ statusLabel(m.status) }}</span>
          </summary>
          <div v-if="openKey === m.index" class="mod-detail">{{ detailLine(m) }}</div>
        </details>
      </div>
      <div v-else class="mod-board">
        <section v-for="col in boardCols" :key="col.status" class="mod-col" :data-status="col.status">
          <header class="mod-col-head">
            <h4 class="mod-col-title">{{ statusLabel(col.status) }}</h4>
            <span class="mod-col-count">{{ col.total }}</span>
          </header>
          <ul v-if="col.items.length" class="mod-tiles" role="list">
            <li v-for="m in col.items" :key="m.index" class="mod-tile">
              <span class="mod-name" :title="m.name || undefined">{{ displayName(m) }}</span>
              <span class="mod-tile-sub">
                <span v-if="m.counted" class="mod-dots" role="img" :aria-label="trackName(m)">
                  <span v-for="s in countedStages(m)" :key="s.id" class="mod-dot" :class="cellClass(s.status)" aria-hidden="true"></span>
                </span>
                <span v-if="m.counted" class="mod-seg">{{ segCountText(m) }}</span>
              </span>
            </li>
          </ul>
          <p v-else-if="col.total" class="mod-col-folded">{{ t('gui.modules.colFolded', { n1: col.total }) }}</p>
          <p v-else class="mod-col-empty">{{ colEmptyText(col.status) }}</p>
        </section>
      </div>
      <button v-if="cards.length > visible.length" class="ghost mod-more" @click="showAll = true">{{ t('gui.modules.showAll', { n1: cards.length }) }}</button>
    </template>
  </div>
</template>
