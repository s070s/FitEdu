using System.Globalization;
using System.Text.Json;

namespace FitEdu.Application.Common;

/// <summary>
/// The check of a submitted assessment against its schema. The answers are stored as written, encrypted and
/// shown back to the member and to admins, so each one must be a short text of the kind its question asks for:
/// a rating inside the question's scale, a choice among its options.
/// </summary>
public static class AssessmentAnswerCheck
{
    /// <summary>The longest single answer; free-text answers are the only ones that come near it.</summary>
    public const int MaxAnswerLength = 2000;

    /// <summary>
    /// True when <paramref name="answersJson"/> is a JSON object of text values with no repeated name, every
    /// name is a question of the schema, every value fits its question and every required question has an
    /// answer. A schema that is not readable cannot be checked against and does not block the submission (DQ-4).
    /// </summary>
    public static bool Matches(string answersJson, string schemaJson)
    {
        if (!TryReadAnswers(answersJson, out var answers))
            return false;

        if (!AssessmentSchemaQuestions.TryRead(schemaJson, out var questions))
            return true;

        var questionById = new Dictionary<string, AssessmentQuestion>(StringComparer.Ordinal);
        foreach (var question in questions.Where(question => !string.IsNullOrWhiteSpace(question.Id)))
            questionById.TryAdd(question.Id, question);

        foreach (var (questionId, value) in answers)
        {
            if (!questionById.TryGetValue(questionId, out var question) || !Fits(question, value))
                return false;
        }

        // A multi-select answer is a JSON array of options; an empty one is no answer.
        return questionById.Values
            .Where(question => question.Required)
            .All(question => answers.TryGetValue(question.Id, out var value) && !MultiSelectAnswer.IsBlank(value));
    }

    /// <summary>True for no summary, or a summary that is a JSON object.</summary>
    public static bool IsObjectOrNull(string? summaryJson)
    {
        if (summaryJson is null)
            return true;

        try
        {
            using var document = JsonDocument.Parse(summaryJson);
            return document.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryReadAnswers(string answersJson, out Dictionary<string, string> answers)
    {
        answers = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(answersJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return false;

            foreach (var property in document.RootElement.EnumerateObject())
            {
                // A repeated name would let the later answer silently replace the earlier one.
                if (property.Value.ValueKind != JsonValueKind.String || !answers.TryAdd(property.Name, property.Value.GetString() ?? string.Empty))
                    return false;
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return answers.Values.All(value => value.Length <= MaxAnswerLength);
    }

    private static bool Fits(AssessmentQuestion question, string value)
    {
        // An unanswered optional question is fine; a required one is checked separately.
        if (MultiSelectAnswer.IsBlank(value))
            return true;

        if (AssessmentQuestionKinds.IsRatingScale(question.Type))
            return IsInsideScale(question, value);

        if (AssessmentQuestionKinds.IsSingleChoice(question.Type))
            return IsAnOption(question, value);

        if (AssessmentQuestionKinds.IsMultiSelect(question.Type))
            return (MultiSelectAnswer.TryParse(value) ?? [value]).All(option => string.IsNullOrWhiteSpace(option) || IsAnOption(question, option));

        return true;
    }

    private static bool IsInsideScale(AssessmentQuestion question, string value)
    {
        var min = question.Min ?? AssessmentSchemaQuestions.DefaultMin;
        var max = question.Max ?? AssessmentSchemaQuestions.DefaultMax;
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var rating) && rating >= min && rating <= max;
    }

    // The form shows the Greek options to a Greek reader, so either language's option text is a real answer.
    private static bool IsAnOption(AssessmentQuestion question, string value) =>
        question.OptionsEn.Contains(value, StringComparer.Ordinal) || question.OptionsEl.Contains(value, StringComparer.Ordinal);
}
