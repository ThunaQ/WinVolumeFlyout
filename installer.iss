#define MyAppName "WinVolumeFlyout"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "TunaHA"
#define MyAppURL "https://github.com/ThunaQ/WinVolumeFlyout"
#define MyAppExeName "WinVolumeFlyout.exe"

[Setup]
AppId={{8F4E2B1A-9C3D-4E7B-A1F5-6D2C8E9B0A41}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=release-build
OutputBaseFilename=WinVolumeFlyout-v1.0.0-Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=WinVolumeFlyout_SingleInstance_Mutex
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startupicon"; Description: "Windows açıldığında otomatik başlat"; GroupDescription: "Ek Seçenekler:"

[Files]
; Az önce derlediğimiz tek dosya exe'yi kurulum paketine dahil eder
Source: "release-build\WinVolumeFlyout-v1.0.0-Portable.exe"; DestDir: "{app}"; DestName: "{#MyAppExeName}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{#MyAppName} Kaldır"; Filename: "{uninstallexe}"

[Registry]
Root: HKCU; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startupicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{#MyAppName} uygulamasını şimdi başlat"; Flags: nowait postinstall skipifsilent