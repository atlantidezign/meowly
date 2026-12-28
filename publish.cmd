@echo off
setlocal
rem Meowly - pubblicazione in un unico Meowly.exe dentro publish\
rem   publish.cmd              exe autonomo (circa 70-100 MB, non richiede .NET)
rem   publish.cmd small        exe leggero (pochi MB, richiede .NET 8 Desktop Runtime)
rem   publish.cmd sign         come sopra, poi firma publish\Meowly.exe (signtool, SHA256)
rem   publish.cmd small sign   le opzioni si possono combinare (in qualsiasi ordine)
rem
rem   Build NORMALE (utenti): niente strumenti per le skin, niente contenuti privati (-p:EditorBuild=false -p:PrivateBuild=false, vedi csproj).
rem   La build normale e' anche PUBBLICA: contiene solo le skin delle categorie in tools\public_categories.txt (Base, Animals, Special);
rem   le altre restano nel git ma non nel pacchetto (tools\make_public_props.ps1 -> tools\public.local.props, -p:PublicBuild=true).
rem   Con MEOWLY_INCLUDE_EDITOR definita (publish-editor.cmd): anche editor skin, skin browser e Pet.
rem   Con MEOWLY_INCLUDE_PRIVATE definita: anche i contenuti privati (solo build locale).
rem
rem FIRMA (opzione "sign")
rem   Serve signtool (Windows SDK) nel PATH, oppure in "Windows Kits\10\bin\<versione>\x64".
rem   Certificato: impronta (thumbprint) letta da
rem     1. variabile d'ambiente MEOWLY_SIGN_THUMBPRINT, oppure
rem     2. file tools\sign.local.txt (prima riga; ignorato da git).
rem   Marca temporale (consigliata con un certificato vero, facoltativa con quello di sviluppo):
rem     variabile MEOWLY_SIGN_TIMESTAMP, ad esempio http://timestamp.digicert.com
rem   Certificato di sviluppo autofirmato: vedi tools\make_dev_cert.ps1.
rem
rem   PER UN CERTIFICATO VERO (futuro), adattare la riga "signtool sign" piu' sotto:
rem     - file .pfx:        /f "percorso\cert.pfx" /p "password"   (al posto di /sha1 ...)
rem     - Trusted Signing (Azure): /dlib "...\Azure.CodeSigning.Dlib.dll" /dmdf "metadata.json"
rem                         (con /tr http://timestamp.acs.microsoft.com /td SHA256 /fd SHA256)
rem     - token USB / HSM:  di solito /sha1 con il certificato nello store, oppure /csp /kc
rem   La password del pfx non va mai scritta qui dentro (usare una variabile d'ambiente).

set "SMALL=0"
set "SIGN=0"
set "EDITOR=false"
set "PRIVATE=false"
set "PUBLIC=true"
if defined MEOWLY_INCLUDE_EDITOR set "EDITOR=true"
if defined MEOWLY_INCLUDE_PRIVATE set "PRIVATE=true"
if "%EDITOR%"=="true" set "PUBLIC=false"
if "%PRIVATE%"=="true" set "PUBLIC=false"

:parse
if "%~1"=="" goto parsed
if /i "%~1"=="small" set "SMALL=1" & goto nextarg
if /i "%~1"=="sign" set "SIGN=1" & goto nextarg
echo Opzione sconosciuta: %~1
echo Uso: publish.cmd [small] [sign]
exit /b 1
:nextarg
shift
goto parse
:parsed

if "%PUBLIC%"=="true" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\make_public_props.ps1"
  if errorlevel 1 (
    echo Impossibile generare l'elenco delle skin pubbliche.
    exit /b 1
  )
)

if "%SMALL%"=="1" goto publish_small

dotnet publish src\Meowly\Meowly.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -p:EditorBuild=%EDITOR% -p:PrivateBuild=%PRIVATE% -p:PublicBuild=%PUBLIC% -o publish
goto published

:publish_small
dotnet publish src\Meowly\Meowly.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -p:DebugSymbols=false -p:EditorBuild=%EDITOR% -p:PrivateBuild=%PRIVATE% -p:PublicBuild=%PUBLIC% -o publish

:published
if errorlevel 1 (
  echo.
  echo Pubblicazione non riuscita.
  exit /b 1
)
if "%SIGN%"=="0" goto done

rem ---- firma ----
set "SIGNTOOL="
where signtool >nul 2>&1
if not errorlevel 1 set "SIGNTOOL=signtool"
if defined SIGNTOOL goto have_signtool
for /f "delims=" %%F in ('dir /b /s "%ProgramFiles(x86)%\Windows Kits\10\bin\signtool.exe" 2^>nul ^| findstr /i "\\x64\\signtool.exe"') do set "SIGNTOOL=%%F"
if defined SIGNTOOL goto have_signtool
echo.
echo ERRORE: signtool non trovato, l'exe NON e' stato firmato.
echo Installa il Windows SDK ^(componente "Strumenti di firma"^) oppure apri
echo "Developer Command Prompt for VS" e rilancia: publish.cmd sign
exit /b 1

:have_signtool
set "THUMB=%MEOWLY_SIGN_THUMBPRINT%"
if not defined THUMB if exist "%~dp0tools\sign.local.txt" set /p THUMB=<"%~dp0tools\sign.local.txt"
if defined THUMB goto have_thumb
echo.
echo ERRORE: impronta del certificato non trovata, l'exe NON e' stato firmato.
echo Imposta la variabile MEOWLY_SIGN_THUMBPRINT oppure scrivi l'impronta nella prima riga di
echo tools\sign.local.txt. Per creare un certificato di sviluppo: tools\make_dev_cert.ps1
exit /b 1

:have_thumb
set "THUMB=%THUMB: =%"
set "TSARGS="
if defined MEOWLY_SIGN_TIMESTAMP set "TSARGS=/tr %MEOWLY_SIGN_TIMESTAMP% /td SHA256"
echo.
echo Firma di publish\Meowly.exe ...
"%SIGNTOOL%" sign /sha1 %THUMB% /fd SHA256 %TSARGS% /d "Meowly" publish\Meowly.exe
if errorlevel 1 (
  echo.
  echo ERRORE: firma non riuscita ^(il certificato e' nello store CurrentUser\My? impronta corretta?^).
  exit /b 1
)
"%SIGNTOOL%" verify /pa publish\Meowly.exe
if errorlevel 1 (
  echo.
  echo ATTENZIONE: exe firmato, ma la verifica non passa. Con un certificato autofirmato e'
  echo normale se non e' stato reso attendibile ^(vedi tools\make_dev_cert.ps1^).
)

:done
echo.
echo Fatto: publish\Meowly.exe
endlocal
