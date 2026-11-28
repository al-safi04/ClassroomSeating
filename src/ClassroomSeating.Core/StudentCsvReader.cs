using System.Globalization;
using System.Text;

namespace ClassroomSeating.Core;

/// <summary>A problem with one line of a CSV file.</summary>
/// <param name="LineNumber">1-based line number; the header is line 1 (same as the Excel row).</param>
/// <param name="Message">Short reason the line was skipped.</param>
public sealed record CsvLineError(int LineNumber, string Message);

/// <summary>The outcome of reading a student CSV file.</summary>
/// <param name="Students">Valid students in file order.</param>
/// <param name="Errors">Lines that were skipped and why.</param>
/// <param name="FileError">
/// Set when the whole file is rejected (empty, bad header, no rows, too many rows).
/// Then <paramref name="Students"/> and <paramref name="Errors"/> are empty.
/// </param>
public sealed record CsvReadResult(
    IReadOnlyList<Student> Students, IReadOnlyList<CsvLineError> Errors, string? FileError)
{
    /// <summary>True when the whole file was rejected.</summary>
    public bool IsRejected => FileError is not null;

    internal static CsvReadResult Rejected(string message) => new([], [], message);
}

/// <summary>
/// Reads students from CSV text with the header <c>Id, Name, HeightCm, IsSpecialCase</c>.
/// </summary>
/// <remarks>
/// Column names are matched case-insensitively and may be in any order; extra columns are ignored.
/// The separator is "," or ";" and is detected from the header. A UTF-8 BOM, blank lines, spaces
/// around fields and surrounding double quotes are ignored. Each row is checked with the same rules
/// as the menu. Bad rows are reported and skipped; the good rows are returned.
/// </remarks>
public static class StudentCsvReader
{
    /// <summary>Largest number of data rows accepted in one file.</summary>
    public const int MaxDataRows = 1000;

    private const string IdColumn = "Id";
    private const string NameColumn = "Name";
    private const string HeightColumn = "HeightCm";
    private const string SpecialColumn = "IsSpecialCase";
    private static readonly string[] RequiredColumns = [IdColumn, NameColumn, HeightColumn, SpecialColumn];

    /// <summary>Reads all students from <paramref name="reader"/>. Does not close the reader.</summary>
    public static CsvReadResult Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        int lineNumber = 0;
        string? headerLine = null;
        while (reader.ReadLine() is string line)
        {
            lineNumber++;
            if (lineNumber == 1)
            {
                line = line.TrimStart('﻿');
            }
            if (!string.IsNullOrWhiteSpace(line))
            {
                headerLine = line;
                break;
            }
        }
        if (headerLine is null)
        {
            return CsvReadResult.Rejected("The file is empty.");
        }

        char separator = DetectSeparator(headerLine);
        if (!TrySplit(headerLine, separator, out List<string> headerFields))
        {
            return CsvReadResult.Rejected($"Line {lineNumber}: the header has an unclosed quote.");
        }
        if (!TryMapColumns(headerFields, out Dictionary<string, int> columns, out string? headerError))
        {
            return CsvReadResult.Rejected($"Line {lineNumber}: {headerError}");
        }

        var students = new List<Student>();
        var errors = new List<CsvLineError>();
        var idLines = new Dictionary<int, int>();
        int dataRows = 0;
        while (reader.ReadLine() is string line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }
            bool closed = TrySplit(line, separator, out List<string> fields);
            if (closed && fields.TrueForAll(f => f.Length == 0))
            {
                continue; // a row of empty cells, e.g. ",,," saved by a spreadsheet
            }
            if (++dataRows > MaxDataRows)
            {
                return CsvReadResult.Rejected(
                    $"The file has more than {MaxDataRows} student rows. Split it into smaller files.");
            }
            if (!closed)
            {
                errors.Add(new CsvLineError(lineNumber, "Unclosed quote."));
                continue;
            }
            if (fields.Count != headerFields.Count)
            {
                errors.Add(new CsvLineError(lineNumber,
                    $"Expected {headerFields.Count} fields but found {fields.Count}."));
                continue;
            }

            string? error = ParseRow(fields, columns, out Student student);

