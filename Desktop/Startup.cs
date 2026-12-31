using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using System.Runtime.InteropServices;

namespace PicoManager;

internal static class Startup
{
    private static readonly object Gate = new();
    private static string? logPath;
    internal static bool Minimal { get; private set; }
    internal static bool Diagnose { get; private set; }

    [DllImport("Microsoft.ui.xaml.dll", ExactSpelling = true)]
    private static extern void XamlCheckProcessRequirements();

    // The SDK module initializer performs bootstrap before the managed entry point.
    [STAThread]
    public static void Main(string[] args)
    {
        Minimal = args.Contains("--minimal");
        Diagnose = Minimal || args.Contains("--diagnose");
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "PicoManager");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "startup.log");
            File.WriteAllText(file, "");
            logPath = file;
        }
        catch (Exception) { /* Diagnostics must never prevent startup. */ }

        Log($"01 PicoManager {typeof(Startup).Assembly.GetName().Version?.ToString(3)} PID={Environment.ProcessId} SDK bootstrap returned; minimal={Minimal}");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Error("CLR", e.ExceptionObject as Exception);
        if (Diagnose)
        {
            foreach (string asset in new[] { "resources.pri", "Microsoft.UI.Xaml.Controls.pri",
                "Microsoft.UI.pri", "Microsoft.WindowsAppRuntime.pri", "Microsoft.UI.Xaml/Assets/NoiseAsset_256x256_PNG.png",
                "Assets/app.ico", "Assets/icon.png", "Assets/key.png" })
                Log($"File {asset}: {File.Exists(Path.Combine(AppContext.BaseDirectory, asset))}");
        }
        try
        {
            Log("02 XamlCheckProcessRequirements");
            XamlCheckProcessRequirements();
            Log("03 WinRT ComWrappers");
            WinRT.ComWrappersSupport.InitializeComWrappers();
            StartApplication();
        }
        catch (Exception ex)
        {
            Error("Main", ex);
            throw;
        }
    }

    private static void StartApplication()
    {
        Log("04 Application.Start");
        Application.Start(_ =>
        {
            Log("05 Application.Start callback");
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            Log("06 Creating App");
            new App();
        });
    }

    internal static void Error(string stage, Exception? ex)
    {
        // Do not record exception messages, arguments, PINs or credential data.
        Log($"{stage}: {ex?.GetType().FullName} HRESULT=0x{ex?.HResult:X8}");
    }

    internal static void Log(string stage)
    {
        if (logPath == null) return;
        try
        {
            lock (Gate)
            {
                using var file = new FileStream(logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                file.Write(System.Text.Encoding.UTF8.GetBytes($"{DateTime.Now:HH:mm:ss.fff} {stage}\r\n"));
                file.Flush(flushToDisk: true);
            }
        }
        catch (Exception) { /* Logging is optional. */ }
    }
}
