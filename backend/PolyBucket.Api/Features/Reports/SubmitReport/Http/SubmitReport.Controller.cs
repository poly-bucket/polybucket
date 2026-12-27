using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading;
using System.Threading.Tasks;
using System;
using System.Security.Claims;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Reports.SubmitReport.Domain;

namespace PolyBucket.Api.Features.Reports.SubmitReport.Http
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class SubmitReportController(ISubmitReportService submitReportService) : ControllerBase
    {
        private readonly ISubmitReportService _submitReportService = submitReportService;

        /// <summary>
        /// Submits a user report when site reporting is enabled.
        /// </summary>
        [HttpPost]
        [EnableRateLimiting(RequestSecurityServiceCollectionExtensions.ReportSubmissionPolicy)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> SubmitReport([FromBody] SubmitReportRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                    throw new UnauthorizedAccessException("User ID not found in token"));

                var report = await _submitReportService.SubmitReportAsync(
                    request.Type,
                    request.TargetId,
                    userId,
                    request.Reason,
                    request.Description,
                    cancellationToken);

                return Ok(report);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
