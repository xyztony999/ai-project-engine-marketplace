<script setup>
// 添加项目页（engine-gui-addflow D-AF-4 → frontend-design 重设计 2026-11-14：双区并列 → 模式切换单列）——
// 页首两张模式卡（单选：接入已有项目 / 从想法新建），下方只渲染选中模式的表单，消除双卡失衡；
// 手动添加成功后回列表；从想法新建内嵌 WizardSteps（原弹窗流程页内化），创建成功跳新项目详情页。
import { ref, computed, watch, onBeforeUnmount } from 'vue';
import { api } from '../api';
import { setMsg, refreshOverview } from '../store';
import { t } from '../i18n';
import { isTauri, pickDirectory } from '../native';
import WizardSteps from '../components/WizardSteps.vue';

const mode = ref('wizard'); // 旗舰动线优先：默认「从想法新建」
const addRoot = ref('');
const addNote = ref('');

// ---- 开源开关与自动识别预勾（engine-gui-project-opensource D-OS-18）：六态 + osTouched 口径 ----
const addOsCheck = ref(false); // 复选框状态
const osTouched = ref(false); // 本次路径下用户点过复选框
const osDetected = ref(null); // 最近一次识别结果（boolean）；识别中 / 失败 / 空闲为 null
const osPhase = ref('idle'); // idle | debounce | detecting | done | failed
const osResult = ref(null); // 最近一次识别响应（{ isOpen, source, detail }）
const osError = ref('');
let osSeq = 0; // 竞态：每次请求递增序号，响应回来不相等就丢弃
let osTimer = null;
const osHint = computed(() => {
  if (osPhase.value === 'detecting') return t('gui.add.osDetecting');
  if (osPhase.value === 'done' && osResult.value) {
    const r = osResult.value;
    if (!r.isOpen) return t('gui.add.osHintNone');
    if (r.source === 'license-file') return t('gui.add.osHintFile', { n1: r.detail ?? '' });
    return t('gui.add.osHintPkg', { n1: r.detail ?? '' });
  }
  if (osPhase.value === 'failed') return t('gui.add.osHintFailed', { n1: osError.value });
  return '';
});

function clearOsTimer() {
  if (osTimer) { clearTimeout(osTimer); osTimer = null; }
}

async function detectOs(root, my) {
  if (my !== osSeq) return;
  osPhase.value = 'detecting';
  try {
    const r = await api('GET', '/api/projects/detect-open-source?root=' + encodeURIComponent(root));
    if (my !== osSeq) return; // 竞态：过期响应丢弃
    const os = r.openSource || { isOpen: false, source: null, detail: null };
    osResult.value = os;
    osDetected.value = !!os.isOpen;
    if (!osTouched.value) addOsCheck.value = !!os.isOpen;
    osPhase.value = 'done';
  } catch (e) {
    if (my !== osSeq) return;
    osResult.value = null;
    osDetected.value = null;
    osError.value = e.message;
    if (!osTouched.value) addOsCheck.value = false;
    osPhase.value = 'failed';
  }
}

watch(addRoot, (v) => {
  clearOsTimer();
  const my = ++osSeq; // 路径一变，在途响应作废；osTouched 与说明行一并清空
  osTouched.value = false;
  osResult.value = null;
  osDetected.value = null;
  osError.value = '';
  const root = (v || '').trim();
  if (!root) {
    addOsCheck.value = false;
    osPhase.value = 'idle';
    return;
  }
  osPhase.value = 'debounce';
  osTimer = setTimeout(() => { osTimer = null; detectOs(root, my); }, 400);
});
onBeforeUnmount(() => { clearOsTimer(); osSeq++; });

async function pickDir() {
  const r = await pickDirectory('选择项目仓根目录');
  if (!r.native) {
    setMsg(r.error ? '选择窗口打开失败——请直接粘贴路径' : '浏览器模式下请直接粘贴路径', true);
    return;
  }
  if (r.path) addRoot.value = r.path; // null = 用户取消，静默
}

async function addProject() {
  const root = addRoot.value.trim();
  const note = addNote.value.trim();
  if (!root) { setMsg('请输入项目文件夹路径（已初始化过引擎的项目）', true); return; }
  const body = { root, note };
  // 只有复选框状态不等于识别结果（null 按 false）才发 openSource——不碰开关 = 一直按自动识别
  if (addOsCheck.value !== (osDetected.value ?? false)) body.openSource = addOsCheck.value;
  try {
    await api('POST', '/api/projects', body);
    clearOsTimer();
    osSeq++;
    addRoot.value = '';
    addNote.value = '';
    addOsCheck.value = false;
    osTouched.value = false;
    osDetected.value = null;
    osResult.value = null;
    osError.value = '';
    osPhase.value = 'idle';
    setMsg('已添加');
    await refreshOverview();
    location.hash = '#/'; // 添加完回到项目列表（D0 确认）；列表数据已随 refreshOverview 就绪
  } catch (e) {
    setMsg(`添加失败：${e.message}`, true);
  }
}

