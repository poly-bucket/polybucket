using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Users.GetUserLikedModels.Repository;

namespace PolyBucket.Api.Features.Users.GetUserLikedModels.Domain;

public class GetUserLikedModelsService(
    IGetUserLikedModelsRepository repository,
    PolyBucketDbContext dbContext,
    IThumbnailUrlResolver thumbnailUrlResolver) : IGetUserLikedModelsService
{
    public async Task<GetUserLikedModelsResult> GetUserLikedModelsAsync(GetUserLikedModelsQuery query, CancellationToken cancellationToken = default)
    {
        if (query.UserId == Guid.Empty && !string.IsNullOrWhiteSpace(query.Username))
        {
            var user = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == query.Username, cancellationToken);

            if (user == null)
            {
                throw new KeyNotFoundException($"User with username {query.Username} not found");
            }

            query.UserId = user.Id;
        }

        if (query.UserId == Guid.Empty)
        {
            throw new ArgumentException("UserId or Username must be provided");
        }

        var result = await repository.GetUserLikedModelsAsync(query, cancellationToken);
        var models = new List<UserLikedModelListItemDto>();
        foreach (var model in result.Models)
        {
            model.ThumbnailUrl = await thumbnailUrlResolver.ResolveAsync(
                model.Id,
                model.Privacy,
                model.ThumbnailUrl,
                cancellationToken);
            models.Add(model);
        }

        result.Models = models;
        return result;
    }
}
