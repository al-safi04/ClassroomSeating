using System.Text;
using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class StudentCsvReaderTests
{
    private static CsvReadResult Read(string text) => StudentCsvReader.Read(new StringReader(text));

    private static CsvReadResult ReadLines(params string[] lines) => Read(string.Join("\r\n", lines));

    /// <summary>Finds a file by walking up from the test output folder to the repository root.</summary>
    internal static string RepoFile(string relativePath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ClassroomSeating.sln")))
            {
                return Path.Combine(dir.FullName, relativePath);
            }
        }
        throw new InvalidOperationException("Repository root not found.");
    }

    [Fact]
    public void ValidFile_ReturnsStudentsInFileOrder()
    {
        CsvReadResult result = ReadLines(
            "Id,Name,HeightCm,IsSpecialCase",
            "2,Lina,140,true",
            "1,Omar,138,false");

        Assert.False(result.IsRejected);
        Assert.Empty(result.Errors);
        Assert.Equal([new Student(2, "Lina", 140, true), new Student(1, "Omar", 138, false)], result.Students);
    }

    [Fact]
    public void Utf8Bom_IsIgnored()
    {
        byte[] bytes = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("Id,Name,HeightCm,IsSpecialCase\n1,Lina,140,no\n")];

        // A reader that keeps the BOM as a character, and one that strips it.
        using var keepsBom = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        using var stripsBom = new StreamReader(new MemoryStream(bytes));

        Assert.Equal([new Student(1, "Lina", 140, false)], StudentCsvReader.Read(keepsBom).Students);
        Assert.Equal([new Student(1, "Lina", 140, false)], StudentCsvReader.Read(stripsBom).Students);
    }

    [Fact]
    public void SemicolonSeparator_IsDetected()
    {
        CsvReadResult result = ReadLines(
            "Id;Name;HeightCm;IsSpecialCase",
            "1;Lina;140;yes");

        Assert.Empty(result.Errors);
        Assert.Equal([new Student(1, "Lina", 140, true)], result.Students);
    }

    [Fact]
    public void ColumnsInAnyOrderAndCase_AreMatched()
    {
        CsvReadResult result = ReadLines(
            "isspecialcase, HEIGHTCM ,name,ID,Notes",
            "y,140,Lina,7,front row please");

        Assert.Empty(result.Errors);
        Assert.Equal([new Student(7, "Lina", 140, true)], result.Students);
    }

    [Fact]
    public void BlankLines_AreSkippedAndLineNumbersStillMatch()
    {
        CsvReadResult result = ReadLines(
            "",
            "Id,Name,HeightCm,IsSpecialCase",
            "1,Lina,140,true",
            "",
            "   ",
            ",,,",
            "2,Omar,20,false");

        Assert.Equal([new Student(1, "Lina", 140, true)], result.Students);
        CsvLineError error = Assert.Single(result.Errors);
        Assert.Equal(7, error.LineNumber);
    }

    [Fact]
    public void QuotedFieldsAndSpaces_AreCleaned()
    {
        CsvReadResult result = ReadLines(
            "\"Id\",\"Name\",\"HeightCm\",\"IsSpecialCase\"",
            "  \"1\" , \" Mary-Jane O'Neil \" ,\"150\", \"TRUE\" ",
            "2,\"Omar\",160,\"no\"");

        Assert.Empty(result.Errors);
        Assert.Equal([new Student(1, "Mary-Jane O'Neil", 150, true), new Student(2, "Omar", 160, false)], result.Students);
    }

    [Fact]
    public void QuotedField_KeepsTheSeparatorInsideAsOneField()
    {
        CsvReadResult result = ReadLines(
            "Id,Name,HeightCm,IsSpecialCase",
            "1,\"Smith, Anna\",170,no");

        CsvLineError error = Assert.Single(result.Errors);
        Assert.Equal(2, error.LineNumber);
        Assert.StartsWith("Name may contain only", error.Message, StringComparison.Ordinal); // not a field-count error
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("yes", true)]
    [InlineData("Yes", true)]
    [InlineData("y", true)]
    [InlineData("Y", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("no", false)]
    [InlineData("NO", false)]
    [InlineData("n", false)]
    [InlineData("N", false)]
    [InlineData("0", false)]
    public void IsSpecialCase_AllFormats_AreAccepted(string text, bool expected)
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", $"1,Lina,140,{text}");

        Assert.Empty(result.Errors);
        Assert.Equal(expected, Assert.Single(result.Students).IsSpecialCase);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("maybe")]
    [InlineData("")]
    public void IsSpecialCase_BadValue_IsAnError(string text)
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", $"1,Lina,140,{text}");

        Assert.Empty(result.Students);
        Assert.Equal("IsSpecialCase must be true/false, yes/no, y/n or 1/0.", Assert.Single(result.Errors).Message);
    }

    [Theory]
    [InlineData("49", "Height must be between 50 and 250.")]
    [InlineData("251", "Height must be between 50 and 250.")]
    [InlineData("tall", "Height must be a whole number of centimeters.")]
    [InlineData("150.5", "Height must be a whole number of centimeters.")]
    [InlineData("", "Height must be a whole number of centimeters.")]
    public void BadHeight_IsAnError(string height, string message)
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", $"1,Lina,{height},no");

        Assert.Empty(result.Students);
        Assert.Equal(new CsvLineError(2, message), Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ali2")]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcde")]
    public void BadName_UsesTheSameRulesAsTheMenu(string name)
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", $"1,{name},150,no");

        Assert.Empty(result.Students);
        Assert.Equal(StudentRules.ValidateName(name), Assert.Single(result.Errors).Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("99999999999")]
    public void BadId_IsAnError(string id)
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", $"{id},Lina,150,no");

        Assert.Equal("Id must be a positive whole number.", Assert.Single(result.Errors).Message);
    }

    [Fact]
    public void DuplicateId_SecondRowIsAnError()
    {
        CsvReadResult result = ReadLines(
            "Id,Name,HeightCm,IsSpecialCase",
            "5,Lina,140,no",
            "6,Omar,150,no",
            "5,Sara,160,no");

        Assert.Equal([new Student(5, "Lina", 140, false), new Student(6, "Omar", 150, false)], result.Students);
        Assert.Equal(new CsvLineError(4, "Id 5 is already used on line 2."), Assert.Single(result.Errors));
    }

    [Fact]
    public void SeveralProblemsInOneRow_AreAllReported()
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", "x,Ali2,10,maybe");

        string message = Assert.Single(result.Errors).Message;
        Assert.Contains("Id must be", message, StringComparison.Ordinal);
        Assert.Contains("Name may contain only", message, StringComparison.Ordinal);
        Assert.Contains("Height must be between", message, StringComparison.Ordinal);
        Assert.Contains("IsSpecialCase must be", message, StringComparison.Ordinal);
    }

    [Fact]
    public void WrongFieldCount_IsAnError()
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", "1,Lina,140", "2,Omar,150,no,extra");

        Assert.Equal(
            [new CsvLineError(2, "Expected 4 fields but found 3."), new CsvLineError(3, "Expected 4 fields but found 5.")],
            result.Errors);
    }

    [Fact]
    public void UnclosedQuote_IsAnError()
    {
        CsvReadResult result = ReadLines("Id,Name,HeightCm,IsSpecialCase", "1,\"Lina,140,no");

        Assert.Equal(new CsvLineError(2, "Unclosed quote."), Assert.Single(result.Errors));
    }

    [Fact]
    public void LineNumbers_CountTheHeaderAsLineOne()
    {
        CsvReadResult result = ReadLines(
            "Id,Name,HeightCm,IsSpecialCase", // line 1
            "1,Lina,140,no",                  // line 2
            "2,Omar,300,no",                  // line 3
            "3,Sara,150,no",                  // line 4
            "4,Dana,150,perhaps");            // line 5

        Assert.Equal([3, 5], result.Errors.Select(e => e.LineNumber));
        Assert.Equal(2, result.Students.Count);
    }

    [Theory]
    [InlineData("Id,Name,HeightCm", "Missing column: IsSpecialCase.")]
    [InlineData("Name,Height,Special", "Missing columns: Id, HeightCm, IsSpecialCase.")]
    public void MissingColumn_RejectsTheFile(string header, string expected)
    {
        CsvReadResult result = ReadLines(header, "1,Lina,140,no");

        Assert.True(result.IsRejected);
        Assert.Empty(result.Students);
        Assert.StartsWith("Line 1: " + expected, result.FileError, StringComparison.Ordinal);
        Assert.Contains("The header must contain Id, Name, HeightCm, IsSpecialCase.", result.FileError, StringComparison.Ordinal);
    }

    [Fact]
    public void DuplicateColumn_RejectsTheFile()
    {
        CsvReadResult result = ReadLines("Id,Name,name,HeightCm,IsSpecialCase", "1,A,B,140,no");

        Assert.Equal("Line 1: Column \"name\" appears more than once.", result.FileError);
    }

    [Theory]
    [InlineData("")]
    [InlineData("﻿")]
    [InlineData("\r\n  \r\n")]
    public void EmptyFile_IsRejected(string text)
    {
        Assert.Equal("The file is empty.", Read(text).FileError);
    }

    [Theory]
    [InlineData("Id,Name,HeightCm,IsSpecialCase")]
    [InlineData("Id,Name,HeightCm,IsSpecialCase\r\n\r\n,,,\r\n")]
    public void HeaderOnly_IsRejected(string text)
    {
        CsvReadResult result = Read(text);

        Assert.True(result.IsRejected);
        Assert.Equal("The file has a header but no student rows.", result.FileError);
    }

    [Fact]
    public void ExactlyMaxRows_IsAccepted()
    {
        CsvReadResult result = Read(BuildRows(StudentCsvReader.MaxDataRows));

        Assert.False(result.IsRejected);
        Assert.Equal(1000, result.Students.Count);
    }

    [Fact]
    public void MoreThanMaxRows_RejectsTheWholeFile()
    {
        CsvReadResult result = Read(BuildRows(StudentCsvReader.MaxDataRows + 1));

        Assert.True(result.IsRejected);
        Assert.Empty(result.Students);
        Assert.Equal("The file has more than 1000 student rows. Split it into smaller files.", result.FileError);
    }

    [Fact]
    public void SampleFile_HasNoErrors_AndFitsThirtyOfThirtyTwoInFiveBySix()
    {
        using var reader = new StreamReader(RepoFile(Path.Combine("samples", "students.csv")));
        CsvReadResult result = StudentCsvReader.Read(reader);

        Assert.False(result.IsRejected);
        Assert.Empty(result.Errors);
        Assert.Equal(32, result.Students.Count);
        Assert.Equal(6, result.Students.Count(s => s.IsSpecialCase));

        var classroom = new Classroom(5, 6);
        foreach (Student student in result.Students)
        {
            classroom.AddStudent(student);
        }
        SeatingResult seating = classroom.Arrange();

        Assert.Equal(30, seating.Seats.Cast<Student?>().Count(s => s is not null));
        Assert.Equal(2, seating.Unseated.Count);
    }

    private static string BuildRows(int count)
    {
        var text = new StringBuilder("Id,Name,HeightCm,IsSpecialCase\n");
        for (int i = 1; i <= count; i++)
        {
            text.Append(i).Append(",Student,150,no\n");
        }
        return text.ToString();
    }
}
