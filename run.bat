@echo off
setlocal
set APP=CurrencyConverter.WinForms\bin\Release\net48\CurrencyConverter.exe
if not exist "%APP%" set APP=CurrencyConverter.WinForms\bin\Debug\net48\CurrencyConverter.exe
if not exist "%APP%" (
  echo Build the project first by running build.bat.
  pause
  exit /b 1
)
start "Currency Converter" "%APP%"
