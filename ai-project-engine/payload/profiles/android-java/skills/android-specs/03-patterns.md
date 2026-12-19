# 代码模板（03）

> 层级：L2 技术栈 profile skills。📎 **全文为通用示例**：包名 `com.example.app`、类名 `Sample*`、资源名 `sample_*` 均为中性示例，生成代码时按业务 profile 的 `applicationId` 与 D3 / D4 文档替换；接口标识、字段、枚举值以设计文档为准，**禁止**照抄示例值。

所有模板均为 Java；公开方法带一句话注释；示例省略的 `import` 按类名补全。各模板相互配套（§1 的接口与状态被 §2、§3、§8 引用）。

## 1. 数据层接口 + UiState + ViewModel

数据层对界面层公开的是**接口**，便于用假实现做 JVM 测试：

```java
/** 数据层对界面层的唯一入口：可观察状态 + 操作方法。 */
public interface SampleRepository {
    @NonNull LiveData<List<SampleItem>> getItems();
    @NonNull LiveData<Boolean> getRunning();
    /** 以下方法的调用线程：仅主线程；实现内部自行切到工作线程。 */
    void start();
    void stop();
}
```

```java
/** 不可变界面状态：每次变更都新建实例，禁止在实例上就地修改。 */
public final class SampleUiState {
    private final boolean running;              // 是否正在工作
    private final boolean permissionRequired;   // 缺少运行所需权限
    private final boolean bluetoothRequired;    // 蓝牙未开启
    private final List<SampleItem> items;
    private final String pendingMessage;        // 一次性提示；null 表示无

    public SampleUiState(boolean running, boolean permissionRequired, boolean bluetoothRequired,
                         @NonNull List<SampleItem> items, @Nullable String pendingMessage) {
        this.running = running;
        this.permissionRequired = permissionRequired;
        this.bluetoothRequired = bluetoothRequired;
        this.items = Collections.unmodifiableList(new ArrayList<>(items));
        this.pendingMessage = pendingMessage;
    }

    public boolean isRunning() { return running; }
    public boolean isPermissionRequired() { return permissionRequired; }
    public boolean isBluetoothRequired() { return bluetoothRequired; }
    @NonNull public List<SampleItem> getItems() { return items; }
    @Nullable public String getPendingMessage() { return pendingMessage; }
}
```

```java
public class SampleViewModel extends ViewModel {
    /** 工厂：集中装配依赖；Activity 只负责创建与取用。 */
    public static final class Factory implements ViewModelProvider.Factory {
        private final SampleRepository repository;
        public Factory(@NonNull SampleRepository repository) { this.repository = repository; }

        @NonNull @Override
        @SuppressWarnings("unchecked")
        public <T extends ViewModel> T create(@NonNull Class<T> modelClass) {
            if (modelClass.isAssignableFrom(SampleViewModel.class)) {
                return (T) new SampleViewModel(repository);
            }
            throw new IllegalArgumentException("Unknown ViewModel: " + modelClass.getName());
        }
    }

    // 观察者保存为字段：方法引用每次求值都是新对象，removeObserver 会找不到
    private final Observer<List<SampleItem>> itemsObserver =
            items -> updateState(s -> s.copyWith(items, s.getPendingMessage()));
    private final Observer<Boolean> runningObserver =
            running -> updateState(s -> s.copyWithRunning(running));

    private final SampleRepository repository;
    private final MutableLiveData<SampleUiState> uiState =
            new MutableLiveData<>(SampleUiState.initial());

    public SampleViewModel(@NonNull SampleRepository repository) {
        this.repository = repository;
        repository.getItems().observeForever(itemsObserver);
        repository.getRunning().observeForever(runningObserver);
    }

    @NonNull public LiveData<SampleUiState> getUiState() { return uiState; }

    /** UI 事件：点击开始 / 停止。规则判断在数据层，ViewModel 只转发。 */
    public void onToggleRunning() {
        SampleUiState state = uiState.getValue();
        if (state == null) return;
        if (state.isRunning()) repository.stop(); else repository.start();
    }

    /** UI 事件：权限申请结果（由 Activity 的 ActivityResultLauncher 回传）。 */
    public void onPermissionResult(@NonNull Map<String, Boolean> result) {
        updateState(s -> s.copyWithPermission(!result.containsValue(true)));
    }

    /** UI 事件：系统"开启蓝牙"弹窗结果。 */
    public void onBluetoothEnableResult(boolean enabled) {
        updateState(s -> s.copyWithBluetooth(!enabled));
    }

    /** UI 消费完一次性提示后调用。 */
    public void acknowledgeMessage() {
        updateState(SampleUiState::clearMessage);
    }

    @Override
    protected void onCleared() {
        repository.getItems().removeObserver(itemsObserver);
        repository.getRunning().removeObserver(runningObserver);
    }

    /** 所有状态变更串行到主线程，避免多线程各自 setValue 相互覆盖。 */
    private void updateState(@NonNull Function<SampleUiState, SampleUiState> reducer) {
        Runnable apply = () -> uiState.setValue(reducer.apply(uiState.getValue()));
        if (Looper.myLooper() == Looper.getMainLooper()) apply.run();
        else new Handler(Looper.getMainLooper()).post(apply);
    }
}
```

`SampleUiState` 为每个可变字段提供一个 `copyWith…` 静态语义方法（新建实例、其余字段原样复制），避免调用方手写五参数构造。

## 2. Activity（边到边 + insets + 订阅状态）

