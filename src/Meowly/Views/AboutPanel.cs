using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>Contenuto della scheda «?» delle Impostazioni: logo, versione, crediti e il pulsante per il manuale utente.</summary>
public static class AboutPanel
{
    public static UIElement Build(Action openManual)
    {
        var root = new StackPanel { Margin = new Thickness(28), Width = 340, HorizontalAlignment = HorizontalAlignment.Center };
        const double W = 320, H = W * 442 / 1221;
        root.Children.Add(new Image { Source = Imaging.FromResource("Assets/naming.png"), Width = W, Height = H, Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) });
        root.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("about.tagline"), HorizontalAlignment = HorizontalAlignment.Center }));
        root.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("about.version", "1.0.0"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 14) }));

        var atlas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        atlas.Children.Add(new Image { Source = Imaging.FromResource("Assets/author.png"), Width = 34, Height = 34 });
        var credit = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        credit.Children.Add(Ui.Dim(new TextBlock { Text = Loc.T("about.credit") }));
        const string url = "https://github.com/atlantidezign/meowly";
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(url)) { NavigateUri = new Uri(url) };
        link.RequestNavigate += (s, e) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { }
            e.Handled = true;
        };
        credit.Children.Add(new TextBlock(link));
        atlas.Children.Add(credit);
        root.Children.Add(atlas);

        var manual = Ui.Btn(Loc.T("man.open"), openManual, 220);
        manual.HorizontalAlignment = HorizontalAlignment.Center;
        manual.Margin = new Thickness(0, 36, 0, 0);
        root.Children.Add(manual);
        return root;
    }
}
