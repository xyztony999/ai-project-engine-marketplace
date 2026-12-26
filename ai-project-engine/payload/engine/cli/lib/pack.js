'use strict';
// pack.js — P3 插件打包：按 engine-manifest.json 的 ownership.engine 组装 payload 与双壳插件。
// 布局映射（.claude/ 的引擎资产 → 插件 payload 平铺）：
//   .claude/commands/ → payload/commands/   .claude/skills/<n>/ → payload/skills/<n>/
//   .claude/rules/engine-rules.md → payload/rules/  .claude/agents/pipeline.md → payload/agents/
//   engine/ → payload/engine/（含 cli/gui；node_modules 一律排除）
//   engine-manifest.json → payload/engine-manifest.json（引擎根=payload 根，{engine.*} 槽位语义不变）
// 技术栈不再随引擎分发：payload 不含 profiles/（独立栈仓按需安装到本地用户栈库，D-SM-6/D-SM-7）。
// 双壳：zcode（.zcode-plugin/plugin.json）与 claude（.claude-plugin/plugin.json）共享同一 payload 副本。

const fs = require('node:fs');
const path = require('node:path');
const { buildCodexSkills, writeCodexMarket } = require('./codex.js');
const { buildDshSkill } = require('./dsh-skill.js');
const { copyTree } = require('./copy-tree.js');
const { t } = require('./i18n');

// target 排除与 copyTree 已抽至 copy-tree.js（pack/dsh-skill 共用，防循环依赖）

