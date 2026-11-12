import { createApp } from 'vue';
import App from './App.vue';
// 开源字体（OFL，随客户端打包离线可用；版权决策 D-P1）：Noto Sans SC 主字体 + JetBrains Mono 等宽
import '@fontsource/noto-sans-sc/400.css';
import '@fontsource/noto-sans-sc/700.css';
import '@fontsource/jetbrains-mono/400.css';
import './styles.css';
import { setLang } from './i18n';
import { cachedLang } from './store';
// 语言启动免闪：localStorage 缓存先行（settings 异步合流以远端为准，engine-i18n D-I2）
const cached = cachedLang();
if (cached) setLang(cached);

createApp(App).mount('#app');
