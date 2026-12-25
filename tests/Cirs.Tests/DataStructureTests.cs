using Cirs.Core.DataStructures;

namespace Cirs.Tests;

public class DataStructureTests
{
    [Fact]
    public void DynamicArray_GrowsAndRemoves()
    {
        var array = new DynamicArray<int>(1);
        for (int i = 0; i < 20; i++) array.Add(i);
        array.RemoveAt(0);

        Assert.Equal(19, array.Count);
        Assert.Equal(1, array[0]);
        Assert.Equal(19, array[18]);
        Assert.Throws<ArgumentOutOfRangeException>(() => array[19]);
    }

    [Fact]
    public void SinglyLinkedList_AddsAtHeadAndRemoves()
    {
        var list = new SinglyLinkedList<int>();
        list.AddFirst(1);
        list.AddFirst(2);
        list.AddFirst(3);

        Assert.True(list.Remove(x => x == 2));
        Assert.False(list.Remove(x => x == 9));
        Assert.Equal(new[] { 3, 1 }, list);
    }

    [Fact]
    public void Timeline_StepsBothWays()
    {
        var timeline = new Timeline<string>();
        timeline.Add("a");
        timeline.Add("b");

        Assert.False(timeline.MovePrevious());
        Assert.True(timeline.MoveNext());
        Assert.Equal("b", timeline.Current);
        Assert.False(timeline.MoveNext());
        Assert.True(timeline.MovePrevious());
        Assert.Equal("a", timeline.Current);
    }

    [Fact]
    public void LinkedQueue_KeepsOrderAfterEmptying()
    {
        var queue = new LinkedQueue<int>();
        queue.Enqueue(1);
        Assert.Equal(1, queue.Dequeue());
        queue.Enqueue(2);
        queue.Enqueue(3);

        Assert.Equal(2, queue.Dequeue());
        Assert.Equal(3, queue.Dequeue());
        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
    }

    [Fact]
    public void CircularQueue_WrapsAroundAndRejectsWhenFull()
    {
        var queue = new CircularQueue<int>(2);
        Assert.True(queue.TryEnqueue(1));
        Assert.True(queue.TryEnqueue(2));
        Assert.False(queue.TryEnqueue(3));

        Assert.True(queue.TryDequeue(out var first));
        Assert.True(queue.TryEnqueue(3));
        Assert.True(queue.TryDequeue(out var second));
        Assert.True(queue.TryDequeue(out var third));

        Assert.Equal(new[] { 1, 2, 3 }, new[] { first, second, third });
        Assert.False(queue.TryDequeue(out _));
    }

    [Fact]
    public void ArrayStack_PopsNewestFirst()
    {
        var stack = new ArrayStack<int>();
        stack.Push(1);
        stack.Push(2);

        Assert.Equal(2, stack.Pop());
        Assert.Equal(1, stack.Pop());
        Assert.Throws<InvalidOperationException>(() => stack.Pop());
    }

    [Fact]
    public void HashTable_HandlesCollisionsDuplicatesAndResizing()
    {
        var table = new HashTable<string>(7);
        Assert.True(table.Add(20, "pump"));
        Assert.True(table.Add(27, "tower"));
        Assert.False(table.Add(20, "copy"));
        for (int i = 100; i < 130; i++) table.Add(i, "x");

        Assert.True(table.BucketCount > 7);
        Assert.True(table.TryGet(27, out var found));
        Assert.Equal("tower", found);
        Assert.True(table.Remove(20));
        Assert.False(table.ContainsKey(20));
        Assert.Equal(31, table.Count);
    }

    [Fact]
    public void Tree_AnswersRangeAndSuccessor()
    {
        var tree = BuildTree();

        Assert.Equal(new[] { 20, 30, 40, 50 }, tree.Range(20, 50));
        Assert.Equal(10, tree.MinKey());
        Assert.Equal(70, tree.MaxKey());
        Assert.Equal(50, tree.Successor(40));
        Assert.Null(tree.Successor(70));
    }

    [Fact]
    public void Tree_DeletesLeafOneChildAndTwoChildren()
    {
        var tree = BuildTree();

        Assert.True(tree.Delete(10));   // leaf
        Assert.True(tree.Delete(20));   // one child
        Assert.True(tree.Delete(40));   // two children (the root)
        Assert.False(tree.Delete(99));

        Assert.Equal(new[] { 30, 50, 60, 70 }, tree.InOrder());
        Assert.Equal(4, tree.Count);
    }

    [Fact]
    public void Tree_SortedInputBecomesAChain()
    {
        var tree = new BinarySearchTree<int>();
        for (int i = 1; i <= 10; i++) tree.Insert(i, i);

        Assert.Equal(10, tree.Height());
    }

    [Fact]
    public void Tree_HandlesAVeryDeepChain()
    {
        var tree = new BinarySearchTree<int>();
        for (int i = 1; i <= 20000; i++) tree.Insert(i, i);

        Assert.Equal(20000, tree.Height());
        Assert.Equal(20000, tree.InOrder().Count);
    }

    private static BinarySearchTree<int> BuildTree()
    {
        var tree = new BinarySearchTree<int>();
        foreach (var key in new[] { 40, 20, 60, 10, 30, 50, 70 }) tree.Insert(key, key);
        return tree;
    }
}
