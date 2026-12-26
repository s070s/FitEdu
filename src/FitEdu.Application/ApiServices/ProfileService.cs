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
    ILiveConnectionCloser liveConnectionCloser,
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

        // A date that is already stored never blocks a save of the other fields; only a new one is checked.
        var hasNewBirthDate = request.DateOfBirth is not null && request.DateOfBirth != user.DateOfBirth;
        if (hasNewBirthDate && !SignUpAge.IsOldEnough(request.DateOfBirth!.Value, SiteClock.Today(timeProvider)))
            return ServiceResult<ProfileDto>.BadRequest(error: ErrorMessagesRes.MemberMinimumAge);

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.DisplayName = request.DisplayName?.Trim();
        user.DateOfBirth = request.DateOfBirth ?? user.DateOfBirth;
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

        if (await CurrentPasswordRefusalAsync(user, request.CurrentPassword) is { } refusal)
            return ServiceResult<bool>.BadRequest(error: refusal);

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return ServiceResult<bool>.BadRequest(error: string.Join(" ", result.Errors.Select(e => e.Description)));

        // The change rotated the security stamp, so every signed-in cookie and access token stops working. The
        // refresh tokens and the open live connections end with them, as after an admin's password reset. The
        // password is already saved, so a caller who goes away now must not stop this.
        await RefreshTokenRevocation.RevokeActiveTokensAsync(db, userId, CancellationToken.None);
        liveConnectionCloser.CloseAll(userId);

        LogPasswordChanged(logger, userId);
        return ServiceResult<bool>.NoContent();
    }

    public async Task<ServiceResult<bool>> ConfirmPasswordAsync(string userId, string currentPassword)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult<bool>.NotFound();

        return await CurrentPasswordRefusalAsync(user, currentPassword) is { } refusal
            ? ServiceResult<bool>.BadRequest(error: refusal)
            : ServiceResult<bool>.Ok(true);
    }

    // Counts wrong guesses towards the same lockout as the log-in page, so a stolen session cannot be used to
    // guess the password. Null when the password is right.
    private async Task<string?> CurrentPasswordRefusalAsync(ApplicationUser user, string currentPassword)
    {
        var outcome = await AccountPasswordCheck.RunAsync(userManager, user, currentPassword);
        if (outcome == AccountPasswordOutcome.RightPassword)
            return null;

        LogCurrentPasswordRefused(logger, user.Id, outcome);
        return outcome == AccountPasswordOutcome.LockedOut ? ErrorMessagesRes.AccountLocked : ErrorMessagesRes.CurrentPasswordIncorrect;
    }

    public async Task<MyDataExportDto?> ExportMyDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return null;

        // Every title comes in the member's language.
        var isEl = Localized.IsEl(user.PreferredLanguage);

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
            user.PreferredLanguage,
            user.LastSeenAt,
            user.HealthDataConsentDate);

        // Own messages only — the other party's messages in a shared conversation are their
        // personal data, not this user's to export.
        var chatMessages = await db.ChatMessages
            .AsNoTracking()
            .Where(m => m.SenderId == userId)
            .Select(m => new ChatMessageExportDto(m.ConversationId, m.Content, m.SentAt))
            .ToListAsync(cancellationToken);

        return new MyDataExportDto(
            profile,
            await ExportEnrollmentsAsync(userId, isEl, cancellationToken),
            await ExportSubmissionsAsync(userId, isEl, cancellationToken),
            await ExportCertificatesAsync(userId, isEl, cancellationToken),
            await ExportBillingAsync(userId, cancellationToken),
            chatMessages,
            await ExportLessonCompletionsAsync(userId, isEl, cancellationToken),
            await ExportReviewsAsync(userId, isEl, cancellationToken),
            await ExportLiveClassesAsync(userId, isEl, cancellationToken),
            await ExportSubscriptionsAsync(userId, cancellationToken),
            await ExportCallsAsync(userId, cancellationToken),
            await ExportNotificationsAsync(userId, cancellationToken),
            await ExportPhotoAsync(user.AvatarPath, cancellationToken));
    }

    private async Task<List<EnrollmentExportDto>> ExportEnrollmentsAsync(string userId, bool isEl, CancellationToken cancellationToken)
    {
        // Also the programmes an admin has deleted since: the member's own row is still stored.
        var rows = await db.Enrollments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .Select(e => new { e.Course.TitleEn, e.Course.TitleEl, e.EnrolledAt, e.Status, e.CompletedAt })
            .ToListAsync(cancellationToken);
        return rows
            .Select(e => new EnrollmentExportDto(Localized.Pick(isEl, e.TitleEn, e.TitleEl), e.EnrolledAt, e.Status.ToString(), e.CompletedAt))
            .ToList();
    }

    // P07-19: the answers come with their question labels, in the member's language, from the schema they answered.
    private async Task<List<AssessmentSubmissionExportDto>> ExportSubmissionsAsync(string userId, bool isEl, CancellationToken cancellationToken)
    {
        var rows = await db.AssessmentSubmissions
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
        return rows
            .Select(s => new AssessmentSubmissionExportDto(
                Localized.Pick(isEl, s.TitleEn, s.TitleEl), s.AnswersJson, s.SummaryJson, s.SubmittedAt,
                AssessmentAnswerRows.Build(s.AnswersJson, s.SchemaJson, isEl)))
            .ToList();
    }

    private async Task<List<CertificateExportDto>> ExportCertificatesAsync(string userId, bool isEl, CancellationToken cancellationToken)
    {
        var rows = await db.Certificates
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new { c.CourseTitleEn, c.CourseTitleEl, c.VerificationId, c.IssuedAt, c.Status, c.RecipientName })
            .ToListAsync(cancellationToken);
        return rows
            .Select(c => new CertificateExportDto(
                Localized.Pick(isEl, c.CourseTitleEn, c.CourseTitleEl), c.VerificationId, c.IssuedAt, c.Status.ToString(), c.RecipientName))
            .ToList();
    }

    private Task<List<BillingTransactionExportDto>> ExportBillingAsync(string userId, CancellationToken cancellationToken) =>
        db.BillingTransactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .Select(t => new BillingTransactionExportDto(
                t.SubscriptionPlan.Name, t.Amount, t.Currency, t.Type.ToString(), t.Description, t.CreatedAt))
            .ToListAsync(cancellationToken);

    private async Task<List<LessonCompletionExportDto>> ExportLessonCompletionsAsync(string userId, bool isEl, CancellationToken cancellationToken)
    {
        // Also the workouts an admin has deleted since, as for the programmes.
        var rows = await db.LessonCompletions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.CompletedAt)
            .Select(c => new { c.Lesson.TitleEn, c.Lesson.TitleEl, c.CompletedAt })
            .ToListAsync(cancellationToken);
        return rows
            .Select(c => new LessonCompletionExportDto(Localized.Pick(isEl, c.TitleEn, c.TitleEl), c.CompletedAt))
            .ToList();
    }

    private async Task<List<CourseReviewExportDto>> ExportReviewsAsync(string userId, bool isEl, CancellationToken cancellationToken)
    {
        // The programme of a review can be gone; the review is still the member's.
        var rows = await db.CourseReviews
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .Select(r => new
            {
                TitleEn = r.Course == null ? null : r.Course.TitleEn,
                TitleEl = r.Course == null ? null : r.Course.TitleEl,
                r.Rating,
                r.Body,
                r.Status,
                r.CreatedAt,
                r.UpdatedAt
            })
            .ToListAsync(cancellationToken);
        return rows
            .Select(r => new CourseReviewExportDto(
                Localized.Pick(isEl, r.TitleEn, r.TitleEl), r.Rating, r.Body, r.Status.ToString(), r.CreatedAt, r.UpdatedAt))
            .ToList();
    }

    private async Task<List<LiveClassExportDto>> ExportLiveClassesAsync(string userId, bool isEl, CancellationToken cancellationToken)
    {
        var rows = await db.SessionRegistrations
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .Select(r => new { r.Session!.TitleEn, r.Session.TitleEl, r.Session.StartsAtUtc, r.RegisteredAt })
            .ToListAsync(cancellationToken);
        return rows
            .Select(r => new LiveClassExportDto(Localized.Pick(isEl, r.TitleEn, r.TitleEl), r.StartsAtUtc, r.RegisteredAt))
            .ToList();
    }

    private Task<List<SubscriptionExportDto>> ExportSubscriptionsAsync(string userId, CancellationToken cancellationToken) =>
        db.UserSubscriptions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => new SubscriptionExportDto(s.SubscriptionPlan.Name, s.StartedAt, s.ExpiresAt, s.CancelledAt, s.IsActive))
            .ToListAsync(cancellationToken);

    // The member's own part in each call; who else took part is the other people's data.
    private Task<List<CallExportDto>> ExportCallsAsync(string userId, CancellationToken cancellationToken) =>
        db.CallParticipants
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => new CallExportDto(
                p.CallSession!.InitiatorId == userId, p.Status.ToString(), p.InvitedAt, p.JoinedAt, p.LeftAt))
            .ToListAsync(cancellationToken);

    private Task<List<NotificationExportDto>> ExportNotificationsAsync(string userId, CancellationToken cancellationToken) =>
        db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .Select(n => new NotificationExportDto(n.Type.ToString(), n.LinkUrl, n.IsRead, n.CreatedAt))
            .ToListAsync(cancellationToken);

    private async Task<ProfilePhotoExportDto?> ExportPhotoAsync(string? avatarPath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(avatarPath) || !fileStorage.FileExists(avatarPath))
            return null;

        var (stream, contentType) = await fileStorage.GetFileAsync(avatarPath, cancellationToken);
        await using (stream)
        {
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken);
            return new ProfilePhotoExportDto(contentType, buffer.ToArray());
        }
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

        // Every published programme the member has joined, finished ones included.
        var joinedCourses = await db.Enrollments
            .AsNoTracking()
            .CountAsync(e => e.UserId == userId && e.Course.IsPublished, cancellationToken);

        var user = await userManager.FindByIdAsync(userId);
        var level = user is null ? null : CourseLevelFor(user.Status);

        return new TrainingStatsDto(completions.Count, minutesTrained, currentStreak, currentCourseId, user?.Goal, level, joinedCourses);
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} gave a current password that was refused ({Outcome}).")]
    private static partial void LogCurrentPasswordRefused(ILogger logger, string userId, AccountPasswordOutcome outcome);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} changed their own password; their other sessions were ended")]
    private static partial void LogPasswordChanged(ILogger logger, string userId);
}
