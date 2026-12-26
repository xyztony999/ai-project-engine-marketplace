# /fix 报告：旧版内置 15 技术栈未迁移、广场仍显示「安装」（2026-12-26）

> 入口：/fix（会话轨，只处理这一个问题，没重跑整条流水线）。
> 范围：`engine-stack-market`（纯引擎态；`.claude/settings.json` 的 ACTIVE_PROFILE / ACTIVE_STACKS 为空）。
> 设计依据：`engine/design/engine-stack-market/00-decisions.md` v1.5（D-SM-7/8/9/12/13/14）。

## 问题陈述

用户反馈（附两张截图：已安装段 15 个栈除 android-java 外都标「旧版内置」；广场里 dotnet-core 显示「安装」按钮）：
E 盘安装的 v1.2612.3 客户端中「原先不是有 15 个技术栈吗，这些在本地没有迁移吗？为什么我查技术栈广场还是显示了安装的按钮？」

- 现场核对（只读）：
  - E 盘客户端当前 `E:\Program Files\engine-gui-winui\engine-root\engine-manifest.json` 与 exe 均为 `1.2612.3.1`（exe 时间 2026-12-26 05:09）；但 `engine-root\profiles\` 仍有 15 个旧栈目录（文件时间 2026-12-25 23:02，来自升级前旧版本）。
  - 本机本地用户栈库 `%USERPROFILE%\.ai-project-engine\stacks\` 只有 `android-java`（2026-12-26T05:47:30Z 安装，source=official）；15 个中其余 14 个只在旧 `engine-root/profiles` 中，被解析为 `legacy`。
- 期望：升级后的客户端不应把旧版本残留当作长期状态；希望一键把旧版内置的 15 个栈变成本地栈库里的官方栈，且旧残留不再出现。

## 根因

1. **设计如此（旧版内置不自动迁移）**：D-SM-7/8 明确三层解析「项目仓 → 本地栈库 → 旧引擎根（legacy，只读回退，永不写入）」，来源标「旧版内置」；旧版内置不算本地栈库 `installed.json` 条目，所以广场按 `installed.json` 判定时仍显示「安装」。
2. **安装器未清理旧版本遗留文件（实际缺陷）**：v1.2612.3 起发布闭包已移除 `engine-root/profiles`，但 Inno Setup 脚本只有 `[Files]` 覆盖安装、没有 `[InstallDelete]`；旧版本装过的 `profiles` 目录不会被删除，升级后主机上一直残留 15 个旧栈，被新客户端扫描成 legacy。
3. **缺少批量动作**：本地库为空/只有少数栈时，用户要在广场逐个点 15 次「安装」；没有「一次把官方栈全部装进本地库」的入口。

## 修复方案（用户选择：一键迁移 + 清理残留）

- **客户端：技术栈页头行新增「安装全部官方栈」按钮**（`StacksInstallAllBtn`，位于「+ 新建技术栈」左侧）
  - 点击后 `GET /api/stack-market` 取广场索引（命中服务端 60s 缓存），筛出 `tier == "official" && !installed` 的栈，按序调用既有 `POST /api/stack-market/install`（不新增服务端接口，复用下载/校验/原子换入/关联提示）；已安装的跳过，社区栈跳过。
  - 全部成功 → InfoBar `PageStacks.InstallAllDone` 代安装数；无待装 → `PageStacks.InstallAllNone`；有失败 → `PageStacks.InstallAllPartial` 汇总成功/失败数与首个失败短句（如服务端 E-STK-6 本地同名自建栈、E-STK-14 min_engine），不中断其余栈。
  - 完成后重拉已安装清单（与已加载的广场页签）；旧版内置同名栈被本地库 official 版本覆盖显示（优先级：本地库 > legacy）。
  - 不自动联网、不静默迁移旧文件：必须由用户点击；将旧版内置对应的官方栈从官方栈仓安装为 `official`（带元数据、校验和、可更新/可删除），而不是复制旧 profile。
- **安装器：升级清理旧残留**（`engine/gui-winui/installer/engine-gui-winui.iss`）
  - 新增 `[InstallDelete] Type: filesandordirs; Name: "{app}\engine-root\profiles"`，升级安装时删除旧版本遗留的 `engine-root/profiles`（新发布闭包不含该目录，新装无影响）。
  - 当前 E 盘已装的 `1.2612.3.1` 残留需等新客户端安装包升级时清理；也可在关闭客户端后手动删除该目录（不删也不影响使用，legacy 会被本地库同名栈覆盖）。
- **文案与文档**
  - 串表 zh/en 增 5 键：`PageStacks.InstallAllBtn` / `InstallAllRunning` / `InstallAllDone` / `InstallAllNone` / `InstallAllPartial`（585 → 590 键成对）；`ZH_NATIVE_ONLY` 追加 5 条；`engine/gui-winui/README.md` 同步计数。
  - `engine/manual/06-stacks.md` 增「旧版内置不自动迁移、安装器清理、安装全部官方栈」说明；`engine/manual/04-workbench.md` 技术栈页概览补充按钮。
- **冒烟**
  - `tools/smoke-ui/Program.cs`：StackMarketStub 增 `NormalExtra` 模式与 `sm-bulk` 官方夹具；新增 **SM-17**（点 `StacksInstallAllBtn` → `InstallAllDone`、`sm-bulk` 落本地库且 `source=official`、已安装段出现卡、按钮恢复、stub 收到文件请求且无 Authorization）；SM 段 16 → 17 行；`SMRows` 与总述同步。

## 改了什么

| 文件 | 改动 |
|------|------|
| `engine/gui-winui/Views/StacksPage.xaml` | 头行右侧改为按钮组：`StacksInstallAllBtn`（安装全部官方栈）+ `StacksNewBtn` |
| `engine/gui-winui/Views/StacksPage.xaml.cs` | 新字段 `_installingAll`；`ApplyStrings` 设按钮文本/提示；`OnInstallAllOfficialClick` 批量安装官方栈与成功/空/部分失败消息条 |
| `engine/gui-winui/Strings/{zh-CN,en-US}/Resources.json` | 新增 5 条 `PageStacks.InstallAll*` 文案 |
| `engine/gui-winui/tools/check-res-keys.mjs` | `ZH_NATIVE_ONLY` 追加 5 条 |
| `engine/gui-winui/tools/smoke-ui/Program.cs` | NormalExtra 模式 + `sm-bulk` 夹具 + SM-17 + SMRows/总述 |
| `engine/gui-winui/installer/engine-gui-winui.iss` | `[InstallDelete]` 清理 `{app}\engine-root\profiles` |
| `engine/gui-winui/README.md` | 串表计数 590 / 白名单说明 |
| `engine/manual/06-stacks.md`、`engine/manual/04-workbench.md` | 旧版内置/安装全部官方栈/清理说明 |
| `engine/INDEX.md` | `engine-stack-market` note 追加本轮记录 |

## 验证了什么

1. **编译**：
   - `dotnet build engine/gui-winui -c Release` → 0 警告 0 错误。
   - `dotnet build engine/gui-winui/tools/smoke-ui/SmokeUi.csproj -c Release` → 0 警告 0 错误。
2. **串表校验**：`node engine/gui-winui/tools/check-res-keys.mjs` → `双语串表校验通过（v2）：590 键成对 · 14 条规则通过`（退出 0）。
3. **受影响冒烟（实跑）**：
   - `powershell -ExecutionPolicy Bypass -File engine/gui-winui/tools/smoke-ui.ps1 -Port 47794 -SmOnly`
     → **SM 段 17 行全部通过（过 17，败 0，41s）**，含新 SM-17：按钮文案「安装全部官方栈」/可点 → 点击 → 成功消息条 `已安装 1 个官方栈` → `sm-bulk` 文件落隔离本地库 + `installed.json source=official` → 已安装段出现 `sm-bulk` 卡 → 按钮恢复可点；stub 收到 `/stacks/sm-bulk/*` 请求且无 Authorization。
   - 整包 `smoke-ui.ps1 -Port 47793` → **exit 0（全部既有段 + SM 17/17 通过）**，头行新增按钮未破坏 P5 布局/既有栈页断言。
4. **反向验证**：
   - 修复前：`StacksPage` 无 `StacksInstallAllBtn`（SM-17 的按钮断言必红）；E 盘 `engine-root/profiles` 15 个旧栈被 `/api/stacks` 列为 legacy、本地库只有 `android-java`，广场 `installed=false` 显示安装按钮——与用户截图一致。
   - 修复后：SM-17 证明点击一次可安装官方栈并覆盖 legacy 状态；安装器新增 `[InstallDelete]` 针对旧残留（Inno Setup 语法，见下「没验证」）。
5. **范围内规则扫描**：改动 diff 自查——ER-04 文案直白、zh/en 占位符一致；ER-05 无敏感信息；新 .cs 中文仅诊断日志并带 `// i18n-ignore`；DR-03 手册同步；无领域/库表变化（DR-04 不适用）；无服务端接口变化。

## 没验证什么

- **全量门禁没跑**：`smoke.ps1`、`ci`/`build-winui`（安装器 ISCC 编译）；`smoke-ui.ps1` 整包已跑（exit 0）。
- **安装器未本地编译**：本机未找到 `ISCC.exe`，`[InstallDelete]` 语法未在本地实测；需 CI `build-winui` / 安装包构建验证。
- **未在 E 盘真实安装包上复测**：需构建新的 `client-v1.2612.3.2` 安装包后，在 E 盘升级安装验证「旧 `engine-root\profiles` 被删 + 点「安装全部官方栈」后 15 个官方栈进入本地库」。
- 未真实网络点一次「安装全部官方栈」（SM-17 用本地 stub；单栈真实网络下载已在上一轮 /fix 验证过）；未覆盖「安装全部官方栈」中途关闭页面/断网重试的交互细节（服务端逐栈原子，已装成功的保留）。
- 没跑全量规则扫描、覆盖率（未声明门槛）。

## 待跟进项

- 本次只改客户端 UI/安装器（`engine/gui-winui/**`）与文档；按 `RELEASING.md` 需随 **客户端线** 发版修正版：建议 `client-v1.2612.3.2`（同一功能版本 `2612.3` 的小修复 `D=1→2`）；引擎线无需发版（未改 `.claude/` 与 engine-root 闭包；内置引擎仍为 `1.2612.3.1`）。
- 发版后请在 E 盘用新安装包升级并确认：
  1. 旧 `engine-root\profiles` 已被安装器清掉，已安装页不再出现「旧版内置」卡；
  2. 点右上「安装全部官方栈」→ 官方栈全部进入本地栈库（已装的跳过），广场对应卡显示已安装；
  3. 需要保留旧自定义栈时，先不要清理，改用广场逐个安装官方版或备份旧目录。
