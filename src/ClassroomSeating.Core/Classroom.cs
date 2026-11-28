namespace ClassroomSeating.Core;

/// <summary>A classroom with a fixed seat matrix and a list of students.</summary>
public sealed class Classroom
{
    /// <summary>Smallest allowed height in centimeters.</summary>
    public const int MinHeightCm = 50;

    /// <summary>Largest allowed height in centimeters.</summary>
    public const int MaxHeightCm = 250;

    private readonly List<Student> _students = [];

    /// <summary>Creates a classroom with the given number of rows and columns.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Rows or columns is not positive.</exception>
    public Classroom(int rows, int columns)
    {
        Resize(rows, columns);
    }

    /// <summary>Number of seat rows (row 0 is the front).</summary>
    public int Rows { get; private set; }

    /// <summary>Number of seat columns.</summary>
    public int Columns { get; private set; }

    /// <summary>Total number of seats.</summary>
    public int Capacity => Rows * Columns;

    /// <summary>The students in the order they were added.</summary>
    public IReadOnlyList<Student> Students => _students;

    /// <summary>Changes the seat matrix size. Students are kept; the next <see cref="Arrange"/> rebuilds the seating.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Rows or columns is not positive.</exception>
    public void Resize(int rows, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        Rows = rows;
        Columns = columns;
    }

    /// <summary>Returns true if a student with the given id exists.</summary>
    public bool Contains(int id) => FindIndex(id) >= 0;

    /// <summary>Adds a student after validating name, height and id.</summary>
    /// <exception cref="ArgumentException">The name is empty or the id is already used.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The height is outside the allowed range.</exception>
    public void AddStudent(Student student)
    {
        if (string.IsNullOrWhiteSpace(student.Name))
        {
            throw new ArgumentException("Name must not be empty.", nameof(student));
        }
        if (student.HeightCm is < MinHeightCm or > MaxHeightCm)
        {
            throw new ArgumentOutOfRangeException(
                nameof(student), student.HeightCm, $"Height must be between {MinHeightCm} and {MaxHeightCm} cm.");
        }
        if (FindIndex(student.Id) >= 0)
        {
            throw new ArgumentException($"A student with id {student.Id} already exists.", nameof(student));
        }

        _students.Add(student);
    }

    /// <summary>Removes the student with the given id. Returns false if no such student exists.</summary>
    public bool RemoveStudent(int id)
    {
        int index = FindIndex(id);
        if (index < 0)
        {
            return false;
        }

        _students.RemoveAt(index);
        return true;
    }

    /// <summary>Builds a fresh seating arrangement from the current students.</summary>
    /// <remarks>
    /// Special students take the edge columns first (row by row, left then right), moving one column
    /// inward on each side when the edges are full. Normal students then fill every remaining seat
    /// row by row from the front, shortest first, so each row gets the next shortest normals.
    /// Inside a row, the seats directly behind a special student get the tallest normals of that row
    /// (the tallest normal behind the tallest special); the other normals fill the rest left to right.
    /// Each seat also gets its placement order: specials are #1..#k, normals continue from #k+1
    /// row by row, left to right.
    /// </remarks>
    public SeatingResult Arrange()
    {
        var special = new List<Student>();
        var normal = new List<Student>();
        foreach (Student student in _students)
        {
            (student.IsSpecialCase ? special : normal).Add(student);
        }

        Student[] specialSorted = SortByHeight(special);
        Student[] normalSorted = SortByHeight(normal);

        var seats = new Student?[Rows, Columns];
        var order = new int[Rows, Columns];
        var unseated = new List<Student>();
        int placed = 0;

        int next = 0;
        foreach ((int row, int column) in EdgeSeatOrder())
        {
            if (next == specialSorted.Length) break;
            seats[row, column] = specialSorted[next++];
            order[row, column] = ++placed;
        }
        for (; next < specialSorted.Length; next++)
        {
            unseated.Add(specialSorted[next]);
        }

        next = 0;
        var used = new List<int>(Columns);
        var behindSpecial = new List<int>(Columns);
        for (int row = 0; row < Rows && next < normalSorted.Length; row++)
        {
            // The row takes the next shortest normals, one per empty seat from the left.
            used.Clear();
            behindSpecial.Clear();
            for (int column = 0; column < Columns && used.Count < normalSorted.Length - next; column++)
            {
                if (seats[row, column] is not null) continue;
                used.Add(column);
                if (row > 0 && seats[row - 1, column] is { IsSpecialCase: true })
                {
                    behindSpecial.Add(column);
                }
            }

            // Seats behind a special get the tallest normals of the row; the tallest special gets the tallest normal.
            int[] behindOrder = [.. behindSpecial];
            HybridSort.Sort(behindOrder.AsSpan(), Comparer<int>.Create(
                (a, b) => StudentComparer.Instance.Compare(seats[row - 1, b]!.Value, seats[row - 1, a]!.Value)));
            int tallest = next + used.Count - 1;
            foreach (int column in behindOrder)
            {
                seats[row, column] = normalSorted[tallest--];
            }

            // The rest of the row is filled left to right, shortest first.
            foreach (int column in used)
            {
                if (seats[row, column] is null)
                {
                    seats[row, column] = normalSorted[next++];
                }
            }
            next += behindOrder.Length;

            foreach (int column in used)
            {
                order[row, column] = ++placed;
            }
        }
        for (; next < normalSorted.Length; next++)
        {
            unseated.Add(normalSorted[next]);
        }

        return new SeatingResult(seats, order, unseated);
    }

    // Edge columns first, then one step inward on each side; each pair is walked front to back, left then right.
    private IEnumerable<(int Row, int Column)> EdgeSeatOrder()
    {
        for (int left = 0, right = Columns - 1; left <= right; left++, right--)
        {
            for (int row = 0; row < Rows; row++)
            {
                yield return (row, left);
                if (right != left)
                {
                    yield return (row, right);
                }
            }
        }
    }

    private static Student[] SortByHeight(List<Student> students)
    {
        Student[] sorted = [.. students];
        HybridSort.Sort(sorted.AsSpan(), StudentComparer.Instance);
        return sorted;
    }

    private int FindIndex(int id) => _students.FindIndex(s => s.Id == id);
}
