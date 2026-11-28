using ClassroomSeating.App;
using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class ClassroomTests
{
    private int _nextId = 1;

    // Adds students with sequential ids. Each spec is "S170" (special) or "N150" (normal).
    private Classroom CreateClass(int rows, int columns, params string[] specs)
    {
        var classroom = new Classroom(rows, columns);
        foreach (string spec in specs)
        {
            int id = _nextId++;
            classroom.AddStudent(new Student(id, $"Student{id}", int.Parse(spec[1..]), spec[0] == 'S'));
        }
        return classroom;
    }

    private static string Label(Student student) => $"{(student.IsSpecialCase ? 'S' : 'N')}{student.HeightCm}";

    // Renders each row as "S140 | N138 | --", where "--" is an empty seat.
    private static string[] Layout(SeatingResult result)
    {
        Student?[,] seats = result.Seats;
        var rows = new string[seats.GetLength(0)];
        for (int r = 0; r < rows.Length; r++)
        {
            var cells = new string[seats.GetLength(1)];
            for (int c = 0; c < cells.Length; c++)
            {
                cells[c] = seats[r, c] is Student s ? Label(s) : "--";
            }
            rows[r] = string.Join(" | ", cells);
        }
        return rows;
    }

    private static string[] Unseated(SeatingResult result) => result.Unseated.Select(Label).ToArray();

    [Fact]
    public void Arrange_FourByFourExample_MatchesExpectedLayout()
    {
        // Added in mixed order to show that input order does not matter.
        Classroom classroom = CreateClass(4, 4,
            "N160", "S172", "N138", "N178", "S140", "N155", "N147", "S180", "N162",
            "N150", "S145", "N175", "N152", "N168", "S165", "N158");

        SeatingResult result = classroom.Arrange();

        Assert.Equal(
            [
                "S140 | N138 | N147 | S145",
                "S165 | N150 | N152 | S172",
                "S180 | N155 | N158 | N160",
                "N162 | N168 | N175 | N178",
            ],
            Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_FourByFourExample_PlacementOrderIsSpecialsThenNormals()
    {
        SeatingResult result = SampleData.CreateClassroom().Arrange();

        int[,] expected =
        {
            { 1, 6, 7, 2 },
            { 3, 8, 9, 4 },
            { 5, 10, 11, 12 },
            { 13, 14, 15, 16 },
        };
        Assert.Equal(expected, result.Order);
    }

    [Fact]
    public void Arrange_EmptySeats_HaveOrderZero()
    {
        SeatingResult result = CreateClass(2, 2, "N150", "S160").Arrange();

        Assert.Equal(new[,] { { 1, 2 }, { 0, 0 } }, result.Order);
    }

    [Fact]
    public void Resize_KeepsStudentsAndRebuilds()
    {
        Classroom classroom = CreateClass(2, 2, "N150", "N140", "S160");

        classroom.Resize(1, 2);
        SeatingResult result = classroom.Arrange();

        Assert.Equal(["S160 | N140"], Layout(result));
        Assert.Equal(["N150"], Unseated(result));
        Assert.Equal(3, classroom.Students.Count);
    }

    [Fact]
    public void Arrange_EmptyClass_AllSeatsEmpty()
    {
        SeatingResult result = new Classroom(2, 3).Arrange();

        Assert.Equal(["-- | -- | --", "-- | -- | --"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_ExactFit_FillsEverySeat()
    {
        SeatingResult result = CreateClass(2, 2, "N170", "S150", "N140", "N160").Arrange();

        Assert.Equal(["S150 | N140", "N160 | N170"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_FewerStudentsThanSeats_FillsFromTheFront()
    {
        SeatingResult result = CreateClass(2, 3, "N150", "S160", "N140").Arrange();

        Assert.Equal(["S160 | N140 | N150", "-- | -- | --"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_MoreStudentsThanSeats_TallestNormalsAreUnseated()
    {
        SeatingResult result = CreateClass(2, 2, "N170", "S150", "N140", "N180", "N160", "N145").Arrange();

        Assert.Equal(["S150 | N140", "N145 | N160"], Layout(result));
        Assert.Equal(["N170", "N180"], Unseated(result));
    }

    [Fact]
    public void Arrange_MoreSpecialsThanSeats_SpecialsSeatedBeforeNormals()
    {
        SeatingResult result = CreateClass(1, 2, "N120", "S190", "S170", "S180").Arrange();

        Assert.Equal(["S170 | S180"], Layout(result));
        Assert.Equal(["S190", "N120"], Unseated(result));
    }

    [Fact]
    public void Arrange_MoreSpecialsThanEdgeSeats_MovesOneColumnInward()
    {
        SeatingResult result = CreateClass(2, 4, "S190", "S140", "S170", "S150", "S180", "S160", "N130").Arrange();

        Assert.Equal(["S140 | S180 | S190 | S150", "S160 | N130 | -- | S170"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_OnlySpecials_OddColumnsUseMiddleColumnOnce()
    {
        SeatingResult result = CreateClass(2, 3, "S190", "S180", "S170", "S160", "S150", "S140").Arrange();

        Assert.Equal(["S140 | S180 | S150", "S160 | S190 | S170"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_OneByOne_SeatsOnlyTheSpecialStudent()
    {
        SeatingResult result = CreateClass(1, 1, "N130", "S170").Arrange();

        Assert.Equal(["S170"], Layout(result));
        Assert.Equal(["N130"], Unseated(result));
    }

    [Fact]
    public void Arrange_OneByOne_SeatsANormalStudent()
    {
        SeatingResult result = CreateClass(1, 1, "N130").Arrange();

        Assert.Equal(["N130"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_OneColumn_SpecialsFrontThenNormals()
    {
        SeatingResult result = CreateClass(4, 1, "N150", "S170", "N140", "S165").Arrange();

        Assert.Equal(["S165", "S170", "N140", "N150"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_TwoColumns_BothColumnsAreEdges()
    {
        SeatingResult result = CreateClass(2, 2, "S170", "N140", "S150", "S160").Arrange();

        Assert.Equal(["S150 | S160", "S170 | N140"], Layout(result));
        Assert.Empty(result.Unseated);
    }

    [Fact]
    public void Arrange_SameHeight_OrderedById()
    {
        var classroom = new Classroom(1, 3);
        classroom.AddStudent(new Student(5, "Five", 150, false));
        classroom.AddStudent(new Student(2, "Two", 150, false));
        classroom.AddStudent(new Student(9, "Nine", 150, false));

        Student?[,] seats = classroom.Arrange().Seats;

        Assert.Equal([2, 5, 9], [seats[0, 0]!.Value.Id, seats[0, 1]!.Value.Id, seats[0, 2]!.Value.Id]);
    }

    [Fact]
    public void AddThenRemove_RebuildsArrangement()
    {
        var classroom = new Classroom(1, 2);
        classroom.AddStudent(new Student(1, "Ali", 150, false));
        classroom.AddStudent(new Student(2, "Sara", 140, false));
        Assert.Equal(["N140 | N150"], Layout(classroom.Arrange()));

        classroom.AddStudent(new Student(3, "Omar", 170, true));
        Assert.Equal(["S170 | N140"], Layout(classroom.Arrange()));

        Assert.True(classroom.RemoveStudent(2));
        Assert.Equal(["S170 | N150"], Layout(classroom.Arrange()));
        Assert.Equal(2, classroom.Students.Count);
    }

    [Fact]
    public void RemoveStudent_MissingId_ReturnsFalse()
    {
        Classroom classroom = CreateClass(2, 2, "N150");

        Assert.False(classroom.RemoveStudent(999));
        Assert.Single(classroom.Students);
    }

    [Fact]
    public void AddStudent_DuplicateId_Throws()
    {
        var classroom = new Classroom(2, 2);
        classroom.AddStudent(new Student(1, "Ali", 150, false));

        var ex = Assert.Throws<ArgumentException>(() => classroom.AddStudent(new Student(1, "Sara", 140, true)));
        Assert.Contains("already exists", ex.Message);
        Assert.Single(classroom.Students);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    [InlineData(251)]
    [InlineData(-10)]
    public void AddStudent_InvalidHeight_Throws(int height)
    {
        var classroom = new Classroom(2, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => classroom.AddStudent(new Student(1, "Ali", height, false)));
        Assert.Empty(classroom.Students);
    }

    [Theory]
    [InlineData(Classroom.MinHeightCm)]
    [InlineData(Classroom.MaxHeightCm)]
    public void AddStudent_BoundaryHeight_IsAccepted(int height)
    {
        var classroom = new Classroom(2, 2);

        classroom.AddStudent(new Student(1, "Ali", height, false));

        Assert.Single(classroom.Students);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void AddStudent_EmptyName_Throws(string? name)
    {
        var classroom = new Classroom(2, 2);

        var ex = Assert.Throws<ArgumentException>(() => classroom.AddStudent(new Student(1, name!, 150, false)));
        Assert.Contains("Name", ex.Message);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    [InlineData(-1, 2)]
    [InlineData(2, -1)]
    public void Constructor_InvalidSize_Throws(int rows, int columns)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Classroom(rows, columns));
    }
}
