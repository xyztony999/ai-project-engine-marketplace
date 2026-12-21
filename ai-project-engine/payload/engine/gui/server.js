'use strict';
// engine-gui — 跨项目工作台（web 壳）
// 薄层：HTTP API 经 lib/engine.js 动态加载 core（引擎位置可配置，engine-gui-redesign 01 §3），
// 前端为 www/ 下零依赖静态页（三视图 hash 路由）。
// 安全：仅绑定 127.0.0.1（本机工具，无鉴权——不要暴露到局域网）；静态文件路径经包含校验。

const http = require('node:http');
const path = require('node:path');
const fs = require('node:fs');
const engine = require('./lib/engine');
const registry = require('./lib/registry');
const docs = require('./lib/docs');
const scaffold = require('./lib/scaffold');
const opensource = require('./lib/opensource');
const pipelineLib = require('./lib/pipeline');
const history = require('./lib/history');
const fixes = require('./lib/fixes');
const stackScaffold = require('./lib/stack-scaffold');
const domains = require('./lib/domains');
const doccenter = require('./lib/doccenter');
const { t, initLang, resolveLang, lang } = require('../cli/lib/i18n');

// moduleLayout 的 400 短句（engine-gui-project-modules D-PM-13）：本轮不动 engine/cli，cli 字典里加不了
// srv.settings.moduleLayoutInvalid 这把键，所以中英两句落在本文件、按 i18n 模块当前的语言取
// （成对；句式照 srv.settings.themeInvalid）。以后放开 engine/cli，首选改成 t('srv.settings.moduleLayoutInvalid')
// （一行替换）并把 lib/engine.js 的 MODULE_LAYOUTS 挪回字典旁。这是本文件里唯一一处不走 srv.* 字典的
// 用户可见句——只在有人手写请求体传了非法值时出现。
const MODULE_LAYOUT_INVALID_TEXT = {
  'zh-CN': 'moduleLayout 须为 "cards"、"list" 或 "board"',
  en: 'moduleLayout must be "cards", "list", or "board"',
};
const moduleLayoutInvalid = () => MODULE_LAYOUT_INVALID_TEXT[lang()] || MODULE_LAYOUT_INVALID_TEXT['zh-CN'];

// 前端静态层（engine-gui-vue D-3）：服务 Vite 构建产物 www-dist/；
// 未构建时返回内联降级提示页（API 全部可用）。旧 www/ vanilla 前端已删除（D-3 单一事实源）。
const DIST_DIR = path.resolve(__dirname, 'www-dist');
const DIST_MIME = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.ico': 'image/x-icon',

  '.map': 'application/json; charset=utf-8',
  '.woff2': 'font/woff2',
  '.woff': 'font/woff',
};
const distBuilt = () => fs.existsSync(path.join(DIST_DIR, 'index.html'));
// 降级页随服务端语言渲染（engine-i18n：settings.lang 变化后下次请求即新语言）
const fallbackPage = () => `<!DOCTYPE html><html lang="zh-CN"><head><meta charset="utf-8"><title>${t('srv.fallback.title')}</title>
<style>body{font:14px/1.8 "Segoe UI","Microsoft YaHei",sans-serif;background:#0f1419;color:#d7e0e8;display:flex;min-height:100vh;align-items:center;justify-content:center;margin:0}
.box{max-width:560px;padding:32px;border:1px solid #2d3a47;border-radius:10px;background:#1a2129}code{background:#212b36;padding:2px 6px;border-radius:4px}</style></head>
<body><div class="box"><h2><svg width="30" height="30" viewBox="0 0 64 64" style="vertical-align:-7px" aria-hidden="true"><defs><linearGradient id="lg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#3b6fd4"/><stop offset="1" stop-color="#7c5cd6"/></linearGradient></defs><rect width="64" height="64" rx="14" fill="url(#lg)"/><path d="M32 13 L50 23.5 V44.5 L32 55 L14 44.5 V23.5 Z" fill="#fff" stroke="#fff" stroke-width="5" stroke-linejoin="round"/><path d="M28.5 26 L39.5 33 L28.5 40 Z" fill="#7c5cd6"/></svg> ${t('srv.fallback.heading')}</h2><p>${t('srv.fallback.ready')}</p>
<p><code>cd engine/gui && npm install && npm run build</code></p>
<p>${t('srv.fallback.devMode')}</p></div></body></html>`;

function serveDist(req, res, rel) {
  // 路径包含校验 + 扩展名白名单；'/' → index.html
  const file = rel === '/' ? 'index.html' : rel.replace(/^\/+/, '');
  const abs = path.resolve(DIST_DIR, file);
  if (!abs.startsWith(DIST_DIR + path.sep) || !DIST_MIME[path.extname(abs)]) {
    res.writeHead(403); return res.end();
  }
  try {
    res.writeHead(200, { 'Content-Type': DIST_MIME[path.extname(abs)] });
    res.end(fs.readFileSync(abs));
  } catch {
    res.writeHead(404); res.end('not found');
  }
}

// mermaid 运行时依赖：服务整个 dist 目录（esm 入口会按需 import 兄弟模块）。
// 未 npm install 时全部 404，前端降级为源码显示。
const MERMAID_DIST = path.resolve(__dirname, 'node_modules', 'mermaid', 'dist');
const MERMAID_PREFIX = '/vendor/mermaid/';
const MERMAID_MIME = { '.mjs': 'text/javascript; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8' };

