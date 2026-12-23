using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Repository;
using PolyBucket.Database.Entities.SystemSettings;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Email;
using System.Security.Claims;

namespace PolyBucket.Api.Features.SystemSettings.UpdateSiteSettings.Domain
{
    public class UpdateSiteSettingsService(
        IUpdateSiteSettingsRepository repository,
        IPermissionService permissionService,
        ILogger<UpdateSiteSettingsService> logger,
        IHttpContextAccessor httpContextAccessor,
        ISitePrivacyState sitePrivacyState,
        ISiteBrandingState siteBrandingState,
        ISiteFederationPolicy siteFederationPolicy,
        IEmailSettingsResolver emailSettingsResolver) : IUpdateSiteSettingsService
    {
        private readonly IUpdateSiteSettingsRepository _repository = repository;
        private readonly IPermissionService _permissionService = permissionService;
        private readonly ILogger<UpdateSiteSettingsService> _logger = logger;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ISitePrivacyState _sitePrivacyState = sitePrivacyState;
        private readonly ISiteBrandingState _siteBrandingState = siteBrandingState;
        private readonly ISiteFederationPolicy _siteFederationPolicy = siteFederationPolicy;
        private readonly IEmailSettingsResolver _emailSettingsResolver = emailSettingsResolver;

        public async Task<UpdateSiteSettingsResponse> UpdateSiteSettingsAsync(UpdateSiteSettingsCommand request, CancellationToken cancellationToken = default)
        {
            try
            {
                var roleValidation = await ValidateDefaultUserRoleAsync(request.DefaultUserRole, cancellationToken);
                if (!roleValidation.IsValid)
                {
                    return new UpdateSiteSettingsResponse
                    {
                        Success = false,
                        Message = roleValidation.ErrorMessage,
                        NextStep = "site"
                    };
                }

                var systemSetup = await _repository.Context.SystemSetups.FirstOrDefaultAsync(cancellationToken);
                
                if (systemSetup == null)
                {
                    var createUserIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
                    var createUserId = Guid.Empty;
                    if (createUserIdClaim != null && Guid.TryParse(createUserIdClaim.Value, out var parsedUserId))
                    {
                        createUserId = parsedUserId;
                    }

                    systemSetup = new SystemSetup
                    {
                        Id = Guid.NewGuid(),
                        IsFirstTimeSetup = true,
                        IsAdminConfigured = false,
                        IsSiteConfigured = false,
                        IsStorageConfigured = false,
                        IsEmailConfigured = false,
                        IsModerationConfigured = false,
                        CreatedAt = DateTime.UtcNow,
                        CreatedById = createUserId,
                        UpdatedAt = DateTime.UtcNow,
                        UpdatedById = createUserId
                    };
                    
                    _repository.Context.SystemSetups.Add(systemSetup);
                }

                systemSetup.SiteName = request.SiteName;
                systemSetup.SiteDescription = request.SiteDescription;
                systemSetup.ContactEmail = request.ContactEmail;
                systemSetup.AllowPublicBrowsing = request.AllowPublicBrowsing;
                systemSetup.RequireLoginForUpload = request.RequireLoginForUpload;
                systemSetup.AllowUserRegistration = request.AllowUserRegistration;
                systemSetup.DisableEmailSettings = request.DisableEmailSettings;
                
                systemSetup.MaxFileSizeBytes = request.MaxFileSizeBytes;
                systemSetup.AllowedFileTypes = request.AllowedFileTypes;
                systemSetup.MaxFilesPerUpload = request.MaxFilesPerUpload;
                systemSetup.EnableFileCompression = request.EnableFileCompression;
                systemSetup.AutoGeneratePreviews = request.AutoGeneratePreviews;
                
                systemSetup.DefaultModelPrivacy = request.DefaultModelPrivacy;
                systemSetup.AutoApproveModels = request.AutoApproveModels;
                systemSetup.RequireModeration = request.RequireModeration;
                
                systemSetup.DefaultUserRole = request.DefaultUserRole.Trim();
                systemSetup.AllowCustomRoles = request.AllowCustomRoles;
                
                systemSetup.MaxFailedLoginAttempts = request.MaxFailedLoginAttempts;
                systemSetup.LockoutDurationMinutes = request.LockoutDurationMinutes;
                systemSetup.RequireStrongPasswords = request.RequireStrongPasswords;
                systemSetup.PasswordMinLength = request.PasswordMinLength;
                
                systemSetup.DefaultTheme = request.DefaultTheme;
                systemSetup.DefaultLanguage = request.DefaultLanguage;
                systemSetup.ShowAdvancedOptions = request.ShowAdvancedOptions;
                
                if (request.EnableFederation && string.IsNullOrWhiteSpace(request.InstanceName))
                {
                    return new UpdateSiteSettingsResponse
                    {
                        Success = false,
                        Message = "Instance name is required when federation is enabled.",
                        NextStep = "site"
                    };
                }

                systemSetup.EnableFederation = request.EnableFederation;
                systemSetup.InstanceName = request.InstanceName;
                systemSetup.InstanceDescription = request.InstanceDescription;
                systemSetup.AdminContact = request.AdminContact ?? string.Empty;
                if (request.EnableFederation && string.IsNullOrWhiteSpace(systemSetup.FederationInviteCode))
                {
                    systemSetup.FederationInviteCode = FederationInviteCodeUtility.Generate();
                }
                
                systemSetup.IsSiteConfigured = true;
                systemSetup.IsModerationConfigured = true;
                systemSetup.UpdatedAt = DateTime.UtcNow;
                
                var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
                {
                    systemSetup.UpdatedById = userId;
                }
                else
                {
                    systemSetup.UpdatedById = Guid.Empty;
                }

                await _repository.Context.SaveChangesAsync(cancellationToken);
                _sitePrivacyState.Invalidate();
                _siteBrandingState.Invalidate();
                _siteFederationPolicy.Invalidate();
                _emailSettingsResolver.Invalidate();
                
                _logger.LogInformation("Site settings updated successfully by user {UserId}", 
                    userIdClaim?.Value ?? "unknown");

                return new UpdateSiteSettingsResponse
                {
                    Success = true,
                    Message = "Site settings updated successfully",
                    NextStep = "storage"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update site settings");
                return new UpdateSiteSettingsResponse
                {
                    Success = false,
                    Message = "Failed to update site settings. Please try again.",
                    NextStep = "site"
                };
            }
        }

        private async Task<(bool IsValid, string ErrorMessage)> ValidateDefaultUserRoleAsync(
            string defaultUserRole,
            CancellationToken cancellationToken)
        {
            var roleName = string.IsNullOrWhiteSpace(defaultUserRole) ? "User" : defaultUserRole.Trim();
            var role = await _repository.Context.Roles
                .AsNoTracking()
                .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(r => r.Name == roleName, cancellationToken);

            if (role == null)
            {
                return (false, $"Default user role '{roleName}' does not exist.");
            }

            var grantedPermissions = role.RolePermissions
                .Where(rp => rp.IsGranted)
                .Select(rp => rp.Permission.Name)
                .ToList();

            if (!grantedPermissions.Any(IsPrivilegedDefaultUserPermission))
            {
                return (true, string.Empty);
            }

            var callerIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(callerIdClaim, out var callerId))
            {
                return (false, "A privileged default user role requires role-management permission.");
            }

            if (await _permissionService.HasPermissionAsync(callerId, PermissionConstants.ADMIN_MANAGE_ROLES))
            {
                return (true, string.Empty);
            }

            return (false, "Setting a privileged default user role requires admin.manage.roles permission.");
        }

        private static bool IsPrivilegedDefaultUserPermission(string permissionName) =>
            permissionName.StartsWith("admin.", StringComparison.OrdinalIgnoreCase)
            || permissionName.StartsWith("moderation.", StringComparison.OrdinalIgnoreCase)
            || permissionName.StartsWith("plugin.", StringComparison.OrdinalIgnoreCase)
            || string.Equals(permissionName, PermissionConstants.API_ADMIN_ACCESS, StringComparison.OrdinalIgnoreCase);
    }
}