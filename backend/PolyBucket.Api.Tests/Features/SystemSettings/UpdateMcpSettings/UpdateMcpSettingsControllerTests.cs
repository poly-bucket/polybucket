using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.SystemSettings.UpdateMcpSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateMcpSettings.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateMcpSettings;

public class UpdateMcpSettingsControllerTests
{
    [Fact(DisplayName = "When deployment allows MCP, UpdateMcpSettings returns Ok.")]
    public async Task UpdateMcpSettings_DeploymentEnabled_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IUpdateMcpSettingsService>();
        service
            .Setup(s => s.UpdateMcpSettingsAsync(It.IsAny<UpdateMcpPortalSettingsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateMcpPortalSettingsResult.Success);
        var controller = new UpdateMcpSettingsController(service.Object);

        // Act
        var result = await controller.UpdateMcpSettings(
            new UpdateMcpSettingsRequestDto { Enabled = false },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When deployment disables MCP, UpdateMcpSettings returns Conflict.")]
    public async Task UpdateMcpSettings_DeploymentDisabled_ReturnsConflict()
    {
        // Arrange
        var service = new Mock<IUpdateMcpSettingsService>();
        service
            .Setup(s => s.UpdateMcpSettingsAsync(It.IsAny<UpdateMcpPortalSettingsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateMcpPortalSettingsResult.DeploymentDisabled);
        var controller = new UpdateMcpSettingsController(service.Object);

        // Act
        var result = await controller.UpdateMcpSettings(
            new UpdateMcpSettingsRequestDto { Enabled = true },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ConflictObjectResult>();
    }
}