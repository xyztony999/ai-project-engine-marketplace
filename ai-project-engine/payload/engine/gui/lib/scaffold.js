'use strict';
const { t } = require('../../cli/lib/i18n');
// scaffold.js — 孵化向导骨架模板（engine-gui-improvements 01 §2 / 02 §1.1）
// 独立仓直建：在目标目录一步生成 .claude/ + profiles/<name>/ + knowledge/ + workspace/ + CLAUDE.md。
// 全部模板内置、无外部依赖；D-W6：失败不删目录（本模块自身只在落盘前校验）。
// 安全：name 经 NAME_RE 白名单（[a-z0-9-]，无 ./\ 可构造穿越），写入前再做根边界断言。

const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;
const KNOWLEDGE_SECTIONS = ['business-concepts', 'design-decisions', 'service-pool', 'architecture-choices'];
// profile.yaml workspace.stages 键 ←→ 落盘目录（对齐 02-profile-spec 契约与既有孵化实录）
const STAGE_DIRS = [
  ['architecture', 'workspace/00-architecture'],
  ['prd', 'workspace/02-detailed/prd'],
  ['api', 'workspace/02-detailed/api'],
  ['interaction', 'workspace/02-detailed/interaction'],
  ['reports', 'workspace/05-reports'],
];
const CONVENTIONS = ['03-common-enums.md', '04-business-enum.md', '05-select-service-pool.md'];

function validName(name) {
  return typeof name === 'string' && NAME_RE.test(name);
}

// 可建：目标不存在，或存在但为空目录（幂等重跑）
function targetReady(target) {
  let st = null;
  try { st = fs.statSync(target); } catch { return true; }
  if (!st.isDirectory()) return false;
  return fs.readdirSync(target).length === 0;
}

function profileYaml(name, title, stacks) {
  return `apiVersion: 1
profile:
  name: ${name}
  type: business
  title: ${title}
  depends: [${stacks.join(', ')}]

knowledge:
  inject: CLAUDE.md
  sections:
${KNOWLEDGE_SECTIONS.map((s) => `    ${s}: knowledge/${s}/index.md`).join('\n')}

workspace:
  root: workspace
  index: workspace/INDEX.md
  stages:
${STAGE_DIRS.map(([k, d]) => `    ${k}: ${d}`).join('\n')}
  conventions:
    enum_pool: workspace/01-solution/04-business-enum.md
    common_enums: workspace/01-solution/03-common-enums.md
    select_pool: workspace/01-solution/05-select-service-pool.md
`;
}

function indexYaml(name) {
  return `---
# ${name} 工作区索引（schema 见 engine/01-pipeline-definition.md §2.5；由孵化向导初始化，
# 流水线阶段状态随 /design、/feature、/validate 推进更新）
pipeline: []
reference:
  - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }
  - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }
  - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }
modules:
  - name: ${name}
    domain: core
    stages:
      requirement:  { status: todo, note: 待 /design（D0-D4） }
      api:          { status: todo, note: 随设计阶段生成 }
      interaction:  { status: todo, note: 随设计阶段生成 }
      backend:      { status: todo, note: 待 B1-B7（/feature） }
      frontend:     { status: todo, note: 待 F1-F4（/feature） }
      validation:   { status: todo, note: Gate 2 未执行 }
    gates:
      gate1: { status: pending, note: 待设计完成后 /validate }
      gate2: { status: pending, note: 待代码完成后 /validate }
---
`;
}

function claudemd(title) {
  return `# ${title}

业务项目仓（由 engine 工作台孵化向导创建；引擎不驻留本仓，栈资产经激活挂载）。

## Profile 绑定

当前激活：无（纯引擎态）

> 激活：/profile use <name>

## 文档

- profiles/<name>/workspace/ — 设计文档（00-architecture / 01-solution / 02-detailed / 05-reports）
- profiles/<name>/knowledge/ — 知识库四节（/profile kb 蒸馏）
`;
}

// 落盘序列：仅创建，不激活不注册（激活/注册由 server 编排，02 §2.2）。
// w() 内做根边界断言（纵深防御：name 白名单之上再拦一道）。
function scaffoldProject(target, { name, title, stacks, idea }) {
  if (!validName(name)) {
    const e = new Error(`项目名非法：${name}（需 ^[a-z][a-z0-9-]{1,31}$）`); e.code = 'E-WIZ-2'; throw e;
  }
  if (!targetReady(target)) {
    const e = new Error(t('srv.scaffold.targetExists', { n1: target })); e.code = 'E-WIZ-1'; throw e;
  }
  const rootAbs = path.resolve(target);
  const displayTitle = (title && title.trim()) || name;
  const files = [];
  const w = (rel, content) => {
    const abs = path.resolve(rootAbs, rel);
    if (!abs.startsWith(rootAbs + path.sep)) {
      const e = new Error(t('srv.scaffold.pathEscapes', { n1: rel })); e.code = 'E-WIZ-1'; throw e;
    }
    fs.mkdirSync(path.dirname(abs), { recursive: true });
    fs.writeFileSync(abs, content);
    files.push(rel.split(path.sep).join('/'));
  };

  w('.claude/settings.json', JSON.stringify({ env: {} }, null, 2) + '\n');
  // 布局（实施修正 D-W7a）：knowledge/ 与 workspace/ 位于 profiles/<name>/ 下——
  // core C-04/C-05 按 profiles/<name>/<rel> 解析（与既有孵化形态同构），仓根平铺会 FAIL 门禁。
  w(`profiles/${name}/profile.yaml`, profileYaml(name, displayTitle, stacks));
  // knowledge inject 目标（C-04）：profile 级知识注入文件，/profile kb 蒸馏的主战场
  w(`profiles/${name}/CLAUDE.md`, `# ${displayTitle} 知识注入\n\n> 占位骨架——由 /profile kb 蒸馏填充业务概念与决策。\n`);
  for (const sec of KNOWLEDGE_SECTIONS) {
    w(`profiles/${name}/knowledge/${sec}/index.md`, `# ${sec} 知识库\n\n> 占位骨架——由 /profile kb 在项目会话中蒸馏填充。\n\n- 待补充\n`);
  }
  w(`profiles/${name}/workspace/INDEX.md`, indexYaml(name));
  if (idea && idea.trim()) {
    w(`profiles/${name}/workspace/00-architecture/idea.md`, `# 想法（孵化种子）\n\n${idea.trim()}\n`);
  } else {
    w(`profiles/${name}/workspace/00-architecture/.gitkeep`, '');
  }
  for (const [, dir] of STAGE_DIRS.slice(1)) w(`profiles/${name}/${dir}/.gitkeep`, '');
  w(`profiles/${name}/workspace/01-solution/.gitkeep`, '');
  for (const conv of CONVENTIONS) {
    w(`profiles/${name}/workspace/01-solution/${conv}`, '# 占位\n\n（随 D2/D3 阶段填充）\n');
  }
  w('CLAUDE.md', claudemd(displayTitle));
  return { target: rootAbs, files };
}

// D-W4：git init 幂等（已存在 .git 或 git 不可用时跳过，不阻塞向导）
function gitInit(target) {
  if (fs.existsSync(path.join(target, '.git'))) return { initialized: false, reason: 'already' };
  const r = spawnSync('git', ['init'], { cwd: target, encoding: 'utf8', windowsHide: true });
  return r.status === 0
    ? { initialized: true }
    : { initialized: false, reason: r.error ? r.error.code : `exit ${r.status}` };
}

module.exports = { validName, targetReady, scaffoldProject, gitInit, NAME_RE };
