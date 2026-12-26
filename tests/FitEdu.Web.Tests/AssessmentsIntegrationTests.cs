using System.Net;
using System.Net.Http.Json;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

public class AssessmentsIntegrationTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public AssessmentsIntegrationTests(CustomWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task GetAssessments_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/assessments")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAssessments_FreeUserWithoutAccess_Returns403()
    {
        // A freshly-seeded Student has no subscription → Free defaults (AssessmentAccess = false).
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        (await client.GetAsync("/api/assessments")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetMine_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/assessments/mine")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static string SchemaWith(string questionId, string label) =>
        $$"""{"id":"x","version":"1.0","sections":[{"id":"s1","title":"S","questions":[{"id":"{{questionId}}","type":"text","label":"{{label}}","required":false}]}]}""";

    private static SaveAssessmentDefinitionRequest Save(string key, string schemaJson) =>
        new(key, "Cache test", null, null, null, schemaJson);

    [Fact]
    public async Task GetAssessment_AfterTheAdminChangesTheSchema_ShowsTheNewQuestion()
    {
        // P07-1: the resolved schema is cached for 30 minutes; an admin edit used to leave the old
        // questions on the form while the submit check already used the new ones.
        var admin = await _factory.CreateAuthenticatedClientAsync("Admin");
        var student = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var created = await (await admin.PostAsJsonAsync("/api/admin/assessments", Save($"cache-{Guid.NewGuid():N}", SchemaWith("q1", "First question"))))
            .Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();
        (await admin.PostAsync($"/api/admin/assessments/{created!.Id}/publish", null)).EnsureSuccessStatusCode();

        var before = await student.GetFromJsonAsync<AssessmentDefinitionDto>($"/api/assessments/{created.Id}?lang=en");
        before!.SchemaJson.ShouldContain("First question");

        var update = await admin.PutAsJsonAsync($"/api/admin/assessments/{created.Id}", Save(created.Key, SchemaWith("q2", "Second question")));
        update.EnsureSuccessStatusCode();

        var after = await student.GetFromJsonAsync<AssessmentDefinitionDto>($"/api/assessments/{created.Id}?lang=en");
        after!.SchemaJson.ShouldContain("Second question");
        after.SchemaJson.ShouldNotContain("First question");
    }

    private static async Task<AdminAssessmentDefinitionDto> PublishedAssessmentAsync(HttpClient admin, SubscriptionTier tier)
    {
        var request = Save($"tier-{Guid.NewGuid():N}", SchemaWith("q1", "Question")) with { RequiredTier = tier };
        var created = await (await admin.PostAsJsonAsync("/api/admin/assessments", request)).Content.ReadFromJsonAsync<AdminAssessmentDefinitionDto>();
        (await admin.PostAsync($"/api/admin/assessments/{created!.Id}/publish", null)).EnsureSuccessStatusCode();
        return created;
    }

    [Theory]
    [InlineData(SubscriptionTier.Plus, SubscriptionTier.Pro, HttpStatusCode.Forbidden)]
    [InlineData(SubscriptionTier.Pro, SubscriptionTier.Pro, HttpStatusCode.OK)]
    [InlineData(SubscriptionTier.Pro, SubscriptionTier.Plus, HttpStatusCode.OK)]
    public async Task GetAssessment_ByTier_RefusesALowerTierAndCarriesTheTier(SubscriptionTier userTier, SubscriptionTier requiredTier, HttpStatusCode expected)
    {
        // BIZ-5: the detail used to open for any plan with assessment access; only submitting checked the tier.
        var admin = await _factory.CreateAuthenticatedClientAsync("Admin");
        var student = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", userTier);
        var assessment = await PublishedAssessmentAsync(admin, requiredTier);

        var response = await student.GetAsync($"/api/assessments/{assessment.Id}?lang=en");

        response.StatusCode.ShouldBe(expected);
        if (expected == HttpStatusCode.OK)
            (await response.Content.ReadFromJsonAsync<AssessmentDefinitionDto>())!.RequiredTier.ShouldBe(requiredTier);
    }

    [Fact]
    public async Task GetMyCompleted_ReturnsOnlyTheCallersDistinctAssessmentIds()
    {
        // P07-12: the page used to infer the completed marks from the first 100 submissions.
        var admin = await _factory.CreateAuthenticatedClientAsync("Admin");
        var student = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var other = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var first = await PublishedAssessmentAsync(admin, SubscriptionTier.Free);
        var second = await PublishedAssessmentAsync(admin, SubscriptionTier.Free);
        var answers = new SubmitAssessmentRequest("""{"q1":"yes"}""", null);
        foreach (var (client, id) in new[] { (student, first.Id), (student, first.Id), (other, second.Id) })
        {
            await GiveConsentAsync(client);
            (await client.PostAsJsonAsync($"/api/assessments/{id}/submit", answers)).EnsureSuccessStatusCode();
        }

        var mine = await student.GetFromJsonAsync<List<Guid>>("/api/assessments/mine/completed");
        var theirs = await other.GetFromJsonAsync<List<Guid>>("/api/assessments/mine/completed");

        mine.ShouldBe([first.Id]);
        theirs.ShouldBe([second.Id]);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyTheCallersSubmissions()
    {
        var admin = await _factory.CreateAuthenticatedClientAsync("Admin");
        var student = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var other = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var first = await PublishedAssessmentAsync(admin, SubscriptionTier.Free);
        var second = await PublishedAssessmentAsync(admin, SubscriptionTier.Free);
        var answers = new SubmitAssessmentRequest("""{"q1":"yes"}""", null);
        await GiveConsentAsync(student);
        await GiveConsentAsync(other);
        (await student.PostAsJsonAsync($"/api/assessments/{first.Id}/submit", answers)).EnsureSuccessStatusCode();
        (await other.PostAsJsonAsync($"/api/assessments/{second.Id}/submit", answers)).EnsureSuccessStatusCode();

        var mine = await student.GetFromJsonAsync<PagedResult<AssessmentSubmissionDto>>("/api/assessments/mine");
        var theirs = await other.GetFromJsonAsync<PagedResult<AssessmentSubmissionDto>>("/api/assessments/mine");

        mine!.TotalCount.ShouldBe(1);
        mine.Items.Select(item => item.AssessmentDefinitionId).ShouldBe([first.Id]);
        theirs!.TotalCount.ShouldBe(1);
        theirs.Items.Select(item => item.AssessmentDefinitionId).ShouldBe([second.Id]);
    }

    private static async Task GiveConsentAsync(HttpClient member) =>
        (await member.PostAsync("/api/profile/health-consent", content: null)).EnsureSuccessStatusCode();

    [Fact]
    public async Task HealthConsent_IsNeededToSubmit_AndWithdrawingDeletesOnlyTheMembersAnswers()
    {
        // COMP-7: one consent at sign-up covered everything and could only be withdrawn by deleting the account.
        var admin = await _factory.CreateAuthenticatedClientAsync("Admin");
        var student = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var other = await _factory.CreateAuthenticatedClientWithPlanAsync("Student", SubscriptionTier.Plus);
        var assessment = await PublishedAssessmentAsync(admin, SubscriptionTier.Free);
        var answers = new SubmitAssessmentRequest("""{"q1":"yes"}""", null);
        var submitUrl = $"/api/assessments/{assessment.Id}/submit";
        (await student.PostAsJsonAsync(submitUrl, answers)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        await GiveConsentAsync(student);
        await GiveConsentAsync(other);
        (await student.PostAsJsonAsync(submitUrl, answers)).EnsureSuccessStatusCode();
        (await other.PostAsJsonAsync(submitUrl, answers)).EnsureSuccessStatusCode();
        var given = await student.GetFromJsonAsync<HealthConsentDto>("/api/profile/health-consent");
        given!.GivenAt.ShouldNotBeNull();
        given.StoredSubmissions.ShouldBe(1);
        (await student.GetFromJsonAsync<MyDataExportDto>("/api/profile/export"))!.Profile.HealthDataConsentDate.ShouldNotBeNull();
        await GiveConsentAsync(student);
        (await student.GetFromJsonAsync<HealthConsentDto>("/api/profile/health-consent"))!.GivenAt.ShouldBe(given.GivenAt); // the first date stays

        (await student.DeleteAsync("/api/profile/health-consent")).EnsureSuccessStatusCode();

        (await student.GetFromJsonAsync<HealthConsentDto>("/api/profile/health-consent")).ShouldBe(new HealthConsentDto(null, 0));
        (await student.GetFromJsonAsync<PagedResult<AssessmentSubmissionDto>>("/api/assessments/mine"))!.TotalCount.ShouldBe(0);
        (await other.GetFromJsonAsync<PagedResult<AssessmentSubmissionDto>>("/api/assessments/mine"))!.TotalCount.ShouldBe(1);
        (await student.PostAsJsonAsync(submitUrl, answers)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task HealthConsent_OnlyTheMemberCanGiveOrWithdrawIt()
    {
        var (impersonator, _) = await _factory.CreateImpersonatingClientAsync();

        (await impersonator.PostAsync("/api/profile/health-consent", content: null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await impersonator.DeleteAsync("/api/profile/health-consent")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var submit = await impersonator.PostAsJsonAsync($"/api/assessments/{Guid.NewGuid()}/submit", new SubmitAssessmentRequest("{}", null));
        submit.StatusCode.ShouldBe(HttpStatusCode.Forbidden); // refused before the unknown id is looked up
        (await _factory.CreateClient().GetAsync("/api/profile/health-consent")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DetailAndSubmit_FreeUserWithoutAccess_Return403()
    {
        var admin = await _factory.CreateAuthenticatedClientAsync("Admin");
        var student = await _factory.CreateAuthenticatedClientAsync("Student");
        var assessment = await PublishedAssessmentAsync(admin, SubscriptionTier.Free);

        (await student.GetAsync($"/api/assessments/{assessment.Id}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var submit = await student.PostAsJsonAsync($"/api/assessments/{assessment.Id}/submit", new SubmitAssessmentRequest("""{"q1":"yes"}""", null));
        submit.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetMyCompleted_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/assessments/mine/completed")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
