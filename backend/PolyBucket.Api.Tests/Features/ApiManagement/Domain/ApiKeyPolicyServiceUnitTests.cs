using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.Domain;

public class ApiKeyPolicyServiceUnitTests
{
    [Fact(DisplayName = "When write scope exceeds read ceiling, validation fails.")]
    public void ValidateScopesForCreate_WriteOnReadCeiling_Fails()
    {
        // Arrange
        var service = CreateService();
        var policy = ApiKeyPolicyDefaults.Create();
        policy.Ceilings[nameof(ApiKeyOwnerRoleTier.User)].MaxAuthLevel = ApiKeyAuthLevel.Read;

        // Act
        var result = service.ValidateScopesForCreate(policy, ApiKeyOwnerRoleTier.User, ["models.write"]);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldNotBeNullOrEmpty();
    }

    [Fact(DisplayName = "When policy tightens, effective scopes drop removed ids.")]
    public void GetEffectiveScopes_TighterCeiling_Filters()
    {
        // Arrange
        var service = CreateService();
        var policy = ApiKeyPolicyDefaults.Create();
        policy.Ceilings[nameof(ApiKeyOwnerRoleTier.User)].Scopes = ["models.download"];

        // Act
        var effective = service.GetEffectiveScopes(policy, ApiKeyOwnerRoleTier.User, ["catalog.read", "models.download"]);

        // Assert
        effective.ShouldBe(["models.download"]);
    }

    private static ApiKeyPolicyService CreateService()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var permissionService = new Mock<IPermissionService>();
        return new ApiKeyPolicyService(context, permissionService.Object);
    }
}