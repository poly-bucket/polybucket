using Moq;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.SetActiveTheme;

public class SetActiveThemeServiceTests
{
    private readonly Mock<ISetActiveThemeRepository> _repository = new();

    [Fact(DisplayName = "When the theme is missing, SetActiveTheme returns not found and does not activate.")]
    public async Task SetActiveTheme_Missing_ReturnsNotFound()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _repository.Setup(repository => repository.ThemeExistsAsync(9, token)).ReturnsAsync(false);
        var service = new SetActiveThemeService(_repository.Object);

        // Act
        var result = await service.SetActiveThemeAsync(9, token);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("Theme not found.");
        _repository.Verify(repository => repository.ThemeExistsAsync(9, token), Times.Once);
        _repository.Verify(
            repository => repository.SetThemeAsActiveAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When activation fails, SetActiveTheme returns the failure message.")]
    public async Task SetActiveTheme_ActivateFails_ReturnsFailure()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _repository.Setup(repository => repository.ThemeExistsAsync(9, token)).ReturnsAsync(true);
        _repository.Setup(repository => repository.SetThemeAsActiveAsync(9, token)).ReturnsAsync(false);
        var service = new SetActiveThemeService(_repository.Object);

        // Act
        var result = await service.SetActiveThemeAsync(9, token);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("Failed to activate theme.");
        _repository.Verify(repository => repository.SetThemeAsActiveAsync(9, token), Times.Once);
    }

    [Fact(DisplayName = "When activation succeeds, SetActiveTheme returns the success message.")]
    public async Task SetActiveTheme_Success_ReturnsSuccess()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _repository.Setup(repository => repository.ThemeExistsAsync(9, token)).ReturnsAsync(true);
        _repository.Setup(repository => repository.SetThemeAsActiveAsync(9, token)).ReturnsAsync(true);
        var service = new SetActiveThemeService(_repository.Object);

        // Act
        var result = await service.SetActiveThemeAsync(9, token);

        // Assert
        result.Success.ShouldBeTrue();
        result.Message.ShouldBe("Theme activated successfully.");
        _repository.Verify(repository => repository.SetThemeAsActiveAsync(9, token), Times.Once);
    }
}
