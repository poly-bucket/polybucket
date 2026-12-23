using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Filaments;

[Collection("TestCollection")]
public class FilamentsIntegrationTests : BaseIntegrationTest
{
    private const string Password = "TestPassword123!";

    public FilamentsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, filament catalog routes return Unauthorized.")]
    public async Task Filaments_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var id = Guid.NewGuid();

        // Act
        var list = await client.GetAsync("/api/filaments");
        var byId = await client.GetAsync($"/api/filaments/{id}");
        var create = await client.PostAsync("/api/filaments", JsonBody());
        var update = await client.PutAsync($"/api/filaments/{id}", JsonBody());
        var delete = await client.DeleteAsync($"/api/filaments/{id}");

        // Assert
        list.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        byId.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        create.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        update.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        delete.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When signed in as a normal user, filament reads succeed and writes return Forbidden.")]
    public async Task Filaments_User_ReadOk_WriteForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("filament-user@test.com");
        var id = Guid.NewGuid();

        // Act
        var list = await client.GetAsync("/api/filaments");
        var byId = await client.GetAsync($"/api/filaments/{id}");
        var create = await client.PostAsync("/api/filaments", JsonBody());
        var update = await client.PutAsync($"/api/filaments/{id}", JsonBody());
        var delete = await client.DeleteAsync($"/api/filaments/{id}");

        // Assert
        list.StatusCode.ShouldBe(HttpStatusCode.OK);
        byId.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        create.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        update.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        delete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When ADMIN_SYSTEM_SETTINGS is granted, filament create update and delete succeed.")]
    public async Task Filaments_SystemSettingsHolder_CanMutate()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await SystemSettingsClientAsync("filament-admin@test.com");

        // Act
        var create = await client.PostAsync("/api/filaments", JsonBody(manufacturer: "Batch1", color: "Blue"));
        create.EnsureSuccessStatusCode();
        var created = await create.Content.ReadFromJsonAsync<FilamentDto>();
        created.ShouldNotBeNull();
        var update = await client.PutAsync(
            $"/api/filaments/{created.Id}",
            JsonBody(manufacturer: "Batch1", color: "Green"));
        var delete = await client.DeleteAsync($"/api/filaments/{created.Id}");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task<HttpClient> UserClientAsync(string email)
    {
        var user = await UserFactory.CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClientAsync(email);
    }

    private async Task<HttpClient> SystemSettingsClientAsync(string email)
    {
        var user = await UserFactory.CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Fl{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_SYSTEM_SETTINGS);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClientAsync(email);
    }

    private async Task<HttpClient> AuthorizedClientAsync(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static StringContent JsonBody(string manufacturer = "Acme", string color = "Red") =>
        new(
            $$"""{"manufacturer":"{{manufacturer}}","type":"Pla","color":"{{color}}","diameter":"1.75"}""",
            Encoding.UTF8,
            "application/json");

    private sealed record FilamentDto(Guid Id);
}