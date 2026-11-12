<script setup>
// 详情分区：操作历史时间线（engine-gui-improvements 03 §5）。
// 六类写操作（wizard/activate/off/sync/fix/doc-edit）倒序；行展开当次 detail 标量。
import { t, resolvedLang } from '../i18n';
import { ref, onMounted } from 'vue';
import { api } from '../api';
import { fmtLocalTs } from '../timefmt.mjs'; // 本地化时间显示（engine-gui-localization D-L2：存储 UTC ISO → 本地时区系统 locale 短格式）

const props = defineProps({ project: { type: Object, required: true } });
const entries = ref(null);
const limit = ref(20);
const openKey = ref(-1);

async function load() {
  try {
    entries.value = (await api('GET', `/api/projects/${props.project.id}/history?limit=${limit.value}`)).result;
  } catch {
    entries.value = [];
  }
}
onMounted(load);

function more() {
  limit.value = limit.value === 20 ? 50 : 200;
  load();
}

const actionClass = (a) => ({ wizard: 'ok', activate: 'ok', off: 'warn', sync: 'plain', fix: 'warn', 'doc-edit': 'plain' }[a] || 'plain');
// 界面显示中文动词，悬停 title 保留引擎原码（对齐 CLI 词汇）
const actionLabel = (a) => ({ wizard: t('gui.hist.actionWizard'), activate: t('gui.hist.actionActivate'), off: t('gui.hist.actionOff'), sync: t('gui.hist.actionSync'), fix: t('gui.hist.actionFix'), 'doc-edit': t('gui.hist.actionDocEdit') }[a] || a);
// 兼容旧格式摘要（server 2026-10-29 起源头直白化；已落盘的旧行按原格式改写显示，新格式行不命中）
const plainSummary = (s) => String(s || '')
  .replace(/ ⊕ \[([^\]]*)\]/g, (_, list) => t('gui.hist.legacyStackJoin', { n1: list.split(',').map((x) => x.trim()).join('、') }))
  .replace(/∅/g, t('gui.hist.legacyNone'))
  .replace(/ · activated$/, t('gui.hist.legacyActivated'))
  .replace(/^sync · /, t('gui.hist.legacySyncPrefix'));
// 时间显示走 timefmt.mjs fmtLocalTs（旧 fmtTs 手切 UTC 串致时区偏差 8h，engine-gui-localization D-L1 修复）
</script>

<template>
  <div id="history" class="detail-section">
    <h3>{{ t('gui.hist.title') }}</h3>
    <div v-if="entries === null" class="empty">{{ t('gui.common.loading') }}</div>
    <div v-else-if="!entries.length" class="empty">{{ t('gui.hist.empty') }}</div>
    <template v-else>
      <div v-for="(e, i) in entries" :key="i" class="hist-row" @click="openKey = openKey === i ? -1 : i">
        <span class="hist-ts muted">{{ fmtLocalTs(e.ts, resolvedLang()) }}</span>
        <span class="chip" :class="actionClass(e.action)" :title="e.action">{{ actionLabel(e.action) }}</span>
        <span class="hist-summary">{{ plainSummary(e.summary) }}</span>
        <span class="hist-toggle muted">{{ openKey === i ? '▾' : '▸' }}</span>
        <div v-if="openKey === i" class="hist-detail mono">{{ JSON.stringify(e.detail, null, 2) }}</div>
      </div>
      <div v-if="entries.length >= limit" class="muted" style="margin-top:6px;">
        <button class="ghost" @click="more">{{ t('gui.hist.more', { n1: limit === 20 ? 50 : 200 }) }}</button>
      </div>
      <div class="rp-legend">{{ t('gui.hist.legend') }}</div>
    </template>
  </div>
</template>
