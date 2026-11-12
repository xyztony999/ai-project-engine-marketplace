<script setup>
// 报告面板：就地展开于触发分区内（单一实例），按 engine-cli 报告契约结构化渲染。
// 三形态：checks（doctor/check/refused 逐项列表）· list（profile 表格）· action（use/activate/off/sync 键值卡）；
// 原始 JSON 恒可展开（折叠区），兜底形态直接显示 JSON。
import { t } from '../i18n';
import { computed, ref } from 'vue';
import { api } from '../api';
import { setMsg } from '../store';
import { verdictClass, statusIcon } from '../format';

const props = defineProps({
  title: { type: String, default: '' },
  report: { type: Object, default: null },
  projectId: { type: String, default: '' }, // 修复动作需要（POST /fix）
});
const emit = defineEmits(['close', 'applied']); // applied：修复后携带新报告上抛，父级更新 report

const model = computed(() => {
  const r = props.report;
  if (!r || typeof r !== 'object' || Array.isArray(r)) return { kind: 'unknown' };

  // 逐项检查报告（doctor / check / refused）
  if (Array.isArray(r.checks) || r.status === 'refused') {
    const sum = r.summary || r.checkSummary || null;
    const verdict = r.verdict || (r.status === 'refused' ? 'REFUSED' : r.status || '?');
    const meta = [];
    if (r.profile) {
      const chain = (r.profile.chain || []).length ? t('gui.rp.chainLine', { n1: r.profile.chain.join(' → ') }) : '';
      meta.push(['profile', `${r.profile.name}${r.profile.type ? `（${r.profile.type}）` : ''}${chain}`]);
    }
    if (r.combo) meta.push([t('gui.rp.combo'), t('gui.rp.comboValue', { n1: r.combo.business || t('gui.rp.none'), n2: (r.combo.stacks || []).join('、') })]);
    if (r.chain && !r.combo) meta.push([t('gui.rp.chain'), r.chain.join(' → ')]);
    if (r.activation && (r.activation.active || (r.activation.stacks || []).length)) {
      const st = r.activation.stacks || [];
      meta.push([t('gui.rp.activation'), r.activation.active
        ? `${r.activation.active}${st.length ? t('gui.rp.stackJoin', { n1: st.join('、') }) : ''}`
        : t('gui.rp.stacksOnlyList', { n1: st.join('、') })]);
    }
    if (r.reason) meta.push([t('gui.rp.reason'), r.reason]);
    if (r.gate) meta.push([t('gui.rp.gate'), r.gate]);
    return { kind: 'checks', verdict, sum, meta, checks: Array.isArray(r.checks) ? r.checks : [] };
  }

  // profile 清单
  if (r.command === 'list') {
    return { kind: 'list', act: r.activation || { active: null, stacks: [] }, profiles: r.profiles || [] };
  }

  // 写操作（use/activate/off/sync）
  if (['use', 'activate', 'off', 'sync'].includes(r.command)) {
    const rows = [];
    if (r.reason) rows.push([t('gui.rp.reason'), r.reason, 'warn']);
    if (r.combo) rows.push([t('gui.rp.combo'), t('gui.rp.comboValue', { n1: r.combo.business || t('gui.rp.none'), n2: (r.combo.stacks || []).join('、') })]);
    if (r.chain) rows.push([t('gui.rp.chain'), r.chain.join(' → ')]);
    if (r.profile && r.profile.name) rows.push(['profile', r.profile.name]);
    if (r.updated !== undefined) {
      rows.push([t('gui.rp.copyUpdated'), t('gui.rp.copyUpdatedValue', { n1: r.updated, n2: r.changed, n3: r.symlinkChecked || 0, n4: r.relinked || 0 })]);
    }
    if (r.cleaned) rows.push([t('gui.rp.cleaned'), t('gui.rp.countItems', { n1: r.cleaned })]);
    return {
      kind: 'action',
      status: r.status,
      rows,
      mounts: Array.isArray(r.mounts) ? r.mounts : [],
      overrides: (r.overrides || []).map((o) => `${o.dst}: ${o.from} → ${o.to}`),
      warns: (r.warns || []).map((w) => `[${w.code}] ${w.msg}`),
      note: r.note || '',
    };
  }
  return { kind: 'unknown' };
});

