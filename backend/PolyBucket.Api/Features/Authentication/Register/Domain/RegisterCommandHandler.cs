using Microsoft.Extensions.Logging;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Authentication.Register.Repository;
using PolyBucket.Database.Entities.Authentication;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Users;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Authentication.Register.Domain
{
    public class RegisterCommandHandler(
        IRegisterRepository registerRepository,
        ITokenService tokenService,
        IEmailSettingsResolver emailSettingsResolver,
        IAccountEmailService accountEmailService,
        IUserRegistrationGate registrationGate,
        IRecoveryCodeProvisioningService recoveryCodeProvisioningService,
        IPasswordPolicyService passwordPolicyService,
        ILogger<RegisterCommandHandler> logger)
    {
        public static readonly TimeSpan EmailVerificationLifetime = TimeSpan.FromHours(24);

        private readonly IRegisterRepository _registerRepository = registerRepository;
        private readonly ITokenService _tokenService = tokenService;
        private readonly IEmailSettingsResolver _emailSettingsResolver = emailSettingsResolver;
        private readonly IAccountEmailService _accountEmailService = accountEmailService;
        private readonly IUserRegistrationGate _registrationGate = registrationGate;
        private readonly IRecoveryCodeProvisioningService _recoveryCodeProvisioningService = recoveryCodeProvisioningService;
        private readonly IPasswordPolicyService _passwordPolicyService = passwordPolicyService;
        private readonly ILogger<RegisterCommandHandler> _logger = logger;

        public async Task<RegisterCommandResponse> Handle(RegisterCommand command, CancellationToken cancellationToken)
        {
            await _registrationGate.EnsureRegistrationAllowedAsync(cancellationToken);

            if (await _registerRepository.IsEmailTakenAsync(command.Email))
            {
                throw new InvalidOperationException("Email is already registered");
            }

            if (await _registerRepository.IsUsernameTakenAsync(command.Username))
            {
                throw new InvalidOperationException("Username is already taken");
            }

            var (passwordValid, passwordMessage) = await _passwordPolicyService.ValidateAsync(command.Password, cancellationToken);
            if (!passwordValid)
            {
                throw new InvalidOperationException(passwordMessage);
            }

            var salt = BCrypt.Net.BCrypt.GenerateSalt();
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.Password, salt);

            var userRoleId = await _registerRepository.GetDefaultUserRoleIdAsync(cancellationToken);
            if (userRoleId == null)
            {
                throw new InvalidOperationException("Default User role not found. Please ensure roles are properly configured.");
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = command.Email,
                Username = command.Username,
                FirstName = command.FirstName,
                LastName = command.LastName,
                Country = command.Country,
                PasswordHash = passwordHash,
                Salt = salt,
                RoleId = userRoleId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Settings = new UserSettings
                {
                    Id = Guid.NewGuid(),
                    UserId = Guid.NewGuid(),
                    Language = "en",
                    Theme = "dark",
                    EmailNotifications = true,
                    MeasurementSystem = "metric",
                    TimeZone = "UTC"
                }
            };

            user.Settings.UserId = user.Id;
            UserRoleMembership.EnsurePrimaryMembership(user);

            await _registerRepository.CreateUserAsync(user);

            var recoveryCodes = await _recoveryCodeProvisioningService.ProvisionForNewUserAsync(
                user,
                user.Id,
                storePendingDisplayPayload: false,
                UserAuditAction.RecoveryCodesGenerated,
                cancellationToken);

            _logger.LogInformation("User registered successfully: {UserId}", user.Id);

            var emailSettings = await _emailSettingsResolver.GetEffectiveSettingsAsync(cancellationToken);
            var isEmailServiceConfigured = emailSettings.CanDeliver;
            var requiresEmailVerification = isEmailServiceConfigured && emailSettings.RequireEmailVerification;

            if (isEmailServiceConfigured)
            {
                if (requiresEmailVerification)
                {
                    var emailVerificationToken = _tokenService.GenerateEmailVerificationToken();
                    var verificationToken = new EmailVerificationToken
                    {
                        Id = Guid.NewGuid(),
                        Token = TokenHasher.Hash(emailVerificationToken),
                        Email = user.Email,
                        UserId = user.Id,
                        Purpose = EmailVerificationPurpose.VerifyAddress,
                        ExpiresAt = DateTime.UtcNow.Add(EmailVerificationLifetime),
                        CreatedAt = DateTime.UtcNow,
                        CreatedByIp = command.Client.IpAddress
                    };

                    await _registerRepository.CreateEmailVerificationTokenAsync(verificationToken);
                    await _accountEmailService.SendVerificationAsync(user, emailVerificationToken, EmailVerificationLifetime, cancellationToken: cancellationToken);

                    _logger.LogInformation("Email verification queued for user: {UserId}", user.Id);

                    return new RegisterCommandResponse
                    {
                        Authentication = null,
                        RequiresEmailVerification = true,
                        RecoveryCodes = recoveryCodes
                    };
                }

                await _accountEmailService.SendWelcomeAsync(user, cancellationToken: cancellationToken);
                _logger.LogInformation("Welcome email queued for user: {UserId}", user.Id);
            }
            else
            {
                _logger.LogWarning("Email service is not configured. Skipping email sending for user: {UserId}", user.Id);
            }

            var authResponse = _tokenService.GenerateAuthenticationResponse(user);

            if (!string.IsNullOrEmpty(authResponse.RefreshToken))
            {
                await _registerRepository.CreateRefreshTokenAsync(new PolyBucket.Database.Entities.Authentication.RefreshToken
                {
                    Id = Guid.NewGuid(),
                    Token = TokenHasher.Hash(authResponse.RefreshToken),
                    UserId = user.Id,
                    ExpiresAt = authResponse.RefreshTokenExpiresAt,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByIp = command.Client.IpAddress
                });
            }

            var loginRecord = new UserLogin
            {
                Id = Guid.NewGuid(),
                Email = user.Email,
                UserId = user.Id,
                Successful = true,
                IpAddress = command.Client.IpAddress,
                UserAgent = command.Client.UserAgent,
                CreatedAt = DateTime.UtcNow
            };
            await _registerRepository.CreateLoginRecordAsync(loginRecord);

            return new RegisterCommandResponse
            {
                Authentication = RegisterAuthenticationMapper.From(authResponse),
                RequiresEmailVerification = false,
                RecoveryCodes = recoveryCodes
            };
        }
    }
}
