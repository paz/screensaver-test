using System.Windows;
using System.Windows.Forms;
using Saver.Core;
using Saver.Hosts;

namespace Saver.App;

public partial class App
{
    private readonly SettingsService _settingsService = new();
    private readonly WebViewEnvironmentProvider _webViewEnvironmentProvider = new();
    private PreviewHost? _previewHost;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var modeResult = ModeParser.Parse(Environment.GetCommandLineArgs());
        LogManager.Initialize(modeResult.Mode == SaverMode.Saver ? LogLevel.Warning : LogLevel.Info);

        var settings = _settingsService.Load();
        var validation = SettingsValidation.Validate(settings);
        if (!validation.IsValid)
        {
            LogManager.Warning(string.Join(" | ", validation.Errors));
            if (modeResult.Mode == SaverMode.Config)
            {
                MessageBox.Show(
                    "Settings validation failed:\n" + string.Join("\n", validation.Errors),
                    "YourSaver",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        switch (modeResult.Mode)
        {
            case SaverMode.Saver:
                RunSaver(settings);
                break;
            case SaverMode.Preview:
                RunPreview(settings, modeResult.PreviewHandle);
                break;
            default:
                RunConfig(settings);
                break;
        }
    }

    private void RunSaver(AppSettings settings)
    {
        ShutdownMode = ShutdownMode.OnLastWindowClose;
        foreach (var screen in Screen.AllScreens)
        {
            var window = new SaverWindow(settings, _webViewEnvironmentProvider, screen.Bounds);
            window.Show();
        }
    }

    private void RunPreview(AppSettings settings, IntPtr previewHandle)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (previewHandle == IntPtr.Zero)
        {
            Shutdown();
            return;
        }

        _previewHost = new PreviewHost(previewHandle, settings, _webViewEnvironmentProvider);
        _previewHost.Show();
    }

    private void RunConfig(AppSettings settings)
    {
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        var window = new ConfigWindow(settings, _settingsService);
        MainWindow = window;
        window.Show();
    }
}
