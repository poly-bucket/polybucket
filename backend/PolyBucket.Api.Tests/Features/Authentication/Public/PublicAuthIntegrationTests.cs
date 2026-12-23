using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolyBucket.Api;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Middleware;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Public;

[Collection("TestCollection")]
public class GetRegistrationStatusIntegrationTests : BaseIntegrationTest
{
    public GetRegistrationStatusIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the site is private, registration status stays available to an anonymous caller.")]
    public async Task RegistrationStatus_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/auth/registration-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AuthHostSupport.AssertNoPrivateSiteMarker(response);
    }
}

[Collection("TestCollection")]
public class GetSiteAccessIntegrationTests : BaseIntegrationTest
{
    public GetSiteAccessIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the site is private, site access stays available to an anonymous caller.")]
    public async Task SiteAccess_PrivateSite_Returns200WithoutMarker()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/auth/site-access");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AuthHostSupport.AssertNoPrivateSiteMarker(response);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("allowPublicBrowsing").GetBoolean().ShouldBeFalse();
    }
}

[Collection("TestCollection")]
public class OAuthIntegrationTests : BaseIntegrationTest
{
    public OAuthIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the OAuth provider is unknown, authorize returns BadRequest.")]
    public async Task Authorize_UnknownProvider_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await using var host = CreateHost(oauth => oauth.Setup(service => service.GetAuthorizationUrlAsync(
                "not-a-provider",
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Unknown provider")));
        var client = host.CreateClient();

        // Act
        var response = await client.GetAsync("/api/auth/oauth/not-a-provider/authorize?redirectUri=https://example.com/callback");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid OAuth provider");
    }

    [Fact(DisplayName = "When the OAuth callback has no state, the response is Unauthorized.")]
    public async Task Callback_MissingState_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await using var host = CreateHost(_ => { });
        var client = host.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/oauth/google/callback", new
        {
            provider = "google",
            code = "unused"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the OAuth callback reports an error, the response is BadRequest and contains no token.")]
    public async Task Callback_Error_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await using var host = CreateHost(_ => { });
        var client = host.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/oauth/google/callback", new
        {
            provider = "google",
            code = "unused",
            error = "access_denied",
            errorDescription = "The user denied access"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("The user denied access");
        body.ShouldNotContain("accessToken", Case.Insensitive);
    }

    [Fact(DisplayName = "When the caller is impersonating, the OAuth callback returns Forbidden and authorize stays available.")]
    public async Task OAuth_WhileImpersonating_BlocksCallback()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("oauth-impersonate@test.com");
        await using var host = CreateHost(oauth => oauth.Setup(service => service.GetAuthorizationUrlAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Unknown provider")));
        var client = host.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var authorize = await client.GetAsync("/api/auth/oauth/google/authorize?redirectUri=https://example.com/callback");
        var callback = await client.PostAsJsonAsync("/api/auth/oauth/google/callback", new
        {
            provider = "google",
            code = "unused",
            error = "access_denied"
        });

        // Assert
        authorize.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await authorize.Content.ReadAsStringAsync()).ShouldNotContain(ImpersonationGuardMiddleware.BlockedMessage);
        await AuthHostSupport.AssertImpersonationBlockedAsync(callback);
    }

    private WebApplicationFactory<Program> CreateHost(Action<Mock<IOAuthService>> configure)
    {
        var oauth = new Mock<IOAuthService>();
        configure(oauth);
        return Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services => services.AddSingleton(oauth.Object));
        });
    }
}
