using System.Text.RegularExpressions;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public static partial class McpHttpFallbackRouteMatcher
{
    [GeneratedRegex("^/api/models/[0-9a-fA-F-]{36}/download$", RegexOptions.CultureInvariant)]
    private static partial Regex ModelZipDownloadPath();

    public static bool IsModelZipDownloadRequest(PathString path)
    {
        var value = path.Value;
        return !string.IsNullOrEmpty(value) && ModelZipDownloadPath().IsMatch(value);
    }

    public static bool IsModelCreateRequest(PathString path, string method) =>
        string.Equals(method, HttpMethods.Post, StringComparison.OrdinalIgnoreCase)
        && string.Equals(path.Value, "/api/models", StringComparison.Ordinal);
}