using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Authentication.Impersonation;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Http;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.StopImpersonation.Http;

public class StopImpersonationControllerTests
{
    [Fact(DisplayName = "When the service restores the administrator, StopImpersonation returns Ok.")]
    public async Task StopImpersonation_Success_ReturnsOk()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var facade = new Mock<IStopImpersonationFacade>();
        facade.Setup(f => f.StopAsync(It.IsAny<StopImpersonationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StopImpersonationResult.Success(new StopImpersonationResponse
            {
                AccessToken = "admin-token",
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(60),
                UserId = adminId,
                Email = "root@example.com",
                Username = "root",
                Roles = new List<string> { "Admin" }
            }));
        var controller = CreateController(facade.Object, targetId, adminId);

        // Act
        var result = await controller.StopImpersonation(CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<StopImpersonationResponseDto>(ok.Value);
        Assert.Equal("admin-token", body.AccessToken);
        Assert.Equal("root", body.User.Username);
    }

    [Fact(DisplayName = "When the token has no impersonator claim, StopImpersonation returns Forbidden.")]
    public async Task StopImpersonation_NotImpersonating_ReturnsForbidden()
    {
        // Arrange
        var facade = new Mock<IStopImpersonationFacade>();
        var controller = CreateController(facade.Object, Guid.NewGuid(), null);

        // Act
        var result = await controller.StopImpersonation(CancellationToken.None);

        // Assert
        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
        facade.Verify(f => f.StopAsync(It.IsAny<StopImpersonationCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static StopImpersonationController CreateController(
        IStopImpersonationFacade facade,
        Guid userId,
        Guid? impersonatorId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };
        if (impersonatorId.HasValue)
        {
            claims.Add(new Claim(ImpersonationClaims.ImpersonatorSubject, impersonatorId.Value.ToString()));
        }

        var controller = new StopImpersonationController(facade);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
            }
        };
        return controller;
    }
}
