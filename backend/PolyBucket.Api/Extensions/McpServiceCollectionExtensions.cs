using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.AspNetCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Mcp.Auditing;
using PolyBucket.Api.Features.Mcp.Authorization;
using PolyBucket.Api.Features.Mcp.RateLimiting;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Extensions;

public static class McpServiceCollectionExtensions
{
    public static IServiceCollection AddPolyBucketMcp(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<McpSettings>(configuration.GetSection(McpSettings.SectionName));

        services.AddSingleton<IApiKeyRateLimitService, ApiKeyRateLimitService>();
        services.AddScoped<IMcpUsageRecorder, McpUsageRecorder>();
        services.AddScoped<IAuthorizationHandler, McpPermissionAuthorizationHandler>();

        services.AddAuthorization(options => ConfigureMcpPolicies(options));

        var mcpSettings = configuration.GetSection(McpSettings.SectionName).Get<McpSettings>() ?? new McpSettings();
        if (!mcpSettings.Enabled)
        {
            return services;
        }

        services.AddMcpServer()
            .WithHttpTransport(options => options.Stateless = true)
            .AddAuthorizationFilters()
            .WithToolsFromAssembly()
            .WithRequestFilters(filters => filters.AddCallToolFilter(McpCallToolAuditFilter.Create()));

        return services;
    }

    public static WebApplication MapPolyBucketMcp(this WebApplication app)
    {
        var settings = app.Configuration.GetSection(McpSettings.SectionName).Get<McpSettings>() ?? new McpSettings();
        if (!settings.Enabled)
        {
            return app;
        }

        var endpointPath = string.IsNullOrWhiteSpace(settings.EndpointPath) ? "/mcp" : settings.EndpointPath.TrimEnd('/');
        app.MapMcp(endpointPath)
            .RequireAuthorization(McpAuthorizationPolicies.McpAccess);

        return app;
    }

    private static void ConfigureMcpPolicies(AuthorizationOptions options)
    {
        void ApiKeyPolicy(string name, params string[] permissions)
        {
            options.AddPolicy(name, policy =>
            {
                policy.AddAuthenticationSchemes(ApiKeyAuthenticationDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                if (permissions.Length > 0)
                {
                    policy.AddRequirements(new McpPermissionRequirement(permissions));
                }
            });
        }

        ApiKeyPolicy(McpAuthorizationPolicies.McpAccess);
        ApiKeyPolicy(McpAuthorizationPolicies.McpRead, PermissionConstants.API_READ_ACCESS);
        ApiKeyPolicy(McpAuthorizationPolicies.McpWrite, PermissionConstants.API_WRITE_ACCESS);
        ApiKeyPolicy(
            McpAuthorizationPolicies.SearchModels,
            PermissionConstants.API_READ_ACCESS,
            PermissionConstants.MODEL_VIEW_PUBLIC);
        ApiKeyPolicy(
            McpAuthorizationPolicies.GetModel,
            PermissionConstants.API_READ_ACCESS,
            PermissionConstants.MODEL_VIEW_PUBLIC);
        ApiKeyPolicy(
            McpAuthorizationPolicies.ListCategories,
            PermissionConstants.API_READ_ACCESS,
            PermissionConstants.MODEL_VIEW_PUBLIC);
        ApiKeyPolicy(
            McpAuthorizationPolicies.ListCollections,
            PermissionConstants.API_READ_ACCESS,
            PermissionConstants.COLLECTION_VIEW_PUBLIC);
        ApiKeyPolicy(McpAuthorizationPolicies.GetNotifications, PermissionConstants.API_READ_ACCESS);
        ApiKeyPolicy(
            McpAuthorizationPolicies.DownloadModel,
            PermissionConstants.API_READ_ACCESS,
            PermissionConstants.MODEL_DOWNLOAD);
        ApiKeyPolicy(
            McpAuthorizationPolicies.AddComment,
            PermissionConstants.API_WRITE_ACCESS,
            PermissionConstants.COMMENT_CREATE);
        ApiKeyPolicy(
            McpAuthorizationPolicies.UploadModel,
            PermissionConstants.API_WRITE_ACCESS,
            PermissionConstants.MODEL_CREATE,
            PermissionConstants.MODEL_UPLOAD_FILES);
    }
}