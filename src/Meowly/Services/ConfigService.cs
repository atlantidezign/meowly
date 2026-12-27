using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Threading;
using Meowly.Models;

namespace Meowly.Services;

/// <summary>Carica/salva la configurazione (scrittura atomica), esporta e importa JSON con validazione e backup.</summary>
public sealed class ConfigService
{
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    readonly DispatcherTimer _debounce;

    public static string DataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Meowly");
    public string ConfigPath => Path.Combine(DataDir, "config.json");
    public AppConfig Config { get; private set; } = new();

    public ConfigService()
    {
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _debounce.Tick += (_, _) => { _debounce.Stop(); Save(); };
    }

    public void Load()
    {
        SkinService.LoadUserThemes(); // i temi del backup devono esserci prima che la configurazione li nomini
        try
        {
            if (File.Exists(ConfigPath))
            {
                var cfg = Parse(File.ReadAllText(ConfigPath), out _);
                if (cfg != null) { Config = cfg; return; }
                // file corrotto o di una versione non supportata: lo metto da parte e riparto dai default
                try { File.Move(ConfigPath, ConfigPath + ".corrupt", true); } catch { }
            }
        }
        catch { /* ripiega sui default */ }
        Config = CreateDefault();
        Save();
    }

    /// <summary>Salvataggio differito (evita scritture a raffica).</summary>
    public void RequestSave() { _debounce.Stop(); _debounce.Start(); }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            var tmp = ConfigPath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Config, Json));
            if (File.Exists(ConfigPath)) File.Replace(tmp, ConfigPath, null);
            else File.Move(tmp, ConfigPath);
        }
        catch { /* disco pieno / permessi: non blocchiamo l'app */ }
    }

    public string Serialize() => JsonSerializer.Serialize(Config, Json);

    /// <summary>Verifica che il testo sia una configurazione valida (senza applicarla). Ritorna null se ok.</summary>
    public string? Check(string text)
    {
        var cfg = Parse(text, out var err);
        if (cfg == null) return err;
        return cfg.Launchers.Count == 0 ? "La configurazione nel backup è vuota / the configuration in the backup is empty." : null;
    }

    /// <summary>Ripristino da backup: sostituisce TUTTO (anche le preferenze generali). Prima salva una copia della configurazione attuale.</summary>
    public string? ApplyBackup(string text)
    {
        try
        {
            var err = Check(text); if (err != null) return err;
            var cfg = Parse(text, out _)!;
            Directory.CreateDirectory(DataDir);
            Save();
            if (File.Exists(ConfigPath))
                File.Copy(ConfigPath, ConfigPath + $".backup-{DateTime.Now:yyyyMMdd-HHmmss}", true);
            Config = cfg;
            Save();
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    public string? Export(string path)
    {
        try { File.WriteAllText(path, JsonSerializer.Serialize(Config, Json)); return null; }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>
    /// Importa un JSON. <paramref name="append"/>: aggiunge i launcher del file a quelli esistenti;
    /// altrimenti sostituisce tutto. Ritorna null se ok, altrimenti il messaggio d'errore. Fa sempre un backup.
    /// </summary>
    public string? Import(string path, bool append = false)
    {
        try
        {
            var cfg = Parse(File.ReadAllText(path), out var err);
            if (cfg == null) return err;
            if (cfg.Launchers.Count == 0) return "Il file non contiene nessun launcher / The file contains no launchers.";
            Directory.CreateDirectory(DataDir);
            Save();
            if (File.Exists(ConfigPath))
                File.Copy(ConfigPath, ConfigPath + $".backup-{DateTime.Now:yyyyMMdd-HHmmss}", true);
            if (append)
            {
                var used = new HashSet<string>(Config.Launchers.SelectMany(AllIds));
                foreach (var l in cfg.Launchers)
                {
                    if (!used.Add(l.Id)) l.Id = Ids.NewId("lch");
                    foreach (var it in l.Items) if (!used.Add(it.Id)) it.Id = Ids.NewId("itm");
                    // niente icone una sopra l'altra sul desktop
                    while (Config.Launchers.Any(o => Math.Abs(o.Position.X - l.Position.X) < 24 && Math.Abs(o.Position.Y - l.Position.Y) < 24))
                    { l.Position.X += 40; l.Position.Y += 40; }
                    Config.Launchers.Add(l);
                }
            }
            else
            {
                cfg.General = Config.General; // le preferenze dell'app (lingua, tray...) restano quelle attuali
                Config = cfg;
            }
            Save();
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    static IEnumerable<string> AllIds(LauncherModel l) =>
        new[] { l.Id }.Concat(l.Items.Select(i => i.Id));

    public void ResetToDefaults() { Config = CreateDefault(); Save(); }

    static AppConfig? Parse(string text, out string? error)
    {
        error = null;
        try
        {
            text = UpgradeV2(text); // le configurazioni della versione precedente (con i gruppi) vengono aggiornate al volo
            var cfg = JsonSerializer.Deserialize<AppConfig>(text, Json);
            if (cfg == null) { error = "File vuoto / empty file."; return null; }
            if (cfg.Version != AppConfig.CurrentVersion)
            { error = $"Versione di configurazione non supportata / unsupported config version ({cfg.Version}, attesa/expected {AppConfig.CurrentVersion})."; return null; }
            Normalize(cfg);
            return cfg;
        }
        catch (JsonException ex) { error = "JSON non valido / invalid JSON: " + ex.Message; return null; }
    }

    /// <summary>
    /// Versione 2 (gruppi) -> 3 (launcher di file o di cartelle, senza gruppi). I gruppi vengono appiattiti;
    /// se un launcher aveva sia file sia cartelle viene diviso in due.
    /// </summary>
    static string UpgradeV2(string text)
    {
        try
        {
            if (JsonNode.Parse(text) is not JsonObject root || root["version"]?.GetValue<int>() != 2) return text;
            var outList = new JsonArray();
            foreach (var ln in (root["launchers"] as JsonArray) ?? new JsonArray())
            {
                if (ln is not JsonObject l) continue;
                var files = new JsonArray(); var folders = new JsonArray();
                foreach (var gn in (l["groups"] as JsonArray) ?? new JsonArray())
                    foreach (var itn in ((gn as JsonObject)?["items"] as JsonArray) ?? new JsonArray())
                    {
                        var it = itn?.DeepClone(); if (it == null) continue;
                        if (it["kind"]?.GetValue<string>() == "folder") folders.Add(it); else files.Add(it);
                    }
                l.Remove("groups");
                if (files.Count > 0 || folders.Count == 0)
                {
                    var a = (JsonObject)l.DeepClone(); a["type"] = "files"; a["items"] = files; outList.Add(a);
                }
                if (folders.Count > 0)
                {
                    var b = (JsonObject)l.DeepClone(); b["type"] = "folders"; b["items"] = folders;
                    if (files.Count > 0)
                    {
                        b["id"] = Ids.NewId("lch"); b["name"] = (l["name"]?.GetValue<string>() ?? "Launcher") + " (folders)";
                        if (b["position"] is JsonObject p) { p["x"] = (p["x"]?.GetValue<double>() ?? 0) + 60; p["y"] = (p["y"]?.GetValue<double>() ?? 0) - 60; }
                    }
                    outList.Add(b);
                }
            }
            root["launchers"] = outList; root["version"] = 3;
            return root.ToJsonString();
        }
        catch { return text; }
    }

    /// <summary>Rende il modello coerente: oggetti non nulli, id unici, valori ammessi.</summary>
    static void Normalize(AppConfig c)
    {
        c.General ??= new();
        if (c.General.Language is not ("auto" or "it" or "en")) c.General.Language = "auto";
        c.Launchers ??= new();
        SkinService.PeopleUnlocked = c.General.PeopleUnlocked;
        var ids = new HashSet<string>();
        foreach (var l in c.Launchers)
        {
            if (string.IsNullOrWhiteSpace(l.Id) || !ids.Add(l.Id)) { l.Id = Ids.NewId("lch"); ids.Add(l.Id); }
            l.Name ??= "";
            l.Skin = SkinService.Resolve(l.Skin);
            l.Position ??= new();
            if (!double.IsFinite(l.Position.X) || !double.IsFinite(l.Position.Y)) l.Position = new() { X = 120, Y = 400 };
            if (l.Type is not ("files" or "folders" or "pet")) l.Type = "files";
            l.IconScale = Math.Clamp(l.IconScale, 40, 100);
            l.Spacing = double.IsFinite(l.Spacing) ? Math.Clamp(l.Spacing, 0, 30) : 2;
            if (l.Orientation is not ("horizontal" or "vertical") || l.Type == "folders") l.Orientation = "horizontal"; // le cartelle hanno solo il verso orizzontale (decisione 23/12: i vecchi salvataggi verticali tornano orizzontali)
            l.Items ??= new();
            if (l.Type == "pet") l.Items.Clear(); // il Pet non ha elementi
            if (l.Type == "folders") l.Items.RemoveAll(x => x.Kind == "separator"); // i separatori esistono solo nei launcher di file
            foreach (var it in l.Items)
            {
                if (string.IsNullOrWhiteSpace(it.Id) || !ids.Add(it.Id)) { it.Id = Ids.NewId("itm"); ids.Add(it.Id); }
                if (it.Kind is not ("exe" or "folder" or "shortcut" or "contents" or "separator")) it.Kind = "exe";
                if (it.Sort is not ("name" or "date" or "type")) it.Sort = "name";
                it.ExcludeExt ??= ""; it.ExcludeNames ??= "";
                if (it.IconSource is not ("auto" or "custom")) it.IconSource = "auto";
                it.Label ??= ""; it.TargetPath ??= ""; it.Args ??= ""; it.WorkingDir ??= "";
            }
        }
    }

    static AppConfig CreateDefault()
    {
        var sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
        var files = new LauncherModel { Name = "Meowly", Type = "files" };
        files.Items.Add(new() { Kind = "exe", Label = "Notepad", TargetPath = Path.Combine(sys, "notepad.exe") });
        files.Items.Add(new() { Kind = "exe", Label = "Calculator", TargetPath = Path.Combine(sys, "calc.exe") });
        var folders = new LauncherModel { Name = "Folders", Type = "folders", Position = new() { X = 120, Y = 300 } };
        folders.Items.Add(new() { Kind = "folder", Label = "Documents", TargetPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) });
        folders.Items.Add(new() { Kind = "folder", Label = "Desktop", TargetPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) });
        return new AppConfig { Launchers = { files, folders } };
    }
}
