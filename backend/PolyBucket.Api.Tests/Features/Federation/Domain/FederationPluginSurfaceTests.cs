using System.Linq;
using System.Reflection;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Domain;

public class FederationPluginSurfaceTests
{
    [Fact(DisplayName = "The API assembly does not define IFederationPlugin or DefaultFederationPlugin.")]
    public void ApiAssembly_DoesNotExposeFederationPluginTypes()
    {
        // Arrange
        var assembly = typeof(GetCatalogController).Assembly;

        // Act
        var typeNames = assembly.GetTypes().Select(type => type.Name).ToList();

        // Assert
        typeNames.ShouldNotContain("IFederationPlugin");
        typeNames.ShouldNotContain("DefaultFederationPlugin");
    }

    [Fact(DisplayName = "The API assembly does not embed cs.advanced source resources.")]
    public void ApiAssembly_DoesNotEmbedCsAdvancedResources()
    {
        // Arrange
        var assembly = typeof(GetCatalogController).Assembly;

        // Act
        var advancedResources = assembly
            .GetManifestResourceNames()
            .Where(name => name.Contains("cs.advanced", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Assert
        advancedResources.ShouldBeEmpty();
    }
}