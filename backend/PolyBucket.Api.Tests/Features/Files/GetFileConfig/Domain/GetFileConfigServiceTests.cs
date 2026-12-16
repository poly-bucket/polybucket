using Moq;
using PolyBucket.Api.Features.Files.GetFileConfig.Domain;
using PolyBucket.Api.Features.Files.GetFileConfig.Http;
using PolyBucket.Api.Features.Files.GetFileConfig.Repository;
using PolyBucket.Api.Features.Models.UploadValidation.Domain;
using PolyBucket.Storage;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetFileConfig.Domain;

public class GetFileConfigServiceTests
{
    [Fact(DisplayName = "When site upload limits differ from per-type maxima, file config uses site limits.")]
    public async Task GetFileConfigAsync_UsesSiteLimitsFromProvider()
    {
        // Arrange
        var repository = new Mock<IGetFileConfigRepository>();
        repository
            .Setup(r => r.GetEnabledFileTypesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FileTypeConfig>
            {
                new()
                {
                    Extension = ".stl",
                    Category = "3D",
                    MaxFileSizeBytes = 500 * 1024 * 1024,
                    MaxPerUpload = 50
                }
            });
        repository
            .Setup(r => r.GetEffectiveStorageSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EffectiveStorageSettings { IsConfigured = true, Provider = "local" });

        var limitsProvider = new Mock<IModelUploadLimitsProvider>();
        limitsProvider
            .Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelUploadLimitsSnapshot
            {
                SiteMaxFileSizeBytes = 25 * 1024 * 1024,
                MaxFilesPerUpload = 3
            });

        var service = new GetFileConfigService(repository.Object, limitsProvider.Object);

        // Act
        var result = await service.GetFileConfigAsync(CancellationToken.None);

        // Assert
        result.MaxTotalFileSize.ShouldBe(25 * 1024 * 1024);
        result.MaxFilesPerUpload.ShouldBe(3);
    }

    [Fact(DisplayName = "When storage is not configured, file config reports the provider as unconfigured.")]
    public async Task GetFileConfigAsync_WhenStorageIsUnconfigured_ReportsUnconfigured()
    {
        // Arrange
        var service = CreateService(
            [],
            new EffectiveStorageSettings { IsConfigured = false, Provider = "silo" },
            new ModelUploadLimitsSnapshot { SiteMaxFileSizeBytes = 10, MaxFilesPerUpload = 1 });

        // Act
        var result = await service.GetFileConfigAsync(CancellationToken.None);

        // Assert
        result.StorageProvider.ShouldBe("unconfigured");
    }

    [Fact(DisplayName = "When file types span categories, file config groups them and sorts each group by priority.")]
    public async Task GetFileConfigAsync_GroupsByCategoryAndSortsByPriority()
    {
        // Arrange
        var types = new List<FileTypeConfig>
        {
            new() { Extension = ".obj", Category = "3D", Priority = 2 },
            new() { Extension = ".stl", Category = "3D", Priority = 1 },
            new() { Extension = ".png", Category = "Image", Priority = 1 }
        };
        var service = CreateService(
            types,
            new EffectiveStorageSettings { IsConfigured = true, Provider = "local" },
            new ModelUploadLimitsSnapshot { SiteMaxFileSizeBytes = 10, MaxFilesPerUpload = 1 });

        // Act
        var result = await service.GetFileConfigAsync(CancellationToken.None);

        // Assert
        result.SupportedExtensions.ShouldBe([".obj", ".stl", ".png"]);
        result.FileTypes["3D"].Select(type => type.Extension).ShouldBe([".stl", ".obj"]);
        result.FileTypes["Image"].Select(type => type.Extension).ShouldBe([".png"]);
        result.StorageProvider.ShouldBe("local");
    }

    [Fact(DisplayName = "When no file types are enabled, file config still returns the site upload limits.")]
    public async Task GetFileConfigAsync_WhenNoFileTypes_ReturnsSiteLimits()
    {
        // Arrange
        var service = CreateService(
            [],
            new EffectiveStorageSettings { IsConfigured = true, Provider = "silo" },
            new ModelUploadLimitsSnapshot { SiteMaxFileSizeBytes = 42, MaxFilesPerUpload = 7 });

        // Act
        var result = await service.GetFileConfigAsync(CancellationToken.None);

        // Assert
        result.SupportedExtensions.ShouldBeEmpty();
        result.FileTypes.ShouldBeEmpty();
        result.MaxTotalFileSize.ShouldBe(42);
        result.MaxFilesPerUpload.ShouldBe(7);
        result.StorageProvider.ShouldBe("silo");
    }

    private static GetFileConfigService CreateService(
        List<FileTypeConfig> fileTypes,
        EffectiveStorageSettings storage,
        ModelUploadLimitsSnapshot limits)
    {
        var repository = new Mock<IGetFileConfigRepository>();
        repository
            .Setup(item => item.GetEnabledFileTypesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileTypes);
        repository
            .Setup(item => item.GetEffectiveStorageSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(storage);

        var limitsProvider = new Mock<IModelUploadLimitsProvider>();
        limitsProvider
            .Setup(item => item.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(limits);

        return new GetFileConfigService(repository.Object, limitsProvider.Object);
    }
}