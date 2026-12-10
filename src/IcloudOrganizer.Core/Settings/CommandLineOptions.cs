namespace IcloudOrganizer.Core.Settings;

/// <summary>
/// The app's command line options. docs/architecture.md lists them.
/// </summary>
public sealed record CommandLineOptions(string? Folder, string? DataDir, string? PlaceSearch)
{
    public const string Usage =
        "Usage: IcloudOrganizer [--folder <path>] [--data-dir <path>] [--place-search fake]";

    private static readonly string[] PlaceSearchValues = ["fake"];

    /// <summary>
    /// Parses <paramref name="args"/>. Throws <see cref="CommandLineException"/> for an unknown option,
    /// a repeated option, a missing value, or an unsupported place search.
    /// </summary>
    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Count; i++)
        {
            var option = args[i];
            if (option is not ("--folder" or "--data-dir" or "--place-search"))
            {
                throw new CommandLineException($"Unknown option '{option}'.");
            }

            if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new CommandLineException($"The option '{option}' needs a value.");
            }

            if (!values.TryAdd(option, args[++i]))
            {
                throw new CommandLineException($"The option '{option}' is given more than once.");
            }
        }

        var placeSearch = values.GetValueOrDefault("--place-search");
        if (placeSearch is not null && !PlaceSearchValues.Contains(placeSearch))
        {
            throw new CommandLineException($"Unknown place search '{placeSearch}'. The only value is 'fake'.");
        }

        return new CommandLineOptions(values.GetValueOrDefault("--folder"), values.GetValueOrDefault("--data-dir"), placeSearch);
    }
}

/// <summary>Reports command line options that <see cref="CommandLineOptions.Parse"/> cannot accept.</summary>
public sealed class CommandLineException : Exception
{
    public CommandLineException()
    {
    }

    public CommandLineException(string message)
        : base(message)
    {
    }

    public CommandLineException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
