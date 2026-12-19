# Android（Java）栈编码规则

> **层级**：L2 技术栈 profile。激活含本栈的业务 profile 时由挂载机制生效。
> **分级**：🔴 CRITICAL = 违规即 Gate 2 FAIL，必须修复；🟡 WARNING = 需说明理由或修复。每条附可执行的检查方法（Gate 2 等价规则集）。
> **占位符**：`{module}` = Gradle 模块名（栈 manifest `stack.scaffold.params.module`，默认 `app`）；`{ANDROID_ROOT}` = 应用仓根（`ANDROID_ROOT`）；`{SRC}` = `{module}/src/main/java`；`{RES}` = `{module}/src/main/res`；`{MANIFEST}` = `{module}/src/main/AndroidManifest.xml`。grep 命令在 `{ANDROID_ROOT}` 下执行，命中数为 0 表示通过（另行说明的除外）。

---

## 1. 语言与工程

### 1.1 技术基线

| 维度 | 约束 |
|------|------|
| 语言 | 全量 Java，语言级别 17 |
| 界面 | XML 布局 + View 系统 + Material 3（Material Components） |
| 构建 | Gradle wrapper + Android Gradle Plugin；Groovy DSL；依赖版本只写在 `gradle/libs.versions.toml` |
| SDK | `compileSdk` / `targetSdk` / `minSdk` 以 D1 设计决策为准，三者在 `{module}/build.gradle` 中显式写出 |

### 1.2 规则

- 🔴 **禁止 Kotlin**：不得有 `.kt` 源文件，不得引入 Kotlin 插件或 Kotlin 专有库（Compose、协程、Flow、KSP）
  → `find {module}/src -name "*.kt"` 0 个；`grep -nEi "kotlin|compose" {module}/build.gradle build.gradle gradle/libs.versions.toml` 0 命中
- 🔴 语言级别 17：`grep -nE "sourceCompatibility|targetCompatibility" {module}/build.gradle` 两处均为 `JavaVersion.VERSION_17`
- 🔴 依赖坐标不得直接写在构建脚本里 → `grep -nE "(implementation|api|testImplementation|androidTestImplementation)\s+['\"]" {module}/build.gradle` 0 命中
- 🟡 构建一律走项目自带 wrapper（`./gradlew` / `gradlew.bat`），不依赖全局 Gradle；文档与脚本中出现裸 `gradle ` 命令需改为 wrapper 写法
- 🟡 控件取用用 ViewBinding（`buildFeatures { viewBinding true }`）→ `grep -rn "findViewById" {SRC}` 仅允许出现在 ViewBinding 覆盖不到的场合并注释原因

---

## 2. 架构分层

```
ui → data → model / protocol
```

- 🔴 UI 层不直接使用平台服务 API → `grep -rnE "android\.bluetooth|BluetoothManager|BluetoothAdapter|getSystemService\(" {SRC} --include="*.java" | grep "/ui/"` 0 命中（UI 层只做：渲染状态、转发事件、发起系统请求引导）
- 🔴 `protocol/` 与 `model/` 必须是纯 Java → `grep -rnE "^import android(x)?\." {SRC}/*/protocol {SRC}/*/model` 0 命中
- 🔴 依赖方向单向：下层不得反向引用上层 → `grep -rnE "^import .*\.(ui)\." {SRC}/*/data {SRC}/*/protocol {SRC}/*/model` 0 命中；`protocol` / `model` 不得引用 `data`
- 🔴 ViewModel 不持有界面类型 → `grep -rnE "import android\.(app\.Activity|view\.|widget\.)|import androidx\.(fragment|appcompat)" {SRC} --include="*ViewModel.java"` 0 命中
- 🔴 业务规则、协议解析、去重不得写在 Activity / Fragment / Adapter / ViewModel → `grep -rnE "ByteBuffer|\.order\(|decode\(|encode\(" {SRC} --include="*Activity.java" --include="*ViewModel.java" --include="*Adapter.java"` 0 命中
- 🟡 一屏一个 `ui/{screen}/` 包；跨屏复用的 View 放 `ui/common/`；禁止跨屏包互相引用内部类

