using Cirs.Core.DataStructures;

namespace Cirs.Core.Graphs;

// A group of facilities that all depend on each other, or a single facility on its own.
public record RecoveryGroup(DynamicArray<int> Members, bool IsCycle);

public static class DependencyAnalysis
{
    // Strongly connected components (Kosaraju), returned in the order they should be restored:
    // suppliers always come before the facilities that need them. O(V + E).
    public static DynamicArray<RecoveryGroup> RecoveryOrder(Graph graph)
    {
        // First pass: note the order in which vertices finish.
        var visited = new bool[graph.VertexCount];
        var finished = new DynamicArray<int>();
        for (int v = 0; v < graph.VertexCount; v++) Traversal.DepthFirst(graph, v, visited, finished);

        // Second pass on the reversed graph, latest finisher first. Each search is one group,
        // and the groups come out already in topological order.
        var reversed = graph.Reverse();
        visited = new bool[graph.VertexCount];
        var groups = new DynamicArray<RecoveryGroup>();

        for (int i = finished.Count - 1; i >= 0; i--)
        {
            if (visited[finished[i]]) continue;
            var members = new DynamicArray<int>();
            Traversal.DepthFirst(reversed, finished[i], visited, members);
            groups.Add(new RecoveryGroup(members, members.Count > 1 || HasSelfLoop(graph, members[0])));
        }
        return groups;
    }

    private static bool HasSelfLoop(Graph graph, int vertex)
    {
        foreach (var edge in graph.From(vertex))
            if (edge.To == vertex) return true;
        return false;
    }
}
