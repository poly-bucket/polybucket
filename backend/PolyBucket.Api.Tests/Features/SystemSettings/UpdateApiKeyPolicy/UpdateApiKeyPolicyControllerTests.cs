using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateApiKeyPolicy;

public class UpdateApiKeyPolicyControllerTests
{
    private readonly Mock<IUpdateApiKeyPolicyService> _service = new();

    [Fact(DisplayName = "When the service rejects the policy, UpdateApiKeyPolicy returns BadRequest.")]
    public async Task UpdateApiKeyPolicy_Invalid_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.UpdateAsync(It.IsAny<ApiKeyPolicyDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UpdateApiKeyPolicyResult(UpdateApiKeyPolicyResultKind.Invalid, "bad"));
        var controller = new UpdateApiKeyPolicyController(_service.Object);
        var request = new UpdateApiKeyPolicyRequestDto
        {
            CreationAudience = ApiKeyCreationAudience.AllUsers,
            Ceilings = new Dictionary<string, ApiKeyRoleCeilingDto>()
        };

        // Act
        var result = await controller.UpdateApiKeyPolicy(request, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }
}