const actionStatusClass = (s) => (s === 'ok' ? 'ok' : s === 'fail' ? 'fail' : 'plain');
const rawJson = computed(() => JSON.stringify(props.report, null, 2));

// ---- FR-F 修复动作：C-08/E-07 缺失环境变量 → 行内表单落盘（03 §4） ----
const fixKeys = computed(() => {
  if (!props.report || !Array.isArray(props.report.checks)) return [];
  const c = props.report.checks.find((x) => x.id === 'C-08' && x.status !== 'pass' && /E-07/.test(x.detail || ''));
  if (!c) return [];
  return [...new Set((c.detail.match(/[A-Z][A-Z0-9_]{2,}/g) || []).filter((x, i, arr) => arr.indexOf(x) === i))];
});
const fixValues = ref({});
const fixing = ref(false);
async function applyEnvFix(key) {
  const val = (fixValues.value[key] || '').trim();
  if (!val || fixing.value || !props.projectId) return;
  fixing.value = true;
  try {
    const r = (await api('POST', `/api/projects/${props.projectId}/fix`, {
      code: 'E-07',
      payload: { key, value: val },
    })).result;
    setMsg(t('gui.rp.fixDone', { n1: r.fixed.note }));
    emit('applied', r.report); // 父级更新 report → 面板就地刷新（03 §4）
  } catch (e) {
    setMsg(t('gui.rp.fixFailed', { n1: e.message }), true);
  } finally {
    fixing.value = false;
  }
}
</script>

