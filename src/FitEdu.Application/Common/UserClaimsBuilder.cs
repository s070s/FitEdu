using System.Security.Claims;
using FitEdu.Domain.Identity;

namespace FitEdu.Application.Common;

/// <summary>
/// Single source of truth for the claim set derived from a signed-in <see cref="ApplicationUser"/>.
/// Used both by <c>TokenService</c> (JWT access tokens) and the <c>/auth/complete</c> minimal
/// endpoint (cookie principal for the Blazor circuit) so a new claim is added once instead of
/// drifting across mint sites. <see cref="ClaimTypes"/> values are used throughout — they read
/// back correctly whether attached directly to a cookie principal or round-tripped through a JWT
/// (the default <c>JwtSecurityTokenHandler</c> inbound map only rewrites short registered names
/// like "sub"/"email", leaving already-long claim types like these untouched).
/// </summary>
public static class UserClaimsBuilder
{
    /// <summary>Claim carrying the admin's id while that admin impersonates this user.</summary>
    public const string ImpersonatedByClaim = "impersonatedBy";

    private const string FirstNameClaim = "firstName";

    private const string LastNameClaim = "lastName";

    /// <summary>
    /// Claim carrying the user's security stamp at sign-in; the cookie and bearer-token checks compare it
    /// with the stored stamp, so a password reset or forced sign-out ends the session.
    /// </summary>
    public const string SecurityStampClaim = "securityStamp";

    // The user's status, enabled flag and plan tier are not claims: nothing read them, and the cookie and
    // bearer-token checks look the user up on each request, so a stale copy in the token could only mislead.
    public static List<Claim> Build(
        ApplicationUser user,
        IEnumerable<string> roles,
        string? adminBackupId = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email!),
            new(FirstNameClaim, user.FirstName),
            new(LastNameClaim, user.LastName),
            new(SecurityStampClaim, user.SecurityStamp ?? string.Empty)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (!string.IsNullOrEmpty(adminBackupId))
            claims.Add(new Claim(ImpersonatedByClaim, adminBackupId));

        return claims;
    }

    /// <summary>
    /// The principal with the account's present first and last name, or null when it already carries them.
    /// Every other claim stays as it was at sign-in.
    /// </summary>
    public static ClaimsPrincipal? WithCurrentName(ClaimsPrincipal principal, ApplicationUser user)
    {
        if (principal.FindFirstValue(FirstNameClaim) == user.FirstName && principal.FindFirstValue(LastNameClaim) == user.LastName)
            return null;

        var renamed = principal.Clone();
        if (renamed.Identity is not ClaimsIdentity identity)
            return null;

        foreach (var claim in identity.FindAll(claim => claim.Type is FirstNameClaim or LastNameClaim).ToList())
            identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(FirstNameClaim, user.FirstName));
        identity.AddClaim(new Claim(LastNameClaim, user.LastName));
        return renamed;
    }
}
