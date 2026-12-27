#if EDITOR_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>
/// Composizione testa + corpo per l'editor delle skin: mostra la testa sopra l'inizio del corpo, per il verso scelto
/// (corpo specchiato a sinistra, ruotato in verticale), e il corpo si trascina con il mouse a scatti di 1 px dell'immagine.
/// Valori: a destra (offsetX, offsetY) = angolo in alto a sinistra del corpo rispetto alla testa; a sinistra (offsetXLeft, offsetYLeft) =
/// distanza del bordo destro del corpo dal bordo destro della testa e scostamento verticale; in basso/alto (along, across) = distanza del corpo
/// dal bordo alto/basso della testa e dal bordo sinistro (vuoto = centrato).
/// Sopra il corpo si vedono anche i pulsanti (frecce, +, campo di ricerca e sua X), trascinabili: le loro X/Y sono quelle dello skin.json per il verso
/// (X dal centro della prima icona verso la coda, Y dal bordo alto del corpo, nel riquadro logico con la testa a sinistra).
/// Strumenti di lavoro: selezione multipla (Ctrl/Maiusc+clic, Maiusc+trascina sullo sfondo, Ctrl+A), spostamento insieme (mouse e frecce:
/// 1 px, Maiusc 10, Ctrl+Maiusc 50), calamita con linee guida (lati e centri di testa, corpo e pulsanti; Alt la esclude), allinea e distribuisci.
/// I pulsanti stanno «sul corpo»: spostando il corpo si portano dietro tutti i suoi pulsanti, e i loro X/Y nel json non cambiano.
/// </summary>
public sealed class ComposePreview : Border
{
    /// <summary>Un pulsante: <paramref name="Image"/> è già nell'orientamento mostrato a schermo; X e Y come nello skin.json.</summary>
    public readonly record struct ButtonPose(string Key, string Label, BitmapSource? Image, double X, double Y, Brush Color);
    public readonly record struct Pose(BitmapSource? Head, BitmapSource? Body, SkinMode Mode, double A, double? B,
                                       double RefPx = 0, bool OwnArrowPositions = false, IReadOnlyList<ButtonPose>? Buttons = null, double HeadScale = 1, double BodyScale = 1);

    readonly Func<Pose> _read;
    readonly Action<double, double?> _changed;
    readonly Action<IReadOnlyList<(string Key, double X, double Y)>> _buttonsChanged;

    sealed class Btn
    {
        public string Key = "", Label = ""; public BitmapSource? Img; public double X, Y; public Brush Color = Brushes.Magenta;
        public Image El = new() { Stretch = Stretch.Fill, Cursor = Cursors.Hand };
        public Rectangle Box = new() { StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, IsHitTestVisible = false };
    }
    readonly List<Btn> _btns = new();
    bool _ownLeft;                       // a sinistra le frecce si specchiano una per una
    double _ref;                         // origine delle X dei pulsanti (px immagine dal bordo del corpo dalla parte della testa)
    HashSet<string> _touched = new();    // pulsanti i cui X/Y vanno scritti nel json alla fine dell'operazione

    const string BodyKey = "body";
    const double SnapPx = 6;             // distanza (pixel a schermo) entro cui la calamita aggancia
    readonly HashSet<string> _sel = new() { BodyKey };   // elementi selezionati: «body» e/o le chiavi dei pulsanti (mai vuoto)
    bool _snapOn = true;

    // trascinamento (uno o più elementi insieme)
    FrameworkElement? _dragEl; Point _dragStart; bool _dragMoved; string? _pendingCollapse;
    double _sa; double? _sb; readonly Dictionary<string, (double X, double Y)> _sbtn = new();   // valori all'inizio dell'operazione
    Rect _bbox0; List<Rect> _targets = new();
    readonly List<Line> _guides = new();
    // selezione a riquadro
    bool _marquee, _marqAdd; Point _marqStart;
    readonly Rectangle _marqBox = new() { Stroke = Brushes.DeepSkyBlue, StrokeThickness = 1, Fill = new SolidColorBrush(Color.FromArgb(30, 0, 160, 255)), IsHitTestVisible = false };
    readonly Rectangle _selBox = new() { Stroke = Brushes.White, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 2, 3 }, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly List<Button> _alignBtns = new(), _distBtns = new();