```java
public class SampleActivity extends AppCompatActivity {
    // 权限申请：在生命周期进入 STARTED 之前注册（字段初始化即满足）
    private final ActivityResultLauncher<String[]> permissionLauncher =
            registerForActivityResult(new ActivityResultContracts.RequestMultiplePermissions(),
                    result -> {
                        systemRequestInFlight = false;
                        viewModel.onPermissionResult(result);
                    });
    // 系统弹窗请求开启蓝牙（不调用 enable()：已废弃）
    private final ActivityResultLauncher<Intent> enableBluetoothLauncher =
            registerForActivityResult(new ActivityResultContracts.StartActivityForResult(),
                    result -> {
                        systemRequestInFlight = false;
                        viewModel.onBluetoothEnableResult(result.getResultCode() == RESULT_OK);
                    });

    private ActivitySampleBinding binding;
    private SampleAdapter adapter;
    private SampleViewModel viewModel;
    private boolean systemRequestInFlight;      // 防止同一前置条件重复弹系统请求

    @Override
    protected void onCreate(@Nullable Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        // Activity 库的入口：边到边 + 按明暗模式切换系统栏图标的明暗。
        // 不要用 core 的 WindowCompat.enableEdgeToEdge：它只管布局，浅色模式下状态栏图标会与背景同色
        EdgeToEdge.enable(this);
        binding = ActivitySampleBinding.inflate(getLayoutInflater());
        setContentView(binding.getRoot());
        setSupportActionBar(binding.toolbar);
        applyWindowInsets(binding.getRoot());

        SampleRepository repository = SampleDependencies.sampleRepository(getApplicationContext());
        viewModel = new ViewModelProvider(this, new SampleViewModel.Factory(repository))
                .get(SampleViewModel.class);
        adapter = new SampleAdapter(item -> viewModel.onItemClick(item));
        binding.recyclerView.setAdapter(adapter);
        binding.primaryButton.setOnClickListener(v -> viewModel.onToggleRunning());
        viewModel.getUiState().observe(this, this::render);
    }

    /** 渲染：只读取状态，不做业务判断。 */
    private void render(@NonNull SampleUiState state) {
        adapter.submitList(state.getItems());
        binding.primaryButton.setText(state.isRunning() ? R.string.action_stop : R.string.action_start);
        binding.primaryButton.setEnabled(!state.isPermissionRequired() && !state.isBluetoothRequired());

        String message = state.getPendingMessage();
        if (message != null) {
            Snackbar.make(binding.coordinator, message, BaseTransientBottomBar.LENGTH_SHORT).show();
            viewModel.acknowledgeMessage();
        }

        if (systemRequestInFlight) return;
        if (state.isPermissionRequired()) {
            systemRequestInFlight = true;
            permissionLauncher.launch(SamplePermissions.requiredForScan());
        } else if (state.isBluetoothRequired()) {
            systemRequestInFlight = true;
            enableBluetoothLauncher.launch(new Intent(BluetoothAdapter.ACTION_REQUEST_ENABLE));
        }
    }

    /** 边到边：顶部由 AppBarLayout 自行处理；这里只处理底部按钮与左右刘海。 */
    private void applyWindowInsets(@NonNull View root) {
        ViewCompat.setOnApplyWindowInsetsListener(root, (v, windowInsets) -> {
            Insets bars = windowInsets.getInsets(
                    WindowInsetsCompat.Type.systemBars() | WindowInsetsCompat.Type.displayCutout());
            ViewGroup.MarginLayoutParams lp =
                    (ViewGroup.MarginLayoutParams) binding.primaryButton.getLayoutParams();
            lp.bottomMargin = getResources().getDimensionPixelSize(R.dimen.spacing_large) + bars.bottom;
            binding.primaryButton.setLayoutParams(lp);
            binding.contentContainer.setPadding(bars.left, 0, bars.right, 0);
            return windowInsets;   // 不消费：让 AppBarLayout、弹层继续收到 insets
        });
    }
}
```

对应的页面骨架（`res/layout/activity_sample.xml`）：

```xml
<androidx.coordinatorlayout.widget.CoordinatorLayout
    android:id="@+id/coordinator"
    android:layout_width="match_parent"
    android:layout_height="match_parent">

    <com.google.android.material.appbar.AppBarLayout
        android:id="@+id/app_bar"
        android:layout_width="match_parent"
        android:layout_height="wrap_content"
        android:fitsSystemWindows="true">

        <com.google.android.material.appbar.MaterialToolbar
            android:id="@+id/toolbar"
            android:layout_width="match_parent"
            android:layout_height="?attr/actionBarSize" />
    </com.google.android.material.appbar.AppBarLayout>

    <androidx.constraintlayout.widget.ConstraintLayout
        android:id="@+id/content_container"
        android:layout_width="match_parent"
        android:layout_height="match_parent"
        app:layout_behavior="@string/appbar_scrolling_view_behavior">

        <androidx.recyclerview.widget.RecyclerView
            android:id="@+id/recycler_view"
            android:layout_width="0dp"
            android:layout_height="0dp"
            android:clipToPadding="false"
            android:paddingBottom="@dimen/spacing_small"
            app:layoutManager="androidx.recyclerview.widget.LinearLayoutManager"
            app:layout_constraintBottom_toTopOf="@id/primary_button"
            app:layout_constraintEnd_toEndOf="parent"
            app:layout_constraintStart_toStartOf="parent"
            app:layout_constraintTop_toTopOf="parent" />

        <com.google.android.material.button.MaterialButton
            android:id="@+id/primary_button"
            android:layout_width="0dp"
            android:layout_height="@dimen/button_height_primary"
            android:layout_marginHorizontal="@dimen/spacing_medium"
            android:text="@string/action_start"
            app:layout_constraintBottom_toBottomOf="parent"
            app:layout_constraintEnd_toEndOf="parent"
            app:layout_constraintStart_toStartOf="parent" />
    </androidx.constraintlayout.widget.ConstraintLayout>
</androidx.coordinatorlayout.widget.CoordinatorLayout>
```

