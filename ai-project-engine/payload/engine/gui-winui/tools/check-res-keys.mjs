// 双语串表校验 v2（P6，D-P6-6；15-design-p6.md §4.7 的 14 条规则）：
//   R1 键集严格相等（原脚本纪律随迁，D-WN-5.1）
//   R2 值必须是非空字符串（类型不是 string 即失败；空白字面值如 Common.WideSpace 的 U+3000/半角空格是合法值，不 trim）
//   R3 占位符：每键 zh/en 的 {nN} 集合相等；序号从 1 起连续；不得含其它命名占位（{{ 或 {字母开头}；{1,31} 这类数字开头是正则量词，不算）
//   R4 en 纯净度：不得含 CJK（白名单 PageSettings.LangTitle、PageSettings.LangZh）；不得含全角/CJK 标点（零白名单）
//   R5 zh 逐字：每键 zh 值必须能在冻结的 Vue 字典快照 tools/vue-lang-baseline/zh-CN.mjs 的值集合里找到（HTML 实体反转义后比），或列在 ZH_NATIVE_ONLY（附出处）
//   R6 en 来源：en 值 = 「zh 同值的 Vue 键」快照 en.mjs 值之一，或列在 EN_OVERRIDES（附理由）；zh 原生独有的键 en 自由（同属白名单，设计 §4.7 R6）
//   R7 引用完备：工程内（排除 bin/obj/tools）全部键字面量（S("…")、GetString("…")、GetStringIn(…,"…")、TitleKey/PillKey 等键字段）都在串表里
//   R8 零死键：每个键至少被引用一次，或在 RESERVED 白名单（注明期次）
//   R9 代码硬编码：.cs 注释外字符串字面量含 CJK/全角标点，且所在行不是 Log( 调用、行尾也没有 // i18n-ignore: <理由> → 失败；.xaml 注释外含 CJK/全角标点 → 失败
//   R10 值内不得有「换行后跟空格/制表」（\n[ \t]+）
//   R11 值内控制字符只允许 \n；禁止 \r
//   R12 重复键检测（JSON.parse 对重复键静默取最后一个）
//   R13 文件形态：顶层是平铺对象（值全为字符串）；UTF-8 无 BOM；两文件都存在
//   R14 术语锁定：en 值不得含 §3.1 的禁用写法（豁免写进 TERM_EXEMPT，键名 + 理由）
// 依赖登记（15-design-p6.md §4.7）：R5、R6 原先读 engine/gui/src/lang/{zh-CN,en}.mjs；Vue 浏览器客户端
// 于 2026-12-25 退役时按该文 §12 R-13 改为读固化快照 tools/vue-lang-baseline/{zh-CN,en}.mjs（不再引用旧客户端源码）。
// 用法：node tools/check-res-keys.mjs   （退出码 0=通过；任一条失败 exit 1 并打印规则号与条目）
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const projRoot = join(here, '..'); // engine/gui-winui/tools → engine/gui-winui
const files = {
  'zh-CN': join(projRoot, 'Strings', 'zh-CN', 'Resources.json'),
  'en-US': join(projRoot, 'Strings', 'en-US', 'Resources.json'),
};
const failures = [];
const fail = (rule, msg) => failures.push(`[${rule}] ${msg}`);

// ---------- R13 文件形态 ----------
for (const [lang, file] of Object.entries(files)) {
  if (!existsSync(file)) { fail('R13', `${lang} 串表不存在: ${file}`); }
}
let zhTable = {}, enTable = {};
try {
  for (const [lang, file] of Object.entries(files)) {
    const raw = readFileSync(file, 'utf8');
    if (raw.charCodeAt(0) !== 0x7b) fail('R13', `${lang} 串表带 BOM（首字节不是 {）`);
    const parsed = JSON.parse(raw);
    if (typeof parsed !== 'object' || parsed === null || Array.isArray(parsed)) fail('R13', `${lang} 顶层不是对象`);
    for (const [k, v] of Object.entries(parsed)) {
      if (typeof v !== 'string') fail('R13', `${lang} 值不是字符串: ${k}`);
    }
    if (lang === 'zh-CN') zhTable = parsed; else enTable = parsed;
  }
} catch (e) { fail('R13', `串表解析失败: ${e.message}`); }

