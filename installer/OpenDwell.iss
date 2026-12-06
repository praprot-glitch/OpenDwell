; Open Dwell offline Windows installer. Compile with Build-Installer.ps1.
; This administrator build is unsigned and does not request UIAccess.

#ifndef AppVersion
  #error AppVersion must be supplied by Build-Installer.ps1
#endif
#ifndef AppFileVersion
  #error AppFileVersion must be supplied by Build-Installer.ps1
#endif
#ifndef PayloadDir
  #error PayloadDir must be supplied by Build-Installer.ps1
#endif
#ifndef AppIcon
  #error AppIcon must be supplied by Build-Installer.ps1
#endif
#ifndef BuildInfoFile
  #error BuildInfoFile must be supplied by Build-Installer.ps1
#endif

[Setup]
#ifdef InstallerTest
  #ifndef TestTarget
    #error TestTarget must be supplied for the workspace payload fixture
  #endif
AppId=OpenDwell.PayloadFixture
DefaultDirName={#TestTarget}
UsePreviousAppDir=no
PrivilegesRequired=lowest
Uninstallable=no
CreateUninstallRegKey=no
CloseApplications=no
SetupMutex=OpenDwell.PayloadFixture
#else
AppId={{6B368A95-1075-463D-A8CC-975AD2D7630B}
DefaultDirName={autopf}\Open Dwell
UsePreviousAppDir=yes
PrivilegesRequired=admin
Uninstallable=yes
CreateUninstallRegKey=yes
CloseApplications=yes
SetupMutex=OpenDwell.Installer.6B368A95
#endif
AppName=Open Dwell
AppVersion={#AppVersion}
AppVerName=Open Dwell {#AppVersion}
AppPublisher=Aleksander Praprotnik
AppPublisherURL=https://github.com/praprot-glitch/OpenDwell
AppSupportURL=https://github.com/praprot-glitch/OpenDwell/issues
AppUpdatesURL=https://github.com/praprot-glitch/OpenDwell/releases
DefaultGroupName=Open Dwell
DisableProgramGroupPage=yes
AllowNoIcons=yes
SetupArchitecture=x64
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0
OutputBaseFilename=OpenDwell-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableWelcomePage=no
SetupIconFile={#AppIcon}
#ifndef InstallerTest
LicenseFile={#PayloadDir}\EULA.txt
#endif
InfoBeforeFile=InfoBefore.txt
UninstallDisplayName=Open Dwell
UninstallDisplayIcon={app}\OpenDwell.exe
SignedUninstaller=no
CloseApplicationsFilter=OpenDwell.exe,OpenDwell-Startup.exe
RestartApplications=no
VersionInfoVersion={#AppFileVersion}
VersionInfoProductName=Open Dwell
VersionInfoProductVersion={#AppFileVersion}
VersionInfoCompany=Aleksander Praprotnik
VersionInfoDescription=Open Dwell Setup
VersionInfoCopyright=Copyright (c) 2026 Open Dwell contributors

[Messages]
WelcomeLabel2=This will install Open Dwell [name/ver] on your computer.%n%nThis release and its installer are unsigned. Windows or antivirus software may display publisher or reputation warnings.%n%nClose other copies of Open Dwell before starting the installed copy. Your saved preferences and toolbar position will be retained.

#ifndef InstallerTest
[Tasks]
Name: desktopicon; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: checkedonce
Name: autostart; Description: "Start Open Dwell after Windows sign-in"; GroupDescription: "Startup:"; Flags: checkedonce

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "OpenDwell"; ValueData: """{app}\OpenDwell-Startup.exe"""; Tasks: autostart
#endif

[Files]
Source: "{#PayloadDir}\OpenDwell.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\OpenDwell-Startup.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\EULA.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\SECURITY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\CODE_SIGNING.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\INSTALLATION.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\RELEASE_CHECKLIST.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildInfoFile}"; DestDir: "{app}"; DestName: "BUILDINFO.json"; Flags: ignoreversion
Source: "INSTALLER-README.txt"; DestDir: "{app}"; Flags: ignoreversion

#ifndef InstallerTest
[Icons]
Name: "{group}\Open Dwell"; Filename: "{app}\OpenDwell-Startup.exe"; WorkingDir: "{app}"; IconFilename: "{app}\OpenDwell.exe"
Name: "{group}\Installation guide"; Filename: "{app}\INSTALLER-README.txt"; WorkingDir: "{app}"
Name: "{group}\Uninstall Open Dwell"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Open Dwell"; Filename: "{app}\OpenDwell-Startup.exe"; WorkingDir: "{app}"; IconFilename: "{app}\OpenDwell.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\OpenDwell-Startup.exe"; WorkingDir: "{app}"; Description: "Start Open Dwell now"; Flags: postinstall nowait skipifsilent runasoriginaluser
#endif

[Code]
function InitializeSetup: Boolean;
var
  NetRelease: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM64,
    'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', NetRelease)
    and (NetRelease >= 528040);
  if not Result then
    MsgBox('Open Dwell requires Microsoft .NET Framework 4.8. Install it from Microsoft, then run this installer again.',
      mbError, MB_OK);
end;

#ifndef InstallerTest
procedure CurStepChanged(CurStep: TSetupStep);
var
  StartupValue, OwnedStartupCommand: String;
begin
  if (CurStep = ssPostInstall) and not WizardIsTaskSelected('autostart') then begin
    OwnedStartupCommand := '"' + ExpandConstant('{app}\OpenDwell-Startup.exe') + '"';
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'OpenDwell', StartupValue) then
      if CompareText(Trim(StartupValue), OwnedStartupCommand) = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'OpenDwell');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  StartupValue: String;
  OwnedStartupCommand: String;
begin
  if CurUninstallStep = usUninstall then begin
    { Remove only this installation's optional current-user startup command.
      A value pointing to another copy is preserved. No preference files are deleted. }
    OwnedStartupCommand := '"' + ExpandConstant('{app}\OpenDwell-Startup.exe') + '"';
    if RegQueryStringValue(HKCU,
      'Software\Microsoft\Windows\CurrentVersion\Run', 'OpenDwell', StartupValue) then
      if CompareText(Trim(StartupValue), OwnedStartupCommand) = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'OpenDwell');
  end;
end;
#endif

