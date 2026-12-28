# TODO

Cose decise o emerse da riprendere (aggiornato per la 1.0.0).

## PRIORITÀ (27/12)
- [ ] **Sistemare i tagli (body cut) di TUTTE le skin.** Le nuove skin hanno la geometria dei tagli copiata da una skin esistente: va ritoccata una per una nell'editor (scheda Corpo, anteprima tagli), nei quattro versi.
- [ ] **Pngquantizzare le immagini di tutte le skin** (dopo la sistemazione dei tagli) per ridurre il peso dell'exe (ora circa 200 MB).

## Da fare / da provare su Windows (riepilogo 27/12)
- [ ] Build pubblica con solo Base/Animals/Special (28/12): lanciare `publish.cmd`, controllare che lo script PowerShell stampi «70 skins included» e che l'exe mostri solo quelle; `publish-editor.cmd` deve avere tutte. Quando una skin è approvata: aggiungere la sua categoria (o la skin) alle pubbliche e rilanciare `python tools/gen_skins_table.py`.
- [ ] `folders.textScale` / `folders.spaceScale` (scheda Cartelle) e rimozione di `folders.itemHeight`.
- [ ] `head.scale` / `body.scale` in tutti i versi.
- [ ] Selezione multipla delle teste sul desktop (Ctrl+clic).
- [ ] Allineamento testa-corpo (AnchorWindow) e distanza minima tra le teste.
- [ ] Elementi mancanti (icona grigia), USB/rete assenti.
- [ ] Backup/ripristino, tema scuro, più monitor con DPI diversi.
- [ ] Documentazione: disclaimer no-profit nel README e docs pubblici in inglese: controllare che siano allineati.


## Elementi mancanti (24/12): da provare su Windows
- [ ] Rinominare/cancellare un file: icona grigia con segno, clic apre Modifica, tooltip, menu con Avvia disattivato; correggere il percorso → torna normale; rimettere il file e riaprire la barra / chiudere Impostazioni → torna normale.
- [ ] Unità USB scollegata e share di rete irraggiungibile: la barra si apre senza bloccarsi e l'aspetto si aggiorna dopo il controllo.

## Editor, scheda Corpo (23/12): da provare su Windows
- [ ] Anteprima tagli nella colonna centrale: maniglie ▼/▲ (trascinare dal triangolo e dalla linea), selezione con bordo bianco, testo centrato sotto, frecce ← → dopo ogni spostamento (fuoco), zoom/Adatta, rotella, pagina che non salta; a destra sempre la composizione.

## Ctrl+Maiusc+E sull'icona (23/12): provato da Alessandro, ok (shortcut e anteprima reale testa+corpo con righello); restano da provare più monitor e conflitto con altre app
- [ ] Mouse sull'icona + Ctrl+Maiusc+E apre Impostazioni (launcher selezionato) ed editor; combinazione libera quando il mouse esce; nessun conflitto con altre app; Pet sbloccato la prima volta.
- [ ] Anteprima reale testa+corpo nell'editor (scheda Testa): posizioni reciproche nei quattro versi.

## Scala del corpo (23/12): da provare su Windows
- [ ] Editor → Testa → cursori «Scala della testa» e «Scala del corpo»: anteprima sincronizzata (testa e pulsanti adattati), box numerico (0,05–5), tutti e quattro i versi, barra aperta con file e cartelle (icone, spazi, margini, posizione di frecce/+/ricerca), verticale, Pet.
- [ ] Idea: far scalare con `body.scale` anche i testi e gli spazi in unità delle cartelle (oggi restano fissi).

## Scala della sola testa (23/12): da provare su Windows
- [ ] Editor → Testa → cursore «Scala della testa»: anteprima sincronizzata, valori fuori limite, vuoto = 1, tutti e quattro i versi (la testa a sinistra/giù/su si ridimensiona dal suo angolo alto-sinistro: controllare il corpo), effetto sull'icona sul desktop e sulla barra aperta.

