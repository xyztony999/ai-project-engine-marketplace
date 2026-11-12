<script setup>
// 流水线条（engine-gui-improvements 03 §3）：阶段点 + 当前阶段 chip + 下一步命令复制。
// 数据 GET /api/projects/:id/pipeline；降级（无 INDEX/坏 yaml）单行灰字不阻塞。
import { t } from '../i18n';
import { ref, onMounted } from 'vue';
import { api } from '../api';
import { setMsg } from '../store';

const props = defineProps({ project: { type: Object, required: true } });
const pipe = ref(null);

onMounted(async () => {
  try {
    pipe.value = (await api('GET', `/api/projects/${props.project.id}/pipeline`)).result;
  } catch {
    pipe.value = null;
  }
});

const currentTitle = () => {
  const c = pipe.value && pipe.value.stages.find((s) => s.id === pipe.value.current);
  return c ? c.title : t('gui.pipeline.delivered');
};

async function copyCommand() {
  const cmd = pipe.value && pipe.value.nextCommand;
  if (!cmd) return;
  try {
    await navigator.clipboard.writeText(cmd);
    setMsg(t('gui.pipeline.copied', { n1: cmd }));
  } catch {
    setMsg(t('gui.pipeline.manualCopy', { n1: cmd }));
  }
}
</script>

<template>
  <div v-if="pipe === null" class="pipe-bar muted">{{ t('gui.pipeline.noIndexBar') }}</div>
  <div v-else-if="pipe.current === null" class="pipe-bar muted">{{ t('gui.pipeline.barPrefix') }}{{ pipe.reason === 'bad-yaml' ? t('gui.pipeline.badYaml') : t('gui.pipeline.noIndex') }}</div>
  <div v-else class="pipe-bar">
    <span class="pipe-label">{{ t('gui.pipeline.label') }}</span>
    <span class="pipe-track" aria-hidden="true">
      <span
        v-for="s in pipe.stages" :key="s.id"
        class="pipe-dot" :class="s.status + (s.id === pipe.current ? ' cur' : '')"
        :title="`${s.title} · ${s.status}`"
      >{{ s.status === 'complete' ? '●' : s.status === 'in_progress' ? '◉' : '○' }}</span>
    </span>
    <span v-if="pipe.current === 'delivered'" class="chip ok">{{ t('gui.pipeline.delivered') }}</span>
    <template v-else>
      <span class="chip plain">{{ t('gui.pipeline.current', { n1: currentTitle() }) }}</span>
      <code class="pipe-cmd">{{ pipe.nextCommand }}</code>
      <button class="ghost" @click="copyCommand">{{ t('gui.pipeline.copyBtn') }}</button>
    </template>
  </div>
</template>
