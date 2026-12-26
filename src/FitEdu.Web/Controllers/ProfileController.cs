using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Shared.Resources.Messages;
using FitEdu.Web.Extensions;

using System.Security.Claims;

namespace FitEdu.Web.Controllers;

/// <summary>
/// User profile management endpoints.
/// </summary>
[ApiController]
[Route("api/profile")]
[Authorize]
[Tags("Profile")]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public class ProfileController(
    IProfileService profileService, IAdminUserService adminUserService, IHealthConsentService healthConsentService,
    TimeProvider timeProvider) : ControllerBase
{
    private static readonly System.Text.Json.JsonSerializerOptions ExportJsonOptions = new() { WriteIndented = true };

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("User ID not found");

    /// <summary>
    /// Get current user's profile.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ProfileDto>> GetProfile()
    {
        var dto = await profileService.GetProfileAsync(UserId);
        return dto is not null ? Ok(dto) : NotFound();
    }

    /// <summary>
    /// Update current user's profile.
    /// </summary>
    [HttpPut]
    public async Task<ActionResult<ProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var result = await profileService.UpdateProfileAsync(UserId, request);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Upload user avatar.
    /// </summary>
    [HttpPost("avatar")]
    [EnableRateLimiting("sensitive")]
    [RequestSizeLimit(UploadLimits.MaxImageBytes + UploadLimits.FormOverheadBytes)]
    public async Task<ActionResult<AvatarUploadResultDto>> UploadAvatar(IFormFile file, CancellationToken cancellationToken = default)
    {
        var check = await UploadValidator.CheckAsync(
            file, UploadLimits.ImageContentTypes, UploadLimits.MaxImageBytes, ErrorMessagesRes.OnlyImageFilesAllowed, cancellationToken);
        if (!check.IsValid)
            return BadRequest(check.Error);

        using var stream = file.OpenReadStream();
        var result = await profileService.UploadAvatarAsync(UserId, stream, check.ContentType);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Get the current user's avatar image.
    /// </summary>
    [HttpGet("avatar")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "image/jpeg", "image/png", "image/webp", "image/gif")]
    public async Task<IActionResult> GetAvatar()
    {
        var avatar = await profileService.GetAvatarAsync(UserId);
        if (avatar is null)
            return NotFound();

        var (stream, contentType) = avatar.Value;
        // Served directly to the browser <img> (PERF-5). Cache privately; the caller appends a
        // filename-derived ?v= token that changes on upload, so a long max-age is safe.
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(stream, contentType);
    }

    /// <summary>
    /// Change password. Ends every session of the member, this one included, so the caller signs in again.
    /// </summary>
    [HttpPost("change-password")]
    [NotWhileImpersonating]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<bool>> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var result = await profileService.ChangePasswordAsync(UserId, request);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// COMP-3: self-service erasure — permanently deletes the current user's own account and
    /// associated data (chat/call history, certificates, enrollments; everything else cascades).
    /// Reuses the same deletion logic the admin "GDPR data deletion" action uses, so an admin
    /// account is rejected here too (AdminUserService.DeleteUserAsync's own guard). The body carries the
    /// current password.
    /// </summary>
    [HttpDelete]
    [NotWhileImpersonating]
    [EnableRateLimiting("sensitive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<string>> DeleteAccount([FromBody] DeleteAccountRequest request, CancellationToken cancellationToken = default)
    {
        var passwordCheck = await profileService.ConfirmPasswordAsync(UserId, request.CurrentPassword);
        if (!passwordCheck.IsSuccess)
            return Problem(detail: passwordCheck.ErrorMessage, statusCode: passwordCheck.StatusCode);

        var result = await adminUserService.DeleteUserAsync(UserId, cancellationToken);
        // API-8: every other DELETE in the codebase returns 204.
        return result.IsSuccess ? NoContent() : result.ToActionResult(this);
    }

    /// <summary>
    /// COMP-4: GDPR access/portability — downloads the current user's personal data (profile,
    /// consent record and photo, enrollments, completed lessons, reviews, live classes, assessment submissions,
    /// certificates, subscriptions, billing history, calls, notifications and their own chat messages) as a
    /// single JSON file.
    /// </summary>
    [HttpGet("export")]
    [NotWhileImpersonating]
    [EnableRateLimiting("sensitive")]
    public async Task<IActionResult> ExportMyData(CancellationToken cancellationToken = default)
    {
        var export = await profileService.ExportMyDataAsync(UserId, cancellationToken);
        if (export is null)
            return NotFound();

        var json = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(export, ExportJsonOptions);
        return File(json, "application/json", $"fitedu-my-data-{SiteClock.Today(timeProvider):yyyy-MM-dd}.json");
    }

    /// <summary>
    /// The current user's consent for self-assessment answers and how many submissions are stored.
    /// </summary>
    [HttpGet("health-consent")]
    public async Task<ActionResult<HealthConsentDto>> GetHealthConsent(CancellationToken cancellationToken = default)
    {
        var result = await healthConsentService.GetAsync(UserId, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Give the consent for self-assessment answers, which can be health data. Only the member can give it.
    /// </summary>
    [HttpPost("health-consent")]
    [NotWhileImpersonating]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<HealthConsentDto>> GiveHealthConsent(CancellationToken cancellationToken = default)
    {
        var result = await healthConsentService.GiveAsync(UserId, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Withdraw the consent for self-assessment answers and delete every stored submission.
    /// </summary>
    [HttpDelete("health-consent")]
    [NotWhileImpersonating]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<HealthConsentDto>> WithdrawHealthConsent(CancellationToken cancellationToken = default)
    {
        var result = await healthConsentService.WithdrawAsync(UserId, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// The current user's training stats for the home dashboard: workouts completed, minutes trained,
    /// the current daily streak and the programme to continue.
    /// </summary>
    [HttpGet("training-stats")]
    public async Task<ActionResult<TrainingStatsDto>> GetTrainingStats(CancellationToken cancellationToken = default)
    {
        var stats = await profileService.GetTrainingStatsAsync(UserId, cancellationToken);
        return Ok(stats);
    }
}
