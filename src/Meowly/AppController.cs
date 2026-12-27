using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Meowly.Models;
using Meowly.Services;
using Meowly.Views;

namespace Meowly;

/// <summary>Coordina launcher, impostazioni, lingua e tray. Punto unico per "qualcosa è cambiato".</summary>
public sealed class AppController : IDisposable
{
    public ConfigService ConfigService { get; } = new();
    public AppConfig Config => ConfigService.Config;
    public List<LauncherHost> Hosts { get; } = new();
    TrayService? _tray;
    SettingsWindow? _settings;

    /// <summary>
    /// Avvio. Da riga di comando: <c>--import file.json</c> importa prima di partire (sostituendo la configurazione),
    /// con <c>--append</c> accoda invece i launcher a quelli esistenti.
    /// </summary>
    public void Start(string[] args)
    {
        ConfigService.Load();
        string? importError = null;
        int i = Array.FindIndex(args, a => a.Equals("--import", StringComparison.OrdinalIgnoreCase));
        if (i >= 0 && i + 1 < args.Length)
            importError = ConfigService.Import(args[i + 1], args.Any(a => a.Equals("--append", StringComparison.OrdinalIgnoreCase)));
        Loc.Apply(Config.General.Language);
        ThemeService.Init(Config.General.Theme);
        Native.AlwaysOnTop = Config.General.AlwaysOnTop;
        CreateHosts();
        RaiseHeads();
        _tray = new TrayService(this) { Visible = Config.General.ShowTrayIcon };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        LaunchService.ExistenceChanged += () => System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
        {   // un controllo in background (rete/USB) ha cambiato esito: si ridisegnano le barre aperte e l'elenco
            foreach (var h in Hosts) h.Bar.Rebuild();
            _settings?.RefreshTree();
        }));
        if (importError != null) ConfirmDialog.Info(Loc.T("set.importFail", importError));
    }

    void CreateHosts()
    {
        foreach (var l in Config.Launchers) AddHost(l);
        ArrangeLaunchers();
    }

    /// <summary>Tutte le icone dentro il desktop e mai una sopra l'altra (importazioni, cambi di schermo o di risoluzione).</summary>
    public void ArrangeLaunchers()
    {
        var placed = new List<Rect>();
        foreach (var h in Hosts) h.Anchor.PlaceAvoiding(placed);
        foreach (var h in Hosts) { h.RefreshDir(); h.Bar.Reposition(); }
        ConfigService.RequestSave();
    }

    void OnDisplayChanged(object? s, EventArgs e) =>
        Application.Current?.Dispatcher.BeginInvoke(new Action(ArrangeLaunchers));

    LauncherHost AddHost(LauncherModel model)
    {
        var h = new LauncherHost(this, model);
        Hosts.Add(h);
        h.Show();
        return h;
    }

    // ------------------------------------------------------------ launcher

    public void ToggleBar(LauncherHost host)
    {
        if (host.Bar.IsOpen) host.Bar.CloseBar();
        else { if (Config.General.CloseOtherBars) CloseOtherBars(host); host.Bar.OpenBar(); }
    }

    /// <summary>Un secondo avvio ha chiamato questa istanza: riporta le icone dentro lo schermo, in primo piano, facendole lampeggiare.</summary>
    public void ShowAllLaunchers()
    {
        ArrangeLaunchers(); RaiseHeads();
        foreach (var h in Hosts) h.Anchor.Flash();
    }

    // ------------------------------------------------------------ selezione multipla (Ctrl+clic sulle teste)

    /// <summary>Launcher selezionati: si muovono insieme e un clic su una di esse apre/chiude tutte.</summary>
    public HashSet<LauncherHost> Selected { get; } = new();

    public void ToggleSelect(LauncherHost h)
    {
        if (!Selected.Remove(h)) Selected.Add(h);
        h.Anchor.SetSelected(Selected.Contains(h));
    }

    public void ClearSelection()
    {
        var l = Selected.ToList(); Selected.Clear();
        foreach (var h in l) h.Anchor.SetSelected(false);
    }

    /// <summary>Clic su una testa selezionata: tutte le selezionate seguono lo stato del launcher cliccato (aperto → chiudi tutte, chiuso → apri tutte).</summary>
    public void ToggleSelectedBars(LauncherHost clicked)
    {
        bool close = clicked.Bar.IsOpen;
        foreach (var h in Selected.ToList()) { if (close) h.Bar.CloseBar(); else h.Bar.OpenBar(); }
    }

    public void ToggleFirstBar() { if (Hosts.Count > 0) ToggleBar(Hosts[0]); }

    public void CloseOtherBars(LauncherHost keep)
    {
        foreach (var h in Hosts) if (h != keep && h.Bar.IsOpen) h.Bar.CloseBar();
    }

    public LauncherHost AddLauncher(string name, string type = "files")
    {
        double n = Config.Launchers.Count;
        var m = new LauncherModel { Name = name, Type = type, Position = new PointD { X = 120 + 40 * n, Y = 400 + 40 * n } };
        Config.Launchers.Add(m);
        var h = AddHost(m);
        ArrangeLaunchers();
        LaunchersChanged();
        return h;
    }

    public void RemoveLauncher(LauncherHost host)
    {
        if (Config.Launchers.Count <= 1) return;
        Selected.Remove(host);
        host.Close();
        Hosts.Remove(host);
        Config.Launchers.Remove(host.Model);
        LaunchersChanged();
    }

    /// <summary>Cambiati nome / numero dei launcher.</summary>
    public void LaunchersChanged()
    {
        _tray?.Rebuild();
        _settings?.RefreshLaunchers();
        ConfigService.RequestSave();
    }

    /// <summary>Tutte le teste sopra tutte le barre (una barra aperta può passare sotto la testa di un altro launcher).</summary>
    public void RaiseHeads()
    {   // dall'ultimo al primo: il primo della lista finisce in cima
        for (int i = Hosts.Count - 1; i >= 0; i--) Hosts[i].Anchor.RaiseOnTop();
    }

    /// <summary>Applica l'opzione "sempre in primo piano" a tutte le finestre dei launcher.</summary>
    public void ApplyAlwaysOnTop()
    {
        Native.AlwaysOnTop = Config.General.AlwaysOnTop;
        foreach (var h in Hosts) { h.Anchor.Topmost = Native.AlwaysOnTop; h.Bar.Topmost = Native.AlwaysOnTop; }
        RaiseHeads();
    }

    /// <summary>Sposta un launcher nella lista (cambia anche l'ordine sovrapposto). Ritorna il nuovo indice.</summary>
    public int MoveLauncher(LauncherHost host, int dir)
    {
        int i = Hosts.IndexOf(host), j = i + dir;
        if (i < 0 || j < 0 || j >= Hosts.Count) return i;
        Hosts.RemoveAt(i); Hosts.Insert(j, host);
        Config.Launchers.Remove(host.Model); Config.Launchers.Insert(j, host.Model);
        RaiseHeads();
        LaunchersChanged();
        return j;
    }

    /// <summary>Un'icona è stata spostata: aggiorna i campi di posizione nelle impostazioni.</summary>
    public void PositionChanged() => _settings?.RefreshPosition();

    /// <summary>Una skin è stata modificata dall'editor dei parametri: ricarica tutti i launcher che la usano.</summary>
    public void SkinEdited(string skinId)
    {
        SkinService.Invalidate(skinId);
        foreach (var h in Hosts)
            if (string.Equals(SkinService.Resolve(h.Model.Skin), skinId, StringComparison.OrdinalIgnoreCase)) h.ApplySkin();
    }

    /// <summary>La cartella (id) di una skin è stata rinominata dallo Skin browser: i launcher che la usavano passano al nome nuovo.</summary>
    public void SkinRenamed(string oldId, string newId)
    {
        foreach (var h in Hosts)
            if (string.Equals(h.Model.Skin, oldId, StringComparison.OrdinalIgnoreCase)) { h.Model.Skin = newId; h.ApplySkin(); }
        ConfigService.RequestSave();
    }

    /// <summary>Le skin nascoste sono state sbloccate: i launcher che le usano le mostrano, le Impostazioni ricostruiscono gli elenchi.</summary>
    public void SkinsUnlocked()
    {
        foreach (var h in Hosts) h.ApplySkin();
        _settings?.ReloadAll();
    }

    /// <summary>L'elenco delle skin è cambiato (tema importato): aggiorna le Impostazioni.</summary>
    public void SkinListChanged() => _settings?.ReloadAll();

    public void SkinChanged(LauncherHost host)
    {
        host.ApplySkin();
        ConfigService.RequestSave();
    }

    /// <summary>Cambiati gruppi/elementi di un launcher: ridisegna la sua barra, aggiorna le impostazioni e salva.</summary>
    public void StructureChanged(LauncherHost host)
    {
        host.Bar.Rebuild();
        _settings?.RefreshTree();
        ConfigService.RequestSave();
    }

    public void LanguageChanged()
    {
        Loc.Apply(Config.General.Language);
        foreach (var h in Hosts) h.Bar.Rebuild();
        _tray?.Rebuild();
        // ricostruzione differita: non si può distruggere la ComboBox mentre sta ancora gestendo il suo evento
        var s = _settings;
        if (s != null) System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() => s.ReloadAll()), System.Windows.Threading.DispatcherPriority.Background);
        ConfigService.RequestSave();
    }

    /// <summary>Config sostituita (import / reset): ricrea tutto.</summary>
    public void ConfigReplaced()
    {
        IconExtractorService.ClearMemory();
        foreach (var h in Hosts) h.Close();
        Hosts.Clear();
        Loc.Apply(Config.General.Language);
        CreateHosts();
        _tray?.Rebuild();
        if (_tray != null) _tray.Visible = Config.General.ShowTrayIcon;
        _settings?.ReloadAll();
        StartupService.SetEnabled(Config.General.StartWithWindows);
    }

    // ------------------------------------------------------------ finestre

    /// <summary>Ricontrolla l'esistenza dei bersagli e ridisegna le barre aperte (a Impostazioni chiuse e quando un controllo in background cambia esito).</summary>
    public void RecheckTargets()
    {
        LaunchService.InvalidateExistence();
        foreach (var h in Hosts) h.Bar.Rebuild();
    }

    /// <summary>Apre le Impostazioni; se arriva da un launcher (menu dell'icona o della barra) si posiziona sul suo.</summary>
    public void ShowSettings(int tab = 0, LauncherHost? host = null)
    {
        if (_settings == null)
        {
            _settings = new SettingsWindow(this);
            _settings.Closed += (_, _) => { _settings = null; HideBadges(); RecheckTargets(); };
        }
        _settings.SelectTab(tab);
        if (host != null) _settings.SelectLauncher(host);
        _settings.Show();
        if (_settings.WindowState == WindowState.Minimized) _settings.WindowState = WindowState.Normal;
        _settings.Activate();
    }

    /// <summary>Ctrl+Maiusc+E con il mouse sull'icona di un launcher: apre le Impostazioni su quel launcher e subito l'editor delle skin.</summary>
#if EDITOR_BUILD
    public void ShowEditor(LauncherHost host)
    {
        ShowSettings(0, host);
        _settings?.OpenEditor();
    }
#endif

    /// <summary>Con le Impostazioni aperte i launcher mostrano il loro numero (come nella lista); il selezionato è evidenziato.</summary>
    public void ShowBadges(int selected)
    {
        for (int i = 0; i < Hosts.Count; i++) Hosts[i].Anchor.ShowBadge(i + 1, i == selected);
    }

    public void HideBadges() { foreach (var h in Hosts) h.Anchor.HideBadge(); }

    /// <summary>Informazioni: la scheda «?» delle Impostazioni (ultima scheda).</summary>
    public void ShowAbout() => ShowSettings(4);

    public void SetTrayVisible(bool v) { if (_tray != null) _tray.Visible = v; }

    public void Exit()
    {
#if EDITOR_BUILD
        if (!Views.SkinEditorWindow.ConfirmClose()) return;   // modifiche non salvate nell'editor skin: l'utente può annullare l'uscita
#endif
        ConfigService.Save();
        Application.Current.Shutdown();
    }

    public void Dispose()
    {
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        _tray?.Dispose();
    }
}
