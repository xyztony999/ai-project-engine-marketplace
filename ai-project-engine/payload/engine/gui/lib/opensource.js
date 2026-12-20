'use strict';
// 开源自动识别（engine-gui-project-opensource D-OS-2）：纯函数 detectOpenSource(absRoot)。
// 只看项目根目录：package.json 的 license 字段 + 许可证文件名与大小；不递归、不读正文；
// 永不抛错（任何读取/解析失败按无信号处理）。返回值 { isOpen, source, detail }。

const fs = require('node:fs');
const path = require('node:path');

// 闭源词表（六个词；比较前统一去首尾空白并转大写）
const CLOSED_WORDS = new Set(['UNLICENSED', 'NONE', 'PROPRIETARY', 'COMMERCIAL', 'CLOSED', 'ALL RIGHTS RESERVED']);
// 许可证文件名：词干与扩展名的固定求值次序（结果不随目录读取顺序变）
const LICENSE_STEMS = ['license', 'licence', 'copying'];
const LICENSE_EXTS = ['', '.md', '.markdown', '.txt', '.rst'];
const MAX_PKG_BYTES = 1024 * 1024;

function noSignal() {
  return { isOpen: false, source: null, detail: null };
}

// 读根目录 package.json：不存在 / 非文件 / 超过 1 MB / 解析失败 / 不是对象 → null
function readPackageJson(root) {
  const file = path.join(root, 'package.json');
  let st;
  try { st = fs.statSync(file); } catch { return null; }
  if (!st.isFile() || st.size > MAX_PKG_BYTES) return null;
  let text;
  try { text = fs.readFileSync(file, 'utf8'); } catch { return null; }
  // 去 BOM（Windows 上部分编辑器写出的 JSON 带 U+FEFF；不去掉会解析失败被当成无信号）
  try {
    const parsed = JSON.parse(text.replace(/^\uFEFF/, ''));
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return null;
    return parsed;
  } catch {
    return null;
  }
}

// 根目录里符合许可证清单的常规文件（非空、非目录），返回磁盘上的真实文件名
function findLicenseFile(root) {
  let names;
  try { names = fs.readdirSync(root); } catch { return null; }
  names.sort();
  for (const stem of LICENSE_STEMS) {
    for (const ext of LICENSE_EXTS) {
      const target = stem + ext;
      const matches = names.filter((n) => n.toLowerCase() === target);
      for (const name of matches) {
        let st;
        try { st = fs.statSync(path.join(root, name)); } catch { continue; }
        if (st.isFile() && st.size > 0) return name;
      }
    }
  }
  return null;
}

function detectOpenSource(absRoot) {
  try {
    if (typeof absRoot !== 'string' || !absRoot.trim()) return noSignal();
    const root = path.resolve(absRoot);
    const pkg = readPackageJson(root);
    const licenseRaw = pkg && typeof pkg.license === 'string' ? pkg.license : null;

    // 1. package.json 明确声明闭源（盖过根目录的许可证文件）
    if (licenseRaw !== null && CLOSED_WORDS.has(licenseRaw.trim().toUpperCase())) return noSignal();

    // 2. 根目录有许可证文件
    const licFile = findLicenseFile(root);
    if (licFile) return { isOpen: true, source: 'license-file', detail: licFile };

    // 3. package.json 写了开源许可证（非空、非闭源词、不以 SEE LICENSE IN 开头）
    if (licenseRaw !== null) {
      const trimmed = licenseRaw.trim();
      if (trimmed && !trimmed.toUpperCase().startsWith('SEE LICENSE IN')) {
        return { isOpen: true, source: 'package-json', detail: licenseRaw };
      }
    }

    // 4. 其余情况：无信号
    return noSignal();
  } catch {
    return noSignal();
  }
}

module.exports = { detectOpenSource, CLOSED_WORDS, LICENSE_STEMS, LICENSE_EXTS };
