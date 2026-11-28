namespace ClassroomSeating.Core;

/// <summary>The outcome of arranging a classroom.</summary>
/// <param name="Seats">The seat matrix [row, column]; row 0 is the front. Empty seats are null.</param>
/// <param name="Order">
/// The placement order of each seat [row, column], starting at 1. Special students come first
/// (#1..#k), then normal students (#k+1..) row by row, left to right. Empty seats are 0.
/// </param>
/// <param name="Unseated">Students who did not fit, specials first, each group shortest first.</param>
public sealed record SeatingResult(Student?[,] Seats, int[,] Order, IReadOnlyList<Student> Unseated);
