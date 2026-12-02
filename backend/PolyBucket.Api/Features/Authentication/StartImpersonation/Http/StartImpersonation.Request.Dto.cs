using System.ComponentModel.DataAnnotations;

namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Http;

public class StartImpersonationRequest
{
    [Required]
    public Guid UserId { get; set; }
}
