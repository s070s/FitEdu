using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Web.Extensions;
using System.Security.Claims;

namespace FitEdu.Web.Controllers;

/// <summary>
/// Student-facing assessment endpoints.
/// </summary>
[ApiController]
[Route("api/assessments")]
[Authorize]
[Tags("Assessments")]
[Produces("application/json", "application/problem+json")]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public class AssessmentsController(IAssessmentService assessmentService) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("User ID not found");

    /// <summary>
    /// Get a paged list of published assessments.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<AssessmentDefinitionDto>>> GetPublishedAssessments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string lang = "en",
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagingParams.Normalize(page, pageSize);

        var result = await assessmentService.GetPublishedAssessmentsAsync(UserId, page, pageSize, lang, categoryId, search, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Get a specific published assessment by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AssessmentDefinitionDto>> GetAssessment(Guid id, [FromQuery] string lang = "en", CancellationToken cancellationToken = default)
    {
        var result = await assessmentService.GetAssessmentAsync(UserId, id, lang, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Submit answers for an assessment. Needs the member's consent (api/profile/health-consent).
    /// </summary>
    [HttpPost("{id:guid}/submit")]
    [NotWhileImpersonating]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<AssessmentSubmissionDto>> SubmitAssessment(Guid id, [FromBody] SubmitAssessmentRequest request, CancellationToken cancellationToken = default)
    {
        var result = await assessmentService.SubmitAssessmentAsync(UserId, id, request, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Get current user's assessment submissions (history).
    /// </summary>
    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<AssessmentSubmissionDto>>> GetMySubmissions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "submittedat",
        [FromQuery] string sortDir = "desc",
        [FromQuery] string lang = "en",
        CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagingParams.Normalize(page, pageSize);

        var submissions = await assessmentService.GetMySubmissionsAsync(UserId, page, pageSize, sortBy, sortDir, lang, cancellationToken);
        return Ok(submissions);
    }

    /// <summary>
    /// Get the ids of the assessments the current user has submitted at least once.
    /// </summary>
    [HttpGet("mine/completed")]
    public async Task<ActionResult<IReadOnlyList<Guid>>> GetMyCompletedIds(CancellationToken cancellationToken = default)
    {
        var ids = await assessmentService.GetMyCompletedIdsAsync(UserId, cancellationToken);
        return Ok(ids);
    }
}
