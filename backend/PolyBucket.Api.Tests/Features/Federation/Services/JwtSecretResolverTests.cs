using Microsoft.Extensions.Configuration;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class JwtSecretResolverTests
{
    [Fact(DisplayName = "Resolve prefers AppSettings:Security:JwtSecret.")]
    public void Resolve_ReadsAppSettingsSecret()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = "development-secret-key-replace-with-long-random-string"
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe("development-secret-key-replace-with-long-random-string");
    }

    [Fact(DisplayName = "Resolve falls back to JWT_SECRET configuration key.")]
    public void Resolve_ReadsJwtSecretConfigurationKey()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT_SECRET"] = "docker-compose-development-jwt-secret-key-min-32"
            })
            .Build();

        // Act
        var secret = JwtSecretResolver.Resolve(configuration);

        // Assert
        secret.ShouldBe("docker-compose-development-jwt-secret-key-min-32");
    }
}