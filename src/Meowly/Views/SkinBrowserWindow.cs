#if EDITOR_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>
/// Skin browser: una tabella con una riga per skin (miniature di testa e corpo, cartella, nome, categorie, realistic, origine).
/// Colonne ordinabili, filtri, modifica nelle celle; le righe modificate si evidenziano e si applicano una per una o tutte insieme
/// (con controlli di univocità e conferma). Si apre da Impostazioni › Skin e dall'editor (Ctrl+Maiusc+B).
/// </summary>
public sealed class SkinBrowserWindow : Window
{
    static SkinBrowserWindow? _open;

    public static void ShowFor(AppController app, Window? owner)
    {
        if (_open != null)
        {
            if (_open.WindowState == WindowState.Minimized) _open.WindowState = WindowState.Normal;
            _open.Activate(); return;
        }
        _open = new SkinBrowserWindow(app, owner);
        _open.Show();
    }

    const double ThumbH = 68;      // testa e corpo hanno la stessa altezza
    const int ThumbPx = 144;       // altezza di decodifica (doppia, per gli schermi ad alta densità)
    // larghezze delle colonne: punto, testa, corpo, cartella, nome, categorie, realistic, origine, azioni
    static readonly double[] W = { 30, 108, 504, 160, 210, 270, 90, 90, 90 };
    static readonly Brush SelBrush = Frozen(new SolidColorBrush(Color.FromArgb(70, 70, 130, 255)));
    static readonly Brush ModBrush = Frozen(new SolidColorBrush(Color.FromArgb(46, 255, 170, 0)));
    static readonly Brush DotBrush = Frozen(new SolidColorBrush(Color.FromRgb(240, 150, 0)));
    static readonly Brush ErrBrush = Frozen(new SolidColorBrush(Color.FromRgb(214, 64, 64)));
    static Brush Frozen(SolidColorBrush b) { b.Freeze(); return b; }

    sealed class Row
    {
        public string Id = "";            // cartella attuale (l'id con cui l'app conosce la skin)
        public SkinMeta Orig = new();     // valori su disco
        public int Kind;                  // 0 incorporata, 1 di prova, 2 importata
        public string? ReadOnly;          // perché non si può modificare, oppure null
        public string Folder = "", Name = "";
        public List<string> Cats = new();
        public bool Real, Complete;
        public string? Error;
        public bool Selected, ThumbDone;
        public Border View = new();
        public TextBox FolderBox = new(), NameBox = new();
        public Ui.TagEditor Tags = new();
        public CheckBox RealBox = new(), CompleteBox = new();
        public TextBlock Dot = new(), ErrText = new();
        public Button ApplyBtn = new(), RevertBtn = new();
        public Image HeadImg = new(), BodyImg = new();

        public bool Modified =>
            !SkinService.NormFolder(Folder).Equals(Id, StringComparison.OrdinalIgnoreCase)
            || Name.Trim() != Orig.Name
            || Real != Orig.Realistic
            || Complete != Orig.Complete
            || !Cats.SequenceEqual(Orig.Categories, StringComparer.OrdinalIgnoreCase);
    }

