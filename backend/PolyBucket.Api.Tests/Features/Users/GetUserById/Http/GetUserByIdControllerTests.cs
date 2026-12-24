using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Users.GetUserById.Domain;
using PolyBucket.Api.Features.Users.GetUserById.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserById.Http;

public class GetUserByIdControllerTests
{
    private readonly Mock<IGetUserByIdService> _service = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<ILogger<GetUserByIdController>> _logger = new();

    [Fact(DisplayName = "When the user exists, get user by id returns Ok.")]
    public async Task GetUserById_Found_ReturnsOk()
    {
        // Arrange
        var callerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var user = new GetUserByIdResult { Username = "alice", Email = "alice@example.com" };
        _permissions.Setup(p => p.HasPermissionAsync(callerId, PermissionConstants.ADMIN_VIEW_USER_DETAILS)).ReturnsAsync(false);
        _service.Setup(s => s.GetUserByIdAsync(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var controller = new GetUserByIdController(_service.Object, _permissions.Object, _logger.Object).WithUser(callerId);

        // Act
        var result = await controller.GetUserById(targetId, CancellationToken.None);

        // Assert
        result.Value.ShouldBe(user);
        _service.Verify(s => s.GetUserByIdAsync(
            It.Is<GetUserByIdQuery>(q =>
                q.Id == targetId
                && q.RequestingUserId == callerId
                && q.CanViewUserDetails == false),
            It.IsAny<CancellationToken>()));
    }

    [Fact(DisplayName = "When the caller has admin view user details, the query sets CanViewUserDetails.")]
    public async Task GetUserById_AdminView_PassesPermissionFlag()
    {
        // Arrange
        var callerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(callerId, PermissionConstants.ADMIN_VIEW_USER_DETAILS)).ReturnsAsync(true);
        _service.Setup(s => s.GetUserByIdAsync(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetUserByIdResult { Username = "bob" });
        var controller = new GetUserByIdController(_service.Object, _permissions.Object, _logger.Object).WithUser(callerId);

        // Act
        await controller.GetUserById(targetId, CancellationToken.None);

        // Assert
        _service.Verify(s => s.GetUserByIdAsync(
            It.Is<GetUserByIdQuery>(q => q.CanViewUserDetails),
            It.IsAny<CancellationToken>()));
    }

    [Fact(DisplayName = "When the user is missing, get user by id returns NotFound.")]
    public async Task GetUserById_Missing_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _service.Setup(s => s.GetUserByIdAsync(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException());
        var controller = new GetUserByIdController(_service.Object, _permissions.Object, _logger.Object).WithUser(userId);

        // Act
        var result = await controller.GetUserById(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundResult>();
    }
}