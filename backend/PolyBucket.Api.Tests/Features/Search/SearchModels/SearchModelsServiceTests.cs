using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Federation.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Repository;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search.SearchModels;

public class SearchModelsServiceTests
{
    private readonly Mock<ISearchModelsRepository> _repository = new();
    private readonly Mock<IThumbnailUrlResolver> _thumbnails = new();
    private readonly Mock<IFederatedProvenanceLookup> _provenance = new();

    public SearchModelsServiceTests()
    {
        _provenance
            .Setup(p => p.GetByInstanceIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>());
    }

    private SearchModelsService CreateService() => new(_repository.Object, _thumbnails.Object, _provenance.Object);

    [Fact(DisplayName = "When a model has a stored thumbnail, SearchModels replaces it and keeps the repository counts.")]
    public async Task SearchModels_StoredThumbnail_UsesResolverAndKeepsCounts()
    {
        // Arrange
        var id = Guid.NewGuid();
        const string stored = "covers/widget.png";
        const string resolved = "/resolved/widget.png";
        var response = ResponseWith(new SearchResultItem
        {
            Id = id,
            Title = "Widget",
            Type = SearchResultType.Model,
            ThumbnailUrl = stored
        });
        _repository
            .Setup(r => r.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        _thumbnails
            .Setup(t => t.ResolveAsync(id, PrivacySettings.Public, stored, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resolved);
        var service = CreateService();

        // Act
        var result = await service.SearchModelsAsync(new SearchQuery { Query = "widget" }, CancellationToken.None);

        // Assert
        result.Query.ShouldBe("widget");
        result.Page.ShouldBe(2);
        result.PageSize.ShouldBe(10);
        result.TotalCount.ShouldBe(4);
        result.TotalPages.ShouldBe(1);
        result.Counts.Models.ShouldBe(4);
        result.Results.Single().ThumbnailUrl.ShouldBe(resolved);
        _thumbnails.Verify(
            t => t.ResolveAsync(id, PrivacySettings.Public, stored, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory(DisplayName = "When the stored thumbnail is null or blank, SearchModels keeps the resolver result.")]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task SearchModels_BlankThumbnail_KeepsResolverResult(string? stored)
    {
        // Arrange
        var id = Guid.NewGuid();
        var response = ResponseWith(new SearchResultItem
        {
            Id = id,
            Title = "Widget",
            Type = SearchResultType.Model,
            ThumbnailUrl = stored
        });
        _repository
            .Setup(r => r.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        _thumbnails
            .Setup(t => t.ResolveAsync(id, PrivacySettings.Public, stored, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        var service = CreateService();

        // Act
        var result = await service.SearchModelsAsync(new SearchQuery { Query = "widget" }, CancellationToken.None);

        // Assert
        result.Results.Single().ThumbnailUrl.ShouldBeNull();
        _thumbnails.Verify(
            t => t.ResolveAsync(id, PrivacySettings.Public, stored, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory(DisplayName = "When the resolver returns an absolute thumbnail URL, SearchModels keeps that URL.")]
    [InlineData("http://cdn.example/cover.png")]
    [InlineData("https://cdn.example/cover.png")]
    public async Task SearchModels_AbsoluteThumbnail_KeepsResolverUrl(string url)
    {
        // Arrange
        var id = Guid.NewGuid();
        var response = ResponseWith(new SearchResultItem
        {
            Id = id,
            Title = "Widget",
            Type = SearchResultType.Model,
            ThumbnailUrl = url
        });
        _repository
            .Setup(r => r.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        _thumbnails
            .Setup(t => t.ResolveAsync(id, PrivacySettings.Public, url, It.IsAny<CancellationToken>()))
            .ReturnsAsync(url);
        var service = CreateService();

        // Act
        var result = await service.SearchModelsAsync(new SearchQuery { Query = "widget" }, CancellationToken.None);

        // Assert
        result.Results.Single().ThumbnailUrl.ShouldBe(url);
    }

    [Fact(DisplayName = "When a federated hit has a known peer, SearchModels fills provenance fields.")]
    public async Task SearchModels_FederatedHit_EnrichesProvenance()
    {
        // Arrange
        var peerId = Guid.NewGuid();
        const string remoteModelId = "11111111-1111-1111-1111-111111111111";
        var response = ResponseWith(new SearchResultItem
        {
            Id = Guid.NewGuid(),
            Title = "Fed widget",
            Type = SearchResultType.Model,
            IsFederated = true,
            RemoteInstanceId = peerId.ToString(),
            RemoteModelId = remoteModelId
        });
        _repository
            .Setup(r => r.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        _provenance
            .Setup(p => p.GetByInstanceIdsAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.Single() == peerId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>
            {
                [peerId] = new FederatedProvenance(peerId, "Peer Alpha", "https://peer.alpha.example")
            });
        var service = CreateService();

        // Act
        var result = await service.SearchModelsAsync(new SearchQuery { Query = "fed" }, CancellationToken.None);

        // Assert
        var hit = result.Results.Single();
        hit.IsFederated.ShouldBeTrue();
        hit.RemoteInstanceName.ShouldBe("Peer Alpha");
        hit.RemoteSourceUrl.ShouldBe($"https://peer.alpha.example/models/{remoteModelId}");
    }

    [Fact(DisplayName = "When the repository returns no models, SearchModels does not resolve thumbnails.")]
    public async Task SearchModels_EmptyResults_DoesNotResolveThumbnails()
    {
        // Arrange
        var response = ResponseWith();
        _repository
            .Setup(r => r.SearchModelsAsync(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var service = CreateService();

        // Act
        var result = await service.SearchModelsAsync(new SearchQuery { Query = "widget" }, CancellationToken.None);

        // Assert
        result.Results.ShouldBeEmpty();
        result.TotalCount.ShouldBe(4);
        _thumbnails.VerifyNoOtherCalls();
    }

    private static SearchResponse ResponseWith(params SearchResultItem[] items) => new()
    {
        Query = "widget",
        Page = 2,
        PageSize = 10,
        TotalCount = 4,
        TotalPages = 1,
        Type = SearchType.Models,
        Counts = new SearchTypeCounts { Models = 4 },
        Results = new List<SearchResultItem>(items)
    };
}
