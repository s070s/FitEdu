using FitEdu.Application.DTOs;

namespace FitEdu.Web.Consumers;

/// <summary>
/// Client consumer for admin assessment management API operations.
/// </summary>
public interface IAdminAssessmentConsumer
{
    Task<PagedResult<AssessmentDefinitionListItemDto>?> GetAssessmentsAsync(int page = 1, int pageSize = 10, string sortBy = "createdat", string sortDir = "desc", string? search = null);
    Task<AdminAssessmentDefinitionDto?> GetAssessmentAsync(Guid id);
    Task<ApiSaveResult<AdminAssessmentDefinitionDto>> CreateAssessmentAsync(SaveAssessmentDefinitionRequest request);
    Task<ApiSaveResult<AdminAssessmentDefinitionDto>> UpdateAssessmentAsync(Guid id, SaveAssessmentDefinitionRequest request);
    Task<bool> DeleteAssessmentAsync(Guid id);
    Task<bool> PublishAssessmentAsync(Guid id);
    Task<bool> UnpublishAssessmentAsync(Guid id);
    Task<PagedResult<AssessmentSubmissionListItemDto>?> GetSubmissionsAsync(Guid id, int page = 1, int pageSize = 10, string sortBy = "submittedat", string sortDir = "desc", string lang = "en");
}
