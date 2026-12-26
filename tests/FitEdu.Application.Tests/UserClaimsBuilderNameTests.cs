using System.Security.Claims;
using FitEdu.Application.Common;
using FitEdu.Domain.Identity;
using Shouldly;
using Xunit;

namespace FitEdu.Application.Tests;

public class UserClaimsBuilderNameTests
{
    private static ApplicationUser Member(string firstName) =>
        new() { Id = "member-1", Email = "m@test.com", FirstName = firstName, LastName = "Papa", SecurityStamp = "stamp" };

    private static ClaimsPrincipal SignedInAs(ApplicationUser user) =>
        new(new ClaimsIdentity(UserClaimsBuilder.Build(user, ["Student"], adminBackupId: "admin-1"), "Cookies"));

    [Fact]
    public void WithCurrentName_NameChanged_ReplacesOnlyTheName()
    {
        var renamed = UserClaimsBuilder.WithCurrentName(SignedInAs(Member("Mari")), Member("Maria"));

        renamed.ShouldNotBeNull();
        renamed.Claims.Select(claim => (claim.Type, claim.Value)).ShouldBe(
            SignedInAs(Member("Maria")).Claims.Select(claim => (claim.Type, claim.Value)), ignoreOrder: true);
        renamed.Identity!.IsAuthenticated.ShouldBeTrue();
    }

    [Fact]
    public void WithCurrentName_SameName_ReturnsNull() =>
        UserClaimsBuilder.WithCurrentName(SignedInAs(Member("Maria")), Member("Maria")).ShouldBeNull();
}
