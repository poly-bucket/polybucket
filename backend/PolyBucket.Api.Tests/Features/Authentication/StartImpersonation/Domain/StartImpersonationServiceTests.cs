using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Repository;
using PolyBucket.Api.Settings;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.StartImpersonation.Domain;

public class StartImpersonationServiceTests
{
    private readonly Mock<IStartImpersonationRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<ITokenService> _tokens = new();

    [Fact(DisplayName = "When impersonation is disabled, Start returns Disabled and does not load users.")]
    public async Task StartAsync_Disabled_ReturnsDisabled()
    {
        // Arrange
        var service = CreateService(enabled: false);

        // Act
        var result = await service.StartAsync(Command(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        // Assert
        Assert.Equal(StartImpersonationStatus.Disabled, result.Status);
        _repository.Verify(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller is already impersonating, Start returns Forbidden.")]
    public async Task StartAsync_AlreadyImpersonating_ReturnsForbidden()
    {
        // Arrange
        var service = CreateService(enabled: true);
        var command = Command(Guid.NewGuid(), Guid.NewGuid());
        command = new StartImpersonationCommand
        {
            ActorUserId = command.ActorUserId,
            TargetUserId = command.TargetUserId,
            IsAlreadyImpersonating = true
        };

        // Act
        var result = await service.StartAsync(command, CancellationToken.None);

        // Assert
        Assert.Equal(StartImpersonationStatus.Forbidden, result.Status);
        _tokens.Verify(
            tokens => tokens.GenerateImpersonationAccessTokenAsync(
                It.IsAny<User>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<int>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the caller is not an administrator, Start returns Forbidden.")]
    public async Task StartAsync_CallerIsNotAdmin_ReturnsForbidden()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        _permissions.Setup(permissions => permissions.IsAdminAsync(actorId)).ReturnsAsync(false);
        var service = CreateService(enabled: true);

        // Act
        var result = await service.StartAsync(Command(actorId, Guid.NewGuid()), CancellationToken.None);

        // Assert
        Assert.Equal(StartImpersonationStatus.Forbidden, result.Status);
    }

    [Fact(DisplayName = "When the target is an administrator, Start returns Forbidden.")]
    public async Task StartAsync_TargetIsAdmin_ReturnsForbidden()
    {
        // Arrange
        var actor = UserWithRole("admin", "Admin");
        var target = UserWithRole("owner", "Admin");
        SetupUsers(actor, target);
        _permissions.Setup(permissions => permissions.IsAdminAsync(actor.Id)).ReturnsAsync(true);
        _permissions.Setup(permissions => permissions.IsAdminAsync(target.Id)).ReturnsAsync(true);
        var service = CreateService(enabled: true);

        // Act
        var result = await service.StartAsync(Command(actor.Id, target.Id), CancellationToken.None);

        // Assert
        Assert.Equal(StartImpersonationStatus.Forbidden, result.Status);
        Assert.Equal("You cannot view the site as an administrator.", result.Message);
    }

    [Fact(DisplayName = "When the target role is named Admin, Start returns Forbidden even if the permission lookup misses it.")]
    public async Task StartAsync_TargetRoleNameIsAdmin_ReturnsForbidden()
    {
        // Arrange
        var actor = UserWithRole("admin", "Admin");
        var target = UserWithRole("owner", "Admin");
        SetupUsers(actor, target);
        _permissions.Setup(permissions => permissions.IsAdminAsync(actor.Id)).ReturnsAsync(true);
        _permissions.Setup(permissions => permissions.IsAdminAsync(target.Id)).ReturnsAsync(false);
        var service = CreateService(enabled: true);

        // Act
        var result = await service.StartAsync(Command(actor.Id, target.Id), CancellationToken.None);

        // Assert
        Assert.Equal(StartImpersonationStatus.Forbidden, result.Status);
    }

    [Fact(DisplayName = "When an administrator views a non-admin user, Start issues a token for that user.")]
    public async Task StartAsync_AdminViewsUser_ReturnsTargetToken()
    {
        // Arrange
        var actor = UserWithRole("root", "Admin");
        var target = UserWithRole("maker", "User");
        SetupUsers(actor, target);
        _permissions.Setup(permissions => permissions.IsAdminAsync(actor.Id)).ReturnsAsync(true);
        _permissions.Setup(permissions => permissions.IsAdminAsync(target.Id)).ReturnsAsync(false);
        _tokens.Setup(tokens => tokens.GenerateImpersonationAccessTokenAsync(target, actor.Id, actor.Username, 30))
            .ReturnsAsync(new IssuedAccessToken("impersonation-token", DateTime.UtcNow.AddMinutes(30)));
        var service = CreateService(enabled: true);

        // Act
        var result = await service.StartAsync(Command(actor.Id, target.Id), CancellationToken.None);

        // Assert
        Assert.Equal(StartImpersonationStatus.Success, result.Status);
        Assert.Equal("impersonation-token", result.Session?.AccessToken);
        Assert.Equal(target.Id, result.Session?.UserId);
        Assert.Equal(actor.Id, result.Session?.ImpersonatorUserId);
        Assert.Equal("maker", result.Session?.Username);
    }

    private StartImpersonationService CreateService(bool enabled)
    {
        var options = Options.Create(new AppSettings
        {
            Impersonation = new ImpersonationSettings
            {
                Enabled = enabled,
                AccessTokenExpiryMinutes = 30
            }
        });
        return new StartImpersonationService(
            _repository.Object,
            _permissions.Object,
            _tokens.Object,
            options,
            NullLogger<StartImpersonationService>.Instance);
    }

    private void SetupUsers(User actor, User target)
    {
        _repository.Setup(repository => repository.GetByIdAsync(actor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);
        _repository.Setup(repository => repository.GetByIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
    }

    private static StartImpersonationCommand Command(Guid actorId, Guid targetId) =>
        new()
        {
            ActorUserId = actorId,
            TargetUserId = targetId,
            IsAlreadyImpersonating = false
        };

    private static User UserWithRole(string username, string roleName) =>
        new()
        {
            Id = Guid.NewGuid(),
            Email = $"{username}@example.com",
            Username = username,
            Role = new Role { Name = roleName, Priority = roleName == "Admin" ? UserRoleMembership.AdminPriorityThreshold : 1 }
        };
}
