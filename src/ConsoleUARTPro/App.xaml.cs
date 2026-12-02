using System;
using System.IO;
using System.Windows;
namespace ConsoleUARTPro;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            Report(args.Exception);
            Shutdown(1);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => WriteLog(args.ExceptionObject.ToString() ?? "Unknown error");
        try { base.OnStartup(e); }
        catch (Exception ex) { Report(ex); Shutdown(1); }
    }
    static string WriteLog(string error)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ConsoleUARTPro", "startup-error.log");
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.AppendAllText(path, DateTimeOffset.Now.ToString("O") + Environment.NewLine + error + Environment.NewLine); return path; }
        catch { return "Log could not be saved."; }
    }
    static void Report(Exception ex)
    {
        var path = WriteLog(ex.ToString());
        MessageBox.Show(ex.GetBaseException().Message + "\n\nDiagnostic log: " + path, "Console UART Pro error", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
