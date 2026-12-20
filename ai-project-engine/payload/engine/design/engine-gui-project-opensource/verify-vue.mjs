#!/usr/bin/env node
// verify-vue.mjs — engine-gui-project-opensource D-OS-27 的 Vue 真渲染走查。
// 只用 Node 内建模块 + 系统自带的无头 Edge；自己起隔离临时实例（--port 0）+ 夹具项目，
// 逐条跑 OSV-01…OSV-27，打印 [ok]/[FAIL] 行，全过 exit 0、任一失败 exit 1。
// 期望值不硬编码：界面文案取自 Vue 双语字典，数据期望从同一端点回读后自算。
// 隐私：只有 OSV-19 比对本机 git 用户名，该断言只输出「相等 / 不相等」，不回显文本；
// 许可证步截图前先把版权人输入框换成占位符。
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { fileURLToPath } from 'node:url';
import { spawn, execFileSync } from 'node:child_process';
import { isDeepStrictEqual } from 'node:util';
import zhCN from '../../gui/src/lang/zh-CN.mjs';
import en from '../../gui/src/lang/en.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = path.resolve(HERE, '..', '..', '..');
const SHOTS_DIR = path.join(HERE, 'verify-shots');
const DIST_INDEX = path.join(REPO_ROOT, 'engine', 'gui', 'www-dist', 'index.html');
const EDGE_EXE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const FORBIDDEN_PORT = 47730;
const DICT = { 'zh-CN': zhCN, en };
const DEFAULT_WAIT_MS = 10000;
const HOLDER = 'Example Holder';
const LICENSE_PLACEHOLDER = 'placeholder license text\n';
const FIX_NAMES = {
  fa: 'osv-open-a',
  fb: 'osv-pkg-b',
  fc: 'osv-none-c',
  fd: 'osv-add-d',
  fe: 'osv-add-e',
  ff: 'osv-ui-f',
  plain: 'osv-plain-g',
};
const CJK = /[\u4e00-\u9fff\u3400-\u4dbf]/;

function tIn(lang, key, params) {
  const raw = DICT[lang][key];
  if (typeof raw !== 'string') throw new Error(`missing dict key ${key} (${lang})`);
  if (!params) return raw;
  return raw.replace(/\{(\w+)\}/g, (m, k) => (params[k] === undefined || params[k] === null ? m : String(params[k])));
}

