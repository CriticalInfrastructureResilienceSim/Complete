namespace Cirs.Core.DataStructures;

// Keeps IDs in order so we can answer range queries.
// Operations take O(h), where h is the height. The tree is not balanced,
// so IDs inserted in sorted order make h equal to n.
public class BinarySearchTree<TValue>
{
    private class Node
    {
        public int Key;
        public TValue Value;
        public Node? Parent;
        public Node? Left;
        public Node? Right;
        public Node(int key, TValue value, Node? parent) { Key = key; Value = value; Parent = parent; }
    }

    private Node? _root;

    public int Count { get; private set; }

    // Returns false if the key is already there.
    public bool Insert(int key, TValue value)
    {
        Node? parent = null;
        var node = _root;
        while (node != null)
        {
            if (key == node.Key) return false;
            parent = node;
            node = key < node.Key ? node.Left : node.Right;
        }

        var added = new Node(key, value, parent);
        if (parent == null) _root = added;
        else if (key < parent.Key) parent.Left = added;
        else parent.Right = added;

        Count++;
        return true;
    }

    public bool TryGet(int key, out TValue value)
    {
        var node = Find(key);
        value = node != null ? node.Value : default!;
        return node != null;
    }

    public bool Delete(int key)
    {
        var node = Find(key);
        if (node == null) return false;

        // With two children, copy the next larger node here and remove that one instead.
        if (node.Left != null && node.Right != null)
        {
            var next = Leftmost(node.Right);
            node.Key = next.Key;
            node.Value = next.Value;
            node = next;
        }

        // The node now has at most one child, which takes its place.
        var child = node.Left ?? node.Right;
        if (child != null) child.Parent = node.Parent;

        if (node.Parent == null) _root = child;
        else if (node.Parent.Left == node) node.Parent.Left = child;
        else node.Parent.Right = child;

        Count--;
        return true;
    }

    public int? MinKey() => _root == null ? null : Leftmost(_root).Key;

    public int? MaxKey()
    {
        var node = _root;
        while (node?.Right != null) node = node.Right;
        return node?.Key;
    }

    // The next larger key after the given one, or null if there is none.
    public int? Successor(int key)
    {
        int? best = null;
        var node = _root;
        while (node != null)
        {
            if (node.Key > key)
            {
                best = node.Key;
                node = node.Left;
            }
            else node = node.Right;
        }
        return best;
    }

    // All values with low <= key <= high, in key order. O(h + k) for k results.
    public DynamicArray<TValue> Range(int low, int high)
    {
        var result = new DynamicArray<TValue>();
        var waiting = new ArrayStack<Node>();
        var node = _root;

        // In-order walk with our own stack, so a very deep tree cannot overflow the call stack.
        while (node != null || !waiting.IsEmpty)
        {
            while (node != null)
            {
                waiting.Push(node);
                // Nothing to the left of a key at or below "low" can be in range.
                node = node.Key > low ? node.Left : null;
            }

            node = waiting.Pop();
            if (node.Key > high) break;
            if (node.Key >= low) result.Add(node.Value);
            node = node.Right;
        }
        return result;
    }

    public DynamicArray<TValue> InOrder() => Range(int.MinValue, int.MaxValue);

    // Counts the levels one at a time using a queue.
    public int Height()
    {
        var level = new LinkedQueue<Node>();
        if (_root != null) level.Enqueue(_root);

        int height = 0;
        while (!level.IsEmpty)
        {
            height++;
            for (int remaining = level.Count; remaining > 0; remaining--)
            {
                var node = level.Dequeue();
                if (node.Left != null) level.Enqueue(node.Left);
                if (node.Right != null) level.Enqueue(node.Right);
            }
        }
        return height;
    }

    private Node? Find(int key)
    {
        var node = _root;
        while (node != null && node.Key != key)
            node = key < node.Key ? node.Left : node.Right;
        return node;
    }

    private static Node Leftmost(Node node)
    {
        while (node.Left != null) node = node.Left;
        return node;
    }
}
