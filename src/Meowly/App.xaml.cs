using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace Meowly;

public partial class App : Application
{
    Mutex? _mutex;
    EventWaitHandle? _wake;
    AppController? _controller;
    bool _started;

    static App()
    {   // qualsiasi errore, anche durante il caricamento degli stili, finisce in un messaggio e in crash.log (mai un'app che "non parte" in silenzio)
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportCrash(e.ExceptionObject as Exception);
    }

    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            ReportCrash(e.Exception); e.Handled = true;
            if (!_started) Shutdown(1); // errore durante l'avvio: meglio chiudere che restare in vita senza finestre
        };
    }

    static void ReportCrash(Exception? ex)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Meowly");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "crash.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n\r\n");
            MessageBox.Show("Meowly ha avuto un errore / Meowly hit an error:\n\n" + (ex?.Message ?? "?") + "\n\n" + Path.Combine(dir, "crash.log"),
                "Meowly", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch { }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _mutex = new Mutex(true, "Meowly.SingleInstance.v1", out bool isNew);
        if (!isNew)
        {   // già in esecuzione: avvisa l'istanza attiva (che fa lampeggiare le icone) invece di sparire in silenzio
            try { EventWaitHandle.OpenExisting("Meowly.Wake.v1").Set(); } catch { }
            Shutdown(); return;
        }
#if EDITOR_BUILD
        SessionEnding += (_, a) => { if (!Meowly.Views.SkinEditorWindow.ConfirmClose()) a.Cancel = true; };   // spegnimento/disconnessione di Windows con modifiche non salvate nell'editor skin
#endif
        var splash = Meowly.Views.SplashWindow.ShowNow();   // logo trasparente subito, prima del caricamento
        _controller = new AppController();
        _controller.Start(e.Args);
        _started = true;
        splash?.FadeOutAndClose();
        _wake = new EventWaitHandle(false, EventResetMode.AutoReset, "Meowly.Wake.v1");
        var t = new Thread(() =>
        {
            while (_wake.WaitOne()) Dispatcher.BeginInvoke(new Action(() => _controller?.ShowAllLaunchers()));
        }) { IsBackground = true };
        t.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
