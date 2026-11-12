'use strict';
// 功能视图端点 e2e（GET /api/projects/:id/funcview——老契约管线按项目取数）：
// DDD（rich passthrough layer/related + spine + domainDetails）/ fallback（生成器补「业务域」单层）/
// rich 无域清单（unigate 型聚合单域）/ 浅档裸仓（sources 非空不再误拦兜底卡）/ 未激活空契约 /
// 已有 doc-center.json 逐字优先 / 与 /dc/api/domains 全局单激活语义隔离。

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-fv-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

const { createServer } = require('../server.js');
const { mkRepo, write } = require('../../cli/test/helper.js');

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  let data = null;
  try { data = await res.json(); } catch { /* 非 JSON */ }
  return { status: res.status, data };
};

const DOMAIN_MODEL_MD = `# Demo 领域模型（DDD）

## 1. 业务域清单与分层

| 上下文 | 领域分层 | 聚合根 | 核心职责 | 关联上下文 |
|---|---|---|---|---|
| 创作迭代 | 核心域 | Deck、DeckVersion | 创作与版本谱系 | 导出 |
| 素材品牌 | 支撑域 | Asset、BrandKit | 素材与规范管理 | 创作迭代（被引用） |

**存储映射（v1）**：领域对象 → MongoDB collection，前缀 dm_。

## 2. 创作迭代域（核心）领域对象清单

| 领域对象 | 建模判定 | 与上级关系 | 归属 | 关键字段 | 使用枚举 | 备注 |
|---|---|---|---|---|---|---|
| Deck | 聚合根 | — | | 名称、类型、主题、状态 | deckStatus、deckType | 状态机见 §4 |
| DeckVersion | 聚合根（独立聚合） | 隶属 Deck（deckId 外联） | 创作迭代域 | 版本号、内容快照 | versionSource | 不可变 |
| DeckBlock | 子实体 | 隶属 Deck | 创作迭代域 | 块类型 | — | 聚合内子实体 |
| 内容块 | 值对象 | DeckVersion.content JSON | 创作迭代域 | 页面树、块类型 | — | 随版本快照 |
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

const BUSINESS_ARCH_MD = `# Demo 业务架构

## 第一部分：文档概述

### 1.1 背景

## 第二部分：业务架构

### 2.1 创作准备

##### 2.1.1 创作物管理

###### 2.1.1.1 创作物创建

### 2.2 素材管理
`;

const INDEX_FB_MD = `---
modules:
  - name: mod-prep
    domain: 创作准备
    stages:
      backend: { status: todo }
---
`;

// 只有 #/## 浅标题（headingTree 只收 level>=3 → archTree 空 → level none）但 sources 非空的形态
const SHALLOW_ARCH_MD = `# Demo 业务架构

## 第一部分：文档概述

正文无深层标题。
`;

const AGG_ONLY_DATA_MD = `# Demo 数据与事务设计

## 1. 聚合与持久映射

User→ug_user；Role→ug_role；Perm→ug_perm。

## 2. 数据字典与设计DDL

\`\`\`sql
CREATE TABLE ug_user (
  id UUID PRIMARY KEY
);
\`\`\`

\`\`\`sql
CREATE TABLE ug_audit (
  id UUID PRIMARY KEY
);
\`\`\`
`;

