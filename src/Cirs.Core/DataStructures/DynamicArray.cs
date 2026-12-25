using System.Collections;

namespace Cirs.Core.DataStructures;

// A growing list kept in a raw array. When the array fills up we double it.
// Get/set by index is O(1), adding at the end is O(1) amortized.
public class DynamicArray<T> : IEnumerable<T>
{
    private T[] _items;

    public DynamicArray(int capacity = 4)
    {
        _items = new T[capacity < 1 ? 1 : capacity];
    }

    public int Count { get; private set; }
    public int Capacity => _items.Length;

    public T this[int index]
    {
        get { CheckIndex(index); return _items[index]; }
        set { CheckIndex(index); _items[index] = value; }
    }

    public void Add(T item)
    {
        if (Count == _items.Length) Grow();
        _items[Count++] = item;
    }

    // Shifts everything after the index one step left, so it is O(n).
    public void RemoveAt(int index)
    {
        CheckIndex(index);
        for (int i = index; i < Count - 1; i++) _items[i] = _items[i + 1];
        _items[--Count] = default!;
    }

    public void Clear()
    {
        for (int i = 0; i < Count; i++) _items[i] = default!;
        Count = 0;
    }

    private void Grow()
    {
        var bigger = new T[_items.Length * 2];
        for (int i = 0; i < Count; i++) bigger[i] = _items[i];
        _items = bigger;
    }

    private void CheckIndex(int index)
    {
        if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (int i = 0; i < Count; i++) yield return _items[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
