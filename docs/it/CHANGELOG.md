# Changelog

**Versione 1.0.0** (prima uscita pubblica, la numerazione riparte da qui). Le sigle v2.x, v3.x e 3.2 più sotto sono i numeri interni di sviluppo: tutto quello che c'è confluisce nella 1.0.0. Le funzioni non ancora provate su Windows sono segnate «da provare».

## README: le skin non sono definitive (27/12)
- **Richiesta**: un avviso nella sezione delle skin. Aggiunto subito sotto la galleria generata (fuori dal blocco `SKINS:START/END`, così `tools/gen_skins_table.py` non lo sovrascrive): tutte le skin non sono definitive e possono ancora cambiare durante lo sviluppo. Non è codice dell'app.

## Skin browser: selezione per realistic/completa, Applica a destra (27/12)
- **Barra Selezione**: oltre a «tutte» e «per categoria», due criteri nuovi come i filtri: scegli Realistic sì/no o Completa sì/no e Seleziona/Deseleziona le righe in elenco con quel valore. **Applica modificate** e **Annulla tutto** ora sono allineati a destra nella riga «Modifica selezionati». Compile check: 0 errori; da provare su Windows.

## Skin browser: senza colonna Origine, pulsanti a icona, miniature -10% (27/12)
- **Richiesta**: via la colonna «Origine» e il suo filtro; Applica/Annulla di riga come due iconcine; miniature circa il 10% più piccole del passo precedente.
- **Ora**: niente colonna, filtro e ordinamento Origine (il tipo interno serve solo agli avvisi sul repository); i pulsanti di riga sono due icone (spunta = Applica, freccia = Annulla, con tooltip); altezza miniature 76 -> 68 (decodificate a 144 px), colonne ristrette di conseguenza. Compile check: 0 errori; da provare su Windows.

