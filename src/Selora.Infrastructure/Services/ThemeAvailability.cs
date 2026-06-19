using Selora.Infrastructure.Configuration;

namespace Selora.Infrastructure.Services;

public static class ThemeAvailability
{
    public static string ResolveThemesRoot(SiteGeneratorSettings settings)
    {
        var path = settings.ThemesPath;
        return Path.IsPathRooted(path) ? path : Path.GetFullPath(path);
    }

    public static bool IsThemeAvailable(string themesRoot, string themeKey)
    {
        if (string.IsNullOrWhiteSpace(themeKey))
        {
            return false;
        }

        var themeDir = Path.Combine(themesRoot, themeKey);
        return Directory.Exists(themeDir) && File.Exists(Path.Combine(themeDir, "home.html"));
    }

    public static HashSet<string> GetAvailableThemeKeys(string themesRoot)
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(themesRoot))
        {
            return keys;
        }

        foreach (var dir in Directory.GetDirectories(themesRoot))
        {
            var key = Path.GetFileName(dir);
            if (key.StartsWith('_'))
            {
                continue;
            }

            if (File.Exists(Path.Combine(dir, "home.html")))
            {
                keys.Add(key);
            }
        }

        return keys;
    }
}