---

## 3. 线程与生命周期

- 🔴 后台线程更新 `LiveData` 必须经 `postValue` 或调度到主线程 → `grep -rn "\.setValue(" {SRC}/*/data` 命中处逐个核对，必须位于主线程调度之内
- 🔴 系统回调（蓝牙等 binder 线程回调）中**禁止**直接操作 View；更新界面必须回到主线程 → 人工核对每个系统回调实现的线程契约
- 🔴 长生命周期对象（Repository、数据源、单例）禁止持有 Activity / Fragment / View → `grep -rnE "import android\.(app\.Activity|view\.View|widget\.)|import androidx\.(fragment|appcompat)" {SRC}/*/data {SRC}/*/protocol {SRC}/*/model` 0 命中；Context 只持有 `applicationContext`
- 🔴 启停对称：每个 `start*` / `register*` / `observeForever` 都有对应的 `stop*` / `unregister*` / `removeObserver`，并在 `onStop` / `onDestroy` / `onCleared` 中调用 → 人工核对（`grep -rnE "observeForever|registerReceiver|startScan|startAdvertisingSet" {SRC}` 逐个找配对）
- 🔴 Activity / Fragment 不保存业务状态（配置变更后状态由 ViewModel 保留）→ `grep -rnP "^\s+private (?!final).*\b(List|Map|ArrayList|boolean|int)\b" {SRC} --include="*Activity.java"` 命中处逐个核对（仅允许界面临时标记且注释理由）
- 🟡 解析、磁盘 IO 放到单线程 `ExecutorService`；主线程只做界面
- 🟡 `ViewModel.onCleared()` 释放其持有的资源（线程池、监听器）
- 🔴 **限时广播的持续时长不要交给系统**：`startAdvertisingSet` 的持续秒数一律传 0，由应用自己计时，到时后主动停止并按"已结束"处理。真机实测（小米 Android 13）：带时长启动的广播集在约 100 毫秒后被协议栈静默停用（状态码 60，广播超时），界面显示"进行中"、空中却没有信号，对端十次只能碰上一两次；另一机型（vivo Android 15）上到期后系统不回调"已停止"、广播集也不释放。两种情况应用都收不到任何通知 → 时序类必须有"平台到期不回报"的单元测试；`grep -rnE "startAdvertisingSet" {SRC}` 命中处的时长参数必须是不为正的常量

---

## 4. 权限与平台 API

- 🔴 **受保护的系统调用前必须有权限判断**，不假设"上次已授予" → `grep -rnE "startScan\(|stopScan\(|startAdvertisingSet\(|stopAdvertisingSet\(|getAddress\(|getName\(|connectGatt\(" {SRC}` 命中处逐个沿调用链核对上游有 `checkSelfPermission`
- 🔴 清单权限必须与 D3「权限能力清单」逐条一致，**未登记的权限不得出现** → `grep -n "uses-permission" {MANIFEST}` 逐条对照 D3
- 🔴 旧版权限必须限定版本：`BLUETOOTH` / `BLUETOOTH_ADMIN` 及旧系统扫描所需的 `ACCESS_FINE_LOCATION` 一律 `android:maxSdkVersion="30"` → `grep -n -A1 "BLUETOOTH\b\|BLUETOOTH_ADMIN\|ACCESS_FINE_LOCATION" {MANIFEST}` 逐个核对
- 🔴 `BLUETOOTH_SCAN` 的 `neverForLocation` 标记只有在 D3 明确声明"不从扫描结果推断位置"时才可使用 → 对照 D3 核对
- 🔴 硬件与开关状态有明确分支：适配器为空、功能不支持、蓝牙未开启都必须有可见的界面状态，不得崩溃或静默无反应 → 人工核对数据源公开的判断方法与界面状态
- 🔴 运行时权限拒绝后有可见降级：界面显示未授权状态并提供去设置的引导 → 人工核对
- 🟡 不调用已废弃的 `BluetoothAdapter.enable()` / `disable()` / `getDefaultAdapter()`；开启蓝牙用系统弹窗（`ACTION_REQUEST_ENABLE`），取适配器用 `BluetoothManager.getAdapter()`
- 🔴 Android 12 及以上用 `ACTION_REQUEST_ENABLE` 请求开启蓝牙时，清单必须声明并申请 `BLUETOOTH_CONNECT`：系统的请求页要求调用方持有，缺失时发起请求**直接崩溃**（不弹窗、不降级；Robolectric 的替身查不出来）。它与扫描 / 广播同属一个权限组，同一弹窗授予 → `{SRC}` 中出现 `REQUEST_ENABLE` 时，`grep -n "android.permission.BLUETOOTH_CONNECT" {MANIFEST}` ≥ 1，并在 D3「权限能力清单」登记

