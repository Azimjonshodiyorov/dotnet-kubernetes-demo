using Demo.Domain;
using Xunit;

namespace Demo.UnitTests;

public sealed class SchoolTests
{
    [Fact]
    public void Create_TrimsName()
    {
        var school = School.Create(" School ", "Tashkent");

        Assert.Equal("School", school.Name);
    }

    [Fact]
    public void Create_RejectsEmptyName()
    {
        Assert.Throws<ArgumentException>(() => School.Create("", "Tashkent"));
    }
}
