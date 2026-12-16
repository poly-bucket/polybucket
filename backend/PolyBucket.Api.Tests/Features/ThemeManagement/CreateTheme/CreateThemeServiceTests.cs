using Moq;
using PolyBucket.Api.Features.ThemeManagement.CreateTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.CreateTheme.Http;
using PolyBucket.Api.Features.ThemeManagement.CreateTheme.Repository;
using PolyBucket.Database.Entities.Themes;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.CreateTheme;

public class CreateThemeServiceTests
{
    private readonly Mock<ICreateThemeRepository> _repository = new();

    [Fact(DisplayName = "When the name exists, CreateTheme returns failure and does not insert.")]
    public async Task CreateTheme_DuplicateName_ReturnsFailure()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _repository.Setup(repository => repository.ThemeNameExistsAsync("Ocean", token)).ReturnsAsync(true);
        var service = new CreateThemeService(_repository.Object);

        // Act
        var result = await service.CreateThemeAsync(SampleRequest("Ocean"), token);

        // Assert
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("A theme with this name already exists.");
        result.Theme.ShouldBeNull();
        _repository.Verify(repository => repository.ThemeNameExistsAsync("Ocean", token), Times.Once);
        _repository.Verify(repository => repository.GetAllThemesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(
            repository => repository.CreateThemeAsync(It.IsAny<Theme>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the store is empty, CreateTheme forces default and active and maps the colors.")]
    public async Task CreateTheme_FirstTheme_ForcesDefaultAndActive()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        Theme? saved = null;
        _repository.Setup(repository => repository.ThemeNameExistsAsync("Ocean", token)).ReturnsAsync(false);
        _repository.Setup(repository => repository.GetAllThemesAsync(token)).ReturnsAsync(new List<Theme>());
        _repository.Setup(repository => repository.CreateThemeAsync(It.IsAny<Theme>(), token))
            .Returns((Theme theme, CancellationToken _) =>
            {
                theme.Id = 7;
                theme.CreatedAt = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
                theme.UpdatedAt = theme.CreatedAt;
                saved = theme;
                return Task.FromResult(theme);
            });
        var service = new CreateThemeService(_repository.Object);

        // Act
        var result = await service.CreateThemeAsync(SampleRequest("Ocean", isDefault: false, description: "Shore"), token);

        // Assert
        saved.ShouldNotBeNull();
        saved.IsDefault.ShouldBeTrue();
        saved.IsActive.ShouldBeTrue();
        saved.Description.ShouldBe("Shore");
        result.Success.ShouldBeTrue();
        result.Message.ShouldBe("Theme created successfully.");
        result.Theme.ShouldNotBeNull();
        result.Theme.Id.ShouldBe(7);
        result.Theme.Name.ShouldBe("Ocean");
        result.Theme.Description.ShouldBe("Shore");
        result.Theme.IsDefault.ShouldBeTrue();
        result.Theme.IsActive.ShouldBeTrue();
        result.Theme.Colors.Primary.ShouldBe("#010101");
        result.Theme.Colors.PrimaryLight.ShouldBe("#020202");
        result.Theme.Colors.PrimaryDark.ShouldBe("#030303");
        result.Theme.Colors.Secondary.ShouldBe("#040404");
        result.Theme.Colors.SecondaryLight.ShouldBe("#050505");
        result.Theme.Colors.SecondaryDark.ShouldBe("#060606");
        result.Theme.Colors.Accent.ShouldBe("#070707");
        result.Theme.Colors.AccentLight.ShouldBe("#080808");
        result.Theme.Colors.AccentDark.ShouldBe("#090909");
        result.Theme.Colors.BackgroundPrimary.ShouldBe("#0a0a0a");
        result.Theme.Colors.BackgroundSecondary.ShouldBe("#0b0b0b");
        result.Theme.Colors.BackgroundTertiary.ShouldBe("#0c0c0c");
        _repository.Verify(repository => repository.GetAllThemesAsync(token), Times.Once);
        _repository.Verify(repository => repository.CreateThemeAsync(It.IsAny<Theme>(), token), Times.Once);
        _repository.Verify(
            repository => repository.SetThemeAsDefaultAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When a later theme is not default, CreateTheme leaves it inactive and does not replace the default.")]
    public async Task CreateTheme_LaterThemeNotDefault_StaysInactive()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        Theme? saved = null;
        _repository.Setup(repository => repository.ThemeNameExistsAsync("Dune", token)).ReturnsAsync(false);
        _repository.Setup(repository => repository.GetAllThemesAsync(token))
            .ReturnsAsync(new List<Theme> { new() { Id = 1, Name = "Ocean", Colors = SampleColors() } });
        _repository.Setup(repository => repository.CreateThemeAsync(It.IsAny<Theme>(), token))
            .Returns((Theme theme, CancellationToken _) =>
            {
                theme.Id = 8;
                saved = theme;
                return Task.FromResult(theme);
            });
        var service = new CreateThemeService(_repository.Object);

        // Act
        var result = await service.CreateThemeAsync(SampleRequest("Dune", isDefault: false), token);

        // Assert
        saved.ShouldNotBeNull();
        saved.IsDefault.ShouldBeFalse();
        saved.IsActive.ShouldBeFalse();
        result.Success.ShouldBeTrue();
        result.Theme.ShouldNotBeNull();
        result.Theme.IsDefault.ShouldBeFalse();
        result.Theme.IsActive.ShouldBeFalse();
        _repository.Verify(
            repository => repository.SetThemeAsDefaultAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When a later theme is default, CreateTheme marks it default, leaves it inactive, and clears the previous default.")]
    public async Task CreateTheme_LaterThemeDefault_ReplacesDefaultOnly()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        Theme? saved = null;
        _repository.Setup(repository => repository.ThemeNameExistsAsync("Dune", token)).ReturnsAsync(false);
        _repository.Setup(repository => repository.GetAllThemesAsync(token))
            .ReturnsAsync(new List<Theme>
            {
                new() { Id = 1, Name = "Ocean", IsDefault = true, IsActive = true, Colors = SampleColors() }
            });
        _repository.Setup(repository => repository.CreateThemeAsync(It.IsAny<Theme>(), token))
            .Returns((Theme theme, CancellationToken _) =>
            {
                theme.Id = 9;
                saved = theme;
                return Task.FromResult(theme);
            });
        var service = new CreateThemeService(_repository.Object);

        // Act
        var result = await service.CreateThemeAsync(SampleRequest("Dune", isDefault: true), token);

        // Assert
        saved.ShouldNotBeNull();
        saved.IsDefault.ShouldBeTrue();
        saved.IsActive.ShouldBeFalse();
        result.Theme.ShouldNotBeNull();
        result.Theme.IsActive.ShouldBeFalse();
        result.Theme.IsDefault.ShouldBeTrue();
        _repository.Verify(repository => repository.SetThemeAsDefaultAsync(9, token), Times.Once);
    }

    private static CreateThemeRequest SampleRequest(string name, bool isDefault = false, string? description = null) => new()
    {
        Name = name,
        Description = description,
        IsDefault = isDefault,
        Colors = new ThemeColorsDto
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
