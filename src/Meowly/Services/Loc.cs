using System;
using System.Collections.Generic;
using System.Globalization;

namespace Meowly.Services;

/// <summary>
/// Testi dell'interfaccia in italiano e inglese. "auto" segue la lingua di Windows (altrimenti inglese).
/// Per aggiungere una lingua: una nuova colonna in <see cref="Table"/> e il suo codice in <see cref="Languages"/>.
/// </summary>
public static class Loc
{
    public static readonly string[] Languages = { "it", "en" };
    public static string Language { get; private set; } = "en";

    /// <summary>Imposta la lingua ("auto", "it", "en").</summary>
    public static void Apply(string setting)
    {
        Language = Array.IndexOf(Languages, setting) >= 0 ? setting : Detect();
    }

    static string Detect()
    {
        var two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        return Array.IndexOf(Languages, two) >= 0 ? two : "en";
    }

    public static string T(string key, params object[] args)
    {
        string s = key;
        if (Table.TryGetValue(key, out var v)) s = Language == "it" ? v.It : v.En;
        return args.Length > 0 ? string.Format(s, args) : s;
    }

    record Pair(string It, string En);
    static Dictionary<string, Pair> Table => _t ??= Build();
    static Dictionary<string, Pair>? _t;

    static Dictionary<string, Pair> Build()
    {
        var d = new Dictionary<string, Pair>();
        void A(string k, string it, string en) => d[k] = new Pair(it, en);

        // comuni
        A("ok", "OK", "OK"); A("cancel", "Annulla", "Cancel"); A("yes", "Sì", "Yes"); A("no", "No", "No");
        A("close", "Chiudi", "Close"); A("save", "Salva", "Save");
        A("ed.dirty", "La skin «{0}» ha modifiche non salvate nell'editor. Vuoi salvarle prima di procedere?", "Skin \"{0}\" has unsaved changes in the editor. Do you want to save them before continuing?");
        A("ed.saveBtn", "Salva", "Save"); A("ed.dontSave", "Non salvare", "Don't save");
        // tray / menu generali
        A("menu.toggle", "Apri / chiudi barra", "Open / close bar"); A("menu.settings", "Impostazioni…", "Settings…");
        A("menu.about", "Informazioni su Meowly", "About Meowly"); A("menu.exit", "Esci", "Exit");
        // barra
        A("bar.hintFiles", "Trascina qui i file", "Drop files here"); A("bar.hintFolders", "Trascina qui le cartelle", "Drop folders here");
        A("bar.onlyFiles", "Questo launcher accetta solo file: {0} elemento/i ignorato/i.", "This launcher only accepts files: {0} item(s) ignored.");
        A("bar.onlyFolders", "Questo launcher accetta solo cartelle: {0} elemento/i ignorato/i.", "This launcher only accepts folders: {0} item(s) ignored.");
        A("lch.typeQ", "Che tipo di launcher vuoi creare?", "What kind of launcher do you want to create?");
        A("lch.typeFiles", "File", "Files"); A("lch.typeFolders", "Cartelle", "Folders");
        A("skin.peopleUnlocked", "Skin «People» sbloccate: ora compaiono negli elenchi.", "“People” skins unlocked: they now show up in the lists."); A("skin.peopleAlready", "Le skin «People» sono già sbloccate.", "“People” skins are already unlocked.");
        A("lch.typePet", "Pet", "Pet"); A("lch.petUnlocked", "Tipo di launcher «Pet» sbloccato: ora lo trovi tra le scelte di «Nuovo».", "Launcher type “Pet” unlocked: you will now find it when creating a new launcher.");
        A("set.petNote", "Un simpatico amico per il desktop.", "A friendly buddy for your desktop.");
        A("set.type", "Tipo", "Type"); A("set.iconScale", "Dimensione icone %", "Icon size %"); A("set.spacing", "Spazio tra le icone", "Icon spacing");
        A("set.scrolling", "Scorrimento e suggerimenti", "Scrolling and tooltips");
        A("set.scrollRepeat", "Ripetizione freccia (ms)", "Arrow repeat (ms)"); A("set.arrowItems", "Scorrimento con le frecce: icone per clic (0 = una pagina)", "Arrow scrolling: icons per click (0 = one page)"); A("set.wheelLines", "Passi per scatto della rotellina (0 = come Windows)", "Steps per wheel notch (0 = as Windows)");
        A("set.tooltipDelay", "Ritardo del suggerimento (ms)", "Tooltip delay (ms)");
        A("set.tabSkins", "Skin", "Skins");
        A("skin.list", "Skin installate", "Installed skins"); A("skin.builtin", "incorporata", "built-in"); A("skin.default", "(default)", "(default)"); A("skin.test", "(prova)", "(test)"); A("skin.testKind", "di prova (non base)", "test skin (not a base one)"); A("skin.imported", "importata", "imported");
        A("skin.import", "Importa da cartella…", "Import from folder…"); A("skin.importZip", "Importa da zip…", "Import from zip…");
        A("cat.all", "Tutte", "All"); A("cat.none", "nessuna categoria", "no category"); A("cat.add", "Aggiungi categoria", "Add category"); A("cat.remove", "Togli la categoria", "Remove category");
        A("cat.label", "Categoria", "Category"); A("skin.cats", "Categorie", "Categories"); A("skin.catsBuiltIn", "Per cambiare le categorie di una skin incorporata usa l'editor (Ctrl+Maiusc+E) e salva lo skin.json.", "To change the categories of a built-in skin use the editor (Ctrl+Shift+E) and save its skin.json.");
        // Skin browser
        A("ed.previewEdit", "Modificabile nell'anteprima: trascina l'elemento nella colonna di destra (i campi numerici si aggiornano).", "Editable in the preview: drag the element in the right-hand column (the number fields update).");
        A("sb.open", "Skin browser…", "Skin browser…"); A("sb.openTip", "Tabella di tutte le skin: cartella, nome, categorie, realistic (Ctrl+Maiusc+B).", "Table of all skins: folder, name, categories, realistic (Ctrl+Shift+B).");
        A("sb.realTip", "Skin «realistic» (personaggi o oggetti reali, da film o serie): è solo un'etichetta per filtrare nello Skin browser. Campo «realistic» dello skin.json.", "\"Realistic\" skin (real people or objects, from movies or series): just a label for filtering in the Skin browser. The \"realistic\" field of skin.json.");
        A("sb.col.complete", "Completa", "Complete"); A("sb.completeTip", "Annotazione per chi prepara le skin: la skin è completa/pubblicabile. Campo «complete» dello skin.json, usato solo dall'editor e dallo Skin browser.", "Note for skin authors: the skin is complete/publishable. The \"complete\" field of skin.json, used only by the editor and the Skin browser.");
        A("sb.f.compAll", "Completa: tutte", "Complete: all"); A("sb.f.compYes", "Solo complete", "Complete only"); A("sb.f.compNo", "Non complete", "Not complete");
        A("sb.chg.complete", "completa: {0} → {1}", "complete: {0} → {1}");
        A("sb.grp.filters", "Filtri", "Filters"); A("sb.grp.select", "Selezione", "Selection"); A("sb.grp.actions", "Modifica selezionati", "Edit selected");
        A("sb.selAll", "Seleziona tutte", "Select all"); A("sb.selNone", "Deseleziona tutte", "Deselect all");
        A("sb.selAllTip", "Seleziona tutte le righe in elenco (quelle visibili con i filtri).", "Select all listed rows (those visible with the filters).");
        A("sb.selNoneTip", "Toglie la selezione a tutte le righe.", "Clears the selection of all rows.");
        A("sb.selCatPick", "Scegli una categoria: seleziona o deseleziona le righe in elenco che la hanno.", "Pick a category: selects or deselects the listed rows that have it.");
        A("sb.selCatOn", "Seleziona", "Select"); A("sb.selCatOff", "Deseleziona", "Deselect");
        A("sb.selComp", "Completa sì", "Set complete"); A("sb.selNotComp", "Completa no", "Clear complete");
        A("sb.copy.btn", "Copia verso base negli altri 3", "Copy base verse to the other 3");
        A("sb.copy.tip", "Procedura: per le skin selezionate (non la predefinita) copia le impostazioni del verso base negli altri tre versi (sinistra, basso, alto), come «Copia questo verso in… > Tutti gli altri versi» dell'editor. Scrive subito su disco.", "Procedure: for the selected skins (not the default one) copies the base verse settings into the other three verses (left, down, up), like the editor's \"Copy this verse to… > All other verses\". Writes to disk immediately.");
        A("sb.copy.none", "Nessuna skin selezionata a cui si possa applicare (la predefinita e quelle in sola lettura sono escluse).", "No selected skin it can be applied to (the default one and read-only ones are excluded).");
        A("sb.copy.confirm", "Copio il verso base negli altri 3 versi (sinistra, basso, alto) di {0} skin?", "Copy the base verse into the other 3 verses (left, down, up) of {0} skin(s)?");
        A("sb.copy.warn", "I valori che quei versi hanno ora vengono sostituiti. La modifica viene scritta subito su disco (non passa da «Applica»).", "The values those verses have now are replaced. The change is written to disk immediately (it does not go through \"Apply\").");
        A("sb.copy.repo", "Per le skin incorporate cambia lo skin.json nel repository.", "For built-in skins this changes the skin.json in the repository.");
        A("sb.copy.done", "Verso base copiato negli altri 3 versi di {0} skin.", "Base verse copied into the other 3 verses of {0} skin(s).");
        A("sb.err.copyDefault", "La skin predefinita non si tocca.", "The default skin is left alone.");
        A("sb.sel.realYes", "Realistic sì", "Realistic: yes"); A("sb.sel.realNo", "Realistic no", "Realistic: no");
        A("sb.sel.compYes", "Completa sì", "Complete: yes"); A("sb.sel.compNo", "Completa no", "Complete: no");
        A("sb.sel.flagTip", "Seleziona o deseleziona le righe in elenco con il valore scelto.", "Selects or deselects the listed rows with the chosen value.");
        A("sb.title", "Skin browser", "Skin browser");
        A("sb.col.head", "Testa", "Head"); A("sb.col.body", "Corpo", "Body"); A("sb.col.folder", "Cartella", "Folder"); A("sb.col.name", "Nome", "Name");
        A("sb.col.cats", "Categorie", "Categories"); A("sb.col.origin", "Origine", "Origin"); A("sb.sortTip", "Clic per ordinare (di nuovo per invertire)", "Click to sort (again to reverse)");
        A("sb.searchLbl", "Cerca", "Search"); A("sb.search", "Cerca in cartella, nome e categorie", "Search folder, name and categories");
        A("sb.f.realAll", "Realistic: tutte", "Realistic: all"); A("sb.f.realYes", "Solo realistic", "Realistic only"); A("sb.f.realNo", "Non realistic", "Not realistic");
        A("sb.f.kindAll", "Origine: tutte", "Origin: all"); A("sb.f.modified", "Solo modificate", "Modified only");
        A("sb.count", "{0} di {1} skin · {2} modificate", "{0} of {1} skins · {2} modified");
        A("sb.sel", "{0} selezionate", "{0} selected");
        A("sb.selReal", "Realistic sì", "Set realistic"); A("sb.selNotReal", "Realistic no", "Clear realistic");
        A("sb.selRealTip", "Vale per le righe selezionate (clic sulla riga, Ctrl/Maiusc+clic per più righe, Ctrl+A per tutte quelle in elenco, Esc per deselezionare).", "Applies to the selected rows (click a row, Ctrl/Shift+click for several, Ctrl+A for all listed, Esc to deselect).");
        A("sb.selCatTip", "Scrivi o scegli una categoria, poi aggiungila o toglila alle righe selezionate.", "Type or pick a category, then add it to or remove it from the selected rows.");
        A("sb.selAddCat", "Aggiungi categoria", "Add category"); A("sb.selRemCat", "Togli categoria", "Remove category");
        A("sb.catMax", "{0} skin hanno già {1} categorie: non aggiunta.", "{0} skin(s) already have {1} categories: not added.");
        A("sb.apply", "Applica", "Apply"); A("sb.revert", "Annulla", "Revert");
        A("sb.applyAll", "Applica modificate ({0})", "Apply modified ({0})"); A("sb.applyAllShort", "Applica tutto", "Apply all"); A("sb.revertAll", "Annulla tutto", "Revert all");
        A("sb.discard", "Scarta", "Discard");
        A("sb.hint", "Modifica direttamente nelle celle: le righe modificate si evidenziano (●) e si applicano con «Applica» o tutte insieme. Cambiare la cartella rinomina davvero la cartella della skin e aggiorna i launcher che la usano.", "Edit right in the cells: modified rows are highlighted (●) and applied with \"Apply\" or all at once. Changing the folder really renames the skin folder and updates the launchers that use it.");
        A("sb.folderTip", "Nome della cartella (id) della skin: minuscole, cifre, - e _ (max {0}). Cambiarlo rinomina la cartella.", "Skin folder (id): lowercase letters, digits, - and _ (max {0}). Changing it renames the folder.");
        A("sb.chg.folder", "cartella: {0} → {1}", "folder: {0} → {1}"); A("sb.chg.name", "nome: «{0}» → «{1}»", "name: \"{0}\" → \"{1}\"");
        A("sb.chg.cats", "categorie: {0} → {1}", "categories: {0} → {1}"); A("sb.chg.real", "realistic: {0} → {1}", "realistic: {0} → {1}");
        A("sb.confirm.head", "Applico queste modifiche a {0} skin?", "Apply these changes to {0} skin(s)?");
        A("sb.confirm.more", "… e altre {0} skin.", "… and {0} more skin(s).");
        A("sb.confirm.skipped", "{0} righe con errori non vengono applicate.", "{0} row(s) with errors will not be applied.");
        A("sb.confirm.rename", "La cartella viene rinominata e i launcher che usano la skin passano al nome nuovo.", "The folder is renamed and the launchers using the skin switch to the new name.");
        A("sb.confirm.builtinRename", "Attenzione: rinominare la cartella di una skin incorporata cambia anche il repository (assets/skin): poi serve «git mv»/commit, e va ricompilata l'app. Finché non si ricompila, e se riavvii prima di farlo, i launcher che la usano mostrano la skin predefinita. I launcher vengono comunque aggiornati al nome nuovo.", "Careful: renaming the folder of a built-in skin also changes the repository (assets/skin): you will need \"git mv\"/commit, and the app must be rebuilt. Until you rebuild, and if you restart before that, launchers using it show the default skin. Launchers are updated to the new name anyway.");
        A("sb.confirm.revertAll", "Annullo le modifiche non applicate di {0} skin?", "Discard the unapplied changes of {0} skin(s)?");
        A("sb.onlyErrors", "Nessuna modifica applicabile: {0} righe hanno errori (sono scritti sotto la riga).", "Nothing can be applied: {0} row(s) have errors (shown under the row).");
        A("sb.done", "Applicate {0} modifiche.", "Applied {0} change(s)."); A("sb.failed", "Non applicata «{0}»: {1}", "Not applied \"{0}\": {1}");
        A("sb.rebuild", "Cartelle di skin incorporate rinominate: ricompila l'app (build.cmd) prima di riavviarla e ricordati il commit.", "Built-in skin folders were renamed: rebuild the app (build.cmd) before restarting it, and remember to commit.");
        A("sb.closeAsk", "Ci sono {0} skin con modifiche non applicate.", "{0} skin(s) have unapplied changes.");
        A("sb.ro.editor", "Chiudi l'editor di questa skin prima di modificarla qui.", "Close this skin's editor before changing it here.");
        A("sb.ro.zip", "Skin importata da zip senza copia nei temi: non modificabile qui.", "Skin imported from a zip without a copy in the themes folder: it cannot be changed here.");
        A("sb.ro.builtin", "Skin incorporata: si modifica solo lanciando l'app dal repository (accanto a Meowly.sln).", "Built-in skin: it can only be changed when running the app from the repository (next to Meowly.sln).");
        A("sb.err.folderEmpty", "La cartella non può essere vuota.", "The folder cannot be empty.");
        A("sb.err.folderLong", "La cartella è lunga {0} caratteri: il massimo è {1}.", "The folder is {0} characters long: the maximum is {1}.");
        A("sb.err.folderChars", "La cartella può avere solo lettere minuscole (a-z), cifre, - e _, e non può iniziare con - o _.", "The folder may only contain lowercase letters (a-z), digits, - and _, and cannot start with - or _.");
        A("sb.err.folderReserved", "«{0}» è un nome riservato di Windows.", "\"{0}\" is a reserved Windows name.");
        A("sb.err.folderDefault", "La skin predefinita non si può rinominare.", "The default skin cannot be renamed.");
        A("sb.err.folderUsed", "La cartella «{0}» è già usata da un'altra skin.", "The folder \"{0}\" is already used by another skin.");
        A("sb.err.folderDisk", "Esiste già una cartella «{0}» su disco.", "A folder \"{0}\" already exists on disk.");
        A("sb.err.nameEmpty", "Il nome non può essere vuoto.", "The name cannot be empty.");
        A("sb.err.nameLong", "Il nome è lungo {0} caratteri: il massimo è {1}.", "The name is {0} characters long: the maximum is {1}.");
        A("sb.err.nameUsed", "Il nome «{0}» è già usato da un'altra skin.", "The name \"{0}\" is already used by another skin.");
        A("skin.export", "Esporta in zip…", "Export to zip…"); A("skin.remove", "Rimuovi", "Remove"); A("skin.use", "Usa per «{0}»", "Use for \"{0}\"");
        A("skin.openDir", "Apri cartella dei temi", "Open themes folder");
        A("skin.drop", "…oppure trascina qui una cartella o uno zip di skin", "…or drop a skin folder or zip here");
        A("skin.hint", "Una skin importata viene copiata in %AppData%\\Meowly\\themes e resta anche dopo il riavvio. Per condividerla usa «Esporta in zip».", "An imported skin is copied to %AppData%\\Meowly\\themes and stays after restart. To share it use \"Export to zip\".");
        A("skin.usedBy", "Usata da {0} launcher", "Used by {0} launcher(s)");
        A("skin.exists", "Esiste già una skin importata chiamata «{0}». La sovrascrivo?", "An imported skin named \"{0}\" already exists. Overwrite it?");
        A("skin.confirmRemove", "Rimuovere la skin «{0}»? I launcher che la usano passano alla skin predefinita.", "Remove the skin \"{0}\"? Launchers using it switch to the default skin.");
        A("skin.added", "Skin «{0}» aggiunta e salvata.", "Skin \"{0}\" added and saved."); A("skin.removed", "Skin «{0}» rimossa.", "Skin \"{0}\" removed.");
        A("skin.exported", "Skin esportata in {0}", "Skin exported to {0}"); A("skin.failed", "Operazione non riuscita: {0}", "Operation failed: {0}");
        A("skin.err.noJsonZip", "Nello zip «{0}» non c'è nessun skin.json. Lo zip deve contenere skin.json e le immagini .png, direttamente oppure dentro una sola cartella.", "The zip \"{0}\" has no skin.json. It must contain skin.json and the .png images, either directly or inside a single folder.");
        A("skin.err.noJsonFolder", "Nella cartella «{0}» non c'è skin.json (né in una sua sottocartella). Scegli la cartella che contiene skin.json e le immagini .png.", "The folder \"{0}\" has no skin.json (nor in a subfolder). Pick the folder that holds skin.json and the .png images.");
        A("skin.err.manySkins", "La cartella «{0}» contiene più di una skin: scegli direttamente la cartella della skin da importare.", "The folder \"{0}\" holds more than one skin: pick the folder of the skin you want to import.");
        A("skin.err.badZip", "«{0}» non è uno zip valido o è danneggiato.", "\"{0}\" is not a valid zip file or it is damaged.");
        A("skin.err.noJson", "Manca skin.json.", "skin.json is missing.");
        A("skin.err.badJson", "skin.json non è un JSON valido ({0}).", "skin.json is not valid JSON ({0}).");
        A("skin.err.missing", "Mancano i file dichiarati nello skin.json: {0}. Devono stare accanto a skin.json (non in sottocartelle).", "Files declared in skin.json are missing: {0}. They must sit next to skin.json (not in subfolders).");
        A("skin.err.unreadable", "Le immagini della testa o del corpo non sono leggibili (devono essere .png validi).", "The head or body image can't be read (they must be valid .png files).");
        A("skin.renamedBuiltIn", "Il nome «{0}» è di una skin incorporata: la nuova skin è stata salvata come «{1}».", "The name \"{0}\" belongs to a built-in skin: the new skin was saved as \"{1}\".");
        A("skin.renamedUsed", "Il nome «{0}» era già usato: la nuova skin è stata salvata come «{1}».", "The name \"{0}\" was already in use: the new skin was saved as \"{1}\".");
        A("skin.renamedName", "Il nome «{0}» non andava bene (già usato da un'altra skin o più lungo di 64 caratteri): la skin si chiama «{1}».", "The name \"{0}\" was not acceptable (already used by another skin or longer than 64 characters): the skin is called \"{1}\".");
        A("skin.dropBad", "Trascina una cartella (con skin.json) o un file .zip.", "Drop a folder (with skin.json) or a .zip file.");
        A("set.colName", "Nome", "Name"); A("set.colKind", "Tipo", "Kind"); A("set.colPath", "Percorso", "Path"); A("set.kindFile", "file", "file"); A("set.kindFolder", "cartella", "folder");
        A("set.contents", "contenuto", "contents"); A("set.addContents", "Aggiungi contenuto cartella…", "Add folder contents…");
        A("menu.addSeparator", "Aggiungi un separatore", "Add a separator"); A("menu.deleteSeparator", "Elimina separatore", "Delete separator");
        A("set.addSeparator", "Aggiungi separatore", "Add separator"); A("set.separator", "separatore", "separator");
        A("item.exclExt", "Escludi estensioni", "Exclude extensions"); A("item.exclNames", "Escludi nomi (* ?)", "Exclude names (* ?)");
        A("item.showHidden", "Mostra anche file nascosti e di sistema", "Also show hidden and system files");
        A("item.sort", "Ordina per", "Sort by"); A("item.sortName", "Nome", "Name"); A("item.sortDate", "Data (più recenti prima)", "Date (newest first)"); A("item.sortType", "Tipo", "Type");
        A("set.orientation", "Orientamento", "Orientation"); A("set.orientH", "Orizzontale (la barra esce di lato)", "Horizontal (bar opens sideways)"); A("set.orientFoldersNote", "I launcher di cartelle si aprono solo in orizzontale.", "Folder launchers open horizontally only."); A("set.orientV", "Verticale (esce verso il basso o l'alto)", "Vertical (opens down or up)");
        A("menu.addContents", "Aggiungi il contenuto di una cartella…", "Add a folder's contents…"); A("dlg.addContentsTitle", "Scegli la cartella di cui mostrare il contenuto", "Choose the folder whose contents to show");
        A("bar.hint", "Trascina qui\nfile o cartelle", "Drop files\nor folders here");
        A("bar.search", "Cerca…", "Search…"); A("bar.noResults", "Nessun risultato", "No results"); A("bar.clearTip", "Cancella la ricerca", "Clear search");
        A("bar.add", "Aggiungi", "Add"); A("bar.addTip", "Aggiungi", "Add");
        A("bar.brokenHint", "Clic: modifica il percorso.", "Click: edit the path.");
        A("bar.brokenTip", "⚠ Percorso non trovato:", "⚠ Path not found:");
        A("bar.cantLaunch", "Impossibile avviare «{0}».\n\n{1}", "Cannot start “{0}”.\n\n{1}");
        A("menu.launch", "Avvia", "Launch"); A("menu.edit", "Modifica…", "Edit…");
        A("menu.reveal", "Mostra in Esplora risorse", "Show in Explorer"); A("menu.moveTo", "Sposta in", "Move to");
        A("menu.moveN", "Sposta {0} elementi in", "Move {0} items to"); A("menu.delete", "Elimina…", "Delete…");
        A("menu.deleteN", "Elimina {0} elementi…", "Delete {0} items…");
        A("menu.expand", "Espandi", "Expand"); A("menu.collapse", "Comprimi", "Collapse");
        A("menu.renameGroup", "Rinomina gruppo…", "Rename group…"); A("menu.addFiles", "Aggiungi file / app…", "Add files / apps…");
        A("menu.addFolder", "Aggiungi cartella…", "Add folder…"); A("menu.left", "Sposta a sinistra", "Move left");
        A("menu.right", "Sposta a destra", "Move right"); A("menu.deleteGroup", "Elimina gruppo…", "Delete group…");
        A("menu.newGroup", "Nuovo gruppo…", "New group…"); A("menu.addFilesTo", "Aggiungi file / app a", "Add files / apps to");
        A("menu.addFolderTo", "Aggiungi cartella a", "Add folder to");
        A("confirm.deleteItem", "Sei sicuro di voler eliminare «{0}»?", "Are you sure you want to delete “{0}”?");
        A("confirm.deleteItems", "Sei sicuro di voler eliminare {0} elementi?", "Are you sure you want to delete {0} items?");
        A("confirm.deleteGroup", "Sei sicuro di voler eliminare il gruppo «{0}» e i suoi {1} elementi?", "Are you sure you want to delete the group “{0}” and its {1} items?");
        A("dlg.addFilesTitle", "Aggiungi file o applicazioni", "Add files or applications");
        A("dlg.addFilesFilter", "Applicazioni e collegamenti|*.exe;*.lnk;*.bat;*.cmd|Tutti i file|*.*", "Applications and shortcuts|*.exe;*.lnk;*.bat;*.cmd|All files|*.*");
        A("dlg.addFolderTitle", "Aggiungi cartella", "Add folder");
        // gruppo / launcher
        A("grp.title", "Gruppo", "Group"); A("grp.name", "Nome del gruppo", "Group name"); A("grp.new", "Nuovo gruppo", "New group");
        A("lch.name", "Nome del launcher", "Launcher name"); A("lch.new", "Nuovo launcher", "New launcher");
        A("lch.title", "Launcher", "Launcher");
        // elemento
        A("item.title", "Elemento", "Item"); A("item.name", "Nome", "Name"); A("item.target", "File / cartella", "File / folder");
        A("item.args", "Argomenti", "Arguments"); A("item.wd", "Cartella di lavoro", "Working folder");
        A("item.admin", "Esegui come amministratore", "Run as administrator"); A("item.icon", "Icona", "Icon");
        A("item.iconAuto", "Automatica (dal file)", "Automatic (from file)"); A("item.iconCustom", "Personalizzata", "Custom");
        A("item.iconFile", "File icona", "Icon file"); A("item.needTarget", "Indica un file o una cartella.", "Choose a file or a folder.");
        A("item.iconFilter", "Immagini e icone|*.png;*.jpg;*.jpeg;*.ico;*.bmp;*.exe;*.dll|Tutti i file|*.*", "Images and icons|*.png;*.jpg;*.jpeg;*.ico;*.bmp;*.exe;*.dll|All files|*.*");
        A("item.allFilter", "Tutti i file|*.*|Applicazioni e collegamenti|*.exe;*.lnk;*.bat;*.cmd", "All files|*.*|Applications and shortcuts|*.exe;*.lnk;*.bat;*.cmd");
        // About
        A("about.tagline", "Il launcher soffice per Windows", "The fluffy launcher for Windows");
        A("about.version", "Versione {0}", "Version {0}"); A("about.credit", "Un progetto di Atlantide Design", "A project by Atlantide Design");
        // impostazioni
        A("set.title", "Meowly - Impostazioni", "Meowly - Settings");
        A("set.tabLaunchers", "Launcher", "Launchers"); A("set.tabGeneral", "Applicazione", "Application"); A("set.tabData", "Dati e backup", "Data & backup");
        A("set.launcher", "Launcher", "Launcher"); A("set.theme", "Tema", "Theme"); A("set.themeSystem", "Come il sistema", "Same as system"); A("set.themeLight", "Chiaro", "Light"); A("set.themeDark", "Scuro", "Dark");
        A("set.closeOthers", "Aprendo una barra, chiudi le altre", "Opening a bar closes the others");
        A("set.alwaysOnTop", "Launcher sempre in primo piano (sopra tutte le finestre)", "Keep launchers always on top of all windows");
        A("set.orderHint", "L'ordine della lista è anche l'ordine di sovrapposizione: il primo sta sopra gli altri.", "List order is also stacking order: the first one is on top."); A("set.skin", "Aspetto", "Look");
        A("set.new", "Nuovo…", "New…"); A("set.rename", "Rinomina…", "Rename…"); A("set.deleteLauncher", "Elimina launcher…", "Delete launcher…");
        A("set.position", "Posizione", "Position"); A("set.monitor", "Monitor", "Monitor");
        A("set.monitorItem", "Monitor {0}{1} — {2}×{3}", "Monitor {0}{1} — {2}×{3}"); A("set.primary", " (principale)", " (primary)");
        A("set.posHint", "X e Y in pixel dall'angolo in alto a sinistra del monitor.", "X and Y in pixels from the monitor's top-left corner.");
        A("set.dividers", "Divisori dei pannelli", "Panel dividers"); A("set.dividerOn", "Mostra i divisori tra le colonne (spenti restano trascinabili)", "Show dividers between columns (when off they can still be dragged)");
        A("set.dividerThickness", "Larghezza del divisore", "Divider width"); A("set.dividerAlpha", "Opacità del divisore", "Divider opacity");
        A("set.dividerColor", "Colore del divisore (vuoto = tema)", "Divider color (empty = theme)"); A("set.dividerThemeColor", "Del tema", "Theme");
        A("set.apply", "Applica", "Apply"); A("set.locate", "Individua", "Locate"); A("set.center", "Centra", "Center"); A("set.locateAll", "Individua tutti", "Locate all");
        A("set.treeInfo", "Seleziona un elemento. Puoi anche trascinare file o cartelle (secondo il tipo di launcher) direttamente sulla barra.", "Select an item. You can also drop files or folders (depending on the launcher type) straight onto the bar.");
        A("set.newGroup", "Nuovo gruppo…", "New group…"); A("set.addFiles", "Aggiungi file…", "Add files…"); A("set.addFolder", "Aggiungi cartella…", "Add folder…");
        A("set.edit", "Modifica…", "Edit…"); A("set.delete", "Elimina…", "Delete…");
        A("set.notFound", "  ⚠ non trovato", "  ⚠ not found");
        A("set.confirmDeleteLauncher", "Sei sicuro di voler eliminare il launcher «{0}» con tutti i suoi gruppi?", "Are you sure you want to delete the launcher “{0}” with all its groups?");
        A("set.lastLauncher", "Deve esistere almeno un launcher.", "At least one launcher must exist.");
        A("set.behavior", "Comportamento", "Behavior"); A("set.language", "Lingua", "Language");
        A("set.langAuto", "Automatica (lingua di Windows)", "Automatic (Windows language)");
        A("set.startup", "Avvia Meowly con Windows", "Start Meowly with Windows");
        A("set.tray", "Mostra l'icona nell'area di notifica (tray)", "Show the icon in the notification area (tray)");
        A("set.closeOnLaunch", "Chiudi la barra dopo aver avviato un elemento", "Close the bar after launching an item");
        A("set.labels", "Mostra le etichette sotto le icone", "Show labels under the icons");
        A("set.tabAbout", "?", "?");
        A("man.open", "Leggi il manuale utente", "Read the user manual"); A("man.title", "Manuale utente di Meowly", "Meowly user manual"); A("man.contents", "Indice", "Contents");
        A("man.fallback", "Il manuale in questa lingua non è ancora disponibile: ecco la versione italiana.", "The manual in this language is not available yet: showing the Italian version.");
        A("man.missing", "Manuale non disponibile.", "Manual not available.");
        A("set.config", "Configurazione", "Configuration");
        A("set.configInfo", "Tutta la configurazione (launcher, gruppi, elementi) è un unico file JSON:\n{0}", "The whole configuration (launchers, groups, items) is a single JSON file:\n{0}");
        A("set.export", "Esporta…", "Export…"); A("set.import", "Importa…", "Import…"); A("set.openData", "Apri cartella dati", "Open data folder");
        A("set.reset", "Ripristina predefiniti…", "Restore defaults…");
        A("set.exported", "Configurazione esportata.", "Configuration exported.");
        A("set.importHow", "Come vuoi importare questo file?\n\n• Accoda: aggiunge i suoi launcher a quelli attuali.\n• Sostituisci: cancella tutti i launcher attuali e usa quelli del file.\n\nIn entrambi i casi viene fatto prima un backup.",
                           "How do you want to import this file?\n\n• Append: adds its launchers to the current ones.\n• Replace: deletes all current launchers and uses the ones in the file.\n\nA backup is made first in both cases.");
        A("set.append", "Accoda", "Append"); A("set.replace", "Sostituisci", "Replace");
        A("set.confirmAppend", "Sei sicuro di voler accodare i launcher del file a quelli attuali?", "Are you sure you want to append the file's launchers to the current ones?");
        A("set.confirmReplace", "Sei sicuro di voler SOSTITUIRE tutti i launcher attuali con quelli del file?", "Are you sure you want to REPLACE all current launchers with the ones in the file?");
        A("set.importFail", "Importazione non riuscita:\n{0}", "Import failed:\n{0}");
        A("set.appended", "Launcher accodati.", "Launchers appended."); A("set.replaced", "Configurazione sostituita.", "Configuration replaced.");
        A("set.confirmReset", "Sei sicuro di voler ripristinare tutte le impostazioni e svuotare i launcher?", "Are you sure you want to restore all settings and reset the launchers?");
        A("set.searchOn", "Ricerca rapida attiva (campo sopra la barra)", "Quick search enabled (field above the bar)");
        A("set.backup", "Backup e ripristino", "Backup and restore");
        A("set.backupInfo", "Un solo file .zip con tutta la configurazione (launcher, elementi, preferenze) e i temi importati. Utile prima di cambiare PC o di reinstallare.", "A single .zip file with the whole configuration (launchers, items, preferences) and the imported themes. Handy before changing PC or reinstalling.");
        A("set.backupCreate", "Crea backup…", "Create backup…"); A("set.backupRestore", "Ripristina backup…", "Restore backup…");
        A("set.backupFilter", "Backup Meowly (*.zip)|*.zip|Tutti i file|*.*", "Meowly backup (*.zip)|*.zip|All files|*.*");
        A("set.backupDone", "Backup creato ({0} temi inclusi).", "Backup created ({0} themes included).");
        A("set.backupConfirm", "Sei sicuro di voler RIPRISTINARE il backup? Launcher, preferenze e temi importati verranno sostituiti. Prima viene salvata una copia della configurazione attuale.", "Are you sure you want to RESTORE the backup? Launchers, preferences and imported themes will be replaced. A copy of the current configuration is saved first.");
        A("set.backupRestored", "Backup ripristinato ({0} temi).", "Backup restored ({0} themes).");
        A("set.backupFail", "Operazione non riuscita:\n{0}", "Operation failed:\n{0}");
        A("set.jsonFilter", "JSON|*.json|Tutti i file|*.*", "JSON|*.json|All files|*.*");
        return d;
    }
}
