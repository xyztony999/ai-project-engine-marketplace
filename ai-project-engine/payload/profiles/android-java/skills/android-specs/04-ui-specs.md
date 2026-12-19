# UI 规范（04）

> 层级：L2 技术栈 profile。D4 交互设计的组件推断与代码生成的布局实现以此为准；依据为 Android 官方现行指南（Material Design 3、边到边、窗口尺寸分级、无障碍）。📎 示例为通用示例。

## 1. 设计语言

- **Material Design 3**，通过 Material Components for Android 落地；主题父类必须取自 `Theme.Material3.*`（**禁止** `Theme.MaterialComponents.*`、`Theme.AppCompat.*`）
- 基础主题：`Theme.Material3.DayNight.NoActionBar`（支持日夜切换；标题栏由布局里的 `MaterialToolbar` 承担）
- **动态取色**（可选）：改用 `Theme.Material3.DynamicColors.DayNight.NoActionBar`，Android 12+ 自动跟随壁纸配色，低版本回退到主题内置配色。是否启用由 D1 决策确定；**语义色（如预警等级色）不随动态取色变化**，必须使用独立的固定色资源并配日夜两套
- 应用自有的品牌色覆盖对应主题属性（§2），不在控件上直接写颜色

## 2. 主题与色彩角色

只用下列角色（均为 Material 3 主题属性，`?attr/` 引用）：

| 角色 | 用途 |
|------|------|
| `colorPrimary` / `colorOnPrimary` | 主操作（填充按钮）、选中态、关键强调 |
| `colorPrimaryContainer` / `colorOnPrimaryContainer` | 选中项底色、提示性容器、芯片选中态 |
| `colorError` / `colorOnError` | 危险操作、错误文本 |
| `colorErrorContainer` / `colorOnErrorContainer` | 错误提示容器、严重预警底色 |
| `colorSurface` / `colorOnSurface` | 页面底、标题栏、正文 |
| `colorSurfaceContainer` 及 `Low` / `High` / `Highest`、`colorSurfaceContainerLowest` | 卡片、输入框、状态条的分级底色 |
| `colorSurfaceVariant` / `colorOnSurfaceVariant` | 辅助文字、图标、分隔 |
| `colorOutline` / `colorOutlineVariant` | 描边、分隔线 |
| `colorSurfaceDim` / `colorSurfaceBright` | 整体明暗层级 |

- 自定义语义色（如等级色）命名 `severity_*`，在 `values/` 与 `values-night/` 各给一份，并满足 §7 的对比度要求
- 布局、drawable 中**禁止**硬编码颜色字面量；图标着色用 `?attr/colorControlNormal` 或上表角色

## 3. 边到边（目标版本 35 起强制，36 起不可再退出）

- 每个 Activity 在 `onCreate` 调用 `EdgeToEdge.enable(this)`（Activity 库 `androidx.activity`；低版本上同样生效）。**不用** core 的 `WindowCompat.enableEdgeToEdge(getWindow())`：它只管布局，不处理系统栏图标的明暗。**禁止**使用 `windowOptOutEdgeToEdgeEnforcement`
- 系统栏图标的明暗还要在主题里按日 / 夜写一次（`android:windowLightStatusBar`，API 27 起再加 `android:windowLightNavigationBar`）：Material 3 主题本身不设置这项，不补上时启动首帧与浅色模式下的状态栏图标会和背景同色
- 系统栏透明，内容延伸到屏幕边缘；**所有可点击、不可被遮挡的元素都必须处理 insets**，处理方式按下表分工，同一种 inset 只处理一次，避免双重留白：

| 元素 | 谁来处理 insets | 做法 |
|------|---------------|------|
| `AppBarLayout` + `MaterialToolbar`（顶部） | 组件自身 | 给 `AppBarLayout` 设 `android:fitsSystemWindows="true"`，由它消费状态栏高度 |
| 滚动列表（底部） | 页面 | `android:clipToPadding="false"`，并把导航栏 insets 设为 `paddingBottom`（内容可滚到透明导航栏后面） |
| 底部固定按钮 / 悬浮按钮 | 页面 | 把导航栏 insets 设为 `layout_marginBottom`（组件**不会**自动避让） |
| 横屏刘海（左右） | 页面 | 把刘海 insets 设为内容容器的左右 padding |
| 模态底部弹层 | 组件自身 | Material 3 主题下默认已启用边到边并处理导航栏；弹层内容**不要再**手动叠加底部导航栏留白 |

- 监听器写法：`ViewCompat.setOnApplyWindowInsetsListener(view, (v, windowInsets) -> { …; return windowInsets; })`；insets 类型取 `systemBars() | displayCutout()`。除非确认子 View 不再需要，**不要**返回 `CONSUMED`
- 不在 Activity 主题里设置状态栏 / 导航栏颜色来"伪造"非边到边效果

## 4. 组件映射表（D4 推断用）

