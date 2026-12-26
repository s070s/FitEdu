using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Application.DTOs;
using FitEdu.Application.Mappings;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Extensions;
using FitEdu.Shared.Resources.Messages;
using System.Text.Json;

namespace FitEdu.Application.ApiServices;

/// <summary>
/// Student-facing assessment discovery and submission.
/// </summary>
public partial class AssessmentService(
    IApplicationDbContext db,
    ISubscriptionService subscriptionService,
    IHealthConsentService healthConsentService,
    IMemoryCache cache,
    ILogger<AssessmentService> logger) : IAssessmentService
{
    public async Task<ServiceResult<PagedResult<AssessmentDefinitionDto>>> GetPublishedAssessmentsAsync(
        string userId, int page, int pageSize, string lang, Guid? categoryId = null, string? search = null,
        CancellationToken cancellationToken = default)
    {
        var userStatus = await subscriptionService.GetUserStatusAsync(userId, cancellationToken);
        if (userStatus.Features?.AssessmentAccess != true)
            return ServiceResult<PagedResult<AssessmentDefinitionDto>>.Forbidden(error: ErrorMessagesRes.AssessmentAccessRequiresPlus);

        var isEl = Localized.IsEl(lang);

        var query = db.AssessmentDefinitions
            .AsNoTracking()
            .Where(a => a.IsPublished);

        if (categoryId is { } catId)
            query = query.Where(a => a.CategoryId == catId);

        if (LikeSearch.ContainsPattern(search) is { } term)
        {
            // EF.Functions.Like translates to a LIKE predicate; the pattern escapes %, _ and [ (P07-16).
            // Explicit ToLower() is dropped — SQL Server's default CI_AS collation
            // makes LIKE case-insensitive.
            const string escape = LikeSearch.EscapeCharacter;
            query = query.Where(a =>
                EF.Functions.Like(a.TitleEn, term, escape) || (a.TitleEl != null && EF.Functions.Like(a.TitleEl, term, escape)) ||
                (a.DescriptionEn != null && EF.Functions.Like(a.DescriptionEn, term, escape)) ||
                (a.DescriptionEl != null && EF.Functions.Like(a.DescriptionEl, term, escape)));
        }

        // P07-10: the Greek list is in Greek title order (an assessment without a Greek title sorts by its English one).
        query = isEl
            ? query.OrderBy(a => a.TitleEl ?? a.TitleEn)
            : query.OrderBy(a => a.TitleEn);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(AssessmentMappings.StudentProjection(isEl))
            .ToListAsync(cancellationToken);

        // Resolve dual-language schema to single-language for student view.
        // Cached per (assessmentId, lang) — avoids re-allocating JsonDocument/MemoryStream on every page load.
        var resolved = items.Select(a => a with { SchemaJson = GetCachedResolvedSchema(a.Id, a.SchemaJson, isEl) }).ToList();

        return ServiceResult<PagedResult<AssessmentDefinitionDto>>.Ok(
            new PagedResult<AssessmentDefinitionDto>(resolved, totalCount, page, pageSize));
    }

    public async Task<ServiceResult<AssessmentDefinitionDto>> GetAssessmentAsync(
        string userId, Guid id, string lang, CancellationToken cancellationToken = default)
    {
        var userStatus = await subscriptionService.GetUserStatusAsync(userId, cancellationToken);
        if (userStatus.Features?.AssessmentAccess != true)
            return ServiceResult<AssessmentDefinitionDto>.Forbidden(error: ErrorMessagesRes.AssessmentAccessRequiresPlus);

        var isEl = Localized.IsEl(lang);

        var assessment = await db.AssessmentDefinitions
            .AsNoTracking()
            .Where(a => a.Id == id && a.IsPublished)
            .Select(AssessmentMappings.StudentProjection(isEl))
            .FirstOrDefaultAsync(cancellationToken);

        if (assessment == null)
            return ServiceResult<AssessmentDefinitionDto>.NotFound();

        // BIZ-5: a lower tier cannot open it, the same refusal as submitting.
        if (userStatus.Tier < assessment.RequiredTier)
            return ServiceResult<AssessmentDefinitionDto>.Forbidden(error: ResourceFormat.Fill(ErrorMessagesRes.AssessmentRequiresTierFormat, TierLabels.Name(assessment.RequiredTier)));

        // Resolve dual-language schema to single-language for student view (cache hit likely after list page)
        var resolved = assessment with { SchemaJson = GetCachedResolvedSchema(assessment.Id, assessment.SchemaJson, isEl) };

        return ServiceResult<AssessmentDefinitionDto>.Ok(resolved);
    }

    public async Task<ServiceResult<AssessmentSubmissionDto>> SubmitAssessmentAsync(
        string userId, Guid id, SubmitAssessmentRequest request, CancellationToken cancellationToken = default)
    {
        var assessment = await db.AssessmentDefinitions
            .Where(a => a.Id == id && a.IsPublished)
            .FirstOrDefaultAsync(cancellationToken);

        if (assessment == null)
            return ServiceResult<AssessmentSubmissionDto>.NotFound(error: ErrorMessagesRes.AssessmentNotFoundOrUnpublished);

        // Check subscription features and tier
        var userStatus = await subscriptionService.GetUserStatusAsync(userId, cancellationToken);
        if (userStatus.Features?.AssessmentAccess != true)
            return ServiceResult<AssessmentSubmissionDto>.Forbidden(error: ErrorMessagesRes.AssessmentAccessRequiresPlus);
        if (userStatus.Tier < assessment.RequiredTier)
            return ServiceResult<AssessmentSubmissionDto>.Forbidden(error: ResourceFormat.Fill(ErrorMessagesRes.AssessmentRequiresTierFormat, TierLabels.Name(assessment.RequiredTier)));

        // COMP-7: the answers can be health data, so nothing is stored without the member's own consent.
        if (!await healthConsentService.IsGivenAsync(userId, cancellationToken))
            return ServiceResult<AssessmentSubmissionDto>.Forbidden(error: ErrorMessagesRes.HealthConsentRequired);

        // DQ-2 / P07-7: reject answers that aren't well-formed, reference a question id that doesn't exist on
        // this assessment, don't fit their question (rating scale, options) or leave a required question
        // unanswered — instead of persisting whatever was posted and only finding out when rendering history.
        if (!AssessmentAnswerCheck.Matches(request.AnswersJson, assessment.SchemaJson) ||
            !AssessmentAnswerCheck.IsObjectOrNull(request.SummaryJson))
            return ServiceResult<AssessmentSubmissionDto>.BadRequest(error: ErrorMessagesRes.AssessmentAnswersInvalid);

        var submission = new AssessmentSubmission
        {
            Id = Guid.NewGuid(),
            AssessmentDefinitionId = id,
            UserId = userId,
            // P07-10: a choice given as Greek option text is stored as the English option.
            AnswersJson = AssessmentAnswerRows.ToCanonical(request.AnswersJson, assessment.SchemaJson),
            SummaryJson = request.SummaryJson,
            // P07-4: the answers keep their questions when an admin edits the definition later.
            SchemaSnapshotJson = assessment.SchemaJson,
            SubmittedAt = DateTimeOffset.UtcNow
        };

        db.AssessmentSubmissions.Add(submission);
        await db.SaveChangesAsync(cancellationToken);

        // The consent may have been withdrawn in another window while this was saved.
        if (!await healthConsentService.IsGivenAsync(userId, CancellationToken.None))
        {
            db.AssessmentSubmissions.Remove(submission);
            try
            {
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (DbUpdateConcurrencyException)
            {
                // The withdrawal has already deleted it.
            }
            return ServiceResult<AssessmentSubmissionDto>.Forbidden(error: ErrorMessagesRes.HealthConsentRequired);
        }

        return ServiceResult<AssessmentSubmissionDto>.Ok(submission.ToDto(assessment.TitleEn));
    }

    public async Task<PagedResult<AssessmentSubmissionDto>> GetMySubmissionsAsync(
        string userId, int page, int pageSize, string sortBy, string sortDir, string lang, CancellationToken cancellationToken = default)
    {
        var isEl = Localized.IsEl(lang);

        var query = db.AssessmentSubmissions
            .AsNoTracking()
            .Where(s => s.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .ApplySort(sortBy, sortDir, isEl)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(AssessmentMappings.SubmissionProjection(isEl))
            .ToListAsync(cancellationToken);

        // P07-4: the labels come from the schema the member answered, whatever the definition says now.
        var rows = items.Select(item => item.WithAnswers(isEl)).ToList();

        return new PagedResult<AssessmentSubmissionDto>(rows, totalCount, page, pageSize, sortBy, sortDir);
    }

    public async Task<IReadOnlyList<Guid>> GetMyCompletedIdsAsync(string userId, CancellationToken cancellationToken = default) =>
        await db.AssessmentSubmissions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => s.AssessmentDefinitionId)
            .Distinct()
            .ToListAsync(cancellationToken);

    /// Returns cached resolved schema JSON, or computes and caches it on miss.
    /// Key: (assessmentId, "en"|"el", fingerprint of the schema JSON). Every admin change to the definition
    /// evicts its entries (AssessmentSchemaCache.Evict); the fingerprint keeps an entry written from an old
    /// schema after an eviction from being served for the changed schema; the 30 minute TTL bounds the rest.
    private string GetCachedResolvedSchema(Guid assessmentId, string schemaJson, bool isEl) =>
        AssessmentSchemaCache.GetOrResolve(cache, assessmentId, schemaJson, isEl,
            () => ResolveSchemaJsonByLang(assessmentId, schemaJson, isEl));

    /// <summary>
    /// Resolves dual-language schema JSON to a single-language format for the student view.
    /// Handles both flat {"questions":[...]} and sectioned {"sections":[{"questions":[...]}]} schemas.
    /// The output always carries every question in one flat "questions" array (the submission
    /// check and the history page read it). A sectioned schema also gets a "sections" array of
    /// {"id","title","questionIds"} so the form can show one section per step with its title.
    /// Each Greek key (titleEl, labelEl, optionsEl, minLabelEl, maxLabelEl) replaces its English
    /// partner when the language is Greek and the Greek value is present.
    /// </summary>
    private string ResolveSchemaJsonByLang(Guid assessmentId, string schemaJson, bool isEl)
    {
        try
        {
            using var doc = JsonDocument.Parse(schemaJson);
            var root = doc.RootElement;

            using var ms = new MemoryStream();
            using var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = false });
            writer.WriteStartObject();

            // Copy root properties (id, version, etc.); the title is localized, questions are rewritten below.
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name is "questions" or "sections" or "title" or "titleEl")
                    continue;
                prop.WriteTo(writer);
            }

            WriteLocalizedString(writer, root, "title", "title", isEl);
            WriteSectionOutline(writer, root, isEl);

            writer.WritePropertyName("questions");
            writer.WriteStartArray();
            foreach (var question in AssessmentSchemaQuestions.CollectQuestions(root))
                WriteResolvedQuestion(writer, question, isEl);
            writer.WriteEndArray();

            writer.WriteEndObject();
            writer.Flush();
            return System.Text.Encoding.UTF8.GetString(ms.ToArray());
        }
        catch (Exception ex)
        {
            // DQ-4: include the assessment id — this is the only signal an operator gets that a
            // specific assessment's schema is corrupt (students still see the raw original JSON).
            LogSchemaLanguageResolveFailed(logger, ex, assessmentId);
            return schemaJson;
        }
    }

    /// Writes "sections": [{"id","title","questionIds"}] for a sectioned schema; a flat schema has none.
    private static void WriteSectionOutline(Utf8JsonWriter writer, JsonElement schemaRoot, bool isEl)
    {
        if (!schemaRoot.TryGetProperty("sections", out var sections) || sections.ValueKind != JsonValueKind.Array)
            return;

        writer.WritePropertyName("sections");
        writer.WriteStartArray();
        foreach (var section in sections.EnumerateArray())
        {
            writer.WriteStartObject();
            if (section.TryGetProperty("id", out var sectionId))
            {
                writer.WritePropertyName("id");
                sectionId.WriteTo(writer);
            }
            WriteLocalizedString(writer, section, "title", "title", isEl);
            WriteQuestionIds(writer, section);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }

    private static void WriteQuestionIds(Utf8JsonWriter writer, JsonElement section)
    {
        writer.WritePropertyName("questionIds");
        writer.WriteStartArray();
        if (section.TryGetProperty("questions", out var questions) && questions.ValueKind == JsonValueKind.Array)
        {
            foreach (var question in questions.EnumerateArray())
            {
                if (question.TryGetProperty("id", out var questionId) && questionId.ValueKind == JsonValueKind.String)
                    writer.WriteStringValue(questionId.GetString());
            }
        }
        writer.WriteEndArray();
    }

    /// Writes one question with its label, options and rating end labels in the page language.
    private static void WriteResolvedQuestion(Utf8JsonWriter writer, JsonElement question, bool isEl)
    {
        writer.WriteStartObject();
        foreach (var property in question.EnumerateObject())
        {
            // Every text that has a language variant is written once, after this loop.
            if (property.Name is "label" or "labelEn" or "labelEl"
                or "options" or "optionsEn" or "optionsEl"
                or "minLabel" or "minLabelEl" or "maxLabel" or "maxLabelEl" or "titleEl")
                continue;
            property.WriteTo(writer);
        }

        // "labelEn"/"optionsEn" come from older editor saves, "label"/"options" from seeds.
        var labelSource = question.TryGetProperty("labelEn", out _) ? "labelEn" : "label";
        WriteLocalizedString(writer, question, labelSource, "label", isEl);
        WriteLocalizedOptions(writer, question, isEl);
        WriteLocalizedString(writer, question, "minLabel", "minLabel", isEl);
        WriteLocalizedString(writer, question, "maxLabel", "maxLabel", isEl);
        writer.WriteEndObject();
    }

    /// Writes <paramref name="outputName"/> from the "…El" key when Greek and present, else from
    /// <paramref name="englishName"/>. Writes nothing when neither key holds a string.
    private static void WriteLocalizedString(
        Utf8JsonWriter writer, JsonElement source, string englishName, string outputName, bool isEl)
    {
        var greekName = (englishName.EndsWith("En", StringComparison.Ordinal) ? englishName[..^2] : englishName) + "El";
        var greek = isEl ? ReadString(source, greekName) : null;
        var value = string.IsNullOrWhiteSpace(greek) ? ReadString(source, englishName) : greek;
        if (value is null)
            return;

        writer.WriteString(outputName, value);
    }

    private static void WriteLocalizedOptions(Utf8JsonWriter writer, JsonElement question, bool isEl)
    {
        var englishName = question.TryGetProperty("optionsEn", out _) ? "optionsEn" : "options";
        var hasGreek = isEl
            && question.TryGetProperty("optionsEl", out var greekOptions)
            && greekOptions.ValueKind == JsonValueKind.Array
            && greekOptions.GetArrayLength() > 0;
        var sourceName = hasGreek ? "optionsEl" : englishName;
        if (!question.TryGetProperty(sourceName, out var options))
            return;

        writer.WritePropertyName("options");
        options.WriteTo(writer);
    }

    private static string? ReadString(JsonElement source, string propertyName) =>
        source.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to resolve schema JSON by language for assessment {AssessmentId}; returning original.")]
    private static partial void LogSchemaLanguageResolveFailed(ILogger logger, Exception exception, Guid assessmentId);
}
