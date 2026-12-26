using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Infrastructure.Data;
using FitEdu.TestSupport;
using FitEdu.Web.Services;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

public class SubscriptionExpirySweeperTests
{
    private const string UserId = "user-1";

    private static SubscriptionPlan Plan(string name, SubscriptionTier tier) =>
        new() { Id = Guid.NewGuid(), Name = name, Tier = tier, Price = 0m, IsActive = true };

    private static SubscriptionExpirySweeper Build(ApplicationDbContext db, INotificationDispatcher? notifications = null)
    {
        var services = new ServiceCollection();
        // Singleton (not Scoped): the sweeper creates+disposes its own scope internally, and a
        // Scoped registration of an externally-owned, shared `db` would get disposed along with
        // that scope — breaking assertions the test makes against `db` afterward.
        services.AddSingleton<IApplicationDbContext>(_ => db);
        services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        services.AddSingleton(_ => notifications ?? Substitute.For<INotificationDispatcher>());
        var provider = services.BuildServiceProvider();

        return new SubscriptionExpirySweeper(provider, NullLogger<SubscriptionExpirySweeper>.Instance, TimeProvider.System);
    }

    [Fact]
    public async Task Sweep_ExpiredSubscription_RevertsToFreeAndRecordsExpiredTransaction()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro);
        var free = Plan("Free", SubscriptionTier.Free);
        db.SubscriptionPlans.AddRange(pro, free);
        db.UserSubscriptions.Add(new UserSubscription
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            SubscriptionPlanId = pro.Id,
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();

        await Build(db).SweepExpiredSubscriptionsAsync(CancellationToken.None);

        var active = await db.UserSubscriptions.SingleAsync(s => s.IsActive);
        active.SubscriptionPlanId.ShouldBe(free.Id);
        (await db.UserSubscriptions.CountAsync(s => s.SubscriptionPlanId == pro.Id && !s.IsActive)).ShouldBe(1);
        var txn = await db.BillingTransactions.SingleAsync();
        txn.Type.ShouldBe(BillingTransactionType.Expired);
        txn.UserId.ShouldBe(UserId);
    }

    [Fact]
    public async Task Sweep_NoExpiredSubscriptions_IsNoOp()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro);
        db.SubscriptionPlans.Add(pro);
        db.UserSubscriptions.Add(new UserSubscription
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            SubscriptionPlanId = pro.Id,
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        });
        await db.SaveChangesAsync();

        await Build(db).SweepExpiredSubscriptionsAsync(CancellationToken.None);

        (await db.UserSubscriptions.SingleAsync()).SubscriptionPlanId.ShouldBe(pro.Id);
        (await db.BillingTransactions.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Sweep_LifetimeSubscription_NeverExpires()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro Lifetime", SubscriptionTier.Pro);
        db.SubscriptionPlans.Add(pro);
        db.UserSubscriptions.Add(new UserSubscription
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            SubscriptionPlanId = pro.Id,
            IsActive = true,
            ExpiresAt = null
        });
        await db.SaveChangesAsync();

        await Build(db).SweepExpiredSubscriptionsAsync(CancellationToken.None);

        (await db.UserSubscriptions.SingleAsync()).IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task Sweep_NoFreePlanConfigured_LeavesExpiredSubscriptionUntouched()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro);
        db.SubscriptionPlans.Add(pro);
        db.UserSubscriptions.Add(new UserSubscription
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            SubscriptionPlanId = pro.Id,
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();

        await Build(db).SweepExpiredSubscriptionsAsync(CancellationToken.None);

        // No Free plan exists to revert to — the sweeper logs and retries next cycle rather
        // than leaving the user in a planless state.
        (await db.UserSubscriptions.SingleAsync()).IsActive.ShouldBeTrue();
    }

    /// <summary>While on, refuses to save a new subscription of one member, as a conflicting change of theirs would.</summary>
    private sealed class OneMemberFails(string userId) : SaveChangesInterceptor
    {
        public bool On { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            On && eventData.Context!.ChangeTracker.Entries<UserSubscription>().Any(entry => entry.State == EntityState.Added && entry.Entity.UserId == userId)
                ? throw new DbUpdateException("unique index")
                : base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    [Fact]
    public async Task Sweep_OneMemberFails_TheOthersAreRevertedToldAndReadAgain()
    {
        var conflict = new OneMemberFails("conflicting");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .AddInterceptors(conflict)
            .Options;
        var pro = Plan("Pro", SubscriptionTier.Pro);
        await using (var seed = new ApplicationDbContext(options))
        {
            seed.SubscriptionPlans.AddRange(pro, Plan("Free", SubscriptionTier.Free));
            foreach (var userId in new[] { "conflicting", "second", "third" })
            {
                seed.UserSubscriptions.Add(new UserSubscription
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    SubscriptionPlanId = pro.Id,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
                });
            }
            await seed.SaveChangesAsync();
        }
        conflict.On = true;
        var cache = new MemoryCache(new MemoryCacheOptions());
        cache.Set(SubscriptionCacheKeys.Status("second"), "still Pro");
        var notifications = Substitute.For<INotificationDispatcher>();
        var services = new ServiceCollection();
        services.AddScoped<IApplicationDbContext>(_ => new ApplicationDbContext(options));
        services.AddSingleton<IMemoryCache>(cache);
        services.AddSingleton(notifications);
        await using var provider = services.BuildServiceProvider();

        await new SubscriptionExpirySweeper(provider, NullLogger<SubscriptionExpirySweeper>.Instance, TimeProvider.System)
            .SweepExpiredSubscriptionsAsync(CancellationToken.None);

        await using var db = new ApplicationDbContext(options);
        var tiers = await db.UserSubscriptions.Include(s => s.SubscriptionPlan).Where(s => s.IsActive)
            .ToDictionaryAsync(s => s.UserId, s => s.SubscriptionPlan.Tier);
        tiers["conflicting"].ShouldBe(SubscriptionTier.Pro);
        tiers["second"].ShouldBe(SubscriptionTier.Free);
        tiers["third"].ShouldBe(SubscriptionTier.Free);
        cache.TryGetValue(SubscriptionCacheKeys.Status("second"), out _).ShouldBeFalse();
        await notifications.Received(1).DispatchAsync("third", NotificationType.SubscriptionExpiring, "SubscriptionExpired",
            Arg.Any<IReadOnlyList<string>>(), "/pricing", Arg.Any<CancellationToken>());
        await notifications.DidNotReceive().DispatchAsync("conflicting", Arg.Any<NotificationType>(), Arg.Any<string>(),
            Arg.Any<IReadOnlyList<string>>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Service_StartsWithASweepAndStopsQuietly()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro);
        db.SubscriptionPlans.AddRange(pro, Plan("Free", SubscriptionTier.Free));
        db.UserSubscriptions.Add(new UserSubscription
        {
            Id = Guid.NewGuid(), UserId = UserId, SubscriptionPlanId = pro.Id, ExpiresAt = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();
        var told = new TaskCompletionSource();
        var notifications = Substitute.For<INotificationDispatcher>();
        notifications.WhenForAnyArgs(n => n.DispatchAsync(default!, default, default!, default, default, default)).Do(_ => told.TrySetResult());
        using var sweeper = Build(db, notifications);

        await sweeper.StartAsync(CancellationToken.None);
        await told.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await sweeper.StopAsync(CancellationToken.None);

        sweeper.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
        (await db.UserSubscriptions.CountAsync(s => s.IsActive && s.SubscriptionPlan.Tier == SubscriptionTier.Free)).ShouldBe(1);
    }
}
