using FitEdu.Domain.Enums;


namespace FitEdu.Domain.Entities;

/// <summary>
/// Defines a self-assessment template (e.g. goals, training readiness) with its questions and structure.
/// Admins create and publish these; students submit responses via AssessmentSubmission.
/// </summary>
public class AssessmentDefinition : AuditableEntity, IPublishable
{
    public Guid Id
    {
        get; set;
    }

    /// <summary>
    /// Unique identifier key (e.g., "goal_clarity_v1").
    /// </summary>
    public required string Key
    {
        get; set;
    }

    /// <summary>
    /// Display title for the assessment (English).
    /// </summary>
    public required string TitleEn
    {
        get; set;
    }

    /// <summary>
    /// Display title for the assessment (Greek). Falls back to English when null.
    /// </summary>
    public string? TitleEl
    {
        get; set;
    }

    /// <summary>
    /// Optional description explaining the assessment purpose (English).
    /// </summary>
    public string? DescriptionEn
    {
        get; set;
    }

    /// <summary>
    /// Optional description explaining the assessment purpose (Greek). Falls back to English when null.
    /// </summary>
    public string? DescriptionEl
    {
        get; set;
    }

    /// <summary>
    /// JSON schema defining sections, questions, question types, and options.
    /// Flexible format to support various assessment structures.
    /// </summary>
    public required string SchemaJson
    {
        get; set;
    }

    /// <summary>
    /// Minimum subscription tier a member needs to open and submit this assessment (a lower tier gets
    /// a 403 on both). The list shows the tier as a badge on the card. Default is Free.
    /// </summary>
    public SubscriptionTier RequiredTier { get; set; } = SubscriptionTier.Free;

    /// <summary>
    /// Optional category classification. Null means uncategorized.
    /// </summary>
    public Guid? CategoryId
    {
        get; set;
    }

    public Category? Category
    {
        get; set;
    }

    // Navigation
    public ICollection<AssessmentSubmission> Submissions { get; set; } = [];

    /// <summary>
    /// Whether the item is visible to the public.
    /// </summary>
    public bool IsPublished { get; set; }

    /// <summary>
    /// When the item was first published. Null while it is a draft.
    /// </summary>
    public DateTimeOffset? PublishedAt { get; set; }
}
