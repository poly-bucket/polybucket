using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationTokenRenewalServiceTests
{
    private const string LocalSecret = "renewal-service-local-secret-at-least-32-chars-1";

    [Fact(DisplayName = "RenewDueTokens renews an automatic peer inside the margin and stores the new OurToken.")]
    public async Task RenewDueTokens_InsideMargin_UpdatesOurToken()
    {
        // Arrange
        var tokenService = CreateTokenService();
        var plainPeerToken = await tokenService.GenerateTokenAsync(Guid.NewGuid(), Guid.NewGuid(), "https://peer.example.com", 90);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync(plainPeerToken);

        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new PolyBucketDbContext(options);

        var peer = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://remote.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TokenRenewalMode = TokenRenewalMode.Automatic,
            TheirToken = encryptedPeerToken,
            OurToken = "old",
            OurTokenExpiry = DateTime.UtcNow.AddHours(12)
        };
        context.FederatedInstances.Add(peer);
        await context.SaveChangesAsync();

        var handler = new AcceptRenewHandler();
        var identity = new MockFederationInstanceIdentity("https://local.example.com", "Local");
        var service = new FederationTokenRenewalService(
            context,
            tokenService,
            identity,
            new SingleRenewalClientFactory(new HttpClient(handler)),
            NullLogger<FederationTokenRenewalService>.Instance);

        // Act
        var renewed = await service.RenewDueTokensAsync();

        // Assert
        renewed.ShouldBe(1);
        handler.RenewCalls.ShouldBe(1);
        var reloaded = await context.FederatedInstances.SingleAsync(i => i.Id == peer.Id);
        reloaded.OurToken.ShouldNotBe("old");
        reloaded.OurTokenExpiry.ShouldNotBeNull();
        reloaded.OurTokenExpiry!.Value.ShouldBeGreaterThan(DateTime.UtcNow.AddDays(80));
    }

    [Fact(DisplayName = "RenewDueTokens skips manual renewal mode.")]
    public async Task RenewDueTokens_ManualMode_Skips()
    {
        // Arrange
        var tokenService = CreateTokenService();
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new PolyBucketDbContext(options);
        context.FederatedInstances.Add(new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://remote.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TokenRenewalMode = TokenRenewalMode.Manual,
            TheirToken = await tokenService.EncryptTokenAsync("token"),
            OurTokenExpiry = DateTime.UtcNow.AddHours(1)
        });
        await context.SaveChangesAsync();

        var service = new FederationTokenRenewalService(
            context,
            tokenService,
            new MockFederationInstanceIdentity("https://local.example.com", "Local"),
            new SingleRenewalClientFactory(new HttpClient(new AcceptRenewHandler())),
            NullLogger<FederationTokenRenewalService>.Instance);

        // Act
        var renewed = await service.RenewDueTokensAsync();

        // Assert
        renewed.ShouldBe(0);
    }

    [Fact(DisplayName = "RenewDueTokens skips peers that are not Active.")]
    public async Task RenewDueTokens_InactivePeer_Skips()
    {
        // Arrange
        var tokenService = CreateTokenService();
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new PolyBucketDbContext(options);
        context.FederatedInstances.Add(new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://remote.example.com",
            Status = FederationStatus.Pending,
            IsEnabled = true,
            TokenRenewalMode = TokenRenewalMode.Automatic,
            TheirToken = await tokenService.EncryptTokenAsync("token"),
            OurTokenExpiry = DateTime.UtcNow.AddHours(1)
        });
        await context.SaveChangesAsync();

        var service = new FederationTokenRenewalService(
            context,
            tokenService,
            new MockFederationInstanceIdentity("https://local.example.com", "Local"),
            new SingleRenewalClientFactory(new HttpClient(new AcceptRenewHandler())),
            NullLogger<FederationTokenRenewalService>.Instance);

        // Act
        var renewed = await service.RenewDueTokensAsync();

        // Assert
        renewed.ShouldBe(0);
    }

    private static FederationTokenService CreateTokenService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = LocalSecret
            })
            .Build();
        return new FederationTokenService(config);
    }

    private sealed class AcceptRenewHandler : HttpMessageHandler
    {
        public int RenewCalls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath.Contains("/federation/token/renew", StringComparison.Ordinal))
            {
                RenewCalls++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private sealed class SingleRenewalClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class MockFederationInstanceIdentity(string baseUrl, string name) : IFederationInstanceIdentity
    {
        public Task<FederationInstanceIdentitySnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new FederationInstanceIdentitySnapshot(
                Guid.NewGuid(),
                name,
                string.Empty,
                string.Empty,
                baseUrl,
                true));
    }
}