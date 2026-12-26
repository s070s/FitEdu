using FitEdu.Application.Common;
using FitEdu.Application.DTOs;

namespace FitEdu.Application.ApiInterfaces;

/// <summary>
/// Current user's profile: get/update, avatar upload/download, password change and check, the personal-data
/// export and the training stats.
/// </summary>
public interface IProfileService
{
    Task<ProfileDto?> GetProfileAsync(string userId);
    Task<ServiceResult<ProfileDto>> UpdateProfileAsync(string userId, UpdateProfileRequest request);

    /// <summary>Deletes any existing avatar, saves the new file, and updates the user record.</summary>
    Task<ServiceResult<AvatarUploadResultDto>> UploadAvatarAsync(string userId, Stream fileStream, string contentType);
    Task<(Stream Stream, string ContentType)?> GetAvatarAsync(string userId);

    /// <summary>
    /// Changes the password and ends every session of the member: refresh tokens are revoked, open live
    /// connections are closed and signed-in cookies stop working, so the caller has to sign in again.
    /// </summary>
    Task<ServiceResult<bool>> ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks the member's current password before an action that cannot be undone.</summary>
    Task<ServiceResult<bool>> ConfirmPasswordAsync(string userId, string currentPassword);

    /// <summary>COMP-4: aggregates the user's own personal data for a GDPR access/portability export.</summary>
    Task<MyDataExportDto?> ExportMyDataAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Completed workouts, minutes trained, the current streak, the joined programmes and the one to continue.</summary>
    Task<TrainingStatsDto> GetTrainingStatsAsync(string userId, CancellationToken cancellationToken = default);
}
