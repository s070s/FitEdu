using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Infrastructure.Data;
using FitEdu.Shared.Resources.Messages;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

public class ProfileIntegrationTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public ProfileIntegrationTests(CustomWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task GetProfile_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/profile")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProfile_Authenticated_Returns200WithEmail()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.GetAsync("/api/profile");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ProfileDto>();
        dto!.Email.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task UpdateProfile_ChangesName()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("UpdatedFirst", "UpdatedLast", "Nick", null, UserStatus.Intermediate));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ProfileDto>();
        dto!.FirstName.ShouldBe("UpdatedFirst");
        dto.DisplayName.ShouldBe("Nick");
        dto.Status.ShouldBe(UserStatus.Intermediate);
    }

    [Fact]
    public async Task UpdateProfile_SavesTheGoalAndANullGoalClearsIt()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var saved = await (await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("Goal", "Setter", null, null, UserStatus.Advanced, FitnessGoal.Endurance)))
            .Content.ReadFromJsonAsync<ProfileDto>();
        var reloaded = await client.GetFromJsonAsync<ProfileDto>("/api/profile");
        var cleared = await (await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("Goal", "Setter", null, null, UserStatus.Advanced, Goal: null)))
            .Content.ReadFromJsonAsync<ProfileDto>();

        saved!.Goal.ShouldBe(FitnessGoal.Endurance);
        reloaded!.Goal.ShouldBe(FitnessGoal.Endurance);
        reloaded.Status.ShouldBe(UserStatus.Advanced);
        cleared!.Goal.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateProfile_UnknownGoalValue_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("Bad", "Goal", null, null, UserStatus.Beginner, (FitnessGoal)42));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateProfile_SavesThePreferredLanguageAndANullLanguageKeepsIt()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var before = await client.GetFromJsonAsync<ProfileDto>("/api/profile");
        var saved = await (await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("Lang", "Setter", null, null, UserStatus.Beginner, PreferredLanguage: UserLanguage.Greek)))
            .Content.ReadFromJsonAsync<ProfileDto>();
        var reloaded = await client.GetFromJsonAsync<ProfileDto>("/api/profile");
        var keptByNull = await (await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("Lang", "Setter", null, null, UserStatus.Beginner)))
            .Content.ReadFromJsonAsync<ProfileDto>();

        before!.PreferredLanguage.ShouldBe(UserLanguage.English);
        saved!.PreferredLanguage.ShouldBe(UserLanguage.Greek);
        reloaded!.PreferredLanguage.ShouldBe(UserLanguage.Greek);
        keptByNull!.PreferredLanguage.ShouldBe(UserLanguage.Greek);
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("EL")]
    [InlineData("el-GR")]
    public async Task UpdateProfile_UnsupportedLanguage_Returns400(string language)
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("Bad", "Language", null, null, UserStatus.Beginner, PreferredLanguage: language));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ExportMyData_IncludesThePreferredLanguage()
    {
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await db.Users.SingleAsync(u => u.Id == userId);
            user.PreferredLanguage = UserLanguage.Greek;
            await db.SaveChangesAsync();
        }

        var export = await client.GetFromJsonAsync<MyDataExportDto>("/api/profile/export");

        export!.Profile.PreferredLanguage.ShouldBe(UserLanguage.Greek);
    }

    [Fact]
    public async Task ExportMyData_AssessmentAnswersCarryLabelsInThePreferredLanguage()
    {
        // P07-19: the export showed raw question ids under the English title.
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await db.Users.SingleAsync(u => u.Id == userId);
            user.PreferredLanguage = UserLanguage.Greek;
            var assessment = new AssessmentDefinition
            {
                Id = Guid.NewGuid(), Key = $"export-labels-{Guid.NewGuid():N}",
                TitleEn = "Sleep check", TitleEl = "Έλεγχος ύπνου",
                SchemaJson = """{"sections":[{"questions":[{"id":"q1","type":"choice","label":"Hours","labelEl":"Ώρες","options":["Few","Many"],"optionsEl":["Λίγες","Πολλές"]}]}]}"""
            };
            db.AssessmentDefinitions.Add(assessment);
            db.AssessmentSubmissions.Add(new AssessmentSubmission
            {
                Id = Guid.NewGuid(), UserId = userId, AssessmentDefinitionId = assessment.Id,
                AnswersJson = """{"q1":"Many"}"""
            });
            await db.SaveChangesAsync();
        }

        var export = await client.GetFromJsonAsync<MyDataExportDto>("/api/profile/export");

        var submission = export!.AssessmentSubmissions.Single();
        submission.AssessmentTitle.ShouldBe("Έλεγχος ύπνου");
        var row = submission.Answers.ShouldNotBeNull().ShouldHaveSingleItem();
        row.Label.ShouldBe("Ώρες");
        row.Value.ShouldBe("Πολλές");
        submission.AnswersJson.ShouldBe("""{"q1":"Many"}""");
    }

    [Fact]
    public async Task ChangePassword_ExceedsPerUserRateLimit_Returns429()
    {
        // SEC-3: change-password had no back-pressure at all. The limiter counts every request
        // regardless of body validity, so a wrong CurrentPassword still exhausts the budget.
        var client = await _factory.CreateAuthenticatedClientAsync("Student");
        var body = new ChangePasswordRequest("wrong-current-password", "New-Pass-1!");

        HttpResponseMessage? last = null;
        for (var i = 0; i < 21; i++)
            last = await client.PostAsJsonAsync("/api/profile/change-password", body);

        last!.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task DeleteAccount_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await DeleteAccountAsync(client, CustomWebAppFactory.TestPassword)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteAccount_AuthenticatedStudent_RemovesUser()
    {
        // COMP-3: self-service erasure — the endpoint reuses AdminUserService.DeleteUserAsync,
        // so this only needs to confirm the route/auth wiring, not the deletion logic itself
        // (covered by AdminUserServiceTests).
        var (client, _) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");

        var response = await DeleteAccountAsync(client, CustomWebAppFactory.TestPassword);

        // API-8: DELETE returns 204, matching every other DELETE in the codebase.
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync("/api/profile")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteAccount_Admin_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Admin");

        var response = await DeleteAccountAsync(client, CustomWebAppFactory.TestPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string password) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/profile")
        {
            Content = JsonContent.Create(new DeleteAccountRequest(password))
        });

    // The member's own client, with the token an admin gets for "log in as user".
    private async Task<(HttpClient Client, string UserId)> CreateImpersonatingClientAsync()
    {
        var (_, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        using var scope = _factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(userId);
        var (token, _) = await scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateImpersonationTokenAsync(user!, "admin-1");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    private static UpdateProfileRequest WithBirthDate(DateOnly? dateOfBirth) =>
        new("Birth", "Date", null, dateOfBirth, UserStatus.Beginner);

    [Fact]
    public async Task DeleteAccount_WrongPassword_Returns400AndKeepsTheAccount()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await DeleteAccountAsync(client, "Wrong-Pass-1!");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.ShouldBe(ErrorMessagesRes.CurrentPasswordIncorrect);
        (await client.GetAsync("/api/profile")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CurrentPassword_GuessedTooOften_LocksTheAccountLikeTheLogInPage()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");
        for (var guess = 0; guess < 5; guess++)
            await DeleteAccountAsync(client, "Wrong-Pass-1!");

        var delete = await DeleteAccountAsync(client, CustomWebAppFactory.TestPassword);
        var change = await client.PostAsJsonAsync("/api/profile/change-password",
            new ChangePasswordRequest(CustomWebAppFactory.TestPassword, "New-Pass-1!"));

        (await delete.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.ShouldBe(ErrorMessagesRes.AccountLocked);
        (await change.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.ShouldBe(ErrorMessagesRes.AccountLocked);
        (await client.GetAsync("/api/profile")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ImpersonatingAdmin_CannotExportChangeThePasswordOrDelete()
    {
        // P08-7: an admin logged in as a member could download everything, take the account over or erase it.
        var (client, _) = await CreateImpersonatingClientAsync();

        var export = await client.GetAsync("/api/profile/export");
        var change = await client.PostAsJsonAsync("/api/profile/change-password",
            new ChangePasswordRequest(CustomWebAppFactory.TestPassword, "New-Pass-1!"));
        var delete = await DeleteAccountAsync(client, CustomWebAppFactory.TestPassword);

        export.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        change.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        delete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.GetAsync("/api/profile")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangePassword_Success_EndsTheSessionAndRevokesTheRefreshTokens()
    {
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        await _factory.SeedAsync(async db =>
        {
            db.RefreshTokens.Add(new RefreshToken { UserId = userId, TokenHash = Guid.NewGuid().ToString("N"), ExpiresAt = DateTimeOffset.UtcNow.AddDays(7) });
            await db.SaveChangesAsync();
        });

        var response = await client.PostAsJsonAsync("/api/profile/change-password",
            new ChangePasswordRequest(CustomWebAppFactory.TestPassword, "New-Pass-1!"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync("/api/profile")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await _factory.SeedAsync(async db =>
            (await db.RefreshTokens.SingleAsync(t => t.UserId == userId)).RevokedAt.ShouldNotBeNull());
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_SaysSo()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PostAsJsonAsync("/api/profile/change-password", new ChangePasswordRequest("Wrong-Pass-1!", "New-Pass-1!"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.ShouldBe(ErrorMessagesRes.CurrentPasswordIncorrect);
    }

    [Fact]
    public async Task UpdateProfile_BirthDateUnderTheMinimumAgeOrInTheFuture_Returns400()
    {
        // P08-6: sign-up refuses these ages, but the profile stored any date.
        var client = await _factory.CreateAuthenticatedClientAsync("Student");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var tooYoung = await client.PutAsJsonAsync("/api/profile", WithBirthDate(today.AddYears(-14)));
        var inTheFuture = await client.PutAsJsonAsync("/api/profile", WithBirthDate(today.AddYears(1)));

        tooYoung.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await tooYoung.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.ShouldBe(ErrorMessagesRes.MemberMinimumAge);
        inTheFuture.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateProfile_SavesABirthDateAndANullDateKeepsIt()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");
        var birthDate = new DateOnly(1990, 5, 17);

        var saved = await (await client.PutAsJsonAsync("/api/profile", WithBirthDate(birthDate))).Content.ReadFromJsonAsync<ProfileDto>();
        var keptByNull = await (await client.PutAsJsonAsync("/api/profile", WithBirthDate(null))).Content.ReadFromJsonAsync<ProfileDto>();

        saved!.DateOfBirth.ShouldBe(birthDate);
        keptByNull!.DateOfBirth.ShouldBe(birthDate);
    }

    [Fact]
    public async Task UpdateProfile_UnknownStatusValue_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PutAsJsonAsync("/api/profile", new UpdateProfileRequest("Bad", "Status", null, null, (UserStatus)42));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ExportMyData_CarriesTrainingReviewsClassesPlansCallsAndNotificationsInTheMembersLanguage()
    {
        // P08-3: these sections were missing and every title was English.
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        await _factory.SeedAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.Id == userId);
            user.PreferredLanguage = UserLanguage.Greek;
            user.LastSeenAt = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);
            var course = new Course { Id = Guid.NewGuid(), TitleEn = "Strength", TitleEl = "Δύναμη", IsPublished = true };
            var lesson = new Lesson { Id = Guid.NewGuid(), TitleEn = "Workout A", TitleEl = "Προπόνηση Α", SortOrder = 1 };
            var module = new Module { Id = Guid.NewGuid(), TitleEn = "Week 1", SortOrder = 1, CourseId = course.Id };
            module.Lessons.Add(lesson);
            course.Modules.Add(module);
            db.Courses.Add(course);
            db.Enrollments.Add(new Enrollment { UserId = userId, CourseId = course.Id });
            db.LessonCompletions.Add(new LessonCompletion { UserId = userId, LessonId = lesson.Id });
            db.CourseReviews.Add(new CourseReview { UserId = userId, CourseId = course.Id, Rating = 5, Body = "Great plan" });
            var liveClass = new ScheduledSession { HostUserId = "coach-1", TitleEn = "Mobility", TitleEl = "Κινητικότητα", StartsAtUtc = DateTimeOffset.UtcNow };
            db.ScheduledSessions.Add(liveClass);
            db.SessionRegistrations.Add(new SessionRegistration { SessionId = liveClass.Id, UserId = userId });
            var plan = new SubscriptionPlan { Id = Guid.NewGuid(), Name = "Plus", Tier = SubscriptionTier.Plus, Price = 10m, IsActive = true };
            db.SubscriptionPlans.Add(plan);
            db.UserSubscriptions.Add(new UserSubscription { Id = Guid.NewGuid(), UserId = userId, SubscriptionPlanId = plan.Id });
            var call = new CallSession { InitiatorId = userId };
            db.CallSessions.Add(call);
            db.CallParticipants.AddRange(
                new CallParticipant { CallSessionId = call.Id, UserId = userId },
                new CallParticipant { CallSessionId = call.Id, UserId = "someone-else" });
            db.Notifications.Add(new Notification { UserId = userId, TitleKey = "Any", LinkUrl = "/courses" });
            await db.SaveChangesAsync();
        });

        var export = (await client.GetFromJsonAsync<MyDataExportDto>("/api/profile/export"))!;

        export.Profile.LastSeenAt.ShouldNotBeNull();
        export.Enrollments.Single().CourseTitle.ShouldBe("Δύναμη");
        export.LessonCompletions.Single().LessonTitle.ShouldBe("Προπόνηση Α");
        export.Reviews.Single().CourseTitle.ShouldBe("Δύναμη");
        export.Reviews.Single().Body.ShouldBe("Great plan");
        export.LiveClasses.Single().Title.ShouldBe("Κινητικότητα");
        export.Subscriptions.ShouldContain(s => s.PlanName == "Plus");
        export.Calls.Single().StartedByMe.ShouldBeTrue();
        export.Notifications.Single().LinkUrl.ShouldBe("/courses");
        export.ProfilePhoto.ShouldBeNull();
    }

    [Fact]
    public async Task ExportMyData_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/profile/export")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ExportMyData_Authenticated_ReturnsDownloadableJsonWithAllSections()
    {
        // COMP-4: GDPR access/portability — one JSON file aggregating every personal-data
        // category the recommendation calls out. Seeds one row per category directly via the
        // DbContext (no admin endpoints for course/certificate creation exist in this factory)
        // and checks each maps through, not just that the endpoint responds.
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var course = new Course { Id = Guid.NewGuid(), TitleEn = "Export Test Course", IsPublished = true };
            db.Courses.Add(course);
            var enrollment = new Enrollment
            {
                Id = Guid.NewGuid(), UserId = userId, CourseId = course.Id,
                Status = EnrollmentStatus.Completed, CompletedAt = DateTime.UtcNow
            };
            db.Enrollments.Add(enrollment);

            var assessment = new AssessmentDefinition
            {
                Id = Guid.NewGuid(), Key = $"export-test-{Guid.NewGuid():N}",
                TitleEn = "Export Test Assessment", SchemaJson = """{"questions":[]}"""
            };
            db.AssessmentDefinitions.Add(assessment);
            db.AssessmentSubmissions.Add(new AssessmentSubmission
            {
                Id = Guid.NewGuid(), UserId = userId, AssessmentDefinitionId = assessment.Id,
                AnswersJson = """{"q1":"answer"}"""
            });

            db.Certificates.Add(new Certificate
            {
                Id = Guid.NewGuid(), UserId = userId, EnrollmentId = enrollment.Id, CourseId = course.Id,
                RecipientName = "Test User", CourseTitleEn = course.TitleEn
            });

            var plan = new SubscriptionPlan { Id = Guid.NewGuid(), Name = "Pro", Tier = SubscriptionTier.Pro, Price = 20m, IsActive = true };
            db.SubscriptionPlans.Add(plan);
            db.BillingTransactions.Add(new BillingTransaction
            {
                Id = Guid.NewGuid(), UserId = userId, SubscriptionPlanId = plan.Id,
                Amount = 20m, Type = BillingTransactionType.Purchase, Description = "Test purchase"
            });

            db.ChatMessages.Add(new ChatMessage
            {
                Id = Guid.NewGuid(), ConversationId = Guid.NewGuid(), SenderId = userId, Content = "Hello export test"
            });
            // Someone else's message must NOT appear in this user's export.
            db.ChatMessages.Add(new ChatMessage
            {
                Id = Guid.NewGuid(), ConversationId = Guid.NewGuid(), SenderId = $"other-{Guid.NewGuid():N}", Content = "Not mine"
            });

            await db.SaveChangesAsync();
        }

        var response = await client.GetAsync("/api/profile/export");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        var export = await response.Content.ReadFromJsonAsync<MyDataExportDto>();

        export!.Profile.Email.ShouldNotBeNullOrEmpty();
        export.Enrollments.Single().CourseTitle.ShouldBe("Export Test Course");
        export.AssessmentSubmissions.Single().AssessmentTitle.ShouldBe("Export Test Assessment");
        export.Certificates.Single().CourseTitle.ShouldBe("Export Test Course");
        export.BillingTransactions.Single().PlanName.ShouldBe("Pro");
        export.ChatMessages.Single().Content.ShouldBe("Hello export test");
    }

    [Fact]
    public async Task ExportMyData_IncludesTheTrainingGoal()
    {
        // The goal is personal data like the training level, so the GDPR export carries it too.
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        await _factory.SeedAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.Id == userId);
            user.Goal = FitnessGoal.Strength;
            await db.SaveChangesAsync();
        });

        var export = await client.GetFromJsonAsync<MyDataExportDto>("/api/profile/export");

        export!.Profile.Goal.ShouldBe(nameof(FitnessGoal.Strength));
    }

    [Fact]
    public async Task GetTrainingStats_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/profile/training-stats")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetTrainingStats_CountsTheMembersCompletedWorkouts()
    {
        var (client, userId) = await _factory.CreateAuthenticatedClientWithIdAsync("Student");
        await _factory.SeedAsync(async db =>
        {
            var course = new Course { Id = Guid.NewGuid(), TitleEn = $"Stats-{Guid.NewGuid():N}", IsPublished = true };
            var module = new Module { Id = Guid.NewGuid(), TitleEn = "Week 1", SortOrder = 1, CourseId = course.Id };
            var lesson = new Lesson { Id = Guid.NewGuid(), TitleEn = "Workout 1", SortOrder = 1, DurationMinutes = 25 };
            module.Lessons.Add(lesson);
            course.Modules.Add(module);
            db.Courses.Add(course);
            db.Enrollments.Add(new Enrollment { UserId = userId, CourseId = course.Id });
            db.LessonCompletions.Add(new LessonCompletion { UserId = userId, LessonId = lesson.Id });
            await db.SaveChangesAsync();
        });

        var stats = await client.GetFromJsonAsync<TrainingStatsDto>("/api/profile/training-stats");

        stats!.WorkoutsCompleted.ShouldBe(1);
        stats.MinutesTrained.ShouldBe(25);
        stats.CurrentStreak.ShouldBe(1);
        stats.CurrentCourseId.ShouldNotBeNull();
    }
}
