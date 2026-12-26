using Microsoft.AspNetCore.Identity;
using FitEdu.Domain.Identity;

namespace FitEdu.Application.Common;

/// <summary>What <see cref="AccountPasswordCheck"/> found.</summary>
public enum AccountPasswordOutcome
{
    WrongPassword,
    RightPassword,
    LockedOut
}

/// <summary>
/// A password check outside the sign-in manager: for an account whose email is not confirmed (the sign-in
/// manager refuses it before it looks at the password, so its lockout never counts) and for a signed-in
/// member who confirms their current password. It does the same lockout steps as <c>CheckPasswordSignInAsync(lockoutOnFailure: true)</c> for a confirmed account:
/// a locked-out account is refused before the password is checked, a wrong password counts as a
/// failed attempt (so guessing here ends in a lockout too), and a right password
/// resets the count.
/// </summary>
public static class AccountPasswordCheck
{
    public static async Task<AccountPasswordOutcome> RunAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string password)
    {
        if (await userManager.IsLockedOutAsync(user))
            return AccountPasswordOutcome.LockedOut;

        var passwordIsRight = await userManager.CheckPasswordAsync(user, password);
        var lockoutApplies = userManager.SupportsUserLockout && await userManager.GetLockoutEnabledAsync(user);

        if (passwordIsRight)
        {
            // Like the sign-in manager for a confirmed account: a right password clears the earlier wrong guesses.
            if (lockoutApplies)
                await userManager.ResetAccessFailedCountAsync(user);
            return AccountPasswordOutcome.RightPassword;
        }

        if (!lockoutApplies)
            return AccountPasswordOutcome.WrongPassword;

        await userManager.AccessFailedAsync(user);
        return await userManager.IsLockedOutAsync(user)
            ? AccountPasswordOutcome.LockedOut
            : AccountPasswordOutcome.WrongPassword;
    }
}
