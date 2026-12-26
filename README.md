# ai-project-engine 插件市场（1.2612.3.2）

本仓库由引擎源码仓 CI（`engine-cli pack --target market`）自动发布，请勿手工修改。

## ZCode

设置 → 插件 → 添加市场，选 GitHub 源，填 `<owner>/<本仓库名>`，安装 `ai-project-engine`；之后在插件页刷新市场即可更新。

## Cursor

添加 GitHub 仓库为插件市场（填本仓库地址），安装 `ai-project-engine`；Cursor 按本仓库提交跟踪更新，发布后刷新市场即可。

### 备用：脚本接入（市场添加失败时）

```bash
git clone <本仓库地址>
cd <克隆目录>
node install-cursor.mjs            # 在 ~/.cursor/plugins/local/ 建目录联接，重启 Cursor 生效
node install-cursor.mjs --update   # 之后更新
node install-cursor.mjs --uninstall  # 改回市场安装前先移除，避免同名插件重复加载
```

两种方式只选其一；同时存在会导致同名插件重复加载。

## Codex（OpenAI CLI）

Codex 从本仓库根的 `.agents/plugins/marketplace.json` 发现市场并安装；插件技能以路由形态在 `skills/`（profile / pipeline / design / feature / validate / validation）。
Codex 不注册斜杠命令/子代理/常驻规则——路由技能会显式加载激活链与引擎状态执行相同流程（Codex 没有工作流；有 spawn_agent 工具时入口可提供多代理模式）。

## DeepSeek Harness（DSH）

两种装法任选其一（技能自包含于 `skills/<name>/`，复制安装不依赖本仓库其余布局）：

```bash
npx skills add <owner>/<本仓库名>      # 装 skills/ 到 ~/.agents/skills/，重启 DSH 生效
# 或手动：cp -r skills/<name> ~/.agents/skills/
```

插件形态亦可：`dsh plugin --profile <p> add <本仓库 git 链接>`（走 .agents/plugins/marketplace.json，整插件安装同 Codex）。

DSH 自带工作流工具与子代理，入口会探测当前会话有哪些能力，再给出可用的执行方式。

## 许可

MIT，全文见本仓库根目录 [LICENSE](LICENSE)。
