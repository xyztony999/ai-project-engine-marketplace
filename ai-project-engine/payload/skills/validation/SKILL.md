---
name: validation
description: 验证技能 - Gate 1(设计→代码门控) 和 Gate 2(代码→交付门控)，检查项按激活链分层组装
---

# 验证技能（引擎核心）

## Profile 绑定（执行本 skill 前的第 0 步）

1. 读 `.claude/settings.json`：env.ACTIVE_PROFILE / ACTIVE_STACKS。未激活 → Gate 1 可对裸工作区执行；Gate 2 需激活（代码扫描依赖栈规则），提示 /profile use。
2. 读激活链 manifest；槽位替换同 design skill（{ws.*}/{stack.*} 等）。
3. **规则分层组装（FR-D2）**：检查项 = 引擎机制（`.claude/rules/engine-rules.md` ER/GR 条目）⊕ 激活栈规则（`profiles/{stack}/rules/*.md`）⊕ 业务规则（激活 profile 的 rules/）。下文各清单为对应层的**执行清单**。

> 📎 **全文级参考示例声明（demo）**：正文中的示例代码/路径/组件名（demo_order 等）均为中性示例。

## 流水线位置

本技能在端到端流水线中执行2个门控检查：
- **Gate 1**: D4完成后、B1之前（设计→代码门控）
- **Gate 2**: B7+F4完成后（代码→交付门控）

/fix 修复模式的轻量验证由 fix skill 执行（只扫改动文件、只跑受影响的测试），不调用本技能；需要全量门控时用 /validate。

---

## Gate 1: 设计→代码门控

> **编号源声明**：Gate 1 产物质量检查项的唯一编号源是 `.claude/rules/engine-rules.md` 的 G1-01~G1-11；本节三大检查块（PRD 就绪 / API 文档完整性 / 前后端契约）是其执行展开。design skill 的 S 系列（S1~S8）是设计侧阶段完成度预检，两套编号不混用。

### 检查项

#### 1. PRD就绪检查

##### 第一层：通用必检项（所有类型）

| # | 检查项 | 通过标准 | 缺失影响 |
|---|--------|----------|----------|
| G1 | 业务目标 | 明确说明解决什么问题、为谁 | 无法确定功能类型和边界 |
| G2 | 功能范围 | 有明确的做什么/不做什么 | 无法确定接口边界 |
| G3 | 角色定义 | 列出参与角色及其职责 | 无法确定接口权限 |
| G4 | 领域对象 | 识别出核心实体/概念 | 无法建立数据模型 |
| G5 | 对象关系 | 对象间有关联描述 | 无法确定主子表和接口结构 |

##### 第二层：按类型必检项

| # | 检查项 | 适用类型 | 通过标准 | 缺失影响 |
|---|--------|----------|----------|----------|
| T1 | 业务字段 | 主数据/业务流程/台账 | 列出对象的关键属性 | 无法设计请求/响应结构 |
| T1a | 被引用关系 | 所有类型 | 明确是否被其他流程引用 | 无法确定是否需要服务接口 |
| T2 | 状态流转 | 业务流程 | 有状态定义和流转路径 | 无法设计状态相关接口 |
| T3 | 审批规则 | 业务流程 | 有审批角色和条件 | 无法设计审批/驳回接口 |
| T4 | 查询筛选条件 | 台账 | 有筛选维度说明 | 无法设计查询接口参数 |
| T5 | 导出需求 | 台账 | 有导出字段和格式要求 | 无法设计导出接口 |
| T6 | 对接系统 | 集成对接 | 有外部系统标识和接口方式 | 无法设计入站/出站接口 |
| T7 | 数据映射 | 集成对接 | 有字段转换规则 | 无法设计数据转换逻辑 |
| T8 | 幂等策略 | 集成对接 | 有重复处理规则 | 无法保证数据一致性 |
| T9 | 输入输出规格 | 工具 | 有明确的输入参数和输出格式 | 无法设计 execute 接口 |

##### 第三层：加分项（缺失不阻塞，但影响质量）

| # | 检查项 | 说明 |
|---|--------|------|
| N1 | 非功能性要求 | 性能、并发、数据量级 |
| N2 | 异常场景 | 错误处理和降级策略 |
| N3 | 业务规则细节 | 校验规则、计算逻辑 |
| N4 | 历史需求 | 状态变更追溯、操作日志 |

---

#### 2. API文档完整性

##### 第1章：模块设计概述

