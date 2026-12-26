using System.Linq.Expressions;
using FitEdu.Domain.Entities;

namespace FitEdu.Application.Extensions;

public static class UserSubscriptionExtensions
{
    /// <summary>
    /// The one rule for "the member's current subscription": active and not past its end. A row past its end
    /// stays <c>IsActive</c> until <c>SubscriptionExpirySweeper</c> gets to it and must not count (BIZ-1).
    /// </summary>
    public static Expression<Func<UserSubscription, bool>> IsCurrentAt(DateTime now) =>
        subscription => subscription.IsActive && (subscription.ExpiresAt == null || subscription.ExpiresAt > now);

    /// <summary>The subscriptions that count at <paramref name="now"/> (see <see cref="IsCurrentAt"/>).</summary>
    public static IQueryable<UserSubscription> CurrentlyActive(this IQueryable<UserSubscription> subscriptions, DateTime now) =>
        subscriptions.Where(IsCurrentAt(now));
}
