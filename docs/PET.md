# Launcher «Pet» (proposta, 23/12/2026)

**Stato: IMPLEMENTATO (23/12), compila nel controllo C#, da provare su Windows.** Vedi CHANGELOG «Launcher Pet».

## Decisione 24/12: niente tamagotchi, il Pet è il banco di prova del corpo
Senza `pet*.png` il Pet mostra il **corpo vero** e, al passaggio del mouse, una **maniglia** oltre la fine del corpo (lato coda) per allungarlo/accorciarlo a mano e vedere come vanno tagli e ripetizioni. La lunghezza è ricordata in `launchers[].petLength` (0 = naturale). Con `pet*.png` resta l'immagine 1:1 fissa, senza maniglia. Con `pet*.png` il Pet non ha maniglia.

## Decisioni di Alessandro (23/12, sostituiscono quanto sotto dove diverso)
- **Sblocco come l'editor:** niente gesto segreto. **Ctrl+Maiusc+E** (nelle Impostazioni) sblocca la possibilità di scegliere «Pet» nella combo del tipo di «Nuovo…».
- **Tutte le direzioni**, come i launcher di file (orizzontale e verticale): quattro immagini `pet.png`, `left_pet.png`, `down_pet.png`, `up_pet.png`, una per verso di apertura. Il combo Orientamento resta attivo.
- **Le immagini pet per ora non ci sono.** Senza di esse si usa il **corpo così com'è** (non il minimo: lunghezza naturale dell'immagine, tenendo conto delle distanze dalla testa già nella skin, che restano valide); con `pet*.png` si usa quella, sempre 1:1.

## Cos'è
Un terzo tipo di launcher, oltre a `files` e `folders`. Non è un launcher vero: niente icone, niente pulsanti (frecce, «+»), niente ricerca, niente scorrimento, niente trascinamento di elementi. Il corpo si allunga/accorcia solo con la maniglia (senza `pet*.png`, vedi sopra). La testa si clicca e si apre un'immagine **1:1** (il «pet»), si richiude con un altro clic.

## Idee scartate
- **Niente tamagotchi** e niente elementi collezionabili/scaricabili/acquistabili dentro il Pet (decisione 24/12): il Pet resta il banco di prova del corpo (maniglia di allungamento).
- Il tipo resta **nascosto** (si sblocca con Ctrl+Maiusc+E) e non è descritto nella guida utente.

## Come si crea (sblocco)
Raccomandato: gesto segreto + chiave nel config.
- Il tipo Pet non compare in «Nuovo…» (che oggi chiede File/Cartelle) finché `general.petUnlocked` è falso.
- Si sblocca con un **gesto nascosto** (es. 7 clic sul logo nella scheda «?»), che mette `general.petUnlocked = true` e mostra un avviso. Si può anche mettere a mano la chiave nel `config.json`.
- Una volta sbloccato resta (è nel config; il backup lo porta con sé). Alternative scartate: codice da digitare (più macchinoso), scorciatoia da tastiera (si scopre troppo facilmente).
- Un launcher Pet già nel config si carica sempre, anche se la chiave è falsa (non si perdono dati).

## Config (versione 3, additivo)
- `launchers[].type`: nuovo valore `"pet"`. `items` vuoto e ignorato; `iconScale`, `spacing`, `searchEnabled` ignorati.
- `general.petUnlocked` (bool, predefinito falso).
- La versione resta 3; `ConfigService` (riga ~219 oggi riporta ogni tipo sconosciuto a `files`) deve accettare `pet`. Una versione vecchia dell'app che legge un config con `pet` lo trasformerebbe in `files`: accettabile.
- Orientamento: solo **orizzontale** (come le cartelle, decisione 23/12). Il combo Orientamento resta bloccato.

