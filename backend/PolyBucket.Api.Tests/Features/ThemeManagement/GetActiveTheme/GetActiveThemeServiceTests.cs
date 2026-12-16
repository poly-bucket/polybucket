using Moq;
using PolyBucket.Api.Features.ThemeManagement.GetActiveTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.GetActiveTheme.Repository;
using PolyBucket.Database.Entities.Themes;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.GetActiveTheme;

public class GetActiveThemeServiceTests
{
    private readonly Mock<IGetActiveThemeRepository> _repository = new();

    [Fact(DisplayName = "When the repository has no active theme, GetActiveTheme returns null.")]
    public async Task GetActiveTheme_None_ReturnsNull()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _repository.Setup(repository => repository.GetActiveThemeAsync(token)).ReturnsAsync((Theme?)null);
        var service = new GetActiveThemeService(_repository.Object);

        // Act
        var result = await service.GetActiveThemeAsync(token);

        // Assert
        result.ShouldBeNull();
        _repository.Verify(repository => repository.GetActiveThemeAsync(token), Times.Once);
    }

    [Fact(DisplayName = "When a theme is active, GetActiveTheme maps the id, flags, and colors.")]
    public async Task GetActiveTheme_Found_MapsFields()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        var createdAt = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        _repository.Setup(repository => repository.GetActiveThemeAsync(token)).ReturnsAsync(new Theme
        {
            Id = 4,
            Name = "Ocean",
            Description = "Shore",
            IsDefault = true,
            IsActive = true,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
            Colors = SampleColors()
        });
        var service = new GetActiveThemeService(_repository.Object);

        // Act
        var result = await service.GetActiveThemeAsync(token);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(4);
        result.Name.ShouldBe("Ocean");
        result.Description.ShouldBe("Shore");
        result.IsDefault.ShouldBeTrue();
        result.IsActive.ShouldBeTrue();
        result.CreatedAt.ShouldBe(createdAt);
        result.UpdatedAt.ShouldBe(createdAt);
        result.Colors.Primary.ShouldBe("#010101");
        result.Colors.PrimaryLight.ShouldBe("#020202");
        result.Colors.PrimaryDark.ShouldBe("#030303");
        result.Colors.Secondary.ShouldBe("#040404");
        result.Colors.SecondaryLight.ShouldBe("#050505");
        result.Colors.SecondaryDark.ShouldBe("#060606");
        result.Colors.Accent.ShouldBe("#070707");
        result.Colors.AccentLight.ShouldBe("#080808");
        result.Colors.AccentDark.ShouldBe("#090909");
        result.Colors.BackgroundPrimary.ShouldBe("#0a0a0a");
        result.Colors.BackgroundSecondary.ShouldBe("#0b0b0b");
        result.Colors.BackgroundTertiary.ShouldBe("#0c0c0c");
    }

    private static ThemeColors SampleColors() => new()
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
    };
}
