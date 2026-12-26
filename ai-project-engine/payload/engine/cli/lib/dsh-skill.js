'use strict';
// dsh-skill.js — DeepSeek Harness（DSH）自包含技能生成：
// DSH 的技能发现走 ~/.agents/skills/<name>/SKILL.md（复制安装，脱离仓库布局），
// 因此技能必须自包含——本模块在市场根生成 skills/ai-project-engine/（SKILL.md 路由
// 总入口 + references/ 精简资产）。安装：npx skills add <市场仓>、手动 cp、或
// dsh plugin add <市场仓>（后者走 .agents/plugins/marketplace.json 整插件路径，v1.0.1 起已有）。
// 与 Codex 路由技能（依赖插件布局内 ../../payload）互补：本产物零外部路径依赖。

const fs = require('node:fs');
const path = require('node:path');
const { copyTree } = require('./copy-tree.js');

// references 精简资产：命令/技能/规则/代理 + 引擎手册与 cli，外加 cli 运行时要加载的 gui/lib。
// doccenter 相对 cli/lib 加载 domains/docs/doccenter/md/registry；stack scaffold 加载 stack-scaffold。
// GUI 前端、server 与 design 维护文档不进这个包。
const COPY_MAP = [
  ['commands', 'references/commands'],
  ['skills', 'references/skills'],
  ['rules', 'references/rules'],
  ['agents', 'references/agents'],
  ['engine-manifest.json', 'references/engine-manifest.json'],
];
const ENGINE_COPY = [
  'engine/01-pipeline-definition.md', 'engine/02-profile-spec.md', 'engine/03-extension-guide.md',
  'engine/04-asset-migration.md', 'engine/05-workflow-adapter.md', 'engine/README.md', 'engine/INDEX.md',
  'engine/workflows/', 'engine/cli/',
  'engine/gui/lib/domains.js', 'engine/gui/lib/docs.js', 'engine/gui/lib/doccenter.js',
  'engine/gui/lib/md.js', 'engine/gui/lib/registry.js', 'engine/gui/lib/stack-scaffold.js',
];

const SKILL_BODY = `# AI Project Engine（DSH 技能形态）

> 本技能目录**自包含**：SKILL.md 所在目录即为技能根，全部资产在 \`references/\` 下。
> 目标项目仓是用户正在操作的工作区，二者不得混淆；所有 engine-cli 操作显式传 \`--root "<目标项目绝对路径>"\`。

## 引擎入口

- 规则（先读）：\`references/rules/engine-rules.md\`；引擎清单：\`references/engine-manifest.json\`
- engine-cli（确定性操作）：\`node <本技能目录>/references/engine/cli/bin/engine-cli.js\`
  （doctor / list / check / use / off / sync / doccenter / stack / pack；\`--json\` 机器可读；退出码 0/1/2/3）
- 操作手册（面向人，含排障 FAQ）：\`references/manual/\` 未随精简打包时以 \`references/engine/\` 手册族为准

## 意图路由

按用户意图读取对应文件并**按其流程执行当前请求**：

| 用户想做的事 | 读取并执行 |
|--------------|-----------|
| 管理/激活/校验 profile（列表·创建·知识冷启动·use·off·sync） | \`references/commands/profile.md\` |
| 只做设计（D0-D4 + Gate 1） | \`references/commands/design.md\` + \`references/skills/design/SKILL.md\`（方法论在 d1~d4 分册按需加载） |
| 端到端流水线（设计→代码→双门控） | \`references/commands/pipeline.md\`（遇到 pipeline agent 读 \`references/agents/pipeline.md\`） |
| 只生成后端代码（B1-B7，按激活栈编排） | \`references/commands/feature.md\` |
| 验收门控（Gate 2） | \`references/commands/validate.md\` + \`references/skills/validation/SKILL.md\` |
| 修一个问题 / 做小改动（轻量，不跑全量门控） | \`references/commands/fix.md\` + \`references/skills/fix/SKILL.md\` |
| 看一眼改动有没有问题（轻量代码评审，只评不改） | \`references/commands/review.md\` + \`references/skills/review/SKILL.md\` |
| 技术栈管理（list/search/install/update/remove/scaffold/adopt；remove 别名 delete/uninstall，forget 为弃用别名） | \`references/commands/stack.md\` |

## 执行纪律

1. 项目状态（\`.claude/settings.json\`、\`.claude/.profile-mounts.json\`、CLAUDE.md Profile 绑定节）不会自动加载——
   执行阶段前**显式读取**；业务 profile 从项目 \`profiles/\` 解析，技术栈来自本地用户栈库（\`~/.ai-project-engine/stacks\`），缺栈用 \`engine-cli stack install <name>\` 从独立栈仓安装（或客户端技术栈广场）。
2. 槽位（{ws.*}/{stack.*}/{engine.*} 等）按激活 profile 的 manifest 心智替换后执行；未激活引导用户先 use。
3. 执行方式在入口探测后选择（\`references/engine/05-workflow-adapter.md\` §1-§2、§9-§10）：本会话有 \`workflow\` 工具 → 可选工作流模式，
   模板在 \`references/engine/workflows/dsh-design.js\`（设计四阶段）、\`dsh-code.js\`（前后端并行）与 \`dsh-fix.js\`（修复；/fix 点名工作流时用），门控与命令检查回到主会话做；
   有 \`subagent\` 工具 → 可选多代理模式（主会话编排、各阶段派子代理）；都没有 → 当前会话执行。
4. 子代理不向用户提问；派生指令要自包含（资产文件路径、产物落点、状态写回要求）。产物落点与状态写回协议在任何方式下不变。
`;

