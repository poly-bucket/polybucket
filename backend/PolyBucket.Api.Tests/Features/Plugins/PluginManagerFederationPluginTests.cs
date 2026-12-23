using PolyBucket.Api.Common.Plugins;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Plugins;

public class PluginManagerFederationPluginTests
{
    [Fact(DisplayName = "After initialization, PluginManager does not load a default federation plugin.")]
    public async Task InitializeAsync_DoesNotLoadDefaultFederationPlugin()
    {
        // Arrange
        var pluginsPath = Path.Combine(Path.GetTempPath(), "polybucket-plugin-tests", Guid.NewGuid().ToString("N"));
        var manager = new PluginManager(pluginsPath);

        // Act
        await manager.InitializeAsync();
        var loadedIds = manager.GetLoadedPlugins().Select(plugin => plugin.Id).ToList();

        // Assert
        loadedIds.ShouldNotContain("default-federation-plugin");
        loadedIds.Any(id => id.Contains("federation-plugin", StringComparison.OrdinalIgnoreCase)).ShouldBeFalse();
    }
}