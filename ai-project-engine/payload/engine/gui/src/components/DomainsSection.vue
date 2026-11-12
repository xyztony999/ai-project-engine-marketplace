<script setup>
// 领域视图分区（老契约管线接入）：数据统一来自 GET /api/projects/:id/funcview——
// lib/doccenter.js 老契约 { domains, domainDetails }（项目仓 profiles/<active>/doc-center.json 逐字优先，
// 缺失时生成器按架构合成并写回），deck-loop（DDD）与 fallback 项目同构，不再吃快照双端点。
// L1=分层域图（层框+序号+层间依赖连接符+内嵌域间依赖图）：domains[id].layer 分层（rich passthrough 域清单
// 分层；fallback/裸仓生成器补「业务域」单层，旧落盘文件无 layer 同样归单层——层框形态恒在）；
// related passthrough 驱动域间依赖边，契约无 related 时保持层间连接符、隐藏跨域边（不硬造）。
// L2=域详情三面板（老 enterDomain 复刻）：A 领域对象清单（三色对象图——domainDetails.objects 显式
// type/parent：agg→关系边、parent→1:N 边，老 renderDomainDetail 语义）、B 流程与模块引用（fb-grid 鱼骨：
// spine 主干 + upperRibs 上排子功能 + lowerRibs 下排支撑，col 对齐脊柱列——直吃老契约 fishbone，不再前端自造）、
// C 右侧悬浮锚点导航 + 聚合根实体卡（type=aggregate，就地展开关系/下属对象）。
import { t } from '../i18n';
import { ref, computed, onMounted, onUnmounted, nextTick, watch } from 'vue';
import { api } from '../api';
import { setMsg } from '../store';
import { renderSvg, currentTheme } from '../mermaid';

// hsl → hex（mermaid style 需具体色值；暗主题节点填充 30% 亮度、描边 55%）
const hslHex = (h, s, l) => {
  const a = (s / 100) * Math.min(l / 100, 1 - l / 100);
  const f = (k) => {
    const x = (k + h / 30) % 12;
    const c = l / 100 - a * Math.max(-1, Math.min(x - 3, 9 - x, 1));
    return Math.round(255 * c).toString(16).padStart(2, '0');
  };
  return `#${f(0)}${f(8)}${f(4)}`;
};

const props = defineProps({ project: { type: Object, required: true } });

const snap = ref(null); // 老契约载荷 { domains, domainDetails }（或 { error }）
const reloading = ref(false);

// 拉取/刷新 funcview（手编 profiles/<name>/doc-center.json 后服务端直读即最新——
// 前端此前仅挂载拉一次，页面停留期间无刷新途径）：保留当前域详情（仍存在时），否则回 L1
async function loadSnap({ silent } = {}) {
  if (props.project.error) return;
  if (!silent) reloading.value = true;
  const keep = selKey.value;
  try {
    const next = (await api('GET', `/api/projects/${props.project.id}/funcview`)).result;
    snap.value = next;
    selKey.value = keep && (next.domains || {})[keep] ? keep : '';
    layerGraphSvg.value = '';
    if (selKey.value) { await nextTick(); renderObjectGraph(domainList.value.find((d) => d.key === selKey.value)); } // 停留在 L2：重渲该域对象图
  } catch (e) {
    if (!silent) snap.value = { error: e.message };
  } finally {
    reloading.value = false;
  }
}
onMounted(() => loadSnap({ silent: true }).then(() => {
  window.addEventListener('resize', onResize);
}));
// 项目切换复用组件时重拉（key 失效兜底）
watch(() => props.project.id, () => { selKey.value = ''; loadSnap({ silent: true }); });

onUnmounted(() => {
  window.removeEventListener('resize', onResize);
  clearTimeout(resizeTimer);
});

// 域序号驱动黄金角色相轮转（每域一色）
const hueOf = (i) => Math.round((210 + i * 137.5) % 360);
const clip = (s, n) => (String(s || '').length > n ? `${String(s || '').slice(0, n)}…` : String(s || ''));