<template>
  <div class="report-panel">
    <div class="detail-head">
      <h4>{{ title }}</h4>
      <button class="ghost" @click="emit('close')">{{ t('gui.common.close') }}</button>
    </div>

    <!-- 形态一：逐项检查（doctor / check / refused） -->
    <template v-if="model.kind === 'checks'">
      <div class="rp-summary">
        <span class="chip" :class="verdictClass(model.verdict)">{{ model.verdict }}</span>
        <span v-if="model.sum" class="chip plain"><span class="rp-c-ok">✓ {{ model.sum.pass }}</span> · <span class="rp-c-warn">⚠ {{ model.sum.warn }}</span> · <span class="rp-c-fail">✗ {{ model.sum.fail }}</span></span>
      </div>
      <div v-if="model.meta.length" class="rp-kv">
        <div v-for="(m, i) in model.meta" :key="i" class="rp-kv-row">
          <span class="rp-kv-k">{{ m[0] }}</span><span class="rp-kv-v">{{ m[1] }}</span>
        </div>
      </div>
      <ul v-if="model.checks.length" class="rp-checks">
        <li v-for="c in model.checks" :key="c.id" class="rp-check" :class="c.status">
          <span class="rp-check-ic" aria-hidden="true">{{ statusIcon(c.status) }}</span>
          <span class="rp-check-id">{{ c.id }}</span>
          <span class="rp-check-title">{{ c.title }}</span>
          <div class="rp-check-detail">{{ c.detail }}</div>
        </li>
      </ul>
      <!-- E-07 修复表单：键取自报告缺失项（与服务端白名单重算一致） -->
      <div v-for="k in fixKeys" :key="k" class="rp-fixrow">
        <code>{{ k }}</code> = <input v-model="fixValues[k]" type="text" :placeholder="t('gui.rp.envPlaceholder', { n1: k })" @keydown.enter="applyEnvFix(k)">
        <button :disabled="fixing || !(fixValues[k] || '').trim()" @click="applyEnvFix(k)">{{ fixing ? t('gui.rp.writing') : t('gui.rp.applyFix') }}</button>
      </div>
    </template>

    <!-- 形态二：profile 清单 -->
    <template v-else-if="model.kind === 'list'">
      <div class="rp-summary">
        <span class="chip plain">
          <template v-if="model.act.active"><span class="active-name">{{ model.act.active }}</span> {{ t('gui.rp.badgeActive') }}</template>
          <template v-else-if="model.act.stacks.length">{{ t('gui.list.stacksOnly') }}</template>
          <template v-else><span class="muted">{{ t('gui.rp.pureEngine') }}</span></template>
          <template v-if="model.act.stacks.length">{{ t('gui.rp.listStacks', { n1: model.act.stacks.join('、') }) }}</template>
        </span>
        <span class="chip plain">{{ t('gui.rp.totalProfiles', { n1: model.profiles.length }) }}</span>
      </div>
      <div class="rp-table-wrap">
        <table class="rp-table">
          <thead>
            <tr><th></th><th>{{ t('gui.rp.thName') }}</th><th>{{ t('gui.rp.thType') }}</th><th>{{ t('gui.rp.thDepends') }}</th><th>{{ t('gui.rp.thTitle') }}</th></tr>
          </thead>
          <tbody>
            <tr v-for="p in model.profiles" :key="p.name" :class="{ active: p.active }">
              <td class="rp-badges">
                <span v-if="p.active" class="chip ok">{{ t('gui.rp.badgeActive') }}</span>
                <span v-else-if="p.inStack" class="chip plain">{{ t('gui.act.inChain') }}</span>
                <span v-if="p.origin === 'engine'" class="chip plain" :title="t('gui.rp.bundledTip')">{{ t('gui.act.originEngine') }}</span>
              </td>
              <td class="rp-name">{{ p.name }}</td>
              <td>{{ p.type }}</td>
              <td class="muted">{{ p.depends.join(',') || '—' }}</td>
              <td v-if="p.parseOk">{{ p.title }}</td>
              <td v-else class="err-msg">PARSE-ERR: {{ p.parseError }}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <div class="rp-legend">{{ t('gui.rp.listLegend') }}</div>
    </template>

    <!-- 形态三：写操作（use / activate / off / sync） -->
    <template v-else-if="model.kind === 'action'">
      <div class="rp-summary">
        <span class="chip" :class="actionStatusClass(model.status)">{{ model.status }}</span>
      </div>
      <div v-if="model.rows.length" class="rp-kv">
        <div v-for="(row, i) in model.rows" :key="i" class="rp-kv-row">
          <span class="rp-kv-k">{{ row[0] }}</span>
          <span class="rp-kv-v" :class="{ 'rp-c-warn': row[2] === 'warn' }">{{ row[1] }}</span>
        </div>
      </div>
      <div v-if="model.mounts.length" class="rp-block">
        <div class="rp-block-h">{{ t('gui.rp.mountsBlock', { n1: model.mounts.length }) }}</div>
        <div class="rp-block-body mono">{{ model.mounts.join('\n') }}</div>
      </div>
      <div v-if="model.overrides.length" class="rp-block">
        <div class="rp-block-h">{{ t('gui.rp.overridesBlock', { n1: model.overrides.length }) }}</div>
        <div class="rp-block-body mono">{{ model.overrides.join('\n') }}</div>
      </div>
      <div v-if="model.warns.length" class="rp-block warn">
        <div class="rp-block-h">{{ t('gui.rp.warnsBlock', { n1: model.warns.length }) }}</div>
        <div class="rp-block-body">{{ model.warns.join('\n') }}</div>
      </div>
      <div v-if="model.note" class="muted" style="margin-top: 8px;">{{ model.note }}</div>
    </template>

    <!-- 兜底：未知报告形态 -->
    <pre v-else class="report-body">{{ rawJson }}</pre>

    <details class="rp-raw">
      <summary>{{ t('gui.rp.rawJson') }}</summary>
      <pre class="report-body">{{ rawJson }}</pre>
    </details>
  </div>
</template>
