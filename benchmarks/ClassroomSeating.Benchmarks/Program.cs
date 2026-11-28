using BenchmarkDotNet.Running;
using ClassroomSeating.Benchmarks;

// Run in Release: dotnet run -c Release --project benchmarks/ClassroomSeating.Benchmarks
BenchmarkRunner.Run<SortBenchmarks>(args: args);
