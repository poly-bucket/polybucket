using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Domain;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederationIdentity;

public class GetFederationIdentityServiceTests
{
    [Fact(DisplayName = "Identity reports federation disabled when the instance is not ready to peer.")]
    public async Task GetIdentity_NotReady_ReportsDisabled()
    {
        // Arrange
        var service = Service(enabled: true, ready: false, name: "Node");

        // Act
        var result = await service.GetIdentityAsync();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<FederationIdentityResponse>();
        body.FederationEnabled.ShouldBeFalse();
        body.InstanceName.ShouldBe("Node");
    }

    [Fact(DisplayName = "Identity reports federation enabled when policy and peering identity are ready.")]
    public async Task GetIdentity_Ready_ReportsEnabled()
    {
        // Arrange
        var service = Service(enabled: true, ready: true, name: "Node");

        // Act
        var result = await service.GetIdentityAsync();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<FederationIdentityResponse>();
        body.FederationEnabled.ShouldBeTrue();
        body.Software.ShouldBe("PolyBucket");
    }

    private static GetFederationIdentityService Service(bool enabled, bool ready, string name)
    {
        var setupId = Guid.NewGuid();
        var policy = new Mock<ISiteFederationPolicy>();
        policy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteFederationPolicySnapshot(setupId, enabled, name, "", "", "code"));
        var identity = new Mock<IFederationInstanceIdentity>();
        identity.Setup(i => i.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederationInstanceIdentitySnapshot(setupId, name, "", "", "https://models.example.com", ready));
        return new GetFederationIdentityService(policy.Object, identity.Object);
    }
}
