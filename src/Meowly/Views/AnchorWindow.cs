using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>
/// L'icona del Launcher: la testa della skin, in una finestra frameless e trasparente, trascinabile,
/// sempre sopra la barra. Il glow è già dentro l'immagine, quindi nessun margine né ombra aggiunti.
/// </summary>
public sealed class AnchorWindow : Window
{
    readonly AppController _app;
    readonly LauncherHost _host;
    // la testa sta sempre nell'angolo alto-sinistro della finestra: la barra si posiziona rispetto a quell'angolo (con Stretch la testa finirebbe centrata se la finestra è più larga)
    readonly Image _img = new() { Stretch = Stretch.Fill, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    readonly Border _badge = new() { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(6, 10, 0, 0), Visibility = Visibility.Collapsed, IsHitTestVisible = false,
        BorderThickness = new Thickness(2) };
    readonly TextBlock _badgeText = new() { FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    // contorno di selezione (Ctrl+clic): le teste selezionate si muovono e si aprono/chiudono insieme
    readonly Border _sel = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(14), Visibility = Visibility.Collapsed, IsHitTestVisible = false };

    // drag
    Point _downScreen; double _downX, _downY; bool _pressed, _dragging, _ctrlClick;
    List<(AnchorWindow w, double x, double y)>? _group;

    public AnchorWindow(AppController app, LauncherHost host)
    {
        _app = app; _host = host;
        Title = "Meowly";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = null;
        ShowInTaskbar = false;
        Topmost = Native.AlwaysOnTop;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        RenderOptions.SetBitmapScalingMode(_img, BitmapScalingMode.HighQuality);
        _badge.Child = _badgeText;
        Content = new Grid { Children = { _img, _sel, _badge } };

        ApplySkin();

        SourceInitialized += (_, _) =>
        {
            Native.HideFromAltTab(this);
#if EDITOR_BUILD
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(HotkeyHook);
#endif
        };
        // Ctrl+Maiusc+E con il mouse sull'icona: Impostazioni + editor skin. La scorciatoia si registra solo mentre il mouse è sull'icona (così non occupa mai la combinazione e non serve il focus)
#if EDITOR_BUILD
        _img.MouseEnter += (_, _) => HotkeyOn();
        _img.MouseLeave += (_, _) => HotkeyOff();
        Deactivated += (_, _) => { if (!_img.IsMouseOver) HotkeyOff(); };
        Closed += (_, _) => HotkeyOff();
#endif
        Loaded += (_, _) => { PlaceFromModel(); Native.RaiseTopmost(this); };
        Activated += (_, _) => Native.RaiseTopmost(this);
        LocationChanged += (_, _) => host.Bar.Reposition();
        DpiChanged += (_, _) => { ClampToScreen(); host.Bar.Reposition(); };

        // il nome del launcher (o "Meowly" se non ne ha) al passaggio del mouse
        _img.ToolTip = new ToolTip();
        _img.ToolTipOpening += (_, _) => ((ToolTip)_img.ToolTip).Content = _host.Model.DisplayName;
        _img.MouseLeftButtonDown += OnDown;
        _img.MouseMove += OnMove;
        _img.MouseLeftButtonUp += OnUp;
        _img.LostMouseCapture += (_, _) => { _pressed = false; };
        _img.ContextMenu = BuildMenu();
        _img.ContextMenuOpening += (_, _) => _img.ContextMenu = BuildMenu(); // ricostruito ogni volta: lingua sempre aggiornata
    }

#if EDITOR_BUILD
    // ---------- scorciatoia Ctrl+Maiusc+E (solo con il mouse sull'icona) ----------
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    const int HotkeyId = 0x4D45, WM_HOTKEY = 0x0312;
    bool _hotkey;

    void HotkeyOn()
    {
        if (_hotkey) return;
        var h = new WindowInteropHelper(this).Handle;
        if (h != IntPtr.Zero) _hotkey = RegisterHotKey(h, HotkeyId, 0x0002 | 0x0004 | 0x4000, 0x45); // Ctrl + Maiusc + E, senza ripetizione
    }

    void HotkeyOff()
    {
        if (!_hotkey) return;
        _hotkey = false;
        var h = new WindowInteropHelper(this).Handle;
        if (h != IntPtr.Zero) UnregisterHotKey(h, HotkeyId);
    }

    IntPtr HotkeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            Dispatcher.BeginInvoke(new Action(() => _app.ShowEditor(_host)));
        }
        return IntPtr.Zero;
    }
