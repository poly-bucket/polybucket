using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.ReportComment.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.Comments.ReportComment.Domain;

public interface IReportCommentService
{
    Task<ReportCommentResult> ReportAsync(Guid commentId, Guid reporterId, string reason, CancellationToken cancellationToken = default);
}

public sealed record ReportCommentResult(bool Success, bool NotFound);

public class ReportCommentService(
    IReportCommentRepository repository,
    ISiteModelAdvancedPolicy advancedPolicy,
    ICommentTargetAccessEvaluator targetAccess) : IReportCommentService
{
    public async Task<ReportCommentResult> ReportAsync(Guid commentId, Guid reporterId, string reason, CancellationToken cancellationToken = default)
    {
        var advanced = await advancedPolicy.GetSnapshotAsync(cancellationToken);
        if (!advanced.EnableModelReporting)
        {
            throw new UnauthorizedAccessException("Reporting is disabled on this site.");
        }

        if (advanced.RequireReportDetails && string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Report details are required.");
        }

        if (!await targetAccess.CanAccessCommentAsync(commentId, reporterId, cancellationToken))
        {
            return new ReportCommentResult(false, NotFound: true);
        }

        var reported = await repository.ReportCommentAsync(commentId, reporterId, reason, cancellationToken);
        return new ReportCommentResult(reported, NotFound: false);
    }
}
