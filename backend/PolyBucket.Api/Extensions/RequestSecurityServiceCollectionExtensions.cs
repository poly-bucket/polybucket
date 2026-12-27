using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Hosting;
using PolyBucket.Api.Common.Http;
using PolyBucket.Email;
using PolyBucket.Api.Settings;
using Serilog;

namespace PolyBucket.Api.Extensions;

public static class RequestSecurityServiceCollectionExtensions
{
    public const string AuthStrictPolicy = "auth-strict";
    public const string AuthStandardPolicy = "auth-standard";
    public const string SearchStandardPolicy = "search-standard";
    public const string CollectionAccessPolicy = "collection-access";
    public const string ReportSubmissionPolicy = "report-submission";

    public static IServiceCollection AddPolyBucketForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(ForwardedHeadersSettings.SectionName).Get<ForwardedHeadersSettings>()
            ?? new ForwardedHeadersSettings();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            options.ForwardLimit = settings.ForwardLimit <= 0 ? null : settings.ForwardLimit;

            foreach (var proxy in settings.KnownProxies)
            {
                if (IPAddress.TryParse(proxy, out var address))
                {
                    options.KnownProxies.Add(address);
                }
            }

            foreach (var network in settings.KnownNetworks)
            {
                if (TryParseNetwork(network, out var parsed))
                {
                    options.KnownNetworks.Add(parsed!);
                }
            }
        });

        return services;
    }

    public static IServiceCollection AddPolyBucketRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment? environment = null)
    {
        var settings = configuration.GetSection(RateLimitingSettings.SectionName).Get<RateLimitingSettings>()
            ?? new RateLimitingSettings();

        settings.Enabled = ResolveRateLimitingEnabled(settings, IsTestHost(), IsForcedRateLimit(), environment);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                }

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { message = "Too many requests. Please try again later." },
                    cancellationToken);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                if (httpContext.Request.Path.StartsWithSegments("/health"))
                {
                    return RateLimitPartition.GetNoLimiter("health");
                }

                return CreatePartition(httpContext, settings, settings.GlobalDefault);
            });

            options.AddPolicy(AuthStrictPolicy, httpContext => CreatePartition(httpContext, settings, settings.AuthStrict));
            options.AddPolicy(AuthStandardPolicy, httpContext => CreatePartition(httpContext, settings, settings.AuthStandard));
            options.AddPolicy(SearchStandardPolicy, httpContext => CreatePartition(httpContext, settings, settings.SearchStandard));
            options.AddPolicy(CollectionAccessPolicy, httpContext => CreatePartition(httpContext, settings, settings.CollectionAccess));
            options.AddPolicy(ReportSubmissionPolicy, httpContext => CreatePartition(httpContext, settings, settings.ReportSubmission));
        });

        return services;
    }

    internal static bool ResolveRateLimitingEnabled(
        RateLimitingSettings settings,
        bool isTestHost,
        bool isForcedRateLimit,
        IHostEnvironment? environment)
    {
        if (isTestHost && !isForcedRateLimit)
        {
            if (environment is not null && environment.IsProduction())
            {
                Log.Warning(
                    "POLYBUCKET_TEST_HOST=true is set in Production environment; ignoring test-host override and keeping rate limiting enabled");
                return settings.Enabled;
            }

            Log.Warning(
                "Rate limiting is disabled because POLYBUCKET_TEST_HOST=true in {Environment} environment. POLYBUCKET_TEST_HOST is test-only and must never be set in production",
                environment?.EnvironmentName ?? "Unknown");
            return false;
        }

        if (!settings.Enabled)
        {
            Log.Warning("Rate limiting is disabled via configuration (RateLimiting:Enabled=false)");
        }

        return settings.Enabled;
    }

    private static bool IsTestHost() =>
        string.Equals(Environment.GetEnvironmentVariable("POLYBUCKET_TEST_HOST"), "true", StringComparison.OrdinalIgnoreCase);

    private static bool IsForcedRateLimit() =>
        string.Equals(Environment.GetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT"), "true", StringComparison.OrdinalIgnoreCase);

    private static RateLimitPartition<string> CreatePartition(
        HttpContext httpContext,
        RateLimitingSettings settings,
        RateLimitPolicySettings policy)
    {
        if (!settings.Enabled || policy.PermitLimit <= 0)
        {
            return RateLimitPartition.GetNoLimiter("disabled");
        }

        var key = ClientRequestInfoMapper.From(httpContext).IpAddress;
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = policy.PermitLimit,
            Window = TimeSpan.FromSeconds(Math.Max(1, policy.WindowSeconds)),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    }

    private static bool TryParseNetwork(string value, out Microsoft.AspNetCore.HttpOverrides.IPNetwork? network)
    {
        network = null;
        var parts = value.Split('/', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var prefix) || !int.TryParse(parts[1], out var length))
        {
            return false;
        }

        network = new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, length);
        return true;
    }
}
