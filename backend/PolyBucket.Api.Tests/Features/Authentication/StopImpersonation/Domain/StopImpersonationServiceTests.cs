using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.StopImpersonation.Domain;

public class StopImpersonationServiceTests
{
    private readonly Mock<IStopImpersonationRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<ITokenService> _tokens = new();

    [Fact(DisplayName = "When the caller is not impersonating, Stop returns Forbidden.")]
    public async Task StopAsync_NotImpersonating_ReturnsForbidden()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.StopAsync(new StopImpersonationCommand
        {
            EffectiveUserId = Guid.NewGuid(),
            ImpersonatorUserId = Guid.Empty
        }, CancellationToken.None);

        // Assert
        Assert.Equal(StopImpersonationStatus.Forbidden, result.Status);
    }

    [Fact(DisplayName = "When the administrator is still valid, Stop issues an administrator access token.")]
    public async Task StopAsync_ValidAdministrator_ReturnsAdminToken()
    {
        // Arrange
        var admin = new User
        {
            Id = Guid.NewGuid(),
            Email = "root@example.com",
            Username = "root",
            Role = new Role { Name = "Admin", Priority = UserRoleMembership.AdminPriorityThreshold }
        };
        var targetId = Guid.NewGuid();
        _repository.Setup(repository => repository.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(admin);
        _permissions.Setup(permissions => permissions.IsAdminAsync(admin.Id)).ReturnsAsync(true);
        _tokens.Setup(tokens => tokens.GenerateIssuedAccessTokenAsync(admin))
            .ReturnsAsync(new IssuedAccessToken("admin-token", DateTime.UtcNow.AddMinutes(60)));
        var service = CreateService();

        // Act
        var result = await service.StopAsync(new StopImpersonationCommand
        {
            EffectiveUserId = targetId,
            ImpersonatorUserId = admin.Id
        }, CancellationToken.None);

        // Assert
        Assert.Equal(StopImpersonationStatus.Success, result.Status);
        Assert.Equal("admin-token", result.Session?.AccessToken);
        Assert.Equal(admin.Id, result.Session?.UserId);
    }

    [Fact(DisplayName = "When the impersonator is no longer an administrator, Stop returns Forbidden.")]
    public async Task StopAsync_ImpersonatorLostAdmin_ReturnsForbidden()
    {
        // Arrange
        var admin = new User
        {
            Id = Guid.NewGuid(),
            Email = "root@example.com",
            Username = "root",
            Role = new Role { Name = "User", Priority = 1 }
        };
        _repository.Setup(repository => repository.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(admin);
        _permissions.Setup(permissions => permissions.IsAdminAsync(admin.Id)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var result = await service.StopAsync(new StopImpersonationCommand
        {
            EffectiveUserId = Guid.NewGuid(),
            ImpersonatorUserId = admin.Id
        }, CancellationToken.None);

        // Assert
        Assert.Equal(StopImpersonationStatus.Forbidden, result.Status);
        _tokens.Verify(tokens => tokens.GenerateIssuedAccessTokenAsync(It.IsAny<User>()), Times.Never);
    }

    private StopImpersonationService CreateService() =>
        new(
            _repository.Object,
            _permissions.Object,
            _tokens.Object,
            NullLogger<StopImpersonationService>.Instance);
}
