<script setup>
// 技术栈列表视图（frontend-design 交互重设计 2026-11-12）：纯卡网格，点卡进独立详情页 #/stacks/:name
// （与项目 列表→详情 同语法）；详情内容（资产树/使用方/文件查看编辑）迁至 StackDetailView.vue。
import { t } from '../i18n';
import { ref, onMounted } from 'vue';
import { api } from '../api';
import StackWizardModal from '../components/StackWizardModal.vue';

const stacks = ref(null);
const engine = ref(null); // {version, root, projectId}
const wizardOpen = ref(false);

async function load() {
  try {
    const r = (await api('GET', '/api/stacks'));
    stacks.value = r.stacks;
    engine.value = r.engine;
  } catch (e) {
    stacks.value = { error: e.message };
  }
}
onMounted(load);

function openStack(s) {
  location.hash = `#/stacks/${s.name}`;
}

function onWizardCreated(name) {
  wizardOpen.value = false;
  location.hash = `#/stacks/${name}`; // 新建完成直达详情页
}
</script>

<template>
  <section id="view-stacks" class="view">
    <div class="stacks-head">
      <h2>{{ t('gui.stacks.title') }} <span class="muted" style="font-size:13px;font-weight:400;">{{ engine ? t('gui.stacks.engineVersion', { n1: engine.version }) : '' }}</span></h2>
      <button class="primary" @click="wizardOpen = true">{{ t('gui.stacks.newBtn') }}</button>
    </div>

    <div v-if="stacks === null" class="empty">{{ t('gui.common.loading') }}</div>
    <div v-else-if="stacks.error" class="err-msg">{{ stacks.error }}——<a href="#/settings">{{ t('gui.stacks.checkEngineSettings') }}</a></div>
    <div v-else-if="!stacks.length" class="empty">{{ t('gui.stacks.empty') }}</div>
    <div v-else class="stack-grid">
      <div v-for="s in stacks" :key="s.name" class="card clickable" @click="openStack(s)" :title="t('gui.stacks.openDetail')">
        <div class="card-title">{{ s.name }} <span class="muted" style="font-weight:400;">{{ s.title }}</span></div>
        <div class="chips">
          <span v-for="l in s.layers" :key="l" class="chip plain">{{ l }}</span>
          <span class="chip plain">env {{ s.requiresEnv.length }}</span>
          <span class="chip plain" :title="t('gui.stacks.assetCountTip')">{{ t('gui.stacks.assetCounts', { n1: s.assets.rules, n2: s.assets.skills, n3: s.assets.agents }) }}</span>
        </div>
        <div class="card-sub">
          <template v-if="s.usedBy.length">{{ t('gui.stacks.usedBy') }}<a v-for="u in s.usedBy" :key="u.id" :href="`#/project/${u.id}`" :title="u.root" @click.stop>{{ u.note || u.root }}</a></template>
          <span v-else class="muted">{{ t('gui.stacks.noUsedBy') }}</span>
          <span v-if="!s.parseOk" class="err-msg">{{ t('gui.stacks.parseFailedPrefix') }}{{ s.parseError }}</span>
        </div>
      </div>
    </div>

    <StackWizardModal v-if="wizardOpen" @close="wizardOpen = false" @created="onWizardCreated" />
  </section>
</template>
