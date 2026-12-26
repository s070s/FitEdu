namespace FitEdu.Application.Common;

/// <summary>
/// How long the history of an active account is kept: chat messages, "new message" notifications, calls and
/// self-assessment answers. <c>HistoryRetentionPurgeService</c> deletes what is older. The period is the
/// owner's decision (no law names one); the privacy page and the consent text state it.
/// </summary>
public static class HistoryRetention
{
    public const int Months = 12;

    /// <summary>Records made before this moment are past their retention.</summary>
    public static DateTimeOffset CutoffUtc(DateTimeOffset now) => now.ToUniversalTime().AddMonths(-Months);
}