| 编号 | 检查项 |
|------|--------|
| CH1-001 | 业务背景含三要素：解决的业务问题、服务的用户角色、产生的业务价值 |
| CH1-002 | 边界说明"做什么"已填写，内容非空 |
| CH1-003 | 边界说明"不做什么"已填写，内容非空 |
| CH1-004 | 设计决策表格已填充，每条决策含决策点/选择/理由 |
| CH1-005 | 混合模式声明已填写 |
| CH1-006 | 领域对象总览已标注角色（聚合根/实体/值对象） |
| CH1-007 | 子流程表已填充（含触发条件和所属聚合根） |
| CH1-008 | 关联领域对象表已填充 |
| CH1-009 | 关联领域对象表中无"服务集成关系"对象 |
| CH1-010 | 上游/下游集成关系表已填充 |
| CH1-011 | 上下文映射说明列无技术实现词汇 |
| CH1-012 | 数据同步方向归属正确 |

##### 第2章：跨聚合根设计（多聚合根时检查）

| 编号 | 检查项 |
|------|--------|
| CH2-001 | 聚合根关系图存在，关系方向明确 |
| CH2-002 | 跨聚合根不变量表格已填充 |
| CH2-003 | 跨聚合根编排表格已填充 |
| CH2-004 | 跨聚合根一致性通过领域事件+MQ保证 |

##### 第3章：应用/基础设施层设计

| 编号 | 检查项 |
|------|--------|
| CH3-001 | 基础路径已确认（/{domain}） |
| CH3-002 | HTTP方法：业务接口统一POST |
| CH3-003 | 响应格式：统一 Result\<T\> 包装 |
| CH3-004 | 路径格式：/{domain}/{resource}/{action} 三级路径 |
| CH3-005 | operList规则已声明 |
| CH3-006 | 权限守卫规则已声明 |
| CH3-007 | 用户类型标注规则已声明 |
| CH3-008 | 依赖方表格已填充 |
| CH3-009 | 被依赖方表格已填充 |
| CH3-010 | 角色定义表已填充 |
| CH3-011 | 操作权限矩阵已填充 |
| CH3-012 | 数据权限规则表已填充 |
| CH3-013 | 枚举引用清单已填充 |
| CH3-014 | 每个引用枚举标注了来源池 |
| CH3-015 | 错误码定义已填充，含权限拒绝错误码 |
| CH3-016 | 配置项已填充（按需） |

##### 第4章：聚合根详细设计（每聚合根检查）

