using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Domain;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.RegenerateFederationInviteCode;

public class RegenerateFederationInviteCodeServiceTests
{
    [Fact(DisplayName = "Regenerate returns 400 when federation is disabled.")]
    public async Task Regenerate_Disabled_ReturnsBadRequest()
    {
        // Arrange
        using var context = Context();
        var policy = Policy(enabled: false);
        var service = new RegenerateFederationInviteCodeService(Repository(context), policy.Object);

        // Act
        var result = await service.RegenerateAsync();

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Federation must be enabled to regenerate the invite code.");
        policy.Verify(p => p.Invalidate(), Times.Never);
    }

    [Fact(DisplayName = "Regenerate returns 404 when site setup is missing.")]
    public async Task Regenerate_MissingSetup_ReturnsNotFound()
    {
        // Arrange
        using var context = Context();
        var service = new RegenerateFederationInviteCodeService(Repository(context), Policy(enabled: true).Object);

        // Act
        var result = await service.RegenerateAsync();

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "Regenerate replaces the invite code.")]
    public async Task Regenerate_Enabled_ReplacesInviteCode()
    {
        // Arrange
        using var context = Context();
        context.SystemSetups.Add(new SystemSetup
        {
            Id = Guid.NewGuid(),
            EnableFederation = true,
            InstanceName = "Node",
            FederationInviteCode = "old-code",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var policy = Policy(enabled: true);
        var service = new RegenerateFederationInviteCodeService(Repository(context), policy.Object);

        // Act
        var result = await service.RegenerateAsync();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<RegenerateFederationInviteCodeResponse>();
        body.FederationInviteCode.ShouldNotBe("old-code");
        body.FederationInviteCode.ShouldNotBeNullOrWhiteSpace();
        (await context.SystemSetups.SingleAsync()).FederationInviteCode.ShouldBe(body.FederationInviteCode);
        policy.Verify(p => p.Invalidate(), Times.Once);
    }

    private static PolyBucketDbContext Context()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static IRegenerateFederationInviteCodeRepository Repository(PolyBucketDbContext context)
    {
        var repository = new Mock<IRegenerateFederationInviteCodeRepository>();
        repository.Setup(r => r.Context).Returns(context);
        return repository.Object;
    }

    private static Mock<ISiteFederationPolicy> Policy(bool enabled)
    {
        var policy = new Mock<ISiteFederationPolicy>();
        policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteFederationPolicySnapshot(
                Guid.NewGuid(),
                enabled,
                "Node",
                "",
                "",
                "old-code"));
        return policy;
    }
}
