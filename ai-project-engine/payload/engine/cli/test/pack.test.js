'use strict';
// pack（P3 插件打包）：payload 映射 / 排除规则 / 双壳结构
const { test } = require('node:test');
const nodeAssert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { buildPayload, buildShell, payloadRel, packAll, writeZcodeMarket } = require('../lib/pack.js');
const { mkRepo, write } = require('./helper.js');

test('Codex: skill routes, compatibility manifest and repo marketplace resolve', () => {
  const dir = mkRepo();
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'engine-manifest.json'), 'utf8'));
  manifest.ownership.engine = ['engine-manifest.json', '.claude/commands/', '.claude/skills/design/', '.claude/skills/validation/'];
  write(path.join(dir, 'engine-manifest.json'), JSON.stringify(manifest));
  write(path.join(dir, '.claude/commands/design.md'), '---\ndescription: Design workflow\n---\nDesign');
  write(path.join(dir, '.claude/commands/profile.md'), '---\ndescription: Profile workflow\n---\nProfile');
  write(path.join(dir, '.claude/skills/design/SKILL.md'), '---\nname: design\ndescription: Core design\n---\nCore');
  write(path.join(dir, '.claude/skills/validation/SKILL.md'), '---\nname: validation\ndescription: Gate workflow\n---\nGate');
  const out = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-codex-'));
  const report = packAll(dir, out, ['codex']);
  const plugin = report.targets.codex.dir;
  const meta = JSON.parse(fs.readFileSync(path.join(plugin, '.codex-plugin/plugin.json'), 'utf8'));
  nodeAssert.strictEqual(meta.skills, './skills/');
  nodeAssert.strictEqual(meta.commands, undefined);
  nodeAssert.strictEqual(meta.agents, undefined, 'codex 壳不声明 agents——经路由技能降级（workflow 模式不可用）');
  for (const name of ['design', 'profile', 'validation']) {
    const body = fs.readFileSync(path.join(plugin, 'skills', name, 'SKILL.md'), 'utf8');
    nodeAssert.ok(body.includes('--root'));
    const refs = [...body.matchAll(/\.\.\/\.\.\/payload\/([^，。\s]+\.md)/g)];
    for (const ref of refs) {
      if (ref[1] === 'rules/engine-rules.md' || ref[1] === 'agents/pipeline.md') continue;
      nodeAssert.ok(existsUnder(plugin, `payload/${ref[1]}`));
    }
  }
  nodeAssert.ok(fs.readFileSync(path.join(plugin, 'skills/design/SKILL.md'), 'utf8').includes('payload/commands/design.md'));
  const market = JSON.parse(fs.readFileSync(path.join(out, '.agents/plugins/marketplace.json'), 'utf8'));
  nodeAssert.strictEqual(path.resolve(out, market.plugins[0].source.path), plugin);
  nodeAssert.strictEqual(market.plugins[0].policy.installation, 'AVAILABLE');
  nodeAssert.throws(() => packAll(dir, out, ['invalid']), /未知打包目标/);
});

// 探查辅助：先做根目录包含校验（path.resolve + startsWith(root + sep)），再 existsSync
function existsUnder(base, rel) {
  const abs = path.resolve(base, rel);
  if (abs !== base && !abs.startsWith(base + path.sep)) throw new Error(`路径越界：${rel}`);
  return fs.existsSync(abs);
}

test('payloadRel：引擎资产映射到 payload 平铺，项目资产不打包', () => {
  nodeAssert.strictEqual(payloadRel('engine-manifest.json'), 'engine-manifest.json');
  nodeAssert.strictEqual(payloadRel('engine/'), 'engine/');
  nodeAssert.strictEqual(payloadRel('.claude/commands/profile.md'), 'commands/profile.md');
  nodeAssert.strictEqual(payloadRel('.claude/skills/design/SKILL.md'), 'skills/design/SKILL.md');
  nodeAssert.strictEqual(payloadRel('.claude/rules/engine-rules.md'), 'rules/engine-rules.md');
  nodeAssert.strictEqual(payloadRel('.claude/agents/pipeline.md'), 'agents/pipeline.md');
  nodeAssert.strictEqual(payloadRel('profiles/'), null);
  nodeAssert.strictEqual(payloadRel('profiles/react-vite-web/'), null, '技术栈不再随引擎分发——profiles/<n>/ 不进 payload');
  nodeAssert.strictEqual(payloadRel('.claude/settings.json'), null);
});

