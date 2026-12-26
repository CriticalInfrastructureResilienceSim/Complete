using Cirs.Core.DataStructures;

namespace Cirs.Core.Graphs;

// Distance is null for vertices that cannot be reached. Previous is -1 where there is no earlier step.
public record PathResult(long?[] Distance, int[] Previous, bool HasNegativeCycle)
{
    // The route from the source to the target, or an empty list if there is none.
    public DynamicArray<int> PathTo(int target)
    {
        var path = new DynamicArray<int>();
        if (HasNegativeCycle || Distance[target] == null) return path;

        var backwards = new ArrayStack<int>();
        for (int v = target; v != -1; v = Previous[v]) backwards.Push(v);
        while (!backwards.IsEmpty) path.Add(backwards.Pop());
        return path;
    }
}

public static class ShortestPaths
{
    // For costs that are never negative. Scans an array for the nearest vertex, so O(V² + E).
    public static PathResult Dijkstra(Graph graph, int source)
    {
        var (distance, previous) = Start(graph, source);
        var done = new bool[graph.VertexCount];

        while (true)
        {
            int nearest = -1;
            for (int v = 0; v < graph.VertexCount; v++)
                if (!done[v] && distance[v] != null && (nearest == -1 || distance[v] < distance[nearest]))
                    nearest = v;
            if (nearest == -1) break;

            done[nearest] = true;
            foreach (var edge in graph.From(nearest))
            {
                if (edge.Weight < 0) throw new ArgumentException("Dijkstra needs costs of zero or more.");
                Relax(edge, distance, previous);
            }
        }
        return new PathResult(distance, previous, false);
    }

    // Allows negative costs and reports a negative cycle. O(VE).
    public static PathResult BellmanFord(Graph graph, int source)
    {
        var (distance, previous) = Start(graph, source);

        for (int round = 1; round < graph.VertexCount; round++)
        {
            bool changed = false;
            for (int v = 0; v < graph.VertexCount; v++)
                foreach (var edge in graph.From(v)) changed |= Relax(edge, distance, previous);
            if (!changed) break;
        }

        // If anything can still get cheaper, a reachable cycle has a negative total.
        for (int v = 0; v < graph.VertexCount; v++)
            foreach (var edge in graph.From(v))
                if (distance[v] != null && (distance[edge.To] == null || distance[v] + edge.Weight < distance[edge.To]))
                    return new PathResult(distance, previous, true);

        return new PathResult(distance, previous, false);
    }

    private static (long?[], int[]) Start(Graph graph, int source)
    {
        var distance = new long?[graph.VertexCount];
        var previous = new int[graph.VertexCount];
        for (int v = 0; v < graph.VertexCount; v++) previous[v] = -1;
        distance[source] = 0;
        return (distance, previous);
    }

    private static bool Relax(Edge edge, long?[] distance, int[] previous)
    {
        if (distance[edge.From] == null) return false;
        long candidate = distance[edge.From]!.Value + edge.Weight;
        if (distance[edge.To] != null && candidate >= distance[edge.To]) return false;

        distance[edge.To] = candidate;
        previous[edge.To] = edge.From;
        return true;
    }
}
