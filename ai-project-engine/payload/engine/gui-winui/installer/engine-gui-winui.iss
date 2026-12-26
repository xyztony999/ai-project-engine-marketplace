; engine-gui WinUI 原生客户端安装脚本（Inno Setup 6）——发布切换轮（2026-12-12，用户拍板 WinUI 上位）。
; 由 build-winui.yml 在 CI 里调 ISCC 编译：
;   ISCC /DAppVersion=<版本> /DPublishDir=<自包含发布目录> engine/gui-winui/installer/engine-gui-winui.iss
; 安装语义：按用户安装（PrivilegesRequired=lowest → 默认落 %LOCALAPPDATA%\Programs\engine-gui-winui，
; 免管理员、免 UAC）；自包含发布全量入 app（含 engine-root 引擎闭包，全新用户零配置）；
; 开始菜单 + 可选桌面快捷方式；带卸载器。卸载只删 {app} 自身，不碰用户数据（~/.ai-project-engine）。

#define MyAppName "engine 工作台"
#define MyAppExeName "EngineGuiWinUI.exe"

[Setup]
AppId={{7E1A2C64-9B3D-4F58-8A02-C57D33E1B7A0}
AppName={#MyAppName}
AppVersion={#AppVersion}
AppPublisher=ai-project-engine
DefaultDirName={autopf}\engine-gui-winui
PrivilegesRequired=lowest
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
OutputDir={#OutputDir}
OutputBaseFilename=engine-gui-winui-{#AppVersion}-setup-win-x64
UninstallDisplayIcon={app}\{#MyAppExeName}
DisableProgramGroupPage=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

; engine-stack-market（2026-12-26 /fix）：新版本不再内置技术栈（engine-root/profiles 已从发布闭包移除）；
; 升级安装时清掉旧版本遗留的 engine-root\profiles，避免旧的「旧版内置」栈一直残留（新版本请到技术栈广场安装官方栈）。
[InstallDelete]
Type: filesandordirs; Name: "{app}\engine-root\profiles"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
