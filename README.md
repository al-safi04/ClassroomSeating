# Classroom Seating

[![CI](https://github.com/al-safi04/ClassroomSeating/actions/workflows/ci.yml/badge.svg)](https://github.com/al-safi04/ClassroomSeating/actions/workflows/ci.yml)

A C# console app that seats students in a classroom by height, with priority seats for special-case students.

نظام لترتيب جلوس الطلاب في القاعة حسب الطول، مع أولوية لضعاف النظر والسمع.

Based on my Algorithms course project.

## Features

- Classroom of R rows and C columns. Row 1 is the front, next to the board.
- Shorter students sit in front, taller students sit in the back.
- Special-case students (for example, weak vision or hearing) get seats before everyone else.
- Add, remove and list students. Every change rebuilds the whole seating.
- Resize the classroom. Students who do not fit are listed as unseated.
- Import students from a CSV file. Bad rows are reported and skipped.
- Built-in sample data (a 4x4 class with 16 students).
- Hand-written hybrid sort (Quick Sort + Insertion Sort). No `Array.Sort` or LINQ `OrderBy` in the app.
- The same input always gives the same seating. Students are ordered by height, then by Id.

## How it works

### Seating rules

1. **Special students sit on the edge columns.** They are sorted shortest first and placed in this
   order: row 1 left, row 1 right, row 2 left, row 2 right, and so on to the back. A tall special
   student on an edge does not block the middle of the room. When both edge columns are full, the
   next students move one column inward on each side.
2. **Normal students fill the remaining seats row by row, shortest first.** Each row takes the next
   shortest normal students, one per empty seat. Unused edge seats are filled too, so no seat is wasted.
3. **The tallest normal student of a row sits behind a special student.** Inside a row, a seat with a
   special student directly in front of it gets the tallest normal student of that row. If there are
   several such seats, the tallest normal sits behind the tallest special. The other normal students
   of the row sit left to right, shortest first.

Example with the 4x4 sample data (S = special, N = normal, heights in cm):

```
           FRONT (board)
        C1     C2     C3     C4
  R1   S 140  N 138  N 147  S 145
  R2   S 165  N 150  N 152  S 172
  R3   S 180  N 155  N 158  N 160
  R4   N 178  N 162  N 168  N 175
```

The 5 special students take the edge seats from the front: C1 and C4 in rows 1 and 2, then C1 in
row 3. The 11 normal students fill the rest row by row. In row 3, the 160 cm student sits in C4,
behind the 172 cm special student. In row 4, the 178 cm student sits in C1, behind the 180 cm
special student.

### Hybrid sort

Both groups of students are sorted with `HybridSort`, a hand-written sort:

- **Quick Sort** with a **median-of-three** pivot (first, middle and last item). This avoids the
  worst case on input that is already sorted or reverse sorted.
- **Insertion Sort** for ranges of 16 items or fewer. It is faster than Quick Sort on small ranges.
- **Smaller-partition recursion.** After each partition, the sort recurses on the smaller side and
  loops on the larger side. This keeps the stack depth at O(log n).

The comparer orders students by height, then by Id, so the order is total and deterministic.

## Complexity

n = number of students, R x C = number of seats.

| Part | Time | Extra memory |
|------|------|--------------|
| Sorting (`HybridSort`) | O(n log n) average, O(n^2) worst case | O(log n) stack |
| Seating (after sorting) | O(R x C) | O(R x C) for the result grid |

## Sample output

The "Show seating" output for the 4x4 sample data (menu option 6, then option 4):

```
                         FRONT (Board)

          C1             C2             C3             C4
     +--------------+--------------+--------------+--------------+
  R1 | Lina         | Omar         | Sara         | Yousef       |
     | 140 cm       | 138 cm       | 147 cm       | 145 cm       |
     | SPECIAL   #1 | Normal    #6 | Normal    #7 | SPECIAL   #2 |
     +--------------+--------------+--------------+--------------+
  R2 | Hadi         | Rami         | Dana         | Noor         |
     | 165 cm       | 150 cm       | 152 cm       | 172 cm       |
     | SPECIAL   #3 | Normal    #8 | Normal    #9 | SPECIAL   #4 |
     +--------------+--------------+--------------+--------------+
  R3 | Zaid         | Maya         | Ali          | Huda         |
     | 180 cm       | 155 cm       | 158 cm       | 160 cm       |
     | SPECIAL   #5 | Normal   #10 | Normal   #11 | Normal   #12 |
     +--------------+--------------+--------------+--------------+
  R4 | Faris        | Tariq        | Rana         | Sami         |
     | 178 cm       | 162 cm       | 168 cm       | 175 cm       |
     | Normal   #13 | Normal   #14 | Normal   #15 | Normal   #16 |
     +--------------+--------------+--------------+--------------+

  #n = placement order (special students first, then normal)
  Seated: 16/16   Special: 5   Normal: 11   Unseated: 0
```

## Getting started

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Clone and run

```
git clone https://github.com/al-safi04/ClassroomSeating.git
cd ClassroomSeating
dotnet run --project src/ClassroomSeating.App
```

The app shows a numbered menu. Choose 6 to load the sample data, then 4 to show the seating.

### Run with samples/students.csv

`samples/students.csv` has 32 students. The default classroom is 4x4 (16 seats), so resize it first:

1. Choose 1 (Set classroom size) and enter 5 rows and 7 columns (35 seats).
2. Choose 7 (Import students from CSV) and enter `samples/students.csv`.
3. Choose 4 (Show seating).

If the classroom is too small, the extra students are listed as unseated.

### CSV format

The first line is the header. Example:

```
Id,Name,HeightCm,IsSpecialCase
1,Emma Johnson,136,true
2,Liam Smith,152,false
3,Noah Williams,184,yes
```

- Columns can be in any order and their names are not case-sensitive. Extra columns are ignored.
- The separator is a comma or a semicolon. It is detected from the header.
- Accepted `IsSpecialCase` values (any case): `true`/`false`, `yes`/`no`, `y`/`n`, `1`/`0`.
- Importing replaces the current students. The app asks before it does that.

## Tests

```
dotnet test
```

The tests use xUnit and cover:

- **Unit tests** for the sort, the comparer, the seating rules, add/remove/resize, name rules and the CSV reader.
  The sort is checked on empty, single-item, duplicate, sorted, reverse sorted and random arrays,
  compared with `Array.Sort` as a reference.
- **Exact-output tests** that compare the console menu and the seating view with the expected text.
- **Property tests** that build random classrooms from fixed seeds and check the rules on every
  result: normal students stay ordered by height from row to row, and the seats behind special
  students get the tallest normal students of their row.

## Benchmarks

`HybridSort` was compared with `Array.Sort` using BenchmarkDotNet, on 1,000, 10,000 and 100,000
students (random and already sorted input). The two sorts perform about the same. The run used the
short job (3 measured iterations), so the error margins are wide and small differences are noise.
Full results and the command to run them: [docs/benchmarks.md](docs/benchmarks.md).

## Input validation and safety

- **Names:** English letters, spaces, hyphen and apostrophe only, at least one letter, at most 30 characters.
- **Heights:** whole numbers from 50 to 250 cm.
- **Ids:** positive whole numbers, unique in the classroom and in each CSV file.
- **Menu input:** numbers are checked against their range. Invalid input is asked again.
- **CSV limits:** at most 1000 student rows per file. Larger files are rejected. Rows with errors
  are reported with their line number and skipped. The good rows can still be imported.
- **Classroom size:** 1 to 100 rows and 1 to 7 columns in the console.
- The app has no network access and stores no data. Students live in memory only and are gone when the app exits.

## Project structure

```
src/
  ClassroomSeating.Core/        Models, sorting, seating rules, CSV reader (all logic)
  ClassroomSeating.App/         Console menu, text output, sample data
tests/
  ClassroomSeating.Tests/       xUnit tests
benchmarks/
  ClassroomSeating.Benchmarks/  BenchmarkDotNet: HybridSort vs Array.Sort
samples/
  students.csv                  32 example students
docs/
  benchmarks.md                 Benchmark results
```

## Known limitations

1. Front corner seats see the board at an angle.
2. A tall special student on an edge can block the student behind them in the same edge column.
3. When special students exceed the edge seats, they move to inner columns.
4. A normal student behind a special student is the tallest normal of that row, but can still be
   shorter than the special student in front. Rows are filled by height first. This is the cost
   of giving special students front seats.
5. The console view supports up to 7 columns (111 characters, fits a 120-wide window). The core library has no limit.

## Future work

- Export the seating to a file.
- Introsort fallback for a guaranteed O(n log n) worst case.
- Separate handling for vision and hearing needs.
- Compact view for wider classrooms.

## License

MIT. See [LICENSE](LICENSE).
