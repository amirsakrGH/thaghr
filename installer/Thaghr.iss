; Inno Setup 6 script — ثغر (Thaghr)
; Built by build.ps1. Manual: ISCC.exe /DAppVersion=1.0.0 /DArch=x64 installer\Thaghr.iss

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef Arch
  #define Arch "x64"
#endif

#define AppName      "ثغر"
#define AppExe       "Thaghr.exe"
#define AppId        "Thaghr.App"
#define RunValue     "Thaghr"
#define OldRunValue  "GundiBatout"
#define Publisher    "Amir Sakr"

[Setup]
AppId={{6F3C2B1E-9A47-4D3E-8C51-2B7A0E9D4F11}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#Publisher}
VersionInfoVersion={#AppVersion}
; Per-user install by default (no admin); the user can pick "all users" in the first dialog
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\Thaghr
; Same AppId as the old "الجندى بطوط" build, so this upgrades it in place; but always use the new folder
UsePreviousAppDir=no
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\Assets\app.ico
WizardSmallImageFile=wizard-small-58.bmp,wizard-small-116.bmp
OutputDir=Output
#if Arch == "x64"
OutputBaseFilename=Thaghr_Setup_v{#AppVersion}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#else
OutputBaseFilename=Thaghr_Setup_v{#AppVersion}_x86
#endif
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.17763
; Asks the user to close the running app before install/uninstall
AppMutex=Thaghr_SingleInstance,GundiBatout_SingleInstance
CloseApplications=yes
InfoBeforeFile=About.txt

[Languages]
Name: "arabic";  MessagesFile: "compiler:Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
arabic.StartupTask=تشغيل مع بدء الويندوز (في الخلفية)
english.StartupTask=Run when Windows starts (in the tray)
arabic.KeepData=هل تريد الاحتفاظ بإعداداتك وتقدّمك في القراءة والمفضلة؟%n%nنعم = الاحتفاظ بها (لو أعدت التثبيت لاحقاً)%nلا = حذفها نهائياً
english.KeepData=Keep your settings, reading progress and favorites?%n%nYes = keep them (for a later reinstall)%nNo = delete them permanently

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startup";     Description: "{cm:StartupTask}"; Flags: unchecked

[Files]
Source: "..\publish\{#Arch}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Assets\Fonts\*-OFL.txt";    DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Leftovers from the old "الجندى بطوط" install (user data is NOT here, it is in AppData)
Type: filesandordirs; Name: "{autopf}\AlGendyBatout"
Type: files; Name: "{autoprograms}\الجندى بطوط - ثغر.lnk"
Type: files; Name: "{autodesktop}\الجندى بطوط - ثغر.lnk"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; AppUserModelID: "{#AppId}"
Name: "{autodesktop}\{#AppName}";  Filename: "{app}\{#AppExe}"; AppUserModelID: "{#AppId}"; Tasks: desktopicon

[Registry]
; Same per-user value the app itself writes from its Settings window
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#RunValue}"; \
  ValueData: """{app}\{#AppExe}"" --tray"; Tasks: startup

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    // Always remove the startup entry, even if the app (not the installer) created it
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunValue}');
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#OldRunValue}');
  end;
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{localappdata}\Thaghr');
    if DirExists(DataDir) and not UninstallSilent then
      if MsgBox(CustomMessage('KeepData'), mbConfirmation, MB_YESNO) = IDNO then
      begin
        DelTree(DataDir, True, True, True);
        DelTree(ExpandConstant('{userappdata}\GundiBatout'), True, True, True);
      end;
  end;
end;
