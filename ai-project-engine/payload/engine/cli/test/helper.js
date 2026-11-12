'use strict';
// 测试 fixture：在临时目录搭建最小可用引擎仓（copy 挂载模式，健康态）
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const STACK_YAML = `apiVersion: 1
profile:
  name: stack-a
  type: techstack
  title: 测试栈 A
  depends: []

stack:
  layers: [backend]
  requires_env: [BACKEND_ROOT]

assets:
  skills:
    - skills/sk-a
  rules:
    - rules/r.md
`;

const DEMO_YAML = `apiVersion: 1
profile:
  name: demo
  type: business
  title: 演示业务
  depends: [stack-a]

knowledge:
  inject: CLAUDE.md
  sections:
    business-concepts: knowledge/business-concepts/index.md
    design-decisions: knowledge/design-decisions/index.md

workspace:
  root: workspace
  index: workspace/INDEX.md
  stages:
    architecture: workspace/00-architecture
    prd: workspace/02-detailed/prd
    api: workspace/02-detailed/api
    interaction: workspace/02-detailed/interaction
    reports: workspace/05-reports
  conventions:
    enum_pool: workspace/01-solution/enum-pool.md
    common_enums: workspace/01-solution/common-enums.md
    select_pool: workspace/01-solution/select-pool.md

slots:
  cli_entry: bin/demo.js
`;

const RULE_V1 = '# r\n规则内容 v1\n';
const SKILL_V1 = '# sk-a\n技能内容 v1\n';

function write(file, content) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, content);
}

// 健康态微型仓：active='demo'，栈 stack-a，两条 copy 挂载记录且磁盘一致
function mkRepo(opts = {}) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-cli-test-'));
  const active = opts.active !== undefined ? opts.active : 'demo';
  const stacks = opts.stacks !== undefined ? opts.stacks : ['stack-a'];

  write(path.join(dir, 'profiles/stack-a/profile.yaml'), STACK_YAML);
  write(path.join(dir, 'profiles/stack-a/rules/r.md'), RULE_V1);
  write(path.join(dir, 'profiles/stack-a/skills/sk-a/SKILL.md'), SKILL_V1);
  write(path.join(dir, 'profiles/demo/profile.yaml'), DEMO_YAML);
  write(path.join(dir, 'profiles/demo/CLAUDE.md'), '# demo 知识注入\n');
  // 契约要求的知识/工作区/规范文件（check C-04~C-06/C-10/C-11 全绿所需）
  write(path.join(dir, 'profiles/demo/knowledge/business-concepts/index.md'), '# 业务概念\n');
  write(path.join(dir, 'profiles/demo/knowledge/design-decisions/index.md'), '# 设计决策\n');
  write(path.join(dir, 'profiles/demo/knowledge/source-index.md'), '# 材料登记\n\n| 材料 | 类型 | 日期 |\n|------|------|------|\n| 需求文档.md | 需求 | 2026-09-25 |\n');
  for (const stage of ['00-architecture', '02-detailed/prd', '02-detailed/api', '02-detailed/interaction', '05-reports']) {
    write(path.join(dir, `profiles/demo/workspace/${stage}/.gitkeep`), '');
  }
  for (const conv of ['enum-pool.md', 'common-enums.md', 'select-pool.md']) {
    write(path.join(dir, `profiles/demo/workspace/01-solution/${conv}`), '# 占位\n');
  }
  write(path.join(dir, 'profiles/demo/workspace/INDEX.md'), '---\nmodules:\n  - name: mod-a\n    stages:\n      backend: { status: todo }\n---\n');

  const records = active
    ? [
        { layer: 'stack-a', src: 'profiles/stack-a/rules/r.md', dst: '.claude/rules/r.md', mode: 'copy' },
        { layer: 'stack-a', src: 'profiles/stack-a/skills/sk-a', dst: '.claude/skills/sk-a', mode: 'copy' },
      ]
    : [];
  write(path.join(dir, 'engine-manifest.json'), JSON.stringify({
    apiVersion: 1,
    engine: { name: 'test-engine', version: '0.0.1' },
    docs: { 'profile-spec': 'engine/02-profile-spec.md' },
    tools: { cli: 'engine/cli/bin/engine-cli.js' },
    ownership: { engine: ['engine/'], project: ['profiles/'] },
  }, null, 2));
  write(path.join(dir, '.claude/.profile-mounts.json'), JSON.stringify({
    apiVersion: 1,
    active,
    stacks: active ? stacks : [],
    mounts: records,
    claudemd_imports: active ? ['@profiles/demo/CLAUDE.md'] : [],
    created_with: 'engine-cli-test',
    ts: '2026-09-25T00:00:00+08:00',
  }, null, 2));
  write(path.join(dir, '.claude/settings.json'), JSON.stringify({
    env: { ACTIVE_PROFILE: active, ACTIVE_STACKS: active ? stacks.join(',') : '', BACKEND_ROOT: '/tmp/demo-backend' },
  }, null, 2));

  if (active) {
    write(path.join(dir, '.claude/rules/r.md'), RULE_V1);
    write(path.join(dir, '.claude/skills/sk-a/SKILL.md'), SKILL_V1);
  }

  const inject = active ? [`@profiles/${active}/CLAUDE.md`] : [];
  write(path.join(dir, 'CLAUDE.md'), [
    '# fixture repo',
    '',
    '## Profile 绑定',
    '',
    `当前激活：${active ? `**${active}**（business，depends: ${stacks.join(', ')}）` : '无（纯引擎态）'}`,
    '',
    ...inject,
    '',
    `> manifest：profiles/${active || '-'}/profile.yaml`,
    '',
    '## 其他节',
    '',
    '正文',
    '',
  ].join('\n'));

  return dir;
}

module.exports = { mkRepo, write, RULE_V1, SKILL_V1 };
