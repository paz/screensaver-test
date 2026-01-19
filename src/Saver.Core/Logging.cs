using System.Text;

namespace Saver.Core;

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

public sealed class RollingFileLogger
{
    private readonly object _lock = new();
    private readonly string _logDirectory;
    private readonly string _prefix;
    private readonly LogLevel _minimumLevel;

    public RollingFileLogger(string logDirectory, string prefix, LogLevel minimumLevel)
    {
        _logDirectory = logDirectory;
        _prefix = prefix;
        _minimumLevel = minimumLevel;
    }

    public void Log(LogLevel level, string message, Exception? exception = null)
    {
        if (level < _minimumLevel)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(_logDirectory);
            var fileName = $"{_prefix}-{DateTime.UtcNow:yyyyMMdd}.log";
            var path = Path.Combine(_logDirectory, fileName);
            var entry = new StringBuilder();
            entry.Append("[").Append(DateTime.UtcNow.ToString("O")).Append("] ");
            entry.Append(level.ToString().ToUpperInvariant()).Append(" ");
            entry.Append(message);
            if (exception is not null)
            {
                entry.AppendLine();
                entry.Append(exception);
            }
            entry.AppendLine();

            lock (_lock)
            {
                File.AppendAllText(path, entry.ToString());
            }
        }
        catch
        {
            // Ignore logging failures to avoid impacting saver runtime.
        }
    }
}

public static class LogManager
{
    private static RollingFileLogger? _logger;

    public static void Initialize(LogLevel minimumLevel)
    {
        _logger = new RollingFileLogger(SettingsPaths.LogsDirectory, "saver", minimumLevel);
    }

    public static void Info(string message) => _logger?.Log(LogLevel.Info, message);

    public static void Debug(string message) => _logger?.Log(LogLevel.Debug, message);

    public static void Warning(string message) => _logger?.Log(LogLevel.Warning, message);

    public static void Error(string message, Exception? exception = null) =>
        _logger?.Log(LogLevel.Error, message, exception);
}
