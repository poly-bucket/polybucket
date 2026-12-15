using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.GetActiveSessions.Repository;
using PolyBucket.Database.Entities.Authentication;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.GetActiveSessions.Repository;

public class GetActiveSessionsRepositoryTests : IDisposable
{
    private readonly PolyBucketDbContext _context = new(new DbContextOptionsBuilder<PolyBucketDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    [Fact(DisplayName = "When listing sessions, revoked, expired, and other users' tokens are omitted.")]
    public async Task GetActive_OmitsInactiveAndForeignTokens()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var active = Token(userId, revoked: false, expires: DateTime.UtcNow.AddDays(1));
        var revoked = Token(userId, revoked: true, expires: DateTime.UtcNow.AddDays(1));
        var expired = Token(userId, revoked: false, expires: DateTime.UtcNow.AddMinutes(-1));
        var other = Token(Guid.NewGuid(), revoked: false, expires: DateTime.UtcNow.AddDays(1));
        _context.RefreshTokens.AddRange(active, revoked, expired, other);
        await _context.SaveChangesAsync();
        var repository = new GetActiveSessionsRepository(_context);

        // Act
        var sessions = await repository.GetActiveRefreshTokensForUserAsync(userId);

        // Assert
        sessions.Select(item => item.Id).ShouldBe(new[] { active.Id });
    }

    public void Dispose() => _context.Dispose();

    private static RefreshToken Token(Guid userId, bool revoked, DateTime expires) => new()
    {
        Id = Guid.NewGuid(),
        Token = Guid.NewGuid().ToString("N"),
        UserId = userId,
        CreatedAt = DateTime.UtcNow,
        ExpiresAt = expires,
        CreatedByIp = "10.0.0.1",
        RevokedAt = revoked ? DateTime.UtcNow : null
    };
}
