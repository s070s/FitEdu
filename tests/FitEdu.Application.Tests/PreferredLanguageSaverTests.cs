using Microsoft.AspNetCore.Identity;
using NSubstitute;
using FitEdu.Application.Common;
using FitEdu.Domain.Identity;
using FitEdu.TestSupport;
using Shouldly;
using Xunit;

namespace FitEdu.Application.Tests;

public class PreferredLanguageSaverTests
{
    [Fact]
    public async Task FailedSave_LogsTheErrorCodeAndNeverTheEmailInTheDescription()
    {
        // P08-17: Identity descriptions such as "Email 'x' is already taken" put the address in the log.
        var users = IdentityMocks.MockUserManager();
        users.UpdateAsync(Arg.Any<ApplicationUser>()).Returns(IdentityResult.Failed(
            new IdentityError { Code = "DuplicateEmail", Description = "Email 'maria@fitedu.local' is already taken." }));
        var user = new ApplicationUser { Id = "member-1", FirstName = "Maria", LastName = "Papa" };
        var log = new RecordingLogger();

        var saved = await PreferredLanguageSaver.SaveAsync(users, user, UserLanguage.Greek, log);

        saved.ShouldBeFalse();
        var line = log.Warnings.ShouldHaveSingleItem();
        line.ShouldContain("DuplicateEmail");
        line.ShouldNotContain("maria@fitedu.local");
    }
}
