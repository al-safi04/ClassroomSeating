namespace ClassroomSeating.Core;

/// <summary>A student to be seated in the classroom.</summary>
/// <param name="Id">Unique student id.</param>
/// <param name="Name">Display name.</param>
/// <param name="HeightCm">Height in centimeters.</param>
/// <param name="IsSpecialCase">True if the student needs a priority seat.</param>
public readonly record struct Student(int Id, string Name, int HeightCm, bool IsSpecialCase);
