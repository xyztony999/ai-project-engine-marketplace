<script setup>
// 详情分区③：文档（树/渲染/搜索/mermaid——原计划⑤能力，Vue 化移植；
// INDEX 状态板已并入领域视图分区（engine-gui-domains D-M3），此处承接 pendingDoc 深链）
import { t } from '../i18n';
import { ref, onMounted } from 'vue';
import { api } from '../api';
import { setMsg, confirmAction } from '../store';

const props = defineProps({ project: { type: Object, required: true } });

const tree = ref(null);
const activeFile = ref('');
const contentHtml = ref('<div class="empty">' + t('gui.docs.pickDoc') + '</div>');
const query = ref('');
const hits = ref(null);

async function loadTree() {
  tree.value = null;
  hits.value = null;
  showRefs.value = false;
  refsData.value = null;
  contentHtml.value = '<div class="empty">' + t('gui.docs.pickDoc') + '</div>';
  if (props.project.error) return;
  try {
    tree.value = (await api('GET', `/api/projects/${props.project.id}/docs`)).result;
  } catch (e) {
    tree.value = { sections: [], error: e.message };
  }
}
onMounted(loadTree);

// 分组：目录 → 文件列表（与旧版一致）
function groups(section) {
  const m = new Map();
  for (const f of section.files) {
    const parts = f.split('/');
    const g = parts.length > 1 ? parts.slice(0, -1).join('/') : '·';
    if (!m.has(g)) m.set(g, []);
    m.get(g).push(f);
  }
  return [...m.entries()];
}

async function openDoc(f) {
  activeFile.value = f;
  editing.value = false;
  editErr.value = '';
  if (showRefs.value) loadRefs(); // 引用面板展开时随当前文档刷新
  try {
    const doc = (await api('GET', `/api/projects/${props.project.id}/doc?path=${encodeURIComponent(f)}`)).result;
    contentHtml.value = doc.html;
    activeEditable.value = !!doc.editable;
    await renderMermaidNextTick();
  } catch (e) {
    contentHtml.value = `<div class="err-msg">${e.message}</div>`;
    activeEditable.value = false;
  }
}

// ---- FR-D 就地编辑（03 §6）：白名单内文件 [编辑] → textarea → 保存（PUT）/取消 ----
const activeEditable = ref(false);
const editing = ref(false);
const editRaw = ref('');
const saving = ref(false);
const editErr = ref('');

async function startEdit() {
  if (!activeFile.value) return;
  editErr.value = '';
  try {
    const r = (await api('GET', `/api/projects/${props.project.id}/doc?path=${encodeURIComponent(activeFile.value)}&raw=1`)).result;
    editRaw.value = r.raw;
    editing.value = true;
  } catch (e) {
    editErr.value = e.message;
  }
}
async function saveDoc() {
  if (saving.value) return;
  saving.value = true;
  editErr.value = '';
  try {
    await api('PUT', `/api/projects/${props.project.id}/doc`, { path: activeFile.value, content: editRaw.value });
    setMsg(t('gui.common.saved'));
    await openDoc(activeFile.value); // 重取重渲（mermaid 重画）
  } catch (e) {
    editErr.value = e.message; // 编辑态保留（03 §6）
  } finally {
    saving.value = false;
  }
}
async function cancelEdit() {
  if (editErr.value === '' && editing.value && !(await confirmAction({ title: t('gui.docs.discardTitle'), message: t('gui.docs.discardMsg'), confirmText: t('gui.docs.discardBtn') }))) return;
  editing.value = false;
  editErr.value = '';
}

async function search() {
  const q = query.value.trim();
  if (q.length < 2) return;
  try {
    const r = (await api('GET', `/api/projects/${props.project.id}/search?q=${encodeURIComponent(q)}`)).result;
    hits.value = r.hits;
  } catch (e) {
    hits.value = [];
  }
}

function openHit(h) {
  hits.value = null;
  openDoc(h.path);
}

