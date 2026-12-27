@echo off
rem Meowly - compilazione (senza pubblicare). Build di sviluppo: tutto acceso (EDITOR_BUILD + PRIVATE_BUILD).
rem   build.cmd           compila in Release  -> src\Meowly\bin\Release\net8.0-windows\Meowly.exe
rem   build.cmd debug     compila in Debug    -> src\Meowly\bin\Debug\net8.0-windows\Meowly.exe
rem   build.cmd clean     pulisce Release e Debug e ricompila da zero in Release
set CFG=Release
if /i "%1"=="debug" set CFG=Debug
if /i "%1"=="clean" (
  dotnet clean src\Meowly\Meowly.csproj -c Release -v q
  dotnet clean src\Meowly\Meowly.csproj -c Debug -v q
)
dotnet build src\Meowly\Meowly.csproj -c %CFG% --nologo
if errorlevel 1 (
  echo.
  echo Compilazione fallita.
  exit /b 1
)
echo.
echo Compilazione %CFG% riuscita: src\Meowly\bin\%CFG%\net8.0-windows\Meowly.exe
