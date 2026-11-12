# engine-gui 首启向导 + 主题 — 00 决策记录

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-07 |
| 形态 | 短决策文档（improvements 主轮验收后的增量，行为面小；先例：engine-gui-vue 00-decisions） |
| 输入 | 用户：improvements 验收通过后追加——"是否需要对首次启动应用做一些配置向导？例如引擎位置、默认项目父目录、样式风格等，然后这里面我提到的设置没有的补上" |

## D-O1 首启向导（做）

- 触发：`settings.onboarded !== true`（新装机/清空 settings.json；存量用户一次实测标记后不再打扰）。
- 三步皆可跳过用默认：① 引擎位置（默认自动探测，探测结果显示）→ ② 默认项目父目录（预填平台默认）→ ③ 样式风格（卡片即时预览）。
- 完成一次 `PUT /api/settings {onboarded, theme, engineRoot?, defaultParentDir?}` 落盘；校验失败留在向导内可修正。
- 判定依据：exe 已走 CI 分发（client-latest），新机器零配置开箱体验是刚需。

## D-O2 样式风格（补齐缺口项）

- `theme: 'dark' | 'light'`，存 settings.json（与 engineRoot/defaultParentDir 同库同 PUT 校验：非枚举 400）。
- 实现链：CSS 变量双套（`:root` / `:root[data-theme='light']`，组件全部已用 var() 零改动）；
  index.html 内联脚本读 localStorage **免闪**应用 → store 以 settings.json 为权威校正 → 顶栏 ☾/☀ 快捷切换（即时应用+异步落盘）→ 设置页"样式风格"卡片区。
- mermaid 图主题跟随（DocsSection initialize 按 data-theme 取 default/dark，重渲换肤）。

## D-O3 刻意不做

- 主题自定义色板/更多预设（dark|light 够用，等真实诉求）
- 首启向导中强制任何一项（全可跳过——自动探测与平台默认本身即可用）

## 验证

- gui 14/14（新增 settings 双新键 e2e：默认值/非法值 400/合法写入保留既有键）
- 真机：settings 返回 theme/onboarded/parent；PUT 落盘且 engineRoot 保留
- 构建 ✓（Vite 30 模块）；Tauri 壳零变更
