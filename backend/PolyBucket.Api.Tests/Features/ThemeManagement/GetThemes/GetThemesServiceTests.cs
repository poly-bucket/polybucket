using Moq;
using PolyBucket.Api.Features.ThemeManagement.GetThemes.Domain;
using PolyBucket.Api.Features.ThemeManagement.GetThemes.Repository;
using PolyBucket.Database.Entities.Themes;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.GetThemes;

public class GetThemesServiceTests
{
    private readonly Mock<IGetThemesRepository> _repository = new();

    [Fact(DisplayName = "When the store is empty, GetThemes returns an empty list and a null active theme.")]
    public async Task GetThemes_Empty_ReturnsEmptyList()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _repository.Setup(repository => repository.GetAllThemesAsync(token)).ReturnsAsync(new List<Theme>());
        _repository.Setup(repository => repository.GetActiveThemeAsync(token)).ReturnsAsync((Theme?)null);
        var service = new GetThemesService(_repository.Object);

        // Act
        var result = await service.GetThemesAsync(token);

        // Assert
        result.Themes.ShouldBeEmpty();
        result.ActiveTheme.ShouldBeNull();
        _repository.Verify(repository => repository.GetAllThemesAsync(token), Times.Once);
        _repository.Verify(repository => repository.GetActiveThemeAsync(token), Times.Once);
    }

    [Fact(DisplayName = "When themes exist, GetThemes keeps repository order and maps the active theme.")]
    public async Task GetThemes_Themes_PreservesOrderAndMapsActive()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        var zed = ThemeRow(2, "Zed", isActive: false);
        var alpha = ThemeRow(1, "Alpha", isActive: true);
        _repository.Setup(repository => repository.GetAllThemesAsync(token)).ReturnsAsync(new List<Theme> { zed, alpha });
        _repository.Setup(repository => repository.GetActiveThemeAsync(token)).ReturnsAsync(alpha);
        var service = new GetThemesService(_repository.Object);

        // Act
        var result = await service.GetThemesAsync(token);

        // Assert
        result.Themes.Select(theme => theme.Name).ShouldBe(new[] { "Zed", "Alpha" });
        result.Themes[0].Colors.Primary.ShouldBe("#010101");
        result.Themes[1].IsActive.ShouldBeTrue();
        result.ActiveTheme.ShouldNotBeNull();
        result.ActiveTheme.Id.ShouldBe(1);
        result.ActiveTheme.Name.ShouldBe("Alpha");
        result.ActiveTheme.IsActive.ShouldBeTrue();
        result.ActiveTheme.Colors.BackgroundTertiary.ShouldBe("#0c0c0c");
    }

    private static Theme ThemeRow(int id, string name, bool isActive) => new()
    {
        Id = id,
        Name = name,
        Description = name,
        IsDefault = isActive,
        IsActive = isActive,
        CreatedAt = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        Colors = new ThemeColors
        {
            Primary = "#010101",
            PrimaryLight = "#020202",
            PrimaryDark = "#030303",
            Secondary = "#040404",
            SecondaryLight = "#050505",
            SecondaryDark = "#060606",
            Accent = "#070707",
            AccentLight = "#080808",
            AccentDark = "#090909",
            BackgroundPrimary = "#0a0a0a",
            BackgroundSecondary = "#0b0b0b",
            BackgroundTertiary = "#0c0c0c"
        }
    };
}
