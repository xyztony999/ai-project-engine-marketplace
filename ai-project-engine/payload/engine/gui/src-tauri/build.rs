fn main() {
    // tauri_build 不监听 icons/ 变化（2026-10-27 实测：换 icon.ico 后增量构建仍嵌旧资源）
    // ——显式声明，保证图标更新必然触发 Windows 资源重嵌
    println!("cargo:rerun-if-changed=icons/icon.ico");
    println!("cargo:rerun-if-changed=icons/icon.png");
    tauri_build::build();
}