## Launcher «Pet» (23/12, [PET.md](PET.md)): implementato, da provare su Windows
- [ ] Verificare che l'editor skin conservi il blocco `pet` al salvataggio e, più avanti, aggiungere la scheda Pet.
- [ ] Il Pet è nascosto: non è descritto nella guida utente (decisione implicita); se diventa pubblico, descriverlo in it/en.
- [ ] Terzo tipo di launcher «Pet»: non è un launcher vero (niente icone/pulsanti/ricerca/scorrimento), mostra un'immagine 1:1 che si apre e si chiude. Per ora solo questo.
- [x] Decisione 23/12: tipo **da sbloccare con Ctrl+Maiusc+E** (come l'editor), poi compare nella combo del tipo. **Tutte le direzioni** (4 immagini `pet*.png`, per ora assenti: si usa il corpo così com'è con le distanze della skin).
- [ ] Valutare immagini dedicate per la skin (`pet.png`, `left_pet.png`; verticali solo se un giorno servono), con ripiego sul corpo minimo.
- [x] Decisione 24/12: **niente tamagotchi** né elementi collezionabili/acquistabili; il Pet serve a provare a mano le estensioni del corpo (maniglia, `launchers[].petLength`).
- [ ] Facoltativo: scheda «Pet» nell'editor delle skin.

## Esito delle prove su Windows (22/12, notte)
- [x] **Provati da Alessandro, ok:** scheda «?» e manuale in-app; scheda Applicazione (tema sotto lingua); notifiche dell'editor e pulsante «Problemi (n)»; colonne della scheda Launcher (resta da rivalutare il restringimento, vedi sotto); lampeggio dell'intera barra; Ctrl+Maiusc+E.

## Fatto nel v3.0 (da verificare su Windows)
- [x] Tipo di launcher: **File** (solo exe/collegamenti, solo icone, il sistema li apre) oppure **Cartelle** (solo cartelle). Un launcher accetta solo il proprio tipo; il resto viene rifiutato.
- [x] Via i gruppi: i launcher diventano una striscia piatta (la divisione si fa con più launcher).
- [x] Layout File: icone il più grandi possibile (percentuale dello spazio utile, definita dalla skin), opzioni per launcher: scala di riduzione e spaziatura minima.
- [x] Layout Cartelle: box a 2 righe, icona cartella piccola + nome troncato (tooltip col nome completo).
- [x] Aggiungere il contenuto di primo livello di una cartella (riletto a ogni apertura).
- [x] Niente scrollbar di sistema: due bottoncini freccia, visibili solo a barra aperta e solo se serve scorrere (auto-ripetizione).
- [x] Pulsante "+" solo grafico, nome nel tooltip.
- [x] Riordino parametri skin: padding alto/basso, percentuale icone, blocchi `files` / `folders` / `scroll` (vedi conversazione).
- [x] Grafiche da ricevere: freccia sinistra, freccia destra, nuovo elemento (+ eventuali stati hover/disabilitato).

## Backup (3.2)
- [x] Backup/ripristino in un solo zip (config + temi importati). Da provare su Windows: creazione, ripristino su config vuota, tema importato dopo riavvio, zip non valido.
- [ ] Idea: backup automatico periodico / alla chiusura (non richiesto).

## Decisioni in sospeso (dall'utente, 21/12)
- [ ] **Firma dell'exe con certificato vero**: da fare dopo. Opzione gratuita: SignPath Foundation (richiede repository pubblico open source); in alternativa certificato a pagamento o Trusted Signing di Azure. Quando c'è: adattare la riga `signtool sign` di `publish.cmd` (commenti in testa al file: .pfx, Trusted Signing, token) e usare una marca temporale (`MEOWLY_SIGN_TIMESTAMP`).
- [x] Firma con certificato di **sviluppo** autofirmato: `publish.cmd sign` + `tools\make_dev_cert.ps1` (22/12; `tools\sign.local.txt` è in `.gitignore`). **Non ancora provata** da Alessandro. Da provare su Windows: creazione del certificato, `-Trust`, firma, `signtool verify`, proprietà dell'exe → Firme digitali, messaggi d'errore (signtool o impronta mancanti).
- [x] **Ricerca rapida** (3.2): fatta e provata, campo sopra la barra dopo le frecce, senza lente, solo X. Idea: campo disegnato in codice per le skin senza immagini.
- [ ] **Avvio con Windows + hotkey** che apre le Impostazioni (centralizzate): da decidere. Con più launcher «avvio» non ha un launcher ovvio da aprire, quindi la scorciatoia apre le Impostazioni di Meowly, non un launcher.

