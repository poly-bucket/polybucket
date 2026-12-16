using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetActiveThemes.Domain;
using PolyBucket.Api.Features.Plugins.GetActiveThemes.Http;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetActiveThemes;

public class GetActiveThemesControllerTests
{
    [Fact(DisplayName = "When no themes are active, GetActiveThemes returns Ok with an empty list.")]
    public void GetActiveThemes_Empty_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IGetActiveThemesService>();
        service.Setup(s => s.GetActiveThemes()).Returns(new List<ActiveTheme>());
        var controller = new GetActiveThemesController(service.Object);

        // Act
        var result = controller.GetActiveThemes();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeAssignableTo<List<ActiveTheme>>().ShouldBeEmpty();
    }
}
