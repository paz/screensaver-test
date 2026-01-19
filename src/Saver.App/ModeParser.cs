namespace Saver.App;

public enum SaverMode
{
    Saver,
    Config,
    Preview
}

public sealed record ModeParseResult(SaverMode Mode, IntPtr PreviewHandle);

public static class ModeParser
{
    public static ModeParseResult Parse(string[] args)
    {
        if (args.Length <= 1)
        {
            return new ModeParseResult(SaverMode.Config, IntPtr.Zero);
        }

        var first = args[1].Trim().ToLowerInvariant();
        if (first.StartsWith("/s"))
        {
            return new ModeParseResult(SaverMode.Saver, IntPtr.Zero);
        }

        if (first.StartsWith("/c"))
        {
            return new ModeParseResult(SaverMode.Config, IntPtr.Zero);
        }

        if (first.StartsWith("/p"))
        {
            if (args.Length >= 3 && long.TryParse(args[2], out var handle))
            {
                return new ModeParseResult(SaverMode.Preview, new IntPtr(handle));
            }

            return new ModeParseResult(SaverMode.Preview, IntPtr.Zero);
        }

        return new ModeParseResult(SaverMode.Config, IntPtr.Zero);
    }
}
