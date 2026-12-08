using FitEdu.Application.Common;
using FitEdu.Application.DTOs;

namespace FitEdu.Application.ApiInterfaces;

/// <summary>
/// Student-facing assessment discovery and submission, gated by subscription entitlements.
/// </summary>
public interface IAssessmentService
{
    Task<ServiceResult<PagedResult<AssessmentDefinitionDto>>> GetPublishedAssessmentsAsync(
        string userId, int page, int pageSize, string lang, Guid? categoryId = null, string? search = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AssessmentDefinitionDto>> GetAssessmentAsync(
        string userId, Guid id, string lang, CancellationToken cancellationToken = default);

    Task<ServiceResult<AssessmentSubmissionDto>> SubmitAssessmentAsync(
        string userId, Guid id, SubmitAssessmentRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<AssessmentSubmissionDto>> GetMySubmissionsAsync(string userId, int page, int pageSize, string sortBy, string sortDir, string lang, CancellationToken cancellationToken = default);

    /// <summary>The ids of the assessments the member has submitted at least once, each once.</summary>
    Task<IReadOnlyList<Guid>> GetMyCompletedIdsAsync(string userId, CancellationToken cancellationToken = default);
}
