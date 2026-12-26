using Cirs.Core.DataStructures;

namespace Cirs.Core.Graphs;

public record Edge(int From, int To, int Weight);

// Vertices are numbered 0 to VertexCount - 1 and each has a linked list of outgoing edges.
// The caller keeps track of which facility each number stands for.
public class Graph
{
    private readonly SinglyLinkedList<Edge>[] _edges;

    public Graph(int vertexCount)
    {
        _edges = new SinglyLinkedList<Edge>[vertexCount];
        for (int i = 0; i < vertexCount; i++) _edges[i] = new SinglyLinkedList<Edge>();
    }

    public int VertexCount => _edges.Length;

    public void AddEdge(int from, int to, int weight = 1) => _edges[from].AddFirst(new Edge(from, to, weight));

    // For roads and cables, which work in both directions.
    public void AddUndirectedEdge(int a, int b, int weight = 1)
    {
        AddEdge(a, b, weight);
        AddEdge(b, a, weight);
    }

    public SinglyLinkedList<Edge> From(int vertex) => _edges[vertex];

    // The same graph with every arrow turned around.
    public Graph Reverse()
    {
        var reversed = new Graph(VertexCount);
        for (int v = 0; v < VertexCount; v++)
            foreach (var edge in _edges[v]) reversed.AddEdge(edge.To, v, edge.Weight);
        return reversed;
    }
}
