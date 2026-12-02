using PolyBucket.Api.Features.Users.Domain;

namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

public enum UpdateUserAsAdminStatus
{
    Success,
    Invalid,
    Forbidden,
    NotFound,
    Conflict
}

public class UpdateUserAsAdminResult
{
    public UpdateUserAsAdminStatus Status { get; init; }
    public string? Message { get; init; }
    public AdminUserDetails? User { get; init; }

    public static UpdateUserAsAdminResult Success(AdminUserDetails user) =>
        new() { Status = UpdateUserAsAdminStatus.Success, User = user };

    public static UpdateUserAsAdminResult Fail(UpdateUserAsAdminStatus status, string message) =>
        new() { Status = status, Message = message };
}
