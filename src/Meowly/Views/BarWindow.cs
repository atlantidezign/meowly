using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Meowly.Models;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>
/// La barra del Launcher. Il corpo è composto al volo dalla skin: parte iniziale + parte centrale ripetuta a specchio
/// (la lunghezza la decidono i contenuti) + coda. Esce "di coda" da sotto la testa.
/// Due tipi di contenuto: <b>files</b> (solo icone, il più grandi possibile) e <b>folders</b> (colonne da 2 righe con icona e nome).
/// Niente scrollbar di sistema: se serve scorrere compaiono le due frecce della skin. Il "+" è un pulsante grafico.
/// </summary>
public sealed class BarWindow : Window
{
    const string FmtItems = "Meowly.Items";

    readonly AppController _app;
    readonly LauncherHost _host;
    readonly Grid _root = new();
    readonly Canvas _overlay = new();
    readonly Grid _body = new() { VerticalAlignment = VerticalAlignment.Top };
    bool _left;           // true = la barra si apre verso sinistra (icona nella metà destra del monitor)
    bool _up;             // solo verticale: true = la barra si apre verso l'alto (icona nella metà bassa del monitor)
    bool _vert => M.Orientation == "vertical" && M.Type != "folders"; // le cartelle sono sempre orizzontali
    /// <summary>Launcher «Pet»: nessun elemento né pulsante; la barra mostra solo l'immagine del Pet (o il corpo intero) a misura 1:1.</summary>
    bool Pet => M.Type == "pet";
    BitmapSource PetSource => S.PetImage ?? S.BodyImage;
    /// <summary>Altezza del corpo (DIP): quella dell'immagine del Pet nel Pet, altrimenti quella del corpo della skin.</summary>
    double BodyH => PetFixed ? PetSource.PixelHeight * S.BodyK : S.BodyH;
    /// <summary>Il Pet ha una propria immagine 1:1 (non si allunga).</summary>
    bool PetFixed => Pet && S.PetImage != null;
    /// <summary>Pet senza immagine propria: il corpo vero (code + tratto ripetuto) con la maniglia per allungarlo/accorciarlo a mano.</summary>
    bool PetHandle => Pet && S.PetImage == null;
    const double HandleW = 20;
    readonly Border _handle = new() { Width = HandleW - 4, Height = 64, CornerRadius = new CornerRadius(6), Opacity = 0, Visibility = Visibility.Collapsed,
        Background = new SolidColorBrush(Color.FromArgb(0xC8, 0x25, 0x25, 0x25)), BorderBrush = new SolidColorBrush(Color.FromArgb(0xE0, 255, 255, 255)), BorderThickness = new Thickness(1),
        Child = new Border { Width = 2, Height = 28, Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
    // zona trasparente ma sensibile al mouse che copre tutta la striscia della maniglia: il mouse non esce dalla finestra mentre ci va sopra
    readonly Border _handleZone = new() { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Visibility = Visibility.Collapsed }; // alpha 1: con i pixel del tutto trasparenti Windows lascia passare il mouse alle finestre sotto
    Skin? _trailSkin; double _trail;
    /// <summary>Parte vuota (DIP) in fondo alla coda del corpo: la maniglia si appoggia al fondo visibile (i piedi), non al bordo dell'immagine.</summary>
    double TrailingGap()
    {
        var s = S;
        if (ReferenceEquals(_trailSkin, s)) return _trail;
        _trailSkin = s; _trail = 0;
        try
        {
            var c = ToPbgra(s.CapRightImage); int cw = c.PixelWidth, ch = c.PixelHeight, rs = cw * 4; var px = new byte[rs * ch]; c.CopyPixels(px, rs, 0);
            int last = -1;
            for (int x = cw - 1; x >= 0 && last < 0; x--) for (int y = 0; y < ch; y++) if (px[y * rs + x * 4 + 3] > 8) { last = x; break; }
            _trail = last < 0 ? 0 : (cw - 1 - last) * s.BodyK;
        }
        catch { _trail = 0; }
        return _trail;
    }
    bool _handleDrag;
    Skin? _appliedSkin;
    // Tutto il layout lavora in un "riquadro logico" orizzontale (testa a sinistra, coda a destra); in verticale il riquadro viene ruotato di ±90°
    // e il contenuto (icone, testi) controruotato, così resta dritto.
    readonly Grid _frame = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    double UprightAngle => _up ? 90 : -90;
    double _layoutW;      // larghezza del corpo (DIP)
    double _winW, _winH;  // dimensioni della finestra (corpo + margini per i pulsanti), DIP
    double _extraTop;
    double _firstCenter;  // centro della prima icona, in DIP dall'inizio dei contenuti
    double _rawMax;       // spazio disponibile (DIP) prima del minimo
    readonly Border _clip = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, ClipToBounds = true };
    readonly Grid _inner = new() { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
    // il corpo è UNA sola bitmap composta in pixel interi del dispositivo (coda sx + tratto ripetuto a specchio + coda dx): nessuna giunzione tra elementi
    readonly Image _bodyImg = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Stretch = Stretch.Fill };
    Skin? _bodyKeySkin; int _bodyKeyW, _bodyKeyH;
    // diagnostica: con la variabile d'ambiente MEOWLY_SEAM_DEBUG=1 dietro il corpo c'è uno sfondo magenta (ogni buco si vede subito)
    static readonly bool SeamDebug = Environment.GetEnvironmentVariable("MEOWLY_SEAM_DEBUG") == "1";
    readonly ScrollViewer _scroll = new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, // niente barra di sistema: scorrono le nostre frecce e la rotella
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };
    readonly StackPanel _strip = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    readonly Image _btnLeft = new(), _btnRight = new(), _btnAdd = new();
    // ricerca rapida (se la skin ha le immagini; sempre orizzontale e dritto, anche nelle barre verticali): filtra mentre si digita
    readonly Image _searchBg = new(), _searchX = new();
    readonly TextBox _search = new();
    readonly TextBlock _searchHint = new() { IsHitTestVisible = false };
    string _filter = "";
    bool _suppressSearch;
    bool SearchOn => !Pet && M.SearchEnabled && S.SearchFieldImage != null;
    readonly DispatcherTimer _scrollTimer = new();
    // paginazione a pallini (solo scroll a pagine: arrowItems = 0)
    readonly StackPanel _dots = new() { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
    List<double> _pageOffsets = new(); // inizio di ogni pagina (l'ultima si ferma a fine corsa)
    string _dotsKey = "";
    /// <summary>Ingrandimento di un pallino al passaggio del mouse (costante interna, non in skin.json né nella UI).</summary>
    const double DotHoverScale = 1.3;
    List<double> _snaps = new(); // posizioni di scorrimento "a scatti": l'inizio di ogni icona / colonna
    int _scrollDir;

    readonly HashSet<string> _selected = new();
    readonly Dictionary<string, Border> _tiles = new();
    List<LauncherItemModel> _display = new();
    string? _lastClicked;
    int _animId;
    bool _built;

    public bool IsOpen { get; private set; }
    Skin S => _host.Skin;
    LauncherModel M => _host.Model;
    List<LauncherItemModel> Items => _host.Model.Items;
    bool IsVirtual(LauncherItemModel it) => it.Id.StartsWith("v:", StringComparison.Ordinal);

    public BarWindow(AppController app, LauncherHost host)
    {
        _app = app; _host = host;
        Title = "Meowly Bar";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = null;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = Native.AlwaysOnTop;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        AllowDrop = true;

        // bitmap già a pixel del dispositivo: niente ricampionamento (anche con la rotazione di 90° e lo specchio)
        _bodyImg.SnapsToDevicePixels = true; _bodyImg.UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(_bodyImg, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(_bodyImg, EdgeMode.Aliased);
        if (SeamDebug) _body.Background = Brushes.Magenta;
        foreach (var im in new[] { _btnLeft, _btnRight, _btnAdd }) { RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); im.Visibility = Visibility.Collapsed; _overlay.Children.Add(im); }
        _overlay.Children.Add(_dots);
        SetupSearch();
        SetupPetHandle();
        _body.Children.Add(_bodyImg);
        _body.RenderTransformOrigin = new Point(0.5, 0.5);
        _inner.Children.Add(_body); _inner.Children.Add(_scroll);
        _scroll.Content = _strip;
        _clip.Child = _inner;
        _frame.Children.Add(_clip); _frame.Children.Add(_overlay);
        _root.Children.Add(_frame);
        Content = _root;

        // la barra non prende mai il focus: un clic sulle sue icone non la porta davanti all'icona-testa
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(new Action(Reposition), DispatcherPriority.Background);
        SourceInitialized += (_, _) => { Native.MakeNoActivate(this); Native.KeepBelow(this, () => _host.Anchor); };
        _scroll.PreviewMouseWheel += (_, e) =>
        {   // la rotella scorre in orizzontale, un'icona alla volta
            Wheel(e.Delta); e.Handled = true;
        };
        _scroll.ScrollChanged += (_, _) => UpdateScrollButtons();

        // frecce: tenendo premuto scorrono
        _scrollTimer.Tick += (_, _) => { _scrollTimer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(_app.Config.General.ScrollRepeatMs, 40, 2000)); Arrow(_scrollDir); };
        void Hold(Image im, int dir)
        {
            im.MouseLeftButtonDown += (_, e) =>
            {
                _scrollDir = dir; Arrow(dir);
                _scrollTimer.Interval = TimeSpan.FromMilliseconds(350); _scrollTimer.Start(); // come i tasti: una pausa, poi ripete
                im.CaptureMouse(); e.Handled = true;
            };
            im.MouseLeftButtonUp += (_, _) => { _scrollTimer.Stop(); im.ReleaseMouseCapture(); };
            im.LostMouseCapture += (_, _) => _scrollTimer.Stop();
        }
        Hold(_btnLeft, -1); Hold(_btnRight, +1);
        _btnAdd.Cursor = Cursors.Hand; _btnLeft.Cursor = _btnRight.Cursor = Cursors.Hand;
        _btnAdd.MouseLeftButtonUp += (_, _) =>
        {
            var m = AddMenu(); m.PlacementTarget = _btnAdd; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true;
        };
        _btnAdd.ToolTip = new ToolTip { Content = Loc.T("bar.addTip") };

        // drop su spazio vuoto della barra -> in fondo
        _inner.AllowDrop = true;
        _inner.Background = Brushes.Transparent;
        _inner.DragOver += (_, e) => { SetEffects(e); e.Handled = true; };
        _inner.Drop += (_, e) => { OnDrop(e, null); e.Handled = true; };
    }

