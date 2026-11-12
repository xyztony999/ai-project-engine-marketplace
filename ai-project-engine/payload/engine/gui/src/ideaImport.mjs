// 想法描述文件导入（engine-gui-wizard-import D-WI-1/3）：类型/大小/空内容校验 + 项目名/显示名建议推导。
// 纯函数零 Vue/Node 依赖（ESM，浏览器跑、node --test 经动态 import 测）——WizardSteps 调用（engine-gui-addflow D-AF-5 起，原 WizardModal）+ test/idea-import.test.js 单测。

import { t } from './i18n.mjs'; // 用户可见报错经字典层（engine-i18n；i18n.mjs 复用 vue reactive，纯函数语义不变）

export const IMPORT_ACCEPT = '.md,.markdown,.txt';
export const MAX_IMPORT_BYTES = 1024 * 1024; // 1MB 上限（D-WI-1）：超长文档给直白报错而非静默截断

const EXT_RE = /\.(md|markdown|txt)$/i;
// 与 WizardSteps.vue 的 NAME_RE 同规：小写字母开头，2-32 位 kebab-case（仓目录名约束）
export const NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;

/**
 * 校验待导入文件（文件元信息 + 已读文本；参数用 plain 对象 {name, size} 便于无 File API 单测）。
 * 返回 { ok: true } 或 { ok: false, error: '直白报错文案' }。
 */
export function validateFile(file, text) {
  if (!EXT_RE.test(file.name)) {
    return { ok: false, error: t('gui.wiz.fileTypeUnsupported') };
  }
  if (file.size > MAX_IMPORT_BYTES) {
    return { ok: false, error: t('gui.wiz.fileTooLarge', { n1: (file.size / 1024 / 1024).toFixed(1) }) };
  }
  if (!String(text || '').trim()) {
    return { ok: false, error: t('gui.wiz.fileEmpty') };
  }
  return { ok: true };
}

/**
 * kebab 归一：小写、非 [a-z0-9] 连字符化、压缩去首尾连字符、截 32 字符。
 * 结果过 NAME_RE 才返回，否则返回 ''（绝不产生无效项目名建议）。
 */
export function toKebab(raw) {
  const s = String(raw || '').trim().toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 32)
    .replace(/-+$/g, '');
  return NAME_RE.test(s) ? s : '';
}

/**
 * 首个 Markdown 标题行文本（去 # 与空白；含 BOM 容错）。无标题返回 ''。
 */
export function firstHeading(text) {
  const lines = String(text || '').replace(/^\uFEFF/, '').split(/\r?\n/);
  for (const line of lines) {
    const m = line.match(/^\s*#{1,6}\s+(.+?)\s*$/);
    if (m) return m[1];
  }
  return '';
}

/**
 * 导入建议（D-WI-3）：{ name, title }，均可为 null = 不建议。
 * name：首行标题 kebab 优先，文件名（去扩展名）kebab 兜底；推导不出合法名则 null。
 * title：首行标题原文；无标题则 null（不用文件名当显示名——kebab 串不人类可读）。
 */
export function suggestFromImport(fileName, text) {
  const heading = firstHeading(text);
  const base = String(fileName || '').replace(EXT_RE, '');
  const name = toKebab(heading) || toKebab(base);
  return { name: name || null, title: heading || null };
}