| 编号 | 检查项 |
|------|--------|
| CH4-001 | 混合模式声明表已填充 |
| CH4-002 | 表结构组合已列出 |
| CH4-003 | 领域对象已标注角色 |
| CH4-004 | 对象关系已定义 |
| CH4-005a | 审计字段（created_by/name/time, updated_by/name/time）：主表必选 |
| CH4-005b | 乐观锁 data_version：主表必选 |
| CH4-005c | 软删除 delete_sign：主表必选 |
| CH4-005d | 业务编码 code：主表必选 |
| CH4-005e | 业务编号 number：选填 |
| CH4-005f | 来源标识 source/source_id：按需 |
| CH4-005g | manage_mode：不需要 |
| CH4-006 | 业务字段表已填充 |
| CH4-007 | 主键命名：{module}_id，禁止裸id |
| CH4-008 | 主键类型VARCHAR(32)，禁止AUTO_INCREMENT |
| CH4-009 | 状态/分类/类型等字段定义为枚举 |
| CH4-010 | 每个枚举字段已对照枚举池检查 |
| CH4-011 | 已在池中的枚举标注来源 |
| CH4-012 | 不在池中的枚举已与用户确认并写入池 |
| CH4-013 | 枚举池中无重复定义 |
| CH4-014 | 冗余字段逐对象完成标准字段组检查 |
| CH4-015 | 部门字段已从角色定义和数据权限中提取 |
| CH4-016a | 关联主体冗余成组：{xxx}_id+{xxx}_code+{xxx}_name 同时冗余（如作者：author_id+author_code+author_name） |
| CH4-016b | 展示字段冗余成组：引用方的展示用字段整组冗余，不单抄一个 |
| CH4-016c | 带换算的冗余成组：{xxx}_id+{xxx}_code+{xxx}_name+{xxx}_rate 同时冗余 |
| CH4-016d | 归属方冗余成组：{owner}_id+{owner}_code+{owner}_name 同时冗余 |
| CH4-016e | 组织/部门冗余：org_id+org_name成组 |
| CH4-016f | 上游记录冗余：{source}_id必须冗余 |
| CH4-017 | 数据溯源表已填充 |
| CH4-018 | 领域不变量已列出 |
| CH4-019 | 领域服务表已填充 |
| CH4-020 | 业务规则常量表已填充 |
| CH4-021 | 标签池定义表已填充 |
| CH4-022 | 无标签时标注"本聚合根无标签池" |
| CH4-023 | 状态定义表已填充 |
| CH4-024 | 状态流转表已填充 |
| CH4-025 | 混合模式下审批类状态处理正确 |
| CH4-026 | 驳回与撤回选项已确认 |
| CH4-027 | 状态历史需求已确认 |
| CH4-028 | 子流程清单已填充 |
| CH4-029 | 子流程I/O契约表已填充 |
| CH4-030 | 子流程内部状态模型已定义 |
| CH4-031 | 子流程内部接口设计已展开 |
| CH4-032 | 子流程内部领域模型已按需展开 |
| CH4-033 | 接口清单按三层模型分组 |
| CH4-034 | 管理接口表已填充 |
| CH4-035 | 服务接口表已填充 |
| CH4-036 | 自管模式有子流程时含workflow-callback服务接口 |
| CH4-037 | 每个写操作接口已标注适用权限范围 |
| CH4-038 | 动作接口清单已填充 |
| CH4-039 | 每个管理接口均有对应动作接口 |
| CH4-040 | 动作接口无独立HTTP端点 |
| CH4-041 | 服务依赖清单已填充 |
| CH4-042 | 服务依赖与接口方法规格引用一致 |
| CH4-043 | 请求参数表已填充 |
| CH4-044 | 分页接口AO含pageNum/pageSize |
| CH4-045 | 响应表已填充 |
| CH4-046 | 字典字段同时返回key和value |
| CH4-047 | 业务流程类详情接口返回operList |
| CH4-048 | 主数据类含options接口 |
| CH4-049 | 枚举字段注释列出所有枚举值 |
| CH4-050 | 枚举字段不内联定义枚举值表 |
| CH4-051 | 业务规则已列出 |
| CH4-052 | 跨接口复用规则已提取 |
| CH4-053 | 校验规则表已填充 |
| CH4-054 | 写操作接口包含权限校验规则 |
| CH4-055 | 错误码格式符合{BIZ}_{OBJECT}_{ERROR} |
| CH4-056 | 服务方法规格表已填充 |
| CH4-057 | 触发来源仅用于审计日志 |
| CH4-058a | 业务单据写操作事务边界：onsProducerService.send+TransactionTemplate |
| CH4-058b | 主数据写操作事务边界：仅TransactionTemplate |
| CH4-058c | 撤回操作事务边界：仅TransactionTemplate |
| CH4-059a | 业务单据写操作MQ：默认发送 |
| CH4-059b | 撤回/主数据写操作MQ：默认不发送 |
| CH4-060 | 标签重建标注正确 |
| CH4-061 | 处理步骤采用增量diff更新 |
| CH4-062 | 标签diff无变更时零DB写入 |
| CH4-063 | 操作日志需求已确认 |
| CH4-064 | 跨接口复用规则表已填充 |
| CH4-065 | 枚举定义表只列出引用，不重新定义 |
| CH4-066 | 领域事件表已填充 |
| CH4-067 | MQ消息结构已补充 |
| CH4-068 | businessType格式正确：{module}_{resource}_{action} |
| CH4-069 | 业务单据：所有写操作已确认MQ事件 |
| CH4-070 | 主数据：默认不发MQ，已确认 |
| CH4-071 | 仓储契约表已填充 |
| CH4-072 | 关联域调用表已填充 |
| CH4-073 | 关联领域对象与关联域调用一一对应 |

##### 第5章：模块清单汇总