// ---- 跨文档链接导航：内容区相对 md 链接 → 按当前文档目录解析后 openDoc；http(s)/mailto/页内锚点走默认行为 ----
// 解析结果为项目根相对路径（与树/doc?path= 同形）；越出项目根返回 null
function resolveDocHref(from, href) {
  let p = href.split('#')[0].split('?')[0];
  try { p = decodeURIComponent(p); } catch { /* 非法转义按原文 */ }
  if (!p) return null;
  const segs = p.startsWith('/') ? [] : from.split('/').slice(0, -1); // 「/」开头按项目根相对
  for (const s of p.split('/')) {
    if (!s || s === '.') continue;
    if (s === '..') {
      if (!segs.length) return null;
      segs.pop();
    } else segs.push(s);
  }
  return segs.length ? segs.join('/') : null;
}
function onContentClick(e) {
  const a = e.target && e.target.closest ? e.target.closest('a[href]') : null;
  if (!a || !e.currentTarget.contains(a)) return;
  const href = a.getAttribute('href') || '';
  if (!href || href.startsWith('#') || /^(https?:|mailto:)/i.test(href)) return; // 外链/锚点：默认行为
  e.preventDefault(); // 相对链接不让 SPA 跳走
  const target = resolveDocHref(activeFile.value, href);
  if (!target) return setMsg(t('gui.docs.linkEscapes', { n1: href }), true);
  if (!/\.md$/i.test(target)) return setMsg(t('gui.docs.notMarkdown', { n1: target }), false, 'warning');
  openDoc(target);
}

// ---- 引用反链（GET /api/projects/:id/refs）：「引用本文件」(refedBy) /「被本文件引用」(refs) ----
const showRefs = ref(false);
const refsData = ref(null); // { path, refs, refedBy } | { error }
const refsLoading = ref(false);
async function loadRefs() {
  const f = activeFile.value;
  if (!f) return;
  refsLoading.value = true;
  try {
    const r = (await api('GET', `/api/projects/${props.project.id}/refs?path=${encodeURIComponent(f)}`)).result;
    if (activeFile.value === f) refsData.value = r; // 快速切换时丢弃过期响应
  } catch (e) {
    if (activeFile.value === f) refsData.value = { error: e.message };
  } finally {
    if (activeFile.value === f) refsLoading.value = false;
  }
}
function toggleRefs() {
  showRefs.value = !showRefs.value;
  if (showRefs.value) loadRefs();
}

// （原 store.pendingDoc 跨分区深链机制已随领域视图「查看原文」入口移除而清理——写入方不存在）

// mermaid：动态 import /vendor/mermaid（npm 依赖；未安装/失败降级源码块）
let mermaidMod = null;
async function renderMermaidNextTick() {
  await new Promise((r) => requestAnimationFrame(r));
  const el = document.querySelector('#docs-content');
  if (!el) return;
  const blocks = el.querySelectorAll('pre.code.lang-mermaid');
  if (!blocks.length) return;
  if (!mermaidMod) {
    try { mermaidMod = await import('/vendor/mermaid/mermaid.esm.min.mjs'); }
    catch { return; }
  }
  try {
    const mermaid = mermaidMod.default;
    // 主题跟随当前样式风格（data-theme 切换后重渲的图随之换肤）
    const t = document.documentElement.getAttribute('data-theme') === 'light' ? 'default' : 'dark';
    mermaid.initialize({ startOnLoad: false, theme: t, securityLevel: 'strict' });
    for (let i = 0; i < blocks.length; i++) {
      const b = blocks[i];
      try {
        const { svg } = await mermaid.render(`mmd-${Date.now()}-${i}`, b.textContent);
        const div = document.createElement('div');
        div.className = 'mermaid';
        div.innerHTML = svg; // mermaid securityLevel=strict 下的受控产物
        b.replaceWith(div);
      } catch { /* 单块解析失败保留源码 */ }
    }
  } catch { /* mermaid 初始化失败保留源码 */ }
}
</script>

