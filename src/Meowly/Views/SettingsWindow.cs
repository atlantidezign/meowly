using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WF = System.Windows.Forms;
using Meowly.Models;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>Impostazioni a 4 schede: Launcher (impostazioni ed elementi), Skin, Generali (lingua, comportamento), Dati e backup.</summary>
public sealed class SettingsWindow : Window
{
    readonly AppController _app;
    readonly TabControl _tabs = new() { Margin = new Thickness(10) };
    /// <summary>Larghezza delle etichette della colonna centrale: abbastanza per «Orientamento»; se non basta vanno a capo per parole, mai tagliate a metà.</summary>
    const double LW = 104;
    ListView _tree = new();
    ListBox _launcherBox = new();
    Button? _btnEdit, _btnDelete, _btnUp, _btnDown, _btnAddFiles, _btnAddFolder, _btnAddContents, _btnAddSep;
    ComboBox? _orientBox, _skinBox, _catBox;
    string[] _skinIds = Array.Empty<string>();   // le skin mostrate nella combo del launcher (filtrate per categoria)
    string _skinCat = "";                        // categoria scelta nella combo del launcher (vuoto = tutte)
    string _listCat = "";                        // categoria scelta nell'elenco della scheda Skin
    CheckBox? _searchChk;
    ComboBox _monBox = new(); TextBox _xBox = new() { Width = 70 }, _yBox = new() { Width = 70 };
    int _cur; // launcher selezionato
    TextBlock _typeText = new() { Margin = new Thickness(LW, 4, 0, 2), FontWeight = FontWeights.SemiBold };
    StackPanel _optFiles = new();
    UIElement? _itemsInfo, _itemsBar;   // colonna elementi: testo e pulsanti (nascosti per il Pet)
    TextBlock? _petNote;
    bool _filling;

    // Scheda Launcher: spazi minimi/massimi (px) perché la colonna elementi con i suoi pulsanti si veda sempre bene.
    // Riferimento: finestra ~1550 px = elenco ~390 + impostazioni ~690 + elementi ~420.
    const double ItemsColMin = 420, ListColMax = 390, PropsColMax = 690;
    const double LauncherTabMinWindow = 140 + 330 + ItemsColMin + 12 + 48; // minimi delle tre colonne + divisori + margini

