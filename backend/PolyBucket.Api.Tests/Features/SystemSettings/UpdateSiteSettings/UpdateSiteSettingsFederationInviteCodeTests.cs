using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.SystemSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;
using PolyBucket.Email;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateSiteSettings;

public class UpdateSiteSettingsFederationInviteCodeTests
{
    [Fact(DisplayName = "Enabling federation generates an invite code when none exists.")]
    public async Task EnableFederation_GeneratesInviteCode()
    {
        // Arrange
        var (service, context) = CreateService();
        var setup = new SystemSetup
        {
            Id = Guid.NewGuid(),
            EnableFederation = false,
            FederationInviteCode = string.Empty,
            InstanceName = "Node"
        };
        context.Roles.Add(new Role
        {
            Id = Guid.NewGuid(),
            Name = "User",
            Description = "Standard user",
            IsSystemRole = true,
            IsActive = true
        });
        context.SystemSetups.Add(setup);
        await context.SaveChangesAsync();

        // Act
        var response = await service.UpdateSiteSettingsAsync(new UpdateSiteSettingsCommand
        {
            SiteName = "Site",
            ContactEmail = "admin@test.com",
            EnableFederation = true,
            InstanceName = "Node"
        });

        // Assert
        response.Success.ShouldBeTrue();
        var saved = await context.SystemSetups.SingleAsync();
        saved.FederationInviteCode.ShouldNotBeNullOrWhiteSpace();
    }

    private static (UpdateSiteSettingsService Service, PolyBucketDbContext Context) CreateService()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var repository = new UpdateSiteSettingsRepository(context);
        var httpContextAccessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };

        var permissionService = new Mock<IPermissionService>();
        var service = new UpdateSiteSettingsService(
            repository,
            permissionService.Object,
            NullLogger<UpdateSiteSettingsService>.Instance,
            httpContextAccessor,
            Mock.Of<ISitePrivacyState>(),
            Mock.Of<ISiteBrandingState>(),
            Mock.Of<ISiteFederationPolicy>(),
            Mock.Of<IEmailSettingsResolver>());

        return (service, context);
    }
}