test('功能视图 funcview e2e：老契约按项目取数 + 生成器层标 + 与 /dc/api/domains 语义隔离', async () => {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  const reg = (root, note) => api(base, 'POST', '/api/projects', { root, note }).then((r) => r.data.project.id);
  try {
    // ── 1) DDD（rich）：layer/related passthrough + INDEX 模块 spine + domainDetails 三色对象 ──
    const richDir = mkRepo();
    write(path.join(richDir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), DOMAIN_MODEL_MD);
    write(path.join(richDir, 'profiles/demo/workspace/02-detailed/api/data-model-demo.md'), DATA_MODEL_MD);
    write(path.join(richDir, 'profiles/demo/workspace/INDEX.md'), INDEX_RICH_MD);
    const richId = await reg(richDir, 'DDD 演示');

    const rich = (await api(base, 'GET', `/api/projects/${richId}/funcview`)).data.result;
    assert.strictEqual(rich.domains['创作迭代'].layer, '核心域'); // 域清单分层 passthrough（deck-loop 型 L1 层框数据面）
    assert.strictEqual(rich.domains['素材品牌'].layer, '支撑域');
    assert.strictEqual(rich.domains['创作迭代'].related, '导出'); // 关联列 passthrough（域间依赖边来源，不硬造）
    assert.strictEqual(rich.domains['素材品牌'].related, '创作迭代（被引用）');
    assert.deepStrictEqual(rich.domains['创作迭代'].fishbone.spine.map((s) => s.code), ['mod-deck']); // INDEX 模块为主线
    const det = rich.domainDetails['创作迭代'];
    assert.strictEqual(det.aggregateRoot, 'Deck');
    assert.strictEqual(det.tablePrefix, 'dm_');
    const byName = Object.fromEntries(det.objects.map((o) => [o.name, o]));
    assert.strictEqual(byName.Deck.type, 'aggregate');
    assert.strictEqual(byName.Deck.relation, ''); // 首个聚合根不自我连线
    assert.strictEqual(byName.DeckVersion.type, 'aggregate'); // 独立聚合保留关系（老页连实体边）
    assert.strictEqual(byName.DeckVersion.relation, '隶属 Deck（deckId 外联）');
    assert.strictEqual(byName.DeckBlock.type, 'child'); // 「隶属」→ 子实体 + parent=宿主（1:N 紫边）
    assert.strictEqual(byName.DeckBlock.parent, 'Deck');
    assert.strictEqual(byName['内容块'].type, 'entity'); // 值对象 → 实体（relation 边标）
    // 层标随落盘文件持久（生成器层标断言）：profiles/<active>/doc-center.json 的 module-docs
    const saved = JSON.parse(fs.readFileSync(path.join(richDir, 'profiles', 'demo', 'doc-center.json'), 'utf8'));
    assert.strictEqual(saved['module-docs'].domains['创作迭代'].layer, '核心域');
    assert.strictEqual(saved['module-docs'].domains['素材品牌'].related, '创作迭代（被引用）');

    // ── 2) fallback：生成器补「业务域」单层（层框形态仍在）、related 恒空（隐藏跨域边不硬造）──
    const fbDir = mkRepo();
    write(path.join(fbDir, 'profiles/demo/workspace/00-architecture/business-arch.md'), BUSINESS_ARCH_MD);
    write(path.join(fbDir, 'profiles/demo/workspace/INDEX.md'), INDEX_FB_MD);
    const fbId = await reg(fbDir, 'fallback 演示');

    const fb = (await api(base, 'GET', `/api/projects/${fbId}/funcview`)).data.result;
    assert.ok(fb.domains['创作准备'] && fb.domains['素材管理']);
    assert.deepStrictEqual(new Set(Object.values(fb.domains).map((d) => d.layer)), new Set(['业务域'])); // 全部单层「业务域」
    assert.ok(Object.values(fb.domains).every((d) => d.related === '')); // 无域间关系来源 → 不造边
    assert.deepStrictEqual(fb.domains['创作准备'].fishbone.spine.map((s) => s.code), ['mod-prep']);
    assert.strictEqual(fb.domains['创作准备'].fishbone.upperRibs[0].name, '创作物管理'); // depth2 子功能卡（col 对齐脊柱列）
    assert.strictEqual(fb.domains['创作准备'].fishbone.upperRibs[0].col, 0);
    assert.deepStrictEqual(fb.domainDetails, {}); // 兜底无对象数据（L2 只渲染鱼骨）
    // 与 /dc/api/domains 的全局单激活语义隔离：老端点恒回第一个激活项目（rich），funcview 按项目各回各的
    const global = (await api(base, 'GET', '/dc/api/domains')).data;
    assert.ok(global.domains['创作迭代']);
    assert.ok(!global.domains['创作准备']);
    assert.ok(fb.domains['创作准备'] && !fb.domains['创作迭代']);

    // ── 3) rich 无域清单（仅 data-model，unigate 型）：archTree 兜底域 +「聚合与库表」单域，不再空载荷白板 ──
    const aggDir = mkRepo();
    write(path.join(aggDir, 'profiles/demo/workspace/02-detailed/api/data-model-demo.md'), AGG_ONLY_DATA_MD);
    write(path.join(aggDir, 'profiles/demo/workspace/00-architecture/business-arch.md'), BUSINESS_ARCH_MD);
    const aggId = await reg(aggDir, '聚合演示');

    const agg = (await api(base, 'GET', `/api/projects/${aggId}/funcview`)).data.result;
    assert.deepStrictEqual(Object.keys(agg.domains), ['创作准备', '素材管理', '聚合与库表']);
    assert.deepStrictEqual(agg.domains['聚合与库表'].fishbone.spine.map((s) => s.code), ['ug_user', 'ug_role', 'ug_perm']); // 聚合根卡（首映射表名）
    assert.deepStrictEqual(agg.domains['聚合与库表'].fishbone.spine.map((s) => s.name), ['User', 'Role', 'Perm']);
    const aggDet = agg.domainDetails['聚合与库表'];
    assert.strictEqual(aggDet.aggregateRoot, 'User');
    assert.strictEqual(aggDet.tableCount, 4); // 映射 ug_user/ug_role/ug_perm ∪ DDL ug_audit
    assert.ok(aggDet.objects.every((o) => o.type === 'aggregate'));
    assert.strictEqual(aggDet.objects.find((o) => o.name === 'Role').table, 'ug_role');
    assert.strictEqual(agg.domains['聚合与库表'].layer, '业务域');

    // ── 4) 浅档裸仓（business-arch 只有 #/## → level none 但 sources 非空）：兜底单域卡不再被误拦 ──
    const bareDir = mkRepo();
    write(path.join(bareDir, 'profiles/demo/workspace/00-architecture/business-arch.md'), SHALLOW_ARCH_MD);
    write(path.join(bareDir, 'profiles/demo/workspace/INDEX.md'), '---\nmodules: []\n---\n');
    const bareId = await reg(bareDir, '浅档演示');

    const bare = (await api(base, 'GET', `/api/projects/${bareId}/funcview`)).data.result;
    assert.deepStrictEqual(Object.keys(bare.domains), ['浅档演示']); // 注册表 note 优先作项目名
    assert.strictEqual(bare.domains['浅档演示'].layer, '业务域');
    assert.strictEqual(bare.domains['浅档演示'].fishbone.spine[0].code, 'P1'); // 「尚无设计文档」引导卡
    assert.ok(bare.domains['浅档演示'].fishbone.spine[0].desc.includes('/design'));
    assert.ok(!fs.existsSync(path.join(bareDir, 'profiles', 'demo', 'doc-center.json')), '裸仓合成不落盘');

    // ── 5) 未激活项目 → 空契约（前端渲染空态引导）──
    const idleId = await reg(mkRepo({ active: null, stacks: [] }), '未激活演示');
    assert.deepStrictEqual((await api(base, 'GET', `/api/projects/${idleId}/funcview`)).data.result, { domains: {}, domainDetails: {} });

    // ── 6) 已有 doc-center.json 逐字优先（手工数据优先，不覆盖不重生成；无 layer 由前端归单层「业务域」）──
    const manualDir = mkRepo();
    const manualJson = JSON.stringify({
      'module-docs': { domains: { 手写域: { name: '手写域', fishbone: { spine: [{ code: 'M1', name: '手写模块', desc: '' }] } } }, domainDetails: {} },
    }, null, 2);
    write(path.join(manualDir, 'profiles/demo/doc-center.json'), manualJson);
    const manualId = await reg(manualDir, '手工演示');
    const manual = (await api(base, 'GET', `/api/projects/${manualId}/funcview`)).data.result;
    assert.ok(manual.domains['手写域']);
    assert.strictEqual(manual.domains['手写域'].fishbone.spine[0].code, 'M1');
    assert.strictEqual(fs.readFileSync(path.join(manualDir, 'profiles', 'demo', 'doc-center.json'), 'utf8'), manualJson, '已有文件须逐字保留');

    // ── 6b) 旧生成器落盘产物（_generated.version<2）自动重合成升级；手编文件（无 _generated）逐字不动 ──
    const legacyJson = JSON.stringify({
      _generated: { version: 1, note: '旧产物' },
      'module-docs': { domains: { 旧域: { name: '旧域', layer: '', related: '', fishbone: { spine: [{ code: 'S1', name: '旧域' }], upperRibs: [], lowerRibs: [] } } }, domainDetails: {} },
    }, null, 2);
    const legacyDir = mkRepo();
    write(path.join(legacyDir, 'profiles/demo/doc-center.json'), legacyJson);
    write(path.join(legacyDir, 'profiles/demo/workspace/00-architecture/business-arch.md'), BUSINESS_ARCH_MD);
    const legacyId = await reg(legacyDir, '旧产物演示');
    const legacy = (await api(base, 'GET', `/api/projects/${legacyId}/funcview`)).data.result;
    assert.ok(!legacy.domains['旧域'], '旧版本产物不被逐字保留');
    assert.ok(Object.keys(legacy.domains).length >= 2, '按新契约重合成（含过滤后的域）');
    const onDisk = JSON.parse(fs.readFileSync(path.join(legacyDir, 'profiles/demo/doc-center.json'), 'utf8'));
    assert.strictEqual(onDisk._generated.version, 3, '落盘文件已升级到当前生成器版本');

    // ── 6c) 手编文件后 funcview 直读生效（用户痛点：项目会话改 doc-center.json 客户端不更新）──
    const edited = JSON.parse(manualJson);
    edited['module-docs'].domains['手写域'].fishbone.spine[0].name = '手编后的新模块名';
    const editedJson = JSON.stringify(edited, null, 2);
    write(path.join(manualDir, 'profiles/demo/doc-center.json'), editedJson);
    const reRead = (await api(base, 'GET', `/api/projects/${manualId}/funcview`)).data.result;
    assert.strictEqual(reRead.domains['手写域'].fishbone.spine[0].name, '手编后的新模块名', '手编内容须直读生效（无进程内缓存）');
    assert.strictEqual(fs.readFileSync(path.join(manualDir, 'profiles', 'demo', 'doc-center.json'), 'utf8'), editedJson, '手编文件不被服务端改写');

    // ── 6c) 手编损坏（非法 JSON）：不覆盖用户文件、返回空契约而非合成 ──
    write(path.join(manualDir, 'profiles/demo/doc-center.json'), '{ 损坏的 JSON');
    const broken = (await api(base, 'GET', `/api/projects/${manualId}/funcview`)).data.result;
    assert.deepStrictEqual(broken, { domains: {}, domainDetails: {} });
    assert.strictEqual(fs.readFileSync(path.join(manualDir, 'profiles', 'demo', 'doc-center.json'), 'utf8'), '{ 损坏的 JSON', '损坏的手编文件不被覆盖');

    // ── 7) 未知项目 → 404 ──
    assert.strictEqual((await api(base, 'GET', '/api/projects/deadbeef/funcview')).status, 404);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});