工程侧需要：`android { buildFeatures { viewBinding true } }`（用 ViewBinding 取控件，不用 `findViewById`）。

## 3. 列表（一行一条）

```java
public final class SampleAdapter extends ListAdapter<SampleItem, SampleAdapter.ItemViewHolder> {
    public interface Callback { void onItemClick(@NonNull SampleItem item); }

    private static final DiffUtil.ItemCallback<SampleItem> DIFF = new DiffUtil.ItemCallback<SampleItem>() {
        @Override public boolean areItemsTheSame(@NonNull SampleItem a, @NonNull SampleItem b) {
            return a.getId().equals(b.getId());     // 是否同一条
        }
        @Override public boolean areContentsTheSame(@NonNull SampleItem a, @NonNull SampleItem b) {
            return a.equals(b);                     // 内容是否变化
        }
    };

    private final Callback callback;

    public SampleAdapter(@NonNull Callback callback) {
        super(DIFF);
        this.callback = callback;
    }

    @NonNull @Override
    public ItemViewHolder onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        LayoutInflater inflater = LayoutInflater.from(parent.getContext());
        return new ItemViewHolder(ListItemSampleBinding.inflate(inflater, parent, false));
    }

    @Override
    public void onBindViewHolder(@NonNull ItemViewHolder holder, int position) {
        holder.bind(getItem(position));
    }

    final class ItemViewHolder extends RecyclerView.ViewHolder {
        private final ListItemSampleBinding binding;

        ItemViewHolder(@NonNull ListItemSampleBinding binding) {
            super(binding.getRoot());
            this.binding = binding;
            binding.getRoot().setOnClickListener(v ->
                    callback.onItemClick(getItem(getBindingAdapterPosition())));
        }

        void bind(@NonNull SampleItem item) {
            binding.title.setText(item.getTitle());
            binding.subtitle.setText(item.getSubtitle());
            binding.chip.setText(item.getSeverityLabel());   // 等级显示文字，不只靠颜色
        }
    }
}
```

- 领域对象需实现 `equals` / `hashCode`（`DiffUtil` 依赖）
- 行布局根用 `MaterialCardView`（整行可点）或 `LinearLayout` + `MaterialDivider`
- **最新在前的列表必须处理"在顶部插入"**。`RecyclerView` 在顶部插入新行时默认锚定在原来那一行上：列表不足一屏时新行看得见（全部可见），一旦比可视区长，新行就被放到可视区上方，要手动往上翻才看得到（真机上从第 6 条起出现，测试环境里从第 4 条起就露出破绽）。做法：给适配器挂一个数据监听器，"停在顶部"时让新行落在最上方，其余情况不动使用者的滚动位置：

```java
/** 列表停在顶部（最新一条还在屏幕上，或列表为空）时，让新到的行保持显示在最上方。 */
final class NewestFirstFollower extends RecyclerView.AdapterDataObserver {
    private final RecyclerView list;

    NewestFirstFollower(@NonNull RecyclerView list) {
        this.list = list;
    }

    static boolean shouldFollow(int firstVisiblePosition, int visibleChildCount) {
        return visibleChildCount == 0 || firstVisiblePosition == 0;
    }

    @Override
    public void onItemRangeInserted(int positionStart, int itemCount) {
        if (positionStart != 0 || !isAtTop()) {
            return;
        }
        list.scrollToPosition(0);       // 发生在下一次布局之前：把布局的锚点定到新行
    }

    private boolean isAtTop() {
        RecyclerView.LayoutManager manager = list.getLayoutManager();
        if (!(manager instanceof LinearLayoutManager)) {
            return true;
        }
        return shouldFollow(((LinearLayoutManager) manager).findFirstVisibleItemPosition(),
                manager.getChildCount());
    }
}

// 界面里：
adapter = new SampleAdapter(callback);
adapter.registerAdapterDataObserver(new NewestFirstFollower(binding.sampleList));   // 与适配器、列表同属本界面，一起回收
binding.sampleList.setAdapter(adapter);
```

  判定逻辑写成不依赖 Android 的静态方法并单独测；界面测试里必须有一条"列表比可视区高"的用例（给列表一个比内容矮的固定高度，见 §9.4）。

## 4. 模态底部弹层（选项较多时）

```java
public final class SamplePickerSheet extends BottomSheetDialogFragment {
    private static final String ARG_OPTION_IDS = "option_ids";
    private static final String REQUEST_KEY = "sample_picker";

    /** 结果经 FragmentResult 回传：宿主用 setFragmentResultListener 接收。 */
    public static SamplePickerSheet newInstance(@NonNull String[] optionIds) {
        SamplePickerSheet sheet = new SamplePickerSheet();
        Bundle args = new Bundle();
        args.putStringArray(ARG_OPTION_IDS, optionIds);
        sheet.setArguments(args);
        return sheet;
    }

    @Nullable @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup container,
                             @Nullable Bundle savedInstanceState) {
        FragmentSamplePickerSheetBinding binding =
                FragmentSamplePickerSheetBinding.inflate(inflater, container, false);
        String[] ids = requireArguments().getStringArray(ARG_OPTION_IDS);
        binding.pickerList.setAdapter(new PickerOptionAdapter(ids, id -> {
            Bundle result = new Bundle();
            result.putString("selected_id", id);
            getParentFragmentManager().setFragmentResult(REQUEST_KEY, result);
            dismiss();
        }));
        return binding.getRoot();
    }
}
```

