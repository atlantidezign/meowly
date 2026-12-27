# Architettura di Meowly (1.0.0)

WPF su .NET 8 (`net8.0-windows`), con `UseWindowsForms` solo per `NotifyIcon`, `ColorDialog` e `Screen`. L'interfaccia è costruita in codice C#; solo `App.xaml` è XAML. Namespace unico: `Meowly`.

## Concetti

- **Meowly**: l'app. Contiene uno o più **Launcher**.
- **Launcher** = un'icona trascinabile (la testa) + la sua barra. Ognuno ha il suo nome, la sua posizione salvata, il suo **tipo** (`files` o `folders`; fissato in `AppController.AddLauncher` alla creazione e **mai modificabile** dopo: nessun codice di Impostazioni, import o backup lo cambia, `ConfigService` lo valida soltanto), i suoi elementi (senza gruppi) e la sua **skin**.
- **Skin**: l'aspetto grafico (testa + corpo della barra). L'utente sceglie solo quale skin usare, non personalizza colori o forme.

## Struttura

```
Meowly.sln
src/Meowly/
  App.xaml(.cs)            avvio, istanza unica (Mutex)
  AppController.cs         coordina launcher, impostazioni, lingua, tray
  LauncherHost.cs          un Launcher in esecuzione: modello + AnchorWindow + BarWindow
  Models/                  AppConfig (+ GeneralConfig, LauncherModel), Ids, LauncherItemModel
  Services/                ConfigService, SkinService, Loc (lingue), StartupService, TrayService,
                           LaunchService, ShortcutService, IconExtractorService, BackupService,
                           ManualService + MarkdownRenderer (manuale incorporato, Markdown → FlowDocument)
  Helpers/                 ColorHelper, Imaging, Native (P/Invoke: Z-order, Alt+Tab, monitor)
  Views/                   AnchorWindow, BarWindow, SettingsWindow (schede Launcher, Skin, Applicazione, Dati, «?»), AboutPanel, ManualWindow,
                           SkinEditorWindow, dialoghi, Ui
  (assets/skin/<nome>/ nella radice) skin.json + head.png + body.png + pulsanti, incorporati come Assets/Skins/<nome>/
docs/                      questa documentazione, SKINS.md; docs/USER_GUIDE.md, CHANGELOG.md = inglese; docs/it/ = originali italiani (GUIDA_UTENTE, CHANGELOG, SKINS)
build.cmd, run.cmd         compilazione e avvio (vedi README)
publish.cmd [small] [sign] exe unico in publish\; con `sign` lo firma (signtool)
tools/                     make_dev_cert.ps1 (certificato di sviluppo), make_ico.py; sign.local.txt (impronta, ignorato da git)
```

## Finestre

