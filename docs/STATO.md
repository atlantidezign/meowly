# Stato del progetto e ripresa del lavoro

Ultimo aggiornamento: 22/12/2026 (notte, documentazione allineata), versione **1.0.0** (numero di uscita; le sigle 2.x/3.x nel CHANGELOG sono interne). Leggere insieme a [TODO.md](TODO.md).

## Cos'è
Meowly: launcher WPF .NET 8 per Windows. Più **launcher** (icona-testa trascinabile + barra), ognuno con tipo (`files` o `folders`), skin, posizione e lista di elementi. Niente gruppi. Italiano/inglese, tema chiaro/scuro/sistema.

## Decisioni prese (non rimetterle in discussione senza motivo)
- Nome app Meowly ovunque; il logo Atlas solo nella cronologia/credits. Il logo Meowly è `Assets/naming.png` (PNG trasparente, senza arrotondamenti) nel pannello Informazioni.
- Un solo formato JSON (versione 3), nessun convertitore di formati esterni; le v2 si aggiornano da sole. Import: Accoda/Sostituisci + "Sei sicuro?" + backup. Da riga di comando: `--import file.json [--append]`.
- Nessuna personalizzazione grafica da parte dell'utente: l'aspetto lo decidono le skin (cartelle in `assets/skin/<nome>/`). Tutti i parametri di stile stanno in `skin.json`.
- Launcher **files**: solo icone, il più grandi possibile; il nome è nel tooltip; accetta solo file (li apre il sistema). Opzioni per launcher: dimensione icone % e spazio minimo.
- Launcher **folders**: colonne da 2 righe, icona piccola + nome troncato; accetta solo cartelle; si può aggiungere il *contenuto* di primo livello di una cartella (riletto a ogni apertura).
- Barra: altezza fissa (dalla skin), larghezza dai contenuti; coda che esce per prima, solo la larghezza si anima. Apre a sinistra se l'icona è nella metà destra del monitor (corpo specchiato).
- Niente scrollbar di sistema: frecce grafiche solo se serve; scorrimento a moduli (rotella = righe di Windows, freccia = 1 modulo, ripete tenendo premuto), sempre icone intere.
- Icone mai fuori dal desktop, launcher mai sovrapposti; posizioni salvate in pixel fisici.
- "Sempre in primo piano" (opzione), l'ordine della lista launcher è l'ordine di sovrapposizione.
- Con le Impostazioni aperte ogni icona mostra il suo numero; "Impostazioni" da un'icona apre quel launcher.
- Skin: Meow (default), Capy (pronta), Corgy, Mukky e Tricy (copie provvisorie). Il nome mostrato è il campo `name` del json: non vuoto, max 64 caratteri, unico tra tutte le skin (editor: campo «Nome»; import: adattato con « 2»); anche l'id/cartella è unico (`-2`).

## Decisioni recenti (1.0.0)
- Versione di uscita **1.0.0**. Git lo mette l'utente più avanti. Gli screenshot si faranno più avanti con dati finti (elenco in TODO).
- Ogni skin deve avere le sette immagini di base (testa, corpo, due frecce, +, campo di ricerca, X): l'editor lo controlla e lo segnala.
- Larghezze delle colonne, divisori e finestra dell'editor sono impostazioni dell'app (`general.panelWidths`, `general.divider*`), non della skin.
- Temi importati: copiati in `%APPDATA%\Meowly\themes` all'import (persistenti), gestiti da Impostazioni → Skin (importa, esporta in zip, rimuovi, usa), non più dall'editor. Da fare dopo: estensione `.meowskin` con doppio clic per importare.
- Cartelle: sfondo opzionale per voce in skin (`folders.background`: enabled/color/alpha), per voce e non per colonna.
- File: alone opzionale attorno alle icone in skin (`files.glow`: enabled/color/size/alpha). Editor: alone e sfondo voce stanno nella scheda «Modalità» (gruppo CONTENUTO).
- Scorrimento (ripetizione freccia, passi rotella) e ritardo tooltip sono preferenze dell'utente in `general.*`, non della skin.
- Nomi: sempre visibili nei launcher di cartelle, mai nei launcher di file; nessuna opzione utente. Il verticale esiste solo per i launcher di file (decisione 23/12: le cartelle sono solo orizzontali; il tipo è fisso dalla creazione).
- Documentazione: indice in `docs/README.md`; guida utente `USER_GUIDE.md` (inglese; originale italiano in `docs/it/GUIDA_UTENTE.md`), per chi crea skin `SKINS.md` (inglese; italiano in `docs/it/`), `CHANGELOG.md` (inglese, nuove voci SEMPRE in inglese), codice `ARCHITETTURA.md`.

