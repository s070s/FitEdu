using FitEdu.Domain.Identity;

namespace FitEdu.Domain.Entities;

/// <summary>
/// Student's response to an AssessmentDefinition.
/// Stores answers and optional summary (no scoring - descriptive only).
/// </summary>
public class AssessmentSubmission
{
    public Guid Id { get; set; }

    public Guid AssessmentDefinitionId { get; set; }

    public required string UserId { get; set; }

    /// <summary>
    /// JSON containing the user's answers to the assessment questions.
    /// </summary>
    public required string AnswersJson { get; set; }

    /// <summary>
    /// Optional JSON summary for descriptive insights (not scoring).
    /// </summary>
    public string? SummaryJson { get; set; }

    /// <summary>
    /// The definition's schema at submit time, so the answers keep their questions after an admin edit.
    /// Not personal data, so it is not encrypted. Null on rows saved before it existed.
    /// </summary>
    public string? SchemaSnapshotJson { get; set; }

    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public AssessmentDefinition AssessmentDefinition { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;

    /// <summary>
    /// A stand-in for deleting a row by its id, so no answer is loaded or decrypted. The empty values only
    /// fill the required properties; a delete writes just the key.
    /// </summary>
    public static AssessmentSubmission IdOnly(Guid id) => new() { Id = id, UserId = string.Empty, AnswersJson = string.Empty };
}
