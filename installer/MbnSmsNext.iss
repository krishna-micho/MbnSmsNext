; MbnSms Next - Inno Setup 6 脚本
; 编译（64 位安装包）：iscc.exe installer\MbnSmsNext.iss
; 编译（32 位安装包）：iscc.exe /DARCH=x86 installer\MbnSmsNext.iss
; 两者都编：          powershell -File installer\build-installer.ps1
; 产物：dist\MbnSmsNext-<版本>-Setup.exe / dist\MbnSmsNext-<版本>-x86-Setup.exe
; 注意：安装包里的 exe 应先由 pack.ps1 生成到 dist\，或直接指向 build\MbnSmsNext.exe

#define AppName "MbnSms Next"
#define AppVersion "2.0.10"
#define AppPublisher "Krishna Micho"
#define AppUrl "https://github.com/krishna-micho"
#define AppExe "MbnSmsNext.exe"
#define SourceExe "..\build\MbnSmsNext.exe"
#define SourceDir ".."

; 目标架构：x64（默认）或 x86。主程序是 AnyCPU，两种安装包装的是同一个 exe。
#ifndef ARCH
  #define ARCH "x64"
#endif
#if ARCH == "x86"
  #define ArchSuffix "-x86"
#else
  #define ArchSuffix ""
#endif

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
OutputBaseFilename=MbnSmsNext-{#AppVersion}{#ArchSuffix}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.17763
; x86 包允许在 32 位与 64 位 Windows 上安装；x64 包只允许 64 位 Windows。
#if ARCH == "x86"
ArchitecturesAllowed=x86compatible
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif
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
const
  DotNet48Release = 528040;  { .NET Framework 4.8 的 Release 值 }

function ReadNetRelease(RootKey: Integer; const SubKey: String; var Value: Cardinal): Boolean;
begin
  Result := RegQueryDWordValue(RootKey, SubKey, 'Release', Value);
end;

function HasDotNet48: Boolean;
var
  Rel: Cardinal;
begin
  Result := False;
  if ReadNetRelease(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', Rel) and (Rel >= DotNet48Release) then
    Result := True
  else if IsWin64 and ReadNetRelease(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', Rel) and (Rel >= DotNet48Release) then
    Result := True
  else if ReadNetRelease(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', Rel) and (Rel >= DotNet48Release) then
    Result := True;
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  if not HasDotNet48 then
  begin
    if MsgBox('未检测到 .NET Framework 4.8。' + #13#10 +
              'MbnSms Next 需要它才能运行（Windows 10 2004 及更新版本通常已自带）。' + #13#10#13#10 +
              '仍要继续安装吗？安装后可从 https://dotnet.microsoft.com/download/dotnet-framework 补装。',
              mbConfirmation, MB_YESNO or MB_DEFBUTTON1) = IDNO then
      Result := False;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
  Answer: Integer;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}\MbnSmsNext');
    if DirExists(DataDir) and (not UninstallSilent) then
    begin
      Answer := MsgBox('是否同时删除本地数据（短信记录、联系人、设置）？' + #13#10 + DataDir,
        mbConfirmation, MB_YESNO or MB_DEFBUTTON2);
      if Answer = IDYES then
        DelTree(DataDir, True, True, True);
    end;
  end;
end;
