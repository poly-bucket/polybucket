using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.GetAllRoles.Domain;
using PolyBucket.Api.Features.ACL.GetAllRoles.Http;
using PolyBucket.Api.Features.ACL.GetAllRoles.Repository;
using PolyBucket.Api.Features.ACL.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ACL.GetAllRoles.Domain;

public class GetAllRolesServiceTests
{
    private readonly Mock<IRoleManagementService> _roles = new();
    private readonly GetAllRolesService _service;
    private readonly Role _alpha;
    private readonly Role _beta;
    private readonly Role _gamma;

    public GetAllRolesServiceTests()
    {
        _alpha = Sample("Alpha", "First desk", 10, inactive: true, users: 1);
        _beta = Sample("Beta", "Second", 50, inactive: false, users: 0);
        _gamma = Sample("Gamma", "alpha notes", 30, inactive: false, users: 2);
        _roles.Setup(r => r.GetAllRolesAsync()).ReturnsAsync(new List<Role> { _alpha, _beta, _gamma });
        _roles.Setup(r => r.GetRolePermissionsAsync(It.IsAny<Guid>())).ReturnsAsync(new List<string>());
        _roles.Setup(r => r.GetUserCountAsync(It.IsAny<Guid>())).ReturnsAsync(0);
        _service = new GetAllRolesService(_roles.Object, new Mock<IGetAllRolesRepository>().Object);
    }

    [Fact(DisplayName = "When page is below 1, GetAllRoles uses page 1.")]
    public async Task GetAllRoles_PageBelowOne_ClampsToOne()
    {
        // Arrange

        // Act
        var result = await _service.GetAllRolesAsync(0, 10, null, "priority", true);

        // Assert
        result.Pagination.Page.ShouldBe(1);
    }

    [Fact(DisplayName = "When page size is outside 1 to 100, GetAllRoles uses 10.")]
    public async Task GetAllRoles_PageSizeOutOfRange_ClampsToTen()
    {
        // Arrange

        // Act
        var low = await _service.GetAllRolesAsync(1, 0, null, "priority", true);
        var high = await _service.GetAllRolesAsync(1, 101, null, "priority", true);

        // Assert
        low.Pagination.PageSize.ShouldBe(10);
        high.Pagination.PageSize.ShouldBe(10);
    }

    [Fact(DisplayName = "When the search term is blank, GetAllRoles returns every role.")]
    public async Task GetAllRoles_BlankSearch_ReturnsEveryRole()
    {
        // Arrange

        // Act
        var result = await _service.GetAllRolesAsync(1, 10, "  ", "priority", true);

        // Assert
        result.Roles.Count.ShouldBe(3);
        result.Roles.ShouldContain(role => role.Name == "Alpha" && role.IsActive == false);
    }

    [Fact(DisplayName = "When the search term matches name or description, GetAllRoles ignores case.")]
    public async Task GetAllRoles_Search_MatchesNameOrDescription()
    {
        // Arrange

        // Act
        var result = await _service.GetAllRolesAsync(1, 10, "ALPHA", "name", false);

        // Assert
        result.Roles.Count.ShouldBe(2);
        result.Roles.ShouldContain(role => role.Name == "Alpha");
        result.Roles.ShouldContain(role => role.Name == "Gamma");
    }

    [Fact(DisplayName = "When sort is name, priority, users, or unknown, GetAllRoles orders the page.")]
    public async Task GetAllRoles_SortKeys_OrderThePage()
    {
        // Arrange

        // Act
        var byName = await _service.GetAllRolesAsync(1, 10, null, "name", false);
        var byPriority = await _service.GetAllRolesAsync(1, 10, null, "priority", true);
        var byUsers = await _service.GetAllRolesAsync(1, 10, null, "users", true);
        var unknown = await _service.GetAllRolesAsync(1, 10, null, "color", true);

        // Assert
        Names(byName).ShouldBe("Alpha,Beta,Gamma");
        Names(byPriority).ShouldBe("Beta,Gamma,Alpha");
        Names(byUsers).ShouldBe("Gamma,Alpha,Beta");
        Names(unknown).ShouldBe("Beta,Gamma,Alpha");
    }

    [Fact(DisplayName = "When the page window moves, GetAllRoles sets the pagination flags.")]
    public async Task GetAllRoles_SecondPage_SetsPaginationFlags()
    {
        // Arrange

        // Act
        var result = await _service.GetAllRolesAsync(2, 2, null, "name", false);

        // Assert
        result.Pagination.TotalCount.ShouldBe(3);
        result.Pagination.TotalPages.ShouldBe(2);
        result.Pagination.HasNextPage.ShouldBeFalse();
        result.Pagination.HasPreviousPage.ShouldBeTrue();
        result.Roles.Count.ShouldBe(1);
        result.Roles[0].Name.ShouldBe("Gamma");
    }

    private static string Names(PaginatedRolesResponse result) =>
        string.Join(",", result.Roles.Select(role => role.Name));

    private static Role Sample(string name, string description, int priority, bool inactive, int users)
    {
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Priority = priority,
            IsActive = !inactive
        };
        for (var index = 0; index < users; index++)
        {
            role.Users.Add(new User { Id = Guid.NewGuid(), Username = $"{name}{index}" });
        }

        return role;
    }
}
