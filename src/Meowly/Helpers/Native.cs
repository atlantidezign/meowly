using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Meowly;

public static class Native
{
    const int GWL_EXSTYLE = -20;
    const int WS_EX_TOOLWINDOW = 0x80;
    const int WS_EX_APPWINDOW = 0x40000;
    const int WS_EX_NOACTIVATE = 0x08000000;
    static readonly IntPtr HWND_TOPMOST = new(-1), HWND_TOP = IntPtr.Zero;
    /// <summary>Opzione "sempre in primo piano": se falsa le finestre dei launcher sono normali.</summary>
    public static bool AlwaysOnTop = true;
    const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10;

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

    /// <summary>Nasconde la finestra da Alt+Tab.</summary>
    public static void HideFromAltTab(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        int ex = GetWindowLong(h, GWL_EXSTYLE);
        SetWindowLong(h, GWL_EXSTYLE, (ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW);
    }

    /// <summary>Hide from Alt+Tab e non attivabile: un clic non la porta mai davanti alle altre finestre topmost (es. l'ancora).</summary>
    public static void MakeNoActivate(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        int ex = GetWindowLong(h, GWL_EXSTYLE);
        SetWindowLong(h, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
    }

    /// <summary>Attiva/disattiva "non attivabile": serve alla barra solo mentre si scrive nel campo di ricerca (la tastiera ha bisogno di una finestra attiva).</summary>
    public static void SetActivatable(Window w, bool activatable)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        int ex = GetWindowLong(h, GWL_EXSTYLE);
        SetWindowLong(h, GWL_EXSTYLE, activatable ? ex & ~WS_EX_NOACTIVATE : ex | WS_EX_NOACTIVATE);
    }

    const int WM_WINDOWPOSCHANGING = 0x0046;
    [StructLayout(LayoutKind.Sequential)]
    struct WINDOWPOS { public IntPtr hwnd, hwndInsertAfter; public int x, y, cx, cy; public uint flags; }

    /// <summary>
    /// Garantisce l'ordine: <paramref name="w"/> sta sempre subito SOTTO la finestra restituita da <paramref name="above"/>,
    /// qualunque cosa faccia WPF o Windows (attivazione, Show, Topmost...). Intercetta ogni cambio di z-order.
    /// </summary>
    public static void KeepBelow(Window w, Func<Window?> above)
    {
        var src = (HwndSource?)PresentationSource.FromVisual(w) ?? HwndSource.FromHwnd(new WindowInteropHelper(w).Handle);
        src?.AddHook((IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
        {
            if (msg == WM_WINDOWPOSCHANGING)
            {
                var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
                var top = above();
                var th = top == null ? IntPtr.Zero : new WindowInteropHelper(top).Handle;
                if ((pos.flags & SWP_NOZORDER) == 0 && th != IntPtr.Zero && th != hwnd)
                {
                    pos.hwndInsertAfter = th;
                    Marshal.StructureToPtr(pos, lParam, false);
                }
            }
            return IntPtr.Zero;
        });
    }

    /// <summary>Riporta la finestra in cima alla banda topmost senza attivarla.</summary>
    public static void RaiseTopmost(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h != IntPtr.Zero) SetWindowPos(h, AlwaysOnTop ? HWND_TOPMOST : HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    const uint SWP_NOZORDER = 4;

    /// <summary>Posiziona e dimensiona la finestra in pixel fisici (nessuna conversione tra monitor con DPI diversi). False se la finestra non ha ancora un handle.</summary>
    public static bool SetBoundsPx(Window w, double x, double y, double wPx, double hPx)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return false;
        SetWindowPos(h, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(wPx), (int)Math.Round(hPx), SWP_NOZORDER | SWP_NOACTIVATE);
        return true;
    }

    /// <summary>Posizione e dimensione reali della finestra in pixel fisici (coordinate del desktop virtuale).</summary>
    public static Rect GetRectPx(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        return h != IntPtr.Zero && GetWindowRect(h, out var r) ? new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top) : Rect.Empty;
    }

    /// <summary>Sposta la finestra in pixel fisici: nessuna ambiguità tra monitor con DPI diversi.</summary>
    public static void MoveTo(Window w, double xPx, double yPx)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h != IntPtr.Zero) SetWindowPos(h, IntPtr.Zero, (int)Math.Round(xPx), (int)Math.Round(yPx), 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    /// <summary>Area di lavoro (pixel fisici, senza barra delle applicazioni) del monitor che contiene il punto, o il più vicino.</summary>
    public static Rect WorkAreaPx(Point px)
    {
        var a = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)px.X, (int)px.Y)).WorkingArea;
        return new Rect(a.Left, a.Top, a.Width, a.Height);
    }

    /// <summary>Area di lavoro (in DIP) del monitor che contiene il punto dato (in DIP).</summary>
    public static Rect WorkArea(Window w, Point dipPoint)
    {
        var src = PresentationSource.FromVisual(w);
        double sx = src?.CompositionTarget?.TransformToDevice.M11 ?? 1, sy = src?.CompositionTarget?.TransformToDevice.M22 ?? 1;
        var scr = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)(dipPoint.X * sx), (int)(dipPoint.Y * sy)));
        var a = scr.WorkingArea;
        return new Rect(a.Left / sx, a.Top / sy, a.Width / sx, a.Height / sy);
    }

    public static double DpiScale(System.Windows.Media.Visual v) => System.Windows.Media.VisualTreeHelper.GetDpi(v).DpiScaleX;
}
