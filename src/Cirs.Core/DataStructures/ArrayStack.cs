namespace Cirs.Core.DataStructures;

// Last in, first out. Used by DFS and by undo/redo.
// Push is O(1) amortized and pop is O(1).
public class ArrayStack<T>
{
    private readonly DynamicArray<T> _items = new();

    public int Count => _items.Count;
    public bool IsEmpty => Count == 0;

    public void Push(T value) => _items.Add(value);

    public T Pop()
    {
        var value = Peek();
        _items.RemoveAt(_items.Count - 1);
        return value;
    }

    public T Peek() => !IsEmpty
        ? _items[_items.Count - 1]
        : throw new InvalidOperationException("The stack is empty.");

    public void Clear() => _items.Clear();
}