## Animazioni di testa e corpo (idea, 23/12, più avanti, nessun codice)
Servono ai launcher normali (idle, aperture/chiusure) e al Pet (reazioni): vanno pensate **insieme**, con un unico sistema.
- Scartati: sequenze di frame, GIF, WebP animato, video (pesanti, trasparenza e scala problematiche).
- Animazione a pezzi di PNG con trasformazioni WPF e keyframe in `skin.json`: leggera, ma insufficiente per le espressioni del viso (Alessandro la ritiene troppo limitata; gli occhi che seguono il mouse sono già visti).
- Lottie via SkiaSharp: vettoriale, non adatto alla grafica pittorica delle skin.
- Spine: mesh e deformazioni, runtime spine-csharp, ma serve un nostro renderer per WPF/SkiaSharp e l'editor è a pagamento.
- Live2D Cubism: pensato per illustrazioni con espressioni, integrazione in WPF difficile, licenza commerciale.
- Rive: nessun supporto WPF maturo.
- **Prossimo passo**: prova di concetto con una testa vera (mesh deformata in finestra trasparente) per valutare resa e peso, quando il Pet sarà maturo.
- Attenzione: la valutazione delle tecnologie non è stata verificata sulle versioni attuali dei runtime.

## Da pensare
- [ ] Launcher Cartelle: poter nascondere elementi del contenuto aggiunto (esclusioni).
- [x] «Mostra nomi» (cartelle): fatta per launcher. Per singolo elemento: non prevista.
- [ ] Modalità "modifica dal vivo" della skin (ricarica di `skin.json`).
- [ ] Altre skin: varianti di colore, poi altri animali.

## Da verificare su Windows
- [ ] Barra sempre sotto la testa dopo i clic.
- [ ] Apertura a sinistra e barra attaccata all'icona a cavallo di due monitor con DPI diversi.
- [ ] Tema scuro: controlli, menu e tooltip.
- [ ] Aree dello schermo "non cliccabili" segnalate dopo l'import (causa non confermata).

## Dopo il v3
- [ ] Stati hover / pressed / disabled come immagini opzionali per frecce e "+" (oggi: trasparenza).
- [ ] Posizioni di frecce e "+" separate per l'apertura a sinistra (oggi specchiate).

## Da verificare su Windows (3.1, mai provato)
- [ ] Separatori nei file (drag, eliminazione, scorrimento), filtri/ordinamento dei contenuti, .lnk lanciati dalla shell.
- [ ] Editor parametri skin (Ctrl+Maiusc+E): valori non validi, salvataggio, ripristino.
- [ ] Cambio lingua dopo la correzione del crash (ricostruzione schede differita).

## Uscita su git (1.0.0)
- [ ] Git: lo farà l'utente più avanti. La versione è già 1.0.0 (progetto, Informazioni, README).
- [ ] Prima dell'uscita: provare su Windows tutte le voci «da verificare» qui sopra, soprattutto il layout nuovo di Impostazioni e dell'editor (colonne e divisori), i quattro versi, il verticale con i nomi a capo, la ricerca.

## Screenshot da fare più avanti, con dati finti
Per la guida utente e per il README, da scattare con elenchi di esempio (nomi e percorsi inventati, mai quelli reali):
- [ ] Testina chiusa sul desktop e barra aperta di un launcher di **file** (icone).
- [ ] Barra aperta di un launcher di **cartelle** (2 righe con i nomi) e una **verticale di file** (e verificare che il combo Orientamento sia bloccato per le cartelle e che una cartella salvata come verticale si apra orizzontale).
- [ ] La **ricerca rapida** con un testo scritto.
- [ ] Impostazioni → Launcher (tre colonne, con elenco, posizione ed elementi) e Impostazioni → Generali.
- [ ] Menu «+» e menu contestuale di un'icona.
- [ ] Editor delle skin: sezione Immagini (con il banner di completezza), Testa (composizione), Corpo (tagli).
- [ ] Impostazioni → Skin: importa da cartella e da zip (anche trascinando), nome già usato (sovrascrivi), nome di una skin incorporata (ora salvata come nome-2 con messaggio), zip con i file nella radice e zip con una sola cartella, cartella madre con una sola sottocartella-skin, zip danneggiato, skin.json non valido, file mancanti, esporta in zip e reimporta su un altro PC, rimuovi (i launcher passano a default), usa per il launcher selezionato, apri cartella dei temi, ripristino dopo riavvio.
- [ ] Editor: schede di notifica (verde/giallo spariscono dopo ~5 s, rosso con ✕), pulsante «Problemi (n)» con elenco che porta alla sezione, «Copia ▾» tra versi.
- [ ] Lampeggio dell'intera barra quando lampeggia la testa (Localizza).
- [ ] Scheda «?» (informazioni, crediti, pulsante manuale) e finestra del manuale.
- [ ] Le skin disponibili (Meow, Capy, Corgy, Mukky, Tricy) affiancate.