// ---- 域清单（单一数据源=老契约 domains）：键序即域序；layer 缺失（旧落盘文件/无分层语义）归单层「业务域」----
const domainList = computed(() => {
  const ds = (snap.value && snap.value.domains) || {};
  const details = (snap.value && snap.value.domainDetails) || {};
  return Object.entries(ds).map(([id, d], i) => ({
    key: `d${i}`, id, name: d.name || id,
    layer: String(d.layer || '').trim() || t('gui.dom.defaultLayer'),
    related: d.related || '',
    fishbone: d.fishbone || { spine: [], upperRibs: [], lowerRibs: [] },
    detail: details[id] || null,
    hue: hueOf(i),
  }));
});
// L1 域卡副标：有对象数据按对象数；fallback 域按子功能/主线卡数
const cardLabel = (d) => {
  if (d.detail) return t('gui.dom.nObjects', { n1: d.detail.objects.length });
  const fb = d.fishbone;
  return fb.upperRibs.length ? t('gui.dom.nSubfuncs', { n1: fb.upperRibs.length }) : t('gui.dom.nSpine', { n1: fb.spine.length });
};

// ---- L1 分层（老 renderL1 arch-layer 形态的数据面）：按域首次出现序归组；层色固定语义 hue ----
const layerHueOf = (l) => (/核心/.test(l) ? 217 : /支撑/.test(l) ? 262 : /基础数据/.test(l) ? 175 : /通用/.test(l) ? 35 : 215);
const LAYER_NUM = ['❶', '❷', '❸', '❹', '❺', '❻', '❼', '❽'];
const layerGroups = computed(() => {
  const gs = [];
  for (const d of domainList.value) {
    let g = gs.find((x) => x.name === d.layer);
    if (!g) { g = { name: d.layer, hue: layerHueOf(d.layer), items: [] }; gs.push(g); }
    g.items.push(d);
  }
  return gs;
});

// ---- 域间边（契约 related passthrough 解析）：纯域名=本域依赖段域（本域-->段域）；----
// 注记含「被引用/被调用/被下发」=段域是引用/调用/接收方（段域-->本域，虚线弱化）；
// 「全部业务域/全部域」展开为实际各域（跳过自身）。契约无 related（fallback/裸仓）→ 无边：
// 层间连接符仍在，跨域依赖图不渲染（不硬造）。
// 关联域尾注 → 芯片（拆 、/，）
function relatedList(s) { return String(s || '').split(/[、，,]/).map((x) => x.trim()).filter(Boolean); }

const domainEdges = computed(() => {
  const ds = domainList.value;
  if (ds.length < 2) return [];
  const edges = [];
  const seen = new Set();
  const push = (from, to, dashed) => {
    const k = `${from}=>${to}:${dashed ? 'd' : 's'}`;
    if (from !== to && !seen.has(k)) { seen.add(k); edges.push({ from, to, dashed }); }
  };
  const matchDomain = (t) => ds.find((d) => d.name === t || d.name.includes(t) || t.includes(d.name.replace(/（[^）]*）/g, '')));
  for (const d of ds) {
    for (const seg of relatedList(d.related)) {
      const note = (seg.match(/（([^）]*)）/) || [])[1] || '';
      const target = seg.replace(/（[^）]*）/g, '').trim();
      if (!target) continue;
      const passive = /被引用|被调用|被下发|被提供/.test(note);
      if (/^全部/.test(target)) {
        for (const other of ds) if (other.name !== d.name) passive ? push(other.name, d.name, true) : push(d.name, other.name, false);
        continue;
      }
      const t = matchDomain(target);
      if (!t) continue;
      passive ? push(t.name, d.name, true) : push(d.name, t.name, false);
    }
  }
  return edges;
});

