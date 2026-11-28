using System.Globalization;
using ClassroomSeating.Core;

namespace ClassroomSeating.App;

/// <summary>Text menu for the classroom. Reads from a TextReader and writes to a TextWriter.</summary>
public sealed class ConsoleMenu
{
    /// <summary>Largest number of rows the menu accepts.</summary>
    public const int MaxRows = 100;

    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly bool _echoInput;

    /// <summary>Creates the menu with a default 4x4 classroom.</summary>
    /// <param name="input">Where user input is read from.</param>
    /// <param name="output">Where all text is written.</param>
    /// <param name="echoInput">Write each input line back (useful when input is piped).</param>
    public ConsoleMenu(TextReader input, TextWriter output, bool echoInput = false)
    {
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _echoInput = echoInput;
    }

    /// <summary>The current classroom.</summary>
    public Classroom Classroom { get; private set; } = new(4, 4);

    /// <summary>Runs the menu until the user chooses Exit or the input ends.</summary>
    public void Run()
    {
        try
        {
            while (true)
            {
                PrintMenu();
                string choice = ReadLine("Choose an option: ").Trim();
                _output.WriteLine();
                switch (choice)
                {
                    case "1": SetSize(); break;
                    case "2": AddStudent(); break;
                    case "3": RemoveStudent(); break;
                    case "4": _output.Write(SeatingFormatter.FormatSeating(Classroom.Arrange())); break;
                    case "5": _output.Write(SeatingFormatter.FormatStudentList(Classroom.Students, Classroom.Arrange())); break;
                    case "6": LoadSample(); break;
                    case "7": ImportCsv(); break;
                    case "0": _output.WriteLine("Goodbye."); return;
                    default: Error("Please choose a number from 0 to 7."); break;
                }
                _output.WriteLine();
            }
        }
        catch (EndOfInputException)
        {
            _output.WriteLine();
            _output.WriteLine("Input ended. Goodbye.");
        }
    }

    private void PrintMenu()
    {
        _output.WriteLine("=== Classroom Seating ===");
        _output.WriteLine(
            $"Classroom: {Classroom.Rows} x {Classroom.Columns} ({Classroom.Capacity} seats), students: {Classroom.Students.Count}");
        _output.WriteLine("1. Set classroom size");
        _output.WriteLine("2. Add student");
        _output.WriteLine("3. Remove student");
        _output.WriteLine("4. Show seating");
        _output.WriteLine("5. List students");
        _output.WriteLine("6. Load sample data");
        _output.WriteLine("7. Import students from CSV");
        _output.WriteLine("0. Exit");
    }

    private void SetSize()
    {
        int rows = ReadInt($"Rows (1-{MaxRows}): ", 1, MaxRows);
        int columns = ReadInt($"Columns (1-{SeatingFormatter.MaxColumns}): ", 1, SeatingFormatter.MaxColumns);
        Classroom.Resize(rows, columns);
        _output.WriteLine($"Classroom is now {rows} x {columns}. Seating rebuilt.");
        int extra = Classroom.Students.Count - Classroom.Capacity;
        if (extra > 0)
        {
            _output.WriteLine($"Note: {extra} student(s) do not fit and will be unseated.");
        }
    }

    private void AddStudent()
    {
        int id;
        while (true)
        {
            id = ReadInt("Id (positive number): ", 1, int.MaxValue);
            if (!Classroom.Contains(id)) break;
            Error($"A student with Id {id} already exists.");
        }

        string name;
        while (true)
        {
            name = ReadLine($"Name (letters, spaces, - and ', max {StudentRules.MaxNameLength}): ").Trim();
            string? error = StudentRules.ValidateName(name);
            if (error is null) break;
            Error(error);
        }

        int height = ReadInt(
            $"Height in cm ({Classroom.MinHeightCm}-{Classroom.MaxHeightCm}): ", Classroom.MinHeightCm, Classroom.MaxHeightCm);
        bool special = ReadYesNo("Special case? (y/n): ");

        Classroom.AddStudent(new Student(id, name, height, special));
        _output.WriteLine($"Added {name} (Id {id}). Seating rebuilt.");
    }