function buildDshSkill(marketDir, pluginDir, manifest) {
  const payload = path.join(pluginDir, 'payload');
  const name = manifest.engine.name;
  const skillDir = path.join(marketDir, 'skills', name);
  if (fs.existsSync(skillDir)) fs.rmSync(skillDir, { recursive: true, force: true });
  fs.mkdirSync(skillDir, { recursive: true });
  let files = 0;
  // 手册整目录（manual/ 若在 payload/engine/manual）
  const manualDir = path.join(payload, 'engine', 'manual');
  if (fs.existsSync(manualDir)) {
    files += copyTree(manualDir, path.join(skillDir, 'references', 'manual'));
  }
  for (const [src, dst] of COPY_MAP) files += copyTree(path.join(payload, src), path.join(skillDir, dst));
  for (const rel of ENGINE_COPY) {
    const srcAbs = path.join(payload, rel);
    if (fs.existsSync(srcAbs)) files += copyTree(srcAbs, path.join(skillDir, 'references', rel));
  }
  const description = 'AI 工程化流水线引擎：需求→设计(D0-D4)→代码生成→双门控交付；profile 管理 /design /pipeline /feature /validate /review /fix /stack 全流程';
  fs.writeFileSync(path.join(skillDir, 'SKILL.md'), `---\nname: ${name}\ndescription: ${description}\n---\n\n${SKILL_BODY}`);

  // ---- DSH 技能 provider 插件（官方 @deepseek-ai/dsh-skill-badge 同构）----
  // dsh plugin add <git> = pnpm git 依赖装包根；dsh.bundle.patch 使其成为 profile layer（缺此声明只会装成普通依赖）。
  // 入口 JS 向 ctx.skills.registerProvider 注册本技能（resourceBase=技能目录，references/ 资产可寻址）。
  files += writeDshProvider(marketDir, name, description, manifest);
  return files + 1;
}

function writeDshProvider(marketDir, name, description, manifest) {
  const pkgName = manifest.engine.name + '-marketplace'; // 与仓库名一致（pnpm git 依赖的包名）
  fs.writeFileSync(path.join(marketDir, 'package.json'), JSON.stringify({
    name: pkgName,
    version: manifest.engine.version,
    description,
    private: true,
    license: 'MIT',
    type: 'module',
    main: 'dsh-plugin/index.js',
    dsh: { bundle: { patch: './cordis.patch.yml' } },
    peerDependencies: { '@deepseek-ai/dsh-skill': '*', '@deepseek-ai/cordis': '*' },
  }, null, 2) + '\n');
  fs.writeFileSync(path.join(marketDir, 'cordis.patch.yml'), [
    '# Bundle patch layer：注册 ai-project-engine 技能 provider（dsh-plugin/index.js）',
    '- insert:',
    `    - id: ${name}`,
    `      name: '${pkgName}'`,
    '',
  ].join('\n'));
  fs.mkdirSync(path.join(marketDir, 'dsh-plugin'), { recursive: true });
  fs.writeFileSync(path.join(marketDir, 'dsh-plugin', 'index.js'), [
    '// ai-project-engine 技能 provider（官方 @deepseek-ai/dsh-skill-badge 同构，纯 JS 无构建）。',
    "import { readFile } from 'node:fs/promises'",
    "import { fileURLToPath } from 'node:url'",
    "import { BUNDLED_SKILL_RANK } from '@deepseek-ai/dsh-skill'",
    '',
    `const PROVIDER_NAME = '${name}'`,
    "const SKILL_URL = new URL('../skills/" + name + "/SKILL.md', import.meta.url)",
    'const RESOURCE_BASE = {',
    "  kind: 'directory',",
    "  path: fileURLToPath(new URL('../skills/" + name + "/', import.meta.url)),",
    '}',
    'const DESCRIPTION = ' + JSON.stringify(description),
    'const CANDIDATE = {',
    `  name: '${name}',`,
    '  description: DESCRIPTION,',
    "  invocation: { modelInvocable: true, userInvocable: true },",
    '  provider: PROVIDER_NAME,',
    "  source: 'bundled',",
    '  resourceBase: RESOURCE_BASE,',
    '  rank: BUNDLED_SKILL_RANK,',
    '  locator: SKILL_URL,',
    '}',
    'const provider = {',
    '  name: PROVIDER_NAME,',
    '  list: () => Promise.resolve([CANDIDATE]),',
    '  async get(_candidate) {',
    '    return {',
    '      name: CANDIDATE.name,',
    '      description: CANDIDATE.description,',
    '      invocation: CANDIDATE.invocation,',
    '      provider: CANDIDATE.provider,',
    '      source: CANDIDATE.source,',
    '      resourceBase: RESOURCE_BASE,',
    "      content: await readFile(SKILL_URL, 'utf8'),",
    '    }',
    '  },',
    '}',
    `export const name = '${name}'`,
    "export const inject = ['skills']",
    'export function apply(ctx) {',
    '  ctx.skills.registerProvider(() => provider)',
    '}',
    '',
  ].join('\n'));
  return 3;
}

module.exports = { buildDshSkill };
