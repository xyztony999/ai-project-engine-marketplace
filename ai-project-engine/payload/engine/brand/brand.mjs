// brand.mjs — 引擎品牌 logo 唯一事实源（三层叠栈：引擎 → 技术栈 → 业务）
// 64 网格几何；SVG 字符串与零依赖光栅化（PNG/ICO）共用同一组常量。
// 生成入口：engine/gui/scripts/gen-icon.mjs（改图形只改本文件，再跑生成脚本）。
import { deflateSync } from 'node:zlib';

export const GRADIENT = ['#3b6fd4', '#7c5cd6']; // 135°：左上 → 右下
export const TILE_RADIUS = 14;
const TOP = [[32, 12], [51, 22], [32, 32], [13, 22]]; // 顶层菱形
const TOP_STROKE = 3; // 菱形圆角（等效描边宽）
const CHEVRONS = [
  { points: [[13, 32], [32, 42], [51, 32]], opacity: 0.8 },
  { points: [[13, 42], [32, 52], [51, 42]], opacity: 0.55 },
];
const CHEVRON_STROKE = 5;
const CHEVRON_STROKE_SMALL = 6.5; // ≤24px 光学加粗，保证任务栏/列表小图清晰

const pts = (p) => p.map(([x, y]) => `${x},${y}`).join(' ');

/** 单色字形（currentColor），用于渐变顶栏等有底色的场景 */
export const GLYPH_INNER = [
  `<polygon points="${pts(TOP)}" fill="currentColor" stroke="currentColor" stroke-width="${TOP_STROKE}" stroke-linejoin="round"/>`,
  ...CHEVRONS.map((c) => `<polyline points="${pts(c.points)}" fill="none" stroke="currentColor" stroke-width="${CHEVRON_STROKE}" stroke-linecap="round" stroke-linejoin="round" opacity="${c.opacity}"/>`),
].join('');

export function glyphSvg() {
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" color="#ffffff">${GLYPH_INNER}</svg>\n`;
}

/** 完整 logo：渐变圆角底板 + 白色字形 */
export function tileSvg(gradientId = 'brand-g') {
  return [
    '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">',
    `<defs><linearGradient id="${gradientId}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${GRADIENT[0]}"/><stop offset="1" stop-color="${GRADIENT[1]}"/></linearGradient></defs>`,
    `<rect width="64" height="64" rx="${TILE_RADIUS}" fill="url(#${gradientId})"/>`,
    `<g color="#ffffff">${GLYPH_INNER}</g>`,
    '</svg>\n',
  ].join('');
}

// ---------------- 光栅化（4×4 超采样） ----------------
const hex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
const G1 = hex(GRADIENT[0]);
const G2 = hex(GRADIENT[1]);
const lerp = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);

function pointInPoly(x, y, poly) {
  let inside = false;
  for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) {
    const [xi, yi] = poly[i];
    const [xj, yj] = poly[j];
    if ((yi > y) !== (yj > y) && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi) inside = !inside;
  }
  return inside;
}
function distToSeg(x, y, [ax, ay], [bx, by]) {
  const dx = bx - ax;
  const dy = by - ay;
  const t = Math.max(0, Math.min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)));
  return Math.hypot(x - (ax + t * dx), y - (ay + t * dy));
}
function distToPath(x, y, path, closed) {
  let d = Infinity;
  const n = closed ? path.length : path.length - 1;
  for (let i = 0; i < n; i++) d = Math.min(d, distToSeg(x, y, path[i], path[(i + 1) % path.length]));
  return d;
}
function inRoundedTile(x, y) {
  const cx = Math.max(TILE_RADIUS, Math.min(64 - TILE_RADIUS, x));
  const cy = Math.max(TILE_RADIUS, Math.min(64 - TILE_RADIUS, y));
  return Math.hypot(x - cx, y - cy) <= TILE_RADIUS;
}

// 64 网格坐标上的单点颜色（RGBA，A ∈ 0..1）
function sample(x, y, chevronStroke) {
  if (!inRoundedTile(x, y)) return [0, 0, 0, 0];
  let c = lerp(G1, G2, (x + y) / 128);
  for (const ch of [...CHEVRONS].reverse()) {
    if (distToPath(x, y, ch.points, false) <= chevronStroke / 2) c = lerp(c, [255, 255, 255], ch.opacity);
  }
  if (pointInPoly(x, y, TOP) || distToPath(x, y, TOP, true) <= TOP_STROKE / 2) c = [255, 255, 255];
  return [...c, 1];
}

/** 渲染 size×size RGBA 位图（PNG 行格式：每行前置 filter 字节 0） */
function rasterize(size) {
  const SS = 4;
  const k = 64 / size;
  const chevronStroke = size <= 24 ? CHEVRON_STROKE_SMALL : CHEVRON_STROKE;
  const raw = Buffer.alloc(size * (size * 4 + 1));
  for (let py = 0; py < size; py++) {
    const row = py * (size * 4 + 1);
    for (let px = 0; px < size; px++) {
      let r = 0, g = 0, b = 0, a = 0;
      for (let sy = 0; sy < SS; sy++) {
        for (let sx = 0; sx < SS; sx++) {
          const [cr, cg, cb, ca] = sample((px + (sx + 0.5) / SS) * k, (py + (sy + 0.5) / SS) * k, chevronStroke);
          r += cr * ca; g += cg * ca; b += cb * ca; a += ca;
        }
      }
      const o = row + 1 + px * 4;
      if (a > 0) {
        raw[o] = Math.round(r / a); raw[o + 1] = Math.round(g / a); raw[o + 2] = Math.round(b / a);
      }
      raw[o + 3] = Math.round((a / (SS * SS)) * 255);
    }
  }
  return raw;
}

const crcTable = Array.from({ length: 256 }, (_, n) => {
  let c = n;
  for (let i = 0; i < 8; i++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
  return c >>> 0;
});
function crc32(buf) {
  let c = 0xffffffff;
  for (const b of buf) c = crcTable[(c ^ b) & 0xff] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}
function chunk(type, data) {
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type), data]);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}

/** PNG（RGBA8） */
export function pngBuffer(size) {
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(size, 0);
  ihdr.writeUInt32BE(size, 4);
  ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk('IHDR', ihdr),
    chunk('IDAT', deflateSync(rasterize(size))),
    chunk('IEND', Buffer.alloc(0)),
  ]);
}

/** 多尺寸 ICO（PNG 条目，Vista+ 通用） */
export function icoBuffer(sizes = [16, 24, 32, 48, 64, 256]) {
  const pngs = sizes.map(pngBuffer);
  const header = Buffer.alloc(6 + 16 * sizes.length);
  header.writeUInt16LE(0, 0);
  header.writeUInt16LE(1, 2);
  header.writeUInt16LE(sizes.length, 4);
  let offset = header.length;
  sizes.forEach((s, i) => {
    const e = 6 + 16 * i;
    header[e] = s >= 256 ? 0 : s;
    header[e + 1] = s >= 256 ? 0 : s;
    header.writeUInt16LE(1, e + 4);
    header.writeUInt16LE(32, e + 6);
    header.writeUInt32LE(pngs[i].length, e + 8);
    header.writeUInt32LE(offset, e + 12);
    offset += pngs[i].length;
  });
  return Buffer.concat([header, ...pngs]);
}
