using ClinicSpace.Domain.Users;
using ClinicSpace.UnitTests.TestDoubles;

namespace ClinicSpace.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void Email_is_normalised_for_case_insensitive_lookup()
    {
        var user = new User(" Riley Green ", " Riley.Green@Example.NHS.uk ", UserRole.Requester, TestData.Now);

        Assert.Equal("Riley Green", user.FullName);
        Assert.Equal("Riley.Green@Example.NHS.uk", user.Email);
        Assert.Equal("RILEY.GREEN@EXAMPLE.NHS.UK", user.NormalisedEmail);
        Assert.True(user.IsActive);
        Assert.False(user.IsAdministrator);
    }
}
