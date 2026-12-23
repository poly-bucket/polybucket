using System;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Domain;
using PolyBucket.Api.Features.Comments.ReportComment.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Reports;

namespace PolyBucket.Api.Features.Comments.ReportComment.Domain;

public interface IReportCommentService
{
    Task<ReportCommentResult> ReportAsync(
        Guid commentId,
        Guid reporterId,
        ReportReason reason,
        string description,
        CancellationToken cancellationToken = default);
}

public sealed record ReportCommentResult(bool Success, bool NotFound);

public class ReportCommentService(
    IReportCommentRepository repository,
    ISiteModelAdvancedPolicy advancedPolicy,
    ICommentTargetAccessEvaluator targetAccess) : IReportCommentService
{
    public async Task<ReportCommentResult> ReportAsync(
        Guid commentId,
        Guid reporterId,
        ReportReason reason,
        string description,
        CancellationToken cancellationToken = default)
    {
        var advanced = await advancedPolicy.GetSnapshotAsync(cancellationToken);
        if (!advanced.EnableModelReporting)
        {
            throw new UnauthorizedAccessException("Reporting is disabled on this site.");
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (advanced.RequireReportDetails && string.IsNullOrWhiteSpace(trimmedDescription))
        {
            throw new ArgumentException("Report details are required.");
        }

        if (!await targetAccess.CanAccessCommentAsync(commentId, reporterId, cancellationToken))
        {
            return new ReportCommentResult(false, NotFound: true);
        }

        var reported = await repository.ReportCommentAsync(commentId, reporterId, reason, trimmedDescription, cancellationToken);
        return new ReportCommentResult(reported, NotFound: false);
    }
}