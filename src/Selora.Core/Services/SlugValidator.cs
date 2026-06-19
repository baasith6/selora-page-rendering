using System.Text.RegularExpressions;
using Selora.Core.Constants;
using Selora.Core.DTOs;

namespace Selora.Core.Services;

public static partial class SlugValidator
{
    private const int MinLength = 3;
    private const int MaxLength = 50;

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$", RegexOptions.Compiled)]
    private static partial Regex SlugPattern();

    public static string Normalize(string input)
    {
        var slug = input.Trim().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9]+", "-");
        slug = Regex.Replace(slug, @"-+", "-").Trim('-');
        return slug;
    }

    public static string GenerateFromName(string shopName) => Normalize(shopName);

    public static SlugValidationResult Validate(string slug)
    {
        var normalized = Normalize(slug);

        if (normalized.Length < MinLength)
        {
            return new SlugValidationResult(false, normalized, $"Slug must be at least {MinLength} characters.");
        }

        if (normalized.Length > MaxLength)
        {
            return new SlugValidationResult(false, normalized, $"Slug must be at most {MaxLength} characters.");
        }

        if (!SlugPattern().IsMatch(normalized))
        {
            return new SlugValidationResult(
                false,
                normalized,
                "Slug may only contain lowercase letters, numbers, and hyphens, and must start and end with a letter or number.");
        }

        if (ReservedSlugs.Values.Contains(normalized))
        {
            return new SlugValidationResult(false, normalized, $"The slug '{normalized}' is reserved and cannot be used.");
        }

        return new SlugValidationResult(true, normalized, null);
    }
}
