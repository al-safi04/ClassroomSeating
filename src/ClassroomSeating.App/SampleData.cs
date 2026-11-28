using ClassroomSeating.Core;

namespace ClassroomSeating.App;

/// <summary>The 4x4 example class: 5 special and 11 normal students.</summary>
public static class SampleData
{
    /// <summary>Rows of the example classroom.</summary>
    public const int Rows = 4;

    /// <summary>Columns of the example classroom.</summary>
    public const int Columns = 4;

    /// <summary>The example students.</summary>
    public static IReadOnlyList<Student> Students { get; } =
    [
        new(1, "Lina", 140, true),
        new(2, "Yousef", 145, true),
        new(3, "Hadi", 165, true),
        new(4, "Noor", 172, true),
        new(5, "Zaid", 180, true),
        new(6, "Omar", 138, false),
        new(7, "Sara", 147, false),
        new(8, "Rami", 150, false),
        new(9, "Dana", 152, false),
        new(10, "Maya", 155, false),
        new(11, "Ali", 158, false),
        new(12, "Huda", 160, false),
        new(13, "Tariq", 162, false),
        new(14, "Rana", 168, false),
        new(15, "Sami", 175, false),
        new(16, "Faris", 178, false),
    ];

    /// <summary>Creates a new 4x4 classroom filled with the example students.</summary>
    public static Classroom CreateClassroom()
    {
        var classroom = new Classroom(Rows, Columns);
        foreach (Student student in Students)
        {
            classroom.AddStudent(student);
        }
        return classroom;
    }
}
