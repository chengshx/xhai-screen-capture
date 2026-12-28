@echo off
setlocal
rem Launch the Release build. If the .NET SDK/runtime was installed per-user via dotnet-install.ps1,
rem point DOTNET_ROOT at %USERPROFILE%\.dotnet so the apphost can find the .NET 10 Desktop runtime.
if not defined DOTNET_ROOT if exist "%USERPROFILE%\.dotnet\dotnet.exe" set "DOTNET_ROOT=%USERPROFILE%\.dotnet"

set "EXE=%~dp0src\XhaiScreenCapture.App\bin\Release\net10.0-windows10.0.19041.0\XhaiScreenCapture.exe"
if not exist "%EXE%" (
  echo Release build not found. Run: dotnet build XhaiScreenCapture.sln -c Release
  exit /b 1
)

start "" "%EXE%" %*
endlocal
