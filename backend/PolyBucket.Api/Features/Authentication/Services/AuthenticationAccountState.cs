using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Authentication.Services;

public static class AuthenticationAccountState
{
    public const string InvalidCredentialsMessage = "Invalid credentials";

    public static bool CanAuthenticate(User? user)
    {
        if (user == null || user.DeletedAt != null || !user.CanLogin)
        {
            return false;
        }

        if (!user.IsBanned)
        {
            return true;
        }

        return user.BanExpiresAt.HasValue && user.BanExpiresAt.Value <= DateTime.UtcNow;
    }

    public static void EnsureCanAuthenticate(User user)
    {
        if (!CanAuthenticate(user))
        {
            throw new UnauthorizedAccessException(InvalidCredentialsMessage);
        }
    }
}