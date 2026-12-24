using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Tests.Features.ACL;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Collections;

public abstract class CollectionsIntegrationTest : BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";
    protected const string UnverifiedPassword = "Password123!";

    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected CollectionsIntegrationTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected async Task<(HttpClient Client, User User)> UserClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<HttpClient> ClientFor(string email, string roleName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<(HttpClient Client, User User)> AdminClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<(HttpClient Client, User User)> ClientWithModelViewPrivateAsync(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Mvp{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.MODEL_VIEW_PRIVATE);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<(HttpClient Client, User User)> ClientWithDeleteAnyAsync(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Col{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, PermissionConstants.COLLECTION_DELETE_ANY);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<Collection> SeedCollectionAsync(
        Guid ownerId,
        string name,
        CollectionVisibility visibility = CollectionVisibility.Private,
        string? passwordHash = null,
        bool favorite = false,
        DateTime? deletedAt = null,
        int displayOrder = 0,
        string? description = null)
    {
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Visibility = visibility,
            PasswordHash = passwordHash,
            Favorite = favorite,
            DisplayOrder = displayOrder,
            OwnerId = ownerId,
            CreatedById = ownerId,
            UpdatedById = ownerId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = deletedAt,
            DeletedById = deletedAt == null ? null : ownerId
        };
        DbContext.Collections.Add(collection);
        await DbContext.SaveChangesAsync();
        return collection;
    }

    protected async Task<Model> SeedModelAsync(Guid authorId, DateTime? deletedAt = null, string name = "Linked model")
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = "Linked",
            AuthorId = authorId,
            CreatedById = authorId,
            UpdatedById = authorId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = deletedAt,
            DeletedById = deletedAt == null ? null : authorId
        };
        DbContext.Models.Add(model);
        await DbContext.SaveChangesAsync();
        return model;
    }

    protected async Task SeedLinkAsync(Guid collectionId, Guid modelId)
    {
        DbContext.CollectionModels.Add(new CollectionModel
        {
            CollectionId = collectionId,
            ModelId = modelId,
            AddedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
    }

    protected async Task SeedCollectionCommentAsync(Guid authorId, Guid collectionId)
    {
        DbContext.EnhancedComments.Add(new EnhancedComment
        {
            Id = Guid.NewGuid(),
            Content = "note",
            AuthorId = authorId,
            TargetId = collectionId,
            TargetType = CommentTargetType.Collection,
            CreatedById = authorId,
            UpdatedById = authorId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
    }

    protected async Task SetCollectionsAccessAsync(bool enabled, FeatureDisabledMode disabledMode)
    {
        var settings = await DbContext.ModelSettings.FirstAsync();
        settings.EnableModelCollections = enabled;
        settings.CollectionsDisabledMode = disabledMode;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelFeaturePolicy>().Invalidate();
        DbContext.ChangeTracker.Clear();
    }

    protected async Task<(string Token, User User)> RegisterUnverifiedAsync(string email)
    {
        await EnableEmailVerificationAsync();
        Client.DefaultRequestHeaders.Authorization = null;
        var register = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            username = email.Split('@')[0],
            password = UnverifiedPassword,
            confirmPassword = UnverifiedPassword
        });
        register.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = await GetAuthToken(email, UnverifiedPassword);
        DbContext.ChangeTracker.Clear();
        var user = await DbContext.Users.AsNoTracking().SingleAsync(item => item.Email == email);
        return (token, user);
    }

    protected HttpClient ClientWithToken(string token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected static Task<HttpResponseMessage> DeleteAllAsync(HttpClient client, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/collections/delete-all")
        {
            Content = JsonContent.Create(body)
        };
        return client.SendAsync(request);
    }

    private async Task EnableEmailVerificationAsync()
    {
        if (!await DbContext.SystemSetups.AnyAsync())
        {
            DbContext.SystemSetups.Add(new SystemSetup
            {
                Id = Guid.NewGuid(),
                AllowUserRegistration = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var setup = await DbContext.SystemSetups.FirstAsync();
            setup.AllowUserRegistration = true;
        }

        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Log) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailPublicBaseUrl, Value = "https://models.polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailRequireVerification, Value = "true" });
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<IEmailSettingsResolver>().Invalidate();
        Factory.EmailTransport.Clear();
    }

    private async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