// payload 相对路径映射；非引擎自有前缀返回 null（不打包）
function payloadRel(rel) {
  const r = String(rel).split(path.sep).join('/');
  if (r === 'engine-manifest.json') return 'engine-manifest.json';
  if (r === 'engine/' || r === 'engine') return 'engine/';
  if (r.startsWith('.claude/commands/')) return r.replace(/^\.claude\//, '');
  if (r.startsWith('.claude/skills/')) return r.replace(/^\.claude\//, '');
  if (r.startsWith('.claude/rules/')) return r.replace(/^\.claude\//, '');
  if (r.startsWith('.claude/agents/')) return r.replace(/^\.claude\//, '');
  // 技术栈不再随引擎分发（独立栈仓 + 本地用户栈库）：profiles/ 一律不进 payload
  return null;
}

function buildPayload(root, outDir) {
  const manifest = JSON.parse(fs.readFileSync(withinPack(root, 'engine-manifest.json'), 'utf8'));
  fs.rmSync(outDir, { recursive: true, force: true });
  fs.mkdirSync(outDir, { recursive: true });
  let files = 0;
  for (const rel of (manifest.ownership && manifest.ownership.engine) || []) {
    const target = payloadRel(rel);
    if (!target) continue;
    const srcAbs = withinPack(root, rel);
    if (!fs.existsSync(srcAbs)) continue;
    files += copyTree(srcAbs, path.join(outDir, target));
  }
  // MIT：payload 每个副本随附许可证全文（MIT 要求分发副本时保留版权与许可声明）
  const licenseSrc = path.join(root, 'LICENSE');
  if (fs.existsSync(licenseSrc)) {
    fs.copyFileSync(licenseSrc, path.join(outDir, 'LICENSE'));
    files++;
  }
  return { files, version: manifest.engine && manifest.engine.version };
}

function withinPack(root, rel) {
  const abs = path.resolve(root, rel);
  const back = path.relative(root, abs);
  if (back.startsWith('..') || path.isAbsolute(back)) throw new Error(t('cli.pack.pathEscapes', { n1: rel }));
  return abs;
}

function pluginJson(manifest, kind, brand) {
  const meta = {
    name: manifest.engine.name,
    version: manifest.engine.version,
    description: 'AI 工程化流水线引擎：D0-D4 设计 → B/F 代码生成 → 双门控交付；profile 可插拔（业务知识 + 技术栈规范）。',
    description_i18n: {
      en: 'AI engineering pipeline engine: D0-D4 design, code generation with dual gates; pluggable profiles (business knowledge + tech stacks).',
      'zh-CN': 'AI 工程化流水线引擎：D0-D4 设计、代码生成与双门控交付；profile 可插拔（业务知识库 + 技术栈规范）。',
    },
    author: { name: 'xyztony999' },
    license: 'MIT',
    keywords: ['pipeline', 'design', 'code-generation', 'profile', 'workflow'],
    commands: 'payload/commands',
    skills: 'payload/skills',
    agents: 'payload/agents',
  };
  if (brand) meta.logo = 'logo.svg'; // logo.svg/icon.png 由 copyBrandAssets 落到插件根（manifest.tools.brand 存在时）
  if (kind === 'codex') {
    delete meta.commands;
    delete meta.agents; // Codex 不发现 agents 组件，经 buildCodexSkills 路由技能适配
    delete meta.description_i18n;
    meta.skills = './skills/';
    meta.interface = { displayName: 'AI Project Engine', shortDescription: 'Profile 驱动的设计、代码生成与双门控流水线' };
  }
  if (kind === 'cursor') {
    delete meta.description_i18n;
    meta.rules = CURSOR_RULES_DIR; // Cursor 规则需 alwaysApply 前置元数据，由 buildCursorRules 生成
  }
  return JSON.stringify(meta, null, 2) + '\n';
}

// 包含校验：base 下的单段文件名 → 绝对路径；越界或多段一律拒绝（与 withinPack/codex.js 同语义）
function childOf(base, name) {
  const baseAbs = path.resolve(base);
  if (path.basename(name) !== name) throw new Error(t('cli.pack.invalidFileName', { n1: name }));
  const abs = path.resolve(baseAbs, name);
  if (!abs.startsWith(baseAbs + path.sep)) throw new Error(t('cli.pack.pathEscapesName', { n1: name }));
  return abs;
}

// Cursor 规则：payload/rules/*.md → <插件根>/cursor-rules/*.mdc（补 description/alwaysApply，源文件不改）
const CURSOR_RULES_DIR = 'cursor-rules';
function buildCursorRules(pluginDir) {
  const src = path.resolve(pluginDir, 'payload', 'rules');
  if (!fs.existsSync(src)) return 0;
  const dst = path.resolve(pluginDir, CURSOR_RULES_DIR);
  fs.mkdirSync(dst, { recursive: true });
  let files = 0;
  for (const file of fs.readdirSync(src).filter((f) => f.endsWith('.md'))) {
    const body = fs.readFileSync(childOf(src, file), 'utf8');
    const title = (body.match(/^#\s+(.+)$/m) || [])[1] || path.basename(file, '.md');
    const front = ['---', `description: ${title.replace(/[\r\n]/g, ' ')}`, 'alwaysApply: true', '---', ''].join('\n');
    fs.writeFileSync(childOf(dst, path.basename(file, '.md') + '.mdc'), front + body);
    files++;
  }
  return files;
}

// 品牌图标（manifest.tools.brand 指向 engine/brand/）：logo.svg 随插件分发（Cursor logo 相对路径），
// logo-256.png 复制为插件根 icon.png；png_url 是 ZCode 市场条目的 icon（ZCode 只认 https:// 绝对地址，
// 由 manifest.brand.png_url 提供公网托管地址）。
function copyBrandAssets(root, pluginDir) {
  const manifest = JSON.parse(fs.readFileSync(withinPack(root, 'engine-manifest.json'), 'utf8'));
  const brand = manifest.tools && manifest.tools.brand;
  if (!brand) return { pngUrl: null };
  // manifest 提供的目录值经 withinPack 边界校验；固定文件名与该目录再拼一次并复验，杜绝动态子路径
  const brandDir = withinPack(root, brand);
  const svgPath = withinPack(brandDir, 'logo.svg');
  const pngPath = withinPack(brandDir, 'logo-256.png');
  fs.writeFileSync(path.resolve(pluginDir, 'logo.svg'), fs.readFileSync(svgPath, 'utf8'));
  fs.writeFileSync(path.resolve(pluginDir, 'icon.png'), fs.readFileSync(pngPath));
  return { pngUrl: (manifest.brand && manifest.brand.png_url) || null };
}

function buildShell(root, outDir, kind) {
  const manifest = JSON.parse(fs.readFileSync(withinPack(root, 'engine-manifest.json'), 'utf8'));
  fs.rmSync(outDir, { recursive: true, force: true });
  const metaDir = { zcode: '.zcode-plugin', claude: '.claude-plugin', codex: '.codex-plugin' }[kind];
  if (!metaDir) throw new Error(t('cli.pack.unknownKind', { n1: kind }));
  fs.mkdirSync(path.join(outDir, metaDir), { recursive: true });
  fs.writeFileSync(path.join(outDir, metaDir, 'plugin.json'), pluginJson(manifest, kind));
  const payloadDir = path.join(outDir, 'payload');
  let { files } = buildPayload(root, payloadDir);
  if (kind === 'codex') files += buildCodexSkills(outDir);
  const readme = [
    `# ${manifest.engine.name}（${kind === 'zcode' ? 'ZCode' : kind === 'codex' ? 'Codex' : 'Claude Code'} 插件壳）`,
    '',
    `版本 ${manifest.engine.version}。本目录由 \`engine-cli pack\` 生成，payload 与另一壳完全一致`,
    '（引擎手册/技能/命令/规则/agent/engine-cli 均在其中，引擎根 = payload 目录）。',
    '',
    '本地试点安装：以本目录为源添加本地 marketplace 或直接指向安装；项目仓无需携带引擎拷贝，',
    kind === 'codex' ? '通过 Codex 技能 profile / pipeline / design / feature / validate / validation 调用；先安装市场中的插件。' : '`/profile` 命令经 payload 内 engine-cli 管理项目仓状态。',
    '',
    '> 许可：MIT（全文见 payload/LICENSE）。',
  ].join('\n') + '\n';
  fs.writeFileSync(path.join(outDir, 'README.md'), readme);
  return { files, version: manifest.engine.version, dir: outDir };
}

// ZCode 本地测试市场清单（root 级 marketplace.json；source 相对市场根解析）
function writeZcodeMarket(outRoot, manifest, marketName = `dev-${manifest.engine.name}`, iconUrl) {
  const name = manifest.engine.name;
  const market = {
    name: marketName,
    plugins: [
      {
        name,
        source: `./${name}`,
        version: manifest.engine.version,
        description: 'AI 工程化流水线引擎：设计→代码生成→双门控；profile 可插拔。',
        displayName: 'AI Project Engine',
        displayName_i18n: { 'zh-CN': 'AI 工程化引擎' },
        description_i18n: { 'zh-CN': 'AI 工程化流水线引擎：D0-D4 设计、代码生成与双门控交付；业务知识库与技术栈规范以 profile 插拔。' },
        category: 'developer-tools',
        ...(iconUrl ? { icon: iconUrl } : {}), // ZCode 图标仅认 https:// 绝对地址（公网托管，见 copyBrandAssets）
      },
    ],
  };
  fs.writeFileSync(path.join(outRoot, 'marketplace.json'), JSON.stringify(market, null, 2) + '\n');
  return market;
}

// P4 统一市场：一个插件目录挂 zcode/cursor/claude 三份清单、共享一份 payload；
// 市场根同时写 ZCode（marketplace.json + .claude-plugin/）与 Cursor（.cursor-plugin/）清单。
// 产物整体推送到市场仓（公开），ZCode 以 github 源订阅，Cursor 个人套餐经 install-cursor.mjs 接入。
const MARKET_NAME_SUFFIX = '-market';
function buildMarket(root, outDir) {
  const manifest = JSON.parse(fs.readFileSync(withinPack(root, 'engine-manifest.json'), 'utf8'));
  const name = manifest.engine.name;
  const version = manifest.engine.version;
  const marketName = `${name}${MARKET_NAME_SUFFIX}`;
  const description = 'AI 工程化流水线引擎：D0-D4 设计、代码生成与双门控交付；profile 可插拔。';
  fs.rmSync(outDir, { recursive: true, force: true });
  const pluginDir = childOf(outDir, name);
  let { files } = buildPayload(root, path.join(pluginDir, 'payload'));
  const brand = Boolean(manifest.tools && manifest.tools.brand);
  for (const [kind, metaDir] of [['zcode', '.zcode-plugin'], ['cursor', '.cursor-plugin'], ['claude', '.claude-plugin'], ['codex', '.codex-plugin']]) {
    fs.mkdirSync(path.join(pluginDir, metaDir), { recursive: true });
    fs.writeFileSync(path.join(pluginDir, metaDir, 'plugin.json'), pluginJson(manifest, kind, brand));
  }
  files += buildCursorRules(pluginDir);
  files += buildCodexSkills(pluginDir); // Codex 只发现 skills：路由技能生成在插件根 skills/（读同目录 payload/）
  const { pngUrl } = brand ? copyBrandAssets(root, pluginDir) : { pngUrl: null };

  writeZcodeMarket(outDir, manifest, marketName, pngUrl || undefined);
  writeCodexMarket(outDir, manifest, `./${name}`); // Codex 市场发现文件 .agents/plugins/marketplace.json：插件在本布局根部（非 codex target 的 ./codex/<name>）
  files += buildDshSkill(outDir, pluginDir, manifest); // DSH 自包含技能：市场根 skills/<name>/（复制安装不依赖插件布局）
  const owner = { name: 'xyztony999' };
  const zcodeIcon = pngUrl ? { icon: pngUrl } : {};
  const claudeMarket = { name: marketName, owner, plugins: [{ name, source: `./${name}`, version, description, category: 'developer-tools', ...zcodeIcon }] };
  const cursorMarket = { name: marketName, owner, metadata: { description, version }, plugins: [{ name, source: name, version, description, logo: 'logo.svg' }] };
  for (const [metaDir, body] of [['.claude-plugin', claudeMarket], ['.cursor-plugin', cursorMarket]]) {
    fs.mkdirSync(path.join(outDir, metaDir), { recursive: true });
    fs.writeFileSync(path.join(outDir, metaDir, 'marketplace.json'), JSON.stringify(body, null, 2) + '\n');
  }

  fs.copyFileSync(path.join(__dirname, '..', 'market', 'install-cursor.mjs'), path.join(outDir, 'install-cursor.mjs'));
  // MIT：市场根、插件根（payload 内已有一份）、DSH 技能目录都随附许可证全文（引擎仓根无 LICENSE 的最小夹具不失败）
  const licenseSrc = path.join(root, 'LICENSE');
  if (fs.existsSync(licenseSrc)) {
    for (const dst of [path.join(outDir, 'LICENSE'), path.join(pluginDir, 'LICENSE'), path.join(outDir, 'skills', name, 'LICENSE')]) {
      fs.copyFileSync(licenseSrc, dst);
      files++;
    }
  }
  fs.writeFileSync(path.join(outDir, 'README.md'), [
    `# ${name} 插件市场（${version}）`,
    '',
    '本仓库由引擎源码仓 CI（`engine-cli pack --target market`）自动发布，请勿手工修改。',
    '',
    '## ZCode',
    '',
    `设置 → 插件 → 添加市场，选 GitHub 源，填 \`<owner>/<本仓库名>\`，安装 \`${name}\`；之后在插件页刷新市场即可更新。`,
    '',
    '## Cursor',
    '',
    `添加 GitHub 仓库为插件市场（填本仓库地址），安装 \`${name}\`；Cursor 按本仓库提交跟踪更新，发布后刷新市场即可。`,
    '',
    '### 备用：脚本接入（市场添加失败时）',
    '',
    '```bash',
    'git clone <本仓库地址>',
    'cd <克隆目录>',
    'node install-cursor.mjs            # 在 ~/.cursor/plugins/local/ 建目录联接，重启 Cursor 生效',
    'node install-cursor.mjs --update   # 之后更新',
    'node install-cursor.mjs --uninstall  # 改回市场安装前先移除，避免同名插件重复加载',
    '```',
    '',
    '两种方式只选其一；同时存在会导致同名插件重复加载。',
    '',
    '## Codex（OpenAI CLI）',
    '',
    'Codex 从本仓库根的 `.agents/plugins/marketplace.json` 发现市场并安装；插件技能以路由形态在 `skills/`（profile / pipeline / design / feature / validate / validation）。',
    'Codex 不注册斜杠命令/子代理/常驻规则——路由技能会显式加载激活链与引擎状态执行相同流程（Codex 没有工作流；有 spawn_agent 工具时入口可提供多代理模式）。',
    '',
    '## DeepSeek Harness（DSH）',
    '',
    '两种装法任选其一（技能自包含于 `skills/<name>/`，复制安装不依赖本仓库其余布局）：',
    '',
    '```bash',
    `npx skills add <owner>/<本仓库名>      # 装 skills/ 到 ~/.agents/skills/，重启 DSH 生效`,
    '# 或手动：cp -r skills/<name> ~/.agents/skills/',
    '```',
    '',
    '插件形态亦可：`dsh plugin --profile <p> add <本仓库 git 链接>`（走 .agents/plugins/marketplace.json，整插件安装同 Codex）。',
    '',
    'DSH 自带工作流工具与子代理，入口会探测当前会话有哪些能力，再给出可用的执行方式。',
    '',
    '## 许可',
    '',
    'MIT，全文见本仓库根目录 [LICENSE](LICENSE)。',
    '',
  ].join('\n'));
  return { files, version, dir: outDir, market: marketName };
}

function packAll(rootArg, outRoot, targets) {
  const root = path.resolve(rootArg || process.cwd());
  const manifest = JSON.parse(fs.readFileSync(withinPack(root, 'engine-manifest.json'), 'utf8'));
  for (const target of targets) {
    if (!['payload', 'zcode', 'claude', 'codex', 'market'].includes(target)) throw new Error(t('cli.pack.unknownTarget', { n1: target }));
  }
  const results = {};
  let market = null;
  for (const tgt of targets) {
    if (tgt === 'payload') results.payload = { ...buildPayload(root, path.join(outRoot, 'payload')), dir: path.join(outRoot, 'payload') };
    if (tgt === 'zcode') {
      // 目录名 = manifest name（ZCode 契约）；市场清单落市场根
      results.zcode = buildShell(root, path.join(outRoot, manifest.engine.name), 'zcode');
      market = writeZcodeMarket(outRoot, manifest);
    }
    if (tgt === 'codex') {
      results.codex = buildShell(root, path.join(outRoot, 'codex', manifest.engine.name), 'codex');
      writeCodexMarket(outRoot, manifest);
    }
    if (tgt === 'claude') results.claude = buildShell(root, path.join(outRoot, 'claude', manifest.engine.name), 'claude');
    if (tgt === 'market') results.market = buildMarket(root, path.join(outRoot, 'market'));
  }
  return {
    tool: 'engine-cli', command: 'pack', version: require('../package.json').version,
    root, engineVersion: manifest.engine.version, out: outRoot,
    targets: results,
    ...(market ? { market: { name: market.name, root: outRoot, plugin: manifest.engine.name } } : {}),
  };
}

module.exports = { packAll, buildPayload, buildShell, buildMarket, payloadRel, writeZcodeMarket, copyTree };
