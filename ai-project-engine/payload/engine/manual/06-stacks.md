# 06 技术栈管理

> 技术栈（type=techstack）是 L2 规范包。**分发事实源是引擎仓**：登记进 `engine-manifest.json`
> ownership 的栈随插件分发给所有人。`/stack` 命令族管理它们的完整生命周期。

## 生命周期能力

| 动作 | 命令 | 语义 |
|------|------|------|
| 看现状 | `/stack list` | 本地栈 + 引擎随发栈（`#` 标记）合并视图；每栈显示分层/是否随插件分发/是否被激活链占用 |
| 新建 | `/stack create <name>` | **分析项目本体** → 引擎仓建栈并登记（见下） |
| 纳管 | `/stack adopt <name>` | 项目仓内已有栈 → 搬进引擎仓（**move**：原件归档到项目 `.archived/`） |
| 修改 | `/stack edit <name>` | 引擎仓内栈的会话式修改 |
| 移除 | `/stack forget <name>` | 引擎仓去登记 + 目录归档（不删除），pack 即刻不再分发 |

## create：从项目本体长出一个栈（分析 + 填充）

三段式，一步到位可用：

1. **分析**（读项目，不臆测）：依赖清单（package.json / pom / go.mod…）→ 语言框架矩阵；scripts/CI → 构建命令；
   目录结构 → 分层特征；代码根定位 → 环境变量。汇总**栈画像**逐项选择题确认
2. **骨架**（确定性）：引擎仓生成槽位化骨架（分层/环境变量按确认值）+ ownership 登记——模板正文零栈专名，
   新建即契约校验通过
3. **填充**（会话）：按栈契约四件套写实质内容——①代码生成编排 agent + 规约技能（含 API 规约）②Gate 2
   等价规则集（CRITICAL/WARNING 分级，可 grep）③编译验证命令 ④可选脚手架参数。收口契约校验全绿

**验收口径**：激活该栈后 `/design` 的 D3 文档采用新栈规约、`/feature` 由新栈编排 agent 执行。

## adopt：项目内栈收编进引擎仓

```
/stack list                 # 确认 source: local 且不在链内（链内先 /profile off）
/stack adopt <name>
```

- 搬运后：引擎仓成为唯一事实源；**项目里的 depends / `use --stacks` 引用不用改**（引擎随发栈回退自动生效）
- 项目仓原件移入 `.archived/profiles/<name>-<时间>/`（想退回本地态：复制回去即可）
- `node_modules` 等构建产物自动排除

## edit：改引擎仓里的栈

`/stack edit <name>` → 定位引擎根 `profiles/<name>/` → 通读资产 → 列可编辑面让你选（规约/规则/编排/清单字段）
→ 修改（**槽位纪律**：正文禁项目专名，示例标 📎）→ 契约校验收口。改了 manifest 字段要提醒激活中的项目 `sync`。

## forget：移除纳管

去登记 + 目录移入引擎仓 `archived/`（不删除）。之后 pack 不再分发该栈，项目可自建同名栈接替。

## 错误与拒绝

| 码/状态 | 含义 | 处理 |
|---------|------|------|
| E-STK-4 | 名字非法 / 不是 techstack | 看 `/stack list` 核对 |
| E-STK-5 | 引擎根未定位 / 引擎仓自身 adopt | 确认 CLI 在引擎树内（或设 `APE_ENGINE_ROOT`） |
| E-STK-6 | 引擎仓已有同名栈 | 换名或先 forget |
| `status: refused` | 栈被激活链占用 | 先 `/profile off` 再试 |

> 栈契约全文与参考实现指引：[engine/03-extension-guide.md §4](../03-extension-guide.md)。
