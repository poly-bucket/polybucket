using PolyBucket.Database.Common;
using PolyBucket.Database.Entities.Users;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Authentication;
using System;
using System.Collections.Generic;

namespace PolyBucket.Database.Entities.Models
{
    public class User : Auditable
    {
        public string Email { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Bio { get; set; }
        public string Salt { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public Guid? RoleId { get; set; }
        public virtual Role? Role { get; set; }
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        public string? Country { get; set; }
        public bool IsBanned { get; set; } = false;
        public DateTime? BannedAt { get; set; }
        public Guid? BannedByUserId { get; set; }
        public virtual User? BannedByUser { get; set; }
        public string? BanReason { get; set; }
        public DateTime? BanExpiresAt { get; set; }
        public bool HasCompletedFirstTimeSetup { get; set; } = false;
        public bool RequiresPasswordChange { get; set; } = false;
        public string? Avatar { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime? EmailVerifiedAt { get; set; }
        public string? PendingEmail { get; set; }
        public DateTime? RecoveryCodesGeneratedAt { get; set; }
        public DateTime? RecoveryCodesAcknowledgedAt { get; set; }
        public string? ProtectedPendingRecoveryCodesPayload { get; set; }
        public virtual ICollection<AccountRecoveryCode> AccountRecoveryCodes { get; set; } = new List<AccountRecoveryCode>();
        
        // Social media links
        public string? WebsiteUrl { get; set; }
        public string? TwitterUrl { get; set; }
        public string? InstagramUrl { get; set; }
        public string? YouTubeUrl { get; set; }
        
        // Privacy settings
        public bool IsProfilePublic { get; set; } = true;
        public bool ShowEmail { get; set; } = false;
        public bool ShowLastLogin { get; set; } = false;
        public bool ShowStatistics { get; set; } = true;
        
        public virtual ICollection<UserLogin> Logins { get; set; } = new List<UserLogin>();
        public virtual UserSettings Settings { get; set; } = null!;
        public virtual ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
        public virtual TwoFactorAuth? TwoFactorAuth { get; set; }

        public string? RemoteInstanceId { get; set; }
        public string? RemoteUserId { get; set; }
        public bool IsFederated { get; set; } = false;
        public bool CanLogin { get; set; } = true;
        public DateTime? LastFederationSync { get; set; }
    }
} 