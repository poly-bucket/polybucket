using PolyBucket.Api.Settings;

namespace PolyBucket.Api.Features.Federation.Services;

public static class JwtSecretResolver
{
    public static string Resolve(IConfiguration configuration)
    {
        var appSettings = configuration.GetSection("AppSettings").Get<AppSettings>();
        var secret = configuration["AppSettings:Security:JwtSecret"]
            ?? configuration["JWT_SECRET"]
            ?? Environment.GetEnvironmentVariable("JWT_SECRET")
            ?? appSettings?.Security?.JwtSecret
            ?? configuration["Jwt:SecretKey"];

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "JWT SecretKey not configured. Set AppSettings:Security:JwtSecret or JWT_SECRET.");
        }

        return secret;
    }
}