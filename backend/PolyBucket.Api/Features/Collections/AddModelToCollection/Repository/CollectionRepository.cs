using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.Collections.Domain;
using System;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.AddModelToCollection.Repository
{
    public class CollectionRepository(PolyBucketDbContext context) : ICollectionRepository
    {
        private readonly PolyBucketDbContext _context = context;

        public async Task<Collection?> GetCollectionByIdAsync(Guid id)
        {
            return await _context.Collections
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public Task<Model?> GetModelPrivacyInfoAsync(Guid modelId)
        {
            return _context.Models
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == modelId);
        }

        public async Task<bool> IsModelInCollectionAsync(Guid collectionId, Guid modelId)
        {
            return await _context.CollectionModels
                .AsNoTracking()
                .AnyAsync(cm => cm.CollectionId == collectionId && cm.ModelId == modelId);
        }

        public async Task AddModelToCollectionAsync(Guid collectionId, Guid modelId)
        {
            var collectionModel = new CollectionModel
            {
                CollectionId = collectionId,
                ModelId = modelId,
                AddedAt = DateTime.UtcNow
            };

            await _context.CollectionModels.AddAsync(collectionModel);
            await _context.SaveChangesAsync();
        }
    }
} 