using System.Runtime.InteropServices;
using Avalonia;
using Velopack;

namespace VPSStudio;

internal static class Program
{
    private const uint ErrorIcon = 0x00000010;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "MessageBoxW")]
    private static extern int ShowMessageBox(IntPtr hWnd, string text, string caption, uint type);

    [STAThread]
    public static void Main(string[] args)
    {
        // Must run before Avalonia initializes so Velopack can handle install/update lifecycle hooks.
        VelopackApp.Build().Run();

        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
        {
            if (eventArgs.ExceptionObject is Exception exception)
                TryWriteStartupLog(exception);
        };

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            var logPath = TryWriteStartupLog(exception);
            var message = "DewVPS Studio could not start." + Environment.NewLine + Environment.NewLine +
                          exception + Environment.NewLine + Environment.NewLine +
                          "A diagnostic log was written to:" + Environment.NewLine + logPath;

            try
            {
                ShowMessageBox(IntPtr.Zero, message, "DewVPS Studio — startup error", ErrorIcon);
            }
            catch
            {
                // The log remains available even if the native Windows message box cannot be shown.
            }
        }
    }

    private static string TryWriteStartupLog(Exception exception)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DewVPS Studio", "Logs");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "startup.log");
            File.AppendAllText(path,
                $"[{DateTimeOffset.Now:O}] Startup failure{Environment.NewLine}{exception}{Environment.NewLine}{new string('-', 72)}{Environment.NewLine}");
            return path;
        }
        catch (Exception logException)
        {
            return $"Could not write the diagnostic log: {logException.Message}";
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
