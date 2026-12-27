using PolyBucket.Api.Features.Reports.Domain;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Reports.SubmitReport.Repository
{
    public interface ISubmitReportRepository
    {
        Task<bool> HasUnresolvedReportAsync(Guid reporterId, ReportType type, Guid targetId, CancellationToken cancellationToken = default);
        Task<Guid?> GetTargetOwnerIdAsync(ReportType type, Guid targetId, CancellationToken cancellationToken = default);
        Task<Report> CreateAsync(Report report, CancellationToken cancellationToken = default);
    }
}
