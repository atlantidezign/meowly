using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace Meowly.Services;

/// <summary>
/// Tema dell'interfaccia (chiaro / scuro / come il sistema). I colori sono pennelli condivisi: cambiando il loro colore
/// tutte le finestre aperte si aggiornano subito. Gli stili dei controlli sono in Themes/Controls.xaml.
/// </summary>
public static class ThemeService
{
    static readonly Dictionary<string, SolidColorBrush> Brushes = new();
    public static event Action? Changed;
    public static string Mode { get; private set; } = "system";
    public static bool IsDark { get; private set; }

    // chiavi: WindowBg, Panel, Text, Sub, Border, Button, Hover, Pressed, Accent, AccentText
    static readonly string[] Keys = { "WindowBg", "Panel", "Text", "Sub", "Border", "Button", "Hover", "Pressed", "Accent", "AccentText" };
    static readonly string[] Light = { "#F3F4F6", "#FFFFFF", "#1F2937", "#6B7280", "#C9CED6", "#FFFFFF", "#E5E7EB", "#D1D5DB", "#8A6A4F", "#FFFFFF" };
    static readonly string[] Dark = { "#202124", "#2B2C2F", "#E8EAED", "#9AA0A6", "#4A4C50", "#35363A", "#404247", "#4F5156", "#A97F5A", "#FFFFFF" };

    static ThemeService() => SetColors(false);

    public static SolidColorBrush Get(string key) => Brushes[key];

    /// <summary>
    /// Crea i pennelli del tema (congelati: WPF li congela comunque quando finiscono negli stili) e li registra nelle risorse
    /// dell'applicazione. Per cambiare tema si sostituiscono i pennelli: chi li usa con DynamicResource si aggiorna da solo.
    /// </summary>
    static void SetColors(bool dark)
    {
        var p = dark ? Dark : Light;
        for (int i = 0; i < Keys.Length; i++)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(p[i])); b.Freeze();
            Brushes[Keys[i]] = b;
        }
        var res = Application.Current?.Resources;
        if (res == null) return;
        foreach (var k in Keys) res["Theme" + k] = Brushes[k];
        // i controlli standard prendono i colori di sistema: li facciamo coincidere con il tema
        res[SystemColors.WindowBrushKey] = Brushes["Panel"];
        res[SystemColors.WindowTextBrushKey] = Brushes["Text"];
        res[SystemColors.ControlBrushKey] = Brushes["WindowBg"];
        res[SystemColors.ControlTextBrushKey] = Brushes["Text"];
        res[SystemColors.MenuBrushKey] = Brushes["Panel"];
        res[SystemColors.MenuTextBrushKey] = Brushes["Text"];
        res[SystemColors.GrayTextBrushKey] = Brushes["Sub"];
        res[SystemColors.HighlightBrushKey] = Brushes["Accent"];
        res[SystemColors.HighlightTextBrushKey] = Brushes["AccentText"];
        res[SystemColors.InactiveSelectionHighlightBrushKey] = Brushes["Hover"];
        res[SystemColors.InactiveSelectionHighlightTextBrushKey] = Brushes["Text"];
    }

    /// <summary>Da chiamare una volta all'avvio, dopo la creazione dell'Application.</summary>
    public static void Init(string mode)
    {
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((s, _) => { if (s is Window w && !w.AllowsTransparency) ApplyTitleBar(w); }));
        SystemEvents.UserPreferenceChanged += (_, _) =>
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => { if (Mode == "system") Apply(Mode); }));
        Apply(mode);
    }

    /// <summary>"system" | "light" | "dark".</summary>
    public static void Apply(string mode)
    {
        Mode = mode is "light" or "dark" ? mode : "system";
        bool dark = Mode == "dark" || (Mode == "system" && SystemUsesDark());
        IsDark = dark;
        SetColors(dark);
        if (Application.Current != null)
            foreach (Window w in Application.Current.Windows) if (!w.AllowsTransparency) ApplyTitleBar(w);
        Changed?.Invoke();
    }

    static bool SystemUsesDark()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    static void ApplyTitleBar(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        int v = IsDark ? 1 : 0;
        if (DwmSetWindowAttribute(h, 20, ref v, sizeof(int)) != 0) DwmSetWindowAttribute(h, 19, ref v, sizeof(int));
    }
}
