using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DeleteAllModels;

[Collection("TestCollection")]
public class DeleteAllModelsIntegrationTests : BaseIntegrationTest
{
    public DeleteAllModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When deleting all models without authentication, the endpoint returns Unauthorized.")]
    public async Task DeleteAll_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.SendAsync(DeleteRequest("secret"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a signed-in user lacks admin.manage.users, delete all models returns Forbidden.")]
    public async Task DeleteAll_UserWithoutPermission_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser();
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.SendAsync(DeleteRequest("secret"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin sends a blank password, model validation returns BadRequest.")]
    public async Task DeleteAll_BlankPassword_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateAdminAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.SendAsync(DeleteRequest(""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When an admin sends the wrong password, delete all models returns Unauthorized and preserves models.")]
    public async Task DeleteAll_WrongPassword_ReturnsUnauthorizedAndPreservesModels()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        await ModelFactory.CreateTestModel(owner.Id);
        var admin = await CreateAdminAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.SendAsync(DeleteRequest("wrong-password"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Models.CountAsync()).ShouldBe(1);
    }

    [Fact(DisplayName = "When an admin sends their valid password, delete all models removes the rows and a second call deletes zero.")]
    public async Task DeleteAll_Admin_DeletesModelsThenReturnsZero()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        await ModelFactory.CreateTestModel(owner.Id);
        await ModelFactory.CreateTestModel("Second", "Second model", owner.Id);
        var admin = await CreateAdminAsync();
        var client = await ClientFor(admin.Email);

        // Act
        var first = await client.SendAsync(DeleteRequest("TestPassword123!"));
        var second = await client.SendAsync(DeleteRequest("TestPassword123!"));

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await first.Content.ReadAsStringAsync()))
        {
            doc.RootElement.GetProperty("deletedCount").GetInt32().ShouldBe(2);
        }

        (await DbContext.Models.CountAsync()).ShouldBe(0);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var secondDoc = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        secondDoc.RootElement.GetProperty("deletedCount").GetInt32().ShouldBe(0);
    }

    private async Task<PolyBucket.Database.Entities.Models.User> CreateAdminAsync()
    {
        var admin = await UserFactory.CreateTestUser($"admin-{Guid.NewGuid():N}@example.com");
        var role = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, admin.Id, role);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.ADMIN_MANAGE_USERS);
        return admin;
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static HttpRequestMessage DeleteRequest(string adminPassword)
    {
        return new HttpRequestMessage(HttpMethod.Delete, "/api/admin/models/delete-all")
        {
            Content = JsonContent.Create(new { adminPassword })
        };
    }
}
