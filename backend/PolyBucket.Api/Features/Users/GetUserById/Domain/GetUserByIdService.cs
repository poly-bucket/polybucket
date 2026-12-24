using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Users.GetUserById.Repository;

namespace PolyBucket.Api.Features.Users.GetUserById.Domain;

public class GetUserByIdService(IGetUserByIdRepository repository) : IGetUserByIdService
{
    public async Task<GetUserByIdResult> GetUserByIdAsync(GetUserByIdQuery query, CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByIdAsNoTrackingAsync(query.Id, cancellationToken);
        if (user == null)
        {
            throw new KeyNotFoundException($"User with ID {query.Id} not found");
        }

        var canViewSensitive = query.CanViewUserDetails
            || (query.RequestingUserId.HasValue && query.RequestingUserId.Value == user.Id);

        if (!user.IsProfilePublic && !canViewSensitive)
        {
            return new GetUserByIdResult
            {
                Username = user.Username,
                Email = null,
                FirstName = null,
                LastName = null
            };
        }

        var showEmail = canViewSensitive || user.ShowEmail;
        return new GetUserByIdResult
        {
            Email = showEmail ? user.Email : null,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Username = user.Username
        };
    }
}