    private void RemoveStudent()
    {
        if (Classroom.Students.Count == 0)
        {
            Error("There are no students to remove.");
            return;
        }

        int id = ReadInt("Id to remove: ", 1, int.MaxValue);
        if (Classroom.RemoveStudent(id))
        {
            _output.WriteLine($"Removed student with Id {id}. Seating rebuilt.");
        }
        else
        {
            Error($"No student with Id {id}.");
        }
    }

    private void LoadSample()
    {
        if (!ConfirmReplace())
        {
            return;
        }

        Classroom = SampleData.CreateClassroom();
        _output.WriteLine(
            $"Loaded sample data: {SampleData.Rows} x {SampleData.Columns} classroom, {Classroom.Students.Count} students.");
    }

    private void ImportCsv()
    {
        string path = ReadLine("CSV file path: ").Trim();
        if (path.Length >= 2 && path[0] == '"' && path[^1] == '"')
        {
            path = path[1..^1].Trim(); // Windows "Copy as path" adds quotes
        }
        if (path.Length == 0)
        {
            Error("No path given.");
            return;
        }
        if (Directory.Exists(path))
        {
            Error($"\"{path}\" is a folder, not a file.");
            return;
        }
        if (!File.Exists(path))
        {
            Error($"File not found: {path}");
            return;
        }

        CsvReadResult result;
        try
        {
            using var reader = new StreamReader(path, detectEncodingFromByteOrderMarks: true);
            result = StudentCsvReader.Read(reader);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error($"The file cannot be read: {ex.Message}");
            return;
        }

        if (result.FileError is string fileError)
        {
            Error(fileError);
            return;
        }

        foreach (CsvLineError error in result.Errors)
        {
            _output.WriteLine($"Line {error.LineNumber}: {error.Message}");
        }
        int valid = result.Students.Count;
        if (valid == 0)
        {
            Error("No valid students in the file. Nothing was changed.");
            return;
        }

        if (result.Errors.Count > 0)
        {
            if (Classroom.Students.Count > 0)
            {
                _output.WriteLine($"Note: the {Classroom.Students.Count} current students will be replaced.");
            }
            if (!ReadYesNo($"{valid} valid students, {result.Errors.Count} lines skipped. Import? (y/n): "))
            {
                _output.WriteLine("Cancelled. Nothing was changed.");
                return;
            }
        }
        else
        {
            _output.WriteLine($"{valid} valid students found.");
            if (!ConfirmReplace())
            {
                return;
            }
        }

        var classroom = new Classroom(Classroom.Rows, Classroom.Columns);
        foreach (Student student in result.Students)
        {
            classroom.AddStudent(student);
        }
        Classroom = classroom;
        _output.WriteLine($"Imported {valid} students. Seating rebuilt.");
        if (valid > Classroom.Capacity)
        {
            _output.WriteLine(
                $"Classroom is {Classroom.Rows}x{Classroom.Columns} ({Classroom.Capacity} seats) for {valid} students. "
                + "Use option 1 to resize.");
        }
    }

    // Asks before existing students are replaced. Returns true when there is nothing to replace.
    private bool ConfirmReplace()
    {
        int count = Classroom.Students.Count;
        if (count == 0 || ReadYesNo($"This will replace {count} students. Continue? (y/n): "))
        {
            return true;
        }

        _output.WriteLine("Cancelled. Nothing was changed.");
        return false;
    }

    private int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            string text = ReadLine(prompt).Trim();
            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value)
                && value >= min && value <= max)
            {
                return value;
            }
            Error(max == int.MaxValue
                ? $"Please enter a whole number of at least {min}."
                : $"Please enter a whole number from {min} to {max}.");
        }
    }

    private bool ReadYesNo(string prompt)
    {
        while (true)
        {
            switch (ReadLine(prompt).Trim().ToUpperInvariant())
            {
                case "Y" or "YES": return true;
                case "N" or "NO": return false;
                default: Error("Please enter y or n."); break;
            }
        }
    }

    private string ReadLine(string prompt)
    {
        _output.Write(prompt);
        string? line = _input.ReadLine() ?? throw new EndOfInputException();
        if (_echoInput)
        {
            _output.WriteLine(line);
        }
        return line;
    }

    private void Error(string message) => _output.WriteLine("Error: " + message);

    private sealed class EndOfInputException : Exception
    {
    }
}
