'use strict';
// 项目注册表：跨项目工作台的可管理仓清单（机器级配置 ~/.ai-project-engine/projects.json）
// 仅存路径、备注与开源手动标注；项目仓内的一切状态都由 lib/core 实时读取，注册表不是第二事实源。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');

const REGISTRY_DIR = path.join(os.homedir(), '.ai-project-engine');
const REGISTRY_FILE = path.join(REGISTRY_DIR, 'projects.json');

function idForRoot(absRoot) {
  return crypto.createHash('sha256').update(absRoot.toLowerCase()).digest('hex').slice(0, 12);
}

function load() {
  try {
    const data = JSON.parse(fs.readFileSync(REGISTRY_FILE, 'utf8'));
    return Array.isArray(data.projects) ? data : { projects: [] };
  } catch {
    return { projects: [] };
  }
}

function save(state) {
  fs.mkdirSync(REGISTRY_DIR, { recursive: true });
  const tmp = `${REGISTRY_FILE}.tmp-${process.pid}`;
  fs.writeFileSync(tmp, JSON.stringify({ version: 1, ...state }, null, 2) + '\n');
  fs.renameSync(tmp, REGISTRY_FILE);
}

function list() {
  return load().projects;
}

// 返回新条目；已存在（同 root）→ 幂等返回现有条目
// openSource（可选布尔）：手动开源标注；新条目带了才写入，已存在条目只在新请求真的带了布尔时覆盖（D-OS-3）
function add(absRoot, note, openSource) {
  const state = load();
  const id = idForRoot(absRoot);
  const existing = state.projects.find((p) => p.id === id);
  if (existing) {
    if (note) existing.note = note;
    if (typeof openSource === 'boolean') existing.openSource = openSource;
    save(state);
    return existing;
  }
  const entry = { id, root: absRoot, note: note || '', addedAt: new Date().toISOString() };
  if (typeof openSource === 'boolean') entry.openSource = openSource;
  state.projects.push(entry);
  save(state);
  return entry;
}

function remove(id) {
  const state = load();
  const before = state.projects.length;
  state.projects = state.projects.filter((p) => p.id !== id);
  save(state);
  return state.projects.length < before;
}

// 修改备注（空串=清除）；条目不存在返回 null
function updateNote(id, note) {
  const state = load();
  const entry = state.projects.find((p) => p.id === id);
  if (!entry) return null;
  entry.note = String(note || '');
  save(state);
  return entry;
}

// 修改开源手动标注（D-OS-3）：value 是 null 删键（回到自动识别），是布尔就赋值；条目不存在返回 null
function updateOpenSource(id, value) {
  const state = load();
  const entry = state.projects.find((p) => p.id === id);
  if (!entry) return null;
  if (value === null) delete entry.openSource;
  else if (typeof value === 'boolean') entry.openSource = value;
  save(state);
  return entry;
}

// 改绑路径（engine-gui-redesign 02 §3.3）：仅更新 root 指针，id/note/addedAt 不变
// （id 是注册表稳定键，不随 root 重算）；新 root 已被其他条目占用 → 返回 { clash: true }
function rebind(id, absRoot) {
  const state = load();
  const entry = state.projects.find((p) => p.id === id);
  if (!entry) return null;
  const clash = state.projects.some((p) => p.id !== id && p.root === absRoot);
  if (clash) return { clash: true };
  entry.root = absRoot;
  save(state);
  return entry;
}

module.exports = { list, add, remove, updateNote, updateOpenSource, rebind, idForRoot, REGISTRY_FILE };
