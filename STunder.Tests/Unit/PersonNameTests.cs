using STunder.Server;

namespace STunder.Tests.Unit;

public class PersonNameTests
{
    [Theory]
    [InlineData(null, "", "", null)]
    [InlineData("", "", "", null)]
    [InlineData("   ", "", "", null)]
    [InlineData("Иванов", "Иванов", "", null)]
    [InlineData("Иванов Иван", "Иванов", "Иван", null)]
    [InlineData("Иванов Иван Иванович", "Иванов", "Иван", "Иванович")]
    [InlineData("  Иванов   Иван   Иванович  ", "Иванов", "Иван", "Иванович")]
    [InlineData("Иванов Иван Иванович Петрович", "Иванов", "Иван", "Иванович Петрович")]
    public void SplitFullName_ReturnsExpectedParts(
        string? fullName, string expectedLast, string expectedFirst, string? expectedMiddle)
    {
        var (lastName, firstName, middleName) = PersonName.SplitFullName(fullName);

        Assert.Equal(expectedLast, lastName);
        Assert.Equal(expectedFirst, firstName);
        Assert.Equal(expectedMiddle, middleName);
    }
}