// timefmt.mjs — 本地化时间显示纯函数（engine-gui-localization D-L2）：
// 存储层 UTC ISO（lib/history.js 落盘带 Z）→ 运行环境本地时区 + 系统 locale 短格式（原生 Intl.DateTimeFormat，零新依赖）。
// .mjs 使 Node 无视仓内 "type": "commonjs" 强制按 ESM 解析，node --test 直测（沿 ideaImport.mjs 先例）。

const formatters = new Map(); // locale → formatter（模块级缓存；历史列表批量渲染免逐行重建）

function formatterFor(locale) {
  if (!formatters.has(locale)) {
    formatters.set(locale, new Intl.DateTimeFormat(locale, { dateStyle: 'short', timeStyle: 'short' }));
  }
  return formatters.get(locale);
}

// fmtLocalTs(ts, locale?) — ISO 串/Date → 本地时区系统 locale 短格式（zh-CN 出「2026/11/12 16:30」，en-US 出「11/12/26, 4:30 PM」）。
// locale 显式参数供单测与未来 i18n 注入；浏览器缺省取 navigator.language，非浏览器环境兜底 zh-CN。
// 防御回退：空值→空串；无效时间/无效 locale→原串（格式化是展示关切，绝不因显示层抛错）。
export function fmtLocalTs(ts, locale) {
  if (!ts) return '';
  const d = ts instanceof Date ? ts : new Date(ts);
  if (Number.isNaN(d.getTime())) return String(ts);
  const loc = locale || (typeof navigator !== 'undefined' && navigator.language) || 'zh-CN';
  try {
    return formatterFor(loc).format(d);
  } catch {
    return String(ts);
  }
}
