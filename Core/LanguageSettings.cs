using System.Globalization;

namespace PicoManager;

public enum LanguageChoice { System, English, SimplifiedChinese }

public sealed class LanguageSettings
{
    // Capture Windows' UI language before applying any app preference. Changing
    // the display language must never affect parsing, OTP values or user data.
    public static LanguageSettings Current { get; internal set; } = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PicoManager", "language.txt"), CultureInfo.CurrentUICulture.Name);

    private readonly string path;
    private readonly bool systemChinese;
    public LanguageChoice Choice { get; private set; }
    public bool Chinese => Choice == LanguageChoice.SimplifiedChinese ||
        (Choice == LanguageChoice.System && systemChinese);
    public string Tag => Chinese ? "zh-CN" : "en-US";

    internal LanguageSettings(string path, string systemLanguage)
    {
        this.path = path;
        systemChinese = systemLanguage.Split('-')[0].Equals("zh", StringComparison.OrdinalIgnoreCase);
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length <= 32)
                Choice = File.ReadAllText(path).Trim() switch
                {
                    "en" => LanguageChoice.English,
                    "zh-CN" => LanguageChoice.SimplifiedChinese,
                    _ => LanguageChoice.System
                };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public bool Select(LanguageChoice choice)
    {
        string value = choice switch
        {
            LanguageChoice.System => "system",
            LanguageChoice.English => "en",
            LanguageChoice.SimplifiedChinese => "zh-CN",
            _ => throw new ArgumentOutOfRangeException(nameof(choice))
        };
        Choice = choice;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, value);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
