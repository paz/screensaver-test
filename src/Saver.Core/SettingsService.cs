using System.Text.Json;

namespace Saver.Core;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public AppSettings Load()
    {
        Directory.CreateDirectory(SettingsPaths.AppDataDirectory);
        if (!File.Exists(SettingsPaths.SettingsFilePath))
        {
            var defaults = CreateDefaultSettings();
            Save(defaults);
            return defaults;
        }

        var json = File.ReadAllText(SettingsPaths.SettingsFilePath);
        var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
        return settings ?? CreateDefaultSettings();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(SettingsPaths.AppDataDirectory);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPaths.SettingsFilePath, json);
    }

    public static AppSettings CreateDefaultSettings() => new(
        new PlaybackSettings(
            Randomize: true,
            DefaultDurationSeconds: 15,
            MuteInSaver: false,
            MuteInPreview: true,
            LoopVideos: true),
        new SecuritySettings(
            LocalOnlyHtml: true,
            AllowedDomains: Array.Empty<string>()),
        new[]
        {
            new Asset(AssetType.Video, "C:/Media/Sample.mp4", 0, "Contain"),
            new Asset(AssetType.ImagesFolder, "C:/Media/Images", 10, "Cover"),
            new Asset(AssetType.Html, "file:///C:/Media/index.html", 20, "Contain")
        });
}