test('buildPayload：payload 不含 profiles（即使 ownership.engine 残留 profiles 项也不映射）', () => {
  const dir = mkRepo();
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'engine-manifest.json'), 'utf8'));
  manifest.ownership.engine = ['engine-manifest.json', 'engine/', 'profiles/stack-a/'];
  fs.writeFileSync(path.join(dir, 'engine-manifest.json'), JSON.stringify(manifest, null, 2));
  write(path.join(dir, 'engine/README.md'), '# 引擎手册\n');
  const out = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pack-np-'));
  buildPayload(dir, out);
  nodeAssert.ok(!existsUnder(out, 'profiles'), 'payload 不应含 profiles 目录');
  nodeAssert.ok(!existsUnder(out, path.join('profiles', 'stack-a')), 'payload 不应含栈目录');
});

test('buildPayload：manifest 驱动组装，node_modules 排除', () => {
  const dir = mkRepo();
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'engine-manifest.json'), 'utf8'));
  manifest.ownership.engine = [
    'engine-manifest.json', 'engine/',
    '.claude/commands/', '.claude/rules/engine-rules.md', '.claude/agents/pipeline.md',
    '.claude/skills/design/', '.claude/skills/validation/',
  ];
  fs.writeFileSync(path.join(dir, 'engine-manifest.json'), JSON.stringify(manifest, null, 2));
  write(path.join(dir, '.claude/commands/profile.md'), '# /profile\n');
  write(path.join(dir, '.claude/rules/engine-rules.md'), '# 引擎级规则\n');
  write(path.join(dir, '.claude/agents/pipeline.md'), '# pipeline agent\n');
  write(path.join(dir, '.claude/skills/design/SKILL.md'), '# design skill\n');
  write(path.join(dir, '.claude/skills/validation/SKILL.md'), '# validation skill\n');
  write(path.join(dir, 'engine/README.md'), '# 引擎手册\n');
  write(path.join(dir, 'engine/gui/node_modules/huge/index.js'), '// 应被排除\n');

  const out = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-pack-'));
  const r = buildPayload(dir, out);
  nodeAssert.ok(r.files > 0);
  nodeAssert.strictEqual(r.version, manifest.engine.version);
  for (const f of [
    'engine-manifest.json',
    'commands/profile.md',
    'rules/engine-rules.md',
    'agents/pipeline.md',
    'skills/design/SKILL.md',
    'skills/validation/SKILL.md',
    'engine/README.md',
  ]) {
    nodeAssert.ok(existsUnder(out, f), `payload 缺 ${f}`);
  }
  nodeAssert.ok(!existsUnder(out, path.join('engine', 'gui', 'node_modules')), 'node_modules 应被排除');
});

test('packAll + 本地测试市场：zcode 壳目录名=manifest name，marketplace.json 落市场根', () => {
  const dir = mkRepo();
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'engine-manifest.json'), 'utf8'));
  manifest.ownership.engine = ['engine-manifest.json', '.claude/commands/', '.claude/skills/design/'];
  fs.writeFileSync(path.join(dir, 'engine-manifest.json'), JSON.stringify(manifest, null, 2));
  write(path.join(dir, '.claude/commands/profile.md'), '# /profile\n');
  write(path.join(dir, '.claude/skills/design/SKILL.md'), '# design\n');

  const outRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-market-'));
  const report = packAll(dir, outRoot, ['zcode']);
  const name = manifest.engine.name;
  // 目录名与 manifest name 一致（ZCode 契约）
  nodeAssert.ok(existsUnder(outRoot, path.join(name, '.zcode-plugin', 'plugin.json')), '插件目录名应为 manifest name');
  const market = JSON.parse(fs.readFileSync(path.join(outRoot, 'marketplace.json'), 'utf8'));
  nodeAssert.strictEqual(market.name, `dev-${name}`);
  nodeAssert.strictEqual(market.plugins[0].source, `./${name}`);
  nodeAssert.strictEqual(market.plugins[0].version, manifest.engine.version);
  nodeAssert.strictEqual(market.plugins[0].name, name);
  nodeAssert.ok(market.plugins[0].category);
  // source 相对市场根可解析
  nodeAssert.ok(existsUnder(outRoot, market.plugins[0].source.replace('./', '')));
});

