// engine-gui 桌面壳（engine-gui-vue D-2 的 Tauri 形态）
// 职责：窗口（WebView2，加载本机 server）+ spawn 系统 node 运行 server.js（隐藏控制台）
//      + 端口占用则复用既有实例不重复启服 + 单实例锁 + 退出杀子进程。
// 前端/服务端零改动：窗口即 http://127.0.0.1:47730/。
#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

use std::net::TcpStream;
use std::process::{Child, Command};
use std::sync::Mutex;
use std::time::{Duration, Instant};
#[cfg(windows)]
use std::os::windows::process::CommandExt;

use tauri::Manager;

const HOST: &str = "127.0.0.1";
const PORT: u16 = 47730;

struct ServerChild(Mutex<Option<Child>>);

// windows 子系统无控制台——诊断日志写 %TEMP%/engine-gui-shell.log（常开：体量极小，桌面壳排障刚需）
fn log(msg: &str) {
    use std::io::Write;
    let f = std::env::temp_dir().join("engine-gui-shell.log");
    if let Ok(mut f) = std::fs::OpenOptions::new().create(true).append(true).open(f) {
        let _ = writeln!(f, "[{}] {}", std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).map(|d| d.as_secs()).unwrap_or(0), msg);
    }
}

fn port_in_use() -> bool {
    TcpStream::connect((HOST, PORT)).is_ok()
}

fn spawn_server() -> Option<Child> {
    // server.js 位于 <gui>/src-tauri/../server.js（构建期固化绝对路径，不依赖工作目录）
    // canonicalize 会产生 \\?\ 前缀（verbatim），node 的模块解析不支持——剥掉
    let server = match std::path::PathBuf::from(env!("CARGO_MANIFEST_DIR"))
        .join("..")
        .join("server.js")
        .canonicalize()
    {
        Ok(p) => {
            let s = p.to_string_lossy();
            match s.strip_prefix(r"\\?\") {
                Some(stripped) => std::path::PathBuf::from(stripped.to_string()),
                None => p,
            }
        }
        Err(e) => {
            log(&format!("server.js 定位失败: {e}"));
            return None;
        }
    };
    let mut cmd = Command::new("node");
    cmd.arg(&server).arg("--port").arg(PORT.to_string());
    #[cfg(windows)]
    cmd.creation_flags(0x0800_0000); // CREATE_NO_WINDOW
    match cmd.spawn() {
        Ok(c) => {
            log(&format!("server 已 spawn: node {} (pid {})", server.display(), c.id()));
            #[cfg(windows)]
            {
                if !assign_kill_on_close(&c) {
                    log("Job Object 绑定失败——强杀父进程时子进程可能残留（优雅关闭不受影响）");
                }
            }
            Some(c)
        }
        Err(e) => {
            log(&format!("server spawn 失败: {e}（PATH 中无 node.exe？）"));
            None
        }
    }
}

fn wait_port(timeout: Duration) -> bool {
    let start = Instant::now();
    while start.elapsed() < timeout {
        if port_in_use() {
            return true;
        }
        std::thread::sleep(Duration::from_millis(150));
    }
    false
}

// Windows Job Object（KILL_ON_JOB_CLOSE）：父进程无论以何种方式退出（含强杀/崩溃），
// 内核自动终结 job 内子进程——补 RunEvent::Exit 只能覆盖优雅关闭的缺口。
// job 句柄刻意不关闭，随进程生命周期终结。
#[cfg(windows)]
fn assign_kill_on_close(child: &Child) -> bool {
    use windows_sys::Win32::Foundation::HANDLE;
    use windows_sys::Win32::System::JobObjects::{
        AssignProcessToJobObject, CreateJobObjectW, JobObjectExtendedLimitInformation,
        SetInformationJobObject, JOBOBJECT_EXTENDED_LIMIT_INFORMATION,
        JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE,
    };
    use windows_sys::Win32::System::Threading::{OpenProcess, PROCESS_SET_QUOTA, PROCESS_TERMINATE};

    unsafe {
        let job = CreateJobObjectW(std::ptr::null(), std::ptr::null());
        if job.is_null() {
            return false;
        }
        let mut info: JOBOBJECT_EXTENDED_LIMIT_INFORMATION = std::mem::zeroed();
        info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
        if SetInformationJobObject(
            job,
            JobObjectExtendedLimitInformation,
            &info as *const _ as *const core::ffi::c_void,
            std::mem::size_of::<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>() as u32,
        ) == 0 {
            return false;
        }
        let proc = OpenProcess(PROCESS_TERMINATE | PROCESS_SET_QUOTA, 0, child.id());
        if proc.is_null() {
            return false;
        }
        let ok = AssignProcessToJobObject(job, proc as HANDLE) != 0;
        // 进程句柄即可关闭（job 持有引用）；job 句柄保留至进程退出
        windows_sys::Win32::Foundation::CloseHandle(proc);
        ok
    }
}

fn main() {
    tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _argv, _cwd| {
            // 二开：聚焦既有窗口（与被移除的 Electron 单实例锁语义一致）
            if let Some(w) = app.get_webview_window("main") {
                let _ = w.set_focus();
            }
        }))
        // 原生目录选择（远程页 http://127.0.0.1:47730 经 capabilities remote 授权调用）
        .plugin(tauri_plugin_dialog::init())
        // 外链走系统默认浏览器（Markdown 文档 http 链接不得在 WebView 内就地导航顶掉应用）
        .plugin(tauri_plugin_opener::init())
        .setup(|app| {
            let mut child = None;
            if !port_in_use() {
                child = spawn_server();
                if !wait_port(Duration::from_secs(20)) {
                    log("server 未在 20s 内就绪（node 未安装或启动失败）——窗口将显示连接错误");
                }
            } else {
                log("端口 47730 已被占用 → 复用既有 server 实例");
            } // 端口被占 → 复用既有 server（例如 npm start 已在跑），不重复启服
            app.manage(ServerChild(Mutex::new(child)));
            Ok(())
        })
        .build(tauri::generate_context!())
        .expect("tauri 构建失败")
        .run(|app, event| {
            if let tauri::RunEvent::Exit = event {
                if let Some(state) = app.try_state::<ServerChild>() {
                    if let Ok(mut guard) = state.0.lock() {
                        if let Some(mut c) = guard.take() {
                            let _ = c.kill();
                        }
                    }
                }
            }
        });
}
