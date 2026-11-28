using ClassroomSeating.App;
using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class ConsoleMenuTests
{
    private static (ConsoleMenu Menu, string Output) Run(params string[] lines)
    {
        using var input = new StringReader(string.Join("\n", lines) + "\n");
        using var output = new StringWriter();
        var menu = new ConsoleMenu(input, output);
        menu.Run();
        return (menu, SeatingFormatterTests.Normalize(output.ToString()));
    }

    [Fact]
    public void Exit_StopsTheMenu()
    {
        (ConsoleMenu menu, string output) = Run("0");

        Assert.EndsWith("Goodbye.\n", output, StringComparison.Ordinal);
        Assert.Equal(4, menu.Classroom.Rows);
        Assert.Equal(4, menu.Classroom.Columns);
        Assert.Empty(menu.Classroom.Students);
    }

    [Fact]
    public void EndOfInput_StopsWithoutCrashing()
    {
        (_, string output) = Run("2", "5");

        Assert.EndsWith("Input ended. Goodbye.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void SampleData_ShowSeating_MatchesExpectedOutputExactly()
    {
        (_, string output) = Run("6", "4", "0");

        Assert.Contains(SeatingFormatterTests.Normalize(SeatingFormatterTests.SampleSeating), output, StringComparison.Ordinal);
    }

    [Fact]
    public void SampleData_ListStudents_ShowsSeats()
    {
        (_, string output) = Run("6", "5", "0");

        Assert.Contains("  1   Lina    140 cm  SPECIAL  R1C1\n", output, StringComparison.Ordinal);
        Assert.Contains("  16  Faris   178 cm  Normal   R4C1\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadSample_EmptyClassroom_DoesNotAsk()
    {
        (ConsoleMenu menu, string output) = Run("6", "0");

        Assert.DoesNotContain("This will replace", output, StringComparison.Ordinal);
        Assert.Equal(16, menu.Classroom.Students.Count);
    }

    [Fact]
    public void LoadSample_WithStudents_AnswerNoKeepsThem()
    {
        (ConsoleMenu menu, string output) = Run("2", "99", "Ali", "150", "n", "6", "n", "0");

        Assert.Contains("This will replace 1 students. Continue? (y/n): ", output, StringComparison.Ordinal);
        Assert.Contains("Cancelled. Nothing was changed.", output, StringComparison.Ordinal);
        Assert.Equal([new Student(99, "Ali", 150, false)], menu.Classroom.Students);
    }

    [Fact]
    public void LoadSample_WithStudents_AnswerYesReplacesThem()
    {
        (ConsoleMenu menu, _) = Run("2", "99", "Ali", "150", "n", "6", "y", "0");

        Assert.Equal(16, menu.Classroom.Students.Count);
        Assert.False(menu.Classroom.Contains(99));
    }

    [Fact]
    public void SetSize_ColumnsAboveSeven_AreRejected()
    {
        (ConsoleMenu menu, string output) = Run("1", "3", "8", "0", "abc", "5", "0");

        Assert.Contains("Error: Please enter a whole number from 1 to 7.", output, StringComparison.Ordinal);
        Assert.Equal(3, menu.Classroom.Rows);
        Assert.Equal(5, menu.Classroom.Columns);
    }

    [Fact]
    public void SetSize_KeepsStudents()
    {
        (ConsoleMenu menu, string output) = Run("6", "1", "2", "2", "4", "0");

        Assert.Equal(16, menu.Classroom.Students.Count);
        Assert.Contains("Note: 12 student(s) do not fit and will be unseated.", output, StringComparison.Ordinal);
        Assert.Contains("Seated: 4/4   Special: 5   Normal: 11   Unseated: 12", output, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidInput_DoesNotCrashAndAsksAgain()
    {
        string longName = new('a', 31);
        (ConsoleMenu menu, string output) = Run(
            "9", "abc", "",                                   // bad menu choices
            "1", "0", "-3", "1000000000000", "2", "x", "7",   // size: bad rows, bad columns
            "3",                                              // remove with no students
            "2", "zero", "0", "7",                            // add: bad ids
            "", "Ali2", longName, "Mary-Jane O'Neil",         // bad names
            "tall", "49", "251", "150",                       // bad heights
            "maybe", "Y",                                     // bad y/n
            "2", "7", "8", "Sara", "140", "n",                // duplicate id 7, then id 8
            "3", "x", "99",                                   // remove: bad id, missing id
            "0");

        Assert.EndsWith("Goodbye.\n", output, StringComparison.Ordinal);
        Assert.Contains("Error: Please choose a number from 0 to 7.", output, StringComparison.Ordinal);
        Assert.Contains("Error: There are no students to remove.", output, StringComparison.Ordinal);
        Assert.Contains("Error: Name may contain only English letters", output, StringComparison.Ordinal);
        Assert.Contains("Error: Name must be at most 30 characters.", output, StringComparison.Ordinal);
        Assert.Contains("Error: Please enter a whole number from 50 to 250.", output, StringComparison.Ordinal);
        Assert.Contains("Error: Please enter y or n.", output, StringComparison.Ordinal);
        Assert.Contains("Error: A student with Id 7 already exists.", output, StringComparison.Ordinal);
        Assert.Contains("Error: No student with Id 99.", output, StringComparison.Ordinal);

        Assert.Equal(2, menu.Classroom.Rows);
        Assert.Equal(7, menu.Classroom.Columns);
        Assert.Equal(
            [new Student(7, "Mary-Jane O'Neil", 150, true), new Student(8, "Sara", 140, false)],
            menu.Classroom.Students);
    }

    [Fact]
    public void AddThenRemove_UpdatesSeating()
    {
        (ConsoleMenu menu, string output) = Run(
            "2", "1", "Abdulrahman Saleh", "150", "n",
            "4",
            "3", "1",
            "0");

        Assert.Contains("  R1 | Abdulrahman. |", output, StringComparison.Ordinal);
        Assert.Contains("Removed student with Id 1.", output, StringComparison.Ordinal);
        Assert.Empty(menu.Classroom.Students);
    }

    [Fact]
    public void EchoInput_WritesInputLines()
    {
        using var input = new StringReader("0\n");
        using var output = new StringWriter();

        new ConsoleMenu(input, output, echoInput: true).Run();

        Assert.Contains("Choose an option: 0\n", SeatingFormatterTests.Normalize(output.ToString()), StringComparison.Ordinal);
    }
}