## skin.json
Nuovo blocco opzionale `pet`, senza tile né contenuto:
```json
"pet": { "file": "pet.png", "drawn": "right", "offsetX": 0, "offsetY": 0 }
```
- Immagine mostrata a scala `scale` della skin, **senza tagli né ripetizioni**: larghezza = quella dell'immagine.
- Versi: `pet.png` (apre a destra) e, se disegnata apposta, `left_pet.png` (apre a sinistra, testa a destra del monitor). Senza `left_pet.png` si specchia `pet.png` come già per il corpo. Con `down_pet.png` / `up_pet.png` si potranno aggiungere i versi verticali, **solo se un giorno il pet potrà essere verticale** (oggi no).
- **Immagini dedicate: consigliato.** Il corpo attuale ha code e parte ripetuta, non ha senso come immagine unica 1:1. Alessandro disegna `pet.png` (e opzionale `left_pet.png`) per ogni skin che lo vuole.
- **Ripiego**: se la skin non ha il blocco `pet`, si usa il corpo alla lunghezza minima (coda sinistra + coda destra, senza tile): il pet funziona ovunque anche senza grafica nuova.
- Il pet è **facoltativo**: non rientra nelle sette immagini obbligatorie, il controllo di completezza dell'editor non lo segnala.

## Codice
- `LauncherModel.Type == "pet"`; `SkinDef.Pet` (nuova classe `SkinPet`) + caricamento/sanificazione in `SkinService` (ripiego sul corpo minimo).
- `BarWindow` con **modalità Pet** (consigliata, invece di una finestra nuova): riusa lato (apre a sinistra se la testa è nella metà destra), posizione, animazione di larghezza (coda per prima, 260/200 ms), lampeggio, sempre in primo piano. In modalità Pet: `BuildStrip` vuoto, `ComputeLayout` restituisce la larghezza dell'immagine, frecce/«+»/ricerca nascosti, drop e menu elementi disabilitati, niente scorrimento.
- `AnchorWindow`: nessuna modifica (apri/chiudi esiste già). `AppController.ToggleBar`: invariato.
- Punti che oggi ragionano «non cartelle = file» e vanno resi espliciti: `SettingsWindow.cs` riga ~528 (`files = Type != "folders"`), `BarWindow` righe ~445, ~649, ~940, ~1034, ~1052.
- Posizione: la barra Pet si piazza come le altre (testa sempre visibile, mai fuori dal desktop, launcher non sovrapposti).

## Impostazioni
Per un launcher Pet: **nome, skin, posizione (monitor, X/Y), Trova (lampeggio), sposta su/giù, rinomina, elimina**. Nascosti: orientamento, dimensione icone, spazio, ricerca, tutta la colonna elementi (al suo posto una riga di testo «Il Pet non ha elementi, per ora»). Nuovo → il tipo Pet solo se sbloccato.

## Editor skin
Fase 2, non obbligatoria al primo giro: scheda «Pet» con scelta dell'immagine (e `left_`), offset X/Y e anteprima 1:1. Prima basta il `skin.json` a mano (blocco `pet`) e documentarlo in SKINS.md. L'editor è solo in italiano (standby traduzioni).

## Impatto su file e cartelle
Nessun cambio di comportamento: stessa logica, solo condizioni rese esplicite. Rischio: un `type` non gestito altrove cade nel ramo «file». Da riguardare ogni uso di `Type`.

## Rischi
- `BarWindow` è grande (57 KB): le condizioni di modalità Pet vanno tenute poche e raccolte.
- Non verificabile qui: XAML/posizionamento reale; solo controllo C# (0 errori). Tutto da provare su Windows.
- Immagine pet più larga dello schermo o d'altezza diversa dal corpo: limitare a 1:1 ma tenerla dentro il desktop.
- Config con `pet` letto da versioni vecchie: diventa `files`.
- Grafica: serve il disegno di `pet.png` (e `left_pet.png`); il ripiego sul corpo minimo è brutto ma funziona.

## Stima passi (dopo il via)
1. Modello, config, sblocco (`petUnlocked`, gesto nella scheda «?», nuovo tipo in «Nuovo…»), Loc it/en: piccolo.
2. `SkinPet` in `SkinService` (parsing, sanificazione, ripiego): piccolo.
3. `BarWindow` modalità Pet (layout, nascondere i controlli, apertura/chiusura): medio, il passo più delicato.
4. Impostazioni per il tipo Pet: piccolo.
5. Documenti (SKINS, GUIDA it+en, CHANGELOG, ARCHITETTURA) e controllo C#: piccolo.
6. Facoltativo: scheda Pet nell'editor skin.
Da provare su Windows alla fine.

## Domande per Alessandro
1. Va bene sbloccarlo con il gesto segreto nella scheda «?» (+ chiave nel config)?
2. Per ora solo orizzontale (come le cartelle)?
3. Disegnerai `pet.png` (+ `left_pet.png`) per Meow, o parto con il ripiego sul corpo minimo?
