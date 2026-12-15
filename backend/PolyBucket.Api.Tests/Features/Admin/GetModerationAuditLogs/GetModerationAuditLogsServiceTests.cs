using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Domain;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Http;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetModerationAuditLogs;

public class GetModerationAuditLogsServiceTests
{
    [Theory(DisplayName = "When the caller role is Admin or Moderator, GetAuditLogs returns the repository body.")]
    [InlineData("Admin")]
    [InlineData("ADMIN")]
    [InlineData("Moderator")]
    [InlineData("moderator")]
    public async Task GetAuditLogsAsync_AllowedRole_ReturnsRepositoryBody(string roleName)
    {
        // Arrange
        await using var context = CreateContext();
        var userId = await AddUserAsync(context, roleName);
        var query = new GetModerationAuditLogsQuery { Page = 2, PageSize = 5, Action = "Approve" };
        var expected = new ModerationAuditResponseDto { TotalCount = 4 };
        var repository = new Mock<IGetModerationAuditLogsRepository>();
        repository.Setup(item => item.GetAuditLogsAsync(query, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var service = new GetModerationAuditLogsService(repository.Object, context);

        // Act
        var result = await service.GetAuditLogsAsync(userId, query);

        // Assert
        result.ShouldBe(expected);
        repository.Verify(item => item.GetAuditLogsAsync(query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the caller role is User, GetAuditLogs returns null.")]
    public async Task GetAuditLogsAsync_UserRole_ReturnsNull()
    {
        // Arrange
        await using var context = CreateContext();
        var userId = await AddUserAsync(context, "User");
        var repository = new Mock<IGetModerationAuditLogsRepository>();
        var service = new GetModerationAuditLogsService(repository.Object, context);

        // Act
        var result = await service.GetAuditLogsAsync(userId, new GetModerationAuditLogsQuery());

        // Assert
        result.ShouldBeNull();
        repository.Verify(
            item => item.GetAuditLogsAsync(It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the caller has no role, GetAuditLogs returns null.")]
    public async Task GetAuditLogsAsync_NoRole_ReturnsNull()
    {
        // Arrange
        await using var context = CreateContext();
        var userId = await AddUserAsync(context, null);
        var repository = new Mock<IGetModerationAuditLogsRepository>();
        var service = new GetModerationAuditLogsService(repository.Object, context);

        // Act
        var result = await service.GetAuditLogsAsync(userId, new GetModerationAuditLogsQuery());

        // Assert
        result.ShouldBeNull();
        repository.Verify(
            item => item.GetAuditLogsAsync(It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the caller is missing, GetAuditLogs returns null.")]
    public async Task GetAuditLogsAsync_MissingUser_ReturnsNull()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new Mock<IGetModerationAuditLogsRepository>();
        var service = new GetModerationAuditLogsService(repository.Object, context);

        // Act
        var result = await service.GetAuditLogsAsync(Guid.NewGuid(), new GetModerationAuditLogsQuery());

        // Assert
        result.ShouldBeNull();
        repository.Verify(
            item => item.GetAuditLogsAsync(It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static async Task<Guid> AddUserAsync(PolyBucketDbContext context, string? roleName)
    {
        var userId = Guid.NewGuid();
        Guid? roleId = null;
        if (roleName != null)
        {
            roleId = Guid.NewGuid();
            context.Roles.Add(new Role
            {
                Id = roleId.Value,
                Name = roleName,
                Description = roleName
            });
        }

        context.Users.Add(new User
        {
            Id = userId,
            Email = $"{userId:N}@test.com",
            Username = $"u{userId:N}",
            PasswordHash = "hash",
            Salt = "salt",
            RoleId = roleId
        });
        await context.SaveChangesAsync();
        return userId;
    }
}