// R12 重复键（JSON.parse 静默取最后一个，用原文行扫描查重）
for (const [lang, file] of Object.entries(files)) {
  const seen = new Map();
  const raw = readFileSync(file, 'utf8').split(/\r?\n/);
  raw.forEach((line, idx) => {
    const m = line.match(/^"((?:[^"\\]|\\.)*)"\s*:/);
    if (m) { seen.set(m[1], (seen.get(m[1]) ?? 0) + 1); }
  });
  for (const [k, n] of seen) if (n > 1) fail('R12', `${lang} 重复键 ${k}（${n} 次，行 ${[...raw.entries()].filter(([, l]) => l.includes(`"${k}"`)).map(([i]) => i + 1).join(',')}）`);
}

// ---------- R1 键集 ----------
const zhKeys = new Set(Object.keys(zhTable));
const enKeys = new Set(Object.keys(enTable));
for (const k of zhKeys) if (!enKeys.has(k)) fail('R1', `en-US 缺键: ${k}`);
for (const k of enKeys) if (!zhKeys.has(k)) fail('R1', `zh-CN 缺键: ${k}`);

// ---------- R2 非空字符串 ----------
for (const [lang, table] of [['zh-CN', zhTable], ['en-US', enTable]]) {
  for (const [k, v] of Object.entries(table)) {
    if (typeof v !== 'string' || v.length === 0) fail('R2', `${lang} 空值/非字符串: ${k}`);
  }
}

// ---------- R3 占位符 ----------
const NPH = (s) => [...s.matchAll(/\{([^{}]*)\}/g)].map((m) => m[1])
  .filter((inner) => !/^\d/.test(inner)); // 数字开头 = 正则量词，不算占位符
for (const k of zhKeys) {
  const zh = String(zhTable[k] ?? ''), en = String(enTable[k] ?? '');
  const badZh = NPH(zh).filter((x) => !/^n\d+$/.test(x));
  const badEn = NPH(en).filter((x) => !/^n\d+$/.test(x));
  if (badZh.length) fail('R3', `zh 含非 {nN} 占位符 ${k}: ${badZh.join(', ')}`);
  if (badEn.length) fail('R3', `en 含非 {nN} 占位符 ${k}: ${badEn.join(', ')}`);
  const nums = (s) => [...s.matchAll(/\{n(\d+)\}/g)].map((m) => Number(m[1])).sort((a, b) => a - b);
  const zn = nums(zh), enn = nums(en);
  const same = zn.length === enn.length && zn.every((x, i) => x === enn[i]);
  if (!same) fail('R3', `zh/en 占位符集合不一致 ${k}: zh={${zn}} en={${enn}}`);
  const expect = zn.map((_, i) => i + 1);
  if (zn.length && !(zn.every((x, i) => x === expect[i]))) fail('R3', `占位符序号不从 1 连续 ${k}: {${zn}}`);
  if (zh.includes('{{') || en.includes('{{')) fail('R3', `含 {{ 字面: ${k}`);
}

// ---------- R4 en 纯净度 ----------
const R4_CJK_WHITELIST = new Set(['PageSettings.LangTitle', 'PageSettings.LangZh']); // 双语标题 / 语言自名
const CJK = /[\u4e00-\u9fff]/;
const FULLWIDTH = /[\u3000-\u303f\uff01-\uff60]/;
for (const [k, v] of Object.entries(enTable)) {
  if (CJK.test(v) && !R4_CJK_WHITELIST.has(k)) fail('R4', `en 含 CJK: ${k} (${v.slice(0, 30)})`);
  if (FULLWIDTH.test(v)) fail('R4', `en 含全角/CJK 标点: ${k}`);
}

// ---------- R10/R11 值内形态 ----------
for (const [lang, table] of [['zh-CN', zhTable], ['en-US', enTable]]) {
  for (const [k, v] of Object.entries(table)) {
    if (/\n[ \t]+/.test(v)) fail('R10', `${lang} 值内有「换行+缩进」: ${k}`);
    // R11：控制字符只允许 \n（\r 与其它 C0 控制字符禁止）
    for (const ch of v) {
      const cp = ch.codePointAt(0);
      if (cp < 0x20 && cp !== 0x0a) { fail('R11', `${lang} 值含控制字符 U+${cp.toString(16)}: ${k}`); break; }
    }
  }
}

