using System.ComponentModel.DataAnnotations;
using FitEdu.Domain.Enums;

namespace FitEdu.Application.DTOs;

/// <summary>
/// DTO for assessment definition (template).
/// </summary>
public record AssessmentDefinitionDto(
    Guid Id,
    string Key,
    string Title,
    string? Description,
    string SchemaJson,
    bool IsPublished,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? PublishedAt,
    Guid? CategoryId = null,
    string? CategoryName = null,
    SubscriptionTier RequiredTier = SubscriptionTier.Free
);

/// <summary>
/// DTO for creating or updating an assessment definition. When <paramref name="NewCategoryName"/> is
/// non-blank it wins over <paramref name="CategoryId"/> and a category is get-or-created by
/// case-insensitive name match. <paramref name="RowVersion"/> is the version the editor loaded; an update
/// that sends it is refused with 409 when another admin saved the assessment since.
/// </summary>
public record SaveAssessmentDefinitionRequest(
    [Required, MaxLength(100)] string Key,
    // DQ-3: TitleEn/TitleEl capped to match AssessmentDefinitionConfiguration's column
    // length (200) — a longer value would pass this check and then throw a SQL truncation
    // error on SaveChanges.
    [Required, MaxLength(200)] string TitleEn,
    [MaxLength(200)] string? TitleEl,
    [MaxLength(1000)] string? DescriptionEn,
    [MaxLength(1000)] string? DescriptionEl,
    // DB-8: matches AssessmentDefinitionConfiguration's column MaxLength(100_000).
    [Required, MaxLength(100_000)] string SchemaJson,
    Guid? CategoryId = null,
    [MaxLength(100)] string? NewCategoryName = null,
    [EnumDataType(typeof(SubscriptionTier))] SubscriptionTier RequiredTier = SubscriptionTier.Free,
    byte[]? RowVersion = null
);

/// <summary>
/// Admin DTO for assessment definition with dual-language fields.
/// </summary>
public record AdminAssessmentDefinitionDto(
    Guid Id,
    string Key,
    string TitleEn,
    string? TitleEl,
    string? DescriptionEn,
    string? DescriptionEl,
    string SchemaJson,
    bool IsPublished,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? PublishedAt,
    Guid? CategoryId = null,
    string? CategoryNameEn = null,
    SubscriptionTier RequiredTier = SubscriptionTier.Free,
    byte[]? RowVersion = null
);

/// <summary>
/// One answer of a submission as a page shows it: the question's label and the answer, both in the reader's language.
/// </summary>
/// <param name="QuestionId">The question's id in the schema.</param>
/// <param name="Label">The question's label (the id for an answer the schema has no question for).</param>
/// <param name="Value">The answer; a choice or multi-select option is shown in the reader's language.</param>
public record AssessmentAnswerRowDto(string QuestionId, string Label, string Value);

/// <summary>
/// DTO for assessment submission by a student. <paramref name="Answers"/> is filled by the history list
/// (null right after submit).
/// </summary>
public record AssessmentSubmissionDto(
    Guid Id,
    Guid AssessmentDefinitionId,
    string AssessmentTitle,
    string AnswersJson,
    string? SummaryJson,
    DateTimeOffset SubmittedAt,
    string? CategoryName = null,
    IReadOnlyList<AssessmentAnswerRowDto>? Answers = null
);

/// <summary>
/// Request to submit assessment answers.
/// </summary>
public record SubmitAssessmentRequest(
    [Required, MaxLength(50_000)] string AnswersJson,
    [MaxLength(20_000)] string? SummaryJson
);

/// <summary>
/// Assessment definition list item for admin view.
/// </summary>
public record AssessmentDefinitionListItemDto(
    Guid Id,
    string Key,
    string Title,
    bool IsPublished,
    int SubmissionCount,
    DateTimeOffset CreatedAt,
    string? CategoryNameEn = null,
    SubscriptionTier RequiredTier = SubscriptionTier.Free,
    string? TitleEl = null,
    string? CategoryNameEl = null
);

/// <summary>
/// Assessment submission list item for admin view.
/// </summary>
public record AssessmentSubmissionListItemDto(
    Guid Id,
    string UserId,
    string UserEmail,
    string UserDisplayName,
    string AnswersJson,
    string? SummaryJson,
    DateTimeOffset SubmittedAt,
    IReadOnlyList<AssessmentAnswerRowDto>? Answers = null
);
