'use strict';
const { t } = require('../../cli/lib/i18n');
// fixes.js — 体检修复白名单（engine-gui-improvements 01 §5 / 02 §1.4/§3.5）
// 白名单注册制：端点只认本表 code（未知 → E-FIX-1）；core 报告契约零变更（映射在 GUI 侧）。
// E-07：环境变量缺失 → 写项目仓 .claude/settings.json env 节（读-合-原子写，保留既有键）。

const fs = require('node:fs');
const path = require('node:path');

const ENV_KEY_RE = /^[A-Z][A-Z0-9_]*$/;

// 按当仓激活态重算缺失环境变量（不解析报告文本——deterministic）
// core: engine-cli core 模块；返回 Map<profileName, string[]>
function missingEnvKeys(core, root) {
  const act = core.readActivation(root);
  // readActivation 返回 settingsStacks/mountsStacks（无 stacks 字段）
  const names = [act.settingsActive, ...(act.settingsStacks || []), ...(act.mountsStacks || [])].filter(Boolean);
  if (!names.length) return new Map();
  const manifests = core.readManifests(root);
  const settingsEnv = (() => {
    try { return JSON.parse(fs.readFileSync(path.join(root, '.claude', 'settings.json'), 'utf8')).env || {}; }
    catch { return {}; }
  })();
  const missing = new Map();
  for (const n of new Set(names)) {
    const entry = manifests.get(n);
    const req = entry && entry.ok && entry.manifest && entry.manifest.stack ? (entry.manifest.stack.requires_env || []) : [];
    const miss = req.filter((k) => !(k in settingsEnv) && !(k in process.env));
    if (miss.length) missing.set(n, miss);
  }
  return missing;
}

// 白名单 handler 表。每个 handler：(core, root, payload) → { code, note }；非法 payload 抛 E-FIX-2。
const HANDLERS = {
  // body：{code, payload}（02 §1.4 fix-action 请求体）
  'E-07': (core, root, body) => {
    const p = body && typeof body.payload === 'object' && body.payload ? body.payload : null;
    if (!p || typeof p.key !== 'string' || typeof p.value !== 'string' || !ENV_KEY_RE.test(p.key)) {
      const e = new Error(t('srv.fix.e07Payload')); e.code = 'E-FIX-2'; throw e;
    }
    const missing = missingEnvKeys(core, root);
    const owner = [...missing.entries()].find(([, keys]) => keys.includes(p.key));
    if (!owner) {
      const all = [...new Set([].concat(...missing.values()))];
      const e = new Error(t('srv.fix.notInMissing', { n1: p.key, n2: all.join(', ') || t('srv.common.none') })); e.code = 'E-FIX-2'; throw e;
    }
    const settingsFile = path.join(root, '.claude', 'settings.json');
    let settings = {};
    try { settings = JSON.parse(fs.readFileSync(settingsFile, 'utf8')); } catch { /* 空壳 */ }
    settings.env = settings.env || {};
    settings.env[p.key] = p.value;
    const tmp = settingsFile + '.tmp';
    fs.mkdirSync(path.dirname(settingsFile), { recursive: true });
    fs.writeFileSync(tmp, JSON.stringify(settings, null, 2) + '\n');
    fs.renameSync(tmp, settingsFile); // 原子写（01 §4 风格）
    return { code: 'E-07', note: t('srv.fix.written', { n1: p.key, n2: owner[0] }) };
  },
};

// 修复指引文案（无动作项，仅展示；未列 code 不渲染按钮）
const GUIDES = {
  'D-14': t('srv.fix.d14PluginModeNote'),
  'E-09': t('srv.fix.e09Note'),
};

function applyFix(core, root, payload) {
  const code = payload && payload.code;
  const handler = HANDLERS[code];
  if (!handler) {
    const e = new Error(t('srv.fix.unknownCode', { n1: code, n2: Object.keys(HANDLERS).join(', ') })); e.code = 'E-FIX-1'; throw e;
  }
  return handler(core, root, payload);
}

module.exports = { applyFix, missingEnvKeys, GUIDES, HANDLERS };
