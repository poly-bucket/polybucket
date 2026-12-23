using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.DeleteAccount.Domain;
using PolyBucket.Api.Features.Authentication.DeleteAccount.Http;
using PolyBucket.Api.Features.Authentication.DeleteAccount.Repository;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Features.Authentication.Login.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.DeleteAccount.Http;

public class DeleteAccountControllerTests : IDisposable
{
    private readonly PolyBucketDbContext _context;
    private readonly Guid _userId;
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IPermissionService> _permissionService = new();
    private readonly Mock<ILoginTwoFactorAuthService> _loginTwoFactorAuthService = new();
    private readonly Mock<ILoginTwoFactorAuthRepository> _loginTwoFactorAuthRepository = new();

    public DeleteAccountControllerTests()
    {
        _context = new PolyBucketDbContext(new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        _context.Roles.Add(new Role { Id = roleId, Name = "User", Description = "User", IsActive = true });
        _context.Users.Add(new User
        {
            Id = _userId,
            Email = "delete@test.com",
            Username = "deleteuser",
            Salt = "s",
            PasswordHash = "h",
            RoleId = roleId,
            Role = _context.Roles.Find(roleId),
            CanLogin = true
        });
        _context.SaveChanges();

        _permissionService
            .Setup(p => p.HasPermissionAsync(_userId, PermissionConstants.USER_DELETE_ACCOUNT))
            .ReturnsAsync(true);
        _passwordHasher.Setup(h => h.VerifyPassword(It.IsAny<string>(), "h")).Returns(true);
        _passwordHasher.Setup(h => h.GenerateSalt()).Returns("salt");
        _passwordHasher.Setup(h => h.HashPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("hash");
        _loginTwoFactorAuthRepository.Setup(r => r.GetByUserIdAsync(_userId)).ReturnsAsync((PolyBucket.Database.Entities.Authentication.TwoFactorAuth?)null);
    }

    private DeleteAccountController CreateController(Guid? userId)
    {
        var repository = new DeleteAccountRepository(_context);
        var service = new DeleteAccountService(
            repository,
            _passwordHasher.Object,
            _loginTwoFactorAuthService.Object,
            _loginTwoFactorAuthRepository.Object,
            _permissionService.Object,
            NullLogger<DeleteAccountService>.Instance);
        return new DeleteAccountController(service).WithUser(userId);
    }

    [Fact(DisplayName = "When password is missing, DeleteAccount returns BadRequest.")]
    public async Task DeleteAccount_MissingPassword_ReturnsBadRequest()
    {
        // Act
        var result = await CreateController(_userId).DeleteAccount(new DeleteAccountRequest { Password = " " }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        _passwordHasher.Verify(h => h.VerifyPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When deletion succeeds, DeleteAccount returns Ok.")]
    public async Task DeleteAccount_Success_ReturnsOk()
    {
        // Act
        var result = await CreateController(_userId).DeleteAccount(
            new DeleteAccountRequest { Password = "correct" },
            CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<DeleteAccountResponse>().Success.ShouldBeTrue();
        (await _context.Users.FindAsync(_userId))!.CanLogin.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the password is wrong, DeleteAccount returns BadRequest.")]
    public async Task DeleteAccount_WrongPassword_ReturnsBadRequest()
    {
        // Arrange
        _passwordHasher.Setup(h => h.VerifyPassword(It.IsAny<string>(), "h")).Returns(false);

        // Act
        var result = await CreateController(_userId).DeleteAccount(
            new DeleteAccountRequest { Password = "wrong" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the token has no user id, DeleteAccount returns BadRequest.")]
    public async Task DeleteAccount_NoUser_ReturnsBadRequest()
    {
        // Act
        var result = await CreateController(null).DeleteAccount(new DeleteAccountRequest { Password = "correct" }, CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldNotBeNull();
        badRequest.Value!.ToString().ShouldContain("Not authenticated");
    }

    [Fact(DisplayName = "When the caller lacks delete permission, DeleteAccount returns BadRequest.")]
    public async Task DeleteAccount_NoPermission_ReturnsBadRequest()
    {
        // Arrange
        _permissionService.Setup(p => p.HasPermissionAsync(_userId, PermissionConstants.USER_DELETE_ACCOUNT)).ReturnsAsync(false);

        // Act
        var result = await CreateController(_userId).DeleteAccount(new DeleteAccountRequest { Password = "correct" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("do not have permission");
    }

    [Fact(DisplayName = "When two-factor authentication is enabled and no code is sent, DeleteAccount returns BadRequest.")]
    public async Task DeleteAccount_TwoFactorMissing_ReturnsBadRequest()
    {
        // Arrange
        _loginTwoFactorAuthRepository.Setup(r => r.GetByUserIdAsync(_userId)).ReturnsAsync(new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            UserId = _userId,
            IsEnabled = true,
            SecretKey = "secret"
        });

        // Act
        var result = await CreateController(_userId).DeleteAccount(new DeleteAccountRequest { Password = "correct" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("Two-factor authentication code is required");
    }

    [Fact(DisplayName = "When the two-factor code is invalid, DeleteAccount leaves the account active.")]
    public async Task DeleteAccount_InvalidTwoFactor_ReturnsBadRequest()
    {
        // Arrange
        _loginTwoFactorAuthRepository.Setup(r => r.GetByUserIdAsync(_userId)).ReturnsAsync(new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            UserId = _userId,
            IsEnabled = true,
            SecretKey = "secret"
        });
        _loginTwoFactorAuthService.Setup(s => s.ValidateTokenAsync(It.IsAny<PolyBucket.Database.Entities.Authentication.TwoFactorAuth>(), "000000")).ReturnsAsync(false);

        // Act
        var result = await CreateController(_userId).DeleteAccount(
            new DeleteAccountRequest { Password = "correct", TwoFactorToken = "000000" },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("Invalid two-factor authentication code");
        (await _context.Users.FindAsync(_userId))!.CanLogin.ShouldBeTrue();
    }

    [Fact(DisplayName = "When a valid backup code is supplied, DeleteAccount consumes it and anonymizes the account.")]
    public async Task DeleteAccount_ValidBackupCode_Anonymizes()
    {
        // Arrange
        var twoFactor = new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            Id = Guid.NewGuid(),
            UserId = _userId,
            IsEnabled = true,
            SecretKey = "secret",
            BackupCodes =
            [
                new PolyBucket.Database.Entities.Authentication.BackupCode { Code = "BACKUP", IsUsed = false }
            ]
        };
        _loginTwoFactorAuthRepository.Setup(r => r.GetByUserIdAsync(_userId)).ReturnsAsync(twoFactor);
        var backupCodeId = Guid.NewGuid();
        twoFactor.BackupCodes.Single().Id = backupCodeId;
        _loginTwoFactorAuthService
            .Setup(s => s.ValidateBackupCodeAsync(twoFactor, "BACKUP"))
            .ReturnsAsync(new LoginTwoFactorBackupCodeValidation(true, backupCodeId));
        _loginTwoFactorAuthRepository
            .Setup(r => r.ConsumeBackupCodeAsync(backupCodeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await CreateController(_userId).DeleteAccount(
            new DeleteAccountRequest { Password = "correct", BackupCode = " BACKUP " },
            CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
        var user = (await _context.Users.FindAsync(_userId))!;
        user.CanLogin.ShouldBeFalse();
        user.Email.ShouldBe($"deleted-{_userId:N}@account-deleted.invalid");
        user.Username.ShouldBe($"deleted_{_userId:N}");
    }

    [Fact(DisplayName = "When the caller is the only administrator, DeleteAccount returns BadRequest.")]
    public async Task DeleteAccount_LastAdmin_ReturnsBadRequest()
    {
        // Arrange
        var adminRole = new Role { Id = Guid.NewGuid(), Name = "Admin", Description = "Admin", IsActive = true, Priority = 1000 };
        var user = await _context.Users.Include(item => item.Role).FirstAsync(item => item.Id == _userId);
        user.RoleId = adminRole.Id;
        user.Role = adminRole;
        user.UserRoles ??= [];
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id, Role = adminRole });
        _context.Roles.Add(adminRole);
        await _context.SaveChangesAsync();

        // Act
        var result = await CreateController(_userId).DeleteAccount(new DeleteAccountRequest { Password = "correct" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("only administrator");
        (await _context.Users.FindAsync(_userId))!.CanLogin.ShouldBeTrue();
    }

    public void Dispose() => _context.Dispose();
}
