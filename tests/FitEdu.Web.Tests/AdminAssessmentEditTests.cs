using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.TestSupport;
using FitEdu.Web.Consumers;
using FitEdu.Web.Pages;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the admin assessment editor: opening a seeded assessment and saving it
/// unchanged must send back the same schema (sections, ids, types, Greek text, options and rating labels).
/// </summary>
public class AdminAssessmentEditTests : BunitContext
{
    private static readonly string AssessmentsFolder = Path.Combine(RepoPaths.SeedJsonRoot, "Assessments");

    private readonly IAdminAssessmentConsumer _assessmentConsumer = Substitute.For<IAdminAssessmentConsumer>();
    private readonly IAdminCategoryConsumer _categoryConsumer = Substitute.For<IAdminCategoryConsumer>();
    private SaveAssessmentDefinitionRequest? _savedRequest;

    public AdminAssessmentEditTests()
    {
        Services.AddSingleton(_assessmentConsumer);
        Services.AddSingleton(_categoryConsumer);
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        // The rich-text editors and the unsaved-changes guard call JS; loose mode answers with defaults.
        JSInterop.Mode = JSRuntimeMode.Loose;

        _categoryConsumer.GetAllCategoriesAsync().Returns([]);
        _assessmentConsumer
            .UpdateAssessmentAsync(Arg.Any<Guid>(), Arg.Do<SaveAssessmentDefinitionRequest>(request => _savedRequest = request))
            .Returns(call => new ApiSaveResult<AdminAssessmentDefinitionDto>(ApiActionResult.Success, Assessment(call.ArgAt<Guid>(0), "saved", "Saved", null, "{}")));
    }

    /// <summary>Every seeded assessment file name, one theory row each.</summary>
    public static TheoryData<string> SeedAssessmentFiles()
    {
        var files = new TheoryData<string>();
        foreach (var path in Directory.GetFiles(AssessmentsFolder, "*.json").Order(StringComparer.Ordinal))
            files.Add(Path.GetFileName(path));
        return files;
    }

    private static AdminAssessmentDefinitionDto Assessment(Guid id, string key, string titleEn, string? titleEl, string schemaJson) =>
        new(id, key, titleEn, titleEl, null, null, schemaJson, true, DateTimeOffset.UtcNow, null, null);

    [Theory]
    [MemberData(nameof(SeedAssessmentFiles))]
    public void AdminAssessmentEdit_RoundTrip_PreservesSections(string fileName)
    {
        using var seedFile = JsonDocument.Parse(File.ReadAllText(Path.Combine(AssessmentsFolder, fileName)));
        var seed = seedFile.RootElement;
        var originalSchema = seed.GetProperty("SchemaJson").GetString()!;
        var id = Guid.NewGuid();
        _assessmentConsumer.GetAssessmentAsync(id).Returns(Assessment(
            id,
            seed.GetProperty("Key").GetString()!,
            seed.GetProperty("Title").GetString()!,
            seed.GetProperty("TitleEl").GetString(),
            originalSchema));

        var page = Render<AdminAssessmentEdit>(parameters => parameters.Add(p => p.AssessmentId, id));
        page.FindAll("button").First(button => button.TextContent.Trim() == AdminRes.SaveAssessment).Click();

        _savedRequest.ShouldNotBeNull();
        var savedSchema = JsonNode.Parse(_savedRequest.SchemaJson);
        JsonNode.DeepEquals(JsonNode.Parse(originalSchema), savedSchema)
            .ShouldBeTrue($"{fileName} changed on save. Saved schema: {savedSchema?.ToJsonString()}");
    }

    [Fact]
    public void AdminAssessmentEdit_RequiredTier_IsLoadedPickedAndSaved()
    {
        var id = Guid.NewGuid();
        _assessmentConsumer.GetAssessmentAsync(id).Returns(Assessment(id, "tiered", "Tiered", null, "{}") with { RequiredTier = SubscriptionTier.Pro });

        var page = Render<AdminAssessmentEdit>(parameters => parameters.Add(p => p.AssessmentId, id));
        var radios = page.FindAll(".tier-selector input[type=radio]");
        radios.Count.ShouldBe(Enum.GetValues<SubscriptionTier>().Length);
        page.Find(".tier-option.selected").TextContent.Trim().ShouldBe(TierLabels.Name(SubscriptionTier.Pro));

        page.Find(".tier-selector input[value=Plus]").Change(true);
        page.FindAll("button").First(button => button.TextContent.Trim() == AdminRes.SaveAssessment).Click();

        _savedRequest.ShouldNotBeNull();
        _savedRequest.RequiredTier.ShouldBe(SubscriptionTier.Plus);
    }

    [Fact]
    public void AdminAssessmentEdit_Save_SendsBackTheRowVersionItLoaded()
    {
        // P07-14: the API refuses a save made over another admin's newer version only when it is told which version was loaded.
        var id = Guid.NewGuid();
        byte[] loadedVersion = [1, 2, 3, 4, 5, 6, 7, 8];
        _assessmentConsumer.GetAssessmentAsync(id).Returns(Assessment(id, "k", "T", null, "{}") with { RowVersion = loadedVersion });

        var page = Render<AdminAssessmentEdit>(parameters => parameters.Add(p => p.AssessmentId, id));
        ClickSave(page);

        _savedRequest.ShouldNotBeNull();
        _savedRequest.RowVersion.ShouldBe(loadedVersion);
    }

    private static void ClickSave(IRenderedComponent<AdminAssessmentEdit> page) =>
        page.FindAll("button").First(button => button.TextContent.Trim() == AdminRes.SaveAssessment).Click();

    private IRenderedComponent<AdminAssessmentEdit> SaveRefusedWith(ApiActionResult outcome)
    {
        var id = Guid.NewGuid();
        _assessmentConsumer.GetAssessmentAsync(id).Returns(Assessment(id, "k", "T", null, "{}"));
        _assessmentConsumer.UpdateAssessmentAsync(id, Arg.Any<SaveAssessmentDefinitionRequest>())
            .Returns(new ApiSaveResult<AdminAssessmentDefinitionDto>(outcome));
        var page = Render<AdminAssessmentEdit>(parameters => parameters.Add(p => p.AssessmentId, id));
        ClickSave(page);
        return page;
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "Question id q1 is used twice.")]
    [InlineData(HttpStatusCode.Conflict, "A self-assessment with the key \"k\" already exists. Choose a different key.")]
    [InlineData(HttpStatusCode.Conflict, "Someone else changed this item. Reload the page and try again.")]
    public void AdminAssessmentEdit_SaveRefused_ShowsTheReasonTheApiGave(HttpStatusCode status, string reason)
    {
        var page = SaveRefusedWith(ApiActionResult.Refused(status, reason));

        page.Find("div.alert-danger").TextContent.ShouldContain(reason);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "An internal detail.")]
    [InlineData(HttpStatusCode.Conflict, null)]
    public void AdminAssessmentEdit_SaveRefusedWithoutAShowableReason_ShowsTheGenericText(HttpStatusCode status, string? detail)
    {
        var page = SaveRefusedWith(ApiActionResult.Refused(status, detail));

        page.Find("div.alert-danger").TextContent.ShouldContain(AdminRes.AssessmentSaveFailed);
    }

    [Fact]
    public void AdminAssessmentEdit_SaveWithApiUnreachable_ShowsTheGenericText()
    {
        var page = SaveRefusedWith(ApiActionResult.Unreachable);

        page.Find("div.alert-danger").TextContent.ShouldContain(AdminRes.AssessmentSaveFailed);
    }
}
