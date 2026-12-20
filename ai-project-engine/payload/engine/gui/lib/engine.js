'use strict';
const { t } = require('../../cli/lib/i18n');
// engine.js — 引擎位置解析/校验/加载（engine-gui-redesign 01 §3）
// 解析次序：settings.engineRoot（用户显式）?? 自动探测（GUI 所在仓）。
// GUI 与引擎解耦：server 不再静态 require('../cli/lib/core')，经本模块动态加载。
//
// 安全边界：engineRoot 是本机用户自配路径（本机工具，无远程输入）。加载顺序为
// 先结构校验（E-ROOT-1~3：目录/引擎清单/cli 包），后受限加载——require 说明符是
// 固定常量 './lib/core'，锚定在校验过的绝对目录上，不拼接任何自由文本。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { createRequire } = require('node:module');

const SETTINGS_FILE = path.join(os.homedir(), '.ai-project-engine', 'settings.json');
const CORE_SPECIFIER = './lib/core'; // 固定常量：引擎 core 的相对位置（布局不变量 engine/cli/lib）
// 功能模块显示形态的合法取值（engine-gui-project-modules D-PM-12）：cards 进度卡片 / list 清单表 / board 状态看板；
// 区分大小写，只认这三个字符串。这里是唯一权威——PUT /api/settings 的校验与 readSettings 的归一都认它
const MODULE_LAYOUTS = ['cards', 'list', 'board'];

// GUI 所在仓（engine/gui/lib → 上溯三级 = 仓根；engine-manifest.json 为引擎根标记）
function selfRoot() {
  const candidate = path.resolve(__dirname, '..', '..', '..');
  return fs.existsSync(path.join(candidate, 'engine-manifest.json')) ? candidate : null;
}

function readSettings() {
  try {
    const data = JSON.parse(fs.readFileSync(SETTINGS_FILE, 'utf8'));
    return {
      engineRoot: typeof data.engineRoot === 'string' && data.engineRoot ? data.engineRoot : null,
      defaultParentDir: typeof data.defaultParentDir === 'string' && data.defaultParentDir ? data.defaultParentDir : null,
      theme: data.theme === 'light' ? 'light' : 'dark', // 样式风格（dark 默认）
      lang: ['auto', 'zh-CN', 'en'].includes(data.lang) ? data.lang : 'auto', // 界面语言（auto=跟随系统，engine-i18n 02 §2）
      onboarded: data.onboarded === true,               // 首启向导完成标记
      // 功能模块显示形态（D-PM-13）：不是三个合法值之一 → 缺省进度卡片（手改坏的 settings.json 不把怪值送进界面）
      moduleLayout: MODULE_LAYOUTS.includes(data.moduleLayout) ? data.moduleLayout : 'cards',
    };
  } catch {
    return { engineRoot: null, defaultParentDir: null, theme: 'dark', lang: 'auto', onboarded: false, moduleLayout: 'cards' };
  }
}

// 保留式写入：只更新传入键，其余键原样保留（engine-gui-improvements 02 §6 defaultParentDir）
function writeSettings(patch) {
  fs.mkdirSync(path.dirname(SETTINGS_FILE), { recursive: true });
  let data = {};
  try { data = JSON.parse(fs.readFileSync(SETTINGS_FILE, 'utf8')); } catch { /* 首写 */ }
  for (const [k, v] of Object.entries(patch || {})) data[k] = v;
  fs.writeFileSync(SETTINGS_FILE, JSON.stringify(data, null, 2) + '\n');
  return readSettings();
}

// E-ROOT-1~4 校验（engine-gui-redesign 02 §3.2）：目录 / 引擎清单 / cli 包 / core 可加载
function validateEngineRoot(raw) {
  if (typeof raw !== 'string' || !raw.trim()) return { ok: false, error: t('srv.root.empty') };
  const abs = path.resolve(raw.trim());
  let st = null;
  try { st = fs.statSync(abs); } catch { /* 不存在 */ }
  if (!st || !st.isDirectory()) return { ok: false, error: t('srv.root.notExists', { n1: abs }) };
  if (!fs.existsSync(path.join(abs, 'engine-manifest.json'))) {
    return { ok: false, error: t('srv.root.noManifest', { n1: abs }) };
  }
  if (!fs.existsSync(path.join(abs, 'engine', 'cli', 'package.json'))) {
    return { ok: false, error: t('srv.root.noCliPkg', { n1: abs }) };
  }
  let core = null;
  try {
    // createRequire 锚定在校验过的引擎 cli 目录；说明符为固定常量，不接受外部拼接
    const req = createRequire(path.join(abs, 'engine', 'cli', 'package.json'));
    core = req(CORE_SPECIFIER);
  } catch (e) {
    return { ok: false, error: t('srv.root.coreLoadFailed', { n1: e.message }) };
  }
  return { ok: true, engineRoot: abs, core };
}

// 向导默认父目录（02 §6）：显式设置优先，回退平台默认（win32 → D:\Project，其余 → ~/Projects）
function defaultParentDir() {
  const fromSettings = readSettings().defaultParentDir;
  if (fromSettings) return fromSettings;
  return process.platform === 'win32' ? 'D:\\Project' : path.join(os.homedir(), 'Projects');
}

function readEngineVersion(engineRoot) {
  try {
    const m = JSON.parse(fs.readFileSync(path.join(engineRoot, 'engine-manifest.json'), 'utf8'));
    if (m && m.engine && m.engine.version) return m.engine.version;
  } catch { /* 回退 cli/package.json */ }
  try {
    const p = JSON.parse(fs.readFileSync(path.join(engineRoot, 'engine', 'cli', 'package.json'), 'utf8'));
    return p.version || null;
  } catch {
    return null;
  }
}

// 当前生效引擎：{ ok, engineRoot(effective), source: auto|manual, engineVersion, core } 或 { ok:false, source, error }
function resolveEngine() {
  const { engineRoot } = readSettings();
  if (engineRoot) {
    const v = validateEngineRoot(engineRoot);
    if (!v.ok) return { ok: false, source: 'manual', error: v.error };
    return { ok: true, engineRoot: v.engineRoot, source: 'manual', engineVersion: readEngineVersion(v.engineRoot), core: v.core };
  }
  const self = selfRoot();
  if (!self) return { ok: false, source: 'auto', error: t('srv.root.autodetectFailed') };
  const v = validateEngineRoot(self);
  if (!v.ok) return { ok: false, source: 'auto', error: v.error };
  return { ok: true, engineRoot: v.engineRoot, source: 'auto', engineVersion: readEngineVersion(v.engineRoot), core: v.core };
}

module.exports = { SETTINGS_FILE, MODULE_LAYOUTS, selfRoot, readSettings, writeSettings, validateEngineRoot, resolveEngine, readEngineVersion, defaultParentDir };
