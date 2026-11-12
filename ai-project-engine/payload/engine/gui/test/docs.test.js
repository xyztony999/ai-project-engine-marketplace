'use strict';
// 文档视图（增量 2）：md 渲染器单测 + docs 域 e2e（走真实 server）

const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const fakeHome = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-gui-home2-'));
process.env.USERPROFILE = fakeHome;
process.env.HOME = fakeHome;

const md = require('../lib/md.js');
const { createServer } = require('../server.js');
const { mkRepo, write } = require('../../cli/test/helper.js');

test('md 渲染器：标题/表格/代码块/列表/链接', () => {
  const html = md.render([
    '# 标题',
    '',
    '正文 **加粗** *斜体* `code`',
    '',
    '| a | b |',
    '|---|---|',
    '| 1 | 2 |',
    '',
    '```js',
    'const x = 1;',
    '```',
    '',
    '- 项一',
    '- 项二',
    '',
    '[链接](https://example.com) 与 [坏链](javascript:alert(1)) 与 [相对](README.zh-CN.md)',
  ].join('\n'));
  assert.ok(html.includes('<h1>标题</h1>'));
  assert.ok(html.includes('<strong>加粗</strong>'));
  assert.ok(html.includes('<em>斜体</em>'));
  assert.ok(html.includes('<table><thead><tr><th>a</th>'));
  assert.ok(html.includes('<pre class="code lang-js">const x = 1;</pre>') ||
    (html.includes('<pre class="code lang-js hljs">') && html.includes('hljs-'))); // hljs 可用则带高亮标记
  assert.ok(html.includes('<ul><li>项一</li><li>项二</li></ul>'));
  assert.ok(html.includes('<a href="https://example.com" rel="noopener">链接</a>'));
  assert.ok(!html.includes('javascript:')); // 坏链被剥成纯文本
  // 裸相对 .md 链接渲染为可点 <a>（DocsSection 拦截点击转 openDoc——老文档中心行为）
  assert.ok(html.includes('<a href="README.zh-CN.md"'));
});

test('md 渲染器：XSS——原文 HTML 一律字面转义', () => {
  const html = md.render('# t\n\n<script>alert(1)</script>\n\n<img src=x onerror=alert(2)>\n');
  assert.ok(!html.includes('<script>'));
  assert.ok(html.includes('&lt;script&gt;'));
  assert.ok(!html.includes('<img'));
  assert.ok(html.includes('&lt;img'));
});

test('md 渲染器：代码高亮——可用即带 hljs 标记，不可用/语言缺失/抛错降级为转义原文', () => {
  const src = '```js\nconst s = "<b>";\n```';
  const plain = '<pre class="code lang-js">const s = &quot;&lt;b&gt;&quot;;</pre>';
  try {
    // 真实探测：engine/doc-center/highlight.js 可用则输出 hljs 标记，否则逐字等于降级输出（绝不抛错）
    md._setHighlighter(undefined);
    const real = md.render(src);
    if (md.highlighterAvailable()) {
      assert.ok(real.includes('<pre class="code lang-js hljs">'));
      assert.ok(real.includes('hljs-'));
      assert.ok(!real.includes('<b>'));
    } else {
      assert.strictEqual(real, plain);
    }
    // 替身高亮器：语言命中 → 采用高亮产物并加 .hljs
    md._setHighlighter({
      getLanguage: (l) => (l === 'js' ? {} : undefined),
      highlight: () => ({ value: '<span class="hljs-keyword">const</span> s' }),
    });
    assert.ok(md.render(src).includes('<pre class="code lang-js hljs"><span class="hljs-keyword">const</span> s</pre>'));
    // 语言缺失 → 降级；mermaid 块不高亮（前端渲染依赖原文）
    assert.strictEqual(md.render('```zz\n<x>\n```'), '<pre class="code lang-zz">&lt;x&gt;</pre>');
    assert.strictEqual(md.render('```mermaid\ngraph TD\n```'), '<pre class="code lang-mermaid">graph TD</pre>');
    // 高亮器抛错 → 降级，渲染不抛
    md._setHighlighter({ getLanguage: () => ({}), highlight: () => { throw new Error('boom'); } });
    assert.strictEqual(md.render(src), plain);
    // 不可用 → 降级
    md._setHighlighter(null);
    assert.strictEqual(md.render(src), plain);
  } finally {
    md._setHighlighter(undefined); // 复位为真实探测
  }
});

