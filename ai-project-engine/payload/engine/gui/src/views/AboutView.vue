<script setup>
// 关于页（frontend-design 2026-11-14）：品牌头 + 信息（客户端/引擎版本与运行方式）+ 开源（仓库/发布/反馈/MIT）。
// 版本号由 vite define 自 package.json 注入（__APP_VERSION__）；外链经壳内全局拦截走系统浏览器（D-C2）。
import { t } from '../i18n';
import { computed } from 'vue';
import { store } from '../store';

/* global __APP_VERSION__ */
const appVersion = typeof __APP_VERSION__ !== 'undefined' ? __APP_VERSION__ : '';

const REPO = 'https://github.com/xyztony999/ai-project-engine';

// 响应式读取（overview 异步回填后才可见——setup 期一次性捕获会恒为空，首版即踩）
const engineVer = computed(() => store.engine && store.engine.engineVersion);
const engineRoot = computed(() => store.engine && (store.engine.effectiveRoot || store.engine.root));
</script>

<template>
  <section id="view-about" class="view">
    <div class="about-head">
      <svg class="about-logo" viewBox="0 0 64 64" aria-hidden="true"><defs><linearGradient id="lg-about" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#3b6fd4"/><stop offset="1" stop-color="#7c5cd6"/></linearGradient></defs><rect width="64" height="64" rx="14" fill="url(#lg-about)"/><g color="#fff"><polygon points="32,12 51,22 32,32 13,22" fill="currentColor" stroke="currentColor" stroke-width="3" stroke-linejoin="round"/><polyline points="13,32 32,42 51,32" fill="none" stroke="currentColor" stroke-width="5" stroke-linecap="round" stroke-linejoin="round" opacity=".8"/><polyline points="13,42 32,52 51,42" fill="none" stroke="currentColor" stroke-width="5" stroke-linecap="round" stroke-linejoin="round" opacity=".55"/></g></svg>
      <div class="about-head-text">
        <h2>engine 工作台 <span class="about-ver">{{ appVersion }}</span></h2>
        <p class="muted">{{ t('gui.about.tagline') }}</p>
      </div>
    </div>

    <div class="detail-section">
      <h3>{{ t('gui.about.infoTitle') }}</h3>
      <div class="rp-kv">
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.clientVer') }}</span><span class="rp-kv-v mono">{{ appVersion }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.engineCli') }}</span><span class="rp-kv-v mono">{{ engineVer || '—' }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.engineRoot') }}</span><span class="rp-kv-v mono">{{ engineRoot || '—' }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.runtime') }}</span><span class="rp-kv-v">{{ t('gui.about.runtimeValue') }}</span></div>
      </div>
    </div>

    <div class="detail-section">
      <h3>{{ t('gui.about.openTitle') }}</h3>
      <div class="rp-kv">
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.repo') }}</span><span class="rp-kv-v"><a :href="REPO">{{ REPO.replace('https://', '') }}</a></span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.releases') }}</span><span class="rp-kv-v"><a :href="`${REPO}/releases`">{{ t('gui.about.releases') }}</a></span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.issues') }}</span><span class="rp-kv-v"><a :href="`${REPO}/issues`">{{ t('gui.about.issues') }}</a></span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.license') }}</span><span class="rp-kv-v">{{ t('gui.about.licenseValue') }}</span></div>
        <div class="rp-kv-row"><span class="rp-kv-k">{{ t('gui.about.manual') }}</span><span class="rp-kv-v">{{ t('gui.about.manualValue') }}</span></div>
      </div>
    </div>
  </section>
</template>
