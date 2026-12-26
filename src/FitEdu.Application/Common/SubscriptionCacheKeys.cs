namespace FitEdu.Application.Common;

/// <summary>Cache keys shared by everything that reads or changes a member's subscription.</summary>
public static class SubscriptionCacheKeys
{
    public static string Status(string userId) => $"sub_status:{userId}";
}
