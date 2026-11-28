# Sorting Benchmarks

`HybridSort` (Quick Sort with median-of-three pivot, Insertion Sort below 16 items) compared with
`Array.Sort` on `Student[]` arrays, both using `StudentComparer` (height, then Id).

- Sizes: 1,000 / 10,000 / 100,000 students.
- Inputs: random (fixed seed 42, heights 120-200 cm, shuffled Ids) and already sorted.
- Each benchmark first copies the input into a preallocated work array, so both methods pay the same copy cost.
- Job: BenchmarkDotNet `ShortRun` (1 launch, 3 warmup, 3 measured iterations) with `MemoryDiagnoser`.

Run it yourself (Release build):

```
dotnet run -c Release --project benchmarks/ClassroomSeating.Benchmarks
```

## Machine

```
BenchmarkDotNet v0.15.8, Windows 10 (10.0.19045.6466/22H2/2022Update)
Intel Core i7-7500U CPU 2.70GHz (Max: 2.90GHz) (Kaby Lake), 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.401
  [Host]   : .NET 10.0.12 (10.0.12, 10.0.1226.42308), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.12 (10.0.12, 10.0.1226.42308), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  WarmupCount=3
```

## Results

| Method             | Size   | Input  | Mean         | Error        | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |------- |------- |-------------:|-------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ArraySort          | 1000   | Random |    103.16 us |     1.830 us |   0.100 us |  1.00 |    0.00 |      - |      64 B |        1.00 |
| HybridSortStudents | 1000   | Random |    104.97 us |    20.142 us |   1.104 us |  1.02 |    0.01 |      - |         - |        0.00 |
|                    |        |        |              |              |            |       |         |        |           |             |
| ArraySort          | 1000   | Sorted |     19.88 us |     3.536 us |   0.194 us |  1.00 |    0.01 | 0.0305 |      64 B |        1.00 |
| HybridSortStudents | 1000   | Sorted |     19.19 us |     4.701 us |   0.258 us |  0.97 |    0.01 |      - |         - |        0.00 |
|                    |        |        |              |              |            |       |         |        |           |             |
| ArraySort          | 10000  | Random |  1,367.29 us |   175.574 us |   9.624 us |  1.00 |    0.01 |      - |      64 B |        1.00 |
| HybridSortStudents | 10000  | Random |  1,426.45 us |    58.275 us |   3.194 us |  1.04 |    0.01 |      - |         - |        0.00 |
|                    |        |        |              |              |            |       |         |        |           |             |
| ArraySort          | 10000  | Sorted |    312.01 us |    87.919 us |   4.819 us |  1.00 |    0.02 |      - |      64 B |        1.00 |
| HybridSortStudents | 10000  | Sorted |    336.77 us |    91.297 us |   5.004 us |  1.08 |    0.02 |      - |         - |        0.00 |
|                    |        |        |              |              |            |       |         |        |           |             |
| ArraySort          | 100000 | Random | 17,980.78 us | 8,569.777 us | 469.738 us |  1.00 |    0.03 |      - |      64 B |        1.00 |
| HybridSortStudents | 100000 | Random | 17,476.06 us | 2,666.427 us | 146.156 us |  0.97 |    0.02 |      - |         - |        0.00 |
|                    |        |        |              |              |            |       |         |        |           |             |
| ArraySort          | 100000 | Sorted |  4,707.17 us | 1,204.786 us |  66.038 us |  1.00 |    0.02 |      - |      64 B |        1.00 |
| HybridSortStudents | 100000 | Sorted |  3,752.77 us | 1,728.703 us |  94.756 us |  0.80 |    0.02 |      - |         - |        0.00 |

## What the results mean

On this machine the two sorts are about equally fast: `HybridSort` is between 8% slower and 3% faster
in five of the six cases, and 20% faster only on 100,000 already sorted students. `Array.Sort` is an
optimized introsort, but with a custom `IComparer` most of the time goes into the comparer calls,
which both methods make in the same way, so the hand-written sort can keep up. This is a ShortRun job
with only 3 measured iterations, so the error bars are wide (up to about 50% for 100,000 random
`ArraySort`) and differences of a few percent are within noise; `HybridSort` also has no introsort
fallback, so unlike `Array.Sort` it has no guaranteed O(n log n) worst case.
