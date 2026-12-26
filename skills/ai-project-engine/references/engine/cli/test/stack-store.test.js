'use strict';
// stack-store 单测（D-SM-7/D-SM-8.4/D-SM-17.2）：libraryRoot/installed.json/锁/路径安全/原子写/
// 崩溃恢复 10 例（含幂等与日志）/显式错误路径（step5 新装·更新、step6 清理、step1~4）。
require('./isolate-home');
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const store = require('../lib/stack-store');
const { home } = require('./isolate-home');

function writeFile(file, content) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, content);
}

function newLib() {
  return fs.mkdtempSync(path.join(os.tmpdir(), 'engine-store-lib-'));
}

const CONTENT_V1 = { 'profile.yaml': 'title: v1\n', 'rules/r.md': '# rule v1\n' };
const CONTENT_V2 = { 'profile.yaml': 'title: v2\n', 'rules/r.md': '# rule v2\n', 'skills/s/SKILL.md': '# s v2\n' };

function writeTree(dir, map) {
  for (const [rel, content] of Object.entries(map)) writeFile(path.join(dir, rel), content);
  return store.computeFiles(dir);
}

function entryFor(files, opts = {}) {
  return {
    source: opts.source || 'official',
    repo: opts.repo === undefined ? 'xyztony999/ai-project-engine-stacks' : opts.repo,
    version: opts.version || '1.0.0',
    installedAt: opts.installedAt || '2026-12-26T00:00:00.000Z',
    updatedAt: opts.updatedAt || '2026-12-26T00:00:00.000Z',
    files,
  };
}

function setInstalled(root, stacks) {
  store.writeInstalledRaw(root, { schemaVersion: 1, stacks });
}

function getInstalled(root) {
  return JSON.parse(fs.readFileSync(path.join(root, 'installed.json'), 'utf8'));
}

function stamp(i) {
  return `20261226T${String(i).padStart(9, '0')}Z`;
}

function mkBackup(root, name, map, i = 1) {
  const rel = `old-${name}-${stamp(i)}`;
  const dir = path.join(root, '.staging', rel);
  writeTree(dir, map);
  return rel;
}

function mkMarker(root, name, marker) {
  const file = path.join(root, '.staging', `new-${name}.json`);
  writeFile(file, JSON.stringify(marker, null, 2));
  return file;
}

function runRecover(root) {
  const lock = store.acquireLock(root);
  try {
    return store.recoverLibrary(root);
  } finally {
    lock.release();
  }
}

test('libraryRoot：APE_STACKS_DIR 绝对路径覆盖；非法值抛 E-STK-9；缺省落 ~/.ai-project-engine/stacks', () => {
  const prev = process.env.APE_STACKS_DIR;
  try {
    const abs = path.join(os.tmpdir(), 'ape-stacks-abs');
    process.env.APE_STACKS_DIR = abs;
    assert.strictEqual(store.libraryRoot(), path.resolve(abs));
    process.env.APE_STACKS_DIR = 'relative/stacks';
    assert.throws(() => store.libraryRoot(), (e) => e.code === 'E-STK-9' && e.message.includes('APE_STACKS_DIR'));
    process.env.APE_STACKS_DIR = '';
    assert.strictEqual(store.libraryRoot(), path.join(home, '.ai-project-engine', 'stacks'));
    delete process.env.APE_STACKS_DIR;
    assert.strictEqual(store.libraryRoot(), path.join(os.homedir(), '.ai-project-engine', 'stacks'));
  } finally {
    if (prev === undefined) delete process.env.APE_STACKS_DIR; else process.env.APE_STACKS_DIR = prev;
  }
});

