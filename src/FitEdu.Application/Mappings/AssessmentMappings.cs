using System.Linq.Expressions;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;

namespace FitEdu.Application.Mappings;

/// <summary>
/// Shared assessment entity→DTO mappers (MAINT-1). The student-facing definition projection
/// existed as two byte-identical 11-field copies in AssessmentService, the admin DTO three
/// times in AdminAssessmentsController, and the submission DTO twice — one home each now. The submission
/// rows (student and admin) also build their answer rows here.
/// Expression-returning members stay EF-translatable for in-query use; the plain extensions
/// serve post-materialization call sites. Keep each pair's field order in sync.
/// </summary>
public static class AssessmentMappings
{
    /// <summary>Student view of a definition, language-resolved. For IQueryable.Select.</summary>
    public static Expression<Func<AssessmentDefinition, AssessmentDefinitionDto>> StudentProjection(bool isEl) =>
        a => new AssessmentDefinitionDto(
            a.Id,
            a.Key,
            isEl ? (a.TitleEl ?? a.TitleEn) : a.TitleEn,
            isEl ? (a.DescriptionEl ?? a.DescriptionEn) : a.DescriptionEn,
            a.SchemaJson,
            a.IsPublished,
            a.CreatedAt,
            a.UpdatedAt,
            a.PublishedAt,
            a.CategoryId,
            a.CategoryId == null ? null : (isEl ? (a.Category!.NameEl ?? a.Category.NameEn) : a.Category!.NameEn),
            a.RequiredTier);

    /// <summary>Admin view (both languages). Category name is passed in because the three
    /// call sites resolve it differently (navigation vs a separate lookup after save).</summary>
    public static AdminAssessmentDefinitionDto ToAdminDto(this AssessmentDefinition a, string? categoryNameEn) =>
        new(a.Id, a.Key, a.TitleEn, a.TitleEl, a.DescriptionEn, a.DescriptionEl, a.SchemaJson,
            a.IsPublished, a.CreatedAt, a.UpdatedAt, a.PublishedAt, a.CategoryId, categoryNameEn, a.RequiredTier, a.RowVersion);

    /// <summary>
    /// A submission DTO with the schema its answer rows are built from. The rows are built in memory
    /// (<see cref="WithAnswers(SubmissionWithSchema{AssessmentSubmissionDto}, bool)"/>) because they read JSON,
    /// which no query translates. <paramref name="SchemaJson"/> is null when no schema was selected.
    /// </summary>
    public sealed record SubmissionWithSchema<T>(T Submission, string? SchemaJson);

    /// <summary>Student history row (title and category in the reader's language, with category), for IQueryable.Select.
    /// The schema is the snapshot taken at submit time, else the definition's current one (rows saved before
    /// snapshots); the definition's publish state and tier are not looked at.</summary>
    public static Expression<Func<AssessmentSubmission, SubmissionWithSchema<AssessmentSubmissionDto>>> SubmissionProjection(bool isEl) =>
        s => new SubmissionWithSchema<AssessmentSubmissionDto>(
            new AssessmentSubmissionDto(
                s.Id,
                s.AssessmentDefinitionId,
                isEl ? (s.AssessmentDefinition.TitleEl ?? s.AssessmentDefinition.TitleEn) : s.AssessmentDefinition.TitleEn,
                s.AnswersJson,
                s.SummaryJson,
                s.SubmittedAt,
                s.AssessmentDefinition.Category != null
                    ? (isEl ? (s.AssessmentDefinition.Category.NameEl ?? s.AssessmentDefinition.Category.NameEn) : s.AssessmentDefinition.Category.NameEn)
                    : null),
            s.SchemaSnapshotJson ?? s.AssessmentDefinition.SchemaJson);

    /// <summary>Admin submission row for IQueryable.Select. Only the snapshot is selected: every row of the
    /// admin list belongs to one definition, whose current schema the caller reads once for rows without one.</summary>
    public static readonly Expression<Func<AssessmentSubmission, SubmissionWithSchema<AssessmentSubmissionListItemDto>>> AdminSubmissionProjection =
        s => new SubmissionWithSchema<AssessmentSubmissionListItemDto>(
            new AssessmentSubmissionListItemDto(
                s.Id,
                s.UserId,
                s.User.Email ?? "N/A",
                s.User.DisplayName ?? $"{s.User.FirstName} {s.User.LastName}",
                s.AnswersJson,
                s.SummaryJson,
                s.SubmittedAt),
            s.SchemaSnapshotJson);

    /// <summary>The student row with its answer rows built from the selected schema.</summary>
    public static AssessmentSubmissionDto WithAnswers(this SubmissionWithSchema<AssessmentSubmissionDto> row, bool isEl) =>
        row.Submission with { Answers = AssessmentAnswerRows.Build(row.Submission.AnswersJson, row.SchemaJson, isEl) };

    /// <summary>The admin row with its answer rows built from its snapshot, else <paramref name="currentSchemaJson"/>.</summary>
    public static AssessmentSubmissionListItemDto WithAnswers(
        this SubmissionWithSchema<AssessmentSubmissionListItemDto> row, string currentSchemaJson, bool isEl) =>
        row.Submission with { Answers = AssessmentAnswerRows.Build(row.Submission.AnswersJson, row.SchemaJson ?? currentSchemaJson, isEl) };

    /// <summary>Post-materialization variant (e.g. right after submit, where the definition
    /// entity is already in hand and no category is needed).</summary>
    public static AssessmentSubmissionDto ToDto(this AssessmentSubmission s, string assessmentTitle) =>
        new(s.Id, s.AssessmentDefinitionId, assessmentTitle, s.AnswersJson, s.SummaryJson, s.SubmittedAt);
}
