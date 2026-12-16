using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;

namespace PolyBucket.Api.Tests.Features.Files;

internal static class FilesIntegrationSupport
{
    public static async Task SetDownloadPolicyAsync(
        PolyBucketDbContext db,
        IServiceProvider services,
        bool allowAnonDownloads,
        bool enableDownloads)
    {
        var modelSettings = await db.ModelSettings.FirstOrDefaultAsync();
        if (modelSettings == null)
        {
            modelSettings = new ModelSettings
            {
                Id = Guid.NewGuid(),
                AllowAnonDownloads = allowAnonDownloads,
                EnableModelDownloads = enableDownloads,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.ModelSettings.Add(modelSettings);
        }
        else
        {
            modelSettings.AllowAnonDownloads = allowAnonDownloads;
            modelSettings.EnableModelDownloads = enableDownloads;
            modelSettings.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        services.GetRequiredService<ISiteModelDownloadPolicy>().Invalidate();
    }

    public static async Task SetSiteUploadLimitsAsync(PolyBucketDbContext db, long maxFileSizeBytes, int maxFilesPerUpload)
    {
        await AuthHostSupport.EnsureSystemSetupAsync(db);
        var setup = await db.SystemSetups.FirstAsync();
        setup.MaxFileSizeBytes = maxFileSizeBytes;
        setup.MaxFilesPerUpload = maxFilesPerUpload;
        setup.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public static async Task<FileTypeSettings> AddFileTypeAsync(
        PolyBucketDbContext db,
        string extension,
        string category,
        int priority,
        bool enabled)
    {
        var actorId = await db.Users.Select(user => user.Id).FirstAsync();
        var now = DateTime.UtcNow;
        var row = new FileTypeSettings
        {
            Id = Guid.NewGuid(),
            FileExtension = extension,
            Enabled = enabled,
            MaxFileSizeBytes = 1024,
            DisplayName = extension,
            Description = extension,
            MimeType = "application/octet-stream",
            Category = category,
            Priority = priority,
            CreatedAt = now,
            CreatedById = actorId,
            UpdatedAt = now,
            UpdatedById = actorId
        };
        db.FileTypeSettings.Add(row);
        await db.SaveChangesAsync();
        return row;
    }

    public static async Task<string> UploadAsync(IStorageService storage, byte[] bytes)
    {
        var key = $"tests/{Guid.NewGuid():N}.bin";
        await using var stream = new MemoryStream(bytes);
        await storage.UploadAsync(key, stream, "application/octet-stream");
        return key;
    }

    public static async Task<ModelFile> AddModelFileAsync(PolyBucketDbContext db, Model model, string name, string path)
    {
        var now = DateTime.UtcNow;
        var file = new ModelFile
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Name = name,
            Path = path,
            Size = 4,
            MimeType = "application/octet-stream",
            CreatedAt = now,
            CreatedById = model.AuthorId,
            UpdatedAt = now,
            UpdatedById = model.AuthorId
        };
        db.ModelFiles.Add(file);
        await db.SaveChangesAsync();
        return file;
    }

    public static async Task RestoreModelDownloadPermissionAsync(PolyBucketDbContext db)
    {
        var role = await AclIntegrationUsers.RequireRole(db, "User");
        await AclIntegrationUsers.Grant(db, role.Id, PermissionConstants.MODEL_DOWNLOAD);
    }

    public static void SetBearer(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public static string Header(HttpResponseMessage response, string name)
    {
        if (response.Headers.TryGetValues(name, out var values))
        {
            return values.Single();
        }

        if (response.Content.Headers.TryGetValues(name, out var contentValues))
        {
            return contentValues.Single();
        }

        return string.Empty;
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
