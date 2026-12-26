# engine-cli — 引擎 profile 管理客户端

计划①（core 库 + CLI → GUI）交付：把 `/profile` 命令族中**确定性的部分**代码化。
已上线：`doctor`（激活态对账）、`list`、`check`（C-01~C-11 契约校验）、**`use`/`off`/`sync`（八步激活序列代码化）**。
`.claude/commands/profile.md` 已改为委托本工具执行；`create`/`kb` 为生成式任务仍由 LLM 执行。
桌面客户端与它用的本机服务（`engine/gui/`）直接复用 `lib/core.js`，不经过 CLI。

## 架构

```
lib/core.js    唯一逻辑层（UI 无关）：状态读取、doctor 对账、check 校验、报告对象建模、栈解析（项目→本地栈库→legacy）
lib/stack.js   栈管理（/stack 命令族确定性部分：list/search/install/update/remove/scaffold/adopt + 关联校验）
lib/stack-store.js  本地用户栈库（~/.ai-project-engine/stacks、installed.json、锁、原子换入与崩溃恢复）
lib/stack-market.js 独立栈仓下载/校验/索引缓存（请求不带 Authorization/Cookie，不读 token；支持 HTTP(S)_PROXY/ALL_PROXY/NO_PROXY 与 Windows 系统代理）
lib/yaml.js    极简 YAML 子集解析器（零依赖，覆盖 profile.yaml + INDEX.md 契约语法）
bin/engine-cli.js  薄壳：参数解析 + 渲染。导出 main(argv, io)，可被测试/GUI 进程内调用
```

- 事实源不变：`.claude/.profile-mounts.json`（挂载记录）、`.claude/settings.json`（ACTIVE_PROFILE/ACTIVE_STACKS）、
  根 `CLAUDE.md`（Profile 绑定节）、项目仓 `profiles/*/profile.yaml`；技术栈另有本地用户栈库 `~/.ai-project-engine/stacks/`（`installed.json` 记来源/版本/校验和）。本工具只读取与对账，不产生第二事实源。
- 路径安全：`--root` 经 `validateRoot` 锚定（必须含 `.claude/`、`profiles/` 或 `engine-manifest.json` 之一）；
  所有文件访问经 `within()`/`pWithin()` 包含校验（拒绝越出仓库根的相对路径）；越界挂载记录不做文件系统访问。
- 零运行时依赖（Node >= 18），测试用 Node 内置 `node:test`。

## 用法

```
node engine/cli/bin/engine-cli.js <command> [options]
```

| 命令 | 用途 |
|------|------|
| `doctor` | 激活态对账：状态一致性 / 挂载记录 vs 磁盘 / CLAUDE.md 注入区 / 期望挂载集 |
| `check [<name>]` | profile 契约校验 C-01~C-11（默认当前激活项；存在 FAIL 则门禁禁止激活） |
| `use <name>` | 激活：check 门禁 → E-06 冲突预检 → 清理旧挂载 → 层序挂载（E-09 降级）→ 写 settings/CLAUDE.md/mounts（最后写，无半挂载态） |
| `off` | 摘除激活：清理挂载/注入行，回到纯引擎态（幂等） |
| `sync` | copy 模式按记录同步：内容与源一致的不重写，不一致的重新复制；symlink 模式校验并重连。文本文件只差换行符（CRLF/LF）算一致。源文件在项目仓和本地用户栈库（旧引擎根只读回退）都找不到的记录跳过，已挂载的目标不动，结果为 `partial`（带 `skipped`/`missing`），退出码 2；通常是技术栈还没安装，按提示到技术栈广场或 `stack install <name>` 安装后再 sync |
| `doccenter [name] [--force]` | 按当前设计文档再生成 `profiles/<激活>/doc-center.json`（GUI 领域视图/功能视图数据源；复用 gui/doccenter 合成器）。`/design`、`/pipeline` 在 D1/D2 领域架构变更后调用；文件被手工编辑过（无 `_generated` 标记）默认 WARN 跳过，`--force` 覆盖 |
| `stack <verb> [name]` | 技术栈管理（/stack 命令族的确定性部分，**独立栈仓 + 本地用户栈库**，不再写引擎根、无 ownership 登记）：`list`（项目本地栈 + 本地栈库 `+` + 旧版内置 legacy `#` 合并视图，含来源/版本/链内占用/项目使用）；`search [query]`（搜技术栈广场 index）；`install <name>`（从栈仓下载到本地栈库，逐文件校验 sha256，幂等/不降级/min_engine，`--stack-version <v>` 只认当前版本）；`update [name]`（更新官方/社区栈，跳过本地自建与 legacy）；`remove <name>`（本地栈库真删，必须 `--yes`；关联校验拒绝 `status: refused`；别名 `delete`/`uninstall`，`forget` 为弃用别名）；`scaffold <name> [--title --layers --env]`（本地栈库槽位化骨架，写 `installed.json` 的 `source: local`/`version: 0.1.0`，复用 gui/stack-scaffold，新建即 check PASS）；`adopt <name> --root <项目仓>`（项目内栈迁入本地栈库，**move**：原件归档项目仓 `.archived/profiles/`，depends/`use --stacks` 引用不变）。`list`/`search`/`install`/`update`/`remove`/`scaffold` 不要求项目根（`--root` 只给可选项目上下文，无效仅 warnings）；退出码 `0` 成功 · `2` 拒绝或运行失败（E-STK-11/12/13/14、`status: refused`）· `3` 用法/参数/目标错误（其余 E-STK，含缺 `--yes` 的 E-STK-15）；E-STK-1~15 见 `engine/manual/06-stacks.md` |
| `pack [--out] [--target payload\|zcode\|claude\|all]` | 按 engine-manifest 组装插件 payload 与双壳（默认 → `<root>/dist/engine-plugin`；P3） |
| `release <engine\|client> [--set <版本>] [--feature] [--apply] [--tag]` | 引擎仓发版助手（**只适用于 ai-project-engine 引擎仓本身**；其他项目按各自 RELEASING.md 发版）：检查引擎仓识别 / 工作区干净 / 三处版本一致 / tag 未占用 → 算下一个日期版号（四段 `A.YYMM.C.D`：默认小修复 `D+1`；`--feature` 功能版 `C+1`、`D` 归 0；跨月归新月份首功能版 `C=1`、`D=0`；旧三段当前版视同 `D=0`；`--set` 可指定四段版本）→ bump（manifest/cli/gui 或 csproj + README 中英徽章与版本节 + RELEASING 基线）→ 提交；`--tag` 再打 tag 并推送触发对应 CI。默认只打印计划 |
| `list` | 列出全部 profile 与激活链（`*` = 激活业务，`+` = 链内栈） |
| `help` | 帮助 |

