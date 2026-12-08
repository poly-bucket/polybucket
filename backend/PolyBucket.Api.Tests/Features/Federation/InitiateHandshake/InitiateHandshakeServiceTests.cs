using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Domain;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Http;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.InitiateHandshake;

public class InitiateHandshakeServiceTests
{
    [Fact(DisplayName = "Initiate returns 422 when invite code does not match.")]
    public async Task Initiate_WrongInviteCode_Returns422()
    {
        // Arrange
        var (service, _) = CreateService("expected-code", wellKnownValid: true);

        // Act
        var result = await service.InitiateHandshakeAsync(new InitiateHandshakeRequest
        {
            InitiatorUrl = "https://peer.example.com",
            InitiatorName = "Peer",
            InviteCode = "wrong-code"
        });

        // Assert
        result.Result.ShouldBeOfType<UnprocessableEntityObjectResult>();
    }

    [Fact(DisplayName = "Initiate returns 422 when well-known document is invalid.")]
    public async Task Initiate_InvalidWellKnown_Returns422()
    {
        // Arrange
        var (service, _) = CreateService("code-123", wellKnownValid: false);

        // Act
        var result = await service.InitiateHandshakeAsync(new InitiateHandshakeRequest
        {
            InitiatorUrl = "https://peer.example.com",
            InitiatorName = "Peer",
            InviteCode = "code-123"
        });

        // Assert
        result.Result.ShouldBeOfType<UnprocessableEntityObjectResult>();
    }

    [Fact(DisplayName = "Initiate returns 200 when invite code and well-known are valid.")]
    public async Task Initiate_Valid_ReturnsOk()
    {
        // Arrange
        var (service, context) = CreateService("code-123", wellKnownValid: true);

        // Act
        var result = await service.InitiateHandshakeAsync(new InitiateHandshakeRequest
        {
            InitiatorUrl = "https://peer.example.com",
            InitiatorName = "Peer",
            InviteCode = "code-123"
        });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        (await context.FederationHandshakes.CountAsync()).ShouldBe(1);
    }

    private static (InitiateHandshakeService Service, PolyBucketDbContext Context) CreateService(
        string inviteCode,
        bool wellKnownValid)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var repository = new InitiateHandshakeRepository(context);

        var policy = new Mock<ISiteFederationPolicy>();
        policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteFederationPolicySnapshot(
                Guid.NewGuid(),
                true,
                "Local",
                "",
                "",
                inviteCode));

        var identity = new Mock<IFederationInstanceIdentity>();
        identity.Setup(i => i.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederationInstanceIdentitySnapshot(
                Guid.NewGuid(),
                "Local",
                "",
                "",
                "https://local.example.com",
                true));

        var wellKnown = new Mock<IFederationWellKnownClient>();
        wellKnown.Setup(w => w.FetchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WellKnownFetchResult(wellKnownValid, wellKnownValid ? null : "invalid"));

        var service = new InitiateHandshakeService(
            repository,
            identity.Object,
            policy.Object,
            wellKnown.Object);

        return (service, context);
    }
}