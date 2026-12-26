'use strict';
// core.checkProfile：C-01~C-11 契约校验（D-SM-17.2：库上下文与元数据校验）
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const core = require('../lib/core');
const { mkRepo, write } = require('./helper');
const { home } = require('./isolate-home');

const LIB_DIR = path.join(home, '.ai-project-engine', 'stacks');

const byId = (r, id) => r.checks.find((c) => c.id === id);

test('健康 business profile（链含栈）→ PASS，门禁放行', () => {
  const dir = mkRepo();
  const r = core.checkProfile(dir, 'demo');
  assert.strictEqual(r.verdict, 'PASS', JSON.stringify(r.checks.filter((c) => c.status !== 'pass')));
  assert.strictEqual(r.summary.fail, 0);
  assert.ok(r.gate.includes('允许激活'));
  assert.deepStrictEqual(r.profile.chain, ['stack-a']);
});

test('无激活且未指定名 → CheckUsageError（E-02）', () => {
  const dir = mkRepo({ active: '' });
  assert.throws(() => core.checkProfile(dir), core.CheckUsageError);
});

test('默认取当前激活项', () => {
  const dir = mkRepo();
  assert.strictEqual(core.checkProfile(dir).profile.name, 'demo');
});

test('C-01：manifest 损坏 → FAIL；目录不存在 → FAIL', () => {
  const dir = mkRepo();
  write(path.join(dir, 'profiles/demo/profile.yaml'), 'a: [unclosed\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-01').status, 'fail');
  const r2 = core.checkProfile(dir, 'ghost');
  assert.strictEqual(byId(r2, 'C-01').status, 'fail');
});

test('C-02：name 与目录名不一致 → FAIL', () => {
  const dir = mkRepo();
  const y = fs.readFileSync(path.join(dir, 'profiles/demo/profile.yaml'), 'utf8').replace('name: demo', 'name: other-name');
  fs.writeFileSync(path.join(dir, 'profiles/demo/profile.yaml'), y);
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-02').status, 'fail');
});

test('C-03：依赖缺失 / 依赖 business / 环 → FAIL；空 depends = 无栈依赖，PASS', () => {
  const dir = mkRepo();
  let y = fs.readFileSync(path.join(dir, 'profiles/demo/profile.yaml'), 'utf8').replace('depends: [stack-a]', 'depends: [gone]');
  fs.writeFileSync(path.join(dir, 'profiles/demo/profile.yaml'), y);
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-03').status, 'fail');

  const dir2 = mkRepo();
  y = fs.readFileSync(path.join(dir2, 'profiles/demo/profile.yaml'), 'utf8').replace('depends: [stack-a]', 'depends: [demo2]');
  fs.writeFileSync(path.join(dir2, 'profiles/demo/profile.yaml'), y);
  write(path.join(dir2, 'profiles/demo2/profile.yaml'), 'apiVersion: 1\nprofile:\n  name: demo2\n  type: business\n  title: x\n  depends: []\n');
  assert.ok(byId(core.checkProfile(dir2, 'demo'), 'C-03').detail.includes('techstack'));

  // 环：stack-b → stack-a，stack-a → stack-b
  const dir3 = mkRepo();
  write(path.join(dir3, 'profiles/stack-b/profile.yaml'),
    'apiVersion: 1\nprofile:\n  name: stack-b\n  type: techstack\n  title: B\n  depends: [stack-a]\n');
  const ya = fs.readFileSync(path.join(dir3, 'profiles/stack-a/profile.yaml'), 'utf8').replace('depends: []', 'depends: [stack-b]');
  fs.writeFileSync(path.join(dir3, 'profiles/stack-a/profile.yaml'), ya);
  assert.ok(byId(core.checkProfile(dir3, 'demo'), 'C-03').detail.includes('环'));

  // 空 depends（无栈依赖）
  const dir4 = mkRepo();
  const y4 = fs.readFileSync(path.join(dir4, 'profiles/demo/profile.yaml'), 'utf8').replace('depends: [stack-a]', 'depends: []');
  fs.writeFileSync(path.join(dir4, 'profiles/demo/profile.yaml'), y4);
  assert.strictEqual(byId(core.checkProfile(dir4, 'demo'), 'C-03').status, 'pass');
});

