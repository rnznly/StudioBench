param(
    [string]$InnoCompiler = 'ISCC.exe'
)

$ErrorActionPreference = 'Stop'
$version = '1.0.0'
$installerName = "StudioBench-Setup-v$version.exe"
$repo = Split-Path $PSScriptRoot -Parent
$output = Join-Path $PSScriptRoot ("out/" + [guid]::NewGuid())
$compiler = (Get-Command $InnoCompiler -CommandType Application).Source
$temp = (Resolve-Path ([IO.Path]::GetTempPath())).ProviderPath
$publish = Join-Path $temp ("StudioBench-publish-" + [guid]::NewGuid())

try {
    dotnet publish (Join-Path $repo 'src/StudioBench/StudioBench.csproj') -c Release -r win-x64 --self-contained true "-p:Version=$version" -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'StudioBench publish failed.' }

    foreach ($file in @('StudioBench.exe', 'coreclr.dll', 'Data/schema.sql')) {
        if (!(Test-Path (Join-Path $publish $file) -PathType Leaf)) {
            throw "Published payload is missing $file."
        }
    }
    if (@(Get-ChildItem (Join-Path $publish 'Assets/Fonts') -File -Filter '*.ttf').Count -ne 7) {
        throw 'Published payload must contain all seven bundled fonts.'
    }

    & $compiler /Qp "/DAppVersion=$version" "/DPublishDir=$publish" "/O$output" (Join-Path $PSScriptRoot 'setup.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }

    $installer = Join-Path $output $installerName
    $hash = (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$installer.sha256" -Value "$hash  $installerName" -Encoding Ascii
    Write-Output $installer
}
finally {
    if (Test-Path -LiteralPath $publish) {
        $resolved = (Resolve-Path -LiteralPath $publish).ProviderPath
        if ($resolved -eq $publish -and (Split-Path $resolved -Parent).TrimEnd('\') -eq $temp.TrimEnd('\')) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
