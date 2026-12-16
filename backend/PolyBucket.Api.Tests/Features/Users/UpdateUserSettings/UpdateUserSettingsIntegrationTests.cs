using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Printers;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UpdateUserSettings;

[Collection("TestCollection")]
public class UpdateUserSettingsIntegrationTests : BaseIntegrationTest
{
    public UpdateUserSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When update settings has no token, the API returns 401.")]
    public async Task UpdateUserSettings_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/users/settings", new { language = "en" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When settings are valid, the saved row belongs to the caller.")]
    public async Task UpdateUserSettings_Valid_PersistsCallerRow()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-put@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PutAsJsonAsync("/api/users/settings", new
        {
            language = "en",
            theme = "light",
            timeZone = "UTC",
            defaultPrinterId = PrinterCatalog.PrusaMk3sPlusId
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Set<global::PolyBucket.Database.Entities.Users.UserSettings>().AsNoTracking()
            .SingleAsync(row => row.UserId == user.Id);
        stored.Language.ShouldBe("en");
        stored.Theme.ShouldBe("light");
        stored.TimeZone.ShouldBe("UTC");
        stored.DefaultPrinterId.ShouldBe(PrinterCatalog.PrusaMk3sPlusId);
    }

    [Fact(DisplayName = "When the language is invalid, update settings returns 400.")]
    public async Task UpdateUserSettings_InvalidLanguage_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-language@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PutAsJsonAsync("/api/users/settings", new { language = "fr" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid language");
    }

    [Fact(DisplayName = "When the theme is invalid, update settings returns 400.")]
    public async Task UpdateUserSettings_InvalidTheme_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-theme@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PutAsJsonAsync("/api/users/settings", new { theme = "neon" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid theme");
    }

    [Fact(DisplayName = "When the time zone is invalid, update settings returns 400.")]
    public async Task UpdateUserSettings_InvalidTimeZone_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-zone@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PutAsJsonAsync("/api/users/settings", new { timeZone = "Not/AZone" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid time zone");
    }

    [Fact(DisplayName = "When the printer id is unknown, update settings returns 400.")]
    public async Task UpdateUserSettings_InvalidPrinter_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-printer@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PutAsJsonAsync("/api/users/settings", new { defaultPrinterId = Guid.NewGuid() });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
