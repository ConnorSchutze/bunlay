; The Bunlay installer.
; Build: ISCC /DAppVersion=x.y.z installer\bunlay.iss
; The published output must exist in src\Bunlay.App\bin\publish first.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#define AppName "Bunlay"
#define AppExe "Bunlay.App.exe"

[Setup]
; The AppId must never change; it ties updates to the installed copy.
AppId={{F3A6D1C8-4B92-4E7A-9D05-6C1E8B2A7F54}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Connor Schutze
AppPublisherURL=https://github.com/ConnorSchutze/bunlay
; A per-user install; no administrator rights.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
; A running Bunlay closes before the files change.
CloseApplications=yes
OutputDir=output
OutputBaseFilename=BunlaySetup-{#AppVersion}
SetupIconFile=..\src\Bunlay.App\Assets\bunlay.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Files]
Source: "..\src\Bunlay.App\bin\publish\*"; DestDir: "{app}"; \
  Flags: recursesubdirs ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Run]
; A silent update also starts the application again.
Filename: "{app}\{#AppExe}"; Description: "Start {#AppName}"; \
  Flags: nowait postinstall

[Code]
const
  RuntimeUrl = 'https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe';
  RuntimeFile = 'windowsdesktop-runtime.exe';

var
  DownloadPage: TDownloadWizardPage;
  NeedsRuntime: Boolean;

{ Looks for a .NET 10 Desktop Runtime folder. }
function DesktopRuntimeInstalled: Boolean;
var
  FindRec: TFindRec;
begin
  Result := FindFirst(ExpandConstant(
    '{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), FindRec);
  if Result then
    FindClose(FindRec);
end;

procedure InitializeWizard;
begin
  NeedsRuntime := not DesktopRuntimeInstalled;
  if NeedsRuntime then
    DownloadPage := CreateDownloadPage(
      SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc), nil);
end;

{ Downloads the runtime installer. A silent install also passes here. }
function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if NeedsRuntime and (CurPageID = wpReady) then
  begin
    DownloadPage.Clear;
    { The address follows the newest 10.0 patch, so there is no fixed hash. }
    DownloadPage.Add(RuntimeUrl, RuntimeFile, '');
    DownloadPage.Show;
    try
      try
        DownloadPage.Download;
      except
        if not DownloadPage.AbortedByUser then
          SuppressibleMsgBox(AddPeriod(GetExceptionMessage),
            mbCriticalError, MB_OK, IDOK);
        Result := False;
      end;
    finally
      DownloadPage.Hide;
    end;
  end;
end;

{ Installs the runtime before the files copy. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep = ssInstall) and NeedsRuntime then
    Exec(ExpandConstant('{tmp}\' + RuntimeFile),
      '/install /quiet /norestart', '', SW_SHOW,
      ewWaitUntilTerminated, ResultCode);
end;
