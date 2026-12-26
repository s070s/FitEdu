using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Application.Extensions;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;

namespace FitEdu.Application.ApiServices;

/// <inheritdoc cref="IAssistantTools"/>
/// <remarks>
/// Every query is AsNoTracking, scoped to the captured user, published-only for content,
/// and size-capped so each tool result stays compact (≤ ~1 KB) — the model gets summaries,
/// never raw records. The public per-tool methods exist so unit tests can call the data
/// logic directly without invoking AIFunctions.
/// </remarks>
public class AssistantTools(IApplicationDbContext db, IExerciseService exerciseService, TimeProvider timeProvider) : IAssistantTools
{
    private const int MaxListItems = 10;
    private const int MaxSearchResults = 5;
    private const int MaxDescriptionLength = 200;
    private const string ExercisePagePrefix = "/exercises/";
    private const string FilterValueSeparator = ", ";
    private static readonly CultureInfo Greek = CultureInfo.GetCultureInfo("el");

    /// <summary>
    /// The library's fixed primary-muscle values (English, lower case). The filter matches whole
    /// values only, so the small chat model is given the exact list rather than examples.
    /// </summary>
    public static readonly IReadOnlyList<string> MuscleFilterValues =
    [
        "abdominals", "abductors", "adductors", "biceps", "calves", "chest", "forearms", "glutes", "hamstrings",
        "lats", "lower back", "middle back", "neck", "quadriceps", "shoulders", "traps", "triceps"
    ];

    /// <summary>The library's fixed equipment values (English, lower case), matched whole.</summary>
    public static readonly IReadOnlyList<string> EquipmentFilterValues =
    [
        "bands", "barbell", "body only", "cable", "dumbbell", "e-z curl bar", "exercise ball", "foam roll",
        "kettlebells", "machine", "medicine ball", "other"
    ];

    // Declared after the two lists: static fields are initialised in the order they are written.
    private static readonly string SearchExercisesDescription =
        "Searches the exercise library by a word in the exercise name. muscle and equipment are optional exact filters "
        + "and always take an English value from these lists, even in a Greek conversation. "
        + $"muscle is one of: {string.Join(FilterValueSeparator, MuscleFilterValues)}. "
        + $"equipment is one of: {string.Join(FilterValueSeparator, EquipmentFilterValues)}. "
        + "For a broad area pick the closest value (for the back: lats, middle back or lower back). "
        + "query may be empty when a filter is given. maxResults is optional (default 5, max 5).";

    public IReadOnlyList<AITool> GetToolsForUser(string userId, string language)
    {
        // Defense in depth: the controller is [Authorize], but an empty identity must
        // never get a data-reading tool surface.
        if (string.IsNullOrWhiteSpace(userId))
            return [];

        var isEl = Localized.IsEl(language);

        return
        [
            AIFunctionFactory.Create(
                (CancellationToken ct) => GetMyEnrollmentsAsync(userId, isEl, ct),
                "get_my_enrollments",
                "Lists the programmes (courses) the current user has joined, with the dates they joined."),
            AIFunctionFactory.Create(
                (CancellationToken ct) => GetMyProgressAsync(userId, isEl, ct),
                "get_my_progress",
                "Shows the current user's progress in each programme (course) they joined: completed vs total lessons."),
            AIFunctionFactory.Create(
                (CancellationToken ct) => GetMyAssessmentResultsAsync(userId, isEl, ct),
                "get_my_assessment_results",
                "Lists the current user's most recent assessment submissions with dates."),
            AIFunctionFactory.Create(
                (CancellationToken ct) => GetSubscriptionStatusAsync(userId, ct),
                "get_subscription_status",
                "Returns the current user's subscription plan, tier and expiry."),
            AIFunctionFactory.Create(
                // Defaults mark an input as optional in the schema the model sees; without one,
                // a call that leaves the input out fails before the method runs.
                (string query, int? maxResults = null, CancellationToken ct = default) =>
                    SearchCoursesAsync(query, maxResults, isEl, ct),
                "search_courses",
                "Searches the published programmes (courses; πρόγραμμα in Greek) by a keyword in title or description. maxResults is optional (default 5, max 5)."),
            AIFunctionFactory.Create(
                (string query = "", string? muscle = null, string? equipment = null, int? maxResults = null,
                    CancellationToken ct = default) =>
                    SearchExercisesAsync(query, muscle, equipment, maxResults, language, ct),
                "search_exercises",
                SearchExercisesDescription),
            AIFunctionFactory.Create(
                (CancellationToken ct) => RecommendCoursesAsync(userId, isEl, ct),
                "recommend_courses",
                "Recommends published programmes (courses; πρόγραμμα in Greek) the current user has not joined yet, preferring the categories of the ones they have, easiest level first. Use it when the member asks which programme to start or do next."),
        ];
    }

