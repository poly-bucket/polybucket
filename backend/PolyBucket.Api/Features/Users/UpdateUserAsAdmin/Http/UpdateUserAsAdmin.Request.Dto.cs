using System.ComponentModel.DataAnnotations;

namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Http;

public class UpdateUserAsAdminRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [StringLength(100)]
    public string? FirstName { get; set; }

    [StringLength(100)]
    public string? LastName { get; set; }

    [StringLength(500)]
    public string? Bio { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }

    [StringLength(500)]
    public string? WebsiteUrl { get; set; }

    [StringLength(500)]
    public string? TwitterUrl { get; set; }

    [StringLength(500)]
    public string? InstagramUrl { get; set; }

    [StringLength(500)]
    public string? YouTubeUrl { get; set; }

    public bool IsProfilePublic { get; set; }

    public bool ShowEmail { get; set; }

    public bool ShowLastLogin { get; set; }

    public bool ShowStatistics { get; set; }

    [Required]
    public Guid PrimaryRoleId { get; set; }

    [Required]
    public List<Guid> RoleIds { get; set; } = new();
}
