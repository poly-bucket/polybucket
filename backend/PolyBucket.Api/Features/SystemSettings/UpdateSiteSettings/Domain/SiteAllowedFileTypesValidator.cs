using System.Text.RegularExpressions;

namespace PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Domain;

internal static class SiteAllowedFileTypesValidator
{
    private static readonly HashSet<string> ForbiddenExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".bat", ".cmd", ".sh", ".ps1", ".js", ".mjs", ".html", ".htm", ".svg", ".php"
    };

    private static readonly Regex ExtensionTokenPattern = new(@"^\.[a-zA-Z0-9]+$", RegexOptions.Compiled);

    public static bool TryValidate(string allowedFileTypes, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(allowedFileTypes))
        {
            error = "Allowed file types are required";
            return false;
        }

        var tokens = allowedFileTypes
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (tokens.Length == 0)
        {
            error = "Allowed file types must contain at least one extension";
            return false;
        }

        foreach (var token in tokens)
        {
            if (!ExtensionTokenPattern.IsMatch(token))
            {
                error = "Each allowed file type must be a dot-prefixed alphanumeric extension";
                return false;
            }

            if (ForbiddenExtensions.Contains(token))
            {
                error = $"File extension {token} is not permitted in site allowed file types";
                return false;
            }
        }

        return true;
    }
}