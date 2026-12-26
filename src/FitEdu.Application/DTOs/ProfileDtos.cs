using System.ComponentModel.DataAnnotations;
using FitEdu.Application.Common;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Shared.Resources.Messages;

namespace FitEdu.Application.DTOs;
/// <summary>
/// User profile information.
/// </summary>
public record ProfileDto(
    string UserId,
    string Email,
    string FirstName,
    string LastName,
    string? DisplayName,
    string? AvatarPath,
    DateOnly? DateOfBirth,
    UserStatus Status,
    FitnessGoal? Goal = null,
    string PreferredLanguage = UserLanguage.English
);

/// <summary>
/// Request to update user profile. Status is the training level; a null Goal clears the
/// user's training goal. PreferredLanguage is "en" or "el"; null keeps the stored language. A null
/// DateOfBirth keeps the stored date, and a new one must meet the sign-up age (<see cref="SignUpAge"/>).
/// </summary>
public record UpdateProfileRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [MaxLength(100)] string? DisplayName,
    DateOnly? DateOfBirth,
    [EnumDataType(typeof(UserStatus))] UserStatus Status,
    [EnumDataType(typeof(FitnessGoal))] FitnessGoal? Goal = null,
    [RegularExpression(UserLanguage.ValidationPattern)] string? PreferredLanguage = null
);

/// <summary>
/// Request to change password.
/// </summary>
public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required(ErrorMessageResourceType = typeof(ErrorMessagesRes), ErrorMessageResourceName = nameof(ErrorMessagesRes.Auth_PasswordRequired))]
    [RegularExpression(PasswordRules.ComplexityPatternWithMaximum, ErrorMessageResourceType = typeof(ErrorMessagesRes), ErrorMessageResourceName = nameof(ErrorMessagesRes.Auth_PasswordComplexity))]
    string NewPassword
);

/// <summary>
/// Request to delete the caller's own account. The current password is asked again, because an unlocked
/// screen or a borrowed session must not be enough to erase an account.
/// </summary>
public record DeleteAccountRequest([Required] string CurrentPassword);

/// <summary>
/// The member's consent for self-assessment answers: when it was given (UTC, null = no consent) and how many
/// submissions are stored.
/// </summary>
public record HealthConsentDto(DateTime? GivenAt, int StoredSubmissions);

/// <summary>
/// COMP-4: full personal-data export for the "download my data" GDPR access/portability
/// endpoint. Chat messages are limited to ones the user themselves sent — the other party's
/// messages in a shared conversation are their own personal data, not exportable through this
/// user's request. Titles come in the member's language; ProfilePhoto.Data is the image file in Base64.
/// </summary>
public record MyDataExportDto(
    ProfileExportDto Profile,
    List<EnrollmentExportDto> Enrollments,
    List<AssessmentSubmissionExportDto> AssessmentSubmissions,
    List<CertificateExportDto> Certificates,
    List<BillingTransactionExportDto> BillingTransactions,
    List<ChatMessageExportDto> ChatMessages,
    List<LessonCompletionExportDto> LessonCompletions,
    List<CourseReviewExportDto> Reviews,
    List<LiveClassExportDto> LiveClasses,
    List<SubscriptionExportDto> Subscriptions,
    List<CallExportDto> Calls,
    List<NotificationExportDto> Notifications,
    ProfilePhotoExportDto? ProfilePhoto
);

public record ProfileExportDto(
    string Email,
    string FirstName,
    string LastName,
    string? DisplayName,
    DateOnly? DateOfBirth,
    string Status,
    DateTime AccountCreatedAt,
    bool GdprConsentGiven,
    DateTime? GdprConsentDate,
    bool ParentalConsentGiven,
    string? Goal = null,
    string PreferredLanguage = UserLanguage.English,
    DateTime? LastSeenAt = null,
    DateTime? HealthDataConsentDate = null
);

public record EnrollmentExportDto(
    string CourseTitle,
    DateTime EnrolledAt,
    string Status,
    DateTime? CompletedAt
);

public record AssessmentSubmissionExportDto(
    string AssessmentTitle,
    string AnswersJson,
    string? SummaryJson,
    DateTimeOffset SubmittedAt,
    IReadOnlyList<AssessmentAnswerRowDto>? Answers = null
);

public record CertificateExportDto(
    string CourseTitle,
    Guid VerificationId,
    DateTime IssuedAt,
    string Status,
    string RecipientName
);

public record BillingTransactionExportDto(
    string PlanName,
    decimal Amount,
    string Currency,
    string Type,
    string Description,
    DateTime CreatedAt
);

public record ChatMessageExportDto(
    Guid ConversationId,
    string Content,
    DateTime SentAt
);

public record LessonCompletionExportDto(string LessonTitle, DateTime CompletedAt);

public record CourseReviewExportDto(
    string? CourseTitle,
    int Rating,
    string Body,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record LiveClassExportDto(string Title, DateTimeOffset StartsAt, DateTimeOffset RegisteredAt);

public record SubscriptionExportDto(
    string PlanName,
    DateTime StartedAt,
    DateTime? ExpiresAt,
    DateTime? CancelledAt,
    bool IsActive
);

public record CallExportDto(
    bool StartedByMe,
    string Status,
    DateTime InvitedAt,
    DateTime? JoinedAt,
    DateTime? LeftAt
);

public record NotificationExportDto(string Type, string? LinkUrl, bool IsRead, DateTimeOffset CreatedAt);

public record ProfilePhotoExportDto(string ContentType, byte[] Data);

/// <summary>
/// The member's training at a glance for the home dashboard. WorkoutsCompleted counts completed
/// lessons, MinutesTrained adds up their planned minutes, and CurrentStreak counts consecutive
/// days (in the members' time zone, SiteClock) with a completion up to today (or yesterday, while today's workout is still to come).
/// CurrentCourseId is the most recently enrolled programme that is still in progress; Goal and Level
/// are the member's own choices, which the dashboard recommends courses for. JoinedCourses counts every
/// published programme the member has joined, finished ones included.
/// </summary>
public record TrainingStatsDto(
    int WorkoutsCompleted,
    int MinutesTrained,
    int CurrentStreak,
    Guid? CurrentCourseId,
    FitnessGoal? Goal,
    CourseLevel? Level,
    int JoinedCourses = 0
);
