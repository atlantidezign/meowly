using System.Collections.Generic;

namespace Meowly.Models;

/// <summary>Radice del file di configurazione JSON (versionato).</summary>
public class AppConfig
{
    public const int CurrentVersion = 3;

    public int Version { get; set; } = CurrentVersion;
    public GeneralConfig General { get; set; } = new();
    /// <summary>Ogni Launcher = un'icona trascinabile + la sua barra (di file oppure di cartelle).</summary>
    public List<LauncherModel> Launchers { get; set; } = new();
}

public class PointD
{
    public double X { get; set; }
    public double Y { get; set; }
}

public class GeneralConfig
{
    /// <summary>"auto" (lingua di Windows, altrimenti inglese) | "it" | "en"</summary>
    public string Language { get; set; } = "auto";
    public bool StartWithWindows { get; set; } = false;
    public bool ShowTrayIcon { get; set; } = true;
    public bool CloseOnLaunch { get; set; } = true;
    /// <summary>I launcher stanno sopra qualsiasi finestra (e tra loro nell'ordine della lista: il primo è il più in alto).</summary>
    public bool AlwaysOnTop { get; set; } = true;
    /// <summary>Aprendo una barra si chiudono le altre (predefinito). Se falso ogni barra si apre e chiude da sola.</summary>
    public bool CloseOtherBars { get; set; } = true;
    /// <summary>"system" (come Windows) | "light" | "dark"</summary>
    public string Theme { get; set; } = "system";
    /// <summary>Posizione e dimensione ricordate della finestra Impostazioni (null = mai spostata).</summary>
    public WindowBounds? SettingsWindow { get; set; }
    /// <summary>Larghezze delle colonne ridimensionabili (Impostazioni, editor delle skin) e misure dell'editor, ricordate tra un'apertura e l'altra: chiave → valore.</summary>
    public System.Collections.Generic.Dictionary<string, double>? PanelWidths { get; set; }
    /// <summary>Divisori tra le colonne di Impostazioni ed editor: visibili o no (spenti restano trascinabili ma invisibili), larghezza, opacità e colore (vuoto = colore del tema).</summary>
    public bool DividerVisible { get; set; } = true;
    public double DividerThickness { get; set; } = 5;
    public double DividerAlpha { get; set; } = 0.35;
    public string DividerColor { get; set; } = "";
    /// <summary>Scorrimento della barra e suggerimenti (preferenze dell'utente, non della skin). Ripetizione della freccia tenuta premuta, in ms.</summary>
    public int ScrollRepeatMs { get; set; } = 90;
    /// <summary>Passi per ogni scatto della rotellina; 0 = come l'impostazione di Windows.</summary>
    public int WheelLines { get; set; } = 0;
    /// <summary>Icone per ogni clic su una freccia di scorrimento; 0 = una "pagina" (tutte le icone visibili, tenendo l'ultima come prima).</summary>
    public int ArrowItems { get; set; } = 0;
    /// <summary>Ritardo, in ms, prima che compaia il suggerimento con il nome di un'icona.</summary>
    public int TooltipDelayMs { get; set; } = 120;
    /// <summary>Il tipo di launcher «Pet» è sbloccato (si sblocca con Ctrl+Maiusc+E nelle Impostazioni): solo allora compare nella scelta del tipo di un nuovo launcher.</summary>
    public bool PetUnlocked { get; set; } = false;
    /// <summary>Le skin della categoria «People» sono sbloccate (Ctrl+Maiusc+P nelle Impostazioni): finché è falso restano nascoste in ogni elenco e un launcher che le usa mostra la skin predefinita.</summary>
    public bool PeopleUnlocked { get; set; } = false;
}

public class WindowBounds
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}

public class LauncherModel
{
    public string Id { get; set; } = Ids.NewId("lch");
    public string Name { get; set; } = "Launcher";
    /// <summary>Nome da mostrare (tooltip sull'icona, tray, elenco): quello scelto, altrimenti "Meowly".</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "Meowly" : Name;
    /// <summary>Nome della skin grafica (cartella in Assets/Skins).</summary>
    public string Skin { get; set; } = "default";
    /// <summary>Posizione dell'icona sul desktop in pixel fisici (coordinate del desktop virtuale).</summary>
    public PointD Position { get; set; } = new() { X = 120, Y = 400 };
    /// <summary>"files" (solo icone di file/applicazioni) | "folders" (cartelle, a 2 righe con il nome) | "pet" (nessun elemento: si apre e si chiude mostrando un'immagine 1:1).</summary>
    public string Type { get; set; } = "files";
    /// <summary>"horizontal" (la barra esce di lato) | "vertical" (esce verso il basso o verso l'alto).</summary>
    public string Orientation { get; set; } = "horizontal";
    /// <summary>Solo per i launcher di file: riduzione delle icone in percentuale (100 = la massima dimensione possibile).</summary>
    public int IconScale { get; set; } = 100;
    /// <summary>Solo per i launcher di file: spazio minimo tra le icone (unità indipendenti dai pixel).</summary>
    public double Spacing { get; set; } = 2;
    /// <summary>Ricerca rapida sopra la barra (serve anche che la skin abbia le immagini del campo).</summary>
    public bool SearchEnabled { get; set; } = true;
    /// <summary>Solo Pet senza immagine propria: lunghezza del corpo scelta con la maniglia (unità indipendenti dai pixel; 0 = lunghezza naturale dell'immagine del corpo).</summary>
    public double PetLength { get; set; } = 0;
    public List<LauncherItemModel> Items { get; set; } = new();
}
