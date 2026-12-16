using Moq;
using PolyBucket.Api.Common.Plugins;
using PolyBucket.Api.Features.Plugins.UpdatePluginStatus.Domain;
using PolyBucket.Api.Features.Plugins.UpdatePluginStatus.Http;
using PolyBucket.Api.Features.Plugins.UpdatePluginStatus.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdatePluginStatus;

public class UpdatePluginStatusServiceTests
{
    [Fact(DisplayName = "When the plugin is missing, UpdateStatus returns null.")]
    public void UpdateStatus_Missing_ReturnsNull()
    {
        // Arrange
        var repository = new Mock<IUpdatePluginStatusRepository>();
        repository.Setup(r => r.FindPlugin("missing")).Returns((IPlugin?)null);
        var service = new UpdatePluginStatusService(repository.Object);

        // Act
        var result = service.UpdateStatus("missing", new UpdatePluginStatusRequest { Enabled = true });

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the plugin cannot be disabled, UpdateStatus returns a failure.")]
    public void UpdateStatus_Locked_ReturnsFailure()
    {
        // Arrange
        var plugin = Plugin(canDisable: false);
        var repository = new Mock<IUpdatePluginStatusRepository>();
        repository.Setup(r => r.FindPlugin("locked")).Returns(plugin);
        var service = new UpdatePluginStatusService(repository.Object);

        // Act
        var result = service.UpdateStatus("locked", new UpdatePluginStatusRequest { Enabled = false });

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeFalse();
        result.Message.ShouldContain("cannot be disabled");
        result.CurrentStatus.ShouldBe("Active");
    }

    [Fact(DisplayName = "When disable is allowed, UpdateStatus returns Disabled.")]
    public void UpdateStatus_Disable_ReturnsDisabled()
    {
        // Arrange
        var repository = new Mock<IUpdatePluginStatusRepository>();
        repository.Setup(r => r.FindPlugin("sample")).Returns(Plugin(canDisable: true));
        var service = new UpdatePluginStatusService(repository.Object);

        // Act
        var result = service.UpdateStatus("sample", new UpdatePluginStatusRequest { Enabled = false });

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeTrue();
        result.CurrentStatus.ShouldBe("Disabled");
    }

    [Fact(DisplayName = "When the plugin is enabled, UpdateStatus returns Active.")]
    public void UpdateStatus_Enable_ReturnsActive()
    {
        // Arrange
        var repository = new Mock<IUpdatePluginStatusRepository>();
        repository.Setup(r => r.FindPlugin("sample")).Returns(Plugin(canDisable: false));
        var service = new UpdatePluginStatusService(repository.Object);

        // Act
        var result = service.UpdateStatus("sample", new UpdatePluginStatusRequest { Enabled = true });

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeTrue();
        result.CurrentStatus.ShouldBe("Active");
    }

    private static IPlugin Plugin(bool canDisable)
    {
        var plugin = new Mock<IPlugin>();
        plugin.Setup(p => p.Metadata).Returns(new PluginMetadata
        {
            Lifecycle = new PluginLifecycle { CanDisable = canDisable }
        });
        return plugin.Object;
    }
}
