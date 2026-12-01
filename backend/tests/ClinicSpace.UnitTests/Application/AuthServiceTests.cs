using ClinicSpace.Application.Auth;
using ClinicSpace.Application.Common;
using ClinicSpace.Domain.Users;
using ClinicSpace.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicSpace.UnitTests.Application;

public class AuthServiceTests
{
    private readonly InMemoryData _data = new();
    private readonly FakePasswordHasher _hasher = new();

    public AuthServiceTests()
    {
        var user = TestData.Requester();
        user.SetPasswordHash(_hasher.Hash(user, "Password123!"));
        _data.Users.Add(user);
    }

    private AuthService CreateService() => new(_data, _hasher, _data, NullLogger<AuthService>.Instance);

    [Fact]
    public async Task Correct_credentials_return_the_profile_and_email_is_case_insensitive()
    {
        var profile = await CreateService().SignInAsync(new LoginCommand("RILEY.green@example.nhs.uk ", "Password123!"), CancellationToken.None);

        Assert.NotNull(profile);
        Assert.Equal("Riley Green", profile.FullName);
        Assert.Equal(UserRole.Requester, profile.Role);
    }

    [Theory]
    [InlineData("riley.green@example.nhs.uk", "wrong")]
    [InlineData("riley.green@example.nhs.uk", "password123!")]
    [InlineData("nobody@example.nhs.uk", "Password123!")]
    public async Task Bad_credentials_return_null(string email, string password)
    {
        Assert.Null(await CreateService().SignInAsync(new LoginCommand(email, password), CancellationToken.None));
    }

    [Fact]
    public async Task Inactive_users_cannot_sign_in()
    {
        _data.Users[0].Deactivate();

        Assert.Null(await CreateService().SignInAsync(new LoginCommand("riley.green@example.nhs.uk", "Password123!"), CancellationToken.None));
    }

    [Fact]
    public async Task Missing_fields_are_validation_errors()
    {
        var ex = await Assert.ThrowsAsync<RequestValidationException>(() =>
            CreateService().SignInAsync(new LoginCommand("", null), CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("email"));
        Assert.True(ex.Errors.ContainsKey("password"));
    }
}
