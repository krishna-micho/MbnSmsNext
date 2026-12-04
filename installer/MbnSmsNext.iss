; MbnSms Next - Inno Setup 6 脚本
; 编译：iscc.exe installer\MbnSmsNext.iss
; 产物：dist\MbnSmsNext-<版本>-Setup.exe
; 注意：安装包里的 exe 应先由 pack.ps1 生成到 dist\，或直接指向 build\MbnSmsNext.exe

#define AppName "MbnSms Next"
#define AppVersion "2.0.8"
#define AppPublisher "Krishna Micho"
#define AppUrl "https://github.com/krishna-micho"
#define AppExe "MbnSmsNext.exe"
#define SourceExe "..\build\MbnSmsNext.exe"
#define SourceDir ".."

[Setup]
AppId={{7b1c2f24-2c1a-4f27-9a6c-4b8f0f5f2a11}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}
AppUpdatesURL={#AppUrl}
VersionInfoVersion={#AppVersion}.0
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} Setup
VersionInfoCopyright=Copyright (c) 2026 {#AppPublisher}
DefaultDirName={autopf}\MbnSms Next
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=MbnSmsNext-{#AppVersion}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
SetupIconFile=..\Resources\app.ico

[Languages]
Name: "chinesesimplified"; MessagesFile: "lang\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "chinesetraditional"; MessagesFile: "lang\ChineseTraditional.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "登录 Windows 后自动启动（托盘）"; GroupDescription: "启动选项:"; Flags: unchecked

[Files]
Source: {#SourceExe}; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\lang\*.json"; DestDir: "{app}\Lang"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\卸载 {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "运行 {#AppName}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#AppExe}"; Parameters: "--autostart on"; Flags: runhidden; Tasks: autostart

[UninstallRun]
Filename: "{app}\{#AppExe}"; Parameters: "--autostart off"; Flags: runhidden skipifdoesntexist; RunOnceId: "ClearAutoStart"

[UninstallDelete]
; 用户数据（短信、联系人）默认保留；勾选“同时删除数据”时才清理
Type: filesandordirs; Name: "{app}"

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
  Answer: Integer;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}\MbnSmsNext');
    if DirExists(DataDir) then
    begin
      Answer := MsgBox('是否同时删除本地数据（短信记录、联系人、设置）？' + #13#10 + DataDir,
        mbConfirmation, MB_YESNO);
      if Answer = IDYES then
        DelTree(DataDir, True, True, True);
    end;
  end;
end;