// ---------- R5/R6 与冻结的 Vue 字典快照对账 ----------
const VUE_DIR = join(projRoot, 'tools', 'vue-lang-baseline');
let vueOk = false, vueZh = {}, vueEn = {};
try {
  const zhMod = await import(pathToFileURL(join(VUE_DIR, 'zh-CN.mjs')).href);
  const enMod = await import(pathToFileURL(join(VUE_DIR, 'en.mjs')).href);
  vueZh = zhMod.default ?? {}; vueEn = enMod.default ?? {};
  vueOk = true;
} catch (e) { fail('R5', `Vue 字典读取失败（R5/R6 跳过逐值对账，仍按白名单检查）: ${e.message}`); }

const unescapeHtml = (s) => s
  .replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"')
  .replace(/&#39;/g, "'").replace(/&apos;/g, "'").replace(/&amp;/g, '&');

// zh 原生独有白名单（zh 值在 zh-CN.mjs 值集合里找不到的键；每条附出处）
const ZH_NATIVE_ONLY = {
  // P1 壳启动态（原生独有）
  'Shell.BootStarting': '壳启动态（原生独有，P1）',
  'Shell.BootFailed': '壳启动失败态（原生独有，P1）',
  'Shell.BtnRetry': '壳错误态重试钮（原生独有，P1）',
  'Shell.BtnExit': '壳错误态退出钮（原生独有，P1）',
  // P1 原生新键 / IA 微调 / 硬编码搬运（02-impl-pages.md §10.1、:110）
  'PageList.LoadFailed': 'P1 原生新键（02-impl-pages.md §10.1）',
  'PageList.Empty': 'IA 微调（02-impl-pages.md:110）',
  'PageAdd.RootLabel': 'AddView.vue 模板硬编码搬运（P1）',
  'PageAdd.RootPlaceholder': 'AddView.vue 模板硬编码搬运（P1）',
  'PageAdd.RootRequired': 'AddView.vue 脚本硬编码搬运（P1）',
  'PageAdd.NoteLabel': 'AddView.vue 模板硬编码搬运（P1）',
  'PageAdd.AddFailed': 'AddView.vue 脚本硬编码搬运（P1）',
  // P2 自建键（窗口标题格式 / 无字典源）
  'PageDetail.WindowTitle': '窗口标题格式键（P2 自建，App.vue:33 句式）',
  'PageDetail.ReactivateBtn': 'DetailView.vue 模板硬编码（DetailView.vue:138）',
  'PageDetail.LoadFailed': '自写兜底句（11-design-p2.md §2.3）',
  'Common.RequestFailed': '自写兜底句（11-design-p2.md §2.3）',
  // P2 报告/流水线格式键（底稿无同名键）
  'Ops.ReportTitle': '报告标题格式键（P2 自建）',
  'Pipeline.StageTip': '阶段提示格式键（P2 自建）',
  // P3 自建键
  'Docs.SaveFailed': '自写兜底句（12-design-p3.md §4）',
  'Docs.RenderFailed': '自写兜底句（渲染失败态，22-impl-p3.md §13 验收问题一）',
  // P4 自建键
  'Domains.LoadFailed': '自写兜底句（13-design-p4.md §4）',
  'Domains.RibTip': '肋卡提示格式键（P4 自写）',
  'Domains.RibTipNoDesc': '肋卡提示格式键（P4 自写）',
  'Domains.ChildRelation': '子实体关联前缀（P4 自写）',
  // P5 自建键
  'PageStacks.LoadFailed': '自写兜底句（14-design-p5.md §2.10）',
  'PageStacks.EnvChip': '环境变量芯片格式键（P5 自写）',
  'StackDetail.LoadFailed': '自写兜底句（14-design-p5.md §2.10）',
  'Wizard.CreateFailed': '自写兜底句（14-design-p5.md §2.10）',
  'StackWiz.PathPreview': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackWiz.ManifestKey': '预览键名（值=文件名 profile.yaml，P5 自写）',
  'StackWiz.ManifestValue': 'manifest 预览格式键（P5 自写）',
  'StackWiz.AssetTemplatesValue': '资产模板预览格式键（P5 自写）',
  'AddWiz.NamePlaceholder': 'P5 按 15-design-p6.md §4.6 表 D 用 e.g. demo-app 句式（zh 如 demo-app）',
  'AddWiz.ParentPlaceholder': '创建位置占位符（P5 自写，同 PageAdd.RootPlaceholder 句式）',
  // P5 模板硬编码搬运 / P6 改动
  'PageAdd.HeadDesc': 'AddView.vue:53 模板硬编码搬运（P5；P6 en 按术语 #35 改）',
  'PageAdd.ModeBandLabel': 'AddView.vue:57 aria-label 硬编码搬运（P5）',
  'AddWiz.Step2Body': '底稿「换行+缩进」P6 归一为单空格（15-design-p6.md §4.6-A2，登记为与底稿的差异）',
  // P6 新键（§4.3）
  'Common.Paren': 'P6 新键（15-design-p6.md §4.3）',
  'Common.SentenceEnd': 'P6 新键（15-design-p6.md §4.3）',
  'Common.ListSeparator': 'P6 新键（15-design-p6.md §4.3）',
  'Common.SemicolonSeparator': 'P6 新键（15-design-p6.md §4.3）',
  'Common.Colon': 'P6 新键（15-design-p6.md §4.3）',
  'Common.WideSpace': 'P6 新键（15-design-p6.md §4.3）',
  'Common.ApiMissingProject': 'P6 新键（15-design-p6.md §4.3）',
  'Common.ApiMissingField': 'P6 新键（15-design-p6.md §4.3）',
  'Common.ApiNotJson': 'P6 新键（15-design-p6.md §4.3）',
  'Common.ApiParseFailed': 'P6 新键（15-design-p6.md §4.3）',
  // engine-gui-update-check（00-decisions D-UC-7：16 条版本检查与启动失败缺引擎文案；Vue 客户端已退役，全部原生独有）
  'PageAbout.UpdateTitle': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.ClientLatest': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.EngineLatest': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.CheckBtn': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.Checking': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.ClientUpToDate': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.ClientNewAvailable': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.EngineUpToDate': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.EngineBehind': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.UpdateUnavailable': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.EngineVersionUnknown': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'PageAbout.UpdateDownload': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'Shell.UpdateAvailable': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'Shell.EngineBehind': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'Shell.ViewAbout': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  'Shell.BootFailedNoEngine': 'engine-gui-update-check 00-decisions D-UC-7（原生独有；Vue 客户端已退役）',
  // 应用内下载安装包（2026-12-21 增量；原生独有，Vue 没有对应能力）
  'PageAbout.DownloadInstaller': '应用内下载安装包（2026-12-21 增量，原生独有；Vue 客户端已退役）',
  'PageAbout.Downloading': '应用内下载安装包（2026-12-21 增量，原生独有；Vue 客户端已退役）',
  'PageAbout.DownloadedExe': '应用内下载安装包（2026-12-21 增量，原生独有；Vue 客户端已退役）',
  'PageAbout.DownloadedZip': '应用内下载安装包（2026-12-21 增量，原生独有；Vue 客户端已退役）',
  'PageAbout.DownloadFailed': '应用内下载安装包（2026-12-21 增量，原生独有；Vue 客户端已退役）',
  'PageAbout.DownloadCanceled': '应用内下载安装包（2026-12-21 增量，原生独有；Vue 客户端已退役）',
  // engine-stack-market（00-decisions D-SM-15：62 新 + 7 改中的 61 新原生独有键与 6 条改值键；Vue 客户端已退役；
  //   PageStacks.MarketRefresh 的 zh 值「刷新」与快照 gui.dom.refresh 同值且 en 同为 Refresh，走 R6 不列白名单）
  'PageStacks.Empty': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.GuideSub': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackWiz.NameHint': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'AddWiz.BundledStack': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'AddWiz.CatalogEmpty': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'AddWiz.CatalogFailed': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'AddWiz.LegacyStack': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.TabInstalled': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  // 2026-12-26 /fix：安装全部官方栈（一键迁移旧版内置/批量安装官方栈；原生独有）
  'PageStacks.InstallAllBtn': '2026-12-26 /fix 批量安装官方栈（原生独有；Vue 客户端已退役）',
  'PageStacks.InstallAllRunning': '2026-12-26 /fix 批量安装官方栈（原生独有；Vue 客户端已退役）',
  'PageStacks.InstallAllDone': '2026-12-26 /fix 批量安装官方栈（原生独有；Vue 客户端已退役）',
  'PageStacks.InstallAllNone': '2026-12-26 /fix 批量安装官方栈（原生独有；Vue 客户端已退役）',
  'PageStacks.InstallAllPartial': '2026-12-26 /fix 批量安装官方栈（原生独有；Vue 客户端已退役）',
  'PageStacks.TabMarket': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MarketSearchPlaceholder': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MarketLayerAll': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MarketEmpty': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MarketNoResults': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MarketFailed': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MissingTitle': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MissingRow': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.MissingInstallBtn': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.VersionChip': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.AuthorChip': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.SourceOfficial': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.SourceCommunity': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.SourceLocal': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.SourceLegacy': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.InstallBtn': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.UpdateBtn': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.Installing': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.Updating': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.InstalledChip': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.InstalledToast': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.UpdateToast': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.UpdateToastInUse': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageStacks.ActionFailed': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveBtn': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveTitle': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveConfirmOfficial': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveConfirmLocal': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveToast': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveBlockedMsg': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveBlockedHint': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.RemoveFailed': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackDetail.ReadOnlyHint': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'Activate.OriginLibrary': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'Activate.MissingStacks': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'Activate.MissingInstallBtn': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageDetail.MissingStacks': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageDetail.MissingInstallBtn': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageDetail.MissingMarketLink': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'PageList.MissingStacksChip': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.WindowTitle': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Back': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Missing': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.BackToList': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Author': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Maintainers': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Source': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.OpenRepo': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Version': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.MinEngine': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Description': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.NoDescription': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.FilesTitle': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.InstalledNote': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.Incompatible': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.PreviewFailed': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.LoadFailed': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.PickFile': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
  'StackMarket.GuideTitle': 'engine-stack-market 00-decisions D-SM-15（原生独有；Vue 客户端已退役）',
};

// en 覆写白名单（zh 能映射到 Vue 键、但 en 按设计不逐字的键；每条附理由）
const EN_OVERRIDES = {
  'PageList.ActiveLabel': 'en 尾空格由代码补（ProjectListViewModel 芯片拼接；15-design-p6.md §4.1）',
  'Onboard.AutoDetectLoc': '底稿缺陷：与前一键直拼后缺空格，P6 补前导空格（15-design-p6.md §4.2 #11）',
  'AddWiz.SkeletonValue': '底稿 {{name}} → {n1}（15-design-p6.md §4.6-A1）',
  'History.ActionOff': '底稿 Off → Remove activation（术语 #7；15-design-p6.md §4.6-A3）',
  'Activate.OffToast': '底稿 Deactivated → Back to not activated（术语 #5；§4.6-A4）',
  'AddWiz.ActivateNone': '底稿 left inactive → not activated（术语 #5；§4.6-A5）',
  'StackDetail.NoUsedByHint': '底稿 activation area → activation section（术语 #29；§4.6-A6）',
};

if (vueOk) {
  // 值 → Vue 键 索引（反转义后比）
  const zhByValue = new Map(), enByValue = new Map();
  for (const [vk, vv] of Object.entries(vueZh)) {
    const u = unescapeHtml(String(vv));
    if (!zhByValue.has(u)) zhByValue.set(u, []);
    zhByValue.get(u).push(vk);
  }
  for (const [vk, vv] of Object.entries(vueEn)) {
    const u = unescapeHtml(String(vv));
    if (!enByValue.has(u)) enByValue.set(u, new Set());
    enByValue.get(u).add(vk);
  }
  for (const k of zhKeys) {
    const zh = String(zhTable[k] ?? '');
    const nativeOnly = !zhByValue.has(zh);
    if (nativeOnly) {
      if (!(k in ZH_NATIVE_ONLY)) fail('R5', `zh 值在 Vue 字典里找不到且未列 ZH_NATIVE_ONLY: ${k} (${zh.slice(0, 30)})`);
      continue; // zh 原生独有 → R6 en 自由（设计 §4.7 R6）
    }
    const vueKeys = zhByValue.get(zh);
    const en = String(enTable[k] ?? '');
    const okEn = vueKeys.some((vk) => unescapeHtml(String(vueEn[vk] ?? '')) === en);
    if (!okEn && !(k in EN_OVERRIDES)) {
      fail('R6', `en 与底稿不一致且未列 EN_OVERRIDES: ${k} (zh 同值键: ${vueKeys.join(',')}; en=${JSON.stringify(en.slice(0, 40))})`);
    }
    if (!(k in ZH_NATIVE_ONLY) && nativeOnly === false && vueKeys.length === 0) fail('R5', `unreachable ${k}`);
  }
  // ZH_NATIVE_ONLY 里已能映射的条目 = 白名单冗余（提示不失败）
  for (const k of Object.keys(ZH_NATIVE_ONLY)) {
    if (zhByValue.has(String(zhTable[k] ?? ''))) fail('R5', `ZH_NATIVE_ONLY 冗余（zh 值在 Vue 字典里找得到）: ${k}`);
  }
} else {
  for (const k of Object.keys(ZH_NATIVE_ONLY)) if (!(k in zhTable) && !(k in enTable)) { /* 白名单含已删键不报错 */ }
}

// ---------- 代码扫描（R7/R8/R9 共用） ----------
function walk(dir, out = []) {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    const st = statSync(p);
    if (st.isDirectory()) {
      if (name === 'bin' || name === 'obj' || name === 'tools') continue;
      walk(p, out);
    } else if (/\.(cs|xaml)$/.test(name)) out.push(p);
  }
  return out;
}
const codeFiles = walk(projRoot);
// 剥注释后的「代码文本」集合（R9 用逐文件结果；R7/R8 用拼接后的字面量集合）
const perFileKept = new Map();
const literalsPerFile = new Map();
for (const file of codeFiles) {
  const src = readFileSync(file, 'utf8');
  const isXaml = file.endsWith('.xaml');
  const lines = src.split(/\r?\n/);
  const kept = [];
  let inBlock = false;
  const lits = [];
  for (let li = 0; li < lines.length; li++) {
    const raw = lines[li];
    let out = '', j = 0, inStr = false, verbatim = false, inChr = false;
    while (j < raw.length) {
      if (inBlock) {
        const end = isXaml ? '-->' : '*/';
        const idx = raw.indexOf(end, j);
        if (idx === -1) j = raw.length; else { j = idx + end.length; inBlock = false; }
        continue;
      }
      const ch = raw[j];
      if (inStr) {
        if (verbatim) {
          if (ch === '"' && raw[j + 1] === '"') { out += '""'; j += 2; continue; }
          if (ch === '"') { inStr = false; j++; continue; }
          out += ch; j++; continue;
        }
        if (ch === '\\') { out += raw.slice(j, j + 2); j += 2; continue; }
        if (ch === '"') { out += ch; inStr = false; j++; continue; }
        out += ch; j++; continue;
      }
      if (inChr) {
        if (ch === '\\') { out += raw.slice(j, j + 2); j += 2; continue; }
        if (ch === "'") { out += ch; inChr = false; j++; continue; }
        out += ch; j++; continue;
      }
      if (!isXaml && ch === '/' && raw[j + 1] === '/') break;
      if (!isXaml && ch === '/' && raw[j + 1] === '*') { inBlock = true; j += 2; continue; }
      if (isXaml && raw.startsWith('<!--', j)) { inBlock = true; j += 4; continue; }
      if (!isXaml && ch === '@' && raw[j + 1] === '"') { out += '""'; inStr = true; verbatim = true; j += 2; continue; }
      if (ch === '"') { out += ch; inStr = true; j++; continue; }
      if (ch === "'") { out += ch; inChr = true; j++; continue; }
      out += ch; j++;
    }
    kept.push({ line: li + 1, text: out, raw });
    // 字符串字面量提取（注释外）
    let m;
    const re = /"((?:[^"\\]|\\.)*)"/g;
    while ((m = re.exec(out)) !== null) lits.push({ text: m[1], line: li + 1 });
  }
  const rel = relative(projRoot, file).replace(/\\/g, '/');
  perFileKept.set(rel, kept);
  literalsPerFile.set(rel, lits);
}

