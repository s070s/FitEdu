using System.Globalization;
using Bunit;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.Shared.Resources.Messages;
using FitEdu.TestSupport;
using FitEdu.Web.Pages;
using FitEdu.Web.Services;
using FitEdu.Web.Shared.Components.Data;
using FitEdu.Web.Shared.Components.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// The auth pages (shared AuthCard frame, the register training level and goal), the legal pages,
/// the site footer and the admin table wrapper. Keeps the selectors the e2e suite relies on.
/// </summary>
public class AuthAndSiteChromeTests : BunitContext
{
    // The tests switch culture; Dispose puts the runner's cultures back.
    private readonly CultureScope _cultureScope = new();

    private const string ValidPassword = "Password1";
    private const string PasswordWithSpaces = " Password1 ";
    private const string RegisterEmail = "maria@fitedu.local";

    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly IWebHostEnvironment _environment = Substitute.For<IWebHostEnvironment>();
    private readonly LocalizedIdentityErrorDescriber _errorDescriber = new();

    public AuthAndSiteChromeTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("en");
        CultureInfo.CurrentUICulture = new CultureInfo("en");

        _environment.EnvironmentName.Returns("Production");

        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()); // _Imports.razor injects it everywhere
        Services.AddSingleton(_authService);
        Services.AddSingleton(_environment);
        // Register scrolls its result into view after a submit.
        JSInterop.SetupVoid("inputInterop.scrollIntoView", _ => true);
    }

    // ---- Login / Register ---------------------------------------------------------------------

    [Fact]
    public void Login_AfterAPasswordChangeThatCouldNotSignIn_SaysThePasswordChanged()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/login?passwordChanged=true");

        var page = Render<Login>();

        page.Find("[role=status]").TextContent.ShouldContain(ProfileRes.PasswordChangedLogIn);
    }

    [Fact]
    public void Login_RendersTheAuthCardWithTheE2eSelectors()
    {
        var page = Render<Login>();

        page.Find(".auth-card h1").TextContent.ShouldBe(GlobalRes.Label_Login);
        page.FindAll("#email").Count.ShouldBe(1);
        page.FindAll("#password").Count.ShouldBe(1);
        page.FindAll("button[type=submit]").Count.ShouldBe(1);
        page.Find(".auth-card__footer a").GetAttribute("href").ShouldBe("/register");
    }

    [Theory]
    [InlineData("/courses/42", "%2Fcourses%2F42")]
    [InlineData(null, "%2F")]
    [InlineData("https://evil.example/", "%2F")]
    [InlineData("//evil.example/", "%2F")]
    public void Login_Success_ReturnsOnlyToALocalPath(string? returnUrl, string expectedReturnUrl)
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto { Success = true, Token = "ticket" });
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(returnUrl is null ? "/login" : "/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        var page = Render<Login>();

        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();

        navigation.Uri.ShouldEndWith("/auth/complete?ticket=ticket&returnUrl=" + expectedReturnUrl);
    }

    [Fact]
    public void Login_SendsThePasswordExactlyAsTyped()
    {
        // Only the email is trimmed: a password with a space at an end must reach the check as it was set.
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto { Success = true, Token = "ticket" });
        var page = Render<Login>();

        page.Find("#email").Change(" alice@fitedu.local ");
        page.Find("#password").Change(PasswordWithSpaces);
        page.Find("form").Submit();

        _authService.Received(1).LoginAsync(Arg.Is<LoginRequestDto>(request =>
            request.Email == "alice@fitedu.local" && request.Password == PasswordWithSpaces));
    }

    [Fact]
    public void Login_FormKeepsAutocomplete()
    {
        // autocomplete="off" on the form stops a password manager from filling the saved sign-in.
        var page = Render<Login>();

        page.Find("form").HasAttribute("autocomplete").ShouldBeFalse();
        page.Find("#email").GetAttribute("autocomplete").ShouldBe("username");
        page.Find("#password").GetAttribute("autocomplete").ShouldBe("current-password");
    }

    [Fact]
    public void Login_WrongPassword_ErrorSitsInAnAlertRegion()
    {
        // A screen reader announces text that appears in a region that was already on the page.
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto
        {
            Success = false,
            Message = ErrorMessagesRes.InvalidCredentials,
            Failure = AuthFailure.InvalidCredentials
        });
        var page = Render<Login>();
        page.Find("[role=alert]").TextContent.Trim().ShouldBeEmpty();

        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();

        page.Find("[role=alert] .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.InvalidCredentials);
    }

    [Fact]
    public void Login_UnconfirmedFailure_ShowsTheHintWhateverTheServerText()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto
        {
            Success = false,
            Message = "Some other wording of the same refusal.",
            Failure = AuthFailure.EmailNotConfirmed
        });
        var page = Render<Login>();

        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();

        page.Find(".alert-warning").TextContent.ShouldContain(ErrorMessagesRes.EmailNotConfirmedHint);
        page.FindAll(".alert-danger").ShouldBeEmpty();
    }

    [Fact]
    public void Login_SameTextWithoutTheFailure_IsNotTakenForUnconfirmed()
    {
        // The page reads the reason, not the wording: the same text under another reason is an ordinary error.
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto
        {
            Success = false,
            Message = ErrorMessagesRes.EmailNotConfirmedError,
            Failure = AuthFailure.InvalidCredentials
        });
        var page = Render<Login>();

        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();

        page.FindAll(".alert-warning").ShouldBeEmpty();
        page.Find(".alert-danger").TextContent.ShouldContain(ErrorMessagesRes.EmailNotConfirmedError);
    }

    [Fact]
    public void Login_RightPasswordUnconfirmed_ShowsTheHintOnly()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        var page = Render<Login>();

        SubmitLogin(page);

        page.Find(".alert-warning").TextContent.ShouldContain(ErrorMessagesRes.EmailNotConfirmedHint);
        page.FindAll(".alert-danger").ShouldBeEmpty(); // not also the generic "could not log in" error
    }

    [Fact]
    public void Login_WrongPassword_OffersNoResendButton()
    {
        // Only a right password on an unconfirmed account is told "not confirmed", so only then is there a button.
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(new AuthResponseDto
        {
            Success = false,
            Message = ErrorMessagesRes.InvalidCredentials,
            Failure = AuthFailure.InvalidCredentials
        });
        var page = Render<Login>();

        SubmitLogin(page);

        page.FindAll("button").Select(button => button.TextContent.Trim()).ShouldNotContain(GlobalRes.Label_ResendConfirmation);
    }

    [Fact]
    public void Login_UnconfirmedAccount_ResendCallsTheService()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        _authService.ResendConfirmationAsync(Arg.Any<string>())
            .Returns(new AuthResponseDto { Success = true, Message = SuccessMessagesRes.ConfirmationEmailResent });
        var page = Render<Login>();
        SubmitLogin(page);

        var button = page.Find(".alert-warning button");
        button.TextContent.Trim().ShouldBe(GlobalRes.Label_ResendConfirmation);
        button.GetAttribute("type").ShouldBe("button"); // it must not submit the sign-in form
        button.Click();

        page.WaitForAssertion(() => _ = _authService.Received(1).ResendConfirmationAsync("alice@fitedu.local"));
        page.Find("[role=status] .alert-success").TextContent.ShouldContain(SuccessMessagesRes.ConfirmationEmailResent);
        _ = _authService.Received(1).LoginAsync(Arg.Any<LoginRequestDto>());
    }

    [Fact]
    public void Login_UnconfirmedAccount_ResendUsesTheEmailThatWasRefused()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        _authService.ResendConfirmationAsync(Arg.Any<string>()).Returns(new AuthResponseDto { Success = true });
        var page = Render<Login>();
        SubmitLogin(page);

        page.Find("#email").Change("someone.else@fitedu.local"); // edited after the refusal, before the click
        page.Find(".alert-warning button").Click();

        page.WaitForAssertion(() => _ = _authService.Received(1).ResendConfirmationAsync("alice@fitedu.local"));
    }

    [Fact]
    public void Login_ResendOverTheLimit_ShowsTheTooManyAttemptsMessage()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        _authService.ResendConfirmationAsync(Arg.Any<string>())
            .Returns(new AuthResponseDto { Success = false, Message = ErrorMessagesRes.TooManyAttempts, Failure = AuthFailure.TooManyAttempts });
        var page = Render<Login>();
        SubmitLogin(page);

        page.Find(".alert-warning button").Click();

        page.WaitForAssertion(() => page.Find("[role=alert] .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.TooManyAttempts));
        page.FindAll("[role=status] .alert-success").ShouldBeEmpty();
    }

    [Fact]
    public void Login_ResendThrows_ShowsTryAgain()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        _authService.ResendConfirmationAsync(Arg.Any<string>()).Returns<AuthResponseDto>(_ => throw new InvalidOperationException("boom"));
        var page = Render<Login>();
        SubmitLogin(page);

        page.Find(".alert-warning button").Click();

        page.WaitForAssertion(() => page.Find("[role=alert] .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.UnexpectedErrorTryAgain));
    }

    [Fact]
    public void Login_UnconfirmedAccount_HintSitsInAStatusRegion()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        var page = Render<Login>();
        page.Find("[role=status]").TextContent.Trim().ShouldBeEmpty();

        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();

        page.Find("[role=status] .alert-warning").TextContent.ShouldContain(ErrorMessagesRes.EmailNotConfirmedHint);
    }

    [Fact]
    public void Login_WithReturnUrl_TheRegisterLinkKeepsIt()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/login?returnUrl=%2Fcourses%2F42");

        var page = Render<Login>();

        page.Find(".auth-card__footer a").GetAttribute("href").ShouldBe("/register?returnUrl=%2Fcourses%2F42");
    }

    [Fact]
    public void Register_WithReturnUrl_TheLoginLinksComeBackToIt()
    {
        // A guest who signs up from a programme page lands on that programme after logging in.
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = true });
        Services.GetRequiredService<NavigationManager>().NavigateTo("/register?returnUrl=%2Fcourses%2F42");
        var page = Render<Register>();

        page.Find(".auth-card__footer a").GetAttribute("href").ShouldBe("/login?returnUrl=%2Fcourses%2F42");
        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.Find(".register-success__login").GetAttribute("href").ShouldBe("/login?returnUrl=%2Fcourses%2F42");
    }

    [Fact]
    public void Register_ReturnUrlToAnotherSite_LinksToThePlainLogin()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/register?returnUrl=%2F%2Fevil.example%2F");

        var page = Render<Register>();

        page.Find(".auth-card__footer a").GetAttribute("href").ShouldBe("/login");
    }

    [Theory]
    [InlineData("/courses/42", "/courses/42")]
    [InlineData("/", "/")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("courses", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData(@"/\evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    public void Login_LocalReturnPath_KeepsOnlyLocalPaths(string? returnUrl, string expected)
    {
        Login.LocalReturnPath(returnUrl).ShouldBe(expected);
    }

    [Fact]
    public void Register_OffersTrainingLevelsAndAnOptionalGoal()
    {
        var page = Render<Register>();

        page.FindAll("#status option").Count.ShouldBe(4);
        var goalOptions = page.FindAll("#goal option");
        goalOptions.Count.ShouldBe(Enum.GetValues<FitnessGoal>().Length + 1);
        goalOptions[0].GetAttribute("value").ShouldBe(string.Empty);
        goalOptions[0].TextContent.ShouldBe(GlobalRes.GoalNotSureYet);
        page.Find("label[for=goal]").TextContent.ShouldBe(GlobalRes.Label_Info_Goal);
    }

    [Fact]
    public void Register_KeepsTheConsentLinksTheE2eSuiteChecks()
    {
        var page = Render<Register>();

        page.FindAll(".form-check .form-text a[href=\"/privacy\"]").Count.ShouldBe(1);
        page.FindAll(".form-check .form-text a[href=\"/terms\"]").Count.ShouldBe(1);
        page.FindAll("button[type=submit]").Count.ShouldBe(1);
    }

    [Fact]
    public void Register_Submit_SendsTheChosenLevelAndGoal()
    {
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = true });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("#status").Change(nameof(UserStatus.Advanced));
        page.Find("#goal").Change(nameof(FitnessGoal.Endurance));
        page.Find("form").Submit();

        _authService.Received(1).RegisterAsync(Arg.Is<RegisterRequestDto>(request =>
            request.Status == UserStatus.Advanced && request.Goal == FitnessGoal.Endurance));
    }

    [Fact]
    public void Register_SubmitWithoutGoal_SendsNoGoal()
    {
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = true });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        _authService.Received(1).RegisterAsync(Arg.Is<RegisterRequestDto>(request => request.Goal == null));
    }

    [Fact]
    public void Register_SendsThePasswordExactlyAsTyped()
    {
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = true });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("#password").Change(PasswordWithSpaces);
        page.Find("#confirmPassword").Change(PasswordWithSpaces);
        page.Find("form").Submit();

        _authService.Received(1).RegisterAsync(Arg.Is<RegisterRequestDto>(request =>
            request.Password == PasswordWithSpaces && request.ConfirmPassword == PasswordWithSpaces));
    }

    [Fact]
    public void Register_Success_ReplacesTheFormWithTheResultAndALoginLink()
    {
        // On a phone the alert above a long form was out of sight; the result now takes the form's place.
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = true });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.FindAll("form").ShouldBeEmpty();
        page.Find(".register-success .alert-success").TextContent.ShouldContain(SuccessMessagesRes.RegistrationSuccess);
        page.Find(".register-success__login").GetAttribute("href").ShouldBe("/login");
        JSInterop.VerifyInvoke("inputInterop.scrollIntoView");
    }

    [Fact]
    public void Register_InDevelopment_ShowsTheTranslatedResultNotTheServerMessage()
    {
        _environment.EnvironmentName.Returns("Development");
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(
            new AuthResponseDto { Success = true, Message = "Raw server message" });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        var result = page.Find(".register-success .alert-success").TextContent;
        result.ShouldContain(SuccessMessagesRes.RegistrationSuccess);
        result.ShouldNotContain("Raw server message");
    }

    [Fact]
    public void Register_ServerError_ShowsAnAlertRightAboveTheSubmitButton()
    {
        var emailTaken = _errorDescriber.DuplicateEmail(RegisterEmail).Description;
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(
            new AuthResponseDto { Success = false, Message = "failed", Errors = [emailTaken], Failure = AuthFailure.EmailTaken });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        var feedback = page.Find("form .register-errors");
        feedback.GetAttribute("role").ShouldBe("alert");
        feedback.TextContent.ShouldContain(ErrorMessagesRes.EmailTakenError);
        feedback.TextContent.ShouldNotContain(emailTaken);
        feedback.NextElementSibling!.GetAttribute("type").ShouldBe("submit");
        // The phone user tapped at the bottom edge, so the alert is scrolled into view.
        JSInterop.VerifyInvoke("inputInterop.scrollIntoView");
    }

    [Fact]
    public void Register_ServiceThrows_ShowsTryAgainAndKeepsTheForm()
    {
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns<AuthResponseDto>(_ => throw new InvalidOperationException("boom"));
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.Find("form .register-errors .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.UnexpectedErrorTryAgain);
        page.Find("#firstName").GetAttribute("value").ShouldBe("Maria");
        page.Find("button[type=submit]").HasAttribute("disabled").ShouldBeFalse();
        JSInterop.VerifyInvoke("inputInterop.scrollIntoView");
    }

    [Fact]
    public void Register_DateOfBirth_StartsEmpty()
    {
        // A pre-filled date was kept by most visitors, so it was not their real age.
        var page = Render<Register>();

        (page.Find("#dob").GetAttribute("value") ?? string.Empty).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("en")]
    [InlineData("el-GR")]
    public void Register_WithoutDateOfBirth_ShowsTheTranslatedRequiredMessageAndSendsNothing(string culture)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("#dob").Change(string.Empty);
        page.Find("form").Submit();

        page.Find("#dob ~ .validation-message").TextContent.ShouldBe(ErrorMessagesRes.Auth_DateOfBirthRequired);
        _ = _authService.DidNotReceiveWithAnyArgs().RegisterAsync(default!);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("el-GR")]
    public void Register_UnderFifteen_ShowsTheTranslatedMinimumAgeMessageAndKeepsTheForm(string culture)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto
        {
            Success = false,
            Message = ErrorMessagesRes.SignUpMinimumAge,
            Failure = AuthFailure.UnderMinimumAge
        });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.Find("form .register-errors .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.SignUpMinimumAge);
        page.Find("#dob").GetAttribute("value").ShouldBe("1998-04-12");
    }

    [Fact]
    public void Register_EmailTakenFailure_ShowsTheShortMessageWhateverTheServerText()
    {
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(
            new AuthResponseDto { Success = false, Errors = ["Some other wording of the same refusal."], Failure = AuthFailure.EmailTaken });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        var feedback = page.Find("form .register-errors").TextContent;
        feedback.ShouldContain(ErrorMessagesRes.EmailTakenError);
        feedback.ShouldNotContain("Some other wording");
    }

    [Fact]
    public void Register_TakenEmailContainingUsername_ShowsEmailTaken()
    {
        // An email such as username@… makes Identity's "already taken" text contain "username"; it must not be hidden.
        const string email = "username@fitedu.local";
        var emailTaken = _errorDescriber.DuplicateEmail(email).Description;
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(
            new AuthResponseDto { Success = false, Errors = [emailTaken], Failure = AuthFailure.EmailTaken });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("#email").Change(email);
        page.Find("form").Submit();

        page.Find("form .register-errors").TextContent.ShouldContain(ErrorMessagesRes.EmailTakenError);
    }

    [Fact]
    public void Register_ErrorMentioningUsername_IsShown()
    {
        // Regression guard: an error that merely names the username must not be filtered out.
        const string usernameError = "Username 'bad name' is invalid.";
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(
            new AuthResponseDto { Success = false, Errors = [usernameError] });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.Find("form .register-errors").TextContent.ShouldContain(usernameError);
    }

    [Fact]
    public void Register_RefusalWithNothingToShow_ShowsTheGenericMessage()
    {
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = false });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.Find("form .register-errors .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.RegistrationFailedGeneric);
    }

    [Fact]
    public void Register_EmailTakenInGreek_ShowsTheShortGreekMessage()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("el-GR");
        var emailTaken = _errorDescriber.DuplicateEmail(RegisterEmail).Description;
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(
            new AuthResponseDto { Success = false, Errors = [emailTaken], Failure = AuthFailure.EmailTaken });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        var feedback = page.Find("form .register-errors").TextContent;
        feedback.ShouldContain("Αυτό το email είναι ήδη καταχωρισμένο. Χρησιμοποίησε άλλο email ή συνδέσου.");
        feedback.ShouldNotContain(emailTaken);
    }

    [Fact]
    public void Register_InDevelopment_OffersNoDevConfirmButton()
    {
        _environment.EnvironmentName.Returns("Development");
        _authService.RegisterAsync(Arg.Any<RegisterRequestDto>()).Returns(new AuthResponseDto { Success = true });
        var page = Render<Register>();

        FillRequiredRegisterFields(page);
        page.Find("form").Submit();

        page.FindAll(".register-success .btn-warning").ShouldBeEmpty();
        page.FindAll("button").ShouldBeEmpty();
    }

    [Fact]
    public void Login_InDevelopment_UnconfirmedAccount_OffersNoDevConfirmButton()
    {
        _environment.EnvironmentName.Returns("Development");
        _authService.LoginAsync(Arg.Any<LoginRequestDto>()).Returns(UnconfirmedRefusal());
        var page = Render<Login>();

        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();

        page.Find(".alert-warning").TextContent.ShouldContain(ErrorMessagesRes.EmailNotConfirmedHint);
        page.FindAll(".btn-warning").ShouldBeEmpty();
    }

    [Fact]
    public void ForgotPassword_InDevelopment_OffersNoDevResetForm()
    {
        _environment.EnvironmentName.Returns("Development");
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>()).Returns(new AuthResponseDto { Success = true, Message = "sent" });
        var page = Render<ForgotPassword>();

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        page.Find(".alert-success").TextContent.ShouldContain("sent");
        page.FindAll(".btn-warning").ShouldBeEmpty();
        page.FindAll("input[type=password]").ShouldBeEmpty();
    }

    [Fact]
    public void ForgotPassword_OutsideDevelopment_HidesTheDirectReset()
    {
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>()).Returns(new AuthResponseDto { Success = true, Message = "sent" });
        var page = Render<ForgotPassword>();

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        page.Find(".alert-success").TextContent.ShouldContain("sent");
        page.FindAll(".alert-success input[type=password]").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("en", "not-an-email", nameof(ErrorMessagesRes.Auth_EmailInvalid))]
    [InlineData("el-GR", "not-an-email", nameof(ErrorMessagesRes.Auth_EmailInvalid))]
    [InlineData("en", "", nameof(ErrorMessagesRes.Auth_EmailRequired))]
    [InlineData("el-GR", "", nameof(ErrorMessagesRes.Auth_EmailRequired))]
    public void ForgotPassword_InvalidEmail_ShowsTranslatedMessageSendsNothing(string culture, string typed, string messageKey)
    {
        // The browser's own validation message is not in the page's language, so the page validates itself.
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        var expected = (string)typeof(ErrorMessagesRes).GetProperty(messageKey)!.GetValue(null)!;
        var page = Render<ForgotPassword>();

        page.Find("#email").Change(typed);
        page.Find("form").Submit();

        page.Find("#email ~ .validation-message").TextContent.ShouldBe(expected);
        _ = _authService.DidNotReceiveWithAnyArgs().ForgotPasswordAsync(default!);
    }

    [Fact]
    public void ForgotPassword_EmailField_HasNoBrowserValidationAndAnEmailKeyboard()
    {
        var page = Render<ForgotPassword>();

        var email = page.Find("#email");
        email.GetAttribute("type").ShouldNotBe("email"); // type=email would show the browser's English bubble
        email.HasAttribute("required").ShouldBeFalse();
        email.GetAttribute("inputmode").ShouldBe("email");
        email.GetAttribute("autocomplete").ShouldBe("email");
    }

    [Fact]
    public void ForgotPassword_ServiceThrows_ShowsTryAgain()
    {
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>()).Returns<AuthResponseDto>(_ => throw new InvalidOperationException("boom"));
        var page = Render<ForgotPassword>();

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        page.Find("[role=alert] .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.UnexpectedErrorTryAgain);
        page.FindAll("form").Count.ShouldBe(1);
        page.Find("button[type=submit]").HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact]
    public void ForgotPassword_SuccessSitsInAStatusRegion()
    {
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>()).Returns(new AuthResponseDto { Success = true, Message = "sent" });
        var page = Render<ForgotPassword>();
        page.Find("[role=status]").TextContent.Trim().ShouldBeEmpty();

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        page.Find("[role=status] .alert-success").TextContent.ShouldContain("sent");
    }

    [Fact]
    public void ForgotPassword_Success_FocusesTheResult()
    {
        // The button the member pressed is removed with the form, so focus would fall back to the page top.
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>()).Returns(new AuthResponseDto { Success = true, Message = "sent" });
        var page = Render<ForgotPassword>();

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        JSInterop.VerifyInvoke("inputInterop.scrollIntoView");
        page.Find(".alert-success").GetAttribute("tabindex").ShouldBe("-1");
    }

    [Fact]
    public void ForgotPassword_Failure_SitsInAnAlertRegionAndKeepsTheForm()
    {
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>())
            .Returns(new AuthResponseDto { Success = false, Message = ErrorMessagesRes.TooManyAttempts, Failure = AuthFailure.TooManyAttempts });
        var page = Render<ForgotPassword>();
        page.Find("[role=alert]").TextContent.Trim().ShouldBeEmpty();

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        page.Find("[role=alert] .alert-danger").TextContent.ShouldContain(ErrorMessagesRes.TooManyAttempts);
        page.FindAll("form").Count.ShouldBe(1);
    }

    [Fact]
    public void ForgotPassword_AfterTheLinkIsSent_DropsTheFormInstructions()
    {
        _authService.ForgotPasswordAsync(Arg.Any<ForgotPasswordRequestDto>()).Returns(new AuthResponseDto { Success = true, Message = "sent" });
        var page = Render<ForgotPassword>();
        page.Find(".auth-card__subtitle").TextContent.ShouldBe(GlobalRes.ForgotPasswordInstructions);

        page.Find("#email").Change("member@fitedu.local");
        page.Find("form").Submit();

        page.FindAll(".auth-card__subtitle").ShouldBeEmpty();
    }

    // ---- Legal pages --------------------------------------------------------------------------

    [Fact]
    public void Privacy_RendersNumberedSectionsAndLinksTheTerms()
    {
        var page = Render<Privacy>();

        page.Find(".legal-content h1").TextContent.ShouldBe(LegalRes.PrivacyTitle);
        page.FindAll(".legal-sections > li h2").Count.ShouldBe(7);
        page.Find(".legal-footer a").GetAttribute("href").ShouldBe("/terms");
    }

    [Fact]
    public void Terms_RendersNumberedSectionsAndLinksThePrivacyPolicy()
    {
        var page = Render<Terms>();

        page.Find(".legal-content h1").TextContent.ShouldBe(LegalRes.TermsTitle);
        page.FindAll(".legal-sections > li h2").Count.ShouldBe(7);
        page.Find(".legal-footer a").GetAttribute("href").ShouldBe("/privacy");
    }

    // ---- Footer and admin tables --------------------------------------------------------------

    [Fact]
    public void SiteFooter_ListsExploreAndLegalLinksWithIconFonts()
    {
        var footer = Render<SiteFooter>();

        var hrefs = footer.FindAll(".site-footer__links a").Select(link => link.GetAttribute("href")).ToList();
        hrefs.ShouldBe(["/courses", "/exercises", "/paths", "/pricing", "/blog", "/privacy", "/terms"]);
        footer.FindAll(".social-link .bi").Count.ShouldBe(2);
        footer.FindAll("svg:not(.brand-mark)").ShouldBeEmpty();
    }

    [Fact]
    public void ScrollableTable_PassesTheHeightAsAVariableAndNamesTheTable()
    {
        var table = Render<ScrollableTable<string>>(parameters => parameters
            .Add(component => component.Items, ["one", "two"])
            .Add(component => component.HeaderRow, "<tr><th>Name</th></tr>")
            .Add(component => component.RowTemplate, item => $"<tr><td data-label=\"Name\">{item}</td></tr>")
            .Add(component => component.MaxHeight, "50vh")
            .Add(component => component.Caption, "Users"));

        var wrapper = table.Find(".table-responsive");
        var style = wrapper.GetAttribute("style") ?? string.Empty;
        style.ShouldContain("--table-max-height:50vh");
        style.ShouldNotContain("overflow");
        table.FindAll("tbody tr").Count.ShouldBe(2);
        table.Find("caption.visually-hidden").TextContent.ShouldBe("Users"); // the table's accessible name
    }

    private static void SubmitLogin(IRenderedComponent<Login> page)
    {
        page.Find("#email").Change("alice@fitedu.local");
        page.Find("#password").Change(ValidPassword);
        page.Find("form").Submit();
    }

    // What the service answers for the right password on an account whose email is not confirmed yet.
    private static AuthResponseDto UnconfirmedRefusal() => new()
    {
        Success = false,
        Message = ErrorMessagesRes.EmailNotConfirmedError,
        Failure = AuthFailure.EmailNotConfirmed
    };

    private static void FillRequiredRegisterFields(IRenderedComponent<Register> page)
    {
        page.Find("#firstName").Change("Maria");
        page.Find("#lastName").Change("Papadopoulou");
        page.Find("#email").Change(RegisterEmail);
        page.Find("#dob").Change("1998-04-12");
        page.Find("#password").Change(ValidPassword);
        page.Find("#confirmPassword").Change(ValidPassword);
        page.Find("#gdprConsent").Change(true);
    }

    protected override void Dispose(bool disposing)
    {
        _cultureScope.Dispose();
        base.Dispose(disposing);
    }
}