- 弹层内不做业务判断：点选 → 回传 → 关闭；是否可执行由 ViewModel 决定，失败用 `Snackbar` 反馈
- 弹层布局：标题（`textAppearanceTitleMedium`）+ 垂直 `RecyclerView`（`android:nestedScrollingEnabled="false"`）；每项一行、高度 ≥ 56dp
- 多步弹层的返回行为用**对话框自带的返回分发器**：`BottomSheetDialog` 继承自 `AppCompatDialog`，而它是 `ComponentDialog`，因此有 `getOnBackPressedDispatcher()`。弹层重新显示时对话框会重建，所以在 `onStart` 注册；**禁止**用 `setOnKeyListener` 拦截 `KEYCODE_BACK`

```java
/** 返回：回到上一步；已在第一步则关闭弹层。 */
@Override
public void onStart() {
    super.onStart();
    ComponentDialog dialog = (ComponentDialog) getDialog();
    if (dialog == null) return;
    dialog.getOnBackPressedDispatcher().addCallback(this, new OnBackPressedCallback(true) {
        @Override
        public void handleOnBackPressed() {
            if (!goBackOneStep()) dismiss();
        }
    });
}
```

## 5. 蓝牙数据源：扫描（`data/source/bluetooth/`）

只负责"系统回调 → 原始帧"，**不含**协议解析与业务规则。协议常量（厂商标识、匹配前缀）集中在 `protocol/` 的纯 Java 常量类里，收发两端共用。

```java
/** 低功耗蓝牙广播数据源（接收方向）。调用线程：仅主线程；回调：主线程。 */
public final class BleAdvertisementSource {
    /** 回调统一在主线程。 */
    public interface Listener {
        void onManufacturerData(@NonNull byte[] frame);
        void onScanFailed(@NonNull ErrorCode error);
    }

    private final Context appContext;                  // 只持有 applicationContext
    private final BluetoothManager bluetoothManager;
    private final Handler mainHandler = new Handler(Looper.getMainLooper());

    private BluetoothLeScanner scanner;
    private ScanCallback scanCallback;                 // 非空表示扫描进行中
    private Listener listener;

    public BleAdvertisementSource(@NonNull Context context) {
        appContext = context.getApplicationContext();
        bluetoothManager = (BluetoothManager) appContext.getSystemService(Context.BLUETOOTH_SERVICE);
    }

    /** 设备是否具备低功耗蓝牙能力（不含权限与开关状态）。 */
    public boolean isSupported() {
        return appContext.getPackageManager().hasSystemFeature(PackageManager.FEATURE_BLUETOOTH_LE)
                && adapter() != null;
    }

    public boolean isBluetoothEnabled() {
        BluetoothAdapter adapter = adapter();
        return adapter != null && adapter.isEnabled();
    }

    /** 是否持有扫描所需权限：31+ 为 BLUETOOTH_SCAN；30 及以下为精确定位。 */
    public boolean hasScanPermission() {
        String permission = Build.VERSION.SDK_INT >= Build.VERSION_CODES.S
                ? Manifest.permission.BLUETOOTH_SCAN : Manifest.permission.ACCESS_FINE_LOCATION;
        return ContextCompat.checkSelfPermission(appContext, permission)
                == PackageManager.PERMISSION_GRANTED;
    }

    /** 开始扫描；调用方必须先确认 hasScanPermission() 与 isBluetoothEnabled()。重复调用无效果。 */
    public void start(@NonNull Listener value) {
        if (scanCallback != null) return;
        BluetoothAdapter adapter = adapter();
        if (!hasScanPermission() || adapter == null) {
            throw new IllegalStateException("scan precondition not met");
        }
        BluetoothLeScanner leScanner = adapter.getBluetoothLeScanner();
        if (leScanner == null) {
            value.onScanFailed(ErrorCode.SCAN_FAILED);
            return;
        }
        // 系统级过滤：只有匹配协议标识的广播才会唤醒应用
        ScanFilter filter = new ScanFilter.Builder()
                .setManufacturerData(BleProtocol.MANUFACTURER_ID,
                        BleProtocol.MATCH_PREFIX, BleProtocol.MATCH_MASK)
                .build();
        ScanSettings settings = new ScanSettings.Builder()
                .setScanMode(ScanSettings.SCAN_MODE_BALANCED)
                .build();
        scanCallback = new ScanCallback() {
            @Override
            public void onScanResult(int callbackType, @NonNull ScanResult result) {
                ScanRecord record = result.getScanRecord();
                byte[] data = record == null ? null
                        : record.getManufacturerSpecificData(BleProtocol.MANUFACTURER_ID);
                Listener current = listener;
                if (data != null && current != null) {
                    deliver(() -> current.onManufacturerData(data));
                }
            }

            @Override
            public void onScanFailed(int errorCode) {
                // 系统报告扫描失败：先按已停止收尾，再把平台错误码换成本应用的错误码上报
                deliver(() -> {
                    Listener current = listener;
                    stop();
                    if (current != null) current.onScanFailed(ErrorCode.fromScanFailure(errorCode));
                });
            }
        };
        listener = value;
        scanner = leScanner;
        // 平台没有"带 Handler"的重载：系统回调不保证在主线程，由 deliver() 统一切回主线程
        scanner.startScan(Collections.singletonList(filter), settings, scanCallback);
    }

    /** 停止扫描；与 start 对称，可重复调用。 */
    public void stop() {
        if (scanCallback == null) return;
        try {
            scanner.stopScan(scanCallback);
        } catch (SecurityException e) {
            // 扫描期间权限被撤销：系统已自行停止扫描，按已停止处理
        }
        scanner = null;
        scanCallback = null;
        listener = null;
    }

    @Nullable
    private BluetoothAdapter adapter() {
        return bluetoothManager == null ? null : bluetoothManager.getAdapter();
    }

    /** 系统回调不保证在主线程：不在主线程时切回主线程。 */
    private void deliver(Runnable action) {
        if (Looper.myLooper() == Looper.getMainLooper()) {
            action.run();
        } else {
            mainHandler.post(action);
        }
    }
}
```

