using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using PolyBucket.Api.Features.Files.StreamModelFile.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;
using PolyBucket.Storage.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamModelFile.Repository;

public class StreamModelFileRepositoryTests
{
    [Fact(DisplayName = "When the path is relative, ResolveObjectKey returns that path unchanged.")]
    public void ResolveObjectKey_WhenPathIsRelative_ReturnsPath()
    {
        // Arrange
        using var context = CreateContext();
        var repository = CreateRepository(context, "polybucket");

        // Act
        var key = repository.ResolveObjectKey("polybucket/a.stl");

        // Assert
        key.ShouldBe("polybucket/a.stl");
    }

    [Fact(DisplayName = "When the path is an HTTP URL, ResolveObjectKey returns the key after the bucket.")]
    public void ResolveObjectKey_WhenUrlContainsBucket_ReturnsKeyAfterBucket()
    {
        // Arrange
        using var context = CreateContext();
        var repository = CreateRepository(context, "polybucket");

        // Act
        var key = repository.ResolveObjectKey("http://127.0.0.1:9000/polybucket/models/part.stl");

        // Assert
        key.ShouldBe("models/part.stl");
    }

    [Fact(DisplayName = "When an HTTP URL does not contain the bucket, ResolveObjectKey returns empty.")]
    public void ResolveObjectKey_WhenUrlOmitsBucket_ReturnsEmpty()
    {
        // Arrange
        using var context = CreateContext();
        var repository = CreateRepository(context, "polybucket");

        // Act
        var key = repository.ResolveObjectKey("http://127.0.0.1:9000/other/part.stl");

        // Assert
        key.ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "When a download is recorded, a repeat inside the window does not increment again.")]
    public async Task TryRecordDownloadAsync_SkipsRepeatInsideWindow()
    {
        // Arrange
        await using var context = CreateContext();
        var author = NewUser();
        var model = NewModel(author, downloads: 0);
        context.Users.Add(author);
        context.Models.Add(model);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context, "polybucket");
        var viewerKey = $"u:{Guid.NewGuid()}";
        var now = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var first = await repository.TryRecordDownloadAsync(model.Id, viewerKey, now, now.AddHours(-24), CancellationToken.None);
        var secondNow = now.AddMinutes(5);
        var second = await repository.TryRecordDownloadAsync(model.Id, viewerKey, secondNow, secondNow.AddHours(-24), CancellationToken.None);

        // Assert
        first.ShouldBe((1, true));
        second.ShouldBe((1, false));
        (await context.ModelDownloadDedups.CountAsync(row => row.ModelId == model.Id)).ShouldBe(1);
    }

    [Fact(DisplayName = "When the viewer is the author, TryRecordDownloadAsync does not increment downloads.")]
    public async Task TryRecordDownloadAsync_WhenViewerIsAuthor_DoesNotIncrement()
    {
        // Arrange
        await using var context = CreateContext();
        var author = NewUser();
        var model = NewModel(author, downloads: 5);
        context.Users.Add(author);
        context.Models.Add(model);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context, "polybucket");
        var now = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await repository.TryRecordDownloadAsync(model.Id, $"u:{author.Id}", now, now.AddHours(-24), CancellationToken.None);

        // Assert
        result.ShouldBe((5, false));
        (await context.ModelDownloadDedups.CountAsync()).ShouldBe(0);
        (await context.Models.AsNoTracking().Where(item => item.Id == model.Id).Select(item => item.Downloads).SingleAsync()).ShouldBe(5);
    }

    [Fact(DisplayName = "When the model is soft-deleted, TryRecordDownloadAsync returns zero and does not count.")]
    public async Task TryRecordDownloadAsync_WhenModelIsDeleted_ReturnsZero()
    {
        // Arrange
        await using var context = CreateContext();
        var author = NewUser();
        var model = NewModel(author, downloads: 4);
        model.DeletedAt = DateTime.UtcNow;
        context.Users.Add(author);
        context.Models.Add(model);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context, "polybucket");
        var now = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await repository.TryRecordDownloadAsync(model.Id, $"u:{Guid.NewGuid()}", now, now.AddHours(-24), CancellationToken.None);

        // Assert
        result.ShouldBe((0, false));
        (await context.Models.AsNoTracking().Where(item => item.Id == model.Id).Select(item => item.Downloads).SingleAsync()).ShouldBe(4);
    }

    private static StreamModelFileRepository CreateRepository(PolyBucketDbContext context, string bucket) =>
        new(context, new Mock<IStorageService>().Object, Options.Create(new StorageSettings { BucketName = bucket }));

    private static User NewUser() =>
        new()
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid():N}@test.com",
            Username = $"user-{Guid.NewGuid():N}",
            Salt = "salt",
            PasswordHash = "hash"
        };

    private static Model NewModel(User author, int downloads) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = "Widget",
            Description = "Widget",
            AuthorId = author.Id,
            Author = author,
            Downloads = downloads
        };

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }
}
