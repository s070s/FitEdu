using FitEdu.Domain.Entities;

namespace FitEdu.Domain.Extensions;

public static class AssessmentSubmissionSearchExtensions
{
    /// <summary>
    /// Applies server-side sorting to an assessment-submission query.
    /// Shared by the admin per-assessment submissions table (user/email/submittedat)
    /// and the student assessment history (title/category/submittedat).
    /// Same pattern as <see cref="UserSearchExtensions"/>: a switch expression keeps
    /// EF Core SQL translation intact, and every branch ends with a stable
    /// .ThenBy(Id) tie-breaker so ordering is deterministic across pages.
    /// The "user" sort orders by the name the admin page shows: the display name, else first name then last name.
    /// Unknown keys fall through to the pre-sorting default: SubmittedAt descending.
    /// With <paramref name="isEl"/> the "title" and "category" sorts order by the Greek name (English where none),
    /// the text the Greek history list shows.
    /// </summary>
    public static IQueryable<AssessmentSubmission> ApplySort(
        this IQueryable<AssessmentSubmission> query, string? sortBy, string? sortDir, bool isEl = false)
    {
        var ordered = (sortBy?.ToLowerInvariant(), sortDir?.ToLowerInvariant()) switch
        {
            ("user", "desc") => query.OrderByDescending(s => s.User.DisplayName ?? (s.User.FirstName + " " + s.User.LastName)),
            ("user", _) => query.OrderBy(s => s.User.DisplayName ?? (s.User.FirstName + " " + s.User.LastName)),
            ("email", "desc") => query.OrderByDescending(s => s.User.Email),
            ("email", _) => query.OrderBy(s => s.User.Email),
            ("title", "desc") when isEl => query.OrderByDescending(s => s.AssessmentDefinition.TitleEl ?? s.AssessmentDefinition.TitleEn),
            ("title", "desc") => query.OrderByDescending(s => s.AssessmentDefinition.TitleEn),
            ("title", _) when isEl => query.OrderBy(s => s.AssessmentDefinition.TitleEl ?? s.AssessmentDefinition.TitleEn),
            ("title", _) => query.OrderBy(s => s.AssessmentDefinition.TitleEn),
            ("category", "desc") when isEl => query.OrderByDescending(s =>
                s.AssessmentDefinition.Category != null ? (s.AssessmentDefinition.Category.NameEl ?? s.AssessmentDefinition.Category.NameEn) : null),
            ("category", "desc") => query.OrderByDescending(s =>
                s.AssessmentDefinition.Category != null ? s.AssessmentDefinition.Category.NameEn : null),
            ("category", _) when isEl => query.OrderBy(s =>
                s.AssessmentDefinition.Category != null ? (s.AssessmentDefinition.Category.NameEl ?? s.AssessmentDefinition.Category.NameEn) : null),
            ("category", _) => query.OrderBy(s =>
                s.AssessmentDefinition.Category != null ? s.AssessmentDefinition.Category.NameEn : null),
            ("submittedat", "asc") => query.OrderBy(s => s.SubmittedAt),
            _ => query.OrderByDescending(s => s.SubmittedAt),
        };
        return ordered.ThenBy(s => s.Id);
    }
}
