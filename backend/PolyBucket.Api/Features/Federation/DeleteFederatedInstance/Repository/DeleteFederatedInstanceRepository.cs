using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;

namespace PolyBucket.Api.Features.Federation.DeleteFederatedInstance.Repository;

public class DeleteFederatedInstanceRepository(PolyBucketDbContext context, IStorageService storageService) : IDeleteFederatedInstanceRepository
{
    public Task<FederatedInstance?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.FederatedInstances.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var instance = await context.FederatedInstances.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (instance == null)
        {
            return;
        }

        var stagedWithCopies = await context.FederatedModels
            .Where(m => m.FederatedInstanceId == id
                && m.Direction == FederationDirection.Incoming
                && m.LocalModelId != null)
            .Select(m => m.LocalModelId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var authorIds = new HashSet<Guid>();

        foreach (var localModelId in stagedWithCopies)
        {
            var model = await context.Models
                .Include(m => m.Files)
                .FirstOrDefaultAsync(m => m.Id == localModelId, cancellationToken);
            if (model == null)
            {
                continue;
            }

            authorIds.Add(model.AuthorId);

            var keys = model.Files.Select(f => f.Path).ToList();
            if (!string.IsNullOrWhiteSpace(model.ThumbnailUrl))
            {
                keys.Add(model.ThumbnailUrl);
            }

            if (!string.IsNullOrWhiteSpace(model.FileUrl))
            {
                keys.Add(model.FileUrl);
            }

            foreach (var key in keys.Distinct(StringComparer.Ordinal))
            {
                try
                {
                    await storageService.DeleteAsync(key, cancellationToken);
                }
                catch
                {
                }
            }

            context.Models.Remove(model);
        }

        await context.SaveChangesAsync(cancellationToken);

        foreach (var authorId in authorIds)
        {
            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == authorId, cancellationToken);
            if (user == null || user.CanLogin || !user.IsFederated)
            {
                continue;
            }

            var remainingModels = await context.Models.AnyAsync(m => m.AuthorId == authorId && m.DeletedAt == null, cancellationToken);
            if (!remainingModels)
            {
                context.Users.Remove(user);
            }
        }

        context.FederatedInstances.Remove(instance);
        await context.SaveChangesAsync(cancellationToken);
    }
}