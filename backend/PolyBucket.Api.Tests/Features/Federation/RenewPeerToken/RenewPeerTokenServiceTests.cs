using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Domain;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.RenewPeerToken;

public class RenewPeerTokenServiceTests
{
    private const string LocalSecret = "renew-peer-token-local-secret-at-least-32-chars-001";
    private const string RemoteSecret = "renew-peer-token-remote-secret-at-least-32-chars-002";

    [Fact(DisplayName = "Renew returns 400 when the token is blank.")]
    public async Task Renew_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        var harness = CreateHarness();

        // Act
        var result = await harness.Service.RenewAsync(new RenewPeerTokenRequest { Token = " " }, "Bearer peer-jwt");

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Token is required");
        harness.Validator.Verify(
            v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "Renew returns 401 when the caller is not a valid peer.")]
    public async Task Renew_InvalidPeer_ReturnsUnauthorized()
    {
        // Arrange
        var harness = CreateHarness();
        harness.Validator
            .Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FederatedInstance?)null);
        var newToken = await CreateRemoteTokenAsync(Guid.NewGuid());

        // Act
        var result = await harness.Service.RenewAsync(new RenewPeerTokenRequest { Token = newToken }, "Bearer bad");

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "Renew returns 400 when the new token cannot be read and no expiry is supplied.")]
    public async Task Renew_UnreadableToken_ReturnsBadRequest()
    {
        // Arrange
        var harness = CreateHarness();
        var instance = await harness.SeedInstanceAsync();

        // Act
        var result = await harness.Service.RenewAsync(new RenewPeerTokenRequest { Token = "not-a-jwt" }, "Bearer peer-jwt");

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Provided token is invalid");
        var saved = await harness.Context.FederatedInstances.SingleAsync(i => i.Id == instance.Id);
        saved.TheirToken.ShouldBe(instance.TheirToken);
    }

    [Fact(DisplayName = "Renew returns 404 when the validated peer row no longer exists.")]
    public async Task Renew_MissingInstance_ReturnsNotFound()
    {
        // Arrange
        var harness = CreateHarness();
        var missingPeer = new FederatedInstance { Id = Guid.NewGuid(), Name = "Gone", BaseUrl = "https://gone.example.com" };
        harness.Validator
            .Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(missingPeer);
        var newToken = await CreateRemoteTokenAsync(missingPeer.Id);

        // Act
        var result = await harness.Service.RenewAsync(new RenewPeerTokenRequest { Token = newToken }, "Bearer peer-jwt");

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "Renew encrypts and stores the new token and reads the expiry from the token.")]
    public async Task Renew_ValidToken_StoresEncryptedTokenAndExpiry()
    {
        // Arrange
        var harness = CreateHarness();
        var instance = await harness.SeedInstanceAsync();
        var newToken = await CreateRemoteTokenAsync(instance.Id, 30);
        var expectedExpiry = await harness.TokenService.GetTokenExpirationAsync(newToken);

        // Act
        var result = await harness.Service.RenewAsync(new RenewPeerTokenRequest { Token = newToken }, "Bearer peer-jwt");

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<RenewPeerTokenResponse>().Status.ShouldBe("accepted");
        var saved = await harness.Context.FederatedInstances.SingleAsync(i => i.Id == instance.Id);
        saved.TheirToken.ShouldNotBe(newToken);
        (await harness.TokenService.DecryptTokenAsync(saved.TheirToken!)).ShouldBe(newToken);
        saved.TheirTokenExpiry.ShouldBe(expectedExpiry);
        saved.UpdatedAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "Renew prefers the expiry in the request over the expiry in the token.")]
    public async Task Renew_RequestExpiry_OverridesTokenExpiry()
    {
        // Arrange
        var harness = CreateHarness();
        var instance = await harness.SeedInstanceAsync();
        var newToken = await CreateRemoteTokenAsync(instance.Id, 30);
        var requestedExpiry = DateTime.UtcNow.AddDays(10);

        // Act
        await harness.Service.RenewAsync(
            new RenewPeerTokenRequest { Token = newToken, TokenExpiry = requestedExpiry },
            "Bearer peer-jwt");

        // Assert
        var saved = await harness.Context.FederatedInstances.SingleAsync(i => i.Id == instance.Id);
        saved.TheirTokenExpiry.ShouldBe(requestedExpiry);
    }

    private static Task<string> CreateRemoteTokenAsync(Guid audienceId, int expirationDays = 90) =>
        CreateTokenService(RemoteSecret).GenerateTokenAsync(
            Guid.NewGuid(),
            audienceId,
            "https://peer.example.com",
            expirationDays);

    private static Harness CreateHarness()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var tokenService = CreateTokenService(LocalSecret);
        var validator = new Mock<IFederationPeerTokenValidator>();
        var service = new RenewPeerTokenService(context, validator.Object, tokenService);
        return new Harness(service, context, validator, tokenService);
    }

    private static FederationTokenService CreateTokenService(string secret)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = secret
            })
            .Build();
        return new FederationTokenService(configuration);
    }

    private sealed class Harness(
        RenewPeerTokenService service,
        PolyBucketDbContext context,
        Mock<IFederationPeerTokenValidator> validator,
        FederationTokenService tokenService)
    {
        public RenewPeerTokenService Service { get; } = service;
        public PolyBucketDbContext Context { get; } = context;
        public Mock<IFederationPeerTokenValidator> Validator { get; } = validator;
        public FederationTokenService TokenService { get; } = tokenService;

        public async Task<FederatedInstance> SeedInstanceAsync()
        {
            var instance = new FederatedInstance
            {
                Id = Guid.NewGuid(),
                Name = "Peer",
                BaseUrl = "https://peer.example.com",
                Status = FederationStatus.Active,
                IsEnabled = true,
                TheirToken = await TokenService.EncryptTokenAsync("old-token"),
                TheirTokenExpiry = DateTime.UtcNow.AddDays(1),
                CreatedAt = DateTime.UtcNow
            };
            Context.FederatedInstances.Add(instance);
            await Context.SaveChangesAsync();
            Validator
                .Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(instance);
            return instance;
        }
    }
}
