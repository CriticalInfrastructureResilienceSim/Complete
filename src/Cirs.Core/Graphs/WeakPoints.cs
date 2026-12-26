using Cirs.Core.DataStructures;

namespace Cirs.Core.Graphs;

// Articulation points: sites whose removal splits an undirected network. O(V + E).
public static class WeakPoints
{
    public static DynamicArray<int> Find(Graph graph)
    {
        int n = graph.VertexCount;
        var found = new int[n];     // when the search first reached a site (0 means not yet)
        var low = new int[n];       // earliest site reachable from here or below without going back up the same way
        var parent = new int[n];
        var isWeak = new bool[n];
        int time = 0;

        for (int root = 0; root < n; root++)
        {
            if (found[root] != 0) continue;

            var stack = new ArrayStack<(int Vertex, IEnumerator<Edge> Remaining)>();
            parent[root] = -1;
            found[root] = low[root] = ++time;
            stack.Push((root, graph.From(root).GetEnumerator()));
            int rootChildren = 0;

            while (!stack.IsEmpty)
            {
                var (vertex, remaining) = stack.Peek();
                if (remaining.MoveNext())
                {
                    int next = remaining.Current.To;
                    if (found[next] == 0)
                    {
                        if (vertex == root) rootChildren++;
                        parent[next] = vertex;
                        found[next] = low[next] = ++time;
                        stack.Push((next, graph.From(next).GetEnumerator()));
                    }
                    else if (next != parent[vertex]) low[vertex] = Math.Min(low[vertex], found[next]);
                    continue;
                }

                // This site is finished, so pass what it found up to its parent.
                stack.Pop();
                int above = parent[vertex];
                if (above == -1) continue;
                low[above] = Math.Min(low[above], low[vertex]);
                if (above != root && low[vertex] >= found[above]) isWeak[above] = true;
            }

            // The starting site splits the network only if the search left it more than once.
            if (rootChildren > 1) isWeak[root] = true;
        }

        var result = new DynamicArray<int>();
        for (int v = 0; v < n; v++)
            if (isWeak[v]) result.Add(v);
        return result;
    }
}
