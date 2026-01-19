using System.Windows;
using System.Windows.Controls;
using Saver.Core;

namespace Saver.Hosts;

public sealed class AssetPlayer : IDisposable
{
    private readonly Panel _container;
    private readonly AssetScheduler _scheduler;
    private readonly MpvAssetHost _mpvHost = new();
    private readonly WebViewAssetHost _webViewHost;
    private readonly PlaybackSettings _playbackSettings;
    private readonly SecuritySettings _securitySettings;
    private IAssetHost? _currentHost;
    private CancellationTokenSource? _playbackCts;

    public AssetPlayer(
        Panel container,
        AppSettings settings,
        WebViewEnvironmentProvider webViewEnvironmentProvider)
    {
        _container = container;
        _scheduler = new AssetScheduler(settings);
        _playbackSettings = settings.Playback;
        _securitySettings = settings.Security;
        _webViewHost = new WebViewAssetHost(webViewEnvironmentProvider);

        if (_mpvHost.View is FrameworkElement mpvElement)
        {
            mpvElement.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
            mpvElement.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
        }

        if (_webViewHost.View is FrameworkElement webElement)
        {
            webElement.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
            webElement.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
        }

        _container.Children.Add(_mpvHost.View);
        _container.Children.Add(_webViewHost.View);
    }

    public void Initialize(AssetPlaybackMode mode)
    {
        _mpvHost.Initialize(mode, _playbackSettings, _securitySettings);
        _webViewHost.Initialize(mode, _playbackSettings, _securitySettings);
        SetActiveHost(null);
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var asset = _scheduler.NextAsset();
            if (asset is null)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                continue;
            }

            try
            {
                await PlayAssetAsync(asset, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                LogManager.Warning($"Asset failed: {asset.Source}. {ex.Message}");
            }
        }
    }

    public void Stop()
    {
        _playbackCts?.Cancel();
        _currentHost?.Stop();
    }

    private async Task PlayAssetAsync(Asset asset, CancellationToken cancellationToken)
    {
        if (asset.Type == AssetType.Html)
        {
            await PlayWithHostAsync(_webViewHost, asset, cancellationToken);
            return;
        }

        if (asset.Type == AssetType.ImagesFolder)
        {
            await PlayImagesAsync(asset, cancellationToken);
            return;
        }

        await PlayWithHostAsync(_mpvHost, asset, cancellationToken, GetVideoFallbackDuration(asset));
    }

    private async Task PlayWithHostAsync(IAssetHost host, Asset asset, CancellationToken cancellationToken, TimeSpan? fallback = null)
    {
        SetActiveHost(host);
        _playbackCts?.Cancel();
        _playbackCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await host.ShowAsync(asset, _playbackCts.Token);

        if (fallback is not null)
        {
            await Task.Delay(fallback.Value, _playbackCts.Token);
        }
    }

    private async Task PlayImagesAsync(Asset asset, CancellationToken cancellationToken)
    {
        SetActiveHost(_mpvHost);
        var folder = asset.Source;
        if (!Directory.Exists(folder))
        {
            return;
        }

        var files = Directory.GetFiles(folder)
            .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (files.Length == 0)
        {
            return;
        }

        var duration = asset.DurationSeconds > 0 ? asset.DurationSeconds : _playbackSettings.DefaultDurationSeconds;
        foreach (var file in files)
        {
            _playbackCts?.Cancel();
            _playbackCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            await _mpvHost.ShowAsync(asset with { Source = file, DurationSeconds = duration }, _playbackCts.Token);
        }
    }

    private TimeSpan? GetVideoFallbackDuration(Asset asset)
    {
        if (asset.DurationSeconds > 0)
        {
            return null;
        }

        if (_playbackSettings.LoopVideos)
        {
            return null;
        }

        return TimeSpan.FromMinutes(10);
    }

    private void SetActiveHost(IAssetHost? host)
    {
        _currentHost = host;
        _mpvHost.View.Visibility = host == _mpvHost ? System.Windows.Visibility.Visible : System.Windows.Visibility.Hidden;
        _webViewHost.View.Visibility = host == _webViewHost ? System.Windows.Visibility.Visible : System.Windows.Visibility.Hidden;
    }

    public void Dispose()
    {
        _playbackCts?.Cancel();
        _mpvHost.Dispose();
        _webViewHost.Dispose();
    }
}
