using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Extensions;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Extensions;

public class AddPolyBucketAuthenticationTests
{
    private const string FallbackSecret = "production-fallback-jwt-secret-key-min-32-chars";
    private const string DefaultBlockedSecret = "your-super-secret-key-with-at-least-32-characters-12345678";

    [Fact(DisplayName = "AddPolyBucketAuthentication succeeds in Production when JWT_SECRET supplies the secret.")]
    public void AddPolyBucketAuthentication_Production_JwtSecretFallback_Succeeds()
    {
        // Arrange
        var configuration = BuildSecurityConfiguration(
            environment: "Production",
            appSettingsJwtSecret: "",
            jwtSecretConfiguration: FallbackSecret);

        // Act
        var act = () => RegisterAuthentication(configuration);

        // Assert
        act.ShouldNotThrow();
    }

    [Fact(DisplayName = "AddPolyBucketAuthentication throws in Production when no JWT secret is configured.")]
    public void AddPolyBucketAuthentication_Production_NoSecret_Throws()
    {
        // Arrange
        var configuration = BuildSecurityConfiguration(
            environment: "Production",
            appSettingsJwtSecret: "",
            jwtSecretConfiguration: null);

        // Act
        var act = () => RegisterAuthentication(configuration);

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    [Fact(DisplayName = "AddPolyBucketAuthentication rejects secrets shorter than 32 characters.")]
    public void AddPolyBucketAuthentication_ShortSecret_Throws()
    {
        // Arrange
        var configuration = BuildSecurityConfiguration(
            environment: "Production",
            appSettingsJwtSecret: "short-secret",
            jwtSecretConfiguration: null);

        // Act
        var act = () => RegisterAuthentication(configuration);

        // Assert
        var ex = act.ShouldThrow<InvalidOperationException>();
        ex.Message.ShouldContain("32 characters");
    }

    [Fact(DisplayName = "AddPolyBucketAuthentication rejects the known default secret outside Development.")]
    public void AddPolyBucketAuthentication_Production_DefaultSecret_Throws()
    {
        // Arrange
        var configuration = BuildSecurityConfiguration(
            environment: "Production",
            appSettingsJwtSecret: DefaultBlockedSecret,
            jwtSecretConfiguration: null);

        // Act
        var act = () => RegisterAuthentication(configuration);

        // Assert
        var ex = act.ShouldThrow<InvalidOperationException>();
        ex.Message.ShouldContain("Default JWT Secret");
    }

    [Fact(DisplayName = "AddPolyBucketAuthentication allows the known default secret in Development.")]
    public void AddPolyBucketAuthentication_Development_DefaultSecret_Succeeds()
    {
        // Arrange
        var configuration = BuildSecurityConfiguration(
            environment: "Development",
            appSettingsJwtSecret: DefaultBlockedSecret,
            jwtSecretConfiguration: null);

        // Act
        var act = () => RegisterAuthentication(configuration);

        // Assert
        act.ShouldNotThrow();
    }

    private static void RegisterAuthentication(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddPolyBucketAuthentication(configuration);
        _ = services.BuildServiceProvider();
    }

    private static IConfiguration BuildSecurityConfiguration(
        string environment,
        string? appSettingsJwtSecret,
        string? jwtSecretConfiguration)
    {
        var values = new Dictionary<string, string?>
        {
            ["ASPNETCORE_ENVIRONMENT"] = environment,
            ["AppSettings:Security:JwtIssuer"] = "polybucket-api",
            ["AppSettings:Security:JwtAudience"] = "polybucket-client"
        };

        if (appSettingsJwtSecret != null)
        {
            values["AppSettings:Security:JwtSecret"] = appSettingsJwtSecret;
        }

        if (jwtSecretConfiguration != null)
        {
            values["JWT_SECRET"] = jwtSecretConfiguration;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}