test('C-04：inject 文件缺失 → FAIL；分节缺失 → FAIL', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/demo/CLAUDE.md'));
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-04').status, 'fail');
  const dir2 = mkRepo();
  fs.rmSync(path.join(dir2, 'profiles/demo/knowledge/design-decisions/index.md'));
  assert.ok(byId(core.checkProfile(dir2, 'demo'), 'C-04').detail.includes('design-decisions'));
});

test('C-05：stages 目录缺失 → WARN；index 越出 workspace.root → FAIL', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/demo/workspace/05-reports'), { recursive: true });
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-05').status, 'warn');
  const dir2 = mkRepo();
  const y = fs.readFileSync(path.join(dir2, 'profiles/demo/profile.yaml'), 'utf8').replace('index: workspace/INDEX.md', 'index: INDEX.md');
  fs.writeFileSync(path.join(dir2, 'profiles/demo/profile.yaml'), y);
  assert.strictEqual(byId(core.checkProfile(dir2, 'demo'), 'C-05').status, 'fail');
});

test('C-06：conventions 文件缺失 → FAIL', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/demo/workspace/01-solution/select-pool.md'));
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-06').status, 'fail');
});

test('C-07：asset 源缺失 → FAIL；同层同名 → FAIL；跨层覆盖 → WARN', () => {
  const dir = mkRepo();
  fs.rmSync(path.join(dir, 'profiles/stack-a/skills/sk-a'), { recursive: true });
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-07').status, 'fail');

  // 同层同名：stack-a 再加一个 rules/other/r.md（basename 冲突需同 basename）——加 rules/r2 目录下同名文件
  const dir2 = mkRepo();
  write(path.join(dir2, 'profiles/stack-a/rules2/r.md'), '# x\n');
  const y = fs.readFileSync(path.join(dir2, 'profiles/stack-a/profile.yaml'), 'utf8')
    .replace('  rules:\n    - rules/r.md\n', '  rules:\n    - rules/r.md\n    - rules2/r.md\n');
  fs.writeFileSync(path.join(dir2, 'profiles/stack-a/profile.yaml'), y);
  assert.ok(byId(core.checkProfile(dir2, 'demo'), 'C-07').detail.includes('同层同名'));

  // 跨层覆盖：business 也提供 rules/r.md
  const dir3 = mkRepo();
  write(path.join(dir3, 'profiles/demo/rules/r.md'), '# business override\n');
  const yd = fs.readFileSync(path.join(dir3, 'profiles/demo/profile.yaml'), 'utf8')
    .replace('slots:', 'assets:\n  rules:\n    - rules/r.md\n\nslots:');
  fs.writeFileSync(path.join(dir3, 'profiles/demo/profile.yaml'), yd);
  const c7 = byId(core.checkProfile(dir3, 'demo'), 'C-07');
  assert.strictEqual(c7.status, 'warn');
  assert.ok(c7.detail.includes('覆盖'));
});

test('C-08：requires_env 缺失 → WARN', () => {
  const dir = mkRepo();
  const s = JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8'));
  delete s.env.BACKEND_ROOT;
  write(path.join(dir, '.claude/settings.json'), JSON.stringify(s));
  const saved = process.env.BACKEND_ROOT;
  delete process.env.BACKEND_ROOT;
  try {
    assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-08').status, 'warn');
  } finally {
    if (saved !== undefined) process.env.BACKEND_ROOT = saved;
  }
});

test('C-09：engine/ 内出现 profile 专名 → FAIL；📎 白名单行放行；📎 全文级声明放行整文件', () => {
  const dir = mkRepo();
  write(path.join(dir, 'engine/notes.md'), '# 笔记\ndemo 出现在引擎文本文档\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-09').status, 'fail');
  const dir2 = mkRepo();
  write(path.join(dir2, 'engine/notes.md'), '# 笔记\n📎 示例来自 demo 参考实现\n');
  assert.strictEqual(byId(core.checkProfile(dir2, 'demo'), 'C-09').status, 'pass');
  // 文档级声明（头部 40 行内「📎 … 全文级 … 参考实现/参考示例」）覆盖全文件——E1 既定约定
  const dir3 = mkRepo();
  write(path.join(dir3, 'engine/history.md'), '# 历史记录\n\n> 📎 全文级参考实现声明：本文为过程记录，demo 等名字为事实记录。\n\n正文中再出现 demo 也不算命中。\n');
  assert.strictEqual(byId(core.checkProfile(dir3, 'demo'), 'C-09').status, 'pass');
});