            // Every Id that parses is remembered, even on a bad row, so the file never holds an Id twice.
            if (TryParseId(fields[columns[IdColumn]], out int id))
            {
                if (idLines.TryGetValue(id, out int firstLine))
                {
                    string duplicate = $"Id {id} is already used on line {firstLine}.";
                    error = error is null ? duplicate : error + " " + duplicate;
                }
                else
                {
                    idLines.Add(id, lineNumber);
                }
            }

            if (error is null)
            {
                students.Add(student);
            }
            else
            {
                errors.Add(new CsvLineError(lineNumber, error));
            }
        }

        if (dataRows == 0)
        {
            return CsvReadResult.Rejected("The file has a header but no student rows.");
        }
        return new CsvReadResult(students, errors, null);
    }

    /// <summary>Parses a yes/no value: true/false, yes/no, y/n or 1/0, any case.</summary>
    public static bool TryParseBool(string text, out bool value)
    {
        switch (text.Trim().ToUpperInvariant())
        {
            case "TRUE" or "YES" or "Y" or "1":
                value = true;
                return true;
            case "FALSE" or "NO" or "N" or "0":
                value = false;
                return true;
            default:
                value = false;
                return false;
        }
    }

    private static char DetectSeparator(string header)
    {
        int commas = 0, semicolons = 0;
        foreach (char c in header)
        {
            if (c == ',') commas++;
            else if (c == ';') semicolons++;
        }
        return semicolons > commas ? ';' : ',';
    }

    private static bool TryMapColumns(List<string> header, out Dictionary<string, int> columns, out string? error)
    {
        columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        error = null;
        for (int i = 0; i < header.Count; i++)
        {
            string name = header[i];
            if (!Array.Exists(RequiredColumns, c => string.Equals(c, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue; // extra columns are allowed and ignored
            }
            if (!columns.TryAdd(name, i))
            {
                error = $"Column \"{name}\" appears more than once.";
                return false;
            }
        }

        Dictionary<string, int> found = columns;
        string[] missing = Array.FindAll(RequiredColumns, c => !found.ContainsKey(c));
        if (missing.Length > 0)
        {
            error = $"Missing column{(missing.Length > 1 ? "s" : "")}: {string.Join(", ", missing)}. "
                + $"The header must contain {string.Join(", ", RequiredColumns)}.";
            return false;
        }
        return true;
    }

    // Returns null if the row is valid, otherwise all problems found in it.
    private static string? ParseRow(List<string> fields, Dictionary<string, int> columns, out Student student)
    {
        student = default;
        var problems = new List<string>();

        if (!TryParseId(fields[columns[IdColumn]], out int id))
        {
            problems.Add("Id must be a positive whole number.");
        }

        string name = fields[columns[NameColumn]];
        if (StudentRules.ValidateName(name) is string nameError)
        {
            problems.Add(nameError);
        }

        string heightText = fields[columns[HeightColumn]];
        if (!int.TryParse(heightText, NumberStyles.None, CultureInfo.InvariantCulture, out int height))
        {
            problems.Add("Height must be a whole number of centimeters.");
        }
        else if (height is < Classroom.MinHeightCm or > Classroom.MaxHeightCm)
        {
            problems.Add($"Height must be between {Classroom.MinHeightCm} and {Classroom.MaxHeightCm}.");
        }

        if (!TryParseBool(fields[columns[SpecialColumn]], out bool special))
        {
            problems.Add("IsSpecialCase must be true/false, yes/no, y/n or 1/0.");
        }

        if (problems.Count > 0)
        {
            return string.Join(" ", problems);
        }
        student = new Student(id, name, height, special);
        return null;
    }

    private static bool TryParseId(string text, out int id) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;

    // Splits one line on the separator, keeping separators inside double quotes.
    // Each field is trimmed and loses its surrounding quotes ("" inside quotes becomes ").
    private static bool TrySplit(string line, char separator, out List<string> fields)
    {
        fields = [];
        var field = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                inQuotes = !inQuotes;
                field.Append(c);
            }
            else if (c == separator && !inQuotes)
            {
                fields.Add(CleanField(field.ToString()));
                field.Clear();
            }
            else
            {
                field.Append(c);
            }
        }
        fields.Add(CleanField(field.ToString()));
        return !inQuotes;
    }

    private static string CleanField(string raw)
    {
        string text = raw.Trim();
        if (text.Length >= 2 && text[0] == '"' && text[^1] == '"')
        {
            text = text[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal).Trim();
        }
        return text;
    }
}
