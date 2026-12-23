using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Domain;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Repository;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Database.Entities.ApiManagement;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.CreateApiKey.Domain;

public class CreateApiKeyServiceTests
{
    private readonly Mock<ICreateApiKeyRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissionService = new();
    private readonly Mock<IApiKeyPolicyService> _policyService = new();

    [Fact(DisplayName = "When ExpiresAt is in the past, CreateAsync returns an error.")]
    public async Task CreateAsync_PastExpiresAt_ReturnsError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new CreateApiKeyService(_repository.Object, _permissionService.Object, _policyService.Object);

        // Act
        var result = await service.CreateAsync(
            userId,
            new CreateApiKeyCommand(
                "k",
                null,
                ["catalog.read"],
                DateTime.UtcNow.AddMinutes(-5),
                null,
                null));

        // Assert
        result.Response.ShouldBeNull();
        result.ErrorMessage.ShouldBe("ExpiresAt must be in the future.");
        _repository.Verify(
            r => r.AddAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When ExpiresAt is in the future, CreateAsync persists the key.")]
    public async Task CreateAsync_FutureExpiresAt_Persists()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var policy = ApiKeyPolicyDefaults.Create();
        var future = DateTime.UtcNow.AddDays(30);
        _policyService.Setup(s => s.CanUserCreateKeysAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _policyService.Setup(s => s.GetPolicyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(policy);
        _policyService.Setup(s => s.ResolveOwnerTierAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyOwnerRoleTier.User);
        _policyService
            .Setup(s => s.ValidateScopesForCreate(policy, ApiKeyOwnerRoleTier.User, It.IsAny<string[]>()))
            .Returns(new ApiKeyCreateScopeValidation(true, null, false));
        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, It.IsAny<string>()))
            .ReturnsAsync(true);
        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_RATE_LIMIT_OVERRIDE))
            .ReturnsAsync(false);
        ApiKey? saved = null;
        _repository
            .Setup(r => r.AddAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey key, CancellationToken _) =>
            {
                saved = key;
                return key;
            });
        var service = new CreateApiKeyService(_repository.Object, _permissionService.Object, _policyService.Object);

        // Act
        var result = await service.CreateAsync(
            userId,
            new CreateApiKeyCommand("Agent", null, ["catalog.read"], future, null, null));

        // Assert
        result.Response.ShouldNotBeNull();
        saved.ShouldNotBeNull();
        saved!.ExpiresAt.ShouldBe(future);
    }

    [Fact(DisplayName = "When creation is disabled for the user, CreateAsync returns forbidden.")]
    public async Task CreateAsync_CreationDisabled_ReturnsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _policyService.Setup(s => s.CanUserCreateKeysAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var service = new CreateApiKeyService(_repository.Object, _permissionService.Object, _policyService.Object);

        // Act
        var result = await service.CreateAsync(
            userId,
            new CreateApiKeyCommand("k", null, ["catalog.read"], null, null, null));

        // Assert
        result.IsForbidden.ShouldBeTrue();
        result.ErrorMessage.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When scopes are invalid, CreateAsync returns an error.")]
    public async Task CreateAsync_InvalidScope_ReturnsError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var policy = ApiKeyPolicyDefaults.Create();
        _policyService.Setup(s => s.CanUserCreateKeysAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _policyService.Setup(s => s.GetPolicyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(policy);
        _policyService.Setup(s => s.ResolveOwnerTierAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyOwnerRoleTier.User);
        _policyService
            .Setup(s => s.ValidateScopesForCreate(policy, ApiKeyOwnerRoleTier.User, It.IsAny<string[]>()))
            .Returns(new ApiKeyCreateScopeValidation(false, "bad scope", false));
        var service = new CreateApiKeyService(_repository.Object, _permissionService.Object, _policyService.Object);

        // Act
        var result = await service.CreateAsync(
            userId,
            new CreateApiKeyCommand("k", null, ["models.write"], null, null, null));

        // Assert
        result.Response.ShouldBeNull();
        result.ErrorMessage.ShouldBe("bad scope");
    }

    [Fact(DisplayName = "When scopes are valid, CreateAsync persists scopes and permissions.")]
    public async Task CreateAsync_Valid_Persists()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var policy = ApiKeyPolicyDefaults.Create();
        _policyService.Setup(s => s.CanUserCreateKeysAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _policyService.Setup(s => s.GetPolicyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(policy);
        _policyService.Setup(s => s.ResolveOwnerTierAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyOwnerRoleTier.User);
        _policyService
            .Setup(s => s.ValidateScopesForCreate(policy, ApiKeyOwnerRoleTier.User, It.IsAny<string[]>()))
            .Returns(new ApiKeyCreateScopeValidation(true, null, false));
        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, It.IsAny<string>()))
            .ReturnsAsync(true);
        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_RATE_LIMIT_OVERRIDE))
            .ReturnsAsync(false);
        ApiKey? saved = null;
        _repository
            .Setup(r => r.AddAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey key, CancellationToken _) =>
            {
                saved = key;
                return key;
            });
        var service = new CreateApiKeyService(_repository.Object, _permissionService.Object, _policyService.Object);

        // Act
        var result = await service.CreateAsync(
            userId,
            new CreateApiKeyCommand("Agent", null, ["catalog.read"], null, null, null));

        // Assert
        result.Response.ShouldNotBeNull();
        saved.ShouldNotBeNull();
        saved!.Scopes.ShouldBe(["catalog.read"]);
        saved.Permissions.ShouldContain(PermissionConstants.API_READ_ACCESS);
    }
}