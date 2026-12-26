using Cirs.Core.DataStructures;

namespace Cirs.Core.Graphs;

// Breadth first and depth first search. Both are O(V + E).
public static class Traversal
{
    // Vertices reachable from the start, nearest first.
    public static DynamicArray<int> BreadthFirst(Graph graph, int start)
    {
        var order = new DynamicArray<int>();
        var visited = new bool[graph.VertexCount];
        var queue = new LinkedQueue<int>();

        visited[start] = true;
        queue.Enqueue(start);
        while (!queue.IsEmpty)
        {
            int vertex = queue.Dequeue();
            order.Add(vertex);
            foreach (var edge in graph.From(vertex))
            {
                if (visited[edge.To]) continue;
                visited[edge.To] = true;
                queue.Enqueue(edge.To);
            }
        }
        return order;
    }

    // Depth first from the start, adding each vertex once everything below it is done.
    // It keeps its own stack, so a long chain of facilities cannot overflow the call stack.
    public static void DepthFirst(Graph graph, int start, bool[] visited, DynamicArray<int> finished)
    {
        if (visited[start]) return;

        var stack = new ArrayStack<(int Vertex, IEnumerator<Edge> Remaining)>();
        visited[start] = true;
        stack.Push((start, graph.From(start).GetEnumerator()));

        while (!stack.IsEmpty)
        {
            var (vertex, remaining) = stack.Peek();
            if (!remaining.MoveNext())
            {
                stack.Pop();
                finished.Add(vertex);
                continue;
            }

            int next = remaining.Current.To;
            if (visited[next]) continue;
            visited[next] = true;
            stack.Push((next, graph.From(next).GetEnumerator()));
        }
    }

    // In an undirected graph, gives every vertex the number of the connected group it is in.
    public static int[] Components(Graph graph)
    {
        var component = new int[graph.VertexCount];
        var visited = new bool[graph.VertexCount];
        int number = 0;

        for (int v = 0; v < graph.VertexCount; v++)
        {
            if (visited[v]) continue;
            var members = new DynamicArray<int>();
            DepthFirst(graph, v, visited, members);
            foreach (var member in members) component[member] = number;
            number++;
        }
        return component;
    }
}
