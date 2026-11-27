namespace ClassroomSeating.Core;

/// <summary>Orders students by height ascending, then by id ascending.</summary>
public sealed class StudentComparer : IComparer<Student>
{
    /// <summary>A shared instance of the comparer.</summary>
    public static readonly StudentComparer Instance = new();

    /// <inheritdoc />
    public int Compare(Student x, Student y)
    {
        int byHeight = x.HeightCm.CompareTo(y.HeightCm);
        return byHeight != 0 ? byHeight : x.Id.CompareTo(y.Id);
    }
}