<template>
  <div id="docs-sec" class="detail-section">
    <h3 id="docs-title">{{ t('gui.docs.title') }}</h3>
    <div class="docs-tools">
      <input v-model="query" type="text" :placeholder="t('gui.docs.searchPlaceholder')" autocomplete="off" @keydown.enter="search">
      <button @click="search">{{ t('gui.docs.searchBtn') }}</button>
      <template v-if="activeFile">
        <button :class="{ on: showRefs }" :title="t('gui.docs.refsTip')" @click="toggleRefs">{{ showRefs ? t('gui.docs.hideRefs') : t('gui.docs.refsBtn') }}</button>
        <template v-if="!editing">
          <button v-if="activeEditable" :title="t('gui.docs.editTip')" @click="startEdit">{{ t('gui.common.edit') }}</button>
        </template>
        <template v-else>
          <button :disabled="saving" @click="saveDoc">{{ saving ? t('gui.common.saving') : t('gui.common.save') }}</button>
          <button class="ghost" :disabled="saving" @click="cancelEdit">{{ t('gui.confirm.cancel') }}</button>
        </template>
      </template>
    </div>
    <div v-if="showRefs && activeFile" id="docs-refs">
      <div v-if="refsData && refsData.error" class="err-msg">{{ refsData.error }}</div>
      <div v-else-if="!refsData" class="empty">{{ refsLoading ? t('gui.common.loading') : t('gui.docs.noData') }}</div>
      <div v-else class="refs-cols">
        <div class="refs-col">
          <div class="refs-head">{{ t('gui.docs.refedBy', { n1: refsData.refedBy.length }) }}</div>
          <div v-if="!refsData.refedBy.length" class="refs-none">{{ t('gui.common.none') }}</div>
          <div v-for="p in refsData.refedBy" :key="'by:' + p" class="refs-item" :title="p" @click="openDoc(p)">{{ p }}</div>
        </div>
        <div class="refs-col">
          <div class="refs-head">{{ t('gui.docs.refsTo', { n1: refsData.refs.length }) }}</div>
          <div v-if="!refsData.refs.length" class="refs-none">{{ t('gui.common.none') }}</div>
          <div v-for="p in refsData.refs" :key="'to:' + p" class="refs-item" :title="p" @click="openDoc(p)">{{ p }}</div>
        </div>
      </div>
    </div>
    <div v-if="hits" id="docs-search-results">
      <div v-if="!hits.length" class="search-count">{{ t('gui.docs.searchNoHits') }}</div>
      <template v-else>
        <div class="search-count">{{ t('gui.docs.searchHits', { n1: hits.length }) }}</div>
        <div v-for="h in hits" :key="h.path + h.line" class="search-hit" @click="openHit(h)">
          <span class="hit-path">{{ h.path }}:{{ h.line }}</span>
          <span class="hit-snippet">{{ h.snippet }}</span>
        </div>
      </template>
    </div>
    <div class="docs-layout">
      <nav id="docs-tree">
        <div v-if="!tree" class="empty">{{ t('gui.common.loading') }}</div>
        <div v-else-if="tree.error" class="err-msg">{{ tree.error }}</div>
        <div v-else-if="!tree.sections.length" class="empty">{{ t('gui.docs.noDocs') }}</div>
        <div v-for="section in tree.sections" :key="section.title" class="tree-section">
          <div class="tree-head">{{ section.title }}</div>
          <template v-for="[g, files] in groups(section)" :key="g">
            <div v-if="g !== '·'" class="tree-group">{{ g }}</div>
            <div v-for="f in files" :key="f" class="tree-item" :class="{ active: activeFile === f }" :title="f" @click="openDoc(f)">
              {{ f.split('/').pop() }}
            </div>
          </template>
        </div>
      </nav>
      <!-- 编辑态：等宽 textarea（03 §6）；浏览态为服务端受控 HTML -->
      <div v-if="editing" class="doc-edit-wrap">
        <div v-if="editErr" class="err-msg">{{ editErr }}</div>
        <textarea v-model="editRaw" class="doc-edit" spellcheck="false"></textarea>
      </div>
      <article v-else id="docs-content" @click="onContentClick" v-html="contentHtml"></article>
    </div>
  </div>
</template>
