; ============================================================
; Remote Agent Approval Bridge — Inno Setup Installer Script
; ============================================================

#define MyAppName "Remote Agent Approval Bridge"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Bridge Development Team"
#define MyAppURL "https://github.com/bridge-approval"
#define MyAppExeName "Bridge.Api.exe"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
DefaultDirName=C:\BridgeApi
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=E:\RemoteAgentApprovalBridge\installer
OutputBaseFilename=BridgeApiSetup-{#MyAppVersion}
SetupIconFile=E:\RemoteAgentApprovalBridge\deploy\installer\bridge.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=E:\RemoteAgentApprovalBridge\deploy\installer\LICENSE.txt
InfoBeforeFile=E:\RemoteAgentApprovalBridge\deploy\installer\BEFORE_INSTALL.txt
InfoAfterFile=E:\RemoteAgentApprovalBridge\deploy\installer\AFTER_INSTALL.txt
UninstallDisplayIcon={app}\Bridge.Api.exe
WizardImageFile=E:\RemoteAgentApprovalBridge\deploy\installer\wizard-large.bmp
WizardSmallImageFile=E:\RemoteAgentApprovalBridge\deploy\installer\wizard-small.bmp

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Types]
Name: "full"; Description: "Full installation (API + MCP Server + Mobile APK)"
Name: "server"; Description: "Server only (API + MCP Server)"
Name: "custom"; Description: "Custom installation"; Flags: iscustom

[Components]
Name: "api"; Description: "Bridge API Server (required)"; Types: full server custom; Flags: fixed
Name: "mcp"; Description: "MCP Server for Copilot CLI"; Types: full server custom
Name: "mobile"; Description: "Android Mobile App (APK)"; Types: full custom
Name: "docs"; Description: "Documentation and README"; Types: full server custom

[Files]
; API Server
Source: "E:\RemoteAgentApprovalBridge\deploy\api\*"; DestDir: "{app}"; Components: api; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "E:\RemoteAgentApprovalBridge\deploy\appsettings.Production.json"; DestDir: "{app}"; DestName: "appsettings.Production.json"; Components: api; Flags: ignoreversion
Source: "E:\RemoteAgentApprovalBridge\deploy\migrate.sql"; DestDir: "{app}"; Components: api; Flags: ignoreversion

; MCP Server
Source: "E:\RemoteAgentApprovalBridge\deploy\mcp-server\*"; DestDir: "{app}\mcp-server"; Components: mcp; Flags: ignoreversion recursesubdirs createallsubdirs

; Mobile APK
Source: "E:\RemoteAgentApprovalBridge\deploy\Bridge.Mobile.apk"; DestDir: "{app}\mobile"; Components: mobile; Flags: ignoreversion

; Docs
Source: "E:\RemoteAgentApprovalBridge\deploy\README.md"; DestDir: "{app}"; Components: docs; Flags: ignoreversion

; Post-install helper script
Source: "E:\RemoteAgentApprovalBridge\deploy\installer\post-install.ps1"; DestDir: "{tmp}"; Flags: ignoreversion

[Dirs]
Name: "{app}\logs"; Permissions: everyone-full

[Icons]
Name: "{group}\Start Bridge API"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Comment: "Start the Bridge API server"
Name: "{group}\Swagger UI"; Filename: "https://localhost:5001/swagger"; Comment: "Open API documentation"
Name: "{group}\Open Install Folder"; Filename: "{app}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

[Run]
Filename: "powershell.exe"; Parameters: "-ExecutionPolicy Bypass -File ""{tmp}\post-install.ps1"" -InstallDir ""{app}"" -SqlServer ""{code:GetSqlServer}"" -SqlDatabase ""{code:GetSqlDatabase}"" -Port ""{code:GetPort}"" -InstallService ""{code:GetInstallService}"" -SetupDb ""{code:GetSetupDb}"""; Flags: runhidden waituntilterminated; StatusMsg: "Configuring Bridge API (generating keys, setting up database, installing service)..."
Filename: "https://localhost:{code:GetPort}/swagger"; Description: "Open Swagger UI in browser"; Flags: postinstall shellexec nowait unchecked skipifsilent
Filename: "{app}"; Description: "Open installation folder"; Flags: postinstall shellexec nowait unchecked skipifsilent

[UninstallRun]
Filename: "sc.exe"; Parameters: "stop BridgeApi"; Flags: runhidden
Filename: "sc.exe"; Parameters: "delete BridgeApi"; Flags: runhidden
Filename: "netsh"; Parameters: "advfirewall firewall delete rule name=""BridgeApi"""; Flags: runhidden

[Code]
var
  ConfigPage: TInputQueryWizardPage;
  OptionsPage: TInputOptionWizardPage;

function GetSqlServer(Param: String): String;
begin
  Result := ConfigPage.Values[0];
end;

function GetSqlDatabase(Param: String): String;
begin
  Result := ConfigPage.Values[1];
end;

function GetPort(Param: String): String;
begin
  Result := ConfigPage.Values[2];
end;

function GetInstallService(Param: String): String;
begin
  if OptionsPage.Values[0] then
    Result := '1'
  else
    Result := '0';
end;

function GetSetupDb(Param: String): String;
begin
  if OptionsPage.Values[1] then
    Result := '1'
  else
    Result := '0';
end;

procedure InitializeWizard;
begin
  ConfigPage := CreateInputQueryPage(wpSelectComponents,
    'Server Configuration',
    'Configure the Bridge API server settings.',
    'Enter the SQL Server instance, database name, and HTTPS port for the API server.');

  ConfigPage.Add('SQL Server instance:', False);
  ConfigPage.Add('Database name:', False);
  ConfigPage.Add('HTTPS Port:', False);

  ConfigPage.Values[0] := 'localhost';
  ConfigPage.Values[1] := 'BridgeDb';
  ConfigPage.Values[2] := '5001';

  OptionsPage := CreateInputOptionPage(ConfigPage.ID,
    'Installation Options',
    'Choose what the installer should configure automatically.',
    'Select the options below. You can configure these manually later if you uncheck them.', False, False);

  OptionsPage.Add('Install as Windows Service (auto-start on boot)');
  OptionsPage.Add('Create database and apply schema migrations');
  OptionsPage.Add('Add firewall rule for the API port');

  OptionsPage.Values[0] := True;
  OptionsPage.Values[1] := True;
  OptionsPage.Values[2] := True;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Port: Integer;
begin
  Result := True;

  if CurPageID = ConfigPage.ID then
  begin
    Port := StrToIntDef(ConfigPage.Values[2], 0);
    if (Port < 1) or (Port > 65535) then
    begin
      MsgBox('Please enter a valid port number (1-65535).', mbError, MB_OK);
      Result := False;
      Exit;
    end;

    if ConfigPage.Values[0] = '' then
    begin
      MsgBox('SQL Server instance name cannot be empty.', mbError, MB_OK);
      Result := False;
      Exit;
    end;

    if ConfigPage.Values[1] = '' then
    begin
      MsgBox('Database name cannot be empty.', mbError, MB_OK);
      Result := False;
      Exit;
    end;
  end;
end;
