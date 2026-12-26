using FitEdu.Application.DTOs;

namespace FitEdu.Application.Common;

/// <summary>
/// The one age rule of a member account: at least <see cref="RegisterRequestDto.MinimumSignUpAge"/> years old.
/// Sign-up and the profile page both check it, so an account cannot be moved below the age it was opened with.
/// </summary>
public static class SignUpAge
{
    /// <summary>
    /// True when the date of birth is old enough on <paramref name="today"/> (the members' date, <c>SiteClock.Today</c>).
    /// A date in the future is too young, and comparing dates avoids age arithmetic on a far-future year.
    /// </summary>
    public static bool IsOldEnough(DateOnly dateOfBirth, DateOnly today) =>
        dateOfBirth <= today.AddYears(-RegisterRequestDto.MinimumSignUpAge);
}