    readonly AppController _app;
    readonly List<Row> _rows = new();
    List<Row> _shown = new();
    readonly StackPanel _list = new();
    readonly TextBox _search = new() { Width = 200, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 4) };
    readonly ComboBox _catBox = new() { Width = 140, Margin = new Thickness(0, 0, 8, 4) };
    readonly ComboBox _realBox = new() { Width = 140, Margin = new Thickness(0, 0, 8, 4) };
    readonly ComboBox _compBox = new() { Width = 150, Margin = new Thickness(0, 0, 8, 4) };
    readonly CheckBox _modOnly = new() { Content = "", Margin = new Thickness(0, 4, 12, 4), VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _count = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 4) };
    readonly TextBlock _selInfo = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 4), FontWeight = FontWeights.SemiBold };
    readonly ComboBox _selCat = new() { Width = 150, Margin = new Thickness(0, 0, 6, 4) };
    readonly ComboBox _selReal = new() { Width = 130, Margin = new Thickness(8, 0, 6, 4) };
    readonly ComboBox _selComp = new() { Width = 130, Margin = new Thickness(8, 0, 6, 4) };
    readonly ComboBox _bulkCat = new() { IsEditable = true, Width = 150, Margin = new Thickness(0, 0, 6, 4) };
    readonly List<Button> _bulkBtns = new();
    string[] _allCats = Array.Empty<string>();   // categorie esistenti (suggerimenti): lette una volta, non per ogni riga
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    readonly Dictionary<string, TextBlock> _heads = new();
    readonly TranslateTransform _headTx = new();
    Button _applyAll = new(), _revertAll = new();
    string _sortKey = "folder"; bool _asc = true;
    bool _loading, _closed, _thumbRunning, _needRebuild;
    int _anchor = -1;

    SkinBrowserWindow(AppController app, Window? owner)
    {
        _app = app;
        Title = Loc.T("sb.title");
        Ui.Themed(this);
        ShowInTaskbar = false; Topmost = true;
        Width = 1600; Height = 900; MinWidth = 900; MinHeight = 480;
        ResizeMode = ResizeMode.CanResize;
        var pw = _app.Config.General.PanelWidths ??= new();
        if (pw.TryGetValue("browser.w", out var bw) && pw.TryGetValue("browser.h", out var bh) && bw >= MinWidth && bh >= MinHeight && bw < 6000 && bh < 4000) { Width = bw; Height = bh; }
        SizeChanged += (_, _) => { if (IsLoaded && WindowState == WindowState.Normal) { pw["browser.w"] = ActualWidth; pw["browser.h"] = ActualHeight; _app.ConfigService.RequestSave(); } };
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Closed += (_, _) => { _closed = true; _open = null; };
        PreviewKeyDown += OnKey;

        var root = new DockPanel { Margin = new Thickness(14), LastChildFill = true };
        static T Top<T>(T e) where T : UIElement { DockPanel.SetDock(e, Dock.Top); return e; }
        static T Bottom<T>(T e) where T : UIElement { DockPanel.SetDock(e, Dock.Bottom); return e; }

        // --- barra 1: filtri
        var bar1 = new WrapPanel();
        bar1.Children.Add(Group(Loc.T("sb.grp.filters")));
        _search.ToolTip = Loc.T("sb.search");
        _search.TextChanged += (_, _) => Refresh();
        bar1.Children.Add(Pad(Ui.Label(Loc.T("sb.searchLbl"))));
        bar1.Children.Add(_search);
        _realBox.ItemsSource = new[] { Loc.T("sb.f.realAll"), Loc.T("sb.f.realYes"), Loc.T("sb.f.realNo") }; _realBox.SelectedIndex = 0;
        _compBox.ItemsSource = new[] { Loc.T("sb.f.compAll"), Loc.T("sb.f.compYes"), Loc.T("sb.f.compNo") }; _compBox.SelectedIndex = 0;
        _catBox.ToolTip = Loc.T("cat.label");
        _modOnly.Content = Loc.T("sb.f.modified");
        FillCats("");
        _catBox.SelectionChanged += (_, _) => { if (!_loading) Refresh(); };
        _realBox.SelectionChanged += (_, _) => { if (!_loading) Refresh(); };
        _compBox.SelectionChanged += (_, _) => { if (!_loading) Refresh(); };
        _modOnly.Click += (_, _) => Refresh();
        bar1.Children.Add(_catBox); bar1.Children.Add(_realBox); bar1.Children.Add(_compBox); bar1.Children.Add(_modOnly); bar1.Children.Add(_count);
        root.Children.Add(Top(bar1));

        root.Children.Add(Top(Sep()));

        // --- barra 2: selezione delle righe (non cambia nessun dato)
        var bar2 = new WrapPanel();
        bar2.Children.Add(Group(Loc.T("sb.grp.select")));
        Button Plain(WrapPanel bar, string text, Action a, string tip, double minW = 60)
        {
            var b = Ui.Btn(text, a, minW); b.Margin = new Thickness(0, 0, 6, 4); b.ToolTip = tip; bar.Children.Add(b); return b;
        }
        Plain(bar2, Loc.T("sb.selAll"), () => SelectShown(true), Loc.T("sb.selAllTip"));
        Plain(bar2, Loc.T("sb.selNone"), () => SelectShown(false), Loc.T("sb.selNoneTip"));
        _selCat.ToolTip = Loc.T("sb.selCatPick");
        _selCat.ItemsSource = _allCats; _selCat.SelectedIndex = _allCats.Length > 0 ? 0 : -1;
        bar2.Children.Add(_selCat);
        Plain(bar2, Loc.T("sb.selCatOn"), () => SelectCat(true), Loc.T("sb.selCatPick"));
        Plain(bar2, Loc.T("sb.selCatOff"), () => SelectCat(false), Loc.T("sb.selCatPick"));
        _selReal.ItemsSource = new[] { Loc.T("sb.sel.realYes"), Loc.T("sb.sel.realNo") }; _selReal.SelectedIndex = 0;
        bar2.Children.Add(_selReal);
        Plain(bar2, Loc.T("sb.selCatOn"), () => SelectFlag(true, true), Loc.T("sb.sel.flagTip"));
        Plain(bar2, Loc.T("sb.selCatOff"), () => SelectFlag(true, false), Loc.T("sb.sel.flagTip"));
        _selComp.ItemsSource = new[] { Loc.T("sb.sel.compYes"), Loc.T("sb.sel.compNo") }; _selComp.SelectedIndex = 0;
        bar2.Children.Add(_selComp);
        Plain(bar2, Loc.T("sb.selCatOn"), () => SelectFlag(false, true), Loc.T("sb.sel.flagTip"));
        Plain(bar2, Loc.T("sb.selCatOff"), () => SelectFlag(false, false), Loc.T("sb.sel.flagTip"));
        bar2.Children.Add(_selInfo); _selInfo.Margin = new Thickness(12, 0, 0, 4);
        root.Children.Add(Top(bar2));
        root.Children.Add(Top(Sep()));

        // --- barra 3: azioni sulle righe selezionate (cambiano i campi, poi si applicano), procedure e applica/annulla
        var bar3 = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        bar3.Children.Add(Group(Loc.T("sb.grp.actions")));
        Button Bulk(string text, Action a, string tip) { var b = Plain(bar3, text, a, tip); _bulkBtns.Add(b); return b; }
        Bulk(Loc.T("sb.selReal"), () => BulkReal(true), Loc.T("sb.selRealTip"));
        Bulk(Loc.T("sb.selNotReal"), () => BulkReal(false), Loc.T("sb.selRealTip"));
        Bulk(Loc.T("sb.selComp"), () => BulkComplete(true), Loc.T("sb.selRealTip"));
        Bulk(Loc.T("sb.selNotComp"), () => BulkComplete(false), Loc.T("sb.selRealTip"));
        _bulkCat.ToolTip = Loc.T("sb.selCatTip");
        _bulkCat.Margin = new Thickness(8, 0, 6, 4);
        bar3.Children.Add(_bulkCat);
        Bulk(Loc.T("sb.selAddCat"), () => BulkCat(true), Loc.T("sb.selCatTip"));
        Bulk(Loc.T("sb.selRemCat"), () => BulkCat(false), Loc.T("sb.selCatTip"));
        var proc = Bulk(Loc.T("sb.copy.btn"), CopyVersesSel, Loc.T("sb.copy.tip")); proc.Margin = new Thickness(18, 0, 6, 4);
        _applyAll = Ui.Btn("", ApplyAll, 150); _applyAll.Margin = new Thickness(18, 0, 6, 4);
        _revertAll = Ui.Btn(Loc.T("sb.revertAll"), RevertAll, 100); _revertAll.Margin = new Thickness(0, 0, 6, 4);
        var right3 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        DockPanel.SetDock(right3, Dock.Right);
        right3.Children.Add(_applyAll); right3.Children.Add(_revertAll);
        var row3 = new DockPanel { LastChildFill = true };   // applica/annulla tutto restano a destra
        row3.Children.Add(right3); row3.Children.Add(bar3);
        root.Children.Add(Top(row3));

        // --- intestazione (segue lo scorrimento orizzontale del corpo)
        var headGrid = new Grid { RenderTransform = _headTx };
        foreach (var w in W) headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
        void Head(int col, string text, string? key)
        {
            var tb = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 6, 6, 6), VerticalAlignment = VerticalAlignment.Center };
            var b = new Border { Child = tb, Background = Brushes.Transparent };
            if (key != null)
            {
                b.Cursor = Cursors.Hand; b.ToolTip = Loc.T("sb.sortTip");
                b.MouseLeftButtonUp += (_, _) => SetSort(key);
                _heads[key] = tb; tb.Tag = text;
            }
            Grid.SetColumn(b, col); headGrid.Children.Add(b);
        }
        Head(0, "●", "mod"); Head(1, Loc.T("sb.col.head"), null); Head(2, Loc.T("sb.col.body"), null);
        Head(3, Loc.T("sb.col.folder"), "folder"); Head(4, Loc.T("sb.col.name"), "name"); Head(5, Loc.T("sb.col.cats"), "cats");
        Head(6, "Realistic", "real"); Head(7, Loc.T("sb.col.complete"), "comp"); Head(8, "", null);
        var headBox = new Border { Child = headGrid, ClipToBounds = true, BorderThickness = new Thickness(0, 0, 0, 1) };
        headBox.SetResourceReference(Border.BorderBrushProperty, "ThemeSub");
        root.Children.Add(Top(headBox));

        // --- stato in basso
        _status.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub");
        root.Children.Add(Bottom(_status));

        // --- elenco
        var scroll = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, CanContentScroll = false };
        scroll.ScrollChanged += (_, e) => _headTx.X = -e.HorizontalOffset;
        root.Children.Add(scroll);
        Content = root;

        LoadRows();
        UpdateSortGlyphs();
        Refresh();
        Say(Loc.T("sb.hint"));
    }

    static TextBlock Group(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, Width = 170, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 4) };

    static UIElement Sep()
    {
        var b = new Border { Height = 1, Opacity = 0.3, Margin = new Thickness(0, 4, 0, 6) };
        b.SetResourceReference(Border.BackgroundProperty, "ThemeSub");
        return b;
    }

    static T Pad<T>(T e) where T : FrameworkElement { e.Margin = new Thickness(0, 0, 6, 4); return e; }

    // ------------------------------------------------------------ dati

    void LoadRows()
    {
        _rows.Clear();
        _allCats = SkinService.AllCategories();
        foreach (var id in SkinService.Visible)
        {
            var m = SkinService.MetaOf(id);
            var r = new Row
            {
                Id = id, Orig = m, Folder = id, Name = m.Name, Cats = m.Categories.ToList(), Real = m.Realistic, Complete = m.Complete,
                Kind = SkinService.IsRuntime(id) ? 2 : m.Test ? 1 : 0, ReadOnly = SkinService.WhyReadOnly(id),
            };
            BuildView(r);
            _rows.Add(r);
        }
    }

    void FillCats(string selected)
    {
        bool was = _loading; _loading = true;
        _allCats = SkinService.AllCategories();
        Ui.FillCategoryCombo(_catBox, _allCats, selected);
        _bulkCat.ItemsSource = _allCats;
        var sc = Ui.CategoryOf(_selCat); _selCat.ItemsSource = _allCats;
        _selCat.SelectedIndex = Math.Max(0, Array.FindIndex(_allCats, c => c.Equals(sc, StringComparison.OrdinalIgnoreCase)));
        _loading = was;
    }

    // ------------------------------------------------------------ righe

    void BuildView(Row r)
    {
        var g = new Grid();
        foreach (var w in W) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
        T Put<T>(T e, int col, int row = 0, int span = 1) where T : UIElement
        {
            Grid.SetColumn(e, col); Grid.SetRow(e, row); if (span > 1) Grid.SetColumnSpan(e, span); g.Children.Add(e); return e;
        }
        bool editable = r.ReadOnly == null;
        r.Dot = Put(new TextBlock { Text = "●", Foreground = DotBrush, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Hidden }, 0);
        r.HeadImg = Put(new Image { Height = ThumbH, MaxWidth = W[1] - 10, Stretch = Stretch.Uniform, Margin = new Thickness(5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }, 1);
        r.BodyImg = Put(new Image { Height = ThumbH, MaxWidth = W[2] - 10, Stretch = Stretch.Uniform, Margin = new Thickness(5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }, 2);
        RenderOptions.SetBitmapScalingMode(r.HeadImg, BitmapScalingMode.HighQuality);
        RenderOptions.SetBitmapScalingMode(r.BodyImg, BitmapScalingMode.HighQuality);

        r.FolderBox = Put(new TextBox { Text = r.Folder, MaxLength = SkinService.MaxFolderLength, Margin = new Thickness(5), VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, IsEnabled = editable && SkinService.CanRename(r.Id), ToolTip = Loc.T("sb.folderTip", SkinService.MaxFolderLength) }, 3);
        r.FolderBox.TextChanged += (_, _) => { if (_loading) return; r.Folder = r.FolderBox.Text; Touch(r); };
        r.NameBox = Put(new TextBox { Text = r.Name, MaxLength = SkinService.MaxNameLength, Margin = new Thickness(5), VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, IsEnabled = editable }, 4);
        r.NameBox.TextChanged += (_, _) => { if (_loading) return; r.Name = r.NameBox.Text; Touch(r); };

        r.Tags = Put(new Ui.TagEditor { Margin = new Thickness(5) }, 5);
        r.Tags.Set(r.Cats, _allCats, !editable);
        r.Tags.Changed += l => { if (_loading) return; r.Cats = l; Touch(r); };

        r.RealBox = Put(new CheckBox { IsChecked = r.Real, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsEnabled = editable }, 6);
        r.RealBox.Click += (_, _) => { r.Real = r.RealBox.IsChecked == true; Touch(r); };

        r.CompleteBox = Put(new CheckBox { IsChecked = r.Complete, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsEnabled = editable, ToolTip = Loc.T("sb.completeTip") }, 7);
        r.CompleteBox.Click += (_, _) => { r.Complete = r.CompleteBox.IsChecked == true; Touch(r); };


        var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
        r.ApplyBtn = new Button { Content = "✔", FontSize = 15, Width = 34, Height = 30, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 0), IsEnabled = false, ToolTip = Loc.T("sb.apply") };
        r.ApplyBtn.Click += (_, _) => ApplyOne(r);
        r.RevertBtn = new Button { Content = "↶", FontSize = 15, Width = 34, Height = 30, Padding = new Thickness(0), IsEnabled = false, ToolTip = Loc.T("sb.revert") };
        r.RevertBtn.Click += (_, _) => Revert(r);
        btns.Children.Add(r.ApplyBtn); btns.Children.Add(r.RevertBtn);
        Put(btns, 8);

        r.ErrText = Put(new TextBlock { Foreground = ErrBrush, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 0, 8, 4), Visibility = Visibility.Collapsed }, 1, 1, W.Length - 1);
        var sep = Put(new Border { Opacity = 0.25 }, 0, 2, W.Length);
        sep.SetResourceReference(Border.BackgroundProperty, "ThemeSub");

        r.View = new Border { Child = g, Background = Brushes.Transparent };
        if (!editable) { r.View.ToolTip = r.ReadOnly; ToolTipService.SetShowOnDisabled(r.View, true); r.View.Opacity = 0.8; }
        r.View.MouseLeftButtonDown += (_, e) =>
        {
            if (InInput(e.OriginalSource as DependencyObject, r.View)) return;
            Select(r, Keyboard.Modifiers);
        };
    }

    static bool InInput(DependencyObject? d, DependencyObject stop)
    {
        while (d != null && !ReferenceEquals(d, stop))
        {
            if (d is TextBoxBase or ButtonBase or ComboBox or Ui.TagEditor) return true;
            d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return false;
    }

    void Paint(Row r)
    {
        bool mod = r.Modified;
        r.View.Background = r.Selected ? SelBrush : mod ? ModBrush : Brushes.Transparent;
        r.Dot.Visibility = mod ? Visibility.Visible : Visibility.Hidden;
        r.ErrText.Text = r.Error ?? "";
        r.ErrText.Visibility = r.Error == null ? Visibility.Collapsed : Visibility.Visible;
        r.ApplyBtn.IsEnabled = mod && r.Error == null && r.ReadOnly == null;
        r.RevertBtn.IsEnabled = mod;
    }

    /// <summary>Una cella è cambiata: ricontrolla tutte le righe modificate (i doppioni dipendono dalle altre righe) e aggiorna contatori e pulsanti.</summary>
    void Touch(Row r)
    {
        Revalidate();
        UpdateTop();   // l'elenco si riordina solo su richiesta: la riga non sparisce né salta mentre la si scrive
    }

    void Revalidate()
    {
        foreach (var x in _rows) { x.Error = x.Modified ? Validate(x) : null; Paint(x); }
    }

    string? Validate(Row r)
    {
        if (r.ReadOnly != null) return r.ReadOnly;
        var nm = r.Name.Trim();
        if (nm.Length == 0) return Loc.T("sb.err.nameEmpty");
        if (nm.Length > SkinService.MaxNameLength) return Loc.T("sb.err.nameLong", nm.Length, SkinService.MaxNameLength);
        if (nm != r.Orig.Name && _rows.Any(o => o != r && (o.Orig.Name.Equals(nm, StringComparison.OrdinalIgnoreCase) || (o.Modified && o.Name.Trim().Equals(nm, StringComparison.OrdinalIgnoreCase)))))
            return Loc.T("sb.err.nameUsed", nm);
        var nf = SkinService.NormFolder(r.Folder);
        if (!nf.Equals(r.Id, StringComparison.OrdinalIgnoreCase))
        {
            var e = SkinService.CheckFolder(nf, r.Id);
            if (e != null) return e;
            if (_rows.Any(o => o != r && o.Modified && SkinService.NormFolder(o.Folder).Equals(nf, StringComparison.Ordinal))) return Loc.T("sb.err.folderUsed", nf);
        }
        return null;
    }

    void SetControls(Row r)
    {
        bool was = _loading; _loading = true;
        r.FolderBox.Text = r.Folder; r.NameBox.Text = r.Name; r.RealBox.IsChecked = r.Real; r.CompleteBox.IsChecked = r.Complete;
        r.Tags.Set(r.Cats, _allCats, r.ReadOnly != null);
        _loading = was;
    }

    void Revert(Row r)
    {
        r.Folder = r.Id; r.Name = r.Orig.Name; r.Cats = r.Orig.Categories.ToList(); r.Real = r.Orig.Realistic; r.Complete = r.Orig.Complete;
        SetControls(r); Touch(r);
    }

    void RevertAll()
    {
        var mods = _rows.Where(x => x.Modified).ToList();
        if (mods.Count == 0) return;
        if (!ConfirmDialog.Ask(Loc.T("sb.confirm.revertAll", mods.Count), this)) return;
        foreach (var x in mods) Revert(x);
    }

    // ------------------------------------------------------------ selezione e azioni di gruppo

    void Select(Row r, ModifierKeys mod)
    {
        int idx = _shown.IndexOf(r);
        if ((mod & ModifierKeys.Shift) != 0 && _anchor >= 0 && _anchor < _shown.Count && idx >= 0)
        {
            int a = Math.Min(_anchor, idx), b = Math.Max(_anchor, idx);
            if ((mod & ModifierKeys.Control) == 0) foreach (var x in _rows) x.Selected = false;
            for (int i = a; i <= b; i++) _shown[i].Selected = true;
        }
        else if ((mod & ModifierKeys.Control) != 0) { r.Selected = !r.Selected; _anchor = idx; }
        else { foreach (var x in _rows) x.Selected = false; r.Selected = true; _anchor = idx; }
        foreach (var x in _rows) Paint(x);
        UpdateTop();
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        bool inText = Keyboard.FocusedElement is TextBoxBase || Keyboard.FocusedElement is ComboBox;
        if (e.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control && !inText)
        { foreach (var x in _shown) x.Selected = true; foreach (var x in _rows) Paint(x); UpdateTop(); e.Handled = true; }
        else if (e.Key == Key.Escape && !inText && _rows.Any(x => x.Selected))
        { foreach (var x in _rows) x.Selected = false; foreach (var x in _rows) Paint(x); UpdateTop(); e.Handled = true; }
    }

    List<Row> Sel() => _rows.Where(x => x.Selected && x.ReadOnly == null).ToList();

    void BulkReal(bool value)
    {
        foreach (var x in Sel()) { x.Real = value; x.RealBox.IsChecked = value; }
        Revalidate(); UpdateTop();
    }

    void BulkComplete(bool value)
    {
        foreach (var x in Sel()) { x.Complete = value; x.CompleteBox.IsChecked = value; }
        Revalidate(); UpdateTop();
    }

    void RepaintAll() { foreach (var x in _rows) Paint(x); UpdateTop(); }

    /// <summary>Seleziona (o deseleziona) tutte le righe in elenco; deselezionando si toglie la selezione anche alle righe nascoste dai filtri.</summary>
    void SelectShown(bool on)
    {
        if (on) foreach (var x in _shown) x.Selected = true;
        else foreach (var x in _rows) x.Selected = false;
        RepaintAll();
    }

    /// <summary>Seleziona/deseleziona le righe in elenco che hanno la categoria scelta.</summary>
    void SelectCat(bool on)
    {
        var c = _selCat.SelectedItem as string;
        if (string.IsNullOrEmpty(c)) return;
        foreach (var x in _shown.Where(x => x.Cats.Any(t => t.Equals(c, StringComparison.OrdinalIgnoreCase)))) x.Selected = on;
        RepaintAll();
    }

    /// <summary>Seleziona/deseleziona le righe in elenco in base a realistic (<paramref name="real"/>) o completa, con il valore scelto nella combo accanto.</summary>
    void SelectFlag(bool real, bool on)
    {
        bool want = (real ? _selReal : _selComp).SelectedIndex == 0;
        foreach (var x in _shown.Where(x => (real ? x.Real : x.Complete) == want)) x.Selected = on;
        RepaintAll();
    }

    /// <summary>Procedura: copia il verso base negli altri tre versi per le righe selezionate (non la predefinita). Scrive subito su disco, dopo conferma.</summary>
    void CopyVersesSel()
    {
        var todo = _rows.Where(x => x.Selected && x.ReadOnly == null && !SkinService.IsDefault(x.Id)).ToList();
        if (todo.Count == 0) { ConfirmDialog.Info(Loc.T("sb.copy.none"), this); return; }
        string Lbl(Row r) => string.IsNullOrWhiteSpace(r.Orig.Name) ? r.Id : r.Orig.Name;
        var msg = Loc.T("sb.copy.confirm", todo.Count) + "\n\n" + string.Join(", ", todo.Take(20).Select(Lbl)) + (todo.Count > 20 ? " …" : "") + "\n\n" + Loc.T("sb.copy.warn");
        if (todo.Any(x => x.Kind != 2)) msg += "\n" + Loc.T("sb.copy.repo");
        if (!ConfirmDialog.Ask(msg, this)) return;
        int ok = 0; var errs = new List<string>();
        foreach (var r in todo)
        {
            var e = SkinService.CopyBaseToVerses(r.Id);
            if (e != null) errs.Add(Loc.T("sb.failed", Lbl(r), e));
            else { ok++; try { _app.SkinEdited(r.Id); } catch { } }
        }
        var text = new List<string>();
        if (ok > 0) text.Add(Loc.T("sb.copy.done", ok));
        text.AddRange(errs);
        Say(string.Join("  ", text));
        if (errs.Count > 0) ConfirmDialog.Info(string.Join("\n\n", text), this);
    }

    void BulkCat(bool add)
    {
        var c = SkinService.NormCategory(_bulkCat.Text);
        if (c.Length == 0) return;
        int skipped = 0;
        foreach (var x in Sel())
        {
            bool has = x.Cats.Any(t => t.Equals(c, StringComparison.OrdinalIgnoreCase));
            if (add)
            {
                if (has) continue;
                if (x.Cats.Count >= SkinService.MaxCategories) { skipped++; continue; }
                x.Cats = x.Cats.Append(c).ToList();
            }
            else
            {
                if (!has) continue;
                x.Cats = x.Cats.Where(t => !t.Equals(c, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            SetControls(x);
        }
        Revalidate(); UpdateTop();
        if (skipped > 0) Say(Loc.T("sb.catMax", skipped, SkinService.MaxCategories));
    }

    // ------------------------------------------------------------ filtri e ordinamento

    void SetSort(string key)
    {
        if (_sortKey == key) _asc = !_asc; else { _sortKey = key; _asc = true; }
        UpdateSortGlyphs(); Refresh();
    }

    void UpdateSortGlyphs()
    {
        foreach (var kv in _heads) kv.Value.Text = (string)kv.Value.Tag + (kv.Key == _sortKey ? (_asc ? " ▲" : " ▼") : "");
    }

    bool Passes(Row r)
    {
        var q = _search.Text.Trim();
        if (q.Length > 0 && !(r.Folder.Contains(q, StringComparison.OrdinalIgnoreCase) || r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                              || r.Cats.Any(c => c.Contains(q, StringComparison.OrdinalIgnoreCase)))) return false;
        var cat = Ui.CategoryOf(_catBox);
        if (cat.Length > 0 && !r.Cats.Any(c => c.Equals(cat, StringComparison.OrdinalIgnoreCase))) return false;
        if (_realBox.SelectedIndex == 1 && !r.Real) return false;
        if (_realBox.SelectedIndex == 2 && r.Real) return false;
        if (_compBox.SelectedIndex == 1 && !r.Complete) return false;
        if (_compBox.SelectedIndex == 2 && r.Complete) return false;
        if (_modOnly.IsChecked == true && !r.Modified) return false;
        return true;
    }

    void Refresh()
    {
        if (_loading) return;
        IEnumerable<Row> q = _rows.Where(Passes);
        var cmp = StringComparer.CurrentCultureIgnoreCase;
        Func<Row, object> key;
        if (_sortKey == "name") key = r => r.Name;
        else if (_sortKey == "cats") key = r => string.Join(", ", r.Cats);
        else if (_sortKey == "real") key = r => r.Real ? 0 : 1;       // «realistic» prima
        else if (_sortKey == "comp") key = r => r.Complete ? 0 : 1;
        else if (_sortKey == "mod") key = r => r.Modified ? 0 : 1;    // le modificate prima
        else key = r => r.Folder;
        IOrderedEnumerable<Row> o = _asc ? q.OrderBy(key, Comparer<object>.Create((a, b) => CompareKeys(a, b, cmp))) : q.OrderByDescending(key, Comparer<object>.Create((a, b) => CompareKeys(a, b, cmp)));
        _shown = o.ThenBy(r => r.Id, cmp).ToList();
        _list.Children.Clear();
        foreach (var r in _shown) _list.Children.Add(r.View);
        _anchor = -1;
        UpdateTop();
        PumpThumbs();
    }

    static int CompareKeys(object a, object b, StringComparer cmp) => a is string sa && b is string sb ? cmp.Compare(sa, sb) : Comparer<int>.Default.Compare((int)a, (int)b);

    void UpdateTop()
    {
        int mods = _rows.Count(x => x.Modified);
        int valid = _rows.Count(x => x.Modified && x.Error == null && x.ReadOnly == null);
        _count.Text = Loc.T("sb.count", _shown.Count, _rows.Count, mods);
        _applyAll.Content = Loc.T("sb.applyAll", valid);
        _applyAll.IsEnabled = valid > 0;
        _revertAll.IsEnabled = mods > 0;
        int sel = _rows.Count(x => x.Selected);
        _selInfo.Text = Loc.T("sb.sel", sel);
        bool any = Sel().Count > 0;
        foreach (var b in _bulkBtns) b.IsEnabled = any;
        _bulkCat.IsEnabled = any;
    }

    void Say(string t) => _status.Text = t;

    // ------------------------------------------------------------ miniature

    static BitmapSource? DecodeThumb(byte[]? bytes)
    {
        if (bytes == null) return null;
        try
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.DecodePixelHeight = ThumbPx;
            bi.StreamSource = new MemoryStream(bytes);
            bi.EndInit(); bi.Freeze();
            return bi;
        }
        catch { return null; }
    }

    /// <summary>Carica le miniature una riga alla volta (prima quelle in elenco): le immagini si decodificano in piccolo e non restano in memoria le skin intere.</summary>
    async void PumpThumbs()
    {
        if (_thumbRunning) return;
        _thumbRunning = true;
        try
        {
            while (!_closed)
            {
                var r = _shown.FirstOrDefault(x => !x.ThumbDone);
                if (r == null) break;
                r.ThumbDone = true;
                var hb = SkinService.ThumbBytes(r.Id, "head");
                var bb = SkinService.ThumbBytes(r.Id, "body");
                var (h, b) = await Task.Run(() => (DecodeThumb(hb), DecodeThumb(bb)));
                if (_closed) break;
                r.HeadImg.Source = h; r.BodyImg.Source = b;
            }
        }
        finally { _thumbRunning = false; }
    }

    // ------------------------------------------------------------ applica

    string Describe(Row r)
    {
        var lines = new List<string>();
        var nf = SkinService.NormFolder(r.Folder);
        if (!nf.Equals(r.Id, StringComparison.OrdinalIgnoreCase)) lines.Add(Loc.T("sb.chg.folder", r.Id, nf));
        if (r.Name.Trim() != r.Orig.Name) lines.Add(Loc.T("sb.chg.name", r.Orig.Name, r.Name.Trim()));
        if (!r.Cats.SequenceEqual(r.Orig.Categories, StringComparer.OrdinalIgnoreCase))
            lines.Add(Loc.T("sb.chg.cats", r.Orig.Categories.Count == 0 ? "—" : string.Join(", ", r.Orig.Categories), r.Cats.Count == 0 ? "—" : string.Join(", ", r.Cats)));
        if (r.Real != r.Orig.Realistic) lines.Add(Loc.T("sb.chg.real", YesNo(r.Orig.Realistic), YesNo(r.Real)));
        if (r.Complete != r.Orig.Complete) lines.Add(Loc.T("sb.chg.complete", YesNo(r.Orig.Complete), YesNo(r.Complete)));
        return "• " + (string.IsNullOrWhiteSpace(r.Orig.Name) ? r.Id : r.Orig.Name) + "\n   " + string.Join("\n   ", lines);
    }

    static string YesNo(bool b) => Loc.T(b ? "yes" : "no");

    bool RenamesBuiltIn(Row r) => r.Kind != 2 && !SkinService.NormFolder(r.Folder).Equals(r.Id, StringComparison.OrdinalIgnoreCase);
    bool RenamesAny(Row r) => !SkinService.NormFolder(r.Folder).Equals(r.Id, StringComparison.OrdinalIgnoreCase);

    void ApplyOne(Row r)
    {
        Revalidate();
        if (!r.Modified || r.Error != null || r.ReadOnly != null) return;
        var msg = Loc.T("sb.confirm.head", 1) + "\n\n" + Describe(r);
        if (RenamesBuiltIn(r)) msg += "\n\n" + Loc.T("sb.confirm.builtinRename");
        else if (RenamesAny(r)) msg += "\n\n" + Loc.T("sb.confirm.rename");
        if (!ConfirmDialog.Ask(msg, this)) return;
        var errs = new List<string>();
        int ok = DoApply(new List<Row> { r }, errs);
        Finish(ok, errs);
    }

    void ApplyAll()
    {
        Revalidate();
        var bad = _rows.Where(x => x.Modified && (x.Error != null || x.ReadOnly != null)).ToList();
        var todo = _rows.Where(x => x.Modified && x.Error == null && x.ReadOnly == null).ToList();
        if (todo.Count == 0) { if (bad.Count > 0) ConfirmDialog.Info(Loc.T("sb.onlyErrors", bad.Count), this); return; }
        var shown = todo.Take(25).Select(Describe);
        var msg = Loc.T("sb.confirm.head", todo.Count) + "\n\n" + string.Join("\n", shown);
        if (todo.Count > 25) msg += "\n" + Loc.T("sb.confirm.more", todo.Count - 25);
        if (todo.Any(RenamesBuiltIn)) msg += "\n\n" + Loc.T("sb.confirm.builtinRename");
        else if (todo.Any(RenamesAny)) msg += "\n\n" + Loc.T("sb.confirm.rename");
        if (bad.Count > 0) msg += "\n\n" + Loc.T("sb.confirm.skipped", bad.Count);
        if (!ConfirmDialog.Ask(msg, this)) return;
        var errs = new List<string>();
        int ok = DoApply(todo, errs);
        Finish(ok, errs);
    }

    int DoApply(List<Row> rows, List<string> errs)
    {
        int ok = 0;
        foreach (var r in rows)
        {
            string oldId = r.Id;
            var label = string.IsNullOrWhiteSpace(r.Orig.Name) ? oldId : r.Orig.Name;
            var res = SkinService.ApplyMeta(oldId, r.Folder, r.Name, r.Cats, r.Real, r.Complete);
            if (res.Renamed && !res.Id.Equals(oldId, StringComparison.OrdinalIgnoreCase))
            {   // la cartella è stata rinominata (anche se poi qualcosa è andato storto): i launcher e la riga seguono il nuovo id
                r.Id = res.Id; r.Folder = res.Id;
                _app.SkinRenamed(oldId, res.Id);
            }
            if (res.NeedsRebuild) _needRebuild = true;
            if (res.Error != null) { errs.Add(Loc.T("sb.failed", label, res.Error)); r.Orig = SkinService.MetaOf(r.Id); r.ReadOnly = SkinService.WhyReadOnly(r.Id); SetControls(r); continue; }
            r.Orig = SkinService.MetaOf(r.Id);
            r.Folder = r.Id; r.Name = r.Orig.Name; r.Cats = r.Orig.Categories.ToList(); r.Real = r.Orig.Realistic; r.Complete = r.Orig.Complete;
            r.ReadOnly = SkinService.WhyReadOnly(r.Id);
            SetControls(r);
            ok++;
        }
        return ok;
    }

    void Finish(int ok, List<string> errs)
    {
        Revalidate();
        FillCats(Ui.CategoryOf(_catBox));
        Refresh();
        if (ok > 0) _app.SkinListChanged();   // le Impostazioni rileggono nomi e categorie
        var text = new List<string>();
        if (ok > 0) text.Add(Loc.T("sb.done", ok));
        text.AddRange(errs);
        if (_needRebuild) text.Add(Loc.T("sb.rebuild"));
        Say(string.Join("  ", text));
        if (errs.Count > 0 || _needRebuild) ConfirmDialog.Info(string.Join("\n\n", text), this);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        Revalidate();
        int mods = _rows.Count(x => x.Modified);
        if (mods > 0)
        {
            int r = ConfirmDialog.Choose(Loc.T("sb.closeAsk", mods), new[] { Loc.T("sb.applyAllShort"), Loc.T("sb.discard") }, this);
            if (r == 0)
            {
                var todo = _rows.Where(x => x.Modified && x.Error == null && x.ReadOnly == null).ToList();
                var errs = new List<string>();
                int ok = DoApply(todo, errs);
                Finish(ok, errs);
                if (_rows.Any(x => x.Modified)) e.Cancel = true;   // qualcosa non è stato applicato: si resta qui
            }
            else if (r != 1) e.Cancel = true;
        }
        base.OnClosing(e);
    }
}
#endif
