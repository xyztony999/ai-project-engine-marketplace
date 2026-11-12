<script setup>
// 添加项目页（engine-gui-addflow D-AF-4）：列表页工具条迁来的独立页，双区并列——
// 区一「手动添加已有项目」（原 #add-form：路径 + 目录对话框 + 备注）成功后回列表；
// 区二「从想法新建」内嵌 WizardSteps（原 WizardModal 弹窗流程页内化），创建成功跳新项目详情页。
import { ref } from 'vue';
import { api } from '../api';
import { setMsg, refreshOverview } from '../store';
import { isTauri, pickDirectory } from '../native';
import WizardSteps from '../components/WizardSteps.vue';

const addRoot = ref('');
const addNote = ref('');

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
  try {
    await api('POST', '/api/projects', { root, note });
    addRoot.value = '';
    addNote.value = '';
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
    <div class="add-grid">
      <!-- 区一：手动添加已有项目（原列表页 #add-form 迁入） -->
      <div class="detail-section" id="add-manual">
        <h3>手动添加已有项目</h3>
        <p class="muted add-zone-sub">浏览或粘贴一个已初始化过引擎的项目文件夹路径，把它接入工作台。</p>
        <form class="add-form" @submit.prevent="addProject">
          <label class="wiz-field">项目文件夹路径
            <span class="root-input-wrap">
              <input v-model="addRoot" type="text" placeholder="D:\Path\To\MyProject" autocomplete="off">
              <button type="button" class="icon-btn" :title="isTauri ? '系统对话框选择目录' : '浏览器模式：粘贴路径提示'" aria-label="选择目录" @click="pickDir">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">
                  <path d="M1.5 4A1.5 1.5 0 0 1 3 2.5h3.2l1.5 2H13A1.5 1.5 0 0 1 14.5 6v6.5A1.5 1.5 0 0 1 13 14H3a1.5 1.5 0 0 1-1.5-1.5V4z"/>
                </svg>
              </button>
            </span>
          </label>
          <label class="wiz-field">备注 <span class="muted">（可选）</span>
            <input v-model="addNote" type="text" placeholder="工作台卡片备注" autocomplete="off">
          </label>
          <div class="add-actions">
            <button type="submit" class="primary">添加项目</button>
          </div>
        </form>
      </div>
      <!-- 区二：从想法新建（原 WizardModal 弹窗流程页内化，D-AF-5） -->
      <div class="detail-section" id="add-wizard">
        <h3>从想法新建</h3>
        <p class="muted add-zone-sub">描述你的想法，向导会建独立仓、预激活并注册到工作台，一步到位。</p>
        <WizardSteps @created="onWizardCreated" />
      </div>
    </div>
  </section>
</template>