| 编号 | 检查项 |
|------|--------|
| CH5-001 | 对外服务清单已填充 |
| CH5-002 | 主数据对外服务含options+detail+list |
| CH5-003 | 业务单据对外服务含detail+审批回调 |
| CH5-004 | SQL清单已填充 |
| CH5-005 | DDL已基于领域模型生成 |
| CH5-006 | 字段COMMENT与对象字段表一致 |
| CH5-007 | 标准字段按conventions补充 |
| CH5-008a | 主键禁止裸id |
| CH5-008b | 主表主键命名：{module}_id |
| CH5-008c | 子表外键字段名与父表主键一致 |
| CH5-009 | 主键类型VARCHAR(32)，禁止AUTO_INCREMENT |
| CH5-010 | 字符集utf8mb4+引擎InnoDB |
| CH5-011 | 索引命名合规，单表<=5个 |
| CH5-012 | VARCHAR>255字段未建索引 |
| CH5-013a | 金额字段DDL类型DECIMAL(20,6) |
| CH5-013b | 数量字段DDL类型DECIMAL(20,6) |
| CH5-013c | 整数状态码字段DDL类型VARCHAR(32) |
| CH5-013d | 布尔/标志位字段DDL类型INT(1) |
| CH5-014 | 扩展表_ext DDL符合规范 |
| CH5-015 | 标签表_tag DDL符合规范 |
| CH5-016 | 附件表_attach DDL符合规范 |
| CH5-017 | 操作日志表_log DDL符合规范 |
| CH5-018 | 审批记录表_approval DDL符合规范 |

##### 全局一致性检查

| 编号 | 检查项 |
|------|--------|
| GL-001a | 文档头日期>=更新记录最新条目日期 |
| GL-001b | 必填章节存在且内容非空 |
| GL-002 | 选填/不填章节已注明跳过原因 |
| GL-003 | 混合模式声明与确认结果一致 |
| GL-004 | 领域对象总览与Ch4一一对应 |
| GL-005 | 子流程与Ch4一一对应 |
| GL-006 | 关联领域对象与Ch4关联域调用一一对应 |
| GL-007 | Ch3角色与Ch4状态流转允许角色一致 |
| GL-008 | Ch3依赖方与Ch4领域事件消费方一致 |
| GL-009 | 接口路径全部为三级路径格式 |
| GL-010 | HTTP方法统一POST |
| GL-011 | 响应格式统一Result\<T\> |
| GL-012 | 写操作接口全部包含权限校验规则 |
| GL-021 | API文档引用的所有枚举在枚举池有定义 |
| GL-022 | 枚举池无重复定义 |
| GL-026 | 所有枚举字段均来源于枚举池 |
| GL-027 | 每个枚举引用标注了来源池文件名+章节号 |
| GL-028 | 系统/业务枚举引用指向正确池文件 |
| GL-029 | detail接口AO含withXxx布尔开关 |
| GL-030 | 主表查询不受开关影响，子表查询包裹在if块中 |
| GL-031 | 主数据类含options接口 |
| GL-032 | 枚举字典统一走dict/batch，禁止独立端点 |

---

#### 3. 前后端契约一致性

| 编号 | 检查项 |
|------|--------|
| CT-001 | API路径与PageSpec中的Action路径对齐 |
| CT-002 | 请求/响应字段与页面字段对应 |
| CT-003 | 枚举值在前后端一致 |
| CT-004 | Action表中所有Action在API文档中有对应接口 |
| CT-005 | 列表页列字段来源于API的ListVO |
| CT-006 | 表单页字段来源于API的SaveAO |
| CT-007 | 字典Key与后端枚举类对应 |
| CT-008 | 分步表单时API含generate-id和save-{business}接口 |

---

### 结果判定

- **PASS**: 所有CRITICAL检查通过
- **WARN**: 非CRITICAL项存在问题，列出供用户确认
- **FAIL**: CRITICAL项检查失败，阻断流程

---

## Gate 2: 代码→交付门控

### 检查项

> **分层说明**：引擎机制条目见 `.claude/rules/engine-rules.md`（GR-01~06：扫描必执行/编译必过/E2E 必补/前后端契约对齐）。以下 **BE-xx 清单为后端激活栈的执行清单**（规则正文与 G2-xx 对照见激活栈 rules——`{stack.validation.rules}`；BE-xx 与 G2-xx 编号体系独立、内容互补——本文=可执行 grep 动作，彼文=规则语义）；前端清单对应前端栈的 selfcheck（F-xx）。异栈激活时以该栈 rules 替换本节清单执行。

#### 1. 后端规则扫描（34项CRITICAL）

