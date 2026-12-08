using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationPeerTokenValidatorTests
{
    private const string LocalSecret = "validator-local-secret-key-at-least-32-chars-0001";
    private const string OtherSecret = "validator-other-secret-key-at-least-32-chars-0002";

    [Fact(DisplayName = "Validator accepts a locally signed JWT matching an active enabled peer.")]
    public async Task Validate_ValidActivePeerToken_ReturnsInstance()
    {
        // Arrange
        var (validator, context, tokenService) = CreateValidator(LocalSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer A",
            BaseUrl = "https://peer-a.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true
        };
        context.FederatedInstances.Add(instance);
        await context.SaveChangesAsync();

        var jwt = await tokenService.GenerateTokenAsync(instance.Id, instance.Id, "https://local.example.com", 90);

        // Act
        var result = await validator.ValidateAuthorizationHeaderAsync($"Bearer {jwt}");

        // Assert
        result.ShouldNotBeNull();
        result!.Id.ShouldBe(instance.Id);
    }

    [Fact(DisplayName = "Validator rejects a JWT signed with a different secret.")]
    public async Task Validate_WrongSecret_ReturnsNull()
    {
        // Arrange
        var (validator, context, _) = CreateValidator(LocalSecret);
        var otherTokenService = CreateTokenService(OtherSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer A",
            BaseUrl = "https://peer-a.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true
        };
        context.FederatedInstances.Add(instance);
        await context.SaveChangesAsync();

        var jwt = await otherTokenService.GenerateTokenAsync(instance.Id, instance.Id, "https://local.example.com", 90);

        // Act
        var result = await validator.ValidateAuthorizationHeaderAsync($"Bearer {jwt}");

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "Validator rejects a token whose peer is disabled or not Active.")]
    public async Task Validate_DisabledOrPendingPeer_ReturnsNull()
    {
        // Arrange
        var (validator, context, tokenService) = CreateValidator(LocalSecret);
        var pendingPeer = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Pending Peer",
            BaseUrl = "https://pending.example.com",
            Status = FederationStatus.Pending,
            IsEnabled = true
        };
        var disabledPeer = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Disabled Peer",
            BaseUrl = "https://disabled.example.com",
            Status = FederationStatus.Active,
            IsEnabled = false
        };
        context.FederatedInstances.AddRange(pendingPeer, disabledPeer);
        await context.SaveChangesAsync();

        var pendingJwt = await tokenService.GenerateTokenAsync(pendingPeer.Id, pendingPeer.Id, "https://local.example.com", 90);
        var disabledJwt = await tokenService.GenerateTokenAsync(disabledPeer.Id, disabledPeer.Id, "https://local.example.com", 90);

        // Act
        var pendingResult = await validator.ValidateAuthorizationHeaderAsync($"Bearer {pendingJwt}");
        var disabledResult = await validator.ValidateAuthorizationHeaderAsync($"Bearer {disabledJwt}");

        // Assert
        pendingResult.ShouldBeNull();
        disabledResult.ShouldBeNull();
    }

    [Fact(DisplayName = "Validator rejects missing or non-Bearer authorization headers.")]
    public async Task Validate_MissingHeader_ReturnsNull()
    {
        // Arrange
        var (validator, _, _) = CreateValidator(LocalSecret);

        // Act
        var missingResult = await validator.ValidateAuthorizationHeaderAsync(null);
        var wrongSchemeResult = await validator.ValidateAuthorizationHeaderAsync("Basic abc123");

        // Assert
        missingResult.ShouldBeNull();
        wrongSchemeResult.ShouldBeNull();
    }

    private static (FederationPeerTokenValidator Validator, PolyBucketDbContext Context, FederationTokenService TokenService) CreateValidator(string secret)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var tokenService = CreateTokenService(secret);
        return (new FederationPeerTokenValidator(context, tokenService), context, tokenService);
    }

    private static FederationTokenService CreateTokenService(string secret)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = secret
            })
            .Build();
        return new FederationTokenService(config);
    }
}
