namespace Cirs.Core.DataStructures;

// A fixed size queue for repair requests. The indexes wrap around the array.
// When it is full, TryEnqueue says so instead of overwriting a request.
public class CircularQueue<T>
{
    private readonly T[] _items;
    private int _front;

    public CircularQueue(int capacity)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        _items = new T[capacity];
    }

    public int Count { get; private set; }
    public int Capacity => _items.Length;
    public bool IsEmpty => Count == 0;
    public bool IsFull => Count == _items.Length;

    public bool TryEnqueue(T value)
    {
        if (IsFull) return false;
        _items[(_front + Count) % _items.Length] = value;
        Count++;
        return true;
    }

    public bool TryDequeue(out T value)
    {
        if (IsEmpty)
        {
            value = default!;
            return false;
        }

        value = _items[_front];
        _items[_front] = default!;
        _front = (_front + 1) % _items.Length;
        Count--;
        return true;
    }
}