// 老版文档中心独立页（engine/doc-center/，1823959 原样复活）：静态服务挂 /doc-center/；
// 老页相对引用（marked.min.js / mermaid.min.js / github.min.css / highlight.js）随之落在同前缀下。
// API 走 /dc/api/*（lib/doccenter.js），与工作台现有 /api 路由互不冲突。
const DC_PREFIX = '/doc-center/';
const DC_MIME = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
};

// 当前生效引擎（懒解析，PUT settings 后热更新）；GUI 不再静态依赖 ../cli
let coreState = null;
function engineInfo() {
  coreState = coreState || engine.resolveEngine();
  const settings = engine.readSettings();
  const parent = engine.defaultParentDir();
  const base = {
    engineRoot: settings.engineRoot,
    theme: settings.theme,
    lang: settings.lang || 'auto',
    onboarded: settings.onboarded,
    defaultParentDir: settings.defaultParentDir,
    defaultParentDirEffective: parent,
    moduleLayout: settings.moduleLayout, // 功能模块显示形态（D-PM-13）；readSettings 已归一，回读永远是三个合法值之一
  };
  if (!coreState.ok) {
    return { ...base, effectiveRoot: null, engineVersion: null, source: coreState.source, ok: false, error: coreState.error };
  }
  return {
    ...base,
    effectiveRoot: coreState.engineRoot,
    engineVersion: coreState.engineVersion,
    source: coreState.source,
    ok: true,
  };
}
// 引擎不可用 → 503（错误对象带 statusCode，统一经 sendJson 出口）
function getCore() {
  coreState = coreState || engine.resolveEngine();
  if (!coreState.ok) {
    const e = new Error(coreState.error);
    e.statusCode = 503;
    throw e;
  }
  docs.bindCore(coreState.core); // docs 域注入（PUT settings 热换后同样生效）
  domains.bindCore(coreState.core); // 领域视图快照注入（同上）
  doccenter.bindCore(coreState.core); // 老版文档中心 API 适配注入（同上）
  return coreState.core;
}

