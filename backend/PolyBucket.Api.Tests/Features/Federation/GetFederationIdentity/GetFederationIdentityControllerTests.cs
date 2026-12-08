using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Domain;
using PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederationIdentity;

public class GetFederationIdentityControllerTests
{
    private readonly Mock<IGetFederationIdentityService> _service = new();

    [Fact(DisplayName = "Get identity returns OK payload from service.")]
    public async Task GetIdentity_ReturnsOk()
    {
        // Arrange
        var expected = new FederationIdentityResponse
        {
            Software = "PolyBucket",
            InstanceId = System.Guid.NewGuid(),
            InstanceName = "Node",
            FederationEnabled = true
        };
        _service.Setup(s => s.GetIdentityAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(expected));
        var controller = new GetFederationIdentityController(_service.Object);

        // Act
        var result = await controller.GetIdentity();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(expected);
    }
}