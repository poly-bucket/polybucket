using System.Security.Claims;
using Moq;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.Domain;

public class ModelFileAccessEvaluatorTests
{
    private readonly Mock<IPermissionService> _permissionService = new();
    private readonly Mock<ISiteModelDownloadPolicy> _downloadPolicy = new();
    private readonly ModelFileAccessEvaluator _evaluator;

    public ModelFileAccessEvaluatorTests()
    {
        _evaluator = new ModelFileAccessEvaluator(_permissionService.Object, _downloadPolicy.Object);
    }

  private static Model PublicModel() => new()
    {
        Id = Guid.NewGuid(),
        Privacy = PrivacySettings.Public,
        AuthorId = Guid.NewGuid()
    };

    [Fact(DisplayName = "When downloads are disabled, CanDownloadModelAsync returns Disabled.")]
    public async Task CanDownload_WhenDownloadsDisabled_ReturnsDisabled()
    {
        // Arrange
        _downloadPolicy.Setup(p => p.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var result = await _evaluator.CanDownloadModelAsync(PublicModel(), new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Disabled);
    }

    [Fact(DisplayName = "When anonymous downloads are off, unauthenticated CanDownloadModelAsync returns SignInRequired.")]
    public async Task CanDownload_AnonymousDisallowed_ReturnsSignInRequired()
    {
        // Arrange
        _downloadPolicy.Setup(p => p.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _downloadPolicy.Setup(p => p.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var result = await _evaluator.CanDownloadModelAsync(
            PublicModel(),
            new ClaimsPrincipal(new ClaimsIdentity()),
            CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.SignInRequired);
    }

    [Theory(DisplayName = "When anonymous downloads are on, public and unlisted models allow anonymous download.")]
    [InlineData(PrivacySettings.Public)]
    [InlineData(PrivacySettings.Unlisted)]
    public async Task CanDownload_AnonymousAllowed_PublicOrUnlisted(PrivacySettings privacy)
    {
        // Arrange
        _downloadPolicy.Setup(p => p.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _downloadPolicy.Setup(p => p.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var model = PublicModel();
        model.Privacy = privacy;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(
            model,
            new ClaimsPrincipal(new ClaimsIdentity()),
            CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Allowed);
    }

    [Fact(DisplayName = "When anonymous downloads are on, private models return Forbidden for anonymous callers.")]
    public async Task CanDownload_Anonymous_PrivateModel_ReturnsForbidden()
    {
        // Arrange
        _downloadPolicy.Setup(p => p.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _downloadPolicy.Setup(p => p.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(
            model,
            new ClaimsPrincipal(new ClaimsIdentity()),
            CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Forbidden);
    }

    [Fact(DisplayName = "When the caller is authenticated, a public model is allowed.")]
    public async Task CanDownload_Authenticated_PublicModel_ReturnsAllowed()
    {
        // Arrange
        AllowDownloads();
        var userId = Guid.NewGuid();

        // Act
        var result = await _evaluator.CanDownloadModelAsync(PublicModel(), Authenticated(userId), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Allowed);
    }

    [Fact(DisplayName = "When the caller is the author, a private model is allowed.")]
    public async Task CanDownload_Author_PrivateModel_ReturnsAllowed()
    {
        // Arrange
        AllowDownloads();
        var authorId = Guid.NewGuid();
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;
        model.AuthorId = authorId;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, Authenticated(authorId), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Allowed);
    }

    [Fact(DisplayName = "When the caller is an admin, a private model is allowed.")]
    public async Task CanDownload_Admin_PrivateModel_ReturnsAllowed()
    {
        // Arrange
        AllowDownloads();
        var userId = Guid.NewGuid();
        _permissionService.Setup(service => service.IsAdminAsync(userId)).ReturnsAsync(true);
        _permissionService.Setup(service => service.GetUserRoleAsync(userId)).ReturnsAsync(new Role { Name = "User" });
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, Authenticated(userId), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Allowed);
    }

    [Fact(DisplayName = "When the caller is a moderator, a private model is allowed.")]
    public async Task CanDownload_Moderator_PrivateModel_ReturnsAllowed()
    {
        // Arrange
        AllowDownloads();
        var userId = Guid.NewGuid();
        _permissionService.Setup(service => service.IsAdminAsync(userId)).ReturnsAsync(false);
        _permissionService.Setup(service => service.GetUserRoleAsync(userId)).ReturnsAsync(new Role { Name = "moderator" });
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, Authenticated(userId), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Allowed);
    }

    [Fact(DisplayName = "When another user requests a private model, CanDownloadModelAsync returns Forbidden.")]
    public async Task CanDownload_OtherUser_PrivateModel_ReturnsForbidden()
    {
        // Arrange
        AllowDownloads();
        var userId = Guid.NewGuid();
        DenyStaff(userId);
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, Authenticated(userId), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Forbidden);
    }

    [Fact(DisplayName = "When a non-owner requests an unlisted model, CanDownloadModelAsync returns Allowed.")]
    public async Task CanDownload_OtherUser_UnlistedModel_ReturnsAllowed()
    {
        // Arrange
        AllowDownloads();
        var userId = Guid.NewGuid();
        DenyStaff(userId);
        var model = PublicModel();
        model.Privacy = PrivacySettings.Unlisted;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, Authenticated(userId), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Allowed);
    }

    [Theory(DisplayName = "When the user id is missing or not a GUID, a private model is forbidden.")]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    public async Task CanDownload_InvalidUserId_PrivateModel_ReturnsForbidden(string? userId)
    {
        // Arrange
        AllowDownloads();
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;
        var claims = new List<Claim>();
        if (userId != null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, principal, CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Forbidden);
        _permissionService.Verify(service => service.IsAdminAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When downloads are disabled, CanDownloadModelAsync returns Disabled before the privacy check.")]
    public async Task CanDownload_WhenDownloadsDisabled_PrivateModel_DoesNotCheckRole()
    {
        // Arrange
        _downloadPolicy.Setup(policy => policy.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var model = PublicModel();
        model.Privacy = PrivacySettings.Private;

        // Act
        var result = await _evaluator.CanDownloadModelAsync(model, Authenticated(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.ShouldBe(ModelDownloadAccessResult.Disabled);
        _permissionService.Verify(service => service.IsAdminAsync(It.IsAny<Guid>()), Times.Never);
    }

    private void AllowDownloads()
    {
        _downloadPolicy.Setup(policy => policy.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private void DenyStaff(Guid userId)
    {
        _permissionService.Setup(service => service.IsAdminAsync(userId)).ReturnsAsync(false);
        _permissionService.Setup(service => service.GetUserRoleAsync(userId)).ReturnsAsync(new Role { Name = "User" });
    }

    private static ClaimsPrincipal Authenticated(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}