# 应用架构（01）

> 层级：L2 技术栈 profile。本文为 D1 架构落地与代码生成的结构基线。📎 示例类名均为中性示例。

## 1. 技术栈矩阵

| 维度 | 取值 | 说明 |
|------|------|------|
| 语言 | Java（语言级别 17） | **全量 Java**：禁止 Kotlin 源文件、禁止 Kotlin 专有库（Compose、协程/Flow、KSP） |
| 界面 | XML 布局 + Android View 系统 | 不使用 Compose |
| 设计系统 | Material 3（Material Components for Android） | 主题父类 `Theme.Material3.*`，详见 04-ui-specs |
| 架构组件 | AndroidX：AppCompat、Core、Activity、Lifecycle（ViewModel + LiveData） | 状态持有者 = `ViewModel`；可观察状态 = `LiveData` |
| 构建 | Gradle wrapper + Android Gradle Plugin；版本统一走 `gradle/libs.versions.toml` | 构建脚本用 Groovy DSL |
| SDK | `compileSdk` / `targetSdk` / `minSdk` 以工程 `build.gradle` 为准（由 D1 设计决策确定） | 三者独立：`compileSdk` 可用新 API，`targetSdk` 决定运行期行为，`minSdk` 决定可安装范围 |
| 测试 | JUnit 4 + AndroidX Test（`InstantTaskExecutorRule`）；插桩测试 Espresso | JVM 单元测试为主 |

版本号不在本规约写死：以工程 `gradle/libs.versions.toml` 为唯一事实源；依赖升级须让 `{stack.build.command}` 与单元测试保持全绿。

## 2. 分层（官方推荐架构的 Java 映射）

```
┌─────────────────────────────────────────────────────────────┐
│ UI 层      ui/            Activity / Fragment / 自定义 View / Adapter │
│            ui/…ViewModel  状态持有者：持有 UiState，接收 UI 事件        │
├─────────────────────────────────────────────────────────────┤
│ 数据层     data/           Repository（对上暴露 LiveData / 回调）        │
│            data/source/   数据源（平台能力适配，如蓝牙、传感器、存储）     │
├─────────────────────────────────────────────────────────────┤
│ 模型与协议 model/          领域模型、值对象、状态枚举（纯 Java）          │
│            protocol/      线上协议编解码（纯 Java，无 Android 依赖）      │
└─────────────────────────────────────────────────────────────┘
```

- **依赖方向单向**：`ui → data → model / protocol`；`ui` 与 `data` 可以引用 `model`、`protocol`；`model`、`protocol` **禁止**反向依赖任何上层
- **UI 层只做三件事**：渲染 `UiState`、把用户操作转成对 ViewModel 的方法调用、把一次性事件（权限结果等）交给 ViewModel。业务规则、协议解析、线程切换一律不写在 Activity / Fragment / Adapter
- **平台 API 只出现在 `data/source/`**：`android.bluetooth.*`、`android.location.*` 等系统服务调用封装在数据源内，UI 与 ViewModel 不直接持有系统服务对象
- **协议编解码保持纯 Java**：只依赖 `java.nio`、`java.util`，可在 JVM 单元测试中直接验证（远程字节不可信，解析必须有边界校验）

## 3. 包结构

```
{ANDROID_ROOT}/
├─ settings.gradle / build.gradle / gradle.properties
├─ gradle/libs.versions.toml                # 依赖版本唯一事实源
└─ {module}/
   ├─ build.gradle
   ├─ src/main/AndroidManifest.xml
   ├─ src/main/java/{applicationId}/
   │  ├─ App.java                            # Application 子类（仅创建依赖容器，保持精简）
   │  ├─ di/                                 # 依赖装配容器（AppContainer）
   │  ├─ ui/{screen}/                        # 每屏一个包：XxxActivity、XxxViewModel、XxxAdapter
   │  ├─ data/                               # XxxRepository.java
   │  │  └─ source/                          # 平台数据源（如 source/bluetooth/BluetoothXxxSource.java）
   │  ├─ model/                              # 领域模型、值对象、状态枚举
   │  ├─ protocol/                           # 线协议常量与编解码（纯 Java）
   │  └─ util/                               # 通用工具（保持极少）
   ├─ src/main/res/                          # values / layout / drawable / xml
   ├─ src/test/java/                         # JVM 单元测试，包结构镜像 main
   └─ src/androidTest/java/                  # 插桩测试（按需）
```