// 内嵌依赖图：graph TD，subgraph=层（与上方 HTML 分层一致）、节点=域（每域一色）、边=domainEdges
async function renderLayerGraph() {
  const ds = domainList.value;
  if (!ds.length || !domainEdges.value.length) return;
  const lines = ['graph TD'];
  layerGroups.value.forEach((g, gi) => {
    lines.push(`  subgraph s${gi}["${g.name}"]`);
    for (const d of g.items) {
      const i = ds.indexOf(d);
      lines.push(`    d${i}["${d.name.replace(/（[^）]*）/g, '')}<br/>${cardLabel(d)}"]`);
    }
    lines.push('  end');
  });
  for (const e of domainEdges.value) lines.push(`  ${idOf(e.from, ds)} ${e.dashed ? '-.->' : '-->'} ${idOf(e.to, ds)}`);
  const light = currentTheme() === 'light';
  ds.forEach((d, i) => lines.push(`  style d${i} fill:${hslHex(d.hue, 45, 32)},stroke:${hslHex(d.hue, 45, 55)},color:#fff`));
  layerGroups.value.forEach((g, gi) => lines.push(`  style s${gi} fill:${hslHex(g.hue, light ? 55 : 30, light ? 96 : 14)},stroke:${hslHex(g.hue, 45, light ? 78 : 42)}`));
  const svg = await renderSvg(lines.join('\n'), currentTheme());
  if (svg) layerGraphSvg.value = svg;
  else setMsg(t('gui.dom.depGraphFailed'), true);
}
const layerGraphSvg = ref('');
const idOf = (c, ds) => `d${ds.findIndex((d) => d.name === c)}`;

// ---- 两级钻取：L1 域卡 → L2 域详情 ----
const selKey = ref('');   // '' = L1
const lastKey = ref('');  // 返回 L1 后保留上次所选域的 active 态
const cur = computed(() => (selKey.value ? domainList.value.find((d) => d.key === selKey.value) || null : null));
function enter(d) {
  selKey.value = d.key;
  lastKey.value = d.key;
  entOpen.value = '';
  anchor.value = (d.detail && d.detail.objects && d.detail.objects.length) ? 'l2-detail' : 'l2-fishbone';
  renderObjectGraph(d);
  nextTick(() => { document.getElementById('domains')?.scrollIntoView({ block: 'nearest' }); });
}
function back() { selKey.value = ''; }

// ---- L2 面板A：领域对象清单（老 renderDomainDetail 语义）----
// agg=首个聚合根（无则首对象）；relation 非空且无 parent → agg→对象（边标 relation 主段）；
// parent → 宿主→子实体（1:N）；节点按契约显式 type 三色（aggregate/child/entity）。
// 边标签瘦身：括号前主段；含点号取末段字段名并去 JSON 尾；截 16 字（全文在实体卡展开区）
const normRel = (rel) => {
  let s = String(rel || '').split(/（/)[0].trim();
  if (s.includes('.')) s = s.split('.').pop().replace(/\s*JSON$/i, '').trim() || s;
  return clip(s, 16);
};

