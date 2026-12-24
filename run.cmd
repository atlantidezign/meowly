@echo off
rem Meowly - avvio
rem   run.cmd             compila (se serve) e avvia in Debug con dotnet run
rem   run.cmd release     compila (se serve) e avvia in Release
rem   run.cmd exe         avvia l'ultimo Meowly.exe Release gia' compilato, senza ricompilare
rem   run.cmd exe debug   come sopra, ma quello Debug
set CFG=Debug
if /i "%1"=="release" set CFG=Release
if /i "%1"=="exe" (
  if /i "%2"=="debug" (set CFG=Debug) else (set CFG=Release)
  if not exist "src\Meowly\bin\%CFG%\net8.0-windows\Meowly.exe" (
    echo Meowly.exe %CFG% non trovato: esegui prima build.cmd
    exit /b 1
  )
  start "" "src\Meowly\bin\%CFG%\net8.0-windows\Meowly.exe"
  exit /b 0
)
dotnet run --project src\Meowly\Meowly.csproj -c %CFG%
