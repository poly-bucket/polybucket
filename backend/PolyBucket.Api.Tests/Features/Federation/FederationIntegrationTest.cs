using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Email;

namespace PolyBucket.Api.Tests.Features.Federation;

public abstract class FederationIntegrationTest : BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";
    protected const string PublicBaseUrl = "https://models.polybucket.test";
    protected const string InviteCode = "invite-code-1";

    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected FederationIntegrationTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected FederationOutboundStub Outbound => Factory.FederationOutbound;

    protected override async Task ResetStateAsync()
    {
        Outbound.Clear();
        await base.ResetStateAsync();
        InvalidateCaches();
    }

    protected async Task EnableFederationAsync(
        bool enabled = true,
        string instanceName = "PolyBucket Test",
        string inviteCode = InviteCode,
        bool publicBaseUrl = true,
        bool allowPublicBrowsing = true)
    {
        var setup = await DbContext.SystemSetups.FirstOrDefaultAsync();
        if (setup == null)
        {
            setup = new SystemSetup
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            };
            DbContext.SystemSetups.Add(setup);
        }

        setup.EnableFederation = enabled;
        setup.InstanceName = instanceName;
        setup.FederationInviteCode = inviteCode;
        setup.AllowPublicBrowsing = allowPublicBrowsing;
        setup.UpdatedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();

        var existing = await DbContext.SystemSettings
            .FirstOrDefaultAsync(setting => setting.Key == EmailSystemSettingKeys.EmailPublicBaseUrl);
        if (publicBaseUrl)
        {
            if (existing == null)
            {
                DbContext.SystemSettings.Add(new SystemSetting
                {
                    Key = EmailSystemSettingKeys.EmailPublicBaseUrl,
                    Value = PublicBaseUrl
                });
            }
            else
            {
                existing.Value = PublicBaseUrl;
            }
        }
        else if (existing != null)
        {
            DbContext.SystemSettings.Remove(existing);
        }

        await DbContext.SaveChangesAsync();
        InvalidateCaches();
    }

    protected async Task SetModelImportEnabledAsync(bool enabled)
    {
        var settings = await DbContext.ModelSettings.FirstAsync();
        settings.EnableModelImport = enabled;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
    }

    protected void InvalidateCaches()
    {
        var services = ServiceScope.ServiceProvider;
        services.GetService<ISiteFederationPolicy>()?.Invalidate();
        services.GetService<IEmailSettingsResolver>()?.Invalidate();
        services.GetService<ISitePrivacyState>()?.Invalidate();
        services.GetService<ISiteModelAdvancedPolicy>()?.Invalidate();
    }

    protected async Task<HttpClient> AdminClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<(HttpClient Client, User User)> AdminClientWithUser(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return (await AuthorizedClient(email), user);
    }

    protected async Task<HttpClient> UserClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> ClientWithSystemSettingsPermission(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Fed{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, "admin.system.settings");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected async Task<FederatedInstance> SeedInstanceAsync(
        string name = "Peer",
        string baseUrl = "https://peer.example.com",
        FederationStatus status = FederationStatus.Active,
        bool isEnabled = true,
        string? theirToken = null,
        string? description = "Peer description",
        SyncMode syncMode = SyncMode.Manual,
        SyncInterval? syncInterval = null)
    {
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = name,
            BaseUrl = baseUrl,
            Status = status,
            IsEnabled = isEnabled,
            TheirToken = theirToken,
            Description = description,
            SyncMode = syncMode,
            SyncInterval = syncInterval,
            CreatedById = Guid.Empty,
            CreatedAt = DateTime.UtcNow
        };
        DbContext.FederatedInstances.Add(instance);
        await DbContext.SaveChangesAsync();
        return instance;
    }

    protected async Task<string> CreatePeerTokenAsync(Guid audienceId)
    {
        var tokens = ServiceScope.ServiceProvider.GetRequiredService<IFederationTokenService>();
        return await tokens.GenerateTokenAsync(Guid.NewGuid(), audienceId, PublicBaseUrl);
    }

    protected async Task<string> EncryptTokenAsync(string plain)
    {
        var tokens = ServiceScope.ServiceProvider.GetRequiredService<IFederationTokenService>();
        return await tokens.EncryptTokenAsync(plain);
    }

    protected static HttpClient WithBearer(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected static HttpClient WithRawAuthorization(HttpClient client, string value)
    {
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", value);
        return client;
    }

    protected async Task<Model> SeedCatalogModelAsync(
        User author,
        string name,
        bool isPublic,
        bool isFederated,
        DateTime createdAt,
        DateTime? updatedAt = null,
        string? remoteInstanceId = null)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = name,
            AuthorId = author.Id,
            IsPublic = isPublic,
            IsFederated = isFederated,
            RemoteInstanceId = remoteInstanceId,
            License = LicenseTypes.MIT,
            Privacy = isPublic ? PrivacySettings.Public : PrivacySettings.Private,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            CreatedById = author.Id
        };
        DbContext.Models.Add(model);
        await DbContext.SaveChangesAsync();
        return model;
    }

    protected FederationOutboundScope UseOutbound(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) =>
        new(Outbound, responder);

    protected static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    protected static HttpResponseMessage Bytes(byte[] body, string mediaType = "model/stl") =>
        new(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(body)
            {
                Headers = { ContentType = new MediaTypeHeaderValue(mediaType) }
            }
        };

    protected static string WellKnownJson(bool enabled = true) =>
        $"{{\"software\":\"PolyBucket\",\"federationEnabled\":{(enabled ? "true" : "false")}}}";

    protected static string CatalogJson(Guid modelId, string name, string? fileId = null, string? fileName = null)
    {
        var files = fileId == null
            ? "[]"
            : $"[{{\"id\":\"{fileId}\",\"name\":\"{fileName}\",\"size\":4,\"mimeType\":\"model/stl\",\"isThumbnail\":false}}]";
        var fileCount = fileId == null ? 0 : 1;
        return "{" +
               "\"totalModels\":1,\"page\":1,\"pageSize\":50," +
               "\"models\":[{" +
               $"\"id\":\"{modelId}\",\"name\":\"{name}\",\"description\":\"Remote\"," +
               "\"author\":{\"id\":\"author-1\",\"username\":\"maker\"}," +
               "\"license\":\"MIT\",\"categories\":[],\"tags\":[]," +
               $"\"filesSize\":4,\"fileCount\":{fileCount},\"files\":{files}," +
               "\"createdAt\":\"2026-01-01T00:00:00Z\",\"updatedAt\":\"2026-01-02T00:00:00Z\"" +
               "}]}";
    }

    protected static string CatalogModelJson(Guid modelId, string name, string? fileId = null, string? fileName = null)
    {
        var files = fileId == null
            ? "[]"
            : $"[{{\"id\":\"{fileId}\",\"name\":\"{fileName}\",\"size\":4,\"mimeType\":\"model/stl\",\"isThumbnail\":false}}]";
        var fileCount = fileId == null ? 0 : 1;
        return "{" +
               $"\"id\":\"{modelId}\",\"name\":\"{name}\",\"description\":\"Remote\"," +
               "\"author\":{\"id\":\"author-1\",\"username\":\"maker\"}," +
               "\"license\":\"MIT\",\"categories\":[],\"tags\":[]," +
               $"\"filesSize\":4,\"fileCount\":{fileCount},\"files\":{files}," +
               "\"createdAt\":\"2026-01-01T00:00:00Z\",\"updatedAt\":\"2026-01-02T00:00:00Z\"" +
               "}";
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(json, JsonOptions)!;
    }
}