- 类按职责命名后缀：`Activity` / `ViewModel` / `Adapter` / `Repository` / `Source` / `Codec` / `State`；接口不加 `I` 前缀，实现类后缀 `Impl` 仅在有多个实现时使用
- 一屏一个 `ui/{screen}/` 包；跨屏复用的 View 放 `ui/common/`；禁止跨屏包互相引用内部类

## 4. 单向数据流（UDF）在 Java 中的形态

- ViewModel 对外只暴露**一个** `LiveData<UiState>`（多个互不相关的状态块时可拆成多个）；`UiState` 是不可变对象（全部字段 `final`，变更即新建实例）
- UI 通过方法调用向 ViewModel 发事件（`viewModel.onXxx(...)`）；ViewModel 处理后更新状态
- **ViewModel 不向 UI "发事件"**：一次性反馈（提示文案、权限引导）放进状态，由 UI 消费后调用 `ackXxx()` 清除
- UI 用 `observe(LifecycleOwner, Observer)` 订阅；Fragment 内用 `getViewLifecycleOwner()`
- 依赖注入：不引入 DI 框架，用构造器注入 + `ViewModelProvider.Factory`（见 03-patterns §1）；依赖的装配放在 `Application` 子类创建的一个容器对象里（官方"手动依赖注入"的容器模式，`di/AppContainer.java` 📎），Activity 从容器取依赖后再交给工厂；`Application` 子类本身保持精简，只负责创建容器

## 5. 线程与生命周期

- **主线程只做界面**：解析、编解码、磁盘 IO 放到单线程 `ExecutorService`（`Executors.newSingleThreadExecutor()`）
- **系统回调不在主线程**：蓝牙等系统服务的回调运行在 binder 线程，更新 `LiveData` 用 `postValue`；直接操作 View 前必须切回主线程（`Activity.runOnUiThread` 或 `Handler(Looper.getMainLooper())`）
- **主线程上禁止 `setValue` 以外的混淆**：后台线程调用 `setValue` 会直接崩溃
- **启停对称**：扫描、广播、监听器在 `onStart` 启动就在 `onStop` 停止；在 `onCreate` 注册就在 `onDestroy` 注销；ViewModel 在 `onCleared()` 释放其持有的资源
- **配置变更不丢状态**：界面状态全部在 ViewModel 中，Activity / Fragment 只持有 View 引用；禁止在 Activity 字段中保存业务状态
- 长生命周期对象禁止持有 Activity / Fragment / View 引用（内存泄漏）

## 6. 权限与系统授权流程

1. 清单声明：运行时权限、旧版权限（`maxSdkVersion`）、`<uses-feature>` 按 02-api-conventions §6 的清单表逐条登记
2. 运行时申请：用 `registerForActivityResult(ActivityResultContracts.RequestMultiplePermissions.class, …)`，在 `onCreate` 注册、需要时触发
3. 拒绝处理：首次拒绝 → 说明用途（`MaterialAlertDialogBuilder`）后可再次申请；不再提示 → 引导到应用设置页；任何一种拒绝都要有可见的降级状态（界面状态条 + 禁用相关操作）
4. **每次调用受保护的系统 API 前都做权限判断**：`ContextCompat.checkSelfPermission`，不假设"上次已授予"
5. 硬件能力前提：适配器为空、功能不支持、开关关闭都要有明确分支（见 03-patterns §6）

## 7. 导航与界面组织

- 默认**单 Activity**；界面数量 > 1 时使用 Jetpack Navigation（`NavHostFragment` + XML 导航图），不在多 Activity 间传大对象
- 返回行为用 `OnBackPressedCallback`；禁止重写 `onBackPressed()`、禁止拦截 `KEYCODE_BACK`（目标版本 36 起系统不再派发）
- 弹层选择用 `BottomSheetDialogFragment`（模态底部弹层），确认类用 `MaterialAlertDialogBuilder`（见 04-ui-specs 组件映射表）