    public void ForceClose() => Close();

    // ------------------------------------------------------------ ricerca rapida

    static ControlTemplate BareTextBoxTemplate()
    {   // nessun bordo né sfondo: il campo lo disegna l'immagine della skin
        var host = new FrameworkElementFactory(typeof(ScrollViewer)) { Name = "PART_ContentHost" };
        host.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        var bd = new FrameworkElementFactory(typeof(Border));
        bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        bd.AppendChild(host);
        return new ControlTemplate(typeof(TextBox)) { VisualTree = bd };
    }

    void SetupSearch()
    {
        _searchBg.IsHitTestVisible = false;
        RenderOptions.SetBitmapScalingMode(_searchBg, BitmapScalingMode.HighQuality);
        RenderOptions.SetBitmapScalingMode(_searchX, BitmapScalingMode.HighQuality);
        _search.Template = BareTextBoxTemplate();
        _search.Background = Brushes.Transparent; _search.BorderThickness = new Thickness(0); _search.Padding = new Thickness(0);
        _search.VerticalContentAlignment = VerticalAlignment.Center; _search.MaxLength = 80;
        foreach (UIElement el in new UIElement[] { _searchBg, _searchHint, _search, _searchX }) { el.Visibility = Visibility.Collapsed; _overlay.Children.Add(el); }
        _searchX.Cursor = Cursors.Hand; Panel.SetZIndex(_searchX, 10);
        _searchX.ToolTip = new ToolTip { Content = Loc.T("bar.clearTip") };
        _searchX.MouseLeftButtonUp += (_, _) => { _search.Text = ""; FocusSearch(); };
        // la barra non è attivabile: lo diventa solo quando ci si clicca per scrivere, e torna com'era appena perde il fuoco
        _search.GotKeyboardFocus += (_, _) => UpdateHint();
        _search.LostKeyboardFocus += (_, _) => UpdateHint();
        _search.PreviewMouseLeftButtonDown += (_, _) => { if (!_search.IsKeyboardFocused) FocusSearch(); };
        Deactivated += (_, _) => { Native.SetActivatable(this, false); if (_search.IsKeyboardFocused) Keyboard.ClearFocus(); };
        _search.TextChanged += (_, _) =>
        {
            UpdateHint();
            _searchX.Visibility = SearchOn && IsOpen && S.SearchClearImage != null ? Visibility.Visible : Visibility.Collapsed; // sempre visibile con la ricerca attiva (come nell'editor)
            if (_suppressSearch) return;
            var f = _search.Text.Trim();
            if (f == _filter) return;
            _filter = f;
            Rebuild();
            _scroll.ScrollToHorizontalOffset(0);
        };
        _search.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { if (_search.Text.Length > 0) _search.Text = ""; else Keyboard.ClearFocus(); e.Handled = true; }
            else if (e.Key == Key.Enter)
            {   // Invio avvia il primo risultato
                var first = _display.FirstOrDefault(i => i.Kind != "separator");
                if (first != null) { e.Handled = true; LaunchItem(first); }
            }
        };
    }

    /// <summary>La scritta «Cerca…» si vede solo a campo vuoto e senza cursore dentro.</summary>
    void UpdateHint() =>
        _searchHint.Visibility = _search.Text.Length == 0 && SearchOn && IsOpen && !_search.IsKeyboardFocused ? Visibility.Visible : Visibility.Collapsed;

    void FocusSearch()
    {
        Native.SetActivatable(this, true);
        Activate();
        _search.Focus(); Keyboard.Focus(_search);
    }

    /// <summary>Svuota il filtro senza ricostruire (alla chiusura della barra).</summary>
    void ResetSearch()
    {
        _suppressSearch = true; _search.Text = ""; _suppressSearch = false; _filter = "";
        Native.SetActivatable(this, false);
    }

    void UpdateSearchVisibility()
    {
        var on = IsOpen && SearchOn;
        _searchBg.Visibility = _search.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        UpdateHint();
        _searchX.Visibility = on && S.SearchClearImage != null ? Visibility.Visible : Visibility.Collapsed;   // sempre visibile, anche a campo vuoto
    }

    // ------------------------------------------------------------ skin

    /// <summary>Compone le parti grafiche del corpo con la skin corrente.</summary>
    public void ApplySkin()
    {
        ApplyImages();
        _built = true;
        if (IsOpen) { UpdateSide(); Rebuild(); }
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        _bodyKeySkin = null;
        if (IsOpen && _built) Rebuild();
    }

    /// <summary>
    /// Compone il corpo in una sola bitmap a pixel interi del dispositivo. Prima si monta la striscia INTERA alla risoluzione originale della skin
    /// (coda sx + tratto ripetuto a specchio + coda dx, copiando i pixel), poi la si scala UNA volta sola: così il filtro di ridimensionamento non
    /// tocca mai i bordi dei singoli pezzi (con skin molto ridotte, es. scala 0,2, ogni bordo diventava una riga più chiara/scura).
    /// </summary>
    void ComposeBody()
    {
        if (PetFixed) { ComposePet(); return; }
        var s = S; double w = _layoutW;
        if (w <= 0 || s.BodyH <= 0) return;
        double k = Math.Max(0.5, Native.DpiScale(this));
        int pw = Math.Max(2, (int)Math.Round(w * k)), ph = Math.Max(1, (int)Math.Round(s.BodyH * k));
        _bodyImg.Width = pw / k; _bodyImg.Height = ph / k;
        if (ReferenceEquals(_bodyKeySkin, s) && _bodyKeyW == pw && _bodyKeyH == ph) return;
        var capL = ToPbgra(s.CapLeftImage); var capR = ToPbgra(s.CapRightImage); var tile = ToPbgra(s.TileImage);
        int h = capL.PixelHeight, tw = Math.Max(1, tile.PixelWidth);
        double f = Math.Max(1e-6, s.BodyK * k);                       // pixel del dispositivo per pixel della skin
        int mid = Math.Max(0, (int)Math.Round(pw / f) - capL.PixelWidth - capR.PixelWidth);
        int sw = capL.PixelWidth + mid + capR.PixelWidth, stride = sw * 4;
        var buf = new byte[stride * h];
        void Put(BitmapSource src, int x0, bool flip, int cnt)
        {
            int cw = src.PixelWidth, n = Math.Min(cnt, cw), rs = cw * 4; var tmp = new byte[rs * h];
            src.CopyPixels(tmp, rs, 0);
            for (int y = 0; y < h; y++)
            {
                if (!flip) { Buffer.BlockCopy(tmp, y * rs, buf, y * stride + x0 * 4, n * 4); continue; }
                for (int x = 0; x < n; x++) Buffer.BlockCopy(tmp, y * rs + (cw - 1 - x) * 4, buf, y * stride + (x0 + x) * 4, 4);
            }
        }
        Put(capL, 0, false, capL.PixelWidth);
        for (int x = 0, i = 0; x < mid; x += tw, i++) Put(tile, capL.PixelWidth + x, i % 2 == 1, mid - x);
        Put(capR, capL.PixelWidth + mid, false, capR.PixelWidth);
        var strip = BitmapSource.Create(sw, h, 96, 96, PixelFormats.Pbgra32, null, buf, stride); strip.Freeze();
        var dv = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
        RenderOptions.SetEdgeMode(dv, EdgeMode.Aliased);
        using (var dc = dv.RenderOpen()) dc.DrawImage(strip, new Rect(0, 0, pw, ph));
        var rtb = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv); rtb.Freeze();
        _bodyImg.Source = rtb;
        _bodyKeySkin = s; _bodyKeyW = pw; _bodyKeyH = ph;
    }

    /// <summary>Il Pet: una sola immagine, senza tagli né ripetizioni, a pixel interi del dispositivo.</summary>
    void ComposePet()
    {
        var s = S; var src = PetSource; double w = _layoutW, h = BodyH;
        if (w <= 0 || h <= 0) return;
        double k = Math.Max(0.5, Native.DpiScale(this));
        int pw = Math.Max(1, (int)Math.Round(w * k)), ph = Math.Max(1, (int)Math.Round(h * k));
        _bodyImg.Width = pw / k; _bodyImg.Height = ph / k;
        if (ReferenceEquals(_bodyKeySkin, s) && _bodyKeyW == pw && _bodyKeyH == ph) return;
        var dv = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
        RenderOptions.SetEdgeMode(dv, EdgeMode.Aliased);
        using (var dc = dv.RenderOpen()) dc.DrawImage(src, new Rect(0, 0, pw, ph));
        var rtb = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv); rtb.Freeze();
        _bodyImg.Source = rtb;
        _bodyKeySkin = s; _bodyKeyW = pw; _bodyKeyH = ph;
    }

    static BitmapSource ToPbgra(ImageSource src)
    {
        var b = (BitmapSource)src;
        if (b.Format == PixelFormats.Pbgra32) return b;
        var c = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); c.Freeze(); return c;
    }

    void ApplyImages()
    {
        var s = S; _appliedSkin = s;
        _bodyKeySkin = null; // la bitmap del corpo va ricomposta
        _dotsKey = "";       // i pallini vanno ricostruiti
        AllowDrop = _inner.AllowDrop = !Pet; // il Pet non accetta elementi
        _btnLeft.Source = s.ScrollLeftImage; _btnRight.Source = s.ScrollRightImage; _btnAdd.Source = s.AddImage;
        _btnLeft.Width = s.ScrollLeftSize.Width; _btnLeft.Height = s.ScrollLeftSize.Height;
        _btnRight.Width = s.ScrollRightSize.Width; _btnRight.Height = s.ScrollRightSize.Height;
        _btnAdd.Width = s.AddSize.Width; _btnAdd.Height = s.AddSize.Height;
        var sd = s.Def.Search;
        _searchBg.Source = s.SearchFieldImage; _searchBg.Width = s.SearchFieldSize.Width; _searchBg.Height = s.SearchFieldSize.Height;
        _searchX.Source = s.SearchClearImage; _searchX.Width = s.SearchClearSize.Width; _searchX.Height = s.SearchClearSize.Height;
        double k = s.Scale;
        bool hasField = s.SearchFieldImage != null && s.SearchFieldSize.Width >= 1 && s.SearchFieldSize.Height >= 1;
        _search.Width = hasField ? Math.Max(10, s.SearchFieldSize.Width - (sd.PaddingLeft + sd.PaddingRight) * k) : 10;
        _search.Height = hasField ? s.SearchFieldSize.Height : 20;
        var font = new FontFamily(s.Item.FontFamily);
        var ink = ColorHelper.Solid(string.IsNullOrWhiteSpace(sd.TextColor) ? s.Item.TextColor : sd.TextColor, Colors.Black);
        _search.FontFamily = font; _search.FontSize = Math.Max(6, sd.FontSize); _search.Foreground = ink; _search.CaretBrush = ink;
        _search.SelectionBrush = Accent(0x90);
        _searchHint.Width = _search.Width; _searchHint.Height = _search.Height;
        _searchHint.FontFamily = font; _searchHint.FontSize = _search.FontSize; _searchHint.Foreground = Alpha(0x88, s.Item.TextColor);
        _searchHint.Text = Loc.T("bar.search"); _searchHint.FontStyle = FontStyles.Italic; 
        // centrata in verticale come il testo del campo (niente LineHeight: spingeva la scritta in basso)
        _searchHint.LineHeight = double.NaN; _searchHint.LineStackingStrategy = LineStackingStrategy.MaxHeight;
        _searchHint.Padding = new Thickness(0, Math.Max(0, (_search.Height - font.LineSpacing * _searchHint.FontSize) / 2), 0, 0);
        UpdateSearchVisibility();
    }

    // ------------------------------------------------------------ apertura / chiusura

    public void OpenBar()
    {
        if (IsOpen) return;
        if (!_built) { ApplyImages(); _built = true; }
        IsOpen = true;
        LaunchService.InvalidateExistence();   // a ogni apertura si ricontrolla se i bersagli esistono ancora
        UpdateSide();
        BuildStrip();
        double w = ComputeLayout();
        _revealing = true; _clip.Margin = CutMargin(); _clip.Width = 0;
        Reposition();
        Show();
        Reposition();
        _app.RaiseHeads();
        int id = ++_animId;
        // effetto slide: l'area visibile parte dal centro della testa (in asse) e si apre verso l'altro lato
        Animate(0, _visW, 260, EasingMode.EaseOut, () => { if (id == _animId) { ClearAnimation(); UpdateScrollButtons(); } });
        _btnAdd.Visibility = Pet ? Visibility.Collapsed : Visibility.Visible;
        UpdateSearchVisibility();
    }

    /// <summary>Lampeggio dell'intera finestra della barra (stessa animazione della testa).</summary>
    public void Flash()
    {
        var an = new DoubleAnimation(1, 0.1, TimeSpan.FromMilliseconds(220)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(5) };
        an.Completed += (_, _) => { BeginAnimation(OpacityProperty, null); Opacity = 1; };
        BeginAnimation(OpacityProperty, an);
    }

    public void CloseBar()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _selected.Clear();
        _scrollTimer.Stop(); StopAnim();
        _btnLeft.Visibility = _btnRight.Visibility = _btnAdd.Visibility = Visibility.Collapsed;
        _handleDrag = false; _handleZone.Visibility = _handle.Visibility = Visibility.Collapsed; _handle.Opacity = 0;
        ResetSearch(); UpdateSearchVisibility();
        int id = ++_animId;
        _revealing = true; _clip.Margin = CutMargin();
        Animate(Math.Min(_clip.ActualWidth, _visW), 0, 200, EasingMode.EaseIn, () => { if (id == _animId) { ClearAnimation(); _clip.Width = 0; Hide(); } });
    }

    void Animate(double from, double to, int ms, EasingMode mode, Action done)
    {
        var an = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = mode } };
        an.Completed += (_, _) => done();
        _clip.BeginAnimation(WidthProperty, an); // SOLO larghezza: nessuna animazione di opacità
    }

    /// <summary>Margine del ritaglio solo durante lo slide: l'area visibile parte dal centro della testa.</summary>
    Thickness CutMargin() => _left ? new Thickness(0, _extraTop, _layoutW - _headC, 0) : new Thickness(_headC, _extraTop, 0, 0);

    double _headC, _visW; // x del centro della testa nel corpo; larghezza dell'area visibile (dal centro della testa verso l'altro lato)
    bool _revealing;

    void ClearAnimation()
    {
        _clip.BeginAnimation(WidthProperty, null);
        _revealing = false; _clip.Width = double.NaN; _clip.Margin = new Thickness(0, _extraTop, 0, 0); // a barra aperta nessun ritaglio
    }

    /// <summary>Ricostruisce il contenuto (dopo modifiche a elementi, lingua o skin).</summary>
    public void Rebuild()
    {
        if (!IsOpen) return;
        if (!SearchOn && (_filter.Length > 0 || _search.Text.Length > 0)) { _suppressSearch = true; _search.Text = ""; _suppressSearch = false; _filter = ""; }
        UpdateSearchVisibility();
        BuildStrip();
        ++_animId;
        ClearAnimation();
        ComputeLayout();
        Reposition();
        UpdateScrollButtons();
    }

    /// <summary>Decide il lato di apertura: icona nella metà destra del suo monitor = si apre a sinistra.</summary>
    void UpdateSide()
    {
        var r = _host.Anchor.PixelRect;
        if (r.IsEmpty) return;
        var wa = Native.WorkAreaPx(new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
        _host.RefreshDir(); // il verso (destra/sinistra/basso/alto) lo decide la posizione della testa; cambia anche la sua immagine
        if (_vert)
        {   // verticale: il riquadro logico ruota di ±90° (verso il basso: +90, verso l'alto: -90)
            _up = _host.Dir == SkinMode.Up;
            _left = false;
            _body.RenderTransform = Transform.Identity;
            _frame.LayoutTransform = new RotateTransform(_up ? -90 : 90);
        }
        else
        {
            _up = false;
            _left = _host.Dir == SkinMode.Left;
            // il corpo e gli ingressi si specchiano; il contenuto (icone, testo) no
            _body.RenderTransform = _left ? new ScaleTransform(-1, 1) : Transform.Identity;
            _frame.LayoutTransform = Transform.Identity;
        }
        _clip.HorizontalAlignment = _left ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        _inner.HorizontalAlignment = _left ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        if (!ReferenceEquals(_appliedSkin, S)) ApplyImages(); // cambio orientamento o verso: altre immagini
    }

    /// <summary>Chiamato quando si rilascia l'icona a barra aperta: ricalcola lato e posizione; se la barra non ci sta più, si chiude.</summary>
    public void AnchorMoved()
    {
        if (!IsOpen) return;
        UpdateSide();
        ++_animId; ClearAnimation();
        BuildStrip();
        ComputeLayout();
        if (!Pet && _rawMax < S.CapLeft + S.CapRight + 60) { CloseBar(); return; }
        Reposition();
    }

    // ---- scorrimento: come la barra di sistema (rotella = N "righe", freccia = 1 riga, tenuta premuta = ripete),
    // ma la "riga" è il modulo base (larghezza di un'icona o di una colonna) e ci si ferma sempre su un multiplo: mai icone tagliate.
    double _target, _animFrom, _wheelAcc;
    DateTime _animStart;
    bool _animating;
    const int AnimMs = 120;

    double Pitch => _snaps.Count > 1 ? (_snaps[^1] - _snaps[0]) / (_snaps.Count - 1) : 40;

    List<double> SnapPoints() =>
        _snaps.Where(x => x <= _scroll.ScrollableWidth + 0.5).Concat(new[] { 0.0, _scroll.ScrollableWidth }).Distinct().OrderBy(x => x).ToList();

    /// <summary>Scorre di <paramref name="modules"/> moduli (negativo = verso sinistra), con un'animazione breve.</summary>
    void ScrollBy(double modules)
    {
        double max = _scroll.ScrollableWidth;
        if (max <= 0.5 || modules == 0) return;
        double basis = _animating ? _target : _scroll.HorizontalOffset;
        var pts = SnapPoints();
        double desired = Math.Clamp(basis + modules * Pitch, 0, max);
        double t = pts.OrderBy(p => Math.Abs(p - desired)).First();
        if (Math.Abs(t - basis) < 0.5)
        {   // tanto vale spostarsi almeno di un modulo
            t = modules > 0 ? pts.FirstOrDefault(p => p > basis + 0.5, max) : pts.LastOrDefault(p => p < basis - 0.5, 0);
        }
        _target = t;
        _animFrom = _scroll.HorizontalOffset; _animStart = DateTime.UtcNow;
        if (!_animating) { _animating = true; CompositionTarget.Rendering += OnRender; }
    }

    /// <summary>Freccia: 0 = una pagina (le icone visibili; l'ultima diventa la prima), N = N icone.</summary>
    void Arrow(int dir)
    {
        int n = Math.Clamp(_app.Config.General.ArrowItems, 0, 50);
        if (n > 0) { ScrollBy(dir * n); return; }
        double max = _scroll.ScrollableWidth;
        if (max <= 0.5) return;
        double basis = _animating ? _target : _scroll.HorizontalOffset;
        if (_pageOffsets.Count > 1)
        {   // pagine esatte: da N in N icone, senza ripetere l'ultima
            int cur = CurrentPage(basis), nxt = Math.Clamp(cur + dir, 0, _pageOffsets.Count - 1);
            if (nxt == cur && Math.Abs(_pageOffsets[cur] - basis) < 0.5) return;
            if (nxt == cur) { GoPage(cur); return; }
            GoPage(nxt); return;
        }
        var pts = SnapPoints();
        double view = _scroll.ViewportWidth, overlap = Pitch;
        double t;
        if (dir > 0)
        {   // l'ultima icona (intera) visibile diventa la prima
            double want = basis + view - overlap;
            t = pts.Where(p => p <= want + 0.5 && p > basis + 0.5).DefaultIfEmpty(pts.FirstOrDefault(p => p > basis + 0.5, max)).Max();
        }
        else
        {   // la prima icona visibile diventa l'ultima
            double want = basis - view + overlap;
            t = pts.Where(p => p >= want - 0.5 && p < basis - 0.5).DefaultIfEmpty(pts.LastOrDefault(p => p < basis - 0.5, 0)).Min();
        }
        if (Math.Abs(t - basis) < 0.5) return;
        _target = Math.Clamp(t, 0, max);
        _animFrom = _scroll.HorizontalOffset; _animStart = DateTime.UtcNow;
        if (!_animating) { _animating = true; CompositionTarget.Rendering += OnRender; }
    }

    void AnimateTo(double t)
    {
        t = Math.Clamp(t, 0, _scroll.ScrollableWidth);
        double basis = _animating ? _target : _scroll.HorizontalOffset;
        if (Math.Abs(t - basis) < 0.5) return;
        _target = t;
        _animFrom = _scroll.HorizontalOffset; _animStart = DateTime.UtcNow;
        if (!_animating) { _animating = true; CompositionTarget.Rendering += OnRender; }
    }

    void GoPage(int i) { if (i >= 0 && i < _pageOffsets.Count) AnimateTo(_pageOffsets[i]); }

    /// <summary>La pagina più vicina alla posizione data (con la rotella si può stare tra due pagine).</summary>
    int CurrentPage(double offset)
    {
        int best = 0; double bd = double.MaxValue;
        for (int i = 0; i < _pageOffsets.Count; i++) { double d = Math.Abs(_pageOffsets[i] - offset); if (d < bd - 0.01) { bd = d; best = i; } }
        return best;
    }

    /// <summary>Inizi delle pagine: da N in N icone (N = quelle intere visibili); l'ultima pagina si ferma a fine corsa. Vuoto se non serve scorrere.</summary>
    List<double> BuildPages(double view, double max)
    {
        var res = new List<double>();
        if (max <= 0.5 || _snaps.Count < 2) return res;
        int n = Math.Max(1, _snaps.Count(x => x < view - 0.5));
        for (int i = 0; i < _snaps.Count; i += n)
        {
            double o = Math.Min(_snaps[i], max);
            if (res.Count == 0 || o > res[^1] + 0.5) res.Add(o);
            if (o >= max - 0.5) break;
        }
        return res.Count > 1 ? res : new List<double>();
    }

    /// <summary>Servono i pallini? Solo con lo scroll a pagine, se la skin li abilita e c'è più di una pagina.</summary>
    bool DotsWanted => !Pet && _app.Config.General.ArrowItems <= 0 && S.Def.Pages.Enabled && _pageOffsets.Count > 1;

    /// <summary>Numero di pallini mostrati e indice del primo (finestra scorrevole se le pagine sono più di maxDots).</summary>
    (int count, int first) DotWindow(int cur)
    {
        int n = Math.Min(_pageOffsets.Count, S.Def.Pages.MaxDots);
        return (n, Math.Clamp(cur - n / 2, 0, _pageOffsets.Count - n));
    }

    Size DotsSize()
    {
        var s = S; int n = DotWindow(0).count;
        double cw = Math.Max(s.PageOnSize.Width, s.PageOffSize.Width), ch = Math.Max(s.PageOnSize.Height, s.PageOffSize.Height);
        return new Size(n * cw + (n - 1) * s.Def.Pages.Spacing * s.Scale, ch);
    }

    /// <summary>Ricostruisce i pallini solo quando cambiano pagina corrente, numero o skin.</summary>
    void UpdateDots()
    {
        if (!(IsOpen && !_revealing && DotsWanted)) { _dots.Visibility = Visibility.Collapsed; return; }
        double basis = _animating ? _target : _scroll.HorizontalOffset;
        int cur = CurrentPage(basis);
        var (n, first) = DotWindow(cur);
        string key = $"{S.Id}|{_vert}|{_pageOffsets.Count}|{cur}|{first}|{n}";
        _dots.Visibility = Visibility.Visible;
        if (key == _dotsKey) return;
        _dotsKey = key;
        var s = S; double gap = s.Def.Pages.Spacing * s.Scale;
        double cw = Math.Max(s.PageOnSize.Width, s.PageOffSize.Width), ch = Math.Max(s.PageOnSize.Height, s.PageOffSize.Height);
        var accent = ColorHelper.Solid(s.Item.Accent, Colors.Gray);
        _dots.Children.Clear();
        for (int i = first; i < first + n; i++)
        {
            bool on = i == cur; int page = i;
            var sz = on ? s.PageOnSize : s.PageOffSize; var src = on ? s.PageOnImage : s.PageOffImage ?? s.PageOnImage;
            double alpha = !on && s.PageOffImage == null && s.PageOnImage != null ? Skin.PageOffAlpha : 1;
            FrameworkElement dot;
            if (src != null) { var im = new Image { Source = src, Width = sz.Width, Height = sz.Height, Stretch = Stretch.Fill, Opacity = alpha }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); dot = im; }
            else dot = new Ellipse { Width = sz.Width, Height = sz.Height, Fill = on ? accent : null, Stroke = accent, StrokeThickness = Math.Max(1, sz.Width / 8) };
            // ogni pallino sta in una cella grande come il maggiore dei due, centrato: così il passo non cambia al cambio di pagina
            var cell = new Grid { Width = cw, Height = ch, Background = Brushes.Transparent, Cursor = Cursors.Hand, Margin = new Thickness(0, 0, i < first + n - 1 ? gap : 0, 0) };
            dot.HorizontalAlignment = HorizontalAlignment.Center; dot.VerticalAlignment = VerticalAlignment.Center;
            dot.RenderTransformOrigin = new Point(0.5, 0.5);
            var zoom = new ScaleTransform(1, 1); dot.RenderTransform = zoom;
            void Grow(double to) { var an = new DoubleAnimation(to, TimeSpan.FromMilliseconds(120)) { EasingFunction = new QuadraticEase() }; zoom.BeginAnimation(ScaleTransform.ScaleXProperty, an); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, an); }
            cell.MouseEnter += (_, _) => Grow(DotHoverScale);
            cell.MouseLeave += (_, _) => Grow(1);
            cell.Children.Add(dot);
            cell.MouseLeftButtonUp += (_, e) => { GoPage(page); e.Handled = true; };
            _dots.Children.Add(cell);
        }
    }

    void OnRender(object? s, EventArgs e)
    {
        double k = Math.Min(1, (DateTime.UtcNow - _animStart).TotalMilliseconds / AnimMs);
        double eased = 1 - Math.Pow(1 - k, 3); // rallenta alla fine
        _scroll.ScrollToHorizontalOffset(_animFrom + (_target - _animFrom) * eased);
        if (k >= 1) StopAnim();
    }

    void StopAnim()
    {
        if (!_animating) return;
        _animating = false; CompositionTarget.Rendering -= OnRender;
    }

    /// <summary>Rotella: righe di sistema (di solito 3) per tacca, accumulate per i touchpad; ogni riga = un modulo.</summary>
    void Wheel(int delta)
    {
        int lines = _app.Config.General.WheelLines > 0 ? Math.Min(_app.Config.General.WheelLines, 20) : Math.Max(1, SystemParameters.WheelScrollLines);
        _wheelAcc += -delta / 120.0 * lines;
        double m = Math.Truncate(_wheelAcc);
        if (m == 0) return;
        _wheelAcc -= m;
        ScrollBy(m);
    }

    /// <summary>Le frecce compaiono solo a barra aperta e solo se c'è davvero da scorrere; si attenuano a fine corsa.</summary>
    void UpdateScrollButtons()
    {
        bool need = IsOpen && _scroll.ScrollableWidth > 0.5 && !_revealing;
        var v = need ? Visibility.Visible : Visibility.Collapsed;
        _btnLeft.Visibility = _btnRight.Visibility = v;
        UpdateDots();
        if (!need) return;
        _btnLeft.Opacity = _scroll.HorizontalOffset > 0.5 ? 1 : 0.35;
        _btnRight.Opacity = _scroll.HorizontalOffset < _scroll.ScrollableWidth - 0.5 ? 1 : 0.35;
    }

    /// <summary>Misura il contenuto e dimensiona corpo e finestra. Ritorna la larghezza del corpo.</summary>
    double ComputeLayout()
    {
        if (Pet) return ComputePetLayout();
        var s = S; double k = s.Scale;
        _strip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double contentW = _strip.DesiredSize.Width;
        double inL = _left ? s.InsetRight : s.InsetLeft, inR = _left ? s.InsetLeft : s.InsetRight;
        double headExtra = (M.Type == "folders" ? s.Def.Folders.PaddingLeft : s.Def.Files.PaddingLeft) * s.BodyK; // spazio in più dalla parte della testa
        if (_left) inR += headExtra; else inL += headExtra;
        // punti di scatto: l'inizio di ogni elemento marcato (icona o colonna)
        _snaps = new List<double>();
        double acc = 0;
        foreach (UIElement c in _strip.Children)
        {
            if (c is FrameworkElement fe && fe.Uid == "snap") _snaps.Add(acc);
            acc += c.DesiredSize.Width;
        }
        double wanted = Math.Max(s.CapLeft + s.CapRight, inL + contentW + inR);

        // spazio disponibile sul monitor dell'icona (calcolato in pixel): oltre il bordo si scorre
        var ar = _host.Anchor.PixelRect;
        double dk = Math.Max(0.5, Native.DpiScale(_host.Anchor));
        double min = s.CapLeft + s.CapRight + 60;
        if (!ar.IsEmpty)
        {
            var wa = Native.WorkAreaPx(new Point(ar.X + ar.Width / 2, ar.Y + ar.Height / 2));
            if (_vert) _rawMax = (_up ? (ar.Bottom - s.Along * dk - wa.Top) : (wa.Bottom - (ar.Y + s.Along * dk))) / dk - 4;
            else _rawMax = (_left ? (ar.Right - s.OffsetXLeft * dk - wa.Left) : (wa.Right - (ar.X + s.OffsetX * dk))) / dk - 4;
        }
        else _rawMax = 6000;
        double limit = Math.Max(min, _rawMax), w;
        if (wanted <= limit) w = wanted;
        else
        {   // non ci sta tutto: la finestra mostra un numero intero di icone (mai tagliate a metà)
            double avail = limit - inL - inR, v = _snaps.Where(x => x > 0 && x <= avail + 0.5).DefaultIfEmpty(avail).Max();
            w = Math.Max(s.CapLeft + s.CapRight, inL + v + inR);
        }
        { double kd = Math.Max(0.5, Native.DpiScale(this)); w = Math.Ceiling(w * kd - 1e-6) / kd; } // larghezza a pixel interi del dispositivo
        _layoutW = w;
        {   double pv = w - inL - inR; _pageOffsets = BuildPages(pv, Math.Max(0, contentW - pv)); _dotsKey = ""; }
        {   // asse della testa: distanza del suo centro dal bordo del corpo dalla parte della testa (l'area visibile parte da lì)
            double hd = 0; var har = _host.Anchor.PixelRect;
            if (!har.IsEmpty)
            {
                double hka = Math.Max(0.5, Native.DpiScale(_host.Anchor)), hkb = Math.Max(0.5, Native.DpiScale(this));
                double hhalf = (_vert ? har.Height : har.Width) / 2, hoff = _vert ? s.Along : (_left ? s.OffsetXLeft : s.OffsetX);
                hd = Math.Clamp((hhalf - hoff * hka) / hkb, 0, w);
            }
            _headC = _left ? w - hd : hd;
        }

        // margini della finestra per i pulsanti grafici (frecce sopra, "+" sotto...)
        var sc = s.Def.Scroll; var ad = s.Def.Add;
        double refX = (_left ? inR : inL) + _firstCenter; // dal bordo del corpo dalla parte della testa
        var rects = new List<Rect>
        {
            new(refX + sc.Left.X * s.BodyK, s.ButtonY(sc.Left.Y, s.ScrollLeftSize.Height), s.ScrollLeftSize.Width, s.ScrollLeftSize.Height),
            new(refX + sc.Right.X * s.BodyK, s.ButtonY(sc.Right.Y, s.ScrollRightSize.Height), s.ScrollRightSize.Width, s.ScrollRightSize.Height),
            new(refX + ad.X * s.BodyK, s.ButtonY(ad.Y, s.AddSize.Height), s.AddSize.Width, s.AddSize.Height),
        };
        bool search = SearchOn;
        if (search)
        {
            // in verticale il riquadro ruota ma campo e X restano dritti: nel riquadro logico occupano lo spazio ruotato (larghezza e altezza scambiate)
            Size fs = s.SearchFieldSize, cs = s.SearchClearSize;
            rects.Add(new(refX + s.Def.Search.Field.X * s.BodyK, s.ButtonY(s.Def.Search.Field.Y, fs.Height), _vert ? fs.Height : fs.Width, _vert ? fs.Width : fs.Height));
            rects.Add(new(refX + s.Def.Search.Clear.X * s.BodyK, s.ButtonY(s.Def.Search.Clear.Y, cs.Height), _vert ? cs.Height : cs.Width, _vert ? cs.Width : cs.Height));
        }
        bool dots = DotsWanted; Size dsz = dots ? DotsSize() : default;
        if (dots) rects.Add(new(refX + s.Def.Pages.X * s.BodyK, s.ButtonY(s.Def.Pages.Y, dsz.Height), dsz.Width, dsz.Height));
        int di = rects.Count - 1; // (dopo la ricerca: gli indici 3 e 4 restano del campo e della X)
        double top = Math.Min(0, rects.Min(r => r.Top)), bottom = Math.Max(s.BodyH, rects.Max(r => r.Bottom));
        _extraTop = -top;
        _winW = Math.Max(w, rects.Max(r => r.Right));
        _winH = bottom - top;

        _inner.Width = w; _inner.Height = s.BodyH;
        _body.Width = w; _body.Height = s.BodyH;
        ComposeBody();
        _scroll.Margin = new Thickness(inL, s.InsetTop, inR, s.InsetBottom);
        _visW = _left ? _headC : w - _headC;
        _clip.Margin = new Thickness(0, _extraTop, 0, 0);
        _clip.HorizontalAlignment = _left ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        _overlay.Width = _winW; _overlay.Height = _winH;
        _frame.Width = _winW; _frame.Height = _winH;
        // in verticale il riquadro è ruotato di 90°: la finestra ha le misure scambiate
        Width = _vert ? _winH : _winW; Height = _vert ? _winW : _winH;

        // posizione dei pulsanti: misurata dal bordo del corpo dalla parte della testa, specchiata se si apre a sinistra
        double bx0 = Math.Min(rects[0].Left, rects[1].Left), bx1 = Math.Max(rects[0].Right, rects[1].Right);
        double blockLeft = _left ? _winW - bx1 : bx0;
        void Put(UIElement el, Rect r, double x) { Canvas.SetLeft(el, x); Canvas.SetTop(el, _extraTop + r.Top); }
        bool own = _left && s.Def.OwnArrowPositions; // posizioni proprie del verso: ogni freccia si specchia da sola
        Put(_btnLeft, rects[0], own ? _winW - rects[0].Right : blockLeft + (rects[0].Left - bx0));
        Put(_btnRight, rects[1], own ? _winW - rects[1].Right : blockLeft + (rects[1].Left - bx0));
        Put(_btnAdd, rects[2], _left ? _winW - rects[2].Right : rects[2].Left);
        if (dots) Put(_dots, rects[di], _left ? _winW - rects[di].Right : rects[di].Left);
        if (search)
        {
            double pl = s.Def.Search.PaddingLeft * k, pr = s.Def.Search.PaddingRight * k;
            Size fs = s.SearchFieldSize, cs = s.SearchClearSize;
            if (_vert)
            {   // campo e X al centro del loro spazio e controruotati: il riquadro ruota di ±90°, loro restano dritti (testo orizzontale)
                double fl = rects[3].Left + rects[3].Width / 2 - fs.Width / 2, ft = _extraTop + rects[3].Top + rects[3].Height / 2 - fs.Height / 2;
                Canvas.SetLeft(_searchBg, fl); Canvas.SetTop(_searchBg, ft);
                Canvas.SetLeft(_search, fl + pl); Canvas.SetTop(_search, ft);
                Canvas.SetLeft(_searchHint, fl + pl); Canvas.SetTop(_searchHint, ft);
                Canvas.SetLeft(_searchX, rects[4].Left + rects[4].Width / 2 - cs.Width / 2); Canvas.SetTop(_searchX, _extraTop + rects[4].Top + rects[4].Height / 2 - cs.Height / 2);
                _searchBg.RenderTransformOrigin = _searchX.RenderTransformOrigin = new Point(0.5, 0.5);
                _searchBg.RenderTransform = _searchX.RenderTransform = new RotateTransform(UprightAngle);
                // il testo ruota attorno al centro del campo, non attorno a se stesso
                _search.RenderTransformOrigin = _searchHint.RenderTransformOrigin = new Point(0, 0);
                _search.RenderTransform = _searchHint.RenderTransform = new RotateTransform(UprightAngle, fs.Width / 2 - pl, fs.Height / 2);
            }
            else
            {
                foreach (UIElement el in new UIElement[] { _searchBg, _search, _searchHint, _searchX }) el.RenderTransform = Transform.Identity;
                double fx = _left ? _winW - rects[3].Right : rects[3].Left;
                Put(_searchBg, rects[3], fx);
                Put(_search, rects[3], fx + (_left ? pr : pl));   // a sinistra il campo è specchiato: lo spazio della X sta dalla parte opposta
                Put(_searchHint, rects[3], fx + (_left ? pr : pl));
                Put(_searchX, rects[4], _left ? _winW - rects[4].Right : rects[4].Left);
            }
        }
        UpdateDots();
        return w;
    }

    /// <summary>Layout del Pet: la finestra è grande quanto l'immagine (nessun margine per pulsanti), la larghezza non dipende dai contenuti.</summary>
    double ComputePetLayout()
    {
        var s = S; bool hnd = PetHandle;
        double kd = Math.Max(0.5, Native.DpiScale(this));
        double w, hw = 0, h = BodyH; // la maniglia sta dentro l'area del corpo: la finestra non si allarga
        if (hnd)
        {   // corpo vero, lunghezza scelta a mano con la maniglia (ricordata nel config)
            double min = Math.Max(2 * HandleW, s.CapLeft + s.CapRight), max = Math.Max(min, PetRawMax());
            w = M.PetLength > 0 ? M.PetLength : s.BodyImage.PixelWidth * s.BodyK;
            w = Math.Clamp(w, min, max);
        }
        else w = PetSource.PixelWidth * s.BodyK;
        w = Math.Ceiling(w * kd - 1e-6) / kd;
        _snaps = new List<double>(); _rawMax = 6000; _layoutW = w; _headC = _left ? w : 0; _visW = w; _extraTop = 0; _winW = w + hw; _winH = h;
        _inner.Width = w; _inner.Height = h;
        _body.Width = w; _body.Height = h;
        ComposeBody();
        _scroll.Margin = new Thickness(0);
        _clip.Margin = new Thickness(0);
        _clip.HorizontalAlignment = _left ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        _overlay.Width = _winW; _overlay.Height = h;
        _frame.Width = _winW; _frame.Height = h;
        Width = _vert ? h : _winW; Height = _vert ? _winW : h;
        _frame.Background = hnd ? _handleZone.Background : null; // tutta la finestra (anche i vuoti attorno ai piedi) fa parte dell'area di hover
        _handleZone.Visibility = _handle.Visibility = hnd && IsOpen ? Visibility.Visible : Visibility.Collapsed;
        if (hnd)
        {
            _handle.Height = Math.Min(Math.Max(24, h - 8), 80);
            _handleZone.Width = HandleW; _handleZone.Height = h;
            double tr = Math.Min(TrailingGap(), w * 0.5); // il fondo visibile del corpo
            // sovrapposta al corpo, appena dentro il fondo visibile (sopra i piedi)
            Canvas.SetLeft(_handleZone, Math.Clamp(_left ? tr : w - tr - HandleW, 0, Math.Max(0, w - HandleW))); Canvas.SetTop(_handleZone, 0);
            _handle.Cursor = _vert ? Cursors.SizeNS : Cursors.SizeWE;
        }
        return w;
    }

    /// <summary>Spazio (DIP) a disposizione del Pet dalla testa fino al bordo del monitor, come per le barre normali.</summary>
    double PetRawMax()
    {
        var s = S; var ar = _host.Anchor.PixelRect;
        if (ar.IsEmpty) return 6000;
        double dk = Math.Max(0.5, Native.DpiScale(_host.Anchor));
        var wa = Native.WorkAreaPx(new Point(ar.X + ar.Width / 2, ar.Y + ar.Height / 2));
        if (_vert) return (_up ? (ar.Bottom - s.Along * dk - wa.Top) : (wa.Bottom - (ar.Y + s.Along * dk))) / dk - 4;
        return (_left ? (ar.Right - s.OffsetXLeft * dk - wa.Left) : (wa.Right - (ar.X + s.OffsetX * dk))) / dk - 4;
    }

    /// <summary>Maniglia del Pet: compare al passaggio del mouse oltre la fine del corpo; trascinandola il corpo si allunga o si accorcia (e la lunghezza resta).</summary>
    void SetupPetHandle()
    {
        _handleZone.Child = _handle; _handle.HorizontalAlignment = HorizontalAlignment.Center; _handle.VerticalAlignment = VerticalAlignment.Center;
        _overlay.Children.Add(_handleZone);
        MouseEnter += (_, _) => { if (PetHandle) _handle.Opacity = 1; };
        MouseLeave += (_, _) => { if (!_handleDrag) _handle.Opacity = 0; };
        Point start = default; double startW = 0;
        _handle.MouseLeftButtonDown += (_, e) =>
        {
            if (!PetHandle || !IsOpen) return;
            _handleDrag = true; start = PointToScreen(e.GetPosition(this)); startW = _layoutW;
            _handle.CaptureMouse(); e.Handled = true;
        };
        _handle.MouseMove += (_, e) =>
        {
            if (!_handleDrag) return;
            var cur = PointToScreen(e.GetPosition(this)); double kb = Math.Max(0.5, Native.DpiScale(this));
            double d = _vert ? cur.Y - start.Y : cur.X - start.X;           // pixel fisici lungo l'asse della barra
            if (_left || _up) d = -d;                                        // verso sinistra / alto la coda sta dalla parte opposta
            M.PetLength = startW + d / kb;
            ComputePetLayout(); Reposition();
            M.PetLength = _layoutW;                                          // il valore già limitato a minimo, massimo e pixel interi
        };
        void End() { if (!_handleDrag) return; _handleDrag = false; _handle.ReleaseMouseCapture(); if (!IsMouseOver) _handle.Opacity = 0; _app.ConfigService.RequestSave(); }
        _handle.MouseLeftButtonUp += (_, e) => { End(); e.Handled = true; };
        _handle.LostMouseCapture += (_, _) => End();
    }

    /// <summary>Allinea la barra all'icona (che comanda): tutto in pixel fisici, così non c'è scarto tra monitor con DPI diversi.</summary>
    public void Reposition()
    {
        if (!IsOpen) return;
        var ar = _host.Anchor.PixelRect;
        if (ar.IsEmpty || _layoutW <= 0) return;
        double ka = Math.Max(0.5, Native.DpiScale(_host.Anchor)), kb = Math.Max(0.5, Native.DpiScale(this));
        if (_vert) { RepositionVertical(ar, ka, kb); return; }
        double wPx = _winW * kb, hPx = _winH * kb;
        double x = _left ? ar.Right - S.OffsetXLeft * ka - wPx : ar.X + S.OffsetX * ka;
        double y = ar.Y + (_left ? S.OffsetYLeft : S.OffsetY) * ka - _extraTop * kb;
        // il corpo scende un po' sotto la testa: non deve finire sotto la barra delle applicazioni
        var wa = Native.WorkAreaPx(new Point(ar.X + ar.Width / 2, ar.Y + ar.Height / 2));
        y = Math.Min(y, wa.Bottom - hPx);
        if (!Native.SetBoundsPx(this, x, y, wPx, hPx)) { Left = x / ka; Top = y / ka; }
        DebugLog("H", ar, ka, kb, x, y, wPx, hPx, wa);
    }

    /// <summary>Verticale: verso il basso la testa è in alto e il corpo parte da sotto il suo bordo alto; verso l'alto il contrario.</summary>
    void RepositionVertical(Rect ar, double ka, double kb)
    {
        var s = S; double T = BodyH;
        double wPx = _winH * kb, hPx = _winW * kb;   // finestra ruotata: larghezza = spessore, altezza = lunghezza
        double? across = s.Across;
        double bodyLeft = across != null ? ar.X + across.Value * ka : ar.X + (ar.Width - T * ka) / 2;
        double x, y;
        if (!_up)
        {   // rotazione oraria: "sopra il corpo" (y negativa) finisce a destra
            x = bodyLeft - (_winH - _extraTop - T) * kb;
            y = ar.Y + s.Along * ka;
        }
        else
        {   // rotazione antioraria: "sopra il corpo" finisce a sinistra, la coda sale
            x = bodyLeft - _extraTop * kb;
            y = ar.Bottom - s.Along * ka - hPx;
        }
        var wa = Native.WorkAreaPx(new Point(ar.X + ar.Width / 2, ar.Y + ar.Height / 2));
        x = Math.Clamp(x, wa.Left, Math.Max(wa.Left, wa.Right - wPx));
        if (!_up) y = Math.Min(y, wa.Bottom - hPx);
        if (!Native.SetBoundsPx(this, x, y, wPx, hPx)) { Left = x / ka; Top = y / ka; }
        DebugLog("V", ar, ka, kb, x, y, wPx, hPx, wa);
    }

    /// <summary>Diagnostica: se esiste il file %TEMP%\meowly_debug.txt, ogni posizionamento della barra scrive una riga in %TEMP%\meowly_bar.log.</summary>
    void DebugLog(string kind, Rect ar, double ka, double kb, double x, double y, double wPx, double hPx, Rect wa)
    {
        try
        {
            var tmp = System.IO.Path.GetTempPath();
            if (!System.IO.File.Exists(System.IO.Path.Combine(tmp, "meowly_debug.txt"))) return;
            var s = S; var real = Native.GetRectPx(this);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            string line = string.Format(c, "{0:HH:mm:ss.fff} {1} {2} skin={3} dir={4} pet={5} scale={6} bodyK={7} along={8:0.##} across={9:0.##} offX={10:0.##} offY={11:0.##} headW={12:0.##} headH={13:0.##} bodyH={14:0.##} winW={15:0.##} winH={16:0.##} extraTop={17:0.##} anchorPx=({18:0.#},{19:0.#},{20:0.#},{21:0.#}) ka={22} kb={23} wantedPx=({24:0.#},{25:0.#},{26:0.#},{27:0.#}) realPx=({28:0.#},{29:0.#},{30:0.#},{31:0.#}) work=({32:0.#},{33:0.#},{34:0.#},{35:0.#}){36}",
                DateTime.Now, kind, M.Name, M.Skin, _host.Dir, Pet, s.Scale, s.BodyK, s.Along, s.Across, s.OffsetX, s.OffsetY, s.HeadW, s.HeadH, s.BodyH, _winW, _winH, _extraTop,
                ar.X, ar.Y, ar.Width, ar.Height, ka, kb, x, y, wPx, hPx, real.X, real.Y, real.Width, real.Height, wa.X, wa.Y, wa.Width, wa.Height, Environment.NewLine);
            System.IO.File.AppendAllText(System.IO.Path.Combine(tmp, "meowly_bar.log"), line);
        }
        catch { /* solo diagnostica */ }
    }

    // ------------------------------------------------------------ contenuto

    /// <summary>Gli elementi da mostrare: quelli del launcher, dove "contents" è sostituito dal contenuto di primo livello della cartella.</summary>
    List<LauncherItemModel> BuildDisplay()
    {
        var list = new List<LauncherItemModel>();
        foreach (var it in Items)
        {
            if (it.Kind != "contents") { list.Add(it); continue; }
            try
            {
                var dir = Environment.ExpandEnvironmentVariables(it.TargetPath);
                if (!Directory.Exists(dir)) continue;
                var exts = (it.ExcludeExt ?? "").Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim().ToLowerInvariant()).Select(x => x.StartsWith(".") ? x : "." + x).ToHashSet();
                var pats = (it.ExcludeNames ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim()).Where(x => x.Length > 0)
                    .Select(x => new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(x).Replace("\\*", ".*").Replace("\\?", ".") + "$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToList();
                bool IsDir(FileSystemInfo e) => (e.Attributes & FileAttributes.Directory) != 0;
                var q = new DirectoryInfo(dir).EnumerateFileSystemInfos()
                    .Where(e => it.ShowHidden || (e.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0)
                    .Where(e => IsDir(e) || !exts.Contains(e.Extension.ToLowerInvariant()))
                    .Where(e => !pats.Any(p => p.IsMatch(e.Name)));
                var ordered = q.OrderByDescending(IsDir);
                IEnumerable<FileSystemInfo> entries = (it.Sort switch
                {
                    "date" => ordered.ThenByDescending(e => e.LastWriteTime),
                    "type" => ordered.ThenBy(e => e.Extension, StringComparer.CurrentCultureIgnoreCase).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase),
                    _ => ordered.ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase),
                }).Take(400);
                foreach (var e in entries)
                {
                    var v = LaunchService.FromPath(e.FullName);
                    if (v.Kind == "shortcut" || v.Kind == "exe") v.Label = System.IO.Path.GetFileNameWithoutExtension(e.Name);
                    v.Id = "v:" + e.FullName;
                    list.Add(v);
                }
            }
            catch { /* cartella non leggibile: si salta */ }
        }
        return list;
    }

    void BuildStrip()
    {
        _strip.Children.Clear();
        _tiles.Clear(); _idle = Brushes.Transparent;
        if (Pet) { _display = new List<LauncherItemModel>(); return; } // il Pet non ha elementi
        _display = BuildDisplay();
        if (_filter.Length > 0 && SearchOn)
            _display = _display.Where(i => i.Kind != "separator"
                && ((i.Label ?? "").Contains(_filter, StringComparison.CurrentCultureIgnoreCase)
                    || System.IO.Path.GetFileName(i.TargetPath ?? "").Contains(_filter, StringComparison.CurrentCultureIgnoreCase))).ToList();
        var valid = Items.Select(i => i.Id).ToHashSet();
        _selected.RemoveWhere(id => !valid.Contains(id));
        if (_display.Count == 0)
            _strip.Children.Add(new TextBlock
            {
                Text = _filter.Length > 0 && SearchOn ? Loc.T("bar.noResults") : Loc.T(M.Type == "folders" ? "bar.hintFolders" : "bar.hintFiles"), VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily(S.Item.FontFamily), FontSize = 12, Foreground = Alpha(0x99, S.Item.TextColor), MinWidth = 140,
                LayoutTransform = _vert ? new RotateTransform(UprightAngle) : Transform.Identity,
            });
        else if (M.Type == "folders")
        {
            // sfondo opzionale dietro ogni voce (skin: folders.background)
            var bg = S.Def.Folders.Background;
            if (bg.Enabled) { var c = ColorHelper.Parse(bg.Color, Colors.Black); _idle = new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(bg.Alpha * 255, 0, 255), c.R, c.G, c.B)); _idle.Freeze(); }
            BuildFolders();
        }
        else BuildFiles();
    }

    double Band => S.BandHeight;

    Brush Ink => ColorHelper.Solid(S.Item.TextColor, Colors.Black);
    static Brush Alpha(byte a, string hex)
    {
        var c = ColorHelper.Parse(hex, Colors.Black);
        var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); b.Freeze(); return b;
    }
    Brush _idle = Brushes.Transparent; // fondo di una voce a riposo (trasparente, o lo sfondo della skin nei launcher di cartelle)
    Brush Accent(byte a) => Alpha(a, S.Item.Accent);

    /// <summary>Icona dell'elemento; se il bersaglio non esiste più, in grigio e sbiadita.</summary>
    ImageSource? IconFor(LauncherItemModel it)
    {
        var ic = IconExtractorService.GetIcon(it);
        return ic != null && !IsVirtual(it) && !LaunchService.TargetExists(it) ? Imaging.Gray(ic) : ic;
    }

    string TipFor(LauncherItemModel it, out bool broken)
    {
        broken = !IsVirtual(it) && !LaunchService.TargetExists(it);
        var tip = string.IsNullOrWhiteSpace(it.Label) ? it.TargetPath : it.Label;
        if (broken) tip += "\n" + Loc.T("bar.brokenTip") + "\n" + it.TargetPath + "\n" + Loc.T("bar.brokenHint");
        return tip;
    }

    // ---- launcher di FILE: solo icone, il più grandi possibile
    void BuildFiles()
    {
        var f = S.Def.Files; double pad = f.Padding;
        double icon = Math.Max(12, (Band - 2 * pad) * Math.Clamp(f.IconPercent, 10, 100) / 100 * M.IconScale / 100);
        foreach (var it in _display)
        {
            if (it.Kind == "separator") { _strip.Children.Add(MakeSeparator(it, f.SeparatorWidth)); continue; }
            var img = new Image { Source = IconFor(it), Width = icon, Height = icon, Stretch = Stretch.Uniform,
                                  HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            if (f.Glow.Enabled && f.Glow.Size > 0)   // alone attorno all'icona (skin: files.glow)
                img.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = ColorHelper.Parse(f.Glow.Color, Colors.Black), BlurRadius = f.Glow.Size, ShadowDepth = 0, Opacity = f.Glow.Alpha };
            var tile = MakeTile(it, img, icon + 2 * pad, Band);
            tile.Margin = new Thickness(0, 0, M.Spacing, 0);
            tile.Uid = "snap"; // punto di scatto dello scorrimento
            if (_strip.Children.Count == 0) _firstCenter = (icon + 2 * pad) / 2;
            _strip.Children.Add(tile);
        }
    }

    /// <summary>Elemento separatore (launcher di file): spazio con una linea, trascinabile come le icone; si elimina dal menu.</summary>
    Border MakeSeparator(LauncherItemModel it, double width)
    {
        var sep = _vert ? S.Def.Separators.Horizontal : S.Def.Separators.Vertical; // in verticale la linea sullo schermo è orizzontale
        var host = new Grid();
        if (sep.Enabled)
            host.Children.Add(new Border { Width = Math.Max(0.5, sep.Thickness), Background = LineBrush(sep), HorizontalAlignment = HorizontalAlignment.Center,
                                           Margin = new Thickness(0, sep.Inset, 0, sep.Inset), IsHitTestVisible = false });
        var tile = new Border { Width = Math.Max(4, width), Height = Band, Background = Brushes.Transparent, Child = host, Margin = new Thickness(0, 0, M.Spacing, 0), Tag = Brushes.Transparent };
        Wire(tile, () => ItemsDragData(it), _ => { });
        tile.AllowDrop = true;
        HookDrop(tile, it);
        var m = new ContextMenu();
        m.Items.Add(Mi(Loc.T("menu.deleteSeparator"), () => { Items.Remove(it); _app.StructureChanged(_host); }));
        tile.ContextMenu = m;
        return tile;
    }

    // ---- launcher di CARTELLE: colonne da N righe, icona piccola + nome (troncato)
    void BuildFolders()
    {
        var f = S.Def.Folders; var sep = S.Def.Separators;
        int rows = Math.Max(1, f.Rows);
        double ts = f.TextScale, ss = f.SpaceScale;   // moltiplicatori di testo e spazi (1 = invariato)
        double rowGap = f.RowGap * ss, colGap = f.ColumnGap * ss;
        double rowH = Math.Max(10, (Band - rowGap * (rows - 1)) / rows);
        double icon = rowH * Math.Clamp(f.IconPercent, 20, 100) / 100;
        int cols = (_display.Count + rows - 1) / rows;
        for (int c = 0; c < cols; c++)
        {
            var col = new Grid { VerticalAlignment = VerticalAlignment.Center, Height = Band, Uid = "snap" };
            // righe: cella, [riga], cella, ...
            for (int r = 0; r < rows; r++)
            {
                if (r > 0) col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(rowGap) });
                col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(rowH) });
            }
            int count = Math.Min(rows, _display.Count - c * rows);
            for (int r = 0; r < count; r++)
            {
                var it = _display[c * rows + r];
                var img = new Image { Source = IconFor(it), Width = icon, Height = icon, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                var name = new TextBlock
                {
                    Text = it.Label, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
                    FontFamily = new FontFamily(S.Item.FontFamily), FontSize = f.FontSize * ts, FontWeight = f.Bold ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = Ink, MaxWidth = f.MaxNameWidth * ts, Margin = new Thickness(f.IconNameGap * ts, 0, 4 * ts, 0),
                };
                var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.Children.Add(img); sp.Children.Add(name);
                var tile = MakeTile(it, sp, double.NaN, rowH);
                tile.HorizontalAlignment = HorizontalAlignment.Stretch;
                Grid.SetRow(tile, r * 2);
                col.Children.Add(tile);
                // riga orizzontale tra due elementi consecutivi della stessa colonna (non se ce n'è uno solo)
                if (r > 0 && sep.Horizontal.Enabled)
                {
                    var line = new Border { Height = Math.Max(0.5, sep.Horizontal.Thickness * ss), Background = LineBrush(sep.Horizontal), VerticalAlignment = VerticalAlignment.Center,
                                            Margin = new Thickness(sep.Horizontal.Inset * ss, 0, sep.Horizontal.Inset * ss, 0), IsHitTestVisible = false };
                    Grid.SetRow(line, r * 2 - 1);
                    col.Children.Add(line);
                }
            }
            if (c == 0) _firstCenter = icon / 2;
            _strip.Children.Add(col);
            // riga verticale solo se c'è un'altra colonna dopo
            var gap = new Grid { Width = colGap, Height = Band, VerticalAlignment = VerticalAlignment.Center };
            if (c < cols - 1 && sep.Vertical.Enabled)
                gap.Children.Add(new Border { Width = Math.Max(0.5, sep.Vertical.Thickness * ss), Background = LineBrush(sep.Vertical), HorizontalAlignment = HorizontalAlignment.Center,
                                              Margin = new Thickness(0, sep.Vertical.Inset * ss, 0, sep.Vertical.Inset * ss), IsHitTestVisible = false });
            if (c < cols - 1) _strip.Children.Add(gap);
        }
    }

    static Brush LineBrush(SkinLine l)
    {
        var c = ColorHelper.Parse(l.Color, Colors.Black);
        var b = new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(l.Alpha * 255, 0, 255), c.R, c.G, c.B)); b.Freeze(); return b;
    }

    /// <summary>Riquadro cliccabile di un elemento (tooltip col nome intero, evidenziazione, selezione, trascinamento).</summary>
    Border MakeTile(LauncherItemModel it, UIElement content, double width, double height)
    {
        var tip = TipFor(it, out bool broken);
        var grid = new Grid(); grid.Children.Add(content);
        if (broken)   // marcatore «non trovato»: cerchio rosso con barra bianca (divieto) in basso a destra
        {
            var mark = new Grid { Width = 13, Height = 13, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
            mark.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Brushes.Crimson, Stroke = Brushes.White, StrokeThickness = 1 });
            mark.Children.Add(new System.Windows.Shapes.Rectangle { Width = 7, Height = 2, Fill = Brushes.White, RadiusX = 1, RadiusY = 1, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            grid.Children.Add(mark);
        }
        if (_vert) grid.LayoutTransform = new RotateTransform(UprightAngle); // il riquadro è ruotato: il contenuto si controruota e resta dritto
        var tile = new Border
        {
            Height = height, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent,
            Child = grid, ToolTip = new ToolTip { Content = tip, MaxWidth = 420 }, Tag = Brushes.Transparent,
        };
        if (!double.IsNaN(width)) tile.Width = width;
        ToolTipService.SetInitialShowDelay(tile, Math.Clamp(_app.Config.General.TooltipDelayMs, 0, 5000));
        tile.MouseEnter += (_, _) => tile.Background = Accent(0x38);
        tile.MouseLeave += (_, _) => tile.Background = (Brush)tile.Tag;
        _tiles[it.Id] = tile;
        SetBase(tile, _selected.Contains(it.Id) ? Accent(0x55) : _idle);
        Wire(tile, IsVirtual(it) ? null : () => ItemsDragData(it), mods => ItemClick(it, mods));
        tile.AllowDrop = true;
        HookDrop(tile, IsVirtual(it) ? null : it);
        tile.ContextMenu = ItemMenu(it);
        return tile;
    }

    static void SetBase(Border tile, Brush b) { tile.Tag = b; tile.Background = b; }

    // ------------------------------------------------------------ selezione multipla

    /// <summary>Clic semplice = avvia; Ctrl = aggiunge/toglie dalla selezione; Maiusc = seleziona l'intervallo.</summary>
    void ItemClick(LauncherItemModel it, ModifierKeys mods)
    {
        if (IsVirtual(it)) { LaunchItem(it); return; }
        if ((mods & ModifierKeys.Control) != 0)
        {
            if (!_selected.Remove(it.Id)) _selected.Add(it.Id);
            _lastClicked = it.Id;
            PaintSelection();
        }
        else if ((mods & ModifierKeys.Shift) != 0 && _lastClicked != null && _display.Any(x => x.Id == _lastClicked))
        {
            int a = _display.FindIndex(x => x.Id == _lastClicked), b = _display.IndexOf(it);
            for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) if (!IsVirtual(_display[i])) _selected.Add(_display[i].Id);
            PaintSelection();
        }
        else
        {
            if (_selected.Count > 0) { _selected.Clear(); PaintSelection(); }
            LaunchItem(it);
        }
    }

    void PaintSelection()
    {
        foreach (var (id, tile) in _tiles) SetBase(tile, _selected.Contains(id) ? Accent(0x55) : _idle);
    }

    /// <summary>Gli elementi da trascinare/gestire: tutta la selezione se contiene l'elemento, altrimenti solo lui.</summary>
    List<LauncherItemModel> Targets(LauncherItemModel it)
    {
        if (!_selected.Contains(it.Id)) return new() { it };
        return Items.Where(i => _selected.Contains(i.Id)).ToList();
    }

    DataObject ItemsDragData(LauncherItemModel it) =>
        new(FmtItems, string.Join(",", Targets(it).Select(i => i.Id)));

    // ------------------------------------------------------------ click / drag

    /// <summary>Distingue click da trascinamento (soglia 6 px) e avvia il drag interno (se <paramref name="data"/> non è null).</summary>
    static void Wire(Border tile, Func<DataObject>? data, Action<ModifierKeys> click)
    {
        Point start = default; bool down = false;
        tile.PreviewMouseLeftButtonDown += (_, e) => { start = e.GetPosition(null); down = true; };
        tile.MouseMove += (_, e) =>
        {
            if (!down || e.LeftButton != MouseButtonState.Pressed || data == null) return;
            var p = e.GetPosition(null);
            if (Math.Abs(p.X - start.X) + Math.Abs(p.Y - start.Y) < 6) return;
            down = false;
            DragDrop.DoDragDrop(tile, data(), DragDropEffects.Move);
        };
        tile.MouseLeftButtonUp += (_, _) => { if (down) { down = false; click(Keyboard.Modifiers); } };
        tile.MouseLeave += (_, _) => down = false;
    }

    void HookDrop(FrameworkElement el, LauncherItemModel? before)
    {
        el.DragOver += (_, e) => { SetEffects(e); e.Handled = true; };
        el.Drop += (_, e) => { OnDrop(e, before); e.Handled = true; };
    }

    /// <summary>Un launcher di file accetta solo file; uno di cartelle solo cartelle.</summary>
    bool Accepts(string path) => M.Type == "pet" ? false : M.Type == "folders" ? Directory.Exists(path) : File.Exists(path);

    void SetEffects(DragEventArgs e)
    {
        if (e.Data.GetDataPresent(FmtItems)) e.Effects = DragDropEffects.Move;
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] fs && fs.Any(Accepts)) e.Effects = DragDropEffects.Copy;
        else e.Effects = DragDropEffects.None;
    }

    void OnDrop(DragEventArgs e, LauncherItemModel? before)
    {
        if (e.Data.GetDataPresent(FmtItems))
        {
            var ids = ((string)e.Data.GetData(FmtItems)).Split(',').ToHashSet();
            var moved = Items.Where(i => ids.Contains(i.Id)).ToList();
            if (moved.Count == 0 || (before != null && ids.Contains(before.Id))) return;
            foreach (var i in moved) Items.Remove(i);
            int idx = before != null ? Items.IndexOf(before) : Items.Count;
            if (idx < 0) idx = Items.Count;
            foreach (var i in moved) Items.Insert(idx++, i);
            _selected.Clear();
        }
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            // più file/cartelle selezionati insieme in Explorer: vengono aggiunti tutti quelli del tipo giusto
            int idx = before != null ? Items.IndexOf(before) : Items.Count;
            if (idx < 0) idx = Items.Count;
            int rejected = 0;
            foreach (var f in files)
            {
                if (!Accepts(f)) { rejected++; continue; }
                Items.Insert(idx++, LaunchService.FromPath(f));
            }
            if (rejected > 0) ConfirmDialog.Info(Loc.T(M.Type == "folders" ? "bar.onlyFolders" : "bar.onlyFiles", rejected));
        }
        _app.StructureChanged(_host);
    }

    // ------------------------------------------------------------ azioni e menu

    void LaunchItem(LauncherItemModel it)
    {
        if (!IsVirtual(it) && !LaunchService.TargetExists(it))
        {   // bersaglio sparito: non si lancia, si apre «Modifica elemento» per correggere il percorso
            if (EditItemDialog.Edit(it, null)) _app.StructureChanged(_host); else Rebuild();
            return;
        }
        var err = LaunchService.Launch(it);
        if (err != null) { ConfirmDialog.Info(Loc.T("bar.cantLaunch", it.Label, err)); return; }
        if (_app.Config.General.CloseOnLaunch) CloseBar();
    }

    static MenuItem Mi(string header, Action a, bool enabled = true)
    {
        var m = new MenuItem { Header = header, IsEnabled = enabled }; m.Click += (_, _) => a(); return m;
    }

    ContextMenu ItemMenu(LauncherItemModel it)
    {
        var m = new ContextMenu();
        // il contenuto dipende dalla selezione al momento dell'apertura
        m.Items.Add(new MenuItem()); // segnaposto, riempito in Opened
        m.Opened += (_, _) => FillItemMenu(m, it);
        return m;
    }

    void FillItemMenu(ContextMenu m, LauncherItemModel it)
    {
        m.Items.Clear();
        if (IsVirtual(it))
        {   // contenuto di una cartella: si può solo aprire (per toglierlo si elimina la cartella-sorgente nelle impostazioni)
            m.Items.Add(Mi(Loc.T("menu.launch"), () => LaunchItem(it)));
            m.Items.Add(Mi(Loc.T("menu.reveal"), () => LaunchService.RevealInExplorer(it.TargetPath)));
            return;
        }
        var targets = Targets(it);
        if (targets.Count > 1)
        {
            m.Items.Add(Mi(Loc.T("menu.deleteN", targets.Count), () =>
            {
                if (!ConfirmDialog.Ask(Loc.T("confirm.deleteItems", targets.Count))) return;
                foreach (var t in targets) Items.Remove(t);
                _selected.Clear(); _app.StructureChanged(_host);
            }));
            return;
        }
        m.Items.Add(Mi(Loc.T("menu.launch"), () => LaunchItem(it), LaunchService.TargetExists(it)));
        m.Items.Add(Mi(Loc.T("menu.edit"), () => { if (EditItemDialog.Edit(it, null)) _app.StructureChanged(_host); }));
        m.Items.Add(Mi(Loc.T("menu.reveal"), () => LaunchService.RevealInExplorer(it.TargetPath), LaunchService.TargetExists(it)));
        m.Items.Add(new Separator());
        m.Items.Add(Mi(Loc.T("menu.delete"), () =>
        {
            if (ConfirmDialog.Ask(Loc.T("confirm.deleteItem", it.Label))) { Items.Remove(it); _app.StructureChanged(_host); }
        }));
    }

    ContextMenu AddMenu()
    {
        var m = new ContextMenu();
        if (M.Type == "folders")
        {
            m.Items.Add(Mi(Loc.T("menu.addFolder"), AddFolders));
            m.Items.Add(Mi(Loc.T("menu.addContents"), AddContents));
        }
        else
        {
            m.Items.Add(Mi(Loc.T("menu.addFiles"), AddFiles));
            m.Items.Add(Mi(Loc.T("menu.addSeparator"), AddSeparator));
        }
        m.Items.Add(new Separator());
        m.Items.Add(Mi(Loc.T("menu.settings"), () => _app.ShowSettings(0, _host)));
        return m;
    }

    /// <summary>Aggiunge un separatore in fondo (si sposta poi col trascinamento).</summary>
    public void AddSeparator()
    {
        if (M.Type == "folders") return;
        Items.Add(new LauncherItemModel { Kind = "separator", Label = "" });
        _app.StructureChanged(_host);
    }

    public void AddFiles()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("dlg.addFilesTitle"), Multiselect = true, DereferenceLinks = false, Filter = Loc.T("dlg.addFilesFilter"),
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames) Items.Add(LaunchService.FromPath(f));
        _app.StructureChanged(_host);
    }

    public void AddFolders()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("dlg.addFolderTitle"), Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FolderNames) Items.Add(LaunchService.FromPath(f));
        _app.StructureChanged(_host);
    }

    /// <summary>Aggiunge il contenuto di primo livello di una cartella (riletto a ogni apertura della barra).</summary>
    public void AddContents()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("dlg.addContentsTitle"), Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FolderNames)
        {
            var it = LaunchService.FromPath(f); it.Kind = "contents";
            Items.Add(it);
        }
        _app.StructureChanged(_host);
    }
}
