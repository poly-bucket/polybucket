using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Authentication.Impersonation;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Http;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.StartImpersonation.Http;

public class StartImpersonationControllerTests
{
    [Fact(DisplayName = "When the service succeeds, StartImpersonation returns Ok with the access token.")]
    public async Task StartImpersonation_Success_ReturnsOk()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var facade = new Mock<IStartImpersonationFacade>();
        facade.Setup(f => f.StartAsync(It.IsAny<StartImpersonationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StartImpersonationResult.Success(new StartImpersonationResponse
            {
                AccessToken = "token",
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(30),
                UserId = targetId,
                Email = "maker@example.com",
                Username = "maker",
                Roles = new List<string> { "User" },
                ImpersonatorUserId = actorId,
                ImpersonatorUsername = "root"
            }));
        var controller = CreateController(facade.Object, actorId);

        // Act
        var result = await controller.StartImpersonation(new StartImpersonationRequest { UserId = targetId }, CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<StartImpersonationResponseDto>(ok.Value);
        Assert.Equal("token", body.AccessToken);
        Assert.Equal("maker", body.User.Username);
        Assert.Equal(actorId, body.User.ImpersonatorUserId);
    }

    [Fact(DisplayName = "When impersonation is disabled, StartImpersonation returns NotFound.")]
    public async Task StartImpersonation_Disabled_ReturnsNotFound()
    {
        // Arrange
        var facade = new Mock<IStartImpersonationFacade>();
        facade.Setup(f => f.StartAsync(It.IsAny<StartImpersonationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StartImpersonationResult.Fail(StartImpersonationStatus.Disabled, "Impersonation is disabled."));
        var controller = CreateController(facade.Object, Guid.NewGuid());

        // Act
        var result = await controller.StartImpersonation(
            new StartImpersonationRequest { UserId = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact(DisplayName = "When the target is an administrator, StartImpersonation returns Forbidden.")]
    public async Task StartImpersonation_Forbidden_ReturnsForbidden()
    {
        // Arrange
        var facade = new Mock<IStartImpersonationFacade>();
        facade.Setup(f => f.StartAsync(It.IsAny<StartImpersonationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "You cannot view the site as an administrator."));
        var controller = CreateController(facade.Object, Guid.NewGuid());

        // Act
        var result = await controller.StartImpersonation(
            new StartImpersonationRequest { UserId = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
    }

    [Fact(DisplayName = "When the token has no user id, StartImpersonation returns Unauthorized.")]
    public async Task StartImpersonation_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var facade = new Mock<IStartImpersonationFacade>();
        var controller = CreateController(facade.Object, null);

        // Act
        var result = await controller.StartImpersonation(
            new StartImpersonationRequest { UserId = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
        facade.Verify(f => f.StartAsync(It.IsAny<StartImpersonationCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static StartImpersonationController CreateController(IStartImpersonationFacade facade, Guid? actorId, bool impersonating = false)
    {
        var claims = new List<Claim>();
        if (actorId.HasValue)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, actorId.Value.ToString()));
        }

        if (impersonating)
        {
            claims.Add(new Claim(ImpersonationClaims.ImpersonatorSubject, Guid.NewGuid().ToString()));
        }

        var controller = new StartImpersonationController(facade);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, actorId.HasValue ? "test" : null))
            }
        };
        return controller;
    }
}
