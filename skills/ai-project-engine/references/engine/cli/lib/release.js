'use strict';
// release.js — 引擎仓发版助手（只服务 ai-project-engine 引擎仓本身的两条版本线）
//   engine 线：v<版本>（manifest / cli package / gui package 三处 + README 徽章与版本节 + RELEASING 基线）
//   client 线：client-v<版本>（csproj <Version> + README 徽章与版本节 + RELEASING 基线）
// 版本号规则（RELEASING.md §二）：A.YYMM.C.D 四段纯数字（兼容读旧三段 A.YYMM.C，视同 D=0）。
// 功能发大版本（C+1、D 归 0，跨月 C 归 1）；小修复发小版本（D+1）。
// 只认引擎仓（isEngineRepo 通过才工作）：其他项目各有自己的 RELEASING.md 与版本规则，本模块不适用。

const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const VERSION_RE = /^(\d+)\.(\d{2})(0[1-9]|1[0-2])\.(\d+)(?:\.(\d+))?$/;
const ENGINE_RELEASING_MARK = 'ai-project-engine（引擎本体、统一插件市场、WinUI 桌面客户端）';

const readFile = (p) => fs.readFileSync(p, 'utf8');
const readJson = (p) => JSON.parse(readFile(p));

function git(root, args) {
  const r = spawnSync('git', args, { cwd: root, encoding: 'utf8' });
  return { ok: r.status === 0, out: (r.stdout || '').trim(), err: (r.stderr || '').trim() };
}

// 引擎仓判定：manifest 名 + 发布/客户端工作流与 csproj + 引擎版 RELEASING 标记（复制模式的项目仓自带项目自己的 RELEASING，会在这里被挡下）
function isEngineRepo(root) {
  const reasons = [];
  const mp = path.join(root, 'engine-manifest.json');
  if (!fs.existsSync(mp)) return { ok: false, reasons: ['engine-manifest.json missing'] };
  let m;
  try { m = readJson(mp); } catch { return { ok: false, reasons: ['engine-manifest.json unparsable'] }; }
  if (!m.engine || m.engine.name !== 'ai-project-engine') reasons.push('engine.name is not ai-project-engine');
  for (const rel of ['.github/workflows/publish-marketplace.yml', 'engine/gui-winui/EngineGuiWinUI.csproj', 'RELEASING.md']) {
    if (!fs.existsSync(path.join(root, rel))) reasons.push(`${rel} missing`);
  }
  const rp = path.join(root, 'RELEASING.md');
  if (fs.existsSync(rp) && !readFile(rp).includes(ENGINE_RELEASING_MARK)) reasons.push('RELEASING.md is not the engine repo policy');
  return { ok: reasons.length === 0, reasons };
}

function parseVersion(v) {
  const m = VERSION_RE.exec(String(v === undefined || v === null ? '' : v).trim());
  if (!m) return null;
  return {
    major: Number(m[1]),
    yymm: `${m[2]}${m[3]}`,
    feature: Number(m[4]),
    fix: m[5] === undefined ? 0 : Number(m[5]),
    fourPart: m[5] !== undefined,
  };
}

function yymmOf(date) {
  const y = String(date.getFullYear() % 100).padStart(2, '0');
  const mo = String(date.getMonth() + 1).padStart(2, '0');
  return `${y}${mo}`;
}

// 下一版号：默认小修复（D+1）；feature=true 发功能版（C+1、D=0）；
// 跨月（今天的 YYMM 更晚）归 新月份首功能版（C=1、D=0）；当前版本年月晚于今天 → 报错让用 --set
function nextVersion(current, date = new Date(), opts = {}) {
  const cur = parseVersion(current);
  if (!cur) return { error: 'current-invalid' };
  const today = yymmOf(date);
  const diff = Number(today) - Number(cur.yymm);
  if (diff === 0) {
    if (opts.feature) return { version: `${cur.major}.${cur.yymm}.${cur.feature + 1}.0`, kind: 'feature' };
    return { version: `${cur.major}.${cur.yymm}.${cur.feature}.${cur.fix + 1}`, kind: 'fix' };
  }
  if (diff > 0) return { version: `${cur.major}.${today}.1.0`, kind: 'feature' };
  return { error: 'month-earlier', today };
}

function replaceOnce(text, find, repl) {
  const n = text.split(find).length - 1;
  if (n !== 1) return null;
  return text.replace(find, repl);
}

function engineEdits(oldV, newV) {
  return [
    { file: 'engine-manifest.json', find: `"version": "${oldV}"`, replace: `"version": "${newV}"` },
    { file: 'engine/cli/package.json', find: `"version": "${oldV}"`, replace: `"version": "${newV}"` },
    { file: 'engine/gui/package.json', find: `"version": "${oldV}"`, replace: `"version": "${newV}"` },
    { file: 'README.md', find: `badge/engine-${oldV}-blue`, replace: `badge/engine-${newV}-blue` },
    { file: 'README.md', find: `- **引擎**：\`${oldV}\``, replace: `- **引擎**：\`${newV}\`` },
    { file: 'README.en.md', find: `badge/engine-${oldV}-blue`, replace: `badge/engine-${newV}-blue` },
    { file: 'README.en.md', find: `engine \`v*\` (plugins & marketplace, current baseline \`${oldV}\`)`, replace: `engine \`v*\` (plugins & marketplace, current baseline \`${newV}\`)` },
    { file: 'RELEASING.md', find: `- 当前基线：\`${oldV}\`（此前`, replace: `- 当前基线：\`${newV}\`（此前` },
  ];
}