#endif

    /// <summary>Rettangolo della testa in unità indipendenti dai pixel.</summary>
    public Rect VisualRect => new(Left, Top, _img.Width, _img.Height);

    /// <summary>Rettangolo reale in pixel fisici.</summary>
    public Rect PixelRect => Native.GetRectPx(this);

    public void ApplySkin()
    {
        var s = _host.Skin;
        _img.Source = s.Head;
        _img.Width = s.HeadW; _img.Height = s.HeadH;
        _sel.Width = s.HeadW; _sel.Height = s.HeadH;
        _host.Bar?.Reposition();
    }

    // ---------- click vs drag (soglia 4 px) ----------
    void OnDown(object s, MouseButtonEventArgs e)
    {
        _pressed = true; _dragging = false; _group = null;
        _ctrlClick = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (!_ctrlClick && !_app.Selected.Contains(_host)) _app.ClearSelection(); // clic su una testa non selezionata: la selezione si azzera
        _downScreen = PointToScreen(e.GetPosition(this));
        var r = PixelRect; _downX = r.X; _downY = r.Y;
        _img.CaptureMouse();
    }

    void OnMove(object s, MouseEventArgs e)
    {
        if (!_pressed || _ctrlClick || e.LeftButton != MouseButtonState.Pressed) return;
        var cur = PointToScreen(e.GetPosition(this)); // pixel fisici
        double dx = cur.X - _downScreen.X, dy = cur.Y - _downScreen.Y;
        if (!_dragging && (Math.Abs(dx) + Math.Abs(dy)) / Native.DpiScale(this) < 4) return;
        if (!_dragging)
        {
            _dragging = true;
            // testa selezionata con altre: si muovono tutte insieme, ognuna dalla sua posizione di partenza
            if (_app.Selected.Count > 1 && _app.Selected.Contains(_host))
                _group = _app.Selected.Where(h => h != _host).Select(h => { var pr = h.Anchor.PixelRect; return (h.Anchor, pr.X, pr.Y); }).ToList();
        }
        // l'icona non può mai uscire dall'area del desktop, nemmeno durante il trascinamento
        var (x, y) = Clamp(_downX + dx, _downY + dy);
        Native.MoveTo(this, x, y);
        if (_group != null) foreach (var (w, gx, gy) in _group) w.MoveNoSave(gx + dx, gy + dy);
    }

    void OnUp(object s, MouseButtonEventArgs e)
    {
        if (!_pressed) return;
        _pressed = false; _img.ReleaseMouseCapture();
        if (_ctrlClick) { _ctrlClick = false; _app.ToggleSelect(_host); return; } // Ctrl+clic: aggiunge/toglie dalla selezione
        if (_dragging)
        {
            _dragging = false;
            SavePosition();
            _host.Bar.AnchorMoved(); // a barra aperta: lato e posizione si aggiornano al rilascio
            if (_group != null) foreach (var (w, _, _) in _group) { w.SavePosition(); w._host.Bar.AnchorMoved(); }
            _group = null;
        }
        else if (_app.Selected.Count > 1 && _app.Selected.Contains(_host)) _app.ToggleSelectedBars(_host); // apre/chiude tutte le selezionate
        else _app.ToggleBar(_host);
    }

    /// <summary>Ogni Launcher ricorda la propria posizione (pixel fisici) e la ritrova alla riapertura.</summary>
    public void SavePosition()
    {
        var r = PixelRect;
        if (r.IsEmpty) return;
        _host.RefreshDir(); // la testa può cambiare (immagine propria per sinistra/basso/alto) secondo la metà del monitor in cui sta
        _host.Model.Position.X = r.X;
        _host.Model.Position.Y = r.Y;
        _app.ConfigService.RequestSave();
        _app.PositionChanged();
    }

    /// <summary>Limita una posizione (pixel) all'area di lavoro del monitor che contiene il centro dell'icona.</summary>
    (double x, double y) Clamp(double x, double y)
    {
        double kd = Math.Max(0.5, Native.DpiScale(this));   // si misura la testa, non la finestra (che ha una larghezza minima imposta da Windows)
        double w = _img.Width * kd, h = _img.Height * kd;
        var wa = Native.WorkAreaPx(new Point(x + w / 2, y + h / 2));
        return (Math.Clamp(x, wa.Left, Math.Max(wa.Left, wa.Right - w)), Math.Clamp(y, wa.Top, Math.Max(wa.Top, wa.Bottom - h)));
    }

    /// <summary>Rimette l'icona nella posizione salvata, sempre dentro il desktop.</summary>
    public void PlaceFromModel()
    {
        var (x, y) = Clamp(_host.Model.Position.X, _host.Model.Position.Y);
        Native.MoveTo(this, x, y);
        SavePosition();
    }

    /// <summary>Sposta l'icona in una posizione assoluta (pixel), sempre dentro il desktop.</summary>
    public void MoveToPx(double x, double y)
    {
        var (cx, cy) = Clamp(x, y);
        Native.MoveTo(this, cx, cy);
        SavePosition();
    }

    /// <summary>Sposta (dentro il desktop) senza salvare: usato durante il trascinamento di gruppo.</summary>
    void MoveNoSave(double x, double y)
    {
        var (cx, cy) = Clamp(x, y);
        Native.MoveTo(this, cx, cy);
    }

    /// <summary>Contorno di selezione (Ctrl+clic).</summary>
    public void SetSelected(bool on)
    {
        _sel.BorderBrush = ThemeService.Get("Accent");
        _sel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Mette l'icona al centro di un'area (pixel).</summary>
    public void CenterInPx(Rect area)
    {
        var r = PixelRect;
        double w = r.IsEmpty ? _img.Width * Native.DpiScale(this) : r.Width, h = r.IsEmpty ? _img.Height * Native.DpiScale(this) : r.Height;
        MoveToPx(area.Left + (area.Width - w) / 2, area.Top + (area.Height - h) / 2);
    }

    /// <summary>Fa lampeggiare l'icona per farla individuare sullo schermo.</summary>
    public void Flash()
    {
        Native.RaiseTopmost(this);
        var an = new System.Windows.Media.Animation.DoubleAnimation(1, 0.1, TimeSpan.FromMilliseconds(220))
        {
            AutoReverse = true, RepeatBehavior = new System.Windows.Media.Animation.RepeatBehavior(5),
        };
        an.Completed += (_, _) => { BeginAnimation(OpacityProperty, null); Opacity = 1; };
        BeginAnimation(OpacityProperty, an);
        if (_host.Bar is { IsOpen: true } bar) bar.Flash(); // barra aperta: lampeggia tutto (corpo, icone, ecc.) in sincrono con la testa
    }

    public void ClampToScreen()
    {
        var r = PixelRect;
        if (r.IsEmpty) return;
        var (x, y) = Clamp(r.X, r.Y);
        if (Math.Abs(x - r.X) > 0.5 || Math.Abs(y - r.Y) > 0.5) { Native.MoveTo(this, x, y); SavePosition(); }
    }

    /// <summary>Posizione salvata, dentro il desktop e senza coprire le icone già piazzate (che vengono aggiunte a <paramref name="placed"/>).</summary>
    public void PlaceAvoiding(List<Rect> placed)
    {
        var (x, y) = Clamp(_host.Model.Position.X, _host.Model.Position.Y);
        // si misura la TESTA, non la finestra: Windows impone alla finestra una larghezza minima (166 px a zoom 125% contro 144 della testa), e due teste
        // vicine ma non sovrapposte risulterebbero «sovrapposte» e verrebbero spostate a ogni avvio
        double kd = Math.Max(0.5, Native.DpiScale(this));
        double w = _img.Width * kd, h = _img.Height * kd;
        var wa = Native.WorkAreaPx(new Point(x + w / 2, y + h / 2));
        bool Hit(double px, double py) { var c = new Rect(px + w / 4, py + h / 4, Math.Max(1, w / 2), Math.Max(1, h / 2)); return placed.Any(o => o.IntersectsWith(c)); }   // solo se la coprono davvero: il centro della testa dentro un'altra (le immagini hanno margini trasparenti)
        for (int guard = 0; guard < 400 && Hit(x, y); guard++)
        {
            x += w + 8;
            if (x + w > wa.Right) { x = wa.Left; y -= h + 8; if (y < wa.Top) y = wa.Bottom - h; }
        }
        Native.MoveTo(this, x, y);
        SavePosition();
        placed.Add(new Rect(x, y, w, h));
    }

    ContextMenu BuildMenu()
    {
        var m = new ContextMenu();
        MenuItem Mi(string t, Action a) { var i = new MenuItem { Header = t }; i.Click += (_, _) => a(); return i; }
        m.Items.Add(Mi(Loc.T("menu.toggle"), () => _app.ToggleBar(_host)));
        m.Items.Add(Mi(Loc.T("menu.settings"), () => _app.ShowSettings(0, _host)));
        m.Items.Add(Mi(Loc.T("menu.about"), _app.ShowAbout));
        m.Items.Add(new Separator());
        m.Items.Add(Mi(Loc.T("menu.exit"), _app.Exit));
        return m;
    }

    /// <summary>Con le Impostazioni aperte: numero del launcher (come nella lista); quello selezionato è evidenziato.</summary>
    public void ShowBadge(int number, bool selected)
    {
        _badgeText.Text = number.ToString();
        _badge.Background = selected ? ThemeService.Get("Accent") : new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));
        _badge.BorderBrush = selected ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA));
        _badge.Visibility = Visibility.Visible;
    }

    public void HideBadge() => _badge.Visibility = Visibility.Collapsed;

    public void ForceClose() => Close();

    public void RaiseOnTop() => Native.RaiseTopmost(this);
}