## Chiuso (23/12): nomi delle cartelle in verticale
- [x] Non più necessario: le cartelle hanno solo l'orientamento orizzontale.

## Controlli sui valori nell'editor (fatto, da provare su Windows)
- [x] Limiti minimo/massimo su ogni campo numerico, con tastiera, incolla, +/− e frecce; caselle mai vuote (valore di base o predefinito). Anche X e Y della posizione (Impostazioni) hanno ora i limiti; le finestre di modifica elemento non hanno campi numerici.

- [ ] Alone (glow) dei launcher di file: aspetto con colori e ampiezze diverse sulle varie skin, costo grafico con molte icone, comportamento a icona evidenziata.

## Editor skin: limiti dell'anteprima (da ragionare)
Cosa non si può fare oggi nell'editor (rilevato il 27/12 su Pulsanti e Ricerca; i gruppi trascinabili hanno il simbolo ✥):
- [ ] Nessun **ridimensionamento col mouse** nell'anteprima: si trascina solo la posizione.
- [ ] Le **dimensioni di pulsanti e campo di ricerca** non sono modificabili (né a mouse né da campo): vengono dall'immagine e dalle scale generali.
- [x] 27/12: i **margini del corpo** (`body.content`) ora hanno un editor grafico (MarginPreview, come i tagli); da provare su Windows.
- [x] 27/12: anteprime di prova per pallini, margini del testo di ricerca (due linee) e launcher di file (rettangoli sul corpo); Cartelle resta senza anteprima. Da provare su Windows.
- [ ] **Margini del testo di ricerca e colore del testo** solo da campo; il testo scritto nel campo non si vede in anteprima.
- [ ] **Pallini**: l'anteprima mostra solo il primo; spazio, scala, diametro e massimo si cambiano solo da campo.
- [ ] Gli elementi **senza immagine nel verso** non compaiono in anteprima (niente da trascinare): si usano i campi.

## Impostazioni, scheda Launcher (idee)
- [ ] **Da rivalutare**: riducendo la larghezza della finestra si restringe solo la terza colonna (elementi) invece di scalare tutte in proporzione; per ora si lascia così, ad Alessandro non piace molto. Ripensarlo insieme al pannello a scomparsa.
- [ ] Valutare un **pannello a scomparsa** per la colonna elementi (comprimibile/espandibile), in alternativa ai limiti di larghezza introdotti il 22/12. Non impilare le colonne e non usare l'accordion (scelta di Alessandro).

## Scambio di skin (idee)
- [ ] **Scaricare skin da un repository online**, comprese le parti di servizio per il repo online (elenco, download, eventuale pubblicazione): da progettare più avanti.
- [ ] Estensione propria `.meowskin` (uno zip): doppio clic in Esplora file importa la skin nell'app già aperta (registrazione dell'estensione + secondo avvio che passa il file).
- [ ] Pagina o raccolta online di skin da scaricare (da decidere).

## Traduzione inglese (da fare più avanti)
- L'editor delle skin (Ctrl+Maiusc+E) è scritto solo in italiano nel codice (nessun `Loc.T`), comprese le spiegazioni di sezione e di gruppo. Da portare su `Loc` it/en.
- Guida utente, SKINS, README e docs sono solo in italiano: FATTO 27/12: USER_GUIDE, SKINS e CHANGELOG ora in inglese in `docs/` (originali italiani in `docs/it/`); STATO, TODO, ARCHITETTURA, PET restano in italiano come note interne.
