using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Repository;

public class SetFileTypeUploadLimitsRepository(PolyBucketDbContext context) : ISetFileTypeUploadLimitsRepository
{
    private readonly PolyBucketDbContext _context = context;

    public async Task<IReadOnlyList<FileTypeSettings>> GetFileTypesByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
    {
        var idList = ids.Distinct().ToList();
        return await _context.FileTypeSettings
            .Where(ft => idList.Contains(ft.Id) && ft.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FileTypeSettings>> GetAllFileTypesAsync(CancellationToken cancellationToken)
    {
        return await _context.FileTypeSettings
            .Where(ft => ft.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _context.SaveChangesAsync(cancellationToken);
}
