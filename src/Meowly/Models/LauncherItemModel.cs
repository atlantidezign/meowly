using System;

namespace Meowly.Models;

public class LauncherItemModel
{
    public string Id { get; set; } = Ids.NewId("itm");
    /// <summary>"exe" | "shortcut" | "folder" | "contents" (cartella di cui si mostra il contenuto di primo livello) | "separator" (solo launcher files)</summary>
    public string Kind { get; set; } = "exe";
    public string Label { get; set; } = "";
    public string TargetPath { get; set; } = "";
    public string Args { get; set; } = "";
    public string WorkingDir { get; set; } = "";
    /// <summary>"auto" | "custom"</summary>
    public string IconSource { get; set; } = "auto";
    public string? CustomIconPath { get; set; }
    /// <summary>Avvia con permessi di amministratore (verbo "runas").</summary>
    public bool RunAsAdmin { get; set; }

    // ---- solo per Kind == "contents": filtri e ordinamento
    /// <summary>Estensioni escluse, separate da ; (es. ".ini;.db;.tmp").</summary>
    public string ExcludeExt { get; set; } = "";
    /// <summary>Nomi esclusi con caratteri jolly, separati da ; (es. "~*;thumbs*").</summary>
    public string ExcludeNames { get; set; } = "";
    /// <summary>Mostra anche file nascosti e di sistema.</summary>
    public bool ShowHidden { get; set; }
    /// <summary>"name" | "date" | "type" (le cartelle vengono sempre prima).</summary>
    public string Sort { get; set; } = "name";

    public LauncherItemModel Clone() => (LauncherItemModel)MemberwiseClone();

    public void CopyFrom(LauncherItemModel o)
    {
        Kind = o.Kind; Label = o.Label; TargetPath = o.TargetPath; Args = o.Args;
        WorkingDir = o.WorkingDir; IconSource = o.IconSource; CustomIconPath = o.CustomIconPath; RunAsAdmin = o.RunAsAdmin;
        ExcludeExt = o.ExcludeExt; ExcludeNames = o.ExcludeNames; ShowHidden = o.ShowHidden; Sort = o.Sort;
    }
}
