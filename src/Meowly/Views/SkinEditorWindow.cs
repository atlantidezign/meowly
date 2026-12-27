#if EDITOR_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>
/// Editor dei parametri di una skin (strumento per chi prepara le grafiche, si apre con Ctrl+Shift+E dalle Impostazioni).
/// Le modifiche si vedono subito su tutti i launcher che usano quella skin; "Salva" le scrive nel suo skin.json
/// (solo le chiavi toccate: il resto del file, nome compreso, resta com'è). Le immagini .png non si editano qui.
/// </summary>
public sealed class SkinEditorWindow : Window
{
    static SkinEditorWindow? _open;

    readonly AppController _app;
    readonly ComboBox _skins = new() { Width = 200 };
    readonly Ui.TagEditor _cats = new();
    readonly CheckBox _real = new(), _complete = new();
    /// <summary>Nome mostrato della skin (campo «name» del skin.json, non la cartella): al massimo 64 caratteri, unico; si applica con Invio o uscendo dal campo.</summary>
    readonly TextBox _name = new() { Width = 300, MaxLength = SkinService.MaxNameLength, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
    string _nameOk = "";   // l'ultimo nome valido: quello che è in _work
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    /// <summary>Le sezioni dell'editor (nome + contenuto); le mostra una per volta il pannello centrale, scelte dall'elenco a sinistra.</summary>
    sealed class PageList
    {
        public readonly List<(string Header, UIElement Content)> Items = new();
        int _sel = -1;
        public event Action? SelectionChanged;
        public int SelectedIndex
        {
            get => _sel;
            set { _sel = Items.Count == 0 ? -1 : Math.Clamp(value, 0, Items.Count - 1); SelectionChanged?.Invoke(); }
        }
        public string? SelectedHeader => _sel >= 0 && _sel < Items.Count ? Items[_sel].Header : null;
        public void Clear() { Items.Clear(); _sel = -1; SelectionChanged?.Invoke(); }
        public void Add(string header, UIElement content) { Items.Add((header, content)); if (_sel < 0) { _sel = 0; SelectionChanged?.Invoke(); } }
    }
    readonly PageList _tabs = new();
    readonly ListBox _nav = new() { BorderThickness = new Thickness(0, 0, 1, 0), Background = Brushes.Transparent, Padding = new Thickness(0, 0, 4, 0) };
    readonly ContentControl _pageHost = new();
    bool _navBusy;
    static readonly (string group, string[] pages)[] NavGroups =
    {
        ("ASPETTO", new[] { "Immagini", "Testa", "Corpo", "Margini" }),
        ("POSIZIONI", new[] { "Pulsanti", "Ricerca" }),
        ("DISPOSIZIONE", new[] { "File", "Cartelle" }),
        ("CONTENUTO", new[] { "Testo", "Linee", "Modalità" }),   // in fondo, dopo una riga: da qui in giù i valori sono uguali per tutti i versi
    };
    CutPreview? _preview;
    MarginPreview? _marginPrev, _searchPrev;
    DotsPreview? _dotsPrev;
    FilesPreview? _filesPrev;
    LinePreview? _lineH, _lineV;
    TextPreview? _textPrev;
    SearchTextPreview? _searchTextPrev;
    /// <summary>Un problema di completezza: testo, sezione e verso (0 base, 1 sinistra, 2 basso, 3 alto) a cui porta il clic; Page vuota = nessuna sezione.</summary>
    sealed record Problem(string Text, string Page, int Verse);
    /// <summary>Pulsante in alto: «✓ Skin completa» oppure «⚠ Problemi (n)» con l'elenco, che porta alla sezione giusta.</summary>
    readonly Button _problemsBtn = new() { Margin = new Thickness(12, 0, 0, 0), Padding = new Thickness(10, 2, 10, 2), FontWeight = FontWeights.SemiBold };
    List<Problem> _problems = new();
    /// <summary>Schede di notifica in alto a destra: verde (fatto), giallo (avviso) spariscono dopo circa 5 s; rosso (errore) resta finché non si chiude con ✕.</summary>
    enum Toast { Ok, Warn, Error }
    readonly StackPanel _toasts = new() { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 10, 20, 0), Width = 360 };
    readonly Dictionary<string, Border> _toastKeys = new();
    /// <summary>Immagini obbligatorie di ogni skin (nella parte base: i versi le ereditano): chiave json e nome mostrato.</summary>
    static readonly (string key, string name)[] Required =
    {
        ("head", "Testa"), ("body", "Corpo"), ("scroll.left", "Freccia verso la testa"), ("scroll.right", "Freccia verso la coda"),
        ("add", "Pulsante +"), ("search.field", "Ricerca: campo"), ("search.clear", "Ricerca: X (cancella)"),
    };
    ComposePreview? _compose;
    TextBlock? _scaleInfo;
    Image? _realHead, _realBody;
    Canvas? _realCanvas;   // testa e corpo alle loro posizioni reciproche reali, a grandezza naturale
    string[] _images = Array.Empty<string>();
    const string Empty = "(vuoto)", Missing = " (mancante)";
    JsonObject _work = new();
    string _id = "default";
    string? _path;
    bool _loading;
    /// <summary>Il json com'era all'ultimo caricamento o salvataggio: se _work è diverso ci sono modifiche non salvate (si azzera da solo con «Annulla modifiche», «⟳» e il salvataggio).</summary>
    string _baseline = "";
    bool IsDirty => Pretty(_work) != _baseline;
    string _prefix = "";   // "" = base (da sinistra a destra), altrimenti "left." | "down." | "up."
    readonly VersePicker _dir = new(new[] { "Da sinistra a destra (base)", "Da destra a sinistra", "Dall'alto in basso", "Dal basso verso l'alto" }, new[] { "→", "←", "↓", "↑" });

