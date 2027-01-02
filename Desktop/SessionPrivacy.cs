namespace PicoManager;

// A remote desktop can connect before SM_REMOTESESSION changes. A disconnect
// alone does not transfer the session back to the physical console.
internal sealed class SessionPrivacy
{
    internal const nuint ConsoleConnect = 1, RemoteConnect = 3, RemoteDisconnect = 4;
    private bool waitingForConsole;
    private long? lastRemote;

    internal bool MustHide(bool remote, long now, nuint notification = 0)
    {
        if (notification == RemoteConnect) waitingForConsole = true;
        if (notification == ConsoleConnect) waitingForConsole = false;
        if (remote || waitingForConsole)
        {
            lastRemote = now;
            return true;
        }
        // Avoid showing a frame in the middle of a desktop transition.
        return lastRemote is long last && now - last < 1000;
    }
}