    public async Task<List<EnrollmentInfo>> GetMyEnrollmentsAsync(string userId, bool isEl, CancellationToken cancellationToken = default)
    {
        return await db.Enrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.EnrolledAt)
            .Take(MaxListItems)
            .Select(e => new EnrollmentInfo(
                isEl ? (e.Course.TitleEl ?? e.Course.TitleEn) : e.Course.TitleEn,
                e.EnrolledAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProgressInfo>> GetMyProgressAsync(string userId, bool isEl, CancellationToken cancellationToken = default)
    {
        return await db.Enrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.EnrolledAt)
            .Take(MaxListItems)
            .Select(e => new ProgressInfo(
                isEl ? (e.Course.TitleEl ?? e.Course.TitleEn) : e.Course.TitleEn,
                e.Course.Modules.SelectMany(m => m.Lessons)
                    .Count(l => db.LessonCompletions.Any(lc => lc.UserId == userId && lc.LessonId == l.Id)),
                e.Course.Modules.SelectMany(m => m.Lessons).Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AssessmentResultInfo>> GetMyAssessmentResultsAsync(string userId, bool isEl, CancellationToken cancellationToken = default)
    {
        // Titles and dates only — raw answers never reach the model.
        return await db.AssessmentSubmissions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SubmittedAt)
            .Take(MaxSearchResults)
            .Select(s => new AssessmentResultInfo(
                isEl ? (s.AssessmentDefinition.TitleEl ?? s.AssessmentDefinition.TitleEn) : s.AssessmentDefinition.TitleEn,
                s.SubmittedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
            .ToListAsync(cancellationToken);
    }

    public async Task<SubscriptionInfo> GetSubscriptionStatusAsync(string userId, CancellationToken cancellationToken = default)
    {
        var active = await db.UserSubscriptions
            .AsNoTracking()
            .CurrentlyActive(timeProvider.GetUtcNow().UtcDateTime)
            .Where(us => us.UserId == userId)
            .Select(us => new
            {
                us.SubscriptionPlan.Name,
                us.SubscriptionPlan.Tier,
                us.ExpiresAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return active is null
            ? new SubscriptionInfo("Free", nameof(SubscriptionTier.Free), null)
            : new SubscriptionInfo(active.Name, active.Tier.ToString(), active.ExpiresAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    public async Task<List<CourseHit>> SearchCoursesAsync(string query, int? maxResults, bool isEl, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(maxResults ?? MaxSearchResults, 1, MaxSearchResults);
        var term = (query ?? string.Empty).Trim();
        if (term.Length == 0)
            return [];

        return await db.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished)
            .Where(c => c.TitleEn.Contains(term)
                || (c.TitleEl != null && c.TitleEl.Contains(term))
                || (c.DescriptionEn != null && c.DescriptionEn.Contains(term))
                || (c.DescriptionEl != null && c.DescriptionEl.Contains(term)))
            .OrderBy(c => c.TitleEn)
            .Take(take)
            .Select(c => new CourseHit(
                isEl ? (c.TitleEl ?? c.TitleEn) : c.TitleEn,
                LevelLabel(c.Level, isEl),
                Truncate(isEl ? (c.DescriptionEl ?? c.DescriptionEn) : c.DescriptionEn),
                c.RequiredTier.ToString()))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Searches the published exercise library by part of the name and/or an exact primary muscle
    /// and equipment value (the library stores them in lower case). Needs a name or a filter.
    /// </summary>
    public async Task<List<ExerciseHit>> SearchExercisesAsync(
        string query, string? muscle, string? equipment, int? maxResults, string language,
        CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(maxResults ?? MaxSearchResults, 1, MaxSearchResults);
        var filter = new ExerciseFilterDto(
            Search: NormalizeOptional(query),
            Muscle: NormalizeOptional(muscle)?.ToLowerInvariant(),
            Equipment: NormalizeOptional(equipment)?.ToLowerInvariant());

        var hasCriteria = filter.Search is not null || filter.Muscle is not null || filter.Equipment is not null;
        if (!hasCriteria)
            return [];

        // The library service already reads AsNoTracking and published-only; page 1 is the cap.
        var page = await exerciseService.GetPublishedExercisesAsync(1, take, language, filter, cancellationToken);

        var isEl = Localized.IsEl(language);
        return page.Items.Select(exercise => ToExerciseHit(exercise, isEl)).ToList();
    }

    /// <summary>
    /// In a Greek conversation the hit carries the site's Greek labels: left to translate the English
    /// keys itself, the model wrote «Καρποί» (wrists) for "quadriceps". English keeps the library values.
    /// </summary>
    private static ExerciseHit ToExerciseHit(ExerciseListItemDto exercise, bool isEl)
    {
        if (!isEl)
        {
            return new ExerciseHit(exercise.Name, exercise.Level, exercise.Equipment,
                string.Join(Exercise.MuscleSeparator, exercise.PrimaryMuscles), ExercisePagePrefix + exercise.Slug);
        }

        var muscles = exercise.PrimaryMuscles.Select(muscle => ExerciseLabels.LabelIn(ExerciseLabels.MusclePrefix, muscle, Greek));
        var equipment = exercise.Equipment is null ? null : ExerciseLabels.LabelIn(ExerciseLabels.EquipmentPrefix, exercise.Equipment, Greek);
        return new ExerciseHit(exercise.Name, ExerciseLabels.LabelIn(ExerciseLabels.LevelPrefix, exercise.Level, Greek), equipment,
            string.Join(Exercise.MuscleSeparator, muscles), ExercisePagePrefix + exercise.Slug);
    }

    public async Task<List<CourseHit>> RecommendCoursesAsync(string userId, bool isEl, CancellationToken cancellationToken = default)
    {
        var enrolledCourseIds = db.Enrollments
            .Where(e => e.UserId == userId)
            .Select(e => e.CourseId);

        var enrolledCategoryIds = db.Enrollments
            .Where(e => e.UserId == userId && e.Course.CategoryId != null)
            .Select(e => e.Course.CategoryId);

        var candidates = db.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished && !enrolledCourseIds.Contains(c.Id));

        var inMyCategories = await candidates
            .Where(c => c.CategoryId != null && enrolledCategoryIds.Contains(c.CategoryId))
            .OrderBy(c => c.Level).ThenBy(c => c.TitleEn)
            .Take(MaxSearchResults)
            .Select(c => new CourseHit(
                isEl ? (c.TitleEl ?? c.TitleEn) : c.TitleEn,
                LevelLabel(c.Level, isEl),
                Truncate(isEl ? (c.DescriptionEl ?? c.DescriptionEn) : c.DescriptionEn),
                c.RequiredTier.ToString()))
            .ToListAsync(cancellationToken);

        if (inMyCategories.Count > 0)
            return inMyCategories;

        // New user (or exhausted categories): any published course they don't have yet.
        return await candidates
            .OrderBy(c => c.Level).ThenBy(c => c.TitleEn)
            .Take(MaxSearchResults)
            .Select(c => new CourseHit(
                isEl ? (c.TitleEl ?? c.TitleEn) : c.TitleEn,
                LevelLabel(c.Level, isEl),
                Truncate(isEl ? (c.DescriptionEl ?? c.DescriptionEn) : c.DescriptionEn),
                c.RequiredTier.ToString()))
            .ToListAsync(cancellationToken);
    }

    /// <summary>The site's own level words, so the model does not translate the level itself.</summary>
    private static string LevelLabel(CourseLevel level, bool isEl) =>
        CourseRes.ResourceManager.GetString($"Level_{level}", isEl ? Greek : CultureInfo.InvariantCulture) ?? level.ToString();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Truncate(string? text) =>
        text is null || text.Length <= MaxDescriptionLength ? text : text[..MaxDescriptionLength] + "…";

    public sealed record EnrollmentInfo(string Course, string EnrolledOn);
    public sealed record ProgressInfo(string Course, int CompletedLessons, int TotalLessons);
    public sealed record AssessmentResultInfo(string Assessment, string SubmittedOn);
    public sealed record SubscriptionInfo(string Plan, string Tier, string? ExpiresOn);
    public sealed record CourseHit(string Title, string Level, string? Description, string RequiredTier);
    public sealed record ExerciseHit(string Name, string Level, string? Equipment, string PrimaryMuscles, string Page);
}
