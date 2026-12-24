using System;
using System.Windows;
using Meowly.Services;
using WF = System.Windows.Forms;

namespace Meowly.Services;

/// <summary>Icona nella System Tray con menu contestuale (un voce per ogni launcher).</summary>
public sealed class TrayService : IDisposable
{
    readonly WF.NotifyIcon _icon;
    readonly AppController _app;

    public TrayService(AppController app)
    {
        _app = app;
        System.Drawing.Icon? ico = null;
        try
        {
            var sri = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/meowly.ico"));
            if (sri != null) ico = new System.Drawing.Icon(sri.Stream);
        }
        catch { }

        _icon = new WF.NotifyIcon { Text = "Meowly", Icon = ico ?? System.Drawing.SystemIcons.Application };
        _icon.MouseClick += (_, e) => { if (e.Button == WF.MouseButtons.Left) app.ToggleFirstBar(); };
        Rebuild();
        ThemeService.Changed += Rebuild;
    }

    /// <summary>Ricostruisce il menu (cambio lingua, launcher aggiunti/rinominati/eliminati).</summary>
    public void Rebuild()
    {
        var menu = new WF.ContextMenuStrip();
        if (ThemeService.IsDark)
        {   // menu della tray scuro (è un controllo WinForms, non WPF)
            menu.Renderer = new WF.ToolStripProfessionalRenderer(new DarkColors());
            menu.BackColor = System.Drawing.Color.FromArgb(0x2B, 0x2C, 0x2F);
            menu.ForeColor = System.Drawing.Color.FromArgb(0xE8, 0xEA, 0xED);
        }
        foreach (var h in _app.Hosts)
        {
            var host = h;
            menu.Items.Add(host.Model.DisplayName, null, (_, _) => _app.ToggleBar(host));
        }
        if (_app.Hosts.Count > 0) menu.Items.Add(new WF.ToolStripSeparator());
        menu.Items.Add(Loc.T("menu.settings"), null, (_, _) => _app.ShowSettings());
        menu.Items.Add(Loc.T("menu.about"), null, (_, _) => _app.ShowAbout());
        menu.Items.Add(new WF.ToolStripSeparator());
        menu.Items.Add(Loc.T("menu.exit"), null, (_, _) => _app.Exit());
        var old = _icon.ContextMenuStrip;
        _icon.ContextMenuStrip = menu;
        old?.Dispose();
    }

    public bool Visible { get => _icon.Visible; set => _icon.Visible = value; }

    sealed class DarkColors : WF.ProfessionalColorTable
    {
        static readonly System.Drawing.Color Bg = System.Drawing.Color.FromArgb(0x2B, 0x2C, 0x2F), Hot = System.Drawing.Color.FromArgb(0x40, 0x42, 0x47), Line = System.Drawing.Color.FromArgb(0x4A, 0x4C, 0x50);
        public override System.Drawing.Color ToolStripDropDownBackground => Bg;
        public override System.Drawing.Color ImageMarginGradientBegin => Bg;
        public override System.Drawing.Color ImageMarginGradientMiddle => Bg;
        public override System.Drawing.Color ImageMarginGradientEnd => Bg;
        public override System.Drawing.Color MenuItemSelected => Hot;
        public override System.Drawing.Color MenuItemSelectedGradientBegin => Hot;
        public override System.Drawing.Color MenuItemSelectedGradientEnd => Hot;
        public override System.Drawing.Color MenuItemBorder => Hot;
        public override System.Drawing.Color MenuBorder => Line;
        public override System.Drawing.Color SeparatorDark => Line;
        public override System.Drawing.Color SeparatorLight => Line;
    }

    public void Dispose() { ThemeService.Changed -= Rebuild; _icon.Visible = false; _icon.Dispose(); }
}
