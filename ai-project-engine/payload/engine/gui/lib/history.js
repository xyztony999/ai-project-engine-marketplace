'use strict';
const { t } = require('../../cli/lib/i18n');
// history.js — 操作历史（engine-gui-improvements 01 §6 / 02 §1.3，决策 D-H1）
// 存储：~/.ai-project-engine/history/<projectId>.jsonl（GUI 侧，项目仓零新增）；
// 追加写 + 500 条滚动截断（超限重写，惰性触发——每次 append 检查，超出 600 才裁到 500）。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const HISTORY_DIR = path.join(os.homedir(), '.ai-project-engine', 'history');
const KEEP = 500;   // 设计上限（02 §1.3）
const TRIM_AT = 600; // 触发线（避免每次重写）
const ACTIONS = new Set(['wizard', 'activate', 'off', 'sync', 'fix', 'doc-edit']);

function fileFor(projectId) {
  return path.join(HISTORY_DIR, `${String(projectId).replace(/[^0-9a-f]/g, '')}.jsonl`);
}

function append(projectId, entry) {
  if (!ACTIONS.has(entry.action)) throw new Error(t('srv.hist.unknownAction', { n1: entry.action }));
  const file = fileFor(projectId);
  fs.mkdirSync(HISTORY_DIR, { recursive: true });
  const line = JSON.stringify({ ts: new Date().toISOString(), ...entry }) + '\n';
  let lines = [];
  try { lines = fs.readFileSync(file, 'utf8').split('\n').filter(Boolean); } catch { /* 新文件 */ }
  lines.push(line.trim());
  if (lines.length > TRIM_AT) lines = lines.slice(lines.length - KEEP);
  fs.writeFileSync(file, lines.join('\n') + '\n'); // 条目量小，整体重写即可
  return true;
}

function read(projectId, limit = 50) {
  let lines;
  try { lines = fs.readFileSync(fileFor(projectId), 'utf8').split('\n').filter(Boolean); } catch { return []; }
  const cap = Math.min(Math.max(1, limit), 200);
  return lines.slice(-cap).reverse().map((l) => {
    try { return JSON.parse(l); } catch { return null; }
  }).filter(Boolean);
}

module.exports = { append, read, HISTORY_DIR };
