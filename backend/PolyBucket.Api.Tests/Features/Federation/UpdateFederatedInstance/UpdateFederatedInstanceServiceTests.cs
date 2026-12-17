using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.UpdateFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.UpdateFederatedInstance.Http;
using PolyBucket.Api.Features.Federation.UpdateFederatedInstance.Repository;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.UpdateFederatedInstance;

public class UpdateFederatedInstanceServiceTests
{
    [Fact(DisplayName = "Update returns 404 when the instance does not exist.")]
    public async Task Update_Missing_ReturnsNotFound()
    {
        // Arrange
        var repository = Repository(null);
        var service = new UpdateFederatedInstanceService(repository.Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(Guid.NewGuid(), new UpdateFederatedInstanceRequest { Name = "Next" });

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
        repository.Verify(r => r.UpdateFederatedInstanceAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Update returns 400 when the base URL is not absolute.")]
    public async Task Update_BadUrl_ReturnsBadRequest()
    {
        // Arrange
        var existing = Instance();
        var repository = Repository(existing);
        var service = new UpdateFederatedInstanceService(repository.Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { BaseUrl = "peer.example.com" });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Invalid base URL format");
    }

    [Theory(DisplayName = "Update returns 400 and keeps the stored URL when the base URL is not allowed.")]
    [InlineData("http://peer.example.com")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://192.168.1.20")]
    [InlineData("https://169.254.169.254")]
    [InlineData("https://localhost")]
    [InlineData("https://[::1]")]
    public async Task Update_DisallowedUrl_ReturnsBadRequest(string baseUrl)
    {
        // Arrange
        var existing = Instance();
        var repository = Repository(existing);
        var service = new UpdateFederatedInstanceService(repository.Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { BaseUrl = baseUrl });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Instance base URL is not allowed");
        existing.BaseUrl.ShouldBe("https://peer.example.com");
        repository.Verify(r => r.UpdateFederatedInstanceAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Update accepts a private HTTPS URL when private peer URLs are allowed.")]
    public async Task Update_PrivateUrlAllowedByPolicy_UpdatesBaseUrl()
    {
        // Arrange
        var existing = Instance();
        var repository = Repository(existing);
        var service = new UpdateFederatedInstanceService(
            repository.Object,
            Accessor(Guid.NewGuid()),
            new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy(allowPrivateHosts: true));

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { BaseUrl = "https://192.168.1.20/" });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        existing.BaseUrl.ShouldBe("https://192.168.1.20");
    }

    [Fact(DisplayName = "Update returns 400 when the sync mode is unknown.")]
    public async Task Update_BadSyncMode_ReturnsBadRequest()
    {
        // Arrange
        var existing = Instance();
        var service = new UpdateFederatedInstanceService(Repository(existing).Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { SyncMode = "Nope" });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Invalid sync mode");
    }

    [Fact(DisplayName = "Update returns 400 when the sync interval is unknown.")]
    public async Task Update_BadSyncInterval_ReturnsBadRequest()
    {
        // Arrange
        var existing = Instance();
        var service = new UpdateFederatedInstanceService(Repository(existing).Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { SyncInterval = "Hourly" });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Invalid sync interval");
    }

    [Fact(DisplayName = "Update clears the sync interval when the value is blank.")]
    public async Task Update_BlankInterval_ClearsInterval()
    {
        // Arrange
        var existing = Instance();
        existing.SyncInterval = SyncInterval.Daily;
        var repository = Repository(existing);
        var service = new UpdateFederatedInstanceService(repository.Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { SyncInterval = " " });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        existing.SyncInterval.ShouldBeNull();
    }

    [Fact(DisplayName = "Update keeps omitted fields.")]
    public async Task Update_OmittedFields_StayStored()
    {
        // Arrange
        var existing = Instance();
        existing.Description = "Keep me";
        existing.BaseUrl = "https://peer.example.com";
        var service = new UpdateFederatedInstanceService(Repository(existing).Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { Name = "Renamed" });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<UpdateFederatedInstanceResponse>();
        body.Name.ShouldBe("Renamed");
        body.Description.ShouldBe("Keep me");
        body.BaseUrl.ShouldBe("https://peer.example.com");
    }

    [Fact(DisplayName = "Update returns 401 when the caller has no user id.")]
    public async Task Update_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var existing = Instance();
        var repository = Repository(existing);
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var service = new UpdateFederatedInstanceService(repository.Object, accessor.Object, new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { Name = "Renamed" });

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        repository.Verify(r => r.UpdateFederatedInstanceAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Update sets NextSyncAt when the sync mode becomes Automatic.")]
    public async Task Update_Automatic_SetsNextSyncAt()
    {
        // Arrange
        var existing = Instance();
        existing.SyncMode = SyncMode.Manual;
        existing.NextSyncAt = null;
        var service = new UpdateFederatedInstanceService(Repository(existing).Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { SyncMode = "Automatic" });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        existing.SyncMode.ShouldBe(SyncMode.Automatic);
        existing.NextSyncAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "Update clears NextSyncAt when the sync mode becomes Manual.")]
    public async Task Update_Manual_ClearsNextSyncAt()
    {
        // Arrange
        var existing = Instance();
        existing.SyncMode = SyncMode.Automatic;
        existing.NextSyncAt = DateTime.UtcNow.AddDays(1);
        var service = new UpdateFederatedInstanceService(Repository(existing).Object, Accessor(Guid.NewGuid()), new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());

        // Act
        var result = await service.UpdateFederatedInstanceAsync(existing.Id, new UpdateFederatedInstanceRequest { SyncMode = "Manual" });

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        existing.SyncMode.ShouldBe(SyncMode.Manual);
        existing.NextSyncAt.ShouldBeNull();
    }

    private static FederatedInstance Instance() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Peer",
        BaseUrl = "https://peer.example.com",
        Status = FederationStatus.Pending,
        IsEnabled = true,
        Description = "Original"
    };

    private static Mock<IUpdateFederatedInstanceRepository> Repository(FederatedInstance? existing)
    {
        var repository = new Mock<IUpdateFederatedInstanceRepository>();
        repository.Setup(r => r.GetFederatedInstanceAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        repository.Setup(r => r.UpdateFederatedInstanceAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FederatedInstance instance, CancellationToken _) => instance);
        repository.Setup(r => r.GetDefaultSyncIntervalMinutesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(60);
        return repository;
    }

    private static IHttpContextAccessor Accessor(Guid userId)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
                "test"))
        };
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(context);
        return accessor.Object;
    }
}