test('installed.json：缺失降级 local；损坏读降级带 metaError / 写 E-STK-8；原子写无临时残留', () => {
  const root = newLib();
  writeTree(path.join(root, 'hand-stack'), CONTENT_V1);
  // 缺失 installed.json → 目录扫描 source local, metaError null，不自动创建文件
  const s1 = store.scanLibrary(root);
  assert.strictEqual(s1.metaError, null);
  assert.strictEqual(s1.entries.length, 1);
  assert.strictEqual(s1.entries[0].source, 'local');
  assert.strictEqual(s1.entries[0].meta, null);
  assert.ok(!fs.existsSync(store.installedPath(root)));

  // 原子写：schemaVersion 1 + 2 空格 + 尾换行 + 无 .tmp- 残留
  const files = store.computeFiles(path.join(root, 'hand-stack'));
  store.writeInstalledRaw(root, { schemaVersion: 1, stacks: { 'hand-stack': entryFor(files, { source: 'local', repo: null, version: '0.1.0' }) } });
  const raw = fs.readFileSync(store.installedPath(root), 'utf8');
  assert.ok(raw.endsWith('\n'));
  assert.strictEqual(JSON.parse(raw).schemaVersion, 1);
  assert.ok(!fs.readdirSync(root).some((n) => n.startsWith('installed.json.tmp-')));
  const s2 = store.scanLibrary(root);
  assert.strictEqual(s2.entries[0].source, 'local');
  assert.strictEqual(s2.entries[0].version, '0.1.0');

  // 损坏：读降级 local + metaError；写抛 E-STK-8
  writeFile(store.installedPath(root), '{ broken');
  const s3 = store.scanLibrary(root);
  assert.ok(s3.metaError);
  assert.strictEqual(s3.entries[0].source, 'local');
  assert.throws(() => store.readInstalledStrict(root), (e) => e.code === 'E-STK-8' && e.message.includes('installed.json'));
  assert.throws(() => store.withLibraryLock(() => 'never', { root }), (e) => e.code === 'E-STK-8');
  // 损坏元数据下的安全动作：T 缺失 + O 存在 → 还原 O→T，然后仍拒绝写（E-STK-8）
  const oldName = mkBackup(root, 'hand-stack', CONTENT_V1, 1);
  fs.rmSync(path.join(root, 'hand-stack'), { recursive: true, force: true });
  const lock = store.acquireLock(root);
  let err = null;
  try { store.recoverLibrary(root); } catch (e) { err = e; }
  lock.release();
  assert.ok(err && err.code === 'E-STK-8');
  assert.ok(fs.existsSync(path.join(root, 'hand-stack/profile.yaml')), '安全动作应还原目标目录');
  assert.ok(!fs.existsSync(path.join(root, '.staging', oldName)));
});

test('锁：占用 E-STK-9 busy；超过 10 分钟陈旧锁可破；withLibraryLock 异常也释放', () => {
  const root = newLib();
  const lock = store.acquireLock(root);
  assert.throws(() => store.acquireLock(root), (e) => e.code === 'E-STK-9' && e.message.includes('另一个栈库操作正在进行'));
  lock.release();
  assert.ok(!fs.existsSync(store.lockPath(root)));

  // 陈旧锁：ts 20 分钟前 → 允许破除
  const oldTs = new Date(Date.now() - 20 * 60 * 1000).toISOString();
  writeFile(store.lockPath(root), JSON.stringify({ pid: 999999, ts: oldTs }));
  const lock2 = store.acquireLock(root);
  assert.ok(fs.existsSync(store.lockPath(root)));
  lock2.release();

  // withLibraryLock 内抛错仍释放锁
  assert.throws(() => store.withLibraryLock(() => { throw new Error('x'); }, { root }), /x/);
  assert.ok(!fs.existsSync(store.lockPath(root)));
  // 异步回调也在完成后释放
  return store.withLibraryLock(async () => {
    assert.ok(fs.existsSync(store.lockPath(root)));
    return 'ok';
  }, { root }).then((v) => {
    assert.strictEqual(v, 'ok');
    assert.ok(!fs.existsSync(store.lockPath(root)));
  });
});

