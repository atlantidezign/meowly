# Guida di Meowly

Meowly è un launcher: sul desktop hai una o più **testine** (i *Launcher*); un clic e dal gatto esce la sua barra con le tue app e cartelle.

## Primi passi
1. Avvia `Meowly.exe`: compare la testina e l'icona nell'area di notifica.
2. **Clic** sulla testina: la barra esce da sotto, dalla coda, e si allunga verso destra. Clic di nuovo per chiuderla.
3. **Trascina** la testina dove vuoi: la barra la segue, e Meowly ricorda dove l'hai messa. Ogni Launcher ricorda la sua posizione.
4. **Tasto destro** sulla testina: impostazioni, informazioni (scheda «?»), esci.
5. L'icona nel tray ha un voce per ogni Launcher.

## Più Launcher
Con **tasto destro sull'icona → Impostazioni** si apre direttamente Impostazioni → Launcher con quel launcher selezionato. Con le Impostazioni aperte ogni icona mostra il suo **numero** (quello della lista), evidenziato per il launcher selezionato, e lampeggia quando lo scegli dalla lista.

In **Impostazioni → Launcher** crei, rinomini ed elimini i Launcher. Ognuno ha il suo **tipo**, il suo **Aspetto** (la skin grafica) e la sua posizione. I tipi sono due: **File** (solo icone grandi: programmi, collegamenti, documenti) e **Cartelle** (colonne da due righe con icona e nome). Un launcher accetta solo il proprio tipo. **Il tipo si sceglie alla creazione («Nuovo…») e dopo non si può più cambiare**: per avere l'altro tipo crei un nuovo launcher. Le cartelle hanno **solo l'orientamento orizzontale**; il verticale è possibile solo per i launcher di file. Per organizzare basta creare più launcher: non ci sono gruppi. Aprendo un Launcher si chiudono gli altri.

**Dove sono i miei Launcher?** Nella colonna centrale di Impostazioni → Launcher, in fondo, scegli il **monitor** e le coordinate **X / Y** (in pixel dall'angolo in alto a sinistra del monitor) di ogni Launcher, poi *Applica*. **Individua** fa lampeggiare l'icona del Launcher selezionato, **Individua tutti** quelle di tutti. Un'icona non può mai uscire dall'area del desktop.

## Selezionare più Launcher insieme
Con **Ctrl+clic** su una testa la selezioni (compare un contorno colorato); Ctrl+clic di nuovo la toglie. Trascinando una testa selezionata si **spostano tutte** le selezionate; un clic su una selezionata **apre (o chiude) tutte** le barre selezionate. Un clic su una testa non selezionata azzera la selezione. Il rettangolo di selezione del desktop non funziona sui Launcher: appartiene a Esplora risorse.

## Aggiungere app e cartelle
- **Trascinale** da Esplora risorse o dal Desktop sulla barra, anche più insieme: finiscono dove le rilasci (o in fondo). Un launcher di file accetta solo file, uno di cartelle solo cartelle.
- Oppure il **+** in fondo alla barra → *Aggiungi file / app* o *Aggiungi cartella*.
- Funzionano `.exe`, collegamenti `.lnk` e cartelle. Un puntino rosso **!** significa che il percorso non esiste più.

## Frecce e "+"
- Se ci sono più elementi di quanti ne stiano, vicino alla testa compaiono due **frecce**: ogni clic scorre di una **pagina**: esattamente di N icone, N = quelle visibili, senza ripetere l'ultima nella pagina dopo (l'ultima pagina si ferma a fine corsa). Sotto o accanto alla barra, se la skin li ha, compaiono i **pallini di paginazione** (pieno = pagina corrente, vuoti = le altre): cliccane uno per saltare a quella pagina. Tieni premute le frecce per ripetere (funziona anche la rotella). In Impostazioni → Applicazione puoi invece scegliere di scorrere di N icone per clic.
- Il **+** aggiunge file (o cartelle, o il **contenuto** di una cartella: solo il primo livello, riletto a ogni apertura).
- Il nome degli elementi dei launcher di file si legge nel suggerimento al passaggio del mouse.

