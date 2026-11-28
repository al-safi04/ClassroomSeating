using ClassroomSeating.App;
using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public sealed class ConsoleMenuImportTests : IDisposable
{
    private const string Header = "Id,Name,HeightCm,IsSpecialCase";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ClassroomSeatingTests_" + Guid.NewGuid().ToString("N"));

    public ConsoleMenuImportTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (ConsoleMenu Menu, string Output) Run(params string[] lines)
    {
        using var input = new StringReader(string.Join("\n", lines) + "\n");
        using var output = new StringWriter();
        var menu = new ConsoleMenu(input, output);
        menu.Run();
        return (menu, SeatingFormatterTests.Normalize(output.ToString()));
    }

    private string WriteCsv(params string[] lines)
    {
        string path = Path.Combine(_folder, "students.csv");
        File.WriteAllText(path, string.Join("\r\n", lines));
        return path;
    }

    [Fact]
    public void Menu_ShowsImportOption()
    {
        (_, string output) = Run("0");

        Assert.Contains("7. Import students from CSV\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void ValidFile_EmptyClassroom_ImportsWithoutAsking()
    {
        string path = WriteCsv(Header, "1,Lina,140,true", "2,Omar,138,false");

        (ConsoleMenu menu, string output) = Run("7", path, "0");

        Assert.Contains("2 valid students found.\n", output, StringComparison.Ordinal);
        Assert.Contains("Imported 2 students. Seating rebuilt.\n", output, StringComparison.Ordinal);
        Assert.DoesNotContain("(y/n)", output, StringComparison.Ordinal);
        Assert.Equal([new Student(1, "Lina", 140, true), new Student(2, "Omar", 138, false)], menu.Classroom.Students);
    }

    [Fact]
    public void QuotedPath_IsAccepted()
    {
        string path = WriteCsv(Header, "1,Lina,140,true");

        (ConsoleMenu menu, _) = Run("7", $"  \"{path}\"  ", "0");

        Assert.Single(menu.Classroom.Students);
    }

    [Fact]
    public void FileNotFound_IsAnError()
    {
        string path = Path.Combine(_folder, "missing.csv");

        (ConsoleMenu menu, string output) = Run("7", path, "0");

        Assert.Contains($"Error: File not found: {path}\n", output, StringComparison.Ordinal);
        Assert.Empty(menu.Classroom.Students);
    }

    [Fact]
    public void FolderPath_IsAnError()
    {
        (_, string output) = Run("7", _folder, "0");

        Assert.Contains($"Error: \"{_folder}\" is a folder, not a file.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyPath_IsAnError()
    {
        (_, string output) = Run("7", "  ", "0");

        Assert.Contains("Error: No path given.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectedFile_ShowsTheReasonAndKeepsStudents()
    {
        string path = WriteCsv("Id,Name,HeightCm", "1,Lina,140");

        (ConsoleMenu menu, string output) = Run("6", "7", path, "0");

        Assert.Contains("Error: Line 1: Missing column: IsSpecialCase.", output, StringComparison.Ordinal);
        Assert.Equal(16, menu.Classroom.Students.Count);
    }

    [Fact]
    public void BadLines_ArePrintedThenAsked_YesImportsTheValidOnes()
    {
        string path = WriteCsv(Header, "1,Lina,140,true", "2,Omar,300,false", "3,Sara,150,no", "1,Dana,150,no");

        (ConsoleMenu menu, string output) = Run("7", path, "y", "0");

        Assert.Contains("Line 3: Height must be between 50 and 250.\n", output, StringComparison.Ordinal);
        Assert.Contains("Line 5: Id 1 is already used on line 2.\n", output, StringComparison.Ordinal);
        Assert.Contains("2 valid students, 2 lines skipped. Import? (y/n): ", output, StringComparison.Ordinal);
        Assert.Equal([1, 3], menu.Classroom.Students.Select(s => s.Id));
    }

    [Fact]
    public void BadLines_AnswerNo_CancelsTheImport()
    {
        string path = WriteCsv(Header, "1,Lina,140,true", "2,Omar,300,false");

        (ConsoleMenu menu, string output) = Run("6", "7", path, "n", "0");

        Assert.Contains("Note: the 16 current students will be replaced.\n", output, StringComparison.Ordinal);
        Assert.Contains("Cancelled. Nothing was changed.\n", output, StringComparison.Ordinal);
        Assert.Equal(16, menu.Classroom.Students.Count);
    }

    [Fact]
    public void NoErrors_ExistingStudents_AsksBeforeReplacing()
    {
        string path = WriteCsv(Header, "1,Lina,140,true");

        (ConsoleMenu kept, string output) = Run("6", "7", path, "n", "0");
        (ConsoleMenu replaced, _) = Run("6", "7", path, "y", "0");

        Assert.Contains("This will replace 16 students. Continue? (y/n): ", output, StringComparison.Ordinal);
        Assert.Equal(16, kept.Classroom.Students.Count);
        Assert.Equal([new Student(1, "Lina", 140, true)], replaced.Classroom.Students);
    }

    [Fact]
    public void AllLinesBad_ImportsNothing()
    {
        string path = WriteCsv(Header, "1,Lina,10,true");

        (ConsoleMenu menu, string output) = Run("7", path, "0");

        Assert.Contains("Error: No valid students in the file. Nothing was changed.\n", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Import? (y/n)", output, StringComparison.Ordinal);
        Assert.Empty(menu.Classroom.Students);
    }

    [Fact]
    public void Import_KeepsTheClassroomSize()
    {
        string path = WriteCsv(Header, "1,Lina,140,true");

        (ConsoleMenu menu, _) = Run("1", "3", "5", "7", path, "0");

        Assert.Equal(3, menu.Classroom.Rows);
        Assert.Equal(5, menu.Classroom.Columns);
    }

    [Fact]
    public void MoreStudentsThanSeats_ShowsResizeHint()
    {
        string path = StudentCsvReaderTests.RepoFile(Path.Combine("samples", "students.csv"));

        (_, string output) = Run("7", path, "0");

        Assert.Contains("Classroom is 4x4 (16 seats) for 32 students. Use option 1 to resize.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void StudentsFit_NoResizeHint()
    {
        string path = WriteCsv(Header, "1,Lina,140,true");

        (_, string output) = Run("7", path, "0");

        Assert.DoesNotContain("Use option 1 to resize", output, StringComparison.Ordinal);
    }

    [Fact]
    public void SampleFile_FiveBySix_SeatsThirtyAndLeavesTwoUnseated()
    {
        string path = StudentCsvReaderTests.RepoFile(Path.Combine("samples", "students.csv"));

        (_, string output) = Run("7", path, "1", "5", "6", "4", "0");

        Assert.Contains("Seated: 30/30   Special: 6   Normal: 26   Unseated: 2\n", output, StringComparison.Ordinal);
    }
}
