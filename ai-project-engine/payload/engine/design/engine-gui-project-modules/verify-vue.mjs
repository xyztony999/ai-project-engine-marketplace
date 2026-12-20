#!/usr/bin/env node
// verify-vue.mjs — engine-gui-project-modules D-PM-10 的 Vue 真渲染走查。
// 只用 Node 内建模块 + 系统自带的无头 Edge；自己起隔离临时实例（--port 0）+ 夹具项目，
// 逐条跑 WV-00…WV-38，打印 [ok]/[FAIL] 行，全过 exit 0、任一失败 exit 1。
// 期望值：UI 文案取自 Vue 双语字典；数据期望由夹具 INDEX 按 D-PM-2 / D-PM-6 独立自算
// （脚本内的小解析器 + 模块三路规则，不信任被测服务端算出的 status/counted/done）。
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { fileURLToPath } from 'node:url';
import { spawn, execFileSync } from 'node:child_process';
import { createRequire } from 'node:module';
import { isDeepStrictEqual } from 'node:util';
import zhCN from '../../gui/src/lang/zh-CN.mjs';
import en from '../../gui/src/lang/en.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = path.resolve(HERE, '..', '..', '..');
const SHOTS_DIR = path.join(HERE, 'verify-shots');
const DIST_INDEX = path.join(REPO_ROOT, 'engine', 'gui', 'www-dist', 'index.html');
const EDGE_EXE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const FORBIDDEN_PORT = 47730;
const require = createRequire(import.meta.url);
const zhCli = require(path.join(REPO_ROOT, 'engine', 'cli', 'lib', 'lang', 'zh-CN.js'));
const enCli = require(path.join(REPO_ROOT, 'engine', 'cli', 'lib', 'lang', 'en.js'));

const DICT = { 'zh-CN': zhCN, en };
const DEFAULT_WAIT_MS = Number(process.env.VERIFY_WAIT_MS) > 0 ? Number(process.env.VERIFY_WAIT_MS) : 10000;
const STAGE_TITLES = {
  'zh-CN': {
    design: zhCli['srv.pipeline.stageDesign'],
    gate1: 'Gate 1',
    backend: zhCli['srv.pipeline.stageBackend'],
    frontend: zhCli['srv.pipeline.stageFrontend'],
    gate2: 'Gate 2',
  },
  en: {
    design: enCli['srv.pipeline.stageDesign'],
    gate1: 'Gate 1',
    backend: enCli['srv.pipeline.stageBackend'],
    frontend: enCli['srv.pipeline.stageFrontend'],
    gate2: 'Gate 2',
  },
};

// ---- 夹具（与 00-decisions.md D-PM-10 的代码块逐字一致；项目名/模块名全是中性示例）----
const FPM6_TEXT = `---
# smoke-pm 工作区索引（schema 见 engine/01-pipeline-definition.md §2.5；由孵化向导初始化，
# 流水线阶段状态随 /design、/feature、/validate 推进更新）
pipeline: []
reference:
  - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }
  - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }
  - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }
modules:
  - name: auth
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
      backend:      { status: complete }
      frontend:     { status: complete }
    gates:
      gate1: { status: pass }
      gate2: { status: pass }
  - name: order-entry
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
      backend:      { status: in_progress }
      frontend:     { status: todo }
    gates:
      gate1: { status: pass }
      gate2: { status: pending }
  - name: reports
    domain: supporting
    stages:
      requirement:  { status: complete }
      api:          { status: partial }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
  - name: settings
    domain: supporting
    stages:
      requirement:  { status: todo }
      api:          { status: todo }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
  - name: import-slice
    domain: generic
    stages:
      requirement:  { status: complete }
    gates:
      gate1: { status: n/a }
      gate2: { status: n/a }
  - name: read-model
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
    gates:
      gate1: { status: warn }
      gate2: { status: pass }
---
`;

function appendModules(base, snippet) {
  const idx = base.lastIndexOf('\n---\n');
  if (idx === -1) throw new Error('fixture base has no closing fence');
  const snip = snippet.endsWith('\n') ? snippet : `${snippet}\n`;
  return base.slice(0, idx + 1) + snip + base.slice(idx + 1);
}

const FPM8_SNIPPET = `  - name: audit-notes
    domain: generic
    stages:
      validation:   { status: complete }
    gates:
      gate1: { status: n/a }
      gate2: { status: n/a }
  - stages:
      backend:      { status: todo }
    gates: {}
`;

const FPM12_MODS = ['mod-07', 'mod-08', 'mod-09', 'mod-10', 'mod-11', 'mod-12'].map((name) => `  - name: ${name}
    domain: core
    stages:
      requirement:  { status: todo }
      api:          { status: todo }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
`).join('');

const FPM6D_TEXT = FPM6_TEXT
  .replace(/status: (todo|in_progress|partial)/g, 'status: complete')
  .replace(/status: (pending|warn)/g, 'status: pass');
const FPM8_TEXT = appendModules(FPM6_TEXT, FPM8_SNIPPET);
const FPM12_TEXT = appendModules(FPM6_TEXT, FPM12_MODS);
const FPM12B_TEXT = FPM12_TEXT.replace(
  '  - name: mod-07\n    domain: core\n    stages:\n      requirement:  { status: todo }\n      api:          { status: todo }\n      interaction:  { status: todo }\n      backend:      { status: todo }\n',
  '  - name: mod-07\n    domain: core\n    stages:\n      requirement:  { status: todo }\n      api:          { status: todo }\n      interaction:  { status: todo }\n      backend:      { status: in_progress }\n',
);
if (FPM12B_TEXT === FPM12_TEXT) throw new Error('F-PM12b transform failed');
const EMPTY_INDEX = '---\nmodules: []\n---\n';
const BAD_YAML_INDEX = '---\nmodules: [未闭合\n---\n';
const NO_INDEX_TEXT = 'workspace index body\n';

let FIX = { FPM1: '', FPM6: FPM6_TEXT, FPM6D: FPM6D_TEXT, FPM8: FPM8_TEXT, FPM12: FPM12_TEXT, FPM12b: FPM12B_TEXT };

// ---- 独立 oracle：夹具 YAML 子集解析 + D-PM-2 三路规则（不调被测后端）----
const NA_FAMILY = ['n/a', 'na', 'not_applicable', 'not-applicable', 'skip', 'skipped'];
const COMPLETE_FAMILY = ['complete', 'pass', 'passed', 'done'];
const INPROGRESS_FAMILY = ['partial', 'in_progress', 'designing', 'building', 'warn'];
const STAGE_DEFS = [
  { id: 'design', keys: ['requirement', 'api', 'interaction'] },
  { id: 'gate1', gateKey: 'gate1' },
  { id: 'backend', keys: ['backend'] },
  { id: 'frontend', keys: ['frontend'] },
  { id: 'gate2', gateKey: 'gate2' },
];

function normStatus(v) {
  const s = String(v ?? '').toLowerCase();
  if (NA_FAMILY.includes(s)) return null;
  if (COMPLETE_FAMILY.includes(s)) return 'complete';
  if (INPROGRESS_FAMILY.includes(s)) return 'in_progress';
  return 'pending';
}
function threeWay(parts) {
  if (parts.every((p) => p === 'complete')) return 'complete';
  if (parts.every((p) => p === 'pending')) return 'pending';
  return 'in_progress';
}
function unquote(s) {
  const v = String(s ?? '').trim();
  if ((v.startsWith('"') && v.endsWith('"')) || (v.startsWith("'") && v.endsWith("'"))) return v.slice(1, -1);
  return v;
}
function parseStatusVal(val) {
  const m = String(val).match(/\bstatus:\s*([^,}\s]+)/);
  return m ? m[1] : undefined;
}
function parseFixtureModules(text) {
  const lines = String(text).replace(/\r\n/g, '\n').split('\n');
  let start = lines.findIndex((l) => l.trim() === '---');
  let end = -1;
  for (let i = start + 1; i < lines.length; i++) if (lines[i].trim() === '---') { end = i; break; }
  const body = lines.slice(start + 1, end === -1 ? lines.length : end);
  const modules = [];
  let inModules = false;
  let cur = null;
  let section = null;
  for (const raw of body) {
    if (!raw.trim() || raw.trim().startsWith('#')) continue;
    if (/^\S/.test(raw)) {
      if (raw.trim() === 'modules:') { inModules = true; cur = null; section = null; }
      else if (inModules) { inModules = false; cur = null; section = null; }
      continue;
    }
    if (!inModules) continue;
    const line = raw.replace(/\s+$/, '');
    const mNew = line.match(/^  - (.*)$/);
    if (mNew) {
      cur = { name: null, domain: null, stages: {}, gates: {} };
      modules.push(cur);
      section = null;
      const rest = mNew[1].trim();
      const mName = rest.match(/^name:\s*(.*)$/);
      if (mName) { const v = unquote(mName[1]); cur.name = v === '' ? null : v; }
      else if (/^stages:\s*$/.test(rest)) section = 'stages';
      else if (/^gates:\s*$/.test(rest)) section = 'gates';
      continue;
    }
    if (!cur) continue;
    const m4 = line.match(/^    (\w+):\s*(.*)$/);
    if (m4) {
      const key = m4[1];
      const val = m4[2].trim();
      if (key === 'name') { const v = unquote(val); cur.name = v === '' ? null : v; }
      else if (key === 'domain') { const v = unquote(val); cur.domain = v === '' ? null : v; }
      else if (key === 'stages') { section = 'stages'; }
      else if (key === 'gates') { section = 'gates'; }
      continue;
    }
    const m6 = line.match(/^      (\w+):\s*(.*)$/);
    if (m6 && (section === 'stages' || section === 'gates')) {
      const st = parseStatusVal(m6[2]);
      if (st !== undefined) cur[section][m6[1]] = st;
    }
  }
  return modules;
}
function deriveModules(mods) {
  return mods.map((mod) => {
    const stages = STAGE_DEFS.map((seg) => {
      const parts = [];
      if (seg.gateKey) {
        if (seg.gateKey in mod.gates) {
          const n = normStatus(mod.gates[seg.gateKey]);
          if (n !== null) parts.push(n);
        }
      } else {
        for (const k of seg.keys) {
          if (!(k in mod.stages)) continue;
          const n = normStatus(mod.stages[k]);
          if (n !== null) parts.push(n);
        }
      }
      return { id: seg.id, status: parts.length ? threeWay(parts) : null };
    });
    const counted = stages.filter((s) => s.status !== null).map((s) => s.status);
    return {
      name: mod.name,
      domain: mod.domain,
      status: counted.length ? threeWay(counted) : 'pending',
      counted: counted.length,
      done: counted.filter((x) => x === 'complete').length,
      stages,
    };
  });
}

function tIn(lang, key, params) {
  const raw = DICT[lang][key];
  if (typeof raw !== 'string') throw new Error(`missing dict key ${key} (${lang})`);
  if (!params) return raw;
  return raw.replace(/\{(\w+)\}/g, (m, k) => (params[k] === undefined || params[k] === null ? m : String(params[k])));
}

