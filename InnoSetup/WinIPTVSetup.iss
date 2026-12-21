#define MyAppName "WinIPTV"
#define MyAppPublisher "Businessware Architects"
#define MyAppURL "https://github.com/Businessware/WinIPTV_Public"
#define MyAppExeName "WinIPTV.exe"
#define PublishDir "..\WinIPTV_Public\bin\Release\net10.0-windows\publish\win-x64"
#define PublishedExe PublishDir + "\" + MyAppExeName
#define MyAppFileVersion GetVersionNumbersString(PublishedExe)
#define ProductVersion GetFileProductVersion(PublishedExe)
#define SemVer(str Version) Pos("+", Version) > 0 ? Copy(Version, 1, Pos("+", Version) - 1) : Version
#define MyAppVersion SemVer(ProductVersion)

[Setup]
AppId={{8D23470E-33C2-49C5-8B99-9B426862B161}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
VersionInfoVersion={#MyAppFileVersion}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DisableDirPage=yes
UsePreviousAppDir=no
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir=.
OutputBaseFilename=WinIPTVSetup-{#MyAppVersion}
SetupIconFile=..\WinIPTV\WinIPTV.ico
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\favicon.ico"; DestDir: "{app}\wwwroot"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\index.html"; DestDir: "{app}\wwwroot"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\native-player-overlay.html"; DestDir: "{app}\wwwroot"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\_content\*"; DestDir: "{app}\wwwroot\_content"; Excludes: "*.br,*.gz"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PublishDir}\wwwroot\_framework\*"; DestDir: "{app}\wwwroot\_framework"; Excludes: "*.br,*.gz"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PublishDir}\wwwroot\css\app.css"; DestDir: "{app}\wwwroot\css"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\css\native-player-overlay.css"; DestDir: "{app}\wwwroot\css"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\js\native-player-slot.js"; DestDir: "{app}\wwwroot\js"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\js\scrollHelper.js"; DestDir: "{app}\wwwroot\js"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\js\sizeHelper.js"; DestDir: "{app}\wwwroot\js"; Flags: ignoreversion
Source: "{#PublishDir}\wwwroot\svg\*"; DestDir: "{app}\wwwroot\svg"; Excludes: "*.br,*.gz"; Flags: ignoreversion recursesubdirs
Source: "{#PublishDir}\libvlc\win-x64\*"; DestDir: "{app}\libvlc\win-x64"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PublishDir}\e_sqlite3.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\WinIPTV.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\WinIPTV.staticwebassets.endpoints.json"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{commonprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  WebView2ClientKeyMachine = 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2ClientKeyUser = 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2BootstrapperUrl = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703';
  WebView2BootstrapperFileName = 'MicrosoftEdgeWebview2Setup.exe';

var
  DownloadPage: TDownloadWizardPage;

function HasRuntimeVersion(const Version: String): Boolean;
begin
  Result := (Version <> '') and (Version <> '0.0.0.0');
end;

function IsWebView2RuntimeInstalled: Boolean;
var
  Version: String;
begin
  Result :=
    (RegQueryStringValue(HKLM64, WebView2ClientKeyMachine, 'pv', Version) and
      HasRuntimeVersion(Version)) or
    (RegQueryStringValue(HKCU, WebView2ClientKeyUser, 'pv', Version) and
      HasRuntimeVersion(Version));

  if Result then
    Log('Microsoft Edge WebView2 Runtime detected: ' + Version)
  else
    Log('Microsoft Edge WebView2 Runtime was not detected.');
end;

function OnDownloadProgress(const Url, FileName: String;
  const Progress, ProgressMax: Int64): Boolean;
begin
  if Progress = ProgressMax then
    Log('Downloaded Microsoft Edge WebView2 Evergreen Bootstrapper.');
  Result := True;
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(
    'Installing required web component',
    'WinIPTV requires the Microsoft Edge WebView2 Runtime.',
    @OnDownloadProgress);
  DownloadPage.ShowBaseNameInsteadOfUrl := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  BootstrapperPath: String;
  ResultCode: Integer;
begin
  Result := '';

  if IsWebView2RuntimeInstalled then
    Exit;

  DownloadPage.Clear;
  DownloadPage.Add(WebView2BootstrapperUrl, WebView2BootstrapperFileName, '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      Result := 'Microsoft Edge WebView2 Runtime is required, but its installer ' +
        'could not be downloaded. Check your internet connection and run setup again.' + #13#10#13#10 +
        GetExceptionMessage;
      Exit;
    end;
  finally
    DownloadPage.Hide;
  end;

  BootstrapperPath := ExpandConstant('{tmp}\' + WebView2BootstrapperFileName);
  Log('Installing Microsoft Edge WebView2 Runtime from: ' + BootstrapperPath);

  if not Exec(BootstrapperPath, '/silent /install', '', SW_HIDE,
    ewWaitUntilTerminated, ResultCode) then
  begin
    Result := 'Microsoft Edge WebView2 Runtime is required, but its installer could not be started.';
    Exit;
  end;

  Log(Format('Microsoft Edge WebView2 Bootstrapper exit code: %d', [ResultCode]));

  if not IsWebView2RuntimeInstalled then
    Result := 'Microsoft Edge WebView2 Runtime is required, but installation did not complete. ' +
      'Install the Evergreen WebView2 Runtime and run WinIPTV setup again.';
end;