function sendJson(res, code, obj) {
  const body = JSON.stringify(obj, null, 2);
  // no-store：API 响应禁浏览器缓存——无此头时 Chromium 启发式缓存会吞掉 doc-center.json
  // 手编/重生后的更新（领域视图「刷新」按钮曾因此看似无效）
  res.writeHead(code, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' });
  res.end(body);
}

function readBody(req) {
  return new Promise((resolve, reject) => {
    let data = '';
    req.on('data', (c) => {
      data += c;
      if (data.length > 1 << 20) { reject(new Error(t('srv.http.bodyTooLarge'))); req.destroy(); }
    });
    req.on('end', () => {
      if (!data) return resolve({});
      try { resolve(JSON.parse(data)); } catch { reject(new Error(t('srv.http.badJson'))); }
    });
    req.on('error', reject);
  });
}

// 历史摘要（engine-gui-improvements 02 §1.3）：各动作一行 summary + 标量 detail，报告全文不落盘
// 状态词直白化（D-P5）：引擎原码映射为使用者语言，未知原码原样保留
const statusText = (s) => ({ activated: t('srv.hist.stActivated'), refused: t('srv.hist.stRefused'), synced: t('srv.hist.stSynced') }[s] || s);
function historyDigest(action, payload) {
  const comboOf = (r) => (r && r.combo ? { business: r.combo.business || null, stacks: r.combo.stacks || [] } : null);
  switch (action) {
    case 'wizard': {
      const r = payload.report;
      return {
        action,
        combo: comboOf(r),
        result: r ? r.status : 'scaffold-only',
        summary: t('srv.hist.wizard', { n1: payload.root, n2: r ? ` · ${statusText(r.status)}` : t('srv.hist.wizardScaffoldOnly') }),
        detail: { git: payload.git || null, mounts: r && Array.isArray(r.mounts) ? r.mounts.length : 0, warns: r ? (r.warns || []).length : 0, reason: (r && r.reason) || null },
      };
    }
    case 'activate': {
      const r = payload;
      const c = r.combo || {};
      const comboText = c.business
        ? t('srv.hist.activateBusiness', { n1: c.business, n2: (c.stacks || []).length ? t('srv.hist.activateWithStacks', { n1: c.stacks.join('、') }) : '' })
        : ((c.stacks || []).length ? t('srv.hist.activateStacksOnly', { n1: c.stacks.join('、') }) : t('srv.hist.activateEmpty'));
      return {
        action,
        combo: comboOf(r),
        result: r.status || '',
        summary: `${comboText} · ${statusText(r.status)}`,
        detail: { chain: r.chain || null, mounts: Array.isArray(r.mounts) ? r.mounts.length : 0, warns: (r.warns || []).length, reason: r.reason || null },
      };
    }
    case 'off':
      return { action, combo: null, result: 'off', summary: t('srv.hist.off', { n1: payload.cleaned || 0 }), detail: { cleaned: payload.cleaned || 0 } };
    case 'sync':
      return {
        action, combo: null, result: payload.status || 'synced',
        summary: t('srv.hist.sync', { n1: payload.updated || 0, n2: payload.changed || 0, n3: payload.symlinkChecked || 0 })
          + (payload.skipped ? t('srv.hist.syncSkipped', { n1: payload.skipped }) : ''),
        detail: { updated: payload.updated || 0, changed: payload.changed || 0, relinked: payload.relinked || 0, skipped: payload.skipped || 0, missing: payload.missing || [] },
      };
    case 'fix':
      return { action, combo: null, result: 'fixed', summary: t('srv.hist.fix', { n1: payload.fixed.code, n2: payload.fixed.note }), detail: { code: payload.fixed.code, note: payload.fixed.note } };
    case 'doc-edit':
      return { action, combo: null, result: 'saved', summary: t('srv.hist.docEdit', { n1: payload.path, n2: payload.bytes }), detail: { path: payload.path, bytes: payload.bytes } };
    default:
      return { action, result: '', summary: action, detail: {} };
  }
}

// histAction：成功后按动作记史（history.append 自带动作白名单）
function projectAction(handler, histAction) {
  return async (req, res, params, body) => {
    const entry = registry.list().find((p) => p.id === params[1]);
    if (!entry) return sendJson(res, 404, { ok: false, error: t('srv.project.notRegistered') });
    const query = new URL(req.url, 'http://127.0.0.1').searchParams;
    try {
      const result = handler(entry.root, body || {}, query, entry);
      if (histAction) {
        try { history.append(entry.id, historyDigest(histAction, result)); } catch { /* 记史失败不阻塞主流程 */ }
      }
      sendJson(res, 200, { ok: true, result });
    } catch (e) {
      const core = coreState && coreState.ok ? coreState.core : null;
      const usage = core && (e instanceof core.RootError || e instanceof core.CheckUsageError);
      const bad = /^E-(DOC|FIX|WIZ)/.test(e.code || '');
      sendJson(res, e.statusCode || (usage || bad ? 400 : 500), { ok: false, error: e.message });
    }
  };
}

// ---- 技术栈管理（engine-gui-stacks 02 §2）：辅助函数 ----

// 栈清单：manifest + 资产计数 + usedBy（各注册项目激活态并集）
function stackSummaries(core, engineRoot) {
  const entries = core.readManifests(engineRoot);
  const usedByAll = new Map(); // stackName -> [{id, note, root}]
  for (const p of registry.list()) {
    if (p.error) continue;
    try {
      const act = core.readActivation(p.root);
      const stacks = new Set([...(act.settingsStacks || []), ...(act.mountsStacks || [])]);
      for (const s of stacks) {
        if (!usedByAll.has(s)) usedByAll.set(s, []);
        usedByAll.get(s).push({ id: p.id, note: p.note, root: p.root });
      }
    } catch { /* 项目不可读跳过 */ }
  }
  const countsFor = (name) => {
    const counts = { rules: 0, skills: 0, agents: 0 };
    const base = path.join(engineRoot, 'profiles', name);
    for (const kind of Object.keys(counts)) {
      try {
        const d = path.join(base, kind);
        for (const ent of fs.readdirSync(d, { withFileTypes: true })) {
          counts[kind]++; // 文件计 1；目录（如 skills/<name>-specs）计 1
        }
      } catch { /* 目录不存在 → 0 */ }
    }
    return counts;
  };
  const out = [];
  for (const [name, entry] of entries) {
    const p = entry.manifest && entry.manifest.profile;
    if (!p || p.type !== 'techstack') continue;
    const stack = (entry.manifest && entry.manifest.stack) || {};
    out.push({
      name,
      title: entry.ok ? (p.title || name) : '',
      layers: Array.isArray(stack.layers) ? stack.layers : [],
      requiresEnv: Array.isArray(stack.requires_env) ? stack.requires_env : [],
      assets: countsFor(name),
      usedBy: usedByAll.get(name) || [],
      parseOk: entry.ok,
      parseError: entry.ok ? null : (entry.error || t('srv.parse.failed')),
    });
  }
  return out.sort((a, b) => a.name.localeCompare(b.name));
}

// 引擎仓注册项 id（栈文件查看/编辑复用 docs 端点用；D-S6）
function engineProjectId() {
  const info = engineInfo();
  if (!info.ok) return null;
  const e = registry.list().find((p) => path.resolve(p.root) === path.resolve(info.effectiveRoot));
  return e ? e.id : null;
}

const ROUTES = [
  ['GET', /^\/api\/projects$/, async (req, res) => {
    sendJson(res, 200, { ok: true, projects: registry.list() });
  }],
  ['POST', /^\/api\/projects$/, async (req, res, params, body) => {
    if (!body.root || typeof body.root !== 'string') {
      return sendJson(res, 400, { ok: false, error: t('srv.registry.rootRequired') });
    }
    if ('openSource' in body && body.openSource !== null && typeof body.openSource !== 'boolean') {
      return sendJson(res, 400, { ok: false, error: t('srv.os.openSourceInvalid') });
    }
    try {
      const abs = getCore().validateRoot(body.root); // 锚定：必须是引擎仓（.claude/ 或 profiles/）
      const osFlag = typeof body.openSource === 'boolean' ? body.openSource : undefined;
      const entry = registry.add(abs, typeof body.note === 'string' ? body.note : '', osFlag);
      sendJson(res, 200, { ok: true, project: entry });
    } catch (e) {
      sendJson(res, e.statusCode || 400, { ok: false, error: e.message });
    }
  }],
  // 开源识别（D-OS-7）：给未登记的路径做只读识别；入参先去空白再 resolve（与登记同口径）
  ['GET', /^\/api\/projects\/detect-open-source$/, async (req, res) => {
    const query = new URL(req.url, 'http://127.0.0.1').searchParams;
    const raw = query.get('root');
    if (typeof raw !== 'string' || !raw.trim()) {
      return sendJson(res, 400, { ok: false, error: t('srv.os.rootRequired') });
    }
    sendJson(res, 200, { ok: true, openSource: opensource.detectOpenSource(path.resolve(raw.trim())) });
  }],
  ['DELETE', /^\/api\/projects\/([0-9a-f]+)$/, async (req, res, params) => {
    sendJson(res, 200, { ok: true, removed: registry.remove(params[1]) });
  }],
  // PATCH {note?} ｜ {root?} ｜ {openSource?}——root 改绑走 validateRoot 锚定，id/note/addedAt 不变（02 §3.3）
  // openSource：true/false 写入手动标注，null 清除回到自动识别（D-OS-6）
  ['PATCH', /^\/api\/projects\/([0-9a-f]+)$/, async (req, res, params, body) => {
    const hasNote = typeof body.note === 'string';
    const hasRoot = typeof body.root === 'string' && body.root.trim();
    const hasOs = 'openSource' in body;
    if (!hasNote && !hasRoot && !hasOs) {
      return sendJson(res, 400, { ok: false, error: t('srv.registry.noteOrRootRequired') });
    }
    if (hasOs && body.openSource !== null && typeof body.openSource !== 'boolean') {
      return sendJson(res, 400, { ok: false, error: t('srv.registry.openSourceInvalid') });
    }
    let absRoot = null;
    if (hasRoot) {
      try { absRoot = getCore().validateRoot(body.root); } catch (e) { return sendJson(res, e.statusCode || 400, { ok: false, error: e.message }); }
    }
    if (hasNote) {
      const entry = registry.updateNote(params[1], body.note);
      if (!entry) return sendJson(res, 404, { ok: false, error: t('srv.project.notRegistered') });
    }
    if (absRoot !== null) {
      const r = registry.rebind(params[1], absRoot);
      if (r === null) return sendJson(res, 404, { ok: false, error: t('srv.project.notRegistered') });
      if (r.clash) return sendJson(res, 400, { ok: false, error: t('srv.registry.pathTaken', { n1: absRoot }) });
    }
    if (hasOs) {
      const entry = registry.updateOpenSource(params[1], body.openSource);
      if (!entry) return sendJson(res, 404, { ok: false, error: t('srv.project.notRegistered') });
    }
    const entry = registry.list().find((p) => p.id === params[1]);
    sendJson(res, 200, { ok: true, project: entry });
  }],
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/profiles$/, projectAction((root) => getCore().listProfiles(root))],
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/doctor$/, projectAction((root) => getCore().doctor(root))],
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/check$/, projectAction((root, body) => getCore().checkProfile(root, body.name || null))],
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/use$/, projectAction((root, body) => {
    const core = getCore();
    if (!body.name) throw new core.CheckUsageError(t('srv.activate.nameRequired'));
    return core.useProfile(root, body.name);
  }, 'activate')],
  // 组合激活（engine-gui-redesign 02 §3.5）：business 可空（纯栈态）+ stacks 多选
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/activate$/, projectAction((root, body) => {
    const business = body.business === undefined || body.business === null || body.business === '' ? null : body.business;
    const stacks = Array.isArray(body.stacks) ? body.stacks : [];
    return getCore().activateCombo(root, { business, stacks });
  }, 'activate')],
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/off$/, projectAction((root) => getCore().offProfile(root), 'off')],
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/sync$/, projectAction((root) => getCore().syncMounts(root), 'sync')],
  // 文档视图（增量 2：承接原 doc-center 能力）。docs 域经 bindCore 注入（getCore 内），
  // 故 docs 族路由显式 getCore() 防冷启动 null core（与 funcview/domains 同款，2026-11-11）
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/docs$/, projectAction((root) => { getCore(); return docs.docTree(root); })],
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/doc$/, projectAction((root, body, query) => { getCore(); return docs.readDoc(root, query.get('path'), { raw: query.get('raw') === '1' }); })],
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/index-board$/, projectAction((root) => { getCore(); return docs.indexBoard(root); })],
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/domains$/, projectAction((root) => { getCore(); return domains.snapshot(root); })],
  // 功能视图（老契约管线，按项目）：{ domains, domainDetails }——/dc/api/domains 是全局「第一个激活项目」
  // 语义保持不动，工作台按项目取数走此端点（lib/doccenter.js funcviewFor：项目仓 doc-center.json 逐字优先，
  // 缺失时生成器合成并写回；未激活 → 空契约，前端渲染空态引导）
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/funcview$/, projectAction((root) => { getCore(); return doccenter.funcviewFor(root); })],
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/search$/, projectAction((root, body, query) => { getCore(); return docs.searchDocs(root, query.get('q')); })],
  // 引用反链（文档区「引用」面板）：{ path, refs, refedBy }，以项目根为根复用老 extractRefs 语义（lib/doccenter.js）
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/refs$/, projectAction((root, body, query) => doccenter.projectRefs(getCore().validateRoot(root), query.get('path')))],
  // 舰队总览：一次拉全部项目的状态（doctor 汇总 + 引擎版本 + 激活态）
  ['GET', /^\/api\/overview$/, async (req, res) => {
    let core = null;
    try { core = getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    const rows = registry.list().map((p) => {
      try {
        const act = core.readActivation(p.root);
        const doc = core.doctor(p.root);
        // 版本来源：manifest/cli=仓内实装；created_with=状态写入者（插件模式项目仓，GUI 据此区分展示）
        const vd = typeof core.readEngineVersionDetail === 'function'
          ? core.readEngineVersionDetail(p.root)
          : { version: core.readEngineVersion(p.root), source: null };
        // 开源状态（D-OS-5）：手动标注优先，否则实时自动识别；只增不改
        const osInfo = typeof p.openSource === 'boolean'
          ? { isOpen: p.openSource, source: 'manual', detail: null }
          : opensource.detectOpenSource(p.root);
        return {
          id: p.id, root: p.root, note: p.note,
          engineVersion: vd.version, engineVersionSource: vd.source,
          active: doc.activation.active, stacks: doc.activation.stacks,
          doctor: { verdict: doc.verdict, summary: doc.summary },
          openSource: osInfo,
        };
      } catch (e) {
        return { id: p.id, root: p.root, note: p.note, error: e.message, openSource: null };
      }
    });
    sendJson(res, 200, { ok: true, projects: rows });
  }],
  // 引擎设置（engine-gui-redesign 02 §3.1/3.2）
  ['GET', /^\/api\/settings$/, async (req, res) => {
    sendJson(res, 200, { ok: true, settings: engineInfo() });
  }],
  // 设置 PUT：engineRoot 与 defaultParentDir 可独立提交（保留式写入，02 §6）
  ['PUT', /^\/api\/settings$/, async (req, res, params, body) => {
    const patch = {};
    if ('engineRoot' in body) {
      const raw = body.engineRoot === null ? null : body.engineRoot;
      if (raw !== null && typeof raw !== 'string') {
        return sendJson(res, 400, { ok: false, error: t('srv.settings.engineRootInvalid') });
      }
      if (raw !== null) {
        const v = engine.validateEngineRoot(raw);
        if (!v.ok) return sendJson(res, 400, { ok: false, error: t('srv.settings.engineRootFailed', { n1: v.error }) });
        patch.engineRoot = v.engineRoot;
      } else {
        patch.engineRoot = null;
      }
    }
    if ('defaultParentDir' in body) {
      const raw = body.defaultParentDir === null ? null : body.defaultParentDir;
      if (raw !== null && (typeof raw !== 'string' || !path.isAbsolute(raw.trim()))) {
        return sendJson(res, 400, { ok: false, error: t('srv.settings.parentDirInvalid') });
      }
      patch.defaultParentDir = raw === null ? null : path.resolve(raw.trim());
    }
    if ('theme' in body) {
      if (body.theme !== 'dark' && body.theme !== 'light') {
        return sendJson(res, 400, { ok: false, error: t('srv.settings.themeInvalid') });
      }
      patch.theme = body.theme;
    }
    if ('onboarded' in body) {
      if (typeof body.onboarded !== 'boolean') {
        return sendJson(res, 400, { ok: false, error: t('srv.settings.onboardedInvalid') });
      }
      patch.onboarded = body.onboarded;
    }
    if ('lang' in body) {
      if (body.lang !== 'auto' && body.lang !== 'zh-CN' && body.lang !== 'en') {
        return sendJson(res, 400, { ok: false, error: t('srv.settings.langInvalid') });
      }
      patch.lang = body.lang;
    }
    // 功能模块显示形态（engine-gui-project-modules D-PM-13）：只认三个合法值（区分大小写），非法值 400、不落盘
    if ('moduleLayout' in body) {
      if (!engine.MODULE_LAYOUTS.includes(body.moduleLayout)) {
        return sendJson(res, 400, { ok: false, error: moduleLayoutInvalid() });
      }
      patch.moduleLayout = body.moduleLayout;
    }
    if (!Object.keys(patch).length) {
      return sendJson(res, 400, { ok: false, error: t('srv.settings.someKeyRequired') });
    }
    engine.writeSettings(patch);
    if ('lang' in patch) {
      // 语言热更新（engine-i18n 02 §2）：显式值直用，auto → 环境链
      initLang(patch.lang !== 'auto' ? patch.lang : resolveLang(process.env));
    }
    coreState = null; // 热更新：下一次请求按新设置解析 core
    const info = engineInfo();
    sendJson(res, 200, { ok: true, settings: info });
  }],

  // ---- 技术栈管理（engine-gui-stacks 02 §2）：三端点 ----

  ['GET', /^\/api\/stacks$/, async (req, res) => {
    let core = null;
    try { core = getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    const info = engineInfo();
    sendJson(res, 200, {
      ok: true,
      engine: { version: info.engineVersion, root: info.effectiveRoot, projectId: engineProjectId() },
      stacks: stackSummaries(core, core.engineSelfRoot()),
    });
  }],

  ['GET', /^\/api\/stacks\/([a-z0-9-]+)$/, async (req, res, params) => {
    let core = null;
    try { core = getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    const name = params[1];
    const engineRoot = core.engineSelfRoot();
    const dir = path.join(engineRoot, 'profiles', name);
    if (!fs.existsSync(dir)) return sendJson(res, 404, { ok: false, error: t('srv.stacks.notFound', { n1: name }) });
    const summaries = stackSummaries(core, engineRoot);
    const summary = summaries.find((s) => s.name === name);
    const files = [];
    const walk = (relDir) => {
      let entries;
      try { entries = fs.readdirSync(path.join(dir, relDir), { withFileTypes: true }); } catch { return; }
      for (const ent of entries) {
        const rel = relDir ? `${relDir}/${ent.name}` : ent.name;
        if (ent.isDirectory()) walk(rel);
        else if (/\.(md|yaml|json)$/.test(ent.name)) files.push(`profiles/${name}/${rel}`.split(path.sep).join('/'));
      }
    };
    walk('');
    const manifest = (() => {
      try { return core.readManifests(engineRoot).get(name).manifest; } catch { return null; }
    })();
    sendJson(res, 200, {
      ok: true,
      stack: {
        name,
        manifest,
        files: files.sort(),
        usedBy: summary ? summary.usedBy : [],
        engineProjectId: engineProjectId(),
      },
    });
  }],

  // 新建（D-S4：只落骨架 + check 回显，不激活）
  ['POST', /^\/api\/stacks$/, async (req, res, params, body) => {
    let core = null;
    try { core = getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    try {
      const req2 = stackScaffold.normalizeRequest(body || {});
      const engineRoot = core.engineSelfRoot();
      const sc = stackScaffold.scaffoldStack(engineRoot, req2);
      const check = core.checkProfile(engineRoot, req2.name); // 应 PASS（模板槽位化）；requires_env → C-08 WARN 属预期
      sendJson(res, 200, {
        ok: true,
        stack: { name: req2.name, dir: sc.dir, files: sc.files, check: { verdict: check.verdict, summary: check.summary } },
        check,
      });
    } catch (e) {
      sendJson(res, /^E-STK/.test(e.code || '') ? 400 : (e.statusCode || 500), { ok: false, error: e.message });
    }
  }],

  // ---- engine-gui-improvements 新增端点（02 §3）----

  // 引擎目录（向导选栈数据源；templates 为业务模板预留位，本期恒空）
  ['GET', /^\/api\/engine\/catalog$/, async (req, res) => {
    let core = null;
    try { core = getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    const info = engineInfo();
    const stacks = [];
    try {
      const selfRoot = core.engineSelfRoot();
      const manifests = core.readManifests(selfRoot);
      for (const [name, entry] of manifests) {
        const p = entry.ok && entry.manifest && entry.manifest.profile;
        if (p && p.type === 'techstack') stacks.push({ name, title: p.title || name, origin: 'engine' });
      }
    } catch { /* 目录不可用 → 空表，向导端会提示 */ }
    sendJson(res, 200, { ok: true, engine: { version: info.engineVersion, root: info.effectiveRoot }, stacks, templates: [], gitUserName: scaffold.gitUserName() });
  }],

  // 孵化向导落地（02 §2.2 序列：校验→骨架→git→激活→注册→记史）
  ['POST', /^\/api\/projects\/wizard$/, async (req, res, params, body) => {
    try {
      const core = getCore();
      const name = body.name;
      if (!scaffold.validName(name)) {
        return sendJson(res, 400, { ok: false, error: t('srv.wizard.badName', { n1: name }) });
      }
      const parent = (typeof body.parentDir === 'string' && body.parentDir.trim())
        ? path.resolve(body.parentDir.trim())
        : path.resolve(engine.defaultParentDir());
      let pst = null;
      try { pst = fs.statSync(parent); } catch { /* 不存在 */ }
      if (!pst || !pst.isDirectory()) {
        return sendJson(res, 400, { ok: false, error: t('srv.wizard.badParent', { n1: parent }) });
      }
      const target = path.join(parent, name);
      if (!scaffold.targetReady(target)) {
        return sendJson(res, 400, { ok: false, error: t('srv.wizard.targetExists', { n1: target }) });
      }
      const stacks = Array.isArray(body.stacks) ? body.stacks.filter((s) => typeof s === 'string') : [];
      // 栈白名单（E-WIZ-4）：全部须在当前引擎目录内
      let catalog = [];
      try {
        const manifests = core.readManifests(core.engineSelfRoot());
        catalog = [...manifests.entries()]
          .filter(([, e]) => e.ok && e.manifest && e.manifest.profile && e.manifest.profile.type === 'techstack')
          .map(([n]) => n);
      } catch { /* 下方逐名校验 */ }
      if (catalog.length) {
        const known = new Set(catalog);
        const unknown = stacks.filter((s) => !known.has(s));
        if (unknown.length) {
          return sendJson(res, 400, { ok: false, error: t('srv.wizard.stackCheckFailed', { n1: unknown.join(', '), n2: catalog.join(', ') }) });
        }
      }
      // 开源字段校验（D-OS-8）：任何落盘之前；版权人没填时才去读本机 git 用户名
      let osReq = null;
      if (body.openSource === true) {
        const rawHolder = typeof body.copyrightHolder === 'string' ? body.copyrightHolder.trim() : '';
        const gitName = rawHolder ? null : scaffold.gitUserName();
        osReq = scaffold.normalizeOpenSourceRequest(body, gitName);
      } else {
        osReq = scaffold.normalizeOpenSourceRequest(body, null);
      }
      const sc = scaffold.scaffoldProject(target, { name, title: body.title, stacks, idea: body.idea, openSource: osReq });
      const git = scaffold.gitInit(sc.target);
      // 零栈 = 仅建骨架不激活（03 §2.2）；选了栈 → business 恒为新仓自身（02 §1.1 缺省）
      let report = null;
      if (stacks.length) {
        try {
          report = core.activateCombo(sc.target, { business: name, stacks });
        } catch (e) {
          return sendJson(res, e.statusCode || 400, { ok: false, error: t('srv.wizard.activateFailed', { n1: e.message }) });
        }
      }
      const entry = registry.add(sc.target, typeof body.note === 'string' ? body.note : '');
      try { history.append(entry.id, historyDigest('wizard', { root: sc.target, report, git })); } catch { /* 不阻塞 */ }
      let pipe = { current: null, nextCommand: null, stages: [], reason: 'no-index', modules: [], moduleSummary: { total: 0, complete: 0, inProgress: 0, pending: 0 } }; // 读不到 INDEX 时的兜底：与 parsePipeline 的降级返回同形（D-PM-4）
      try { pipe = pipelineLib.parsePipeline(fs.readFileSync(path.join(sc.target, 'profiles', name, 'workspace', 'INDEX.md'), 'utf8')); } catch { /* 不该发生 */ }
      sendJson(res, 200, { ok: true, project: entry, report, pipeline: pipe, git, scaffold: sc.files });
    } catch (e) {
      sendJson(res, e.statusCode || 500, { ok: false, error: e.message });
    }
  }],

  // 流水线驾驶舱：优先仓根 workspace/INDEX.md，回退激活 profile 的 workspace（引擎仓孵化形态）
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/pipeline$/, projectAction((root) => {
    getCore(); // 确保引擎可用（读激活态要用）
    const readFirst = (candidates) => {
      for (const f of candidates) {
        try { return fs.readFileSync(f, 'utf8'); } catch { /* 下一候选 */ }
      }
      return null;
    };
    const core = coreState.core;
    const act = core.readActivation(root);
    const cands = [path.join(root, 'workspace', 'INDEX.md')];
    if (act.settingsActive) {
      try {
        const manifests = core.readManifests(root);
        const m = manifests.get(act.settingsActive);
        const idxRel = m && m.ok && m.manifest.workspace ? m.manifest.workspace.index : null;
        if (idxRel) cands.push(path.join(root, 'profiles', act.settingsActive, idxRel));
      } catch { /* 回退仓根候选 */ }
    }
    return pipelineLib.parsePipeline(readFirst(cands));
  })],

  // 文档保存（FR-D，写侧三闸在 docs.writeDoc）
  ['PUT', /^\/api\/projects\/([0-9a-f]+)\/doc$/, projectAction((root, body) => docs.writeDoc(root, body.path, body.content), 'doc-edit')],

  // 白名单修复（FR-F）：修复 → 复检同 profile，返回新报告就地刷新
  ['POST', /^\/api\/projects\/([0-9a-f]+)\/fix$/, projectAction((root, body) => {
    const core = getCore();
    const fixed = fixes.applyFix(core, root, body); // E-FIX-1/2 在此抛
    const act = core.readActivation(root);
    const name = act.settingsActive || (act.stacks || [])[0] || null;
    const report = name ? core.checkProfile(root, name) : core.doctor(root);
    return { fixed, report };
  }, 'fix')],

  // 操作历史（FR-H）
  ['GET', /^\/api\/projects\/([0-9a-f]+)\/history$/, projectAction((root, body, query, entry) => history.read(entry.id, Number(query.get('limit')) || 50))],

  // ---- 老版文档中心（doc-center 复活）：老页 fetch 的六个端点，契约与老 server.js 语义一致 ----

  // 根列表：引擎自身 + 注册表项目（老页 renderRootTabs/renderL1/renderGuide 消费）
  ['GET', /^\/dc\/api\/roots$/, async (req, res) => {
    try { getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    sendJson(res, 200, doccenter.rootsPayload());
  }],
  // 名称映射：老版 defaults/doc-center.json 的 names-map
  ['GET', /^\/dc\/api\/names$/, async (req, res) => {
    sendJson(res, 200, doccenter.namesMap());
  }],
  // 文档树（单根，老页树节点契约：{name,displayName,type,path,children,isEmpty}）
  ['GET', /^\/dc\/api\/tree$/, async (req, res) => {
    try {
      getCore();
      const query = new URL(req.url, 'http://127.0.0.1').searchParams;
      const rootId = query.get('root');
      if (!rootId) return sendJson(res, 400, { error: 'Missing root' });
      sendJson(res, 200, doccenter.treeFor(rootId));
    } catch (e) {
      sendJson(res, e.statusCode || 500, { ok: false, error: e.message });
    }
  }],
  // 文件原文（老页 res.text() 消费；md/sql → text/plain 原文，与老 getContentType 一致）
  ['GET', /^\/dc\/api\/file$/, async (req, res) => {
    try {
      getCore();
      const query = new URL(req.url, 'http://127.0.0.1').searchParams;
      const relPath = query.get('path');
      if (!relPath) return sendJson(res, 400, { error: 'Missing path' });
      const f = doccenter.fileContent(relPath);
      res.writeHead(200, { 'Content-Type': f.contentType });
      res.end(f.content);
    } catch (e) {
      sendJson(res, e.statusCode || 500, { ok: false, error: e.message });
    }
  }],
  // 引用关系（{ path, refs, refedBy }，老页 loadRefs 消费）
  ['GET', /^\/dc\/api\/refs$/, async (req, res) => {
    try {
      getCore();
      const query = new URL(req.url, 'http://127.0.0.1').searchParams;
      const relPath = query.get('path');
      if (!relPath) return sendJson(res, 400, { error: 'Missing path' });
      sendJson(res, 200, doccenter.refsFor(relPath));
    } catch (e) {
      sendJson(res, e.statusCode || 500, { ok: false, error: e.message });
    }
  }],
  // 域/鱼骨数据（老契约 { domains, domainDetails }；项目仓缺失 doc-center.json 时按架构合成并写回，lib/doccenter.js）
  ['GET', /^\/dc\/api\/domains$/, async (req, res) => {
    try { getCore(); } catch (e) { return sendJson(res, e.statusCode || 500, { ok: false, error: e.message }); }
    sendJson(res, 200, doccenter.domainsPayload());
  }],
];

function createServer() {
  return http.createServer(async (req, res) => {
    const url = new URL(req.url, 'http://127.0.0.1');
    // /vendor/mermaid/* → node_modules/mermaid/dist/*（白名单扩展名 + 目录包含校验）
    if (req.method === 'GET' && url.pathname.startsWith(MERMAID_PREFIX)) {
      const rel = decodeURIComponent(url.pathname.slice(MERMAID_PREFIX.length));
      const ext = path.extname(rel);
      if (!/^[\w@./-]+$/.test(rel) || rel.includes('..') || !MERMAID_MIME[ext]) {
        res.writeHead(403); return res.end();
      }
      const abs = path.resolve(MERMAID_DIST, rel);
      if (!abs.startsWith(MERMAID_DIST + path.sep)) { res.writeHead(403); return res.end(); }
      try {
        res.writeHead(200, { 'Content-Type': MERMAID_MIME[ext] });
        res.end(fs.readFileSync(abs));
      } catch {
        res.writeHead(404); res.end('not found');
      }
      return;
    }
    // 前端静态：已构建 → www-dist/；未构建 → 降级提示页（D-3）
    if (req.method === 'GET' && (url.pathname === '/' || url.pathname.startsWith('/assets/'))) {
      if (!distBuilt()) {
        res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
        return res.end(fallbackPage());
      }
      serveDist(req, res, url.pathname);
      return;
    }
    // 老版文档中心独立页：/doc-center/ → doc-center.html；白名单扩展名 + 目录包含校验
    if (req.method === 'GET' && url.pathname === '/doc-center') {
      res.writeHead(301, { Location: '/doc-center/' });
      return res.end();
    }
    if (req.method === 'GET' && url.pathname.startsWith(DC_PREFIX)) {
      const rel = decodeURIComponent(url.pathname.slice(DC_PREFIX.length));
      const file = rel === '' ? 'doc-center.html' : rel;
      if (file.includes('..') || !DC_MIME[path.extname(file)]) {
        res.writeHead(403); return res.end();
      }
      const abs = path.resolve(doccenter.DC_DIR, file);
      if (!abs.startsWith(doccenter.DC_DIR + path.sep)) { res.writeHead(403); return res.end(); }
      try {
        res.writeHead(200, { 'Content-Type': DC_MIME[path.extname(abs)] });
        res.end(fs.readFileSync(abs));
      } catch {
        res.writeHead(404); res.end('not found');
      }
      return;
    }
    for (const [method, re, handler] of ROUTES) {
      const m = url.pathname.match(re);
      if (m && req.method === method) {
        try {
          const body = method === 'POST' || method === 'PATCH' || method === 'PUT' ? await readBody(req) : {};
          return await handler(req, res, m, body);
        } catch (e) {
          return sendJson(res, 400, { ok: false, error: e.message });
        }
      }
    }
    sendJson(res, 404, { ok: false, error: t('srv.http.noRoute', { n1: req.method, n2: url.pathname }) });
  });
}

// 浏览器 --app 窗口形态已退役（真客户端化：Tauri 壳是唯一客户端形态；npm start 仅开发调试）

function main(argv) {
  const args = { port: 47730, host: '127.0.0.1' };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--port') args.port = Number(argv[++i]);
  }
  // 语言接管（engine-i18n 02 §2）：settings.lang 显式值优先，auto/缺省 → 环境链
  const bootSettings = engine.readSettings();
  initLang(bootSettings.lang && bootSettings.lang !== 'auto' ? bootSettings.lang : resolveLang(process.env));
  const url = `http://${args.host}:${args.port}/`;
  const server = createServer();
  server.on('error', (e) => {
    if (e.code === 'EADDRINUSE') {
      // 端口被占 → 已有工作台实例在跑（桌面壳 Tauri 自带端口复用判定；npm start 重复启动同样拒绝）
      console.error(t('srv.boot.portInUse', { n1: args.port }));
      process.exit(1);
    }
    throw e;
  });
  server.listen(args.port, args.host, () => {
    console.log(t('srv.boot.listening', { n1: url, n2: registry.REGISTRY_FILE }));
  });
  return server;
}

module.exports = { createServer, main };

if (require.main === module) main(process.argv.slice(2));
