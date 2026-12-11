# One command: clean -> publish (x64 + x86, self-contained single EXE) -> compile installers -> print paths and sizes.
# Usage (from the project folder):  powershell -ExecutionPolicy Bypass -File build.ps1
# Needs: .NET 10 SDK and Inno Setup 6 (winget install JRSoftware.InnoSetup). Only the build machine needs these.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content Thaghr.csproj -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 not found. Install it: winget install JRSoftware.InnoSetup" }

Write-Host "== Tests ==" -ForegroundColor Cyan
# No installer is built from code whose tests fail
dotnet test tests\Thaghr.Tests -c Release --nologo
if ($LASTEXITCODE) { throw "tests failed" }

Write-Host "== Clean ==" -ForegroundColor Cyan
Remove-Item -Recurse -Force publish, bin, obj, installer\Output -ErrorAction SilentlyContinue

foreach ($arch in 'x64', 'x86') {
    Write-Host "== Publish win-$arch ==" -ForegroundColor Cyan
    # No PublishTrimmed: trimming breaks WinForms.
    # No EnableCompressionInSingleFile: it doubles RAM (126 MB vs 57 MB) because the runtime is unpacked into memory;
    # the installer already compresses with LZMA2, so the download size barely changes.
    dotnet publish Thaghr.csproj -c Release -r "win-$arch" --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=none -o "publish\$arch"
    if ($LASTEXITCODE) { throw "publish $arch failed" }

    Write-Host "== Installer $arch ==" -ForegroundColor Cyan
    & $iscc /Q "/DAppVersion=$version" "/DArch=$arch" installer\Thaghr.iss
    if ($LASTEXITCODE) { throw "Inno Setup ($arch) failed" }
}

Write-Host "`n== Done ==" -ForegroundColor Green
Get-ChildItem publish\*\Thaghr.exe, installer\Output\*.exe | ForEach-Object {
    '{0,-70} {1,7:N1} MB' -f $_.FullName.Replace("$PSScriptRoot\", ''), ($_.Length / 1MB)
}
# SHA-256 of each installer, so a downloaded copy can be checked against the published one
Get-ChildItem installer\Output\*.exe | Get-FileHash -Algorithm SHA256 | ForEach-Object {
    "{0}  {1}" -f $_.Hash.ToLower(), (Split-Path $_.Path -Leaf)
} | Set-Content installer\Output\SHA256SUMS.txt -Encoding ascii -PassThru
