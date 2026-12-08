using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Infrastructure.Data;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

public class AdminAssessmentsIntegrationTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public AdminAssessmentsIntegrationTests(CustomWebAppFactory factory) => _factory = factory;

    private static SaveAssessmentDefinitionRequest Request(string key, string schemaJson) =>
        new(key, "Title", null, null, null, schemaJson);

    [Fact]
    public async Task CreateAssessment_MalformedSchemaJson_Returns400()
    {
        // DQ-4: a non-JSON SchemaJson used to be accepted (only [Required] non-empty was
        // checked) and would only fail later, at student render time.
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var request = Request($"malformed-{Guid.NewGuid():N}", "not json");

        var response = await client.PostAsJsonAsync("/api/admin/assessments", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateAssessment_SchemaJsonMissingQuestionsOrSections_Returns400()
    {
        // DQ-4: valid JSON that doesn't match the expected shape (no "questions"/"sections")
        // would previously be stored as-is and silently render nothing for students.
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var request = Request($"wrong-shape-{Guid.NewGuid():N}", "{\"foo\":\"bar\"}");

        var response = await client.PostAsJsonAsync("/api/admin/assessments", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateAssessment_RepeatedQuestionId_Returns400WithTheReason()
    {
        // P07-8: ids are the answer keys, so a repeated id used to be stored and then merged two questions.
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var schema = """{"questions":[{"id":"q1","type":"text"},{"id":"q1","type":"text"}]}""";

        var response = await client.PostAsJsonAsync("/api/admin/assessments", Request($"dup-ids-{Guid.NewGuid():N}", schema));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("q1");
    }

    [Fact]
    public async Task UpdateAssessment_RatingScaleOfAMillion_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var created = await (await client.PostAsJsonAsync("/api/admin/assessments",
            Request($"scale-{Guid.NewGuid():N}", """{"questions":[{"id":"q1","type":"text"}]}""")))
            .Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();
        var hugeScale = """{"questions":[{"id":"q1","type":"rating","min":1,"max":1000000}]}""";

        var response = await client.PutAsJsonAsync($"/api/admin/assessments/{created!.Id}", Request(created.Key, hugeScale));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateAssessment_ValidSchemaJson_Returns201()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var request = Request($"valid-{Guid.NewGuid():N}", "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}");

        var response = await client.PostAsJsonAsync("/api/admin/assessments", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateAssessment_DuplicateKey_Returns409()
    {
        // API-3: uniqueness violations are a Conflict ("retry with a different key"), not a
        // BadRequest ("fix your input shape").
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var key = $"dup-{Guid.NewGuid():N}";
        var schemaJson = "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}";
        (await client.PostAsJsonAsync("/api/admin/assessments", Request(key, schemaJson))).StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await client.PostAsJsonAsync("/api/admin/assessments", Request(key, schemaJson));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ListAssessments_CarriesTheGreekTitle_ForTheGreekAdminList()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var request = Request($"greek-{Guid.NewGuid():N}", "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}")
            with { TitleEl = "Έλεγχος ετοιμότητας" };
        var created = await (await client.PostAsJsonAsync("/api/admin/assessments", request))
            .Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();

        var list = await client.GetFromJsonAsync<PagedResult<AssessmentDefinitionListItemDto>>("/api/admin/assessments?pageSize=100");

        var row = list!.Items.Single(item => item.Id == created!.Id);
        row.Title.ShouldBe("Title");
        row.TitleEl.ShouldBe("Έλεγχος ετοιμότητας");
    }

    [Fact]
    public async Task ListSubmissions_ShowsTheLabelsOfTheSchemaAnsweredAndTheAdminsLanguage()
    {
        // P07-3, P07-4: sectioned schema labels, the snapshot over a changed definition, rows without a snapshot.
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var (_, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        const string answeredSchema = """{"sections":[{"id":"s1","questions":[{"id":"q1","type":"choice","label":"Old","labelEl":"Παλιό","options":["Yes"],"optionsEl":["Ναι"]}]}]}""";
        const string currentSchema = """{"sections":[{"id":"s1","questions":[{"id":"q1","type":"text","label":"New"}]}]}""";
        var definitionId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AssessmentDefinitions.Add(new AssessmentDefinition
            {
                Id = definitionId, Key = $"rows-{Guid.NewGuid():N}", TitleEn = "T", SchemaJson = currentSchema
            });
            db.AssessmentSubmissions.AddRange(
                new AssessmentSubmission
                {
                    Id = Guid.NewGuid(), AssessmentDefinitionId = definitionId, UserId = userId,
                    AnswersJson = """{"q1":"Yes"}""", SchemaSnapshotJson = answeredSchema, SubmittedAt = DateTimeOffset.UtcNow
                },
                new AssessmentSubmission
                {
                    Id = Guid.NewGuid(), AssessmentDefinitionId = definitionId, UserId = userId,
                    AnswersJson = """{"q1":"free"}""", SubmittedAt = DateTimeOffset.UtcNow.AddDays(-1)
                });
            await db.SaveChangesAsync();
        }

        var greek = await client.GetFromJsonAsync<PagedResult<AssessmentSubmissionListItemDto>>($"/api/admin/assessments/{definitionId}/submissions?lang=el");
        var english = await client.GetFromJsonAsync<PagedResult<AssessmentSubmissionListItemDto>>($"/api/admin/assessments/{definitionId}/submissions");

        var withSnapshot = greek!.Items[0].Answers.ShouldNotBeNull().ShouldHaveSingleItem();
        withSnapshot.Label.ShouldBe("Παλιό");
        withSnapshot.Value.ShouldBe("Ναι");
        greek.Items[1].Answers.ShouldNotBeNull().ShouldHaveSingleItem().Label.ShouldBe("New");
        english!.Items[0].Answers.ShouldNotBeNull().ShouldHaveSingleItem().Label.ShouldBe("Old");
    }

    [Fact]
    public async Task CreateAndUpdateAssessment_RequiredTier_RoundTripsAndShowsInTheList()
    {
        // BIZ-5: the tier could not be set from the editor or the API, so every list row said Free.
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var schema = "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}";
        var key = $"tier-{Guid.NewGuid():N}";

        var created = await (await client.PostAsJsonAsync("/api/admin/assessments", Request(key, schema) with { RequiredTier = SubscriptionTier.Pro }))
            .Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();
        created!.RequiredTier.ShouldBe(SubscriptionTier.Pro);
        (await client.GetFromJsonAsync<AdminAssessmentDefinitionDto>($"/api/admin/assessments/{created.Id}"))!.RequiredTier.ShouldBe(SubscriptionTier.Pro);

        var updated = await (await client.PutAsJsonAsync($"/api/admin/assessments/{created.Id}", Request(key, schema) with { RequiredTier = SubscriptionTier.Plus }))
            .Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();
        updated!.RequiredTier.ShouldBe(SubscriptionTier.Plus);

        var list = await client.GetFromJsonAsync<PagedResult<AssessmentDefinitionListItemDto>>($"/api/admin/assessments?search={key}");
        list!.Items.Single().RequiredTier.ShouldBe(SubscriptionTier.Plus);
    }

    [Fact]
    public async Task CreateAssessment_NoTierSent_IsFree()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");

        var created = await (await client.PostAsJsonAsync("/api/admin/assessments",
            Request($"free-{Guid.NewGuid():N}", "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}")))
            .Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();

        created!.RequiredTier.ShouldBe(SubscriptionTier.Free);
    }

    [Fact]
    public async Task CreateAssessment_UnknownTierNumber_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var body = new
        {
            key = $"bad-tier-{Guid.NewGuid():N}",
            titleEn = "T",
            schemaJson = "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}",
            requiredTier = 99
        };

        var response = await client.PostAsJsonAsync("/api/admin/assessments", body);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAssessments_SearchWithPercent_MatchesThePercentSignOnly()
    {
        // P07-16: % in the search used to be a wildcard, so "100%" also found "1000".
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");
        var token = Guid.NewGuid().ToString("N");
        var schema = "{\"questions\":[{\"id\":\"q1\",\"type\":\"text\"}]}";
        foreach (var title in new[] { $"{token}-100%", $"{token}-1000" })
            (await client.PostAsJsonAsync("/api/admin/assessments", new SaveAssessmentDefinitionRequest($"k-{Guid.NewGuid():N}", title, null, null, null, schema)))
                .EnsureSuccessStatusCode();

        var list = await client.GetFromJsonAsync<PagedResult<AssessmentDefinitionListItemDto>>($"/api/admin/assessments?search={token}-100%25");

        list!.Items.Select(item => item.Title).ShouldBe([$"{token}-100%"]);
    }
}
