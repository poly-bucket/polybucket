using System;
using System.Threading;
using System.Threading.Tasks;

using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Database.Entities.Reports;

namespace PolyBucket.Api.Features.Comments.ReportComment.Repository;

public interface IReportCommentRepository
{
    Task<bool> ReportCommentAsync(
        Guid commentId,
        Guid reporterId,
        ReportReason reason,
        string description,
        CancellationToken cancellationToken = default);
}

public class ReportCommentRepository(IEnhancedCommentsPlugin plugin) : IReportCommentRepository
{
    public Task<bool> ReportCommentAsync(
        Guid commentId,
        Guid reporterId,
        ReportReason reason,
        string description,
        CancellationToken cancellationToken = default) =>
        plugin.ReportCommentAsync(commentId, reporterId, reason, description);
}