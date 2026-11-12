'use strict';
// 老版文档中心复活 e2e（doc-center 接入）：/doc-center/ 静态 + /dc/api/* 六端点老契约 +
// doc-center.json 生成器（DDD / business-arch 兜底 / 已有原样 / 写入失败内存兜底 / 裸仓单域卡 / 无激活空契约）

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const http = require('node:http');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-dc-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

const { createServer } = require('../server.js');
const { mkRepo, write } = require('../../cli/test/helper.js');

// 原始路径直发（fetch/undici 会把 %2e%2e 规范化，测不到服务端解码后的包含校验）
const rawStatus = (base, rawPath) => new Promise((resolve, reject) => {
  const u = new URL(base);
  http.request({ host: u.hostname, port: u.port, path: rawPath }, (res) => {
    res.resume();
    resolve(res.statusCode);
  }).on('error', reject).end();
});

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  const raw = await res.text(); // 统一先取原文（file 端点为 text/plain，流只能读一次）
  let data = null;
  try { data = JSON.parse(raw); } catch { /* 非 JSON（file 端点原文） */ }
  return { status: res.status, data, text: data === null ? raw : null, headers: res.headers };
};

const DOMAIN_MODEL_MD = `# Demo 领域模型（DDD）

## 1. 业务域清单与分层

| 上下文 | 领域分层 | 聚合根 | 核心职责 | 关联上下文 |
|---|---|---|---|---|
| 创作迭代 | 核心域 | Deck、DeckVersion | 创作与版本谱系 | 导出 |
| 素材品牌 | 支撑域 | Asset、BrandKit | 素材与规范管理 | 创作迭代 |

**存储映射（v1）**：领域对象 → MongoDB collection，前缀 dm_。

## 2. 创作迭代域（核心）领域对象清单

| 领域对象 | 建模判定 | 与上级关系 | 归属 | 关键字段 | 使用枚举 | 备注 |
|---|---|---|---|---|---|---|
| Deck | 聚合根 | — | | 名称、类型、主题、状态 | deckStatus、deckType | 状态机见 §4 |
| DeckVersion | 聚合根（独立聚合） | 隶属 Deck（deckId 外联） | 创作迭代域 | 版本号、内容快照 | versionSource | 不可变 |
| 内容块 | 值对象 | DeckVersion.content JSON | 创作迭代域 | 页面树、块类型 | — | 随版本快照 |
| 渠道偏好 | 聚合根（薄建模） | 与用户 1:1 | 渠道偏好域 | 默认渠道 | — | 用户级配置 |
`;

const DATA_MODEL_MD = `# Demo 数据与事务设计

## 1. 聚合与持久映射

Deck→dm_deck/dm_version；Asset→dm_asset。统计只读事实，不独立记账。

## 2. 数据字典与设计DDL

\`\`\`sql
CREATE TABLE dm_account (
  id UUID PRIMARY KEY
);
\`\`\`
`;

const BUSINESS_ARCH_MD = `# Demo 业务架构

## 第一部分：文档概述

### 1.1 背景

## 第二部分：业务架构

### 2.1 创作准备

##### 2.1.1 创作物管理

###### 2.1.1.1 创作物创建

### 2.2 素材管理
`;

// INDEX 覆盖：模块带 domain（生成器 spine 来源）
const INDEX_RICH_MD = `---
modules:
  - name: mod-deck
    domain: 创作迭代
    stages:
      backend: { status: done }
  - name: mod-asset
    domain: 素材品牌
    stages:
      backend: { status: todo }
---
`;
const INDEX_FB_MD = `---
modules:
  - name: mod-prep
    domain: 创作准备
    stages:
      backend: { status: todo }
---
`;

// 树节点扁平化（断言用）
function flatten(nodes, acc = []) {
  for (const n of nodes || []) {
    acc.push(n);
    if (n.children) flatten(n.children, acc);
  }
  return acc;
}

