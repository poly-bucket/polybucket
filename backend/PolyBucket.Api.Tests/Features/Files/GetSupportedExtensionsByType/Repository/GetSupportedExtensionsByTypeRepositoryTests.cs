using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Files.GetSupportedExtensionsByType.Repository;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensionsByType.Repository;

public class GetSupportedExtensionsByTypeRepositoryTests
{
    [Fact(DisplayName = "When a category is requested, the repository matches it without case sensitivity and sorts by priority then extension.")]
    public async Task GetExtensionsForTypeAsync_MatchesCategoryAndSorts()
    {
        // Arrange
        await using var context = CreateContext();
        context.FileTypeSettings.AddRange(
            Type(".png", "Image", priority: 2, enabled: true),
            Type(".jpg", "Image", priority: 1, enabled: true),
            Type(".gif", "Image", priority: 1, enabled: true),
            Type(".bmp", "Image", priority: 0, enabled: false),
            Type(".stl", "3D", priority: 1, enabled: true));
        await context.SaveChangesAsync();
        var repository = new GetSupportedExtensionsByTypeRepository(context);

        // Act
        var result = await repository.GetExtensionsForTypeAsync("IMAGE", CancellationToken.None);

        // Assert
        result.ShouldBe([".gif", ".jpg", ".png"]);
    }

    [Fact(DisplayName = "When the category is unknown, the repository returns an empty list.")]
    public async Task GetExtensionsForTypeAsync_WhenCategoryIsUnknown_ReturnsEmpty()
    {
        // Arrange
        await using var context = CreateContext();
        context.FileTypeSettings.Add(Type(".stl", "3D", priority: 1, enabled: true));
        await context.SaveChangesAsync();
        var repository = new GetSupportedExtensionsByTypeRepository(context);

        // Act
        var result = await repository.GetExtensionsForTypeAsync("audio", CancellationToken.None);

        // Assert
        result.ShouldBeEmpty();
    }

    private static FileTypeSettings Type(string extension, string category, int priority, bool enabled) =>
        new()
        {
            Id = Guid.NewGuid(),
            FileExtension = extension,
            Enabled = enabled,
            Category = category,
            Priority = priority,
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
