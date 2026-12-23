using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.InstallPlugin.Repository;

namespace PolyBucket.Api.Features.Plugins.InstallPlugin.Domain;

public class InstallPluginService(IInstallPluginRepository repository, ILogger<InstallPluginService> logger) : IInstallPluginService
{
    private readonly IInstallPluginRepository _repository = repository;
    private readonly ILogger<InstallPluginService> _logger = logger;

    public async Task<InstallPluginOutcome> InstallAsync(
        PluginInstallationRequest request,
        Guid installerUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Source))
        {
            return new InstallPluginOutcome
            {
                HttpStatus = InstallPluginHttpStatus.BadRequest,
                ErrorBody = new { message = "Installation source is required" }
            };
        }

        var normalizedSource = request.Source.ToLowerInvariant();
        var installTarget = normalizedSource switch
        {
            "url" or "github" => request.Url ?? string.Empty,
            "marketplace" => request.PluginId ?? string.Empty,
            _ => string.Empty
        };

        _logger.LogInformation(
            "Plugin install requested by {InstallerUserId} with source {Source} and target {InstallTarget}",
            installerUserId,
            normalizedSource,
            installTarget);

        PluginInstallationResult result;

        switch (normalizedSource)
        {
            case "url":
                if (string.IsNullOrWhiteSpace(request.Url))
                {
                    return new InstallPluginOutcome
                    {
                        HttpStatus = InstallPluginHttpStatus.BadRequest,
                        ErrorBody = new { message = "URL is required for URL installation" }
                    };
                }

                result = await _repository.InstallFromUrlAsync(request.Url, cancellationToken);
                break;

            case "github":
                if (string.IsNullOrWhiteSpace(request.Url))
                {
                    return new InstallPluginOutcome
                    {
                        HttpStatus = InstallPluginHttpStatus.BadRequest,
                        ErrorBody = new { message = "Repository URL is required for GitHub installation" }
                    };
                }

                result = await _repository.InstallFromGitHubAsync(request.Url, request.Branch, cancellationToken);
                break;

            case "marketplace":
                if (string.IsNullOrWhiteSpace(request.PluginId))
                {
                    return new InstallPluginOutcome
                    {
                        HttpStatus = InstallPluginHttpStatus.BadRequest,
                        ErrorBody = new { message = "Plugin ID is required for marketplace installation" }
                    };
                }

                var listing = await _repository.GetMarketplacePluginDetailsAsync(request.PluginId, cancellationToken);
                if (listing == null)
                {
                    return new InstallPluginOutcome
                    {
                        HttpStatus = InstallPluginHttpStatus.NotFound,
                        ErrorBody = new { message = $"Plugin {request.PluginId} not found in marketplace" }
                    };
                }

                result = await _repository.InstallFromMarketplaceAsync(listing, cancellationToken);
                break;

            default:
                return new InstallPluginOutcome
                {
                    HttpStatus = InstallPluginHttpStatus.BadRequest,
                    ErrorBody = new { message = "Invalid installation source. Must be 'url', 'github', or 'marketplace'" }
                };
        }

        if (result.Success)
        {
            _logger.LogInformation(
                "Plugin install completed by {InstallerUserId} source {Source} target {InstallTarget} pluginId {PluginId} restartRequired {RestartRequired}",
                installerUserId,
                normalizedSource,
                installTarget,
                result.PluginId,
                result.RestartRequired);
            return new InstallPluginOutcome { HttpStatus = InstallPluginHttpStatus.Ok, Result = result };
        }

        return new InstallPluginOutcome { HttpStatus = InstallPluginHttpStatus.BadRequest, Result = result };
    }
}