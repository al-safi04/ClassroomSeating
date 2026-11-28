using ClassroomSeating.App;
using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class SeatingFormatterTests
{
    internal const string SampleSeating = """
                                 FRONT (Board)

                  C1             C2             C3             C4
             +--------------+--------------+--------------+--------------+
          R1 | Lina         | Omar         | Sara         | Yousef       |
             | 140 cm       | 138 cm       | 147 cm       | 145 cm       |
             | SPECIAL   #1 | Normal    #6 | Normal    #7 | SPECIAL   #2 |
             +--------------+--------------+--------------+--------------+
          R2 | Hadi         | Rami         | Dana         | Noor         |
             | 165 cm       | 150 cm       | 152 cm       | 172 cm       |
             | SPECIAL   #3 | Normal    #8 | Normal    #9 | SPECIAL   #4 |
             +--------------+--------------+--------------+--------------+
          R3 | Zaid         | Maya         | Ali          | Huda         |
             | 180 cm       | 155 cm       | 158 cm       | 160 cm       |
             | SPECIAL   #5 | Normal   #10 | Normal   #11 | Normal   #12 |
             +--------------+--------------+--------------+--------------+
          R4 | Faris        | Tariq        | Rana         | Sami         |
             | 178 cm       | 162 cm       | 168 cm       | 175 cm       |
             | Normal   #13 | Normal   #14 | Normal   #15 | Normal   #16 |
             +--------------+--------------+--------------+--------------+

          #n = placement order (special students first, then normal)
          Seated: 16/16   Special: 5   Normal: 11   Unseated: 0

        """;

    internal static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void FormatSeating_SampleData_MatchesExpectedOutputExactly()
    {
        string actual = SeatingFormatter.FormatSeating(SampleData.CreateClassroom().Arrange());

        Assert.Equal(Normalize(SampleSeating), Normalize(actual));
    }

    [Fact]
    public void FormatSeating_MaxColumns_FitsA120CharacterConsole()
    {
        var classroom = new Classroom(2, SeatingFormatter.MaxColumns);
        classroom.AddStudent(new Student(1, "Abdulrahman Saleh", 150, true));

        string[] lines = Normalize(SeatingFormatter.FormatSeating(classroom.Arrange())).Split('\n');

        Assert.Equal(7, SeatingFormatter.MaxColumns);
        Assert.Equal(111, lines.Max(line => line.Length));
    }

    [Theory]
    [InlineData("Lina", "Lina")]
    [InlineData("Abcdefghijkl", "Abcdefghijkl")]
    [InlineData("Abcdefghijklm", "Abcdefghijk.")]
    [InlineData("Abdulrahman Saleh", "Abdulrahman.")]
    public void FitName_CutsNamesLongerThanTheCell(string name, string expected)
    {
        Assert.Equal(expected, SeatingFormatter.FitName(name));
    }

    [Fact]
    public void FormatSeating_LongName_IsCutInTheCell()
    {
        var classroom = new Classroom(1, 1);
        classroom.AddStudent(new Student(1, "Abdulrahman Saleh", 150, false));

        string actual = SeatingFormatter.FormatSeating(classroom.Arrange());

        Assert.Contains("  R1 | Abdulrahman. |\n", Normalize(actual), StringComparison.Ordinal);
    }

    [Fact]
    public void FormatSeating_EmptySeat_ShowsEmptyThenBlankLines()
    {
        var classroom = new Classroom(1, 2);
        classroom.AddStudent(new Student(7, "Omar", 138, false));

        string actual = SeatingFormatter.FormatSeating(classroom.Arrange());

        Assert.Contains(
            """
              R1 | Omar         | (empty)      |
                 | 138 cm       |              |
                 | Normal    #1 |              |
                 +--------------+--------------+
            """.Replace("\r\n", "\n", StringComparison.Ordinal),
            Normalize(actual),
            StringComparison.Ordinal);
        Assert.Contains("  Seated: 1/2   Special: 0   Normal: 1   Unseated: 0\n", Normalize(actual), StringComparison.Ordinal);
        Assert.DoesNotContain("Unseated students", actual, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatSeating_UnseatedStudents_AreListedBelowTheSummary()
    {
        var classroom = new Classroom(1, 1);
        classroom.AddStudent(new Student(1, "Lina", 140, true));
        classroom.AddStudent(new Student(2, "Omar", 138, false));
        classroom.AddStudent(new Student(3, "Faris", 178, false));

        string actual = Normalize(SeatingFormatter.FormatSeating(classroom.Arrange()));

        Assert.EndsWith(
            """
              Seated: 1/1   Special: 1   Normal: 2   Unseated: 2

              Unseated students (no free seat):
                Id 2: Omar, 138 cm, Normal
                Id 3: Faris, 178 cm, Normal

            """.Replace("\r\n", "\n", StringComparison.Ordinal),
            actual,
            StringComparison.Ordinal);
    }

    [Fact]
    public void FormatStudentList_SortedByIdWithSeats()
    {
        var classroom = new Classroom(1, 2);
        classroom.AddStudent(new Student(12, "Huda", 160, false));
        classroom.AddStudent(new Student(3, "Hadi", 165, true));
        classroom.AddStudent(new Student(6, "Omar", 138, false));

        string actual = SeatingFormatter.FormatStudentList(classroom.Students, classroom.Arrange());

        string[] lines = Normalize(actual).TrimEnd('\n').Split('\n');
        Assert.Equal(5, lines.Length);
        Assert.Equal("  Id  Name  Height  Type     Seat", lines[0]);
        Assert.Equal("  --  ----  ------  -------  --------", lines[1]);
        Assert.Equal("  3   Hadi  165 cm  SPECIAL  R1C1", lines[2]);
        Assert.Equal("  6   Omar  138 cm  Normal   R1C2", lines[3]);
        Assert.Equal("  12  Huda  160 cm  Normal   Unseated", lines[4]);
    }

    [Fact]
    public void FormatStudentList_NameColumn_FitsTheLongestName()
    {
        var classroom = new Classroom(1, 2);
        classroom.AddStudent(new Student(1, "Al", 150, false));
        classroom.AddStudent(new Student(2, "Mary-Jane O'Neil", 160, false));

        string[] lines = Normalize(SeatingFormatter.FormatStudentList(classroom.Students, classroom.Arrange()))
            .TrimEnd('\n').Split('\n');

        Assert.Equal("  Id  Name              Height  Type     Seat", lines[0]);
        Assert.Equal("  --  ----------------  ------  -------  --------", lines[1]);
        Assert.Equal("  1   Al                150 cm  Normal   R1C1", lines[2]);
        Assert.Equal("  2   Mary-Jane O'Neil  160 cm  Normal   R1C2", lines[3]);
    }

    [Fact]
    public void FormatStudentList_ShortNames_UseTheHeaderWidth()
    {
        var classroom = new Classroom(1, 1);
        classroom.AddStudent(new Student(1, "Al", 150, false));

        string[] lines = Normalize(SeatingFormatter.FormatStudentList(classroom.Students, classroom.Arrange()))
            .TrimEnd('\n').Split('\n');

        Assert.Equal("  Id  Name  Height  Type     Seat", lines[0]);
        Assert.Equal("  1   Al    150 cm  Normal   R1C1", lines[2]);
    }

    [Fact]
    public void FormatStudentList_NoStudents_SaysSo()
    {
        var classroom = new Classroom(2, 2);

        string actual = SeatingFormatter.FormatStudentList(classroom.Students, classroom.Arrange());

        Assert.Equal("  No students yet.", actual.TrimEnd());
    }
}
