using System.Globalization;
using System.Text;
using ClassroomSeating.Core;

namespace ClassroomSeating.App;

/// <summary>Turns a classroom and its seating into plain ASCII text tables.</summary>
public static class SeatingFormatter
{
    /// <summary>
    /// Widest classroom the text view supports: 7 columns are 111 characters wide,
    /// which fits a standard 120-character console window.
    /// </summary>
    public const int MaxColumns = 7;

    /// <summary>Inner width of one seat cell.</summary>
    public const int CellWidth = 12;

    private const string Title = "FRONT (Board)";
    private const string Indent = "     ";
    private const string EmptySeat = "(empty)";

    /// <summary>Cuts a name longer than the cell to 11 characters plus ".".</summary>
    public static string FitName(string name) =>
        name.Length <= CellWidth ? name : string.Concat(name.AsSpan(0, CellWidth - 1), ".");

    /// <summary>Returns a seat label like "R1C2" (1-based).</summary>
    public static string SeatLabel(int row, int column) => $"R{row + 1}C{column + 1}";

    /// <summary>Renders the seat matrix, the legend, the summary and any unseated students.</summary>
    public static string FormatSeating(SeatingResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        int rows = result.Seats.GetLength(0);
        int columns = result.Seats.GetLength(1);
        var text = new StringBuilder();

        var border = new StringBuilder(Indent).Append('+');
        for (int c = 0; c < columns; c++)
        {
            border.Append('-', CellWidth + 2).Append('+');
        }
        string borderLine = border.ToString();

        text.Append(' ', Math.Max(0, ((borderLine.Length - Title.Length) / 2) - 1)).AppendLine(Title);
        text.AppendLine();

        var header = new StringBuilder(Indent);
        for (int c = 0; c < columns; c++)
        {
            header.Append(("     C" + (c + 1)).PadRight(CellWidth + 3));
        }
        text.AppendLine(header.ToString().TrimEnd());
        text.AppendLine(borderLine);

        int seated = 0;
        for (int r = 0; r < rows; r++)
        {
            var nameLine = new StringBuilder(("R" + (r + 1)).PadLeft(4)).Append(" |");
            var heightLine = new StringBuilder(Indent).Append('|');
            var typeLine = new StringBuilder(Indent).Append('|');
            for (int c = 0; c < columns; c++)
            {
                string name = EmptySeat, height = "", type = "";
                if (result.Seats[r, c] is Student student)
                {
                    seated++;
                    string order = "#" + result.Order[r, c];
                    name = FitName(student.Name);
                    height = $"{student.HeightCm} cm";
                    type = TypeLabel(student).PadRight(CellWidth - order.Length) + order;
                }
                AppendCell(nameLine, name);
                AppendCell(heightLine, height);
                AppendCell(typeLine, type);
            }
            text.AppendLine(nameLine.ToString());
            text.AppendLine(heightLine.ToString());
            text.AppendLine(typeLine.ToString());
            text.AppendLine(borderLine);
        }

        int special = 0;
        foreach (Student? seat in result.Seats)
        {
            if (seat is { IsSpecialCase: true }) special++;
        }
        foreach (Student student in result.Unseated)
        {
            if (student.IsSpecialCase) special++;
        }
        int normal = seated + result.Unseated.Count - special;

        text.AppendLine();
        text.AppendLine("  #n = placement order (special students first, then normal)");
        text.AppendLine(
            $"  Seated: {seated}/{rows * columns}   Special: {special}   Normal: {normal}   Unseated: {result.Unseated.Count}");

        if (result.Unseated.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("  Unseated students (no free seat):");
            foreach (Student student in result.Unseated)
            {
                text.AppendLine($"    Id {student.Id}: {student.Name}, {student.HeightCm} cm, {TypeLabel(student)}");
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// Renders all students sorted by id with their seat ("R1C2" or "Unseated").
    /// The Name column is as wide as the longest name (at least as wide as "Name").
    /// </summary>
    public static string FormatStudentList(IReadOnlyList<Student> students, SeatingResult result)
    {
        ArgumentNullException.ThrowIfNull(students);
        ArgumentNullException.ThrowIfNull(result);
        if (students.Count == 0)
        {
            return "  No students yet." + Environment.NewLine;
        }

        var seatById = new Dictionary<int, string>();
        for (int r = 0; r < result.Seats.GetLength(0); r++)
        {
            for (int c = 0; c < result.Seats.GetLength(1); c++)
            {
                if (result.Seats[r, c] is Student student)
                {
                    seatById[student.Id] = SeatLabel(r, c);
                }
            }
        }

        Student[] byId = [.. students];
        HybridSort.Sort(byId.AsSpan(), IdComparer.Instance);

        int idWidth = "Id".Length;
        int nameWidth = "Name".Length;
        foreach (Student student in byId)
        {
            idWidth = Math.Max(idWidth, student.Id.ToString(CultureInfo.InvariantCulture).Length);
            nameWidth = Math.Max(nameWidth, student.Name.Length);
        }

        var text = new StringBuilder();
        AppendListRow(text, idWidth, nameWidth, "Id", "Name", "Height", "Type", "Seat");
        AppendListRow(text, idWidth, nameWidth, new string('-', idWidth), new string('-', nameWidth),
            "------", "-------", "--------");
        foreach (Student student in byId)
        {
            AppendListRow(text, idWidth, nameWidth, student.Id.ToString(CultureInfo.InvariantCulture),
                student.Name, $"{student.HeightCm} cm", TypeLabel(student),
                seatById.TryGetValue(student.Id, out string? seat) ? seat : "Unseated");
        }
        return text.ToString();
    }

    private static string TypeLabel(Student student) => student.IsSpecialCase ? "SPECIAL" : "Normal";

    private static void AppendCell(StringBuilder line, string content) =>
        line.Append(' ').Append(content.PadRight(CellWidth)).Append(" |");

    private static void AppendListRow(StringBuilder text, int idWidth, int nameWidth, string id, string name,
        string height, string type, string seat)
    {
        text.Append("  ").Append(id.PadRight(idWidth)).Append("  ")
            .Append(name.PadRight(nameWidth)).Append("  ")
            .Append(height.PadRight(6)).Append("  ")
            .Append(type.PadRight(7)).Append("  ")
            .AppendLine(seat);
    }

    private sealed class IdComparer : IComparer<Student>
    {
        public static readonly IdComparer Instance = new();

        public int Compare(Student x, Student y) => x.Id.CompareTo(y.Id);
    }
}
