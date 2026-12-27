using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.Reports.Domain;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Reports.SubmitReport.Repository
{
    public class SubmitReportRepository(PolyBucketDbContext context) : ISubmitReportRepository
    {
        private readonly PolyBucketDbContext _context = context;

        public Task<bool> HasUnresolvedReportAsync(
            Guid reporterId,
            ReportType type,
            Guid targetId,
            CancellationToken cancellationToken = default)
        {
            return _context.Reports
                .AsNoTracking()
                .AnyAsync(
                    r => r.ReporterId == reporterId
                        && r.Type == type
                        && r.TargetId == targetId
                        && !r.IsResolved,
                    cancellationToken);
        }

        public Task<Guid?> GetTargetOwnerIdAsync(
            ReportType type,
            Guid targetId,
            CancellationToken cancellationToken = default)
        {
            return type switch
            {
                ReportType.Model => _context.Models
                    .AsNoTracking()
                    .Where(m => m.Id == targetId)
                    .Select(m => (Guid?)m.AuthorId)
                    .FirstOrDefaultAsync(cancellationToken),
                ReportType.Comment => _context.EnhancedComments
                    .AsNoTracking()
                    .Where(c => c.Id == targetId)
                    .Select(c => (Guid?)c.AuthorId)
                    .FirstOrDefaultAsync(cancellationToken),
                _ => Task.FromResult<Guid?>(null)
            };
        }

        public async Task<Report> CreateAsync(Report report, CancellationToken cancellationToken = default)
        {
            _context.Reports.Add(report);
            await _context.SaveChangesAsync(cancellationToken);
            return report;
        }
    }
}
