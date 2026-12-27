# Creare una skin (guida per chi realizza le skin)

> Indice rapido: **file e cartella** (qui sotto) · **numeri di `skin.json`** (tabella) · **versi di apertura** · **ricerca** · **editor dei parametri** (Ctrl+Maiusc+E nelle Impostazioni: immagini, composizione, tagli, testo, controllo di completezza) · **importare ed esportare temi** (Impostazioni → Skin) senza ricompilare. Le sette immagini di base sono obbligatorie: testa, corpo, freccia verso la testa, freccia verso la coda, «+», campo di ricerca e X della ricerca.

> **Galleria nel README:** dopo aver aggiunto o rinominato una skin (o cambiato `categories`) esegui `python tools/gen_skins_table.py` per aggiornare la tabella delle skin nel `README.md` (`--check` per solo verificare).


Una skin è una cartella `assets/skin/<nome>/` (nella radice del progetto: l'app la incorpora da lì, basta ricompilare; le sottocartelle come `_wip` non vengono incluse) con `head.png`, `body.png`, `skin.json` e le immagini dei pulsanti. L'app non taglia niente a mano: ritaglia da sola le immagini all'avvio usando i numeri di `skin.json`.

1. **`head.png`** – la testa (icona trascinabile), sfondo trasparente, glow incluso nell'immagine con margine trasparente sufficiente.
2. **`body.png`** – il corpo intero, lungo, stessa altezza per tutta la lunghezza, con parte iniziale a sinistra e coda a destra. Il glow è incluso.
3. **`skin.json`** – i numeri (px dell'immagine, salvo dove indicato):

| Campo | Significato |
|---|---|
| `scale` | unità di schermo per pixel dell'immagine (0.24: un'immagine di 1000 px diventa 240 unità, e a 150% Windows la ingrandisce da sola) |
| `body.capLeft`, `body.capRight` | quanti px di inizio e di coda non vengono mai ripetuti |
| `body.tileFrom`, `body.tileTo` | il tratto centrale ripetuto a specchio per allungare la barra (scegli un tratto senza dettagli unici) |
| `body.offsetX`, `body.offsetY` | dove sta l'angolo alto-sinistro del corpo rispetto alla testa (px della testa): regola la sovrapposizione e l'altezza relativa |
| `body.content.left/right/top/bottom` | margini dentro cui stanno le icone |
| `item.*` | `fontFamily`, `textColor`, `accent` (colore di evidenziazione). Il ritardo del suggerimento non è più della skin (Impostazioni → Generali); un vecchio `tooltipDelayMs` viene ignorato (le skin incluse non lo hanno più) |
| `files.*` | launcher di **file**: `glow` (alone luminoso attorno alle icone: `enabled` (predefinito `false`), `color` (predefinito `#000000`, nero), `size` ampiezza in px 0-60 (10), `alpha` opacità 0-1 (0.8)); `paddingLeft` (spazio in più, px, tra la zona della testa e la prima icona); `iconPercent` (altezza dell'icona in % della fascia utile, 100 = il massimo), `padding` (margine attorno all'icona nel riquadro evidenziato). L'utente può ridurre ancora le icone per launcher |
| `folders.*` | launcher di **cartelle**: `background` (sfondo dietro ogni voce, cioè il boxetto con icona e nome: `enabled` (predefinito `false`), `color` (predefinito `#000000`), `alpha` 0-1 (predefinito 0.18); la voce sotto il mouse o selezionata usa il colore di evidenziazione); `paddingLeft` (come sopra); `rows` (righe per colonna, 2), `iconPercent` (icona in % dell'altezza di riga), `fontSize`, `bold`, `maxNameWidth` (oltre il nome è troncato), `iconNameGap`, `columnGap`, `rowGap` (unità, non px) |
| `separators.horizontal/vertical` | righette **dentro la barra** tra gli elementi (non sono i «divisori» delle finestre, vedi la guida utente): `enabled`, `color`, `alpha` (0-1), `thickness`, `inset`. L'orizzontale c'è solo nelle colonne con due elementi, la verticale solo tra una colonna e la successiva |
| `scroll.left`, `scroll.right`, `add` | pulsanti grafici: `file` (png nella cartella della skin), `x`, `y` in px dell'immagine. `x` è misurata dal **centro della prima icona** verso la coda (negativa = verso la testa), così i pulsanti seguono i contenuti qualunque sia il layout; `y` dal bordo alto del corpo, negativa = sopra il corpo. A sinistra si specchiano da soli. Ripetizione della freccia e passi per tacca di rotella non sono più della skin: sono preferenze dell'utente (Impostazioni → Generali); i vecchi `scroll.repeatMs` e `scroll.wheelLines` nello `skin.json` vengono ignorati. |

La **fascia utile** è l'altezza del corpo meno `content.top` e `content.bottom`: tutto il resto è spazio per i contenuti, e i layout (icone grandi, due righe...) si adattano a quella. Lo scorrimento si comporta come quello di sistema (rotella = 3 righe, freccia = 1 riga, tenuta premuta ripete) ma la "riga" è il modulo base, cioè la larghezza di un'icona (o di una colonna): ci si ferma sempre su un multiplo, con una breve animazione, e la barra mostra sempre un numero intero di icone. Le frecce compaiono solo se la barra deve scorrere e a fine corsa si attenuano (trasparenza). Sopra e sotto il corpo la finestra della barra si allarga da sola per contenere i pulsanti.

### Asset opzionali (non ancora usati)
Per ognuno dei tre pulsanti si possono aggiungere gli stati `*_hover.png`, `*_pressed.png`, e per le frecce `*_disabled.png`. Se mancano si usa l'immagine normale (disabilitato = trasparenza).

Per renderla disponibile basta creare la cartella e ricompilare: le skin vengono trovate da sole (ogni cartella di `assets/skin` con un `skin.json`). Il nome mostrato è il campo `name` del json. **Regole del nome** (valgono per l'editor, per l'importazione e per i temi ripristinati): non vuoto, al massimo **64 caratteri**, **unico** tra tutte le skin incorporate e importate (maiuscole e minuscole contano uguale). Anche la **cartella** (l'id interno) è unica: una cartella non può esistere due volte, e l'importazione aggiunge `-2`, `-3`… se l'id è già preso. Le skin si scelgono per Launcher in Impostazioni → Launcher → Aspetto.

Consigli: lavora almeno a 3-5 volte la dimensione mostrata (nitidezza a 150-300%); l'altezza della fascia utile (altezza − `top` − `bottom`, per `scale`) è lo spazio per i contenuti (circa 44 unità con le impostazioni di default).


## Apertura verso sinistra
Se l'icona sta nella metà destra del suo monitor, la barra si apre verso sinistra: il corpo viene specchiato, le icone no. Gli scostamenti sono quelli di destra, ma si possono rendere espliciti (utile se la testa non è simmetrica) con `body.offsetXLeft` (distanza del bordo destro del corpo dal bordo destro della testa) e `body.offsetYLeft`. Se mancano valgono `offsetX` e `offsetY`. **Regola dello specchio:** lo stesso numero dà lo stesso disegno speculare (100 a destra della testa verso destra = 100 a sinistra verso sinistra), perché `offsetX` si misura dal bordo sinistro della testa e `offsetXLeft` dal bordo destro. Anche `content`, `paddingLeft`, `add` e il campo di ricerca (x, y, spazio per la X) seguono la regola. Eccezioni volute: le due frecce di scorrimento (se il blocco `left` non ha le loro x/y, il blocco si specchia ma ognuna resta dal suo lato) e l'ordine di icone e colonne, che non si inverte. «Copia ▾» converte da sola `offsetX/offsetY` ↔ `offsetXLeft/offsetYLeft`.

## Come scegliere i punti di taglio del body.png

La barra è composta da tre parti: `capLeft` (parte sinistra, mai ripetuta), un tratto centrale `tileFrom`..`tileTo` (ripetuto a specchio quante volte serve) e `capRight` (parte destra, mai ripetuta).

Regole:
- Tutto ciò che è unico (zampe, coda, orecchie, dettagli) deve stare nei cap, mai nel tratto ripetuto.
- Il tratto ripetuto deve essere una zona "liscia" (solo pelo/colore uniforme).
- `capLeft = tileFrom` e `capRight = larghezza immagine − tileTo`.
- `tileTo` non può superare la larghezza dell'immagine.
- `content.left/right` devono lasciare libere le zampe/coda.

Per evitare cuciture visibili:
- Scegli `tileFrom` e `tileTo` in una zona dove il pelo/la texture **non ha direzioni nette** (niente ciuffi obliqui, riflessi, ombre, righe): il tratto viene ripetuto **a specchio**, quindi in ogni punto di giunzione i dettagli si riflettono e una direzione netta forma una «V» o una cresta ben visibile.
- Fai coincidere i tagli con colonne di pixel simili tra loro (stesso colore e stessa trasparenza lungo tutta l'altezza): controlla che la colonna `tileFrom` e la colonna `tileTo−1` abbiano lo stesso aspetto, e che `capLeft`/`capRight` non cadano su un dettaglio.
- Tieni `tileTo ≤ larghezza − capRight` (nessuna sovrapposizione tra tratto e coda) e `capLeft ≤ tileFrom`.
- Se il corpo è semitrasparente (ombre, pelo morbido ai bordi) evita tagli dove l'alpha cambia di colpo.
- Se la skin è molto ridotta (`scale` basso, es. 0,225) le giunzioni sono comunque pulite: dalla 1.0.0 il corpo si monta alla risoluzione originale e si scala una volta sola.

Valori correnti (immagini 405 px di altezza): Tricy 2744 px (tile 560–2150), Corgy 2742 px (tile 520–2150), Capy 2080 px (tile 480–1700). Valori calcolati automaticamente cercando la zona senza dettagli: ritoccali a occhio.

## Separatori e righe in più (3.1)
- `files.separatorWidth`: larghezza dell'elemento separatore nei launcher di file (default 14). La linea usa `separators.vertical` (in verticale `separators.horizontal`).
- `folders.textScale` e `folders.spaceScale` (moltiplicatori, predefinito 1 = invariato, ammesso 0,05–5; a 1 la chiave sparisce dallo skin.json): `textScale` scala il testo delle cartelle (dimensione del carattere `fontSize`, larghezza massima del nome `maxNameWidth`, spazio icona-nome `iconNameGap`); `spaceScale` scala gli spazi (`columnGap`, `rowGap`) e le linee di separazione delle cartelle (spessore e `inset` di `separators.*`, solo nei launcher di cartelle). Le icone seguono l'altezza della riga. `folders.paddingLeft` resta in pixel del corpo (segue `body.scale`). Editor: scheda Cartelle, cursori «Scala degli spazi e delle linee» e «Scala del testo».
- `folders.itemHeight` (altezza riga del layout a una colonna delle cartelle in verticale) è stata **rimossa dal codice il 23/12**: se compare in uno skin.json viene ignorata.

## Versi di apertura (logica dichiarativa)
La barra può aprirsi in quattro versi; il verso lo decide la posizione della testa nel monitor:
| Verso | Quando | Dove si dichiara |
|---|---|---|
| da sinistra a destra (base) | launcher orizzontale, testa nella metà sinistra | chiavi di primo livello |
| da destra a sinistra | orizzontale, testa nella metà destra | blocco `left` |
| dall'alto in basso | verticale, testa nella metà alta | blocco `down` |
| dal basso verso l'alto | verticale, testa nella metà bassa | blocco `up` |

**Niente ricerca di file per nome**: ogni verso dichiara esplicitamente le sue immagini, e per quale verso sono disegnate (`drawn`). Per ora i quattro versi puntano agli stessi file, disegnati "da sinistra a destra":
```json
"body":  { "file": "body.png", "drawn": "right", ... },
"scroll": { "left": { "file": "button_left.png", "drawn": "right", ... }, "right": { ... } },
"add":   { "file": "button_add.png", "drawn": "right", ... },
"head":  { "file": "head.png" },
"down": {
  "head": { "file": "head.png" },
  "body": { "file": "body.png", "drawn": "right" },
  "scroll": { "left": { "file": "button_left.png", "drawn": "right" }, "right": { "file": "button_right.png", "drawn": "right" } },
  "add": { "file": "button_add.png", "drawn": "right" }
}
```
`drawn` può valere `right` (testa a sinistra, coda a destra), `left` (testa a destra), `down` (testa in alto, coda in basso) o `up` (testa in basso). Se è uguale al verso di apertura l'immagine si usa com'è; se è diverso viene portata al verso giusto: **specchio** quando i due versi stanno sullo stesso asse (destra↔sinistra, alto↔basso) e **rotazione di 90°** quando sono su assi diversi. Esempi: `drawn: "right"` usato per `down` ruota di +90°, per `up` di -90°, per `left` si specchia. Per usare una grafica disegnata apposta, scrivi il suo file nel blocco del verso: `"down": { "body": { "file": "down_body.png" } }` (senza `drawn` si intende disegnata per quel verso). Corpo, frecce e "+" seguono la regola; la testa si usa com'è (sempre dritta) a meno che non dichiari anche `head.drawn`: allora segue la stessa regola (senza il riquadro della barra). Se un file dichiarato non esiste si ripiega sul file base.

**Frecce su/giù.** In verticale le frecce `scroll.left` (verso la testa) e `scroll.right` (verso la coda) diventano su/giù perché ruotano come il corpo. Per usare frecce disegnate apposta, dichiara nel blocco `down` o `up` i file giusti: per esempio `"down": { "scroll": { "left": { "file": "button_up.png", "drawn": "down" }, "right": { "file": "button_down.png", "drawn": "down" } } }` (verso la testa = su, verso la coda = giù, immagini disegnate dritte come le vedi nella barra che scende). Lo stesso vale per `add` e per `left`.

Nota: i pulsanti dichiarati `drawn: "right"` e usati a sinistra vengono specchiati (la freccia «verso la testa» punta così verso la testa); per non specchiarli dichiarali `drawn: "left"`.

**Numeri.** Un blocco `left`, `down` o `up` ha la stessa struttura dello skin.json e sovrascrive solo le chiavi che scrivi (corpo, contenuto, pulsanti, `files`, `folders`, `separators`...). Le misure si danno guardando l'immagine (già specchiata/ruotata come sopra) in modo che la testa sia a SINISTRA: `capLeft` = parte dalla parte della testa, `capRight` = la coda, `tileFrom/tileTo` = tratto ripetuto nella direzione della barra, `content.left/right` = verso la testa / la coda; `content.top/bottom` = i due lati nell'immagine ruotata. Gli spostamenti di frecce e "+" (`scroll.left/right.x|y`, `add.x|y`) usano lo stesso riquadro: x lungo la barra dal centro della prima icona, y dal bordo del corpo (negativa = "sopra" nel riquadro ruotato).

**Posizione rispetto alla testa.**
- Orizzontale: `body.offsetX/offsetY` (base) e, a sinistra, `offsetXLeft/offsetYLeft` (nel blocco `left` basta scrivere `body.offsetX/offsetY`): distanza del corpo dal bordo della testa da cui esce.
- Verticale (blocchi `down` e `up`): `along` = distanza del corpo dal bordo della testa da cui esce (alto per `down`, basso per `up`; se assente vale `body.offsetX`); `across` = distanza del bordo sinistro del corpo dal bordo sinistro della testa (se assente il corpo è centrato sulla testa).

Esempio (solo il blocco verso il basso, con corpo proprio):
```json
"down": {
  "along": 200,
  "body": { "capLeft": 420, "capRight": 380, "tileFrom": 420, "tileTo": 1800,
            "content": { "left": 300, "right": 300, "top": 90, "bottom": 90 } },
  "folders": { "paddingLeft": 20 }
}
```
Per i launcher verticali, in ordine di sovrapposizione: base, poi un eventuale blocco `vertical` (comune a su e giù), poi `down`/`up`. Ogni blocco ha numeri propri e non eredita dall'altro verso.

## Editor dei parametri (strumento per chi prepara le skin)
**Layout**: a sinistra l'elenco delle sezioni (Aspetto: Immagini, Testa, Corpo, Margini · Posizioni: Pulsanti, Ricerca · Disposizione: File, Cartelle · poi, dopo una riga, Contenuto: Testo, Linee, Modalità), al centro i campi della sezione, a destra l'anteprima (composizione testa+corpo+pulsanti; nella sezione Corpo l'anteprima dei tagli). I divisori tra le colonne si trascinano; la finestra si ridimensiona.

Nelle Impostazioni premi **Ctrl+Maiusc+E**: si apre l'editor con i numeri della skin del launcher selezionato (corpo, contenuto, cartelle, pulsanti, testo e linee). Il menu «Verso» sceglie quale verso modificare: «base» o uno degli altri tre, dove ogni campo vuoto eredita il valore base. Si vede l'effetto solo sul verso in cui il launcher si trova in quel momento (sposta la testa nell'altra metà del monitor per vedere gli altri). Ogni modifica si vede subito; freccia su/giù (o i pulsanti +/−) cambia il valore (Maiusc = ×10). Ogni campo ha un minimo e un massimo (anche scrivendo o incollando) e non resta mai vuoto: svuotandolo torna al valore di base del verso o al predefinito, e la chiave sparisce dal json. «Salva su skin.json» scrive il file trovato risalendo dalla cartella dell'eseguibile (`assets/skin/<nome>`), o chiede dove; le chiavi che non tocchi restano come sono. Sotto la riga di Skin/Verso c'è il campo **Nome**: cambia solo il campo `name` (il nome mostrato), mai la cartella. Si applica con Invio o uscendo dal campo; se il nome è vuoto, più lungo di 64 caratteri (il campo non ne accetta di più, nemmeno incollando: il testo incollato viene troncato e te lo dice) o già usato da un'altra skin, **non si applica**: compare una scheda rossa nel pannello delle notifiche e il campo torna all'ultimo nome valido. «Salva su skin.json» rifiuta di salvare un nome non valido. Vale anche per le skin incorporate (il nome si scrive nel loro `skin.json` su disco e l'exe lo riceve alla prossima compilazione). «Copia JSON» mette il json negli appunti. Le immagini (.png) non si disegnano qui, ma si scelgono nella scheda Immagini; la skin incorporata si aggiorna alla prossima compilazione. La finestra è **ridimensionabile** e ha tre colonne (ridimensionabili con i divisori, le misure vengono ricordate): a sinistra l'**elenco delle sezioni** in gruppi (in cima, in grigio corsivo, il verso scelto; poi ASPETTO: Immagini, Testa, Corpo, Margini; POSIZIONI: Pulsanti, Ricerca; DISPOSIZIONE: File, Cartelle; una riga; CONTENUTO: Testo, Linee, Modalità). Tutto ciò che sta tra il nome del verso e la riga dipende dal verso scelto; sotto la riga (Testo, Linee e la scheda Modalità con alone dei file e sfondo delle voci) i valori sono di stile, uguali per tutti i versi, al centro i campi della sezione scelta, a destra l'anteprima. Cambiando skin o verso resti sulla sezione in cui sei. Ogni sezione si apre con una breve spiegazione (al massimo 2 righe) e, dove i campi sono divisi in gruppi, con una riga di spiegazione per ogni gruppo.

## Immagini segnaposto della skin "default"
La skin `default` contiene già tutte le immagini possibili, copiate da quelle base e già portate nel verso giusto (specchiate o ruotate), con il nome che il json si aspetta. Puoi sostituirle con la grafica vera tenendo lo stesso nome, senza toccare lo `skin.json`:

| Verso | Testa | Corpo | Frecce | Pulsante + | Ricerca: campo, X |
|---|---|---|---|---|---|
| da sinistra a destra (base) | `head.png` | `body.png` | `button_left.png`, `button_right.png` | `button_add.png` | `search_field.png`, `search_clear.png` |
| da destra a sinistra | `left_head.png` | `left_body.png` | `left_button_left.png`, `left_button_right.png` | `left_button_add.png` | `left_search_field.png`, `left_search_clear.png` |
| dall'alto in basso | `down_head.png` | `down_body.png` | `down_button_left.png`, `down_button_right.png` | `down_button_add.png` | `down_search_field.png`, `down_search_clear.png` (dritti) |
| dal basso verso l'alto | `up_head.png` | `up_body.png` | `up_button_left.png`, `up_button_right.png` | `up_button_add.png` | `up_search_field.png`, `up_search_clear.png` (dritti) |

Le immagini vanno disegnate per il proprio verso (`drawn` = quel verso nel json): la barra `left_` con la testa a destra, la `down_` con la testa in alto e la coda in basso, la `up_` con la testa in basso. Le frecce `left`/`right` sono sempre "verso la testa" / "verso la coda" (per esempio in `down_` la prima punta in su). Le teste restano dritte in tutti i versi. Le misure dei tagli (`capLeft`, `tileFrom`...) sono quelle di base finché non scrivi nel blocco del verso numeri propri.

## Ricerca rapida (3.2)
Un campo sopra la barra, dopo le frecce, che filtra gli elementi mentre si digita (per nome o nome del file; **Invio** avvia il primo risultato, **Esc** cancella, la **X** svuota). Cliccando nel campo la barra diventa attivabile per ricevere la tastiera; appena perde il fuoco torna com'era. Alla chiusura della barra il filtro si azzera. **Il campo è sempre orizzontale con il testo dritto, anche nelle barre verticali** (non ruota): nei versi `down`/`up` le sue immagini sono dritte come quella base (`drawn` non conta) e `x`/`y` restano nel riquadro della barra (X lungo la barra, Y dal bordo alto del corpo; Y negativa = di lato, a destra per `down`, a sinistra per `up`): nel segnaposto il campo sta di lato alla barra, la X dentro il campo.
La skin lo dichiara con il blocco `search` (come i pulsanti, per ogni verso, con `drawn`):
```json
"search": {
  "field": { "file": "search_field.png", "x": 160, "y": -57, "drawn": "right" },
  "clear": { "file": "search_clear.png", "x": 586, "y": -35, "drawn": "right" },
  "fontSize": 13, "paddingLeft": 40, "paddingRight": 150, "textColor": ""
}
```
- `x` / `y`: come per le frecce (X dal centro della prima icona verso la coda, Y dal bordo alto del corpo, px dell'immagine). Per «x» e la «X» valgono per ogni verso nel proprio blocco (`left`, `down`, `up`); il campo e la X si specchiano/ruotano da soli.
- `paddingLeft` / `paddingRight`: spazio (px dell'immagine del campo) tra il bordo e il testo; a destra serve lo spazio della X. Nei versi specchiati (`left`) le due misure si invertono da sole.
- `textColor`: vuoto = `item.textColor`. Un campo alto come i pulsanti e più largo (il segnaposto è 560×154 px, la X 110×110).
- **Senza immagine del campo la skin non ha la ricerca** (nessun campo disegnato in codice). Per ogni launcher si può spegnere (Impostazioni, scheda Launcher: «Ricerca rapida attiva», predefinito sì).
- Segnaposto di `default` (8 file): `search_field.png`, `search_clear.png`, `left_search_field.png`, `left_search_clear.png`, `down_search_field.png`, `down_search_clear.png`, `up_search_field.png`, `up_search_clear.png` (sostituibili con lo stesso nome; in `down_`/`up_` sono dritti).

## Paginazione a pallini (`pages`)
Con lo scroll **a pagine** (`general.arrowItems = 0`, il predefinito) le frecce scorrono di N icone intere (N = quelle visibili) senza ripetere l'ultima nella pagina dopo; l'ultima pagina si ferma a fine corsa. Se c'è più di una pagina compare una fila di pallini: **pieno = pagina corrente, vuoti = le altre**; un clic su un pallino salta a quella pagina (animata) e la fila segue frecce, rotellina e ogni altro spostamento. Con `arrowItems > 0` (scorrimento a N icone) i pallini non compaiono.
```json
"pages": {
  "enabled": true,
  "on":  { "file": "pagination_on.png",  "drawn": "right" },
  "off": { "file": "pagination_off.png", "drawn": "right" },
  "x": 564, "y": -60, "spacing": 30, "scale": 1, "size": 40, "maxDots": 9
}
```
- `on` / `off`: immagini del pallino pieno / vuoto (facoltative; se c'è solo `on`, il vuoto è lo stesso disegno al 60% di opacità: costante interna `Skin.PageOffAlpha`, non modificabile da json né dalla UI; stesse regole di `drawn` e dei blocchi `left`/`down`/`up` dei pulsanti, e ruotano come le frecce nelle barre verticali). **Senza immagini** i pallini sono disegnati (cerchio pieno / contorno) col colore `item.accent`, di diametro `size`.
- `x` / `y`: angolo in alto a sinistra del **primo** pallino, con le regole dei pulsanti (X dal centro della prima icona verso la coda, Y dal bordo alto del corpo, px dell'immagine); gli altri seguono verso la coda. Nelle barre che si aprono a sinistra la fila si specchia come il «+».
- `spacing`: spazio tra due pallini (px dell'immagine); `scale`: moltiplicatore delle dimensioni (immagini e pallini disegnati, 1 = invariato); `size`: diametro dei pallini disegnati; `enabled: false` nasconde la paginazione.
- `maxDots` (2-50, default 9): con più pagine compare una finestra di `maxDots` pallini che segue la pagina corrente.
- Al passaggio del mouse un pallino si ingrandisce del 30% (costante interna `DotHoverScale` in `BarWindow`, non configurabile).
- Ogni pallino sta in una cella grande come il più grande tra `on` e `off`, centrato, così il passo non cambia al cambio di pagina.
- Segnaposto di `default`: `pagination_on.png` / `pagination_off.png` e le copie per verso `left_`, `down_`, `up_` (dichiarate nei blocchi `pages` di base e dei versi). `item.accent` è nel blocco `item` dello skin.json (insieme a `fontFamily` e `textColor`).
- Editor: scheda «Immagini» (due righe) e scheda «Pulsanti» (x, y, spazio, scala, diametro, massimo, casella «Mostra i pallini»); il primo pallino è trascinabile nell'anteprima di composizione come gli altri pulsanti (segnaposto azzurro).

### Valori mancanti, vuoti o a 0
Il caricamento di `skin.json` non va mai in errore per un valore sbagliato: `null`, testo al posto di un numero e campi vuoti tornano al predefinito; numeri a 0, negativi o enormi vengono riportati in un intervallo sicuro (per esempio `scale` 0,02–2, `folders.rows` 1–8, `iconPercent` 10–100, `search.fontSize` 6–80). Una skin con immagini mancanti o rovinate lascia il posto a `default` (nell'editor invece l'errore si vede). Nell'editor un campo numerico lasciato vuoto toglie la chiave (= predefinito o valore di base).

### Posizioni diverse per verso
Tutti i pulsanti (frecce, «+», campo, X) accettano `x`/`y` nel blocco del verso e quelle sostituiscono le basi. A sinistra le **frecce** hanno una regola storica: se il blocco `left` non dà loro `x`/`y`, le due frecce si specchiano **insieme** (restando nello stesso ordine); appena il blocco `left` dà `x`/`y` a una freccia, **ogni freccia si specchia da sola** (X misurata dal bordo dalla parte della testa). Trascinando una freccia nell'editor in verso «left» il passaggio avviene da sé, tenendo le frecce dove sono.

## Importare, esportare e rimuovere skin (per tutti gli utenti)
In **Impostazioni → Skin** (non serve l'editor): i pulsanti **Importa da cartella…** e **Importa da zip…**, oppure trascinando una cartella o uno zip nell'area apposita, aggiungono una skin all'elenco senza ricompilare. **Esporta in zip…** crea lo zip di una skin (incorporata o importata) da condividere con altri: chi lo riceve lo importa allo stesso modo. Per una skin esportata da una incorporata il nome suggerito è `<id>-copy.zip` (il nome dello zip o della cartella diventa l'id interno; se coincide con quello di una skin incorporata la nuova skin prende da sola un altro id, vedi sotto).
- **Cosa si accetta.** Il tema è una cartella (o uno zip) con `skin.json` e i `.png` che dichiara, tutti accanto a `skin.json`: le sottocartelle (anche `_wip`) vengono ignorate. **Zip**: vanno bene entrambe le forme, i file direttamente nella radice dello zip (`skin.json`, `head.png`, …) **oppure** dentro una sola cartella (`mio-tema/skin.json`, …, come lo fa «Estrai tutto» o «Invia a → Cartella compressa»); lo `skin.json` meno profondo decide dove stanno i file. **Cartella**: scegli la cartella che contiene `skin.json`; se scegli invece una cartella che contiene una sola sottocartella con dentro `skin.json`, si usa quella sottocartella.
- Servono almeno i file di testa e corpo dichiarati (le altre immagini obbligatorie le segnala poi l'editor, «Problemi»); il nome mostrato viene dal campo `name` (o dal nome della cartella/zip se `name` è vuoto). Il nome deve essere unico e lungo al massimo 64 caratteri: se non lo è, l'importazione non fallisce ma lo adatta (taglia a 64, aggiunge « 2», « 3»… se è già usato, anche da una skin incorporata) e un messaggio dice come si chiama ora la skin. Il nome della cartella o dello zip serve solo per l'id interno (cartella in `%APPDATA%\Meowly\themes`).
- **Nomi già usati.** Se l'id coincide con una skin incorporata (`default`, `capy`, `corgy`, `tricy`, …) l'importazione **non fallisce più**: la nuova skin viene salvata con `-2` (poi `-3`…) e un messaggio lo dice. Se coincide con un tema già importato si chiede se sovrascriverlo; rispondendo No si salva come `nome-2`.
- **Messaggi d'errore** (tutti dicono cosa fare): nessun `skin.json` nello zip o nella cartella; zip non valido o danneggiato; `skin.json` non valido (con il punto dell'errore); file dichiarati mancanti (nominati uno per uno); immagini di testa o corpo non leggibili.
- Il tema viene **copiato in `%APPDATA%\Meowly\themes\<nome>`** e resta dopo il riavvio (e nei backup). Se esiste già un tema importato con lo stesso nome, si chiede se sovrascriverlo; una skin incorporata non viene mai sovrascritta. Il pulsante **«Rimuovi»** (Impostazioni → Skin, attivo solo per le skin importate) la toglie, dopo conferma: un launcher che lo usava torna alla skin `default`. Per distribuirlo con l'app va invece messo in `assets/skin/<nome>/` e ricompilato.

**Skin di prova (`"test": true`)**: una skin che sta in `assets/skin/<nome>/` finisce nell'exe ed è «incorporata» (non si rimuove dall'app: per toglierla si cancella la cartella e si ricompila). Se è solo una prova di grafiche, aggiungi allo `skin.json` la chiave opzionale `"test": true`: in Impostazioni → Skin compare con «(prova)» dopo il nome e, invece di «incorporata», con «di prova (non base)». Senza la chiave (o con `false`) è una skin normale. La skin predefinita (cartella `default`, quella dei nuovi launcher e di ripiego) è indicata con «(default)» dopo il suo nome (il `name` dello skin.json) nell'elenco e nelle combo.
- Si può modificare con l'editor come le altre skin (i file importati sono tenuti in memoria). **«Salva su skin.json»** su un tema importato aggiorna la sua copia in `%APPDATA%\Meowly\themes\<nome>`; la cartella o lo zip d'origine non vengono più toccati.

## Modifiche non salvate (editor)
Se hai modificato una skin e non l'hai salvata, prima di **cambiare skin** nella combo, **chiudere l'editor**, **uscire da Meowly** (Esci dalla tray o dal menu dell'icona) o spegnere Windows compare un avviso con tre scelte: **Salva** (come «Salva su skin.json»), **Non salvare** (le modifiche si scartano) o **Annulla** (non succede nulla e resti dove sei). «Annulla modifiche» e «⟳» scartano le modifiche da soli, senza chiedere.

## Copia tra versi e notifiche (editor)
- **Copia ▾** (in alto, accanto al menu «Verso»): «Copia questo verso in…» (un verso o tutti gli altri) e «Prendi da…» (porta nel verso corrente tutto quello di un altro). Chiede conferma, copia anche file e «disegnata per» delle immagini, non salva su disco: «Annulla modifiche» riporta tutto com'era.
- **Notifiche**: in alto a destra compaiono schede col bordo colorato e una ✕. **Verde** = fatto (salvato, copiato…), **giallo** = avviso (valore corretto da solo, file non più presenti dopo ⟳): spariscono dopo circa 5 secondi. **Rosso** = errore (valore non valido, salvataggio non riuscito): resta finché non lo chiudi con ✕ (o finché non scompare la causa, per i valori non validi). La riga in basso resta per i suggerimenti.

## Anteprima dei tagli (editor, scheda «Corpo»)
Nella **colonna centrale**, in cima alla sezione **Corpo** (la colonna di destra mostra sempre la composizione testa+corpo), l'editor mostra il corpo del verso scelto (come lo usa la barra, con la testa a sinistra) con le linee di taglio spostabili:
- **Due linee verdi** (modo «Collega i tagli», attivo di default quando `capLeft = tileFrom` e la coda inizia dove finisce `tileTo`): la prima è il taglio della parte iniziale / inizio del tratto ripetuto, la seconda la fine del tratto / inizio della coda; entrambe con il triangolino **sopra**. Zone colorate: arancio = parti che non si ripetono, verde = tratto ripetuto.
- Togliendo la spunta compaiono **quattro linee**: le due del tratto ripetuto, `tileFrom` e `tileTo`, sono **verdi con il triangolino sopra**; le altre due hanno il triangolino **sotto**: oro `capLeft` e magenta inizio della coda (`capRight` contato dal bordo destro). Così nessuna coppia (parte iniziale + inizio ripetizione, fine ripetizione + coda) usa lo stesso colore.
- Ogni linea ha una **maniglia triangolare fuori dall'immagine**: in alto (▼) per le due verdi, in basso (▲) per la gialla e la magenta; così si capisce quale si muove anche quando le linee si sovrappongono. Quella scelta ha il triangolo bordato di bianco e il suo nome e valore compaiono, in piccolo, al centro sotto il grafico.
- Si trascinano a scatti di **1 px dell'immagine**; con una linea scelta, le frecce ← → la spostano di 1 px (Maiusc = 10, Ctrl+Maiusc = 50). Al rilascio i numeri vanno nei campi e nello `skin.json` del verso, e la barra si aggiorna.
- **Zoom**: «Adatta» (default: l'immagine intera nella larghezza disponibile), «−» «+», «1:1», Ctrl+rotella (centrato sul cursore). Sopra 200% i pixel si vedono netti. La rotella senza Ctrl scorre.
- I valori scritti nei campi numerici si vedono subito come linee.

## Scheda «Immagini» (selezione dei file)
Per ogni verso (menu «Verso») e per testa, corpo, freccia verso la testa, freccia verso la coda pulsante «+», campo di ricerca e X della ricerca ci sono due menu: il **file** e «**disegnata per**» (right/left/down/up). Il menu del file elenca le immagini realmente presenti: nella cartella `assets/skin/<nome>` (primo livello, mai le sottocartelle `_wip`), oppure nel tema importato. «(vuoto)» toglie la chiave dal json (nei versi: eredita dal base); un file dichiarato ma assente compare come «nome (mancante)». Testa e corpo di base non possono restare vuoti. Finché l'editor è aperto le immagini si leggono da quella cartella, così si vedono anche i file appena aggiunti senza ricompilare; alla chiusura tornano quelle compilate.

## Scheda «Testa» (composizione)
- **Anteprima di composizione**: la testa (riquadro azzurro) con il corpo (arancio) come stanno nel verso scelto (a sinistra specchiato, in verticale ruotato). Il corpo si **trascina** a scatti di 1 px dell'immagine (frecce = 1 px, Maiusc = 10, Ctrl+Maiusc = 50; zoom con «−», «+», «Adatta» o Ctrl+rotella): i valori vanno nello `skin.json` del verso (`offsetX/offsetY` a destra, `offsetXLeft/offsetYLeft` a sinistra, `along/across` in basso e in alto; `across` vuoto = centrato).
- **Pulsanti trascinabili** (3.2): sopra il corpo si vedono anche le frecce (verde), il «+» (magenta), il campo di ricerca (oro) e la sua X (rosso); si trascinano e i loro `x`/`y` vanno nel blocco del verso scelto (a destra: primo livello). Le posizioni usano le stesse formule della barra e come origine il centro della prima icona di un launcher di file; l'anteprima è a vista.
- **Selezione e pan**: un clic su corpo o pulsante lo seleziona (riquadro giallo pieno): le frecce lo spostano di 1 px (Maiusc = 10, **Ctrl+Maiusc = 50**). Lo sfondo si trascina per scorrere la vista (anche con il tasto centrale). All'apertura lo zoom è adattato all'insieme testa + corpo + pulsanti.
- **Selezione multipla** (24/12): **Ctrl+clic** o **Maiusc+clic** aggiunge/toglie un elemento dalla selezione; **Maiusc+trascina sullo sfondo** disegna un riquadro e seleziona gli elementi che ci stanno interamente dentro (con Ctrl si aggiungono a quelli già scelti); **Ctrl+A** = tutti, **Esc** = solo il corpo. Trascinando uno dei selezionati (o con le frecce) si muovono tutti insieme; un clic senza spostare su uno dei selezionati lascia solo lui. Con più elementi compare un riquadro bianco tratteggiato attorno all'insieme.
- **Calamita e linee guida**: mentre trascini, lati e centri (orizzontali e verticali) dell'insieme che si muove si agganciano a quelli degli elementi fermi (testa, corpo, pulsanti non selezionati) entro 6 pixel a schermo; le **linee rosa** mostrano cosa coincide. **Alt** premuto la esclude per quel trascinamento; la casella «Calamita» la spegne del tutto. Se il corpo è tra i selezionati i suoi pulsanti si muovono con lui, quindi i bersagli sono la sola testa. Le frecce da tastiera non agganciano.
- **Allinea / distribuisci** (barra sopra l'anteprima; attivi con almeno 2 elementi selezionati, la distribuzione con almeno 3): allinea a sinistra, al centro verticale (centri sulla stessa linea verticale), a destra, in alto, al centro orizzontale, in basso, rispetto al riquadro che contiene la selezione; **distribuisci** in orizzontale/verticale: ordinati per posizione, il primo e l'ultimo restano fermi e gli spazi tra i lati diventano uguali. Gli spostamenti sono in pixel interi (un centro a mezzo pixel si arrotonda). Il corpo ha i pulsanti «sopra»: se corpo e pulsanti sono selezionati insieme, i pulsanti si muovono rispetto al corpo (cambiano `x`/`y`), mentre una semplice traslazione del gruppo non tocca gli `x`/`y`. A sinistra, allineare le frecce le rende «proprie» (ne scrive le posizioni, come trascinarle).
- **Scala**: cursore + numero (chiave `scale`, unità per pixel immagine). Sotto, la misura reale: dimensioni della testa e spessore della barra in unità (pixel a schermo con zoom di Windows al 100%), la testa a grandezza naturale e un righello da 0 a 300.
- **Avanzate**: gli stessi valori di posizione in campi numerici.

## Pulsante «⟳» (rileggi)
In basso, accanto a «Annulla modifiche»: rilegge da disco lo `skin.json` e l'elenco delle immagini (per i temi importati, rilegge la cartella o lo zip d'origine). Serve se hai modificato il json a mano o aggiunto/tolto immagini: ogni file dichiarato (base e blocchi dei versi) che non esiste più viene **svuotato** (insieme al suo `drawn`); se manca la testa o il corpo di base resta com'è e compare un avviso. Le modifiche non salvate nell'editor si perdono.

## Controllo di completezza (editor)
In alto, accanto a «Copia ▾», c'è un pulsante: **verde** «✓ Skin completa», oppure **arancio** «⚠ Problemi (n)». Cliccando «Problemi» si apre l'elenco: scegliendo una voce l'editor passa alla sezione (e al verso) da sistemare; le voci senza sezione (come il nome non valido) dicono cosa correggere (campo Nome). Per ogni skin sono obbligatorie, nella parte base (i versi le ereditano), le **sette immagini**: testa, corpo, freccia verso la testa, freccia verso la coda, pulsante +, campo di ricerca e X della ricerca. Il controllo segnala inoltre: nome (`name`) vuoto, più lungo di 64 caratteri o già usato da un'altra skin, file dichiarato ma assente (anche nei blocchi `left`/`down`/`up`), tagli del corpo incoerenti (parte iniziale + coda oltre la larghezza, «Ripeti fino a» ≤ «Ripeti da»). Nella scheda Immagini le righe obbligatorie non hanno «(vuoto)» e quelle mancanti hanno il bordo rosso; la scheda porta il segno ⚠. Il controllo si aggiorna a ogni modifica e dopo «⟳».

## Scala della sola testa (`head.scale`)
```json
"head": { "file": "head.png", "scale": 0.7 }
```
Moltiplicatore sulla scala generale (`scale`) applicato **solo alla testa**: 1 = uguale (predefinito), 0,5 = metà, ammesso 0,05–5. Corpo, frecce, «+», ricerca e le distanze non cambiano. Utile quando l'immagine della testa è più grande (o più piccola) del solito. Le distanze del corpo sono in unità della skin: la testa si ridimensiona dal suo angolo alto-sinistro e il corpo resta dov'è. Nell'editor: scheda **Testa**, cursore «Scala della testa».

## Scala del corpo (`body.scale`)
```json
"body": { "file": "body.png", "scale": 0.8 }
```
Moltiplicatore sulla scala generale applicato al **corpo e a ciò che si misura su di esso**: dimensioni, tagli (`capLeft/capRight`, tratto ripetuto), `content.*`, distanze dalla testa (`offsetX/Y`, `along`, `across`), `paddingLeft` e le **posizioni** X/Y di frecce, «+», ricerca e X. Le icone si adattano da sole. Restano 1:1 le dimensioni dei pulsanti, i testi e i valori in unità (`files.padding`, spazi e font delle cartelle). 1 = uguale (predefinito), ammesso 0,05–5. Le distanze del corpo sono in pixel del corpo. Nell'editor: scheda **Testa**, cursori «Scala della testa» e «Scala del corpo».

## Pet (launcher nascosto, 23/12)
Il launcher di tipo «Pet» (si sblocca con Ctrl+Maiusc+E, vedi [PET.md](../PET.md)) mostra un'immagine **1:1**: niente tagli (`capLeft/capRight`), niente tratto ripetuto, niente contenuto. Blocco opzionale in `skin.json`:
```json
"pet": { "file": "pet.png", "drawn": "right" }
```
- `drawn`: per quale verso è disegnata (come `body.drawn`); se diverso dal verso di apertura viene specchiata o ruotata.
- Come per il corpo, ogni verso può avere il suo file nel blocco del verso: `"left": { "pet": { "file": "left_pet.png" } }`, idem `down` e `up` (in quel blocco `drawn` è il verso stesso). Quindi fino a quattro immagini.
- Misura: pixel dell'immagine × `scale`. Le distanze dalla testa sono quelle del corpo (`body.offsetX/Y`, `offsetXLeft/YLeft`, `along`, `across`).
- **Senza blocco `pet` o con file mancante** si usa `body` intero così com'è (lunghezza naturale dell'immagine, senza taglio né ripetizione). Il Pet è facoltativo: non conta tra le sette immagini obbligatorie.
- L'editor non ha ancora una scheda Pet: per ora il blocco si scrive a mano nello `skin.json` (non provato che l'editor lo conservi al salvataggio: controllare).

## Categorie (`categories`)
Chiave opzionale alla radice dello skin.json: elenco di tag per filtrare le skin nelle Impostazioni (combo «Categoria»: Tutte + quelle esistenti). Esempio: `"categories": ["Animals", "Cats"]`. Massimo 8 per skin, 24 caratteri ciascuna, i doppioni (maiuscole/minuscole uguali) si tolgono. Senza il campo la skin compare solo in «Tutte». Nell'editor si gestiscono a tag (riga «Categorie»).

**«People» non è distribuita:** le cartelle `ale`, `ema`, `mamu`, `matty` sono in `.gitignore` e `publish.cmd` le esclude dall'exe (`-p:ExcludePeople=true`; `publish-ale.cmd` (locale, non in git) le include per la versione personale); esistono solo sul PC di sviluppo. Se mancano l'app funziona normalmente.

**«People» è nascosta:** le skin con la categoria `People` non compaiono in nessun elenco (Impostazioni, editor) finché non si preme **Ctrl+Maiusc+P** nelle Impostazioni (sblocco permanente, `general.peopleUnlocked`). Prima dello sblocco un launcher che le usa mostra la skin predefinita (il nome salvato resta). La categoria non compare nemmeno nella galleria del README (`tools/gen_skins_table.py`, costante `HIDDEN`).

## Completa (`complete`)
Chiave opzionale alla radice: `"complete": true` è un'annotazione per chi prepara le skin (completa/pubblicabile). Predefinito `false`, presente in tutte le skin. Solo editor e Skin browser: non cambia nulla nell'app.

## Realistic (`realistic`)
Chiave opzionale alla radice dello skin.json: `"realistic": true` segna le skin di persone, personaggi o oggetti reali da film e serie (non disegni). Predefinito `false`; presente in tutte le skin del repository (true per ora per la categoria **TV**). È solo un'etichetta: non cambia l'aspetto. Compare nell'editor (casella sotto le categorie) e nei filtri dello **Skin browser** (solo dall'editor: pulsante o Ctrl+Maiusc+B), la tabella dove cartella, nome, categorie e `realistic` di tutte le skin si modificano e si applicano ai file (vedi CHANGELOG).

## Cartelle: solo orizzontali
Dal 23/12 i launcher di cartelle si aprono solo in orizzontale (versi `right`/`left`): i blocchi `down`/`up` valgono per i launcher di file verticali. Il vecchio controllo «spazio per i nomi in verticale» dell'editor e la chiave `folders.itemHeight` (rimossa dal codice) non servono più.

## Sviluppo dal repository: quale skin.json si legge
Lavorando dal repository (exe in `src/Meowly/bin/...`, con `Meowly.sln` a monte), l'app legge lo `skin.json` direttamente da `assets/skin/<nome>/`, non dalla copia incorporata: le modifiche salvate dall'editor si vedono al riavvio anche se la build non ha rigenerato le risorse. Le immagini restano quelle incorporate (ricompila per vederle cambiare). Un exe pubblicato o copiato altrove usa sempre le skin incorporate.
