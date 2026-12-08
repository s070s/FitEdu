using Microsoft.AspNetCore.Components;
using FitEdu.Shared.Resources.Messages;
using FitEdu.Web.Consumers;
using FitEdu.Web.Extensions;
using FitEdu.Application.DTOs;
using System.Globalization;

namespace FitEdu.Web.Pages;

public partial class AdminAssessmentSubmissions
{
    [Parameter]
    public Guid AssessmentId
    {
        get; set;
    }

    [Inject] private IAdminAssessmentConsumer AssessmentConsumer { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;
    [Inject] private ILogger<AdminAssessmentSubmissions> _logger { get; set; } = default!;

    private PagedResult<AssessmentSubmissionListItemDto>? _pagedResult;
    private int _page = 1;
    private int _pageSize = 10;
    private static readonly int[] PageSizeOptions = [10, 25, 50, 100];
    private string errorMessage = string.Empty;
    private string _sortBy = "submittedat";
    private string _sortDir = "desc";
    private Guid? expandedSubmissionId;
    private string? assessmentTitle;

    private static string CurrentLang =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "el" ? "el" : "en";

    protected override async Task OnInitializedAsync()
    {
        try
        {
            // Load the assessment definition once to get its title
            var definition = await AssessmentConsumer.GetAssessmentAsync(AssessmentId);

            if (definition != null)
            {
                assessmentTitle = AdminText.Pick(definition.TitleEn, definition.TitleEl);
            }
        }
        catch (Exception ex)
        {
            LogDefinitionLoadFailed(_logger, ex);
            errorMessage = ErrorMessagesRes.UnexpectedErrorTryAgain;
        }

        await LoadSubmissions();
    }

    private async Task OnSort(string columnKey)
    {
        if (_sortBy == columnKey)
            _sortDir = _sortDir == "asc" ? "desc" : "asc";
        else
        {
            _sortBy = columnKey;
            _sortDir = "asc";
        }
        _page = 1;
        await LoadSubmissions();
    }

    private async Task LoadSubmissions()
    {
        try
        {
            _pagedResult = await AssessmentConsumer.GetSubmissionsAsync(AssessmentId, _page, _pageSize, _sortBy, _sortDir, CurrentLang)
                ?? new PagedResult<AssessmentSubmissionListItemDto>([], 0, _page, _pageSize);
        }
        catch (Exception ex)
        {
            LogSubmissionsLoadFailed(_logger, ex);
            errorMessage = ErrorMessagesRes.UnexpectedErrorTryAgain;
            _pagedResult = new PagedResult<AssessmentSubmissionListItemDto>([], 0, _page, _pageSize);
        }
    }

    private async Task OnPageSizeChanged(int size)
    {
        _pageSize = size;
        _page = 1;
        await LoadSubmissions();
    }

    private async Task GoToPage(int page)
    {
        _page = page;
        await LoadSubmissions();
    }

    private void ToggleAnswers(Guid submissionId)
    {
        expandedSubmissionId = expandedSubmissionId == submissionId ? null : submissionId;
    }

    private void GoBack()
    {
        Nav.NavigateTo("/admin/assessments");
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Error loading the assessment definition for its submissions page.")]
    private static partial void LogDefinitionLoadFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error loading assessment submissions.")]
    private static partial void LogSubmissionsLoadFailed(ILogger logger, Exception exception);
}