## Selezione multipla
**Ctrl+clic** aggiunge o toglie un'icona dalla selezione, **Maiusc+clic** seleziona un intervallo. Poi trascina la selezione in un altro punto della barra, oppure tasto destro per eliminarla. Un clic semplice avvia l'app.

## Icone
Tasto destro su un'icona: avvia, modifica (nome, argomenti, cartella di lavoro, icona personalizzata, **esegui come amministratore**), mostra in Esplora risorse, sposta, elimina (con conferma). Passa il mouse su un nome troncato per leggerlo per intero.

### Elementi mancanti (programma disinstallato, file o cartella spostati o cancellati)
Se il bersaglio di un'icona non esiste più, l'icona diventa **grigia e sbiadita** con un piccolo segno rosso «divieto» in basso a destra, e il tooltip aggiunge il percorso non trovato. Un clic **non lancia nulla**: apre «Modifica elemento» per correggere il percorso (se lo cambi torna tutto normale). Restano disponibili il tasto destro (modifica, elimina), il trascinamento per riordinare e la selezione; «Avvia» e «Mostra in Esplora risorse» sono disattivati. In Impostazioni l'elemento è segnato «non trovato». Il controllo si rifà ogni volta che la barra si apre e quando chiudi le Impostazioni, quindi se rimetti il file o ricolleghi il disco l'icona torna normale da sola. I percorsi su **dischi di rete, unità USB o ottiche** si controllano in background: la barra non si blocca; finché non c'è l'esito l'elemento si considera presente e l'aspetto si aggiorna appena il controllo finisce.


## Impostazioni
Si aprono dal tasto destro sull'icona (o dal tray). Le finestre si possono **ridimensionare** e le colonne si allargano trascinando i **divisori**: Meowly ricorda le misure.
- **Launcher**, tre colonne. A sinistra l'**elenco** dei launcher (▲ ▼ per l'ordine, Nuovo, Rinomina, Elimina). Al centro le **impostazioni del launcher selezionato**: Aspetto (skin), Orientamento (bloccato su Orizzontale per le cartelle), ricerca rapida, dimensione e spazio delle icone (file) e la **Posizione**: monitor, X e Y, *Applica*, *Centra* (al centro dello schermo scelto), *Individua* e *Individua tutti* (fanno lampeggiare le icone). A destra gli **elementi** del launcher: modifica, elimina, riordino (▲ ▼), aggiungi file, cartelle, contenuto o separatori.
- **Skin**: l'elenco di tutte le skin (incorporate e importate) con anteprima a grandezza reale (testa, corpo e, a lato della testa, frecce, add e ricerca se la skin li ha). **Usa per «nome del launcher»** (o doppio clic sulla skin) la applica al launcher selezionato; **Importa da cartella…**, **Importa da zip…** o trascinare una cartella o uno zip nell'area aggiunge una skin ricevuta da altri. Lo zip può contenere i file direttamente (`skin.json` e le immagini) oppure una sola cartella con dentro i file: vanno bene tutte e due; per la cartella scegli quella che contiene `skin.json`. Se la cartella ha lo stesso nome di una skin già presente nell'app, la nuova viene salvata con un numero in più (es. `capy-2`) e ti viene detto; anche il **nome mostrato** deve essere unico (max 64 caratteri): se è già usato la skin si chiama ad esempio «Capy 2», e te lo dice; sopra l'elenco una combo **Categoria** (Tutte o una categoria) filtra le skin, e nel dettaglio puoi cambiare le categorie di una skin importata (in Impostazioni → Launcher la stessa combo sta prima dell'Aspetto); **Esporta in zip…** crea lo zip di una skin da condividere; **Rimuovi** toglie una skin importata (le incorporate restano); la skin predefinita è indicata con «(default)» dopo il nome e una skin di prova (`"test": true` nello skin.json) con «(prova)»; **Apri cartella dei temi** mostra dove sono copiate (`%APPDATA%\Meowly\themes`). Le skin importate restano dopo il riavvio e finiscono nei backup.
- **Applicazione** (due colonne: lingua, tema e comportamento a sinistra; scorrimento e divisori a destra): **tema** (come il sistema, chiaro, scuro: cambia subito), **lingua** (automatica, Italiano, English: cambia subito), **scorrimento e suggerimenti** (velocità di ripetizione della freccia, scorrimento con le frecce: icone per clic (0 = una pagina), passi per scatto della rotellina, ritardo del suggerimento col nome), avvio con Windows, icona nel tray, chiudi la barra dopo l'avvio, **launcher sempre in primo piano**, aprendo una barra chiudi le altre, e l'aspetto dei **divisori** tra le colonne delle finestre (visibili sì/no, larghezza, opacità, colore: vedi «Divisori, separatori e righette»).
- **Dati e backup**: esporta/importa la configurazione, apri la cartella dati, ripristina i predefiniti, **backup e ripristino** (vedi sotto).
- **?**: informazioni su Meowly (versione, crediti) e il pulsante **Leggi il manuale utente**, che apre questa guida dentro l'app (nella lingua dell'app).

