# /fix 报告：技术栈广场在系统代理环境下打不开（2026-12-26）

> 入口：/fix（会话轨，只处理这一个问题，没重跑整条流水线）。
> 范围：`engine-stack-market`（纯引擎态；`.claude/settings.json` 的 ACTIVE_PROFILE / ACTIVE_STACKS 为空）。
> 设计依据：`engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-4/D-SM-8 下载与网络协议、D-SM-18 安全边界）。

## 问题陈述

用户截图（WinUI 客户端，引擎 1.2612.3）：技术栈页切到「技术栈广场」后显示
「暂时打不开技术栈广场——检查网络后重试。/ 没连上技术栈广场，检查网络后再试」，下方只有「重试」。

- 现象：真实网络环境下技术栈广场无法加载；本地 stub 测试全绿，未覆盖真实代理环境。
- 期望：在需要代理访问 GitHub 的机器上，技术栈广场能正常搜索、预览与安装；双击/开始菜单启动的 WinUI 客户端无需手动设置环境变量。
- 初步判断：Node 服务端的 `fetch` 直连 `raw.githubusercontent.com` 未走代理。

## 根因

1. `engine/cli/lib/stack-market.js` 的网络层直接调用 Node 全局 `fetch`。Node（本机 v22.22.3）不会自动读取
   `HTTPS_PROXY` / `HTTP_PROXY` / `ALL_PROXY`，也不会读取 Windows Internet Settings 系统代理。
2. 现场环境：Windows 系统代理已启用（`HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings`
   `ProxyEnable=1`、`ProxyServer=127.0.0.1:10808`）；同一 URL 用 `curl` 返回 `HTTP 200`（27079 字节），
   而 Node `fetch` 直连报 `ECONNRESET` / 超时。从开始菜单启动的 WinUI 客户端没有 `HTTPS_PROXY` 等环境变量，
   其 Node 子进程同样直连失败。
3. 修复前复现：
   - `APE_STACKS_DIR=<tmp> node engine/cli/bin/engine-cli.js stack search vue3 --json`（带 shell 代理环境变量）
     → `E-STK-11`，退出 2：`下载技术栈没成功：index.json——检查网络后再试`。
   - `env -u HTTPS_PROXY ... node engine/cli/bin/engine-cli.js stack search vue3 --json`（清空环境代理）
     → 超时后报 `{"ok":false,"error":{"code":"20","message":"stack search 执行异常：This operation was aborted"}}`。
   - GUI 实测：清空代理环境变量启动 `node engine/gui/server.js --port 47795`，`GET /api/stack-market` 走同一库复现失败。
4. 连带问题：`requestWithRetry` 的 `catch` 判断 `if (e && e.code) throw e;` 把 AbortError（DOMException code 20）
   当成内部 `E-STK-*` 直接抛出，超时没有映射为 `E-STK-11`（复现中的 `code: "20"`）。

## 修复方案（用户选择：自动代理支持）

- 网络层改为零依赖的代理感知 HTTP 客户端（Node 内置 `http` / `https` / `tls` / `net` / `child_process`）：
  - 环境代理：`HTTPS_PROXY` / `https_proxy`、`HTTP_PROXY` / `http_proxy`、`ALL_PROXY` / `all_proxy`，按目标协议选择；
    `NO_PROXY` / `no_proxy` 支持 `<local>`、`*`、`.example.com`、`*.example.com`、`127.*`、`host:port`、逗号/分号/空格分隔。
  - Windows 系统代理：未设置上述环境代理时读取 `HKCU\...\Internet Settings` 的 `ProxyEnable` / `ProxyServer` /
    `ProxyOverride`（`ProxyServer` 支持单地址与 `http=...;https=...` 分协议串；结果进程内缓存）；从开始菜单启动的客户端自动生效。
  - 代理协议：仅 `http://` 代理（支持 `http://user:pass@host:port` 的 Basic 代理认证）；HTTPS 目标经
    `CONNECT host:443` 隧道 + TLS（ALPN `http/1.1`）；HTTP 目标走绝对 URI；不支持 `socks*`（不猜测，降级直连）。
  - 请求纪律：仍不带目标 `Authorization` / `Cookie`；`Proxy-Authorization` 只发给代理；重定向最多 5 跳；
    响应体上限 32 MiB；超时沿用 index 10s / 文件 15s，网络错误与 5xx 仍重试一次；本机回环地址直连不走代理。
  - `requestWithRetry` 只把 `E-STK-*` 内部错误原样抛出，其余网络/超时/代理错误统一映射 `E-STK-11`。
- 新增测试：`engine/cli/test/stack-market.test.js` 增加「代理：环境代理下载/安装、NO_PROXY 与 Windows 系统代理串解析」，
  用不可解析目标域名 `http://market.invalid` + 本地 HTTP 代理桩验证 search/install 真实走代理、代理认证头存在、
  不带 Authorization/Cookie；并单测代理选择、回环直连、NO_PROXY、Windows ProxyServer 串解析。
- 文档同步（DR-03）：`engine/manual/06-stacks.md` 增代理说明；`engine/cli/README.md` 架构/用法补代理说明与测试数；
  `engine/gui/README.md` 测试数同步为 167 例。
