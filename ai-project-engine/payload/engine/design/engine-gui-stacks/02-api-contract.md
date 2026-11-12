# engine-gui 技术栈管理 — 02 API 契约（D2+D3）

| 属性 | 值 |
|------|-----|
| 版本 | v1.0 |
| 日期 | 2026-10-07 |
| 输入 | [01-architecture-design.md](01-architecture-design.md) |
| 契约纪律 | 既有 REST 风格；core 契约零变更；文件查看/编辑复用 FR-D docs 端点（不另立） |

## 1. 领域模型

### 1.1 stack-summary（清单行，派生只读）

| 字段 | 类型 | 说明 |
|------|------|------|
| name / title | string | manifest profile.name/title |
| layers | string[] | stack.layers（空数组容错） |
| requiresEnv | string[] | stack.requires_env（可缺省 → []） |
| assets | {rules:n, skills:n, agents:n} | 引擎仓 profiles/<name>/ 一级子目录文件计数 |
| usedBy | {id, note, root}[] | 使用方（激活态 stacks 含本名的注册项目） |
| parseOk / parseError | boolean / string? | manifest 解析失败时 title 置空、错误带出（清单不因此中断） |

### 1.2 stack-detail（详情，派生只读）

| 字段 | 类型 | 说明 |
|------|------|------|
| name | string | |
| manifest | object | profile.yaml 原文解析结果（profile/stack/assets 节） |
| files | string[] | profiles/<name>/ 全部文件相对路径（含 .yaml/.md；树由前端按 / 分组） |
| usedBy | 同 1.1 | |
| engineProjectId | string \| null | 引擎仓注册项 id（供文件查看/编辑复用 docs 端点；未注册 → null + 前端提示注册） |

### 1.3 stack-create-request（向导请求载体）

| 字段 | 类型 | 必填 | 校验 |
|------|------|------|------|
| name | string | 是 | `^[a-z][a-z0-9-]{1,31}$` → E-STK-2 |
| title | string | 否 | 人类可读名（默认 = name） |
| layers | string[] | 否 | ⊆ {backend, frontend}（未知项 → E-STK-3）；空 → 默认 [backend] |
| requiresEnv | string[] | 否 | 每项 `^[A-Z][A-Z0-9_]*$`（非法 → E-STK-3） |

## 2. 端点契约

### 2.1 GET /api/stacks

```
200：{ok, engine:{version, root}, stacks: §1.1[]}
引擎不可用 → 503（既有 getCore 语义）
```

### 2.2 GET /api/stacks/:name

```
200：{ok, stack: §1.2}
栈不存在（引擎仓无此 techstack）→ 404 {ok:false, error:"技术栈不存在：<name>"}
```

### 2.3 POST /api/stacks — 新建落地（D-S4：不激活）

```
请求：§1.3
成功 200：{ok, stack: §1.2（新建后的详情）, check: checkProfile 报告}
失败 400：E-STK-1 已存在：engineRoot/profiles/<name>/
              | E-STK-2 栈名非法（regex）
              | E-STK-3 字段非法（layers/requiresEnv 项不符）
```

## 3. 错误码（新增族 E-STK-1~3，文案含要素）

既有 E-ROOT/E-WIZ/E-DOC/E-FIX 语义不变；栈文件编辑沿用 E-DOC-1~3（docs 端点原样）。

## 4. 测试规划

| 组 | 要点 |
|----|------|
| stack-scaffold 单测 | 骨架完整（profile.yaml 键/资产文件）；模板正文**零栈专名**（C-09 自检断言）；layers 空/多选分支；占用/名字校验 |
| stacks e2e | 清单含真栈与 usedBy；详情 files/manifest；新建（临时引擎仓 fixture）→ check 全 PASS → 重名 E-STK-1 → 非法 layers E-STK-3 |