function onWizardCreated(projectId) {
  location.hash = `#/project/${projectId}`; // 向导创建成功沿现状跳新项目详情页（D0 确认）
}
</script>

<template>
  <section id="view-add" class="view">
    <div class="detail-top">
      <a class="back-link" href="#/">← 项目列表</a>
    </div>
    <div class="add-head">
      <h2>添加项目</h2>
      <p class="muted">把已有的引擎项目仓接入工作台，或从一个想法直接孵化新仓。</p>
    </div>

    <!-- 模式选择带（单选）：选中态 accent 描边+弱底，路径一选即渲染对应表单 -->
    <div class="mode-band" role="radiogroup" aria-label="添加方式">
      <button type="button" class="mode-card" :class="{ on: mode === 'manual' }" role="radio" :aria-checked="mode === 'manual'" @click="mode = 'manual'">
        <span class="mode-head">
          <svg class="mode-ic" width="18" height="18" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" aria-hidden="true">
            <path d="M1.5 4A1.5 1.5 0 0 1 3 2.5h3.2l1.5 2H13A1.5 1.5 0 0 1 14.5 6v6.5A1.5 1.5 0 0 1 13 14H3a1.5 1.5 0 0 1-1.5-1.5V4z"/>
          </svg>
          {{ t('gui.add.modeManualTitle') }}
        </span>
        <span class="mode-desc">{{ t('gui.add.modeManualDesc') }}</span>
      </button>
      <button type="button" class="mode-card" :class="{ on: mode === 'wizard' }" role="radio" :aria-checked="mode === 'wizard'" @click="mode = 'wizard'">
        <span class="mode-head">
          <svg class="mode-ic" width="18" height="18" viewBox="0 0 16 16" fill="currentColor" aria-hidden="true">
            <path d="M8 1.5l1.7 4.8L14.5 8l-4.8 1.7L8 14.5 6.3 9.7 1.5 8l4.8-1.7L8 1.5z"/>
          </svg>
          {{ t('gui.add.modeWizardTitle') }}
        </span>
        <span class="mode-desc">{{ t('gui.add.modeWizardDesc') }}</span>
      </button>
    </div>

    <!-- 手动添加：接入已有项目仓 -->
    <div v-if="mode === 'manual'" class="detail-section add-pane" id="add-manual">
      <form class="add-form" @submit.prevent="addProject">
        <label class="wiz-field"><span class="fld-label">项目文件夹路径</span>
          <span class="root-input-wrap">
            <input v-model="addRoot" type="text" placeholder="D:\Path\To\MyProject" autocomplete="off">
            <button type="button" class="icon-btn" :title="isTauri ? '系统对话框选择目录' : '浏览器模式：粘贴路径提示'" aria-label="选择目录" @click="pickDir">
              <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
                <path d="M1.5 4A1.5 1.5 0 0 1 3 2.5h3.2l1.5 2H13A1.5 1.5 0 0 1 14.5 6v6.5A1.5 1.5 0 0 1 13 14H3a1.5 1.5 0 0 1-1.5-1.5V4z"/>
              </svg>
            </button>
          </span>
        </label>
        <label class="wiz-field"><span class="fld-label">备注 <span class="muted">（可选）</span></span>
          <input v-model="addNote" type="text" placeholder="工作台卡片备注" autocomplete="off">
        </label>
        <div class="add-os-field">
          <label class="check-item"><input id="add-os-check" v-model="addOsCheck" type="checkbox" @change="osTouched = true"><span>{{ t('gui.add.osCheck') }}</span></label>
          <div v-if="osHint" id="add-os-hint" class="muted add-os-hint">{{ osHint }}</div>
        </div>
        <div class="add-actions">
          <button type="submit" class="primary">添加项目</button>
        </div>
      </form>
    </div>

    <!-- 从想法新建：内嵌向导（原 WizardModal 弹窗流程页内化，D-AF-5） -->
    <div v-else class="detail-section add-pane" id="add-wizard">
      <WizardSteps @created="onWizardCreated" />
    </div>
  </section>
</template>