test('路径安全：isSafeStackRel / validateStackFiles 拒绝穿越、隐藏、扩展名、超限', () => {
  assert.ok(store.isSafeStackRel('profile.yaml'));
  assert.ok(store.isSafeStackRel('rules/r.md'));
  assert.ok(!store.isSafeStackRel('../evil.md'));
  assert.ok(!store.isSafeStackRel('rules/../../evil.md'));
  assert.ok(!store.isSafeStackRel('/abs.md'));
  assert.ok(!store.isSafeStackRel('rules/.hidden.md'));
  assert.ok(!store.isSafeStackRel('.gitkeep'));
  assert.ok(!store.isSafeStackRel('rules/a.txt'));
  assert.ok(!store.isSafeStackRel('rules/a.yml'));
  assert.ok(!store.isSafeStackRel('a/b/c/d/e/f/g/h/i.md'));
  const good = [{ path: 'profile.yaml', size: 10, sha256: crypto.createHash('sha256').update('x').digest('hex') }];
  assert.strictEqual(store.validateStackFiles(good), null);
  assert.ok(store.validateStackFiles([]));
  assert.ok(store.validateStackFiles([{ path: '../x.md', size: 1, sha256: 'a'.repeat(64) }]));
  assert.ok(store.validateStackFiles([{ path: 'a.md', size: store.MAX_FILE_BYTES + 1, sha256: 'a'.repeat(64) }]));
  assert.ok(store.validateStackFiles([{ path: 'a.md', size: 1, sha256: 'xyz' }]));
  assert.ok(store.validateStackFiles([good[0], good[0]]));
  const many = Array.from({ length: 201 }, (_, i) => ({ path: `f${i}.md`, size: 1, sha256: 'a'.repeat(64) }));
  assert.ok(store.validateStackFiles(many));
});

// ---------- 崩溃恢复 10 例（每例：预置 → 取锁+恢复 → 断言 → 二次恢复幂等） ----------

test('恢复① 无标记 + 目标缺失 + old-* → 备份还原回目标，旧条目不变；幂等', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, '.tmp', 'seed'), CONTENT_V1);
  fs.rmSync(path.join(root, '.tmp', 'seed'), { recursive: true, force: true });
  const oldName = mkBackup(root, 's1', CONTENT_V1, 1);
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { s1: entryV1 });
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'restore-old' && a.name === 's1'));
  assert.ok(store.dirMatchesFiles(path.join(root, 's1'), filesV1));
  assert.ok(!fs.existsSync(path.join(root, '.staging', oldName)));
  assert.deepStrictEqual(getInstalled(root).stacks.s1, entryV1);
  const rec2 = runRecover(root);
  assert.strictEqual(rec2.actions.length, 0);
  assert.ok(store.dirMatchesFiles(path.join(root, 's1'), filesV1));
});

test('恢复② 标记 + 目标缺失 + old-* → 还原旧目标并删标记，旧条目不变；二次恢复不再删目标', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, '.tmp', 'seed1'), CONTENT_V1);
  fs.rmSync(path.join(root, '.tmp', 'seed1'), { recursive: true, force: true });
  const filesV2 = (() => {
    const d = path.join(root, '.tmp', 'seed2');
    const f = writeTree(d, CONTENT_V2);
    fs.rmSync(d, { recursive: true, force: true });
    return f;
  })();
  const oldName = mkBackup(root, 's2', CONTENT_V1, 1);
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { s2: entryV1 });
  mkMarker(root, 's2', { schemaVersion: 1, name: 's2', hadOld: true, oldDir: oldName, new: entryFor(filesV2, { version: '2.0.0' }), oldVersion: '1.0.0', pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'restore-old'));
  assert.ok(rec.actions.some((a) => a.action === 'remove-marker'));
  assert.ok(store.dirMatchesFiles(path.join(root, 's2'), filesV1));
  assert.ok(!fs.existsSync(path.join(root, '.staging', 'new-s2.json')));
  assert.deepStrictEqual(getInstalled(root).stacks.s2, entryV1);
  const rec2 = runRecover(root);
  assert.strictEqual(rec2.actions.length, 0);
  assert.ok(fs.existsSync(path.join(root, 's2/profile.yaml')), '二次恢复不得删目标');
  assert.ok(store.dirMatchesFiles(path.join(root, 's2'), filesV1));
});

