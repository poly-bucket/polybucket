using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Api.Features.Models.RecordModelView.Domain;
using PolyBucket.Api.Features.Models.RecordModelView.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.RecordModelView;

public class RecordModelViewServiceTests
{
    private readonly Mock<IRecordModelViewRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissionService = new();
    private readonly Mock<ISiteModelAdvancedPolicy> _advancedPolicy = new();
    private readonly RecordModelViewService _service;
    private static readonly string ViewerKey = "u:00000000-0000-0000-0000-000000000001";

    public RecordModelViewServiceTests()
    {
        _advancedPolicy
            .Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelAnalytics = true });
        _service = new RecordModelViewService(
            _repository.Object,
            _permissionService.Object,
            _advancedPolicy.Object,
            TimeProvider.System);
    }

    [Fact(DisplayName = "When the model does not exist, RecordViewAsync returns NotFound.")]
    public async Task RecordView_MissingModel_ReturnsNotFound()
    {
        var modelId = Guid.NewGuid();
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Model?)null);

        var outcome = await _service.RecordViewAsync(
            modelId,
            new ClaimsPrincipal(),
            ViewerKey,
            CancellationToken.None);

        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.NotFound);
    }

    [Fact(DisplayName = "When the viewer is the model author, the view is not counted.")]
    public async Task RecordView_Owner_ReturnsOkWithoutCounting()
    {
        var modelId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, authorId, views: 5);
        var user = CreateUser(authorId);

        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);

        var outcome = await _service.RecordViewAsync(modelId, user, $"u:{authorId}", CancellationToken.None);

        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Ok);
        outcome.Views.ShouldBe(5);
        outcome.Counted.ShouldBeFalse();
        _repository.Verify(
            r => r.TryRecordViewAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When an anonymous user views a private model, RecordViewAsync returns Forbid.")]
    public async Task RecordView_PrivateModelAnonymous_ReturnsForbid()
    {
        var modelId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 0);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;

        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);

        var outcome = await _service.RecordViewAsync(
            modelId,
            new ClaimsPrincipal(),
            "a:abc",
            CancellationToken.None);

        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Forbid);
    }

    [Fact(DisplayName = "When a viewer is allowed and dedup passes, the repository records the view.")]
    public async Task RecordView_AllowedViewer_RecordsView()
    {
        var modelId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 2);
        var user = CreateUser(viewerId);

        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        _repository.Setup(r => r.TryRecordViewAsync(
                modelId,
                $"u:{viewerId}",
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((3, true));

        var outcome = await _service.RecordViewAsync(modelId, user, $"u:{viewerId}", CancellationToken.None);

        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Ok);
        outcome.Views.ShouldBe(3);
        outcome.Counted.ShouldBeTrue();
    }

    [Fact(DisplayName = "When dedup suppresses the view, RecordViewAsync returns counted false.")]
    public async Task RecordView_DedupSuppressed_ReturnsNotCounted()
    {
        var modelId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 10);
        var user = CreateUser(viewerId);

        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        _repository.Setup(r => r.TryRecordViewAsync(
                modelId,
                $"u:{viewerId}",
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((10, false));

        var outcome = await _service.RecordViewAsync(modelId, user, $"u:{viewerId}", CancellationToken.None);

        outcome.Counted.ShouldBeFalse();
        outcome.Views.ShouldBe(10);
    }

    [Fact(DisplayName = "When analytics are disabled, RecordViewAsync does not write dedup records.")]
    public async Task RecordView_AnalyticsDisabled_ReturnsNotCounted()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 5);
        var user = CreateUser(viewerId);
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        _advancedPolicy
            .Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelAnalytics = false });

        // Act
        var outcome = await _service.RecordViewAsync(modelId, user, $"u:{viewerId}", CancellationToken.None);

        // Assert
        outcome.Counted.ShouldBeFalse();
        outcome.Views.ShouldBe(5);
        _repository.Verify(
            r => r.TryRecordViewAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When an anonymous user views an unlisted model, RecordViewAsync returns Forbid.")]
    public async Task RecordView_UnlistedAnonymous_ReturnsForbid()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 0);
        model.Privacy = PrivacySettings.Unlisted;
        model.IsPublic = false;
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var outcome = await _service.RecordViewAsync(modelId, new ClaimsPrincipal(), "a:anon", CancellationToken.None);

        // Assert
        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Forbid);
    }

    [Fact(DisplayName = "When a signed-in stranger views an unlisted model, the view is counted.")]
    public async Task RecordView_UnlistedStranger_CountsView()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 1);
        model.Privacy = PrivacySettings.Unlisted;
        model.IsPublic = false;
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        _repository.Setup(r => r.TryRecordViewAsync(modelId, $"u:{viewerId}", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((2, true));
        _permissionService.Setup(p => p.IsAdminAsync(viewerId)).ReturnsAsync(false);
        _permissionService.Setup(p => p.GetUserRoleAsync(viewerId)).ReturnsAsync((Role?)null);

        // Act
        var outcome = await _service.RecordViewAsync(modelId, CreateUser(viewerId), $"u:{viewerId}", CancellationToken.None);

        // Assert
        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Ok);
        outcome.Counted.ShouldBeTrue();
        outcome.Views.ShouldBe(2);
    }

    [Fact(DisplayName = "When a stranger views a private model, RecordViewAsync returns Forbid.")]
    public async Task RecordView_PrivateStranger_ReturnsForbid()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 0);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        _permissionService.Setup(p => p.IsAdminAsync(viewerId)).ReturnsAsync(false);
        _permissionService.Setup(p => p.GetUserRoleAsync(viewerId)).ReturnsAsync((Role?)null);

        // Act
        var outcome = await _service.RecordViewAsync(modelId, CreateUser(viewerId), $"u:{viewerId}", CancellationToken.None);

        // Assert
        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Forbid);
        _repository.Verify(
            r => r.TryRecordViewAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When an admin views a private model, the view is counted.")]
    public async Task RecordView_PrivateAdmin_CountsView()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 4);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        _permissionService.Setup(p => p.IsAdminAsync(adminId)).ReturnsAsync(true);
        _permissionService.Setup(p => p.GetUserRoleAsync(adminId)).ReturnsAsync((Role?)null);
        _repository.Setup(r => r.TryRecordViewAsync(modelId, $"u:{adminId}", It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((5, true));

        // Act
        var outcome = await _service.RecordViewAsync(modelId, CreateUser(adminId), $"u:{adminId}", CancellationToken.None);

        // Assert
        outcome.Counted.ShouldBeTrue();
        outcome.Views.ShouldBe(5);
    }

    [Fact(DisplayName = "When a public model is not marked public, an anonymous view is forbidden.")]
    public async Task RecordView_PublicFlagFalse_AnonymousReturnsForbid()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var model = CreatePublicModel(modelId, Guid.NewGuid(), views: 0);
        model.IsPublic = false;
        _repository.Setup(r => r.GetModelForViewAsync(modelId, It.IsAny<CancellationToken>())).ReturnsAsync(model);

        // Act
        var outcome = await _service.RecordViewAsync(modelId, new ClaimsPrincipal(), "a:anon", CancellationToken.None);

        // Assert
        outcome.Kind.ShouldBe(RecordModelViewOutcomeKind.Forbid);
    }

    private static Model CreatePublicModel(Guid modelId, Guid authorId, int views)
    {
        return new Model
        {
            Id = modelId,
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = true,
            Views = views,
            Name = "Test"
        };
    }

    private static ClaimsPrincipal CreateUser(Guid userId)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        }, "test");
        return new ClaimsPrincipal(identity);
    }
}
