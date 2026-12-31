using System.Globalization;

namespace PicoManager;

// A shared deadline for the selected device. UI focus, navigation, and a second
// unlocked view never extend the first session's lifetime.
public sealed class AutoLock
{
    public const int DefaultSeconds = 120;
    public static IReadOnlyList<int> Options { get; } = Array.AsReadOnly<int>([30, 60, 120, 300]);
    private readonly Func<long> milliseconds;
    private readonly string path;
    private long? started;
    public int Seconds { get; private set; } = DefaultSeconds;
    public bool Expired => started is long start && milliseconds() - start >= Seconds * 1000L;

    public AutoLock() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PicoManager", "lock-seconds.txt"), () => Environment.TickCount64) { }

    internal AutoLock(string path, Func<long> milliseconds)
    {
        this.milliseconds = milliseconds;
        this.path = path;
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length <= 16 &&
                int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int saved) &&
                Options.Contains(saved)) Seconds = saved;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public void Begin() => started ??= milliseconds();
    public void End() => started = null;

    public bool SetSeconds(int seconds)
    {
        if (!Options.Contains(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        Seconds = seconds;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, seconds.ToString(CultureInfo.InvariantCulture));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
