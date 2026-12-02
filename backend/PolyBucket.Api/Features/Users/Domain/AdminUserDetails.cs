using System;
using System.Collections.Generic;

namespace PolyBucket.Api.Features.Users.Domain;

public class AdminUserDetails
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PendingEmail { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Bio { get; set; }
    public string? Country { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? TwitterUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? YouTubeUrl { get; set; }
    public bool IsProfilePublic { get; set; }
    public bool ShowEmail { get; set; }
    public bool ShowLastLogin { get; set; }
    public bool ShowStatistics { get; set; }
    public Guid? PrimaryRoleId { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
    public bool IsBanned { get; set; }
    public bool IsFederated { get; set; }
}
