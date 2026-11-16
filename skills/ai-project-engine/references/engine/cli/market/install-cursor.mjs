#!/usr/bin/env node
// install-cursor.mjs — 备用接入：把本市场仓中的引擎插件以目录联接方式接入 Cursor
//
// 首选方式是在 Cursor 中直接添加本 GitHub 仓库为插件市场并安装（按提交跟踪更新）；
// 本脚本仅在市场添加失败时使用（如私有仓认证问题）。两种方式只选其一，否则同名插件重复加载。
//
// 用法（在市场仓克隆目录内）：
//   node install-cursor.mjs            首次接入：~/.cursor/plugins/local/<插件名> → 本克隆的插件目录（目录联接）
//   node install-cursor.mjs --update   git pull 拉取最新发布，并校正联接
//   node install-cursor.mjs --uninstall  移除联接（不删除本克隆）
// 环境变量 CURSOR_HOME 可覆盖 Cursor 配置根（默认 ~/.cursor）。完成后需重启 Cursor。
//
// 本文件由 engine-cli pack --target market 复制到市场仓根目录；零依赖，Node 18+。

import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const marketRoot = path.dirname(fileURLToPath(import.meta.url));
const args = new Set(process.argv.slice(2));

function fail(msg) {
  console.error(`✗ ${msg}`);
  process.exit(1);
}

function readJson(file) {
  try {
    return JSON.parse(fs.readFileSync(file, 'utf8'));
  } catch (e) {
    fail(`无法读取 ${file}：${e.message}`);
  }
}

// 插件目录由 Cursor 市场清单声明（source 为相对市场根的目录）
const market = readJson(path.join(marketRoot, '.cursor-plugin', 'marketplace.json'));
const entry = (market.plugins || [])[0];
if (!entry || !entry.name || !entry.source) fail('.cursor-plugin/marketplace.json 缺少插件条目');
const source = typeof entry.source === 'string' ? entry.source : entry.source.path;
const pluginDir = path.resolve(marketRoot, source);
if (path.relative(marketRoot, pluginDir).startsWith('..')) fail(`插件目录越界：${source}`);
if (!fs.existsSync(path.join(pluginDir, '.cursor-plugin', 'plugin.json'))) fail(`插件目录缺少 .cursor-plugin/plugin.json：${pluginDir}`);

const cursorHome = process.env.CURSOR_HOME || path.join(os.homedir(), '.cursor');
const localDir = path.join(cursorHome, 'plugins', 'local');
const linkPath = path.join(localDir, entry.name);

function sameDir(a, b) {
  try {
    return fs.realpathSync(a).toLowerCase() === fs.realpathSync(b).toLowerCase();
  } catch {
    return false;
  }
}

function removeLink() {
  let st;
  try {
    st = fs.lstatSync(linkPath);
  } catch {
    return 'absent';
  }
  if (st.isSymbolicLink()) {
    fs.unlinkSync(linkPath); // 只删联接本身，不触碰目标内容
    return 'unlinked';
  }
  // 实体目录（如旧版手工复制的副本）：移到插件扫描树之外备份（避免 Cursor 把备份当同名插件加载），绝不直接删除
  const backupRoot = path.join(cursorHome, 'plugin-backups');
  fs.mkdirSync(backupRoot, { recursive: true });
  const backup = path.join(backupRoot, `${entry.name}-${new Date().toISOString().replace(/[:.]/g, '-')}`);
  fs.renameSync(linkPath, backup);
  return `backed-up:${backup}`;
}

function ensureLink() {
  if (fs.existsSync(linkPath) && sameDir(linkPath, pluginDir)) return 'ok';
  const removed = removeLink();
  if (removed.startsWith('backed-up:')) console.log(`• 原有实体目录已备份：${removed.slice('backed-up:'.length)}`);
  fs.mkdirSync(localDir, { recursive: true });
  fs.symlinkSync(pluginDir, linkPath, process.platform === 'win32' ? 'junction' : 'dir');
  return 'linked';
}

if (args.has('--uninstall')) {
  const r = removeLink();
  console.log(r === 'absent' ? `• 未接入，无需移除：${linkPath}` : `✓ 已移除 Cursor 接入（${r}）`);
  process.exit(0);
}

if (args.has('--update')) {
  if (!fs.existsSync(path.join(marketRoot, '.git'))) fail('当前目录不是 git 克隆，无法 --update；请用 git clone 获取市场仓');
  try {
    execFileSync('git', ['-C', marketRoot, 'pull', '--ff-only'], { stdio: 'inherit' });
  } catch {
    fail('git pull 失败（检查网络与仓库访问权限，或本地是否有改动）');
  }
}

const state = ensureLink();
const version = readJson(path.join(pluginDir, '.cursor-plugin', 'plugin.json')).version || '?';
console.log(`✓ ${entry.name} ${version} 已接入 Cursor（${state === 'ok' ? '联接已就绪' : '联接已创建'}）`);
console.log(`  ${linkPath} → ${pluginDir}`);
console.log('  重启 Cursor 后生效；之后更新运行：node install-cursor.mjs --update');