- `stack` 网络代理：`HTTPS_PROXY` / `HTTP_PROXY` / `ALL_PROXY`（含 `http://user:pass@host:port` 认证）与 `NO_PROXY`；Windows 未设环境变量时自动读取系统代理（Internet Settings），回环地址直连。
- `--root`：目标项目仓根（默认当前目录）。**多仓就绪**是 GUI 面板的前提。
- `--json`：输出结构化报告（agent / CI / GUI 消费）。
- 退出码：`0` PASS / `1` WARN / `2` FAIL / `3` 用法错误——可直接做 CI 门禁。

## doctor 检查项

| # | 检查 | FAIL 触发 | WARN 触发 |
|----|------|-----------|-----------|
| D-01 | mounts/settings 状态文件可读 | JSON 损坏、settings 缺失、mounts 字段类型错 | — |
| D-02 | mounts 文件 schemaVersion | — | 缺 schemaVersion（LLM 手写时代的旧记录） |
| D-03 | active 一致性（mounts ↔ settings） | 两处不等 | — |
| D-04 | stacks 一致性（mounts ↔ settings） | 两处不等 | — |
| D-05 | 激活链 manifest 有效 | 缺失/不可解析/apiVersion≠1/name≠目录名/type 错 | — |
| D-06 | depends 覆盖 ACTIVE_STACKS | — | 集合或顺序不一致（/profile use 重跑可修复） |
| D-07 | 挂载记录形状 | 字段缺失/mode 非法/路径越出仓库根/dst 不在 .claude 下 | — |
| D-08 | 挂载 src 存在 | src 不存在 | — |
| D-09 | 挂载 dst 存在 | dst 不存在 | — |
| D-10 | 挂载形态与 mode 一致 | symlink/copy 与实际不符、链接指向错误 | — |
| D-11 | copy 内容与源一致（sha256，目录递归；文本文件的 CRLF/LF 差异算一致，二进制逐字节比） | 内容漂移 | — |
| D-12 | 记录集 = 激活链期望集（assets 推导） | 缺记录 / stale 记录 | — |
| D-13 | CLAUDE.md 绑定区 | 注入行多/缺、纯引擎态残留注入、激活说明不匹配 | 无激活且无绑定节 |

兼容性：记录中的 `src` 若是 LLM 手写时代的「profile 内相对路径」（如 `rules/r.md`），
对账前会尝试在 `profiles/*/` 下归一到仓根相对路径，不误报。

## JSON 报告契约

`doctor --json` 顶层字段：`tool` / `command` / `version` / `root` / `ts` / `verdict`（PASS|WARN|FAIL）/
`summary{pass,warn,fail}` / `activation{active,stacks,mountsFileExists,recordCount}` /
`checks[{id,title,status,detail}]`。GUI 与 CI 依赖此结构，字段只增不删。

