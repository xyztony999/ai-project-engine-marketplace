'use strict';
// 极简 Markdown → HTML 渲染器（服务端，零依赖）。
// 安全原则：先整体转义输入（&<>），再生成受控标签——除本渲染器产出的标记外，
// 原文中的 HTML 一律按字面显示。链接仅放行 http(s)/锚点/相对路径。

// 代码高亮：highlight.js npm 依赖（^11，懒加载、一次探测）。历史路径 engine/doc-center/highlight.js
// 为残缺 CJS 构建（require('./core') 缺失）已弃用；npm 包就绪即自动点亮，缺失/语言缺失/抛错均降级——绝不让渲染抛错。
// 高亮产物为 hljs 自身转义后的 <span class="hljs-*"> 标记（原文 HTML 仍按字面显示）。
let hljs; // undefined=未探测；null=不可用；对象=可用
function getHljs() {
  if (hljs === undefined) {
    try {
      const m = require('highlight.js');
      hljs = m && typeof m.highlight === 'function' && typeof m.getLanguage === 'function' ? m : null;
    } catch { hljs = null; }
  }
  return hljs;
}
// 测试钩子：注入替身高亮器（null=强制不可用；undefined=复位为重新探测）
function _setHighlighter(h) { hljs = h; }
function highlighterAvailable() { return !!getHljs(); }

// 返回高亮后的 HTML；不可用/语言缺失/出错 → null（调用方走转义原文）
function highlightCode(code, lang) {
  const name = String(lang || '').split(/\s+/)[0].toLowerCase();
  if (!name || name === 'mermaid') return null; // mermaid 块交前端渲染，保持原文
  const h = getHljs();
  if (!h) return null;
  try {
    if (!h.getLanguage(name)) return null;
    const out = h.highlight(code, { language: name, ignoreIllegals: true });
    return out && typeof out.value === 'string' ? out.value : null;
  } catch { return null; }
}

function esc(s) {
  return String(s)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function safeHref(raw) {
  const h = String(raw).trim();
  if (/^(https?:|mailto:|#|\/|\.{1,2}\/)/i.test(h)) return h;
  // 裸相对链接（README.md、docs/x.md）放行为可点 <a>——DocsSection 拦截点击转 openDoc（老文档中心行为）；
  // 仅拒带协议样式的其余目标（javascript: 等仍被剥成纯文本）
  if (/^[a-z][a-z0-9+.-]*:/i.test(h)) return '';
  if (h.endsWith('.md') || h.endsWith('.md#') || /\.md#/i.test(h)) return h;
  return '';
}

function inline(text) {
  let s = esc(text);
  s = s.replace(/`([^`]+)`/g, '<code>$1</code>');
  s = s.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
  s = s.replace(/(^|[^*])\*([^*\s][^*]*)\*/g, '$1<em>$2</em>');
  s = s.replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, (m, label, href) => {
    const h = safeHref(href);
    return h ? `<a href="${h}" rel="noopener">${label}</a>` : label;
  });
  return s;
}

function render(text) {
  const lines = String(text).replace(/\r\n?/g, '\n').split('\n');
  const out = [];
  let i = 0;

  const isTableRow = (l) => /^\s*\|.*\|\s*$/.test(l);
  const isTableSep = (l) => /^\s*\|[\s:|-]+\|\s*$/.test(l);

  while (i < lines.length) {
    const line = lines[i];

    if (/^\s*```/.test(line)) { // fenced code
      const lang = line.trim().replace(/^```/, '').trim();
      const buf = [];
      i++;
      while (i < lines.length && !/^\s*```/.test(lines[i])) buf.push(lines[i++]);
      i++; // 跳过收尾 ```
      const code = buf.join('\n');
      const hl = highlightCode(code, lang);
      const cls = `code${lang ? ` lang-${esc(lang)}` : ''}${hl !== null ? ' hljs' : ''}`;
      out.push(`<pre class="${cls}">${hl !== null ? hl : esc(code)}</pre>`);
      continue;
    }

    const h = line.match(/^(#{1,6})\s+(.*)$/);
    if (h) {
      const level = h[1].length;
      out.push(`<h${level}>${inline(h[2])}</h${level}>`);
      i++;
      continue;
    }

    if (/^\s*(-{3,}|\*{3,})\s*$/.test(line)) { out.push('<hr>'); i++; continue; }

    if (/^\s*>/.test(line)) { // blockquote
      const buf = [];
      while (i < lines.length && /^\s*>/.test(lines[i])) buf.push(lines[i++].replace(/^\s*>\s?/, ''));
      out.push(`<blockquote>${inline(buf.join(' '))}</blockquote>`);
      continue;
    }

    if (/^\s*([-*])\s+/.test(line)) { // ul
      const items = [];
      while (i < lines.length && /^\s*([-*])\s+/.test(lines[i])) items.push(lines[i++].replace(/^\s*[-*]\s+/, ''));
      out.push(`<ul>${items.map((it) => `<li>${inline(it)}</li>`).join('')}</ul>`);
      continue;
    }

    if (/^\s*\d+[.)]\s+/.test(line)) { // ol
      const items = [];
      while (i < lines.length && /^\s*\d+[.)]\s+/.test(lines[i])) items.push(lines[i++].replace(/^\s*\d+[.)]\s+/, ''));
      out.push(`<ol>${items.map((it) => `<li>${inline(it)}</li>`).join('')}</ol>`);
      continue;
    }

    if (isTableRow(line) && i + 1 < lines.length && isTableSep(lines[i + 1])) { // table
      const parseRow = (l) => l.trim().replace(/^\||\|$/g, '').split('|').map((c) => c.trim());
      const head = parseRow(lines[i]);
      i += 2;
      const rows = [];
      while (i < lines.length && isTableRow(lines[i])) rows.push(parseRow(lines[i++]));
      out.push('<table><thead><tr>'
        + head.map((c) => `<th>${inline(c)}</th>`).join('')
        + '</tr></thead><tbody>'
        + rows.map((r) => `<tr>${r.map((c) => `<td>${inline(c)}</td>`).join('')}</tr>`).join('')
        + '</tbody></table>');
      continue;
    }

    if (!line.trim()) { i++; continue; }

    // 段落：连续非空行合并
    const buf = [line];
    i++;
    while (i < lines.length && lines[i].trim()
      && !/^\s*(```|#{1,6}\s|>|-{3,}|\*{3,}|[-*]\s|\d+[.)]\s)/.test(lines[i])
      && !isTableRow(lines[i])) buf.push(lines[i++]);
    out.push(`<p>${inline(buf.join(' '))}</p>`);
  }
  return out.join('\n');
}

module.exports = { render, esc, safeHref, highlightCode, highlighterAvailable, _setHighlighter };
