namespace Saver.Core;

public sealed record ValidationResult(bool IsValid, string[] Errors);

public static class SettingsValidation
{
    public static ValidationResult Validate(AppSettings settings)
    {
        var errors = new List<string>();
        if (settings.Assets is null || settings.Assets.Length == 0)
        {
            errors.Add("At least one asset is required.");
        }

        foreach (var asset in settings.Assets ?? Array.Empty<Asset>())
        {
            if (string.IsNullOrWhiteSpace(asset.Source))
            {
                errors.Add("Asset source cannot be empty.");
                continue;
            }

            if (asset.Type == AssetType.Html && settings.Security.LocalOnlyHtml)
            {
                if (!IsLocalHtml(asset.Source))
                {
                    errors.Add($"HTML asset '{asset.Source}' is not a local file or mapped host.");
                }
            }
        }

        if (settings.Playback.DefaultDurationSeconds <= 0)
        {
            errors.Add("DefaultDurationSeconds must be greater than zero.");
        }

        return new ValidationResult(errors.Count == 0, errors.ToArray());
    }

    public static bool IsLocalHtml(string source)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Scheme.Equals("file", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return uri.Host.Equals("appassets", StringComparison.OrdinalIgnoreCase);
    }
}