蓝牙开关变化用广播接收，在界面的 `onStart` 注册、`onStop` 注销（接收器封装在数据源一侧的监听类里，界面不引用蓝牙平台类）：

```java
private final BroadcastReceiver bluetoothStateReceiver = new BroadcastReceiver() {
    @Override
    public void onReceive(Context context, Intent intent) {
        int state = intent.getIntExtra(BluetoothAdapter.EXTRA_STATE, BluetoothAdapter.ERROR);
        viewModel.onBluetoothStateChanged(state == BluetoothAdapter.STATE_ON);
    }
};

@Override
protected void onStart() {
    super.onStart();
    IntentFilter filter = new IntentFilter(BluetoothAdapter.ACTION_STATE_CHANGED);
    ContextCompat.registerReceiver(this, bluetoothStateReceiver, filter, ContextCompat.RECEIVER_EXPORTED);
}

@Override
protected void onStop() {
    unregisterReceiver(bluetoothStateReceiver);
    super.onStop();
}
```

## 6. 蓝牙数据源：广播（发送方向）

分两层写：**启停时序**是纯 Java（用普通单元测试测透），**平台调用**是薄适配层（Robolectric 只能覆盖到启动之前的分支，见 §9）。

### 6.1 启停时序（纯 Java，不依赖 Android）

规则：同一时刻只保持一个广播集。新请求到来时若有广播在进行，先停旧的；旧的以**任何方式**结束（到时、被停、启动失败）之后，再启动等待中的新请求——只支持单个广播器的机型上，并发启停会失败。等待中的请求只保留最新的一个。

```java
final class AdvertisingSequencer<Request> {
    /** 平台端：真正去启动 / 停止广播集，并安排兜底检查。令牌标识一次启动请求。 */
    interface Port<Request> {
        void start(int token, Request request);      // 结果经 onStarted 回报（可以同步回报）
        boolean stop(int token);                     // false = 已无法停止，按已停止处理
        void schedule(Runnable guard, long delayMillis);
    }

    /** 一次广播请求的结局。 */
    interface Callback {
        void onFinished();                           // 到时或被停
        void onFailed(@NonNull ErrorCode error);     // 未能开始
    }

    static final long REPLACE_TIMEOUT_MS = 300;      // 等平台回报"已停止"的最长时间
    static final long DURATION_GRACE_MS = 500;      // 到时兜底比持续时长多等的时间
    // 状态：当前广播（令牌 + 回调）、等待中的请求（令牌 + 内容 + 回调 + 时长）
    // advertise(request, callback, durationMillis)：没有进行中的广播 → 立即 start，并安排"到时兜底"；
    //                                               否则记为等待、停掉当前的、安排兜底检查
    // stop()：丢弃等待中的请求；有进行中的广播 → 请求停止
    // onStarted(token, failure)：只处理"当前令牌 + 失败" → 结束当前 → 启动等待中的
    // onStopped(token)：只处理当前令牌 → 结束当前 → 启动等待中的
    // expire(token)：到时兜底。仍是当前令牌 → port.stop(token) 释放资源 → onStopped(token)
}
```

必须测透的时序（每一行一个用例）：

| 时序 | 期望 |
|------|------|
| 空闲时请求 | 立即启动 |
| 进行中再请求 | 先停旧的；旧的回报"已停止"之后才启动新的 |
| 旧的那条启动**失败**（而不是被停） | 新请求照样被启动 |
| 平台已无法停止（权限失效） | 立即按已停止收尾；请求方收到**恰好一次** onFinished |
| 平台迟迟不回报"已停止" | 兜底到点后按已停止处理，新请求得以启动 |
| **时长到期，平台不回报"已停止"**（真机上出现过，广播集也不释放） | 到时兜底：主动让平台释放资源，请求方收到**恰好一次** onFinished；之后迟到的回报被忽略 |
| 时长到期，平台按时回报"已停止" | 到时兜底什么都不做，不多出停止调用 |
| 已被替换的旧广播、或启动失败的请求，其到时兜底迟到 | 什么都不做，不影响当前广播 |
| 等待中的请求带着自己的时长 | 轮到它启动时，兜底按它的时长安排 |
| 旧广播的回报姗姗来迟 | 忽略，不影响新广播 |
| 连续三次请求 | 只有最后一个在第一个结束后被启动；中间的从未启动 |
| 通知请求方期间又来新请求（重入） | 等待中的请求继续等新广播结束，不出现两个并发 |
| stop() 时还有等待中的请求 | 等待中的被丢弃，不会之后突然启动 |

### 6.2 平台适配层（薄）

📎 类名、帧内容均为示例。

