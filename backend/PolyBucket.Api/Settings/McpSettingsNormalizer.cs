namespace PolyBucket.Api.Settings;

public static class McpSettingsNormalizer
{
    public static bool TryParseAllowedHost(string? entry, out string hostname, out string? error)
    {
        hostname = string.Empty;
        if (string.IsNullOrWhiteSpace(entry))
        {
            error = "Mcp allowed host entry must not be empty.";
            return false;
        }

        var trimmed = entry.Trim();
        if (trimmed == "*")
        {
            error = "Mcp allowed hosts must not use '*'.";
            return false;
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absoluteUri)
            && (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps))
        {
            if (string.IsNullOrWhiteSpace(absoluteUri.Host))
            {
                error = $"Mcp allowed host entry '{entry}' is not a valid host.";
                return false;
            }

            hostname = absoluteUri.Host;
            error = null;
            return true;
        }

        if (trimmed.Contains("://", StringComparison.Ordinal))
        {
            error = $"Mcp allowed host entry '{entry}' is not a valid host or URL.";
            return false;
        }

        var hostPart = trimmed;
        if (hostPart.StartsWith('['))
        {
            var end = hostPart.IndexOf(']');
            if (end <= 0)
            {
                error = $"Mcp allowed host entry '{entry}' is not a valid host.";
                return false;
            }

            hostPart = hostPart[1..end];
        }
        else if (hostPart.Contains(':', StringComparison.Ordinal))
        {
            hostPart = hostPart.Split(':', 2)[0];
        }

        if (string.IsNullOrWhiteSpace(hostPart))
        {
            error = $"Mcp allowed host entry '{entry}' is not a valid host.";
            return false;
        }

        hostname = hostPart;
        error = null;
        return true;
    }

    public static string[] NormalizeAllowedHosts(IEnumerable<string> entries)
    {
        return entries
            .Select(entry =>
            {
                if (!TryParseAllowedHost(entry, out var hostname, out _))
                {
                    throw new InvalidOperationException($"Invalid Mcp allowed host entry '{entry}'.");
                }

                return hostname;
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static bool TryNormalizeCorsOrigin(string? entry, out string origin, out string? error)
    {
        origin = string.Empty;
        if (string.IsNullOrWhiteSpace(entry))
        {
            error = "Mcp CORS origin must not be empty.";
            return false;
        }

        if (!Uri.TryCreate(entry.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            error = $"Mcp CORS origin '{entry}' must be an absolute http or https URL.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            error = $"Mcp CORS origin '{entry}' must include a host.";
            return false;
        }

        origin = uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        error = null;
        return true;
    }

    public static string[] NormalizeCorsOrigins(IEnumerable<string> entries)
    {
        return entries
            .Select(entry =>
            {
                if (!TryNormalizeCorsOrigin(entry, out var origin, out _))
                {
                    throw new InvalidOperationException($"Invalid Mcp CORS origin '{entry}'.");
                }

                return origin;
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}