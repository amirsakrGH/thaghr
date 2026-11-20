@echo off
chcp 65001 >nul
echo ===== Building Thaghr =====
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK not found. Download: https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
rem Self-contained: runs on any Windows 10/11 x64 with NO .NET install
dotnet publish GundiBatout.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
echo.
echo Done: publish\GundiBatout.exe
pause