## check 检查项（C-01~C-11，对齐 engine/02-profile-spec.md §6，v2.2 口径）

| # | 检查 | 说明 |
|----|------|------|
| C-01 | manifest 可解析且符合 schema | apiVersion=1；business/techstack 必填字段齐全；可选元数据字段（description/author/maintainers/version/tier/min_engine）出现才校验格式 |
| C-02 | 命名合法且与目录一致 | `^[a-z][a-z0-9-]*$`；name=目录名 |
| C-03 | depends 链有效 | 可空（=无栈依赖）；非空时可达、techstack、无环（含纯栈间环） |
| C-04 | knowledge 引用存在 | inject 文件 + sections 全部 index 文件（business） |
| C-05 | workspace 目录齐备 | 五 stages 目录（缺→WARN 可自动创建）；index 须在 workspace.root 内（FAIL） |
| C-06 | conventions 引用存在 | enum_pool/common_enums/select_pool（business） |
| C-07 | assets 存在且无同层冲突 | 源缺失/同层同名→FAIL；跨层同名→WARN（覆盖，激活报告记录） |
| C-08 | requires_env 已配置 | business=依赖链；直接 check techstack=其自身。缺失→WARN（E-07） |
| C-09 | 引擎纯净性 | .claude/ + engine/ 文本中 grep profile 专名；白名单=📎/示例来自/参考实现 行；排除激活态文件、engine/cli/test、engine/design 设计归档与构建产物目录（bin/obj/www-dist） |
| C-10 | INDEX.md schema | --- fence 的 yaml 体（闭合 fence 可选）；modules 数组松校验。坏→WARN |
| C-11 | source-index 假设已复核 | ⚠️ 行须带「已确认」。未复核→WARN |

> 实测（2026-09-25）：当前激活的业务 profile 11/11 PASS；两个内置栈的 C-09 如实 FAIL
> （引擎文本硬编码栈名 45/34 处，违反 ER-01 叠加原则）——这是引擎侧真实的纯净性欠债，
> 由里程碑②「路径解耦」清理，不用白名单掩盖。

## 路线（计划①内）

1. ✅ 里程碑 1：core 骨架 + doctor + list
2. ✅ 里程碑 2：check（C-01~C-11 代码化，02-profile-spec v2.2 回写）
3. ✅ 里程碑 3：use/off/sync（08 §4 八步序列代码化，mounts 文件最后写；E-06/E-07/E-09 对齐错误码表）
4. ✅ 里程碑 4：`.claude/commands/profile.md` 委托 engine-cli（create/kb 保留 LLM 执行）
5. 本机服务与桌面客户端（require core + `--json` 报告，不返工；旧 Vue 工作台已退役）
6. ✅ 客户端 i18n 英文版（engine-i18n 轮，2026-11-12：`--lang`/`ENGINE_LANG` 双语输出（CLI 355 键）+ GUI
   settings.lang 三选（392 键），自建轻量 dict 层零运行时新依赖——D-L4 届时重估结论=维持自建不引 vue-i18n；
   设计与豁免清单见 engine/design/engine-i18n/）

## 测试

```
cd engine/cli && npm test    # node --test，167 例（doctor/check/use/pack/stack/stack-store/stack-market/pipeline-generic 等）
```

## Codex 插件

```powershell
node engine/cli/bin/engine-cli.js pack --target codex
```

产物：`dist/engine-plugin/codex/ai-project-engine/`。包含 `.codex-plugin/plugin.json`、
`skills/` 适配入口和原始 `payload/`。`--target all` 同时生成 Codex、ZCode、Claude 壳。
Codex 通过技能加载命令/规则/agent，不依赖 Claude 工具，也不自动加载 `.claude` 文件。
适配技能显式加载激活链；CLI 始终使用 `--root` 指向目标项目，状态沿用 `.claude/` 和
`CLAUDE.md`，与现有客户端共享。Node.js >=18 为必需依赖。

### 本地安装

打包同时生成 `dist/engine-plugin/.agents/plugins/marketplace.json`，其中路径相对市场根
`dist/engine-plugin/`。可将整个输出目录作为独立本地市场，或在项目根的
`.agents/plugins/marketplace.json` 中合并以下插件条目（保留已有市场条目）：

```json
{
  "name": "ai-project-engine-local",
  "interface": { "displayName": "AI Project Engine" },
  "plugins": [{
    "name": "ai-project-engine",
    "source": { "source": "local", "path": "./dist/engine-plugin/codex/ai-project-engine" },
    "policy": { "installation": "AVAILABLE", "authentication": "ON_INSTALL" },
    "category": "Productivity"
  }]
}
```

