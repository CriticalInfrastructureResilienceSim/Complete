namespace Cirs.Core.DataStructures;

// A doubly linked list with a "current" pointer, used to step through
// simulation events forwards and backwards. Every step is O(1).
public class Timeline<T>
{
    private class Node
    {
        public T Value;
        public Node? Previous;
        public Node? Next;
        public Node(T value) { Value = value; }
    }

    private Node? _head;
    private Node? _tail;
    private Node? _current;

    public int Count { get; private set; }

    public T Current => _current != null
        ? _current.Value
        : throw new InvalidOperationException("The timeline is empty.");

    public void Add(T value)
    {
        var node = new Node(value);
        if (_tail == null)
        {
            _head = _tail = _current = node;
        }
        else
        {
            node.Previous = _tail;
            _tail.Next = node;
            _tail = node;
        }
        Count++;
    }

    public bool MoveNext()
    {
        if (_current?.Next == null) return false;
        _current = _current.Next;
        return true;
    }

    public bool MovePrevious()
    {
        if (_current?.Previous == null) return false;
        _current = _current.Previous;
        return true;
    }

    public void Rewind() => _current = _head;
}
