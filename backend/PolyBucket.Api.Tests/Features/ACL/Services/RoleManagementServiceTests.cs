using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Repository;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ACL.UpdateRole.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.Services;

public class RoleManagementServiceTests
{
    private readonly Mock<IRoleRepository> _repository = new();
    private readonly RoleManagementService _service;

    public RoleManagementServiceTests()
    {
        _service = new RoleManagementService(_repository.Object, new Mock<IPermissionService>().Object);
    }

    [Fact(DisplayName = "When the role name exists, CreateRole throws.")]
    public async Task CreateRole_DuplicateName_Throws()
    {
        // Arrange
        var role = new Role { Id = Guid.NewGuid(), Name = "Dup", Priority = 10 };
        _repository.Setup(r => r.ExistsByNameAsync(role.Name, null)).ReturnsAsync(true);

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() => _service.CreateRoleAsync(role, new List<string>()));

        // Assert
        ex.Message.ShouldBe("Role with name 'Dup' already exists");
    }

    [Fact(DisplayName = "When the child priority is not below the parent, CreateRole throws.")]
    public async Task CreateRole_PriorityNotLower_Throws()
    {
        // Arrange
        var parentId = Guid.NewGuid();
        var role = new Role { Id = Guid.NewGuid(), Name = "Child", Priority = 50, ParentRoleId = parentId };
        _repository.Setup(r => r.ExistsByNameAsync(role.Name, null)).ReturnsAsync(false);
        _repository.Setup(r => r.GetByIdAsync(parentId)).ReturnsAsync(new Role { Id = parentId, Name = "Parent", Priority = 50 });

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() => _service.CreateRoleAsync(role, new List<string>()));

        // Assert
        ex.Message.ShouldBe("Invalid role hierarchy: child role must have lower priority than parent");
    }

    [Fact(DisplayName = "When the parent role is missing, CreateRole throws.")]
    public async Task CreateRole_MissingParent_Throws()
    {
        // Arrange
        var role = new Role { Id = Guid.NewGuid(), Name = "Child", Priority = 10, ParentRoleId = Guid.NewGuid() };
        _repository.Setup(r => r.ExistsByNameAsync(role.Name, null)).ReturnsAsync(false);
        _repository.Setup(r => r.GetByIdAsync(role.ParentRoleId!.Value)).ReturnsAsync((Role?)null);

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() => _service.CreateRoleAsync(role, new List<string>()));

        // Assert
        ex.Message.ShouldBe("Invalid role hierarchy: child role must have lower priority than parent");
    }

    [Fact(DisplayName = "When initial permissions are empty, CreateRole does not assign permissions.")]
    public async Task CreateRole_EmptyPermissions_SkipsAssign()
    {
        // Arrange
        var role = new Role { Id = Guid.NewGuid(), Name = "Custom", Priority = 10 };
        _repository.Setup(r => r.ExistsByNameAsync(role.Name, null)).ReturnsAsync(false);
        _repository.Setup(r => r.CreateAsync(role)).ReturnsAsync(role);

        // Act
        var created = await _service.CreateRoleAsync(role, new List<string>());

        // Assert
        created.Id.ShouldBe(role.Id);
        _repository.Verify(r => r.AssignPermissionsToRoleAsync(It.IsAny<Guid>(), It.IsAny<List<string>>()), Times.Never);
    }

    [Fact(DisplayName = "When initial permissions are supplied, CreateRole assigns them.")]
    public async Task CreateRole_WithPermissions_Assigns()
    {
        // Arrange
        var role = new Role { Id = Guid.NewGuid(), Name = "Custom", Priority = 10 };
        var permissions = new List<string> { "model.view.public" };
        _repository.Setup(r => r.ExistsByNameAsync(role.Name, null)).ReturnsAsync(false);
        _repository.Setup(r => r.CreateAsync(role)).ReturnsAsync(role);

        // Act
        await _service.CreateRoleAsync(role, permissions);

        // Assert
        _repository.Verify(r => r.AssignPermissionsToRoleAsync(role.Id, permissions), Times.Once);
    }

    [Fact(DisplayName = "When the role is missing, UpdateRole throws.")]
    public async Task UpdateRole_Missing_Throws()
    {
        // Arrange
        _repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Role?)null);

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() =>
            _service.UpdateRoleAsync(Guid.NewGuid(), new UpdateRoleRequest()));

        // Assert
        ex.Message.ShouldBe("Role not found");
    }

    [Fact(DisplayName = "When the new name is taken, UpdateRole throws.")]
    public async Task UpdateRole_DuplicateName_Throws()
    {
        // Arrange
        var id = Guid.NewGuid();
        var existing = new Role { Id = id, Name = "Keep", Description = "Stay", Priority = 20 };
        _repository.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        _repository.Setup(r => r.ExistsByNameAsync("Taken", id)).ReturnsAsync(true);

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() =>
            _service.UpdateRoleAsync(id, new UpdateRoleRequest { Name = "Taken" }));

        // Assert
        ex.Message.ShouldBe("Role with name 'Taken' already exists");
    }

    [Fact(DisplayName = "When name, description, and priority are omitted, UpdateRole keeps the stored values.")]
    public async Task UpdateRole_NullFields_KeepStoredValues()
    {
        // Arrange
        var id = Guid.NewGuid();
        var existing = new Role { Id = id, Name = "Keep", Description = "Stay", Priority = 20 };
        _repository.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        _repository.Setup(r => r.UpdateAsync(existing)).ReturnsAsync(existing);

        // Act
        var updated = await _service.UpdateRoleAsync(id, new UpdateRoleRequest());

        // Assert
        updated.Name.ShouldBe("Keep");
        updated.Description.ShouldBe("Stay");
        updated.Priority.ShouldBe(20);
    }

    [Fact(DisplayName = "When priority and parent are supplied, UpdateRole stores them.")]
    public async Task UpdateRole_PriorityAndParent_AreStored()
    {
        // Arrange
        var id = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var existing = new Role { Id = id, Name = "Child", Description = "Stay", Priority = 10 };
        var parent = new Role { Id = parentId, Name = "Parent", Priority = 80 };
        _repository.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        _repository.Setup(r => r.GetByIdAsync(parentId)).ReturnsAsync(parent);
        _repository.Setup(r => r.UpdateAsync(existing)).ReturnsAsync(existing);

        // Act
        var updated = await _service.UpdateRoleAsync(id, new UpdateRoleRequest { Priority = 40, ParentRoleId = parentId });

        // Assert
        updated.Priority.ShouldBe(40);
        updated.ParentRoleId.ShouldBe(parentId);
    }

    [Fact(DisplayName = "When the role is missing, DeleteRole returns false.")]
    public async Task DeleteRole_Missing_ReturnsFalse()
    {
        // Arrange
        _repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Role?)null);

        // Act
        var deleted = await _service.DeleteRoleAsync(Guid.NewGuid());

        // Assert
        deleted.ShouldBeFalse();
        _repository.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When a system role cannot be deleted, DeleteRole throws.")]
    public async Task DeleteRole_SystemRole_Throws()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new Role
        {
            Id = id,
            Name = "Locked",
            IsSystemRole = true,
            CanBeDeleted = false
        });

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() => _service.DeleteRoleAsync(id));

        // Assert
        ex.Message.ShouldBe("System roles cannot be deleted");
    }

    [Fact(DisplayName = "When the role has users, DeleteRole throws.")]
    public async Task DeleteRole_HasUsers_Throws()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new Role { Id = id, Name = "Busy", CanBeDeleted = true });
        _repository.Setup(r => r.HasUsersAsync(id)).ReturnsAsync(true);

        // Act
        var ex = await Should.ThrowAsync<InvalidOperationException>(() => _service.DeleteRoleAsync(id));

        // Assert
        ex.Message.ShouldBe("Cannot delete role that has assigned users");
    }

    [Fact(DisplayName = "When the permission list is empty, Assign and Remove do not call the repository.")]
    public async Task AssignAndRemove_EmptyList_SkipsRepository()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        await _service.AssignPermissionsToRoleAsync(id, new List<string>());
        await _service.AssignPermissionsToRoleAsync(id, null!);
        await _service.RemovePermissionsFromRoleAsync(id, new List<string>());
        await _service.RemovePermissionsFromRoleAsync(id, null!);

        // Assert
        _repository.Verify(r => r.AssignPermissionsToRoleAsync(It.IsAny<Guid>(), It.IsAny<List<string>>()), Times.Never);
        _repository.Verify(r => r.RemovePermissionsFromRoleAsync(It.IsAny<Guid>(), It.IsAny<List<string>>()), Times.Never);
    }
}
