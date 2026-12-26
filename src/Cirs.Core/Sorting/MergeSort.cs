using Cirs.Core.DataStructures;

namespace Cirs.Core.Sorting;

// Stable O(n log n) sort using O(n) extra space. Equal items keep their original order.
public static class MergeSort
{
    public static void Sort<T>(DynamicArray<T> items, Comparison<T> compare)
    {
        var buffer = new T[items.Count];
        Sort(items, buffer, 0, items.Count, compare);
    }

    // Sorts the items from start up to, but not including, end.
    private static void Sort<T>(DynamicArray<T> items, T[] buffer, int start, int end, Comparison<T> compare)
    {
        if (end - start < 2) return;

        int middle = (start + end) / 2;
        Sort(items, buffer, start, middle, compare);
        Sort(items, buffer, middle, end, compare);

        int left = start, right = middle;
        for (int i = start; i < end; i++)
        {
            bool takeLeft = right >= end || (left < middle && compare(items[left], items[right]) <= 0);
            buffer[i] = takeLeft ? items[left++] : items[right++];
        }
        for (int i = start; i < end; i++) items[i] = buffer[i];
    }
}
