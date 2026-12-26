'use strict';
// 领域视图快照（engine-gui-domains 02 契约）：三态 e2e（rich / fallback / none）+ 单源失败不阻断

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home-dom-'));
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
| 素材品牌 | 支撑域 | Asset、BrandKit | 素材与规范管理 | 创作迭代 |

**存储映射（v1）**：领域对象 → MongoDB collection，前缀 dm_。

## 2. 创作迭代域（核心）领域对象清单

| 领域对象 | 建模判定 | 与上级关系 | 归属 | 关键字段 | 使用枚举 | 备注 |
|---|---|---|---|---|---|---|
| Deck | 聚合根 | — | | 名称、类型、主题、状态 | deckStatus、deckType | 状态机见 §4 |
| DeckVersion | 聚合根（独立聚合） | 隶属 Deck（deckId 外联） | 创作迭代域 | 版本号、内容快照 | versionSource | 不可变 |
| 内容块 | 值对象 | DeckVersion.content JSON | 创作迭代域 | 页面树、块类型 | — | 随版本快照 |
| 渠道偏好 | 聚合根（薄建模） | 与用户 1:1 | 渠道偏好域 | 默认渠道 | — | 用户级配置 |
| ChannelModel | 关联领域对象 | — | AI 网关域 | 渠道编码 | — | 不入聚合根面板 |
`;

const DATA_MODEL_MD = `# Demo 数据与事务设计

## 1. 聚合与持久映射

Deck→dm_deck/dm_version；Asset→dm_asset。统计只读事实，不独立记账。

## 2. 数据字典与设计DDL

### 2.1 dm_account

\`\`\`sql
CREATE TABLE dm_account (
  id UUID PRIMARY KEY,
  login_name TEXT NOT NULL
);
\`\`\`

### 2.2 dm_event

\`\`\`sql
CREATE TABLE IF NOT EXISTS dm_event (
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

const FUNCTION_LIST_MD = `# Demo 功能清单

### 3.1 创作物

#### 3.1.1 创建创作物

### 3.2 素材
`;

test('领域快照 e2e：rich（domain-model+data-model）/fallback/none 三态', async () => {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  try {
    // rich 仓：DDD 双源
    const richDir = mkRepo();
    write(path.join(richDir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), DOMAIN_MODEL_MD);
    write(path.join(richDir, 'profiles/demo/workspace/02-detailed/api/data-model-demo.md'), DATA_MODEL_MD);
    // fallback 仓：仅业务架构/功能清单
    const fbDir = mkRepo();
    write(path.join(fbDir, 'profiles/demo/workspace/00-architecture/business-arch.md'), BUSINESS_ARCH_MD);
    write(path.join(fbDir, 'profiles/demo/workspace/00-architecture/function-list.md'), FUNCTION_LIST_MD);

    const ids = {};
    for (const [k, dir] of Object.entries({ rich: richDir, fb: fbDir, bare: mkRepo() })) {
      const r = await api(base, 'POST', '/api/projects', { root: dir });
      ids[k] = r.data.project.id;
    }

    // rich：域表 + 聚合根 + DDL + 板 + 源路径
    const rich = (await api(base, 'GET', `/api/projects/${ids.rich}/domains`)).data.result;
    assert.strictEqual(rich.level, 'rich');
    assert.strictEqual(rich.domains.length, 2);
    assert.strictEqual(rich.domains[0].context, '创作迭代');
    assert.strictEqual(rich.domains[0].aggregates, 'Deck、DeckVersion');
    const aggNames = rich.aggregates.map((a) => a.name);
    assert.ok(aggNames.includes('Deck') && aggNames.includes('DeckVersion') && aggNames.includes('渠道偏好'));
    assert.ok(!aggNames.includes('ChannelModel')); // 关联对象不入聚合根面板
    assert.ok(!aggNames.includes('内容块')); // 值对象入 objects 全量、不入聚合根面板
    // 关系列（与上级关系——依赖与基数语义）+ 节标题兜底归属
    assert.strictEqual(rich.aggregates.find((a) => a.name === 'DeckVersion').relation, '隶属 Deck（deckId 外联）');
    assert.strictEqual(rich.objects.length, 5); // 全量对象清单（含值对象与关联领域对象）
    assert.ok(rich.objects.every((o) => o.domain.includes('创作迭代域') || o.domain.includes('渠道偏好域') || o.domain.includes('AI 网关域')));
    assert.strictEqual(rich.storage.kind, 'ddl');
    assert.deepStrictEqual(rich.storage.tables.map((t) => t.name), ['dm_account', 'dm_event']);
    assert.ok(rich.storage.tables[0].ddl.includes('CREATE TABLE dm_account'));
    assert.ok(rich.storage.mappingText.includes('MongoDB'));
    // 领域地图：regions 分组 + 映射对挂表（Deck→dm_deck/dm_version）+ 域内对象过滤
    assert.strictEqual(rich.regions.length, 3); // 两域 + 未归组（渠道偏好域不在域清单行）
    assert.strictEqual(rich.regions[0].context, '创作迭代');
    assert.strictEqual(rich.regions[0].layer, '核心域');
    assert.deepStrictEqual(rich.regions[0].aggregates.map((a) => a.name), ['Deck', 'DeckVersion']);
    assert.deepStrictEqual(rich.regions[0].aggregates[0].tables, ['dm_deck', 'dm_version']);
    assert.deepStrictEqual(rich.regions[0].objects.map((o) => o.name), ['Deck', 'DeckVersion', '内容块']);
    assert.strictEqual(rich.regions[0].objects[1].relation, '隶属 Deck（deckId 外联）');
    assert.deepStrictEqual(rich.regions[1].aggregates.map((a) => a.name), ['Asset']);
    assert.strictEqual(rich.regions[2].context, '未归组聚合');
    assert.deepStrictEqual(rich.regions[2].aggregates.map((a) => a.name), ['渠道偏好']); // 同名 objects 不重复入尾区
    assert.ok(rich.boards.some((b) => b.modules.some((m) => m.name === 'mod-a')));
    assert.ok(rich.sources.domainModel.endsWith('prd/domain-model.md'));
    assert.ok(rich.sources.dataModel.endsWith('api/data-model-demo.md'));
    assert.ok(rich.sources.businessArch === undefined); // 未写 → 不在 sources

    // fallback：领域树（秩压缩 ###/#####/###### → 1/2/3）+ 功能清单树，无聚合根/库表
    const fb = (await api(base, 'GET', `/api/projects/${ids.fb}/domains`)).data.result;
    assert.strictEqual(fb.level, 'fallback');
    assert.ok(fb.archTree.some((n) => n.depth === 1 && n.title === '创作准备'));
    assert.ok(fb.archTree.some((n) => n.depth === 2 && n.title === '创作物管理'));
    assert.ok(fb.archTree.some((n) => n.depth === 3 && n.title === '创作物创建'));
    assert.ok(!fb.archTree.some((n) => n.title.includes('文档概述'))); // 业务架构部分外不入树
    assert.ok(fb.funcTree.length >= 3);
    assert.strictEqual(fb.aggregates, null);
    assert.strictEqual(fb.storage.kind, 'none');
    assert.ok(fb.sources.businessArch.endsWith('business-arch.md'));

    // bare：无设计文档 → none（板仍返回）
    const bare = (await api(base, 'GET', `/api/projects/${ids.bare}/domains`)).data.result;
    assert.strictEqual(bare.level, 'none');
    assert.ok(Array.isArray(bare.boards));
    assert.strictEqual(bare.domains, null);

    // 单源失败不阻断：domain-model 存在但内容无表 → 恒 200，domains null
    const junkDir = mkRepo();
    write(path.join(junkDir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), '# 空洞文档\n\n无表格。\n');
    const junkId = (await api(base, 'POST', '/api/projects', { root: junkDir })).data.project.id;
    const junk = await api(base, 'GET', `/api/projects/${junkId}/domains`);
    assert.strictEqual(junk.status, 200);
    assert.strictEqual(junk.data.result.domains, null);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});

test('领域快照：domain-model 里 ~~划除~~ / 退役 / 移除 的域与对象不进快照（领域视图不出旧域卡）', () => {
  const core = require('../../cli/lib/core');
  const domains = require('../lib/domains');
  domains.bindCore(core);
  const dir = mkRepo();
  write(path.join(dir, 'profiles/demo/workspace/02-detailed/prd/domain-model.md'), `# Demo 领域模型（DDD）

