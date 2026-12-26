using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Identity;
using FitEdu.TestSupport;
using Shouldly;
using Xunit;

namespace FitEdu.Application.Tests;

public class ProfilePasswordTests
{
    private const string UserId = "member-1";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangePassword_ClosesTheLiveConnections_OnlyWhenThePasswordChanged(bool rightPassword)
    {
        await using var db = DbContextFactory.CreateSqlite();
        var user = new ApplicationUser { Id = UserId, FirstName = "Maria", LastName = "Papa" };
        var users = IdentityMocks.MockUserManager();
        users.FindByIdAsync(UserId).Returns(user);
        users.CheckPasswordAsync(user, "Old-Pass-1!").Returns(rightPassword);
        users.ChangePasswordAsync(user, "Old-Pass-1!", "New-Pass-1!").Returns(IdentityResult.Success);
        var closer = Substitute.For<ILiveConnectionCloser>();
        var service = new ProfileService(
            users, Substitute.For<IFileStorage>(), db, closer, NullLogger<ProfileService>.Instance, TimeProvider.System);

        var result = await service.ChangePasswordAsync(UserId, new ChangePasswordRequest("Old-Pass-1!", "New-Pass-1!"));

        result.IsSuccess.ShouldBe(rightPassword);
        closer.Received(rightPassword ? 1 : 0).CloseAll(UserId);
    }
}
