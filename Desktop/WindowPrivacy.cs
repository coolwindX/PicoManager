using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace PicoManager;

// Protect the HWND before its first frame, including the diagnostic window.
// Display affinity covers compatible capture APIs. RDP and session shadowing
// also need an explicit local-session check.
internal sealed class WindowPrivacy
{
    private const uint WDA_EXCLUDEFROMCAPTURE = 0x11;
    private const int SM_REMOTESESSION = 0x1000, SM_REMOTECONTROL = 0x2001;
    private const uint WM_WTSSESSION_CHANGE = 0x02B1;

    private readonly Window window;
    private readonly nint hwnd;
    private readonly SubclassProc callback;
    private readonly DispatcherTimer monitor = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private bool subclassed, registered, hidden, closed;
    private readonly SessionPrivacy session = new();

    internal WindowPrivacy(Window window)
    {
        this.window = window;
        hwnd = WindowNative.GetWindowHandle(window);
        callback = OnMessage;
    }

    internal static bool Remote => GetSystemMetrics(SM_REMOTESESSION) != 0 ||
        GetSystemMetrics(SM_REMOTECONTROL) != 0 || Windows.System.RemoteDesktop.InteractiveSession.IsRemote;

    internal bool Start()
    {
        if (!Protect()) return false;
        // Session notifications react immediately. Retain the periodic check
        // because Remote Desktop Services may not yet be ready at logon.
        subclassed = SetWindowSubclass(hwnd, callback, 1, 0);
        registered = subclassed && WTSRegisterSessionNotification(hwnd, 0);
        if (!registered) Startup.Log("Using periodic remote session checks");
        window.Closed += (_, _) =>
        {
            closed = true;
            monitor.Stop();
            if (registered) WTSUnRegisterSessionNotification(hwnd);
            if (subclassed) RemoveWindowSubclass(hwnd, callback, 1);
        };
        window.Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated) Check();
        };
        monitor.Tick += (_, _) => Check();
        monitor.Start();
        return true;
    }

    private bool Protect()
    {
        if (hwnd == 0 || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) ||
            !SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE))
        {
            Startup.Log($"Capture exclusion failed (Win32 {Marshal.GetLastPInvokeError()})");
            return false;
        }
        // Windows can decline readback for some non-layered HWNDs. A successful
        // setter is authoritative there. Reject an explicit weaker value.
        bool readable = GetWindowDisplayAffinity(hwnd, out uint value);
        if (readable && value != WDA_EXCLUDEFROMCAPTURE)
        {
            Startup.Log($"Unexpected display affinity 0x{value:X}");
            return false;
        }
        Startup.Log(readable ? "Capture exclusion verified (0x11)" : "Capture exclusion applied (0x11)");
        return true;
    }

    private nint OnMessage(nint handle, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (!closed && message == WM_WTSSESSION_CHANGE)
        {
            // Keep XAML calls out of the native window procedure.
            try { window.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.High, () => Check(wParam)); }
            catch (Exception ex) { Startup.Error("Session notification", ex); }
        }
        return DefSubclassProc(handle, message, wParam, lParam);
    }

    private void Check(nuint notification = 0)
    {
        if (closed) return;
        if (session.MustHide(Remote, Environment.TickCount64, notification))
        {
            if (!hidden) Conceal();
            else if (window.Visible) window.AppWindow.Hide();
            return;
        }
        if (hidden)
        {
            if (window is MainWindow { CanRestoreLocally: false }) return;
            if (!Protect()) { StopUnprotected(); return; }
            if (window is MainWindow main) main.RestoreLocally();
            hidden = false;
            window.AppWindow.Show(false);
        }
        else if (GetWindowDisplayAffinity(hwnd, out uint affinity) && affinity != WDA_EXCLUDEFROMCAPTURE)
        {
            Conceal();
            if (!Protect()) StopUnprotected();
        }
    }

    private void Conceal()
    {
        hidden = true;
        window.AppWindow.Hide();
        if (window is MainWindow main) main.SuspendForPrivacy();
    }

    private void StopUnprotected()
    {
        closed = true;
        monitor.Stop();
        ReportFailure();
        window.Close();
    }

    internal static void ReportFailure()
    {
        if (!Remote) MessageBoxW(0, Ui.CaptureFailed, Ui.WindowTitle, 0x10);
    }

    private delegate nint SubclassProc(nint hwnd, uint msg, nuint wParam, nint lParam, nuint id, nuint data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowDisplayAffinity(nint hwnd, uint affinity);
    [DllImport("user32.dll")]
    private static extern bool GetWindowDisplayAffinity(nint hwnd, out uint affinity);
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(nint hwnd, string text, string caption, uint type);
    [DllImport("wtsapi32.dll")]
    private static extern bool WTSRegisterSessionNotification(nint hwnd, uint flags);
    [DllImport("wtsapi32.dll")]
    private static extern bool WTSUnRegisterSessionNotification(nint hwnd);
    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(nint hwnd, SubclassProc proc, nuint id, nuint data);
    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc proc, nuint id);
    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint hwnd, uint msg, nuint wParam, nint lParam);
}