// ---------- R7/R8 键引用 ----------
const usedKeys = new Set();
const KEY_RE = new Set();
const KEY_PREFIX = /^(Shell|Common|PageList|PageAdd|PageSettings|PageAbout|Onboard|Wizard|PageDetail|Ops|Activate|History|Pipeline|Modules|Report|Confirm|Docs|Domains|PageStacks|StackDetail|StackMarket|StackWiz|AddWiz)\.[A-Za-z0-9_]+$/;
for (const [rel, lits] of literalsPerFile) {
  const src = perFileKept.get(rel).map((k) => k.text).join('\n');
  // ① 显式取串/键字段
  for (const m of src.matchAll(/S\("([^"]+)"/g)) KEY_RE.add(m[1]);
  for (const m of src.matchAll(/GetString\("([^"]+)"/g)) KEY_RE.add(m[1]);
  for (const m of src.matchAll(/GetStringIn\([^,]+,\s*"([^"]+)"/g)) KEY_RE.add(m[1]);
  for (const m of src.matchAll(/(?:TitleKey|PillKey|EmptyStateKey|TextKey|SubKey|ErrorKey)\s*=\s*"([^"]+)"/g)) KEY_RE.add(m[1]);
  // ② 三元/位置参数等表达式里的键形字面量（dotted，串表前缀开头）
  for (const { text } of lits) if (KEY_PREFIX.test(text)) KEY_RE.add(text);
}
for (const k of KEY_RE) {
  usedKeys.add(k);
  if (!zhKeys.has(k)) fail('R7', `代码引用的键不在串表: ${k}`);
}

// RESERVED 白名单（R8：留给后续期的键须注明期次；当前为空——P6 后无后续功能期）
const RESERVED = {
  // P3 保留键：设计 §4 的 gui.docs 19 键「全部搬、无遗漏」口径（12-design-p3.md §4 末）——NoData 是引用面板
  // 「已展开但还没发请求」过渡态（D-P3-7 第 7 条，Vue 同款到不了，照搬保底）；现界面确无引用点，故挂 RESERVED。
  'Docs.NoData': 'P3 照搬保底键（12-design-p3.md D-P3-7 第 7 条过渡态；界面当前不可达，22-impl-p3.md §13）',
};
for (const k of zhKeys) {
  if (!usedKeys.has(k) && !(k in RESERVED)) fail('R8', `死键（工程内零引用）: ${k}`);
}
for (const k of Object.keys(RESERVED)) if (!zhKeys.has(k)) fail('R8', `RESERVED 含已删键: ${k}`);

// ---------- R9 代码硬编码 ----------
for (const [rel, kept] of perFileKept) {
  const isXaml = rel.endsWith('.xaml');
  for (const { line, text, raw } of kept) {
    const hasCjk = CJK.test(text) || FULLWIDTH.test(text);
    if (!hasCjk) continue;
    if (!isXaml) {
      const isLogCall = /\bLog\s*\(/.test(text); // ServerHost.Log / 内部 Log / warn.Log（只进诊断日志）
      const marked = raw.includes('i18n-ignore');
      if (!isLogCall && !marked) fail('R9', `${rel}:${line}: ${JSON.stringify(text.trim().slice(0, 80))}`);
    } else {
      fail('R9', `${rel}:${line}: xaml 注释外含 CJK/全角标点: ${JSON.stringify(text.trim().slice(0, 60))}`);
    }
  }
}

// ---------- R14 术语锁定 ----------
const TERM_EXEMPT = {
  'Activate.OffFailed': 'off failed 的主语就是命令名（15-design-p6.md §4.6-A 保留清单）',
  'Activate.EmptyComboTitle': 'off 作命令原值（E-CMB-4 句名）',
  'Activate.EmptyCombo': 'off 作命令原值（use off to clear）',
  'PageList.FmtStaleDetail': 'off 作命令原值（re-run ... or off）',
  'History.Legend': 'off 作命令原值（wizard/activate/off/sync/fix/doc-edit）',
  'History.ActionOff': 'Remove activation 术语值（en 已按 #7 改；zh「摘除」与 en 无 Off 字样）',
};
const TERM_PATTERNS = [
  [/\bDeactivated\b/i, '禁用状态名 Deactivated'],
  [/\binactive\b/i, '禁用状态名 inactive'],
  [/activation area/i, '禁用词 activation area（应为 activation section）'],
  [/\bReactivate\b/, '禁用词 Reactivate（应为 Re-activate）'],
  [/\bOff\b/, '禁用动作名 Off（命令原值 off 小写不算）'],
];
for (const [k, v] of Object.entries(enTable)) {
  for (const [re, why] of TERM_PATTERNS) {
    if (re.test(v) && !(k in TERM_EXEMPT)) fail('R14', `en 含禁用写法（${why}）: ${k} (${v.slice(0, 40)})`);
  }
}

// ---------- 汇总 ----------
if (failures.length) {
  console.error(`双语串表校验失败（${failures.length} 条）：`);
  for (const f of failures) console.error('  ' + f);
  process.exit(1);
}
console.log(`双语串表校验通过（v2）：${zhKeys.size} 键成对 · 14 条规则通过`);
process.exit(0);
