using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.CreateRole.Domain;
using PolyBucket.Api.Features.ACL.CreateRole.Http;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.CreateRole.Domain;

public class CreateRoleServiceTests
{
    [Fact(DisplayName = "When the actor id is empty, CreateRole returns Unauthorized.")]
    public async Task CreateRole_EmptyActor_ReturnsUnauthorized()
    {
        // Arrange
        var roles = new Mock<IRoleManagementService>();
        var service = new CreateRoleService(roles.Object);

        // Act
        var (outcome, role, error) = await service.CreateRoleAsync(Guid.Empty, new CreateRoleRequest { Name = "Custom", Description = "Desc" }, CancellationToken.None);

        // Assert
        outcome.ShouldBe(CreateRoleOutcome.Unauthorized);
        role.ShouldBeNull();
        error.ShouldBeNull();
        roles.VerifyNoOtherCalls();
    }
}
