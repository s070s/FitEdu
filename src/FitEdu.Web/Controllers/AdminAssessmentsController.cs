using Ganss.Xss;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using FitEdu.Application.ApiServices;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Application.Mappings;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Extensions;
using FitEdu.Application.DTOs;
using FitEdu.Shared.Resources.Messages;
using System.Security.Claims;


namespace FitEdu.Web.Controllers;

/// <summary>
/// Admin endpoints for managing assessment definitions.
/// </summary>
[ApiController]
[Route("api/admin/assessments")]
[Authorize(Policy = "AdminOnly")]
[Tags("Admin · Assessments")]
[Produces("application/json", "application/problem+json")]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public class AdminAssessmentsController : ControllerBase
{
    // EF Core DB context used to read and write application data
    private readonly IApplicationDbContext _db;
    private readonly IHtmlSanitizer _sanitizer;
    // Holds each assessment's resolved schema for students; every change here evicts the entry.
    private readonly IMemoryCache _cache;

    public AdminAssessmentsController(IApplicationDbContext db, IHtmlSanitizer sanitizer, IMemoryCache cache)
    {
        _db = db;
        _sanitizer = sanitizer;
        _cache = cache;
    }

    // Helper property to get the current authenticated user's ID or throw if missing
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("User ID not found");

    /// <summary>
    /// Get a paged list of assessment definitions (published and unpublished).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<AssessmentDefinitionListItemDto>>> GetAssessments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "createdat",
        [FromQuery] string sortDir = "desc",
        [FromQuery] string? search = null)
    {
        (page, pageSize) = PagingParams.Normalize(page, pageSize);

        var query = _db.AssessmentDefinitions.AsNoTracking();

        // UX-13: same EF.Functions.Like approach as BlogArticleService/AdminCourseService.
        // P07-16: the pattern escapes %, _ and [ so they match themselves.
        if (LikeSearch.ContainsPattern(search) is { } term)
        {
            const string escape = LikeSearch.EscapeCharacter;
            query = query.Where(a =>
                EF.Functions.Like(a.TitleEn, term, escape) ||
                (a.TitleEl != null && EF.Functions.Like(a.TitleEl, term, escape)) ||
                EF.Functions.Like(a.Key, term, escape));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .ApplySort(sortBy, sortDir)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AssessmentDefinitionListItemDto(
                a.Id,
                a.Key,
                a.TitleEn,
                a.IsPublished,
                a.Submissions.Count,
                a.CreatedAt,
                a.Category != null ? a.Category.NameEn : null,
                a.RequiredTier,
                a.TitleEl,
                a.Category != null ? a.Category.NameEl : null
            ))
            .ToListAsync();

        return Ok(new PagedResult<AssessmentDefinitionListItemDto>(items, totalCount, page, pageSize, sortBy, sortDir));
    }

    /// <summary>
    /// Get a single assessment definition by id.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AdminAssessmentDefinitionDto>> GetAssessmentById(Guid id)
    {
        var assessment = await _db.AssessmentDefinitions
            .AsNoTracking()
            .Include(a => a.Category)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (assessment == null)
        {
            return NotFound();
        }

        return Ok(assessment.ToAdminDto(assessment.Category?.NameEn));
    }

    /// <summary>
    /// Create a new assessment definition.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<AdminAssessmentDefinitionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdminAssessmentDefinitionDto>> CreateAssessment([FromBody] SaveAssessmentDefinitionRequest request)
    {
        // Ensure the requested key is unique to avoid duplicates
        if (await _db.AssessmentDefinitions.AnyAsync(a => a.Key == request.Key))
        {
            // API-3: 409, not 400 — this is "retry with a different key", not "fix your input shape".
            return KeyExistsProblem(request.Key);
        }

        // DQ-4 / P07-8: reject a schema a student could not answer here instead of failing later at
        // render time (AssessmentService.ResolveSchemaJsonByLang) or submit time.
        var schemaProblems = AssessmentSchemaValidator.Validate(request.SchemaJson);
        if (schemaProblems.Count > 0)
        {
            return Problem(detail: schemaProblems[0].Message, statusCode: StatusCodes.Status400BadRequest);
        }

        var categoryId = await AdminCategoryService.ResolveCategoryAsync(_db, request.CategoryId, request.NewCategoryName);

        // Build a new assessment entity with provided data and initial metadata
        var assessment = new AssessmentDefinition
        {
            Id = Guid.NewGuid(),
            Key = request.Key,
            TitleEn = request.TitleEn,
            TitleEl = request.TitleEl,
            DescriptionEn = request.DescriptionEn is not null ? _sanitizer.Sanitize(request.DescriptionEn) : null,
            DescriptionEl = request.DescriptionEl is not null ? _sanitizer.Sanitize(request.DescriptionEl) : null,
            SchemaJson = request.SchemaJson,
            CategoryId = categoryId,
            RequiredTier = request.RequiredTier,
            IsPublished = false,
            UpdatedByUserId = UserId
        };

        // Add and persist the new entity
        _db.AssessmentDefinitions.Add(assessment);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // P07-14: another admin took the key between the check above and this save (unique index).
            if (!await IsKeyTakenAsync(request.Key, assessment.Id))
                throw;

            return KeyExistsProblem(request.Key);
        }

        var categoryNameEn = await GetCategoryNameEnAsync(categoryId);

        // API-4: point Location at the by-id GET, not the paged list (which would resolve to
        // "/api/admin/assessments?id={guid}" — a bogus query string on a collection route).
        return CreatedAtAction(nameof(GetAssessmentById), new
        {
            id = assessment.Id
        }, assessment.ToAdminDto(categoryNameEn));
    }

    /// <summary>
    /// Update an existing assessment definition.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminAssessmentDefinitionDto>> UpdateAssessment(Guid id, [FromBody] SaveAssessmentDefinitionRequest request)
    {
        // Try to find the assessment by id and return 404 if not found
        var assessment = await _db.AssessmentDefinitions.FindAsync(id);
        if (assessment == null)
        {
            return NotFound();
        }

        // Ensure the new key does not clash with another assessment
        if (await _db.AssessmentDefinitions.AnyAsync(a => a.Key == request.Key && a.Id != id))
        {
            // API-3: 409, not 400 — this is "retry with a different key", not "fix your input shape".
            return KeyExistsProblem(request.Key);
        }

        // DQ-4 / P07-8: reject a schema a student could not answer here instead of failing later at
        // render time (AssessmentService.ResolveSchemaJsonByLang) or submit time.
        var schemaProblems = AssessmentSchemaValidator.Validate(request.SchemaJson);
        if (schemaProblems.Count > 0)
        {
            return Problem(detail: schemaProblems[0].Message, statusCode: StatusCodes.Status400BadRequest);
        }

        var categoryId = await AdminCategoryService.ResolveCategoryAsync(_db, request.CategoryId, request.NewCategoryName);

        // P07-14: the version the editor loaded replaces the one read just now, so an edit made on an
        // older copy matches no row and answers 409 below.
        if (request.RowVersion is not null)
            _db.Entry(assessment).Property(a => a.RowVersion).OriginalValue = request.RowVersion;

        // Apply updates and metadata (updated time and user)
        assessment.Key = request.Key;
        assessment.TitleEn = request.TitleEn;
        assessment.TitleEl = request.TitleEl;
        assessment.DescriptionEn = request.DescriptionEn is not null ? _sanitizer.Sanitize(request.DescriptionEn) : null;
        assessment.DescriptionEl = request.DescriptionEl is not null ? _sanitizer.Sanitize(request.DescriptionEl) : null;
        assessment.SchemaJson = request.SchemaJson;
        assessment.CategoryId = categoryId;
        assessment.RequiredTier = request.RequiredTier;
        assessment.UpdatedAt = DateTimeOffset.UtcNow;
        assessment.UpdatedByUserId = UserId;

        // Persist changes. DB-7: an assessment changed by another admin in between matches zero rows
        // (RowVersion), so answer 409.
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem(detail: ErrorMessagesRes.ModifiedConcurrently, statusCode: StatusCodes.Status409Conflict);
        }
        catch (DbUpdateException)
        {
            // P07-14: another admin took the key between the check above and this save (unique index).
            if (!await IsKeyTakenAsync(request.Key, id))
                throw;

            return KeyExistsProblem(request.Key);
        }

        AssessmentSchemaCache.Evict(_cache, id);

        var categoryNameEn = await GetCategoryNameEnAsync(categoryId);

        // Map updated entity to DTO and return 200 OK
        return Ok(assessment.ToAdminDto(categoryNameEn));
    }

    // API-3: 409, not 400 — the answer is "retry with a different key", in the admin's language.
    private ObjectResult KeyExistsProblem(string key) =>
        Problem(detail: ResourceFormat.Fill(ErrorMessagesRes.AssessmentKeyExistsFormat, key), statusCode: StatusCodes.Status409Conflict);

    private Task<bool> IsKeyTakenAsync(string key, Guid exceptId) =>
        _db.AssessmentDefinitions.AsNoTracking().AnyAsync(a => a.Key == key && a.Id != exceptId);

    private async Task<string?> GetCategoryNameEnAsync(Guid? categoryId)
    {
        if (categoryId is not { } id)
            return null;

        return await _db.Categories.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => c.NameEn)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Publish an assessment (make it available to students).
    /// </summary>
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> PublishAssessment(Guid id)
    {
        // Find the assessment or return 404
        var assessment = await _db.AssessmentDefinitions.FindAsync(id);
        if (assessment == null)
        {
            return NotFound();
        }

        // If not already published, mark published, set timestamps and user, then save
        if (!assessment.IsPublished)
        {
            assessment.IsPublished = true;
            assessment.PublishedAt = DateTimeOffset.UtcNow;
            assessment.UpdatedByUserId = UserId;
            await _db.SaveChangesAsync();
            AssessmentSchemaCache.Evict(_cache, id);
        }

        // Return 204 No Content to indicate success without body
        return NoContent();
    }

    /// <summary>
    /// Unpublish an assessment (hide it from students).
    /// </summary>
    [HttpPost("{id:guid}/unpublish")]
    public async Task<IActionResult> UnpublishAssessment(Guid id)
    {
        var assessment = await _db.AssessmentDefinitions.FindAsync(id);
        if (assessment == null)
        {
            return NotFound();
        }

        if (assessment.IsPublished)
        {
            assessment.IsPublished = false;
            assessment.PublishedAt = null;
            assessment.UpdatedAt = DateTimeOffset.UtcNow;
            assessment.UpdatedByUserId = UserId;
            await _db.SaveChangesAsync();
            AssessmentSchemaCache.Evict(_cache, id);
        }

        return NoContent();
    }

    /// <summary>
    /// Delete an assessment definition and all its submissions.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAssessment(Guid id)
    {
        var assessment = await _db.AssessmentDefinitions.FirstOrDefaultAsync(a => a.Id == id);

        if (assessment == null)
        {
            return NotFound();
        }

        // Submissions reference their definition with Restrict (they hold users' answers, so the database never
        // drops them silently): the delete removes them explicitly. P07-13: only their ids are read, and each is
        // removed as an id-only stub, so no answer is loaded or decrypted (an unreadable one cannot block the delete).
        // The placeholders fill the required properties; a delete writes only the key. One SaveChanges deletes
        // the submissions and the definition together (ExecuteDelete is avoided here, as in RefreshTokenPurgeService).
        var submissionIds = await _db.AssessmentSubmissions
            .Where(s => s.AssessmentDefinitionId == id)
            .Select(s => s.Id)
            .ToListAsync();
        var submissionStubs = submissionIds.Select(submissionId => new AssessmentSubmission
        {
            Id = submissionId,
            AssessmentDefinitionId = id,
            UserId = string.Empty,
            AnswersJson = string.Empty
        });
        _db.AssessmentSubmissions.RemoveRange(submissionStubs);
        _db.AssessmentDefinitions.Remove(assessment);
        await _db.SaveChangesAsync();
        AssessmentSchemaCache.Evict(_cache, id);

        return NoContent();
    }

    /// <summary>
    /// Get a paged list of submissions for a specific assessment.
    /// </summary>
    [HttpGet("{id:guid}/submissions")]
    public async Task<ActionResult<PagedResult<AssessmentSubmissionListItemDto>>> GetSubmissions(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "submittedat",
        [FromQuery] string sortDir = "desc",
        [FromQuery] string lang = "en")
    {
        (page, pageSize) = PagingParams.Normalize(page, pageSize);

        // Ensure the assessment exists before querying submissions; its current schema serves the
        // rows saved before submissions kept a snapshot.
        var currentSchemaJson = await _db.AssessmentDefinitions
            .Where(a => a.Id == id)
            .Select(a => a.SchemaJson)
            .FirstOrDefaultAsync();
        if (currentSchemaJson == null)
        {
            return NotFound();
        }

        var isEl = Localized.IsEl(lang);

        var query = _db.AssessmentSubmissions
            .AsNoTracking()
            .Where(s => s.AssessmentDefinitionId == id);

        var totalCount = await query.CountAsync();

        // Order, paginate, then project to DTO — EF Core resolves the User navigation via SELECT JOIN
        var items = await query
            .ApplySort(sortBy, sortDir)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(AssessmentMappings.AdminSubmissionProjection)
            .ToListAsync();

        // P07-3, P07-4: answer rows with the labels of the schema each member answered, in the admin's language.
        var rows = items.Select(item => item.WithAnswers(currentSchemaJson, isEl)).ToList();

        return Ok(new PagedResult<AssessmentSubmissionListItemDto>(rows, totalCount, page, pageSize, sortBy, sortDir));
    }
}
