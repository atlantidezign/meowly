# Documentazione di Meowly (1.0.0)

| Se vuoi… | Leggi |
|---|---|
| use Meowly (launchers, bars, search, settings, backup; English, built into the app: Settings → «?» → manual) | [USER_GUIDE.md](USER_GUIDE.md) |
| usare Meowly (guida in italiano, anch'essa nell'app) | [it/GUIDA_UTENTE.md](it/GUIDA_UTENTE.md) |
| create or edit a skin, use the parameters editor, import themes (English; italiano: [it/SKINS.md](it/SKINS.md)) | [SKINS.md](SKINS.md) |
| capire come è fatto il codice (finestre, servizi, configurazione) | [ARCHITETTURA.md](ARCHITETTURA.md) |
| see what changed (English; italiano fino al 27/12: [it/CHANGELOG.md](it/CHANGELOG.md)) | [CHANGELOG.md](CHANGELOG.md) |
| compilare, pubblicare e firmare l'exe | [README.md](../README.md) (Build, Signing) e [ARCHITETTURA.md](ARCHITETTURA.md#pubblicazione-e-firma-dellexe) |
| la proposta del launcher «Pet» (idea, non ancora implementata) | [PET.md](PET.md) |
| riprendere il lavoro: decisioni, regole, stato | [STATO.md](STATO.md) |
| sapere cosa resta da fare o da provare | [TODO.md](TODO.md) |

## Per chi crea le skin, in breve
1. Una skin è la cartella `assets/skin/<nome>/` con `skin.json` e le immagini `.png` (testa, corpo, due frecce, «+», campo di ricerca e X). Tutte e sette sono **obbligatorie**.
2. Nelle Impostazioni premi **Ctrl+Maiusc+E**: l'editor dei parametri mostra cosa manca (banner verde/arancio), permette di scegliere le immagini, comporre testa e corpo trascinando, regolare scala, tagli, margini, testo e linee, e salvare lo `skin.json`.
3. Per provare un tema senza ricompilare: **Impostazioni → Skin → Importa** (cartella o zip); per condividerlo, **Esporta in zip**.
4. I dettagli sono in [SKINS.md](SKINS.md).

## Screenshot
Le immagini per la guida si faranno più avanti con dati di esempio (non reali): elenco in [TODO.md](TODO.md#screenshot-da-fare-più-avanti-con-dati-finti).
