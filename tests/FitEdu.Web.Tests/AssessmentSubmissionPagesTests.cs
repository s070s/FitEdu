using System.Globalization;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Shared.Resources;
using FitEdu.Web.Consumers;
using FitEdu.Web.Pages;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the two pages that list submitted answers: both render the label/value rows the server
/// built (P07-3, P07-10, P07-11) and ask for them in the page's language.
/// </summary>
public class AssessmentSubmissionPagesTests : BunitContext
{
    private readonly IAssessmentConsumer _assessmentConsumer = Substitute.For<IAssessmentConsumer>();
    private readonly IAdminAssessmentConsumer _adminConsumer = Substitute.For<IAdminAssessmentConsumer>();

    private static readonly AssessmentAnswerRowDto[] Rows =
    [
        new("q1", "Hours of sleep", "Seven"),
        new("q2", "Notes", "")
    ];

    public AssessmentSubmissionPagesTests()
    {
        Services.AddSingleton(_assessmentConsumer);
        Services.AddSingleton(_adminConsumer);
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static AssessmentSubmissionDto Submission(IReadOnlyList<AssessmentAnswerRowDto>? answers, string answersJson = """{"q1":"7"}""") =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Sleep check", answersJson, null, DateTimeOffset.UtcNow, "Recovery", answers);

    [Fact]
    public void History_ModalShowsTheRowLabelsAndValuesFromTheServer()
    {
        var submission = Submission(Rows);
        _assessmentConsumer.GetMySubmissionsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new PagedResult<AssessmentSubmissionDto>([submission], 1, 1, 10));
        var cut = Render<AssessmentHistory>();

        cut.Find("button.latest-submission__action").Click();

        cut.FindAll("dl dt").Select(label => label.TextContent).ToList().ShouldBe(["Hours of sleep", "Notes"]);
        cut.FindAll("dl dd").Select(value => value.TextContent).ToList().ShouldBe(["Seven", "—"]);
        _assessmentConsumer.DidNotReceive().LookupAssessmentAsync(Arg.Any<Guid>(), Arg.Any<string>());
    }

    [Fact]
    public void History_WithoutRows_ShowsTheRawAnswers()
    {
        var submission = Submission(answers: [], answersJson: "unreadable");
        _assessmentConsumer.GetMySubmissionsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new PagedResult<AssessmentSubmissionDto>([submission], 1, 1, 10));
        var cut = Render<AssessmentHistory>();

        cut.Find("button.latest-submission__action").Click();

        cut.FindAll("dl dt").Count.ShouldBe(0);
        cut.Find("pre").TextContent.ShouldBe("unreadable");
    }

    [Fact]
    public void History_UnreadableAnswers_ShowASentenceInsteadOfTheMarker()
    {
        var submission = Submission(answers: [], answersJson: UnreadableAnswers.Marker) with { SummaryJson = UnreadableAnswers.Marker };
        _assessmentConsumer.GetMySubmissionsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new PagedResult<AssessmentSubmissionDto>([submission], 1, 1, 10));
        var cut = Render<AssessmentHistory>();

        cut.Find("button.latest-submission__action").Click();

        cut.Markup.ShouldNotContain(UnreadableAnswers.Marker);
        cut.Markup.ShouldContain(AssessmentRes.AnswersUnreadable);
    }

    [Fact]
    public void History_AsksForTheGreekRowsInAGreekCulture()
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo("el");
        try
        {
            _assessmentConsumer.GetMySubmissionsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
                .Returns(new PagedResult<AssessmentSubmissionDto>([], 0, 1, 10));

            Render<AssessmentHistory>();

            _assessmentConsumer.Received(1).GetMySubmissionsAsync(1, 10, "submittedat", "desc", "el");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void AdminSubmissions_ExpandedRowShowsTheRowLabelsAndValuesFromTheServer()
    {
        var item = new AssessmentSubmissionListItemDto(
            Guid.NewGuid(), "user-1", "ann@example.com", "Ann", """{"q1":"7"}""", null, DateTimeOffset.UtcNow, Rows);
        _adminConsumer.GetSubmissionsAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new PagedResult<AssessmentSubmissionListItemDto>([item], 1, 1, 10));
        var cut = Render<AdminAssessmentSubmissions>(parameters => parameters.Add(page => page.AssessmentId, Guid.NewGuid()));

        cut.Find("td.table-actions button").Click();

        cut.FindAll("dl dt").Select(label => label.TextContent).ToList().ShouldBe(["Hours of sleep", "Notes"]);
        cut.FindAll("dl dd").Select(value => value.TextContent).ToList().ShouldBe(["Seven", "—"]);
        _adminConsumer.Received(1).GetSubmissionsAsync(Arg.Any<Guid>(), 1, 10, "submittedat", "desc", "en");
    }

    [Fact]
    public void AdminSubmissions_UnreadableAnswers_ShowASentenceInsteadOfTheMarker()
    {
        var item = new AssessmentSubmissionListItemDto(
            Guid.NewGuid(), "user-1", "ann@example.com", "Ann", UnreadableAnswers.Marker, UnreadableAnswers.Marker, DateTimeOffset.UtcNow, []);
        _adminConsumer.GetSubmissionsAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new PagedResult<AssessmentSubmissionListItemDto>([item], 1, 1, 10));
        var cut = Render<AdminAssessmentSubmissions>(parameters => parameters.Add(page => page.AssessmentId, Guid.NewGuid()));

        cut.Find("td.table-actions button").Click();

        cut.Markup.ShouldNotContain(UnreadableAnswers.Marker);
        cut.Markup.ShouldContain(AssessmentRes.AnswersUnreadable);
    }
}
