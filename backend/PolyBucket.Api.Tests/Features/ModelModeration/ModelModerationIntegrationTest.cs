using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Tests.Features.ACL;

namespace PolyBucket.Api.Tests.Features.ModelModeration;

public abstract class ModelModerationIntegrationTest : global::PolyBucket.Api.Tests.BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";

    protected ModelModerationIntegrationTest(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected override async Task ResetStateAsync()
    {
        await base.ResetStateAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
    }

    protected async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected async Task<User> CreateUserWithPermissionsAsync(string email, params string[] permissions)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, $"mod-{Guid.NewGuid():N}"[..16], priority: 400);
        foreach (var permission in permissions)
        {
            await AclIntegrationUsers.Grant(DbContext, role.Id, permission);
        }

        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return user;
    }

    protected async Task<User> CreateUserInRoleAsync(string email, string roleName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return user;
    }

    protected async Task SeedModerationSettingsAsync(bool requireModeration, bool autoApprove)
    {
        if (!await DbContext.SystemSetups.AnyAsync())
        {
            DbContext.SystemSetups.Add(new SystemSetup
            {
                Id = Guid.NewGuid(),
                RequireModeration = requireModeration,
                AutoApproveModels = autoApprove,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var setup = await DbContext.SystemSetups.FirstAsync();
            setup.RequireModeration = requireModeration;
            setup.AutoApproveModels = autoApprove;
        }

        var modelSettings = await DbContext.ModelSettings.FirstOrDefaultAsync();
        if (modelSettings == null)
        {
            DbContext.ModelSettings.Add(new ModelSettings
            {
                Id = Guid.NewGuid(),
                RequireUploadModeration = true,
                RequireModeratorApproval = true,
                AutoApproveVerifiedUsers = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            modelSettings.RequireUploadModeration = true;
            modelSettings.RequireModeratorApproval = true;
            modelSettings.AutoApproveVerifiedUsers = false;
            modelSettings.UpdatedAt = DateTime.UtcNow;
        }

        await DbContext.SaveChangesAsync();
    }

    protected async Task SetRejectionPolicyAsync(bool enabled, bool requireReason)
    {
        var settings = await DbContext.ModelSettings.SingleAsync();
        settings.EnableModelRejection = enabled;
        settings.RequireRejectionReason = requireReason;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
    }

    protected async Task<User> CreateModeratorUserAsync(string email = "moderator@test.com")
    {
        var moderatorRole = await DbContext.Roles.FirstAsync(role => role.Name == "Moderator");
        var user = await CreateTestUser(email, Password);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, moderatorRole.Id);

        var moderationPermissions = PermissionConstants.DefaultRoles.MODERATOR.Values
            .SelectMany(permission => permission)
            .Distinct()
            .ToList();

        var permissionEntities = await DbContext.Permissions
            .Where(permission => moderationPermissions.Contains(permission.Name))
            .ToListAsync();

        foreach (var permission in permissionEntities)
        {
            if (!await DbContext.RolePermissions.AnyAsync(row => row.RoleId == moderatorRole.Id && row.PermissionId == permission.Id))
            {
                DbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = moderatorRole.Id,
                    PermissionId = permission.Id,
                    IsGranted = true
                });
            }
        }

        await DbContext.SaveChangesAsync();
        return user;
    }

    protected async Task<ModerationLibrary> SeedLibraryAsync()
    {
        var author = await CreateTestUser("library-author@test.com", Password);
        var reviewer = await CreateTestUser("library-reviewer@test.com", Password);
        reviewer.Username = "ada";
        await DbContext.SaveChangesAsync();

        var pendingPublic = AddModel(author, "Pending Public", PrivacySettings.Public, isPublic: false);
        var pendingPrivate = AddModel(author, "Pending Private", PrivacySettings.Private, isPublic: false);
        var approvedByReviewer = AddModel(author, "Human Approved", PrivacySettings.Public, isPublic: true);
        var approvedWithoutReviewer = AddModel(author, "Auto Approved", PrivacySettings.Public, isPublic: true);
        var rejected = AddModel(author, "Rejected Mesh", PrivacySettings.Public, isPublic: false);
        var deletedPending = AddModel(author, "Deleted Pending", PrivacySettings.Public, isPublic: false, deletedAt: DateTime.UtcNow);

        AddRecord(pendingPublic, ModelModerationStatus.Pending);
        AddRecord(pendingPrivate, ModelModerationStatus.Pending);
        AddRecord(approvedByReviewer, ModelModerationStatus.Approved, reviewer.Id);
        AddRecord(approvedWithoutReviewer, ModelModerationStatus.Approved);
        AddRecord(rejected, ModelModerationStatus.Rejected, reviewer.Id, "The mesh is not manifold.");
        AddRecord(deletedPending, ModelModerationStatus.Pending);
        await DbContext.SaveChangesAsync();

        return new ModerationLibrary(
            author,
            reviewer,
            pendingPublic,
            pendingPrivate,
            approvedByReviewer,
            approvedWithoutReviewer,
            rejected,
            deletedPending);
    }

    protected async Task<HttpResponseMessage> UploadPublicModelAsync(HttpClient client, string name)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(name), "Name");
        content.Add(new StringContent("Needs approval"), "Description");
        content.Add(new StringContent("Public"), "Privacy");
        content.Add(new StringContent("CCBy4"), "License");
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("solid test endsolid"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "Files", "test.stl");
        return await client.PostAsync("/api/models", content);
    }

    protected async Task<Model> ReloadModelAsync(Guid modelId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Models.Include(model => model.Tags).FirstAsync(model => model.Id == modelId);
    }

    protected async Task<ModerationAuditLog?> FindAuditAsync(Guid modelId, ModerationAction action)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.ModerationAuditLogs.AsNoTracking()
            .FirstOrDefaultAsync(log => log.ModelId == modelId && log.Action == action);
    }

    protected async Task<List<Notification>> FindNoticesAsync(Guid userId, NotificationType type)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Notifications.AsNoTracking()
            .Where(notice => notice.UserId == userId && notice.Type == type)
            .ToListAsync();
    }

    protected static Guid ExtractModelId(string json)
    {
        using var doc = JsonDocument.Parse(json);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.NameEquals("model") && prop.Value.TryGetProperty("id", out var idProp))
            {
                return Guid.Parse(idProp.GetString()!);
            }
        }

        throw new InvalidOperationException("Model id not found in response");
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    private static Model AddModel(User author, string name, PrivacySettings privacy, bool isPublic, DateTime? deletedAt = null)
    {
        return new Model
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = $"{name} description",
            License = LicenseTypes.MIT,
            Privacy = privacy,
            IsPublic = isPublic,
            AuthorId = author.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = deletedAt
        };
    }

    private void AddRecord(Model model, ModelModerationStatus status, Guid? reviewerId = null, string? reason = null)
    {
        DbContext.Models.Add(model);
        DbContext.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Status = status,
            SubmittedAt = DateTime.UtcNow,
            ReviewedAt = status == ModelModerationStatus.Pending ? null : DateTime.UtcNow,
            ReviewedByUserId = reviewerId,
            RejectionReason = reason
        });
    }

    protected sealed record ModerationLibrary(
        User Author,
        User Reviewer,
        Model PendingPublic,
        Model PendingPrivate,
        Model ApprovedByReviewer,
        Model ApprovedWithoutReviewer,
        Model Rejected,
        Model DeletedPending);
}