test('恢复③ 标记（hadOld:false）+ 目标缺失 + 无 old-* → 只删标记，目标仍缺、无条目', () => {
  const root = newLib();
  const filesV2 = (() => {
    const d = path.join(root, '.tmp', 'seed');
    const f = writeTree(d, CONTENT_V2);
    fs.rmSync(d, { recursive: true, force: true });
    return f;
  })();
  mkMarker(root, 's3', { schemaVersion: 1, name: 's3', hadOld: false, oldDir: null, new: entryFor(filesV2, { version: '2.0.0' }), oldVersion: null, pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  setInstalled(root, {});
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'remove-marker'));
  assert.ok(!fs.existsSync(path.join(root, 's3')));
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-s3.json')));
  assert.deepStrictEqual(getInstalled(root).stacks, {});
  assert.strictEqual(runRecover(root).actions.length, 0);
});

test('恢复④ 标记 + 目标匹配 new.files + 无 old-* + 无条目 → 补提交元数据并删标记', () => {
  const root = newLib();
  const filesV2 = writeTree(path.join(root, 's4'), CONTENT_V2);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  setInstalled(root, {});
  mkMarker(root, 's4', { schemaVersion: 1, name: 's4', hadOld: false, oldDir: null, new: entryV2, oldVersion: null, pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'commit-metadata'));
  assert.ok(rec.actions.some((a) => a.action === 'remove-marker'));
  assert.deepStrictEqual(getInstalled(root).stacks.s4, entryV2);
  assert.ok(store.dirMatchesFiles(path.join(root, 's4'), filesV2));
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-s4.json')));
  assert.strictEqual(runRecover(root).actions.length, 0);
});

test('恢复⑤ 标记 + 目标匹配 + 无 old-* + 已含新条目 → 保留目标、只删标记、元数据不变', () => {
  const root = newLib();
  const filesV2 = writeTree(path.join(root, 's5'), CONTENT_V2);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  setInstalled(root, { s5: entryV2 });
  mkMarker(root, 's5', { schemaVersion: 1, name: 's5', hadOld: false, oldDir: null, new: entryV2, oldVersion: null, pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'remove-marker'));
  assert.ok(!rec.actions.some((a) => a.action === 'commit-metadata'));
  assert.deepStrictEqual(getInstalled(root).stacks.s5, entryV2);
  assert.ok(store.dirMatchesFiles(path.join(root, 's5'), filesV2));
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-s5.json')));
  assert.strictEqual(runRecover(root).actions.length, 0);
});

test('恢复⑥ 标记 + 目标为旧内容 + 无 old-* + 旧条目 → 绝不删目标、只删标记、旧条目不变 + warning', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, 's6'), CONTENT_V1);
  const seed = path.join(root, '.tmp', 'seed');
  const filesV2 = writeTree(seed, CONTENT_V2);
  fs.rmSync(seed, { recursive: true, force: true });
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { s6: entryV1 });
  mkMarker(root, 's6', { schemaVersion: 1, name: 's6', hadOld: true, oldDir: null, new: entryFor(filesV2, { version: '2.0.0' }), oldVersion: '1.0.0', pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  const rec = runRecover(root);
  assert.ok(rec.warnings.length >= 1);
  assert.ok(rec.actions.some((a) => a.action === 'remove-marker'));
  assert.ok(store.dirMatchesFiles(path.join(root, 's6'), filesV1), '目标必须保留（旧内容）');
  assert.deepStrictEqual(getInstalled(root).stacks.s6, entryV1);
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-s6.json')));
  assert.strictEqual(runRecover(root).actions.length, 0);
  assert.ok(store.dirMatchesFiles(path.join(root, 's6'), filesV1));
});

