# NOTICE — engine/doc-center/ 第三方文件说明

本目录内含以下第三方库的浏览器构建原件（vendored，随 2026-11-09 老版文档中心复活自历史版本导出）。这些文件**不适用**本仓库的 MIT 许可证，各自遵循其上游许可证：

| 文件 | 库 | 许可证 | 版本 |
|------|-----|--------|------|
| `marked.min.js` | [marked](https://github.com/markedjs/marked) | MIT | 历史原件（未标注版本） |
| `mermaid.min.js` | [mermaid](https://github.com/mermaid-js/mermaid) | MIT | 11.15.0 |
| `highlight.js`、`github.min.css` | [highlight.js](https://github.com/highlightjs/highlight.js) | BSD-3-Clause | 历史原件（未标注版本） |

其余文件（`doc-center.html`、`server.js`、`package.json`、`defaults/`、`NOTICE.md`）为本仓库自有资产，随仓库 MIT 许可证分发。

这些 vendored 文件仅服务于老版文档中心独立页的浏览器端渲染；工作台自身的 Markdown/mermaid 渲染依赖经 npm 声明（见 `engine/gui/package.json`），不使用本目录原件。