## Skin browser: miniature più grandi, tre barre, procedura «copia verso base» (27/12)
- **Richiesta**: miniature 1.5-1.8x più grandi (stesse proporzioni); barre riorganizzate con filtri, selezione e modifiche ben separati; un pulsante per lanciare procedure sui selezionati.
- **Miniature**: altezza testa/corpo 44 -> 76 (decodificate a 160 px), colonne allargate, finestra predefinita 1600x900 (scorrimento orizzontale se più stretta).
- **Tre barre con etichetta**: **Filtri** (ricerca in cartella/nome/categorie, categoria, realistic, completa, origine, solo modificate) - **Selezione** (seleziona tutte in elenco / deseleziona tutte, scegli una categoria e seleziona/deseleziona le righe in elenco che l'hanno; non cambia dati) - **Modifica selezionati** (realistic sì/no, completa sì/no, aggiungi/togli categoria: cambiano le celle, poi Applica come sempre; poi la procedura e, in fondo, Applica modificate / Annulla tutto).
- **Procedura «Copia verso base negli altri 3»**: per le skin selezionate (mai la predefinita né le righe in sola lettura), dopo conferma copia il verso base (radice dello skin.json) in `left`, `down` e `up`, con la logica del «Copia questo verso in… > Tutti gli altri versi» dell'editor (chiavi degli scostamenti convertite). **Scrive subito su disco**, non passa da Applica. `SkinService.CopyBaseToVerses`; `NotVerse` e `ConvertOffsets` dell'editor ora `internal`, e `NotVerse` esclude anche `realistic`, `complete`, `test` (non finiscono mai nei blocchi dei versi). Compile check: 0 errori; da provare su Windows (aspetto delle barre, altezza righe, la copia su file veri).

## Campo `complete` e `realistic` per le People (27/12)
- **Richiesta**: `realistic` vale true anche per le quattro People (ale, ema, mamu, matty: ora 22 skin); e un secondo booleano su ogni skin per annotare che è completa/pubblicabile.
- **Campo `complete`**: chiave opzionale alla radice dello `skin.json` (`"complete": false` di default), aggiunta a tutte le 123 skin subito dopo `realistic`. `SkinDef.Complete`, `SkinMeta.Complete`, `SkinService.SetComplete`. **Solo editor/Skin browser** (non nell'app normale): casella nell'editor sotto `realistic`; nel browser colonna «Completa» (casella modificabile, ordinabile, con filtro «Completa: tutte / solo complete / non complete», inclusa nel riepilogo e in Applica/Annulla). Compile check: 0 errori; da provare su Windows.

## Skin browser e campo `realistic` (27/12)
- **Richiesta**: un pannello che elenca tutte le skin (nome cartella, nome skin, immagine testa e corpo, categorie) con colonne ordinabili e filtri, dove modificare quei campi e riportarli nello `skin.json` e nel nome reale della cartella; più un campo nuovo `realistic` (predefinito false, true per le skin TV).
- **Campo `realistic`**: nuova chiave opzionale alla radice dello `skin.json` (`"realistic": true`), aggiunta a **tutte** le skin (true solo per le 18 della categoria **TV**, per ora: le altre le decide Alessandro una per una). `SkinDef.Realistic`, `SkinService.IsRealistic`. È solo un'etichetta per filtrare. Visibile nell'editor (casella sotto le categorie, si salva con «Salva su skin.json»); è un concetto solo dell'editor e non compare nelle Impostazioni.
- **Skin browser** (`Views/SkinBrowserWindow.cs`, finestra nuova, parente dell'editor): si apre **solo dall'editor delle skin** (pulsante o **Ctrl+Maiusc+B**), quindi dietro lo sblocco dell'editor (Ctrl+Maiusc+E); non fa parte dell'app normale. Una riga per skin: miniature di testa e corpo (stessa altezza, decodificate in piccolo e caricate man mano, senza caricare le skin intere), cartella, nome, categorie (tag), realistic (casella), origine (incorporata / di prova / importata). Clic sull'intestazione per ordinare (di nuovo per invertire): modificate, cartella, nome, categorie, realistic, origine. Filtri: ricerca testuale, categoria, realistic sì/no, origine, «solo modificate».
- **Modifica**: direttamente nelle celle. La riga modificata si colora e ha un pallino; ogni riga ha **Applica** e **Annulla**, in alto **Applica modificate (n)** e **Annulla tutto**. Le righe si selezionano (clic, Ctrl/Maiusc+clic, Ctrl+A, Esc) per impostare realistic o aggiungere/togliere una categoria a più skin insieme. Chiudendo con modifiche non applicate chiede Applica tutto / Scarta / Annulla.
- **Controlli prima di applicare** (errore sotto la riga, finché c'è la riga non si applica): cartella non vuota, max 40 caratteri, solo `a-z 0-9 - _`, non iniziare con `-`/`_`, non nome riservato di Windows, non usata da un'altra skin (né da un'altra riga in attesa, né già su disco), la predefinita non si rinomina; nome non vuoto, max 64 caratteri, unico (anche rispetto alle altre righe in attesa). Un riepilogo elenca cosa cambia prima di scrivere.
- **Scrittura**: skin incorporata (solo se l'app gira dal repository, accanto a `Meowly.sln`; altrimenti la riga è in sola lettura con il motivo): lo `skin.json` viene riscritto sul posto (ordine delle chiavi, fine riga e BOM restano) e, se la cartella cambia, `assets/skin/<vecchia>` diventa `<nuova>`. Skin importata (in `%AppData%\Meowly\themes`): lo stesso nella cartella dei temi. Una skin con l'editor aperto è in sola lettura nel browser finché non si chiude l'editor. I launcher che usavano la skin rinominata passano al nome nuovo (`AppController.SkinRenamed`) e le liste delle Impostazioni si aggiornano.
- **Rinomina di una cartella incorporata**: l'exe contiene ancora il nome vecchio finché non si ricompila, quindi `SkinService` tiene un alias (id in uso <-> id compilato: `ToCurrent`/`ToBinary`, `BinaryId`) per continuare a leggere le risorse compilate. Dopo la rinomina servono **`git mv`/commit** e una **ricompilazione prima di riavviare**: se si riavvia senza ricompilare, il config punta a una cartella che l'exe non conosce e quei launcher tornano alla skin predefinita (come già avviene per una skin sconosciuta).
- **Effetto collaterale**: `SkinService.CategoriesOf` (quindi `IsHidden`/`AllCategories`) ora legge le categorie dal json (`MetaOf`) senza caricare tutta la skin con le immagini: elenchi molto più leggeri.
- **Codice**: `Services/SkinService.Admin.cs` (nuovo, `SkinService` è diventata `partial`: `MetaOf`, `ApplyMeta`, `CheckFolder`, `WhyReadOnly`, `ThumbBytes`…), `Views/SkinBrowserWindow.cs` (nuovo), `SkinEditorWindow` (`IsOpenOn`, casella realistic, pulsante, Ctrl+Maiusc+B), `SettingsWindow` (pulsante, scorciatoia), `AppController.SkinRenamed`, `Loc` (chiavi `sb.*` it/en). Compile check C#: 0 errori. **Non verificabile senza Windows**: aspetto e layout della finestra nei due temi, miniature, la rinomina reale delle cartelle (cartelle bloccate, antivirus), l'alias dopo una rinomina. Da provare su Windows.

## 37 nuove skin da `_wip/work/todo`, nuova categoria «TV» (27/12)
- Stessa procedura dei lotti precedenti (file e `skin.json` da `ale`, geometria da ritoccare con l'editor). Animals: Lab. Comics (prova): 15 skin. Games (prova): GTA F, GTA M, Halo. TV (nuova, prova): A-Team, Caprica, Fletcher, Ken, KITT, Mac, Magnum, Ralph, Roma, Star Trek, X-Files (18 skin). Galleria del README rigenerata: 119 skin.

## Disclaimer nel README (27/12)
- **Richiesta**: nel README principale (inglese) nuova sezione breve «Disclaimer», prima di «Build»: progetto senza scopo di lucro; le skin che somigliano a personaggi di fumetti, cartoni, videogiochi ecc. sono un omaggio da fan; se si ritiene che violino un copyright basta scrivere a atlantidezign@gmail.com indicando nell'oggetto che è una segnalazione di copyright, e verranno rimosse. Solo documentazione, niente codice.

## Skin People fuori dalla distribuzione (27/12)
- **Richiesta**: le skin People (Ale, Ema, Mamu, Matty) erano solo nascoste, ma i file restavano nell'app: chiunque poteva vederli. Ora **non vengono distribuite**.
- **Repo**: `.gitignore` ignora `assets/skin/ale/`, `ema/`, `mamu/`, `matty/`. Erano già tracciate (40 file): per toglierle dal repo serve **`git rm -r --cached assets/skin/ale assets/skin/ema assets/skin/mamu assets/skin/matty`** (restano sul disco). Restano comunque nella cronologia git passata.
- **Pacchetto**: `Meowly.csproj` rimuove quelle cartelle dalle risorse quando `ExcludePeople=true`; `publish.cmd` lo passa **per default** (release pubblica); **`publish-ale.cmd`** (file locale, in `.gitignore`) fa la versione personale con le People incluse (stesse opzioni `small`/`sign`; imposta `MEOWLY_INCLUDE_PEOPLE` e chiama `publish.cmd`). `build.cmd`/`run.cmd` le includono ancora se le cartelle esistono (sviluppo).
- **Senza cartelle**: nessun cambio al codice; il glob delle risorse non trova nulla e le People restano sbloccabili (Ctrl+Maiusc+P) solo dove le skin esistono. Un config con skin People mostra la predefinita. Nessun riferimento ai nomi nel codice. Non compilato su Windows: da provare un `publish.cmd` e verificare che l'exe non contenga le People.

## Skin «People» nascoste fino allo sblocco (26/12)
- **Richiesta**: le skin della categoria **People** (Ale, Ema, Mamu, Matty) sono nascoste finché non vengono sbloccate **una volta per tutte**.
- **Sblocco**: **Ctrl+Maiusc+P** nelle Impostazioni (come Ctrl+Maiusc+E per l'editor/Pet). Imposta `general.peopleUnlocked = true` nel config (persistente, anche a mano) e mostra un avviso; un secondo Ctrl+Maiusc+P dice solo che è già sbloccato. Subito dopo launcher ed elenchi si ricostruiscono.
- **Finché sono bloccate**: non compaiono né nella combo «Aspetto» del launcher, né nell'elenco della scheda Skin, né nell'editor delle skin, e la categoria «People» sparisce dalla combo «Categoria». Il nome della skin salvato nel config **non viene toccato**: un launcher che usa una skin People (config scritto a mano, importato o di prima) mostra la skin predefinita finché è bloccato, e torna alla sua dopo lo sblocco.
- **Codice**: `AppConfig.General.PeopleUnlocked`; `SkinService.PeopleUnlocked`, `HiddenCategory`, `IsHidden`, `Visible` (al posto di `Available` in tutti gli elenchi), `Effective` (usata da `Get`); `AppController.SkinsUnlocked`. Compila (check C#); da provare su Windows.
- **README pubblico**: `tools/gen_skins_table.py` salta le skin nascoste (`HIDDEN = {"people"}`): la categoria People **non compare** nella galleria (ora 82 skin). Il resto della galleria non cambia.

## Galleria delle skin nel README (26/12)
- **Richiesta**: nel README principale (inglese) un paragrafo «Skins (N skins)» con tabella divisa per categoria: testa ridotta (~25%) e nome sotto.
- Nuovo `tools/gen_skins_table.py` (Python 3, solo libreria standard): legge `name` e `categories` da ogni `assets/skin/*/skin.json` e la `head.png`, e riscrive il blocco tra `<!-- SKINS:START -->` e `<!-- SKINS:END -->` del README (titolo con il conteggio, una tabella HTML per categoria, 6 colonne, testa a 130 px). Le skin senza `categories` finiscono in «Other». Incluse anche le skin di prova.
- **Da rieseguire** (`python tools/gen_skins_table.py`) ogni volta che si aggiunge, rinomina o ricategorizza una skin; `--check` verifica soltanto (esce con 1 se il README è vecchio). Non toccare a mano il blocco generato.
- Prima generazione: 86 skin (Animals 63, Comics 7, Games 5, People 5, Special 1, Other 5). Non è codice dell'app: niente da compilare.
- **Aggiornamento (26/12)**: categoria **Base** (prima nel README) per Capy, Corgy, Meow, Mukky e Tricy (`categories` nei loro skin.json); skin «Glassy» rinominata «Gummy» (nome e cartella `assets/skin/gummy`, nessun altro riferimento nel codice). Lara spostata da People a **Games**. Galleria rigenerata: 86 skin.

## Altre 8 skin animali da `_wip/work/todo` (26/12)
- Stesso procedimento (base `ale`, geometria da ritoccare con l'editor), categoria **Animals**, non di prova: Alien, Cavia, Ciwa, Dodo, Gyra, Indy, Spider, Yeti.

## Altre 6 skin da `_wip/work/todo` (26/12)
- Create da coppie `NOME_body.png`/`NOME_head.png` come la tornata precedente (file e `skin.json` presi da `ale`, geometria da ritoccare con l'editor). Tutte di prova.
- **Comics**: Goldrake, Great Mazinger, Jeeg, Mazinger Z, Video Girl Ai. **Games**: Sakai.
- La skin «Doraemon1» (tornata precedente) ora è l'unica Doraemon: nome visibile «Doraemon» (la cartella era già `doraemon`, nessun riferimento da cambiare).

## Nuove skin da `_wip/work/todo` (26/12)
- 16 nuove skin create da coppie `NOME_body.png`/`NOME_head.png`: cartella `assets/skin/NOME/` con `head.png` e `body.png` (rinominati), più gli altri file e lo `skin.json` presi da `assets/skin/ale` (nome, categoria e flag di prova aggiornati; geometria e posizioni di `ale` da ritoccare con l'editor per ogni skin).
- **Animals** (non di prova): Bassot, Coccy, Gray, Gufy, Orsy, Polar, Quack, Riccio, Scimmy, Scotty.
- **Comics** (prova): Doraemon1, Doraemon2, Mazy. **Games** (prova): Aloy, Kratos. **Special** (prova): Glassy.

## Elementi mancanti nel launcher (24/12)
- **Richiesta**: cosa succede se un programma o cartella non c'è più (disinstallato/cancellato). Prima: pallino rosso con «!» e clic che provava comunque a lanciare.
- **Ora**: icona in grigio e sbiadita (`Imaging.Gray`, alfa conservato) con segno rosso «divieto» in basso a destra; tooltip con «⚠ Percorso non trovato», il percorso e «Clic: modifica il percorso». Il clic (e Invio dalla ricerca) apre «Modifica elemento» invece di lanciare; restano tasto destro (modifica, elimina), trascinamento e selezione; «Avvia» e «Mostra in Esplora risorse» disattivati. Il contenuto di cartelle (voci virtuali) non è mai segnato.
- **Ricontrollo**: a ogni apertura della barra e alla chiusura delle Impostazioni (`LaunchService.InvalidateExistence`, `AppController.RecheckTargets`); dopo la modifica di un elemento la barra si ridisegna da sola.
- **Non bloccante**: dischi di rete (UNC/mappati), USB e ottici si controllano in un `Task`; fino all'esito vale l'ultimo noto (all'inizio «esiste»), poi `ExistenceChanged` ridisegna barre ed elenco.
- Codice: `LaunchService`, `Imaging.Gray`, `BarWindow` (`IconFor`, `MakeTile`, `TipFor`, `LaunchItem`, `FillItemMenu`, `OpenBar`), `AppController`, `Loc` (`bar.brokenHint`). Guide it/en e ARCHITETTURA aggiornate. Compila (controllo C#), **da provare su Windows** (grigio, segno, clic, disco USB scollegato, share di rete irraggiungibile).

## Paginazione a pallini e pagine esatte (24/12)
- **Richiesta**: indicatore di pagina (pallino pieno = corrente, vuoti = altre) con lo scroll a pagine, e pagine «da N in N» senza ripetere l'ultima icona.
- **Pagine esatte** (`arrowItems = 0`): le frecce vanno da una pagina alla successiva (inizio di ogni N icone, N = intere visibili, calcolato in `BarWindow.BuildPages` a ogni layout); l'ultima pagina si ferma a fine corsa. Prima l'ultima icona visibile diventava la prima della pagina dopo.
- **Pallini**: nuovo blocco `pages` in skin.json (`enabled`, `on`/`off` con `file`/`drawn`, `x`, `y`, `spacing`, `scale`, `size`, `maxDots`; per verso come i pulsanti), vedi SKINS.md. Senza immagini: cerchi disegnati col colore `item.accent`. Clic su un pallino = salta a quella pagina; si aggiornano con frecce, rotellina e animazioni (`UpdateDots` da `ScrollChanged`); più pagine di `maxDots` = finestra scorrevole. Solo con `arrowItems = 0`.
- **Hover**: il pallino sotto il mouse si ingrandisce (×1,3, 120 ms; costante `DotHoverScale`, non in json né UI). Le pagine esatte restano solo con `arrowItems = 0`: con scroll a N icone i pallini non compaiono (con 100 icone e N=3 sarebbero 34).
- **Regola interna**: con la sola immagine `on` il pallino vuoto è la stessa immagine al 60% di opacità (`Skin.PageOffAlpha`).
- **Tutte le skin** (esclusa `_tatty`): copiati `pagination_on.png` e `pagination_off.png` di default e aggiunto in ognuna solo il blocco `pages` di base (valori di default): i versi `left`/`down`/`up` ripiegano sull'immagine di base e la ruotano da soli.
- **Skin default**: aggiunti i blocchi `pages` (base e per verso) con `pagination_on/off.png` e le copie `left_`/`down_`/`up_`.
- **Editor skin**: righe immagini «Paginazione: pallino pieno / vuoto», gruppo nella scheda «Pulsanti», primo pallino trascinabile in anteprima (chiave `pages`).
- Codice: `SkinService` (`SkinPages`, `Skin.PageOn/Off*`), `BarWindow` (`BuildPages`, `GoPage`, `UpdateDots`, rettangolo in `ComputeLayout`), `SkinEditorWindow`. Compilazione C# da verificare, **da provare su Windows** (posizione dei pallini, clic, verticali e apertura a sinistra).

## Documentazione: pulizia tamagotchi e guide (24/12)
- Tolte da TODO, STATO, PET e ARCHITETTURA le idee «tamagotchi», elementi collezionabili/scaricabili/acquistabili e sblocco a pagamento (la storia sotto resta com'è). Guide utente it/en (che sono anche il manuale in-app) aggiornate con frecce a pagine, splash, animazione di apertura, editor skin (tagli, colori, maniglia Pet).

## Apertura e chiusura del corpo (24/12)
- Effetto slide (come prima): il corpo si apre con un ritaglio che cresce in larghezza (260 ms, EaseOut) e si chiude al contrario (200 ms, EaseIn), senza animazione di opacità. Novità: l'area visibile parte dal centro della testa, in asse, e va verso l'altro lato (aperta a destra: dal centro della faccia verso destra; a sinistra, in verticale e per il Pet è lo stesso nel verso corrispondente). Dalla testa in là non si vede più il rettangolo ai lati della faccia. Codice: `BarWindow.Animate`, margine di `_clip` e `_visW`/`_headC` in `ComputeLayout`. Da provare su Windows.

## Splash di avvio (24/12)
- All'avvio compare subito il logo (`Assets/naming.png`, lo stesso della scheda «?») con sfondo trasparente e dimensione proporzionale all'area di lavoro (11% della larghezza, min 150, max 240 unità WPF: ~210 px su 1920), al centro dell'area di lavoro dello schermo principale; resta almeno ~0,9 s e poi sfuma (0,35 s). Non prende il focus né i clic, non compare nella barra delle applicazioni. Nuovo `Views/SplashWindow.cs`, chiamato da `App.OnStartup` prima di `AppController.Start`. Se la splash fallisce, l'avvio prosegue comunque.
- Non provato su Windows (compila solo in verifica C#, XAML non coinvolto).

## Frecce di scorrimento a pagine (24/12)
- **Richiesta**: le frecce scorrevano di un'icona alla volta, scomodo con molte icone. Ora di default scorrono di una **pagina**: con 100 icone e 20 visibili (1-20) la freccia destra mostra 20-39 (l'ultima visibile diventa la prima), la sinistra fa il contrario; sempre su multipli, mai icone tagliate, e a fine corsa si ferma sull'ultimo scatto.
- **Opzione**: `general.arrowItems` (0 = pagina, default; N = N icone per clic), cursore «Scorrimento con le frecce: icone per clic (0 = una pagina)», 0-20, in Impostazioni → Generali → «Scorrimento e suggerimenti». Tenendo premuta la freccia ripete. La rotellina resta invariata (`wheelLines`).
- Codice: `BarWindow.Arrow`, `AppConfig.ArrowItems`, `Loc set.arrowItems`. Da provare su Windows (non compilato qui).

## Editor skin: calamita, selezione multipla, allinea e distribuisci (24/12)
- **Richiesta**: nell'anteprima di composizione (dove si spostano corpo e pulsanti) un aiuto per allinearli, poter spostare più elementi insieme, bottoni allinea/distribuisci e passi più grandi con la tastiera.
- **Calamita con linee guida**: lati e centri del gruppo trascinato si agganciano a quelli degli elementi fermi (testa, corpo, pulsanti non selezionati) entro 6 px a schermo (distanza costante a qualsiasi zoom); linee rosa dove coincidono. Alt = senza calamita, casella «Calamita» = spenta.
- **Selezione multipla**: Ctrl/Maiusc+clic, Maiusc+trascina sullo sfondo (riquadro: seleziona ciò che sta interamente dentro; Ctrl = aggiungi), Ctrl+A, Esc. Si trascinano e si muovono con le frecce tutti insieme.
- **Allinea** (sinistra, centro verticale, destra, alto, centro orizzontale, basso) e **distribuisci** (orizzontale, verticale: primo e ultimo fermi, spazi uguali) con 8 pulsanti a icona sopra l'anteprima; attivi con almeno 2 (distribuisci 3) elementi selezionati.
- **Tastiera**: frecce 1 px, Maiusc 10, **Ctrl+Maiusc 50** nell'anteprima di composizione e nell'anteprima dei tagli del corpo (CutPreview); nei campi numerici Ctrl+Maiusc+freccia = ×100 (Maiusc = ×10).
- **Modello**: i pulsanti sono posizionati rispetto al corpo, quindi spostando il corpo si muovono con lui; con corpo e pulsanti selezionati il corpo prende lo spostamento intero e ai pulsanti resta solo la differenza (`ApplyDeltas`). Tutti gli spostamenti sono a schermo e passano dalle stesse conversioni di prima (`Move`, `ToLogical`), quindi valgono in tutti e 4 i versi. Una sola scrittura nel json per operazione (`Commit`); un clic senza spostare non riscrive più il corpo.
- Codice: `ComposePreview` riscritto nelle parti di selezione/trascinamento/tastiera (`AttachDrag`, `SnapDelta`, `ShowGuides`, `DoAlign`, `DoDistribute`, marquee); `CutPreview` e `SkinEditorWindow.Nudge` solo per il passo Ctrl+Maiusc. Compila nel controllo C# (nessun errore nei miei file), **da provare su Windows** (icone dei pulsanti, linee guida, riquadro di selezione).
- **Nota**: il controllo C# segnala un errore in `CutPreview.cs` riga ~65 (`bar` già dichiarato in un ambito superiore, CS0136): viene dalla modifica dei colori dei tagli fatta in parallelo, non da questa.

## Editor skin: colori del grafico dei tagli del corpo (24/12)
- **Richiesta**: nel grafico dei tagli del corpo lo stesso colore non doveva essere usato per due elementi di una «coppia» (parte iniziale/ripetizione, ripetizione/coda).
- **Ora**: i tagli della ripetizione (`tileFrom`, `tileTo`) sono verdi con il triangolino **sopra**; `capLeft` (oro) e inizio coda (`capRight`, magenta) hanno il triangolino **sotto**. Con i tagli collegati restano le due linee verdi con triangolino sopra. Colori e forma si aggiornano quando si attiva/disattiva «Collega i tagli».
- Codice: `CutPreview` (`Green`, `ColorOf`, `UpdateVisuals`). Compilazione C# da verificare, **da provare su Windows**.

## Pet: maniglia per allungare/accorciare il corpo (24/12)
- **Decisione**: niente tamagotchi; il Pet serve a provare a mano le estensioni del corpo (tagli e ripetizioni).
- **Pet senza immagine propria** (`pet*.png` assenti): ora mostra il corpo vero (coda sx + tratto ripetuto a specchio + coda dx) alla lunghezza scelta, non più l'immagine intera fissa. Con `pet*.png` il comportamento resta quello 1:1 senza maniglia.
- **Maniglia**: al passaggio del mouse sul Pet, oltre la fine del corpo (lato coda) compare una maniglia; trascinandola il corpo si allunga o si accorcia, in tutte le direzioni (a sinistra/alto la finestra cresce dalla parte opposta alla testa). Limiti: minimo = solo le due code, massimo = fino al bordo del monitor.
- **Hover** (corretto): i pixel del tutto trasparenti di una finestra a strati lasciano passare il mouse (quindi il «vuoto» sotto i piedi faceva scattare l'uscita). Ora tutta la finestra del Pet e la zona della maniglia hanno uno sfondo quasi invisibile (alpha 1), così non c'è più alcun vuoto. La maniglia è **sovrapposta all'interno del corpo**, appena dentro il fondo visibile (si misura la parte trasparente in fondo alla coda, `TrailingGap`), sopra i piedi: la finestra non si allarga più.
- **Memoria**: la lunghezza è salvata in `launchers[].petLength` (DIP, 0 = lunghezza naturale dell'immagine del corpo) e riletta a ogni apertura.
- Codice: `BarWindow` (`PetHandle`, `SetupPetHandle`, `ComputePetLayout`, `PetRawMax`), `LauncherModel.PetLength`. Compila nel controllo C# (0 errori nei file toccati), **da provare su Windows**.

## Editor skin: avviso sulle modifiche non salvate (23/12, sera)
- **Richiesta**: se nell'editor hai modificato una skin, prima di cambiare skin, chiudere l'editor o uscire dall'applicazione deve comparire un avviso con la scelta se salvare.
- **Dialogo** (`ConfirmDialog.Choose`, testi in `Loc`: `ed.dirty`, `ed.saveBtn`, `ed.dontSave`, italiano e inglese): **Salva** (scrive lo skin.json come «Salva su skin.json»; se il salvataggio non riesce o viene annullato si resta nell'editor), **Non salvare** (le modifiche vengono scartate e tutti i launcher tornano alla skin su disco), **Annulla** (non si fa nulla: la combo torna sulla skin in modifica, la finestra resta aperta, l'uscita dall'app è annullata).
- **Flag**: `SkinEditorWindow._baseline` è il json come all'ultimo caricamento o salvataggio; `IsDirty` confronta il json in modifica con quello. Quindi «Annulla modifiche», «⟳» e il salvataggio lo azzerano da soli e riportare a mano un valore com'era non conta come modifica. Dopo «⟳» i file svuotati perché non più presenti contano come modifica non salvata. Un nome ancora nel campo viene prima applicato (`CommitName`).
- **Punti di uscita gestiti**: cambio skin nella combo; chiusura della finestra (✕, Alt+F4: `OnClosing`); «Esci» dal menu della tray e dal menu dell'icona (`AppController.Exit` → `SkinEditorWindow.ConfirmClose`); spegnimento/disconnessione di Windows (`App.SessionEnding`, annulla lo spegnimento se scegli Annulla). Ctrl+Maiusc+E con l'editor già aperto lo porta solo in primo piano, non perde nulla. Non esiste un riavvio interno dell'app.
- Compila nel controllo C# (0 errori), **da provare su Windows**.

## Selezione multipla delle teste (23/12)
- **Richiesta**: muovere insieme più launcher e aprirli/chiuderli con un solo clic. Il rettangolo di selezione del desktop è di Esplora risorse e seleziona solo le sue icone: una finestra di un'altra app non può essere selezionata così, quindi la selezione è propria di Meowly.
- **Ctrl+clic su una testa** la aggiunge/toglie dalla selezione (contorno colore Accent, `AnchorWindow.SetSelected`). Trascinare una testa selezionata muove tutte le selezionate, ognuna tenuta dentro il desktop e salvata al rilascio (`AnchorWindow.MoveNoSave`). Un clic su una selezionata apre tutte (o chiude tutte se quella cliccata è aperta), senza chiudere le altre barre. Un clic su una testa non selezionata azzera la selezione.
- Codice: `AppController.Selected`, `ToggleSelect`, `ClearSelection`, `ToggleSelectedBars`; `AnchorWindow.OnDown/OnMove/OnUp`. Eliminando un launcher esce dalla selezione. La selezione non si salva (resta solo finché l'app è aperta).
- Compila nel controllo C# (0 errori), **da provare su Windows**.

## Teste spostate all'avvio, seconda parte: tolleranza e limiti ai bordi (23/12, sera)
- Dopo la prima correzione restava spostata l'ultima testa (Matty): era a ~1472 px, 16 px dentro la testa precedente (le immagini hanno margini trasparenti, il corpo visibile non si toccava) e la regola la spostava di 152 px. `PlaceAvoiding` ora considera una sovrapposizione solo se il **centro** della testa (metà larghezza e altezza al centro) cade dentro un'altra testa; prima bastavano 6 px di bordo.
- `Clamp` (limite dell'icona all'area di lavoro) misura anch'esso la testa e non la finestra: vicino al bordo destro non scatta più 22 px prima.
- Da provare su Windows; non compilato.

## Teste spostate all'avvio: l'anti-sovrapposizione misura la testa (23/12, sera)
- **Causa** (dal log e da config.json): Windows impone alla finestra dell'icona una larghezza minima (166 px a zoom 125%, la testa ne ha 144). `AnchorWindow.PlaceAvoiding` misurava la finestra, quindi due teste affiancate ma non sovrapposte (distanza tra 144 e 166 px) risultavano «sovrapposte» e all'avvio la seconda veniva spostata a destra di larghezza+8, a cascata sulle altre (distanze finali ~325 px, la quarta anche su un'altra finestra). Il config.json non accumulava nulla: era la regola a spostarle a ogni avvio.
- **Correzione**: `PlaceAvoiding` usa ora la dimensione della testa (`_img` × DPI), non quella della finestra. Teste che si toccano senza coprirsi restano dove sono. Resta la regola per le teste davvero sovrapposte. Il valore di 175 px indicato prima non vale più: basta non coprirsi (a 125%: 144 px).
- Da provare su Windows; compila nel controllo C# non eseguito (modifica di poche righe, tipi invariati).

## Testa e corpo non coincidevano sullo schermo; log di diagnostica (23/12)
- **Difetto corretto**: la finestra dell'icona (`AnchorWindow`) poteva essere più larga della testa (misurato: 166 px contro 144 a zoom 125%) e l'immagine, in `Stretch.Fill` senza allineamento, finiva centrata. La barra si posiziona rispetto all'angolo alto-sinistra della finestra, quindi il corpo risultava spostato di circa mezza differenza (11 px) rispetto alla testa, mentre l'anteprima dell'editor (testa a zero) era giusta. Ora `_img` ha `HorizontalAlignment = Left` e `VerticalAlignment = Top`. Provato da Alessandro: testa e corpo coincidono. Non so ancora perché la finestra sia più larga della testa (non incide più).
- **Log di diagnostica**: se esiste il file `%TEMP%\meowly_debug.txt`, ogni posizionamento della barra (`BarWindow.Reposition` / `RepositionVertical`, funzione `DebugLog`) aggiunge una riga a `%TEMP%\meowly_bar.log`: verso, skin, scala, along/across, dimensioni, rettangolo della testa, posizione calcolata e reale della finestra, area di lavoro. Senza il file non fa nulla. Per spegnerlo basta cancellare `meowly_debug.txt`.
- **Teste sovrapposte**: all'avvio e al cambio schermo `AppController.ArrangeLaunchers` → `AnchorWindow.PlaceAvoiding` sposta a destra (larghezza finestra + 8 px, qui 174) ogni testa che ne copre un'altra. Per non essere spostate le teste devono stare ad almeno circa 175 px una dall'altra (a zoom 125% con teste da 115 unità). Non è un accumulo: le posizioni salvate in config.json non cambiano da sole.
- Non compilato nel controllo C#, provato su Windows solo per l'allineamento.

## Categorie delle skin (23/12)
- Nuovo campo opzionale `categories` nello skin.json: lista di tag, es. `"categories": ["Animals", "Cats"]` (max 8, 24 caratteri ciascuno, senza doppioni a prescindere dalle maiuscole). Aggiunto a tutte le skin incorporate (Meow: Animals, Cats; Capy: Animals; Corgy: Animals, Dogs; Tricy: Animals, Cats; Mukky: Animals; Mamu e Tatty: Test), da cambiare a piacere. Non è un campo dei versi (sta solo alla radice). `SkinDef.Categories`, `SkinService.CategoriesOf/AllCategories/InCategory/SetCategories/NormCategories`.
- **Editor**: riga «Categorie» sotto il nome, a tag (`Ui.TagEditor`): × per toglierla, campo con menu delle categorie esistenti + Invio o «+» per aggiungerla. Si applica subito, si scrive su disco con «Salva su skin.json».
- **Impostazioni → Launcher**: prima della combo «Aspetto» c'è la combo **«Categoria»** (Tutte + le categorie esistenti) che filtra le skin della combo sotto; se si cambia launcher e la sua skin non è nella categoria scelta si torna a «Tutte».
- **Impostazioni → Skin**: la stessa combo sopra l'elenco; nel dettaglio le categorie della skin, modificabili per le skin **importate** (salvate nel loro skin.json); per le incorporate sono in sola lettura (si cambiano dall'editor).
- Compila nel controllo C# (0 errori), **non provato su Windows**.

## Cartelle: scala di testo e spazi; rimossa `folders.itemHeight` (23/12)
- Nuove chiavi `folders.textScale` (font, larghezza massima del nome, spazio icona-nome) e `folders.spaceScale` (spazio tra colonne e righe, spessore e margine delle linee di separazione nelle cartelle): moltiplicatori, predefinito 1 (skin esistenti identiche), 0,05–5; a 1 spariscono dallo skin.json. Le icone seguono l'altezza della riga, quindi tutto resta proporzionale e senza sovrapposizioni. `body.scale` non le cambia (restano separate).
- Editor, scheda Cartelle: due cursori con numero, «Scala degli spazi e delle linee» e «Scala del testo». Nei blocchi dei versi, a 1 il valore resta scritto (altrimenti non si potrebbe sovrascrivere un base diverso da 1). Codice: `SkinFolders.TextScale/SpaceScale`, `BarWindow.BuildFolders`, `SkinEditorWindow.CartelleTab`.
- **Rimossa del tutto `folders.itemHeight`** (`SkinFolders.ItemHeight`, clamp in `Normalize`, limiti dell'editor): era l'altezza riga (0 = automatica) del vecchio layout a una colonna delle cartelle in verticale, tolto il 23/12 perché le cartelle sono solo orizzontali. Verificato che nessuno `skin.json` la usa; se comparisse in uno, viene ignorata.
- Compila nel controllo C# (0 errori nei file toccati), **non provato su Windows**.

## Editor: titolo «Anteprima» e bordino sul verso (23/12)
- La colonna di destra ha il titoletto **«Anteprima»** sopra la composizione testa+corpo. In cima alla colonna di sinistra il verso scelto è dentro un bordino leggero squadrato. Compila (C#), non provato su Windows.

## Editor, scheda Corpo: tagli nella colonna centrale, maniglie (23/12)
- L'anteprima dei tagli (`CutPreview`) passa dalla colonna di destra alla **colonna centrale**, in cima alla scheda Corpo; a destra resta sempre l'anteprima di composizione (`ComposePreview`), in tutte le schede. L'istanza si stacca dalla pagina vecchia a ogni ricostruzione (`CorpoTab`) e, dopo un salvataggio dei tagli, riprende il fuoco per le frecce (`FocusAgain`). La rotella, se l'anteprima non ha nulla da scorrere, passa alla pagina.
- Le linee hanno una **maniglia triangolare fuori dall'immagine** (margine di 14 px sopra e sotto): ▼ in alto per le due verdi (`capLeft`, `tileTo`), ▲ in basso per gialla (`tileFrom`) e magenta (coda); la selezionata ha il bordo bianco. Sotto il grafico, al centro e in piccolo, il nome e il valore della linea scelta; il log sotto resta.
- Compila nel controllo C# (0 errori), **non provato su Windows**.

## Ctrl+Maiusc+E sull'icona e anteprima reale nell'editor (23/12)
- **Ctrl+Maiusc+E con il mouse sull'icona di un launcher** apre le Impostazioni su quel launcher e subito l'editor delle skin (e la prima volta sblocca il Pet). La scorciatoia globale (`RegisterHotKey`, `AnchorWindow`) si registra solo mentre il mouse è sull'icona, quindi non serve il focus e non occupa mai la combinazione. Dentro le Impostazioni il tasto funziona come prima. `AppController.ShowEditor`, `SettingsWindow.OpenEditor`. **Da provare su Windows** (altra app che usa la stessa combinazione; più monitor).
- Editor, scheda Testa: sotto le scale un'unica anteprima **a grandezza naturale con testa e corpo nelle loro posizioni reciproche reali** (stesse formule della barra, per tutti e quattro i versi), scorrevole di lato; sotto, il righello da 300 pixel veri con una nota breve.

## Scala del corpo, `body.scale` (23/12)
- Nuova chiave `body.scale` (moltiplicatore, predefinito 1, 0,05–5): `Skin.BodyK = scale × body.scale` è l'unità per pixel di tutto ciò che si misura sul corpo: altezza e larghezza, tagli (code e tratto ripetuto), margini del contenuto (`body.content.*`), distanze dalla testa (`offsetX/Y`, `along`, `across`), spazio extra del contenuto dalla parte della testa (`paddingLeft`) e **posizioni** X/Y di frecce, «+», ricerca e X. Le icone seguono da sole (percentuale dell'altezza utile del corpo).
- **Restano 1:1**: le dimensioni di frecce, «+», campo di ricerca e X, i margini interni del campo di ricerca, i testi, `files.padding`, gli spazi e i caratteri delle cartelle (valori in unità).
- Le distanze del corpo sono ora in **pixel del corpo** (con tutto a 1 nulla cambia); ridimensionando la testa il corpo non si sposta.
- Editor, scheda Testa: tre cursori con numero (Scala, Scala della testa, Scala del corpo); a 1 la chiave sparisce dal json. L'anteprima di composizione lavora in pixel del corpo: testa e pulsanti vengono adattati (`ComposePreview.Pose.BodyScale`).
- Compila nel controllo C# (0 errori), **non provato su Windows**.

## Scala della sola testa (23/12)
- Nuova chiave `head.scale` in `skin.json` (moltiplicatore, predefinito 1, ammesso 0,05–5): la dimensione della testa è `pixel × scale × head.scale`. Corpo, frecce, «+», ricerca e tutte le distanze restano come prima (servono quando l'immagine della testa è più grande o più piccola del solito).
- Le distanze del corpo (`offsetX/Y`, `along`, `across`) restano in unità della skin, non in pixel della testa: cambiando `head.scale` la testa si ridimensiona dal suo angolo alto-sinistro e il corpo non si sposta; se serve si ritocca trascinando il corpo.
- Editor, scheda Testa: cursore «Scala della testa» sotto «Scala» (0,05–5). L'anteprima di composizione la rispecchia a ogni modifica (`ComposePreview.Pose.HeadScale`); anche il «misura reale» usa `Skin.HeadW/H`.
- Compila nel controllo C# (0 errori), **non provato su Windows**.

## Launcher «Pet» (23/12)
- Terzo tipo di launcher, **nascosto**: compare nella scelta del tipo di «Nuovo…» solo dopo aver premuto **Ctrl+Maiusc+E** nelle Impostazioni (come l'editor; un avviso conferma lo sblocco la prima volta; chiave `general.petUnlocked` nel config, inclusa nel backup). Idea e decisioni: [PET.md](../PET.md).
- Il Pet non ha icone, pulsanti, ricerca né scorrimento e non accetta file: si apre e si chiude (stessa animazione di larghezza) mostrando un'immagine **1:1**. Tutte le direzioni come i launcher di file (destra/sinistra; verticale giù/su).
- Config: `type: "pet"` (versione 3 invariata; `items` sempre vuoto; una versione vecchia lo leggerebbe come `files`).
- Skin: blocco opzionale `pet` (`file`, `drawn`) in `skin.json` e nei blocchi `left`/`down`/`up` (un `pet.png` per verso, come il corpo). **Senza immagine** (oggi, nessuna skin le ha) si usa il **corpo intero così com'è**, con le distanze dalla testa già nella skin. `SkinService`: `SkinPet`, `Skin.PetImage`.
- Codice: `BarWindow` ha una modalità Pet (`Pet`, `ComputePetLayout`, `ComposePet`: niente striscia, frecce, «+», ricerca, drop). Impostazioni: per il Pet niente ricerca/icone/elementi (nota al posto della colonna); orientamento libero.
- Compila nel controllo C# (0 errori), **non provato su Windows**.

## Sviluppo: la skin modificata nell'editor si vedeva ancora vecchia dopo il riavvio (23/12)
- Causa: `SkinService.ReadEmbedded` leggeva sempre lo `skin.json` dalle risorse compilate (`Meowly.g.resources`), mentre l'editor salva in `assets/skin/<nome>/skin.json`, fuori dal progetto. Con `run.cmd` (`dotnet run`) la build incrementale non sempre rigenera la risorsa quando cambia solo un file collegato da fuori cartella, e quindi l'app ripartiva con il json vecchio.
- Correzione: se l'eseguibile gira dentro il repository (risalendo dalla cartella dell'exe si trova `assets/skin/<id>/skin.json` con accanto `Meowly.sln`) lo `skin.json` su disco ha la precedenza su quello incorporato (`SkinService.FindDevSkinFile`; json illeggibile: si ripiega sull'incorporato). Le installazioni normali non hanno `Meowly.sln` e usano solo le skin incorporate. Le immagini restano quelle incorporate (non cambiano con l'editor).
- Compilazione C# non verificata in questa sessione, **non provato su Windows**.

## Cartelle solo orizzontali; tipo del launcher fisso (23/12)
- Decisione di Alessandro: i launcher di **cartelle** si aprono solo in orizzontale; il verticale resta per i launcher di **file**.
- Impostazioni → Launcher: il combo Orientamento è disabilitato (su «Orizzontale») per le cartelle, con un suggerimento localizzato (it/en, chiave `set.orientFoldersNote`). I launcher di cartelle già salvati come verticali tornano orizzontali al caricamento (`ConfigService`); `LauncherHost.IsVertical` e `BarWindow._vert` ignorano il verticale per le cartelle.
- Rimosso `BarWindow.BuildFoldersVertical` (layout a una colonna) e, dall'editor skin, il controllo «spazio per i nomi in verticale» e il campo «Solo verticale: altezza riga». **Nessuna chiave di skin.json è stata tolta**: `folders.itemHeight` resta nel modello (ignorata) e nei file; da decidere se toglierla.
- Verificato nel codice: il tipo del launcher si imposta solo alla creazione e non c'è modo di cambiarlo (Impostazioni, import, backup). Detto esplicitamente in guida utente (it/en) e ARCHITETTURA.
- Documenti aggiornati: GUIDA_UTENTE (it/en), SKINS, ARCHITETTURA, STATO, TODO. Controllato solo con la compilazione C#; **non provato su Windows**.

## X della ricerca sempre visibile (23/12)
- La X compariva solo con del testo nel campo; a campo vuoto (come negli screenshot) non si vedeva, mentre nell'editor è sempre disegnata. Ora con la ricerca attiva la X è sempre visibile (`BarWindow.UpdateSearchVisibility` e `TextChanged`); a campo vuoto il clic dà solo il fuoco al campo. Aggiunto anche `Panel.ZIndex` alla X per sicurezza. Posizione e dimensioni invece erano corrette (stesse formule del campo, dentro l'overlay non ritagliato). Compilazione non verificata qui; non provato su Windows.

## Ricerca nelle skin Corgy, Capy, Tricy, Mukky (23/12)
- Queste quattro skin non avevano il blocco `search` nello `skin.json`: senza immagine del campo la skin non ha la ricerca, quindi campo e X non comparivano. Aggiunto il blocco `search` (campo, X, `fontSize`, `paddingLeft`, `paddingRight`) e i blocchi `search` di `left`, `down`, `up`, con i valori di Meow come punto di partenza; copiate nelle cartelle delle skin le 8 immagini segnaposto `[left_|down_|up_]search_field.png` / `search_clear.png` (una skin carica le immagini solo dalla propria cartella, non c'è ripiego su `default`). Nessun altro valore toccato. **x/y/padding e disegni sono di partenza: da ritoccare nell'editor per ogni skin.** Nel codice la X compare solo con testo nel campo (`BarWindow.TextChanged`/`UpdateSearchVisibility`); nessun codice C# cambiato. Non provato su Windows.

## Copia ▾ tra versi: scostamenti del corpo convertiti (23/12)
- Verifica della regola dello specchio: lo stesso numero dà lo stesso disegno speculare per `body.offsetX/offsetY` ↔ `offsetXLeft/offsetYLeft`, `content`, `paddingLeft`, pulsante «+», campo di ricerca e X (eccezioni volute: ordine delle frecce se il verso sinistro non ha le loro x/y, ordine di icone e colonne).
- Difetto corretto: copiando dal verso sinistro verso un altro, `offsetXLeft/offsetYLeft` finivano nel verso di arrivo con un nome che lì non vale e `offsetX/offsetY` restavano 0. Ora `SkinEditorWindow.ConvertOffsets` converte il nome nella copia (da e verso il verso sinistro). Regola descritta in SKINS.md.
- Controllato solo con la compilazione del codice C#; **non provato su Windows**.

## Documentazione allineata e esito delle prove (22/12, notte)
- Riletti e aggiornati README, docs/*, `docs/en/USER_GUIDE.md`, STATO e TODO. Guida italiana e inglese hanno le stesse sezioni e lo stesso contenuto; aggiunta a entrambe una riga in «Problemi comuni» sull'avviso «editore sconosciuto» (exe non ancora firmato con certificato di distribuzione).
- ARCHITETTURA: SettingsWindow descritta con cinque schede (Launcher, Skin, Applicazione, Dati e backup, «?»); nuova sezione «Pubblicazione e firma dell'exe»; struttura aggiornata con `publish.cmd`, `tools/` e `docs/en/`. docs/README: nuova riga per compilare, pubblicare e firmare.
- **Provato da Alessandro su Windows (ok):** scheda «?» e manuale, scheda Applicazione, notifiche dell'editor e «Problemi (n)», colonne della scheda Launcher, lampeggio della barra, Ctrl+Maiusc+E. **Ancora da provare:** firma dell'exe, campo Nome, Copia ▾ tra versi, import di skin. Le dizioni «non provato su Windows» nelle voci qui sotto sono quelle del momento in cui furono scritte.
- Nessuna modifica al codice.

## Opzione `sign` in publish.cmd (22/12)
- `publish.cmd sign` (anche `publish.cmd small sign`, ordine libero) pubblica e poi firma `publish\Meowly.exe` con **signtool** (SHA256, `/d "Meowly"`), quindi lancia `signtool verify /pa`. Argomenti sconosciuti o pubblicazione fallita fermano lo script con un messaggio.
- Il certificato si indica con l'**impronta (thumbprint)**: variabile d'ambiente `MEOWLY_SIGN_THUMBPRINT` oppure prima riga di `tools\sign.local.txt` (aggiunto a `.gitignore`). Marca temporale facoltativa con `MEOWLY_SIGN_TIMESTAMP` (es. `http://timestamp.digicert.com`, usa `/tr` + `/td SHA256`).
- Se `signtool` non è nel PATH lo cerca in `Program Files (x86)\Windows Kits\10\bin\...\x64`; se non c'è, errore chiaro (installare il Windows SDK o usare il Developer Command Prompt). Messaggio chiaro anche se manca l'impronta. Nell'intestazione di `publish.cmd` ci sono i commenti per adattarlo a un certificato vero (file .pfx, Trusted Signing di Azure, token USB).
- Nuovo `tools\make_dev_cert.ps1`: crea (o riusa) il certificato autofirmato `CN=Meowly Dev` in CurrentUser\My (RSA 3072, SHA256, 3 anni), stampa l'impronta; `-Save` la scrive in `tools\sign.local.txt`; `-Trust` (PowerShell come amministratore) lo importa in Radice attendibile ed Editori attendibili. Le istruzioni manuali (certmgr/certlm) sono nell'intestazione dello script.
- Aggiornato il README (sezione «Signing the exe»). **Non provato su Windows** (né lo script né la firma).

## Rimossa la cartella docs/specs (22/12)
- Eliminata `docs/specs/` (specifiche iniziali e immagini di lavoro, non usate dal codice). Tolti i link da README e docs/README.

## Rimossa la cartella docs/samples (22/12)
- Eliminata `docs/samples/` (conteneva file di import con dati personali). Aggiornati i riferimenti in README, docs/README, ARCHITETTURA, GUIDA_UTENTE e USER_GUIDE. Se i file erano già committati restano nella storia di git.

## Scheda Generali → «Applicazione», tema sotto lingua (22/12)
- La scheda **Generali** si chiama ora **Applicazione** / *Application* (contiene avvio, tray, scorrimento, divisori: impostazioni dell'app intera). In essa **Tema** sta di nuovo sotto **Lingua** (non più affiancati). Aggiornate le guide. Non provato su Windows.

## Scheda «?» e manuale utente nell'app (22/12)
- **Impostazioni → Generali**: tolta la sezione Informazioni e il suo pulsante. Nuova ultima scheda **«?»** con il contenuto della vecchia finestra Informazioni (logo, versione, crediti, link) e, più in basso, il pulsante **«Leggi il manuale utente» / «Read the user manual»**. La voce «Informazioni su Meowly» del menu (tasto destro sulla testina e tray) apre ora la scheda «?». La finestra `AboutDialog` è stata sostituita da `AboutPanel`.
- **Finestra del manuale** (`ManualWindow`): a sinistra l'**indice** (titoli di livello 1-3, un clic salta alla sezione; larghezza ricordata), a destra il testo. Disegnato da `MarkdownRenderer` (nuovo, nessuna dipendenza): titoli, paragrafi, elenchi (anche annidati), grassetto, corsivo, `codice`, blocchi di codice, citazioni, linea, tabelle semplici, link http(s) e interni (`#ancora`). I colori seguono il tema. Cambiando lingua con il manuale aperto si rilegge subito.
- **Incorporato nell'exe** (`EmbeddedResource` in `Meowly.csproj`): `docs/GUIDA_UTENTE.md` → `Manual.it.md`, `docs/en/USER_GUIDE.md` → `Manual.en.md`. Si mostra la lingua dell'app; se mancasse la traduzione si vede l'italiano con un avviso. Per una nuova lingua: `docs/<lingua>/USER_GUIDE.md`, una riga nel csproj, il codice in `Loc.Languages`.
- **Guida utente in inglese** (`docs/en/USER_GUIDE.md`, l'inglese è la lingua predefinita dell'app): traduzione completa della guida; l'editor skin non vi è descritto. La standby delle traduzioni riguarda solo l'editor e ciò che gli è collegato. README principale in inglese.
- Compilazione C# verificata (0 errori); XAML/risorse e finestra **non provati su Windows**.

## Editor skin: campo Nome, nomi unici e max 64 caratteri (22/12)
- **Editor**: sotto Skin/Verso c'è il campo **Nome** (solo il campo `name` dello skin.json, mai la cartella/id). Massimo 64 caratteri (anche incollando: il testo viene troncato e compare un avviso), non vuoto, **unico** tra tutte le skin incorporate e importate, senza distinguere maiuscole/minuscole. Si applica con Invio o uscendo dal campo; se non è valido NON si applica: scheda rossa nelle notifiche e il campo torna all'ultimo nome valido. L'elenco Skin in alto si aggiorna col nome nuovo. «Salva su skin.json» rifiuta un nome non valido; «Problemi (n)» segnala nome vuoto, lungo o duplicato.
- **Importazione**: il nome mostrato viene adattato invece di fallire (tagliato a 64, « 2», « 3»… se già usato anche da una skin incorporata) con messaggio chiaro; stessa regola quando un tema viene ripristinato dal backup o dalla cartella `themes` (in memoria, il file non viene toccato). Nessun tema importato può più rubare il nome a un'altra skin.
- **Cartelle/id unici**: già garantito (import e backup aggiungono `-2`, `-3`… se l'id esiste); non c'è un «salva con nome» che crei cartelle nuove.
- **Skin incorporate**: l'editor le modifica come prima: il nuovo nome va nello `skin.json` su disco (`assets/skin/<id>`, o dove chiede «Salva»); l'exe lo riceve alla prossima compilazione. Nomi attuali (Meow, Capy, Corgy, Mukky, Tricy): nessun duplicato.
- «Salva su skin.json» su un tema importato aggiorna anche il json tenuto in memoria (prima restava quello vecchio fino al riavvio, e un nuovo caricamento nell'editor faceva tornare il vecchio nome).
- Compilazione C# verificata (0 errori); **non provato su Windows**.

## Scorciatoia editor skin: Ctrl+Maiusc+E (22/12)
- La scorciatoia (nascosta, dalle Impostazioni) che apre l'editor dei parametri skin passa da Ctrl+Maiusc+T a **Ctrl+Maiusc+E** (E come Editor). Non c'erano altre scorciatoie da tastiera globali in conflitto: nell'app esistono solo Esc/Invio nel campo di ricerca e frecce/Maiusc/Ctrl nelle anteprime e nei campi numerici.
- Aggiornati codice, GUIDA/README/SKINS/ARCHITETTURA/STATO/TODO. Non provato su Windows (non compilato qui).

## Scheda Skin: campo di ricerca non più tagliato nell'anteprima (22/12)
- **Problema**: nell'anteprima il campo di ricerca (immagine 560 px) appariva senza il bordo destro arrotondato. Non era l'immagine della skin (integra), ma il `WrapPanel` delle icone a lato della testa, limitato a `MaxWidth = 420`: tagliava ciò che era più largo.
- **Ora**: il limite è `max(420, immagine più larga + 8)`, così nessuna icona viene tagliata; il `Viewbox` continua a scalare tutto in blocco.
- Non provato su Windows (modifica C# semplice, non compilata qui).

## Corpo barra: righe verticali sulla skin molto ridotta (23/12, terza correzione)
- **Causa trovata** (nella skin «tatty», `scale` 0,225): ogni pezzo del corpo veniva ridimensionato **da solo** e il filtro di ridimensionamento mescola i pixel di bordo con il trasparente, quindi a ogni giunzione (e a ogni ripetizione del tratto, ogni ~140 px) restava una riga più chiara/scura. Il PNG di tatty è pulito: le colonne ai tagli (410/411 e 1028–1030) sono continue in colore e trasparenza, quindi nessuna modifica alla grafica è necessaria.
- **Correzione** (`BarWindow.ComposeBody`): la striscia intera (coda sx + tratto a specchio + coda dx) si monta prima **alla risoluzione originale copiando i pixel**, poi si scala **una volta sola** alla larghezza in pixel del dispositivo. I bordi dei pezzi non vengono più filtrati.
- Nota su tatty: `tileTo` (1030) supera di 2 px l'inizio della coda (1493−465 = 1028); non causa la riga, ma conviene portarlo a 1028 nell'editor.
- Compilazione C# verificata (BarWindow), non provato su Windows.

## Corpo barra: un'unica bitmap, niente giunzioni (23/12, seconda correzione)
- **La prima correzione (sovrapposizione di 1 px) non bastava**: la righetta restava. Il corpo non è più fatto di tre elementi affiancati (coda sx, tratto ripetuto con `ImageBrush`, coda dx) ma di **una sola bitmap** composta in memoria a pixel interi del dispositivo (`BarWindow.ComposeBody`, `RenderTargetBitmap`): code ai bordi, tratto ripetuto a specchio in mezzo (che passa 1 px sotto le code), larghezza del corpo arrotondata per eccesso al pixel. La bitmap si mostra senza ricampionamento (`NearestNeighbor`), anche ruotata di 90° o specchiata. Si ricompone se cambiano skin, larghezza, verso o DPI del monitor.
- **Diagnostica**: avviando l'app con la variabile d'ambiente `MEOWLY_SEAM_DEBUG=1` dietro il corpo compare uno sfondo **magenta**: se la riga è magenta è un buco nel corpo; se resta del colore del corpo è nel PNG (pixel semitrasparenti ai bordi) o tra testa e corpo (due finestre separate).
- Compilazione C# non verificata per questa modifica, non provato su Windows.

## Corpo barra: niente più righetta verticale alle giunzioni (23/12)
- **Problema**: a volte compariva una riga sottile verticale nel corpo (vicino alla testa), dove si incontrano coda sinistra, tratto ripetuto e coda destra: con scala non intera o DPI diversi i bordi cadevano su mezzi pixel e restava un filo di trasparenza.
- **Correzione** (`BarWindow`): il tratto ripetuto passa **1 px sotto le code** (disegnate sopra), quindi non resta mai un buco; larghezza del tratto arrotondata al pixel; `SnapsToDevicePixels` e `EdgeMode=Aliased` su code, tratto e corpo. Vale per tutti e quattro i versi (la rotazione è applicata al corpo già composto). L'anteprima dell'editor usa l'immagine intera del corpo (nessuna giunzione), quindi non è coinvolta.
- Compilazione C# verificata; non provato su Windows.

## Skin: «(default)» e skin di prova (23/12)
- **«(default)»**: nell'elenco della scheda Skin, nelle combo (Launcher ed editor) e nel titolo del dettaglio, la skin predefinita (id `default`, quella dei nuovi launcher e di ripiego) ha «(default)» dopo il suo nome (il `name` dello skin.json, es. «Meow (default)»). Localizzato it/en.
- **`"test": true`** (chiave opzionale di skin.json): marca una skin di prova anche se sta in `assets/skin` (quindi incorporata). Compare con «(prova)» / «(test)» e con «di prova (non base)» invece di «incorporata». Per il resto come le incorporate: non si rimuove dall'app (si toglie cancellando la cartella e ricompilando). Nessuna altra chiave toccata.
- Compilazione C# verificata; non provato su Windows.

## Scheda Skin: anteprime scalate in blocco (22/12)
- **Problema**: dopo il passaggio alle immagini a scala 1:1 (testa, corpo, frecce, add, ricerca) l'anteprima risultava enorme.
- **Ora**: tutta l'area anteprima (testa con gli elementi a lato e corpo) sta in un `Viewbox` che la riduce con **un unico fattore** (mai ingrandisce), altezza massima 220 px: le proporzioni relative tra le immagini restano quelle reali. Niente scroll orizzontale: se il pannello è stretto l'anteprima si rimpicciolisce ancora.
- Da provare su Windows (non verificato qui: solo compilazione C#).

## Scheda Launcher: colonne con limiti, pulsanti elementi su due righe (22/12)
- **Problema**: allargando le prime due colonne (elenco launcher, impostazioni) la terza, quella degli elementi con i pulsanti in basso, veniva schiacciata fino a sparire.
- **Ora**: la colonna elementi ha minimo **420 px**; l'elenco launcher ha tetto **390 px** e le impostazioni **690 px** (misure di riferimento: finestra ~1550 px = 390 + 690 + 420). Il tetto effettivo si abbassa se la finestra è stretta, così la terza colonna ha sempre il suo spazio (divisori compresi: il trascinamento si ferma al limite).
- **Correzione all'avvio e al ridimensionamento**: larghezze ricordate (`panelWidths`) o finestra salvata fuori dai limiti vengono riportate dentro; la larghezza minima della finestra delle Impostazioni sale da 860 a 980 px (la finestra salvata più stretta viene allargata).
- **Proporzioni**: nel codice c'è lo scalamento proporzionale delle colonne regolate a mano, ma alla prova di Alessandro (22/12) riducendo la finestra si restringe solo la terza colonna. Per ora si lascia così; da rivalutare (vedi TODO).
- **Pulsanti elementi**: due righe fisse: sopra l'aggiunta (file: «Aggiungi file» e «Aggiungi separatore»; cartelle: «Aggiungi cartella…» e «Aggiungi contenuto cartella…»), sotto «Modifica…», «Elimina…» e le frecce; se manca spazio ogni riga va a capo.
- Compilazione C# verificata (0 errori); layout non provato su Windows.

## Impostazioni: Generali a due colonne, anteprima skin completa (22/12)
- **Generali**: lingua e tema ora sono affiancati (etichetta sopra, combo sotto). Il resto è su due colonne: a sinistra lingua/tema, comportamento e Informazioni (fa da jolly per bilanciare), a destra scorrimento e divisori. Le colonne hanno larghezza minima; se la finestra è stretta compare la barra di scorrimento.
- **Skin**: l'anteprima mostra testa e corpo a grandezza reale (prima erano rimpiccioliti) e, a lato della testa sopra la barra, le icone freccia sinistra/destra, «add», il campo di ricerca e il pulsante di cancellazione, se la skin li ha. Se l'anteprima è più larga del pannello compare la barra di scorrimento orizzontale.
- Compilazione C# verificata; XAML/aspetto non provati su Windows.

## Importazione skin più robusta (22/12)
- **Prima**: il nome della cartella o dello zip (non il campo `name`) diventava l'id; se coincideva con una skin incorporata (default, capy, corgy, tricy, mukky…) l'import era rifiutato con «coincide con una skin incorporata». Zip con i file nella radice o in una sola cartella andavano; una cartella madre (con la skin in una sottocartella) no.
- **Ora**: nessun rifiuto per il nome: la skin prende `nome-2`, `nome-3`… e un messaggio lo dice (le skin incorporate non si sovrascrivono mai). `ReadSource` accetta anche una cartella madre con una sola sottocartella-skin (le cartelle che iniziano per `_` o `.` si ignorano). Errori chiari e tradotti (`skin.err.*`): nessun skin.json (zip/cartella), zip non valido, skin.json non valido col dettaglio, file mancanti nominati. Lo zip viene sempre chiuso. Non provato su Windows.

## Editor skin: notifiche e «Problemi» (22/12)
- Schede di notifica in alto a destra con bordo verde (fatto), giallo (avviso) o rosso (errore) e ✕: verde e giallo spariscono dopo circa 5 s, il rosso resta. Messaggi uguali si rinnovano invece di raddoppiare; l'errore «Valore non valido» sparisce quando il valore torna valido.
- Il controllo di completezza è ora un pulsante accanto a «Copia ▾»: «✓ Skin completa» o «⚠ Problemi (n)»; l'elenco porta alla sezione e al verso da sistemare.
- Documentato qui anche il pulsante **Copia ▾** (copia/prendi tutto un verso). Non provato su Windows.

## Lampeggio dell'intera barra (22/12)
- Quando la testa lampeggia (Localizza, cambio launcher nelle Impostazioni) e la barra è aperta, lampeggia tutta la barra in sincrono: `BarWindow.Flash()` chiamata da `AnchorWindow.Flash()`. Non provato su Windows.

## Miniatura della testa nelle combo skin (22/12)
- Nelle combo di scelta skin (Impostazioni → launcher, editor skin) prima del nome compare una piccola miniatura (22 px) della testa della skin. Helper `Ui.FillSkinCombo`. Non provato su Windows.

## Script di build e avvio (22/12)
- Nuovi `build.cmd` (Release, `debug`, `clean`) e `run.cmd` (Debug, `release`, `exe` / `exe debug` per avviare l'exe già compilato), nello stile di `publish.cmd`. README aggiornato. Non provati su Windows.

## Fase 1 (M1) — Scheletro, modelli, persistenza
- Solution `Meowly.sln` e `src/Meowly/Meowly.csproj` (.NET 8 WPF + WinForms, CommunityToolkit.Mvvm, asset come `Resource`).
- Modelli: `AppConfig`, `ThemeConfig` (Anchor/Bar/Item), `GroupModel`, `LauncherItemModel`.
- `ConfigService`: load/save atomico, export/import con validazione e backup, reset.
- `StartupService` (chiave Run di HKCU) e `TrayService` (NotifyIcon + menu).

## Fase 2 (M2) — Ancora, barra slide-out, lancio
- `AnchorWindow`: modalità solo immagine / forma, dimensione selezionabile, click vs drag, posizione salvata, sempre sopra la barra.
- `BarWindow`: esce da sotto il bottone solo in larghezza (senza fade), parte iniziale vuota, altezza automatica o forzata.
- `LaunchService` e `ShortcutService`: .exe, .lnk (risolti), cartelle in Explorer.

## Fase 3 (M3) — Gruppi, icone, drag & drop
- `IconExtractorService`: icone fino a 128 px da exe/lnk/cartelle con cache PNG.
- Gruppi accordion orizzontali con header uniformi, ellissi + tooltip, tasto "+".
- Drag & drop da Explorer e interno; menu contestuali; `ConfirmDialog` ("Sei sicuro?"), `EditItemDialog`, `EditGroupDialog`, `AboutDialog` (logo Atlas).

## Fase 4 (M4) — Impostazioni e tema
- `SettingsWindow` a 4 schede; tema live per ancora, barra (gradiente, opacità, bordo, ombra, padding, altezza forzata), icone (dimensione, spaziatura), font e colore etichette.

## Fase 5 (M5) — Polish e rilascio
- Manifest DPI PerMonitorV2, limite al monitor corrente con scorrimento orizzontale, badge rosso sui percorsi non trovati.
- `publish.cmd`, `README.md`, guida utente e documentazione di architettura.

## Formato unico
- Deciso: formato JSON della spec + `runAsAdmin` (anche nel dialogo di modifica), percorsi `shell:` accettati. Nessun convertitore nell'app: l'elenco dell'utente è stato migrato una sola volta in un file di import (poi rimosso dal repository).

## Correzioni
- La barra non viene più portata sopra l'ancora quando si clicca un'icona (finestra non attivabile). Nota: `Esc` non chiude più la barra.
- Posizione e dimensione della finestra Impostazioni ricordate tra le aperture.

- Import JSON: scelta Accoda / Sostituisci + conferma; backup sempre.

## v2 — Launcher multipli, skin grafica, lingua
- **Launcher multipli**: ogni icona + barra ha nome, posizione salvata, gruppi e skin propri. Configurazione `version: 2` (`launchers[]`); il tema personalizzabile è stato rimosso.
- **Skin**: testa + corpo della barra (inizio, centro ripetuto a specchio, coda) da `head.png`/`body.png`/`skin.json`; scala in unità indipendenti dai pixel (segue il DPI); animazione "di coda"; altezza fissa. Skin di partenza: Unicorn Cat. Guida in `docs/SKINS.md`.
- **Lingua** italiano/inglese: automatica da Windows (altrimenti inglese), cambio live dalle impostazioni.
- **Selezione multipla** nella barra (Ctrl/Maiusc) con trascinamento, spostamento ed eliminazione di più icone.
- Import: Accoda/Sostituisci sui launcher; esempio reale (poi rimosso dal repository, vedi 22/12).

## v2.1 — Posizionamento icone
- Posizioni in pixel fisici e clamp continuo all'area di lavoro del monitor (durante il drag, al caricamento, al cambio di schermo/DPI).
- Disposizione automatica: icone mai sovrapposte (prima, dopo un import in coda, i launcher finivano uno sopra l'altro agli stessi bordi).

- Skin default: scostamenti testa/corpo ricalibrati sul riferimento dell'utente (offsetX 240, offsetY 170); il corpo non finisce sotto la barra delle applicazioni.
- Import da riga di comando: `--import file.json [--append]`.

- Impostazioni → Launcher: monitor e posizione X/Y di ogni launcher (si aggiornano anche trascinando l'icona), «Individua» e «Individua tutti» (lampeggio).

- Z-order garantito: la barra non può più finire sopra la testa (hook su cambio di z-order) e le teste stanno sopra tutte le barre. Skin: `offsetY` 140.

## Da verificare su Windows
Build completa v2, aspetto reale della skin (offset testa/corpo e margini icone in `skin.json`), z-order testa/barra, drag & drop e selezione multipla, icone reali.


## v2.2
- Programmi e collegamenti: solo icona più grande, nome nel tooltip (ritardo 120 ms). Cartelle: nome scritto dentro l'icona. Icone più vicine.
- Rimossa l'opzione "mostra etichette"; i parametri sono nella skin (`item.*`).

## v2.3
- Apertura a sinistra quando l'icona è nella metà destra del monitor (corpo specchiato, `offsetXLeft/offsetYLeft` opzionali nella skin).
- Trascinando l'icona a barra aperta, al rilascio lato e posizione si aggiornano; se la barra non ci sta più si chiude.
- Corretto lo scarto barra/icona su monitor con DPI diversi: la barra è posizionata in pixel fisici rispetto all'icona, che comanda.
- Corretto il collegamento mancante che teneva la barra sotto la testa.

## v2.4
- Opzione Generali "Launcher sempre in primo piano": sopra qualsiasi finestra, e tra loro nell'ordine della lista (il primo è il più in alto).
- Nelle Impostazioni i launcher sono una lista (non più una combo) con ▲/▼ per riordinarli.

## v2.5
- Tema dell'interfaccia: Come il sistema / Chiaro / Scuro (Generali → Tema), cambio immediato. Stili propri per finestre, pulsanti, caselle, liste, albero, schede, scrollbar, menu e tooltip (`Themes/Controls.xaml`, `Services/ThemeService.cs`); barra del titolo scura e menu della tray inclusi. Restano di sistema i dialoghi nativi (Apri/Salva, selettore colore).

## v3.0
- **Launcher per tipo**: *File* (solo icone, il più grandi possibile; opzioni per launcher: dimensione % e spazio) e *Cartelle* (colonne da 2 righe con icona e nome troncato). Un launcher accetta solo il proprio tipo. Aggiunta del *contenuto* di una cartella (primo livello).
- **Via i gruppi** (configurazione v3; le v2 si aggiornano da sole).
- **Scroll senza barra di sistema**: frecce grafiche solo se servono (attenuate a fine corsa); "+" grafico senza etichetta.
- **Skin riordinata**: `files`, `folders`, `separators`, `scroll`, `add`; rimossi `iconSize/width/appIconSize/appWidth/gap/labelPosition`.
- Separatori orizzontali/verticali configurabili nella skin.
- Logo Meowly (naming.png) senza arrotondamenti.
- Robustezza: errori all'avvio in messaggio + `crash.log`; secondo avvio avvisa la prima istanza.

## v3.0.1
- Corretto l'errore all'avvio sul tema ("oggetto in sola lettura"): i pennelli del tema ora si sostituiscono invece di essere modificati.
- Ogni launcher ha un nome mostrato al passaggio del mouse sull'icona; se è vuoto compare "Meowly" (il nome si può svuotare da Rinomina).
- Se l'avvio fallisce, l'app si chiude (prima poteva restare in vita senza finestre, impedendo i lanci successivi).

## v3.0.2
- Le skin si leggono da `assets/skin/<nome>/` (immagini e `skin.json`): modifichi lì e ricompili, niente copie in `src`.
- Skin default: icone più a sinistra (`content.left` 380), frecce più separate, nuove misure per frecce e "+".
- Skin default: icone ancora più a sinistra (`content.left` 300), frecce alla stessa altezza e più in basso, "+" più in alto.
- Scorrimento a scatti: le icone non vengono mai tagliate, la barra mostra un numero intero di icone e le frecce/rotella spostano di un'icona (o colonna) alla volta. `scroll.speed` sostituito da `scroll.repeatMs`.
- Scorrimento come quello di sistema ma a moduli: rotella = righe di Windows (di solito 3) per tacca, freccia = 1 modulo, tenuta premuta ripete; animazione breve (120 ms), sempre su multipli della larghezza di un'icona.
- Le skin vengono scoperte da sole: una nuova cartella in `assets/skin/<nome>/` con il suo `skin.json` compare nelle Impostazioni dopo la ricompilazione.
- Skin default: icone ancora più a sinistra (`content.left` 250); "+" centrato sulla prima icona; frecce affiancate con metà spazio, centrate sullo stesso punto.
- `files.paddingLeft` / `folders.paddingLeft`: spazio in più dalla testa per tipo di launcher (cartelle: 90). I pulsanti grafici si posizionano rispetto al centro della prima icona (x relativa), quindi seguono il layout.
- Con le Impostazioni aperte ogni icona mostra il suo numero (lo stesso della lista, quello selezionato è evidenziato) e lampeggia quando lo scegli. "Impostazioni" dal menu di un'icona o della sua barra apre direttamente le impostazioni di quel launcher.

- Skin Tricy/Corgy/Capy: punti di taglio del body (capLeft/capRight/tileFrom/tileTo) e content calcolati sulle immagini reali (prima avevano i valori della skin default e ripetevano zampe/coda).
- Finestra Informazioni: credito cambiato in "Un progetto di Atlantide Design" con link a https://github.com/atlantidezign/meowly (it/en).
- Fix crash al cambio lingua ("elemento già figlio logico di un altro"): la ricostruzione delle Impostazioni ora è differita e stacca prima i contenuti vecchi.
- Fix vero del crash al cambio lingua (dal crash.log): la scheda Launcher riusava due elementi (testo del tipo e pannello opzioni) tra una ricostruzione e l'altra; ora sono ricreati ogni volta.

## 1.0.0 — ultime modifiche prima dell'uscita
- Versione portata a **1.0.0** (progetto, finestra Informazioni, README).
- **Scorrimento e suggerimenti passano alle impostazioni generali**: ripetizione della freccia (`general.scrollRepeatMs`, 90), passi per scatto della rotellina (`general.wheelLines`, 0 = come Windows) e ritardo del suggerimento (`general.tooltipDelayMs`, 120) non sono più parametri di skin (`scroll.repeatMs`, `scroll.wheelLines`, `item.tooltipDelayMs`, ora ignorati) ma preferenze dell'utente in Impostazioni → Generali → «Scorrimento e suggerimenti», con cursori (mai caselle vuote); tolti dalla scheda Pulsanti dell'editor. Da provare su Windows.
- **Impostazioni**: la scheda «Dati JSON» (troppo tecnica) si chiama ora **«Dati e backup»** (in inglese «Data & backup»).
- **Editor, elenco sezioni riordinato**: ASPETTO (Immagini, Testa, Corpo, **Margini**: la ex scheda Contenuto, rinominata), POSIZIONI (Pulsanti, Ricerca), CONTENUTO (Testo, Linee), MODALITÀ (File, Cartelle). Da provare su Windows.
- **Impostazioni launcher, posizione**: X e Y su due righe con etichetta allineata a «Monitor» e pulsanti − / + (e frecce su/giù, Maiusc ×10) che spostano subito il launcher; pulsanti Applica/Centra/Individua più distanziati. Compila nel controllo C#, non provato su Windows.
- **Editor, parte «per verso» e parte «per tutti»**: in cima all'elenco compare il nome del verso scelto, in grigio corsivo; le sezioni fino alla riga dipendono dal verso. Sotto la riga c'è CONTENUTO (Testo, Linee e la nuova scheda **Modalità** con l'alone dei file e lo sfondo delle voci delle cartelle, con un titolo ciascuno): stile uguale per tutti i versi. Il gruppo «MODALITÀ» (File, Cartelle) si chiama ora **DISPOSIZIONE**, per non confondersi con la scheda. Compila nel controllo C#, non provato su Windows.
- **Impostazioni, posizione con limiti**: X e Y accettano solo cifre e restano dentro l'area di lavoro del monitor (da 0 a larghezza/altezza meno l'icona); invio, uscita dalla casella, + e − applicano, e il valore corretto viene riscritto. Casella vuota = posizione attuale. Le finestre di modifica elemento hanno solo testi, nessun numero. Compila nel controllo C#, non provato su Windows.
- **skin.json puliti**: tolte dalle 4 skin le vecchie chiavi ignorate `item.tooltipDelayMs`, `scroll.repeatMs`, `scroll.wheelLines`.
- **Editor, etichette coerenti**: «Freccia sinistra: X», «Campo: X», «Pulsante X: X» ecc.; in Ricerca il pulsante che cancella il testo si chiama «Pulsante X». Compila nel controllo C#, non provato su Windows.
- **Editor, spiegazioni**: ogni sezione (Corpo, Margini, Pulsanti, Ricerca, Testo, Linee, File, Cartelle) si apre con una spiegazione di max 2 righe, e ogni gruppo di campi ha una riga di spiegazione prima dei controlli (come già in Immagini). Compila nel controllo C#, non provato su Windows.
- **Alone (glow) attorno alle icone dei launcher di file**: blocco di skin `files.glow` (`enabled`, `color`, `size`, `alpha`; spento di default), disegnato con un'ombra senza spostamento. **Editor**: l'elenco a sinistra ha ora due gruppi separati, «Modalità file» (scheda File: misure delle icone, larghezza del separatore, alone) e «Modalità cartelle» (scheda Cartelle); la scheda Contenuto resta con i soli margini del corpo. Da provare su Windows.
- **Scheda «Skin» nelle Impostazioni** (per tutti gli utenti, non serve l'editor): elenco delle skin con anteprima, «Usa per il launcher», importa da cartella o zip (anche con drag&drop), **esporta in zip** (per scambiarle), rimuovi (solo importate, i launcher passano a `default`), apri cartella dei temi. La sezione «Importa» è stata tolta dall'editor. Compila nel controllo C#, non provato su Windows. Prossimo passo previsto: estensione `.meowskin`.
- **Temi importati persistenti**: l'import da cartella o zip copia il tema in `%APPDATA%\Meowly\themes\<nome>` e resta dopo il riavvio e nei backup; conferma per sovrascrivere un nome già importato, rifiuto dei nomi delle skin incorporate, pulsante «Rimuovi questo tema». «Salva su skin.json» aggiorna la copia. Da provare su Windows.
- **Sfondo delle voci nei launcher di cartelle**: nuovo blocco di skin `folders.background` (`enabled`, `color`, `alpha`; spento di default), disegnato dietro ogni voce (icona + nome), sotto le righette; nell'editor, sezione Cartelle. Ereditato per verso come gli altri campi. Da provare su Windows.
- **Editor, scheda Cartelle**: campi raggruppati per ciò su cui agiscono (disposizione, icona e nome, sfondo della voce) con linee orizzontali leggere tra i gruppi; nello sfondo prima la casella che attiva, poi colore e opacità. Da provare su Windows.
- **Editor, controlli sui valori**: ogni campo numerico ha minimo e massimo (gli stessi che applica il caricamento della skin): vale scrivendo, incollando e con i pulsanti +/−, le frecce della tastiera e Maiusc (×10); un valore fuori misura viene riportato al limite con un avviso. Le caselle non restano mai vuote: se manca il valore si vede quello di base del verso o il predefinito della skin, e una casella svuotata torna a quel valore. Un verso scrive un valore solo se lo cambi, così continua a ereditare dalla base. Da provare su Windows.
- **Editor, schede raggruppate**: anche Contenuto (margini del corpo / misure dei file), Pulsanti (una freccia, l'altra, «+», comportamento) e Ricerca (campo, X, margini del testo) hanno i campi raggruppati con linee leggere. «Testo, linee e colori» è diventata due schede, **Testo** (carattere, dimensioni, colori) e **Linee** (righe orizzontali e verticali, con l'interruttore per primo). Da provare su Windows.
- **Tabella degli elementi (Impostazioni)**: stile proprio piatto, senza gradienti, con i colori del tema chiaro/scuro (intestazione, righe con linea sottile, evidenziazione e passaggio del mouse come nelle altre liste), in `Themes/Controls.xaml`. Compila nel controllo C#, XAML non verificato su Windows.
- **Impostazioni, rifiniture**: pulsante «Informazioni su Meowly» di dimensione normale; etichette della colonna centrale più larghe (a capo solo per parole intere); elementi del launcher in tabella piatta (Nome, Tipo, Percorso) con bordi leggeri. Guida: nuova sezione che distingue divisori, separatori e righette. Da provare su Windows.
- **Pannelli**: documentazione allineata a Impostazioni (tre colonne) ed editor (elenco sezioni, pannello, anteprima).
- **Nomi**: nei launcher di cartelle il nome è sempre visibile, nei launcher di file ci sono solo le icone. Nessuna opzione per l'utente (l'opzione «Mostra i nomi» è stata tolta).
- **Verticale, nomi leggibili**: se il nome non sta su una riga va sempre a capo su due righe (anche dentro la parola, poi troncato con «…»; carattere un po' più piccolo e riga più alta), senza parametri né opzioni. Il controllo di completezza dell'editor avvisa quando lo spessore lascia ai nomi meno di 60 unità. Da provare su Windows.
- Documentazione riorganizzata: indice in `docs/README.md`, guida utente e guida per chi crea skin aggiornate, architettura aggiornata.

## Sviluppo 3.1 (confluito nella 1.0.0, da provare su Windows)
- **Cartelle con contenuto**: filtri di esclusione per estensione (`.ini;.db`) e per nome con `*` `?`, opzione "mostra nascosti e di sistema", ordinamento (nome / data / tipo). Si impostano da Modifica sull'elemento.
- **Collegamenti (.lnk)**: si lanciano dalla shell (rispettano finestra ridotta a icona, amministratore del collegamento...). Si risolve il bersaglio a mano solo con "come amministratore", argomenti o cartella di lavoro propri.
- **Separatori** nei launcher di file: nuovo elemento (`kind: separator`), aggiunto dal menu "+" o dalle Impostazioni, spostabile col trascinamento ed eliminabile dal menu. Skin: `files.separatorWidth`, la linea usa lo stile di `separators`.
- **Quattro versi di apertura** (3.1): da sinistra a destra (base), da destra a sinistra, dall'alto in basso, dal basso verso l'alto. Il verso lo decide la posizione della testa nel monitor (metà sinistra/destra per i launcher orizzontali, metà alta/bassa per quelli verticali; menu "Orientamento" per launcher). Ogni verso può avere immagini proprie (`left_*.png`, `down_*.png`, `up_*.png`, testa compresa) e un blocco di parametri proprio (`left`, `down`, `up` in skin.json); le immagini mancanti si ricavano da quelle base (specchiate o ruotate). Le cartelle in verticale hanno una sola colonna senza righe. Vedi SKINS.md.
- **Editor dei parametri skin** (strumento nascosto, Ctrl+Maiusc+E dalle Impostazioni): menu "Verso" per modificare i parametri di ciascun verso; effetto immediato, salva nello skin.json.
- Immagini dei versi **dichiarate nello skin.json** (`file` + `drawn` per head/body/frecce/+ in ogni verso, blocchi `left`/`down`/`up` presenti in tutte le skin con gli stessi file di base): niente più ricerca di `left_*`/`down_*`/`up_*`/`v_*` per nome. Specchio o rotazione secondo `drawn`. Le frecce usate a sinistra con `drawn: right` ora si specchiano.
- `head.drawn` facoltativo (la testa resta dritta se assente); documentate le frecce su/giù dedicate nei blocchi `down`/`up`.
- Pubblicazione: `publish.cmd` ora produce un UNICO `Meowly.exe` (autonomo, compresso, senza .pdb e senza dll nativi a parte); `publish.cmd small` la versione leggera che richiede .NET 8 Desktop Runtime. Versione 3.1.0.
- `default_icon.png` rinominata `author.png` (logo dell'autore: «Info su» e icona di ripiego dei file senza icona).
- Editor delle skin: la scheda «Linee e colori» diventa **Testo, linee e colori**: carattere e dimensioni dei testi (cartelle, ricerca), grassetto, colori e linee in un posto solo.
- Editor delle skin: linea sottile a destra dell'elenco delle sezioni (chiude la prima colonna).
- Divisori dei pannelli configurabili in Impostazioni → Generale («Divisori dei pannelli»): visibili sì/no (spenti restano trascinabili ma invisibili), larghezza 2–12, opacità, colore (vuoto = tema). Chiavi `general.dividerVisible/dividerThickness/dividerAlpha/dividerColor`.
- Larghezze delle colonne (Impostazioni e editor delle skin) e dimensione della finestra dell'editor **ricordate** nella configurazione (`general.panelWidths`, per app, non per skin: l'aspetto dell'interfaccia segue il tema chiaro/scuro, non la skin della barra). I divisori sono ora visibili (sottili, colore del tema).
- **Riorganizzazione**: l'editor delle skin ha ora tre colonne: elenco delle sezioni raggruppate (Aspetto: Immagini, Testa, Corpo · Contenuto: Contenuto, Cartelle, Ricerca, Pulsanti · Testo, linee e colori · Strumenti: Importa), pannello della sezione e anteprima sempre a fianco (composizione; i tagli nella sezione Corpo); i divisori tra le colonne si trascinano. Le Impostazioni, scheda Launcher, hanno tre colonne ridimensionabili: elenco dei launcher (con ▲ ▼, Nuovo, Rinomina, Elimina) · impostazioni del launcher · elementi. I pulsanti impilati ora hanno uno spazio tra loro.
- Editor delle skin, scheda Testa: l'elemento **selezionato** (corpo o pulsante) ha un riquadro giallo pieno e le **frecce** della tastiera lo spostano di 1 px (Maiusc = 10); **pan** trascinando lo sfondo (o col tasto centrale); zoom predefinito adattato a testa+corpo+pulsanti (non a tutto il piano), zoom con «−» «+» «1:1» e Ctrl+rotella intorno al centro della vista.
- Editor delle skin: **controllo di completezza** (banner verde/arancio con l'elenco di cosa manca): obbligatorie testa, corpo, due frecce, +, campo di ricerca e X; segnala anche nome mancante, file dichiarati ma assenti, tagli del corpo incoerenti. Righe rosse e ⚠ sulla scheda Immagini.
- Campo «Cerca…» della barra: la scritta è centrata in verticale e sparisce quando il campo ha il cursore.
- Editor delle skin: «Salva» applica anche la skin a tutti i launcher prima di scrivere il file.
- Editor delle skin: la finestra si può ridimensionare (800×880 all'apertura, minimo 640×560); le schede occupano lo spazio che resta, sopra le anteprime e i pulsanti.
- Editor delle skin: i pulsanti di importazione (cartella / zip) sono nella nuova scheda **Importa**, che ha anche un'area dove trascinare da Explorer la cartella o lo zip del tema.
- Editor delle skin: i colori si scelgono con il selettore (quadratino cliccabile + esadecimale), il carattere con un menu dei font base di Windows (un nome diverso scritto a mano nello skin.json resta in elenco); cambiando verso o skin si resta nella scheda in cui si era.
- Impostazioni launcher: i pulsanti Applica / Centra / Individua / Individua tutti vanno su una seconda riga (prima «Individua tutti» era tagliato); nuovo **Centra**: porta l'icona al centro dell'area di lavoro del monitor scelto.
- Icona dell'applicazione unica: `Assets/icon.png` (ex `shape.png`) è la sorgente; `tools/make_ico.py` ne ricava `meowly.ico` (exe, tray) e tutte le finestre usano la stessa icona (prima Impostazioni usava la testa della skin). Tolta `mascotte.png`, inutilizzata.
- Editor delle skin: nuova scheda **Testa** (anteprima di composizione con corpo trascinabile per tutti e 4 i versi, cursore della scala con misura reale e righello, valori numerici avanzati; tolte da «Corpo» scala e offset e la scheda «Posizione»); scheda **Immagini** con menu dei file realmente presenti (anche vuoto) e del «disegnata per»; pulsante **⟳** che rilegge json e immagini da disco svuotando i file non più presenti. Compila nel controllo C#, non provato su Windows.
- Skin default: aggiunte tutte le immagini segnaposto dei quattro versi (`left_*`, `down_*`, `up_*`: testa, corpo, due frecce, +), già specchiate/ruotate e dichiarate nello skin.json.
- Editor parametri: importazione di un tema da cartella o zip, solo in memoria (sparisce al riavvio).
- Editor parametri, scheda Corpo: anteprima del corpo con linee di taglio spostabili a scatti di 1 px (2 linee collegate o 4 separate), zoom (Adatta, +/−, 1:1, Ctrl+rotella), frecce da tastiera; sincronizzata coi campi numerici.
- Temi importati: «Salva» scrive nella cartella d'origine (import da cartella) oppure crea accanto allo zip la cartella `meowly_skin_<nome>` con skin.json e immagini.

## Backup e ripristino (3.2, da provare su Windows)
- Nuovo `Services/BackupService.cs`: **Impostazioni → Dati e backup → Backup e ripristino**. «Crea backup…» scrive un unico `.zip` con `manifest.json`, `config.json` (launcher, elementi, preferenze) e `themes/<id>/` (skin.json + png dei temi importati). «Ripristina backup…» (con «Sei sicuro?») sostituisce tutto, preferenze comprese, dopo aver salvato una copia `config.json.backup-<data>` della configurazione attuale.
- I temi ripristinati vanno in `%APPDATA%\Meowly\themes\<id>` e vengono ricaricati a ogni avvio (`SkinService.LoadUserThemes`, chiamato prima di leggere la configurazione): così uno skin importato e usato da un launcher non torna più a «default» al riavvio.
- Il ripristino accetta solo `config.json`, `skin.json` e `.png` nei percorsi attesi (niente percorsi fuori cartella), ignora i temi con l'id di una skin incorporata, controlla la configurazione prima di toccare qualsiasi file.
- `SkinService.ImportFrom` rifattorizzato (`ParseTheme`). Compila nel controllo C# (stub); non provato su Windows.

## Ricerca rapida (3.2, da provare su Windows)
- Campo di ricerca sopra la barra, dopo le frecce: filtra mentre si digita (nome o nome file; separatori nascosti), «Nessun risultato», Invio = avvia il primo, Esc = cancella, X per svuotare. La barra resta non attivabile salvo quando ci si clicca per scrivere (`Native.SetActivatable`); il filtro si azzera alla chiusura. In verticale il campo ruota con la barra.
- `skin.json`: nuovo blocco `search` (`field`, `clear`, `fontSize`, `paddingLeft`, `paddingRight`, `textColor`) con immagini e posizioni **per ogni verso** (blocchi `left`, `down`, `up`). Senza immagine del campo la skin non ha la ricerca. Skin `default`: 8 segnaposto `[left_|down_|up_]search_field.png` / `search_clear.png`.
- Opzione per launcher **«Ricerca rapida attiva»** (`searchEnabled`, predefinito sì) nella scheda Launcher.
- Editor skin: immagini «Ricerca: campo» e «Ricerca: X» nella scheda Immagini; nuova scheda **Ricerca** (X/Y, testo, margini); la composizione della scheda **Testa** mostra e permette di trascinare frecce, «+», campo e X per ogni verso (`x`/`y` nel blocco del verso).
- Frecce a sinistra: se il blocco `left` dà loro `x`/`y` ogni freccia si specchia da sola (`SkinDef.OwnArrowPositions`); altrimenti resta la regola storica (blocco specchiato insieme).

## Correzioni ricerca e robustezza (3.2)
- **Crash «'0' non è un valore valido per LineHeight»**: succedeva con skin senza immagine del campo (altezza 0). Ora le misure del campo si impostano solo se esiste.
- La ricerca è **sempre orizzontale con testo dritto** anche nelle barre verticali: campo e X non ruotano più (la barra controruota solo il loro posto); segnaposto `down_`/`up_` ridisegnati dritti, posizioni di default di lato alla barra. In `Skin.Get` in verticale le immagini della ricerca non si ruotano.
- Caricamento skin a prova di valori sbagliati: `Clean` (null/testo al posto di numeri) e `Sanitize` (intervalli sicuri per scala, margini, righe, dimensioni, ritardi, ricerca...); skin rovinata -> ripiego su `default` (non in modalità editor). Cap/tile del corpo protetti per immagini minuscole. Editor: campo numerico vuoto = predefinito (prima veniva ignorato se non opzionale), NaN/infinito rifiutati.
