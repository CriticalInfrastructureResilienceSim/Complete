using System.Collections;

namespace Cirs.Core.DataStructures;

// Used for graph neighbours and hash buckets.
// New items go at the head (O(1)). Searching and removing are O(n).
public class SinglyLinkedList<T> : IEnumerable<T>
{
    private class Node
    {
        public T Value;
        public Node? Next;
        public Node(T value, Node? next) { Value = value; Next = next; }
    }

    private Node? _head;

    public int Count { get; private set; }

    public void AddFirst(T value)
    {
        _head = new Node(value, _head);
        Count++;
    }

    // Removes the first item that matches. Returns false if nothing matched.
    public bool Remove(Predicate<T> match)
    {
        Node? previous = null;
        for (var node = _head; node != null; previous = node, node = node.Next)
        {
            if (!match(node.Value)) continue;

            if (previous == null) _head = node.Next;
            else previous.Next = node.Next;

            Count--;
            return true;
        }
        return false;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var node = _head; node != null; node = node.Next) yield return node.Value;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
