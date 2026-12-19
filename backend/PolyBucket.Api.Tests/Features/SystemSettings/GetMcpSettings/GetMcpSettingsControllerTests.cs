using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.SystemSettings.GetMcpSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.GetMcpSettings.Http;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetMcpSettings;

public class GetMcpSettingsControllerTests
{
    [Fact(DisplayName = "When MCP settings load, GetMcpSettings returns Ok.")]
    public async Task GetMcpSettings_Success_ReturnsOk()
    {
        // Arrange
        var settings = new McpPortalSettings
        {
            DeploymentEnabled = true,
            Enabled = true,
            EndpointPath = "/mcp",
            CanToggle = true
        };
        var service = new Mock<IGetMcpSettingsService>();
        service.Setup(s => s.GetMcpSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(settings);
        var controller = new GetMcpSettingsController(service.Object);

        // Act
        var result = await controller.GetMcpSettings(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(settings);
    }
}