function makeModel(fixtureKey, lang = 'zh-CN') {
  const derived = deriveModules(parseFixtureModules(FIX[fixtureKey]));
  const dict = DICT[lang];
  const titles = STAGE_TITLES[lang];
  const rank = { in_progress: 0, pending: 1, complete: 2 };
  const modules = derived.map((m, index) => ({ ...m, index }))
    .sort((a, b) => (rank[a.status] ?? 3) - (rank[b.status] ?? 3) || a.index - b.index);
  const counts = {
    total: modules.length,
    complete: modules.filter((m) => m.status === 'complete').length,
    inProgress: modules.filter((m) => m.status === 'in_progress').length,
    pending: modules.filter((m) => m.status === 'pending').length,
  };
  const statusLabel = (s) => (s === 'complete' ? dict['gui.modules.statusComplete'] : s === 'in_progress' ? dict['gui.modules.statusInProgress'] : dict['gui.modules.statusPending']);
  const chipMod = (s) => (s === 'complete' ? 'ok' : s === 'in_progress' ? 'info' : '');
  const cellMod = (s) => (s === 'complete' ? 'complete' : s === 'in_progress' ? 'in_progress' : s === null ? 'na' : 'pending');
  const notCounted = dict['gui.modules.stageNotCounted'];
  const statusOrNot = (st) => (st.status === null ? notCounted : statusLabel(st.status));
  const cellTitle = (st) => `${titles[st.id]} · ${statusOrNot(st)}`;
  const model = {
    lang, dict, titles, modules, counts,
    title: dict['gui.modules.title'],
    layoutLabel: dict['gui.modules.layoutLabel'],
    layouts: [dict['gui.modules.layoutCards'], dict['gui.modules.layoutList'], dict['gui.modules.layoutBoard']],
    summaryText: tIn(lang, 'gui.modules.summary', { n1: counts.total, n2: counts.complete, n3: counts.inProgress, n4: counts.pending }),
    moreText: tIn(lang, 'gui.modules.showAll', { n1: counts.total }),
    statusLabel, chipMod, cellMod, notCounted,
    cellTitle,
    trackName: (m) => m.stages.map(cellTitle).join(' · '),
    detailLine: (m) => m.stages.map((st) => `${titles[st.id]} ${statusOrNot(st)}`).join(' · '),
    segCountText: (m) => tIn(lang, 'gui.modules.segCount', { n1: m.done, n2: m.counted }),
    skippedCount: (m) => m.stages.filter((s) => s.status === null).length,
    segSkippedText: (m) => tIn(lang, 'gui.modules.segSkipped', { n1: model.skippedCount(m) }),
    displayName: (m) => m.name || dict['gui.modules.unnamed'],
    colEmptyText: (st) => (st === 'in_progress' ? dict['gui.modules.colEmptyInProgress'] : st === 'pending' ? dict['gui.modules.colEmptyPending'] : dict['gui.modules.colEmptyComplete']),
    colFoldedText: (n) => tIn(lang, 'gui.modules.colFolded', { n1: n }),
  };
  model.visible = (showAll) => (showAll ? model.modules : model.modules.slice(0, 10));
  model.cardView = (m) => ({
    name: model.displayName(m),
    nameTitle: m.name || null,
    domain: m.domain || null,
    chipClass: ['chip', chipMod(m.status)].filter(Boolean).join(' '),
    chipText: statusLabel(m.status),
    segs: [
      ...(m.counted ? [model.segCountText(m)] : []),
      ...(model.skippedCount(m) ? [model.segSkippedText(m)] : []),
    ],
    track: {
      role: 'img',
      ariaLabel: model.trackName(m),
      cells: m.stages.map((st) => ({
        className: `mod-seg-cell ${cellMod(st.status)}`,
        title: cellTitle(st),
        ariaHidden: 'true',
      })),
    },
  });
  model.rowHeadView = (m) => ({
    name: model.displayName(m),
    nameTitle: m.name || null,
    domain: m.domain || null,
    segs: m.counted ? [model.segCountText(m)] : [],
    chipClass: ['chip', chipMod(m.status)].filter(Boolean).join(' '),
    chipText: statusLabel(m.status),
  });
  model.boardView = (showAll) => {
    const vis = model.visible(showAll);
    return ['in_progress', 'pending', 'complete'].map((status) => {
      const all = model.modules.filter((m) => m.status === status);
      const items = vis.filter((m) => m.status === status);
      const total = all.length;
      let emptyText = null;
      let foldedText = null;
      if (items.length === 0) {
        if (total > 0) foldedText = model.colFoldedText(total);
        else emptyText = model.colEmptyText(status);
      }
      return {
        status,
        title: statusLabel(status),
        count: String(total),
        emptyText,
        foldedText,
        tiles: items.map((m) => ({
          name: model.displayName(m),
          nameTitle: m.name || null,
          domain: null,
          segs: m.counted ? [model.segCountText(m)] : [],
          dots: m.counted ? {
            role: 'img',
            ariaLabel: model.trackName(m),
            dots: m.stages.filter((st) => st.status !== null).map((st) => ({
              className: `mod-dot ${cellMod(st.status)}`,
              ariaHidden: 'true',
            })),
          } : null,
        })),
      };
    });
  };
  return model;
}

// ---- 输出 / 看门狗 ----
let failCount = 0;
let okCount = 0;
const failedRows = new Set();
let watchdogTimer = null;
function bumpWatchdog() {
  if (watchdogTimer) clearTimeout(watchdogTimer);
  watchdogTimer = setTimeout(async () => {
    console.error('[FAIL] WATCHDOG 120 秒无输出，按 PID 收尾后退出');
    await cleanup();
    process.exit(1);
  }, 120000);
  if (watchdogTimer.unref) watchdogTimer.unref();
}
function fmtVal(v) {
  let s;
  try { s = JSON.stringify(v); } catch { s = String(v); }
  if (s === undefined) s = String(v);
  return s.length > 500 ? `${s.slice(0, 500)}…` : s;
}
function ok(row, desc) {
  okCount++;
  console.log(`[ok] ${row} ${desc}`);
  bumpWatchdog();
}
function fail(row, desc, actual, expected) {
  failCount++;
  failedRows.add(row);
  console.log(`[FAIL] ${row} ${desc} — 实际值：${fmtVal(actual)} / 期望值：${fmtVal(expected)}`);
  bumpWatchdog();
}
function check(row, desc, actual, expected) {
  if (isDeepStrictEqual(actual, expected)) { ok(row, desc); return true; }
  fail(row, desc, actual, expected);
  return false;
}
function checkTrue(row, desc, actual) { return check(row, desc, actual, true); }
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
function bumpWatchdogSoon() { bumpWatchdog(); }

// ---- 进程 / 临时目录 ----
const tmpRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-pm-verify-'));
const homeDir = path.join(tmpRoot, 'home');
const fixturesDir = path.join(tmpRoot, 'fixtures');
const edgeProfileDir = path.join(tmpRoot, 'edge-profile');
fs.mkdirSync(path.join(homeDir, '.ai-project-engine'), { recursive: true });
fs.mkdirSync(fixturesDir, { recursive: true });
fs.mkdirSync(edgeProfileDir, { recursive: true });
fs.writeFileSync(path.join(homeDir, '.ai-project-engine', 'settings.json'), JSON.stringify({ onboarded: true, lang: 'zh-CN' }, null, 2) + '\n');

let serverChild = null;
let edgeChild = null;
let cdp = null;
let cleanedUp = false;
let serverLog = '';
let baseUrl = '';
let port = null;
let projectId = null;
let projectRoot = null;
let indexPath = '';

function childExited(child) {
  return !child || child.exitCode !== null || child.signalCode !== null;
}
function waitChildExit(child, ms) {
  return new Promise((resolve) => {
    if (childExited(child)) return resolve();
    let done = false;
    const finish = () => { if (done) return; done = true; clearTimeout(timer); child.off('exit', onEvt); child.off('close', onEvt); resolve(); };
    const onEvt = () => { if (childExited(child)) finish(); };
    const timer = setTimeout(finish, ms);
    child.on('exit', onEvt);
    child.on('close', onEvt);
  });
}
function netstatListeningPortByPid(pid) {
  try {
    const out = execFileSync('netstat', ['-ano', '-p', 'TCP'], { encoding: 'utf8' });
    for (const line of out.split(/\r?\n/)) {
      const cols = line.trim().split(/\s+/);
      if (cols.length < 5 || cols[0] !== 'TCP') continue;
      if (cols[3] !== 'LISTENING') continue;
      if (cols[4] !== String(pid)) continue;
      const idx = cols[1].lastIndexOf(':');
      if (idx >= 0) return Number(cols[1].slice(idx + 1));
    }
  } catch { /* ignore */ }
  return null;
}
async function cleanup() {
  if (cleanedUp) return;
  cleanedUp = true;
  if (watchdogTimer) clearTimeout(watchdogTimer);
  try {
    if (cdp && cdp.isOpen()) await cdp.send('Browser.close', {}, 3000);
  } catch { /* ignore */ }
  if (edgeChild && !childExited(edgeChild)) {
    await waitChildExit(edgeChild, 5000);
    if (!childExited(edgeChild)) {
      try { edgeChild.kill(); } catch { /* ignore */ }
      await waitChildExit(edgeChild, 3000);
    }
  }
  if (serverChild && !childExited(serverChild)) {
    try { serverChild.kill(); } catch { /* ignore */ }
    await waitChildExit(serverChild, 3000);
    if (!childExited(serverChild)) {
      try { serverChild.kill('SIGKILL'); } catch { /* ignore */ }
      await waitChildExit(serverChild, 2000);
    }
  }
  if (cdp) { try { cdp.close(); } catch { /* ignore */ } }
  for (let i = 0; i < 10; i++) {
    try { fs.rmSync(tmpRoot, { recursive: true, force: true }); break; } catch { await sleep(300); }
  }
}
process.on('uncaughtException', async (e) => {
  fail('SYSTEM', '未捕获异常', e && e.stack ? e.stack : String(e), '无异常');
  await cleanup();
  process.exit(1);
});
process.on('unhandledRejection', async (e) => {
  fail('SYSTEM', '未处理 Promise 拒绝', e && e.stack ? e.stack : String(e), '无异常');
  await cleanup();
  process.exit(1);
});

// ---- HTTP ----
async function httpJson(method, pathname, body) {
  const opts = { method, headers: {} };
  if (body !== undefined) {
    opts.headers['Content-Type'] = 'application/json';
    opts.body = JSON.stringify(body);
  }
  const res = await fetch(baseUrl + pathname, opts);
  let data = null;
  try { data = await res.json(); } catch { data = null; }
  return { status: res.status, data };
}

// ---- CDP ----
class Cdp {
  constructor(url) {
    this.url = url;
    this.seq = 0;
    this.pending = new Map();
    this.handlers = [];
    this.ws = null;
  }
  isOpen() { return this.ws && this.ws.readyState === 1; }
  connect() {
    return new Promise((resolve, reject) => {
      const ws = new WebSocket(this.url);
      this.ws = ws;
      let opened = false;
      const timer = setTimeout(() => { if (!opened) reject(new Error('WebSocket 连接超时')); }, 15000);
      ws.addEventListener('open', () => { opened = true; clearTimeout(timer); resolve(); });
      ws.addEventListener('error', (ev) => {
        if (!opened) { clearTimeout(timer); reject(new Error(`WebSocket 连接失败: ${ev && ev.message ? ev.message : 'error'}`)); }
      });
      ws.addEventListener('close', () => {
        for (const [id, p] of this.pending) { clearTimeout(p.timer); p.reject(new Error(`CDP closed (${p.method})`)); this.pending.delete(id); }
      });
      ws.addEventListener('message', (ev) => {
        let msg;
        try { msg = JSON.parse(typeof ev.data === 'string' ? ev.data : Buffer.from(ev.data).toString('utf8')); } catch { return; }
        if (msg.id !== undefined) {
          const p = this.pending.get(msg.id);
          if (!p) return;
          this.pending.delete(msg.id);
          clearTimeout(p.timer);
          if (msg.error) p.reject(new Error(`${p.method}: ${msg.error.message || JSON.stringify(msg.error)}`));
          else p.resolve(msg.result || {});
          return;
        }
        if (msg.method) {
          for (const h of this.handlers) {
            Promise.resolve().then(() => h(msg.method, msg.params || {})).catch((err) => {
              fail('FETCH', 'CDP 事件处理异常', err && err.message ? err.message : String(err), '正常');
            });
          }
        }
      });
    });
  }
  send(method, params = {}, timeoutMs = 15000) {
    return new Promise((resolve, reject) => {
      if (!this.ws || this.ws.readyState !== 1) return reject(new Error(`CDP 未连接（${method}）`));
      const id = ++this.seq;
      const timer = setTimeout(() => { this.pending.delete(id); reject(new Error(`CDP 命令超时 15s：${method}`)); }, timeoutMs);
      this.pending.set(id, { resolve, reject, timer, method });
      try { this.ws.send(JSON.stringify({ id, method, params })); } catch (e) { clearTimeout(timer); this.pending.delete(id); reject(e); }
    });
  }
  on(fn) { this.handlers.push(fn); }
  close() { try { if (this.ws) this.ws.close(); } catch { /* ignore */ } }
}

// ---- 响应 / 请求改写 ----
let pipelineMode = 'off'; // off | hold | legacy | error503
let pipelineHoldMs = 5000;
let pipelineErrorText = 'verify-pipeline-error';
const heldRequests = new Map();
let pipelinePausedCount = 0;
let settingsPutFailText = null;

function releaseHeld() {
  for (const [requestId, timer] of heldRequests) {
    clearTimeout(timer);
    heldRequests.delete(requestId);
    try { cdp.send('Fetch.continueResponse', { requestId }).catch(() => {}); } catch { /* ignore */ }
  }
}
async function handleFetchPaused(params) {
  const requestId = params.requestId;
  const url = (params.request && params.request.url) || '';
  const method = (params.request && params.request.method) || 'GET';
  const isPipeline = /\/api\/projects\/[^/]+\/pipeline(?:\?|$)/.test(url);
  const isSettings = /\/api\/settings(?:\?|$)/.test(url);
  try {
    if (isPipeline) {
      if (params.responseStatusCode !== undefined) {
        pipelinePausedCount++;
        const mode = pipelineMode;
        if (mode === 'hold') {
          const timer = setTimeout(() => {
            heldRequests.delete(requestId);
            cdp.send('Fetch.continueResponse', { requestId }).catch(() => {});
          }, pipelineHoldMs);
          heldRequests.set(requestId, timer);
          return;
        }
        if (mode === 'error503') {
          const body = Buffer.from(JSON.stringify({ ok: false, error: pipelineErrorText }), 'utf8').toString('base64');
          await cdp.send('Fetch.fulfillRequest', {
            requestId,
            responseCode: 503,
            responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }],
            body,
          });
          return;
        }
        if (mode === 'legacy') {
          const rb = await cdp.send('Fetch.getResponseBody', { requestId });
          let text = rb.base64Encoded ? Buffer.from(rb.body, 'base64').toString('utf8') : rb.body;
          const j = JSON.parse(text);
          if (j && j.result) { delete j.result.modules; delete j.result.moduleSummary; }
          const body = Buffer.from(JSON.stringify(j), 'utf8').toString('base64');
          await cdp.send('Fetch.fulfillRequest', {
            requestId,
            responseCode: params.responseStatusCode || 200,
            responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }],
            body,
          });
          return;
        }
        await cdp.send('Fetch.continueResponse', { requestId });
        return;
      }
      await cdp.send('Fetch.continueRequest', { requestId });
      return;
    }
    if (isSettings) {
      if (params.responseStatusCode !== undefined) { await cdp.send('Fetch.continueResponse', { requestId }); return; }
      if (method === 'PUT' && settingsPutFailText) {
        const body = Buffer.from(JSON.stringify({ ok: false, error: settingsPutFailText }), 'utf8').toString('base64');
        await cdp.send('Fetch.fulfillRequest', {
          requestId,
          responseCode: 500,
          responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }],
          body,
        });
        return;
      }
      await cdp.send('Fetch.continueRequest', { requestId });
      return;
    }
    if (params.responseStatusCode !== undefined) await cdp.send('Fetch.continueResponse', { requestId });
    else await cdp.send('Fetch.continueRequest', { requestId });
  } catch (e) {
    fail('FETCH', `改写请求时异常（${method} ${url}）`, e.message, '正常放行');
    try {
      if (params.responseStatusCode !== undefined) await cdp.send('Fetch.continueResponse', { requestId });
      else await cdp.send('Fetch.continueRequest', { requestId });
    } catch { /* ignore */ }
  }
}

