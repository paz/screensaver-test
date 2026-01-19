namespace Saver.Core;

public static class SettingsPaths
{
    private const string AppFolderName = "YourSaver";

    public static string AppDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppFolderName);

    public static string LocalAppDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName);

    public static string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");

    public static string WebView2UserDataFolder => Path.Combine(LocalAppDataDirectory, "WebView2");

    public static string LogsDirectory => Path.Combine(LocalAppDataDirectory, "Logs");
}
