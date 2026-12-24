using System;
using Microsoft.Win32;

namespace Meowly.Services;

/// <summary>Avvio automatico con Windows tramite HKCU\...\Run.</summary>
public static class StartupService
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "Meowly";

    public static bool IsEnabled()
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey);
        return k?.GetValue(ValueName) != null;
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
            {
                var exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe)) k.SetValue(ValueName, $"\"{exe}\"");
            }
            else k.DeleteValue(ValueName, false);
        }
        catch { /* registro non accessibile */ }
    }
}
