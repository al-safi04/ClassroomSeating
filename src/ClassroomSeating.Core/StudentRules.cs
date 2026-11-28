namespace ClassroomSeating.Core;

/// <summary>Input rules for student data entered by a user.</summary>
public static class StudentRules
{
    /// <summary>Longest allowed name.</summary>
    public const int MaxNameLength = 30;

    /// <summary>
    /// Checks a name: English letters, spaces, hyphen and apostrophe only, at least one letter,
    /// at most <see cref="MaxNameLength"/> characters after trimming.
    /// </summary>
    /// <returns>Null if the name is valid, otherwise a short error message.</returns>
    public static string? ValidateName(string? name)
    {
        string trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return "Name must not be empty.";
        }
        if (trimmed.Length > MaxNameLength)
        {
            return $"Name must be at most {MaxNameLength} characters.";
        }

        bool hasLetter = false;
        foreach (char c in trimmed)
        {
            if (char.IsAsciiLetter(c))
            {
                hasLetter = true;
            }
            else if (c is not (' ' or '-' or '\''))
            {
                return "Name may contain only English letters, spaces, hyphen and apostrophe.";
            }
        }

        return hasLetter ? null : "Name must contain at least one letter.";
    }
}
