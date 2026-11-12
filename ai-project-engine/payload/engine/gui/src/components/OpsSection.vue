<script setup>
// 详情分区①：状态与操作（doctor/check/off/sync，报告就地展开）
import { t } from '../i18n';
import { ref } from 'vue';
import { api } from '../api';
import { setMsg, confirmAction } from '../store';
import ReportPanel from './ReportPanel.vue';

const props = defineProps({ project: { type: Object, required: true } });
const emit = defineEmits(['refresh']); // 状态变化后通知父级重拉

const reportTitle = ref('');
const report = ref(null);
const err = ref('');

async function run(kind) {
  if (kind === 'off' && !(await confirmAction({ title: t('gui.ops.offConfirmTitle'), message: t('gui.ops.offConfirmMsg', { n1: props.project.root }), confirmText: t('gui.ops.offConfirmBtn') }))) return;
  err.value = '';
  try {
    const r = (await api('POST', `/api/projects/${props.project.id}/${kind}`)).result;
    reportTitle.value = `${kind} · ${props.project.root}`;
    report.value = r;
    // 任何操作落地后通知父级重拉总览（engine-gui-refresh D-R2）：列表卡/详情头徽章即时跟真值——
    // 原仅 off 触发，sync 翻转 doctor 判定后徽章陈旧（用户实测 bug）；doctor/check 一并刷新=交互即自愈
    emit('refresh');
  } catch (e) {
    // 就地显示（如 check 无激活 profile 被拒）——顶栏消息离按钮太远，形同无反馈
    err.value = t('gui.ops.kindFailed', { n1: kind, n2: e.message });
    setMsg(err.value, true);
  }
}

// 报告面板一键修复（POST /fix）落盘后：更新就地报告 + 重拉总览（engine-gui-refresh D-R3，原仅就地）
function onApplied(r) {
  report.value = r;
  emit('refresh');
}
</script>

<template>
  <div id="ops" class="detail-section">
    <h3>{{ t('gui.ops.title') }}</h3>
    <div v-if="project.error" class="actions">
      <span class="err-msg">{{ t('gui.ops.unreadable') }}</span>
    </div>
    <div v-else class="actions">
      <button @click="run('doctor')">doctor</button>
      <button @click="run('check')">check</button>
      <button class="danger" @click="run('off')">off</button>
      <button @click="run('sync')">sync</button>
      <span v-if="err" class="err-msg">{{ err }}</span>
    </div>
    <ReportPanel v-if="report" :title="reportTitle" :report="report" :project-id="props.project.id" @applied="onApplied" @close="report = null" />
  </div>
</template>
