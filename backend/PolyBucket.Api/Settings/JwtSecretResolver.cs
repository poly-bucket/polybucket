namespace PolyBucket.Api.Settings;

public static class JwtSecretResolver
{
    public static string Resolve(IConfiguration configuration)
    {
        return ResolveInternal(configuration, includeLegacyJwtSecretKey: false);
    }

    public static string ResolveForFederation(IConfiguration configuration)
    {
        return ResolveInternal(configuration, includeLegacyJwtSecretKey: true);
    }

    private static string ResolveInternal(IConfiguration configuration, bool includeLegacyJwtSecretKey)
    {
        var appSettings = configuration.GetSection("AppSettings").Get<AppSettings>();
        var secret = FirstSet(
            configuration["AppSettings:Security:JwtSecret"],
            configuration["JWT_SECRET"],
            Environment.GetEnvironmentVariable("JWT_SECRET"),
            appSettings?.Security?.JwtSecret);

        if (secret == null && includeLegacyJwtSecretKey)
        {
            secret = FirstSet(configuration["Jwt:SecretKey"]);
        }

        if (secret == null)
        {
            throw new InvalidOperationException(
                "JWT SecretKey not configured. Set AppSettings:Security:JwtSecret or JWT_SECRET.");
        }

        return secret;
    }

    private static string? FirstSet(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}