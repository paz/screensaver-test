namespace Saver.Core;

public sealed class AssetScheduler
{
    private readonly PlaybackSettings _playback;
    private readonly List<Asset> _assets;
    private readonly Random _random = new();
    private int _index;

    public AssetScheduler(AppSettings settings)
    {
        _playback = settings.Playback;
        _assets = settings.Assets?.ToList() ?? new List<Asset>();
        _index = 0;
    }

    public Asset? NextAsset()
    {
        if (_assets.Count == 0)
        {
            return null;
        }

        if (_playback.Randomize)
        {
            return _assets[_random.Next(_assets.Count)];
        }

        var asset = _assets[_index];
        _index = (_index + 1) % _assets.Count;
        return asset;
    }
}