## Divisori, separatori e righette: tre cose diverse
- **Divisori** (Impostazioni → Applicazione): le barre sottili **tra le colonne delle finestre** di Meowly (Impostazioni ed editor delle skin), quelle che trascini per allargare una colonna. Si possono nascondere o cambiare di spessore, opacità e colore. Non c'entrano con le barre dei launcher.
- **Skin «People»** (nascoste): le skin della categoria People non compaiono negli elenchi finché non le sblocchi con **Ctrl+Maiusc+P** nelle Impostazioni (una volta per tutte). Prima dello sblocco un launcher che ne usa una mostra la skin predefinita.
- **Editor delle skin** (Ctrl+Maiusc+E nelle Impostazioni, per chi crea skin): se hai modifiche non salvate, prima di cambiare skin, chiudere l'editor o uscire da Meowly compare un avviso: **Salva**, **Non salvare** o **Annulla**.
  Nell'anteprima di composizione si possono scegliere più elementi (Ctrl/Maiusc+clic, o Maiusc+trascina sullo sfondo; Ctrl+A = tutti) e spostarli insieme; la calamita mostra linee rosa quando i lati o i centri coincidono (Alt = senza calamita); i pulsanti sopra l'anteprima allineano e distribuiscono la selezione. Frecce = 1 px, Maiusc = 10, Ctrl+Maiusc = 50. I pulsanti seguono il corpo quando lo sposti.
  **Tagli del corpo**: nel grafico dei tagli le linee **verdi con il triangolino sopra** sono l'inizio e la fine del tratto ripetuto; la fine della parte iniziale (oro) e l'inizio della coda (magenta) hanno il triangolino **sotto**. Con «Collega i tagli» restano due linee. Nei campi numerici Ctrl+Maiusc+freccia = ×100.
  **Pet** (tipo nascosto, si sblocca con Ctrl+Maiusc+E): senza immagini proprie mostra il corpo vero; al passaggio del mouse compare una **maniglia** oltre la coda: trascinala per allungare o accorciare il corpo e provare tagli e ripetizioni. La lunghezza viene ricordata.
- **Separatori** (launcher di file): elementi che aggiungi tu, con «Aggiungi separatore», per dividere le icone in gruppi; sono una linea verticale dentro la barra.
- **Righette delle cartelle** (launcher di cartelle): le linee sottili tra una voce e l'altra e tra una colonna e l'altra. Le decide la skin (`separators.*`). La skin può anche dare uno **sfondo colorato** a ogni voce (`folders.background`).

## Versi di apertura
La barra esce da sola dal lato giusto. Un launcher **orizzontale** si apre verso destra, o verso sinistra se la testina sta nella metà destra del monitor. Uno **verticale** (solo launcher di file) si apre verso il basso, o verso l'alto se la testina sta nella metà bassa. L'orientamento si sceglie per ogni launcher di file in Impostazioni → Launcher; le cartelle sono sempre orizzontali. Testa e corpo cambiano immagine col verso (la skin può averne di proprie per ognuno).

