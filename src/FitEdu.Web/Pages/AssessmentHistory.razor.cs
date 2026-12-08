using Microsoft.AspNetCore.Components;
using FitEdu.Web.Consumers;
using FitEdu.Application.DTOs;
using System.Globalization;

namespace FitEdu.Web.Pages;

public partial class AssessmentHistory
{
    [Inject] private IAssessmentConsumer AssessmentConsumer { get; set; } = default!;
    [Inject] private ILogger<AssessmentHistory> _logger { get; set; } = default!;

    private PagedResult<AssessmentSubmissionDto>? pagedResult;
    private AssessmentSubmissionDto? latestSubmission;
    private AssessmentSubmissionDto? selectedSubmission;
    private int currentPage = 1;
    private int pageSize = 10;
    private static readonly int[] PageSizeOptions = [10, 25, 50];
    private string _sortBy = "submittedat";
    private string _sortDir = "desc";

    private static string CurrentLang =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "el" ? "el" : "en";

    protected override async Task OnInitializedAsync()
    {
        await LoadSubmissions();
        // The initial load is submittedat desc, so its first row is the latest submission;
        // captured once here, the card stays stable across later sorting/paging.
        latestSubmission = pagedResult?.Items.FirstOrDefault();
    }

    private async Task LoadSubmissions()
    {
        try
        {
            pagedResult = await AssessmentConsumer.GetMySubmissionsAsync(currentPage, pageSize, _sortBy, _sortDir, CurrentLang)
                ?? new PagedResult<AssessmentSubmissionDto>([], 0, currentPage, pageSize);
        }
        catch (Exception ex)
        {
            LogSubmissionsLoadFailed(_logger, ex);
            pagedResult = new PagedResult<AssessmentSubmissionDto>([], 0, currentPage, pageSize);
        }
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
        currentPage = 1;
        await LoadSubmissions();
    }

    private async Task OnPageSizeChanged(int size)
    {
        pageSize = size;
        currentPage = 1;
        await LoadSubmissions();
    }

    private async Task PreviousPage()
    {
        if (currentPage > 1)
        {
            currentPage--;
            await LoadSubmissions();
        }
    }

    private async Task NextPage()
    {
        if (pagedResult is { HasNextPage: true })
        {
            currentPage++;
            await LoadSubmissions();
        }
    }

    private void ViewSubmission(Guid id)
    {
        selectedSubmission = pagedResult?.Items.FirstOrDefault(s => s.Id == id)
            ?? (latestSubmission?.Id == id ? latestSubmission : null);
    }

    private void CloseModal()
    {
        selectedSubmission = null;
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Error loading assessment submissions.")]
    private static partial void LogSubmissionsLoadFailed(ILogger logger, Exception exception);
}
