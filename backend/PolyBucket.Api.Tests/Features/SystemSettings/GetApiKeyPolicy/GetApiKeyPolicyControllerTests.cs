using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Domain;
using PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetApiKeyPolicy;

public class GetApiKeyPolicyControllerTests
{
    private readonly Mock<IGetApiKeyPolicyService> _service = new();

    [Fact(DisplayName = "When policy exists, GetApiKeyPolicy returns Ok with defaults.")]
    public async Task GetApiKeyPolicy_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyPolicyDefaults.Create());
        var controller = new GetApiKeyPolicyController(_service.Object);

        // Act
        var result = await controller.GetApiKeyPolicy(CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<ApiKeyPolicyResponseDto>();
    }
}