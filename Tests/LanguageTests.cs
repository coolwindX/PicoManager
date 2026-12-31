using System.Reflection;
using PicoManager;

internal static class LanguageTests
{
    public static void Run(Action<bool> expect, Action<Action, string> reject)
    {
        var dir = Directory.CreateTempSubdirectory("PicoManager-language-");
        string path = Path.Combine(dir.FullName, "language.txt");
        LanguageSettings Load(string locale) => new(path, locale);
        try
        {
            foreach (var locale in new[] { "zh", "zh-CN", "zh-Hans-SG", "ZH-TW" })
                expect(Load(locale) is { Choice: LanguageChoice.System, Tag: "zh-CN" });
            foreach (var locale in new[] { "en-US", "en-GB", "fr-CA", "ja-JP", "zhx", "" })
                expect(Load(locale) is { Choice: LanguageChoice.System, Tag: "en-US" });

            var language = LanguageSettings.Current = Load("zh-CN");
            expect(Ui.Settings == "安全设置");
            expect(language.Select(LanguageChoice.English));
            expect(Load("zh-CN") is { Choice: LanguageChoice.English, Chinese: false });
            expect(Ui.Settings == "Security settings" && Ui.Minutes(1) == "1 minute" && Ui.Minutes(2) == "2 minutes");
            reject(() => DeviceError.Check(0x32), "blocked");
            reject(() => OathSession.ValidateNewPassword("12345", "12345"), "6 characters");
            expect(Ui.CardStatus(0x6982).Contains("6982"));
            var account = new OathAccount("示例:alice", 0x21, 0);
            expect(account.Supported && account.Name == "示例:alice");
            expect(!new OathAccount("example", 0x29, 0).Supported);

            // Exercise every label, warning and formatted message in both languages.
            var catalog = typeof(Ui).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(m => m.ReturnType == typeof(string)).ToArray();
            string Read(MethodInfo m) => (string)m.Invoke(null, m.GetParameters()
                .Select(p => p.ParameterType == typeof(string) ? "test" : Activator.CreateInstance(p.ParameterType)).ToArray())!;
            var english = catalog.Select(Read).ToArray();
            expect(english.All(t => !string.IsNullOrWhiteSpace(t) && !t.Any(c => c >= '一' && c <= '龥')));
            expect(language.Select(LanguageChoice.SimplifiedChinese));
            expect(Load("fr-FR") is { Choice: LanguageChoice.SimplifiedChinese, Chinese: true });
            expect(catalog.Select(Read).Zip(english).All(pair => !string.IsNullOrWhiteSpace(pair.First) && pair.First != pair.Second));
            expect(account.Supported && account.Name == "示例:alice");
            expect(language.Select(LanguageChoice.System) && language.Chinese);
            expect(!Load("de-DE").Chinese);
            File.WriteAllText(path, "invalid");
            expect(Load("zh-CN") is { Choice: LanguageChoice.System, Chinese: true });
            var readOnly = new LanguageSettings(Path.Combine(path, "child"), "en");
            expect(!readOnly.Select(LanguageChoice.SimplifiedChinese) && readOnly.Chinese);
        }
        finally
        {
            // The existing device error assertions use the original Chinese messages.
            LanguageSettings.Current = Load("zh-CN");
            dir.Delete(recursive: true);
        }
    }
}
