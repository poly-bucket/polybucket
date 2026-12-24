using System;

namespace PolyBucket.Api.Features.Users.GetUserById.Domain;

public class GetUserByIdQuery
{
    public Guid Id { get; set; }
    public Guid? RequestingUserId { get; set; }
    public bool CanViewUserDetails { get; set; }
}

public class GetUserByIdResult
{
    public string? Email { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Username { get; set; } = null!;
}