# engine-gui 能力增强 — 02 API 契约（D2+D3）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-07 |
| 输入 | [01-architecture-design.md](01-architecture-design.md) |
| 契约纪律 | 遵循 engine-gui 既有 REST 风格（127.0.0.1 无鉴权、JSON、projectAction 包装）；字段只增不删；core 契约零变更 |

## 1. 领域模型（D2 细化）

### 1.1 向导请求 wizard-request（请求载体，非持久化实体）

| 字段 | 类型 | 必填 | 校验 |
|------|------|------|------|
| name | string | 是 | `^[a-z][a-z0-9-]{1,31}$`（与 CLI profile 命名规则一致）→ E-WIZ-2 |
| title | string | 否 | 人类可读名（默认 = name）；空串=用默认 |
| parentDir | string | 否 | 绝对路径，须存在且为目录 → E-WIZ-3；默认 `D:\Project`（server 常量，settings 可覆写——见 §6） |
| idea | string | 否 | 想法描述（≤8KB），非空则落 idea.md（D-W5） |
| note | string | 否 | 注册备注 |
| stacks | string[] | 是 | 可多选；来自引擎目录（§3.2）；空数组且无业务=仅建仓不激活（合法：用户可只要骨架） |
| business | string | 否 | 缺省 = name（新仓以自身为业务 profile） |

### 1.2 流水线状态 pipeline-state（派生只读，解析 INDEX.md）

| 字段 | 类型 | 说明 |
|------|------|------|
| current | string \| null | 首个非 complete 阶段 id；全 complete → `"delivered"`；无 INDEX → null |
| nextCommand | string \| null | current 对应命令（/design、/feature、/validate），见命令映射表 |
| stages | stage[] | `{id, title, status: pending\|in_progress\|complete\|skipped, command}` |
| reason | string \| null | 降级原因（无 INDEX / 解析失败），供前端提示 |

### 1.3 历史条目 history-entry（jsonl 行结构）

| 字段 | 类型 | 说明 |
|------|------|------|
| ts | ISO8601 | 服务端时间 |
| action | enum | `wizard\|activate\|off\|sync\|fix\|doc-edit` |
| combo | object \| null | `{business, stacks[]}`（wizard/activate/off 记录；sync/fix/doc-edit 为 null） |
| summary | string | 一行摘要（如"激活 demo-app ⊕ [所选栈] → activated"） |
| result | string | 终态（activated/off/synced/refused/fail） |
| detail | object | 当次报告瘦身版（mounts 数、warns 数、refused reason 等标量；全文不落盘） |

### 1.4 修复动作 fix-action

| 字段 | 类型 | 说明 |
|------|------|------|
| code | string | 白名单键（首期 `E-07`）→ 未知 code = E-FIX-1 |
| payload | object | E-07: `{key: string(ENV 名), value: string}`；key 需匹配当次报告缺失项 |

## 2. 状态模型：向导产仓的激活态（复用既有三态）

新仓落地即处 **业务态**（business=<name> + stacks 挂载成功）或 **纯栈态**（stacks 非空、business
拒用），与既有 doctor D-05 三态判定无缝；激活被拒则停在**纯引擎态**（骨架已建、settings 未写
ACTIVE_*）——驾驶舱/文档/历史功能对三态全部可用（无激活依赖）。

## 3. 端点契约

### 3.1 POST /api/projects/wizard — 孵化向导落地

```
请求：§1.1 wizard-request
成功 200：{ok, project: registry 条目, report: activateCombo 报告 | null（未激活）,
          pipeline: §1.2（新仓 INDEX 解析结果，前端落详情页即用）}
失败 400：{ok:false, error: "E-WIZ-1 目标目录已存在且非空：<path>"
                        | "E-WIZ-2 项目名非法：<name>（^[a-z][a-z0-9-]{1,31}$）"
                        | "E-WIZ-3 父目录不存在或非目录：<dir>"
                        | "E-WIZ-4 栈校验失败：<E-CMB 原文>"}
半成 200：{ok:true, project, report:{status:'refused', reason, ...}}  ← D-W6：仓已建，激活被门禁拒
```

