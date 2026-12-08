using FitEdu.Application.DTOs;

namespace FitEdu.Web.Consumers;

/// <summary>
/// HTTP consumer for the admin assessment management API.
/// </summary>
public class AdminAssessmentConsumer(HttpClient http, FitEdu.Web.Services.ApiTokenProvider tokenProvider) : ApiClientBase(http, tokenProvider), IAdminAssessmentConsumer
{
    public Task<PagedResult<AssessmentDefinitionListItemDto>?> GetAssessmentsAsync(int page = 1, int pageSize = 10, string sortBy = "createdat", string sortDir = "desc", string? search = null)
    {
        var url = $"api/admin/assessments?page={page}&pageSize={pageSize}&sortBy={sortBy}&sortDir={sortDir}";
        if (!string.IsNullOrWhiteSpace(search))
            url += $"&search={Uri.EscapeDataString(search)}";
        return GetAsync<PagedResult<AssessmentDefinitionListItemDto>>(url);
    }

    public Task<AdminAssessmentDefinitionDto?> GetAssessmentAsync(Guid id)
        => GetAsync<AdminAssessmentDefinitionDto>($"api/admin/assessments/{id}");

    public Task<ApiSaveResult<AdminAssessmentDefinitionDto>> CreateAssessmentAsync(SaveAssessmentDefinitionRequest request)
        => PostJsonSavedAsync<SaveAssessmentDefinitionRequest, AdminAssessmentDefinitionDto>("api/admin/assessments", request);

    public Task<ApiSaveResult<AdminAssessmentDefinitionDto>> UpdateAssessmentAsync(Guid id, SaveAssessmentDefinitionRequest request)
        => PutJsonSavedAsync<SaveAssessmentDefinitionRequest, AdminAssessmentDefinitionDto>($"api/admin/assessments/{id}", request);

    public Task<bool> DeleteAssessmentAsync(Guid id)
        => DeleteAsync($"api/admin/assessments/{id}");

    public Task<bool> PublishAssessmentAsync(Guid id)
        => ActionAsync($"api/admin/assessments/{id}/publish");

    public Task<bool> UnpublishAssessmentAsync(Guid id)
        => ActionAsync($"api/admin/assessments/{id}/unpublish");

    public Task<PagedResult<AssessmentSubmissionListItemDto>?> GetSubmissionsAsync(Guid id, int page = 1, int pageSize = 10, string sortBy = "submittedat", string sortDir = "desc", string lang = "en")
        => GetAsync<PagedResult<AssessmentSubmissionListItemDto>>($"api/admin/assessments/{id}/submissions?page={page}&pageSize={pageSize}&sortBy={sortBy}&sortDir={sortDir}&lang={lang}");
}
