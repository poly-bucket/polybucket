namespace PolyBucket.Api.Features.Plugins.Services;

public class GitHubPluginArchiveDownloader(
    HttpClient httpClient,
    IPluginTrustedRepositoryHosts trustedHosts,
    ILogger<GitHubPluginArchiveDownloader> logger) : IPluginArchiveDownloader
{
    public async Task<PluginArchiveDownloadResult> DownloadRepositoryArchiveAsync(
        string repositoryUrl,
        string branch,
        CancellationToken cancellationToken = default)
    {
        if (!PluginRepositoryArchiveHelper.TryBuildGitArchiveUrl(
                repositoryUrl,
                branch,
                trustedHosts.TrustedHosts,
                out var archiveUrl,
                out var error))
        {
            return new PluginArchiveDownloadResult { Success = false, Message = error };
        }

        try
        {
            var bytes = await httpClient.GetByteArrayAsync(archiveUrl, cancellationToken);
            return new PluginArchiveDownloadResult { Success = true, ArchiveBytes = bytes };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to download plugin archive from {ArchiveUrl}", archiveUrl);
            return new PluginArchiveDownloadResult
            {
                Success = false,
                Message = $"Failed to download repository archive: {ex.Message}"
            };
        }
    }
}

public static class PluginRepositoryArchiveHelper
{
    public static bool TryBuildGitArchiveUrl(
        string repositoryUrl,
        string branch,
        IReadOnlyList<string> trustedHosts,
        out string archiveUrl,
        out string error)
    {
        error = string.Empty;
        archiveUrl = string.Empty;

        if (!Uri.TryCreate(repositoryUrl, UriKind.Absolute, out var uri))
        {
            error = "Repository URL must be a valid absolute URL";
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            error = "Only https repository URLs are supported";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            error = "Repository URLs with embedded credentials are not supported";
            return false;
        }

        if (!IsTrustedHost(uri.Host, trustedHosts))
        {
            error = "Repository host is not in the trusted plugin source list";
            return false;
        }

        var path = uri.AbsolutePath.Trim('/');
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || parts.Length > 2)
        {
            error = "Invalid GitHub repository URL";
            return false;
        }

        if (!IsValidRepositorySegment(parts[0]) || !IsValidRepositorySegment(StripGitSuffix(parts[1])))
        {
            error = "Invalid GitHub repository owner or name";
            return false;
        }

        var owner = parts[0];
        var repo = StripGitSuffix(parts[1]);
        var targetBranch = string.IsNullOrWhiteSpace(branch) ? "main" : branch.Trim();
        if (!IsValidBranchName(targetBranch))
        {
            error = "Invalid repository branch name";
            return false;
        }

        archiveUrl = $"https://{uri.Host}/{owner}/{repo}/archive/refs/heads/{targetBranch}.zip";
        return true;
    }

    public static string? FindManifestPath(string extractRoot, string? repositorySubpath)
    {
        if (!string.IsNullOrWhiteSpace(repositorySubpath))
        {
            var normalized = repositorySubpath.Replace('\\', '/').Trim('/');
            foreach (var directory in Directory.GetDirectories(extractRoot))
            {
                var candidate = Path.Combine(directory, normalized, "polybucket-plugin.json");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return FindManifestRecursive(extractRoot);
    }

    private static bool IsTrustedHost(string host, IReadOnlyList<string> trustedHosts)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        if (System.Net.IPAddress.TryParse(host, out var ip))
        {
            return false;
        }

        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return trustedHosts.Any(trusted => string.Equals(trusted, host, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsValidRepositorySegment(string value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_');

    private static bool IsValidBranchName(string value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 255
        && !value.Contains('/', StringComparison.Ordinal)
        && !value.Contains('\\', StringComparison.Ordinal)
        && !value.Contains("..", StringComparison.Ordinal);

    private static string StripGitSuffix(string repo) =>
        repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? repo[..^4] : repo;

    private static string? FindManifestRecursive(string directory)
    {
        var direct = Path.Combine(directory, "polybucket-plugin.json");
        if (File.Exists(direct))
        {
            return direct;
        }

        foreach (var sub in Directory.GetDirectories(directory))
        {
            var found = FindManifestRecursive(sub);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}