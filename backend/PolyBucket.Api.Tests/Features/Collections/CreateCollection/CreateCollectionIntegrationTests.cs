using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.CreateCollection;

[Collection("TestCollection")]
public class CreateCollectionIntegrationTests : CollectionsIntegrationTest
{
    public CreateCollectionIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST /api/collections returns Unauthorized.")]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Prints" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the name is missing, shorter than 3, or longer than 100, POST /api/collections returns BadRequest.")]
    public async Task Create_InvalidName_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("create-name@test.com");
        using var _ = client;

        // Act
        var missing = await client.PostAsJsonAsync("/api/collections", new { description = "No name" });
        var shortName = await client.PostAsJsonAsync("/api/collections", new { name = "ab" });
        var longName = await client.PostAsJsonAsync("/api/collections", new { name = new string('n', 101) });

        // Assert
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        shortName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longName.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When the description is longer than 500 characters, POST /api/collections returns BadRequest.")]
    public async Task Create_LongDescription_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("create-desc@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Prints", description = new string('d', 501) });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the visibility value is unknown, POST /api/collections returns BadRequest.")]
    public async Task Create_UnknownVisibility_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("create-vis@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Prints", visibility = "Sideways" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When visibility is omitted, POST /api/collections stores Private.")]
    public async Task Create_OmittedVisibility_StoresPrivate()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("create-default@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Defaulted" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.OwnerId == user.Id);
        row.Visibility.ShouldBe(CollectionVisibility.Private);
    }

    [Fact(DisplayName = "When an unlisted password is shorter than 4 or longer than 100, POST /api/collections returns BadRequest.")]
    public async Task Create_InvalidUnlistedPassword_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("create-pass@test.com");
        using var _ = client;

        // Act
        var shortPassword = await client.PostAsJsonAsync("/api/collections", new { name = "Short", visibility = "Unlisted", password = "abc" });
        var longPassword = await client.PostAsJsonAsync("/api/collections", new { name = "Long", visibility = "Unlisted", password = new string('p', 101) });

        // Assert
        shortPassword.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        longPassword.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Collections.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "When an unlisted collection has a valid password, the stored value is a hash.")]
    public async Task Create_UnlistedPassword_StoresHash()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("create-hash@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Locked", visibility = "Unlisted", password = "secret-pass" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("passwordHash");
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.OwnerId == user.Id);
        row.PasswordHash.ShouldNotBeNull();
        row.PasswordHash.ShouldNotBe("secret-pass");
    }

    [Fact(DisplayName = "When a public collection includes a password, the password is not stored.")]
    public async Task Create_PublicPassword_IsNotStored()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("create-public@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Open", visibility = "Public", password = "secret-pass" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.OwnerId == user.Id);
        row.PasswordHash.ShouldBeNull();
    }

    [Fact(DisplayName = "When the avatar is a URL, POST /api/collections returns BadRequest.")]
    public async Task Create_UrlAvatar_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var (client, _) = await UserClient("create-url@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Avatar", avatar = "https://example.com/a.svg" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the avatar SVG has an event handler, POST /api/collections stores the SVG without that handler.")]
    public async Task Create_SvgAvatar_StripsEventHandler()
    {
        // Arrange
        await ResetStateAsync();
        var (client, user) = await UserClient("create-svg@test.com");
        using var _ = client;

        // Act
        var response = await client.PostAsJsonAsync("/api/collections", new { name = "Svg Set", avatar = "<svg onload=\"alert(1)\"></svg>" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var row = await DbContext.Collections.AsNoTracking().SingleAsync(item => item.OwnerId == user.Id);
        row.Avatar.ShouldNotBeNull();
        row.Avatar.ShouldNotContain("onload");
    }
}
