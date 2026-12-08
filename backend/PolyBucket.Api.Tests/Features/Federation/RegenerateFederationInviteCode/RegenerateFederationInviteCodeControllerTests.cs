using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Domain;
using PolyBucket.Api.Features.Federation.RegenerateFederationInviteCode.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.RegenerateFederationInviteCode;

public class RegenerateFederationInviteCodeControllerTests
{
    private readonly Mock<IRegenerateFederationInviteCodeService> _service = new();

    [Fact(DisplayName = "Regenerate returns OK for admin callers.")]
    public async Task Regenerate_Admin_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.RegenerateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(new RegenerateFederationInviteCodeResponse
            {
                FederationInviteCode = "new-code"
            }));
        var controller = new RegenerateFederationInviteCodeController(_service.Object)
            .WithUser(System.Guid.NewGuid(), "Admin");

        // Act
        var result = await controller.Regenerate();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "Regenerate returns Forbid for non-admin callers.")]
    public async Task Regenerate_NonAdmin_ReturnsForbid()
    {
        // Arrange
        var controller = new RegenerateFederationInviteCodeController(_service.Object)
            .WithUser(System.Guid.NewGuid(), "User");

        // Act
        var result = await controller.Regenerate();

        // Assert
        result.Result.ShouldBeOfType<ForbidResult>();
    }
}