test('恢复⑦ 标记 + 目标匹配新内容 + old-* + 旧条目（未提交）→ 回滚：删新目标、old 还原、删标记', () => {
  const root = newLib();
  const seed = path.join(root, '.tmp', 'seed1');
  const filesV1 = writeTree(seed, CONTENT_V1);
  fs.rmSync(seed, { recursive: true, force: true });
  const seed2 = path.join(root, '.tmp', 'seed2');
  const filesV2 = writeTree(seed2, CONTENT_V2);
  fs.rmSync(seed2, { recursive: true, force: true });
  const oldName = mkBackup(root, 's7', CONTENT_V1, 1);
  writeTree(path.join(root, 's7'), CONTENT_V2);
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { s7: entryV1 });
  mkMarker(root, 's7', { schemaVersion: 1, name: 's7', hadOld: true, oldDir: oldName, new: entryFor(filesV2, { version: '2.0.0' }), oldVersion: '1.0.0', pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'remove-new-target'));
  assert.ok(rec.actions.some((a) => a.action === 'restore-old'));
  assert.ok(store.dirMatchesFiles(path.join(root, 's7'), filesV1));
  assert.ok(!fs.existsSync(path.join(root, '.staging', oldName)));
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-s7.json')));
  assert.deepStrictEqual(getInstalled(root).stacks.s7, entryV1);
  assert.strictEqual(runRecover(root).actions.length, 0);
});

test('恢复⑧ 标记 + 目标匹配 + old-* + 新条目（已提交）→ 保留新目标，删 old-* 与标记', () => {
  const root = newLib();
  const seed = path.join(root, '.tmp', 'seed1');
  const filesV1 = writeTree(seed, CONTENT_V1);
  fs.rmSync(seed, { recursive: true, force: true });
  const filesV2 = writeTree(path.join(root, 's8'), CONTENT_V2);
  const oldName = mkBackup(root, 's8', CONTENT_V1, 1);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  setInstalled(root, { s8: entryV2 });
  mkMarker(root, 's8', { schemaVersion: 1, name: 's8', hadOld: true, oldDir: oldName, new: entryV2, oldVersion: '1.0.0', pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'remove-backup'));
  assert.ok(rec.actions.some((a) => a.action === 'remove-marker'));
  assert.ok(store.dirMatchesFiles(path.join(root, 's8'), filesV2));
  assert.ok(!fs.existsSync(path.join(root, '.staging', oldName)));
  assert.deepStrictEqual(getInstalled(root).stacks.s8, entryV2);
  assert.strictEqual(runRecover(root).actions.length, 0);
});

test('恢复⑨ 无标记 + 目标存在 + old-*（含无条目子例）：不删目标不换回；<1h 保留、>1h 清理', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, '.tmp', 'seed'), CONTENT_V1);
  fs.rmSync(path.join(root, '.tmp', 'seed'), { recursive: true, force: true });
  writeTree(path.join(root, 's9'), CONTENT_V1);
  const oldFresh = mkBackup(root, 's9', CONTENT_V1, 1);
  mkBackup(root, 's9', CONTENT_V1, 2);
  setInstalled(root, {}); // 无当前条目也不删 T、不把 O 换回
  const rec = runRecover(root);
  assert.ok(store.dirMatchesFiles(path.join(root, 's9'), filesV1));
  assert.ok(fs.existsSync(path.join(root, '.staging', oldFresh)), '<1h 备份保留');
  assert.strictEqual(rec.actions.length, 0);
  assert.deepStrictEqual(getInstalled(root).stacks, {});

  // 把备份改成 >1h → 下次恢复清理
  const oldDirPath = path.join(root, '.staging', oldFresh);
  const past = new Date(Date.now() - 2 * 3600 * 1000);
  fs.utimesSync(oldDirPath, past, past);
  const rec2 = runRecover(root);
  assert.ok(rec2.cleaned.includes(`.staging/${oldFresh}`));
  assert.ok(!fs.existsSync(oldDirPath));
  assert.ok(store.dirMatchesFiles(path.join(root, 's9'), filesV1));
  // 同名但不同 ts 的第二份备份仍 <1h 保留
  assert.ok(fs.readdirSync(path.join(root, '.staging')).some((n) => n.startsWith('old-s9-')));
});

