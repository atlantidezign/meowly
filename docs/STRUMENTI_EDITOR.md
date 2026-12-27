---
name: Strumenti editor
description: Build normale/editor/privata: simboli EDITOR_BUILD e PRIVATE_BUILD
---

# Build: normale, editor, privata

| Script | EDITOR_BUILD | PRIVATE_BUILD | Per chi |
|---|---|---|---|
| `publish.cmd` | no | no | utenti (normale, pubblica) |
| `publish-editor.cmd` | sì | no | chi crea skin |
| script locale non tracciato | sì | sì | build completa privata |
| `build.cmd`, `run.cmd`, IDE | sì | sì | sviluppo |

- csproj: proprietà `EditorBuild` / `PrivateBuild` (default `true`) -> simboli. Gli script publish passano `false` salvo variabili `MEOWLY_INCLUDE_EDITOR` / `MEOWLY_INCLUDE_PRIVATE`. L'elenco dei contenuti privati sta in `tools/private.local.props` (non tracciato).
- **EDITOR_BUILD**: editor skin (Ctrl+Maiusc+E in Impostazioni e sull'icona), skin browser (Ctrl+Maiusc+B), tipo launcher Pet (sblocco con Ctrl+Maiusc+E). File interi sotto `#if`: SkinEditorWindow, SkinBrowserWindow, ComposePreview, CutPreview, SkinService.Admin (senza simbolo resta uno stub con BuiltInIds/BinaryId/MetaOf).
- **PRIVATE_BUILD**: le skin nascoste sono sempre sbloccate; senza, restano nascoste.
- Un launcher Pet già in una config funziona anche senza EDITOR_BUILD.
- Compile check: tutte le combinazioni, 0 errori; XAML, risorse e .cmd non verificabili senza Windows.

## Testo rimosso dalle guide pubbliche (descriveva gli strumenti nascosti)

### da docs/it/GUIDA_UTENTE.md

- **Editor delle skin** (Ctrl+Maiusc+E nelle Impostazioni, per chi crea skin): se hai modifiche non salvate, prima di cambiare skin, chiudere l'editor o uscire da Meowly compare un avviso: **Salva**, **Non salvare** o **Annulla**.
  Nell'anteprima di composizione si possono scegliere più elementi (Ctrl/Maiusc+clic, o Maiusc+trascina sullo sfondo; Ctrl+A = tutti) e spostarli insieme; la calamita mostra linee rosa quando i lati o i centri coincidono (Alt = senza calamita); i pulsanti sopra l'anteprima allineano e distribuiscono la selezione. Frecce = 1 px, Maiusc = 10, Ctrl+Maiusc = 50. I pulsanti seguono il corpo quando lo sposti.
  **Tagli del corpo**: nel grafico dei tagli le linee **verdi con il triangolino sopra** sono l'inizio e la fine del tratto ripetuto; la fine della parte iniziale (oro) e l'inizio della coda (magenta) hanno il triangolino **sotto**. Con «Collega i tagli» restano due linee. Nei campi numerici Ctrl+Maiusc+freccia = ×100.
  **Pet** (tipo nascosto, si sblocca con Ctrl+Maiusc+E): senza immagini proprie mostra il corpo vero; al passaggio del mouse compare una **maniglia** oltre la coda: trascinala per allungare o accorciare il corpo e provare tagli e ripetizioni. La lunghezza viene ricordata.

### da docs/USER_GUIDE.md

- **Skin editor** (Ctrl+Shift+E in Settings, for skin authors): if you have unsaved changes, you are asked before switching skin, closing the editor or quitting Meowly: **Save**, **Don't save** or **Cancel**.
  In the composition preview you can pick several elements (Ctrl/Shift+click, or Shift+drag on the background; Ctrl+A = all) and move them together; snapping shows pink guide lines when sides or centres line up (hold Alt to turn it off); the buttons above the preview align and distribute the selection. Arrow keys = 1 px, Shift = 10, Ctrl+Shift = 50. Buttons follow the body when you move it.
  **Body cuts**: in the cuts chart the **green lines with the triangle on top** are the start and end of the repeated section; the end of the first part (gold) and the start of the tail (magenta) have the triangle **below**. With "Link the cuts" only two lines remain. In number fields Ctrl+Shift+arrow = ×100.
  **Pet** (hidden type, unlocked with Ctrl+Shift+E): with no images of its own it shows the real body; hovering shows a **handle** past the tail: drag it to lengthen or shorten the body and test cuts and repetitions. The length is remembered.
