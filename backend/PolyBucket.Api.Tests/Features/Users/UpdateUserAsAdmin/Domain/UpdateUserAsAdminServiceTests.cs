using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;
using PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UpdateUserAsAdmin.Domain;

public class UpdateUserAsAdminServiceTests
{
    private readonly Mock<IUpdateUserAsAdminRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();

    private UpdateUserAsAdminService CreateService() => new(_repository.Object, _permissions.Object);

    private static User User(Guid id, bool federated = false) => new()
    {
        Id = id,
        Email = "maker@example.com",
        Username = "maker",
        IsFederated = federated,
        UserRoles = new List<UserRole>()
    };

    private static UpdateUserAsAdminCommand Command(Guid actorId, Guid userId, params Guid[] roleIds)
    {
        var roles = roleIds.Length == 0 ? new List<Guid>() : new List<Guid>(roleIds);
        return new UpdateUserAsAdminCommand
        {
            ActorUserId = actorId,
            UserId = userId,
            Email = "maker@example.com",
            Username = "maker",
            PrimaryRoleId = roles.Count == 0 ? Guid.NewGuid() : roles[0],
            RoleIds = roles
        };
    }

    [Fact(DisplayName = "When the email is already registered, the update returns Conflict.")]
    public async Task Update_DuplicateEmail_ReturnsConflict()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        _repository.Setup(r => r.GetForUpdateAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User(userId));
        _repository.Setup(r => r.IsEmailTakenAsync(userId, "maker@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(Command(Guid.NewGuid(), userId, roleId), CancellationToken.None);

        // Assert
        Assert.Equal(UpdateUserAsAdminStatus.Conflict, result.Status);
        Assert.Equal("Email is already registered", result.Message);
    }

    [Fact(DisplayName = "When the account is federated, the update returns Conflict.")]
    public async Task Update_Federated_ReturnsConflict()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(r => r.GetForUpdateAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User(userId, federated: true));
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(Command(Guid.NewGuid(), userId, Guid.NewGuid()), CancellationToken.None);

        // Assert
        Assert.Equal(UpdateUserAsAdminStatus.Conflict, result.Status);
        Assert.Equal("A federated account cannot be updated", result.Message);
    }

    [Fact(DisplayName = "When no role is selected, the update returns Invalid.")]
    public async Task Update_EmptyRoles_ReturnsInvalid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(r => r.GetForUpdateAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User(userId));
        var service = CreateService();
        var command = Command(Guid.NewGuid(), userId);
        command.RoleIds = new List<Guid>();

        // Act
        var result = await service.UpdateAsync(command, CancellationToken.None);

        // Assert
        Assert.Equal(UpdateUserAsAdminStatus.Invalid, result.Status);
        Assert.Equal("Select at least one role", result.Message);
    }

    [Fact(DisplayName = "When the caller cannot manage a role, the update returns Forbidden.")]
    public async Task Update_CannotManageRole_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        _repository.Setup(r => r.GetForUpdateAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User(userId));
        _repository.Setup(r => r.IsEmailTakenAsync(userId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(r => r.IsUsernameTakenAsync(userId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(r => r.GetActiveRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Role> { new() { Id = roleId, Name = "Custom", IsActive = true, Priority = 10 } });
        _permissions.Setup(p => p.IsAdminAsync(It.IsAny<Guid>())).ReturnsAsync(true);
        _permissions.Setup(p => p.CanManageRoleAsync(It.IsAny<Guid>(), roleId)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(Command(Guid.NewGuid(), userId, roleId), CancellationToken.None);

        // Assert
        Assert.Equal(UpdateUserAsAdminStatus.Forbidden, result.Status);
        Assert.Equal("Insufficient privileges to assign this role", result.Message);
    }

    [Fact(DisplayName = "When an admin removes the admin role from their own account, the update returns Forbidden.")]
    public async Task Update_RemoveOwnAdminRole_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        _repository.Setup(r => r.GetForUpdateAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User(userId));
        _repository.Setup(r => r.IsEmailTakenAsync(userId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(r => r.IsUsernameTakenAsync(userId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(r => r.GetActiveRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Role> { new() { Id = roleId, Name = "User", IsActive = true, Priority = 100 } });
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);
        _permissions.Setup(p => p.CanManageRoleAsync(userId, roleId)).ReturnsAsync(true);
        var service = CreateService();

        // Act
        var result = await service.UpdateAsync(Command(userId, userId, roleId), CancellationToken.None);

        // Assert
        Assert.Equal(UpdateUserAsAdminStatus.Forbidden, result.Status);
        Assert.Equal("You cannot remove the admin role from your own account", result.Message);
    }
}
