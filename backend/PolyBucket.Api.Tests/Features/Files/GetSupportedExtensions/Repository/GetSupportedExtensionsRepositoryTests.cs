using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Files.GetSupportedExtensions.Repository;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensions.Repository;

public class GetSupportedExtensionsRepositoryTests
{
    [Fact(DisplayName = "When file types are stored, the repository returns enabled extensions in extension order.")]
    public async Task GetExtensionsAsync_ReturnsEnabledExtensionsInOrder()
    {
        // Arrange
        await using var context = CreateContext();
        context.FileTypeSettings.AddRange(
            Type(".stl", enabled: true),
            Type(".aaa", enabled: true),
            Type(".zip", enabled: false));
        await context.SaveChangesAsync();
        var repository = new GetSupportedExtensionsRepository(context);

        // Act
        var result = await repository.GetExtensionsAsync(CancellationToken.None);

        // Assert
        result.ShouldBe([".aaa", ".stl"]);
    }

    private static FileTypeSettings Type(string extension, bool enabled) =>
        new()
        {
            Id = Guid.NewGuid(),
            FileExtension = extension,
            Enabled = enabled,
            Category = "3D",
            Priority = 1,
            DisplayName = extension,
            MimeType = "application/octet-stream"
        };

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }
}
