'use strict';
// copy-tree.js — 目录递归复制（排除构建产物；pack/dsh-skill 共用，避免 pack ↔ dsh-skill 循环依赖）
const fs = require('node:fs');
const path = require('node:path');

// target=Rust 构建产物（src-tauri/target，本地 pack 误打入会达 GB 级；CI 源码 checkout 无此目录但本地打包必须排除）
const EXCLUDE_DIRS = new Set(['node_modules', '.git', '.mimosa', 'dist', 'target']);

function copyTree(srcAbs, dstAbs) {
  const st = fs.lstatSync(srcAbs);
  if (st.isSymbolicLink()) {
    fs.copyFileSync(srcAbs, dstAbs); // 链接本体无意义，跳过内容
    return 1;
  }
  if (st.isFile()) {
    fs.mkdirSync(path.dirname(dstAbs), { recursive: true });
    fs.copyFileSync(srcAbs, dstAbs);
    return 1;
  }
  let count = 0;
  fs.mkdirSync(dstAbs, { recursive: true });
  for (const ent of fs.readdirSync(srcAbs, { withFileTypes: true })) {
    if (EXCLUDE_DIRS.has(ent.name)) continue;
    count += copyTree(path.join(srcAbs, ent.name), path.join(dstAbs, ent.name));
  }
  return count;
}

module.exports = { copyTree, EXCLUDE_DIRS };
