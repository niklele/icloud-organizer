namespace IcloudOrganizer.App;

/// <summary>
/// The command line options. docs/architecture.md lists them.
/// </summary>
internal sealed record CommandLineOptions(string? Folder, string? DataDir, string? PlaceSearch)
{
    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        string? folder = null, dataDir = null, placeSearch = null;
        for (var i = 0; i < args.Count; i++)
        {
            var value = i + 1 < args.Count ? args[i + 1] : null;
            switch (args[i])
            {
                case "--folder":
                    folder = value;
                    i++;
                    break;
                case "--data-dir":
                    dataDir = value;
                    i++;
                    break;
                case "--place-search":
                    placeSearch = value;
                    i++;
                    break;
                default:
                    break;
            }
        }

        return new CommandLineOptions(folder, dataDir, placeSearch);
    }
}
