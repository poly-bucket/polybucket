using Moq;
using PolyBucket.Api.Features.Federation.CreateFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.CreateFederatedInstance.Http;
using PolyBucket.Api.Features.Federation.CreateFederatedInstance.Repository;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.CreateFederatedInstance;

public class CreateFederatedInstanceServiceTests
{
    [Fact(DisplayName = "Create returns a validation error when the name is blank.")]
    public async Task Create_BlankName_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService(out _);

        // Act
        var result = await service.CreateAsync(Command(" ", "https://peer.example.com", Guid.NewGuid()));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.ValidationError);
        result.ErrorMessage.ShouldBe("Instance name is required");
    }

    [Fact(DisplayName = "Create returns a validation error when the base URL is blank.")]
    public async Task Create_BlankUrl_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService(out _);

        // Act
        var result = await service.CreateAsync(Command("Peer", " ", Guid.NewGuid()));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.ValidationError);
        result.ErrorMessage.ShouldBe("Instance base URL is required");
    }

    [Fact(DisplayName = "Create returns a validation error when the base URL is not absolute.")]
    public async Task Create_RelativeUrl_ReturnsValidationError()
    {
        // Arrange
        var service = CreateService(out _);

        // Act
        var result = await service.CreateAsync(Command("Peer", "peer.example.com", Guid.NewGuid()));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.ValidationError);
        result.ErrorMessage.ShouldBe("Invalid base URL format");
    }

    [Theory(DisplayName = "Create returns a validation error when the base URL is not allowed.")]
    [InlineData("http://peer.example.com")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://10.0.0.8")]
    [InlineData("https://169.254.169.254")]
    [InlineData("https://localhost")]
    [InlineData("https://[::1]")]
    public async Task Create_DisallowedUrl_ReturnsValidationError(string baseUrl)
    {
        // Arrange
        var service = CreateService(out var repository);

        // Act
        var result = await service.CreateAsync(Command("Peer", baseUrl, Guid.NewGuid()));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.ValidationError);
        result.ErrorMessage.ShouldBe("Instance base URL is not allowed");
        repository.Verify(r => r.AddAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Create accepts a private HTTPS URL when private peer URLs are allowed.")]
    public async Task Create_PrivateUrlAllowedByPolicy_StoresInstance()
    {
        // Arrange
        var service = CreateService(out var repository, new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy(allowPrivateHosts: true));

        // Act
        var result = await service.CreateAsync(Command("Peer", "https://10.0.0.8", Guid.NewGuid()));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.Created);
        repository.Verify(r => r.AddAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Create returns unauthorized when the user id is empty.")]
    public async Task Create_EmptyUser_ReturnsUnauthorized()
    {
        // Arrange
        var service = CreateService(out _);

        // Act
        var result = await service.CreateAsync(Command("Peer", "https://peer.example.com", Guid.Empty));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.Unauthorized);
        result.ErrorMessage.ShouldBe("User is not authenticated");
    }

    [Fact(DisplayName = "Create stores a pending instance, trims the base URL, and defaults IsEnabled to true.")]
    public async Task Create_Valid_StoresPendingInstance()
    {
        // Arrange
        var userId = Guid.NewGuid();
        FederatedInstance? stored = null;
        var service = CreateService(out var repository);
        repository.Setup(r => r.AddAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()))
            .Callback<FederatedInstance, CancellationToken>((instance, _) => stored = instance)
            .ReturnsAsync((FederatedInstance instance, CancellationToken _) => instance);

        // Act
        var result = await service.CreateAsync(Command("Peer", "https://peer.example.com/", userId, isEnabled: null));

        // Assert
        result.Outcome.ShouldBe(CreateFederatedInstanceOutcome.Created);
        stored.ShouldNotBeNull();
        stored!.Status.ShouldBe(FederationStatus.Pending);
        stored.BaseUrl.ShouldBe("https://peer.example.com");
        stored.IsEnabled.ShouldBeTrue();
        stored.CreatedById.ShouldBe(userId);
        result.Response!.Status.ShouldBe(FederationStatus.Pending.ToString());
        result.Response.BaseUrl.ShouldBe("https://peer.example.com");
    }

    private static CreateFederatedInstanceService CreateService(
        out Mock<ICreateFederatedInstanceRepository> repository,
        PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy? policy = null)
    {
        repository = new Mock<ICreateFederatedInstanceRepository>();
        repository.Setup(r => r.AddAsync(It.IsAny<FederatedInstance>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FederatedInstance instance, CancellationToken _) => instance);
        return new CreateFederatedInstanceService(
            repository.Object,
            policy ?? new PolyBucket.Api.Features.Federation.Services.FederationRemoteUrlPolicy());
    }

    private static CreateFederatedInstanceCommand Command(string name, string baseUrl, Guid? userId, bool? isEnabled = true) =>
        new()
        {
            UserId = userId,
            Request = new CreateFederatedInstanceRequest
            {
                Name = name,
                BaseUrl = baseUrl,
                IsEnabled = isEnabled
            }
        };
}
