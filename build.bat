@echo off
setlocal
where msbuild >nul 2>nul
if %errorlevel%==0 (
  msbuild CurrencyConverter.sln /restore /p:Configuration=Release
) else (
  dotnet build CurrencyConverter.sln --configuration Release
)
if errorlevel 1 exit /b %errorlevel%
echo Build completed. The app is in CurrencyConverter.WinForms\bin\Release\net48\CurrencyConverter.exe
