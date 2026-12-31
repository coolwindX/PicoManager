using PicoManager;

internal static class AutoLockTests
{
    public static void Run(Action<bool> expect)
    {
        var directory = Directory.CreateTempSubdirectory("PicoManager-lock-");
        string path = Path.Combine(directory.FullName, "lock-seconds.txt");
        long now = 0;
        AutoLock Load() => new(path, () => now);
        try
        {
            var timer = Load();
            expect(timer.Seconds == 120 && !timer.Expired);
            expect(AutoLock.Options.SequenceEqual(new[] { 30, 60, 120, 300 }));
            foreach (var seconds in AutoLock.Options)
            {
                expect(timer.SetSeconds(seconds));
                timer = Load();
                expect(timer.Seconds == seconds && !timer.Expired);
                timer.Begin();
                now += seconds * 1000L - 1;
                expect(!timer.Expired);
                timer.Begin(); // Unlocking a second view does not extend the session.
                now++;
                expect(timer.Expired);
                timer.End();
                now += 600_000;
                expect(!timer.Expired);
            }

            timer.Begin();
            now += 31_000;
            expect(!timer.Expired);
            expect(timer.SetSeconds(30) && timer.Expired);
            timer.End();
            timer.Begin();
            now += 15_000;
            expect(timer.SetSeconds(60) && !timer.Expired);
            now += 45_000;
            expect(timer.Expired);
            try { timer.SetSeconds(0); throw new Exception("Accepted invalid timeout"); }
            catch (ArgumentOutOfRangeException) { expect(timer.Seconds == 60); }

            File.WriteAllText(path, "999999");
            expect(Load().Seconds == 120);
            File.WriteAllText(path, "bad setting");
            expect(Load().Seconds == 120);
            var readOnly = new AutoLock(Path.Combine(path, "child.txt"), () => now);
            expect(!readOnly.SetSeconds(30) && readOnly.Seconds == 30);
        }
        finally { directory.Delete(recursive: true); }
    }
}
