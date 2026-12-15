using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.GetAllRoles.Http;
using PolyBucket.Api.Features.ACL.GetAllRolesUnpaginated.Domain;
using PolyBucket.Api.Features.ACL.GetAllRolesUnpaginated.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetAllRolesUnpaginated.Http;

public class GetAllRolesUnpaginatedControllerTests
{
    [Fact(DisplayName = "When roles are listed without paging, GetAllRolesUnpaginated returns Ok.")]
    public async Task GetAllRolesUnpaginated_ReturnsOk()
    {
        // Arrange
        var roles = new List<RoleDto> { new() { Name = "Admin" }, new() { Name = "User" } };
        var service = new Mock<IGetAllRolesUnpaginatedService>();
        service.Setup(s => s.GetAllRolesUnpaginatedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(roles);
        var controller = new GetAllRolesUnpaginatedController(service.Object);

        // Act
        var result = await controller.GetAllRolesUnpaginated(CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(roles);
    }
}
