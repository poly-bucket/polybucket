using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Admin.GetAdminModelStatistics.Domain;
using PolyBucket.Api.Features.Admin.GetAdminModelStatistics.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetAdminModelStatistics;

public class GetAdminModelStatisticsServiceTests
{
    [Theory(DisplayName = "When a byte count is formatted, GetAdminModelStatistics uses the matching size unit.")]
    [InlineData(0L, "0 B")]
    [InlineData(512L, "512.00 B")]
    [InlineData(1024L, "1.00 KB")]
    [InlineData(1536L, "1.50 KB")]
    [InlineData(1048576L, "1.00 MB")]
    [InlineData(1073741824L, "1.00 GB")]
    [InlineData(1099511627776L, "1.00 TB")]
    [InlineData(2251799813685248L, "2048.00 TB")]
    public async Task GetAdminModelStatisticsAsync_FileSize_FormatsUnit(long bytes, string formatted)
    {
        // Arrange
        var service = CreateService(new ModelStatisticsData { TotalFileSizeBytes = bytes });

        // Act
        var response = await service.GetAdminModelStatisticsAsync(CancellationToken.None);

        // Assert
        response.TotalFileSizeFormatted.ShouldBe(formatted);
    }

    [Fact(DisplayName = "When there are no files or models, averages stay at zero.")]
    public async Task GetAdminModelStatisticsAsync_EmptyTotals_AveragesAreZero()
    {
        // Arrange
        var service = CreateService(new ModelStatisticsData());

        // Act
        var response = await service.GetAdminModelStatisticsAsync(CancellationToken.None);

        // Assert
        response.AverageFileSizeMB.ShouldBe(0);
        response.AverageFilesPerModel.ShouldBe(0);
        response.TotalFileSizeFormatted.ShouldBe("0 B");
        response.TopUploaders.ShouldBeEmpty();
        response.FileTypeDistribution.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When two files total 3 MiB, the average file size is 1.5 MB.")]
    public async Task GetAdminModelStatisticsAsync_TwoFiles_AverageFileSizeIsOnePointFive()
    {
        // Arrange
        var service = CreateService(new ModelStatisticsData
        {
            TotalFiles = 2,
            TotalFileSizeBytes = 3L * 1024 * 1024
        });

        // Act
        var response = await service.GetAdminModelStatisticsAsync(CancellationToken.None);

        // Assert
        response.AverageFileSizeMB.ShouldBe(1.5);
    }

    [Fact(DisplayName = "When two models have four files, the average files per model is 2.")]
    public async Task GetAdminModelStatisticsAsync_TwoModels_AverageFilesPerModelIsTwo()
    {
        // Arrange
        var service = CreateService(new ModelStatisticsData
        {
            TotalModels = 2,
            TotalFiles = 4
        });

        // Act
        var response = await service.GetAdminModelStatisticsAsync(CancellationToken.None);

        // Assert
        response.AverageFilesPerModel.ShouldBe(2);
    }

    [Fact(DisplayName = "When uploaders and file types are returned, counts and formatted sizes are copied.")]
    public async Task GetAdminModelStatisticsAsync_Distributions_CopiesCountsAndFormatsSizes()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = CreateService(new ModelStatisticsData
        {
            TopUploaders =
            [
                new TopUploaderData
                {
                    UserId = userId,
                    Username = "ada",
                    ModelCount = 3,
                    TotalFileSizeBytes = 1024
                }
            ],
            FileTypeDistribution =
            [
                new FileTypeStatsData
                {
                    FileExtension = ".stl",
                    Count = 2,
                    TotalSizeBytes = 1048576,
                    Percentage = 40
                }
            ]
        });

        // Act
        var response = await service.GetAdminModelStatisticsAsync(CancellationToken.None);

        // Assert
        var uploader = response.TopUploaders.ShouldHaveSingleItem();
        uploader.UserId.ShouldBe(userId);
        uploader.Username.ShouldBe("ada");
        uploader.ModelCount.ShouldBe(3);
        uploader.TotalFileSizeBytes.ShouldBe(1024);
        uploader.TotalFileSizeFormatted.ShouldBe("1.00 KB");

        var fileType = response.FileTypeDistribution.ShouldHaveSingleItem();
        fileType.FileExtension.ShouldBe(".stl");
        fileType.Count.ShouldBe(2);
        fileType.TotalSizeBytes.ShouldBe(1048576);
        fileType.TotalSizeFormatted.ShouldBe("1.00 MB");
        fileType.Percentage.ShouldBe(40);
    }

    [Fact(DisplayName = "When the repository throws, GetAdminModelStatistics throws that exception again.")]
    public async Task GetAdminModelStatisticsAsync_RepositoryThrows_Rethrows()
    {
        // Arrange
        var failure = new InvalidOperationException("db down");
        var repository = new Mock<IGetAdminModelStatisticsRepository>();
        repository.Setup(item => item.GetModelStatisticsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(failure);
        var service = new GetAdminModelStatisticsService(
            repository.Object,
            Mock.Of<ILogger<GetAdminModelStatisticsService>>());

        // Act
        var thrown = await Should.ThrowAsync<InvalidOperationException>(() =>
            service.GetAdminModelStatisticsAsync(CancellationToken.None));

        // Assert
        thrown.ShouldBeSameAs(failure);
    }

    private static GetAdminModelStatisticsService CreateService(ModelStatisticsData data)
    {
        var repository = new Mock<IGetAdminModelStatisticsRepository>();
        repository.Setup(item => item.GetModelStatisticsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(data);
        return new GetAdminModelStatisticsService(
            repository.Object,
            Mock.Of<ILogger<GetAdminModelStatisticsService>>());
    }
}
