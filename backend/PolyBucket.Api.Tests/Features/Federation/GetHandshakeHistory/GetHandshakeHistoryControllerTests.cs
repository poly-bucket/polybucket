using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Domain;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetHandshakeHistory;

public class GetHandshakeHistoryControllerTests
{
    private readonly Mock<IGetHandshakeHistoryService> _service = new();

    [Fact]
    public async Task GetHandshakeHistory_ReturnsOk()
    {
        // Arrange
        _service.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<FederationHandshakeHistoryItemDto>());
        var controller = new GetHandshakeHistoryController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetHandshakeHistory();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }
}