test('market（P4 统一市场）：一个插件目录挂三份清单共享 payload，市场根含 ZCode/Claude/Cursor 清单与接入脚本', () => {
  const dir = mkRepo();
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'engine-manifest.json'), 'utf8'));
  manifest.ownership.engine = ['engine-manifest.json', '.claude/commands/', '.claude/rules/engine-rules.md', '.claude/agents/pipeline.md', '.claude/skills/design/', '.claude/skills/validation/', 'engine/']; // engine/ 整目录（含 brand 与 cli，与真实 manifest 同口径）
  manifest.tools.brand = 'engine/brand';
  manifest.brand = { png_url: 'https://example-host.invalid/logo-256.png' };
  fs.writeFileSync(path.join(dir, 'engine-manifest.json'), JSON.stringify(manifest, null, 2));
  write(path.join(dir, '.claude/commands/design.md'), '---\ndescription: d\n---\nDesign');
  write(path.join(dir, '.claude/rules/engine-rules.md'), '# 引擎级规则（engine-rules）\n\n- ER-01\n');
  write(path.join(dir, '.claude/agents/pipeline.md'), '---\nname: pipeline\ndescription: p\n---\n');
  write(path.join(dir, '.claude/skills/design/SKILL.md'), '---\nname: design\ndescription: d\n---\n');
  write(path.join(dir, '.claude/skills/validation/SKILL.md'), '---\nname: validation\ndescription: v\n---\n');
  write(path.join(dir, 'engine/brand/logo.svg'), '<svg viewBox="0 0 64 64"/>');
  write(path.join(dir, 'engine/brand/logo-256.png'), Buffer.from([0x89, 0x50, 0x4e, 0x47]));
  write(path.join(dir, 'engine/cli/bin/engine-cli.js'), '#!/usr/bin/env node\n');
  write(path.join(dir, 'LICENSE'), 'MIT License\n\nCopyright (c) 2026 test\n');
  // cli 的 doccenter/stack 用相对路径加载这些文件；精简技能包必须带上，否则命令缺模块
  const guiRuntime = [
    'engine/gui/lib/domains.js', 'engine/gui/lib/docs.js', 'engine/gui/lib/doccenter.js',
    'engine/gui/lib/md.js', 'engine/gui/lib/registry.js', 'engine/gui/lib/stack-scaffold.js',
  ];
  for (const rel of guiRuntime) write(path.join(dir, rel), "'use strict';\nmodule.exports = {};\n");

  const outRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-mkt-'));
  const report = packAll(dir, outRoot, ['market']);
  const market = report.targets.market.dir;
  const name = manifest.engine.name;
  const plugin = path.join(market, name);

  // 三份插件清单共享同一 payload
  for (const metaDir of ['.zcode-plugin', '.cursor-plugin', '.claude-plugin']) {
    const pj = JSON.parse(fs.readFileSync(path.join(plugin, metaDir, 'plugin.json'), 'utf8'));
    nodeAssert.strictEqual(pj.name, name);
    nodeAssert.strictEqual(pj.version, manifest.engine.version);
    nodeAssert.strictEqual(pj.agents, 'payload/agents');
    nodeAssert.strictEqual(pj.license, 'MIT');
  }
  const cursorPj = JSON.parse(fs.readFileSync(path.join(plugin, '.cursor-plugin', 'plugin.json'), 'utf8'));
  nodeAssert.strictEqual(cursorPj.rules, 'cursor-rules');
  nodeAssert.strictEqual(cursorPj.description_i18n, undefined);
  nodeAssert.ok(existsUnder(plugin, 'payload/skills/design/SKILL.md'));

  // 品牌图标：随插件分发（logo.svg/icon.png）+ 各清单字段（ZCode icon=公网 URL，Cursor logo=相对路径）
  nodeAssert.ok(existsUnder(plugin, 'logo.svg'));
  nodeAssert.ok(existsUnder(plugin, 'icon.png'));

  // Cursor 规则：补 alwaysApply 前置元数据，正文保留
  const mdc = fs.readFileSync(path.join(plugin, 'cursor-rules', 'engine-rules.mdc'), 'utf8');
  nodeAssert.match(mdc, /^---\ndescription: 引擎级规则（engine-rules）\nalwaysApply: true\n---\n# 引擎级规则/);

  // 市场根：三份市场清单 source 均可解析到插件目录
  const zcode = JSON.parse(fs.readFileSync(path.join(market, 'marketplace.json'), 'utf8'));
  const claude = JSON.parse(fs.readFileSync(path.join(market, '.claude-plugin', 'marketplace.json'), 'utf8'));
  const cursor = JSON.parse(fs.readFileSync(path.join(market, '.cursor-plugin', 'marketplace.json'), 'utf8'));
  nodeAssert.strictEqual(zcode.name, `${name}-market`);
  nodeAssert.strictEqual(claude.owner.name.length > 0, true);
  nodeAssert.strictEqual(cursor.owner.name.length > 0, true);
  for (const src of [zcode.plugins[0].source, claude.plugins[0].source, cursor.plugins[0].source]) {
    nodeAssert.strictEqual(path.resolve(market, src), plugin);
  }
  nodeAssert.strictEqual(cursor.plugins[0].version, manifest.engine.version);
  nodeAssert.strictEqual(cursor.plugins[0].logo, 'logo.svg');
  nodeAssert.strictEqual(zcode.plugins[0].icon, 'https://example-host.invalid/logo-256.png');
  nodeAssert.strictEqual(claude.plugins[0].icon, 'https://example-host.invalid/logo-256.png');
  nodeAssert.ok(existsUnder(market, 'install-cursor.mjs'));
  nodeAssert.ok(existsUnder(market, 'README.md'));

  // Codex 壳（market 同步携带）：.codex-plugin 清单 + 插件根 skills/ 路由技能 + .agents 市场发现文件
  const codexPj = JSON.parse(fs.readFileSync(path.join(plugin, '.codex-plugin', 'plugin.json'), 'utf8'));
  nodeAssert.strictEqual(codexPj.skills, './skills/');
  nodeAssert.strictEqual(codexPj.commands, undefined);
  nodeAssert.strictEqual(codexPj.agents, undefined);
  for (const s of ['design', 'validation']) { // 夹具含 commands/design.md + skills/{design,validation}；路由技能 = 两者并集
    nodeAssert.ok(existsUnder(plugin, path.join('skills', s, 'SKILL.md')), `Codex 路由技能缺失：${s}`);
  }
  const codexMarket = JSON.parse(fs.readFileSync(path.join(market, '.agents', 'plugins', 'marketplace.json'), 'utf8'));
  nodeAssert.strictEqual(path.resolve(market, codexMarket.plugins[0].source.path), plugin, 'Codex 市场 source 应指向插件目录本身');

  // DSH 自包含技能：市场根 skills/<name>/（SKILL.md 路由 + references/ 精简资产，零外部路径依赖）
  const dshSkill = fs.readFileSync(path.join(market, 'skills', name, 'SKILL.md'), 'utf8');
  nodeAssert.match(dshSkill, /^---\nname: [\w-]+\ndescription: .+\n---/m);
  nodeAssert.ok(!dshSkill.includes('../../payload'), 'DSH 技能必须自包含，不得引用插件布局相对路径');
  // D-SM-10 / DR-03：技术栈意图路由行摘要跟七动词（forget 标注弃用别名），不得残留旧五动词摘要
  nodeAssert.ok(dshSkill.includes('list/search/install/update/remove/scaffold/adopt') && dshSkill.includes('forget 为弃用别名'),
    'DSH 技能技术栈意图路由应为七动词摘要（forget 标注弃用别名）');
  nodeAssert.ok(!dshSkill.includes('list/create/adopt/edit/forget'), 'DSH 技能不得保留旧栈动词摘要');
  nodeAssert.ok(existsUnder(market, path.join('skills', name, 'references', 'commands', 'design.md')));
  nodeAssert.ok(existsUnder(market, path.join('skills', name, 'references', 'skills', 'design', 'SKILL.md')));
  nodeAssert.ok(existsUnder(market, path.join('skills', name, 'references', 'rules', 'engine-rules.md')));
  nodeAssert.ok(existsUnder(market, path.join('skills', name, 'references', 'engine', 'cli', 'bin', 'engine-cli.js')));
  for (const rel of guiRuntime) {
    nodeAssert.ok(existsUnder(market, path.join('skills', name, 'references', rel)), `DSH 技能缺少 CLI 运行时依赖：${rel}`);
  }

  // DSH provider 插件（dsh plugin add <git> 路径）：package.json(dsh.bundle.patch) + cordis.patch.yml + provider 入口
  const pkg = JSON.parse(fs.readFileSync(path.join(market, 'package.json'), 'utf8'));
  nodeAssert.strictEqual(pkg.dsh.bundle.patch, './cordis.patch.yml');
  nodeAssert.strictEqual(pkg.main, 'dsh-plugin/index.js');
  const patch = fs.readFileSync(path.join(market, 'cordis.patch.yml'), 'utf8');
  nodeAssert.match(patch, new RegExp(`- id: ${name}\\n\\s+name: '${pkg.name}'`));
  const provider = fs.readFileSync(path.join(market, 'dsh-plugin', 'index.js'), 'utf8');
  nodeAssert.ok(provider.includes('registerProvider'), 'provider 入口必须注册技能');
  nodeAssert.ok(!provider.includes('../..'), 'provider 不得越出包根');
  nodeAssert.strictEqual(pkg.license, 'MIT');

  // MIT 许可：市场根 / 插件根 / payload / DSH 技能目录都随附全文；README 有许可段
  for (const rel of ['LICENSE', path.join(name, 'LICENSE'), path.join(name, 'payload', 'LICENSE'), path.join('skills', name, 'LICENSE')]) {
    nodeAssert.ok(existsUnder(market, rel), `缺 LICENSE：${rel}`);
  }
  const marketReadme = fs.readFileSync(path.join(market, 'README.md'), 'utf8');
  nodeAssert.match(marketReadme, /## 许可\n\nMIT/);
  nodeAssert.ok(!marketReadme.includes('UNLICENSED'));
});

