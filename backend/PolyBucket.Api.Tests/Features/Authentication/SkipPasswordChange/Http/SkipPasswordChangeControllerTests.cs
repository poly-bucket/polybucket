using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Authentication.SkipPasswordChange.Domain;
using PolyBucket.Api.Features.Authentication.SkipPasswordChange.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.SkipPasswordChange.Http;

public class SkipPasswordChangeControllerTests
{
    private readonly Mock<ISkipPasswordChangeService> _service = new();

    [Fact(DisplayName = "When skip password change succeeds, the controller returns Ok.")]
    public async Task Skip_Success_ReturnsOk()
    {
        // Arrange
        _service.Setup(item => item.SkipPasswordChangeAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SkipPasswordChangeResponse { Success = true, Message = "Password change skipped successfully" });
        var controller = new SkipPasswordChangeController(_service.Object).WithUser(Guid.NewGuid(), "Admin");

        // Act
        var result = await controller.SkipPasswordChange(CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<SkipPasswordChangeResponse>().Success.ShouldBeTrue();
    }

    [Fact(DisplayName = "When skip password change fails, the controller returns BadRequest.")]
    public async Task Skip_Failure_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(item => item.SkipPasswordChangeAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SkipPasswordChangeResponse { Success = false, Message = "User not authenticated" });
        var controller = new SkipPasswordChangeController(_service.Object).WithUser(null);

        // Act
        var result = await controller.SkipPasswordChange(CancellationToken.None);

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBeOfType<SkipPasswordChangeResponse>().Message.ShouldBe("User not authenticated");
    }
}
