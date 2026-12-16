using Moq;
using PolyBucket.Api.Features.Plugins.UpdateMarketplaceBaseUrl.Domain;
using PolyBucket.Api.Features.Plugins.UpdateMarketplaceBaseUrl.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdateMarketplaceBaseUrl;

public class UpdateMarketplaceBaseUrlServiceTests
{
    [Fact(DisplayName = "When the base URL is relative, ValidateAndNormalize rejects it.")]
    public void Validate_RelativeUrl_ReturnsInvalid()
    {
        // Arrange
        var service = new UpdateMarketplaceBaseUrlService(new Mock<IUpdateMarketplaceBaseUrlRepository>().Object);

        // Act
        var result = service.ValidateAndNormalize("/marketplace");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain("absolute URL");
    }

    [Fact(DisplayName = "When the base URL is not http or https, ValidateAndNormalize rejects it.")]
    public void Validate_FtpUrl_ReturnsInvalid()
    {
        // Arrange
        var service = new UpdateMarketplaceBaseUrlService(new Mock<IUpdateMarketplaceBaseUrlRepository>().Object);

        // Act
        var result = service.ValidateAndNormalize("ftp://files.example.com");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain("http or https");
    }

    [Theory(DisplayName = "When the base URL is http or https, ValidateAndNormalize keeps the origin only.")]
    [InlineData("https://market.example.com/catalog", "https://market.example.com")]
    [InlineData("http://localhost:5001/api/", "http://localhost:5001")]
    public void Validate_HttpUrl_ReturnsOrigin(string input, string expected)
    {
        // Arrange
        var service = new UpdateMarketplaceBaseUrlService(new Mock<IUpdateMarketplaceBaseUrlRepository>().Object);

        // Act
        var result = service.ValidateAndNormalize(input);

        // Assert
        result.IsValid.ShouldBeTrue();
        result.NormalizedBaseUrl.ShouldBe(expected);
    }
}
