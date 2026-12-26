'use strict';

const fs = require('node:fs');
const path = require('node:path');
const { t } = require('./i18n');

// Codex discovers skills, not Claude slash commands, agents or rules.
// Keep the engine payload intact and expose small routing skills.
function buildCodexSkills(outDir) {
  const payload = path.join(outDir, 'payload');
  const entries = new Map();
  const commands = path.join(payload, 'commands');
  if (fs.existsSync(commands)) {
    for (const file of fs.readdirSync(commands).filter((f) => f.endsWith('.md'))) {
      entries.set(path.basename(file, '.md'), `commands/${file}`);
    }
  }
  const skills = path.join(payload, 'skills');
  if (fs.existsSync(skills)) {
    for (const name of fs.readdirSync(skills)) {
      if (!entries.has(name) && fs.existsSync(path.join(skills, name, 'SKILL.md'))) {
        entries.set(name, `skills/${name}/SKILL.md`);
      }
    }
  }
  let files = 0;
  const outAbs = path.resolve(outDir); // 锚定输出根：写路径 containment 校验基准
  for (const [name, source] of entries) {
    // 包含校验防线：source/name 派生自 readdir 但仍显式锚定（防路径穿越，与 core within() 同语义）
    for (const seg of [name, source]) {
      if (path.isAbsolute(seg) || seg.split(/[\\/]/).includes('..')) {
        throw new Error(t('cli.codex.invalidAssetPath', { n1: seg }));
      }
    }
    const original = fs.readFileSync(path.join(payload, source), 'utf8');
    const description = original.match(/^description:\s*(.+)$/m)?.[1] || `AI Project Engine ${name} workflow`;
    const dir = path.join(outAbs, 'skills', name);
    if (!path.resolve(dir).startsWith(outAbs + path.sep)) {
      throw new Error(t('cli.codex.pathEscapes', { n1: dir }));
    }
    fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(path.join(dir, 'SKILL.md'), [
      '---', `name: ${name}`, `description: ${description}`, '---', '',
      `# AI Project Engine: ${name}`, '',
      '本文件所在目录向上两级为插件根；引擎根固定为插件根下的 payload/。',
      '以本技能文件的绝对路径解析插件文件；目标项目根是用户正在操作的工作区，二者不得混淆。',
      '先读 ../../payload/rules/engine-rules.md（存在时）与 ../../payload/engine-manifest.json。',
      '所有 engine-cli 操作使用 payload 内的入口，并显式传 --root "<目标项目绝对路径>"。',
      '项目 .claude/settings.json、.claude/.profile-mounts.json 和 CLAUDE.md 是引擎兼容状态，由 CLI 维护。',
      'Codex 不会自动加载这些文件。执行阶段前读取项目 CLAUDE.md 的 Profile 绑定节、',
      '.claude/settings.json 与挂载记录，显式加载激活链的规则、知识注入、技能和 agent 文件。',
      '业务 profile 从项目 profiles/ 解析；技术栈来自本地用户栈库（~/.ai-project-engine/stacks），缺栈用 engine-cli stack install <name> 从独立栈仓安装（或客户端技术栈广场）。',
      `读取 ../../payload/${source}，按其中流程执行当前用户输入。`,
      '其中 $ARGUMENTS 表示本次技能调用的用户参数；/profile、/design 等表示相应工作流，使用对应技能或直接读取其文件。',
      '遇到调用 pipeline agent，读取 ../../payload/agents/pipeline.md 并执行编排流程。',
      '其他 agent/skill 按激活链挂载路径读取；可用子代理时委派，否则在当前会话执行相同职责，不假设 Claude 工具存在。',
      '执行方式在入口探测后选择（payload/engine/05-workflow-adapter.md §1-§2、§10）：Codex 没有工作流工具，不提供工作流模式；',
      '有 spawn_agent 工具时可提供多代理模式（主会话编排、各阶段派子代理）——用户在入口选了多代理模式即是明确要求派生子代理，派生指令里要写明；',
      '两种都没有就在当前会话执行。任何方式下产物落点与状态写回协议不变。',
      'use/off/sync 后重新读取项目状态和绑定文件；Gate 判定与确认要求按引擎规范执行。', '',
    ].join('\n'));
    files++;
  }
  return files;
}

// pluginPath：插件目录相对市场根的路径（codex target 布局为 ./codex/<name>，market 布局为 ./<name>）
function writeCodexMarket(outRoot, manifest, pluginPath = `./codex/${manifest.engine.name}`) {
  const market = {
    name: `dev-${manifest.engine.name}-codex`,
    interface: { displayName: 'AI Project Engine (Codex)' },
    plugins: [{
      name: manifest.engine.name,
      source: { source: 'local', path: pluginPath },
      policy: { installation: 'AVAILABLE', authentication: 'ON_INSTALL' },
      category: 'Productivity',
    }],
  };
  const dir = path.join(outRoot, '.agents', 'plugins');
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, 'marketplace.json'), JSON.stringify(market, null, 2) + '\n');
  return market;
}

module.exports = { buildCodexSkills, writeCodexMarket };
