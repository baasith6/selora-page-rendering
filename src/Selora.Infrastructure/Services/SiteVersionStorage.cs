namespace Selora.Infrastructure.Services;

public static class SiteVersionStorage
{
    public static string GetVersionDirectory(string outputRoot, string shopSlug, int version) =>
        Path.Combine(Path.GetFullPath(outputRoot), shopSlug, "versions", version.ToString());

    public static void CopyDirectory(string source, string destination)
    {
        if (!Directory.Exists(source))
        {
            throw new DirectoryNotFoundException($"Version snapshot not found at {source}.");
        }

        if (Directory.Exists(destination))
        {
            Directory.Delete(destination, recursive: true);
        }

        Directory.CreateDirectory(destination);
        foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(dir.Replace(source, destination, StringComparison.Ordinal));
        }

        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var destFile = file.Replace(source, destination, StringComparison.Ordinal);
            Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
            File.Copy(file, destFile, overwrite: true);
        }
    }

    public static void SaveVersionSnapshot(string liveDirectory, string versionDirectory)
    {
        CopyDirectory(liveDirectory, versionDirectory);
    }
}
