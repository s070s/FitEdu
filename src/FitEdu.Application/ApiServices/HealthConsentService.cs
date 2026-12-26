using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Identity;
using FitEdu.Shared.Resources.Messages;

namespace FitEdu.Application.ApiServices;

/// <inheritdoc cref="IHealthConsentService"/>
public partial class HealthConsentService(
    UserManager<ApplicationUser> userManager,
    IApplicationDbContext db,
    ILogger<HealthConsentService> logger,
    TimeProvider timeProvider) : IHealthConsentService
{
    public async Task<ServiceResult<HealthConsentDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is null
            ? ServiceResult<HealthConsentDto>.NotFound()
            : ServiceResult<HealthConsentDto>.Ok(await ToDtoAsync(user, cancellationToken));
    }

    public Task<bool> IsGivenAsync(string userId, CancellationToken cancellationToken = default) =>
        userManager.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.HealthDataConsentDate != null, cancellationToken);

    public async Task<ServiceResult<HealthConsentDto>> GiveAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult<HealthConsentDto>.NotFound();

        if (user.HealthDataConsentDate is null)
        {
            user.HealthDataConsentDate = timeProvider.GetUtcNow().UtcDateTime;
            if (!(await userManager.UpdateAsync(user)).Succeeded)
                return ServiceResult<HealthConsentDto>.Conflict(error: ErrorMessagesRes.HealthConsentNotSaved);
            LogConsentGiven(logger, userId);
        }

        return ServiceResult<HealthConsentDto>.Ok(await ToDtoAsync(user, cancellationToken));
    }

    public async Task<ServiceResult<HealthConsentDto>> WithdrawAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult<HealthConsentDto>.NotFound();

        // The consent ends first: a submission being saved right now is then either in the list below, or finds
        // the consent gone after its save and removes itself (AssessmentService).
        user.HealthDataConsentDate = null;
        if (!(await userManager.UpdateAsync(user)).Succeeded)
            return ServiceResult<HealthConsentDto>.Conflict(error: ErrorMessagesRes.HealthConsentNotSaved);

        // Only the ids are read and each row is removed as an id-only stub, so an unreadable answer cannot
        // block the deletion. The consent is gone, so a caller who leaves now must not stop it.
        var submissionIds = await db.AssessmentSubmissions
            .Where(s => s.UserId == userId)
            .Select(s => s.Id)
            .ToListAsync(CancellationToken.None);
        db.AssessmentSubmissions.RemoveRange(submissionIds.Select(AssessmentSubmission.IdOnly));
        await db.SaveChangesAsync(CancellationToken.None);

        LogConsentWithdrawn(logger, userId, submissionIds.Count);
        return ServiceResult<HealthConsentDto>.Ok(new HealthConsentDto(null, 0));
    }

    private async Task<HealthConsentDto> ToDtoAsync(ApplicationUser user, CancellationToken cancellationToken) =>
        new(user.HealthDataConsentDate,
            await db.AssessmentSubmissions.CountAsync(s => s.UserId == user.Id, cancellationToken));

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} gave the consent for self-assessment answers.")]
    private static partial void LogConsentGiven(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} withdrew the consent for self-assessment answers; {Count} submission(s) deleted.")]
    private static partial void LogConsentWithdrawn(ILogger logger, string userId, int count);
}
