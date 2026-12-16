using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Common.Plugins;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.ACL;
using PolyBucket.Database.Entities.SystemSettings;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins;

public abstract class PluginsIntegrationTest : BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";

    protected PluginsIntegrationTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected async Task<HttpClient> AdminClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "Admin");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> UserClient(string email)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, "User");
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<HttpClient> ClientWithPermission(string email, string permissionName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, ($"Plg{Guid.NewGuid():N}")[..12], 40);
        await AclIntegrationUsers.Grant(DbContext, role.Id, permissionName);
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

    protected async Task SetAllowPublicBrowsingAsync(bool allowed)
    {
        if (!await DbContext.SystemSetups.AnyAsync())
        {
            DbContext.SystemSetups.Add(new SystemSetup
            {
                Id = Guid.NewGuid(),
                AllowPublicBrowsing = allowed,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var setup = await DbContext.SystemSetups.FirstAsync();
            setup.AllowPublicBrowsing = allowed;
            setup.UpdatedAt = DateTime.UtcNow;
        }

        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISitePrivacyState>().Invalidate();
    }

    protected static void AssertPrivateSiteDenied(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    protected void AddLoadedPlugin(IPlugin plugin)
    {
        LoadedPlugins().Add(plugin);
    }

    protected void RemoveLoadedPlugin(string pluginId)
    {
        LoadedPlugins().RemoveAll(plugin => plugin.Id == pluginId);
    }

    protected static TestLoadedPlugin SamplePlugin() => new();

    protected static TestLoadedPlugin LockedPlugin() => new()
    {
        Id = "locked-plugin",
        Metadata = new PluginMetadata
        {
            Lifecycle = new PluginLifecycle { CanDisable = false }
        }
    };

    protected static StringContent Json(string json) =>
        new(json, System.Text.Encoding.UTF8, "application/json");

    private List<IPlugin> LoadedPlugins()
    {
        var manager = ServiceScope.ServiceProvider.GetRequiredService<PluginManager>();
        var field = typeof(PluginManager).GetField("_loadedPlugins", BindingFlags.NonPublic | BindingFlags.Instance);
        return (List<IPlugin>)field!.GetValue(manager)!;
    }
}

public sealed class TestLoadedPlugin : IPlugin
{
    public string Id { get; init; } = "sample-plugin";
    public string Name { get; init; } = "Sample";
    public string Version { get; init; } = "1.0.0";
    public string Author { get; init; } = "Test";
    public string Description { get; init; } = "Sample plugin";
    public IEnumerable<PluginComponent> FrontendComponents { get; init; } = Array.Empty<PluginComponent>();
    public PluginMetadata Metadata { get; init; } = new()
    {
        Lifecycle = new PluginLifecycle { CanDisable = true },
        Settings = new Dictionary<string, PluginSetting>
        {
            ["apiKey"] = new PluginSetting
            {
                Name = "apiKey",
                Required = true,
                Type = PluginSettingType.String,
                Description = "Key"
            }
        }
    };

    public Task InitializeAsync() => Task.CompletedTask;

    public Task UnloadAsync() => Task.CompletedTask;
}
