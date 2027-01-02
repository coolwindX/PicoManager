using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;

namespace PicoManager;

public sealed partial class App : Application, IXamlMetadataProvider
{
    private XamlControlsXamlMetaDataProvider? provider;
    private XamlControlsXamlMetaDataProvider Provider => provider ??= new();
    private Window? window;
    private WindowPrivacy? privacy;

    public App()
    {
        Startup.Log("07 App constructor");
        UnhandledException += (_, e) => Startup.Error("XAML", e.Exception);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Startup.Log("08 OnLaunched");
        try
        {
            if (WindowPrivacy.Remote)
            {
                Startup.Log("Remote session detected before launch");
                Exit();
                return;
            }
            if (Startup.Minimal)
            {
                Startup.Log("09 Minimal window without controls resources or HID");
                window = new Window { Title = Ui.Diagnostics };
            }
            else
            {
                Startup.Log("09a Loading XamlControlsResources");
                Resources.MergedDictionaries.Add(new XamlControlsResources());
                Startup.Log("09b XamlControlsResources loaded");
                Startup.Log("10 Creating MainWindow");
                window = new MainWindow();
            }

            privacy = new WindowPrivacy(window);
            if (!privacy.Start())
            {
                WindowPrivacy.ReportFailure();
                Exit();
                return;
            }
            if (WindowPrivacy.Remote)
            {
                Exit();
                return;
            }

            bool activated = false;
            window.Activated += (_, e) =>
            {
                if (!activated && e.WindowActivationState != WindowActivationState.Deactivated)
                {
                    activated = true;
                    Startup.Log("Window activated");
                }
            };
            Startup.Log("11 Window.Activate");
            window.Activate();
            Startup.Log("12 Window.Activate returned");
        }
        catch (Exception ex)
        {
            Startup.Error("OnLaunched", ex);
            throw;
        }
    }

    public IXamlType GetXamlType(Type type) => Provider.GetXamlType(type);
    public IXamlType GetXamlType(string name) => Provider.GetXamlType(name);
    public XmlnsDefinition[] GetXmlnsDefinitions() => Provider.GetXmlnsDefinitions();
}
