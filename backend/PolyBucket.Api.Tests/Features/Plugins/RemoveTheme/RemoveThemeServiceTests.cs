using Moq;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.RemoveTheme.Domain;
using PolyBucket.Api.Features.Plugins.RemoveTheme.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.RemoveTheme;

public class RemoveThemeServiceTests
{
    [Fact(DisplayName = "When the plugin id is blank, Remove returns BadRequest and does not call the repository.")]
    public async Task Remove_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IRemoveThemeRepository>();
        var service = new RemoveThemeService(repository.Object);

        // Act
        var result = await service.RemoveAsync(" ");

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
        repository.Verify(r => r.RemoveThemeAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When the theme is not active, Remove returns BadRequest.")]
    public async Task Remove_Inactive_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IRemoveThemeRepository>();
        repository.Setup(r => r.RemoveThemeAsync("missing")).ReturnsAsync(new ThemeApplicationResult
        {
            Success = false,
            Message = "Theme from plugin missing is not currently active"
        });
        var service = new RemoveThemeService(repository.Object);

        // Act
        var result = await service.RemoveAsync("missing");

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
        result.Value!.Message.ShouldContain("not currently active");
    }
}
