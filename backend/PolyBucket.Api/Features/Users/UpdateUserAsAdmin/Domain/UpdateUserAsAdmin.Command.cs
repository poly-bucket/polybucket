namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

public class UpdateUserAsAdminCommand
{
    public Guid ActorUserId { get; set; }
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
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
    public Guid PrimaryRoleId { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}