test('buildShell：zcode 与 claude 双壳结构（plugin.json + 共享 payload）', () => {
  const dir = mkRepo();
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'engine-manifest.json'), 'utf8'));
  manifest.ownership.engine = ['engine-manifest.json', 'engine/', '.claude/commands/', '.claude/skills/design/'];
  fs.writeFileSync(path.join(dir, 'engine-manifest.json'), JSON.stringify(manifest, null, 2));
  write(path.join(dir, '.claude/commands/profile.md'), '# /profile\n');
  write(path.join(dir, '.claude/skills/design/SKILL.md'), '# design\n');

  const base = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-shell-'));
  for (const kind of ['zcode', 'claude']) {
    const out = path.join(base, kind);
    const r = buildShell(dir, out, kind);
    nodeAssert.strictEqual(r.version, manifest.engine.version);
    const metaDir = kind === 'zcode' ? '.zcode-plugin' : '.claude-plugin';
    const pj = JSON.parse(fs.readFileSync(path.join(out, metaDir, 'plugin.json'), 'utf8'));
    nodeAssert.strictEqual(pj.name, manifest.engine.name);
    nodeAssert.strictEqual(pj.version, manifest.engine.version);
    nodeAssert.strictEqual(pj.commands, 'payload/commands');
    nodeAssert.strictEqual(pj.skills, 'payload/skills');
    nodeAssert.strictEqual(pj.agents, 'payload/agents', 'zcode/claude 壳须声明 agents——pipeline agent 以此注册为 subagent_type');
    nodeAssert.ok(existsUnder(out, path.join('payload', 'engine-manifest.json')));
    nodeAssert.ok(existsUnder(out, path.join('payload', 'commands', 'profile.md')));
    nodeAssert.ok(existsUnder(out, 'README.md'));
  }
});
