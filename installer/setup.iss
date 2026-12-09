#define InstallerBaseName "StudioBench-Setup-v" + AppVersion
#define InstallerName InstallerBaseName + ".exe"

[Setup]
AppId=StudioBench
AppName=StudioBench
AppVersion={#AppVersion}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\StudioBench
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\StudioBench.exe
CloseApplications=yes
OutputBaseFilename={#InstallerBaseName}

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,.gitkeep"; Flags: ignoreversion recursesubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "licenses\*.txt"; DestDir: "{app}\Assets\Fonts"; Flags: ignoreversion
Source: "{tmp}\release-manifest.json"; DestDir: "{app}"; ExternalSize: 0; Flags: external ignoreversion

[Icons]
Name: "{autoprograms}\StudioBench"; Filename: "{app}\StudioBench.exe"

[Run]
Filename: "{app}\StudioBench.exe"; Description: "Launch StudioBench"; Flags: nowait postinstall skipifsilent

[Code]
type
  TSystemTime = record
    Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds: Word;
  end;

procedure GetSystemTime(var Time: TSystemTime);
  external 'GetSystemTime@kernel32.dll stdcall';

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ChecksumFile: AnsiString;
  ChecksumLine, Digest, InstalledAt, Manifest: String;
  Time: TSystemTime;
  Index: Integer;
begin
  Result := 'Keep the matching {#InstallerName}.sha256 file next to the installer.';
  if not LoadStringFromFile(ExpandConstant('{src}\{#InstallerName}.sha256'), ChecksumFile) then
    Exit;

  ChecksumLine := Trim(String(ChecksumFile));
  Digest := Copy(ChecksumLine, 1, 64);
  if (Length(Digest) <> 64) or (Copy(ChecksumLine, 65, MaxInt) <> '  {#InstallerName}') then
    Exit;
  for Index := 1 to Length(Digest) do
    if Pos(Digest[Index], '0123456789abcdefABCDEF') = 0 then
      Exit;

  GetSystemTime(Time);
  InstalledAt := Format('%.4d-%.2d-%.2dT%.2d:%.2d:%.2dZ', [Time.Year, Time.Month, Time.Day, Time.Hour, Time.Minute, Time.Second]);
  Manifest := Format('{"appVersion":"{#AppVersion}","installerFileName":"{#InstallerName}",' +
    '"sha256Checksum":"%s","releaseTag":"v{#AppVersion}","installedAt":"%s"}', [Digest, InstalledAt]);

  Result := 'Unable to write the StudioBench release manifest.';
  if SaveStringToFile(ExpandConstant('{tmp}\release-manifest.json'), AnsiString(Manifest), False) then
    Result := '';
end;
