using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Infrastructure.Data;
using FitEdu.Shared.Resources.Messages;
using FitEdu.TestSupport;
using Shouldly;
using System.Text.Json;
using Xunit;

namespace FitEdu.Application.Tests;

public class AssessmentServiceTests
{
    private const string UserId = "user-1";

    private const string SchemaJson =
        """{"questions":[{"id":"q1","type":"text","required":true},{"id":"q2","type":"text","required":false}]}""";

    private static AssessmentService NewService(ApplicationDbContext db, SubscriptionTier tier = SubscriptionTier.Pro, bool hasConsent = true, bool withdrawnMeanwhile = false)
    {
        var subs = Substitute.For<ISubscriptionService>();
        subs.GetUserStatusAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new UserSubscriptionStatusDto(
                tier, tier.ToString(), DateTime.UtcNow, null, true,
                new PlanFeaturesDto { AssessmentAccess = true }));

        var consent = Substitute.For<IHealthConsentService>();
        consent.IsGivenAsync(UserId, Arg.Any<CancellationToken>()).Returns(hasConsent, hasConsent && !withdrawnMeanwhile);

        return new AssessmentService(db, subs, consent, new MemoryCache(new MemoryCacheOptions()), NullLogger<AssessmentService>.Instance);
    }

    private static AssessmentDefinition Published(string schemaJson = SchemaJson) => new()
    {
        Id = Guid.NewGuid(),
        Key = $"key-{Guid.NewGuid():N}",
        TitleEn = "Assessment",
        SchemaJson = schemaJson,
        IsPublished = true,
        RequiredTier = SubscriptionTier.Free
    };

    // ---- SubmitAssessmentAsync (DQ-2) -----------------------------------------

    [Fact]
    public async Task Submit_ValidAnswers_Succeeds()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"answer","q2":""}""", null));

        result.IsSuccess.ShouldBeTrue();
        (await db.AssessmentSubmissions.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Submit_WithoutTheHealthConsent_IsRefusedAndStoresNothing()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db, hasConsent: false).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"answer"}""", null));

        result.StatusCode.ShouldBe(403);
        result.ErrorMessage.ShouldBe(ErrorMessagesRes.HealthConsentRequired);
        (await db.AssessmentSubmissions.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Submit_ConsentWithdrawnWhileSaving_KeepsNoAnswer()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db, withdrawnMeanwhile: true).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"answer"}""", null));

        result.StatusCode.ShouldBe(403);
        (await db.AssessmentSubmissions.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Submit_MissingOptionalAnswer_Succeeds()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"answer"}""", null));

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Submit_MalformedAnswersJson_ReturnsBadRequestAndDoesNotPersist()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("not json", null));

        result.StatusCode.ShouldBe(400);
        (await db.AssessmentSubmissions.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Submit_UnknownAnswerKey_ReturnsBadRequest()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"answer","not-a-question":"x"}""", null));

        result.StatusCode.ShouldBe(400);
    }

    [Fact]
    public async Task Submit_MissingRequiredAnswer_ReturnsBadRequest()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"   ","q2":"answer"}""", null));

        result.StatusCode.ShouldBe(400);
    }

    [Fact]
    public async Task Submit_TierBelowRequired_NamesTheRequiredPlan()
    {
        using var cultureScope = new CultureScope("en");
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        assessment.RequiredTier = SubscriptionTier.Pro;
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db, SubscriptionTier.Free).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"answer"}""", null));

        result.StatusCode.ShouldBe(403);
        result.ErrorMessage.ShouldBe("This self-assessment needs the Pro plan or higher.");
    }

    [Theory]
    [InlineData("""{"q1":"[]"}""", 400)]                                   // a multi-select with nothing ticked
    [InlineData("""{"q1":"[\"Chest pain, pressure or discomfort\"]"}""", 200)] // a JSON-array multi-select answer
    public async Task Submit_RequiredMultiSelectAnswer_CountsAnEmptyListAsMissing(string answersJson, int expectedStatus)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest(answersJson, null));

        result.StatusCode.ShouldBe(expectedStatus);
    }

    [Fact]
    public async Task Submit_CorruptStoredSchema_DoesNotBlockSubmission()
    {
        // DQ-4 (schema corruption) shouldn't compound into DQ-2 rejecting every submission
        // for an assessment whose schema is already broken.
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published(schemaJson: "not json");
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"anything":"goes"}""", null));

        result.IsSuccess.ShouldBeTrue();
    }

    // ---- SubmitAssessmentAsync: answer values (P07-7) ---------------------------

    private const string TypedSchemaJson =
        """{"questions":[{"id":"t","type":"text"},{"id":"r","type":"rating","min":1,"max":5},{"id":"c","type":"choice","options":["Yes","No"],"optionsEl":["Ναι","Όχι"]},{"id":"m","type":"multiselect","options":["x","y"],"optionsEl":["χ","ψ"]}]}""";

    private static async Task<ServiceResult<AssessmentSubmissionDto>> SubmitToTypedAsync(string answersJson, string? summaryJson = null)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published(TypedSchemaJson);
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        return await NewService(db).SubmitAssessmentAsync(UserId, assessment.Id, new SubmitAssessmentRequest(answersJson, summaryJson));
    }

    [Theory]
    [InlineData("""{"t":"free text","r":"3","c":"Yes","m":"[\"x\",\"y\"]"}""")]
    [InlineData("""{"r":"1"}""")]
    [InlineData("""{"r":"5"}""")]
    [InlineData("""{"c":"Ναι","m":"[\"χ\"]"}""")]   // the Greek option text the Greek form shows
    [InlineData("""{"t":"","r":"","c":"","m":""}""")] // optional questions left blank
    public async Task Submit_AnswersThatFitTheirQuestions_Succeed(string answersJson) =>
        (await SubmitToTypedAsync(answersJson)).IsSuccess.ShouldBeTrue();

    [Theory]
    [InlineData("""{"t":5}""")]                      // not text
    [InlineData("""{"t":null}""")]
    [InlineData("""{"t":["a"]}""")]
    [InlineData("""{"t":{"a":"b"}}""")]
    [InlineData("""{"t":"a","t":"b"}""")]            // a repeated name
    [InlineData("""{"r":"0"}""")]                    // under the scale
    [InlineData("""{"r":"6"}""")]                    // over the scale
    [InlineData("""{"r":"high"}""")]
    [InlineData("""{"c":"Maybe"}""")]                // not an option
    [InlineData("""{"m":"[\"x\",\"z\"]"}""")]        // one ticked option is not an option
    public async Task Submit_AnswersThatDoNotFitTheirQuestions_ReturnBadRequest(string answersJson) =>
        (await SubmitToTypedAsync(answersJson)).StatusCode.ShouldBe(400);

    [Fact]
    public async Task Submit_AnswerLongerThanTheLimit_ReturnsBadRequest()
    {
        var tooLong = new string('a', AssessmentAnswerCheck.MaxAnswerLength + 1);
        var atTheLimit = new string('a', AssessmentAnswerCheck.MaxAnswerLength);

        (await SubmitToTypedAsync($$"""{"t":"{{tooLong}}"}""")).StatusCode.ShouldBe(400);
        (await SubmitToTypedAsync($$"""{"t":"{{atTheLimit}}"}""")).IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData("""{"note":"fine"}""", true)]
    [InlineData(null, true)]
    [InlineData("""["not","an","object"]""", false)]
    [InlineData("\"text\"", false)]
    [InlineData("not json", false)]
    [InlineData("", false)]
    public async Task Submit_SummaryMustBeAJsonObjectOrNothing(string? summaryJson, bool accepted) =>
        (await SubmitToTypedAsync("""{"t":"a"}""", summaryJson)).IsSuccess.ShouldBe(accepted);

    // ---- GetAssessmentAsync: language resolution ------------------------------

    private const string SectionedSchemaJson =
        """{"id":"x","title":"Check","titleEl":"Έλεγχος","version":"1.0","sections":[{"id":"s1","title":"Energy","titleEl":"Ενέργεια","questions":[{"id":"q1","type":"rating","label":"How rested?","labelEl":"Πόσο ξεκούραστος;","min":1,"max":5,"minLabel":"Tired","minLabelEl":"Κουρασμένος","maxLabel":"Fresh","maxLabelEl":"Φρέσκος","required":true}]},{"id":"s2","title":"Habits","questions":[{"id":"q2","type":"multiselect","label":"Which?","options":["a","b"],"optionsEl":["α","β"]}]}]}""";

    private static async Task<JsonElement> ResolvedSchemaAsync(string lang)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published(SectionedSchemaJson);
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).GetAssessmentAsync(UserId, assessment.Id, lang);

        result.IsSuccess.ShouldBeTrue();
        return JsonDocument.Parse(result.Value!.SchemaJson).RootElement.Clone();
    }

    [Fact]
    public async Task GetAssessment_ChangedSchemaJson_IsNeverServedFromAnOlderCachedEntry()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published(SectionedSchemaJson);
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();
        var service = NewService(db);
        (await service.GetAssessmentAsync(UserId, assessment.Id, "en")).IsSuccess.ShouldBeTrue();

        // The admin saves a new schema; no eviction runs, as when an older read caches after the eviction.
        assessment.SchemaJson = SectionedSchemaJson.Replace("How rested?", "How well slept?");
        await db.SaveChangesAsync();
        var result = await service.GetAssessmentAsync(UserId, assessment.Id, "en");

        result.Value!.SchemaJson.ShouldContain("How well slept?");
        result.Value.SchemaJson.ShouldNotContain("How rested?");
    }

    [Fact]
    public async Task GetAssessment_Greek_ResolvesSectionTitlesAndRatingLabels()
    {
        var schema = await ResolvedSchemaAsync("el");

        var sections = schema.GetProperty("sections");
        sections.GetArrayLength().ShouldBe(2);
        sections[0].GetProperty("title").GetString().ShouldBe("Ενέργεια");
        sections[0].GetProperty("questionIds")[0].GetString().ShouldBe("q1");
        // A section without titleEl falls back to the English title.
        sections[1].GetProperty("title").GetString().ShouldBe("Habits");

        var rating = schema.GetProperty("questions")[0];
        rating.GetProperty("label").GetString().ShouldBe("Πόσο ξεκούραστος;");
        rating.GetProperty("minLabel").GetString().ShouldBe("Κουρασμένος");
        rating.GetProperty("maxLabel").GetString().ShouldBe("Φρέσκος");
        rating.TryGetProperty("minLabelEl", out _).ShouldBeFalse();
        schema.GetProperty("questions")[1].GetProperty("options")[0].GetString().ShouldBe("α");
        schema.GetProperty("title").GetString().ShouldBe("Έλεγχος");
    }

    [Fact]
    public async Task GetAssessment_English_KeepsEnglishTextAndFlatQuestions()
    {
        var schema = await ResolvedSchemaAsync("en");

        schema.GetProperty("sections")[0].GetProperty("title").GetString().ShouldBe("Energy");
        var questions = schema.GetProperty("questions");
        questions.GetArrayLength().ShouldBe(2);
        questions[0].GetProperty("minLabel").GetString().ShouldBe("Tired");
        questions[1].GetProperty("type").GetString().ShouldBe("multiselect");
        questions[1].GetProperty("options")[1].GetString().ShouldBe("b");
    }

    // ---- Submission history: snapshot, answer rows, language (P07-3, P07-4, P07-10) ----

    private const string HistorySchemaJson =
        """{"sections":[{"id":"s1","title":"One","questions":[{"id":"q1","type":"choice","label":"Old label","labelEl":"Παλιά ετικέτα","options":["Yes","No"],"optionsEl":["Ναι","Όχι"]}]}]}""";

    private static async Task<AssessmentDefinition> SeedPublishedAsync(ApplicationDbContext db, string schemaJson = HistorySchemaJson)
    {
        var assessment = Published(schemaJson);
        assessment.TitleEn = "Readiness";
        assessment.TitleEl = "Ετοιμότητα";
        assessment.Category = new Category { Id = Guid.NewGuid(), NameEn = "Fitness", NameEl = "Φυσική κατάσταση" };
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();
        return assessment;
    }

    [Fact]
    public async Task Submit_StoresTheDefinitionsSchemaAsASnapshot()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = await SeedPublishedAsync(db);

        var result = await NewService(db).SubmitAssessmentAsync(
            UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"Yes"}""", null));

        result.IsSuccess.ShouldBeTrue();
        (await db.AssessmentSubmissions.SingleAsync()).SchemaSnapshotJson.ShouldBe(HistorySchemaJson);
    }

    [Fact]
    public async Task GetMySubmissions_AfterTheSchemaChanged_StillShowsTheOriginalLabel()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = await SeedPublishedAsync(db);
        var service = NewService(db);
        await service.SubmitAssessmentAsync(UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"Yes"}""", null));

        assessment.SchemaJson = HistorySchemaJson.Replace("Old label", "New label").Replace("q1", "q9");
        await db.SaveChangesAsync();

        var page = await service.GetMySubmissionsAsync(UserId, 1, 10, "submittedat", "desc", "en");

        var row = page.Items.Single().Answers.ShouldNotBeNull().ShouldHaveSingleItem();
        row.QuestionId.ShouldBe("q1");
        row.Label.ShouldBe("Old label");
    }

    [Fact]
    public async Task GetMySubmissions_AfterUnpublish_StillShowsLabels()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = await SeedPublishedAsync(db);
        var service = NewService(db);
        await service.SubmitAssessmentAsync(UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"No"}""", null));

        assessment.IsPublished = false;
        assessment.RequiredTier = SubscriptionTier.Pro;
        await db.SaveChangesAsync();

        var page = await service.GetMySubmissionsAsync(UserId, 1, 10, "submittedat", "desc", "en");

        page.Items.Single().Answers.ShouldNotBeNull().ShouldHaveSingleItem().Label.ShouldBe("Old label");
    }

    [Fact]
    public async Task GetMySubmissions_RowWithoutASnapshot_UsesTheDefinitionsSchema()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = await SeedPublishedAsync(db);
        db.AssessmentSubmissions.Add(new AssessmentSubmission
        {
            Id = Guid.NewGuid(), AssessmentDefinitionId = assessment.Id, UserId = UserId, AnswersJson = """{"q1":"Yes"}"""
        });
        await db.SaveChangesAsync();

        var page = await NewService(db).GetMySubmissionsAsync(UserId, 1, 10, "submittedat", "desc", "en");

        page.Items.Single().Answers.ShouldNotBeNull().ShouldHaveSingleItem().Label.ShouldBe("Old label");
    }

    [Fact]
    public async Task GetMySubmissions_Greek_ShowsGreekTitleCategoryLabelAndOption()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = await SeedPublishedAsync(db);
        var service = NewService(db);
        await service.SubmitAssessmentAsync(UserId, assessment.Id, new SubmitAssessmentRequest("""{"q1":"Yes"}""", null));

        var greek = (await service.GetMySubmissionsAsync(UserId, 1, 10, "submittedat", "desc", "el")).Items.Single();
        var english = (await service.GetMySubmissionsAsync(UserId, 1, 10, "submittedat", "desc", "en")).Items.Single();

        greek.AssessmentTitle.ShouldBe("Ετοιμότητα");
        greek.CategoryName.ShouldBe("Φυσική κατάσταση");
        var row = greek.Answers.ShouldNotBeNull().ShouldHaveSingleItem();
        row.Label.ShouldBe("Παλιά ετικέτα");
        row.Value.ShouldBe("Ναι");
        english.AssessmentTitle.ShouldBe("Readiness");
        english.CategoryName.ShouldBe("Fitness");
        english.Answers.ShouldNotBeNull().ShouldHaveSingleItem().Value.ShouldBe("Yes");
    }

    [Fact]
    public async Task GetMySubmissions_TitleSort_UsesTheGreekTitleForGreek()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var first = await SeedPublishedAsync(db);   // en "Readiness", el "Ετοιμότητα"
        var second = Published(HistorySchemaJson);
        second.TitleEn = "Zebra";
        second.TitleEl = "Άλφα";                     // sorts before "Ετοιμότητα" in Greek, after "Readiness" in English
        db.AssessmentDefinitions.Add(second);
        foreach (var definition in new[] { first, second })
            db.AssessmentSubmissions.Add(new AssessmentSubmission
            {
                Id = Guid.NewGuid(), AssessmentDefinitionId = definition.Id, UserId = UserId, AnswersJson = "{}"
            });
        await db.SaveChangesAsync();
        var service = NewService(db);

        var greek = await service.GetMySubmissionsAsync(UserId, 1, 10, "title", "asc", "el");
        var english = await service.GetMySubmissionsAsync(UserId, 1, 10, "title", "asc", "en");

        greek.Items.Select(item => item.AssessmentTitle).ShouldBe(["Άλφα", "Ετοιμότητα"]);
        english.Items.Select(item => item.AssessmentTitle).ShouldBe(["Readiness", "Zebra"]);
    }

    // ---- SubmitAssessmentAsync: canonical English options (P07-10) -----------------

    private static async Task<string> StoredAnswersAfterSubmitAsync(string answersJson)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published(TypedSchemaJson);
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).SubmitAssessmentAsync(UserId, assessment.Id, new SubmitAssessmentRequest(answersJson, null));

        result.IsSuccess.ShouldBeTrue();
        return (await db.AssessmentSubmissions.SingleAsync()).AnswersJson;
    }

    [Fact]
    public async Task Submit_GreekChoiceAndMultiSelect_StoresTheEnglishOptionsAtTheSameIndex()
    {
        var stored = await StoredAnswersAfterSubmitAsync("""{"t":"Ναι","r":"4","c":"Όχι","m":"[\"ψ\",\"χ\"]"}""");

        using var document = JsonDocument.Parse(stored);
        var root = document.RootElement;
        root.GetProperty("c").GetString().ShouldBe("No");
        MultiSelectAnswer.TryParse(root.GetProperty("m").GetString()).ShouldBe(["y", "x"]);
        root.GetProperty("t").GetString().ShouldBe("Ναι");   // free text is never translated
        root.GetProperty("r").GetString().ShouldBe("4");
    }

    [Fact]
    public async Task Submit_MultiSelectAsOnePlainGreekOption_StoresTheEnglishOptionAsPlainText()
    {
        var stored = await StoredAnswersAfterSubmitAsync("""{"m":"ψ"}""");

        using var document = JsonDocument.Parse(stored);
        document.RootElement.GetProperty("m").GetString().ShouldBe("y");
    }

    [Fact]
    public async Task Submit_EnglishOptions_AreStoredAsPosted()
    {
        const string answers = """{"t":"x","c":"Yes","m":"[\"x\",\"y\"]"}""";

        (await StoredAnswersAfterSubmitAsync(answers)).ShouldBe(answers);
    }

    // ---- Tier gate, list order, search and completed ids (BIZ-5, P07-10, P07-12, P07-16) ----------

    [Theory]
    [InlineData(SubscriptionTier.Free, SubscriptionTier.Pro, 403)]
    [InlineData(SubscriptionTier.Plus, SubscriptionTier.Pro, 403)]
    [InlineData(SubscriptionTier.Pro, SubscriptionTier.Pro, 200)]
    [InlineData(SubscriptionTier.Pro, SubscriptionTier.Plus, 200)]
    [InlineData(SubscriptionTier.Free, SubscriptionTier.Free, 200)]
    public async Task GetAssessment_ByTier_RefusesALowerTierAndOpensEqualOrHigher(SubscriptionTier userTier, SubscriptionTier requiredTier, int expectedStatus)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        assessment.RequiredTier = requiredTier;
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db, userTier).GetAssessmentAsync(UserId, assessment.Id, "en");

        result.StatusCode.ShouldBe(expectedStatus);
    }

    [Fact]
    public async Task GetAssessment_LowerTier_NamesTheRequiredPlan()
    {
        using var cultureScope = new CultureScope("en");
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        assessment.RequiredTier = SubscriptionTier.Pro;
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db, SubscriptionTier.Plus).GetAssessmentAsync(UserId, assessment.Id, "en");

        result.ErrorMessage.ShouldBe("This self-assessment needs the Pro plan or higher.");
    }

    [Fact]
    public async Task GetAssessmentAndList_CarryTheRequiredTier()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var assessment = Published();
        assessment.RequiredTier = SubscriptionTier.Plus;
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();
        var service = NewService(db);

        var detail = await service.GetAssessmentAsync(UserId, assessment.Id, "en");
        var list = await service.GetPublishedAssessmentsAsync(UserId, 1, 10, "en");

        detail.Value!.RequiredTier.ShouldBe(SubscriptionTier.Plus);
        list.Value!.Items.Single().RequiredTier.ShouldBe(SubscriptionTier.Plus);
    }

    [Fact]
    public async Task GetPublishedAssessments_Greek_SortsByTheGreekTitle()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var zebra = Published();
        zebra.TitleEn = "Zebra";
        zebra.TitleEl = "Άλφα";          // first in Greek, last in English
        var apple = Published();
        apple.TitleEn = "Apple";
        apple.TitleEl = "Ωμέγα";
        var untranslated = Published();
        untranslated.TitleEn = "Mango";   // no Greek title: sorts by the English one (Latin letters sort before Greek ones)
        db.AssessmentDefinitions.AddRange(zebra, apple, untranslated);
        await db.SaveChangesAsync();
        var service = NewService(db);

        var greek = await service.GetPublishedAssessmentsAsync(UserId, 1, 10, "el");
        var english = await service.GetPublishedAssessmentsAsync(UserId, 1, 10, "en");

        greek.Value!.Items.Select(item => item.Title).ShouldBe(["Mango", "Άλφα", "Ωμέγα"]);
        english.Value!.Items.Select(item => item.Title).ShouldBe(["Apple", "Mango", "Zebra"]);
    }

    [Theory]
    [InlineData("0%", "100% Fit")]
    [InlineData("a_b", "a_b check")]
    [InlineData("[x", "[x] check")]
    [InlineData("  100%  ", "100% Fit")]
    public async Task GetPublishedAssessments_Search_TreatsWildcardsAsPlainText(string search, string expectedTitle)
    {
        await using var db = DbContextFactory.CreateSqlite();
        foreach (var title in new[] { "100% Fit", "1000 Steps", "a_b check", "axb check", "[x] check", "x check" })
        {
            var assessment = Published();
            assessment.TitleEn = title;
            db.AssessmentDefinitions.Add(assessment);
        }
        await db.SaveChangesAsync();

        var result = await NewService(db).GetPublishedAssessmentsAsync(UserId, 1, 10, "en", search: search);

        result.Value!.Items.Select(item => item.Title).ShouldBe([expectedTitle]);
    }

    [Fact]
    public async Task GetPublishedAssessments_SearchLongerThanTheCap_IsCutNotRefused()
    {
        await using var db = DbContextFactory.CreateSqlite();
        var assessment = Published();
        assessment.TitleEn = new string('a', LikeSearch.MaxLength) + " tail";
        db.AssessmentDefinitions.Add(assessment);
        await db.SaveChangesAsync();

        var result = await NewService(db).GetPublishedAssessmentsAsync(UserId, 1, 10, "en", search: new string('a', LikeSearch.MaxLength + 50));

        result.Value!.Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task GetMyCompletedIds_ReturnsTheCallersDistinctIdsOnly()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var first = Published();
        var second = Published();
        var untouched = Published();
        db.AssessmentDefinitions.AddRange(first, second, untouched);
        foreach (var (definition, userId) in new[] { (first, UserId), (first, UserId), (second, UserId), (second, "other-user"), (untouched, "other-user") })
            db.AssessmentSubmissions.Add(new AssessmentSubmission
            {
                Id = Guid.NewGuid(), AssessmentDefinitionId = definition.Id, UserId = userId, AnswersJson = "{}"
            });
        await db.SaveChangesAsync();

        var ids = await NewService(db).GetMyCompletedIdsAsync(UserId);

        ids.Order().ShouldBe(new[] { first.Id, second.Id }.Order());
    }
}
