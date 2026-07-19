#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

#define AppName "Scena"
#define AppExecutable "Scena.exe"
#define LegacyAppExecutable "Scena.Desktop.exe"
#define AgentExecutable "scena-agent.exe"

[Setup]
AppId={{E7F0D22A-CA18-4D0A-AE29-C9F0B615076B}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Scena
DefaultDirName={autopf}\Scena
DefaultGroupName=Scena
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExecutable}
OutputDir=..\artifacts\installer
OutputBaseFilename=Scena-Setup-{#AppVersion}-win-x64
SetupIconFile=..\src\Scena.Desktop\Brand\Scena.ico
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
PrivilegesRequired=admin
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; GroupDescription: "Raccourcis supplémentaires :"; Flags: unchecked

[Files]
Source: "..\artifacts\publish\Scena-win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
Type: files; Name: "{app}\Scena.Desktop.exe"
Type: files; Name: "{app}\Scena.Desktop.dll"
Type: files; Name: "{app}\Scena.Desktop.deps.json"
Type: files; Name: "{app}\Scena.Desktop.runtimeconfig.json"

[Icons]
Name: "{group}\Scena"; Filename: "{app}\{#AppExecutable}"; WorkingDir: "{app}"
Name: "{autodesktop}\Scena"; Filename: "{app}\{#AppExecutable}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExecutable}"; Description: "Lancer Scena"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userstartup}\Scena.lnk"
Type: files; Name: "{userstartup}\Scena.Desktop.lnk"
Type: files; Name: "{commonstartup}\Scena.lnk"
Type: files; Name: "{commonstartup}\Scena.Desktop.lnk"

[Code]
procedure StopProcessTree(const ImageName: String);
var
  ResultCode: Integer;
begin
  { Scena masque sa fenêtre principale au lieu de la fermer. Une terminaison de }
  { l'arbre est donc nécessaire avant de remplacer ou supprimer ses binaires. }
  Exec(
    ExpandConstant('{sys}\taskkill.exe'),
    '/F /T /IM "' + ImageName + '"',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode);
end;

procedure StopScena;
begin
  StopProcessTree('{#AppExecutable}');
  StopProcessTree('{#LegacyAppExecutable}');
  StopProcessTree('{#AgentExecutable}');
end;

procedure RemoveStartupRegistryValue;
begin
  RegDeleteValue(
    HKCU,
    'Software\Microsoft\Windows\CurrentVersion\Run',
    'Scena');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopScena;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    StopScena;
    RemoveStartupRegistryValue;
  end;
end;
