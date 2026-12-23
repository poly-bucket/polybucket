using Microsoft.Extensions.Configuration;
using PolyBucket.Api.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Settings;

public class JwtSecretResolverTests
{
    private const string AppSettingsSecret = "development-secret-key-replace-with-long-random-string";
    private const string JwtSecretEnvFallback = "docker-compose-development-jwt-secret-key-min-32";

    [Fact(DisplayName = "Resolve prefers AppSettings:Security:JwtSecret.")]
    public void Resolve_ReadsAppSettingsSecret()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = AppSettingsSecret
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe(AppSettingsSecret);
    }

    [Fact(DisplayName = "Resolve falls back to JWT_SECRET configuration key when app settings secret is missing.")]
    public void Resolve_ReadsJwtSecretConfigurationKey()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT_SECRET"] = JwtSecretEnvFallback
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe(JwtSecretEnvFallback);
    }

    [Fact(DisplayName = "Resolve falls back to JWT_SECRET when app settings secret is empty.")]
    public void Resolve_EmptyAppSettingsSecret_FallsBackToJwtSecret()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = "",
                ["JWT_SECRET"] = JwtSecretEnvFallback
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe(JwtSecretEnvFallback);
    }

    [Fact(DisplayName = "Resolve falls back to JWT_SECRET when app settings secret is whitespace.")]
    public void Resolve_WhitespaceAppSettingsSecret_FallsBackToJwtSecret()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = "   ",
                ["JWT_SECRET"] = JwtSecretEnvFallback
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe(JwtSecretEnvFallback);
    }

    [Fact(DisplayName = "Resolve prefers non-empty app settings secret over JWT_SECRET.")]
    public void Resolve_PrefersAppSettingsOverJwtSecret()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = AppSettingsSecret,
                ["JWT_SECRET"] = JwtSecretEnvFallback
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe(AppSettingsSecret);
    }

    [Fact(DisplayName = "Resolve throws when every source is missing or whitespace.")]
    public void Resolve_NoSecret_Throws()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = "  "
            })
            .Build();

        // Act
        var act = () => JwtSecretResolver.Resolve(configuration);

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    [Fact(DisplayName = "ResolveForFederation falls back to Jwt:SecretKey when shared sources are unset.")]
    public void ResolveForFederation_ReadsLegacyJwtSecretKey()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "federation-legacy-jwt-secret-key-minimum-32"
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.ResolveForFederation(configuration);

        // Assert
        secret.ShouldBe("federation-legacy-jwt-secret-key-minimum-32");
    }

    [Fact(DisplayName = "Resolve does not read Jwt:SecretKey.")]
    public void Resolve_IgnoresLegacyJwtSecretKey()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "federation-legacy-jwt-secret-key-minimum-32"
            })
            .Build();

        // Act
        var act = () => JwtSecretResolver.Resolve(configuration);

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }
}