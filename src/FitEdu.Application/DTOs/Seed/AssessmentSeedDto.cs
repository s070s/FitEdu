namespace FitEdu.Application.DTOs;

/// <summary>
/// DTO for seeding assessment definitions from JSON files.
/// </summary>
public sealed class AssessmentSeedDto
{
    public required string Key
    {
        get; init;
    }
    public required string Title
    {
        get; init;
    }
    public string? TitleEl
    {
        get; init;
    }
    public string? Description
    {
        get; init;
    }
    public string? DescriptionEl
    {
        get; init;
    }
    public string? Category
    {
        get; init;
    }

    /// <summary>Greek category name; fills Category.NameEl when the category has none yet.</summary>
    public string? CategoryEl
    {
        get; init;
    }
    public required string SchemaJson
    {
        get; init;
    }

    /// <summary>Subscription tier name (Free, Plus, Pro); an unknown value means Free.</summary>
    public string RequiredTier { get; init; } = "Free";
    public bool IsPublished
    {
        get; init;
    }
    public DateTimeOffset? CreatedAt
    {
        get; init;
    }
    public DateTimeOffset? PublishedAt
    {
        get; init;
    }
}
