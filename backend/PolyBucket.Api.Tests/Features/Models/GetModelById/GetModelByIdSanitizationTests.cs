using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Models.GetModelById.Domain;
using PolyBucket.Api.Features.Models.GetModelById.Repository;
using PolyBucket.Api.Features.Federation.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelById
{
    public class GetModelByIdSanitizationTests
    {
        private readonly Mock<IGetModelByIdRepository> _mockRepository;
        private readonly Mock<ILogger<GetModelByIdQueryHandler>> _mockLogger;
        private readonly Mock<IPermissionService> _mockPermissionService;
        private readonly Mock<IHttpContextAccessor> _mockHttpContextAccessor;
        private readonly Mock<IStorageService> _mockStorage;
        private readonly Mock<ISiteModelVersioningPolicy> _mockVersioningPolicy;
        private readonly Mock<IThumbnailUrlResolver> _mockThumbnails;
        private readonly GetModelByIdQueryHandler _handler;

        public GetModelByIdSanitizationTests()
        {
            _mockRepository = new Mock<IGetModelByIdRepository>();
            _mockLogger = new Mock<ILogger<GetModelByIdQueryHandler>>();
            _mockPermissionService = new Mock<IPermissionService>();
            _mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
            _mockStorage = new Mock<IStorageService>();
            _mockVersioningPolicy = new Mock<ISiteModelVersioningPolicy>();
            _mockVersioningPolicy
                .Setup(v => v.IsModelVersioningEnabledAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _mockThumbnails = new Mock<IThumbnailUrlResolver>();
            _mockThumbnails
                .Setup(t => t.ResolveAsync(It.IsAny<Guid>(), It.IsAny<PrivacySettings>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid _, PrivacySettings _, string? url, CancellationToken _) => url);
            var provenance = new Mock<IFederatedProvenanceLookup>();
            provenance
                .Setup(p => p.GetByInstanceIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>());
            _handler = new GetModelByIdQueryHandler(
                _mockRepository.Object,
                _mockLogger.Object,
                _mockPermissionService.Object,
                _mockHttpContextAccessor.Object,
                _mockStorage.Object,
                _mockVersioningPolicy.Object,
                _mockThumbnails.Object,
                provenance.Object);
        }

        [Fact(DisplayName = "When getting a public model, the handler returns the author without leaking credentials or other sensitive account data.")]
        public async Task Handle_PublicModel_DoesNotLeakSensitiveAuthorData()
        {
            // Arrange
            var modelId = Guid.NewGuid();
            var model = new Model
            {
                Id = modelId,
                Name = "Test",
                Privacy = PrivacySettings.Public,
                IsPublic = true,
                AuthorId = Guid.NewGuid(),
                ThumbnailUrl = "models/test/preview.png",
                Author = new User
                {
                    Username = "alice",
                    Email = "alice@example.com",
                    Salt = "super-secret-salt",
                    PasswordHash = "super-secret-hash"
                }
            };

            _mockRepository.Setup(x => x.GetModelByIdAsync(modelId)).ReturnsAsync(model);
            _mockStorage
                .Setup(x => x.GetPresignedUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("https://storage.example.com/presigned");

            // Act
            var response = await _handler.Handle(new GetModelByIdQuery { Id = modelId }, CancellationToken.None);

            // Assert
            response.Model.Author.ShouldNotBeNull();
            response.Model.Author!.Username.ShouldBe("alice");

            var json = JsonSerializer.Serialize(response);
            json.ShouldNotContain("super-secret-hash");
            json.ShouldNotContain("super-secret-salt");
            json.ShouldNotContain("passwordHash", Case.Insensitive);
            json.ShouldNotContain("salt", Case.Insensitive);
            json.ShouldNotContain("userPermissions", Case.Insensitive);
            json.ShouldNotContain("twoFactorAuth", Case.Insensitive);
        }
    }
}
