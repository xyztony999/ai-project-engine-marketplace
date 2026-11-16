<script setup>
// 孵化向导步骤体（engine-gui-addflow D-AF-5：自 WizardModal 原样抽取，弹窗壳 → 页面内嵌壳）：
// 三步——基本信息+想法 → 选栈 → 预览确认。
// 落地 = 独立仓直建 + 预激活 + 注册 + INDEX 就绪（engine-gui-improvements 02 §2.2）；半成（激活被拒）同样进详情页展开报告。
// 想法描述支持导入 .md/.txt 文件填充（engine-gui-wizard-import D-WI-1~3）。
// 由 AddView 在「从想法新建」区调用（原弹窗唯一入口已随列表页工具条移除，WizardModal 退场）；/api/projects/wizard 契约零变更。
import { t } from '../i18n';
import { ref, computed, onMounted } from 'vue';
import { api } from '../api';
import { setMsg, refreshOverview, confirmChoice } from '../store';
import { isTauri, pickDirectory } from '../native';
import { validateFile, suggestFromImport, IMPORT_ACCEPT } from '../ideaImport.mjs';

const emit = defineEmits(['created']);

const step = ref(1);
const name = ref('');
const title = ref('');
const parentDir = ref('');
const idea = ref('');
const note = ref('');
const stacks = ref([]); // 勾选栈名
const catalog = ref([]);
const creating = ref(false);
const err = ref('');
const fileInput = ref(null);

const NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;
const nameOk = computed(() => NAME_RE.test(name.value));
const step1Ok = computed(() => nameOk.value && !!parentDir.value.trim());

onMounted(async () => {
  try {
    parentDir.value = (await api('GET', '/api/settings')).settings.defaultParentDirEffective || '';
  } catch { /* 手填 */ }
  try {
    catalog.value = (await api('GET', '/api/engine/catalog')).stacks;
  } catch (e) {
    err.value = t('gui.wiz.catalogFailed', { n1: e.message });
  }
});

async function pickDir() {
  const r = await pickDirectory(t('gui.wiz.pickParentTitle'));
  if (!r.native) {
    setMsg(r.error ? t('gui.settings.pickFailed') : t('gui.settings.pickBrowserHint'), true);
    return;
  }
  if (r.path) parentDir.value = r.path;
}

// ---- 想法描述导入（engine-gui-wizard-import D-WI-1~3）----

async function onFilePicked(e) {
  const file = e.target.files && e.target.files[0];
  e.target.value = ''; // 复位：允许连续选择同一文件再触发 change
  if (!file) return;
  let text = '';
  try {
    text = await file.text(); // WebView2/Chromium 原生 Blob 读取，本地零请求
  } catch {
    setMsg(t('gui.wiz.fileReadFailed'), true);
    return;
  }
  const v = validateFile({ name: file.name, size: file.size }, text);
  if (!v.ok) { setMsg(v.error, true); return; }
  applyImport(file.name, text);
}

async function applyImport(fileName, text) {
  const incoming = text.trim();
  const existing = idea.value.trim();
  if (existing) {
    // 非空必问（D-WI-2）：替换/追加/取消三选，Esc 与「取消」均不动原文
    const action = await confirmChoice({
      title: '导入文件',
      message: t('gui.wiz.importConfirm', { n1: fileName, n2: incoming.length, n3: existing.length }),
      choices: [
        { label: t('gui.wiz.importReplace'), value: 'replace' },
        { label: t('gui.wiz.importAppend'), value: 'append' },
        { label: t('gui.confirm.cancel'), value: null },
      ],
    });
    if (action === 'replace') idea.value = incoming;
    else if (action === 'append') idea.value = `${existing}\n\n${incoming}`;
    else return;
  } else {
    idea.value = incoming;
  }
  setMsg(t('gui.wiz.imported', { n1: fileName, n2: idea.value.trim().length }));
  suggestFields(fileName, incoming);
}

// 项目名/显示名空位建议（D-WI-3）：只填空字段，手工已填零打扰；推导不出合法值则不动
function suggestFields(fileName, text) {
  const s = suggestFromImport(fileName, text);
  const hinted = [];
  if (s.name && !name.value.trim()) { name.value = s.name; hinted.push(t('gui.wiz.projectName')); }
  if (s.title && !title.value.trim()) { title.value = s.title; hinted.push(t('gui.wiz.displayName')); }
  if (hinted.length) setMsg(t('gui.wiz.suggested', { n1: hinted.join('、') }));
}

async function create() {
  if (creating.value) return;
  creating.value = true;
  err.value = '';
  try {
    const r = await api('POST', '/api/projects/wizard', {
      name: name.value.trim(),
      title: title.value.trim(),
      parentDir: parentDir.value.trim(),
      idea: idea.value.trim(),
      note: note.value.trim(),
      stacks: stacks.value,
    });
    await refreshOverview();
    setMsg(r.report && r.report.status === 'refused'
      ? t('gui.wiz.createdRefused')
      : t('gui.wiz.created', { n1: r.report ? t('gui.wiz.andActivated') : t('gui.wiz.skeletonOnly'), n2: r.project.root }));
    emit('created', r.project.id);
  } catch (e) {
    err.value = e.message; // E-WIZ-*：页内内联，可改名/换目录重试（03 §2.3）
  } finally {
    creating.value = false;
  }
}
</script>