function clientEdits(oldV, newV) {
  return [
    { file: 'engine/gui-winui/EngineGuiWinUI.csproj', find: `<Version>${oldV}</Version>`, replace: `<Version>${newV}</Version>` },
    { file: 'README.md', find: `badge/client-${oldV}-blue`, replace: `badge/client-${newV}-blue` },
    { file: 'README.md', find: `- **桌面客户端**：\`${oldV}\``, replace: `- **桌面客户端**：\`${newV}\`` },
    { file: 'README.en.md', find: `badge/client-${oldV}-blue`, replace: `badge/client-${newV}-blue` },
    { file: 'README.en.md', find: `client \`client-v*\` (current baseline \`${oldV}\`)`, replace: `client \`client-v*\` (current baseline \`${newV}\`)` },
    { file: 'RELEASING.md', find: `- 当前基线：\`${oldV}\`（客户端`, replace: `- 当前基线：\`${newV}\`（客户端` },
  ];
}

const fail = (code, detail) => ({ ok: false, code, detail });

function planRelease(root, opts = {}) {
  const eng = isEngineRepo(root);
  if (!eng.ok) return fail('notEngine', eng.reasons.join(', '));
  const line = opts.line;
  if (line !== 'engine' && line !== 'client') return fail('line');
  const st = git(root, ['status', '--porcelain']);
  if (!st.ok) return fail('git', st.err);
  if (st.out) return fail('dirty');

  let current;
  if (line === 'engine') {
    const m = readJson(path.join(root, 'engine-manifest.json'));
    const c = readJson(path.join(root, 'engine/cli/package.json'));
    const g = readJson(path.join(root, 'engine/gui/package.json'));
    current = m.engine.version;
    if (c.version !== current || g.version !== current) {
      return fail('mismatch', { manifest: current, cli: c.version, gui: g.version });
    }
  } else {
    const md = readFile(path.join(root, 'engine/gui-winui/EngineGuiWinUI.csproj')).match(/<Version>([^<]+)<\/Version>/);
    if (!md) return fail('setInvalid', 'csproj <Version> not found');
    current = md[1].trim();
  }
  if (!parseVersion(current)) return fail('setInvalid', current);

  let next;
  let kind = 'fix';
  if (opts.set !== undefined && opts.set !== null) {
    const raw = String(opts.set).trim();
    const p = parseVersion(raw);
    if (!p || !p.fourPart) return fail('setInvalid', raw);
    next = raw;
  } else {
    const nv = nextVersion(current, opts.date || new Date(), { feature: !!opts.feature });
    if (nv.error === 'month-earlier') return fail('monthEarlier', { current, today: nv.today });
    if (nv.error) return fail('setInvalid', current);
    next = nv.version;
    kind = nv.kind || 'fix';
  }
  const tag = (line === 'engine' ? 'v' : 'client-v') + next;
  const tg = git(root, ['tag', '-l', tag]);
  if (tg.out) return fail('tagExists', tag);

  const edits = line === 'engine' ? engineEdits(current, next) : clientEdits(current, next);
  return { ok: true, line, root, current, next, kind, tag, edits };
}

function applyRelease(root, plan) {
  const changed = [];
  for (const e of plan.edits) {
    const abs = path.join(root, e.file);
    let text;
    try { text = readFile(abs); } catch (err) { return fail('applyEdit', { file: e.file, find: e.find, error: err.message }); }
    const nextText = replaceOnce(text, e.find, e.replace);
    if (nextText === null) return fail('applyEdit', { file: e.file, find: e.find });
    fs.writeFileSync(abs, nextText);
    if (!changed.includes(e.file)) changed.push(e.file);
  }
  return { ok: true, changed };
}

// --apply：git add 改过的文件并提交；--tag：再打 tag，推送分支与 tag（触发对应 CI）
function commitRelease(root, plan, { tag = false } = {}) {
  const files = [...new Set(plan.edits.map((e) => e.file))];
  let r = git(root, ['add', '--', ...files]);
  if (!r.ok) return fail('git', r.err);
  const body = [
    `- 版本 ${plan.current} → ${plan.next}（${plan.line} 线）`,
    `- bump：${files.join('、')}`,
    '',
    '来源：ai-project-engine 引擎会话改动。',
  ].join('\n');
  r = git(root, ['commit', '-m', `chore(release): ${plan.tag}`, '-m', body]);
  if (!r.ok) return fail('git', r.err);
  const sha = git(root, ['rev-parse', '--short', 'HEAD']).out;
  const branch = git(root, ['rev-parse', '--abbrev-ref', 'HEAD']).out;
  if (!tag) return { ok: true, sha, branch, tagged: null };
  r = git(root, ['tag', plan.tag]);
  if (!r.ok) return fail('git', r.err);
  r = git(root, ['push', 'origin', branch]);
  if (!r.ok) return fail('git', r.err);
  r = git(root, ['push', 'origin', plan.tag]);
  if (!r.ok) return fail('git', r.err);
  return { ok: true, sha, branch, tagged: plan.tag };
}

module.exports = { isEngineRepo, parseVersion, yymmOf, nextVersion, planRelease, applyRelease, commitRelease, ENGINE_RELEASING_MARK };
