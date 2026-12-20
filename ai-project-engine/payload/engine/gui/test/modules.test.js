'use strict';
// 功能模块列表·后端单测（engine-gui-project-modules 00-decisions.md D-PM-10：V1–V9a、V10、V11、V9b）
// 被测：lib/pipeline.js 的模块级纯函数、parsePipeline 追加的 modules / moduleSummary、阶段标题随语言
//（Gate 1 W-1 修法 a）。设置键 moduleLayout 的用例（V12–V17）在 settings.test.js。
// 用例次序：V1…V9a、V10、V11，V9b 排在文件最后（它改的是进程级语言，D-PM-10 V9b）。
// 📎 全文级参考示例声明（demo）：本文件的项目名（smoke-pm）、模块名（auth、order-entry、reports、settings、
//    import-slice、read-model、audit-notes、mod-07…mod-12、mod-a）与夹具仓里的 profile 名（demo）全是中性示例
//   （D-PM-10 的夹具、engine/cli/test/helper.js 的测试仓），不对应任何真实项目。

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

// 注册表 / 设置 / 历史都落在临时家目录（V11 要起进程内实例；做法同 test/improvements.test.js）
const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

const { createServer } = require('../server.js');
const { parsePipeline, moduleStates } = require('../lib/pipeline.js');
const { initLang, DICTS } = require('../../cli/lib/i18n.js');

// fetch 不肯连的端口：WHATWG Fetch「bad port」表里落在本机动态端口段内的那些（本机 `netsh int ipv4 show dynamicport tcp`
// 是 1024 起 13977 个，不是 Windows 缺省的 49152 起）。listen(0) 约千分之一会抽中其中一个，抽中时 fetch 在建连之前就抛
//「fetch failed」（cause: bad port），与被测代码无关。抽中就关掉重听——端口仍然由系统分配。
const FETCH_BLOCKED_PORTS = new Set([1719, 1720, 1723, 2049, 3659, 4045, 4190, 5060, 5061, 6000, 6566, 6665, 6666, 6667, 6668, 6669, 6679, 6697, 10080]);

async function withServer(fn) {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  if (FETCH_BLOCKED_PORTS.has(server.address().port)) {
    await new Promise((resolve) => server.close(resolve));
    return withServer(fn);
  }
  const base = `http://127.0.0.1:${server.address().port}`;
  try { await fn(base); } finally { await new Promise((resolve) => server.close(resolve)); }
}

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  return { status: res.status, data: await res.json() };
};

// ---------- 夹具（D-PM-10「夹具」节；两端共用同一份内容）----------
// F-PM6 整篇 INDEX = 头（到 modules: 为止）+ 六条模块 + 闭合栏；其余四份按设计的定义由它派生。
const PM_HEAD = [
  '---',
  '# smoke-pm 工作区索引（schema 见 engine/01-pipeline-definition.md §2.5；由孵化向导初始化，',
  '# 流水线阶段状态随 /design、/feature、/validate 推进更新）',
  'pipeline: []',
  'reference:',
  '  - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }',
  '  - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }',
  '  - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }',
  'modules:',
  '',
].join('\n');

const PM6_MODULES = `  - name: auth
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
      backend:      { status: complete }
      frontend:     { status: complete }
    gates:
      gate1: { status: pass }
      gate2: { status: pass }
  - name: order-entry
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
      backend:      { status: in_progress }
      frontend:     { status: todo }
    gates:
      gate1: { status: pass }
      gate2: { status: pending }
  - name: reports
    domain: supporting
    stages:
      requirement:  { status: complete }
      api:          { status: partial }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
  - name: settings
    domain: supporting
    stages:
      requirement:  { status: todo }
      api:          { status: todo }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
  - name: import-slice
    domain: generic
    stages:
      requirement:  { status: complete }
    gates:
      gate1: { status: n/a }
      gate2: { status: n/a }
  - name: read-model
    domain: core
    stages:
      requirement:  { status: complete }
      api:          { status: complete }
      interaction:  { status: complete }
    gates:
      gate1: { status: warn }
      gate2: { status: pass }
`;

// F-PM8 追加的两条（零计入、未命名、无域）
const PM8_EXTRA = `  - name: audit-notes
    domain: generic
    stages:
      validation:   { status: complete }
    gates:
      gate1: { status: n/a }
      gate2: { status: n/a }
  - stages:
      backend:      { status: todo }
    gates: {}
`;

// F-PM12 追加的六条同形模块（name 依次换）
const pmMod = (name) => `  - name: ${name}
    domain: core
    stages:
      requirement:  { status: todo }
      api:          { status: todo }
      interaction:  { status: todo }
      backend:      { status: todo }
      frontend:     { status: todo }
    gates:
      gate1: { status: pending }
      gate2: { status: pending }
`;

