'use strict';
const { t } = require('./i18n');
// 极简 YAML 子集解析器：仅覆盖引擎 profile.yaml / INDEX.md 契约所需语法。
// 支持：嵌套 map（缩进块）、块式列表（标量项与 map 项「- key: v」）、行内流式数组（[a, b]）
//       与流式 map（{k: v}）、单/双引号字符串、整行与值后注释、整数/布尔/null。
// 不支持（抛错并指明行号）：block scalar（|/>）、锚点/引用（&/*）、tag（!!）、
//       多文档（---）、tab 缩进、跨行流式集合。

function lineErr(msg, n) {
  const e = new Error(t('cli.yaml.lineError', { n1: n, n2: msg }));
  e.yamlLine = n;
  return e;
}

function tokenize(text) {
  const out = [];
  const raw = String(text).split(/\r?\n/);
  for (let i = 0; i < raw.length; i++) {
    const line = raw[i];
    if (line.includes('\t')) throw lineErr(t('cli.yaml.tabIndent'), i + 1);
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith('#')) continue;
    out.push({ indent: line.match(/^ */)[0].length, text: trimmed, n: i + 1 });
  }
  return out;
}

// 去掉标量尾部的 " #..." 注释（不在引号内的 #，且前面有空白）
function stripComment(s, n) {
  let q = null;
  for (let i = 0; i < s.length; i++) {
    const c = s[i];
    if (q) {
      if (c === q) q = null;
    } else if (c === '"' || c === "'") {
      q = c;
    } else if (c === '#' && i > 0 && /\s/.test(s[i - 1])) {
      return s.slice(0, i).trim();
    }
  }
  return s.trim();
}

// 按不在引号内的逗号切分流式数组内容
function splitFlow(s) {
  const out = [];
  let cur = '';
  let q = null;
  for (const c of s) {
    if (q) {
      cur += c;
      if (c === q) q = null;
    } else if (c === '"' || c === "'") {
      q = c;
      cur += c;
    } else if (c === ',') {
      out.push(cur.trim());
      cur = '';
    } else {
      cur += c;
    }
  }
  if (cur.trim() !== '') out.push(cur.trim());
  return out;
}

function parseScalar(raw, n) {
  const s = stripComment(raw, n);
  if (s === '') return null;
  if (s.startsWith('[')) {
    if (!s.endsWith(']')) throw lineErr(t('cli.yaml.flowArrayClose'), n);
    const inner = s.slice(1, -1).trim();
    if (inner === '') return [];
    return splitFlow(inner).map((it) => parseScalar(it, n));
  }
  if (s.startsWith('{')) {
    if (!s.endsWith('}')) throw lineErr(t('cli.yaml.flowMapClose'), n);
    const inner = s.slice(1, -1).trim();
    if (inner === '') return {};
    const obj = {};
    for (const pair of splitFlow(inner)) {
      const m = pair.match(/^([^:]+):(.*)$/);
      if (!m) throw lineErr(t('cli.yaml.flowMapColon', { n1: pair }), n);
      obj[m[1].trim()] = parseScalar(m[2].trim(), n);
    }
    return obj;
  }
  if (s.startsWith('"') || s.startsWith("'")) {
    const q = s[0];
    const end = s.indexOf(q, 1);
    if (end === -1) throw lineErr(t('cli.yaml.quoteUnclosed'), n);
    const value = s.slice(1, end);
    const rest = s.slice(end + 1).trim();
    if (rest && !rest.startsWith('#')) throw lineErr(t('cli.yaml.trailingAfterQuote', { n1: rest }), n);
    return value;
  }
  if (s === 'true') return true;
  if (s === 'false') return false;
  if (s === 'null' || s === '~') return null;
  if (/^-?\d+$/.test(s)) return Number(s);
  return s;
}

// 解析 [indent, idx) 起始的块，返回 [value, nextIdx]
function parseBlock(lines, idx, indent) {
  const first = lines[idx];
  if (!first || first.indent !== indent) throw lineErr(t('cli.yaml.badIndent', { n1: indent }), first ? first.n : 0);

  if (first.text === '-' || first.text.startsWith('- ')) {
    // 块式列表：标量项与 map 项（- key: v，其后同缩进+2 的键并入该项）
    const items = [];
    while (idx < lines.length && lines[idx].indent === indent && (lines[idx].text === '-' || lines[idx].text.startsWith('- '))) {
      const item = lines[idx].text.slice(1).trim();
      if (item === '') throw lineErr(t('cli.yaml.nestedBlockUnderItem'), lines[idx].n);
      if (item.startsWith('{') || item.startsWith('[')) {
        // 流式集合项（- {k: v, …} / - [a, b]）：先于键值行判定——`{ id:` 会被键值行正则误判为 map 项
        // （INDEX.md pipeline 条目即此形态，曾整条解析成 {"{ id": "一整串"}）
        items.push(parseScalar(item, lines[idx].n));
        idx++;
      } else if (/^[^:#]+:(\s|$)/.test(item)) {
        // map 项：把 dash 行就地改写为键值行（缩进+2），复用 map 解析消费同缩进的后续键与更深子块
        lines[idx] = { indent: indent + 2, text: item, n: lines[idx].n };
        const child = parseBlock(lines, idx, indent + 2);
        items.push(child[0]);
        idx = child[1];
      } else {
        items.push(parseScalar(item, lines[idx].n));
        idx++;
      }
    }
    return [items, idx];
  }

  // map
  const map = {};
  while (idx < lines.length && lines[idx].indent === indent) {
    const { text, n } = lines[idx];
    if (text === '-' || text.startsWith('- ')) throw lineErr(t('cli.yaml.mixedSiblings'), n);
    const m = text.match(/^([^:#]+):(?:\s+(.*))?$/);
    if (!m) throw lineErr(t('cli.yaml.unparseableLine', { n1: text }), n);
    const key = stripComment(m[1], n);
    const restRaw = m[2] ? m[2].trim() : '';
    // key: 后直接跟注释（如 `params:   # 说明`）视为无值
    const rest = restRaw === '' || restRaw.startsWith('#') ? '' : restRaw;
    idx++;
    if (rest === '') {
      // 子块或 null
      if (idx < lines.length && lines[idx].indent > indent) {
        const childIndent = lines[idx].indent;
        const child = parseBlock(lines, idx, childIndent);
        map[key] = child[0];
        idx = child[1];
      } else {
        map[key] = null;
      }
    } else if (rest === '|' || rest === '>' || rest.startsWith('|') || rest.startsWith('>')) {
      throw lineErr(t('cli.yaml.blockScalar'), n);
    } else {
      map[key] = parseScalar(rest, n);
    }
  }
  return [map, idx];
}

function parse(text) {
  const lines = tokenize(text);
  if (lines.length === 0) return null;
  const [value, idx] = parseBlock(lines, 0, lines[0].indent);
  if (idx < lines.length) throw lineErr(t('cli.yaml.trailingTopLevel', { n1: lines[idx].indent, n2: lines[idx].text }), lines[idx].n);
  return value;
}

function parseFile(file) {
  const fs = require('node:fs');
  return parse(fs.readFileSync(file, 'utf8'));
}

module.exports = { parse, parseFile };