// ---- 输出 / 看门狗 ----
let failCount = 0;
let okCount = 0;
const failedRows = new Set();
let watchdogTimer = null;
function bumpWatchdog() {
  if (watchdogTimer) clearTimeout(watchdogTimer);
  watchdogTimer = setTimeout(async () => {
    console.error('[FAIL] SYSTEM WATCHDOG 120 秒无输出，按 PID 收尾后退出');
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
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// ---- 临时目录 / 进程 / 收尾 ----
let tmpRoot = null;
let homeDir = null;
let fixturesDir = null;
let edgeProfileDir = null;
let serverChild = null;
let edgeChild = null;
let cdp = null;
let cleanedUp = false;
let serverLog = '';
let baseUrl = '';
let port = null;
const pageExceptions = [];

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
    const out = execFileSync('netstat', ['-ano', '-p', 'TCP'], { encoding: 'utf8', timeout: 5000 });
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
  releaseHeld();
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
  if (tmpRoot) {
    for (let i = 0; i < 10; i++) {
      try { fs.rmSync(tmpRoot, { recursive: true, force: true }); break; } catch { await sleep(300); }
    }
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
      ws.addEventListener('error', () => {
        if (!opened) { clearTimeout(timer); reject(new Error('WebSocket 连接失败')); }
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

// ---- Fetch 改写（识别中 / 识别失败 / PATCH 失败）----
let detectMode = 'off'; // off | hold | error500
let detectErrorText = 'verify-detect-error';
let patchFailText = null;
const heldRequests = new Map();
let detectPausedCount = 0;

async function waitLocal(pred, desc, timeout = DEFAULT_WAIT_MS) {
  const start = Date.now();
  while (Date.now() - start < timeout) {
    if (pred()) return true;
    await sleep(50);
  }
  throw new Error(`waitLocal 超时（${desc}）`);
}

function releaseHeld() {
  for (const [requestId, timer] of heldRequests) {
    clearTimeout(timer);
    heldRequests.delete(requestId);
    try { if (cdp && cdp.isOpen()) cdp.send('Fetch.continueResponse', { requestId }).catch(() => {}); } catch { /* ignore */ }
  }
}
async function handleFetchPaused(params) {
  const requestId = params.requestId;
  const url = (params.request && params.request.url) || '';
  const method = (params.request && params.request.method) || 'GET';
  const isDetect = /\/api\/projects\/detect-open-source(?:\?|$)/.test(url);
  const isResponseStage = params.responseStatusCode !== undefined;
  try {
    if (isDetect && isResponseStage) {
      detectPausedCount++;
      if (detectMode === 'hold') {
        const timer = setTimeout(() => {
          if (heldRequests.has(requestId)) {
            heldRequests.delete(requestId);
            cdp.send('Fetch.continueResponse', { requestId }).catch(() => {});
          }
        }, 15000);
        heldRequests.set(requestId, timer);
        return;
      }
      if (detectMode === 'error500') {
        const body = Buffer.from(JSON.stringify({ ok: false, error: detectErrorText }), 'utf8').toString('base64');
        await cdp.send('Fetch.fulfillRequest', {
          requestId,
          responseCode: 500,
          responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }],
          body,
        });
        return;
      }
      await cdp.send('Fetch.continueResponse', { requestId });
      return;
    }
    if (!isResponseStage && method === 'PATCH' && patchFailText && /\/api\/projects\/[0-9a-f]+(?:\?|$)/.test(url)) {
      const body = Buffer.from(JSON.stringify({ ok: false, error: patchFailText }), 'utf8').toString('base64');
      await cdp.send('Fetch.fulfillRequest', {
        requestId,
        responseCode: 400,
        responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }],
        body,
      });
      return;
    }
    if (isResponseStage) await cdp.send('Fetch.continueResponse', { requestId });
    else await cdp.send('Fetch.continueRequest', { requestId });
  } catch (e) {
    fail('FETCH', `改写请求时异常（${method} ${url}）`, e && e.message ? e.message : String(e), '正常放行');
    try {
      if (isResponseStage) await cdp.send('Fetch.continueResponse', { requestId });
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
async function waitSnap(getter, pred, desc, timeout = DEFAULT_WAIT_MS) {
  const start = Date.now();
  let last;
  while (Date.now() - start < timeout) {
    try {
      last = await getter();
      if (pred(last)) return last;
    } catch (e) { last = { error: e.message }; }
    await sleep(80);
  }
  throw new Error(`等待超时（${desc}），最后快照：${fmtVal(last)}`);
}

function pageListSnapshot() {
  const textOf = (el) => (el ? el.textContent.trim() : null);
  const cards = [...document.querySelectorAll('#cards .card')].map((card) => {
    const chips = [...card.querySelectorAll('.chip')].map((c) => ({
      text: textOf(c), cls: (c.className || '').trim(), title: c.getAttribute('title'),
    }));
    const osChip = card.querySelector('.os-chip');
    return {
      root: card.getAttribute('title'),
      title: textOf(card.querySelector('.card-title')),
      chips,
      osChip: osChip ? { text: textOf(osChip), cls: (osChip.className || '').trim(), title: osChip.getAttribute('title') } : null,
      errorText: textOf(card.querySelector('.err-msg')),
    };
  });
  return { exists: !!document.querySelector('#view-list'), cards };
}
function pageDetailSnapshot() {
  const textOf = (el) => (el ? el.textContent.trim() : null);
  const head = document.querySelector('.project-head');
  const chip = head ? head.querySelector('.os-chip') : null;
  const btn = document.getElementById('detail-os-btn');
  const panel = document.getElementById('detail-os-edit');
  const state = document.getElementById('detail-os-state');
  const radio = (id) => {
    const el = document.getElementById(id);
    if (!el) return null;
    const lab = el.closest('label');
    return {
      checked: !!el.checked, name: el.getAttribute('name'), type: el.getAttribute('type'),
      value: el.value, disabled: !!el.disabled, label: textOf(lab),
    };
  };
  const save = document.getElementById('detail-os-save');
  const cancel = document.getElementById('detail-os-cancel');
  return {
    exists: !!document.querySelector('#view-detail'),
    headExists: !!head,
    chips: head ? [...head.querySelectorAll('.chips .chip')].map((c) => ({ text: textOf(c), cls: (c.className || '').trim(), title: c.getAttribute('title') })) : [],
    osChip: chip ? { text: textOf(chip), cls: (chip.className || '').trim(), title: chip.getAttribute('title') } : null,
    btn: btn ? { exists: true, text: textOf(btn), disabled: !!btn.disabled } : null,
    panel: panel ? { role: panel.getAttribute('role'), ariaLabel: panel.getAttribute('aria-label'), cls: (panel.className || '').trim() } : null,
    state: state ? { text: textOf(state), cls: (state.className || '').trim() } : null,
    radios: { auto: radio('detail-os-auto'), open: radio('detail-os-open'), closed: radio('detail-os-closed') },
    save: save ? { exists: true, text: textOf(save), disabled: !!save.disabled } : null,
    cancel: cancel ? { exists: true, text: textOf(cancel), disabled: !!cancel.disabled } : null,
    tools: [...document.querySelectorAll('.head-tools button')].map((b) => ({ text: textOf(b), disabled: !!b.disabled })),
  };
}
function pageAddSnapshot() {
  const textOf = (el) => (el ? el.textContent.trim() : null);
  const rootInput = document.querySelector('#add-manual .root-input-wrap input');
  const checkEl = document.getElementById('add-os-check');
  const hint = document.getElementById('add-os-hint');
  const submit = document.querySelector('#add-manual .add-actions button[type="submit"]');
  return {
    exists: !!document.querySelector('#view-add'),
    manualExists: !!document.querySelector('#add-manual .add-form'),
    rootValue: rootInput ? rootInput.value : null,
    check: checkEl ? { checked: !!checkEl.checked, disabled: !!checkEl.disabled, type: checkEl.getAttribute('type') } : null,
    hint: hint ? { text: textOf(hint), cls: (hint.className || '').trim() } : null,
    submitText: textOf(submit),
  };
}
function pageWizardSnapshot() {
  const textOf = (el) => (el ? el.textContent.trim() : null);
  const flow = document.querySelector('#add-wizard .wizard-flow');
  if (!flow) return { exists: false };
  const steps = [...flow.querySelectorAll('.wizard-steps span')].map((s) => ({ text: textOf(s), on: s.classList.contains('on') }));
  const checkEl = document.getElementById('wiz-os-check');
  const hint = document.getElementById('wiz-os-hint');
  const panel = document.getElementById('wiz-license-panel');
  const mit = document.getElementById('wiz-license-mit');
  const apache = document.getElementById('wiz-license-apache');
  const cp = document.getElementById('wiz-copyright');
  const missing = document.getElementById('wiz-copyright-missing');
  const err = document.getElementById('wiz-copyright-err');
  const tag = document.getElementById('wiz-tagline');
  const buttons = [...flow.querySelectorAll('.modal-foot button')].map((b) => ({ text: textOf(b), disabled: !!b.disabled }));
  const osFilesRow = document.getElementById('wiz-os-files');
  const osRow = document.getElementById('wiz-os-row');
  return {
    exists: true,
    steps,
    check: checkEl ? { checked: !!checkEl.checked, disabled: !!checkEl.disabled } : null,
    hint: hint ? { text: textOf(hint), cls: (hint.className || '').trim() } : null,
    licensePanelExists: !!panel,
    licenseLabels: {
      mit: mit && mit.closest('label') ? textOf(mit.closest('label')) : null,
      apache: apache && apache.closest('label') ? textOf(apache.closest('label')) : null,
    },
    radios: {
      mit: mit ? { checked: !!mit.checked, value: mit.value, name: mit.getAttribute('name') } : null,
      apache: apache ? { checked: !!apache.checked, value: apache.value, name: apache.getAttribute('name') } : null,
    },
    licenseDescs: panel ? [...panel.querySelectorAll('.wiz-license-desc')].map((x) => textOf(x)) : [],
    copyright: cp ? { exists: true, maxLength: cp.getAttribute('maxlength'), placeholder: cp.getAttribute('placeholder') } : null,
    copyrightMissing: missing ? { text: textOf(missing), cls: (missing.className || '').trim() } : null,
    copyrightErr: err ? { text: textOf(err), cls: (err.className || '').trim() } : null,
    tagline: tag ? { exists: true, value: tag.value, maxLength: tag.getAttribute('maxlength'), placeholder: tag.getAttribute('placeholder') } : null,
    buttons,
    osFilesRow: osFilesRow ? { k: textOf(osFilesRow.querySelector('.rp-kv-k')), v: textOf(osFilesRow.querySelector('.rp-kv-v')) } : null,
    osRow: osRow ? { k: textOf(osRow.querySelector('.rp-kv-k')), v: textOf(osRow.querySelector('.rp-kv-v')) } : null,
  };
}
function pageDocsSnapshot() {
  const textOf = (el) => (el ? el.textContent.trim() : null);
  const sections = [...document.querySelectorAll('#docs-tree .tree-section')].map((s) => ({
    head: textOf(s.querySelector('.tree-head')),
    items: [...s.querySelectorAll('.tree-item')].map((it) => ({ text: textOf(it), title: it.getAttribute('title') })),
  }));
  return {
    exists: !!document.querySelector('#docs-sec'),
    loading: !!document.querySelector('#docs-tree .empty') || !!document.querySelector('#docs-tree') && !document.querySelector('#docs-tree .tree-section') && !document.querySelector('#docs-tree .err-msg'),
    error: textOf(document.querySelector('#docs-tree .err-msg')),
    sections,
  };
}

const getListSnap = () => evalExpr(`(${pageListSnapshot.toString()})()`);
const getDetailSnap = () => evalExpr(`(${pageDetailSnapshot.toString()})()`);
const getAddSnap = () => evalExpr(`(${pageAddSnapshot.toString()})()`);
const getWizSnap = () => evalExpr(`(${pageWizardSnapshot.toString()})()`);
const getDocsSnap = () => evalExpr(`(${pageDocsSnapshot.toString()})()`);

async function clickSel(selector, idx = 0) {
  await pageEval((sel, i) => {
    const els = [...document.querySelectorAll(sel)];
    const el = els[i];
    if (!el) throw new Error(`找不到元素 ${sel}[${i}]（共 ${els.length} 个）`);
    el.click();
  }, selector, idx);
}
async function clickButtonText(scopeSelector, want) {
  await pageEval((scope, text) => {
    const root = document.querySelector(scope) || document;
    const el = [...root.querySelectorAll('button')].find((b) => b.textContent.trim() === text);
    if (!el) throw new Error(`找不到按钮：${text}`);
    el.click();
  }, scopeSelector, want);
}
async function setInput(selector, value) {
  await pageEval((sel, val) => {
    const el = document.querySelector(sel);
    if (!el) throw new Error(`找不到输入框 ${sel}`);
    const proto = el.tagName === 'TEXTAREA' ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
    const setter = Object.getOwnPropertyDescriptor(proto, 'value').set;
    setter.call(el, val);
    el.dispatchEvent(new Event('input', { bubbles: true }));
    return true;
  }, selector, value);
}
async function getToasts() {
  return pageEval(() => [...document.querySelectorAll('.toast')].map((t) => ({
    cls: t.className.trim(),
    text: t.querySelector('.toast-text') ? t.querySelector('.toast-text').textContent.trim() : '',
  })));
}
async function toastCount(text) {
  return pageEval((want) => [...document.querySelectorAll('.toast .toast-text')].filter((x) => x.textContent.trim() === want).length, text);
}
async function waitNewToast(text, cls, beforeCount, timeout = DEFAULT_WAIT_MS) {
  await waitFor((want, c, n) => [...document.querySelectorAll('.toast')].filter((t) => t.querySelector('.toast-text') && t.querySelector('.toast-text').textContent.trim() === want && (!c || t.classList.contains(c))).length > n, [text, cls, beforeCount], `toast「${text}」`, timeout);
}

async function navigateUrl(url) {
  await pageEval(() => { window.__verifyOldNav = true; }).catch(() => {});
  await cdp.send('Page.navigate', { url });
  await waitFor((prefix) => !window.__verifyOldNav && document.readyState === 'complete' && location.href.startsWith(prefix), [baseUrl], `导航 ${url}`, 15000);
}
async function gotoSettings() {
  await pageEval(() => { location.hash = '#/settings'; });
  await waitFor(() => !!document.querySelector('#view-settings'), [], '设置视图');
}
async function gotoList() {
  await pageEval(() => { if (location.hash !== '#/' && location.hash !== '') location.hash = '#/'; });
  await waitFor(() => !!document.querySelector('#view-list') && !!document.querySelector('#cards'), [], '列表视图');
}
async function gotoDetail(id) {
  await pageEval((pid) => { location.hash = `#/project/${pid}`; }, id);
  await waitFor(() => !!document.querySelector('#view-detail') && !!document.querySelector('.project-head'), [], '详情视图');
}
async function gotoAdd() {
  await pageEval(() => { if (location.hash !== '#/add') location.hash = '#/add'; });
  await waitFor(() => !!document.querySelector('#view-add'), [], '添加视图');
}
async function gotoAddManual() {
  await gotoAdd();
  await clickSel('.mode-card', 0);
  await waitFor(() => !!document.querySelector('#add-manual .add-form'), [], '手动添加表单');
}
async function gotoAddWizard() {
  await gotoAdd();
  await clickSel('.mode-card', 1);
  await waitFor(() => !!document.querySelector('#add-wizard .wizard-flow'), [], '孵化向导表单');
}

async function shot(row, slug, desc, scrollSel = null) {
  try {
    if (scrollSel) {
      await pageEval((sel) => { const el = document.querySelector(sel); if (el) el.scrollIntoView({ block: 'start' }); }, scrollSel);
    }
    await sleep(120);
    const r = await cdp.send('Page.captureScreenshot', { format: 'png' });
    fs.mkdirSync(SHOTS_DIR, { recursive: true });
    const file = `${row}-${slug}.png`;
    fs.writeFileSync(path.join(SHOTS_DIR, file), Buffer.from(r.data, 'base64'));
    ok(row, `截图 ${file}（${desc}）`);
  } catch (e) {
    fail(row, `截图 ${slug}（${desc}）`, e && e.message ? e.message : String(e), '成功');
  }
}
async function keydownEscape() {
  await cdp.send('Input.dispatchKeyEvent', { type: 'keyDown', key: 'Escape', code: 'Escape', windowsVirtualKeyCode: 27, nativeVirtualKeyCode: 27 });
  await cdp.send('Input.dispatchKeyEvent', { type: 'keyUp', key: 'Escape', code: 'Escape', windowsVirtualKeyCode: 27, nativeVirtualKeyCode: 27 });
}

async function scenario(row, fn) {
  try { await fn(); } catch (e) {
    fail(row, '执行异常', e && e.message ? e.message : String(e), '无异常');
  } finally {
    detectMode = 'off';
    patchFailText = null;
    releaseHeld();
  }
}

// ---- 夹具 ----
let FA = null; let FB = null; let FC = null; let FD = null; let FE = null; let FF = null;

async function incubate(name, opts = {}) {
  const res = await httpJson('POST', '/api/projects/wizard', {
    name, title: name, parentDir: fixturesDir, idea: '', note: name, stacks: [],
  });
  if (res.status !== 200 || !res.data || !res.data.ok) {
    throw new Error(`夹具孵化失败（${name}）：${JSON.stringify(res.data)}`);
  }
  const entry = res.data.project;
  const rootAbs = path.resolve(entry.root).toLowerCase();
  const fixAbs = path.resolve(fixturesDir).toLowerCase();
  if (!rootAbs.startsWith(fixAbs + path.sep)) throw new Error(`夹具不落在隔离目录（${name}）：${entry.root}`);
  if (opts.license) fs.writeFileSync(path.join(entry.root, 'LICENSE'), LICENSE_PLACEHOLDER, 'utf8');
  if (opts.pkg) fs.writeFileSync(path.join(entry.root, 'package.json'), JSON.stringify({ license: 'Apache-2.0' }) + '\n', 'utf8');
  if (opts.unregister) {
    const del = await httpJson('DELETE', `/api/projects/${entry.id}`);
    if (del.status !== 200 || !del.data || !del.data.ok) throw new Error(`夹具摘登记失败（${name}）：${JSON.stringify(del.data)}`);
  }
  return { id: entry.id, root: entry.root, name };
}
async function projectEntryByRoot(root) {
  const r = await httpJson('GET', '/api/projects');
  return (r.data && r.data.projects ? r.data.projects : []).find((p) => p.root === root) || null;
}
async function overviewRow(root) {
  const r = await httpJson('GET', '/api/overview');
  return (r.data && r.data.projects ? r.data.projects : []).find((p) => p.root === root) || null;
}
function cardOf(listSnap, root) {
  return listSnap.cards.find((c) => c.root === root) || null;
}
function registryEntries() {
  try { return JSON.parse(fs.readFileSync(path.join(homeDir, '.ai-project-engine', 'projects.json'), 'utf8')).projects || []; } catch { return []; }
}

// ---- 主流程 ----
async function main() {
  bumpWatchdog();
  if (!fs.existsSync(DIST_INDEX)) {
    console.error('先 cd engine/gui && npm run build（engine/gui/www-dist/index.html 不存在）');
    process.exit(1);
  }
  fs.rmSync(SHOTS_DIR, { recursive: true, force: true });
  fs.mkdirSync(SHOTS_DIR, { recursive: true });

  tmpRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-os-verify-'));
  homeDir = path.join(tmpRoot, 'home');
  fixturesDir = path.join(tmpRoot, 'fixtures');
  edgeProfileDir = path.join(tmpRoot, 'edge-profile');
  fs.mkdirSync(path.join(homeDir, '.ai-project-engine'), { recursive: true });
  fs.mkdirSync(fixturesDir, { recursive: true });
  fs.mkdirSync(edgeProfileDir, { recursive: true });
  fs.writeFileSync(path.join(homeDir, '.ai-project-engine', 'settings.json'), JSON.stringify({ onboarded: true, lang: 'zh-CN' }), 'utf8');

  // 启动隔离临时实例（--port 0，系统分配）
  serverChild = spawn(process.execPath, [path.join(REPO_ROOT, 'engine', 'gui', 'server.js'), '--port', '0'], {
    cwd: path.join(REPO_ROOT, 'engine', 'gui'),
    env: { ...process.env, USERPROFILE: homeDir, HOME: homeDir },
    stdio: ['ignore', 'pipe', 'pipe'],
  });
  serverChild.stdout.on('data', (d) => { serverLog += d.toString(); });
  serverChild.stderr.on('data', (d) => { serverLog += d.toString(); });
  const portDeadline = Date.now() + 15000;
  while (Date.now() < portDeadline) {
    if (childExited(serverChild)) {
      fail('OSV-01', '临时实例启动', `提前退出：${serverLog.slice(-500)}`, '正常监听');
      return;
    }
    port = netstatListeningPortByPid(serverChild.pid);
    if (port) break;
    await sleep(150);
  }
  if (!port) {
    fail('OSV-01', '临时实例监听端口查询', `15 秒内未查到监听端口（PID ${serverChild.pid}）`, '端口 > 0 且 ≠ 47730');
    return;
  }
  if (port === FORBIDDEN_PORT) {
    fail('OSV-01', '临时实例端口不能是 47730', port, '≠ 47730');
    return;
  }
  baseUrl = `http://127.0.0.1:${port}`;

  // 夹具：F-A / F-B / F-C 已登记；F-D / F-E 孵化后摘登记
  FA = await incubate(FIX_NAMES.fa, { license: true });
  FB = await incubate(FIX_NAMES.fb, { pkg: true });
  FC = await incubate(FIX_NAMES.fc);
  FD = await incubate(FIX_NAMES.fd, { license: true, unregister: true });
  FE = await incubate(FIX_NAMES.fe, { unregister: true });
  for (const f of [FA, FB, FC]) {
    const row = await overviewRow(f.root);
    if (!row || !row.openSource) throw new Error(`夹具总览行缺少 openSource（${f.name}）`);
  }
  for (const f of [FD, FE]) {
    if (await projectEntryByRoot(f.root)) throw new Error(`夹具应已摘掉登记（${f.name}）`);
  }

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
      const list = await (await fetch(`http://127.0.0.1:${debugPort}/json/list`)).json();
      const pages = list.filter((t) => t.type === 'page');
      // 按 URL 选页面目标，不取「第一个 page」（全新 profile 下 Edge 自带后台页）
      target = pages.find((t) => t.url === 'about:blank' || t.url.startsWith(baseUrl)) || null;
      if (target && target.webSocketDebuggerUrl) break;
    } catch { /* retry */ }
    await sleep(150);
  }
  if (!target || !target.webSocketDebuggerUrl) throw new Error('没找到 URL 为 about:blank 或实例地址的 page 目标');
  cdp = new Cdp(target.webSocketDebuggerUrl);
  await cdp.connect();
  cdp.on((method, params) => {
    if (method === 'Fetch.requestPaused') return handleFetchPaused(params);
    if (method === 'Runtime.exceptionThrown') {
      const d = params.exceptionDetails || {};
      pageExceptions.push({ text: d.text || 'exception', url: d.url || '' });
    }
    return undefined;
  });
  await cdp.send('Page.enable');
  await cdp.send('Runtime.enable');
  await cdp.send('Fetch.enable', {
    patterns: [
      { urlPattern: '*/api/projects/detect-open-source*', requestStage: 'Response' },
      { urlPattern: '*/api/projects/*', requestStage: 'Request' },
    ],
  });
  await navigateUrl(baseUrl + '/');

  // ---- OSV-01 就绪 ----
  await scenario('OSV-01', async () => {
    check('OSV-01', '临时实例端口不是 47730', port !== FORBIDDEN_PORT && port > 0, true);
    const st = await httpJson('GET', '/api/settings');
    check('OSV-01', 'GET /api/settings 响应里的 settings.ok 为真', !!(st.data && st.data.settings && st.data.settings.ok), true);
    await waitFor((prefix) => document.readyState === 'complete' && location.href.startsWith(prefix), [baseUrl], '页面 URL 以实例地址开头');
    const pageInfo = await pageEval(() => ({ href: location.href, title: document.title }));
    check('OSV-01', '页面 URL 以实例地址开头', pageInfo.href.startsWith(baseUrl), true);
    check('OSV-01', 'document.title 以 gui.app.title 开头', typeof pageInfo.title === 'string' && pageInfo.title.startsWith(zhCN['gui.app.title']), true);
    await waitFor(() => !!document.querySelector('#view-list') && document.querySelectorAll('#cards .card').length >= 3, [], '列表视图出现三张夹具卡');
    await shot('OSV-01', 'list-ready', '实例与页面就绪');
  });

  // ---- OSV-02 列表卡：许可证文件识别 + 无信号 ----
  await scenario('OSV-02', async () => {
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FA.root) && !!cardOf(s, FC.root), '列表夹具卡加载');
    const a = cardOf(list, FA.root);
    const c = cardOf(list, FC.root);
    check('OSV-02', 'F-A 卡片有 .os-chip', !!(a && a.osChip), true);
    check('OSV-02', 'F-A .os-chip 文字 = gui.list.osChip', a && a.osChip ? a.osChip.text : null, zhCN['gui.list.osChip']);
    check('OSV-02', 'F-A .os-chip title = gui.list.osTipFile 代入 LICENSE', a && a.osChip ? a.osChip.title : null, tIn('zh-CN', 'gui.list.osTipFile', { n1: 'LICENSE' }));
    check('OSV-02', 'F-A .os-chip 类 = chip plain os-chip', a && a.osChip ? a.osChip.cls : null, 'chip plain os-chip');
    check('OSV-02', 'F-C 卡片没有 .os-chip', !!(c && c.osChip), false);
    await shot('OSV-02', 'list-chips', '列表卡开源芯片（许可证文件 / 无信号）');
  });

  // ---- OSV-03 列表卡：package.json 识别 ----
  await scenario('OSV-03', async () => {
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FB.root), 'F-B 卡片加载');
    const b = cardOf(list, FB.root);
    check('OSV-03', 'F-B .os-chip title = gui.list.osTipPkg 代入 Apache-2.0', b && b.osChip ? b.osChip.title : null, tIn('zh-CN', 'gui.list.osTipPkg', { n1: 'Apache-2.0' }));
    await shot('OSV-03', 'list-pkg-chip', '列表卡 package.json 开源芯片');
  });

  // ---- OSV-04 详情页头芯片 ----
  await scenario('OSV-04', async () => {
    await gotoSettings(); // 借设置页离开列表后，再从路由进入详情
    await gotoDetail(FA.id);
    const d = await waitSnap(getDetailSnap, (s) => s.exists && s.headExists && !!s.osChip, '详情页头芯片加载');
    check('OSV-04', '详情页头 .project-head .os-chip 存在', !!(d.osChip), true);
    check('OSV-04', '详情页头 .os-chip 文字 = gui.list.osChip', d.osChip ? d.osChip.text : null, zhCN['gui.list.osChip']);
    check('OSV-04', '详情页头 .os-chip title 与列表卡一致', d.osChip ? d.osChip.title : null, tIn('zh-CN', 'gui.list.osTipFile', { n1: 'LICENSE' }));
    await shot('OSV-04', 'detail-head-chip', '详情页头开源芯片', '.project-head');
  });

  // ---- OSV-05 打开开源标注面板 ----
  await scenario('OSV-05', async () => {
    await clickSel('#detail-os-btn');
    const d = await waitSnap(getDetailSnap, (s) => s.exists && !!s.panel, '开源标注面板展开');
    check('OSV-05', '#detail-os-edit 在档', !!(d.panel), true);
    check('OSV-05', '面板 role=radiogroup 且 aria-label = gui.detail.osBtn', [d.panel && d.panel.role, d.panel && d.panel.ariaLabel], ['radiogroup', zhCN['gui.detail.osBtn']]);
    check('OSV-05', '三个单选在档（auto/open/closed）', [!!d.radios.auto, !!d.radios.open, !!d.radios.closed], [true, true, true]);
    check('OSV-05', '选中「自动识别」', [d.radios.auto && d.radios.auto.checked, d.radios.open && d.radios.open.checked, d.radios.closed && d.radios.closed.checked], [true, false, false]);
    check('OSV-05', '#detail-os-state = gui.detail.osStateAutoOpen 代入 LICENSE', d.state ? d.state.text : null, tIn('zh-CN', 'gui.detail.osStateAutoOpen', { n1: 'LICENSE' }));
    check('OSV-05', '面板保存/取消文案沿用既有键', [d.save && d.save.text, d.cancel && d.cancel.text], [zhCN['gui.common.save'], zhCN['gui.confirm.cancel']]);
    await shot('OSV-05', 'detail-os-panel', '详情页头开源标注面板', '.project-head');
  });

  // ---- OSV-06 手动标不开源 ----
  await scenario('OSV-06', async () => {
    const toastBefore = await toastCount(zhCN['gui.detail.osSaved']);
    await clickSel('#detail-os-closed');
    await clickSel('#detail-os-save');
    await waitNewToast(zhCN['gui.detail.osSaved'], 'success', toastBefore);
    const d = await waitSnap(getDetailSnap, (s) => s.exists && !s.panel && !s.osChip && s.btn && s.btn.text === zhCN['gui.detail.osBtnManual'], '保存为手动不开源后的详情态');
    check('OSV-06', '保存后提示 = gui.detail.osSaved', (await getToasts()).some((t) => t.text === zhCN['gui.detail.osSaved']), true);
    check('OSV-06', '面板收起', !!(d.panel), false);
    check('OSV-06', '芯片消失', !!(d.osChip), false);
    check('OSV-06', '钮文字 = gui.detail.osBtnManual', d.btn ? d.btn.text : null, zhCN['gui.detail.osBtnManual']);
    const row = await overviewRow(FA.root);
    check('OSV-06', '回读总览 isOpen 为假、来源 manual', row && row.openSource ? { isOpen: row.openSource.isOpen, source: row.openSource.source } : null, { isOpen: false, source: 'manual' });
    const reg = registryEntries().find((p) => p.id === FA.id);
    check('OSV-06', 'projects.json 里该条目 openSource 为 false', reg ? reg.openSource : null, false);
    await shot('OSV-06', 'detail-manual-closed', '手动标不开源后');
  });

  // ---- OSV-07 改回自动识别 ----
  await scenario('OSV-07', async () => {
    await clickSel('#detail-os-btn');
    const opened = await waitSnap(getDetailSnap, (s) => !!s.panel && !!s.radios.closed, '面板打开且选中不开源');
    check('OSV-07', '手动不开源打开面板时预选「不开源」', [opened.radios.auto && opened.radios.auto.checked, opened.radios.closed && opened.radios.closed.checked], [false, true]);
    const toastBefore = await toastCount(zhCN['gui.detail.osSaved']);
    await clickSel('#detail-os-auto');
    await clickSel('#detail-os-save');
    await waitNewToast(zhCN['gui.detail.osSaved'], 'success', toastBefore);
    const d = await waitSnap(getDetailSnap, (s) => s.exists && !s.panel && !!s.osChip && s.btn && s.btn.text === zhCN['gui.detail.osBtn'], '改回自动识别后的详情态');
    check('OSV-07', '芯片回来且文字正确', d.osChip ? d.osChip.text : null, zhCN['gui.list.osChip']);
    check('OSV-07', '芯片 title = gui.list.osTipFile 代入 LICENSE', d.osChip ? d.osChip.title : null, tIn('zh-CN', 'gui.list.osTipFile', { n1: 'LICENSE' }));
    check('OSV-07', '钮文字 = gui.detail.osBtn', d.btn ? d.btn.text : null, zhCN['gui.detail.osBtn']);
    const row = await overviewRow(FA.root);
    check('OSV-07', '回读来源 license-file', row && row.openSource ? row.openSource.source : null, 'license-file');
    const reg = registryEntries().find((p) => p.id === FA.id);
    check('OSV-07', '登记表文件里该条目不再有 openSource', reg ? ('openSource' in reg) : 'missing-entry', false);
    await shot('OSV-07', 'detail-auto-restored', '改回自动识别后');
  });

  // ---- OSV-08 取消不保存 ----
  await scenario('OSV-08', async () => {
    await clickSel('#detail-os-btn');
    await waitSnap(getDetailSnap, (s) => !!s.panel && s.radios.auto && s.radios.auto.checked, '面板打开选中自动识别');
    await clickSel('#detail-os-closed');
    await waitSnap(getDetailSnap, (s) => !!s.panel && s.radios.closed && s.radios.closed.checked, '改选不开源');
    await shot('OSV-08', 'cancel-no-save', '改单选后取消不保存（点击前）', '.project-head');
    await clickSel('#detail-os-cancel');
    await waitSnap(getDetailSnap, (s) => !s.panel, '取消后面板收起');
    const row = await overviewRow(FA.root);
    check('OSV-08', '取消后回读不变（仍为自动识别开源）', row && row.openSource ? { isOpen: row.openSource.isOpen, source: row.openSource.source } : null, { isOpen: true, source: 'license-file' });
    const reg = registryEntries().find((p) => p.id === FA.id);
    check('OSV-08', '取消后登记表条目仍无 openSource', reg ? ('openSource' in reg) : 'missing-entry', false);
  });

  // ---- OSV-09 保存失败 ----
  await scenario('OSV-09', async () => {
    await clickSel('#detail-os-btn');
    await waitSnap(getDetailSnap, (s) => !!s.panel && s.radios.auto && s.radios.auto.checked, '面板打开');
    await clickSel('#detail-os-closed');
    patchFailText = 'verify-patch-rejected';
    const expected = tIn('zh-CN', 'gui.detail.osFailed', { n1: patchFailText });
    const before = await toastCount(expected);
    await clickSel('#detail-os-save');
    await waitNewToast(expected, 'error', before);
    const d = await waitSnap(getDetailSnap, (s) => !!s.panel && s.state, '保存失败面板保持展开');
    check('OSV-09', '提示 = gui.detail.osFailed 代入服务端短句', (await getToasts()).some((t) => t.cls.includes('error') && t.text === expected), true);
    check('OSV-09', '面板保持展开', !!(d.panel), true);
    check('OSV-09', '保存失败后按钮恢复可用', [d.save && d.save.disabled, d.cancel && d.cancel.disabled], [false, false]);
    const row = await overviewRow(FA.root);
    check('OSV-09', '保存失败未改动服务端状态', row && row.openSource ? { isOpen: row.openSource.isOpen, source: row.openSource.source } : null, { isOpen: true, source: 'license-file' });
    await shot('OSV-09', 'save-failed', '保存失败提示与面板保持展开');
    patchFailText = null;
    await clickSel('#detail-os-cancel');
    await waitSnap(getDetailSnap, (s) => !s.panel, '关闭面板');
  });

  // ---- OSV-10 添加表单预勾：许可证文件 ----
  await scenario('OSV-10', async () => {
    await gotoAddManual();
    await setInput('#add-manual .root-input-wrap input', FD.root);
    const a = await waitSnap(getAddSnap, (s) => s.manualExists && !!s.check && s.check.checked && !!s.hint && s.hint.text === tIn('zh-CN', 'gui.add.osHintFile', { n1: 'LICENSE' }), 'F-D 预勾与说明行');
    check('OSV-10', 'F-D 复选框已勾上', a.check ? a.check.checked : null, true);
    check('OSV-10', '#add-os-hint = gui.add.osHintFile 代入 LICENSE', a.hint ? a.hint.text : null, tIn('zh-CN', 'gui.add.osHintFile', { n1: 'LICENSE' }));
    check('OSV-10', '说明行用 .muted 灰色样式', a.hint ? a.hint.cls.includes('muted') : false, true);
    await shot('OSV-10', 'add-prefill-file', '添加表单预勾（许可证文件）', '#add-manual');
  });

  // ---- OSV-11 添加表单预勾：无信号 ----
  await scenario('OSV-11', async () => {
    await setInput('#add-manual .root-input-wrap input', FE.root);
    const a = await waitSnap(getAddSnap, (s) => s.manualExists && !!s.check && !s.check.checked && !!s.hint && s.hint.text === zhCN['gui.add.osHintNone'], 'F-E 未勾与说明行');
    check('OSV-11', 'F-E 复选框未勾', a.check ? a.check.checked : null, false);
    check('OSV-11', '#add-os-hint = gui.add.osHintNone', a.hint ? a.hint.text : null, zhCN['gui.add.osHintNone']);
    await shot('OSV-11', 'add-no-signal', '添加表单预勾（无信号）', '#add-manual');
  });

  // ---- OSV-12 识别中（拖住识别请求）----
  await scenario('OSV-12', async () => {
    detectMode = 'hold';
    const pausedBefore = detectPausedCount;
    await setInput('#add-manual .root-input-wrap input', FD.root);
    await waitLocal(() => detectPausedCount > pausedBefore, '识别请求被拖住');
    const a = await waitSnap(getAddSnap, (s) => s.manualExists && !!s.check && !!s.hint && s.hint.text === zhCN['gui.add.osDetecting'], '识别中状态');
    check('OSV-12', '#add-os-hint = gui.add.osDetecting', a.hint ? a.hint.text : null, zhCN['gui.add.osDetecting']);
    check('OSV-12', '识别中复选框未勾且可点', [a.check ? a.check.checked : null, a.check ? a.check.disabled : null], [false, false]);
    await shot('OSV-12', 'add-detecting', '添加表单识别中', '#add-manual');
    detectMode = 'off';
    releaseHeld();
    const final = await waitSnap(getAddSnap, (s) => !!s.check && s.check.checked && !!s.hint && s.hint.text === tIn('zh-CN', 'gui.add.osHintFile', { n1: 'LICENSE' }), '放行后变成预勾终态');
    check('OSV-12', '放行后变成 OSV-10 的终态', [final.check ? final.check.checked : null, final.hint ? final.hint.text : null], [true, tIn('zh-CN', 'gui.add.osHintFile', { n1: 'LICENSE' })]);
  });

  // ---- OSV-13 识别失败（Fetch 500 改写）----
  await scenario('OSV-13', async () => {
    detectMode = 'error500';
    detectErrorText = 'verify-detect-down';
    await setInput('#add-manual .root-input-wrap input', FE.root);
    const want = tIn('zh-CN', 'gui.add.osHintFailed', { n1: detectErrorText });
    const a = await waitSnap(getAddSnap, (s) => s.manualExists && !!s.check && !!s.hint && s.hint.text === want, '识别失败状态');
    check('OSV-13', '#add-os-hint = gui.add.osHintFailed 代入短句', a.hint ? a.hint.text : null, want);
    check('OSV-13', '识别失败复选框未勾且可点', [a.check ? a.check.checked : null, a.check ? a.check.disabled : null], [false, false]);
    await shot('OSV-13', 'add-detect-failed', '添加表单识别失败', '#add-manual');
    detectMode = 'off';
  });

  // ---- OSV-14 不改预勾直接提交 ----
  await scenario('OSV-14', async () => {
    await setInput('#add-manual .root-input-wrap input', FD.root);
    await waitSnap(getAddSnap, (s) => !!s.check && s.check.checked && !!s.hint && s.hint.text === tIn('zh-CN', 'gui.add.osHintFile', { n1: 'LICENSE' }), 'F-D 重新预勾');
    check('OSV-14', '提交前 F-D 不在登记表里', !(await projectEntryByRoot(FD.root)), true);
    await clickSel('#add-manual .add-actions button[type="submit"]');
    await waitFor(() => location.hash === '#/' && !!document.querySelector('#view-list'), [], '提交后回列表');
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FD.root), 'F-D 卡片出现');
    const card = cardOf(list, FD.root);
    check('OSV-14', 'F-D 卡片有 .os-chip', !!(card && card.osChip), true);
    check('OSV-14', '卡片芯片文字/title 正确', card && card.osChip ? [card.osChip.text, card.osChip.title] : null, [zhCN['gui.list.osChip'], tIn('zh-CN', 'gui.list.osTipFile', { n1: 'LICENSE' })]);
    const entry = await projectEntryByRoot(FD.root);
    check('OSV-14', '登记条目没有 openSource 键', !!entry && !('openSource' in entry), true);
    FD.id = entry ? entry.id : FD.id;
    await shot('OSV-14', 'add-submit-auto', '不改预勾直接提交后回列表');
  });

  // ---- OSV-15 取消预勾后提交（新登记手动不开源）----
  await scenario('OSV-15', async () => {
    const del = await httpJson('DELETE', `/api/projects/${FD.id}`);
    check('OSV-15', '先 DELETE 摘掉 F-D 的登记', del.status, 200);
    await gotoAddManual();
    await setInput('#add-manual .root-input-wrap input', FD.root);
    await waitSnap(getAddSnap, (s) => !!s.check && s.check.checked && !!s.hint && s.hint.text === tIn('zh-CN', 'gui.add.osHintFile', { n1: 'LICENSE' }), '删除登记后仍预勾');
    check('OSV-15', '重填同一路径仍预勾', true, true);
    await clickSel('#add-os-check');
    await waitSnap(getAddSnap, (s) => !!s.check && !s.check.checked, '取消预勾');
    await clickSel('#add-manual .add-actions button[type="submit"]');
    await waitFor(() => location.hash === '#/' && !!document.querySelector('#view-list'), [], '提交后回列表');
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FD.root), 'F-D 卡片出现');
    const card = cardOf(list, FD.root);
    check('OSV-15', '手动不开源卡片没有 .os-chip', !!(card && card.osChip), false);
    const entry = await projectEntryByRoot(FD.root);
    check('OSV-15', '新登记条目 openSource 为 false', entry ? entry.openSource : null, false);
    FD.id = entry ? entry.id : FD.id;
    await shot('OSV-15', 'add-manual-closed', '取消预勾提交（手动不开源）');
  });

  // ---- OSV-16 F-E 手动勾选后提交 ----
  await scenario('OSV-16', async () => {
    await gotoAddManual();
    await setInput('#add-manual .root-input-wrap input', FE.root);
    await waitSnap(getAddSnap, (s) => !!s.check && !s.check.checked && !!s.hint && s.hint.text === zhCN['gui.add.osHintNone'], 'F-E 无信号未勾');
    await clickSel('#add-os-check');
    await waitSnap(getAddSnap, (s) => !!s.check && s.check.checked, '手动勾选 F-E');
    await clickSel('#add-manual .add-actions button[type="submit"]');
    await waitFor(() => location.hash === '#/' && !!document.querySelector('#view-list'), [], '提交后回列表');
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FE.root) && !!cardOf(s, FE.root).osChip, 'F-E 卡片出现带芯片');
    const card = cardOf(list, FE.root);
    check('OSV-16', 'F-E 卡片 .os-chip 文字正确', card && card.osChip ? card.osChip.text : null, zhCN['gui.list.osChip']);
    check('OSV-16', 'F-E .os-chip title = gui.list.osTipManual', card && card.osChip ? card.osChip.title : null, zhCN['gui.list.osTipManual']);
    const entry = await projectEntryByRoot(FE.root);
    check('OSV-16', '登记条目 openSource 为 true', entry ? entry.openSource : null, true);
    FE.id = entry ? entry.id : FE.id;
    await shot('OSV-16', 'add-manual-open', '手动勾选后提交');
  });

  // ---- OSV-17 向导第 1 步开关默认 ----
  await scenario('OSV-17', async () => {
    await gotoAddWizard();
    const w = await waitSnap(getWizSnap, (s) => s.exists && !!s.check && !!s.hint, '向导第 1 步加载');
    check('OSV-17', '#wiz-os-check 在档且未勾', [!!w.check, w.check ? w.check.checked : null], [true, false]);
    check('OSV-17', '#wiz-os-hint = gui.wiz.osHint', w.hint ? w.hint.text : null, zhCN['gui.wiz.osHint']);
    check('OSV-17', '步骤条三段文字 = 现有三键', w.steps.map((x) => x.text), [zhCN['gui.wiz.stepBasic'], zhCN['gui.wiz.stepStacks'], zhCN['gui.wiz.stepPreview']]);
    await shot('OSV-17', 'wizard-step1', '向导第 1 步开源开关', '#add-wizard');
  });

  // ---- OSV-18 勾上开关变四步并进入许可证步 ----
  await scenario('OSV-18', async () => {
    await setInput('#add-wizard .wizard-body .fld-2col .wiz-field:nth-child(1) input', FIX_NAMES.ff);
    await setInput('#add-wizard .wizard-body .root-input-wrap input', fixturesDir);
    await setInput('#idea-text', '想法首行示例\n第二行');
    await waitSnap(getWizSnap, (s) => s.buttons.some((b) => b.text === zhCN['gui.wiz.next'] && !b.disabled), '下一步可用');
    await clickSel('#wiz-os-check');
    const w = await waitSnap(getWizSnap, (s) => s.steps.length === 4 && s.check && s.check.checked, '步骤条变四段');
    check('OSV-18', '步骤条变四段且文字正确', w.steps.map((x) => x.text), [zhCN['gui.wiz.stepBasic'], zhCN['gui.wiz.step2License'], zhCN['gui.wiz.step3Stacks'], zhCN['gui.wiz.step4Preview']]);
    await shot('OSV-18', 'wizard-four-steps', '勾上开关后四步步骤条', '#add-wizard');
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.next']);
    const lic = await waitSnap(getWizSnap, (s) => s.licensePanelExists, '进入许可证步');
    check('OSV-18', '点下一步进入许可证步（#wiz-license-panel 在档）', lic.licensePanelExists, true);
  });

  // ---- OSV-19 许可证步初值与版权人比对（隐私：只输出相等/不相等）----
  await scenario('OSV-19', async () => {
    const cat = await httpJson('GET', '/api/engine/catalog');
    const gitName = cat.data && typeof cat.data.gitUserName === 'string' ? cat.data.gitUserName : null;
    const expectedHolder = gitName || '';
    let equal = false;
    const deadline = Date.now() + 5000;
    while (Date.now() < deadline) {
      equal = await pageEval((want) => {
        const el = document.getElementById('wiz-copyright');
        return !!el && el.value === want;
      }, expectedHolder);
      if (equal) break;
      await sleep(80);
    }
    if (equal) ok('OSV-19', '版权人输入框初值与 catalog.gitUserName 相等');
    else fail('OSV-19', '版权人输入框初值与 catalog.gitUserName 不相等', '不相等', '相等');
    const w = await getWizSnap();
    check('OSV-19', '#wiz-license-mit 选中', [w.radios.mit && w.radios.mit.checked, w.radios.apache && w.radios.apache.checked], [true, false]);
    check('OSV-19', '许可证单选文案与说明正确', [w.licenseLabels.mit, w.licenseLabels.apache, w.licenseDescs], ['MIT', 'Apache-2.0', [zhCN['gui.wiz.licenseMitDesc'], zhCN['gui.wiz.licenseApacheDesc']]]);
    check('OSV-19', '版权人输入框 maxlength=200', w.copyright ? w.copyright.maxLength : null, '200');
    if (gitName === null) {
      check('OSV-19', 'gitUserName 为 null 时 #wiz-copyright-missing 显示 gui.wiz.gitNameMissing', w.copyrightMissing ? w.copyrightMissing.text : null, zhCN['gui.wiz.gitNameMissing']);
    } else {
      check('OSV-19', 'gitUserName 非空时不显示 #wiz-copyright-missing', !w.copyrightMissing, true);
    }
    check('OSV-19', '#wiz-tagline 为空或等于想法描述首行', ['', '想法首行示例'].includes(w.tagline ? w.tagline.value : null), true);
    check('OSV-19', '#wiz-tagline maxlength=120', w.tagline ? w.tagline.maxLength : null, '120');
    // 断言完先把版权人换成占位符，再截图（隐私规则）
    await setInput('#wiz-copyright', HOLDER);
    await waitSnap(getWizSnap, (s) => !s.copyrightErr, '占位符版权人可继续');
    await shot('OSV-19', 'license-step', '许可证步（版权人已换成占位符）', '#wiz-license-panel');
  });

  // ---- OSV-20 版权人校验 ----
  await scenario('OSV-20', async () => {
    await setInput('#wiz-copyright', '');
    const bad = await waitSnap(getWizSnap, (s) => !!s.copyrightErr && s.copyrightErr.text === zhCN['gui.wiz.holderRequired'], '清空版权人出现红字');
    const nextBad = bad.buttons.find((b) => b.text === zhCN['gui.wiz.next']);
    check('OSV-20', '#wiz-copyright-err = gui.wiz.holderRequired', bad.copyrightErr ? bad.copyrightErr.text : null, zhCN['gui.wiz.holderRequired']);
    check('OSV-20', '版权人为空时「下一步」禁用', nextBad ? nextBad.disabled : null, true);
    await shot('OSV-20', 'license-holder-error', '版权人为空校验红字与禁用下一步', '#wiz-license-panel');
    await setInput('#wiz-copyright', HOLDER);
    const good = await waitSnap(getWizSnap, (s) => !s.copyrightErr && s.buttons.some((b) => b.text === zhCN['gui.wiz.next'] && !b.disabled), '填回占位符恢复');
    const nextGood = good.buttons.find((b) => b.text === zhCN['gui.wiz.next']);
    check('OSV-20', '填回占位符后红字消失且下一步恢复可用', [!!good.copyrightErr, nextGood ? nextGood.disabled : null], [false, false]);
  });

  // ---- OSV-21 预览新增两行 ----
  await scenario('OSV-21', async () => {
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.next']);
    await waitSnap(getWizSnap, (s) => !s.licensePanelExists && s.steps.filter((x) => x.on).length === 3, '进入选栈步');
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.next']);
    const w = await waitSnap(getWizSnap, (s) => !!s.osFilesRow && !!s.osRow, '进入预览步看到新增两行');
    check('OSV-21', '#wiz-os-files 标签/值正确', [w.osFilesRow.k, w.osFilesRow.v], [zhCN['gui.wiz.osFiles'], zhCN['gui.wiz.osFilesValue']]);
    check('OSV-21', '#wiz-os-row 标签/值正确（代入 MIT 与占位符版权人）', [w.osRow.k, w.osRow.v], [zhCN['gui.wiz.osRow'], tIn('zh-CN', 'gui.wiz.osRowValue', { n1: 'MIT', n2: HOLDER })]);
    await shot('OSV-21', 'wizard-preview', '向导预览步开源两行', '#add-wizard');
  });

  // ---- OSV-22 确认创建 F-F（开源 MIT）----
  await scenario('OSV-22', async () => {
    const rootExpected = path.join(fixturesDir, FIX_NAMES.ff);
    const expectedToast = tIn('zh-CN', 'gui.wiz.created', { n1: zhCN['gui.wiz.skeletonOnly'], n2: rootExpected }) + zhCN['gui.wiz.createdOs'];
    const before = await toastCount(expectedToast);
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.confirmCreate']);
    await waitFor(() => /^#\/project\/[0-9a-f]+$/.test(location.hash) && !!document.querySelector('#view-detail .project-head'), [], '创建后跳到新项目详情', 15000);
    const id = await pageEval(() => location.hash.replace(/^#\/project\//, ''));
    const entry = (await projectEntryByRoot(rootExpected)) || (await httpJson('GET', '/api/projects')).data.projects.find((p) => p.id === id);
    if (!entry) throw new Error('创建后找不到登记条目');
    FF = { id: entry.id, root: entry.root, name: FIX_NAMES.ff };
    await waitFor((want, n) => [...document.querySelectorAll('.toast .toast-text')].filter((x) => x.textContent.trim() === want).length > n, [expectedToast, before], '创建成功提示含 createdOs');
    check('OSV-22', '跳到新项目详情且路由 id 与登记一致', id, entry.id);
    check('OSV-22', '新仓根目录落在隔离夹具目录内', path.resolve(entry.root).toLowerCase().startsWith(path.resolve(fixturesDir).toLowerCase() + path.sep), true);
    for (const f of ['LICENSE', 'CONTRIBUTING.md', 'README.md', 'RELEASING.md']) {
      check('OSV-22', `四份文件之一落盘：${f}`, fs.existsSync(path.join(entry.root, f)), true);
    }
    check('OSV-22', '没有生成 .gitignore', fs.existsSync(path.join(entry.root, '.gitignore')), false);
    const licenseText = fs.readFileSync(path.join(entry.root, 'LICENSE'), 'utf8');
    check('OSV-22', 'LICENSE 版权行含占位符版权人', /^Copyright \d{4} Example Holder$/m.test(licenseText), true);
    check('OSV-22', '登记条目无 openSource 键', !('openSource' in entry), true);
    const d = await waitSnap(getDetailSnap, (s) => s.exists && s.headExists && !!s.osChip, '新项目详情页头有开源芯片');
    check('OSV-22', '新项目详情页头 .os-chip 存在且文字/title 正确', d.osChip ? [d.osChip.text, d.osChip.title] : null, [zhCN['gui.list.osChip'], tIn('zh-CN', 'gui.list.osTipFile', { n1: 'LICENSE' })]);
    const toasts = await getToasts();
    const finalToast = toasts.some((t) => t.text === expectedToast);
    check('OSV-22', '提示 = created(骨架) 代入仓根 + gui.wiz.createdOs', finalToast, true);
    check('OSV-22', '提示末尾带 gui.wiz.createdOs', toasts.some((t) => t.text.endsWith(zhCN['gui.wiz.createdOs'])), true);
    await shot('OSV-22', 'wizard-created-os', '向导创建开源项目后详情');
  });

  // ---- OSV-23 回归：不勾开关走完向导 ----
  await scenario('OSV-23', async () => {
    const rootExpected = path.join(fixturesDir, FIX_NAMES.plain);
    const expectedToast = tIn('zh-CN', 'gui.wiz.created', { n1: zhCN['gui.wiz.skeletonOnly'], n2: rootExpected });
    await gotoAddWizard();
    const w0 = await waitSnap(getWizSnap, (s) => s.exists && !!s.check, '新向导第 1 步');
    check('OSV-23', '第 1 步开关在档且默认未勾', w0.check ? w0.check.checked : null, false);
    await setInput('#add-wizard .wizard-body .fld-2col .wiz-field:nth-child(1) input', FIX_NAMES.plain);
    await setInput('#add-wizard .wizard-body .root-input-wrap input', fixturesDir);
    await waitSnap(getWizSnap, (s) => s.buttons.some((b) => b.text === zhCN['gui.wiz.next'] && !b.disabled), '下一步可用');
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.next']);
    await waitSnap(getWizSnap, (s) => s.steps.filter((x) => x.on).length === 2 && !s.licensePanelExists, '进入选栈步');
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.next']);
    const wPrev = await waitSnap(getWizSnap, (s) => s.steps.filter((x) => x.on).length === 3 && s.buttons.some((b) => b.text === zhCN['gui.wiz.confirmCreate']), '进入预览步');
    check('OSV-23', '不勾开关时预览没有开源两行、步骤仍三段', [!!wPrev.osFilesRow, !!wPrev.osRow, wPrev.steps.length], [false, false, 3]);
    const before = await toastCount(expectedToast);
    await clickButtonText('#add-wizard .modal-foot', zhCN['gui.wiz.confirmCreate']);
    await waitFor(() => /^#\/project\/[0-9a-f]+$/.test(location.hash) && !!document.querySelector('#view-detail .project-head'), [], '创建后跳到新项目详情', 15000);
    await waitFor((want, n) => [...document.querySelectorAll('.toast .toast-text')].filter((x) => x.textContent.trim() === want).length > n, [expectedToast, before], '不勾开关创建成功提示');
    for (const f of ['LICENSE', 'CONTRIBUTING.md', 'README.md', 'RELEASING.md']) {
      check('OSV-23', `回归：四份开源文件都不存在（${f}）`, fs.existsSync(path.join(rootExpected, f)), false);
    }
    const toasts = await getToasts();
    const plainToasts = toasts.filter((t) => t.text.includes(FIX_NAMES.plain)).map((t) => t.text);
    check('OSV-23', '提示 = created(骨架) 且不含 gui.wiz.createdOs', [plainToasts, plainToasts.some((x) => x.includes(zhCN['gui.wiz.createdOs']))], [[expectedToast], false]);
    await shot('OSV-23', 'wizard-plain', '不勾开关孵化后详情');
  });

  // ---- OSV-24 切 en ----
  await scenario('OSV-24', async () => {
    const put = await httpJson('PUT', '/api/settings', { lang: 'en' });
    check('OSV-24', 'PUT /api/settings {lang:"en"} 成功', put.status, 200);
    await navigateUrl(baseUrl + '/');
    await waitFor(() => !!document.querySelector('#view-list') && !!document.querySelector('#cards'), [], 'en 列表视图');
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FA.root) && !!cardOf(s, FA.root).osChip && cardOf(s, FA.root).osChip.text === en['gui.list.osChip'], 'en 列表芯片');
    const card = cardOf(list, FA.root);
    check('OSV-24', 'en 卡片芯片文字 = en gui.list.osChip', card && card.osChip ? card.osChip.text : null, en['gui.list.osChip']);
    await gotoDetail(FA.id);
    await waitSnap(getDetailSnap, (s) => s.exists && s.headExists, 'en 详情视图');
    await clickSel('#detail-os-btn');
    const d = await waitSnap(getDetailSnap, (s) => !!s.panel && !!s.radios.auto, 'en 标注面板');
    const labels = { auto: d.radios.auto.label, open: d.radios.open.label, closed: d.radios.closed.label };
    const stateText = d.state ? d.state.text : null;
    check('OSV-24', 'en 面板三个单选文字 = en 值', labels, { auto: en['gui.detail.osOptAuto'], open: en['gui.detail.osOptOpen'], closed: en['gui.detail.osOptClosed'] });
    check('OSV-24', 'en 状态说明行 = en osStateAutoOpen 代入 LICENSE', stateText, tIn('en', 'gui.detail.osStateAutoOpen', { n1: 'LICENSE' }));
    check('OSV-24', 'en 单选与说明行不含中文', [CJK.test(labels.auto), CJK.test(labels.open), CJK.test(labels.closed), CJK.test(stateText)].every((x) => !x), true);
    check('OSV-24', 'en 钮文字与面板 aria-label 正确', [d.btn && d.btn.text, d.panel && d.panel.ariaLabel], [en['gui.detail.osBtn'], en['gui.detail.osBtn']]);
    await shot('OSV-24', 'en-detail-panel', '切 en 后详情页开源标注面板', '.project-head');
    await clickSel('#detail-os-cancel');
    const restore = await httpJson('PUT', '/api/settings', { lang: 'zh-CN' });
    check('OSV-24', '验完切回中文', restore.status, 200);
    await navigateUrl(baseUrl + '/');
    await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FA.root) && !!cardOf(s, FA.root).osChip && cardOf(s, FA.root).osChip.text === zhCN['gui.list.osChip'], '切回中文列表');
  });

  // ---- OSV-25 不可读行 ----
  await scenario('OSV-25', async () => {
    const moved = path.join(fixturesDir, `${FIX_NAMES.fb}-moved`);
    const exceptionsBefore = pageExceptions.length;
    try {
      fs.renameSync(FB.root, moved);
      await clickSel('#refresh-all');
      const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FB.root) && cardOf(s, FB.root).chips.some((c) => c.text === zhCN['gui.list.unreadable']), 'F-B 变为不可读行');
      const card = cardOf(list, FB.root);
      check('OSV-25', '不可读卡片只有「不可读」芯片', card ? card.chips.map((c) => c.text) : null, [zhCN['gui.list.unreadable']]);
      check('OSV-25', '不可读卡片没有 .os-chip', !!(card && card.osChip), false);
      check('OSV-25', '刷新后页面没有抛出异常', pageExceptions.length === exceptionsBefore, true);
      await shot('OSV-25', 'list-unreadable', 'F-B 目录移走后的不可读行');
    } finally {
      if (fs.existsSync(moved)) fs.renameSync(moved, FB.root);
    }
    await clickSel('#refresh-all');
    const restored = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FB.root) && !!cardOf(s, FB.root).osChip, '还原 F-B 后卡片恢复');
    const card = cardOf(restored, FB.root);
    check('OSV-25', '还原后卡片恢复开源芯片', card && card.osChip ? card.osChip.title : null, tIn('zh-CN', 'gui.list.osTipPkg', { n1: 'Apache-2.0' }));
  });

  // ---- OSV-26 已登记路径再提交 ----
  await scenario('OSV-26', async () => {
    const pre = await projectEntryByRoot(FE.root);
    check('OSV-26', 'F-E 已在登记表里且 openSource 为 true', pre ? pre.openSource : null, true);
    await gotoAddManual();
    await setInput('#add-manual .root-input-wrap input', FE.root);
    const a = await waitSnap(getAddSnap, (s) => !!s.check && !s.check.checked && !!s.hint && s.hint.text === zhCN['gui.add.osHintNone'], '已登记 F-E 识别无信号未勾');
    check('OSV-26', 'F-E 识别无信号、复选框未勾（没改）', [a.check ? a.check.checked : null, a.hint ? a.hint.text : null], [false, zhCN['gui.add.osHintNone']]);
    await clickSel('#add-manual .add-actions button[type="submit"]');
    await waitFor(() => location.hash === '#/' && !!document.querySelector('#view-list'), [], '提交后回列表');
    const list = await waitSnap(getListSnap, (s) => s.exists && !!cardOf(s, FE.root) && !!cardOf(s, FE.root).osChip, 'F-E 卡片出现');
    const card = cardOf(list, FE.root);
    const entry = await projectEntryByRoot(FE.root);
    check('OSV-26', '已存在条目 openSource 仍为 true（未被冲掉）', entry ? entry.openSource : null, true);
    check('OSV-26', '卡片芯片 title = gui.list.osTipManual', card && card.osChip ? card.osChip.title : null, zhCN['gui.list.osTipManual']);
    await shot('OSV-26', 'add-existing-keeps-manual', '已登记路径再提交后仍保留手动开源');
  });

  // ---- OSV-27 文档树 ----
  await scenario('OSV-27', async () => {
    let ffId = FF ? FF.id : null;
    if (!ffId) {
      // 兜底夹具：文档树属服务端行为（D-OS-26），前端未改时也应有可验的项目
      const fallbackName = 'osv-docs-f';
      const fallbackRoot = path.join(fixturesDir, fallbackName);
      let entry = await projectEntryByRoot(fallbackRoot);
      if (!entry) {
        const w = await httpJson('POST', '/api/projects/wizard', {
          name: fallbackName, title: fallbackName, parentDir: fixturesDir, idea: '', note: fallbackName, stacks: [],
          openSource: true, license: 'MIT', copyrightHolder: HOLDER, tagline: '',
        });
        if (w.status !== 200 || !w.data || !w.data.ok) throw new Error(`OSV-27 兜底夹具创建失败：${JSON.stringify(w.data)}`);
        entry = w.data.project;
      }
      ffId = entry.id;
    }
    const apiDocs = await httpJson('GET', `/api/projects/${ffId}/docs`);
    const sections = (apiDocs.data && apiDocs.data.result && apiDocs.data.result.sections) || [];
    check('OSV-27', '回读 docs 至少有第一节', sections.length >= 1, true);
    await gotoList();
    if (!FF) {
      // 兜底夹具是页面加载后经接口建的，整页重载让列表 store 拿到它
      await navigateUrl(baseUrl + '/');
      await waitSnap(getListSnap, (s) => s.exists && s.cards.length > 0, '重载后列表就绪');
    }
    await gotoDetail(ffId);
    const snap = await waitSnap(getDocsSnap, (s) => s.exists && s.sections.length >= 1 && s.sections[0].items.length > 0, '文档树加载');
    check('OSV-27', '第一个 .tree-head 文字 = 回读 sections[0].title', snap.sections[0].head, sections[0] ? sections[0].title : null);
    check('OSV-27', '第一个 .tree-section 的 .tree-item 恰是四个（title 属性 = 路径，次序如此）', snap.sections[0].items.map((x) => x.title), ['README.md', 'CLAUDE.md', 'CONTRIBUTING.md', 'RELEASING.md']);
    check('OSV-27', '回读里别的节都不含 README.md', sections.slice(1).every((s) => !(Array.isArray(s.files) ? s.files : []).includes('README.md')), true);
    await shot('OSV-27', 'docs-tree', '分叉文档树第一节项目文档（根目录）', '#docs-sec');
  });

  // 截图留档自检（每个场景至少一张，文件名带行号）
  const shotFiles = fs.existsSync(SHOTS_DIR) ? fs.readdirSync(SHOTS_DIR) : [];
  let missingShots = 0;
  for (let i = 1; i <= 27; i++) {
    const row = `OSV-${String(i).padStart(2, '0')}`;
    const hit = shotFiles.find((f) => f.startsWith(`${row}-`) && f.endsWith('.png') && fs.statSync(path.join(SHOTS_DIR, f)).size > 0);
    if (!hit) { missingShots++; fail(row, '截图留档', '缺失', '至少一张带行号的 png'); }
  }
  if (!missingShots) ok('OSV-27', '27 个场景截图留档齐全');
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
