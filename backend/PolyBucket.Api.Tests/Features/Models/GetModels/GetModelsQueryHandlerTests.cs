using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Models.GetModels.Domain;
using PolyBucket.Api.Features.Models.GetModels.Repository;
using PolyBucket.Api.Features.Federation.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModels;

public class GetModelsQueryHandlerTests
{
    private readonly Mock<IGetModelsRepository> _repository = new();
    private readonly Mock<IStorageService> _storage = new();
    private readonly Mock<IThumbnailUrlResolver> _thumbnails = new();
    private readonly Mock<IFederatedProvenanceLookup> _provenance = new();
    private readonly GetModelsQueryHandler _handler;

    public GetModelsQueryHandlerTests()
    {
        _provenance
            .Setup(p => p.GetByInstanceIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>());
        _storage
            .Setup(s => s.GetPresignedUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/file");
        _thumbnails
            .Setup(t => t.ResolveAsync(It.IsAny<Guid>(), It.IsAny<PrivacySettings>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/thumb");
        _handler = new GetModelsQueryHandler(
            _repository.Object,
            new Mock<ILogger<GetModelsQueryHandler>>().Object,
            _storage.Object,
            _thumbnails.Object,
            _provenance.Object);
    }

    [Fact(DisplayName = "When a federated model has a known peer, the handler adds provenance to the DTO.")]
    public async Task Handle_FederatedModel_AddsProvenance()
    {
        // Arrange
        var peerId = Guid.NewGuid();
        const string remoteModelId = "22222222-2222-2222-2222-222222222222";
        var model = Sample(null, null);
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = remoteModelId;
        GivenPage(model, totalCount: 1, page: 1, take: 10);
        _provenance
            .Setup(p => p.GetByInstanceIdsAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.Single() == peerId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>
            {
                [peerId] = new FederatedProvenance(peerId, "Peer Beta", "https://peer.beta.example")
            });

        // Act
        var response = await _handler.Handle(new GetModelsQuery { Page = 1, Take = 10 }, CancellationToken.None);

        // Assert
        var dto = response.Models.ShouldHaveSingleItem();
        dto.IsFederated.ShouldBeTrue();
        dto.RemoteInstanceName.ShouldBe("Peer Beta");
        dto.RemoteSourceUrl.ShouldBe($"https://peer.beta.example/models/{remoteModelId}");
    }

    [Fact(DisplayName = "When a model has a file key, the handler replaces it with a presigned URL.")]
    public async Task Handle_FileKey_BecomesPresignedUrl()
    {
        // Arrange
        var model = Sample("models/a/file.stl", null);
        GivenPage(model, totalCount: 1, page: 1, take: 10);

        // Act
        var response = await _handler.Handle(new GetModelsQuery { Page = 1, Take = 10 }, CancellationToken.None);

        // Assert
        response.Models.ShouldHaveSingleItem().FileUrl.ShouldBe("https://storage.example/file");
        _storage.Verify(s => s.GetPresignedUrlAsync("models/a/file.stl", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When a model has a thumbnail key, the handler resolves it.")]
    public async Task Handle_ThumbnailKey_UsesResolver()
    {
        // Arrange
        var model = Sample(null, "models/a/cover.png");
        GivenPage(model, totalCount: 1, page: 1, take: 10);

        // Act
        var response = await _handler.Handle(new GetModelsQuery { Page = 1, Take = 10 }, CancellationToken.None);

        // Assert
        response.Models.ShouldHaveSingleItem().ThumbnailUrl.ShouldBe("https://storage.example/thumb");
        _thumbnails.Verify(
            t => t.ResolveAsync(model.Id, model.Privacy, "models/a/cover.png", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "When the total count does not divide evenly, total pages rounds up.")]
    public async Task Handle_UnevenCount_RoundsTotalPagesUp()
    {
        // Arrange
        GivenPage(Sample(null, null), totalCount: 5, page: 1, take: 2);

        // Act
        var response = await _handler.Handle(new GetModelsQuery { Page = 1, Take = 2 }, CancellationToken.None);

        // Assert
        response.TotalCount.ShouldBe(5);
        response.TotalPages.ShouldBe(3);
        response.Page.ShouldBe(1);
    }

    [Fact(DisplayName = "When the requested page is empty, the handler keeps the total count.")]
    public async Task Handle_EmptyPage_KeepsTotalCount()
    {
        // Arrange
        _repository
            .Setup(r => r.GetModelsAsync(2, 10, null))
            .ReturnsAsync((new List<Model>(), 5));

        // Act
        var response = await _handler.Handle(new GetModelsQuery { Page = 2, Take = 10 }, CancellationToken.None);

        // Assert
        response.Models.ShouldBeEmpty();
        response.TotalCount.ShouldBe(5);
        response.Page.ShouldBe(2);
    }

    private void GivenPage(Model model, int totalCount, int page, int take)
    {
        _repository
            .Setup(r => r.GetModelsAsync(page, take, null))
            .ReturnsAsync((new List<Model> { model }, totalCount));
    }

    private static Model Sample(string? fileUrl, string? thumbnailUrl) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Listed",
        Privacy = PrivacySettings.Public,
        IsPublic = true,
        FileUrl = fileUrl,
        ThumbnailUrl = thumbnailUrl
    };
}