```java
public final class BleAdvertisementSink implements … {
    private static final String TAG = "BleAdvertisementSink";

    /**
     * 交给系统的持续时长固定为 0（不限时），由时序类自己计时收尾。真机实测（小米 Android 13）：带时长启动的
     * 广播集在约 100 毫秒后被协议栈静默停用（状态码 60）且不通知应用，对端基本收不到。
     */
    static final int PLATFORM_DURATION_SECONDS = 0;

    /** 一次广播请求：帧本体。持续时长由时序类掌握，不随请求下发给平台。 */
    private static final class Request { … }

    private final Context appContext;
    private final Handler mainHandler = new Handler(Looper.getMainLooper());
    private final BluetoothManager bluetoothManager;
    /** 每个进行中的令牌对应的系统回调对象。 */
    private final Map<Integer, AdvertisingSetCallback> callbacks = new HashMap<>();
    /** 最近一次启动时取得的广播器；停止时必须用同一个实例。 */
    private BluetoothLeAdvertiser advertiser;
    private final AdvertisingSequencer<Request> sequencer;

    public void advertise(@NonNull byte[] frame, int durationSeconds, @NonNull Callback callback) {
        if (!hasAdvertisePermission()) {
            callback.onFailed(ErrorCode.ADVERTISE_PERMISSION_MISSING);
            return;
        }
        // 持续时长交给时序类：到时后由它让平台停止并按"已结束"收尾（理由见 PLATFORM_DURATION_SECONDS）
        sequencer.advertise(new Request(frame), callback, durationSeconds * 1000L);
    }

    public void stop() {
        sequencer.stop();
    }

    /** 把"启动一个广播集"与"停止一个广播集"落到系统接口上。 */
    private final class PlatformPort implements AdvertisingSequencer.Port<Request> {
        @Override
        public void start(int token, Request request) {
            if (!hasAdvertisePermission()) {         // 等待期间权限可能已被撤销
                sequencer.onStarted(token, ErrorCode.ADVERTISE_PERMISSION_MISSING);
                return;
            }
            BluetoothLeAdvertiser current = currentAdvertiser();
            if (current == null) {
                sequencer.onStarted(token, ErrorCode.BLUETOOTH_UNSUPPORTED);
                return;
            }
            AdvertisingSetCallback callback = new AdvertisingSetCallback() {
                @Override
                public void onAdvertisingSetStarted(@NonNull AdvertisingSet set, int txPower, int status) {
                    if (status == ADVERTISE_SUCCESS) return;
                    failStart(token, mapAdvertiseFailure(status));
                }

                // 主动停止时系统会回调这里；时长到期时不一定回调，所以不能只靠它收尾
                @Override
                public void onAdvertisingSetStopped(@NonNull AdvertisingSet set) {
                    callbacks.remove(token);
                    sequencer.onStopped(token);
                }
            };
            callbacks.put(token, callback);
            advertiser = current;
            try {
                // 带时长参数的重载共 9 个参数：参数、广播数据、扫描响应、周期广播参数、周期广播数据、持续秒数、最大事件数、回调、处理者
                // 持续秒数固定传 0：时长由时序类掌握（理由见 PLATFORM_DURATION_SECONDS）
                current.startAdvertisingSet(buildParameters(), buildData(request.frame), null, null, null,
                        PLATFORM_DURATION_SECONDS, 0, callback, mainHandler);
            } catch (SecurityException e) {
                // 判断权限之后权限又被撤销：系统不会开始广播
                Log.w(TAG, "广播所需的权限已被撤销", e);
                failStart(token, ErrorCode.ADVERTISE_PERMISSION_MISSING);
            } catch (RuntimeException e) {
                // 系统拒绝启动广播（例如数据被当前机型拒绝）
                Log.w(TAG, "启动广播失败", e);
                failStart(token, ErrorCode.ADVERTISE_FAILED);
            }
        }

        @Override
        public boolean stop(int token) {
            AdvertisingSetCallback callback = callbacks.get(token);
            BluetoothLeAdvertiser started = advertiser;
            if (callback == null || started == null || !hasAdvertisePermission()) {
                return false;       // 已无法调用系统接口：由时序层按"已停止"收尾
            }
            try {
                started.stopAdvertisingSet(callback);
                return true;
            } catch (SecurityException e) {
                // 停止前权限被撤销：系统已自行停止广播
                Log.w(TAG, "停止广播时权限已失效", e);
                return false;
            } catch (IllegalArgumentException e) {
                // 给出的回调与系统记录的不一致：说明它早已停止
                Log.w(TAG, "要停止的广播不存在", e);
                return false;
            }
        }

        @Override
        public void schedule(Runnable guard, long delayMillis) {
            mainHandler.postDelayed(guard, delayMillis);
        }
    }

    /** 系统没有受理启动（或直接拒绝）：清理回调记录并回报时序层。 */
    private void failStart(int token, ErrorCode error) {
        callbacks.remove(token);
        sequencer.onStarted(token, error);
    }
}
```

广播参数（传统广播：兼容性最好）：

```java
private static AdvertisingSetParameters buildParameters() {
    return new AdvertisingSetParameters.Builder()
            .setLegacyMode(true)                    // API 26 起提供；注意不是 setLegacy（那是扫描设置里的方法）
            .setConnectable(false)
            .setScannable(false)
            .setInterval(AdvertisingSetParameters.INTERVAL_LOW)
            .setTxPowerLevel(AdvertisingSetParameters.TX_POWER_HIGH)
            .build();
}

/** 只放一个厂商自定义数据结构（厂商标识 + 帧本体）；不附带设备名与发射功率指示。 */
private static AdvertiseData buildData(byte[] frame) {
    return new AdvertiseData.Builder()
            .addManufacturerData(BleProtocol.MANUFACTURER_ID, frame)
            .setIncludeDeviceName(false)
            .setIncludeTxPowerLevel(false)
            .build();
}
```

**实现时容易写错的地方**（都实际踩过）：

- 旧广播以"启动失败"结束时，也要接着启动等待中的新广播——只处理"已停止"会让新请求永远不启动
- 自己模拟"已停止"时，不要先把当前回调置空再调用它：回调一进来会因"当前回调不是自己"而直接返回，上层永远收不到通知
- 蓝牙权限名、系统请求动作集中放在数据源一侧，并按系统版本区分（旧系统的广播权限是普通权限，安装即授予，不需要申请）

## 7. 纯 Java 编解码（`protocol/`，JVM 单元测试直接覆盖）

```java
public final class ProtocolException extends Exception {
    private final ErrorCode code;

    ProtocolException(@NonNull ErrorCode code) {
        super(code.name());
        this.code = code;
    }

    @NonNull public ErrorCode getCode() { return code; }
}
```