<template>
  <div class="wizard-flow">
    <div class="wizard-steps">
      <span :class="{ on: step >= 1 }">{{ t('gui.wiz.stepBasic') }}</span>
      <span :class="{ on: step >= 2 }">{{ t('gui.wiz.stepStacks') }}</span>
      <span :class="{ on: step >= 3 }">{{ t('gui.wiz.stepPreview') }}</span>
    </div>

    <!-- 步骤一：基本信息 -->
    <div v-if="step === 1" class="wizard-body">
      <div class="fld-2col">
        <label class="wiz-field"><span class="fld-label">{{ t('gui.wiz.projectName') }} <span class="muted">{{ t('gui.wiz.projectNameHint') }}</span></span>
          <input v-model="name" type="text" placeholder="如 demo-app" autocomplete="off">
          <span v-if="name && !nameOk" class="err-msg">{{ t('gui.wiz.projectNameErr') }}</span>
        </label>
        <label class="wiz-field"><span class="fld-label">{{ t('gui.wiz.displayName') }} <span class="muted">{{ t('gui.wiz.displayNameHint') }}</span></span>
          <input v-model="title" type="text" :placeholder="t('gui.wiz.displayPlaceholder')" autocomplete="off">
        </label>
      </div>
      <label class="wiz-field"><span class="fld-label">{{ t('gui.wiz.locationLabel') }} <span class="muted">{{ t('gui.wiz.locationHint') }}</span></span>
        <span class="root-input-wrap" style="display:flex;">
          <input v-model="parentDir" type="text" placeholder="D:\Project" autocomplete="off" style="flex:1;padding-right:34px;">
          <button type="button" class="icon-btn" :title="isTauri ? t('gui.settings.pickTipNative') : t('gui.settings.pickTipBrowser')" :aria-label="t('gui.settings.pickLabel')" style="position:static;transform:none;" @click="pickDir">
            <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
              <path d="M1.5 4A1.5 1.5 0 0 1 3 2.5h3.2l1.5 2H13A1.5 1.5 0 0 1 14.5 6v6.5A1.5 1.5 0 0 1 13 14H3a1.5 1.5 0 0 1-1.5-1.5V4z"/>
            </svg>
          </button>
        </span>
      </label>
      <div class="wiz-field">
        <div class="idea-row">
          <label for="idea-text" class="fld-label">{{ t('gui.wiz.ideaLabel') }} <span class="muted">{{ t('gui.wiz.ideaHint') }}</span></label>
          <button type="button" class="ghost mini idea-import-btn" :title="t('gui.wiz.importTip')" @click="fileInput && fileInput.click()">
            <svg width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
              <path d="M8 2v8m0 0 3-3M8 10 5 7"/><path d="M2.5 11v1.5A1.5 1.5 0 0 0 4 14h8a1.5 1.5 0 0 0 1.5-1.5V11"/>
            </svg>
            {{ t('gui.wiz.importBtn') }}
          </button>
          <input ref="fileInput" type="file" :accept="IMPORT_ACCEPT" class="idea-file-input" @change="onFilePicked">
        </div>
        <textarea id="idea-text" v-model="idea" rows="3" :placeholder="t('gui.wiz.ideaPlaceholder')"></textarea>
      </div>
      <label class="wiz-field"><span class="fld-label">{{ t('gui.wiz.noteLabel') }} <span class="muted">{{ t('gui.wiz.noteHint') }}</span></span>
        <input v-model="note" type="text" :placeholder="t('gui.wiz.notePlaceholder')" autocomplete="off">
      </label>
    </div>

    <!-- 步骤二：选栈 -->
    <div v-else-if="step === 2" class="wizard-body">
      <p class="muted" style="margin-top:0">{{ t('gui.wiz.step2Body') }}</p>
      <div v-if="!catalog.length" class="muted">{{ t('gui.wiz.catalogEmpty', { n1: err ? '：' + err : '' }) }}</div>
      <label v-for="s in catalog" :key="s.name" class="check-item" style="padding:4px 2px;">
        <input v-model="stacks" type="checkbox" :value="s.name">
        <span>{{ s.name }}　<span class="muted">{{ t('gui.wiz.bundledStack', { n1: s.title }) }}</span></span>
      </label>
    </div>

    <!-- 步骤三：预览确认 -->
    <div v-else class="wizard-body">
      <div class="rp-kv">
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.willCreate') }}</span><span class="rp-kv-v mono">{{ parentDir.replace(/[\\/]+$/, '') }}\\{{ name }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.skeleton') }}</span><span class="rp-kv-v">{{ t('gui.wiz.skeletonValue', { n1: name }) }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.willActivate') }}</span><span class="rp-kv-v">{{ stacks.length ? t('gui.wiz.activateCombo', { n1: name, n2: stacks.join('、') }) : t('gui.wiz.activateNone') }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.willRegister') }}</span><span class="rp-kv-v">{{ t('gui.wiz.registerValue', { n1: note ? t('gui.wiz.noteSuffix', { n1: note }) : '' }) }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.wiz.engineDir') }}</span><span class="rp-kv-v">{{ t('gui.wiz.engineDirNote') }}</span></div>
      </div>
    </div>

    <div v-if="err" class="err-msg" style="margin-top:8px;">{{ err }}</div>
    <div class="modal-foot">
      <button v-if="step > 1" class="ghost" :disabled="creating" @click="step -= 1">{{ t('gui.wiz.prev') }}</button>
      <span style="flex:1"></span>
      <button v-if="step < 3" :disabled="(step === 1 && !step1Ok) || creating" @click="step += 1">{{ t('gui.wiz.next') }}</button>
      <button v-else :disabled="creating || !step1Ok" @click="create">{{ creating ? t('gui.wiz.creating') : t('gui.wiz.confirmCreate') }}</button>
    </div>
  </div>
</template>