// ---- 页面执行与快照 ----
async function evalExpr(expr) {
  const res = await cdp.send('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true });
  if (res.exceptionDetails) {
    const d = res.exceptionDetails.exception && res.exceptionDetails.exception.description
      ? res.exceptionDetails.exception.description
      : (res.exceptionDetails.text || 'Runtime.evaluate exception');
    throw new Error(d);
  }
  return res.result ? res.result.value : undefined;
}
async function pageEval(fn, ...args) {
  return evalExpr(`(${fn.toString()})(${args.map((a) => JSON.stringify(a)).join(',')})`);
}
async function waitFor(fn, args = [], desc = 'condition', timeout = DEFAULT_WAIT_MS) {
  const start = Date.now();
  let last;
  while (Date.now() - start < timeout) {
    try {
      last = await pageEval(fn, ...args);
      if (last) return last;
    } catch (e) { last = `error: ${e.message}`; }
    await sleep(80);
  }
  throw new Error(`waitFor 超时（${desc}），最后值：${fmtVal(last)}`);
}

function pageModulesSnapshot() {
  const root = document.querySelector('#modules');
  if (!root) return { exists: false };
  const textOf = (el) => (el ? el.textContent.trim() : null);
  const sw = root.querySelector('.mod-switch');
  const buttons = sw ? [...sw.querySelectorAll('.mod-switch-btn')] : [];
  const cards = [...root.querySelectorAll('.mod-grid > .mod-card')].map((li) => {
    const chip = li.querySelector('.mod-card-top .chip');
    const track = li.querySelector('.mod-track');
    return {
      name: textOf(li.querySelector('.mod-name')),
      nameTitle: li.querySelector('.mod-name') ? li.querySelector('.mod-name').getAttribute('title') : null,
      domain: textOf(li.querySelector('.mod-domain')),
      chipClass: chip ? chip.className.trim() : null,
      chipText: textOf(chip),
      segs: [...li.querySelectorAll('.mod-seg')].map(textOf),
      track: track ? {
        role: track.getAttribute('role'),
        ariaLabel: track.getAttribute('aria-label'),
        cells: [...track.querySelectorAll('.mod-seg-cell')].map((c) => ({
          className: c.className.trim(),
          title: c.getAttribute('title'),
          ariaHidden: c.getAttribute('aria-hidden'),
        })),
      } : null,
    };
  });
  const rows = [...root.querySelectorAll('.mod-list > details.mod-row')].map((d) => {
    const sum = d.querySelector('summary.mod-row-head');
    const chip = d.querySelector('.mod-row-head .chip');
    const detail = d.querySelector('.mod-detail');
    return {
      open: d.open === true,
      openAttr: d.hasAttribute('open'),
      name: textOf(d.querySelector('.mod-name')),
      nameTitle: d.querySelector('.mod-name') ? d.querySelector('.mod-name').getAttribute('title') : null,
      domain: textOf(d.querySelector('.mod-domain')),
      segs: sum ? [...sum.querySelectorAll('.mod-seg')].map(textOf) : [],
      chipClass: chip ? chip.className.trim() : null,
      chipText: textOf(chip),
      detailText: detail ? textOf(detail) : null,
    };
  });
  const board = [...root.querySelectorAll('.mod-board > section.mod-col')].map((sec) => {
    const tiles = [...sec.querySelectorAll('.mod-tiles > .mod-tile')].map((li) => {
      const dots = li.querySelector('.mod-dots');
      return {
        name: textOf(li.querySelector('.mod-name')),
        nameTitle: li.querySelector('.mod-name') ? li.querySelector('.mod-name').getAttribute('title') : null,
        domain: textOf(li.querySelector('.mod-domain')),
        segs: [...li.querySelectorAll('.mod-seg')].map(textOf),
        dots: dots ? {
          role: dots.getAttribute('role'),
          ariaLabel: dots.getAttribute('aria-label'),
          dots: [...dots.querySelectorAll('.mod-dot')].map((x) => ({
            className: x.className.trim(),
            ariaHidden: x.getAttribute('aria-hidden'),
          })),
        } : null,
      };
    });
    const emptyEl = sec.querySelector('.mod-col-empty');
    const foldedEl = sec.querySelector('.mod-col-folded');
    return {
      status: sec.getAttribute('data-status'),
      title: textOf(sec.querySelector('.mod-col-title')),
      count: textOf(sec.querySelector('.mod-col-count')),
      emptyText: emptyEl ? textOf(emptyEl) : null,
      foldedText: foldedEl ? textOf(foldedEl) : null,
      tiles,
    };
  });
  return {
    exists: true,
    layout: root.getAttribute('data-layout'),
    title: textOf(root.querySelector('.mod-head h3')),
    summary: textOf(root.querySelector('.mod-summary')),
    hasGrid: !!root.querySelector('.mod-grid'),
    hasList: !!root.querySelector('.mod-list'),
    hasBoard: !!root.querySelector('.mod-board'),
    hasMore: !!root.querySelector('.mod-more'),
    moreText: textOf(root.querySelector('.mod-more')),
    emptyText: textOf(root.querySelector('.empty')),
    errText: textOf(root.querySelector('.err-msg')),
    switch: sw ? {
      role: sw.getAttribute('role'),
      ariaLabel: sw.getAttribute('aria-label'),
      buttons: buttons.map((b) => ({
        text: textOf(b),
        pressed: b.getAttribute('aria-pressed'),
        on: b.classList.contains('on'),
        opacity: getComputedStyle(b).opacity,
        disabled: b.disabled === true || b.hasAttribute('disabled'),
      })),
    } : null,
    cards,
    rows,
    board,
  };
}
const SNAP_EXPR = `(${pageModulesSnapshot.toString()})()`;
async function getSnap() { return evalExpr(SNAP_EXPR); }
async function waitSnap(pred, desc, timeout = DEFAULT_WAIT_MS) {
  const start = Date.now();
  let last = null;
  while (Date.now() - start < timeout) {
    try {
      last = await getSnap();
      if (pred(last)) return last;
    } catch (e) { last = { error: e.message }; }
    await sleep(80);
  }
  throw new Error(`waitSnap 超时（${desc}），最后快照：${fmtVal(last)}`);
}

async function clickSel(selector, idx = 0) {
  await pageEval((sel, i) => {
    const els = [...document.querySelectorAll(sel)];
    const el = els[i];
    if (!el) throw new Error(`找不到元素 ${sel}[${i}]（共 ${els.length} 个）`);
    el.click();
  }, selector, idx);
}

async function gotoList() {
  await pageEval(() => { location.hash = '#/'; });
  await waitFor(() => !!document.querySelector('#view-list'), [], '列表视图');
}
async function gotoDetail() {
  await pageEval((id) => { location.hash = `#/project/${id}`; }, projectId);
  await waitFor(() => !!document.querySelector('#view-detail') && !!document.querySelector('#modules .mod-head'), [], '详情视图与模块区');
}
async function backListThenDetail() {
  await gotoList();
  await gotoDetail();
}
async function waitSettingsLoaded() {
  await waitFor((unavail) => {
    const el = document.querySelector('#view-settings .settings-now code');
    return !!el && el.textContent.trim().length > 0 && el.textContent.trim() !== unavail;
  }, [zhCN['gui.settings.unavailableParen']], '设置页 load 完成');
}
async function gotoSettings() {
  await pageEval(() => { location.hash = '#/settings'; });
  await waitFor(() => !!document.querySelector('#view-settings .module-layout-pick'), [], '设置视图');
  await waitSettingsLoaded();
}
async function navigateUrl(url) {
  await pageEval(() => { window.__verifyOldNav = true; }).catch(() => {});
  await cdp.send('Page.navigate', { url });
  await waitFor((prefix) => !window.__verifyOldNav && document.readyState === 'complete' && location.href.startsWith(prefix), [baseUrl], `导航 ${url}`, 15000);
}
async function reloadPage() {
  await pageEval(() => { window.__verifyOldDoc = true; });
  await cdp.send('Page.reload');
  await waitFor(() => !window.__verifyOldDoc && document.readyState === 'complete', [], '整页重载', 15000);
}

async function shot(row, slug, desc, scrollSel = '#modules') {
  try {
    if (scrollSel) {
      await pageEval((sel) => { const el = document.querySelector(sel); if (el) el.scrollIntoView({ block: 'start' }); }, scrollSel);
      await sleep(80);
    }
    const r = await cdp.send('Page.captureScreenshot', { format: 'png' });
    fs.mkdirSync(SHOTS_DIR, { recursive: true });
    const file = `${row}-${slug}.png`;
    fs.writeFileSync(path.join(SHOTS_DIR, file), Buffer.from(r.data, 'base64'));
    ok(row, `截图 ${file}（${desc}）`);
  } catch (e) {
    fail(row, `截图 ${slug}（${desc}）`, e.message, '成功');
  }
}

function writeIndex(text) {
  fs.mkdirSync(path.dirname(indexPath), { recursive: true });
  fs.writeFileSync(indexPath, text, 'utf8');
}

async function getToasts() {
  return pageEval(() => [...document.querySelectorAll('.toast')].map((t) => ({
    cls: t.className.trim(),
    text: t.querySelector('.toast-text') ? t.querySelector('.toast-text').textContent.trim() : '',
  })));
}

async function scenario(row, fn) {
  try { await fn(); } catch (e) {
    fail(row, '执行异常', e && e.message ? e.message : String(e), '无异常');
  } finally {
    // 场景若在改写到一半抛错，这里复位改写状态，避免把故障泄漏给后面的场景
    pipelineMode = 'off';
    settingsPutFailText = null;
    releaseHeld();
  }
}

function settingsSnapshot() {
  const root = document.querySelector('#view-settings');
  if (!root) return null;
  const pick = root.querySelector('.module-layout-pick');
  if (!pick) return null;
  const group = pick.querySelector('.theme-pick');
  const cards = [...pick.querySelectorAll('.theme-card')].map((b) => ({
    text: b.textContent.trim(),
    on: b.classList.contains('on'),
    pressed: b.getAttribute('aria-pressed'),
  }));
  const sections = [...root.querySelectorAll(':scope > .detail-section')];
  const heads = sections.map((s) => (s.querySelector('h3') ? s.querySelector('h3').textContent.trim() : ''));
  return {
    h3: pick.querySelector('h3') ? pick.querySelector('h3').textContent.trim() : '',
    hint: pick.querySelector('p.muted') ? pick.querySelector('p.muted').textContent.trim() : '',
    groupRole: group ? group.getAttribute('role') : null,
    groupLabel: group ? group.getAttribute('aria-label') : null,
    cards,
    sectionIndex: sections.indexOf(pick),
    sectionHeads: heads,
  };
}

// ---- 主流程 ----
async function main() {
  bumpWatchdog();
  if (!fs.existsSync(DIST_INDEX)) {
    console.error('先 cd engine/gui && npm run build（engine/gui/www-dist/index.html 不存在）');
    process.exitCode = 1;
    return;
  }

  // 启动临时实例（--port 0，系统分配）
  serverChild = spawn(process.execPath, [path.join(REPO_ROOT, 'engine', 'gui', 'server.js'), '--port', '0'], {
    cwd: path.join(REPO_ROOT, 'engine', 'gui'),
    env: { ...process.env, USERPROFILE: homeDir, HOME: homeDir },
    stdio: ['ignore', 'pipe', 'pipe'],
  });
  serverChild.stdout.on('data', (d) => { serverLog += d.toString(); });
  serverChild.stderr.on('data', (d) => { serverLog += d.toString(); });
  const portDeadline = Date.now() + 15000;
  while (Date.now() < portDeadline) {
    if (childExited(serverChild)) throw new Error(`临时实例提前退出：${serverLog.slice(-500)}`);
    port = netstatListeningPortByPid(serverChild.pid);
    if (port) break;
    await sleep(150);
  }
  if (!port) throw new Error(`15 秒内没查到临时实例监听端口（PID ${serverChild.pid}）：${serverLog.slice(-500)}`);
  if (port === FORBIDDEN_PORT) throw new Error('临时实例端口撞上 47730，拒绝继续（不探活、不占用用户实例）');
  baseUrl = `http://127.0.0.1:${port}`;

  // WV-00 环境自检（不渲染页面）
  await scenario('WV-00', async () => {
    check('WV-00', 'engine/gui/www-dist/index.html 存在', fs.existsSync(DIST_INDEX), true);
    check('WV-00', '无头 Edge 可执行文件存在', fs.existsSync(EDGE_EXE), true);
    check('WV-00', '临时实例已启动且端口 ≠ 47730', port !== FORBIDDEN_PORT && port > 0, true);
    const st = await httpJson('GET', '/api/settings');
    const settings = (st.data && st.data.settings) || {};
    check('WV-00', 'GET /api/settings 外层 ok', st.data && st.data.ok, true);
    check('WV-00', 'settings.ok 为真', settings.ok, true);
    check('WV-00', 'settings.effectiveRoot = 本仓根', typeof settings.effectiveRoot === 'string' && settings.effectiveRoot.length > 0 && path.resolve(settings.effectiveRoot).toLowerCase() === path.resolve(REPO_ROOT).toLowerCase(), true);
    check('WV-00', 'settings.moduleLayout = cards（预写设置无此键）', settings.moduleLayout, 'cards');
    const wz = await httpJson('POST', '/api/projects/wizard', {
      name: 'smoke-pm', parentDir: fixturesDir, note: 'smoke-pm', stacks: ['node-nestjs-mongo'],
    });
    check('WV-00', '向导孵化 smoke-pm 成功', wz.data && wz.data.ok, true);
    if (!wz.data || !wz.data.ok) throw new Error(`wizard 失败：${JSON.stringify(wz.data)}`);
    projectId = wz.data.project.id;
    projectRoot = wz.data.project.root;
    const rootAbs = path.resolve(projectRoot).toLowerCase();
    const fixAbs = path.resolve(fixturesDir).toLowerCase();
    check('WV-00', 'project.root 落在隔离夹具目录内', rootAbs.startsWith(fixAbs + path.sep) || rootAbs === fixAbs, true);
    indexPath = path.join(projectRoot, 'profiles', 'smoke-pm', 'workspace', 'INDEX.md');
    FIX.FPM1 = fs.readFileSync(indexPath, 'utf8');
    const pl = await httpJson('GET', `/api/projects/${projectId}/pipeline`);
    const res = (pl.data && pl.data.result) || {};
    check('WV-00', 'F-PM1 pipeline modules 长度 1', Array.isArray(res.modules) ? res.modules.length : -1, 1);
    check('WV-00', 'F-PM1 moduleSummary = {1,0,0,1}', res.moduleSummary, { total: 1, complete: 0, inProgress: 0, pending: 1 });
  });

  // 启动无头 Edge + DevTools 协议
  const edgeArgs = [
    '--headless=new',
    `--user-data-dir=${edgeProfileDir}`,
    '--remote-debugging-port=0',
    '--window-size=1440,900',
    '--no-first-run',
    '--no-default-browser-check',
    '--disable-extensions',
    '--disable-sync',
    '--disable-component-update',
    '--disable-background-networking',
    'about:blank',
  ];
  edgeChild = spawn(EDGE_EXE, edgeArgs, { stdio: 'ignore' });
  const activePortFile = path.join(edgeProfileDir, 'DevToolsActivePort');
  const edgeDeadline = Date.now() + 15000;
  let debugPort = null;
  while (Date.now() < edgeDeadline) {
    if (fs.existsSync(activePortFile)) {
      const first = fs.readFileSync(activePortFile, 'utf8').split(/\r?\n/)[0].trim();
      if (first) { debugPort = Number(first); break; }
    }
    await sleep(150);
  }
  if (!debugPort) throw new Error('15 秒内没读到 Edge DevToolsActivePort');
  let target = null;
  const targetDeadline = Date.now() + 15000;
  while (Date.now() < targetDeadline) {
    try {
      const res = await fetch(`http://127.0.0.1:${debugPort}/json/list`);
      const list = await res.json();
      const pages = list.filter((t) => t.type === 'page');
      if (pages.length === 1) { target = pages[0]; break; }
    } catch { /* retry */ }
    await sleep(150);
  }
  if (!target || !target.webSocketDebuggerUrl) throw new Error('没找到唯一的 type=page 调试目标');
  cdp = new Cdp(target.webSocketDebuggerUrl);
  await cdp.connect();
  cdp.on((method, params) => { if (method === 'Fetch.requestPaused') return handleFetchPaused(params); return undefined; });
  await cdp.send('Page.enable');
  await cdp.send('Runtime.enable');
  await cdp.send('Fetch.enable', {
    patterns: [
      { urlPattern: '*/api/projects/*/pipeline', requestStage: 'Response' },
      { urlPattern: '*/api/settings', requestStage: 'Request' },
    ],
  });

  // WV-01 / WV-02：F-PM1
  await scenario('WV-01', async () => {
    await navigateUrl(`${baseUrl}/#/project/${projectId}`);
    await waitFor(() => !!document.querySelector('#view-detail') && !!document.querySelector('#modules .mod-head h3'), [], '详情页渲染');
    await waitSnap((s) => s.exists && s.cards.length === 1 && !!s.summary, 'F-PM1 卡片加载');
    const meta = await pageEval(() => {
      const root = document.querySelector('#modules');
      const prev = root ? root.previousElementSibling : null;
      const next = root ? root.nextElementSibling : null;
      const mini = [...document.querySelectorAll('.mini-nav a')].map((a) => a.textContent.trim());
      return {
        isSection: !!root && root.classList.contains('detail-section'),
        prevPipe: !!prev && prev.classList.contains('pipe-bar'),
        nextDomains: !!next && next.id === 'domains',
        mini,
        layout: root ? root.getAttribute('data-layout') : null,
      };
    });
    check('WV-01', '#modules 是 .detail-section', meta.isSection, true);
    check('WV-01', '前一个兄弟是 .pipe-bar', meta.prevPipe, true);
    check('WV-01', '后一个兄弟是 #domains', meta.nextDomains, true);
    check('WV-01', 'mini-nav 仍是 4 枚', meta.mini.length, 4);
    check('WV-01', 'mini-nav 不含功能模块', meta.mini.includes(zhCN['gui.modules.title']), false);
    check('WV-01', 'data-layout = cards', meta.layout, 'cards');
    const s = await getSnap();
    check('WV-01', '切换条 role=group 且 aria-label 正确', [s.switch && s.switch.role, s.switch && s.switch.ariaLabel], ['group', zhCN['gui.modules.layoutLabel']]);
    check('WV-01', '恰 3 个 .mod-switch-btn', s.switch ? s.switch.buttons.length : -1, 3);
    check('WV-01', '三钮文字依次 = 三句形态名', s.switch ? s.switch.buttons.map((b) => b.text) : [], [zhCN['gui.modules.layoutCards'], zhCN['gui.modules.layoutList'], zhCN['gui.modules.layoutBoard']]);
    check('WV-01', 'aria-pressed 只有第一枚 true', s.switch ? s.switch.buttons.map((b) => b.pressed) : [], ['true', 'false', 'false']);
    check('WV-01', '.on 只有第一枚', s.switch ? s.switch.buttons.map((b) => b.on) : [], [true, false, false]);
    check('WV-01', '三枚钮 opacity 计算值都是 1', s.switch ? s.switch.buttons.map((b) => b.opacity) : [], ['1', '1', '1']);
    await shot('WV-01', 'fpm1-cards', 'F-PM1 进度卡片');
  });

  await scenario('WV-02', async () => {
    const m = makeModel('FPM1', 'zh-CN');
    const s = await getSnap();
    check('WV-02', '标题 = gui.modules.title', s.title, m.title);
    check('WV-02', '汇总 = summary(1,0,0,1)', s.summary, m.summaryText);
    check('WV-02', '恰 1 张卡', s.cards.length, 1);
    const c = s.cards[0] || {};
    const mod = m.modules[0];
    check('WV-02', '卡名称 = smoke-pm', c.name, 'smoke-pm');
    check('WV-02', '域标注 = core', c.domain, 'core');
    check('WV-02', '芯片类 = chip（无修饰类）且文字 = 未开始', [c.chipClass, c.chipText], ['chip', m.statusLabel('pending')]);
    check('WV-02', '.mod-seg 恰 1 行 = segCount(0,5)', c.segs, [m.segCountText(mod)]);
    check('WV-02', '5 个格全是 .pending', c.track ? c.track.cells.map((x) => x.className) : [], mod.stages.map(() => 'mod-seg-cell pending'));
    check('WV-02', '.mod-more 不在', s.hasMore, false);
    check('WV-02', '.mod-list / .mod-board 不在', [s.hasList, s.hasBoard], [false, false]);
    const g = await pageEval(() => {
      const grid = document.querySelector('#modules .mod-grid');
      const card = grid.querySelector('.mod-card');
      if (!grid || !card) return null;
      const gr = grid.getBoundingClientRect();
      const cr = card.getBoundingClientRect();
      const gap = parseFloat(getComputedStyle(grid).columnGap) || 0;
      const cols = Math.max(1, Math.floor((gr.width + gap) / (280 + gap)));
      return { gridWidth: gr.width, gap, cols, cardWidth: cr.width };
    });
    if (!g) fail('WV-02', '量卡宽', null, '能取到网格与卡');
    else {
      const expectW = (g.gridWidth - (g.cols - 1) * g.gap) / g.cols;
      check('WV-02', `单卡宽 = 网格宽/${g.cols} 列（${expectW.toFixed(1)}px，不被拉满整行）`, Math.abs(g.cardWidth - expectW) <= 1 && g.cardWidth < g.gridWidth - 1, true);
    }
  });

  // WV-03..WV-09：F-PM6
  await scenario('WV-03', async () => {
    writeIndex(FPM6_TEXT);
    await backListThenDetail();
    const m = makeModel('FPM6', 'zh-CN');
    const s = await waitSnap((x) => x.exists && x.cards.length === 6 && !!x.summary, 'F-PM6 6 张卡');
    check('WV-03', '恰 6 张卡，名称次序 = 排序结果', s.cards.map((c) => c.name), m.modules.map((x) => m.displayName(x)));
    check('WV-03', '汇总 = (6,2,3,1)', s.summary, m.summaryText);
    await shot('WV-03', 'fpm6-cards', 'F-PM6 进度卡片');
  });

  await scenario('WV-04', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    const s = await getSnap();
    check('WV-04', '卡片数量 6', s.cards.length, 6);
    for (let i = 0; i < m.modules.length; i++) {
      const mod = m.modules[i];
      const c = s.cards[i] || {};
      const name = m.displayName(mod);
      check('WV-04', `${name}：芯片类与文字`, [c.chipClass, c.chipText], [['chip', m.chipMod(mod.status)].filter(Boolean).join(' '), m.statusLabel(mod.status)]);
      check('WV-04', `${name}：域文字`, c.domain, mod.domain || null);
      check('WV-04', `${name}：.mod-seg 行`, c.segs, [
        ...(mod.counted ? [m.segCountText(mod)] : []),
        ...(m.skippedCount(mod) ? [m.segSkippedText(mod)] : []),
      ]);
    }
  });

  await scenario('WV-05', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    const s = await getSnap();
    for (let i = 0; i < m.modules.length; i++) {
      const mod = m.modules[i];
      const c = s.cards[i] || {};
      const cells = c.track ? c.track.cells : [];
      check('WV-05', `${m.displayName(mod)}：5 格类名序列`, cells.map((x) => x.className), mod.stages.map((st) => `mod-seg-cell ${m.cellMod(st.status)}`));
    }
  });

  await scenario('WV-06', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    const s = await getSnap();
    for (let i = 0; i < m.modules.length; i++) {
      const mod = m.modules[i];
      const c = s.cards[i] || {};
      const tr = c.track || {};
      const name = m.displayName(mod);
      check('WV-06', `${name}：进度条 role=img 且 aria-label = trackName`, [tr.role, tr.ariaLabel], ['img', m.trackName(mod)]);
      check('WV-06', `${name}：格都 aria-hidden`, (tr.cells || []).map((x) => x.ariaHidden), ['true', 'true', 'true', 'true', 'true']);
    }
  });

  await scenario('WV-07', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    const s = await getSnap();
    for (let i = 0; i < m.modules.length; i++) {
      const mod = m.modules[i];
      const c = s.cards[i] || {};
      const name = m.displayName(mod);
      check('WV-07', `${name}：名称 title = 全名`, c.nameTitle, mod.name);
      check('WV-07', `${name}：每格 title = 段标题 · 状态词/不计入`, (c.track ? c.track.cells : []).map((x) => x.title), mod.stages.map((st) => m.cellTitle(st)));
    }
  });

  await scenario('WV-08', async () => {
    const geom = await pageEval(() => {
      const grid = document.querySelector('#modules .mod-grid');
      if (!grid) return null;
      const gr = grid.getBoundingClientRect();
      const cs = getComputedStyle(grid);
      const cards = [...grid.querySelectorAll(':scope > .mod-card')].map((c) => {
        const r = c.getBoundingClientRect();
        return { left: r.left, top: r.top, right: r.right, bottom: r.bottom, width: r.width };
      });
      return { grid: { left: gr.left, right: gr.right, width: gr.width }, gap: parseFloat(cs.columnGap) || 0, cards };
    });
    if (!geom || geom.cards.length !== 6) { fail('WV-08', '量卡片几何', geom, '6 张卡'); return; }
    const widths = geom.cards.map((c) => c.width);
    check('WV-08', '所有卡等宽（±1）', Math.max(...widths) - Math.min(...widths) <= 1, true);
    check('WV-08', '卡宽 ≥ 280 − 0.5', Math.min(...widths) >= 279.5, true);
    const rows = [];
    for (const c of geom.cards) {
      let row = rows.find((r) => Math.abs(r.top - c.top) <= 1);
      if (!row) { row = { top: c.top, cards: [] }; rows.push(row); }
      row.cards.push(c);
    }
    rows.sort((a, b) => a.top - b.top);
    const sameRowOk = rows.every((r) => Math.max(...r.cards.map((c) => c.top)) - Math.min(...r.cards.map((c) => c.top)) <= 1 && Math.max(...r.cards.map((c) => c.bottom)) - Math.min(...r.cards.map((c) => c.bottom)) <= 1);
    check('WV-08', '同行卡 Top 相等、Bottom 相等（等高）', sameRowOk, true);
    const leftAligned = rows.every((r) => { const first = r.cards.reduce((a, b) => (a.left < b.left ? a : b)); return Math.abs(first.left - geom.grid.left) <= 1; });
    check('WV-08', '每行首卡 Left = 网格 Left（末行靠左）', leftAligned, true);
    const cols = Math.max(1, Math.floor((geom.grid.width + geom.gap) / (280 + geom.gap)));
    const maxRow = Math.max(...rows.map((r) => r.cards.length));
    check('WV-08', `列数 = repeat(auto-fill, minmax(280px,1fr)) 理论值（${cols} 列）`, maxRow, Math.min(cols, 6));
    const lastRow = rows[rows.length - 1];
    const lastRight = Math.max(...lastRow.cards.map((c) => c.right));
    const firstRow = rows[0];
    check('WV-08', '末行不满时右侧留空', lastRow.cards.length < cols && lastRight < geom.grid.right - 1, true);
    check('WV-08', '末行的卡不比首行宽', Math.max(...lastRow.cards.map((c) => c.width)) <= Math.max(...firstRow.cards.map((c) => c.width)) + 0.5, true);
  });

  await scenario('WV-09', async () => {
    const inter = await pageEval(() => {
      const root = document.querySelector('#modules');
      const grid = root.querySelector('.mod-grid');
      const cards = [...root.querySelectorAll('.mod-card')];
      const innerInteractive = grid.querySelectorAll('button, a, details, input, [tabindex]').length;
      const cursorNotPointer = cards.every((c) => getComputedStyle(c).cursor !== 'pointer');
      const sel = 'button, a[href], input, select, textarea, summary, [tabindex]';
      const focusables = [...new Set([...root.querySelectorAll(sel)])].filter((el) => {
        if (el.disabled) return false;
        if (el.hasAttribute('tabindex') && Number(el.getAttribute('tabindex')) < 0) return false;
        const st = getComputedStyle(el);
        return st.display !== 'none' && st.visibility !== 'hidden';
      }).map((el) => ({ tag: el.tagName, cls: typeof el.className === 'string' ? el.className.trim() : '' }));
      return { innerInteractive, cursorNotPointer, focusables };
    });
    check('WV-09', '卡片网格内无 button/a/details/input/[tabindex]', inter.innerInteractive, 0);
    check('WV-09', '.mod-card cursor 计算值不是 pointer', inter.cursorNotPointer, true);
    check('WV-09', '#modules 内可聚焦元素恰 3 个且都是切换钮', inter.focusables.length === 3 && inter.focusables.every((f) => f.tag === 'BUTTON' && f.cls.includes('mod-switch-btn')), true);
  });

  // WV-10..WV-12：F-PM12 折叠 / 展开 / 重进
  await scenario('WV-10', async () => {
    writeIndex(FPM12_TEXT);
    await backListThenDetail();
    const m = makeModel('FPM12', 'zh-CN');
    const s = await waitSnap((x) => x.exists && x.cards.length === 10 && x.hasMore && !!x.summary, 'F-PM12 折叠 10 张卡');
    check('WV-10', '恰 10 张卡，次序 = 排序结果前 10', s.cards.map((c) => c.name), m.modules.slice(0, 10).map((x) => m.displayName(x)));
    check('WV-10', '汇总 = (12,2,3,7)', s.summary, m.summaryText);
    check('WV-10', '.mod-more 可见且文字 = showAll(12)', [s.hasMore, s.moreText], [true, m.moreText]);
    await shot('WV-10', 'fpm12-cards-folded', 'F-PM12 进度卡片折叠');
  });
  await scenario('WV-11', async () => {
    const m = makeModel('FPM12', 'zh-CN');
    await clickSel('#modules .mod-more');
    const s = await waitSnap((x) => x.exists && x.cards.length === 12 && !x.hasMore, '展开全部 12 张卡');
    check('WV-11', '12 张卡，次序 = 全量', s.cards.map((c) => c.name), m.modules.map((x) => m.displayName(x)));
    check('WV-11', '.mod-more 消失', s.hasMore, false);
    await shot('WV-11', 'fpm12-cards-expanded', 'F-PM12 展开全部');
  });
  await scenario('WV-12', async () => {
    await backListThenDetail();
    await waitSnap((x) => x.exists && x.cards.length === 10 && x.hasMore, '重进回到 10 张 + 展开按钮');
    const s = await getSnap();
    check('WV-12', '回列表再进：10 张卡 + .mod-more', [s.cards.length, s.hasMore], [10, true]);
  });

  // WV-13：展开态下 INDEX 改 F-PM12b，点 doctor 节总览重拉
  await scenario('WV-13', async () => {
    await clickSel('#modules .mod-more');
    await waitSnap((x) => x.exists && x.cards.length === 12 && !x.hasMore, '先展开全部 12 张');
    writeIndex(FPM12B_TEXT);
    const m = makeModel('FPM12b', 'zh-CN');
    const beforeHref = await pageEval(() => location.href);
    await pageEval(() => {
      window.__pmSawEmpty = false;
      const root = document.querySelector('#modules');
      if (window.__pmObs) window.__pmObs.disconnect();
      window.__pmObs = new MutationObserver(() => { if (document.querySelector('#modules .empty')) window.__pmSawEmpty = true; });
      if (root) window.__pmObs.observe(document.body, { childList: true, subtree: true, attributes: true });
    });
    await pageEval(() => {
      const btns = [...document.querySelectorAll('#ops .actions button')];
      const b = btns.find((x) => x.textContent.trim() === 'doctor');
      if (!b) throw new Error('找不到 doctor 钮');
      b.click();
    });
    const s = await waitSnap((x) => x.exists && x.cards.length === 12 && x.summary === m.summaryText && x.cards[3] && x.cards[3].name === 'mod-07', 'doctor 后卡片就地换新（F-PM12b）');
    check('WV-13', '页面不重载（location.href 不变）', (await pageEval(() => location.href)), beforeHref);
    check('WV-13', '卡片次序就地换新 = F-PM12b 排序结果', s.cards.map((c) => c.name), m.modules.map((x) => m.displayName(x)));
    check('WV-13', '汇总 = (12,2,4,6)', s.summary, m.summaryText);
    check('WV-13', '期间 .empty 没有出现过', await pageEval(() => window.__pmSawEmpty === false), true);
    check('WV-13', '仍是展开态（12 张）', s.cards.length, 12);
  });

  // WV-14：同一页面，/pipeline 503，点 doctor -> 内容不动 + 错误 toast
  await scenario('WV-14', async () => {
    const m = makeModel('FPM12b', 'zh-CN');
    const before = (await getSnap()).cards.map((c) => c.name);
    pipelineErrorText = 'verify-doctor-down';
    pipelineMode = 'error503';
    await pageEval(() => {
      const btns = [...document.querySelectorAll('#ops .actions button')];
      const b = btns.find((x) => x.textContent.trim() === 'doctor');
      if (!b) throw new Error('找不到 doctor 钮');
      b.click();
    });
    const expectToast = tIn('zh-CN', 'gui.modules.loadFailed', { n1: pipelineErrorText });
    await waitFor((want) => [...document.querySelectorAll('.toast.error .toast-text')].some((x) => x.textContent.trim() === want), [expectToast], '重取失败错误 toast');
    const s = await getSnap();
    check('WV-14', '卡片张数与次序不变（内容不动）', [s.cards.length, s.cards.map((c) => c.name)], [before.length, before]);
    const ts = await getToasts();
    check('WV-14', '出现错误 toast，文字 = loadFailed(短句)', ts.some((x) => x.cls.includes('error') && x.text === expectToast), true);
    pipelineMode = 'off';
  });

  // WV-15：拖住 /pipeline 响应 -> 加载态 -> 放行
  await scenario('WV-15', async () => {
    pipelineMode = 'hold';
    await backListThenDetail();
    const s = await waitSnap((x) => x.exists && x.emptyText === zhCN['gui.common.loading'], '加载态');
    check('WV-15', '#modules 在、标题在', [s.exists, !!s.title], [true, true]);
    check('WV-15', '.empty 文字 = 加载中', s.emptyText, zhCN['gui.common.loading']);
    check('WV-15', '三种形态容器与汇总都不在', [s.hasGrid, s.hasList, s.hasBoard, s.summary], [false, false, false, null]);
    check('WV-15', '切换条 3 钮在、仍是第一枚选中', [s.switch && s.switch.buttons.length, s.switch && s.switch.buttons[0] && s.switch.buttons[0].pressed], [3, 'true']);
    await shot('WV-15', 'loading', '加载态（拖住 /pipeline 响应）');
    pipelineMode = 'off';
    releaseHeld();
    await waitSnap((x) => x.exists && x.cards.length === 10 && x.hasMore && !!x.summary, '放行后变成有内容');
    check('WV-15', '放行后变成有内容', true, true);
  });

  // WV-16..18：空 / 坏 YAML / 无索引
  await scenario('WV-16', async () => {
    writeIndex(EMPTY_INDEX);
    await backListThenDetail();
    const s = await waitSnap((x) => x.exists && x.emptyText === zhCN['gui.modules.empty'], '空态');
    check('WV-16', '#modules 在', s.exists, true);
    check('WV-16', '.empty 文字 = gui.modules.empty', s.emptyText, zhCN['gui.modules.empty']);
    check('WV-16', '没有形态容器 / 汇总 / 展开全部 / 错误', [s.hasGrid, s.hasList, s.hasBoard, s.summary, s.hasMore, s.errText], [false, false, false, null, false, null]);
    check('WV-16', '切换条在、选中态不变（第一枚）', [s.switch && s.switch.buttons.length, s.switch && s.switch.buttons[0] && s.switch.buttons[0].pressed], [3, 'true']);
    await shot('WV-16', 'empty', '空态');
  });
  await scenario('WV-17', async () => {
    writeIndex(BAD_YAML_INDEX);
    await backListThenDetail();
    const expected = tIn('zh-CN', 'gui.modules.unreadable', { n1: zhCN['gui.pipeline.badYaml'] });
    const s = await waitSnap((x) => x.exists && x.emptyText === expected, '坏 YAML 读不到态');
    check('WV-17', '.empty 文字 = unreadable(badYaml)', s.emptyText, expected);
    const pipeText = await pageEval(() => { const el = document.querySelector('.pipe-bar'); return el ? el.textContent.trim() : null; });
    check('WV-17', '同页流水线条文字含 gui.pipeline.badYaml', typeof pipeText === 'string' && pipeText.includes(zhCN['gui.pipeline.badYaml']), true);
    check('WV-17', '切换条在、选中态不变（第一枚）', [s.switch && s.switch.buttons.length, s.switch && s.switch.buttons[0] && s.switch.buttons[0].pressed], [3, 'true']);
    await shot('WV-17', 'bad-yaml', '坏 YAML');
  });
  await scenario('WV-18', async () => {
    writeIndex(NO_INDEX_TEXT);
    await backListThenDetail();
    const expected = tIn('zh-CN', 'gui.modules.unreadable', { n1: zhCN['gui.pipeline.noIndex'] });
    const s = await waitSnap((x) => x.exists && x.emptyText === expected, '无索引读不到态');
    check('WV-18', '.empty 文字 = unreadable(noIndex)', s.emptyText, expected);
    check('WV-18', '切换条在、选中态不变（第一枚）', [s.switch && s.switch.buttons.length, s.switch && s.switch.buttons[0] && s.switch.buttons[0].pressed], [3, 'true']);
    await shot('WV-18', 'no-index', '无索引');
  });

  // WV-19：F-PM6 + 首次 503 失败态
  await scenario('WV-19', async () => {
    writeIndex(FPM6_TEXT);
    await waitFor(() => document.querySelectorAll('.toast').length === 0, [], '旧 toast 清空', 10000);
    pipelineErrorText = 'verify-first-down';
    pipelineMode = 'error503';
    await backListThenDetail();
    const expectErr = tIn('zh-CN', 'gui.modules.loadFailed', { n1: pipelineErrorText });
    const s = await waitSnap((x) => x.exists && x.errText === expectErr, '首次失败出错态');
    check('WV-19', '#modules 在且 .err-msg = loadFailed(短句)', s.errText, expectErr);
    const ts = await getToasts();
    check('WV-19', '首次失败不弹 toast', ts.length, 0);
    check('WV-19', '没有三种形态的容器', [s.hasGrid, s.hasList, s.hasBoard], [false, false, false]);
    check('WV-19', '切换条 3 钮都没有 disabled', s.switch ? s.switch.buttons.every((b) => !b.disabled) && s.switch.buttons.length === 3 : false, true);
    await shot('WV-19', 'first-error', '首次失败错误态');
    pipelineMode = 'off';
  });

  // WV-20：老服务端（删 modules / moduleSummary）-> 整个分区不渲染
  await scenario('WV-20', async () => {
    pipelineMode = 'legacy';
    await backListThenDetail();
    await waitFor(() => !document.querySelector('#modules') && !!document.querySelector('.pipe-bar') && !!document.querySelector('.pipe-bar .chip'), [], '老服务端分区收起', 10000);
    const dom = await pageEval(() => ({
      modules: !!document.querySelector('#modules'),
      bar: !!document.querySelector('.pipe-bar'),
      chip: document.querySelector('.pipe-bar .chip') ? document.querySelector('.pipe-bar .chip').textContent.trim() : null,
    }));
    check('WV-20', '#modules 不在 DOM', dom.modules, false);
    check('WV-20', '.pipe-bar 照常且含当前阶段芯片', dom.bar && !!dom.chip && dom.chip.includes(STAGE_TITLES['zh-CN'].design), true);
    await shot('WV-20', 'legacy-hidden', '老服务端整区收起', '.project-head');
    pipelineMode = 'off';
  });

  // WV-21：F-PM8（零计入、未命名、无域）
  await scenario('WV-21', async () => {
    writeIndex(FPM8_TEXT);
    await backListThenDetail();
    const m = makeModel('FPM8', 'zh-CN');
    const s = await waitSnap((x) => x.exists && x.cards.length === 8 && !!x.summary, 'F-PM8 8 张卡');
    check('WV-21', '8 张卡，次序 = 排序结果', s.cards.map((c) => c.name), m.modules.map((x) => m.displayName(x)));
    check('WV-21', '汇总 = (8,2,3,3)', s.summary, m.summaryText);
    const audit = s.cards.find((c) => c.name === 'audit-notes') || {};
    const auditExp = m.modules.find((x) => x.name === 'audit-notes');
    check('WV-21', 'audit-notes：芯片未开始、没有 segCount、有 segSkipped(5)', [audit.chipText, audit.chipClass, audit.segs], [m.statusLabel('pending'), 'chip', [m.segSkippedText(auditExp)]]);
    const unnamed = s.cards.find((c) => c.name === zhCN['gui.modules.unnamed']) || {};
    const unnamedExp = m.modules.find((x) => x.name === null);
    check('WV-21', '未命名卡：名称文字、无域、segCount(0,1)、segSkipped(4)', [unnamed.name, unnamed.nameTitle, unnamed.domain, unnamed.segs], [zhCN['gui.modules.unnamed'], null, null, [m.segCountText(unnamedExp), m.segSkippedText(unnamedExp)]]);
    await shot('WV-21', 'fpm8-cards', 'F-PM8 卡片（零计入 / 未命名）');
  });

  // WV-22：en 切换（页面重载）
  await scenario('WV-22', async () => {
    const put = await httpJson('PUT', '/api/settings', { lang: 'en' });
    check('WV-22', 'PUT lang=en 成功', put.data && put.data.ok, true);
    await reloadPage();
    const m = makeModel('FPM8', 'en');
    const s = await waitSnap((x) => x.exists && x.cards.length === 8 && x.title === m.title && !!x.summary, 'en 页面加载');
    check('WV-22', '标题 = en', s.title, m.title);
    check('WV-22', '汇总 = en', s.summary, m.summaryText);
    check('WV-22', '切换条 aria-label 与三钮文字 = en', [s.switch && s.switch.ariaLabel, s.switch && s.switch.buttons.map((b) => b.text)], [en['gui.modules.layoutLabel'], m.layouts]);
    for (let i = 0; i < m.modules.length; i++) {
      const mod = m.modules[i];
      const c = s.cards[i] || {};
      const nm = m.displayName(mod);
      check('WV-22', `${nm}：en 芯片/段完成数/不计入句`, [c.chipClass, c.chipText, c.segs], [['chip', m.chipMod(mod.status)].filter(Boolean).join(' '), m.statusLabel(mod.status), [
        ...(mod.counted ? [m.segCountText(mod)] : []),
        ...(m.skippedCount(mod) ? [m.segSkippedText(mod)] : []),
      ]]);
      check('WV-22', `${nm}：en 可达名称与格 title`, [c.track && c.track.ariaLabel, (c.track ? c.track.cells : []).map((x) => x.title)], [m.trackName(mod), mod.stages.map((st) => m.cellTitle(st))]);
    }
    const pipeChip = await pageEval(() => { const el = document.querySelector('.pipe-bar .chip'); return el ? el.textContent.trim() : null; });
    check('WV-22', '流水线条当前芯片阶段名也是 en', typeof pipeChip === 'string' && pipeChip.includes(STAGE_TITLES.en.design), true);
    const apiPipe = await httpJson('GET', `/api/projects/${projectId}/pipeline`);
    check('WV-22', 'API stages[].title = en 三值 + 两个 Gate 字面量', (apiPipe.data.result.stages || []).map((x) => x.title), ['design', 'gate1', 'backend', 'frontend', 'gate2'].map((id) => STAGE_TITLES.en[id]));
    const visible = await pageEval(() => { const el = document.querySelector('#modules'); return el ? el.innerText : ''; });
    check('WV-22', '#modules 可见文字无 CJK', /[\u4e00-\u9fff]/.test(visible), false);
    await shot('WV-22', 'fpm8-en-cards', 'en 界面卡片');
    const back = await httpJson('PUT', '/api/settings', { lang: 'zh-CN' });
    check('WV-22', 'PUT lang=zh-CN 切回成功', back.data && back.data.ok, true);
  });

  // WV-23：浅色主题
  await scenario('WV-23', async () => {
    const put = await httpJson('PUT', '/api/settings', { theme: 'light' });
    check('WV-23', 'PUT theme=light 成功', put.data && put.data.ok, true);
    await reloadPage();
    const m = makeModel('FPM8', 'zh-CN');
    await waitSnap((x) => x.exists && x.cards.length === 8 && x.title === m.title && !!x.summary, '浅色主题下页面加载');
    const colors = await pageEval(() => {
      const card = document.querySelector('#modules .mod-card');
      const cell = document.querySelector('#modules .mod-seg-cell.in_progress');
      return {
        cardBorder: card ? getComputedStyle(card).borderTopColor : null,
        cellBg: cell ? getComputedStyle(cell).backgroundColor : null,
      };
    });
    check('WV-23', '.mod-card border-color = 浅色 --border', colors.cardBorder, 'rgb(213, 221, 230)');
    check('WV-23', '.mod-seg-cell.in_progress background = 浅色 --accent', colors.cellBg, 'rgb(9, 105, 218)');
    await shot('WV-23', 'light-theme', '浅色主题');
    const back = await httpJson('PUT', '/api/settings', { theme: 'dark' });
    check('WV-23', 'PUT theme=dark 切回成功', back.data && back.data.ok, true);
  });

  // WV-25 / WV-26：设置页三选一
  await scenario('WV-25', async () => {
    await gotoSettings();
    const ss = await pageEval(settingsSnapshot);
    if (!ss) throw new Error('设置页没有 .module-layout-pick');
    check('WV-25', '组标题 = layoutLabel', ss.h3, zhCN['gui.modules.layoutLabel']);
    check('WV-25', '说明 = moduleLayoutHint', ss.hint, zhCN['gui.settings.moduleLayoutHint']);
    check('WV-25', '.theme-pick[role=group] aria-label = layoutLabel', [ss.groupRole, ss.groupLabel], ['group', zhCN['gui.modules.layoutLabel']]);
    check('WV-25', '恰 3 张 .theme-card，文字依次正确', ss.cards.map((c) => c.text), [zhCN['gui.settings.moduleLayoutCardsDefault'], zhCN['gui.modules.layoutList'], zhCN['gui.modules.layoutBoard']]);
    check('WV-25', '只有第一张带 .on 与 aria-pressed=true', ss.cards.map((c) => [c.on, c.pressed]), [[true, 'true'], [false, 'false'], [false, 'false']]);
    const styleIdx = ss.sectionHeads.indexOf(zhCN['gui.settings.styleTitle']);
    const langIdx = ss.sectionHeads.indexOf(zhCN['gui.settings.langTitle']);
    check('WV-25', '位于样式风格之后、语言之前（DOM 次序）', styleIdx >= 0 && styleIdx < ss.sectionIndex && ss.sectionIndex < langIdx, true);
    await shot('WV-25', 'settings-layout-default', '设置页形态三选一', '.module-layout-pick');
  });

  await scenario('WV-26', async () => {
    writeIndex(FPM6_TEXT);
    await clickSel('.module-layout-pick .theme-card', 1);
    const expectToast = tIn('zh-CN', 'gui.settings.moduleLayoutSaved', { n1: zhCN['gui.modules.layoutList'] });
    await waitFor((want) => [...document.querySelectorAll('.toast.success .toast-text')].some((x) => x.textContent.trim() === want), [expectToast], '设置页保存成功 toast');
    await waitFor(() => {
      const cards = [...document.querySelectorAll('.module-layout-pick .theme-card')];
      return cards.length === 3 && cards[1].classList.contains('on') && cards[1].getAttribute('aria-pressed') === 'true' && cards[0].getAttribute('aria-pressed') === 'false';
    }, [], '设置页选中态转到第二张');
    const ts = await getToasts();
    check('WV-26', 'toast.success 文字 = moduleLayoutSaved(清单表)', ts.some((x) => x.cls.includes('success') && x.text === expectToast), true);
    const st = await httpJson('GET', '/api/settings');
    check('WV-26', 'GET /api/settings 回读 moduleLayout = list', st.data && st.data.settings && st.data.settings.moduleLayout, 'list');
    await gotoDetail();
    const m = makeModel('FPM6', 'zh-CN');
    const s = await waitSnap((x) => x.exists && x.rows.length === 6 && !!x.summary, '清单表详情加载');
    check('WV-26', '详情 data-layout = list，.mod-list 在，.mod-grid/.mod-board 不在', [s.layout, s.hasList, s.hasGrid, s.hasBoard], ['list', true, false, false]);
    check('WV-26', '切换条第二枚选中', s.switch && s.switch.buttons.map((b) => b.pressed), ['false', 'true', 'false']);
  });

  // WV-27..WV-29：清单表
  await scenario('WV-27', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    const s = await waitSnap((x) => x.exists && x.rows.length === 6 && !!x.summary, '清单表 6 行');
    check('WV-27', 'details.mod-row 恰 6，名称次序 = 排序结果', s.rows.map((r) => r.name), m.modules.map((x) => m.displayName(x)));
    for (let i = 0; i < m.modules.length; i++) {
      const mod = m.modules[i];
      const r = s.rows[i] || {};
      const nm = m.displayName(mod);
      check('WV-27', `${nm}：行头名称/title/域/段完成数/芯片`, [r.name, r.nameTitle, r.domain, r.segs, r.chipClass, r.chipText], [m.displayName(mod), mod.name, mod.domain, mod.counted ? [m.segCountText(mod)] : [], ['chip', m.chipMod(mod.status)].filter(Boolean).join(' '), m.statusLabel(mod.status)]);
    }
    check('WV-27', '初始 details[open] 数 = 0、没有 .mod-detail', [s.rows.filter((r) => r.open || r.openAttr).length, s.rows.filter((r) => r.detailText !== null).length], [0, 0]);
    check('WV-27', '汇总 = (6,2,3,1)', s.summary, m.summaryText);
    await shot('WV-27', 'fpm6-list', 'F-PM6 清单表');
  });

  await scenario('WV-28', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    await clickSel('#modules .mod-list > details.mod-row > summary.mod-row-head', 1);
    let s = await waitSnap((x) => x.exists && x.rows.length === 6 && x.rows[1] && x.rows[1].open && x.rows[1].detailText === m.detailLine(m.modules[1]), '第 2 行展开');
    check('WV-28', '点第 2 行：只有第 2 行 open，明细 = detailLine', [s.rows.map((r) => r.open), s.rows.filter((r) => r.detailText !== null).length], [[false, true, false, false, false, false], 1]);
    check('WV-28', '第 2 行 .mod-detail 文字 = detailLine', s.rows[1].detailText, m.detailLine(m.modules[1]));
    await shot('WV-28', 'fpm6-list-row2-open', '清单表第 2 行展开');
    await clickSel('#modules .mod-list > details.mod-row > summary.mod-row-head', 3);
    s = await waitSnap((x) => x.exists && x.rows[3] && x.rows[3].open && !x.rows[1].open && x.rows.filter((r) => r.open).length === 1 && x.rows[3].detailText === m.detailLine(m.modules[3]), '第 4 行展开且第 2 行合上');
    check('WV-28', '点第 4 行：第 2 行合上、第 4 行 open、.mod-detail 恰 1 个', [s.rows.map((r) => r.open), s.rows.filter((r) => r.detailText !== null).length], [[false, false, false, true, false, false], 1]);
    check('WV-28', '第 4 行明细 = detailLine', s.rows[3].detailText, m.detailLine(m.modules[3]));
    await clickSel('#modules .mod-list > details.mod-row > summary.mod-row-head', 3);
    s = await waitSnap((x) => x.exists && x.rows.length === 6 && x.rows.every((r) => !r.open && r.detailText === null), '再点第 4 行全部合上');
    check('WV-28', '再点第 4 行：全部合上、没有 .mod-detail', [s.rows.filter((r) => r.open).length, s.rows.filter((r) => r.detailText !== null).length], [0, 0]);
  });

  await scenario('WV-29', async () => {
    const focusRes = await pageEval(() => {
      const sums = [...document.querySelectorAll('#modules .mod-row-head')];
      return sums.map((el) => { el.focus(); return document.activeElement === el; });
    });
    check('WV-29', '6 个行头逐个 .focus() 后 activeElement 是它', focusRes, [true, true, true, true, true, true]);
    const dom = await pageEval(() => {
      const root = document.querySelector('#modules');
      const sel = 'button, a[href], input, select, textarea, summary, [tabindex]';
      const focusables = [...new Set([...root.querySelectorAll(sel)])].filter((el) => {
        if (el.disabled) return false;
        if (el.hasAttribute('tabindex') && Number(el.getAttribute('tabindex')) < 0) return false;
        const st = getComputedStyle(el);
        return st.display !== 'none' && st.visibility !== 'hidden';
      }).map((el) => ({ tag: el.tagName, cls: typeof el.className === 'string' ? el.className.trim() : '' }));
      const listInteractive = root.querySelectorAll('.mod-list button, .mod-list a, .mod-list input').length;
      return { focusables, listInteractive, hasMore: !!root.querySelector('.mod-more') };
    });
    const btnCount = dom.focusables.filter((f) => f.cls.includes('mod-switch-btn')).length;
    const sumCount = dom.focusables.filter((f) => f.cls.includes('mod-row-head')).length;
    check('WV-29', '#modules 内可聚焦元素 = 3 枚切换钮 + 6 个行头', [dom.focusables.length, btnCount, sumCount], [9, 3, 6]);
    check('WV-29', '没有 .mod-more', dom.hasMore, false);
    check('WV-29', '.mod-list 内没有 button / a / input', dom.listInteractive, 0);
  });

  // WV-30：标题行切换 + 两处同步 + 页面取到设置合流 + 重载后启动读回
  await scenario('WV-30', async () => {
    const n0 = pipelinePausedCount;
    const href0 = await pageEval(() => location.href);
    await clickSel('#modules .mod-switch-btn', 2);
    const s = await waitSnap((x) => x.exists && x.layout === 'board' && x.hasBoard && !x.hasList && x.switch && x.switch.buttons[2] && x.switch.buttons[2].pressed === 'true', '切换看板');
    check('WV-30', '页面不重载、data-layout=board、.mod-board 在、.mod-list 不在、第三枚选中', [(await pageEval(() => location.href)) === href0, s.layout, s.hasBoard, s.hasList, s.switch.buttons.map((b) => b.pressed)], [true, 'board', true, false, ['false', 'false', 'true']]);
    check('WV-30', '切换不重取（pipeline 请求数不变）', pipelinePausedCount, n0);
    let st = await httpJson('GET', '/api/settings');
    check('WV-30', 'GET /api/settings 回读 board', st.data.settings.moduleLayout, 'board');
    await gotoSettings();
    let ss = await pageEval(settingsSnapshot);
    check('WV-30', '回设置页：第三张 .on / aria-pressed（两处同步）', [ss.cards[2].on, ss.cards[2].pressed, ss.cards[0].on], [true, 'true', false]);
    await gotoDetail();
    await waitSnap((x) => x.exists && x.layout === 'board' && x.hasBoard && x.board.length === 3, '详情仍为看板');
    const put = await httpJson('PUT', '/api/settings', { moduleLayout: 'list' });
    check('WV-30', '详情页时经 API 直接 PUT list 成功', put.data && put.data.ok, true);
    const still = await getSnap();
    check('WV-30', '详情页此时不变（无推送）', still.layout, 'board');
    await gotoSettings();
    await waitFor(() => {
      const root = document.querySelector('.module-layout-pick');
      if (!root) return false;
      const cards = [...root.querySelectorAll('.theme-card')];
      return cards.length === 3 && cards[1].classList.contains('on') && cards[1].getAttribute('aria-pressed') === 'true' && cards[2].getAttribute('aria-pressed') === 'false';
    }, [], '设置页 load() 从服务端合流 list');
    ss = await pageEval(settingsSnapshot);
    check('WV-30', '回设置页：选第二张（load() 从服务端合流）', [ss.cards[1].on, ss.cards[1].pressed, ss.cards[2].on], [true, 'true', false]);
    await clickSel('.module-layout-pick .theme-card', 2);
    await waitFor(() => {
      const root = document.querySelector('.module-layout-pick');
      const cards = root ? [...root.querySelectorAll('.theme-card')] : [];
      return cards.length === 3 && cards[2].classList.contains('on') && cards[2].getAttribute('aria-pressed') === 'true';
    }, [], '设置页点第三张切回 board');
    st = await httpJson('GET', '/api/settings');
    check('WV-30', '再点第三张切回 board 并落库', [st.data.settings.moduleLayout, true], ['board', true]);
    await reloadPage();
    await waitFor(() => !!document.querySelector('#view-settings .module-layout-pick'), [], '重载后设置页');
    await waitSettingsLoaded();
    await gotoDetail();
    const after = await waitSnap((x) => x.exists && x.layout === 'board' && x.hasBoard && x.board.length === 3, '重载后进详情仍是看板');
    check('WV-30', 'Page.reload 后进详情仍是 board（启动时从服务端读回）', [after.layout, after.hasBoard], ['board', true]);
  });

  // WV-31：F-PM6 看板
  await scenario('WV-31', async () => {
    const m = makeModel('FPM6', 'zh-CN');
    const s = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.length === 3 && x.board.reduce((n, c) => n + c.tiles.length, 0) === 6, 'F-PM6 看板');
    const exp = m.boardView(false);
    check('WV-31', '3 列且 data-status 次序固定', s.board.map((c) => c.status), ['in_progress', 'pending', 'complete']);
    check('WV-31', '列头标题 = 状态词，计数 = 3 / 1 / 2', [s.board.map((c) => c.title), s.board.map((c) => c.count)], [['in_progress', 'pending', 'complete'].map((st) => m.statusLabel(st)), ['3', '1', '2']]);
    check('WV-31', '各列内条目名称与次序', s.board.map((c) => c.tiles.map((t) => t.name)), exp.map((c) => c.tiles.map((t) => t.name)));
    check('WV-31', '条目逐项（名称 title、小点 role/aria-label/类序列、段完成数、无域、无不计句）', s.board, exp);
    check('WV-31', '.mod-more 不在', s.hasMore, false);
    await shot('WV-31', 'fpm6-board', 'F-PM6 状态看板');
  });

  // WV-32：看板空列（F-PM6D / F-PM1）
  await scenario('WV-32', async () => {
    writeIndex(FPM6D_TEXT);
    await backListThenDetail();
    const mD = makeModel('FPM6D', 'zh-CN');
    const sD = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.length === 3 && x.board.some((c) => c.tiles.length === 6), 'F-PM6D 看板');
    const expD = mD.boardView(false);
    const inprog = sD.board.find((c) => c.status === 'in_progress') || {};
    const pend = sD.board.find((c) => c.status === 'pending') || {};
    const comp = sD.board.find((c) => c.status === 'complete') || {};
    check('WV-32', 'F-PM6D 进行中列空列句、未开始列空列句、已完成列 6 条且无空列句', [inprog.emptyText, pend.emptyText, comp.emptyText, comp.tiles.length], [mD.dict['gui.modules.colEmptyInProgress'], mD.dict['gui.modules.colEmptyPending'], null, 6]);
    check('WV-32', 'F-PM6D 三列都没有 .mod-col-folded', sD.board.every((c) => c.foldedText === null), true);
    check('WV-32', 'F-PM6D 计数 0 / 0 / 6，汇总 = (6,6,0,0)', [sD.board.map((c) => c.count), sD.summary], [['0', '0', '6'], mD.summaryText]);
    await shot('WV-32', 'fpm6d-board-empty', 'F-PM6D 看板空列');
    writeIndex(FIX.FPM1);
    await backListThenDetail();
    const m1 = makeModel('FPM1', 'zh-CN');
    const s1 = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.length === 3 && x.board.some((c) => c.tiles.length === 1), 'F-PM1 看板');
    const ip1 = s1.board.find((c) => c.status === 'in_progress') || {};
    const pd1 = s1.board.find((c) => c.status === 'pending') || {};
    const cp1 = s1.board.find((c) => c.status === 'complete') || {};
    check('WV-32', 'F-PM1 进行中与已完成列出空列句、未开始 1 条', [ip1.emptyText, cp1.emptyText, pd1.tiles.length], [m1.dict['gui.modules.colEmptyInProgress'], m1.dict['gui.modules.colEmptyComplete'], 1]);
    check('WV-32', 'F-PM1 三列都没有 .mod-col-folded，计数 0 / 1 / 0', [s1.board.every((c) => c.foldedText === null), s1.board.map((c) => c.count)], [true, ['0', '1', '0']]);
  });

  // WV-33：看板窄窗折行
  await scenario('WV-33', async () => {
    writeIndex(FPM6_TEXT);
    await backListThenDetail();
    await waitSnap((x) => x.exists && x.layout === 'board' && x.board.length === 3 && x.board.reduce((n, c) => n + c.tiles.length, 0) === 6, 'F-PM6 看板');
    const boardGeom = () => pageEval(() => {
      const board = document.querySelector('#modules .mod-board');
      if (!board) return null;
      const cs = getComputedStyle(board);
      const cols = [...board.querySelectorAll(':scope > .mod-col')].map((c) => {
        const r = c.getBoundingClientRect();
        return { left: r.left, top: r.top, width: r.width, height: r.height };
      });
      return { innerWidth: window.innerWidth, tracks: cs.gridTemplateColumns.trim().split(/\s+/).filter(Boolean).length, cols };
    });
    await cdp.send('Emulation.setDeviceMetricsOverride', { width: 700, height: 900, deviceScaleFactor: 1, mobile: false });
    await sleep(150);
    const g700 = await boardGeom();
    check('WV-33', '宽 700：视口宽 700 且媒体查询命中', [g700 && g700.innerWidth, await pageEval(() => matchMedia('(max-width: 720px)').matches)], [700, true]);
    check('WV-33', '宽 700：.mod-board 只有 1 个轨道', g700 && g700.tracks, 1);
    check('WV-33', '宽 700：三列 Left 相等（±1）', g700 ? Math.max(...g700.cols.map((c) => c.left)) - Math.min(...g700.cols.map((c) => c.left)) <= 1 : false, true);
    check('WV-33', '宽 700：三列 Top 递增', g700 ? g700.cols[0].top < g700.cols[1].top && g700.cols[1].top < g700.cols[2].top : false, true);
    await shot('WV-33', 'board-narrow-700', '看板窄窗 700', '#modules');
    await cdp.send('Emulation.setDeviceMetricsOverride', { width: 721, height: 900, deviceScaleFactor: 1, mobile: false });
    await sleep(150);
    const g721 = await boardGeom();
    check('WV-33', '宽 721：3 个轨道', g721 && g721.tracks, 3);
    const lefts = g721 ? g721.cols.map((c) => c.left) : [];
    check('WV-33', '宽 721：三列 Left 递增且间距相等（±1）', g721 ? lefts[0] < lefts[1] && lefts[1] < lefts[2] && Math.abs((lefts[1] - lefts[0]) - (lefts[2] - lefts[1])) <= 1 : false, true);
    check('WV-33', '宽 721：三列 Top 相等（±1）', g721 ? Math.max(...g721.cols.map((c) => c.top)) - Math.min(...g721.cols.map((c) => c.top)) <= 1 : false, true);
    await cdp.send('Emulation.clearDeviceMetricsOverride');
    await sleep(150);
    const gc = await boardGeom();
    check('WV-33', 'clearDeviceMetricsOverride 后仍是 3 列', gc && gc.tracks, 3);
  });

  // WV-34：清单表与看板的折叠（F-PM12）
  await scenario('WV-34', async () => {
    writeIndex(FPM12_TEXT);
    await backListThenDetail();
    const m = makeModel('FPM12', 'zh-CN');
    let s = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.length === 3 && x.board.reduce((n, c) => n + c.tiles.length, 0) === 10 && x.hasMore, 'F-PM12 折叠看板');
    check('WV-34', '看板折叠：条目 3+7+0=10，计数 3/7/2', [s.board.map((c) => c.tiles.length), s.board.map((c) => c.count)], [[3, 7, 0], ['3', '7', '2']]);
    const comp = s.board.find((c) => c.status === 'complete') || {};
    const ip = s.board.find((c) => c.status === 'in_progress') || {};
    const pd = s.board.find((c) => c.status === 'pending') || {};
    check('WV-34', '已完成列无空列句、有折叠句(2)；另两列两种说明句都没有', [comp.emptyText, comp.foldedText, ip.emptyText, ip.foldedText, pd.emptyText, pd.foldedText], [null, m.colFoldedText(2), null, null, null, null]);
    check('WV-34', '看板 .mod-more 文字 = showAll(12)', [s.hasMore, s.moreText], [true, m.moreText]);
    await shot('WV-34', 'board-folded', 'F-PM12 看板折叠句');
    await clickSel('#modules .mod-switch-btn', 1);
    s = await waitSnap((x) => x.exists && x.layout === 'list' && x.rows.length === 10 && x.hasMore, '切到清单表 10 行');
    check('WV-34', '清单表折叠：10 行 + .mod-more(12)', [s.rows.length, s.moreText], [10, m.moreText]);
    await clickSel('#modules .mod-list > details.mod-row > summary.mod-row-head', 2);
    const detailLine = m.detailLine(m.modules[2]);
    s = await waitSnap((x) => x.exists && x.layout === 'list' && x.rows.length === 10 && x.rows[2] && x.rows[2].open && x.rows[2].detailText === detailLine, '第 3 行展开');
    await clickSel('#modules .mod-more');
    s = await waitSnap((x) => x.exists && x.rows.length === 12 && !x.hasMore && x.rows[2] && x.rows[2].open && x.rows[2].detailText === detailLine, '展开全部后第 3 行仍展开');
    check('WV-34', '展开全部：12 行、按钮消失、第 3 行仍展开且明细不变', [s.rows.length, s.hasMore, s.rows.filter((r) => r.open).length, s.rows.filter((r) => r.detailText !== null).length, s.rows[2].detailText], [12, false, 1, 1, detailLine]);
    await shot('WV-34', 'list-expanded-row3', '清单表展开全部且第 3 行保持展开', '.mod-list');
    await clickSel('#modules .mod-switch-btn', 2);
    s = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.length === 3 && x.board.reduce((n, c) => n + c.tiles.length, 0) === 12 && !x.hasMore, '切回看板 12 条');
    const expAll = m.boardView(true);
    check('WV-34', '展开后看板 12 条（3/7/2，末列 auth、import-slice）', [s.board.map((c) => c.tiles.length), s.board[2].tiles.map((t) => t.name)], [[3, 7, 2], ['auth', 'import-slice']]);
    check('WV-34', '展开后没有 .mod-col-folded、也没有 .mod-col-empty、没有 .mod-more', [s.board.every((c) => c.foldedText === null && c.emptyText === null), s.hasMore], [true, false]);
    check('WV-34', '展开后看板逐项 = 期望', s.board, expAll);
    await backListThenDetail();
    s = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.reduce((n, c) => n + c.tiles.length, 0) === 10 && x.hasMore, '回列表再进看板折叠');
    const comp2 = s.board.find((c) => c.status === 'complete') || {};
    check('WV-34', '回列表再进：回到 10 条 + 已完成列折叠句(2) + .mod-more(12)', [s.board.reduce((n, c) => n + c.tiles.length, 0), comp2.foldedText, comp2.emptyText, s.moreText], [10, m.colFoldedText(2), null, m.moreText]);
  });

  // WV-35：形态来回切（F-PM12）
  await scenario('WV-35', async () => {
    const m = makeModel('FPM12', 'zh-CN');
    await clickSel('#modules .mod-more');
    let s = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.reduce((n, c) => n + c.tiles.length, 0) === 12 && !x.hasMore, '看板展开全部');
    check('WV-35', '先展开全部：看板 12 条', s.board.reduce((n, c) => n + c.tiles.length, 0), 12);
    await clickSel('#modules .mod-switch-btn', 1);
    s = await waitSnap((x) => x.exists && x.layout === 'list' && x.rows.length === 12 && !x.hasMore, '切到清单表 12 行');
    await clickSel('#modules .mod-list > details.mod-row > summary.mod-row-head', 1);
    const line2 = m.detailLine(m.modules[1]);
    s = await waitSnap((x) => x.exists && x.layout === 'list' && x.rows.length === 12 && x.rows[1] && x.rows[1].open && x.rows[1].detailText === line2, '第 2 行展开');
    const n0 = pipelinePausedCount;
    const checkItemCount = (x) => {
      if (x.layout === 'board') return x.board.reduce((n, c) => n + c.tiles.length, 0);
      if (x.layout === 'cards') return x.cards.length;
      if (x.layout === 'list') return x.rows.length;
      return -1;
    };
    for (const [idx, layout] of [[2, 'board'], [0, 'cards'], [1, 'list'], [2, 'board']]) {
      await clickSel('#modules .mod-switch-btn', idx);
      s = await waitSnap((x) => x.exists && x.layout === layout && checkItemCount(x) === 12 && !x.hasMore, `切到 ${layout}`);
      check('WV-35', `切到 ${layout}：pipeline 请求数不变、条目数 12、.mod-more 不在`, [pipelinePausedCount, checkItemCount(s), s.hasMore], [n0, 12, false]);
      if (layout === 'list') {
        check('WV-35', '切回清单表：第 2 行仍展开、.mod-detail 恰 1 个且明细不变', [s.rows[1] && s.rows[1].open, s.rows.filter((r) => r.detailText !== null).length, s.rows[1] && s.rows[1].detailText], [true, 1, line2]);
      }
    }
    await backListThenDetail();
    s = await waitSnap((x) => x.exists && x.layout === 'board' && x.board.reduce((n, c) => n + c.tiles.length, 0) === 10 && x.hasMore, '回列表再进回到 10');
    check('WV-35', '回列表再进：回到 10', [s.board.reduce((n, c) => n + c.tiles.length, 0), s.hasMore], [10, true]);
  });

  // WV-36：切换失败有提示
  await scenario('WV-36', async () => {
    // WV-35 结束在 board 折叠；先点第二枚切到清单表
    await clickSel('#modules .mod-switch-btn', 1);
    await waitSnap((x) => x.exists && x.layout === 'list' && x.rows.length === 10, '切到清单表');
    settingsPutFailText = 'verify-put-rejected';
    await clickSel('#modules .mod-switch-btn', 0);
    const expectToast = tIn('zh-CN', 'gui.modules.layoutSaveFailed', { n1: settingsPutFailText });
    await waitFor((want) => [...document.querySelectorAll('.toast.error .toast-text')].some((x) => x.textContent.trim() === want), [expectToast], '切换失败错误 toast');
    const s = await getSnap();
    const ts = await getToasts();
    check('WV-36', 'toast.error 文字 = layoutSaveFailed(短句)', ts.some((x) => x.cls.includes('error') && x.text === expectToast), true);
    check('WV-36', 'data-layout 仍是 list、切换条选中态不变', [s.layout, s.hasList, s.hasGrid, s.switch && s.switch.buttons.map((b) => b.pressed)], ['list', true, false, ['false', 'true', 'false']]);
    let st = await httpJson('GET', '/api/settings');
    check('WV-36', 'GET /api/settings 回读仍是 list', st.data.settings.moduleLayout, 'list');
    await shot('WV-36', 'switch-failed-toast', '切换失败提示');
    settingsPutFailText = null;
    await clickSel('#modules .mod-switch-btn', 0);
    const s2 = await waitSnap((x) => x.exists && x.layout === 'cards' && x.hasGrid && x.cards.length === 10, '关改写再点切回 cards');
    st = await httpJson('GET', '/api/settings');
    check('WV-36', '关改写再点第一枚：成功变成 cards 并落库', [s2.layout, st.data.settings.moduleLayout], ['cards', 'cards']);
  });

  // WV-37：另两种形态下的四态抽查
  await scenario('WV-37', async () => {
    // 当前详情 F-PM12、cards，先切到 list
    await clickSel('#modules .mod-switch-btn', 1);
    await waitSnap((x) => x.exists && x.layout === 'list' && x.rows.length === 10, '切到 list');
    writeIndex(EMPTY_INDEX);
    await backListThenDetail();
    let s = await waitSnap((x) => x.exists && x.layout === 'list' && x.emptyText === zhCN['gui.modules.empty'], 'list 空态');
    check('WV-37', 'list 空态：.empty = 空态文案、.mod-list 不在、切换条在且第二枚选中', [s.emptyText, s.hasList, s.switch && s.switch.buttons.length, s.switch && s.switch.buttons[1] && s.switch.buttons[1].pressed], [zhCN['gui.modules.empty'], false, 3, 'true']);
    await shot('WV-37', 'list-empty', '清单表空态');
    pipelineErrorText = 'verify-down-list';
    pipelineMode = 'error503';
    await backListThenDetail();
    const expectErr = tIn('zh-CN', 'gui.modules.loadFailed', { n1: pipelineErrorText });
    s = await waitSnap((x) => x.exists && x.layout === 'list' && x.errText === expectErr, 'list 出错态');
    check('WV-37', 'list 出错态：.err-msg = loadFailed(短句)、.mod-list 不在、切换条第二枚选中', [s.errText, s.hasList, s.switch && s.switch.buttons[1] && s.switch.buttons[1].pressed], [expectErr, false, 'true']);
    pipelineMode = 'off';
    await clickSel('#modules .mod-switch-btn', 2);
    await waitSnap((x) => x.exists && x.layout === 'board' && x.errText === expectErr, '出错态下切到 board');
    const errSnap = await getSnap();
    check('WV-37', '出错态下切到 board：切换条第三枚选中、.mod-board 不在', [errSnap.layout, errSnap.switch && errSnap.switch.buttons[2] && errSnap.switch.buttons[2].pressed, errSnap.hasBoard], ['board', 'true', false]);
    writeIndex(NO_INDEX_TEXT);
    await backListThenDetail();
    const expectUnread = tIn('zh-CN', 'gui.modules.unreadable', { n1: zhCN['gui.pipeline.noIndex'] });
    s = await waitSnap((x) => x.exists && x.layout === 'board' && x.emptyText === expectUnread, 'board 无索引读不到');
    check('WV-37', 'board 读不到态：.empty = unreadable(noIndex)、.mod-board 不在、切换条第三枚选中', [s.emptyText, s.hasBoard, s.switch && s.switch.buttons[2] && s.switch.buttons[2].pressed], [expectUnread, false, 'true']);
    await shot('WV-37', 'board-no-index', '看板无索引读不到');
  });

  // WV-24 / WV-38：截图留档检查（全程）
  await scenario('WV-24', async () => {
    const rows = ['WV-01', 'WV-03', 'WV-10', 'WV-11', 'WV-15', 'WV-16', 'WV-17', 'WV-18', 'WV-19', 'WV-20', 'WV-21', 'WV-27', 'WV-28', 'WV-31', 'WV-33', 'WV-34'];
    const files = fs.existsSync(SHOTS_DIR) ? fs.readdirSync(SHOTS_DIR) : [];
    for (const row of rows) {
      const hit = files.filter((f) => f.startsWith(`${row}-`) && f.endsWith('.png') && fs.statSync(path.join(SHOTS_DIR, f)).size > 0);
      check('WV-24', `${row} 至少有一张截图`, hit.length > 0, true);
    }
  });
  await scenario('WV-38', async () => {
    const files = fs.existsSync(SHOTS_DIR) ? fs.readdirSync(SHOTS_DIR) : [];
    for (const f of ['WV-01-fpm1-cards.png', 'WV-27-fpm6-list.png', 'WV-31-fpm6-board.png', 'WV-33-board-narrow-700.png', 'WV-34-board-folded.png']) {
      const full = path.join(SHOTS_DIR, f);
      check('WV-38', `截图在：${f}`, files.includes(f) && fs.statSync(full).size > 0, true);
    }
    const pick = (prefix) => files.find((f) => f.startsWith(prefix) && /^WV-\d\d-/.test(f));
    check('WV-38', '三种形态各有带行号的有内容截图', [!!pick('WV-01-'), !!pick('WV-27-'), !!pick('WV-31-')], [true, true, true]);
    check('WV-38', '看板窄窗与折叠句截图在', [!!files.find((f) => f.startsWith('WV-33-')), !!files.find((f) => f.startsWith('WV-34-') && f.includes('folded'))], [true, true]);
  });
}

// ---- 入口 ----
main().then(async () => {
  await cleanup();
  console.log(`verify-vue 完成：${okCount} 条 [ok]，${failCount} 条 [FAIL]${failedRows.size ? `（行号：${[...failedRows].join(', ')}）` : ''}`);
  process.exit(failCount ? 1 : 0);
}).catch(async (e) => {
  fail('SYSTEM', '主流程异常', e && e.stack ? e.stack : String(e), '无异常');
  await cleanup();
  process.exit(1);
});