// 三色 classDef：亮主题取老页原值；暗主题同色相深底浅字（实心蓝聚合根两主题一致）
const OBJ_CLASSDEF = {
  light: {
    agg: 'fill:#2563eb,stroke:#1d4ed8,stroke-width:3px,color:#fff,font-weight:bold',
    entity: 'fill:#f0fdf4,stroke:#16a34a,stroke-width:2px,color:#14532d',
    child: 'fill:#f5f3ff,stroke:#7c3aed,stroke-width:1px,color:#3b0764',
  },
  dark: {
    agg: 'fill:#2563eb,stroke:#60a5fa,stroke-width:3px,color:#fff,font-weight:bold',
    entity: 'fill:#0f2a1a,stroke:#16a34a,stroke-width:2px,color:#bbf7d0',
    child: 'fill:#1e1636,stroke:#7c3aed,stroke-width:1px,color:#ddd6fe',
  },
};
const mmText = (s) => String(s || '').replace(/["<>]/g, '');

// L2 对象图（进入域即渲染；渲染序号防快速切域时迟到结果覆盖）
const objSvg = ref('');
const objNote = ref('');
const objBusy = ref(false);
let objSeq = 0;
async function renderObjectGraph(d) {
  const seq = ++objSeq;
  objSvg.value = '';
  objNote.value = '';
  objBusy.value = false;
  const objects = (d.detail && d.detail.objects) || [];
  if (!objects.length) return;
  objBusy.value = true;
  const agg = objects.find((o) => o.type === 'aggregate') || objects[0];
  const ids = new Map(objects.map((o, i) => [o, `o${i}`]));
  const clsOf = (o) => (o.type === 'aggregate' ? 'agg' : o.type === 'child' ? 'child' : 'entity');
  const lines = ['graph LR'];
  lines.push(`  ${ids.get(agg)}["<b>${mmText(agg.name)}</b><br/>${[mmText(agg.table), t('gui.dom.aggregate')].filter(Boolean).join(' · ')}"]:::agg`);
  for (const o of objects) {
    if (o === agg) continue;
    const cond = o.condition ? ` [${mmText(o.condition)}]` : '';
    const sub = mmText(o.table);
    lines.push(`  ${ids.get(o)}["${mmText(o.name)}${cond}${sub ? `<br/>${sub}` : ''}"]:::${clsOf(o)}`);
  }
  let edges = 0;
  for (const o of objects) {
    if (o === agg) continue;
    if (o.parent) {
      const host = objects.find((x) => x.name === o.parent);
      lines.push(`  ${ids.get(host || agg)} -->|"1:N"| ${ids.get(o)}`);
      edges += 1;
    } else if (o.relation) {
      lines.push(`  ${ids.get(agg)} -->|"${mmText(normRel(o.relation))}"| ${ids.get(o)}`);
      edges += 1;
    }
  }
  for (const [cls, def] of Object.entries(OBJ_CLASSDEF[currentTheme()])) lines.push(`  classDef ${cls} ${def}`);
  const svg = await renderSvg(lines.join('\n'), currentTheme());
  if (seq !== objSeq) return;
  objBusy.value = false;
  if (!svg) { objNote.value = t('gui.dom.objGraphFailed'); setMsg(t('gui.dom.objGraphFailedToast'), true); return; }
  objSvg.value = svg;
  if (!edges) objNote.value = t('gui.dom.noRelations');
  // 面板B 主脊柱等高对齐：SVG 渲染会回流，nextTick 一遍 + 80ms 兜底一遍（老版 alignFishboneStages 时机）
  nextTick(alignStages);
  setTimeout(alignStages, 80);
}

// 面板A 副标（老 renderDomainDetail）：职责 · 前缀 · N 张表（空前缀不显空段）
const detailSub = computed(() => {
  const det = cur.value && cur.value.detail;
  if (!det) return '';
  return [det.description || cur.value.name, det.tablePrefix, det.tableCount ? t('gui.dom.nTables', { n1: det.tableCount }) : ''].filter(Boolean).join(' · ');
});

// ---- L2 面板B：流程与模块引用（老 fb-grid 列式流程关联图，直吃老契约 fishbone）----
// spine=主线串接卡（域内 INDEX 模块/聚合根卡/域单卡）；upperRibs=上排子功能卡、lowerRibs=下排支撑卡
//（col 对齐脊柱列，越界收拢到末列——老 renderFishboneHTML 同法）；生成器 lowerRibs 恒空数组，手工文件可填。
const fishbone = computed(() => {
  if (!cur.value) return null;
  const fb = cur.value.fishbone;
  const n = (fb.spine || []).length;
  if (!n) return null;
  const byCol = (ribs) => {
    const cols = Array.from({ length: n }, () => []);
    for (const r of ribs || []) cols[Math.min(r.col || 0, n - 1)].push(r);
    return cols;
  };
  return { spine: fb.spine, upperByCol: byCol(fb.upperRibs), lowerByCol: byCol(fb.lowerRibs) };
});
const upperAt = (i) => (fishbone.value ? fishbone.value.upperByCol[i] || [] : []);
const lowerAt = (i) => (fishbone.value ? fishbone.value.lowerByCol[i] || [] : []);
// 下排卡类别色（老 lowerModCls：cat=base 基础数据/platform 关联/其余 support 支撑）
const ribCls = (r) => (r.cat === 'base' ? 'fb-mod-base' : r.cat === 'platform' ? 'fb-mod-platform' : 'fb-mod-support');

// ---- L2 面板C 数据：聚合根实体卡（type=aggregate；无聚合根取首对象——老 aggObj 语义）----
const entCards = computed(() => {
  const objects = (cur.value && cur.value.detail && cur.value.detail.objects) || [];
  if (!objects.length) return [];
  const aggs = objects.filter((o) => o.type === 'aggregate');
  return aggs.length ? aggs : [objects[0]];
});
// 实体卡就地展开：关系（relation）/下属对象（契约显式 parent）/条件（condition）
const entOpen = ref('');
const childObjects = (a, d) => ((d && d.detail && d.detail.objects) || []).filter((o) => o.parent === a.name && o.name !== a.name);
const hasDetail = (a, d) => Boolean(a.relation || a.condition || childObjects(a, d).length);
const toggleEnt = (a, d) => {
  if (!hasDetail(a, d)) return;
  entOpen.value = entOpen.value === a.name ? '' : a.name;
};
// 主脊柱节点点击 → 定位同名实体卡（老版点击进模块文档，契约无模块文档路径，如实改为页内定位）
const entIndexOf = (name) => entCards.value.findIndex((a) => a.name === name);
const scrollToEnt = (i) => {
  if (i < 0) return;
  document.getElementById(`l2-ent-${i}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
};

// 主脊柱等高对齐（老 alignFishboneStages 复刻）：清空 above 撑高 → 测各 stage 顶位置 → 撑高 above 补差 → 箭头对 stage 中线
function alignStages() {
  const root = document.getElementById('l2-fishbone');
  if (!root) return;
  const aboves = [...root.querySelectorAll('.fb-col-above')];
  const arrows = [...root.querySelectorAll('.fb-col-arrow')];
  aboves.forEach((el) => { el.style.minHeight = ''; });
  arrows.forEach((el) => { el.style.marginTop = ''; });
  const stages = [...root.querySelectorAll('.fb-stage')];
  if (stages.length < 2) return;
  let maxY = 0;
  const pos = stages.map((s) => {
    const y = s.getBoundingClientRect().top;
    if (y > maxY) maxY = y;
    return [s, y];
  });
  for (const [s, y] of pos) {
    const d = Math.round(maxY - y);
    const above = s.closest('.fb-col-inner')?.querySelector('.fb-col-above');
    if (d > 0 && above) above.style.minHeight = `${above.offsetHeight + d}px`;
  }
  const gridTop = root.querySelector('.fb-grid')?.getBoundingClientRect().top ?? 0;
  for (const a of arrows) {
    const stage = a.previousElementSibling?.querySelector('.fb-stage');
    if (!stage) continue;
    const sr = stage.getBoundingClientRect();
    const mid = sr.top + sr.height / 2 - gridTop - a.offsetHeight / 2;
    if (mid > 0) a.style.marginTop = `${Math.round(mid)}px`;
  }
}
let resizeTimer = 0;
const onResize = () => {
  clearTimeout(resizeTimer);
  resizeTimer = setTimeout(alignStages, 120);
};

// ---- L2 面板C：右侧悬浮锚点导航（老 l2-anchor 复刻，点击平滑滚动 + active 高亮）----
const anchor = ref('l2-detail');
const anchorTo = (id) => {
  anchor.value = id;
  document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
};
</script>

<template>
  <div id="domains" class="detail-section">
    <div class="detail-head" style="margin:0 0 10px;">
      <h3 style="margin:0;">{{ t('gui.dom.title') }}</h3>
      <span style="flex:1"></span>
      <button class="ghost" :disabled="reloading" :title="t('gui.dom.refreshTip')" @click="loadSnap()">{{ reloading ? t('gui.dom.refreshing') : t('gui.dom.refresh') }}</button>
    </div>

    <div v-if="!snap" class="empty">{{ t('gui.common.loading') }}</div>
    <div v-else-if="snap.error" class="err-msg">{{ snap.error }}</div>
    <div v-else-if="!domainList.length" class="empty">{{ project.active || (project.stacks && project.stacks.length) ? t('gui.dom.noDocsActive') : t('gui.dom.noDocsInactive') }}</div>
    <template v-else>
      <!-- L1：分层域图（层框+序号+层间依赖连接符+内嵌域间依赖图）→ 点卡进 L2 -->
      <template v-if="!cur">
        <div class="detail-head">
          <nav class="dom-crumb" :aria-label="t('gui.dom.crumbLabel')"><span class="cur">{{ t('gui.dom.overview') }}</span></nav>
        </div>
        <div class="dom-info">{{ t('gui.dom.overviewInfo') }}</div>
        <div class="dom-arch">
          <div class="dom-arch-title">{{ t('gui.dom.overviewTitle', { n1: domainList.length, n2: layerGroups.length }) }}</div>
          <template v-for="(g, gi) in layerGroups" :key="g.name">
            <div v-if="gi" class="dom-dep" aria-hidden="true"><div class="dom-dep-line"></div><div class="dom-dep-head"></div><div class="dom-dep-label">{{ t('gui.rp.thDepends') }}</div></div>
            <div class="dom-layer" :style="{ '--lh': g.hue }">
              <div class="dom-layer-head">{{ LAYER_NUM[gi] || '·' }} {{ g.name }}<span v-if="g.items.length > 1" class="dom-layer-count">{{ t('gui.dom.nDomainsInLayer', { n1: g.items.length }) }}</span></div>
              <div class="dom-flow-row">
                <button v-for="d in g.items" :key="d.id" class="dom-node" :class="{ active: lastKey === d.key }" :style="{ '--dh': d.hue }" :title="t('gui.dom.nodeTip', { n1: d.name, n2: cardLabel(d) })" @click="enter(d)">
                  <span class="dom-node-name">{{ d.name }}</span>
                  <span class="dom-node-sub">{{ cardLabel(d) }}</span>
                </button>
              </div>
            </div>
          </template>
          <div v-if="layerGraphSvg" class="dom-arch-graph">
            <div class="dom-arch-graph-title">{{ t('gui.dom.depGraphTitle') }}</div>
            <div class="dep-graph" v-html="layerGraphSvg"></div>
            <div class="dep-hint muted">{{ t('gui.dom.depHint') }}</div>
          </div>
          <!-- 图例（老 arch-legend 形态：层间依赖示意 + 层类别色块） -->
          <div class="dom-arch-legend">
            <span class="la-item"><i class="la-dep" aria-hidden="true"></i>{{ t('gui.dom.layerDepLegend') }}</span>
            <span v-for="g in layerGroups" :key="g.name" class="la-item"><i class="la-dot" :style="{ background: `hsl(${g.hue} 55% 45%)` }"></i>{{ g.name }}</span>
          </div>
        </div>
      </template>

      <!-- L2 公共头：面包屑 + 返回 + 切域条 -->
      <template v-else>
        <div class="detail-head">
          <nav class="dom-crumb" :aria-label="t('gui.dom.crumbLabel')">
            <a href="#" @click.prevent="back">{{ t('gui.dom.overview') }}</a><span class="sep">›</span><span class="cur">{{ cur.name }}</span>
          </nav>
          <span style="flex:1"></span>
          <button class="ghost" @click="back">{{ t('gui.dom.backToOverview') }}</button>
        </div>
        <div class="dom-switch">
          <button v-for="d in domainList" :key="d.key" class="dom-switch-btn" :class="{ on: d.key === selKey }" :style="{ '--dh': d.hue }" :title="t('gui.dom.switchTo', { n1: d.name })" @click="enter(d)">{{ d.name }}</button>
        </div>
      </template>

      <!-- L2 域详情（老 enterDomain 三面板）：A 对象清单（有 domainDetails 才有）→ B 鱼骨 → C 聚合根实体卡 -->
      <section v-if="cur" class="ctx-region" :style="{ '--dh': cur.hue }">
        <header class="ctx-head">
          <span class="ctx-name">{{ cur.name }}</span>
          <span class="ctx-layer">{{ cur.layer }}</span>
        </header>
        <p v-if="cur.detail && cur.detail.description" class="ctx-duty">{{ cur.detail.description }}</p>

        <!-- 面板A：领域对象清单（老 l2-detail；三色对象图 = 老 renderDomainDetail 对齐） -->
        <div v-if="cur.detail && cur.detail.objects && cur.detail.objects.length" id="l2-detail" class="l2-panel">
          <h4 class="l2-panel-title">{{ t('gui.dom.objectsTitle') }}</h4>
          <p class="l2-panel-sub">{{ detailSub }}</p>
          <div v-if="objSvg" class="dep-graph obj-graph" v-html="objSvg"></div>
          <div v-else-if="objBusy" class="dom-mapping muted">{{ t('gui.dom.objGraphRendering') }}</div>
          <div v-if="objSvg" class="obj-legend">
            <span><i style="background:#2563eb"></i>{{ t('gui.dom.aggregate') }}</span>
            <span><i style="background:#16a34a"></i>{{ t('gui.dom.entity') }}</span>
            <span><i style="background:#7c3aed"></i>{{ t('gui.dom.child') }}</span>
          </div>
          <div v-if="objNote" class="dom-mapping muted">{{ objNote }}</div>
        </div>

        <!-- 面板B：流程与模块引用（老 l2-fishbone；fb-grid 列式布局，主脊柱等高对齐由 alignStages 完成） -->
        <div v-if="fishbone" id="l2-fishbone" class="l2-panel">
          <h4 class="l2-panel-title">{{ t('gui.dom.fishboneTitle') }}</h4>
          <p class="l2-panel-sub">{{ t('gui.dom.fishboneSub') }}</p>
          <div class="fishbone-container">
            <div class="fb-grid">
              <template v-for="(s, i) in fishbone.spine" :key="i">
                <div class="fb-col">
                  <div v-if="upperAt(i).length" class="fb-section-label">{{ t('gui.dom.subprocess') }}</div>
                  <div class="fb-col-inner">
                    <div class="fb-col-above">
                      <div v-if="upperAt(i).length" class="fb-upper-stack">
                        <div v-for="u in upperAt(i)" :key="u.code" class="fb-mod fb-mod-sub" :title="`${u.name}${u.desc ? '——' + u.desc : ''}（${u.code}）`">
                          <span class="fb-code">{{ u.code }}</span>{{ u.name }}
                          <div v-if="u.desc" class="fb-desc">{{ u.desc }}</div>
                        </div>
                      </div>
                      <div class="fb-col-spacer"></div>
                    </div>
                    <div class="fb-stage" role="button" tabindex="0" :title="entIndexOf(s.name) >= 0 ? t('gui.dom.locateEnt', { n1: s.name }) : s.name" @click="scrollToEnt(entIndexOf(s.name))" @keydown.enter="scrollToEnt(entIndexOf(s.name))">
                      <div class="fb-stage-code">{{ s.code }}</div>
                      <div class="fb-stage-name">{{ s.name }}</div>
                      <div v-if="s.desc" class="fb-stage-desc">{{ s.desc }}</div>
                    </div>
                    <div class="fb-col-below">
                      <div class="fb-col-spacer"></div>
                      <div v-if="lowerAt(i).length" class="fb-lower-stack">
                        <div v-for="l in lowerAt(i)" :key="l.code" class="fb-mod" :class="ribCls(l)" :title="`${l.name}${l.desc ? '——' + l.desc : ''}（${l.code}）`">
                          <span class="fb-code">{{ l.code }}</span>{{ l.name }}
                          <div v-if="l.desc" class="fb-desc">{{ l.desc }}</div>
                        </div>
                      </div>
                    </div>
                  </div>
                  <div v-if="lowerAt(i).length" class="fb-section-label">{{ t('gui.dom.support') }}</div>
                </div>
                <div v-if="i < fishbone.spine.length - 1" class="fb-col-arrow" aria-hidden="true"><div class="fb-col-arrow-body"></div><div class="fb-col-arrow-head"></div></div>
              </template>
            </div>
            <div class="fb-legend">
              <span><i style="background:#f59e0b"></i>{{ t('gui.dom.subprocess') }}</span>
              <span><i style="background:#7c3aed"></i>{{ t('gui.dom.support') }}</span>
              <span><i style="background:#d97706"></i>{{ t('gui.dom.relation') }}</span>
              <span><i style="background:#0d9488"></i>{{ t('gui.dom.baseData') }}</span>
            </div>
          </div>
        </div>

        <!-- 聚合根实体卡（就地展开关系/下属对象；id 供面板B 主干节点定位） -->
        <div v-if="entCards.length" id="l2-ents">
          <div class="pipe-sec-title">{{ t('gui.dom.aggregateCount', { n1: entCards.length }) }}</div>
          <div class="ent-grid">
            <article v-for="(a, i) in entCards" :id="`l2-ent-${i}`" :key="a.name" class="ent-card" :class="{ expandable: hasDetail(a, cur), open: entOpen === a.name }" @click="toggleEnt(a, cur)">
              <h5 class="ent-name">{{ a.name }}</h5>
              <div v-if="a.table" class="ent-tables"><span class="tbl-chip" :title="a.table">{{ a.table }}</span></div>
              <div v-if="entOpen === a.name && hasDetail(a, cur)" class="ent-detail">
                <p v-if="a.relation" class="ent-line"><span class="ent-label">{{ t('gui.dom.relLabel') }}</span>{{ a.relation }}</p>
                <p v-for="o in childObjects(a, cur)" :key="o.name" class="ent-line"><span class="ent-label">{{ t('gui.dom.childrenLabel') }}</span>{{ o.name }}<span class="muted">（{{ o.type === 'child' ? t('gui.dom.child') : o.type === 'aggregate' ? t('gui.dom.aggregate') : t('gui.dom.entity') }}）</span><template v-if="o.relation"> — {{ o.relation }}</template></p>
                <p v-if="a.condition" class="ent-line"><span class="ent-label">{{ t('gui.dom.condLabel') }}</span>{{ a.condition }}</p>
              </div>
            </article>
          </div>
        </div>

        <div v-if="cur.related" class="ctx-rel">
          <span class="ctx-rel-label">{{ t('gui.dom.relation') }}</span>
          <span v-for="r in relatedList(cur.related)" :key="r" class="chip plain">{{ r }}</span>
        </div>
      </section>

      <!-- 面板C：右侧悬浮锚点导航（老 l2-anchor 复刻；面板A 缺席时鱼骨为默认锚点） -->
      <div v-if="cur" class="l2-anchor">
        <div class="l2-anchor-header">{{ t('gui.dom.pageNav') }}</div>
        <div v-if="cur.detail && cur.detail.objects && cur.detail.objects.length" class="l2-anchor-item" :class="{ active: anchor === 'l2-detail' }" @click="anchorTo('l2-detail')">{{ t('gui.dom.objectsTitle') }}</div>
        <div v-if="fishbone" class="l2-anchor-item" :class="{ active: anchor === 'l2-fishbone' }" @click="anchorTo('l2-fishbone')">{{ t('gui.dom.fishboneTitle') }}</div>
        <div v-if="entCards.length" class="l2-anchor-item" :class="{ active: anchor === 'l2-ents' }" @click="anchorTo('l2-ents')">{{ t('gui.dom.entsTitle') }}</div>
      </div>
    </template>
  </div>
</template>
