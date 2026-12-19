# D4 交互设计（design skill 分册）

> **前置**：Profile 绑定第 0 步与全文级 📎 示例声明（demo）见 `SKILL.md`——进入本文件前绑定已完成、槽位已替换，本文件不重复执行。

## D4: 交互设计

> 来源：前端交互设计规格（历史版本整合）。读取后端设计文档，推断前端页面结构，与用户交互确认后输出字段级 PageSpec 文档。

### D4 概述

本阶段读取后端设计文档（`{ws.api}/{module}`），自动推断前端页面结构，生成字段级 PageSpec 文档。所有疑问在生成阶段与用户逐一确认，确认后输出最终 PageSpec 供代码生成阶段消费。

> **组件映射表适用范围**：下文推断规则中的组件映射（DataListPage/DataCardPage/modalSelect 等）适用于 vue3-engine 栈（📎 组件名为中性示例名）；异栈项目由该栈 profile 提供等价映射表。

### D4 执行流程

```
1. 读取设计文档
2. 解析模块元信息、领域模型、接口设计、枚举定义
3. 按推断规则生成 PageSpec 初稿
4. 逐项与用户确认（7 个确认项）
5. 根据用户反馈修正 PageSpec
6. 输出最终 PageSpec 文档
7. 输出校验（机械自检表 → 逐条核查）
```

### Step 1：读取设计文档

设计文档路径：`{ws.api}/{module}/`

读取模块下的 `.md` 文件，重点提取：
- 模块设计概述（1.x 节）
- 领域模型 / 表结构 / 字段定义（2.x / 4.x 节）
- 接口设计 / 请求参数 / 响应字段（4.x 节的接口详情）
- 枚举定义（3.3 节）
- 状态机（2.2 节）
- operList 计算规则（4.x 节接口详情中的 operList 部分）

### Step 2：解析并推断

#### 2.1 识别业务类型

| 判断依据 | 业务类型 | 标记 |
|---------|---------|------|
| 子域声明为"主数据" + 无 MQ 事件 + 无状态机流转 | 主数据 | `master_data` |
| 有完整状态机（已保存→审批中→审批通过/驳回）+ MQ 事件 | 业务单据 | `business_doc` |
| 状态依附主单据 + 有申请类型 + 审批流程 | 申请单据 | `application_doc` |

#### 2.2 识别页面类型

默认 `config` 类型。以下情况标记为 `hybrid`：
- 列表页有 Tab 切换 → `DataCardPage`（layout: 'tab'）
- 列表页有左树右表 → `DataCardPage`（layout: 'horizontal'）
- 详情页有多个独立区块需组合 → hybrid DetailPage
- 大厅页面 → 默认 `hybrid`

以下情况标记为 `code`：
- 有拖拽、画布、流程图等复杂交互
- 有实时试算/动态公式
- 第三方组件深度集成

### Step 3：推断规则

#### 3.1 列表页推断

**查询条件推断**：

| 参数特征 | 推断组件 | 查询方式 |
|---------|---------|---------|
| String + 字段名含 Name/Code | input | like |
| String + 枚举字段 | select | eq |
| INT(1) 标志位 | select | eq |
| 日期字段 | dateRange | between |
| 关联 ID 字段 | select | eq（从 options 接口获取） |

**表格列推断**：

| 字段特征 | 推断列类型 | 附加配置 |
|---------|----------|---------|
| 所有列表 | index | width: 60 |
| 编码/编号字段 | link | width: 180-200, fixed: left |
| 名称字段 | text | width: 180-200 |
| 枚举字段 | dict | dictType |
| 状态字段 | dict | dictType + colorTag: true |
| 金额字段 | amount | align: right, currency |
| 单价字段 | amount | align: right, currency (precision: 8) |
| 日期时间字段 | text | width: 180 |
| operList | action | fixed: right |

列顺序：序号 → 编码（fixed: left）→ 名称 → 业务分类/类型 → 状态 → 金额/日期 → 操作（fixed: right）

**状态颜色标签**：

| 状态语义 | 颜色方案 |
|---------|---------|
| 草稿/编制中 | gray |
| 进行中/审批中 | blue |
| 已完成/已通过/成功 | green |
| 已驳回/已拒绝 | red |
| 已关闭/已终止 | gray |
| 已流标/异常 | orange |

**工具栏推断**：

| 条件 | 按钮 |
|------|------|
| 有 save 接口 | 新增 |
| 有 delete 接口 | 批量删除 |
| master_data 类型 | 导出 |

**operList 推断**：

核心原则：前端维护完整按钮集合及事件映射，按钮可见性由后端 `operList` 返回值控制。

详情跳转：通过列表页编码/编号列的链接点击跳转，detail 操作不在 operList 中显示为按钮。

#### 3.2 表单页推断

**表单字段推断**：从 SaveAO 请求参数推断，排除 id/version/审计字段/系统生成字段。

**组件类型推断**：