test('C-09：构建产物目录（bin/obj/www-dist）不扫；engine/cli/bin 是源码目录照扫', () => {
  const dir = mkRepo();
  // 本机编译过客户端后，publish 清单会逐行列出 profiles/<栈>/… 全路径
  write(path.join(dir, 'engine/gui-winui/obj/x64/Release/win-x64/PublishOutputs.abc.txt'),
    'E:\\Temp\\publish\\engine-root\\profiles\\demo\\rules\\r.md\n');
  write(path.join(dir, 'engine/gui/www-dist/assets/index.js'), 'const name = "demo";\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-09').status, 'pass');
  write(path.join(dir, 'engine/cli/bin/x.js'), 'const name = "demo";\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-09').status, 'fail');
});

test('C-09：engine/design 设计归档不扫（历史记录引用栈名不算违规）；同级 engine/notes.md 照扫', () => {
  const dir = mkRepo();
  write(path.join(dir, 'engine/design/some-batch/12-impl.md'), '# 实施记录\ndemo 栈的设计文档引用了 demo 这个名字\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-09').status, 'pass');
  write(path.join(dir, 'engine/notes.md'), '# 笔记\ndemo 出现在引擎文本文档\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-09').status, 'fail');
});

test('C-10：INDEX 结构坏 → WARN', () => {
  const dir = mkRepo();
  fs.writeFileSync(path.join(dir, 'profiles/demo/workspace/INDEX.md'), '---\nnot_modules: 1\n---\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-10').status, 'warn');
});

test('C-11：未复核 ⚠️假设 → WARN；已确认 → PASS', () => {
  const dir = mkRepo();
  fs.appendFileSync(path.join(dir, 'profiles/demo/knowledge/source-index.md'), '| 对象X | ⚠️假设 英文名XObject | 待复核 |\n');
  assert.strictEqual(byId(core.checkProfile(dir, 'demo'), 'C-11').status, 'warn');
  const dir2 = mkRepo();
  fs.appendFileSync(path.join(dir2, 'profiles/demo/knowledge/source-index.md'), '| 对象X | ⚠️假设 英文名XObject | 已确认 |\n');
  assert.strictEqual(byId(core.checkProfile(dir2, 'demo'), 'C-11').status, 'pass');
});

test('techstack profile：business 专属项跳过，stack 项校验', () => {
  const dir = mkRepo();
  const r = core.checkProfile(dir, 'stack-a');
  assert.strictEqual(r.profile.type, 'techstack');
  assert.strictEqual(byId(r, 'C-04').status, 'pass');
  assert.ok(byId(r, 'C-04').detail.includes('跳过'));
  // requires_env 缺失 → WARN（settings 中删除 BACKEND_ROOT）
  const s = JSON.parse(fs.readFileSync(path.join(dir, '.claude/settings.json'), 'utf8'));
  delete s.env.BACKEND_ROOT;
  write(path.join(dir, '.claude/settings.json'), JSON.stringify(s));
  const saved = process.env.BACKEND_ROOT;
  delete process.env.BACKEND_ROOT;
  try {
    assert.strictEqual(byId(core.checkProfile(dir, 'stack-a'), 'C-08').status, 'warn');
  } finally {
    if (saved !== undefined) process.env.BACKEND_ROOT = saved;
  }
});