test('恢复⑩ >1h 清理时序：先状态机恢复目标，再清 >1h 的 .tmp/.staging 残留，<1h 保留', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, '.tmp', 'seed'), CONTENT_V1);
  fs.rmSync(path.join(root, '.tmp', 'seed'), { recursive: true, force: true });
  // 需恢复：T 缺失 + old-*（哪怕目录本身 >1h 也必须先还原）
  const oldRestore = mkBackup(root, 'restore-me', CONTENT_V1, 1);
  const past = new Date(Date.now() - 2 * 3600 * 1000);
  fs.utimesSync(path.join(root, '.staging', oldRestore), past, past);
  // 陈旧残留：.tmp/dead、.staging/old-dead-*（目标存在）、new-foo.json.tmp-1
  const tmpDead = path.join(root, '.tmp', 'dead-1');
  writeTree(tmpDead, CONTENT_V1);
  fs.utimesSync(tmpDead, past, past);
  const tmpFresh = path.join(root, '.tmp', 'fresh-1');
  writeTree(tmpFresh, CONTENT_V1);
  writeTree(path.join(root, 'dead'), CONTENT_V1);
  const oldDead = mkBackup(root, 'dead', CONTENT_V1, 1);
  fs.utimesSync(path.join(root, '.staging', oldDead), past, past);
  const staleTmpMarker = path.join(root, '.staging', 'new-foo.json.tmp-1');
  writeFile(staleTmpMarker, '{}');
  fs.utimesSync(staleTmpMarker, past, past);
  // 新鲜残留保留：.staging/old-keep-*
  writeTree(path.join(root, 'keep'), CONTENT_V1);
  const oldKeep = mkBackup(root, 'keep', CONTENT_V1, 1);
  setInstalled(root, {});

  const rec = runRecover(root);
  assert.ok(rec.actions.some((a) => a.action === 'restore-old' && a.name === 'restore-me'));
  assert.ok(store.dirMatchesFiles(path.join(root, 'restore-me'), filesV1), '先完成状态机恢复');
  assert.ok(rec.cleaned.includes('.tmp/dead-1'));
  assert.ok(rec.cleaned.includes(`.staging/${oldDead}`));
  assert.ok(rec.cleaned.includes('.staging/new-foo.json.tmp-1'));
  assert.ok(!fs.existsSync(tmpDead));
  assert.ok(!fs.existsSync(path.join(root, '.staging', oldDead)));
  assert.ok(!fs.existsSync(staleTmpMarker));
  assert.ok(fs.existsSync(tmpFresh), '<1h .tmp 保留');
  assert.ok(fs.existsSync(path.join(root, '.staging', oldKeep)), '<1h old-* 保留');

  const rec2 = runRecover(root);
  assert.strictEqual(rec2.actions.length, 0);
  assert.strictEqual(rec2.cleaned.length, 0);
  assert.ok(store.dirMatchesFiles(path.join(root, 'restore-me'), filesV1));
});

