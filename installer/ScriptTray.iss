; Inno Setup 6 script. Build ScriptTray.exe first (.\build.ps1), then: ISCC installer\ScriptTray.iss
; The version is read from ScriptTray.exe, which gets it from AppInfo.Version.

#define AppName "Script Tray"
#define AppExe "ScriptTray.exe"
; ISCC /DSourceExe=<path> packages an exe built elsewhere (build.ps1 -Output).
#ifndef SourceExe
  #define SourceExe AddBackslash(SourcePath) + "..\" + AppExe
#endif
#define AppVersion GetStringFileInfo(SourceExe, "ProductVersion")

[Setup]
; Never change AppId: it is how upgrades and uninstall find an existing installation.
AppId={{48171063-9917-456E-BE30-5E4437D02C87}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Thanaphat Panmas
VersionInfoVersion={#AppVersion}
; Installs for all users into C:\Program Files\<AppName> by default, so it asks for administrator rights.
; The folder can be changed on the first install (DisableDirPage=auto); upgrades keep the folder that was chosen.
PrivilegesRequired=admin
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
; Script Tray holds this mutex while running, so Setup asks the user to quit it before replacing or removing files.
AppMutex={#AppName}.SingleInstance
CloseApplications=yes
MinVersion=10.0.15063
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\assets\ScriptTray.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\dist
OutputBaseFilename=ScriptTray-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
; Inno Setup ships no official Thai translation, so the wizard is English only.
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "{cm:AutoStartProgram,{#AppName}}"; GroupDescription: "{cm:AutoStartProgramGroupDescription}"

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Same value the app's own "Start when Windows starts" setting writes, so either side can turn it off.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"" --startup"; Tasks: startup; Flags: uninsdeletevalue

[Run]
; Started as the signed-in user, not as the administrator Setup runs as, so its tray icons and settings are the user's.
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
// The app may have written the Run value itself even if the "startup" task was not chosen.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
end;
