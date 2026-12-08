using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.Web.Consumers;
using FitEdu.Web.Pages;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the admin assessment list: the delete dialog tells the admin how many submissions
/// the delete takes with it (P07-13).
/// </summary>
public class AdminAssessmentsPageTests : BunitContext
{
    private readonly IAdminAssessmentConsumer _assessmentConsumer = Substitute.For<IAdminAssessmentConsumer>();

    public AdminAssessmentsPageTests()
    {
        Services.AddSingleton(_assessmentConsumer);
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<AdminAssessments> RenderWithSubmissionCount(int submissionCount)
    {
        var row = new AssessmentDefinitionListItemDto(
            Guid.NewGuid(), "check_v1", "Readiness", true, submissionCount, DateTimeOffset.UtcNow, null, SubscriptionTier.Free);
        _assessmentConsumer
            .GetAssessmentsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>())
            .Returns(new PagedResult<AssessmentDefinitionListItemDto>([row], 1, 1, 10));

        var page = Render<AdminAssessments>();
        page.Find("button.btn-outline-danger").Click();
        return page;
    }

    [Fact]
    public void DeleteDialog_SeveralSubmissions_StatesTheCount()
    {
        var page = RenderWithSubmissionCount(7);

        page.Find(".modal-body p").TextContent.ShouldContain("7");
        page.Find(".modal-body p").TextContent.ShouldBe(
            ResourceFormat.Fill(AdminRes.ConfirmDeleteAssessmentWithSubmissionsFormat, 7));
    }

    [Fact]
    public void DeleteDialog_OneSubmission_UsesTheSingularText()
    {
        var page = RenderWithSubmissionCount(1);

        page.Find(".modal-body p").TextContent.ShouldBe(AdminRes.ConfirmDeleteAssessmentWithSubmissionsOne);
    }

    [Fact]
    public void DeleteDialog_NoSubmissions_KeepsTheShortQuestion()
    {
        var page = RenderWithSubmissionCount(0);

        page.Find(".modal-body p").TextContent.ShouldBe(AdminRes.ConfirmDeleteAssessment);
    }
}
