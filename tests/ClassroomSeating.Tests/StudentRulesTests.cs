using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class StudentRulesTests
{
    [Theory]
    [InlineData("Lina")]
    [InlineData("Mary-Jane O'Neil")]
    [InlineData("  Ali  ")]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcd")]
    public void ValidateName_ValidNames_ReturnNull(string name)
    {
        Assert.Null(StudentRules.ValidateName(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ali2")]
    [InlineData("Ali_Omar")]
    [InlineData("--''")]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcde")]
    [InlineData("علي")] // Arabic letters
    public void ValidateName_InvalidNames_ReturnError(string name)
    {
        Assert.NotNull(StudentRules.ValidateName(name));
    }
}
