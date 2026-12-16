using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Users.GetBannedUsers.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetBannedUsers.Repository;

public class GetBannedUsersRepositoryTests
{
    [Fact(DisplayName = "When users are banned, the page contains only banned users in BannedAt descending order.")]
    public async Task GetPaged_OrdersBannedUsersAndOmitsActiveUsers()
    {
        // Arrange
        await using var context = CreateContext();
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = "Member",
            Description = "Member",
            Priority = 1,
            IsActive = true
        };
        var banner = Person("banner");
        var older = Person("older");
        older.IsBanned = true;
        older.BannedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        older.BannedByUserId = banner.Id;
        older.RoleId = role.Id;
        older.BanReason = "old";
        var newer = Person("newer");
        newer.IsBanned = true;
        newer.BannedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        newer.BanReason = "new";
        var active = Person("active");
        context.Roles.Add(role);
        context.Users.AddRange(banner, older, newer, active);
        await context.SaveChangesAsync();
        var repository = new GetBannedUsersRepository(context);

        // Act
        var page = await repository.GetPagedAsync(1, 20, CancellationToken.None);

        // Assert
        page.TotalCount.ShouldBe(2);
        page.Users.Select(user => user.Username).ShouldBe(["newer", "older"]);
        page.Users.ShouldNotContain(user => user.Id == active.Id);
        page.Users.First().BannedByUsername.ShouldBeNull();
        page.Users.First().RoleName.ShouldBe("Unknown");
        page.Users.Last().BannedByUsername.ShouldBe(banner.Username);
        page.Users.Last().RoleName.ShouldBe("Member");
    }

    [Fact(DisplayName = "When the banned page is past the end, the repository returns an empty page.")]
    public async Task GetPaged_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        await using var context = CreateContext();
        var banned = Person("only");
        banned.IsBanned = true;
        banned.BannedAt = DateTime.UtcNow;
        context.Users.Add(banned);
        await context.SaveChangesAsync();
        var repository = new GetBannedUsersRepository(context);

        // Act
        var page = await repository.GetPagedAsync(2, 20, CancellationToken.None);

        // Assert
        page.Users.ShouldBeEmpty();
        page.TotalCount.ShouldBe(1);
        page.TotalPages.ShouldBe(1);
    }

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static User Person(string name) => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{name}@test.com",
        Username = name,
        Salt = "salt",
        PasswordHash = "hash"
    };
}
