using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using PolyBucket.Email;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateSiteSettings;

public class UpdateSiteSettingsServiceTests
{
    [Fact(DisplayName = "When DefaultUserRole does not exist, update site settings returns failure.")]
    public async Task UpdateSiteSettings_UnknownDefaultRole_ReturnsFailure()
    {
        // Arrange
        var (service, _) = CreateService(Guid.NewGuid(), canManageRoles: false);

        // Act
        var response = await service.UpdateSiteSettingsAsync(ValidCommand(defaultUserRole: "MissingRole"));

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldContain("does not exist");
    }

    [Fact(DisplayName = "When DefaultUserRole is privileged and the caller lacks ADMIN_MANAGE_ROLES, update fails.")]
    public async Task UpdateSiteSettings_PrivilegedDefaultRole_WithoutManageRoles_ReturnsFailure()
    {
        // Arrange
        var callerId = Guid.NewGuid();
        var (service, context) = CreateService(callerId, canManageRoles: false);
        await SeedPrivilegedRoleAsync(context, "PluginInstaller", PermissionConstants.PLUGIN_INSTALL);

        // Act
        var response = await service.UpdateSiteSettingsAsync(ValidCommand(defaultUserRole: "PluginInstaller"));

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldContain("admin.manage.roles");
    }

    [Fact(DisplayName = "When DefaultUserRole is privileged and the caller has ADMIN_MANAGE_ROLES, update succeeds.")]
    public async Task UpdateSiteSettings_PrivilegedDefaultRole_WithManageRoles_Succeeds()
    {
        // Arrange
        var callerId = Guid.NewGuid();
        var (service, context) = CreateService(callerId, canManageRoles: true);
        await SeedPrivilegedRoleAsync(context, "PluginInstaller", PermissionConstants.PLUGIN_INSTALL);

        // Act
        var response = await service.UpdateSiteSettingsAsync(ValidCommand(defaultUserRole: "PluginInstaller"));

        // Assert
        response.Success.ShouldBeTrue();
    }

    [Fact(DisplayName = "When AllowedFileTypes includes an executable extension, command validation fails.")]
    public void UpdateSiteSettingsCommand_UnsafeAllowedFileTypes_IsInvalid()
    {
        // Arrange
        var command = ValidCommand(allowedFileTypes: ".stl,.exe");

        // Act
        var valid = command.IsValid(out var errors);

        // Assert
        valid.ShouldBeFalse();
        errors.ShouldContain(e => e.MemberNames.Contains(nameof(UpdateSiteSettingsCommand.AllowedFileTypes)));
    }

    [Fact(DisplayName = "When MaxFileSizeBytes is below the minimum, model validation fails.")]
    public void UpdateSiteSettingsCommand_MaxFileSizeTooSmall_IsInvalid()
    {
        // Arrange
        var command = ValidCommand();
        command.MaxFileSizeBytes = 1024;

        // Act
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(
            command,
            new ValidationContext(command),
            results,
            validateAllProperties: true);

        // Assert
        valid.ShouldBeFalse();
        results.ShouldContain(r => r.MemberNames.Contains(nameof(UpdateSiteSettingsCommand.MaxFileSizeBytes)));
    }

    private static UpdateSiteSettingsCommand ValidCommand(
        string defaultUserRole = "User",
        string allowedFileTypes = ".stl,.obj") =>
        new()
        {
            SiteName = "Site",
            ContactEmail = "admin@test.com",
            AllowedFileTypes = allowedFileTypes,
            DisableEmailSettings = true,
            DefaultUserRole = defaultUserRole,
            MaxFileSizeBytes = 100L * 1024 * 1024
        };

    private static (UpdateSiteSettingsService Service, PolyBucketDbContext Context) CreateService(
        Guid callerId,
        bool canManageRoles)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        context.SystemSetups.Add(new SystemSetup
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        context.Roles.Add(new Role
        {
            Id = Guid.NewGuid(),
            Name = "User",
            Description = "User"
        });
        context.SaveChanges();

        var repository = new UpdateSiteSettingsRepository(context);
        var permissionService = new Mock<IPermissionService>();
        permissionService
            .Setup(p => p.HasPermissionAsync(callerId, PermissionConstants.ADMIN_MANAGE_ROLES))
            .ReturnsAsync(canManageRoles);

        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, callerId.ToString())],
            "Test"));
        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        var service = new UpdateSiteSettingsService(
            repository,
            permissionService.Object,
            NullLogger<UpdateSiteSettingsService>.Instance,
            httpContextAccessor,
            Mock.Of<ISitePrivacyState>(),
            Mock.Of<ISiteBrandingState>(),
            Mock.Of<ISiteFederationPolicy>(),
            Mock.Of<IEmailSettingsResolver>());

        return (service, context);
    }

    private static async Task SeedPrivilegedRoleAsync(PolyBucketDbContext context, string roleName, string permissionName)
    {
        var roleId = Guid.NewGuid();
        var permissionId = Guid.NewGuid();
        context.Roles.Add(new Role { Id = roleId, Name = roleName, Description = roleName });
        context.Permissions.Add(new Permission { Id = permissionId, Name = permissionName, Description = permissionName, Category = "plugin" });
        context.RolePermissions.Add(new RolePermission
        {
            Id = Guid.NewGuid(),
            RoleId = roleId,
            PermissionId = permissionId,
            IsGranted = true
        });
        await context.SaveChangesAsync();
    }
}