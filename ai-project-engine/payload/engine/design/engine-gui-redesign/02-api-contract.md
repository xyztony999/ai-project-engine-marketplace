# engine-gui 交互重设计 — 02 API 契约（D2+D3）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-09-27 |
| 输入 | [01-architecture-design.md](01-architecture-design.md) |
| 契约纪律 | 遵循 engine-cli JSON 报告契约（字段只增不删）；本机 REST 无鉴权边界（127.0.0.1）不变 |

> 📎 全文级参考实现声明（vue3-engine 等栈实名）：本文为历史设计文档，正文 JSON 示例与报错样例中的栈/项目名均为当时真实实现的实名引用（非示例），按 C-09 文件级声明约定放行。

## 1. 领域模型（D2 细化）

### 1.1 引擎设置 settings（GUI 侧持久化，~/.ai-project-engine/settings.json）

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| engineRoot | string \| null | 否 | null = 自动探测（GUI 所在仓）；设置后为绝对路径 |
| engineVersion | string | —（只读派生） | 回显用，不持久化（每次读取时重算） |

### 1.2 注册项目 project（schema 不变，重申）

| 字段 | 类型 | 说明 |
|------|------|------|
| id | string(12hex) | 稳定标识（root 指纹），改绑不变 |
| root | string | 绝对路径；**本期起可变更**（re-point） |
| note | string | 备注（空串=清除） |
| addedAt | ISO8601 | 首次注册时间（改绑保留） |

### 1.3 激活组合 activation-combo（请求载体，非持久化实体）

| 字段 | 类型 | 必填 | 校验 |
|------|------|------|------|
| business | string \| null | 是（null=纯栈态） | 存在于项目仓或引擎仓 profiles 且 type=business |
| stacks | string[] | 是（可空数组） | 每项 type=techstack（项目仓或引擎仓）；去重；上限 8（防御性） |

### 1.4 激活态（驻项目仓，读态；core 契约字段不变）

`active: string`（业务名或 ''）+ `stacks: string[]`。新增合法组合：
`('' , [])`=纯引擎态；`('', [s…])`=纯栈态；`(b, [s…])`=业务态。
mounts[].src 新增 `engine://` 前缀形态（见 01 §4.4）。

### 1.5 状态流转（激活态机）

```
纯引擎态 ──应用组合(business≠null 或 stacks≠[])──→ 业务态 / 纯栈态
业务态/纯栈态 ──应用新组合──→ 新组合态（清理重建，幂等）
业务态/纯栈态 ──off──→ 纯引擎态
（无审批/无中间态；"应用"是原子操作：预检失败则零变更）
```

## 2. API 变更总览

| 方法 | 路径 | 变更 | 对应 FR |
|------|------|------|--------|
| GET | /api/settings | **新增** | FR-R2 |
| PUT | /api/settings | **新增** | FR-R2 |
| PATCH | /api/projects/:id | **扩展**：body 增 `root?`（与 note 至少一项） | FR-R3 |
| GET | /api/projects/:id/profiles | **扩展**：结果增栈来源标注 | FR-R4 |
| POST | /api/projects/:id/activate | **新增**：组合激活（business?+stacks[]） | FR-R4 |
| POST | /api/projects/:id/use | 保留（等价 activate{business:name, stacks:depends}） | 兼容 |
| 其余全部端点 | — | 不变 | FR-R5 |

## 3. 端点契约

### 3.1 GET /api/settings

```json
200 { "ok": true, "settings": {
  "engineRoot": null,
  "effectiveRoot": "D:\\Project\\ai-project-engine",   // 解析后实际生效值（探测或显式）
  "engineVersion": "0.3.0",                            // 读失败为 null
  "source": "auto" | "manual"                          // 探测/手设
} }
```

### 3.2 PUT /api/settings `{engineRoot: string|null}`

| 步骤 | 规则 |
|------|------|
| 1 | engineRoot=null → 恢复自动探测（清设置） |
| 2 | 非 null 走 01 §3.2 校验 E-ROOT-1~4 |
| 3 | 通过 → 持久化 + 热更新 server 内 core 引用（无需重启）；失败 → 400 保留原值 |

```json
200 { "ok": true, "settings": { …同 3.1 回显… } }
400 { "ok": false, "error": "引擎位置校验失败：…（E-ROOT-2 缺少 engine-manifest.json）" }
```

### 3.3 PATCH /api/projects/:id `{note?, root?}`

| 场景 | 规则 |
|------|------|
| 仅 note | 现状不变（空串=清除） |
| 含 root | `validateRoot(root)` 锚定（引擎仓判定）；成功后仅更新 root，id/note/addedAt 不变 |
| 同 root 幂等 | 直接 200 |

```json
200 { "ok": true, "project": { "id": "…", "root": "新路径", "note": "…", "addedAt": "…" } }
400 { "ok": false, "error": "--root 不是引擎仓（既无 .claude/ 也无 profiles/）：…" }   // 透传 core.RootError
404 { "ok": false, "error": "项目不在注册表中" }
```

