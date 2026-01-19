using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Saver.Core;

namespace Saver.Hosts;

public sealed class WebViewAssetHost : IAssetHost
{
    private readonly WebViewEnvironmentProvider _environmentProvider;
    private readonly WebView2 _webView = new();
    private AssetPlaybackMode _mode;
    private PlaybackSettings? _playbackSettings;
    private SecuritySettings? _securitySettings;

    public WebViewAssetHost(WebViewEnvironmentProvider environmentProvider)
    {
        _environmentProvider = environmentProvider;
    }

    public UIElement View => _webView;

    public void Initialize(AssetPlaybackMode mode, PlaybackSettings playbackSettings, SecuritySettings securitySettings)
    {
        _mode = mode;
        _playbackSettings = playbackSettings;
        _securitySettings = securitySettings;
    }

    public async Task ShowAsync(Asset asset, CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync();
        if (asset.Type != AssetType.Html)
        {
            return;
        }

        var uri = new Uri(asset.Source, UriKind.Absolute);
        if (!IsAllowedNavigation(uri))
        {
            return;
        }

        _webView.Source = uri;

        var delaySeconds = asset.DurationSeconds > 0
            ? asset.DurationSeconds
            : _playbackSettings?.DefaultDurationSeconds ?? 10;

        await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
    }

    private async Task EnsureInitializedAsync()
    {
        if (_webView.CoreWebView2 is not null)
        {
            return;
        }

        var env = await _environmentProvider.GetAsync(_webView.Dispatcher);
        await _webView.EnsureCoreWebView2Async(env);

        var settings = _webView.CoreWebView2.Settings;
        settings.AreDefaultContextMenusEnabled = false;
        settings.AreDevToolsEnabled = false;
        settings.IsStatusBarEnabled = false;
        settings.AreBrowserAcceleratorKeysEnabled = false;
        settings.IsZoomControlEnabled = false;

        _webView.CoreWebView2.NewWindowRequested += (_, args) => args.Handled = true;
        _webView.CoreWebView2.DownloadStarting += (_, args) => args.Cancel = true;
        _webView.CoreWebView2.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
        _webView.CoreWebView2.NavigationStarting += (_, args) =>
        {
            if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri))
            {
                args.Cancel = true;
                return;
            }

            if (!IsAllowedNavigation(uri))
            {
                args.Cancel = true;
            }
        };

        if (_securitySettings?.LocalOnlyHtml == true)
        {
            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "appassets",
                SettingsPaths.AppDataDirectory,
                CoreWebView2HostResourceAccessKind.DenyCors);
        }
    }

    private bool IsAllowedNavigation(Uri uri)
    {
        if (_securitySettings is null)
        {
            return false;
        }

        if (_securitySettings.LocalOnlyHtml)
        {
            return uri.Scheme.Equals("file", StringComparison.OrdinalIgnoreCase)
                || uri.Host.Equals("appassets", StringComparison.OrdinalIgnoreCase);
        }

        if (uri.Scheme.Equals("file", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (_securitySettings.AllowedDomains.Length == 0)
        {
            return false;
        }

        return _securitySettings.AllowedDomains.Any(domain =>
            uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
            uri.Host.EndsWith($".{domain}", StringComparison.OrdinalIgnoreCase));
    }

    public void Stop()
    {
        _webView.Stop();
    }

    public void Dispose()
    {
        _webView.Dispose();
    }
}
