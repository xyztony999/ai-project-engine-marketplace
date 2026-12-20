<script setup>
// 列表视图：只读摘要卡（整卡进详情，hover 显现移除）——操作全部在详情页；
// 汇总带（N 项目 · M 活跃 · 引擎版本 + 刷新总览）为 frontend-design 2026-11-14 增补；
// 顶部版本升级横幅（06 D-V2）与一键升级幂等重放逻辑不变。
import { t } from '../i18n';
import { computed, ref } from 'vue';
import { api } from '../api';
import { store, setMsg, refreshOverview, confirmAction } from '../store';
import { verdictClass, engineVersionLabel, openSourceTip } from '../format';

const projects = computed(() => store.projects);
const engineVer = computed(() => (store.engine && store.engine.engineVersion) || null);
const verLabel = (p) => engineVersionLabel(p, engineVer.value);
const activeCount = computed(() => projects.value.filter((p) => !p.error && p.active).length);

const refreshing = ref(false);
async function refresh() {
  if (refreshing.value) return;
  refreshing.value = true;
  try { await refreshOverview(); } catch (e) { setMsg(t('gui.app.refreshFailed', { n1: e.message }), true); } finally { refreshing.value = false; }
}

// 挂载清单落后项目（插件模式：created_with 由最近一次写状态的工具版本记录）
const staleList = computed(() => {
  const cur = engineVer.value;
  if (!cur) return [];
  return projects.value.filter((p) => !p.error && p.engineVersionSource === 'created_with' && p.engineVersion && p.engineVersion !== cur);
});
const staleVersions = computed(() => [...new Set(staleList.value.map((p) => p.engineVersion))].join(' / '));

const upgrading = ref(false);
async function upgradeAll() {
  const list = staleList.value;
  if (upgrading.value || !list.length) return;
  upgrading.value = true;
  const okList = [];
  const failList = [];
  try {
    for (const p of list) {
      try {
        // 先同步挂载副本（引擎侧模板修复后，项目仓副本需更新为干净版；未激活项目 sync 失败属正常，静默）
        try { await api('POST', `/api/projects/${p.id}/sync`); } catch { /* 静默 */ }
        const r = await api('POST', `/api/projects/${p.id}/activate`, { business: p.active || null, stacks: p.stacks || [] });
        if (r.result && r.result.status === 'refused') {
          const why = String(r.result.reason || t('gui.list.gateRefused')).slice(0, 80);
          failList.push(`${p.note || p.root}（${why}）`);
        } else okList.push(p.note || p.root);
      } catch (e) {
        failList.push(`${p.note || p.root}（${e.message}）`);
      }
    }
    if (okList.length) setMsg(t('gui.list.upgradedOk', { n1: okList.length, n2: engineVer.value }));
    if (failList.length) setMsg(t('gui.list.upgradeFailed', { n1: failList.join('；') }), true);
    await refreshOverview();
  } finally {
    upgrading.value = false;
  }
}

function enter(p) {
  location.hash = `#/project/${p.id}`;
}

async function removeProject(p, ev) {
  ev.stopPropagation();
  if (!(await confirmAction({ title: t('gui.list.removeTitle'), message: t('gui.list.removeMsg'), confirmText: t('gui.list.removeBtn') }))) return;
  try {
    await api('DELETE', `/api/projects/${p.id}`);
    await refreshOverview();
  } catch (e) {
    setMsg(t('gui.list.removeFailed', { n1: e.message }), true);
  }
}

function activeLabel(p) {
  if (p.active) return null; // 走模板默认分支
  return p.stacks && p.stacks.length ? t('gui.list.stacksOnly') : null;
}
</script>

<template>
  <section id="view-list" class="view">
    <!-- 版本升级横幅（06 D-V2）：插件模式项目仓的挂载清单由历史引擎版本写入，一键幂等重放升级 -->
    <div v-if="staleList.length" class="upgrade-banner" role="status">
      <span>{{ t('gui.list.upgradeBanner', { n1: engineVer, n2: staleList.length, n3: staleVersions }) }}</span>
      <button class="primary" :disabled="upgrading" @click="upgradeAll">{{ upgrading ? t('gui.list.upgrading') : t('gui.list.upgradeAll', { n1: staleList.length }) }}</button>
    </div>

    <div class="list-summary">
      <span>{{ t('gui.list.countLabel', { n1: projects.length }) }}</span>
      <span class="sum-sep" aria-hidden="true">·</span>
      <span>{{ t('gui.list.activeCount', { n1: activeCount }) }}</span>
      <template v-if="engineVer">
        <span class="sum-sep" aria-hidden="true">·</span>
        <span>{{ t('gui.list.engineLabel', { n1: engineVer }) }}</span>
      </template>
      <span style="flex:1"></span>
      <button id="refresh-all" class="ghost mini" :disabled="refreshing" :title="t('gui.app.refreshTip')" @click="refresh">{{ t('gui.app.refreshAll') }}</button>
    </div>

    <div id="cards">
      <div v-if="!projects.length" class="empty">{{ t('gui.list.empty') }}</div>
      <div v-for="p in projects" :key="p.id" class="card clickable" :title="p.root" @click="enter(p)">
        <template v-if="p.error">
          <div class="card-title">{{ p.root }}</div>
          <div class="chip fail">{{ t('gui.list.unreadable') }}</div>
          <div class="err-msg">{{ p.error }}</div>
        </template>
        <template v-else>
          <div class="card-title" :title="p.root">{{ p.note || p.root }}</div>
          <div class="card-sub" :title="p.root">
            {{ p.root }}<span v-if="verLabel(p)" :class="verLabel(p).cls" :title="verLabel(p).title"> · {{ verLabel(p).text }}</span>
          </div>
          <div class="chips">
            <span class="chip" :class="verdictClass(p.doctor.verdict)" :title="t('gui.list.doctorTip')">doctor {{ p.doctor.verdict }}</span>
            <span class="chip plain">{{ t('gui.list.activeLabel') }}
              <template v-if="p.active"><span class="active-name">{{ p.active }}</span></template>
              <template v-else-if="activeLabel(p)">{{ activeLabel(p) }}</template>
              <template v-else><span class="muted">{{ t('gui.list.inactive') }}</span></template>
            </span>
            <span v-if="p.stacks && p.stacks.length" class="chip plain" :title="t('gui.list.stacksTip')">{{ t('gui.list.stacksChips', { n1: p.stacks.join(', ') }) }}</span>
            <span v-if="p.openSource && p.openSource.isOpen" class="chip plain os-chip" :title="openSourceTip(p.openSource)">{{ t('gui.list.osChip') }}</span>
          </div>
        </template>
        <button class="ghost card-remove" :title="t('gui.list.removeTip')" @click="removeProject(p, $event)">{{ t('gui.list.removeBtn') }}</button>
      </div>
    </div>
  </section>
</template>
