import { t } from './i18n';

// 报告/状态渲染辅助（结构化渲染在 ReportPanel.vue；此处只留分类工具）
export function verdictClass(v) { return v === 'PASS' ? 'ok' : v === 'WARN' ? 'warn' : 'fail'; }
export function statusIcon(s) { return s === 'pass' ? '✓' : s === 'warn' ? '⚠' : '✗'; }

// 项目卡版本标注：统一「engine-cli X」灰显；仅插件模式项目仓的状态版本与当前引擎不一致时
// 亮琥珀并提示重激活（唯一有行动价值的信号）。来源细节（实装/状态写入）收进 tooltip。
export function engineVersionLabel(p, engineVersion) {
  if (!p || !p.engineVersion) return null;
  const stale = p.engineVersionSource === 'created_with'
    && engineVersion && p.engineVersion !== engineVersion;
  if (stale) {
    return {
      text: t('gui.fmt.staleTitle', { n1: p.engineVersion }),
      title: t('gui.fmt.staleDetail', { n1: p.engineVersion, n2: engineVersion }),
      cls: 'ver-state',
    };
  }
  return {
    text: `engine-cli ${p.engineVersion}`,
    title: p.engineVersionSource === 'created_with'
      ? t('gui.fmt.createdWithTitle', { n1: p.engineVersion })
      : p.engineVersionSource === 'manifest'
        ? t('gui.fmt.manifestVersionTitle')
        : t('gui.fmt.cliVersionTitle'),
    cls: 'ver-local',
  };
}

