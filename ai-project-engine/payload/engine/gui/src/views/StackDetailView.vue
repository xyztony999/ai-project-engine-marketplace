<script setup>
// 技术栈详情页（frontend-design 交互重设计 2026-11-12：手风琴面板 → 独立页 #/stacks/:name，与项目详情同语法）：
// 资产树 + 使用方 / 文件查看编辑（复用引擎目录注册项的 docs 端点，D-S6 不变）。
// 页面自取数：/api/stacks（清单摘要：title/layers/requiresEnv/assets/parseOk）+ /api/stacks/:name（files/usedBy）。
import { t } from '../i18n';
import { ref, onMounted } from 'vue';
import { route } from '../router';
import { api } from '../api';
import { setMsg } from '../store';

const name = route.stackName;
const engine = ref(null);      // {version, root, projectId}
const meta = ref(null);        // 清单摘要（列表端点条目）
const detail = ref(null);      // GET /api/stacks/:name 的 stack
const missing = ref(false);
const activeFile = ref('');
const fileHtml = ref('');
const editing = ref(false);
const editRaw = ref('');
const saving = ref(false);
const editErr = ref('');
const registering = ref(false);

onMounted(async () => {
  try {
    const r = await api('GET', '/api/stacks');
    engine.value = r.engine;
    meta.value = r.stacks.find((s) => s.name === name) || null;
  } catch { /* 清单失败不拦详情——文件视图仍可用 */ }
  try {
    detail.value = (await api('GET', `/api/stacks/${name}`)).stack;
  } catch {
    missing.value = true;
  }
});

// 资产树分组：profiles/<name>/rules/... → rules 组
function fileGroups() {
  const m = new Map();
  for (const f of (detail.value && detail.value.files) || []) {
    const rel = f.split('/').slice(2).join('/'); // 去 profiles/<name>/
    const g = rel.includes('/') ? rel.split('/')[0] : 'profile';
    if (!m.has(g)) m.set(g, []);
    m.get(g).push({ rel, full: f });
  }
  return [...m.entries()];
}

async function openFile(f) {
  if (!engine.value || !engine.value.projectId) return;
  activeFile.value = f;
  editing.value = false;
  editErr.value = '';
  try {
    const doc = (await api('GET', `/api/projects/${engine.value.projectId}/doc?path=${encodeURIComponent(f)}`)).result;
    fileHtml.value = doc.html;
  } catch (e) {
    fileHtml.value = `<div class="err-msg">${e.message}</div>`;
  }
}

async function startEdit() {
  editErr.value = '';
  try {
    const r = (await api('GET', `/api/projects/${engine.value.projectId}/doc?path=${encodeURIComponent(activeFile.value)}&raw=1`)).result;
    editRaw.value = r.raw;
    editing.value = true;
  } catch (e) { editErr.value = e.message; }
}
async function saveFile() {
  if (saving.value) return;
  saving.value = true;
  editErr.value = '';
  try {
    await api('PUT', `/api/projects/${engine.value.projectId}/doc`, { path: activeFile.value, content: editRaw.value });
    setMsg(t('gui.common.saved'));
    editing.value = false;
    await openFile(activeFile.value);
  } catch (e) { editErr.value = e.message; } finally { saving.value = false; }
}

async function registerEngineRepo() {
  if (registering.value || !engine.value) return;
  registering.value = true;
  try {
    await api('POST', '/api/projects', { root: engine.value.root, note: t('gui.stackDetail.engineNote') });
    setMsg(t('gui.stackDetail.registered'));
  } catch (e) { setMsg(t('gui.stackDetail.registerFailed', { n1: e.message }), true); } finally { registering.value = false; }
}
</script>

<template>
  <section :key="name" id="view-stack-detail" class="view">
    <div class="detail-top">
      <a class="back-link" href="#/stacks">{{ t('gui.stackDetail.back') }}</a>
    </div>

    <div v-if="missing" class="empty">{{ t('gui.stackDetail.missing') }}<a href="#/stacks">{{ t('gui.stackDetail.backToList') }}</a>。</div>
    <template v-else>
      <div class="stack-head">
        <h2>{{ name }} <span v-if="meta && meta.title" class="muted" style="font-size:13px;font-weight:400;">{{ meta.title }}</span></h2>
        <div v-if="meta" class="chips">
          <span v-for="l in meta.layers" :key="l" class="chip plain">{{ l }}</span>
          <span class="chip plain">env {{ meta.requiresEnv.length }}</span>
          <span class="chip plain" :title="t('gui.stacks.assetCountTip')">{{ t('gui.stacks.assetCounts', { n1: meta.assets.rules, n2: meta.assets.skills, n3: meta.assets.agents }) }}</span>
        </div>
        <div v-if="meta && !meta.parseOk" class="err-msg">{{ t('gui.stacks.parseFailed', { n1: meta.parseError }) }}</div>
      </div>

      <div class="detail-section stack-detail">
        <div v-if="!detail" class="empty">{{ t('gui.common.loading') }}</div>
        <template v-else>
          <div class="stack-detail-grid">
            <div>
              <h4>{{ t('gui.stackDetail.filesTitle') }}</h4>
              <div v-if="engine && engine.projectId" class="stack-files">
                <template v-for="[g, files] in fileGroups()" :key="g">
                  <div class="tree-group">{{ g }}</div>
                  <div v-for="f in files" :key="f.full" class="tree-item" :class="{ active: activeFile === f.full }" @click="openFile(f.full)">{{ f.rel.split('/').pop() }}</div>
                </template>
              </div>
              <div v-else class="muted" style="padding:8px 0;">
                引擎目录未注册到工作台——栈文件查看/编辑需经引擎目录注册项。
                <button :disabled="registering" @click="registerEngineRepo">{{ registering ? t('gui.stackDetail.registering') : t('gui.stackDetail.registerNow') }}</button>
              </div>
              <h4 style="margin-top:12px;">{{ t('gui.stackDetail.usedByCount', { n1: detail.usedBy.length }) }}</h4>
              <div v-if="!detail.usedBy.length" class="muted">{{ t('gui.stackDetail.noUsedByHint') }}</div>
              <div v-for="u in detail.usedBy" :key="u.id" class="tree-item" @click="location.hash = `#/project/${u.id}`">{{ u.note || u.root }}</div>
            </div>
            <div class="stack-file-view">
              <template v-if="activeFile">
                <div class="docs-tools">
                  <code class="muted" style="font-size:12px;">{{ activeFile }}</code>
                  <span style="flex:1"></span>
                  <template v-if="editing">
                    <button :disabled="saving" @click="saveFile">{{ saving ? t('gui.common.saving') : t('gui.common.save') }}</button>
                    <button class="ghost" :disabled="saving" @click="editing = false">{{ t('gui.confirm.cancel') }}</button>
                  </template>
                  <button v-else @click="startEdit">{{ t('gui.common.edit') }}</button>
                </div>
                <div v-if="editErr" class="err-msg">{{ editErr }}</div>
                <textarea v-if="editing" v-model="editRaw" class="doc-edit" spellcheck="false" style="min-height:260px;"></textarea>
                <div v-else class="stack-file-html" v-html="fileHtml"></div>
              </template>
              <div v-else class="empty">{{ t('gui.stackDetail.pickFile') }}</div>
            </div>
          </div>
        </template>
      </div>
    </template>
  </section>
</template>