| 编号 | 检查项 | 检查方式 |
|------|--------|----------|
| BE-01 | 禁止 `@Transactional` | grep -r "@Transactional" {service}-core/src/main/java/ |
| BE-02 | 禁止 core 层直接注入 Feign Client | grep -r "@FeignClient" {service}-core/src/main/java/ |
| BE-03 | 禁止手动设置审计字段 | grep -r "setCreatedBy\|setUpdatedBy" {service}-core/src/main/java/ |
| BE-04 | 禁止 `@Autowired` | grep -r "@Autowired" {service}-core/src/main/java/ |
| BE-05 | 禁止 catch 通用异常后吞掉 | grep -n "catch (Exception" {service}-core/src/main/java/ |
| BE-06 | 批量插入前必须手动设置主键 | 搜索insertBatchSomeColumn，检查前面是否有set{SubModule}Id(gidService.nextId()) |
| BE-07 | Consumer 禁止直接注入 Feign Client | 搜索extends AbstractConsumer后检查注入字段 |
| BE-08 | Adapter 接口禁止 `Port` 后缀 | grep -r "Port " {service}-core/src/main/java/ |
| BE-09 | FeignClient 必须是 public 顶层接口，禁止内部接口 | 检查adapter/feign/目录 |
| BE-10 | FeignAdapter 必须检查 result.isSuccess() 并抛 BizException | 检查adapter/impl/下所有FeignAdapter |
| BE-11 | 禁止 Adapter 实现包名使用 port、iam 等自定义名 | 确认adapter/下仅存在feign/、impl/、mock/子包 |
| BE-12 | 禁止硬编码状态码字面量 | grep -rn '"[0-9]\{2\}"' --include="*.java" |
| BE-13 | 枚举方法名必须统一为 getLabel()+getLabelByCode() | grep -rn "getName()\|getNameByCode()\|getValue()" --include="*.java" {path}/enums/ |
| BE-14 | 枚举字段名必须统一为 code+label | grep -rn "private.*String.*name\|private.*String.*value\|private.*String.*desc" --include="*.java" {path}/enums/ |
| BE-15 | VO.setting() 禁止硬编码枚举映射 | grep -rn '? ".*" : ' --include="*.java" {path}/vo/ |
| BE-16 | 禁止 DictVO / 自建字典 VO，必须使用 SelectOption | grep -rn "DictVO\|dictVO" --include="*.java" |
| BE-17 | list VO 必须含 createdBy + operList | 逐一检查list VO |
| BE-18 | detail VO 必须含 operList | 检查detail VO |
| BE-19 | OperResolverService 必须实现接口 | grep -rn "class.*OperResolverService" --include="*.java" |
| BE-20 | list 接口必须加 @DataResponseTransfer | grep -rn "@PostMapping.*list" --include="*.java" {path}/controller/ |
| BE-21 | Adapter 接口定义禁止在 adapter 模块 | find {path}/../*-adapter/ -name "*Adapter.java" |
| BE-22 | Adapter 接口方法禁止单字段参数 | 检查Adapter方法签名 |
| BE-23 | core 模块禁止依赖其他 core | 检查pom.xml中是否有其他*-core依赖 |
| BE-24 | Adapter 接口禁止 Port 后缀 | grep -rn "interface.*Port " --include="*.java" |
| BE-25 | FeignClient 三个属性缺一不可（name+url+path） | 检查每个@FeignClient注解 |
| BE-26 | FeignClient @PostMapping 路径格式为 /{domain}/provider/{action} | grep -rn "@PostMapping" --include="*FeignClient.java" |
| BE-28 | 禁止硬编码 TARGET_ROUTES | grep -rn "static.*final.*Map.*TARGET_ROUTES" --include="*.java" |
| BE-29 | 禁止单独维护 VALID_TARGETS | grep -rn "VALID_TARGETS" --include="*.java" |
| BE-30 | Proxy 禁止 new ObjectMapper() | grep -rn "new ObjectMapper()" --include="*.java" {path}/proxy/ |
| BE-31 | VO.setting() _name 字段完整性 | 交叉校验DDL中_name字段与VO setting()对应 |
| BE-32 | submit() 禁止直接调用外部服务（含工作流），必须通过 MQ Consumer | 在*ServiceImpl.java中搜索submit方法，检查onsProducerService.send()后是否还有外部Adapter调用 |
| BE-33 | 多模块聚合部署时 WebConfig 必须统一在 web-jar，禁止分散在各 core | 检查各*-core模块中是否存在独立的*WebConfig.java，若存在则违规 |
| BE-34 | Adapter 请求对象字段禁止业务域专有命名，必须使用通用命名（businessId/businessCode等） | 检查Adapter接口内部类/DTO字段名，禁止prId/schemeId等业务域命名 |

---

#### 2. 前端规则扫描

##### 模块元信息

| 编号 | 检查项 |
|------|--------|
| FE-001 | 模块编码已填写，非空 |
| FE-002 | 所属App已确认 |
| FE-003 | 业务类型已确认（master_data / business_doc / application_doc） |
| FE-004 | 页面类型已确认（config / hybrid / code） |
| FE-005 | 设计文档路径已填写 |

##### Action 模块定义

| 编号 | 检查项 |
|------|--------|
| FE-006 | list Action已列出 |
| FE-007 | detail Action已列出 |
| FE-008 | save Action已列出 |
| FE-009 | delete Action已列出 |
| FE-010 | dict.batch Action已列出 |
| FE-011 | 未出现独立dict.{dictType} Action |
| FE-012 | 分步表单时generate-id Action已列出 |
| FE-013 | 分步表单时每步均有save-{业务} Action |
| FE-014 | 业务单据类submit Action已列出 |
| FE-015 | 所有Action URL为3级格式 |
| FE-016 | 未出现外部域代理Action |

##### 字典 Key 清单

| 编号 | 检查项 |
|------|--------|
| FE-017 | 字典Key按domain分组列出 |
| FE-018 | 每个dict Key有对应后端枚举类名 |
| FE-019 | 列表页筛选条件中枚举字段有对应dict Key |
| FE-020 | 表单页中枚举字段有对应dict Key |

##### 列表页

| 编号 | 检查项 |
|------|--------|
| FE-021 | 查询条件表已填充 |
| FE-022 | 查询条件组件类型有效 |
| FE-023 | 查询方式值有效（like / eq / between） |
| FE-024 | 查询方式与组件类型匹配 |
| FE-025 | 第一列为序号列（type: index） |
| FE-026 | 序号列width: 60 |
| FE-027 | 编码/编号字段列类型为link |
| FE-028 | 编码/编号字段fixed: left |
| FE-029 | 编码/编号字段width: 180-200 |
| FE-030 | 枚举字段列类型为dict，含dictType |
| FE-031 | 状态字段含colorTag: true |
| FE-032 | 金额字段列类型为amount |
| FE-033 | 金额字段含currency配置 |
| FE-034 | 金额字段align: right |
| FE-035 | 单价字段列类型为amount |
| FE-036 | 单价字段含currency配置precision:8 |
| FE-037 | 单价字段align: right |
| FE-038 | operList列为action类型 |
| FE-039 | operList列fixed: right |
| FE-040 | 列顺序：序号→编码→名称→分类/类型→状态→金额/日期→操作 |
| FE-041 | fixed:left所在列及其左侧所有列组成左固定区 |
| FE-042 | 复选框列位于序号左侧，纳入左固定区 |
| FE-043 | 名称字段width: 180-200 |
| FE-044 | 日期时间字段width: 180 |
| FE-045 | master_data类型含导出按钮 |
| FE-046 | 有save接口时含新增按钮 |
| FE-047 | operList列出完整按钮集合 |
| FE-048 | detail操作不在operList中 |
| FE-049 | operList未标注可见条件 |
| FE-050 | 审批操作按钮不在列表行operList中 |
| FE-051 | 权限key格式正确 |

##### 表单页

| 编号 | 检查项 |
|------|--------|
| FE-052 | 表单类型已确认 |
| FE-053 | 表单载体已确认（字段<5→Dialog，>=5→独立页面） |
| FE-054 | 表单按钮声明为交互文档静态定义 |
| FE-055 | 表单按钮声明中未引用后端schema.actions |
| FE-056 | 表单按钮表已填充 |
| FE-057 | master_data按钮组合：保存/取消 |
| FE-058 | business_doc草稿按钮组合：保存/提交/取消 |
| FE-059 | 保存按钮行为：校验通过后才持久化 |
| FE-060 | 保存按钮行为：保存成功后留在当前页 |
| FE-061 | 取消按钮行为：dirty检测 |
| FE-062 | 取消按钮行为：router.back() |
| FE-063 | 未出现"暂存"文案（统一为"保存"） |
| FE-064 | 按钮区位置：表单页顶部右侧 |
| FE-065 | 分步信息表已填充 |
| FE-066 | step_complete_status字段类型为VARCHAR(N) |
| FE-067 | VARCHAR(N)的N与实际步骤数一致 |
| FE-068 | N<=9 |
| FE-069 | 首步按钮组合：保存/下一步/取消 |
| FE-070 | 中间步按钮组合：保存/上一步/下一步/取消 |
| FE-071 | 末步按钮组合：保存/上一步/提交/取消 |
| FE-072 | 下一步行为：校验当前步必填字段 |
| FE-073 | 下一步行为：校验通过后持久化+置对应位为1 |
| FE-074 | 下一步行为：router.push(nextUrl) |
| FE-075 | 上一步行为：dirty检测 |
| FE-076 | 上一步行为：router.push(prevUrl)，不调后端 |
| FE-077 | 提交行为：调用末步save-{业务}持久化 |
| FE-078 | 提交行为：校验step_complete_status所有位=1 |
| FE-079 | 提交行为：调用submit接口后跳转列表页 |
| FE-080 | API主表含step_complete_status字段 |
| FE-082 | API有generate-id接口 |
| FE-083 | API有每步对应的save-{business}接口 |
| FE-085 | save-{business} URL按业务语义命名 |
| FE-086 | 路由定义表已填充 |
| FE-087 | Card分组已定义 |
| FE-088 | 枚举字段组件类型为select，含dict绑定 |
| FE-089 | 金额字段组件类型为InputNumber |
| FE-090 | 金额字段含currency配置 |
| FE-091 | 单价字段组件类型为InputNumber |
| FE-092 | 单价字段含currency配置precision:8 |
| FE-093 | 税率字段组件类型为InputNumber |
| FE-094 | 税率字段precision: 4 |
| FE-095 | 税率字段min:0, max:1 |
| FE-096 | INT(1)标志位组件类型为switch |
| FE-097 | 长文本字段组件类型为textarea |
| FE-098 | textarea字段span: 24 |
| FE-099 | 附件字段组件类型为upload |
| FE-100 | upload字段span: 24 |
| FE-101 | 成组字段组件类型为modalSelect |
| FE-102 | 子数组字段对应独立Card |
| FE-103 | 附件列表对应附件信息Card |
| FE-104 | 条件显隐字段已标注hidden表达式 |
| FE-105 | 默认3col布局 |
| FE-106 | Card>=3时开启锚点导航 |
| FE-107 | textarea/upload独占一行 |
| FE-108 | 域内枚举统一通过dict/batch获取 |
| FE-109 | 外部域数据通过proxy转发 |
| FE-110 | 未出现前端直调外部域接口 |

##### 详情页

| 编号 | 检查项 |
|------|--------|
| FE-113 | detail Card已定义 |
| FE-114 | detail Card排除了id/version/审计字段 |
| FE-115 | 子表(1:N)对应list Card |
| FE-116 | 子表数据源已标注 |
| FE-117 | business_doc类型含审批记录Card |
| FE-118 | business_doc类型含操作日志Card |
| FE-119 | 审批记录Card列定义正确 |
| FE-120 | 操作日志Card列定义正确 |
| FE-121 | detail接口AO含withXxx按需加载参数 |

##### 路由定义

| 编号 | 检查项 |
|------|--------|
| FE-122 | 路由定义表已填充 |
| FE-123 | 分步表单时每步有独立路由 |
| FE-124 | 组件名使用DataCardPage |
| FE-125 | 组件名使用DataCardPage（非DataTreeListPage） |

##### 前端全局一致性

| 编号 | 检查项 |
|------|--------|
| FE-126 | 列表页查询条件枚举字段在字典Key清单有对应 |
| FE-127 | 表单页枚举字段在字典Key清单有对应 |
| FE-128 | Action表与operList引用的Action一致 |
| FE-129 | Action表与工具栏按钮引用的Action一致 |
| FE-130 | 列表页列字段来源于API的ListVO，无臆造字段 |
| FE-131 | 表单页字段来源于API的SaveAO，无臆造字段 |
| FE-132 | 未出现后端schema.actions控制表单按钮 |
| FE-133 | 金额列align: right |
| FE-134 | 金额列颜色标注：深红 |
| FE-135 | 单价列颜色标注：深橙 |
| FE-136 | 颜色映射由前端根据dict code匹配 |
| FE-137 | 语义色方案表不输出CSS hex值 |

##### 文档版本与变更记录

| 编号 | 检查项 |
|------|--------|
| FE-138 | 文档标题下属性表已填充 |
| FE-139 | 版本号格式为v{X.Y} |
| FE-140 | 文档末尾更新记录章节已存在 |
| FE-141 | 变更记录表已填充，至少含v1.0 initial行 |

---

#### 3. 测试覆盖率

| 层级 | 最低覆盖率 | 说明 |
|------|-----------|------|
| 后端Service层 | 80%+ | 核心业务逻辑必须充分覆盖 |
| 后端Controller层 | 60%+ | 接口契约验证 |
| 前端组件 | 60%+ | 关键交互路径覆盖 |

---

#### 4. 前后端接口对齐

| 编号 | 检查项 | 检查方式 |
|------|--------|----------|
| AL-001 | Controller路径 vs API文档 | 逐一比对@PostMapping路径 |
| AL-002 | 前端Action调用路径 vs Controller路径 | 逐一比对PageSpec Action URL |
| AL-003 | DTO字段 vs 前端VO字段 | 交叉比对字段名/类型/必填 |
| AL-004 | 枚举值前后端一致 | 比对枚举code值 |
| AL-005 | 错误码前端可识别 | 比对BizException错误码 |

---

### 结果判定

- **PASS**: 所有CRITICAL项通过
- **WARN**: 非CRITICAL项问题，用户确认后交付
- **FAIL**: CRITICAL项失败，返回对应阶段修复

---

## 验证报告模板

### Gate 1 报告

```markdown
# Gate 1 验证报告 — 设计→代码门控

**模块**：{module-name}
**检查时间**：{timestamp}
**API文档版本**：{version}

## PRD就绪检查

| 层级 | 通过/总数 | 状态 |
|------|----------|------|
| 第一层（G1-G5） | {pass}/{total} | PASS/FAIL |
| 第二层（T1-T9） | {pass}/{total} | PASS/FAIL |
| 第三层（N1-N4） | {pass}/{total} | INFO |

## API文档完整性

| 章节 | 通过/总数 | 状态 |
|------|----------|------|
| 第1章 模块设计概述 | {pass}/{total} | PASS/FAIL |
| 第2章 跨聚合根设计 | {pass}/{total} | PASS/FAIL/N/A |
| 第3章 应用/基础设施层 | {pass}/{total} | PASS/FAIL |
| 第4章 聚合根详细设计 | {pass}/{total} | PASS/FAIL |
| 第5章 模块清单汇总 | {pass}/{total} | PASS/FAIL |
| 全局一致性检查 | {pass}/{total} | PASS/FAIL |

## 前后端契约一致性

| 编号 | 检查项 | 状态 |
|------|--------|------|
| CT-001 | API路径对齐 | PASS/FAIL |
| CT-002 | 字段对应 | PASS/FAIL |
| CT-003 | 枚举值一致 | PASS/FAIL |

## 总结

**判定**：PASS / WARN / FAIL
```

### Gate 2 报告

```markdown
# Gate 2 验证报告 — 代码→交付门控

**模块**：{module-name}
**扫描路径**：{scan-path}
**扫描时间**：{timestamp}

## 后端规则扫描（34项CRITICAL）

| 编号 | 检查项 | 结果 | 违规文件 |
|------|--------|------|----------|
| BE-01 | 禁止@Transactional | PASS/FAIL | - / XxxServiceImpl.java:45 |

## 前端规则扫描

| 区域 | 通过/总数 | 状态 |
|------|----------|------|
| 模块元信息 | {pass}/{total} | PASS/FAIL |
| Action定义 | {pass}/{total} | PASS/FAIL |
| 字典Key清单 | {pass}/{total} | PASS/FAIL |
| 列表页 | {pass}/{total} | PASS/FAIL |
| 表单页 | {pass}/{total} | PASS/FAIL |
| 详情页 | {pass}/{total} | PASS/FAIL |
| 路由定义 | {pass}/{total} | PASS/FAIL |
| 全局一致性 | {pass}/{total} | PASS/FAIL |
| 文档版本 | {pass}/{total} | PASS/FAIL |

## 测试覆盖率

| 层级 | 覆盖率 | 达标 |
|------|--------|------|
| 后端Service层 | {coverage}% | YES/NO |
| 后端Controller层 | {coverage}% | YES/NO |
| 前端组件 | {coverage}% | YES/NO |

## 前后端接口对齐

| 编号 | 检查项 | 结果 |
|------|--------|------|
| AL-001 | Controller路径vs API文档 | PASS/FAIL |
| AL-002 | 前端Action路径vs Controller路径 | PASS/FAIL |
| AL-003 | DTO字段vs前端VO字段 | PASS/FAIL |

## 总结

**判定**：PASS / WARN / FAIL

- 通过：{pass-count} 项
- CRITICAL违规：{critical-count} 项
- WARN：{warn-count} 项
```
