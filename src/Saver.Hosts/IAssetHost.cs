using System.Windows;
using Saver.Core;

namespace Saver.Hosts;

public enum AssetPlaybackMode
{
    Saver,
    Preview,
    Config
}

public interface IAssetHost : IDisposable
{
    UIElement View { get; }
    void Initialize(AssetPlaybackMode mode, PlaybackSettings playbackSettings, SecuritySettings securitySettings);
    Task ShowAsync(Asset asset, CancellationToken cancellationToken);
    void Stop();
}