### 3.2 GET /api/engine/catalog — 向导选栈数据源

```
200：{ok, engine:{version, root}, stacks:[{name, title, origin:'engine'}], templates:[]}
     stacks = 引擎 profiles/ 下 selectableAsStack 的 techstack（srcRootFor 引擎锚解析）
     templates 为未来"业务模板"预留位（本期恒空数组，字段先立）
```

### 3.3 GET /api/projects/:id/pipeline — 驾驶舱数据

```
200：{ok, pipeline: §1.2}（无 INDEX → current=null + reason，不报错）
项目不存在 → 404（既有 projectAction 语义）
```

### 3.4 PUT /api/projects/:id/doc — 文档保存（FR-D）

> 既有读端点 `GET /api/projects/:id/doc` 响应**新增派生字段** `editable: boolean`（按本节三闸
> 规则计算，前端据此显隐 [编辑]；字段只增，向后兼容）。

```
请求：{path: 相对项目仓根, content: string}
成功 200：{ok, path, bytes}
失败 400：E-DOC-1 路径越界（白名单外）| E-DOC-2 内容超限（>512KB）| E-DOC-3 扩展名不允许（仅 .md/.yaml）
```

### 3.5 POST /api/projects/:id/fix — 白名单修复（FR-F）

```
请求：§1.4 fix-action
成功 200：{ok, fixed:{code, note}, report: 修复后重跑的 check/doctor 新报告}
失败 400：E-FIX-1 未知修复码 | E-FIX-2 payload 非法（如 key 与报告缺失项不符）
```

### 3.6 GET /api/projects/:id/history?limit=50 — 历史时间线（FR-H）

```
200：{ok, entries: §1.3[]（倒序，默认 50，上限 200）}
无历史文件 → entries: []（不报错）
```

## 4. 命令映射表（lib/pipeline.js 固化，对齐 01-pipeline-definition）

| 阶段 | command | 说明 |
|------|---------|------|
| D0-D4 | `/design` | 设计段整体入口（断点续跑自动判定） |
| gate1 | `/validate` | 设计→代码门控 |
| B1-B7 | `/feature` | 后端代码生成 |
| F1-F4 | `/feature` | 前端（同入口，栈内分流） |
| gate2 | `/validate` | 交付门控 |

## 5. 错误码汇总（新增族）

| 码 | 端点 | 文案要素 |
|----|------|---------|
| E-WIZ-1~4 | wizard | 见 §3.1（目录占用/名字/父目录/栈透传） |
| E-DOC-1~3 | doc | 越界/超限/扩展名 |
| E-FIX-1~2 | fix | 未知码/payload 不符 |

既有 E-ROOT / E-CMB / E-02 等语义不变；向导内部复用 activateCombo 时其错误原样透传（E-WIZ-4 包裹）。

## 6. 设置项扩展（settings.json 增可选键，向后兼容）

| 键 | 类型 | 默认 | 说明 |
|----|------|------|------|
| defaultParentDir | string | `"D:\\Project"` | 向导默认父目录（设置页暴露；registry/引擎位置语义不变） |

## 7. 测试规划（gui/test 扩展）

| 组 | 用例要点 |
|----|---------|
| scaffold 单测 | 骨架完整性（目录树/profile.yaml 字段/INDEX 阶段表）；幂等（空目录重跑）；name 校验 |
| pipeline 单测 | 标准 INDEX 解析（current/nextCommand/stages）；无 INDEX/坏 frontmatter 降级；未知阶段容错 |
| fixes 单测 | E-07 env 合并写（保留既有键）；未知 code E-FIX-1；key 与缺失项不符 E-FIX-2 |
| history 单测 | 追加/倒序读取/500 条滚动截断 |
| wizard e2e | 临时目录全链路：建仓→激活（真栈）→注册→pipeline 可读→history 有 wizard 条目；拒绝路径（占用目录 E-WIZ-1；门禁拒→半成 200） |
| doc 写 e2e | 白名单内保存成功 + 越界/超限/扩展名三拒 |
