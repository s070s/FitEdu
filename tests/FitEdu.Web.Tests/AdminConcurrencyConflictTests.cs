using System.Security.Claims;
using Ganss.Xss;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Infrastructure.Data;
using FitEdu.Shared.Resources.Messages;
using FitEdu.TestSupport;
using FitEdu.Web.Controllers;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// DB-7: an admin edit of a module, assessment, blog article or testimonial that another admin changed in the
/// meantime answers 409 with the conflict text and keeps the other admin's version. A stale original RowVersion is
/// what a concurrent SQL Server write leaves behind, so the UPDATE's WHERE clause matches no row.
/// (The course and category edits are covered in the Application tests, where their services return the 409.)
/// </summary>
public sealed class AdminConcurrencyConflictTests : IDisposable
{
    private readonly ApplicationDbContext _db = DbContextFactory.CreateInMemory();

    public void Dispose() => _db.Dispose();

    private static T WithContext<T>(T controller) where T : ControllerBase
    {
        var admin = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "admin-1")], "Test"));
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = admin } };
        controller.ProblemDetailsFactory = new PlainProblemDetailsFactory();
        return controller;
    }

    private async Task MakeStaleAsync(object entity)
    {
        _db.Add(entity);
        await _db.SaveChangesAsync();
        _db.Entry(entity).OriginalValues["RowVersion"] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
    }

    private static void ShouldBeConflict(IActionResult result)
    {
        var objectResult = result.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        objectResult.Value.ShouldBeOfType<ProblemDetails>().Detail.ShouldBe(ErrorMessagesRes.ModifiedConcurrently);
    }

    [Fact]
    public async Task UpdateModule_ChangedByAnotherAdminMeanwhile_Returns409_AndKeepsTheirVersion()
    {
        var module = new Module { Id = Guid.NewGuid(), TitleEn = "Old", CourseId = Guid.NewGuid() };
        await MakeStaleAsync(module);
        var controller = WithContext(new AdminModulesController(_db, new HtmlSanitizer()));

        var result = await controller.UpdateModule(module.Id, new SaveModuleRequest("Renamed", null, null, null, 1, module.CourseId));

        ShouldBeConflict(result.Result!);
        (await _db.Modules.AsNoTracking().SingleAsync(m => m.Id == module.Id)).TitleEn.ShouldBe("Old");
    }

    [Fact]
    public async Task UpdateAssessment_ChangedByAnotherAdminMeanwhile_Returns409_AndKeepsTheirVersion()
    {
        var assessment = new AssessmentDefinition { Id = Guid.NewGuid(), Key = "old-key", TitleEn = "Old", SchemaJson = "{}" };
        await MakeStaleAsync(assessment);
        var controller = WithContext(new AdminAssessmentsController(_db, new HtmlSanitizer(), new MemoryCache(new MemoryCacheOptions())));
        var request = new SaveAssessmentDefinitionRequest("old-key", "Renamed", null, null, null, """{"questions":[]}""");

        var result = await controller.UpdateAssessment(assessment.Id, request);

        ShouldBeConflict(result.Result!);
        (await _db.AssessmentDefinitions.AsNoTracking().SingleAsync(a => a.Id == assessment.Id)).TitleEn.ShouldBe("Old");
    }

    // ---- Assessments: key clash text, unique-index race, RowVersion round trip (P07-6, P07-14) ----

    private const string AssessmentSchema = """{"questions":[{"id":"q1","type":"text"}]}""";

    private static AdminAssessmentsController NewAssessmentsController(ApplicationDbContext db) =>
        WithContext(new AdminAssessmentsController(db, new HtmlSanitizer(), new MemoryCache(new MemoryCacheOptions())));

    private static SaveAssessmentDefinitionRequest AssessmentRequest(string key, byte[]? rowVersion = null) =>
        new(key, "Title", null, null, null, AssessmentSchema, RowVersion: rowVersion);

    private static AssessmentDefinition NewAssessment(string key) =>
        new() { Id = Guid.NewGuid(), Key = key, TitleEn = "Existing", SchemaJson = AssessmentSchema };

    private static void ShouldBeKeyConflict(ActionResult<AdminAssessmentDefinitionDto> result, string key)
    {
        var objectResult = result.Result.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        objectResult.Value.ShouldBeOfType<ProblemDetails>().Detail
            .ShouldBe(ResourceFormat.Fill(ErrorMessagesRes.AssessmentKeyExistsFormat, key));
    }

    [Fact]
    public async Task CreateAssessment_KeyAlreadyTaken_Returns409WithTheLocalizedText()
    {
        _db.AssessmentDefinitions.Add(NewAssessment("taken"));
        await _db.SaveChangesAsync();

        var result = await NewAssessmentsController(_db).CreateAssessment(AssessmentRequest("taken"));

        ShouldBeKeyConflict(result, "taken");
    }

    [Fact]
    public async Task CreateAssessment_KeyAlreadyTakenForAGreekAdmin_AnswersInGreek()
    {
        _db.AssessmentDefinitions.Add(NewAssessment("taken"));
        await _db.SaveChangesAsync();
        using var greek = new CultureScope("el");

        var result = await NewAssessmentsController(_db).CreateAssessment(AssessmentRequest("taken"));

        ShouldBeKeyConflict(result, "taken");
        result.Result.ShouldBeOfType<ObjectResult>().Value.ShouldBeOfType<ProblemDetails>().Detail!.ShouldContain("«taken»");
    }

    [Fact]
    public async Task UpdateAssessment_KeyTakenByAnotherAssessment_Returns409WithTheLocalizedText()
    {
        var edited = NewAssessment("mine");
        _db.AssessmentDefinitions.AddRange(edited, NewAssessment("taken"));
        await _db.SaveChangesAsync();

        var result = await NewAssessmentsController(_db).UpdateAssessment(edited.Id, AssessmentRequest("taken"));

        ShouldBeKeyConflict(result, "taken");
    }

    [Fact]
    public async Task CreateAssessment_KeyTakenBetweenTheCheckAndTheSave_Returns409WithTheLocalizedText()
    {
        using var db = CreateRaceDb("raced", out var race);
        race.Armed = true;

        var result = await NewAssessmentsController(db).CreateAssessment(AssessmentRequest("raced"));

        ShouldBeKeyConflict(result, "raced");
    }

    [Fact]
    public async Task UpdateAssessment_KeyTakenBetweenTheCheckAndTheSave_Returns409WithTheLocalizedText()
    {
        using var db = CreateRaceDb("raced", out var race);
        var edited = NewAssessment("mine");
        db.AssessmentDefinitions.Add(edited);
        await db.SaveChangesAsync();
        race.Armed = true;

        var result = await NewAssessmentsController(db).UpdateAssessment(edited.Id, AssessmentRequest("raced"));

        ShouldBeKeyConflict(result, "raced");
    }

    [Fact]
    public async Task CreateAssessment_SaveFailsWithoutAKeyClash_ThrowsTheSaveFailure()
    {
        var failing = new FailingSaveInterceptor { FailSaves = true };
        using var db = DbContextFactory.CreateInMemory(failing);

        await Should.ThrowAsync<DbUpdateException>(() => NewAssessmentsController(db).CreateAssessment(AssessmentRequest("free")));
    }

    [Fact]
    public async Task UpdateAssessment_RowVersionOlderThanTheStoredOne_Returns409_AndKeepsTheirVersion()
    {
        var assessment = NewAssessment("k");
        _db.AssessmentDefinitions.Add(assessment);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        var staleRowVersion = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var result = await NewAssessmentsController(_db).UpdateAssessment(assessment.Id, AssessmentRequest("k", staleRowVersion));

        ShouldBeConflict(result.Result!);
        (await _db.AssessmentDefinitions.AsNoTracking().SingleAsync(a => a.Id == assessment.Id)).TitleEn.ShouldBe("Existing");
    }

    [Fact]
    public async Task UpdateAssessment_WithTheRowVersionTheEditorLoaded_Saves()
    {
        // The in-memory store generates no row version, so the stored one is set here.
        byte[] storedVersion = [8, 7, 6, 5, 4, 3, 2, 1];
        var assessment = NewAssessment("k");
        assessment.RowVersion = storedVersion;
        _db.AssessmentDefinitions.Add(assessment);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        var controller = NewAssessmentsController(_db);
        var loaded = (await controller.GetAssessmentById(assessment.Id)).Result.ShouldBeOfType<OkObjectResult>()
            .Value.ShouldBeOfType<AdminAssessmentDefinitionDto>();
        loaded.RowVersion.ShouldBe(storedVersion);

        var result = await controller.UpdateAssessment(assessment.Id, AssessmentRequest("k", loaded.RowVersion));

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<AdminAssessmentDefinitionDto>().TitleEn.ShouldBe("Title");
    }

    /// <summary>
    /// A context whose next save first stores another assessment with <paramref name="rivalKey"/> through a second
    /// context on the same store, then fails as the unique index would: the check before the save saw no clash.
    /// </summary>
    private static ApplicationDbContext CreateRaceDb(string rivalKey, out KeyTakenOnSaveInterceptor race)
    {
        var storeName = Guid.NewGuid().ToString("N");
        race = new KeyTakenOnSaveInterceptor(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(storeName).Options, rivalKey);
        return new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(storeName).AddInterceptors(race).Options);
    }

    private sealed class KeyTakenOnSaveInterceptor(DbContextOptions<ApplicationDbContext> rivalOptions, string rivalKey) : SaveChangesInterceptor
    {
        public bool Armed { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!Armed)
                return await base.SavingChangesAsync(eventData, result, cancellationToken);

            await using var rival = new ApplicationDbContext(rivalOptions);
            rival.AssessmentDefinitions.Add(NewAssessment(rivalKey));
            await rival.SaveChangesAsync(cancellationToken);
            throw new DbUpdateException("Simulated unique index violation.");
        }
    }

    [Fact]
    public async Task UpdateBlogArticle_ChangedByAnotherAdminMeanwhile_Returns409_AndKeepsTheirVersion()
    {
        var article = new BlogArticle
        {
            Id = Guid.NewGuid(), TitleEn = "Old", Slug = "old", SummaryEn = "S", ContentEn = "C", AuthorName = "A"
        };
        await MakeStaleAsync(article);
        var service = new BlogArticleService(_db, NullLogger<BlogArticleService>.Instance, new HtmlSanitizer());
        var controller = WithContext(new AdminBlogController(
            service, Substitute.For<IFileStorage>(), _db, NullLogger<AdminBlogController>.Instance));
        var request = new SaveBlogArticleRequest("Renamed", null, "old", "S", null, "C", null, null, "A", null, false);

        var result = await controller.UpdateBlogArticle(article.Id, request);

        ShouldBeConflict(result.Result!);
        (await _db.BlogArticles.AsNoTracking().SingleAsync(a => a.Id == article.Id)).TitleEn.ShouldBe("Old");
    }

    [Fact]
    public async Task UpdateTestimonial_ChangedByAnotherAdminMeanwhile_Returns409_AndKeepsTheirVersion()
    {
        var testimonial = new Testimonial { Id = Guid.NewGuid(), FullName = "Old", QuoteText = "Q" };
        await MakeStaleAsync(testimonial);
        var service = new TestimonialService(_db, NullLogger<TestimonialService>.Instance);
        var controller = WithContext(new AdminTestimonialsController(
            service, Substitute.For<IFileStorage>(), NullLogger<AdminTestimonialsController>.Instance));

        var result = await controller.Update(testimonial.Id, new SaveTestimonialRequest("Renamed", null, null, "Q", 1, true));

        ShouldBeConflict(result.Result!);
        (await _db.Testimonials.AsNoTracking().SingleAsync(t => t.Id == testimonial.Id)).FullName.ShouldBe("Old");
    }

    /// <summary>Builds plain problem details, as the app's factory does, without a service provider.</summary>
    private sealed class PlainProblemDetailsFactory : ProblemDetailsFactory
    {
        public override ProblemDetails CreateProblemDetails(HttpContext httpContext, int? statusCode = null, string? title = null,
            string? type = null, string? detail = null, string? instance = null) =>
            new() { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };

        public override ValidationProblemDetails CreateValidationProblemDetails(HttpContext httpContext,
            ModelStateDictionary modelStateDictionary, int? statusCode = null, string? title = null, string? type = null,
            string? detail = null, string? instance = null) =>
            new(modelStateDictionary) { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };
    }
}