---

## 5. 不可信输入与异常

- 🔴 空捕获禁止 → `grep -rnE "catch\s*\([^)]*\)\s*\{\s*\}" --include="*.java" {module}/src/main` 0 命中
- 🔴 捕获通用异常必须处理：`catch (Exception` / `catch (Throwable)` / `catch (RuntimeException)` 命中处必须至少记录日志，有意忽略必须注释理由 → `grep -rn -A3 "catch (Exception\|catch (Throwable\|catch (RuntimeException" --include="*.java" {module}/src/main` 逐个核对
- 🔴 解析端先校验长度再读字段，逐字段校验取值范围；未知枚举值映射为"未知"项而不是丢弃整帧 → 人工核对每个 `decode` 方法 + 单元测试覆盖（截断 / 越界 / 未知值三类用例）
- 🔴 平台错误码不得流出数据源 → `grep -rnE "SCAN_FAILED_[A-Z_]+|ADVERTISE_FAILED_[A-Z_]+" {SRC}` 仅出现在 `data/source/`
- 🔴 解析失败不得让异常冒泡到系统回调 → 数据层捕获 `ProtocolException` 并累计原因计数
- 🟡 不留未完成标记：`grep -rnE "TODO|FIXME|Stub!" {module}/src/main` 仅允许带说明与后续处理方式
- 🟡 日志不输出敏感信息，不用 `printStackTrace()`；调试日志用统一 Tag，发布构建前清理

---

## 6. 现代界面（Google 现行强制与推荐项）

- 🔴 边到边：每个 Activity 调用 `EdgeToEdge.enable(this)`（Activity 库 `androidx.activity`）→ `grep -rL "EdgeToEdge\.enable(" --include="*Activity.java" {SRC}` 输出为空；`grep -rn "WindowCompat.enableEdgeToEdge" {SRC}` 0 命中（core 的这个方法只管布局，不处理系统栏图标的明暗）
- 🔴 系统栏图标的明暗按日 / 夜在主题里设置：Material 3 主题本身不设置 `windowLightStatusBar`，不补上时浅色模式下状态栏图标与背景同色 → `grep -rn "windowLightStatusBar" {RES}/values/themes.xml` ≥ 1；主题为 DayNight 时 `{RES}/values-night/themes.xml` 也要 ≥ 1
- 🔴 跳转系统设置页（应用详情、定位设置等）时加 `FLAG_ACTIVITY_NEW_TASK`，让系统页面开在自己的任务里。默认启动会把它压进本应用的任务栈：返回会退到设置页，回桌面再进来会在设置页上叠一个主界面 → `grep -rln "Settings.ACTION_" {SRC}` 命中的每个文件都含 `FLAG_ACTIVITY_NEW_TASK`
- 🔴 **禁止**退出边到边 → `grep -rn "windowOptOutEdgeToEdgeEnforcement" {module}/src/main` 0 命中
- 🔴 每个有可点击元素的界面都处理 insets（底部导航栏、横屏刘海）→ `grep -rn "setOnApplyWindowInsetsListener" {SRC}` 每个界面骨架 ≥ 1 处，并人工核对"同一种 inset 只处理一次"
- 🔴 返回行为走受支持 API → `grep -rnE "void onBackPressed\(|KEYCODE_BACK" {SRC}` 0 命中；自定义返回用 `OnBackPressedCallback`
- 🔴 启用预测性返回：`{MANIFEST}` 的 `<application>` 含 `android:enableOnBackInvokedCallback="true"`
- 🔴 **不锁定屏幕方向**、不限制宽高比与可调整大小 → `grep -nE "screenOrientation=\"(portrait|landscape|locked|sensorPortrait|sensorLandscape|userPortrait|userLandscape)\"|resizeableActivity=\"false\"|maxAspectRatio" {MANIFEST}` 0 命中
- 🔴 主题基于 Material 3：`grep -rn "parent=\"Theme.Material3" {RES}/values` ≥ 1；`grep -rnE "Theme\.MaterialComponents|Theme\.AppCompat" {RES}` 0 命中
- 🔴 不使用被取代的控件 → `grep -rnE "<ListView|<GridView|android\.app\.AlertDialog|android\.support\.|<Button\b|<android\.widget\.Button" {module}/src/main` 0 命中
- 🟡 窗口宽度分级：内容区在大屏上限宽（≥ 600dp 时内容区最大宽度 640dp 居中）→ 人工核对布局
- 🔴 **最新在前的列表必须处理"在顶部插入"**：`RecyclerView` 在顶部插入新行时默认锚定在原来那一行上，列表一旦比可视区长，新行就被放到可视区上方，使用者得手动往上翻才看得到（真机从第 6 条起出现，与厂商无关）。列表需挂数据监听器，停在顶部时让新行可见、翻看旧记录时不打断 → 存在最新在前的列表时：`grep -rn "registerAdapterDataObserver" {SRC}` ≥ 1 处；界面测试里必须有"列表比可视区高"的用例（给列表固定高度：`grep -rn "MeasureSpec.EXACTLY" {module}/src/test` ≥ 1 处），并人工核对"停在顶部跟随 / 翻看时不打断"两条都有断言。写法见 android-specs 03-patterns §3

