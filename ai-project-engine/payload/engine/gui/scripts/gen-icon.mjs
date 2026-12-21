// gen-icon.mjs — 由 engine/brand/brand.mjs（品牌 logo 唯一事实源）生成全部图标资产，零依赖：
//   engine/brand/logo.svg          完整 logo（渐变底板 + 白色字形）——Cursor 插件 logo 源
//   engine/brand/logo-glyph.svg    单色字形（currentColor）
//   engine/brand/logo-256.png      插件图标 PNG——ZCode 市场 icon 源
//   engine/gui/public/favicon.svg  工作台 favicon（Vite 构建时复制进 www-dist）
//   engine/gui-winui/Assets/engine-gui.ico（16/24/32/48/64/256 多尺寸）——WinUI 客户端应用图标源
// 用法：node engine/gui/scripts/gen-icon.mjs
import { writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { tileSvg, glyphSvg, pngBuffer, icoBuffer } from '../../brand/brand.mjs';

const guiDir = join(dirname(fileURLToPath(import.meta.url)), '..');
const brandDir = join(guiDir, '..', 'brand');
const publicDir = join(guiDir, 'public');
const winuiIcon = join(guiDir, '..', 'gui-winui', 'Assets', 'engine-gui.ico');

const outputs = [
  [join(brandDir, 'logo.svg'), tileSvg()],
  [join(brandDir, 'logo-glyph.svg'), glyphSvg()],
  [join(brandDir, 'logo-256.png'), pngBuffer(256)],
  [join(publicDir, 'favicon.svg'), tileSvg('favicon-g')],
  [winuiIcon, icoBuffer()],
];
for (const [file, data] of outputs) {
  mkdirSync(dirname(file), { recursive: true });
  writeFileSync(file, data);
  console.log(`${file}  (${Buffer.byteLength(data)}B)`);
}
