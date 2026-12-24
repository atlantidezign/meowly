using System;
using Meowly.Models;
using Meowly.Services;
using Meowly.Views;

namespace Meowly;

/// <summary>Un Launcher in esecuzione: il suo modello + la finestra dell'icona + la finestra della barra.</summary>
public sealed class LauncherHost
{
    public LauncherModel Model { get; }
    public AnchorWindow Anchor { get; }
    public BarWindow Bar { get; }
    public bool IsVertical => Model.Orientation == "vertical" && Model.Type != "folders"; // le cartelle sono sempre orizzontali

    /// <summary>Verso di apertura della barra, deciso dalla posizione della testa nel suo monitor: orizzontale = Right (testa nella metà sinistra) o Left;
    /// verticale = Down (testa nella metà alta) o Up.</summary>
    public SkinMode Dir { get; private set; } = SkinMode.Right;

    /// <summary>La skin (testa + barra) per il verso corrente.</summary>
    public Skin Skin => SkinService.Get(Model.Skin, Normalize(Dir));

    SkinMode Normalize(SkinMode d) => IsVertical ? (d is SkinMode.Up or SkinMode.Down ? d : SkinMode.Down) : (d is SkinMode.Left or SkinMode.Right ? d : SkinMode.Right);

    /// <summary>Ricalcola il verso dalla posizione dell'icona. Se cambia (e <paramref name="applyHead"/>) aggiorna subito la testa. Ritorna true se è cambiato.</summary>
    public bool RefreshDir(bool applyHead = true)
    {
        var r = Anchor.PixelRect;
        var d = Normalize(Dir);
        if (!r.IsEmpty)
        {
            var c = new System.Windows.Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            var wa = Native.WorkAreaPx(c);
            d = IsVertical ? (c.Y > wa.Top + wa.Height / 2 ? SkinMode.Up : SkinMode.Down) : (c.X > wa.Left + wa.Width / 2 ? SkinMode.Left : SkinMode.Right);
        }
        if (d == Dir) return false;
        Dir = d;
        if (applyHead) Anchor.ApplySkin();
        return true;
    }

    public LauncherHost(AppController app, LauncherModel model)
    {
        Model = model;
        Bar = new BarWindow(app, this);
        Anchor = new AnchorWindow(app, this);
    }

    public void Show() => Anchor.Show();

    /// <summary>La skin è cambiata: ricarica icona e barra.</summary>
    public void ApplySkin()
    {
        RefreshDir(false);
        Anchor.ApplySkin();
        Bar.ApplySkin();
    }

    public void Close()
    {
        try { Bar.ForceClose(); } catch { }
        try { Anchor.ForceClose(); } catch { }
    }
}
