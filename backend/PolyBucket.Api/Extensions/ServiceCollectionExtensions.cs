using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Common.OpenApi;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Settings;
using PolyBucket.Database.Settings;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Reports.Domain;
using PolyBucket.Api.Features.Reports.Plugins;
using PolyBucket.Api.Common.Plugins;
using PolyBucket.Api.Common.Services;
using PolyBucket.Api.Features.SystemSettings.Plugins;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Database.DependencyInjection;
using PolyBucket.Email.DependencyInjection;
using PolyBucket.Storage.DependencyInjection;

namespace PolyBucket.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPolyBucketServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
                options.JsonSerializerOptions.WriteIndented = true;
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            });

        services.AddAuthorization();
        services.AddHttpContextAccessor();
        services.AddHttpClient();
        services.Configure<AppSettings>(configuration.GetSection("AppSettings"));
        services.PostConfigure<AppSettings>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.Frontend.BaseUrl))
            {
                var frontendUrl = configuration["FRONTEND_URL"]
                    ?? Environment.GetEnvironmentVariable("FRONTEND_URL");
                if (!string.IsNullOrWhiteSpace(frontendUrl))
                {
                    options.Frontend.BaseUrl = frontendUrl.Trim();
                }
            }
        });
        services.AddSingleton<IValidateOptions<AdminSeedSettings>, AdminSeedSettingsValidator>();
        services.AddOptions<AdminSeedSettings>()
            .BindConfiguration(AdminSeedSettings.SectionName)
            .ValidateOnStart();
        services.AddOptions<Features.Authentication.Domain.RecoveryCodeSettings>()
            .BindConfiguration(Features.Authentication.Domain.RecoveryCodeSettings.SectionName);

        return services;
    }

    public static IServiceCollection AddPolyBucketDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        return DatabaseServiceCollectionExtensions.AddPolyBucketDatabase(services, configuration);
    }

    public static IServiceCollection AddObjectStorage(this IServiceCollection services, IConfiguration configuration)
    {
        return StorageServiceCollectionExtensions.AddObjectStorage(services, configuration);
    }

    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        return EmailServiceCollectionExtensions.AddPolyBucketEmail(services, configuration);
    }

    internal static (AppSettings AppSettings, string JwtSecret) ValidateJwtConfiguration(
        IConfiguration configuration,
        IHostEnvironment? hostEnvironment = null)
    {
        var appSettings = configuration.GetSection("AppSettings").Get<AppSettings>();
        if (appSettings?.Security == null)
        {
            throw new InvalidOperationException("AppSettings:Security configuration is missing");
        }

        var jwtSecret = JwtSecretResolver.Resolve(configuration);

        if (jwtSecret.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT Secret must be at least 32 characters long for security");
        }

        if (jwtSecret == "your-super-secret-key-with-at-least-32-characters-12345678")
        {
            var environment = hostEnvironment?.EnvironmentName
                ?? configuration["ASPNETCORE_ENVIRONMENT"]
                ?? "Development";
            if (!environment.Equals("Development", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Default JWT Secret cannot be used in production. Please set JWT_SECRET environment variable or AppSettings:Security:JwtSecret");
            }
        }

        return (appSettings, jwtSecret);
    }

    public static IServiceCollection AddPolyBucketAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        ValidateJwtConfiguration(configuration);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer()
        .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
            ApiKeyAuthenticationDefaults.AuthenticationScheme,
            _ => { });

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, config) =>
            {
                var (appSettings, jwtSecret) = ValidateJwtConfiguration(config);
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = appSettings.Security.JwtIssuer,
                    ValidAudience = appSettings.Security.JwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSecret)),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                    SaveSigninToken = true
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        if (context.Principal?.Identity is not ClaimsIdentity identity)
                            return;

                        var userId = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? identity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                            ?? identity.FindFirst("sub")?.Value;
                        if (string.IsNullOrEmpty(userId))
                            return;

                        if (identity.FindFirst(ClaimTypes.NameIdentifier) == null)
                            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, userId));

                        if (!Guid.TryParse(userId, out var userGuid))
                        {
                            context.Fail("Invalid user identifier in token.");
                            return;
                        }

                        var accountState = context.HttpContext.RequestServices
                            .GetRequiredService<IAuthenticationAccountStateService>();
                        if (!await accountState.CanAuthenticateAsync(userGuid, context.HttpContext.RequestAborted))
                        {
                            context.Fail("The account cannot authenticate.");
                        }
                    }
                };
            });

        services.AddScoped<IApiKeyValidator, ApiKeyValidator>();
        services.AddScoped<IApiKeyRequestAuthenticator, ApiKeyRequestAuthenticator>();

        return services;
    }

    public static IServiceCollection AddPolyBucketCors(this IServiceCollection services, IConfiguration configuration)
    {
        var environment = configuration["ASPNETCORE_ENVIRONMENT"] ?? "Development";
        var isDevelopment = environment.Equals("Development", StringComparison.OrdinalIgnoreCase);

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                if (isDevelopment)
                {
                    policy.SetIsOriginAllowed(_ => true)
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials();
                }
                else
                {
                    var allowedOrigins = new List<string>();
                    
                    var corsOriginsFromConfig = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
                    if (corsOriginsFromConfig != null && corsOriginsFromConfig.Length > 0)
                    {
                        allowedOrigins.AddRange(corsOriginsFromConfig);
                    }
                    
                    var corsOriginsEnv = Environment.GetEnvironmentVariable("CORS__ALLOWED_ORIGINS");
                    if (!string.IsNullOrWhiteSpace(corsOriginsEnv))
                    {
                        var origins = corsOriginsEnv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                        allowedOrigins.AddRange(origins);
                    }

                    var frontendUrl = configuration["FRONTEND_URL"]
                        ?? Environment.GetEnvironmentVariable("FRONTEND_URL");
                    if (!string.IsNullOrWhiteSpace(frontendUrl))
                    {
                        allowedOrigins.Add(frontendUrl.Trim());
                    }
                    
                    if (allowedOrigins.Count == 0)
                    {
                        throw new InvalidOperationException(
                            "CORS:AllowedOrigins must be configured in production environment via appsettings.json or CORS__ALLOWED_ORIGINS environment variable (comma-separated list)");
                    }

                    policy.WithOrigins(allowedOrigins.Distinct().ToArray())
                          .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                          .WithHeaders("Content-Type", "Authorization", "X-Requested-With")
                          .AllowCredentials();
                }
            });
        });

        return services;
    }

    public static IServiceCollection AddPolyBucketHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddNpgSql(sp => sp.GetRequiredService<IOptions<DatabaseSettings>>().Value.BuildConnectionString());

        return services;
    }

    public static IServiceCollection AddPolyBucketOpenApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddOpenApiDocument(config =>
        {
            config.DocumentName = "v1";
            config.Title = "PolyBucket API";
            config.Version = "v1";
            config.OperationProcessors.Add(new OpenApiJsonResponseDefaultsProcessor());
        });

        return services;
    }



    private static string GetJwtIssuer(IConfiguration configuration)
    {
        var jwtIssuer = configuration["AppSettings:Security:JwtIssuer"] 
            ?? configuration["JWT_ISSUER"]
            ?? Environment.GetEnvironmentVariable("JWT_ISSUER")
            ?? throw new InvalidOperationException(
                "JWT Issuer must be configured via AppSettings:Security:JwtIssuer, JWT_ISSUER environment variable, or appsettings.json");

        if (string.IsNullOrWhiteSpace(jwtIssuer))
        {
            throw new InvalidOperationException(
                "JWT Issuer must be configured via AppSettings:Security:JwtIssuer, JWT_ISSUER environment variable, or appsettings.json");
        }

        return jwtIssuer;
    }

    private static string GetJwtAudience(IConfiguration configuration)
    {
        var jwtAudience = configuration["AppSettings:Security:JwtAudience"] 
            ?? configuration["JWT_AUDIENCE"]
            ?? Environment.GetEnvironmentVariable("JWT_AUDIENCE")
            ?? throw new InvalidOperationException(
                "JWT Audience must be configured via AppSettings:Security:JwtAudience, JWT_AUDIENCE environment variable, or appsettings.json");

        return jwtAudience;
    }
} 