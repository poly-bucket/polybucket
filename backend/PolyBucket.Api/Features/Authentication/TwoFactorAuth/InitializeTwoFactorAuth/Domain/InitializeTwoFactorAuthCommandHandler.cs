using Microsoft.Extensions.Logging;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Authentication.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Repository;
using PolyBucket.Database.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using TwoFactorAuthDomain = PolyBucket.Database.Entities.Authentication;

namespace PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Domain
{
    public class InitializeTwoFactorAuthCommandHandler
    {
        private readonly IInitializeTwoFactorAuthService _initializeTwoFactorAuthService;
        private readonly IInitializeTwoFactorAuthRepository _initializeTwoFactorAuthRepository;
        private readonly IInitializeTwoFactorAuthUserReadRepository _userReadRepository;
        private readonly PolyBucketDbContext _dbContext;
        private readonly ITwoFactorSecretProtector _secretProtector;
        private readonly ILogger<InitializeTwoFactorAuthCommandHandler> _logger;

        public InitializeTwoFactorAuthCommandHandler(
            IInitializeTwoFactorAuthService initializeTwoFactorAuthService,
            IInitializeTwoFactorAuthRepository initializeTwoFactorAuthRepository,
            IInitializeTwoFactorAuthUserReadRepository userReadRepository,
            PolyBucketDbContext dbContext,
            ITwoFactorSecretProtector secretProtector,
            ILogger<InitializeTwoFactorAuthCommandHandler> logger)
        {
            _initializeTwoFactorAuthService = initializeTwoFactorAuthService;
            _initializeTwoFactorAuthRepository = initializeTwoFactorAuthRepository;
            _userReadRepository = userReadRepository;
            _dbContext = dbContext;
            _secretProtector = secretProtector;
            _logger = logger;
        }

        public async Task<InitializeTwoFactorAuthResponse> Handle(InitializeTwoFactorAuthCommand command, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Initializing 2FA for user {UserId}", command.UserId);

            var user = await _userReadRepository.GetByIdAsync(command.UserId, cancellationToken);
            if (user == null)
            {
                throw new ArgumentException("User not found");
            }

            var existingTwoFactorAuth = await _initializeTwoFactorAuthRepository.GetByUserIdAsync(command.UserId);
            if (existingTwoFactorAuth is not null && existingTwoFactorAuth.IsEnabled)
            {
                throw new InvalidOperationException("2FA is already initialized for this user");
            }

            if (existingTwoFactorAuth is not null && !existingTwoFactorAuth.IsEnabled)
            {
                _dbContext.TwoFactorAuths.Remove(existingTwoFactorAuth);
                await _dbContext.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Deleted existing unenabled 2FA for user {UserId} to start fresh", command.UserId);
            }

            var twoFactorAuth = await _initializeTwoFactorAuthService.InitializeTwoFactorAuthAsync(user);
            twoFactorAuth.Version = 1;

            var plaintextSecret = twoFactorAuth.SecretKey;
            var qrCodeUrl = await _initializeTwoFactorAuthService.GenerateQrCodeAsync(twoFactorAuth, user.Email);
            twoFactorAuth.SecretKey = _secretProtector.ProtectSecret(plaintextSecret);

            await _initializeTwoFactorAuthRepository.CreateAsync(twoFactorAuth);

            _logger.LogInformation("2FA initialized successfully for user {UserId} (saved to database with IsEnabled = false)", command.UserId);

            return new InitializeTwoFactorAuthResponse
            {
                QrCodeUrl = qrCodeUrl,
                SecretKey = plaintextSecret
            };
        }
    }
} 