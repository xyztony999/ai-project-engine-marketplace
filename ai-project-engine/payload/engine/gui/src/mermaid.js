// mermaid 渲染共享（engine-gui-domains 06 FR-V8：领域视图依赖图；文档区沿用 DocsSection 内置管线）
// 失败一律返回 null（调用方降级为文本形态，不阻塞面板）。
// 渲染串行互斥：mermaid 全局实例并发 render 会互相失败（域间图+对象图连点场景），排队逐个执行。
let mod = null;
let initializedTheme = null;
let chain = Promise.resolve();

export async function getMermaid() {
  if (!mod) {
    try { mod = await import('/vendor/mermaid/mermaid.esm.min.mjs'); } catch { return null; }
  }
  return mod.default || null;
}

export function renderSvg(code, theme) {
  const run = async () => {
    const mermaid = await getMermaid();
    if (!mermaid) return null;
    try {
      if (initializedTheme !== theme) {
        mermaid.initialize({ startOnLoad: false, theme: theme === 'light' ? 'default' : 'dark', securityLevel: 'strict' });
        initializedTheme = theme;
      }
      const { svg } = await mermaid.render(`mmd-${Date.now()}-${Math.floor(Math.random() * 1e5)}`, code);
      return svg;
    } catch {
      return null;
    }
  };
  chain = chain.then(run, run);
  return chain;
}

export function currentTheme() {
  return document.documentElement.getAttribute('data-theme') === 'light' ? 'light' : 'dark';
}