    public SettingsWindow(AppController app)
    {
        _app = app;
        Width = 1100; Height = 720; MinWidth = LauncherTabMinWindow; MinHeight = 520;
        Ui.Themed(this);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        RestoreBounds();
        LocationChanged += (_, _) => SaveBounds();
        SizeChanged += (_, _) => SaveBounds();
        Content = _tabs;
        // strumento nascosto per chi prepara le skin: editor dei parametri (Ctrl+Maiusc+E)
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.P && (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift)) == (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift))
            { UnlockPeople(); e.Handled = true; }
            if (e.Key == System.Windows.Input.Key.E && (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift)) == (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift))
            { OpenEditor(); e.Handled = true; }
        };
        ReloadAll();
    }

    /// <summary>Rimette la finestra dov'era, purché sia ancora visibile su uno schermo.</summary>
    void RestoreBounds()
    {
        var b = _app.Config.General.SettingsWindow;
        if (b == null || b.Width < 200 || b.Height < 200) return;
        var r = new Rect(b.Left, b.Top, b.Width, b.Height);
        var v = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        r.Intersect(v);
        if (r.IsEmpty || r.Width < 120 || r.Height < 80) return; // fuori schermo (monitor scollegato): resta centrata
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = b.Left; Top = b.Top; Width = Math.Max(b.Width, LauncherTabMinWindow); Height = b.Height; // finestra salvata troppo stretta: corretta
    }

    void SaveBounds()
    {
        if (!IsLoaded || WindowState != WindowState.Normal) return;
        _app.Config.General.SettingsWindow = new WindowBounds { Left = Left, Top = Top, Width = ActualWidth, Height = ActualHeight };
        _app.ConfigService.RequestSave();
    }

    public void SelectTab(int i) => _tabs.SelectedIndex = Math.Clamp(i, 0, _tabs.Items.Count - 1);

    /// <summary>(Ri)costruisce tutte le schede: serve anche al cambio lingua, che si vede subito.</summary>
    public void ReloadAll()
    {
        Title = Loc.T("set.title");
        int sel = Math.Max(0, _tabs.SelectedIndex);
        _cur = Math.Clamp(_cur, 0, Math.Max(0, _app.Hosts.Count - 1));
        foreach (var old in _tabs.Items.OfType<TabItem>()) old.Content = null; // stacca i figli prima di ricostruire
        _tabs.Items.Clear();
        _tabs.Items.Add(new TabItem { Header = Loc.T("set.tabLaunchers"), Content = BuildLaunchersTab() });
        _tabs.Items.Add(new TabItem { Header = Loc.T("set.tabSkins"), Content = BuildSkinsTab() });
        _tabs.Items.Add(new TabItem { Header = Loc.T("set.tabGeneral"), Content = Scroll(BuildGeneralTab()) });
        _tabs.Items.Add(new TabItem { Header = Loc.T("set.tabData"), Content = Scroll(BuildDataTab()) });
        _tabs.Items.Add(new TabItem { Header = Loc.T("set.tabAbout"), Content = Scroll(AboutPanel.Build(() => ManualWindow.ShowFor(this, _app))) });
        _tabs.SelectedIndex = Math.Min(sel, 4);
        ManualWindow.RefreshIfOpen(); // cambio lingua: il manuale aperto si rilegge
    }

    static ScrollViewer Scroll(UIElement c) => new() { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    LauncherHost? Cur => _cur >= 0 && _cur < _app.Hosts.Count ? _app.Hosts[_cur] : null;

    // ============================================================ scheda Skin: elenco, importa, esporta, rimuovi, usa

    string _skinSel = "";   // skin selezionata nell'elenco (resta quando la scheda si ricostruisce)
    string _skinNote = "";  // ultimo esito (aggiunta, rimossa, esportata, errore)

    /// <summary>Riempie la combo delle categorie e quella delle skin del launcher corrente. Con <paramref name="resetIfMissing"/>, se la skin del launcher non è nella categoria scelta si torna a «Tutte».</summary>
    void RefreshSkinCombos(bool resetIfMissing)
    {
        if (_skinBox == null || _catBox == null) return;
        var was = _filling; _filling = true;
        try
        {
            var cur = SkinService.Effective(Cur?.Model.Skin);
            var cats = SkinService.AllCategories();
            if (!cats.Any(c => c.Equals(_skinCat, StringComparison.OrdinalIgnoreCase))) _skinCat = "";
            _skinIds = SkinService.InCategory(_skinCat);
            if (resetIfMissing && _skinCat.Length > 0 && Array.FindIndex(_skinIds, a => a.Equals(cur, StringComparison.OrdinalIgnoreCase)) < 0)
            { _skinCat = ""; _skinIds = SkinService.Visible; }
            Ui.FillCategoryCombo(_catBox, cats, _skinCat);
            Ui.FillSkinCombo(_skinBox, _skinIds);
            _skinBox.SelectedIndex = Array.FindIndex(_skinIds, a => a.Equals(cur, StringComparison.OrdinalIgnoreCase));
        }
        finally { _filling = was; }
    }

    UIElement BuildSkinsTab()
    {
        var allCats = SkinService.AllCategories();
        if (!allCats.Any(c => c.Equals(_listCat, StringComparison.OrdinalIgnoreCase))) _listCat = "";
        var ids = SkinService.InCategory(_listCat);
        if (ids.Length == 0) { _listCat = ""; ids = SkinService.Visible; }
        if (_skinSel.Length == 0 || Array.FindIndex(ids, a => a.Equals(_skinSel, StringComparison.OrdinalIgnoreCase)) < 0) _skinSel = ids.FirstOrDefault(a => a.Equals(Cur?.Model.Skin, StringComparison.OrdinalIgnoreCase)) ?? ids[0];
        var root = new Grid { Margin = new Thickness(12) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280), MinWidth = 200 });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 320 });
        Ui.RememberWidth(root.ColumnDefinitions[0], _app, "settings.skins");
        var split = Ui.Splitter(); Grid.SetColumn(split, 1); root.Children.Add(split);

        // --- sinistra: elenco
        var left = new DockPanel { Margin = new Thickness(0, 0, 4, 0) };
        var head = Ui.Label(Loc.T("skin.list")); head.FontWeight = FontWeights.SemiBold; head.Margin = new Thickness(0, 0, 0, 4);
        DockPanel.SetDock(head, Dock.Top); left.Children.Add(head);
        var catFilter = new ComboBox { Margin = new Thickness(0, 0, 0, 4), ToolTip = Loc.T("cat.label") };
        Ui.FillCategoryCombo(catFilter, allCats, _listCat);
        DockPanel.SetDock(catFilter, Dock.Top); left.Children.Add(catFilter);

        var list = new ListBox { ItemsSource = ids.Select(id => $"{SkinService.ListName(id)}   ·   {SkinService.KindLabel(id)}").ToList() };
        left.Children.Add(list);
        Grid.SetColumn(left, 0); root.Children.Add(left);

        // --- destra: dettaglio e azioni
        var right = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
        var name = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        var info = Ui.Dim(new TextBlock { FontSize = 11, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap });
        // anteprima: testa a sinistra, a lato le icone della skin (frecce, add, ricerca), sotto il corpo; il blocco intero e' ridotto con un unico fattore dal Viewbox
        var headImg = new Image { Stretch = Stretch.None, VerticalAlignment = VerticalAlignment.Top };
        var bodyImg = new Image { Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        var extras = new WrapPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Bottom, MaxWidth = 420 };
        var headRow = new StackPanel { Orientation = Orientation.Horizontal };
        headRow.Children.Add(headImg); headRow.Children.Add(extras);
        var preview = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        preview.Children.Add(headRow); preview.Children.Add(bodyImg);
        var previewScroll = new Viewbox { Child = preview, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = 220, HorizontalAlignment = HorizontalAlignment.Left }; // tutta l'area scalata in blocco (stesso fattore, proporzioni relative invariate), mai scroll orizzontale
        var catsLbl = Ui.Label(Loc.T("skin.cats")); catsLbl.FontWeight = FontWeights.SemiBold;
        var tags = new Ui.TagEditor { Margin = new Thickness(0, 0, 0, 8) };
        var catsNote = Ui.Dim(new TextBlock { Text = Loc.T("skin.catsBuiltIn"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        tags.Changed += l =>
        {
            if (!SkinService.SetCategories(_skinSel, l)) { _skinNote = Loc.T("skin.failed", _skinSel); }
            _app.SkinListChanged();   // le combo delle categorie si aggiornano ovunque
        };
        right.Children.Add(name); right.Children.Add(info); right.Children.Add(catsLbl); right.Children.Add(tags); right.Children.Add(catsNote); right.Children.Add(previewScroll);

        Button? btnUse = null, btnRemove = null, btnExport = null;
        var row1 = new WrapPanel();
        btnUse = Ui.Btn("", () => UseSkin(_skinSel), 120); row1.Children.Add(btnUse);
        btnExport = Ui.Btn(Loc.T("skin.export"), () => ExportSkin(_skinSel), 120); row1.Children.Add(btnExport);
        btnRemove = Ui.Btn(Loc.T("skin.remove"), () => RemoveSkin(_skinSel), 80); row1.Children.Add(btnRemove);
        right.Children.Add(row1);
        right.Children.Add(GroupSep());
        var row2 = new WrapPanel();
        row2.Children.Add(Ui.Btn(Loc.T("skin.import"), () => ImportSkin(false), 150));
        row2.Children.Add(Ui.Btn(Loc.T("skin.importZip"), () => ImportSkin(true), 150));
        row2.Children.Add(Ui.Btn(Loc.T("skin.openDir"), OpenThemesDir, 150));
        right.Children.Add(row2);
        right.Children.Add(SkinDropArea());
        right.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("skin.hint"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) }));
        var note = new TextBlock { Text = _skinNote, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), FontWeight = FontWeights.SemiBold };
        right.Children.Add(note);
        var rightScroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(rightScroll, 2); root.Children.Add(rightScroll);

        void Show()
        {
            var id = _skinSel;
            name.Text = SkinService.ListName(id);
            int users = _app.Hosts.Count(h => string.Equals(h.Model.Skin, id, StringComparison.OrdinalIgnoreCase));
            info.Text = SkinService.KindLabel(id) + "  ·  id " + id + "  ·  " + Loc.T("skin.usedBy", users);
            extras.Children.Clear();
            bool editable = SkinService.IsUserTheme(id);
            tags.Set(SkinService.CategoriesOf(id), SkinService.AllCategories(), !editable);
            catsNote.Visibility = editable ? Visibility.Collapsed : Visibility.Visible;
            try
            {
                var sk = SkinService.Get(id); headImg.Source = sk.Head; bodyImg.Source = sk.BodyImage;
                foreach (var im in new ImageSource?[] { sk.ScrollLeftImage, sk.ScrollRightImage, sk.AddImage, sk.SearchFieldImage, sk.SearchClearImage })
                    if (im != null) extras.Children.Add(new Image { Source = im, Stretch = Stretch.None, Margin = new Thickness(0, 0, 8, 6), VerticalAlignment = VerticalAlignment.Center });
                // il campo di ricerca puo' essere piu' largo di 420: senza questo il WrapPanel lo taglierebbe a destra
                extras.MaxWidth = Math.Max(420, extras.Children.OfType<Image>().Select(i => i.Source?.Width ?? 0).DefaultIfEmpty(0).Max() + 8);
            }
            catch { headImg.Source = null; bodyImg.Source = null; }
            btnRemove!.IsEnabled = SkinService.IsUserTheme(id);
            btnUse!.Content = Loc.T("skin.use", Cur?.Model.DisplayName ?? "");
            btnUse.IsEnabled = Cur != null;
        }
        list.SelectionChanged += (_, _) => { if (list.SelectedIndex >= 0) { _skinSel = ids[list.SelectedIndex]; Show(); } };
        list.SelectedIndex = Math.Max(0, Array.FindIndex(ids, a => a.Equals(_skinSel, StringComparison.OrdinalIgnoreCase)));
        Show();
        catFilter.SelectionChanged += (_, _) =>
        {
            if (catFilter.SelectedIndex < 0) return;
            var c = Ui.CategoryOf(catFilter);
            if (c.Equals(_listCat, StringComparison.OrdinalIgnoreCase)) return;
            _listCat = c; ids = SkinService.InCategory(c);
            list.ItemsSource = ids.Select(id => $"{SkinService.ListName(id)}   ·   {SkinService.KindLabel(id)}").ToList();
            list.SelectedIndex = Math.Max(0, Array.FindIndex(ids, a => a.Equals(_skinSel, StringComparison.OrdinalIgnoreCase)));
        };
        return root;
    }

    static UIElement GroupSep()
    {
        var l = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10), Opacity = 0.45 };
        l.SetResourceReference(Border.BackgroundProperty, "ThemeSub");
        return l;
    }

    void SkinsChanged(string note)
    {
        _skinNote = note;
        _app.SkinListChanged(); // ricostruisce le schede: l'elenco delle skin si aggiorna anche nella scheda Launcher
    }

    void UseSkin(string id)
    {
        var h = Cur; if (h == null) return;
        h.Model.Skin = id; _app.SkinChanged(h);
        SkinsChanged("");
    }

    void ImportSkin(bool zip)
    {
        string? path;
        if (zip)
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "Skin (zip)|*.zip", Title = Loc.T("skin.importZip") };
            path = d.ShowDialog(this) == true ? d.FileName : null;
        }
        else
        {
            var d = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("skin.import") };
            path = d.ShowDialog(this) == true ? d.FolderName : null;
        }
        if (path != null) ImportSkinPath(path);
    }

    void ImportSkinPath(string path)
    {
        try
        {
            var id = SkinService.ImportFrom(path, n => ConfirmDialog.Ask(Loc.T("skin.exists", n), this), out var note);
            _skinSel = id;
            SkinsChanged(Loc.T("skin.added", SkinService.DisplayName(id)) + (note != null ? " " + note : ""));
        }
        catch (Exception ex) { _skinNote = Loc.T("skin.failed", ex.Message); ConfirmDialog.Info(_skinNote, this); SkinsChanged(_skinNote); }
    }

    void RemoveSkin(string id)
    {
        if (!SkinService.IsUserTheme(id)) return;
        var shown = SkinService.DisplayName(id);
        if (!ConfirmDialog.Ask(Loc.T("skin.confirmRemove", shown), this)) return;
        if (!SkinService.RemoveUserTheme(id)) { SkinsChanged(Loc.T("skin.failed", id)); return; }
        foreach (var h in _app.Hosts.Where(x => string.Equals(x.Model.Skin, id, StringComparison.OrdinalIgnoreCase)).ToList()) { h.Model.Skin = "default"; _app.SkinChanged(h); }
        _skinSel = "default";
        SkinsChanged(Loc.T("skin.removed", shown));
    }

    void ExportSkin(string id)
    {
        var d = new Microsoft.Win32.SaveFileDialog { Filter = "Skin (zip)|*.zip", FileName = SkinService.IsBuiltIn(id) ? id + "-copy.zip" : id + ".zip", Title = Loc.T("skin.export") };
        if (d.ShowDialog(this) != true) return;
        var err = SkinService.Export(id, d.FileName);
        SkinsChanged(err == null ? Loc.T("skin.exported", d.FileName) : Loc.T("skin.failed", err));
    }

    void OpenThemesDir()
    {
        try
        {
            System.IO.Directory.CreateDirectory(SkinService.UserThemesDir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SkinService.UserThemesDir) { UseShellExecute = true });
        }
        catch (Exception ex) { ConfirmDialog.Info(Loc.T("skin.failed", ex.Message), this); }
    }

    /// <summary>Area dove trascinare da Esplora file una cartella o uno zip di skin.</summary>
    UIElement SkinDropArea()
    {
        var text = new TextBlock { Text = Loc.T("skin.drop"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
        Ui.Dim(text);
        Brush Idle() => new SolidColorBrush(Colors.Gray) { Opacity = 0.6 };
        var box = new Border { Height = 90, Margin = new Thickness(0, 10, 8, 0), AllowDrop = true, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(2), BorderBrush = Idle(), Background = Brushes.Transparent, Child = text };
        static string? First(IDataObject d) => d.GetDataPresent(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] f && f.Length > 0 ? f[0] : null;
        static bool Ok(string? p) => p != null && (System.IO.Directory.Exists(p) || p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        box.DragEnter += (_, e) => { e.Effects = Ok(First(e.Data)) ? DragDropEffects.Copy : DragDropEffects.None; box.BorderBrush = Brushes.SteelBlue; e.Handled = true; };
        box.DragOver += (_, e) => { e.Effects = Ok(First(e.Data)) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        box.DragLeave += (_, _) => box.BorderBrush = Idle();
        box.Drop += (_, e) =>
        {
            box.BorderBrush = Idle();
            var p = First(e.Data);
            if (Ok(p)) ImportSkinPath(p!); else ConfirmDialog.Info(Loc.T("skin.dropBad"), this);
            e.Handled = true;
        };
        return box;
    }

    // ============================================================ scheda 1: launcher, gruppi, elementi

    UIElement BuildLaunchersTab()
    {
        // tre colonne ridimensionabili con i divisori: launcher | impostazioni del launcher | elementi
        var root = new Grid { Margin = new Thickness(12) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190), MinWidth = 140 });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(380), MinWidth = 330 });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = ItemsColMin });
        Ui.RememberWidth(root.ColumnDefinitions[0], _app, "settings.launchers"); Ui.RememberWidth(root.ColumnDefinitions[2], _app, "settings.props");

        // --- colonna 1: elenco dei launcher
        var lst = new DockPanel { Margin = new Thickness(0, 0, 4, 0) };
        var lstHead = Ui.Label(Loc.T("set.launcher")); lstHead.FontWeight = FontWeights.SemiBold; lstHead.Margin = new Thickness(0, 0, 0, 4);
        DockPanel.SetDock(lstHead, Dock.Top); lst.Children.Add(lstHead);
        var acts = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        DockPanel.SetDock(acts, Dock.Bottom); lst.Children.Add(acts);
        _launcherBox = new ListBox();
        _launcherBox.SelectionChanged += (_, _) =>
        {
            if (_filling || _launcherBox.SelectedIndex < 0) return;
            _cur = _launcherBox.SelectedIndex; UpdateTypeUi(); RefreshTree(); RefreshPosition(); _app.ShowBadges(_cur); Cur?.Anchor.Flash();
        };
        var mv = new StackPanel { Orientation = Orientation.Horizontal };
        mv.Children.Add(Ui.Btn("▲", () => { var h = Cur; if (h != null) { _cur = _app.MoveLauncher(h, -1); RefreshLaunchers(); } }, 40));
        mv.Children.Add(Ui.Btn("▼", () => { var h = Cur; if (h != null) { _cur = _app.MoveLauncher(h, +1); RefreshLaunchers(); } }, 40));
        acts.Children.Add(mv);
        Button Wide(string t, Action a) { var b = Ui.Btn(t, a, 60); b.Margin = new Thickness(0, 0, 0, 4); return b; }
        acts.Children.Add(Wide(Loc.T("set.new"), () =>
        {
            var n = TextPrompt.Ask(this, Loc.T("lch.title"), Loc.T("lch.name"), Loc.T("lch.new"));
            if (n == null) return;
            var types = new List<string> { "files", "folders" }; var names = new List<string> { Loc.T("lch.typeFiles"), Loc.T("lch.typeFolders") };
            if (_app.Config.General.PetUnlocked) { types.Add("pet"); names.Add(Loc.T("lch.typePet")); }
            int t = ConfirmDialog.Choose(Loc.T("lch.typeQ"), names.ToArray(), this);
            if (t < 0) return;
            _app.AddLauncher(n, types[t]); _cur = _app.Hosts.Count - 1; RefreshLaunchers();
        }));
        acts.Children.Add(Wide(Loc.T("set.rename"), () =>
        {
            var h = Cur; if (h == null) return;
            var n = TextPrompt.Ask(this, Loc.T("lch.title"), Loc.T("lch.name"), h.Model.Name, allowEmpty: true);
            if (n == null) return;
            h.Model.Name = n; _app.LaunchersChanged();
        }));
        acts.Children.Add(Wide(Loc.T("set.deleteLauncher"), () =>
        {
            var h = Cur; if (h == null) return;
            if (_app.Hosts.Count <= 1) { ConfirmDialog.Info(Loc.T("set.lastLauncher"), this); return; }
            if (!ConfirmDialog.Ask(Loc.T("set.confirmDeleteLauncher", h.Model.DisplayName), this)) return;
            _app.RemoveLauncher(h); _cur = 0; RefreshLaunchers();
        }));
        acts.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("set.orderHint"), FontSize = 11, TextWrapping = TextWrapping.Wrap }));
        lst.Children.Add(_launcherBox);
        Grid.SetColumn(lst, 0); root.Children.Add(lst);

        // --- colonna 2: impostazioni del launcher selezionato
        var top = new StackPanel { Margin = new Thickness(6, 0, 6, 0) };

        // --- aspetto (skin)
        var cat = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        var skin = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        _catBox = cat; _skinBox = skin;
        RefreshSkinCombos(true);
        cat.SelectionChanged += (_, _) =>
        {
            if (_filling || cat.SelectedIndex < 0) return;
            _skinCat = Ui.CategoryOf(cat); RefreshSkinCombos(false);
        };
        skin.SelectionChanged += (_, _) =>
        {
            var h = Cur; if (_filling || h == null || skin.SelectedIndex < 0 || skin.SelectedIndex >= _skinIds.Length) return;
            h.Model.Skin = _skinIds[skin.SelectedIndex]; _app.SkinChanged(h);
        };
        var catRow = new DockPanel();
        var catLbl = Ui.Label(Loc.T("cat.label"), LW); DockPanel.SetDock(catLbl, Dock.Left); catRow.Children.Add(catLbl); catRow.Children.Add(cat);
        top.Children.Add(catRow);
        var skinRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        var skinLbl = Ui.Label(Loc.T("set.skin"), LW); DockPanel.SetDock(skinLbl, Dock.Left); skinRow.Children.Add(skinLbl); skinRow.Children.Add(skin);
        top.Children.Add(skinRow);

        // --- orientamento: la barra esce di lato (orizzontale) o verso il basso/l'alto (verticale)
        var orient = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = new[] { Loc.T("set.orientH"), Loc.T("set.orientV") } };
        orient.SelectedIndex = Cur?.Model.Orientation == "vertical" ? 1 : 0;
        orient.SelectionChanged += (_, _) =>
        {
            var h = Cur; if (_filling || h == null || orient.SelectedIndex < 0 || h.Model.Type == "folders") return;
            var o = orient.SelectedIndex == 1 ? "vertical" : "horizontal";
            if (h.Model.Orientation == o) return;
            h.Model.Orientation = o; _app.SkinChanged(h);
        };
        var orientRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        var orientLbl = Ui.Label(Loc.T("set.orientation"), LW); DockPanel.SetDock(orientLbl, Dock.Left); orientRow.Children.Add(orientLbl); orientRow.Children.Add(orient);
        top.Children.Add(orientRow);
        _orientBox = orient;
        _searchChk = Ui.Check(Loc.T("set.searchOn"), Cur?.Model.SearchEnabled ?? true, v =>
        {
            var h = Cur; if (_filling || h == null) return;
            h.Model.SearchEnabled = v; _app.StructureChanged(h);
        });
        _searchChk.Margin = new Thickness(LW, 4, 0, 0);
        top.Children.Add(_searchChk);

        // --- tipo e opzioni del launcher
        _typeText = new TextBlock { Margin = new Thickness(LW, 4, 0, 2), FontWeight = FontWeights.SemiBold };
        _optFiles = new StackPanel(); // nuovi a ogni ricostruzione: uno stesso elemento non può avere due genitori
        top.Children.Add(_typeText);
        _optFiles.Children.Add(Ui.SliderRow(Loc.T("set.iconScale"), 40, 100, Cur?.Model.IconScale ?? 100, v => { var h = Cur; if (h == null || _filling) return; h.Model.IconScale = (int)v; _app.StructureChanged(h); }, 5, "0"));
        _optFiles.Children.Add(Ui.SliderRow(Loc.T("set.spacing"), 0, 20, Cur?.Model.Spacing ?? 2, v => { var h = Cur; if (h == null || _filling) return; h.Model.Spacing = v; _app.StructureChanged(h); }, 1, "0"));
        top.Children.Add(_optFiles);

        // --- posizione e monitor
        // riga 1: monitor (a tutta larghezza); riga 2: X e Y; riga 3: Applica e Centra; riga 4: Individua e Individua tutti
        var posMon = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        var monLabel = Ui.Label(Loc.T("set.monitor"), LW); DockPanel.SetDock(monLabel, Dock.Left); posMon.Children.Add(monLabel);
        _monBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        _monBox.SelectionChanged += (_, _) => { if (!_filling && _monBox.SelectedIndex >= 0) ApplyPosition(); };
        posMon.Children.Add(_monBox);
        top.Children.Add(posMon);
        _xBox = new TextBox { Width = 70, VerticalContentAlignment = VerticalAlignment.Center }; _yBox = new TextBox { Width = 70, VerticalContentAlignment = VerticalAlignment.Center };
        // una riga per X e una per Y: etichetta come «Monitor», casella e pulsanti − / +
        UIElement PosRow(string name, TextBox box)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            var lbl = Ui.Label(name, LW); DockPanel.SetDock(lbl, Dock.Left); row.Children.Add(lbl);
            void Step(int d) { int.TryParse(box.Text, out int v); box.Text = (v + d).ToString(); if (!_filling) ApplyPosition(); }   // ApplyPosition limita il valore e lo riscrive
            // solo cifre (la posizione parte dall'angolo del monitor: niente negativi); invio o uscita dalla casella applicano
            box.PreviewTextInput += (_, e) => e.Handled = e.Text.Any(c => !char.IsDigit(c));
            DataObject.AddPastingHandler(box, (_, e) => { if (e.DataObject.GetData(DataFormats.UnicodeText) is string t && t.Any(c => !char.IsDigit(c))) e.CancelCommand(); });
            box.LostKeyboardFocus += (_, _) => { if (!_filling) ApplyPosition(); };
            box.KeyDown += (_, e) => { if (e.Key == Key.Enter && !_filling) { ApplyPosition(); e.Handled = true; } };
            Button Mk(string t, int d) { var b = new Button { Content = t, Width = 26, Padding = new Thickness(0, 2, 0, 2), Margin = new Thickness(4, 0, 0, 0) }; b.Click += (_, _) => Step(d * ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1)); return b; }
            box.PreviewKeyDown += (_, e) =>
            {
                int d = e.Key == Key.Up ? 1 : e.Key == Key.Down ? -1 : 0; if (d == 0) return;
                Step(d * ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1)); e.Handled = true;
            };
            var sp = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(box); sp.Children.Add(Mk("−", -1)); sp.Children.Add(Mk("+", 1));
            row.Children.Add(sp); return row;
        }
        top.Children.Add(PosRow("X", _xBox)); top.Children.Add(PosRow("Y", _yBox));
        var posBtns1 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(LW, 10, 0, 0) };
        posBtns1.Children.Add(Ui.Btn(Loc.T("set.apply"), ApplyPosition, 90));
        posBtns1.Children.Add(Ui.Btn(Loc.T("set.center"), CenterOnMonitor, 90));
        foreach (Button b in posBtns1.Children) b.Margin = new Thickness(0, 0, 12, 8);
        top.Children.Add(posBtns1);
        var posBtns2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(LW, 0, 0, 0) };
        posBtns2.Children.Add(Ui.Btn(Loc.T("set.locate"), () => Cur?.Anchor.Flash(), 90));
        posBtns2.Children.Add(Ui.Btn(Loc.T("set.locateAll"), () => { foreach (var h in _app.Hosts) h.Anchor.Flash(); }, 110));
        foreach (Button b in posBtns2.Children) b.Margin = new Thickness(0, 0, 12, 8);
        top.Children.Add(posBtns2);
        top.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("set.posHint"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(LW, 2, 0, 0) }));
        var topScroll = new ScrollViewer { Content = top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(topScroll, 2); root.Children.Add(topScroll);
        var split1 = Ui.Splitter(); Grid.SetColumn(split1, 1); root.Children.Add(split1);
        var split2 = Ui.Splitter(); Grid.SetColumn(split2, 3); root.Children.Add(split2);

        // le prime due colonne hanno un tetto e non possono togliere alla terza meno di ItemsColMin: larghezze salvate o finestra ristretta si correggono qui
        {
            var c0 = root.ColumnDefinitions[0]; var c2 = root.ColumnDefinitions[2];
            bool fitting = false;
            double ideal0 = 0, ideal2 = 0, idealAvail = 0; // proporzioni scelte a mano (e spazio disponibile di allora): riducendo la finestra le colonne scalano in proporzione
            double Avail() => root.ActualWidth - split1.ActualWidth - split2.ActualWidth - split1.Margin.Left * 4;
            void Fit(bool fromUser = false)
            {
                if (fitting || root.ActualWidth <= 0) return;
                fitting = true;
                try
                {
                    double budget = Avail() - ItemsColMin;
                    double w0 = c0.Width.IsAbsolute ? c0.Width.Value : c0.ActualWidth, w2 = c2.Width.IsAbsolute ? c2.Width.Value : c2.ActualWidth;
                    if (fromUser || idealAvail <= 0) { ideal0 = w0; ideal2 = w2; idealAvail = Avail(); }
                    else if (Avail() < idealAvail) { double f = Avail() / idealAvail; w0 = ideal0 * f; w2 = ideal2 * f; }
                    else { w0 = ideal0; w2 = ideal2; } // finestra di nuovo larga: tornano le proporzioni scelte
                    double max0 = Math.Max(c0.MinWidth, Math.Min(ListColMax, budget - c2.MinWidth));
                    w0 = Math.Clamp(w0, c0.MinWidth, max0);
                    double max2 = Math.Max(c2.MinWidth, Math.Min(PropsColMax, budget - w0));
                    w2 = Math.Clamp(w2, c2.MinWidth, max2);
                    c0.MaxWidth = max0; c2.MaxWidth = max2;
                    if (c0.Width.IsAbsolute && Math.Abs(c0.Width.Value - w0) > 0.5) c0.Width = new GridLength(w0);
                    if (c2.Width.IsAbsolute && Math.Abs(c2.Width.Value - w2) > 0.5) c2.Width = new GridLength(w2);
                }
                finally { fitting = false; }
            }
            root.SizeChanged += (_, _) => Fit();
            root.Loaded += (_, _) => Fit();
            var dpd = System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ColumnDefinition.WidthProperty, typeof(ColumnDefinition));
            dpd.AddValueChanged(c0, (_, _) => Fit(true)); dpd.AddValueChanged(c2, (_, _) => Fit(true));
        }

        // --- colonna 3: elementi del launcher
        var right = new DockPanel { Margin = new Thickness(6, 0, 0, 0) };
        Grid.SetColumn(right, 4); root.Children.Add(right);

        var info = Ui.Dim(new TextBlock { Text = Loc.T("set.treeInfo"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 6) });
        DockPanel.SetDock(info, Dock.Top); right.Children.Add(info);
        _itemsInfo = info;
        _petNote = Ui.Dim(new TextBlock { Text = Loc.T("set.petNote"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 6), Visibility = Visibility.Collapsed });
        DockPanel.SetDock(_petNote, Dock.Top); right.Children.Add(_petNote);

        // --- pulsanti gruppi/elementi
        // due righe: sopra l'aggiunta (file o cartelle), sotto modifica/elimina/frecce; se manca spazio ogni riga va a capo
        var bar = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(bar, Dock.Bottom);
        var barAdd = new WrapPanel(); var barEdit = new WrapPanel();
        bar.Children.Add(barAdd); bar.Children.Add(barEdit);
        Button Add(string t, Action a, WrapPanel? row = null) { var b = Ui.Btn(t, a, 60); b.Margin = new Thickness(0, 0, 6, 4); (row ?? barAdd).Children.Add(b); return b; }
        _btnAddFiles = Add(Loc.T("set.addFiles"), () => Cur?.Bar.AddFiles());
        _btnAddFolder = Add(Loc.T("set.addFolder"), () => Cur?.Bar.AddFolders());
        _btnAddContents = Add(Loc.T("set.addContents"), () => Cur?.Bar.AddContents());
        _btnAddSep = Add(Loc.T("set.addSeparator"), () => Cur?.Bar.AddSeparator());
        _btnEdit = Add(Loc.T("set.edit"), EditSelected, barEdit);
        _btnDelete = Add(Loc.T("set.delete"), DeleteSelected, barEdit);
        _btnUp = Add("▲", () => MoveSelected(-1), barEdit); _btnUp.MinWidth = 36;
        _btnDown = Add("▼", () => MoveSelected(1), barEdit); _btnDown.MinWidth = 36;
        right.Children.Add(bar);
        _itemsBar = bar;

        // elementi in tabella piatta: Nome, Tipo, Percorso, con bordi leggeri
        _tree = new ListView { BorderThickness = new Thickness(1), SelectionMode = SelectionMode.Single };
        var gv = new GridView { AllowsColumnReorder = false };
        gv.Columns.Add(new GridViewColumn { Header = Loc.T("set.colName"), Width = 170, DisplayMemberBinding = new System.Windows.Data.Binding("Name") });
        gv.Columns.Add(new GridViewColumn { Header = Loc.T("set.colKind"), Width = 80, DisplayMemberBinding = new System.Windows.Data.Binding("Kind") });
        gv.Columns.Add(new GridViewColumn { Header = Loc.T("set.colPath"), Width = 300, DisplayMemberBinding = new System.Windows.Data.Binding("Path") });
        _tree.View = gv;
        _tree.SelectionChanged += (_, _) => UpdateButtons();
        _tree.MouseDoubleClick += (_, _) => EditSelected();
        right.Children.Add(_tree);
        RefreshLaunchers();
        return root;
    }

    /// <summary>Ctrl+Maiusc+P (nascosto): sblocca per sempre le skin della categoria «People»; poi si aggiornano elenchi e launcher.</summary>
    void UnlockPeople()
    {
        if (_app.Config.General.PeopleUnlocked) { ConfirmDialog.Info(Loc.T("skin.peopleAlready"), this); return; }
        _app.Config.General.PeopleUnlocked = true; SkinService.PeopleUnlocked = true; _app.ConfigService.RequestSave();
        _app.SkinsUnlocked();
        ConfirmDialog.Info(Loc.T("skin.peopleUnlocked"), this);
    }

    /// <summary>Ctrl+Maiusc+E: apre l'editor delle skin per il launcher selezionato; la prima volta sblocca anche il tipo di launcher «Pet».</summary>
    public void OpenEditor()
    {
        if (!_app.Config.General.PetUnlocked)
        {
            _app.Config.General.PetUnlocked = true; _app.ConfigService.RequestSave();
            ConfirmDialog.Info(Loc.T("lch.petUnlocked"), this);
        }
        SkinEditorWindow.ShowFor(_app, this, Cur?.Model.Skin ?? "default");
    }

    /// <summary>Aggiorna l'elenco dei launcher (nuovi, rinominati, eliminati).</summary>
    public void RefreshLaunchers()
    {
        _filling = true;
        _launcherBox.ItemsSource = _app.Hosts.Select((h, n) => $"{n + 1}. {h.Model.DisplayName}").ToList();
        _cur = Math.Clamp(_cur, 0, Math.Max(0, _app.Hosts.Count - 1));
        _launcherBox.SelectedIndex = _cur;
        _filling = false;
        UpdateTypeUi();
        RefreshTree();
        RefreshPosition();
        _app.ShowBadges(_cur);
    }

    /// <summary>Seleziona nella lista il launcher da cui sono state aperte le Impostazioni (e lo fa lampeggiare).</summary>
    public void SelectLauncher(LauncherHost h)
    {
        int i = _app.Hosts.IndexOf(h);
        if (i < 0) return;
        _cur = i; RefreshLaunchers();
        h.Anchor.Flash();
    }

    /// <summary>Mostra il tipo del launcher e, per i file, le opzioni di scala e spaziatura; abilita i pulsanti di aggiunta giusti.</summary>
    void UpdateTypeUi()
    {
        var h = Cur; if (h == null) return;
        bool pet = h.Model.Type == "pet", folders = h.Model.Type == "folders", files = !pet && !folders;
        _typeText.Text = Loc.T("set.type") + ": " + Loc.T(pet ? "lch.typePet" : files ? "lch.typeFiles" : "lch.typeFolders");
        _optFiles.Visibility = files ? Visibility.Visible : Visibility.Collapsed;
        if (_searchChk != null) _searchChk.Visibility = pet ? Visibility.Collapsed : Visibility.Visible;
        // il Pet non ha elementi: la colonna a destra mostra solo una nota
        if (_itemsInfo != null) _itemsInfo.Visibility = pet ? Visibility.Collapsed : Visibility.Visible;
        if (_itemsBar != null) _itemsBar.Visibility = pet ? Visibility.Collapsed : Visibility.Visible;
        _tree.Visibility = pet ? Visibility.Collapsed : Visibility.Visible;
        if (_petNote != null) _petNote.Visibility = pet ? Visibility.Visible : Visibility.Collapsed;
        if (_btnAddFiles != null) { _btnAddFiles.Visibility = files ? Visibility.Visible : Visibility.Collapsed; }
        if (_btnAddFolder != null) { _btnAddFolder.Visibility = folders ? Visibility.Visible : Visibility.Collapsed; }
        if (_btnAddContents != null) { _btnAddContents.Visibility = folders ? Visibility.Visible : Visibility.Collapsed; }
        if (_btnAddSep != null) { _btnAddSep.Visibility = files ? Visibility.Visible : Visibility.Collapsed; }
        _filling = true;
        if (_orientBox != null)
        {   // le cartelle hanno solo il verso orizzontale: combo bloccato su «Orizzontale» con una nota
            _orientBox.SelectedIndex = !folders && h.Model.Orientation == "vertical" ? 1 : 0;
            _orientBox.IsEnabled = !folders;
            _orientBox.ToolTip = !folders ? null : Loc.T("set.orientFoldersNote");
            ToolTipService.SetShowOnDisabled(_orientBox, true);
        }
        RefreshSkinCombos(true);
        if (_searchChk != null) _searchChk.IsChecked = h.Model.SearchEnabled;
        foreach (var sp in _optFiles.Children.OfType<StackPanel>())
        {
            var sl = sp.Children.OfType<Slider>().FirstOrDefault(); if (sl == null) continue;
            sl.Value = sl.Maximum == 100 ? h.Model.IconScale : h.Model.Spacing;
        }
        _filling = false;
    }

    /// <summary>Mostra su quale monitor sta il launcher selezionato e dove (pixel dall'angolo del monitor).</summary>
    public void RefreshPosition()
    {
        if (_monBox == null || _xBox == null) return;
        var h = Cur; if (h == null) return;
        var r = h.Anchor.PixelRect; if (r.IsEmpty) return;
        _filling = true;
        var screens = WF.Screen.AllScreens;
        _monBox.ItemsSource = screens.Select((s, i) => Loc.T("set.monitorItem", i + 1, s.Primary ? Loc.T("set.primary") : "", s.Bounds.Width, s.Bounds.Height)).ToList();
        var cur = WF.Screen.FromPoint(new System.Drawing.Point((int)(r.X + r.Width / 2), (int)(r.Y + r.Height / 2)));
        int idx = Array.FindIndex(screens, s => s.DeviceName == cur.DeviceName);
        _monBox.SelectedIndex = Math.Max(0, idx);
        _xBox.Text = ((int)(r.X - cur.WorkingArea.Left)).ToString();
        _yBox.Text = ((int)(r.Y - cur.WorkingArea.Top)).ToString();
        _filling = false;
    }

    /// <summary>Sposta il launcher sul monitor scelto, alle coordinate indicate (sempre dentro il desktop).</summary>
    void ApplyPosition()
    {
        var h = Cur; if (h == null || _monBox.SelectedIndex < 0) return;
        var screens = WF.Screen.AllScreens;
        if (_monBox.SelectedIndex >= screens.Length) return;
        var wa = screens[_monBox.SelectedIndex].WorkingArea;
        // limiti: dentro l'area di lavoro del monitor (0 .. larghezza/altezza meno l'icona); casella vuota o non valida = posizione attuale
        var cr = h.Anchor.PixelRect; int iw = cr.IsEmpty ? 0 : (int)cr.Width, ih = cr.IsEmpty ? 0 : (int)cr.Height;
        int maxX = Math.Max(0, wa.Width - iw), maxY = Math.Max(0, wa.Height - ih);
        bool okX = int.TryParse(_xBox.Text, out int x), okY = int.TryParse(_yBox.Text, out int y);
        if (!okX) x = cr.IsEmpty ? 0 : (int)cr.X - wa.Left;
        if (!okY) y = cr.IsEmpty ? 0 : (int)cr.Y - wa.Top;
        x = Math.Clamp(x, 0, maxX); y = Math.Clamp(y, 0, maxY);
        _xBox.Text = x.ToString(); _yBox.Text = y.ToString();
        h.Anchor.MoveToPx(wa.Left + x, wa.Top + y);
        h.Anchor.Flash();
        RefreshPosition();
    }

    /// <summary>Porta l'icona al centro dell'area di lavoro del monitor scelto nel menu.</summary>
    void CenterOnMonitor()
    {
        var h = Cur; if (h == null || _monBox.SelectedIndex < 0) return;
        var screens = WF.Screen.AllScreens;
        if (_monBox.SelectedIndex >= screens.Length) return;
        var wa = screens[_monBox.SelectedIndex].WorkingArea;
        h.Anchor.CenterInPx(new Rect(wa.Left, wa.Top, wa.Width, wa.Height));
        h.Anchor.Flash();
        RefreshPosition();
    }

    public void RefreshTree()
    {
        if (_tree == null) return;
        object? selTag = (_tree.SelectedItem as ListViewItem)?.Tag;
        _tree.Items.Clear();
        var host = Cur;
        if (host == null) return;
        foreach (var it in host.Model.Items)
        {
            if (it.Kind == "separator")
            {
                var si = new ListViewItem { Content = new ItemRow("──  " + Loc.T("set.separator") + "  ──", "", ""), Tag = it };
                _tree.Items.Add(si);
                if (it == selTag) si.IsSelected = true;
                continue;
            }
            var broken = LaunchService.TargetExists(it) ? "" : Loc.T("set.notFound");
            var kind = it.Kind == "contents" ? Loc.T("set.contents") : Loc.T(Directory.Exists(it.TargetPath) ? "set.kindFolder" : "set.kindFile");
            var ti = new ListViewItem { Content = new ItemRow(it.Label ?? "", kind, it.TargetPath + broken), Tag = it, ToolTip = it.TargetPath };
            if (broken != "") ti.Foreground = Brushes.Firebrick;
            _tree.Items.Add(ti);
            if (it == selTag) ti.IsSelected = true;
        }
        UpdateButtons();
    }

    void UpdateButtons()
    {
        bool has = (_tree.SelectedItem as ListViewItem)?.Tag != null;
        foreach (var b in new[] { _btnEdit, _btnDelete, _btnUp, _btnDown }) if (b != null) b.IsEnabled = has;
    }

    void EditSelected()
    {
        var host = Cur; if (host == null) return;
        if ((_tree.SelectedItem as ListViewItem)?.Tag is LauncherItemModel it && it.Kind != "separator" && EditItemDialog.Edit(it, this)) _app.StructureChanged(host);
    }

    void DeleteSelected()
    {
        var host = Cur; if (host == null) return;
        if ((_tree.SelectedItem as ListViewItem)?.Tag is LauncherItemModel it && (it.Kind == "separator" || ConfirmDialog.Ask(Loc.T("confirm.deleteItem", it.Label), this)))
        { host.Model.Items.Remove(it); _app.StructureChanged(host); }
    }

    void MoveSelected(int dir)
    {
        var host = Cur; if (host == null) return;
        if ((_tree.SelectedItem as ListViewItem)?.Tag is LauncherItemModel it)
        {
            var l = host.Model.Items; int i = l.IndexOf(it), j = i + dir;
            if (i < 0 || j < 0 || j >= l.Count) return;
            l.RemoveAt(i); l.Insert(j, it);
            _app.StructureChanged(host);
        }
    }

    // ============================================================ scheda 2: generali

    UIElement BuildGeneralTab()
    {
        var g = _app.Config.General;
        var p = new StackPanel(); // colonna 1: lingua, tema (uno sotto l'altro), comportamento
        var p2 = new StackPanel(); // colonna 2: scorrimento e divisori

        var langs = new[] { "auto", "it", "en" };
        var names = new[] { Loc.T("set.langAuto"), "Italiano", "English" };
        var lang = new ComboBox { ItemsSource = names };
        lang.SelectedIndex = Math.Max(0, Array.IndexOf(langs, g.Language));
        lang.SelectionChanged += (_, _) =>
        {
            if (lang.SelectedIndex < 0 || langs[lang.SelectedIndex] == g.Language) return;
            g.Language = langs[lang.SelectedIndex];
            _app.LanguageChanged(); // si aggiorna subito, senza riavviare
        };
        var themes = new[] { "system", "light", "dark" };
        var themeBox = new ComboBox { ItemsSource = new[] { Loc.T("set.themeSystem"), Loc.T("set.themeLight"), Loc.T("set.themeDark") } };
        themeBox.SelectedIndex = Math.Max(0, Array.IndexOf(themes, g.Theme));
        themeBox.SelectionChanged += (_, _) =>
        {
            if (themeBox.SelectedIndex < 0 || themes[themeBox.SelectedIndex] == g.Theme) return;
            g.Theme = themes[themeBox.SelectedIndex];
            ThemeService.Apply(g.Theme); // cambia subito, senza riavviare
            _app.ConfigService.RequestSave();
        };
        p.Children.Add(Ui.Header(Loc.T("set.language"))); p.Children.Add(lang);
        p.Children.Add(Ui.Header(Loc.T("set.theme"))); p.Children.Add(themeBox);

        p.Children.Add(Ui.Header(Loc.T("set.behavior")));
        p.Children.Add(Ui.Check(Loc.T("set.startup"), StartupService.IsEnabled(), v => { g.StartWithWindows = v; StartupService.SetEnabled(v); _app.ConfigService.RequestSave(); }));
        p.Children.Add(Ui.Check(Loc.T("set.tray"), g.ShowTrayIcon, v => { g.ShowTrayIcon = v; _app.SetTrayVisible(v); _app.ConfigService.RequestSave(); }));
        p.Children.Add(Ui.Check(Loc.T("set.closeOthers"), g.CloseOtherBars, v => { g.CloseOtherBars = v; _app.ConfigService.RequestSave(); }));
        p.Children.Add(Ui.Check(Loc.T("set.alwaysOnTop"), g.AlwaysOnTop, v => { g.AlwaysOnTop = v; _app.ApplyAlwaysOnTop(); _app.ConfigService.RequestSave(); }));
        p.Children.Add(Ui.Check(Loc.T("set.closeOnLaunch"), g.CloseOnLaunch, v => { g.CloseOnLaunch = v; _app.ConfigService.RequestSave(); }));

        p2.Children.Add(Ui.Header(Loc.T("set.scrolling")));
        p2.Children.Add(Ui.SliderRow(Loc.T("set.scrollRepeat"), 40, 500, Math.Clamp(g.ScrollRepeatMs, 40, 500), v => { g.ScrollRepeatMs = (int)v; _app.ConfigService.RequestSave(); }, 10, "0"));
        p2.Children.Add(Ui.SliderRow(Loc.T("set.arrowItems"), 0, 20, Math.Clamp(g.ArrowItems, 0, 20), v => { g.ArrowItems = (int)v; _app.ConfigService.RequestSave(); }, 1, "0"));
        p2.Children.Add(Ui.SliderRow(Loc.T("set.wheelLines"), 0, 10, Math.Clamp(g.WheelLines, 0, 10), v => { g.WheelLines = (int)v; _app.ConfigService.RequestSave(); }, 1, "0"));
        p2.Children.Add(Ui.SliderRow(Loc.T("set.tooltipDelay"), 0, 1000, Math.Clamp(g.TooltipDelayMs, 0, 1000), v => { g.TooltipDelayMs = (int)v; _app.ConfigService.RequestSave(); foreach (var hh in _app.Hosts) hh.Bar.Rebuild(); }, 10, "0"));

        p2.Children.Add(Ui.Header(Loc.T("set.dividers")));
        void Dv() { Ui.RestyleDividers(g); _app.ConfigService.RequestSave(); }
        p2.Children.Add(Ui.Check(Loc.T("set.dividerOn"), g.DividerVisible, v => { g.DividerVisible = v; Dv(); }));
        p2.Children.Add(Ui.SliderRow(Loc.T("set.dividerThickness"), 2, 12, g.DividerThickness, v => { g.DividerThickness = v; Dv(); }, 1, "0"));
        p2.Children.Add(Ui.SliderRow(Loc.T("set.dividerAlpha"), 0.05, 1, g.DividerAlpha, v => { g.DividerAlpha = Math.Round(v, 2); Dv(); }, 0.05, "0.00"));
        var dcol = Ui.ColorRow(Loc.T("set.dividerColor"), g.DividerColor, v => { g.DividerColor = v; Dv(); });
        dcol.Children.Add(Ui.Btn(Loc.T("set.dividerThemeColor"), () => { g.DividerColor = ""; Dv(); }, 90));
        p2.Children.Add(dcol);

        var cols = new Grid { Margin = new Thickness(20) };
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 280 });
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 280 });
        Grid.SetColumn(p2, 2); cols.Children.Add(p); cols.Children.Add(p2);
        return cols;
    }

    // ============================================================ scheda 3: dati JSON

    UIElement BuildDataTab()
    {
        var p = new StackPanel { Margin = new Thickness(20) };
        p.Children.Add(Ui.Header(Loc.T("set.config")));
        p.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("set.configInfo", _app.ConfigService.ConfigPath),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) }));
        var r = new WrapPanel();
        r.Children.Add(Ui.Btn(Loc.T("set.export"), () =>
        {
            var d = new Microsoft.Win32.SaveFileDialog { Filter = Loc.T("set.jsonFilter"), FileName = "meowly-config.json" };
            if (d.ShowDialog(this) != true) return;
            _app.ConfigService.Save();
            var err = _app.ConfigService.Export(d.FileName);
            ConfirmDialog.Info(err ?? Loc.T("set.exported"), this);
        }, 110));
        r.Children.Add(Ui.Btn(Loc.T("set.import"), () =>
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("set.jsonFilter") };
            if (d.ShowDialog(this) != true) return;
            int c = ConfirmDialog.Choose(Loc.T("set.importHow"), new[] { Loc.T("set.append"), Loc.T("set.replace") }, this);
            if (c < 0) return;
            bool append = c == 0;
            if (!ConfirmDialog.Ask(Loc.T(append ? "set.confirmAppend" : "set.confirmReplace"), this)) return;
            var err = _app.ConfigService.Import(d.FileName, append);
            if (err != null) ConfirmDialog.Info(Loc.T("set.importFail", err), this);
            else { _app.ConfigReplaced(); ConfirmDialog.Info(Loc.T(append ? "set.appended" : "set.replaced"), this); }
        }, 110));
        r.Children.Add(Ui.Btn(Loc.T("set.openData"), () => LaunchService.OpenFolder(ConfigService.DataDir), 140));
        r.Children.Add(Ui.Btn(Loc.T("set.reset"), () =>
        {
            if (!ConfirmDialog.Ask(Loc.T("set.confirmReset"), this)) return;
            _app.ConfigService.ResetToDefaults(); _app.ConfigReplaced();
        }, 170));
        p.Children.Add(r);

        // --- backup e ripristino: configurazione + temi importati in un solo zip
        p.Children.Add(Ui.Header(Loc.T("set.backup")));
        p.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("set.backupInfo"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) }));
        var b = new WrapPanel();
        b.Children.Add(Ui.Btn(Loc.T("set.backupCreate"), () =>
        {
            var d = new Microsoft.Win32.SaveFileDialog { Filter = Loc.T("set.backupFilter"), FileName = $"meowly-backup-{DateTime.Now:yyyyMMdd}.zip" };
            if (d.ShowDialog(this) != true) return;
            var err = BackupService.Create(_app.ConfigService, d.FileName, out int themes);
            ConfirmDialog.Info(err != null ? Loc.T("set.backupFail", err) : Loc.T("set.backupDone", themes), this);
        }, 130));
        b.Children.Add(Ui.Btn(Loc.T("set.backupRestore"), () =>
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("set.backupFilter") };
            if (d.ShowDialog(this) != true) return;
            if (!ConfirmDialog.Ask(Loc.T("set.backupConfirm"), this)) return;
            var err = BackupService.Restore(_app.ConfigService, d.FileName, out int themes);
            if (err != null) { ConfirmDialog.Info(Loc.T("set.backupFail", err), this); return; }
            ThemeService.Apply(_app.Config.General.Theme);
            _app.ApplyAlwaysOnTop();
            _app.ConfigReplaced();
            ConfirmDialog.Info(Loc.T("set.backupRestored", themes), this);
        }, 150));
        p.Children.Add(b);
        return p;
    }
}

/// <summary>Riga della tabella degli elementi (Nome, Tipo, Percorso).</summary>
sealed record ItemRow(string Name, string Kind, string Path);
