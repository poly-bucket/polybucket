using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Tests.Features.Notifications;

public abstract class NotificationHostTest : BaseIntegrationTest
{
    protected const string Password = "Password123!";

    protected NotificationHostTest(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected async Task<User> CreateVerifiedUserAsync(string email)
    {
        var user = await CreateTestUser(email, Password);
        user.EmailVerifiedAt = user.CreatedAt;
        await DbContext.SaveChangesAsync();
        return user;
    }

    protected async Task<HttpClient> ClientForAsync(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected HttpClient InvalidBearerClient()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");
        return client;
    }

    protected async Task SetPrivateSiteAsync()
    {
        if (!await DbContext.SystemSetups.AnyAsync())
        {
            DbContext.SystemSetups.Add(new SystemSetup
            {
                Id = Guid.NewGuid(),
                AllowPublicBrowsing = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var setup = await DbContext.SystemSetups.FirstAsync();
            setup.AllowPublicBrowsing = false;
        }

        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISitePrivacyState>().Invalidate();
    }

    protected async Task SaveNotificationsAsync()
    {
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
    }

    protected async Task<Notification> ReloadAsync(Guid id)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Notifications.AsNoTracking().SingleAsync(n => n.Id == id);
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }
}
