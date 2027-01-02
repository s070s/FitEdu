using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.TestSupport;
using FitEdu.Application.ApiServices;
using FitEdu.Infrastructure.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Shared.Resources.Messages;
using Shouldly;
using Xunit;

namespace FitEdu.Application.Tests;

public class SubscriptionServiceTests
{
    private const string UserId = "user-1";

    private static SubscriptionService NewService(
        ApplicationDbContext db, bool mockPayment = true, INotificationDispatcher? notifications = null, bool isDevelopment = true,
        TimeProvider? timeProvider = null, IMemoryCache? cache = null)
    {
        var paymentOptions = Options.Create(new PaymentOptions { MockEnabled = mockPayment });

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName = isDevelopment ? Environments.Development : Environments.Production;

        return new SubscriptionService(
            db, NullLogger<SubscriptionService>.Instance, cache ?? new MemoryCache(new MemoryCacheOptions()),
            notifications ?? Substitute.For<INotificationDispatcher>(), paymentOptions, environment, timeProvider ?? TimeProvider.System);
    }

    private static SubscriptionPlan Plan(
        string name, SubscriptionTier tier, decimal price,
        BillingPeriod period = BillingPeriod.Monthly, bool active = true, string? featuresJson = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Tier = tier,
            Price = price,
            BillingPeriod = period,
            IsActive = active,
            FeaturesJson = featuresJson
        };

    private static UserSubscription ActiveSub(SubscriptionPlan plan, DateTime? expiresAt = null) =>
        new() { Id = Guid.NewGuid(), UserId = UserId, SubscriptionPlanId = plan.Id, IsActive = true, ExpiresAt = expiresAt };

    // ---- GetPlansAsync -------------------------------------------------------

    [Fact]
    public async Task GetPlans_Greek_ReturnsTheGreekDescription_AndFallsBackToEnglishWithoutOne()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var free = Plan("Free", SubscriptionTier.Free, 0m);
        free.Description = "Start free.";
        free.DescriptionEl = "Ξεκίνα δωρεάν.";
        var plus = Plan("Plus", SubscriptionTier.Plus, 9.99m);
        plus.Description = "Every Free and Plus course.";
        db.SubscriptionPlans.AddRange(free, plus);
        await db.SaveChangesAsync();
        var service = NewService(db);

        var greek = await service.GetPlansAsync("el");
        var english = await service.GetPlansAsync("en");

