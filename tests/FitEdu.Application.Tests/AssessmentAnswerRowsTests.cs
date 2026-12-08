using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using Shouldly;
using Xunit;

namespace FitEdu.Application.Tests;

/// <summary>P07-3 / P07-4: the answer rows a page shows come from the schema, in the reader's language.</summary>
public class AssessmentAnswerRowsTests
{
    // Every seeded schema is sectioned: the questions sit inside sections, not at the root.
    private const string SectionedSchema =
        """{"sections":[{"id":"s1","title":"Energy","questions":[{"id":"q1","type":"rating","label":"How rested?","labelEl":"Πόσο ξεκούραστος;","min":1,"max":5}]},{"id":"s2","title":"Habits","questions":[{"id":"q2","type":"choice","label":"Do you train?","options":["Yes","No"],"optionsEl":["Ναι","Όχι"]},{"id":"q3","type":"multiselect","label":"Which?","options":["a, b","c"],"optionsEl":["α, β","γ"]}]}]}""";

    [Fact]
    public void Build_SectionedSchema_UsesTheQuestionLabelsInTheReadersLanguage()
    {
        const string answers = """{"q1":"4"}""";

        var english = AssessmentAnswerRows.Build(answers, SectionedSchema, isEl: false);
        var greek = AssessmentAnswerRows.Build(answers, SectionedSchema, isEl: true);

        english.ShouldHaveSingleItem().ShouldBe(new AssessmentAnswerRowDto("q1", "How rested?", "4"));
        greek.ShouldHaveSingleItem().Label.ShouldBe("Πόσο ξεκούραστος;");
    }

    [Fact]
    public void Build_AnswersComeInSchemaOrderNotAnswerOrder()
    {
        var rows = AssessmentAnswerRows.Build("""{"q2":"Yes","q1":"3"}""", SectionedSchema, isEl: false);

        rows.Select(row => row.QuestionId).ShouldBe(["q1", "q2"]);
    }

    [Fact]
    public void Build_AnswerWithoutAQuestion_ComesLastWithTheIdAsLabel()
    {
        var rows = AssessmentAnswerRows.Build("""{"gone":"x","q1":"3"}""", SectionedSchema, isEl: false);

        rows.Select(row => row.QuestionId).ShouldBe(["q1", "gone"]);
        rows[1].Label.ShouldBe("gone");
        rows[1].Value.ShouldBe("x");
    }

    [Theory]
    [InlineData("Yes", true, "Ναι")]   // an English stored choice, shown to a Greek reader
    [InlineData("Όχι", false, "No")]   // a Greek stored choice, shown to an English reader
    [InlineData("Ναι", true, "Ναι")]
    [InlineData("Yes", false, "Yes")]
    [InlineData("Maybe", true, "Maybe")] // not an option: shown as stored
    public void Build_SingleChoice_ShowsTheOptionInTheReadersLanguage(string stored, bool isEl, string expected)
    {
        var rows = AssessmentAnswerRows.Build($$"""{"q2":"{{stored}}"}""", SectionedSchema, isEl);

        rows.ShouldHaveSingleItem().Value.ShouldBe(expected);
    }

    [Fact]
    public void Build_Multiselect_TranslatesEachOptionAndJoinsThemWithCommaSpace()
    {
        const string answers = """{"q3":"[\"a, b\",\"γ\"]"}""";

        AssessmentAnswerRows.Build(answers, SectionedSchema, isEl: true).ShouldHaveSingleItem().Value.ShouldBe("α, β · γ");
        AssessmentAnswerRows.Build(answers, SectionedSchema, isEl: false).ShouldHaveSingleItem().Value.ShouldBe("a, b · c");
    }

    [Fact]
    public void Build_MultiselectStoredAsPlainText_IsShownAsStored()
    {
        AssessmentAnswerRows.Build("""{"q3":"c"}""", SectionedSchema, isEl: true).ShouldHaveSingleItem().Value.ShouldBe("γ");
    }

    [Fact]
    public void Build_OlderEditorKeys_AreRead()
    {
        const string schema = """{"questions":[{"id":"a","type":"single-select","labelEn":"Pick","labelEl":"Διάλεξε","optionsEn":["One"],"optionsEl":["Ένα"]}]}""";

        var row = AssessmentAnswerRows.Build("""{"a":"One"}""", schema, isEl: true).ShouldHaveSingleItem();

        row.Label.ShouldBe("Διάλεξε");
        row.Value.ShouldBe("Ένα");
    }

    [Theory]
    [InlineData(UnreadableAnswers.Marker)]
    [InlineData("not json")]
    [InlineData("[\"a\"]")]
    [InlineData("\"text\"")]
    [InlineData("")]
    [InlineData(null)]
    public void Build_UnreadableAnswers_GiveNoRows(string? answersJson) =>
        AssessmentAnswerRows.Build(answersJson, SectionedSchema, isEl: false).ShouldBeEmpty();

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    [InlineData("[]")]
    public void Build_UnreadableSchema_ShowsTheAnswersWithTheIdAsLabel(string? schemaJson)
    {
        var row = AssessmentAnswerRows.Build("""{"q1":"4"}""", schemaJson, isEl: false).ShouldHaveSingleItem();

        row.Label.ShouldBe("q1");
        row.Value.ShouldBe("4");
    }
}