### 3.4 GET /api/projects/:id/profiles（扩展返回）

在现有 `result.profiles[]` 每项**只增不删**地追加：

| 新字段 | 类型 | 说明 |
|--------|------|------|
| origin | `"project"` \| `"engine"` | 该 profile 所在仓（项目/引擎；两仓同名时项目优先并双方都返回，id 唯一化 `name@engine`） |
| selectableAsStack | boolean | type=techstack 时 true（前端勾选依据） |

`result.engine`（新增顶层字段）：`{ engineRoot, engineVersion }`——前端徽标数据源。

### 3.5 POST /api/projects/:id/activate `{business, stacks}`

核心新端点。执行序（复用 useProfile 机制框架，见 01 §4.2）：

```
1. 参数校验（1.3 表）→ CheckUsageError（400）
2. check 门禁：business≠null 时逐项 check（FAIL 拒绝，报告同形 refused）；
   纯栈态对栈链执行 check 的栈级检查子集
3. 链构造：stacks = business.depends ⊕ 直选增量（保序去重，01 §4.3）
4. 挂载计划：src 双锚（engine:// / 项目相对）+ E-06 冲突预检
5. 清理旧挂载 → 层序挂载 → 写 settings/mounts/claudemd（字段与现状同形）
```

```json
200 { "ok": true, "result": {
  "tool": "engine-cli", "command": "activate", "version": "…", "root": "…", "ts": "…",
  "status": "activated",
  "combo": { "business": "gitid", "stacks": ["node-cli", "vue3-engine"] },
  "chain": ["node-cli", "vue3-engine", "gitid"],
  "mounts": [ { "layer": "vue3-engine", "src": "engine://profiles/vue3-engine/rules/x.md", "dst": ".claude/rules/x.md", "mode": "copy" } ],
  "overrides": [], "cleaned": 3, "warns": []
} }
400（参数）  { "ok": false, "error": "stacks[1] 不是技术栈：vue3-engine 是 business（E-02）" }
200（门禁拒）{ "ok": true, "result": { "status": "refused", "verdict": "FAIL", "summary": {…}, "checks": […] } }
```

## 4. core 契约新增/变更清单（engine-cli 侧）

| 项 | 类型 | 说明 |
|----|------|------|
| `core.activateCombo(root, {business, stacks})` | 新增函数 | 3.5 的实现体；useProfile 改为其薄封装 |
| `core.listProfiles(root, {engineRoot})` | 签名扩展 | 返回值增 origin/selectableAsStack/result.engine |
| `expectedMounts` / `syncMounts` / doctor D-08~D-11 | 适配 | src 支持 `engine://` 锚（解析+包含校验双分支） |
| doctor D-05 / D-06 | 判定适配 | 三态 / depends⊆stacks 包含判定（01 §4.6） |
| `engine-cli use <name>` | 兼容保留 | 行为不变 |
| `engine-cli use --stacks a,b [--with biz\|--pure]` | 新增形态 | CLI 侧组合激活（复用 activateCombo） |

## 5. 错误码（GUI 层新增，沿用「中文短句 + 括号内标识」惯例）

| 码 | 场景 | 文案示例 |
|----|------|---------|
| E-ROOT-1~4 | 引擎位置校验 | `路径不存在：D:\x（E-ROOT-1）` 等 |
| E-CMB-1 | business 不存在或非 business 型 | `business 无效：xxx 不存在或类型不符（E-CMB-1）` |
| E-CMB-2 | stacks 含非 techstack | `stacks 无效：xxx 是 business（E-CMB-2）` |
| E-CMB-3 | stacks 超上限/重复 | `stacks 数量超限（≤8）或重复（E-CMB-3）` |
| E-CMB-4 | business=null 且 stacks=[] | `空组合等价 off——请直接使用 off（E-CMB-4）` |

## 6. 测试规划（实施期执行）

| 组 | 用例（engine/gui test） |
|----|------------------------|
| 设置 | 探测默认 / 手设生效+热更新 / 非引擎路径 400 保留原值 / 恢复探测 |
| 改绑 | PATCH root 成功（id 不变）/ 非引擎仓 400 / 同值幂等 |
| 组合激活 | 纯栈激活 / 业务+直选叠加（并集保序）/ 门禁 refused 零变更 / 幂等重跑 / off 清空回纯引擎态 |
| 挂载双锚 | engine:// src 挂载+sync 重建 / 路径逃逸拒绝（engineRoot 外） |
| 回归 | 既有 6 例 e2e 全过（含 use 旧端点等价性） |
| core（engine/cli test） | activateCombo 单元 / D-05 三态 / D-06 包含判定 / E-CMB 参数族 |

## 7. 安全边界重申

- 仅 127.0.0.1、无鉴权（本机工具）——不变
- engine:// 与项目相对 src 均做解析后包含校验（防 `..` 逃逸）
- 静态文件白名单路由不变；PUT settings 的 engineRoot 经结构校验后方入 core 加载路径