## 1. 业务域清单与分层

| 上下文 | 领域分层 | 聚合根 | 核心职责 | 关联上下文 |
|---|---|---|---|---|
| 账号域 | 通用域（平台） | 账号 Account | 注册登录 | 全部域 |
| ~~渠道偏好域~~（退役 v1.3） | 基础数据域 | ~~渠道偏好 ChannelPreference~~ | ~~渠道偏好~~ | — |
| ~~AI 网关域~~（退役 v1.3） | 通用域（平台） | ~~生成任务 GenerationTask~~ | ~~网关~~ | — |

## 2. 账号域领域对象清单

| 对象 | 分类 | 所属域 | 核心业务字段 | 备注 |
|---|---|---|---|---|
| 账号 Account | 聚合根 | 账号域 | 登录名 | — |
| ~~渠道偏好 ChannelPreference~~（移除 v1.3） | 聚合根（薄） | 渠道偏好域 | 默认渠道 | 表删除 |
| 生成任务 GenerationTask（网关视角）（退役 v1.3） | 聚合根 | AI 网关域 | 状态 | 网关移除 |
| 用量记录 UsageRecord（历史只读 v1.3） | 实体 | AI 网关域 | token 用量 | 历史只读 |
| **个人 API token ApiToken（新增 v1.3）** | 聚合根 | 账号域 | token 哈希 | 新增 |
`);
  const snap = domains.snapshot(dir);
  assert.ok(Array.isArray(snap.domains));
  assert.deepStrictEqual(snap.domains.map((d) => d.context), ['账号域']);
  assert.ok(!snap.domains.some((d) => /~~|退役|移除/.test(d.context)));
  assert.ok(snap.aggregates.some((a) => a.name === '账号 Account'));
  assert.ok(!snap.aggregates.some((a) => /~~|退役|移除/.test(a.name) || /渠道偏好|AI 网关/.test(a.domain)));
  assert.ok(!snap.objects.some((o) => /~~|退役|移除/.test(o.name) || /渠道偏好|AI 网关/.test(o.domain)));
  assert.ok(!snap.regions.some((r) => /~~|退役|移除/.test(r.context)));
});
