using BenchmarkDotNet.Attributes;
using ClassroomSeating.Core;

namespace ClassroomSeating.Benchmarks;

/// <summary>The shape of the input array.</summary>
public enum InputKind
{
    /// <summary>Random heights and shuffled ids (fixed seed).</summary>
    Random,

    /// <summary>Already sorted by height, then id.</summary>
    Sorted,
}

/// <summary>Compares HybridSort with Array.Sort on Student arrays using StudentComparer.</summary>
[ShortRunJob]
[MemoryDiagnoser]
public class SortBenchmarks
{
    private const int Seed = 42;

    private Student[] _input = [];
    private Student[] _work = [];

    /// <summary>Number of students in the array.</summary>
    [Params(1_000, 10_000, 100_000)]
    public int Size { get; set; }

    /// <summary>Random or already sorted input.</summary>
    [Params(InputKind.Random, InputKind.Sorted)]
    public InputKind Input { get; set; }

    /// <summary>Builds the input once per parameter set.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(Seed);
        int[] ids = new int[Size];
        for (int i = 0; i < Size; i++)
        {
            ids[i] = i + 1;
        }
        random.Shuffle(ids);

        _input = new Student[Size];
        for (int i = 0; i < Size; i++)
        {
            _input[i] = new Student(ids[i], "Student", random.Next(120, 201), random.Next(4) == 0);
        }
        if (Input == InputKind.Sorted)
        {
            Array.Sort(_input, StudentComparer.Instance);
        }
        _work = new Student[Size];
    }

    /// <summary>Copies the input, then sorts it with Array.Sort (introsort).</summary>
    [Benchmark(Baseline = true)]
    public Student ArraySort()
    {
        _input.CopyTo(_work, 0);
        Array.Sort(_work, StudentComparer.Instance);
        return _work[0];
    }

    /// <summary>Copies the input, then sorts it with HybridSort.</summary>
    [Benchmark]
    public Student HybridSortStudents()
    {
        _input.CopyTo(_work, 0);
        HybridSort.Sort(_work.AsSpan(), StudentComparer.Instance);
        return _work[0];
    }
}
