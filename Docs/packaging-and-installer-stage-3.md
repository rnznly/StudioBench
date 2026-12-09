# Stage 3–4 packaging and installation

Build on Windows with the .NET 8 SDK and Inno Setup 6. Run from the repository root at the candidate commit.

## Stage 3 RC package

Use the same Inno Setup definition as GA, with RC assembly metadata and a separate output folder. Set `$iscc` to the compiler path on the build machine.

```powershell
$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
$rc = Join-Path $env:TEMP ("StudioBench-rc-" + [guid]::NewGuid())
$publish = Join-Path $rc 'publish'
$out = Join-Path $rc 'installer'
dotnet publish .\src\StudioBench\StudioBench.csproj -c Release -r win-x64 --self-contained true -p:Version=1.0.0-rc -o $publish
if ($LASTEXITCODE -ne 0) { throw 'RC publish failed.' }
& $iscc /Qp '/DAppVersion=1.0.0-rc' "/DPublishDir=$publish" "/O$out" .\installer\setup.iss
if ($LASTEXITCODE -ne 0) { throw 'RC installer build failed.' }
$name = 'StudioBench-Setup-v1.0.0-rc.exe'
$exe = Join-Path $out $name
$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath "$exe.sha256" -Value "$hash  $name" -Encoding Ascii
```

## Stage 4 GA package

```powershell
& .\installer\build.ps1 -InnoCompiler "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
```

The GA script prints the path to `StudioBench-Setup-v1.0.0.exe` in a unique `installer/out/` directory and writes the matching `.exe.sha256` file beside it. Both installers package the self-contained `win-x64` runtime, `Data/schema.sql`, and the seven bundled `Assets/Fonts/*.ttf` files.

## Verify the exact pair you will publish

1. Copy the EXE and its matching sidecar to a clean Windows x64 VM without a separately installed desktop runtime. Compare `Get-FileHash -Algorithm SHA256` for the EXE with the sidecar digest before running Setup. Setup requires the sidecar's digest and exact filename in the same directory.
2. Use the candidate EXE and sidecar in place of the GA filenames in the [installation steps](05-User-Manual/user-manual.md#install-and-open). In **settings → local database**, run **run first-launch check** and confirm the database is ready. On a fresh workspace, expect eight application tables and schema version 1.
3. Check the installed payload and `release-manifest.json` in `%LocalAppData%\Programs\StudioBench` by default. Verify `appVersion`, `releaseTag`, `installerFileName`, `sha256Checksum`, and the UTC `installedAt` timestamp. The checksum in the manifest comes from the sidecar. Inspect the RC JSON directly because the Settings manifest display accepts numeric GA versions and shows **RELEASE MANIFEST INVALID** for the RC suffix.
4. Save a test client and change the studio name. With StudioBench still running and changes saved, run the same installer. Confirm Setup closes the app. Reopen from the Start menu and check that the client and studio name remain in `%LocalAppData%\StudioBench\studio.db`.
5. Record commit, Windows version, artifact SHA-256, and clean-install and reinstall results for Gate B. Keep the tested EXE and sidecar together for [release](release-and-deployment-stage-3.md).
