// 原生能力桥：Tauri 壳内走系统目录选择对话框；浏览器版退回路径粘贴提示。
// 检测依据 __TAURI_INTERNALS__（Tauri 2 对所有加载页面注入，含 http 远程页）。
// （历史注：WinUI3 网页壳的三态桥接（__ENGINE_SHELL__ 探测/bridgeCall/onShellCommand/setTitle）已随
//   全原生客户端（engine/gui-winui D-WN-1/D-WN-8）移除——原生壳内不再承载本页面，桥无消费者。）
export const isTauri = typeof window !== 'undefined' && '__TAURI_INTERNALS__' in window;

// 返回 { native: false } —— 非桌面壳或对话框调用失败（调用方给粘贴提示）
// 返回 { native: true, path } —— path 为 string（已选目录）或 null（用户取消）
export async function pickDirectory(title) {
  if (!isTauri) return { native: false };
  try {
    const { open } = await import('@tauri-apps/plugin-dialog');
    const r = await open({ directory: true, multiple: false, title });
    return { native: true, path: typeof r === 'string' ? r : null };
  } catch (e) {
    console.warn('[native] 目录选择对话框调用失败:', e);
    return { native: false, error: true };
  }
}

// 外链交系统默认浏览器/处理程序——绝不在 WebView 内就地导航顶掉应用（真客户端化 D-C2）。
// 桌面壳走 opener 插件（capabilities opener:default）；浏览器版退回新标签。
export async function openExternal(url) {
  if (!isTauri) {
    window.open(url, '_blank', 'noopener');
    return;
  }
  try {
    const { openUrl } = await import('@tauri-apps/plugin-opener');
    await openUrl(url);
  } catch (e) {
    console.warn('[native] 系统浏览器打开失败:', e);
  }
}
