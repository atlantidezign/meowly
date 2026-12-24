using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Meowly.Views;

/// <summary>Splash di avvio: solo il logo (Assets/naming.png) con sfondo trasparente, al centro dello schermo principale.
/// Si mostra subito (prima di caricare config, skin e finestre) e sfuma via quando l'app è pronta.</summary>
public sealed class SplashWindow : Window
{
    readonly DateTime _shown = DateTime.UtcNow;
    const int MinVisibleMs = 900;

    public SplashWindow()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize;
        IsHitTestVisible = false; SizeToContent = SizeToContent.WidthAndHeight;
        // proporzionale all'area di lavoro (11% della larghezza) con minimo e massimo; unità WPF, quindi già DPI-aware
        double W = Math.Clamp(SystemParameters.WorkArea.Width * 0.11, 150, 240), H = W * 442 / 1221;
        Content = new Image { Source = Imaging.FromResource("Assets/naming.png"), Width = W, Height = H, Stretch = Stretch.Uniform };
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = (SystemParameters.WorkArea.Width - W) / 2 + SystemParameters.WorkArea.Left;
        Top = (SystemParameters.WorkArea.Height - H) / 2 + SystemParameters.WorkArea.Top;
    }

    /// <summary>Mostra la splash e la disegna davvero prima di restituire il controllo (l'avvio che segue blocca il thread UI).</summary>
    public static SplashWindow? ShowNow()
    {
        try
        {
            var s = new SplashWindow();
            s.Show();
            s.Dispatcher.Invoke(DispatcherPriority.Render, new Action(() => { }));
            return s;
        }
        catch { return null; }   // la splash è solo cosmetica: mai bloccare l'avvio
    }

    /// <summary>Resta visibile almeno un attimo, poi dissolve e chiude.</summary>
    public void FadeOutAndClose()
    {
        int wait = Math.Max(0, MinVisibleMs - (int)(DateTime.UtcNow - _shown).TotalMilliseconds);
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(1, wait)) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(350));
            a.Completed += (_, _) => { try { Close(); } catch { } };
            BeginAnimation(OpacityProperty, a);
        };
        t.Start();
    }
}