    readonly ScrollViewer _sv = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 320 };
    readonly Canvas _canvas = new() { ClipToBounds = true, Background = Brushes.Transparent, Cursor = Cursors.Hand };
    bool _needFit = true;                // da adattare: alla prima apertura, al cambio di verso e col pulsante «Adatta»
    SkinMode? _lastMode; double _lastHw, _lastHh;
    bool _panning; Point _panStart; double _panH, _panV;
    readonly Image _body = new() { Stretch = Stretch.Fill, Cursor = Cursors.SizeAll };
    readonly Image _head = new() { Stretch = Stretch.Fill, IsHitTestVisible = false };
    readonly Rectangle _bodyBox = new() { Stroke = Brushes.Orange, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, IsHitTestVisible = false };
    readonly Rectangle _headBox = new() { Stroke = Brushes.DeepSkyBlue, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, IsHitTestVisible = false };
    readonly TextBlock _info = new() { Margin = new Thickness(0, 4, 0, 0), FontSize = 11, TextWrapping = TextWrapping.Wrap };
    readonly TextBlock _zoomText = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), MinWidth = 52 };

    Pose _pose;
    double _a; double? _b;
    double _bs = 1;                      // body.scale
    double _hw, _hh, _bw, _bh;          // dimensioni di testa e corpo (px immagine)
    Rect _region;                        // parte di piano mostrata (px immagine, origine = angolo alto-sinistra della testa)
    double _z = 1; bool _fit = true;

    public ComposePreview(Func<Pose> read, Action<double, double?> changed, Action<IReadOnlyList<(string Key, double X, double Y)>> buttonsChanged)
    {
        _read = read; _changed = changed; _buttonsChanged = buttonsChanged;
        Padding = new Thickness(0, 8, 0, 0);
        Focusable = true;
        _canvas.Children.Add(_body); _canvas.Children.Add(_head); _canvas.Children.Add(_bodyBox); _canvas.Children.Add(_headBox);
        _canvas.Children.Add(_selBox); Panel.SetZIndex(_selBox, 8);
        _sv.Content = _canvas;
        _sv.SizeChanged += (_, _) => { if (_needFit) FitNow(); };

        AttachDrag(_body, BodyKey);
        PreviewKeyDown += OnKey;
        _sv.PreviewMouseWheel += (_, e) =>
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
            ZoomTo(_z * (e.Delta > 0 ? 1.25 : 0.8)); e.Handled = true;
        };
        // sfondo: trascinando si scorre (pan); con Maiusc si disegna un riquadro di selezione; il tasto centrale scorre ovunque
        bool OnCanvas(object? src) => src is DependencyObject d && (ReferenceEquals(d, _canvas) || _canvas.IsAncestorOf(d));
        void StartPan(MouseButtonEventArgs e)
        {
            _panning = true; _panStart = e.GetPosition(_sv); _panH = _sv.HorizontalOffset; _panV = _sv.VerticalOffset;
            _sv.CaptureMouse(); _sv.Cursor = Cursors.SizeAll; Focus(); e.Handled = true;
        }
        _sv.MouseLeftButtonDown += (_, e) =>
        {
            if (!OnCanvas(e.OriginalSource)) return;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) StartMarquee(e); else StartPan(e);
        };
        _sv.PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle && OnCanvas(e.OriginalSource)) StartPan(e); };
        _sv.MouseMove += (_, e) =>
        {
            if (_marquee) { UpdateMarquee(e.GetPosition(_canvas)); return; }
            if (!_panning) return;
            var p = e.GetPosition(_sv);
            _sv.ScrollToHorizontalOffset(_panH - (p.X - _panStart.X)); _sv.ScrollToVerticalOffset(_panV - (p.Y - _panStart.Y));
        };
        void EndPan() { if (!_panning) return; _panning = false; _sv.ReleaseMouseCapture(); _sv.Cursor = null; }
        _sv.MouseLeftButtonUp += (_, _) => { EndPan(); EndMarquee(); };
        _sv.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Middle) EndPan(); };

        // barra degli strumenti: zoom | calamita | allinea | distribuisci (va a capo se lo spazio è poco)
        var bar = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        bar.Children.Add(Small("−", () => ZoomTo(_z * 0.8)));
        bar.Children.Add(Small("+", () => ZoomTo(_z * 1.25)));
        bar.Children.Add(Small("Adatta", () => { _fit = true; _needFit = true; FitNow(); }, 60));
        bar.Children.Add(Small("1:1", () => ZoomTo(1), 40));
        bar.Children.Add(_zoomText);
        var snap = new CheckBox
        {
            Content = "Calamita", IsChecked = true, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Durante il trascinamento i lati e i centri degli elementi si agganciano a quelli di testa, corpo e pulsanti fermi, e compaiono le linee guida rosa. Tieni premuto Alt per escluderla.",
        };
        snap.Checked += (_, _) => _snapOn = true; snap.Unchecked += (_, _) => _snapOn = false;
        bar.Children.Add(snap);
        Button Tool(string icon, string tip, Action a, List<Button> group)
        {
            var b = new Button { Content = Icon(icon), Width = 28, Height = 24, Margin = new Thickness(0, 0, 3, 0), ToolTip = tip, Padding = new Thickness(0), IsEnabled = false };
            b.Click += (_, _) => { a(); Focus(); };
            group.Add(b); bar.Children.Add(b); return b;
        }
        Tool("M1.5,1 V15 M3,3 H14 V7 H3 Z M3,9 H9 V13 H3 Z", "Allinea a sinistra (lato sinistro comune)", () => DoAlign("L"), _alignBtns);
        Tool("M8,1 V15 M2,3 H14 V7 H2 Z M4,9 H12 V13 H4 Z", "Allinea al centro verticale (centri sulla stessa linea verticale)", () => DoAlign("CX"), _alignBtns);
        Tool("M14.5,1 V15 M2,3 H13 V7 H2 Z M7,9 H13 V13 H7 Z", "Allinea a destra (lato destro comune)", () => DoAlign("R"), _alignBtns);
        bar.Children.Add(new Border { Width = 8 });
        Tool("M1,1.5 H15 M3,3 H7 V14 H3 Z M9,3 H13 V9 H9 Z", "Allinea in alto (lato alto comune)", () => DoAlign("T"), _alignBtns);
        Tool("M1,8 H15 M3,2 H7 V14 H3 Z M9,4 H13 V12 H9 Z", "Allinea al centro orizzontale (centri sulla stessa linea orizzontale)", () => DoAlign("CY"), _alignBtns);
        Tool("M1,14.5 H15 M3,2 H7 V13 H3 Z M9,7 H13 V13 H9 Z", "Allinea in basso (lato basso comune)", () => DoAlign("B"), _alignBtns);
        bar.Children.Add(new Border { Width = 8 });
        Tool("M1.5,1 V15 M14.5,1 V15 M6,4 H10 V12 H6 Z", "Distribuisci in orizzontale: spazi uguali tra gli elementi (servono almeno 3; il primo e l'ultimo restano fermi)", () => DoDistribute(true), _distBtns);
        Tool("M1,1.5 H15 M1,14.5 H15 M4,6 H12 V10 H4 Z", "Distribuisci in verticale: spazi uguali tra gli elementi (servono almeno 3; il primo e l'ultimo restano fermi)", () => DoDistribute(false), _distBtns);
        var root = new StackPanel();
        root.Children.Add(bar); root.Children.Add(new Border { BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), Child = _sv });
        root.Children.Add(_info);
        Child = root;
        Reload();
    }

    static Button Small(string t, Action a, double w = 28)
    {
        var b = new Button { Content = t, Width = w, Margin = new Thickness(0, 0, 4, 0) };
        b.Click += (_, _) => a();
        return b;
    }

    /// <summary>Icona 16×16 disegnata (linea di riferimento + due riquadri), nel colore del testo del pulsante.</summary>
    static UIElement Icon(string data)
    {
        var p = new Path { Data = Geometry.Parse(data), StrokeThickness = 1.2, Stretch = Stretch.None, Width = 16, Height = 16 };
        var fg = new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) };
        p.SetBinding(Shape.StrokeProperty, fg); p.SetBinding(Shape.FillProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
        return p;
    }

    public void Reload()
    {
        _pose = _read();
        if (_pose.Head == null || _pose.Body == null) { Visibility = Visibility.Collapsed; return; }
        Visibility = Visibility.Visible;
        _a = _pose.A; _b = _pose.B;
        _head.Source = _pose.Head; _body.Source = _pose.Body;
        double hs = _pose.HeadScale > 0 ? _pose.HeadScale : 1; // la testa a scala propria: tutto il piano è in «pixel della skin» (come il corpo)
        _bs = _pose.BodyScale > 0 ? _pose.BodyScale : 1;   // il piano è in pixel del corpo: testa e pulsanti (che non seguono body.scale) si adattano
        _hw = _pose.Head.PixelWidth * hs / _bs; _hh = _pose.Head.PixelHeight * hs / _bs; _bw = _pose.Body.PixelWidth; _bh = _pose.Body.PixelHeight;
        // pulsanti: si ricreano a ogni lettura (immagini e valori possono essere cambiati)
        foreach (var b in _btns) { _canvas.Children.Remove(b.El); _canvas.Children.Remove(b.Box); }
        _btns.Clear();
        _ref = _pose.RefPx; _ownLeft = _pose.OwnArrowPositions;
        foreach (var bp in _pose.Buttons ?? Array.Empty<ButtonPose>())
        {
            if (bp.Image == null) continue;
            var b = new Btn { Key = bp.Key, Label = bp.Label, Img = bp.Image, X = bp.X, Y = bp.Y, Color = bp.Color };
            b.El.Source = bp.Image; b.El.ToolTip = bp.Label; b.Box.Stroke = bp.Color;
            AttachDrag(b.El, b.Key);
            _canvas.Children.Add(b.El); _canvas.Children.Add(b.Box);
            _btns.Add(b);
        }
        double m = 1.2 * Math.Max(_hw, _hh);
        _region = new Rect(-m, -m, _hw + 2 * m, _hh + 2 * m);
        foreach (var r in _btns.Select(Place)) { var rr = r; rr.Inflate(30, 30); _region.Union(rr); }
        if (_lastMode != _pose.Mode || _lastHw != _hw || _lastHh != _hh) _needFit = true;
        _lastMode = _pose.Mode; _lastHw = _hw; _lastHh = _hh;
        _sel.RemoveWhere(k => k != BodyKey && !_btns.Any(x => x.Key == k));
        if (_sel.Count == 0) _sel.Add(BodyKey);
        if (_needFit) FitNow(); else Layout();
    }

    /// <summary>Zoom predefinito: l'insieme di testa, corpo e pulsanti riempie lo spazio disponibile (non tutto il piano di lavoro, che resta scorrevole intorno).</summary>
    void FitNow()
    {
        if (_hw == 0) return;
        double vw = _sv.ViewportWidth > 0 ? _sv.ViewportWidth : _sv.ActualWidth - 20, vh = _sv.ViewportHeight > 0 ? _sv.ViewportHeight : _sv.Height - 20;
        if (vw < 80 || vh < 60) return;   // non ancora disposto: ci riprova al ridimensionamento
        var o = BodyOrigin();
        var tight = new Rect(0, 0, _hw, _hh); tight.Union(new Rect(o.X, o.Y, _bw, _bh));
        foreach (var b in _btns) tight.Union(Place(b));
        tight.Inflate(16, 16);
        _z = Math.Clamp(Math.Min(vw / tight.Width, vh / tight.Height), 0.05, 4);
        _needFit = false;
        Layout();
        _sv.UpdateLayout();
        _sv.ScrollToHorizontalOffset((tight.X - _region.X) * _z - Math.Max(0, (vw - tight.Width * _z) / 2));
        _sv.ScrollToVerticalOffset((tight.Y - _region.Y) * _z - Math.Max(0, (vh - tight.Height * _z) / 2));
    }

    /// <summary>Cambia lo zoom tenendo fermo il centro della parte visibile.</summary>
    void ZoomTo(double z)
    {
        z = Math.Clamp(z, 0.05, 4);
        double vw = _sv.ViewportWidth, vh = _sv.ViewportHeight;
        double cx = _z > 0 ? (_sv.HorizontalOffset + vw / 2) / _z : 0, cy = _z > 0 ? (_sv.VerticalOffset + vh / 2) / _z : 0;
        _fit = false; _needFit = false; _z = z;
        Layout(); _sv.UpdateLayout();
        _sv.ScrollToHorizontalOffset(cx * _z - vw / 2); _sv.ScrollToVerticalOffset(cy * _z - vh / 2);
    }

    /// <summary>Posizione dell'angolo alto-sinistra del corpo (px immagine) rispetto all'angolo alto-sinistra della testa.</summary>
    Point BodyOrigin()
    {
        switch (_pose.Mode)
        {
            case SkinMode.Left: return new Point(_hw - _a - _bw, _b ?? 0);
            case SkinMode.Down: return new Point(_b ?? (_hw - _bw) / 2, _a);
            case SkinMode.Up: return new Point(_b ?? (_hw - _bw) / 2, _hh - _a - _bh);
            default: return new Point(_a, _b ?? 0);
        }
    }

    /// <summary>Applica uno spostamento del corpo (dx, dy in px immagine) a partire dai valori iniziali.</summary>
    void Move(double dx, double dy, double a0, double? b0)
    {
        switch (_pose.Mode)
        {
            case SkinMode.Left: _a = a0 - dx; _b = (b0 ?? 0) + dy; break;
            case SkinMode.Down: _a = a0 + dy; if (dx != 0 || b0 != null) _b = (b0 ?? (_hw - _bw) / 2) + dx; break;
            case SkinMode.Up: _a = a0 - dy; if (dx != 0 || b0 != null) _b = (b0 ?? (_hw - _bw) / 2) + dx; break;
            default: _a = a0 + dx; _b = (b0 ?? 0) + dy; break;
        }
        Layout();
    }

    /// <summary>Dove sta un pulsante nel piano della testa (px immagine): stesse formule della barra (BarWindow.ComputeLayout), per verso.</summary>
    Rect Place(Btn b)
    {
        var o = BodyOrigin();
        double iw = b.Img!.PixelWidth / _bs, ih = b.Img.PixelHeight / _bs;
        bool v = _pose.Mode is SkinMode.Down or SkinMode.Up;
        double lw = v ? ih : iw, lh = v ? iw : ih;     // misure nel riquadro logico (testa a sinistra)
        double L = _ref + b.X, Y = b.Y;
        switch (_pose.Mode)
        {
            case SkinMode.Left:
                if (!_ownLeft && IsArrow(b))
                {   // regola storica: le due frecce si specchiano insieme, restando nello stesso ordine sullo schermo
                    var ar = _btns.Where(IsArrow).ToList();
                    double bx0 = ar.Min(a => _ref + a.X), bx1 = ar.Max(a => _ref + a.X + (v ? a.Img!.PixelHeight : a.Img!.PixelWidth) / _bs);
                    return new Rect(o.X + _bw - bx1 + (L - bx0), o.Y + Y, iw, ih);
                }
                return new Rect(o.X + _bw - (L + lw), o.Y + Y, iw, ih);
            case SkinMode.Down: return new Rect(o.X + _bw - (Y + lh), o.Y + L, iw, ih);
            case SkinMode.Up: return new Rect(o.X + Y, o.Y + _bh - (L + lw), iw, ih);
            default: return new Rect(o.X + L, o.Y + Y, iw, ih);
        }
    }

    static bool IsArrow(Btn b) => b.Key.StartsWith("scroll.", StringComparison.Ordinal);

    /// <summary>Primo spostamento di una freccia a sinistra: le due frecce passano a posizioni proprie, scelte per lasciarle dove sono ora.</summary>
    void PrepareButton(Btn b)
    {
        if (_pose.Mode == SkinMode.Left && !_ownLeft && IsArrow(b))
        {
            var o = BodyOrigin();
            foreach (var a in _btns.Where(IsArrow).ToList())
            {
                var r = Place(a);
                a.X = (o.X + _bw - r.X - a.Img!.PixelWidth / _bs) - _ref;
                _touched.Add(a.Key);
            }
            _ownLeft = true;
        }
    }

    /// <summary>Da spostamento a schermo a spostamento nel riquadro logico (testa a sinistra).</summary>
    (double lx, double ly) ToLogical(double dx, double dy) => _pose.Mode switch
    {
        SkinMode.Left => (-dx, dy), SkinMode.Down => (dy, -dx), SkinMode.Up => (-dy, dx), _ => (dx, dy),
    };

    // ------------------------------------------------------------ selezione, spostamento, calamita

    Rect RectOf(string key)
    {
        if (key == BodyKey) { var o = BodyOrigin(); return new Rect(o.X, o.Y, _bw, _bh); }
        var b = _btns.FirstOrDefault(x => x.Key == key);
        return b == null ? Rect.Empty : Place(b);
    }

    static Rect Union(IEnumerable<Rect> rs) { var u = Rect.Empty; foreach (var r in rs) u.Union(r); return u; }

    /// <summary>Prima di spostare: le frecce selezionate a sinistra passano a posizioni proprie. Con il corpo selezionato i pulsanti lo seguono, quindi serve solo se «force» (allinea).</summary>
    void PrepareSelected(bool force)
    {
        if (_sel.Contains(BodyKey) && !force) return;
        foreach (var b in _btns.Where(x => _sel.Contains(x.Key)).ToList()) PrepareButton(b);
    }

    /// <summary>Ricorda i valori attuali: gli spostamenti si applicano sempre a partire da qui.</summary>
    void TakeSnapshot()
    {
        _sa = _a; _sb = _b; _sbtn.Clear();
        foreach (var b in _btns) _sbtn[b.Key] = (b.X, b.Y);
    }

    /// <summary>
    /// Sposta gli elementi indicati (spostamento a schermo, in px immagine, per chiave). I pulsanti stanno sul corpo: se il corpo si muove portano con sé
    /// il suo spostamento, e a loro va solo la differenza (zero = i loro X/Y nel json non cambiano).
    /// </summary>
    void ApplyDeltas(Dictionary<string, (double dx, double dy)> d)
    {
        (double dx, double dy) bd = d.TryGetValue(BodyKey, out var v) ? v : (0, 0);
        foreach (var b in _btns)
        {
            if (!d.TryGetValue(b.Key, out var w) || !_sbtn.TryGetValue(b.Key, out var s)) continue;
            double rx = w.dx - bd.dx, ry = w.dy - bd.dy;
            var (lx, ly) = ToLogical(rx, ry);
            b.X = s.X + lx; b.Y = s.Y + ly;
            if (rx != 0 || ry != 0) _touched.Add(b.Key);
        }
        if (d.ContainsKey(BodyKey)) Move(bd.dx, bd.dy, _sa, _sb); else Layout();
    }

    /// <summary>Scrive nel json quello che è cambiato (prima si leggono i valori dei pulsanti: la scrittura del corpo ricarica l'anteprima).</summary>
    void Commit(bool bodyMoved)
    {
        var list = _btns.Where(x => _touched.Contains(x.Key)).Select(x => (x.Key, x.X, x.Y)).ToList();
        _touched = new HashSet<string>();
        if (bodyMoved) _changed(_a, _b);
        if (list.Count > 0) _buttonsChanged(list);
    }

    void AttachDrag(FrameworkElement el, string key)
    {
        el.MouseLeftButtonDown += (_, e) => BeginDrag(el, key, e);
        el.MouseMove += (_, e) => DragMove(el, e);
        el.MouseLeftButtonUp += (_, _) => EndDrag(el);
    }

    void BeginDrag(FrameworkElement el, string key, MouseButtonEventArgs e)
    {
        Focus(); e.Handled = true;
        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0)
        {   // Ctrl o Maiusc + clic: aggiunge o toglie dalla selezione (l'ultimo non si toglie)
            if (_sel.Contains(key)) { if (_sel.Count > 1) _sel.Remove(key); } else _sel.Add(key);
            Layout(); return;
        }
        _pendingCollapse = null;
        if (!_sel.Contains(key)) { _sel.Clear(); _sel.Add(key); }
        else if (_sel.Count > 1) _pendingCollapse = key;   // clic senza spostare su uno dei selezionati: resta solo lui
        PrepareSelected(false);
        TakeSnapshot();
        _bbox0 = Union(_sel.Select(RectOf));
        // bersagli della calamita: testa e, se il corpo non si muove, corpo e pulsanti non selezionati (altrimenti i pulsanti vanno col corpo)
        _targets = new List<Rect> { new Rect(0, 0, _hw, _hh) };
        if (!_sel.Contains(BodyKey))
        {
            _targets.Add(RectOf(BodyKey));
            foreach (var b in _btns.Where(x => !_sel.Contains(x.Key))) _targets.Add(Place(b));
        }
        _dragEl = el; _dragStart = e.GetPosition(_canvas); _dragMoved = false;
        el.CaptureMouse(); Layout();
    }

    void DragMove(FrameworkElement el, MouseEventArgs e)
    {
        if (_dragEl != el || _z <= 0) return;
        var p = e.GetPosition(_canvas);
        double dx = Math.Round((p.X - _dragStart.X) / _z), dy = Math.Round((p.Y - _dragStart.Y) / _z);
        if (dx != 0 || dy != 0) _dragMoved = true;
        if (!_dragMoved) return;
        bool snap = _snapOn && (Keyboard.Modifiers & ModifierKeys.Alt) == 0;
        if (snap) (dx, dy) = SnapDelta(dx, dy);
        ApplyDeltas(_sel.ToDictionary(k => k, _ => (dx, dy)));
        if (snap) ShowGuides(dx, dy); else ClearGuides();
    }

    void EndDrag(FrameworkElement el)
    {
        if (_dragEl != el) return;
        _dragEl = null; el.ReleaseMouseCapture(); ClearGuides();
        if (_dragMoved) { Commit(_sel.Contains(BodyKey)); return; }
        if (_pendingCollapse is string k) { _sel.Clear(); _sel.Add(k); _pendingCollapse = null; Layout(); }
        if (_touched.Count > 0) Commit(false);   // la sola scelta di una freccia a sinistra ne fissa le posizioni (come prima)
    }

    IEnumerable<double> Edges(double lo, double hi) { yield return lo; yield return (lo + hi) / 2; yield return hi; }

    /// <summary>Corregge lo spostamento per far coincidere lato/centro del gruppo che si muove con lato/centro di un elemento fermo, se più vicini di SnapPx pixel a schermo.</summary>
    (double dx, double dy) SnapDelta(double dx, double dy)
    {
        double thr = Math.Max(0.5, SnapPx / _z);
        double bestX = double.NaN, bestY = double.NaN;
        foreach (var t in _targets)
        {
            foreach (var m in Edges(_bbox0.Left + dx, _bbox0.Right + dx))
                foreach (var x in Edges(t.Left, t.Right)) { double dd = x - m; if (Math.Abs(dd) <= thr && (double.IsNaN(bestX) || Math.Abs(dd) < Math.Abs(bestX))) bestX = dd; }
            foreach (var m in Edges(_bbox0.Top + dy, _bbox0.Bottom + dy))
                foreach (var y in Edges(t.Top, t.Bottom)) { double dd = y - m; if (Math.Abs(dd) <= thr && (double.IsNaN(bestY) || Math.Abs(dd) < Math.Abs(bestY))) bestY = dd; }
        }
        if (!double.IsNaN(bestX)) dx = Math.Round(dx + bestX, MidpointRounding.AwayFromZero);
        if (!double.IsNaN(bestY)) dy = Math.Round(dy + bestY, MidpointRounding.AwayFromZero);
        return (dx, dy);
    }

    /// <summary>Linee rosa dove, dopo lo spostamento, un lato o centro del gruppo coincide (entro mezzo pixel) con uno degli elementi fermi.</summary>
    void ShowGuides(double dx, double dy)
    {
        ClearGuides();
        var xs = new SortedSet<double>(); var ys = new SortedSet<double>();
        foreach (var t in _targets)
        {
            foreach (var m in Edges(_bbox0.Left + dx, _bbox0.Right + dx)) foreach (var x in Edges(t.Left, t.Right)) if (Math.Abs(x - m) <= 0.5001) xs.Add(Math.Round(x, 2));
            foreach (var m in Edges(_bbox0.Top + dy, _bbox0.Bottom + dy)) foreach (var y in Edges(t.Top, t.Bottom)) if (Math.Abs(y - m) <= 0.5001) ys.Add(Math.Round(y, 2));
        }
        void Add(double x1, double y1, double x2, double y2)
        {
            var l = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = new SolidColorBrush(Color.FromRgb(255, 45, 149)), StrokeThickness = 1, IsHitTestVisible = false };
            Panel.SetZIndex(l, 50); _canvas.Children.Add(l); _guides.Add(l);
        }
        foreach (var x in xs) { double px = (x - _region.X) * _z; Add(px, 0, px, _canvas.Height); }
        foreach (var y in ys) { double py = (y - _region.Y) * _z; Add(0, py, _canvas.Width, py); }
    }

    void ClearGuides() { foreach (var l in _guides) _canvas.Children.Remove(l); _guides.Clear(); }

    // ------------------------------------------------------------ tastiera

    void OnKey(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        if (e.Key == Key.A && (mods & ModifierKeys.Control) != 0)
        {   // seleziona tutto
            _sel.Clear(); _sel.Add(BodyKey); foreach (var b in _btns) _sel.Add(b.Key);
            Layout(); e.Handled = true; return;
        }
        if (e.Key == Key.Escape)
        {   // torna al solo corpo
            _sel.Clear(); _sel.Add(BodyKey); Layout(); e.Handled = true; return;
        }
        // 1 px; Maiusc = 10; Ctrl+Maiusc = 50
        double step = (mods & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift) ? 50 : (mods & ModifierKeys.Shift) != 0 ? 10 : 1;
        double dx = e.Key == Key.Left ? -step : e.Key == Key.Right ? step : 0, dy = e.Key == Key.Up ? -step : e.Key == Key.Down ? step : 0;
        if (dx == 0 && dy == 0) return;
        PrepareSelected(false);
        TakeSnapshot();
        ApplyDeltas(_sel.ToDictionary(k => k, _ => (dx, dy)));
        Commit(_sel.Contains(BodyKey));
        e.Handled = true;
    }

    // ------------------------------------------------------------ selezione a riquadro

    void StartMarquee(MouseButtonEventArgs e)
    {
        _marquee = true; _marqAdd = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        _marqStart = e.GetPosition(_canvas);
        Panel.SetZIndex(_marqBox, 60); _canvas.Children.Add(_marqBox);
        UpdateMarquee(_marqStart);
        _sv.CaptureMouse(); Focus(); e.Handled = true;
    }

    void UpdateMarquee(Point p)
    {
        Canvas.SetLeft(_marqBox, Math.Min(p.X, _marqStart.X)); Canvas.SetTop(_marqBox, Math.Min(p.Y, _marqStart.Y));
        _marqBox.Width = Math.Abs(p.X - _marqStart.X); _marqBox.Height = Math.Abs(p.Y - _marqStart.Y);
    }

    /// <summary>Finito il riquadro: si selezionano gli elementi che vi stanno interamente dentro (con Ctrl si aggiungono alla selezione); se non ce n'è nessuno la selezione resta com'è.</summary>
    void EndMarquee()
    {
        if (!_marquee) return;
        _marquee = false; _sv.ReleaseMouseCapture(); _canvas.Children.Remove(_marqBox);
        double x = Canvas.GetLeft(_marqBox), y = Canvas.GetTop(_marqBox);
        if (double.IsNaN(x) || double.IsNaN(y) || _z <= 0) return;
        var r = new Rect(x / _z + _region.X, y / _z + _region.Y, _marqBox.Width / _z, _marqBox.Height / _z);
        var inside = new[] { BodyKey }.Concat(_btns.Select(b => b.Key)).Where(k => r.Contains(RectOf(k))).ToList();
        if (inside.Count == 0) { Layout(); return; }
        if (!_marqAdd) _sel.Clear();
        foreach (var k in inside) _sel.Add(k);
        Layout();
    }

    // ------------------------------------------------------------ allinea e distribuisci

    /// <summary>Allinea gli elementi selezionati (almeno 2) al riquadro che li contiene tutti: L/R lati sinistro/destro, T/B alto/basso, CX/CY centri.</summary>
    void DoAlign(string op)
    {
        if (_sel.Count < 2) return;
        PrepareSelected(true); TakeSnapshot();
        var rects = _sel.ToDictionary(k => k, RectOf);
        var bb = Union(rects.Values);
        var d = new Dictionary<string, (double, double)>();
        foreach (var (k, r) in rects)
        {
            double dx = 0, dy = 0;
            switch (op)
            {
                case "L": dx = bb.Left - r.Left; break;
                case "R": dx = bb.Right - r.Right; break;
                case "CX": dx = (bb.Left + bb.Right) / 2 - (r.Left + r.Right) / 2; break;
                case "T": dy = bb.Top - r.Top; break;
                case "B": dy = bb.Bottom - r.Bottom; break;
                case "CY": dy = (bb.Top + bb.Bottom) / 2 - (r.Top + r.Bottom) / 2; break;
            }
            d[k] = (Math.Round(dx, MidpointRounding.AwayFromZero), Math.Round(dy, MidpointRounding.AwayFromZero));
        }
        Finish(d);
    }

    /// <summary>Distribuisce (almeno 3 elementi): ordinati per posizione, il primo e l'ultimo restano dove sono e gli spazi tra i lati diventano uguali.</summary>
    void DoDistribute(bool horizontal)
    {
        if (_sel.Count < 3) return;
        PrepareSelected(true); TakeSnapshot();
        var rects = _sel.ToDictionary(k => k, RectOf);
        var order = rects.OrderBy(kv => horizontal ? kv.Value.Left + kv.Value.Right : kv.Value.Top + kv.Value.Bottom).ToList();
        double Size(Rect r) => horizontal ? r.Width : r.Height;
        double start = horizontal ? order[0].Value.Left : order[0].Value.Top;
        double end = horizontal ? order[^1].Value.Right : order[^1].Value.Bottom;
        double gap = (end - start - order.Sum(kv => Size(kv.Value))) / (order.Count - 1);
        var d = new Dictionary<string, (double, double)>();
        double pos = start;
        foreach (var kv in order)
        {
            double cur = horizontal ? kv.Value.Left : kv.Value.Top;
            double delta = Math.Round(pos - cur, MidpointRounding.AwayFromZero);
            d[kv.Key] = horizontal ? (delta, 0) : (0, delta);
            pos += Size(kv.Value) + gap;
        }
        Finish(d);
    }

    void Finish(Dictionary<string, (double, double)> d)
    {
        if (d.Values.All(v => v.Item1 == 0 && v.Item2 == 0)) return;
        ApplyDeltas(d.ToDictionary(kv => kv.Key, kv => (dx: kv.Value.Item1, dy: kv.Value.Item2)));
        Commit(d.TryGetValue(BodyKey, out var bv) && (bv.Item1 != 0 || bv.Item2 != 0));
    }

    // ------------------------------------------------------------ disegno

    void Layout()
    {
        if (_hw == 0) return;
        _canvas.Width = _region.Width * _z; _canvas.Height = _region.Height * _z;
        RenderOptions.SetBitmapScalingMode(_head, _z >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        RenderOptions.SetBitmapScalingMode(_body, _z >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        void Put(FrameworkElement e, double x, double y, double w, double h)
        {
            e.Width = w * _z; e.Height = h * _z; Canvas.SetLeft(e, (x - _region.X) * _z); Canvas.SetTop(e, (y - _region.Y) * _z);
        }
        Put(_head, 0, 0, _hw, _hh); Put(_headBox, 0, 0, _hw, _hh);
        var o = BodyOrigin();
        Put(_body, o.X, o.Y, _bw, _bh); Put(_bodyBox, o.X, o.Y, _bw, _bh);
        foreach (var b in _btns)
        {
            var r = Place(b);
            Put(b.El, r.X, r.Y, r.Width, r.Height); Put(b.Box, r.X, r.Y, r.Width, r.Height);
            RenderOptions.SetBitmapScalingMode(b.El, _z >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
            Panel.SetZIndex(b.El, 5); Panel.SetZIndex(b.Box, 6);
        }
        // selezione: riquadro pieno e spesso (giallo per il corpo, nel suo colore per i pulsanti); gli altri tratteggiati sottili
        void Style(Rectangle box, bool sel, Brush normal)
        {
            box.StrokeThickness = sel ? 3 : 1; box.StrokeDashArray = sel ? new DoubleCollection() : new DoubleCollection { 4, 3 };
            box.Stroke = sel ? (Brush)Brushes.Gold : normal;
            box.Fill = sel ? new SolidColorBrush(Color.FromArgb(40, 255, 215, 0)) : Brushes.Transparent;
        }
        Style(_bodyBox, _sel.Contains(BodyKey), Brushes.Orange);
        foreach (var b in _btns) Style(b.Box, _sel.Contains(b.Key), b.Color);
        if (_sel.Count > 1)
        {   // riquadro bianco tratteggiato attorno all'insieme selezionato
            var u = Union(_sel.Select(RectOf)); u.Inflate(2, 2);
            Put(_selBox, u.X, u.Y, u.Width, u.Height); _selBox.Visibility = Visibility.Visible;
        }
        else _selBox.Visibility = Visibility.Collapsed;
        foreach (var t in _alignBtns) t.IsEnabled = _sel.Count >= 2;
        foreach (var t in _distBtns) t.IsEnabled = _sel.Count >= 3;
        string selName = _sel.Count > 1 ? $"{_sel.Count} elementi"
                       : _sel.Contains(BodyKey) ? "Corpo" : _btns.FirstOrDefault(x => _sel.Contains(x.Key))?.Label ?? "Corpo";
        _zoomText.Text = (_z * 100).ToString("0") + "%";
        string what = _pose.Mode switch
        {
            SkinMode.Left => $"offsetXLeft {_a:0} · offsetYLeft {_b ?? 0:0}",
            SkinMode.Down or SkinMode.Up => $"along {_a:0} · across {(_b.HasValue ? _b.Value.ToString("0") : "centrato")}",
            _ => $"offsetX {_a:0} · offsetY {_b ?? 0:0}",
        };
        string btns = _btns.Count == 0 ? "" : "\n" + string.Join(" · ", _btns.Select(b => $"{b.Label} X {b.X:0} Y {b.Y:0}"));
        _info.Text = $"Selezionato: {selName} (riquadro giallo) — frecce = 1 px (Maiusc = 10, Ctrl+Maiusc = 50). Clic su corpo o pulsante per sceglierlo e trascinarlo; Ctrl/Maiusc+clic o Maiusc+trascina sullo sfondo per sceglierne più d'uno (Ctrl+A = tutti, Esc = solo il corpo); "
                   + "trascina lo sfondo (o tasto centrale) per scorrere; Ctrl+rotella = zoom; Alt = senza calamita. I pulsanti stanno sul corpo: spostando il corpo si muovono con lui.\n"
                   + what + $"   ·   testa {_hw:0}×{_hh:0} px, corpo {_bw:0}×{_bh:0} px" + btns;
        _info.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub");
    }
}
#endif
