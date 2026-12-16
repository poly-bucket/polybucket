using Moq;
using PolyBucket.Api.Common.Plugins;
using PolyBucket.Api.Features.Plugins.GetPluginHooks.Domain;
using PolyBucket.Api.Features.Plugins.GetPluginHooks.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetPluginHooks;

public class GetPluginHooksServiceTests
{
    [Fact(DisplayName = "When a plugin has no frontend components, GetHooks skips that plugin.")]
    public void GetHooks_NullComponents_ReturnsEmpty()
    {
        // Arrange
        var plugin = new Mock<IPlugin>();
        plugin.Setup(p => p.Id).Returns("bare");
        plugin.Setup(p => p.FrontendComponents).Returns((IEnumerable<PluginComponent>)null!);
        var repository = new Mock<IGetPluginHooksRepository>();
        repository.Setup(r => r.GetLoadedPlugins()).Returns(new List<IPlugin> { plugin.Object });
        var service = new GetPluginHooksService(repository.Object);

        // Act
        var result = service.GetHooks();

        // Assert
        result.TotalHooks.ShouldBe(0);
        result.TotalExtensionPoints.ShouldBe(0);
        result.ExtensionPoints.ShouldBeEmpty();
    }
}