---

## 7. 资源、无障碍与文案

- 🔴 不硬编码颜色 → `grep -rnE "\"#[0-9A-Fa-f]{6,8}\"" {RES}/layout {RES}/drawable {SRC}` 0 命中（颜色只允许在 `values/colors.xml` 与 `values-night/colors.xml`）；布局与 drawable 引用主题属性或颜色资源
- 🔴 不硬编码文案 → `grep -rnE "android:(text|hint|contentDescription)=\"[^@?][^\"]*\"" {RES}/layout` 0 命中（`tools:` 命名空间除外）；`grep -rnE "setText\(\"" {SRC}` 0 命中
- 🔴 纯图标按钮必须有 `contentDescription`；装饰性图片设 `importantForAccessibility="no"` → Lint `ContentDescription` 为 0，并人工核对图标按钮
- 🔴 信息不只靠颜色表达：等级 / 状态同时有可见文字 → 人工核对
- 🟡 尺寸走资源：`grep -rnE "android:(textSize|layout_margin[A-Za-z]*|padding[A-Za-z]*|minHeight)=\"[0-9.]+(dp|sp)\"" {RES}/layout` 命中处建议改为 `@dimen`；`textSize` 必须改为文字外观属性
- 🟡 触控目标 ≥ 48dp；文字容器不写固定高度（随系统字体缩放）→ 人工核对
- 🟡 面向用户的文案直白：说明发生了什么与下一步怎么做；**不带**感叹号堆叠、空洞夸赞、系统腔 → `grep -rnE "[!！]{2,}" {RES}/values/strings.xml` 0 命中并人工通读

---

## 8. 构建与门禁

| 门禁 | 命令 | 说明 |
|------|------|------|
| 编译 | `./gradlew :{module}:assembleDebug`（`{stack.build.command}`） | Gate 2 必过 |
| 单元测试 | `./gradlew :{module}:testDebugUnitTest` | Gate 2 必过；解析的截断 / 越界 / 未知值三类用例与错误路径必须有对用例；含 Robolectric 用例 |
| Lint | `./gradlew :{module}:lintDebug` | error 级必须为 0；warning 级逐条列入报告 |
| 发布构建 | `./gradlew :{module}:assembleRelease` | 开启了代码压缩时必过；构建后核对混淆映射：按名字保留的类（清单引用的 Activity / Application、靠反射重建的 Fragment 及其无参构造）仍在 |
| 覆盖率 | — | 未接入统计工具时，以"规则分支 → 用例"清单说明覆盖情况，并如实注明未量化 |

