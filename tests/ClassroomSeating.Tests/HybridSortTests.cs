using ClassroomSeating.Core;

namespace ClassroomSeating.Tests;

public class HybridSortTests
{
    private static readonly IComparer<int> IntComparer = Comparer<int>.Default;

    private static void AssertSortsLikeArraySort(int[] input)
    {
        int[] expected = (int[])input.Clone();
        Array.Sort(expected, IntComparer);

        int[] actual = (int[])input.Clone();
        HybridSort.Sort(actual.AsSpan(), IntComparer);

        Assert.Equal(expected, actual);
    }

    private static int[] RandomArray(int size, int seed, int maxValue = int.MaxValue)
    {
        var random = new Random(seed);
        var items = new int[size];
        for (int i = 0; i < size; i++)
        {
            items[i] = random.Next(maxValue);
        }
        return items;
    }

    [Fact]
    public void Sort_Empty_DoesNothing()
    {
        int[] items = [];

        HybridSort.Sort(items.AsSpan(), IntComparer);

        Assert.Empty(items);
    }

    [Fact]
    public void Sort_OneItem_StaysTheSame()
    {
        int[] items = [42];

        HybridSort.Sort(items.AsSpan(), IntComparer);

        Assert.Equal([42], items);
    }

    [Fact]
    public void Sort_TwoItems_AreOrdered()
    {
        int[] items = [9, 3];

        HybridSort.Sort(items.AsSpan(), IntComparer);

        Assert.Equal([3, 9], items);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(1_000)]
    public void Sort_AlreadySorted_StaysSorted(int size)
    {
        AssertSortsLikeArraySort(Enumerable.Range(0, size).ToArray());
    }

    [Theory]
    [InlineData(10)]
    [InlineData(1_000)]
    public void Sort_ReverseSorted_IsSorted(int size)
    {
        AssertSortsLikeArraySort(Enumerable.Range(0, size).Reverse().ToArray());
    }

    [Theory]
    [InlineData(10)]
    [InlineData(1_000)]
    public void Sort_AllEqual_StaysTheSame(int size)
    {
        AssertSortsLikeArraySort(Enumerable.Repeat(7, size).ToArray());
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(10_000, 2)]
    public void Sort_ManyDuplicates_IsSorted(int size, int seed)
    {
        AssertSortsLikeArraySort(RandomArray(size, seed, maxValue: 5));
    }

    [Theory]
    [InlineData(HybridSort.InsertionSortThreshold - 1)]
    [InlineData(HybridSort.InsertionSortThreshold)]
    [InlineData(HybridSort.InsertionSortThreshold + 1)]
    public void Sort_SizesAroundThreshold_AreSorted(int size)
    {
        AssertSortsLikeArraySort(RandomArray(size, seed: size));
        AssertSortsLikeArraySort(Enumerable.Range(0, size).Reverse().ToArray());
    }

    [Theory]
    [InlineData(50, 11)]
    [InlineData(1_000, 12)]
    [InlineData(10_000, 13)]
    [InlineData(100_000, 14)]
    public void Sort_RandomArray_MatchesArraySort(int size, int seed)
    {
        AssertSortsLikeArraySort(RandomArray(size, seed));
    }

    [Theory]
    [InlineData(1_000, 21)]
    [InlineData(100_000, 22)]
    public void Sort_RandomStudents_MatchesArraySort(int size, int seed)
    {
        var random = new Random(seed);
        var students = new Student[size];
        for (int i = 0; i < size; i++)
        {
            students[i] = new Student(i, $"S{i}", random.Next(120, 200), random.Next(10) == 0);
        }
        random.Shuffle(students);

        Student[] expected = (Student[])students.Clone();
        Array.Sort(expected, StudentComparer.Instance);

        HybridSort.Sort(students.AsSpan(), StudentComparer.Instance);

        Assert.Equal(expected, students);
    }

    [Fact]
    public void Sort_NullComparer_Throws()
    {
        int[] items = [2, 1];

        Assert.Throws<ArgumentNullException>(() => HybridSort.Sort(items.AsSpan(), null!));
    }
}
