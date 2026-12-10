namespace IcloudOrganizer.Core.Settings;

/// <summary>
/// Resolves the folder that holds settings, backups, the change log, and logs.
/// </summary>
public static class DataFolder
{
    public const string AppFolderName = "IcloudOrganizer";

    /// <summary>
    /// Returns <paramref name="overridePath"/> as a full path when it is set, or the app's
    /// folder under <paramref name="localAppData"/> otherwise.
    /// </summary>
    public static string Resolve(string? overridePath, string localAppData)
    {
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return Path.GetFullPath(overridePath);
        }

        if (string.IsNullOrWhiteSpace(localAppData))
        {
            throw new ArgumentException("The local application data folder is not set.", nameof(localAppData));
        }

        return Path.Combine(localAppData, AppFolderName);
    }

    /// <summary>
    /// Resolves the data folder against the current user's LocalApplicationData folder.
    /// </summary>
    public static string Resolve(string? overridePath) =>
        Resolve(overridePath, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
}
