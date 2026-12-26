using Cirs.Core.DataStructures;
using Cirs.Core.Sorting;

namespace Cirs.Core.Graphs;

// If the network is in pieces, the result has one tree for each piece.
public record SpanningResult(DynamicArray<Edge> Edges, long TotalCost, int Pieces);

// The cheapest set of links that keeps sites connected. Both expect an undirected graph.
public static class SpanningTrees
{
    // Grows from one site, using an array of the cheapest link into each other site. O(V² + E).
    public static SpanningResult Prim(Graph graph)
    {
        var added = new bool[graph.VertexCount];
        var cheapest = new Edge?[graph.VertexCount];
        var chosen = new DynamicArray<Edge>();
        long total = 0;
        int pieces = 0;

        for (int step = 0; step < graph.VertexCount; step++)
        {
            int next = -1;
            for (int v = 0; v < graph.VertexCount; v++)
                if (!added[v] && cheapest[v] != null && (next == -1 || cheapest[v]!.Weight < cheapest[next]!.Weight))
                    next = v;

            if (next == -1)
            {
                // Nothing connects to the current tree, so start a new one.
                for (next = 0; added[next]; next++) { }
                pieces++;
            }
            else
            {
                chosen.Add(cheapest[next]!);
                total += cheapest[next]!.Weight;
            }

            added[next] = true;
            foreach (var edge in graph.From(next))
                if (!added[edge.To] && (cheapest[edge.To] == null || edge.Weight < cheapest[edge.To]!.Weight))
                    cheapest[edge.To] = edge;
        }
        return new SpanningResult(chosen, total, pieces);
    }

    // Takes links cheapest first and uses a search to skip any that would close a loop. O(E log E + EV).
    public static SpanningResult Kruskal(Graph graph)
    {
        var links = new DynamicArray<Edge>();
        for (int v = 0; v < graph.VertexCount; v++)
            foreach (var edge in graph.From(v))
                if (edge.From < edge.To) links.Add(edge);
        MergeSort.Sort(links, (a, b) => a.Weight.CompareTo(b.Weight));

        var tree = new Graph(graph.VertexCount);
        var chosen = new DynamicArray<Edge>();
        long total = 0;

        foreach (var link in links)
        {
            var visited = new bool[graph.VertexCount];
            Traversal.DepthFirst(tree, link.From, visited, new DynamicArray<int>());
            if (visited[link.To]) continue;

            tree.AddUndirectedEdge(link.From, link.To, link.Weight);
            chosen.Add(link);
            total += link.Weight;
        }
        return new SpanningResult(chosen, total, graph.VertexCount - chosen.Count);
    }
}
