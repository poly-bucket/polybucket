using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.Domain;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.Domain;

public class FederatedProvenanceLookupTests
{
    [Fact(DisplayName = "When no instance ids are requested, lookup returns an empty map.")]
    public async Task GetByInstanceIdsAsync_EmptyInput_ReturnsEmpty()
    {
        // Arrange
        await using var context = CreateContext();
        var lookup = new FederatedProvenanceLookup(context);

        // Act
        var map = await lookup.GetByInstanceIdsAsync([]);

        // Assert
        map.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When a peer exists, lookup returns its name and base URL.")]
    public async Task GetByInstanceIdsAsync_KnownPeer_ReturnsProvenance()
    {
        // Arrange
        await using var context = CreateContext();
        var peerId = Guid.NewGuid();
        context.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Peer Alpha",
            BaseUrl = "https://peer.alpha.example/",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var lookup = new FederatedProvenanceLookup(context);

        // Act
        var map = await lookup.GetByInstanceIdsAsync([peerId]);

        // Assert
        map.Count.ShouldBe(1);
        map[peerId].Name.ShouldBe("Peer Alpha");
        map[peerId].BaseUrl.ShouldBe("https://peer.alpha.example/");
    }

    [Fact(DisplayName = "When a peer id is unknown, lookup omits it.")]
    public async Task GetByInstanceIdsAsync_MissingPeer_OmitsEntry()
    {
        // Arrange
        await using var context = CreateContext();
        var lookup = new FederatedProvenanceLookup(context);

        // Act
        var map = await lookup.GetByInstanceIdsAsync([Guid.NewGuid()]);

        // Assert
        map.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildRemoteSourceUrl trims the base URL and model id.")]
    public void BuildRemoteSourceUrl_ValidInputs_BuildsUrl()
    {
        // Arrange
        const string baseUrl = "https://peer.alpha.example/";
        const string remoteModelId = "abc-123";

        // Act
        var url = FederatedProvenanceUrlBuilder.BuildRemoteSourceUrl(baseUrl, remoteModelId);

        // Assert
        url.ShouldBe("https://peer.alpha.example/models/abc-123");
    }

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }
}