```java
public final class SampleFrameCodec {
    public static final int VERSION = 1;
    public static final int HEADER_LENGTH = 9;    // 📎 长度由 D3 字段表逐项相加得出

    private SampleFrameCodec() { }

    /** 编码；小端序。 */
    @NonNull
    public static byte[] encode(@NonNull SampleFrame frame) {
        ByteBuffer buffer = ByteBuffer.allocate(HEADER_LENGTH).order(ByteOrder.LITTLE_ENDIAN);
        buffer.put((byte) VERSION);                          // 1 字节
        buffer.put((byte) frame.getTypeCode());              // 1 字节
        buffer.put((byte) frame.getSeverityCode());          // 1 字节
        buffer.putShort((short) frame.getSequence());        // 2 字节
        buffer.putInt((int) frame.getTimestampSeconds());    // 4 字节
        return buffer.array();
    }

    /** 解码；先校验长度再逐字段读取，越界取值映射为"未知"。 */
    @NonNull
    public static SampleFrame decode(@NonNull byte[] raw) throws ProtocolException {
        ByteBuffer buffer = ByteBuffer.wrap(raw).order(ByteOrder.LITTLE_ENDIAN);
        if (buffer.remaining() < HEADER_LENGTH) throw new ProtocolException(ErrorCode.BAD_LENGTH);
        int version = Byte.toUnsignedInt(buffer.get());
        if (version != VERSION) throw new ProtocolException(ErrorCode.UNSUPPORTED_VERSION);
        int type = Byte.toUnsignedInt(buffer.get());
        int severity = Byte.toUnsignedInt(buffer.get());
        int sequence = Short.toUnsignedInt(buffer.getShort());
        long timestamp = Integer.toUnsignedLong(buffer.getInt());
        return new SampleFrame(DisasterType.fromCode(type), Severity.fromCode(severity), sequence, timestamp);
    }
}
```

枚举：整数 `code` + 显示文案资源键，未知值映射为"未知"项。

```java
public enum Severity {
    UNKNOWN(0, R.string.severity_unknown),
    MINOR(1, R.string.severity_minor);           // 📎 取值与业务枚举池一致

    private final int code;
    @StringRes private final int labelRes;

    Severity(int code, @StringRes int labelRes) { this.code = code; this.labelRes = labelRes; }

    public int getCode() { return code; }
    @StringRes public int getLabelRes() { return labelRes; }

    @NonNull
    public static Severity fromCode(int code) {
        for (Severity value : values()) {
            if (value.code == code) return value;
        }
        return UNKNOWN;
    }
}
```

## 8. JVM 单元测试（`src/test/java/`，JUnit 4）

```java
public class SampleFrameCodecTest {
    @Test
    public void decode_afterEncode_returnsSameFields() throws ProtocolException {
        SampleFrame original = SampleFixtures.frame();
        SampleFrame decoded = SampleFrameCodec.decode(SampleFrameCodec.encode(original));
        assertEquals(original, decoded);
    }

    @Test
    public void decode_truncated_throwsBadLength() {
        byte[] frame = SampleFrameCodec.encode(SampleFixtures.frame());
        ProtocolException error = assertThrows(ProtocolException.class,
                () -> SampleFrameCodec.decode(Arrays.copyOf(frame, 3)));
        assertEquals(ErrorCode.BAD_LENGTH, error.getCode());
    }

    @Test
    public void decode_unknownSeverity_mapsToUnknown() throws ProtocolException {
        byte[] frame = SampleFrameCodec.encode(SampleFixtures.frame());
        frame[2] = (byte) 0x7F;                   // 等级字段位于偏移 2
        assertEquals(Severity.UNKNOWN, SampleFrameCodec.decode(frame).getSeverity());
    }
}
```

ViewModel 测试用假的 Repository + `InstantTaskExecutorRule`（让 `LiveData` 在当前线程立即分发）：

```java
public class SampleViewModelTest {
    @Rule public final InstantTaskExecutorRule instantExecutor = new InstantTaskExecutorRule();

    private final FakeSampleRepository repository = new FakeSampleRepository();

    @Test
    public void onToggleRunning_whenIdle_startsRepository() {
        SampleViewModel viewModel = new SampleViewModel(repository);
        viewModel.onToggleRunning();
        assertTrue(repository.started);
    }

    @Test
    public void items_emittedByRepository_appearInUiState() {
        SampleViewModel viewModel = new SampleViewModel(repository);
        repository.emitItems(Collections.singletonList(SampleFixtures.item()));
        assertEquals(1, viewModel.getUiState().getValue().getItems().size());
    }

    @Test
    public void onCleared_detachesFromRepository() {
        SampleViewModel viewModel = new SampleViewModel(repository);
        viewModel.onCleared();
        assertFalse(repository.hasObservers());
    }
}
```

测试夹具与假仓库放 `src/test/java/` 的同名包下；测试不依赖真实蓝牙、网络或设备。

## 9. 平台适配层与界面的自动化测试（Robolectric）

📎 以下为实测 Robolectric 4.18.1（Android 16 框架包）得到的用法；升级版本后如有异常先核对这一节。

### 9.1 什么放在纯 Java 里、什么留在适配层

| 逻辑 | 放哪 | 怎么测 |
|------|------|--------|
| 有分支、有先后顺序、可能重入的时序（启停、替换、兜底） | 纯 Java 类：平台端以"端口 + 回调"注入 | 普通 JUnit + 假端口，逐条时序写用例 |
| 编解码、去重、状态合并、ViewModel | 纯 Java / 仅依赖 LiveData | 普通 JUnit（`InstantTaskExecutorRule`） |
| 取系统服务、组装参数对象、把系统回调转给纯 Java 类、权限判断、异常映射 | Android 类（薄） | Robolectric |
| 界面：启动、渲染状态、系统请求流程、列表与弹层 | — | Robolectric 真实启动界面 |

