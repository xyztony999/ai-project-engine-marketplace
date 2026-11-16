'use strict';
// Vite 构建/开发配置（engine-gui-vue 00-decisions D-1）
// dev: vite :5173，/api 与 /vendor 代理到本机 server（47730）
// build: 产出 www-dist/（server.js 静态服务；未构建时 server 返回降级提示页）
const { defineConfig } = require('vite');
const vue = require('@vitejs/plugin-vue');

const BACKEND = process.env.ENGINE_GUI_PORT || 47730;

module.exports = defineConfig({
  plugins: [vue()],
  // 客户端版本号注入（关于页展示）：取 package.json version，构建期字面替换
  define: { __APP_VERSION__: JSON.stringify(require('./package.json').version) },
  build: {
    outDir: 'www-dist',
    emptyOutDir: true,
    // /vendor/* 是运行时 URL（server 从 node_modules 服务，dev 由 proxy 转发）——构建期外置
    rollupOptions: { external: (id) => id.startsWith('/vendor/') },
  },
  server: {
    port: 5173,
    proxy: {
      '/api': `http://127.0.0.1:${BACKEND}`,
      '/vendor': `http://127.0.0.1:${BACKEND}`,
    },
  },
});