test('bin：check 健康仓退出码 0；漂移仓 2；未激活未具名 3；--json 可解析', () => {
  const bin = require('../bin/engine-cli.js');
  const runCli = (argv) => {
    const c = { out: [], err: [] };
    const code = bin.main(argv, { out: (s) => c.out.push(s), err: (s) => c.err.push(s) });
    return { code, stdout: c.out.join('\n'), stderr: c.err.join('\n') };
  };
  const dir = mkRepo();
  assert.strictEqual(runCli(['check', '--root', dir]).code, 0);
  fs.rmSync(path.join(dir, 'profiles/demo/CLAUDE.md'));
  assert.strictEqual(runCli(['check', '--root', dir]).code, 2);
  const dirEmpty = mkRepo({ active: '' });
  assert.strictEqual(runCli(['check', '--root', dirEmpty]).code, 3);
  const report = JSON.parse(runCli(['check', '--root', mkRepo(), '--json']).stdout);
  assert.strictEqual(report.command, 'check');
  assert.ok(report.checks.length === 11);
});

test('库内栈 check（opts.library）：跳过根校验与 C-09，C-07 经本地库找到资产 → PASS', () => {
  const name = 'lib-check-stack';
  const dir = path.join(LIB_DIR, name);
  write(path.join(dir, 'profile.yaml'), `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: 库内校验栈
  depends: []
  description: 库内校验夹具
  author: demo-author
  maintainers: [demo-author]
  version: 1.0.0
  tier: official

stack:
  layers: [backend]
  min_engine: 1.2612.3

assets:
  rules:
    - rules/r.md
`);
  write(path.join(dir, 'rules/r.md'), '# r\n');
  const r = core.checkProfile(null, name, { library: true });
  assert.strictEqual(r.verdict, 'PASS', JSON.stringify(r.checks.filter((c) => c.status !== 'pass')));
  assert.ok(byId(r, 'C-09').detail.includes('跳过'));
  // 项目上下文（项目无此栈，本地库有）也能 check 到并 C-07 通过
  const repo = mkRepo();
  const r2 = core.checkProfile(repo, name);
  assert.strictEqual(r2.verdict, 'PASS', JSON.stringify(r2.checks.filter((c) => c.status !== 'pass')));
});

test('C-01 可选元数据字段格式校验（出现时才校验）', () => {
  const name = 'lib-meta-bad';
  const dir = path.join(LIB_DIR, name);
  write(path.join(dir, 'profile.yaml'), `apiVersion: 1
profile:
  name: ${name}
  type: techstack
  title: 坏元数据
  depends: []
  description: ""
  author: ""
  maintainers: [""]
  version: bad
  tier: beta

stack:
  layers: [backend]
  min_engine: 1.2

assets: {}
`);
  const r = core.checkProfile(null, name, { library: true });
  const c1 = byId(r, 'C-01');
  assert.strictEqual(c1.status, 'fail');
  for (const needle of ['description', 'author', 'maintainers', 'version', 'tier', 'min_engine']) {
    assert.ok(c1.detail.includes(needle), `C-01 应报 ${needle}：${c1.detail}`);
  }
  // 不写元数据的最小栈仍合法（可选字段不设必填）
  const okName = 'lib-minimal';
  write(path.join(LIB_DIR, okName, 'profile.yaml'), `apiVersion: 1
profile:
  name: ${okName}
  type: techstack
  title: 最小栈
  depends: []
stack:
  layers: [backend]
`);
  assert.strictEqual(byId(core.checkProfile(null, okName, { library: true }), 'C-01').status, 'pass');
});

test('C-03 不可达 / C-07 资产缺失文案带本地栈库与 stack install 引导', () => {
  const dir = mkRepo();
  let y = fs.readFileSync(path.join(dir, 'profiles/demo/profile.yaml'), 'utf8').replace('depends: [stack-a]', 'depends: [ghost-stack]');
  fs.writeFileSync(path.join(dir, 'profiles/demo/profile.yaml'), y);
  const c3 = byId(core.checkProfile(dir, 'demo'), 'C-03');
  assert.strictEqual(c3.status, 'fail');
  assert.ok(c3.detail.includes('本地栈库'), c3.detail);
  assert.ok(c3.detail.includes('stack install ghost-stack'), c3.detail);

  const dir2 = mkRepo();
  fs.rmSync(path.join(dir2, 'profiles/stack-a/rules/r.md'));
  const c7 = byId(core.checkProfile(dir2, 'demo'), 'C-07');
  assert.strictEqual(c7.status, 'fail');
  assert.ok(c7.detail.includes('本地栈库'), c7.detail);
  assert.ok(c7.detail.includes('旧引擎根'), c7.detail);
});