## Nomi nei launcher di cartelle
In un launcher di cartelle ogni elemento mostra sempre icona e nome (non si può togliere); nei launcher di file ci sono solo le icone, il nome è nel suggerimento.

## Importare un elenco
**Impostazioni → Dati e backup → Importa…** e scegli un file di Meowly. Poi scegli:
- **Accoda**: i Launcher del file si aggiungono a quelli che hai.
- **Sostituisci**: i Launcher attuali vengono cancellati e al loro posto ci sono quelli del file.
Segue sempre «Sei sicuro?» e prima viene fatto un backup.

Da riga di comando: `Meowly.exe --import file.json` (sostituisce) oppure `Meowly.exe --import file.json --append` (accoda).

## Ricerca rapida
Se la skin ha il campo, sopra la barra (dopo le frecce) c'è un campo: clicca e scrivi, la barra mostra solo gli elementi che contengono il testo. **Invio** avvia il primo risultato, **Esc** cancella, la **X** svuota. Il campo è sempre orizzontale, anche nelle barre verticali. Si spegne per singolo launcher in Impostazioni → Launcher → «Ricerca rapida attiva».

## Backup e ripristino
**Impostazioni → Dati e backup → Backup e ripristino.**
- **Crea backup…**: salva un solo file `.zip` con tutto: launcher, elementi, preferenze (lingua, tema…) e i temi importati. Fallo prima di cambiare PC o reinstallare.
- **Ripristina backup…**: sceglie un `.zip` di Meowly e **sostituisce tutto** (dopo «Sei sicuro?»). Prima salva una copia della configurazione attuale in `%APPDATA%\Meowly` (`config.json.backup-…`).
- I temi importati tornano in `%APPDATA%\Meowly\themes` e restano anche dopo il riavvio.
- Attenzione: i percorsi di app e cartelle sono quelli del vecchio PC; quelli che non esistono sul nuovo risultano «non trovati».

## Dove sono i miei dati
`%APPDATA%\Meowly\config.json` (impostazioni) e `%LOCALAPPDATA%\Meowly\iconcache` (cache icone, si può cancellare). I temi ripristinati da un backup sono in `%APPDATA%\Meowly\themes`.

## Problemi comuni
- *Non vedo la testina*: dal tray scegli il Launcher; se la configurazione è rovinata, Impostazioni → Dati e backup → Ripristina predefiniti.
- *Un'app non parte*: controlla il percorso con Modifica; alcune app richiedono i permessi di amministratore (spunta la casella).
- *Troppi elementi*: la barra scorre in orizzontale con la rotella del mouse o con le frecce.
- *Windows avvisa che l'editore è sconosciuto*: l'exe non è ancora firmato con un certificato di distribuzione; scarica Meowly solo da una fonte di cui ti fidi.

## Avvio e apertura
- All'avvio compare per un istante il logo di Meowly al centro dello schermo, poi sfuma.
- La barra si apre con un'animazione: il corpo si allarga dalla testa verso i due lati, e si richiude al contrario.

## Altre funzioni
- **Separatori**: in un launcher di tipo file, dal pulsante "+" della barra (o da Impostazioni) scegli "Aggiungi un separatore". Si sposta trascinandolo come un'icona; tasto destro per eliminarlo.
- **Cartelle di cui mostri il contenuto**: Modifica sull'elemento permette di escludere estensioni (es. `.ini;.db`) o nomi (es. `~*`), mostrare i file nascosti e scegliere l'ordine (nome, data, tipo). Il contenuto resta quello vero della cartella: non si riordina a mano.
- **Orientamento**: in Impostazioni → Launcher scegli per ogni launcher di file "Orizzontale" o "Verticale". In verticale la barra esce verso il basso se l'icona sta nella metà alta dello schermo, verso l'alto se sta nella metà bassa. Per i launcher di cartelle la scelta è bloccata su "Orizzontale" (passando il mouse sul campo spiega perché).
- **Collegamenti**: i file .lnk si aprono come in Esplora risorse.
- **Riordino**: trascina le icone (anche più selezionate) per cambiarne l'ordine; con ▲/▼ nelle Impostazioni si fa lo stesso.
