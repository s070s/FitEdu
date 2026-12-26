using System.Globalization;
using System.Net;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Shared.Resources;
using FitEdu.Shared.Resources.Messages;
using FitEdu.TestSupport;
using FitEdu.Web.Consumers;
using FitEdu.Web.Extensions;
using FitEdu.Web.Pages;
using FitEdu.Web.Services;
using FitEdu.Web.Shared.Components.Forms;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the profile page: the identity header, the three stat tiles (each hidden on its
/// own when its call fails), the saved fields, the password change and the account deletion.
/// </summary>
public class ProfilePageTests : BunitContext
{
    // The tests switch culture; Dispose puts the runner's cultures back.
    private readonly CultureScope _cultureScope = new();

    private readonly IProfileConsumer _profileConsumer = Substitute.For<IProfileConsumer>();
    private readonly ICertificateConsumer _certificateConsumer = Substitute.For<ICertificateConsumer>();
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly IAssessmentConsumer _assessmentConsumer = Substitute.For<IAssessmentConsumer>();

    private static readonly ProfileDto AliceProfile = new(
        "user-1", "alice@fitedu.local", "Alice", "Johnson", null, null, null, UserStatus.Intermediate, FitnessGoal.Strength);

    public ProfilePageTests()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("en");
        Services.AddSingleton(_profileConsumer);
        Services.AddSingleton(_certificateConsumer);
        Services.AddSingleton(_assessmentConsumer);
        Services.AddSingleton(_authService);
        Services.AddSingleton(new AvatarChangedNotifier());
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        AddAuthorization().SetAuthorized("alice@fitedu.local");

        _profileConsumer.GetProfileAsync().Returns(AliceProfile);
        _profileConsumer.GetHealthConsentAsync().Returns(new HealthConsentDto(null, 0));
        _profileConsumer.GetTrainingStatsAsync().Returns(new TrainingStatsDto(0, 0, 0, null, null, null, JoinedCourses: 2));
        _certificateConsumer.GetMyCertificatesAsync(Arg.Any<string>()).Returns(
            [new CertificateDto(Guid.NewGuid(), Guid.NewGuid(), "Alice Johnson", "Strength Foundations", DateTime.UtcNow, "Active")]);
        _assessmentConsumer.GetMySubmissionsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(
            new PagedResult<AssessmentSubmissionDto>([], 4, 1, 1));
    }

    private static ApiSaveResult<ProfileDto> Saved(ProfileDto profile) => new(ApiActionResult.Success, profile);

    private IRenderedComponent<Profile> RenderLoaded()
    {
        // The delete dialog traps the focus through JS, which these tests do not run.
        JSInterop.Mode = JSRuntimeMode.Loose;
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-goal"));
        return page;
    }

    private static void ClickButton(IRenderedComponent<Profile> page, string text) =>
        page.FindAll("button").First(button => button.TextContent.Contains(text)).Click();

    private static void SubmitPasswords(IRenderedComponent<Profile> page, string newPassword)
    {
        page.Find("#profile-current-password").Change("OldPassword1!");
        page.Find("#profile-new-password").Change(newPassword);
        page.Find("#profile-confirm-password").Change(newPassword);
        page.Find("#profile-confirm-password").Closest("form")!.Submit();
    }

    [Fact]
    public void HealthConsent_Withdrawn_SaysSoAndLeavesNothingToPress()
    {
        _profileConsumer.GetHealthConsentAsync().Returns(new HealthConsentDto(new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc), 4));
        _profileConsumer.WithdrawHealthConsentAsync().Returns(ApiActionResult.Success);
        var page = RenderLoaded();
        page.Find("#profile-withdraw-health").TextContent.ShouldBe(ProfileRes.HealthWithdraw);

        page.Find("#profile-withdraw-health").Click();
        _profileConsumer.DidNotReceive().WithdrawHealthConsentAsync(); // asks first
        page.Find(".modal-footer .btn-danger").Click();

        page.Find("#profile-health-status").TextContent.ShouldBe(ProfileRes.HealthConsentNotGiven);
        page.Find("#profile-message").TextContent.ShouldContain(ProfileRes.HealthWithdrawn);
        page.FindAll("#profile-withdraw-health").ShouldBeEmpty();
        page.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke(calledTimes: 2)); // the dialog, then the status text
    }

    [Theory]
    [InlineData(4, true)] // answers from before the separate consent existed
    [InlineData(0, false)]
    public void HealthConsent_NotGiven_OffersDeletionOnlyWhenAnswersAreStored(int stored, bool offered)
    {
        _profileConsumer.GetHealthConsentAsync().Returns(new HealthConsentDto(null, stored));

        var page = RenderLoaded();

        page.Find("#profile-health-status").TextContent.ShouldBe(ProfileRes.HealthConsentNotGiven);
        var buttons = page.FindAll("#profile-withdraw-health");
        buttons.Count.ShouldBe(offered ? 1 : 0);
        if (offered)
            buttons[0].TextContent.ShouldBe(ProfileRes.HealthDeleteAnswers);
    }

    [Fact]
    public void HealthConsent_WithdrawFails_KeepsTheAnswersAndSaysWhy()
    {
        _profileConsumer.GetHealthConsentAsync().Returns(new HealthConsentDto(DateTime.UtcNow, 1));
        _profileConsumer.WithdrawHealthConsentAsync().Returns(new ApiActionResult(false, HttpStatusCode.InternalServerError));
        var page = RenderLoaded();

        page.Find("#profile-withdraw-health").Click();
        page.Find(".modal-footer .btn-danger").Click();

        page.Find("#profile-message").TextContent.ShouldContain(ProfileRes.HealthWithdrawFailed);
        page.FindAll("#profile-withdraw-health").Count.ShouldBe(1);
    }

    [Fact]
    public void Loaded_RendersTheIdentityHeader()
    {
        var page = Render<Profile>();

        page.WaitForAssertion(() => page.Find(".profile-hero__name").TextContent.ShouldBe("Alice Johnson"));
        page.Find(".profile-hero__email").TextContent.ShouldBe("alice@fitedu.local");
        page.Find(".profile-hero .chip--lime").TextContent.ShouldContain(GlobalRes.StatusIntermediate);
        page.Find(".profile-hero .chip--teal").TextContent.ShouldContain(CourseRes.Goal_Strength);
    }

    [Fact]
    public void RejectedAvatar_DoesNotKeepShowingTheFileName()
    {
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));

        page.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromText("not an image", "notes.txt", contentType: "text/plain"));

        page.Markup.ShouldContain(ProfileRes.InvalidImageType);
        page.Find(".file-picker__name").TextContent.ShouldBe(GlobalRes.NoFileChosen);
    }

    [Fact]
    public void AvatarOfExactlyTheLimit_IsUploaded_AsTheServerAcceptsIt()
    {
        _profileConsumer.UploadAvatarAsync(Arg.Any<IBrowserFile>()).Returns(true);
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));

        FakeBrowserFile.Choose(page.FindComponent<FilePicker>(), new FakeBrowserFile("me.png", UploadLimits.MaxImageBytes, "image/png"));

        page.Markup.ShouldNotContain(UploadSizeText.TooLarge(UploadLimits.MaxImageBytes));
        _profileConsumer.Received(1).UploadAvatarAsync(Arg.Any<IBrowserFile>());
    }

    [Fact]
    public async Task AvatarUploading_KeepsTheInputEnabledAnnouncesTheStatusAndIgnoresASecondChoice()
    {
        var finishUpload = new TaskCompletionSource<bool>();
        _profileConsumer.UploadAvatarAsync(Arg.Any<IBrowserFile>()).Returns(finishUpload.Task);
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));
        var picker = page.FindComponent<FilePicker>();

        var firstChoice = FakeBrowserFile.StartChoosing(picker, new FakeBrowserFile("me.png", 1024, "image/png"));

        // A disabled input loses the keyboard focus the member is working with.
        page.Find("#profile-avatar").HasAttribute("disabled").ShouldBeFalse();
        var status = page.Find("[role=status]");
        status.TextContent.ShouldContain(ProfileRes.UploadingAvatar);
        status.HasAttribute("aria-hidden").ShouldBeFalse();

        FakeBrowserFile.Choose(picker, new FakeBrowserFile("other.png", 1024, "image/png"));

        _ = _profileConsumer.Received(1).UploadAvatarAsync(Arg.Any<IBrowserFile>());
        // The picker does not keep naming the ignored second file.
        picker.Find(".file-picker__name").TextContent.ShouldBe(GlobalRes.NoFileChosen);
        finishUpload.SetResult(true);
        await firstChoice.WaitAsync(TimeSpan.FromSeconds(10));
        page.WaitForAssertion(() => page.FindAll("[role=status]").ShouldBeEmpty());
    }

    [Fact]
    public void AvatarUploadThrows_ShowsTheFixedMessageNotTheExceptionText()
    {
        _profileConsumer.UploadAvatarAsync(Arg.Any<IBrowserFile>()).ThrowsAsync(new IOException("C:\\inner\\path failed"));
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));

        FakeBrowserFile.Choose(page.FindComponent<FilePicker>(), new FakeBrowserFile("me.png", 1024, "image/png"));

        var alert = page.Find(".alert[role=alert]");
        alert.TextContent.ShouldContain(ProfileRes.ErrorUploadingAvatar);
        alert.TextContent.ShouldNotContain("inner");
    }

    [Fact]
    public void AvatarOverTheLimit_IsRefusedWithoutUploading()
    {
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));

        FakeBrowserFile.Choose(page.FindComponent<FilePicker>(), new FakeBrowserFile("me.png", UploadLimits.MaxImageBytes + 1, "image/png"));

        page.Markup.ShouldContain(UploadSizeText.TooLarge(UploadLimits.MaxImageBytes));
        _profileConsumer.DidNotReceive().UploadAvatarAsync(Arg.Any<IBrowserFile>());
    }

    [Fact]
    public void AvatarError_IsLinkedToThePicker_AndASuccessMessageIsNot()
    {
        _profileConsumer.UploadAvatarAsync(Arg.Any<IBrowserFile>()).Returns(true);
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));
        var picker = page.FindComponent<FilePicker>();

        FakeBrowserFile.Choose(picker, new FakeBrowserFile("me.png", UploadLimits.MaxImageBytes + 1, "image/png"));

        page.Find(".alert[role=alert]").Id.ShouldBe("profile-message");
        page.Find("#profile-avatar").GetAttribute("aria-describedby")!.ShouldContain("profile-message");

        FakeBrowserFile.Choose(picker, new FakeBrowserFile("me.png", 1024, "image/png"));

        page.WaitForAssertion(() => page.Find(".alert-success").TextContent.ShouldContain(ProfileRes.AvatarUploadedSuccess));
        page.Find("#profile-avatar").GetAttribute("aria-describedby")!.ShouldNotContain("profile-message");
    }

    [Fact]
    public void PasswordMismatchError_IsNotLinkedToTheAvatarPicker()
    {
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-avatar"));

        page.Find("#profile-current-password").Change("OldPassword1!");
        page.Find("#profile-new-password").Change("NewPassword1!");
        page.Find("#profile-confirm-password").Change("Different1!");
        page.Find("#profile-confirm-password").Closest("form")!.Submit();

        page.Find(".alert[role=alert]").TextContent.ShouldContain(ProfileRes.PasswordsDoNotMatch);
        (page.Find("#profile-avatar").GetAttribute("aria-describedby") ?? string.Empty).ShouldNotContain("profile-message");
    }

    [Fact]
    public void PreferNotToSayLevel_ShowsNoLevelChip()
    {
        _profileConsumer.GetProfileAsync().Returns(AliceProfile with { Status = UserStatus.Other });

        var page = Render<Profile>();

        page.WaitForAssertion(() => page.Find(".profile-hero .chip--teal").TextContent.ShouldContain(CourseRes.Goal_Strength));
        page.FindAll(".profile-hero .chip--lime").ShouldBeEmpty();
    }

    [Fact]
    public void Loaded_RendersThreeStatTiles()
    {
        var page = Render<Profile>();

        page.WaitForAssertion(() => page.FindAll(".profile-stats .stat-tile").Count.ShouldBe(3));
        var values = page.FindAll(".profile-stats .stat-tile__value").Select(value => value.TextContent).ToList();
        values.ShouldBe(["2", "1", "4"]);
    }

    [Fact]
    public void StatCallFails_HidesThatTileOnly()
    {
        _certificateConsumer.GetMyCertificatesAsync(Arg.Any<string>()).ThrowsAsync(new HttpRequestException("down"));

        var page = Render<Profile>();

        page.WaitForAssertion(() => page.FindAll(".profile-stats .stat-tile").Count.ShouldBe(2));
        page.Find(".profile-stats").TextContent.ShouldNotContain(ProfileRes.StatsCertificates);
    }

    [Fact]
    public void GoalSelect_StartsAtTheSavedGoalAndOffersNotChosen()
    {
        var page = Render<Profile>();

        page.WaitForAssertion(() => page.Find("#profile-goal").GetAttribute("value").ShouldBe(nameof(FitnessGoal.Strength)));
        page.FindAll("#profile-goal option")[0].TextContent.ShouldBe(ProfileRes.GoalNotSet);
        page.FindAll("#profile-goal option").Count.ShouldBe(Enum.GetValues<FitnessGoal>().Length + 1);
    }

    [Fact]
    public void LevelSelect_WithoutASavedLevel_ShowsNotChosenInsteadOfABlankBox()
    {
        _profileConsumer.GetProfileAsync().Returns(AliceProfile with { Status = UserStatus.Unknown });

        var page = Render<Profile>();

        page.WaitForAssertion(() => page.Find("#profile-status").GetAttribute("value").ShouldBe(nameof(UserStatus.Unknown)));
        page.FindAll("#profile-status option")[0].TextContent.ShouldBe(ProfileRes.GoalNotSet);
    }

    [Fact]
    public void LevelSelect_WithASavedLevel_OffersOnlyRealLevels()
    {
        var page = Render<Profile>();

        page.WaitForAssertion(() => page.Find("#profile-status").GetAttribute("value").ShouldBe(nameof(UserStatus.Intermediate)));
        page.FindAll("#profile-status option").Count.ShouldBe(UserStatusLabels.Selectable.Length);
    }

    [Fact]
    public void SaveProfile_SendsTheChosenGoalAndLevel()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(Saved(AliceProfile));
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-goal"));

        page.Find("#profile-goal").Change(nameof(FitnessGoal.Endurance));
        page.Find("#profile-status").Change(nameof(UserStatus.Advanced));
        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        _profileConsumer.Received(1).UpdateProfileAsync(Arg.Is<UpdateProfileRequest>(request =>
            request.Goal == FitnessGoal.Endurance && request.Status == UserStatus.Advanced));
    }

    [Fact]
    public void SaveProfile_NotChosenGoalSendsNull()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(Saved(AliceProfile));
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-goal"));

        page.Find("#profile-goal").Change(string.Empty);
        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        _profileConsumer.Received(1).UpdateProfileAsync(Arg.Is<UpdateProfileRequest>(request => request.Goal == null));
    }

    [Fact]
    public void LanguageSelect_ShowsTheStoredLanguage()
    {
        _profileConsumer.GetProfileAsync().Returns(AliceProfile with { PreferredLanguage = UserLanguage.Greek });

        var page = Render<Profile>();

        page.WaitForAssertion(() => page.Find("#profile-language").GetAttribute("value").ShouldBe(UserLanguage.Greek));
        page.FindAll("#profile-language option").Select(option => option.GetAttribute("value"))
            .ShouldBe([UserLanguage.English, UserLanguage.Greek]);
    }

    [Fact]
    public void SaveProfile_NewLanguage_SavesItAndSwitchesTheSiteToIt()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>())
            .Returns(Saved(AliceProfile with { PreferredLanguage = UserLanguage.Greek }));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-language"));

        page.Find("#profile-language").Change(UserLanguage.Greek);
        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        _profileConsumer.Received(1).UpdateProfileAsync(Arg.Is<UpdateProfileRequest>(request =>
            request.PreferredLanguage == UserLanguage.Greek));
        navigation.Uri.ShouldContain("culture/set?culture=el-GR");
    }

    [Fact]
    public void SaveProfile_SameLanguage_StaysOnThePage()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(Saved(AliceProfile));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-language"));
        var uriBefore = navigation.Uri;

        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        _profileConsumer.Received(1).UpdateProfileAsync(Arg.Is<UpdateProfileRequest>(request =>
            request.PreferredLanguage == UserLanguage.English));
        navigation.Uri.ShouldBe(uriBefore);
    }

    [Fact]
    public void SaveProfile_GreekSiteWithStoredEnglish_UntouchedLanguage_StaysOnThePage()
    {
        // The site reads in Greek (cookie or Accept-Language) while the account still stores English.
        CultureInfo.CurrentUICulture = new CultureInfo("el-GR");
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>())
            .Returns(Saved(AliceProfile with { DisplayName = "Ali" }));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-language"));
        var uriBefore = navigation.Uri;

        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        _profileConsumer.Received(1).UpdateProfileAsync(Arg.Is<UpdateProfileRequest>(request =>
            request.PreferredLanguage == UserLanguage.English));
        navigation.Uri.ShouldBe(uriBefore);
    }

    [Fact]
    public void SaveProfile_Success_ShowsASuccessMessage()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(Saved(AliceProfile));
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-goal"));

        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        var alert = page.Find(".alert[role=alert]");
        alert.TextContent.ShouldContain(ProfileRes.ProfileUpdatedSuccess);
        alert.ClassList.ShouldContain("alert-success");
    }

    [Fact]
    public void SaveProfile_Failure_ShowsAnErrorMessage()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(new ApiSaveResult<ProfileDto>(ApiActionResult.Unreachable));
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("#profile-goal"));

        page.FindAll("button").First(button => button.TextContent.Contains(ProfileRes.BtnSaveProfile)).Click();

        var alert = page.Find(".alert[role=alert]");
        alert.TextContent.ShouldContain(ProfileRes.ErrorUpdatingProfile);
        alert.ClassList.ShouldContain("alert-danger");
        alert.ClassList.ShouldNotContain("alert-info");
    }

    [Fact]
    public void SaveProfile_Exception_ShowsTheFixedMessageNotTheExceptionText()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).ThrowsAsync(new HttpRequestException("down"));
        var page = RenderLoaded();

        ClickButton(page, ProfileRes.BtnSaveProfile);

        var alert = page.Find(".alert[role=alert]").TextContent;
        alert.ShouldContain(ProfileRes.ErrorUpdatingProfile);
        alert.ShouldNotContain("down");
    }

    [Fact]
    public void SaveProfile_RefusedByTheApi_ShowsTheReason()
    {
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(new ApiSaveResult<ProfileDto>(
            ApiActionResult.Refused(HttpStatusCode.BadRequest, ErrorMessagesRes.MemberMinimumAge)));
        var page = RenderLoaded();

        ClickButton(page, ProfileRes.BtnSaveProfile);

        page.Find(".alert[role=alert]").TextContent.ShouldContain(ErrorMessagesRes.MemberMinimumAge);
    }

    [Fact]
    public void SaveProfile_SendsTheCorrectedNamesAndBirthDate()
    {
        // P08-5: the names and the date of birth could only be read.
        _profileConsumer.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(Saved(AliceProfile));
        var page = RenderLoaded();

        page.Find("#profile-first-name").Change("Alicia");
        page.Find("#profile-last-name").Change("Jones");
        page.Find("#profile-date-of-birth").Change("1990-05-17");
        ClickButton(page, ProfileRes.BtnSaveProfile);

        _profileConsumer.Received(1).UpdateProfileAsync(Arg.Is<UpdateProfileRequest>(request =>
            request.FirstName == "Alicia" && request.LastName == "Jones" && request.DateOfBirth == new DateOnly(1990, 5, 17)));
    }

    [Fact]
    public void SaveProfile_BlankFirstName_IsRefusedWithoutACall()
    {
        var page = RenderLoaded();

        page.Find("#profile-first-name").Change("  ");
        ClickButton(page, ProfileRes.BtnSaveProfile);

        page.Find(".alert[role=alert]").TextContent.ShouldContain(ErrorMessagesRes.Auth_FirstNameRequired);
        _profileConsumer.DidNotReceiveWithAnyArgs().UpdateProfileAsync(default!);
    }

    [Fact]
    public void ChangePassword_Success_SignsInAgainAndComesBackToTheProfile()
    {
        // P08-2: the change ends the session, so the page said "changed" and the next click signed the member out.
        _profileConsumer.ChangePasswordAsync(Arg.Any<ChangePasswordRequest>()).Returns(ApiActionResult.Success);
        _authService.LoginAsync(Arg.Is<LoginRequestDto>(login => login.Email == "alice@fitedu.local" && login.Password == "NewPassword1!"))
            .Returns(new AuthResponseDto { Success = true, Token = "ticket-1" });
        var page = RenderLoaded();

        SubmitPasswords(page, "NewPassword1!");

        var uri = Services.GetRequiredService<NavigationManager>().Uri;
        uri.ShouldContain("/auth/complete?ticket=ticket-1");
        uri.ShouldContain(Uri.EscapeDataString("/profile?passwordChanged=true"));
    }

    [Fact]
    public void ChangePassword_SignInAgainRefused_GoesToTheLogInPage()
    {
        _profileConsumer.ChangePasswordAsync(Arg.Any<ChangePasswordRequest>()).Returns(ApiActionResult.Success);
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto { Success = false });
        var page = RenderLoaded();

        SubmitPasswords(page, "NewPassword1!");

        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/login?passwordChanged=true");
    }

    [Fact]
    public void BackFromAPasswordChange_ShowsTheSuccessMessage()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/profile?passwordChanged=true");

        var page = RenderLoaded();

        page.WaitForAssertion(() => page.Find(".alert-success").TextContent.ShouldContain(ProfileRes.PasswordChangedSuccess));
        // The address no longer says so: a reload or a language switch must not show the message again.
        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/profile");
    }

    [Fact]
    public void BackFromAPasswordChange_SlowProfile_StillShowsTheSuccessMessage()
    {
        var profile = new TaskCompletionSource<ProfileDto?>();
        _profileConsumer.GetProfileAsync().Returns(profile.Task);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/profile?passwordChanged=true");
        var page = Render<Profile>();

        profile.SetResult(AliceProfile);

        page.WaitForAssertion(() => page.Find(".alert-success").TextContent.ShouldContain(ProfileRes.PasswordChangedSuccess));
        page.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/profile"));
    }

    [Fact]
    public void ChangePassword_Refused_ShowsTheReasonInsideThePasswordForm()
    {
        _profileConsumer.ChangePasswordAsync(Arg.Any<ChangePasswordRequest>()).Returns(
            ApiActionResult.Refused(HttpStatusCode.BadRequest, ErrorMessagesRes.IdentityPasswordTooCommon));
        var page = RenderLoaded();

        SubmitPasswords(page, "Password123");

        var form = page.Find("#profile-confirm-password").Closest("form")!;
        form.QuerySelector(".alert[role=alert]")!.TextContent.ShouldContain(ErrorMessagesRes.IdentityPasswordTooCommon);
    }

    [Fact]
    public void ChangePassword_WeakPassword_NamesTheRuleWithoutACall()
    {
        var page = RenderLoaded();

        SubmitPasswords(page, "short");

        page.Find(".alert[role=alert]").TextContent.ShouldContain(ErrorMessagesRes.Auth_PasswordComplexity);
        _profileConsumer.DidNotReceiveWithAnyArgs().ChangePasswordAsync(default!);
    }

    private static void ConfirmDelete(IRenderedComponent<Profile> page, string password)
    {
        ClickButton(page, ProfileRes.DeleteAccount);
        page.Find("#profile-delete-password").Change(password);
        page.Find(".modal-footer .btn-danger").Click();
    }

    [Fact]
    public void DeleteAccount_WithoutThePassword_IsRefusedWithoutACall()
    {
        var page = RenderLoaded();

        ConfirmDelete(page, string.Empty);

        page.Find("#profile-delete-error").TextContent.ShouldBe(ProfileRes.DeleteAccountPasswordRequired);
        _profileConsumer.DidNotReceiveWithAnyArgs().DeleteAccountAsync(default!);
    }

    [Fact]
    public void DeleteAccount_WrongPassword_KeepsTheDialogOpenWithTheReason()
    {
        _profileConsumer.DeleteAccountAsync(Arg.Any<DeleteAccountRequest>()).Returns(
            ApiActionResult.Refused(HttpStatusCode.BadRequest, ErrorMessagesRes.CurrentPasswordIncorrect));
        var page = RenderLoaded();

        ConfirmDelete(page, "Wrong1!");

        page.Find("[role=dialog] #profile-delete-error").TextContent.ShouldBe(ErrorMessagesRes.CurrentPasswordIncorrect);
        _authService.DidNotReceive().LogoutAsync();
    }

    [Fact]
    public void DeleteAccount_Success_SendsThePasswordAndLogsOut()
    {
        _profileConsumer.DeleteAccountAsync(Arg.Is<DeleteAccountRequest>(request => request.CurrentPassword == "OldPassword1!"))
            .Returns(ApiActionResult.Success);
        _authService.LogoutAsync().Returns("/auth/signout");
        var page = RenderLoaded();

        ConfirmDelete(page, "OldPassword1!");

        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/auth/signout");
    }

    [Fact]
    public void Impersonating_HidesPasswordDataAndDelete()
    {
        AddAuthorization().SetAuthorized("alice@fitedu.local").SetClaims(new Claim(UserClaimsBuilder.ImpersonatedByClaim, "admin-1"));

        var page = RenderLoaded();

        page.FindAll("#profile-current-password").ShouldBeEmpty();
        page.FindAll("a[href='api/profile/export']").ShouldBeEmpty();
        page.Markup.ShouldNotContain(ProfileRes.DeleteAccountDescription);
    }

    [Fact]
    public void LoadFailure_IsAnnouncedAndTryAgainLoadsTheStatsToo()
    {
        _profileConsumer.GetProfileAsync().Returns((ProfileDto?)null, AliceProfile);
        var page = Render<Profile>();
        page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.ShouldBe(ProfileRes.FailedToLoadProfile));

        ClickButton(page, GlobalRes.TryAgain);

        page.WaitForAssertion(() => page.FindAll(".profile-stats .stat-tile").Count.ShouldBe(3));
    }

    protected override void Dispose(bool disposing)
    {
        _cultureScope.Dispose();
        base.Dispose(disposing);
    }
}
