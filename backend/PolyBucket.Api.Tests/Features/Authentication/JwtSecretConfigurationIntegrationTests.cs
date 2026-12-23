using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Tests.Factories;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication;

[Collection("TestCollection")]
public class JwtSecretConfigurationIntegrationTests : BaseIntegrationTest
{
    private const string FallbackSecret = "integration-jwt-secret-fallback-key-min-32-chars";

    public JwtSecretConfigurationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "Login and /api/auth/me succeed when only JWT_SECRET supplies the signing secret.")]
    public async Task Login_UsesJwtSecretFallback_IssuesTokenAcceptedByMiddleware()
    {
        // Arrange
        await using var hostFactory = CreateJwtSecretFallbackFactory();
        var password = "TestPassword123!";
        await using var scope = hostFactory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PolyBucketDbContext>();
        var userFactory = new TestUserFactory(dbContext);
        var user = await userFactory.CreateTestUser(password: password);

        using var client = hostFactory.CreateClient();
        var command = new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = password
        };

        // Act
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", command);
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginCommandResponse>();
        loginResult.ShouldNotBeNull();
        loginResult.Token.ShouldNotBeNullOrEmpty();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResult.Token);
        var meResponse = await client.GetAsync("/api/auth/me");

        // Assert
        meResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Production host starts when shipped JwtSecret is unset and JWT_SECRET is configured.")]
    public void ProductionStartup_WithJwtSecretFallback_Succeeds()
    {
        // Arrange
        using var hostFactory = CreateProductionJwtSecretFallbackFactory();

        // Act
        var act = () => hostFactory.CreateClient();

        // Assert
        act.ShouldNotThrow();
    }

    [Fact(DisplayName = "Production host fails startup when JwtSecret is unset and JWT_SECRET is missing.")]
    public void ProductionStartup_WithoutJwtSecret_Throws()
    {
        // Arrange
        using var hostFactory = CreateProductionWithoutJwtSecretFactory();

        // Act
        var act = () => hostFactory.CreateClient();

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    private WebApplicationFactory<Program> CreateJwtSecretFallbackFactory()
    {
        return Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppSettings:Security:JwtSecret"] = "",
                    ["JWT_SECRET"] = FallbackSecret,
                    ["AppSettings:Security:JwtIssuer"] = "polybucket-test-api",
                    ["AppSettings:Security:JwtAudience"] = "polybucket-test-client"
                });
            });
        });
    }

    private WebApplicationFactory<Program> CreateProductionJwtSecretFallbackFactory()
    {
        return Factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppSettings:Security:JwtSecret"] = "",
                    ["JWT_SECRET"] = FallbackSecret,
                    ["Admin__Password"] = "PolybucketProductionSmoke123!",
                    ["Database:SkipHostDatabaseInitialization"] = "true"
                });
            });
        });
    }

    private WebApplicationFactory<Program> CreateProductionWithoutJwtSecretFactory()
    {
        return Factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppSettings:Security:JwtSecret"] = "",
                    ["JWT_SECRET"] = "",
                    ["Admin__Password"] = "PolybucketProductionSmoke123!",
                    ["Database:SkipHostDatabaseInitialization"] = "true"
                });
            });
        });
    }
}