test('恢复⑪ 非法栈名/备份名防御：.staging 标记与 old-* 目录、installed.json 键名、commitStaged/removeInstalledFromDisk 均按 STACK_NAME_RE 拒绝，不触碰栈库父目录', () => {
  const base = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-store-guard-'));
  const root = path.join(base, 'lib');
  const sentinel = path.join(base, 'sentinel.txt');
  writeFile(sentinel, 'keep\n');
  const filesV1 = writeTree(path.join(root, 'good-stack'), CONTENT_V1);
  const entryV1 = entryFor(filesV1, { source: 'local', repo: null, version: '1.0.0' });
  setInstalled(root, { 'good-stack': entryV1 });
  fs.mkdirSync(path.join(root, '.staging'), { recursive: true });

  // ① 标记名/oldDir 为 '..'：跳过并记 warning，不删父目录/哨兵/合法栈
  const badMarker = path.join(root, '.staging', 'new-...json');
  writeFile(badMarker, JSON.stringify({ schemaVersion: 1, name: '..', hadOld: true, oldDir: '..', new: entryFor([], { version: '1.0.0' }) }));
  let rec = runRecover(root);
  assert.ok(rec.warnings.some((w) => w.name === '..' && /invalid stack name/.test(w.message)), JSON.stringify(rec.warnings));
  assert.ok(!rec.actions.some((a) => a.action === 'remove-new-target' || a.action === 'restore-old'));
  assert.ok(fs.existsSync(base), '父目录不得被删');
  assert.ok(fs.existsSync(sentinel), '父级哨兵文件不得被删');
  assert.ok(fs.existsSync(root), '栈库目录不得被删');
  assert.ok(store.dirMatchesFiles(path.join(root, 'good-stack'), filesV1));
  assert.strictEqual(JSON.parse(fs.readFileSync(store.installedPath(root), 'utf8')).stacks['good-stack'].version, '1.0.0');
  assert.ok(fs.existsSync(badMarker), '非法标记保留原样（不在此清理）');
  fs.unlinkSync(badMarker);

  // ② 合法栈名 + oldDir '..'：不得把 '..' 当备份恢复；目标保留、标记移除并告警
  const seed = path.join(root, '.tmp', 'seed-victim');
  const filesV2 = writeTree(seed, CONTENT_V2);
  fs.rmSync(seed, { recursive: true, force: true });
  const filesVictim = writeTree(path.join(root, 'victim'), CONTENT_V1);
  setInstalled(root, { 'good-stack': entryV1, victim: entryFor(filesVictim, { version: '1.0.0' }) });
  mkMarker(root, 'victim', { schemaVersion: 1, name: 'victim', hadOld: true, oldDir: '..', new: entryFor(filesV2, { version: '2.0.0' }), oldVersion: '1.0.0', pid: 1, ts: '2026-12-26T00:00:00.000Z' });
  rec = runRecover(root);
  assert.ok(!rec.actions.some((a) => a.action === 'remove-new-target'));
  assert.ok(store.dirMatchesFiles(path.join(root, 'victim'), filesVictim), '目标不得被当作新目标删除');
  assert.ok(fs.existsSync(sentinel) && fs.existsSync(base));
  assert.ok(!fs.existsSync(path.join(root, '.staging', 'new-victim.json')));
  assert.ok(rec.warnings.some((w) => w.name === 'victim'));

  // ③ 非法孤儿备份目录名（old-..-<ts>）：忽略；不得被当作栈名参与还原
  const badOrphan = path.join(root, '.staging', 'old-..-20261226T000000000Z');
  writeTree(badOrphan, CONTENT_V1);
  rec = runRecover(root);
  assert.ok(!rec.actions.some((a) => a.name === '..'));
  assert.ok(fs.existsSync(sentinel) && fs.existsSync(base));

  // ④ installed.json 键名不合法 → 读判损坏（tolerant 带 metaError / strict E-STK-8）
  writeFile(store.installedPath(root), JSON.stringify({ schemaVersion: 1, stacks: { '..': entryFor([], { version: '9.9.9' }) } }, null, 2));
  const rawInst = store.readInstalledRaw(root);
  assert.strictEqual(rawInst.ok, false);
  assert.ok(/stacks bad name/.test(rawInst.error), rawInst.error);
  assert.ok(store.scanLibrary(root).metaError);
  assert.throws(() => store.readInstalledStrict(root), (e) => e.code === 'E-STK-8');

  // ⑤ 写/换入/删除入口拒绝非法栈名（E-STK-4），且不触碰父目录
  const tmpDir = path.join(root, '.tmp', 'bad-commit');
  const filesBad = writeTree(tmpDir, CONTENT_V2);
  const entryBad = entryFor(filesBad, { version: '2.0.0' });
  assert.throws(() => store.commitStaged({ root, name: '..', tmpDir, entry: entryBad, oldVersion: null }), (e) => e.code === 'E-STK-4');
  assert.throws(() => store.removeInstalledFromDisk(root, '..'), (e) => e.code === 'E-STK-4');
  assert.throws(() => store.upsertInstalledEntry(root, '..', entryBad), (e) => e.code === 'E-STK-4');
  assert.ok(fs.existsSync(base) && fs.existsSync(sentinel) && fs.existsSync(path.join(root, 'good-stack/profile.yaml')));
  assert.ok(fs.existsSync(tmpDir), '被拒绝的 commitStaged 不得删/移暂存目录');
});

// ---------- 显式错误路径（进程存活、同步抛出；与崩溃恢复分开） ----------

