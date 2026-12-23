using System.ComponentModel.DataAnnotations;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Reports;

namespace PolyBucket.Api.Features.Comments.ReportComment.Http;

public class ReportCommentRequest
{
    [Required]
    public ReportReason Reason { get; set; }

    [StringLength(CommentLimits.MaxReasonLength)]
    public string Description { get; set; } = string.Empty;
}