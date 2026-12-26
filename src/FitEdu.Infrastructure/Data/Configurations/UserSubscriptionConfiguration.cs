using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FitEdu.Domain.Entities;

namespace FitEdu.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core configuration for UserSubscription entity.
/// </summary>
public class UserSubscriptionConfiguration : IEntityTypeConfiguration<UserSubscription>
{
    public void Configure(EntityTypeBuilder<UserSubscription> builder)
    {
        builder.HasKey(us => us.Id);

        // Changing a subscription another request has just replaced must fail instead of reporting success.
        builder.Property(us => us.IsActive).IsConcurrencyToken();

        // Relationship: UserSubscription belongs to a User
        builder.HasOne(us => us.User)
            .WithMany(u => u.UserSubscriptions)
            .HasForeignKey(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relationship: UserSubscription references a SubscriptionPlan
        builder.HasOne(us => us.SubscriptionPlan)
            .WithMany(sp => sp.UserSubscriptions)
            .HasForeignKey(us => us.SubscriptionPlanId)
            .OnDelete(DeleteBehavior.Restrict);

        // Index for querying active subscriptions
        builder.HasIndex(us => us.IsActive);

        // Index for expiration queries (billing/renewal)
        builder.HasIndex(us => us.ExpiresAt);

        // Filtered unique index: only one active subscription per user. SQL Server and the SQLite test
        // context both build it (SQLite supports partial indexes); only the InMemory provider ignores it.
        builder.HasIndex(us => us.UserId)
            .HasFilter("[IsActive] = 1")
            .IsUnique()
            .HasDatabaseName("IX_UserSubscriptions_UserId_IsActive_Unique");
    }
}