### 9.2 Robolectric 的替身能做什么、不能做什么

| 能力 | 替身 / 做法 | 说明 |
|------|-----------|------|
| 扫描 | `ShadowBluetoothLeScanner` | `startScan(filters, settings, callback)` 被完整替换：`getScanCallbacks()` 查登记，`getActiveScans()` 取过滤条件与设置；`addScanResult()` **预置**的结果会在 `startScan` 时按过滤条件投递给回调——可顺带验证系统级过滤确实放行本协议的帧 |
| 广播 | `ShadowBluetoothLeAdvertiser` | 只替换 6 参的 `startAdvertisingSet` 与旧版 `startAdvertising`，**不替系统回调**；带时长的 9 参重载走真实代码，调用会正常返回但不会有任何回调。所以启停时序必须放在纯 Java 类里测 |
| 蓝牙开关 | `ShadowBluetoothAdapter.setEnabled(boolean)` | 同时影响 `isEnabled()` 与 `getState()`。**注意**：替身在蓝牙关闭时照样给出扫描器 / 广播器对象，而真机上是 null——"蓝牙关闭 → 系统不提供扫描器"这条分支造不出来，属于真机验证范围 |
| 系统特性 | `ShadowPackageManager.setSystemFeature(String, boolean)` | 例如 `FEATURE_BLUETOOTH_LE` |
| 运行时权限 | `ShadowApplication.grantPermissions(...)` / `denyPermissions(...)` | 影响 `checkSelfPermission` |
| 定位服务开关 | `ShadowLocationManager.setLocationEnabled(boolean)` | 用 `@Config(sdk = 30)` 跑旧系统分支 |
| 界面 | `Robolectric.buildActivity(X.class).setup()` | 能发现布局、主题、绑定类、清单等运行时崩溃；**不渲染像素**，看不到实际样子，也测不了手势与动画 |
| 弹层返回 | `dialog.onBackPressed()` | 会走对话框自带的返回分发器，可验证"第二步返回第一步" |

### 9.3 配置

- `build.gradle`：`testOptions { unitTests { includeAndroidResources = true } }`；依赖 `testImplementation` 引入 Robolectric
- `src/test/resources/robolectric.properties`：`sdk=36`（默认取 targetSdk）与 `application=<测试用应用类>`；测试应用类覆盖依赖容器的创建，换成用假数据源装配
- 旧系统分支：类或方法上加 `@Config(sdk = 30)`。**每多一个 SDK 就多下载一个框架包**（一百多兆），尽量少用
- 框架包在**测试运行时**由 Robolectric 自己下载（不经过 Gradle），默认从 Maven 中央仓库；慢的话用系统属性 `robolectric.dependency.repo.url` 指向镜像。镜像地址建议经"可选项目属性"从用户级 `gradle.properties` 注入，仓库内不写任何镜像

### 9.4 写法要点（都是实际踩过的）

- 取应用：`RuntimeEnvironment.getApplication()`（没有 `getApplicationContext()`）
- 取替身：`Shadow.extract(obj)`（泛型推断，不用记 `Shadows.shadowOf` 的重载）
- 界面测试加 `@LooperMode(LooperMode.Mode.PAUSED)`，用 `Shadow.extract(Looper.getMainLooper()).idle()` 推进主线程
- **静态状态跨用例保留**：应用类只加载一次，静态的假数据源要提供 `reset()`，在每个用例的 `@Before` 里调用（计数器、进行中的收发都要清）
- RecyclerView 要手动 `measure + layout` 才有行；`ListAdapter` 的差异在后台线程计算，断言前**轮询等待**条件成立（带超时），不要固定 sleep
- **手动布局不是最终布局**：`idle()` 之后系统还会按真实窗口尺寸再布局一次。默认配置下窗口很小，列表区域可能只有约一行高，之前手动布局出来的行会被挤出可视区（断言"第 1 行不存在"）。两个后果：① 等待辅助方法在最后一次 `idle()` 之后**再按测试自己的尺寸布局一次**，断言一律以它为准；② 测滚动行为时给列表一个比内容矮的**固定**高度（`MeasureSpec.EXACTLY`，例如 400 像素），每次 `idle()` 之后都重新布局——只按"内容多高就多高"布局的用例永远测不到滚动相关的问题（最新在前列表的缺陷就是这样漏掉的）
- 权限流程：`Shadow.extract(activity).getNextStartedActivity()` 拿到的申请意图是**框架形式**的（`android.content.pm.action.REQUEST_PERMISSIONS`，权限列表在 `android.content.pm.extra.REQUEST_PERMISSIONS_NAMES`）——androidx 的契约最终落到框架的 `requestPermissions`。回传结果用 `receiveResult(request, RESULT_OK, new Intent(request).putExtra("android.content.pm.extra.REQUEST_PERMISSIONS_RESULTS", new int[]{...}))`；键名后缀是 `RESULTS`（与 `_NAMES` 同一套命名），不是旧文档里的 `PERMISSION_GRANT_RESULTS`。拿不准时反汇编框架方法确认：方法体在 `$$robo$$…` 前缀的同名方法里
- 想断言"没有再发起请求"用 `peekNextStartedActivity()`（`getNextStartedActivity()` 适用于"应当有"的场景，两者不要混用辅助方法）
- `ScanRecord.parseFromBytes` 不对公众开放：用反射调用；`AdvertiseData.getManufacturerSpecificData()` 返回 `SparseArray`
- 测试代码里不要用高版本 Java API（如 `List.of`）：Lint 的 `NewApi` 同样检查测试源码
- 假数据源的"结果字段"在多次调用之间要清掉，否则上一个结果会冒充这一个