- **AnchorWindow** (la testa): frameless, trasparente, `Topmost`, fuori da Alt+Tab. Il glow è già nell'immagine: nessun margine né ombra aggiunti. Click e drag distinti con soglia 4 px; la posizione è in **pixel fisici** (nessuna ambiguità tra monitor con DPI diversi) e viene limitata all'area di lavoro del monitor corrente **durante** il trascinamento, al caricamento e quando cambiano schermi o risoluzione: l'icona non esce mai dal desktop. Si salva nel *proprio* launcher (`launchers[].position`). All'avvio e dopo un import le icone vengono anche disposte in modo che non si coprano mai tra loro (`ArrangeLaunchers`).
- **BarWindow**: finestra trasparente **non attivabile** (`WS_EX_NOACTIVATE`), così un clic sulle icone non la porta mai davanti alla testa. Il corpo si compone al volo dalla skin: parte iniziale + parte centrale ripetuta **a specchio** (`TileMode.FlipX`, nessuna giunzione visibile) + coda. La larghezza la decidono i contenuti; se non entrano nel monitor, scorrono in orizzontale (rotella inclusa). L'altezza è fissa (quella dell'immagine). Animazione: la coda esce per prima da sotto la testa (contenitore che si allarga da sinistra, corpo ancorato a destra), solo larghezza, nessun fade.
- **SettingsWindow**: 5 schede (Launcher, Skin, Applicazione, Dati e backup, «?»; l'ultima è `AboutPanel` con il pulsante del manuale). La scheda Skin (`BuildSkinsTab`) elenca le skin con anteprima e offre importa, esporta (`SkinService.Export`), rimuovi (`SkinService.RemoveUserTheme`), usa e apri cartella; l'import passa da `SkinService.ImportFrom`. La scheda Launcher ha tre colonne ridimensionabili: elenco dei launcher, impostazioni e posizione, elementi (larghezze in `general.panelWidths`, divisori configurabili in Generali). Il tipo del launcher si sceglie solo alla creazione e poi è solo un'etichetta. Posizione e dimensione ricordate.

Aprendo la barra di un launcher si chiudono le altre.

## Skin

Vedi [SKINS.md](SKINS.md). `SkinService` legge `skin.json`, ritaglia le immagini con `CroppedBitmap` e converte tutte le misure da pixel a unità indipendenti dai pixel con `scale`: a 150% o 200% di Windows tutto cresce come le icone del desktop.

In sviluppo `SkinService.ReadEmbedded` preferisce `assets/skin/<id>/skin.json` su disco (`FindDevSkinFile`: serve `Meowly.sln` a monte dell'exe) alla risorsa compilata, che con la build incrementale di `dotnet run` può restare vecchia.

## Versi di apertura
`SkinMode { Right, Left, Down, Up }`: `LauncherHost.Dir` lo ricava dalla posizione della testa (metà sinistra/destra per i launcher orizzontali, alta/bassa per i verticali). **Regola (23/12): i launcher `folders` sono sempre orizzontali**: `LauncherHost.IsVertical` e `BarWindow._vert` danno falso per le cartelle, `ConfigService` riporta a `horizontal` le cartelle salvate come verticali, il combo Orientamento delle Impostazioni è disabilitato per esse. Il layout «cartelle in una colonna» (`BuildFoldersVertical`) è stato rimosso. `BarWindow` calcola sempre in un riquadro logico orizzontale (testa a sinistra, coda a destra) e poi lo specchia (sinistra) o lo ruota di ±90° (giù/su); il contenuto delle caselle si contro-ruota per restare dritto. `SkinService.Get(id, mode)` unisce le chiavi di base con i blocchi `left`/`down`/`up` e porta ogni immagine nel riquadro logico con `file` + `drawn` (stesso asse: specchio, assi diversi: rotazione di 90°). Il campo di ricerca resta sempre dritto.

## Editor delle skin
`Views/SkinEditorWindow.cs` (Ctrl+Maiusc+E dalle Impostazioni) lavora su una copia del json (`_work`) e la applica dal vivo tramite `SkinService.Overrides`; «Salva» scrive solo il file (`assets/skin/<id>/skin.json`, o la cartella d'origine di un tema importato). Tre colonne ridimensionabili: elenco delle sezioni, pannello della sezione, anteprima (`ComposePreview`: testa, corpo e pulsanti trascinabili; `CutPreview`: tagli del corpo). Controllo di completezza (`Problems()` → `Problem(Text, Page, Verse)`; il pulsante «Problemi (n)» apre un menu e `GoTo` cambia verso e sezione), notifiche a schede in alto a destra (`Notify`/`Ok`/`Warn`/`Say(error)`, `Dismiss`: Grid sopra il contenuto con uno `StackPanel`, timer di 5 s per verde e giallo, rosso fisso con ✕), pulsante «Copia ▾» tra versi (`BuildCopyMenu`/`CopyVerse`),  immagini lette dalla cartella su disco finché l'editor è aperto (`SkinService.DiskFirst`), importazione di temi da cartella o zip (`SkinService.ImportFrom`: l'id viene dal nome di cartella/zip; se è di una skin incorporata si aggiunge `-2`, `-3`…, mai errore; `ReadSource` accetta zip con i file nella radice o in una sola cartella e cartelle con una sola sottocartella-skin; errori in `Loc` `skin.err.*`): i file vengono copiati in `%APPDATA%\Meowly\themes\<id>` e tenuti in memoria (`SkinService.Runtime`), ricaricati a ogni avvio (`LoadUserThemes`) e rimovibili (`RemoveUserTheme`).

## Skin nascoste («People»)
`general.peopleUnlocked` → `SkinService.PeopleUnlocked` (impostato in `ConfigService.Normalize`, sblocco Ctrl+Maiusc+P in `SettingsWindow.UnlockPeople` → `AppController.SkinsUnlocked`). `IsHidden(id)` guarda le categorie con `GetCore` (non `Get`, niente ricorsione); `Visible` sostituisce `Available` negli elenchi; `Get` usa `Effective` (nascosta → skin predefinita senza riscrivere il config).

## Launcher «Pet»
`LauncherModel.Type == "pet"` (nascosto, `general.petUnlocked`, sblocco Ctrl+Maiusc+E in `SettingsWindow`). `BarWindow`: proprietà `Pet`, `ComputePetLayout` (finestra = immagine, nessun margine per i pulsanti), `ComposePet` (un'unica bitmap a pixel interi), `BuildStrip` vuoto, drop disattivato. Immagine: `Skin.PetImage` (blocco `pet` di skin.json, per verso) oppure `Skin.BodyImage` intero. Senza `pet*.png` c'è la maniglia di allungamento (`SetupPetHandle`, `launchers[].petLength`). Niente tamagotchi (decisione 24/12): [PET.md](PET.md).

## Interfaccia
Le finestre sono costruite in codice con piccoli helper in `Views/Ui.cs` (righe, pulsanti, colori, divisori). Le larghezze delle colonne ridimensionabili e la dimensione dell'editor vanno in `general.panelWidths`; l'aspetto dei divisori in `general.divider*` (per app, non per skin). Il tema chiaro/scuro viene dalle risorse `Theme*` impostate da `ThemeService`.

## Backup e ricerca rapida
`Services/BackupService.cs`: zip con manifest, `config.json` e i temi importati (`%APPDATA%\Meowly\themes`). La ricerca rapida è un campo (`TextBox`) sopra la barra, nel Canvas di overlay di `BarWindow`: filtra gli elementi mentre si scrive, la finestra diventa attivabile solo quando ci si clicca.

## Lingua

`Loc.T("chiave")` restituisce il testo in italiano o inglese. `general.language`: `auto` (lingua di Windows se supportata, altrimenti inglese), `it`, `en`. Il cambio dalle impostazioni ricostruisce barre, menu, tray e impostazioni subito, senza riavvio. Per una nuova lingua: aggiungere il codice in `Loc.Languages` e una colonna nella tabella.

## Configurazione

`%APPDATA%\Meowly\config.json`, `version: 3`:

```json
{ "version": 3,
  "general": { "language": "auto", "startWithWindows": false, "showTrayIcon": true, "closeOnLaunch": true, "alwaysOnTop": true, "theme": "system", "settingsWindow": null },
  "launchers": [ { "id": "...", "name": "...", "skin": "default", "position": { "x": 120, "y": 400 },
                   "type": "files|folders", "iconScale": 100, "spacing": 2,
                   "items": [ { "id": "...", "kind": "exe|shortcut|folder|contents", "label": "...", "targetPath": "...",
                                "args": "", "workingDir": "", "iconSource": "auto|custom", "customIconPath": null, "runAsAdmin": false } ] } ] }
```

`kind: "contents"` = cartella di cui la barra mostra il contenuto di primo livello (cartelle prima, poi file; niente nascosti/di sistema; massimo 400; riletto a ogni apertura). Gli elementi così generati sono virtuali (id `v:<percorso>`): non si salvano e non si modificano. Una configurazione v2 (con i gruppi) viene aggiornata al volo: i gruppi si appiattiscono e un launcher con file e cartelle si divide in due.

Salvataggio atomico (`.tmp` poi `File.Replace`), differito di 400 ms. Un solo formato, nessun convertitore di formati esterni: un file con versione sconosciuta viene rifiutato (se è il file di configurazione, viene spostato in `config.json.corrupt`). **Import**: *Accoda* aggiunge i launcher del file (id rigenerati se in conflitto, posizioni spostate se si sovrapporrebbero), *Sostituisci* cancella tutti i launcher attuali (le preferenze generali restano). Sempre conferma e backup `config.json.backup-<data>`. Cache icone: `%LOCALAPPDATA%\Meowly\iconcache`.

## Drag & drop e selezione

Da Explorer (`FileDrop`, anche più file insieme) su un'icona o sullo spazio vuoto: un launcher `files` accetta solo file, uno `folders` solo cartelle (il resto viene scartato con un avviso). Interno: le icone si riordinano trascinandole (rilascio sullo spazio vuoto = in fondo). **Selezione multipla**: Ctrl+clic aggiunge/toglie, Maiusc+clic seleziona un intervallo; si trascinano ed eliminano tutte insieme. Clic semplice = avvia.

## Elementi mancanti (24/12)
`LaunchService.TargetExists` decide se un bersaglio esiste. Percorsi su dischi fissi: controllo immediato. Percorsi UNC e unità di rete/rimovibili/ottiche (`IsSlowPath`): non blocca mai il thread UI; risponde con l'ultimo esito noto (all'inizio «esiste»), lancia un `Task` per controllare e, se l'esito cambia, solleva `ExistenceChanged` (AppController ridisegna le barre aperte e l'elenco). `InvalidateExistence()` rende vecchi gli esiti (si chiama in `BarWindow.OpenBar` e alla chiusura delle Impostazioni via `AppController.RecheckTargets`). In `BarWindow`: `IconFor` (icona in grigio via `Imaging.Gray`), marcatore in `MakeTile`, `LaunchItem` apre `EditItemDialog` invece di lanciare.

## Layout della barra
- **files**: icone quadrate alte `fascia utile × files.iconPercent × iconScale del launcher`, riquadro con `files.padding`, spazio minimo `spacing` del launcher.
- **folders**: colonne da `folders.rows` righe (default 2); ogni cella icona + nome troncato a `maxNameWidth` (testo e spazi si scalano con `folders.textScale`/`folders.spaceScale`); riga orizzontale solo nelle colonne piene, verticale solo tra colonne.
- **Scorrimento**: nessuna scrollbar di sistema; due frecce grafiche (tenute premute scorrono, a timer da 16 ms) visibili solo a barra aperta e solo se serve; rotella del mouse.
- **Pulsanti grafici** (frecce e "+") fuori dal corpo: la finestra della barra ha margini trasparenti sopra/sotto (calcolati dalle posizioni nella skin), cliccabili solo dove c'è grafica. A sinistra tutto è specchiato.
- **Secondo avvio**: invece di uscire in silenzio avvisa l'istanza attiva (evento con nome), che riporta le icone nello schermo e le fa lampeggiare. Errori non gestiti: messaggio e `%APPDATA%\Meowly\crash.log`.

## Impostazioni e identificazione dei launcher
Con le Impostazioni aperte `AppController.ShowBadges` mette su ogni testa un pallino col numero (quello della lista); il selezionato è evidenziato e lampeggia. `ShowSettings(tab, host)` posiziona la scheda sul launcher da cui si arriva. Elenco launcher = `ListBox` con ▲/▼ (l'ordine è anche l'ordine di sovrapposizione se "sempre in primo piano").

## Scorrimento
`BarWindow.ScrollBy(moduli)`: il modulo (`Pitch`) è la distanza media tra i punti di scatto (inizio di ogni icona o colonna, `Uid="snap"`). Il bersaglio è il punto di scatto più vicino; animazione 120 ms con `CompositionTarget.Rendering`. Rotella = `SystemParameters.WheelScrollLines` moduli per tacca (accumulati per i touchpad). Se i contenuti non ci stanno, la larghezza della barra è ridotta a un numero intero di icone.

## Pubblicazione e firma dell'exe
`publish.cmd` crea `publish\Meowly.exe` (autonomo, compresso; `small` = leggero, richiede il .NET 8 Desktop Runtime). Con `sign` esegue poi `signtool sign /sha1 <impronta> /fd SHA256 [/tr <server> /td SHA256] /d "Meowly"` e `signtool verify /pa`. Impronta: variabile `MEOWLY_SIGN_THUMBPRINT` oppure prima riga di `tools\sign.local.txt`; marca temporale facoltativa in `MEOWLY_SIGN_TIMESTAMP`. `signtool` si cerca nel PATH e poi in `Windows Kits\10\bin\*\x64`. `tools\make_dev_cert.ps1` crea il certificato autofirmato `CN=Meowly Dev` (CurrentUser\My, 3 anni; `-Save` scrive `sign.local.txt`, `-Trust` da amministratore lo rende attendibile). Un certificato autofirmato vale solo dove è attendibile: per la distribuzione serve un certificato vero (vedi TODO). La password di un eventuale .pfx non va mai scritta nei file.
