using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class StudentComparerTests
{
    private readonly StudentComparer _comparer = StudentComparer.Instance;

    [Fact]
    public void Compare_ShorterStudent_ComesFirst()
    {
        var shorter = new Student(2, "Ali", 140, false);
        var taller = new Student(1, "Sara", 160, false);

        Assert.True(_comparer.Compare(shorter, taller) < 0);
        Assert.True(_comparer.Compare(taller, shorter) > 0);
    }

    [Fact]
    public void Compare_SameHeight_OrdersByIdAscending()
    {
        var lowId = new Student(3, "Omar", 150, false);
        var highId = new Student(7, "Lina", 150, true);

        Assert.True(_comparer.Compare(lowId, highId) < 0);
        Assert.True(_comparer.Compare(highId, lowId) > 0);
    }

    [Fact]
    public void Compare_SameHeightAndId_IsZero()
    {
        var a = new Student(5, "Noor", 155, false);
        var b = new Student(5, "Noor", 155, false);

        Assert.Equal(0, _comparer.Compare(a, b));
    }
}
