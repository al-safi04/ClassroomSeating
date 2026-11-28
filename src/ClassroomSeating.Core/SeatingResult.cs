namespace ClassroomSeating.Core;

/// <summary>The outcome of arranging a classroom.</summary>
/// <param name="Seats">The seat matrix [row, column]; row 0 is the front. Empty seats are null.</param>
/// <param name="Unseated">Students who did not fit, specials first, each group shortest first.</param>
public sealed record SeatingResult(Student?[,] Seats, IReadOnlyList<Student> Unseated);