重启客户端，在插件目录选择该本地市场并安装，然后开新会话。
可提示“使用 ai-project-engine 的 profile 技能列出当前项目 profile”，再激活 profile，
调用 pipeline、design、feature、validate 或 validation 技能。
插件安装后可能从缓存加载；修改源代码后重新打包并刷新/重装，开新会话验证。
CLI `list/check/use/off/sync` 是确定性操作；`profile create/kb` 由技能按原命令规范执行。

当前适配是技能驱动的按需加载；不提供全会话常驻规则或 Codex 原生 agent 注册。
现有 Gate 判定、确认要求和 profile 文件格式保留。

格式与安装依据：[OpenAI 插件打包文档](https://developers.openai.com/plugins/build/plugins)。

## 统一插件市场（ZCode + Cursor，P4）

一个公开市场仓同时服务 ZCode 与 Cursor：`xyztony999/ai-project-engine-marketplace`（main 分支 = 打包产物，勿手工修改；MIT，许可证全文随产物走）。

```powershell
node engine/cli/bin/engine-cli.js pack --target market   # 本地预览：dist/engine-plugin/market/（不含于 all）
```

产物结构：一个插件目录挂三份清单、共享一份 payload；市场根同时有三种市场清单。

```
market/
├── LICENSE                                              # MIT 全文（插件根与 skills/<name>/ 也各有一份）
├── marketplace.json / .claude-plugin/marketplace.json   # ZCode（github 源查找这两处）/ Claude Code
├── .cursor-plugin/marketplace.json                      # Cursor（GitHub 市场 / 团队市场共用）
├── install-cursor.mjs                                   # Cursor 备用接入脚本（市场添加失败时用）
└── ai-project-engine/
    ├── .zcode-plugin/ .cursor-plugin/ .claude-plugin/   # 各客户端按自己的清单目录识别
    ├── logo.svg / icon.png                              # 品牌图标（源：engine/brand/，见下）
    ├── cursor-rules/engine-rules.mdc                    # 打包生成：补 alwaysApply 前置元数据
    └── payload/                                         # 含 payload/LICENSE（MIT）
```

### 品牌图标

图形唯一事实源是 `engine/brand/brand.mjs`（三层叠栈：引擎→技术栈→业务）。改图形或配色后：

```powershell
node engine/gui/scripts/gen-icon.mjs   # 重新生成 logo.svg / logo-256.png / favicon / 桌面 ico+png
npx wrangler pages deploy engine/brand --project-name stack-icons   # 更新公网图标（ZCode 用）
```

ZCode 的市场条目 `icon` 只认 `https://` 绝对地址，因此 PNG 托管在
Cloudflare Pages（中性项目名 `stack-icons`，地址不含 GitHub 账号与产品名），URL 记录在
engine-manifest.json `brand.png_url`。Cursor 用随插件分发的 `logo.svg` 相对路径。

### 发布

引擎版本（插件 / 市场版本跟它走）：改版本号（三处同步：`engine-manifest.json` / `engine/cli/package.json` / `engine/gui/package.json`）→ 提交 → 推送 `v<版本>` tag。
CI `publish-marketplace` 校验 tag 与 manifest 一致 → `node --test` → `pack --target market` → 用 deploy key（secret `MARKETPLACE_DEPLOY_KEY`）
整体覆盖推送到市场仓并打同名 tag。也可在 Actions 页手动触发（不校验 tag）。
WinUI 桌面客户端走独立版本线与 `client-v<版本>` tag（`build-winui` 校验 tag 与 `engine/gui-winui/EngineGuiWinUI.csproj` 的 `<Version>` 一致后发正式 Release）；`v*` tag 不再触发客户端 Release。详见仓库根 `RELEASING.md`。

### 接入与更新

| 客户端 | 首次接入 | 更新 |
|--------|---------|------|
| ZCode | 设置 → 插件 → 添加市场，GitHub 源填 `xyztony999/ai-project-engine-marketplace`，安装 `ai-project-engine`（公开仓，直接克隆） | 插件页刷新市场 → 更新 → 开新会话（按版本号判断更新） |
| Cursor | 添加 GitHub 仓库 `xyztony999/ai-project-engine-marketplace` 为插件市场，安装 `ai-project-engine`（个人套餐实测可用，2026-11-08） | 刷新市场 → 更新（按市场仓提交跟踪，缓存目录名即提交 SHA） |
| Cursor 备用 | 市场添加失败时：`git clone` 市场仓 → 运行 `node install-cursor.mjs`（`~/.cursor/plugins/local/` 目录联接） | `node install-cursor.mjs --update` → 重启 Cursor |

Cursor 两种方式只选其一：同时存在会导致同名插件重复加载（改回市场安装前先运行 `node install-cursor.mjs --uninstall`）。
同事接入：在市场仓 Settings → Collaborators 授予读权限（无需引擎源码仓权限），再按上表操作。
ZCode 按插件版本号判断更新——发布务必递增版本号（tag 发布天然满足）。
