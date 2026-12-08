using System.Text.Json;
using FitEdu.Application.DTOs;

namespace FitEdu.Application.Common;

/// <summary>
/// Turns a submission's stored answers into the rows a page shows: one label and one value per answer, in the
/// order of the schema's questions, in the reader's language. The pages render the rows and never read the
/// schema themselves (P07-3, P07-4).
/// </summary>
public static class AssessmentAnswerRows
{
    /// <summary>Joins the ticked options of a multi-select answer.</summary>
    public const string MultiSelectSeparator = ", ";

    /// <summary>
    /// The rows for <paramref name="answersJson"/>: first the answers of the schema's questions in schema order,
    /// then the answers whose id the schema lacks (label = the id). Empty for answers that cannot be read
    /// (the <see cref="UnreadableAnswers"/> marker, or JSON that is not an object). Never throws.
    /// </summary>
    public static IReadOnlyList<AssessmentAnswerRowDto> Build(string? answersJson, string? schemaJson, bool isEl)
    {
        var answers = ReadAnswers(answersJson);
        if (answers.Count == 0)
            return [];

        var rows = new List<AssessmentAnswerRowDto>();
        var shown = new HashSet<string>(StringComparer.Ordinal);

        foreach (var question in AssessmentSchemaQuestions.Read(schemaJson))
        {
            if (string.IsNullOrWhiteSpace(question.Id) || !shown.Add(question.Id) || !answers.TryGetValue(question.Id, out var value))
                continue;

            rows.Add(new AssessmentAnswerRowDto(question.Id, question.LabelFor(isEl), DisplayValue(question, value, isEl)));
        }

        foreach (var (questionId, value) in answers)
        {
            if (shown.Add(questionId))
                rows.Add(new AssessmentAnswerRowDto(questionId, questionId, value));
        }

        return rows;
    }

    private static string DisplayValue(AssessmentQuestion question, string value, bool isEl)
    {
        if (AssessmentQuestionKinds.IsSingleChoice(question.Type))
            return InReaderLanguage(question, value, isEl);

        if (AssessmentQuestionKinds.IsMultiSelect(question.Type))
        {
            var ticked = MultiSelectAnswer.TryParse(value) ?? [value];
            return string.Join(MultiSelectSeparator, ticked.Select(option => InReaderLanguage(question, option, isEl)));
        }

        return value;
    }

    // An option is stored as the text the member saw; the same index in the other language's list is its translation.
    private static string InReaderLanguage(AssessmentQuestion question, string option, bool isEl)
    {
        var index = question.OptionsEn.ToList().IndexOf(option);
        if (index < 0)
            index = question.OptionsEl.ToList().IndexOf(option);
        if (index < 0)
            return option;

        var readerOptions = isEl ? question.OptionsEl : question.OptionsEn;
        return index < readerOptions.Count && !string.IsNullOrWhiteSpace(readerOptions[index]) ? readerOptions[index] : option;
    }

    private static Dictionary<string, string> ReadAnswers(string? answersJson)
    {
        var answers = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(answersJson) || UnreadableAnswers.IsMarker(answersJson))
            return answers;

        try
        {
            using var document = JsonDocument.Parse(answersJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return answers;

            foreach (var property in document.RootElement.EnumerateObject())
            {
                answers[property.Name] = property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString() ?? string.Empty
                    : property.Value.GetRawText();
            }
        }
        catch (JsonException)
        {
            answers.Clear();
        }

        return answers;
    }
}
