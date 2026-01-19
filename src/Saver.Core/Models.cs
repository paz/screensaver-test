namespace Saver.Core;

public enum AssetType
{
    Video,
    ImagesFolder,
    Html
}

public sealed record Asset(AssetType Type, string Source, int DurationSeconds, string Fit);

public sealed record PlaybackSettings(
    bool Randomize,
    int DefaultDurationSeconds,
    bool MuteInSaver,
    bool MuteInPreview,
    bool LoopVideos);

public sealed record SecuritySettings(
    bool LocalOnlyHtml,
    string[] AllowedDomains);

public sealed record AppSettings(
    PlaybackSettings Playback,
    SecuritySettings Security,
    Asset[] Assets);
