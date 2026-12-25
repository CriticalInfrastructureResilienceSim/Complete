namespace Cirs.Core.DataStructures;

// First in, first out. Used by BFS and for waiting events. Both ends are O(1).
public class LinkedQueue<T>
{
    private class Node
    {
        public T Value;
        public Node? Next;
        public Node(T value) { Value = value; }
    }

    private Node? _head;
    private Node? _tail;

    public int Count { get; private set; }
    public bool IsEmpty => Count == 0;

    public void Enqueue(T value)
    {
        var node = new Node(value);
        if (_tail == null) _head = node;
        else _tail.Next = node;
        _tail = node;
        Count++;
    }

    public T Dequeue()
    {
        var value = Peek();
        _head = _head!.Next;
        if (_head == null) _tail = null;
        Count--;
        return value;
    }

    public T Peek() => _head != null
        ? _head.Value
        : throw new InvalidOperationException("The queue is empty.");
}
