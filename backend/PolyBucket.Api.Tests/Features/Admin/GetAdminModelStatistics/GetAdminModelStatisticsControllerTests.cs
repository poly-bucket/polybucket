using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Admin.GetAdminModelStatistics.Domain;
using PolyBucket.Api.Features.Admin.GetAdminModelStatistics.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetAdminModelStatistics;

public class GetAdminModelStatisticsControllerTests
{
    private readonly Mock<IGetAdminModelStatisticsService> _service = new();
    private readonly GetAdminModelStatisticsController _controller;

    public GetAdminModelStatisticsControllerTests()
    {
        _controller = new GetAdminModelStatisticsController(
            _service.Object,
            Mock.Of<ILogger<GetAdminModelStatisticsController>>()).WithUser(Guid.NewGuid());
    }

    [Fact(DisplayName = "The model statistics controller requires ADMIN_VIEW_ANALYTICS.")]
    public void Controller_ShouldRequireAnalyticsPermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var permissionAttr = typeof(GetAdminModelStatisticsController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.ADMIN_VIEW_ANALYTICS);
    }

    [Fact(DisplayName = "When statistics are available, GetAdminModelStatistics returns Ok with the response.")]
    public async Task GetAdminModelStatistics_Success_ReturnsOk()
    {
        // Arrange
        var stats = new GetAdminModelStatisticsResponse { TotalModels = 42, PublicModels = 30 };
        _service.Setup(s => s.GetAdminModelStatisticsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(stats);

        // Act
        var result = await _controller.GetAdminModelStatistics(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(stats);
    }

    [Fact(DisplayName = "When the service throws, GetAdminModelStatistics returns 500.")]
    public async Task GetAdminModelStatistics_ServiceError_Returns500()
    {
        // Arrange
        _service.Setup(s => s.GetAdminModelStatisticsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        // Act
        var result = await _controller.GetAdminModelStatistics(CancellationToken.None);

        // Assert
        var error = result.Result.ShouldBeOfType<ObjectResult>();
        error.StatusCode.ShouldBe(500);
    }

    [Fact(DisplayName = "When the service throws a cancellation, GetAdminModelStatistics returns 500.")]
    public async Task GetAdminModelStatistics_Cancellation_Returns500()
    {
        // Arrange
        _service.Setup(s => s.GetAdminModelStatisticsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act
        var result = await _controller.GetAdminModelStatistics(CancellationToken.None);

        // Assert
        var error = result.Result.ShouldBeOfType<ObjectResult>();
        error.StatusCode.ShouldBe(500);
    }
}
