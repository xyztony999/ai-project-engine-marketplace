'use strict';
const { t } = require('../../cli/lib/i18n');
// stack-scaffold.js — 技术栈骨架生成（engine-gui-stacks 01 §3 / 02 §1.3，D-S4/D-S5/D-SM-7）
// 新栈建在本地用户栈库 <stacks>/<name>/（D-SM-13.5）；模板正文槽位化（零栈专名——C-09 教训内置，新建即 check PASS）。
// 安全：name 经 NAME_RE 白名单（无 ./\ 可构造穿越）；写入前根边界断言。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { spawnSync } = require('node:child_process');

const NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;
const ENV_RE = /^[A-Z][A-Z0-9_]*$/;
const LAYERS = ['backend', 'frontend'];

function validName(name) {
  return typeof name === 'string' && NAME_RE.test(name);
}

// 请求体校验（02 §1.3）→ {name, title, layers, requiresEnv}；非法抛 E-STK-2/E-STK-3
function normalizeRequest(body) {
  const name = body && body.name;
  if (!validName(name)) {
    const e = new Error(t('srv.stackScaffold.badName', { n1: name })); e.code = 'E-STK-2'; throw e;
  }
  let layers = Array.isArray(body.layers) ? body.layers.map(String) : [];
  if (!layers.length) layers = ['backend'];
  const badLayer = layers.find((l) => !LAYERS.includes(l));
  if (badLayer) {
    const e = new Error(t('srv.stackScaffold.badLayer', { n1: badLayer, n2: LAYERS.join(', ') })); e.code = 'E-STK-3'; throw e;
  }
  layers = [...new Set(layers)];
  const requiresEnv = Array.isArray(body.requiresEnv) ? body.requiresEnv.map(String) : [];
  const badEnv = requiresEnv.find((k) => !ENV_RE.test(k));
  if (badEnv) {
    const e = new Error(t('srv.stackScaffold.badEnv', { n1: badEnv })); e.code = 'E-STK-3'; throw e;
  }
  const title = (typeof body.title === 'string' && body.title.trim()) || name;
  const authorRaw = typeof body.author === 'string' ? body.author.trim() : '';
  const author = authorRaw ? Array.from(authorRaw).slice(0, 80).join('') : undefined;
  return { name, title, layers, requiresEnv: [...new Set(requiresEnv)], ...(author ? { author } : {}) };
}

// 本机 git user.name（与 lib/scaffold.js 的 gitUserName 同源同算法；读不到返回 null）
function gitUserName({ cwd, env, timeout } = {}) {
  try {
    const r = spawnSync('git', ['config', '--get', 'user.name'], {
      cwd: cwd || os.homedir(),
      env: env || process.env,
      timeout: typeof timeout === 'number' ? timeout : 3000,
      encoding: 'utf8',
      windowsHide: true,
    });
    if (r.error || r.status !== 0 || typeof r.stdout !== 'string') return null;
    const name = r.stdout.trim();
    return name || null;
  } catch {
    return null;
  }
}

function rulesTemplate(layer) {
  // 槽位化：正文不出现栈专名（"本栈"措辞）
  const copySection = layer === 'backend'
    ? `## 面向用户的错误消息（去 AI 味，机制源 engine-rules ER-04）

- 待补充：本栈错误消息结构（用户可见 message 字段与日志分离；消息直白说清原因与出路）
- 禁 emoji/感叹号堆叠、空洞夸赞、系统腔/翻译腔；日志不受此约束
`
    : `## 用户可见文案（去 AI 味，机制源 engine-rules ER-04）

- 待补充：本栈组件词表（消息/确认框/校验提示/placeholder/空状态）与文案规约
- 禁 emoji/感叹号堆叠、空洞夸赞与同义反复、系统腔/翻译腔；文案说清结果/原因/下一步
`;
  return `# ${layer === 'backend' ? '后端' : '前端'}编码规则（本栈）

> **层级**：L2 技术栈 profile 规则，随栈激活挂载生效。

## 编码规约

- 待补充：语言/框架版本与基础风格

## 目录结构

- 待补充：本栈约定的工程目录与命名

${copySection}
## 构建与门禁

- 待补充：构建命令、类型检查、测试门禁
`;
}

function skillTemplate() {
  return `---
name: stack-specs
description: 本栈编码规约与生成模板统一技能（随栈激活挂载）
---

# 本栈规约（skills）

> **层级**：L2 技术栈 profile skills，随栈激活挂载。

## 规约索引

- 待补充：规则正文见配套 rules（挂载于 .claude/rules/）

## 使用时机

- 待补充：/feature 代码生成时由栈链注入
`;
}

function profileYaml({ name, title, layers, requiresEnv, author }) {
  const rulesRefs = layers.map((l) => `rules/${l}-rules.md`);
  return `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: ${title}
  depends: []
${author ? `  author: ${author}\n` : ''}  version: 0.1.0

stack:
  layers: [${layers.join(', ')}]${requiresEnv.length ? `\n  requires_env: [${requiresEnv.join(', ')}]` : ''}

assets:
  rules:
${rulesRefs.map((r) => `    - ${r}`).join('\n')}
  skills:
    - skills/stack-specs
`;
}

// 落盘：仅创建（占用预检 E-STK-1）；不激活不触碰项目仓（D-S4）。
// baseDir 为本地用户栈库根（D-SM-7/D-SM-10）：写到 <baseDir>/<name>/。
function scaffoldStack(baseDir, req) {
  const rootAbs = path.resolve(baseDir);
  const dir = path.join(rootAbs, req.name);
  if (!dir.startsWith(rootAbs + path.sep)) {
    const e = new Error(t('srv.stackScaffold.pathEscapes', { n1: req.name })); e.code = 'E-STK-1'; throw e;
  }
  if (fs.existsSync(dir)) {
    const e = new Error(t('srv.stackScaffold.nameTaken', { n1: req.name })); e.code = 'E-STK-1'; throw e;
  }
  const files = [];
  const w = (rel, content) => {
    const abs = path.resolve(dir, rel);
    if (!abs.startsWith(dir + path.sep)) {
      const e = new Error(t('srv.stackScaffold.pathEscapes', { n1: rel })); e.code = 'E-STK-1'; throw e;
    }
    fs.mkdirSync(path.dirname(abs), { recursive: true });
    fs.writeFileSync(abs, content);
    files.push(rel.split(path.sep).join('/'));
  };
  w('profile.yaml', profileYaml(req));
  for (const layer of req.layers) w(`rules/${layer}-rules.md`, rulesTemplate(layer));
  w('skills/stack-specs/SKILL.md', skillTemplate());
  return { dir, files };
}

module.exports = { validName, normalizeRequest, scaffoldStack, gitUserName, NAME_RE };
