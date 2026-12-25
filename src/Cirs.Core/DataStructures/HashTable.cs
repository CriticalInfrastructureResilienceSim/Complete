namespace Cirs.Core.DataStructures;

// Finds a record by its integer ID. Collisions are chained in linked lists.
// Lookup is O(1) on average and O(n) if every key lands in one bucket.
public class HashTable<TValue>
{
    private record Entry(int Key, TValue Value);

    private SinglyLinkedList<Entry>[] _buckets;

    public HashTable(int size = 7)
    {
        _buckets = CreateBuckets(NextPrime(size));
    }

    public int Count { get; private set; }
    public int BucketCount => _buckets.Length;

    // Returns false if the key is already there.
    public bool Add(int key, TValue value)
    {
        if (ContainsKey(key)) return false;

        // Grow once there would be more records than buckets.
        if (Count + 1 > _buckets.Length) Resize(NextPrime(_buckets.Length * 2));

        _buckets[IndexFor(key)].AddFirst(new Entry(key, value));
        Count++;
        return true;
    }

    public bool TryGet(int key, out TValue value)
    {
        foreach (var entry in _buckets[IndexFor(key)])
        {
            if (entry.Key != key) continue;
            value = entry.Value;
            return true;
        }
        value = default!;
        return false;
    }

    public bool ContainsKey(int key) => TryGet(key, out _);

    public bool Remove(int key)
    {
        if (!_buckets[IndexFor(key)].Remove(e => e.Key == key)) return false;
        Count--;
        return true;
    }

    // The extra step keeps the index positive for negative keys.
    private int IndexFor(int key) => (key % _buckets.Length + _buckets.Length) % _buckets.Length;

    private void Resize(int size)
    {
        var old = _buckets;
        _buckets = CreateBuckets(size);
        foreach (var bucket in old)
            foreach (var entry in bucket)
                _buckets[IndexFor(entry.Key)].AddFirst(entry);
    }

    private static SinglyLinkedList<Entry>[] CreateBuckets(int size)
    {
        var buckets = new SinglyLinkedList<Entry>[size];
        for (int i = 0; i < size; i++) buckets[i] = new SinglyLinkedList<Entry>();
        return buckets;
    }

    private static int NextPrime(int n)
    {
        if (n < 2) n = 2;
        while (!IsPrime(n)) n++;
        return n;
    }

    private static bool IsPrime(int n)
    {
        for (int d = 2; d * d <= n; d++)
            if (n % d == 0) return false;
        return true;
    }
}
