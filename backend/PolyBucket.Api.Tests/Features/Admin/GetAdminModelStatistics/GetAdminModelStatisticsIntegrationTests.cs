using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Admin.GetAdminModelStatistics.Domain;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.ModelModeration;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetAdminModelStatistics;

[Collection("TestCollection")]
public class GetAdminModelStatisticsIntegrationTests : BaseIntegrationTest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public GetAdminModelStatisticsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller has no token, model statistics returns 401.")]
    public async Task GetAdminModelStatistics_NoToken_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/admin/models/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a normal user requests model statistics, the API returns Forbidden.")]
    public async Task GetAdminModelStatistics_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var reader = await UserFactory.CreateTestUser("stats-empty@test.com");
        using var client = await CreateAuthorizedClient(reader.Email);

        // Act
        var response = await client.GetAsync("/api/admin/models/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When ADMIN_VIEW_ANALYTICS is granted, model statistics returns 200.")]
    public async Task GetAdminModelStatistics_AnalyticsPermission_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await UserFactory.CreateTestUser("stats-analytics@test.com");
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"An{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, "admin.view.analytics");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        using var client = await CreateAuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync("/api/admin/models/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When live and deleted models exist, statistics keep live counts and the top ten uploaders.")]
    public async Task GetAdminModelStatistics_PopulatedCatalog_ReturnsLiveCounts()
    {
        // Arrange
        await ResetStateAsync();
        var reader = await UserFactory.CreateTestUser("stats-reader@test.com");
        var analyticsRole = await AclIntegrationUsers.AddRole(DbContext, ($"St{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, analyticsRole.Id, "admin.view.analytics");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, reader.Id, analyticsRole.Id);
        var highUsers = new List<User>();
        for (var index = 0; index < 10; index++)
        {
            highUsers.Add(await UserFactory.CreateTestUser($"stats-high-{index}@test.com"));
        }

        var low = await UserFactory.CreateTestUser("stats-low@test.com");
        var bulkCreated = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var bulkUpdated = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var newestCreated = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var newestUpdated = new DateTime(2024, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        var deletedCreated = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var deletedUpdated = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var lead = highUsers[9];

        for (var index = 0; index < 9; index++)
        {
            AddModel(highUsers[index].Id, $"High {index} a", PrivacySettings.Public, bulkCreated, bulkUpdated);
            AddModel(highUsers[index].Id, $"High {index} b", PrivacySettings.Public, bulkCreated, bulkUpdated);
        }

        AddModel(lead.Id, "Lead a", PrivacySettings.Public, bulkCreated, bulkUpdated);
        AddModel(lead.Id, "Lead b", PrivacySettings.Public, bulkCreated, bulkUpdated);

        var flagged = await ModelFactory.CreateTestModel("Flagged public", "Statistics seed", lead.Id);
        flagged.Privacy = PrivacySettings.Public;
        flagged.CreatedAt = newestCreated;
        flagged.UpdatedAt = bulkUpdated;
        flagged.AIGenerated = true;
        flagged.WIP = true;
        flagged.NSFW = true;
        flagged.IsRemix = true;

        var privateModel = AddModel(lead.Id, "Private model", PrivacySettings.Private, bulkCreated, newestUpdated);
        var unlisted = AddModel(low.Id, "Unlisted model", PrivacySettings.Unlisted, bulkCreated, bulkUpdated);
        var deleted = AddModel(lead.Id, "Deleted model", PrivacySettings.Public, deletedCreated, deletedUpdated, deletedAt: deletedCreated);

        AddFile(flagged, "Part.STL", 1024);
        AddFile(flagged, "part.stl", 1024);
        AddFile(flagged, "gone.obj", 5000, deletedAt: bulkUpdated);
        AddFile(deleted, "orphan.obj", 2048);
        AddFile(privateModel, "readme", 100);

        AddModeration(flagged, ModelModerationStatus.Pending);
        AddModeration(privateModel, ModelModerationStatus.Approved);
        AddModeration(unlisted, ModelModerationStatus.Rejected);
        await DbContext.SaveChangesAsync();

        using var client = await CreateAuthorizedClient(reader.Email);

        // Act
        var response = await client.GetAsync("/api/admin/models/statistics");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadBody(response);
        body.TotalModels.ShouldBe(23);
        body.PublicModels.ShouldBe(21);
        body.PrivateModels.ShouldBe(1);
        body.UnlistedModels.ShouldBe(1);
        body.AIGeneratedModels.ShouldBe(1);
        body.WorkInProgressModels.ShouldBe(1);
        body.NSFWModels.ShouldBe(1);
        body.RemixModels.ShouldBe(1);
        body.PendingReviewModels.ShouldBe(1);
        body.FlaggedModels.ShouldBe(0);
        body.TotalFiles.ShouldBe(4);
        body.TotalFileSizeBytes.ShouldBe(4196);
        body.TotalFileSizeFormatted.ShouldBe("4.10 KB");
        body.AverageFileSizeMB.ShouldBe(4196d / (1024d * 1024d) / 4d, 1e-9);
        body.AverageFilesPerModel.ShouldBe(4d / 23d, 1e-9);
        body.LastModelUploaded.ShouldBe(newestCreated);
        body.LastModelUpdated.ShouldBe(newestUpdated);

        body.TopUploaders.Length.ShouldBe(10);
        body.TopUploaders[0].UserId.ShouldBe(lead.Id);
        body.TopUploaders[0].ModelCount.ShouldBe(4);
        body.TopUploaders[0].TotalFileSizeBytes.ShouldBe(2148);
        body.TopUploaders[0].TotalFileSizeFormatted.ShouldBe("2.10 KB");
        body.TopUploaders.Any(uploader => uploader.UserId == low.Id).ShouldBeFalse();
        foreach (var uploader in body.TopUploaders)
        {
            if (uploader.UserId == lead.Id)
            {
                continue;
            }

            uploader.ModelCount.ShouldBe(2);
            uploader.TotalFileSizeBytes.ShouldBe(0);
            uploader.TotalFileSizeFormatted.ShouldBe("0 B");
        }

        body.FileTypeDistribution.Length.ShouldBe(3);
        body.FileTypeDistribution[0].FileExtension.ShouldBe(".stl");
        var stl = body.FileTypeDistribution.Single(item => item.FileExtension == ".stl");
        stl.Count.ShouldBe(2);
        stl.TotalSizeBytes.ShouldBe(2048);
        stl.TotalSizeFormatted.ShouldBe("2.00 KB");
        stl.Percentage.ShouldBe(50);
        var obj = body.FileTypeDistribution.Single(item => item.FileExtension == ".obj");
        obj.Count.ShouldBe(1);
        obj.TotalSizeBytes.ShouldBe(2048);
        obj.TotalSizeFormatted.ShouldBe("2.00 KB");
        obj.Percentage.ShouldBe(25);
        var noExtension = body.FileTypeDistribution.Single(item => item.FileExtension == "");
        noExtension.Count.ShouldBe(1);
        noExtension.TotalSizeBytes.ShouldBe(100);
        noExtension.TotalSizeFormatted.ShouldBe("100.00 B");
        noExtension.Percentage.ShouldBe(25);
    }

    private async Task<HttpClient> CreateAuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<GetAdminModelStatisticsResponse> ReadBody(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<GetAdminModelStatisticsResponse>(JsonOptions);
        body.ShouldNotBeNull();
        return body;
    }

    private Model AddModel(
        Guid authorId,
        string name,
        PrivacySettings privacy,
        DateTime createdAt,
        DateTime updatedAt,
        DateTime? deletedAt = null)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = name,
            License = LicenseTypes.MIT,
            Privacy = privacy,
            AuthorId = authorId,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            CreatedById = authorId,
            UpdatedById = authorId,
            DeletedAt = deletedAt,
            DeletedById = deletedAt.HasValue ? authorId : null
        };
        DbContext.Models.Add(model);
        return model;
    }

    private void AddFile(Model model, string name, long size, DateTime? deletedAt = null)
    {
        DbContext.ModelFiles.Add(new ModelFile
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Name = name,
            Path = name,
            Size = size,
            MimeType = "application/octet-stream",
            CreatedAt = DateTime.UtcNow,
            CreatedById = model.AuthorId,
            UpdatedAt = DateTime.UtcNow,
            UpdatedById = model.AuthorId,
            DeletedAt = deletedAt,
            DeletedById = deletedAt.HasValue ? model.AuthorId : null
        });
    }

    private void AddModeration(Model model, ModelModerationStatus status)
    {
        DbContext.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Status = status,
            SubmittedAt = DateTime.UtcNow
        });
    }
}
