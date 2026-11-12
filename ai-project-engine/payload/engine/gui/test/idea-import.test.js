'use strict';
// 想法描述文件导入单测（engine-gui-wizard-import D-WI-1/D-WI-3）：
// validateFile 三查（类型/超限/空内容）+ suggestFromImport 推导规则（首行标题/文件名兜底/NAME_RE 合规）。
// src/ideaImport.mjs 是 ESM（.mjs 使 Node 无视仓内 "type": "commonjs" 强制按 ESM 解析），CJS 测试经动态 import 桥接。

const test = require('node:test');
const assert = require('node:assert');

const ideaImportP = import('../src/ideaImport.mjs');
const MB = 1024 * 1024;

test('validateFile：类型白名单 .md/.markdown/.txt，其余拒', async () => {
  const { validateFile } = await ideaImportP;
  assert.deepStrictEqual(validateFile({ name: '需求.md', size: 100 }, '# 标题\n正文'), { ok: true });
  assert.deepStrictEqual(validateFile({ name: 'notes.markdown', size: 100 }, 'x'), { ok: true });
  assert.deepStrictEqual(validateFile({ name: 'a.TXT', size: 100 }, 'x'), { ok: true });
  const pdf = validateFile({ name: 'doc.pdf', size: 100 }, 'x');
  assert.strictEqual(pdf.ok, false);
  assert.ok(pdf.error.includes('.md'));
  const noext = validateFile({ name: 'README', size: 100 }, 'x');
  assert.strictEqual(noext.ok, false);
});

test('validateFile：超 1MB 拒且报错带实际大小；恰好 1MB 过', async () => {
  const { validateFile } = await ideaImportP;
  const over = validateFile({ name: 'big.md', size: MB + 1 }, 'x'.repeat(100));
  assert.strictEqual(over.ok, false);
  assert.ok(over.error.includes('1MB'));
  assert.ok(validateFile({ name: 'ok.md', size: MB }, '正文').ok, '恰好上限应放行');
});

test('validateFile：空白内容拒（全空白/空串）', async () => {
  const { validateFile } = await ideaImportP;
  assert.strictEqual(validateFile({ name: 'a.md', size: 0 }, '').ok, false);
  assert.strictEqual(validateFile({ name: 'a.md', size: 4 }, ' \r\n\t ').ok, false);
  assert.ok(validateFile({ name: 'a.md', size: 1 }, '字').ok);
});

test('toKebab：归一合法输入；非法（数字开头/纯中文）返回空串；超长截到 32 位上限', async () => {
  const { toKebab } = await ideaImportP;
  assert.strictEqual(toKebab('  My Great_App!  '), 'my-great-app');
  assert.strictEqual(toKebab('实时协作 Whiteboard---v2'), 'whiteboard-v2');
  assert.strictEqual(toKebab('123start'), '', '数字开头不合法');
  assert.strictEqual(toKebab('x'.repeat(40)), 'x'.repeat(32), '超长合法串截断到 NAME_RE 上限');
  assert.strictEqual(toKebab('纯中文标题'), '', '纯中文无合法字符');
  assert.strictEqual(toKebab(''), '');
  assert.strictEqual(toKebab(null), '');
});

test('firstHeading：提取首个 # 标题；BOM/缩进容错；无标题返回空', async () => {
  const { firstHeading } = await ideaImportP;
  assert.strictEqual(firstHeading('# 实时白板需求\n\n正文'), '实时白板需求');
  assert.strictEqual(firstHeading('\uFEFF## 二级标题先行\n# 后面的'), '二级标题先行');
  assert.strictEqual(firstHeading('  ### 缩进标题  '), '缩进标题');
  assert.strictEqual(firstHeading('正文开头无标题\n\n# 晚出现的'), '晚出现的');
  assert.strictEqual(firstHeading('没有标题'), '');
  assert.strictEqual(firstHeading(''), '');
  assert.strictEqual(firstHeading(null), '');
});

test('suggestFromImport：首行标题优先给 name+title；标题不合法时文件名兜底 name', async () => {
  const { suggestFromImport } = await ideaImportP;
  assert.deepStrictEqual(
    suggestFromImport('任意文件名.md', '# Realtime Whiteboard\n需求正文'),
    { name: 'realtime-whiteboard', title: 'Realtime Whiteboard' },
  );
  // 纯中文标题 → kebab 不合法 → 文件名兜底；title 仍用标题原文
  assert.deepStrictEqual(
    suggestFromImport('whiteboard-req.md', '# 实时白板需求文档\n正文'),
    { name: 'whiteboard-req', title: '实时白板需求文档' },
  );
});

test('suggestFromImport：无标题时 name 用文件名、title 为 null；全不合法则均 null', async () => {
  const { suggestFromImport } = await ideaImportP;
  assert.deepStrictEqual(
    suggestFromImport('my-idea.txt', '正文没有标题'),
    { name: 'my-idea', title: null },
  );
  // 纯中文文件名 + 无标题 → 双 null，绝不产生无效建议
  assert.deepStrictEqual(
    suggestFromImport('需求文档.md', '只有正文'),
    { name: null, title: null },
  );
});

test('suggestFromImport：建议名必过 NAME_RE（与向导现规一致）', async () => {
  const { suggestFromImport, NAME_RE } = await ideaImportP;
  const cases = [
    ['A.md', '# Hello World\nx'],
    ['b.md', '# 数字开头 123\nx'],
    ['c.md', '# 超长标题-' + 'x'.repeat(40) + '\n'],
    ['需求.md', '正文'],
  ];
  for (const [fn, text] of cases) {
    const s = suggestFromImport(fn, text);
    if (s.name !== null) assert.ok(NAME_RE.test(s.name), `建议名 ${s.name} 应过 NAME_RE`);
  }
});