// F-PM6D：所有非 complete 的段改成 complete、所有非 pass 的门改成 pass（n/a 保持 n/a）
const allDone = (text) => text
  .replace(/((?:requirement|api|interaction|backend|frontend):\s+\{ status: )(?!complete\b|n\/a\b)(\S+)/g, '$1complete')
  .replace(/((?:gate1|gate2): \{ status: )(?!pass\b|n\/a\b)(\S+)/g, '$1pass');

const PM12 = PM_HEAD + PM6_MODULES + ['mod-07', 'mod-08', 'mod-09', 'mod-10', 'mod-11', 'mod-12'].map(pmMod).join('') + '---\n';
const PM_FIX = {
  'F-PM6': PM_HEAD + PM6_MODULES + '---\n',
  'F-PM6D': allDone(PM_HEAD + PM6_MODULES + '---\n'),
  'F-PM8': PM_HEAD + PM6_MODULES + PM8_EXTRA + '---\n',
  'F-PM12': PM12,
  'F-PM12b': PM12.replace(/(- name: mod-07\n[\s\S]*?backend:\s+\{ status: )todo( \})/, '$1in_progress$2'),
  // 坏索引三种（D-PM-10）：空 / 无法解析 / 无索引（整篇去掉 frontmatter，只剩一行正文）
  empty: '---\nmodules: []\n---\n',
  badYaml: '---\nmodules: [未闭合\n---\n',
  noIndex: 'workspace index body\n',
  // V7 的另外两种坏输入：modules 为 null、条目不是对象
  nullModules: '---\nmodules:\n---\n',
  scalarEntry: '---\nmodules:\n  - foo\n---\n',
};

// ---------- 期望值与留档 ----------
const STAGE_IDS = ['design', 'gate1', 'backend', 'frontend', 'gate2'];
const ZH_TITLES = ['设计 D0-D4', 'Gate 1', '后端 B1-B7', '前端 F1-F4', 'Gate 2'];
const EN_TITLES = ['Design D0-D4', 'Gate 1', 'Backend B1-B7', 'Frontend F1-F4', 'Gate 2'];
const MODULE_KEYS = ['name', 'domain', 'status', 'counted', 'done', 'stages'];

// 一个 ModuleState 的期望（字段次序同 D-PM-4）；statuses 是五段状态，null = 不计
const mstate = (name, domain, status, counted, done, statuses) => ({
  name, domain, status, counted, done,
  stages: statuses.map((s, i) => ({ id: STAGE_IDS[i], status: s })),
});
const summary = (total, complete, inProgress, pending) => ({ total, complete, inProgress, pending });
const NO_SUMMARY = summary(0, 0, 0, 0);

// F-PM6 的六个模块（D-PM-4「完整示例」逐项照抄；次序 = INDEX 声明次序）
const PM6_EXPECT = [
  mstate('auth', 'core', 'complete', 5, 5, ['complete', 'complete', 'complete', 'complete', 'complete']),
  mstate('order-entry', 'core', 'in_progress', 5, 2, ['complete', 'complete', 'in_progress', 'pending', 'pending']),
  mstate('reports', 'supporting', 'in_progress', 5, 0, ['in_progress', 'pending', 'pending', 'pending', 'pending']),
  mstate('settings', 'supporting', 'pending', 5, 0, ['pending', 'pending', 'pending', 'pending', 'pending']),
  mstate('import-slice', 'generic', 'complete', 1, 1, ['complete', null, null, null, null]),
  mstate('read-model', 'core', 'in_progress', 3, 2, ['complete', 'in_progress', null, null, 'complete']),
];

// 改造前留档（2026-12-20 实施前用改造前的 parsePipeline 打印；D-PM-10 V9a）。每条是老四字段
// current / nextCommand / stages / reason，数值逐字照抄 10-impl-backend.md 的「V9 留档」。
// V1 = F-PM6；V7 = 降级五输入（空 / null / 条目是标量 / 坏 YAML / 无 frontmatter）。
const IN_PROGRESS_ROWS = [
  { id: 'design', title: '设计 D0-D4', status: 'in_progress', command: '/design' },
  { id: 'gate1', title: 'Gate 1', status: 'in_progress', command: '/validate' },
  { id: 'backend', title: '后端 B1-B7', status: 'in_progress', command: '/feature' },
  { id: 'frontend', title: '前端 F1-F4', status: 'in_progress', command: '/feature' },
  { id: 'gate2', title: 'Gate 2', status: 'in_progress', command: '/validate' },
];
const PENDING_ROWS = [
  { id: 'design', title: '设计 D0-D4', status: 'pending', command: '/design' },
  { id: 'gate1', title: 'Gate 1', status: 'pending', command: '/validate' },
  { id: 'backend', title: '后端 B1-B7', status: 'pending', command: '/feature' },
  { id: 'frontend', title: '前端 F1-F4', status: 'pending', command: '/feature' },
  { id: 'gate2', title: 'Gate 2', status: 'pending', command: '/validate' },
];
const BEFORE = {
  'V1': { current: 'design', nextCommand: '/design', stages: IN_PROGRESS_ROWS, reason: null },
  'V7-1': { current: 'design', nextCommand: '/design', stages: PENDING_ROWS, reason: 'no-modules' },
  'V7-2': { current: 'design', nextCommand: '/design', stages: PENDING_ROWS, reason: 'no-modules' },
  'V7-3': { current: 'design', nextCommand: '/design', stages: PENDING_ROWS, reason: 'no-modules' },
  'V7-4': { current: null, nextCommand: null, stages: [], reason: 'bad-yaml' },
  'V7-5': { current: null, nextCommand: null, stages: [], reason: 'no-index' },
};
// 补充留档（设计 V9a 只要求 V1、V7；这几条是「只增不改」的额外证据，同样照抄 10-impl-backend.md）
const BEFORE_EXTRA = {
  null: { current: null, nextCommand: null, stages: [], reason: 'no-index' },
  'F-PM6D': { current: 'delivered', nextCommand: null, stages: [
    { id: 'design', title: '设计 D0-D4', status: 'complete', command: '/design' },
    { id: 'gate1', title: 'Gate 1', status: 'complete', command: '/validate' },
    { id: 'backend', title: '后端 B1-B7', status: 'complete', command: '/feature' },
    { id: 'frontend', title: '前端 F1-F4', status: 'complete', command: '/feature' },
    { id: 'gate2', title: 'Gate 2', status: 'complete', command: '/validate' },
  ], reason: null },
  'F-PM8': BEFORE['V1'], // 留档与 V1 逐字相同
  'F-PM12': BEFORE['V1'], // 同上
  'F-PM12b': BEFORE['V1'], // 同上
};
const legacy = (r) => ({ current: r.current, nextCommand: r.nextCommand, stages: r.stages, reason: r.reason });

// ---------- 小助手 ----------
// 把模块数组写成 INDEX frontmatter（标量用 JSON 写法，YAML 兼容：双引号串 / 数字 / 布尔 / null）
const scalar = (v) => (typeof v === 'string' ? JSON.stringify(v) : String(v));
function toIndex(modules) {
  const body = modules.map((m) => {
    const lines = [];
    Object.entries(m).forEach(([k, v], j) => {
      const head = j === 0 ? '  - ' : '    ';
      if (v && typeof v === 'object') {
        lines.push(`${head}${k}:`);
        for (const [k2, v2] of Object.entries(v)) {
          lines.push(`      ${k2}: ${v2 && typeof v2 === 'object' ? `{ status: ${scalar(v2.status)} }` : scalar(v2)}`);
        }
      } else {
        lines.push(`${head}${k}: ${scalar(v)}`);
      }
    });
    return lines.join('\n');
  }).join('\n');
  return `---\nmodules:\n${body}\n---\n`;
}

// 不经被测函数，从 frontmatter 取出模块数组（与 parsePipeline 的过滤同口径：只留对象条目）
function rawModules(text) {
  const body = String(text).replace(/^\uFEFF/, '').match(/^---\r?\n([\s\S]*?)\r?\n---/)[1];
  const data = require('../../cli/lib/yaml').parse(body);
  return (data.modules || []).filter((m) => m && typeof m === 'object');
}

// 各模块该段状态（忽略不计）按三路规则再聚合；空集按未开始（D-PM-2「对齐的机械保证」）
function reaggregated(result, i) {
  const parts = result.modules.map((m) => m.stages[i].status).filter((s) => s !== null);
  if (!parts.length) return 'pending';
  if (parts.every((p) => p === 'complete')) return 'complete';
  if (parts.every((p) => p === 'pending')) return 'pending';
  return 'in_progress';
}

// 独立参考实现（不调被测代码，照 D-PM-2 的规则表从模块数组直接算）：每个模块的五段状态与三态、
// 项目级五段 = 各模块该段状态（忽略不计）再聚合（空集按未开始）。归一表与三路规则在这里各写一遍
const REF_NA = new Set(['n/a', 'na', 'not_applicable', 'not-applicable', 'skip', 'skipped']);
const refNorm = (v) => {
  const s = String((v && typeof v === 'object' ? v.status : v) || '').toLowerCase();
  if (REF_NA.has(s)) return null;
  if (['complete', 'pass', 'passed', 'done'].includes(s)) return 'complete';
  if (['partial', 'in_progress', 'designing', 'building', 'warn'].includes(s)) return 'in_progress';
  return 'pending'; // todo / pending / fail 与不认识的值
};
const refThreeWay = (parts) => (!parts.length ? 'pending'
  : parts.every((p) => p === 'complete') ? 'complete' : parts.every((p) => p === 'pending') ? 'pending' : 'in_progress');
const REF_STAGE_KEYS = [['requirement', 'api', 'interaction'], null, ['backend'], ['frontend'], null];
function refResult(modules) {
  const states = modules.map((mod) => {
    const stages = STAGE_IDS.map((id, i) => {
      const parts = [];
      if (REF_STAGE_KEYS[i]) {
        const st = mod.stages && typeof mod.stages === 'object' ? mod.stages : {};
        for (const k of REF_STAGE_KEYS[i]) {
          if (!(k in st)) continue;
          const n = refNorm(st[k]);
          if (n !== null) parts.push(n);
        }
      } else {
        const g = mod.gates && typeof mod.gates === 'object' ? mod.gates : {};
        if (id in g) {
          const n = refNorm(g[id]);
          if (n !== null) parts.push(n);
        }
      }
      return parts.length ? refThreeWay(parts) : null;
    });
    const counted = stages.filter((s) => s !== null);
    const text = (v) => (typeof v === 'string' && v !== '' ? v : null);
    return { name: text(mod.name), domain: text(mod.domain), status: refThreeWay(counted), counted: counted.length, done: counted.filter((s) => s === 'complete').length,
      stages: stages.map((s, i) => ({ id: STAGE_IDS[i], status: s })) };
  });
  return { states, projectStages: STAGE_IDS.map((_, i) => refThreeWay(states.map((m) => m.stages[i].status).filter((s) => s !== null))) };
}

// 固定种子的伪随机：每次跑同一批输入，失败可复现
let seed = 20261219;
const rnd = () => { seed = (Math.imul(seed, 1103515245) + 12345) & 0x7fffffff; return seed / 0x7fffffff; };
const pick = (arr) => arr[Math.floor(rnd() * arr.length)];
const RANDOM_KEYS = ['requirement', 'api', 'interaction', 'backend', 'frontend', 'validation'];
const RANDOM_VALS = ['complete', 'pass', 'passed', 'done', 'partial', 'in_progress', 'designing', 'building', 'warn',
  'todo', 'pending', 'fail', 'n/a', 'na', 'not_applicable', 'not-applicable', 'skip', 'skipped', 'N/A', 'Complete', '', 'weird'];
function randomModules() {
  const count = Math.floor(rnd() * 7); // 0–6 个模块
  return Array.from({ length: count }, (_, i) => {
    const m = {};
    if (rnd() < 0.9) m.name = `mod-${i}`;
    if (rnd() < 0.7) m.domain = pick(['core', 'supporting', 'generic', '']);
    if (rnd() < 0.85) {
      m.stages = {};
      for (const k of RANDOM_KEYS) if (rnd() < 0.6) m.stages[k] = rnd() < 0.5 ? { status: pick(RANDOM_VALS) } : pick(RANDOM_VALS);
    }
    if (rnd() < 0.85) {
      m.gates = {};
      for (const k of ['gate1', 'gate2']) if (rnd() < 0.7) m.gates[k] = rnd() < 0.5 ? { status: pick(RANDOM_VALS) } : pick(RANDOM_VALS);
    }
    if (!Object.keys(m).length) m.name = `mod-${i}`; // 不生成空条目（YAML 里的空项解析成 null，会被过滤掉，不是模块）
    return m;
  });
}

// ---------- V1–V7：纯函数 ----------
const done = () => ({ requirement: 'complete', api: 'complete', interaction: 'complete', backend: 'complete', frontend: 'complete' });

test('V1 纯函数·三态齐全：六模块夹具的 status / counted / done / 五段状态与期望逐项相等，汇总 (6, 2, 3, 1)', () => {
  const r = parsePipeline(PM_FIX['F-PM6']);
  assert.deepStrictEqual(r.modules, PM6_EXPECT);
  assert.deepStrictEqual(r.moduleSummary, summary(6, 2, 3, 1));
  // 导出的纯函数入口与 parsePipeline 内部用的是同一份判定
  assert.deepStrictEqual(moduleStates(rawModules(PM_FIX['F-PM6'])), r.modules);
  // 字段与次序（D-PM-4）：追加的两个字段排在既有四字段之后；ModuleState / ModuleStage / moduleSummary 的键序
  assert.deepStrictEqual(Object.keys(r), ['current', 'nextCommand', 'stages', 'reason', 'modules', 'moduleSummary'], 'result 的字段次序');
  assert.deepStrictEqual(Object.keys(r.moduleSummary), ['total', 'complete', 'inProgress', 'pending'], 'moduleSummary 的键序');
  for (const m of r.modules) {
    assert.deepStrictEqual(Object.keys(m), MODULE_KEYS, `模块 ${m.name} 的键序`);
    assert.deepStrictEqual(m.stages.map((s) => s.id), STAGE_IDS, '五段的 id 与顶层 stages 同组同序');
    for (const s of m.stages) assert.deepStrictEqual(Object.keys(s), ['id', 'status'], '每段的键序');
  }
  assert.deepStrictEqual(r.stages.map((s) => s.id), STAGE_IDS);
});

test('V2 纯函数·只计已声明段：没声明的段 status 为 null，不计入 counted；设计段只按声明了的 key 判', () => {
  const r = parsePipeline(toIndex([
    { name: 'mod-only-req', stages: { requirement: 'complete' } },
    { name: 'mod-two-of-three', stages: { requirement: 'complete', interaction: 'todo' } },
    { name: 'mod-has-backend', stages: { backend: 'todo' } },
  ]));
  assert.deepStrictEqual(r.modules[0].stages.map((s) => s.status), ['complete', null, null, null, null]);
  assert.strictEqual(r.modules[0].counted, 1, '只声明了 requirement：计入 1 段');
  assert.strictEqual(r.modules[0].done, 1);
  assert.strictEqual(r.modules[0].status, 'complete');
  // 设计段 = requirement + api + interaction 合并判：缺 api 不拖累，只按声明了的两个 key 判（一完成一未开始 → 进行中）
  assert.deepStrictEqual(r.modules[1].stages.map((s) => s.status), ['in_progress', null, null, null, null]);
  assert.strictEqual(r.modules[1].counted, 1);
  // 别的模块声明了 backend，不会让没声明的模块也被计入
  assert.strictEqual(r.modules[2].stages[2].status, 'pending');
  assert.strictEqual(r.modules[0].stages[2].status, null);
  assert.strictEqual(r.modules[1].stages[2].status, null);
  assert.deepStrictEqual(r.moduleSummary, summary(3, 1, 1, 1));
});

test('V3 纯函数·n/a 族六种写法：段与门上的 n/a、na、not_applicable、not-applicable、skip、skipped 一律不计（null）', () => {
  const naFamily = ['n/a', 'na', 'not_applicable', 'not-applicable', 'skip', 'skipped'];
  const modules = naFamily.map((w) => ({
    name: `mod-${w}`,
    stages: { requirement: w, api: w, interaction: w, backend: w, frontend: w },
    gates: { gate1: w, gate2: w },
  }));
  const r = parsePipeline(toIndex(modules));
  assert.strictEqual(r.modules.length, naFamily.length);
  r.modules.forEach((m) => {
    assert.deepStrictEqual(m.stages.map((s) => s.status), [null, null, null, null, null], `${m.name}：五段都不计`);
    assert.strictEqual(m.counted, 0, `${m.name}：不计入任何段`);
  });
  // n/a 与已完成的 key 并存：只计已完成的那个
  const mixed = parsePipeline(toIndex([{ name: 'mod-mixed', stages: { requirement: 'complete', api: 'n/a', interaction: 'skip' }, gates: { gate1: 'N/A' } }]));
  assert.deepStrictEqual(mixed.modules[0].stages.map((s) => s.status), ['complete', null, null, null, null]);
  assert.strictEqual(mixed.modules[0].counted, 1);
  // 大小写不敏感（归一先转小写，现有口径）
  const cased = parsePipeline(toIndex([{ name: 'mod-cased', stages: { backend: 'Skipped' } }]));
  assert.strictEqual(cased.modules[0].stages[2].status, null);
});

test('V4 纯函数·fail / pending / todo：门禁与段的这三种值都按未开始（pending）计，沿用现有归一', () => {
  const r = parsePipeline(toIndex([
    { name: 'mod-gate-fail', stages: done(), gates: { gate1: 'fail' } },
    { name: 'mod-gate-pending', stages: done(), gates: { gate1: 'pending', gate2: 'fail' } },
    { name: 'mod-all-open', stages: { requirement: 'todo', api: 'pending', interaction: 'todo' }, gates: { gate1: 'fail' } },
  ]));
  // 门禁 fail 落 pending 且照常计入：模块因此是「做了一部分」→ 进行中
  assert.deepStrictEqual(r.modules[0].stages.map((s) => s.status), ['complete', 'pending', 'complete', 'complete', null]);
  assert.deepStrictEqual([r.modules[0].status, r.modules[0].counted, r.modules[0].done], ['in_progress', 4, 3]);
  assert.deepStrictEqual(r.modules[1].stages.map((s) => s.status), ['complete', 'pending', 'complete', 'complete', 'pending']);
  assert.deepStrictEqual([r.modules[1].status, r.modules[1].counted, r.modules[1].done], ['in_progress', 5, 3]);
  // 段 todo / pending、门 fail：全是未开始 → 模块未开始
  assert.deepStrictEqual(r.modules[2].stages.map((s) => s.status), ['pending', 'pending', null, null, null]);
  assert.deepStrictEqual([r.modules[2].status, r.modules[2].counted, r.modules[2].done], ['pending', 2, 0]);
  // 与项目级流水线条同口径：门禁 fail 在项目级也按未开始算（三个模块的 gate1 都是 pending）
  assert.strictEqual(r.stages[1].status, 'pending');
});

test('V5 纯函数·零计入段：只声明了五段之外的 key、门全是 n/a 的模块 → 未开始、counted 0、五段全 null', () => {
  const r = parsePipeline(PM_FIX['F-PM8']);
  const audit = r.modules[6];
  assert.strictEqual(audit.name, 'audit-notes');
  assert.strictEqual(audit.status, 'pending');
  assert.strictEqual(audit.counted, 0);
  assert.strictEqual(audit.done, 0);
  assert.deepStrictEqual(audit.stages.map((s) => s.status), [null, null, null, null, null]);
  // 列入清单与汇总（未开始数里有它）
  assert.strictEqual(r.modules.length, 8);
  assert.deepStrictEqual(r.moduleSummary, summary(8, 2, 3, 3));
});

test('V6 纯函数·name / domain 缺失或空串 → null；字符串原样透传', () => {
  const r = parsePipeline(toIndex([
    { stages: { backend: 'complete' } }, // 两个都没写
    { name: '', domain: '', stages: { backend: 'complete' } }, // 空串
    { name: 123, domain: true, stages: { backend: 'complete' } }, // 不是字符串
    { name: null, domain: null, stages: { backend: 'complete' } }, // 显式 null
    { name: 'mod-x', domain: 'core', stages: { backend: 'complete' } }, // 都有：原样
    { name: 'mod-no-domain', stages: { backend: 'complete' } },
  ]));
  assert.deepStrictEqual(r.modules.map((m) => [m.name, m.domain]), [
    [null, null], [null, null], [null, null], [null, null], ['mod-x', 'core'], ['mod-no-domain', null],
  ]);
  // name / domain 缺失不影响判定
  for (const m of r.modules) assert.deepStrictEqual([m.status, m.counted, m.done], ['complete', 1, 1]);
});

test('V7 纯函数·降级五输入：modules 为空数组，reason 为 no-modules ×3 / bad-yaml / no-index，汇总四个 0', () => {
  const cases = [
    ['空 modules', PM_FIX.empty, 'no-modules'],
    ['modules 为 null', PM_FIX.nullModules, 'no-modules'],
    ['条目不是对象', PM_FIX.scalarEntry, 'no-modules'],
    ['坏 YAML', PM_FIX.badYaml, 'bad-yaml'],
    ['无 frontmatter', PM_FIX.noIndex, 'no-index'],
  ];
  for (const [label, text, reason] of cases) {
    const r = parsePipeline(text);
    assert.strictEqual(r.reason, reason, label);
    assert.deepStrictEqual(r.modules, [], `${label}：modules 是空数组`);
    assert.deepStrictEqual(r.moduleSummary, NO_SUMMARY, `${label}：汇总四个 0`);
  }
  // 路由读不到 INDEX 时传的是 null，同样降级
  const none = parsePipeline(null);
  assert.strictEqual(none.reason, 'no-index');
  assert.deepStrictEqual(none.modules, []);
  assert.deepStrictEqual(none.moduleSummary, NO_SUMMARY);
  // 不是对象的条目（标量）不列入清单，清单里只剩对象条目；空映射 {} 是对象条目，算一个零计入的未开始模块
  //（沿用 parsePipeline 既有的条目过滤，改造前就是这个口径）
  const mixed = parsePipeline('---\nmodules:\n  - {}\n  - name: mod-kept\n    stages:\n      backend: { status: todo }\n  - foo\n---\n');
  assert.deepStrictEqual(mixed.modules.map((m) => [m.name, m.status, m.counted]), [[null, 'pending', 0], ['mod-kept', 'pending', 1]]);
  assert.deepStrictEqual(mixed.moduleSummary, summary(2, 0, 0, 2));
});

test('V8 对齐：项目级段状态 == 各模块该段状态（忽略不计）再聚合——五份固定夹具 + 随机 300 组，并与独立参考实现逐项相等', () => {
  const compare = (label, r, modules) => {
    const ref = refResult(modules);
    assert.deepStrictEqual(r.modules, ref.states, `${label}：模块清单 = 独立参考实现`);
    assert.deepStrictEqual(r.stages.map((s) => s.status), ref.projectStages, `${label}：项目级五段 = 参考实现（各模块该段再聚合）`);
    STAGE_IDS.forEach((_, i) => assert.strictEqual(r.stages[i].status, reaggregated(r, i), `${label} 的 ${STAGE_IDS[i]} 段：项目级 == 被测输出的再聚合`));
  };
  for (const id of ['F-PM6', 'F-PM6D', 'F-PM8', 'F-PM12', 'F-PM12b']) {
    compare(id, parsePipeline(PM_FIX[id]), rawModules(PM_FIX[id]));
  }
  for (let n = 0; n < 300; n++) {
    const modules = randomModules();
    const text = toIndex(modules);
    compare(`第 ${n} 组`, parsePipeline(text), modules);
    const r = parsePipeline(text);
    // 汇总与清单对得上
    const count = (s) => r.modules.filter((m) => m.status === s).length;
    assert.deepStrictEqual(r.moduleSummary, summary(r.modules.length, count('complete'), count('in_progress'), count('pending')), `第 ${n} 组的汇总：\n${text}`);
  }
});

test('V9a 只增不改（zh 缺省语言）：V1、V7 全部输入的 current / nextCommand / stages / reason 与改造前留档逐字相等', () => {
  initLang('zh-CN'); // 钉扎缺省语言（测试进程不调 initLang 时本就是 zh-CN；后面的 V11 会改语言）
  const inputs = [
    ['V1', PM_FIX['F-PM6']],
    ['V7-1', PM_FIX.empty],
    ['V7-2', PM_FIX.nullModules],
    ['V7-3', PM_FIX.scalarEntry],
    ['V7-4', PM_FIX.badYaml],
    ['V7-5', PM_FIX.noIndex],
  ];
  for (const [id, text] of inputs) {
    const r = parsePipeline(text);
    assert.deepStrictEqual(legacy(r), BEFORE[id], id);
  }
  // 补充（不计入 V9a 的字面范围）：路由读不到文件时的实参 null，与另外四份夹具
  assert.deepStrictEqual(legacy(parsePipeline(null)), BEFORE_EXTRA.null, 'null');
  assert.deepStrictEqual(legacy(parsePipeline(PM_FIX['F-PM6D'])), BEFORE_EXTRA['F-PM6D'], 'F-PM6D');
  for (const id of ['F-PM8', 'F-PM12', 'F-PM12b']) assert.deepStrictEqual(legacy(parsePipeline(PM_FIX[id])), BEFORE_EXTRA[id], id);
});

test('V10 summary：moduleSummary 四数 = 各状态个数（五份夹具），并与 D-PM-10 的期望数字逐项相等', () => {
  const expect = [
    ['F-PM6', 6, 2, 3, 1],
    ['F-PM6D', 6, 6, 0, 0],
    ['F-PM8', 8, 2, 3, 3],
    ['F-PM12', 12, 2, 3, 7],
    ['F-PM12b', 12, 2, 4, 6],
  ];
  for (const [id, total, c, p, w] of expect) {
    const r = parsePipeline(PM_FIX[id]);
    assert.deepStrictEqual(r.moduleSummary, summary(total, c, p, w), id);
    assert.strictEqual(r.moduleSummary.total, r.modules.length, `${id}：total = modules.length`);
    // 按模块逐个数（模块的 status 取值是 in_progress，汇总字段名是 inProgress）
    const count = (s) => r.modules.filter((m) => m.status === s).length;
    assert.deepStrictEqual(
      [r.moduleSummary.total, r.moduleSummary.complete, r.moduleSummary.inProgress, r.moduleSummary.pending],
      [r.modules.length, count('complete'), count('in_progress'), count('pending')],
      `${id}：按模块逐个数`,
    );
  }
  // F-PM6D：六个模块全部已完成，段完成数依次 5/5、5/5、5/5、5/5、1/1、3/3；F-PM12b：mod-07 的后端进行中 → 升为进行中
  const d = parsePipeline(PM_FIX['F-PM6D']);
  assert.deepStrictEqual(d.modules.map((m) => `${m.done}/${m.counted}`), ['5/5', '5/5', '5/5', '5/5', '1/1', '3/3']);
  assert.ok(d.modules.every((m) => m.status === 'complete'));
  assert.deepStrictEqual(d.modules.map((m) => m.name), ['auth', 'order-entry', 'reports', 'settings', 'import-slice', 'read-model'], '次序 = INDEX 声明次序');
  const b = parsePipeline(PM_FIX['F-PM12b']);
  assert.strictEqual(b.modules[6].name, 'mod-07');
  assert.deepStrictEqual(b.modules[6].stages.map((s) => s.status), ['pending', 'pending', 'in_progress', 'pending', 'pending']);
  assert.strictEqual(b.modules[6].status, 'in_progress');
});

test('V11 e2e 契约：GET /pipeline 回读 modules / moduleSummary 的形状；PUT lang 之后阶段标题跟着换（热更新路径）', async () => {
  const { mkRepo } = require('../../cli/test/helper.js');
  const dir = mkRepo({ active: 'demo' }); // 夹具仓：单模块 mod-a（backend todo）
  const indexFile = path.join(dir, 'profiles', 'demo', 'workspace', 'INDEX.md');
  await withServer(async (base) => {
    const added = await api(base, 'POST', '/api/projects', { root: dir, note: 'modules e2e' });
    assert.strictEqual(added.status, 200, JSON.stringify(added.data));
    const id = added.data.project.id;
    const url = `/api/projects/${id}/pipeline`;
    try {
      const p0 = await api(base, 'GET', url);
      assert.strictEqual(p0.status, 200);
      assert.strictEqual(p0.data.ok, true);
      assert.deepStrictEqual(Object.keys(p0.data.result), ['current', 'nextCommand', 'stages', 'reason', 'modules', 'moduleSummary']);
      assert.deepStrictEqual(p0.data.result.modules.map((m) => [m.name, m.domain, m.status, m.counted, m.done]), [['mod-a', null, 'pending', 1, 0]]);
      assert.deepStrictEqual(p0.data.result.moduleSummary, summary(1, 0, 0, 1));

      // 覆写 INDEX 为 F-PM6：端点回读 = 直接调 parsePipeline 的结果（判定只在服务端做一次）
      fs.writeFileSync(indexFile, PM_FIX['F-PM6']);
      const p1 = await api(base, 'GET', url);
      assert.strictEqual(p1.data.result.reason, null);
      assert.deepStrictEqual(p1.data.result.moduleSummary, summary(6, 2, 3, 1));
      assert.deepStrictEqual(p1.data.result.modules, PM6_EXPECT);
      for (const m of p1.data.result.modules) {
        assert.deepStrictEqual(Object.keys(m), MODULE_KEYS);
        assert.strictEqual(m.stages.length, 5);
        for (const s of m.stages) assert.deepStrictEqual(Object.keys(s), ['id', 'status']);
      }
      assert.deepStrictEqual(p1.data.result.stages.map((s) => s.title), ZH_TITLES);

      // 热更新路径：PUT lang 之后不重启，标题按新语言给；模块数据不动
      const put = await api(base, 'PUT', '/api/settings', { lang: 'en' });
      assert.strictEqual(put.status, 200, JSON.stringify(put.data));
      const p2 = await api(base, 'GET', url);
      assert.deepStrictEqual(p2.data.result.stages.map((s) => s.title), EN_TITLES);
      assert.deepStrictEqual(p2.data.result.modules, PM6_EXPECT);
      assert.deepStrictEqual(p2.data.result.moduleSummary, summary(6, 2, 3, 1));
      assert.strictEqual(p2.data.result.current, 'design');
      assert.strictEqual(p2.data.result.nextCommand, '/design');
    } finally {
      await api(base, 'PUT', '/api/settings', { lang: 'auto' });
      initLang('zh-CN'); // 服务端的语言是进程级的：钉回缺省，V9b 之前的断言都按 zh 写
      await api(base, 'DELETE', `/api/projects/${id}`);
    }
  });
});

test('V9b 阶段标题随语言（Gate 1 W-1 修法 a）：en 下三处可译标题取 en 字典值，zh 复原后不变；两种降级仍是空数组', () => {
  try {
    initLang('en');
    const en = parsePipeline(PM_FIX['F-PM6']).stages.map((s) => s.title);
    assert.deepStrictEqual(en, EN_TITLES);
    // 取值来源：engine/cli/lib/lang/en.js 的 srv.pipeline.stageDesign / stageBackend / stageFrontend；两个门是字面量
    assert.deepStrictEqual(en, [DICTS.en['srv.pipeline.stageDesign'], 'Gate 1', DICTS.en['srv.pipeline.stageBackend'], DICTS.en['srv.pipeline.stageFrontend'], 'Gate 2']);
    // no-index 与 bad-yaml 两处提前返回：stages 仍是 []
    assert.deepStrictEqual(parsePipeline(PM_FIX.noIndex).stages, []);
    assert.deepStrictEqual(parsePipeline(PM_FIX.badYaml).stages, []);
    // no-modules 不算降级到空行：照常出 5 行，标题跟语言走
    assert.deepStrictEqual(parsePipeline(PM_FIX.empty).stages.map((s) => s.title), EN_TITLES);
    // 模块数据不随语言变
    assert.deepStrictEqual(parsePipeline(PM_FIX['F-PM6']).modules, PM6_EXPECT);
    // 来回切：每次取值都跟当时的语言（标题不在模块加载期固化）
    initLang('zh-CN');
    assert.deepStrictEqual(parsePipeline(PM_FIX['F-PM6']).stages.map((s) => s.title), ZH_TITLES);
    initLang('en');
    assert.deepStrictEqual(parsePipeline(PM_FIX['F-PM8']).stages.map((s) => s.title), EN_TITLES);
  } finally {
    initLang('zh-CN'); // 复原写在 finally：语言是进程级的
  }
  assert.deepStrictEqual(parsePipeline(PM_FIX['F-PM6']).stages.map((s) => s.title), ZH_TITLES);
});
