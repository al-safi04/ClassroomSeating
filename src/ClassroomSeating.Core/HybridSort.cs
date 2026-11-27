namespace ClassroomSeating.Core;

/// <summary>Quick Sort (median-of-three pivot) that switches to Insertion Sort for small ranges.</summary>
public static class HybridSort
{
    /// <summary>Ranges with this many items or fewer are sorted with Insertion Sort.</summary>
    public const int InsertionSortThreshold = 16;

    /// <summary>Sorts the items in place using the given comparer.</summary>
    public static void Sort<T>(Span<T> items, IComparer<T> comparer)
    {
        ArgumentNullException.ThrowIfNull(comparer);
        SortRange(items, comparer);
    }

    private static void SortRange<T>(Span<T> items, IComparer<T> comparer)
    {
        // Recurse on the smaller side and loop on the larger one to keep stack depth O(log n).
        while (items.Length > InsertionSortThreshold)
        {
            int pivotIndex = Partition(items, comparer);
            Span<T> left = items[..pivotIndex];
            Span<T> right = items[(pivotIndex + 1)..];

            if (left.Length < right.Length)
            {
                SortRange(left, comparer);
                items = right;
            }
            else
            {
                SortRange(right, comparer);
                items = left;
            }
        }

        InsertionSort(items, comparer);
    }

    private static int Partition<T>(Span<T> items, IComparer<T> comparer)
    {
        int lo = 0;
        int hi = items.Length - 1;
        int mid = hi / 2;

        // Order first, middle and last so that items[lo] <= items[mid] <= items[hi].
        if (comparer.Compare(items[mid], items[lo]) < 0) Swap(items, lo, mid);
        if (comparer.Compare(items[hi], items[lo]) < 0) Swap(items, lo, hi);
        if (comparer.Compare(items[hi], items[mid]) < 0) Swap(items, mid, hi);

        // Park the pivot at hi - 1; items[lo] and the pivot act as sentinels for the scans.
        Swap(items, mid, hi - 1);
        T pivot = items[hi - 1];

        int i = lo;
        int j = hi - 1;
        while (true)
        {
            while (comparer.Compare(items[++i], pivot) < 0) { }
            while (comparer.Compare(pivot, items[--j]) < 0) { }
            if (i >= j) break;
            Swap(items, i, j);
        }

        Swap(items, i, hi - 1);
        return i;
    }

    private static void InsertionSort<T>(Span<T> items, IComparer<T> comparer)
    {
        for (int i = 1; i < items.Length; i++)
        {
            T current = items[i];
            int j = i - 1;
            while (j >= 0 && comparer.Compare(items[j], current) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }
            items[j + 1] = current;
        }
    }

    private static void Swap<T>(Span<T> items, int a, int b) => (items[a], items[b]) = (items[b], items[a]);
}
