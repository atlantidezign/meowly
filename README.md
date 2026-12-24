<p align="center"><img src="src/Meowly/Assets/naming.png" alt="Meowly" width="480"></p>

# <img src="src/Meowly/Assets/icon.png" alt="Meowly logo" width="70" align="middle"> Meowly (version 1.0.0)

A fluffy launcher for Windows 10/11 (WPF, .NET 8): one or more draggable heads on your desktop; from each one a bar with your files or your folders slides out, to the right (or to the left, near the screen edge). Every launcher has a type (Files or Folders) and a graphic skin. Light/dark/system theme, English and Italian.

**User manual:** it is built into the app (Settings → **?** tab → *Read the user manual*), in English and Italian. The sources are [docs/en/USER_GUIDE.md](docs/en/USER_GUIDE.md) (English) and [docs/GUIDA_UTENTE.md](docs/GUIDA_UTENTE.md) (Italian).

The developer documentation is in [`docs/`](docs/README.md) (with an index, currently in Italian only):

- **Creating skins** (folders in `assets/skin/<name>/`): [docs/SKINS.md](docs/SKINS.md)
- **Architecture and code:** [docs/ARCHITETTURA.md](docs/ARCHITETTURA.md)
- **Change history:** [docs/CHANGELOG.md](docs/CHANGELOG.md)
- **State, decisions and to-do:** [docs/STATO.md](docs/STATO.md) · [docs/TODO.md](docs/TODO.md)

## Build

Requirements: Windows 10/11, .NET 8 SDK (or Visual Studio 2022).

```
build.cmd             builds in Release (build.cmd debug for Debug, build.cmd clean to rebuild from scratch)
run.cmd               builds and starts in Debug (run.cmd release for Release)
run.cmd exe           starts the last built exe, without rebuilding
```

They are shortcuts for `dotnet build` / `dotnet run` on `src/Meowly/Meowly.csproj`; direct commands work too (`dotnet build Meowly.sln -c Release`).

Release: `publish.cmd` (single exe in `publish\`; `publish.cmd small` for the lightweight version that needs the .NET 8 Desktop Runtime).

### Signing the exe (optional)

`publish.cmd sign` (also `publish.cmd small sign`) publishes and then signs `publish\Meowly.exe` with `signtool` (SHA256). It needs `signtool` (Windows SDK) and a code-signing certificate, identified by its thumbprint in the `MEOWLY_SIGN_THUMBPRINT` environment variable or in the first line of `tools\sign.local.txt` (ignored by git). Optional timestamp server: `MEOWLY_SIGN_TIMESTAMP` (e.g. `http://timestamp.digicert.com`).

For development, `tools\make_dev_cert.ps1` creates a self-signed certificate (`CN=Meowly Dev`) and prints the thumbprint (`-Save` writes `tools\sign.local.txt`; `-Trust`, from an administrator PowerShell, makes it trusted on this PC). A self-signed signature is only valid on PCs that trust the certificate; for distribution a real certificate is needed (instructions to adapt `publish.cmd` are in its header comments).

## Importing from the command line

```
dotnet run --project src/Meowly/Meowly.csproj -- --import path/to/meowly_import.json
```

Replaces the configuration with the file's (automatic backup). With `--append` it adds the launchers to the existing ones instead. From the app: right-click the head (or the tray icon) → Settings → Data & backup → Import.

## If something doesn't start
Errors appear in a message and end up in `%APPDATA%\Meowly\crash.log`. If an old instance is still alive: `taskkill /f /im Meowly.exe`.