| 设计元素 | 组件 | 要点 |
|---------|------|------|
| 页面骨架 | `CoordinatorLayout` > `AppBarLayout` + 内容区 | 内容区加 `app:layout_behavior="@string/appbar_scrolling_view_behavior"` |
| 顶部标题栏 | `MaterialToolbar` | 标题、少量动作图标；`setSupportActionBar()` 接入 |
| 可滚动列表（一行一条） | `RecyclerView` + `ListAdapter` | 线性布局；`clipToPadding=false`；增删改走 `submitList` |
| 列表行 | `MaterialCardView` 或带 `MaterialDivider` 的行 | 最小高度 56dp（单行）/ 72dp（双行）；整行可点时用卡片 |
| 状态徽标 / 标签 | `Chip`（不可点击） | 等级、收听状态等短标签；文字必须可见，不只靠颜色 |
| 主操作 | `MaterialButton`（默认填充样式） | 高度 ≥ 48dp；一屏最多一个主操作 |
| 次要操作 | `MaterialButton` + `?attr/materialButtonOutlinedStyle` 或 `?attr/materialButtonTonalStyle` | 文案为动词 |
| 选项较少的选择 | `MaterialButtonToggleGroup`（单选） | 2~5 个互斥选项、选项文字短 |
| 选项较多的选择 | 模态底部弹层：`BottomSheetDialogFragment` | 一屏一任务；每项一行、图标可选；点击即生效 |
| 需打断的确认 / 提示 | `MaterialAlertDialogBuilder` | 仅用于必须先处理才能继续的情况 |
| 轻量结果反馈 | `Snackbar` | 放在底部固定按钮之上；可带一个撤销动作 |
| 文本输入 | `TextInputLayout` + `TextInputEditText` | 标签、错误文案由 `TextInputLayout` 承担 |
| 图标 | `VectorDrawable`（24dp） | 图标库风格的单色线性图标 |
| 加载 / 进行中 | 文案 + 禁用相关按钮 | 不引入额外的进度条组件 |

**不要使用**：`ListView` / `GridView`、`android.app.AlertDialog`、无 Material 样式的 `Button`、`android.support.*` 旧包。

## 5. 尺寸、间距与形状

- **4dp 网格**：常用间距 8 / 16 / 24dp；页面左右边距 16dp；卡片内边距 16dp；列表行之间 8dp
- **触控目标 ≥ 48dp × 48dp**（含图标按钮）；可点击整行的最小高度 56dp
- 标题栏高度 64dp（小屏）；底部固定按钮高 ≥ 56dp，左右边距 16dp，距屏幕底部 ≥ 16dp（另加导航栏 insets）
- 形状：卡片 12dp 圆角、底部弹层顶部 28dp、按钮为全圆角（均由主题的形状外观提供，不在布局里另写）
- 字号一律 `sp`、尺寸一律 `dp`；不在布局里写 `textSize`，用文字外观属性（§6）

## 6. 字体层级（`?attr/textAppearance…`）

| 层级 | 属性 | 典型用途 |
|------|------|---------|
| 标题 | `textAppearanceTitleLarge` | 页面标题（标题栏） |
| 小标题 | `textAppearanceTitleMedium` | 卡片 / 行的主文字、弹层标题 |
| 正文 | `textAppearanceBodyLarge` / `textAppearanceBodyMedium` | 消息正文、选项文字 |
| 标签 | `textAppearanceLabelLarge` / `textAppearanceLabelMedium` | 按钮、徽标、时间戳等次要信息 |

最多同时使用 3 个层级；**不用** Display / Headline 做页面内容。

## 7. 无障碍（Play 上架与 Android 自动化检查的基础项）

- 纯图标按钮必须有 `android:contentDescription`；装饰性图片设 `android:importantForAccessibility="no"`
- `contentDescription` 说明"作用"（如"开始收听"），不带"按钮""图标"等类型词
- 文字与底色对比度 ≥ 4.5:1；**信息不能只靠颜色表达**（等级同时显示文字标签）
- 触控目标 ≥ 48dp；字号随系统字体缩放（`sp`），**不**给文字容器写固定高度；大字体模式下内容不截断
- 表单输入有可见标签（`TextInputLayout` 的 hint / label）
- 用户可见文案一律进 `strings.xml`（需要多语言时提供翻译），布局与代码中不硬编码

## 8. 导航与返回

- 返回行为使用 `OnBackPressedCallback`；**禁止**重写 `onBackPressed()`、**禁止**拦截 `KEYCODE_BACK`（目标版本 36 起系统不再派发）
- 清单 `<application>` 上设 `android:enableOnBackInvokedCallback="true"`，启用预测性返回
- 界面数量 > 1 时用 Jetpack Navigation（`NavHostFragment` + XML 导航图）
- 跳转系统设置页（应用详情、定位设置等）时给 Intent 加 `FLAG_ACTIVITY_NEW_TASK`，让系统页面开在自己的任务里。默认启动会把它压进本应用的任务栈：返回会退到设置页，回桌面再点图标会在设置页上叠一个主界面（真机验证发现）。只跳转、不需要返回值的系统页面都按这个处理

## 9. 自适应布局（Android 16 起在大屏上忽略方向与宽高比限制）

- **不锁定屏幕方向**、不限制宽高比（清单中不写 `screenOrientation` 固定值、不写 `resizeableActivity=false`、不写 `maxAspectRatio`）
- 按窗口宽度分级布局（官方口径）：

| 宽度分级 | 范围 | 布局策略 |
|---------|------|---------|
| 紧凑 | < 600dp | 单栏，全宽 |
| 中等 | 600–840dp | 单栏，内容区限宽 640dp 居中 |
| 展开 | 840–1200dp | 同上；需要时再引入双栏 |

- 限宽做法：内容容器用 `ConstraintLayout` 百分比参照线约束最大宽度，或提供 `layout-sw600dp` 布局；不为限宽引入额外依赖
- 横屏时按 §3 处理左右刘海 insets

## 10. 文案

- 简体中文、直白、说清事实与下一步（"蓝牙未开启，请开启后重试"），不用感叹号堆叠、不用空洞夸赞、不用系统腔
- 按钮用动词短语（"开始收听""上报灾情"）；状态用名词短语（"正在收听""未授权"）
- 空状态写清为什么空和该做什么（"暂无广播。开启收听后，收到的每一条都会显示在这里。"）
