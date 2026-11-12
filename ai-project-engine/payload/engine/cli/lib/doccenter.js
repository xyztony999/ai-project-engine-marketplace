'use strict';
// doccenter.js — engine-cli doccenter 命令：按当前设计文档快照再生成 profiles/<激活>/doc-center.json
// （GUI 领域视图/功能视图数据源）。复用 engine-gui 文档中心合成器（lib/doccenter.js，单一契约实现）；
// GUI 读取语义不变：已有文件原样用，缺失才合成——本命令补上「设计变更后主动刷新」的缺口。
// 覆盖纪律：带 _generated 标记（机器生成）/缺失/损坏 → 重写；手工编辑（无标记）→ 默认跳过，--force 覆盖。

const core = require('./core');
const { t } = require('./i18n');

// 懒加载 GUI 库（命令用到才拉起 docs/domains 依赖链），并逐个绑定 core（server 热换同法）
// 路径：engine/cli/lib → engine/gui/lib（payload/复制模式同构：engine/ 整树一致）
function guiDocCenter() {
  const domains = require('../../gui/lib/domains.js');
  const docs = require('../../gui/lib/docs.js');
  const doccenter = require('../../gui/lib/doccenter.js');
  domains.bindCore(core);
  docs.bindCore(core);
  doccenter.bindCore(core);
  return doccenter;
}

function runDocCenter(rootArg, opts = {}) {
  const root = core.validateRoot(rootArg);
  const act = core.readActivation(root);
  // 领域快照按激活链发现源文件（lib/domains.js findFile 用 settingsActive 前缀）——仅支持激活 profile
  if (!act.settingsActive) throw new core.CheckUsageError(t('cli.doccenter.noActiveHint'));
  if (opts.name && opts.name !== act.settingsActive) {
    throw new core.CheckUsageError(t('cli.doccenter.nameMismatch', { n1: opts.name, n2: act.settingsActive }));
  }
  const r = guiDocCenter().regenerate(root, { force: Boolean(opts.force) });
  return {
    tool: 'engine-cli', command: 'doccenter', version: require('../package.json').version,
    root, ts: new Date().toISOString(),
    profile: r.profile,
    status: r.status,
    ...(r.file ? { file: r.file } : {}),
    ...(r.level !== undefined ? { level: r.level } : {}),
    ...(r.domains !== undefined ? { domains: r.domains } : {}),
    ...(r.error ? { error: r.error } : {}),
    verdict: r.status === 'written' ? 'PASS' : r.status === 'write-failed' ? 'FAIL' : 'WARN',
  };
}

module.exports = { runDocCenter };