| 字段特征 | 推断组件 |
|---------|---------|
| String + 枚举 | select |
| Date / DateTime | DatePicker |
| BigDecimal / 金额 | InputNumber (precision: 2) |
| BigDecimal / 单价 | InputNumber (precision: 8) |
| BigDecimal / 税率 | InputNumber (precision: 4) |
| INT(1) 标志位 | switch |
| String + 长文本 | textarea |
| 附件字段 | upload |
| 对象_id + code + name 成组 | modalSelect |
| 普通文本 | input |

**字段分组推断**：主表非冗余字段→基本信息，SaveAO 子数组→对应 Card，附件列表→附件信息

**表单类型**：< 5 字段 → Dialog，≥ 5 字段 → 独立页面

**表单按钮推断**：

| 业务类型 | 按钮组合 |
|---------|---------|
| master_data | 保存 / 取消 |
| business_doc 草稿 | 保存 / 提交 / 取消 |
| application_doc | 提交 / 取消 |

#### 3.3 详情页推断

**Card 划分推断**：主表字段→detail Card，子表→list Card，审批记录→list Card，操作日志→list Card

#### 3.4 业务类型适配规则

| 维度 | master_data | business_doc | application_doc |
|------|------------|-------------|----------------|
| 列表查询 | 简单查询 + options | 状态筛选 + 时间范围 | 状态筛选 + 关联单据 |
| 表单 | 纯 CRUD，无审批 | save + submit 两步 | 申请表单 + 审批流程 |
| 详情 | 无审批记录 Card | 有审批记录 + 操作日志 | 有审批历史 + 申请详情 |

#### 3.5 复杂分步表单设计规范

当业务单据字段超过 20 个或涉及多个独立子对象时，使用分步表单（多路由方案）。

**步骤划分原则**：按语义聚合、子对象独立、复杂配置最后、步骤数 3-5

**后端接口要求**：
- 按业务语义命名的多个 save 接口（每步一个）
- generate-id 接口（首步进入前调用）
- step_complete_status 字段（VARCHAR(N)，位标记）
- submit 前置校验所有位均为 1

**前端步骤交互规则**：多个独立路由页面，DataCardPage + FlowGuideCard，按钮区统一位于表单页顶部右侧。

**按钮行为**：

| 按钮 | 行为 |
|------|------|
| 保存 | 校验通过+持久化+留在当前页 |
| 下一步 | 校验+持久化+置位+router.push(nextUrl) |
| 上一步 | dirty检测+router.push(prevUrl)，不调后端 |
| 提交 | 校验+持久化+校验所有位=1+submit+跳转列表页 |
| 取消 | dirty检测+router.back() |

#### 3.6 下拉数据源获取规范

- 域内字典枚举：`POST /{domain}/dict/batch`
- 外部域数据源：`POST /{domain}/{resource}/proxy/{target}`（域内透传）
- modalSelect 选择器交互：弹窗选择 + 自动带出 code+name

#### 3.7 币种/货币显示配置

金额字段自动推断 currency 配置，默认 CNY，precision: 2（金额）或 8（单价）。支持静态默认和动态绑定两种模式。

### Step 4：交互确认

生成 PageSpec 初稿后，必须与用户逐项确认以下 7 个方面：

1. **模块元信息**：编码、App、业务类型、页面类型
2. **查询条件**：字段、组件、查询方式
3. **表格列**：显示/隐藏、列顺序、固定列
4. **operList**：操作按钮、权限 key
5. **表单分组**：Card 分组、字段归属、条件显隐、表单类型、按钮组合
6. **详情 Card**：Card 划分、子表列选择、数据源
7. **页面类型覆盖**：是否需要 hybrid/code 覆盖

### Step 5：输出 PageSpec

确认完成后，输出 PageSpec 文档到：

```
{ws.interaction}/{usertype}/{module}/{module}.md
```

> **文案约束（ER-04）**：PageSpec 中出现的按钮文字 / 提示语 / placeholder / 空状态 / 确认框文案等用户可见文案（以及给用户的指引、提示、警告）必须用人话写——直白、有信息量、用户视角，说清结果与下一步；禁 emoji/感叹号堆叠、空洞夸赞与同义反复、系统腔/翻译腔（详见 `.claude/rules/engine-rules.md` ER-04 与激活栈规则的文案落地节）。文档与示例不得写真实服务器地址、端口、账号密码、token、wrangler 配置等敏感信息（ER-05）。

### 交互质量检查清单

> 来源：前端交互检查清单（历史版本整合）。141 项逐条检查清单。

| 章节 | 编号范围 | 项数 |
|------|---------|------|
| 第1节 模块元信息 | FX-001 ~ FX-005 | 5 |
| 第2节 Action定义 | FX-006 ~ FX-016 | 11 |
| 第3节 字典Key清单 | FX-017 ~ FX-020 | 4 |
| 第4节 列表页 | FX-021 ~ FX-051 | 31 |
| 第5节 表单页 | FX-052 ~ FX-112 | 61 |
| 第6节 详情页 | FX-113 ~ FX-121 | 9 |
| 第7节 路由定义 | FX-122 ~ FX-125 | 4 |
| 第8节 全局一致性 | FX-126 ~ FX-137 | 12 |
| 第9节 文档版本与变更记录 | FX-138 ~ FX-141 | 4 |

---