    /// <summary>Scelta del verso: 4 pulsanti con la sola freccia (testo intero nel tooltip), sempre uno attivo; stessa interfaccia essenziale della vecchia ComboBox.</summary>
    /// <summary>Freccia disegnata del verso (0 → , 1 ←, 2 ↓, 3 ↑), centrata esattamente; usata nella colonna sinistra e nei pulsanti del verso.</summary>
    static System.Windows.Shapes.Path ArrowPath(int verse, double size, string brushKey)
    {
        var p = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M1,8 L15,8 M9,2 L15,8 L9,14"), StrokeThickness = 1.8, Width = size, Height = size, Stretch = Stretch.Uniform,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(verse switch { 1 => 180, 2 => 90, 3 => 270, _ => 0 }), IsHitTestVisible = false,
        };
        p.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, brushKey);
        return p;
    }

    sealed class VersePicker : StackPanel
    {
        readonly Button[] _btns;
        int _sel;
        public string[] Items { get; }
        public string[] Arrows { get; }
        public event Action? SelectionChanged;
        public int SelectedIndex { get => _sel; set { if (value < 0 || value >= _btns.Length) return; bool ch = value != _sel; _sel = value; Refresh(); if (ch) SelectionChanged?.Invoke(); } }
        public string? SelectedItem => Items[_sel];
        public VersePicker(string[] names, string[] arrows)
        {
            Items = names; Arrows = arrows; Orientation = Orientation.Horizontal; VerticalAlignment = VerticalAlignment.Center;
            _btns = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var b = new Button { Template = ButtonTemplate(), Content = ArrowPath(i, 14, "ThemeAccent"), MinWidth = 40, Height = 30, Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), ToolTip = names[i], Focusable = true };
                b.Click += (_, _) => SelectedIndex = idx;   // un clic sull'attivo non lo spegne
                _btns[i] = b; Children.Add(b);
            }
            Refresh();
        }
        /// <summary>Modello del pulsante: come quello del tema, ma con Tag="active" lo sfondo resta quello d'accento anche col mouse sopra.</summary>
        static ControlTemplate ButtonTemplate() => (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "<Border x:Name='bd' Background='{DynamicResource ThemeButton}' BorderBrush='{DynamicResource ThemeBorder}' BorderThickness='1' CornerRadius='4' Padding='{TemplateBinding Padding}'>" +
            "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers>" +
            "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Background' Value='{DynamicResource ThemeHover}'/></Trigger>" +
            "<Trigger Property='IsPressed' Value='True'><Setter TargetName='bd' Property='Background' Value='{DynamicResource ThemePressed}'/></Trigger>" +
            "<Trigger Property='Tag' Value='active'><Setter TargetName='bd' Property='Background' Value='{DynamicResource ThemeAccent}'/></Trigger>" +
            "<Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource ThemeAccent}'/></Trigger>" +
            "</ControlTemplate.Triggers></ControlTemplate>");

        void Refresh()
        {
            for (int i = 0; i < _btns.Length; i++)
            {
                var arrow = (System.Windows.Shapes.Path)_btns[i].Content;   // attivo: sfondo d'accento e freccia in colore del testo d'accento; gli altri: freccia colorata
                _btns[i].Tag = i == _sel ? "active" : null;   // l'attivo ha sfondo d'accento fisso (nessun hover); l'hover resta sugli altri
                arrow.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, i == _sel ? "ThemeAccentText" : "ThemeAccent");
            }
        }
    }

    /// <summary>Da chiamare prima di uscire dall'applicazione: se l'editor è aperto con modifiche non salvate chiede cosa fare. False = annullato, non uscire.</summary>
    public static bool ConfirmClose()
    {
        if (_open == null) return true;
        return _open.ConfirmDiscard();
    }

    /// <summary>Se ci sono modifiche non salvate chiede Salva / Non salvare / Annulla. True = si può procedere (salvato o scartato), false = annullato o salvataggio non riuscito.</summary>
    bool ConfirmDiscard()
    {
        if (_loading) return true;
        CommitName();
        if (!IsDirty) return true;
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        var shown = Get("name")?.ToString();
        int r = ConfirmDialog.Choose(Loc.T("ed.dirty", string.IsNullOrWhiteSpace(shown) ? _id : shown), new[] { Loc.T("ed.saveBtn"), Loc.T("ed.dontSave") }, this);
        if (r == 0) { Save(); return !IsDirty; }   // salvataggio non riuscito: si resta dov'è
        if (r != 1) return false;
        SkinService.Overrides.Remove(_id);   // scartate: tutti i launcher tornano alla skin su disco
        try { _app.SkinEdited(_id); } catch { }
        _baseline = Pretty(_work);   // niente seconda domanda se si sta chiudendo
        return true;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!ConfirmDiscard()) e.Cancel = true;
        base.OnClosing(e);
    }

    /// <summary>L'editor è aperto su questa skin (finché lo è, lo Skin browser non la modifica).</summary>
    public static bool IsOpenOn(string id) => _open != null && string.Equals(_open._id, id, StringComparison.OrdinalIgnoreCase);

    public static void ShowFor(AppController app, Window? owner, string skinId)
    {
        if (_open != null) { _open.Activate(); return; }
        _open = new SkinEditorWindow(app, owner, skinId);
        _open.Show();
    }

    SkinEditorWindow(AppController app, Window? owner, string skinId)
    {
        _app = app;
        Title = "Editor parametri skin";
        Ui.Themed(this);
        PreviewKeyDown += (_, e) =>
        {   // Ctrl+Maiusc+B: Skin browser
            if (e.Key == Key.B && (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift))
            { SkinBrowserWindow.ShowFor(_app, this); e.Handled = true; }
        };
        ShowInTaskbar = false; Topmost = true;
        Width = 1120; Height = 900; MinWidth = 900; MinHeight = 600;
        var pw = _app.Config.General.PanelWidths ??= new();
        if (pw.TryGetValue("editor.w", out var ew) && pw.TryGetValue("editor.h", out var eh) && ew >= MinWidth && eh >= MinHeight && ew < 6000 && eh < 4000) { Width = ew; Height = eh; }
        SizeChanged += (_, _) => { if (IsLoaded && WindowState == WindowState.Normal) { pw["editor.w"] = ActualWidth; pw["editor.h"] = ActualHeight; _app.ConfigService.RequestSave(); } }; ResizeMode = ResizeMode.CanResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Closed += (_, _) =>
        {
            _open = null;
            foreach (var c in _toasts.Children.OfType<Border>()) (c.Tag as DispatcherTimer)?.Stop();
            var ids = SkinService.DiskFirst.ToArray(); SkinService.DiskFirst.Clear();   // finito l'editor, le immagini tornano a quelle compilate
            foreach (var i in ids) { try { _app.SkinEdited(i); } catch { } }
        };

        var root = new DockPanel { Margin = new Thickness(16), LastChildFill = true };
        static T Top<T>(T e) where T : UIElement { DockPanel.SetDock(e, Dock.Top); return e; }
        static T Bottom<T>(T e) where T : UIElement { DockPanel.SetDock(e, Dock.Bottom); return e; }
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(Ui.Label("Skin", 50)); top.Children.Add(_skins);
        var versoLabel = Ui.Label("Verso", 60); versoLabel.Margin = new Thickness(24, 0, 0, 0);   // staccata dal campo Skin a sinistra
        top.Children.Add(versoLabel); top.Children.Add(_dir);
        var copyBtn = Ui.Btn("Copia ▾", () => { }, 80); copyBtn.Margin = new Thickness(12, 0, 0, 0);
        copyBtn.ToolTip = "Copia tutto il verso scelto in altri versi, oppure prendi tutto da un altro verso.";
        copyBtn.Click += (_, _) => { var m = BuildCopyMenu(); m.PlacementTarget = copyBtn; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; };
        top.Children.Add(copyBtn);
        var browserBtn = Ui.Btn(Loc.T("sb.open"), () => SkinBrowserWindow.ShowFor(_app, this), 110); browserBtn.Margin = new Thickness(12, 0, 0, 0);
        browserBtn.ToolTip = Loc.T("sb.openTip");
        top.Children.Add(browserBtn);
        _problemsBtn.Click += (_, _) => ShowProblems();
        top.Children.Add(_problemsBtn);
        _dir.SelectedIndex = 0;
        _dir.SelectionChanged += () =>
        {
            _filesPrev?.ResetCount();   // cambiando verso l'anteprima dei file torna a 5 rettangoli
            if (_loading) return;
            _prefix = _dir.SelectedIndex switch { 1 => "left.", 2 => "down.", 3 => "up.", _ => "" };
            int keep = _tabs.SelectedIndex;
            _loading = true; BuildTabs(); _tabs.SelectedIndex = Math.Clamp(keep, 0, _tabs.Items.Count - 1); _loading = false;
            Say(_prefix == "" ? "Valori di base (da sinistra a destra): valgono per tutti i versi che non hanno un proprio valore."
                              : "Valori solo per questo verso: lasciando vuoto un campo vale quello di base. Nella scheda Immagini scegli i file di questo verso e per quale verso sono disegnati (se diverso, vengono specchiati o ruotati).");
        };
        root.Children.Add(Top(top));
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        nameRow.Children.Add(Ui.Label("Nome", 50)); nameRow.Children.Add(_name);
        nameRow.Children.Add(Ui.Dim(new TextBlock { Text = "Come si chiama nell'elenco delle skin (max " + SkinService.MaxNameLength + " caratteri, diverso da tutte le altre). Invio per applicare; la cartella non cambia.", FontSize = 11, VerticalAlignment = VerticalAlignment.Center }));
        _name.ToolTip = "Nome mostrato (campo «name» dello skin.json). Non vuoto, al massimo 64 caratteri, unico tra tutte le skin (maiuscole e minuscole contano uguale).";
        _name.LostFocus += (_, _) => CommitName();
        _name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { CommitName(); e.Handled = true; } };
        DataObject.AddPastingHandler(_name, (_, e) =>
        {
            if (e.DataObject.GetData(DataFormats.UnicodeText) is string t && _name.Text.Length - _name.SelectionLength + t.Length > SkinService.MaxNameLength)
                Warn("Testo incollato troncato: il nome può avere al massimo " + SkinService.MaxNameLength + " caratteri.");
        });
        root.Children.Add(Top(nameRow));
        var catRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        var catLbl = Ui.Label("Categorie", 70); catLbl.VerticalAlignment = VerticalAlignment.Top; catLbl.Margin = new Thickness(0, 4, 0, 0);
        catRow.Children.Add(catLbl); catRow.Children.Add(_cats);
        _cats.ToolTip = "Categorie (tag) della skin, campo «categories» dello skin.json: servono a filtrare gli elenchi delle skin. Scrivi e premi Invio (o +); × per toglierla. Al massimo " + SkinService.MaxCategories + ", " + SkinService.MaxCategoryLength + " caratteri ciascuna.";
        _cats.Changed += l =>
        {
            if (_loading) return;
            SkinService.SetCategories(_work, l);
            Apply();
            _app.SkinListChanged();   // le combo delle categorie nelle Impostazioni si aggiornano
            Ok("Categorie cambiate. Non ancora salvate su disco: usa «Salva su skin.json».");
        };
        root.Children.Add(Top(catRow));
        _real.Content = "Realistic";
        _real.ToolTip = Loc.T("sb.realTip");
        _real.Margin = new Thickness(0, 6, 0, 0);
        _real.Click += (_, _) =>
        {
            if (_loading) return;
            SkinService.SetRealistic(_work, _real.IsChecked == true);
            Apply();
            _app.SkinListChanged();
            Ok("Realistic cambiato. Non ancora salvato su disco: usa «Salva su skin.json».");
        };
        _complete.Content = Loc.T("sb.col.complete");
        _complete.ToolTip = Loc.T("sb.completeTip");
        _complete.Margin = new Thickness(0, 2, 0, 0);
        _complete.Click += (_, _) =>
        {
            if (_loading) return;
            SkinService.SetComplete(_work, _complete.IsChecked == true);
            Apply();
            Ok("Completa cambiato. Non ancora salvato su disco: usa «Salva su skin.json».");
        };
        root.Children.Add(Top(_real));
        root.Children.Add(Top(_complete));
        root.Children.Add(Top(Ui.Dim(new TextBlock
        {
            Text = "Le modifiche si vedono subito. Per vedere i versi in basso/alto imposta un launcher su «Verticale»; sinistra/destra dipendono da dove sta la testa. "
                 + "Freccia su/giù cambiano il valore (Maiusc = ×10, Ctrl+Maiusc = ×100). Nell'anteprima di composizione: Ctrl/Maiusc+clic o Maiusc+trascina per selezionare più elementi, calamita con linee guida, allinea e distribuisci.",
            TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 4, 0, 0),
        })));
        // anteprima del corpo con i tagli: dentro la scheda "Corpo" (colonna centrale)
        _preview = new CutPreview(ReadCuts, SetCuts);
        _marginPrev = new MarginPreview(ReadMargins, SetMargins);
        _searchPrev = new MarginPreview(ReadSearchPad, SetSearchPad, new[] { "search.paddingLeft (testo: margine a sinistra)", "search.paddingRight (testo: margine a destra, per la X)", "", "" }, true, ReadClearOverlay);
        _dotsPrev = new DotsPreview(CurrentSkinOrNull);
        _filesPrev = new FilesPreview(CurrentSkinOrNull);
        _textPrev = new TextPreview(CurrentSkinOrNull); _searchTextPrev = new SearchTextPreview(CurrentSkinOrNull);
        _lineH = new LinePreview(CurrentSkinOrNull, true); _lineV = new LinePreview(CurrentSkinOrNull, false);
        // composizione testa + corpo: colonna di destra, sempre
        _compose = new ComposePreview(ReadPose, SetPose, SetButtons);
        _tabs.SelectionChanged += () =>
        {
            _pageHost.Content = _tabs.SelectedIndex >= 0 ? _tabs.Items[_tabs.SelectedIndex].Content : null;
            SyncNav();
            UpdatePreviewVisibility();
        };
        _nav.SelectionChanged += (_, _) =>
        {
            if (_navBusy) return;
            if (_nav.SelectedItem is ListBoxItem { Tag: int i }) _tabs.SelectedIndex = i;
        };

        var save = Ui.Btn("Salva su skin.json", Save, 140);
        var copy = Ui.Btn("Copia JSON", () => { Clipboard.SetText(Pretty(_work)); Ok("JSON copiato negli appunti."); }, 100);
        var revert = Ui.Btn("Annulla modifiche", () => Load(_id), 130);
        var reload = Ui.Btn("⟳", Reload, 36);
        reload.ToolTip = "Rileggi da disco: skin.json e immagini (utile se hai modificato il json a mano o aggiunto/tolto immagini). "
                       + "Le immagini dichiarate ma non più presenti vengono svuotate. Le modifiche non salvate si perdono.";
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        bar.Children.Add(save); bar.Children.Add(copy); bar.Children.Add(revert); bar.Children.Add(reload);
        // dal basso: stato, pulsanti, anteprime; il resto va alle schede
        root.Children.Add(Bottom(Ui.Dim(_status)));
        root.Children.Add(Bottom(bar));
        // centro: elenco delle sezioni | pannello della sezione | anteprima; il pannello e l'anteprima si ridimensionano con i divisori
        var body = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170), MinWidth = 120 });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(440), MinWidth = 300 });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 280 });
        _nav.SetResourceReference(Control.BorderBrushProperty, "ThemeSub");   // linea che chiude la prima colonna
        Ui.RememberWidth(body.ColumnDefinitions[0], _app, "editor.nav"); Ui.RememberWidth(body.ColumnDefinitions[2], _app, "editor.page");
        Grid.SetColumn(_nav, 0); body.Children.Add(_nav);
        var sp1 = Ui.Splitter(); Grid.SetColumn(sp1, 1); body.Children.Add(sp1);
        Grid.SetColumn(_pageHost, 2); body.Children.Add(_pageHost);
        var sp2 = Ui.Splitter(); Grid.SetColumn(sp2, 3); body.Children.Add(sp2);
        var right = new StackPanel();
        var previewTitle = Ui.Header("Anteprima"); previewTitle.Margin = new Thickness(0, 0, 0, 4);   // titoletto della colonna di destra
        right.Children.Add(previewTitle);
        right.Children.Add(_compose);   // a destra sempre l'anteprima di composizione; i tagli del corpo stanno nella colonna centrale (scheda «Corpo»)
        var rightScroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(rightScroll, 4); body.Children.Add(rightScroll);
        root.Children.Add(body);
        var shell = new Grid();   // sotto il contenuto, sopra le schede di notifica
        shell.Children.Add(root);
        Panel.SetZIndex(_toasts, 100); shell.Children.Add(_toasts);
        Content = shell;

        var ids = SkinService.Visible;
        Ui.FillSkinCombo(_skins, ids);
        _skins.SelectedIndex = Math.Max(0, Array.IndexOf(ids, SkinService.Effective(skinId)));
        _skins.SelectionChanged += (_, _) =>
        {
            if (_loading || _skins.SelectedIndex < 0) return;
            var next = SkinService.Visible[_skins.SelectedIndex];
            if (next == _id) return;
            if (!ConfirmDiscard())
            {   // annullato: la combo torna sulla skin in modifica
                _loading = true;
                try { _skins.SelectedIndex = Math.Max(0, Array.IndexOf(SkinService.Visible, _id)); } finally { _loading = false; }
                return;
            }
            Load(next);
        };
        Load(ids[_skins.SelectedIndex]);
    }

    // ------------------------------------------------------------ anteprima dei tagli

    SkinMode CurrentMode => _prefix switch { "left." => SkinMode.Left, "down." => SkinMode.Down, "up." => SkinMode.Up, _ => SkinMode.Right };

    CutPreview.Cuts ReadCuts()
    {
        try
        {
            var sk = SkinService.Get(_id, CurrentMode);
            var b = sk.Def.Body;
            return new CutPreview.Cuts(sk.BodyImage, b.CapLeft, b.TileFrom, b.TileTo, b.CapRight);
        }
        catch { return new CutPreview.Cuts(null, 0, 0, 0, 0); }
    }

    /// <summary>Le linee sono state spostate: i quattro numeri finiscono nel json del verso corrente e i campi si aggiornano.</summary>
    void SetCuts(int capLeft, int tileFrom, int tileTo, int capRight)
    {
        Set(_prefix + "body.capLeft", JsonValue.Create(capLeft)); Set(_prefix + "body.tileFrom", JsonValue.Create(tileFrom));
        Set(_prefix + "body.tileTo", JsonValue.Create(tileTo)); Set(_prefix + "body.capRight", JsonValue.Create(capRight));
        int sel = _tabs.SelectedIndex;
        Apply();
        _loading = true; BuildTabs(); _tabs.SelectedIndex = sel; _loading = false; // i campi numerici mostrano i nuovi valori
        _preview?.FocusAgain();   // la pagina è stata ricostruita: la tastiera (frecce) resta sull'anteprima
    }

    MarginPreview.Margins ReadMargins()
    {
        try
        {
            var sk = SkinService.Get(_id, CurrentMode);
            var c = sk.Def.Body.Content;
            return new MarginPreview.Margins(sk.BodyImage, (int)c.Left, (int)c.Right, (int)c.Top, (int)c.Bottom);
        }
        catch { return new MarginPreview.Margins(null, 0, 0, 0, 0); }
    }

    /// <summary>Le linee dei margini sono state spostate: i quattro numeri finiscono nel json del verso corrente e i campi si aggiornano.</summary>
    void SetMargins(int left, int right, int top, int bottom)
    {
        Set(_prefix + "body.content.left", JsonValue.Create(left)); Set(_prefix + "body.content.right", JsonValue.Create(right));
        Set(_prefix + "body.content.top", JsonValue.Create(top)); Set(_prefix + "body.content.bottom", JsonValue.Create(bottom));
        int sel = _tabs.SelectedIndex;
        Apply();
        _loading = true; BuildTabs(); _tabs.SelectedIndex = sel; _loading = false;
        _marginPrev?.FocusAgain();
    }

    Skin? CurrentSkinOrNull() { try { return SkinService.Get(_id, CurrentMode); } catch { return null; } }

    MarginPreview.Margins ReadSearchPad()
    {
        try
        {
            var sk = SkinService.Get(_id, CurrentMode);
            return new MarginPreview.Margins(sk.SearchFieldImage as System.Windows.Media.Imaging.BitmapSource, (int)sk.Def.Search.PaddingLeft, (int)sk.Def.Search.PaddingRight, 0, 0);
        }
        catch { return new MarginPreview.Margins(null, 0, 0, 0, 0); }
    }

    /// <summary>La X di cancellazione nella sua posizione reale rispetto al campo (px dell'immagine del campo): lo scarto tra le due posizioni è in px del corpo.</summary>
    MarginPreview.Overlay ReadClearOverlay()
    {
        try
        {
            var sk = SkinService.Get(_id, CurrentMode);
            if (sk.SearchClearImage is not System.Windows.Media.Imaging.BitmapSource img || sk.Scale <= 0) return default;
            var f = sk.Def.Search.Field; var x = sk.Def.Search.Clear;
            return new MarginPreview.Overlay(img, (x.X - f.X) * sk.BodyK / sk.Scale, (x.Y - f.Y) * sk.BodyK / sk.Scale, sk.SearchClearSize.Width / sk.Scale, sk.SearchClearSize.Height / sk.Scale);
        }
        catch { return default; }
    }

    void SetSearchPad(int left, int right, int top, int bottom)
    {
        Set(_prefix + "search.paddingLeft", JsonValue.Create(left)); Set(_prefix + "search.paddingRight", JsonValue.Create(right));
        int sel = _tabs.SelectedIndex;
        Apply();
        _loading = true; BuildTabs(); _tabs.SelectedIndex = sel; _loading = false;
        _searchPrev?.FocusAgain();
    }

    void UpdatePreviewVisibility()
    {
        string? h = _tabs.SelectedHeader;
        bool corpo = h == "Corpo", none = h == null;
        if (_preview != null && corpo) _preview.Reload();
        if (_marginPrev != null && h == "Margini") _marginPrev.Reload();
        if (_searchPrev != null && h == "Ricerca") _searchPrev.Reload();
        if (_dotsPrev != null && h == "Pulsanti") _dotsPrev.Reload();
        if (_filesPrev != null && h == "File") _filesPrev.Reload();
        if (h == "Testo") { _textPrev?.Reload(); _searchTextPrev?.Reload(); }
        if (h == "Linee") { _lineH?.Reload(); _lineV?.Reload(); }
        if (_compose != null) { if (!none) _compose.Reload(); else _compose.Visibility = Visibility.Collapsed; }
    }

    static string BaseName(string header) => header.Replace(" ⚠", "");

    /// <summary>Elenco a sinistra: le sezioni raggruppate (Aspetto, Posizioni, Disposizione, Contenuto); il ⚠ segnala una sezione da sistemare.</summary>
    void RebuildNav()
    {
        _navBusy = true;
        _nav.Items.Clear();
        var used = new HashSet<int>();
        void AddHeader(string t) => _nav.Items.Add(new ListBoxItem { Content = t, IsEnabled = false, Focusable = false, FontSize = 10, FontWeight = FontWeights.SemiBold, Opacity = 0.6, Margin = new Thickness(0, 8, 0, 0) });
        void AddPage(int i) { used.Add(i); _nav.Items.Add(new ListBoxItem { Content = _tabs.Items[i].Header, Tag = i, Padding = new Thickness(10, 4, 6, 4) }); }
        // in cima il verso scelto, in colore: da qui fino alla riga i valori dipendono dal verso
        // freccia disegnata (non carattere di testo): così sta esattamente al centro del quadratino
        var verse = ArrowPath(_dir.SelectedIndex, 16, "ThemeSub");   // stesso grigio della riga sotto
        // quadratino con bordo leggero attorno alla freccia del verso (largo quanto il contenuto)
        var verseBox = new Border { Child = verse, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 30, ToolTip = _dir.SelectedItem as string, BorderThickness = new Thickness(1), Padding = new Thickness(6), CornerRadius = new CornerRadius(0), Opacity = 0.9 };
        verseBox.SetResourceReference(Border.BorderBrushProperty, "ThemeSub");
        _nav.Items.Add(new ListBoxItem { Content = verseBox, HorizontalContentAlignment = HorizontalAlignment.Left, IsEnabled = false, Focusable = false, Margin = new Thickness(0, 4, 0, 0), Padding = new Thickness(2, 2, 4, 2) });
        foreach (var (group, pages) in NavGroups)
        {
            var idx = pages.Select(pg => _tabs.Items.FindIndex(t => BaseName(t.Header) == pg)).Where(i => i >= 0).ToList();
            if (idx.Count == 0) continue;
            if (group == "CONTENUTO")
            {   // riga che chiude la parte «dipendente dal verso»
                var line = new Border { Height = 1, Margin = new Thickness(4, 10, 4, 2) };
                line.SetResourceReference(Border.BackgroundProperty, "ThemeSub");
                _nav.Items.Add(new ListBoxItem { Content = line, IsEnabled = false, Focusable = false, Padding = new Thickness(0) });
            }
            AddHeader(group);
            foreach (var i in idx) AddPage(i);
        }
        for (int i = 0; i < _tabs.Items.Count; i++) if (!used.Contains(i)) AddPage(i);
        _navBusy = false;
        SyncNav();
    }

    void SyncNav()
    {
        _navBusy = true;
        _nav.SelectedItem = _nav.Items.OfType<ListBoxItem>().FirstOrDefault(x => x.Tag is int i && i == _tabs.SelectedIndex);
        _navBusy = false;
    }

    // ------------------------------------------------------------ composizione testa + corpo

    /// <summary>Il corpo come appare a schermo per il verso: specchiato a sinistra, ruotato in verticale (la testa resta com'è).</summary>
    static BitmapSource Oriented(BitmapSource b, SkinMode m)
    {
        Transform? t = m switch { SkinMode.Left => new ScaleTransform(-1, 1), SkinMode.Down => new RotateTransform(90), SkinMode.Up => new RotateTransform(270), _ => null };
        if (t == null) return b;
        var r = new TransformedBitmap(b, t); r.Freeze(); return r;
    }

    ComposePreview.Pose ReadPose()
    {
        var m = CurrentMode;
        try
        {
            var sk = SkinService.Get(_id, m);
            var b = sk.Def.Body;
            var body = Oriented(sk.BodyImage, m);
            var d = sk.Def;
            static BitmapSource? Rot(ImageSource? i, SkinMode mm, bool upright = false)
            {   // le immagini dei pulsanti sono nel riquadro logico: a schermo si ruotano solo in verticale (non si specchiano a sinistra); campo e X della ricerca restano dritti
                if (i is not BitmapSource bs) return null;
                if (upright) return bs;
                Transform? t = mm == SkinMode.Down ? new RotateTransform(90) : mm == SkinMode.Up ? new RotateTransform(270) : null;
                if (t == null) return bs;
                var r = new TransformedBitmap(bs, t); r.Freeze(); return r;
            }
            var buttons = new List<ComposePreview.ButtonPose>
            {
                new("scroll.left", "Freccia verso la testa", Rot(sk.ScrollLeftImage, m), d.Scroll.Left.X, d.Scroll.Left.Y, Brushes.LimeGreen),
                new("scroll.right", "Freccia verso la coda", Rot(sk.ScrollRightImage, m), d.Scroll.Right.X, d.Scroll.Right.Y, Brushes.LimeGreen),
                new("add", "Pulsante +", Rot(sk.AddImage, m), d.Add.X, d.Add.Y, Brushes.Magenta),
                new("pages", "Paginazione (primo pallino)", Rot(sk.PageOnImage, m), d.Pages.X, d.Pages.Y, Brushes.DeepSkyBlue),
                new("search.field", "Campo di ricerca", Rot(sk.SearchFieldImage, m, true), d.Search.Field.X, d.Search.Field.Y, Brushes.Gold),
                new("search.clear", "X della ricerca", Rot(sk.SearchClearImage, m, true), d.Search.Clear.X, d.Search.Clear.Y, Brushes.Tomato),
            };
            double rp = sk.RefPxFiles; bool own = d.OwnArrowPositions;
            return m switch
            {
                SkinMode.Left => new ComposePreview.Pose(sk.Head, body, m, b.OffsetXLeft ?? b.OffsetX, b.OffsetYLeft ?? b.OffsetY, rp, own, buttons, d.Head.Scale, d.Body.Scale),
                SkinMode.Down or SkinMode.Up => new ComposePreview.Pose(sk.Head, body, m, d.Along ?? b.OffsetX, d.Across, rp, own, buttons, d.Head.Scale, d.Body.Scale),
                _ => new ComposePreview.Pose(sk.Head, body, m, b.OffsetX, b.OffsetY, rp, own, buttons, d.Head.Scale, d.Body.Scale),
            };
        }
        catch { return new ComposePreview.Pose(null, null, m, 0, null); }
    }

    /// <summary>Pulsanti trascinati: X e Y finiscono nel json del verso corrente (a destra al primo livello, altrimenti nel blocco left/down/up).</summary>
    void SetButtons(IReadOnlyList<(string Key, double X, double Y)> list)
    {
        foreach (var (key, x, y) in list)
        {
            Set(_prefix + key + ".x", JsonValue.Create(Math.Round(x)));
            Set(_prefix + key + ".y", JsonValue.Create(Math.Round(y)));
        }
        int sel = _tabs.SelectedIndex;
        Apply();
        _loading = true; BuildTabs(); _tabs.SelectedIndex = sel; _loading = false;
    }

    /// <summary>Il corpo è stato trascinato: i valori finiscono nel json del verso corrente e i campi numerici si aggiornano.</summary>
    void SetPose(double a, double? b)
    {
        a = Math.Round(a); double? bb = b.HasValue ? Math.Round(b.Value) : null;
        switch (CurrentMode)
        {
            case SkinMode.Left:
                Set("left.body.offsetXLeft", JsonValue.Create(a)); Set("left.body.offsetYLeft", JsonValue.Create(bb ?? 0)); break;
            case SkinMode.Down or SkinMode.Up:
                Set(_prefix + "along", JsonValue.Create(a)); Set(_prefix + "across", bb.HasValue ? JsonValue.Create(bb.Value) : null); break;
            default:
                Set("body.offsetX", JsonValue.Create(a)); Set("body.offsetY", JsonValue.Create(bb ?? 0)); break;
        }
        int sel = _tabs.SelectedIndex;
        Apply();
        _loading = true; BuildTabs(); _tabs.SelectedIndex = sel; _loading = false;
    }

    void UpdateScaleInfo()
    {
        if (_scaleInfo == null) return;
        try
        {
            var sk = SkinService.Get(_id, CurrentMode);
            _scaleInfo.Text = $"Testa {sk.HeadW:0}×{sk.HeadH:0} · barra spessa {sk.BodyH:0}  (unità = pixel a schermo al 100% di zoom di Windows)\nCorpo intero {sk.BodyImage.PixelWidth * sk.BodyK:0}×{sk.BodyH:0}";
            if (_realHead != null && _realBody != null && _realCanvas != null)
            {   // stesse formule della barra: testa e corpo come appaiono insieme sul desktop (a grandezza naturale)
                var m = CurrentMode; var ob = Oriented(sk.BodyImage, m);
                double bw = ob.PixelWidth * sk.BodyK, bh = ob.PixelHeight * sk.BodyK, hw = sk.HeadW, hh = sk.HeadH, bx, by;
                switch (m)
                {
                    case SkinMode.Left: bx = hw - sk.OffsetXLeft - bw; by = sk.OffsetYLeft; break;
                    case SkinMode.Down: bx = sk.Across ?? (hw - bw) / 2; by = sk.Along; break;
                    case SkinMode.Up: bx = sk.Across ?? (hw - bw) / 2; by = hh - sk.Along - bh; break;
                    default: bx = sk.OffsetX; by = sk.OffsetY; break;
                }
                double x0 = Math.Min(0, bx), y0 = Math.Min(0, by), x1 = Math.Max(hw, bx + bw), y1 = Math.Max(hh, by + bh);
                _realHead.Source = sk.Head; _realHead.Width = hw; _realHead.Height = hh;
                _realBody.Source = ob; _realBody.Width = bw; _realBody.Height = bh;
                Canvas.SetLeft(_realBody, bx - x0); Canvas.SetTop(_realBody, by - y0);
                Canvas.SetLeft(_realHead, -x0); Canvas.SetTop(_realHead, -y0);
                _realCanvas.Width = x1 - x0; _realCanvas.Height = y1 - y0;
            }
        }
        catch { _scaleInfo.Text = "(immagini non leggibili)"; }
    }

    // ------------------------------------------------------------ copia tra versi

    static readonly string[] VersePrefixes = { "", "left.", "down.", "up." };
    /// <summary>Chiavi della radice che non appartengono a nessun verso (il verso base sta alla radice, gli altri nei blocchi).</summary>
    internal static readonly HashSet<string> NotVerse = new(StringComparer.OrdinalIgnoreCase) { "name", "categories", "realistic", "complete", "test", "scale", "left", "down", "up", "vertical" };

    string VerseName(int i) => _dir.Items[i].Replace(" (base)", "");

    /// <summary>Tutto ciò che appartiene al verso, copiato: per il base le chiavi alla radice, per gli altri il blocco.</summary>
    JsonObject ReadVerse(int i)
    {
        var res = new JsonObject();
        if (i == 0) { foreach (var kv in _work) if (!NotVerse.Contains(kv.Key)) res[kv.Key] = kv.Value?.DeepClone(); }
        else if (_work[VersePrefixes[i].TrimEnd('.')] is JsonObject b) { foreach (var kv in b) res[kv.Key] = kv.Value?.DeepClone(); }
        return res;
    }

    /// <summary>Sostituisce tutto il verso con i valori dati (quelli che aveva prima spariscono).</summary>
    void WriteVerse(int i, JsonObject src)
    {
        if (i == 0)
        {
            foreach (var k in _work.Select(kv => kv.Key).Where(k => !NotVerse.Contains(k)).ToList()) _work.Remove(k);
            foreach (var kv in src) _work[kv.Key] = kv.Value?.DeepClone();
            return;
        }
        string key = VersePrefixes[i].TrimEnd('.');
        if (src.Count == 0) { _work.Remove(key); return; }
        var copy = new JsonObject(); foreach (var kv in src) copy[kv.Key] = kv.Value?.DeepClone();
        _work[key] = copy;
    }

    ContextMenu BuildCopyMenu()
    {
        int cur = _dir.SelectedIndex;
        var menu = new ContextMenu();
        var to = new MenuItem { Header = "Copia questo verso in…" };
        var from = new MenuItem { Header = "Prendi da…" };
        var others = Enumerable.Range(0, 4).Where(i => i != cur).ToList();
        var all = new MenuItem { Header = "Tutti gli altri versi" }; all.Click += (_, _) => CopyVerse(cur, others);
        to.Items.Add(all); to.Items.Add(new Separator());
        foreach (var i in others)
        {
            int t = i;
            var mi = new MenuItem { Header = VerseName(t) }; mi.Click += (_, _) => CopyVerse(cur, new List<int> { t }); to.Items.Add(mi);
            var fi = new MenuItem { Header = VerseName(t) }; fi.Click += (_, _) => CopyVerse(t, new List<int> { cur }); from.Items.Add(fi);
        }
        menu.Items.Add(to); menu.Items.Add(from);
        return menu;
    }

    /// <summary>
    /// Il corpo ha due nomi per lo scostamento: <c>offsetX/offsetY</c> (dal bordo sinistro della testa; base, basso, alto) e <c>offsetXLeft/offsetYLeft</c> (dal bordo destro; verso sinistra).
    /// A numero uguale il disegno è speculare, ma la chiave cambia: copiando tra versi la si converte, altrimenti il verso di arrivo resterebbe senza scostamento.
    /// </summary>
    internal static JsonObject ConvertOffsets(JsonObject data, int src, int dst)
    {
        var res = new JsonObject(); foreach (var kv in data) res[kv.Key] = kv.Value?.DeepClone();
        if (src == dst || res.FirstOrDefault(kv => kv.Key.Equals("body", StringComparison.OrdinalIgnoreCase)).Value is not JsonObject body) return res;
        string? Find(string n) => body.Select(kv => kv.Key).FirstOrDefault(k => k.Equals(n, StringComparison.OrdinalIgnoreCase));
        foreach (var (plain, left) in new[] { ("offsetX", "offsetXLeft"), ("offsetY", "offsetYLeft") })
        {
            string? kp = Find(plain), kl = Find(left);
            if (dst == 1)
            {   // verso sinistra: il valore sta in offsetXLeft; se la sorgente non lo ha si usa offsetX
                JsonNode? v = (kp != null && src != 1 ? body[kp] : kl != null ? body[kl] : kp != null ? body[kp] : null)?.DeepClone();
                if (kp != null) body.Remove(kp); if (kl != null) body.Remove(kl);
                if (v != null) body[left] = v;
            }
            else
            {   // gli altri versi: il valore sta in offsetX; offsetXLeft di un verso sinistro prende il suo posto
                JsonNode? v = (src == 1 && kl != null ? body[kl] : kp != null ? body[kp] : null)?.DeepClone();
                if (kp != null) body.Remove(kp); if (kl != null) body.Remove(kl);
                if (v != null) body[plain] = v;
            }
        }
        return res;
    }

    /// <summary>Copia tutto il verso «src» sui versi «dst», dopo conferma. Le immagini scelte (file e «disegnata per») viaggiano con gli altri valori.</summary>
    void CopyVerse(int src, List<int> dst)
    {
        if (dst.Count == 0) return;
        var names = string.Join(", ", dst.Select(VerseName));
        var filled = dst.Where(i => ReadVerse(i).Count > 0).Select(VerseName).ToList();
        string msg = $"Copiare tutto il verso «{VerseName(src)}» in: {names}?\n\n"
                   + (filled.Count > 0 ? "I valori che hanno ora questi versi verranno sostituiti: " + string.Join(", ", filled) + "." : "Questi versi non hanno ancora valori propri.")
                   + "\n\nNon è ancora salvato su disco: «Annulla modifiche» riporta tutto com'era.";
        if (!ConfirmDialog.Ask(msg, this)) return;
        var data = ReadVerse(src);
        foreach (var i in dst) WriteVerse(i, ConvertOffsets(data, src, i));
        int sel = _tabs.SelectedIndex;
        Apply();
        _loading = true; BuildTabs(); _tabs.SelectedIndex = sel; _loading = false;
        Ok($"Copiato «{VerseName(src)}» in: {names}. Non ancora salvato su disco.");
    }

    // ------------------------------------------------------------ dati

    void Load(string id)
    {
        _filesPrev?.ResetCount();
        _loading = true;
        _id = id;
        SkinService.DiskFirst.Add(id);
        _work = SkinService.LoadForEdit(id, out _path);
        _images = SkinService.ImagesOf(id);
        SyncName();
        _skins.SelectedIndex = Math.Max(0, Array.IndexOf(SkinService.Visible, id));
        SkinService.Overrides.Remove(id);
        _app.SkinEdited(id);
        int keep = _tabs.SelectedIndex;
        BuildTabs();
        if (keep > 0) _tabs.SelectedIndex = Math.Min(keep, _tabs.Items.Count - 1);
        _loading = false;
        _baseline = Pretty(_work);
        Say(_path != null ? "Letto da: " + _path : "skin.json su disco non trovato: si parte dalla copia incorporata; «Salva» chiederà dove scrivere.");
    }

    /// <summary>Il campo Nome mostra il nome del json in modifica.</summary>
    void SyncName() { _nameOk = Get("name")?.ToString() ?? ""; _name.Text = _nameOk; SyncCats(); }

    /// <summary>I tag delle categorie mostrano quelle del json in modifica (le categorie esistenti nelle altre skin sono i suggerimenti).</summary>
    void SyncCats()
    {
        var l = new List<string>();
        if (_work.FirstOrDefault(kv => kv.Key.Equals("categories", StringComparison.OrdinalIgnoreCase)).Value is JsonArray a)
            foreach (var n in a) if (n is JsonValue v && v.TryGetValue<string>(out var s)) l.Add(s);
        _cats.Set(l, SkinService.AllCategories(), false);
        _real.IsChecked = _work.FirstOrDefault(kv => kv.Key.Equals("realistic", StringComparison.OrdinalIgnoreCase)).Value is JsonValue rv && rv.TryGetValue<bool>(out var rb) && rb;
        _complete.IsChecked = _work.FirstOrDefault(kv => kv.Key.Equals("complete", StringComparison.OrdinalIgnoreCase)).Value is JsonValue cv && cv.TryGetValue<bool>(out var cb) && cb;
    }

    /// <summary>Applica il nome scritto nel campo: se vuoto, troppo lungo o già usato da un'altra skin (incorporate comprese) NON si applica, compare l'errore e il campo torna all'ultimo nome valido.</summary>
    void CommitName()
    {
        if (_loading) return;
        var n = new string(_name.Text.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (n == _nameOk) { _name.Text = _nameOk; return; }
        var err = SkinService.CheckName(n, _id);
        if (err != null) { Say("Nome non applicato: " + err, true, "name"); _name.Text = _nameOk; return; }
        Dismiss("name");
        _nameOk = n; _name.Text = n;
        SkinService.SetName(_work, n);
        Apply();
        bool was = _loading; _loading = true;   // l'elenco delle skin mostra il nome nuovo
        try { var ids = SkinService.Visible; Ui.FillSkinCombo(_skins, ids); _skins.SelectedIndex = Math.Max(0, Array.IndexOf(ids, _id)); }
        finally { _loading = was; }
        Ok("Nome cambiato in «" + n + "». Non ancora salvato su disco: usa «Salva su skin.json».");
    }

    static string Pretty(JsonObject o) =>
        o.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>Riga di stato in basso; con <paramref name="error"/> compare anche una scheda rossa (resta finché non la chiudi). <paramref name="key"/>: una scheda con la stessa chiave viene sostituita (e si può togliere con <see cref="Dismiss"/>).</summary>
    void Say(string t, bool error = false, string? key = null)
    {
        _status.Text = t;
        _status.SetResourceReference(TextBlock.ForegroundProperty, error ? "ThemeText" : "ThemeSub");
        if (error) { _status.Foreground = Brushes.Firebrick; Notify(t, Toast.Error, key); }
    }
    /// <summary>Conferma (scheda verde, sparisce da sola).</summary>
    void Ok(string t) { Say(t); Notify(t, Toast.Ok); }
    /// <summary>Avviso (scheda gialla, sparisce da sola).</summary>
    void Warn(string t) { Say(t); Notify(t, Toast.Warn); }

    void Notify(string text, Toast kind, string? key = null)
    {
        key ??= text;
        if (_toastKeys.TryGetValue(key, out var old)) RemoveToast(old, key);   // stesso messaggio: si rinnova invece di raddoppiare
        var color = kind switch { Toast.Ok => Color.FromRgb(0x2E, 0x8B, 0x57), Toast.Warn => Color.FromRgb(0xE0, 0xA8, 0x00), _ => Color.FromRgb(0xC6, 0x28, 0x28) };
        var msg = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        msg.SetResourceReference(TextBlock.ForegroundProperty, "ThemeText");
        var close = new Button { Content = "✕", Width = 22, Height = 22, Padding = new Thickness(0), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top,
                                 Background = Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand, Focusable = false, ToolTip = "Chiudi" };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(close, 1); grid.Children.Add(msg); grid.Children.Add(close);
        var card = new Border
        {
            BorderBrush = new SolidColorBrush(color), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6, 4, 6), Margin = new Thickness(0, 0, 0, 6), Child = grid,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 8, ShadowDepth = 2, Opacity = 0.35 },
        };
        card.SetResourceReference(Border.BackgroundProperty, "ThemeWindowBg");
        close.Click += (_, _) => RemoveToast(card, key);
        _toasts.Children.Add(card); _toastKeys[key] = card;
        if (kind != Toast.Error)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            timer.Tick += (_, _) => RemoveToast(card, key);
            card.Tag = timer; timer.Start();
        }
    }

    void RemoveToast(Border card, string key)
    {
        (card.Tag as DispatcherTimer)?.Stop();
        _toasts.Children.Remove(card);
        if (_toastKeys.TryGetValue(key, out var c) && c == card) _toastKeys.Remove(key);
    }

    /// <summary>Toglie la scheda con questa chiave (es. un errore che non c'è più).</summary>
    void Dismiss(string key) { if (_toastKeys.TryGetValue(key, out var c)) RemoveToast(c, key); }

    JsonNode? Get(string path)
    {
        JsonNode? n = _work;
        foreach (var p in path.Split('.')) { n = (n as JsonObject)?[p]; if (n == null) return null; }
        return n;
    }

    void Set(string path, JsonNode? v)
    {
        var parts = path.Split('.');
        JsonObject o = _work;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (o[parts[i]] is not JsonObject c) { if (v == null) return; c = new JsonObject(); o[parts[i]] = c; }
            o = c;
        }
        if (v == null) o.Remove(parts[^1]); else o[parts[^1]] = v;
    }

    /// <summary>Applica il json corrente come skin attiva su tutti i launcher; se non è valido torna indietro.</summary>
    void Apply()
    {
        var before = SkinService.Overrides.TryGetValue(_id, out var old) ? (JsonObject)old.DeepClone() : null;
        try
        {
            SkinService.Overrides[_id] = (JsonObject)_work.DeepClone();
            _app.SkinEdited(_id);
            Say("Applicato (non ancora salvato su disco).");
            Dismiss("apply");
            UpdatePreviewVisibility();
            UpdateScaleInfo();
            UpdateCheck();
        }
        catch (Exception ex)
        {
            if (before != null) SkinService.Overrides[_id] = before; else SkinService.Overrides.Remove(_id);
            try { _app.SkinEdited(_id); } catch { }
            Say("Valore non valido: " + ex.Message, true, "apply");
        }
    }

    /// <summary>Controllo di completezza della skin: cosa manca o non è valido (le sette immagini di base, il nome, i tagli del corpo, i file dei versi), con la sezione a cui porta ogni voce.</summary>
    List<Problem> Problems()
    {
        var res = new List<Problem>();
        bool Has(string f) => !string.IsNullOrEmpty(f) && _images.Any(i => i.Equals(f, StringComparison.OrdinalIgnoreCase));
        foreach (var (key, name) in Required)
        {
            var f = Get(key + ".file")?.ToString() ?? "";
            if (string.IsNullOrEmpty(f)) res.Add(new(name + ": file non indicato", "Immagini", 0));
            else if (!Has(f)) res.Add(new(name + ": file «" + f + "» non trovato", "Immagini", 0));
        }
        string[] prefixes = { "left.", "down.", "up." };
        for (int pi = 0; pi < prefixes.Length; pi++)
        {
            var pre = prefixes[pi];
            foreach (var (key, name) in Required)
            {
                var f = Get(pre + key + ".file")?.ToString();
                if (!string.IsNullOrEmpty(f) && !Has(f)) res.Add(new(pre.TrimEnd('.') + " · " + name + ": file «" + f + "» non trovato", "Immagini", pi + 1));
            }
        }
        var nameErr = SkinService.CheckName(Get("name")?.ToString(), _id);
        if (nameErr != null) res.Add(new(nameErr, "", -1));
        try
        {
            var sk = SkinService.Get(_id, SkinMode.Right); var b = sk.Def.Body; int w = sk.BodyImage.PixelWidth;
            if (b.CapLeft + b.CapRight >= w) res.Add(new("Corpo: la parte iniziale e la coda (" + (b.CapLeft + b.CapRight) + " px) superano la larghezza dell'immagine (" + w + " px)", "Corpo", 0));
            if (b.TileTo <= b.TileFrom) res.Add(new("Corpo: «Ripeti fino a» deve essere maggiore di «Ripeti da»", "Corpo", 0));
        }
        catch (Exception ex) { res.Add(new("La skin non si carica: " + ex.Message, "", -1)); }
        return res;
    }

    void UpdateCheck()
    {
        _problems = Problems();
        if (_problems.Count == 0)
        {
            _problemsBtn.Content = "✓ Skin completa";
            _problemsBtn.Foreground = Brushes.SeaGreen;
            _problemsBtn.ToolTip = "Tutte le immagini obbligatorie ci sono (testa, corpo, due frecce, +, campo di ricerca e X) e i valori controllati sono a posto.";
        }
        else
        {
            _problemsBtn.Content = "⚠ Problemi (" + _problems.Count + ")";
            _problemsBtn.Foreground = Brushes.OrangeRed;
            _problemsBtn.ToolTip = "Clic per vedere l'elenco: scegliendo una voce si apre la sezione da sistemare.";
        }
    }

    /// <summary>Elenco dei problemi sotto il pulsante: la voce scelta porta alla sezione (e al verso) da sistemare.</summary>
    void ShowProblems()
    {
        UpdateCheck();
        if (_problems.Count == 0) { Ok("Skin completa: non ci sono problemi da sistemare."); return; }
        var menu = new ContextMenu { PlacementTarget = _problemsBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, MaxWidth = 620 };
        foreach (var pr in _problems)
        {
            var p = pr;
            var tb = new TextBlock { Text = (p.Page.Length > 0 ? "[" + p.Page + "] " : "") + p.Text, TextWrapping = TextWrapping.Wrap, MaxWidth = 560 };
            var mi = new MenuItem { Header = tb, ToolTip = p.Page.Length > 0 ? "Apre la sezione «" + p.Page + "»" : "Va corretto nello skin.json" };
            mi.Click += (_, _) => GoTo(p);
            menu.Items.Add(mi);
        }
        menu.IsOpen = true;
    }

    void GoTo(Problem p)
    {
        if (p.Page.Length == 0) { Notify(p.Text, Toast.Warn); return; }
        if (p.Verse >= 0 && _dir.SelectedIndex != p.Verse) _dir.SelectedIndex = p.Verse;   // ricostruisce le sezioni per quel verso
        int i = _tabs.Items.FindIndex(t => BaseName(t.Header) == p.Page);
        if (i >= 0) _tabs.SelectedIndex = i;
    }

    /// <summary>Rilegge da disco skin.json e immagini; le immagini dichiarate ma non più presenti si svuotano.</summary>
    void Reload()
    {
        int sel = _tabs.SelectedIndex;
        _loading = true;
        try
        {
            if (SkinService.IsRuntime(_id) && !SkinService.RefreshRuntime(_id)) { Say("Cartella o zip d'origine non più raggiungibili: niente da rileggere.", true); return; }
            SkinService.DiskFirst.Add(_id);
            _work = SkinService.LoadForEdit(_id, out _path);
            _baseline = Pretty(_work);   // i file svuotati qui sotto contano come modifica non salvata
            _images = SkinService.ImagesOf(_id);
            SkinService.Overrides.Remove(_id);
            var cleared = new List<string>(); var warn = new List<string>();
            foreach (var pre in new[] { "", "left.", "down.", "up." })
                foreach (var bp in new[] { "head", "body", "scroll.left", "scroll.right", "add", "pages.on", "pages.off", "search.field", "search.clear" })
                {
                    var fp = pre + bp + ".file"; var v = Get(fp)?.ToString();
                    if (string.IsNullOrEmpty(v) || _images.Any(i => i.Equals(v, StringComparison.OrdinalIgnoreCase))) continue;
                    if (pre == "" && Required.Any(r => r.key == bp)) { warn.Add(fp + " = " + v); continue; }   // obbligatori: non si svuotano
                    Set(fp, null); Set(pre + bp + ".drawn", null); cleared.Add(fp + " = " + v);
                }
            Prune(_work);
            SyncName();
            if (cleared.Count > 0) Apply(); else { try { _app.SkinEdited(_id); } catch (Exception ex) { Say("Skin non valida: " + ex.Message, true); } }
            BuildTabs();
            _tabs.SelectedIndex = Math.Min(sel, _tabs.Items.Count - 1);
            var msg = "Riletto da disco" + (_path != null ? " (" + _path + ")" : "") + ": " + _images.Length + " immagini.";
            if (cleared.Count > 0) msg += " Svuotati i file non più presenti: " + string.Join(", ", cleared) + ".";
            if (warn.Count > 0) msg += " ATTENZIONE, file obbligatorio mancante: " + string.Join(", ", warn) + ".";
            if (warn.Count > 0) Warn(msg); else Ok(msg);
        }
        finally { _loading = false; }
    }

    /// <summary>Toglie gli oggetti rimasti vuoti (dopo aver svuotato dei campi).</summary>
    static void Prune(JsonObject o)
    {
        foreach (var kv in o.ToArray())
            if (kv.Value is JsonObject c) { Prune(c); if (c.Count == 0) o.Remove(kv.Key); }
    }

    void Save()
    {
        CommitName();
        var nameErr = SkinService.CheckName(Get("name")?.ToString(), _id);
        if (nameErr != null) { Say("Non salvato: " + nameErr, true, "name"); return; }   // un nome non valido non finisce mai su disco
        Apply();   // salvare = applicare: ciò che finisce su disco è anche ciò che si vede su tutti i launcher
        if (SkinService.IsRuntime(_id))
        {   // tema importato: cartella d'origine (se era una cartella) oppure, accanto allo zip, la cartella meowly_skin_<nome>
            try
            {
                var dir = SkinService.SaveRuntime(_id, Pretty(_work));
                _baseline = Pretty(_work);
                Ok("Salvato e applicato. Cartella: " + dir);
            }
            catch (Exception ex) { Say("Salvataggio non riuscito: " + ex.Message, true); }
            return;
        }
        var path = _path;
        if (path == null)
        {
            var d = new Microsoft.Win32.SaveFileDialog { FileName = "skin.json", Filter = "skin.json|skin.json", Title = "Dove salvare lo skin.json di " + _id };
            if (d.ShowDialog(this) != true) return;
            path = d.FileName;
        }
        try
        {
            File.WriteAllText(path, Pretty(_work));
            _path = path; _baseline = Pretty(_work);
            Ok("Salvato e applicato: " + path + "  (la skin incorporata nell'exe si aggiorna alla prossima compilazione)");
        }
        catch (Exception ex) { Say("Salvataggio non riuscito: " + ex.Message, true); }
    }

    // ------------------------------------------------------------ interfaccia

    void BuildTabs()
    {
        _tabs.Clear();
        UpdateCheck();
        TabOf(_problems.Any(pr => pr.Page == "Immagini") ? "Immagini ⚠" : "Immagini", new UIElement[]
        {
            Ui.Dim(new TextBlock { Text = "Scegli tra le immagini presenti nella cartella della skin (vuoto = " + (_prefix == "" ? "predefinito" : "come il verso di base") + "). «Disegnata per» dice a quale verso è fatta l'immagine: se è diverso da questo, viene specchiata o ruotata.", TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 6) }),
            ImageRow("Testa", "head"), ImageRow("Corpo", "body"),
            ImageRow("Freccia verso la testa", "scroll.left"), ImageRow("Freccia verso la coda", "scroll.right"),
            ImageRow("Pulsante +", "add"),
            ImageRow("Paginazione: pallino pieno (pagina corrente)", "pages.on"), ImageRow("Paginazione: pallino vuoto (altre pagine)", "pages.off"),
            ImageRow("Ricerca: campo", "search.field"), ImageRow("Ricerca: X (cancella)", "search.clear"),
        });
        TestaTab();
        CorpoTab();
        MarginiTab();
        FileTab();
        CartelleTab();
        PulsantiTab();
        RicercaTab();
        TestoTab();
        LineeTab();
        ModalitaTab();
        RebuildNav();
    }

    /// <summary>Testo: carattere, dimensioni, grassetto e colori. Le linee di separazione sono nella scheda Linee.</summary>
    void TestoTab()
    {
        UIElement N(string path, string label, double step) => NumRow(_prefix + path, label, step, false, _prefix != "");
        TabOf("Testo", new UIElement?[]
        {
            Intro("Aspetto dei testi: carattere, dimensione e colori dei nomi (launcher di cartelle) e della ricerca."),
            GHint("Carattere e dimensione dei nomi nei launcher di cartelle."),
            FontRow(_prefix + "item.fontFamily", "Carattere"),
            N("folders.fontSize", "Dimensione testo cartelle", 1), BoolRow(_prefix + "folders.bold", "Nome delle cartelle in grassetto"),
            DetachedHost(_textPrev),
            GroupLine(),
            GHint("Testo del campo di ricerca."),
            N("search.fontSize", "Dimensione testo ricerca", 1),
            ColorPick(_prefix + "search.textColor", "Ricerca: colore del testo (vuoto = come gli elementi)"),
            DetachedHost(_searchTextPrev),
            GroupLine(),
            GHint("Colori di tutti i testi e della voce sotto il mouse o selezionata."),
            ColorPick(_prefix + "item.textColor", "Colore del testo"), ColorPick(_prefix + "item.accent", "Colore di evidenziazione"),
        });
    }

    /// <summary>Linee: le righette tra le voci (orizzontali e verticali), un gruppo per direzione, con l'interruttore per primo.</summary>
    void LineeTab()
    {
        UIElement N(string path, string label, double step) => NumRow(_prefix + path, label, step, false, _prefix != "");
        TabOf("Linee", new UIElement?[]
        {
            Intro("Le righette sottili tra le voci dei launcher di cartelle e la linea dei separatori nei launcher di file. In verticale le cartelle non hanno righe."),
            GHint("Righe orizzontali: tra due voci della stessa colonna."),
            BoolRow(_prefix + "separators.horizontal.enabled", "Riga orizzontale attiva"),
            ColorPick(_prefix + "separators.horizontal.color", "Riga orizzontale: colore"),
            N("separators.horizontal.thickness", "Riga orizzontale: spessore", 0.5), N("separators.horizontal.alpha", "Riga orizzontale: opacità 0-1", 0.05),
            N("separators.horizontal.inset", "Riga orizzontale: margine", 1),
            DetachedHost(_lineH),
            GroupLine(),
            GHint("Righe verticali: tra una colonna e la successiva e nei separatori dei file."),
            BoolRow(_prefix + "separators.vertical.enabled", "Riga verticale attiva"),
            ColorPick(_prefix + "separators.vertical.color", "Riga verticale: colore"),
            N("separators.vertical.thickness", "Riga verticale: spessore", 0.5), N("separators.vertical.alpha", "Riga verticale: opacità 0-1", 0.05),
            N("separators.vertical.inset", "Riga verticale: margine", 1),
            DetachedHost(_lineV),
        });
    }

    static T Left<T>(T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }

    /// <summary>Cursore + numero per un moltiplicatore (1 = uguale; 0,05–5). A 1 la chiave sparisce dal json.</summary>
    UIElement MultSlider(string path, string label)
    {
        double cur = Get(path) is JsonValue jv && jv.TryGetValue<double>(out var d0) ? d0 : 1;
        var sl = new Slider { Minimum = 0.1, Maximum = 2, Value = Math.Clamp(cur, 0.1, 2), Width = 220, VerticalAlignment = VerticalAlignment.Center, TickFrequency = 0.1, IsSnapToTickEnabled = false };
        var bx = new TextBox { Width = 60, Margin = new Thickness(8, 0, 0, 0), Text = Fmt(JsonValue.Create(cur)), VerticalContentAlignment = VerticalAlignment.Center };
        bool syncing = false;
        void SetV(double v, bool fromBox)
        {
            if (_loading || syncing) return;
            v = Math.Round(Math.Clamp(v, 0.05, 5), 3);
            syncing = true;
            if (!fromBox) bx.Text = Fmt(JsonValue.Create(v)); else sl.Value = Math.Clamp(v, sl.Minimum, sl.Maximum);
            syncing = false;
            if (Math.Abs(v - 1) < 1e-9 && !(_prefix != "" && path.StartsWith(_prefix))) { Set(path, null); Prune(_work); } else Set(path, JsonValue.Create(v));
            Apply();
        }
        sl.ValueChanged += (_, e) => SetV(e.NewValue, false);
        void Commit()
        {
            if (double.TryParse(bx.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)) SetV(v, true);
            else { bx.Text = Fmt(JsonValue.Create(sl.Value)); Warn("Il moltiplicatore dev'essere un numero da 0.05 a 5."); }   // mai vuoto
        }
        bx.LostFocus += (_, _) => Commit();
        bx.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(sl); sp.Children.Add(bx);
        return Ui.Row(label, sp, 190);
    }

    void TestaTab()
    {
        var rows = new List<UIElement>();
        rows.Add(Ui.Dim(new TextBlock
        {
            Text = "Trascina il corpo (arancio) sotto la testa (azzurro) nell'anteprima qui sotto: i valori si aggiornano da soli. «Scala» decide quanto grande appare tutto sullo schermo.",
            TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 6),
        }));
        // scala: cursore + numero
        double scale = Get("scale") is JsonValue sv && sv.TryGetValue<double>(out var d0) ? d0 : 0.24;
        var slider = new Slider { Minimum = 0.05, Maximum = 0.6, Value = Math.Clamp(scale, 0.05, 0.6), Width = 220, VerticalAlignment = VerticalAlignment.Center };
        var box = new TextBox { Width = 60, Margin = new Thickness(8, 0, 0, 0), Text = Fmt(JsonValue.Create(scale)), VerticalContentAlignment = VerticalAlignment.Center };
        bool syncing = false;
        void SetScale(double v, bool fromBox)
        {
            if (_loading || syncing) return;
            v = Math.Round(Math.Clamp(v, 0.02, 2), 3);
            syncing = true;
            if (!fromBox) box.Text = Fmt(JsonValue.Create(v));
            else slider.Value = Math.Clamp(v, slider.Minimum, slider.Maximum);
            syncing = false;
            Set("scale", JsonValue.Create(v)); Apply();
        }
        slider.ValueChanged += (_, e) => SetScale(e.NewValue, false);
        void Commit()
        {
            if (double.TryParse(box.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)) SetScale(v, true);
            else { box.Text = Fmt(JsonValue.Create(slider.Value)); Warn("La scala dev'essere un numero da 0.02 a 2."); }   // mai vuota
        }
        box.LostFocus += (_, _) => Commit();
        box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        var sr = new StackPanel { Orientation = Orientation.Horizontal };
        sr.Children.Add(slider); sr.Children.Add(box);
        rows.Add(Ui.Row("Scala (unità per pixel immagine)", sr, 190));
        rows.Add(MultSlider("head.scale", "Scala della testa (×)"));
        rows.Add(MultSlider("body.scale", "Scala del corpo (×)"));
        rows.Add(Ui.Dim(new TextBlock { Text = "Moltiplicatori sulla scala generale (1 = uguale). La testa scala da sola; il corpo scala con tutto ciò che si misura su di esso: tagli, margini, distanze dalla testa, spazio per le icone (le icone si adattano da sole) e posizioni dei pulsanti, le cui dimensioni restano 1:1. Le distanze del corpo sono in pixel del corpo: ridimensionando la testa il corpo non si sposta. L'anteprima si aggiorna subito.", TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 6) }));

        // misura reale: testa a grandezza naturale e righello
        _scaleInfo = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 2) };
        Ui.Dim(_scaleInfo);
        _realHead = new Image { Stretch = Stretch.Fill };
        _realBody = new Image { Stretch = Stretch.Fill };
        _realCanvas = new Canvas { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 6) };
        _realCanvas.Children.Add(_realBody); _realCanvas.Children.Add(_realHead);   // testa sopra il corpo, come sul desktop
        var realBodyScroll = new ScrollViewer { Content = _realCanvas, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var ruler = new Canvas { Width = 300, Height = 20, HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 0; i <= 30; i++)
        {
            double x = i * 10;
            var tick = new Line { X1 = x, X2 = x, Y1 = 0, Y2 = i % 5 == 0 ? 10 : 5, StrokeThickness = 1 };
            tick.SetResourceReference(Shape.StrokeProperty, "ThemeSub"); ruler.Children.Add(tick);
            if (i % 10 == 0)
            {
                var t = new TextBlock { Text = (i * 10).ToString(), FontSize = 9 }; t.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub");
                Canvas.SetLeft(t, x + 2); Canvas.SetTop(t, 8); ruler.Children.Add(t);
            }
        }
        rows.Add(_scaleInfo); rows.Add(realBodyScroll); rows.Add(ruler);
        rows.Add(Ui.Dim(new TextBlock { Text = "Righello: 300 pixel veri dello schermo (zoom Windows 100%), per misurare testa e corpo qui sopra.", TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 2, 0, 6) }));
        UpdateScaleInfo();

        rows.Add(Ui.Header("Avanzate: valori numerici"));
        rows.Add(GHintP("Posizione del corpo rispetto alla testa: si trascina anche il corpo (arancio) nell'anteprima di composizione a destra."));
        switch (CurrentMode)
        {
            case SkinMode.Left:
                rows.Add(NumRow(_prefix + "body.offsetXLeft", "Corpo ↔ bordo destro testa: X (vuoto = come base)", 5, false, true));
                rows.Add(NumRow(_prefix + "body.offsetYLeft", "Corpo: Y (vuoto = come base)", 5, false, true));
                break;
            case SkinMode.Down or SkinMode.Up:
                rows.Add(NumRow(_prefix + "along", _prefix == "down." ? "Corpo dal bordo ALTO della testa (vuoto = offsetX)" : "Corpo dal bordo BASSO della testa (vuoto = offsetX)", 5, false, true));
                rows.Add(NumRow(_prefix + "across", "Bordo sinistro corpo ↔ testa (vuoto = centrato)", 5, false, true));
                break;
            default:
                rows.Add(NumRow("body.offsetX", "Corpo ↔ testa: X (px testa)", 5, false, false));
                rows.Add(NumRow("body.offsetY", "Corpo ↔ testa: Y (px testa)", 5, false, false));
                break;
        }
        TabOf("Testa", rows);
    }

    // ------------------------------------------------------------ righe

    UIElement ImageRow(string label, string basePath)
    {
        string fp = _prefix + basePath + ".file", dp = _prefix + basePath + ".drawn";
        bool mandatory = _prefix == "" && Required.Any(r => r.key == basePath);   // nella parte base le sette immagini sono obbligatorie
        var items = new List<string>();
        if (!mandatory) items.Add(Empty);
        items.AddRange(_images);
        var cur = Get(fp)?.ToString();
        string? sel = null;
        if (!string.IsNullOrEmpty(cur))
        {
            sel = _images.FirstOrDefault(i => i.Equals(cur, StringComparison.OrdinalIgnoreCase));
            if (sel == null) { sel = cur + Missing; items.Add(sel); }
        }
        else if (!mandatory) sel = Empty;
        var file = new ComboBox { Width = 190, ItemsSource = items, SelectedItem = sel };
        bool bad = mandatory && (string.IsNullOrEmpty(cur) || !_images.Any(i => i.Equals(cur, StringComparison.OrdinalIgnoreCase)));
        file.SelectionChanged += (_, _) =>
        {
            if (_loading || file.SelectedItem is not string it) return;
            string? v = it == Empty ? null : it.EndsWith(Missing) ? it[..^Missing.Length] : it;
            Set(fp, v == null ? null : JsonValue.Create(v));
            if (v == null) Prune(_work);
            Apply();
        };
        var dr = new[] { Empty, "right", "left", "down", "up" };
        var drawn = new ComboBox { Width = 80, ItemsSource = dr, SelectedItem = dr.FirstOrDefault(x => x.Equals(Get(dp)?.ToString(), StringComparison.OrdinalIgnoreCase)) ?? Empty, Margin = new Thickness(6, 0, 0, 0) };
        drawn.SelectionChanged += (_, _) =>
        {
            if (_loading || drawn.SelectedItem is not string it) return;
            Set(dp, it == Empty ? null : JsonValue.Create(it));
            if (it == Empty) Prune(_work);
            Apply();
        };
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(bad ? new Border { BorderBrush = Brushes.Red, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3), Child = file, ToolTip = "Immagine obbligatoria: manca o non esiste il file" } : file);
        p.Children.Add(Ui.Dim(new TextBlock { Text = "disegnata per", Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, FontSize = 11 })); p.Children.Add(drawn);
        return Ui.Row(label, p, 150);
    }

    /// <summary>Linea orizzontale leggera che separa i gruppi di proprietà che agiscono sugli stessi elementi.</summary>
    static UIElement GroupLine()
    {
        var l = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10), Opacity = 0.45 };
        l.SetResourceReference(Border.BackgroundProperty, "ThemeSub");
        return l;
    }

    /// <summary>Spiegazione breve (al massimo 2 righe) in cima a una sezione.</summary>
    static UIElement Intro(string t) => Ui.Dim(new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 8) });
    /// <summary>Spiegazione di una riga all'inizio di un gruppo di campi.</summary>
    /// <summary>Titoletto di gruppo i cui elementi si trascinano nell'anteprima: stessa riga di GHint con davanti il simbolo convenzionale ✥ (tooltip «Modificabile nell'anteprima»).</summary>
    static UIElement GHintP(string t)
    {
        var mark = new TextBlock { Text = "✥", FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 13, Margin = new Thickness(0, 0, 6, 4), VerticalAlignment = VerticalAlignment.Top, ToolTip = Loc.T("ed.previewEdit"), Cursor = Cursors.Help };
        mark.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccent");
        var row = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(mark, Dock.Left); row.Children.Add(mark); row.Children.Add(GHint(t));
        return row;
    }
    static UIElement GHint(string t) => Ui.Dim(new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 4) });

    UIElement Np(string path, string label, double step, bool isInt = false) => NumRow(_prefix + path, label, step, isInt, _prefix != "");

    /// <summary>Corpo: i quattro punti di taglio dell'immagine del corpo.</summary>
    void CorpoTab()
    {
        // l'anteprima dei tagli è sempre la stessa istanza: va staccata dalla pagina precedente prima di entrare in quella nuova
        if (_preview?.Parent is Panel oldParent) oldParent.Children.Remove(_preview);
        TabOf("Corpo", CorpoRows());
    }

    IEnumerable<UIElement> CorpoRows()
    {
        yield return Intro("Il corpo è la barra che esce dalla testa: una parte iniziale, un tratto centrale che si ripete e una coda. Sposta le linee di taglio nell'anteprima (triangoli verdi in alto, gli altri in basso) o scrivi i valori (px dell'immagine).");
        if (_preview != null) yield return _preview;
        foreach (var r in new UIElement[]
        {
        Np("body.capLeft", "Parte iniziale (px)", 10, true), Np("body.tileFrom", "Ripeti da (px)", 10, true),
        Np("body.tileTo", "Ripeti fino a (px)", 10, true), Np("body.capRight", "Parte finale / coda (px)", 10, true),
        }) yield return r;
    }

    /// <summary>Margini: lo spazio che il corpo lascia attorno alle icone (sopra, sotto, verso la testa, verso la coda).</summary>
    void MarginiTab()
    {
        if (_marginPrev?.Parent is Panel oldParent) oldParent.Children.Remove(_marginPrev);   // la stessa istanza passa alla pagina ricostruita
        var rows = new List<UIElement>
        {
        Intro("Lo spazio che il corpo lascia libero attorno alle icone: più è grande, meno ne resta per le icone (px dell'immagine del corpo)."),
        GHintP("Sposta le quattro linee nell'anteprima (triangolini: giallo verso la testa in alto, magenta verso la coda in basso, verde sopra a sinistra, azzurro sotto a destra) o scrivi i valori; l'area tratteggiata resta alle icone."),
        };
        if (_marginPrev != null) rows.Add(_marginPrev);
        rows.AddRange(MarginRows());
        TabOf("Margini", rows);
    }

    IEnumerable<UIElement> MarginRows() => new UIElement[]
    {
        Np("body.content.left", "Margine verso la testa (px corpo)", 10, true), Np("body.content.right", "Margine verso la coda (px corpo)", 10, true),
        Np("body.content.top", "Margine sopra (px corpo)", 5, true), Np("body.content.bottom", "Margine sotto (px corpo)", 5, true),
    };

    /// <summary>Modalità file: misure delle icone e del separatore, poi l'alone (glow) attorno alle icone.</summary>
    void FileTab() => TabOf("File", new UIElement?[]
    {
        Intro("Solo per i launcher di file, che mostrano soltanto le icone: le misure di icone e separatore. L'alone si imposta in Contenuto → Modalità."),
        GHint("Prova: il corpo con cinque icone finte (rettangoli colorati; tratteggiato = area dell'elemento). Si aggiorna al cambiare dei valori."),
        DetachedHost(_filesPrev),
        Np("files.iconPercent", "Altezza icona (%)", 5), Np("files.padding", "Margine attorno all'icona", 1),
        Np("files.paddingLeft", "Spazio in più dalla testa (px)", 5), Np("files.separatorWidth", "Larghezza separatore", 1),
    });

    /// <summary>Pulsanti: posizione delle frecce e del «+», un gruppo per elemento.</summary>
    void PulsantiTab() => TabOf("Pulsanti", new UIElement?[]
    {
        Intro("Dove stanno le frecce di scorrimento e il «+»: X dal centro della prima icona verso la coda, Y dal bordo alto del corpo (negativa = sopra)."),
        GHintP("Freccia verso la testa."),
        Np("scroll.left.x", "Freccia sinistra: X", 2), Np("scroll.left.y", "Freccia sinistra: Y", 2),
        GroupLine(),
        GHintP("Freccia verso la coda."),
        Np("scroll.right.x", "Freccia destra: X", 2), Np("scroll.right.y", "Freccia destra: Y", 2),
        GroupLine(),
        GHintP("Pulsante «+» per aggiungere elementi."),
        Np("add.x", "Pulsante +: X", 2), Np("add.y", "Pulsante +: Y", 2),
        GroupLine(),
        GHintP("Paginazione a pallini, posizione del primo (solo con lo scroll a pagine, «Icone per clic» = 0): X e Y sono l'angolo in alto a sinistra del primo pallino, gli altri seguono verso la coda."),
        Np("pages.x", "Pallini: X", 2), Np("pages.y", "Pallini: Y", 2),
        GroupLine(),
        GHint("Aspetto dei pallini (sempre visibili con lo scroll a pagine). Senza immagini sono disegnati col colore di evidenziazione."),
        Np("pages.spacing", "Pallini: spazio tra due (px)", 2), Np("pages.scale", "Pallini: scala", 0.05),
        Np("pages.size", "Pallini disegnati: diametro (px)", 2), Np("pages.maxDots", "Pallini: massimo visibili", 1, true),
        GHint("Prova: così appaiono i pallini con il massimo visibile (quello centrale è la pagina corrente). Non è interattivo."),
        DetachedHost(_dotsPrev),
    });

    /// <summary>Ricerca: posizione del campo, posizione della X, margini del testo.</summary>
    void RicercaTab() => TabOf("Ricerca", new UIElement?[]
    {
        Intro("Il campo di ricerca sopra la barra (serve l'immagine del campo nella scheda Immagini): posizione del campo, della X che cancella e del testo."),
        GHintP("Posizione del campo di testo."),
        Np("search.field.x", "Campo: X (dal centro della prima icona)", 2), Np("search.field.y", "Campo: Y (dal bordo alto del corpo)", 2),
        GroupLine(),
        GHintP("Posizione del pulsante X che cancella il testo."),
        Np("search.clear.x", "Pulsante X: X", 2), Np("search.clear.y", "Pulsante X: Y", 2),
        GroupLine(),
        GHint("Margini del testo dentro il campo."),
        Np("search.paddingLeft", "Testo: margine a sinistra (px campo)", 5), Np("search.paddingRight", "Testo: margine a destra, per la X (px campo)", 5),
        GHintP("Sposta le due linee nell'anteprima del campo: lo spazio tratteggiato è quello del testo; la X di cancellazione è mostrata dove sta davvero (qui solo visualizzata: la si sposta con il gruppo «Posizione del pulsante X» sopra o nell'anteprima di composizione). In alto e in basso il testo è centrato nel campo, quindi non servono margini verticali."),
        DetachedHost(_searchPrev),
    });

    /// <summary>Scheda Cartelle: i campi sono raggruppati per ciò su cui agiscono (griglia, icona e nome, sfondo della voce), separati da linee leggere.</summary>
    /// <summary>Modalità: lo stile specifico di ciascuna modalità (alone dei file, sfondo delle voci nelle cartelle), uguale per tutti i versi.</summary>
    void ModalitaTab()
    {
        UIElement Num(string path, string label, double step) => NumRow(_prefix + path, label, step, false, true);
        TabOf("Modalità", new UIElement[]
        {
            Intro("Stile proprio di ciascuna modalità del launcher, uguale per tutti i versi: l'alone dei file e lo sfondo delle voci nelle cartelle."),
            Ui.Header("File"),
            GHint("Alone luminoso attorno alle icone: spento finché non lo attivi."),
            BoolRow(_prefix + "files.glow.enabled", "Alone (glow) attorno alle icone"),
            ColorPick(_prefix + "files.glow.color", "Alone: colore"),
            Num("files.glow.size", "Alone: ampiezza (px)", 1), Num("files.glow.alpha", "Alone: opacità 0-1", 0.05),
            GroupLine(),
            Ui.Header("Cartelle"),
            GHint("Sfondo dietro ogni voce (il boxetto con icona e nome): spento finché non lo attivi."),
            BoolRow(_prefix + "folders.background.enabled", "Sfondo dietro ogni voce (boxetto con icona e nome)"),
            ColorPick(_prefix + "folders.background.color", "Sfondo voce: colore"),
            Num("folders.background.alpha", "Sfondo voce: opacità 0-1", 0.05),
        });
    }

    void CartelleTab()
    {
        UIElement Num(string path, string label, double step, bool isInt = false, bool optional = false) => NumRow(_prefix + path, label, step, isInt, optional || _prefix != "");
        TabOf("Cartelle", new UIElement[]
        {
            Intro("Solo per i launcher di cartelle: colonne di voci con icona e nome. Qui disposizione e misure di icona e nome. Lo sfondo delle voci si imposta in Contenuto → Modalità."),
            GHint("Disposizione: righe per colonna e spazi."),
            // disposizione: righe, spazi tra voci, altezza riga
            Num("folders.rows", "Righe per colonna", 1, true), Num("folders.columnGap", "Spazio tra colonne", 2), Num("folders.rowGap", "Spazio tra righe", 1),
            Num("folders.paddingLeft", "Spazio in più dalla testa (px)", 5),
            MultSlider(_prefix + "folders.spaceScale", "Scala degli spazi e delle linee (×)"),
            GroupLine(),
            // icona e nome
            GHint("Icona e nome di ogni voce."),
            Num("folders.iconPercent", "Icona (% della riga)", 5), Num("folders.maxNameWidth", "Larghezza massima nome", 10), Num("folders.iconNameGap", "Spazio icona-nome", 1),
            MultSlider(_prefix + "folders.textScale", "Scala del testo (×)"),
            Ui.Dim(new TextBlock { Text = "Moltiplicatori (1 = come sopra, la chiave sparisce dallo skin.json). Testo: dimensione del carattere, larghezza massima del nome e spazio icona-nome. Spazi e linee: spazio tra colonne e tra righe, spessore e margine delle linee di separazione. Ogni valore si scala nella propria misura, quindi le proporzioni restano; le icone seguono l'altezza della riga.", TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 6) }),
        });
    }

    void Tab(string header, (string path, string label, double step, bool isInt, bool optional)[] nums,
             (string path, string label)[]? bools = null, (string path, string label)[]? texts = null)
    {
        var rows = new List<UIElement>();
        foreach (var n in nums) rows.Add(NumRow(_prefix + n.path, n.label, n.step, n.isInt, n.optional || _prefix != ""));
        if (bools != null) foreach (var b in bools) rows.Add(BoolRow(_prefix + b.path, b.label));
        if (texts != null)
            foreach (var t in texts)
                rows.Add(t.path.EndsWith("color", StringComparison.OrdinalIgnoreCase) || t.path.EndsWith("accent", StringComparison.OrdinalIgnoreCase) ? ColorPick(_prefix + t.path, t.label)
                       : t.path.EndsWith("fontFamily", StringComparison.OrdinalIgnoreCase) ? FontRow(_prefix + t.path, t.label)
                       : TextRow(_prefix + t.path, t.label));
        TabOf(header, rows);
    }

    /// <summary>Le anteprime sono istanze uniche: prima di rimetterle in una pagina ricostruita vanno staccate dalla vecchia.</summary>
    static UIElement? DetachedHost(FrameworkElement? e)
    {
        if (e?.Parent is Panel old) old.Children.Remove(e);
        return e;
    }

    void TabOf(string header, IEnumerable<UIElement?> rows)
    {
        var p = new StackPanel { Margin = new Thickness(12) };
        foreach (var r in rows) if (r != null) p.Children.Add(r);
        _tabs.Add(header, new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
    }

    static string Fmt(JsonNode? n) => n == null ? "" : n is JsonValue v && v.TryGetValue<double>(out var d) ? d.ToString("0.####", CultureInfo.InvariantCulture) : n.ToString();

    /// <summary>Minimo e massimo ammessi per un campo numerico (percorso senza il prefisso del verso). Gli stessi limiti li applica poi il caricamento della skin.</summary>
    static (double min, double max) RangeOf(string p) => p switch
    {
        "folders.rows" => (1, 8),
        "folders.iconPercent" or "files.iconPercent" => (10, 100),
        "folders.fontSize" => (6, 60),
        "search.fontSize" => (6, 80),
        "folders.maxNameWidth" => (20, 1000),
        "folders.iconNameGap" or "folders.rowGap" => (0, 100),
        "folders.columnGap" => (0, 200),
        "folders.paddingLeft" or "files.paddingLeft" => (-2000, 20000),
        "folders.background.alpha" or "separators.horizontal.alpha" or "separators.vertical.alpha" => (0, 1),
        "separators.horizontal.thickness" or "separators.vertical.thickness" => (0.5, 50),
        "separators.horizontal.inset" or "separators.vertical.inset" => (0, 1000),
        "search.paddingLeft" or "search.paddingRight" => (0, 5000),
        "files.padding" => (0, 200),
        "files.glow.size" => (0, 60),
        "files.glow.alpha" => (0, 1),
        "files.separatorWidth" => (2, 200),
        "head.scale" or "body.scale" => (0.05, 5),
        _ when p.StartsWith("body.cap") || p.StartsWith("body.tile") || p.StartsWith("body.content.") => (0, 50000),
        _ => (-20000, 20000),
    };

    UIElement NumRow(string path, string label, double step, bool isInt, bool optional)
    {
        string bare = System.Text.RegularExpressions.Regex.Replace(path, "^(left|down|up)\\.", "");
        var (min, max) = RangeOf(bare);
        // valore da mostrare: quello scritto nel verso, altrimenti quello di base, altrimenti il predefinito della skin; la casella non resta mai vuota
        double Eff()
        {
            if (Get(path) is JsonValue jv && jv.TryGetValue<double>(out var x)) return x;
            if (path != bare && Get(bare) is JsonValue bv && bv.TryGetValue<double>(out var y)) return y;
            return Math.Clamp(SkinService.DefaultOf(bare) ?? 0, min, max);
        }
        var tb = new TextBox { Width = 90, VerticalContentAlignment = VerticalAlignment.Center, Text = Fmt(JsonValue.Create(Eff())) };
        bool touched = false; // scritto solo se l'utente cambia davvero il valore: così un verso continua a ereditare dalla base
        tb.TextChanged += (_, _) => { if (tb.IsKeyboardFocusWithin) touched = true; };
        void Commit()
        {
            if (_loading) return;
            var t = tb.Text.Trim().Replace(',', '.');
            if (t.Length == 0)
            {
                Set(path, null); Prune(_work); Apply(); // casella svuotata: torna al valore di base o predefinito, che si vede subito
                tb.Text = Fmt(JsonValue.Create(Eff())); touched = false;
                return;
            }
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || !double.IsFinite(v))
            {
                Warn("«" + tb.Text + "» non è un numero: rimetto " + Fmt(JsonValue.Create(Eff())) + ".");
                tb.Text = Fmt(JsonValue.Create(Eff())); touched = false;
                return;
            }
            if (!touched && Get(path) == null) { tb.Text = Fmt(JsonValue.Create(Eff())); return; }
            if (isInt) v = Math.Round(v);
            double c = Math.Clamp(v, min, max);
            if (c != v) Warn("Il valore ammesso va da " + Fmt(JsonValue.Create(min)) + " a " + Fmt(JsonValue.Create(max)) + ": uso " + Fmt(JsonValue.Create(c)) + ".");
            Set(path, JsonValue.Create(c));
            tb.Text = Fmt(Get(path)); touched = false;
            Apply();
        }
        void Nudge(double dir)
        {
            if (!double.TryParse(tb.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var cur) || !double.IsFinite(cur)) cur = Eff();
            double mul = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift) ? 100 : (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1;
            double nv = Math.Clamp(Math.Round(cur + dir * step * mul, 4), min, max);   // le frecce non superano mai i limiti
            tb.Text = nv.ToString("0.####", CultureInfo.InvariantCulture);
            touched = true;
            Commit();
        }
        tb.LostFocus += (_, _) => Commit();
        tb.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { Commit(); e.Handled = true; }
            else if (e.Key == Key.Up) { Nudge(+1); e.Handled = true; }
            else if (e.Key == Key.Down) { Nudge(-1); e.Handled = true; }
        };
        var minus = new Button { Content = "−", Width = 26, Margin = new Thickness(6, 0, 0, 0) }; minus.Click += (_, _) => Nudge(-1);
        var plus = new Button { Content = "+", Width = 26, Margin = new Thickness(2, 0, 0, 0) }; plus.Click += (_, _) => Nudge(+1);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(tb); row.Children.Add(minus); row.Children.Add(plus);
        return Ui.Row(label, row, 380);
    }

    UIElement BoolRow(string path, string label)
    {
        bool def = false;
        bool cur = Get(path) is JsonValue v && v.TryGetValue<bool>(out var b) ? b : def;
        return Ui.Check(label, cur, on => { Set(path, JsonValue.Create(on)); Apply(); });
    }

    /// <summary>Colore: quadratino cliccabile (selettore di sistema) + codice esadecimale.</summary>
    UIElement ColorPick(string path, string label)
    {
        var r = Ui.ColorRow(label, Get(path)?.ToString() ?? "", v => { if (_loading) return; Set(path, JsonValue.Create(v)); Apply(); });
        if (r.Children[0] is TextBlock t) t.Width = 380;
        return r;
    }

    /// <summary>Caratteri base presenti in ogni Windows; un nome diverso scritto a mano nello skin.json resta e compare in elenco.</summary>
    static readonly string[] SystemFonts =
    {
        "Segoe UI", "Segoe UI Semibold", "Arial", "Arial Black", "Calibri", "Cambria", "Candara", "Comic Sans MS", "Consolas", "Constantia",
        "Corbel", "Courier New", "Georgia", "Impact", "Lucida Console", "Segoe Print", "Tahoma", "Times New Roman", "Trebuchet MS", "Verdana",
    };

    UIElement FontRow(string path, string label)
    {
        var cur = Get(path)?.ToString() ?? "";
        var items = SystemFonts.ToList();
        if (cur.Length > 0 && !items.Contains(cur, StringComparer.OrdinalIgnoreCase)) items.Insert(0, cur);
        var cb = new ComboBox { Width = 200, ItemsSource = items, SelectedItem = items.FirstOrDefault(x => x.Equals(cur, StringComparison.OrdinalIgnoreCase)) };
        cb.SelectionChanged += (_, _) =>
        {
            if (_loading || cb.SelectedItem is not string f) return;
            Set(path, JsonValue.Create(f)); Apply();
        };
        return Ui.Row(label, cb, 380);
    }

    UIElement TextRow(string path, string label)
    {
        var tb = new TextBox { Width = 160, Text = Get(path)?.ToString() ?? "" };
        void Commit() { if (_loading) return; Set(path, tb.Text.Trim().Length == 0 ? null : JsonValue.Create(tb.Text.Trim())); Apply(); }
        tb.LostFocus += (_, _) => Commit();
        tb.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        return Ui.Row(label, tb, 380);
    }
}
#endif
