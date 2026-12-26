using Microsoft.AspNetCore.Components.Forms;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;

namespace FitEdu.Web.Consumers;

/// <summary>
/// HTTP consumer for the profile API.
/// </summary>
public class ProfileConsumer(HttpClient http, FitEdu.Web.Services.ApiTokenProvider tokenProvider) : ApiClientBase(http, tokenProvider), IProfileConsumer
{
    public Task<ProfileDto?> GetProfileAsync()
        => GetAsync<ProfileDto>("api/profile");

    public Task<ApiSaveResult<ProfileDto>> UpdateProfileAsync(UpdateProfileRequest request)
        => PutJsonSavedAsync<UpdateProfileRequest, ProfileDto>("api/profile", request);

    public async Task<(byte[] Data, string ContentType)?> GetAvatarAsync()
    {
        await EnsureAuthorizationAsync();
        var response = await Http.GetAsync("api/profile/avatar");
        if (!response.IsSuccessStatusCode)
            return null;

        var bytes = await response.Content.ReadAsByteArrayAsync();
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/png";
        return (bytes, contentType);
    }

    public async Task<bool> UploadAvatarAsync(IBrowserFile file)
    {
        using var content = new MultipartFormDataContent();
        using var stream = file.OpenReadStream(UploadLimits.MaxImageBytes);
        var streamContent = new StreamContent(stream);
        streamContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
        content.Add(streamContent, "file", file.Name);
        return await PostFormActionAsync("api/profile/avatar", content);
    }

    public Task<ApiActionResult> ChangePasswordAsync(ChangePasswordRequest request)
        => PostJsonResultAsync("api/profile/change-password", request);

    public Task<ApiActionResult> DeleteAccountAsync(DeleteAccountRequest request)
        => DeleteJsonResultAsync("api/profile", request);

    public Task<HealthConsentDto?> GetHealthConsentAsync()
        => GetAsync<HealthConsentDto>("api/profile/health-consent");

    public Task<ApiSaveResult<HealthConsentDto>> GiveHealthConsentAsync()
        => PostSavedAsync<HealthConsentDto>("api/profile/health-consent");

    public Task<ApiActionResult> WithdrawHealthConsentAsync()
        => DeleteResultAsync("api/profile/health-consent");

    public Task<TrainingStatsDto?> GetTrainingStatsAsync()
        => GetAsync<TrainingStatsDto>("api/profile/training-stats");
}
