'use strict';
// doccenter 命令 e2e：再生成 profiles/<激活>/doc-center.json（GUI 领域视图数据源）——
// 写入/重写（_generated）、手工编辑保护（无标记跳过，--force 覆盖）、激活约束与退出码。
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const bin = require('../bin/engine-cli.js');
const { mkRepo, write } = require('./helper');

function runCli(argv) {
  const collected = { out: [], err: [] };
  const code = bin.main(argv, {
    out: (s) => collected.out.push(s),
    err: (s) => collected.err.push(s),
  });
  return { code, stdout: collected.out.join('\n'), stderr: collected.err.join('\n') };
}

const domainModel = (domains) => `# Demo 领域模型（DDD）

## 1. 业务域清单与分层

| 上下文 | 领域分层 | 聚合根 | 核心职责 | 关联上下文 |
|---|---|---|---|---|
${domains.map((d) => `| ${d} | 核心域 | ${d}Agg | ${d}管理 | |`).join('\n')}

## 2. 领域对象清单

| 领域对象 | 建模判定 | 与上级关系 | 归属 | 关键字段 | 使用枚举 | 备注 |
|---|---|---|---|---|---|---|
| ${domains[0]}Agg | 聚合根 | — | ${domains[0]}域 | 名称、状态 | — | |
`;

test('doccenter：再生成 → 设计变更后重写 → 手工编辑保护与 --force → 名称/激活约束', () => {
  const dir = mkRepo();
  write(path.join(dir, 'profiles/demo/domain-model.md'), domainModel(['订单']));
  const dcPath = path.join(dir, 'profiles/demo/doc-center.json');

  // 1) 无文件 → 生成（exit 0 / PASS）
  let r = runCli(['doccenter', '--root', dir, '--json']);
  assert.strictEqual(r.code, 0, r.stderr);
  let report = JSON.parse(r.stdout);
  assert.strictEqual(report.status, 'written');
  assert.ok(report.domains >= 1);
  let file = JSON.parse(fs.readFileSync(dcPath, 'utf8'));
  assert.ok(file._generated, '应带 _generated 标记');
  assert.ok(file['module-docs'].domains['订单']);

  // 2) 设计变更（新增域）→ 机器生成文件被重写，域更新
  write(path.join(dir, 'profiles/demo/domain-model.md'), domainModel(['订单', '结算']));
  r = runCli(['doccenter', '--root', dir, '--json']);
  assert.strictEqual(r.code, 0, r.stderr);
  file = JSON.parse(fs.readFileSync(dcPath, 'utf8'));
  assert.ok(file['module-docs'].domains['结算'], '重写后应含新域');

  // 3) 手工编辑（去掉 _generated）→ 默认跳过（exit 1 / WARN），文件不动；--force 覆盖
  delete file._generated;
  fs.writeFileSync(dcPath, JSON.stringify(file, null, 2) + '\n');
  const before = fs.readFileSync(dcPath, 'utf8');
  r = runCli(['doccenter', '--root', dir, '--json']);
  assert.strictEqual(r.code, 1);
  assert.strictEqual(JSON.parse(r.stdout).status, 'hand-edited');
  assert.strictEqual(fs.readFileSync(dcPath, 'utf8'), before, '手工编辑文件默认不得改写');
  r = runCli(['doccenter', '--root', dir, '--force', '--json']);
  assert.strictEqual(r.code, 0, r.stderr);
  file = JSON.parse(fs.readFileSync(dcPath, 'utf8'));
  assert.ok(file._generated, '--force 后恢复机器生成形态');

  // 4) 名称 ≠ 激活 → 用法错误（exit 3）
  r = runCli(['doccenter', 'stack-a', '--root', dir, '--json']);
  assert.strictEqual(r.code, 3);
});

test('doccenter：无激活 profile → 用法错误（exit 3）', () => {
  const dir = mkRepo({ active: null });
  write(path.join(dir, 'profiles/demo/domain-model.md'), domainModel(['订单']));
  const r = runCli(['doccenter', '--root', dir, '--json']);
  assert.strictEqual(r.code, 3);
  assert.match(r.stderr, /无激活 profile/);
});