const api = async (base, method, url, body) => {
  const res = await fetch(base + url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  const data = await res.json();
  return { status: res.status, data };
};

test('文档域 e2e：树/单篇渲染/越界拒绝/搜索/状态板', async () => {
  const server = createServer();
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${server.address().port}`;
  try {
    const dir = mkRepo(); // active=demo（含 knowledge/workspace/INDEX）
    fs.mkdirSync(path.join(dir, 'engine'), { recursive: true });
    write(path.join(dir, 'engine/README.md'), '# 引擎手册\n\n| 节 | 说明 |\n|---|---|\n| 01 | 流水线 |\n');
    write(path.join(dir, 'profiles/demo/knowledge/xss-note.md'), '# XSS\n\n<script>alert(1)</script>\n');

    const added = await api(base, 'POST', '/api/projects', { root: dir });
    const id = added.data.project.id;

    // 树：引擎节 + 业务 profile 节
    const tree = (await api(base, 'GET', `/api/projects/${id}/docs`)).data.result;
    assert.ok(tree.sections.some((s) => s.title.includes('引擎手册')));
    assert.ok(tree.sections.some((s) => s.title.startsWith('demo')));
    assert.ok(tree.sections.find((s) => s.title.startsWith('demo')).files.some((f) => f.endsWith('CLAUDE.md')));

    // 单篇渲染：markdown → html；XSS 转义
    const doc = (await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent('engine/README.md')}`)).data.result;
    assert.ok(doc.html.includes('<h1>引擎手册</h1>'));
    assert.ok(doc.html.includes('<th>节</th>'));
    const xss = (await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent('profiles/demo/knowledge/xss-note.md')}`)).data.result;
    assert.ok(!xss.html.includes('<script>'));
    assert.ok(xss.html.includes('&lt;script&gt;'));

    // 越界/非 md 拒绝
    assert.strictEqual((await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent('../outside.md')}`)).status, 500);
    assert.strictEqual((await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent('package.json')}`)).status, 500);

    // 搜索（.md 域：demo 的 CLAUDE.md 含「知识注入」）
    const search = (await api(base, 'GET', `/api/projects/${id}/search?q=${encodeURIComponent('知识注入')}`)).data.result;
    assert.ok(search.hits.some((h) => h.path.endsWith('profiles/demo/CLAUDE.md') || h.path.endsWith('demo/CLAUDE.md')));
    assert.strictEqual((await api(base, 'GET', `/api/projects/${id}/search?q=x`)).status, 500);

    // 状态板：fixture INDEX（modules: mod-a）
    const board = (await api(base, 'GET', `/api/projects/${id}/index-board`)).data.result;
    assert.ok(board.boards.some((b) => b.modules.some((m) => m.name === 'mod-a')));

    // 引用反链 refs：以项目根为根（含 engine/ 与 profiles/ 跨目录相对链接；外链不计）
    write(path.join(dir, 'profiles/demo/knowledge/ref-a.md'), '# A\n\n见 [B](ref-b.md)、[手册](../../../engine/README.md)、[外链](https://example.com/x.md)\n');
    write(path.join(dir, 'profiles/demo/knowledge/ref-b.md'), '# B\n\n回 [A](./ref-a.md)\n');
    const refsA = await api(base, 'GET', `/api/projects/${id}/refs?path=${encodeURIComponent('profiles/demo/knowledge/ref-a.md')}`);
    assert.strictEqual(refsA.status, 200);
    assert.strictEqual(refsA.data.result.path, 'profiles/demo/knowledge/ref-a.md');
    assert.deepStrictEqual(refsA.data.result.refs.sort(), ['engine/README.md', 'profiles/demo/knowledge/ref-b.md']);
    assert.deepStrictEqual(refsA.data.result.refedBy, ['profiles/demo/knowledge/ref-b.md']);
    const refsEng = (await api(base, 'GET', `/api/projects/${id}/refs?path=${encodeURIComponent('engine/README.md')}`)).data.result;
    assert.deepStrictEqual(refsEng.refs, []);
    assert.deepStrictEqual(refsEng.refedBy, ['profiles/demo/knowledge/ref-a.md']);
    // 越界 / 非 md / 缺参 → 400
    assert.strictEqual((await api(base, 'GET', `/api/projects/${id}/refs?path=${encodeURIComponent('../outside.md')}`)).status, 400);
    assert.strictEqual((await api(base, 'GET', `/api/projects/${id}/refs?path=${encodeURIComponent('package.json')}`)).status, 400);
    assert.strictEqual((await api(base, 'GET', `/api/projects/${id}/refs`)).status, 400);
    assert.strictEqual((await api(base, 'GET', '/api/projects/deadbeef/refs?path=a.md')).status, 404);

    // 高亮输出（e2e）：单篇渲染里的代码块——可用带 .hljs，不可用降级为转义原文
    write(path.join(dir, 'profiles/demo/knowledge/code.md'), '# C\n\n```js\nconst a = "<i>";\n```\n');
    const codeDoc = (await api(base, 'GET', `/api/projects/${id}/doc?path=${encodeURIComponent('profiles/demo/knowledge/code.md')}`)).data.result;
    assert.ok(!codeDoc.html.includes('<i>'));
    if (md.highlighterAvailable()) assert.ok(codeDoc.html.includes('<pre class="code lang-js hljs">'));
    else assert.ok(codeDoc.html.includes('<pre class="code lang-js">const a = &quot;&lt;i&gt;&quot;;</pre>'));
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});
