using PicoManager;

internal static class SessionPrivacyTests
{
    public static void Run(Action<bool> expect)
    {
        var session = new SessionPrivacy();
        expect(!session.MustHide(false, 0));
        // The WTS event can precede the remote-session metric.
        expect(session.MustHide(false, 100, SessionPrivacy.RemoteConnect));
        expect(session.MustHide(false, 3000));
        expect(session.MustHide(true, 4000));
        expect(session.MustHide(false, 5000, SessionPrivacy.RemoteDisconnect));
        expect(session.MustHide(false, 11000));
        expect(session.MustHide(false, 11100, SessionPrivacy.ConsoleConnect));
        expect(session.MustHide(false, 11999));
        expect(!session.MustHide(false, 12000));

        // Remote control and polling also apply without any WTS messages.
        var shadow = new SessionPrivacy();
        expect(shadow.MustHide(true, 0));
        expect(shadow.MustHide(true, 2000, SessionPrivacy.ConsoleConnect));
        expect(shadow.MustHide(false, 2800));
        expect(shadow.MustHide(true, 2900));
        expect(shadow.MustHide(false, 3800));
        expect(!shadow.MustHide(false, 3900));
    }
}