- 每个线协议接口至少有：编码 → 解码往返用例 + 截断 / 越界 / 未知值用例；每个进程内接口至少有：正常路径 + 错误路径用例
- 有先后顺序、替换、兜底、重入的平台逻辑必须放进纯 Java 类（平台端以"端口 + 回调"注入）并逐条时序写用例；Android 类只做薄适配
- 平台适配层与界面用 Robolectric 覆盖（替身的能力边界与写法要点见 android-specs 03-patterns §9）；测试不得依赖真实蓝牙、网络或设备
- Robolectric 覆盖不到的（实际射频收发、系统弹窗的真实表现、视觉与手势、替身造不出来的分支）在报告中逐项标注"未验证"，不得以测试通过代替真机验证

---

## 9. Gate 2 扫描清单（CRITICAL 汇总）

| # | 检查 | 方法 | 判定 |
|---|------|------|------|
| AJ-01 | 无 Kotlin 源与依赖 | §1.2 两条 grep | 0 命中 |
| AJ-02 | 依赖坐标只在版本目录 | §1.2 grep | 0 命中 |
| AJ-03 | UI 层不直接用平台服务 API | §2 第 1 条 grep | 0 命中 |
| AJ-04 | protocol / model 纯 Java | §2 第 2 条 grep | 0 命中 |
| AJ-05 | 依赖方向单向 | §2 第 3 条 grep | 0 命中 |
| AJ-06 | 业务规则不进界面层 | §2 ViewModel / 解析两条 grep | 0 命中 |
| AJ-07 | 线程与界面更新安全 | §3 `setValue` 核对 + 系统回调线程契约 | 全部在主线程调度内 |
| AJ-08 | 启停对称、无泄漏 | §3 配对核对 + 长生命周期对象不持有界面类型 | 全部配对 |
| AJ-09 | 权限判断先于系统调用 | §4 第 1 条逐个核对 | 全部有判断 |
| AJ-10 | 清单权限与能力清单一致 | §4 第 2~4 条逐条对照 D3 | 完全一致 |
| AJ-11 | 无空捕获、通用异常有处理 | §5 两条 grep | 0 命中 / 逐个已处理 |
| AJ-12 | 解析先校验、三类用例齐全 | §5 人工核对 + 单元测试 | 全部满足 |
| AJ-13 | 边到边与 insets | §6 前一条 | 每个界面满足 |
| AJ-14 | 返回行为、预测性返回、不锁方向 | §6 中间三条 grep | 0 命中 / 清单含声明 |
| AJ-15 | Material 3 主题、无被取代控件 | §6 后两条 grep | 0 命中 / ≥1 |
| AJ-16 | 无硬编码颜色与文案 | §7 前两条 grep | 0 命中 |
| AJ-17 | 无障碍 | §7 第 3~4 条 + Lint | 通过 |
| AJ-18 | 编译 + 单元测试 + Lint 全绿 | §8 前三条命令 | 全绿 |
| AJ-19 | 发布构建通过，按名字保留的类仍在 | §8「发布构建」命令 + 核对 `mapping.txt` | 构建通过，关键类未被移除或改名 |
| AJ-20 | 开启蓝牙请求持有 `BLUETOOTH_CONNECT` | §4 末条 grep | 已声明并登记 |
| AJ-21 | 系统栏图标明暗按日 / 夜设置 | §6 第 2、3 条 grep | values 与 values-night 均设置；无 core 的 enableEdgeToEdge |
| AJ-22 | 系统设置页开在独立任务里 | §6 第 4 条 | 每处都带 `FLAG_ACTIVITY_NEW_TASK` |
| AJ-23 | 限时广播的持续时长不交给系统 | §3 末条：`startAdvertisingSet` 的时长参数 | 为 0 或值为 0 的常量 |
| AJ-24 | 最新在前的列表处理"在顶部插入" | §6 末条：`registerAdapterDataObserver` grep + 固定高度的列表用例 + 人工核对 | 两种情况都有断言 |
