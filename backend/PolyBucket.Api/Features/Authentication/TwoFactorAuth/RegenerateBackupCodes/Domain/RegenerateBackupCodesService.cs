using Microsoft.Extensions.Logging;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.Authentication.Domain;
using PolyBucket.Api.Features.Authentication.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using TwoFactorAuthDomain = PolyBucket.Database.Entities.Authentication;

namespace PolyBucket.Api.Features.Authentication.TwoFactorAuth.RegenerateBackupCodes.Domain
{
    public interface IRegenerateBackupCodesService
    {
        Task<IEnumerable<string>> RegenerateBackupCodesAsync(TwoFactorAuthDomain.TwoFactorAuth twoFactorAuth, bool existingBackupCodesAlreadyRemovedFromDatabase = false);
    }

    public class RegenerateBackupCodesService : IRegenerateBackupCodesService
    {
        private readonly ILogger<RegenerateBackupCodesService> _logger;
        private readonly PolyBucketDbContext _dbContext;
        private readonly ITwoFactorBackupCodeService _backupCodeService;
        private readonly TwoFactorAuthSettings _settings;

        public RegenerateBackupCodesService(
            ILogger<RegenerateBackupCodesService> logger,
            PolyBucketDbContext dbContext,
            ITwoFactorBackupCodeService backupCodeService)
        {
            _logger = logger;
            _dbContext = dbContext;
            _backupCodeService = backupCodeService;
            _settings = new TwoFactorAuthSettings();
        }

        public Task<IEnumerable<string>> RegenerateBackupCodesAsync(TwoFactorAuthDomain.TwoFactorAuth twoFactorAuth, bool existingBackupCodesAlreadyRemovedFromDatabase = false)
        {
            _logger.LogInformation("RegenerateBackupCodesService.RegenerateBackupCodesAsync: Regenerating backup codes for user {UserId}", twoFactorAuth.UserId);

            if (!existingBackupCodesAlreadyRemovedFromDatabase)
            {
                twoFactorAuth.BackupCodes.Clear();
            }
            
            var backupCodes = _backupCodeService.GenerateUniqueCodes(_settings.BackupCodeCount);
            var utcNow = DateTime.UtcNow;

            foreach (var code in backupCodes)
            {
                var backupCodeEntity = new TwoFactorAuthDomain.BackupCode
                {
                    Id = Guid.NewGuid(),
                    TwoFactorAuthId = twoFactorAuth.Id,
                    Code = _backupCodeService.ProtectForStorage(code),
                    IsUsed = false,
                    CreatedAt = utcNow,
                    CreatedById = twoFactorAuth.UserId,
                    UpdatedAt = utcNow,
                    UpdatedById = twoFactorAuth.UserId,
                    Version = 1
                };

                if (existingBackupCodesAlreadyRemovedFromDatabase)
                {
                    _dbContext.BackupCodes.Add(backupCodeEntity);
                }
                else
                {
                    twoFactorAuth.BackupCodes.Add(backupCodeEntity);
                }
            }
            
            // Update the main entity
            twoFactorAuth.UpdatedAt = DateTime.UtcNow;
            twoFactorAuth.UpdatedById = twoFactorAuth.UserId;
            
            _logger.LogInformation("RegenerateBackupCodesService.RegenerateBackupCodesAsync: Generated {Count} new backup codes for user {UserId}", backupCodes.Count, twoFactorAuth.UserId);
            return Task.FromResult<IEnumerable<string>>(backupCodes);
        }
    }
} 