## Script nella radice (22/12)
`build.cmd [debug|clean]`, `run.cmd [release|exe [debug]]`, `publish.cmd [small] [sign]`. `build.cmd` e `run.cmd` non sono provati su Windows; `publish.cmd` (senza firma) sì, ha prodotto `publish\Meowly.exe`.

## Firma dell'exe (22/12)
`publish.cmd sign` firma con signtool (SHA256) usando l'impronta in `MEOWLY_SIGN_THUMBPRINT` o `tools\sign.local.txt` (ignorato da git); `tools\make_dev_cert.ps1 [-Save] [-Trust]` crea il certificato autofirmato `CN=Meowly Dev`. Vale solo sui PC dove è attendibile. Per la distribuzione serve un certificato vero (SignPath Foundation, a pagamento o Trusted Signing: vedi TODO). **Da provare su Windows**: creazione certificato, `-Trust`, firma, `signtool verify`, Proprietà → Firme digitali, messaggi di errore.

## Skin browser e campo `realistic` (27/12)
Finestra `SkinBrowserWindow` (**solo dall'editor**, pulsante o **Ctrl+Maiusc+B**; niente nelle Impostazioni): tabella di tutte le skin con miniature testa/corpo (stessa altezza), cartella, nome, categorie, `realistic`, origine; ordinamento per colonna, filtri, modifica nelle celle, Applica per riga / Applica modificate / Annulla, selezione multipla per azioni di gruppo, controlli di univocità e conferma. Scrive lo `skin.json` e rinomina la cartella (incorporate solo dal repository; avvisa: serve `git mv` e ricompilare prima di riavviare). Nuovo `realistic` (root skin.json, false di default) in tutte le skin, true per le 18 TV; le altre le decide Alessandro. `SkinService` ora `partial` (`SkinService.Admin.cs`). Compila (check C#); **da provare su Windows** (aspetto, miniature, rinomina reale delle cartelle). Dettagli nel CHANGELOG. Aggiunto anche `complete` (bool, false di default, tutte le skin; solo editor/browser: colonna, filtro, casella nell'editor) e `realistic` true anche per le 4 People.

## Skin People non distribuite (27/12)
`.gitignore` + `ExcludePeople=true` (default di `publish.cmd`; `publish-ale.cmd`, locale e ignorato da git, le include per uso personale): Ale, Ema, Mamu, Matty non entrano nell'exe né nel repo (da fare a mano: `git rm -r --cached` sulle 4 cartelle). In sviluppo restano usabili se presenti. Da provare con un publish su Windows.

## Skin «People» nascoste (26/12)
Categoria `People` nascosta in tutti gli elenchi finché non si preme **Ctrl+Maiusc+P** nelle Impostazioni (`general.peopleUnlocked`, permanente). Bloccate: un launcher con skin People mostra la predefinita, il config non cambia. Fuori dal README pubblico (`HIDDEN` in `tools/gen_skins_table.py`). Compila; da provare su Windows. Dettagli nel CHANGELOG.