- 不改：WinUI C# 代码、HTTP 接口形状、错误码枚举、设计决策；无需同步领域视图（未改领域划分或库表映射）。

## 改了什么

| 文件 | 改动 |
|------|------|
| `engine/cli/lib/stack-market.js` | 代理感知 HTTP 客户端（环境代理 + Windows 系统代理、HTTP 绝对 URI、HTTPS CONNECT+TLS、认证、NO_PROXY、重定向/超时/体积上限）；`requestWithRetry` 仅透传 `E-STK-*` 错误；导出测试辅助 `_resolveProxyForUrl` / `_selectWindowsProxyUrl` / `_resetProxyCache` |
| `engine/cli/test/stack-market.test.js` | 新增代理端到端与解析规则测试（1 个测试块；该文件 8→9 例，CLI 全量 166→167 例） |
| `engine/manual/06-stacks.md` | search/install/update 节补代理与系统代理说明 |
| `engine/cli/README.md` | stack-market 架构说明、代理用法、测试数 167 例 |
| `engine/gui/README.md` | CLI 测试数 167 例 |

## 验证了什么

1. **编译/语法**：`node -c engine/cli/lib/stack-market.js` 通过；Node 内置依赖零新增。
2. **受影响的测试**（实跑）：
   - `cd engine/cli && node --test test/stack-market.test.js` → 9/9 pass（含新代理测试）。
   - `cd engine/cli && node --test` → **167/167 pass**（`# fail 0`，6758ms）。
   - `cd engine/gui && node --test` → **92/92 pass**（`# fail 0`，3045ms）。
3. **反向验证（修复前红 → 修复后绿）**：
   - 修复前：带环境代理 `stack search vue3 --json` 报 `E-STK-11` 退出 2；清空环境代理报 `code: "20"` 超时（见上）。
   - 修复后（带环境代理，本机 `HTTPS_PROXY=http://127.0.0.1:10808`）：`stack search vue3 --json` 退出 0，
     返回独立栈仓真实索引（`base=https://raw.githubusercontent.com/xyztony999/ai-project-engine-stacks/main`）。
   - 修复后（**清空全部代理环境变量**，仅靠 Windows 系统代理）：`stack search vue3 --json` 退出 0；
     `stack install vue3-engine --json` 退出 0，真实下载并通过逐文件 size/sha256 校验（临时 `APE_STACKS_DIR`，随后删除）。
   - 修复后（清空环境代理，起真实本机服务）：`node engine/gui/server.js --port 47795` →
     `GET /api/stack-market` HTTP 200，`{ok:true, stacks:15, base:https://raw.githubusercontent.com/xyztony999/ai-project-engine-stacks/main}`；
     验证后按 PID 结束该进程（未按进程名，未占用 47730）。
   - 新代理测试本身：`HTTP_PROXY` 指向本地代理桩 + `APE_STACKS_BASE_URL=http://market.invalid`（目标直连不可解析），
     search / install 均成功，证明测试确实依赖代理路径；旧代码在该路径会因直连失败而红（与修复前复现一致）。
4. **范围内规则扫描**：改动文件人工 diff 核对——ER-01/02（示例中性）、ER-04（未改用户短句）、
   ER-05（无真实凭据/代理地址；测试用 `proxy-user:proxy-pass` 占位）、DR-03（手册与 README 已同步）；
   无接口变更，契约核对不适用。
5. **附带修复**：网络超时/断连现在统一映射 `E-STK-11`（不再泄漏 `code: "20"`），用
   `APE_STACKS_BASE_URL=http://127.0.0.1:9 stack search --json` 实测退出 2、`E-STK-11`。

## 没验证什么

- 没跑全量门禁：`smoke.ps1`、`smoke-ui.ps1`、`check-res-keys`（未改串表）、`dotnet build`（未改 C#）、
  全量规则扫描、网站构建/部署；需要时升级用 `/validate`。
- 没在 Node 18 上实跑（本机 Node 22.22.3；实现只用 `http`/`https`/`tls`/`net`/`child_process` 与 `URL` 等稳定 API）。
- 没在真实 WinUI 窗口里重点一次「技术栈广场」；已用同一 server 进程 + 清空环境代理验证 `/api/stack-market` 返回 15 个栈，
  但用户机器上现有客户端仍是旧 `engine-root`，需要新客户端构建才能带上本修复。
- 未支持 `https://` 代理与 `socks5://` 代理（当前只支持 `http://` 代理；本机系统代理是 HTTP 代理）；
  未实测 Windows `ProxyOverride` 的真实绕过（单测覆盖了 `NO_PROXY` 匹配与 Windows ProxyServer 串解析）。

## 待跟进项

- 本次改动触达 `engine-root` 闭包（`engine/cli/lib/**`），按 `RELEASING.md` 需要引擎 `v*` 与客户端 `client-v*` 一起发版；
  建议版本 `v1.2612.3.1` + `client-v1.2612.3.1`（本次 /fix 不自动 commit/push/打 tag）。
- 发版后请用真实客户端验证：技术栈广场能出 15 个官方/社区栈；在「系统代理开/关」「是否设 `HTTPS_PROXY`」下均正常。
  - 已交付记录：`engine/INDEX.md` 的 `engine-stack-market` note 末尾已追加本修复摘要。