test('老版文档中心 e2e：/doc-center/ 静态 + /dc/api/* 老契约 + doc-center.json 生成器', async () => {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  const reg = (root) => api(base, 'POST', '/api/projects', { root }).then((r) => r.data.project.id);
  const unreg = (id) => api(base, 'DELETE', `/api/projects/${id}`);
  try {
    // ── 1) 静态：/doc-center/ 服务老页本体（1823959 复活，fetch 基路径已改 /dc/api/*）──
    const page = await fetch(base + '/doc-center/');
    assert.strictEqual(page.status, 200);
    assert.ok(page.headers.get('content-type').includes('text/html'));
    const pageHtml = await page.text();
    assert.ok(pageHtml.includes('view-tab'));            // 功能视图|文档视图双 Tab（老页结构）
    assert.ok(pageHtml.includes("fetch('/dc/api/roots')")); // 基路径改造落地
    assert.ok(!pageHtml.includes("fetch('/api/"));      // 无残留旧基路径
    const vendor = await fetch(base + '/doc-center/marked.min.js');
    assert.strictEqual(vendor.status, 200);
    assert.ok((await vendor.text()).includes('marked')); // vendor 文件可达（老页相对引用）
    // 路径逃逸：WHATWG URL 规范化把 %2e%2e 当 ".." 段合并 → 请求落到 /gui/server.js → 404（静态目录不可达）
    assert.strictEqual(await rawStatus(base, '/doc-center/%2e%2e/gui/server.js'), 404);
    assert.strictEqual((await fetch(base + '/doc-center/nope.txt')).status, 403);             // 扩展名白名单外

    // ── 2) names：老版 defaults/doc-center.json 词条 ──
    const names = (await api(base, 'GET', '/dc/api/names')).data;
    assert.strictEqual(names['pipeline-definition'], '流水线定义');

    // ── 3) rich 项目（DDD 双源）注册：roots / tree / file / refs / domains(D+落盘) ──
    const richDir = mkRepo();
    write(path.join(richDir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), DOMAIN_MODEL_MD);
    write(path.join(richDir, 'profiles/demo/workspace/02-detailed/api/data-model-demo.md'), DATA_MODEL_MD);
    write(path.join(richDir, 'profiles/demo/workspace/INDEX.md'), INDEX_RICH_MD);
    write(path.join(richDir, 'profiles/demo/knowledge/a.md'), '# A\n\n见 [b 文档](b.md)\n');
    write(path.join(richDir, 'profiles/demo/knowledge/b.md'), '# B\n\n见 [a 文档](a.md)\n');
    const richId = await reg(richDir);

    const roots = (await api(base, 'GET', '/dc/api/roots')).data;
    assert.strictEqual(roots.active, 'demo');
    assert.strictEqual(roots.roots[0].id, 'engine');
    assert.strictEqual(roots.roots[0].type, 'engine');
    const richRoot = roots.roots.find((r) => r.id === 'project:' + richId);
    assert.ok(richRoot);
    assert.strictEqual(richRoot.type, 'profile');
    assert.strictEqual(richRoot.profileType, 'business');
    assert.strictEqual(richRoot.profileName, 'demo');
    assert.strictEqual(richRoot.active, true);

    // tree（项目根＝激活 profile 目录，path 带 profiles/demo/ 前缀；displayName 走 names-map）
    const richTree = (await api(base, 'GET', '/dc/api/tree?root=project:' + richId)).data;
    assert.ok(Array.isArray(richTree));
    const richPaths = flatten(richTree).map((n) => n.path);
    assert.ok(richPaths.includes('profiles/demo/workspace/02-detailed/prd/domain-model.md'));
    assert.ok(richPaths.includes('profiles/demo/CLAUDE.md'));
    const kbNode = flatten(richTree).find((n) => n.path === 'profiles/demo/knowledge');
    assert.ok(kbNode);
    assert.strictEqual(kbNode.displayName, '知识库'); // defaults names-map: knowledge → 知识库
    // tree（engine 根＝引擎仓 engine/，path 带 engine/ 前缀——openEngineDoc 深链对齐）
    const engineTree = (await api(base, 'GET', '/dc/api/tree?root=engine')).data;
    assert.ok(flatten(engineTree).some((n) => n.path === 'engine/01-pipeline-definition.md'));
    assert.strictEqual((await api(base, 'GET', '/dc/api/tree?root=project:deadbeef')).status, 404);

    // file：项目文档原文 + 引擎手册原文 + 越界/不存在
    const f1 = await api(base, 'GET', '/dc/api/file?path=' + encodeURIComponent('profiles/demo/workspace/02-detailed/prd/domain-model.md'));
    assert.strictEqual(f1.status, 200);
    assert.ok(f1.text.includes('Demo 领域模型'));
    const f2 = await api(base, 'GET', '/dc/api/file?path=' + encodeURIComponent('engine/INDEX.md'));
    assert.strictEqual(f2.status, 200);
    assert.ok(f2.text.length > 0);
    assert.strictEqual((await api(base, 'GET', '/dc/api/file?path=' + encodeURIComponent('../secret.md'))).status, 404);
    assert.strictEqual((await api(base, 'GET', '/dc/api/file?path=' + encodeURIComponent('profiles/demo/nope.md'))).status, 404);

    // refs：md 相对链接互引（refs/refedBy，path 形状与树一致）
    const refs = (await api(base, 'GET', '/dc/api/refs?path=' + encodeURIComponent('profiles/demo/knowledge/a.md'))).data;
    assert.deepStrictEqual(refs.refs, ['profiles/demo/knowledge/b.md']);
    const refedBy = (await api(base, 'GET', '/dc/api/refs?path=' + encodeURIComponent('profiles/demo/knowledge/b.md'))).data;
    assert.ok(refedBy.refedBy.includes('profiles/demo/knowledge/a.md'));

    // domains（DDD 形态）：老契约 domains/domainDetails
    const rich = (await api(base, 'GET', '/dc/api/domains')).data;
    assert.ok(rich.domains['创作迭代']);
    assert.deepStrictEqual(rich.domains['创作迭代'].fishbone.spine.map((s) => s.code), ['mod-deck']); // INDEX 模块为主线
    assert.deepStrictEqual(rich.domains['素材品牌'].fishbone.spine.map((s) => s.code), ['mod-asset']);
    const detail = rich.domainDetails['创作迭代'];
    assert.strictEqual(detail.description, '创作与版本谱系');
    assert.strictEqual(detail.tablePrefix, 'dm_');
    assert.strictEqual(detail.tableCount, 4); // 映射 dm_deck/dm_version/dm_asset + DDL dm_account 并集
    assert.strictEqual(detail.aggregateRoot, 'Deck');
    const deck = detail.objects.find((o) => o.name === 'Deck');
    assert.strictEqual(deck.type, 'aggregate');
    assert.strictEqual(deck.relation, ''); // 「—」占位归一为空（首个聚合根不自我连线）
    const deckVersion = detail.objects.find((o) => o.name === 'DeckVersion');
    assert.strictEqual(deckVersion.type, 'aggregate');
    assert.strictEqual(deckVersion.relation, '隶属 Deck（deckId 外联）'); // 独立聚合保留关系（老页连实体边）
    const block = detail.objects.find((o) => o.name === '内容块');
    assert.strictEqual(block.type, 'entity'); // 值对象 → 实体（relation 边标）
    const asset = rich.domainDetails['素材品牌'].objects.find((o) => o.name === 'Asset');
    assert.strictEqual(asset.type, 'aggregate'); // 对象清单未列、映射对补齐的聚合根
    assert.strictEqual(asset.table, 'dm_asset');
    assert.ok(rich.domains['未归组聚合']); // 渠道偏好（归属域不在清单）不丢视图

    // 生成器落盘：老契约约定位置 profiles/<name>/doc-center.json，文件头注明自动生成
    const richFile = path.join(richDir, 'profiles', 'demo', 'doc-center.json');
    assert.ok(fs.existsSync(richFile), 'doc-center.json 应写入项目仓');
    const saved = JSON.parse(fs.readFileSync(richFile, 'utf8'));
    assert.ok(saved._generated.note.includes('自动生成'));
    assert.ok(saved['module-docs'].domains['创作迭代']);
    assert.strictEqual((await api(base, 'GET', '/dc/api/domains')).data.domains['创作迭代'].fishbone.spine[0].code, 'mod-deck'); // 再次请求走已落盘文件

    await unreg(richId);

    // ── 4) 已有文件原样使用（项目数据优先，不覆盖不重生成）──
    const manualDir = mkRepo();
    const manualJson = JSON.stringify({
      'names-map': { custom: '自定义词条' },
      'module-docs': { domains: { 手写域: { name: '手写域', fishbone: { spine: [{ code: 'M1', name: '手写模块' }] } } }, domainDetails: {} },
    }, null, 2);
    write(path.join(manualDir, 'profiles/demo/doc-center.json'), manualJson);
    const manualId = await reg(manualDir);
    const manual = (await api(base, 'GET', '/dc/api/domains')).data;
    assert.ok(manual.domains['手写域']);
    assert.strictEqual(manual.domains['手写域'].fishbone.spine[0].code, 'M1');
    assert.strictEqual(fs.readFileSync(path.join(manualDir, 'profiles/demo/doc-center.json'), 'utf8'), manualJson, '已有文件须逐字保留');
    await unreg(manualId);

    // ── 5) business-arch 兜底形态：depth1=域卡 + INDEX 模块 spine + depth2 子功能 upperRibs ──
    const fbDir = mkRepo();
    write(path.join(fbDir, 'profiles/demo/workspace/00-architecture/business-arch.md'), BUSINESS_ARCH_MD);
    write(path.join(fbDir, 'profiles/demo/workspace/INDEX.md'), INDEX_FB_MD);
    const fbId = await reg(fbDir);
    const fb = (await api(base, 'GET', '/dc/api/domains')).data;
    assert.ok(fb.domains['创作准备']);
    assert.deepStrictEqual(fb.domains['创作准备'].fishbone.spine.map((s) => s.code), ['mod-prep']);
    assert.strictEqual(fb.domains['创作准备'].fishbone.upperRibs[0].name, '创作物管理'); // depth2 子功能卡
    assert.ok(fb.domains['素材管理']); // 无 INDEX 模块的域 → 域单卡
    assert.deepStrictEqual(fb.domains['素材管理'].fishbone.spine, [{ code: 'S2', name: '素材管理', desc: '' }]);
    assert.strictEqual(Object.keys(fb.domainDetails).length, 0); // 兜底无对象数据 → domainDetails 空（老页只渲染鱼骨）
    const fbFile = path.join(fbDir, 'profiles', 'demo', 'doc-center.json');
    assert.ok(fs.existsSync(fbFile), '兜底合成也应落盘');
    await unreg(fbId);

    // ── 6) 写入失败 → 内存兜底（doc-center.json 位置被目录占用：读抛、写 rename 失败，响应仍为合成数据）──
    const brokenDir = mkRepo();
    write(path.join(brokenDir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), DOMAIN_MODEL_MD);
    fs.mkdirSync(path.join(brokenDir, 'profiles/demo/doc-center.json')); // 同名目录：读写皆失败
    const brokenId = await reg(brokenDir);
    const broken = await api(base, 'GET', '/dc/api/domains');
    assert.strictEqual(broken.status, 200);
    assert.ok(broken.data.domains['创作迭代'], '写入失败时应内存兜底返回合成数据');
    assert.ok(fs.statSync(path.join(brokenDir, 'profiles/demo/doc-center.json')).isDirectory(), '目录未被覆盖为文件');
    await unreg(brokenId);

    // ── 7) 未激活项目树：扫仓根 profiles/ 全树 + 根白名单文档 ──
    const idleDir = mkRepo({ active: null, stacks: [] });
    const idleId = await reg(idleDir);
    const idleRoots = (await api(base, 'GET', '/dc/api/roots')).data;
    assert.strictEqual(idleRoots.active, null); // 唯一注册项目未激活 → 全局 active 空
    assert.strictEqual(idleRoots.roots.find((r) => r.id === 'project:' + idleId).active, false);
    const idleTree = (await api(base, 'GET', '/dc/api/tree?root=project:' + idleId)).data;
    const idlePaths = flatten(idleTree).map((n) => n.path);
    assert.ok(idlePaths.includes('profiles/demo/CLAUDE.md')); // profiles 全树
    assert.ok(idlePaths.includes('CLAUDE.md'));               // 仓根白名单文档
    await unreg(idleId);

    // ── 7b) 裸仓合成：无设计文档 + 项目 INDEX 无模块 → 按项目名（目录名 / 注册表 note）单域卡，不落盘；/design 产出后自动升级 ──
    const bareDir = mkRepo();
    write(path.join(bareDir, 'profiles/demo/workspace/INDEX.md'), '---\nmodules: []\n---\n'); // 新建项目：INDEX 尚无模块
    const bareId = await reg(bareDir);
    const bare = (await api(base, 'GET', '/dc/api/domains')).data;
    const bareName = path.basename(bareDir); // 无 note → root 目录名
    assert.deepStrictEqual(Object.keys(bare.domains), [bareName]);
    assert.strictEqual(bare.domains[bareName].name, bareName);
    assert.strictEqual(bare.domains[bareName].fishbone.spine.length, 1);
    assert.strictEqual(bare.domains[bareName].fishbone.spine[0].name, bareName);
    assert.deepStrictEqual(bare.domainDetails, {});
    const bareFile = path.join(bareDir, 'profiles', 'demo', 'doc-center.json');
    assert.ok(!fs.existsSync(bareFile), '裸仓合成不落盘');
    // 注册表 note 优先作项目名
    await api(base, 'PATCH', `/api/projects/${bareId}`, { note: '裸仓演示' });
    assert.deepStrictEqual(Object.keys((await api(base, 'GET', '/dc/api/domains')).data.domains), ['裸仓演示']);
    // /design 产出设计文档后 → 完整数据（并按既有语义落盘）
    write(path.join(bareDir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), DOMAIN_MODEL_MD);
    const upgraded = (await api(base, 'GET', '/dc/api/domains')).data;
    assert.ok(upgraded.domains['创作迭代'], '设计文档出现后升级为完整数据');
    assert.ok(!upgraded.domains['裸仓演示']);
    assert.ok(fs.existsSync(bareFile), '完整数据按既有语义落盘');
    await unreg(bareId);

    // INDEX 已有模块（mkRepo 默认 mod-a）但无设计文档 → 不走裸仓合成（保持空契约）
    const modOnlyDir = mkRepo();
    const modOnlyId = await reg(modOnlyDir);
    assert.deepStrictEqual((await api(base, 'GET', '/dc/api/domains')).data, { domains: {}, domainDetails: {} });
    await unreg(modOnlyId);

    // ── 8) 无激活项目 → 空契约（老语义：无 ACTIVE_PROFILE → defaults 空域数据）──
    assert.deepStrictEqual((await api(base, 'GET', '/dc/api/domains')).data, { domains: {}, domainDetails: {} });
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});
