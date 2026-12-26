using Microsoft.EntityFrameworkCore;
using FitEdu.Infrastructure.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Application.DTOs;
using System.Text.Json;

namespace FitEdu.Infrastructure.Seeding;

/// <summary>
/// Seeds the three default subscription plans (Free, Plus, Pro), each described in English and Greek.
/// Runs at every start and brings the stored plans in line with this file: a missing plan is added, and the texts,
/// price, period and features of an existing one are updated in place, so members keep their subscriptions. A plan
/// is found by its fixed id, or by tier and name in a database seeded before the ids were fixed. A tier that only
/// has plans made by hand is left alone, and a plan that was switched off stays off.
/// Live classes are open to every signed-in member, so no plan description sells them.
/// </summary>
public static partial class SubscriptionPlanSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, ILogger logger)
    {
        var now = DateTime.UtcNow;
        var defaults = new List<SubscriptionPlan>
        {
            new()
            {
                Id = Guid.Parse("5f1d2c1e-0001-4c3a-9a55-0f17ed000001"),
                Name = "Free",
                Description = "Start free with bodyweight, mobility and other starter programmes, the full exercise library and 1 active programme at a time.",
                DescriptionEl = "Ξεκίνα δωρεάν με προγράμματα βάρους σώματος, κινητικότητας και άλλα προγράμματα για αρχάριους, την πλήρη βιβλιοθήκη ασκήσεων και 1 ενεργό πρόγραμμα ταυτόχρονα.",
                Price = 0m,
                BillingPeriod = BillingPeriod.Lifetime,
                Tier = SubscriptionTier.Free,
                FeaturesJson = JsonSerializer.Serialize(new PlanFeaturesDto
                {
                    MaxCourses = 1,
                    AssessmentAccess = false,
                    CertificateAccess = false,
                    PrioritySupport = false
                }),
                IsActive = true,
                CreatedAt = now
            },
            new()
            {
                Id = Guid.Parse("5f1d2c1e-0002-4c3a-9a55-0f17ed000002"),
                Name = "Plus",
                Description = "Every Free and Plus programme, all self-assessments and up to 10 active programmes at a time.",
                DescriptionEl = "Όλα τα προγράμματα των πλάνων Δωρεάν και Plus, όλες οι αξιολογήσεις και έως 10 ενεργά προγράμματα ταυτόχρονα.",
                Price = 9.99m,
                BillingPeriod = BillingPeriod.Monthly,
                Tier = SubscriptionTier.Plus,
                FeaturesJson = JsonSerializer.Serialize(new PlanFeaturesDto
                {
                    MaxCourses = 10,
                    AssessmentAccess = true,
                    CertificateAccess = false,
                    PrioritySupport = false
                }),
                IsActive = true,
                CreatedAt = now
            },
            new()
            {
                Id = Guid.Parse("5f1d2c1e-0003-4c3a-9a55-0f17ed000003"),
                Name = "Pro",
                Description = "Everything in Plus, plus the advanced Pro programmes, unlimited active programmes, completion certificates and priority support.",
                DescriptionEl = "Όλα όσα περιλαμβάνει το Plus, μαζί με τα προχωρημένα προγράμματα Pro, απεριόριστα ενεργά προγράμματα, πιστοποιητικά ολοκλήρωσης και υποστήριξη με προτεραιότητα.",
                Price = 19.99m,
                BillingPeriod = BillingPeriod.Monthly,
                Tier = SubscriptionTier.Pro,
                FeaturesJson = JsonSerializer.Serialize(new PlanFeaturesDto
                {
                    MaxCourses = int.MaxValue,
                    AssessmentAccess = true,
                    CertificateAccess = true,
                    PrioritySupport = true
                }),
                IsActive = true,
                CreatedAt = now
            }
        };

        var stored = await db.SubscriptionPlans.ToListAsync();
        var added = 0;
        var updated = 0;
        foreach (var plan in defaults)
        {
            var existing = stored.FirstOrDefault(p => p.Id == plan.Id)
                ?? stored.FirstOrDefault(p => p.Tier == plan.Tier && p.Name == plan.Name);
            if (stored.Exists(p => p != existing && p.Name == plan.Name))
            {
                // Plan names are unique: adding or renaming would fail, and with it the start of the app.
                LogNameTaken(logger, plan.Name);
            }
            else if (existing is not null)
            {
                if (BringUpToDate(existing, plan, now))
                    updated++;
            }
            else if (stored.TrueForAll(p => p.Tier != plan.Tier))
            {
                db.SubscriptionPlans.Add(plan);
                added++;
            }
        }

        if (added + updated == 0)
        {
            LogUpToDate(logger);
            return;
        }

        await db.SaveChangesAsync();
        LogSeeded(logger, added, updated);
    }

    // True when something changed.
    private static bool BringUpToDate(SubscriptionPlan existing, SubscriptionPlan plan, DateTime now)
    {
        if (existing.Name == plan.Name && existing.Description == plan.Description && existing.DescriptionEl == plan.DescriptionEl
            && existing.Price == plan.Price && existing.BillingPeriod == plan.BillingPeriod && existing.FeaturesJson == plan.FeaturesJson)
        {
            return false;
        }

        existing.Name = plan.Name;
        existing.Description = plan.Description;
        existing.DescriptionEl = plan.DescriptionEl;
        existing.Price = plan.Price;
        existing.BillingPeriod = plan.BillingPeriod;
        existing.FeaturesJson = plan.FeaturesJson;
        existing.UpdatedAt = now;
        return true;
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.

    [LoggerMessage(Level = LogLevel.Warning, Message = "Another subscription plan is already called '{PlanName}'; the default plan of that name was left as it is.")]
    private static partial void LogNameTaken(ILogger logger, string planName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Subscription plans are up to date.")]
    private static partial void LogUpToDate(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Subscription plans: {Added} added, {Updated} updated.")]
    private static partial void LogSeeded(ILogger logger, int added, int updated);
}
