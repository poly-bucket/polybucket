using Moq;
using PolyBucket.Api.Features.Authentication.GetActiveSessions.Domain;
using PolyBucket.Api.Features.Authentication.GetActiveSessions.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.GetActiveSessions.Domain;

public class GetActiveSessionsServiceTests
{
    private readonly Mock<IGetActiveSessionsRepository> _repository = new();
    private readonly Mock<ITokenSettingsService> _tokenSettings = new();

    [Fact(DisplayName = "When refresh tokens are disabled, GetActiveSessions returns an empty list and does not read sessions.")]
    public async Task GetActiveSessions_RefreshDisabled_ReturnsEmpty()
    {
        // Arrange
        _tokenSettings.Setup(item => item.IsRefreshTokensEnabledAsync()).ReturnsAsync(false);
        var service = new GetActiveSessionsService(_repository.Object, _tokenSettings.Object);

        // Act
        var response = await service.GetActiveSessionsAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        response.Sessions.ShouldBeEmpty();
        _repository.Verify(item => item.GetActiveRefreshTokensForUserAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When refresh tokens are enabled, GetActiveSessions maps the repository rows.")]
    public async Task GetActiveSessions_Enabled_MapsSessions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var created = DateTime.UtcNow.AddHours(-1);
        var expires = DateTime.UtcNow.AddDays(2);
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = created,
            ExpiresAt = expires,
            CreatedByIp = "10.1.1.1"
        };
        _tokenSettings.Setup(item => item.IsRefreshTokensEnabledAsync()).ReturnsAsync(true);
        _repository.Setup(item => item.GetActiveRefreshTokensForUserAsync(userId)).ReturnsAsync(new List<RefreshToken> { token });
        var service = new GetActiveSessionsService(_repository.Object, _tokenSettings.Object);

        // Act
        var response = await service.GetActiveSessionsAsync(userId, CancellationToken.None);

        // Assert
        response.Sessions.Count.ShouldBe(1);
        response.Sessions[0].SessionId.ShouldBe(token.Id);
        response.Sessions[0].CreatedByIp.ShouldBe("10.1.1.1");
        response.Sessions[0].ExpiresAt.ShouldBe(expires);
    }
}