test('显式错误：新装 step5 写 installed.json 失败 → 删新目标与标记、不补提交、installed 不变', () => {
  const root = newLib();
  const tmpDir = path.join(root, '.tmp', 'new-e1');
  const filesV2 = writeTree(tmpDir, CONTENT_V2);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  setInstalled(root, {});
  assert.throws(() => store.commitStaged({
    root, name: 'e1', tmpDir, entry: entryV2, oldVersion: null,
    hooks: { writeInstalled() { throw new Error('boom'); } },
  }), (e) => e.code === 'E-STK-8');
  assert.ok(!fs.existsSync(path.join(root, 'e1')), '新目标应删除');
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-e1.json')));
  assert.deepStrictEqual(getInstalled(root).stacks, {}, '不补提交、installed 不变');
});

test('显式错误：更新 step5 写 installed.json 失败 → 删新目标、old-* 还原回目标、删标记、旧条目保持', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, 'e2'), CONTENT_V1);
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { e2: entryV1 });
  const tmpDir = path.join(root, '.tmp', 'new-e2');
  const filesV2 = writeTree(tmpDir, CONTENT_V2);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  assert.throws(() => store.commitStaged({
    root, name: 'e2', tmpDir, entry: entryV2, oldVersion: '1.0.0',
    hooks: { writeInstalled() { throw new Error('boom'); } },
  }), (e) => e.code === 'E-STK-8');
  assert.ok(store.dirMatchesFiles(path.join(root, 'e2'), filesV1), '旧目标应还原');
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-e2.json')));
  assert.ok(!fs.readdirSync(path.join(root, '.staging')).some((n) => n.startsWith('old-e2-')));
  assert.deepStrictEqual(getInstalled(root).stacks.e2, entryV1);
});

test('显式错误：step6 清理失败 → 保留已提交新目标与 installed、只记 warning', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, 'e3'), CONTENT_V1);
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { e3: entryV1 });
  const tmpDir = path.join(root, '.tmp', 'new-e3');
  const filesV2 = writeTree(tmpDir, CONTENT_V2);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  const res = store.commitStaged({
    root, name: 'e3', tmpDir, entry: entryV2, oldVersion: '1.0.0',
    hooks: {
      rmSync(target, opts) {
        if (String(target).includes(`${path.sep}.staging${path.sep}old-`)) throw new Error('rm fail');
        return fs.rmSync(target, opts);
      },
    },
  });
  assert.ok(res.warnings.length >= 1);
  assert.ok(res.warnings.some((w) => w.code === 'W-STK-CLEANUP'));
  assert.ok(store.dirMatchesFiles(path.join(root, 'e3'), filesV2), '已提交新目标保留');
  assert.deepStrictEqual(getInstalled(root).stacks.e3, entryV2, 'installed 保持新条目');
});

test('显式错误：step1~4 换入失败 → 清理暂存/标记，旧目标还原回目标，installed 不动', () => {
  const root = newLib();
  const filesV1 = writeTree(path.join(root, 'e4'), CONTENT_V1);
  const entryV1 = entryFor(filesV1, { version: '1.0.0' });
  setInstalled(root, { e4: entryV1 });
  const tmpDir = path.join(root, '.tmp', 'new-e4');
  const filesV2 = writeTree(tmpDir, CONTENT_V2);
  const entryV2 = entryFor(filesV2, { version: '2.0.0' });
  assert.throws(() => store.commitStaged({
    root, name: 'e4', tmpDir, entry: entryV2, oldVersion: '1.0.0',
    hooks: {
      renameSync(src, dst) {
        if (path.resolve(src) === path.resolve(tmpDir)) throw new Error('rename target fail');
        return fs.renameSync(src, dst);
      },
    },
  }), /rename target fail/);
  assert.ok(store.dirMatchesFiles(path.join(root, 'e4'), filesV1), '旧目标应还原');
  assert.ok(!fs.existsSync(path.join(root, '.staging/new-e4.json')));
  assert.ok(!fs.existsSync(tmpDir), '暂存已清理');
  assert.deepStrictEqual(getInstalled(root).stacks.e4, entryV1);
});
