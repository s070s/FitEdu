using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Shared.Resources.Messages;

namespace FitEdu.Application.ApiServices;

public partial class ProfileService(
    UserManager<ApplicationUser> userManager,
    IFileStorage fileStorage,
    IApplicationDbContext db,
    ILogger<ProfileService> logger,
    TimeProvider timeProvider) : IProfileService
{
    public async Task<ProfileDto?> GetProfileAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is null ? null : ToDto(user);
    }

    public async Task<ServiceResult<ProfileDto>> UpdateProfileAsync(string userId, UpdateProfileRequest request)
    {
        // The request model validates the code too; this guards callers that skip model validation.
        if (request.PreferredLanguage is not null && !UserLanguage.IsSupported(request.PreferredLanguage))
            return ServiceResult<ProfileDto>.BadRequest(error: "Preferred language must be 'en' or 'el'.");

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult<ProfileDto>.NotFound();

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.DisplayName = request.DisplayName?.Trim();
        user.DateOfBirth = request.DateOfBirth;
        user.Status = request.Status == UserStatus.Unknown ? UserStatus.Beginner : request.Status;
        user.Goal = request.Goal;
        if (request.PreferredLanguage is not null)
            user.PreferredLanguage = request.PreferredLanguage;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return ServiceResult<ProfileDto>.BadRequest(error: string.Join(", ", result.Errors.Select(e => e.Description)));

        return ServiceResult<ProfileDto>.Ok(ToDto(user));
    }

    public async Task<ServiceResult<AvatarUploadResultDto>> UploadAvatarAsync(string userId, Stream fileStream, string contentType)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult<AvatarUploadResultDto>.NotFound();

        var oldPath = user.AvatarPath;

        // Save the new avatar first (P05-6): a failed save or update then leaves the old file and the old value alone.
        // The storage names it by a GUID and the validated content type, so the member's own file name never reaches
        // the stored path or the log line (the controller validated the type, size and first bytes).
        var path = await fileStorage.SaveFileAsync(fileStream, contentType, "avatars");

        user.AvatarPath = path;
        IdentityResult updateResult;
        try
        {
            updateResult = await userManager.UpdateAsync(user);
        }
        catch
        {
            user.AvatarPath = oldPath;
            await fileStorage.DeleteUnusedFileAsync(path, logger);
            throw;
        }

        if (!updateResult.Succeeded)
        {
            user.AvatarPath = oldPath;
            await fileStorage.DeleteUnusedFileAsync(path, logger); // the new file is not used by anything
            LogAvatarPathPersistFailed(logger, userId, string.Join(", ", updateResult.Errors.Select(e => e.Description)));
            return new ServiceResult<AvatarUploadResultDto>(null, StatusCodes.Status500InternalServerError, ErrorMessagesRes.FailedToSaveAvatar);
        }

        await fileStorage.DeleteUnusedFileAsync(oldPath, logger);
        return ServiceResult<AvatarUploadResultDto>.Ok(new AvatarUploadResultDto(path));
    }

    public async Task<(Stream Stream, string ContentType)?> GetAvatarAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || string.IsNullOrEmpty(user.AvatarPath))
            return null;

        if (!fileStorage.FileExists(user.AvatarPath))
            return null;

        return await fileStorage.GetFileAsync(user.AvatarPath);
    }

    public async Task<ServiceResult<bool>> ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult<bool>.NotFound();

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return ServiceResult<bool>.BadRequest(error: string.Join(", ", result.Errors.Select(e => e.Description)));

        return ServiceResult<bool>.NoContent();
    }

    public async Task<MyDataExportDto?> ExportMyDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return null;

        var profile = new ProfileExportDto(
            user.Email ?? "",
            user.FirstName,
            user.LastName,
            user.DisplayName,
            user.DateOfBirth,
            user.Status.ToString(),
            user.CreatedAt,
            user.GdprConsentGiven,
            user.GdprConsentDate,
            user.ParentalConsentGiven,
            user.Goal?.ToString(),
            user.PreferredLanguage);

        var enrollments = await db.Enrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.UserId == userId)
            .Select(e => new EnrollmentExportDto(e.Course.TitleEn, e.EnrolledAt, e.Status.ToString(), e.CompletedAt))
            .ToListAsync(cancellationToken);

        // P07-19: the answers come with their question labels, in the member's language, from the schema they answered.
        var isEl = Localized.IsEl(user.PreferredLanguage);
        var submissionRows = await db.AssessmentSubmissions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => new
            {
                s.AssessmentDefinition.TitleEn,
                s.AssessmentDefinition.TitleEl,
                s.AnswersJson,
                s.SummaryJson,
                s.SubmittedAt,
                SchemaJson = s.SchemaSnapshotJson ?? s.AssessmentDefinition.SchemaJson
            })
            .ToListAsync(cancellationToken);
        var submissions = submissionRows
            .Select(s => new AssessmentSubmissionExportDto(
                Localized.Pick(isEl, s.TitleEn, s.TitleEl), s.AnswersJson, s.SummaryJson, s.SubmittedAt,
                AssessmentAnswerRows.Build(s.AnswersJson, s.SchemaJson, isEl)))
            .ToList();

        var certificates = await db.Certificates
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new CertificateExportDto(c.CourseTitleEn, c.VerificationId, c.IssuedAt, c.Status.ToString()))
            .ToListAsync(cancellationToken);

        var billing = await db.BillingTransactions
            .AsNoTracking()
            .Include(t => t.SubscriptionPlan)
            .Where(t => t.UserId == userId)
            .Select(t => new BillingTransactionExportDto(
                t.SubscriptionPlan.Name, t.Amount, t.Currency, t.Type.ToString(), t.Description, t.CreatedAt))
            .ToListAsync(cancellationToken);

        // Own messages only — the other party's messages in a shared conversation are their
        // personal data, not this user's to export.
        var chatMessages = await db.ChatMessages
            .AsNoTracking()
            .Where(m => m.SenderId == userId)
            .Select(m => new ChatMessageExportDto(m.ConversationId, m.Content, m.SentAt))
            .ToListAsync(cancellationToken);

        return new MyDataExportDto(profile, enrollments, submissions, certificates, billing, chatMessages);
    }

    public async Task<TrainingStatsDto> GetTrainingStatsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var completions = await db.LessonCompletions
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new { c.CompletedAt, c.Lesson.DurationMinutes })
            .ToListAsync(cancellationToken);

        var minutesTrained = completions.Sum(c => c.DurationMinutes ?? 0);
        var today = SiteClock.Today(timeProvider);
        var currentStreak = CountStreakDays(completions.Select(c => c.CompletedAt), today);

        // The programme to continue: the newest enrolment that is neither finished nor dropped.
        var currentCourseId = await db.Enrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId && e.Status == EnrollmentStatus.Active && e.Course.IsPublished)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => (Guid?)e.CourseId)
            .FirstOrDefaultAsync(cancellationToken);

        var user = await userManager.FindByIdAsync(userId);
        var level = user is null ? null : CourseLevelFor(user.Status);

        return new TrainingStatsDto(completions.Count, minutesTrained, currentStreak, currentCourseId, user?.Goal, level);
    }

    /// <summary>
    /// Consecutive calendar days in the members' time zone (SiteClock) with at least one completion,
    /// counting back from today. A streak whose last day is yesterday still counts, because today's
    /// workout may be still to come.
    /// </summary>
    private static int CountStreakDays(IEnumerable<DateTime> completedAtUtc, DateOnly today)
    {
        var trainingDays = completedAtUtc
            .Select(completedAt => DateOnly.FromDateTime(SiteClock.ToSiteTime(completedAt).DateTime))
            .ToHashSet();
        var day = trainingDays.Contains(today) ? today : today.AddDays(-1);

        var streak = 0;
        while (trainingDays.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }

    /// <summary>The self-reported training level as a course level; unknown or other picks none.</summary>
    private static CourseLevel? CourseLevelFor(UserStatus status) => status switch
    {
        UserStatus.Beginner => CourseLevel.Beginner,
        UserStatus.Intermediate => CourseLevel.Intermediate,
        UserStatus.Advanced => CourseLevel.Advanced,
        _ => null
    };

    private static ProfileDto ToDto(ApplicationUser user) => new(
        user.Id,
        user.Email ?? "",
        user.FirstName,
        user.LastName,
        user.DisplayName,
        user.AvatarPath,
        user.DateOfBirth,
        user.Status,
        user.Goal,
        user.PreferredLanguage
    );

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to persist avatar path for user {UserId}: {Errors}")]
    private static partial void LogAvatarPathPersistFailed(ILogger logger, string userId, string errors);
}