        greek.Select(plan => plan.Description).ShouldBe(["Ξεκίνα δωρεάν.", "Every Free and Plus course."]);
        english.Select(plan => plan.Description).ShouldBe(["Start free.", "Every Free and Plus course."]);
    }

    [Fact]
    public async Task GetPlans_ReturnsActiveOnly_OrderedByTierThenPrice()
    {
        await using var db = DbContextFactory.CreateInMemory();
        db.SubscriptionPlans.AddRange(
            Plan("PlusDear", SubscriptionTier.Plus, 5m),
            Plan("Free", SubscriptionTier.Free, 0m),
            Plan("PlusCheap", SubscriptionTier.Plus, 3m),
            Plan("InactivePro", SubscriptionTier.Pro, 9m, active: false));
        await db.SaveChangesAsync();

        var plans = await NewService(db).GetPlansAsync();

        plans.Select(p => p.Name).ShouldBe(["Free", "PlusCheap", "PlusDear"]);
    }

    [Fact]
    public async Task GetPlans_DeserializesFeaturesJson()
    {
        await using var db = DbContextFactory.CreateInMemory();
        db.SubscriptionPlans.Add(Plan("Plus", SubscriptionTier.Plus, 5m,
            featuresJson: """{"MaxCourses":3,"AssessmentAccess":true,"CertificateAccess":true,"PrioritySupport":false}"""));
        await db.SaveChangesAsync();

        var plan = (await NewService(db).GetPlansAsync()).Single();

        plan.Features!.MaxCourses.ShouldBe(3);
        plan.Features.AssessmentAccess.ShouldBeTrue();
        plan.Features.PrioritySupport.ShouldBeFalse();
    }

    [Fact]
    public async Task GetPlans_MalformedFeaturesJson_ReturnsNullFeatures()
    {
        await using var db = DbContextFactory.CreateInMemory();
        db.SubscriptionPlans.Add(Plan("Plus", SubscriptionTier.Plus, 5m, featuresJson: "not-json"));
        await db.SaveChangesAsync();

        (await NewService(db).GetPlansAsync()).Single().Features.ShouldBeNull();
    }

    // ---- GetUserStatusAsync --------------------------------------------------

    [Fact]
    public async Task GetUserStatus_NoSubscription_ReturnsFreeDefaults()
    {
        await using var db = DbContextFactory.CreateInMemory();

        var status = await NewService(db).GetUserStatusAsync(UserId);

        status.Tier.ShouldBe(SubscriptionTier.Free);
        status.PlanName.ShouldBe("Free");
        status.Features!.MaxCourses.ShouldBe(1);
        status.Features.AssessmentAccess.ShouldBeFalse();
    }

    [Fact]
    public async Task GetUserStatus_ActiveSubscription_MapsPlan()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(ActiveSub(plan));
        await db.SaveChangesAsync();

        var status = await NewService(db).GetUserStatusAsync(UserId);

        status.Tier.ShouldBe(SubscriptionTier.Pro);
        status.PlanName.ShouldBe("Pro");
    }

    [Fact]
    public async Task GetUserStatus_ExpiredSubscription_ReturnsFreeDefaults()
    {
        // BIZ-1: IsActive alone isn't enough — a subscription past ExpiresAt but not yet swept
        // by SubscriptionExpirySweeper must not grant paid access.
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(ActiveSub(plan, expiresAt: DateTime.UtcNow.AddDays(-1)));
        await db.SaveChangesAsync();

        var status = await NewService(db).GetUserStatusAsync(UserId);

        status.Tier.ShouldBe(SubscriptionTier.Free);
        status.PlanName.ShouldBe("Free");
    }

    [Fact]
    public async Task GetUserStatus_NotYetExpiredSubscription_StillActive()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(ActiveSub(plan, expiresAt: DateTime.UtcNow.AddDays(1)));
        await db.SaveChangesAsync();

        (await NewService(db).GetUserStatusAsync(UserId)).Tier.ShouldBe(SubscriptionTier.Pro);
    }

    [Fact]
    public async Task GetUserStatus_SecondCall_ServedFromCache()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        var sub = ActiveSub(plan);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(sub);
        await db.SaveChangesAsync();
        var svc = NewService(db);

        var first = await svc.GetUserStatusAsync(UserId);
        // Mutate the underlying row WITHOUT going through a cache-evicting method.
        sub.IsActive = false;
        await db.SaveChangesAsync();
        var second = await svc.GetUserStatusAsync(UserId);

        second.Tier.ShouldBe(first.Tier);          // still Pro from cache
        second.Tier.ShouldBe(SubscriptionTier.Pro);
    }

    // ---- GetUserTierAsync ----------------------------------------------------

    [Fact]
    public async Task GetUserTier_NoSubscription_ReturnsFree()
    {
        await using var db = DbContextFactory.CreateInMemory();

        (await NewService(db).GetUserTierAsync(UserId)).ShouldBe(SubscriptionTier.Free);
    }

    [Fact]
    public async Task GetUserTier_ActiveSubscription_ReturnsTier()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Plus", SubscriptionTier.Plus, 5m);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(ActiveSub(plan));
        await db.SaveChangesAsync();

        (await NewService(db).GetUserTierAsync(UserId)).ShouldBe(SubscriptionTier.Plus);
    }

    [Fact]
    public async Task GetUserTier_ExpiredSubscription_ReturnsFree()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Plus", SubscriptionTier.Plus, 5m);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(ActiveSub(plan, expiresAt: DateTime.UtcNow.AddMinutes(-1)));
        await db.SaveChangesAsync();

        (await NewService(db).GetUserTierAsync(UserId)).ShouldBe(SubscriptionTier.Free);
    }

    // ---- CreateCheckoutSessionAsync -----------------------------------------

    [Fact]
    public async Task CreateCheckout_PlanMissing_IsRefusedWithAReason()
    {
        await using var db = DbContextFactory.CreateInMemory();

        var result = await NewService(db).CreateCheckoutSessionAsync(UserId, Guid.NewGuid());

        result.StatusCode.ShouldBe(400);
        result.ErrorMessage.ShouldBe(ErrorMessagesRes.PlanNotAvailable);
    }

    [Fact]
    public async Task CreateCheckout_MockDisabled_ReturnsPendingWithoutPersisting()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();

        var result = await NewService(db, mockPayment: false).CreateCheckoutSessionAsync(UserId, plan.Id);

        result.StatusCode.ShouldBe(503);
        result.ErrorMessage.ShouldBe(ErrorMessagesRes.PaymentNotAvailable);
        (await db.UserSubscriptions.CountAsync()).ShouldBe(0);
        (await db.BillingTransactions.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task CreateCheckout_NoCurrentPlan_RecordsPurchase()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();

        var result = await NewService(db).CreateCheckoutSessionAsync(UserId, plan.Id);

        result.Value!.Status.ShouldBe("complete");
        result.Value.CheckoutUrl.ShouldNotBeNull();
        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(BillingTransactionType.Purchase);
    }

    [Fact]
    public async Task CreateCheckout_Mock_MarksTransactionDescriptionAsMock()
    {
        // BIZ-4: a mock (unpaid) grant must never be mistaken for a real charge in reporting.
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();

        await NewService(db).CreateCheckoutSessionAsync(UserId, plan.Id);

        (await db.BillingTransactions.SingleAsync()).Description.ShouldStartWith("[MOCK]");
    }

    [Fact]
    public async Task CreateCheckout_MockEnabledOutsideDevelopment_ReturnsPendingWithoutPersisting()
    {
        // BIZ-4: Payment:MockEnabled=true must never grant a free plan outside Development —
        // the environment check guards against an accidental config flag in a real deployment.
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();

        var result = await NewService(db, mockPayment: true, isDevelopment: false)
            .CreateCheckoutSessionAsync(UserId, plan.Id);

        result.StatusCode.ShouldBe(503);
        result.ErrorMessage.ShouldBe(ErrorMessagesRes.PaymentNotAvailable);
        (await db.UserSubscriptions.CountAsync()).ShouldBe(0);
        (await db.BillingTransactions.CountAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData(SubscriptionTier.Plus, SubscriptionTier.Pro, BillingTransactionType.Upgrade)]
    [InlineData(SubscriptionTier.Pro, SubscriptionTier.Plus, BillingTransactionType.Downgrade)]
    public async Task CreateCheckout_TierChange_RecordsUpgradeOrDowngrade(
        SubscriptionTier current, SubscriptionTier target, BillingTransactionType expected)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var currentPlan = Plan("Current", current, 5m);
        var targetPlan = Plan("Target", target, 10m);
        db.SubscriptionPlans.AddRange(currentPlan, targetPlan);
        db.UserSubscriptions.Add(ActiveSub(currentPlan));
        await db.SaveChangesAsync();

        await NewService(db).CreateCheckoutSessionAsync(UserId, targetPlan.Id);

        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(expected);
    }

    [Fact]
    public async Task CreateCheckout_SamePlan_RecordsRenewal()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        db.UserSubscriptions.Add(ActiveSub(plan));
        await db.SaveChangesAsync();

        await NewService(db).CreateCheckoutSessionAsync(UserId, plan.Id);

        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(BillingTransactionType.Renewal);
    }

    [Fact]
    public async Task CreateCheckout_SameTierDifferentPlan_RecordsPlanSwitch()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var monthly = Plan("Plus Monthly", SubscriptionTier.Plus, 5m, BillingPeriod.Monthly);
        var yearly = Plan("Plus Yearly", SubscriptionTier.Plus, 50m, BillingPeriod.Yearly);
        db.SubscriptionPlans.AddRange(monthly, yearly);
        db.UserSubscriptions.Add(ActiveSub(monthly));
        await db.SaveChangesAsync();

        await NewService(db).CreateCheckoutSessionAsync(UserId, yearly.Id);

        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(BillingTransactionType.PlanSwitch);
    }

    // ---- AssignPlanAsync -----------------------------------------------------

    [Fact]
    public async Task AssignPlan_StagesWithoutPersisting()
    {
        const string dbName = "assign-no-save";
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        var existing = Plan("Plus", SubscriptionTier.Plus, 5m);
        await using (var seed = DbContextFactory.CreateInMemory(dbName))
        {
            seed.SubscriptionPlans.AddRange(plan, existing);
            seed.UserSubscriptions.Add(ActiveSub(existing));
            await seed.SaveChangesAsync();
        }

        await using (var work = DbContextFactory.CreateInMemory(dbName))
        {
            await NewService(work).AssignPlanAsync(UserId, plan.Id);
            // intentionally no SaveChanges by the SUT
        }

        await using var verify = DbContextFactory.CreateInMemory(dbName);
        var subs = await verify.UserSubscriptions.ToListAsync();
        subs.Count.ShouldBe(1);                 // new sub was never persisted
        subs.Single().IsActive.ShouldBeTrue();    // existing deactivation was never persisted
    }

    [Fact]
    public async Task AssignPlan_UnknownPlan_Throws()
    {
        await using var db = DbContextFactory.CreateInMemory();

        await Should.ThrowAsync<InvalidOperationException>(
            () => NewService(db).AssignPlanAsync(UserId, Guid.NewGuid()));
    }

    [Theory]
    [InlineData(BillingPeriod.Lifetime, false)]
    [InlineData(BillingPeriod.Monthly, true)]
    [InlineData(BillingPeriod.Quarterly, true)]
    [InlineData(BillingPeriod.Yearly, true)]
    public async Task AssignPlan_SetsExpiryPerBillingPeriod(BillingPeriod period, bool expectExpiry)
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("P", SubscriptionTier.Pro, 1m, period);
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();

        await NewService(db).AssignPlanAsync(UserId, plan.Id);
        await db.SaveChangesAsync();

        var sub = await db.UserSubscriptions.SingleAsync(s => s.IsActive);
        sub.ExpiresAt.HasValue.ShouldBe(expectExpiry);
    }

    // ---- AssignFreePlanAsync -------------------------------------------------

    [Fact]
    public async Task AssignFreePlan_AssignsAndRecordsTransaction()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var free = Plan("Free", SubscriptionTier.Free, 0m);
        db.SubscriptionPlans.Add(free);
        await db.SaveChangesAsync();

        await NewService(db).AssignFreePlanAsync(UserId);

        (await db.UserSubscriptions.CountAsync(s => s.IsActive && s.SubscriptionPlanId == free.Id)).ShouldBe(1);
        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(BillingTransactionType.FreePlanAssignment);
    }

    [Fact]
    public async Task AssignFreePlan_NoFreePlan_IsNoOp()
    {
        await using var db = DbContextFactory.CreateInMemory();

        await NewService(db).AssignFreePlanAsync(UserId);

        (await db.UserSubscriptions.CountAsync()).ShouldBe(0);
    }

    // ---- CancelSubscriptionAsync --------------------------------------------

    [Fact]
    public async Task Cancel_NoActiveSubscription_ReturnsFailure()
    {
        await using var db = DbContextFactory.CreateInMemory();

        var result = await NewService(db).CancelSubscriptionAsync(UserId);

        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public async Task Cancel_AlreadyFree_ReturnsFailure()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var free = Plan("Free", SubscriptionTier.Free, 0m);
        db.SubscriptionPlans.Add(free);
        db.UserSubscriptions.Add(ActiveSub(free));
        await db.SaveChangesAsync();

        (await NewService(db).CancelSubscriptionAsync(UserId)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public async Task Cancel_NoFreePlanAvailable_ReturnsFailure()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(pro);
        db.UserSubscriptions.Add(ActiveSub(pro));
        await db.SaveChangesAsync();

        (await NewService(db).CancelSubscriptionAsync(UserId)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public async Task Cancel_ActivePaidPlanWithNoExpiry_DowngradesToFreeImmediately()
    {
        // Lifetime plans (ExpiresAt = null) have no period-end to wait out.
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        var free = Plan("Free", SubscriptionTier.Free, 0m);
        db.SubscriptionPlans.AddRange(pro, free);
        db.UserSubscriptions.Add(ActiveSub(pro));
        await db.SaveChangesAsync();

        var result = await NewService(db).CancelSubscriptionAsync(UserId);

        result.IsSuccess.ShouldBeTrue();
        var active = await db.UserSubscriptions.SingleAsync(s => s.IsActive);
        active.SubscriptionPlanId.ShouldBe(free.Id);
        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(BillingTransactionType.Downgrade);
    }

    [Fact]
    public async Task Cancel_ActivePaidPlanWithExpiresAt_KeepsAccessUntilExpiry()
    {
        // BIZ-2: cancelling a metered plan must not forfeit the period already paid for —
        // the subscription stays active/paid-tier, just stamped CancelledAt, until
        // SubscriptionExpirySweeper reverts it to Free at ExpiresAt.
        await using var db = DbContextFactory.CreateInMemory();
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        var expiresAt = DateTime.UtcNow.AddDays(20);
        db.SubscriptionPlans.Add(pro);
        var sub = ActiveSub(pro, expiresAt);
        db.UserSubscriptions.Add(sub);
        await db.SaveChangesAsync();

        var result = await NewService(db).CancelSubscriptionAsync(UserId);

        result.IsSuccess.ShouldBeTrue();
        var active = await db.UserSubscriptions.SingleAsync(s => s.IsActive);
        active.SubscriptionPlanId.ShouldBe(pro.Id);
        active.CancelledAt.ShouldNotBeNull();
        active.ExpiresAt.ShouldBe(expiresAt);
        (await db.BillingTransactions.CountAsync()).ShouldBe(0);
    }

    // ---- FE-PIECE-09: dates, limits, conflicts, messages -----------------------

    private static readonly DateTime Now = new(2026, 1, 31, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<ApplicationDbContext> DbWithAsync(params object[] rows)
    {
        var db = DbContextFactory.CreateInMemory();
        db.AddRange(rows);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return db;
    }

    [Theory]
    [InlineData(BillingPeriod.Monthly, "2026-02-28")]
    [InlineData(BillingPeriod.Quarterly, "2026-04-30")]
    [InlineData(BillingPeriod.Yearly, "2027-01-31")]
    public async Task CreateCheckout_EndsAtTheEndOfThePeriod(BillingPeriod period, string expectedDay)
    {
        var plan = Plan("P", SubscriptionTier.Pro, 1m, period);
        await using var db = await DbWithAsync(plan);

        await NewService(db, timeProvider: new FixedTimeProvider(Now)).CreateCheckoutSessionAsync(UserId, plan.Id);

        var sub = await db.UserSubscriptions.SingleAsync();
        sub.StartedAt.ShouldBe(Now);
        sub.ExpiresAt!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture).ShouldBe(expectedDay);
    }

    [Fact]
    public async Task CreateCheckout_RenewedEarly_AddsAPeriodToTheRunningOne()
    {
        var plan = Plan("Plus", SubscriptionTier.Plus, 9.99m);
        await using var db = await DbWithAsync(plan, ActiveSub(plan, Now.AddDays(10)));

        await NewService(db, timeProvider: new FixedTimeProvider(Now)).CreateCheckoutSessionAsync(UserId, plan.Id);

        (await db.UserSubscriptions.SingleAsync(s => s.IsActive)).ExpiresAt.ShouldBe(Now.AddDays(10).AddMonths(1));
    }

    [Fact]
    public async Task CreateCheckout_RenewedAfterCancelling_RunsOnAsNotCancelled()
    {
        var plan = Plan("Plus", SubscriptionTier.Plus, 9.99m);
        var cancelled = ActiveSub(plan, Now.AddDays(10));
        cancelled.CancelledAt = Now.AddDays(-1);
        await using var db = await DbWithAsync(plan, cancelled);

        await NewService(db, timeProvider: new FixedTimeProvider(Now)).CreateCheckoutSessionAsync(UserId, plan.Id);

        var running = await db.UserSubscriptions.SingleAsync(s => s.IsActive);
        running.CancelledAt.ShouldBeNull();
        running.ExpiresAt.ShouldBe(Now.AddDays(10).AddMonths(1));
    }

    [Fact]
    public async Task CreateCheckout_AfterThePlanEndedButBeforeTheSweep_IsAPurchaseFromToday()
    {
        var plan = Plan("Plus", SubscriptionTier.Plus, 9.99m);
        await using var db = await DbWithAsync(plan, ActiveSub(plan, Now));

        await NewService(db, timeProvider: new FixedTimeProvider(Now)).CreateCheckoutSessionAsync(UserId, plan.Id);

        (await db.BillingTransactions.SingleAsync()).Type.ShouldBe(BillingTransactionType.Purchase);
        (await db.UserSubscriptions.SingleAsync(s => s.IsActive)).ExpiresAt.ShouldBe(Now.AddMonths(1));
    }

    [Fact]
    public async Task CreateCheckout_FreePlan_IsRefusedAndKeepsThePaidPlan()
    {
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        var free = Plan("Free", SubscriptionTier.Free, 0m, BillingPeriod.Lifetime);
        await using var db = await DbWithAsync(pro, free, ActiveSub(pro, Now.AddDays(10)));
        var service = NewService(db, timeProvider: new FixedTimeProvider(Now));

        var result = await service.CreateCheckoutSessionAsync(UserId, free.Id);

        result.ErrorMessage.ShouldBe(ErrorMessagesRes.FreePlanNeedsNoCheckout);
        (await service.GetUserTierAsync(UserId)).ShouldBe(SubscriptionTier.Pro);
    }

    [Fact]
    public async Task CreateCheckout_NotificationFails_ThePlanIsStillActive()
    {
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        await using var db = await DbWithAsync(plan);
        var notifications = Substitute.For<INotificationDispatcher>();
        notifications.DispatchAsync(default!, default, default!, default, default, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("hub down"));

        var result = await NewService(db, notifications: notifications).CreateCheckoutSessionAsync(UserId, plan.Id);

        result.IsSuccess.ShouldBeTrue();
        (await db.UserSubscriptions.CountAsync(s => s.IsActive)).ShouldBe(1);
    }

    [Fact]
    public async Task CreateCheckout_AnotherRequestWonTheRace_AnswersAConflictAndSendsNothing()
    {
        await using var db = DbContextFactory.CreateSqlite();
        db.Users.Add(new ApplicationUser { Id = UserId, UserName = "m", FirstName = "Maria", LastName = "Papa" });
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();
        // Staged but not yet stored: the service does not see it, and its own row then breaks the unique index.
        db.UserSubscriptions.Add(ActiveSub(plan));
        var notifications = Substitute.For<INotificationDispatcher>();

        var result = await NewService(db, notifications: notifications).CreateCheckoutSessionAsync(UserId, plan.Id);

        result.StatusCode.ShouldBe(409);
        result.ErrorMessage.ShouldBe(ErrorMessagesRes.SubscriptionJustChanged);
        notifications.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancel_Twice_IsRefusedTheSecondTimeAndKeepsTheFirstDate()
    {
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        await using var db = await DbWithAsync(pro, ActiveSub(pro, Now.AddDays(10)));
        await NewService(db, timeProvider: new FixedTimeProvider(Now)).CancelSubscriptionAsync(UserId);

        var again = await NewService(db, timeProvider: new FixedTimeProvider(Now.AddDays(1))).CancelSubscriptionAsync(UserId);

        again.StatusCode.ShouldBe(409);
        (await db.UserSubscriptions.SingleAsync()).CancelledAt.ShouldBe(Now);
    }

    [Fact]
    public async Task Cancel_AfterThePlanEndedButBeforeTheSweep_SaysAlreadyFree()
    {
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        await using var db = await DbWithAsync(pro, ActiveSub(pro, Now));

        var result = await NewService(db, timeProvider: new FixedTimeProvider(Now)).CancelSubscriptionAsync(UserId);

        result.ErrorMessage.ShouldBe(ErrorMessagesRes.AlreadyOnFreePlan);
    }

    [Fact]
    public async Task Cancel_GreekMember_ReadsGreekWithTheDateInTheMembersTimeZone()
    {
        using var culture = new CultureScope();
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("el-GR");
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        // 22:30 UTC on 31 March is already 1 April in Athens.
        await using var db = await DbWithAsync(pro, ActiveSub(pro, new DateTime(2026, 3, 31, 22, 30, 0, DateTimeKind.Utc)));

        var result = await NewService(db, timeProvider: new FixedTimeProvider(Now)).CancelSubscriptionAsync(UserId);

        result.Value!.Message.ShouldBe("Το πλάνο Pro ακυρώθηκε. Θα διατηρήσεις την πρόσβαση έως 1/4/2026.");
    }

    [Fact]
    public async Task GetUserStatus_AfterCancelling_CarriesTheCancellationDate()
    {
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        await using var db = await DbWithAsync(pro, ActiveSub(pro, Now.AddDays(10)));
        var service = NewService(db, timeProvider: new FixedTimeProvider(Now));
        (await service.GetUserStatusAsync(UserId)).CancelledAt.ShouldBeNull();

        await service.CancelSubscriptionAsync(UserId);

        var status = await service.GetUserStatusAsync(UserId);
        status.CancelledAt.ShouldBe(Now);
        status.Tier.ShouldBe(SubscriptionTier.Pro);
    }

    [Theory]
    [InlineData(10, 10)] // ends sooner than the usual cache time
    [InlineData(3600, 30)]
    public async Task GetUserStatus_IsNeverCachedPastTheEndOfThePlan(int secondsLeft, int expectedSeconds)
    {
        var pro = Plan("Pro", SubscriptionTier.Pro, 20m);
        await using var db = await DbWithAsync(pro, ActiveSub(pro, Now.AddSeconds(secondsLeft)));
        var cache = Substitute.For<IMemoryCache>();
        var entry = Substitute.For<ICacheEntry>();
        cache.CreateEntry(Arg.Any<object>()).Returns(entry);

        await NewService(db, timeProvider: new FixedTimeProvider(Now), cache: cache).GetUserStatusAsync(UserId);

        entry.AbsoluteExpirationRelativeToNow.ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    /// <summary>Lets another request replace the member's plan just before the first save goes through.</summary>
    private sealed class PlanReplacedMeanwhile(DbContextOptions<ApplicationDbContext> otherRequest) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await using var db = new ApplicationDbContext(otherRequest);
            (await db.UserSubscriptions.SingleAsync(cancellationToken)).IsActive = false;
            await db.SaveChangesAsync(cancellationToken);
            return result;
        }
    }

    [Fact]
    public async Task Cancel_ThePlanWasReplacedMeanwhile_AnswersAConflictInsteadOfSuccess()
    {
        var plain = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;
        var plus = Plan("Plus", SubscriptionTier.Plus, 9.99m);
        await using (var seed = new ApplicationDbContext(plain))
        {
            seed.AddRange(plus, ActiveSub(plus, Now.AddDays(10)));
            await seed.SaveChangesAsync();
        }
        await using var db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>(plain).AddInterceptors(new PlanReplacedMeanwhile(plain)).Options);

        var result = await NewService(db, timeProvider: new FixedTimeProvider(Now)).CancelSubscriptionAsync(UserId);

        result.StatusCode.ShouldBe(409);
        result.ErrorMessage.ShouldBe(ErrorMessagesRes.SubscriptionJustChanged);
    }

    // ---- GetBillingOverviewAsync --------------------------------------------

    [Fact]
    public async Task GetBillingOverview_OrdersTransactionsNewestFirst()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var plan = Plan("Pro", SubscriptionTier.Pro, 20m);
        db.SubscriptionPlans.Add(plan);
        db.BillingTransactions.AddRange(
            Txn(plan, "2020", new DateTime(2020, 1, 1)),
            Txn(plan, "2022", new DateTime(2022, 1, 1)),
            Txn(plan, "2021", new DateTime(2021, 1, 1)));
        await db.SaveChangesAsync();

        var overview = await NewService(db).GetBillingOverviewAsync(UserId);

        overview.Transactions.Items.Select(t => t.Description).ShouldBe(["2022", "2021", "2020"]);
        overview.CurrentSubscription.ShouldNotBeNull();
    }

    [Fact]
    public async Task GetBillingOverview_ClampsPagingArguments()
    {
        // API-7: clamp-to-max semantics — an oversized pageSize is capped at 100, not reset
        // to some smaller default.
        await using var db = DbContextFactory.CreateInMemory();

        var overview = await NewService(db).GetBillingOverviewAsync(UserId, page: 0, pageSize: 999);

        overview.Transactions.Page.ShouldBe(1);
        overview.Transactions.PageSize.ShouldBe(100);
    }

    private static BillingTransaction Txn(SubscriptionPlan plan, string description, DateTime createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            SubscriptionPlanId = plan.Id,
            Amount = plan.Price,
            Currency = "EUR",
            Type = BillingTransactionType.Purchase,
            Description = description,
            CreatedAt = createdAt
        };
}