## Idea in corso: launcher «Pet» (23/12)
Terzo tipo di launcher, nascosto/da sbloccare, immagine 1:1 che si apre e si chiude (niente icone, pulsanti, ricerca; il corpo si allunga solo con la maniglia). Proposta completa in [PET.md](PET.md): **implementato il 23/12 (compila nel controllo C#, da provare su Windows)**. Decisioni 23/12: sblocco con Ctrl+Maiusc+E, tutte le direzioni, ripiego sul corpo intero così com'è. **24/12: niente tamagotchi**; il Pet è il banco di prova del corpo (maniglia di allungamento, `petLength`).

## Sessione 23/12 (notte): Pet, scale, editor (tutto in CHANGELOG, TODO, SKINS, PET.md)
- **Pet**: implementato (sblocco Ctrl+Maiusc+E, tipo nella combo di «Nuovo…» come File/Cartelle/Pet, tutte le direzioni, blocco `pet` in skin.json, ripiego sul corpo intero). Da provare su Windows.
- **Scale**: `head.scale` (solo testa) e `body.scale` (corpo e ciò che si misura su di esso; pulsanti 1:1); distanze del corpo ora in pixel del corpo. Cursori nella scheda Testa dell'editor.
- **Scorciatoia**: Ctrl+Maiusc+E con il mouse sull'icona apre Impostazioni + editor (provata, ok).
- **Editor**: anteprima reale testa+corpo con righello (provata, ok); tagli del corpo nella colonna centrale con maniglie ▼/▲ e testo della linea scelta; titolo «Anteprima» a destra; verso con bordino a sinistra (Alessandro: va bene così). Tagli/maniglie ancora da provare.
- Idea aperta: far scalare con `body.scale` anche testo e spazi delle cartelle.

## Selezione multipla teste (23/12)
Ctrl+clic su una testa = selezione (contorno Accent); trascinamento e clic (apri/chiudi) valgono per tutte le selezionate; clic su una non selezionata azzera. Il rettangolo del desktop non è possibile (è di Explorer). Idea scartata per ora: rettangolo proprio con hook mouse sul desktop. Dettagli in CHANGELOG. Compila; da provare su Windows.

## Allineamento testa-corpo (23/12, sera)
Testa e corpo sfasati sullo schermo (anteprima giusta): causa = finestra dell'icona più larga della testa con l'immagine centrata; corretto ancorando `_img` in alto a sinistra (AnchorWindow). Diagnostica opzionale: `%TEMP%\meowly_debug.txt` abilita `%TEMP%\meowly_bar.log` (BarWindow.DebugLog). Le teste a meno di ~175 px una dall'altra vengono spostate all'avvio da PlaceAvoiding (voluto). Dettagli in CHANGELOG. Idea aperta: movimento/apertura solidale di più launcher (Ctrl+clic per selezionare, Maiusc, gruppi, menu «Apri tutti»), in attesa della scelta di Alessandro.

## Regole di lavoro
- Rispondere in italiano, in modo breve. Documentare sempre (docs/, CHANGELOG, GUIDA_UTENTE, SKINS).
- **Non toccare mai le cartelle `_wip`** (anche `assets/skin/*/_wip`).
- Cartella dell'utente: `D:\DEV\GIT\Atlantidezign_Meowly` (git lo fa lui). Si scrive nel mount cloud e poi `device_commit_files`; per cancellare serve `rm` via `device_bash`.
- **I file in `assets/skin/*` li modifica anche l'utente**: prima di cambiare uno `skin.json` fare `device_stage_files` della copia sul PC e modificare solo i campi necessari (una volta ho sovrascritto il suo `name`).
- Il container è Linux: non esiste il WindowsDesktop SDK, quindi niente build/XAML reali. Controllo del C#: progetto stub in `/tmp/chk2` con riferimenti `Microsoft.WindowsDesktop.App.Ref 8.0.34` da nuget (da ricreare se `/tmp` è vuoto). XAML e risorse non sono verificabili qui.

## Stato delle prove su Windows (22/12, notte)
**Provato da Alessandro e funziona:** scheda «?» e manuale in-app, scheda Applicazione, notifiche dell'editor e pulsante «Problemi», colonne della scheda Launcher (con la riserva sul restringimento, vedi sotto), lampeggio dell'intera barra, scorciatoia Ctrl+Maiusc+E.
**Ancora da provare:** firma dell'exe (`publish.cmd sign`), campo **Nome** dell'editor, **Copia ▾** tra versi, **import di skin** (cartella, zip, nomi in conflitto).
Il resto resta nelle liste di TODO.md.

## Cose non verificate su Windows
Vedi [TODO.md](TODO.md), sezione "Da verificare". Le più a rischio: `Themes/Controls.xaml`, link delle skin nel `csproj`, valori di posizione nelle skin, scorrimento animato.

## Più avanti: animazioni di testa e corpo (23/12)
Idea senza codice, dettagli e tecnologie valutate in TODO («Animazioni di testa e corpo»). Servono ai launcher normali e al Pet insieme (niente tamagotchi). Tecnologie: frame/GIF/WebP/video scartati; pezzi PNG con keyframe in skin.json troppo limitati per le espressioni; Lottie, Spine, Live2D, Rive valutati (non verificati sulle versioni attuali). Prossimo passo: prova di concetto con una testa a mesh deformata in finestra trasparente, quando il Pet è maturo.

## Prossimi passi
0. Più avanti: **scaricare skin da un repository online**, con le parti di servizio per il repo online (da progettare; vedi TODO, «Scambio di skin»).
1. Far provare ad Alessandro le voci «ancora da provare» qui sopra, raccogliere errori/messaggi e correggere.
2. Ricevere grafiche definitive e mockup generale; ritoccare i numeri delle skin.
3. Decidere le idee in TODO (esclusioni cartelle, stati dei pulsanti, ecc.).

## Mappa del codice
Vedi [ARCHITETTURA.md](ARCHITETTURA.md). File chiave: `Views/BarWindow.cs` (barra, layout, scorrimento), `Views/AnchorWindow.cs` (icona), `Views/SettingsWindow.cs`, `AppController.cs`, `Services/SkinService.cs` (formato skin), `Services/ConfigService.cs` (JSON v3), `Services/ThemeService.cs` + `Themes/Controls.xaml`.

## Aggiornamento 22/12 (notte)
- Impostazioni → Generali a due colonne (lingua/tema affiancati) e anteprima skin a grandezza reale con frecce/add/ricerca: vedi CHANGELOG. Da provare su Windows.

## Scheda Launcher: larghezze colonne (22/12)
Elenco max 390, impostazioni max 690, elementi min 420, finestra min 980 (`SettingsWindow.BuildLaunchersTab`, funzione `Fit`). Pulsanti elementi su due righe. Riducendo la finestra si restringe solo la terza colonna: **da rivalutare** (non piace del tutto ad Alessandro; idea: pannello a scomparsa, vedi TODO). Da provare su Windows.

## Scheda «?» e manuale in-app (22/12, notte)
- Scheda «?» (ultima) in `SettingsWindow` = `AboutPanel` + pulsante manuale → `ManualWindow` (indice + `MarkdownRenderer`→FlowDocument). `AboutDialog` rimosso; `AppController.ShowAbout()` apre la scheda 4.
- Manuali incorporati (csproj, `EmbeddedResource`): `docs/it/GUIDA_UTENTE.md`→`Manual.it.md`, `docs/USER_GUIDE.md`→`Manual.en.md`. Lingua app, fallback italiano con avviso.
- **Regola**: la standby traduzioni vale SOLO per editor skin e ciò che gli è collegato; tutto il resto pubblico (guida, README, scheda «?») è bilingue, inglese predefinito. Il README principale è in inglese; docs/ tecniche solo italiano. Quando cambia la guida italiana, aggiornare anche `docs/en/USER_GUIDE.md`. L'editor non è descritto nella guida in-app.
- Compila (C#); non provato su Windows (XAML/colori tema, scroll ai titoli).

## Sessione 24/12 (tutto in CHANGELOG)
- **Decisione**: niente tamagotchi; Pet = banco di prova del corpo con maniglia (`petLength`).
- Splash di avvio (`SplashWindow`), frecce a pagine (`general.arrowItems`), apertura/chiusura del corpo con ritaglio dalla testa (`Reveal`), colori/triangolini dei tagli (`CutPreview`), editor: calamita, selezione multipla, allinea/distribuisci, passi Ctrl+Maiusc. Guide (it/en, e quindi manuale in-app) aggiornate. Da provare su Windows; `CutPreview.cs` dava CS0136 nel controllo C#.

## Sessione 24/12: editor skin, calamita/selezione multipla/allinea
`ComposePreview`: selezione multipla, trascinamento di gruppo, calamita con linee guida (Alt = off), allinea/distribuisci, Ctrl+Maiusc+frecce = 50 (campi numerici ×100). Dettagli nel CHANGELOG. Compila nel controllo C#; da provare su Windows.

## Sessione 23/12 (sera): avviso modifiche non salvate nell'editor
Editor skin: `_baseline`/`IsDirty` + `ConfirmDiscard` (Salva / Non salvare / Annulla) su cambio skin, chiusura finestra, Esci da tray/menu icona e fine sessione di Windows. Dettagli nel CHANGELOG. Compila nel controllo C#; da provare su Windows.

## Aggiornamento 22/12 (sera)
- Import skin: niente più errore se il nome cartella/zip coincide con una skin incorporata (diventa `nome-2`); accetta zip con file in radice o in una cartella, e cartella madre con una sola sottocartella-skin; errori chiari (`Loc skin.err.*`).
- Editor skin: schede di notifica (verde/giallo ~5 s, rosso con ✕), pulsante «Problemi (n)» / «✓ Skin completa» che porta alla sezione; «Copia ▾» tra versi; lampeggio barra. Tutto compila nel controllo C#, da provare su Windows.

## Aggiornamento 3.2 (21/12): backup
`Services/BackupService.cs` + sezione «Backup e ripristino» nella scheda Dati. Zip con manifest, config.json, themes/<id>/. I temi importati ripristinati vivono in `%APPDATA%\Meowly\themes` e si ricaricano all'avvio (`SkinService.LoadUserThemes` da `ConfigService.Load`). Compila nel controllo C# (SDK .NET 8 si installa con `apt-get update && apt-get install dotnet-sdk-8.0`, ref pack da nuget in /tmp/wdref), non provato su Windows. Decisioni aperte (firma, ricerca rapida, hotkey Impostazioni) in TODO.md.

## Ricerca rapida (21/12)
Campo in `BarWindow` (SetupSearch/FocusSearch), blocco `search` in skin.json per ogni verso, opzione `LauncherModel.SearchEnabled`, editor: scheda Ricerca + pulsanti trascinabili nella scheda Testa (`ComposePreview`, formule `Place` = quelle di `BarWindow.ComputeLayout`). `SkinDef.OwnArrowPositions`: frecce a sinistra specchiate una per una se il blocco `left` ha le loro x/y. Segnaposto: 8 png in assets/skin/default. Non provato su Windows. Il campo è sempre dritto (anche in verticale: controrotazione in `ComputeLayout`). Il caricamento skin è difensivo (`SkinService.Clean/Sanitize`, ripiego su default).

## Aggiornamento v3.1 (sessione precedente)
Fatti (compilano nel controllo C#, tutti da provare su Windows): filtri/ordinamento contenuti, .lnk da shell, separatori nei file, orientamento verticale (riquadro logico ruotato, vedi SKINS.md), editor parametri skin (Ctrl+Maiusc+E, `Views/SkinEditorWindow.cs`, override in `SkinService.Overrides`), opzione "aprendo una barra chiudi le altre", crediti About (Atlantide Design + link), fix crash cambio lingua, tagli corretti per Tricy/Corgy/Capy.
Idee aperte: stati hover/pressed per pulsanti, posizioni separate per apertura a sinistra.
Attenzione: l'utente modifica `assets/skin/*/skin.json` e i png a mano: prima di scriverli, `device_stage_files` e unire.
