using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using FitEdu.Application.Common;
using FitEdu.Web.Consumers;
using FitEdu.Web.Extensions;
using FitEdu.Web.Interfaces;
using FitEdu.Web.Layout;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Web.Services;
using FitEdu.Web.Shared.Components.Forms;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Shared.Resources;
using FitEdu.Shared.Resources.Messages;

namespace FitEdu.Web.Pages;

public partial class Profile
{
    [Inject] private IProfileConsumer ProfileConsumer { get; set; } = default!;
    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] private AvatarChangedNotifier AvatarNotifier { get; set; } = default!;
    [Inject] private ICertificateConsumer CertificateConsumer { get; set; } = default!;
    [Inject] private IAssessmentConsumer AssessmentConsumer { get; set; } = default!;
    [Inject] private ILogger<Profile> Logger { get; set; } = default!;

    /// <summary>Set by the address the page comes back to after a password change (see SignInAgainAsync).</summary>
    [SupplyParameterFromQuery] public bool PasswordChanged { get; set; }

    private const string LoginAfterPasswordChangePath = "/login?passwordChanged=true";
    private const string ProfilePath = "/profile";
    private const string PasswordChangedPath = ProfilePath + "?passwordChanged=true";

    // The API's limit for the names and the display name (UpdateProfileRequest).
    private const int MaxNameLength = 100;

    // Where the page message is shown: beside the form it is about, so it is seen without scrolling.
    private enum MessagePlace { Page, Details, Password, HealthData }

    private ProfileDto? profile;
    private bool _isImpersonating;
    private bool _addressNeedsCleaning;
    private string firstName = string.Empty;
    private string lastName = string.Empty;
    private DateOnly? dateOfBirth;
    private string displayName = string.Empty;
    private UserStatus profileStatus;
    private FitnessGoal? profileGoal;
    private string preferredLanguage = UserLanguage.English;
    private string currentPassword = string.Empty;
    private string newPassword = string.Empty;
    private string confirmPassword = string.Empty;
    private string deletePassword = string.Empty;
    private bool isSaving;
    private bool isChangingPassword;
    // Bootstrap alert types for the page message: green for a saved change, red for a problem.
    private const string SuccessAlert = "success";
    private const string ErrorAlert = "danger";
    private string message = string.Empty;
    private string messageType = SuccessAlert;
    private MessagePlace _messagePlace = MessagePlace.Page;
    private string? avatarDataUrl;
    private string? _loadError;
    private bool _uploadingAvatar;
    // True only while the shown page message is an avatar problem, so the picker is not linked to other errors.
    private bool _avatarErrorShown;
    private FilePicker? _avatarPicker;
    private bool _showDeleteConfirm;
    private bool _isDeleting;
    private string? _deleteError;

    // Null while it could not be read; the section then says so and offers nothing to press.
    private HealthConsentDto? _healthConsent;
    private bool _showWithdrawConfirm;
    private bool _isWithdrawing;
    private bool _focusHealthStatus;
    private ElementReference _healthStatus;

    // Stat tiles: null hides that tile (its call failed), so one broken endpoint never blanks the rest.
    private int? _joinedCourses;
    private int? _certificates;
    private int? _assessments;

    private static string CurrentLang => UserLanguage.FromCulture(CultureInfo.CurrentUICulture);

    /// <summary>Only a real training level earns a header chip; "Prefer not to say" would read oddly as a badge.</summary>
    private bool HasLevelChip => profile?.Status is UserStatus.Beginner or UserStatus.Intermediate or UserStatus.Advanced;

    private bool HasAnyStat => _joinedCourses is not null || _certificates is not null || _assessments is not null;

    /// <summary>The display name when set, else the full name.</summary>
    private string HeroName
    {
        get
        {
            if (profile is null)
                return string.Empty;
            if (!string.IsNullOrWhiteSpace(profile.DisplayName))
                return profile.DisplayName;
            return $"{profile.FirstName} {profile.LastName}".Trim();
        }
    }

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthStateProvider.GetAuthenticationStateAsync();
        _isImpersonating = state.User.FindFirst(UserClaimsBuilder.ImpersonatedByClaim) is not null;
        var passwordChanged = PasswordChanged; // read before the page loads: the address is cleaned up below
        await LoadPageAsync();
        if (passwordChanged && profile is not null)
            ShowSuccess(ProfileRes.PasswordChangedSuccess, MessagePlace.Page);
        _addressNeedsCleaning = passwordChanged;
    }

    /// <summary>Drops "passwordChanged" from the address once the message shows, so a reload does not show it again.</summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusHealthStatus && !_showWithdrawConfirm)
        {
            // The withdraw button is gone, so the keyboard focus goes to the text that says what is true now.
            _focusHealthStatus = false;
            try
            {
                await _healthStatus.FocusAsync();
            }
            catch (JSDisconnectedException)
            {
                // The browser went away; nothing to focus.
            }
        }

        if (!_addressNeedsCleaning)
            return;
        _addressNeedsCleaning = false;
        Navigation.NavigateTo(ProfilePath, replace: true);
    }

    private async Task LoadPageAsync()
    {
        await LoadProfileAsync();
        if (profile is not null)
            await Task.WhenAll(LoadStatsAsync(), LoadHealthConsentAsync());
    }

    private async Task LoadProfileAsync()
    {
        _loadError = null;
        try
        {
            profile = await ProfileConsumer.GetProfileAsync();
            if (profile is null)
            {
                // The cookie session is still valid (this page is [Authorize]-gated); a null here
                // means the API call failed, so show a retry instead of silently bouncing to /login.
                _loadError = ProfileRes.FailedToLoadProfile;
                return;
            }
            FillFields(profile);
            await LoadAvatarAsync();
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "LoadProfile");
            _loadError = ProfileRes.FailedToLoadProfile;
        }
    }

    private async Task LoadHealthConsentAsync()
    {
        try
        {
            _healthConsent = await ProfileConsumer.GetHealthConsentAsync();
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "LoadHealthConsent");
            _healthConsent = null;
        }
    }

    private string HealthConsentStatus => _healthConsent switch
    {
        null => ProfileRes.HealthConsentLoadFailed,
        { GivenAt: { } givenAt } => ResourceFormat.Fill(ProfileRes.HealthConsentGivenFormat, SiteClock.ToSiteTime(givenAt).ToString("d", CultureInfo.CurrentCulture)),
        _ => ProfileRes.HealthConsentNotGiven
    };

    // Answers from before the separate consent existed can be deleted too, with nothing to withdraw.
    private string WithdrawHealthLabel =>
        _healthConsent?.GivenAt is null ? ProfileRes.HealthDeleteAnswers : ProfileRes.HealthWithdraw;

    private void RequestWithdrawHealthConsent() => _showWithdrawConfirm = true;

    private void CloseWithdrawDialog() => _showWithdrawConfirm = false;

    private async Task WithdrawHealthConsent()
    {
        if (_isWithdrawing)
            return;

        _isWithdrawing = true;
        try
        {
            var result = await ProfileConsumer.WithdrawHealthConsentAsync();
            if (result.Succeeded)
            {
                _healthConsent = new HealthConsentDto(null, 0);
                _assessments = _assessments is null ? null : 0;
                _focusHealthStatus = true;
                ShowSuccess(ProfileRes.HealthWithdrawn, MessagePlace.HealthData);
            }
            else
            {
                ShowError(result.Detail ?? ProfileRes.HealthWithdrawFailed, MessagePlace.HealthData);
            }
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "WithdrawHealthConsent");
            ShowError(ProfileRes.HealthWithdrawFailed, MessagePlace.HealthData);
        }
        finally
        {
            _isWithdrawing = false;
            _showWithdrawConfirm = false;
        }
    }

    private void FillFields(ProfileDto source)
    {
        firstName = source.FirstName;
        lastName = source.LastName;
        dateOfBirth = source.DateOfBirth;
        displayName = source.DisplayName ?? string.Empty;
        profileStatus = source.Status;
        profileGoal = source.Goal;
        preferredLanguage = source.PreferredLanguage;
    }

    private async Task LoadStatsAsync()
    {
        var coursesTask = CountJoinedCoursesAsync();
        var certificatesTask = CountCertificatesAsync();
        var assessmentsTask = CountAssessmentsAsync();
        await Task.WhenAll(coursesTask, certificatesTask, assessmentsTask);

        _joinedCourses = coursesTask.Result;
        _certificates = certificatesTask.Result;
        _assessments = assessmentsTask.Result;
    }

    private async Task<int?> CountJoinedCoursesAsync()
    {
        try
        {
            var stats = await ProfileConsumer.GetTrainingStatsAsync();
            return stats?.JoinedCourses;
        }
        catch (Exception ex)
        {
            LogStatFailed(Logger, ex, "JoinedCourses");
            return null;
        }
    }

    private async Task<int?> CountCertificatesAsync()
    {
        try
        {
            var certificates = await CertificateConsumer.GetMyCertificatesAsync(CurrentLang);
            return certificates?.Count;
        }
        catch (Exception ex)
        {
            LogStatFailed(Logger, ex, "Certificates");
            return null;
        }
    }

    private async Task<int?> CountAssessmentsAsync()
    {
        try
        {
            var submissions = await AssessmentConsumer.GetMySubmissionsAsync(page: 1, pageSize: 1);
            return submissions?.TotalCount;
        }
        catch (Exception ex)
        {
            LogStatFailed(Logger, ex, "Assessments");
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Profile could not load the {StatName} stat tile.")]
    private static partial void LogStatFailed(ILogger logger, Exception exception, string statName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Profile page: {Action} failed.")]
    private static partial void LogActionFailed(ILogger logger, Exception exception, string action);

    private async Task LoadAvatarAsync()
    {
        if (profile is null || string.IsNullOrEmpty(profile.AvatarPath))
        {
            avatarDataUrl = null;
            return;
        }

        try
        {
            var avatar = await ProfileConsumer.GetAvatarAsync();
            avatarDataUrl = avatar.HasValue
                ? $"data:{avatar.Value.ContentType};base64,{Convert.ToBase64String(avatar.Value.Data)}"
                : null;
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "LoadAvatar");
            avatarDataUrl = null;
        }
    }

    private async Task HandleAvatarUpload(InputFileChangeEventArgs e)
    {
        // The input stays enabled while a photo uploads (a disabled input loses the keyboard focus), so a
        // second choice during the upload is ignored here.
        if (_uploadingAvatar)
        {
            // The picker already shows the ignored file's name; take it back.
            _avatarPicker?.ClearFileName();
            return;
        }

        message = string.Empty;
        var file = e.File;
        // Over the limit, like the server: a file of exactly the limit is accepted.
        if (file.Size > UploadLimits.MaxImageBytes)
        {
            RejectAvatar(UploadSizeText.TooLarge(UploadLimits.MaxImageBytes));
            return;
        }

        if (!UploadLimits.ImageContentTypes.Contains(file.ContentType))
        {
            RejectAvatar(ProfileRes.InvalidImageType);
            return;
        }

        _uploadingAvatar = true;
        try
        {
            var success = await ProfileConsumer.UploadAvatarAsync(file);
            if (success)
            {
                // The photo is stored; a failed reload keeps the page as it is instead of emptying it.
                profile = await ProfileConsumer.GetProfileAsync() ?? profile;
                await LoadAvatarAsync();
                AvatarNotifier.Notify();
                ShowSuccess(ProfileRes.AvatarUploadedSuccess);
            }
            else
            {
                RejectAvatar(ProfileRes.ErrorUploadingAvatar);
            }
        }
        catch (Exception ex)
        {
            // The exception text is English and can hold server paths, so the member sees the fixed message.
            LogActionFailed(Logger, ex, "UploadAvatar");
            RejectAvatar(ProfileRes.ErrorUploadingAvatar);
        }
        finally
        {
            _uploadingAvatar = false;
        }
    }

    private void ShowSuccess(string text, MessagePlace place = MessagePlace.Details)
    {
        _messagePlace = place;
        message = text;
        messageType = SuccessAlert;
        _avatarErrorShown = false;
    }

    private void ShowError(string text, MessagePlace place = MessagePlace.Details)
    {
        _messagePlace = place;
        _avatarErrorShown = false;
        message = text;
        messageType = ErrorAlert;
    }

    /// <summary>Shows why the avatar was not saved; the picker stops naming the file it did not keep.</summary>
    private void RejectAvatar(string reason)
    {
        ShowError(reason);
        _avatarErrorShown = true;
        _avatarPicker?.ClearFileName();
    }

    private async Task UpdateProfile()
    {
        if (profile is null)
            return;

        if (string.IsNullOrWhiteSpace(firstName))
        {
            ShowError(ErrorMessagesRes.Auth_FirstNameRequired);
            return;
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            ShowError(ErrorMessagesRes.Auth_LastNameRequired);
            return;
        }

        // An emptied date would be kept by the API without a word, so say that it cannot be removed.
        if (dateOfBirth is null && profile.DateOfBirth is not null)
        {
            ShowError(ErrorMessagesRes.Auth_DateOfBirthRequired);
            return;
        }

        isSaving = true;
        message = string.Empty;
        try
        {
            var updateRequest = new UpdateProfileRequest(
                firstName,
                lastName,
                string.IsNullOrWhiteSpace(displayName) ? null : displayName,
                dateOfBirth,
                profileStatus,
                profileGoal,
                preferredLanguage
            );

            var result = await ProfileConsumer.UpdateProfileAsync(updateRequest);

            if (result.Saved is { } updated)
            {
                var languageBeforeSave = profile.PreferredLanguage;
                profile = updated;
                FillFields(updated);
                ShowSuccess(ProfileRes.ProfileUpdatedSuccess);
                SwitchSiteLanguageIfChanged(languageBeforeSave, updated.PreferredLanguage);
            }
            else
            {
                ShowError(result.Outcome.Detail ?? ProfileRes.ErrorUpdatingProfile);
            }
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "UpdateProfile");
            ShowError(ProfileRes.ErrorUpdatingProfile);
        }
        finally
        {
            isSaving = false;
        }
    }

    /// <summary>
    /// A newly chosen language also becomes the site language: the culture switch reloads this page
    /// in it (and saves the same language again, which changes nothing). It compares with the stored
    /// language, not the site language: the two can differ (a switch while signed out, a Greek browser),
    /// and saving other fields must never switch the site.
    /// </summary>
    private void SwitchSiteLanguageIfChanged(string languageBeforeSave, string savedLanguage)
    {
        if (savedLanguage == languageBeforeSave)
            return;

        var culture = UserLanguage.ToCultureName(savedLanguage);
        Navigation.NavigateTo(CultureSelector.SwitchUrl(culture, Navigation.Uri), forceLoad: true);
    }

    private async Task ChangePassword()
    {
        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
        {
            ShowError(ProfileRes.FillAllPasswordFields, MessagePlace.Password);
            return;
        }

        if (newPassword != confirmPassword)
        {
            ShowError(ProfileRes.PasswordsDoNotMatch, MessagePlace.Password);
            return;
        }

        if (!Regex.IsMatch(newPassword, PasswordRules.ComplexityPatternWithMaximum))
        {
            ShowError(ErrorMessagesRes.Auth_PasswordComplexity, MessagePlace.Password);
            return;
        }

        isChangingPassword = true;
        message = string.Empty;
        try
        {
            var result = await ProfileConsumer.ChangePasswordAsync(new ChangePasswordRequest(currentPassword, newPassword));
            if (result.Succeeded)
                await SignInAgainAsync();
            else
                ShowError(result.Detail ?? ProfileRes.ErrorChangingPassword, MessagePlace.Password);
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "ChangePassword");
            ShowError(ProfileRes.ErrorChangingPassword, MessagePlace.Password);
        }
        finally
        {
            isChangingPassword = false;
        }
    }

    /// <summary>
    /// The password change ended every session, this one too. Signs in with the new password and comes back
    /// here with the success message; when that is refused (too many attempts), the log-in page says what happened.
    /// </summary>
    private async Task SignInAgainAsync()
    {
        var signIn = await TrySignInAsync(new LoginRequestDto { Email = profile!.Email, Password = newPassword });
        var target = signIn?.Token is { } ticket && signIn.Success
            ? $"/auth/complete?ticket={Uri.EscapeDataString(ticket)}&returnUrl={Uri.EscapeDataString(PasswordChangedPath)}"
            : LoginAfterPasswordChangePath;
        Navigation.NavigateTo(target, forceLoad: true);
    }

    // The password is already changed here, so a failed sign-in must not be reported as a failed change.
    private async Task<AuthResponseDto?> TrySignInAsync(LoginRequestDto request)
    {
        try
        {
            return await AuthService.LoginAsync(request);
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "SignInAfterPasswordChange");
            return null;
        }
    }

    private async Task Logout()
    {
        var url = await AuthService.LogoutAsync();
        Navigation.NavigateTo(url, forceLoad: true);
    }

    private void RequestDeleteAccount()
    {
        deletePassword = string.Empty;
        _deleteError = null;
        _showDeleteConfirm = true;
    }

    private void CloseDeleteDialog()
    {
        deletePassword = string.Empty;
        _showDeleteConfirm = false;
    }

    // The dialog stays open on a refusal, so the member reads the reason beside the password field.
    private async Task DeleteAccount()
    {
        if (_isDeleting)
            return;

        if (string.IsNullOrEmpty(deletePassword))
        {
            _deleteError = ProfileRes.DeleteAccountPasswordRequired;
            return;
        }

        _isDeleting = true;
        _deleteError = null;
        try
        {
            var result = await ProfileConsumer.DeleteAccountAsync(new DeleteAccountRequest(deletePassword));
            if (result.Succeeded)
            {
                // The account (and its auth cookie's backing user) is gone — route through the
                // normal logout flow so the client-side auth state and cookie are cleared too.
                var url = await AuthService.LogoutAsync();
                Navigation.NavigateTo(url, forceLoad: true);
                return;
            }

            // Only a 400 carries a reason written for the member (a wrong password).
            _deleteError = result.StatusCode == HttpStatusCode.BadRequest && result.Detail is { } reason
                ? reason
                : ProfileRes.ErrorDeletingAccount;
        }
        catch (Exception ex)
        {
            LogActionFailed(Logger, ex, "DeleteAccount");
            _deleteError = ProfileRes.ErrorDeletingAccount;
        }
        finally
        {
            _isDeleting = false;
        }
    }
}
